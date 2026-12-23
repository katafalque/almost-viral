using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>PLAN-room-hud-v2 Phase 3 item 2 / SPEC-economy-time.md §3.3: the
    /// bottom-left dock is visible on every screen where it matters — Home (tab
    /// shell), the whole create flow (Modal), and Sleep — and on nothing else.
    /// Renamed from IsEnergyDockVisible*; body and truth table byte-identical — the
    /// dock survives, only its resident (energy bar -&gt; wallet-delta chip) changed.</summary>
    public sealed class NavPolicyDockTests
    {
        [Test]
        public void IsWalletDockVisible_HomeTab_True()
        {
            Assert.IsTrue(NavPolicy.IsWalletDockVisible(ShellMode.Tabs, AppTab.Home));
        }

        [Test]
        public void IsWalletDockVisible_OtherTabs_False()
        {
            Assert.IsFalse(NavPolicy.IsWalletDockVisible(ShellMode.Tabs, AppTab.Feed));
            Assert.IsFalse(NavPolicy.IsWalletDockVisible(ShellMode.Tabs, AppTab.Shop));
            Assert.IsFalse(NavPolicy.IsWalletDockVisible(ShellMode.Tabs, AppTab.Profile));
        }

        [Test]
        public void IsWalletDockVisible_CreateFlowModal_True_RegardlessOfOriginTab()
        {
            Assert.IsTrue(NavPolicy.IsWalletDockVisible(ShellMode.Modal, AppTab.Home));
            Assert.IsTrue(NavPolicy.IsWalletDockVisible(ShellMode.Modal, AppTab.Feed));
            Assert.IsTrue(NavPolicy.IsWalletDockVisible(ShellMode.Modal, AppTab.Shop));
            Assert.IsTrue(NavPolicy.IsWalletDockVisible(ShellMode.Modal, AppTab.Profile));
        }

        [Test]
        public void IsWalletDockVisible_Sleep_True()
        {
            Assert.IsTrue(NavPolicy.IsWalletDockVisible(ShellMode.Sleep, AppTab.Home));
        }

        [Test]
        public void IsWalletDockVisible_Title_False()
        {
            Assert.IsFalse(NavPolicy.IsWalletDockVisible(ShellMode.Title, AppTab.Home));
        }
    }
}
