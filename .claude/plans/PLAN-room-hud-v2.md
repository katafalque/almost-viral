# PLAN: Room v2 + HUD & Flow Polish

## AMENDMENTS (2026-08-25, human-gated at Phase 1 — BINDING for Phases 2–6)

Phase 1 resolved after three rounds. Outcomes every later phase builds on:

1. **Modular art pipeline adopted (standing policy):** empty shell + individually forge-generated transparent props (agent-sprite-forge: generate2dsprite/generate2dmap, provenance + raw sheets mandatory) under a written scale contract (character = 1.0 U = 191 native px) + composited byte-identical character sprites. The character is never generated into a scene.
2. **Room direction: Concept C1 "Golden Hour Atelier" APPROVED** (Option B and full iso dead). Final approved assets: `.claude/plans/review/room-hud-v2/mockups-r3/` — `shell_final.png`, `props/` (27), `anchors.json` (19 slots, paint order + char sha in `_meta`), `scale_contract.md`, `placement_study.md`, camera-view mockups.
3. **PANORAMIC ROOM (human-approved):** canvas 645×560 native = 2.5 portrait viewports (viewport 258×560, single 5× NN to 1290×2800 cropped 2796). **Camera: free-follow** — slides horizontally with the character (left↔right), no vertical pan, native x clamp [0, 387]. Phase 2 gains a camera-follow system; architect specs follow/clamp/smoothing, interaction with full-bleed UI + safe area, and off-viewport interaction rules before implementation.
4. **Visibility mandate:** everything placed in the room must be perfectly legible; slot layout already satisfies it per the placement study (each slot fully visible in ≥1 natural camera position).
5. **Upper-wall decor sparseness accepted** as progression headroom (decor slots fill via milestone rewards). Plaques as ribbon-hung mini-frames with star/diamond badges accepted as mockuped (revisit-eligible).
6. **Sleeping-sprite fit:** existing sleeping sprite (169 px) overhangs the daybed mattress (~150 px). Phase 2 must check the lying pose and make necessary adjustments — sprite-side fixes route to sprite-artist, bed/asset-side to implementer per architect's call.
7. **Phase 5 rulings:** 5.1 investigation complete (see STATUS). Allocating at 00:00 = designed behavior, leave ungated. **NO forced auto-sleep (SPEC-energy F2 upheld).** 5.2 scope: (a) swap the ambient night window from device-local time to `GameClockNightWindow` (the missing-gating defect at UIRootController.cs:146), (b) soft night sleep nudge (yawn/zzz hint), (c) wire the never-wired bed disabled-shake (Spec B §5); flag-and-fix-if-trivial: REST at the exact 06:00 wake tick restores 0 energy.
8. **Gates:** human delegated all remaining gates to the orchestrator (2026-08-25, unattended run) — strict checklist review per phase criteria, one revision round on fail, evidence + written verdicts staged for the human's return.

**Executor:** Orchestrator. Specialists: sprite-artist (room/prop/avatar art), unity-implementer (slots, sorting, HUD, screen fixes). Fixes the post-content-depth visual/UX debt: cramped stacked props, empty room, oppressive top banner, allocation-screen ergonomics, shop occlusion, and the day/night rhythm check.

**References for all art:** `pixel_style_master.png`, character master, current screenshots, and NEW: `.claude/art-bible/refs/room_layout_ref.jpeg` (human: save the isometric room reference there). IMPORTANT interpretation: take the reference's STRUCTURE (diorama density, wall-hugging furniture, everything in a designed place) — NOT its dark neon palette. Cozy palette stays.

## Phase 1 — Room direction mockups (sprite-artist) — THE decision gate

Produce two full mockups of the same furnished room (character composited in, all owned-gear props placed):
- **Option A — Enhanced frontal:** current projection, but dense: rug, posters/LED strip (cozy colors), shelf styling, window treatment; floor band deepened slightly; every prop at a designed anchor with correct overlaps.
- **Option B — 3/4 depth (Stardew-style):** near-frontal walls + visibly receding floor plane; furniture along two walls; character (EXISTING sprites, unchanged) positioned on the floor plane with y-sorting. Show the character at desk and at bed to prove existing sprites read correctly at this projection.
Both options must include a **slot map** overlay: named anchor points (desk_slot, mic_slot, light_slot, bed_slot, decor_1..n) showing where every current and future gear tier lives.

**Gate (human):** pick A or B (or request one revision). NOTE for human: full isometric (as the raw reference) was excluded — it would force regenerating all character animations; if you want true iso anyway, say so at this gate and a separate costed plan will be drafted.

## Phase 2 — Room implementation (unity-implementer)

1. Rebuild room per chosen mockup: `PropSlotSO` anchor system — each gear line maps to a slot; buying/upgrading swaps the slot's sprite. Decor slots included for milestone rewards.
2. Y-sorting (or explicit sort layers for Option A) so character/props overlap correctly at every position — kill the desk/chair/PC stacking bug specifically; regression screenshots at desk, bed, and walking between.
3. Character waypoints re-authored for the new layout (walk paths don't clip furniture).
Skills: `scriptableobject-architecture`, `asset-import-pipeline`, `state-machine-architect`.

## Phase 3 — HUD slim-down (unity-implementer + sprite-artist for small assets)

1. Top banner → ONE row, slimmer: avatar (see 3) + @handle left; followers + cash chips right. Day/time chip MERGES into the same row (compact: sun/moon icon + D24 09:00) or docks as a small chip directly under the right edge — implementer proposes in a mockup, whichever costs less height.
2. Energy pips: permanent single home — docked bottom-left above the nav (near the trend chip), NEVER overlapping room art; visible on every screen where energy matters (home + create flow).
3. Banner background: reduce height ~35–40%, keep the pixel frame but let it sit at the very top edge (no floating gap), so the window/curtains read behind it.
4. Avatar: sprite-artist generates a proper tiny pixel portrait of the character (head crop style, 3 expressions for later use); replaces the placeholder silhouette.
Acceptance values test: 1.2M followers / $999K — nothing clips.

## Phase 4 — Creation & shop screen fixes (unity-implementer)

1. Allocation screen: kill the dead spacing — all 5 categories fit one screen, no scrollbar at reference resolution. Number model clarified: slider shows allocated points ("4 pts"); the projected score ("→ 7/10") sits right-aligned with a tiny arrow, once, with a one-line legend at top ("points → projected score"). Locked-category pattern (reason text) kept as-is — it's good.
2. Confirm button: "+3h" → explicit: "Start Production (3h)" — and wherever a stage costs in-game time, the cost is written in words, not a bare suffix.
3. Shop: bottom padding = nav height + center-button overhang so no row is ever occluded; scroll indicator respects it.
4. **Spec-F audit:** compare shipped gear effect mappings against the spec (mic→Production, ring light→Visuals, etc.). If shipped data deviates (mic granting Creativity per screenshots), either fix the data to spec or log the architect's justified deviation — no silent drift.

## Phase 5 — Day/night rhythm verification

1. Implementer verifies the clock gating against Spec B's intended rhythm: when is creation allowed, when does auto-sleep trigger, what does the player see if they act at odd hours. Reproduce the screenshot timeline (sleeping 09:00, allocating 00:00) and determine: bug, missing gating, or acceptable emergent behavior.
2. Fix if bug (with test); if design gap, implement the spec's rhythm: creation costs day hours, night window nudges sleep (soft — the character yawns/zzz hint, auto-sleep only at zero energy). Report the before/after timeline.

## Phase 6 — Acceptance

- [ ] Room reads dense and cozy; zero prop stacking/overlap errors at any character position.
- [ ] Every owned gear tier visibly present at its slot; buying an upgrade changes the room immediately.
- [ ] Top banner ≤ ~60% of its previous height, one row; window art visible behind; big-number clip test passes.
- [ ] Energy visible consistently at its single home.
- [ ] Allocation screen: no scroll, numbers self-explanatory, time-cost buttons in words.
- [ ] Shop fully readable to the last row.
- [ ] Day/night rhythm matches spec (or documented deviation approved).
- STATUS.md updated; before/after screenshot pairs for every fix.

## Out of scope

Full isometric conversion (separate costed plan if requested at Gate 1), new mechanics, room themes/skins (logged as future IAP idea), sound.
