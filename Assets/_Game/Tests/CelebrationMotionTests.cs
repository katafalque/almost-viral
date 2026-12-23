using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-milestones.md §9 tests 26-27.
    public class CelebrationMotionTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void CelebrationMotion_Curves()
        {
            Assert.AreEqual(0.00000f, CelebrationMotion.DecorPopScale(0.000f), Tolerance);
            Assert.AreEqual(1.00625f, CelebrationMotion.DecorPopScale(0.275f), Tolerance);
            Assert.AreEqual(1.15000f, CelebrationMotion.DecorPopScale(0.550f), Tolerance);
            Assert.AreEqual(1.01875f, CelebrationMotion.DecorPopScale(0.775f), Tolerance);
            Assert.AreEqual(1.00000f, CelebrationMotion.DecorPopScale(1.000f), Tolerance);

            Assert.AreEqual(1.00000f, CelebrationMotion.TitlePopScale(0.00f), Tolerance);
            Assert.AreEqual(1.13125f, CelebrationMotion.TitlePopScale(0.25f), Tolerance);
            Assert.AreEqual(1.15000f, CelebrationMotion.TitlePopScale(0.50f), Tolerance);
            Assert.AreEqual(1.01875f, CelebrationMotion.TitlePopScale(0.75f), Tolerance);
            Assert.AreEqual(1.00000f, CelebrationMotion.TitlePopScale(1.00f), Tolerance);
        }

        [Test]
        public void CelebrationMotion_ConfettiPlan_IsDeterministicAndBounded()
        {
            CelebrationMotion.ConfettiPiece[] plan = CelebrationMotion.BuildConfettiPlan(16, 42);

            Assert.AreEqual(16, plan.Length);
            Assert.AreEqual(0f, plan[0].DelaySeconds, Tolerance);
            Assert.AreEqual(0.175f, plan[8].DelaySeconds, Tolerance);
            Assert.AreEqual(0.328125f, plan[15].DelaySeconds, Tolerance);

            for (int i = 0; i < plan.Length; i++)
            {
                Assert.GreaterOrEqual(plan[i].XNormalized, 0.08f, $"i={i}");
                Assert.LessOrEqual(plan[i].XNormalized, 0.92f, $"i={i}");
                Assert.AreEqual(i % 3, plan[i].SpriteIndex, $"i={i}");
            }

            CelebrationMotion.ConfettiPiece[] planAgain = CelebrationMotion.BuildConfettiPlan(16, 42);
            for (int i = 0; i < plan.Length; i++)
            {
                Assert.AreEqual(plan[i].XNormalized, planAgain[i].XNormalized, Tolerance, $"i={i}");
                Assert.AreEqual(plan[i].FallSeconds, planAgain[i].FallSeconds, Tolerance, $"i={i}");
                Assert.AreEqual(plan[i].SwayAmplitude, planAgain[i].SwayAmplitude, Tolerance, $"i={i}");
            }

            CelebrationMotion.ConfettiPiece[] planOtherSeed = CelebrationMotion.BuildConfettiPlan(16, 43);
            bool anyDifferent = false;
            for (int i = 0; i < plan.Length; i++)
            {
                if (System.Math.Abs(plan[i].XNormalized - planOtherSeed[i].XNormalized) > Tolerance)
                {
                    anyDifferent = true;
                    break;
                }
            }
            Assert.IsTrue(anyDifferent, "seed 43 should produce a different X array than seed 42.");
        }
    }
}
