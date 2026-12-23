using System.Collections.Generic;
using Game.Core.Creation;
using Game.Core.Scoring;
using Game.Presentation.ViewModels;
using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>
    /// Stage 2 of the 3-stage creation flow (SPEC-content-creation.md §3/§10):
    /// allocate the effort budget across the 4 allocatable categories while the
    /// character plays the creating animations. Replaces the retired
    /// CreatingFlowState's 2.5s auto-timer stopgap -- the player now drives every
    /// commit. Reads the live session off Facade.Creation directly (set by
    /// ConceptFlowState's BeginCreation()).
    /// </summary>
    public sealed class ProductionFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;
        private CreationSession _session;

        public ProductionFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _session = _ctrl.Facade.Creation;

            _ctrl.ProductionView.Bind(ProductionViewModel.Build(_session), _ctrl.LockIcon);
            _ctrl.ProductionView.SetCommitLabel(_ctrl.StageCostLabel(1));

            // PLAN-economy-pacing-v2 Phase 4 item 2: the budget-tier selector + running
            // cost chip. Tiers come from the catalog asset (the full list); selection/
            // affordability/cost come from the live session.
            if (_ctrl.Bootstrap.BudgetTierCatalogAsset != null)
            {
                _ctrl.ProductionView.BuildBudgetTiers(_ctrl.Bootstrap.BudgetTierCatalogAsset.Tiers);
            }
            RefreshBudgetTiers();

            _ctrl.ShowScreen(ScreenKind.Production);

            _ctrl.ProductionView.AllocateClicked += OnAllocateClicked;
            _ctrl.ProductionView.CommitClicked += OnCommitClicked;
            _ctrl.ProductionView.BackClicked += OnBackClicked;
            _ctrl.ProductionView.BudgetTierClicked += OnBudgetTierClicked;
            _session.ScoresChanged += OnScoresChanged;
            _session.BudgetChanged += OnBudgetChanged;
        }

        public void Exit()
        {
            _ctrl.ProductionView.AllocateClicked -= OnAllocateClicked;
            _ctrl.ProductionView.CommitClicked -= OnCommitClicked;
            _ctrl.ProductionView.BackClicked -= OnBackClicked;
            _ctrl.ProductionView.BudgetTierClicked -= OnBudgetTierClicked;
            _session.ScoresChanged -= OnScoresChanged;
            _session.BudgetChanged -= OnBudgetChanged;
        }

        public void Tick(float deltaTime)
        {
        }

        private void OnAllocateClicked(ScoreCategory category, int delta)
        {
            _session.TryAllocate(category, delta);
        }

        private void OnScoresChanged()
        {
            _ctrl.ProductionView.Refresh(ProductionViewModel.Build(_session));
        }

        private void OnBudgetTierClicked(string tierId) => _session.TrySetBudgetTier(tierId);

        private void OnBudgetChanged(BudgetTierDef tier, long cost) => RefreshBudgetTiers();

        /// <summary>SPEC-economy-costs.md §9: unaffordable tiers dim, never hide.
        /// Affordability is format.BaseCostCash + tier.Cost &lt;= Wallet.Cash -- the same
        /// arithmetic TrySetBudgetTier itself gates on, recomputed per tier from the
        /// catalog asset since CreationSession doesn't expose the full list.</summary>
        private void RefreshBudgetTiers()
        {
            _ctrl.ProductionView.SetCostChip(Views.CreationStageLabels.RunningCostLabel(_session.CurrentCost));

            if (_ctrl.Bootstrap.BudgetTierCatalogAsset == null) return;

            long cash = _ctrl.Facade.Wallet.Cash;
            long baseCost = _session.CurrentCost - _session.BudgetTier.Cost; // format.BaseCostCash, isolated
            var affordable = new HashSet<string>();
            foreach (Data.BudgetTierSO tier in _ctrl.Bootstrap.BudgetTierCatalogAsset.Tiers)
            {
                if (tier != null && baseCost + tier.Cost <= cash) affordable.Add(tier.Id);
            }

            _ctrl.ProductionView.RefreshBudgetTiers(_session.BudgetTier.Id, affordable);
        }

        private void OnCommitClicked()
        {
            if (!_ctrl.Facade.CommitCreationStage()) return;

            _ctrl.PopClockChip();
            _ctrl.Machine.ChangeState(new PolishFlowState(_ctrl));
        }

        private void OnBackClicked() => _ctrl.CancelCreationAndReturn();
    }
}
