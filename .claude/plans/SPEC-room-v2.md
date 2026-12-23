# SPEC: Room v2 — panoramic canvas, prop slots, free-follow camera

**Plan:** PLAN-room-hud-v2 Phase 2 (as amended 2026-08-25). **Executor:** unity-implementer.
**Art contract:** `.claude/plans/review/room-hud-v2/mockups-r3/` (`shell_final.png`, `props/` ×27,
`anchors.json`, `scale_contract.md`, `placement_study.md`). anchors.json is the slot source of truth;
every deviation from it in this spec is listed in §FLAGS with a reason.
**Scope fence:** HUD/banner/energy-pip work = Phase 3. Creation/shop screens = Phase 4. Night-window
swap + sleep nudge + bed shake = Phase 5.2. This spec touches none of them (§10 lists the seams).

> **Orchestrator note (2026-08-25):** all 12 FLAGS ruled ADOPT/ACCEPT as recommended — see
> `review/room-hud-v2/GATE-P2-SPEC-VERDICT.md`. Known cosmetic defect: §9.1's "~26 new tests"
> headline disagrees with the enumerated list (29 tests). THE ENUMERATED LIST IS AUTHORITATIVE
> (530 + 29 = 559 expected, but the gate criterion is "all enumerated tests present and green,
> full suite green", not the headline number).

## Feature: Room v2

### Goal
The room becomes a 2.5-screen-wide panoramic apartment the player's creator actually lives in: she
walks from the daybed on the far left, past the ladder shelf and her filming stage, to the desk on
the far right, and the view slides with her. Every piece of gear she buys appears at its own place on
that panorama at the right size, in front of and behind the right things, and the milestone plaques
fill the wall above the desk as she grows. Nothing stacks wrongly, nothing clips, and tapping the bed
still puts her to sleep — at any camera position where the bed is actually on screen.

---

## 1. Touched systems (investigated, not assumed)

| File | Today | Phase 2 |
|---|---|---|
| `Assets/_Game/Scripts/Presentation/Room/RoomDioramaView.cs` | Builds the whole diorama as a **UI Toolkit** subtree inserted at panel-root index 0; static `AddStaticSprite(name, sprite, ax, ay)` calls in hardcoded paint order; gear slots from `GearCatalogSO`; milestone slots from `MilestoneCatalogSO`; `#bed-hit` child; FX pool; drives Flipbooks off `AmbientStateMachine`. | **Rewritten internals, identical public API.** Builds from `RoomLayoutSO`; owns the camera. |
| `Assets/_Game/Scripts/Presentation/Room/RoomAnchors.cs` | `RoomW=258 / RoomH=559`, top-left `ToPercent`, `DioramaTop` feet-fraction. Carries the known stale-unit bug (ui-layout-v2 F4: `StandingContentHeightPx=196` vs the art's real bbox height). | **Left untouched** (F5). Superseded by `RoomV2Metrics`; becomes dead code with its 7 tests still green. |
| `Assets/_Game/Scripts/Presentation/Room/RoomPropSelection.cs` | Pure tier→sprite-id clamp, tested. | **Kept, reused verbatim** by the new slot resolver. |
| `Assets/_Game/Scripts/Presentation/Character/AmbientStateMachine.cs` | Waypoints injected via ctor (`IReadOnlyList<float>`), unit-agnostic; walk 90 px/s; `BeginSleepSequence` hardcodes **waypoint index 0 = bed**. | **ZERO code changes.** Only the injected waypoint array changes (v1 `{72,112,152}` → v2 from `RoomLayoutSO`). |
| `Assets/_Game/Scripts/Presentation/UIRootController.cs` | `_art` serialized `RoomArtLibrarySO`; `HomeWaypointCentreX` const at :333; constructs the diorama at :342-344; calls `SetGearTier`/`SetMilestoneDecor`/`PlayGearSwapFx`/`PlayMilestoneDecorFx`/`PlayBedSparkleFx`/`SetVisible`/`Tick`. | **+1 serialized field** `_roomLayout` (RoomLayoutSO), `HomeWaypointCentreX` const **deleted** (waypoints read from the layout SO), diorama ctor gains the layout arg. Every other call site unchanged. |
| `Assets/_Game/Scripts/Data/GearLineSO.cs` / `GearSO.cs` / `MilestoneSO.cs` | Carry room anchors in 258-space (`_stockPropAnchorRoomPx`, `_roomPropAnchorRoomPx`, `_decorAnchorRoomPx`) + paint order. | **No field removals** (F6). Anchor/paint-order fields go unread; tooltips updated to say "superseded by PropSlotSO". Sprite refs stay live and are the tier-sprite source. |
| `Assets/_Game/Scripts/Data/RoomArtLibrarySO.cs` | Room bg + 7 prop sprites + character anims + FX. | **No field removals** (F6). `_roomBg`, `_roomFloorExt` and the 7 `Prop*` fields go unread; character anims + FX stay the live source. |
| `Assets/_Game/Scripts/Editor/PixelArtImportPostprocessor.cs` | Guards everything under `Assets/_Game/Art/Pixel/` + `Art/UIPixel/`. | **No change** — new props land inside the guarded root automatically. |
| Scene (`UIRootController` component) | `_art` wired. | `_roomLayout` must be wired (manual/MCP step, listed in §9). |

**Not touched:** `NavPolicy` (room visibility rules unchanged), `SleepFlowState`, `Flipbook`,
`FxSpritePool`, `SafeAreaMetrics`, every screen view, all Core/Data simulation code, save schema
(**still v5 — this phase adds no persisted state**).

---

## 2. Coordinate system & the camera

### 2.1 Spaces
- **Native canvas:** 645 × 560 px, origin top-left. All slot anchors and waypoints live here.
- **Anchor semantics (from anchors.json):** `pos = (x = prop base CENTRE-x, y = prop bottom edge)`.
  This is the single biggest win over v1's top-left anchors: **one anchor serves every gear tier**,
  because a taller/wider tier grows up and sideways from the same floor contact point.
- **Viewport:** 258 native px wide (= panel width), full panel height. Camera pans **x only**,
  `camX ∈ [0, 387]` (`645 − 258`). No vertical pan, ever.
- **Device:** `s = panelWidth / 258`. Reference device 1290×2796 → `s = 5` exactly (single 5× NN,
  as the art contract requires).

### 2.2 `RoomV2Metrics` — pure static, `Game.Presentation.Room`
**Assembly ruling (explicit):** this math does **not** go in `Game.Core`. Core is the engine-agnostic
*simulation*; camera framing is a presentation concern and Core must not learn about viewports. The
project already has the precedent for pure, EditMode-tested presentation math: `SafeAreaMetrics`,
`NavPolicy`, `RoomAnchors`, `RoomPropSelection`. `RoomV2Metrics`/`RoomCameraMath` follow it — plain
static classes in `Game.Presentation.Room` with **no `UnityEngine` types in any signature**, so
`Game.Tests` (which already references Game.Presentation) tests them with zero new asmdef work.

```csharp
public readonly struct RoomRectPercent { float LeftPercent, TopPercent, WidthPercent, HeightPercent; }

public static class RoomV2Metrics
{
    public const int   CanvasW = 645;
    public const int   CanvasH = 560;
    public const int   ViewportW = 258;
    public const float CamMinX = 0f;
    public const float CamMaxX = CanvasW - ViewportW;      // 387
    public const float CharacterFloorY = 470f;             // standing feet row (F11)
    public const float FrontReserveTopY = 475f;            // Phase-3 seam (§10)
    public const float FloorFraction = 0.839f;             // feet row as fraction of panel height
    public const int   CharCanvasSize = 204;               // every character anim canvas
    public const int   CharContentCentreX = 102;           // idle bbox centre (66..139)
    public const int   CharContentBottomY = 197;           // idle bbox bottom row (verify at import)

    public static float Scale(float panelWidth);                                   // panelWidth / 258
    public static float DioramaWidthPx(float panelWidth);                          // 645 * s
    public static float DioramaHeightPx(float panelWidth);                         // 560 * s
    public static float DioramaTopPx(float panelWidth, float panelHeight);
    public static float TranslateXPx(float camNativeX, float panelWidth);          // rounded, ≤ 0
    public static RoomRectPercent ToPercent(float centreX, float baseY, float w, float h);
    public static RoomRectPercent ToPercentTopLeft(float left, float top, float w, float h);
    public static float NativeXToPanelX(float nativeX, float camNativeX, float panelWidth);
    public static float NativeYToPanelY(float nativeY, float panelWidth, float panelHeight);
}
```

**Formulas**
```
Scale(pw)                = pw / 258
ToPercent(cx, by, w, h)  = ( (cx - w/2)/645*100, (by - h)/560*100, w/645*100, h/560*100 )
DioramaTopPx(pw, ph)     s = pw/258
                         raw = 0.839*ph - 470*s
                         lo  = ph - 560*s        (bottom-aligned: never a gap under the floor)
                         hi  = 0                 (never a gap above the ceiling)
                         return clamp(raw, lo, hi)          // lo ≤ hi always for ph ≤ 560*s
TranslateXPx(camX, pw)   = -round(camX * Scale(pw))         // whole device px → no sub-pixel shimmer
NativeXToPanelX(nx,c,pw) = (nx - c) * Scale(pw)
NativeYToPanelY(ny,pw,ph)= DioramaTopPx(pw,ph) + ny * Scale(pw)
```

**Worked examples — `ToPercent` (write these tests first)**

| slot | anchor (cx, by) | sprite w×h | Left% | Top% | Width% | Height% |
|---|---|---|---|---|---|---|
| `desk_slot` | (486, 470) | 115×100 | (486−57.5)/645 = **66.4341** | (470−100)/560 = **66.0714** | **17.8295** | **17.8571** |
| `bed_slot` | (118, 435) | 195×80 | 20.5/645 = **3.1783** | 355/560 = **63.3929** | **30.2326** | **14.2857** |
| `pc_slot` @ t2 | (483, 377) | 68×44 | 449/645 = **69.6124** | 333/560 = **59.4643** | **10.5426** | **7.8571** |
| `pc_slot` @ t0 | (483, 377) | 30×22 | 468/645 = **72.5581** | 355/560 = **63.3929** | **4.6512** | **3.9286** |

(Tolerance 0.001. Note pc_t0 and pc_t2 share one anchor and both sit flush on the desk top row — the
center-bottom win, stated as a test.)

**Worked examples — `DioramaTopPx`**

| panel | s | raw | lo | result | feet row on screen |
|---|---|---|---|---|---|
| 1290×2796 (19.5:9, reference) | 5 | 0.839·2796 − 2350 = **−4.156** | 2796−2800 = −4 | **−4.000** (raw < lo) | −4 + 2350 = 2346 px = 83.9% |
| 1290×2293 (16:9) | 5 | 1923.827 − 2350 = **−426.173** | −507 | **−426.173** | 1923.8 = 83.9% |
| 1536×2048 (4:3) | 5.953488 | 1718.272 − 2798.139 = **−1079.867** | −1285.953 | **−1079.867** | 1718.3 = 83.9% |

The floor line therefore sits at a constant 83.9% of panel height on every aspect, and there is never
a gap above or below the room (the clamp forbids both). 16:9 and shorter crop the top of the wall —
accepted (F10).

### 2.3 `RoomCameraMath` — pure static, same home
```csharp
public static class RoomCameraMath
{
    public const float DeadzoneHalfWidth = 36f;   // native px either side of viewport centre
    public const float TauSeconds        = 0.25f; // exponential follow time constant
    public const float SnapThreshold     = 40f;   // focus jump larger than this ⇒ teleport ⇒ snap

    public static float Clamp(float camX);                        // → [0, 387]
    public static float Snap(float focusNativeX);                 // Clamp(focus − 129)
    public static float DesiredCam(float focusNativeX, float camX);
    public static float Follow(float camX, float focusNativeX, float dtSeconds);
}
```
```
half = 258/2 = 129
DesiredCam(focus, cam):
    view = focus - cam                                  // character's x inside the viewport
    if      view < half - 36  → d = focus - (half - 36) // = focus - 93
    else if view > half + 36  → d = focus - (half + 36) // = focus - 165
    else                      → d = cam                 // deadzone: camera holds still
    return Clamp(d)
Follow(cam, focus, dt):
    d = DesiredCam(focus, cam)
    k = 1 - exp(-dt / 0.25)                             // frame-rate independent, never overshoots
    return Clamp(cam + (d - cam) * k)
```

**Why deadzone + exponential, not hard-lock (cozy-feel justification).** A hard lock pins the
character dead-centre and slides the whole room under her at 90 px/s — a treadmill read, and in pixel
art the constant sub-pixel motion of a 645-wide background is the most fatiguing thing on screen. A
72 px deadzone means the two short ambient hops (bed↔mid_left, mid_left↔stage) **move the camera not
at all** — the room simply sits still while she pootles about, which is the whole cozy point — and
only the long bed↔desk trek pans. Exponential smoothing (no spring) gives a soft start/stop with zero
overshoot; a spring's overshoot on a tiled parquet floor reads as a wobble. Steady-state lag at
90 px/s is `90 × 0.25 = 22.5` px, putting her centre at viewport x ≈ 187 and her right edge at ≈ 224
of 258 — comfortably inside frame during the fastest motion the game can produce.

**Worked examples — Snap**

| character native x | `focus − 129` | Clamp | resulting view window | character at viewport x |
|---|---|---|---|---|
| 100 | −29 | **0** | 0…258 | 100 |
| 322 | 193 | **193** | 193…451 | 129 (centred) |
| 545 | 416 | **387** | 387…645 | 158 |

**Worked examples — DesiredCam (deadzone)**

| cam | focus | view | branch | desired |
|---|---|---|---|---|
| 0 | 118 | 118 | 93 ≤ 118 ≤ 165 → hold | **0** |
| 0 | 210 | 210 | > 165 → focus−165 | **45** |
| 45 | 285 | 240 | > 165 → focus−165 | **120** |
| 200 | 250 | 50 | < 93 → focus−93 | **157** |
| 0 | 50 | 50 | < 93 → focus−93 = −43 | **0** (clamped) |
| 341 | 470 | 129 | hold | **341** |

**Worked example — Follow, walking stage→desk (285→470 at 90 px/s, dt = 0.1 s)**
`k = 1 − e^(−0.4) = 0.329680`

| step | t | focus | cam before | desired | cam after |
|---|---|---|---|---|---|
| 1 | 0.1 | 294 | 120.000 | 129.000 | 120 + 9·0.329680 = **122.967** |
| 2 | 0.2 | 303 | 122.967 | 138.000 | 122.967 + 15.033·0.32968 = **127.923** |
| 3 | 0.3 | 312 | 127.923 | 147.000 | 127.923 + 19.077·0.32968 = **134.213** |
| … | 2.06 | 470 | → | 305 | converges to **305**, then holds (view 305…563) |

(Note the resting camera after a *walk* into the desk is 305, not the 341 of a Snap — the deadzone
leaves her 165 px into the viewport. Both frames keep the whole desk group visible: desk 428–543 ⊆
305…563 ✓, chair 434–506 ✓, plaques 440–536 ✓.)

**Snap-vs-follow rule (no extra caller API):** `RoomDioramaView` compares this frame's focus x with
last frame's; `|Δ| > 40` ⇒ teleport (state change to Sitting/Sleeping, Home re-entry, room re-shown
after `SetVisible(false)`) ⇒ `Snap`. Otherwise `Follow`.

**Camera focus source, per ambient state**
| state | focus native x |
|---|---|
| Idle / Walk / Selfie / Thinking / Celebrate | `_ambient.CharacterCentreX` (live) |
| Sitting | `char_desk` anchor x = **470** |
| Sleeping | `char_bed` anchor x = **110** (see §6) |

---

## 3. HAZARD: screen-space UI over a panning world — resolved by construction

**Finding that changes the whole hazard analysis:** the room is **not** sprite renderers. It is a UI
Toolkit subtree (`diorama-wrapper` → `diorama` → prop/character/FX elements) inserted at panel-root
index 0 by `RoomDioramaView`'s own constructor, and `#bed-hit` is a **child of `diorama`**
(`RoomDioramaView.cs:156-160`). There is no world/screen split to keep in sync: panning the `diorama`
element moves the bed hit-rect with it, automatically and exactly. No world-space picking, no
per-frame projection of UI onto world anchors, no new tap layer.

**Therefore the design is: pan the container, change nothing about picking.**

1. **Pan via `transform`, not layout.** `_diorama.style.translate = new Translate(TranslateXPx(camX, panelW), 0)`.
   Rationale: `style.left` re-runs layout for ~40 children every frame; `translate` is a transform-only
   change. UI Toolkit's `panel.Pick` walks `worldTransform`, so hit-testing follows the translate —
   this is the property the real-click audit must falsify, not assume.
2. **`_diorama.style.width` becomes `645 * s` px** (today `100%`) and `height = 560 * s`; children keep
   percent rects, now percent-of-645×560.
3. **`overflow: hidden` on `diorama-wrapper`** (new, one line). Belt-and-braces: no prop rendered or
   picked outside the panel rect, ever.
4. **Off-viewport interaction rule (explicit):** room-anchored interactives are live **only while
   actually on screen**. `#bed-hit` is the only one. When the camera is at the desk the bed is off
   the left edge, its rect is outside the panel, and it is unpickable — which is correct, and the
   player still has the always-available REST CTA on the nav (`Shell.RestClicked`,
   `UIRootController.cs:442`, same handler `OnRestOrBedClicked`). **No new UI is needed and none is
   added.** Nothing else in the room is interactive.
5. **Nothing screen-space is added, moved or re-parented.** HUD (`#hud-root`), nav (`#shell-root`,
   already `picking-mode="Ignore"` after the ui-layout-v2 P2e fix), sleep-wake catcher, cards and
   toasts all stay exactly where they are, in root space, unaffected by the pan.
6. **`pickingMode` inventory (unchanged, restated so the implementer does not "tidy" it):**
   `diorama-wrapper` = Ignore, `diorama` = Ignore, every prop/char/FX element = Ignore,
   `#bed-hit` = **Position** (the single pickable child; Ignore on an ancestor does not block a
   pickable descendant — verified in ui-layout-v2 P2e).

This is the project's 6th encounter with the tap-swallow bug class, so §9's real-click audit treats
the bed as **guilty until proven innocent at three camera offsets**, including one where it must
*fail* to fire.

---

## 4. Data — new ScriptableObjects

Menu path prefix `Influence/Room/…`, matching the existing `Influence/…` convention.

### 4.1 `RoomSlotKind` (enum, Game.Data)
`Static` · `Gear` · `MilestoneDecor`

### 4.2 `TierPlacement` (serializable struct, Game.Data)
| field | type | note |
|---|---|---|
| `_tier` | int (≥1) | gear tier this override applies to |
| `_anchorNativePx` | Vector2Int | centre-bottom, 645×560 space |
| `_sortOrder` | int | overrides the slot's own sort for this tier |

Only `phone_slot` uses it today (t1 lives on the desk, t2 on the floor).

### 4.3 `PropSlotSO` (Game.Data)
| field | type | example (`desk_slot`) | note |
|---|---|---|---|
| `_id` | string | `desk_slot` | snake_case, **must match an anchors.json key** |
| `_kind` | RoomSlotKind | `Static` | |
| `_anchorNativePx` | Vector2Int | `(486, 470)` | centre-bottom |
| `_sortOrder` | int | `55` | §5 table; unique within the layout |
| `_staticSprite` | Sprite | `spr_prop_desk` | `Static` only |
| `_gearLineId` | string | — | `Gear` only; matches `GearLineSO._id` |
| `_milestoneId` | string | — | `MilestoneDecor` only; matches `MilestoneSO._id` |
| `_visibleFromStart` | bool | `true` | Static = true; Gear/Decor = false (driven by services) |
| `_tierPlacements` | List<TierPlacement> | empty | per-tier anchor/sort overrides |
| `_tileXNativePx` | int[] | empty | non-empty ⇒ repeat the sprite at these centre-x values (garland only: `{80,240,400,560,645}`) |

`OnValidate`: id non-empty; kind-appropriate reference non-null (Static ⇒ `_staticSprite`,
Gear ⇒ `_gearLineId`, Decor ⇒ `_milestoneId`); anchor inside `[0,645]×[0,560]`; tier overrides have
distinct tiers ≥ 1. Errors via `Debug.LogError(..., this)` — the `GearSO.OnValidate` precedent.

### 4.4 `RoomLayoutSO` (Game.Data)
| field | type | value |
|---|---|---|
| `_canvasNativeWidth` / `_canvasNativeHeight` | int | 645 / 560 |
| `_shellSprite` | Sprite | `spr_room_shell` |
| `_slots` | List<PropSlotSO> | 22 assets (§4.5) |
| `_waypointsNativeX` | float[] | `{118, 210, 285, 470}` |
| `_characterFloorNativeY` | float | 470 |
| `_charDeskAnchorNativePx` | Vector2 | `(470, 450)` |
| `_charBedAnchorNativePx` | Vector2 | `(110, 412)` ← **measured value substituted at §6 step 2** |

`OnValidate`: slot ids unique; `_sortOrder` strictly ascending in list order (the list *is* the paint
order — same "insertion order == paint order" contract `BuildGearSlots` already relies on); waypoint
0 == the `bed_slot` anchor x (because `AmbientStateMachine.BeginSleepSequence` hardcodes index 0);
waypoints ascending and within `[37, 608]` (canvas minus the character's 37 px half-width).

### 4.5 Slot table (the authored assets — this *is* the room)

| # | slot id | kind | anchor (cx, by) | sort | sprite source | visible from start |
|---|---|---|---|---|---|---|
| 1 | `garland_rail` | Static | (0, 65)† | 5 | `spr_decor_garland`, tiles `{80,240,400,560,645}` | ✔ |
| 2 | `decor_5` | Static | (24, 212) | 8 | `spr_decor_frame_1` | ✔ (F4) |
| 3 | `decor_6` | Static | (204, 208) | 8 | `spr_decor_frame_2` | ✔ (F4) |
| 4 | `decor_7` | Static | (340, 200) | 8 | `spr_decor_frame_3` | ✔ (F4) |
| 5 | `decor_1` | MilestoneDecor | (440, 170) | 10 | `ms_1k.DecorSprite` | ✘ |
| 6 | `decor_2` | MilestoneDecor | (472, 170) | 10 | `ms_10k.DecorSprite` | ✘ |
| 7 | `decor_3` | MilestoneDecor | (504, 170) | 10 | `ms_100k.DecorSprite` | ✘ |
| 8 | `decor_4` | MilestoneDecor | (536, 170) | 10 | `ms_1m.DecorSprite` | ✘ |
| 9 | `rug_slot` | Static | (370, 488) | 15 | `spr_prop_rug` | ✔ |
| 10 | `bed_slot` | Static | (118, 435) | 20 | `spr_prop_bed` | ✔ |
| 11 | *(char-sleeping element)* | — | (110, 412) | 21 | `RoomArtLibrary.Sleeping` | state-driven |
| 12 | `bed_front_slot` | Static | (118, 435) | 22 | `spr_prop_bed_front` (new, §7) | ✔ |
| 13 | `chair_slot` | Static | (470, 440) | 30 | `spr_prop_chair` | ✔ |
| 14 | `shelf_slot` | Static | (262, 442) | 32 | `spr_prop_shelf` | ✔ |
| 15 | *(char-sitting element)* | — | (470, 450) | 45 | `RoomArtLibrary.CharSitting` | state-driven |
| 16 | `plant_slot` | Static | **(566, 452)** | 47 | `spr_prop_plant` | ✔ (F2: anchors.json says 586) |
| 17 | `phone_slot` | Gear | (332, 468) | 48 | GearLine `phone` | ✘ |
| 18 | `ringlight_slot` | Gear | (390, 470) | 49 | GearLine `ringlight` | ✘ (F3) |
| 19 | *(char-standing element)* | — | live x, base 470 | 50 | anim frames | state-driven |
| 20 | `desk_slot` | Static | (486, 470) | 55 | `spr_prop_desk` | ✔ |
| 21 | `pc_slot` | Gear | (483, 377) | 60 | GearLine `pc` (stock `pc_t0`) | ✔ (stock) |
| 22 | `mic_slot` | Gear | (540, 377) | 62 | GearLine `mic` | ✘ |
| — | *(fx-layer)* | — | — | 70 | pooled | always |

† `garland_rail`: the tiled sprite is 160×22 laid top-left along the rail; author this one slot with
`ToPercentTopLeft` semantics (anchor = top-left, y = 65) and flag it in the slot's tooltip — it is the
only anchor in the room that is not centre-bottom, exactly as anchors.json has it.

**`phone_slot` tier overrides:** `{tier 1 → anchor (438, 377), sort 61}` (desk tripod, painted after
the desk, clear of `pc_t2`'s 449–517 span), `{tier 2 → anchor (332, 468), sort 48}` (floor tripod).
The t1 desk position is derived, not in anchors.json — **F7**.

### 4.6 Gear/decor drive (existing services, no new events)
- Purchase: `UIRootController.cs:1321-1322` already calls `_diorama.SetGearTier(def.LineId, Facade.Gear.OwnedTier(def.LineId))`
  then `PlayGearSwapFx(def.LineId)` — **unchanged**. Load: the `EnterGameplay` loop at :304-308 —
  **unchanged**.
- Milestone claim: `:920-921` `SetMilestoneDecor(def.Id, true)` + `PlayMilestoneDecorFx(def.Id)`;
  load loop at :313-319 — **unchanged**.
- Empty-slot behaviour (baseline new game): bed, bed_front, shelf, chair, desk, rug, plant, garland,
  frames 1–3 **visible**; `pc_slot` shows **`pc_t0`** (`GearLine_pc._stockPropSprite`, existing data);
  `mic_slot`, `phone_slot`, `ringlight_slot` **hidden** (`display:None`, exactly as `SetGearTier`
  already does when the resolved sprite is null); plaques hidden until claimed.
- **`GearLine_ringlight._stockPropSprite` → cleared** (was `spr_prop_ringlight`): v2 has no stock
  ringlight art and the mic/phone precedent is "nothing until you buy tier 1" — **F3**.

### 4.7 `RoomSlotPlacement` — pure resolver, `Game.Presentation.Room`
```csharp
public readonly struct TierPlacementData { int Tier; float AnchorX, AnchorY; int SortOrder; }
public readonly struct SlotPlacement     { bool Visible; int TierIndex; float AnchorX, AnchorY; int SortOrder; }

public static class RoomSlotPlacement
{
    // ownedTier 0 = stock. tierCount = GearLineSO.Tiers.Count. hasStock = stock sprite present.
    public static SlotPlacement Resolve(int ownedTier, int tierCount, bool hasStock,
                                        float slotAnchorX, float slotAnchorY, int slotSortOrder,
                                        IReadOnlyList<TierPlacementData> overrides);
}
```
Contract (mirrors and reuses the already-tested `RoomPropSelection.SpriteIdForTier` clamp):
`ownedTier ≤ 0` ⇒ `TierIndex = -1`, `Visible = hasStock`; else `TierIndex = min(ownedTier, tierCount) − 1`;
anchor/sort = the matching override if one exists for the *effective* tier, else the slot's own.

---

## 5. Sorting — explicit sort layers for a frontal projection

**Rule the whole table derives from:** in this projection an object's depth is its **base row**
(anchor y). Larger base y = nearer the viewer = painted later. Ties are broken by explicit authoring
and are all listed below. The rug is the one exception: a flat floor decal, forced to the back of the
physical objects regardless of its 488 base.

Paint order **is** child order in the `diorama` element (the existing contract). The character
elements sit at fixed child indices — **nothing is re-ordered at runtime**, which is what makes the
scheme provable and free.

| sort | element | base y | in front of | behind |
|---|---|---|---|---|
| 0 | shell | — | — | everything |
| 5 | garland ×5 | wall | shell | all |
| 8 | frames 1–3 | wall | shell | all physical |
| 10 | plaques 1–4 | wall | shell | all physical |
| 15 | rug (decal) | *flat* | shell/wall decor | **every physical object** |
| 20 | bed | 435 | rug | — |
| 21 | char-sleeping | 435 | bed | bed_front |
| 22 | bed_front | 435 | sleeping char | — |
| 30 | chair | 440 | rug | sitting char |
| 32 | shelf | 442 | rug | standing char |
| 45 | char-sitting | 450 | chair | desk, plant |
| 47 | plant | 452 | sitting char | standing char |
| 48 | phone tripod (t2) | 468 | plant | standing char |
| 49 | ringlight | 470* | phone | standing char |
| 50 | **char-standing** | 470 | shelf, plant, phone, ringlight, chair | desk, desk gear |
| 55 | desk | 470* | standing char | desk gear |
| 60 | pc | on desk | desk | mic |
| 61 | phone t1 / desk decor | on desk | desk | mic |
| 62 | mic | on desk | pc | fx |
| 70 | fx-layer | — | all | — |

**Desk-group proof (the specific bug the plan names).** Seated: `chair 30 < char-sitting 45 < desk 55 < pc 60 < mic 62`.
Reading outward from the character: the chair is behind her back ✓ (anchors.json: "draw before
character"), the desk hides her lap and legs ✓ ("draw after character"), the monitor and mic stand on
the desk top ✓, and the mic paints over the pc so a `mic_t2` boom can cross a monitor corner ✓ (v1's
rule, preserved). Standing at the desk waypoint (x=470, body span 433–507 inside the desk's 428–543):
`chair 30 < char-standing 50 < desk 55` — chair behind her, desk in front, so her legs are hidden and
her head/torso rise above the desk top (desk top row y=370, her head top y=279) — "standing at her
desk", not "standing inside her desk". No stack in the group is ambiguous, because no two elements in
it share a sort value.

**Tie rulings (\*).** `ringlight (470)`, `desk (470)` and `char-standing (470)` share a base row.
- `ringlight` → **behind** the walking character (sort 49). This **deviates from anchors.json's paint
  order** (F1). Justification: (a) in the approved mockup the ringlight's 357–423 span has **zero**
  x-overlap with either character pose (sitting body ≈ 430–510; the mockup's order there is
  unobservable, so nothing approved is contradicted); (b) with the ringlight in front, every
  stage→desk walk buries a 191 px character behind a 150 px lamp for ~0.7 s, which is precisely the
  "stacking" read the phase exists to kill.
- `desk` → **in front** of the standing character (sort 55), as argued above; she only ever enters the
  desk span at the rightmost waypoint, where "behind the desk" is the intended pose.

**Rug proof:** rug 15 < bed 20 … < mic 62, so the flat jute ellipse never occludes a leg, a tripod
foot, or a ring-light stand, despite its base row being the lowest number in the room.

---

## 6. Waypoints & character placement

`RoomLayoutSO._waypointsNativeX = {118, 210, 285, 470}` — injected into the existing
`AmbientStateMachine` ctor, replacing `UIRootController.HomeWaypointCentreX`. Walk speed
(90 px/s), dwell (6–12 s) and the transition table are **not** changed.

| idx | name | native x | why here | camera on arrival (Snap) |
|---|---|---|---|---|
| 0 | `bed` | 118 | bed centre; **index 0 is load-bearing** — `BeginSleepSequence` walks to index 0 | 0 → view 0…258 (bed 21–216 fully framed) |
| 1 | `mid_left` | 210 | open floor at the bed/shelf junction; body 173–247 crosses only the shelf, which she paints in front of | 81 → view 81…339 |
| 2 | `stage` | 285 | filming/idle stage, left of the tripod: body 248–322 clears the ringlight (357) entirely and overlaps the tripod by 16 px, in front of it | 156 → view 156…414 |
| 3 | `desk` | 470 | in front of the chair, inside the desk span (legs behind the desk) | 341 → view 341…599 |

**Furniture-clip audit along the whole walk lane (y = 470):** every prop she can overlap has a lower
base row and a lower sort — shelf (442/32), plant (452/47), phone (468/48), ringlight (470/49) — so
she passes *in front of* all of them, and no walk segment ever puts her body behind an object taller
than her. The single "behind" transit is the last 79 px into the desk waypoint, where the desk covers
her below the waist by design. **No path crosses the bed** (she stops at its centre) and none crosses
the window x-span at wall height.

**Camera coverage check against the visibility mandate** (view windows above):
bed 21–216 ⊆ 0…258 ✓ · shelf 212–294 ⊆ 81…339 ✓ · rug 309–441 spans two positions (⊆ 156…414 left
half, ⊆ 341…599 right half; the flat rug is the one slot legible only across two positions, unchanged
from the approved study) · phone 306–354 ⊆ 156…414 ✓ · ringlight 357–423 ⊆ 341…599 ✓ · desk 428–543 ✓ ·
chair 434–506 ✓ · plaques 440–536 ✓ · plant **537–595 ⊆ 341…599 ✓ only after F2's 586→566 anchor
move** (at 586 it is 557–615 and loses 16 px at every reachable camera position).

**Character canvas placement (all poses).** Every animation canvas is 204×204; the idle alpha bbox is
(66,6)–(139,197) per `scale_contract.md`, so:
```
canvasLeft = centreX - contentCentreX(anim)      // Idle 102, WalkL 100, WalkR 104, Selfie 101, Thinking 102, Celebrate 102
canvasTop  = baseY    - 197                      // 470 - 197 = 273 for every standing pose (zero vertical hop)
```
**Cross-check against the artist's own composite:** anchors.json puts the sitting frame's canvas at
`[368, 253]` with `char_desk = (470, 450)`. `368 + 102 = 470` ✓ and `253 + 197 = 450` ✓. The 197 and
102 constants are therefore confirmed by the delivered art, and v1's `StandingContentHeightPx = 196`
is confirmed as the stale-unit bug (ui-layout-v2 F4) — **do not carry it over**. The implementer
re-measures `spr_char_idle_01`'s alpha bbox at import and logs the measured bottom row; if it is not
197, the measured value wins and this spec's 273 is recomputed.

---

## 7. Sleeping-sprite fit — ruling and numbers

**Ruling: asset/layout-side (implementer), with one deterministic crop from sprite-artist. The
character's lying pose is NOT redrawn.**

Justification: (1) the character sprites are the project's byte-identical anchor across every
pipeline stage — `anchors.json._meta.char_hash_sha256` records it, and the whole R2/R3 art process was
built around never regenerating her; redrawing the lying pose means 3 frames plus the breathing loop
plus a fresh identity audit, for a ~19 px problem. (2) The delivered daybed already has the natural
occluder: a raised right arm with a sage throw draped over it, plus a quilt front lip — a paint-order
sandwich is the correct fix and it is literally the v1 pattern (`spr_prop_blanket_edge`, bed → sleeping
character → blanket) being restored. (3) The bed's 195 px width is load-bearing in the placement
study's 645 px frontage total; widening the mattress would push the bed's span into the shelf at 212.

**Step 1 — measure (implementer, at import).** Record and log:
`W_s` = alpha-bbox width of `spr_char_sleeping_01`; `cx_s`, `by_s` = its bbox centre-x and bottom row
inside the 204 canvas; `[mx0, mx1]` = the daybed's flat mattress span and `my` = its front-top surface
row, in bed-local px (bed sprite is 195×80 anchored centre-bottom at (118,435), so bed-local
`x → 20.5 + x`, `y → 355 + y`).

**Step 2 — place.** `char_bed` anchor = `( 20.5 + (mx0+mx1)/2 , 355 + my + sink )` with `sink = 6`
(the body's bottom rows overlap the mattress surface so she reads as *on* it, not floating).
Worked example with the mockup's stated numbers (`mx0 ≈ 10, mx1 ≈ 160, my ≈ 30`):
`x = 20.5 + 85 = 105.5 → 106`, `y = 355 + 30 + 6 = 391`. The §4.4 placeholder `(110, 412)` is a
sighting shot — **the measured value replaces it and is written into `RoomLayoutSO`**.

**Step 3 — tolerance decision rule.** `overhang = (W_s − (mx1 − mx0)) / 2` per side (stated numbers:
`(169 − 150)/2 = 9.5`).
- `overhang ≤ 8 px` → **accept as-is**, no overlay needed; limbs over a daybed edge is what a person
  on a daybed looks like.
- `8 < overhang ≤ 20 px` → **sandwich (expected path)**: shift the sprite so the head sits fully on
  the pillow end and the whole overhang lands at the foot end, then paint `bed_front_slot` (sort 22)
  over her feet. Shift = `+overhang` in x from the mattress-centred position, i.e. for 9.5:
  `char_bed.x = 106 + 9.5 → 116` (round to whole px, prefer the half that keeps the head clear of the
  pillow's left edge; log the final number).
- `overhang > 20 px` → **escalate**: this becomes a sprite-artist task (redraw the 3 lying frames at
  ≤ mattress span) and Phase 2 ships the sandwich as an interim with the defect logged. Do not
  scale the sprite — the one-pixel-density rule forbids it.

**Asset request (sprite-artist) — 1 item.**
`spr_prop_bed_front.png` — ~195×30, a **deterministic crop** of the approved `spr_prop_bed.png`'s
front band (quilt front lip across the full width + the right arm and its draped throw, everything
else alpha 0). No generation, no restyle, byte-identical source pixels; deliver with the crop rect
recorded in the notes. Purpose: the bed→character→front sandwich that hides the lying-pose foot
overhang and grounds her in the mattress. Budget: binary alpha, C1 palette (inherited), ≤ 6 KB.

---

## 8. Asset import plan (no git — archive-copy list is mandatory)

**8.0 Archive first (outside Assets, nothing deleted).** Copy to
`.claude/plans/review/room-hud-v2/archive/room-v1/`: all files under `Assets/_Game/Art/Pixel/Room/`
and `.../Props/` that will be overwritten or moved (`spr_room_bg.png`, `spr_room_floor_ext.png`,
`spr_prop_bed.png`, `spr_prop_chair.png`, `spr_prop_desk.png`, `spr_prop_plant.png`,
`spr_prop_blanket_edge.png`, `spr_prop_shelf_decor.png`, `spr_prop_ringlight.png`,
`spr_prop_ringlight_t1/t2.png`, `spr_prop_mic_t1/t2.png`, `spr_prop_phone_t1/t2.png`,
`spr_prop_pc_t0/t1/t2.png`, `spr_decor_plaque_{1k,10k,100k,1m}.png`) **with their `.meta` files**,
plus `Assets/_Game/Data/Art/RoomArtLibrary.asset` and `Assets/_Game/Data/Gear/GearLine_ringlight.asset`.

**8.1 Overwrite in place (GUID preserved ⇒ zero re-wiring)** — 17 files, all already referenced by
live SOs. Target folder unchanged, source = `mockups-r3/props/`:
`spr_prop_pc_t0/t1/t2`, `spr_prop_mic_t1/t2`, `spr_prop_ringlight_t1/t2`, `spr_prop_phone_t1/t2`
(→ `GearSO._roomPropSprite` and `GearLine_pc._stockPropSprite` keep resolving),
`spr_decor_plaque_1k/10k/100k/1m` (→ `MilestoneSO._decorSprite`), and the furniture that shares a v1
name: `spr_prop_bed`, `spr_prop_chair`, `spr_prop_desk`, `spr_prop_plant`.

**8.2 New files** → `Assets/_Game/Art/Pixel/Room/spr_room_shell.png` (645×560, from `shell_final.png`)
and `Assets/_Game/Art/Pixel/Props/`: `spr_prop_shelf`, `spr_prop_rug`, `spr_decor_garland`,
`spr_decor_frame_1..4`, `spr_decor_mug`, `spr_decor_books`, `spr_decor_succulent`, plus §7's
`spr_prop_bed_front` when it lands.

**8.3 Retire (move, do not delete)** → `Room/_retired/` and `Props/_retired/` (the
`Props/_retired/spr_prop_desk_bakedpc.png` precedent already exists; a move inside Assets preserves
GUIDs, so no reference dangles and **no destructive action needs a human gate**):
`spr_room_bg.png`, `spr_room_floor_ext.png`, `spr_prop_blanket_edge.png`, `spr_prop_shelf_decor.png`,
`spr_prop_ringlight.png`. They stay under `Art/Pixel/` so the postprocessor still governs them.

**8.4 Import settings.** `PixelArtImportPostprocessor` (`Assets/_Game/Scripts/Editor/`) already guards
everything under `Assets/_Game/Art/Pixel/` — **no code change**. It forces Sprite/Single, PPU 1,
Point, uncompressed, no mipmaps, FullRect, extrude 0, RGBA32 iOS+Android, max 2048 (the 645×560 shell
is inside that). Verification step: after import, spot-check the `.meta` of `spr_room_shell`,
`spr_prop_rug` and one overwritten file (`spr_prop_pc_t2`) for `filterMode: 0`, `spritePixelsPerUnit: 1`,
`textureCompression: 0`, and confirm the overwritten files kept their original `guid`.

**8.5 Data edits.** Clear `GearLine_ringlight._stockPropSprite` + `_stockPropSpriteId` (F3). Leave
every `*AnchorRoomPx` / `_roomPaintOrder` field alone; only their tooltips change (F6).

---

## 9. Tests + evidence

**Baseline discipline:** 530/530 today. All work below is **additive** — **zero edits to existing
test files**. If the implementer finds an existing test that must change, that is a spec defect:
stop and escalate rather than editing it.

### 9.1 New EditMode tests (the enumerated list below is authoritative; 29 tests → expect 559 total)
`RoomV2MetricsTests` (9)
1. `Scale_ReferenceDevice_IsFive` — `Scale(1290) == 5`.
2–5. `ToPercent_{Desk,Bed,PcTier2,PcTier0}_MatchesWorkedExample` — the §2.2 table, tol 0.001.
6. `ToPercent_SharedAnchorAcrossTiers_KeepsBaseRow` — pc t0 and t2 both give `Top% + Height% == 67.3214` (base row 377).
7–9. `DioramaTopPx_{Reference,SixteenNine,FourThree}` — −4.000 / −426.173 / −1079.867, tol 0.05.

`RoomCameraMathTests` (11)
10. `Clamp_BelowZero_IsZero` (−50 → 0) · 11. `Clamp_AboveMax_Is387` (500 → 387).
12–14. `Snap_{100,322,545}` → 0 / 193 / 387.
15. `DesiredCam_InsideDeadzone_HoldsCamera` (cam 0, focus 118 → 0).
16. `DesiredCam_PastRightEdge_PushesRight` (cam 0, focus 210 → 45).
17. `DesiredCam_PastLeftEdge_PushesLeft` (cam 200, focus 250 → 157).
18. `Follow_ThreeSteps_MatchWorkedExample` — 122.967 / 127.923 / 134.213, tol 0.01.
19. `Follow_LargeDt_NeverOvershoots` — dt 2 s from cam 0, focus 470 → ≤ desired, ≥ cam, within [0,387].
20. `TranslateXPx_IsWholeDevicePixels` — `TranslateXPx(193.4f, 1290) == -967`.

`RoomSlotPlacementTests` (5)
21. `Tier0_NoStock_Hidden` (mic) · 22. `Tier0_WithStock_VisibleStockIndexMinusOne` (pc).
23. `TierAboveMax_ClampsToLastTier` (ownedTier 5, tierCount 2 → index 1).
24. `TierOverride_AppliesAnchorAndSort` (phone t1 → 438/377/61; t2 → 332/468/48).
25. `NoOverride_UsesSlotAnchorAndSort` (ringlight t2 → 390/470/49).

`RoomSortOrderTests` (2, over the canonical `RoomSortOrders` constants)
26. `DeskGroup_IsStrictlyOrdered` — `chair < charSitting < desk < pc < phoneT1Desk < mic`, and
    `phone < charStanding`, `ringlight < charStanding`, `charStanding < desk`.
27. `Rug_IsBehindEveryPhysicalProp` — `rug < min(bed, chair, shelf, plant, phone, ringlight, desk, charStanding, charSitting)`.

`RoomWaypointTests` (2, over `RoomLayoutSO`'s authored array mirrored as test constants)
28. `Waypoints_AreAscendingAndInsideCanvas` — all in [37, 608], strictly ascending.
29. `EveryWaypoint_FramesCharacterFully` — for each wp, `Snap(wp)` gives a window containing
    `[wp−37, wp+37]`.

### 9.2 Evidence set (gate criteria)
**Regression screenshots** (device frame 1290×2796, room-only states, no overlay cards):
`cam_bed` (camX 0, character idle at wp0) · `cam_mid` (wp1) · `cam_stage` (wp2) · `cam_desk` (wp3) ·
two mid-walk captures (one where her body overlaps the shelf, one where the desk covers her legs) ·
`sitting` (Sitting forced — proves chair→char→desk→pc→mic) · `sleeping` (proves bed→char→bed_front
and the §7 overhang result) · gear matrix: **baseline** (pc_t0 only, mic/phone/ringlight empty),
**mid** (pc_t1 + ringlight_t1), **max** (every t2) · **plaques** 0-claimed and 4-claimed.

**Real-click audit (mandatory, this is hazard §3's falsification):** every row records device
coordinates, the `panel.Pick(...)` element name, and the resulting state.
| # | camera | tap | expected |
|---|---|---|---|
| 1 | camX 0 | bed centre | Pick = `bed-hit` → Sleep |
| 2 | camX ≈ 81 (wp1) | visible right part of the bed | Pick = `bed-hit` → Sleep |
| 3 | camX ≈ 341 (wp3) | the *same device coords* as row 1 | Pick ≠ `bed-hit`, **no Sleep** |
| 4 | camX ≈ 341 | REST/[+] CTA on the nav | CTA fires (off-viewport bed still has a path to sleep) |
| 5 | camX ≈ 341 | all 5 nav tabs | 5/5 switch (panning room swallows nothing) |
| 6 | camX ≈ 341 | Shop → a gear row → Buy | purchase succeeds **and** the room slot updates on return |
| 7 | mid-walk | bed centre while the camera is moving | consistent with the bed's live on-screen rect |

**Also required:** fresh TestRunner XML (all green, from a genuine run), console clean **including Log
severity**, save file SHA byte-identical before/after (no schema change this phase), scene left
undirtied apart from the `_roomLayout` wiring, harness scripts deleted.

---

## 10. Out of scope (and the seams left for later phases)
- **Phase 3 (HUD):** no banner, chip, avatar or energy-pip work here. Seam provided:
  `RoomV2Metrics.FrontReserveTopY = 475` + `NativeYToPanelY(475, panelW, panelH)` gives Phase 3 the
  exact panel-y where room art stops and the "never overlapping room art" pip dock may begin
  (2371 px on the reference device). The room adds nothing in that band except the rug's 13 px dip,
  which the human already accepted.
- **Phase 4:** creation/allocation/shop screens, Spec-F gear-effect audit — untouched.
- **Phase 5.2:** the `LocalTimeNightWindow → GameClockNightWindow` swap at `UIRootController.cs:146`,
  the sleep nudge, and the never-wired bed disabled-shake. This spec does not touch night gating; it
  only preserves the existing `SetNight`/Sleeping path. Seam: the bed-shake will attach to the same
  `#bed-hit` element, which now pans — Phase 5.2 must shake the element, not a screen-space rect.
- Deferred: retiring `RoomAnchors` + its 7 tests and the dead `RoomArtLibrarySO`/gear anchor fields
  (F5/F6); room themes; sound; any save-schema change.

---

## 11. Implementation order (each step leaves the project compiling and green)
1. **Archive** per §8.0 (no Assets change yet). Record the save-file SHA.
2. **Import art** per §8.1–8.4 (overwrite 17, add ~13, move 5 to `_retired/`), verify `.meta`s and
   preserved GUIDs. Project compiles; suite still 530/530.
3. **Pure math + resolver + tests**: `RoomV2Metrics`, `RoomCameraMath`, `RoomSlotPlacement`,
   `RoomSortOrders` + the 29 tests. Nothing consumes them yet. → 559 green.
4. **Data types**: `RoomSlotKind`, `TierPlacement`, `PropSlotSO`, `RoomLayoutSO` with `OnValidate`.
   No behaviour change.
5. **Author assets**: 19 `PropSlotSO` assets + `RoomLayout.asset` per §4.5, in
   `Assets/_Game/Data/Room/`. Clear `GearLine_ringlight`'s stock sprite (F3).
6. **Rewrite `RoomDioramaView` internals**: build from `RoomLayoutSO` in slot order; shell + tiled
   garland; gear/decor slots resolved via `RoomSlotPlacement`; `#bed-hit` re-anchored to the bed slot
   (centre-bottom rect over the mattress) and left as the only pickable child; `overflow:hidden` on
   the wrapper; `OnGeometryChanged` sets width/height/top from `RoomV2Metrics`. **Public API byte-for-byte
   unchanged.** Camera not yet moving (camX fixed 0).
7. **Camera**: focus-x per ambient state, `Snap`/`Follow` in `Tick`, `style.translate` per frame.
8. **Waypoints**: delete `HomeWaypointCentreX`, feed `RoomLayoutSO._waypointsNativeX` into the
   `AmbientStateMachine` ctor; add + wire the `_roomLayout` serialized field on `UIRootController`.
9. **Sleeping fit** §7: measure, place, author `char_bed`, add `bed_front_slot` when the crop lands.
10. **Evidence pass** §9.2 and STATUS entry.

---

## FLAGS (all ruled by orchestrator 2026-08-25 — every recommendation ADOPTED; see GATE-P2-SPEC-VERDICT.md)
1. **F1 — ringlight paints behind the walking character (sort 49), deviating from anchors.json's
   paint order.** ADOPTED — zero x-overlap with either character pose in the approved mockup, and
   it removes a 0.7 s full-body occlusion on every bed↔desk walk.
2. **F2 — `plant_slot` anchor 586 → 566 (−20 px).** ADOPTED — at 586 the plant is never fully
   visible from any reachable camera position, violating the visibility mandate.
3. **F3 — `GearLine_ringlight` stock prop cleared (ringlight slot empty until t1).** ADOPTED —
   matches the mic/phone pattern; visible change for new games (logged for human review).
4. **F4 — `decor_5/6/7` (ribbon frames 1–3) ship baseline-visible; `frame_4`, `mug`, `books`,
   `succulent` stay unplaced spares.** ADOPTED.
5. **F5 — `RoomAnchors` + its 7 tests become dead-but-green code.** ADOPTED (zero test churn now;
   retire later with explicit authorization).
6. **F6 — dead SO fields kept, tooltip-only change.** ADOPTED (field removal risks data loss).
7. **F7 — `phone_t1` desk anchor (438, 377) / sort 61 derived.** ADOPTED; confirm eyes-on in the
   max-gear screenshot.
8. **F8 — camera constants (deadzone ±36, τ = 0.25 s, floor fraction 0.839) are architect tuning.**
   ADOPTED as authored.
9. **F9 — sleeping fit layout-side + one crop asset, tolerance bands ≤8 / ≤20 / >20 px.** ADOPTED.
10. **F10 — 16:9 and shorter aspects crop the picture rail/garland off the top.** ACCEPTED.
11. **F11 — `CharacterFloorY = 470` derived.** ADOPTED; verify against the `cam_stage` screenshot.
12. **F12 — no deletions: v1-only art moves to `_retired/`, everything else archive-copied then
    overwritten.** ADOPTED — keeps the phase off the destructive-action checkpoint while the human
    is away.

---

## Skills applied (architect statement)
- **`scriptableobject-architecture`** — applied: `[SerializeField] private` + expression-bodied
  getters, `[CreateAssetMenu]` under `Influence/Room/…`, `OnValidate` validation with
  `Debug.LogError(..., this)` (the `GearSO` precedent), SOs as pure data with logic in pure static
  resolvers, catalog pattern (`RoomLayoutSO` mirrors `GearCatalogSO`/`MilestoneCatalogSO`).
  Consciously not applied: `GameEventSO` channels / `RuntimeSetSO` (project standing pattern is plain
  C# events off `SimulationFacade`/views); Addressables.
- **`state-machine-architect`** — applied: "don't earn the class explosion" — no new state machine;
  `AmbientStateMachine` untouched; camera = continuous follower (pure functions), not states.
  Consciously not applied: `IState<TContext>`/`StateMachine<TContext>` scaffolding.
- **`asset-import-pipeline`** — applied: folder-segregated rules (new art inside the guarded
  `Assets/_Game/Art/Pixel/` root, existing postprocessor governs with no code change), never modify
  source art, post-import `.meta` + GUID-preservation verification, 2048-cap sanity. Consciously not
  applied: compressed-format examples (pixel art stays uncompressed RGBA32 Point); no new
  naming/duplicate validators (scope creep).
