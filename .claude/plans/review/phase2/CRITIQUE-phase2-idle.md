# CRITIQUE — Phase 2: Idle Animation (PLAN-pixel-pivot)

Date: 2026-08-22 · Artist: sprite-artist · Route: A (Codex CLI, ChatGPT auth, built-in image_gen)
Style law applied: ART-BIBLE-pixel-addendum-v0.3 — §1 grid/density (1024 gen → center-crop 1020 → 1/5 NN → 204×204, char ~192px), §2 proportions/contact shadow, §3 identity lock named verbatim in every prompt, §5 hard edges / no halo (50% alpha threshold + manual remnant cleanup), §6 delivery format + alpha verification, §7 never-list.

## Frame count: 4

3 frames would force the blink onto the inhale or make the wrap pop. 4 gives inhale / blink-at-peak / exhale symmetry with the blink isolated on exactly one frame (per plan spec).

Loop order: F1 neutral (master re-cut) → F2 subtle inhale + slight weight shift → F3 peak + blink (eyes fully closed) → F4 exhale/settle → wraps to F1.

## Per-frame checklist

All frames: 204×204, srgba, opaque=false, all 4 corners alpha=0, 0 semi-transparent pixels (hard edges, §5 pass). Character-only + contact shadow, no furniture/effects (§6 pass). No never-list violations (§7 pass).

| Frame | Source | Identity vs master | bbox (x0,y0,x1,y1) | size | center-x | feet bottom-y | Verdict |
|---|---|---|---|---|---|---|---|
| F1 `spr_char_idle_01.png` | master re-cut (no generation) | = master | (66,5,139,197) | 73×192 | 102.5 | 197 | PASS |
| F2 `spr_char_idle_02.png` | edit: master (identity+prev) | bun, bangs, gold glasses, cable-knit, tote stripe, cuffed jeans, mustard sneakers, taupe shadow all present | (66,6,139,197) | 73×191 | 102.5 | 197 | PASS |
| F3 `spr_char_idle_03.png` | edit: master + F2 (attempt 2) | as above; eyes fully closed, clean lash curves behind glasses | (66,6,139,197) | 73×191 | 102.5 | 197 | PASS |
| F4 `spr_char_idle_04.png` | edit: master + F3 | as above; eyes reopened with highlights | (66,6,139,197) | 73×191 | 102.5 | 197 | PASS |

## Registration

- Feet baseline (alpha-bbox bottom): **197 on all 4 frames** — zero jitter.
- Horizontal center: **102.5 on all 4 frames** — zero drift.
- bbox drift: 1px at the top only (F1 y0=5 vs F2–F4 y0=6), explained by the breath/hair-wisp motion. No canvas shifting was needed.

## Motion & wrap assessment

- Reads as a calm cozy idle: breath shimmer through the torso/shoulders, readable blink at the peak, settle back. Blink is the anchor event; breathing amplitude is deliberately ~1 grid px.
- Adjacent-frame alpha-masked pixel deltas: F1→F2 7929, F2→F3 8319, F3→F4 8329, F4→F1 7600 — consistent magnitude, no outlier frame.
- **Wrap (F4→F1):** acceptable with a caveat. F2–F4 are one chained render family; F1 is the approved master, whose jean shading is slightly flatter and smile slightly warmer. At 2x/native the wrap reads as mild fabric shimmer; at 4x inspection it is visible as a texture shift. Verified in `idle_preview_2x.gif`.
- Mitigation attempted: regenerated a chained neutral F1 (master + F4 refs). Result drifted in proportions (larger bun, boxier sweater) — worse than the texture shift, **rejected**; kept in `originals/idle_01_regen_rejected_1024.png`. Recommended playback: long hold on F1 (e.g. 600ms) with quicker F2–F4 (200–300ms), which further hides the wrap shift.

## Cleanup performed (post-generation, lossless pixel ops at 204 grid)

- 50% alpha threshold on downscale (0 semi-transparent px on all frames).
- White background remnants removed via master-silhouette-guided key: F2 33px, F3 449px (incl. enclosed between-legs region the border flood-fill missed), F4 33px + 4px head-area remnants; alpha clipped to master silhouette dilated 1px (F2 6px, F3 8px, F4 0px).
- Transparent-pixel RGB zeroed on all frames.
- 1–4 single-pixel detached orphans per frame were left in place: the approved master itself carries 3 such orphans, so they are master-style-consistent.

## Attempts / generation count

- 4 codex exec runs producing frames (F2 ×1, F3 ×2 — first attempt auto-rejected, F4 ×1) + 1 rejected F1 regen = **5 exec runs, ~8 underlying image_gen renders** (codex internally re-rendered when its first output failed its own alpha/size validation).
- F3 attempt 1 failure mode: codex hand-drew closed-lid vector strokes (MVG) over still-open eyes. Retry prompt added an explicit "generated output must itself show closed eyes; no drawing/compositing" constraint — clean pass.
- No quota or rate-limit errors encountered.

## Addendum notes (for future phases)

- Codex image_gen consistently outputs 1254×1254 RGB with baked background despite transparent-background instructions; every frame needs the key-and-downscale pass plus a dark-background composite check (corner/semi-px checks alone do NOT catch enclosed white remnants).
- The "no drawing/compositing; image_gen output must already show X" clause should be standard in all future edit prompts.
- Master-silhouette-guided keying works because registration is near-perfect on chained edits; keep using the master alpha as cleanup authority for same-pose animations.

## Deliverables

- `frames/spr_char_idle_01..04.png` (204×204, verified)
- `frames/spr_char_idle_0N.prompt.txt` (02–04; F1 is the master re-cut, no prompt)
- `idle_strip_4x.png` (F1→F4, dark bg), `idle_preview_2x.gif` (animated preview)
- `originals/idle_0N_1024.png` (pre-downscale), rejected F1 regen + its prompt

## Revision round 1 (orchestrator-ordered)

Date: 2026-08-22 · Scope: exactly 2 defects (F1 render-family pop; opaque background-remnant speckles F2–F4). Route A (Codex CLI, ChatGPT auth, built-in image_gen). Quota status: **no quota or rate-limit errors**.

### Note on bbox convention

The original tables above used exclusive upper bounds ("139,197"). This section uses **inclusive** pixel coordinates: the shipped frames' true bottom row is y=196 (== "197 exclusive"), width 73 = x66..x138.

### Defect 1 — chained F1: ACCEPTED (attempt 1 of 2)

- New F1 generated as a chained edit: refs attached = `refs/pixel_char_master.png` (silhouette/proportion authority) + `originals/idle_04_1024.png` (rendering-family + identity-detail authority). Prompt added a hard SILHOUETTE LOCK clause (bun size, sweater width) targeting the prior rejection's drift; prompt file: `frames/spr_char_idle_01.prompt.txt` (= `originals/idle_01_1024.prompt.txt`).
- Codex returned a 1254×1254 opaque checkerboard preview; its own keying ate interior sweater/jean highlights (alpha holes) and zeroed RGB under transparency. Rebuilt from the raw snapshot: Lanczos 1254→1024, alpha = codex-alpha OR (border-flood-key opaque AND master silhouette eroded 2px @1024) — fills codex's interior holes without resurrecting enclosed background (a naive alpha union had reintroduced a 92px white column in the between-legs gap; gated fill leaves 3 benign jean-edge px).
- Grid-cut per recipe (center-crop 1020 → 1/5 NN → 204, 50% alpha threshold), clip to master silhouette dilated 1px (35 px), bottom row y=197 cleared (16 near-white background remnant px — not shadow), de-speckle pass 84 px.
- **Tolerance check (target 73×192 ±2, cx 102.5 ±2):** pre-clip bbox 73×193, post-processing final 73×191 at (66,6)-(138,196), cx 102.0, bottom 196 — identical registration to F2–F4. PASS.
- Identity/family check (8x head strip): gold scrunchie present, gold-yellow glasses at F4's frame weight, eyes open with highlights, calm soft resting smile, bun and sweater silhouette match master width (silhouette-diff ≤1px edge band, enforced by clip). F1 no longer pops against F2–F4.
- Old master re-cut F1 replaced in `frames/`; new 1024 original saved to `originals/idle_01_1024.png` (previous file there was a byte-identical copy of the refs master — no information lost).

### Defect 2 — de-speckle pass: applied to all 4 frames

Rule: opaque px within 3 of transparency, near-white/low-sat (max≥185, sat≤0.20, R≥G, |G−B|≤12) or pink-remnant (max≥165, sat≤0.25, R−G≥20, |G−B|≤12), not in / adjacent to a ≥30px legitimate light component (sweater, tote, sneaker sole); below y=150 only 1–2px orphans touching transparency (protects laces/sole whites). Copper/warm hair wisps protected by the G−B warmth gate.

Removed-pixel counts: **F1 (new) 84 · F2 37 · F3 46 · F4 21**. Before/after inspected at 4x–8x: hair/shoulder speckles gone; hair wisps, sweater/tote/sneaker whites, jean highlights intact.

### Re-verification (all 4 final frames)

- Alpha: 204×204 srgba, opaque=false, all 4 corners a=0, **0 semi-transparent px** per frame (magick + Pillow).
- Registration: bbox (66,6)-(138,196) = 73×191, cx 102.0, feet bottom 196 on **all four frames** — zero jitter, zero drift.
- Adjacent-frame deltas (alpha-masked, >10 RGB sum): F1→F2 7175, F2→F3 5458, F3→F4 5584, **F4→F1 6487** — wrap now inside the family range (was the outlier boundary before). All 4 frames are one chained render family; the texture-shift wrap caveat from the first round is resolved.
- `idle_strip_4x.png` (dark bg, labeled F1–F4) and `idle_preview_2x.gif` (600ms hold on F1, 250ms F2–F4) rebuilt from finals.

### Generation count

1 codex exec run, 1 image_gen render (first attempt accepted). Cumulative phase total: 6 exec runs / ~9 renders.
