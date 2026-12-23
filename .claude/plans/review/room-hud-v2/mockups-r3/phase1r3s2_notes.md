# PLAN-room-hud-v2 — Phase 1 R3 STAGE 2 notes ("Golden Hour Atelier" production pass)

## Canvas decision (see `placement_study.md`, written before generation)

Single 258×560 frame FAILS the visibility mandate by ~2.5× (frontage math: 450px wall row +
114px floor gear + gaps ≈ 645 vs 258). **Canvas = 645×560 native (2.5 viewports), 258×560 is
the CAMERA VIEWPORT**; camera x ∈ [0,387], three natural positions delivered as
`mockup_view_bed/mid/desk.png` (1290×2796 device crops at native x = 15 / 180 / 360).
Every slot is fully legible in at least one camera position (slotmap draws the three frames).

## Shell (`shell_final.png`, 645×560)

- Extends the picked C1 architecture across the full width: peach plaster + ivory picture
  rail + baseboard + honey herringbone parquet continue; single arched window (not duplicated)
  now sits over the sleep zone (center x≈126).
- **Ruling 1 applied:** wall deepened one shade — #EAC8AB (lum 207) vs stage-1 #F3D7BC
  (lum 220); character sweater cream lum ≈236 → grayscale Δ29 (was Δ16). Evidence:
  `work-r3s2/qc/grayscale_check.png`.
- **Ruling 2 applied:** window sill raised (glass bottom y≈288, sill bottom y≈322 = 0.23U above
  seam for glass) AND the layout removes all front-standing gear from the window's x-span
  entirely (gear stands at x 306–423; window x 54–200) — glass can never be covered.
- Foundation-only per the layered-map contract: zero decor baked in (stage-1 concept garland/
  frames regenerated as separate props). Wall-floor seam y=366, floor proper from y=384
  (floor band 194px ≈ 1.02U — matches the approved concept's proportion).
- Bottom 85px (y 475–560) sparse for nav/[+] UI across the full width.
- Device relation: one 5× NN upscale; full canvas → 3225×2796, viewport crop → 1290×2796.

## New furniture designs (vs live game AND vs rejected R2 set — nothing recomposed)

| piece | new design statement (R2 design it replaces) |
|---|---|
| bed | **Cane daybed**: symmetric low rounded arms with woven cane inset panels, pale birch frame, blush quilt, sage throw, two pillows. (R2: brown wood bed, tall left headboard, terracotta quilt.) |
| desk | **Birch trestle desk**: compact ~1:1 silhouette, rounded worktop on two A-frame trestles, brass foot caps, low shelf rail with a blush storage box. (R2: chunky solid brown desk.) |
| chair | **Rattan barrel chair**: curved rattan back with cane mesh, blush round cushion, splayed birch legs. (R2: plain wooden chair.) |
| shelf | **Leaning ladder shelf**: floor-standing birch A-ladder, 3 ivory boards styled with ivy pot, brass clock, pastel books, basket, magazines, candle jar. (R2: wall-mounted board on brackets + loose styling sprites.) |
| rug | **Round jute rug**: concentric braid rings, blush border ring, frontal squash. Placed as the "creator stage" — floor gear stands ON it. (R2: plain oval.) |
| plant | **Olive tree**: slim twisting trunk, silvery-sage crown, ivory pot with blush stripe, 0.52U. (R2: 0.35U leafy pot.) |
| decor | Rail system executed as props: scallop garland tiled along the picture rail (5 tiles), ribbon+bow hung frames ×3, milestone plaques as ribbon-hung mini-frames (bronze/silver/gold star → iridescent diamond). Gear finish language: ivory + warm brass (R2 was dark/copper). |

## Scale contract & assembly

- `scale_contract.md` written BEFORE generation; every prop deterministically trimmed +
  NN-resized to contract, proven beside the character in `prop_sheet.png` (char 1:1, 191px).
- Character **byte-identical**: `spr_char_sitting_01.png` composited unscaled at canvas offset
  **(368, 253)** (content center x≈470, feet y=450); sha256
  `7efefe0b5368e3e40d68f3ae4749593bc1cd19de78c21a2d2fde04dfe1c3603b` (recorded in anchors _meta).
- **Desk-group paint order** (the stack bug this plan kills): chair → CHARACTER → desk →
  desk-surface gear (pc, mic) — encoded in `anchors.json` `_meta.paint_order`.
- Mockup shows top tiers (pc_t2, mic_t2, ringlight_t2, phone_t2) per the R2 precedent.

## Provenance (forge workflow — hard gate)

Both SKILL.md files read FIRST: `~/.claude/skills/generate2dsprite/SKILL.md` and
`~/.claude/skills/generate2dmap/SKILL.md`. Route: **Route A-F (agent-sprite-forge)** —
`generate2dmap scene_mode` governs the layered pipeline (foundation-only shell, separated
props, anchors, paint order, composed QA previews); `generate2dsprite` governs every prop
generation (solid #FF00FF magenta raws, one-by-one for large/tall/wide props, square packs
only for compact props, layout guides for packs, deterministic processors). `video2dsprite`
NOT used (Grok-only). Generator: Codex CLI built-in image_gen (Route A auth: ChatGPT), all
serial, style master `refs/pixel_style_master.png` + approved C1 concept shell attached to
every call. All raw sheets + prompts kept in `work-r3s2/raw/`.

| asset(s) | forge skill / shape | processors (deterministic) | raw + prompt kept |
|---|---|---|---|
| shell_final.png | generate2dmap / foundation base (1536×1024) | magick/PIL crop 1180×1024 → NN 645×560 | raw/shell_r2.png, raw/shell_r2.prompt.txt (r1: raw/shell.png) |
| spr_prop_bed | generate2dsprite / one-by-one wide | extract_prop_pack.py 1×1 (component all) → finish_prop.py (binarize→trim→NN→border) | raw/bed.png + .prompt.txt |
| spr_prop_desk | one-by-one | same | raw/desk_r3.png + .prompt.txt (r1 desk.png 1.9:1, r2 1.63:1 rejected) |
| spr_prop_chair | one-by-one | same | raw/chair.png + .prompt.txt |
| spr_prop_shelf | one-by-one tall (1024×1536) | same | raw/shelf.png + .prompt.txt |
| spr_prop_rug | one-by-one wide | same | raw/rug.png + .prompt.txt |
| spr_prop_plant | one-by-one tall | same | raw/plant.png + .prompt.txt |
| spr_prop_phone_t2 | one-by-one tall | same | raw/phone_t2.png + .prompt.txt |
| spr_decor_garland | one-by-one wide tiling strip | same | raw/garland.png + .prompt.txt |
| spr_prop_ringlight_t1/t2 | custom 1×2 tall pack + layout guide | extract_prop_pack.py 1×2 (all) → finish_prop.py | raw/ringlights_r2.png + .prompt.txt (r1 ghost-leg reject kept) |
| pc_t0/t1/t2, mic_t1/t2, phone_t1, mug, books, succulent | 3×3 compact pack + guide | extract_prop_pack.py 3×3 (all); pc_t1 re-pick largest, pc_t2 manual widened cell re-extract (cell-overflow fix) → finish_prop.py | raw/gear_3x3.png + .prompt.txt |
| plaques ×4 | 2×2 pack + guide | extract_prop_pack.py 2×2 (all) → finish_prop.py | raw/plaques_r2.png + .prompt.txt (r1 pale-ribbon reject kept) |
| frames ×4 | 2×2 pack + guide | same | raw/frames_2x2.png + .prompt.txt |
| mockups/views/slotmap/anchors | deterministic composition only | compose.py (this stage), make_prop_sheet.py | work-r3s2/ |

## Generation / QC counts & critique rounds

**18 Codex image generations** (13 round-1, 4 round-2, 1 round-3). Zero rate-limit stalls.
- Critique round 1 (all 13 viewed vs ART-BIBLE v0.2 §5 + pixel addendum §4/§7 checklist):
  9 PASS; 4 FAIL → shell (seam at 72.7% vs 65%, wall only half-deepened), desk (1.9:1 vs
  compact contract), ringlights (ivory legs rendered translucent against magenta), plaques
  (ribbons/bows too pale, magenta bleed).
- Critique round 2: shell PASS (seam 68.5%, wall #EAC8AB), ringlights PASS (solid birch+brass
  stands), plaques PASS (opaque blush ribbons); desk improved but still 1.63:1 → FAIL.
- Critique round 3: desk PASS (~1.03:1).
- Extraction QC: all cells edge_touch=false except intentional garland strip ends; gear pack
  cell-overflow (dual monitors) fixed deterministically (largest-component re-pick + widened
  manual cell) — no regeneration needed.
- Composite critique: full canvas + 3 views reviewed; grayscale contrast check passed.

## Alpha verification (all 27 props)

`magick identify`: `srgba 4.0 False` (alpha present, not opaque) for every file; Python audit:
binary alpha {0,255} only, all 4 corners transparent, magenta-fringe count 0 for 26/27 files.
`spr_decor_plaque_1m` flags 3 interior pixels (222,115,241)-family — inspected at 8×: genuine
iridescent diamond facet colors inside the badge, not edge fringe. Accepted.
Shell/mockups are opaque full-bleed backgrounds by design (same contract as `spr_room_bg`).
Single NN upscale discipline: each raw → one NN downscale to native → one 5× NN device render.

## Liberties (flagged for the human gate)

1. Ladder shelf ships pre-styled (ivy/books/basket/clock/candle baked into the prop) instead of
   R2's separate shelf-styling sprites — one leaning-shelf identity; styling can't be
   incrementally unlocked unless we later split it.
2. Plaques & frames hang from their own ribbon+bow (nail-implied) at mid-wall rather than on
   long ribbons physically reaching the picture rail (rail-hung look preserved visually; true
   full-length ribbons would need taller sprites — say the word and I regenerate them with
   rail-length ribbons).
3. Spares delivered but not placed: pc_t0/t1, mic_t1, ringlight_t1, phone_t1 (lower tiers,
   same slots), frame_4, mug, books, succulent (no room on the compact desk with dual
   monitors + boom mic; can dress the windowsill/shelf on request).
4. Rug (flat) dips 13px into the front UI reserve — same liberty R2 shipped.
5. Chair is occluded by the character while she sits (inherent to sitting; chair fully
   authored and visible in `prop_sheet.png`).
6. Bed→shelf gap is 2px at native — intimate but non-overlapping; widen on request.
7. Plaque badges keep R2's star/diamond language (numerals unreadable at this scale; no
   YouTube trade dress) — still awaiting explicit human confirmation from the R2 open question.

## Open questions

1. Approve 645×560 (2.5-viewport) canvas as the runtime room size?
2. Camera positions: ship the three studied positions (15/180/360) or free-pan clamped to [0,387]?
3. Ribbon length for rail-hung decor (liberty 2) — regenerate with full rail-length ribbons?
4. Should the sleep scene reuse this daybed as-is (sleeping sprite is 169px wide; daybed
   mattress span ≈150px — sleeping frame overhangs the arms slightly; a lying-pose check is
   recommended before wiring the sleep state).

## File inventory

- `shell_final.png` 645×560 + `shell_final.prompt.txt`; `placement_study.md`; `scale_contract.md`
- `props/` — 27 transparent PNGs (contract table in scale_contract.md)
- `prop_sheet.png` (labeled, char 1:1 alongside, 3× review render)
- `mockup_full.png` 3225×2796; `mockup_view_bed/mid/desk.png` 1290×2796 each
- `slotmap.png` (labels + camera frames) + `anchors.json` (snake_case, center-bottom, paint
  order + char sha in _meta)
- work: `../work-r3s2/` (all raws incl. rejected rounds, prompts, extraction manifests, logs,
  compose/finish/sheet scripts, grayscale QC)
