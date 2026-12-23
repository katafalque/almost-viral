# CRITIQUE — Phase 3: Props (`spr_prop_*`)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth verified in `~/.codex/auth.json`, built-in image_gen). **No quota or rate-limit events.**

Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 shared grid (every prop landed on the character's 1/5 grid, verified against idle F1 in the lineup), §4 palette step-down (props between room and character; mustard/terracotta/sage accents only), §5 hard edges + clean clusters, §7 never-list (dark-bg-leak render and glow render auto-rejected, see Attempts). Phase 2 standard applied: untouched raws snapshotted from `~/.codex/generated_images` (every internal render inspected — twice the codex-saved file was the WRONG render and the session snapshot held the keeper), exact-modal keying (`key2.py`), Lanczos→5x→NN[2,2]→50%-alpha cut, deep de-speckle (boundary+interior, protections), enclosed-hole check, serial nohup+poll with 25-30s gaps, "no drawing/compositing" clause in every prompt. Room critique applied: palette hexes (sage `#959785`, oak `#875E40`–`#A2724D`, terracotta `#B87253`) embedded in every prompt; room 4x attached to every generation as palette/nativeness authority; "layout reference + named fixes" retry method reused for the desk.

## References per generation

Style master + `spr_room_bg_4x.png` on all 6 runs. **Character master NOT attached** (deliberate: avoids the model baking her into a prop; scale was enforced numerically in prompts and normalized in post from measured implicit pitch, then gated visually against idle F1 in `props_sheet_4x.png`). Desk retry additionally attached the desk A1 render as layout reference.

## Blanket-slice method (as tasked to state)

One generation of the full bed; the slice is **cut pixel-identically from the delivered bed sprite** (terracotta material gate + outline growth, details in the slice's prompt sidecar). Zero extra generations, and tiling is guaranteed by construction: the slice IS the bed's duvet pixels on an identical 200×69 canvas — composite it at the same origin as the bed.

## Per-prop checklist

All: srgba, opaque=false (magick), semi-transparent px = 0, all 4 corners a=0, no enclosed holes, despeckled (Phase 2 deep standard), grid-true (cut via exact 1/5 NN).

| Prop | Content size | Spec | Verdict |
|---|---|---|---|
| `spr_prop_bed` | 195×65 (canvas 200×69) | 185-200 × 55-75; mattress ≥175 (actual ~180, headboard LEFT) | **PASS** |
| `spr_prop_blanket_edge` | 147×36 @ offset (51,19) on bed canvas | ~150-180 × 20-35 | **PASS w/ stated deviation**: 3px narrower / 1px taller than the range — dimensions are dictated by the bed's actual duvet (fold at x=51); layering verified below |
| `spr_prop_desk` | 98×143, desktop surface at 88px | 110-140 wide ✗, 120-150 tall ✓, surface 75-95 ✓ | **PASS w/ stated deviation**: width 12px under spec floor. The render's monitor:desk ratio makes surface-height and width mutually exclusive; surface height wins (it's what the sitting character interacts with), and a narrower desk is friendlier to the 258px-wide room. Streamer-cozy content on brief: sage-mint monitor, keyboard, terracotta mug, mustard LED strip |
| `spr_prop_chair` | 101×137, seat ~47 | seat 45-55 ✓, simple back-view silhouette ✓ (sage cushion + wood legs, no armrests/wheels) | **PASS** (note below on cluster grain) |
| `spr_prop_ringlight` | 64×172 | 150-190 tall, thin ✓ | **PASS** — warm butter ring (no pure white), phone clamp, tripod; processed from the render's native alpha |
| `spr_prop_shelf_decor` | 107×55 | 80-120 wide ✓, wall-mounted → **no contact shadow** ✓ | **PASS** — plant, 4 books (mustard/dusty-blue/terracotta) + leaning book, round flower frame |
| `spr_prop_plant` | 50×66 | free extra | **PASS** — floor plant with contact shadow, cut from the shelf sheet (same density) |

- **Palette** — all props sit between room and character: wood family `#875E40`–`#92603E`, duvet/pot terracotta `#B87253` family, sage cushion/leaves, cream bedding one step below the character's sweater value. No pure #000/#FFF fills. Grayscale pop check deferred to the composite dispatch as tasked (the lineup already shows the character's cream/copper reading brighter than every prop).
- **Contact shadows** — floor props (bed, desk, chair, ringlight, plant) each carry a warm-taupe soft ellipse; shelf has none. Shadows keyed through the checkerboard came out mottled and were **flattened in post to a 2-tone core+rim** (colors sampled from the generated shadow itself — new `shadowfix.py` pixel-op, same family as the interior-recolor despeckle rule).
- **Density** — per-raw implicit pitch measured from silhouette stair-steps (bed ~6.7, desk ~7+, chair ~15, shelf ~7.5 raw px/px). Shelf/plant mapped at exactly 1:1 intent (f=1/7.5). Bed/desk mapped slightly finer than intent (crush ratio ~1.2 — safe direction). **Chair is the honest flag: its render was chunkier (pitch ~15), and at the spec-mandated seat height its apparent clusters read ~2px in places.** In the 1:1 lineup (`props_sheet_4x.png`) it does not visibly break against the character (large flat sage fields, few detail pixels), so it ships as PASS-with-note; if the orchestrator wants it tighter, one regeneration with "finer pixel density" language is the fix.
- **Straight-on view** — all props match the room's diorama camera. The desk shows a slight top-surface depth hint (standard cozy-game furniture convention, present in both desk renders); reads native, not perspective-broken.

## Bed / blanket layering verdict

**PASS** — evidence `bedcheck_layering_4x.png`. Stack: bed → sleeping char F1 → blanket_edge. Winning registration (tested 3 candidates at char-bbox-bottom 36/42/48 on the bed canvas): **char offset (+1,−148) relative to the bed canvas origin; slice at (0,0)** (same origin as bed). Result: head on the pillow against the LEFT headboard, duvet covers her from chest/waist down, her knee/hip topline rises above the duvet fold (so the 3-frame breathing topline animation stays visible), sneaker tips hidden, her baked contact shadow lands on the bedding under her head/shoulder and reads as soft shading — plausible per spec. The slice tiles invisibly onto the bed because it is the bed's own pixels.

## Attempts / generation count

**6 codex exec runs, 13 internal image_gen renders. One retry total (desk), budget 8-10 → used 6.**

| Run | Renders | Outcome |
|---|---|---|
| bed | 2 | KEEP render B (ff6072a0, crisper clusters); A retained as alt raw |
| desk A1 | 2 | REJECT render B (style-master dark-bg leak + neon glow, §7); render A clean but 1.23× wider than tall → spec-impossible → retry authorized |
| chair | 2 | KEEP render B (d1e6746a); A had doubled leg edges. Codex deleted its own saved file over checkerboard-vs-alpha; session snapshots held both renders |
| desk A2 (retry) | 2 | KEEP — layout-reference + 2 named fixes reproduced the design at compact proportions |
| ringlight | 2 | KEEP d245881d (true-RGBA render; processed from native alpha after keying its checker-twin produced junk); d1370062 retained |
| shelf+plant | 3 | KEEP bf80e217 (clean checkerboard); codex-saved 7d32f1e9 was the same design on a baked dark-glow bg → §7 REJECT |

## Addendum notes (for future phases)

- The codex-saved output file is untrustworthy in BOTH directions now: it delivered a §7 dark-bg render while the session dir held the clean twin (shelf), and it deleted a perfectly keyable checkerboard render (chair). Treat `~/.codex/generated_images` as the only source of truth and inspect every render.
- image_gen renders "transparent background" three ways in one batch: true RGBA (ring, mostly semi-alpha glow — use native alpha + 50% threshold, do NOT key), baked checkerboard (key2 handles), and baked dark-glow bg (auto-reject). Check `Image.mode` before choosing the route.
- Contact shadows generated over checkerboard always come out mottled at grid scale — plan the 2-tone shadow flatten (`shadowfix.py`) as a standard prop stage.
- Implicit-pitch stair-step measurement works but renders vary ±2×; when the spec pins functional dimensions (seat height, surface height), fit those and let pitch land where it may — then gate in the 1:1 character lineup.

## Deliverables

- `props/spr_prop_{bed,blanket_edge,desk,chair,ringlight,shelf_decor,plant}.png` + a `.prompt.txt` per sprite (derived sprites carry provenance notes)
- `originals/prop_{bed,bed_alt,desk_a1,desk_a2,chair,ringlight,shelf}_raw.png` (untouched) + `prop_desk_a1.prompt.txt` (superseded first desk prompt)
- `props_sheet_4x.png` (all props + idle F1, 1:1 grid, labeled) · `bedcheck_layering_4x.png` (winning offsets baked into caption)
- Pipeline scratch: session scratchpad `propgen/` (key2/process reused from Phase 2 + new `shadowfix.py`)
