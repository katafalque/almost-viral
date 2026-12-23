using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-title-screen.md §9 TitleMotionTests (T13-T15).
    public class TitleMotionTests
    {
        [Test]
        public void WordmarkBob_QuantizedToNativePixels()
        {
            Assert.AreEqual(0, TitleMotion.WordmarkBobOffsetUiPx(0f));
            Assert.AreEqual(0, TitleMotion.WordmarkBobOffsetUiPx(0.1f));
            Assert.AreEqual(5, TitleMotion.WordmarkBobOffsetUiPx(0.4f));
            Assert.AreEqual(10, TitleMotion.WordmarkBobOffsetUiPx(0.8f));
            Assert.AreEqual(0, TitleMotion.WordmarkBobOffsetUiPx(1.6f));
            Assert.AreEqual(-10, TitleMotion.WordmarkBobOffsetUiPx(2.4f));
            Assert.AreEqual(0, TitleMotion.WordmarkBobOffsetUiPx(3.2f));

            for (int i = 0; i <= 200; i++)
            {
                float t = 3.2f * i / 200f;
                int offset = TitleMotion.WordmarkBobOffsetUiPx(t);
                Assert.AreEqual(0, offset % 5, $"t={t} offset={offset} not a multiple of 5");
                Assert.LessOrEqual(System.Math.Abs(offset), 10, $"t={t} offset={offset} out of range");
            }
        }

        [Test]
        public void KeyartTint_IsIdentityAtRestAndBreathes()
        {
            AssertTint(0f, 255, 255);
            AssertTint(0.75f, 254, 253);
            AssertTint(1.5f, 252, 248);
            AssertTint(3.0f, 250, 242);
            AssertTint(6.0f, 255, 255);
        }

        private static void AssertTint(float t, byte expectedG, byte expectedB)
        {
            TitleMotion.KeyartTintBytes(t, out byte g, out byte b);
            Assert.AreEqual(expectedG, g, $"t={t} g");
            Assert.AreEqual(expectedB, b, $"t={t} b");
        }

        [Test]
        public void HeartSpawnPoints_CycleAndAvoidReservedZones()
        {
            TitleMotion.HeartSpawnPoint(0, out float x0, out float y0);
            TitleMotion.HeartSpawnPoint(6, out float x6, out float y6);
            Assert.AreEqual(x0, x6);
            Assert.AreEqual(y0, y6);

            TitleMotion.HeartSpawnPoint(7, out float x7, out float y7);
            TitleMotion.HeartSpawnPoint(1, out float x1, out float y1);
            Assert.AreEqual(x1, x7);
            Assert.AreEqual(y1, y7);

            for (int i = 0; i <= 5; i++)
            {
                TitleMotion.HeartSpawnPoint(i, out float x, out float y);
                Assert.GreaterOrEqual(x, 8f, $"i={i} x");
                Assert.LessOrEqual(x, 248f, $"i={i} x");
                Assert.GreaterOrEqual(y, 115f, $"i={i} y");
                Assert.LessOrEqual(y, 435f, $"i={i} y");

                bool insideWordmark = x >= 50f && x <= 207f && y >= 43f && y <= 108f;
                Assert.IsFalse(insideWordmark, $"i={i} ({x},{y}) inside wordmark rect");
            }
        }
    }
}
