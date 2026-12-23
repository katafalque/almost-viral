using Game.Presentation.Util;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-milestones.md §9 test 28.
    public class NumberFormatterTests
    {
        [Test]
        public void NumberFormatter_HudFollowers()
        {
            Assert.AreEqual("1,248", NumberFormatter.FormatHudFollowers(1248));
            Assert.AreEqual("999,999", NumberFormatter.FormatHudFollowers(999_999));
            Assert.AreEqual("1.0M", NumberFormatter.FormatHudFollowers(1_000_000));
            Assert.AreEqual("12.4M", NumberFormatter.FormatHudFollowers(12_400_000));
        }
    }
}
