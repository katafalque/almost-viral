using Game.Core.Scoring;

namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-creation.md §4.3. Frozen fixture via Default() (project policy F3) --
    /// this generation of specs ships no CreationConfig.asset override.
    /// </summary>
    public sealed class CreationConfig
    {
        public int BasePoints = 12;
        public int BaseCategoryCap = 6;

        /// <summary>SPEC-content-gear.md §3.1: EffortYield saturates at index 8, so any
        /// authored cap above this is dead data. Validated invariant, added now per the
        /// binding cross-spec amendment even though nothing yet authors a cap this high.</summary>
        public int MaxCategoryCap = 8;

        /// <summary>SPEC-content-gear.md §7: PC editing-speed mechanic ceiling -- the max
        /// number of creation stages (Production, Polish) that can be zeroed. Concept is
        /// never free (CreationTicks never touches index 0), so a value of 3 would clamp
        /// identically to 2 anyway; kept as its own named invariant per §2's stacking rule.</summary>
        public int MaxStageTickReduction = 2;

        /// <summary>Score at 0 points, before bias/gear/mastery/jitter.</summary>
        public double CategoryFloor = 1.0;

        /// <summary>Index = effort points spent (0..8); deltas 1.6/1.4/1.2/1.0/0.8/0.6/0.4/0.2
        /// -- diminishing returns as data, not a formula. Points above index 8 clamp to
        /// the last entry.</summary>
        public double[] EffortYield = { 0.0, 1.6, 3.0, 4.2, 5.2, 6.0, 6.6, 7.0, 7.2 };

        public double RngJitterSpan = 1.0;

        public int[] MasteryPointsByTier = { 0, 1, 2, 3 };
        public double[] MasteryScoreBonusByTier = { 0.0, 0.3, 0.7, 1.2 };

        /// <summary>Indexed by ScoreCategory. The Freshness entry is 0 -- locked, mastery
        /// never buys Freshness.</summary>
        public double[] MasteryCategoryWeight = { 1.0, 0.0, 0.5, 0.5, 1.0 };

        public int StrongAffinityPermille = 1150;
        public int NeutralAffinityPermille = 1000;
        public int WeakAffinityPermille = 850;

        public int CardsDrawn = 2;
        public int CardHistoryLength = 6;

        public static CreationConfig Default()
        {
            return new CreationConfig
            {
                BasePoints = 12,
                BaseCategoryCap = 6,
                MaxCategoryCap = 8,
                MaxStageTickReduction = 2,
                CategoryFloor = 1.0,
                EffortYield = new[] { 0.0, 1.6, 3.0, 4.2, 5.2, 6.0, 6.6, 7.0, 7.2 },
                RngJitterSpan = 1.0,
                MasteryPointsByTier = new[] { 0, 1, 2, 3 },
                MasteryScoreBonusByTier = new[] { 0.0, 0.3, 0.7, 1.2 },
                MasteryCategoryWeight = new[] { 1.0, 0.0, 0.5, 0.5, 1.0 },
                StrongAffinityPermille = 1150,
                NeutralAffinityPermille = 1000,
                WeakAffinityPermille = 850,
                CardsDrawn = 2,
                CardHistoryLength = 6,
            };
        }

        /// <summary>BasePoints + gear.BonusPoints + MasteryPointsByTier[tier] (12..21 stock..maxed).</summary>
        public int EffortBudget(int gearBonusPoints, int masteryTier)
        {
            return BasePoints + gearBonusPoints + MasteryPointsByTier[masteryTier];
        }

        /// <summary>0 for Freshness; otherwise min(MaxCategoryCap, BaseCategoryCap +
        /// gear.CategoryCapBonus[c]) (SPEC-content-gear.md §3.1 validated invariant).</summary>
        public int CapFor(ScoreCategory category, EffortModifiers gear)
        {
            if (category == ScoreCategory.Freshness) return 0;
            int cap = BaseCategoryCap + gear.CategoryCapBonus[(int)category];
            return cap < MaxCategoryCap ? cap : MaxCategoryCap;
        }
    }
}
