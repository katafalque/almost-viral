using System;

namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-creation.md §4.3 / SPEC-content-gear.md §2. Additive adjustments to
    /// the creation effort budget and per-category scoring, aggregated from owned gear.
    /// Placeholder = None until Spec F (a later dispatch) fills GearService.CurrentEffortModifiers.
    /// </summary>
    public readonly struct EffortModifiers
    {
        public readonly int BonusPoints;

        /// <summary>Length 5, indexed by ScoreCategory. The Freshness entry MUST be 0.</summary>
        public readonly int[] CategoryCapBonus;

        /// <summary>Length 5, indexed by ScoreCategory. The Freshness entry MUST be 0
        /// (SPEC-money-gear.md §250: gear never touches Freshness).</summary>
        public readonly double[] CategoryBaselineBonus;

        /// <summary>SPEC-content-gear.md §2 (FLAG F2): 0..MaxStageTickReduction. Nothing
        /// consumes this yet -- Spec F wires the PC editing-speed mechanic.</summary>
        public readonly int StageTickReduction;

        public EffortModifiers(int bonusPoints, int[] categoryCapBonus, double[] categoryBaselineBonus, int stageTickReduction)
        {
            BonusPoints = bonusPoints;
            CategoryCapBonus = categoryCapBonus;
            CategoryBaselineBonus = categoryBaselineBonus;
            StageTickReduction = stageTickReduction;
        }

        public static readonly EffortModifiers None = new EffortModifiers(0, new int[5], new double[5], 0);

        /// <summary>SPEC-economy-costs.md §2.4: pure composition -- BonusPoints and both
        /// arrays sum; StageTickReduction takes the max (gear's own §2 rule), clamped to
        /// CreationTicks.MaxReduction.</summary>
        public EffortModifiers Plus(EffortModifiers other)
        {
            var capBonus = new int[5];
            var baselineBonus = new double[5];
            for (int i = 0; i < 5; i++)
            {
                capBonus[i] = CategoryCapBonus[i] + other.CategoryCapBonus[i];
                baselineBonus[i] = CategoryBaselineBonus[i] + other.CategoryBaselineBonus[i];
            }
            int reduction = Math.Max(StageTickReduction, other.StageTickReduction);
            if (reduction > CreationTicks.MaxReduction) reduction = CreationTicks.MaxReduction;
            return new EffortModifiers(BonusPoints + other.BonusPoints, capBonus, baselineBonus, reduction);
        }
    }
}
