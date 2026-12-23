# Bottom nav icon redo — PLAN-economy-pacing-v2 Phase 4 item 5

Delivered by sprite-artist via the Codex/gpt-image forge pipeline (`generate2dsprite` skill,
built-in `image_gen` tool inside `codex exec`, Route A). All 6 raw sheets used a solid
`#FF00FF` magenta background and went through the skill's `generate2dsprite.py process`
chroma-key/QC step before any further finishing.

## Scale / grid contract

Reverse-engineered from the shipped banner assets before generating anything:

- `icon_stat_coin.png`, `icon_day_chip.png`, `icon_stat_followers.png`,
  `Pixel/UI/icon_phase_sun.png`, `Pixel/UI/icon_lock.png`, `UIPixel/icon_flame.png` are all
  **native 16×16** pixel-grid PNGs, displayed at `48px`/`80px` boxes in USS
  (`scale-to-fit`) — a **5×** display multiplier.
- The old nav-tab icons were *also* native 16×16 — the mismatch was never pixel density,
  it was that 3 of the 4 "inactive" states and the "feed" active state were rendered as thin
  1-native-pixel hollow outline glyphs (no fill), while every banner icon and `icon_nav_home`
  /`icon_nav_shop` active states were fully filled, 2–3 tone shaded, flat-palette pixel art.
  That's the actual defect this redo fixes.
- `ui_btn_create.png` is native **36×36**, displayed at `180px` (also **5×**) — same pixel
  density as everything else in the bar.
- **Contract used for every new asset:** nav icons + bill/hustle = 16×16 native canvas;
  center-create button = 36×36 native canvas. Both display at 5× in-engine, matching the
  banner exactly.
- Exact palette reused verbatim from the shipped assets (sampled with
  `magick -unique-colors`, not eyeballed):
  - Outline: `#4B2B20`
  - Cream base/highlight: `#F9E8C4` / `#FFF6E3`
  - Gold accent/shadow: `#F1AB23` / `#B87E2C`
  - Inactive muted fill: `#D1BD9B` (already used elsewhere in the set as a shadow tone —
    reused rather than inventing a new hex)
  - Pink family (button + hustle bolt): `#D9576B` / `#A83E52` / `#F08A9B`, button outline
    `#5A392B` / gold cross `#F5C86B` (default) / `#F1AB23` (pressed) — sampled from the
    existing `ui_btn_create.png`/`ui_btn_create_pressed.png`.

## Finishing pipeline (beyond the skill's stock processor)

`generate2dsprite.py process` (chroma-key + component extraction + QC) was run on every raw
sheet exactly as documented (`--component-mode largest`, `--strict-qc`, custom `--rows/--cols`
since these are compact icon packs, not animation grids). All 6 sheets passed QC clean: zero
edge-touch, zero empty frames, zero paste-clamped frames.

That processor's own downscale path (Lanczos) is fine for character sheets but leaves
semi-transparent AA fringe if used to hit a true 16×16/36×36 icon grid — exactly the failure
mode the standing fringe-audit rule exists for. So after the stock processor, every icon went
through one extra deterministic, disclosed step: `pixel_snap2.py` (written this session,
kept under `work/` alongside everything else) — classifies every opaque source pixel to the
*nearest exact palette hex*, then downsamples to the target N×N grid by **per-block majority
vote** (not averaging — averaging blended thin outline strokes into false in-between colors on
round 1). Output is binary-alpha and only ever contains the declared palette hexes, which is
what let the fringe audit below come back at exactly zero. This script does not invent any
new shapes — it only re-quantizes pixels that already came out of `image_gen`.

## Provenance table

| Asset | Forge skill | Raw sheet (magenta) | Processor output dir | Extra pass | Final file |
|---|---|---|---|---|---|
| home/feed/shop/profile **active** | `generate2dsprite` (2×2 icon pack) | `work/raw/nav_active_r2_raw.png` (round 2; round 1 kept at `nav_active_raw.png` for the record — rejected for scattered highlight speckle + muddy outline on downscale) | `work/processed/nav_active_r2/` | `pixel_snap2.py` size 16, opaque-fraction 0.25 | `icons/icon_nav_{home,feed,shop,profile}_active.png` |
| home/shop/profile **inactive** | `generate2dsprite` (2×2, reference-locked to the accepted active sheet) | `work/raw/nav_inactive_raw.png` | `work/processed/nav_inactive/` | `pixel_snap2.py` size 16 | `icons/icon_nav_{home,shop,profile}_inactive.png` |
| feed **inactive** | `generate2dsprite` (1×1 targeted fix — the first inactive pass lost the tile divider) | `work/raw/feed_inactive_fix_raw.png` | `work/processed/feed_inactive_fix/` | `pixel_snap2.py` size 16 | `icons/icon_nav_feed_inactive.png` |
| bill / hustle | `generate2dsprite` (1×2 icon pack) | `work/raw/bill_hustle_raw.png` | `work/processed/bill_hustle/` | `pixel_snap2.py` size 16 | `icons/icon_bill.png`, `icons/icon_hustle.png` |
| create button default/pressed | `generate2dsprite` (1×2 icon pack) | `work/raw/create_button_raw.png` | `work/processed/create_button/` | `pixel_snap2.py` size 36 | `icons/ui_btn_create.png`, `icons/ui_btn_create_pressed.png` |

Prompts for every generation (including the rejected round 1) are under `work/prompts/`,
one `.prompt.txt` per sheet, so any asset can be regenerated later. Reference images fed to
`codex exec -i` live under `work/refs/` (`palette_reference_sheet.png` — a montage of 6
existing shipped icons used to lock style/palette; `active_accepted_2x2_reference.png` and
`feed_active_reference_big.png` — the accepted active icons, used as the silhouette-lock
reference for generating the inactive states).

Model used throughout: Codex's built-in `image_gen` tool via `codex exec` (model id reported
by the CLI session banner as `gpt-5.6-sol`), ChatGPT-subscription auth, Route A per the
routing ladder. No OPENAI_API_KEY / Route B fallback was needed.

## Generation count / critique rounds

- **6 raw magenta sheets generated** (1 rejected-and-superseded round for nav-active, 1
  targeted single-icon fix for feed-inactive; the rest passed on their first sheet).
- Nav-active went through **2 full critique rounds** before acceptance (round 1: scattered
  sparkle highlights instead of flat shading, bag-handle gap unreadable after downscale,
  muddy non-outline-colored edges after downscale — all diagnosed against
  ART-BIBLE-pixel-addendum-v0.3 §5 and fixed in the round-2 prompt).
- Nav-inactive went through **1 full-batch round + 1 targeted single-icon round** (feed only).
- Bill/hustle and the create button passed critique on their first generated sheet (informed
  by the lessons already learned on nav-active/inactive).
- On top of the generation rounds, the local finishing script went through 3 tuning passes
  (box-average → majority-vote → opaque-fraction 0.25) purely on the *already-generated*
  pixels, chasing the bag-handle-gap vs. outline-crispness tradeoff — no additional
  `image_gen` calls, so this doesn't add to the generation count above.

## Fringe audit (opaque-pixel-colour scan, not alpha-only)

Every delivered file was scanned pixel-by-pixel: every opaque pixel's exact RGB was checked
against that file's declared palette (not just "is alpha 0 or 255").

| File | Alpha channels/opaque | Corner alpha=0 | Contaminated opaque pixels |
|---|---|---|---|
| icon_nav_home_active.png | srgba, opaque=False | OK | 0 |
| icon_nav_home_inactive.png | srgba, opaque=False | OK | 0 |
| icon_nav_feed_active.png | srgba, opaque=False | OK | 0 |
| icon_nav_feed_inactive.png | srgba, opaque=False | OK | 0 |
| icon_nav_shop_active.png | srgba, opaque=False | OK | 0 |
| icon_nav_shop_inactive.png | srgba, opaque=False | OK | 0 |
| icon_nav_profile_active.png | srgba, opaque=False | OK | 0 |
| icon_nav_profile_inactive.png | srgba, opaque=False | OK | 0 |
| icon_bill.png | srgba, opaque=False | OK | 0 |
| icon_hustle.png | srgba, opaque=False | OK | 0 |
| ui_btn_create.png | srgba, opaque=False | OK | 0 |
| ui_btn_create_pressed.png | srgba, opaque=False | OK | 0 |

**Total contaminated pixels across all 12 files: 0.** This is achievable specifically because
`pixel_snap2.py` quantizes every opaque pixel to one of the declared hex values as part of
the downscale — there is no post-hoc cleanup step that could miss stragglers.

## Composite-over-screenshot review

Gate artifact: `nav_composite_review.png` — the 12 new icons pasted into the most recent
device-frame capture, `​.claude/plans/review/room-hud-v2/impl-p5/cap2_shake_tap_day_fullenergy.png`
(dated 2026-08-25, the newest screenshot anywhere under `.claude/plans/review/`; no live
Unity screenshot was available since this agent doesn't touch Unity, per plan instructions).

Icon placement/size was not guessed — I measured it: scanned the screenshot for the
`#4B2B20` outline color inside each of the bar's 5 equal flex slots (129px wide, screenshot
is 645×1398) to get real bounding boxes, then scaled each new icon (nearest-neighbor, to
keep hard pixel edges) to match: nav glyphs ≈30–35px, create button ≈80–84px, matching what
was actually on screen. Icon-slot backgrounds were repainted per-row by cloning the bar's own
(gradient-shaded, not flat) cream from an icon-free column at the same y, not a flat fill —
a flat fill left a visible seam on the first pass (see `work/` history if useful).

Companion views: `nav_composite_before_after_1x.png` (true 1× device-scale side-by-side of
just the nav bar) and `nav_composite_before_after_4x.png` (4× nearest-neighbor zoom of the
same). `icons/_thumbs128/` and `icons/_silhouette/` hold the 128px thumbnails and
black-silhouette versions per the standard critique-loop delivery contract.

## Open questions for the gate

1. **Feed icon's outer corners aren't bevel-cut** in the inactive state (the targeted fix
   generation drew a sharp-cornered square), while the other 3 icons and feed-active all have
   the soft cut-corner bevel. It reads fine as a grid icon (square grids read naturally with
   hard corners) but is a real, visible inconsistency with the rest of the set. I judged it a
   minor/acceptable tradeoff against losing the tile-divider legibility again, but it's a
   deliberate compromise a human should sign off on, not something I want to silently ship.
2. **`icon_bill.png`'s "$" mark is minimal** at 16px — after quantization it reads as two
   small gold pixels below the text bars, ambiguous on its own. Combined with the receipt
   silhouette (torn zig-zag bottom edge, two text bars) I think it still reads as "bill," and
   in the real UI it sits next to a text label, but flagging it as the weakest link in the
   set.
3. **Inactive-state derivation method.** I generated the inactive nav icons as genuine new
   `image_gen` raw sheets (referencing the accepted active sheet for silhouette lock), which
   is why 1 of the 4 drifted (feed lost its divider) and needed a second, targeted sheet.
   Codex's own model chose, unprompted, to guarantee flat single-tone fills by running its own
   ImageMagick recolor pass on its own freshly-generated pixels before handing the file back —
   visible in the session logs, not something I scripted. I did not additionally derive any
   icon by recoloring the *already-accepted* active PNGs directly (i.e., skipping generation
   entirely) — even though that would have been more robust against silhouette drift — because
   the standing forge-provenance ruling reads as wanting a real `image_gen` sheet per state.
   Flagging this reasoning explicitly in case the human's intent was actually to allow
   deterministic recolor-derivation for paired active/inactive states; it would have avoided
   the feed rework entirely.
4. **My own finishing script (`pixel_snap2.py`) is new** this session, is not part of the
   `generate2dsprite` skill's shipped `scripts/`, and runs *after* the skill's own
   `generate2dsprite.py process`. It only touches pixels already produced by `image_gen` and
   already chroma-keyed by the skill's own processor (nearest-palette quantize + majority-vote
   downscale, no new shapes) — it exists because the skill's stock Lanczos downscale path
   would leave semi-transparent fringe at a true 16×16 grid, which is exactly what the
   standing fringe-audit rule was written to catch. Flagging its use for the record since it's
   outside the documented `scripts/generate2dsprite.py` surface, even though its inputs and
   outputs stay inside the forge lineage.
5. **`nav_composite_review.png` has a very faint 1px seam** above 3 of the recolored icon
   slots (a small gradient-clone imperfection in this mockup's compositing, visible only at
   4×) — this is an artifact of photobashing a static screenshot, not a defect in the
   delivered icon files (which independently passed the zero-contamination fringe audit
   above). It will not exist once unity-implementer wires the real UXML/USS.

## What I applied from each skill, and what I didn't

- **`generate2dsprite` (mandatory):** followed the documented workflow end to end — wrote
  every prompt by hand (no prompt-builder script), used `image_gen` for every raw pixel,
  solid `#FF00FF` background on every sheet, used `--rows/--cols` custom grids sized to each
  icon pack (2×2, 1×2, 1×1) since none of these are animation/locomotion sheets, used
  `--component-mode largest` (single connected icon per cell, no detached FX), ran
  `--strict-qc` on every process call and confirmed zero edge-touch/empty/clamped frames
  before moving on, used reference images via `-i` + explicit "use the attached reference
  image..." language matching the skill's Reference Rules. Did **not** use the skill's
  `make_anchor_layout.py`/scale-profile machinery (character-anchor-sheet tooling) — that's
  built for grounded humanoid body-action consistency across many frames, not relevant to
  single static icon packs.
- **`generate2dmap` (read per the brief):** its layered/compositing workflow is built for
  assembling multi-prop scene maps (background layers, prop placement, tileset atlases). None
  of that applied here — these are 12 independent, already-flat icon assets with no shared
  scene/layer graph to composite — so I did not invoke it, and used plain ImageMagick/PIL
  compositing for the review-screenshot mockup instead (which is explicitly not
  `generate2dmap`'s job either; it's a one-off QA artifact, not a delivered map asset).

## Delivery checklist vs. ART-BIBLE-pixel-addendum-v0.3 / banner match

- [x] Same pixel density as the banner (16×16 / 36×36 native, 5× display) — measured, not
  guessed.
- [x] Same outline color/weight family as the banner (`#4B2B20`, one grid-pixel-unit thick).
- [x] Fully filled/shaded icons, no hollow-outline glyphs (the actual defect being fixed).
- [x] Flat 2–3 tone shading, no gradients/dithering — verified by exact-palette pixel scan.
- [x] Binary alpha, zero chroma fringe — verified both alpha-only and opaque-pixel-colour.
- [x] Active vs inactive legible at 1× (see `nav_composite_before_after_1x.png`).
- [ ] Feed inactive's outer corner bevel — open question #1 above.
