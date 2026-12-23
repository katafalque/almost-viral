# SPEC: UI Layout v2 — App-Shell Restructure (PLAN-ui-layout-v2 Phase 2)

**Status:** ready for `unity-implementer`. LAYOUT ONLY.
**Hard invariants:** zero `Game.Core` edits · zero save-schema edits · no project-settings edits · scene stays `Assets/_Game/Scenes/Game.unity` · existing suite (~360) must stay green with **zero authorized edits to existing test files** (§10.3).

---

## 0. Skills applied (state this in the implementation report)

| Skill | What was adapted | Divergence |
|---|---|---|
| `state-machine-architect` | Explicit enum + pure transition **table** (`NavPolicy`), not a class-per-state explosion — the same call the existing `AmbientStateMachine` header already documents. "State history for return-to-previous" is adapted as `TabRouter.BeginModal/EndModal`. | Skill's generic `StateMachine<TContext>` is **not** introduced. The project's `FlowStateMachine`/`IFlowState` stays as-is; tabs are an **orthogonal dimension** layered on it, not a second FSM. |
| `mvvm-binding-system` | ViewModels stay pure C#, EditMode-testable; views subscribe in `Bind`, release in `Unbind`; redundant-notification guards (`if (value == _field) return;`). | Project uses hand-rolled `event Action` VMs, not `[CreateProperty]`/`dataSource`. Pre-existing; **not** changed here. |
| `ui-toolkit-modern` | USS classes for everything reusable; elements queried once in the view ctor; flex row/column for the nav; zero per-frame `Q<>()`. | "Never hardcode pixel sizes" is deliberately violated: this project is a 5×-integer pixel-art UI where non-integer flex sizes break the pixel grid (Theme.uss header). Fixed px + flex-basis:0 slots. |
| `responsive-ui-design` | Real `Screen.safeArea` handling introduced for the first time (`SafeAreaMetrics`, §6); C#-driven breakpoint controller (`ResponsiveAspect`) kept for ScorePreview. | Skill's percent-margin approach replaced by panel-space px insets, because the panel is scaled relative to `Screen` and percent-of-panel ≠ percent-of-screen. |

---

## 1. Rulings on the open design questions

**R1 — LiveView is not a screen and never was.** There is no live-post screen in the codebase; the live curve is rendered by the feed post-card (`.post-row--live` + progress). The plan's "live post view remains its own screen (unchanged)" describes something that does not exist.
→ **The curve chip taps to the Feed tab.** No new screen. (Flag F1.)

**R2 — Mid-Create tab switching is structurally impossible.** The nav bar is **hidden** during `TopicSelect`/`Creating`/`ScorePreview` (all three are scrim+sheet modals that already own the screen). This is the cheapest correct answer to "what happens on tab switch during a mid-Create flow": it cannot happen. On modal exit (post published, Cancel, or Back) the shell returns to the tab that was active when `[+]` was tapped.

**R3 — The overlay-presentation guard is NOT broadened.** `TryPresentPendingOverlay()` keeps its `Machine.Current is HomeFlowState` guard. A milestone/event pending while the player is on Feed/Shop/Profile waits until they return to Home — which is **exactly today's behaviour** for the Shop. Zero behaviour change, zero risk.

**R4 — The REST CTA survives as the `[+]` button's low-energy mode.** The `Create Content` floating CTA is deleted; its `CtaMode` logic moves verbatim to the center `[+]`. When `CtaMode.Rest`, tapping `[+]` fires `RestClicked` (→ sleep sequence), the button renders at 55% opacity with no pulse, and the **left shell chip becomes a hint chip** reading `LOW ENERGY — TAP TO REST` (takes priority over the reach chip; if you can't post, the reach bonus is moot). Bed tap + bed sparkle are unchanged.

**R5 — Room full-bleed: extended background sprite, statically placed. No tiling, no reframe, no `RoomAnchors` change.**
Math: `RoomW=258, RoomH=559`; at 1290 wide `s=5` → room box is 1290×2795, `DioramaTop(1290,2796) = max(0.568·2796 − 445·5, 455 − 255·5) = max(−636.9, −820) = −636.9` → room bottom lands at **y≈2158**, leaving a 638px naked band.
- Reframe is out: pinning the room bottom to the screen bottom drops the character's feet to 0.796·H, behind the nav bar.
- Extending `spr_room_bg` itself is out: `RoomH` is the denominator of every prop/character percent anchor; changing it moves the whole diorama.
- Runtime tiling is out: needs a `StyleBackgroundSize` + geometry-callback path for a band that is 90% covered by the nav bar.
→ **One new sibling sprite `spr_room_floor_ext.png` (258×176 room px)**, placed in the diorama box at `DioramaRect(left 0%, top 100%, width 100%, height 176/559·100 = 31.485%)`. Worst-case coverage check: gap = `panelH − (DioramaTop + 2795·s)`; at aspect 2.167 → 638px, 2.33 (21:9) → 726px, 2.4 → 767px, all < 880px (176×5). At 4:3 the room already overflows the bottom (`DioramaTop` hits the head clamp at −820 → bottom 1975 > 1720), so the extension is invisible there — matching `home_4x3_1290x1720.png`.

**R6 — Energy pips: 4 pips, not the mockup's 5.** `EnergyConfig.MaxEnergy=100 / CostPerPost=25` → 4 posts per full bar, and `HudBar.uss` already sizes the track at `160px` = 4 × 40px pip tiles. Keep the existing `.progress-track`/`.progress-fill` tiled-pip mechanism **verbatim** (zero change to the fill/flash/breathe tick logic in `HudBarView`); only the element **moves** into the new tray. Mockup deviation: 4 contiguous pips (192px tray) vs 5 gapped pips (264px tray). Recorded, not a defect.

**R7 — Post cards are not re-framed.** The mockup draws each feed row inside a `ui_panel_frame` card. That is a *skin* change and `PLAN-ui-layout-v2` §"Out of scope" excludes skin changes. Feed rows keep `.post-row` + `.hairline-bottom`. Only the LIVE badge + day counter (explicit plan requirements) change. Suggest as a follow-up plan.

---

## 2. Navigation state model

Two orthogonal dimensions. No new state machine.

```
AppTab   : Home | Feed | Shop | Profile          (persistent "where the player is")
ShellMode: Title | Tabs | Modal | Sleep          (derived from the existing ScreenKind)
```

`ScreenKind` gains **two members appended last** (Title/Shop/Sleep precedent — no existing value shifts; `AmbientStateMachineTests` uses named members only):

```csharp
public enum ScreenKind { Home, TopicSelect, Creating, ScorePreview, Title, Shop, Sleep, Feed, Profile }
```

`AmbientStateMachine.ReevaluateContext()` is **not touched**: `Feed`/`Profile` fall into the final `else` ("Home, not night") exactly as `Shop` does today. Ambient walking continues invisibly behind the opaque Feed/Profile screens and is already correct on return to Home.

### 2.1 `NavPolicy` — pure static decision table

`Assets/_Game/Scripts/Presentation/Views/NavPolicy.cs`, namespace `Game.Presentation.Views`. **No `UnityEngine` reference** (ShopMotion/TitleMotion precedent) → directly EditMode-testable.

```csharp
public static class NavPolicy
{
    public static ShellMode ModeFor(ScreenKind kind);
    public static bool      IsTabScreen(ScreenKind kind);
    public static AppTab    TabFor(ScreenKind kind);          // throws on non-tab kinds
    public static ScreenKind ScreenFor(AppTab tab);

    public static bool IsTopBarVisible(ShellMode mode);
    public static bool IsNavBarVisible(ShellMode mode);
    public static bool AreTabsInteractive(ShellMode mode);
    public static bool ArePipsVisible(ShellMode mode, AppTab tab);
    public static bool AreShellChipsVisible(ShellMode mode, AppTab tab);
    public static bool IsRoomVisible(ShellMode mode, AppTab tab);
}
```

**The table (authoritative):**

| Predicate | Rule |
|---|---|
| `ModeFor` | `Title`→Title · `Home/Feed/Shop/Profile`→Tabs · `TopicSelect/Creating/ScorePreview`→Modal · `Sleep`→Sleep |
| `IsTopBarVisible` | `mode != Title` (matches today's `HudView.SetVisible(inGame)`) |
| `IsNavBarVisible` | `mode == Tabs` only |
| `AreTabsInteractive` | `mode == Tabs` only |
| `ArePipsVisible` | `(mode == Tabs && tab == Home) || mode == Sleep` |
| `AreShellChipsVisible` | `mode == Tabs && tab == Home` |
| `IsRoomVisible` | `mode == Title` → false · `mode == Modal || mode == Sleep` → true · `mode == Tabs` → `tab == Home || tab == Shop` |

`ArePipsVisible` includes `Sleep` deliberately: the human ruling is "HOME ONLY, not Feed/Shop/Profile", and Sleep *is* the Home room — watching energy refill is the point of sleeping. **Flag F2** if the human meant literal `tab == Home` only; the change is one clause.

### 2.2 `TabRouter` — pure, holds `Current` + the modal return tab

`Assets/_Game/Scripts/Presentation/Views/TabRouter.cs`. No `UnityEngine`.

```csharp
public sealed class TabRouter
{
    public AppTab Current { get; private set; }          // == AppTab.Home on construction
    public bool IsInModal { get; private set; }

    /// Returns false (and changes nothing) when mode != Tabs or next == Current.
    public bool TrySwitch(AppTab next, ShellMode mode);

    /// Called when a Create-flow modal opens. Records Current; no-op if already in a modal.
    public void BeginModal();

    /// Returns the tab recorded by BeginModal (AppTab.Home if none), clears IsInModal.
    public AppTab EndModal();

    /// Sets Current without any policy check — used by UIRootController.ShowScreen
    /// to keep the router in sync when a flow state is entered directly.
    public void SetCurrent(AppTab tab);
}
```

### 2.3 Flow states

| Tab | Flow state | Status |
|---|---|---|
| Home | `HomeFlowState` | exists, unchanged |
| Feed | `FeedFlowState` | **new** — `Enter()` = `_ctrl.ShowScreen(ScreenKind.Feed)`; empty `Exit/Tick` |
| Shop | `ShopFlowState` | exists, unchanged |
| Profile | `ProfileFlowState` | **new** — mirrors `ShopFlowState`: `Enter()` = `ProfileView.Bind(_ctrl.BuildProfileViewModel()); ShowScreen(ScreenKind.Profile)`; `Exit()` = `ProfileView.Unbind()` |

`UIRootController.GoToTab(AppTab tab)` is the single entry point:
```
Home→new HomeFlowState(this) · Feed→new FeedFlowState(this) · Shop→new ShopFlowState(this) · Profile→new ProfileFlowState(this)
```

### 2.4 Transition rules (complete)

| Trigger | From | Effect |
|---|---|---|
| Tab tap | any tab | `if (_tabs.TrySwitch(t, mode)) GoToTab(t)`; `AppShellView` plays the bounce |
| Tab tap | Modal/Sleep/Title | impossible — nav bar hidden |
| `[+]` tap, `CtaMode.Create` | any tab | `_tabs.BeginModal(); Machine.ChangeState(new TopicSelectFlowState(this))` |
| `[+]` tap, `CtaMode.Rest` | Home | `OnRestOrBedClicked()` (existing `Machine.Current is HomeFlowState` guard) |
| `[+]` tap, `CtaMode.Rest` | Feed/Shop/Profile | guard rejects; `AppShellView` plays the disabled shake (`ShopMotion.ShakeOffsetUiPx`, reused) |
| TopicSelect Cancel / Creating Back | Modal | `GoToTab(_tabs.EndModal())` |
| ScorePreview Post | Modal | `PublishPending(); GoToTab(_tabs.EndModal())` |
| Shop scrim tap (`ShopView.BackClicked`) | Shop tab | `GoToTab(AppTab.Home)` |
| Bed tap / REST | Home | `SleepFlowState` (unchanged); nav + chips hide, pips stay |
| Sleep summary dismissed | Sleep | `HomeFlowState` (unchanged) |
| Curve chip tap | Home | `GoToTab(AppTab.Feed)` |
| Reach chip tap | Home | toggles `#reach-tooltip` (view-local, 4.0s auto-hide) |
| Title Continue/New Game | Title | `EnterGameplay()` → `Machine.ChangeState(new HomeFlowState(this))` (unchanged) |

**Android hardware back is out of scope** — no input plumbing exists today. Documented semantics for a future plan: Modal → `EndModal`; Tabs & `Current != Home` → Home; Tabs & Home → system default.

---

## 3. Re-parenting map (before → after)

### 3.1 Panel root

```
BEFORE                                   AFTER
root                                     root
├ diorama-wrapper                        ├ diorama-wrapper            (+ #room-floor-ext child)
├ TC(HomeScreen)   #home-root            ├ TC(FeedScreen)    #feed-root       ← RENAMED from HomeScreen
├ TC(TopicSelect)                        ├ TC(ProfileScreen) #profile-root    ← NEW
├ TC(Creating)                           ├ TC(TopicSelect)   (+ #reach-chip)
├ TC(ScorePreview)                       ├ TC(Creating)
├ TC(Shop)                               ├ TC(ScorePreview)
├ TC(HudBar)       #hud-root             ├ TC(Shop)
├ TC(SummaryCard)                        ├ TC(HudBar)        #hud-root  (rebuilt + #energy-tray)
├ TC(EventCard)                          ├ TC(AppShell)      #shell-root      ← NEW
├ TC(MilestoneCard)                      ├ TC(SummaryCard)
├ #celebration-fx-layer                  ├ TC(EventCard)
├ TC(TitleScreen)                        ├ TC(MilestoneCard)
└ #sleep-wake-catcher                    ├ #celebration-fx-layer
                                         ├ TC(TitleScreen)
                                         └ #sleep-wake-catcher
```

`AppShell` is added **immediately after HudBar** so it paints above every screen (incl. the Feed scroll) and **below** Summary/Event/Milestone/Title cards, which must cover the nav. It receives `StretchToFill(...)` like every other wrapper (`PickingMode.Ignore` on the wrapper is mandatory — the known full-screen-stretch hazard).

**Home has no UXML.** `ScreenKind.Home` = room + shell only. `HomeScreenView` ceases to exist as a distinct type (§3.2).

### 3.2 HomeScreen → FeedScreen (a rename, not a delete — git history preserved, satisfies plan §3 "archived in UXML history")

| Element (before) | After |
|---|---|
| `#home-root .screen.home-screen` | `#feed-root .screen.feed-screen` — **gains** `background-color: var(--color-bg)` (opaque, per mockup) |
| `#heart-holder` | moves with it, unchanged |
| `#feed-sheet .sheet.home-screen__sheet` | `#feed-sheet .sheet.feed-screen__sheet` — **`top: 455px` (top-bar height), `bottom: 0`**, replacing `top: 58.8%` |
| `#feed-header` + "RECENT POSTS" label | kept, unchanged |
| `#shop-button` (+ its `.home-screen__shop-button` rule) | **DELETED** (nav Shop tab replaces it) |
| `#feed` ScrollView | kept; content `padding-bottom: 480px` → **`340px`** (clears nav 200 + safe-bottom ≤ 102 + margin) |
| `#boost-chip` + label (+ 3 `.home-screen__boost-chip*` rules) | **MOVED** to `AppShell` as `#shell-chip-left` |
| `#create-button` + `#cta-icon` + `#cta-label` (+ `.home-screen__cta-icon`) | **MOVED** to `AppShell` as `#create-button` |
| `.compact .home-screen__sheet` | **DELETED** (sheet is now full-height at every aspect); `ResponsiveAspect.Bind(_root)` call also removed from the view (`ScorePreviewScreenView` remains its only consumer) |
| `HomeScreenView.cs` | → `FeedScreenView.cs`. Keeps: `_feed`, `_heartHolder`, `_heartPool`, `_cardPool`, `_activeCards`, `CreateCard`, `Bind(HomeViewModel)`, `OnPostAdded`, `Tick`, `SetVisible`, `TickDuration`. Drops: `_createButton`, `_ctaLabel`, `_ctaIcon`, `_shopButton`, `_boostChip*`, `_ctaMode`, `SetCtaMode`, `OnCtaClicked`, `SetBoostBadge`, `CreateClicked`, `ShopClicked`, `RestClicked`, `DebugCtaMode`, `DebugCtaLabelText`, `DebugCreateButtonWorldBound`, `DebugFeedSheetWorldBound` → replaced by `DebugFeedSheetWorldBound` only. |

`HomeViewModel` **keeps its name** and is bound by **both** `FeedScreenView` (posts) and `AppShellView` (reach %, active curve). It is the shell's data source; that is intentional and requires no rename.

### 3.3 HudBar rebuild

```
BEFORE                                        AFTER
#hud-root .top-bar                            #hud-root .top-bar  (picking-mode="Ignore")
└ #hud-content-row .top-bar__content-row      ├ #hud-content-row .top-bar__content-row
  ├ #avatar-icon .top-bar__avatar             │ ├ #avatar-icon .top-bar__avatar
  │ └ .top-bar__avatar-glyph                  │ │ └ .top-bar__avatar-glyph
  ├ #identity-stack                           │ ├ #identity-stack .hud-bar__identity-stack
  │ ├ #handle-label .top-bar__handle          │ │ ├ #handle-label .top-bar__handle
  │ └ #identity-row-2         ← DELETED       │ │ └ #title-label  .hud-bar__title   ← moved up one level
  │   ├ #energy-bar           ← MOVED         │ ├ #follower-stat .top-bar__chip
  │   │ └ #energy-bar-fill                    │ │ ├ .top-bar__chip-icon.top-bar__chip-icon--followers
  │   └ #title-label          ← moved up      │ │ └ #follower-count .top-bar__stat-count
  ├ #follower-stat .top-bar__stat             │ └ #cash-stat .top-bar__chip
  │ ├ #follower-count                         │   ├ .top-bar__chip-icon.top-bar__chip-icon--coin
  │ └ Label "followers"       ← DELETED       │   └ #cash-count .top-bar__stat-count
  └ #cash-stat .top-bar__stat                 └ #energy-tray .hud-bar__energy-tray   ← NEW
    ├ #cash-count                               └ #energy-bar .progress-track.hud-bar__energy-bar
    └ Label "cash"            ← DELETED             └ #energy-bar-fill .progress-fill
```

Element ids `#energy-bar`, `#energy-bar-fill`, `#handle-label`, `#title-label`, `#follower-count`, `#cash-count`, `#follower-stat`, `#cash-stat` are all **preserved** → `HudBarView`'s `Q<>` calls compile unchanged.

`HudBarView` changes (small):
- `_identityStack` field → `_energyTray` (`root.Q("energy-tray")`). `TickEnergyFlash`'s −6% scale punch retargets to the tray (semantically better: the punch is on energy, not the handle).
- New `public void SetPipsVisible(bool visible)` → `_energyTray.style.display`.
- New `public void SetSafeTop(float px)` → `_root.style.height = Mathf.Max(315f, px) + 140f`.
- Everything else — counters, formatters, energy lerp/flash/breathe, title pop — **untouched**.

### 3.4 Files touched (complete)

**New (source)**
```
Assets/_Game/Scripts/Presentation/Views/AppTab.cs
Assets/_Game/Scripts/Presentation/Views/ShellMode.cs
Assets/_Game/Scripts/Presentation/Views/NavPolicy.cs
Assets/_Game/Scripts/Presentation/Views/TabRouter.cs
Assets/_Game/Scripts/Presentation/Views/NavMotion.cs
Assets/_Game/Scripts/Presentation/Views/ShellChipText.cs
Assets/_Game/Scripts/Presentation/Views/AppShellView.cs
Assets/_Game/Scripts/Presentation/Views/ProfileScreenView.cs
Assets/_Game/Scripts/Presentation/ViewModels/ProfileViewModel.cs     (+ ProfileMilestoneVM in same file)
Assets/_Game/Scripts/Presentation/Simulation/ProfileStats.cs
Assets/_Game/Scripts/Presentation/Flow/FeedFlowState.cs
Assets/_Game/Scripts/Presentation/Flow/ProfileFlowState.cs
Assets/_Game/Scripts/Presentation/Util/SafeAreaMetrics.cs
Assets/_Game/UI/AppShell.uxml            Assets/_Game/UI/AppShell.uss
Assets/_Game/UI/ProfileScreen.uxml       Assets/_Game/UI/ProfileScreen.uss
```

**Renamed**
```
Assets/_Game/UI/HomeScreen.uxml  → Assets/_Game/UI/FeedScreen.uxml
Assets/_Game/UI/HomeScreen.uss   → Assets/_Game/UI/FeedScreen.uss
.../Views/HomeScreenView.cs      → .../Views/FeedScreenView.cs      (class renamed)
```

**Modified**
```
Assets/_Game/Scripts/Presentation/Views/ScreenKind.cs          (+Feed, +Profile)
Assets/_Game/Scripts/Presentation/UIRootController.cs          (13 call sites, §5)
Assets/_Game/Scripts/Presentation/Views/HudBarView.cs          (§3.3)
Assets/_Game/Scripts/Presentation/Views/PostCardView.cs        (§4.4)
Assets/_Game/Scripts/Presentation/Views/TopicSelectScreenView.cs (+SetReachBonus)
Assets/_Game/Scripts/Presentation/Views/ShopScreenView.cs      (+SetChromeVisible)
Assets/_Game/Scripts/Presentation/ViewModels/HomeViewModel.cs  (additive, §7)
Assets/_Game/Scripts/Presentation/Room/RoomDioramaView.cs      (+floor extension, §R5)
Assets/_Game/Scripts/Data/RoomArtLibrarySO.cs                  (+_roomFloorExt / RoomFloorExt)
Assets/_Game/Scripts/Editor/PixelArtImportPostprocessor.cs     (§8.2, recommended)
Assets/_Game/UI/HudBar.uxml   Assets/_Game/UI/HudBar.uss
Assets/_Game/UI/Theme.uss     (§4.5)
Assets/_Game/UI/PostCardView.uxml  Assets/_Game/UI/PostCardView.uss
Assets/_Game/UI/TopicSelectScreen.uxml  Assets/_Game/UI/TopicSelectScreen.uss
Assets/_Game/UI/ShopScreen.uss
Assets/_Game/Data/RoomArtLibrary.asset  (assign _roomFloorExt)
Assets/_Game/Scenes/Game.unity          (3 VisualTreeAsset field swaps on UIRootController)
```

---

## 4. Geometry (device px at panel width 1290; 1 kit texel = 5 px)

All numbers below are lifted from the approved mockup generator (`.claude/plans/review/ui-layout-v2/work/gen_mockups.py`) so the build matches the composite exactly.

### 4.1 Top bar
| Property | Value |
|---|---|
| `.top-bar` height | `max(315, safeTop) + 140` (C#, `SetSafeTop`); USS default `455px` |
| `.top-bar__content-row` | absolute, `left/right/bottom: 0`, `height: 140px`, `padding-left: 0`, `padding-right: 15px`, `ui_topbar.png` 9-slice `L30/R8`, `-unity-slice-scale: 5px` (unchanged sprite) |
| `.top-bar__avatar` | `80×80`, `margin-left: 25px`, `margin-right: 30px` (handle starts at x=135 ✓). The avatar **frame** is baked into `ui_topbar.png`'s L30 cap — do not add frame art. |
| `.top-bar__handle` | `--font-title` (60), bold, `--color-text-primary` |
| `.hud-bar__title` | `--font-caption` (40), `--color-text-secondary`, `margin-top: 5px`, `display:none` when empty (existing logic) |
| `.top-bar__chip` | row, `height: 80px`, `ui_chip_info.png` horizontal 9-slice `L4/R4/T0/B0`, `-unity-slice-scale: 5px`, `padding: 0 15px`, `align-items: center` |
| `.top-bar__chip-icon` | `80×80`, `margin-right: 10px`, `scale-to-fit`, **no tint** (full-colour, `icon_flame` precedent) |
| `.top-bar__stat-count` | `--font-title` (60) — **down from `--font-stat-lg` (100)**, bold, primary |
| `#cash-stat` | `margin-left: 15px` |

### 4.2 Energy tray (Home + Sleep only)
| Property | Value |
|---|---|
| `#energy-tray` | absolute in `#hud-root`; `top: 100%; margin-top: 12px; right: 15px;` (percent-of-parent resolves to bar height — **no C# math needed**) |
| style | `ui_chip_info.png` `L4/R4`, scale 5, `height: 80px`, row, `align-items: center`, `padding: 0 16px` → total `192×80` |
| `#energy-bar` | existing `.progress-track.hud-bar__energy-bar`, `width: 160px`, `height: 60px` — 4 contiguous 40px pips |

`#hud-root` gains `picking-mode="Ignore"` so the tray overflowing the 455px box does not create a dead tap band over the room. Children stay pickable.

### 4.3 Bottom nav
| Element | Geometry |
|---|---|
| `#nav-root` | absolute `left/right/bottom: 0`; `background-color: var(--color-navbar)`; `padding-bottom: safeBottom` (C#); `PickingMode.Position` |
| `#nav-bar` | `height: 200px`; `ui_navbar.png` 9-slice **`L4 R4 T6 B2`**, `-unity-slice-scale: 5px`; `flex-direction: row` |
| `.nav-tab` (Button ×4) | `flex-grow: 1; flex-basis: 0; height: 100%; align-items: center; justify-content: flex-start; padding-top: 60px;` → 258×200 tap target ✓, centers at x = 129 / 387 / 903 / 1161 ✓ |
| `#nav-slot-create` | `flex-grow: 1; flex-basis: 0;` spacer, `PickingMode.Ignore` (center at 645) |
| `.nav-tab__icon` | `80×80`, `scale-to-fit` |
| `.nav-tab__dot` | `30×20`, `margin-top: 12px`, `ui_nav_dot.png`, `display: none`; `.nav-tab--active .nav-tab__dot { display: flex; }` |
| `#create-button` | sibling **after** `#nav-root` in `#shell-root` (paints above the bar); absolute, `left: 50%; translate: -50% 0; width: 180px; height: 180px; bottom: safeBottom + 78px` (C#). `ui_btn_create.png`; `:active` → `ui_btn_create_pressed.png`. Overhangs the bar top by 58px ✓ |

Icon active/inactive is a per-id USS pair (×4):
```
#nav-tab-home .nav-tab__icon                    { background-image: url(".../icon_nav_home_inactive.png"); }
#nav-tab-home.nav-tab--active .nav-tab__icon    { background-image: url(".../icon_nav_home_active.png"); }
```

### 4.4 Shell chips + tooltip
| Element | Geometry |
|---|---|
| `.chip-hit` (Button wrapper) | absolute; `min-height: 132px`; transparent; `align-items: center; justify-content: center`; `bottom: safeBottom + 200 + 25 − ((132−80)/2)` (C#: `SetSafeBottom` sets `bottom = safeBottom + 199`) |
| `#shell-chip-left-hit` | `left: 30px` |
| `#shell-chip-right-hit` | `right: 30px` |
| `.shell-chip` | `PickingMode.Ignore`, row, `height: 80px`, 9-slice `L4/R4` scale 5, `padding: 0 15px` |
| `.shell-chip--reach` | `ui_chip_reach.png`; icon `icon_arrow_up_right.png`; label `--color-text-on-gold` |
| `.shell-chip--hint` / `.shell-chip--curve` | `ui_chip_info.png`; hint icon `icon_plus.png`, curve icon `icon_day_chip.png`; label `--color-text-primary` |
| `.shell-chip__icon` | `80×80`, `margin-right: 8px` |
| `.shell-chip__label` | `--font-caption` (40), bold |
| `#reach-tooltip` | child of `#shell-chip-left-hit`; `PickingMode.Ignore`; absolute `bottom: 100%; left: 0; margin-bottom: 15px; width: 700px;` `ui_chip_info.png` full 9-slice `L4 T4 R4 B4` scale 5; `padding: 20px`; `white-space: normal`; `--font-caption`; `display: none` |

Left-chip slot priority: `CtaMode.Rest` → hint chip · else `NextPostReachBonusPercent != 0` → reach chip · else hidden.

### 4.5 `Theme.uss` edits (exhaustive)
1. `:root` — add `--color-navbar: #EFE5D0;` (sampled from `ui_navbar.png` body) and `--color-text-on-gold: #724C1E;` (sampled from the approved chip composite).
2. `.top-bar__stat` → renamed `.top-bar__chip` with the §4.1 body; **delete** `.top-bar__stat-caption`.
3. `.top-bar__stat-count` `font-size: var(--font-stat-lg)` → `var(--font-title)`.
4. `.badge-live`: `height: 90px` → `60px`; `background-color: var(--color-accent)` → `background-image: url(".../ui_badge_live.png"); background-color: transparent; -unity-slice-left: 9; -unity-slice-right: 4; -unity-slice-top: 0; -unity-slice-bottom: 0; -unity-slice-scale: 5px;`; `padding-left: 50px; padding-right: 20px;` (clears the baked dot).
5. `.floating-cta` / `.floating-cta--shadow` — **retained** (still used by TopicSelect Cancel + ScorePreview Post).
6. New block `/* App shell */` with `.chip-hit`, `.shell-chip*`, `.nav-*` — or put these in `AppShell.uss`. **Put them in `AppShell.uss`**; only items 1–4 touch `Theme.uss`.

---

## 5. `UIRootController` — exact call-site changes

| Line (current) | Change |
|---|---|
| 74 `public HomeScreenView HomeView` | → `public FeedScreenView FeedView` ; add `public ProfileScreenView ProfileView` ; add `public AppShellView Shell` |
| 36 `_homeScreenAsset` | → `_feedScreenAsset` ; add `_profileScreenAsset`, `_appShellAsset` |
| 188 `HomeView.TickDuration = …` | → `FeedView.TickDuration = …` |
| 204 `HomeView.SetCtaMode(...)` | → `Shell.SetCtaMode(...)`; add `Shell.SetEnergyFull(Facade.Energy.Current >= Facade.Energy.Max)` |
| 262–346 `BuildViews` | instantiate + `StretchToFill` + add Feed/Profile/AppShell in the §3.1 order; drop the Home instance; wire `Shell.TabSelected/CreateClicked/RestClicked/CurveChipClicked`; `FeedView.Bind(Home)`; `Shell.Bind(Home)`; `TopicSelectView` gets `Home.NextPostReachBonusPercentChanged` |
| 389–408 `ShowScreen` | rewritten per §5.1 |
| 413–418 handlers | `OnCreateClicked` → `_tabs.BeginModal(); …TopicSelectFlowState`; `OnTopicSelectBack`/`OnCreatingBack`/`OnPostClicked` → `GoToTab(_tabs.EndModal())`; `OnShopClicked` **deleted**; `OnShopBack` → `GoToTab(AppTab.Home)`; **new** `OnTabSelected`, `OnCurveChipClicked` |
| 537 `Home.SetNextPostReachBonusPercent` | unchanged |
| 704 `HomeView.SetCtaMode` | → `Shell.SetCtaMode` |
| 762 / 826 `Home.AddPost(vm)` | unchanged; **add `RefreshActiveCurve()`** after each |
| 846 `OnPostDayAdvanced` / 855 `OnPostCompleted` / 727 `ResyncFeedFromState` | **add `RefreshActiveCurve()`** |
| 897 `HomeView?.Tick(dt)` | → `FeedView?.Tick(dt); Shell?.Tick(dt); ProfileView?.Tick(dt);` |
| 944–950 `DebugForce*` | `DebugForceShopClicked` → `DebugForceTab(AppTab.Shop)`; add `DebugForceTab(AppTab)`, `DebugForceCurveChip()`, `DebugForceReachChip()`, `DebugSetSafeArea(float top, float bottom)` |

### 5.1 New `ShowScreen`

```
ShellMode mode = NavPolicy.ModeFor(kind);
if (NavPolicy.IsTabScreen(kind)) _tabs.SetCurrent(NavPolicy.TabFor(kind));
AppTab tab = _tabs.Current;

FeedView.SetVisible(kind == ScreenKind.Feed);
ProfileView.SetVisible(kind == ScreenKind.Profile);
TopicSelectView.SetVisible(kind == ScreenKind.TopicSelect);
CreatingView.SetVisible(kind == ScreenKind.Creating);
ScorePreviewView.SetVisible(kind == ScreenKind.ScorePreview);
ShopView.SetVisible(kind == ScreenKind.Shop);
TitleView.SetVisible(kind == ScreenKind.Title);
// ScreenKind.Home / Sleep have no screen view — the room + shell ARE the screen.

_diorama.SetVisible(NavPolicy.IsRoomVisible(mode, tab));
HudView.SetVisible(NavPolicy.IsTopBarVisible(mode));
HudView.SetPipsVisible(NavPolicy.ArePipsVisible(mode, tab));
Shell.SetVisible(NavPolicy.IsNavBarVisible(mode));
Shell.SetChipsVisible(NavPolicy.AreShellChipsVisible(mode, tab));
if (NavPolicy.IsTabScreen(kind)) Shell.SetActiveTab(tab);

_inTitle = kind == ScreenKind.Title;
if (mode != ShellMode.Title && kind != ScreenKind.Sleep) _ambient.SetScreen(kind);
```

### 5.2 `RefreshActiveCurve()`

```
// newest incomplete post == highest PostIndex with !IsComplete
int totalDays = Cfg.CurveWeightsPerMille.Length;   // 14 in the shipped asset
ContentPiece live = null;
foreach (ContentPiece p in Facade.State.Posts)
    if (!p.IsComplete && (live == null || p.PostIndex > live.PostIndex)) live = p;
Home.SetActiveCurve(live != null, live?.DaysCompleted ?? 0, totalDays);
```

---

## 6. Safe area (new capability — none exists today)

`Assets/_Game/Scripts/Presentation/Util/SafeAreaMetrics.cs` — pure static; take `safeX, safeY, safeW, safeH` as floats (engine-free).

```csharp
public readonly struct SafeAreaInsets { public readonly float Top, Bottom, Left, Right; … }

public static class SafeAreaMetrics
{
    /// Converts Screen.safeArea (screen px) into PANEL-space px.
    /// Returns all-zero when any dimension is <= 0.
    public static SafeAreaInsets Compute(
        float screenW, float screenH,
        float safeX, float safeY, float safeW, float safeH,
        float panelW, float panelH);
}
```
Formulas: `Top = (screenH − (safeY + safeH)) / screenH · panelH` · `Bottom = safeY / screenH · panelH` · `Left = safeX / screenW · panelW` · `Right = (screenW − (safeX + safeW)) / screenW · panelW`.

**Worked examples**
| # | Input | Expected |
|---|---|---|
| 1 | screen 1290×2796, safe (0,0,1290,2796), panel 1290×2796 | Top 0, Bottom 0, Left 0, Right 0 |
| 2 | screen 1290×2796, safe (0,102,1290,2535), panel 1290×2796 | Top **159**, Bottom **102** |
| 3 | screen 1179×2556, safe (0,102,1179,2313), panel 1290×2796 | Top **154.2535…**, Bottom **111.5915…** (assert ±0.01) |
| 4 | screen 0×0 (editor first frame), any safe, panel 1290×2796 | all 0 |

Driven from `UIRootController`: compute once in `Start()` and on the panel root's `GeometryChangedEvent`, then push `HudView.SetSafeTop(insets.Top)` and `Shell.SetSafeBottom(insets.Bottom)`. Left/Right are ignored (portrait-only; the bars are intentionally edge-to-edge).
`#if UNITY_EDITOR public void DebugSetSafeArea(float top, float bottom)` overrides both for gate screenshots (the mockup's 94px indicator band is not reproducible in a plain GameView).

---

## 7. Enumerated additive ViewModel changes (the only ones)

`HomeViewModel` — **one** additive block, no existing member touched:

```csharp
public bool HasActiveCurve { get; private set; }
public int  ActiveCurveDayIndex { get; private set; }
public int  ActiveCurveTotalDays { get; private set; } = 14;
public event Action ActiveCurveChanged;

/// Guarded: no event when nothing changed (mvvm-binding-system best practice).
public void SetActiveCurve(bool running, int dayIndex, int totalDays);
```

No other VM is modified. `ProfileViewModel` is new (§9). `HudViewModel`, `PostCardViewModel`, `ShopViewModel`, `TopicSelectViewModel`, `CreatingViewModel`, `ScorePreviewViewModel`, `EventCardViewModel`, `MilestoneCardViewModel` are **untouched**.

---

## 8. Assets

### 8.1 Import (17 kit files → `Assets/_Game/Art/UIPixel/`)
`ui_navbar.png`, `icon_nav_{home,feed,shop,profile}_{active,inactive}.png`, `ui_nav_dot.png`, `ui_btn_create.png`, `ui_btn_create_pressed.png`, `icon_stat_followers.png`, `icon_stat_coin.png`, `ui_chip_info.png`, `ui_chip_reach.png`, `ui_badge_live.png`.

### 8.2 Import-settings hazard
`PixelArtImportPostprocessor` guards **only** `Assets/_Game/Art/Pixel/` — `UIPixel/` is **not covered**. Either set each new texture manually (Sprite / Single / PPU 1 / **Point** / Uncompressed / no mipmaps / FullRect / extrude 0) or — **recommended, one line** — change the postprocessor to match both roots:
```
assetPath.StartsWith("Assets/_Game/Art/Pixel/") || assetPath.StartsWith("Assets/_Game/Art/UIPixel/")
```
This also retro-fixes the existing UIPixel set on next reimport. Non-destructive, Editor-assembly only.

### 8.3 New asset request (sprite-artist, single deterministic task)
```
Name:      spr_room_floor_ext.png
Path:      Assets/_Game/Art/Pixel/Room/     (auto-imported by the postprocessor)
Size:      258 × 176 px, opaque, no alpha
Purpose:   Continues the room floor below the diorama box so Home reads full-bleed
           at 19.5:9 (the room box bottoms out at screen y≈2158 of 2796).
Construction (deterministic):
  1. Sample rows 495..558 of spr_room_bg.png (the last four plank rows).
  2. Continue the same plank rhythm downward for 176 rows, staggering seam x-positions
     per row exactly as the source does (never two identical adjacent rows).
  3. Row 0 must butt SEAMLESSLY against spr_room_bg.png row 558 — no visible band.
  4. Palette: strictly the colours present in spr_room_bg.png rows 495..558. No new hues,
     no gradients, no semi-transparent pixels.
  5. Slight darkening toward the bottom is allowed (max 1 palette step) to sell depth.
Budget:    <= 6 distinct colours; 258×176 uncompressed RGBA32 = 182 KB.
```

---

## 9. Profile tab v1

`ProfileScreen.uxml` — `#profile-root .screen.profile-screen`, `background-color: var(--color-bg)`, content sheet `top: 455px; bottom: 0` (mirrors Feed).

```
#profile-root
├ #profile-sheet .sheet.profile-screen__sheet
│ ├ Label "PROFILE" .section-label
│ ├ #profile-title    .profile-screen__title       (creator title, or "Aspiring creator")
│ ├ #stat-followers   .profile-screen__stat-row    [icon_stat_followers][label "FOLLOWERS"][#value]
│ ├ #stat-likes       .profile-screen__stat-row    [icon_heart_filled][label "TOTAL LIKES"][#value]
│ ├ #stat-posts       .profile-screen__stat-row    [icon_day_chip][label "POSTS"][#value]
│ ├ #stat-live        .profile-screen__stat-row    [ui_badge_live glyph][label "LIVE NOW"][#value]
│ ├ Label "MILESTONES" .section-label
│ └ #milestone-grid   .profile-screen__milestones  (built in C#, wrap row)
```

`ProfileViewModel` (new, pure C#, built once per tab entry — the `BuildShopViewModel` precedent):

| Property | Source | Notes |
|---|---|---|
| `Followers` | `Facade.State.Followers` | formatted with `NumberFormatter.FormatHudFollowers` |
| `TotalLikes` (`long`) | `ProfileStats.TotalLikes(Facade.State.Posts)` | **computed in Presentation — no Core change** |
| `PostsPublished` | `ProfileStats.PostsPublished(...)` | `Posts.Count` |
| `PostsLive` | `ProfileStats.PostsLive(...)` | `count(!IsComplete)` |
| `Title` | `Facade.Milestones?.CurrentTitle ?? ""` | `""` → renders "Aspiring creator" |
| `Milestones` | `_bootstrap.MilestoneCatalogAsset.Milestones` × `Facade.Milestones.IsClaimed(id)` | `ProfileMilestoneVM { Id, DisplayName, Sprite Icon, bool Claimed }`; icon = `CardIcon ?? DecorSprite` (same fallback as `BuildMilestoneVm`) |

Milestone grid v1: each entry is a `120×120` tile with the icon; unclaimed tiles get `.profile-screen__milestone--locked { opacity: 0.35; }`. No tap handling, no detail card — that is the "placeholder".

`ProfileStats` (`Assets/_Game/Scripts/Presentation/Simulation/ProfileStats.cs`) is pure static over `IReadOnlyList<ContentPiece>`; `TotalLikes` **must accumulate into a `long`** (int overflow at ~2.1B likes is reachable late-game).

---

## 10. Tests

### 10.1 New EditMode test files (all pure C#, no panel required)

**`NavPolicyTests.cs`**
1. `ModeFor` — Title→Title; Home/Feed/Shop/Profile→Tabs; TopicSelect/Creating/ScorePreview→Modal; Sleep→Sleep.
2. `IsNavBarVisible` — Tabs true; Title/Modal/Sleep false.
3. `ArePipsVisible` — (Tabs,Home) **true**; (Tabs,Feed) false; (Tabs,Shop) false; (Tabs,Profile) false; (Modal,Home) false; (Title,Home) false; (Sleep,Home) **true**.
4. `AreShellChipsVisible` — (Tabs,Home) true; all 15 other (mode,tab) pairs false — assert the Sleep,Home pair explicitly is **false**.
5. `IsTopBarVisible` — Title false; Tabs/Modal/Sleep true.
6. `IsRoomVisible` — (Tabs,Home) true; (Tabs,Shop) true; (Tabs,Feed) false; (Tabs,Profile) false; (Modal,Feed) true; (Sleep,Profile) true; (Title,Home) false.
7. `IsTabScreen` — Home/Feed/Shop/Profile true; Title/TopicSelect/Creating/ScorePreview/Sleep false.
8. Round-trip: `TabFor(ScreenFor(t)) == t` for all four `AppTab` values.
9. `TabFor(ScreenKind.Title)` throws `ArgumentOutOfRangeException`.

**`TabRouterTests.cs`**
1. New router → `Current == AppTab.Home`, `IsInModal == false`.
2. `TrySwitch(Feed, Tabs)` → true; `Current == Feed`.
3. `TrySwitch(Feed, Modal)` → false; `Current == Home`.
4. `TrySwitch(Feed, Sleep)` → false; `TrySwitch(Feed, Title)` → false.
5. `TrySwitch(Home, Tabs)` from Home → false (same-tab no-op).
6. From Feed: `BeginModal()` → `Current == Feed`, `IsInModal == true`; `EndModal()` → returns `Feed`, `IsInModal == false`.
7. `EndModal()` with no preceding `BeginModal()` → returns `AppTab.Home`.
8. `BeginModal()` twice then `EndModal()` → returns the tab recorded by the **first** call.

**`NavMotionTests.cs`** (values below are the contract — implement the curve to match)
```
TabBounceScale(t):  t<0.4 → 1.0 + 0.18·EaseOutCubic(t/0.4)
                    else  → 1.18 − 0.18·EaseOutCubic((t−0.4)/0.6)
CreatePulseScale(s): 1.0 + 0.06·(0.5 − 0.5·cos(2π·s/1.6))
```
1. `TabBounceScale(0f) == 1.0000`
2. `TabBounceScale(0.2f) == 1.1575` (EaseOutCubic(0.5)=0.875 → 1+0.18·0.875)
3. `TabBounceScale(0.4f) == 1.1800`
4. `TabBounceScale(0.7f) == 1.0225` (EaseOutCubic(0.5)=0.875 → 1.18−0.18·0.875)
5. `TabBounceScale(1.0f) == 1.0000`
6. Clamp: `TabBounceScale(-1f) == 1.0` and `TabBounceScale(5f) == 1.0`
7. `CreatePulseScale(0f) == 1.00`; `CreatePulseScale(0.4f) == 1.03`; `CreatePulseScale(0.8f) == 1.06`; `CreatePulseScale(1.6f) == 1.00`
(All `Assert.AreEqual(expected, actual, 1e-4f)`.)

**`ShellChipTextTests.cs`**
1. `ChipLabel(30) == "+30% REACH"`
2. `ChipLabel(-20) == "-20% REACH"`
3. `ChipLabel(0) == ""`
4. `TooltipBody(30) == "Your next post reaches 30% more people."`
5. `TooltipBody(-20) == "Your next post reaches 20% fewer people."`
6. `TooltipBody(0) == ""`
7. `DayLabel(3, 14) == "DAY 3/14"`; `DayLabel(0, 14) == "DAY 0/14"`; `DayLabel(14, 14) == "DAY 14/14"`
8. `HintLabel() == "LOW ENERGY — TAP TO REST"` (constant, guards against silent copy drift)

**`ProfileStatsTests.cs`** — fixture: `A{LikesSoFar=12400, DaysCompleted=3}`, `B{8100, 14}`, `C{300, 14}`, `D{1200, 14}`
1. `TotalLikes == 22000L`
2. `PostsPublished == 4`
3. `PostsLive == 1`
4. Empty list → `0L / 0 / 0`
5. Overflow: two pieces with `LikesSoFar = int.MaxValue` → `TotalLikes == 4294967294L` (proves `long` accumulation)

**`SafeAreaMetricsTests.cs`** — the four rows of the §6 table.

### 10.2 Existing tests verified unaffected (no edits)
- `AmbientStateMachineTests` — uses named `ScreenKind` members; `Feed`/`Profile` appended last; `ReevaluateContext` untouched.
- `RoomAnchorsTests` — `RoomAnchors` is not modified (R5 places the extension via a percent rect, not a constant change).
- `NumberFormatterTests` — `FormatHudFollowers`/`FormatCount` unchanged (§10.4).
- `ShopViewModelTests`, `ShopMotionTests`, `TitleMotionTests`, `CelebrationMotionTests`, `FlipbookTests`, `RoomPropSelectionTests` — no touched types.
- All `Game.Core` test files (Save*, Trend*, Event*, Milestone*, Energy*, LikeCurve, ScoreGenerator, …) — Core is frozen.

### 10.3 Authorized edits to existing test files
**None.** If the implementer finds any existing test that must change, that is a spec defect — **stop and escalate** rather than editing the test.

### 10.4 Formatter note
`NumberFormatter.FormatHudFollowers` (exact below 1,000,000, compact at/above) is **kept as-is**. With the caption labels deleted and the chip auto-sizing, a 6-digit exact count (`"123,456"`, 7 glyphs) fits inside the chip with room to spare — this is precisely what the required close-up screenshot proves.

---

## 11. Implementation order (each step leaves the project compiling and green)

1. **Assets in.** Import the 17 kit PNGs to `Art/UIPixel/`; extend `PixelArtImportPostprocessor` (§8.2). Verify Point filter + Uncompressed on all 17. *No C# yet.* → compiles.
2. **Pure logic + tests, no wiring.** Add `AppTab`, `ShellMode`, `NavPolicy`, `TabRouter`, `NavMotion`, `ShellChipText`, `SafeAreaMetrics`, `ProfileStats`. Append `Feed`, `Profile` to `ScreenKind`. Add the six new test files. → **run the suite: ~360 + 45 new, all green.** This is the first gate.
3. **Room full-bleed.** Sprite-artist delivers `spr_room_floor_ext.png`; add `_roomFloorExt`/`RoomFloorExt` to `RoomArtLibrarySO`, assign in `RoomArtLibrary.asset`, add one `AddStaticSprite`-style call in `RoomDioramaView` right after `room-bg` using `new DioramaRect(0f, 100f, 100f, 31.485f)`. **Verify `_diorama` does not clip** (UI Toolkit default `overflow: visible`); if it does, move the element to `_wrapper` with a C#-computed `top`. → screenshot: room reaches the screen bottom.
4. **Top bar rebuild.** `HudBar.uxml`/`HudBar.uss`/`Theme.uss` items 1–3; `HudBarView` field retarget + `SetPipsVisible` + `SetSafeTop`; wire `SafeAreaMetrics` from `UIRootController`. Pips visible unconditionally for now. → screenshot: new bar, nothing clipped.
5. **AppShell skeleton.** `AppShell.uxml`/`.uss` + `AppShellView` with nav bar, 4 tabs, `[+]`, active states, safe-bottom. Add to `BuildViews` in the §3.1 position with `StretchToFill` (`PickingMode.Ignore` on the wrapper). `TabSelected` wired to `Debug.Log` only. → screenshot: nav renders correctly at both aspects; tabs highlight.
6. **Home→Feed rename.** Rename the three files; strip the deleted elements; sheet full-height; scroll padding 340. `UIRootController`: `FeedView`, `_feedScreenAsset`; **temporarily** keep `[+]`→`OnCreateClicked` and `Shop` tab→`OnShopClicked` so the game stays playable. Assign the new UXML in `Game.unity`. → full create→publish→feed flow still works.
7. **Tab routing.** `FeedFlowState`, `TabRouter` field, `GoToTab`, the new `ShowScreen` (§5.1), modal begin/end wiring, `ShopScreenView.SetChromeVisible` + `.shop-screen__sheet { top: 455px }` + delete `.compact .shop-screen__sheet` + shop scroll padding 340. → all four tabs reachable; Create returns to the originating tab.
8. **Profile tab.** `ProfileScreen.uxml/.uss`, `ProfileScreenView`, `ProfileViewModel`, `ProfileFlowState`, `BuildProfileViewModel`. → Profile tab renders real numbers.
9. **Shell chips + tooltip.** Move the boost chip into `AppShell` as `#shell-chip-left`; add `#shell-chip-right` (curve), `#reach-tooltip`; `HomeViewModel.SetActiveCurve` + `RefreshActiveCurve()` at the five call sites; add the reach chip to `TopicSelectScreen`. `SetChipsVisible` per policy. → screenshots: reach chip + tooltip, curve chip → Feed.
10. **CTA mode + pips policy.** `Shell.SetCtaMode` / `SetEnergyFull`; hint chip; `HudView.SetPipsVisible(NavPolicy.ArePipsVisible(...))`. → REST path works from `[+]`; pips vanish on Feed/Shop/Profile.
11. **Feed LIVE badge + day counter.** `PostCardView.uxml`: `#title-row` wrapping `#topic-name` + the `.badge-live`; delete `#live-row` and `#progress-fill`; `.uss`: delete `.post-row--live .post-row__caption { display:none }` and `.post-row__live-row`/`.post-row__progress-track`; `PostCardView.cs`: caption = `ShellChipText.DayLabel(vm.DayIndex, 14)` while live, `"Published"` on complete; badge display toggled by `.post-row--live`. Verify `TopicSelectScreenView`'s programmatic rows (which reuse `.post-row*`) are unaffected. → suite still green.
12. **Juice.** `NavMotion` bounce on tab select, `[+]` pulse when `SetEnergyFull(true)`, `ShopMotion` shake reuse on a rejected `[+]`. Reuse `FxSpritePool`/`HeartBurstPool` — **no new pooling**.
13. **Debug hooks + evidence capture** (§12). Final full-suite run + console-clean check.

---

## 12. Acceptance evidence the implementer must attach

1. `home_1290x2796.png` — Home, room full-bleed, nav + pips + reach chip.
2. `home_1290x1720.png` — Home at 4:3 (nav flush, no indicator band).
3. `feed_1290x2796.png` — Feed tab, ≥1 LIVE post showing its badge + `DAY n/14`.
4. `shop_1290x2796.png` — Shop tab, full-height sheet, **no** close button, nav visible.
5. `profile_1290x2796.png` — Profile tab, real followers/likes/posts, milestone placeholder grid.
6. `home_curve_1290x2796.png` — Home with a live curve running, curve chip bottom-right.
7. `topbar_6digit.png` — cropped top bar with `DebugSetFollowers(123456)` and cash ≥ `$999K`: zero clipping, zero overlap.
8. `topbar_safearea.png` — same crop with `DebugSetSafeArea(159, 102)`: nothing under the notch, nav clear of the home indicator.
9. Console screenshot: zero errors, zero warnings across a full create→publish→feed→shop→profile→sleep cycle.
10. Test-runner screenshot: total count and 0 failures.
11. Runtime `worldBound` dump proving `≥132px` on: each of the 4 nav tabs, `#create-button`, `#shell-chip-left-hit`, `#shell-chip-right-hit`.

Editor-only hooks required for 1–8: `DebugForceTab(AppTab)`, `DebugForceCurveChip()`, `DebugForceReachChip()`, `DebugSetSafeArea(float,float)`, plus the existing `DebugSetFollowers`, `DebugForceEventRaise`. Rationale unchanged from precedent: **UI Toolkit synthetic clicks are Down+Up only and cannot satisfy `Button.clickable`'s live Input System gate.**

**Orchestrator addition (plan overrides the list above where stricter):** the plan requires a screenshot per tab at BOTH aspect ratios — add `feed_1290x1720.png`, `shop_1290x1720.png`, `profile_1290x1720.png` to the evidence set.

---

## 13. Known-hazard checklist (verify each in the report)

- [ ] `PickingMode.Ignore` on the `AppShell` `StretchToFill` wrapper **and** on `#hud-root`, `.shell-chip`, `#reach-tooltip`, `#nav-slot-create`, and every non-interactive child of a `.nav-tab` Button.
- [ ] All `Q<>("scrim")` calls stay scoped to their screen root (`TopicSelectScreenView`, `ShopScreenView`). `AppShell` introduces **no** scrim. Total scrims after this change: still 3 (topic, shop, event card).
- [ ] `#nav-root` uses `PickingMode.Position` so nav taps don't fall through to the room's `#bed-hit`.
- [ ] Shop tab: `#scrim` set to `PickingMode.Ignore` (decorative dim only) so a stray tap doesn't back out of the tab.
- [ ] `.chip-hit` wrappers give both shell chips a 132px tap box without stretching the 80px chip art (the `.btn-hit` pattern).
- [ ] `AppShellView.Unbind()` releases `HomeViewModel.NextPostReachBonusPercentChanged` and `ActiveCurveChanged`; `TopicSelectScreenView` releases the same on `SetVisible(false)` or in `TopicSelectFlowState.Exit`.
- [ ] `-unity-slice-scale: 5px` present on **every** new 9-sliced rule (navbar, chips, badge, tray, tooltip).

---

## 14. Out of scope (explicitly deferred)

Framed feed cards (mockup shows `ui_panel_frame` per row — R7) · tab notification badges · Profile depth beyond v1 stats · Android hardware back · milestone detail cards · sound · monetization · any `Game.Core`, save-schema, or project-settings change · retiring `_retired/` art · fixing the stale `RoomAnchors.TopBarHeightPx = 91f` unit mismatch (pre-existing; see F4).

---

## 15. Flags for the orchestrator (+ orchestrator rulings, recorded 2026-08-23)

- **F1 — "Live post view" does not exist.** Plan §"During a live post curve" assumes a screen that was never built. Ruled: curve chip → Feed tab (R1). **ORCHESTRATOR: ACCEPTED** — conservative, no new screen; noted as open question for the human at the P2 gate.
- **F2 — Pips during Sleep.** Read "HOME ONLY" as including Sleep (same room, energy refilling is the point). **ORCHESTRATOR: ACCEPTED**; one-clause flip available if human objects at gate.
- **F3 — File rename, not delete.** **ORCHESTRATOR: ACCEPTED with amendment** — the project is NOT under git (checked 2026-08-23), so "git history" is unavailable. Before step 6, pre-rename copies of `HomeScreen.uxml`, `HomeScreen.uss`, `HomeScreenView.cs` are archived by the orchestrator to `.claude/plans/review/ui-layout-v2/archive/` to satisfy the plan's archival intent. Missing version control flagged to the human separately.
- **F4 — Pre-existing unit bug (not fixed here).** `RoomAnchors.TopBarHeightPx = 91f` unit mismatch. **ORCHESTRATOR: ACCEPTED** — leave alone; logged as follow-up candidate.
- **F5 — Mockup vs. ruling conflicts.** No pips on Feed (human ruling wins over composite); 4 contiguous pips not 5 gapped (data wins). **ORCHESTRATOR: ACCEPTED both**; both visible deltas listed for human confirmation at the P2 gate.

---

**Key file paths referenced in this spec**
`.claude/plans/PLAN-ui-layout-v2.md` · `.claude/plans/review/ui-layout-v2/mockups/` (6 approved composites) · `.claude/plans/review/ui-layout-v2/work/gen_mockups.py` (**authoritative geometry source for §4**) · `.claude/plans/review/ui-layout-v2/kit/` (17 natives) · `Assets/_Game/Scripts/Presentation/UIRootController.cs` · `Assets/_Game/Scripts/Presentation/Views/{ScreenKind,HomeScreenView,HudBarView,PostCardView,ShopScreenView,TopicSelectScreenView,ShopMotion}.cs` · `Assets/_Game/Scripts/Presentation/Room/{RoomDioramaView,RoomAnchors}.cs` · `Assets/_Game/Scripts/Presentation/Character/AmbientStateMachine.cs` · `Assets/_Game/Scripts/Presentation/Util/{NumberFormatter,ResponsiveAspect,Easing}.cs` · `Assets/_Game/UI/{Theme,HudBar,HomeScreen,PostCardView,ShopScreen,TopicSelectScreen}.{uxml,uss}` · `Assets/_Game/Scripts/Editor/PixelArtImportPostprocessor.cs` · `Assets/_Game/Art/Pixel/Room/spr_room_bg.png` (258×559) · `Assets/_Game/Data/EnergyConfig.asset` (Max 100 / Cost 25 → 4 pips)
