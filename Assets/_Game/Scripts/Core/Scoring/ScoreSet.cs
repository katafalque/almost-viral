using System;

namespace Game.Core.Scoring
{
    /// <summary>
    /// SPEC-content-scores.md §4. All five categories, each clamped 1..10. Never fed
    /// directly to LikeCurve — ScoreWeighting.ScoreSum collapses this into the unchanged
    /// 3..30 domain via per-format weights.
    /// </summary>
    public readonly struct ScoreSet
    {
        public readonly int Creativity;
        public readonly int Freshness;
        public readonly int Visuals;
        public readonly int Production;
        public readonly int Engagement;

        public ScoreSet(int creativity, int freshness, int visuals, int production, int engagement)
        {
            Creativity = creativity;
            Freshness = freshness;
            Visuals = visuals;
            Production = production;
            Engagement = engagement;
        }

        public int this[ScoreCategory category]
        {
            get
            {
                switch (category)
                {
                    case ScoreCategory.Creativity: return Creativity;
                    case ScoreCategory.Freshness: return Freshness;
                    case ScoreCategory.Visuals: return Visuals;
                    case ScoreCategory.Production: return Production;
                    case ScoreCategory.Engagement: return Engagement;
                    default: throw new ArgumentOutOfRangeException(nameof(category), category, null);
                }
            }
        }

        /// <summary>5..50 — DISPLAY/telemetry only, never fed to LikeCurve.</summary>
        public int RawSum => Creativity + Freshness + Visuals + Production + Engagement;

        /// <summary>
        /// SPEC-content-scores.md §5: a legacy (3-category) post gets Production ==
        /// Engagement == RoundHalfAway((C+F+V)/3.0) — the post's own mean craft level.
        /// Provably sum-preserving under Balanced weights (§5 proof; test 7 brute-forces
        /// all 1000 triples).
        /// </summary>
        public static ScoreSet FromLegacy(ScoreTriple t)
        {
            int mean = (int)MathUtil.RoundHalfAway((t.Creativity + t.Freshness + t.Visuals) / 3.0);
            return new ScoreSet(t.Creativity, t.Freshness, t.Visuals, mean, mean);
        }
    }
}
