# Sleeping-fit measurement log (SPEC-room-v2.md §7, executed per §11 step 9)

Measured 2026-08-25 from the imported assets (alpha-bbox analysis, PIL/numpy, inclusive pixel rows).

## §7 Step 1 — measurements

Character (204x204 canvases; "bottom edge" = inclusive bottom row + 1, the §6 convention
confirmed by the artist's own sitting composite 253 + 197 = 450):

| sprite | alpha bbox (incl.) | W_s | cx_s | by_s (bottom edge) |
|---|---|---|---|---|
| spr_char_sleeping_01 | x[17,185] y[140,196] | **169** | **101** | **197** |
| spr_char_sleeping_02 | x[16,185] y[140,196] | 170 | 100.5 | 197 |
| spr_char_sleeping_03 | x[17,185] y[139,196] | 169 | 101 | 197 |
| spr_char_idle_01 (§6 re-measure) | x[66,138] y[6,196] | 73 | **102** | **197** — spec's 197/273 CONFIRMED |

Bed: `spr_prop_bed.png` is **197x67** (not the spec prose's 195x80 — orchestrator addendum #1).
Bed-local -> canvas mapping with measured W/H: `x -> (118 - 197/2) + x = 19.5 + x`,
`y -> (435 - 67) + y = 368 + y`.

Daybed structure (bed-local px, from per-column alpha-top profile):
- left cane arm: x 1..12; pillows lean on it from x 13
- flat mattress surface row: **my = 25** (columns 64..169 flat at 21..26; sage throw sits at 23..26 over 144..169)
- right cane arm: x 170..195
- **mattress span between arm inner faces: [mx0, mx1] = [13, 169], width 156**

## §7 Step 3 — tolerance decision

`overhang = (W_s - (mx1 - mx0)) / 2 = (169 - 156) / 2 = 6.5 px per side`

**Band taken: `overhang <= 8` -> ACCEPT AS-IS** (no shift toward the head end needed; limbs
over a daybed edge is what a person on a daybed looks like). `bed_front_slot` still ships as
the always-visible §4.5 row-12 static slot (sort 22) per the ruled slot table + orchestrator
addendum #2 — the quilt front lip + draped-throw band grounds her feet regardless of band.

## §7 Step 2 — final anchor

```
char_bed.x = 19.5 + (13 + 169)/2 = 19.5 + 91 = 110.5 -> 110  (round toward the pillow/head end)
char_bed.y = 368 + 25 + 6(sink)  = 399
```

**Final `RoomLayoutSO._charBedAnchorNativePx` = (110, 399)** (replaces the (110, 412) sighting shot).

Sleeping canvas placement derived at runtime: canvasLeft = 110 - 101 = 9, canvasTop = 399 - 197 = 202.
Body span on canvas: x [25.5, 194.5] vs mattress canvas span [32.5, 188.5] — 7 px head-side overlap
onto the pillow block (correct read: head on pillow), 6 px foot-side under the bed_front throw band.
Head-left / feet-right orientation verified visually against the pillows-left daybed.
