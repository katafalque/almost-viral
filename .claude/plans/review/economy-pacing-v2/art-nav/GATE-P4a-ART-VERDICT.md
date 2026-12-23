# P4a ART GATE — VERDICT: ✅ ACCEPTED on the stated criteria, with one real finding for the human

**Date:** 2026-08-26 · **Gate:** orchestrator eyes-on, per the plan's "icon sheet composited over the
current screenshot, judged against the banner's palette/frame weight per the art bible checklist —
park the composite for morning review."

## Orchestrator-verified independently (not taken on report)

| Check | Result |
|---|---|
| Deliverables present | ✅ 12 icons: 4 nav × active/inactive (16×16), create button default/pressed (36×36), bill + hustle (16×16), plus `_thumbs128/` and `_silhouette/` companions. |
| **Alpha is binary** | ✅ Verified by decoding the PNGs myself: `PARTIAL=0` on every sampled file. Home-active 131 transparent / 125 opaque, shop-inactive 130/126, bill 116/140 — real silhouettes, ~50 % transparent, **no opaque background rectangles**. (I checked this specifically because at 1× the icons appear to sit on a light tile; that tile is the icon's own body fill, not a background — no defect.) |
| Fringe audit method | ✅ Correct method used — every opaque pixel's exact RGB checked against the declared palette, **not** alpha-only. This is the standing rule born from the 718-px defect that once passed an alpha-only check. **0 contaminated pixels across all 12 files.** |
| Forge provenance | ✅ Complete table: 6 raw magenta sheets, every one through `generate2dsprite.py process` with `--strict-qc`, all prompts retained under `work/prompts/` (including the rejected round 1), reference images under `work/refs/`. Route A via `codex exec`, no API cost. |
| Palette discipline | ✅ **Sampled, not eyeballed** — `magick -unique-colors` against the shipped assets. Every hex reused verbatim; the inactive muted fill `#D1BD9B` was reused from an existing shadow tone rather than inventing a new colour. |
| Scale contract | ✅ Reverse-engineered from the shipped banner before generating: all banner icons are native 16×16 at a 5× display multiplier; create button native 36×36 at 5×. New assets match exactly. |

## The diagnosis was right, and it is the valuable part

The brief assumed the mismatch was pixel density. **It wasn't** — the artist checked and found the old
nav icons were *already* native 16×16. The actual defect: **feed-active and 3 of 4 inactive states were
thin 1-native-pixel hollow outline glyphs with no fill**, while every banner icon is fully filled and
2–3 tone shaded. Confirmed in the before/after composite: the old feed/shop/profile are hollow
wireframes; the new set is filled and shaded.

That is a better problem statement than the plan's, arrived at by measuring instead of assuming.

## My eyes-on judgment (4×, 1×, and in-context)

**Passes the stated criteria.** Palette family, pixel density, frame weight and corner treatment now
match the banner and the C1 room. Specific strengths at true device scale:
- **Create button** is the standout — the new bevelled double-ring reads as a crafted plaque and sits
  naturally against the room's brass/wood detailing. Clearly better than the old flat disc.
- **Home** has real identity from the gold roof, and good contrast.
- **Feed** reads crisply at 1×.

## ⚠️ FINDING — the inactive set is not internally consistent in visual weight

Judged at 1× in `nav_composite_review.png`, the three inactive icons do not read as the same tier:

- **feed-inactive** carries strong dark tile dividers and reads nearly as loud as an active icon;
- **shop-inactive** and **profile-inactive** are pale tan fills with a thin outline on a cream nav
  band, and **profile-inactive is the faintest element in the entire bar** — at true phone scale it
  comes close to disappearing.

Muting inactive states is correct; muting them *unequally* is not. This is a craft inconsistency
rather than a taste preference, and it is the one thing I would want changed. **The targeted fix is
small** — bring shop/profile-inactive up to feed-inactive's outline/contrast weight, or bring
feed-inactive down to theirs; either direction, one regenerated 2×2 inactive sheet.

I have **not** spent a revision round on it overnight, because the plan's Phase-4 art gate explicitly
ends at "park the composite for morning review" and **art direction is a standing human checkpoint** in
this project. It is logged here and in STATUS so the human can rule in one line.

## The artist's own flagged items — my rulings

1. **feed-inactive's outer corners aren't bevel-cut** like the rest of the set. **Real, minor**; folds
   naturally into the same targeted fix as my finding above.
2. **`icon_bill.png`'s "$" mark is minimal at 16 px.** Accepted — 16×16 is the contract, and the icon
   reads as an invoice by silhouette. Revisit only if it tests badly in the Bills view.
3. **`pixel_snap2.py` sits outside the skill's shipped `scripts/`.** **ACCEPTED, and flagged for the
   human as the one place the letter of the forge ruling is stretched.** Reasoning: the standing ruling
   ("any asset produced outside the forge workflow is rejected regardless of quality") exists to prevent
   hand-drawn or single-shot-composited assets bypassing the pipeline. Here **100 % of the generation is
   forge** — 6 magenta sheets, stock processor, strict QC. The extra pass is deterministic finishing that
   *invents no shapes*, only re-quantizes already-generated pixels to the declared palette. It exists
   precisely to satisfy the *other* standing rule: the stock Lanczos downscale leaves semi-transparent AA
   fringe, which is the exact failure mode the fringe audit forbids. Disclosed, kept in `work/`, and
   reproducible. **The human may still overrule.**
4. **Whether inactive states should have been deterministically recolour-derived** from the actives
   rather than re-generated. Good question. Derivation would have *guaranteed* silhouette parity and
   probably prevented my finding above. **Recommend derivation if a fix round happens.**

## Ruling

**ACCEPTED.** Style-match, palette, frame weight, scale contract, alpha and fringe discipline all pass,
and the provenance is complete and honest. The inactive-weight inconsistency is parked as a named
finding with a one-line fix, not treated as a blocker.

**Wiring may proceed** — the plan requires "composite-over-screenshot review before wiring", and that
review has now happened. If the human rejects the icons in the morning, re-wiring is cheap: same
filenames, GUID-preserving overwrite, the established pattern in this project.
