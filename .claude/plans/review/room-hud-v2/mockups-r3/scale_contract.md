# Room v2 — Shared Scale Contract (Phase 1 R3 Stage 2, "Golden Hour Atelier")

Written BEFORE generation. Every prop is deterministically trimmed and nearest-neighbor
resized to these native-pixel targets after chroma extraction; the prop sheet proves them
beside the character. Supersedes the R2 contract for this stage (same unit, new designs).

## Reference unit

- Composition space: **645×560 native px** (see `placement_study.md`), device camera
  viewport 258×~559 → 5× NN → 1290×2796. One pixel density everywhere.
- **Character = 1.0 U = 191 native px**: `spr_char_idle_01.png` alpha-bbox height
  (66,6)–(139,197). Sitting frame `spr_char_sitting_01.png` content = 158 px (0.83 U).
- Character sprites are NEVER scaled, never regenerated — composited 1:1 native px.

## Prop table (target = content size after trim, native px)

| prop | file | target w×h | h ratio vs char | sanity note |
|---|---|---|---|---|
| cane daybed | spr_prop_bed | ~195×80 | length 1.02 U | day-bed arms; headboard 0.42 U |
| birch trestle desk | spr_prop_desk | ~115×100 | 0.52 | worktop matches sitting char elbow |
| rattan chair | spr_prop_chair | ~72×112 | 0.59 | backrest to lower shoulder of seated char |
| ladder shelf | spr_prop_shelf | ~82×172 | 0.90 | leaning A-ladder, below picture rail |
| round jute rug | spr_prop_rug | ~132×46 | 0.69 (w) | flat frontal-squash ellipse |
| olive tree | spr_prop_plant | ~58×100 | 0.52 | pot + slim trunk + leaf crown |
| pc_t0 beat-up laptop | spr_prop_pc_t0 | ~30×22 | 0.12 | desk-scale |
| pc_t1 monitor | spr_prop_pc_t1 | ~40×36 | 0.19 | desk-scale |
| pc_t2 dual monitors | spr_prop_pc_t2 | ~68×44 | 0.23 | desk-scale |
| mic_t1 USB mic | spr_prop_mic_t1 | ~14×24 | 0.13 | DESK mic ≈ 21 cm — floor-mic scale banned |
| mic_t2 boom-arm mic | spr_prop_mic_t2 | ~30×34 | 0.18 | clamped to desk edge |
| ringlight_t1 | spr_prop_ringlight_t1 | ~56×130 | 0.68 | floor stand, ring below char eye-line |
| ringlight_t2 | spr_prop_ringlight_t2 | ~66×150 | 0.79 | taller pro stand, still < 1 U |
| phone_t1 desk tripod | spr_prop_phone_t1 | ~22×40 | 0.21 | tabletop tripod |
| phone_t2 floor tripod | spr_prop_phone_t2 | ~48×120 | 0.63 | chest height of char |
| milestone plaques ×4 | spr_decor_plaque_1k/10k/100k/1m | ~20×32 | 0.17 incl ribbon | ribbon-hung mini-frames off the rail |
| ribbon frames ×3(+1 spare) | spr_decor_frame_1..4 | ~22×34 | 0.18 incl ribbon | rail-hung on visible ribbon + bow |
| scallop garland segment | spr_decor_garland | ~160×22 | — | tiled along the picture rail |
| desk mug | spr_decor_mug | ~10×11 | 0.06 | desk styling |
| book stack | spr_decor_books | ~16×10 | 0.05 | desk styling |
| mini succulent | spr_decor_succulent | ~12×14 | 0.07 | desk styling |

## Hard rules

1. A prop missing its target height/width by >±10% after trim+resize is re-scaled or
   regenerated — no eyeballing into the composite.
2. Mic tiers are DESK-scale (≤ 0.18 U). Ring lights + phone_t2 are the only
   floor-standing gear; all stay under 0.8 U.
3. One pixel density: every prop NN-downscaled so 1 art px = 1 native px, matching
   character and shell. Single NN upscale (5×) at device render only.
4. Binary alpha (0/255 only), zero magenta fringe, 4 transparent corners per file.
5. Finish/material language: pale birch + rattan/cane + ivory, blush/sage/cream
   textiles, brass accents on gear (C1 palette). NOT the R2 warm-brown/terracotta set.
