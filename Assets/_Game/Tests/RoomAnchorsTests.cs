using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-pixel-pivot-phase4 §7 RoomAnchorsTests (tests 19-25).
    public class RoomAnchorsTests
    {
        private const float PercentTol = 0.001f;
        private const float PxTol = 0.05f;

        [Test]
        public void ToPercent_IdleAnchor_MatchesWorkedExample()
        {
            DioramaRect r = RoomAnchors.ToPercent(10, 249, 204, 204);
            Assert.AreEqual(3.876f, r.LeftPercent, PercentTol);
            Assert.AreEqual(44.544f, r.TopPercent, PercentTol);
            Assert.AreEqual(79.070f, r.WidthPercent, PercentTol);
            Assert.AreEqual(36.494f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void ToPercent_BedAnchor_MatchesWorkedExample()
        {
            DioramaRect r = RoomAnchors.ToPercent(0, 332, 200, 69);
            Assert.AreEqual(0.000f, r.LeftPercent, PercentTol);
            Assert.AreEqual(59.392f, r.TopPercent, PercentTol);
            Assert.AreEqual(77.519f, r.WidthPercent, PercentTol);
            Assert.AreEqual(12.343f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void ToPercent_SleepingAnchor_MatchesWorkedExample()
        {
            DioramaRect r = RoomAnchors.ToPercent(1, 184, 204, 204);
            Assert.AreEqual(0.388f, r.LeftPercent, PercentTol);
            Assert.AreEqual(32.916f, r.TopPercent, PercentTol);
            Assert.AreEqual(79.070f, r.WidthPercent, PercentTol);
            Assert.AreEqual(36.494f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void DioramaTop_PrimaryTarget_MatchesWorkedExample()
        {
            Assert.AreEqual(-636.87f, RoomAnchors.DioramaTop(1290f, 2796f), PxTol);
        }

        [Test]
        public void DioramaTop_TabletAspect_HeadClampActive()
        {
            Assert.AreEqual(-1427.14f, RoomAnchors.DioramaTop(1536f, 2048f), PxTol);
        }

        [Test]
        public void DioramaTop_ShortAspect_HeadClampActive()
        {
            Assert.AreEqual(-1184.00f, RoomAnchors.DioramaTop(1290f, 1720f), PxTol);
        }

        [Test]
        public void StandingCanvasY_IsFloorAnchorMinusContentHeight()
        {
            Assert.AreEqual(249f, RoomAnchors.StandingCanvasY, PxTol);
            Assert.AreEqual(RoomAnchors.FloorAnchorRoomY - RoomAnchors.StandingContentHeightPx, RoomAnchors.StandingCanvasY, PxTol);
        }
    }
}
