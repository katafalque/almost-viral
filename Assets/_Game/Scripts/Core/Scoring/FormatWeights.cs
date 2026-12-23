namespace Game.Core.Scoring
{
    /// <summary>
    /// SPEC-content-scores.md §3/§4. Length-5 permille array, indexed by ScoreCategory,
    /// summing to 1000. Freshness's slot is always the locked ScoringConfig.FreshnessWeightPermille
    /// (250) -- authored formats only ever supply the other four (summing to 750).
    /// </summary>
    public readonly struct FormatWeights
    {
        public readonly int[] Permille;

        public FormatWeights(int[] permille)
        {
            Permille = permille;
        }

        /// <summary>The fallback for a post with no formatId (every legacy post) and for
        /// any unrecognized formatId (S9 inert-id semantics).</summary>
        public static readonly FormatWeights Balanced = new FormatWeights(new[] { 200, 200, 200, 200, 200 });

        /// <summary>Inserts the locked Freshness weight from cfg; the four authored
        /// weights must sum to 1000 - cfg.FreshnessWeightPermille (750 at the shipped 250).</summary>
        public static FormatWeights FromAuthored(int creativity, int visuals, int production, int engagement, ScoringConfig cfg)
        {
            var permille = new int[5];
            permille[(int)ScoreCategory.Creativity] = creativity;
            permille[(int)ScoreCategory.Freshness] = cfg.FreshnessWeightPermille;
            permille[(int)ScoreCategory.Visuals] = visuals;
            permille[(int)ScoreCategory.Production] = production;
            permille[(int)ScoreCategory.Engagement] = engagement;
            return new FormatWeights(permille);
        }
    }
}
