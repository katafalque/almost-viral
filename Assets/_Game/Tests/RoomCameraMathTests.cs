using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-room-v2.md §9.1 RoomCameraMathTests (tests 10-20).
    public class RoomCameraMathTests
    {
        private const float Tol = 0.01f;

        [Test]
        public void Clamp_BelowZero_IsZero()
        {
            Assert.AreEqual(0f, RoomCameraMath.Clamp(-50f), Tol);
        }

        [Test]
        public void Clamp_AboveMax_Is387()
        {
            Assert.AreEqual(387f, RoomCameraMath.Clamp(500f), Tol);
        }

        [Test]
        public void Snap_100()
        {
            // focus - 129 = -29 -> clamped to 0 (view 0..258, character at viewport x 100).
            Assert.AreEqual(0f, RoomCameraMath.Snap(100f), Tol);
        }

        [Test]
        public void Snap_322()
        {
            // 322 - 129 = 193 (centred).
            Assert.AreEqual(193f, RoomCameraMath.Snap(322f), Tol);
        }

        [Test]
        public void Snap_545()
        {
            // 545 - 129 = 416 -> clamped to 387 (view 387..645).
            Assert.AreEqual(387f, RoomCameraMath.Snap(545f), Tol);
        }

        [Test]
        public void DesiredCam_InsideDeadzone_HoldsCamera()
        {
            // cam 0, focus 118: view 118 within [93,165] -> hold.
            Assert.AreEqual(0f, RoomCameraMath.DesiredCam(118f, 0f), Tol);
        }

        [Test]
        public void DesiredCam_PastRightEdge_PushesRight()
        {
            // cam 0, focus 210: view 210 > 165 -> focus - 165 = 45.
            Assert.AreEqual(45f, RoomCameraMath.DesiredCam(210f, 0f), Tol);
        }

        [Test]
        public void DesiredCam_PastLeftEdge_PushesLeft()
        {
            // cam 200, focus 250: view 50 < 93 -> focus - 93 = 157.
            Assert.AreEqual(157f, RoomCameraMath.DesiredCam(250f, 200f), Tol);
        }

        [Test]
        public void Follow_ThreeSteps_MatchWorkedExample()
        {
            // §2.3 worked example: walking stage->desk at 90 px/s, dt = 0.1 s,
            // k = 1 - e^(-0.4) = 0.329680.
            float cam = 120f;
            cam = RoomCameraMath.Follow(cam, 294f, 0.1f);
            Assert.AreEqual(122.967f, cam, Tol);
            cam = RoomCameraMath.Follow(cam, 303f, 0.1f);
            Assert.AreEqual(127.923f, cam, Tol);
            cam = RoomCameraMath.Follow(cam, 312f, 0.1f);
            Assert.AreEqual(134.213f, cam, Tol);
        }

        [Test]
        public void Follow_LargeDt_NeverOvershoots()
        {
            // dt 2 s from cam 0, focus 470: desired 305 — exponential approach must land
            // at most AT the desired, never past it, and stay inside [0, 387].
            float desired = RoomCameraMath.DesiredCam(470f, 0f);
            float cam = RoomCameraMath.Follow(0f, 470f, 2f);
            Assert.LessOrEqual(cam, desired);
            Assert.GreaterOrEqual(cam, 0f);
            Assert.GreaterOrEqual(cam, RoomV2Metrics.CamMinX);
            Assert.LessOrEqual(cam, RoomV2Metrics.CamMaxX);
        }

        [Test]
        public void TranslateXPx_IsWholeDevicePixels()
        {
            Assert.AreEqual(-967f, RoomV2Metrics.TranslateXPx(193.4f, 1290f), 1e-4f);
        }
    }
}
