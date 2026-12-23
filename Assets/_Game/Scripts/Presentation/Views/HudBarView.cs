using System;
using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>Top bar, persistent on every screen: avatar + @handle (SPEC-content-
    /// identity.md §6: HudViewModel.Handle/HandleChanged, popped with the existing
    /// TitlePopScale on every real change after the initial silent sync) + follower
    /// stat. The design (home_full.png) shows the follower total digit-grouped
    /// ("1,248"), not compact — FormatExact, not the shared FormatCount used by
    /// post-card like counts.</summary>
    public sealed class HudBarView
    {
        private readonly VisualElement _root;
        private readonly Label _handleLabel;
        private readonly Label _followerLabel;
        private readonly VisualElement _followerStat;
        private readonly AnimatedCounter _counter;

        private readonly Label _cashLabel;
        private readonly VisualElement _cashStat;
        private readonly AnimatedCounter _cashCounter;

        /// <summary>SPEC-economy-time.md §3.3: the dock survives energy's removal — the
        /// bottom-left capsule that used to hold the energy bar now hosts the
        /// wallet-delta chip (Phase 4, plan Phase 4 item 1, out of scope this
        /// dispatch). Renamed from _energyTray; #energy-tray -&gt; #wallet-dock in
        /// HudBar.uxml.</summary>
        private readonly VisualElement _walletDock;
        private readonly Label _walletDockLabel;
        private readonly Label _titleLabel;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: the side-hustle entry icon
        /// button, mirroring #wallet-dock's row (see HudBar.uss's positioning note).</summary>
        private readonly Button _hustleEntryButton;

        public event Action HustleEntryClicked;

        /// <summary>SPEC-content-pacing.md §7: "D3 · 15:00" clock chip, left of
        /// #wallet-dock. Sun/moon sprites are supplied once by UIRootController
        /// (same serialized-field precedent as every other Phase-3 icon).</summary>
        private readonly VisualElement _clockChip;
        private readonly VisualElement _clockChipIcon;
        private readonly Label _clockChipLabel;
        private Sprite _clockSunIcon;
        private Sprite _clockMoonIcon;

        private const float ClockPopDuration = 0.40f;
        private float _clockPopElapsed = -1f;

        private HudViewModel _vm;

        // SPEC-milestones.md §7.1/§7.5: title pop tween on set (skipped for the silent
        // EnterGameplay initial sync — Bind's ApplyTitleImmediate never triggers this).
        private const float TitlePopDuration = 0.30f;
        private float _titlePopElapsed = -1f;

        // SPEC-content-identity.md §6: same pop, same duration, its own element/elapsed —
        // handle and title can in principle change independently (a rename during the
        // same frame a milestone claims a new title), so they cannot share one timer.
        private const float HandlePopDuration = 0.30f;
        private float _handlePopElapsed = -1f;

        /// <summary>PLAN-room-hud-v2 Phase 3: #hud-root is now a full-panel layer (banner
        /// + bottom-left wallet dock); the banner band itself is #top-banner, which is
        /// what SetSafeTop sizes.</summary>
        private readonly VisualElement _banner;

        public HudBarView(VisualElement root)
        {
            _root = root;
            _banner = root.Q<VisualElement>("top-banner");
            _handleLabel = root.Q<Label>("handle-label");
            _followerLabel = root.Q<Label>("follower-count");
            _followerStat = root.Q<VisualElement>("follower-stat");
            // SPEC-milestones.md §7.1 (F4): compacts at >=1,000,000 — the HUD bar has
            // no room for "1,000,000" once the title shares row 2 with the energy bar.
            _counter = new AnimatedCounter(_followerLabel, _followerStat, 0.4f, NumberFormatter.FormatHudFollowers);

            // SPEC-money-gear.md §3.E F3: plain "$" prefix with NumberFormatter-style
            // compaction above 10K (e.g. "$12.4K"). Reuses the existing AnimatedCounter.
            _cashLabel = root.Q<Label>("cash-count");
            _cashStat = root.Q<VisualElement>("cash-stat");
            _cashCounter = new AnimatedCounter(_cashLabel, _cashStat, 0.4f, v => "$" + NumberFormatter.FormatCount(v));

            _walletDock = root.Q<VisualElement>("wallet-dock");
            _walletDockLabel = root.Q<Label>("wallet-dock-label");
            _titleLabel = root.Q<Label>("title-label");

            _hustleEntryButton = root.Q<Button>("hustle-entry-button");
            _hustleEntryButton.clicked += () => HustleEntryClicked?.Invoke();

            _clockChip = root.Q<VisualElement>("clock-chip");
            _clockChipIcon = root.Q<VisualElement>("clock-chip-icon");
            _clockChipLabel = root.Q<Label>("clock-chip-label");
        }

        /// <summary>SPEC-content-pacing.md §7: sun/moon glyph sprites, supplied once
        /// (UIRootController.BuildViews) since Game.Presentation views take their
        /// icons as ctor/setter params, never by runtime path load.</summary>
        public void SetClockIcons(Sprite sunIcon, Sprite moonIcon)
        {
            _clockSunIcon = sunIcon;
            _clockMoonIcon = moonIcon;
        }

        /// <summary>day/hour already formatted by the caller ("D3 · 15:00" —
        /// UIRootController owns the GameTime/DayCycleConfig math, HudBarView is pure
        /// display). isNight picks the moon glyph over the sun.</summary>
        public void SetClock(string text, bool isNight)
        {
            _clockChipLabel.text = text;
            Sprite icon = isNight ? _clockMoonIcon : _clockSunIcon;
            if (icon != null) _clockChipIcon.style.backgroundImage = new StyleBackground(icon);
        }

        /// <summary>SPEC-content-pacing.md §7: "the hour label steps with a 0.4s pop
        /// (reuse CelebrationMotion.TitlePopScale)" — called once per successful
        /// CommitCreationStage.</summary>
        public void PopClock()
        {
            _clockPopElapsed = 0f;
        }

        public void Bind(HudViewModel vm)
        {
            _vm = vm;
            _counter.SetImmediate(vm.Followers);
            _vm.FollowersChanged += OnFollowersChanged;

            ApplyHandleImmediate(vm.Handle);
            _vm.HandleChanged += OnHandleChanged;

            _cashCounter.SetImmediate(vm.Cash);
            _vm.CashChanged += OnCashChanged;

            _vm.TitleChanged += OnTitleChanged;
            ApplyTitleImmediate(vm.Title);
        }

        /// <summary>SPEC-milestones.md §7.1: set immediately with no pop — used on
        /// EnterGameplay (loaded save / silent reconciliation).</summary>
        private void ApplyTitleImmediate(string title)
        {
            _titleLabel.text = title ?? "";
            _titleLabel.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            _titlePopElapsed = -1f;
            _titleLabel.style.scale = new StyleScale(new Scale(Vector3.one));
        }

        /// <summary>SPEC-milestones.md §7.1: set after the celebration card is
        /// dismissed, via Hud.SetTitle(...) -&gt; this handler, with a
        /// CelebrationMotion.TitlePopScale pop.</summary>
        private void OnTitleChanged(string title)
        {
            _titleLabel.text = title ?? "";
            _titleLabel.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            _titlePopElapsed = 0f;
        }

        /// <summary>SPEC-content-identity.md §6: set once at Bind (EnterGameplay) with no
        /// pop — mirrors ApplyTitleImmediate.</summary>
        private void ApplyHandleImmediate(string handle)
        {
            _handleLabel.text = Game.Core.Identity.UsernameRules.Display(handle);
            _handlePopElapsed = -1f;
            _handleLabel.style.scale = new StyleScale(new Scale(Vector3.one));
        }

        /// <summary>SPEC-content-identity.md §6: fired by every real HandleChanged after
        /// the initial Bind sync (a successful Profile rename) — mirrors OnTitleChanged's
        /// TitlePopScale pop.</summary>
        private void OnHandleChanged(string handle)
        {
            _handleLabel.text = Game.Core.Identity.UsernameRules.Display(handle);
            _handlePopElapsed = 0f;
        }

        private void OnFollowersChanged(int newTotal, int delta)
        {
            _counter.SetTarget(newTotal, pulse: delta != 0);
        }

        private void OnCashChanged(long newTotal, long delta)
        {
            _cashCounter.SetTarget(newTotal, pulse: delta != 0);
        }

        public void Tick(float deltaTime)
        {
            _counter.Tick(deltaTime);
            _cashCounter.Tick(deltaTime);
            TickTitlePop(deltaTime);
            TickHandlePop(deltaTime);
            TickClockPop(deltaTime);
        }

        private void TickHandlePop(float deltaTime)
        {
            if (_handlePopElapsed < 0f) return;

            _handlePopElapsed += deltaTime;
            if (_handlePopElapsed >= HandlePopDuration)
            {
                _handlePopElapsed = -1f;
                _handleLabel.style.scale = new StyleScale(new Scale(Vector3.one));
                return;
            }

            float t = Easing.Clamp01(_handlePopElapsed / HandlePopDuration);
            float scale = CelebrationMotion.TitlePopScale(t);
            _handleLabel.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
        }

        private void TickClockPop(float deltaTime)
        {
            if (_clockPopElapsed < 0f) return;

            _clockPopElapsed += deltaTime;
            if (_clockPopElapsed >= ClockPopDuration)
            {
                _clockPopElapsed = -1f;
                _clockChipLabel.style.scale = new StyleScale(new Scale(Vector3.one));
                return;
            }

            float t = Easing.Clamp01(_clockPopElapsed / ClockPopDuration);
            float scale = CelebrationMotion.TitlePopScale(t);
            _clockChipLabel.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
        }

        private void TickTitlePop(float deltaTime)
        {
            if (_titlePopElapsed < 0f) return;

            _titlePopElapsed += deltaTime;
            if (_titlePopElapsed >= TitlePopDuration)
            {
                _titlePopElapsed = -1f;
                _titleLabel.style.scale = new StyleScale(new Scale(Vector3.one));
                return;
            }

            float t = Easing.Clamp01(_titlePopElapsed / TitlePopDuration);
            float scale = CelebrationMotion.TitlePopScale(t);
            _titleLabel.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
        }

        /// <summary>SPEC-title-screen.md §1.3: hides the HUD bar while on the title screen
        /// (no facade / follower count exists yet).</summary>
        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>PLAN-room-hud-v2 Phase 3 item 2: driven by
        /// <c>NavPolicy.IsWalletDockVisible(mode, tab)</c> — visible on Home (Tabs),
        /// throughout the create flow (Modal) and Sleep; hidden on Feed/Shop/Profile.</summary>
        public void SetPipsVisible(bool visible)
        {
            _walletDock.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 1: the wallet-delta chip --
        /// today's net (CashIn - CashOut) so far, "+$34" green / "-$120" red / "$0"
        /// neutral. Fed by DayRolloverService.Live (UIRootController calls this on
        /// every Wallet.CashChanged and once more after DayRolled resets the day's
        /// accumulators to 0).</summary>
        public void SetWalletDelta(long net)
        {
            _walletDockLabel.EnableInClassList("hud-bar__wallet-dock-label--positive", net > 0);
            _walletDockLabel.EnableInClassList("hud-bar__wallet-dock-label--negative", net < 0);
            string sign = net > 0 ? "+" : net < 0 ? "-" : "";
            long magnitude = net < 0 ? -net : net;
            _walletDockLabel.text = sign + "$" + NumberFormatter.FormatCount(magnitude);
        }

        /// <summary>PLAN-room-hud-v2 Phase 3 item 3: the banner sits flush at the very
        /// top edge — USS default height is the bare 84px band; a device safe-area top
        /// inset grows the banner box so the framed band sits just below the notch (the
        /// spacer region above it is painted in the band's own cream fill, no floating
        /// gap). The old hard 315px spacer minimum is gone with the old two-band layout.</summary>
        public void SetSafeTop(float px)
        {
            _banner.style.height = Mathf.Max(0f, px) + HudDockMetrics.BannerBandPx;
        }

        /// <summary>PLAN-room-hud-v2 Phase 3 item 2: positions the wallet dock at its
        /// single permanent home — bottom-left above the nav, clamped so it never rises
        /// above the room-art seam (pure math in <see cref="HudDockMetrics.DockTopPx"/>,
        /// EditMode-tested). Called from UIRootController.ApplySafeArea on every panel
        /// geometry/safe-area change.</summary>
        public void SetDockLayout(float panelWidth, float panelHeight, float safeBottom)
        {
            float top = HudDockMetrics.DockTopPx(panelWidth, panelHeight, safeBottom);
            _walletDock.style.top = top;
            // PLAN-economy-pacing-v2 Phase 4 item 3: the hustle entry button shares the
            // exact same row as the wallet dock (mirrored to the right edge) -- reuses
            // this already-verified-collision-free `top`, not a second computation.
            _hustleEntryButton.style.top = top;
        }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: Home-tab-only, the same
        /// NavPolicy.AreShellChipsVisible rule the burnout/reach and curve chips
        /// already use (SPEC-economy-income.md §8: "a small corkboard/phone-app
        /// affordance on Home").</summary>
        public void SetHustleEntryVisible(bool visible)
        {
            _hustleEntryButton.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
