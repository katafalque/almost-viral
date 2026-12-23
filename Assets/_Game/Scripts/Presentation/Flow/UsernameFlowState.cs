using Game.Core;
using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>
    /// SPEC-content-identity.md §6: first-run handle screen. Shown after the title's
    /// New Game tap (and after the erase-confirm dialog when a save existed, which
    /// TitleMenuModel already resolves before NewGameRequested ever fires) — before
    /// any facade exists. Confirm/Skip both hand off to
    /// <c>GameBootstrap.StartNewGame(username)</c>, which is what actually starts the
    /// session (SessionStarted -&gt; UIRootController.EnterGameplay -&gt;
    /// Machine.ChangeState(HomeFlowState), which Exits this state cleanly).
    /// </summary>
    public sealed class UsernameFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;

        public UsernameFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _ctrl.UsernameView.Configure(_ctrl.IdentityConfigCore);
            _ctrl.UsernameView.EnterFirstRunMode();
            _ctrl.ShowScreen(ScreenKind.Username);

            _ctrl.UsernameView.Confirmed += OnConfirmed;
            _ctrl.UsernameView.SkippedOrCancelled += OnSkipped;
        }

        public void Exit()
        {
            _ctrl.UsernameView.Confirmed -= OnConfirmed;
            _ctrl.UsernameView.SkippedOrCancelled -= OnSkipped;
        }

        public void Tick(float deltaTime)
        {
        }

        private void OnConfirmed(string username) => _ctrl.CompleteFirstRun(username);
        private void OnSkipped() => _ctrl.CompleteFirstRun(GameState.DefaultUsername);
    }
}
