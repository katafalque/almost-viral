using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class GameClockTests
    {
        private static GameClock MakeClock() => new GameClock(5.0, 8);

        // Spec test 26: Advance(5.0) at 1x -> TotalTicks == 8, CurrentDay == 1, DayAdvanced fired once.
        [Test]
        public void Advance_OneGameDay_FiresEightTicksAndOneDayAdvance()
        {
            var clock = MakeClock();
            int dayAdvancedCount = 0;
            clock.DayAdvanced += _ => dayAdvancedCount++;

            clock.Advance(5.0);

            Assert.AreEqual(8, clock.TotalTicks);
            Assert.AreEqual(1, clock.CurrentDay);
            Assert.AreEqual(1, dayAdvancedCount);
        }

        // Spec test 27: Advance(0.3) repeatedly -> accumulator does not lose remainder;
        // 0 ticks, 0 ticks, then 1 tick once total reaches 0.9s (0.625s/tick).
        [Test]
        public void Advance_SubTickIncrements_AccumulatorRetainsRemainder()
        {
            var clock = MakeClock();

            clock.Advance(0.3);
            Assert.AreEqual(0, clock.TotalTicks);

            clock.Advance(0.3); // total 0.6s, still < 0.625s/tick
            Assert.AreEqual(0, clock.TotalTicks);

            clock.Advance(0.3); // total 0.9s -> exactly 1 tick fires
            Assert.AreEqual(1, clock.TotalTicks);
        }

        // Spec test 28: Advance(70.0) in one call -> capped at 64 ticks per call, remainder retained
        // (not lost) so a follow-up Advance drains the rest, reaching 112 total.
        [Test]
        public void Advance_LongStall_CapsAt64TicksPerCallAndRetainsRemainder()
        {
            var clock = MakeClock();

            clock.Advance(70.0);
            Assert.AreEqual(GameClock.MaxTicksPerAdvance, clock.TotalTicks);

            clock.Advance(0.0); // drains whatever remained in the accumulator
            Assert.AreEqual(112, clock.TotalTicks);
        }

        // Spec test 29: IsPaused = true -> Advance(10.0) fires nothing; unpausing does not
        // retroactively fire the lost time.
        [Test]
        public void Advance_WhilePaused_FiresNothingAndDoesNotRetroactivelyCatchUp()
        {
            var clock = MakeClock();
            var tickedTicks = new List<int>();
            clock.Ticked += t => tickedTicks.Add(t);

            clock.IsPaused = true;
            clock.Advance(10.0);

            Assert.AreEqual(0, clock.TotalTicks);
            Assert.IsEmpty(tickedTicks);

            clock.IsPaused = false;
            clock.Advance(0.0);

            Assert.AreEqual(0, clock.TotalTicks);
            Assert.IsEmpty(tickedTicks);
        }
    }
}
