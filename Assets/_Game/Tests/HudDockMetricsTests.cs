using Game.Presentation.Room;
using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>PLAN-room-hud-v2 Phase 3: energy-dock y-derivation + slim-banner
    /// acceptance pins. New file — zero edits to existing test files.</summary>
    public sealed class HudDockMetricsTests
    {
        private const float RefW = 1290f;
        private const float RefH = 2796f;

        [Test]
        public void DockTop_ReferenceDevice_UsesPreferredChipRow()
        {
            // Seam on the reference device: DioramaTopPx clamps to lo = 2796-2800 = -4,
            // seam = -4 + 475*5 = 2371 (the Phase-3 dispatch's stated ~2371).
            float seam = RoomV2Metrics.NativeYToPanelY(RoomV2Metrics.FrontReserveTopY, RefW, RefH);
            Assert.AreEqual(2371f, seam, 0.001f);

            // Preferred = 2796 - 0 - 199 - 26 - 80 = 2491 — below the seam, so it wins.
            Assert.AreEqual(2491f, HudDockMetrics.DockTopPx(RefW, RefH, 0f), 0.001f);
        }

        [Test]
        public void DockTop_ReferenceDeviceWithHomeIndicator_StaysAtOrBelowSeam()
        {
            // iPhone-style safe bottom (34pt * 3 = 102 panel px): preferred = 2389,
            // still at-or-below the 2371 seam.
            float top = HudDockMetrics.DockTopPx(RefW, RefH, 102f);
            Assert.AreEqual(2389f, top, 0.001f);
            float seam = RoomV2Metrics.NativeYToPanelY(RoomV2Metrics.FrontReserveTopY, RefW, RefH);
            Assert.GreaterOrEqual(top, seam);
        }

        [Test]
        public void DockTop_FourByThree_ClampsToSeam()
        {
            // 1200x1600: preferred = 1600 - 305 = 1295 would cover the last room-art
            // rows; the clamp slides the dock down to the seam instead.
            float seam = RoomV2Metrics.NativeYToPanelY(RoomV2Metrics.FrontReserveTopY, 1200f, 1600f);
            Assert.AreEqual(1365.655f, seam, 0.01f);
            Assert.AreEqual(seam, HudDockMetrics.DockTopPx(1200f, 1600f, 0f), 0.001f);
        }

        [Test]
        public void DockTop_TwentyByNine_UsesPreferredChipRow()
        {
            // 1290x2867: seam = 67 + 2375 = 2442; preferred = 2867 - 305 = 2562 wins.
            Assert.AreEqual(2562f, HudDockMetrics.DockTopPx(1290f, 2867f, 0f), 0.001f);
        }

        [Test]
        public void DockTop_NeverAboveRoomArtSeam_AcrossAspectGrid()
        {
            float[][] cases =
            {
                new[] { 1290f, 2796f }, new[] { 1290f, 2867f }, new[] { 1200f, 1600f },
                new[] { 1080f, 1920f }, new[] { 1290f, 2400f }, new[] { 1536f, 2048f },
            };
            foreach (float[] c in cases)
            {
                foreach (float sb in new[] { 0f, 60f, 102f, 150f })
                {
                    float seam = RoomV2Metrics.NativeYToPanelY(
                        RoomV2Metrics.FrontReserveTopY, c[0], c[1]);
                    Assert.GreaterOrEqual(
                        HudDockMetrics.DockTopPx(c[0], c[1], sb), seam,
                        $"dock above seam at {c[0]}x{c[1]} sb={sb}");
                }
            }
        }

        [Test]
        public void ChipRow_SitsOneDockAboveTheOldRow()
        {
            Assert.AreEqual(287f, HudDockMetrics.ChipRowBottomOffsetPx, 0.001f);
        }

        [Test]
        public void Banner_SlimmedToAtMostSixtyPercentOfPreviousHeight()
        {
            // Plan Phase 3 acceptance: banner <= ~60% of its previous height; 84 is an
            // exact 3x integer scale of the 28px-native ui_topbar.png (crisp frame).
            Assert.LessOrEqual(HudDockMetrics.BannerBandPx,
                HudDockMetrics.LegacyBannerBandPx * 0.6f + 0.001f);
            Assert.AreEqual(28f * 3f, HudDockMetrics.BannerBandPx, 0.001f);
        }
    }
}
