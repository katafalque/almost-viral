# PLAN-room-hud-v2 — Phase 1 R2 notes (redo after human rejection)

## Pipeline choice + rationale

- **generate2dmap `scene_mode` layered contract** governs the shell and the assembly:
  foundation-only base, separated transparent props, center-bottom placement anchors,
  explicit paint order, composed QA preview. The rejected attempt's root failure
  (single-shot scene composition) is exactly what this contract forbids.
- **generate2dsprite prop workflow** produced every prop: solid `#FF00FF` magenta raws,
  one-by-one for large/tall/wide/collision-bearing objects, square packs only for
  compact props, layout guides for 3x3/2x2 packs, `extract_prop_pack.py` +
  `remove_chroma_key.py` as deterministic processors, per-cell manifests with
  edge-touch QC.
- Generation route: **Codex CLI (Route A)**, built-in image_gen, serial `codex exec`
  calls (nohup + poll), style reference attached to every call
  (`refs/v0_room_approved.png`). Model: gpt-image via Codex ChatGPT subscription.
- **Shell decision:** the live approved base (`spr_room_bg.png`, 258×559) is reused
  byte-identical as the foundation layer (layer-separation contract: regenerating
  approved geometry is pure risk). The denser wall treatment (garland, 4 small frames,
  2 posters — the ideas the human kept from the rejected mockups) was generated as
  separated decor sprites and composited into `shell.png` (258×560; +1 extended floor
  row). Shell is EMPTY of furniture. Relation to live: device frame = 5× nearest
  → 1290×2800, cropped to 1290×2796.

## Skills applied / consciously not applied

- `generate2dsprite/SKILL.md` + `references/prompt-rules.md`: APPLIED — magenta
  background + containment prompt blocks, agent-written prompts (no prompt-builder
  script), layout guides via `make_layout_guide.py` for 3x3/2x2/custom 1x2 packs,
  processor-only postprocessing, per-asset `.prompt.txt` retained (work-r2/raw/).
  NOT applied: animation-grid rules, anchor sheets, scale profiles, Godot contracts —
  no animated/body assets in this phase (character is never generated, per the brief).
  `generate2dsprite.py process` was not used for singles: it bbox-fits into fixed
  cells, but this phase needs exact contract-px output; replaced with deterministic
  chroma-key → binarize → trim → nearest resize (`finish_prop.py`) + the same QC
  checks (edge/alpha/visual).
- `generate2dmap/SKILL.md` + `references/layered-map-contract.md` +
  `references/prop-pack-contract.md`: APPLIED — scene_mode axes, foundation-only base,
  prop classification gate (tall ringlights/phone_t2 one-by-one or custom tall-cell
  pack; wide bed/shelf/rug/garland one-by-one on wide canvas; compact gear/decor in
  3x3/2x2 packs), `extract_prop_pack.py` with manifests, center-bottom anchor
  convention, y-sort paint order, composed QA preview. NOT applied: dressed-reference
  mockup pass (the human-approved live game screen + rejected-mockup slot layout
  already fix identities/placements; a dressed reference would be a third single-shot
  scene — the rejected failure mode), collision/walkmesh metadata (Home screen has no
  walking gameplay; slots are the runtime contract), tile/parallax modes (n/a).
- `video2dsprite`: NOT used (Grok-Build-only, per brief).

## Generation count + QC

13 Codex image generations total (~1–2 min each, zero rate-limit stalls):
- Round 1 (12): desk, chair, bed, blanket_edge, shelf, rug, garland, phone_t2,
  ringlights 1x2 custom-tall pack, gear 3x3 pack, plaques 2x2 pack, decor 3x3 pack.
  One driver false start (variadic `-i` flag swallowed the prompt; no images burned).
- Round 2 (1): desk regenerated — round-1 desk was 1.9:1 wide vs ~1:1 contract target.
  R2 desk = 137×100 content (0.52 U) — accepted (width liberty noted below).

Per-prop QC: all pack cells extracted with `edge_touch=false` except `pc-t2` and
`plant` — visually confirmed complete (harmless padded-crop contact with cell
boundary; skill's allow-source-edge-touch case). No rejects, no text/UI artifacts,
no character leakage from the style reference.

## Critique rounds (assembly)

1. R1 composite review: desk proportions fail → regen; all other props pass checklist
   (style/palette/projection/containment vs art bible v0.2 §5 + v0.3 §7).
2. R2 composite review: magazines fully hidden behind plant → removed from mockup
   (kept as spare asset `spr_decor_magazines.png`); mug clipped monitor edge by 1px →
   moved x150→146; slotmap labels collided in clusters → collision-avoiding labels.
3. Alpha hardening: all 32 props binarized alpha (no matte fringe, magenta-fringe
   audit = 0 pixels in every prop), uniform 1px transparent border added so every
   file passes channels+opaque+4-corner checks; compositor anchors on alpha-content
   bbox so the border adds zero placement drift.
4. Grayscale contrast check (work-r2/grayscale_check.png): character separates from
   wall; props stay a step more muted than the character (v0.3 §4).

## Scale contract summary

See `scale_contract.md` (written before generation). Character = 1.0 U = 191 native px
(`spr_char_idle_01` alpha-bbox). Key deliveries (content px, ratio): desk 137×100
0.52U · chair 73×112 0.59U · bed 200×68 (1.05 U long) · ringlight_t1 0.68U /
t2 0.79U · **mic_t1 12×24 0.13U, mic_t2 29×34 0.18U — desk-scale, rejected floor-mic
scale is dead** · phone_t1 0.21U desk tripod / phone_t2 0.63U floor tripod ·
pc_t0 0.12U / t1 0.19U / t2 0.23U · plaques 0.10U · plant 0.35U. The prop sheet
shows every prop at contract scale beside the character.

## Character byte-identity (assembly)

- Frame used: `spr_char_sitting_01.png` (at-desk sitting frame), composited 1:1 native
  px at canvas offset (84,253) — feet at y=450 between chair (440) and desk (470).
  No scaling, no resampling of the sprite; whole canvas upscaled 5× nearest.
- sha256 of the game file (recorded in anchors `_meta`):
  `7efefe0b5368e3e40d68f3ae4749593bc1cd19de78c21a2d2fde04dfe1c3603b`
- Desk-group paint order (the stack bug this plan kills):
  chair → CHARACTER → desk → pc/mug/mic (desk-surface gear always after desk).

## Liberties taken (flagged for the human gate)

1. Desk content is 137 px wide vs the contract's ~100 estimate (height on-contract at
   0.52U). It reads well in the composite; narrow it only if the desk group must
   shrink for UI reasons.
2. Milestone plaques use a star/diamond badge progression (bronze→silver→gold→
   iridescent) instead of follower numerals — pixel numerals are unreadable at 0.10U
   and play-button awards would be YouTube trade dress. Confirm or request numeral art.
3. `led_slot` is occupied by the fairy-light garland (baked into the shell for the
   mockup); if LED strip tiers become purchasable gear, garland moves to a decor slot.
4. `spr_decor_magazines` delivered but not placed in the r2 mockup (clutter).
5. blanket_edge delivered for the sleep state; not shown in the at-desk mockup.
6. Wall decor (garland/frames/posters) is baked into `shell.png` per the amendment,
   AND shipped as individual transparent sprites in `props/` so runtime can layer
   them separately if preferred.

## Open questions for the human

- Desk width (see liberty 1) — keep chunky 137 px or regenerate narrower?
- Plaque badge language OK (stars/diamond, no numbers)?
- Should the garland be a static shell element in-game, or a separately layered
  (possibly animated twinkle) sprite?
- Bed is 78% of screen width at 1.05 U length and crops 3 px off the left edge by
  design (wall-abutted). Acceptable?

## File inventory

- `shell.png` 258×560 (base byte-identical live bg + wall treatment)
- `props/` — 32 transparent PNGs (all: srgba, opaque=False, binary alpha,
  4 transparent corners, zero magenta fringe)
- `prop_sheet.png` — labeled contract-scale sheet with character reference
- `scale_contract.md` — written pre-generation
- `optionA_r2_full.png` 1290×2796 — assembled mockup, top-tier gear, char at desk
- `optionA_r2_slotmap.png` + `optionA_r2_anchors.json` — named slots, center-bottom
  anchors in 258×560 space, paint order + char hash in `_meta`
- work artifacts: `../work-r2/` (raw sheets + prompts, extraction manifests, logs,
  compose/finish scripts, grayscale check)
