using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>SPEC-ui-layout-v2.md §2.3: Feed tab — the live post-cards feed, its own
    /// full-height screen now (formerly the lower half of Home). No binding of its own
    /// here: <see cref="Views.FeedScreenView"/> is bound once in
    /// <c>UIRootController.BuildViews</c> against the shared <see cref="Views.HomeViewModel"/>
    /// (which stays live across every tab, exactly like <see cref="AppShellView"/>'s own
    /// Bind).</summary>
    public sealed class FeedFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;

        public FeedFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter() => _ctrl.ShowScreen(ScreenKind.Feed);

        public void Exit()
        {
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
