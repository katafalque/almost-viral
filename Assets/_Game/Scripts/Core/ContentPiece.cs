namespace Game.Core
{
    /// <summary>
    /// Mutable runtime model for a single published post. DailyLikes/TickLikes are
    /// computed once at publish time and never touched again — fully deterministic,
    /// no per-tick RNG.
    /// </summary>
    public sealed class ContentPiece
    {
        public int PostIndex;
        public string TopicId;
        public int Creativity;
        public int Freshness;
        public int Visuals;
        public int ScoreSum;
        public double RngFactor;
        public int PublishTickAbsolute;
        public int TotalLikesTarget;
        public int[] DailyLikes;
        public int[] TickLikes;
        public int LikesSoFar;
        public int FollowersGained;
        public double PendingFollowerFraction;
        public long CashEarned;

        /// <summary>Sub-cent carry, 0..999,999 micro-dollars. Genuine state — saved.</summary>
        public int PendingCashMicros;

        /// <summary>Locked at publish (SPEC-trends.md §1.6). Never re-evaluated.</summary>
        public bool WasOnTrend;

        /// <summary>Likes attributable to the trend: TotalLikesTarget - ComputeTotal(m,r,x,1.0).
        /// >= 0; 0 when off-trend. Stored, not derived — the reach at publish depends on the
        /// follower count at publish time, which is deliberately not saved.</summary>
        public int TrendBonusLikes;

        public int DaysCompleted;

        /// <summary>Locked at publish (SPEC-events.md §3.3). 0 == no event boost.
        /// Attribution only.</summary>
        public int BoostBonusPercent;

        /// <summary>SPEC-content-pacing.md §4/§6: the burnout tax applied at publish
        /// (1000 == fresh, no penalty). Stamped after the ScoreSum it produced;
        /// Creativity/Freshness/Visuals stay RAW regardless. Saved after
        /// "boostBonusPercent", TryGet-defaulted to 1000 on read.</summary>
        public int BurnoutPermille = 1000;

        /// <summary>SPEC-content-scores.md §2/§5: the two new categories, both clamped
        /// 1..10, stored RAW (burnout only ever touches ScoreSum). A legacy (3-category)
        /// post mean-fills both at migration/read time. Saved after "burnoutPermille".
        /// Defaults to 1 (the domain floor, not 0) so a ContentPiece built directly in
        /// code without setting these -- e.g. an older test fixture -- round-trips
        /// through save/load without tripping the S24 out-of-range repair.</summary>
        public int Production = 1;
        public int Engagement = 1;

        /// <summary>SPEC-content-creation.md §8: "" == no format chosen (every legacy
        /// post) -&gt; FormatCatalog.WeightsFor falls back to Balanced. Saved after
        /// "engagement".</summary>
        public string FormatId = "";

        /// <summary>SPEC-content-creation.md §8: "" == no card (skip chosen, or a legacy
        /// post). Saved after "formatId".</summary>
        public string PolishCardId = "";

        /// <summary>SPEC-content-mastery.md §4.1: locked at publish, re-derivable from
        /// (seed, postIndex) -- offline catch-up never republishes. Saved after
        /// "polishCardId".</summary>
        public bool WasHyped;

        /// <summary>Likes attributable to hype: total - ComputeTotal(m,r,x,T,B,1.0). &gt;= 0;
        /// 0 when not hyped. Marginal attribution, not a partition (mirrors
        /// TrendBonusLikes). Saved after "wasHyped".</summary>
        public int HypeBonusLikes;

        /// <summary>SPEC-content-mastery.md §5: followers lost to audience-expectation
        /// churn on THIS post (attribution only; the deduction itself already applied to
        /// GameState.Followers). Saved after "hypeBonusLikes".</summary>
        public int OffSpecChurn;

        /// <summary>SPEC-economy-costs.md §7 (Spec A, inert this dispatch — the budget
        /// tier selector lands with Spec A). "" == the free tier / no format chosen.
        /// Saved after "offSpecChurn".</summary>
        public string BudgetTierId = "";

        /// <summary>-1 == "unknown / legacy" (no gamble resolved). Saved after
        /// "budgetTierId".</summary>
        public int BudgetOutcomeIndex = -1;

        /// <summary>SPEC-economy-income.md §5 (Spec B, inert this dispatch). Saved
        /// after "budgetOutcomeIndex", before "daysCompleted".</summary>
        public bool WasConsequenceWeek = false;

        public bool IsComplete => DaysCompleted >= 14;
    }
}
