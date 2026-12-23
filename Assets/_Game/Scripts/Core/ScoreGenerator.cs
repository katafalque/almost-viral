namespace Game.Core
{
    /// <summary>
    /// Stateless score generator. Creativity/Visuals are triangular draws around a
    /// baseline; Freshness is a deterministic topic-fatigue lookup that consumes no RNG.
    /// </summary>
    public static class ScoreGenerator
    {
        public static ScoreTriple Generate(
            GameState state,
            TopicDef topic,
            CreatorProfile profile,
            BalanceConfig cfg,
            ref DeterministicRng rng)
        {
            return Generate(state, topic, profile, cfg, ScoreModifiers.None, ref rng);
        }

        /// <summary>
        /// Gear-aware overload (SPEC-money-gear.md §4.4). RNG draw order is UNCHANGED:
        /// u1,u2 -> Creativity; u3,u4 -> Visuals; Freshness consumes none. Calling this
        /// with ScoreModifiers.None is bit-identical to the 5-arg overload — every saved
        /// seed stays valid.
        /// </summary>
        public static ScoreTriple Generate(
            GameState state,
            TopicDef topic,
            CreatorProfile profile,
            BalanceConfig cfg,
            ScoreModifiers mods,
            ref DeterministicRng rng)
        {
            // Fixed draw order — never reorder, it breaks every saved seed.
            double u1 = rng.NextDouble();
            double u2 = rng.NextDouble();
            double u3 = rng.NextDouble();
            double u4 = rng.NextDouble();

            double cBase = profile.CreativityBaseline + mods.CreativityBaselineBonus;
            double cVar = System.Math.Max(cfg.MinScoreVariance, profile.ScoreVariance + mods.CreativityVarianceDelta);
            int creativity = ComputeTriangularScore(u1, u2, cBase, cVar);

            double vBase = profile.VisualsBaseline + mods.VisualsBaselineBonus;
            double vVar = System.Math.Max(cfg.MinScoreVariance, profile.ScoreVariance + mods.VisualsVarianceDelta);
            int visuals = ComputeTriangularScore(u3, u4, vBase, vVar);

            int freshness = ComputeFreshness(state, topic, cfg);

            return new ScoreTriple(creativity, freshness, visuals);
        }

        /// <summary>
        /// tri = u_a + u_b - 1.0 (mode 0, symmetric); raw = baseline + variance * tri;
        /// score = clamp(round_half_away(raw), 1, 10). Exposed publicly since it is a
        /// pure formula independent of the RNG draw order used to feed it.
        /// </summary>
        public static int ComputeTriangularScore(double uA, double uB, double baseline, double variance)
        {
            double tri = uA + uB - 1.0;              // (-1, 1), mode 0, symmetric
            double raw = baseline + variance * tri;
            int score = (int)MathUtil.RoundHalfAway(raw);
            if (score < 1) score = 1;
            if (score > 10) score = 10;
            return score;
        }

        /// <summary>
        /// Reads state.RecentTopicIds (most-recent-first) as it stands BEFORE the new
        /// post is appended. Callers are responsible for inserting the new topic id
        /// into RecentTopicIds afterward and trimming to TopicHistoryLength.
        /// </summary>
        public static int ComputeFreshness(GameState state, TopicDef topic, BalanceConfig cfg)
        {
            int penaltyRaw = 0;
            var history = state.RecentTopicIds;
            int lagCount = cfg.FreshnessPenaltiesByLag.Length;

            for (int lag = 1; lag <= lagCount; lag++)
            {
                int idx = lag - 1;
                if (idx < history.Count && history[idx] == topic.Id)
                {
                    penaltyRaw += cfg.FreshnessPenaltiesByLag[idx];
                }
            }

            int penalty = (int)MathUtil.RoundHalfAway(penaltyRaw * topic.FreshnessResistance);
            int freshness = 10 - penalty;
            if (freshness < 1) freshness = 1;
            if (freshness > 10) freshness = 10;
            return freshness;
        }
    }
}
