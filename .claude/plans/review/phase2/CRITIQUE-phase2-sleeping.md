# CRITIQUE — Phase 2: Sleeping Animation + Zzz FX (PLAN-pixel-pivot)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth, built-in image_gen)
Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 grid/density (density derived per-raw from head measurement, see below), §2 proportions + contact shadow (soft warm-taupe ellipse under the body line), §3 identity lock named verbatim in every prompt, §5 hard edges (50% alpha threshold, 0 semi-px), §6 delivery format + separate FX sprite (no zzz baked into character frames), §7 never-list.
Accumulated learnings applied: chained frames; untouched raws snapshotted from `~/.codex/generated_images` (every internal render inspected — codex's saved file never trusted as the only candidate); exact-modal-tone keying (`key2.py`, selfie standard); silhouette-gated hole-fill (1px enclosed holes filled by neighbor median, F1 ×2, F3 ×1); deep de-speckle with gold/face protections; **register AFTER despeckle** (thinking-addendum recommendation adopted as standard order — caught the bottom-row fringe trap again on F1 and F2); pose-mirroring check on every internal retry render (none mirrored this time); "no drawing/compositing" clause in every prompt.

## Decisions (as tasked to state)

- **Frame count: 3.** F2 (subtle mid-breath) + F3 (peak inhale) — see Attempts for how both came from one run. A pure 2-frame F1↔peak would pop at sleep cadence; the mid frame makes the ping-pong ease. Loop order: **F1 (exhale) → F2 (mid) → F3 (peak) → F2 → wraps to F1**.
- **Canvas: 204×204 kept.** The lying body content is **169–170px long** (incl. contact shadow) at shared density — fits with 17–19px side margins; no wide canvas needed. NOTE: this exceeds the plan's rough 130–160px guess because the rendered curl is gentle (knees only slightly bent); density is the inviolable constraint and it is verified via head size (below), so the extra length is correct, not oversized.
- **Glasses: OFF** (per spec). Identity verdict below — PASS, no glasses-on variant needed.
- **Sneakers: ON** (mustard low-tops kept, cozy-cartoon convention). Reasoning: with the gold glasses gone, the mustard sneakers preserve a signature palette anchor; also avoids inventing a new sock design mid-set.
- **Bun: kept intact** (not loosened) with gold scrunchie clearly visible — maximizes identity without glasses and guarantees cross-frame consistency.
- **Tote: absent** in all frames (she's sleeping), as tasked.
- **Orientation:** head LEFT, feet RIGHT, straight-on side view (not bird's-eye) — verified on all renders; no mirrored variant appeared.

## Raw format + density derivation (new this animation)

image_gen returned **1536×1024 landscape** raws for the lying pose (not the usual 1254² — codex itself retried demanding 1024² and was refused by the tool both times; harmless). The fixed 1254-recipe scale therefore could not be assumed. Density was derived by head measurement: F1 raw head span (bun-top→chin) ≈ 325–335px; at the first-guess scale the grid-cut head measured 48px vs idle's 45 (+7%, face 26 vs 24). Final scale **f=0.128** (Lanczos to 5× target → exact 1/5 NN, [2,2] pick, 50% alpha threshold) lands the head at **45px and face at 24px — pixel-identical to the idle family**. F2/F3 raws matched F1's render scale (keyed widths 1326/1331/1329-ish), so the same f was used for all frames — no per-frame scale corrections.

**Head-size vs standing check (as tasked): sleeping head bun-top→chin = 45px, idle F1 = 45px; face height 24px vs 24px. MATCH.**

## Chaining

| Frame | Refs attached (identity ← / motion ←) |
|---|---|
| F1 | front master + side master (new pose) |
| F2 | front master + `originals/sleeping_01_1024.png` (keyed F1) |
| F3 | same exec run as F2 — second internal render of the same chained edit (peak variant) |

## Per-frame checklist

All frames: 204×204 srgba, opaque=False, all 4 corners a=0, **0 semi-transparent px** (magick + Pillow). Character + contact shadow only — no bed, no blanket, no pillow, no zzz (§6). No never-list violations (§7). Identity per frame (6x head strip vs master + idle F1): copper-auburn messy bun WITH gold scrunchie, wispy bangs, freckles + soft blush, gold earring, cream cable-knit, cuffed light-blue mom jeans, mustard low-tops, warm-taupe elliptical shadow under the body line — present on every frame; glasses and tote correctly absent on every frame. Face emotion: peaceful closed-eye sleep with soft lash curves — reads serene, not "empty".

Inclusive pixel coords; registration law for lying pose: body-underside/bbox bottom constant, cx constant ±1, breathing moves the TOP only.

| Frame | Pose | bbox | size | cx | bottom | top y0 | enclosed bg removed @raw | detached neutral @raw | de-speckle @204 (det/bnd/int) | holes filled | Verdict |
|---|---|---|---|---|---|---|---|---|---|---|---|
| F1 | exhale, settled | (17,140)-(185,196) | 169×57 | 101.0 | 196 | 140 | 328 | 151 | 0/31/40 | 2×1px | PASS |
| F2 | mid-breath | (16,140)-(185,196) | 170×57 | 100.5 | 196 | 140 | 194 | 22 | 0/26/52 | 0 | PASS |
| F3 | peak inhale | (17,139)-(185,196) | 169×58 | 101.0 | 196 | 139 | 961 | 47 | 1/36/39 | 1×1px | PASS |

## Registration

- Bbox bottom (body underside incl. shadow): **196 on all 3 frames**. cx 101.0 / 100.5 / 101.0 — max drift 0.5px.
- Breathing moves the top only: torso topline (x60–120) F1 ≈ F2 (±1px shimmer), **F3 rises 2–6px** through shoulder/chest/hip; global bbox top 140/140/139. Feet lift 1px at peak (breath-through-body; reads organic, not travel). Head top lifts ≤1px at peak — "imperceptible head lift" per prompt.
- F2 was x-aligned to F1 by best-alpha-overlap search (dx=0 won); F3 dx=+1 won. Bottom-row fringe trap: despeckle removed row-196 boundary px on F1 and F2; register run AFTER despeckle restored bottom=196 (standard order per thinking addendum).

## Glasses-off identity verdict (honest)

**PASS.** In the 6x head strip against the master and idle F1, she is unambiguously the same character: the copper-auburn bun + gold scrunchie silhouette is the dominant identity feature and survives the lying pose; wispy bangs, freckles + blush, gold earring, and the exact skin/hair palette carry the rest. The closed-eye face keeps her brow shape and soft mouth. The glasses-on fallback variant was NOT needed and was not generated.

## Motion & loop assessment

- Reads as slow sleep breathing: long settled exhale (F1), soft shimmer to mid (F2), clear chest/shoulder/hip rise to peak (F3), back through mid. Delta heatmaps: F1↔F2 diffuse low-amplitude texture shimmer; F2↔F3 a clean silhouette band along the entire torso topline — the readable breath.
- Adjacent deltas (alpha-masked, >10 RGB sum): F1→F2 5248, F2→F3 6088, F3→F1 5672 — uniform, inside the approved family range (5.2–7.2k). All three frames one render family (F2/F3 literally from one run), no pop.
- Denim tone check (montage suspicion): mean denim RGB 108/146/181 vs 109/151/185 vs 105/145/184 — no tone flicker; the montage impression was shading-pattern difference only.
- Suggested playback (night cadence ~1–2fps): **F1 800ms → F2 350ms → F3 900ms → F2 350ms** (matches `sleeping_preview_2x.gif`). Zzz spawn above-left of her head (bun is at canvas left), appearing 01→02→03 rising.

## Zzz FX (separate sprites)

- One generation, sheet cut. Codex returned a genuinely transparent 1672×941 RGBA sheet (second true-RGBA FX sheet of the phase — verified, never assumed): three separated Zs, pale blue-lavender fill, top-stroke highlight, 1px darker blue-purple outline. Palette-compliant (no pure #000/#FFF).
- Native implicit pixel pitch of the sheet ≈ 21–28px — the small source Z was natively ~10 implicit px, too detailed to crush to 6. All three sizes were therefore derived from the **large source Z** (boldest strokes) via Lanczos + 3-tone palette quantization + 50% alpha threshold:
  `spr_fx_zzz_01` 8×9 (content 6×7) · `spr_fx_zzz_02` 10×11 (content 8×9) · `spr_fx_zzz_03` 13×15 (content 11×13); 1px transparent pad each.
- **Size deviation stated:** Z1 is 7px tall, one px over the tasked ~6 — at 6px the diagonal stroke stopped reading as a "Z" (three resampling strategies tried); 7px is the smallest legible size from this source and sits within the "~" tolerance.
- Alpha per file: srgba, opaque=False, corners a=0, **0 semi-transparent px**. Reads iconic at 16x and native.

## Attempts / generation count

**3 codex exec runs — every asset accepted from its first exec run.** Underlying image_gen renders: 5 (F1: 2 — internal transparency retry; render A picked for clear hands-under-cheek + both sneakers, render B rejected because its sleeve mass under the head risks reading as a pillow; F2 run: 2 — internal retry produced a subtle-rise render (B) and a strong-rise render (A); **both were used**: B as F2 mid-breath, A as F3 peak — the pre-authorized 3rd frame at zero extra generation cost; zzz: 1). Zero budget-attempt regenerations. Both 1px-hole and bottom-row defects fixed in post per the pixel-ops rule. **No quota or rate-limit errors**; 30s+ gaps between runs.

## Addendum notes (for future phases)

- image_gen picks its OWN canvas aspect for non-standing poses (1536×1024 here) and refuses explicit 1024×1024 requests; the 1254-recipe scale must not be assumed — derive density per-raw from an anatomical invariant (head span vs idle's 45px worked cleanly).
- Codex's internal transparency retry can be a free animation frame: the two renders of one edit prompt differed exactly along the requested motion axis (subtle vs strong inhale). Inspect all session renders before spending a new generation on an in-between or extreme.
- FX sheets have a native implicit design resolution; below it, glyph shapes die. Downsample from the largest/boldest glyph with palette quantization, and trade ±1px on the size spec for legibility.

## Deliverables

- `frames/spr_char_sleeping_01..03.png` (204×204, verified) + `frames/spr_char_sleeping_01..03.prompt.txt` (03 carries a provenance note — same prompt as 02, second render)
- `frames/spr_fx_zzz_01..03.png` + `frames/spr_fx_zzz.prompt.txt`
- `originals/sleeping_01..03_1024.png` (keyed, pre-grid, chain-ready), `originals/zzz_sheet_raw.png`
- `sleeping_strip_4x.png` (labeled F1–F3 + zzz cell at 16x, dark bg), `sleeping_preview_2x.gif` (800/350/900/350ms ping-pong)
- Pipeline: session scratchpad `sleepgen/` (`key2.py`/`process.py` reused from selfie/thinking standard + landscape cut adaptation); raw snapshots `sleep_0N_render_[ab].png` retained there.
