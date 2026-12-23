using System;
using System.Collections.Generic;
using Game.Core.Creation;

namespace Game.Core.Mastery
{
    /// <summary>
    /// SPEC-content-mastery.md §3/§5/§6. Owns per-topic XP/tier, specialization
    /// derivation, the HYPE chance query, audience-expectation churn, and the Pivot
    /// Announcement cooldown/grace. Implements Spec C's IMasteryProvider (the SAME
    /// interface, Game.Core.Creation.IMasteryProvider -- not redeclared here).
    /// </summary>
    public sealed class MasteryService : IMasteryProvider
    {
        private readonly GameState _state;
        private readonly GameClock _clock;
        private readonly MasteryConfig _cfg;
        private readonly IReadOnlyList<string> _topicIdsInCatalogOrder;
        private readonly Dictionary<string, TopicMastery> _byTopicId;

        public event Action<string, int, int> MasteryXpGained;   // topicId, gained, newTotal
        public event Action<string, int> MasteryTierUp;          // topicId, newTier
        public event Action<string, string> SpecializationChanged; // newTopicId, previousTopicId ("" == none)
        public event Action PivotAnnounced;
        public event Action<int, int> FollowersChanged;          // newTotal, delta (NEGATIVE)

        public MasteryService(GameState state, GameClock clock, MasteryConfig cfg, IReadOnlyList<string> topicIdsInCatalogOrder)
        {
            _state = state;
            _clock = clock;
            _cfg = cfg;
            _topicIdsInCatalogOrder = topicIdsInCatalogOrder ?? Array.Empty<string>();

            _byTopicId = new Dictionary<string, TopicMastery>();
            foreach (TopicMastery tm in _state.TopicMasteries)
            {
                _byTopicId[tm.TopicId] = tm;
            }
        }

        public int XpFor(string topicId)
        {
            if (topicId == null) return 0;
            return _byTopicId.TryGetValue(topicId, out TopicMastery tm) ? tm.Xp : 0;
        }

        /// <summary>Highest i with TierThresholds[i] &lt;= xp. Unknown/absent topic -&gt; 0.</summary>
        public int TierFor(string topicId) => TierForXp(XpFor(topicId));

        private int TierForXp(int xp)
        {
            int tier = 0;
            for (int i = 0; i < _cfg.TierThresholds.Length; i++)
            {
                if (_cfg.TierThresholds[i] <= xp) tier = i;
            }
            return tier;
        }

        public string TierName(int tier)
        {
            if (tier < 0) tier = 0;
            if (tier >= _cfg.TierNames.Length) tier = _cfg.TierNames.Length - 1;
            return _cfg.TierNames[tier];
        }

        public int XpToNextTier(string topicId)
        {
            int xp = XpFor(topicId);
            int tier = TierForXp(xp);
            if (tier >= _cfg.TierThresholds.Length - 1) return 0; // already Expert
            return _cfg.TierThresholds[tier + 1] - xp;
        }

        /// <summary>The topic with the highest tier; ties broken by higher XP, then by
        /// catalog order. Requires tier &gt;= MinSpecializationTier; otherwise "" (no
        /// badge). Derived, never stored.</summary>
        public string SpecializationTopicId
        {
            get
            {
                string bestId = "";
                int bestTier = -1;
                int bestXp = -1;
                foreach (string topicId in _topicIdsInCatalogOrder)
                {
                    int xp = XpFor(topicId);
                    int tier = TierForXp(xp);
                    if (tier < _cfg.MinSpecializationTier) continue;

                    if (tier > bestTier || (tier == bestTier && xp > bestXp))
                    {
                        bestTier = tier;
                        bestXp = xp;
                        bestId = topicId;
                    }
                }
                return bestId;
            }
        }

        public int SpecializationTier
        {
            get
            {
                string id = SpecializationTopicId;
                return string.IsNullOrEmpty(id) ? 0 : TierFor(id);
            }
        }

        /// <summary>SPEC-content-mastery.md §3: granted once per published post, to the
        /// post's topic, zero RNG. sRaw is the PRE-burnout ScoreWeighting.ScoreSum
        /// (FLAG E4) -- burnout already taxes reach quadratically; taxing learning too
        /// would make a burnout post a total write-off.</summary>
        public int GrantXp(string topicId, int sRaw)
        {
            if (string.IsNullOrEmpty(topicId)) return 0;

            int gain = _cfg.XpBase + _cfg.XpPerScorePoint * sRaw;
            if (gain < 0) gain = 0;

            string specBefore = SpecializationTopicId;
            int tierBefore = TierFor(topicId);

            if (!_byTopicId.TryGetValue(topicId, out TopicMastery tm))
            {
                tm = new TopicMastery { TopicId = topicId, Xp = 0 };
                _byTopicId[topicId] = tm;
                _state.TopicMasteries.Add(tm);
            }
            tm.Xp += gain;

            MasteryXpGained?.Invoke(topicId, gain, tm.Xp);

            int tierAfter = TierForXp(tm.Xp);
            if (tierAfter > tierBefore)
            {
                MasteryTierUp?.Invoke(topicId, tierAfter);
            }

            string specAfter = SpecializationTopicId;
            if (specAfter != specBefore)
            {
                SpecializationChanged?.Invoke(specAfter, specBefore);
            }

            return gain;
        }

        /// <summary>SPEC-content-mastery.md §4: pure query, no RNG. S_eff (post-burnout)
        /// -- a tired post cannot go viral.</summary>
        public int HypePermilleFor(int sEff, bool onTrend, string topicId)
        {
            if (sEff < _cfg.HypeMinScoreSum) return 0;

            int tier = TierFor(topicId);
            int p = _cfg.HypeBasePermille
                  + _cfg.HypeScorePermillePerPoint * (sEff - _cfg.HypeMinScoreSum)
                  + (onTrend ? _cfg.HypeTrendPermille : 0)
                  + _cfg.HypeMasteryPermilleByTier[tier];

            if (p < 0) p = 0;
            if (p > _cfg.HypeMaxPermille) p = _cfg.HypeMaxPermille;
            return p;
        }

        /// <summary>The multiplier a hyped post uses (2.2 by default) -- exposed so the
        /// publish path can build the 6th LikeCurve multiplicand without duplicating the
        /// config value.</summary>
        public double HypeReachMultiplier => _cfg.HypeReachMultiplier;

        /// <summary>
        /// SPEC-content-mastery.md §5 (ORCHESTRATOR GATE AMENDMENT: cap before grace,
        /// step3 then step4 -- the worked table and test E16 are authoritative). Applied
        /// at publish, AFTER the ContentPiece is built, routed through FollowersChanged
        /// (the existing single funnel) exactly like EventService's negative-delta
        /// precedent. Returns followers removed (&gt;= 0).
        /// </summary>
        public int ApplyOffSpecChurn(string postedTopicId)
        {
            if (SpecializationTier < _cfg.OffSpecChurnMinTier) return 0;
            if (postedTopicId == SpecializationTopicId) return 0;

            int step1 = _state.Followers * _cfg.OffSpecChurnPermille / 1000;
            int postedTier = TierFor(postedTopicId);
            int step2 = step1 * _cfg.OffSpecChurnTierSoftenPermille[postedTier] / 1000;
            int step3 = Math.Min(step2, _cfg.OffSpecChurnMaxPerPost);
            int step4 = IsPivotGraceActive ? step3 * _cfg.PivotGraceChurnPermille / 1000 : step3;
            int churn = Math.Min(step4, _state.Followers);

            if (churn != 0)
            {
                _state.Followers = Math.Max(0, _state.Followers - churn);
                FollowersChanged?.Invoke(_state.Followers, -churn);
            }
            return churn;
        }

        public bool IsPivotGraceActive =>
            _state.LastPivotAnnounceTick >= 0
            && _clock.TotalTicks - _state.LastPivotAnnounceTick < _cfg.PivotGraceDays * _clock.TicksPerGameDay;

        public bool CanAnnouncePivot =>
            _state.LastPivotAnnounceTick < 0
            || _clock.TotalTicks - _state.LastPivotAnnounceTick >= _cfg.PivotCooldownDays * _clock.TicksPerGameDay;

        public int TicksUntilPivotAvailable
        {
            get
            {
                if (CanAnnouncePivot) return 0;
                int cooldownTicks = _cfg.PivotCooldownDays * _clock.TicksPerGameDay;
                return cooldownTicks - (_clock.TotalTicks - _state.LastPivotAnnounceTick);
            }
        }

        public int DaysUntilPivotAvailable
        {
            get
            {
                int ticks = TicksUntilPivotAvailable;
                if (ticks == 0) return 0;
                return (int)Math.Ceiling(ticks / (double)_clock.TicksPerGameDay);
            }
        }

        public int PivotGraceDaysRemaining
        {
            get
            {
                if (!IsPivotGraceActive) return 0;
                int graceTicks = _cfg.PivotGraceDays * _clock.TicksPerGameDay;
                int elapsed = _clock.TotalTicks - _state.LastPivotAnnounceTick;
                int remainingTicks = graceTicks - elapsed;
                return (int)Math.Ceiling(remainingTicks / (double)_clock.TicksPerGameDay);
            }
        }

        /// <summary>Blanket, no target topic. Costs no energy/ticks -- cooldown-gated
        /// instead. Returns false (no mutation, no event) when not Expert or on
        /// cooldown.</summary>
        public bool TryAnnouncePivot()
        {
            if (SpecializationTier < 3) return false;
            if (!CanAnnouncePivot) return false;

            _state.LastPivotAnnounceTick = _clock.TotalTicks;
            PivotAnnounced?.Invoke();
            return true;
        }
    }
}
