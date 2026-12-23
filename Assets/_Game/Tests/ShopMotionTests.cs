using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-shop-room.md §8 test 13.
    public class ShopMotionTests
    {
        [TestCase(0f, 0)]
        [TestCase(0.02f, 15)]
        [TestCase(0.04f, 0)]
        [TestCase(0.06f, -10)]
        [TestCase(0.24f, 0)]
        [TestCase(0.30f, 0)]
        public void ShakeOffsetUiPx_WorkedValues_MatchSpec(float elapsedSeconds, int expected)
        {
            int result = ShopMotion.ShakeOffsetUiPx(elapsedSeconds);
            Assert.AreEqual(expected, result);
        }
    }
}
