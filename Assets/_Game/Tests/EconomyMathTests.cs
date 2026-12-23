using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-money-gear.md §9 tests 1-8.
    public class EconomyMathTests
    {
        private static EconomyConfig Eco() => EconomyConfig.Default();

        // Spec test 1: W1's five rows.
        [TestCase(0, 60000)]
        [TestCase(100, 62195)]
        [TestCase(1000, 78000)]
        [TestCase(4000, 105000)]
        [TestCase(10000, 124285)]
        public void RateMicrosPerLike_WorkedValues_MatchSpec(int followers, int expectedRate)
        {
            Assert.AreEqual(expectedRate, EconomyMath.RateMicrosPerLike(followers, Eco()));
        }

        // Spec test 2: exact half-saturation identity.
        [Test]
        public void RateMicrosPerLike_AtHalfFollowers_IsExactlyBasePlusHalfBonus()
        {
            EconomyConfig eco = Eco();
            Assert.AreEqual(eco.RateMicrosBase + eco.RateMicrosBonus / 2, EconomyMath.RateMicrosPerLike(4000, eco));
        }

        // Spec test 3: monotonic non-decreasing, strictly below the $0.150 ceiling.
        [Test]
        public void RateMicrosPerLike_IsMonotonicAndStrictlyBelowCeiling()
        {
            EconomyConfig eco = Eco();
            int[] followerLevels = { 0, 1, 10, 100, 1_000, 10_000, 100_000, 1_000_000, int.MaxValue };

            int previous = -1;
            foreach (int f in followerLevels)
            {
                int rate = EconomyMath.RateMicrosPerLike(f, eco);
                Assert.GreaterOrEqual(rate, previous, $"Rate must be non-decreasing at F={f}.");
                Assert.Less(rate, 150000, $"Rate must stay strictly below the $0.150 ceiling at F={f}.");
                previous = rate;
            }
        }

        // Spec test 4: guards the mandatory (long) cast — an int multiply overflows at F >= 23,861.
        [Test]
        public void RateMicrosPerLike_DoesNotOverflow_AtLargeFollowerCounts()
        {
            int rate = 0;
            Assert.DoesNotThrow(() => rate = EconomyMath.RateMicrosPerLike(int.MaxValue, Eco()));
            Assert.GreaterOrEqual(rate, 0);
            Assert.That(rate, Is.EqualTo(149999).Or.EqualTo(150000));
        }

        // Spec test 5: W2's full 14-day payout at F=100 (the carry proof).
        [Test]
        public void CreditDay_FullPostAtHundredFollowers_MatchesWorkedExample()
        {
            EconomyConfig eco = Eco();
            int[] dailyLikes = { 63, 81, 50, 33, 22, 16, 11, 8, 5, 4, 3, 2, 1, 1 };
            long[] expectedCash = { 3, 5, 4, 2, 1, 1, 1, 0, 0, 1, 0, 0, 0, 0 };
            int[] expectedCarry = { 918285, 956080, 65830, 118265, 486555, 481675, 165820, 663380, 974355, 223135, 409720, 534110, 596305, 658500 };

            int pending = 0;
            long total = 0;
            for (int day = 0; day < dailyLikes.Length; day++)
            {
                long cash = EconomyMath.CreditDay(dailyLikes[day], 100, ref pending, eco);
                Assert.AreEqual(expectedCash[day], cash, $"Day {day + 1} cash mismatch.");
                Assert.AreEqual(expectedCarry[day], pending, $"Day {day + 1} carry mismatch.");
                total += cash;
            }

            Assert.AreEqual(18, total);
            Assert.AreEqual(658500, pending);
        }

        // Spec test 6: W2/W3/W4 — summed day-by-day cash equals the floored closed form,
        // and the final carry equals the modulo remainder.
        [TestCase(300, 100, 62195, 18L, 658500)]
        [TestCase(1136, 1000, 78000, 88L, 608000)]
        [TestCase(6240, 10000, 124285, 775L, 538400)]
        public void CreditDay_TotalEqualsFlooredClosedForm(int totalLikesTarget, int followers, int expectedRate, long expectedTotalCash, int expectedFinalCarry)
        {
            EconomyConfig eco = Eco();
            Assert.AreEqual(expectedRate, EconomyMath.RateMicrosPerLike(followers, eco));

            int[] weights = { 210, 270, 165, 110, 75, 52, 36, 26, 18, 13, 9, 7, 5, 4 };
            int[] dailyLikes = LargestRemainder.Split(totalLikesTarget, weights);

            int pending = 0;
            long total = 0;
            foreach (int likes in dailyLikes)
            {
                total += EconomyMath.CreditDay(likes, followers, ref pending, eco);
            }

            long closedForm = (long)totalLikesTarget * expectedRate / 1_000_000L;
            long expectedCarry = (long)totalLikesTarget * expectedRate % 1_000_000L;

            Assert.AreEqual(expectedTotalCash, total);
            Assert.AreEqual(closedForm, total);
            Assert.AreEqual(expectedFinalCarry, pending);
            Assert.AreEqual(expectedCarry, pending);
        }

        // Spec test 7: W5 — sub-dollar day credits nothing, carries everything.
        [Test]
        public void CreditDay_SubDollarDay_CreditsNothingAndCarriesEverything()
        {
            EconomyConfig eco = Eco();
            int pending = 0;

            long cash = EconomyMath.CreditDay(16, 100, ref pending, eco);

            Assert.AreEqual(0, cash);
            Assert.AreEqual(995120, pending);
        }

        // Spec test 8: zero likes is an exact no-op.
        [Test]
        public void CreditDay_ZeroLikes_IsExactNoOp()
        {
            EconomyConfig eco = Eco();
            int pending = 123456;

            long cash = EconomyMath.CreditDay(0, 100, ref pending, eco);

            Assert.AreEqual(0, cash);
            Assert.AreEqual(123456, pending);
        }
    }
}
