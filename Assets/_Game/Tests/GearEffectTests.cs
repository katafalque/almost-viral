using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-money-gear.md §9 tests 15-20.
    public class GearEffectTests
    {
        // §4.2's eight tiers, exactly as tabulated.
        internal static GearCatalog BuildCatalog()
        {
            var defs = new List<GearDef>
            {
                new GearDef("ringlight_t1", "ringlight", 1, 120, ScoreAxis.Visuals, 0.3, -0.6),
                new GearDef("ringlight_t2", "ringlight", 2, 480, ScoreAxis.Visuals, 0.8, -1.3),
                new GearDef("mic_t1", "mic", 1, 150, ScoreAxis.Creativity, 0.3, -0.6),
                new GearDef("mic_t2", "mic", 2, 600, ScoreAxis.Creativity, 0.8, -1.3),
                new GearDef("phone_t1", "phone", 1, 180, ScoreAxis.Visuals, 0.7, 0.0),
                new GearDef("phone_t2", "phone", 2, 720, ScoreAxis.Visuals, 1.6, 0.0),
                new GearDef("pc_t1", "pc", 1, 210, ScoreAxis.Creativity, 0.7, 0.0),
                new GearDef("pc_t2", "pc", 2, 840, ScoreAxis.Creativity, 1.6, 0.0),
            };
            return new GearCatalog(defs);
        }

        // Spec test 15: tiers replace within a line; cross-line effects on the same axis stack.
        [Test]
        public void Aggregate_TiersReplaceWithinLine_AndStackAcrossLines()
        {
            GearCatalog catalog = BuildCatalog();

            ScoreModifiers ringOnly = GearEffects.Aggregate(new[] { "ringlight_t1", "ringlight_t2" }, catalog);
            Assert.AreEqual(0.8, ringOnly.VisualsBaselineBonus, 1e-9);
            Assert.AreEqual(-1.3, ringOnly.VisualsVarianceDelta, 1e-9);

            ScoreModifiers withPhone = GearEffects.Aggregate(new[] { "ringlight_t1", "ringlight_t2", "phone_t2" }, catalog);
            Assert.AreEqual(2.4, withPhone.VisualsBaselineBonus, 1e-9);
            Assert.AreEqual(-1.3, withPhone.VisualsVarianceDelta, 1e-9);
        }

        // Spec test 16: unknown owned ids are skipped silently, no exception.
        [Test]
        public void Aggregate_UnknownOwnedId_IsSkippedSilently()
        {
            GearCatalog catalog = BuildCatalog();

            ScoreModifiers withGhost = default;
            Assert.DoesNotThrow(() => withGhost = GearEffects.Aggregate(new[] { "ringlight_t1", "ghost_t1" }, catalog));
            ScoreModifiers withoutGhost = GearEffects.Aggregate(new[] { "ringlight_t1" }, catalog);

            Assert.AreEqual(withoutGhost.VisualsBaselineBonus, withGhost.VisualsBaselineBonus);
            Assert.AreEqual(withoutGhost.VisualsVarianceDelta, withGhost.VisualsVarianceDelta);
            Assert.AreEqual(withoutGhost.CreativityBaselineBonus, withGhost.CreativityBaselineBonus);
            Assert.AreEqual(withoutGhost.CreativityVarianceDelta, withGhost.CreativityVarianceDelta);
        }

        // Spec test 17: median draw (tri=0), before/after gear on Creativity.
        [Test]
        public void ComputeTriangularScore_MedianDraw_ExactBeforeAfter()
        {
            Assert.AreEqual(6, ScoreGenerator.ComputeTriangularScore(0.5, 0.5, 6.0, 4.0));
            Assert.AreEqual(7, ScoreGenerator.ComputeTriangularScore(0.5, 0.5, 6.7, 4.0));
            Assert.AreEqual(8, ScoreGenerator.ComputeTriangularScore(0.5, 0.5, 8.4, 2.7));
        }

        // Spec test 18: unlucky draw (tri=-0.9) shows the floor lift.
        [Test]
        public void ComputeTriangularScore_UnluckyDraw_ShowsFloorLift()
        {
            Assert.AreEqual(2, ScoreGenerator.ComputeTriangularScore(0.05, 0.05, 6.0, 4.0));
            Assert.AreEqual(4, ScoreGenerator.ComputeTriangularScore(0.05, 0.05, 6.8, 2.7)); // mic_t2 only
            Assert.AreEqual(4, ScoreGenerator.ComputeTriangularScore(0.05, 0.05, 7.6, 4.0)); // pc_t2 only
            Assert.AreEqual(6, ScoreGenerator.ComputeTriangularScore(0.05, 0.05, 8.4, 2.7)); // both
        }

        // Spec test 19: lucky draw (tri=+0.9) shows the documented peak-for-floor tradeoff.
        [Test]
        public void ComputeTriangularScore_LuckyDraw_ShowsCeilingTradeoff()
        {
            Assert.AreEqual(10, ScoreGenerator.ComputeTriangularScore(0.95, 0.95, 6.0, 4.0));
            Assert.AreEqual(9, ScoreGenerator.ComputeTriangularScore(0.95, 0.95, 6.8, 2.7)); // mic_t2 only
            Assert.AreEqual(10, ScoreGenerator.ComputeTriangularScore(0.95, 0.95, 7.6, 4.0)); // pc_t2 only, clamped
            Assert.AreEqual(10, ScoreGenerator.ComputeTriangularScore(0.95, 0.95, 8.4, 2.7)); // both, clamped
        }

        // Spec test 20: guards the 150 green tests and every saved seed — the 6-arg
        // overload called with ScoreModifiers.None must be bit-identical to the 5-arg
        // overload, for 100 consecutive post indices, same seed, same state.
        [Test]
        public void ScoreGenerator_NoModifiers_IsBitIdenticalToLegacyOverload()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            var profile = new CreatorProfile
            {
                StartingFollowers = 100,
                CreativityBaseline = 6.0,
                VisualsBaseline = 5.6,
                ScoreVariance = 4.0,
            };
            var topic = new TopicDef("gaming", 1.10f, 1.00f);

            for (int postIndex = 0; postIndex < 100; postIndex++)
            {
                var state = new GameState { Seed = 42 };
                ulong postSeed = (ulong)state.Seed * 0x9E3779B97F4A7C15UL
                                + (ulong)(postIndex + 1) * 0xD1B54A32D192ED03UL;

                var rngLegacy = new DeterministicRng(postSeed);
                ScoreTriple legacy = ScoreGenerator.Generate(state, topic, profile, cfg, ref rngLegacy);

                var rngNew = new DeterministicRng(postSeed);
                ScoreTriple withNone = ScoreGenerator.Generate(state, topic, profile, cfg, ScoreModifiers.None, ref rngNew);

                Assert.AreEqual(legacy.Creativity, withNone.Creativity, $"Creativity diverged at post {postIndex}.");
                Assert.AreEqual(legacy.Freshness, withNone.Freshness, $"Freshness diverged at post {postIndex}.");
                Assert.AreEqual(legacy.Visuals, withNone.Visuals, $"Visuals diverged at post {postIndex}.");
            }
        }
    }
}
