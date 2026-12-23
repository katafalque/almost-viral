# Room v2 — Phase 1 R3 Stage 2: Placement Study (written BEFORE generation)

Question set by the visibility mandate: does the full simultaneously-visible inventory fit
FULLY VISIBLE (no meaningful prop-on-prop occlusion, nothing squeezed) in a single
258×560 frame — or does the room canvas grow, with 258×560 demoted to camera viewport?

## Inventory that must be on screen at once (max progression state)

Frontal projection: props standing against the wall or on the mid-floor occlude anything
behind their x-span. Two rows exist visually (wall row vs mid-floor row), but a mid-floor
prop still needs clear wall behind it to stay legible.

| item | content width (native px, from scale contract) | row |
|---|---|---|
| bed (daybed) | 195 | wall |
| ladder shelf | 82 | wall |
| desk | 115 | wall |
| olive tree plant | 58 | wall/corner |
| ringlight_t2 | 66 | mid-floor (needs clear wall behind) |
| phone_t2 tripod | 48 | mid-floor (needs clear wall behind) |
| chair + character | inside desk footprint | — |
| rug | flat floor dressing (gear may stand ON it) | floor plane, no frontage cost |

Frontage math:
- wall row: 195 + 82 + 115 + 58 = **450 px**
- mid-floor gear needing clear wall backdrop: 66 + 48 = **114 px**
- breathing gaps (7 junctions × ~10–14 px): ≈ **80 px**
- **total ≈ 645 px** vs 258 px available in a single frame.

**Verdict: single screen fails by ~2.5×.** The live/R2 mockups only "fit" by stacking
the ringlight in front of the bed and squeezing the desk group — exactly what the
mandate now forbids.

## Chosen canvas: 645×560 native (2.5 viewports wide, same height, same pixel density)

- 645 = 2.5 × 258 exactly — clean camera math, and the frontage total lands on it.
- Height stays 560 (wall/floor proportions of the approved C1 shell are untouched;
  vertical space was never the problem).
- Device render unchanged in kind: one 5× nearest-neighbor upscale → 3225×2800,
  bottom-cropped 4 rows → 3225×2796. The camera shows a 1290×2796 window (258×~559
  native) and pans horizontally as the character moves. Camera x ∈ [0, 387] native.

## Zone plan (x-spans in native px, canvas 0..645)

Shell architecture: wall-floor seam y=365, picture rail y≈80, baseboard 14 px,
arched window (137×185) centered x≈118 over the bed, sill bottom y≈280
(= 85 px / 0.45 U above the seam — RAISED per orchestrator ruling 2).

| slot | anchor (center-bottom) | x-span | zone |
|---|---|---|---|
| bed | (118, 435) | 21–216 | sleep |
| ladder shelf | (253, 442) | 212–294 | mid |
| phone_t2 | (330, 468) | 306–354 | mid stage (on rug) |
| ringlight_t2 | (390, 470) | 357–423 | mid stage (on rug) |
| rug | (375, 488) | 309–441 | mid stage floor |
| desk | (486, 470) | 428–543 | work |
| chair + char | (470, 440/450) | 434–506 | work (inside desk group) |
| plant | (586, 452) | 557–615 | right corner |
| plaques ×4 | (440/472/504/536, 170) | wall above desk | work |
| ribbon frames ×3 | (24, 212) (204, 208) (340, 200) | wall | spread |
| garland | rail, tiled full width | 0–645 | shell-wide |

Vertical: all furniture baselines ≤ 475; bottom 85 px (y 475–560) stays sparse for
nav/[+] UI across the full width. Rug (flat) dips 13 px into the reserve — same
liberty R2 shipped and the human accepted. Front-standing gear tops (ringlight_t2
top y≈320, phone_t2 top y≈348) stay below the raised sill line (y=280) AND out of
the window's x-span entirely — ruling 2 satisfied twice over.

## Camera positions (viewport study to be delivered as mockup_view_*.png)

| camera | x-window (native) | fully-visible slots |
|---|---|---|
| cam_bed x=15 | 15–273 | bed, window, frame_1, frame_2, garland run, shelf (212–294: 21 px cut → fully covered by cam_mid) |
| cam_mid x=180 | 180–438 | shelf, phone_t2, ringlight_t2, rug, frame_3 |
| cam_desk x=357 | 357–615 | ringlight_t2, desk, chair, character, desk gear, plaques ×4, plant |

Every slot is fully legible in at least one camera position; no slot is only ever
seen straddled. Boundary checks: ringlight 357–423 ⊆ cam_desk 357–615 ✓ and
⊆ cam_mid ✓; plant 557–615 ⊆ cam_desk ✓; bed 21–216 ⊆ cam_bed ✓.

Anchors may shift ±6 px at composition time to the actual generated shell features
(window landing position); final `anchors.json` is the authority.

**Post-composition amendment:** final anchors (authority: `anchors.json`) shifted from this
study by: shelf 253→262, phone 330→332, rug 375→370, ringlight 390 (unchanged), desk 486
(unchanged) — driven by measured content widths after extraction; all camera-coverage checks
re-verified against the final spans in the delivered views.
