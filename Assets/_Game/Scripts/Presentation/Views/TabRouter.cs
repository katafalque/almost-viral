namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §2.2: pure holder of "which tab is the player on" plus the
    /// modal-return tab. No <c>UnityEngine</c> reference. <see cref="UIRootController"/>
    /// is the only caller.
    /// </summary>
    public sealed class TabRouter
    {
        public AppTab Current { get; private set; } = AppTab.Home;
        public bool IsInModal { get; private set; }

        private AppTab _modalReturnTab = AppTab.Home;

        /// <summary>Returns false (and changes nothing) when <paramref name="mode"/> != Tabs
        /// or <paramref name="next"/> == <see cref="Current"/>.</summary>
        public bool TrySwitch(AppTab next, ShellMode mode)
        {
            if (mode != ShellMode.Tabs) return false;
            if (next == Current) return false;

            Current = next;
            return true;
        }

        /// <summary>Called when a Create-flow modal opens. Records <see cref="Current"/>;
        /// no-op if already in a modal (so a nested BeginModal — should one ever occur —
        /// cannot clobber the original return tab).</summary>
        public void BeginModal()
        {
            if (IsInModal) return;
            _modalReturnTab = Current;
            IsInModal = true;
        }

        /// <summary>Returns the tab recorded by <see cref="BeginModal"/> (<see cref="AppTab.Home"/>
        /// if none), clears <see cref="IsInModal"/>.</summary>
        public AppTab EndModal()
        {
            IsInModal = false;
            return _modalReturnTab;
        }

        /// <summary>Sets <see cref="Current"/> without any policy check — used by
        /// <c>UIRootController.ShowScreen</c> to keep the router in sync when a flow
        /// state is entered directly (e.g. Shop's own "Back to Home" scrim tap).</summary>
        public void SetCurrent(AppTab tab)
        {
            Current = tab;
        }
    }
}
