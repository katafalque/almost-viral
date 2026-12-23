# CRITIQUE — PLAN-pixel-pivot Phase 1, Step 1: character candidates

Generated 2026-08-22 via Route A (Codex CLI, ChatGPT auth, built-in image_gen tool),
style master `.claude/art-bible/refs/pixel_style_master.png` attached to every generation.
Prompts saved next to outputs as `candidate_X.prompt.txt`.

## What was applied from ART-BIBLE-pixel-addendum-v0.3

- §0: style master attached as reference to every generation prompt.
- §1: generated at 1024, nearest-neighbor (`-filter point`) downscale to grid so character
  alpha-bbox height ≈ 192 px; 4x nearest-neighbor review upscales; no sub-pixel work.
- §2: ~4.5-heads proportion demanded in every prompt (re-anchored harder in B rev 2 after
  a 6-head fail); soft low-contrast elliptical contact shadow required, no wall shadows.
- §3: expressive face (eyes with highlights, brows, lips) demanded; hair designed as the
  #1 identity feature per candidate; 1–2 signature accessories each.
- §4: each candidate owns saturated accent colors; no pure-black fills (shadows are gray).
- §5: deliberate interior AA only; hard edges vs transparency — every final has ZERO
  semi-transparent pixels (verified programmatically); baked checkerboard dithering found
  in shadows was flattened out.
- §6: alpha verified per file (`magick identify` channels+opaque, 4-corner alpha=0);
  dark reference background leaking = auto-reject (never occurred; checkerboard bake-in
  occurred and was fixed/regenerated).
- §7: never-list used as the per-candidate checklist below.

## Candidate A — "Streetwear" (1 generation attempt + local shadow cleanup)

Identity: deep-brown-skinned woman, electric-teal coily afro; purple/orange color-block
bomber over white crop tee, black cargos, orange-accent high-tops; headphones on neck,
gold chain, hoops. Vibe: bold streetwear energy.

| Check | Verdict |
|---|---|
| §2 ~4.5 heads, not chibi/realistic | PASS (~4.8 heads, in family with master) |
| §2 silhouette reads at small size | PASS (afro + puffy jacket + wide cargos) |
| §2 soft contact shadow, not pure black | PASS (gray ellipse; checker texture flattened locally) |
| §3 expressive face (eyes/highlights/brows/lips) | PASS |
| §3 distinct from style master + hair-as-identity | PASS |
| §4 clean saturated palette, hue-shifted ramps | PASS |
| §5 clean clusters, interior AA only, hard edges | PASS (0 semi-transparent px) |
| §6 alpha verified, no dark bg | PASS (srgba, opaque=False, 4 corners alpha 0) |
| §7 never-list | PASS |

Note: generation initially arrived as opaque RGB with checkerboard; Codex self-corrected
via border floodfill (border-connected background only — verified no interior holes over
green/magenta flattens). Faint baked checker inside the contact shadow flattened to a
single gray via region-limited color replace.

## Candidate B — "Glam" (2 generation attempts + local fixes)

Identity: fair-skinned woman, platinum blunt bob with bangs; emerald satin blazer+skirt
co-ord, black top, tights, heeled ankle boots; white cat-eye sunglasses on head, quilted
crossbody bag, gold hoops, red lip. Vibe: polished boss-energy.

Attempt 1 REJECTED (kept as /tmp/spritegen/candidate_B_v1_rejected.png): ~6-head
fashion-illustration proportions, and Codex's global white chroma-key punched alpha holes
through the bangs, sunglasses and eye whites. Rev 2 prompt: hard 4.5-head anchor +
border-floodfill-only transparency instruction.

Attempt 2 checklist:

| Check | Verdict |
|---|---|
| §2 ~4.5 heads | PASS (~4.3, closest to master of the three) |
| §2 silhouette | PASS (bob + blazer + boots) |
| §2 contact shadow | PASS (after local fix, see note) |
| §3 expressive face | PASS (strongest face of the set) |
| §3 distinct identity | PASS |
| §4 palette | PASS (emerald+gold vs master's pink/tan) |
| §5 clean clusters, hard edges | PASS (0 semi-transparent px) |
| §6 alpha verified | PASS |
| §7 never-list | PASS |

Local fixes applied: enclosed between-legs pocket still held baked checkerboard
(border floodfill can't reach enclosed regions) — cleared with an interior floodfill
(fuzz 6%, seed inside the pocket; shadow gray verified out of fuzz range); shadow checker
tones flattened to one gray. White blob at the hip is an outlined satin-shine highlight
in the art, not a hole (verified over magenta at 4x).

## Candidate C — "Cozy-casual" (1 generation attempt + alpha threshold cleanup)

Identity: East Asian woman, copper-auburn high messy bun with wispy bangs, round
gold-frame glasses; oversized cream cable-knit half-tucked into cuffed light-blue mom
jeans, mustard low-top sneakers, canvas tote with mustard stripe. Vibe: warm book-cafe
lifestyle.

| Check | Verdict |
|---|---|
| §2 ~4.5 heads | PASS-with-note (~5 heads, slightly taller than master but in family) |
| §2 silhouette | PASS (bun + oversized knit + tote) |
| §2 contact shadow | PASS (warm taupe ellipse, no checker — cleanest shadow of the set) |
| §3 expressive face | PASS (softer/gentler rendering than A/B; still reads eyes+brows+lips) |
| §3 distinct identity | PASS |
| §4 palette | PASS (cream/denim/mustard; knit dither is deliberate texture per §5) |
| §5 clean clusters, hard edges | PASS after cleanup (see note) |
| §6 alpha verified | PASS |
| §7 never-list | PASS |

Cleanup: raw output had a near-fullscreen faint alpha haze + ~8k semi-transparent edge
pixels; applied 50% alpha threshold (binary alpha) — final has 0 semi-transparent pixels
and a tight character bbox. Codex itself caught and fixed a checkerboard bake-in mid-run.

## Grid versions (nearest-neighbor, `-filter point`)

| Candidate | Scale | Grid canvas | Char height (alpha bbox) |
|---|---|---|---|
| A | center-crop 1020 → exact 1/5 | 204×204 | 195 px |
| B | 1024 → 309 (×0.30176) | 309×309 | 192 px |
| C | center-crop 1020 → exact 1/5 | 204×204 | 192 px |

Note for Gate 1: B was generated at a chunkier on-canvas scale (fewer source px per
character), so its effective pixel density differs from A/C at equal character height —
whichever candidate is chosen defines the pixel unit going forward (§1); density will be
normalized when the chosen master is re-cut for production frames.

## Open items for Gate 1

- v0.3 addendum sign-off (§8) together with candidate choice.
- Chosen candidate's 1024 original becomes `.claude/art-bible/refs/pixel_char_master.png`.
- All shadows are currently fully opaque gray/taupe; if a semi-transparent shadow is
  preferred for compositing, that is a one-line post-process on the chosen master.
