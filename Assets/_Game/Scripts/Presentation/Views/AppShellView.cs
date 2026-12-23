using System;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §3.1/§4.3/§4.4: the bottom nav bar, center [+] (the old
    /// floating Create/REST CTA, moved here verbatim per R4 — REST is now inert,
    /// SPEC-economy-time.md §3.4), and the two floating Home-only chips (burnout/reach,
    /// and the curve-running day counter).
    /// Painted above every screen (added right after HudBar in <c>UIRootController.BuildViews</c>)
    /// and below Summary/Event/Milestone/Title cards. <see cref="UIRootController"/> is
    /// the only caller.
    /// </summary>
    public sealed class AppShellView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _navRoot;
        private readonly Button _createButton;
        private readonly Button _chipLeftHit;
        private readonly VisualElement _chipLeft;
        private readonly VisualElement _chipLeftIcon;
        private readonly Label _chipLeftLabel;
        private readonly VisualElement _reachTooltip;
        private readonly Label _reachTooltipLabel;
        private readonly Button _chipRightHit;
        private readonly VisualElement _chipRight;
        private readonly Label _chipRightLabel;

        private readonly Button[] _tabButtons = new Button[4];

        public event Action<AppTab> TabSelected;
        public event Action CreateClicked;
        public event Action RestClicked;
        public event Action CurveChipClicked;

        private HomeViewModel _vm;
        private CtaMode _ctaMode = CtaMode.Create;
        private AppTab _activeTab = AppTab.Home;
        private bool _chipsAreaVisible;
        private bool _createReady;

        /// <summary>SPEC-content-pacing.md §7: pushed by UIRootController from
        /// Facade.Pacing.BurnoutStateChanged (and once at EnterGameplay). Priority
        /// slot: REST hint &gt; burnout &gt; reach (RefreshLeftChip).</summary>
        private bool _isBurnoutNext;
        private int _burnoutHoursUntilFresh;

        private const float TooltipAutoHideSeconds = 4.0f;
        private float _tooltipElapsed = -1f;

        private bool _bounceActive;
        private float _bounceElapsed;
        private VisualElement _bounceTarget;

        private float _pulseElapsed;

        private bool _shakeActive;
        private float _shakeElapsed;

        public AppShellView(VisualElement root)
        {
            _root = root;
            _navRoot = root.Q<VisualElement>("nav-root");
            _createButton = root.Q<Button>("create-button");

            _chipLeftHit = root.Q<Button>("shell-chip-left-hit");
            _chipLeft = root.Q<VisualElement>("shell-chip-left");
            _chipLeftIcon = root.Q<VisualElement>("shell-chip-left-icon");
            _chipLeftLabel = root.Q<Label>("shell-chip-left-label");
            _reachTooltip = root.Q<VisualElement>("reach-tooltip");
            _reachTooltipLabel = root.Q<Label>("reach-tooltip-label");

            _chipRightHit = root.Q<Button>("shell-chip-right-hit");
            _chipRight = root.Q<VisualElement>("shell-chip-right");
            _chipRightLabel = root.Q<Label>("shell-chip-right-label");

            _tabButtons[(int)AppTab.Home] = root.Q<Button>("nav-tab-home");
            _tabButtons[(int)AppTab.Feed] = root.Q<Button>("nav-tab-feed");
            _tabButtons[(int)AppTab.Shop] = root.Q<Button>("nav-tab-shop");
            _tabButtons[(int)AppTab.Profile] = root.Q<Button>("nav-tab-profile");

            for (int i = 0; i < _tabButtons.Length; i++)
            {
                AppTab tab = (AppTab)i;
                _tabButtons[i].clicked += () => TabSelected?.Invoke(tab);
            }

            _createButton.clicked += OnCreateButtonClicked;
            _chipLeftHit.clicked += OnChipLeftClicked;
            _chipRightHit.clicked += OnChipRightClicked;

            RefreshLeftChip();
            RefreshRightChip();
        }

        public void Bind(HomeViewModel vm)
        {
            _vm = vm;
            _vm.NextPostReachBonusPercentChanged += OnReachBonusChanged;
            _vm.ActiveCurveChanged += OnActiveCurveChanged;
            RefreshLeftChip();
            RefreshRightChip();
        }

        /// <summary>Hazard checklist (SPEC §13): releases both HomeViewModel subscriptions.</summary>
        public void Unbind()
        {
            if (_vm == null) return;
            _vm.NextPostReachBonusPercentChanged -= OnReachBonusChanged;
            _vm.ActiveCurveChanged -= OnActiveCurveChanged;
            _vm = null;
        }

        private void OnReachBonusChanged(int percent) => RefreshLeftChip();
        private void OnActiveCurveChanged() => RefreshRightChip();

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetChipsVisible(bool visible)
        {
            _chipsAreaVisible = visible;
            RefreshLeftChip();
            RefreshRightChip();
            if (!visible) HideTooltip();
        }

        /// <summary>Slot priority (SPEC-economy-time.md §3.3: the REST hint arm has no
        /// referent, deleted): IsBurnoutNext -&gt; burnout chip (converts the wait into
        /// an informed decision); else NextPostReachBonusPercent != 0 -&gt; reach chip;
        /// else hidden.</summary>
        private void RefreshLeftChip()
        {
            bool showBurnout = _chipsAreaVisible && _isBurnoutNext;
            int reachPercent = _vm?.NextPostReachBonusPercent ?? 0;
            bool showReach = !showBurnout && _chipsAreaVisible && reachPercent != 0;

            _chipLeftHit.style.display = (showBurnout || showReach) ? DisplayStyle.Flex : DisplayStyle.None;
            _chipLeft.EnableInClassList("shell-chip--burnout", showBurnout);
            _chipLeft.EnableInClassList("shell-chip--reach", showReach);

            if (showBurnout)
            {
                _chipLeftLabel.text = ShellChipText.BurnoutLabel(_burnoutHoursUntilFresh);
            }
            else if (showReach)
            {
                _chipLeftLabel.text = ShellChipText.ChipLabel(reachPercent);
                _reachTooltipLabel.text = ShellChipText.TooltipBody(reachPercent);
            }
            else
            {
                HideTooltip();
            }
        }

        /// <summary>SPEC-content-pacing.md §7: pushed by UIRootController whenever
        /// Facade.Pacing.BurnoutStateChanged fires (stage-commit boundaries) and once
        /// at EnterGameplay for a loaded save's initial state.</summary>
        public void SetBurnout(bool isNext, int hoursUntilFresh)
        {
            _isBurnoutNext = isNext;
            _burnoutHoursUntilFresh = hoursUntilFresh;
            RefreshLeftChip();
        }

        private void RefreshRightChip()
        {
            bool show = _chipsAreaVisible && (_vm?.HasActiveCurve ?? false);
            _chipRightHit.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show)
            {
                _chipRightLabel.text = ShellChipText.DayLabel(_vm.ActiveCurveDayIndex, _vm.ActiveCurveTotalDays);
            }
        }

        public void SetActiveTab(AppTab tab)
        {
            bool changed = _activeTab != tab;
            _activeTab = tab;

            for (int i = 0; i < _tabButtons.Length; i++)
            {
                _tabButtons[i].EnableInClassList("nav-tab--active", i == (int)tab);
            }

            if (changed)
            {
                _bounceActive = true;
                _bounceElapsed = 0f;
                _bounceTarget = _tabButtons[(int)tab];
            }
        }

        /// <summary>R4: morphs the center [+] between Create/REST — verbatim port of the
        /// old floating CTA's <c>SetCtaMode</c>. SPEC-economy-time.md §3.4 (R2):
        /// CtaMode.Rest is never set again by production code — declared-but-inert,
        /// append-only (R3). [+] is always Create.</summary>
        public void SetCtaMode(CtaMode mode)
        {
            if (_ctaMode == mode) return;
            _ctaMode = mode;
            _createButton.style.opacity = mode == CtaMode.Rest ? 0.55f : 1f;
            RefreshLeftChip();
        }

        /// <summary>Drives the [+] idle pulse (NavMotion.CreatePulseScale) while true.
        /// SPEC-economy-time.md §3.3: renamed from SetEnergyFull, same body, same
        /// motion — driven by "you're fresh, go make something" (!Pacing.IsBurnoutNext)
        /// rather than "the bar is full".</summary>
        public void SetCreateReady(bool ready)
        {
            if (_createReady == ready) return;
            _createReady = ready;
            _pulseElapsed = 0f;
            if (!ready) _createButton.style.scale = new StyleScale(new Scale(Vector3.one));
        }

        /// <summary>SPEC-ui-layout-v2.md §4.3: nav-root padding-bottom + create-button/chip
        /// bottom offsets, all derived from the same safe-bottom inset.</summary>
        public void SetSafeBottom(float px)
        {
            _navRoot.style.paddingBottom = px;
            _createButton.style.bottom = px + 78f;
            // PLAN-room-hud-v2 Phase 3 item 2: the wallet dock took the chips' old row
            // (bottom 199); both chips moved one dock-row up so the dock and the left
            // (trend/REST/burnout) chip never collide at any safe-area inset. 287 =
            // HudDockMetrics.ChipRowBottomOffsetPx (199 + 80 dock + 8 gap), test-pinned.
            _chipLeftHit.style.bottom = px + HudDockMetrics.ChipRowBottomOffsetPx;
            _chipRightHit.style.bottom = px + HudDockMetrics.ChipRowBottomOffsetPx;
        }

        private void OnCreateButtonClicked()
        {
            if (_ctaMode == CtaMode.Create)
            {
                CreateClicked?.Invoke();
                return;
            }

            if (_activeTab == AppTab.Home)
            {
                RestClicked?.Invoke();
            }
            else
            {
                _shakeActive = true;
                _shakeElapsed = 0f;
            }
        }

        /// <summary>Reach chip tap: toggles the tooltip (view-local, 4.0s auto-hide). The
        /// hint chip has no tap effect of its own — REST is already one tap away via [+].</summary>
        private void OnChipLeftClicked()
        {
            if (!_chipLeft.ClassListContains("shell-chip--reach")) return;

            if (_tooltipElapsed >= 0f)
            {
                HideTooltip();
            }
            else
            {
                _reachTooltip.style.display = DisplayStyle.Flex;
                _tooltipElapsed = 0f;
            }
        }

        private void OnChipRightClicked() => CurveChipClicked?.Invoke();

        private void HideTooltip()
        {
            _tooltipElapsed = -1f;
            _reachTooltip.style.display = DisplayStyle.None;
        }

        public void Tick(float deltaTime)
        {
            TickTooltip(deltaTime);
            TickBounce(deltaTime);
            TickPulse(deltaTime);
            TickShake(deltaTime);
        }

        private void TickTooltip(float deltaTime)
        {
            if (_tooltipElapsed < 0f) return;
            _tooltipElapsed += deltaTime;
            if (_tooltipElapsed >= TooltipAutoHideSeconds) HideTooltip();
        }

        private void TickBounce(float deltaTime)
        {
            if (!_bounceActive) return;
            _bounceElapsed += deltaTime;
            const float bounceDuration = 1.0f; // NavMotion.TabBounceScale's own [0,1] domain
            if (_bounceElapsed >= bounceDuration)
            {
                _bounceActive = false;
                _bounceTarget.style.scale = new StyleScale(new Scale(Vector3.one));
                return;
            }
            float s = NavMotion.TabBounceScale(_bounceElapsed / bounceDuration);
            _bounceTarget.style.scale = new StyleScale(new Scale(new Vector3(s, s, 1f)));
        }

        private void TickPulse(float deltaTime)
        {
            if (!_createReady) return;
            _pulseElapsed += deltaTime;
            float s = NavMotion.CreatePulseScale(_pulseElapsed);
            _createButton.style.scale = new StyleScale(new Scale(new Vector3(s, s, 1f)));
        }

        private void TickShake(float deltaTime)
        {
            if (!_shakeActive) return;
            _shakeElapsed += deltaTime;
            if (_shakeElapsed >= ShopMotion.ShakeDurationSeconds)
            {
                _shakeActive = false;
                _createButton.style.translate = default;
                return;
            }
            int offset = ShopMotion.ShakeOffsetUiPx(_shakeElapsed);
            _createButton.style.translate = new StyleTranslate(new Translate(offset, 0, 0));
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hooks, same DebugForce* precedent as UIRootController —
        /// UI Toolkit synthetic clicks are Down+Up only and cannot satisfy Button.clickable's
        /// live Input System gate. Compiled out of every non-editor build.</summary>
        public void DebugForceReachChipTap() => OnChipLeftClicked();
        public void DebugForceCurveChipTap() => OnChipRightClicked();
        public void DebugForceTabTap(AppTab tab) => TabSelected?.Invoke(tab);
        public void DebugForceCreateTap() => OnCreateButtonClicked();

        public Rect DebugTabWorldBound(AppTab tab) => _tabButtons[(int)tab].worldBound;
        public Rect DebugCreateButtonWorldBound => _createButton.worldBound;
        public Rect DebugChipLeftHitWorldBound => _chipLeftHit.worldBound;
        public Rect DebugChipRightHitWorldBound => _chipRightHit.worldBound;
#endif
    }
}
