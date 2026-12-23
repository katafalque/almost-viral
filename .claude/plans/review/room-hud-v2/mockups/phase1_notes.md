# PLAN-room-hud-v2 — Phase 1 mockup notes (decision gate)

Both options show the SAME inventory: bed(+blanket edge in sleep shot), desk, chair,
pc_t2, mic_t2, ringlight_t2, phone_t2, plant, shelf_decor, 4 milestone plaques, plus
new decor (rug, 2 posters, fairy-light/LED string, windowsill plant). Character frames
are the game's existing PNGs pasted unchanged (byte-identity spot-checked):
`spr_char_sitting_01` (A + B desk), `spr_char_sleeping_01` (B bed).

## Option A — Enhanced frontal (`optionA_full.png`)
- Same projection as live game; room bg + floor_ext stacked exactly like the Home
  screen, bg offset −128 instead of live −115 = floor band deepened by 13px (1x).
- Art cost: ZERO existing sprites need rework. Only additions are the 5 decor
  sprites in `mockups/decor/` (hand-pixelled, kit palette). Implementation is
  anchor placement + z-order only.
- Overlap design: chair back → character → desk front → PC/mic on desktop. Head
  reads above the monitor ("streamer facing camera"); feet visible under the desk.
  This replaces the current floating desk/chair/PC stack.

## Option B — 3/4 depth, Stardew-style (`optionB_desk.png`, `optionB_bed.png`)
- New shell, hand-pixelled from the kit's exact pixels (no generation): back wall
  fill in bg's wall color, window/curtains + trim + plank rows cropped 1:1 from
  `spr_room_bg`; left wall return = darkened wall parallelogram with slanted
  baseboard (the receding-floor cue). Wall band 176px, floor plane ~67% of screen.
- Furniture along two walls: desk group on back wall, bed along the left side
  (lower on the floor plane, y-sorted nearer). Ringlight/plant/rug/phone fill the
  plane at distinct baselines.
- Art cost if picked: room shell must become a real authored asset (the mockup
  shell is serviceable but deserves a polish pass: plank perspective, wall texture
  on the left return). ALL prop sprites survive as-is — they are frontal sprites
  y-sorted on a flat plane, which is exactly how Stardew furniture works. Bed is
  side-view so it can only sit horizontally; a bed running vertically along a side
  wall would need a new 3/4 top-down bed sprite (~1 new prop).

## Character legibility at 3/4 (decision-critical, honest read)
- Sitting-at-desk: reads perfectly — identical to A because the desk group stays
  frontal against the back wall. No rework.
- Sleeping-on-bed: reads well after alignment (head on pillow, blanket over legs);
  same assembly as the live game, just placed lower on the floor plane.
- Caveat: the mockups do not prove the WALK cycle across the deep floor plane.
  Frontal/side walk frames on a receding plane are the standard Stardew approach
  and should read, but expect the contact-shadow ellipse to feel slightly "flat"
  low on the screen. No sprite rework expected; flagged as residual risk.

## Slot maps (`optionA_slotmap.png`, `optionB_slotmap.png`)
17 named anchors, identical set in both options (positions differ):
bed_slot, desk_slot, chair_slot; gear lines pc_slot / mic_slot / light_slot /
phone_slot (every tier of a line renders at its line's slot — t0/t1/t2 swap in
place); decor_1..4 = plaques 1k/10k/100k/1m, decor_5 = plant, decor_6 = rug,
decor_7..8 = posters (future milestone decor reuses decor_n); shelf_slot,
led_slot. Convention: floor/furniture anchors = bottom-center pivot, wall
anchors = center pivot. 1x coords in `optionA_anchors.json` / `optionB_anchors.json`.

## Liberties taken (flag for human)
1. New decor sprites (rug, posters, lights, sill plant) are mockup-quality,
   palette-locked to the kit; they'd get a polish pass before shipping.
2. "LED strip" interpreted as warm fairy-light string + under-shelf run — neon
   strips fought the cozy palette. Reference jpeg used for STRUCTURE only; its
   dark neon palette was explicitly not applied.
3. Mic_t2 boom clamps the desk edge in front of the monitor's right side; phone_t2
   tripod parks on the rug (filming spot) rather than on the crowded desk.
4. B shows the desk group frontal on the back wall (not angled) — that is the
   Stardew convention and the only way the existing sprites survive unchanged.
5. Front-bottom floor strip (~y 500+ at 1x) is left sparse in both options: the
   in-game bottom nav + create button + reach chip cover it.
6. Blanket_edge appears only in the sleep shot (it is authored as an over-character
   overlay; on an empty bed it reads as a lump).

## Self-critique rounds
- Decor: 2 rounds (sun poster sun/horizon overlap fixed).
- Option A: 3 rounds (r1: ringlight collided with monitor/posters, bed pillow
  cropped off-screen; r2: ringlight still sliced bed silhouette; r3 pass).
- Option B: 2 rounds (r1: sleeping char lay beside the bed — 17px low; corner
  plant buried behind ringlight; r2 pass).
- Slot maps: 2 rounds (decor_1 label hidden under led_slot; bed_slot chip covered
  the phone tripod in B).
- Grayscale contrast check: copper hair/warm face separate from the sage chair in
  both; known candidate-C caveat (cream sweater is mid-tone vs room) unchanged.

## Pipeline
100% hand-pixel/composite (Python/PIL) from the existing kit. 0 gpt-image /
Codex generations. Scripts in `../work/` (`build_decor.py`, `build_optionA.py`,
`build_optionB.py`, `build_slotmaps.py`) — every PNG is reproducible.
