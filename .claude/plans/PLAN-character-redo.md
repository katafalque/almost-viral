# PLAN: Character Redo — Make Them Alive

**Executor:** Orchestrator. Art quality plan — slower and pickier than normal: the gates here are visual, and the human is the final gate twice.

## Context

v0 character rejected: read as "a bunch of geometric schemas" — un-beveled primitives, no face, wrong proportions, stiff pose, no pop against the room. The room/diorama is APPROVED and must not change. The authority for everything visual is `.claude/art-bible/ART-BIBLE.md` (v0.2), especially section 3 (character recipe), 5 (never-list), and 6 (critique loop). Every delegation to blender-artist MUST instruct it to read the art bible first and run the section-6 critique loop.

## Phase 1 — Character concepts (blender-artist)

1. Read ART-BIBLE.md fully. Restate section 3 as a build checklist before modeling.
2. Build ONE new character model per the recipe (beveled everything, 2.5–3 heads, full face, hair as identity shape).
3. Render **3 variants** (hair style / outfit accent / idle pose differ; recipe constant), each as:
   - full-size render on transparent bg,
   - 128px thumbnail,
   - black silhouette,
   - composite over the approved room background (grayscale contrast check included).
4. Self-critique each variant per bible section 6 (written pass/fail checklist), iterate minimum 3 rounds BEFORE presenting.

**Gate (human):** human picks a variant or requests a targeted revision round. Do not proceed on "close enough" — revise until the human says go.

## Phase 2 — Pose set (blender-artist)

For the chosen variant, produce the pose set replacing v0 sprites 1:1 (same filenames, same resolutions, same render contract as PLAN-first-playable Phase 3):
1. `spr_character_idle` ×2–3 subtle variants (breathing/weight-shift frames — these will finally activate the idle loop from the known-gaps list).
2. `spr_character_creating` poses: filming (phone up, focused brows), editing (leaning in), celebrating (open mouth, arms up — the emotional payoff pose).
3. Each pose passes the silhouette test and the "what is this character feeling?" test — name the feeling in the report.
4. Full section-6 critique loop per pose.

**Gate (human):** contact sheet of all poses over the room bg. Human approves before any Unity work.

## Phase 3 — Wire in (unity-implementer)

1. Replace old character sprites (same paths/names → prefab/UXML refs should hold; verify each screen).
2. Activate the idle-pose cycle (IdleB/IdleC are already wired but unused — known gap #1 from PLAN-first-playable): slow crossfade or frame-swap every 2–4 s with slight randomization.
3. Verify contrast in-game: grayscale screenshot of home screen — character separates from wall.
4. Wall shadow blob behind character: remove if it comes from the old sprite; if it's baked into the room render, log it for a future room touch-up (do NOT redo the room in this plan).

**Gate:** home + creating + celebrate screens screenshot review; 79/79 tests still green; console clean; no Game.Core changes.

## Out of scope

Room/environment changes, new topics/icons, animation systems beyond the simple idle cycle, rigging.