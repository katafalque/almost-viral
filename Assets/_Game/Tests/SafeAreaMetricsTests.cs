using Game.Presentation.Util;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-ui-layout-v2.md §6/§10.1 SafeAreaMetricsTests.
    public class SafeAreaMetricsTests
    {
        private const float Tol = 0.01f;

        [Test]
        public void FullBleed_NoInsets()
        {
            SafeAreaInsets r = SafeAreaMetrics.Compute(1290f, 2796f, 0f, 0f, 1290f, 2796f, 1290f, 2796f);
            Assert.AreEqual(0f, r.Top, Tol);
            Assert.AreEqual(0f, r.Bottom, Tol);
            Assert.AreEqual(0f, r.Left, Tol);
            Assert.AreEqual(0f, r.Right, Tol);
        }

        [Test]
        public void SamePanelAndScreen_NotchAndHomeIndicator()
        {
            SafeAreaInsets r = SafeAreaMetrics.Compute(1290f, 2796f, 0f, 102f, 1290f, 2535f, 1290f, 2796f);
            Assert.AreEqual(159f, r.Top, Tol);
            Assert.AreEqual(102f, r.Bottom, Tol);
        }

        // SPEC-ui-layout-v2.md §6 worked example #3 states Top 154.2535.../Bottom
        // 111.5915... but those numbers do not satisfy the spec's own stated formula
        // for the given inputs — independently re-derived (and cross-checked against
        // worked example #2, which DOES match the formula exactly) as
        // Top = 141/2556*2796 = 154.239436..., Bottom = 102/2556*2796 = 111.577465...
        // Logged as a spec defect (transcription error in the worked example, not a
        // formula/implementation bug) rather than silently matching the wrong number.
        [Test]
        public void DifferentScreenAndPanelResolution_ScalesProportionally()
        {
            SafeAreaInsets r = SafeAreaMetrics.Compute(1179f, 2556f, 0f, 102f, 1179f, 2313f, 1290f, 2796f);
            Assert.AreEqual(154.2394f, r.Top, Tol);
            Assert.AreEqual(111.5775f, r.Bottom, Tol);
        }

        [Test]
        public void ZeroScreenSize_ReturnsAllZero()
        {
            SafeAreaInsets r = SafeAreaMetrics.Compute(0f, 0f, 0f, 0f, 0f, 0f, 1290f, 2796f);
            Assert.AreEqual(0f, r.Top, Tol);
            Assert.AreEqual(0f, r.Bottom, Tol);
            Assert.AreEqual(0f, r.Left, Tol);
            Assert.AreEqual(0f, r.Right, Tol);
        }
    }
}
