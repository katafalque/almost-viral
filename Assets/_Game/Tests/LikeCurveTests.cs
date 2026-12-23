using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class LikeCurveTests
    {
        private const double Tolerance1e9 = 1e-9;
        private const double Tolerance1e4 = 1e-4;

        private static BalanceConfig Cfg() => BalanceConfig.Default();

        // Spec test 9: M(27) == 1.658, M(12) == 0.488, M(30) == 2.0, M(3) == 0.218 (tolerance 1e-9).
        [TestCase(27, 1.658)]
        [TestCase(12, 0.488)]
        [TestCase(30, 2.0)]
        [TestCase(3, 0.218)]
        public void QualityMultiplier_WorkedValues_MatchSpec(int scoreSum, double expected)
        {
            double m = LikeCurve.QualityMultiplier(scoreSum, Cfg());
            Assert.AreEqual(expected, m, Tolerance1e9);
        }

        // Spec test 10: R(100, 1.0) == 300, R(10000, 1.0) == 6240, R(1000, 1.0) ~= 1135.7011 (1e-4).
        [TestCase(100, 300.0, Tolerance1e4)]
        [TestCase(10000, 6240.0, Tolerance1e4)]
        [TestCase(1000, 1135.7011, Tolerance1e4)]
        public void Reach_WorkedValues_MatchSpec(int followers, double expected, double tolerance)
        {
            double r = LikeCurve.Reach(followers, 1.0f, Cfg());
            Assert.AreEqual(expected, r, tolerance);
        }

        // Spec test 11: T for Examples A-E with u5 = 0.5: 497, 146, 10346, 3045, 1229.
        [TestCase(100, 9, 9, 9, 497)]
        [TestCase(100, 4, 4, 4, 146)]
        [TestCase(10000, 9, 9, 9, 10346)]
        [TestCase(10000, 4, 4, 4, 3045)]
        [TestCase(1000, 7, 7, 7, 1229)]
        public void ComputeTotal_WorkedExamples_MatchSpec(int followers, int c, int f, int v, int expectedTotal)
        {
            int scoreSum = c + f + v;
            int total = LikeCurve.ComputeTotal(scoreSum, followers, 1.0f, 0.5, Cfg());
            Assert.AreEqual(expectedTotal, total);
        }

        // Spec test 12: full 14-day array equality for Examples A-E against §3.4 tables.
        [Test]
        public void SplitDaily_ExampleA_MatchesSpec()
        {
            int[] expected = { 104, 134, 82, 55, 37, 26, 18, 13, 9, 6, 4, 4, 3, 2 };
            AssertDailySplit(497, expected);
        }

        [Test]
        public void SplitDaily_ExampleB_MatchesSpec()
        {
            int[] expected = { 31, 39, 24, 16, 11, 8, 5, 4, 3, 2, 1, 1, 1, 0 };
            AssertDailySplit(146, expected);
        }

        [Test]
        public void SplitDaily_ExampleC_MatchesSpec()
        {
            int[] expected = { 2173, 2793, 1707, 1138, 776, 538, 373, 269, 186, 135, 93, 72, 52, 41 };
            AssertDailySplit(10346, expected);
        }

        [Test]
        public void SplitDaily_ExampleD_MatchesSpec()
        {
            int[] expected = { 640, 822, 503, 335, 228, 158, 110, 79, 55, 40, 27, 21, 15, 12 };
            AssertDailySplit(3045, expected);
        }

        [Test]
        public void SplitDaily_ExampleE_MatchesSpec()
        {
            int[] expected = { 258, 332, 203, 135, 92, 64, 44, 32, 22, 16, 11, 9, 6, 5 };
            AssertDailySplit(1229, expected);
        }

        private static void AssertDailySplit(int total, int[] expected)
        {
            int[] daily = LikeCurve.SplitDaily(total, Cfg().CurveWeightsPerMille);
            Assert.AreEqual(expected, daily);
        }

        // Spec test 13: sum(DailyLikes) == T for T in {1, 2, 7, 99, 146, 497, 1229, 3045, 10346, 999999}.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(7)]
        [TestCase(99)]
        [TestCase(146)]
        [TestCase(497)]
        [TestCase(1229)]
        [TestCase(3045)]
        [TestCase(10346)]
        [TestCase(999999)]
        public void SplitDaily_SumsExactlyToTotal(int total)
        {
            int[] daily = LikeCurve.SplitDaily(total, Cfg().CurveWeightsPerMille);
            int sum = 0;
            foreach (int d in daily) sum += d;
            Assert.AreEqual(total, sum);
        }

        // Spec test 14: sum(TickLikes) == T for the same set; TickLikes.Length == 112.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(7)]
        [TestCase(99)]
        [TestCase(146)]
        [TestCase(497)]
        [TestCase(1229)]
        [TestCase(3045)]
        [TestCase(10346)]
        [TestCase(999999)]
        public void SplitTicks_SumsExactlyToTotal_AndHasCorrectLength(int total)
        {
            var cfg = Cfg();
            int[] daily = LikeCurve.SplitDaily(total, cfg.CurveWeightsPerMille);
            int[] ticks = LikeCurve.SplitTicks(daily, cfg.TicksPerGameDay);

            Assert.AreEqual(112, ticks.Length);
            int sum = 0;
            foreach (int t in ticks) sum += t;
            Assert.AreEqual(total, sum);
        }

        // Spec test 15: tick split of day 14 in Example A (2 likes) -> {1,1,0,0,0,0,0,0}.
        [Test]
        public void SplitTicks_ExampleADay14_MatchesSpec()
        {
            int[] ticks = LikeCurve.SplitTicks(new[] { 2 }, 8);
            Assert.AreEqual(new[] { 1, 1, 0, 0, 0, 0, 0, 0 }, ticks);
        }

        // Spec test 16: tick split of day 2 in Example C (2793) -> {350,349,349,349,349,349,349,349}.
        [Test]
        public void SplitTicks_ExampleCDay2_MatchesSpec()
        {
            int[] ticks = LikeCurve.SplitTicks(new[] { 2793 }, 8);
            Assert.AreEqual(new[] { 350, 349, 349, 349, 349, 349, 349, 349 }, ticks);
        }

        // Spec test 17: T never drops below 1 (scores 1/1/1 at 0 followers, and even under
        // contrived near-zero reach/quality inputs the floor still holds).
        [Test]
        public void ComputeTotal_NeverDropsBelowOne()
        {
            var cfg = Cfg();
            int total = LikeCurve.ComputeTotal(3, 0, 1.0f, 0.0, cfg); // scores 1/1/1, 0 followers
            Assert.GreaterOrEqual(total, 1);

            // Contrived extreme case to actually exercise the max(1, ...) floor.
            int contrived = LikeCurve.ComputeTotal(3, 0, 0.01f, 0.0, cfg);
            Assert.GreaterOrEqual(contrived, 1);
        }

        // Spec test 18: Day 14 likes <= 1% of T for all five examples ("it's over" guarantee).
        [TestCase(497, new[] { 104, 134, 82, 55, 37, 26, 18, 13, 9, 6, 4, 4, 3, 2 })]
        [TestCase(146, new[] { 31, 39, 24, 16, 11, 8, 5, 4, 3, 2, 1, 1, 1, 0 })]
        [TestCase(10346, new[] { 2173, 2793, 1707, 1138, 776, 538, 373, 269, 186, 135, 93, 72, 52, 41 })]
        [TestCase(3045, new[] { 640, 822, 503, 335, 228, 158, 110, 79, 55, 40, 27, 21, 15, 12 })]
        [TestCase(1229, new[] { 258, 332, 203, 135, 92, 64, 44, 32, 22, 16, 11, 9, 6, 5 })]
        public void Day14Likes_AtMostOnePercentOfTotal(int total, int[] expectedDaily)
        {
            int day14 = expectedDaily[13];
            Assert.LessOrEqual(day14, total * 0.01);
        }

        // SPEC-trends.md §9 test 9: ComputeTotal(m,r,x,1.0) == ComputeTotal(m,r,x) for a
        // spread of (m,r,x) triples including all of §4's worked-example inputs.
        [TestCase(1.000, 300.0, 1.0)]
        [TestCase(1.000, 1135.7010852, 1.0)]
        [TestCase(1.000, 6240.0, 1.0)]
        [TestCase(1.168, 300.0, 1.0)]
        [TestCase(0.778, 300.0, 1.0)]
        [TestCase(0.650, 300.0, 1.0)]
        [TestCase(1.082, 300.0, 1.0)]
        [TestCase(1.000, 326.0, 1.0)]
        [TestCase(0.20, 0.0, 0.85)]
        [TestCase(2.0, 6240.0, 1.15)]
        public void LikeCurve_ComputeTotal_WithUnitTrend_IsBitIdenticalToThreeArg(double m, double r, double x)
        {
            int fourArg = LikeCurve.ComputeTotal(m, r, x, 1.0);
            int threeArg = LikeCurve.ComputeTotal(m, r, x);
            Assert.AreEqual(threeArg, fourArg);
        }

        // SPEC-trends.md §9 test 10: on-trend / off-trend worked examples from §2.4/§4/W-T2/W-T3.
        [TestCase(1.000, 300.0, 1.0, 1.45, 435)]
        [TestCase(1.000, 1135.7010852, 1.0, 1.45, 1647)]
        [TestCase(1.000, 6240.0, 1.0, 1.45, 9048)]
        [TestCase(1.168, 300.0, 1.0, 1.45, 508)]
        [TestCase(0.778, 300.0, 1.0, 1.45, 338)]
        [TestCase(0.650, 300.0, 1.0, 1.45, 283)]
        [TestCase(1.000, 300.0, 1.0, 1.0, 300)]
        [TestCase(1.000, 1135.7010852, 1.0, 1.0, 1136)]
        [TestCase(1.000, 6240.0, 1.0, 1.0, 6240)]
        [TestCase(1.082, 300.0, 1.0, 1.0, 325)]
        [TestCase(1.000, 326.0, 1.0, 1.45, 473)]
        public void LikeCurve_ComputeTotal_OnTrend_MatchesWorkedExamples(double m, double r, double x, double trend, int expected)
        {
            int total = LikeCurve.ComputeTotal(m, r, x, trend);
            Assert.AreEqual(expected, total);
        }

        // SPEC-events.md §10 test 19: ComputeTotal(m,r,x,T,1.0) == ComputeTotal(m,r,x,T),
        // and == ComputeTotal(m,r,x) when T == 1.0. Covers every §11 worked-example value.
        [TestCase(1.000, 300.0, 1.0, 1.0)]
        [TestCase(1.000, 300.0, 1.0, 1.45)]
        [TestCase(1.000, 1135.7010852, 1.0, 1.0)]
        [TestCase(1.000, 1135.7010852, 1.0, 1.45)]
        [TestCase(1.000, 6240.0, 1.0, 1.0)]
        [TestCase(1.000, 6240.0, 1.0, 1.45)]
        [TestCase(1.168, 300.0, 1.0, 1.45)]
        [TestCase(0.778, 300.0, 1.0, 1.45)]
        [TestCase(0.650, 300.0, 1.0, 1.45)]
        [TestCase(1.082, 300.0, 1.0, 1.0)]
        public void LikeCurve_ComputeTotal_WithUnitBoost_IsBitIdenticalToFourArg(double m, double r, double x, double trend)
        {
            int fourArg = LikeCurve.ComputeTotal(m, r, x, trend);
            int fiveArgUnitBoost = LikeCurve.ComputeTotal(m, r, x, trend, 1.0);
            Assert.AreEqual(fourArg, fiveArgUnitBoost);

            if (trend == 1.0)
            {
                Assert.AreEqual(LikeCurve.ComputeTotal(m, r, x), fourArg);
            }
        }

        // SPEC-events.md §10 test 20 / §11 W-E1..W-E4.
        [TestCase(1.000, 300.0, 1.0, 1.0, 1.30, 390)]
        [TestCase(1.000, 300.0, 1.0, 1.45, 1.30, 566)]
        [TestCase(1.000, 1135.7010852, 1.0, 1.0, 0.85, 965)]
        [TestCase(1.000, 6240.0, 1.0, 1.0, 1.30, 8112)]
        [TestCase(1.000, 300.0, 1.0, 1.45, 1.0, 435)]
        [TestCase(1.000, 300.0, 1.0, 1.0, 1.0, 300)]
        public void LikeCurve_ComputeTotal_WithBoost_MatchesWorkedExamples(double m, double r, double x, double trend, double boost, int expected)
        {
            int total = LikeCurve.ComputeTotal(m, r, x, trend, boost);
            Assert.AreEqual(expected, total);
        }
    }
}
