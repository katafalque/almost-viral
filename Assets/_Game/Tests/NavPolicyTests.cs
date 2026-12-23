using System;
using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-ui-layout-v2.md §10.1 NavPolicyTests.
    public class NavPolicyTests
    {
        [Test]
        public void ModeFor_MapsEveryScreenKind()
        {
            Assert.AreEqual(ShellMode.Title, NavPolicy.ModeFor(ScreenKind.Title));
            Assert.AreEqual(ShellMode.Tabs, NavPolicy.ModeFor(ScreenKind.Home));
            Assert.AreEqual(ShellMode.Tabs, NavPolicy.ModeFor(ScreenKind.Feed));
            Assert.AreEqual(ShellMode.Tabs, NavPolicy.ModeFor(ScreenKind.Shop));
            Assert.AreEqual(ShellMode.Tabs, NavPolicy.ModeFor(ScreenKind.Profile));
            Assert.AreEqual(ShellMode.Modal, NavPolicy.ModeFor(ScreenKind.TopicSelect));
            Assert.AreEqual(ShellMode.Modal, NavPolicy.ModeFor(ScreenKind.Creating));
            Assert.AreEqual(ShellMode.Modal, NavPolicy.ModeFor(ScreenKind.ScorePreview));
            Assert.AreEqual(ShellMode.Sleep, NavPolicy.ModeFor(ScreenKind.Sleep));
        }

        // SPEC-content-identity.md §5 item 4 (additive assertions only).
        [Test]
        public void ModeFor_Username_IsTitle()
        {
            Assert.AreEqual(ShellMode.Title, NavPolicy.ModeFor(ScreenKind.Username));
        }

        [Test]
        public void IsTabScreen_Username_IsFalse()
        {
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Username));
        }

        // SPEC-content-creation.md §10 (FLAG F-C10): Concept/Production/Polish are the
        // same modal mode TopicSelect uses today; not tab screens.
        [Test]
        public void ModeFor_ConceptProductionPolish_AreModal()
        {
            Assert.AreEqual(ShellMode.Modal, NavPolicy.ModeFor(ScreenKind.Concept));
            Assert.AreEqual(ShellMode.Modal, NavPolicy.ModeFor(ScreenKind.Production));
            Assert.AreEqual(ShellMode.Modal, NavPolicy.ModeFor(ScreenKind.Polish));
        }

        [Test]
        public void IsTabScreen_ConceptProductionPolish_AreFalse()
        {
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Concept));
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Production));
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Polish));
        }

        [Test]
        public void TabFor_Username_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NavPolicy.TabFor(ScreenKind.Username));
        }

        [Test]
        public void IsNavBarVisible_TabsOnly()
        {
            Assert.IsTrue(NavPolicy.IsNavBarVisible(ShellMode.Tabs));
            Assert.IsFalse(NavPolicy.IsNavBarVisible(ShellMode.Title));
            Assert.IsFalse(NavPolicy.IsNavBarVisible(ShellMode.Modal));
            Assert.IsFalse(NavPolicy.IsNavBarVisible(ShellMode.Sleep));
        }

        [Test]
        public void ArePipsVisible_HomeTabsOrSleep()
        {
            Assert.IsTrue(NavPolicy.ArePipsVisible(ShellMode.Tabs, AppTab.Home));
            Assert.IsFalse(NavPolicy.ArePipsVisible(ShellMode.Tabs, AppTab.Feed));
            Assert.IsFalse(NavPolicy.ArePipsVisible(ShellMode.Tabs, AppTab.Shop));
            Assert.IsFalse(NavPolicy.ArePipsVisible(ShellMode.Tabs, AppTab.Profile));
            Assert.IsFalse(NavPolicy.ArePipsVisible(ShellMode.Modal, AppTab.Home));
            Assert.IsFalse(NavPolicy.ArePipsVisible(ShellMode.Title, AppTab.Home));
            Assert.IsTrue(NavPolicy.ArePipsVisible(ShellMode.Sleep, AppTab.Home));
        }

        [Test]
        public void AreShellChipsVisible_HomeTabsOnly()
        {
            Assert.IsTrue(NavPolicy.AreShellChipsVisible(ShellMode.Tabs, AppTab.Home));

            foreach (ShellMode mode in (ShellMode[])Enum.GetValues(typeof(ShellMode)))
            {
                foreach (AppTab tab in (AppTab[])Enum.GetValues(typeof(AppTab)))
                {
                    if (mode == ShellMode.Tabs && tab == AppTab.Home) continue;
                    Assert.IsFalse(NavPolicy.AreShellChipsVisible(mode, tab), $"{mode}/{tab} should be false");
                }
            }

            // Explicit per spec: Sleep,Home must be false (only pips get the Sleep exception).
            Assert.IsFalse(NavPolicy.AreShellChipsVisible(ShellMode.Sleep, AppTab.Home));
        }

        [Test]
        public void IsTopBarVisible_EverythingButTitle()
        {
            Assert.IsFalse(NavPolicy.IsTopBarVisible(ShellMode.Title));
            Assert.IsTrue(NavPolicy.IsTopBarVisible(ShellMode.Tabs));
            Assert.IsTrue(NavPolicy.IsTopBarVisible(ShellMode.Modal));
            Assert.IsTrue(NavPolicy.IsTopBarVisible(ShellMode.Sleep));
        }

        [Test]
        public void IsRoomVisible_WorkedCases()
        {
            Assert.IsTrue(NavPolicy.IsRoomVisible(ShellMode.Tabs, AppTab.Home));
            Assert.IsTrue(NavPolicy.IsRoomVisible(ShellMode.Tabs, AppTab.Shop));
            Assert.IsFalse(NavPolicy.IsRoomVisible(ShellMode.Tabs, AppTab.Feed));
            Assert.IsFalse(NavPolicy.IsRoomVisible(ShellMode.Tabs, AppTab.Profile));
            Assert.IsTrue(NavPolicy.IsRoomVisible(ShellMode.Modal, AppTab.Feed));
            Assert.IsTrue(NavPolicy.IsRoomVisible(ShellMode.Sleep, AppTab.Profile));
            Assert.IsFalse(NavPolicy.IsRoomVisible(ShellMode.Title, AppTab.Home));
        }

        [Test]
        public void IsTabScreen_HomeFeedShopProfileOnly()
        {
            Assert.IsTrue(NavPolicy.IsTabScreen(ScreenKind.Home));
            Assert.IsTrue(NavPolicy.IsTabScreen(ScreenKind.Feed));
            Assert.IsTrue(NavPolicy.IsTabScreen(ScreenKind.Shop));
            Assert.IsTrue(NavPolicy.IsTabScreen(ScreenKind.Profile));

            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Title));
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.TopicSelect));
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Creating));
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.ScorePreview));
            Assert.IsFalse(NavPolicy.IsTabScreen(ScreenKind.Sleep));
        }

        [Test]
        public void TabFor_ScreenFor_RoundTrip()
        {
            foreach (AppTab tab in (AppTab[])Enum.GetValues(typeof(AppTab)))
            {
                Assert.AreEqual(tab, NavPolicy.TabFor(NavPolicy.ScreenFor(tab)));
            }
        }

        [Test]
        public void TabFor_NonTabKind_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NavPolicy.TabFor(ScreenKind.Title));
        }
    }
}
