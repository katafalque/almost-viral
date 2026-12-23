namespace Game.Core.Scoring
{
    /// <summary>
    /// SPEC-content-scores.md §3. The whole design decision: five categories collapse
    /// into the SAME 3..30 score sum LikeCurve already consumes, via a weighted average
    /// scaled by 3. Multiply-then-divide (3.0 * sumPermille, always &lt;= 30000, exact in
    /// IEEE-754 double) -- never accumulate per-category floats.
    /// </summary>
    public static class ScoreWeighting
    {
        /// <summary>1000..10000.</summary>
        public static int WeightedSumPermille(ScoreSet scores, FormatWeights weights)
        {
            int sum = 0;
            for (int i = 0; i < 5; i++)
            {
                sum += weights.Permille[i] * scores[(ScoreCategory)i];
            }
            return sum;
        }

        /// <summary>clamp(RoundHalfAway(3.0 * sumPermille / 1000.0), 3, 30).</summary>
        public static int ScoreSum(ScoreSet scores, FormatWeights weights)
        {
            int sumPermille = WeightedSumPermille(scores, weights);
            double raw = 3.0 * sumPermille / 1000.0;
            int rounded = (int)Game.Core.MathUtil.RoundHalfAway(raw);
            if (rounded < 3) rounded = 3;
            if (rounded > 30) rounded = 30;
            return rounded;
        }
    }
}
