# CRITIQUE — Phase 2: Thinking Animation + Thought-Dots FX (PLAN-pixel-pivot)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth, built-in image_gen)
Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 grid/density (1254 raw → key → Lanczos→1024 → center-crop 1020 → exact 1/5 NN → 204×204), §2 proportions + contact shadow, §3 identity lock named verbatim in every prompt + expressive face per frame, §5 hard edges (50% alpha threshold, 0 semi-px), §6 delivery format + separate FX sprite (dots NEVER baked into character frames), §7 never-list.
Accumulated learnings applied: all frames chained (no re-cuts); "no drawing/compositing; image_gen output must itself show X" clause in every prompt; untouched raws snapshotted from `~/.codex/generated_images` (codex keying never trusted — every internal render inspected, best picked); selfie-standard key (`key2.py`: exact modal-tone ±2 gate + detached-neutral filter) with mandatory dark-bg composite hole check (bent-arm/chin gap risk zone verified clean on all frames); DEEP de-speckle (boundary removed + interior recolored to local 5×5 median; gold/eye-glint/face protections); registration by integer translate only; noise-row registration gotcha (walk-F2 precedent) caught twice and corrected.

## Frame count decision: 3

2-frame alternation was rejected without a test gif: F1↔F2 is a full gaze snap (up-left ↔ up-right with head-tilt change) — as a strict 2-frame ping-pong at pondering cadence it would read metronomic/twitchy, the exact failure mode the plan flags. Took the pre-authorized 3rd frame as a **blink**: F3 closes both eyes (lash curves behind the glasses), eases the head tilt back toward F1 and relaxes the pursed lips — it breaks the ping-pong, reads as "processing the thought", and lands the loop softly back on F1's reopened up-left gaze.

Loop order: F1 hand-to-chin, gaze up-left, pondering → F2 same pose, gaze darts up-right, lips pursed more, slight tilt change → F3 blink + settle → wraps to F1.

## Chaining

| Frame | Refs attached (identity ← / motion ←) |
|---|---|
| F1 | front master + `originals/idle_01_1024.png` (family anchor) |
| F2 | front master + `originals/thinking_01_1024.png` |
| F3 | front master + `originals/thinking_02_1024.png` |

No phone in any frame (per spec). No dots baked into any character frame.

## Per-frame checklist

All frames: 204×204 srgba, opaque=False, all 4 corners a=0, **0 semi-transparent px** (magick + Pillow). Character + contact shadow only (§6). No never-list violations (§7). Identity per frame (8x head strips vs master + idle F1): copper-auburn high messy bun WITH gold scrunchie, wispy bangs, round gold-frame glasses at family weight (present over closed eyes in F3), gold earring, cream cable-knit half-tucked, cuffed light-blue mom jeans, mustard low-tops, tote with mustard stripe, warm-taupe contact shadow — present on every frame. Face emotion: F1 thoughtful up-left gaze with soft purse / F2 up-right gaze, more pursed, brow shift / F3 gentle blink — nothing reads "empty".

Inclusive pixel coords; target height 191±3, feet bottom ~196, cx drift ≤2.

| Frame | Pose | bbox | size | cx | bottom | enclosed bg removed @1254 | detached neutral @1254 | de-speckle @204 (bnd/int/det) | Verdict |
|---|---|---|---|---|---|---|---|---|---|
| F1 | chin-touch, gaze up-left | (66,7)-(137,196) | 72×190 | 101.5 | 196 | 14 920 | 340 | 61/83/0 | PASS |
| F2 | held, gaze up-right, pursed | (66,7)-(137,196) | 72×190 | 101.5 | 196 | 13 837 | 403 | 36/65/0 | PASS |
| F3 | blink + settle | (66,7)-(138,196) | 73×190 | 102.0 | 196 | 13 293 | 521 | 51/66/0 | PASS |

## Registration

- Feet/shadow bottom: **196 on all 3 frames**. cx 101.5 / 101.5 / 102.0 — max drift 0.5px. F1 and F2 have pixel-identical bboxes.
- Raw scale: keyed heights @1254 = 1165 / 1166 / 1169 (family anchor 1175) — max 0.85% off, inside tolerance; **no scale corrections needed** on any frame.
- Noise-row registration gotcha hit twice (walk-F2 precedent): F2's pre-despeckle bottom row 197 was fringe → register's dy=−1 was rolled back (+1) after despeckle so sole/shadow = 196; F3 had 3 warm shadow-fringe px at row 197 (idle-revision precedent: fringe, not feet) → row cleared. No body pixel moved in either fix.

## Motion & loop assessment

- Reads as pondering, not twitching: gaze dart left → dart right → blink/settle → reopen. Head-tilt micro-changes and the lip purse carry the "weighing options" feel; the blink resets the cycle.
- Adjacent deltas (alpha-masked, >10 RGB sum): F1→F2 5815, F2→F3 5227, **F3→F1 (wrap) 6507** — uniform, inside the approved idle-family range (5.4–7.2k). All 3 frames one chained render family, no pop.
- **Cut from/to idle F1:** idle-F1→thinking-F1 delta 6359 (in range) — feet planted in the same stance, bottom 196 on both; the topic-screen entry cut will not jar. thinking-F3→idle-F1 7598, marginally above range but F3 is a closed-eye settle → opening into idle reads as a natural reopen if the game ever exits mid-loop.
- Suggested playback (pondering cadence ~2–3fps): F1 500ms → F2 400ms → F3 300ms (matches `thinking_preview_2x.gif`). Dots spawn above/right of the bun, appearing 01→02→03 in sequence.

## Thought-dots FX (separate sprites)

- **One generation, sheet cut** (as tasked): codex returned a genuinely transparent 1672×941 RGBA sheet with exactly three separated dots — first genuinely-transparent raw of the whole phase (still verified, never trusted; 259k semi px at native res resolved by NN cut + threshold).
- `spr_fx_thought_01` 7×7 (content 5×5) · `spr_fx_thought_02` 10×10 (content 8×8) · `spr_fx_thought_03` 14×14 (content 12×12) — 1px transparent pad each; sizes inside the tasked 4–6 / 10–14 window, resampled by content-height on the shared game grid (sparkle-learning: FX drawn at its own implicit ~27px grid, never assume the 1/5 recipe).
- Look: soft white → pale-lavender fill, upper-left highlight, 1px darker muted gray-purple outline — palette-compliant (no pure #000/#FFF fills), hard edges, reads iconic at 16x and native.
- Alpha per file: srgba, opaque=False, corners a=0, **0 semi-transparent px**.

## Attempts / generation count

**4 codex exec runs — every asset accepted from its first exec run.** Underlying image_gen renders: ~8 (F1: 2 — codex internal transparency retry, first render picked as better-scaled; F2: 2 — internal retry, first render picked, second render REJECTED for mirroring the whole pose (hand + tote side-swap); F3: 3 — internal transparency retries, all near-identical, saved raw used; dots: 1). Zero budget-attempt regenerations burned; both registration defects fixed in post per the pixel-ops rule. **No quota or rate-limit errors**; 30s+ gaps between runs.

## Addendum notes (for future phases)

- Codex's internal transparency retries produce multiple renders per exec run; the retry can silently **mirror the pose** (F2 render 2). Always diff every render in `~/.codex/generated_images/<session>/` against the pose spec — the file codex saves is not always the only (or best) candidate, and mirrored variants are poison for animation.
- Codex CAN occasionally emit a true RGBA transparent output (dots sheet) — keep verifying rather than assuming the checkerboard, but never skip the semi-px threshold either way.
- The row-19x noise-fringe registration trap has now hit walk F2, thinking F2 and thinking F3: recommend running register AFTER despeckle (or re-running it) as the standard order going forward.

## Deliverables

- `frames/spr_char_thinking_01..03.png` (204×204, verified) + `frames/spr_char_thinking_01..03.prompt.txt`
- `frames/spr_fx_thought_01..03.png` + `frames/spr_fx_thought.prompt.txt`
- `originals/thinking_01..03_1024.png` (keyed, pre-grid, chain-ready), `originals/thought_dots_sheet_raw.png`
- `thinking_strip_4x.png` (labeled F1–F3 + FX dots cell, dark bg), `thinking_preview_2x.gif` (500/400/300ms ≈ pondering cadence, character only — dots not composited)
- Pipeline: session scratchpad `thinkgen/` (`process.py`, `key2.py` reused from selfie standard); raw 1254 snapshots retained there.
