# Money-gear free-standing props — placement v2 (true in-game geometry)

Coordinate space: raw 258×559 room px, anchors are sprite TOP-LEFT, bottom edge = anchor.y + PNG height.

## Measured geometry (this round's ground truth)

- **Bed is NOT baked into `spr_room_bg.png`** — it is `spr_prop_bed.png` (200×69) drawn at **(0,332)** by `RoomDioramaView` (with `spr_prop_blanket_edge.png` on top at the same anchor). Opaque bed extent: **x 3–197, y 334–398** → front edge y=398, right edge x=197.
- Desk opaque: x 160–257, y 393–490 (anchor 158,346). Chair `spr_prop_chair.png` at (148,332) paints between the gear band and the desk. Shelf decor at (144,198): x 144–254, y 198–256. Plant opaque: x 6–55, y 402–467 (anchor 4,400; paints last).
- Stock ringlight (128,254): raw bottom 430, opaque feet row y=427. Approved reference feet line.

## Proposed anchors

| Prop | Sprite (w×h) | Anchor (x,y) | Bottom-edge y | Justification |
|---|---|---|---|---|
| Ring light T1 | `spr_prop_ringlight_t1.png` (68×176) | **(128, 254)** | 430 (opaque feet 426) | Exact stock slot: same raw size, same feet line 430; feet on floor 28px below bed front edge (398), left foot lands on open floor at x≈139. |
| Ring light T2 | `spr_prop_ringlight_t2.png` (76×192) | **(124, 238)** | 430 (opaque feet 429) | Stock feet line kept — **no fallback needed**; grown upward/wider, centered on the stock slot center (x=162). Feet rows y424–429 all below bed extent; left foot x≈126 on open floor; ring top overlaps wall and the shelf's lower corner (allowed); right side tucks behind chair/desk exactly like the approved stock. |
| Phone T1 | `spr_prop_phone_t1.png` (20×28) | **(62, 438)** | 466 | Front-left floor, right of the plant pot: occupies x62–81, pot opaque ends x=55 (6px clear); entire sprite below bed extent (top 438 > 398); bottom 466 ≤ 470 feed-sheet limit. |
| Phone T2 | `spr_prop_phone_t2.png` (26×51) | **(60, 415)** | 466 | Same zone, same visual foot line as T1: tripod feet on floor at 466; occupies x60–85, clear of pot (x≤55), bed (y≤398), desk (x≥160), and ringlight (x≥124). |

## Constraint verdicts

1. **Feet on visible floor** — PASS. All four bottoms in y426–466 (≥420), all below bed front edge y=398; nothing inside bed/desk/plant opaque silhouettes.
2. **Ring lights replace stock slot** — PASS, primary approach (feet line 430 kept); fallback nudge NOT used.
3. **Phone on open floor, not touching bed** — PASS. Front-left zone chosen (reads as its own little "content corner" vignette and keeps the bed/desk gap clearer for the ambient walker); bottoms 466 ≤ 470.
4. **No prop–prop silhouette overlap** — PASS. Phone x≤85 vs ringlight x≥124: 39px clear corridor remains in the gap for the ambient character.

## Composite recipe used (matches shipped paint order)

bg (0,0) → shelf_decor (144,198) → bed (0,332) → blanket_edge (0,332) → ringlight+phone [gear band 10–19] → chair (148,332) → desk (158,346) → pc, mic [gear band 20–29] → plant (4,400). Desk-cluster anchors unchanged: pc_t0 (166,348), pc_t1 (161,359), pc_t2 (163,361), mic_t1 (168,392), mic_t2 (170,376).

Note vs the task brief: the brief's composite list omitted bed/blanket/chair/shelf; they are shipped statics and were included so the composites are true to the game frame. Room bg path is `Assets/_Game/Art/Pixel/Room/spr_room_bg.png` (the `Art/Sprites/` copy is retired).

## Eyes-on verdict at 5x

Nothing stands on furniture: both ringlight tiers plant their visible feet (with baked shadows) on floor planks in front of the bed's front edge, matching the approved stock read; T2's taller mast/ring floats over wall+shelf edge cleanly. Phones sit flat on planks with their own shadows, clear of the pot. Gap stays readable — open corridor x≈88–124 plus the whole foreground. Silhouettes clean, no prop-on-prop collisions.
