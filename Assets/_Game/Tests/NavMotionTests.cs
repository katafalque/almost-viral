using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-ui-layout-v2.md §10.1 NavMotionTests.
    public class NavMotionTests
    {
        private const float Tol = 1e-4f;

        [TestCase(0f, 1.0000f)]
        [TestCase(0.2f, 1.1575f)]
        [TestCase(0.4f, 1.1800f)]
        [TestCase(0.7f, 1.0225f)]
        [TestCase(1.0f, 1.0000f)]
        public void TabBounceScale_WorkedValues_MatchSpec(float t, float expected)
        {
            Assert.AreEqual(expected, NavMotion.TabBounceScale(t), Tol);
        }

        [Test]
        public void TabBounceScale_ClampsOutOfRangeInput()
        {
            Assert.AreEqual(1.0f, NavMotion.TabBounceScale(-1f), Tol);
            Assert.AreEqual(1.0f, NavMotion.TabBounceScale(5f), Tol);
        }

        [TestCase(0f, 1.00f)]
        [TestCase(0.4f, 1.03f)]
        [TestCase(0.8f, 1.06f)]
        [TestCase(1.6f, 1.00f)]
        public void CreatePulseScale_WorkedValues_MatchSpec(float s, float expected)
        {
            Assert.AreEqual(expected, NavMotion.CreatePulseScale(s), Tol);
        }
    }
}
