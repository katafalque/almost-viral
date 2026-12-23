<!-- Spec authored by unity-game-architect 2026-08-23; orchestrator-saved verbatim (architect has no Write). -->

# SPEC: Shop screen & room gear swapping — Stage 2 item 4

*Final Stage-2 phase. Built on `SPEC-money-gear.md` (§4 gear model, §6 GearService API, §7 presentation notes) — **nothing in `Game.Core` changes**. This is a UI + wiring spec. Authored against the real code as of 2026-08-23 (180 EditMode tests green, save v2 shipped).*

---

## 0. Verified facts from the code (this spec is built on these, not on guesses)

| Fact | Source | Consequence |
|---|---|---|
| `RoomDioramaView` builds every prop as an absolutely-positioned `VisualElement` in a **fixed ctor sequence**; z-order == insertion order. Anchors are `(anchorX, anchorY)` top-left in **raw 258×559 room px**, converted by `RoomAnchors.ToPercent`; **w/h are read from `sprite.rect`**, not from the table | `Room/RoomDioramaView.cs:89-108`, `:359-382` | New gear slots need only an anchor; size is automatic. Paint order is a code-level insertion point, not a data field alone |
| The diorama box is scaled **uniformly**: `s = panelWidth / 258`, `height = 559 * s` | `RoomDioramaView.OnGeometryChanged`, `RoomAnchors.DioramaTop` | There is **no vertical squeeze in the layout math**. The artist's observed ~0.9 is screenshot cropping/aspect, not a transform. **Author anchors in raw bg space — see §4.3** |
| Current stock anchors: `prop-ringlight (128,254)`, `prop-desk (158,346)`, `prop-chair (148,332)`, `prop-plant (4,400)` | `RoomDioramaView.cs:96-108` | Ringlight/desk anchors are reused verbatim as the *stock* gear-slot anchors |
| `prop-ringlight` is inserted **after** `prop-blanket_edge` and **before** `char-slot`; `prop-desk` is inserted **after** `char-slot`/`prop-chair` | same | Two paint bands already exist: "behind character" and "desk foreground" |
| `ShowScreen` toggles all 5 views and calls `_ambient.SetScreen(kind)` only when `kind != Title` | `UIRootController.cs:259-273` | Adding `ScreenKind.Shop` costs 2 lines |
| `AmbientStateMachine.ReevaluateContext`'s **final `else` catches every ScreenKind that is not TopicSelect/Creating/ScorePreview/Home-at-night** | `Character/AmbientStateMachine.cs:108-140` | `SetScreen(Shop)` from Home is a **no-op** (`wasHomeContext == true`) — the character keeps idling/walking behind the sheet, no ambient test changes, **zero new branches** |
| `PixelArtImportPostprocessor` forces Sprite/Point/PPU1/uncompressed on **everything under `Assets/_Game/Art/Pixel/`** only | `Editor/PixelArtImportPostprocessor.cs:15-19` | Props → `Art/Pixel/Props/`. Icons → `Art/Pixel/UI/` (where `icon_topic_*.png` already live as C#-assigned Sprites) |
| `Art/UIPixel/` exists **only** because `-unity-slice-*` silently no-ops on Sprite sub-assets (PLAN-ui-pixel deviation) | `Theme.uss` header, STATUS archive | Gear icons are not 9-sliced and are per-item **data**, so USS cannot select them → they do **not** belong in `Art/UIPixel/` |
| `HudBarView` cash counter already pulses on any nonzero delta (`SetTarget(pulse: delta != 0)`) and `HudView.SetVisible(inGame)` is true for any non-Title screen | `Views/HudBarView.cs:54-57`, `UIRootController.cs:267-269` | Juice effect J1 is **free** |
| `FxSpritePool.SpawnFlipbook(...)` takes room-px **centre** coords and is capped at 12 concurrent, zero steady-state GC; `_fxLayer.schedule.Execute(...).StartingIn(ms)` is the existing stagger idiom | `Pooling/FxSpritePool.cs:119`, `RoomDioramaView.SpawnThoughtDots` | Juice effect J2 needs no new pooling code |
| `Game.Tests` references `Game.Presentation`; `TitleMenuModel`/`TitleMotion` are engine-free Presentation classes tested in EditMode | `Tests/Game.Tests.asmdef`, `TitleMotionTests.cs` | `ShopViewModel`/`ShopMotion` are EditMode-testable by the same precedent |
| `GearCatalog.asset` line order is **ringlight, mic, phone, pc**; line display names `Ring Light` / `Mic` / `Phone` / `PC / Editing`; `GearSO._shopIcon`, `_roomPropSprite`, `GearLineSO._stockPropSprite` are all **null today** | `Data/Gear/*.asset` (raw YAML read) | Row order is authored data; §4 fills the sprite fields |

---

## 1. Goal

The player taps SHOP on the Home sheet, sees four gear lines with two tiers each — what it costs, what it does in plain words, and whether they can have it yet. Buying is instant and physical: the money counter in the top bar snaps down, the item flips to OWNED, and behind the sheet the actual object appears in the room in a small burst of sparkle. Closing the shop, the room is visibly theirs: a bigger ring light, a real mic, a better PC. Gear they cannot afford reads as a goal, not an error; gear locked behind a cheaper tier says so in words.

---

## 2. Entry point, flow, and clock — decisions

### 2.1 Entry: a SHOP button in the Home feed-sheet header

`HomeScreen.uxml`'s sheet currently opens with a bare `<ui:Label text="RECENT POSTS" class="section-label" />`. Wrap it in a row:

```
#feed-sheet
  .home-screen__feed-header        (flex-direction: row; align-items: center)
    Label "RECENT POSTS" .section-label   (flex-grow: 1)
    Button #shop-button .btn-hit .home-screen__shop-button
      VisualElement .btn .btn-secondary   (picking-mode="Ignore")
        Label "SHOP" .btn__label          (picking-mode="Ignore")
  ScrollView #feed .home-screen__feed
```

* **Why here, not the top bar or a second floating CTA.** The top bar's 140px content row is full (avatar + handle + followers + cash) and is persistent on *every* screen — the shop is a Home-level action, like Create Content. A second floating CTA would collide with the centered `.floating-cta` and with the feed's `padding-bottom: 480px` clearance. The sheet header is empty real estate on the right, is only visible on Home, and never occludes the room.
* **Hit area:** `.btn-hit` supplies `min-height: 132px`; the inner `.btn` is the standard 120px. `.home-screen__shop-button` adds `margin-right: var(--space-20)` only. **No new icon** — the button is text-only (`SHOP`), because no shop/cart glyph exists in the kit and this spec adds no art.
* `HomeScreenView` gains `public event Action ShopClicked;` wired from `_shopButton.clicked`, mirroring the existing `CreateClicked`. `UIRootController.BuildViews` subscribes: `HomeView.ShopClicked += OnShopClicked;` → `Machine.ChangeState(new ShopFlowState(this))`.

### 2.2 Flow: a real `ScreenKind`, rendered as a scrim + sheet overlay

**Decision: new `ScreenKind.Shop` (appended LAST, after `Title`) + `ShopFlowState`, presented visually as scrim + bottom sheet — the exact TopicSelect pattern.**

* Every screen in this project is a `ScreenKind` toggled by `ShowScreen`; an ad-hoc overlay outside that machine would be the only screen the flow machine cannot see and the only one `SetVisible` doesn't own. TopicSelect proves a modal *look* and a full `ScreenKind` are compatible.
* Appending after `Title` shifts no existing enum value (`AmbientStateMachineTests` uses named members; `TitleScreenView` unaffected).
* `ShowScreen` gains exactly two lines: `ShopView.SetVisible(kind == ScreenKind.Shop);` and `Shop` is included in `inGame` (it is `!= Title`, so **no change** to the `inGame` expression — HUD and diorama stay visible, which is the point).
* `ShopFlowState.Enter()` → `_ctrl.ShopView.Bind(_ctrl.BuildShopViewModel()); _ctrl.ShowScreen(ScreenKind.Shop);`. `Exit()` → `_ctrl.ShopView.Unbind()` (disposes the VM's event subscriptions).
* Return paths, both → `new HomeFlowState(ctrl)`: the floating **Close** button, and a scrim tap (`_scrim.RegisterCallback<ClickEvent>`), matching `TopicSelectScreenView` exactly.

### 2.3 Ambient character: no code, by design

Do **not** add a `ScreenKind.Shop` branch to `AmbientStateMachine.ReevaluateContext`. Entering Shop from Home leaves `_isHomeContext == true` and `wasHomeContext == true`, so `SetCurrent` is never called — the character continues its idle/walk cycle uninterrupted behind the sheet, and returns to Home with zero visual discontinuity. This is the desired behaviour *and* the zero-diff one.

### 2.4 The sim clock keeps running while the shop is open

**Decision: no pause.** `GameBootstrap.Update` advances the facade whenever a session is active, and the class header already records the standing rule *"The clock never pauses during the create/preview flow."* TopicSelect, Creating and ScorePreview all tick. Pausing for the shop would (a) be the first exception to that rule, (b) require new `GameClock.IsPaused` plumbing and an autosave-interaction review, and (c) turn the shop into a free-time exploit once Stage 4 energy lands. The consequence — cash arriving *while* the player browses — is handled: `ShopViewModel` subscribes to `Wallet.CashChanged` and rows flip from *insufficient* to *buyable* live (§3.4, test T10).

---

## 3. `ShopViewModel` (Game.Presentation.ViewModels)

Plain C# events, no `[CreateProperty]`, no `dataSource` — matching every existing VM in this project (see §8 skills note).

### 3.1 Types

```csharp
namespace Game.Presentation.ViewModels
{
    public enum ShopRowState { Owned, Affordable, Insufficient, Locked }

    /// Engine-light input row, built by UIRootController from GearSO/GearLineSO.
    /// Plain class with public fields so EditMode tests can build fixtures with Icon = null.
    public sealed class ShopItemSource
    {
        public string GearId; public int Tier; public string DisplayName;
        public long Cost; public ScoreAxis Axis; public float BaselineBonus; public float VarianceDelta;
        public UnityEngine.Sprite Icon;
    }

    public sealed class ShopLineSource
    {
        public string LineId; public string DisplayName; public List<ShopItemSource> Items;
    }

    public sealed class ShopRowVM
    {
        public string GearId { get; }
        public string LineId { get; }
        public int Tier { get; }
        public string DisplayName { get; }
        public string EffectText { get; }        // §3.2
        public string LockHint { get; }          // "Needs Clip-On Ring Light"; "" for tier 1
        public long Cost { get; }
        public string PriceFormatted { get; }    // "$" + NumberFormatter.FormatExact(Cost)
        public UnityEngine.Sprite Icon { get; }
        public ShopRowState State { get; internal set; }
    }

    public sealed class ShopLineVM
    {
        public string LineId { get; }
        public string DisplayName { get; }
        public IReadOnlyList<ShopRowVM> Rows { get; }
    }

    public sealed class ShopViewModel
    {
        public ShopViewModel(IReadOnlyList<ShopLineSource> lines, GearService gear, Wallet wallet);

        public IReadOnlyList<ShopLineVM> Lines { get; }

        /// Raised at most once per triggering change, and ONLY if at least one row's State differs.
        public event Action StatesChanged;
        /// Raised after every TryPurchase call, whatever the result. (result, gearId)
        public event Action<PurchaseResult, string> PurchaseAttempted;

        public PurchaseResult TryPurchase(string gearId);
        public void Dispose();     // unsubscribes from Wallet.CashChanged + GearService.GearPurchased

        // Pure, static, testable:
        public static ShopRowState ResolveState(bool owned, int ownedTierInLine, int tier, long cost, long cash);
        public static string DescribeEffect(ScoreAxis axis, float baselineBonus, float varianceDelta);
    }
}
```

`ShopRowVM` instances are **built once** in the ctor and never reallocated; `RecomputeStates()` mutates `State` in place. Rebinding the view re-reads `Lines`.

### 3.2 `DescribeEffect` — exact rules and worked examples

```
axisName = (axis == ScoreAxis.Creativity) ? "Creativity" : "Visuals"
text     = "+" + baselineBonus.ToString("0.0", InvariantCulture) + " " + axisName
if (varianceDelta < 0f) text += ", steadier scores"
return text
```

ASCII separator only — the monogram font's coverage of `·`/`—` is unverified, and a missing glyph is a shipped tofu box.

| Gear | Axis / bonus / variance | Expected |
|---|---|---|
| `ringlight_t1` | Visuals, +0.3, −0.6 | `+0.3 Visuals, steadier scores` |
| `phone_t1` | Visuals, +0.7, 0 | `+0.7 Visuals` |
| `mic_t2` | Creativity, +0.8, −1.3 | `+0.8 Creativity, steadier scores` |
| `pc_t2` | Creativity, +1.6, 0 | `+1.6 Creativity` |

The **"affects your NEXT post"** rule (`SPEC-money-gear.md` §2.3) is **not** repeated per row — it is one static footer line under the scroll list:
`New gear only affects posts you make from now on.`

### 3.3 `ResolveState` — exact rules (mirrors `GearService.TryPurchase` order 2→3→4)

```
if (owned)                                        return Owned;
if (tier > 1 && ownedTierInLine != tier - 1)      return Locked;
if (cash < cost)                                  return Insufficient;
return Affordable;
```

Worked: `(owned=true, ownedTier=1, tier=1, cost=120, cash=0)` → `Owned`. `(false, 0, 2, 480, 99999)` → `Locked` (rich but no T1). `(false, 1, 2, 480, 479)` → `Insufficient`. `(false, 1, 2, 480, 480)` → `Affordable` (`<` is strict, matching `Wallet.TrySpend`).

### 3.4 Update discipline and the pinned-event-order hazard

`SPEC-money-gear.md` §6 pins `CashChanged → GearPurchased → ModifiersChanged`. Naïvely recomputing on `CashChanged` would publish an intermediate frame in which the *just-purchased* row reads `Insufficient` (cash already spent, ownership not yet recorded) — a visible one-frame red flash on every successful buy.

**Required implementation:**

```
private bool _inPurchase;

public PurchaseResult TryPurchase(string gearId) {
    _inPurchase = true;
    PurchaseResult r;
    try { r = _gear.TryPurchase(gearId); } finally { _inPurchase = false; }
    RecomputeStates();                       // exactly one pass, post-transaction
    PurchaseAttempted?.Invoke(r, gearId);
    return r;
}
private void OnCashChanged(long total, long delta) { if (_inPurchase) return; RecomputeStates(); }
private void OnGearPurchased(GearDef def)          { if (_inPurchase) return; RecomputeStates(); }
```

`RecomputeStates()` walks all rows, reads `_gear.OwnedTier(lineId)` **once per line**, compares each computed state to the stored one, and raises `StatesChanged` once iff anything changed (mvvm skill: "guard against redundant notifications"). Zero allocation per pass.

`Dispose()` is called from `ShopScreenView.Unbind()`, which `ShopFlowState.Exit()` calls — no leaked subscriptions across shop visits.

### 3.5 Construction from data

`GameBootstrap` gains one additive accessor mirroring `TopicCatalog`:
`public GearCatalogSO GearCatalogAsset => _gearCatalog;`

`UIRootController.BuildShopViewModel()` maps `GearCatalogAsset.Lines` → `ShopLineSource` (line order preserved) and each `GearLineSO.Tiers` → `ShopItemSource` (tier order preserved; `Icon = gear.ShopIcon`), then `new ShopViewModel(sources, Facade.Gear, Facade.Wallet)`.

---

## 4. Room prop swapping

### 4.1 Asset import contract

**Props → `Assets/_Game/Art/Pixel/Props/`** (inside `PixelArtImportPostprocessor`'s watched root, so Sprite / Single / PPU 1 / Point / uncompressed / no-mips / FullRect is enforced automatically and permanently — do not hand-set importer settings).

| Source (`.claude/plans/review/money-gear/props/`) | Destination |
|---|---|
| `spr_prop_ringlight_t1.png`, `_t2.png` | same names |
| `spr_prop_mic_t1.png`, `_t2.png` | same names |
| `spr_prop_phone_t1.png`, `_t2.png` | same names |
| `spr_prop_pc_t0.png`, `_t1.png`, `_t2.png` | same names |
| `extra_desk_bare_mug.png` | **overwrites `spr_prop_desk.png` in place** |

**The desk overwrite (orchestrator ruling, binding).** Copy the current `Assets/_Game/Art/Pixel/Props/spr_prop_desk.png` to `Assets/_Game/Art/Pixel/Props/_retired/spr_prop_desk_bakedpc.png` first (project precedent for retiring art), then overwrite the original file **keeping its existing `.meta`/GUID** so `RoomArtLibrarySO._propDesk` and every serialized reference stay wired. **Verify the overwritten PNG's pixel dimensions equal the original's**; if they differ, the desk's `(158,346)` anchor must be adjusted so the rendered rect is unchanged, and that adjustment reported.

**Shop icons → `Assets/_Game/Art/Pixel/UI/icon_gear_<line>_t<tier>.png`** (8 files, 16×16). **Decision (brief item 6): Sprite, not `Art/UIPixel/` Default texture.** `Art/UIPixel/` exists solely to work around `-unity-slice-*` no-op'ing on Sprite sub-assets; these icons are never 9-sliced and are *per-item data* that USS cannot select. They are assigned to `GearSO._shopIcon` and applied in C# via `style.backgroundImage = new StyleBackground(sprite)` — byte-for-byte the pattern `TopicSO.Icon` / `icon_topic_*.png` already ships. Rendered through the existing `.icon-16` rule (80×80 = 16×5).

### 4.2 Data additions (no new SO type)

`GearSO` gains one serialized field:
```
[SerializeField] private Vector2Int _roomPropAnchorRoomPx;   // top-left, raw 258x559 bg space
public Vector2Int RoomPropAnchorRoomPx => _roomPropAnchorRoomPx;
```
`GearLineSO` gains two:
```
[SerializeField] private Vector2Int _stockPropAnchorRoomPx;
[SerializeField] private int _roomPaintOrder;    // ascending; 10-19 = behind character, 20-29 = desk foreground
public Vector2Int StockPropAnchorRoomPx => _stockPropAnchorRoomPx;
public int RoomPaintOrder => _roomPaintOrder;
```
`GearSO.ToCore()` is **unchanged** (anchors are presentation-only; `Game.Core` stays untouched). No new `RoomGearSlotsSO` — a fifth SO type duplicating the tier lists would violate "no premature patterns," and a designer adding a tier already edits exactly one asset.

### 4.3 Anchor authoring — bg space, verified against the composites

Every anchor is a **top-left offset in the raw 258×559 room grid**, identical in kind to the existing `AddStaticSprite(name, sprite, 158, 346)` entries. There is no squeeze to compensate for: `OnGeometryChanged` scales the diorama uniformly by `panelWidth/258` (§0). The artist's caution is correctly resolved by **authoring in bg space and ignoring the screenshot's apparent aspect**.

**Authoritative procedure:** `composites/room_t1.png` and `composites/room_maxed.png` are 258×559 bg-space renders by the artist. For each prop, measure its exact top-left in the corresponding composite (e.g. by alpha-bbox differencing against `composites/room_stock.png`) and use that as the anchor. The artist's stated coordinates below are the **expected values (±1 px)**; on any disagreement the composite measurement wins and the deviation is reported.

| Line | `_roomPaintOrder` | Stock anchor (`GearLineSO`) | T1 anchor | T2 anchor |
|---|---|---|---|---|
| `ringlight` | 10 | **(128, 254)** — current `prop-ringlight` value, reuse verbatim | (95, 190) | (91, 174) |
| `phone` | 11 | *(no stock sprite — nothing drawn)* | (120, 356) | (96, 345) |
| `pc` | 20 | **derived, see below** | derived | derived |
| `mic` | 21 | *(no stock sprite)* | (150, 348) | (152, 332) |

**`pc` anchors (derived, must be exact).** `spr_prop_pc_t0.png` is an exact crop of the monitor baked into the *old* desk sprite. Derive its anchor by template-matching `spr_prop_pc_t0.png` inside `_retired/spr_prop_desk_bakedpc.png` to get `cropOffset`, then `pcT0Anchor = (158, 346) + cropOffset`. The artist's range `desk-origin + (3..8, 13..15)` predicts `x ∈ [161,166]`, `y ∈ [359,361]`; a match outside that range means the wrong source file — stop and report. `pc_t1` / `pc_t2` anchors are then measured from `room_t1.png` / `room_maxed.png` by the same composite procedure, and must share `pc_t0`'s bottom row (the desk surface contact line).

**`mic` paints above `pc`** (21 > 20) so `mic_t2`'s boom can overlap the monitor corner as the artist intended.

### 4.4 `RoomPropSelection` — pure, testable

```csharp
namespace Game.Presentation.Room
{
    public static class RoomPropSelection
    {
        /// null/empty result == draw nothing. ownedTier <= 0 -> stock; index clamped to the last tier.
        public static string SpriteIdForTier(string stockSpriteId, IReadOnlyList<string> tierSpriteIds, int ownedTier);
    }
}
```
Rules: `ownedTier <= 0` → `stockSpriteId`. `tierSpriteIds == null || Count == 0` → `stockSpriteId`. Otherwise `tierSpriteIds[min(ownedTier, Count) - 1]`.

This function is the unit-tested contract; `RoomDioramaView` performs the identical selection over parallel `Sprite`/`Vector2Int` arrays (ids are the save-safe/logging key, sprites are what render).

### 4.5 `RoomDioramaView` changes

* Ctor signature becomes `RoomDioramaView(VisualElement root, RoomArtLibrarySO art, AmbientStateMachine ambient, GearCatalogSO gearCatalog = null)`. `null` → no gear slots are built and the view behaves exactly as today (protects any direct-construction test).
* **Delete** the `AddStaticSprite("prop-ringlight", art.PropRingLight, 128, 254)` call. The ringlight is now a gear slot whose *stock* sprite is `spr_prop_ringlight` at `(128,254)` — assign `GearLine_ringlight._stockPropSprite` = the existing `spr_prop_ringlight.png` asset and `_stockPropAnchorRoomPx` = `(128,346)`… **no: `(128,254)`**. `RoomArtLibrarySO._propRingLight` stays in the asset (harmless, now unread by the diorama) — do not delete the field.
* Build one `VisualElement` per catalog line (`name = $"gear-slot-{lineId}"`, `pickingMode = Ignore`, same background/scale-mode setup as `AddStaticSprite`), inserted at these exact points in the existing ctor sequence:
  * after `prop-blanket_edge`, before `char-slot`: all lines with `_roomPaintOrder` in **10..19**, ascending.
  * after `prop-desk`, before `prop-plant`: all lines with `_roomPaintOrder` in **20..29**, ascending.
* New public API: `public void SetGearTier(string lineId, int ownedTier)` — selects sprite+anchor per §4.4, sets `backgroundImage` and `ApplyRect(e, RoomAnchors.ToPercent(ax, ay, sprite.rect.width, sprite.rect.height))`, and sets `display: None` when the resolved sprite is null. Records the slot's rendered centre for §5's sparkle.
* New public API: `public void PlayGearSwapFx(string lineId)` — §5 J2.

### 4.6 Wiring in `UIRootController`

* `BuildViews`: pass `_bootstrap.GearCatalogAsset` to the `RoomDioramaView` ctor.
* `EnterGameplay` (after `Facade` is set, before `Machine.ChangeState(new HomeFlowState(...))`): for each `GearCatalogAsset.Lines` line, `_diorama.SetGearTier(line.Id, Facade.Gear.OwnedTier(line.Id));` — **this is what makes a loaded save render its owned tiers**.
* `BindFacadeEvents`: `Facade.Gear.GearPurchased += OnGearPurchased;` →
  ```
  _diorama.SetGearTier(def.LineId, Facade.Gear.OwnedTier(def.LineId));
  _diorama.PlayGearSwapFx(def.LineId);
  ```
  Subscribing to `GearService` (not a new facade event) keeps `Game.Core` untouched; `Facade.Gear` is already public.

### 4.7 Stock-room pixel-identity gate (blocking)

Before touching the desk, capture a Home screenshot at 1290×2795 with a fresh save. After steps 2–4 of §7, capture again. **Required: byte-identical inside the diorama region.** The only changed inputs are the bare-desk sprite plus `pc_t0` drawn back on top of it at the derived anchor, so any non-zero diff means the `pc_t0` anchor or the desk overwrite is wrong. Report the diff figure; do not proceed on a non-zero result.

---

## 5. Shop layout (pixel kit, monogram, 5×)

New files `Assets/_Game/UI/ShopScreen.uxml` + `ShopScreen.uss`; new `Views/ShopScreenView.cs`. Rows are built **programmatically**, exactly like `TopicSelectScreenView` (per-item data cannot live in UXML).

### 5.1 UXML skeleton

```
#shop-root .screen .shop-screen
  #scrim .scrim
  #shop-sheet .sheet .shop-screen__sheet
    Label "GEAR SHOP" .section-label
    ScrollView #shop-lines .shop-screen__scroll
    Label "New gear only affects posts you make from now on." .shop-screen__footer
  Button #close-button .btn-hit .floating-cta
    VisualElement .btn .btn-secondary (Ignore)
      Label "Close" .btn__label (Ignore)
```

### 5.2 Programmatic row structure (per line, per tier)

```
VisualElement .shop-line
  Label   <line.DisplayName>  .section-label .shop-line__header
  VisualElement .shop-row .row-pressable .hairline-bottom   [+ state modifier]
    VisualElement .icon-16 .shop-row__icon        (Ignore; backgroundImage = row.Icon)
    VisualElement .shop-row__body                 (Ignore)
      Label <row.DisplayName>                     .shop-row__name   (Ignore)
      Label <effect or lock hint>                 .shop-row__effect (Ignore)
    Label <price or "OWNED">                      .shop-row__state  (Ignore)
```
State modifier class, one of: *(none for Affordable)*, `.shop-row--owned`, `.shop-row--insufficient`, `.shop-row--locked`.
`.shop-row__effect` text = `row.LockHint` when `State == Locked`, else `row.EffectText`.
`.shop-row__state` text = `"OWNED"` when `State == Owned`, else `row.PriceFormatted`.
Each `.shop-row` registers `ClickEvent → _vm.TryPurchase(gearId)`; **no client-side gating** — all five `PurchaseResult` values come back from Core and are handled in one place (§5.4).

### 5.3 `ShopScreen.uss` (exact values; every pixel value is on the 5× grid)

```
.shop-screen__sheet { top: 20%; padding-left: var(--space-20); padding-right: var(--space-20); }
.shop-screen__scroll { flex-grow: 1; }
.shop-screen__scroll > .unity-scroll-view__content-viewport > .unity-scroll-view__content-container {
    padding-bottom: 480px;   /* clears the floating Close CTA (bottom 210 + btn-hit 132) — same value as Home's feed */
}
.shop-screen__footer { font-size: var(--font-caption); color: var(--color-text-secondary);
                       padding-left: var(--space-20); padding-right: var(--space-20);
                       padding-top: var(--space-8); padding-bottom: var(--space-8);
                       white-space: normal; }
.shop-line { flex-direction: column; margin-bottom: var(--space-8); }
.shop-line__header { padding-top: var(--space-8); padding-bottom: var(--space-4); }
.shop-row { flex-direction: row; align-items: center; height: 260px;
            padding-left: var(--space-20); padding-right: var(--space-20); }
.shop-row__icon { margin-right: var(--space-12); }
.shop-row__body { flex-grow: 1; justify-content: center; }
.shop-row__name { font-size: var(--font-title); -unity-font-style: bold; color: var(--color-text-primary); }
.shop-row__effect { font-size: var(--font-caption); color: var(--color-text-secondary); margin-top: var(--space-4); }
.shop-row__state { font-size: var(--font-stat-sm); -unity-font-style: bold;
                   color: var(--color-text-primary); margin-left: var(--space-12); }
.shop-row--owned .shop-row__name,
.shop-row--owned .shop-row__state { color: var(--color-text-secondary); }
.shop-row--insufficient .shop-row__state { color: var(--color-text-disabled); }
.shop-row--locked .shop-row__name,
.shop-row--locked .shop-row__effect,
.shop-row--locked .shop-row__state { color: var(--color-text-disabled); }
.compact .shop-screen__sheet { top: 12%; }
```

* **No new colors, radii or shadows** — every value is a `Theme.uss` token (design never-list).
* **Scroll is mandatory, not optional:** content ≈ 4 lines × (≈100 header + 2 × 260) ≈ 2480 px + footer, against a ≈2236 px sheet at `top: 20%`. Same overflow pattern as `.score-preview-screen__rows-scroll`, which is the in-project precedent for exactly this 5×-density overflow.
* Row height 260 px is 2.0× the 132 px tap-target minimum; icon 80 px = 16 tex px × 5.

### 5.4 Per-result feedback (`ShopScreenView.OnPurchaseAttempted(result, gearId)`)

| Result | Feedback |
|---|---|
| `Success` | Row restyles to `.shop-row--owned` (via the `StatesChanged` pass, which fires first); top-bar cash counter pulses **for free** (J1); room prop swaps + sparkle burst (J2) |
| `InsufficientFunds` | Row shake (J3) on the tapped row |
| `PrerequisiteMissing` | Row shake (J3) on the tapped row (the row already displays `LockHint` permanently) |
| `AlreadyOwned` | Nothing (idempotent double-tap protection lives in Core) |
| `UnknownGear` | Nothing visible + `Debug.LogWarning($"[Shop] unknown gear id '{gearId}'")` — unreachable from a catalog-built row; the log exists so a data error is not silent |

---

## 6. Purchase juice — 3 effects, no DOTween, zero GC

The project has no tweening library and the juice skill's DOTween API is not available; the established idiom is manual per-frame math in `Tick(dt)` (`AnimatedCounter`, `FxSpritePool`, `TitleMotion`).

**J1 — cash counter pulse. Free, verify only.** `Wallet.TrySpend` raises `CashChanged(newTotal, -cost)`; `HudBarView.OnCashChanged` already calls `SetTarget(newTotal, pulse: true)` → 0.4 s ease-out count-down + 0.25 s / 1.18× scale pulse. The HUD is visible on `ScreenKind.Shop`. **No code.** Verify by screenshot that the top bar is not occluded by the shop sheet (`.top-bar` is `top: 0`, the sheet starts at 20 % — it is not).

**J2 — prop swap-in sparkle.** `RoomDioramaView.PlayGearSwapFx(lineId)` fires **3** pooled sparkles at the swapped slot's rendered rect, using the existing `SpawnFlipbook` + `schedule.Execute(...).StartingIn(ms)` stagger idiom:

| # | Centre (room px, relative to slot rect centre `c`, size `w`×`h`) | Delay |
|---|---|---|
| 1 | `c + (−w/4, −h/4)` | 0 ms |
| 2 | `c + (+w/4, 0)` | 100 ms |
| 3 | `c + (0, +h/4)` | 200 ms |

Parameters for all three: `frames = _art.SparkleFrames`, `frameDurations = {0.06, 0.14, 0.10}` (reuse `SparkleFrameDurationsSeconds`), `lifetimeSeconds: 0.42`, `driftRoomPx: Vector2.zero`, `scaleInSeconds: 0.14`, `fadeOutSeconds: 0.12`, `scaleInStartScale: 0.55`, `useBackEaseScaleIn: true`. Total 0.62 s. Pool hard cap is 12 and ambient FX are sparse — 3 concurrent is safe; the pool silently no-ops at cap, so there is no failure mode. Zero allocation (wrapper pool + element pool are both pre-warmed).

**J3 — insufficient/locked row shake.** New pure static, mirroring `TitleMotion`:

```csharp
namespace Game.Presentation.Views
{
    public static class ShopMotion
    {
        public const float ShakeDurationSeconds = 0.24f;
        public const float ShakeAmplitudeUiPx = 15f;   // 3 native px x5
        public const int   ShakeOscillations = 3;
        public static int ShakeOffsetUiPx(float elapsedSeconds);
    }
}
```
```
if (elapsed >= 0.24f) return 0;
decay = 1 - elapsed / 0.24
raw   = 15 * decay * sin(2*PI * 3 * elapsed / 0.24)
steps = raw / 5;  rounded = (steps >= 0) ? floor(steps + 0.5) : ceil(steps - 0.5)   // half away from zero
return (int)(rounded * 5)
```
Quantizing to multiples of 5 keeps the row on the native pixel grid — an unquantized shake resamples the pixel-art row edges every frame.

Worked examples: `t=0 → 0` · `t=0.02 → decay 0.916667, sin(π/2)=1, raw 13.75, steps 2.75 → 3 → 15` · `t=0.04 → sin(π)≈0 → 0` · `t=0.06 → decay 0.75, sin(3π/2)=−1, raw −11.25, steps −2.25 → −2 → −10` · `t=0.24 → 0` (guard) · `t=0.30 → 0`.

`ShopScreenView` holds **one** active shake (`_shakeRow`, `_shakeElapsed`), advanced from `UIRootController.Update` via a new `ShopView?.Tick(dt)` call, and writes `style.translate = new Translate(offset, 0)`. A second tap restarts the same shake on the new row (`_shakeRow.style.translate = default` on the old one first). Single struct assignment per frame, no allocation.

---

## 7. Implementation order (each step leaves the project compiling and green)

1. `GearSO._roomPropAnchorRoomPx`, `GearLineSO._stockPropAnchorRoomPx` + `_roomPaintOrder`, `GameBootstrap.GearCatalogAsset`. *(Additive; 180 tests untouched.)*
2. `RoomPropSelection` + tests T11. *(Pure addition.)*
3. Import 10 props + 8 icons per §4.1; archive `spr_prop_desk_bakedpc.png`; derive the `pc` anchors; fill every `_shopIcon`, `_roomPropSprite`, `_roomPropAnchorRoomPx`, `_stockPropSprite`, `_stockPropAnchorRoomPx`, `_roomPaintOrder` field on the 12 gear assets.
4. `RoomDioramaView` gear slots + `SetGearTier` + `PlayGearSwapFx`; `UIRootController` ctor arg, `EnterGameplay` initial `SetGearTier` loop, `GearPurchased` subscription. **Gate: §4.7 stock-room pixel diff == 0, and a save with `ownedGearIds` renders its tiers on load.**
5. `ShopMotion` + tests T12.
6. `ShopViewModel` + sources + tests T1–T10. **Gate: full suite green.**
7. `ScreenKind.Shop`, `ShopFlowState`, `ShowScreen` line, `HomeScreen.uxml/.uss` header row + `HomeScreenView.ShopClicked` + `UIRootController.OnShopClicked`.
8. `ShopScreen.uxml/.uss`, `ShopScreenView` (build/bind/unbind, `Tick`, `OnStatesChanged`, `OnPurchaseAttempted`), scrim + Close returns, J3 shake.
9. Evidence: 132 px hit-area measurement on the SHOP and Close buttons; screenshots of all four row states in one frame (achievable at cash ≈ $150 with `ringlight_t1` owned: `ringlight_t1` Owned / `ringlight_t2` Locked / `mic_t1` Affordable / `phone_t1` Insufficient); a real-click purchase before/after pair showing the room prop change; post-Play console clean.

---

## 8. Test cases (Game.Tests, EditMode) — 12 named fixtures

New files `ShopViewModelTests.cs`, `RoomPropSelectionTests.cs`, `ShopMotionTests.cs`. Fixtures build `ShopLineSource`/`ShopItemSource` by hand (`Icon = null`) plus a real `GameState` + `Wallet` + `GearCatalog` + `GearService`, using the §3.B costs and §4.2 effects.

1. `ResolveState_WorkedValues_MatchSpec` — `[TestCase]` ×5: `(true,1,1,120,0)→Owned`; `(false,0,1,120,120)→Affordable`; `(false,0,1,120,119)→Insufficient`; `(false,0,2,480,99999)→Locked`; `(false,1,2,480,480)→Affordable`.
2. `DescribeEffect_WorkedValues_MatchSpec` — `[TestCase]` ×4, the §3.2 table exactly (string equality, InvariantCulture).
3. `Rows_AreOrderedByCatalogLineThenAscendingTier` — 4 lines in order `ringlight, mic, phone, pc`; each `Rows.Count == 2` with `Tier` 1 then 2; `Lines[0].Rows[0].GearId == "ringlight_t1"`, `Lines[3].Rows[1].GearId == "pc_t2"`.
4. `Row_PriceFormatted_UsesDollarAndDigitGrouping` — `ringlight_t1 → "$120"`, `pc_t2 → "$840"`, and a synthetic 1_234 → `"$1,234"`.
5. `Row_LockHint_NamesThePreviousTier` — `ringlight_t2.LockHint == "Needs Clip-On Ring Light"`; `ringlight_t1.LockHint == ""`.
6. `Purchase_Success_MarksRowOwned_UnlocksTier2_AndNeverPublishesIntermediateInsufficient` — cash 120, buy `ringlight_t1`: result `Success`; `ringlight_t1.State == Owned`; `ringlight_t2.State == Insufficient` (not `Locked`); **`StatesChanged` observed exactly once**, and at every observation `ringlight_t1.State != Insufficient` (guards §3.4).
7. `Purchase_InsufficientFunds_RaisesResult_AndLeavesEveryStateUnchanged` — cash 119, buy `ringlight_t1` → `PurchaseAttempted(InsufficientFunds, "ringlight_t1")`, cash still 119, **zero** `StatesChanged`.
8. `Purchase_Tier2WithoutTier1_RaisesPrerequisiteMissing` — cash 5000, buy `ringlight_t2` → `PrerequisiteMissing`, cash 5000, zero `StatesChanged`, row still `Locked`.
9. `Purchase_AlreadyOwnedAndUnknownId_AreSurfacedAndInert` — buy `ringlight_t1` twice (cash 500) → second is `AlreadyOwned`, cash unchanged after the second call, one `GearPurchased` total; then `TryPurchase("laser_t9")` → `UnknownGear`, no mutation. *(Completes coverage of all 5 `PurchaseResult` values across tests 6–9.)*
10. `CashCreditedWhileShopOpen_FlipsInsufficientToAffordable_AndRaisesStatesChangedOnce` — cash 100 (all rows `Insufficient`/`Locked`), `wallet.Credit(50)` → `ringlight_t1` and `mic_t1` become `Affordable`, `phone_t1`/`pc_t1` stay `Insufficient`, `StatesChanged` raised exactly once. Then `wallet.Credit(1)` → **zero** further `StatesChanged` (no-change guard).
11. `OwnedTiersFromLoadedState_RenderAsOwnedOnFirstBuild` — construct `GameState` with `OwnedGearIds = ["mic_t1","ringlight_t1","ringlight_t2"]`, cash 0, build the VM: `ringlight_t1`/`ringlight_t2`/`mic_t1` are `Owned`; `mic_t2` is `Insufficient` (prerequisite met, cash 0); `phone_t2`/`pc_t2` are `Locked`.
12. `SpriteIdForTier_WorkedValues_MatchSpec` — `[TestCase]` ×6: ringlight `("prop_ringlight",[t1,t2],0)→"prop_ringlight"`, `(…,1)→"prop_ringlight_t1"`, `(…,2)→"prop_ringlight_t2"`, `(…,3)→"prop_ringlight_t2"` (clamp); mic `(null,[t1,t2],0)→null`, `(null,[t1,t2],1)→"prop_mic_t1"`.
13. `ShakeOffsetUiPx_WorkedValues_MatchSpec` — `[TestCase]` ×6, the §6 J3 table: `0→0`, `0.02→15`, `0.04→0`, `0.06→−10`, `0.24→0`, `0.30→0`.

*(13 named fixtures; items 1, 2, 12, 13 are `[TestCase]`-parameterised, so the raw case count is ≈30. Report the real delta from 180, not an estimate.)*

---

## 9. Out of scope

Anything in `Game.Core` (complete in S2.2 — if a Core change appears necessary, **stop and report**, do not improvise). New art of any kind. Selling/refunding gear. Tier 3+, staff, consumables. Gear preview-before-buy, "recommended" badges, sort/filter. Confirm-purchase dialogs (Core's `AlreadyOwned` idempotency is the double-tap guard). Sound. Shop entry from any screen other than Home. Offline catch-up, trends, milestones (Stages 3–6). Surfacing `GearSO._description` (see F3).

---

## 10. Skills applied

* **`scriptableobject-architecture`** — `[SerializeField] private` + public getters, validation in `OnValidate`, SOs as pure data with zero logic. **Diverged** from "one SO per concern" by extending `GearSO`/`GearLineSO` with anchor fields rather than adding a fifth `RoomGearSlotsSO`: a separate slots asset would duplicate the tier list, giving a designer two assets to keep in sync for one new item. **Did not adopt** `GameEventSO` channels (Stage 0 already ruled against an event bus; the project uses plain C# events).
* **`mvvm-binding-system`** — ViewModel is pure C#, tested without Play Mode; view holds zero game logic; redundant-notification guard (`StatesChanged` only fires on a real change); no `MonoBehaviour` reference from the VM. **Diverged from the skill's headline `[CreateProperty]` + `INotifyBindablePropertyChanged` + `dataSource` route**, which every other VM in this project also declines (`HudViewModel`, `HomeViewModel`, `PostCardViewModel`, `TitleMenuModel`) — the rows are programmatically built and per-item, so `binding-path` in UXML cannot address them, and introducing `Unity.Properties` for one screen would fork the project's binding idiom. This divergence was already ruled on in PLAN-ui-redesign Phase 3 ("kept project's event-MVVM over `[CreateProperty]`").
* **`juice-game-feel`** — layered feedback (counter pulse + world sparkle + failure shake), all effects < 0.7 s, feedback scaled to importance (purchase = world change; failure = 0.24 s nudge), input never blocked. **Diverged** on the entire DOTween API surface (not in the project; manual `Tick(dt)` math is the established idiom) and on hitstop/`Time.timeScale` (would stall the running sim clock, §2.4). Added a project-specific constraint the skill lacks: **all motion quantized to the 5 px native grid**, matching `TitleMotion`.
* **`object-pooling-system`** — reuses the existing pre-warmed `FxSpritePool` (prewarm 8 / hard cap 12, wrapper recycling) rather than adding a pool; the cap's silent no-op is the designed overflow behaviour. Shop rows are **not** pooled: the list is a fixed 8 rows built once per shop visit, so a pool would be ceremony.
* **`asset-import-pipeline`** — placed both asset classes inside the `PixelArtImportPostprocessor` watched root so import settings are enforced by the postprocessor forever instead of hand-set (and cannot drift on re-import); GUID-preserving in-place overwrite for the desk; `_retired/` archiving for the replaced sprite, per project precedent.
* **`ui-toolkit-modern`** — USS classes over inline styles, elements queried once in the view ctor, `%`-based sheet placement, `.btn-hit` wrapper for tap targets. **Diverged** from "NEVER hardcode pixel sizes": this project's pixel-art density contract *requires* exact 5×-grid pixel values (`Theme.uss` file header) — flex-only sizing would produce fractional texel scaling and visible shimmer.

---

## 11. Flags and open questions

**F1 (needs a human eye at the S2 gate, not a blocker).** The `mic_t2` boom deliberately overlaps the monitor corner (artist's streamer-look call, logged in STATUS S2.3). This spec honours it via `_roomPaintOrder` mic 21 > pc 20. If it reads as a bug rather than a look, the fix is one integer in one asset.

**F2 (ruled by me).** The desk sprite is overwritten in place, GUID-preserved, with the original archived to `_retired/`. This is technically destructive to a shipped asset — it is the orchestrator's binding S2.3 ruling and the §4.7 pixel-diff gate is the safety net. Flagging it because "rewriting a shipped art asset" is normally a human checkpoint.

**F3.** `GearSO._description` (authored flavour text, e.g. *"A small step up in lighting consistency."*) is **not surfaced** — the row has two text lines and `EffectText` earns both of them. Either delete the field in a later cleanup or add a third line at `--font-caption`; a one-line decision, not worth a round trip now.

**F4.** `RoomArtLibrarySO._propRingLight` becomes unread once the ringlight is a gear slot (the *same sprite* is then referenced from `GearLine_ringlight._stockPropSprite`). Field intentionally left in place — removing it is a serialized-data change for zero gain.

**F5.** The Home sheet header row is a real (small) layout change to a screen that passed a human screenshot gate. It adds ~132 px of header height, which pushes the feed's first row down by that much. Expected to be invisible (the feed scrolls), but it is a deviation from the approved Home layout and should be eyeballed in the step-9 screenshots.

**The one question I'd put to the human:** the shop entry button is **text-only ("SHOP")** because the kit has no cart/bag/shop glyph and this phase adds no art. Accept, or is a 9th 16×16 icon worth a sprite-artist round?

---

**Relevant absolute paths**

New files: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/UI/ShopScreen.uxml`, `.../UI/ShopScreen.uss`, `.../Scripts/Presentation/Views/ShopScreenView.cs`, `.../Scripts/Presentation/Views/ShopMotion.cs`, `.../Scripts/Presentation/ViewModels/ShopViewModel.cs`, `.../Scripts/Presentation/Flow/ShopFlowState.cs`, `.../Scripts/Presentation/Room/RoomPropSelection.cs`, `.../Assets/_Game/Tests/ShopViewModelTests.cs`, `.../Tests/RoomPropSelectionTests.cs`, `.../Tests/ShopMotionTests.cs`

Modified: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Data/GearSO.cs`, `.../Data/GearLineSO.cs`, `.../Presentation/GameBootstrap.cs`, `.../Presentation/UIRootController.cs`, `.../Presentation/Room/RoomDioramaView.cs`, `.../Presentation/Views/ScreenKind.cs`, `.../Presentation/Views/HomeScreenView.cs`, `.../Assets/_Game/UI/HomeScreen.uxml`, `.../UI/HomeScreen.uss`, plus the 12 assets in `.../Assets/_Game/Data/Gear/`

New/changed art: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Art/Pixel/Props/` (9 new + `spr_prop_desk.png` overwritten + `_retired/spr_prop_desk_bakedpc.png`), `.../Art/Pixel/UI/icon_gear_*.png` (8 new)

Source art staged at: `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/money-gear/{props,icons,composites}/`
