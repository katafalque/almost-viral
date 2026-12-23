using System;
using System.Collections.Generic;
using Game.Core.Scoring;
using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Stage 2 of the 3-stage creation flow (SPEC-content-creation.md §10): 4
    /// pip-stepper rows (Creativity/Visuals/Production/Engagement) with per-category
    /// caps, a visibly LOCKED Freshness row (lock icon + topic-repeat reason), a
    /// budget meter, and the live EXACT 5-pip preview from CreationSession.
    /// PreviewScores(). Rebuilt wholesale on every allocation (ProductionViewModel.
    /// Build), same simplest-correct-thing precedent as the score-preview rows.
    /// </summary>
    public sealed class ProductionScreenView
    {
        private readonly VisualElement _root;
        private readonly Label _budgetLabel;
        private readonly VisualElement _budgetFill;
        private readonly VisualElement _rowsContainer;
        private readonly Button _commitButton;
        private readonly Label _commitLabel;
        private readonly Button _backButton;
        private readonly VisualElement _budgetTierRow;
        private readonly Label _costChipLabel;

        private readonly Dictionary<string, Button> _tierButtonsById = new Dictionary<string, Button>();

        private Sprite _lockIcon;

        public event Action<ScoreCategory, int> AllocateClicked;
        public event Action CommitClicked;
        public event Action BackClicked;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: SPEC-economy-costs.md §9's
        /// budget-tier selector.</summary>
        public event Action<string> BudgetTierClicked;

        public ProductionScreenView(VisualElement root)
        {
            _root = root;
            _budgetLabel = root.Q<Label>("budget-label");
            _budgetFill = root.Q<VisualElement>("budget-fill");
            _rowsContainer = root.Q<VisualElement>("production-rows");
            _commitButton = root.Q<Button>("commit-button");
            _commitLabel = root.Q<Label>("commit-label");
            _backButton = root.Q<Button>("back-button");
            _budgetTierRow = root.Q<VisualElement>("budget-tier-row");
            _costChipLabel = root.Q<Label>("stage-cost-label");

            _commitButton.clicked += () => CommitClicked?.Invoke();
            _backButton.clicked += () => BackClicked?.Invoke();
        }

        /// <summary>Builds the 3 budget-tier buttons once per Production entry (the
        /// ShopScreenView row-building precedent — per-item data cannot live in UXML).
        /// tiers come from GameBootstrap.BudgetTierCatalogAsset (CreationSession only
        /// exposes the currently-selected tier, not the full list).</summary>
        public void BuildBudgetTiers(IReadOnlyList<Game.Data.BudgetTierSO> tiers)
        {
            _budgetTierRow.Clear();
            _tierButtonsById.Clear();

            for (int i = 0; i < tiers.Count; i++)
            {
                Game.Data.BudgetTierSO tier = tiers[i];
                if (tier == null) continue;

                var btn = new Button();
                btn.AddToClassList("budget-tier-btn");
                if (i == tiers.Count - 1) btn.AddToClassList("budget-tier-btn--last");

                var nameLabel = new Label(BudgetTierCopy.DisplayName(tier.Id));
                nameLabel.AddToClassList("budget-tier-btn__name");
                nameLabel.pickingMode = PickingMode.Ignore;
                btn.Add(nameLabel);

                var costLabel = new Label(BudgetTierCopy.CostLabel(tier.Cost));
                costLabel.AddToClassList("budget-tier-btn__cost");
                costLabel.pickingMode = PickingMode.Ignore;
                btn.Add(costLabel);

                string buys = BudgetTierCopy.WhatItBuys(tier.BonusPoints, tier.VisualsBaselineBonus, tier.ProductionBaselineBonus);
                if (!string.IsNullOrEmpty(buys))
                {
                    var buysLabel = new Label(buys);
                    buysLabel.AddToClassList("budget-tier-btn__buys");
                    buysLabel.pickingMode = PickingMode.Ignore;
                    btn.Add(buysLabel);
                }

                string odds = BudgetTierCopy.OddsReadout(tier.OutcomePermille);
                if (!string.IsNullOrEmpty(odds))
                {
                    var oddsLabel = new Label(odds);
                    oddsLabel.AddToClassList("budget-tier-btn__odds");
                    oddsLabel.pickingMode = PickingMode.Ignore;
                    btn.Add(oddsLabel);
                }

                string tierId = tier.Id;
                btn.clicked += () => BudgetTierClicked?.Invoke(tierId);

                _tierButtonsById[tierId] = btn;
                _budgetTierRow.Add(btn);
            }
        }

        /// <summary>SPEC-economy-costs.md §9: unaffordable tiers are dimmed with the
        /// price still legible -- NEVER hidden. selectedTierId gets the highlight tint;
        /// affordableTierIds gates the dim. Called on entry and after every
        /// CreationSession.BudgetChanged (cash cannot change mid-session today, but this
        /// keeps the contract honest if that ever changes).</summary>
        public void RefreshBudgetTiers(string selectedTierId, HashSet<string> affordableTierIds)
        {
            foreach (KeyValuePair<string, Button> kv in _tierButtonsById)
            {
                kv.Value.EnableInClassList("budget-tier-btn--selected", kv.Key == selectedTierId);
                kv.Value.EnableInClassList("budget-tier-btn--unaffordable", !affordableTierIds.Contains(kv.Key));
            }
        }

        public void SetCostChip(string text) => _costChipLabel.text = text;

        public void Bind(ProductionViewModel vm, Sprite lockIcon)
        {
            _lockIcon = lockIcon;
            Refresh(vm);
        }

        public void Refresh(ProductionViewModel vm)
        {
            _budgetLabel.text = $"{vm.EffortSpent} / {vm.EffortBudget} pts";
            _budgetFill.style.width = Length.Percent(vm.EffortBudget > 0 ? vm.EffortSpent / (float)vm.EffortBudget * 100f : 0f);

            _rowsContainer.Clear();
            foreach (ProductionRowVM row in vm.Rows)
            {
                _rowsContainer.Add(row.IsLocked ? BuildLockedRow(row) : BuildAllocatableRow(row));
            }
        }

        private VisualElement BuildLockedRow(ProductionRowVM row)
        {
            var container = new VisualElement();
            container.AddToClassList("production-row");
            container.AddToClassList("production-row--locked");

            var header = new VisualElement();
            header.AddToClassList("production-row__header");
            header.pickingMode = PickingMode.Ignore;

            var left = new VisualElement { pickingMode = PickingMode.Ignore };
            left.style.flexDirection = FlexDirection.Row;
            left.style.alignItems = Align.Center;

            var lock1 = new VisualElement();
            lock1.AddToClassList("production-row__lock-icon");
            lock1.pickingMode = PickingMode.Ignore;
            if (_lockIcon != null) lock1.style.backgroundImage = new StyleBackground(_lockIcon);
            left.Add(lock1);

            var label = new Label(row.Label);
            label.AddToClassList("production-row__label");
            label.pickingMode = PickingMode.Ignore;
            left.Add(label);
            header.Add(left);

            var preview = new Label(CreationStageLabels.ProjectedScoreLabel(row.PreviewScore));
            preview.AddToClassList("production-row__preview");
            preview.pickingMode = PickingMode.Ignore;
            header.Add(preview);

            container.Add(header);

            var caption = new Label(row.LockedCaption);
            caption.AddToClassList("production-row__locked-caption");
            caption.pickingMode = PickingMode.Ignore;
            container.Add(caption);

            return container;
        }

        private VisualElement BuildAllocatableRow(ProductionRowVM row)
        {
            var container = new VisualElement();
            container.AddToClassList("production-row");

            var header = new VisualElement();
            header.AddToClassList("production-row__header");
            header.pickingMode = PickingMode.Ignore;

            var label = new Label(row.Label);
            label.AddToClassList("production-row__label");
            label.pickingMode = PickingMode.Ignore;
            header.Add(label);

            var preview = new Label(CreationStageLabels.ProjectedScoreLabel(row.PreviewScore));
            preview.AddToClassList("production-row__preview");
            preview.pickingMode = PickingMode.Ignore;
            header.Add(preview);

            container.Add(header);

            var stepper = new VisualElement();
            stepper.AddToClassList("production-row__stepper");

            ScoreCategory category = row.Category;

            var minusButton = new Button(() => AllocateClicked?.Invoke(category, -1));
            minusButton.AddToClassList("stepper-btn");
            var minusGlyph = new Label("-");
            minusGlyph.AddToClassList("stepper-btn__glyph");
            minusGlyph.pickingMode = PickingMode.Ignore;
            minusButton.Add(minusGlyph);
            stepper.Add(minusButton);

            // PLAN-room-hud-v2 Phase 4 item 1 number model: allocated points only
            // ("4 pts") — the cap reads from the fill bar, the projection from the
            // arrowed header label, both explained by the legend at the top.
            var pointsLabel = new Label(CreationStageLabels.PointsLabel(row.Points));
            pointsLabel.AddToClassList("production-row__points-label");
            stepper.Add(pointsLabel);

            var capTrack = new VisualElement();
            capTrack.AddToClassList("progress-track");
            capTrack.AddToClassList("production-row__cap-track");
            var capFill = new VisualElement();
            capFill.AddToClassList("progress-fill");
            capFill.style.width = Length.Percent(row.Cap > 0 ? row.Points / (float)row.Cap * 100f : 0f);
            capTrack.Add(capFill);
            stepper.Add(capTrack);

            var plusButton = new Button(() => AllocateClicked?.Invoke(category, 1));
            plusButton.AddToClassList("stepper-btn");
            var plusGlyph = new Label("+");
            plusGlyph.AddToClassList("stepper-btn__glyph");
            plusGlyph.pickingMode = PickingMode.Ignore;
            plusButton.Add(plusGlyph);
            stepper.Add(plusButton);

            container.Add(stepper);
            return container;
        }

        public void SetCommitLabel(string text) => _commitLabel.text = text;

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

#if UNITY_EDITOR
        public void DebugForceAllocate(ScoreCategory category, int delta) => AllocateClicked?.Invoke(category, delta);
        public void DebugForceCommit() => CommitClicked?.Invoke();
        public void DebugForceBack() => BackClicked?.Invoke();
        public void DebugForceBudgetTierClicked(string tierId) => BudgetTierClicked?.Invoke(tierId);
        public Rect DebugBudgetTierButtonWorldBound(string tierId) =>
            _tierButtonsById.TryGetValue(tierId, out Button b) ? b.worldBound : default;
#endif
    }
}
