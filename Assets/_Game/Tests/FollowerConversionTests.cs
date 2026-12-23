using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class FollowerConversionTests
    {
        private static BalanceConfig Cfg() => BalanceConfig.Default();

        private static ContentPiece MakePiece(int scoreSum, int[] dailyLikes)
        {
            return new ContentPiece
            {
                ScoreSum = scoreSum,
                DailyLikes = dailyLikes,
                PendingFollowerFraction = 0.0,
                FollowersGained = 0,
            };
        }

        private static void RunAllDays(GameState state, ContentPiece piece, int[] expectedGainsPerDay)
        {
            var cfg = Cfg();
            for (int d = 0; d < expectedGainsPerDay.Length; d++)
            {
                int followersBefore = state.Followers;
                FollowerConversion.ApplyDay(state, piece, d, cfg);
                int actualGain = state.Followers - followersBefore;
                Assert.AreEqual(expectedGainsPerDay[d], actualGain, $"Day {d + 1} gain mismatch.");
            }
        }

        // Spec test 19: Example A (100 followers, 9/9/9) -> per-day gains 9,13,8,5,3,3,1,1,1,1,0,1,0,0;
        // total 46; final followers 146.
        [Test]
        public void ApplyDay_ExampleA_MatchesSpec()
        {
            var state = new GameState { Followers = 100 };
            int[] dailyLikes = { 104, 134, 82, 55, 37, 26, 18, 13, 9, 6, 4, 4, 3, 2 };
            var piece = MakePiece(27, dailyLikes);
            int[] expectedGains = { 9, 13, 8, 5, 3, 3, 1, 1, 1, 1, 0, 1, 0, 0 };

            RunAllDays(state, piece, expectedGains);

            Assert.AreEqual(46, piece.FollowersGained);
            Assert.AreEqual(146, state.Followers);
        }

        // Spec test 20: Example B (100 followers, 4/4/4) -> total 10; final followers 110.
        [Test]
        public void ApplyDay_ExampleB_MatchesSpec()
        {
            var state = new GameState { Followers = 100 };
            int[] dailyLikes = { 31, 39, 24, 16, 11, 8, 5, 4, 3, 2, 1, 1, 1, 0 };
            var piece = MakePiece(12, dailyLikes);
            int[] expectedGains = { 2, 3, 2, 1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 };

            RunAllDays(state, piece, expectedGains);

            Assert.AreEqual(10, piece.FollowersGained);
            Assert.AreEqual(110, state.Followers);
        }

        // Spec test 21: Example E (1000 followers, 7/7/7) -> per-day 18,25,14,10,7,5,3,2,2,1,1,0,1,0;
        // total 89; final 1089.
        [Test]
        public void ApplyDay_ExampleE_MatchesSpec()
        {
            var state = new GameState { Followers = 1000 };
            int[] dailyLikes = { 258, 332, 203, 135, 92, 64, 44, 32, 22, 16, 11, 9, 6, 5 };
            var piece = MakePiece(21, dailyLikes);
            int[] expectedGains = { 18, 25, 14, 10, 7, 5, 3, 2, 2, 1, 1, 0, 1, 0 };

            RunAllDays(state, piece, expectedGains);

            Assert.AreEqual(89, piece.FollowersGained);
            Assert.AreEqual(1089, state.Followers);
        }

        // Spec test 22: Example C (10000 followers, 9/9/9) -> per-day 69,89,54,36,24,17,12,8,6,5,2,3,1,2;
        // total 328; final 10328.
        [Test]
        public void ApplyDay_ExampleC_MatchesSpec()
        {
            var state = new GameState { Followers = 10000 };
            int[] dailyLikes = { 2173, 2793, 1707, 1138, 776, 538, 373, 269, 186, 135, 93, 72, 52, 41 };
            var piece = MakePiece(27, dailyLikes);
            int[] expectedGains = { 69, 89, 54, 36, 24, 17, 12, 8, 6, 5, 2, 3, 1, 2 };

            RunAllDays(state, piece, expectedGains);

            Assert.AreEqual(328, piece.FollowersGained);
            Assert.AreEqual(10328, state.Followers);
        }

        // Spec test 23: rate(0) == 0.10, rate(5000) == 0.05, rate(45000) == 0.01.
        [TestCase(0, 0.10)]
        [TestCase(5000, 0.05)]
        [TestCase(45000, 0.01)]
        public void Rate_WorkedValues_MatchSpec(int followers, double expected)
        {
            double rate = FollowerConversion.Rate(followers, Cfg());
            Assert.AreEqual(expected, rate, 1e-9);
        }

        // Spec test 24: qualityBonus(30) == 1.0, qualityBonus(3) == 0.64, qualityBonus(12) == 0.76.
        [TestCase(30, 1.0)]
        [TestCase(3, 0.64)]
        [TestCase(12, 0.76)]
        public void QualityBonus_WorkedValues_MatchSpec(int scoreSum, double expected)
        {
            double qb = FollowerConversion.QualityBonus(scoreSum, Cfg());
            Assert.AreEqual(expected, qb, 1e-9);
        }

        // Spec test 25: a post whose every day yields < 1 follower still eventually converts.
        // 3 likes/day at 0 followers (rate 0.10) with max quality bonus (1.0) = 0.3 pending/day.
        [Test]
        public void ApplyDay_FractionalDrip_EventuallyConverts()
        {
            var state = new GameState { Followers = 0 };
            int[] dailyLikes = new int[14];
            for (int i = 0; i < 14; i++) dailyLikes[i] = 3;
            var piece = MakePiece(30, dailyLikes); // qualityBonus = 1.0

            var cfg = Cfg();
            for (int d = 0; d < 14; d++)
            {
                Assert.Less(FollowerConversion.QualityBonus(piece.ScoreSum, cfg) * FollowerConversion.Rate(state.Followers, cfg) * dailyLikes[d], 1.0);
                FollowerConversion.ApplyDay(state, piece, d, cfg);
            }

            Assert.Greater(piece.FollowersGained, 0);
        }
    }
}
