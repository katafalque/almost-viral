using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>One chip in the Concept screen's 5-format row (SPEC-content-creation.md §10).</summary>
    public sealed class ConceptFormatVM
    {
        public string FormatId { get; }
        public string DisplayName { get; }
        public Sprite Icon { get; }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2 / SPEC-economy-costs.md §9:
        /// FormatSO.BaseCostCash, shown on the chip ("FREE" for Vlog, "$18" for
        /// Tutorial).</summary>
        public long BaseCostCash { get; }

        /// <summary>BaseCostCash &lt;= the wallet balance at the moment the Concept
        /// screen was entered (cash cannot move mid-session -- creation blocks every
        /// other cash-spending action, SPEC-economy-costs.md §3 guard 2). Unaffordable
        /// chips are dimmed with the price still legible, never hidden (§9).</summary>
        public bool IsAffordable { get; }

        public ConceptFormatVM(string formatId, string displayName, Sprite icon, long baseCostCash, bool isAffordable)
        {
            FormatId = formatId;
            DisplayName = displayName;
            Icon = icon;
            BaseCostCash = baseCostCash;
            IsAffordable = isAffordable;
        }
    }
}
