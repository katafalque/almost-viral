using System;

namespace Game.Core
{
    /// <summary>Pure static functions for the like curve. See SPEC-first-playable.md §3.</summary>
    public static class LikeCurve
    {
        public static double QualityMultiplier(int scoreSum, BalanceConfig cfg)
        {
            return cfg.QualityFloor + cfg.QualityGain * scoreSum * scoreSum;
        }

        public static double Reach(int followers, float audienceScale, BalanceConfig cfg)
        {
            return followers * cfg.FollowerReachRate
                 + audienceScale * (cfg.DiscoveryFlat + cfg.DiscoveryCoefficient * Math.Sqrt(followers));
        }

        public static double RngFactor(double u5, BalanceConfig cfg)
        {
            return cfg.RngMin + cfg.RngSpan * u5;
        }

        public static int ComputeTotal(double qualityMultiplier, double reach, double rngFactor)
        {
            return ComputeTotal(qualityMultiplier, reach, rngFactor, 1.0);
        }

        /// <summary>
        /// SPEC-trends.md §2.1: a 4th multiplicand on the like total, left-to-right
        /// ((m*r)*x)*T. Multiplying by 1.0 is exact in IEEE-754, so the 3-arg overload
        /// forwarding here is bit-identical to this overload's own 1.0 case. Forwards to
        /// the 5-arg overload with boostMultiplier: 1.0 (SPEC-events.md §3.3) — same
        /// exact-1.0 guarantee, one level deeper.
        /// </summary>
        public static int ComputeTotal(double qualityMultiplier, double reach, double rngFactor, double trendMultiplier)
        {
            return ComputeTotal(qualityMultiplier, reach, rngFactor, trendMultiplier, 1.0);
        }

        /// <summary>
        /// SPEC-events.md §3.3: a 5th multiplicand on the like total — the event boost,
        /// left-to-right ((((m*r)*x)*T)*B). Multiplying by 1.0 is exact in IEEE-754, so
        /// every off-boost post is bit-identical to the pre-events build (test 19).
        /// Forwards to the 6-arg overload with hypeMultiplier: 1.0 (SPEC-content-mastery.md
        /// §4.1) -- same exact-1.0 guarantee, one level deeper.
        /// </summary>
        public static int ComputeTotal(double qualityMultiplier, double reach, double rngFactor, double trendMultiplier, double boostMultiplier)
        {
            return ComputeTotal(qualityMultiplier, reach, rngFactor, trendMultiplier, boostMultiplier, 1.0);
        }

        /// <summary>
        /// SPEC-content-mastery.md §4.1: a 6th multiplicand on the like total -- HYPE,
        /// left-to-right (((((m*r)*x)*T)*B)*H). Multiplying by 1.0 is exact in IEEE-754,
        /// so every non-hyped post is bit-identical to the pre-Spec-E build (test E10).
        /// </summary>
        public static int ComputeTotal(double qualityMultiplier, double reach, double rngFactor, double trendMultiplier, double boostMultiplier, double hypeMultiplier)
        {
            double raw = qualityMultiplier * reach * rngFactor * trendMultiplier * boostMultiplier * hypeMultiplier;
            int total = (int)MathUtil.RoundHalfAway(raw);
            return Math.Max(1, total);
        }

        /// <summary>Convenience overload chaining M/R/X/T for a single post.</summary>
        public static int ComputeTotal(int scoreSum, int followers, float audienceScale, double u5, BalanceConfig cfg)
        {
            double m = QualityMultiplier(scoreSum, cfg);
            double r = Reach(followers, audienceScale, cfg);
            double x = RngFactor(u5, cfg);
            return ComputeTotal(m, r, x);
        }

        /// <summary>Integer largest-remainder split of the post total across its lifetime days.</summary>
        public static int[] SplitDaily(int total, int[] curveWeightsPerMille)
        {
            return LargestRemainder.Split(total, curveWeightsPerMille);
        }

        /// <summary>
        /// Splits each day's integer total evenly across TicksPerGameDay ticks
        /// (equal weights, largest-remainder, ties -> lower tick index).
        /// </summary>
        public static int[] SplitTicks(int[] dailyLikes, int ticksPerGameDay)
        {
            int days = dailyLikes.Length;
            var tickLikes = new int[days * ticksPerGameDay];

            int baseWeight = 1000 / ticksPerGameDay;
            var equalWeights = new int[ticksPerGameDay];
            for (int i = 0; i < ticksPerGameDay; i++) equalWeights[i] = baseWeight;

            for (int d = 0; d < days; d++)
            {
                int[] ticksForDay = LargestRemainder.Split(dailyLikes[d], equalWeights);
                Array.Copy(ticksForDay, 0, tickLikes, d * ticksPerGameDay, ticksPerGameDay);
            }

            return tickLikes;
        }
    }
}
