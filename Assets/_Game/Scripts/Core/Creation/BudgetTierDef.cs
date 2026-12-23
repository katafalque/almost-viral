using System;
using System.Collections.Generic;
using Game.Core.Scoring;

namespace Game.Core.Creation
{
    /// <summary>SPEC-economy-costs.md §2.2. A single production-budget tier (Scrappy/
    /// Standard/Premium). No Creativity/Freshness/Engagement field exists on this type
    /// by construction (§2.3) -- ToEffortModifiers() writes literal 0 into those
    /// indices. Budget grants no CategoryCapBonus and no StageTickReduction (caps and
    /// time are gear's domain, quality is money's).</summary>
    public sealed class BudgetTierDef
    {
        public readonly string Id;
        public readonly int Index;
        public readonly long Cost;
        public readonly int BonusPoints;
        public readonly double VisualsBaselineBonus;
        public readonly double ProductionBaselineBonus;

        /// <summary>Sums to 1000.</summary>
        public readonly int[] OutcomePermille;

        /// <summary>Same length as OutcomePermille; applied as (1 + pct/100) into the B
        /// (boost) multiplicand.</summary>
        public readonly int[] OutcomeReachPercent;

        /// <summary>Phase-3 flavor lookup slots -- same length as the outcome arrays.
        /// Never read by Core logic; carried so Data can author copy per outcome without
        /// a second parallel array living in Presentation.</summary>
        public readonly string[] OutcomeIds;

        public BudgetTierDef(string id, int index, long cost, int bonusPoints,
            double visualsBaselineBonus, double productionBaselineBonus,
            int[] outcomePermille, int[] outcomeReachPercent, string[] outcomeIds = null)
        {
            Id = id;
            Index = index;
            Cost = cost;
            BonusPoints = bonusPoints;
            VisualsBaselineBonus = visualsBaselineBonus;
            ProductionBaselineBonus = productionBaselineBonus;
            OutcomePermille = outcomePermille;
            OutcomeReachPercent = outcomeReachPercent;
            OutcomeIds = outcomeIds ?? Array.Empty<string>();
        }

        /// <summary>SPEC-economy-costs.md §2.4: BonusPoints, baselines {0,0,V,P,0}, caps
        /// all zero, reduction 0 -- the shape a designer cannot express Creativity/
        /// Freshness/Engagement/cap/time bonuses through.</summary>
        public EffortModifiers ToEffortModifiers()
        {
            var baseline = new double[5];
            baseline[(int)ScoreCategory.Visuals] = VisualsBaselineBonus;
            baseline[(int)ScoreCategory.Production] = ProductionBaselineBonus;
            return new EffortModifiers(BonusPoints, new int[5], baseline, 0);
        }
    }

    /// <summary>SPEC-economy-costs.md §2.2 / §4 (G1). Ordered by Index, contiguous
    /// 0..n-1. Throws at construction if the free-tier invariant (index 0, Cost == 0)
    /// does not hold -- the anti-softlock floor is enforced by the type, not by a
    /// designer's number.</summary>
    public sealed class BudgetTierCatalog
    {
        private readonly Dictionary<string, BudgetTierDef> _byId = new Dictionary<string, BudgetTierDef>();
        private readonly List<BudgetTierDef> _all;

        public BudgetTierCatalog(IEnumerable<BudgetTierDef> defs)
        {
            var ordered = new List<BudgetTierDef>(defs);
            ordered.Sort((a, b) => a.Index.CompareTo(b.Index));

            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].Index != i)
                {
                    throw new InvalidOperationException(
                        $"BudgetTierCatalog: tier indices must be contiguous 0..n-1 (found index {ordered[i].Index} at position {i}).");
                }
                _byId[ordered[i].Id] = ordered[i];
            }

            if (ordered.Count == 0 || ordered[0].Cost != 0)
            {
                throw new InvalidOperationException(
                    "BudgetTierCatalog: tier at index 0 must be the free floor (Cost == 0). G1 -- the anti-softlock invariant.");
            }

            _all = ordered;
        }

        public bool TryGet(string id, out BudgetTierDef def) => _byId.TryGetValue(id, out def);

        public BudgetTierDef Free => _all[0];

        public BudgetTierDef this[int index] => _all[index];

        public IReadOnlyList<BudgetTierDef> All => _all;

        /// <summary>The default used when a facade/session is constructed without a real
        /// BudgetTierCatalog -- a single free tier, exactly like the pre-Spec-A world
        /// (every consumer still resolves BudgetTier.Cost == 0, BonusPoints == 0).</summary>
        public static BudgetTierCatalog FreeOnly()
        {
            return new BudgetTierCatalog(new[]
            {
                new BudgetTierDef("budget_free_default", 0, 0, 0, 0.0, 0.0, new[] { 1000 }, new[] { 0 }),
            });
        }
    }
}
