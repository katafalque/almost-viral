using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class DeterministicRngTests
    {
        // Spec test 1: seed 42 produces the same first 10 NextDouble() values across two instances.
        [Test]
        public void NextDouble_SameSeed_ProducesIdenticalSequence()
        {
            var rngA = new DeterministicRng(42);
            var rngB = new DeterministicRng(42);

            for (int i = 0; i < 10; i++)
            {
                double a = rngA.NextDouble();
                double b = rngB.NextDouble();
                Assert.AreEqual(a, b, $"Draw #{i} diverged between two instances seeded with 42.");
            }
        }

        // Spec test 2: NextDouble() over 10,000 draws stays within [0, 1).
        [Test]
        public void NextDouble_TenThousandDraws_StaysWithinUnitInterval()
        {
            var rng = new DeterministicRng(1234567);

            for (int i = 0; i < 10000; i++)
            {
                double value = rng.NextDouble();
                Assert.GreaterOrEqual(value, 0.0);
                Assert.Less(value, 1.0);
            }
        }
    }
}
