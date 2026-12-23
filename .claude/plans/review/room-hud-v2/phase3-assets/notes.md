# Phase 3a small assets — notes (sprite-artist)

Date: 2026-08-25. **Zero AI generations for both items** — every deliverable is a
deterministic, scripted derivation from already-approved art. Scripts in `work-p3a/`
regenerate everything byte-identically.

---

## 1. `spr_prop_bed_front.png` (SPEC-room-v2 §7)

- **Source:** `../mockups-r3/props/spr_prop_bed.png`. NOTE: actual source is **197×67**
  (the spec/brief said 195×80 / "~195×30" — measured reality wins; the crop math below
  is against the real file).
- **Script:** `work-p3a/make_bed_front.py` (pure PIL, no generation).
- **Canvas decision:** delivered at the **full 197×67 source canvas** — implementer paints
  `bed_front_slot` at the *exact same anchor rect* as `spr_prop_bed` (no offset to get
  wrong). Everything outside the kept region is alpha 0.
- **Crop definition (deterministic mask, all values in source px):**
  - Full-width front band: every source pixel with **y ≥ 39** (row 39 = the mattress
    front-edge highlight; band = front lip y39–48, rail y49–58, legs to y66 → 28 rows,
    the spec's "~30").
  - Right arm: every source pixel with **x ≥ 170**, all rows (includes the mattress
    front-right corner between throw and arm — intentional, it completes the foot-end cover).
  - Draped throw above the band: pixels in window x∈[130,170), y<39 classified olive
    (`r>90 ∧ r−g<30 ∧ g−b>20`) plus dark-plum outline pixels 8-adjacent to accepted
    olive (throw's top contour). Throw kept in full, per spec ("+ its draped throw").
  - Kept pixels: **5265**, copied in place, byte-identical (0 mismatches vs source).
- **Overlay proof:** `bed_front_overlay_proof.png` — rows: bed / bed_front on checker /
  bed+bed_front composite / diff ×64. `ImageChops.difference` bbox = **None**
  (composite pixel-identical to bed alone). Also asserted programmatically.
- **Alpha:** binary {0,255}, corners 0. Palette: inherited C1 (only source pixels).
- **Budget deviation — flagged:** file is **10 958 B > the 6 KB budget**. The two budget
  clauses conflict on this source: byte-identical pixels are non-negotiable (they ARE the
  asset's purpose) and the source art has ~2 984 unique colors in the kept region (AI
  pixel-art grain), so no lossless palette/index route exists. Best effort tried: PIL
  optimize (10 958 B), ImageMagick zlib9 (11 173 B), custom adaptive-per-row-filter PNG
  encoder (11 320 B); no system optimizers (optipng/oxipng/zopfli) installed. For scale:
  the source bed itself is 18 719 B. Recommend accepting 10.9 KB or waiving the budget
  line; any smaller file would require restyling source pixels, which §7 forbids.

## 2. HUD avatar portraits (PLAN-room-hud-v2 Phase 3.4)

- **Source:** `Assets/_Game/Art/Pixel/Character/spr_char_idle_01.png` (204×204 canvas,
  in-game native density — the 1024px `pixel_char_master.png` was NOT used, to respect
  the one-pixel-density rule).
- **Script:** `work-p3a/derive_avatars.py`; face coordinate study: `work-p3a/face_grid.png`.
- **Base crop:** 1:1 head crop, source rect **(76, 6)–(124, 54) → 48×48 canvas**, no
  scaling. 48px (not 40) because her full identity stack — bun top y6 → chin/neck y53 —
  is 48 rows tall; cropping the bun (THE identity feature) to hit 40px lost more than it
  bought. Head pixels are untouched in `spr_avatar_neutral` (**0 pixels differ** from the
  source crop).
- **Backing (documented per brief):** 48px circle, fill + 1px rim drawn BEHIND the head
  (hair/neck overflow the rim, sticker-chip style — no character pixel clipped). Colors
  byte-sampled from approved C1 art (`spr_prop_bed.png`): fill `#FBECCA` (rail highlight,
  px 140,50), rim `#603022` (rgb 96,48,34) (wood outline, px 140,59).
- **Expressions** (hand-pixel ops, mouth/brow/eyelid only; every painted color is sampled
  from the character sprite itself — verified **0 foreign colors** in all three files):
  - `spr_avatar_neutral` — untouched base. 0 edited px.
  - `spr_avatar_happy` — brows raised 1px (L y33-34→32-33, R y32→31, vacated rows refilled
    with forehead skin); smile widened 1px each side + opened 1 row (existing mouth reds).
    **34 edited px.**
  - `spr_avatar_tired` — half-lids: skin over eye tops (L y36, R y35-36) + 1px dark lid
    line (y37, existing brow auburn); brows dropped 1px; eye bags y41 (existing rose-gray
    `#D29A80`); smile flattened to a short line. **71 edited px.**
- Identity check at 5×/8×: copper bun, fringe, freckles/blush, gold earrings AND her gold
  glasses all intact in all three; expressions distinct at 1× (see `avatar_sheet.png`,
  top row 1×, bottom row 5×).
- **Alpha:** all three binary {0,255}, corners 0, no fringing (all edges are hard source
  pixels or aliased ImageDraw circle).

## Provenance / process ledger

| File | Method | Generations |
|---|---|---|
| spr_prop_bed_front.png | scripted crop of approved bed | 0 |
| spr_avatar_neutral/happy/tired.png | scripted crop + hand-pixel ops on existing char | 0 |
| avatar_sheet.png, bed_front_overlay_proof.png | scripted contact sheets | 0 |

`generate2dsprite` (agent-sprite-forge) **not invoked**: both items are derivations of
approved pixels; the character must never be regenerated and §7 forbids generation for the
bed crop. Derivation ≠ generation, so the forge workflow does not apply; its spirit
(provenance, scripts kept, verified alpha) is honored above.

Work artifacts kept in `work-p3a/`: `make_bed_front.py`, `derive_avatars.py`,
`face_grid.png` (coordinate study), `bedfront_check_4x.png`, `bed_4x.png`,
`char_head_zoom.png`, `tired_8x.png`, `happy_8x.png`.
