using System;
using System.Collections.Generic;
using Game.Core.Creation;
using Game.Core.Economy;
using Game.Core.Identity;
using Game.Core.Mastery;
using Game.Core.Scoring;

namespace Game.Core
{
    /// <summary>
    /// Entry point wiring GameState + GameClock + PostSimulator together and exposing
    /// the event list from SPEC-first-playable.md §6.4. Core never references Presentation.
    /// </summary>
    public sealed class SimulationFacade
    {
        private readonly GameState _state;
        private readonly BalanceConfig _cfg;
        private readonly CreatorProfile _profile;
        private readonly Dictionary<string, TopicDef> _topicsById;
        private readonly List<string> _topicIdsInOrder;
        private readonly GameClock _clock;
        private readonly PostSimulator _simulator;
        private readonly GearService _gearService;

        public GameState State => _state;
        public GameClock Clock => _clock;
        public Wallet Wallet { get; }
        public GearService Gear => _gearService;
        public TrendService Trends { get; }

        /// <summary>SPEC-events.md §7: opt-in — null when the facade
        /// was built without an EventCatalog, in which case every Events?. call is a
        /// no-op and every pre-Stage-5 test keeps passing untouched.</summary>
        public EventService Events { get; }

        /// <summary>SPEC-milestones.md §4.4: opt-in exactly like Events — null
        /// when the facade was built without a MilestoneCatalog, in which case every
        /// Milestones?. call is a no-op and every pre-Stage-6 test keeps passing
        /// untouched.</summary>
        public MilestoneService Milestones { get; }

        /// <summary>SPEC-content-identity.md §4: opt-in exactly like Milestones — null
        /// when the facade was built without an IdentityConfig, in which case Identity
        /// simply doesn't exist (every pre-Spec-A test keeps passing untouched).</summary>
        public IdentityService Identity { get; }

        /// <summary>SPEC-content-mastery.md §6: opt-in exactly like Milestones/Identity —
        /// null when the facade was built without a MasteryConfig, in which case every
        /// Mastery?. call is a no-op (no XP, no churn, no hype -- HypePermilleFor
        /// returns 0 unconditionally) and every pre-Spec-E test keeps passing untouched.</summary>
        public MasteryService Mastery { get; }

        /// <summary>SPEC-content-pacing.md §6: opt-in exactly like Identity — null when
        /// the facade was built without a DayCycleConfig. The burnout floor
        /// (MinEffectiveScoreSum) still applies via a defaulted DayCycleConfig even when
        /// Pacing itself is null, which is what keeps ApplyBurnout an exact identity for
        /// every pre-Spec-B post (see PublishPostInternal).</summary>
        public PacingService Pacing { get; }

        /// <summary>Always non-null (defaulted even when the facade was built without a
        /// DayCycleConfig) — the game-clock night gate (bed/REST) needs
        /// WakeTickOfDay/NightStartTickOfDay regardless of whether Pacing exists.</summary>
        public DayCycleConfig DayCycle => _dayCycleCfg;

        private readonly DayCycleConfig _dayCycleCfg;

        /// <summary>SPEC-content-creation.md §7: opt-in exactly like Pacing/Identity --
        /// null when the facade was built without a FormatCatalog, in which case Creation
        /// is always null, BeginCreation()/TryPublishPost(CreationPlan) throw, and every
        /// pre-Spec-C test (legacy TryPublishPost(string)) keeps passing untouched.</summary>
        public FormatCatalog Formats { get; }

        public OpportunityCardCatalog Cards { get; }

        /// <summary>Always non-null (defaulted even when the facade was built without one)
        /// -- CreationSession needs a CreationConfig regardless of whether Formats/Cards
        /// were supplied, mirroring DayCycle's always-defaulted pattern.</summary>
        private readonly Game.Core.Creation.CreationConfig _creationCfg;

        /// <summary>Always non-null (defaulted). Not consumed at runtime by this facade --
        /// format weights are already baked in at Data-&gt;Core mapping time.</summary>
        private readonly Game.Core.Scoring.ScoringConfig _scoringCfg;

        private CreationSession _creationSession;

        /// <summary>Null until BeginCreation() succeeds; always null when Formats is null.</summary>
        public CreationSession Creation => _creationSession;

        /// <summary>SPEC-economy-costs.md §8: always non-null (defaulted to a single free
        /// tier even when the facade was built without a real catalog), mirroring
        /// DayCycle/_creationCfg's always-defaulted pattern.</summary>
        private readonly BudgetTierCatalog _budgetTiers;

        /// <summary>SPEC-economy-income.md §6: opt-in exactly like Milestones/Identity --
        /// null when the facade was built without a HustleCatalog.</summary>
        public HustleService Hustles { get; }

        /// <summary>SPEC-economy-income.md §6: opt-in exactly like Hustles -- null when
        /// the facade was built without a BillConfig.</summary>
        public BillService Bills { get; }

        /// <summary>SPEC-economy-time.md §5.1: opt-in, constructed whenever dayCycle !=
        /// null (the PacingService opt-in precedent) -- null when Pacing itself is null.</summary>
        public DayRolloverService DayRollover { get; }

        public event Action<HustleDef, long, int> HustleWorked;      // def, paid, flavorIndex
        public event Action<long, long> BillPaid;                    // amountPaid, tierAmount
        public event Action<long, long> BillMissed;                  // amountDue, arrearsAfter
        public event Action<int> ConsequenceWeekChanged;             // untilDay, -1 == ended
        public event Action<DaySummary> DayRolled;

        public event Action<ContentPiece> PostPublished;

        /// <summary>SPEC-content-mastery.md §4.3: fired immediately after PostPublished,
        /// only when the post's WasHyped is true.</summary>
        public event Action<ContentPiece> PostHyped;
        public event Action<int, int, int> LikesTicked;     // postIndex, likesThisTick, postTotalLikes
        public event Action<int, int, int> PostDayAdvanced; // postIndex, postDay(1..14), likesThatDay
        public event Action<int, int, int> PostCompleted;   // postIndex, totalLikes, totalFollowersGained
        public event Action<int, int> FollowersChanged;     // newTotal, delta
        public event Action<int> DayAdvanced;               // absoluteDay
        public event Action<int> ClockTicked;               // absoluteTick
        public event Action<long, long> CashChanged;        // newTotal, delta
        public event Action<int, long, long> PostCashEarned; // postIndex, cashThisDay, postTotalCash
        public event Action<string, string> TrendChanged;    // newTopicId, previousTopicId

        /// <summary>SPEC-energy.md §5.4: fired by CatchUp around the offline-advance
        /// span, while there ARE live subscribers (pause-resume, unlike cold boot).</summary>
        public event Action CatchUpStarted;
        public event Action<CatchUpSummary> CatchUpCompleted;

        /// <summary>SPEC-events.md §7: forwarded from EventService. FollowersChanged
        /// (above) already forwards Events.FollowersChanged — no duplicate event.</summary>
        public event Action<EventDef> EventRaised;
        public event Action<EventDef, int, EventEffects> EventResolved; // def, choiceIndex, APPLIED effects
        public event Action<double> NextPostModifierChanged;

        /// <summary>SPEC-milestones.md §4.4: forwarded from MilestoneService.</summary>
        public event Action<MilestoneDef, long> MilestoneClaimed;
        public event Action<MilestoneDef> MilestoneCelebrationPending;

        /// <summary>SPEC-content-identity.md §4: forwarded from IdentityService, fires
        /// once, only on a successful rename.</summary>
        public event Action<string> UsernameChanged;

        /// <summary>SPEC-content-mastery.md §6: forwarded from MasteryService.</summary>
        public event Action<string, int, int> MasteryXpGained;
        public event Action<string, int> MasteryTierUp;
        public event Action<string, string> SpecializationChanged;
        public event Action PivotAnnounced;

        public SimulationFacade(
            GameState state,
            BalanceConfig cfg,
            CreatorProfile profile,
            IEnumerable<TopicDef> topics,
            EconomyConfig eco = null,
            GearCatalog gearCatalog = null,
            TrendConfig trends = null,
            EventCatalog events = null,
            EventConfig eventCfg = null,
            MilestoneCatalog milestones = null,
            IdentityConfig identity = null,
            DayCycleConfig dayCycle = null,
            FormatCatalog formats = null,
            OpportunityCardCatalog cards = null,
            CreationConfig creation = null,
            ScoringConfig scoring = null,
            MasteryConfig mastery = null,
            BudgetTierCatalog budgets = null,
            HustleCatalog hustles = null,
            HustleConfig hustleCfg = null,
            BillConfig bills = null)
        {
            _state = state;
            _cfg = cfg;
            _profile = profile;

            eco ??= EconomyConfig.Default();
            gearCatalog ??= new GearCatalog(Array.Empty<GearDef>());
            trends ??= TrendConfig.Default();

            _topicsById = new Dictionary<string, TopicDef>();
            _topicIdsInOrder = new List<string>();
            foreach (TopicDef t in topics)
            {
                _topicsById[t.Id] = t;
                _topicIdsInOrder.Add(t.Id);
            }

            Wallet = new Wallet(_state);
            Wallet.CashChanged += (newTotal, delta) => CashChanged?.Invoke(newTotal, delta);

            _gearService = new GearService(_state, gearCatalog, Wallet);

            // SPEC-trends.md §8: construction order is pinned so TrendChanged is always
            // observed before this facade re-broadcasts DayAdvanced.
            _clock = new GameClock(cfg.RealSecondsPerGameDay, cfg.TicksPerGameDay);
            if (state.ClockTotalTicks > 0) _clock.RestoreTo(state.ClockTotalTicks);
            _clock.Ticked += tick =>
            {
                _state.ClockTotalTicks = tick;
                ClockTicked?.Invoke(tick);
            };

            Trends = new TrendService(_state.Seed, _clock, _topicIdsInOrder, trends);
            Trends.TrendChanged += (newId, prevId) => TrendChanged?.Invoke(newId, prevId);

            _clock.DayAdvanced += day => DayAdvanced?.Invoke(day);

            _simulator = new PostSimulator(_state, _cfg, _clock, eco, Wallet);
            _simulator.PostLikesTicked += (idx, likes, total) => LikesTicked?.Invoke(idx, likes, total);
            _simulator.PostDayAdvanced += (idx, day, likes) => PostDayAdvanced?.Invoke(idx, day, likes);
            _simulator.PostCompleted += (idx, totalLikes, totalFollowers) => PostCompleted?.Invoke(idx, totalLikes, totalFollowers);
            _simulator.FollowersChanged += (newTotal, delta) => FollowersChanged?.Invoke(newTotal, delta);
            _simulator.PostCashEarned += (idx, cashDay, postTotal) => PostCashEarned?.Invoke(idx, cashDay, postTotal);

            // SPEC-events.md §7: constructed AFTER PostSimulator, subscribes
            // clock.DayAdvanced LAST (EventService's ctor) — pinned construction order,
            // extending SPEC-trends.md §8's ordering. Test 25b.
            if (events != null)
            {
                eventCfg ??= EventConfig.Default();
                Events = new EventService(_state, events, eventCfg, _clock);
                Events.EventRaised += def => EventRaised?.Invoke(def);
                Events.EventResolved += (def, idx, effects) => EventResolved?.Invoke(def, idx, effects);
                Events.NextPostModifierChanged += mult => NextPostModifierChanged?.Invoke(mult);
                Events.FollowersChanged += (newTotal, delta) => FollowersChanged?.Invoke(newTotal, delta);
            }

            // SPEC-milestones.md §4.4: constructed LAST (after EventService), extending
            // the pinned construction order of SPEC-trends.md §8 / SPEC-events.md §7.
            if (milestones != null)
            {
                Milestones = new MilestoneService(_state, milestones, Wallet);
                Milestones.MilestoneClaimed += (d, c) => MilestoneClaimed?.Invoke(d, c);
                Milestones.PendingCelebrationChanged += d => MilestoneCelebrationPending?.Invoke(d);

                // THE hook: this facade's own FollowersChanged is the single funnel for
                // post-day conversion, event effects (§3.2) and catch-up (F0.1).
                // Subscribing here, inside the ctor, makes this handler the FIRST
                // subscriber — external subscribers attach later — so a claim's
                // CashChanged always lands before the UI's follower handler runs.
                FollowersChanged += (total, _) => Milestones.Evaluate(total);
            }

            // SPEC-content-identity.md §4: constructed LAST (after MilestoneService),
            // extending the pinned construction order precedent.
            if (identity != null)
            {
                Identity = new IdentityService(_state, _clock, identity);
                Identity.UsernameChanged += name => UsernameChanged?.Invoke(name);
            }

            // SPEC-content-pacing.md §6: _dayCycleCfg is ALWAYS defaulted (even when
            // dayCycle is null) so PublishPostInternal's burnout floor
            // (MinEffectiveScoreSum) is always available; Pacing itself stays null
            // unless a real DayCycleConfig was supplied — that null is what
            // Pacing_OptOut (test 10) asserts.
            _dayCycleCfg = dayCycle ?? DayCycleConfig.Default();
            if (dayCycle != null)
            {
                Pacing = new PacingService(_state, _clock, dayCycle);
            }

            // SPEC-content-creation.md §7: Formats/Cards stay exactly as supplied (null
            // means Creation is unavailable); CreationConfig/ScoringConfig are always
            // defaulted, mirroring DayCycle's always-defaulted pattern.
            Formats = formats;
            Cards = cards;
            _creationCfg = creation ?? Game.Core.Creation.CreationConfig.Default();
            _scoringCfg = scoring ?? Game.Core.Scoring.ScoringConfig.Default();

            // SPEC-content-mastery.md §6 (FLAG E1): constructed LAST (after Milestones,
            // Identity, Pacing, Formats/Cards/CreationConfig/ScoringConfig), extending the
            // pinned construction order precedent -- so the milestone handler stays the
            // FIRST subscriber of this facade's own FollowersChanged funnel. Passes
            // itself (Mastery) as the IMasteryProvider into CreationSession.
            if (mastery != null)
            {
                Mastery = new MasteryService(_state, _clock, mastery, _topicIdsInOrder);
                Mastery.MasteryXpGained += (id, gained, total) => MasteryXpGained?.Invoke(id, gained, total);
                Mastery.MasteryTierUp += (id, tier) => MasteryTierUp?.Invoke(id, tier);
                Mastery.SpecializationChanged += (newId, prevId) => SpecializationChanged?.Invoke(newId, prevId);
                Mastery.PivotAnnounced += () => PivotAnnounced?.Invoke();
                Mastery.FollowersChanged += (total, delta) => FollowersChanged?.Invoke(total, delta);
            }

            // SPEC-economy-costs.md §8: always non-null, mirroring DayCycle/_creationCfg.
            // A single free tier when no real catalog was supplied -- every consumer
            // still resolves Cost == 0, BonusPoints == 0, exactly the pre-Spec-A world.
            _budgetTiers = budgets ?? BudgetTierCatalog.FreeOnly();

            // SPEC-economy-income.md §6: constructed LAST (after Mastery), extending the
            // pinned construction-order precedent.
            if (hustles != null)
            {
                hustleCfg ??= HustleConfig.Default();
                Hustles = new HustleService(_state, _clock, Wallet, hustles, hustleCfg, () => _creationSession != null);
                Hustles.HustleWorked += (def, paid, flavorIndex) => HustleWorked?.Invoke(def, paid, flavorIndex);
            }

            // SPEC-economy-income.md §6 / SPEC-economy-time.md §5.3: BillService is
            // constructed AFTER MasteryService (and Hustles, which never subscribes
            // clock.DayAdvanced) and subscribes clock.DayAdvanced BEFORE
            // DayRolloverService -- so a bill charge's CashChanged always lands inside
            // the summary DayRolloverService is about to build for the same boundary.
            if (bills != null)
            {
                Bills = new BillService(_state, _clock, Wallet, bills, () => _creationSession != null);
                Bills.BillPaid += (paid, tier) => BillPaid?.Invoke(paid, tier);
                Bills.BillMissed += (due, arrears) => BillMissed?.Invoke(due, arrears);
                Bills.ConsequenceWeekChanged += until => ConsequenceWeekChanged?.Invoke(until);
            }

            // SPEC-economy-time.md §5.1/§5.3: constructed LAST in the whole chain --
            // subscribes clock.DayAdvanced after every other DayAdvanced subscriber above
            // (Trends, Events, Mastery, Bills), and wallet.CashChanged as the single
            // accumulation point for every cash flow in the game (hustle pay, post
            // payouts, gear purchases, budget spend, bills). Opt-in on dayCycle, the
            // PacingService precedent -- _dayCycleCfg is always non-null, but a real
            // DayRolloverService only exists when a real DayCycleConfig was supplied.
            if (dayCycle != null)
            {
                DayRollover = new DayRolloverService(_state, _clock, Wallet, _cfg, () => _creationSession != null);
                DayRollover.DayRolled += summary => DayRolled?.Invoke(summary);
            }

            foreach (ContentPiece p in _state.Posts)
            {
                _simulator.RegisterPost(p);
            }
        }

        /// <summary>
        /// SPEC-economy-time.md §3.1: the energy gate is gone — every attempt succeeds
        /// unconditionally (money gates creation quality now, Spec A; nothing here
        /// blocks a publish this dispatch).
        /// </summary>
        public PublishAttempt TryPublishPost(string topicId)
        {
            ContentPiece piece = PublishPostInternal(topicId);
            return new PublishAttempt(true, piece, PublishBlockReason.None, 0);
        }

        /// <summary>Unchanged signature: delegates to TryPublishPost, throwing if a
        /// future block reason ever fires (none does this dispatch).</summary>
        public ContentPiece PublishPost(string topicId)
        {
            PublishAttempt attempt = TryPublishPost(topicId);
            if (!attempt.Success)
            {
                throw new InvalidOperationException(
                    $"Cannot publish '{topicId}': {attempt.Reason} (short {attempt.Shortfall}).");
            }
            return attempt.Piece;
        }

        /// <summary>SPEC-content-creation.md §7: throws if Formats wasn't supplied at
        /// construction, or a session is already active.</summary>
        public CreationSession BeginCreation()
        {
            if (Formats == null)
            {
                throw new InvalidOperationException("SimulationFacade was constructed without a FormatCatalog -- Creation is unavailable.");
            }
            if (_creationSession != null)
            {
                throw new InvalidOperationException("A creation session is already active.");
            }

            int postIndex = _state.NextPostIndex;
            _creationSession = new CreationSession(
                _state, _creationCfg, Formats, Cards,
                Mastery, // null (=> tier 0) when this facade was built without a MasteryConfig.
                _gearService.CurrentEffortModifiers,
                _cfg, _topicsById, Trends.IsTrending, postIndex, _state.Seed, _budgetTiers);
            return _creationSession;
        }

        /// <summary>SPEC-content-creation.md §7: the single choke point pairing a stage
        /// commit with its tick -- Presentation never calls Pacing.AdvanceStage directly,
        /// so the two can't desync. False (no-op) when no session is active.</summary>
        public bool CommitCreationStage()
        {
            if (_creationSession == null) return false;

            int stageIndex = (int)_creationSession.Stage;
            bool committed = _creationSession.Commit();
            if (committed && stageIndex >= 0 && stageIndex <= 2)
            {
                // SPEC-content-gear.md §7: the PC editing-speed mechanic -- the reduction
                // is sourced here, at the single choke point, from GearService's cached
                // aggregate.
                Pacing?.AdvanceStage(stageIndex, _gearService.CurrentEffortModifiers.StageTickReduction);
            }
            return committed;
        }

        /// <summary>SPEC-content-pacing.md §5 (binding): the session is simply dropped.
        /// No GameState mutation, no energy spent, committed ticks stand.</summary>
        /// <summary>SPEC-content-pacing.md §5 (binding): the session is simply dropped.
        /// SPEC-economy-time.md §5.1/test 10: DayRollover.SessionEnded() still fires (a
        /// killed session also flushes a deferred day-summary toast) -- unlike
        /// BillService, which deliberately self-heals on the NEXT DayAdvanced instead.</summary>
        public void CancelCreation()
        {
            _creationSession = null;
            DayRollover?.SessionEnded();
        }

        /// <summary>SPEC-content-creation.md §7 / SPEC-economy-costs.md §3: the new
        /// plan-based publish path. Throws if Formats wasn't supplied at construction
        /// (mirrors BeginCreation). Charge order is pinned: Wallet.TrySpend(cost) FIRST,
        /// before any state is touched -- a refused publish mutates nothing, consumes no
        /// RNG, raises no events.</summary>
        public PublishAttempt TryPublishPost(CreationPlan plan)
        {
            if (Formats == null)
            {
                throw new InvalidOperationException("SimulationFacade was constructed without a FormatCatalog -- Creation is unavailable.");
            }

            FormatDef format = (!string.IsNullOrEmpty(plan.FormatId) && Formats.TryGet(plan.FormatId, out FormatDef f))
                ? f
                : FormatDef.Fallback;
            BudgetTierDef tier = (!string.IsNullOrEmpty(plan.BudgetTierId) && _budgetTiers.TryGet(plan.BudgetTierId, out BudgetTierDef t))
                ? t
                : _budgetTiers.Free;
            long cost = CreationCost.For(format, tier);

            if (!Wallet.TrySpend(cost))
            {
                long shortfall = cost - Wallet.Cash;
                int shortfallInt = shortfall > int.MaxValue ? int.MaxValue : (int)shortfall;
                return new PublishAttempt(false, null, PublishBlockReason.InsufficientFunds, shortfallInt);
            }

            ContentPiece piece = PublishPostInternal(plan, format, tier);
            _creationSession = null;
            DayRollover?.SessionEnded();
            Bills?.SessionEnded();
            return new PublishAttempt(true, piece, PublishBlockReason.None, 0);
        }

        /// <summary>
        /// Generates scores + like curve deterministically from the per-post RNG stream,
        /// stamps PublishTickAbsolute at the current clock tick, and registers the post
        /// for tick-driven simulation. Followers snapshot is taken here and never re-read.
        /// </summary>
        private ContentPiece PublishPostInternal(string topicId)
        {
            if (!_topicsById.TryGetValue(topicId, out TopicDef topic))
            {
                throw new ArgumentException($"Unknown topic id: {topicId}", nameof(topicId));
            }

            int postIndex = _state.NextPostIndex++;
            ulong postSeed = CreationRng.PostSeed(_state.Seed, postIndex);
            var rng = new DeterministicRng(postSeed);

            ScoreTriple scores = ScoreGenerator.Generate(_state, topic, _profile, _cfg, _gearService.CurrentModifiers, ref rng);
            double u5 = rng.NextDouble();

            // SPEC-content-scores.md §5: mean-fill Production/Engagement from this
            // piece's own Creativity/Freshness/Visuals -- same formula the save-side
            // migration/read path uses for a legacy post, so an in-session legacy-path
            // publish is never left with meaningless zeros.
            int mean = (int)MathUtil.RoundHalfAway((scores.Creativity + scores.Freshness + scores.Visuals) / 3.0);

            return BuildAndRegisterPiece(
                topicId, postIndex,
                scores.Creativity, scores.Freshness, scores.Visuals, mean, mean,
                "", "",
                scores.Sum, u5,
                _budgetTiers.Free, "", 0);
        }

        /// <summary>SPEC-content-creation.md §5/§6/§7: the new plan-based path. Draws
        /// craft jitter from its own disjoint stream (craftSeed), evaluates the pure
        /// CreationScoring.Evaluate, then discards exactly 4 draws from the (unchanged)
        /// postSeed before drawing u5 -- stream-position preservation, DO NOT REMOVE
        /// (tests C15/C16: RngFactor is bit-identical to the legacy path at the same
        /// postIndex).</summary>
        private ContentPiece PublishPostInternal(CreationPlan plan, FormatDef format, BudgetTierDef tier)
        {
            if (!_topicsById.TryGetValue(plan.TopicId, out TopicDef topic))
            {
                throw new ArgumentException($"Unknown topic id: {plan.TopicId}", nameof(plan));
            }

            int postIndex = _state.NextPostIndex++;

            ulong craftSeed = CreationRng.CraftSeed(_state.Seed, postIndex);
            var craftRng = new DeterministicRng(craftSeed);
            double[] jitter = CreationScoring.DrawJitter(ref craftRng);

            OpportunityCardDef chosenCard = null;
            if (!string.IsNullOrEmpty(plan.PolishCardId))
            {
                Cards?.TryGet(plan.PolishCardId, out chosenCard);
            }

            int masteryTier = Mastery?.TierFor(plan.TopicId) ?? 0;

            // SPEC-economy-costs.md §2.4: every consumer of gear's effort modifiers now
            // reads gear.Plus(tier.ToEffortModifiers()) -- the "preview never lies"
            // invariant means the score CreationSession.PreviewScores() showed must be
            // exactly what publishes.
            EffortModifiers effectiveGear = _gearService.CurrentEffortModifiers.Plus(tier.ToEffortModifiers());
            var ctx = new CreationContext(topic, format, masteryTier, effectiveGear, postIndex, _state.Seed);
            ScoreSet scoreSet = CreationScoring.Evaluate(plan, _state, ctx, _creationCfg, _cfg, chosenCard, jitter);

            int scoreSumRaw = ScoreWeighting.ScoreSum(scoreSet, format.Weights);

            ulong postSeed = CreationRng.PostSeed(_state.Seed, postIndex);
            var rng = new DeterministicRng(postSeed);
            for (int i = 0; i < 4; i++) rng.NextDouble(); // stream-position preservation — DO NOT REMOVE
            double u5 = rng.NextDouble();

            ContentPiece piece = BuildAndRegisterPiece(
                plan.TopicId, postIndex,
                scoreSet.Creativity, scoreSet.Freshness, scoreSet.Visuals, scoreSet.Production, scoreSet.Engagement,
                plan.FormatId ?? "", plan.PolishCardId ?? "",
                scoreSumRaw, u5,
                tier, tier.Id, chosenCard?.ReachPercent ?? 0);

            // SPEC-content-creation.md §4.4: pushed at publish, with the CHOSEN id only
            // (a declined card stays offerable).
            if (!string.IsNullOrEmpty(plan.PolishCardId))
            {
                _state.RecentCardIds.Insert(0, plan.PolishCardId);
                if (_state.RecentCardIds.Count > _creationCfg.CardHistoryLength)
                {
                    _state.RecentCardIds.RemoveRange(_creationCfg.CardHistoryLength, _state.RecentCardIds.Count - _creationCfg.CardHistoryLength);
                }
            }

            return piece;
        }

        /// <summary>The shared tail for both publish paths: burnout, like curve, trend/
        /// boost attribution, ContentPiece assembly, and registration. Behavior-preserving
        /// refactor of the pre-Spec-C legacy body -- same formulas, same order.</summary>
        private ContentPiece BuildAndRegisterPiece(
            string topicId,
            int postIndex,
            int creativity,
            int freshness,
            int visuals,
            int production,
            int engagement,
            string formatId,
            string polishCardId,
            int scoreSumRaw,
            double u5,
            BudgetTierDef budgetTier,
            string budgetTierIdForSave,
            int cardReachPercent)
        {
            TopicDef topic = _topicsById[topicId];

            // SPEC-content-pacing.md §4/§6: burnout tax, evaluated AFTER the u5 draw so
            // the RNG stream is byte-identical whether or not Pacing is configured (the
            // trend/boost precedent). permille is 1000 (no-op) when Pacing is null, and
            // ApplyBurnout(raw, 1000, MinEffectiveScoreSum) is an exact identity for
            // every legacy score sum (minimum possible raw sum is 3, equal to the floor).
            // SPEC-economy-income.md §6: the one-line consequence-permille composition,
            // evaluated in the same place (after the u5 draw) so the RNG stream is
            // byte-identical whether or not Bills is configured -- the burnout/trend/
            // boost precedent. 1000 (no-op) when Bills is null or the week is clear.
            bool wasConsequenceWeek = Bills?.IsConsequenceWeek ?? false;
            int permille = (Pacing?.NextPostScorePermille ?? 1000) * (Bills?.ConsequencePermille ?? 1000) / 1000;
            int scoreSum = PacingService.ApplyBurnout(scoreSumRaw, permille, _dayCycleCfg.MinEffectiveScoreSum);
            double m = LikeCurve.QualityMultiplier(scoreSum, _cfg);
            double r = LikeCurve.Reach(_state.Followers, topic.AudienceScale, _cfg);
            double x = LikeCurve.RngFactor(u5, _cfg);

            // SPEC-trends.md §8: trend evaluation happens after the u5 draw, so it never
            // touches the post RNG stream. Locked into the post at publish (§1.6) — never
            // re-evaluated as the trend rotates.
            double trendMul = Trends.MultiplierFor(topicId);
            bool onTrend = trendMul > 1.0;

            // SPEC-events.md §3.3/§7: consumed AFTER the u5 draw (draw order untouched),
            // exactly once per published post.
            double boost = Events?.ConsumeNextPostMultiplier() ?? 1.0;
            boost *= 1.0 + cardReachPercent / 100.0;

            // SPEC-economy-costs.md §5.2: exactly ONE NextDouble() drawn per publish,
            // unconditionally, on BOTH publish overloads -- the hype-draw discipline
            // applied verbatim. Own disjoint stream (BudgetRng), so the draw is a pure
            // function of postIndex, independent of every player choice. The legacy path
            // always resolves budgetTier to the free tier, whose single outcome is +0%,
            // so boost is multiplied by exactly 1.0 there (exact in IEEE-754) --
            // legacy-path bit-identity is preserved by construction.
            ulong budgetSeed = BudgetRng.Seed(_state.Seed, postIndex);
            var budgetRng = new DeterministicRng(budgetSeed);
            double budgetU = budgetRng.NextDouble();
            int budgetOutcomeIndex = BudgetOutcome.Select(budgetU, budgetTier);
            int budgetReachPercent = BudgetOutcome.ReachPercent(budgetTier, budgetOutcomeIndex);
            boost *= 1.0 + budgetReachPercent / 100.0;

            int boostBonusPercent = (int)MathUtil.RoundHalfAway((boost - 1.0) * 100.0);

            // SPEC-content-mastery.md §4: exactly ONE hype draw per publish,
            // unconditionally (even when Mastery is null or the permille is 0), so the
            // stream is a pure fn of postIndex regardless of whether hype is possible.
            // Drawn from its own disjoint stream -- never perturbs postSeed/craftSeed/
            // cardSeed.
            ulong hypeSeed = HypeRng.Seed(_state.Seed, postIndex);
            var hypeRng = new DeterministicRng(hypeSeed);
            double hypeU = hypeRng.NextDouble();
            int hypePermille = Mastery?.HypePermilleFor(scoreSum, onTrend, topicId) ?? 0;
            bool hyped = (hypeU * 1000.0) < hypePermille;
            double hypeMul = hyped ? Mastery.HypeReachMultiplier : 1.0;

            int total = LikeCurve.ComputeTotal(m, r, x, trendMul, boost, hypeMul);
            int baseline = onTrend ? LikeCurve.ComputeTotal(m, r, x, 1.0, boost, hypeMul) : total;
            int trendBonusLikes = onTrend ? Math.Max(0, total - baseline) : 0;

            int hypeBonusLikes = 0;
            if (hyped)
            {
                int noHype = LikeCurve.ComputeTotal(m, r, x, trendMul, boost, 1.0);
                hypeBonusLikes = Math.Max(0, total - noHype);
            }

            int[] dailyLikes = LikeCurve.SplitDaily(total, _cfg.CurveWeightsPerMille);
            int[] tickLikes = LikeCurve.SplitTicks(dailyLikes, _cfg.TicksPerGameDay);

            var piece = new ContentPiece
            {
                PostIndex = postIndex,
                TopicId = topicId,
                Creativity = creativity,
                Freshness = freshness,
                Visuals = visuals,
                Production = production,
                Engagement = engagement,
                FormatId = formatId,
                PolishCardId = polishCardId,
                ScoreSum = scoreSum,
                RngFactor = x,
                PublishTickAbsolute = _clock.TotalTicks,
                TotalLikesTarget = total,
                DailyLikes = dailyLikes,
                TickLikes = tickLikes,
                LikesSoFar = 0,
                FollowersGained = 0,
                PendingFollowerFraction = 0.0,
                WasOnTrend = onTrend,
                TrendBonusLikes = trendBonusLikes,
                WasHyped = hyped,
                HypeBonusLikes = hypeBonusLikes,
                DaysCompleted = 0,
                BoostBonusPercent = boostBonusPercent,
                BurnoutPermille = permille,
                BudgetTierId = budgetTierIdForSave,
                BudgetOutcomeIndex = budgetOutcomeIndex,
                WasConsequenceWeek = wasConsequenceWeek,
            };

            _state.RecentTopicIds.Insert(0, topicId);
            if (_state.RecentTopicIds.Count > _cfg.TopicHistoryLength)
            {
                _state.RecentTopicIds.RemoveRange(_cfg.TopicHistoryLength, _state.RecentTopicIds.Count - _cfg.TopicHistoryLength);
            }

            _state.Posts.Add(piece);
            _simulator.RegisterPost(piece);

            // SPEC-content-mastery.md §6: the pinned publish-path tail, on BOTH publish
            // overloads (this method is their shared tail) -- PostPublished -> PostHyped
            // (if hyped) -> Mastery XP -> Mastery churn -> Events.OnPostPublished. Mastery
            // is a game system, not a scoring system: with Mastery == null every one of
            // the pre-Spec-E tests is untouched.
            PostPublished?.Invoke(piece);
            if (piece.WasHyped) PostHyped?.Invoke(piece);

            Mastery?.GrantXp(topicId, scoreSumRaw);
            piece.OffSpecChurn = Mastery?.ApplyOffSpecChurn(topicId) ?? 0;

            Events?.OnPostPublished(postIndex);
            return piece;
        }

        public void Advance(double realDeltaSeconds)
        {
            _clock.Advance(realDeltaSeconds);
        }

        /// <summary>
        /// SPEC-energy.md §5: offline catch-up. Fires CatchUpStarted/CatchUpCompleted
        /// around the advance so a live UI (pause-resume) can suppress per-post events
        /// while it runs — callers with no live subscribers (cold boot) get the same
        /// events, they are simply unobserved. Delegates to OfflineCatchUp.Apply, which
        /// is a pure function of (state, elapsedRealMs) — see its own header.
        /// </summary>
        public CatchUpSummary CatchUp(long elapsedRealMs)
        {
            CatchUpStarted?.Invoke();

            // SPEC-economy-time.md §5.5 edge case 1: zero day-summary toasts fire across
            // a catch-up span, however many day boundaries it crosses -- the "Welcome
            // Back" SummaryCardView already IS the multi-day summary. Set/cleared here
            // (the single choke point both cold-boot and pause-resume catch-up already
            // funnel through) rather than duplicated in two Presentation callers.
            if (DayRollover != null) DayRollover.Suppressed = true;
            try
            {
                CatchUpSummary summary = OfflineCatchUp.Apply(this, elapsedRealMs);
                CatchUpCompleted?.Invoke(summary);
                return summary;
            }
            finally
            {
                if (DayRollover != null) DayRollover.Suppressed = false;
            }
        }
    }
}
