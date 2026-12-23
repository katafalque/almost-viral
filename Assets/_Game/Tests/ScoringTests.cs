using Game.Core;
using Game.Core.Scoring;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-content-scores.md §8 (tests 1, 3-7, 11-14; tests 2, 16 are DataValidationTests
    // asset-pins; test 8 is SaveMigrationTests; test 9 is SaveRoundTripTests; test 10 is
    // SaveMigrationTests; test 15 is Phase 4 -- 5-row pip UI, not built this dispatch).
    public class ScoringTests
    {
        [Test]
        public void ScoreCategory_OrderIsPinned()
        {
            Assert.AreEqual(0, (int)ScoreCategory.Creativity);
            Assert.AreEqual(1, (int)ScoreCategory.Freshness);
            Assert.AreEqual(2, (int)ScoreCategory.Visuals);
            Assert.AreEqual(3, (int)ScoreCategory.Production);
            Assert.AreEqual(4, (int)ScoreCategory.Engagement);
        }

        [Test]
        public void WeightedSumPermille_ExactRows()
        {
            FormatWeights tutorial = ContentDepthFixtures.Tutorial().Weights;
            FormatWeights challenge = ContentDepthFixtures.Challenge().Weights;
            FormatWeights review = ContentDepthFixtures.Review().Weights;

            Assert.AreEqual(7125, ScoreWeighting.WeightedSumPermille(new ScoreSet(1, 10, 6, 9, 5), tutorial));
            Assert.AreEqual(5600, ScoreWeighting.WeightedSumPermille(new ScoreSet(9, 10, 1, 2, 8), tutorial));
            Assert.AreEqual(7900, ScoreWeighting.WeightedSumPermille(new ScoreSet(7, 7, 9, 3, 10), challenge));
            Assert.AreEqual(6125, ScoreWeighting.WeightedSumPermille(new ScoreSet(5, 6, 6, 8, 5), review));

            Assert.AreEqual(9000, ScoreWeighting.WeightedSumPermille(new ScoreSet(9, 9, 9, 9, 9), FormatWeights.Balanced));
            Assert.AreEqual(7000, ScoreWeighting.WeightedSumPermille(new ScoreSet(8, 6, 7, 7, 7), FormatWeights.Balanced));
        }

        [Test]
        public void ScoreSum_ExactRows()
        {
            FormatWeights tutorial = ContentDepthFixtures.Tutorial().Weights;
            FormatWeights challenge = ContentDepthFixtures.Challenge().Weights;
            FormatWeights review = ContentDepthFixtures.Review().Weights;

            Assert.AreEqual(21, ScoreWeighting.ScoreSum(new ScoreSet(1, 10, 6, 9, 5), tutorial));
            Assert.AreEqual(17, ScoreWeighting.ScoreSum(new ScoreSet(9, 10, 1, 2, 8), tutorial));
            Assert.AreEqual(24, ScoreWeighting.ScoreSum(new ScoreSet(7, 7, 9, 3, 10), challenge));
            Assert.AreEqual(18, ScoreWeighting.ScoreSum(new ScoreSet(5, 6, 6, 8, 5), review));

            Assert.AreEqual(28, ScoreWeighting.ScoreSum(new ScoreSet(7, 10, 10, 10, 9), tutorial));
            Assert.AreEqual(30, ScoreWeighting.ScoreSum(new ScoreSet(10, 10, 10, 10, 10), FormatWeights.Balanced));
            Assert.AreEqual(3, ScoreWeighting.ScoreSum(new ScoreSet(1, 1, 1, 1, 1), FormatWeights.Balanced));
        }

        [Test]
        public void ScoreSum_UniformVectorIsThriceTheValue()
        {
            foreach (FormatDefLike fd in AllWeightSetsIncludingBalanced())
            {
                Assert.AreEqual(27, ScoreWeighting.ScoreSum(new ScoreSet(9, 9, 9, 9, 9), fd.Weights), fd.Name);
                Assert.AreEqual(30, ScoreWeighting.ScoreSum(new ScoreSet(10, 10, 10, 10, 10), fd.Weights), fd.Name);
                Assert.AreEqual(3, ScoreWeighting.ScoreSum(new ScoreSet(1, 1, 1, 1, 1), fd.Weights), fd.Name);
            }
        }

        [Test]
        public void Migration_MeanFill_SumPreserving_Rows()
        {
            AssertMeanFillPreservesSum(9, 9, 9, 27);
            AssertMeanFillPreservesSum(8, 6, 7, 21);
            AssertMeanFillPreservesSum(10, 1, 10, 21);
            AssertMeanFillPreservesSum(4, 4, 5, 13);
            AssertMeanFillPreservesSum(5, 5, 4, 14);
            AssertMeanFillPreservesSum(2, 2, 1, 5);
        }

        // "The theorem, brute-forced. Never delete." -- all 1000 legacy triples.
        [Test]
        public void Migration_MeanFill_SumPreserving_Exhaustive()
        {
            for (int c = 1; c <= 10; c++)
            {
                for (int f = 1; f <= 10; f++)
                {
                    for (int v = 1; v <= 10; v++)
                    {
                        AssertMeanFillPreservesSum(c, f, v, c + f + v);
                    }
                }
            }
        }

        private static void AssertMeanFillPreservesSum(int c, int f, int v, int expectedSum)
        {
            var legacy = new ScoreTriple(c, f, v);
            ScoreSet migrated = ScoreSet.FromLegacy(legacy);
            int recomputed = ScoreWeighting.ScoreSum(migrated, FormatWeights.Balanced);
            Assert.AreEqual(expectedSum, recomputed, $"({c},{f},{v})");
        }

        [Test]
        public void Regression_OldNineVsNewMax()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            double r = LikeCurve.Reach(300, 1.0f, cfg);
            Assert.AreEqual(541.0511776651531, r, 1e-9);

            FormatWeights tutorial = ContentDepthFixtures.Tutorial().Weights;

            // R1: legacy 9/9/9, migrated (Balanced).
            int s1 = ScoreWeighting.ScoreSum(ScoreSet.FromLegacy(new ScoreTriple(9, 9, 9)), FormatWeights.Balanced);
            Assert.AreEqual(27, s1);
            double m1 = LikeCurve.QualityMultiplier(s1, cfg);
            Assert.AreEqual(1.658, m1, 1e-9);
            int likes1 = LikeCurve.ComputeTotal(m1, r, 1.0);
            Assert.AreEqual(897, likes1);

            // R2: new, all five at 10 (any weights).
            int s2 = ScoreWeighting.ScoreSum(new ScoreSet(10, 10, 10, 10, 10), FormatWeights.Balanced);
            Assert.AreEqual(30, s2);
            double m2 = LikeCurve.QualityMultiplier(s2, cfg);
            Assert.AreEqual(2.000, m2, 1e-9);
            int likes2 = LikeCurve.ComputeTotal(m2, r, 1.0);
            Assert.AreEqual(1082, likes2);

            // R3: new, realistically maxed (Spec C §7 kit, Tutorial).
            int s3 = ScoreWeighting.ScoreSum(new ScoreSet(7, 10, 10, 10, 9), tutorial);
            Assert.AreEqual(28, s3);
            double m3 = LikeCurve.QualityMultiplier(s3, cfg);
            Assert.AreEqual(1.768, m3, 1e-9);
            int likes3 = LikeCurve.ComputeTotal(m3, r, 1.0);
            Assert.AreEqual(957, likes3);

            // R4: legacy 8/6/7, migrated.
            int s4 = ScoreWeighting.ScoreSum(ScoreSet.FromLegacy(new ScoreTriple(8, 6, 7)), FormatWeights.Balanced);
            Assert.AreEqual(21, s4);
            double m4 = LikeCurve.QualityMultiplier(s4, cfg);
            Assert.AreEqual(1.082, m4, 1e-9);
            int likes4 = LikeCurve.ComputeTotal(m4, r, 1.0);
            Assert.AreEqual(585, likes4);

            Assert.AreEqual(1.2063, m2 / m1, 1e-3);
            Assert.AreEqual(1.0663, m3 / m1, 1e-3);
        }

        [Test]
        public void MinEffectiveScoreSum_IsFive()
        {
            Assert.AreEqual(5, DayCycleConfig.Default().MinEffectiveScoreSum);

            Assert.AreEqual(5, PacingService.ApplyBurnout(5, 650, 5));
            Assert.AreEqual(5, PacingService.ApplyBurnout(5, 400, 5));
            Assert.AreEqual(5, PacingService.ApplyBurnout(12, 400, 5));
            Assert.AreEqual(12, PacingService.ApplyBurnout(18, 650, 5));
            Assert.AreEqual(16, PacingService.ApplyBurnout(24, 650, 5));
        }

        [Test]
        public void FreshnessCrossover_HoldsAtQEight()
        {
            BalanceConfig cfg = BalanceConfig.Default();

            foreach (FormatDefLike fd in AllFormatWeightSets())
            {
                int s10 = ScoreWeighting.ScoreSum(new ScoreSet(8, 10, 8, 8, 8), fd.Weights);
                int s6 = ScoreWeighting.ScoreSum(new ScoreSet(8, 6, 8, 8, 8), fd.Weights);
                int s3 = ScoreWeighting.ScoreSum(new ScoreSet(8, 3, 8, 8, 8), fd.Weights);

                Assert.AreEqual(26, s10, fd.Name);
                Assert.AreEqual(23, s6, fd.Name);
                Assert.AreEqual(20, s3, fd.Name);

                double m10 = LikeCurve.QualityMultiplier(s10, cfg);
                double m6 = LikeCurve.QualityMultiplier(s6, cfg);
                double m3 = LikeCurve.QualityMultiplier(s3, cfg);

                Assert.Greater(m10 / m3, 1.45, fd.Name);
                Assert.Less(m10 / m6, 1.45, fd.Name);
                Assert.AreEqual(1.552, m10 / m3, 1e-3, fd.Name);
                Assert.AreEqual(1.2337, m10 / m6, 1e-3, fd.Name);
            }
        }

        [Test]
        public void FreshnessCrossover_DocumentedSofteningAtMaxedQ()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            // NOT FormatWeights.Balanced -- Balanced weighs Freshness at 200, not the
            // LOCKED 250 every authored format carries (SPEC-content-scores.md §3.1);
            // the four allocatable weights of any authored format always sum to 750.
            FormatWeights authored = ContentDepthFixtures.Story().Weights;

            // q = 8.5: holds.
            int sHigh85 = ScoreSumAtUniformQ(8.5, 10, authored);
            int sLow85 = ScoreSumAtUniformQ(8.5, 3, authored);
            Assert.AreEqual(27, sHigh85);
            Assert.AreEqual(21, sLow85);
            double ratio85 = LikeCurve.QualityMultiplier(sHigh85, cfg) / LikeCurve.QualityMultiplier(sLow85, cfg);
            Assert.Greater(ratio85, 1.45);
            Assert.AreEqual(1.5324, ratio85, 1e-3);

            // q = 8.75: breaks.
            int sHigh875 = ScoreSumAtUniformQ(8.75, 10, authored);
            int sLow875 = ScoreSumAtUniformQ(8.75, 3, authored);
            Assert.AreEqual(27, sHigh875);
            Assert.AreEqual(22, sLow875);
            double ratio875 = LikeCurve.QualityMultiplier(sHigh875, cfg) / LikeCurve.QualityMultiplier(sLow875, cfg);
            Assert.Less(ratio875, 1.45);
            Assert.AreEqual(1.4195, ratio875, 1e-3);
        }

        private static int ScoreSumAtUniformQ(double q, int freshness, FormatWeights weights)
        {
            // q is a fractional uniform craft level; ScoreSum works on ints, so compute
            // the weighted-permille sum directly at the fractional value (matching the
            // spec's own §3.1 arithmetic) rather than through the integer ScoreSet type.
            int freshnessWeight = weights.Permille[(int)ScoreCategory.Freshness];
            int otherWeightsSum = 1000 - freshnessWeight; // the 4 allocatable weights, always 750
            double sumPermille = otherWeightsSum * q + freshnessWeight * freshness;
            double raw = 3.0 * sumPermille / 1000.0;
            int rounded = (int)MathUtil.RoundHalfAway(raw);
            return rounded < 3 ? 3 : rounded > 30 ? 30 : rounded;
        }

        private readonly struct FormatDefLike
        {
            public readonly string Name;
            public readonly FormatWeights Weights;
            public FormatDefLike(string name, FormatWeights weights) { Name = name; Weights = weights; }
        }

        private static FormatDefLike[] AllFormatWeightSets()
        {
            return new[]
            {
                new FormatDefLike("tutorial", ContentDepthFixtures.Tutorial().Weights),
                new FormatDefLike("vlog", ContentDepthFixtures.Vlog().Weights),
                new FormatDefLike("challenge", ContentDepthFixtures.Challenge().Weights),
                new FormatDefLike("review", ContentDepthFixtures.Review().Weights),
                new FormatDefLike("story", ContentDepthFixtures.Story().Weights),
            };
        }

        private static FormatDefLike[] AllWeightSetsIncludingBalanced()
        {
            var all = new System.Collections.Generic.List<FormatDefLike>(AllFormatWeightSets())
            {
                new FormatDefLike("balanced", FormatWeights.Balanced),
            };
            return all.ToArray();
        }
    }
}
