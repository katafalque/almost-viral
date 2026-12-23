using Game.Core.Scoring;

namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-creation.md §5/§6. PURE. No RNG inside -- jitter is drawn once (at
    /// session construction) and passed in, which is what makes the live preview during
    /// Production exact rather than an estimate, and publish-time recompute identical to
    /// the last preview (test C14).
    /// </summary>
    public static class CreationScoring
    {
        /// <summary>Four draws, pinned order Creativity, Visuals, Production, Engagement.</summary>
        public static double[] DrawJitter(ref DeterministicRng craftRng)
        {
            return new[] { craftRng.NextDouble(), craftRng.NextDouble(), craftRng.NextDouble(), craftRng.NextDouble() };
        }

        /// <summary>
        /// Term order is PINNED -- do not reassociate; the worked examples depend on it.
        /// raw_i = floor + yield*affinity + format.bias + gear.baseline + mastery.bonus*mastery.weight + jitter.
        /// Freshness comes from the unchanged ScoreGenerator.ComputeFreshness (zero RNG).
        /// Card deltas apply AFTER rounding/clamping and are re-clamped (Freshness delta
        /// is always 0 by construction of the card assets).
        /// </summary>
        public static ScoreSet Evaluate(
            CreationPlan plan,
            GameState state,
            CreationContext ctx,
            CreationConfig cfg,
            BalanceConfig bal,
            OpportunityCardDef chosenCard,
            double[] jitter)
        {
            int affinityPermille = TopicFormatAffinity.AffinityPermille(ctx.Topic, plan.FormatId, cfg);

            int creativity = ComputeCategory(ScoreCategory.Creativity, plan, affinityPermille, ctx, cfg, jitter[0]);
            int visuals = ComputeCategory(ScoreCategory.Visuals, plan, affinityPermille, ctx, cfg, jitter[1]);
            int production = ComputeCategory(ScoreCategory.Production, plan, affinityPermille, ctx, cfg, jitter[2]);
            int engagement = ComputeCategory(ScoreCategory.Engagement, plan, affinityPermille, ctx, cfg, jitter[3]);

            int freshness = ScoreGenerator.ComputeFreshness(state, ctx.Topic, bal);

            var scores = new ScoreSet(creativity, freshness, visuals, production, engagement);

            if (chosenCard != null)
            {
                scores = new ScoreSet(
                    Clamp1To10(scores.Creativity + chosenCard.CategoryDelta[(int)ScoreCategory.Creativity]),
                    Clamp1To10(scores.Freshness + chosenCard.CategoryDelta[(int)ScoreCategory.Freshness]),
                    Clamp1To10(scores.Visuals + chosenCard.CategoryDelta[(int)ScoreCategory.Visuals]),
                    Clamp1To10(scores.Production + chosenCard.CategoryDelta[(int)ScoreCategory.Production]),
                    Clamp1To10(scores.Engagement + chosenCard.CategoryDelta[(int)ScoreCategory.Engagement]));
            }

            return scores;
        }

        private static int ComputeCategory(ScoreCategory category, CreationPlan plan, int affinityPermille, CreationContext ctx, CreationConfig cfg, double jitterU)
        {
            int idx = (int)category;
            int points = plan.Points[idx];
            double yield = EffortYieldFor(points, cfg);

            double raw = cfg.CategoryFloor;
            raw += yield * (affinityPermille / 1000.0);
            raw += ctx.Format.CategoryBias[idx];
            raw += ctx.Gear.CategoryBaselineBonus[idx];
            raw += cfg.MasteryScoreBonusByTier[ctx.MasteryTier] * cfg.MasteryCategoryWeight[idx];
            raw += (jitterU - 0.5) * cfg.RngJitterSpan;

            return Clamp1To10((int)MathUtil.RoundHalfAway(raw));
        }

        private static double EffortYieldFor(int points, CreationConfig cfg)
        {
            int idx = points;
            if (idx < 0) idx = 0;
            if (idx >= cfg.EffortYield.Length) idx = cfg.EffortYield.Length - 1;
            return cfg.EffortYield[idx];
        }

        private static int Clamp1To10(int value)
        {
            if (value < 1) return 1;
            if (value > 10) return 10;
            return value;
        }
    }
}
