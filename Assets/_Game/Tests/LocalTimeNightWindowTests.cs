using System;
using Game.Presentation.Character;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-pixel-pivot-phase4 §7 LocalTimeNightWindowTests (tests 17-18).
    public class LocalTimeNightWindowTests
    {
        private static DateTime AtHour(int hour, int minute = 0)
        {
            return new DateTime(2026, 1, 1, hour, minute, 0);
        }

        [Test]
        public void WrappingWindow_22To6_MatchesExpectedBoundaries()
        {
            var window = new LocalTimeNightWindow(22, 6);

            Assert.IsTrue(window.IsNight(AtHour(23, 0)));
            Assert.IsTrue(window.IsNight(AtHour(5, 59)));
            Assert.IsFalse(window.IsNight(AtHour(6, 0)));
            Assert.IsFalse(window.IsNight(AtHour(21, 59)));
            Assert.IsTrue(window.IsNight(AtHour(22, 0)));
        }

        [Test]
        public void NonWrappingWindow_1To5_MatchesExpectedBoundaries()
        {
            var window = new LocalTimeNightWindow(1, 5);

            Assert.IsTrue(window.IsNight(AtHour(3, 0)));
            Assert.IsFalse(window.IsNight(AtHour(6, 0)));
        }
    }
}
