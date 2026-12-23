# CRITIQUE — Phase 3: Room Background (`spr_room_bg`)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth verified in `~/.codex/auth.json`, built-in image_gen). No quota or rate-limit events.

Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 shared grid/density (room delivered on the same 1/5 grid the 192px character lives on), §4 palette rules + §8 logged contrast concern (room a deliberate muted/darker step below the character; grayscale check performed), §5 clean clusters, §7 never-list. Phase 2 learnings applied: untouched raws snapshotted (codex's saved file cross-checked against `~/.codex/generated_images` copy), "no drawing/compositing; image_gen output must itself satisfy" clause in both prompts, review only at 4x, serial nohup+poll generations.

## Canvas choice

**258×559** (= 1290×2795 logical at 5x). Chosen over 560 because 1290/5 = 258 exactly and 559 truncates 2796/5 = 559.2 — keeps the horizontal axis exact and leaves the vertical 1 logical-5px-unit short of 2796, absorbed by screen-fit scaling. Full-bleed **opaque flat RGB** (PNG24, no alpha — verified `opaque=True`, 3 channels): the room IS the background, no transparency wanted.

## Attempts: 2 exec runs, 2 image_gen renders

| # | Result | Verdict |
|---|---|---|
| A1 | Layout landed on spec (floor line 60.3%, window top ~18% / sill ~44%, curtains, empty). | REJECT: floor read as busy brick-like short planks, oversaturated orange; baked gray drop shadows around curtains. |
| A2 | New generation with A1 attached as layout reference + 2 named fixes. | **KEEP**: long calm planks, shadows gone, layout/palette preserved. |

Recipe per render: 1024×1536 raw → center-crop 709×1536 (target aspect 0.4615, content composed in central 65% band per prompt) → box-filter resize to 258×559 → quantize 32 colors, no dither. Point-sample route was evaluated side-by-side at 8x and rejected (7468 colors, pepper noise on planks vs 30 clean colors, no visible crispness loss).

## Checklist

- **Layout zones** — PASS. Floor line y=337 (60.3% wall / 39.7% floor, spec 62/38 ±2). Window a little left of center (top y≈100, sill y≈246) with dusty-terracotta curtains; large calm wall field right of the window and below-window band for shelf / ring light / decor sprites. Floor band 208px deep, fully clear: **bed zone left, desk zone right** (window sits left-of-center so the taller right wall suits the desk + monitor/ring-light cluster; either handedness works — the floor is uniform). **No rug baked in** (my call: keeps both prop zones perfectly clean; a rug can ship later as its own flat prop sprite if wanted).
- **Density / detail parity** — PASS. True 258×559 grid, one final pixel = one grid pixel = one sweater pixel. Detail scale read against the 192px character in the composite: skirting ~4px, window frame bars ~4-5px, plank seams 1px — consistent with the character's feature scale; background stays deliberately quieter than the character per §4.
- **Palette step-down** — PASS. 30 colors. Wall sage `#959785`/`#969886`, skirting/frame wood `#875E40`–`#92603E` family, floor dusty oak `#A2724D` base / `#976A48` shade / seams `#8C6243`, curtains terracotta `#B87253`/`#B87C5F`, sky `#BBD5DD`. No cream/off-white fields anywhere near the sweater's value; darkest `#5C3E2B`-range (92,62,43), lightest (225,231,231) — **no pure #000 / #FFF**. Room sits one muted step below the character while staying in her warm family.
- **Grayscale separation (Gate-1 §8 concern)** — **PASS**, evidence `roomcheck_grayscale_4x.png`. Values: wall ≈148, floor ≈129 vs character sweater ≈220+, denim ≈185-ish, copper hair ≈115–125 but heavily textured against the flat wall, mustard sneakers light against floor. Silhouette reads instantly in grayscale; sweater does not get swallowed (cream-wall failure mode explicitly avoided).
- **Grid integrity** — PASS. Judged at 4x (`spr_room_bg_4x.png`): crisp single-grid pixels, no scaling mush, no sub-pixel artifacts; quantized clean ramps, no banding on curtains.
- **Scale sanity** — PASS, evidence `roomcheck_scale_composite_4x.png`: idle F1 at 1:1 grid scale, feet on y=440 (mid-floor). Character = 34.4% of room height; window/skirting/floor depth proportions read as a correct room around her (sill sits near head height at mid-floor stance, i.e. chest height when walking the back of the floor band — standard side-scroller convention).
- **Never-list** — PASS: no mixed densities, no furniture/effects, no painterly rendering, no style-master background leak (opaque asset), no baked directional shadows (A2 fix), no vignette.

## Addendum notes (for future phases)

- For opaque background assets the box-resize → 32-color quantize route beats point-sampling (clean §4 palette, kills raw speckle) — reserve point/NN for transparent sprites where quantize would eat AA intent.
- Attaching the previous attempt as an explicit "layout reference + named fixes only" produced a near-exact layout hold on a fresh generation — cheaper than an edit call and avoids edit-drift.
- Room content composed in the central 65% band survives the 0.667→0.4615 aspect crop with zero loss; keep this clause for any future full-bleed vertical asset.

## Deliverables

- `spr_room_bg.png` (258×559, PNG24 opaque RGB) + `spr_room_bg_4x.png` + `spr_room_bg.prompt.txt`
- `originals/room_a1_1024x1536.png` (+ its prompt), `originals/room_a2_1024x1536.png` (untouched raws)
- `roomcheck_scale_composite_4x.png`, `roomcheck_grayscale_4x.png`
