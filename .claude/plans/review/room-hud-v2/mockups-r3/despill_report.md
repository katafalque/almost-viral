# Prop pack despill report (R3 supplement 2)

Date: 2026-08-25 · sprite-artist · **0 AI generations** — fully deterministic, scripted pass.
Script: `../work-r3s2/despill.py` (idempotent/re-runnable; verified: second run produced
byte-identical md5s for all 28 outputs). Pre-despill originals archived byte-exact in
`props_pre_despill/` (27 props + the pre-despill `spr_prop_bed_front.png`).

## Defect and root cause

Residual magenta/plum chroma-key color on **opaque** pixels (silhouette-edge fringe plus
interior speckle where the magenta sheet showed through gaps — plant canopy, wicker
lattice holes). The R3 fringe audit only checked semi-transparent alpha, so opaque
contaminated pixels passed. **Audit rule going forward: fringe checks must scan opaque
pixel color, not just alpha.**

## Classifier (detection)

```
contaminated := alpha > 0
             AND hue in [290, 335]                  (magenta..warm-plum band)
             AND chroma (max-min) > 10
             AND r >= b - 2                          (warm-magenta side)
```

- Tuned against the reported offenders; rank order reproduced exactly
  (desk > plant > shelf > chair > bed). Absolute counts are higher than the Phase-2
  estimate (~348) because that estimate was edge-restricted; interior speckle
  (plant canopy, lattice holes) is equally real contamination — every cluster was
  **visually verified at 3–5x zoom, per file, before fixing**.
- `r >= b - 2` separates fringe (magenta blends warm: r ≥ b) from legitimate
  violet art, and still catches the one near-pure-magenta px on mic_t2 (144,22,146).
- **Exemption (documented, visually verified):** `spr_decor_plaque_1m.png` gem rect
  x∈[6,26], y∈[16,32] — the 1M diamond's orchid/violet facets (e.g. 222,115,241;
  247,147,217) legitimately sit in the hue band. 4 pixels exempted, file delivered
  **unchanged**. No other file needed an exemption.
- Deliberate look-alikes correctly left alone: chair/bed rose cushions & mattress
  (hue ≥ 335), dark-plum lattice-hole shadows and outlines (violet-side/out-of-band,
  same family notes.md records as legit bed colors), shelf plant's berry blossoms
  (hue 336–347, r−b ≈ 40–64), ringlight pink accents (hue ≥ 340).

## Fix (repair)

Per contaminated pixel: RGB replaced by the per-channel median of all
**non-contaminated opaque pixels of the original image** in the smallest Chebyshev
ring (r=1, then 2, …) around it. No resampling, no alpha edits; replacements are
computed only from original clean pixels (order-independent, deterministic).
Safety fallback (median re-classifying as contaminated) never triggered.

## Per-file results

Verified per file, from disk: classifier re-run on output = **0** contaminated px;
output alpha **byte-identical** to input (assert); pixels differing from input occur
**only** at classified pixels (assert), diff count = classified count everywhere.

| file | before | after | diff px | alpha |
|---|---|---|---|---|
| spr_prop_desk.png | 154 | 0 | 154 | identical |
| spr_prop_plant.png | 150 | 0 | 150 | identical |
| spr_prop_shelf.png | 95 | 0 | 95 | identical |
| spr_prop_chair.png | 81 | 0 | 81 | identical |
| spr_prop_bed.png | 50 | 0 | 50 | identical |
| spr_prop_ringlight_t1.png | 34 | 0 | 34 | identical |
| spr_prop_ringlight_t2.png | 30 | 0 | 30 | identical |
| spr_prop_mic_t2.png | 22 | 0 | 22 | identical |
| spr_prop_phone_t1.png | 17 | 0 | 17 | identical |
| spr_decor_frame_2.png | 15 | 0 | 15 | identical |
| spr_decor_garland.png | 15 | 0 | 15 | identical |
| spr_decor_frame_4.png | 14 | 0 | 14 | identical |
| spr_prop_pc_t2.png | 11 | 0 | 11 | identical |
| spr_prop_phone_t2.png | 10 | 0 | 10 | identical |
| spr_prop_rug.png | 7 | 0 | 7 | identical |
| spr_prop_pc_t0.png | 4 | 0 | 4 | identical |
| spr_decor_frame_1.png | 2 | 0 | 2 | identical |
| spr_decor_frame_3.png | 2 | 0 | 2 | identical |
| spr_decor_succulent.png | 2 | 0 | 2 | identical |
| spr_decor_books.png | 1 | 0 | 1 | identical |
| spr_decor_mug.png | 1 | 0 | 1 | identical |
| spr_decor_plaque_10k.png | 1 | 0 | 1 | identical |
| spr_decor_plaque_1m.png | 0 (4 exempt gem px) | 0 | 0 | identical |
| spr_decor_plaque_100k.png | 0 | 0 | 0 | identical |
| spr_decor_plaque_1k.png | 0 | 0 | 0 | identical |
| spr_prop_mic_t1.png | 0 | 0 | 0 | identical |
| spr_prop_pc_t1.png | 0 | 0 | 0 | identical |
| **TOTAL** | **718** | **0** | **718** | all identical |

## spr_prop_bed_front.png (phase3-assets)

Regenerated from the **despilled** bed using the recorded mask (= alpha>0 of the
previous bed_front, per notes.md: "pixels outside the recorded mask are alpha 0").

- Kept pixels: **5265** (matches the notes.md record exactly); alpha byte-identical
  to the pre-despill bed_front.
- Invariant proof: `alpha_composite(bed, bed_front)` vs bed → `ImageChops.difference`
  **bbox = None** (asserted in-script and re-verified from disk).
- Refreshed proof sheet: `../phase3-assets/bed_front_overlay_proof.png`
  (rows: bed / bed_front / composite / diff×64 — diff row all black).

## Out of scope, checked

- `shell_final.png`: classifier run → **0 contaminated px**. Not modified (byte-untouched).
- Character sprites, avatars, everything under `Assets/`: not touched.

## Visual QC

Before/after panels reviewed at 3–5x for desk, plant, shelf, chair, bed, ringlight_t1:
fringe/speckle gone, silhouettes unchanged, replacement colors blend into local
material; all deliberate pinks/plums/gem violets intact.
