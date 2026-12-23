using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>SPEC-shop-room.md §2.2: scrim + bottom sheet overlay, the exact
    /// TopicSelect pattern. The sim clock keeps running while the shop is open (§2.4) —
    /// no pause plumbing here or anywhere in this state.</summary>
    public sealed class ShopFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;

        public ShopFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _ctrl.ShopView.Bind(_ctrl.BuildShopViewModel());
            // PLAN-economy-pacing-v2 Phase 4 item 6: the Bills section is subscribed for
            // the whole session (UIRootController.BindFacadeEvents), so it needs no
            // Bind/Unbind of its own -- just a fresh read on entry so "IN N DAYS" is
            // accurate even if no bill event has fired since the last visit.
            _ctrl.RefreshBillsSection();
            _ctrl.ShowScreen(ScreenKind.Shop);
        }

        public void Exit()
        {
            _ctrl.ShopView.Unbind();
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
