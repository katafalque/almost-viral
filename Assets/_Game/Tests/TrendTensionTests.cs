using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Pure math -- no SimulationFacade, no RNG. See SPEC-trends.md §3/§4 W-T4.</summary>
    public class TrendTensionTests
    {
        private const int Creativity = 6;
        private const int Visuals = 6;
        private const int Followers = 100;
        private const double TrendMultiplier = 1.45;

        private static int ComputeLikes(int creativity, int freshness, int visuals, float audienceScale, double trendMultiplier, BalanceConfig cfg)
        {
            int scoreSum = creativity + freshness + visuals;
            double m = LikeCurve.QualityMultiplier(scoreSum, cfg);
            double r = LikeCurve.Reach(Followers, audienceScale, cfg);
            return LikeCurve.ComputeTotal(m, r, 1.0, trendMultiplier);
        }

        // Spec test 17: FreshnessTension_RideTwoBeatsRideThree_MatchesWorkedExample.
        // Synthetic topics all audienceScale=1.0/freshnessResistance=1.0, C=6, V=6, X=1.0,
        // F=100 fixed. Drives ScoreGenerator.ComputeFreshness from hand-built
        // RecentTopicIds per §4 W-T4.
        [Test]
        public void FreshnessTension_RideTwoBeatsRideThree_MatchesWorkedExample()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            var gaming = new TopicDef("gaming", 1.0f, 1.0f);
            var fitness = new TopicDef("fitness", 1.0f, 1.0f);

            // P1: gaming, history before publish = [cooking, fitness, gaming, cooking].
            var state = new GameState { RecentTopicIds = new List<string> { "cooking", "fitness", "gaming", "cooking" } };
            int freshP1 = ScoreGenerator.ComputeFreshness(state, gaming, cfg);
            Assert.AreEqual(8, freshP1);
            int likesP1 = ComputeLikes(Creativity, freshP1, Visuals, gaming.AudienceScale, TrendMultiplier, cfg);
            Assert.AreEqual(435, likesP1);

            // P2: gaming, history before publish = [gaming, cooking, fitness, gaming].
            state.RecentTopicIds = new List<string> { "gaming", "cooking", "fitness", "gaming" };
            int freshP2 = ScoreGenerator.ComputeFreshness(state, gaming, cfg);
            Assert.AreEqual(5, freshP2);
            int likesP2 = ComputeLikes(Creativity, freshP2, Visuals, gaming.AudienceScale, TrendMultiplier, cfg);
            Assert.AreEqual(338, likesP2);

            // P3a: gaming (ride 3), history before publish = [gaming, gaming, cooking, fitness].
            state.RecentTopicIds = new List<string> { "gaming", "gaming", "cooking", "fitness" };
            int freshP3a = ScoreGenerator.ComputeFreshness(state, gaming, cfg);
            Assert.AreEqual(3, freshP3a);
            int likesP3a = ComputeLikes(Creativity, freshP3a, Visuals, gaming.AudienceScale, TrendMultiplier, cfg);
            Assert.AreEqual(283, likesP3a);

            // P3b: fitness (rotate off the trend instead), same evaluation-time history.
            int freshP3b = ScoreGenerator.ComputeFreshness(state, fitness, cfg);
            Assert.AreEqual(9, freshP3b);
            int likesP3b = ComputeLikes(Creativity, freshP3b, Visuals, fitness.AudienceScale, 1.0, cfg);
            Assert.AreEqual(325, likesP3b);

            int rideThreeTotal = likesP1 + likesP2 + likesP3a;
            int rideTwoTotal = likesP1 + likesP2 + likesP3b;

            Assert.AreEqual(1056, rideThreeTotal);
            Assert.AreEqual(1098, rideTwoTotal);
            Assert.Greater(rideTwoTotal, rideThreeTotal);
        }

        // Spec test 18 (part 1): at Trend = 1.45, M(18)*1.45 beats every realistic
        // alternative (ride 2 wins) and M(15)*1.45 loses to every realistic alternative
        // (ride 3 loses), for every alternative M in {1.000, 1.082, 1.168}.
        [TestCase(1.000)]
        [TestCase(1.082)]
        [TestCase(1.168)]
        public void FreshnessTension_CrossoverIsAlwaysTheThirdRide(double alternativeM)
        {
            BalanceConfig cfg = BalanceConfig.Default();
            double mRide2 = LikeCurve.QualityMultiplier(18, cfg); // Freshness 6 -> S=18 -> 0.848
            double mRide3 = LikeCurve.QualityMultiplier(15, cfg); // Freshness 3 -> S=15 -> 0.650
            const double trend = 1.45;

            Assert.Greater(mRide2 * trend, alternativeM, "ride 2 (on-trend) should beat every realistic alternative.");
            Assert.Less(mRide3 * trend, alternativeM, "ride 3 (on-trend) should lose to every realistic alternative.");
        }

        // Spec test 18 (part 2): the crossover band endpoints, M(22)/M(18) and M(22)/M(15).
        // Spec prose gives these as "1.377…" / "1.796…" (ellipsis = not exact); asserted
        // here against the exact code-derived fraction rather than a truncated literal.
        // Discrepancy note: §3.3's own table prints "1.797" for the same ratio the §9
        // test-9 prose calls "1.796…" -- both are truncations/roundings of the same
        // irrational-looking repeating decimal (1.168/0.65 = 1.7969230769...); the
        // code-derived value below is authoritative.
        [Test]
        public void FreshnessTension_CrossoverBandEndpoints_MatchSpec()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            double mFresh = LikeCurve.QualityMultiplier(22, cfg); // Freshness 10 -> S=22 -> 1.168
            double mRide2 = LikeCurve.QualityMultiplier(18, cfg); // 0.848
            double mRide3 = LikeCurve.QualityMultiplier(15, cfg); // 0.650

            Assert.AreEqual(1.3773584905660377, mFresh / mRide2, 1e-9);
            Assert.AreEqual(1.7969230769230769, mFresh / mRide3, 1e-9);
        }
    }
}
