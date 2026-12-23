namespace Game.Core.Scoring
{
    /// <summary>
    /// SPEC-content-scores.md §4/§3.1. FreshnessWeightPermille is a locked constant, not
    /// designer data (protects the SPEC-trends.md crossover) -- it lives here so it has
    /// exactly one authoritative value, but nothing in this class enforces the lock;
    /// FormatWeights.FromAuthored is the only place that reads it into a format's weights.
    /// </summary>
    public sealed class ScoringConfig
    {
        public int FreshnessWeightPermille = 250;
        public int WeightScale = 1000;
        public int MinScoreSum = 3;
        public int MaxScoreSum = 30;
        public int MinCategoryWeightPermille = 100;
        public int MaxCategoryWeightPermille = 300;

        /// <summary>Frozen fixture (project policy F3) -- the shipped balance lives in
        /// ScoringConfig.asset only.</summary>
        public static ScoringConfig Default()
        {
            return new ScoringConfig
            {
                FreshnessWeightPermille = 250,
                WeightScale = 1000,
                MinScoreSum = 3,
                MaxScoreSum = 30,
                MinCategoryWeightPermille = 100,
                MaxCategoryWeightPermille = 300,
            };
        }
    }
}
