# CRITIQUE — Phase 1 step 3: Turnaround set (side + back)

Date: 2026-08-22 · Route A (codex exec + built-in image_gen, ChatGPT auth) · both views passed on **attempt 1** (codex internally self-corrected output format before handoff; no re-prompt needed). Total image turns: 2 prompts (~3 internal render/normalize turns on codex's side). No quota/rate-limit events.

References attached to every generation: `refs/pixel_char_master.png` (identity) + `refs/pixel_style_master.png` (style).

## Addendum v0.3 application notes

- §1: generated 1024, grid = center-crop 1020 → exact 1/5 nearest-neighbor (same recipe as candidate C); 4x NN review copies only.
- §2: ~4.5-heads proportions named in both prompts; contact shadow required as low-contrast warm-taupe ellipse.
- §3: identity lock block (hair/glasses/outfit/palette/accessories) named UNCHANGED verbatim in both edit prompts.
- §4/§5: hue-shifted 2–3 tone ramps + clean clusters + interior-only AA in prompt; hard edges verified (0 semi-transparent px both files).
- §6: transparent bg mandated; style master's dark bg named as auto-reject in prompt; alpha verified per file.
- §7 never-list: negatives embedded (no chibi, no painterly, no halo, no dark bg, no baked checkerboard).

## SIDE view — `refs/pixel_char_master_side.png` — PASS (attempt 1 of 1)

Direction choice: strict profile facing LEFT; tote hangs on the near shoulder (visible at her side) — see consistency note below.

| Check | Verdict |
|---|---|
| Strict side profile, no 3/4 drift | PASS |
| Pixel density matches master | PASS |
| ~4.5 heads, idle stance energy kept | PASS |
| Bun shape + wispy bangs/nape strands (identity) | PASS — bun silhouette reads instantly |
| Glasses visible in profile (rim + gold temple arm) | PASS — lens rim on cheek, gold arm to ear |
| Cream cable-knit, half-tuck | PASS — knit texture continues |
| Cuffed light-blue mom jeans | PASS |
| Mustard low-top sneakers | PASS |
| Tote + mustard stripe | PASS — stripe visible |
| Palette match vs master | PASS — same copper/cream/denim/mustard ramps |
| Contact shadow (warm taupe, not black) | PASS |
| Expressive visible eye w/ highlight | PASS |
| No furniture/effects/text baked in | PASS |
| Alpha: srgba, opaque=False, 4 corners a=0, semi-transparent px = 0 | PASS (no cleanup needed) |
| Grid char height (target ~192) | **192px** — exact match |

## BACK view — `refs/pixel_char_master_back.png` — PASS (attempt 1 of 1)

| Check | Verdict |
|---|---|
| Strict back view, no face | PASS |
| Pixel density matches master | PASS |
| Bun + nape wisps star the silhouette | PASS |
| Gold earrings peek past ears | PASS (glasses arms not distinctly visible — allowed as optional in prompt) |
| Cable-knit back texture | PASS |
| Jeans back pockets + ankle cuffs | PASS |
| Mustard sneaker heels | PASS |
| Tote on her LEFT shoulder (viewer-left from behind) | PASS — anatomically consistent with front |
| Palette match | PASS |
| Contact shadow | PASS |
| Alpha: srgba, opaque=False, 4 corners a=0, semi-transparent px = 0 | PASS (codex cleared between-legs trapped bg; verified no holes in sprite body) |
| Grid char height (target ~192) | **190px** — within tolerance ("a few px of 192") |

## Consistency montage — `turnaround_consistency_sheet.png`

Front/side/back are unmistakably the same character: same copper bun mass, same cream knit weight, same denim value, same mustard accents, same shadow treatment, same pixel density, heights 192/192/190.

**Logged deviation (minor, deliberate):** front + back carry the tote on her left shoulder; the left-facing side profile shows the tote on the near (right) shoulder so the signature accessory stays visible in profile. Standard sprite-turnaround convention (side sprites are mirrored in-game); flag to human only if strict anatomical continuity is required for animation.

## Files

- Masters: `.claude/art-bible/refs/pixel_char_master_side.png`, `.claude/art-bible/refs/pixel_char_master_back.png` (1024, verified alpha)
- Review: `turnaround_side_grid.png` (+`_4x`), `turnaround_back_grid.png` (+`_4x`), `turnaround_side.prompt.txt`, `turnaround_back.prompt.txt`, `turnaround_consistency_sheet.png` (this folder)
