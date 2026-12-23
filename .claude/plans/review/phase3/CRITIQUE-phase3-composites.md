# CRITIQUE — Phase 3: Sitting Pose + Composite Mockups

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth verified in `~/.codex/auth.json`, built-in image_gen). **No quota or rate-limit events.**

Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 one density (all mockups assembled at the true 1:1 grid 258×559, NN 4x for review only), §2 contact shadow baked into the sitting frame, §3 identity lock named verbatim (bun+gold scrunchie, gold glasses at family weight, cream cable-knit, cuffed mom jeans, mustard sneakers, NO tote), §4 palette (character most saturated; grayscale evidence below), §5 hard edges / 0 semi-px, §6 delivery + alpha verification, §7 never-list. Phase 2 standard applied in full: untouched raws snapshotted from `~/.codex/generated_images` (codex-saved file cross-checked — both internal renders inspected), key2 exact-modal keying, Lanczos→1024→center-crop 1020→1/5 NN[2,2]→204 with 50% alpha cut, feet registration to y=196, deep de-speckle, "no drawing/compositing" clause in the prompt, serial nohup+poll. Room/props critiques applied: layout zones (floor line y=337, bed LEFT, desk RIGHT), proven bed layering recipe bed(0,0)+char(+1,−148)+blanket(0,0), depth staggering via distinct prop lower-edge y (diorama depth bands).

## Part 1 — `props/spr_char_sitting_01.png`

**Attempts: 1 codex exec run, 2 internal image_gen renders (budget 3 — used 1).**

| Render | Outcome |
|---|---|
| exec-ee3e6eac | **KEEP** — glasses clearly present at family weight, both gold earrings, focused slightly-down gaze; densest family match to idle F1 |
| exec-ef11110e | REJECT (kept as `originals/char_sitting_raw_alt.png`) — pose fine but glasses nearly invisible = identity-lock failure |

**Head-size correction (the one deviation worth noting):** both renders landed the head at ~48px vs idle's 45px. Fixed in post, not by regeneration: pre-scale 45/48 at 1254 (Lanczos, nearest-opaque RGB fill to prevent dark edge fringe), then the standard grid cut.

Checklist:
- **Head size = idle EXACTLY**: bun top y=39 → chin y=83 = **45px** (idle F1: y6→y50/51 = 45px). PASS (measured on ruled 8x crops).
- Pose: upright upper body, facing viewer, hands forward/down resting at knee level (hidden behind desk in composite), thighs horizontal toward viewer, lower legs plausible. Pleasant focused expression, eyes open with highlights, gaze slightly down. PASS.
- Identity lock: bun + gold scrunchie, wispy bangs, freckles/blush, gold earrings, gold glasses (fainter than idle after downscale but present and readable — honest note), cream cable-knit, cuffed jeans, mustard sneakers visible, NO tote. PASS.
- Format: 204×204 srgba, opaque=false, 4 corners a=0, **0 semi-transparent px**, despeckled (51 boundary + 31 interior px), no enclosed holes, character+contact shadow only. PASS.
- Registration: content **67×158**, cx=101, feet bottom y=196. Seated height 158 vs spec estimate 130–150: **8px over the estimate** — the render folds the legs less than assumed; head-size match was the hard gate and wins (rescaling further would shrink the head below 45). Stated honestly; the desk occludes everything below mid-thigh anyway.

## Part 2 — Anchor table (canvas top-left offsets on the 258×559 room; implementer scene anchors)

| Sprite | canvas (x,y) | content bbox in room | depth line (content bottom) |
|---|---|---|---|
| `spr_room_bg` | (0,0) | 258×559, floor line y=337 | — |
| `spr_prop_shelf_decor` | **(144,198)** | (146,200)-(250,254) | wall-mounted |
| `spr_prop_bed` | **(0,332)** | (3,334)-(197,398) | 398 (back band) |
| `spr_char_sleeping_01` | **(1,184)** = bed origin + (+1,−148) proven recipe | (18,324)-(186,380) | on bed |
| `spr_prop_blanket_edge` | **(0,332)** (same origin as bed) | (51,351)-(197,386) | on bed |
| `spr_prop_ringlight` | **(128,254)** | (130,256)-(193,427) | 427 |
| `spr_char_idle_01` | **(10,249)** | (76,255)-(148,445) | feet 445 (mid band) |
| `spr_prop_chair` | **(148,332)** | (150,334)-(250,470) | 470 |
| `spr_char_sitting_01` | **(99,262)** | (167,301)-(233,458) | feet 458; cx=200 = chair/monitor center |
| `spr_prop_desk` | **(158,346)** | (160,348)-(257,490) | 490 (front band); monitor top y=348, desktop surface top y=402 |
| `spr_prop_plant` | **(4,400)** | (6,402)-(55,467) | 467 (front-left) |

Stack order (painter's): room → shelf → bed → [sleeping: char → blanket] → ringlight → [idle: char] → chair → [sitting: char] → desk → plant.

Known-constraint solution: bed (200w) + desk (98w) don't fit side by side in 258 — solved by depth bands: bed bottom 398 (back, against skirting), char 445–458 (mid), chair 470 / desk 490 / plant 467 (front). The desk cluster overlaps the bed's foot horizontally (x160–197) but sits 92px lower — reads as clean diorama depth, no impossible overlap.

## Per-mockup verdicts (judged eyes-on at 4x)

- **`mockup_room_idle_4x.png` — PASS.** She stands at her default spot on the mid floor band, feet y=445, in front of the bed foot with clear depth. Layering correct (she overlaps bed behind her, ring light behind her right shoulder, chair/desk in front-right at lower depth). All contact shadows on plausible ground. One density everywhere. Character clearly most salient (cream/copper vs muted sage/oak).
- **`mockup_room_sleeping_4x.png` — PASS.** Proven recipe holds in-room: head on pillow at LEFT headboard, duvet fold at x=51+0 — **chest band verified at 6x zoom: cream sweater shoulder/chest AND jean hip topline visible above the fold**, so the 3-frame breathing topline stays visible. Blanket slice tiles invisibly (it is the bed's own pixels at identical origin). Sneaker tips hidden. No glasses (correct for sleep set).
- **`mockup_room_sitting_4x.png` — PASS.** Sandwich reads exactly as specced: chair back visible around/behind her head and shoulders, she peeks fully above the monitor (chin y=345 clears monitor top y=348 — first draft at feet 466 cut her mouth; raised 8px), monitor screen toward viewer, hands/lap hidden behind desk, sneakers + chair rear leg visible in the under-desk leg gap grounding her on the floor. Ring light beside the desk, circle clear of her head. She is unambiguously seated AT the desk.
- **`mockup_room_idle_grayscale_4x.png` — PASS** (Gate-1 §8 contrast evidence). Sweater/sneakers ≈ 210–230 vs wall ≈148 / floor ≈129; character separates instantly from room AND props (props sit between: chair sage ~150s, bed duvet ~140s, wood ~110s). Only comparably-bright fields are the small pillow and thin ring — neither adjacent nor competing.

## Attempts / generation count

**Cumulative this dispatch: 1 codex exec run, 2 image_gen renders (sitting). Composites: 0 generations (pure assembly, 2 assembly iterations — only change: char_sit y 270→262).**

## Addendum notes (for future phases)

- Chained pose edits render the head ~5–8% large when the body folds (model preserves figure-to-canvas ratio, not head scale). Plan the head-height ruler check + high-res pre-scale (with nearest-opaque RGB fill before Lanczos) as a standard stage for any non-standing pose.
- The seated-at-desk sandwich needs the chin to clear the desk sprite's monitor top row — anchor the seated char by **chin row vs monitor top (desk_y+2)**, not by feet.
- Assembly-only mockups at 1:1 then NN 4x guarantee §1 density by construction; never compose at 4x.

## Deliverables

- `props/spr_char_sitting_01.png` (+ `.prompt.txt` with provenance note) · `originals/char_sitting_raw.png` (keeper, untouched) · `originals/char_sitting_raw_alt.png` (rejected twin)
- `mockup_room_{idle,sleeping,sitting}_{1x,4x}.png` · `mockup_room_idle_grayscale_{1x,4x}.png`
- Compositor with the anchor table: session scratchpad `compgen/compose_mockups.py`
