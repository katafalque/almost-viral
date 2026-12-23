# SPEC — PLAN-pixel-pivot Phase 4 (Unity implementation)

> Authored by unity-game-architect 2026-08-22; saved verbatim by orchestrator (architect has no Write tool).
> ORCHESTRATOR RULINGS on the architect's two flags:
> 1. §6.3 Creating-screen USS change: **APPROVED** — the plan's Phase 4 gate requires the selfie visible during the creating flow; this is the minimal layout change satisfying it. Logged as a deviation from the approved PLAN-ui-redesign Creating layout (morning-review item; revert is 4 USS lines).
> 2. Celebrate-animation gap: **ACCEPTED** — ScorePreview uses Idle. Pixel celebrate set is a future-plan candidate.

## Architect's up-front flags (context)

The `Creating` screen has no character viewport — `CreatingScreen.uxml` is a full-width card (`top:155px`, `aspect-ratio:1` media) occupying ~5.5%–56.3% of screen height, fully covering the character band (22.6%–57%). Plan Phase 4 item 4 requires the selfie to play "during the creating/filming flow" and the gate requires it be visible. §6.3 specifies the minimum change. Also: the clay `celebrating` pose has no pixel equivalent (Phase 2 generated no celebrate set) — ScorePreview falls back to `idle`.

## Feature: Pixel-art room diorama, ambient character state machine, frame-swap animation, pooled FX

### Goal
The player opens the game and sees a single, coherent pixel-art room rendered at one shared pixel density: the creator idles and occasionally strolls between three spots on the floor in front of her bed, ponders on the topic picker, takes selfies with a sparkle pop while a post is being made, and sleeps on her bed with rising zzz's at night. All character motion is hard frame-swap (no crossfade), all art is point-filtered and uncompressed, and the simulation core is not touched.

### Touched systems
- `Assets/_Game/Art/Sprites/*` (archive), new `Assets/_Game/Art/Pixel/**` (import)
- `Assets/_Game/UI/Theme.uss` (retire `.char-sprite`, `.room-bg`; add diorama classes), `HomeScreen.uss`, `ScorePreviewScreen.uss`, `CreatingScreen.uss`
- `Assets/_Game/UI/HomeScreen.uxml`, `ScorePreviewScreen.uxml`, `TopicSelectScreen.uxml` (remove per-screen `room-bg` + `character` elements)
- `Assets/_Game/Scripts/Presentation/UIRootController.cs`, `Views/HomeScreenView.cs`, `Views/TopicSelectScreenView.cs`, `Views/ScorePreviewScreenView.cs`, `ViewModels/HomeViewModel.cs`
- New: `Scripts/Presentation/Character/**`, `Scripts/Presentation/Room/**`, `Scripts/Presentation/Pooling/FxSpritePool.cs`
- New SOs in `Scripts/Data/` + assets in `Assets/_Game/Data/Art/`
- `Assets/_Game/Tests/Game.Tests.asmdef` (add `Game.Presentation` reference), new test files
- `Assets/_Game/Scenes/Game.unity` (UIRootController serialized fields)
- **Untouched:** `Scripts/Core/**`, `Scripts/Data/*SO.cs` existing sim SOs, `Data/*.asset` sim assets, all existing tests.

---

## 1. Import & atlas

### 1.1 Archive (do this FIRST, before importing anything)
Order of operations matters — every step below leaves the project compiling and the scene valid.

1. Create folder `Assets/_Game/Art/Sprites/_retired/`.
2. Move via **`AssetDatabase.MoveAsset`** only (never Finder/`mv` — MoveAsset preserves the GUID and rewrites nothing; a filesystem move plus meta loss would break the scene):
   - `spr_character_idle_a.png`, `spr_character_idle_b.png`, `spr_character_idle_c.png`
   - `spr_character_creating_filming.png`, `spr_character_creating_editing.png`, `spr_character_creating_celebrating.png`
   - `spr_room_bg.png`
3. **GUID implication:** GUIDs survive the move, so `Game.unity`'s serialized `_roomBg / _idleA / _idleB / _idleC / _celebrating` (and the orphan `_filming` / `_editing` entries already in the YAML) keep resolving. The build is never red. Those fields are deleted only in step 11 of §8, after the diorama is live.
4. **Deliberately NOT archived** (narrowing of the plan's "ALL current art sprites" — flag this in the report):
   - `spr_icon_gaming/cooking/fitness.png` — referenced by `Topic_*.asset` (a move is GUID-safe but leaves live assets in a `_retired` folder, which is misleading).
   - `spr_fx_heart.png` — live in `HeartBurstPool`.
   - all of `Assets/_Game/Art/Icons/**` — referenced by USS `url("/Assets/_Game/Art/Icons/...")` **path** strings, which break on move.
   These belong to the UI skin, which is the *next* plan.
5. New art lands under a **new root** `Assets/_Game/Art/Pixel/` so `spr_room_bg.png` (new, 258×559) never collides with the retired one.

### 1.2 Target folder layout
```
Assets/_Game/Art/Pixel/Room/spr_room_bg.png
Assets/_Game/Art/Pixel/Props/spr_prop_{bed,blanket_edge,desk,chair,ringlight,shelf_decor,plant}.png
Assets/_Game/Art/Pixel/Character/spr_char_idle_01..04.png
                                  spr_char_walk_01..04.png
                                  spr_char_selfie_01..03.png
                                  spr_char_thinking_01..03.png
                                  spr_char_sleeping_01..03.png
                                  spr_char_sitting_01.png
Assets/_Game/Art/Pixel/Fx/spr_fx_{sparkle,thought,zzz}_01..03.png
Assets/_Game/Art/Pixel/PixelSprites.spriteatlasv2
```
Sources: `.claude/plans/review/phase2/frames/` (18 char + 9 FX), `.claude/plans/review/phase3/props/` (7 props + `spr_char_sitting_01.png` → goes to `Character/`), `.claude/plans/review/phase3/spr_room_bg.png`.

**Import individual frames, not sheets.** Rationale: frames are already registered pixel-exactly (feet bottom row 196 on every standing frame), UI Toolkit `background-image` takes one Sprite per element so a sliced sheet buys nothing, and per-frame files keep the artist's file names as the single source of truth.

### 1.3 Import settings (all files under `Assets/_Game/Art/Pixel/`)
Apply with an `AssetPostprocessor.OnPreprocessTexture` guarded by `assetPath.StartsWith("Assets/_Game/Art/Pixel/")` (per `asset-import-pipeline`; keeps re-imports correct, unlike a one-shot script).

| Setting | Value |
|---|---|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Single |
| **Pixels Per Unit** | **1** |
| Mesh Type | Full Rect |
| Extrude Edges | 0 |
| Pivot | Center (0.5, 0.5) |
| Filter Mode | **Point (no filter)** |
| Compression | **None** |
| Generate Mip Maps | off |
| Wrap Mode | Clamp |
| sRGB (Color Texture) | on |
| Alpha Source | Input Texture Alpha |
| Alpha Is Transparency | on |
| Read/Write | off |
| Max Size | 2048 |
| Platform overrides iOS + Android | `overridden = true`, format **RGBA 32 bit**, compression None |

**PPU = 1 rationale:** the presentation is 100% UI Toolkit (`background-image` on `VisualElement`s), where PPU has zero rendering effect. Choosing 1 makes one sprite pixel equal one Unity unit, so the anchor table's `(x, y)` numbers transfer literally into any future world-space port, and there is no conversion factor anywhere in the layout math. It is uniform across all 35 sprites, satisfying the plan's "consistent Pixels Per Unit".

### 1.4 Screen-scale math (why the density is right)
- Room is 258×559; target device frame 1290×2796. `1290 / 258 = 5.000` exactly; `2796 / 559 = 5.0018`. → **one room pixel = 5 device pixels** on the primary target, an integer scale.
- Room aspect `258/559 = 0.46154` vs screen `1290/2796 = 0.46137` — 0.037% difference, absorbed by cover-scaling (≈0.2 px).
- Standing character content height = **191 px** (bbox rows 6..196). On screen: `191 × 5 = 955 device px` of 2796 = **34.2% of screen height** ≈ 1/3. ✔ plan target.
- Verified against the panel: `GamePanelSettings.asset` has `m_ScaleMode: 2` with `m_FallbackDpi: 96`, and the Phase-4 UI screenshots confirm **1 USS px = 1 device px at 1290×2796** (top bar `height: 91px` measures 91 px in `01_home.png`). All diorama layout below is nonetheless expressed in **percentages / runtime-computed pixels**, so it is scale-mode independent.
  *(Risk noted, out of scope: `ConstantPhysicalSize` + `referenceDpi 96` means the whole UI would scale ~4.8× on a real 460-dpi phone. Pre-existing, not introduced here — log it, do not fix in this phase.)*

### 1.5 Sprite Atlas
`PixelSprites.spriteatlasv2`, objects for packing = folders `Art/Pixel/Character`, `Art/Pixel/Props`, `Art/Pixel/Fx`. **Exclude `Art/Pixel/Room`** (single full-bleed 258×559 sprite; packing it risks edge bleed and buys nothing).
Settings: Include in Build ✔, Allow Rotation ✘, Tight Packing ✘, Padding 4, Read/Write ✘, Mip Maps ✘, sRGB ✔, Filter Mode **Point**, Compression **None** (+ iOS/Android overrides RGBA32/None).

### 1.6 UI Toolkit dynamic-atlas guard (required or FX will blur)
`GamePanelSettings` has `m_MaxSubTextureSize: 64`. Character (204²) and room are excluded automatically, but every FX sprite (5–26 px) would be blitted into the dynamic atlas and sampled bilinearly.
In `UIRootController.Awake()`:
```
_document.panelSettings.dynamicAtlasSettings.customFilter =
    (Texture2D tex, ref DynamicAtlasFilters filters) => tex.filterMode != FilterMode.Point;
```
(returning `false` excludes the texture from the dynamic atlas). **Fallback if the delegate signature differs in 6000.5.5f1:** set `Max Sub Texture Size = 4` on the asset instead and log the deviation.

---

## 2. Scene layering — pure UI Toolkit, one shared diorama

**Decision: pure UI Toolkit, no SpriteRenderers, no camera work.** The entire existing presentation is UIElements (`UIDocument` + `UIRootController` instantiating 5 UXMLs); adding a world-space sprite layer would mean a second sorting system, a second scale rule, and would break the existing screenshot tooling. Layering is sibling order, which is deterministic and free.

### 2.1 Hierarchy
`UIRootController.BuildViews()` inserts the diorama as `root`'s **first** child (painted below every screen):

```
root
├── diorama-wrapper            (StretchToFill, pickingMode Ignore)
│   ├── diorama-backdrop       (absolute fill, background-color #8C6243)
│   └── diorama                (absolute, runtime-positioned box; the 258×559 grid)
│       ├── room-bg            (room)
│       ├── prop-shelf_decor
│       ├── prop-bed
│       ├── char-sleeping-slot (only visible in Sleeping state)
│       ├── prop-blanket_edge
│       ├── prop-ringlight
│       ├── char-slot          (idle / walk / selfie / thinking)
│       ├── prop-chair
│       ├── char-sitting-slot  (hidden by default)
│       ├── prop-desk
│       ├── prop-plant
│       └── fx-layer           (pooled FX, above everything)
├── homeInstance … hudInstance (existing, unchanged order)
```
Every diorama element gets `pickingMode = PickingMode.Ignore` (see the `StretchToFill` bug archived in STATUS — a full-screen picking element swallows all clicks).

Screen roots that were opaque must become transparent so the diorama shows through: `.home-screen`, `.score-preview-screen`, `.creating-screen` — remove `background-color: var(--color-bg)`. `.topic-select-screen` already relies on the scrim.

Remove from UXML: `room-bg` and `character` elements in `HomeScreen.uxml`, `ScorePreviewScreen.uxml`, `TopicSelectScreen.uxml`. Delete `.char-sprite` and `.room-bg` rules from `Theme.uss` (the crossfade-era framing comment goes with them; its derivation is superseded by §2.3).

### 2.2 Coordinate conversion (the anchor table → UI Toolkit)
Every sprite is an absolutely-positioned child of `diorama`, sized and placed in **percent of the diorama box**. Given room grid `RW = 258`, `RH = 559`, a sprite of canvas size `(Wc, Hc)` at canvas anchor `(Ax, Ay)`:

```
left%   = Ax / 258 * 100
top%    = Ay / 559 * 100
width%  = Wc / 258 * 100
height% = Hc / 559 * 100
-unity-background-scale-mode: scale-to-fit;  background-position: center center;
```
Because the diorama box is exactly `(258·s) × (559·s)`, each element box is exactly `(Wc·s) × (Hc·s)` — the sprite aspect matches the box aspect exactly, so `scale-to-fit` renders 1:1 with the grid, no letterbox, uniform (square) pixels.

**Worked examples**
| # | Sprite | Anchor (Ax,Ay) | Canvas | left% | top% | width% | height% |
|---|---|---|---|---|---|---|---|
| 1 | `spr_char_idle_01` | (10, 249) | 204×204 | 3.876 | 44.544 | 79.070 | 36.494 |
| 2 | `spr_prop_bed` | (0, 332) | 200×69 | 0.000 | 59.392 | 77.519 | 12.343 |
| 3 | `spr_char_sleeping_01` | (1, 184) | 204×204 | 0.388 | 32.916 | 79.070 | 36.494 |
| 4 | `spr_prop_blanket_edge` | (0, 332) | 200×69 | 0.000 | 59.392 | 77.519 | 12.343 |

Examples 2→3→4 are the sleeping stack, in paint order: bed, character, blanket (the blanket slice shares the bed's canvas and origin by construction, so it tiles invisibly).

Full anchor table (authority: `review/phase3/CRITIQUE-phase3-composites.md` §Part 2), in paint order:

| Element | Sprite | Anchor | Canvas |
|---|---|---|---|
| room-bg | `spr_room_bg` | (0,0) | 258×559 |
| prop-shelf_decor | `spr_prop_shelf_decor` | (144,198) | 107×55 |
| prop-bed | `spr_prop_bed` | (0,332) | 200×69 |
| char-sleeping-slot | `spr_char_sleeping_0N` | (1,184) | 204×204 |
| prop-blanket_edge | `spr_prop_blanket_edge` | (0,332) | 200×69 |
| prop-ringlight | `spr_prop_ringlight` | (128,254) | 64×172 |
| char-slot | standing frames | (X,249) — X per §3.4 | 204×204 |
| prop-chair | `spr_prop_chair` | (148,332) | 101×137 |
| char-sitting-slot | `spr_char_sitting_01` | (99,262) | 204×204 |
| prop-desk | `spr_prop_desk` | (158,346) | 98×143 |
| prop-plant | `spr_prop_plant` | (4,400) | 50×66 |
| fx-layer | — | (0,0) | 258×559 |

*(Prop canvas sizes: if a delivered PNG's canvas differs from the table above, the anchor table's **canvas** origin is authoritative — read the actual PNG dimensions at import and use those for `width%/height%`; the anchors are canvas-top-left offsets.)*

### 2.3 Diorama box placement (runtime, `GeometryChangedEvent` on `diorama-wrapper`)
Constants:
```
RoomW = 258, RoomH = 559
FloorAnchorRoomY   = 445      // idle feet bottom row, room grid
FeetTargetFraction = 0.568    // reproduces the approved character band 22.8%..56.8%
HeadAnchorRoomY    = 255      // idle head top row
TopBarHeightPx     = 91
```
Formula:
```
s        = panelWidth / RoomW                       // cover width; room always spans the screen
height   = RoomH * s
topRaw   = FeetTargetFraction * panelHeight - FloorAnchorRoomY * s
top      = max(topRaw, TopBarHeightPx - HeadAnchorRoomY * s)   // 4:3 guard: head never behind the top bar
left     = 0
```
**Worked examples**
| Panel | s | topRaw | head clamp | final top | feet screen % | char height % |
|---|---|---|---|---|---|---|
| 1290×2796 | 5.0000 | 1588.128 − 2225 = **−636.87** | 91 − 1275 = −1184 | **−636.87** | 56.80% | 34.2% |
| 1290×1720 | 5.0000 | 976.96 − 2225 = **−1248.04** | −1184 | **−1184.00** (clamped) | 65.7% | 55.5% |
| 1536×2048 | 5.9535 | 1163.26 − 2649.30 = **−1486.04** | 91 − 1518.14 = −1427.14 | **−1427.14** (clamped) | 59.7% | 55.5% |

Primary target is exact; wider aspects zoom (cover) — consistent with the archived precedent that 4:3 grounding is approximate. On 1290×2796 the room's bottom lands at 77.2% of screen height; everything below is covered by the sheets (Home 58.8%, TopicSelect 54.9%, ScorePreview 53.6%) except on Creating, which is why `diorama-backdrop` exists.

Quick-reference mapping at the primary aspect: `screen% ≈ (roomY − 127.5) / 559 × 100`. Sanity: floor line 337 → 37.5%; bed 334–398 → 36.9–48.4%; shelf 200–254 → 13.0–22.6%; char 255–445 → 22.8–56.8%.

**Known crop (accept + log):** the window's top ~27 room px are cropped off the top of the screen; the sill (roomY 246 → 21.2%) remains visible.

---

## 3. Ambient character state machine (presentation only, zero `Game.Core` changes)

Follows the project's own `IFlowState`/`FlowStateMachine` idiom, but as a **single machine with an enum + explicit transition table** (per `state-machine-architect`: states are data, transitions are one function, no per-state class explosion for five mutually-exclusive ambient poses).

### 3.1 States
`enum AmbientState { Idle, Walk, Selfie, Thinking, Sleeping, Sitting }`
`Sitting` is reachable only via `ForceState()` (debug / reserved for a future "work at desk" beat). It is wired, anchored (99,262), and hidden by default.

### 3.2 Inputs → transitions (evaluated in this priority order, on every `SetScreen`/`SetNight`/`Tick`)
| Priority | Condition | State |
|---|---|---|
| 1 | `Screen == Home && IsNight` | **Sleeping** |
| 2 | `Screen == TopicSelect` | **Thinking** |
| 3 | `Screen == Creating` | **Selfie** |
| 4 | `Screen == ScorePreview` | **Idle** |
| 5 | `Screen == Home` | **Idle**, with scheduled **Walk** excursions |

Night is gated to Home so an actively-playing user never has the character fall asleep mid-flow.
ScorePreview = Idle because Phase 2 produced **no celebrate animation** (the clay `spr_character_creating_celebrating` has no pixel equivalent). Logged as an asset gap.

### 3.3 Home idle/walk scheduling
```
IdleDwellMinSeconds = 6.0, IdleDwellMaxSeconds = 12.0
WalkSpeedRoomPxPerSecond = 90
Waypoints (content centre-x on the room grid) = { 72, 112, 152 }   // index 0,1,2; start at 1
```
Loop: Idle at waypoint `W` for `dwell = rnd.Range(6,12)` → pick `T != W` uniformly from the other two → Walk (face `sign(cx[T] - cx[W])`, advance `cx` at 90 px/s, walk flipbook loops) → on `|cx - cx[T]| < 0.5` snap and return to Idle with `W = T`.
Waypoint 1 (`cx = 112`) is exactly the anchor table's verified idle placement (`canvasX = 112 − 102 = 10` ✔).
*Depth note:* at `cx = 152` the character's right side overlaps the desk (room x ≥ 160) which paints in front — intended diorama depth. If the walk screenshot reads badly, narrow to `{82, 112, 142}` and log it.

### 3.4 Anchoring per animation (canvas X from a target content centre-x)
All standing animations share `canvasY = 249` (= 445 − 196, the common feet row), guaranteeing zero vertical hop between states.

| Animation | Content cx | canvasX | Flip |
|---|---|---|---|
| idle | 102.0 | `cx − 102` | never |
| walk (facing left) | 100.0 | `cx − 100` | none |
| walk (facing right) | 100.0 → 104.0 after mirror | `cx − 104` | `style.scale = (-1, 1, 1)` |
| selfie | 101.0 | `cx − 101` | never |
| thinking | 101.5 | `cx − 102` (round) | never |
| sleeping | — | fixed anchor **(1, 184)** | never |
| sitting | — | fixed anchor **(99, 262)** | never |

Walk frames are left-facing (side master). Mirroring about the 204-wide canvas centre maps content cx 100 → 104, hence the −104 term; this keeps the feet pixel-stable through a direction change.

### 3.5 Night window
**Ruling: real device local time, not the game clock.** `BalanceConfig.asset` sets `_realSecondsPerGameDay = 5`, `_ticksPerGameDay = 8` → one game day is **5 real seconds**. Any "last N ticks of the day" rule would flip her between awake and asleep roughly every 1.25 s. That is unusable for an ambient pose, so the night window is defined on wall-clock time (which also matches the player fantasy — the creator sleeps when you do).

```
interface INightWindow { bool IsNight(DateTime now); }
sealed class LocalTimeNightWindow : INightWindow      // wrapping window
    LocalTimeNightWindow(int startHour = 22, int endHour = 6)
    IsNight(now) => start <= end ? (h >= start && h < end)
                                 : (h >= start || h < end)
```
`UIRootController` evaluates once per second (not per frame) and calls `_ambient.SetNight(isNight || _debugForceNight)`. `[SerializeField] private bool _debugForceNight;` exists for gate screenshots (leave it `false` in the committed scene).

### 3.6 Public API
```
namespace Game.Presentation.Character

enum AmbientState { Idle, Walk, Selfie, Thinking, Sleeping, Sitting }

interface IAmbientRandom { float NextFloat(); int NextInt(int maxExclusive); }
sealed class AmbientRandom : IAmbientRandom            // wraps Game.Core.DeterministicRng

sealed class AmbientStateMachine                        // NO UnityEngine references
{
    AmbientStateMachine(IAmbientRandom rng, IReadOnlyList<float> waypointCentreX);
    AmbientState Current { get; }
    int    WaypointIndex { get; }
    float  CharacterCentreX { get; }                    // room-grid px, live during Walk
    int    FacingSign { get; }                          // -1 left (default), +1 right
    event Action<AmbientState, AmbientState> StateChanged;   // (from, to)
    void SetScreen(ScreenKind screen);
    void SetNight(bool isNight);
    void Tick(float deltaSeconds);
    void ForceState(AmbientState state);                // debug / Sitting
}
```
`AmbientStateMachine` never touches Sprites or VisualElements. A separate `RoomDioramaView` (UI Toolkit) subscribes to `StateChanged` and reads `CharacterCentreX`/`FacingSign` each frame.

---

## 4. Frame-swap animation system

### 4.1 Mechanism
Accumulator ticked from the existing `UIRootController.Update()` → `RoomDioramaView.Tick(Time.deltaTime)` chain. **Not** `schedule.Execute().Every()` (fixed interval only, scheduler quirks) and **explicitly not** a crossfade — `HomeScreenView`'s `_characterCrossfade` overlay, `CrossfadeDurationSeconds`, `IdlePoseInterval*`, `TickIdleCycle` and `OnCharacterPoseChanged` are all deleted, along with `HomeViewModel.CharacterPose` / `SetCharacterPose` / `CharacterPoseChanged` and the `CharacterPose` enum.

```
namespace Game.Presentation.Character           // NO UnityEngine references

enum LoopMode { Loop, PingPong, OneShot }

sealed class Flipbook
{
    Flipbook(IReadOnlyList<float> frameDurationsSeconds, LoopMode mode, float loopDelaySeconds = 0f);
    int   FrameIndex { get; }
    bool  IsFinished { get; }                   // OneShot only
    float CycleLengthSeconds { get; }
    event Action<int> FrameEntered;             // FX triggers subscribe here
    void  Reset();
    void  Tick(float deltaSeconds);
}
```
Rules: `PingPong` over 3 frames yields `0,1,2,1,0,1,2,…` (endpoints never repeated). `loopDelaySeconds` holds the final frame before restarting. On a large `deltaSeconds` (app resume / editor hitch) the accumulator wraps modulo the cycle and `FrameEntered` fires **once**, for the resulting frame only (no FX spam).

### 4.2 Per-animation data (artists' timings are authoritative)
Authored as `CharacterAnimSO` assets, `Assets/_Game/Data/Art/`:

| Asset | Frames | Durations (ms) | Loop | FX |
|---|---|---|---|---|
| `Anim_Idle` | idle_01..04 | 600, 250, 250, 250 | Loop | — |
| `Anim_Walk` | walk_01..04 | 110, 110, 110, 110 | Loop | — |
| `Anim_Selfie` | selfie_01..03 | 250, 200, 400 (+400 loop delay) | Loop | sparkle at frame index 2 onset |
| `Anim_Thinking` | thinking_01..03 | 500, 400, 300 | Loop | thought-dot burst at frame index 0 onset |
| `Anim_Sleeping` | sleeping_01..03 | 800, 350, 900 | PingPong | zzz burst at frame index 0 onset |
| (static) | sitting_01 | — | — | — |

Cycle lengths: idle 1350 ms · walk 440 ms (9.1 fps ✔ the plan's 8–12 fps band) · selfie 1250 ms (≈2 sparkles per 2.5 s Creating beat) · thinking 1200 ms · sleeping 2400 ms.
Idle/thinking/sleeping deliberately hold frames longer than 12 fps — the plan's "8–12 fps" governs the *swap mechanism* (hard cut, integer frames); the per-animation cadence comes from the Phase-2 critiques, which are ground truth.

### 4.3 Data ScriptableObjects (`Game.Data`, following project convention)
```
CharacterAnimSO  : ScriptableObject
    Sprite[] _frames;
    int[]    _frameDurationsMs;      // length must equal _frames.Length
    LoopMode _loopMode;
    int      _loopDelayMs;           // 0 = none
    int      _fxTriggerFrame;        // -1 = none
    FxKind   _fxKind;                // None | Sparkle | ThoughtDots | Zzz
    float[]  FrameDurationsSeconds { get; }   // derived, cached

RoomArtLibrarySO : ScriptableObject
    Sprite  _roomBg;
    Sprite  _propBed, _propBlanketEdge, _propDesk, _propChair,
            _propRingLight, _propShelfDecor, _propPlant;
    Sprite  _charSitting;
    CharacterAnimSO _idle, _walk, _selfie, _thinking, _sleeping;
    Sprite[] _sparkleFrames, _thoughtDots, _zzzFrames;   // 3 each, small→large
```
`UIRootController` gets a single new `[SerializeField] RoomArtLibrarySO _art;` — replacing seven loose sprite fields.

---

## 5. Effects (pooled + juiced)

### 5.1 Pool
`Game.Presentation.Pooling.FxSpritePool`, modeled 1:1 on `HeartBurstPool` (same `ObjectPool<VisualElement>`, same wrapper-recycling so steady state allocates nothing):
```
FxSpritePool(VisualElement fxLayer)         // fxLayer = the diorama's fx-layer
    prewarm 8, hard cap 12
void Spawn(Sprite sprite, float roomX, float roomY,   // sprite CENTRE, room grid px
           float lifetimeSeconds, Vector2 driftRoomPx,
           float scaleInSeconds, float fadeOutSeconds);
void Tick(float deltaSeconds);
```
Element sizing/placement uses the §2.2 conversion: `left% = (roomX − w/2)/258·100`, `top% = (roomY − h/2)/559·100`, `width% = w/258·100`, `height% = h/559·100`. Drift is applied in room px and re-converted, so FX scale with the diorama on every device.

### 5.2 Spawn rules (positions are **canvas-relative to the character element**; add the element's live anchor to get room coords)

**Sparkle** — selfie frame 3 onset. Phone occupies canvas ≈ x 65–73, y 14–41 (measured from `selfie_strip_4x.png`). One pooled instance whose own 3-sprite `Flipbook` plays `sparkle_01/02/03` at 60/140/100 ms.
- centre: canvas **(62, 18)** (just up-left of the phone's upper corner)
- lifetime 0.30 s, drift (0,0), scale-in 0.12 s `EaseOutBack` 0.6→1.0, fade-out last 0.08 s

**Thought dots** — thinking frame 1 onset (once per 1200 ms cycle). Three instances, staggered 180 ms, above-right of the bun:
| n | Sprite | Centre (canvas) | Lifetime | Drift |
|---|---|---|---|---|
| 1 | `spr_fx_thought_01` (7×7) | (124, 12) | 1.20 s | (+2, −4) |
| 2 | `spr_fx_thought_02` (10×10) | (134, 2) | 1.20 s | (+2, −4) |
| 3 | `spr_fx_thought_03` (14×14) | (147, −11) | 1.20 s | (+2, −4) |
scale-in 0.15 s 0.5→1.0, fade-out last 0.30 s. (Negative canvas y is fine — the FX layer spans the whole room.)

**Zzz** — sleeping frame 1 onset (once per 2400 ms cycle). Three instances, staggered 500 ms, above-left of the head (head is at canvas left, top row 140):
| n | Sprite | Centre (canvas) | Lifetime | Drift |
|---|---|---|---|---|
| 1 | `spr_fx_zzz_01` (8×9) | (30, 130) | 2.40 s | (−6, −10) |
| 2 | `spr_fx_zzz_02` (10×11) | (22, 116) | 2.40 s | (−6, −10) |
| 3 | `spr_fx_zzz_03` (13×15) | (13, 99) | 2.40 s | (−6, −10) |
scale-in 0.20 s 0.7→1.0, fade-out last 0.60 s.

### 5.3 Juice constraints (`juice-game-feel`)
Ambient FX use gentle eases (`EaseOutCubic` for drift, `EaseOutBack` only on the sparkle pop) and never exceed 1.0 scale on the character itself — the character must stay pixel-exact (no scale/rotate on `char-slot`, ever, except the ±1 mirror flip which is an integer transform). All FX are `pickingMode = Ignore`.

---

## 6. Presentation wiring

### 6.1 New classes (`Game.Presentation`)
- `Room/RoomDioramaView` — builds the §2.1 subtree, owns anchors + layout, subscribes to `AmbientStateMachine.StateChanged`, drives `Flipbook`s, calls `FxSpritePool`. `void Tick(float dt)`, `void OnGeometryChanged(Rect)`.
- `Room/RoomAnchors` — static constants + `static DioramaRect ToPercent(int ax, int ay, int w, int h)` and `static float DioramaTop(float panelW, float panelH)`. Pure C#, testable.
- `Character/Flipbook`, `Character/AmbientStateMachine`, `Character/AmbientState`, `Character/LoopMode`, `Character/INightWindow` + `LocalTimeNightWindow`, `Character/IAmbientRandom` + `AmbientRandom`.
- `Pooling/FxSpritePool`.

### 6.2 `UIRootController`
- New fields: `RoomArtLibrarySO _art`, `bool _debugForceNight`. Removed: `_roomBg`, `_idleA/B/C`, `_celebrating` (keep `_heart`).
- `Awake()`: dynamic-atlas custom filter (§1.6).
- `BuildViews()`: build `RoomDioramaView` into a wrapper inserted at index 0 of `root`.
- `ShowScreen(kind)`: add `_ambient.SetScreen(kind);` — the single integration point.
- `Update()`: `_ambient.Tick(dt); _diorama.Tick(dt);` plus a 1 s night re-evaluation timer.
- View constructors shrink: `HomeScreenView(root, postCardAsset, heart)`, `TopicSelectScreenView(root)`, `ScorePreviewScreenView(root)`.

### 6.3 Creating screen — flagged deviation (ORCHESTRATOR-APPROVED, see header)
`CreatingScreen.uss`, edits in place:
- `.creating-screen` — drop `background-color`
- `.creating-screen__label` — `top: 60px`
- `.creating-screen__card` — `top: 100px`
- `.creating-screen__media` — replace `aspect-ratio: 1` with `aspect-ratio: auto; height: 380px;`
Result: the card occupies ≈3.6%–21.9% of screen height, clearing the character band (22.8%–56.8%) so the selfie is fully visible behind/below the publishing card. No UXML change.

---

## 7. Test cases (EditMode)

Add `"Game.Presentation"` to `Game.Tests.asmdef` references. All 79 existing tests must remain green and untouched.

**`FlipbookTests`** (durations in seconds)
1. Loop `[0.25, 0.20, 0.40]`: `Tick(0.10)` → index 0; cumulative 0.30 → 1; 0.50 → 2; 0.86 → 0 (cycle 0.85).
2. Loop cycle length property == 0.85.
3. PingPong `[0.80, 0.35, 0.90]`: cumulative 0.5 → 0; 1.0 → 1; 1.5 → 2; 2.2 → 1; 2.5 → 0. `CycleLengthSeconds == 2.40`.
4. OneShot `[0.25, 0.20, 0.40]`: at cumulative 0.85 `IsFinished == true`, `FrameIndex == 2`; further ticks keep index 2.
5. Loop with `loopDelaySeconds = 0.40` on `[0.25,0.20,0.40]`: cumulative 1.20 → index 2; 1.30 → index 0. Cycle == 1.25.
6. `FrameEntered` fires exactly 3 times over one full loop cycle of a 3-frame Loop.
7. Catch-up: single `Tick(5.0)` on the 0.85 s loop → index 2 (5.0 mod 0.85 = 0.75), `FrameEntered` raised exactly once.

**`AmbientStateMachineTests`** (stub `IAmbientRandom`)
8. `SetScreen(TopicSelect)` → `Thinking`; `StateChanged` raised once with `(Idle, Thinking)`.
9. `SetScreen(Creating)` → `Selfie`.
10. `SetScreen(ScorePreview)` → `Idle`.
11. `SetScreen(Home)` + `SetNight(true)` → `Sleeping`; `SetNight(false)` → `Idle`.
12. `SetScreen(Creating)` + `SetNight(true)` → stays `Selfie` (night gated to Home).
13. Home, stub returns `NextFloat()=0.0` (dwell = 6.0 s) and `NextInt(2)=0`: `Tick(5.9)` → still `Idle`; `Tick(0.2)` → `Walk`, target waypoint ≠ start.
14. Walk from waypoint 1 (cx 112) to waypoint 0 (cx 72), speed 90: after `Tick(0.4)` → `CharacterCentreX == 76.0` (±0.01), `FacingSign == -1`; after a further `Tick(0.1)` → `Idle`, `CharacterCentreX == 72.0`, `WaypointIndex == 0`.
15. Walk rightwards sets `FacingSign == +1`.
16. `ForceState(Sitting)` → `Sitting`; a subsequent `SetScreen(Home)` returns to `Idle`.

**`LocalTimeNightWindowTests`** (22→6)
17. 23:00 → true · 05:59 → true · 06:00 → false · 21:59 → false · 22:00 → true.
18. Non-wrapping window (1→5): 03:00 → true, 06:00 → false.

**`RoomAnchorsTests`**
19. `ToPercent(10,249,204,204)` → (3.876, 44.544, 79.070, 36.494) ± 0.001.
20. `ToPercent(0,332,200,69)` → (0.000, 59.392, 77.519, 12.343) ± 0.001.
21. `ToPercent(1,184,204,204)` → (0.388, 32.916, 79.070, 36.494) ± 0.001.
22. `DioramaTop(1290, 2796)` → −636.87 ± 0.05.
23. `DioramaTop(1536, 2048)` → −1427.14 ± 0.05 (head clamp active).
24. `DioramaTop(1290, 1720)` → −1184.00 ± 0.05 (head clamp active).
25. Standing canvas Y invariant: `445 − 196 == 249` for idle/walk/selfie/thinking anchors.

**`CharacterAnimSOTests`** (Data-layer validation, mirrors the existing `DataValidationTests` style)
26. Every shipped `CharacterAnimSO`: `_frames.Length == _frameDurationsMs.Length`, no null frames, all durations > 0, `_fxTriggerFrame` in `[-1, frames.Length)`.
27. `RoomArtLibrarySO`: no null sprite/anim reference; FX arrays have exactly 3 entries each.

### Phase-4 gate evidence list
1. `TestResults.xml` from Unity's own runner showing **≥79 + new tests, 0 failures** (do **not** trust the MCP `RunCommand` success flag — it reports `UNEXPECTED_ERROR: User interactions are not supported` on success).
2. Screenshots at **1290×2796**, one per state: `idle`, `walk` (mid-stride, both facings), `selfie` (with sparkle visible), `thinking` (with dots), `sleeping` (with zzz, blanket over character), plus `sitting` forced. Capture via backbuffer `ReadPixels` from a Play-mode MonoBehaviour coroutine (the `PanelSettings.targetTexture` route did not work last session).
3. Loop-wrap verification: (a) EditMode tests 1–7 prove index wrap timing; (b) for each animation, capture the frame-0 render before and after one full cycle and assert a pixel-identical diff.
4. Console clean (0 errors, 0 warnings) after entering and exiting Play mode and running the full Home→TopicSelect→Creating→ScorePreview→Home loop.
5. `Game.Core` untouched: `git status --porcelain Assets/_Game/Scripts/Core` empty (or mtime listing), plus `Game.Core.asmdef` `noEngineReferences` still true.
6. `_retired/` contains exactly the 7 moved PNGs **with their original .meta/GUIDs**; `Game.unity` has no missing-reference warnings at any intermediate commit.

---

## 8. Implementation order (each step leaves the project compiling)

1. Create `_retired/`, `AssetDatabase.MoveAsset` the 7 clay sprites. Verify scene still resolves (no missing refs).
2. Add the `AssetPostprocessor` for `Assets/_Game/Art/Pixel/`; copy the 35 new PNGs in; verify import settings on 3 spot-checked files (room, a char frame, an FX sprite).
3. Create `PixelSprites.spriteatlasv2`; verify packing preview.
4. Add `Flipbook`, `LoopMode`, `AmbientState`, `IAmbientRandom`/`AmbientRandom`, `INightWindow`/`LocalTimeNightWindow`, `AmbientStateMachine`, `RoomAnchors` (pure C#, nothing wired yet).
5. Add `Game.Presentation` to `Game.Tests.asmdef`; write tests 1–25. **Green gate.**
6. Add `CharacterAnimSO` + `RoomArtLibrarySO` (Game.Data); author the 5 anim assets + the library asset; write tests 26–27. **Green gate.**
7. Add `FxSpritePool`.
8. Add `RoomDioramaView` + the diorama subtree; wire it into `UIRootController` (art library field, dynamic-atlas filter, `ShowScreen` hook, `Update` tick, night timer). Old per-screen room/character elements still present — harmless duplication for one step.
9. Strip the old path: delete `.char-sprite`/`.room-bg` from `Theme.uss`, remove `room-bg`/`character` from the 3 UXMLs, make the 3 screen roots transparent, shrink the 3 view constructors, delete the crossfade code and `HomeViewModel.CharacterPose`. Remove the now-unused `UIRootController` sprite fields and clean the scene YAML.
10. Apply the `CreatingScreen.uss` change (§6.3) — ORCHESTRATOR-APPROVED, apply it.
11. Capture the gate evidence (§7); update `STATUS.md`.

---

## 9. Risks / gotchas (from the STATUS archive)
- **Test runner:** MCP `RunCommand` reports `UNEXPECTED_ERROR: User interactions are not supported` when a script registers `TestRunnerApi` callbacks + Execute in one call **even though the run succeeds** — always verify via Unity's `TestResults.xml`.
- **Screenshots:** `PanelSettings.targetTexture` capture failed last session; use backbuffer `ReadPixels` + GameView texture. `PlayModeWindow.SetCustomRenderingResolution` **silently no-ops** from an editor `RunCommand` context — it must run inside the Play-mode loop from a MonoBehaviour coroutine.
- **TemplateContainer picking:** `Instantiate()` wrappers default to `PickingMode.Position` and, being full-screen, swallow every click. `StretchToFill` already sets `Ignore`; the new diorama wrapper and **every** diorama child must do the same.
- **TemplateContainer zero-height:** a wrapper whose only child is `position:absolute` collapses to 0 height — the diorama wrapper must be explicitly stretched (`StretchToFill`).
- **Dynamic atlas:** see §1.6 — without the custom filter the small FX sprites get bilinear-blurred.
- **`PlayerSettings.runInBackground = true`** is already set (Phase-4 first-playable deviation) — automation depends on it; do not revert.
- **Panel scale mode** is `ConstantPhysicalSize` with `referenceDpi 96`; absolute USS px == device px only because the editor reports ~96 dpi. Do not add new absolute-px layout to the diorama — it is all percentage/runtime-computed for exactly this reason.
- **Room bg is opaque PNG24** (no alpha) — do not let the importer force alpha-from-grayscale; `alphaSource = FromInput` handles it.

## 10. Out of scope
UI/HUD pixel restyle (next plan), sound, walk pathfinding beyond the 3 fixed waypoints, room variants/upgrades, a celebrate animation, an AFK-nap trigger, save/load of ambient state, offline catch-up, the `ConstantPhysicalSize` panel-scale fix, real-device profiling.
