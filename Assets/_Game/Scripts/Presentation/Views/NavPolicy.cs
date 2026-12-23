using System;

namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §2.1: pure static decision table for the app-shell's chrome
    /// visibility/interactivity, given the current <see cref="ScreenKind"/>/<see cref="ShellMode"/>
    /// and the active <see cref="AppTab"/>. No <c>UnityEngine</c> reference (ShopMotion/TitleMotion
    /// precedent) so it is directly EditMode-testable — <see cref="UIRootController"/> is the only
    /// caller, in <c>ShowScreen</c>.
    /// </summary>
    public static class NavPolicy
    {
        public static ShellMode ModeFor(ScreenKind kind)
        {
            switch (kind)
            {
                case ScreenKind.Title:
                case ScreenKind.Username:
                    return ShellMode.Title;
                case ScreenKind.Home:
                case ScreenKind.Feed:
                case ScreenKind.Shop:
                case ScreenKind.Profile:
                    return ShellMode.Tabs;
                case ScreenKind.TopicSelect:
                case ScreenKind.Creating:
                case ScreenKind.ScorePreview:
                case ScreenKind.Concept:
                case ScreenKind.Production:
                case ScreenKind.Polish:
                    return ShellMode.Modal;
                case ScreenKind.Sleep:
                    return ShellMode.Sleep;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        public static bool IsTabScreen(ScreenKind kind)
        {
            return kind == ScreenKind.Home || kind == ScreenKind.Feed
                || kind == ScreenKind.Shop || kind == ScreenKind.Profile;
        }

        /// <summary>Throws <see cref="ArgumentOutOfRangeException"/> for any non-tab kind
        /// (Title/TopicSelect/Creating/ScorePreview/Sleep) — callers must guard with
        /// <see cref="IsTabScreen"/> first.</summary>
        public static AppTab TabFor(ScreenKind kind)
        {
            switch (kind)
            {
                case ScreenKind.Home: return AppTab.Home;
                case ScreenKind.Feed: return AppTab.Feed;
                case ScreenKind.Shop: return AppTab.Shop;
                case ScreenKind.Profile: return AppTab.Profile;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "not a tab screen");
            }
        }

        public static ScreenKind ScreenFor(AppTab tab)
        {
            switch (tab)
            {
                case AppTab.Home: return ScreenKind.Home;
                case AppTab.Feed: return ScreenKind.Feed;
                case AppTab.Shop: return ScreenKind.Shop;
                case AppTab.Profile: return ScreenKind.Profile;
                default:
                    throw new ArgumentOutOfRangeException(nameof(tab), tab, null);
            }
        }

        public static bool IsTopBarVisible(ShellMode mode) => mode != ShellMode.Title;

        public static bool IsNavBarVisible(ShellMode mode) => mode == ShellMode.Tabs;

        public static bool AreTabsInteractive(ShellMode mode) => mode == ShellMode.Tabs;

        /// <summary>R6 (spec §1): pips are visible on Home while on the tab shell AND
        /// throughout Sleep (deliberate — Sleep IS the Home room; watching energy refill
        /// is the point of sleeping). Flag F2: a one-clause change to `mode == Tabs &&
        /// tab == Home` if the human instead meant literal Home-tab-only.
        /// PLAN-room-hud-v2 Phase 3: SUPERSEDED by <see cref="IsWalletDockVisible"/> —
        /// kept dead-but-green (RoomAnchors/F5 precedent) so NavPolicyTests stay
        /// untouched; no production caller remains.</summary>
        public static bool ArePipsVisible(ShellMode mode, AppTab tab)
        {
            return (mode == ShellMode.Tabs && tab == AppTab.Home) || mode == ShellMode.Sleep;
        }

        /// <summary>PLAN-room-hud-v2 Phase 3 item 2 / SPEC-economy-time.md §3.3: the
        /// bottom-left dock is visible on every screen where it matters — Home (tab
        /// shell), the whole create flow (Modal: Concept/Production/Polish/
        /// ScorePreview), and Sleep — and hidden on Feed/Shop/Profile/Title. Replaces
        /// <see cref="ArePipsVisible"/> as the single production rule (the plan text
        /// post-dates the older HOME-ONLY ruling). The dock itself now hosts the
        /// wallet-delta chip, not energy — the policy (body and truth table) is
        /// byte-identical, only the name changed.</summary>
        public static bool IsWalletDockVisible(ShellMode mode, AppTab tab)
        {
            return (mode == ShellMode.Tabs && tab == AppTab.Home)
                || mode == ShellMode.Modal
                || mode == ShellMode.Sleep;
        }

        public static bool AreShellChipsVisible(ShellMode mode, AppTab tab)
        {
            return mode == ShellMode.Tabs && tab == AppTab.Home;
        }

        public static bool IsRoomVisible(ShellMode mode, AppTab tab)
        {
            switch (mode)
            {
                case ShellMode.Title:
                    return false;
                case ShellMode.Modal:
                case ShellMode.Sleep:
                    return true;
                case ShellMode.Tabs:
                    return tab == AppTab.Home || tab == AppTab.Shop;
                default:
                    return false;
            }
        }
    }
}
