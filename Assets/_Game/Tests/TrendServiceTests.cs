using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class TrendServiceTests
    {
        private static List<string> ThreeTopics() => new List<string> { "gaming", "fitness", "cooking" };

        // Spec test 11: fresh state, ClockTotalTicks == 0: CurrentTopicId != null,
        // CycleIndex == 0, DaysRemainingInCycle == 7.
        [Test]
        public void TrendService_FirstTrendExistsAtDayZero()
        {
            var clock = new GameClock(5.0, 8);
            var service = new TrendService(12345, clock, ThreeTopics(), TrendConfig.Default());

            Assert.IsNotNull(service.CurrentTopicId);
            Assert.AreEqual(0, service.CycleIndex);
            Assert.AreEqual(7, service.DaysRemainingInCycle);
        }

        // Spec test 12: 5s/day, 8 ticks/day, period 7. Advance day-by-day to day 21:
        // TrendChanged fires exactly 3 times, at days 7, 14, 21 and never on 1-6/8-13/15-20.
        // CycleIndex == 0 at days 0 and 6, == 1 at 7 and 13, == 2 at 14 and 20, == 3 at 21;
        // DaysRemainingInCycle == 1 at day 6.
        [Test]
        public void TrendService_RotatesOnCycleBoundaryOnly()
        {
            var clock = new GameClock(5.0, 8);
            var service = new TrendService(12345, clock, ThreeTopics(), TrendConfig.Default());

            var changedAtDays = new List<int>();
            service.TrendChanged += (newId, prevId) => changedAtDays.Add(clock.CurrentDay);

            Assert.AreEqual(0, service.CycleIndex);

            for (int day = 1; day <= 21; day++)
            {
                clock.Advance(5.0);
                Assert.AreEqual(day, clock.CurrentDay);

                if (day == 6)
                {
                    Assert.AreEqual(0, service.CycleIndex);
                    Assert.AreEqual(1, service.DaysRemainingInCycle);
                }
                else if (day == 7 || day == 13)
                {
                    Assert.AreEqual(1, service.CycleIndex, $"day {day}");
                }
                else if (day == 14 || day == 20)
                {
                    Assert.AreEqual(2, service.CycleIndex, $"day {day}");
                }
                else if (day == 21)
                {
                    Assert.AreEqual(3, service.CycleIndex);
                }
            }

            Assert.AreEqual(3, changedAtDays.Count);
            CollectionAssert.AreEqual(new[] { 7, 14, 21 }, changedAtDays);
        }

        // Spec test 13: Run A advances to day 17 (tick 136) and records CurrentTopicId/
        // CycleIndex (= 2). Run B constructs a clock RestoreTo(136) and a fresh TrendService
        // -- identical CurrentTopicId and CycleIndex. The "save/load without saving
        // anything" proof for §1.5.
        [Test]
        public void TrendService_LoadMidCycle_DerivesSameTrendAsUninterruptedRun()
        {
            var ids = ThreeTopics();
            TrendConfig cfg = TrendConfig.Default();

            var clockA = new GameClock(5.0, 8);
            var serviceA = new TrendService(12345, clockA, ids, cfg);
            for (int day = 0; day < 17; day++) clockA.Advance(5.0);

            Assert.AreEqual(136, clockA.TotalTicks);
            Assert.AreEqual(2, serviceA.CycleIndex);

            var clockB = new GameClock(5.0, 8);
            clockB.RestoreTo(136);
            var serviceB = new TrendService(12345, clockB, ids, cfg);

            Assert.AreEqual(serviceA.CycleIndex, serviceB.CycleIndex);
            Assert.AreEqual(serviceA.CurrentTopicId, serviceB.CurrentTopicId);
        }
    }
}
