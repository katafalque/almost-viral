namespace Game.Core.Creation
{
    /// <summary>SPEC-economy-costs.md §5.2: deterministic, cumulative-permille outcome
    /// selection, no allocation.</summary>
    public static class BudgetOutcome
    {
        /// <summary>u in [0,1). Pinned: u &lt; cumulative permille fraction selects that
        /// outcome; falls through to the last index while Sum(OutcomePermille) == 1000
        /// (belt-and-braces -- unreachable in normal operation).</summary>
        public static int Select(double u, BudgetTierDef tier)
        {
            double scaled = u * 1000.0;
            int cum = 0;
            int[] permille = tier.OutcomePermille;
            for (int i = 0; i < permille.Length; i++)
            {
                cum += permille[i];
                if (scaled < cum) return i;
            }
            return permille.Length - 1;
        }

        public static int ReachPercent(BudgetTierDef tier, int outcomeIndex) => tier.OutcomeReachPercent[outcomeIndex];
    }
}
