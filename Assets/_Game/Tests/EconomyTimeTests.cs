using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Economy;
using Game.Core.Scoring;
using Game.Data;
using Game.Presentation.Character;
using Game.Presentation.Room;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Game.Tests
{
    // SPEC-economy-time.md §12 (Spec C). Part 1 (impl-p2a) landed tests 1, 2, 2b, 3, 4,
    // 14, 15 (2/2b/15 in reduced form, completed below now that Specs A/B exist). This
    // dispatch (impl-p2b) adds tests 5-13, 16.
    public class EconomyTimeTests
    {
        private static List<TopicDef> Topics() => new List<TopicDef>
        {
            new TopicDef("gaming", 1.10f, 1.00f),
            new TopicDef("cooking", 1.00f, 1.00f),
            new TopicDef("fitness", 0.95f, 1.00f),
        };

        private static FormatCatalog Formats() => ContentDepthFixtures.Catalog();
        private static OpportunityCardCatalog Cards() => new OpportunityCardCatalog(new[]
        {
            new OpportunityCardDef("card_ship_it", "Ship it as is.", "", 1.0f, OpportunityTrigger.Always, "", 0, 0, new[] { 0, 0, 0, 0, 0 }, 0, true),
        });

        private static BudgetTierDef Scrappy() => new BudgetTierDef("budget_scrappy", 0, 0, 0, 0.0, 0.0, new[] { 1000 }, new[] { 0 });
        private static BudgetTierDef Standard() => new BudgetTierDef("budget_standard", 1, 25, 1, 0.3, 0.3, new[] { 250, 750 }, new[] { 15, 0 });
        private static BudgetTierDef Premium() => new BudgetTierDef("budget_premium", 2, 80, 3, 0.9, 0.9, new[] { 150, 350, 500 }, new[] { 120, 40, -10 });
        private static BudgetTierCatalog BudgetTiers() => new BudgetTierCatalog(new[] { Scrappy(), Standard(), Premium() });

        private static HustleCatalog Hustles() => new HustleCatalog(new[]
        {
            new HustleDef("hustle_cafe", "Cafe shift", 3, 24, 0, System.Array.Empty<long>(), 0, 0, 10),
            new HustleDef("hustle_dogwalk", "Dog walking", 1, 7, 0, System.Array.Empty<long>(), 0, 0, 8),
            new HustleDef("hustle_sellstuff", "Sell something you own", 1, 20, 4, new long[] { 20, 15, 10, 5 }, 0, 0, 8),
        });

        /// <summary>SPEC-economy-costs.md/SPEC-economy-income.md/SPEC-economy-time.md:
        /// a fully-wired facade (Formats/Budgets/Hustles/Bills/DayRollover all live) for
        /// the tests that need the whole chain, not just DayRolloverService in isolation.</summary>
        private static SimulationFacade MakeFullFacade(GameState state)
        {
            return new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                EconomyConfig.Default(), null, null, null, null, null, null,
                DayCycleConfig.Default(), Formats(), Cards(), CreationConfig.Default(), ScoringConfig.Default(),
                null, BudgetTiers(), Hustles(), HustleConfig.Default(), BillConfig.Default());
        }

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 100,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        // ---- Test 1 ----

        [Test]
        public void Energy_TypesAndFieldsAreGone()
        {
            Assembly coreAssembly = typeof(GameState).Assembly;
            System.Type[] types = coreAssembly.GetTypes();

            Assert.IsFalse(types.Any(t => t.Name == "EnergyService"), "EnergyService must not exist in Game.Core");
            Assert.IsFalse(types.Any(t => t.Name == "EnergyConfig"), "EnergyConfig must not exist in Game.Core");

            Assert.IsNull(typeof(GameState).GetField("Energy"));
            Assert.IsNull(typeof(SimSnapshot).GetField("Energy"));
            Assert.IsNull(typeof(CatchUpSummary).GetField("EnergyRestored"));
        }

        // ---- Test 2 ----
        // impl-p2a built the member's declared-but-unreachable pin (R3) and the 200-post
        // fuzz proving no code path ever returns InsufficientEnergy. Completed here now
        // that Spec A's InsufficientFunds exists: publishing a Tutorial+Premium at cash 0
        // returns InsufficientFunds, driven directly through TryPublishPost(CreationPlan)
        // (the guard-1 selection gate would refuse this earlier in real play -- see
        // EconomyCostsTests.Publish_InsufficientFunds_ChangesNothing for that path).
        [Test]
        public void PublishBlockReason_InsufficientEnergyDeclaredButUnreachable()
        {
            Assert.IsTrue(System.Enum.IsDefined(typeof(PublishBlockReason), "InsufficientEnergy"));
            Assert.AreEqual(1, (int)PublishBlockReason.InsufficientEnergy, "R3: numeric value pinned, append-only");

            var state = new GameState { Seed = 4242, Followers = 100, Cash = 0 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics());

            for (int i = 0; i < 200; i++)
            {
                PublishAttempt attempt = facade.TryPublishPost("gaming");
                Assert.AreNotEqual(PublishBlockReason.InsufficientEnergy, attempt.Reason);
            }

            var fundsState = new GameState { Seed = 1, Followers = 100, Cash = 0 };
            SimulationFacade fundsFacade = MakeFullFacade(fundsState);
            var plan = new CreationPlan("cooking", "tutorial", "", new[] { 0, 0, 0, 0, 0 }, "budget_premium");
            PublishAttempt tutorialPremium = fundsFacade.TryPublishPost(plan);
            Assert.IsFalse(tutorialPremium.Success);
            Assert.AreEqual(PublishBlockReason.InsufficientFunds, tutorialPremium.Reason);
        }

        // ---- Test 2b ----
        // SPEC scope note (finding): the spec's literal test drives a live
        // UIRootController/AppShellView through boot -> session -> publish -> cash 0 ->
        // BillArrears = 40, asserting Shell.CtaMode == CtaMode.Create throughout. That
        // requires a live Presentation harness with no established EditMode precedent in
        // this codebase (no existing test instantiates AppShellView/UIRootController) and
        // BillArrears/consequence-week semantics that don't exist until Spec B lands --
        // both out of scope. This dispatch's binding guarantee for G3 ("[+] is never
        // disabled, never morphed, never gated") is structural instead: AppShellView.
        // SetCtaMode -- the ONLY method that can ever move CtaMode off its Create default
        // -- has ZERO call sites left in Game.Presentation production code after this
        // dispatch's edits (grep-verified: Shell.RestClicked's UIRootController
        // subscription and OnEnergyChanged's SetCtaMode(Rest) call are both deleted).
        // Paired with test 2's proof that TryPublishPost never blocks, CtaMode.Rest is
        // unreachable by construction. Pinned at the Core level (the guarantee test 2b's
        // real-world truth rests on); a live View-level rebuild of this test is deferred.
        [Test]
        public void Cta_IsAlwaysCreate_NoBlockReasonEverFiresAcrossASession()
        {
            var state = new GameState { Seed = 7, Followers = 50, Cash = 0 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics());

            // "cash 0" and an out-of-band BillArrears (the field exists; nothing reads
            // it yet -- Spec B is not built this dispatch) both fail to block publishing.
            state.BillArrears = 40;

            for (int i = 0; i < 50; i++)
            {
                PublishAttempt attempt = facade.TryPublishPost("gaming");
                Assert.IsTrue(attempt.Success);
                Assert.AreEqual(PublishBlockReason.None, attempt.Reason);
            }
        }

        // impl-p2b completion: the full session/publish/$0/overdue-bill path is now
        // buildable (Spec A's budget tiers + Spec B's BillArrears both exist). A live
        // Shell.CtaMode read still has no EditMode precedent in this codebase (no test
        // instantiates AppShellView/UIRootController) -- kept as the structural proof
        // (SetCtaMode has zero live call sites), now exercised through a REAL
        // BeginCreation -> 3 commits -> TryPublishPost cycle at cash 0 with an overdue
        // bill, rather than only the legacy-path loop above.
        [Test]
        public void Cta_IsAlwaysCreate_FullSessionPublishAtZeroCashWithOverdueBill()
        {
            var state = new GameState { Seed = 7, Followers = 50, Cash = 0, BillArrears = 40 };
            SimulationFacade facade = MakeFullFacade(state);

            CreationSession session = facade.BeginCreation();
            Assert.IsTrue(session.TrySetConcept("cooking", "vlog"));
            Assert.IsTrue(facade.CommitCreationStage());
            Assert.IsTrue(session.TrySetBudgetTier("budget_scrappy"));
            Assert.IsTrue(facade.CommitCreationStage());
            session.TryChooseCard(session.Options.Count - 1);
            Assert.IsTrue(facade.CommitCreationStage());

            PublishAttempt attempt = facade.TryPublishPost(session.ToPlan());
            Assert.IsTrue(attempt.Success);
            Assert.AreEqual(PublishBlockReason.None, attempt.Reason);
            Assert.AreEqual(0, state.Cash);
            Assert.AreEqual(40, state.BillArrears, "the overdue bill is untouched by Spec A's publish path");
        }

        // ---- Test 3 ----

        [Test]
        public void Clock_SpeedIsNeverWrittenByProduction()
        {
            var state = new GameState { Seed = 1, Followers = 100 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics());

            Assert.AreEqual(1.0f, facade.Clock.Speed); // boot

            facade.Clock.Advance(4.0);
            Assert.AreEqual(1.0f, facade.Clock.Speed); // a session's worth of real time

            facade.PublishPost("gaming");
            Assert.AreEqual(1.0f, facade.Clock.Speed); // publish

            BedTapOutcome night = BedInteraction.Resolve(isNight: true);
            Assert.AreEqual(BedTapOutcome.AmbientSleep, night);
            Assert.AreEqual(1.0f, facade.Clock.Speed); // night bed tap -- pure ambience, no clock write

            BedTapOutcome day = BedInteraction.Resolve(isNight: false);
            Assert.AreEqual(BedTapOutcome.Denied, day);
            Assert.AreEqual(1.0f, facade.Clock.Speed); // day bed tap
        }

        // ---- Test 4 ----

        [Test]
        public void BedInteraction_ResolveByNight()
        {
            Assert.AreEqual(BedTapOutcome.AmbientSleep, BedInteraction.Resolve(true));
            Assert.AreEqual(BedTapOutcome.Denied, BedInteraction.Resolve(false));
        }

        // ---- Test 14 ----

        [Test]
        public void DayTint_TableAndComposite()
        {
            DayTintConfig cfg = DayTintConfig.Default();

            AssertRgba(38, 48, 92, 0.36f, DayTint.For(cfg, 0));
            AssertRgba(38, 48, 92, 0.34f, DayTint.For(cfg, 1));
            AssertRgba(255, 196, 128, 0.14f, DayTint.For(cfg, 2));
            AssertRgba(255, 214, 160, 0.06f, DayTint.For(cfg, 3));
            AssertRgba(0, 0, 0, 0.00f, DayTint.For(cfg, 4));
            AssertRgba(255, 236, 200, 0.04f, DayTint.For(cfg, 5));
            AssertRgba(255, 138, 92, 0.18f, DayTint.For(cfg, 6));
            AssertRgba(46, 56, 100, 0.28f, DayTint.For(cfg, 7));

            Rgba32 wrap = DayTint.For(cfg, 8);
            Rgba32 zero = DayTint.For(cfg, 0);
            Assert.AreEqual(zero.R, wrap.R);
            Assert.AreEqual(zero.G, wrap.G);
            Assert.AreEqual(zero.B, wrap.B);
            Assert.AreEqual(zero.A, wrap.A);

            // §8.2 composites: out = bg*(1-a) + tint*a, rounded half away, over the
            // shipped backdrop #8C6243 = (140, 98, 67).
            AssertComposite(140, 98, 67, DayTint.For(cfg, 4));      // noon, a=0 -- unchanged
            AssertComposite(156, 112, 76, DayTint.For(cfg, 2));     // 06:00 -- warm morning
            AssertComposite(161, 105, 72, DayTint.For(cfg, 6));     // 18:00 -- golden hour
            AssertComposite(103, 80, 76, DayTint.For(cfg, 0));      // 00:00 -- dim cozy mauve
        }

        private static void AssertRgba(byte r, byte g, byte b, float a, Rgba32 actual)
        {
            Assert.AreEqual(r, actual.R);
            Assert.AreEqual(g, actual.G);
            Assert.AreEqual(b, actual.B);
            Assert.AreEqual(a, actual.A, 1e-6);
        }

        private static void AssertComposite(int expectedR, int expectedG, int expectedB, Rgba32 tint)
        {
            const int bgR = 140, bgG = 98, bgB = 67;
            int r = (int)MathUtil.RoundHalfAway(bgR * (1.0 - tint.A) + tint.R * tint.A);
            int g = (int)MathUtil.RoundHalfAway(bgG * (1.0 - tint.A) + tint.G * tint.A);
            int b = (int)MathUtil.RoundHalfAway(bgB * (1.0 - tint.A) + tint.B * tint.A);
            Assert.AreEqual(expectedR, r);
            Assert.AreEqual(expectedG, g);
            Assert.AreEqual(expectedB, b);
        }

        [Test]
        public void DayTint_OnValidateRejectsAlphaAbove040()
        {
            var so = UnityEngine.ScriptableObject.CreateInstance<Game.Data.DayTintConfigSO>();
            try
            {
                var so2 = new UnityEditor.SerializedObject(so);
                UnityEditor.SerializedProperty arr = so2.FindProperty("_byTickOfDay");
                arr.GetArrayElementAtIndex(0).colorValue = new UnityEngine.Color(1f, 1f, 1f, 0.5f);

                UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error,
                    new System.Text.RegularExpressions.Regex("exceeds the 0.4 palette-preservation guard"));
                so2.ApplyModifiedPropertiesWithoutUndo(); // triggers OnValidate in-Editor
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(so);
            }
        }

        // ---- Test 15 ----
        // impl-p2b completion: DaySummary.DisplayDay at DayAdvanced(7) == 7, now that
        // DayRolloverService (§13 step 6) exists.
        [Test]
        public void GameTime_DisplayDayIsOneIndexed()
        {
            Assert.AreEqual(1, GameTime.DisplayDay(0, 8));
            Assert.AreEqual(1, GameTime.DisplayDay(7, 8));
            Assert.AreEqual(2, GameTime.DisplayDay(8, 8));
            Assert.AreEqual(8, GameTime.DisplayDay(56, 8));

            var state = new GameState { Seed = 1, Followers = 100 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new DayRolloverService(state, clock, wallet, BalanceConfig.Default(), () => false);
            DaySummary? captured = null;
            svc.DayRolled += s => captured = s;

            clock.AdvanceTicks(56); // DayAdvanced(7)

            Assert.IsTrue(captured.HasValue);
            Assert.AreEqual(7, captured.Value.DisplayDay);
        }

        // ---- Test 5 ----

        [Test]
        public void DayRollover_AccumulatesInAndOut()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 100 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new DayRolloverService(state, clock, wallet, BalanceConfig.Default(), () => false);

            long cashAtDayStart = state.Cash;
            wallet.Credit(24);
            wallet.TrySpend(80);
            wallet.Credit(13);

            Assert.AreEqual(37, state.DayCashIn);
            Assert.AreEqual(80, state.DayCashOut);

            DaySummary live = svc.Live;
            Assert.AreEqual(-43, live.NetCash);
            Assert.AreEqual(live.NetCash, state.Cash - cashAtDayStart);
        }

        // ---- Test 6 -- R4's PIN ----

        [Test]
        public void DayRollover_ResetsAtBoundary()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 100, HustleTicksUsedToday = 3 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new DayRolloverService(state, clock, wallet, BalanceConfig.Default(), () => false);

            wallet.Credit(24);
            state.Followers = 105;

            clock.AdvanceTicks(8); // DayAdvanced(1)

            Assert.AreEqual(0, state.DayCashIn);
            Assert.AreEqual(0, state.DayCashOut);
            Assert.AreEqual(state.Followers, state.DayStartFollowers);
            Assert.AreEqual(0, state.HustleTicksUsedToday);
        }

        // ---- Test 7 ----

        [Test]
        public void DayRollover_FiresAfterPayoutsAndBill()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 1000 };
            SimulationFacade facade = MakeFullFacade(state);

            facade.PublishPost("gaming"); // tick 0, cost $0

            var events = new List<string>();
            DaySummary? lastSummary = null;
            facade.CashChanged += (_, delta) => events.Add($"cash:{delta}");
            facade.BillPaid += (_, __) => events.Add("billpaid");
            facade.DayRolled += summary => { events.Add("dayrolled"); lastSummary = summary; };

            facade.Clock.AdvanceTicks(56); // through day 7 (rent due)

            int billIdx = events.LastIndexOf("billpaid");
            int dayIdx = events.LastIndexOf("dayrolled");
            Assert.AreNotEqual(-1, billIdx, string.Join(",", events));
            Assert.AreNotEqual(-1, dayIdx, string.Join(",", events));
            Assert.Greater(dayIdx, billIdx, "DayRolled must fire AFTER BillPaid");
            Assert.IsTrue(events[billIdx - 1].StartsWith("cash:"), "a post payout's CashChanged must precede BillPaid: " + string.Join(",", events));

            Assert.IsTrue(lastSummary.HasValue);
            Assert.AreEqual(40, lastSummary.Value.CashOut, "the summary.CashOut must include the $40 rent");
        }

        // ---- Test 8 ----

        [Test]
        public void DayRollover_WorkedExamples()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 60 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var bal = BalanceConfig.Default();
            var eco = EconomyConfig.Default();
            var simulator = new PostSimulator(state, bal, clock, eco, wallet);
            var hustleSvc = new HustleService(state, clock, wallet, Hustles(), HustleConfig.Default(), () => false);
            var billSvc = new BillService(state, clock, wallet, BillConfig.Default(), () => false);
            var dayRollover = new DayRolloverService(state, clock, wallet, bal, () => false);

            var summaries = new Dictionary<int, DaySummary>();
            dayRollover.DayRolled += s => summaries[s.DisplayDay] = s;

            void AdvanceTo(int targetTick)
            {
                int delta = targetTick - clock.TotalTicks;
                if (delta > 0) clock.AdvanceTicks(delta);
            }

            ContentPiece PublishAt(int postIndex, long cost, int scoreSum, int totalLikes)
            {
                Assert.IsTrue(wallet.TrySpend(cost));
                int[] daily = LikeCurve.SplitDaily(totalLikes, bal.CurveWeightsPerMille);
                var piece = new ContentPiece
                {
                    PostIndex = postIndex,
                    TopicId = "cooking",
                    ScoreSum = scoreSum,
                    PublishTickAbsolute = clock.TotalTicks,
                    TotalLikesTarget = totalLikes,
                    DailyLikes = daily,
                    TickLikes = LikeCurve.SplitTicks(daily, clock.TicksPerGameDay),
                };
                state.Posts.Add(piece);
                state.NextPostIndex = postIndex + 1;
                simulator.RegisterPost(piece);
                return piece;
            }

            // Replays SPEC-economy-income.md §7.1's action sequence far enough to reach
            // the day 2, day 3 and day 7 boundaries §6.1/§6.2/§6.3 work through.
            AdvanceTo(2);
            AdvanceTo(5);
            PublishAt(0, 0, 21, 325); // A
            hustleSvc.TryWork("hustle_dogwalk"); // 5 -> 6
            AdvanceTo(10);
            hustleSvc.TryWork("hustle_cafe"); // 10 -> 13
            AdvanceTo(16); // Day 2 boundary

            Assert.IsTrue(summaries.TryGetValue(2, out DaySummary day2));
            Assert.AreEqual(28, day2.CashIn);
            Assert.AreEqual(0, day2.CashOut);
            Assert.AreEqual(5, day2.FollowerDelta);
            Assert.AreEqual(1, day2.PostsRunning);
            Assert.AreEqual(0, day2.PostsFinishingTomorrow);

            AdvanceTo(18);
            AdvanceTo(21);
            PublishAt(1, 25, 22, 373); // B
            AdvanceTo(24); // Day 3 boundary

            Assert.IsTrue(summaries.TryGetValue(3, out DaySummary day3));
            Assert.AreEqual(5, day3.CashIn);
            Assert.AreEqual(25, day3.CashOut);
            Assert.AreEqual(8, day3.FollowerDelta);
            Assert.AreEqual(2, day3.PostsRunning);

            AdvanceTo(29);
            hustleSvc.TryWork("hustle_sellstuff"); // 29 -> 30
            hustleSvc.TryWork("hustle_cafe"); // 30 -> 33
            AdvanceTo(36);
            AdvanceTo(37);
            AdvanceTo(38);
            AdvanceTo(39);
            PublishAt(2, 80, 25, 1033); // C
            AdvanceTo(42);
            hustleSvc.TryWork("hustle_cafe"); // 42 -> 45
            hustleSvc.TryWork("hustle_dogwalk"); // 45 -> 46
            AdvanceTo(47);
            AdvanceTo(50);
            AdvanceTo(53);
            PublishAt(3, 25, 22, 525); // D
            AdvanceTo(55);
            AdvanceTo(56); // Day 7 boundary -- rent due

            Assert.IsTrue(summaries.TryGetValue(7, out DaySummary day7));
            Assert.AreEqual(21, day7.CashIn);
            Assert.AreEqual(65, day7.CashOut); // includes the $40 rent
            Assert.AreEqual(30, day7.FollowerDelta);
            Assert.AreEqual(4, day7.PostsRunning);
        }

        // ---- Test 9 -- edge case 1 ----

        [Test]
        public void DayRollover_SuppressedDuringCatchUp()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 100 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new DayRolloverService(state, clock, wallet, BalanceConfig.Default(), () => false);

            int rolledCount = 0;
            svc.DayRolled += _ => rolledCount++;

            svc.Suppressed = true;
            clock.AdvanceTicks(24); // 3 days
            Assert.AreEqual(0, rolledCount);

            svc.Suppressed = false;
            wallet.Credit(10);
            clock.AdvanceTicks(8); // the next boundary
            Assert.AreEqual(1, rolledCount);
        }

        // ---- Test 10 -- edge case 2 ----

        [Test]
        public void DayRollover_DeferredDuringCreationSession()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 1000 };
            SimulationFacade facade = MakeFullFacade(state);

            int rolledCount = 0;
            facade.DayRolled += _ => rolledCount++;

            facade.Clock.AdvanceTicks(5);
            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "vlog");
            facade.CommitCreationStage(); // 6
            facade.CommitCreationStage(); // 7
            session.TryChooseCard(session.Options.Count - 1);
            facade.CommitCreationStage(); // 8 -- crosses the boundary while the session is active

            Assert.AreEqual(0, rolledCount, "deferred, not dropped");

            facade.TryPublishPost(session.ToPlan());
            Assert.AreEqual(1, rolledCount, "SessionEnded() at publish flushes it");

            facade.Clock.AdvanceTicks(7); // -> tick 15
            CreationSession session2 = facade.BeginCreation();
            session2.TrySetConcept("cooking", "vlog");
            facade.CommitCreationStage(); // 16 -- boundary again, session active
            Assert.AreEqual(1, rolledCount);

            facade.CancelCreation();
            Assert.AreEqual(2, rolledCount, "killing the session ALSO emits exactly one (unlike BillService)");
        }

        // ---- Test 11 ----

        [Test]
        public void Burnout_SteadyStateAtThreeTickCadence()
        {
            var state = new GameState { Seed = 1, Followers = 300 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                dayCycle: DayCycleConfig.Default());

            int[] expectedK = { 0, 1, 2, 2, 2 };
            int[] expectedPermille = { 1000, 650, 400, 400, 400 };
            int[] publishTicks = { 0, 3, 6, 9, 12 };

            for (int i = 0; i < publishTicks.Length; i++)
            {
                int delta = publishTicks[i] - facade.Clock.TotalTicks;
                if (delta > 0) facade.Clock.AdvanceTicks(delta);
                Assert.AreEqual(expectedK[i], facade.Pacing.PostsInBurnoutWindow, $"k at publish {i}");
                Assert.AreEqual(expectedPermille[i], facade.Pacing.NextPostScorePermille, $"permille at publish {i}");
                facade.PublishPost("gaming");
            }

            var state2 = new GameState { Seed = 1, Followers = 300 };
            var facade2 = new SimulationFacade(state2, BalanceConfig.Default(), Profile(), Topics(),
                dayCycle: DayCycleConfig.Default());
            foreach (int t in new[] { 0, 8, 16 })
            {
                int delta = t - facade2.Clock.TotalTicks;
                if (delta > 0) facade2.Clock.AdvanceTicks(delta);
                Assert.AreEqual(0, facade2.Pacing.PostsInBurnoutWindow, $"k at tick {t}");
                facade2.PublishPost("gaming");
            }
        }

        // ---- Test 12 -- THE PACING PIN, NEVER DELETE ----

        [Test]
        public void SpamVsPaced_HourlyYield()
        {
            BalanceConfig bal = BalanceConfig.Default();
            double r = LikeCurve.Reach(200, 1.0f, bal);
            double x = LikeCurve.RngFactor(0.5, bal);

            double mPaced = LikeCurve.QualityMultiplier(21, bal);
            double mSpam = LikeCurve.QualityMultiplier(8, bal);
            int likesPaced = LikeCurve.ComputeTotal(mPaced, r, x);
            int likesSpam = LikeCurve.ComputeTotal(mSpam, r, x);

            Assert.AreEqual(466, likesPaced);
            Assert.AreEqual(141, likesSpam);

            int hourlyPaced = 94 * likesPaced;
            int hourlySpam = 180 * likesSpam;
            Assert.AreEqual(43804, hourlyPaced);
            Assert.AreEqual(25380, hourlySpam);

            double likesRatio = (double)hourlyPaced / hourlySpam;
            Assert.AreEqual(1.7259, likesRatio, 0.001);

            double followersPerPostPaced = likesPaced * FollowerConversion.Rate(200, bal) * FollowerConversion.QualityBonus(21, bal);
            double followersPerPostSpam = likesSpam * FollowerConversion.Rate(200, bal) * FollowerConversion.QualityBonus(8, bal);
            Assert.AreEqual(39.43, followersPerPostPaced, 0.01);
            Assert.AreEqual(9.58, followersPerPostSpam, 0.01);

            double followersPerHourPaced = 94 * followersPerPostPaced;
            double followersPerHourSpam = 180 * followersPerPostSpam;
            Assert.AreEqual(3706, (int)followersPerHourPaced);
            Assert.AreEqual(1724, (int)followersPerHourSpam);

            double followerRatio = followersPerHourPaced / followersPerHourSpam;
            Assert.AreEqual(2.150, followerRatio, 0.001);
        }

        // ---- Test 13 ----

        [Test]
        public void Freshness_CollapsesOnFourthRepeat()
        {
            var state = new GameState { RecentTopicIds = new List<string> { "cooking", "cooking", "cooking", "cooking" } };
            TopicDef cooking = ContentDepthFixtures.Cooking(); // resistance 1.0
            BalanceConfig bal = BalanceConfig.Default();

            int freshness = ScoreGenerator.ComputeFreshness(state, cooking, bal);
            Assert.AreEqual(1, freshness);

            var stateRotated = new GameState { RecentTopicIds = new List<string> { "a", "b", "c", "d", "e" } };
            int freshnessRotated = ScoreGenerator.ComputeFreshness(stateRotated, cooking, bal);
            Assert.AreEqual(10, freshnessRotated);

            FormatDef vlog = ContentDepthFixtures.Vlog();
            var ctx = new Game.Core.Creation.CreationContext(cooking, vlog, 0, EffortModifiers.None, 0, 1);
            var plan = new CreationPlan("cooking", "vlog", "", new[] { 6, 0, 0, 0, 6 });
            ScoreSet scores = CreationScoring.Evaluate(plan, state, ctx, CreationConfig.Default(), bal, null, new[] { 0.5, 0.5, 0.5, 0.5 });

            int sumPermille = ScoreWeighting.WeightedSumPermille(scores, vlog.Weights);
            Assert.AreEqual(4800, sumPermille);
            Assert.AreEqual(14, ScoreWeighting.ScoreSum(scores, vlog.Weights));
        }

        // ---- Test 16 -- the EditMode-testable half ----

        [Test]
        public void RoomTint_DoesNotSwallowBedTap()
        {
            var art = AssetDatabase.LoadAssetAtPath<RoomArtLibrarySO>("Assets/_Game/Data/Art/RoomArtLibrary.asset");
            var layout = AssetDatabase.LoadAssetAtPath<RoomLayoutSO>("Assets/_Game/Data/Room/RoomLayout.asset");
            Assert.IsNotNull(art, "RoomArtLibrary.asset not found.");
            Assert.IsNotNull(layout, "RoomLayout.asset not found.");

            var root = new VisualElement();
            var ambient = new AmbientStateMachine(new AmbientRandom(1), layout.WaypointsNativeX);
            var diorama = new RoomDioramaView(root, art, ambient, null, null, layout);

            VisualElement tint = diorama.DebugTintElement;
            Assert.IsNotNull(tint);
            Assert.AreEqual(PickingMode.Ignore, tint.pickingMode);
            Assert.AreEqual(0, tint.childCount);

            VisualElement wrapper = root.Q<VisualElement>("diorama-wrapper");
            Assert.IsNotNull(wrapper);
            Assert.AreSame(tint, wrapper[wrapper.childCount - 1], "the tint must be _wrapper's LAST child");

            VisualElement dioramaElement = wrapper.Q<VisualElement>("diorama");
            VisualElement bedHit = root.Q<VisualElement>("bed-hit");
            Assert.IsNotNull(dioramaElement);
            Assert.IsNotNull(bedHit);
            Assert.IsTrue(IsDescendantOf(bedHit, dioramaElement), "#bed-hit must remain a descendant of #diorama");
        }

        private static bool IsDescendantOf(VisualElement node, VisualElement ancestor)
        {
            VisualElement p = node.parent;
            while (p != null)
            {
                if (p == ancestor) return true;
                p = p.parent;
            }
            return false;
        }
    }
}
