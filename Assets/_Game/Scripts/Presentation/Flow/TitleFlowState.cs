using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>Title screen flow state (SPEC-title-screen.md §7). No clock ticking, no
    /// facade — just shows the title screen; all title-specific logic lives in
    /// <see cref="TitleMenuModel"/> and <see cref="Views.TitleScreenView"/>.</summary>
    public sealed class TitleFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;

        public TitleFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _ctrl.ShowScreen(ScreenKind.Title);
        }

        public void Exit()
        {
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
