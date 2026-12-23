using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Economy;
using Game.Data;
using Game.Presentation.Character;
using Game.Presentation.Flow;
using Game.Presentation.Room;
using Game.Presentation.Simulation;
using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using Game.Presentation.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation
{
    /// <summary>
    /// Owns the single UIDocument, instantiates every screen from its UXML, bridges
    /// SimulationFacade events into view models, and drives the flow state machine and
    /// every per-frame UI animation (counters, heart bursts, idle pose cycling).
    /// Presentation reads sim state; sim never references UI (SPEC §6, work item 5).
    ///
    /// SPEC-title-screen.md §6.4: session construction (Facade/BindFacadeEvents/
    /// RebuildFeedFromSave/etc.) is deferred out of Start() into <see cref="EnterGameplay"/>,
    /// which runs at most once (guarded), triggered by GameBootstrap.SessionStarted after
    /// the title screen's Continue/New-Game taps. Start() now ends on the Title screen.
    /// </summary>
    public sealed class UIRootController : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private UIDocument _document;
        [SerializeField] private GameBootstrap _bootstrap;

        [Header("Screen UXML")]
        [SerializeField] private VisualTreeAsset _titleScreenAsset;
        [SerializeField] private VisualTreeAsset _hudBarAsset;
        [SerializeField] private VisualTreeAsset _feedScreenAsset;
        [SerializeField] private VisualTreeAsset _conceptScreenAsset;
        [SerializeField] private VisualTreeAsset _productionScreenAsset;
        [SerializeField] private VisualTreeAsset _polishScreenAsset;
        [SerializeField] private VisualTreeAsset _scorePreviewScreenAsset;
        [SerializeField] private VisualTreeAsset _shopScreenAsset;
        [SerializeField] private VisualTreeAsset _profileScreenAsset;
        [SerializeField] private VisualTreeAsset _appShellAsset;
        [SerializeField] private VisualTreeAsset _postCardAsset;
        [SerializeField] private VisualTreeAsset _summaryCardAsset;

        [Tooltip("PLAN-economy-pacing-v2 Phase 4 item 3: the side-hustle picker overlay.")]
        [SerializeField] private VisualTreeAsset _hustlePickerAsset;
        [SerializeField] private VisualTreeAsset _eventCardAsset;
        [SerializeField] private VisualTreeAsset _milestoneCardAsset;

        /// <summary>SPEC-content-identity.md §6: same instance is used both full-screen
        /// (first-run, ScreenKind.Username) and as a modal sheet over Profile.</summary>
        [SerializeField] private VisualTreeAsset _usernameScreenAsset;

        /// <summary>SPEC-content-mastery.md §8: tier-up/specialization/churn/pivot toasts.</summary>
        [SerializeField] private VisualTreeAsset _toastAsset;

        [Header("Art")]
        [SerializeField] private RoomArtLibrarySO _art;

        [Tooltip("SPEC-room-v2.md §4.4: the room-v2 panorama layout (slots, waypoints, " +
                 "character anchors). Waypoints feed the AmbientStateMachine ctor; the " +
                 "diorama builds every prop slot from it.")]
        [SerializeField] private RoomLayoutSO _roomLayout;

        [Tooltip("SPEC-economy-time.md §8.2: the 8-colour ambient day/night tint table.")]
        [SerializeField] private Game.Data.DayTintConfigSO _dayTintConfig;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 6: the Bills view's session-local
        /// history (see BillHistoryLog's header for why it is not save-backed).</summary>
        private readonly Game.Presentation.Util.BillHistoryLog _billHistory = new Game.Presentation.Util.BillHistoryLog();

        [Tooltip("PLAN-content-depth Phase 4 art pack: icon_mastery_tier{0-3}.png, " +
                 "indexed by mastery tier 0-3 (SPEC-content-mastery.md §8's tile pips).")]
        [SerializeField] private Sprite[] _masteryTierBadges;

        [Tooltip("PLAN-content-depth Phase 4 art pack: icon_lock.png, the Production " +
                 "screen's locked-Freshness-row glyph (SPEC-content-creation.md §10).")]
        [SerializeField] private Sprite _lockIcon;

        [Tooltip("PLAN-content-depth Phase 4 art pack: icon_phase_sun.png / icon_phase_moon.png, " +
                 "the top-bar clock chip's DayPhase glyph (SPEC-content-pacing.md §7).")]
        [SerializeField] private Sprite _clockSunIcon;
        [SerializeField] private Sprite _clockMoonIcon;

        [Tooltip("PLAN-ui-pixel Phase 2 §4: 3-frame pixel heart flipbook " +
                 "(fx_heart_burst_01/02/03), shown in order over the burst's 0.8s lifetime. " +
                 "Also reused by the title screen's drifting-hearts ambient effect (SPEC-title-screen.md §4 M2).")]
        [SerializeField] private Sprite[] _heartBurstFrames;

        [Tooltip("SPEC-milestones.md §7.4: 3 confetti sprites (spr_fx_confetti_01/02/03), " +
                 "spawned above the celebration card by ConfettiPool.")]
        [SerializeField] private Sprite[] _confettiFrames;

        [Header("Diorama debug")]
        [Tooltip("Forces the ambient character into the Sleeping pose regardless of device local " +
                 "time (SPEC-pixel-pivot-phase4 §3.5). Gate-screenshot aid only — must stay false " +
                 "in the committed scene.")]
        [SerializeField] private bool _debugForceNight;

        public SimulationFacade Facade { get; private set; }
        public CreatorProfile Profile { get; private set; }
        public BalanceConfig Cfg { get; private set; }
        public Dictionary<string, TopicSO> TopicAssetsById { get; private set; }
        public Dictionary<string, TopicDef> TopicDefsById { get; private set; }
        public Dictionary<string, FormatSO> FormatAssetsById { get; private set; }

        public HomeViewModel Home { get; private set; }
        public HudViewModel Hud { get; private set; }

        public HudBarView HudView { get; private set; }
        public AppShellView Shell { get; private set; }
        public FeedScreenView FeedView { get; private set; }
        public ConceptScreenView ConceptView { get; private set; }
        public ProductionScreenView ProductionView { get; private set; }
        public PolishScreenView PolishView { get; private set; }
        public ScorePreviewScreenView ScorePreviewView { get; private set; }
        public ShopScreenView ShopView { get; private set; }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 6: the Bills section inside the
        /// Shop screen (next due / arrears+PAY / short session-local history).</summary>
        public BillsSectionView BillsView { get; private set; }
        public ProfileScreenView ProfileView { get; private set; }
        public TitleScreenView TitleView { get; private set; }
        public SummaryCardView SummaryView { get; private set; }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: the side-hustle picker.</summary>
        public HustlePickerView HustlePickerView { get; private set; }
        public EventCardView EventCardView { get; private set; }
        public MilestoneCardView MilestoneCardView { get; private set; }
        public UsernameScreenView UsernameView { get; private set; }
        public ToastView ToastView { get; private set; }

        /// <summary>SPEC-content-identity.md §6: exposed so UsernameFlowState/
        /// OpenUsernameEditModal can Configure() the (single, never-changing) config
        /// object without either reaching past this controller into GameBootstrap.</summary>
        public Game.Core.Identity.IdentityConfig IdentityConfigCore => _bootstrap.IdentityConfigCore;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: ProductionFlowState needs
        /// GameBootstrap.BudgetTierCatalogAsset (the full 3-tier list) directly, the
        /// same "reach past this controller" precedent IdentityConfigCore's own comment
        /// describes avoiding for single fields -- for a whole-asset reference, exposing
        /// the bootstrap itself (as every other Flow state already implicitly does via
        /// _ctrl.Facade et al.) is simpler than adding a fourth single-purpose wrapper.</summary>
        public GameBootstrap Bootstrap => _bootstrap;

        public FlowStateMachine Machine { get; private set; }

        /// <summary>SPEC-ui-layout-v2.md §2.2: pure holder of "which tab is the player
        /// on" + the modal-return tab. <see cref="ShowScreen"/> keeps it in sync via
        /// <c>SetCurrent</c>; <see cref="OnTabSelected"/> is the only <c>TrySwitch</c> caller.</summary>
        private readonly TabRouter _tabs = new TabRouter();

        /// <summary>SPEC-ui-layout-v2.md §5.1: set at the top of every <see cref="ShowScreen"/>
        /// call — <see cref="OnTabSelected"/> needs the CURRENT screen's <see cref="ShellMode"/>
        /// to guard <c>TabRouter.TrySwitch</c> (nav taps are impossible to reach while the
        /// nav bar is hidden, but the DebugForceTab hook bypasses the UI entirely).</summary>
        private ScreenKind _currentScreenKind;

        /// <summary>SPEC-economy-time.md §4: exposed so the bed tap can drive
        /// BeginSleepSequence directly (pure ambience — no flow state owns it any
        /// more).</summary>
        internal AmbientStateMachine Ambient => _ambient;

        private AmbientStateMachine _ambient;
        private RoomDioramaView _diorama;

        /// <summary>SPEC-content-pacing.md §5/FLAGS F2 (PLAN-room-hud-v2 Phase 5.2): the
        /// ambient pose's day/night authority. Starts as device local time only because no
        /// Facade (and therefore no game clock) exists before a session starts — the title
        /// screen never drives the ambient anyway; <see cref="EnterGameplay"/> swaps this
        /// to <see cref="GameClockNightWindow"/>, F2's "swap the one construction site".</summary>
        private INightWindow _nightWindow = new LocalTimeNightWindow();
        private float _nightCheckTimer;
        private const float NightCheckIntervalSeconds = 1f; // evaluated once/second, not per frame (F2: at 32s/day a game night lasts 12s, so 1 Hz stays plenty)

        /// <summary>SPEC-energy.md §5.4: set while a live pause-resume catch-up is
        /// advancing, so per-post events (likes/day/completed/cash) are ignored — the
        /// feed is resynced once, whole, via ResyncFeedFromState on completion.
        /// FollowersChanged/CashChanged are deliberately NOT suppressed (the HUD
        /// counters tweening up is the welcome-back moment).</summary>
        private bool _inCatchUp;

        private float _bedSparkleTimer;

        /// <summary>SPEC §1.3: true while the flow machine is on <see cref="ScreenKind.Title"/>
        /// — set by <see cref="ShowScreen"/>, gates which per-frame tickers <see cref="Update"/>
        /// drives (HUD/Home/ambient/diorama vs. the title screen's own motion).</summary>
        private bool _inTitle;

        /// <summary>SPEC §6.4: guards <see cref="EnterGameplay"/> so it runs at most once per
        /// app run — there is no return-to-title path in Stage 1 (SPEC §12).</summary>
        private bool _gameplayEntered;

        /// <summary>SPEC-content-creation.md §7: the committed CreationPlan, carried
        /// from PolishFlowState to the real TryPublishPost(plan) call on the
        /// ScorePreview "Post" tap. Null clears the pending publish (cancel/back and
        /// ForceCancelCreateOnPause both null this out).</summary>
        public CreationPlan? PendingPlan { get; set; }

        /// <summary>SPEC-content-creation.md §10: the Production screen's locked-
        /// Freshness-row glyph, exposed read-only so ProductionFlowState can pass it
        /// into ProductionScreenView.Bind without UIRootController owning any Production
        /// presentation logic itself.</summary>
        public Sprite LockIcon => _lockIcon;

        private readonly Dictionary<int, PostCardViewModel> _postVmsByIndex = new Dictionary<int, PostCardViewModel>();
        private int _activePostCount;

        private void Awake()
        {
            // §1.6: GamePanelSettings.m_MaxSubTextureSize=64 would otherwise blit every FX sprite
            // (5-26px) into the dynamic atlas and sample it bilinearly, blurring the pixel art.
            // dynamicAtlasSettings is a struct-valued property — mutate a local copy and
            // reassign, the direct `a.b.customFilter = x` form the spec shows doesn't compile
            // against a struct property (CS1612).
            if (_document != null && _document.panelSettings != null)
            {
                DynamicAtlasSettings settings = _document.panelSettings.dynamicAtlasSettings;
                settings.customFilter = FilterOutNonPointSampled;
                _document.panelSettings.dynamicAtlasSettings = settings;
            }
        }

        private static bool FilterOutNonPointSampled(Texture2D tex, ref DynamicAtlasFilters filters)
        {
            return tex.filterMode != FilterMode.Point;
        }

        private void Start()
        {
            TopicAssetsById = new Dictionary<string, TopicSO>();
            TopicDefsById = new Dictionary<string, TopicDef>();
            foreach (TopicSO topic in _bootstrap.TopicCatalog.Topics)
            {
                TopicAssetsById[topic.Id] = topic;
                TopicDefsById[topic.Id] = topic.ToCore();
            }

            // SPEC-content-creation.md §11: the Concept screen's format-chip icons,
            // mirroring TopicAssetsById above.
            FormatAssetsById = new Dictionary<string, FormatSO>();
            if (_bootstrap.FormatCatalogAsset != null)
            {
                foreach (FormatSO format in _bootstrap.FormatCatalogAsset.Formats)
                {
                    if (format != null) FormatAssetsById[format.Id] = format;
                }
            }

            Home = new HomeViewModel();
            Hud = new HudViewModel();

            BuildViews();

            // SPEC-ui-layout-v2.md §6: computed once here and again on every panel
            // resize (orientation change / editor GameView resize) — GeometryChangedEvent
            // fires with a zero-area rect before the panel has laid out, which
            // SafeAreaMetrics.Compute already treats as "all zero" (no insets), so no
            // extra guard is needed here.
            _document.rootVisualElement.RegisterCallback<GeometryChangedEvent>(evt => ApplySafeArea(evt.newRect));

            _bootstrap.SessionStarted += EnterGameplay;

            Machine = new FlowStateMachine();
            ShowScreen(ScreenKind.Title);
            Machine.ChangeState(new TitleFlowState(this));
        }

        private void OnDestroy()
        {
            if (_bootstrap != null) _bootstrap.SessionStarted -= EnterGameplay;
        }

        /// <summary>SPEC §6.4: runs at most once, triggered by GameBootstrap.SessionStarted
        /// after Continue/New-Game. Everything here used to live in Start()/BuildViews and
        /// required a live Facade, which no longer exists until a session actually starts.</summary>
        private void EnterGameplay()
        {
            if (_gameplayEntered) return;
            _gameplayEntered = true;

            Facade = _bootstrap.Facade;
            Cfg = _bootstrap.Config;
            Profile = _bootstrap.Profile;

            FeedView.TickDuration = (float)Facade.Clock.RealSecondsPerTick;

            BindFacadeEvents();
            RebuildFeedFromSave();

            // SPEC-content-pacing.md §7: initial clock/burnout chip sync — Ticked/
            // BurnoutStateChanged only fire on the NEXT tick/commit, same "first frame
            // needs an explicit push" precedent as the energy sync below.
            RefreshClockChip();
            RefreshBurnoutChip();
            RefreshAmbientTint(immediate: true);

            // SPEC-content-pacing.md §5/FLAGS F2 (PLAN-room-hud-v2 Phase 5.2): the game
            // clock is the day/night authority — the ambient Sleeping pose now follows
            // GAME night (21:00–06:00 game time), not the device's wall clock, so the
            // character no longer sleeps under a sun chip when playing at real-world
            // midnight. LocalTimeNightWindow (the pre-session default above) and its
            // tests stay untouched per F2's own clause.
            _nightWindow = new GameClockNightWindow(Facade.Clock, Facade.DayCycle);
            _ambient.SetNight(_nightWindow.IsNight(DateTime.Now) || _debugForceNight);

            Hud.SetFollowers(Facade.State.Followers, 0);
            Hud.SetCash(Facade.Wallet.Cash, 0);

            // PLAN-economy-pacing-v2 Phase 4 item 1: the wallet-delta chip's initial
            // sync -- Facade.DayRollover.Live is accurate immediately (cold-boot catch-up
            // already ran above this method, so a same-day rejoin shows the real total).
            HudView.SetWalletDelta(Facade.DayRollover.Live.NetCash);

            // PLAN-economy-pacing-v2 Phase 4 item 6: same initial-sync precedent for the
            // Bills section (belt-and-braces -- ShopFlowState.Enter also calls this on
            // every visit).
            RefreshBillsSection();

            // SPEC-content-identity.md §6: initial sync, no pop (HudBarView.Bind's
            // ApplyHandleImmediate already ran with the pre-facade default "creator" —
            // this pushes the real saved/first-run handle).
            Hud.SetHandle(Facade.Identity?.Username ?? GameState.DefaultUsername);

            // SPEC-economy-time.md §3.4 (R2/G3): CtaMode.Rest is never set — [+] is
            // always Create, never disabled, never morphed, never gated.

            // Cold-boot catch-up already ran in GameBootstrap.ContinueGame,
            // before any subscriber existed — RebuildFeedFromSave above already hydrated from
            // the caught-up state "for free". Only the card is still owed.
            if (_bootstrap.LastCatchUp is CatchUpSummary coldBootCatchUp && coldBootCatchUp.HasContent)
            {
                ShowOfflineSummary(coldBootCatchUp);
            }

            // SPEC-economy-migration.md §5: the energy->cash migration gift has no save
            // key of its own (it's a single-frame LoadResult.Warnings carrier) — surface
            // it as the one-shot toast the spec's own copy specifies, exactly once, on
            // the load that produced it.
            if (_bootstrap.LastLoadWarnings != null)
            {
                foreach (string w in _bootstrap.LastLoadWarnings)
                {
                    if (Game.Core.Saves.SaveWarnings.TryParseEnergyGift(w, out long giftCash))
                    {
                        ToastView?.Show($"Sold your energy drinks. +${giftCash}");
                        break;
                    }
                }
            }

            // SPEC-events.md §8.5: initial badge sync — a loaded save can restore a
            // nonzero boost, and NextPostModifierChanged only fires on the next change.
            RefreshEventBoostBadges();

            // SPEC-shop-room.md §4.6: renders a loaded save's owned gear tiers immediately.
            foreach (GearLineSO line in _bootstrap.GearCatalogAsset.Lines)
            {
                if (line == null) continue;
                _diorama.SetGearTier(line.Id, Facade.Gear.OwnedTier(line.Id));
            }

            // SPEC-milestones.md §7.6: renders a loaded save's claimed plaques + title
            // immediately (mirrors the gear-tier loop above); SetTitle here is the
            // "immediately, no pop" path (§7.1) since HudBarView.Bind already ran.
            if (_bootstrap.MilestoneCatalogAsset != null)
            {
                foreach (MilestoneSO m in _bootstrap.MilestoneCatalogAsset.Milestones)
                {
                    if (m == null) continue;
                    _diorama.SetMilestoneDecor(m.Id, Facade.Milestones?.IsClaimed(m.Id) ?? false);
                }
            }
            Hud.SetTitle(Facade.Milestones?.CurrentTitle ?? "");

            Machine.ChangeState(new HomeFlowState(this));

            // SPEC-milestones.md §7.5: cold-boot catch-up already ran in
            // GameBootstrap.ContinueGame and may have set a pending celebration
            // unobserved (F0.1 table) — present it after the summary path above
            // (HomeFlowState.Enter's own TryPresentPendingOverlay already covers
            // this too; idempotent either way, kept explicit per §7.6's checklist).
            TryPresentPendingOverlay();
        }

        private void BuildViews()
        {
            VisualElement root = _document.rootVisualElement;

            // Diorama first: RoomDioramaView.Insert(0, ...)'s itself as root's first child, so
            // building it before any screen UXML is instantiated guarantees it paints below
            // every screen (§2.1) without needing an explicit index juggle here.
            // SPEC-room-v2.md §6: waypoints come from the layout asset (v1's
            // HomeWaypointCentreX const deleted); index 0 = bed is load-bearing.
            _ambient = new AmbientStateMachine(new AmbientRandom((ulong)DateTime.Now.Ticks), _roomLayout.WaypointsNativeX);
            _diorama = new RoomDioramaView(root, _art, _ambient, _bootstrap.GearCatalogAsset, _bootstrap.MilestoneCatalogAsset, _roomLayout);
            _diorama.BedClicked += OnBedTapped;

            VisualElement feedInstance = _feedScreenAsset.Instantiate();
            VisualElement profileInstance = _profileScreenAsset.Instantiate();
            VisualElement conceptInstance = _conceptScreenAsset.Instantiate();
            VisualElement productionInstance = _productionScreenAsset.Instantiate();
            VisualElement polishInstance = _polishScreenAsset.Instantiate();
            VisualElement scoreInstance = _scorePreviewScreenAsset.Instantiate();
            VisualElement shopInstance = _shopScreenAsset.Instantiate();
            VisualElement hudInstance = _hudBarAsset.Instantiate();
            VisualElement appShellInstance = _appShellAsset.Instantiate();
            VisualElement summaryInstance = _summaryCardAsset.Instantiate();
            VisualElement hustlePickerInstance = _hustlePickerAsset.Instantiate();
            VisualElement eventCardInstance = _eventCardAsset.Instantiate();
            VisualElement milestoneCardInstance = _milestoneCardAsset.Instantiate();
            VisualElement usernameInstance = _usernameScreenAsset.Instantiate();
            VisualElement toastInstance = _toastAsset.Instantiate();
            VisualElement titleInstance = _titleScreenAsset.Instantiate();

            // Instantiate() wraps each UXML's content in an unstyled TemplateContainer.
            // Root defaults to flex-direction: column, so with a single position:absolute
            // child (our "screen"/"hud-bar" root element, taken out of flow) the wrapper's
            // auto content-height collapses to 0. Stretch every wrapper to fill the panel
            // explicitly so the absolutely-positioned content inside has a real box to
            // anchor against.
            StretchToFill(feedInstance);
            StretchToFill(profileInstance);
            StretchToFill(conceptInstance);
            StretchToFill(productionInstance);
            StretchToFill(polishInstance);
            StretchToFill(scoreInstance);
            StretchToFill(shopInstance);
            StretchToFill(hudInstance);
            StretchToFill(appShellInstance);
            StretchToFill(summaryInstance);
            StretchToFill(hustlePickerInstance);
            StretchToFill(eventCardInstance);
            StretchToFill(milestoneCardInstance);
            StretchToFill(usernameInstance);
            StretchToFill(toastInstance);
            StretchToFill(titleInstance);

            root.Add(feedInstance);
            root.Add(profileInstance);
            root.Add(conceptInstance);
            root.Add(productionInstance);
            root.Add(polishInstance);
            root.Add(scoreInstance);
            root.Add(shopInstance);
            root.Add(hudInstance);    // HUD added before Title so Title always paints topmost
            // SPEC-ui-layout-v2.md §3.1: AppShell added immediately after HudBar so it
            // paints above every screen (incl. the Feed scroll) and below Summary/Event/
            // Milestone/Title cards, which must cover the nav.
            root.Add(appShellInstance);
            root.Add(summaryInstance); // above the HUD (it can appear over any in-game screen)
            root.Add(hustlePickerInstance); // PLAN-economy-pacing-v2 Phase 4 item 3: player-opened, above the HUD, below the game-triggered Event/Milestone interrupts
            root.Add(eventCardInstance); // SPEC-events.md §8.1: immediately after summary, below Title
            root.Add(milestoneCardInstance); // SPEC-milestones.md §7.5: after summary/event, below Title
            root.Add(toastInstance); // SPEC-content-mastery.md §8: non-blocking, paints above every screen; below the modal-blocking cards above so a toast never visually competes with one
            root.Add(usernameInstance); // SPEC-content-identity.md §6: above every card overlay (first-run has nothing else on screen; the Profile-edit modal must sit above Profile), below Title

            // SPEC-milestones.md §7.4: celebration-fx-layer sits ABOVE the milestone card
            // instance and BELOW the title instance — confetti must fall over the card.
            var celebrationFxLayer = new VisualElement { name = "celebration-fx-layer", pickingMode = PickingMode.Ignore };
            StretchToFill(celebrationFxLayer);
            root.Add(celebrationFxLayer);

            root.Add(titleInstance);   // Title always paints topmost

            VisualElement feedRoot = feedInstance.childCount > 0 ? feedInstance[0] : feedInstance;
            VisualElement profileRoot = profileInstance.childCount > 0 ? profileInstance[0] : profileInstance;
            VisualElement conceptRoot = conceptInstance.childCount > 0 ? conceptInstance[0] : conceptInstance;
            VisualElement productionRoot = productionInstance.childCount > 0 ? productionInstance[0] : productionInstance;
            VisualElement polishRoot = polishInstance.childCount > 0 ? polishInstance[0] : polishInstance;
            VisualElement scoreRoot = scoreInstance.childCount > 0 ? scoreInstance[0] : scoreInstance;
            VisualElement shopRoot = shopInstance.childCount > 0 ? shopInstance[0] : shopInstance;
            VisualElement hudRoot = hudInstance.childCount > 0 ? hudInstance[0] : hudInstance;
            VisualElement appShellRoot = appShellInstance.childCount > 0 ? appShellInstance[0] : appShellInstance;
            VisualElement summaryRoot = summaryInstance.childCount > 0 ? summaryInstance[0] : summaryInstance;
            VisualElement hustlePickerRoot = hustlePickerInstance.childCount > 0 ? hustlePickerInstance[0] : hustlePickerInstance;
            VisualElement eventCardRoot = eventCardInstance.childCount > 0 ? eventCardInstance[0] : eventCardInstance;
            VisualElement milestoneCardRoot = milestoneCardInstance.childCount > 0 ? milestoneCardInstance[0] : milestoneCardInstance;
            VisualElement usernameRoot = usernameInstance.childCount > 0 ? usernameInstance[0] : usernameInstance;
            VisualElement toastRoot = toastInstance.childCount > 0 ? toastInstance[0] : toastInstance;
            VisualElement titleRoot = titleInstance.childCount > 0 ? titleInstance[0] : titleInstance;

            HudView = new HudBarView(hudRoot);
            HudView.Bind(Hud);
            HudView.SetClockIcons(_clockSunIcon, _clockMoonIcon);

            Shell = new AppShellView(appShellRoot);
            Shell.TabSelected += OnTabSelected;
            Shell.CreateClicked += OnCreateClicked;
            // SPEC-economy-time.md §3.4 (R2): CtaMode.Rest is never set again, so
            // Shell.RestClicked never fires — the subscription itself is dropped.
            Shell.CurveChipClicked += OnCurveChipClicked;
            Shell.Bind(Home);

            SummaryView = new SummaryCardView(summaryRoot);
            SummaryView.Dismissed += OnSummaryDismissed;

            // PLAN-economy-pacing-v2 Phase 4 item 3.
            HustlePickerView = new HustlePickerView(hustlePickerRoot);
            HustlePickerView.WorkClicked += OnHustleWorkClicked;
            HustlePickerView.Dismissed += () => HustlePickerView.Hide();
            HudView.HustleEntryClicked += OnHustleEntryClicked;

            EventCardView = new EventCardView(eventCardRoot);
            EventCardView.ChoicePicked += OnEventChoicePicked;
            EventCardView.Skipped += OnEventSkipped;
            EventCardView.Dismissed += OnEventCardDismissed;

            MilestoneCardView = new MilestoneCardView(milestoneCardRoot, celebrationFxLayer, _confettiFrames);
            MilestoneCardView.Dismissed += OnMilestoneCardDismissed;

            FeedView = new FeedScreenView(feedRoot, _postCardAsset, _heartBurstFrames);
            FeedView.Bind(Home);

            ProfileView = new ProfileScreenView(profileRoot);
            // SPEC-content-identity.md §6/§8: wired once here (not per-Bind, the
            // Shell.TabSelected precedent above) — EditHandleRequested/PivotClicked are
            // per-instance events, not per-visit VM data.
            ProfileView.EditHandleRequested += OpenUsernameEditModal;
            ProfileView.PivotClicked += OnPivotClicked;

            UsernameView = new UsernameScreenView(usernameRoot);
            ToastView = new ToastView(toastRoot);

            ConceptView = new ConceptScreenView(conceptRoot);
            // SPEC-ui-layout-v2.md §5 BuildViews row precedent: live for the modal's
            // whole lifetime (like Shell.Bind), not per-Enter — a rotation while the
            // picker is open should move the chip live, same as TrendChanged already
            // does for the TRENDING chip on each tile (ConceptFlowState.OnTrendChanged).
            Home.NextPostReachBonusPercentChanged += ConceptView.SetReachBonus;

            ProductionView = new ProductionScreenView(productionRoot);
            PolishView = new PolishScreenView(polishRoot);

            ScorePreviewView = new ScorePreviewScreenView(scoreRoot);
            ScorePreviewView.PostClicked += OnPostClicked;

            ShopView = new ShopScreenView(shopRoot);
            ShopView.BackClicked += OnShopBack;

            // PLAN-economy-pacing-v2 Phase 4 item 6: the Bills section lives inside the
            // same shopRoot document (ShopScreen.uxml), so it shares ShopScreenView's
            // root query rather than needing its own screen slot.
            BillsView = new BillsSectionView(shopRoot);
            BillsView.PayClicked += OnBillsPayClicked;

            TitleView = new TitleScreenView(titleRoot, _bootstrap.HasSaveAtBoot, _heartBurstFrames);
            TitleView.ContinueRequested += OnContinueRequested;
            TitleView.NewGameRequested += OnNewGameRequested;
        }

        /// <summary>Internal (not private) so <see cref="Room.RoomDioramaView"/> can apply the
        /// identical stretch+ignore-picking treatment to the diorama wrapper without duplicating
        /// this method — both live in the Game.Presentation assembly.</summary>
        internal static void StretchToFill(VisualElement wrapper)
        {
            wrapper.style.position = Position.Absolute;
            wrapper.style.left = 0;
            wrapper.style.right = 0;
            wrapper.style.top = 0;
            wrapper.style.bottom = 0;

            // The wrapper is a pure layout shim (see BuildViews comment above) with no
            // visual content of its own. UI Toolkit's default picking mode is Position,
            // so a full-screen, always-present wrapper would otherwise be hit-tested as
            // a transparent pane sitting on top of every other screen and swallow every
            // pointer/click event that doesn't land on its own children (e.g. the HUD
            // wrapper, added last so it paints above the active screen, would eat every
            // click anywhere outside the small HUD bar itself — including the Create
            // Content button). Ignore it for picking so hit-tests fall through to the
            // real interactive content underneath.
            wrapper.pickingMode = PickingMode.Ignore;
        }

        /// <summary>SPEC-ui-layout-v2.md §6: converts <c>Screen.safeArea</c> into panel-space
        /// px and pushes it to the top bar (and, once the app shell exists, the nav bar's
        /// safe-bottom padding + the shell chips' bottom offset). Editor-only debug
        /// overrides (<see cref="DebugSetSafeArea"/>) win over the real device value —
        /// the mockup's notch/home-indicator indicator band is not reproducible in a
        /// plain GameView otherwise.</summary>
        private void ApplySafeArea(Rect panelRect)
        {
            if (panelRect.width <= 0f || panelRect.height <= 0f) return;

            Rect safe = Screen.safeArea;
            SafeAreaInsets insets = SafeAreaMetrics.Compute(
                Screen.width, Screen.height, safe.x, safe.y, safe.width, safe.height,
                panelRect.width, panelRect.height);

            float top = _debugSafeTopOverride >= 0f ? _debugSafeTopOverride : insets.Top;
            float bottom = _debugSafeBottomOverride >= 0f ? _debugSafeBottomOverride : insets.Bottom;

            HudView?.SetSafeTop(top);
            // PLAN-room-hud-v2 Phase 3: energy dock rides the same geometry push — its
            // top is pure math over panel size + safe bottom (HudDockMetrics.DockTopPx).
            HudView?.SetDockLayout(panelRect.width, panelRect.height, bottom);
            Shell?.SetSafeBottom(bottom); // Shell wired in §11 step 5 (AppShell skeleton); null until then.
        }

        private float _debugSafeTopOverride = -1f;
        private float _debugSafeBottomOverride = -1f;

        /// <summary>SPEC-ui-layout-v2.md §5.1: the single per-screen visibility/policy
        /// dispatch. Home has no screen view of its own — the room + shell ARE the
        /// screen (§3.1).</summary>
        public void ShowScreen(ScreenKind kind)
        {
            _currentScreenKind = kind;

            ShellMode mode = NavPolicy.ModeFor(kind);
            if (NavPolicy.IsTabScreen(kind)) _tabs.SetCurrent(NavPolicy.TabFor(kind));
            AppTab tab = _tabs.Current;

            FeedView.SetVisible(kind == ScreenKind.Feed);
            ProfileView.SetVisible(kind == ScreenKind.Profile);
            ConceptView.SetVisible(kind == ScreenKind.Concept);
            ProductionView.SetVisible(kind == ScreenKind.Production);
            PolishView.SetVisible(kind == ScreenKind.Polish);
            ScorePreviewView.SetVisible(kind == ScreenKind.ScorePreview);
            ShopView.SetVisible(kind == ScreenKind.Shop);
            TitleView.SetVisible(kind == ScreenKind.Title);
            // SPEC-content-identity.md §6: guarded — while the Profile-edit modal is
            // open (_usernameModalOpen, set by OpenUsernameEditModal/CloseUsernameEditModal,
            // NOT routed through this dispatch), an unrelated screen transition must not
            // silently yank it away out from under the player.
            if (!_usernameModalOpen) UsernameView.SetVisible(kind == ScreenKind.Username);
            // ScreenKind.Home / Sleep have no screen view — the room + shell ARE the screen.

            _diorama.SetVisible(NavPolicy.IsRoomVisible(mode, tab));
            HudView.SetVisible(NavPolicy.IsTopBarVisible(mode));
            // PLAN-room-hud-v2 Phase 3 item 2: dock policy (Home + create flow + Sleep)
            // replaces the superseded ArePipsVisible (Home/Sleep only). The dock itself
            // now hosts the wallet-delta chip (SPEC-economy-time.md §3.3), not energy.
            HudView.SetPipsVisible(NavPolicy.IsWalletDockVisible(mode, tab));
            // PLAN-economy-pacing-v2 Phase 4 item 3: Home-tab-only, same policy as the
            // shell chips below.
            HudView.SetHustleEntryVisible(NavPolicy.AreShellChipsVisible(mode, tab));
            Shell.SetVisible(NavPolicy.IsNavBarVisible(mode));
            Shell.SetChipsVisible(NavPolicy.AreShellChipsVisible(mode, tab));
            if (NavPolicy.IsTabScreen(kind)) Shell.SetActiveTab(tab);

            _inTitle = kind == ScreenKind.Title;

            // ScreenKind.Sleep is append-only-kept (R3) but never routed to any more —
            // the bed tap (OnBedTapped) calls _ambient.BeginSleepSequence() directly and
            // never calls ShowScreen(Sleep). The guard stays, harmlessly inert.
            if (mode != ShellMode.Title && kind != ScreenKind.Sleep) _ambient.SetScreen(kind);
        }

        /// <summary>SPEC-ui-layout-v2.md §2.3: the single tab-flow-state dispatch —
        /// every tab tap and every modal-exit routes through here.</summary>
        public void GoToTab(AppTab tab)
        {
            switch (tab)
            {
                case AppTab.Home: Machine.ChangeState(new HomeFlowState(this)); break;
                case AppTab.Feed: Machine.ChangeState(new FeedFlowState(this)); break;
                case AppTab.Shop: Machine.ChangeState(new ShopFlowState(this)); break;
                case AppTab.Profile: Machine.ChangeState(new ProfileFlowState(this)); break;
            }
        }

        private void OnContinueRequested() => _bootstrap.ContinueGame();

        /// <summary>SPEC-content-identity.md §6: New Game no longer starts the session
        /// directly — it routes to the first-run Username screen (after
        /// TitleMenuModel's own erase-confirm dialog, which already resolved before
        /// NewGameRequested ever fires); UsernameFlowState's Confirm/Skip is what
        /// finally calls GameBootstrap.StartNewGame.</summary>
        private void OnNewGameRequested() => Machine.ChangeState(new UsernameFlowState(this));

        /// <summary>The single call site GameBootstrap.StartNewGame is invoked from for
        /// the first-run path — UsernameFlowState's Confirm/Skip handlers both funnel
        /// here.</summary>
        public void CompleteFirstRun(string username) => _bootstrap.StartNewGame(username);

        private bool _usernameModalOpen;

        /// <summary>SPEC-content-identity.md §6: Profile's #handle-edit-button handler.
        /// Cooldown-gated at the door — ProfileScreenView's own shake fires instead of
        /// opening the modal when Identity.CanRename is false, so this is only reached
        /// on a genuinely allowed rename.</summary>
        private void OpenUsernameEditModal()
        {
            if (Facade?.Identity == null) return;

            _usernameModalOpen = true;
            UsernameView.Configure(IdentityConfigCore);
            UsernameView.EnterEditMode(Facade.Identity.Username);
            UsernameView.SetVisible(true);
            UsernameView.Confirmed += OnUsernameEditConfirmed;
            UsernameView.SkippedOrCancelled += OnUsernameEditCancelled;
        }

        private void OnUsernameEditConfirmed(string text)
        {
            Game.Core.Identity.UsernameRejection rejection = Facade.Identity.TryRename(text);

            // None (success) and Unchanged (typed back their own current handle — free,
            // no mutation, SPEC-content-identity.md §2) both close the modal quietly.
            // Anything else (e.g. CooldownActive racing the clock mid-type — the client-
            // side structural Validate the field already ran cannot see this) shows the
            // rejection inline and keeps the modal open, exactly like a failed first-run
            // confirm tap.
            if (rejection != Game.Core.Identity.UsernameRejection.None
                && rejection != Game.Core.Identity.UsernameRejection.Unchanged)
            {
                UsernameView.ShowRejection(rejection, Facade.Identity.DaysUntilRename);
                return;
            }

            CloseUsernameEditModal();
            if (rejection == Game.Core.Identity.UsernameRejection.None)
            {
                // HUD relabels itself via Facade.UsernameChanged -> OnUsernameChanged;
                // Profile needs an explicit re-bind since it is a per-visit snapshot VM.
                ProfileView.Bind(BuildProfileViewModel());
            }
        }

        private void OnUsernameEditCancelled() => CloseUsernameEditModal();

        private void CloseUsernameEditModal()
        {
            _usernameModalOpen = false;
            UsernameView.SetVisible(false);
            UsernameView.Confirmed -= OnUsernameEditConfirmed;
            UsernameView.SkippedOrCancelled -= OnUsernameEditCancelled;
        }

        /// <summary>SPEC-content-mastery.md §5: blanket, no target topic, no
        /// energy/tick cost — TryAnnouncePivot() itself is the gate (Expert + off
        /// cooldown); on success ForceSave is handled centrally by SaveController's own
        /// PivotAnnounced subscription (the milestone-claim/rename precedent), so this
        /// only needs to refresh the Profile VM the button lives on.</summary>
        private void OnPivotClicked()
        {
            if (Facade?.Mastery == null) return;
            if (Facade.Mastery.TryAnnouncePivot())
            {
                ProfileView.Bind(BuildProfileViewModel());
            }
        }

        /// <summary>SPEC-ui-layout-v2.md §2.4: records the tab the modal was opened from
        /// so Cancel/Back/Post can return to it (R2 — mid-Create tab switching is
        /// structurally impossible, the nav bar is hidden for the whole modal span).</summary>
        private void OnCreateClicked()
        {
            _tabs.BeginModal();
            // SPEC-content-pacing.md §3/§FLAGS F1: the clock pauses for the whole Create
            // modal (deliberating is free; committing costs hours via PacingService.
            // AdvanceStage). Reverses GameBootstrap's old header note, which predates a
            // creation that costs game time.
            if (Facade != null) Facade.Clock.IsPaused = true;
            Machine.ChangeState(new ConceptFlowState(this));
        }

        private void OnShopBack() => GoToTab(AppTab.Home);

        /// <summary>SPEC-content-creation.md §7/§10: the single Back/Cancel path for
        /// all three creation-flow screens (Concept/Production/Polish) — drops the
        /// session (Spec B §5 binding: no GameState mutation, no energy spent,
        /// committed ticks stand) and clears any captured plan before resuming the
        /// clock and returning to the originating tab.</summary>
        public void CancelCreationAndReturn()
        {
            Facade?.CancelCreation();
            PendingPlan = null;
            EndModalAndGoTo();
        }

        /// <summary>SPEC-content-pacing.md §7: "the hour label steps with a 0.4s pop" —
        /// called by each creation-flow state immediately after a successful
        /// CommitCreationStage. The label's text updates itself via the live
        /// Facade.Clock.Ticked/DayAdvanced subscription (RefreshClockChip); this only
        /// adds the punch.</summary>
        public void PopClockChip() => HudView.PopClock();

        /// <summary>SPEC-content-creation.md §4.3/§10 + PLAN-room-hud-v2 Phase 4 item 2:
        /// the stage's commit-cost label, action + cost in words ("Start Production (3h)";
        /// a gear-zeroed stage drops the suffix instead of "FREE"). Concept (index 0) is
        /// never zeroed. Formatting is pure in CreationStageLabels (EditMode-tested).</summary>
        public string StageCostLabel(int stageIndex)
        {
            return Views.CreationStageLabels.CommitLabel(stageIndex, EffectiveStageTicks(stageIndex), HoursPerTick);
        }

        /// <summary>PLAN-room-hud-v2 Phase 4 item 2: Polish commits via card pick (no
        /// button, SPEC-content-creation.md §10), so its time cost is stated by this
        /// caption under the screen title instead.</summary>
        public string PolishStageCostCaption()
        {
            return Views.CreationStageLabels.PolishCostCaption(EffectiveStageTicks(2), HoursPerTick);
        }

        private int EffectiveStageTicks(int stageIndex)
        {
            int[] baseTicks = Facade.DayCycle.CreationStageTicks;
            int reduction = Facade.Gear.CurrentEffortModifiers.StageTickReduction;
            int[] effective = Game.Core.Creation.CreationTicks.EffectiveStageTicks(baseTicks, reduction);
            return effective[stageIndex];
        }

        private int HoursPerTick => 24 / Facade.Clock.TicksPerGameDay;

        /// <summary>SPEC-content-pacing.md §3: the "every modal exit path" choke point —
        /// publish, cancel, and back all resume the clock through this single method
        /// before dispatching GoToTab(_tabs.EndModal()).</summary>
        private void EndModalAndGoTo()
        {
            if (Facade != null) Facade.Clock.IsPaused = false;
            GoToTab(_tabs.EndModal());
        }

        /// <summary>SPEC-ui-layout-v2.md §2.4: guarded against the mode the CURRENT
        /// screen is actually in — nav taps are structurally impossible to reach while
        /// the nav bar is hidden (Modal/Sleep/Title), but the DebugForceTab hook
        /// bypasses the UI entirely and must respect the same guard.</summary>
        private void OnTabSelected(AppTab tab)
        {
            ShellMode mode = NavPolicy.ModeFor(_currentScreenKind);
            if (_tabs.TrySwitch(tab, mode)) GoToTab(tab);
        }

        private void OnCurveChipClicked() => GoToTab(AppTab.Feed);

        /// <summary>SPEC-economy-time.md §4: the bed tap, restated as a pure-flavor
        /// rule. Guarded to HomeFlowState only — the bed-hit rect is always live on the
        /// diorama, but only Home should be able to trigger the ambient sleep sequence.
        /// AmbientSleep -&gt; _ambient.BeginSleepSequence() and NOTHING else (no screen
        /// change, no Clock.Speed write, no ticks, no summary, no state mutation — E1′,
        /// test C3); Denied -&gt; the bed-denied shake.</summary>
        private void OnBedTapped()
        {
            if (!(Machine.Current is HomeFlowState)) return;

            BedTapOutcome outcome = BedInteraction.Resolve(IsNight());
            if (outcome == BedTapOutcome.Denied)
            {
                _diorama.PlayBedDeniedShake();
                return;
            }

            _ambient.BeginSleepSequence();
        }

        /// <summary>True (not-night) when Facade doesn't exist yet.</summary>
        private bool IsNight()
        {
            if (Facade == null) return false;
            return new GameClockNightWindow(Facade.Clock, Facade.DayCycle).IsNight(DateTime.Now);
        }

        private void OnSummaryDismissed()
        {
            SummaryView.Hide();
            // SPEC-events.md §8.4 call site (c) / SPEC-milestones.md §7.5: covers
            // "Welcome back" then the milestone card then the event, on Home.
            TryPresentPendingOverlay();
        }

        /// <summary>SPEC-milestones.md §7.5: replaces TryPresentPendingEvent — one
        /// method, precedence summary card (already gated by SummaryView.IsShowing)
        /// -&gt; milestone card (the payoff) -&gt; event card. Five call sites: (a)
        /// HomeFlowState.Enter (publish->Home, shop/picker->Home, cold boot), (b) the
        /// Facade.EventRaised subscription (a day-change fire while idling on Home),
        /// (c) OnSummaryDismissed above, (d) OnMilestoneCardDismissed, (e)
        /// OnEventCardDismissed (its own comment already named itself "a hook point
        /// for future chaining" — this is that future). Idempotent, so all five may
        /// fire.</summary>
        public void TryPresentPendingOverlay()
        {
            if (MilestoneCardView == null || EventCardView == null || SummaryView == null) return;
            if (MilestoneCardView.IsShowing || EventCardView.IsShowing || SummaryView.IsShowing) return;
            if (!(Machine.Current is HomeFlowState)) return;

            if (Facade?.Milestones?.Pending is Game.Core.MilestoneDef m)
            {
                MilestoneCardView.Show(BuildMilestoneVm(m));
                // SPEC-milestones.md §7.5/§7.3: F0.9 precedent — ForceState leaves
                // _isHomeContext == false, so OnMilestoneCardDismissed's
                // SetScreen(Home) below re-enters normal ambient walking cleanly.
                _ambient.ForceState(AmbientState.Celebrate);
                return;
            }

            Game.Core.EventDef def = Facade?.Events?.Pending;
            if (def == null) return;

            EventCardView.Show(BuildEventCardViewModel(def));
        }

        private EventCardViewModel BuildEventCardViewModel(Game.Core.EventDef def)
        {
            (Color tint, Sprite icon) = ResolveEventVisuals(def.Id);
            return new EventCardViewModel(def, tint, icon);
        }

        private MilestoneCardViewModel BuildMilestoneVm(Game.Core.MilestoneDef def)
        {
            (Sprite decor, Sprite cardIcon) = ResolveMilestoneVisuals(def.Id);
            Sprite icon = cardIcon != null ? cardIcon : decor;
            return new MilestoneCardViewModel(def, icon, decor != null);
        }

        /// <summary>Mirrors ResolveEventVisuals/ResolveTopicVisuals exactly:
        /// Game.Core.MilestoneDef cannot carry a Sprite (noEngineReferences), so the
        /// decor/card icon are looked up by id from the MilestoneCatalogSO asset.</summary>
        private (Sprite decor, Sprite cardIcon) ResolveMilestoneVisuals(string milestoneId)
        {
            MilestoneCatalogSO catalogAsset = _bootstrap.MilestoneCatalogAsset;
            if (catalogAsset != null)
            {
                foreach (MilestoneSO m in catalogAsset.Milestones)
                {
                    if (m != null && m.Id == milestoneId) return (m.DecorSprite, m.CardIcon);
                }
            }
            return (null, null);
        }

        private static readonly Color DefaultEventAvatarTint = new Color(0.639f, 0.447f, 0.302f); // --color-avatar #A3724D

        /// <summary>Mirrors ResolveTopicVisuals exactly (SPEC-events.md §7's own logged
        /// deviation): EventDef (Core) cannot carry Color/Sprite, so the tint/icon are
        /// looked up by id from the EventCatalogSO asset.</summary>
        private (Color tint, Sprite icon) ResolveEventVisuals(string eventId)
        {
            EventCatalogSO catalogAsset = _bootstrap.EventCatalogAsset;
            if (catalogAsset != null)
            {
                foreach (EventSO e in catalogAsset.Events)
                {
                    if (e != null && e.Id == eventId) return (e.AvatarTint, e.AvatarIcon);
                }
            }
            return (DefaultEventAvatarTint, null);
        }

        private void OnEventRaised(Game.Core.EventDef def)
        {
            TryPresentPendingOverlay();
        }

        private void OnEventResolved(Game.Core.EventDef def, int choiceIndex, Game.Core.EventEffects applied)
        {
            var rows = EventCardViewModel.BuildResultRows(def.Choices[choiceIndex], applied);
            EventCardView.ShowResult(rows);
            RefreshEventBoostBadges();
        }

        private void OnNextPostModifierChanged(double multiplier)
        {
            RefreshEventBoostBadges();
        }

        private void RefreshEventBoostBadges()
        {
            int percent = Facade?.Events?.NextPostReachBonusPercent ?? 0;
            Home.SetNextPostReachBonusPercent(percent);
        }

        private void OnEventChoicePicked(int choiceIndex)
        {
            Facade?.Events?.Resolve(choiceIndex);
        }

        private void OnEventSkipped()
        {
            Facade?.Events?.Skip();
        }

        private void OnEventCardDismissed()
        {
            // Nothing further to do here: state.PendingEventId already cleared at
            // resolve; badges already refreshed by OnNextPostModifierChanged/
            // OnEventResolved. SPEC-milestones.md §7.5: this comment named itself "a
            // hook point for future chaining" — this is that future, so an event
            // queued behind a just-dismissed card still gets presented (idempotent
            // with the other four call sites, harmless if nothing is pending).
            TryPresentPendingOverlay();
        }

        /// <summary>SPEC-milestones.md §7.5: tap dismissal (button or scrim) ->
        /// ClearPending() -> Hud.SetTitle(...) (pops via HudBarView's own
        /// TitleChanged handler) -> ambient back to Home -> chain to any queued
        /// overlay behind this one.</summary>
        private void OnMilestoneCardDismissed()
        {
            Facade?.Milestones?.ClearPending();
            Hud.SetTitle(Facade?.Milestones?.CurrentTitle ?? "");
            _ambient.SetScreen(ScreenKind.Home);
            TryPresentPendingOverlay();
        }

        /// <summary>SPEC-milestones.md §7.6: pops EVERY plaque claimed this
        /// evaluation (not just the one the card celebrates) — the correct handling
        /// for a multi-cross evaluation (§2.1 rule 3).</summary>
        private void OnMilestoneClaimed(Game.Core.MilestoneDef def, long cashCredited)
        {
            _diorama.SetMilestoneDecor(def.Id, true);
            _diorama.PlayMilestoneDecorFx(def.Id);
        }

        private void OnMilestoneCelebrationPending(Game.Core.MilestoneDef def)
        {
            TryPresentPendingOverlay();
        }

        /// <summary>SPEC-content-identity.md §6: a Profile rename is the only source of
        /// this event once EnterGameplay's initial sync has already run.</summary>
        private void OnUsernameChanged(string newHandle)
        {
            Hud.SetHandle(newHandle);
        }

        /// <summary>SPEC-content-mastery.md §8: tier-up toast + the milestone celebrate-
        /// pose plumbing (CelebrationMotion/AmbientState.Celebrate), reused verbatim.
        /// Guarded to Home context exactly like TryPresentPendingOverlay's own guard —
        /// a tier-up landing mid-Create (publish happens inside the Create modal, just
        /// before EndModalAndGoTo returns to Home) still shows the toast, it just skips
        /// the room pose since there is no room visible to celebrate in yet.</summary>
        private void OnMasteryTierUp(string topicId, int newTier)
        {
            string name = ResolveTopicVisuals(topicId).name;
            string tierName = Facade.Mastery?.TierName(newTier) ?? "";
            ToastView?.Show($"{name.ToUpperInvariant()} · {tierName.ToUpperInvariant()}!");
            if (Machine?.Current is HomeFlowState) _ambient.ForceState(AmbientState.Celebrate);
        }

        /// <summary>SPEC-content-mastery.md §5/§8: only fires on a genuine gain (the
        /// derivation only ever climbs while playing normally — see MasteryService.
        /// SpecializationTopicId), never on losing one.</summary>
        private void OnSpecializationChanged(string newTopicId, string previousTopicId)
        {
            if (string.IsNullOrEmpty(newTopicId)) return;
            string name = ResolveTopicVisuals(newTopicId).name;
            ToastView?.Show($"You're now a {name} creator");
        }

        /// <summary>SPEC-content-mastery.md §4.3: the burst/badge/attribution live on the
        /// feed card itself (PostCardViewModel.WasHyped, set from OnPostPublished) —
        /// this handler exists only as the documented hook point for a future live-view
        /// beat; kept explicit rather than silently unwired.</summary>
        private void OnPostHyped(ContentPiece piece)
        {
        }

        private void OnPivotAnnounced()
        {
            ToastView?.Show("Pivot announced — audience churn softened for 7 days");
        }

        /// <summary>SPEC-economy-time.md §4: no-op now — sleep is pure ambience with no
        /// flow state to force-exit (BeginSleepSequence never changes ScreenKind, never
        /// pauses the clock). Kept declared, called from SaveController.OnApplicationPause
        /// unchanged, so that call site needs no edit.</summary>
        public void ForceExitSleepOnPause()
        {
        }

        /// <summary>SPEC-content-pacing.md §5/§FLAGS F8: OnApplicationPause(true) (or
        /// quit) mid-creation force-cancels — clock resumes, modal ends back to the
        /// originating tab, no energy spent (charged at publish only), and the committed
        /// hours simply stand. No new save field: the session was never persisted.
        /// Called explicitly from SaveController.OnApplicationPause, alongside
        /// ForceExitSleepOnPause.</summary>
        public void ForceCancelCreateOnPause()
        {
            if (Machine == null) return;
            bool inCreateModal = Machine.Current is ConceptFlowState
                || Machine.Current is ProductionFlowState
                || Machine.Current is PolishFlowState
                || Machine.Current is ScorePreviewFlowState;
            if (!inCreateModal) return;

            if (Facade != null)
            {
                Facade.Clock.IsPaused = false;
                Facade.CancelCreation();
            }
            PendingPlan = null;
            GoToTab(_tabs.EndModal());
        }

        /// <summary>Shown from EnterGameplay (cold-boot) or OnCatchUpCompleted
        /// (pause-resume) — title "Welcome back", subtitle "You were away {humanized}"
        /// plus the capped-away note when WasCapped (spec §5.5).</summary>
        public void ShowOfflineSummary(CatchUpSummary summary)
        {
            if (!summary.HasContent) return;
            string subtitle = "You were away " + NumberFormatter.FormatDuration(summary.RealSecondsAway);
            if (summary.WasCapped) subtitle += " (the world moves up to 8 days while you're away)";
            SummaryView.Show("Welcome back", subtitle, summary);
        }

        private void OnPostClicked()
        {
            PublishPending();
            EndModalAndGoTo();
        }

        /// <summary>SPEC-content-creation.md §7: the new plan-based publish path —
        /// TryPublishPost(plan) is non-throwing (unlike the legacy PublishPost(topicId)
        /// wrapper this replaces), matching the fact that by this point the modal has
        /// already walked the player through the whole session; a failure here is
        /// silently a no-op rather than an exception, mirroring PublishAttempt's own
        /// non-throwing contract everywhere else it is consumed.</summary>
        private void PublishPending()
        {
            if (!PendingPlan.HasValue) return;
            PublishAttempt attempt = Facade.TryPublishPost(PendingPlan.Value);
            PendingPlan = null;

            // SPEC-content-mastery.md §8: churn is only known AFTER TryPublishPost
            // returns (Mastery.ApplyOffSpecChurn runs after PostPublished fires, per
            // the pinned publish-path order — piece.OffSpecChurn is not yet set inside
            // OnPostPublished itself, but the same ContentPiece reference IS mutated
            // before this call returns).
            if (attempt.Success && attempt.Piece != null && attempt.Piece.OffSpecChurn > 0)
            {
                string specTopic = ResolveTopicVisuals(Facade.Mastery?.SpecializationTopicId ?? "").name;
                ToastView?.Show($"−{attempt.Piece.OffSpecChurn} followers · they came for {specTopic}");
            }
        }

        /// <summary>SPEC-content-creation.md §10, SPEC-content-mastery.md §8: the
        /// Concept screen's 12-topic grid (icon + name + 0-3 mastery tier pips +
        /// TRENDING chip) and 5-format chip row.</summary>
        public ConceptViewModel BuildConceptOptions()
        {
            var topics = new List<ConceptTopicVM>(TopicAssetsById.Count);
            foreach (TopicSO topic in _bootstrap.TopicCatalog.Topics)
            {
                TopicDef def = TopicDefsById[topic.Id];
                int predicted = ScoreGenerator.ComputeFreshness(Facade.State, def, Cfg);
                bool isTrending = Facade.Trends.IsTrending(topic.Id);
                int tier = Facade.Mastery?.TierFor(topic.Id) ?? 0;
                Sprite badge = (_masteryTierBadges != null && tier >= 0 && tier < _masteryTierBadges.Length) ? _masteryTierBadges[tier] : null;
                topics.Add(new ConceptTopicVM(topic.Id, topic.DisplayName, topic.Icon, topic.AccentColor, tier, badge, predicted, isTrending));
            }

            var formats = new List<ConceptFormatVM>();
            if (_bootstrap.FormatCatalogAsset != null)
            {
                // PLAN-economy-pacing-v2 Phase 4 item 2: price + affordability read at
                // the cheapest possible tier (Scrappy, cost 0) -- the format's own
                // BaseCostCash is the floor a player must clear before any budget tier
                // is even chosen; the running-cost chip covers the tier's own add-on.
                long cash = Facade.Wallet.Cash;
                foreach (FormatSO format in _bootstrap.FormatCatalogAsset.Formats)
                {
                    if (format == null) continue;
                    formats.Add(new ConceptFormatVM(format.Id, format.DisplayName, format.Icon,
                        format.BaseCostCash, format.BaseCostCash <= cash));
                }
            }

            return new ConceptViewModel(topics, formats);
        }

        /// <summary>SPEC-shop-room.md §3.5: maps GearCatalogAsset.Lines -&gt; ShopLineSource (line
        /// order preserved) and each GearLineSO.Tiers -&gt; ShopItemSource (tier order preserved),
        /// sourced from the same Facade.Gear/Facade.Wallet the room diorama and HUD already use.</summary>
        public ShopViewModel BuildShopViewModel()
        {
            var sources = new List<ShopLineSource>(_bootstrap.GearCatalogAsset.Lines.Count);
            foreach (GearLineSO line in _bootstrap.GearCatalogAsset.Lines)
            {
                if (line == null) continue;

                var items = new List<ShopItemSource>(line.Tiers.Count);
                foreach (GearSO gear in line.Tiers)
                {
                    if (gear == null) continue;
                    items.Add(new ShopItemSource
                    {
                        GearId = gear.Id,
                        Tier = gear.Tier,
                        DisplayName = gear.DisplayName,
                        Cost = gear.Cost,
                        Axis = gear.Axis,
                        BaselineBonus = gear.BaselineBonus,
                        VarianceDelta = gear.VarianceDelta,
                        Icon = gear.ShopIcon,
                        // PLAN-room-hud-v2 Phase 4 item 4: plan-path payload (SPEC-content-gear.md
                        // §2) so shop copy describes EffortModifiers, not the legacy ScoreAxis.
                        HasEffortData = true,
                        BonusPoints = gear.BonusPoints,
                        CapBonusCreativity = gear.CapBonusCreativity,
                        CapBonusVisuals = gear.CapBonusVisuals,
                        CapBonusProduction = gear.CapBonusProduction,
                        BaselineCreativity = gear.BaselineCreativity,
                        BaselineVisuals = gear.BaselineVisuals,
                        BaselineProduction = gear.BaselineProduction,
                        StageTickReduction = gear.StageTickReduction,
                    });
                }

                sources.Add(new ShopLineSource { LineId = line.Id, DisplayName = line.DisplayName, Items = items });
            }

            return new ShopViewModel(sources, Facade.Gear, Facade.Wallet);
        }

        /// <summary>SPEC-ui-layout-v2.md §9: sourced from the same Facade.State/Milestones
        /// the HUD and room diorama already use. ProfileStats is pure Presentation-side
        /// aggregation over Facade.State.Posts — no Game.Core change.</summary>
        public ProfileViewModel BuildProfileViewModel()
        {
            string followersDisplay = NumberFormatter.FormatHudFollowers(Facade.State.Followers);
            long totalLikes = ProfileStats.TotalLikes(Facade.State.Posts);
            int postsPublished = ProfileStats.PostsPublished(Facade.State.Posts);
            int postsLive = ProfileStats.PostsLive(Facade.State.Posts);
            string title = Facade.Milestones?.CurrentTitle ?? "";

            var milestones = new List<ProfileMilestoneVM>();
            if (_bootstrap.MilestoneCatalogAsset != null)
            {
                foreach (MilestoneSO m in _bootstrap.MilestoneCatalogAsset.Milestones)
                {
                    if (m == null) continue;
                    Sprite icon = m.CardIcon != null ? m.CardIcon : m.DecorSprite;
                    bool claimed = Facade.Milestones?.IsClaimed(m.Id) ?? false;
                    milestones.Add(new ProfileMilestoneVM(m.Id, m.Title, icon, claimed));
                }
            }

            string handle = Facade.Identity?.Username ?? GameState.DefaultUsername;
            bool canRename = Facade.Identity?.CanRename ?? true;
            int daysUntilRename = Facade.Identity?.DaysUntilRename ?? 0;

            string specTopicId = Facade.Mastery?.SpecializationTopicId ?? "";
            string specName = "";
            string specTierName = "";
            Sprite specBadge = null;
            if (!string.IsNullOrEmpty(specTopicId))
            {
                specName = ResolveTopicVisuals(specTopicId).name;
                int specTier = Facade.Mastery.SpecializationTier;
                specTierName = Facade.Mastery.TierName(specTier);
                specBadge = (_masteryTierBadges != null && specTier >= 0 && specTier < _masteryTierBadges.Length) ? _masteryTierBadges[specTier] : null;
            }

            // SPEC-content-mastery.md §8: sorted tier desc then XP desc, catalog order
            // as the final tie-break (mirrors MasteryService.SpecializationTopicId's own
            // tie-break rule, so the headline row and this list agree on "who's first").
            var masteryRows = new List<ProfileMasteryRowVM>();
            foreach (TopicSO topic in _bootstrap.TopicCatalog.Topics)
            {
                int tier = Facade.Mastery?.TierFor(topic.Id) ?? 0;
                string tierName = Facade.Mastery?.TierName(tier) ?? "Newbie";
                int xpToNext = Facade.Mastery?.XpToNextTier(topic.Id) ?? 0;
                masteryRows.Add(new ProfileMasteryRowVM(topic.Id, topic.DisplayName, topic.Icon, tier, tierName, xpToNext));
            }
            int xpByTopic(string id) => Facade.Mastery?.XpFor(id) ?? 0;
            masteryRows.Sort((a, b) =>
            {
                int byTier = b.Tier.CompareTo(a.Tier);
                if (byTier != 0) return byTier;
                return xpByTopic(b.TopicId).CompareTo(xpByTopic(a.TopicId));
            });

            // SPEC-content-mastery.md §5/§8: the Profile button's own gate is stricter
            // than Core's raw CanAnnouncePivot (which is purely cooldown-based and
            // reads true for an untouched-tick, non-Expert player too) — "enabled only
            // SpecializationTier == 3 && CanAnnouncePivot".
            int overallSpecTier = Facade.Mastery?.SpecializationTier ?? 0;
            bool hasMasteryData = Facade.Mastery != null;
            bool canAnnouncePivot = overallSpecTier == 3 && (Facade.Mastery?.CanAnnouncePivot ?? false);
            bool isPivotGraceActive = Facade.Mastery?.IsPivotGraceActive ?? false;
            int daysUntilPivotAvailable = Facade.Mastery?.DaysUntilPivotAvailable ?? 0;
            int pivotGraceDaysRemaining = Facade.Mastery?.PivotGraceDaysRemaining ?? 0;

            return new ProfileViewModel(followersDisplay, totalLikes, postsPublished, postsLive, title, milestones,
                handle, canRename, daysUntilRename,
                specTopicId, specName, specTierName, specBadge,
                masteryRows,
                hasMasteryData, canAnnouncePivot, isPivotGraceActive, daysUntilPivotAvailable, pivotGraceDaysRemaining);
        }

        private void BindFacadeEvents()
        {
            Facade.PostPublished += OnPostPublished;
            Facade.LikesTicked += OnLikesTicked;
            Facade.PostDayAdvanced += OnPostDayAdvanced;
            Facade.PostCompleted += OnPostCompleted;
            Facade.FollowersChanged += OnFollowersChanged;
            Facade.CashChanged += OnCashChanged;
            Facade.PostCashEarned += OnPostCashEarned;
            Facade.Gear.GearPurchased += OnGearPurchased;
            Facade.CatchUpStarted += OnCatchUpStarted;
            Facade.CatchUpCompleted += OnCatchUpCompleted;
            Facade.EventRaised += OnEventRaised;
            Facade.EventResolved += OnEventResolved;
            Facade.NextPostModifierChanged += OnNextPostModifierChanged;
            Facade.MilestoneClaimed += OnMilestoneClaimed;
            Facade.MilestoneCelebrationPending += OnMilestoneCelebrationPending;

            // SPEC-content-identity.md §6: a Profile rename (the only source of this
            // event once the initial EnterGameplay sync has already happened) pops the
            // HUD handle via HudViewModel.SetHandle -> HudBarView.OnHandleChanged.
            Facade.UsernameChanged += OnUsernameChanged;

            // SPEC-content-mastery.md §8: mastery/hype/churn/pivot toasts + celebrate pose.
            Facade.MasteryTierUp += OnMasteryTierUp;
            Facade.SpecializationChanged += OnSpecializationChanged;
            Facade.PostHyped += OnPostHyped;
            Facade.PivotAnnounced += OnPivotAnnounced;

            // SPEC-content-pacing.md §7: clock chip text tracks every tick (including
            // the AdvanceTicks calls CommitCreationStage makes while the clock is
            // paused for real-time purposes — AdvanceTicks fires Ticked/DayAdvanced
            // unconditionally). The pop itself is separate (PopClockChip, called once
            // per successful stage commit).
            Facade.Clock.Ticked += _ => RefreshClockChip();
            Facade.Clock.DayAdvanced += _ => RefreshClockChip();

            // SPEC-economy-time.md §8.3: cross-fades on every tick (a fifth of a 4s
            // tick, so it reads as light shifting). DisplayDay/DayRolled/toast wiring is
            // separate (BindFacadeEvents' day-rollover block below).
            Facade.Clock.Ticked += _ => RefreshAmbientTint();

            if (Facade.Pacing != null)
            {
                Facade.Pacing.BurnoutStateChanged += (k, permille) => RefreshBurnoutChip();
            }

            // SPEC-economy-time.md §5.5: the day-summary toast. Non-blocking, never
            // consulted by TryPresentPendingOverlay -- a milestone card and a day toast
            // can legitimately co-exist on screen.
            Facade.DayRolled += OnDayRolled;

            // PLAN-economy-pacing-v2 Phase 4 items 3/6: bill toasts (content-pack copy)
            // + the Bills view/history log. Subscribed for the whole session (not just
            // while Shop is open) so the history log and the toast both fire correctly
            // even when the player is elsewhere when a bill boundary lands.
            Facade.BillPaid += OnBillPaid;
            Facade.BillMissed += OnBillMissed;
            Facade.Bills.ConsequenceWeekChanged += _ => RefreshBillsSection();
            Facade.Bills.BillDueSoon += OnBillDueSoon;
            Facade.Clock.DayAdvanced += _ => RefreshBillsSection();
        }

        private void OnBillPaid(long amountPaid, long tierAmount)
        {
            string tierId = _bootstrap.BillConfigAsset != null
                ? Game.Presentation.Util.BillCopyLibrary.TierIdFor(_bootstrap.BillConfigAsset.Tiers, tierAmount)
                : "";

            // SPEC-economy-income.md §3.4/CONTENT-PACK §3.4: TryPayNow paying off real
            // arrears reads as the "dig-out" moment (a different line from the routine
            // on-schedule ChargeBill pay), distinguished the only way Presentation can --
            // amountPaid exceeding the plain tier amount means arrears were included.
            string line = amountPaid > tierAmount
                ? Game.Presentation.Util.BillCopyLibrary.DigOutLine(amountPaid)
                : Game.Presentation.Util.BillCopyLibrary.PaidLine(tierId, tierAmount);

            ToastView?.Show(line);
            _billHistory.Add(line);
            RefreshBillsSection();
        }

        private void OnBillMissed(long amountDue, long arrearsAfter)
        {
            bool isSecondConsecutive = amountDue > Facade.Bills.CurrentTierAmount;
            string line = Game.Presentation.Util.BillCopyLibrary.MissedLine(isSecondConsecutive);
            ToastView?.Show(line);
            _billHistory.Add(line);
            RefreshBillsSection();
        }

        /// <summary>SPEC-economy-income.md §8 revision 1: the two-day amber warning
        /// toast. Fixed format (no flavor variants -- CONTENT-PACK §3.2), fires at most
        /// once per bill cycle (BillService's own latch).</summary>
        private void OnBillDueSoon(long amountDue, int daysUntil)
        {
            ToastView?.Show(Game.Presentation.Util.BillCopyLibrary.DueSoonLine(amountDue, daysUntil, Facade.Wallet.Cash));
            RefreshBillsSection();
        }

        private void OnBillsPayClicked()
        {
            Facade.Bills.TryPayNow();
        }

        /// <summary>Re-reads Facade.Bills/Facade.Wallet and pushes the result into
        /// BillsSectionView -- called on every bill event, every day boundary (so "IN N
        /// DAYS" ticks down live while Shop is open) and once on Shop entry
        /// (ShopFlowState.Enter, the PopClockChip precedent for a public wrapper).</summary>
        public void RefreshBillsSection()
        {
            if (BillsView == null || Facade?.Bills == null) return;

            BillsView.Refresh(
                Facade.Bills.CurrentTierAmount,
                Facade.State.BillArrears,
                Facade.Bills.DaysUntilDue,
                IsBillsWarning(),
                Facade.Wallet.Cash);
            BillsView.SetHistory(_billHistory.Entries);
        }

        /// <summary>Mirrors BillService's own §8 warning predicate for the "chip renders
        /// amber" half (the toast fires once via BillDueSoon; this keeps the persistent
        /// chip amber for the rest of the warning window, not just the instant the
        /// toast fired).</summary>
        private bool IsBillsWarning()
        {
            return Facade.Bills.DaysUntilDue > 0
                && Facade.Bills.DaysUntilDue <= Facade.Bills.WarningDays
                && Facade.Wallet.Cash < Facade.Bills.AmountDue;
        }

        // ---- PLAN-economy-pacing-v2 Phase 4 item 3: the side-hustle picker ----

        private void OnHustleEntryClicked()
        {
            HustlePickerView.Show(BuildHustlePickerViewModel());
        }

        private void OnHustleWorkClicked(string hustleId)
        {
            // TryWork is authoritative -- a stale row (e.g. a same-frame double-tap
            // racing the daily cap) simply no-ops; nothing to shake, since an
            // unavailable row shows no WORK button to have tapped in the first place.
            if (Facade.Hustles == null) return;
            Facade.Hustles.TryWork(hustleId);
            HustlePickerView.Refresh(BuildHustlePickerViewModel());
        }

        private HustlePickerViewModel BuildHustlePickerViewModel()
        {
            var rows = new List<HustleRowVM>();
            if (_bootstrap.HustleCatalogAsset != null && Facade.Hustles != null)
            {
                foreach (HustleSO def in _bootstrap.HustleCatalogAsset.Hustles)
                {
                    if (def != null) rows.Add(BuildHustleRow(def));
                }
            }

            int ticksRemaining = Facade.Hustles?.TicksRemainingToday ?? 0;
            return new HustlePickerViewModel(rows, ticksRemaining * HoursPerTick);
        }

        /// <summary>SPEC-economy-income.md §8: unavailable hustles show WHY -- never a
        /// bare grey-out. The two reasons the shipped 3-hustle set can actually reach
        /// are the daily tick cap (any hustle) and use-exhaustion (hustle_sellstuff,
        /// the only finite one) -- follower-window gating exists in Core but no shipped
        /// hustle uses it yet, so that branch is here for correctness, not reachability.</summary>
        private HustleRowVM BuildHustleRow(HustleSO def)
        {
            int flavorIndex = 0;
            foreach (HustleRecord r in Facade.State.Hustles)
            {
                if (r.Id == def.Id) { flavorIndex = r.FlavorIndex; break; }
            }

            int usesRemaining = Facade.Hustles.UsesRemaining(def.Id);
            bool exhausted = usesRemaining <= 0;
            bool offWindow = (def.MinFollowers > 0 && Facade.State.Followers < def.MinFollowers)
                || (def.MaxFollowers > 0 && Facade.State.Followers > def.MaxFollowers);
            bool capped = !exhausted && !offWindow && def.Ticks > Facade.Hustles.TicksRemainingToday;

            bool isAvailable = !exhausted && !offWindow && !capped;
            string reason = exhausted ? "NOTHING LEFT TO SELL"
                : offWindow ? "LOCKED"
                : capped ? "CAP REACHED — TOMORROW"
                : "";

            long pay = Facade.Hustles.PayFor(def.Id);
            string hoursLabel = (def.Ticks * HoursPerTick) + "h";
            string payLabel = "$" + NumberFormatter.FormatCount(pay);

            return new HustleRowVM(def.Id, def.DisplayName, def.FlavorLine(flavorIndex), hoursLabel, payLabel, isAvailable, reason);
        }

        private void OnDayRolled(DaySummary summary)
        {
            // PLAN-economy-pacing-v2 Phase 4 item 4 (P2b deviation 7's carry-forward):
            // the "DAY {n}" pop token rides its own ToastView label now.
            ToastView?.Show(
                Game.Presentation.Util.DaySummaryFormatter.FormatBodyAfterDayToken(summary),
                isSummary: true,
                dayToken: Game.Presentation.Util.DaySummaryFormatter.DayToken(summary));

            // PLAN-economy-pacing-v2 Phase 4 item 1: DayRolloverService resets
            // DayCashIn/DayCashOut to 0 on every boundary (including a suppressed
            // catch-up span, DayRolloverService.OnDayAdvanced) -- the wallet-delta chip
            // must re-sync here too, not just on the next CashChanged, or it would keep
            // showing yesterday's net until the player's first transaction of the new day.
            HudView.SetWalletDelta(Facade.DayRollover.Live.NetCash);
        }

        /// <summary>SPEC-content-pacing.md §7: "D3 · HH:00" — Day = GameClock.CurrentDay,
        /// hour = GameTime.HourOfDay. DayPhase glyph picks the moon only at Night;
        /// Morning/Midday/Evening all show the sun (the manifest supplies exactly one
        /// glyph per state).</summary>
        private void RefreshClockChip()
        {
            // SPEC-economy-time.md §5.2 (F-C6): DisplayDay is 1-indexed -- the only way
            // the day-summary toast's "DAY {n} WRAPPED" and this chip agree (a rent-day
            // boundary reads "DAY 7 WRAPPED" while the chip simultaneously reads "D8",
            // which is coherent: yesterday wrapped, today is day 8).
            int day = Game.Core.GameTime.DisplayDay(Facade.Clock.TotalTicks, Facade.Clock.TicksPerGameDay);
            int hour = Game.Core.GameTime.HourOfDay(Facade.Clock.TotalTicks, Facade.Clock.TicksPerGameDay);
            bool isNight = Game.Core.GameTime.IsNight(Facade.Clock.TotalTicks, Facade.Clock.TicksPerGameDay, Facade.DayCycle);
            // PLAN-room-hud-v2 Phase 3 item 1: compact form ("D24 09:00", no interpunct)
            // for the clock's merge into the single banner row.
            HudView.SetClock($"D{day} {hour:00}:00", isNight);
        }

        /// <summary>SPEC-content-pacing.md §7: pushed to the [+] slot's burnout chip
        /// (AppShellView.SetBurnout) whenever Pacing.BurnoutStateChanged fires
        /// (stage-commit boundaries) and once at EnterGameplay for a loaded save.</summary>
        private void RefreshBurnoutChip()
        {
            if (Facade.Pacing == null) return;
            int hoursPerTick = 24 / Facade.Clock.TicksPerGameDay;
            Shell.SetBurnout(Facade.Pacing.IsBurnoutNext, Facade.Pacing.TicksUntilFresh * hoursPerTick);

            // SPEC-economy-time.md §3.3: AppShellView.SetEnergyFull -> SetCreateReady,
            // now driven by "you're fresh, go make something" rather than "the bar is
            // full" — a strictly better trigger, reusing the shipped [+] idle-pulse
            // motion verbatim. Same call sites SetBurnout already had (BurnoutStateChanged
            // + the EnterGameplay initial sync).
            Shell.SetCreateReady(!Facade.Pacing.IsBurnoutNext);
        }

        /// <summary>SPEC-energy.md §5.4: pause-resume catch-up has live subscribers —
        /// suppress per-post events for its duration (cold-boot catch-up runs before
        /// any subscriber exists, so it never reaches here).</summary>
        private void OnCatchUpStarted() => _inCatchUp = true;

        private void OnCatchUpCompleted(CatchUpSummary summary)
        {
            _inCatchUp = false;
            ResyncFeedFromState();
            RefreshAmbientTint(immediate: true); // a fade here would animate days of light in 0.8s
            if (summary.HasContent) ShowOfflineSummary(summary);
        }

        /// <summary>SPEC-economy-time.md §8.3. immediate=true on boot / after RestoreTo /
        /// after catch-up; the per-Ticked calls cross-fade.</summary>
        private void RefreshAmbientTint(bool immediate = false)
        {
            if (_dayTintConfig == null || _diorama == null || Facade == null) return;
            int tickOfDay = Game.Core.GameTime.TickOfDay(Facade.Clock.TotalTicks, Facade.Clock.TicksPerGameDay);
            Game.Core.Rgba32 color = Game.Core.DayTint.For(_dayTintConfig.ToCore(), tickOfDay);
            _diorama.SetAmbientTint(color, immediate);
        }

        /// <summary>SPEC-energy.md §5.4: extracted from RebuildFeedFromSave's hydration
        /// half (ApplyLikesTick(0, LikesSoFar) + ApplyDayAdvanced + ApplyCompleted +
        /// recount _activePostCount) — but scoped to EXISTING feed VMs, not adding new
        /// ones: this runs on an already-live feed after a pause-resume catch-up, so
        /// re-adding would duplicate cards. A post published then completed entirely
        /// during the catch-up span (never seen live) has no VM and is intentionally
        /// skipped here — it will appear on the next full RebuildFeedFromSave (next cold
        /// boot), matching the existing 20-most-recent-posts feed policy.</summary>
        private void ResyncFeedFromState()
        {
            foreach (KeyValuePair<int, PostCardViewModel> kv in _postVmsByIndex)
            {
                ContentPiece piece = Facade.State.Posts.Find(p => p.PostIndex == kv.Key);
                if (piece == null) continue;

                PostCardViewModel vm = kv.Value;
                vm.ApplyLikesTick(0, piece.LikesSoFar);
                vm.ApplyDayAdvanced(piece.DaysCompleted);
                if (piece.IsComplete) vm.ApplyCompleted();
            }

            _activePostCount = 0;
            foreach (ContentPiece p in Facade.State.Posts)
            {
                if (!p.IsComplete) _activePostCount++;
            }
            Hud.SetActivePostCount(_activePostCount);
            RefreshActiveCurve();
        }

        /// <summary>SPEC-shop-room.md §4.6: subscribing to GearService (not a new facade event)
        /// keeps Game.Core untouched; Facade.Gear is already public.</summary>
        private void OnGearPurchased(GearDef def)
        {
            _diorama.SetGearTier(def.LineId, Facade.Gear.OwnedTier(def.LineId));
            _diorama.PlayGearSwapFx(def.LineId);
        }

        private void OnPostPublished(ContentPiece piece)
        {
            (string name, Sprite icon, Color accent) = ResolveTopicVisuals(piece.TopicId);
            var vm = new PostCardViewModel(piece.PostIndex, name, icon, accent,
                piece.Creativity, piece.Freshness, piece.Visuals, piece.WasOnTrend, piece.TrendBonusLikes, piece.BoostBonusPercent,
                piece.WasHyped, piece.HypeBonusLikes);
            _postVmsByIndex[piece.PostIndex] = vm;
            Home.AddPost(vm);
            RefreshActiveCurve();

            _activePostCount++;
            Hud.SetActivePostCount(_activePostCount);
        }

        /// <summary>SPEC-ui-layout-v2.md §5.2: newest incomplete post == highest
        /// PostIndex with !IsComplete. Drives the shell's "curve running" chip
        /// (R1 — tap -&gt; Feed tab). Called at every point a post's completion state
        /// could have changed: publish, day-advance, complete, and a pause-resume
        /// feed resync.</summary>
        private void RefreshActiveCurve()
        {
            int totalDays = Cfg.CurveWeightsPerMille.Length;
            ContentPiece live = null;
            foreach (ContentPiece p in Facade.State.Posts)
            {
                if (!p.IsComplete && (live == null || p.PostIndex > live.PostIndex)) live = p;
            }
            Home.SetActiveCurve(live != null, live?.DaysCompleted ?? 0, totalDays);
        }

        /// <summary>
        /// SPEC-save-load.md §9.3: topic lookup must become defensive. A save can
        /// reference a topicId whose TopicSO was since renamed or removed from the
        /// catalog (S1 soft-validation warns but keeps the post) — falling back to a
        /// gray placeholder here instead of throwing KeyNotFoundException off the
        /// indexer is what makes that survivable.
        /// </summary>
        private (string name, Sprite icon, Color accent) ResolveTopicVisuals(string topicId)
        {
            if (TopicAssetsById.TryGetValue(topicId, out TopicSO topic))
            {
                return (topic.DisplayName, topic.Icon, topic.AccentColor);
            }
            return (topicId, null, Color.gray);
        }

        /// <summary>
        /// SPEC-save-load.md §9.3: rebuild the live feed from a loaded GameState on
        /// boot. Selection = all incomplete posts ∪ the 20 most-recent posts by
        /// postIndex (union, deduped) — avoids rebuilding a huge feed on boot.
        /// Iterates ascending postIndex because HomeViewModel.AddPost inserts at index
        /// 0 (newest-on-top); hydrates each VM BEFORE AddPost so no subscriber exists
        /// yet for the synthetic ApplyLikesTick(0, ...) call — no phantom heart-burst.
        /// _activePostCount is recomputed across ALL posts, not just the rebuilt
        /// subset. No-op on a fresh GameState (Posts.Count == 0).
        /// </summary>
        private void RebuildFeedFromSave()
        {
            List<ContentPiece> allPosts = Facade.State.Posts;
            if (allPosts.Count == 0) return;

            var selected = new SortedDictionary<int, ContentPiece>();
            foreach (ContentPiece p in allPosts)
            {
                if (!p.IsComplete) selected[p.PostIndex] = p;
            }

            var byIndexDesc = new List<ContentPiece>(allPosts);
            byIndexDesc.Sort((a, b) => b.PostIndex.CompareTo(a.PostIndex));
            int recentCount = Mathf.Min(20, byIndexDesc.Count);
            for (int i = 0; i < recentCount; i++)
            {
                ContentPiece p = byIndexDesc[i];
                selected[p.PostIndex] = p;
            }

            foreach (KeyValuePair<int, ContentPiece> kv in selected)
            {
                ContentPiece piece = kv.Value;
                (string name, Sprite icon, Color accent) = ResolveTopicVisuals(piece.TopicId);
                var vm = new PostCardViewModel(piece.PostIndex, name, icon, accent,
                    piece.Creativity, piece.Freshness, piece.Visuals, piece.WasOnTrend, piece.TrendBonusLikes, piece.BoostBonusPercent,
                    piece.WasHyped, piece.HypeBonusLikes);

                vm.ApplyLikesTick(0, piece.LikesSoFar);
                vm.ApplyDayAdvanced(piece.DaysCompleted);
                if (piece.IsComplete) vm.ApplyCompleted();

                _postVmsByIndex[piece.PostIndex] = vm;
                Home.AddPost(vm);
            }

            _activePostCount = 0;
            foreach (ContentPiece p in allPosts)
            {
                if (!p.IsComplete) _activePostCount++;
            }
            Hud.SetActivePostCount(_activePostCount);
            RefreshActiveCurve();
        }

        private void OnLikesTicked(int postIndex, int likesThisTick, int postTotalLikes)
        {
            if (_inCatchUp) return;
            if (_postVmsByIndex.TryGetValue(postIndex, out PostCardViewModel vm))
            {
                vm.ApplyLikesTick(likesThisTick, postTotalLikes);
            }
        }

        private void OnPostDayAdvanced(int postIndex, int postDay, int likesThatDay)
        {
            if (_inCatchUp) return;
            if (_postVmsByIndex.TryGetValue(postIndex, out PostCardViewModel vm))
            {
                vm.ApplyDayAdvanced(postDay);
            }
            RefreshActiveCurve();
        }

        private void OnPostCompleted(int postIndex, int totalLikes, int totalFollowersGained)
        {
            if (_inCatchUp) return;
            if (_postVmsByIndex.TryGetValue(postIndex, out PostCardViewModel vm))
            {
                vm.ApplyCompleted();
            }
            _activePostCount = Mathf.Max(0, _activePostCount - 1);
            Hud.SetActivePostCount(_activePostCount);
            RefreshActiveCurve();
        }

        private void OnFollowersChanged(int newTotal, int delta)
        {
            Hud.SetFollowers(newTotal, delta);
        }

        private void OnCashChanged(long newTotal, long delta)
        {
            Hud.SetCash(newTotal, delta);

            // PLAN-economy-pacing-v2 Phase 4 item 1: every cash movement (hustle pay,
            // post payout, budget spend, bill charge) flows through Wallet.CashChanged
            // -> Facade.CashChanged, so re-reading Facade.DayRollover.Live here keeps
            // the wallet-delta chip glanceable with zero special-casing per source.
            //
            // BUG FOUND AND FIXED during the Phase 4 evidence pass: SimulationFacade.cs
            // pins DayRolloverService as "constructed LAST in the whole chain... wallet.
            // CashChanged as the single accumulation point" (see its own ctor comment) --
            // its wallet.CashChanged subscription is therefore registered AFTER the
            // Facade's own CashChanged forwarder (ctor line ~193), so THIS handler always
            // runs BEFORE DayRolloverService.OnCashChanged has folded the current delta
            // into DayCashIn/DayCashOut. A naive Facade.DayRollover.Live.NetCash read
            // here is always exactly one transaction stale (confirmed live: a Credit(60)
            // left the chip reading "$0" instead of "+$60"). Fix: NetCash = CashIn -
            // CashOut, and DayRolloverService always folds this exact delta into
            // whichever side it belongs on, so NetCash always moves by exactly `delta`
            // regardless of sign -- correcting the stale read with `+ delta` is exact,
            // not an approximation, and doesn't require touching the pinned Core order.
            HudView.SetWalletDelta(Facade.DayRollover.Live.NetCash + delta);
        }

        private void OnPostCashEarned(int postIndex, long cashThisDay, long postTotalCash)
        {
            if (_inCatchUp) return;
            if (_postVmsByIndex.TryGetValue(postIndex, out PostCardViewModel vm))
            {
                vm.ApplyCashEarned(postTotalCash);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Machine?.Tick(dt);

            if (_inTitle)
            {
                TitleView?.Tick(dt);
                return;
            }

            HudView?.Tick(dt);
            FeedView?.Tick(dt);
            Shell?.Tick(dt);
            ProfileView?.Tick(dt);
            ShopView?.Tick(dt);
            SummaryView?.Tick(dt);
            EventCardView?.Tick(dt);
            MilestoneCardView?.Tick(dt);
            UsernameView?.Tick(dt);
            ToastView?.Tick(dt);

            // F2 (Phase 5.2): _nightWindow is GameClockNightWindow once a session exists
            // (LocalTimeNightWindow only before EnterGameplay, where the ambient is never
            // shown). Once/second (not per frame) — purely an ambient cosmetic, and at
            // 32s/day the shortest phase (a 12s night) is still sampled ~12 times.
            _nightCheckTimer += dt;
            if (_nightCheckTimer >= NightCheckIntervalSeconds)
            {
                _nightCheckTimer = 0f;
                _ambient?.SetNight(_nightWindow.IsNight(DateTime.Now) || _debugForceNight);
            }

            _ambient?.Tick(dt);
            _diorama?.Tick(dt);
            TickBedSparkle(dt);
        }

        /// <summary>PLAN-room-hud-v2 Phase 5.2 soft night nudge: one sparkle on the bed
        /// every 3s at game night, only while Home is the active flow state. This is
        /// the ruled "gentle sleep hint": at game night the ambient pose is already
        /// Sleeping + Zzz FX (free consequence of the F2 window swap), and the
        /// recurring sparkle marks the bed as tappable — existing art/FX only, spawned
        /// in diorama space so it pans with the camera and blocks nothing.</summary>
        private void TickBedSparkle(float dt)
        {
            bool nudge = Machine?.Current is HomeFlowState && Facade != null && IsNight();
            if (!nudge)
            {
                _bedSparkleTimer = 0f;
                return;
            }

            _bedSparkleTimer += dt;
            if (_bedSparkleTimer >= 3f)
            {
                _bedSparkleTimer = 0f;
                _diorama.PlayBedSparkleFx();
            }
        }

#if UNITY_EDITOR
        // Editor-only automated-verification hooks. UI Toolkit's runtime click
        // detection (Button.clickable) gates on live Input System device state, which
        // synthetic pointer events dispatched from editor tooling cannot satisfy. These
        // call the exact same handlers a real click invokes, so they exercise the real
        // flow-transition logic without needing real hardware input. Compiled out of
        // every non-editor build; production touch/mouse input is unaffected.
        public void DebugForceCreateClicked() => OnCreateClicked();
        public void DebugForcePost() => OnPostClicked();
        public void DebugForceShopBack() => OnShopBack();

        /// <summary>SPEC-content-creation.md §10 gate-evidence hooks: same DebugForce*
        /// precedent as everywhere else — Button.clickable gates on live Input System
        /// device state, which synthetic pointer events cannot satisfy. Topic-tile/
        /// format-chip/card taps use plain ClickEvent (real synthetic Down+Up works
        /// for those, see ConceptScreenView/PolishScreenView); only the commit/back/
        /// allocate stepper buttons need these.</summary>
        public void DebugForceConceptCommit() => ConceptView.DebugForceCommit();
        public void DebugForceConceptBack() => ConceptView.DebugForceBack();
        public void DebugForceProductionAllocate(Game.Core.Scoring.ScoreCategory category, int delta) => ProductionView.DebugForceAllocate(category, delta);
        public void DebugForceProductionCommit() => ProductionView.DebugForceCommit();
        public void DebugForceProductionBack() => ProductionView.DebugForceBack();
        public void DebugForcePolishBack() => PolishView.DebugForceBack();

        /// <summary>SPEC-content-identity.md §6 gate-evidence hooks: same DebugForce*
        /// precedent — Button.clickable gates on live Input System device state.</summary>
        public void DebugForceUsernameConfirm() => UsernameView.DebugForceConfirm();
        public void DebugForceUsernameSkip() => UsernameView.DebugForceSkip();
        public void DebugForceProfileEditHandle() => ProfileView.DebugForceEditHandle();
        public void DebugForceProfilePivot() => ProfileView.DebugForcePivot();
        public void DebugForceTitleNewGame() => TitleView.DebugForceNewGame();
        public void DebugForceTitleContinue() => TitleView.DebugForceContinue();
        public void DebugForceTitleConfirmAccept() => TitleView.DebugForceConfirmAccept();
        public void DebugForceTitleConfirmCancel() => TitleView.DebugForceConfirmCancel();

        /// <summary>SPEC-ui-layout-v2.md §12: replaces DebugForceShopClicked — same
        /// DebugForce* precedent, routes through the real OnTabSelected guard/handler
        /// exactly like a real nav-tab tap.</summary>
        public void DebugForceTab(AppTab tab) => OnTabSelected(tab);
        public void DebugForceCurveChip() => Shell.DebugForceCurveChipTap();
        public void DebugForceReachChip() => Shell.DebugForceReachChipTap();

        /// <summary>Gate evidence: same rationale as every other DebugForce* —
        /// synthetic pointer events cannot satisfy UI Toolkit's live Input System gate,
        /// so these call the exact same handlers a real tap invokes.</summary>
        public void DebugForceBedTapped() => OnBedTapped();
        public void DebugForceDioramaBedClicked() => _diorama.DebugForceBedClicked();
        public Rect DebugBedHitWorldBound => _diorama.DebugBedHitWorldBound;

        /// <summary>PLAN-room-hud-v2 Phase 5.2 gate-evidence hooks: live camera x, the
        /// ambient machine's current pose, and the denied-shake proof value — read-only
        /// pass-throughs so an automated audit can log state without reflection.</summary>
        public float DebugCamX => _diorama.DebugCamX;
        public AmbientState DebugAmbientCurrent => _ambient.Current;
        public float DebugBedShakeMaxAbsOffsetPx => _diorama.DebugBedShakeMaxAbsOffsetPx;
        public bool DebugBedShakeActive => _diorama.DebugBedShakeActive;
        public void DebugForceSummaryDismissed() => OnSummaryDismissed();

        /// <summary>Gate-evidence hook: same effect as a real Nice!/scrim tap
        /// (button.clicked and the scrim's ClickEvent both funnel into
        /// MilestoneCardView.DismissNow -&gt; Hide + Dismissed, which this
        /// controller's own OnMilestoneCardDismissed subscription already handles) —
        /// used where a synthetic click isn't the thing under test.</summary>
        public void DebugForceMilestoneCardDismissed()
        {
            MilestoneCardView.Hide();
            OnMilestoneCardDismissed();
        }

        /// <summary>SPEC-events.md §10 implementation-order step 10 gate-evidence hooks:
        /// same DebugForce* precedent as everywhere else. DebugForceEventRaise bypasses
        /// the RNG roll (EventService.DebugForceRaise) so a specific catalog event can be
        /// forced deterministically for screenshots/flow proofs; DebugForceEventPresent
        /// re-runs the presentation gate on demand; DebugForceEventChoice resolves the
        /// pending card exactly like a real tap.</summary>
        public void DebugForceEventRaise(string eventId) => Facade?.Events?.DebugForceRaise(eventId);
        public void DebugForceEventPresent() => TryPresentPendingOverlay();
        public void DebugForceEventChoice(int choiceIndex) => OnEventChoicePicked(choiceIndex);
        public void DebugForceEventSkip() => OnEventSkipped();

        /// <summary>SPEC-milestones.md §7.6 gate-evidence hooks: same DebugForce*
        /// precedent. DebugForceMilestonePending bypasses thresholds entirely;
        /// DebugForceMilestoneEvaluate re-runs Evaluate at an arbitrary follower
        /// count; DebugSetFollowers is the 1,000,000-follower HUD clip-check hook —
        /// it mutates state directly and re-syncs the HUD/diorama exactly like a real
        /// FollowersChanged (including running Evaluate, so the debug path exercises
        /// the same claim logic a real crossing would).</summary>
        public void DebugForceMilestonePending(string milestoneId) => Facade?.Milestones?.DebugForcePending(milestoneId);
        public void DebugForceMilestoneEvaluate(int followers) => Facade?.Milestones?.Evaluate(followers);

        public void DebugSetFollowers(int followers)
        {
            if (Facade == null) return;
            int before = Facade.State.Followers;
            Facade.State.Followers = followers;
            Facade.Milestones?.Evaluate(followers);
            Hud.SetFollowers(followers, followers - before);
        }

        /// <summary>Gate-screenshot aid (SPEC-pixel-pivot-phase4 §7/§9): forces the ambient
        /// character into an arbitrary pose, bypassing the normal screen-driven transition table
        /// (<see cref="AmbientStateMachine.ForceState"/>) — used for the Sitting screenshot,
        /// which the transition table never reaches on its own.</summary>
        public void DebugForceAmbientState(AmbientState state) => _ambient?.ForceState(state);

        /// <summary>Gate-screenshot aid: same effect as ticking <c>_debugForceNight</c> in the
        /// Inspector, but callable from an automated Play-mode script without needing to touch
        /// the serialized field (which must stay false in the committed scene).</summary>
        public void DebugSetForceNight(bool value)
        {
            _debugForceNight = value;
            _ambient?.SetNight(_nightWindow.IsNight(DateTime.Now) || _debugForceNight);
        }

        /// <summary>SPEC-ui-layout-v2.md §6/§12: overrides both safe-area insets for gate
        /// screenshots — the mockup's 94px indicator band is not reproducible in a plain
        /// GameView. Re-applies immediately against the panel's current rect.</summary>
        public void DebugSetSafeArea(float top, float bottom)
        {
            _debugSafeTopOverride = top;
            _debugSafeBottomOverride = bottom;
            ApplySafeArea(_document.rootVisualElement.worldBound);
        }
#endif
    }
}
