using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    public sealed class HomeFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;

        public HomeFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _ctrl.ShowScreen(ScreenKind.Home);

            // SPEC-events.md §8.4 call site (a) / SPEC-milestones.md §7.5: covers
            // publish->Home, shop/picker->Home, and cold boot (guarded internally
            // against a still-showing Welcome-back/milestone/event card).
            _ctrl.TryPresentPendingOverlay();
        }

        public void Exit()
        {
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
