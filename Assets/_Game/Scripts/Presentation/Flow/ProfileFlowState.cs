using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>SPEC-ui-layout-v2.md §2.3/§9: Profile tab v1 — mirrors
    /// <see cref="ShopFlowState"/>'s bind-on-enter/unbind-on-exit pattern (per-visit
    /// view model, the <c>BuildShopViewModel</c> precedent).</summary>
    public sealed class ProfileFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;

        public ProfileFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _ctrl.ProfileView.Bind(_ctrl.BuildProfileViewModel());
            _ctrl.ShowScreen(ScreenKind.Profile);
        }

        public void Exit()
        {
            _ctrl.ProfileView.Unbind();
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
