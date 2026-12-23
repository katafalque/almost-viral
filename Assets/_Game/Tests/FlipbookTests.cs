using System.Collections.Generic;
using Game.Data;
using Game.Presentation.Character;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-pixel-pivot-phase4 §7 FlipbookTests (tests 1-7).
    public class FlipbookTests
    {
        private const float Tol = 0.0001f;

        [Test]
        public void Loop_ThreeFrames_ResolvesExpectedIndexAtEachCumulativeTime()
        {
            var fb = new Flipbook(new List<float> { 0.25f, 0.20f, 0.40f }, LoopMode.Loop);

            fb.Tick(0.10f); // cumulative 0.10
            Assert.AreEqual(0, fb.FrameIndex);

            fb.Tick(0.20f); // cumulative 0.30
            Assert.AreEqual(1, fb.FrameIndex);

            fb.Tick(0.20f); // cumulative 0.50
            Assert.AreEqual(2, fb.FrameIndex);

            fb.Tick(0.36f); // cumulative 0.86 -> wraps (cycle 0.85)
            Assert.AreEqual(0, fb.FrameIndex);
        }

        [Test]
        public void Loop_ThreeFrames_CycleLengthIsSumOfDurations()
        {
            var fb = new Flipbook(new List<float> { 0.25f, 0.20f, 0.40f }, LoopMode.Loop);
            Assert.AreEqual(0.85f, fb.CycleLengthSeconds, Tol);
        }

        [Test]
        public void PingPong_ThreeFrames_ResolvesExpectedIndexAtEachCumulativeTime()
        {
            var fb = new Flipbook(new List<float> { 0.80f, 0.35f, 0.90f }, LoopMode.PingPong);

            fb.Tick(0.5f); // cumulative 0.5
            Assert.AreEqual(0, fb.FrameIndex);

            fb.Tick(0.5f); // cumulative 1.0
            Assert.AreEqual(1, fb.FrameIndex);

            fb.Tick(0.5f); // cumulative 1.5
            Assert.AreEqual(2, fb.FrameIndex);

            fb.Tick(0.7f); // cumulative 2.2
            Assert.AreEqual(1, fb.FrameIndex);

            fb.Tick(0.3f); // cumulative 2.5 -> wraps (cycle 2.40)
            Assert.AreEqual(0, fb.FrameIndex);

            Assert.AreEqual(2.40f, fb.CycleLengthSeconds, Tol);
        }

        [Test]
        public void OneShot_ThreeFrames_FinishesAtLastFrameAndStaysThere()
        {
            var fb = new Flipbook(new List<float> { 0.25f, 0.20f, 0.40f }, LoopMode.OneShot);

            fb.Tick(0.85f);
            Assert.IsTrue(fb.IsFinished);
            Assert.AreEqual(2, fb.FrameIndex);

            fb.Tick(0.10f);
            Assert.IsTrue(fb.IsFinished);
            Assert.AreEqual(2, fb.FrameIndex);
        }

        [Test]
        public void Loop_WithLoopDelay_HoldsFinalFrameThenWraps()
        {
            var fb = new Flipbook(new List<float> { 0.25f, 0.20f, 0.40f }, LoopMode.Loop, loopDelaySeconds: 0.40f);

            Assert.AreEqual(1.25f, fb.CycleLengthSeconds, Tol);

            fb.Tick(1.20f); // cumulative 1.20 -> inside the loop-delay bucket, holds last frame
            Assert.AreEqual(2, fb.FrameIndex);

            fb.Tick(0.10f); // cumulative 1.30 -> wraps
            Assert.AreEqual(0, fb.FrameIndex);
        }

        [Test]
        public void Loop_FrameEnteredFiresExactlyThreeTimesPerFullCycle()
        {
            var fb = new Flipbook(new List<float> { 0.25f, 0.20f, 0.40f }, LoopMode.Loop);
            int fireCount = 0;
            fb.FrameEntered += _ => fireCount++;

            // Step by 0.10s (smaller than any single frame duration) so each step crosses at
            // most one boundary; 9 steps = 0.90s, just past one full 0.85s cycle.
            for (int i = 0; i < 9; i++) fb.Tick(0.10f);

            Assert.AreEqual(3, fireCount);
        }

        [Test]
        public void Loop_LargeCatchUpDelta_WrapsToCorrectFrameAndFiresOnce()
        {
            var fb = new Flipbook(new List<float> { 0.25f, 0.20f, 0.40f }, LoopMode.Loop);
            int fireCount = 0;
            fb.FrameEntered += _ => fireCount++;

            fb.Tick(5.0f); // 5.0 mod 0.85 = 0.75 -> frame index 2

            Assert.AreEqual(2, fb.FrameIndex);
            Assert.AreEqual(1, fireCount);
        }
    }
}
