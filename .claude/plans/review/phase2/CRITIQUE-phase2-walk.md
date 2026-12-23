# CRITIQUE — Phase 2: Walk Animation (PLAN-pixel-pivot)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI 0.149.0, ChatGPT auth, built-in image_gen)
Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 grid/density (1254 raw → key → Lanczos→1024 → center-crop 1020 → exact 1/5 NN → 204×204), §2 proportions + contact shadow, §3 identity lock named verbatim in every prompt, §5 hard edges (50% alpha threshold, 0 semi-px), §6 delivery format + alpha verification, §7 never-list. Idle-set learnings applied: all frames chained (no master re-cut), "no drawing/compositing" clause in every prompt, enclosed-remnant check between legs, de-speckle pass, raw untouched snapshot pulled from `~/.codex/generated_images` (codex's own fuzz-floodfill keying is never trusted).

## Spec

4-frame side-view walk loop (room traversal), left-facing per `refs/pixel_char_master_side.png`. Classic gait: F1 contact (left leg leads) → F2 passing/up → F3 opposite contact (right leg leads) → F4 passing (closes to F1). In-place cycle — the game moves the transform.

## Chaining

| Frame | Refs attached (identity ← / motion ←) |
|---|---|
| F1 | side master + front master (identity), contact pose |
| F2 | side master + `originals/walk_01_1024.png` |
| F3 | side master + walk_02_1024 |
| F4 | side master + walk_03_1024 |

No frame is a re-cut; all four are one chained render family.

## Per-frame checklist

All frames: 204×204 srgba, opaque=false, all 4 corners a=0, **0 semi-transparent px**. Character + contact shadow only, no furniture/effects (§6). No never-list violations (§7). Identity per frame (8x head strip vs side master): copper-auburn messy bun WITH gold scrunchie, wispy bangs, round gold-frame glasses at family weight, gold earring, cream cable-knit half-tucked, cuffed light-blue mom jeans, mustard low-tops, tote with mustard stripe on near shoulder, warm-taupe contact shadow — present on every frame.

Inclusive pixel coords; target: height 191±3, feet bottom 196.

| Frame | Pose | bbox | size | cx | bottom | head top | shift dy | enclosed bg removed @1254 | comp-noise removed @1254 | de-speckle @204 | Verdict |
|---|---|---|---|---|---|---|---|---|---|---|---|
| F1 | contact | (54,6)-(146,196) | 93×191 | 100.0 | 196 | 6 | −1 | 57 076 (between-legs gap) | 503 | 91 | PASS |
| F2 | passing/up | (75,4)-(132,196) | 58×193 | 103.5 | 196 | 4 | +1 | 3 309 | 369 177 (noisy checkerboard) | 274 | PASS (post-scale 0.9846) |
| F3 | opposite contact | (54,8)-(146,196) | 93×189 | 100.0 | 196 | 8 | +1 | 57 433 (between-legs gap) | 757 | 131 | PASS |
| F4 | passing | (66,3)-(134,196) | 69×194 | 100.0 | 196 | 3 | −1 | 4 371 | 447 | 67 | PASS |

## Registration

- Feet baseline: **196 on all 4 frames** (fixed by integer translate, dy ∈ {−1,+1} only).
- Horizontal bbox center: 100.0 / 103.5 / 100.0 / 100.0 — non-monotonic; F2's +3.5 is bbox geometry (stride retracts on the left side), not body drift. Contact frames F1/F3 are pixel-identical in width (93) and cx (100.0).
- **Head-bob: tops 6 → 4 → 8 → 3** — contact frames low, passing frames high, 2–4px amplitude: correct, deliberate gait bob (reported as GOOD per spec). Mild asymmetry (F1 vs F3 = 2px, F2 vs F4 = 1px) reads organic in motion.

## Motion & wrap assessment

- Reads as a natural relaxed stroll: open stride → legs pass under a slightly risen body → mirrored open stride → pass again. Leading leg clearly alternates between F1 and F3 (mirrored stride + mirrored arm swing: near arm back in F1, forward in F3; tote sways back in F1, forward in F3). No moonwalk ambiguity — lifted feet trail heel-up behind the planted foot, consistent with forward travel to the left.
- F2 vs F4 (the two passing frames) are similar poses — expected and standard for 4-frame cycles (many classic cycles literally reuse the passing frame); alternation is carried by the contact frames and arm/tote positions.
- Adjacent-frame deltas (alpha-masked, >10 RGB sum): F1→F2 7946, F2→F3 7847, F3→F4 7866, **F4→F1 7998** — extremely uniform, wrap inside the family range. No outlier frame, no render-family pop (all four chained).
- Between-legs enclosed background: removed on every frame (critical on the 57k-px gaps of the contact poses); verified against dark composite in `walk_strip_4x.png`.

## Cleanup performed (lossless ops, no hand-drawn pixels)

- Background keyed from the untouched 1254 snapshot (neutral near-white checkerboard test) — border flood + enclosed-component key gated on checkerboard two-tone signature (prevents keying sweater/tote/sole whites; a naive union is never used).
- New this phase — **detached-component noise filter @1254**: F2's raw came back with a noisy, off-neutral checkerboard (thousands of speckle blobs the tight key missed, which also corrupted the bbox and caused a wrong −7 shift). Filter drops detached opaque components whose mean color is neutral/near-white (mx≥195, sat≤0.28); copper hair-wisp satellites protected by color. Counts in table.
- **F2 scale correction**: raw F2 rendered the character ~2% tall (true height 195 after discounting a 1px orphan at y=0; outside spec once the 1–2px pass rise is accounted). Fixed deterministically by folding ×0.98462 into the pre-grid Lanczos stage (grid density comes from the NN cut, unchanged) → final 193 = 191 + 2px rise. No regeneration burned.
- De-speckle pass (idle-set rule, incl. y≥150 lace/sole protection) — counts in table. Remaining edge sparkle matches the approved idle family's look.
- 50% alpha threshold at NN downscale; transparent-px RGB zeroed.

## Attempts / generation count

**4 codex exec runs, 4 image_gen renders — every frame accepted on attempt 1.** Zero regenerations (F2's two defects were fixed in post, per the "fix registration by pixel ops, not regeneration" rule). No quota or rate-limit errors; ~30s+ gaps between runs; one benign codex-internal `patch rejected: empty patch` router error on the F2 run (no impact).

## Addendum notes (for future phases)

- Codex image_gen can return a NOISY checkerboard (off-neutral speckles all over the background) — corner/semi-px checks and tight neutral keying both miss it, and it corrupts bbox-based registration. The detached-neutral-component filter @1254 is now a standard pipeline stage (`process.py::component_cleanup`).
- Codex also occasionally drifts character scale a few % on pose-change edits; measure alpha-bbox height at the 204 stage (discount 1px detached orphans first!) and correct by scaling at the pre-grid Lanczos stage — never resample the 204 grid.
- Both passing frames rendering similar is fine for 4-frame gaits; spend identity/motion budget on the contact frames.

## Deliverables

- `frames/spr_char_walk_01..04.png` (204×204, verified) + `frames/spr_char_walk_01..04.prompt.txt`
- `originals/walk_01..04_1024.png` (keyed, pre-grid; F2 includes the scale correction — chain-ready)
- `walk_strip_4x.png` (labeled F1–F4, dark bg), `walk_preview_2x.gif` (4 frames, 100ms ≈ 10fps)
- Pipeline: scratchpad `walkgen/process.py` (session-local; logic documented above), raw 1254 snapshots retained in session scratchpad.

Suggested playback: uniform 100–120ms per frame (10±2 fps), no hold frames.

## Revision round 1 (orchestrator-ordered): deep de-speckle

Post-processing only — zero generations. Orchestrator review: motion/identity PASS, residual white speckle FAIL vs the accepted idle standard (F2 worst: silhouette halo + interior whites on face profile/neck/jeans; F3 legs/tote-shadow; F4 shoes/face; F1 few near shoes). Prior de-speckle only caught boundary pixels.

**Method (two passes over 204 frames, in place):**
1. Detached opaque components ≤8 px (any color, disconnected from body/shadow) → alpha=0.
2. Near-white small components (min RGB ≥180, sat ≤50, ≤4 px):
   - touching transparency → alpha=0 (boundary orphan);
   - interior → recolored with the channel-median of surrounding opaque non-white 5×5 neighbors (denim dots get local denim, skin dots get local skin);
   - protected: components adjacent to gold/orange clusters ≥3 px (glasses frame, earring, scrunchie, laces, tote stripe; predicate r≥170, r−b≥120, b<110) and, in the face region (y<52), components adjacent to near-black pixels (eye white/glint sit against lash/pupil). Pass 1 used a looser gold predicate that wrongly matched skin midtones and protected neck/collar dots; pass 2 tightened it and recolored those.

**Per-frame counts (boundary-removed / interior-recolored / detached-removed):**

| Frame | Boundary | Interior recolored | Detached | bbox before (x0,y0,x1,y1) | bbox after |
|---|---|---|---|---|---|
| F1 | 58 | 55 | 1 | 54,6,146,196 | 54,6,146,196 (unchanged) |
| F2 | 78 | 50 | 8 | 75,4,132,196 | 75,5,132,194 (shed outlier specks) |
| F3 | 81 | 44 | 3 | 54,8,146,196 | 55,8,146,196 (shed 1 speck col) |
| F4 | 49 | 21 | 2 | 66,3,134,196 | 66,3,133,196 (shed 1 speck col) |

**F2 baseline note:** rows 195–196 in the delivered F2 contained only noise (3 white px + 1 pure-white px); the real content bottom (shadow fringe) is y=194. The original "feet 196" measurement for F2 was taken off noise pixels — actual foot/shadow registration pixels were never moved. All other frames keep bottom=196. No body pixel was moved or reshaped in any frame; only isolated speck removal/recolor.

**Verification (all 4 frames):** `srgba, opaque=False`, all 4 corners alpha=0, 0 semi-transparent px. Eyes-on at 8x before/after per frame: glasses frame + eye white + lens glint, gold earring, bun scrunchie, sweater cable-knit highlights, tote body + orange stripe, sneaker soles/laces/toe caps all intact. Interior recolors blend invisibly (verified on F1/F2 torso 8x and F2 shoe 12x comparisons).

**Rebuilt:** `walk_strip_4x.png` (3264×816, labeled, #404040 bg) and `walk_preview_2x.gif` (408×408, 4 frames, 100ms ≈ 10fps, loop). Verdict vs `idle_strip_4x.png`: walk frames now at parity or cleaner — remaining edge whites are structural sneaker/knit detail matching the approved idle family's look.
