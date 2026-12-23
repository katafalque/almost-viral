using System;
using Game.Core;
using Game.Presentation.Character;
using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // PLAN-room-hud-v2 Phase 5.2 item 1 (SPEC-content-pacing.md §5 / FLAGS F2):
    // GameClockNightWindow is the day/night authority for the ambient pose after the
    // EnterGameplay construction-site swap. These tests pin (a) the adapter's tick
    // arithmetic (night = tickOfDay ∈ {7, 0, 1}), (b) its independence from the
    // DateTime argument (device wall time must have NO influence), and (c) the
    // wiring consequence: feeding AmbientStateMachine.SetNight from this window
    // makes the Home pose follow GAME night, both directions of 5.1's TIMELINE C.
    public class GameClockNightWindowTests
    {
        private sealed class StubRandom : IAmbientRandom
        {
            public float NextFloat() => 0f;
            public int NextInt(int maxExclusive) => 0;
        }

        private static readonly float[] Waypoints = { 72f, 112f, 152f };

        private static GameClock ClockAtTick(int totalTicks)
        {
            var clock = new GameClock(32.0, 8);
            clock.RestoreTo(totalTicks);
            return clock;
        }

        private static readonly DateTime DeviceNight = new DateTime(2026, 8, 25, 23, 30, 0);
        private static readonly DateTime DeviceDay = new DateTime(2026, 8, 25, 14, 0, 0);

        [TestCase(7, true)]   // 21:00 — night starts (NightStartTickOfDay = 7)
        [TestCase(0, true)]   // 00:00
        [TestCase(1, true)]   // 03:00
        [TestCase(2, false)]  // 06:00 — wake tick, day
        [TestCase(3, false)]  // 09:00
        [TestCase(4, false)]  // 12:00
        [TestCase(5, false)]  // 15:00
        [TestCase(6, false)]  // 18:00
        public void IsNight_FollowsGameTickOfDay(int tickOfDay, bool expectedNight)
        {
            var window = new GameClockNightWindow(ClockAtTick(8 + tickOfDay), DayCycleConfig.Default());

            Assert.AreEqual(expectedNight, window.IsNight(DeviceDay));
        }

        [Test]
        public void IsNight_IgnoresDeviceWallTimeEntirely()
        {
            var dayWindow = new GameClockNightWindow(ClockAtTick(3), DayCycleConfig.Default());   // game 09:00
            var nightWindow = new GameClockNightWindow(ClockAtTick(15), DayCycleConfig.Default()); // game 21:00

            // Same result whatever DateTime the 1 Hz poll happens to pass.
            Assert.IsFalse(dayWindow.IsNight(DeviceNight));
            Assert.IsFalse(dayWindow.IsNight(DeviceDay));
            Assert.IsTrue(nightWindow.IsNight(DeviceNight));
            Assert.IsTrue(nightWindow.IsNight(DeviceDay));
        }

        [Test]
        public void AmbientOnHome_DeviceNightButGameDay_StaysAwake()
        {
            // 5.1 TIMELINE C direction 1, fixed: playing at real-world 23:30 while the
            // game clock reads 09:00 must NOT sleep the character under a sun chip.
            var window = new GameClockNightWindow(ClockAtTick(3), DayCycleConfig.Default());
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);
            machine.SetScreen(ScreenKind.Home);

            machine.SetNight(window.IsNight(DeviceNight));

            Assert.AreEqual(AmbientState.Idle, machine.Current);
        }

        [Test]
        public void AmbientOnHome_GameNightButDeviceDay_Sleeps()
        {
            // 5.1 TIMELINE C direction 2, fixed: game 21:00 during an afternoon play
            // session sleeps the character under the moon chip.
            var window = new GameClockNightWindow(ClockAtTick(15), DayCycleConfig.Default());
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);
            machine.SetScreen(ScreenKind.Home);

            machine.SetNight(window.IsNight(DeviceDay));

            Assert.AreEqual(AmbientState.Sleeping, machine.Current);
        }
    }
}
