using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-events.md §10 tests 25, 25b, 26 (offline catch-up).
    public class EventCatchUpTests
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

        private static EventDef DayEventDef(string id = "evt_day") => new EventDef(
            id, EventKind.Comment, 1f, EventTriggerMask.OnDayChange, 0, 0, "from", "body",
            new List<EventChoiceDef> { new EventChoiceDef("Ok", "result", new EventEffects(5, 0)) }, 0);

        private static SimulationFacade MakeFacade(GameState state, EventConfig eventCfg)
        {
            var catalog = new EventCatalog(new[] { DayEventDef() });
            return new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), events: catalog, eventCfg: eventCfg);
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
                PendingEventId = s.PendingEventId,
                LastEventTick = s.LastEventTick,
                NextPostReachBonusPercent = s.NextPostReachBonusPercent,
                OwnedGearIds = new List<string>(s.OwnedGearIds),
                RecentTopicIds = new List<string>(s.RecentTopicIds),
                RecentEventIds = new List<string>(s.RecentEventIds),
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
                BoostBonusPercent = p.BoostBonusPercent,
            };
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

        [Test]
        public void CatchUp_ProducesIdenticalEventStateToOnlinePlay()
        {
            var baseState = new GameState { Seed = 12345, Followers = 100 };
            GameState stateA = CloneState(baseState);
            GameState stateB = CloneState(baseState);
            BalanceConfig cfg = BalanceConfig.Default();
            var eventCfg = new EventConfig { PublishTriggerChance = 0.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            SimulationFacade facadeA = MakeFacade(stateA, eventCfg);
            SimulationFacade facadeB = MakeFacade(stateB, eventCfg);

            facadeA.CatchUp(40_000); // 64 ticks at 0.625s/tick
            for (int i = 0; i < 64; i++) facadeB.Advance(facadeB.Clock.RealSecondsPerTick);

            Assert.AreEqual(facadeA.Clock.TotalTicks, facadeB.Clock.TotalTicks);
            Assert.AreEqual(stateA.PendingEventId, stateB.PendingEventId);
            Assert.AreEqual(stateA.LastEventTick, stateB.LastEventTick);
            CollectionAssert.AreEqual(stateA.RecentEventIds, stateB.RecentEventIds);
            Assert.AreEqual(stateA.NextPostReachBonusPercent, stateB.NextPostReachBonusPercent);

            string jsonA = WriteEnvelope(stateA, cfg);
            string jsonB = WriteEnvelope(stateB, cfg);
            Assert.AreEqual(jsonA, jsonB);
        }

        // Observation order across a day boundary: TrendChanged -> facade.DayAdvanced ->
        // EventRaised (pins the §7 construction order). Auto-skips every raised event so
        // the pending slot never blocks the next day's roll, letting the walk reach the
        // day-7 rotation boundary with a fresh fire to observe.
        [Test]
        public void EventRaised_FiresAfterFacadeDayAdvanced()
        {
            var state = new GameState { Seed = 12345, Followers = 100 };
            var eventCfg = new EventConfig { PublishTriggerChance = 0.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };
            SimulationFacade facade = MakeFacade(state, eventCfg);

            var order = new List<string>();
            facade.TrendChanged += (newId, prevId) => order.Add("Trend");
            facade.DayAdvanced += day => order.Add($"Day{day}");
            facade.EventRaised += def => { order.Add("Event"); facade.Events.Skip(); };

            facade.Advance(35.0); // 7 game-days at 5s/day, 8 ticks/day (default rotation period = 7)

            int trendIdx = order.IndexOf("Trend");
            int day7Idx = order.IndexOf("Day7");

            Assert.GreaterOrEqual(trendIdx, 0, "TrendChanged never fired.");
            Assert.GreaterOrEqual(day7Idx, 0, "DayAdvanced(7) never fired.");
            Assert.Less(trendIdx, day7Idx, "TrendChanged must fire before facade.DayAdvanced on the boundary.");
            Assert.Less(day7Idx, order.Count - 1);
            Assert.AreEqual("Event", order[day7Idx + 1], "EventRaised must fire immediately after DayAdvanced (pinned construction order).");
        }

        [Test]
        public void CatchUp_LongAbsence_LeavesExactlyOnePendingEvent()
        {
            var state = new GameState { Seed = 55555, Followers = 100 };
            var eventCfg = new EventConfig { PublishTriggerChance = 0.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };
            var catalog = new EventCatalog(new[] { DayEventDef() });
            SimulationFacade facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), events: catalog, eventCfg: eventCfg);

            int raisedCount = 0;
            facade.EventRaised += _ => raisedCount++;

            facade.CatchUp(40_000); // 64 ticks -> 8 days

            Assert.AreEqual(1, raisedCount);

            string expectedId = EventSelector.Roll(55555, EventTrigger.OnDayChange, 1, catalog.All, eventCfg, 100, new List<string>())?.Id;
            Assert.AreEqual(expectedId, state.PendingEventId);
        }
    }
}
