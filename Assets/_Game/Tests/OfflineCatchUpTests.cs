using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-economy-time.md §11.2: re-homed out of the retired EnergyTests.cs (Assets/
    // _Game/Tests/_retired/EnergyTests.cs.txt) — subject is offline catch-up, not
    // energy. Adapted: facades build without an EnergyConfig argument (the parameter
    // no longer exists), EnergyRestored/GameState.Energy assertions dropped,
    // SimSnapshot.Capture(state) is one-arg. CatchUp_IsTickForTickIdenticalToOnlinePlay
    // (the string-identical-JSON pin, R1's evidence for the unchanged real-time clock)
    // survives verbatim in intent.
    public class OfflineCatchUpTests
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

        private static SimulationFacade MakeFacade(GameState state, TrendConfig trends = null)
        {
            return new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                EconomyConfig.Default(), null, trends);
        }

        private static GameState CloneState(GameState s)
        {
            var clone = new GameState
            {
                SchemaVersion = s.SchemaVersion,
                Seed = s.Seed,
                Followers = s.Followers,
                Cash = s.Cash,
                NextPostIndex = s.NextPostIndex,
                ClockTotalTicks = s.ClockTotalTicks,
                OwnedGearIds = new List<string>(s.OwnedGearIds),
                RecentTopicIds = new List<string>(s.RecentTopicIds),
                Posts = new List<ContentPiece>(),
            };
            foreach (ContentPiece p in s.Posts) clone.Posts.Add(ClonePost(p));
            return clone;
        }

        private static ContentPiece ClonePost(ContentPiece p)
        {
            return new ContentPiece
            {
                PostIndex = p.PostIndex,
                TopicId = p.TopicId,
                Creativity = p.Creativity,
                Freshness = p.Freshness,
                Visuals = p.Visuals,
                ScoreSum = p.ScoreSum,
                RngFactor = p.RngFactor,
                PublishTickAbsolute = p.PublishTickAbsolute,
                TotalLikesTarget = p.TotalLikesTarget,
                DailyLikes = (int[])p.DailyLikes.Clone(),
                TickLikes = p.TickLikes != null ? (int[])p.TickLikes.Clone() : null,
                LikesSoFar = p.LikesSoFar,
                FollowersGained = p.FollowersGained,
                PendingFollowerFraction = p.PendingFollowerFraction,
                CashEarned = p.CashEarned,
                PendingCashMicros = p.PendingCashMicros,
                WasOnTrend = p.WasOnTrend,
                TrendBonusLikes = p.TrendBonusLikes,
                DaysCompleted = p.DaysCompleted,
            };
        }

        // Worked-example fixture: seed 12345, followers 137, cash 342, clockTotalTicks
        // 41, post0 as tabulated (formerly SPEC-energy.md §9 test 19 / W-E14).
        private static GameState BuildWorkedExampleFixture(int publishTickAbsolute = 12)
        {
            var post0 = new ContentPiece
            {
                PostIndex = 0,
                TopicId = "gaming",
                Creativity = 7,
                Freshness = 10,
                Visuals = 6,
                ScoreSum = 23,
                RngFactor = 0.9612345678901234,
                PublishTickAbsolute = publishTickAbsolute,
                TotalLikesTarget = 412,
                DailyLikes = new[] { 87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2 },
                LikesSoFar = 296,
                FollowersGained = 22,
                PendingFollowerFraction = 0.42187500000000011,
                CashEarned = 18,
                PendingCashMicros = 658500,
                WasOnTrend = false,
                TrendBonusLikes = 0,
                DaysCompleted = 3,
            };
            post0.TickLikes = LikeCurve.SplitTicks(post0.DailyLikes, 8);

            return new GameState
            {
                Seed = 12345,
                Followers = 137,
                Cash = 342,
                NextPostIndex = 1,
                ClockTotalTicks = 41,
                Posts = new List<ContentPiece> { post0 },
            };
        }

        // ---- Catch-up: ticks & boundaries ----

        [Test]
        public void TicksFor_TenSeconds()
        {
            var state = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facade = MakeFacade(state);

            CatchUpSummary summary = facade.CatchUp(10_000);

            Assert.AreEqual(16, summary.TicksAdvanced);
            Assert.IsFalse(summary.WasCapped);
        }

        [Test]
        public void TicksFor_ExactlyAtCap()
        {
            var state = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facade = MakeFacade(state);

            CatchUpSummary summary = facade.CatchUp(40_000);

            Assert.AreEqual(64, summary.TicksAdvanced);
            Assert.IsFalse(summary.WasCapped, "raw == cap is not capped");
        }

        [Test]
        public void TicksFor_TwoHours_Caps()
        {
            var state = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facade = MakeFacade(state);

            CatchUpSummary summary = facade.CatchUp(7_200_000);

            Assert.AreEqual(64, summary.TicksAdvanced);
            Assert.IsTrue(summary.WasCapped);
        }

        [Test]
        public void TicksFor_SubTick_And_Negative()
        {
            var stateA = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facadeA = MakeFacade(stateA);
            CatchUpSummary summaryA = facadeA.CatchUp(300);
            Assert.IsFalse(summaryA.HasContent);
            Assert.AreEqual(0, facadeA.Clock.TotalTicks);

            var stateB = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facadeB = MakeFacade(stateB);
            CatchUpSummary summaryB = facadeB.CatchUp(-5_000);
            Assert.IsFalse(summaryB.HasContent);
            Assert.AreEqual(0, facadeB.Clock.TotalTicks);
        }

        // ---- Catch-up: determinism ----

        [Test]
        public void CatchUp_IsTickForTickIdenticalToOnlinePlay()
        {
            GameState baseState = BuildWorkedExampleFixture();
            GameState stateA = CloneState(baseState);
            GameState stateB = CloneState(baseState);
            BalanceConfig cfg = BalanceConfig.Default();

            SimulationFacade facadeA = MakeFacade(stateA);
            SimulationFacade facadeB = MakeFacade(stateB);

            facadeA.CatchUp(10_000);
            for (int i = 0; i < 16; i++) facadeB.Advance(facadeB.Clock.RealSecondsPerTick);

            Assert.AreEqual(facadeA.Clock.TotalTicks, facadeB.Clock.TotalTicks);

            string jsonA = WriteEnvelope(stateA, cfg);
            string jsonB = WriteEnvelope(stateB, cfg);
            Assert.AreEqual(jsonA, jsonB);
        }

        [Test]
        public void CatchUp_IsAPureFunctionOfStateAndElapsed()
        {
            GameState baseState = BuildWorkedExampleFixture();
            GameState stateA = CloneState(baseState);
            GameState stateB = CloneState(baseState);
            BalanceConfig cfg = BalanceConfig.Default();

            SimulationFacade facadeA = MakeFacade(stateA);
            SimulationFacade facadeB = MakeFacade(stateB);

            CatchUpSummary sA = facadeA.CatchUp(10_000);
            CatchUpSummary sB = facadeB.CatchUp(10_000);

            Assert.AreEqual(sA.LikesGained, sB.LikesGained);
            Assert.AreEqual(sA.CashEarned, sB.CashEarned);
            Assert.AreEqual(sA.FollowersGained, sB.FollowersGained);
            Assert.AreEqual(sA.PostsCompleted, sB.PostsCompleted);

            Assert.AreEqual(WriteEnvelope(stateA, cfg), WriteEnvelope(stateB, cfg));
        }

        [Test]
        public void CatchUp_RotatesTrendsCorrectlyAcrossCycles()
        {
            var state = new GameState { Seed = 999, Followers = 100, ClockTotalTicks = 40 };
            TrendConfig trendCfg = TrendConfig.Default();
            List<TopicDef> topics = Topics();
            var ids = new List<string>();
            foreach (TopicDef t in topics) ids.Add(t.Id);

            SimulationFacade facade = MakeFacade(state, trendCfg);
            Assert.AreEqual(0, facade.Trends.CycleIndex);

            int trendChangedCount = 0;
            facade.TrendChanged += (n, p) => trendChangedCount++;

            facade.CatchUp(40_000);

            Assert.AreEqual(104, facade.Clock.TotalTicks);
            Assert.AreEqual(13, facade.Clock.CurrentDay);
            Assert.AreEqual(1, facade.Trends.CycleIndex);
            Assert.AreEqual(TrendSelector.TrendForCycle(999, 1, ids, trendCfg), facade.Trends.CurrentTopicId);
            Assert.AreEqual(1, trendChangedCount);
        }

        // ---- Catch-up: the binding worked example (W-E14) ----

        [Test]
        public void CatchUp_WorkedExample_ProducesExactSummary()
        {
            GameState state = BuildWorkedExampleFixture();
            SimulationFacade facade = MakeFacade(state);

            CatchUpSummary summary = facade.CatchUp(10_000);

            Assert.AreEqual(16, summary.TicksAdvanced, "TicksAdvanced");
            Assert.AreEqual(2, summary.DaysAdvanced, "DaysAdvanced");
            Assert.IsFalse(summary.WasCapped);
            Assert.AreEqual(61, summary.LikesGained, "LikesGained");
            Assert.AreEqual(5, summary.CashEarned, "CashEarned");
            Assert.AreEqual(7, summary.FollowersGained, "FollowersGained");
            Assert.AreEqual(0, summary.PostsCompleted, "PostsCompleted");

            Assert.AreEqual(357, state.Posts[0].LikesSoFar, "LikesSoFar after");
            Assert.AreEqual(347, state.Cash, "Cash after");
            Assert.AreEqual(144, state.Followers, "Followers after");
        }

        [Test]
        public void CatchUp_CompletesPostsAndCountsThem()
        {
            GameState state = BuildWorkedExampleFixture(publishTickAbsolute: 41 - 108);
            SimulationFacade facade = MakeFacade(state);

            CatchUpSummary summary = facade.CatchUp(10_000);

            Assert.AreEqual(1, summary.PostsCompleted);
            Assert.IsTrue(state.Posts[0].IsComplete);
        }

        private static string WriteEnvelope(GameState state, BalanceConfig cfg)
        {
            var env = new SaveEnvelope
            {
                SchemaVersion = SaveService.CurrentSchemaVersion,
                SavedAtUnixMs = 1755878400000L,
                TicksPerGameDay = cfg.TicksPerGameDay,
                State = state,
            };
            return JsonWriter.Write(SaveCodec.Write(env), pretty: true);
        }
    }
}
