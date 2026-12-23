using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Scoring;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-content-gear.md §9 tests 1-7, 10, 11, 13 (tests 8-9 are DataValidationTests;
    // test 12 is CreationTests.LegacyPath_BitIdenticalWithNewGearFields; test 14 is
    // SaveRoundTripTests.Gear_AddsNoSaveKeys).
    public class GearEffortTests
    {
        // §2's 8-item grid, exactly as re-authored into the 8 GearSO assets.
        internal static GearCatalog BuildEffortCatalog()
        {
            var defs = new List<GearDef>
            {
                new GearDef("ringlight_t1", "ringlight", 1, 120, ScoreAxis.Visuals, 0.3, -0.6,
                    bonusPoints: 0, categoryCapBonus: new[] { 0, 0, 1, 0, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 0.5, 0.0, 0.0 }, stageTickReduction: 0),
                new GearDef("ringlight_t2", "ringlight", 2, 480, ScoreAxis.Visuals, 0.8, -1.3,
                    bonusPoints: 1, categoryCapBonus: new[] { 0, 0, 1, 0, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 1.1, 0.0, 0.0 }, stageTickReduction: 0),
                new GearDef("mic_t1", "mic", 1, 150, ScoreAxis.Creativity, 0.3, -0.6,
                    bonusPoints: 1, categoryCapBonus: new[] { 0, 0, 0, 1, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 0.0, 0.3, 0.0 }, stageTickReduction: 0),
                new GearDef("mic_t2", "mic", 2, 600, ScoreAxis.Creativity, 0.8, -1.3,
                    bonusPoints: 2, categoryCapBonus: new[] { 0, 0, 0, 2, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 0.0, 0.9, 0.0 }, stageTickReduction: 0),
                new GearDef("phone_t1", "phone", 1, 180, ScoreAxis.Visuals, 0.7, 0.0,
                    bonusPoints: 1, categoryCapBonus: new[] { 0, 0, 1, 0, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 0.3, 0.0, 0.0 }, stageTickReduction: 0),
                new GearDef("phone_t2", "phone", 2, 720, ScoreAxis.Visuals, 1.6, 0.0,
                    bonusPoints: 2, categoryCapBonus: new[] { 0, 0, 1, 0, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 0.9, 0.3, 0.0 }, stageTickReduction: 0),
                new GearDef("pc_t1", "pc", 1, 210, ScoreAxis.Creativity, 0.7, 0.0,
                    bonusPoints: 1, categoryCapBonus: new[] { 0, 0, 0, 0, 0 }, categoryBaselineBonus: new[] { 0.0, 0.0, 0.0, 0.0, 0.0 }, stageTickReduction: 1),
                new GearDef("pc_t2", "pc", 2, 840, ScoreAxis.Creativity, 1.6, 0.0,
                    bonusPoints: 2, categoryCapBonus: new[] { 2, 0, 0, 0, 0 }, categoryBaselineBonus: new[] { 0.7, 0.0, 0.0, 0.0, 0.0 }, stageTickReduction: 2),
            };
            return new GearCatalog(defs);
        }

        private static void AssertModifiers(EffortModifiers m, int bonusPoints, int[] caps, double[] baselines, int reduction)
        {
            Assert.AreEqual(bonusPoints, m.BonusPoints);
            CollectionAssert.AreEqual(caps, m.CategoryCapBonus);
            for (int i = 0; i < 5; i++) Assert.AreEqual(baselines[i], m.CategoryBaselineBonus[i], 1e-9, $"index {i}");
            Assert.AreEqual(reduction, m.StageTickReduction);
            Assert.AreEqual(0, m.CategoryCapBonus[(int)ScoreCategory.Freshness]);
            Assert.AreEqual(0.0, m.CategoryBaselineBonus[(int)ScoreCategory.Freshness]);
        }

        // Test 1: GearEffort_PerItemExactRows.
        [Test]
        public void GearEffort_PerItemExactRows()
        {
            GearCatalog catalog = BuildEffortCatalog();

            AssertModifiers(GearEffects.AggregateEffort(new[] { "ringlight_t1" }, catalog),
                0, new[] { 0, 0, 1, 0, 0 }, new[] { 0.0, 0.0, 0.5, 0.0, 0.0 }, 0);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "ringlight_t2" }, catalog),
                1, new[] { 0, 0, 1, 0, 0 }, new[] { 0.0, 0.0, 1.1, 0.0, 0.0 }, 0);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "mic_t1" }, catalog),
                1, new[] { 0, 0, 0, 1, 0 }, new[] { 0.0, 0.0, 0.0, 0.3, 0.0 }, 0);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "mic_t2" }, catalog),
                2, new[] { 0, 0, 0, 2, 0 }, new[] { 0.0, 0.0, 0.0, 0.9, 0.0 }, 0);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "phone_t1" }, catalog),
                1, new[] { 0, 0, 1, 0, 0 }, new[] { 0.0, 0.0, 0.3, 0.0, 0.0 }, 0);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "phone_t2" }, catalog),
                2, new[] { 0, 0, 1, 0, 0 }, new[] { 0.0, 0.0, 0.9, 0.3, 0.0 }, 0);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "pc_t1" }, catalog),
                1, new[] { 0, 0, 0, 0, 0 }, new[] { 0.0, 0.0, 0.0, 0.0, 0.0 }, 1);
            AssertModifiers(GearEffects.AggregateEffort(new[] { "pc_t2" }, catalog),
                2, new[] { 2, 0, 0, 0, 0 }, new[] { 0.7, 0.0, 0.0, 0.0, 0.0 }, 2);
        }

        // Test 2 (evidence-required: GearEffort_MidKitMatchesSpecCPlaceholder). The F-C9
        // pin -- never delete.
        [Test]
        public void GearEffort_MidKitMatchesSpecCPlaceholder()
        {
            GearCatalog catalog = BuildEffortCatalog();
            EffortModifiers mods = GearEffects.AggregateEffort(new[] { "ringlight_t1", "mic_t1", "phone_t1", "pc_t1" }, catalog);

            AssertModifiers(mods, 3, new[] { 0, 0, 2, 1, 0 }, new[] { 0.0, 0.0, 0.8, 0.3, 0.0 }, 1);
        }

        // Test 3: GearEffort_MaxedKitExact.
        [Test]
        public void GearEffort_MaxedKitExact()
        {
            GearCatalog catalog = BuildEffortCatalog();
            EffortModifiers mods = GearEffects.AggregateEffort(new[] { "ringlight_t2", "mic_t2", "phone_t2", "pc_t2" }, catalog);

            AssertModifiers(mods, 7, new[] { 2, 0, 2, 2, 0 }, new[] { 0.7, 0.0, 2.0, 1.2, 0.0 }, 2);
        }

        // Test 4: GearEffort_TiersReplaceWithinLine_StackAcrossLines.
        [Test]
        public void GearEffort_TiersReplaceWithinLine_StackAcrossLines()
        {
            GearCatalog catalog = BuildEffortCatalog();

            EffortModifiers ringBoth = GearEffects.AggregateEffort(new[] { "ringlight_t1", "ringlight_t2" }, catalog);
            Assert.AreEqual(1.1, ringBoth.CategoryBaselineBonus[(int)ScoreCategory.Visuals], 1e-9); // T2 only, not 0.5+1.1

            EffortModifiers pcBoth = GearEffects.AggregateEffort(new[] { "pc_t1", "pc_t2" }, catalog);
            Assert.AreEqual(2, pcBoth.StageTickReduction); // max (T2's 2), not sum (1+2=3)

            // A hypothetical two-LINE reduction is still max, not sum.
            var synthetic = new GearCatalog(new[]
            {
                new GearDef("speedA_t1", "speedA", 1, 100, ScoreAxis.Creativity, 0, 0, stageTickReduction: 1),
                new GearDef("speedB_t1", "speedB", 1, 100, ScoreAxis.Creativity, 0, 0, stageTickReduction: 1),
            });
            EffortModifiers twoLine = GearEffects.AggregateEffort(new[] { "speedA_t1", "speedB_t1" }, synthetic);
            Assert.AreEqual(1, twoLine.StageTickReduction); // max(1,1) == 1, NOT 1+1=2
        }

        // Test 5: GearEffort_UnknownIdSkippedSilently.
        [Test]
        public void GearEffort_UnknownIdSkippedSilently()
        {
            GearCatalog catalog = BuildEffortCatalog();

            EffortModifiers withGhost = default;
            Assert.DoesNotThrow(() => withGhost = GearEffects.AggregateEffort(new[] { "mic_t1", "ghost_t9" }, catalog));
            EffortModifiers withoutGhost = GearEffects.AggregateEffort(new[] { "mic_t1" }, catalog);

            Assert.AreEqual(withoutGhost.BonusPoints, withGhost.BonusPoints);
            CollectionAssert.AreEqual(withoutGhost.CategoryCapBonus, withGhost.CategoryCapBonus);
            CollectionAssert.AreEqual(withoutGhost.CategoryBaselineBonus, withGhost.CategoryBaselineBonus);
            Assert.AreEqual(withoutGhost.StageTickReduction, withGhost.StageTickReduction);
        }

        // Test 6: CapFor_ClampsAtMaxCategoryCap.
        [Test]
        public void CapFor_ClampsAtMaxCategoryCap()
        {
            CreationConfig cfg = CreationConfig.Default();
            var overCapped = new EffortModifiers(0, new[] { 0, 0, 3, 0, 0 }, new double[5], 0);

            Assert.AreEqual(8, cfg.CapFor(ScoreCategory.Visuals, overCapped)); // 6+3=9 clamps to 8
            Assert.AreEqual(0, cfg.CapFor(ScoreCategory.Freshness, overCapped));
            Assert.AreEqual(0, cfg.CapFor(ScoreCategory.Freshness, EffortModifiers.None));
        }

        // Test 7 (BudgetCapCoherence_AllKits) lives in CreationTests.cs -- it upgrades
        // Spec C's existing test 24 in place per the dispatch brief.

        // Test 10: CreationTicks_EffectiveStages.
        [Test]
        public void CreationTicks_EffectiveStages()
        {
            int[] baseTicks = { 1, 1, 1 };

            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, CreationTicks.EffectiveStageTicks(baseTicks, 0));
            CollectionAssert.AreEqual(new[] { 1, 1, 0 }, CreationTicks.EffectiveStageTicks(baseTicks, 1));
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, CreationTicks.EffectiveStageTicks(baseTicks, 2));
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, CreationTicks.EffectiveStageTicks(baseTicks, 3)); // clamped

            Assert.AreEqual(3, CreationTicks.TotalTicks(baseTicks, 0));
            Assert.AreEqual(2, CreationTicks.TotalTicks(baseTicks, 1));
            Assert.AreEqual(1, CreationTicks.TotalTicks(baseTicks, 2));
            Assert.AreEqual(1, CreationTicks.TotalTicks(baseTicks, 3));

            // Index 0 (Concept) is never zeroed, at any reduction.
            for (int reduction = 0; reduction <= 5; reduction++)
            {
                Assert.AreEqual(1, CreationTicks.EffectiveStageTicks(baseTicks, reduction)[0]);
            }
        }

        // Test 11: PcSpeed_DayRhythmLedger. Isolates the tick mechanic from
        // CreationSession's own score pipeline (already golden-tested in CreationTests) by
        // driving PacingService.AdvanceStage directly with the reduction gear would
        // produce, and publishing through the (gear-free, in both runs) legacy path so
        // TotalLikesTarget is verifiably identical rather than incidentally so -- same
        // seed/postIndex/followers in both runs, per §7.1's own claim that the PC buys
        // time-of-day, never throughput.
        //
        // SPEC-economy-time.md §11.4: rewritten -- this test's own subject is
        // StageTickReduction, not energy; it asserted Energy.Current == 85/99 only as a
        // proxy for elapsed ticks. Asserts Clock.TotalTicks directly now, which is more
        // honest about what it actually proves.
        [Test]
        public void PcSpeed_DayRhythmLedger()
        {
            (SimulationFacade stockFacade, ContentPiece stockPiece) = RunDayRhythm(0);
            (SimulationFacade pcFacade, ContentPiece pcPiece) = RunDayRhythm(2);

            Assert.AreEqual(5, stockPiece.PublishTickAbsolute);
            Assert.AreEqual(3, pcPiece.PublishTickAbsolute);

            stockFacade.Clock.AdvanceTicks(10 - stockFacade.Clock.TotalTicks);
            pcFacade.Clock.AdvanceTicks(10 - pcFacade.Clock.TotalTicks);
            Assert.AreEqual(10, stockFacade.Clock.TotalTicks);
            Assert.AreEqual(10, pcFacade.Clock.TotalTicks);

            Assert.AreEqual(13, stockPiece.PublishTickAbsolute + 8);
            Assert.AreEqual(11, pcPiece.PublishTickAbsolute + 8);

            Assert.AreEqual(stockPiece.TotalLikesTarget, pcPiece.TotalLikesTarget);
        }

        private static (SimulationFacade facade, ContentPiece piece) RunDayRhythm(int reduction)
        {
            BalanceConfig balCfg = BalanceConfig.Default();
            balCfg.RealSecondsPerGameDay = 32.0;
            DayCycleConfig dayCfg = DayCycleConfig.Default();
            var profile = new CreatorProfile { StartingFollowers = 300, CreativityBaseline = 6.0, VisualsBaseline = 5.6, ScoreVariance = 4.0 };
            var topics = new List<TopicDef> { new TopicDef("gaming", 1.10f, 1.00f) };

            var state = new GameState { Seed = 1, Followers = 300, ClockTotalTicks = dayCfg.WakeTickOfDay };
            var facade = new SimulationFacade(state, balCfg, profile, topics,
                EconomyConfig.Default(), null, null, null, null, null, null, dayCfg);

            Assert.AreEqual(dayCfg.WakeTickOfDay, facade.Clock.TotalTicks);

            facade.Pacing.AdvanceStage(0, reduction); // Concept -> Production
            facade.Pacing.AdvanceStage(1, reduction); // Production -> Polish
            facade.Pacing.AdvanceStage(2, reduction); // Polish -> Ready

            ContentPiece piece = facade.PublishPost("gaming");
            return (facade, piece);
        }

        // Test 13: GearService_ExposesBothAggregatesAndEventOrder.
        [Test]
        public void GearService_ExposesBothAggregatesAndEventOrder()
        {
            var state = new GameState { Cash = 5000 };
            var wallet = new Wallet(state);
            var service = new GearService(state, BuildEffortCatalog(), wallet);

            var order = new List<string>();
            wallet.CashChanged += (_, _) => order.Add("CashChanged");
            service.GearPurchased += _ => order.Add("GearPurchased");
            service.ModifiersChanged += _ => order.Add("ModifiersChanged");
            service.EffortModifiersChanged += _ => order.Add("EffortModifiersChanged");

            PurchaseResult result = service.TryPurchase("pc_t1");

            Assert.AreEqual(PurchaseResult.Success, result);
            CollectionAssert.AreEqual(new[] { "CashChanged", "GearPurchased", "ModifiersChanged", "EffortModifiersChanged" }, order);

            Assert.AreEqual(1, service.CurrentEffortModifiers.BonusPoints);
            Assert.AreEqual(1, service.CurrentEffortModifiers.StageTickReduction);
            Assert.AreEqual(0.7, service.CurrentModifiers.CreativityBaselineBonus, 1e-9); // legacy aggregate also refreshed
        }

        private static List<TopicDef> Topics() => new List<TopicDef> { new TopicDef("gaming", 1.10f, 1.00f) };

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 300,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        // Test 12: LegacyPath_BitIdenticalWithNewGearFields -- the C15 companion, never
        // delete. Proves the appended Spec F payload on GearDef/GearSO has ZERO effect on
        // the legacy triangular-draw path: a catalog built with the old 7-arg GearDef ctor
        // (no new fields) and a catalog built with the full 11-arg §2 grid (same
        // Axis/BaselineBonus/VarianceDelta) publish bit-identical posts.
        [Test]
        public void LegacyPath_BitIdenticalWithNewGearFields()
        {
            GearCatalog legacyOnlyCatalog = GearEffectTests.BuildCatalog();
            GearCatalog reAuthoredCatalog = BuildEffortCatalog();
            var ownedIds = new[] { "ringlight_t1", "mic_t1", "phone_t1", "pc_t1" };

            var stateA = new GameState { Seed = 777, Followers = 300, OwnedGearIds = new List<string>(ownedIds) };
            var facadeA = new SimulationFacade(stateA, BalanceConfig.Default(), Profile(), Topics(), null, legacyOnlyCatalog);
            ContentPiece pieceA = facadeA.PublishPost("gaming");

            var stateB = new GameState { Seed = 777, Followers = 300, OwnedGearIds = new List<string>(ownedIds) };
            var facadeB = new SimulationFacade(stateB, BalanceConfig.Default(), Profile(), Topics(), null, reAuthoredCatalog);
            ContentPiece pieceB = facadeB.PublishPost("gaming");

            Assert.AreEqual(pieceA.Creativity, pieceB.Creativity);
            Assert.AreEqual(pieceA.Freshness, pieceB.Freshness);
            Assert.AreEqual(pieceA.Visuals, pieceB.Visuals);
            Assert.AreEqual(pieceA.ScoreSum, pieceB.ScoreSum);
            Assert.AreEqual(pieceA.RngFactor, pieceB.RngFactor);
            Assert.AreEqual(pieceA.TotalLikesTarget, pieceB.TotalLikesTarget);
        }
    }
}
