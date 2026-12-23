using System.Collections.Generic;
using System.Text;

namespace Game.Presentation.Util
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: the budget-tier selector's copy
    /// (SPEC-economy-costs.md §9 — "SCRAPPY · FREE / STANDARD · $25 · +1 pt, +polish /
    /// PREMIUM · $80 · +3 pts, ++polish, big swing"). Derived from the tier's own data
    /// (BonusPoints, Visuals/ProductionBaselineBonus) rather than hardcoded per tier
    /// name, so a future tuning pass can't silently drift the copy out of sync with the
    /// numbers — verified to reproduce the spec's exact 3 lines from the shipped
    /// Budget_Scrappy/Standard/Premium.asset values.</summary>
    public static class BudgetTierCopy
    {
        public static string DisplayName(string tierId)
        {
            switch (tierId)
            {
                case "budget_scrappy": return "SCRAPPY";
                case "budget_standard": return "STANDARD";
                case "budget_premium": return "PREMIUM";
                default: return tierId.ToUpperInvariant();
            }
        }

        public static string CostLabel(long cost) => cost <= 0 ? "FREE" : "$" + NumberFormatter.FormatCount(cost);

        /// <summary>"+N pt(s)" and a polish tier word from the combined Visuals+Production
        /// baseline bonus, comma-joined. Empty string for the free floor (no bonus at
        /// all) -- the caller omits the descriptor line entirely rather than print
        /// nothing between two commas.</summary>
        public static string WhatItBuys(int bonusPoints, double visualsBaselineBonus, double productionBaselineBonus)
        {
            var parts = new List<string>(2);
            if (bonusPoints > 0) parts.Add("+" + bonusPoints + (bonusPoints == 1 ? " pt" : " pts"));

            double polish = visualsBaselineBonus + productionBaselineBonus;
            if (polish >= 1.5) parts.Add("++polish, big swing");
            else if (polish > 0.0) parts.Add("+polish");

            return string.Join(", ", parts);
        }

        /// <summary>Full "SCRAPPY · FREE" / "STANDARD · $25 · +1 pt, +polish" line.</summary>
        public static string TierLine(string tierId, long cost, int bonusPoints, double visualsBaselineBonus, double productionBaselineBonus)
        {
            var sb = new StringBuilder();
            sb.Append(DisplayName(tierId)).Append(" · ").Append(CostLabel(cost));
            string buys = WhatItBuys(bonusPoints, visualsBaselineBonus, productionBaselineBonus);
            if (!string.IsNullOrEmpty(buys)) sb.Append(" · ").Append(buys);
            return sb.ToString();
        }

        /// <summary>The Premium-only honest-odds readout ("15 % huge · 35 % good · 50 %
        /// meh") — SPEC-economy-costs.md §9: "the bet must be honest, never a mystery
        /// box." Positional words (best outcome first) rather than per-tier hardcoding,
        /// so it generalizes to any future 3-outcome tier with the same best-to-worst
        /// ordering (SPEC-economy-costs.md §6.4.2/§10 test 11's own ordering). Empty for
        /// any tier that isn't exactly 3 outcomes (Scrappy=1, Standard=2 -- no readout).</summary>
        public static string OddsReadout(int[] outcomePermille)
        {
            if (outcomePermille == null || outcomePermille.Length != 3) return "";
            string[] words = { "huge", "good", "meh" };
            return $"{outcomePermille[0] / 10} % {words[0]} · {outcomePermille[1] / 10} % {words[1]} · {outcomePermille[2] / 10} % {words[2]}";
        }
    }
}
