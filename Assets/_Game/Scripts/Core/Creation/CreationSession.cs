using System;
using System.Collections.Generic;
using Game.Core.Scoring;

namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-creation.md §6. The 3-stage session: Concept (topic+format, locks
    /// Freshness/affinity) -&gt; Production (allocate effort) -&gt; Polish (choose a drawn
    /// opportunity card, or ship as-is) -&gt; Ready (ToPlan()/publish). The four jitter
    /// values are drawn ONCE at construction (the moment postIndex is fixed) so
    /// PreviewScores() is an exact recompute, never an estimate.
    /// </summary>
    public sealed class CreationSession
    {
        private readonly GameState _state;
        private readonly CreationConfig _cfg;
        private readonly FormatCatalog _formats;
        private readonly OpportunityCardCatalog _cards;
        private readonly IMasteryProvider _mastery;
        private readonly EffortModifiers _gear;
        private readonly BalanceConfig _bal;
        private readonly IReadOnlyDictionary<string, TopicDef> _topicsById;
        private readonly Func<string, bool> _isTrending;
        private readonly int _postIndex;
        private readonly int _seed;
        private readonly double[] _jitter;
        private readonly ulong _cardSeed;
        private readonly BudgetTierCatalog _budgets;

        private readonly int[] _points = new int[5];
        private List<OpportunityCardDef> _options;
        private int _chosenCardIndex = -1;
        private OpportunityCardDef _chosenCard;

        private TopicDef _topic;
        private FormatDef _format;
        private int _masteryTier;

        public CreationStage Stage { get; private set; } = CreationStage.Concept;
        public string TopicId { get; private set; } = "";
        public string FormatId { get; private set; } = "";
        public int EffortBudget { get; private set; }
        public int AffinityPermille { get; private set; }
        public int Freshness { get; private set; }

        public int EffortSpent
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _points.Length; i++) sum += _points[i];
                return sum;
            }
        }

        public int EffortRemaining => EffortBudget - EffortSpent;

        /// <summary>3: 2 drawn + skip (fewer if the eligible pool was smaller). Populated
        /// on the Production -&gt; Polish commit.</summary>
        public IReadOnlyList<OpportunityCardDef> Options => _options;

        public int ChosenCardIndex => _chosenCardIndex;

        /// <summary>SPEC-economy-costs.md §8. Defaults to the catalog's free tier (G4).</summary>
        public BudgetTierDef BudgetTier { get; private set; }

        /// <summary>format.BaseCostCash + BudgetTier.Cost. 0 before a concept is committed.</summary>
        public long CurrentCost => _format.BaseCostCash + BudgetTier.Cost;

        public event Action<CreationStage> StageChanged;
        public event Action ScoresChanged;

        /// <summary>SPEC-economy-costs.md §8: tier, new total cost.</summary>
        public event Action<BudgetTierDef, long> BudgetChanged;

        public CreationSession(
            GameState state,
            CreationConfig cfg,
            FormatCatalog formats,
            OpportunityCardCatalog cards,
            IMasteryProvider mastery,
            EffortModifiers gear,
            BalanceConfig bal,
            IReadOnlyDictionary<string, TopicDef> topicsById,
            Func<string, bool> isTopicTrending,
            int postIndex,
            int seed,
            BudgetTierCatalog budgets = null)
        {
            _state = state;
            _cfg = cfg;
            _formats = formats;
            _cards = cards ?? new OpportunityCardCatalog(Array.Empty<OpportunityCardDef>());
            _mastery = mastery;
            _gear = gear;
            _bal = bal;
            _topicsById = topicsById;
            _isTrending = isTopicTrending ?? (_ => false);
            _postIndex = postIndex;
            _seed = seed;
            _budgets = budgets ?? BudgetTierCatalog.FreeOnly();
            BudgetTier = _budgets.Free;

            var craftRng = new DeterministicRng(CreationRng.CraftSeed(seed, postIndex));
            _jitter = CreationScoring.DrawJitter(ref craftRng);
            _cardSeed = CreationRng.CardSeed(seed, postIndex);
        }

        public int CapFor(ScoreCategory category) => _cfg.CapFor(category, _gear);

        public int PointsIn(ScoreCategory category) => category == ScoreCategory.Freshness ? 0 : _points[(int)category];

        /// <summary>Concept only. Rejects an unknown topic id. An unrecognized/empty
        /// formatId is accepted (S9 inert-id semantics) and resolves to FormatDef.Fallback
        /// (Balanced weights, zero bias, Neutral affinity).</summary>
        public bool TrySetConcept(string topicId, string formatId)
        {
            if (Stage != CreationStage.Concept) return false;
            if (topicId == null || _topicsById == null || !_topicsById.TryGetValue(topicId, out TopicDef topic)) return false;

            FormatDef format = (_formats != null && !string.IsNullOrEmpty(formatId) && _formats.TryGet(formatId, out FormatDef f))
                ? f
                : FormatDef.Fallback;

            TopicId = topicId;
            FormatId = formatId ?? "";
            _topic = topic;
            _format = format;

            int masteryTier = _mastery?.TierFor(topicId) ?? 0;
            AffinityPermille = TopicFormatAffinity.AffinityPermille(topic, FormatId, _cfg);
            Freshness = ScoreGenerator.ComputeFreshness(_state, topic, _bal);
            EffortBudget = _cfg.EffortBudget(_gear.BonusPoints + BudgetTier.BonusPoints, masteryTier);
            _masteryTier = masteryTier;

            Array.Clear(_points, 0, _points.Length);

            ScoresChanged?.Invoke();
            return true;
        }

        /// <summary>SPEC-economy-costs.md §8: Production stage only; false (no mutation)
        /// for an unknown tier id or one the player can't afford (format.BaseCostCash +
        /// tier.Cost &gt; state.Cash). On success, recomputes EffortBudget and, if that
        /// lowers it below EffortSpent, trims points one at a time from the category
        /// with the most points (ties to the lower ScoreCategory index) until
        /// EffortSpent == EffortBudget. ScoresChanged fires once, after any trim.</summary>
        public bool TrySetBudgetTier(string tierId)
        {
            if (Stage != CreationStage.Production) return false;
            if (!_budgets.TryGet(tierId, out BudgetTierDef tier)) return false;

            long cost = _format.BaseCostCash + tier.Cost;
            if (cost > _state.Cash) return false;

            BudgetTier = tier;
            EffortBudget = _cfg.EffortBudget(_gear.BonusPoints + tier.BonusPoints, _masteryTier);

            while (EffortSpent > EffortBudget)
            {
                int bestIdx = -1;
                int bestPoints = -1;
                for (int i = 0; i < _points.Length; i++)
                {
                    if (i == (int)ScoreCategory.Freshness) continue;
                    if (_points[i] > bestPoints)
                    {
                        bestPoints = _points[i];
                        bestIdx = i;
                    }
                }
                if (bestIdx < 0 || bestPoints <= 0) break; // safety -- should be unreachable
                _points[bestIdx]--;
            }

            BudgetChanged?.Invoke(BudgetTier, cost);
            ScoresChanged?.Invoke();
            return true;
        }

        /// <summary>Production only; rejects Freshness, over-cap, and over-budget. A
        /// rejection mutates nothing and fires no ScoresChanged.</summary>
        public bool TryAllocate(ScoreCategory category, int delta)
        {
            if (Stage != CreationStage.Production) return false;
            if (category == ScoreCategory.Freshness) return false;

            int idx = (int)category;
            int newValue = _points[idx] + delta;
            if (newValue < 0) return false;
            if (newValue > CapFor(category)) return false;

            int newSpent = EffortSpent - _points[idx] + newValue;
            if (newSpent > EffortBudget) return false;

            _points[idx] = newValue;
            ScoresChanged?.Invoke();
            return true;
        }

        /// <summary>Polish only.</summary>
        public bool TryChooseCard(int index)
        {
            if (Stage != CreationStage.Polish) return false;
            if (_options == null || index < 0 || index >= _options.Count) return false;

            _chosenCardIndex = index;
            _chosenCard = _options[index].IsSkip ? null : _options[index];
            ScoresChanged?.Invoke();
            return true;
        }

        /// <summary>SPEC-economy-costs.md §2.4: the effective effort modifiers a
        /// consumer reads -- gear composed with the currently-selected budget tier.</summary>
        private EffortModifiers EffectiveGear => _gear.Plus(BudgetTier.ToEffortModifiers());

        /// <summary>Exact from the Concept commit onward (session.TopicId != "").</summary>
        public ScoreSet PreviewScores()
        {
            if (string.IsNullOrEmpty(TopicId)) return default;

            var plan = new CreationPlan(TopicId, FormatId, "", (int[])_points.Clone(), BudgetTier.Id);
            var ctx = new CreationContext(_topic, _format, _masteryTier, EffectiveGear, _postIndex, _seed);
            return CreationScoring.Evaluate(plan, _state, ctx, _cfg, _bal, _chosenCard, _jitter);
        }

        public CreationPlan ToPlan()
        {
            string cardId = "";
            if (_chosenCardIndex >= 0 && _options != null && _chosenCardIndex < _options.Count && !_options[_chosenCardIndex].IsSkip)
            {
                cardId = _options[_chosenCardIndex].Id;
            }
            return new CreationPlan(TopicId, FormatId, cardId, (int[])_points.Clone(), BudgetTier.Id);
        }

        /// <summary>Advances exactly one stage. Concept -&gt; Production requires a
        /// committed concept; Production -&gt; Polish draws the opportunity cards;
        /// Polish -&gt; Ready requires a chosen card (including the skip option).</summary>
        public bool Commit()
        {
            switch (Stage)
            {
                case CreationStage.Concept:
                    if (string.IsNullOrEmpty(TopicId)) return false;
                    Stage = CreationStage.Production;
                    StageChanged?.Invoke(Stage);
                    return true;

                case CreationStage.Production:
                    DrawCards();
                    Stage = CreationStage.Polish;
                    StageChanged?.Invoke(Stage);
                    return true;

                case CreationStage.Polish:
                    if (_chosenCardIndex < 0) return false;
                    Stage = CreationStage.Ready;
                    StageChanged?.Invoke(Stage);
                    return true;

                default:
                    return false;
            }
        }

        private void DrawCards()
        {
            bool isTrending = _isTrending(TopicId);
            OpportunityTrigger active = isTrending ? OpportunityTrigger.RequiresTrend : OpportunityTrigger.RequiresOffTrend;
            if (EffortBudget > 0 && EffortSpent >= EffortBudget * 0.8) active |= OpportunityTrigger.RequiresHighEffort;
            if (Freshness <= 4) active |= OpportunityTrigger.RequiresLowFreshness;

            List<OpportunityCardDef> pool = OpportunityCardSelector.Eligible(_cards.All, active, FormatId, _state.Followers, _state.RecentCardIds);
            List<OpportunityCardDef> drawn = OpportunityCardSelector.DrawWithoutReplacement(_cardSeed, pool, _cfg.CardsDrawn);

            _options = new List<OpportunityCardDef>(drawn);

            OpportunityCardDef skip = null;
            foreach (OpportunityCardDef c in _cards.All)
            {
                if (c.IsSkip) { skip = c; break; }
            }
            if (skip != null) _options.Add(skip);
        }
    }
}
