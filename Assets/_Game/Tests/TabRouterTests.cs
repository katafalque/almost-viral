using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-ui-layout-v2.md §10.1 TabRouterTests.
    public class TabRouterTests
    {
        [Test]
        public void NewRouter_StartsOnHome_NotInModal()
        {
            var router = new TabRouter();
            Assert.AreEqual(AppTab.Home, router.Current);
            Assert.IsFalse(router.IsInModal);
        }

        [Test]
        public void TrySwitch_InTabsMode_Succeeds()
        {
            var router = new TabRouter();
            bool result = router.TrySwitch(AppTab.Feed, ShellMode.Tabs);
            Assert.IsTrue(result);
            Assert.AreEqual(AppTab.Feed, router.Current);
        }

        [Test]
        public void TrySwitch_InModalMode_Fails()
        {
            var router = new TabRouter();
            bool result = router.TrySwitch(AppTab.Feed, ShellMode.Modal);
            Assert.IsFalse(result);
            Assert.AreEqual(AppTab.Home, router.Current);
        }

        [Test]
        public void TrySwitch_InSleepOrTitleMode_Fails()
        {
            var router = new TabRouter();
            Assert.IsFalse(router.TrySwitch(AppTab.Feed, ShellMode.Sleep));
            Assert.IsFalse(router.TrySwitch(AppTab.Feed, ShellMode.Title));
        }

        [Test]
        public void TrySwitch_SameTab_IsNoOp()
        {
            var router = new TabRouter();
            Assert.IsFalse(router.TrySwitch(AppTab.Home, ShellMode.Tabs));
        }

        [Test]
        public void BeginModal_EndModal_RoundTripsFromNonHomeTab()
        {
            var router = new TabRouter();
            router.TrySwitch(AppTab.Feed, ShellMode.Tabs);

            router.BeginModal();
            Assert.AreEqual(AppTab.Feed, router.Current);
            Assert.IsTrue(router.IsInModal);

            AppTab returned = router.EndModal();
            Assert.AreEqual(AppTab.Feed, returned);
            Assert.IsFalse(router.IsInModal);
        }

        [Test]
        public void EndModal_WithoutBeginModal_ReturnsHome()
        {
            var router = new TabRouter();
            Assert.AreEqual(AppTab.Home, router.EndModal());
        }

        [Test]
        public void BeginModal_TwiceThenEndModal_ReturnsFirstRecordedTab()
        {
            var router = new TabRouter();
            router.TrySwitch(AppTab.Shop, ShellMode.Tabs);
            router.BeginModal(); // records Shop

            router.SetCurrent(AppTab.Profile); // simulate drift while "in modal" (shouldn't happen in practice)
            router.BeginModal(); // no-op, already in modal

            Assert.AreEqual(AppTab.Shop, router.EndModal());
        }
    }
}
