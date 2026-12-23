# GATE 1 — Orchestrator checklist verdicts (human picks)

Date: 2026-08-22 · Reviewed eyes-on by orchestrator against `pixel_style_master.png` +
`ART-BIBLE-pixel-addendum-v0.3.md`. sprite-artist's own critique: `phase1/CRITIQUE-phase1.md`
(independently spot-checked; no disagreements found, plus my own notes below).

## Candidate A — Streetwear (teal afro, purple/orange bomber, black cargos)

| Item | Verdict |
|---|---|
| §1 grid (integer 1/5 downscale, 195px char) | PASS |
| §2 proportions ~4.5 heads | PASS (~4.8, in family) |
| §2 silhouette | PASS — strongest of the set (afro + puffy bomber + wide cargos) |
| §2 contact shadow | PASS |
| §3 face expressive | PASS |
| §3 distinct identity, hair-first | PASS |
| §4 palette (saturated, clean ramps) | PASS — pops hard against warm-beige room palette |
| §5 clusters/AA/edges | PASS (0 semi-transparent px) |
| §6 alpha | PASS (verified) |
| §7 never-list | PASS |

**Orchestrator note:** hands are in pockets in the idle master. Usable, but as identity
authority for chained animation edits, visible hands would anchor better — if A is picked,
Phase 1.3 turnaround prompts must explicitly describe the hands.

## Candidate B — Glam (platinum bob, emerald co-ord, heeled boots)

| Item | Verdict |
|---|---|
| §1 grid | PASS-with-note — non-integer ×0.30176 downscale; chunkier effective pixel density than A/C. If picked, master gets re-cut at normalized density (one regen/re-cut, already planned by artist) |
| §2 proportions | PASS (~4.3, closest to master) |
| §2 silhouette | PASS (bob + blazer + boots) |
| §2 contact shadow | PASS (after artist's local fix) |
| §3 face expressive | PASS — strongest face of the set |
| §3 distinct identity | PASS |
| §4 palette | PASS (emerald + gold) |
| §5 clusters/AA/edges | PASS (0 semi-transparent px; hip highlight verified not-a-hole) |
| §6 alpha | PASS (attempt 1 rejected for alpha holes; attempt 2 clean) |
| §7 never-list | PASS — borderline: roundest/most chibi-leaning of the three, still clearly in family |

**Orchestrator note:** pencil skirt + heels will constrain walk/sit/sleep posing more than
pants; workable but expect more revision rounds in Phase 2.

## Candidate C — Cozy-casual (copper bun, glasses, cream knit, mom jeans)

| Item | Verdict |
|---|---|
| §1 grid (integer 1/5, 192px) | PASS |
| §2 proportions | PASS-with-note (~5 heads, tallest/leanest of set) |
| §2 silhouette | PASS (bun + oversized knit + tote) |
| §2 contact shadow | PASS (cleanest shadow) |
| §3 face expressive | PASS (soft rendering; eyes/brows/lips read) |
| §3 distinct identity | PASS |
| §4 palette | **CONCERN** — cream/denim/mustard is the most muted set; the room is warm beige (v0.2 §2: "character owns the most saturated colors on screen"). Risk of melting into the room; mustard accents may not carry it alone |
| §5 clusters/AA/edges | PASS-with-note — hair wisps leave scattered near-orphan pixels around the bun; reads as intentional messy-bun styling at 1x but is the noisiest edge of the set |
| §6 alpha | PASS (after 50% alpha threshold cleanup) |
| §7 never-list | PASS |

## Summary

- **A**: cleanest all-pass, best room-contrast, best silhouette. Only note: pocketed hands.
- **B**: best face, most master-like proportions; density normalization required if picked; skirt constrains animation posing.
- **C**: charming but two soft flags (room-contrast risk, hair-edge noise) — pickable, ideally with a saturation-bump revision.

Also awaiting at this gate: v0.3 addendum sign-off (it supersedes v0.2 §3 chibi recipe for
pixel assets — open question logged in STATUS.md).
