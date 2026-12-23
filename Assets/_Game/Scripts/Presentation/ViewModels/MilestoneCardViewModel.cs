using Game.Core;
using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>SPEC-milestones.md §7.5: plain C# ViewModel, unit-testable without
    /// Play Mode. Icon is resolved by the caller (UIRootController.
    /// ResolveMilestoneVisuals) from the MilestoneCatalogSO by id — _cardIcon ??
    /// _decorSprite, since Game.Core.MilestoneDef cannot carry a Sprite.</summary>
    public sealed class MilestoneCardViewModel
    {
        public string MilestoneId { get; }
        public string Headline { get; }
        public string TitleRowText { get; }
        public string FlavorText { get; }
        public long CashBonus { get; }
        public Sprite Icon { get; }
        public bool HasDecor { get; }

        public MilestoneCardViewModel(MilestoneDef def, Sprite icon, bool hasDecor)
        {
            MilestoneId = def.Id;
            Headline = def.CardHeadline;
            TitleRowText = "New title: " + def.Title;
            FlavorText = def.FlavorText;
            CashBonus = def.CashBonus;
            Icon = icon;
            HasDecor = hasDecor;
        }
    }
}
