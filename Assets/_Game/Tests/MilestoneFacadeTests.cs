using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-milestones.md §9 tests 12-17: the three FollowersChanged funnel paths
    // (post-day conversion, event effects, catch-up) all drive MilestoneService via
    // the single facade subscription (F0.1).
    public class MilestoneFacadeTests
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

        private static MilestoneCatalog ShippedFixture() => new MilestoneCatalog(new[]
        {
            new MilestoneDef("ms_1k", 1_000, "Rising Star", "1,000 FOLLOWERS", "", 250),
            new MilestoneDef("ms_10k", 10_000, "Trend Setter", "10,000 FOLLOWERS", "", 2_500),
            new MilestoneDef("ms_100k", 100_000, "Main Character", "100,000 FOLLOWERS", "", 25_000),
            new MilestoneDef("ms_1m", 1_000_000, "Actually Viral", "1,000,000 FOLLOWERS", "", 250_000),
        });

        // Test 12: Facade_EventFollowerDelta_TriggersClaim (the §3.2 event path).
        [Test]
        public void Facade_EventFollowerDelta_TriggersClaim()
        {
            var state = new GameState { Seed = 1, Followers = 995 };
            var eventDef = new EventDef(
                "evt_follow_boost", EventKind.Comment, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
                new List<EventChoiceDef> { new EventChoiceDef("Ok", "result", new EventEffects(10, 0)) }, 0);
            var eventCatalog = new EventCatalog(new[] { eventDef });
            var eventCfg = new EventConfig { PublishTriggerChance = 0.0, DayTriggerChance = 0.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), events: eventCatalog, eventCfg: eventCfg, milestones: ShippedFixture());

            var claims = new List<(string id, long cash)>();
            facade.MilestoneClaimed += (d, c) => claims.Add((d.Id, c));
            long cashBefore = facade.Wallet.Cash;

            facade.Events.DebugForceRaise("evt_follow_boost");
            facade.Events.Resolve(0);

            Assert.AreEqual(1_005, state.Followers);
            CollectionAssert.AreEqual(new[] { "ms_1k" }, state.ClaimedMilestoneIds);
            Assert.AreEqual(250, facade.Wallet.Cash - cashBefore);
            Assert.AreEqual(1, claims.Count);
            Assert.AreEqual("ms_1k", claims[0].id);
            Assert.AreEqual(250, claims[0].cash);
        }

        // Test 13: Facade_PostDayConversion_TriggersClaim (the conversion path).
        [Test]
        public void Facade_PostDayConversion_TriggersClaim()
        {
            var post0 = new ContentPiece
            {
                PostIndex = 0,
                TopicId = "gaming",
                ScoreSum = 30,
                RngFactor = 1.0,
                PublishTickAbsolute = 0,
                TotalLikesTarget = 200,
                DailyLikes = new[] { 200, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            };
            post0.TickLikes = LikeCurve.SplitTicks(post0.DailyLikes, 8);

            var state = new GameState { Seed = 1, Followers = 999, NextPostIndex = 1, Posts = new List<ContentPiece> { post0 } };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), milestones: ShippedFixture());

            var claims = new List<(string id, long cash)>();
            facade.MilestoneClaimed += (d, c) => claims.Add((d.Id, c));

            for (int i = 0; i < 8; i++) facade.Advance(facade.Clock.RealSecondsPerTick); // one game day

            Assert.AreEqual(1, claims.Count);
            Assert.AreEqual("ms_1k", claims[0].id);
            Assert.AreEqual(250, claims[0].cash);
            CollectionAssert.AreEqual(new[] { "ms_1k" }, state.ClaimedMilestoneIds);
        }

        // Test 14: Facade_NoMilestoneCatalog_IsFullyInert.
        [Test]
        public void Facade_NoMilestoneCatalog_IsFullyInert()
        {
            var state = new GameState { Seed = 1, Followers = 999 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(), trends: TrendConfig.Default());

            Assert.IsNull(facade.Milestones);

            Assert.DoesNotThrow(() =>
            {
                facade.PublishPost("gaming");
                for (int i = 0; i < 64; i++) facade.Advance(facade.Clock.RealSecondsPerTick);
            });
        }

        // Test 15: CatchUp_CrossesThreshold_ClaimsAndSetsPending.
        [Test]
        public void CatchUp_CrossesThreshold_ClaimsAndSetsPending()
        {
            var post0 = new ContentPiece
            {
                PostIndex = 0,
                TopicId = "gaming",
                ScoreSum = 30,
                RngFactor = 1.0,
                PublishTickAbsolute = 0,
                TotalLikesTarget = 200,
                DailyLikes = new[] { 200, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            };
            post0.TickLikes = LikeCurve.SplitTicks(post0.DailyLikes, 8);

            var state = new GameState { Seed = 1, Followers = 990, NextPostIndex = 1, Posts = new List<ContentPiece> { post0 } };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), milestones: ShippedFixture());

            var claims = new List<(string id, long cash)>();
            facade.MilestoneClaimed += (d, c) => claims.Add((d.Id, c));

            facade.CatchUp(10_000); // 16 ticks (625ms/tick)

            CollectionAssert.Contains(state.ClaimedMilestoneIds, "ms_1k");
            Assert.AreEqual("ms_1k", state.PendingMilestoneId);
            Assert.AreEqual(1, claims.Count);
            Assert.AreEqual(250, claims[0].cash);
        }

        // Test 16: CatchUp_MultiThreshold_AllClaimedOneCard — designer-style catalog.
        [Test]
        public void CatchUp_MultiThreshold_AllClaimedOneCard()
        {
            var catalog = new MilestoneCatalog(new[]
            {
                new MilestoneDef("d1000", 1000, "T1", "1,000 FOLLOWERS", "", 10),
                new MilestoneDef("d1050", 1050, "T2", "1,050 FOLLOWERS", "", 20),
                new MilestoneDef("d1100", 1100, "T3", "1,100 FOLLOWERS", "", 30),
            });

            var post0 = new ContentPiece
            {
                PostIndex = 0,
                TopicId = "gaming",
                ScoreSum = 30,
                RngFactor = 1.0,
                PublishTickAbsolute = 0,
                TotalLikesTarget = 7000,
                DailyLikes = new[] { 500, 500, 500, 500, 500, 500, 500, 500, 500, 500, 500, 500, 500, 500 },
            };
            post0.TickLikes = LikeCurve.SplitTicks(post0.DailyLikes, 8);

            var state = new GameState { Seed = 1, Followers = 999, NextPostIndex = 1, Posts = new List<ContentPiece> { post0 } };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), milestones: catalog);

            var claims = new List<(string id, long cash)>();
            facade.MilestoneClaimed += (d, c) => claims.Add((d.Id, c));

            facade.CatchUp(40_000); // 64 ticks = 8 days (the catch-up cap)

            Assert.AreEqual(3, claims.Count);
            long totalCredited = 0;
            foreach (var c in claims) totalCredited += c.cash;
            Assert.AreEqual(60, totalCredited);
            Assert.AreEqual("d1100", state.PendingMilestoneId);
        }

        // Test 17: CatchUp_IsStringIdenticalToOnlinePlay_IncludingMilestones (extends
        // SPEC-energy.md test 16 to v4).
        [Test]
        public void CatchUp_IsStringIdenticalToOnlinePlay_IncludingMilestones()
        {
            var stateA = new GameState { Seed = 12345, Followers = 100 };
            var stateB = new GameState { Seed = 12345, Followers = 100 };
            BalanceConfig cfg = BalanceConfig.Default();

            var facadeA = new SimulationFacade(stateA, cfg, Profile(), Topics(), trends: TrendConfig.Default(), milestones: ShippedFixture());
            var facadeB = new SimulationFacade(stateB, cfg, Profile(), Topics(), trends: TrendConfig.Default(), milestones: ShippedFixture());

            facadeA.CatchUp(20_000); // 32 ticks at 625ms/tick
            for (int i = 0; i < 32; i++) facadeB.Advance(facadeB.Clock.RealSecondsPerTick);

            Assert.AreEqual(facadeA.Clock.TotalTicks, facadeB.Clock.TotalTicks);
            CollectionAssert.AreEqual(stateA.ClaimedMilestoneIds, stateB.ClaimedMilestoneIds);
            Assert.AreEqual(stateA.PendingMilestoneId, stateB.PendingMilestoneId);

            string jsonA = WriteEnvelope(stateA, cfg);
            string jsonB = WriteEnvelope(stateB, cfg);
            Assert.AreEqual(jsonA, jsonB);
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
