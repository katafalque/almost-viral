using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-events.md §10 tests 1-8 (pure selector).
    public class EventSelectorTests
    {
        private static EventConfig Cfg() => EventConfig.Default();

        private static EventChoiceDef NeutralChoice(string label = "Ok") =>
            new EventChoiceDef(label, "result", new EventEffects(0, 0));

        private static EventDef MakeDef(string id, float weight = 1f, EventTriggerMask triggers = EventTriggerMask.Any,
            int minFollowers = 0, int maxFollowers = 0)
        {
            return new EventDef(id, EventKind.Comment, weight, triggers, minFollowers, maxFollowers,
                "from", "body", new List<EventChoiceDef> { NeutralChoice() }, 0);
        }

        [TestCase(0.44, EventTrigger.AfterPublish, true)]
        [TestCase(0.45, EventTrigger.AfterPublish, false)]
        [TestCase(0.0, EventTrigger.AfterPublish, true)]
        [TestCase(0.999, EventTrigger.AfterPublish, false)]
        [TestCase(0.11, EventTrigger.OnDayChange, true)]
        [TestCase(0.12, EventTrigger.OnDayChange, false)]
        public void EventSelector_WouldFire_UsesStrictLessThan(double u, EventTrigger trigger, bool expected)
        {
            Assert.AreEqual(expected, EventSelector.WouldFire(u, trigger, Cfg()));
        }

        [Test]
        public void EventSelector_PickByWeight_MatchesWorkedExamples()
        {
            var pool = new List<EventDef> { MakeDef("A", 1f), MakeDef("B", 3f), MakeDef("C", 1f) };

            Assert.AreEqual("A", EventSelector.PickByWeight(0.10, pool).Id);
            Assert.AreEqual("B", EventSelector.PickByWeight(0.50, pool).Id);
            Assert.AreEqual("C", EventSelector.PickByWeight(0.90, pool).Id);
            Assert.AreEqual("A", EventSelector.PickByWeight(0.0, pool).Id);
            Assert.AreEqual("C", EventSelector.PickByWeight(0.999, pool).Id);

            var single = new List<EventDef> { MakeDef("Only") };
            Assert.AreEqual("Only", EventSelector.PickByWeight(0.0, single).Id);
            Assert.AreEqual("Only", EventSelector.PickByWeight(0.5, single).Id);
            Assert.AreEqual("Only", EventSelector.PickByWeight(0.999, single).Id);

            Assert.IsNull(EventSelector.PickByWeight(0.5, new List<EventDef>()));
        }

        [Test]
        public void EventSelector_Eligible_FiltersTriggerFollowersAndRecent()
        {
            var e1 = MakeDef("E1", triggers: EventTriggerMask.Any, minFollowers: 0);
            var e2 = MakeDef("E2", triggers: EventTriggerMask.AfterPublish, minFollowers: 0);
            var e3 = MakeDef("E3", triggers: EventTriggerMask.OnDayChange, minFollowers: 1000);
            var e4 = MakeDef("E4", triggers: EventTriggerMask.Any, minFollowers: 0);
            var catalog = new List<EventDef> { e1, e2, e3, e4 };
            var recent = new List<string> { "E4" };

            CollectionAssert.AreEqual(new[] { "E1" }, Ids(EventSelector.Eligible(catalog, EventTrigger.OnDayChange, 200, recent)));
            CollectionAssert.AreEqual(new[] { "E1", "E2" }, Ids(EventSelector.Eligible(catalog, EventTrigger.AfterPublish, 200, recent)));
            CollectionAssert.AreEqual(new[] { "E1", "E3" }, Ids(EventSelector.Eligible(catalog, EventTrigger.OnDayChange, 2000, recent)));
        }

        [Test]
        public void EventSelector_Eligible_DropsRecentExclusion_WhenItWouldEmptyThePool()
        {
            var e = MakeDef("A");
            var catalog = new List<EventDef> { e };
            var recent = new List<string> { "A" };

            List<EventDef> eligible = EventSelector.Eligible(catalog, EventTrigger.AfterPublish, 0, recent);

            CollectionAssert.AreEqual(new[] { "A" }, Ids(eligible));
        }

        [Test]
        public void EventSelector_SameSeedAndKey_ReturnsSameEvent()
        {
            var catalog = new List<EventDef> { MakeDef("A", 1f), MakeDef("B", 1f), MakeDef("C", 1f) };
            var cfg = new EventConfig { PublishTriggerChance = 1.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            bool anyDiffer = false;
            for (int k = 0; k < 50; k++)
            {
                EventDef a = EventSelector.Roll(12345, EventTrigger.AfterPublish, k, catalog, cfg, 0, new List<string>());
                EventDef b = EventSelector.Roll(12345, EventTrigger.AfterPublish, k, catalog, cfg, 0, new List<string>());
                Assert.AreEqual(a?.Id, b?.Id, $"key {k} diverged across repeated calls.");

                EventDef day = EventSelector.Roll(12345, EventTrigger.OnDayChange, k, catalog, cfg, 0, new List<string>());
                if (day?.Id != a?.Id) anyDiffer = true;
            }
            Assert.IsTrue(anyDiffer, "Publish and OnDayChange rolls never differed across 50 keys.");
        }

        [Test]
        public void EventSelector_RollSeed_IsDisjointFromPostAndCycleSeeds()
        {
            int seed = 12345;
            for (int k = 0; k < 100; k++)
            {
                foreach (EventTrigger trigger in new[] { EventTrigger.AfterPublish, EventTrigger.OnDayChange })
                {
                    ulong rollSeed = EventSelector.RollSeed(seed, trigger, k);
                    ulong postSeed = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(k + 1) * 0xD1B54A32D192ED03UL;
                    ulong cycleSeed = TrendSelector.CycleSeed(seed, k);

                    Assert.AreNotEqual(postSeed, rollSeed, $"k={k} trigger={trigger} aliased the post seed.");
                    Assert.AreNotEqual(cycleSeed, rollSeed, $"k={k} trigger={trigger} aliased the cycle seed.");
                }
            }
        }

        [Test]
        public void EventSelector_DifferentSeeds_ProduceDifferentSequences()
        {
            var catalog = new List<EventDef> { MakeDef("A", 1f), MakeDef("B", 1f), MakeDef("C", 1f) };
            var cfg = new EventConfig { PublishTriggerChance = 1.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            var seqA = new List<string>();
            var seqB = new List<string>();
            for (int k = 0; k < 200; k++)
            {
                seqA.Add(EventSelector.Roll(12345, EventTrigger.AfterPublish, k, catalog, cfg, 0, new List<string>())?.Id);
                seqB.Add(EventSelector.Roll(999, EventTrigger.AfterPublish, k, catalog, cfg, 0, new List<string>())?.Id);
            }

            CollectionAssert.AreNotEqual(seqA, seqB);
        }

        [Test]
        public void EventSelector_FireRate_IsCloseToConfiguredChance()
        {
            var catalog = new List<EventDef> { MakeDef("A", 1f) };
            var cfg = new EventConfig { PublishTriggerChance = 0.45, DayTriggerChance = 0.12, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            int fires = 0;
            for (int k = 0; k < 2000; k++)
            {
                EventDef def = EventSelector.Roll(777, EventTrigger.AfterPublish, k, catalog, cfg, 0, new List<string>());
                if (def != null) fires++;
            }

            Assert.GreaterOrEqual(fires, 820);
            Assert.LessOrEqual(fires, 980);
        }

        private static List<string> Ids(List<EventDef> defs)
        {
            var ids = new List<string>();
            foreach (EventDef d in defs) ids.Add(d.Id);
            return ids;
        }
    }
}
