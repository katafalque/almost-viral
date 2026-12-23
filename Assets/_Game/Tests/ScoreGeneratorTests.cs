using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ScoreGeneratorTests
    {
        private static BalanceConfig Cfg() => BalanceConfig.Default();

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 100,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        // Spec test 4: five (u_a, u_b) pairs -> exact Creativity/Visuals integers (§2.1 table).
        [TestCase(0.50, 0.50, 6, 6)]
        [TestCase(0.90, 0.85, 9, 9)]
        [TestCase(0.10, 0.20, 3, 3)]
        [TestCase(0.99, 0.99, 10, 10)]
        [TestCase(0.00, 0.00, 2, 2)]
        public void ComputeTriangularScore_WorkedExamples_MatchSpec(double uA, double uB, int expectedCreativity, int expectedVisuals)
        {
            int creativity = ScoreGenerator.ComputeTriangularScore(uA, uB, 6.0, 4.0);
            int visuals = ScoreGenerator.ComputeTriangularScore(uA, uB, 5.6, 4.0);

            Assert.AreEqual(expectedCreativity, creativity);
            Assert.AreEqual(expectedVisuals, visuals);
        }

        // Spec test 5: scores always clamp to [1, 10] across 10,000 seeded draws.
        [Test]
        public void Generate_TenThousandSeeds_ScoresAlwaysClamped()
        {
            var cfg = Cfg();
            var profile = Profile();
            var topic = new TopicDef("gaming", 1.10f, 1.00f);

            for (int seed = 0; seed < 10000; seed++)
            {
                var state = new GameState { Seed = seed };
                var rng = new DeterministicRng((ulong)seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL);
                ScoreTriple triple = ScoreGenerator.Generate(state, topic, profile, cfg, ref rng);

                Assert.GreaterOrEqual(triple.Creativity, 1);
                Assert.LessOrEqual(triple.Creativity, 10);
                Assert.GreaterOrEqual(triple.Visuals, 1);
                Assert.LessOrEqual(triple.Visuals, 10);
                Assert.GreaterOrEqual(triple.Freshness, 1);
                Assert.LessOrEqual(triple.Freshness, 10);
            }
        }

        // Spec test 6: freshness sequence from §2.2 rows 1-10 -> 10, 6, 3, 1, 1, 10, 4, 7, 10, 8.
        [Test]
        public void ComputeFreshness_WorkedSequence_MatchesSpec()
        {
            var cfg = Cfg();
            var gaming = new TopicDef("gaming", 1.10f, 1.00f);
            var cooking = new TopicDef("cooking", 1.00f, 1.00f);
            var fitness = new TopicDef("fitness", 0.95f, 1.00f);

            var sequence = new[] { gaming, gaming, gaming, gaming, gaming, cooking, gaming, cooking, fitness, gaming };
            var expected = new[] { 10, 6, 3, 1, 1, 10, 4, 7, 10, 8 };

            var state = new GameState();

            for (int i = 0; i < sequence.Length; i++)
            {
                TopicDef topic = sequence[i];
                int freshness = ScoreGenerator.ComputeFreshness(state, topic, cfg);
                Assert.AreEqual(expected[i], freshness, $"Row {i + 1} freshness mismatch.");

                state.RecentTopicIds.Insert(0, topic.Id);
                if (state.RecentTopicIds.Count > cfg.TopicHistoryLength)
                {
                    state.RecentTopicIds.RemoveRange(cfg.TopicHistoryLength, state.RecentTopicIds.Count - cfg.TopicHistoryLength);
                }
            }
        }

        // Spec test 7: FreshnessResistance = 0.5 with lag-1 repeat -> penalty round(4 * 0.5) = 2 -> Freshness 8.
        [Test]
        public void ComputeFreshness_HalfResistanceLag1Repeat_PenaltyRoundsToTwo()
        {
            var cfg = Cfg();
            var topic = new TopicDef("gaming", 1.10f, 0.5f);
            var state = new GameState();
            state.RecentTopicIds.Add("gaming");

            int freshness = ScoreGenerator.ComputeFreshness(state, topic, cfg);

            Assert.AreEqual(8, freshness);
        }

        // Spec test 8: Freshness consumes zero RNG — identical rng state twice yields identical
        // Creativity/Visuals regardless of topic history.
        [Test]
        public void Generate_DifferentHistory_SameRngState_CreativityAndVisualsUnaffected()
        {
            var cfg = Cfg();
            var profile = Profile();
            var topic = new TopicDef("gaming", 1.10f, 1.00f);

            var stateEmpty = new GameState();
            var stateFull = new GameState();
            stateFull.RecentTopicIds.AddRange(new List<string> { "gaming", "gaming", "gaming", "gaming" });

            var rngA = new DeterministicRng(99);
            var rngB = new DeterministicRng(99);

            ScoreTriple a = ScoreGenerator.Generate(stateEmpty, topic, profile, cfg, ref rngA);
            ScoreTriple b = ScoreGenerator.Generate(stateFull, topic, profile, cfg, ref rngB);

            Assert.AreEqual(a.Creativity, b.Creativity);
            Assert.AreEqual(a.Visuals, b.Visuals);
            Assert.AreNotEqual(a.Freshness, b.Freshness); // history differs, freshness must differ here
        }
    }
}
