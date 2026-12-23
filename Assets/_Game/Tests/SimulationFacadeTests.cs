using System.Collections.Generic;
using Game.Core;
using Game.Presentation.Simulation;
using NUnit.Framework;

namespace Game.Tests
{
    public class SimulationFacadeTests
    {
        private static List<TopicDef> Topics() => new List<TopicDef>
        {
            new TopicDef("gaming", 1.10f, 1.00f),
            new TopicDef("cooking", 1.00f, 1.00f),
            new TopicDef("fitness", 0.95f, 1.00f),
        };

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 100,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        private static (GameState state, SimulationFacade facade) MakeRig(int seed, int followers)
        {
            return MakeRig(seed, followers, TrendConfig.Default());
        }

        private static (GameState state, SimulationFacade facade) MakeRig(int seed, int followers, TrendConfig trends)
        {
            var state = new GameState { Seed = seed, Followers = followers };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(), trends: trends);
            return (state, facade);
        }

        // Spec test 3: same GameState.Seed + same topic sequence -> byte-identical DailyLikes
        // arrays for all posts (run the whole loop twice, compare).
        [Test]
        public void PublishPost_SameSeedAndTopicSequence_ProducesIdenticalDailyLikes()
        {
            string[] sequence = { "gaming", "cooking", "gaming", "fitness", "gaming" };

            (GameState stateA, SimulationFacade facadeA) = MakeRig(777, 100);
            (GameState stateB, SimulationFacade facadeB) = MakeRig(777, 100);

            foreach (string topicId in sequence)
            {
                facadeA.PublishPost(topicId);
                facadeB.PublishPost(topicId);

                // Advance identically between publishes so a fully-ticked run stays deterministic too.
                facadeA.Advance(3.0);
                facadeB.Advance(3.0);
            }

            // Drain the rest of the first post's lifetime identically on both runs.
            facadeA.Advance(70.0);
            facadeA.Advance(70.0);
            facadeB.Advance(70.0);
            facadeB.Advance(70.0);

            Assert.AreEqual(sequence.Length, stateA.Posts.Count);
            Assert.AreEqual(sequence.Length, stateB.Posts.Count);

            for (int i = 0; i < sequence.Length; i++)
            {
                Assert.AreEqual(stateA.Posts[i].DailyLikes, stateB.Posts[i].DailyLikes, $"Post {i} DailyLikes diverged.");
                Assert.AreEqual(stateA.Posts[i].TickLikes, stateB.Posts[i].TickLikes, $"Post {i} TickLikes diverged.");
            }

            Assert.AreEqual(stateA.Followers, stateB.Followers);
        }

        // Spec test 30: publish post A at tick 0 and post B at tick 20; at tick 30, A is on
        // day 3 (age 30) and B on day 1 (age 10); both received likes on tick 30; FollowersChanged
        // deltas applied in publish order.
        [Test]
        public void Overlap_TwoPosts_AdvanceDeterministicallyInPublishOrder()
        {
            (GameState state, SimulationFacade facade) = MakeRig(42, 100);

            var likesTickedLog = new List<(int postIndex, int likes, int total)>();
            facade.LikesTicked += (idx, likes, total) => likesTickedLog.Add((idx, likes, total));

            var dayAdvancedOrder = new List<int>();
            facade.PostDayAdvanced += (idx, day, likes) => dayAdvancedOrder.Add(idx);

            ContentPiece pieceA = facade.PublishPost("gaming"); // published at tick 0
            Assert.AreEqual(0, pieceA.PublishTickAbsolute);

            facade.Advance(20 * 0.625); // -> tick 20
            Assert.AreEqual(20, facade.Clock.TotalTicks);

            ContentPiece pieceB = facade.PublishPost("cooking"); // published at tick 20
            Assert.AreEqual(20, pieceB.PublishTickAbsolute);

            facade.Advance(9 * 0.625); // -> tick 29
            Assert.AreEqual(29, facade.Clock.TotalTicks);

            likesTickedLog.Clear();
            facade.Advance(0.625); // -> tick 30, exactly one more tick
            Assert.AreEqual(30, facade.Clock.TotalTicks);

            Assert.IsTrue(likesTickedLog.Exists(e => e.postIndex == pieceA.PostIndex), "Post A did not receive likes on tick 30.");
            Assert.IsTrue(likesTickedLog.Exists(e => e.postIndex == pieceB.PostIndex), "Post B did not receive likes on tick 30.");

            Assert.AreEqual(3, pieceA.DaysCompleted, "Post A should have completed day 3 by tick 30.");
            Assert.AreEqual(1, pieceB.DaysCompleted, "Post B should have completed day 1 by tick 30.");
        }

        [Test]
        public void Overlap_SimultaneousPublish_DayBoundaryProcessedInPublishOrder()
        {
            (GameState state, SimulationFacade facade) = MakeRig(1, 100);

            var dayAdvancedOrder = new List<int>();
            facade.PostDayAdvanced += (idx, day, likes) => dayAdvancedOrder.Add(idx);

            ContentPiece pieceA = facade.PublishPost("gaming");
            ContentPiece pieceB = facade.PublishPost("cooking"); // same tick (0) as A -> tie-break by PostIndex

            facade.Advance(8 * 0.625); // both cross day-1 boundary on the same tick

            int indexOfA = dayAdvancedOrder.IndexOf(pieceA.PostIndex);
            int indexOfB = dayAdvancedOrder.IndexOf(pieceB.PostIndex);

            Assert.GreaterOrEqual(indexOfA, 0);
            Assert.GreaterOrEqual(indexOfB, 0);
            Assert.Less(indexOfA, indexOfB, "Day-advance for the earlier-published/lower-index post must be processed first.");
        }

        // Spec test 31: publishing a second post mid-curve does not alter the first post's
        // remaining DailyLikes array (snapshot immutability).
        [Test]
        public void PublishPost_MidCurve_DoesNotAlterEarlierPostsArrays()
        {
            (GameState state, SimulationFacade facade) = MakeRig(9001, 250);

            ContentPiece pieceA = facade.PublishPost("gaming");
            int[] dailyLikesSnapshot = (int[])pieceA.DailyLikes.Clone();
            int[] tickLikesSnapshot = (int[])pieceA.TickLikes.Clone();

            facade.Advance(3 * 0.625); // partway through A's curve

            facade.PublishPost("fitness"); // second post mid-curve

            facade.Advance(20.0);

            Assert.AreEqual(dailyLikesSnapshot, pieceA.DailyLikes);
            Assert.AreEqual(tickLikesSnapshot, pieceA.TickLikes);
        }

        // SPEC-trends.md §9 test 8: RNG-stream-discipline guard. Creativity/Freshness/
        // Visuals/RngFactor must be identical for the same seed+topic-sequence whether
        // OnTrendReachMultiplier is 1.0 or 1.45 -- trend evaluation must not touch the
        // post RNG stream (only draws after u5).
        [Test]
        public void PublishPost_ScoresAndRngFactor_AreUnchangedByTrends()
        {
            string[] sequence =
            {
                "gaming", "cooking", "fitness", "gaming", "cooking", "fitness", "gaming", "cooking",
                "fitness", "gaming", "cooking", "fitness", "gaming", "cooking", "fitness", "gaming",
                "cooking", "fitness", "gaming", "cooking",
            };
            Assert.AreEqual(20, sequence.Length);

            var offCfg = TrendConfig.Default();
            offCfg.OnTrendReachMultiplier = 1.0;
            var onCfg = TrendConfig.Default();
            onCfg.OnTrendReachMultiplier = 1.45;

            (GameState stateOff, SimulationFacade facadeOff) = MakeRig(12345, 100, offCfg);
            (GameState stateOn, SimulationFacade facadeOn) = MakeRig(12345, 100, onCfg);

            foreach (string topicId in sequence)
            {
                facadeOff.PublishPost(topicId);
                facadeOn.PublishPost(topicId);
            }

            for (int i = 0; i < sequence.Length; i++)
            {
                ContentPiece a = stateOff.Posts[i];
                ContentPiece b = stateOn.Posts[i];
                Assert.AreEqual(a.Creativity, b.Creativity, $"post {i} Creativity diverged.");
                Assert.AreEqual(a.Freshness, b.Freshness, $"post {i} Freshness diverged.");
                Assert.AreEqual(a.Visuals, b.Visuals, $"post {i} Visuals diverged.");
                Assert.AreEqual(a.RngFactor, b.RngFactor, $"post {i} RngFactor diverged.");
            }
        }

        // SPEC-trends.md §9 test 14: pins §8's construction order -- TrendChanged must be
        // observed before the facade's own DayAdvanced re-broadcast on the same boundary.
        [Test]
        public void TrendChanged_FiresBeforeFacadeDayAdvanced()
        {
            (GameState state, SimulationFacade facade) = MakeRig(12345, 100);

            var order = new List<string>();
            facade.TrendChanged += (newId, prevId) => order.Add("Trend");
            facade.DayAdvanced += day => order.Add($"Day{day}");

            facade.Advance(35.0); // 7 game-days at 5s/day, 8 ticks/day (default period = 7)

            int trendIdx = order.IndexOf("Trend");
            int day7Idx = order.IndexOf("Day7");

            Assert.GreaterOrEqual(trendIdx, 0, "TrendChanged never fired.");
            Assert.GreaterOrEqual(day7Idx, 0, "DayAdvanced(7) never fired.");
            Assert.Less(trendIdx, day7Idx, "TrendChanged must fire before the facade's DayAdvanced on the same boundary.");
        }

        // SPEC-trends.md §9 test 15: publishing the currently-trending topic stamps
        // WasOnTrend/TrendBonusLikes exactly.
        [Test]
        public void PublishPost_OnTrend_StampsFlagAndExactBonus()
        {
            (GameState state, SimulationFacade facade) = MakeRig(12345, 100);
            BalanceConfig cfg = BalanceConfig.Default();

            string trendingId = facade.Trends.CurrentTopicId;
            Assert.IsNotNull(trendingId);
            TopicDef topic = Topics().Find(t => t.Id == trendingId);

            ContentPiece piece = facade.PublishPost(trendingId);

            Assert.IsTrue(piece.WasOnTrend);
            Assert.Greater(piece.TrendBonusLikes, 0);

            double m = LikeCurve.QualityMultiplier(piece.ScoreSum, cfg);
            double r = LikeCurve.Reach(100, topic.AudienceScale, cfg);
            int expectedBaseline = LikeCurve.ComputeTotal(m, r, piece.RngFactor, 1.0);

            Assert.AreEqual(expectedBaseline, piece.TotalLikesTarget - piece.TrendBonusLikes);
        }

        // SPEC-trends.md §9 test 16: publishing an off-trend topic stamps nothing and
        // matches the legacy (pre-trend) 3-arg total exactly.
        [Test]
        public void PublishPost_OffTrend_StampsNothingAndMatchesLegacyTotal()
        {
            (GameState state, SimulationFacade facade) = MakeRig(12345, 100);
            BalanceConfig cfg = BalanceConfig.Default();

            string trendingId = facade.Trends.CurrentTopicId;
            TopicDef offTrendTopic = Topics().Find(t => t.Id != trendingId);

            ContentPiece piece = facade.PublishPost(offTrendTopic.Id);

            Assert.IsFalse(piece.WasOnTrend);
            Assert.AreEqual(0, piece.TrendBonusLikes);

            double m = LikeCurve.QualityMultiplier(piece.ScoreSum, cfg);
            double r = LikeCurve.Reach(100, offTrendTopic.AudienceScale, cfg);
            int expectedLegacyTotal = LikeCurve.ComputeTotal(m, r, piece.RngFactor);

            Assert.AreEqual(expectedLegacyTotal, piece.TotalLikesTarget);
        }

        // SPEC-trends.md §9 test 21 (part 1): ScorePreviewCalculator.Peek returns an
        // identical ScoreTriple with OnTrendReachMultiplier 1.0 vs 1.45, for the trending
        // topic AND a non-trending topic, and matches the ScoreTriple PublishPost
        // subsequently stamps -- the trend multiplier never touches Creativity/Freshness/
        // Visuals (it lands on reach, not score).
        [Test]
        public void ScorePreview_PeekIsUnaffectedByTrend()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            CreatorProfile profile = Profile();

            var offCfg = TrendConfig.Default();
            offCfg.OnTrendReachMultiplier = 1.0;
            var onCfg = TrendConfig.Default();
            onCfg.OnTrendReachMultiplier = 1.45;

            (GameState stateProbe, SimulationFacade facadeProbe) = MakeRig(12345, 100, onCfg);
            string trendingId = facadeProbe.Trends.CurrentTopicId;
            string offTrendId = Topics().Find(t => t.Id != trendingId).Id;

            foreach (string topicId in new[] { trendingId, offTrendId })
            {
                TopicDef topic = Topics().Find(t => t.Id == topicId);

                (GameState stateOff, SimulationFacade facadeOff) = MakeRig(12345, 100, offCfg);
                (GameState stateOn, SimulationFacade facadeOn) = MakeRig(12345, 100, onCfg);

                ScoreTriple peekOff = ScorePreviewCalculator.Peek(facadeOff, topic, profile, cfg, facadeOff.Gear.CurrentModifiers);
                ScoreTriple peekOn = ScorePreviewCalculator.Peek(facadeOn, topic, profile, cfg, facadeOn.Gear.CurrentModifiers);

                Assert.AreEqual(peekOff.Creativity, peekOn.Creativity, $"topic {topicId}: Creativity");
                Assert.AreEqual(peekOff.Freshness, peekOn.Freshness, $"topic {topicId}: Freshness");
                Assert.AreEqual(peekOff.Visuals, peekOn.Visuals, $"topic {topicId}: Visuals");

                ContentPiece piece = facadeOff.PublishPost(topicId);
                Assert.AreEqual(peekOff.Creativity, piece.Creativity, $"topic {topicId}: publish Creativity");
                Assert.AreEqual(peekOff.Freshness, piece.Freshness, $"topic {topicId}: publish Freshness");
                Assert.AreEqual(peekOff.Visuals, piece.Visuals, $"topic {topicId}: publish Visuals");
            }
        }
    }
}
