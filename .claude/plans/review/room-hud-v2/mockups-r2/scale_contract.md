# Room v2 — Shared Scale Contract (Phase 1 R2)

Written BEFORE generation. Every prop is deterministically resized to these native-pixel
sizes after extraction; the prop sheet proves them next to the character.

## Reference unit

- Composition space = the live room's native pixel grid: `spr_room_bg.png` is 258×559,
  rendered on device at 5× nearest-neighbor → 1290×2795 (portrait full-bleed 1290×2796,
  bottom row padded). All sizes below are native px in that space.
- **Character = 1.0 U**: `spr_char_idle_01.png` content bbox height = **191 px**
  (hair top → contact shadow, measured via alpha bbox). 1 U = 191 px.
- Sitting frame (`spr_char_sitting_01.png`) content = 158 px (0.83 U) — used at desk.
- Real-world mapping for sanity checks: char ≈ 165 cm ⇒ ~1.16 px/cm (stylized 4.5-heads,
  so furniture reads slightly chunky on purpose).

## Prop table (target = content size after trim, native px)

| prop | file | size w×h px | h ratio vs char | sanity note |
|---|---|---|---|---|
| desk | spr_prop_desk | ~100×100 | 0.52 | tabletop ~86 cm equiv, chunky-cozy |
| chair | spr_prop_chair | ~74×112 | 0.59 | backrest to lower-shoulder of seated char |
| bed | spr_prop_bed | ~200×72 | length 1.05 | slightly longer than lying char |
| blanket edge (overlay) | spr_prop_blanket_edge | ~96×44 | — | drapes over bed mid |
| shelf (board+brackets) | spr_prop_shelf | ~112×22 | 0.12 | wall-mounted, empty |
| shelf styling: book row | spr_prop_shelf_books | ~34×22 | 0.115 | sits on shelf |
| shelf styling: clock | spr_prop_shelf_clock | ~16×16 | 0.08 | sits on shelf |
| shelf styling: tiny plant | spr_prop_shelf_plant | ~18×22 | 0.115 | sits on shelf |
| rug | spr_prop_rug | ~132×48 | 0.69 (w) | flat oval, frontal squash |
| floor plant | spr_prop_plant | ~52×66 | 0.35 | pot + leaves |
| pc_t0 (beat-up laptop) | spr_prop_pc_t0 | ~30×22 | 0.115 | desk-scale |
| pc_t1 (monitor) | spr_prop_pc_t1 | ~40×36 | 0.19 | desk-scale |
| pc_t2 (dual monitors) | spr_prop_pc_t2 | ~68×44 | 0.23 | desk-scale |
| mic_t1 (USB desk mic) | spr_prop_mic_t1 | ~14×24 | 0.126 | **desk mic ≈ 21 cm — sits ON desk** |
| mic_t2 (boom-arm mic) | spr_prop_mic_t2 | ~30×34 | 0.178 | clamped to desk edge |
| ringlight_t1 | spr_prop_ringlight_t1 | ~56×130 | 0.68 | floor stand, ring below char eye-line |
| ringlight_t2 | spr_prop_ringlight_t2 | ~66×150 | 0.79 | taller pro stand, still < char |
| phone_t1 (mini desk tripod) | spr_prop_phone_t1 | ~22×40 | 0.21 | tabletop tripod |
| phone_t2 (floor tripod) | spr_prop_phone_t2 | ~48×120 | 0.63 | full tripod, chest-height of char |
| plaque 1k / 10k / 100k / 1m | spr_decor_plaque_* | ~16×20 each | 0.105 | wall milestone frames |
| fairy-light garland | spr_decor_garland | ~150×26 | — | wall, sags between 3 points |
| small framed picture ×4 | spr_decor_frame_1..4 | ~18×18 each | 0.09 | wall row |
| poster ×2 | spr_decor_poster_1..2 | ~30×42 | 0.22 | wall |
| desk mug | spr_decor_mug | ~10×11 | 0.06 | desk styling |

## Hard rules

1. A prop that misses its target height by more than ±10% after trim+resize is re-scaled
   or regenerated — no eyeballing into the composite.
2. Mic tiers are DESK-scale objects (≤ 0.18 U). The rejected floor-tangle scale is banned.
3. Ring lights and phone_t2 are the only floor-standing gear; all must stay under 0.8 U.
4. Character sprites are never scaled, never regenerated — composited 1:1 native px.
5. One pixel density: all props downscaled nearest-neighbor to native size so 1 art px =
   1 native px, matching character and room.
