# CRITIQUE — Phase 2: Selfie Animation + Sparkle FX (PLAN-pixel-pivot)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth, built-in image_gen)
Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 grid/density (1254 raw → key → [scale-fix] → Lanczos→1024 → center-crop 1020 → exact 1/5 NN → 204×204), §2 proportions + contact shadow, §3 identity lock named verbatim in every prompt + expressive face per frame, §5 hard edges (50% alpha threshold, 0 semi-px), §6 delivery format + separate FX sprite (sparkle NOT baked into character frames), §7 never-list.
Idle/walk learnings applied: all frames chained (no master re-cut); "no drawing/compositing; image_gen output must itself show X" clause in every prompt; untouched raw pulled from workspace (codex keying never trusted); enclosed-remnant removal (armpit/raised-arm gap risk zone); detached-neutral-component filter @1254; scale-drift measured and fixed at the pre-grid Lanczos stage (never resampling the 204 grid); DEEP de-speckle to the walk-revision standard (boundary orphans removed, interior near-white recolored to local 5×5 median; gold/eye-glint protections, plus a new phone-screen protect box per frame); registration by integer translate only.

## Frame count: 3 (default)

The raise does not read abrupt: F1 was staged with the phone already at chest height, elbow bent, gaze down — so F1→F2 is one natural arm arc, delta-verified in family range (8287, vs walk family ~7.9k). No 4th frame needed.

## Choices (as tasked, stated)

- **Phone color:** soft blush-pink/coral case — consistent across all 3 frames, clearly separates from cream sweater, denim, and skin.
- **Snap gesture (F3):** peace sign + wink + open grin. Peace sign carries the silhouette change at 191px; wink carries face emotion (right eye open with highlight, left closed — reads as wink, not blink, because the grin and peace sign disambiguate).
- **Sparkle:** one generation returned a clean 3-phase twinkle sheet; all three phases delivered for free (see below). `spr_fx_sparkle_02` alone works as the static option.

## Chaining

| Frame | Refs attached (identity ← / motion ←) |
|---|---|
| F1 | front master + `originals/idle_01_1024.png` (family anchor) |
| F2 | front master + `originals/selfie_01_1024.png` |
| F3 | front master + `originals/selfie_02_1024.png` |

No re-cuts; all three are one chained render family (idle-F1-anchored).

## Per-frame checklist

All frames: 204×204 srgba, opaque=false, all 4 corners a=0, **0 semi-transparent px**. Character + contact shadow only — sparkle NOT baked in (§6). No never-list violations (§7). Identity per frame (8x head strip vs idle F1 + master): copper-auburn high messy bun WITH gold scrunchie, wispy bangs, round gold-frame glasses at family weight, gold earring, cream cable-knit half-tucked, cuffed light-blue mom jeans, mustard low-tops, tote with mustard stripe, warm-taupe contact shadow, blush-pink phone — present on every frame. Face emotion per frame: F1 anticipation smile / gaze down at screen; F2 big confident smile, head tilt, chin up; F3 wink + grin — nothing reads "empty".

Inclusive pixel coords; target height 191±3, feet bottom ~196, cx drift ≤2 (in-place).

| Frame | Pose | bbox | size | bbox cx | feet cx | alpha bottom | sole bottom | enclosed bg removed @1254 | detached neutral @1254 | de-speckle @204 (bnd/int/det) | Verdict |
|---|---|---|---|---|---|---|---|---|---|---|---|
| F1 | phone at chest, starting raise, gaze down | (65,5)-(137,195) | 73×191 | 101.0 | 101.0 | 195 | 195 | 14 568 | 317 | 68/42/0 | PASS |
| F2 | phone raised to selfie position, head tilt, big smile | (60,4)-(136,196) | 77×193 | 98.0 | 101.0 | 196 | 196 | 13 005 | 250 | 85/63/0 | PASS (post-scale ×1.0557) |
| F3 | snap: wink + peace sign, grin | (61,7)-(137,196) | 77×190 | 99.0 | 101.8 | 196 | 193 | 15 115 | 128 | 46/68/0 | PASS |

## Registration

- **Feet centroid cx: 101.0 / 101.0 / 101.8** — max drift 0.8px, in-place. (bbox cx 98–101 varies with the raised-arm/peace-sign geometry, same phenomenon accepted on walk F2; feet centroid is the true anchor.)
- Alpha bottoms 195/196/196; **sole bottoms 195/196/193** — F1 sole = idle F1 sole (195), so the idle→selfie state cut does not hop. F1's row 196 was keying-remnant fringe removed by de-speckle (idle-revision precedent: shadow fringe, not feet; no body pixel moved). F3's sole at 193 is shoe-perspective drawing variance under an unchanged shadow — no visible hop at native size.
- **F2 scale correction:** raw F2 rendered the character ~5.3% small (bun-to-feet 1113px vs F1's 1175px @1254). Fixed deterministically: ×1.0557 folded into the pre-grid Lanczos stage, re-anchored on the feet/shadow centroid to F1's anchor. Grid density from the NN cut, unchanged. No regeneration burned.

## Motion assessment

- Raise→pose→snap reads clearly at 4x and in the 2x gif: gaze-down anticipation → arm arc up with head tilt and brightening smile → held pose with wink/peace snap moment.
- Adjacent deltas (alpha-masked, >10 RGB sum): F1→F2 8287, F2→F3 7654 — uniform, family-range magnitude.
- **F3 → idle F1 cut (one-shot, no wrap requirement):** F3 keeps feet planted in the idle stance, torso upright; delta F3→idle-F1 = 8264, *inside* the family adjacent-frame range — the return to idle will not jar. (idle-F1→selfie-F1 entry delta: 7827, also in range.)
- Suggested playback: F1 250ms → F2 200ms → F3 400ms hold (sparkle spawned at F3 onset near the phone), then back to idle.

## Sparkle FX (separate sprites)

- One generation produced a 3-phase twinkle sheet (small cross appearing / full four-point star + satellites / fading glint). All three cut from the single sheet — no extra generations chased.
- `spr_fx_sparkle_01` 5×6 (in), `spr_fx_sparkle_02` 22×26 — content 20×24 (full: white core, warm-gold four-point star, 2 satellite dots), `spr_fx_sparkle_03` 8×6 (fade). 1px transparent pad each.
- Density: sheet was drawn at its own chunkier implicit grid (~18.5px blocks); NN-resampled so the full star = 24px on the shared game grid — reads as a phone-flash accent against the 191px character, not a firework. Same hard-edge standard: 0 semi-px, corners a=0, srgba non-opaque (verified per file).
- Palette: white + 2 warm golds — sits in the character's gold accent family (scrunchie/sneakers/tote stripe).

## Attempts / generation count

**4 codex exec runs, 4 image_gen renders — every generation accepted on attempt 1** (3 character frames + 1 sparkle sheet). Zero regenerations; F2's scale drift and one pipeline defect (below) were fixed in post per the "pixel ops, not regeneration" rule. **No quota or rate-limit errors**; ~30s+ effective gaps between runs.

## Pipeline defect caught & fixed (no regeneration)

First keying pass punched alpha holes through the sweater: the walk-era "two-tone signature" gate is meaningless when codex's checkerboard tones are only ~9 levels apart (254/245) — near-white sweater highlight clusters matched both tone masks and were keyed as enclosed background. Caught on the 4x dark-composite check (which exists precisely for this). Re-keyed all frames from the untouched raws with a rewritten gate: exact modal-tone matching (±2) + neutrality/warmth exclusion (cream knit is warm, R−B>6) + bg-adjacency rule for small pockets. Sweaters verified intact at 4x/8x after re-run of the full downstream pipeline.

## Addendum notes (for future phases)

- **Checkerboard tones can be near-identical (Δ~9 levels).** Enclosed-background gates must use exact modal-tone matching and warmth (R−B) exclusion, never loose two-tone presence — else knit/highlight whites are destroyed. The dark-bg composite check after keying is mandatory, not optional (corner/semi-px checks pass on a holed sprite).
- FX sprites with white cores: protect bg-like enclosed components that are **adjacent to the FX body color** (gold) during keying — the star's white core is otherwise indistinguishable from background white.
- Codex drew the FX sheet at its own implicit grid (~18.5px blocks on a 1659×948 canvas, not on the character's density and not on a true uniform grid); resample FX by *content-height target* on the shared grid rather than assuming the 1/5 recipe.
- ImageMagick `+append`-then-`-flatten` in one command silently drops the append — use `montage`, or append and flatten in separate commands (burned one inspection round on a single-frame "strip").

## Deliverables

- `frames/spr_char_selfie_01..03.png` (204×204, verified) + `frames/spr_char_selfie_01..03.prompt.txt`
- `frames/spr_fx_sparkle_01..03.png` + `frames/spr_fx_sparkle.prompt.txt`
- `originals/selfie_01..03_1024.png` (keyed, pre-grid, chain-ready; F2 includes the scale correction), `originals/sparkle_sheet_raw.png`
- `selfie_strip_4x.png` (labeled F1–F3 + FX cell, dark bg), `selfie_preview_2x.gif` (3 frames, 125ms ≈ 8fps, character only — sparkle not composited)
- Pipeline: scratchpad `selfiegen/process.py` + `key2.py` (session-local; logic documented above), raw 1254/1659 snapshots retained in session scratchpad.
