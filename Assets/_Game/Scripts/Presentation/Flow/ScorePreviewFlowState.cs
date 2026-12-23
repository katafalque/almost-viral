using Game.Presentation.ViewModels;
using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>
    /// Final creation-flow screen (SPEC-content-scores.md §7, SPEC-content-creation.md
    /// §10): 5 pips + burnout strike-through + hype chance, then Post -&gt;
    /// Facade.TryPublishPost(plan). The ScorePreviewViewModel arrives fully baked from
    /// PolishFlowState -- burnout k, the trend, and the hype chance are all frozen the
    /// instant Polish commits (the clock stays paused for the rest of the modal, so
    /// none of them can move again before the Post tap), so no live re-subscription
    /// is needed here (unlike the retired ScorePreviewFlowState, which recomputed the
    /// trend live because the pre-Spec-C flow never paused the clock).
    /// </summary>
    public sealed class ScorePreviewFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;
        private readonly ScorePreviewViewModel _vm;

        public ScorePreviewFlowState(UIRootController ctrl, ScorePreviewViewModel vm)
        {
            _ctrl = ctrl;
            _vm = vm;
        }

        public void Enter()
        {
            _ctrl.ScorePreviewView.Bind(_vm);
            _ctrl.ShowScreen(ScreenKind.ScorePreview);
        }

        public void Exit()
        {
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
