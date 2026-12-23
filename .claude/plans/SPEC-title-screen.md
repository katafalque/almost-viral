<!-- Spec authored by unity-game-architect 2026-08-22; orchestrator-saved verbatim (architect has no Write). Orchestrator ruling on §13 blocking question: DESTRUCTIVE New Game as spec'd (plan itself specifies confirm-overwrite); logged open question, human may reverse at screenshot gate. -->


# SPEC: Title Screen ("Almost Viral") — PLAN-mechanics-campaign Stage 1, item 4

**Status:** ready for implementer. **Assemblies touched:** `Game.Presentation`, `Game.Tests`. **`Game.Core`: ZERO changes.** **Project settings: ZERO changes.**

---

## 1. Flow & scene architecture — decision

### 1.1 Decision: title is the first *screen* inside `Game.unity`. No new scene.

**Rejected: separate `Title.unity`.** Three reasons, in order of weight:

1. **It requires a project-settings change.** `SceneManager.LoadScene("Game")` needs the scene in the build list, which lives in `ProjectSettings/EditorBuildSettings.asset`. The task constraint forbids project-settings changes. This alone is decisive.
2. **It fights the established pattern.** Every screen in this project is a UXML instance parented to the one `UIDocument`, toggled by `SetVisible`, driven by `FlowStateMachine` + `ScreenKind`. A title screen is structurally identical to `TopicSelectScreen`. A second scene would need a second `UIDocument`, a second `PanelSettings` reference, and a cross-scene intent channel (static field) for Continue-vs-New — three new mechanisms to replace one existing one.
3. **Asset memory is a non-argument here.** The only title-exclusive assets are two textures: `258×559×4 B = 576.9 KB` + `157×65×4 B = 40.8 KB` ≈ **0.62 MB** resident RGBA32. That is well under the noise floor on any iOS/Android target. Conversely, a separate scene would keep the *room* diorama art unloaded during title — but that art is already loaded via `RoomArtLibrarySO` serialized references on the `UIRootController`, so it would load on `Game.unity` load anyway.

**The two real risks of title-in-scene are the clock and autosave, and both are solved by deferring session construction** (§1.2). They are not solved by "the clock happens not to matter" hand-waving — `GameBootstrap.Update` currently calls `Facade.Advance` unconditionally, and `SaveController.OnApplicationPause` currently writes unconditionally. Both are changed below.

### 1.2 Deferred session start (the core restructure)

Today (`GameBootstrap.Awake`): load save → build `SimulationFacade` → `Update` advances the clock forever. `UIRootController.Start` then reads `_bootstrap.Facade` and rebuilds the feed.

New model — **`GameBootstrap.Awake` no longer loads or simulates anything**:

| Phase | What exists | Clock | Autosave |
|---|---|---|---|
| `GameBootstrap.Awake` | `Profile`, `Config`, `topicDefs`, `knownTopicIds`, `SaveService`, `HasSaveAtBoot` snapshot. **`Facade == null`.** | not running (no facade) | disabled (`_facade == null` short-circuits `DoSave`) |
| `UIRootController.Start` | all views built incl. Title; `ShowScreen(Title)`; `Machine.ChangeState(new TitleFlowState(this))` | not running | disabled |
| On title, any duration | unchanged | not running | **disabled — app pause/quit writes nothing** |
| `ContinueGame()` / `StartNewGame()` | `Facade` constructed, `SessionStarted` fires | **starts on the next `Update`** | enabled from this frame |

`SimulationFacade`'s ctor calls `GameClock.RestoreTo(state.ClockTotalTicks)`, which throws unless `TotalTicks == 0` — so the facade must be built exactly once, which the `_gameplayEntered` guard (§6.4) enforces.

**Offline catch-up is still absent** (Stage 4 owns it). Deferring facade construction does not change that: the clock resumes at the saved tick, and wall-clock time spent on the title screen is simply not simulated. That is the same behaviour as today, not a regression.

### 1.3 `ScreenKind` gains `Title`, `AmbientStateMachine` is untouched

Append `Title` **last** in the `ScreenKind` enum (no existing value shifts; `AmbientStateMachineTests` uses named members only, so its 5 tests are unaffected).

`AmbientStateMachine.ReevaluateContext()` has a bare `else // Home, not night` branch — passing it `Title` would silently start the character walking. **Do not modify `AmbientStateMachine`.** Instead, guard the call site:

```
UIRootController.ShowScreen(ScreenKind kind):
    TitleView.SetVisible(kind == ScreenKind.Title)
    HomeView.SetVisible(kind == ScreenKind.Home)
    ... (unchanged for the other three)
    bool inGame = kind != ScreenKind.Title
    _diorama.SetVisible(inGame)
    HudView.SetVisible(inGame)
    if (inGame) _ambient.SetScreen(kind)
```

`UIRootController.Update` likewise skips `HudView/HomeView/_ambient/_diorama` ticks while `Machine.Current is TitleFlowState` (track a `bool _inTitle` set by `ShowScreen`); it ticks `TitleView` only in that case.

---

## 2. Exact behavior table

`HasSave` = `SaveService.HasSave` (delegates to `File.Exists(persistentDataPath/savegame.json)`), **snapshotted once in `GameBootstrap.Awake`** into `HasSaveAtBoot` and never re-probed from a per-frame path.

| # | Trigger | Precondition | Behavior |
|---|---|---|---|
| B1 | App launch | — | Title screen shown. No save is read, no `GameState` exists, clock not running. |
| B2 | Continue button | `HasSave == true` | Visible + enabled. Tap → `bootstrap.ContinueGame()` → `SaveService.Load(Config, knownTopicIds)` → facade built from `result.State` if `Outcome == Loaded`, else from a fresh state (existing fallback + `Debug.LogWarning`, unchanged) → `SessionStarted` → gameplay. |
| B3 | Continue button | `HasSave == false` | **Hidden** (`display: none`), not disabled. The footer is a bottom-anchored flex column, so the stack reflows; New Game becomes the only primary action. Rationale: a dead control on a fresh install teaches nothing and adds a "why can't I press this" moment; hiding removes the question. |
| B4 | New Game button | `HasSave == false` | Tap → **no dialog** → `bootstrap.StartNewGame()` → gameplay. |
| B5 | New Game button | `HasSave == true` | Tap → confirm dialog opens. **No state is touched yet.** |
| B6 | Confirm dialog → "Erase & Start" | — | Dialog closes → `bootstrap.StartNewGame()` → gameplay. |
| B7 | Confirm dialog → "Cancel" **or** tap on scrim | — | Dialog closes. Nothing else happens. Save untouched. |
| B8 | Settings button | any | Settings overlay opens (scrim + panel). Title motion keeps running behind it. |
| B9 | Settings → sound row | any | Toggles `_soundOn`; label text swaps `Sound: On` ⇄ `Sound: Off`; writes `PlayerPrefs.SetInt("av.settings.sound_on", v)` + `PlayerPrefs.Save()`. **Has no audible effect** — the project has no audio, and sound is campaign-wide out of scope. |
| B10 | Settings → Close / scrim tap | — | Overlay closes. |
| B11 | `OnApplicationPause(true)` / `OnApplicationQuit` **while on title** | — | `SaveController.DoSave` returns immediately (`_facade == null`). **Existing save file byte-identical.** |
| B12 | `OnApplicationPause` / autosave triggers **after session start** | — | Exactly today's behaviour (T1–T4, throttle unchanged). |

### 2.1 New Game overwrite mechanism — decision

**Chosen: write a fresh valid save immediately via `SaveService.Save(freshState, Config)` (which uses `WriteAtomic`). Do not delete, do not `MoveToBackup`.**

Sequence inside `StartNewGame()`:
1. `GameState fresh = NewGameFactory.CreateFreshState(_seed, Profile)`
2. `Facade = new SimulationFacade(fresh, Config, Profile, topicDefs)`
3. `try { SaveService.Save(fresh, Config); } catch (IOException ex) { Debug.LogWarning(...) }` — a failed write must not block entering the game.
4. `IsSessionActive = true; SessionStarted?.Invoke();`

Why not the alternatives:

- **`MoveToBackup()` then fresh** — this is exactly the "new game masquerading as corruption" failure the task warns about. `MoveToBackup` is the *corruption* signal in Stage 0 (`SaveService.Corrupt()` is its only caller). Using it for a deliberate New Game would destroy the user's forensic `.bak` from any real prior corruption and would make `.bak` ambiguous forever.
- **Delete the file** — `ISaveFileStore` has no `Delete`; adding one is a `Game.Core` change for no benefit, and it opens a window where a crash before the first autosave leaves the player with no file at all.
- Immediate-fresh-write is atomic, needs zero new API, and leaves the disk in a state that loads cleanly as `Outcome == Loaded` on the very next launch.

**Consequence to accept explicitly: the previous save is unrecoverable after confirm.** That is what the dialog's wording promises. See §9 open question.

`HasSaveAtBoot` stays `true` after New Game (a save now exists) — correct, and only matters if a return-to-title path is ever added.

### 2.2 Settings persistence — decision

**`PlayerPrefs`, key `av.settings.sound_on` (int, default `1`).**

Justification: the alternative is a field on `GameState`, which forces a v1→v2 schema migration + `SaveCodec` changes + `SaveMigrations` entry — real cost and real risk for a placeholder that controls nothing. Stage 2 already owns the v1→v2 migration budget (cash + gear) and should not have to carry a cosmetic toggle. `PlayerPrefs` is per-device, outside the save envelope, survives New Game (correct — it is a device preference, not progress), and is trivially deleted later. Read once when the title view is constructed; write only on tap.

**Version label:** `"v" + Application.version` (reads `PlayerSettings.bundleVersion` at runtime — reading it is not a settings change). Rendered inside the **settings panel**, per the plan's literal grouping ("a small settings stub (sound toggle placeholder, version label)"). See §9 flag if the human wants it on the title footer instead — that is a 2-line move.

---

## 3. Title screen layout (UI Toolkit)

### 3.0 Density contract

`GamePanelSettings`: `ScaleMode = ScaleWithScreenSize`, reference `1290×2796`, `ScreenMatchMode = MatchWidthOrHeight`, `Match = 1` → **panel height is always 2796 UI px; panel width = 2796 × (screenW/screenH)**.

"Pixel-native" in this spec means **1 texel = exactly 5 UI px**, identical to the contract the shipped pixel reskin uses (`Theme.uss` header). Device-pixel integrality is a property of the panel scaler and is already non-integer on non-1290×2796 devices for the entire existing UI — this spec does not change that and does not attempt to.

### 3.1 Element tree — `Assets/_Game/UI/TitleScreen.uxml`

```
<ui:Style src="Theme.uss" />
<ui:Style src="TitleScreen.uss" />
#title-root                .screen .title-screen
├─ #title-keyart           .title-keyart            (picking Ignore)
│   ├─ #title-fx-layer     .title-fx-layer          (picking Ignore)   ← FxSpritePool host
│   └─ #title-wordmark     .title-wordmark          (picking Ignore)
├─ #title-footer           .title-footer
│   ├─ #continue-button    Button .btn-hit .title-btn-hit
│   │   └─ VisualElement   .btn .btn-primary   (picking Ignore)
│   │       └─ Label "Continue"      .btn__label   (picking Ignore)
│   ├─ #new-game-button    Button .btn-hit .title-btn-hit
│   │   └─ VisualElement   .btn .btn-secondary (picking Ignore)
│   │       └─ Label "New Game"      .btn__label   (picking Ignore)
│   └─ #settings-button    Button .btn-hit .title-btn-hit--small
│       └─ VisualElement   .btn .btn-secondary (picking Ignore)
│           └─ Label "Settings"      .btn__label   (picking Ignore)
├─ #confirm-overlay        .title-overlay           (display:none)
│   ├─ #confirm-scrim      .scrim                   (picking Position — must swallow taps)
│   └─ #confirm-panel      .sheet .title-dialog
│       ├─ Label "Start a new game?"                .title-dialog__title
│       ├─ Label "<destructive copy, §3.5>"         .title-dialog__body
│       └─ #confirm-row    .title-dialog__row
│           ├─ #confirm-cancel  Button .btn-hit .title-dialog__btn  → .btn .btn-secondary
│           └─ #confirm-accept  Button .btn-hit .title-dialog__btn  → .btn .btn-primary
└─ #settings-overlay       .title-overlay           (display:none)
    ├─ #settings-scrim     .scrim
    └─ #settings-panel     .sheet .title-dialog
        ├─ Label "SETTINGS"           .section-label
        ├─ #sound-button   Button .btn-hit .title-dialog__btn → .btn .btn-secondary
        │                                  └─ Label #sound-label "Sound: On"
        ├─ Label #version-label "v0.1" .title-version
        └─ #settings-close Button .btn-hit .title-dialog__btn → .btn .btn-secondary
```

The `.btn-hit` (interactive, `PickingMode.Position`) wrapping an inert `.btn` chrome child (`picking-mode="Ignore"`) is the project's proven pattern — do not deviate; it is what gives every control a 132 UI px (44 pt @3x) tap target while the sprite stays at its native 120 px.

### 3.2 Key art — exact scaling rules

```css
.title-screen {
    background-color: var(--color-title-bleed); /* §5.3: sampled from title_keyart.png pixel (0,0) */
}

.title-keyart {
    position: absolute;
    top: 0;
    left: 50%;
    translate: -50% 0;
    width: 1290px;              /* 258 × 5 */
    height: 2795px;             /* 559 × 5 */
    background-image: url("/Assets/_Game/Art/UIPixel/title_keyart.png");
    background-size: 1290px 2795px;   /* explicit — `auto` would render at native 258×559 */
    background-repeat: no-repeat;
    background-position: center center;
}
```

**Why fixed 5x and not `background-size: cover`:** the panel is 2796 UI px tall; cover-fitting 559 px of texture into 2796 is a `5.0018×` vertical scale. Under `FilterMode.Point` that produces exactly one 6-px-tall texel row somewhere in the image — invisible in the coral gradient, glaringly visible if it lands on the phone's gold bezel. Integer 5x is non-negotiable.

**Aspect behaviour (documented, accepted):**

| Device aspect | Panel UI width | Result |
|---|---|---|
| 19.5:9 (1290×2796 reference) | 1290 | exact fit, 1 UI px of bleed color at the bottom |
| 20:9 (1080×2400 etc.) | 1258 | poster **cropped** 16 UI px per side — poster edge only, nothing composed there |
| 4:3 tablet portrait (1640×2360) | 1943 | poster **letterboxed**, 326 UI px of `--color-title-bleed` per side |

Letterboxing on ≥4:3 panels shows a faint seam where the flat fill meets the poster's vignette. **This is accepted for Stage 1** — tablets are not the target and a gradient bleed asset would require the sprite-artist, who is explicitly out of scope here. The existing `ResponsiveAspect.Bind` (`.compact` at ≤4:3) is the hook if a later pass wants tablet-specific treatment; **do not** bind it on the title screen now (no `.compact` rules are specified, so binding would be dead code).

### 3.3 Wordmark placement

The wordmark is a **child of `#title-keyart`**, not of the panel, so it stays locked to the poster's composition when the poster crops laterally.

The approved reference `mock2_3_routeA_halo.png` was measured at 5x. The original `wm2_routeA.png` was `155×63`; the shipped halo variant is `157×65` — a 1 px cream dilation on every side — so the halo bbox origin is `(51−1, 44−1) = (50, 43)` native. Confirmed by measurement of the mock (glyph bbox left ≈ 249 device px ≈ 49.8 native; top ≈ 213 device px ≈ 42.6 native).

```css
.title-wordmark {
    position: absolute;
    left: 250px;                /* 50 × 5 */
    top: 215px;                 /* 43 × 5 */
    width: 785px;               /* 157 × 5 */
    height: 325px;              /* 65 × 5 */
    background-image: url("/Assets/_Game/Art/UIPixel/title_wordmark.png");
    background-size: 785px 325px;
    background-repeat: no-repeat;
}
```

Checks: right margin `1290 − (250+785) = 255` vs left `250` — a deliberate 5 UI px (1 native px) left bias, forced by the odd `258−157 = 101` gutter, and exactly what the approved mock shows. Bottom edge lands at `540` UI px = `108` native, comfortably inside the 157-native reserved wordmark band.

**Verification gate:** capture the title at 1290×2796 and pixel-diff the region `x∈[250,1035], y∈[215,540]` against `mock2_3_routeA_halo.png` with motion frozen at `t=0`. It must be identical. **If the measurement disagrees with these numbers, the mock wins** — adjust `left`/`top` and record the correction.

### 3.4 Footer button stack

```css
.title-footer {
    position: absolute;
    left: 0; right: 0; bottom: 0;   /* no top/height → grows upward from the bottom */
    flex-direction: column;
    align-items: center;
    padding-bottom: 130px;          /* clears the ~102 UI px home-indicator band */
}
.title-btn-hit          { width: 720px; margin-bottom: 60px; }   /* 144 native */
.title-btn-hit--small   { width: 400px; margin-bottom: 0; }      /*  80 native */
.title-btn-hit > .btn,
.title-btn-hit--small > .btn { width: 100%; }
```

`.btn-hit` supplies `min-height: 132px`; `.btn` supplies `height: 120px` and the 9-sliced sprite. The kit buttons are `96×24` native with `8/8/8/8` slices at `-unity-slice-scale: 5px`, so a 720 px width stretches only the middle band — the correct, sanctioned use of that art.

**Vertical budget (UI px from panel bottom), save present:**

| Element | Occupies | Native y (poster) |
|---|---|---|
| padding | 0 – 130 | — |
| `#settings-button` | 130 – 262 | 507 – 533 |
| gap | 262 – 322 | — |
| `#new-game-button` | 322 – 454 | 468 – 494 |
| gap | 454 – 514 | — |
| `#continue-button` | 514 – 646 | **430** – 456 |

Stack top at 646 UI px from bottom → `(2795 − 646)/5 = 429.8` native, i.e. **39 native px of clearance** below the poster's reserved-zone boundary at native y = 391. ✅
First-run (Continue hidden) reflows the stack down; top lands at native y ≈ 468 — deeper into the calm zone, still correct.

### 3.5 Dialogs

```css
.title-overlay  { position: absolute; left:0; top:0; right:0; bottom:0; display: none; }
.title-dialog {
    position: absolute;   /* overrides .sheet's left:0/right:0/bottom:0 */
    left: 100px; right: 100px;
    top: 50%; translate: 0 -50%;
    bottom: auto;
    padding: 100px;
    align-items: center;
}
.title-dialog__title { font-size: var(--font-title); color: var(--color-text-primary);
                       -unity-font-style: bold; margin-bottom: var(--space-20); }
.title-dialog__body  { font-size: var(--font-caption); color: var(--color-text-secondary);
                       white-space: normal; -unity-text-align: middle-center;
                       margin-bottom: var(--space-32); }
.title-dialog__row   { flex-direction: row; }
.title-dialog__btn   { width: 420px; margin-left: 30px; margin-right: 30px; }
.title-dialog__btn > .btn { width: 100%; }
.title-version       { font-size: var(--font-caption); color: var(--color-text-secondary);
                       margin-top: var(--space-16); margin-bottom: var(--space-16); }
```

`.sheet` + `.title-dialog` on the same element: `TitleScreen.uss` is listed **after** `Theme.uss` in the UXML, so its equal-specificity rules win — the same override mechanism `HomeScreen.uss` already uses for `.home-screen__sheet { top: 58.8%; }`. Explicitly reset `bottom: auto` (`.sheet` sets `bottom: 0`, which would otherwise fight `top: 50%`).

**Required confirm copy (destructive, verbatim):**
- Title: `Start a new game?`
- Body: `This erases your current save — every follower, post, and unlock. This cannot be undone.`
- Left button (`.btn-secondary`): `Cancel`
- Right button (`.btn-primary`): `Erase & Start`

Cancel-left / destructive-right matches platform convention. Scrim tap = Cancel: `#confirm-scrim.RegisterCallback<PointerDownEvent>(_ => model.CancelNewGame())`. The scrim keeps `PickingMode.Position` (default) so it blocks taps on the footer beneath — **do not** apply the `StretchToFill` Ignore treatment to it.

---

## 4. Title motion (juice, reinterpreted for a baked poster)

The plan's "character blink loop" assumed a sprite with frames. `keyart2_3.png` is a single baked opaque poster with the character, the phone, and decorative hearts all flattened — there is no blink frame and generating one is sprite-artist work, which is out of scope. Reinterpreted as three ambient effects, none of which needs a new asset.

All three are driven from `TitleScreenView.Tick(float dt)` off a single `float _elapsed` accumulator (called from `UIRootController.Update` only while `_inTitle`). All motion math is extracted into a pure static `Game.Presentation.Views.TitleMotion` so it is EditMode-testable.

### M1 — Wordmark stepped bob (the primary, most visible effect)

Pixel art steps; it does not slide. The offset is quantized to whole native pixels (multiples of 5 UI px), giving 5 discrete positions.

```
A = 10 UI px (2 native px), T = 3.2 s
raw    = A * sin(2π * t / T)
offset = ((int)(raw / 5f + (raw >= 0 ? 0.5f : -0.5f))) * 5     // round-half-away-from-zero, NOT Mathf.RoundToInt (banker's rounding)
```

Applied as `#title-wordmark.style.translate = new StyleTranslate(new Translate(0, offset, 0))`. **Assign only when the quantized value changes** (≈4 assignments/second max). `Translate`/`StyleTranslate` are structs — zero GC.

Worked examples:

| t (s) | sin | raw | **offset (UI px)** |
|---|---|---|---|
| 0.0 | 0.0000 | 0.000 | **0** |
| 0.1 | 0.19509 | 1.951 | **0** |
| 0.4 | 0.70711 | 7.071 | **5** |
| 0.8 | 1.0000 | 10.000 | **10** |
| 1.6 | 0.0000 | 0.000 | **0** |
| 2.4 | −1.0000 | −10.000 | **−10** |
| 3.2 | 0.0000 | 0.000 | **0** |

### M2 — Drifting pixel hearts

**Reuse `FxSpritePool` verbatim.** `RoomAnchors.RoomW = 258` and `RoomAnchors.RoomH = 559` are *numerically identical* to the key art's native dimensions — so `FxSpritePool`'s percent-of-parent math maps native poster coordinates 1:1 onto `#title-fx-layer` (which is `position:absolute; left:0;top:0;right:0;bottom:0` inside the 1290×2795 keyart element). Construct it as `new FxSpritePool(fxLayer)` in the view ctor (prewarm 8 allocates once at Start; hard cap 12; `Tick` never calls `new`).

> Implementer: add a comment at the construction site noting this is a *deliberate reuse of a numeric coincidence* (`RoomAnchors` 258×559 == key art 258×559). **Do not modify `RoomAnchors`.**

Sprites: reuse the already-serialized `UIRootController._heartBurstFrames` (`Assets/_Game/Art/Pixel/UI/fx_heart_burst_01..03`, imported as Sprites by the postprocessor). Use the **single frame that reads as a complete heart at rest** — visually check the three PNGs, expected to be index 1 (`_02`); hardcode the index with a comment. Do **not** use `SpawnFlipbook` — those three frames are a burst grow/shrink sequence and would read as popping, not floating.

Spawn cadence: one heart every **1.4 s**, cycling a fixed 6-entry table (`index = _spawnCount++ % 6`). **No RNG** — deterministic so gate screenshots are reproducible and there is zero allocation. Steady state ≈ 2.3 concurrent hearts, far under the cap.

Spawn table (native poster px, **centre** coords) — all in the open coral field, clear of the wordmark rect (x 50–207, y 43–108), the phone/character block (≈ x 48–209, y 185–389) and the button zone (y ≥ 391 at the composition level; buttons themselves start at native y 430):

| i | (x, y) |
|---|---|
| 0 | (28, 400) |
| 1 | (232, 380) |
| 2 | (44, 300) |
| 3 | (216, 320) |
| 4 | (18, 340) |
| 5 | (240, 430) |

`Spawn(heartSprite, x, y, lifetimeSeconds: 3.2f, driftRoomPx: new Vector2(0f, -70f), scaleInSeconds: 0.35f, fadeOutSeconds: 1.2f, scaleInStartScale: 0.4f, useBackEaseScaleIn: false)`.

Drift is `EaseOutCubic`-interpolated inside `FxSpritePool`, i.e. sub-pixel. **This is a deliberate, precedented exception to the integer-pixel rule** — the shipped room ambient FX (sparkle/thought/zzz) already drift this way and passed their gate; a 28-px heart at 5x with a <1 device-px edge jitter is invisible, while the wordmark and the poster (M1/M3) are large and high-contrast, so those are held strictly to integer stepping.

### M3 — Key-art breath (tint, not scale)

**Scaling the poster is forbidden** — any non-integer scale smears all 144 k texels at once. Instead, oscillate `-unity-background-image-tint-color` on `#title-keyart` only (never the wordmark, never the buttons). Zero geometry change, zero smearing, no extra element.

```
T = 6.0 s
u    = 0.5f - 0.5f * cos(2π * t / T)          // 0..1, exactly 0 at t = 0
step = ((int)(u * 32f + 0.5f)) / 32f          // 33 quantized levels
g    = (byte)(255 - (int)(5f  * step + 0.5f))
b    = (byte)(255 - (int)(13f * step + 0.5f))
tint = new Color32(255, g, b, 255)
```

Assign only when `(g,b)` changes (≤ ~11 assignments/second). `Color32`/`StyleColor` are structs — zero GC. `u = 0` at `t = 0` guarantees **the poster renders exactly as approved on the first frame and in any `t=0` gate screenshot**.

Worked examples:

| t (s) | cos | u | step | **g** | **b** |
|---|---|---|---|---|---|
| 0.0 | 1.0000 | 0.0000 | 0.00000 | **255** | **255** |
| 0.75 | 0.70711 | 0.14645 | 0.15625 | **254** | **253** |
| 1.5 | 0.0000 | 0.50000 | 0.50000 | **252** | **248** |
| 3.0 | −1.0000 | 1.00000 | 1.00000 | **250** | **242** |
| 6.0 | 1.0000 | 0.0000 | 0.00000 | **255** | **255** |

M3 is subtle by design (≈2 % warm breath). **Escalation lever if the human wants more life at the screenshot gate:** raise M1 amplitude `A` to 15, drop M2 cadence to 1.0 s, raise M3's `b` delta to 26. All three are single constants in `TitleMotion`.

### Motion budget

Per frame while on title: 1 sine, 1 cosine, ≤3 style assignments, plus `FxSpritePool.Tick` over ≤3 active entries. **Zero allocations** — pooled elements, pooled wrappers, struct-only style values, no `Random`, no `List` growth.

---

## 5. Asset import contract

### 5.1 Files

| Source (staged) | Destination | Native |
|---|---|---|
| `.claude/plans/review/title-screen/keyart2/keyart2_3.png` | `Assets/_Game/Art/UIPixel/title_keyart.png` | 258×559, opaque |
| `.claude/plans/review/title-screen/wordmark2/wm2_routeA_halo.png` | `Assets/_Game/Art/UIPixel/title_wordmark.png` | 157×65, transparent |

### 5.2 Import as **Default (Texture2D)**, not Sprite

`Assets/_Game/Art/UIPixel/` exists precisely because `PixelArtImportPostprocessor` watches `Assets/_Game/Art/Pixel/` and force-reverts everything there to `TextureImporterType.Sprite` — and the Unity 6.5 defect found during PLAN-ui-pixel Phase 2 is that **`-unity-slice-*` silently no-ops when a USS `background-image` resolves to a Sprite sub-asset**. Neither title texture is 9-sliced, so that defect does not bite here directly; import them as Default anyway to keep the folder's single rule intact (all 15 existing kit textures there are plain Texture2D) and to keep them outside the postprocessor's reach.

Settings for both:

| Setting | Value |
|---|---|
| Texture Type | Default |
| **Non-Power of 2** | **None** ← critical; the Default-type default can rescale 258×559 → 256×512 and destroy the pixel grid |
| Filter Mode | Point (no filter) |
| Compression | None (Uncompressed) |
| Generate Mip Maps | off |
| Wrap Mode | Clamp |
| sRGB (Color Texture) | on |
| Alpha Source | Input · `alphaIsTransparency` on for the wordmark |
| Read/Write | off |
| Max Size | 1024 |
| iPhone / Android overrides | `overridden = true`, `RGBA32`, Uncompressed, Max Size 1024 |

**Verify after import:** `AssetDatabase.LoadAssetAtPath<Texture2D>(...)` reports `width==258, height==559` and `width==157, height==65`. If not, NPOT is wrong.

Resident cost: 576.9 KB + 40.8 KB ≈ **0.62 MB**.

`UIRootController.Awake`'s dynamic-atlas `customFilter` already rejects non-Point textures, and both are far over `m_MaxSubTextureSize = 64`, so neither is ever atlas-blitted. No panel-settings change needed.

### 5.3 `--color-title-bleed`

Sample the **exact RGB of pixel (0,0)** of `title_keyart.png` (top-left corner of the poster's vignette) and add it to `Theme.uss` `:root` as `--color-title-bleed: #RRGGBB;`. **Do not eyeball it** — read the pixel. Record the value in the phase report. It is the only new token this spec adds to `Theme.uss`; add nothing else there.

---

## 6. Save-system integration — exact call sequences

### 6.1 `GameBootstrap` (rewritten `Awake`, new public surface)

```csharp
public event Action SessionStarted;             // fired once, after Facade is valid
public bool IsSessionActive { get; private set; }
public bool HasSaveAtBoot { get; private set; }
public SimulationFacade Facade { get; private set; }   // null until a session starts
public LoadResult ContinueGame();               // no-op + returns default if IsSessionActive
public void StartNewGame();                     // no-op if IsSessionActive
```

`Awake()`:
1. `Profile = _creatorProfile.ToCore(); Config = _balanceConfig.ToCore();`
2. build `_topicDefs` + `_knownTopicIds` (unchanged loop, stored as fields)
3. build `FileSaveFileStore` + `SaveService` (unchanged)
4. `HasSaveAtBoot = SaveService.HasSave;`
5. **stop.** No `Load`, no facade, `IsSessionActive = false`.

`ContinueGame()`:
1. `LoadResult result = SaveService.Load(Config, _knownTopicIds);`
2. `GameState state = result.Outcome == SaveLoadOutcome.Loaded ? result.State : NewGameFactory.CreateFreshState(_seed, Profile);`
3. `Facade = new SimulationFacade(state, Config, Profile, _topicDefs);`
4. existing `Debug.LogWarning` for non-`Loaded` outcome + each `result.Warnings` entry — **unchanged wording**
5. `IsSessionActive = true; SessionStarted?.Invoke(); return result;`

`StartNewGame()`: exactly §2.1's four steps.

`Update()`: `if (IsSessionActive) Facade.Advance(Time.deltaTime);`

`CreateFreshState()` moves out of `GameBootstrap` into `NewGameFactory` (§6.3) so it is testable.

### 6.2 `SaveController` (trigger gating)

`Start()`: keep the null-bootstrap warning; then
```
_saveService = _bootstrap.SaveService;
_config      = _bootstrap.Config;
_bootstrap.SessionStarted += OnSessionStarted;
if (_bootstrap.IsSessionActive) OnSessionStarted();   // defensive, ordering-proof
```
`OnSessionStarted()`: `_facade = _bootstrap.Facade;` then subscribe `PostPublished` (T1) / `DayAdvanced` (T2), set `_subscribed = true`.
`OnDestroy()`: unsubscribe `SessionStarted` **and** T1/T2.
`OnApplicationPause(bool)` / `OnApplicationQuit()`: **add an explicit `if (_facade == null) return;` guard before `ForceSave()`** — `DoSave`'s existing null check already short-circuits, but the explicit guard is what makes B11 self-documenting and reviewable, and it prevents `ForceSave` from mutating `_lastAutosaveUnscaledTime` for a write that never happens.

`SaveService.Save` now has exactly two call sites: `SaveController.DoSave` and `GameBootstrap.StartNewGame`. There is no third writer.

### 6.3 New pure class — `Game.Presentation.NewGameFactory`

```csharp
public static class NewGameFactory
{
    public static GameState CreateFreshState(int seed, CreatorProfile profile);
}
```
Returns `new GameState { Seed = seed, Followers = profile.StartingFollowers }` — every other field keeps its `GameState` initializer default (`SchemaVersion = 1`, `NextPostIndex = 0`, `ClockTotalTicks = 0`, empty `Posts`, empty `RecentTopicIds`). No `UnityEngine` reference; lives in `Game.Presentation` (not `Game.Core` — the constraint forbids Core changes, and Presentation is EditMode-testable).

### 6.4 `UIRootController` restructure

`Start()`:
- unchanged: topic dictionaries (they come from `_bootstrap.TopicCatalog`, not the facade), `Home`/`Hud` VM construction, `BuildViews()`
- **removed from `Start`/`BuildViews`**: `Facade = _bootstrap.Facade`, `BindFacadeEvents()`, `RebuildFeedFromSave()`, `Hud.SetFollowers(...)`, `HomeView.TickDuration = ...`, `_ambient.SetNight(...)`
- **added**: `_bootstrap.SessionStarted += EnterGameplay;`
- ends with `ShowScreen(ScreenKind.Title); Machine = new FlowStateMachine(); Machine.ChangeState(new TitleFlowState(this));`

`EnterGameplay()` — guarded `if (_gameplayEntered) return; _gameplayEntered = true;`:
1. `Facade = _bootstrap.Facade; Cfg = _bootstrap.Config; Profile = _bootstrap.Profile;`
2. `HomeView.TickDuration = (float)Facade.Clock.RealSecondsPerTick;`
3. `BindFacadeEvents();`
4. `RebuildFeedFromSave();`
5. `_ambient.SetNight(_nightWindow.IsNight(DateTime.Now) || _debugForceNight);`
6. `Hud.SetFollowers(Facade.State.Followers, 0);`
7. `Machine.ChangeState(new HomeFlowState(this));`

**Stale feed VMs after New Game: structurally impossible.** `EnterGameplay` runs at most once per app run (guard), and there is no return-to-title path in Stage 1 — so `_postVmsByIndex`, `HomeViewModel`, and the card pool are only ever populated once, after the state is already decided. Additionally `RebuildFeedFromSave` early-returns on `Posts.Count == 0`, so a fresh state produces an empty feed regardless. See §9 for the cleanup hook a future return-to-title would need.

`OnDestroy`: unsubscribe `SessionStarted`.

### 6.5 Clock start point

The clock takes its first step on the **first `GameBootstrap.Update` after `SessionStarted`**. Nothing accumulates while on title (`_accumulatedSeconds` lives in a `GameClock` that does not yet exist).

---

## 7. New / changed files

**New (Presentation):**
- `Scripts/Presentation/Flow/TitleFlowState.cs` — `Enter() => _ctrl.ShowScreen(ScreenKind.Title);`, empty `Exit`/`Tick`
- `Scripts/Presentation/Flow/TitleMenuModel.cs` — pure, engine-free (§8)
- `Scripts/Presentation/NewGameFactory.cs`
- `Scripts/Presentation/Views/TitleScreenView.cs` — UQuery once in ctor, owns `TitleMenuModel`, `FxSpritePool`, `_elapsed`, `SetVisible`, `Tick`; exposes `event Action ContinueRequested, NewGameRequested`
- `Scripts/Presentation/Views/TitleMotion.cs` — pure static motion math
- `UI/TitleScreen.uxml`, `UI/TitleScreen.uss`
- `Art/UIPixel/title_keyart.png`, `Art/UIPixel/title_wordmark.png`

**Changed:**
- `Views/ScreenKind.cs` — append `Title`
- `GameBootstrap.cs` — §6.1
- `Saves/SaveController.cs` — §6.2
- `UIRootController.cs` — §6.4 + `[SerializeField] VisualTreeAsset _titleScreenAsset` + `ShowScreen`/`Update` guards
- `Views/HudBarView.cs` — store `_root`, add `SetVisible(bool)`
- `Room/RoomDioramaView.cs` — add `SetVisible(bool)` toggling `_wrapper.style.display`
- `UI/Theme.uss` — add `--color-title-bleed` to `:root`. **Nothing else.**
- `Game.unity` — assign `_titleScreenAsset` on `UIRootController`

**Untouched:** all of `Game.Core`, `AmbientStateMachine`, `RoomAnchors`, `FxSpritePool`, `HeartBurstPool`, `Easing`, every existing ViewModel, every existing test file, every `ProjectSettings/*`.

---

## 8. Public API of the testable pieces

```csharp
namespace Game.Presentation.Flow
{
    public sealed class TitleMenuModel                      // no UnityEngine reference
    {
        public TitleMenuModel(bool hasSave);
        public bool HasSave { get; }
        public bool ContinueEnabled { get; }                // == HasSave
        public bool ConfirmDialogVisible { get; }
        public event Action ContinueRequested;
        public event Action NewGameRequested;
        public event Action<bool> ConfirmDialogVisibilityChanged;
        public void SetHasSave(bool hasSave);
        public void TapContinue();                          // no-op when !HasSave
        public void TapNewGame();                           // HasSave ? open dialog : raise NewGameRequested
        public void ConfirmNewGame();                       // no-op when !ConfirmDialogVisible
        public void CancelNewGame();                        // no-op when !ConfirmDialogVisible
    }
}

namespace Game.Presentation.Views
{
    public static class TitleMotion
    {
        public const float WordmarkBobPeriodSeconds = 3.2f;
        public const float WordmarkBobAmplitudeUiPx = 10f;
        public const float BreathPeriodSeconds = 6.0f;
        public const float HeartSpawnIntervalSeconds = 1.4f;
        public const int   HeartSpawnPointCount = 6;

        public static int   WordmarkBobOffsetUiPx(float elapsedSeconds);
        public static float BreathU(float elapsedSeconds);
        public static void  KeyartTintBytes(float elapsedSeconds, out byte g, out byte b);
        public static void  HeartSpawnPoint(int spawnIndex, out float nativeX, out float nativeY);
    }
}
```

---

## 9. Test cases (EditMode, `Game.Tests`) — 14 new, existing 135 untouched

**`TitleMenuModelTests`**

| # | Name | Arrange → Act → Expect |
|---|---|---|
| T1 | `NoSave_ContinueDisabled_NoDialog` | `new TitleMenuModel(false)` → `ContinueEnabled == false`, `ConfirmDialogVisible == false` |
| T2 | `HasSave_ContinueEnabled` | `new TitleMenuModel(true)` → `ContinueEnabled == true` |
| T3 | `NoSave_TapNewGame_StartsImmediately` | `TapNewGame()` → `NewGameRequested` fired **once**, `ConfirmDialogVisible == false` |
| T4 | `HasSave_TapNewGame_OpensConfirmOnly` | `TapNewGame()` → `NewGameRequested` fired **0** times, `ConfirmDialogVisible == true`, `ConfirmDialogVisibilityChanged(true)` fired once |
| T5 | `HasSave_Confirm_StartsNewGameOnce` | `TapNewGame(); ConfirmNewGame()` → `NewGameRequested` **1**, `ConfirmDialogVisible == false` |
| T6 | `HasSave_Cancel_DoesNotStart` | `TapNewGame(); CancelNewGame()` → `NewGameRequested` **0**, `ConfirmDialogVisible == false` |
| T7 | `NoSave_TapContinue_IsNoOp` | `TapContinue()` → `ContinueRequested` **0** |
| T8 | `HasSave_TapContinue_RequestsOnce_NoDialog` | `TapContinue()` → `ContinueRequested` **1**, `ConfirmDialogVisible == false` |
| T9 | `SetHasSave_EnablesContinue` | `new TitleMenuModel(false); SetHasSave(true)` → `ContinueEnabled == true` |

**`NewGameFactoryTests`**

| # | Name | Expect |
|---|---|---|
| T10 | `CreateFreshState_IsPristine` | `profile.StartingFollowers = 100`, seed `12345` → `Seed==12345`, `Followers==100`, `NextPostIndex==0`, `ClockTotalTicks==0`, `Posts.Count==0`, `RecentTopicIds.Count==0`, `SchemaVersion==SaveService.CurrentSchemaVersion` |
| T11 | `NewGameOverwrite_ProducesLoadableFreshSave_AndNoBackup` | `InMemorySaveFileStore`; `SaveService.Save(populatedStateWith3Posts, cfg)`; then `SaveService.Save(NewGameFactory.CreateFreshState(12345, profile), cfg)`; then `Load(cfg, knownTopicIds)` → `Outcome == SaveLoadOutcome.Loaded`, `State.Posts.Count == 0`, `State.Followers == 100`, `State.ClockTotalTicks == 0`, **and `store.HasBackup == false`** (proves a deliberate New Game never produces the corruption `.bak`) |
| T12 | `NewGameOverwrite_HasSaveRemainsTrue` | after T11's second `Save`, `saveService.HasSave == true` |

**`TitleMotionTests`**

| # | Name | Expect |
|---|---|---|
| T13 | `WordmarkBob_QuantizedToNativePixels` | `t=0→0`, `t=0.1→0`, `t=0.4→5`, `t=0.8→10`, `t=1.6→0`, `t=2.4→−10`, `t=3.2→0`; and for 200 samples across `[0,3.2]`, `offset % 5 == 0` and `abs(offset) <= 10` |
| T14 | `KeyartTint_IsIdentityAtRestAndBreathes` | `t=0→(255,255)`, `t=0.75→(254,253)`, `t=1.5→(252,248)`, `t=3.0→(250,242)`, `t=6.0→(255,255)` |
| T15 | `HeartSpawnPoints_CycleAndAvoidReservedZones` | `HeartSpawnPoint(0) == HeartSpawnPoint(6)`; `HeartSpawnPoint(7) == HeartSpawnPoint(1)`; for all `i∈[0,5]`: `x∈[8,248]`, `y∈[115,435]`, and **not** inside the wordmark rect `x∈[50,207] && y∈[43,108]` |

> Numbering note: this is 15 named cases (T1–T15); T12 is a one-line rider on T11's fixture and may be merged into it if the implementer prefers — 14 is the floor.

**What is NOT unit-tested and must be verified by screenshot/Play instead** (state it in the phase report):
- B11 (pause-on-title writes nothing) — verify by: launch with an existing save, note `savegame.json` mtime + first 200 bytes, sit on title, stop Play (`OnApplicationQuit` path), re-read the file → **byte-identical**.
- Wordmark placement — pixel-diff vs `mock2_3_routeA_halo.png` at motion `t=0`.
- Tap targets — measure `worldBound.height >= 132` on `#continue-button`, `#new-game-button`, `#settings-button`, `#confirm-cancel`, `#confirm-accept`, `#sound-button`, `#settings-close`.

---

## 10. Implementation order (each step leaves the project compiling and green)

1. **Import assets.** Copy both PNGs to `Art/UIPixel/`, apply §5.2 settings, verify dimensions. Sample pixel (0,0) → add `--color-title-bleed` to `Theme.uss`. *No code yet; 135 tests still green.*
2. **Pure logic + tests first.** Add `TitleMenuModel`, `NewGameFactory`, `TitleMotion`. Write T1–T15. Run: **150 green** (135 + 15). *Nothing wired to the scene yet.*
3. **`ScreenKind.Title`** (appended) + `TitleFlowState` + `HudBarView.SetVisible` + `RoomDioramaView.SetVisible`. Compile; 150 green.
4. **`GameBootstrap` deferred session** (§6.1) + **`SaveController` gating** (§6.2). Compile. **Game is temporarily unplayable** (nothing calls `ContinueGame`/`StartNewGame`) — this is expected and is resolved in step 6; the suite is still 150 green because no test touches these MonoBehaviours.
5. **`TitleScreen.uxml` + `TitleScreen.uss`** per §3. No C# binding yet.
6. **`TitleScreenView`** + `UIRootController` restructure (§6.4) + assign `_titleScreenAsset` in `Game.unity` and save the scene. **First playable checkpoint:** launch with no save → title → New Game → gameplay. Launch again → title with Continue → Continue → same save restored.
7. **Motion.** Wire M1/M2/M3 into `TitleScreenView.Tick`. Verify the `t=0` frame pixel-diffs against the mock.
8. **Overlays.** Confirm dialog + settings stub (sound `PlayerPrefs`, version label). Verify B5–B10.
9. **Evidence pass.** 150/150 XML, clean console after a Play session, title screenshot at 1290×2796, first-run screenshot (delete `savegame.json` first), confirm-dialog screenshot, settings screenshot, tap-target measurements, pause-on-title byte-identity check.

---

## 11. Skills applied

**`ui-toolkit-modern`** — Adopted: UXML-for-structure / USS-for-style / C#-for-logic separation; one view class per screen with all `Q<>()` calls in the constructor (mirrors `HomeScreenView`, `TopicSelectScreenView`); reusable USS classes over inline styles; flexbox column for the footer stack so hiding Continue reflows for free (§3.4). **Rejected — `NEVER hardcode pixel sizes (use flex)`:** this project is pixel art at a fixed 5 UI px/texel density on a fixed 1290×2796 panel reference; every shipped screen hardcodes px and *must*, or the pixel grid breaks. Flex is used only where reflow is the point (the footer column). **Rejected — data binding / `SerializedObject`:** the project uses plain-C# ViewModels + events (`HudViewModel`, `HomeViewModel`); introducing binding here would be a second pattern for one screen. **Rejected — its TDD boilerplate** (`Assert.Fail("Not implemented")` stubs, flagged "Legacy Skill — Refactor Pending" in the file itself); replaced with the 15 concrete named cases in §9.

**`juice-game-feel`** — Adopted the principles: layer several small feedbacks rather than one big one; easing over linear (`sin`/`cos` for ambient, never a sawtooth); "keep effects short / never overdo" → all three effects are ≤2 native px of movement or ≤2 % of tint; button press feedback is already covered by the kit's `:active` sprite swap, so no new press juice was invented. **Rejected — the entire DOTween toolchain** (`DOScale`/`DOPunchScale`/`DOShakePosition`): DOTween is not in this project's manifest and adding it would touch `Packages/manifest.json`; the project's own idiom is `Util.Easing` + a per-frame `Tick(dt)` + pooled `VisualElement`s, which is what §4 uses. **Rejected — the hitstop / `Time.timeScale` pattern:** it would fight `GameClock`, the project's single authoritative time source. **Reinterpreted** the plan's "character blink loop" (impossible on a baked opaque poster with no frames, and generating frames is sprite-artist work explicitly out of scope) into M1/M2/M3, of which M2 is a straight reuse of the existing pooled ambient-FX system rather than new code.

---

## 12. Out of scope (explicitly deferred)

- Return-to-title / "Quit to menu" from gameplay. **If added later it must**: clear `_postVmsByIndex`, release every active `PostCardView` back to `HomeScreenView`'s pool, reset `HomeViewModel`, drop `Facade`, and re-probe `HasSave` — none of which exists today, which is exactly why the `_gameplayEntered` guard is the correct Stage-1 answer.
- Android hardware-back handling (back-on-dialog = cancel). No input-system wiring exists for it.
- A title entry animation (wordmark drop-in, button stagger-in).
- Any real audio behind the sound toggle; audio is campaign-wide out of scope.
- Tablet/≥4:3 letterbox treatment beyond the flat bleed color.
- Offline catch-up on resume (campaign Stage 4).
- A player-visible "your save was damaged" message on `RecoveredFromCorruption` (currently console-only, unchanged).
- Any sprite-artist work — this spec adds no new art.

---

## 13. Flags & open questions

**The one blocking question for the human:**

> **New Game permanently destroys the previous save with no recovery path** (§2.1 writes a fresh state straight over `savegame.json`; no `.bak` is produced, deliberately, so a New Game can never be mistaken for corruption). The alternative is a one-time `savegame.prev.json` copy before the overwrite — ~15 lines, one new `ISaveFileStore` method (a `Game.Core` change), and a "Restore previous save" affordance that doesn't exist. **Ship the destructive version (spec'd), or do you want the `.prev` safety net?** Default if you don't answer: destructive, as spec'd.

**Non-blocking flags (implementer proceeds with the spec'd default):**

1. **Version label placement** — spec'd inside the settings panel, per the plan's literal grouping of "sound toggle placeholder, version label" under the settings stub. A title-footer version label is the industry norm; moving it is 2 lines. Your call at the screenshot gate.
2. **Continue after a corrupted save** — silently starts fresh with a console warning (today's behaviour, unchanged). The `.bak` is created by `Load` as usual, so `HasSave` correctly flips to false afterward. No player-visible message is spec'd.
3. **≥4:3 panels letterbox** the poster with flat `--color-title-bleed`, showing a faint seam against the vignette. Accepted for Stage 1; needs a sprite-artist bleed asset to fix properly.
4. **Heart-drift is sub-pixel** (inherited from the shipped `FxSpritePool` behaviour), unlike M1/M3 which are strictly integer-stepped. Precedented by the approved room ambient FX; called out so it isn't read as an oversight.
5. **`FxSpritePool` reuse depends on `RoomAnchors.RoomW/RoomH` being 258×559** — numerically identical to the key art. This is a genuine coincidence, not a designed contract. If `RoomAnchors` ever changes, the title FX silently mis-place. The implementer must comment the coupling at the construction site; a future cleanup would parameterise `FxSpritePool` with a grid size.

**Relevant paths:** `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Presentation/GameBootstrap.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Presentation/UIRootController.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Presentation/Saves/SaveController.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Presentation/Views/ScreenKind.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Presentation/Pooling/FxSpritePool.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Presentation/Room/RoomAnchors.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/UI/Theme.uss`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/UI/GamePanelSettings.asset`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/title-screen/keyart2/keyart2_3.png`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/title-screen/wordmark2/wm2_routeA_halo.png`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/title-screen/wordmark2/mock2_3_routeA_halo.png`