using Game.Core;
using Game.Core.Creation;
using Game.Core.Scoring;
using Game.Data;
using Game.Presentation.ViewModels;
using Game.Presentation.Views;
using UnityEngine;

namespace Game.Presentation.Flow
{
    /// <summary>
    /// Stage 3 of the 3-stage creation flow (SPEC-content-creation.md §3/§10): 2 drawn
    /// opportunity cards + "Ship it as is". Picking a card commits the stage directly
    /// (no separate commit button, matching CreationSession.Commit()'s own
    /// TryChooseCard-then-CommitCreationStage contract) and bakes the final
    /// ScorePreviewViewModel here -- burnout k and the trend are both frozen the
    /// instant this commits (the clock is paused for the rest of the modal, so
    /// neither can move again before the Post tap).
    /// </summary>
    public sealed class PolishFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;
        private CreationSession _session;

        public PolishFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _session = _ctrl.Facade.Creation;

            _ctrl.PolishView.Bind(PolishViewModel.Build(_session));
            _ctrl.PolishView.SetCostCaption(_ctrl.PolishStageCostCaption());
            _ctrl.PolishView.SetCostChip(CreationStageLabels.RunningCostLabel(_session.CurrentCost));
            _ctrl.ShowScreen(ScreenKind.Polish);

            _ctrl.PolishView.CardPicked += OnCardPicked;
            _ctrl.PolishView.BackClicked += OnBackClicked;
        }

        public void Exit()
        {
            _ctrl.PolishView.CardPicked -= OnCardPicked;
            _ctrl.PolishView.BackClicked -= OnBackClicked;
        }

        public void Tick(float deltaTime)
        {
        }

        private void OnCardPicked(int index)
        {
            if (!_session.TryChooseCard(index)) return;
            if (!_ctrl.Facade.CommitCreationStage()) return;

            _ctrl.PopClockChip();

            ScoreSet finalScores = _session.PreviewScores();
            FormatWeights weights = _ctrl.Facade.Formats.WeightsFor(_session.FormatId);
            int sRaw = ScoreWeighting.ScoreSum(finalScores, weights);
            int burnoutPermille = _ctrl.Facade.Pacing?.NextPostScorePermille ?? 1000;
            int sEffective = PacingService.ApplyBurnout(sRaw, burnoutPermille, _ctrl.Facade.DayCycle.MinEffectiveScoreSum);
            bool onTrend = _ctrl.Facade.Trends.IsTrending(_session.TopicId);
            int hypePermille = _ctrl.Facade.Mastery?.HypePermilleFor(sEffective, onTrend, _session.TopicId) ?? 0;
            int boostPercent = _ctrl.Facade.Events?.NextPostReachBonusPercent ?? 0;

            TopicSO topic = _ctrl.TopicAssetsById[_session.TopicId];
            // PLAN-economy-pacing-v2 Phase 4 item 2: captured HERE, before CancelCreation
            // disposes the session below -- the ScorePreview's Post button needs the
            // exact spend that was locked in.
            long finalCost = _session.CurrentCost;
            var vm = new ScorePreviewViewModel(topic.DisplayName, topic.Icon, finalScores, sRaw, sEffective,
                burnoutPermille, onTrend, boostPercent, hypePermille, finalCost);

            _ctrl.PendingPlan = _session.ToPlan();
            _ctrl.Facade.CancelCreation();

            _ctrl.Machine.ChangeState(new ScorePreviewFlowState(_ctrl, vm));
        }

        private void OnBackClicked() => _ctrl.CancelCreationAndReturn();
    }
}
