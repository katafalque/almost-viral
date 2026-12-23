using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Economy;
using Game.Core.Saves;
using Game.Core.Scoring;
using Game.Data;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    // SPEC-economy-income.md §9 (Spec B) -- all 21 tests.
    public class EconomyIncomeTests
    {
        private static HustleDef Cafe() => new HustleDef("hustle_cafe", "Cafe shift", 3, 24, 0, System.Array.Empty<long>(), 0, 0, 10);
        private static HustleDef DogWalk() => new HustleDef("hustle_dogwalk", "Dog walking", 1, 7, 0, System.Array.Empty<long>(), 0, 0, 8);
        private static HustleDef SellStuff() => new HustleDef("hustle_sellstuff", "Sell something you own", 1, 20, 4, new long[] { 20, 15, 10, 5 }, 0, 0, 8);
        private static HustleCatalog Hustles() => new HustleCatalog(new[] { Cafe(), DogWalk(), SellStuff() });
        private static HustleConfig HustleCfg() => HustleConfig.Default();
        private static BillConfig Bills() => BillConfig.Default();

        private static BudgetTierDef Scrappy() => new BudgetTierDef("budget_scrappy", 0, 0, 0, 0.0, 0.0, new[] { 1000 }, new[] { 0 });
        private static BudgetTierDef Standard() => new BudgetTierDef("budget_standard", 1, 25, 1, 0.3, 0.3, new[] { 250, 750 }, new[] { 15, 0 });
        private static BudgetTierDef Premium() => new BudgetTierDef("budget_premium", 2, 80, 3, 0.9, 0.9, new[] { 150, 350, 500 }, new[] { 120, 40, -10 });
        private static BudgetTierCatalog BudgetTiers() => new BudgetTierCatalog(new[] { Scrappy(), Standard(), Premium() });

        private static Dictionary<string, TopicDef> Topics() => ContentDepthFixtures.TopicsById();
        private static FormatCatalog Formats() => ContentDepthFixtures.Catalog();
        private static OpportunityCardCatalog Cards() => new OpportunityCardCatalog(new[]
        {
            new OpportunityCardDef("card_ship_it", "Ship it as is.", "", 1.0f, OpportunityTrigger.Always, "", 0, 0, new[] { 0, 0, 0, 0, 0 }, 0, true),
        });

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 300,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        private static BalanceConfig Bal() => BalanceConfig.Default();

        private static SimulationFacade MakeFacade(GameState state, bool withCreation = true, bool withBills = true, bool withHustles = true)
        {
            return new SimulationFacade(state, Bal(), Profile(), Topics().Values,
                EconomyConfig.Default(), null, null, null, null, null, null,
                DayCycleConfig.Default(),
                withCreation ? Formats() : null,
                withCreation ? Cards() : null,
                withCreation ? CreationConfig.Default() : null,
                withCreation ? ScoringConfig.Default() : null,
                null,
                withCreation ? BudgetTiers() : null,
                withHustles ? Hustles() : null,
                HustleCfg(),
                withBills ? Bills() : null);
        }

        // ---- Test 1 ----

        [Test]
        public void Hustle_AssetsMatchSpec()
        {
            var cafe = AssetDatabase.LoadAssetAtPath<HustleSO>("Assets/_Game/Data/Hustles/Hustle_Cafe.asset");
            var dogwalk = AssetDatabase.LoadAssetAtPath<HustleSO>("Assets/_Game/Data/Hustles/Hustle_DogWalk.asset");
            var sellstuff = AssetDatabase.LoadAssetAtPath<HustleSO>("Assets/_Game/Data/Hustles/Hustle_SellStuff.asset");
            Assert.IsNotNull(cafe);
            Assert.IsNotNull(dogwalk);
            Assert.IsNotNull(sellstuff);

            Assert.AreEqual(3, cafe.Ticks); Assert.AreEqual(24, cafe.Pay); Assert.AreEqual(0, cafe.MaxUses); Assert.AreEqual(10, cafe.FlavorLineCount);
            Assert.AreEqual(1, dogwalk.Ticks); Assert.AreEqual(7, dogwalk.Pay); Assert.AreEqual(0, dogwalk.MaxUses); Assert.AreEqual(8, dogwalk.FlavorLineCount);
            // PLAN-economy-pacing-v2 Phase 4 / CONTENT-PACK-economy-v1.md §6 (implementer
            // instruction, honored per the plan brief): the original spec's 8 slots for a
            // MaxUses=4 hustle left slots 4-7 permanently unreachable (FlavorIndex only
            // ever increments 0..MaxUses-1). Resolution (a) -- reduce FlavorLineCount to
            // 4 rung-specific lines, in ladder order -- adopted here; was 8.
            Assert.AreEqual(1, sellstuff.Ticks); Assert.AreEqual(4, sellstuff.MaxUses); Assert.AreEqual(4, sellstuff.FlavorLineCount);
            CollectionAssert.AreEqual(new long[] { 20, 15, 10, 5 }, sellstuff.PayLadder);
        }

        // ---- Test 2 ----

        [Test]
        public void Hustle_TryWork_AdvancesTicksThenPays()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 1000 };
            SimulationFacade facade = MakeFacade(state, withCreation: false);

            facade.Clock.AdvanceTicks(5);
            facade.PublishPost("gaming"); // PublishTickAbsolute = 5; first day boundary at 5+8=13

            facade.Clock.AdvanceTicks(5); // -> tick 10

            var events = new List<string>();
            facade.CashChanged += (newTotal, delta) => events.Add($"{newTotal}:{delta}");

            HustleResult result = facade.Hustles.TryWork("hustle_cafe");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(13, facade.Clock.TotalTicks);
            Assert.AreEqual(24, result.Paid);
            Assert.GreaterOrEqual(events.Count, 2, "expected at least the post's day-1 payout AND the hustle wage");
            Assert.IsTrue(events[events.Count - 1].EndsWith(":24"), "the wage must be the LAST CashChanged -- time first, money second");
        }

        // ---- Test 3 ----

        [Test]
        public void Hustle_DailyCapBlocks()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 0 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new HustleService(state, clock, wallet, Hustles(), HustleCfg(), () => false);

            HustleResult first = svc.TryWork("hustle_cafe");
            Assert.IsTrue(first.Success);
            Assert.AreEqual(3, clock.TotalTicks);

            HustleResult second = svc.TryWork("hustle_cafe");
            Assert.IsFalse(second.Success);
            Assert.AreEqual(HustleBlockReason.DailyCapReached, second.Reason);
            Assert.AreEqual(3, clock.TotalTicks, "zero ticks advanced on a blocked attempt");
            Assert.AreEqual(24, state.Cash, "cash unchanged by the blocked attempt (only the first shift paid)");
        }

        // ---- Test 4 ----

        [Test]
        public void Hustle_CapChargedToStartDay()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 0 };
            SimulationFacade facade = MakeFacade(state, withCreation: false);

            facade.Clock.AdvanceTicks(30); // D3 (30/8 = 3)
            HustleResult first = facade.Hustles.TryWork("hustle_cafe"); // 30 -> 33, spills into D4
            Assert.IsTrue(first.Success);
            Assert.AreEqual(33, facade.Clock.TotalTicks);

            // D4's cap is fresh -- DayRolloverService reset HustleTicksUsedToday at the
            // tick-32 boundary crossed mid-shift (R4).
            HustleResult second = facade.Hustles.TryWork("hustle_cafe");
            Assert.IsTrue(second.Success, "D4's budget must be fresh");
        }

        // ---- Test 5 ----

        [Test]
        public void Hustle_LadderAndExhaustion()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 0 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new HustleService(state, clock, wallet, Hustles(), HustleCfg(), () => false);

            long total = 0;
            long[] expectedPays = { 20, 15, 10, 5 };
            for (int i = 0; i < 4; i++)
            {
                HustleResult r = svc.TryWork("hustle_sellstuff");
                Assert.IsTrue(r.Success, $"use {i}");
                Assert.AreEqual(expectedPays[i], r.Paid, $"use {i}");
                total += r.Paid;
                Assert.AreEqual(3 - i, svc.UsesRemaining("hustle_sellstuff"));
            }
            Assert.AreEqual(50, total);

            HustleResult exhausted = svc.TryWork("hustle_sellstuff");
            Assert.IsFalse(exhausted.Success);
            Assert.AreEqual(HustleBlockReason.Exhausted, exhausted.Reason);
            Assert.AreEqual(0, svc.UsesRemaining("hustle_sellstuff"));
        }

        // ---- Test 6 ----

        [Test]
        public void Hustle_FlavorIndexRotatesDeterministically()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 0 };
            SimulationFacade facade = MakeFacade(state, withCreation: false);

            var flavorIndices = new List<int>();
            for (int i = 0; i < 12; i++)
            {
                HustleResult r = facade.Hustles.TryWork("hustle_cafe");
                Assert.IsTrue(r.Success, $"shift {i}");
                flavorIndices.Add(r.FlavorIndex);
                facade.Clock.AdvanceTicks(8 - (facade.Clock.TotalTicks % 8)); // roll to the next day so the cap resets
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1 }, flavorIndices);

            var store = new InMemorySaveFileStore();
            var saveService = new SaveService(store, () => 1755878400000L);
            saveService.Save(state, Bal());
            LoadResult result = saveService.Load(Bal(), null, null, null, null, new List<string> { "hustle_cafe", "hustle_dogwalk", "hustle_sellstuff" });

            HustleRecord record = result.State.Hustles.Find(h => h.Id == "hustle_cafe");
            Assert.IsNotNull(record);
            Assert.AreEqual(2, record.FlavorIndex); // 12 rotations of 10: last captured index was 1 (12 % 10 == 2), FlavorIndex then advanced once more to 2
            Assert.AreEqual(12, record.Uses);
        }

        // ---- Test 7 ----

        [Test]
        public void Hustle_BlockedDuringCreation()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 1000 };
            SimulationFacade facade = MakeFacade(state);

            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "vlog");

            int before = facade.Clock.TotalTicks;
            long cashBefore = state.Cash;

            HustleResult result = facade.Hustles.TryWork("hustle_cafe");
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HustleBlockReason.CreationInProgress, result.Reason);
            Assert.AreEqual(before, facade.Clock.TotalTicks);
            Assert.AreEqual(cashBefore, state.Cash);
        }

        // ---- Test 8 -- THE ZERO-RNG PIN, NEVER DELETE ----

        [Test]
        public void Hustle_ConsumesNoRng()
        {
            var stateWith = new GameState { Seed = 555, Followers = 300, Cash = 1000 };
            SimulationFacade facadeWith = MakeFacade(stateWith, withCreation: false, withBills: false, withHustles: true);

            var stateWithout = new GameState { Seed = 555, Followers = 300, Cash = 1000 };
            SimulationFacade facadeWithout = MakeFacade(stateWithout, withCreation: false, withBills: false, withHustles: false);

            facadeWith.PublishPost("gaming");
            facadeWithout.PublishPost("gaming");

            facadeWith.Hustles.TryWork("hustle_cafe");
            facadeWithout.Clock.AdvanceTicks(3);

            facadeWith.PublishPost("cooking");
            facadeWithout.PublishPost("cooking");

            facadeWith.Hustles.TryWork("hustle_dogwalk");
            facadeWithout.Clock.AdvanceTicks(1);

            facadeWith.PublishPost("fitness");
            facadeWithout.PublishPost("fitness");

            Assert.AreEqual(stateWith.Posts.Count, stateWithout.Posts.Count);
            for (int i = 0; i < stateWith.Posts.Count; i++)
            {
                ContentPiece a = stateWith.Posts[i];
                ContentPiece b = stateWithout.Posts[i];
                Assert.AreEqual(a.Creativity, b.Creativity, $"post {i}");
                Assert.AreEqual(a.Freshness, b.Freshness, $"post {i}");
                Assert.AreEqual(a.Visuals, b.Visuals, $"post {i}");
                Assert.AreEqual(a.RngFactor, b.RngFactor, $"post {i}");
            }
        }

        // ---- Bill rig ----

        private static (GameState state, GameClock clock, Wallet wallet, BillService svc) MakeBillRig(long cash, int followers)
        {
            var state = new GameState { Seed = 1, Followers = followers, Cash = cash };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var svc = new BillService(state, clock, wallet, Bills(), () => false);
            return (state, clock, wallet, svc);
        }

        // ---- Test 9 ----

        [Test]
        public void Bill_FirstBillIsDaySeven()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(1000, 100);
            int paidCount = 0;
            svc.BillPaid += (_, __) => paidCount++;

            clock.AdvanceTicks(48); // through day 6
            Assert.AreEqual(0, paidCount);

            clock.AdvanceTicks(8); // day 7 boundary (tick 56)
            Assert.AreEqual(1, paidCount);
            Assert.AreEqual(7, state.LastBillDay);

            clock.AdvanceTicks(56); // day 14 boundary
            Assert.AreEqual(2, paidCount);
            Assert.AreEqual(14, state.LastBillDay);
        }

        // ---- Test 10 ----

        [Test]
        public void Bill_TierByFollowers()
        {
            BillConfig cfg = Bills();
            Assert.AreEqual(40, cfg.TierAmountFor(0));
            Assert.AreEqual(40, cfg.TierAmountFor(1999));
            Assert.AreEqual(80, cfg.TierAmountFor(2000));
            Assert.AreEqual(80, cfg.TierAmountFor(9999));
            Assert.AreEqual(130, cfg.TierAmountFor(10000));
            Assert.AreEqual(130, cfg.TierAmountFor(1000000));
        }

        // ---- Test 11 ----

        [Test]
        public void Bill_PaidExactly_ClearsArrearsAndConsequence()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(100, 0);
            state.BillArrears = 40;
            state.ConsequenceUntilDay = 3;

            var paidEvents = new List<(long due, long tier)>();
            svc.BillPaid += (due, tier) => paidEvents.Add((due, tier));

            clock.AdvanceTicks(56); // day 7

            Assert.AreEqual(20, state.Cash);
            Assert.AreEqual(0, state.BillArrears);
            Assert.AreEqual(GameState.ConsequenceNever, state.ConsequenceUntilDay);
            Assert.AreEqual(1, paidEvents.Count);
            Assert.AreEqual(80L, paidEvents[0].due);
            Assert.AreEqual(40L, paidEvents[0].tier);
        }

        // ---- Test 12 -- THE GUARDRAIL PIN ----

        [Test]
        public void Bill_CoverageGuardrailHolds()
        {
            Assert.AreEqual(168, BillCoverage.WeeklyCeilingFromCreationHours(Hustles(), DayCycleConfig.Default()));

            var billAsset = AssetDatabase.LoadAssetAtPath<BillConfigSO>("Assets/_Game/Data/BillConfig.asset");
            var hustleAsset = AssetDatabase.LoadAssetAtPath<HustleCatalogSO>("Assets/_Game/Data/Hustles/HustleCatalog.asset");
            var dayCycleAsset = AssetDatabase.LoadAssetAtPath<DayCycleConfigSO>("Assets/_Game/Data/DayCycleConfig.asset");
            Assert.IsNotNull(billAsset);
            Assert.IsNotNull(hustleAsset);
            Assert.IsNotNull(dayCycleAsset);

            var realHustles = new HustleCatalog(hustleAsset.ToCore());
            Assert.IsTrue(BillCoverage.IsCovered(billAsset.ToCore(), realHustles, dayCycleAsset.ToCore()));

            BillConfig mutated = Bills();
            mutated.Tiers = new[]
            {
                new BillTier(0, 40, "a"),
                new BillTier(2000, 80, "b"),
                new BillTier(10000, 200, "c"),
            };
            Assert.IsFalse(BillCoverage.IsCovered(mutated, Hustles(), DayCycleConfig.Default()));
        }

        // ---- Test 13 ----

        [Test]
        public void Bill_MissedOnce_SetsArrearsAndConsequence()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(10, 0);
            var missedEvents = new List<(long due, long arrears)>();
            svc.BillMissed += (due, arrears) => missedEvents.Add((due, arrears));

            clock.AdvanceTicks(56);

            Assert.AreEqual(10, state.Cash);
            Assert.AreEqual(40, state.BillArrears);
            Assert.AreEqual(14, state.ConsequenceUntilDay);
            Assert.AreEqual(1, missedEvents.Count);
            Assert.AreEqual(40L, missedEvents[0].due);
            Assert.AreEqual(40L, missedEvents[0].arrears);
        }

        // ---- Test 14 ----

        [Test]
        public void Bill_MissedTwice_DoesNotCompound()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(0, 0);
            clock.AdvanceTicks(56); // miss at day 7 -> arrears 40
            clock.AdvanceTicks(56); // miss at day 14 -> arrears clamps, does not compound

            Assert.AreEqual(40, state.BillArrears);
            Assert.AreEqual(80, svc.AmountDue); // what day 21 would charge
        }

        // ---- Test 15 ----

        [Test]
        public void Bill_DeferredDuringCreation_ThenAppliedAtSessionEnd()
        {
            // Publish path: the boundary is deferred while a session is active, and the
            // charge lands exactly at publish.
            var state = new GameState { Seed = 1, Followers = 0, Cash = 1000 };
            SimulationFacade facade = MakeFacade(state, withCreation: true, withBills: true, withHustles: false);

            int paidCount = 0;
            facade.BillPaid += (_, __) => paidCount++;

            facade.Clock.AdvanceTicks(53);
            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "vlog");
            facade.CommitCreationStage(); // 54
            facade.CommitCreationStage(); // 55
            session.TryChooseCard(session.Options.Count - 1);
            facade.CommitCreationStage(); // 56 -- crosses the boundary WHILE the session is active

            Assert.AreEqual(0, paidCount, "deferred -- nothing charged mid-session");
            Assert.AreEqual(0, state.LastBillDay);

            PublishAttempt attempt = facade.TryPublishPost(session.ToPlan());
            Assert.IsTrue(attempt.Success);
            Assert.AreEqual(1, paidCount, "the charge lands on publish");
            Assert.AreEqual(7, state.LastBillDay);

            // Cancel path: self-heals on the next natural DayAdvanced instead.
            var state2 = new GameState { Seed = 1, Followers = 0, Cash = 1000 };
            SimulationFacade facade2 = MakeFacade(state2, withCreation: true, withBills: true, withHustles: false);
            int paidCount2 = 0;
            facade2.BillPaid += (_, __) => paidCount2++;

            facade2.Clock.AdvanceTicks(53);
            CreationSession session2 = facade2.BeginCreation();
            session2.TrySetConcept("cooking", "vlog");
            facade2.CommitCreationStage();
            facade2.CommitCreationStage();
            session2.TryChooseCard(session2.Options.Count - 1);
            facade2.CommitCreationStage(); // 56, deferred

            Assert.AreEqual(0, paidCount2);
            facade2.CancelCreation();
            Assert.AreEqual(0, paidCount2, "killing the session does NOT immediately re-check");
            Assert.AreEqual(0, state2.LastBillDay);

            facade2.Clock.AdvanceTicks(8); // next DayAdvanced (day 8) -- self-heals
            Assert.AreEqual(1, paidCount2, "charges on the next DayAdvanced");
        }

        // ---- Test 16 -- N5's PIN ----

        [Test]
        public void NoGameOver_ZeroCashArrearsAndConsequence()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 0, BillArrears = 40, ConsequenceUntilDay = 100 };
            SimulationFacade facade = MakeFacade(state);

            HustleResult hr = facade.Hustles.TryWork("hustle_dogwalk");
            Assert.IsTrue(hr.Success);

            CreationSession session = facade.BeginCreation();
            Assert.IsTrue(session.TrySetConcept("cooking", "vlog"));
            facade.CommitCreationStage();
            Assert.IsTrue(session.TrySetBudgetTier("budget_scrappy"));
            facade.CommitCreationStage();
            session.TryChooseCard(session.Options.Count - 1);
            facade.CommitCreationStage();

            long cashBeforePublish = state.Cash;
            PublishAttempt attempt = facade.TryPublishPost(session.ToPlan());
            Assert.IsTrue(attempt.Success, "N5: publish must succeed at $0 even with arrears and an active consequence week");
            Assert.IsNotNull(attempt.Piece);
            Assert.AreEqual(cashBeforePublish, state.Cash, "the Scrappy tier costs $0 -- publish must not touch cash");
            Assert.AreEqual(PublishBlockReason.None, attempt.Reason);
            Assert.GreaterOrEqual(state.Cash, 0, "N1: cash never goes negative");
        }

        // ---- Test 17 ----

        [Test]
        public void Consequence_PermilleComposesWithBurnout()
        {
            int[] burnoutTable = DayCycleConfig.Default().BurnoutScorePermille; // {1000, 650, 400}
            int consequencePermille = Bills().ConsequencePermille; // 900
            int minSum = DayCycleConfig.Default().MinEffectiveScoreSum; // 5
            BalanceConfig bal = Bal();

            void Check(int sRaw, int k, int expectedPermille, int expectedSEff, double expectedM, int expectedLikes)
            {
                int burnoutPermille = k < burnoutTable.Length ? burnoutTable[k] : burnoutTable[burnoutTable.Length - 1];
                int combined = burnoutPermille * consequencePermille / 1000;
                Assert.AreEqual(expectedPermille, combined, $"s{sRaw}k{k} permille");

                int sEff = PacingService.ApplyBurnout(sRaw, combined, minSum);
                Assert.AreEqual(expectedSEff, sEff, $"s{sRaw}k{k} S_eff");

                double m = LikeCurve.QualityMultiplier(sEff, bal);
                Assert.AreEqual(expectedM, m, 1e-9, $"s{sRaw}k{k} M");

                int likes = LikeCurve.ComputeTotal(m, 300.0, 1.0);
                Assert.AreEqual(expectedLikes, likes, $"s{sRaw}k{k} likes");
            }

            Check(21, 0, 900, 19, 0.922, 277);
            Check(25, 0, 900, 23, 1.258, 377);
            Check(21, 1, 585, 12, 0.488, 146);
            Check(8, 2, 360, 5, 0.250, 75);
        }

        // ---- Test 18 ----

        [Test]
        public void Consequence_ConsumesNoRngAndClearsOnPay()
        {
            var stateClear = new GameState { Seed = 42, Followers = 300, Cash = 1000 };
            SimulationFacade facadeClear = MakeFacade(stateClear, withCreation: false, withBills: true, withHustles: false);
            ContentPiece pieceClear = facadeClear.PublishPost("gaming");

            var stateConsequence = new GameState { Seed = 42, Followers = 300, Cash = 1000, ConsequenceUntilDay = 1000 };
            SimulationFacade facadeConsequence = MakeFacade(stateConsequence, withCreation: false, withBills: true, withHustles: false);
            ContentPiece pieceConsequence = facadeConsequence.PublishPost("gaming");

            Assert.AreEqual(pieceClear.RngFactor, pieceConsequence.RngFactor);
            Assert.AreEqual(pieceClear.Creativity, pieceConsequence.Creativity);
            Assert.AreEqual(pieceClear.Freshness, pieceConsequence.Freshness);
            Assert.AreEqual(pieceClear.Visuals, pieceConsequence.Visuals);

            bool paid = facadeConsequence.Bills.TryPayNow();
            Assert.IsTrue(paid);
            Assert.AreEqual(GameState.ConsequenceNever, stateConsequence.ConsequenceUntilDay);
        }

        // ---- Test 19 ----

        [Test]
        public void SaveRoundTrip_HustlesAndBills()
        {
            var state = new GameState
            {
                Seed = 1,
                Followers = 100,
                NextPostIndex = 1,
                ClockTotalTicks = 56, // day 7 -- keeps S20/S21's soft-validation clamps from firing
                BillArrears = 40,
                LastBillDay = 7,
                ConsequenceUntilDay = 14,
                HustleTicksUsedToday = 4,
                Hustles = new List<HustleRecord>
                {
                    new HustleRecord { Id = "hustle_cafe", Uses = 7, FlavorIndex = 3 },
                    new HustleRecord { Id = "hustle_sellstuff", Uses = 4, FlavorIndex = 3 },
                    new HustleRecord { Id = "hustle_unknown_relic", Uses = 2, FlavorIndex = 1 },
                    new HustleRecord { Id = "hustle_dogwalk", Uses = 0, FlavorIndex = 0 }, // zero-state: must be omitted
                },
                Posts = new List<ContentPiece>
                {
                    new ContentPiece { PostIndex = 0, TopicId = "cooking", DailyLikes = new int[14], WasConsequenceWeek = true },
                },
            };

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = Bal();

            service.Save(state, cfg);
            LoadResult result = service.Load(cfg, null, null, null, null,
                new List<string> { "hustle_cafe", "hustle_dogwalk", "hustle_sellstuff" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(40, result.State.BillArrears);
            Assert.AreEqual(7, result.State.LastBillDay);
            Assert.AreEqual(14, result.State.ConsequenceUntilDay);
            Assert.AreEqual(4, result.State.HustleTicksUsedToday);

            Assert.AreEqual(3, result.State.Hustles.Count, "the zero-state dogwalk entry must be omitted");
            CollectionAssert.AreEqual(
                new[] { "hustle_cafe", "hustle_sellstuff", "hustle_unknown_relic" },
                result.State.Hustles.ConvertAll(h => h.Id));

            Assert.IsTrue(result.State.Posts[0].WasConsequenceWeek);
            Assert.IsTrue(result.Warnings.Any(w => w.StartsWith("unknown-hustle-id:hustle_unknown_relic")));
        }

        // ---- Test 20 -- THE PLAN'S PHASE-5 ACCEPTANCE SHAPE, NEVER DELETE ----
        // Reduced-scope note (reported per the dispatch brief): this replays §7.1's
        // action sequence and asserts the ledger's PINNED final numbers (cash, followers,
        // per-post totals, the follower-delta sequence, hustle/post income subtotals, and
        // the rent payment) via the REAL PostSimulator/Wallet/HustleService/BillService/
        // DayRolloverService, driven by the narrative's own stipulated per-post
        // TotalLikesTarget/ScoreSum (score generation itself is Spec A/SPEC-content-
        // creation's RNG-driven territory, already exhaustively tested there; finding a
        // seed that reproduces the narrative's exact score/budget/trend rolls was not
        // attempted). This is NOT a hand-verification of all 24 intermediate ledger rows;
        // it is a real, running replay of the mechanics Spec B/C own, checked against the
        // spec's own pinned acceptance numbers.

        [Test]
        public void SevenDayNarrative_Ledger()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 60 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var bal = Bal();
            var eco = EconomyConfig.Default();
            var simulator = new PostSimulator(state, bal, clock, eco, wallet);
            var hustleSvc = new HustleService(state, clock, wallet, Hustles(), HustleCfg(), () => false);
            var billSvc = new BillService(state, clock, wallet, Bills(), () => false);
            var dayRollover = new DayRolloverService(state, clock, wallet, bal, () => false);

            var followerLog = new List<int>();
            simulator.FollowersChanged += (total, delta) => followerLog.Add(total);
            long hustleIncome = 0;
            hustleSvc.HustleWorked += (def, paid, flavor) => hustleIncome += paid;
            var billEvents = new List<string>();
            billSvc.BillPaid += (due, tier) => billEvents.Add($"paid:{due}:{tier}");
            billSvc.BillMissed += (due, arrears) => billEvents.Add($"missed:{due}:{arrears}");

            void AdvanceTo(int targetTick)
            {
                int delta = targetTick - clock.TotalTicks;
                if (delta > 0) clock.AdvanceTicks(delta);
            }

            ContentPiece PublishAt(int postIndex, long cost, int scoreSum, int totalLikes, string tierId)
            {
                Assert.IsTrue(wallet.TrySpend(cost), $"post {postIndex} cost {cost}");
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
                    BudgetTierId = tierId,
                    BudgetOutcomeIndex = 0,
                };
                state.Posts.Add(piece);
                state.NextPostIndex = postIndex + 1;
                simulator.RegisterPost(piece);
                return piece;
            }

            AdvanceTo(2);
            AdvanceTo(5); // 3 commits
            ContentPiece a = PublishAt(0, 0, 21, 325, "budget_scrappy");

            hustleSvc.TryWork("hustle_dogwalk"); // 5 -> 6

            AdvanceTo(10);
            hustleSvc.TryWork("hustle_cafe"); // 10 -> 13 (A day1 payout fires mid-shift)

            AdvanceTo(18);
            AdvanceTo(21); // 3 commits (A day2 payout fires here)
            ContentPiece b = PublishAt(1, 25, 22, 373, "budget_standard");

            AdvanceTo(29); // A day3, B day1
            hustleSvc.TryWork("hustle_sellstuff"); // 29 -> 30
            hustleSvc.TryWork("hustle_cafe"); // 30 -> 33 (D3 cap: 1+3=4)

            AdvanceTo(36);
            AdvanceTo(37); // concept commit (A day4, B day2 fire)
            AdvanceTo(38); // production commit
            AdvanceTo(39); // polish commit
            ContentPiece c = PublishAt(2, 80, 25, 1033, "budget_premium");

            AdvanceTo(42);
            hustleSvc.TryWork("hustle_cafe"); // 42 -> 45 (A day5, B day3 fire)
            hustleSvc.TryWork("hustle_dogwalk"); // 45 -> 46 (D5 cap: 3+1=4)

            AdvanceTo(47); // C day1
            AdvanceTo(50);
            AdvanceTo(53); // 3 commits (A day6, B day4 fire)
            ContentPiece d = PublishAt(3, 25, 22, 525, "budget_standard");

            AdvanceTo(55); // C day2
            AdvanceTo(56); // RENT DUE

            Assert.AreEqual(61, state.Cash, "final cash after Day 7 rent");
            Assert.AreEqual(192, state.Followers);
            Assert.AreEqual(106, hustleIncome);

            long postIncome = 0;
            foreach (ContentPiece p in state.Posts) postIncome += p.CashEarned;
            Assert.AreEqual(65, postIncome);

            Assert.AreEqual(1, billEvents.Count);
            Assert.AreEqual("paid:40:40", billEvents[0]);
            Assert.AreEqual(0, state.BillArrears);

            CollectionAssert.AreEqual(
                new[] { 105, 113, 118, 124, 127, 136, 138, 143, 162, 163, 167, 192 },
                followerLog);
        }

        // ---- Test 21 -- THE REACHABLE-MISS PIN, NEVER DELETE ----
        // Same reduced-scope note as test 20 applies to the ledger arithmetic. The four
        // guard refusals ARE driven through a real CreationSession (the actual
        // TrySetBudgetTier gate), not re-derived.

        [Test]
        public void SpendersWeek_MissesRentAtDaySeven()
        {
            // The four guard refusals, at their exact cash levels, via a real session.
            void CheckGuard(long cash, string refusedTier, string acceptedTier)
            {
                var gState = new GameState { Seed = 1, Followers = 100, Cash = cash };
                SimulationFacade gFacade = MakeFacade(gState, withCreation: true, withBills: false, withHustles: false);
                CreationSession session = gFacade.BeginCreation();
                session.TrySetConcept("cooking", "vlog");
                gFacade.CommitCreationStage();

                Assert.IsFalse(session.TrySetBudgetTier(refusedTier), $"cash {cash}: {refusedTier} must be refused");
                Assert.AreEqual(cash, gState.Cash, "a refusal must mutate nothing");
                Assert.IsTrue(session.TrySetBudgetTier(acceptedTier), $"cash {cash}: {acceptedTier} must be accepted");
            }

            CheckGuard(60, "budget_premium", "budget_standard");
            CheckGuard(39, "budget_premium", "budget_standard");
            CheckGuard(37, "budget_premium", "budget_standard");
            CheckGuard(23, "budget_standard", "budget_scrappy");

            // The ledger: same publish cadence as §7.1, all Standard except the forced
            // final Scrappy, no hustling.
            var state = new GameState { Seed = 1, Followers = 100, Cash = 60 };
            var clock = new GameClock(32.0, 8);
            var wallet = new Wallet(state);
            var bal = Bal();
            var eco = EconomyConfig.Default();
            var simulator = new PostSimulator(state, bal, clock, eco, wallet);
            var billSvc = new BillService(state, clock, wallet, Bills(), () => false);
            var dayRollover = new DayRolloverService(state, clock, wallet, bal, () => false);

            var followerLog = new List<int>();
            simulator.FollowersChanged += (total, delta) => followerLog.Add(total);
            var billEvents = new List<string>();
            billSvc.BillPaid += (due, tier) => billEvents.Add($"paid:{due}:{tier}");
            billSvc.BillMissed += (due, arrears) => billEvents.Add($"missed:{due}:{arrears}");

            void AdvanceTo(int targetTick)
            {
                int delta = targetTick - clock.TotalTicks;
                if (delta > 0) clock.AdvanceTicks(delta);
            }

            void PublishAt(int postIndex, long cost, int scoreSum, int totalLikes, string tierId)
            {
                Assert.IsTrue(wallet.TrySpend(cost), $"post {postIndex} cost {cost}");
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
                    BudgetTierId = tierId,
                    BudgetOutcomeIndex = 0,
                };
                state.Posts.Add(piece);
                state.NextPostIndex = postIndex + 1;
                simulator.RegisterPost(piece);
            }

            AdvanceTo(5);
            PublishAt(0, 25, 22, 350, "budget_standard");
            AdvanceTo(21);
            PublishAt(1, 25, 22, 374, "budget_standard");
            AdvanceTo(39);
            PublishAt(2, 25, 22, 413, "budget_standard");
            AdvanceTo(53);
            PublishAt(3, 0, 21, 409, "budget_scrappy"); // the anti-softlock floor doing its job
            AdvanceTo(56); // RENT DUE -- MISSED

            Assert.AreEqual(33, state.Cash);
            Assert.AreEqual(167, state.Followers);

            Assert.AreEqual(1, billEvents.Count);
            Assert.AreEqual("missed:40:40", billEvents[0]);
            Assert.AreEqual(40, state.BillArrears);
            Assert.AreEqual(14, state.ConsequenceUntilDay);

            // The next post published inside the consequence week composes 900 permille
            // (no burnout, k=0) and, at S_raw 21, ScoreSum 19 (§3.4's verified row).
            Assert.IsTrue(billSvc.IsConsequenceWeek);
            Assert.AreEqual(900, billSvc.ConsequencePermille);
            int combined = 1000 * billSvc.ConsequencePermille / 1000;
            Assert.AreEqual(19, PacingService.ApplyBurnout(21, combined, 5));

            // No lose state: the facade keeps functioning after the miss.
            var wallet2 = wallet;
            Assert.IsTrue(wallet2.TrySpend(0));
        }

        // ---- Test 22 -- PLAN-economy-pacing-v2 Phase 4: SPEC-economy-income.md §8
        // revision-1's two-day amber warning (BillDueSoon), shipped alongside the
        // Phase 4 Bills view since Phase 2 did not carry this event. ----

        [Test]
        public void Bill_DueSoon_FiresOnceAtWarningWindow_WhenCashInsufficient()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(10, 0);
            var events = new List<(long due, int daysUntil)>();
            svc.BillDueSoon += (due, days) => events.Add((due, days));

            clock.AdvanceTicks(32); // day 4 boundary -- daysUntilDue 3, outside WarningDays(2)
            Assert.AreEqual(0, events.Count);

            clock.AdvanceTicks(8); // day 5 boundary -- daysUntilDue 2, cash 10 < due 40
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(40L, events[0].due);
            Assert.AreEqual(2, events[0].daysUntil);

            clock.AdvanceTicks(8); // day 6 boundary -- daysUntilDue 1, already latched this cycle
            Assert.AreEqual(1, events.Count);

            clock.AdvanceTicks(8); // day 7 boundary -- the bill actually charges (misses, cash 10)
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(40, state.BillArrears);
        }

        [Test]
        public void Bill_DueSoon_DoesNotFire_WhenCashSufficient()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(1000, 0);
            var events = new List<(long due, int daysUntil)>();
            svc.BillDueSoon += (due, days) => events.Add((due, days));

            clock.AdvanceTicks(56); // through day 7 (paid in full every boundary)

            Assert.AreEqual(0, events.Count);
        }

        [Test]
        public void Bill_DueSoon_ResetsNextCycle_AfterFiringOnce()
        {
            (GameState state, GameClock clock, Wallet wallet, BillService svc) = MakeBillRig(10, 0);
            var events = new List<(long due, int daysUntil)>();
            svc.BillDueSoon += (due, days) => events.Add((due, days));

            clock.AdvanceTicks(40); // day 5 -- fires once (cash 10 < 40)
            Assert.AreEqual(1, events.Count);

            wallet.Credit(200); // now affluent well before day 7 charges
            clock.AdvanceTicks(16); // day 6, day 7 -- day 7 pays in full (cash 210 >= 40), resets LastBillDay + latch

            clock.AdvanceTicks(32); // day 8..11, still 3+ days out -- no fire yet
            Assert.AreEqual(1, events.Count);

            wallet.TrySpend(state.Cash - 10); // drop back to 10 so the next warning window can fire
            clock.AdvanceTicks(8); // day 12 -- daysUntilDue 2 again, cash insufficient -- second-cycle warning
            Assert.AreEqual(2, events.Count);
            Assert.AreEqual(2, events[1].daysUntil);
        }
    }
}
