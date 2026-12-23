namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §4: the guardrail, enforced in code -- bills never
    /// exceed what hustles alone can cover.</summary>
    public static class BillCoverage
    {
        /// <summary>max over UNLIMITED hustles h of (floor(creationTicksPerDay / h.Ticks)
        /// * h.Pay) * 7. Finite-stock hustles (sell-stuff) are excluded -- they cannot be
        /// a sustainable coverage source, so excluding them biases the guardrail
        /// conservative. creationTicksPerDay is read from dayCycle.CreationStageTicks
        /// (data-driven, not the literal "3" the spec's prose uses).</summary>
        public static long WeeklyCeilingFromCreationHours(HustleCatalog hustles, DayCycleConfig dayCycle)
        {
            int creationTicksPerDay = 0;
            foreach (int t in dayCycle.CreationStageTicks) creationTicksPerDay += t;

            long best = 0;
            foreach (HustleDef def in hustles.All)
            {
                if (def.MaxUses > 0) continue; // finite hustles excluded
                if (def.Ticks <= 0) continue;

                int timesPerDay = creationTicksPerDay / def.Ticks;
                long perDay = (long)timesPerDay * def.Pay;
                if (perDay > best) best = perDay;
            }
            return best * 7;
        }

        /// <summary>true when the largest bill tier, inflated by CoverageMarginPermille,
        /// still fits under the weekly ceiling.</summary>
        public static bool IsCovered(BillConfig cfg, HustleCatalog hustles, DayCycleConfig dayCycle)
        {
            long ceiling = WeeklyCeilingFromCreationHours(hustles, dayCycle);
            long maxTier = 0;
            foreach (BillTier t in cfg.Tiers)
            {
                if (t.Amount > maxTier) maxTier = t.Amount;
            }
            return maxTier * cfg.CoverageMarginPermille <= ceiling * 1000L;
        }
    }
}
