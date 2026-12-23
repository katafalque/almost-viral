using Game.Core.Creation;

namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-costs.md §3/§8: the total cash cost of a creation, format
    /// base cost plus the chosen budget tier's cost.</summary>
    public static class CreationCost
    {
        public static long For(FormatDef format, BudgetTierDef tier) => format.BaseCostCash + tier.Cost;

        /// <summary>SPEC-economy-costs.md §4 (G2): the cheapest reachable total across
        /// every format and every tier. MUST be 0 -- the anti-softlock floor. Pure,
        /// used both by DataValidationTests and by FormatCatalogSO.OnValidate.</summary>
        public static long CheapestTotal(FormatCatalog formats, BudgetTierCatalog tiers)
        {
            long cheapestFormat = long.MaxValue;
            foreach (FormatDef f in formats.All)
            {
                if (f.BaseCostCash < cheapestFormat) cheapestFormat = f.BaseCostCash;
            }
            if (formats.All.Count == 0) cheapestFormat = 0;

            long cheapestTier = long.MaxValue;
            foreach (BudgetTierDef t in tiers.All)
            {
                if (t.Cost < cheapestTier) cheapestTier = t.Cost;
            }
            if (tiers.All.Count == 0) cheapestTier = 0;

            return cheapestFormat + cheapestTier;
        }
    }
}
