using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-room-v2.md §9.1 RoomV2MetricsTests (tests 1-9).
    public class RoomV2MetricsTests
    {
        private const float PercentTol = 0.001f;
        private const float PxTol = 0.05f;

        [Test]
        public void Scale_ReferenceDevice_IsFive()
        {
            Assert.AreEqual(5f, RoomV2Metrics.Scale(1290f), 1e-5f);
        }

        [Test]
        public void ToPercent_Desk_MatchesWorkedExample()
        {
            RoomRectPercent r = RoomV2Metrics.ToPercent(486f, 470f, 115f, 100f);
            Assert.AreEqual(66.4341f, r.LeftPercent, PercentTol);
            Assert.AreEqual(66.0714f, r.TopPercent, PercentTol);
            Assert.AreEqual(17.8295f, r.WidthPercent, PercentTol);
            Assert.AreEqual(17.8571f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void ToPercent_Bed_MatchesWorkedExample()
        {
            RoomRectPercent r = RoomV2Metrics.ToPercent(118f, 435f, 195f, 80f);
            Assert.AreEqual(3.1783f, r.LeftPercent, PercentTol);
            Assert.AreEqual(63.3929f, r.TopPercent, PercentTol);
            Assert.AreEqual(30.2326f, r.WidthPercent, PercentTol);
            Assert.AreEqual(14.2857f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void ToPercent_PcTier2_MatchesWorkedExample()
        {
            RoomRectPercent r = RoomV2Metrics.ToPercent(483f, 377f, 68f, 44f);
            Assert.AreEqual(69.6124f, r.LeftPercent, PercentTol);
            Assert.AreEqual(59.4643f, r.TopPercent, PercentTol);
            Assert.AreEqual(10.5426f, r.WidthPercent, PercentTol);
            Assert.AreEqual(7.8571f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void ToPercent_PcTier0_MatchesWorkedExample()
        {
            RoomRectPercent r = RoomV2Metrics.ToPercent(483f, 377f, 30f, 22f);
            Assert.AreEqual(72.5581f, r.LeftPercent, PercentTol);
            Assert.AreEqual(63.3929f, r.TopPercent, PercentTol);
            Assert.AreEqual(4.6512f, r.WidthPercent, PercentTol);
            Assert.AreEqual(3.9286f, r.HeightPercent, PercentTol);
        }

        [Test]
        public void ToPercent_SharedAnchorAcrossTiers_KeepsBaseRow()
        {
            // pc t0 and t2 share one centre-bottom anchor: both must sit flush on the
            // desk top row (base row 377 -> Top% + Height% == 67.3214) — the
            // centre-bottom win over v1's top-left anchors, stated as a test.
            RoomRectPercent t0 = RoomV2Metrics.ToPercent(483f, 377f, 30f, 22f);
            RoomRectPercent t2 = RoomV2Metrics.ToPercent(483f, 377f, 68f, 44f);
            Assert.AreEqual(67.3214f, t0.TopPercent + t0.HeightPercent, PercentTol);
            Assert.AreEqual(67.3214f, t2.TopPercent + t2.HeightPercent, PercentTol);
        }

        [Test]
        public void DioramaTopPx_Reference()
        {
            // 1290x2796: raw -4.156 < lo -4 -> clamped to -4.000 (bottom-aligned).
            Assert.AreEqual(-4.000f, RoomV2Metrics.DioramaTopPx(1290f, 2796f), PxTol);
        }

        [Test]
        public void DioramaTopPx_SixteenNine()
        {
            Assert.AreEqual(-426.173f, RoomV2Metrics.DioramaTopPx(1290f, 2293f), PxTol);
        }

        [Test]
        public void DioramaTopPx_FourThree()
        {
            Assert.AreEqual(-1079.867f, RoomV2Metrics.DioramaTopPx(1536f, 2048f), PxTol);
        }
    }
}
