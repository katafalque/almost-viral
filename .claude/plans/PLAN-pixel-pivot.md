# PLAN: Pixel Art Pivot — Character, Animations, Room

**Executor:** Orchestrator. Specialists: sprite-artist (all generation, via Codex Route A), unity-implementer (import + wiring). This plan replaces the game's entire visual style with high-detail pixel art. Old clay/render assets are ARCHIVED to `Assets/_Game/Art/Sprites/_retired/` — never deleted (human may want to compare or revert).

## Style authority

The human-made reference sheet is the style law for this plan: **`.claude/art-bible/refs/pixel_style_master.png`** (human: save the ChatGPT-generated influencer sheet there before starting — preflight verifies it exists). Style traits to preserve in every generation: high-detail modern pixel art (not 8-bit chibi), ~4.5-heads proportions, expressive face with visible eyes/brows/lips, clean pixel clusters with deliberate anti-aliasing inside the sprite only, strong silhouette, fashion-forward influencer styling, soft contact shadow under feet.

Every sprite-artist generation prompt attaches reference images: the style master sheet ALWAYS, plus the approved character master and previous frame per the chaining recipe below. Transparent backgrounds mandatory, alpha verified per file (the style sheet's dark background must never appear in outputs).

**Art bible:** orchestrator drafts a v0.3 pixel addendum from this section (grid, palette rules, proportions, never-list: no mixed pixel densities, no blurry AA halos at sprite edges, no muddy palette) and the human approves it at Gate 1 together with the character master.

## Technical contract

- Generate at 1024px, snap to true pixel grid via nearest-neighbor downscale so the character stands ~192px tall; all assets share ONE pixel density. Review copies upscaled 4x nearest-neighbor.
- Chaining recipe (per animation frame): edit with TWO references — approved character master (identity authority) + previous frame (motion authority). Prompt changes ONLY the described motion; identity items named explicitly as unchanged (hair, outfit, face, palette). Looping animations: final frame prompt closes the motion back to frame 1.
- Per-animation verification: montage strip of all frames; check as motion AND per-frame identity vs master; regenerate drifters from master + predecessor. Non-blocking nohup+poll generation, serial, ~30s gaps.
- Naming: `spr_char_<anim>_<frame>.png` (e.g. `spr_char_walk_02.png`), props `spr_prop_<name>.png`, room `spr_room_bg.png`.

## Phase 0 — Preflight (orchestrator + sprite-artist)

Style master file exists; Codex Route A authenticated; test generation with the style sheet attached as reference comes back on-style with verified alpha; ImageMagick available. Halt if any fail.

## Phase 1 — Character master + turnaround (sprite-artist)

1. Generate our game's influencer character in the style master's aesthetic: full-body front idle stance. 3 candidate characters (distinct hair/outfit/vibe within style). Full critique loop each.
2. **Gate 1 (human):** pick the character (or one targeted revision round) + approve the art bible pixel addendum. Chosen front view becomes THE character master in `.claude/art-bible/refs/`.
3. From the master: turnaround set — side view and back view (chained edits). These become additional identity anchors for animations. Consistency montage: front/side/back are unmistakably the same character.

## Phase 2 — Animation sets (sprite-artist)

Via the chaining recipe, from the approved master + turnaround:

| Animation | Frames | Notes |
|---|---|---|
| idle | 3–4 loop | front view; breathing, subtle weight shift, blink on one frame |
| walk | 4 loop | side view (room traversal); optional 4-frame back-view walk if side reads poorly in the room |
| selfie | 3–4 | front/3-4 view; phone raise → pose → snap sparkle; maps to the "creating/filming" game state |
| thinking | 2–3 loop | hand to chin, gaze up, thought-dots optional as separate tiny sprite |
| sleeping | 2–3 loop | LYING pose on transparent bg (bed is a separate prop); slow breathing loop, "zzz" as separate tiny sprite |

Rules: character-only on transparency — no furniture baked into character frames; effect bits (sparkle, thought-dots, zzz) are separate small sprites so they can be reused and animated independently.

**Gate 2 (human):** one contact sheet per animation + all-animations identity sheet vs master. Approve or targeted revisions per animation.

## Phase 3 — Room + props (sprite-artist)

Same palette family and pixel density as the character (style sheet + character master attached as references):
1. `spr_room_bg` — vertical influencer room background (1290×2796 logical, on-grid): walls, window, floor — EMPTY of furniture.
2. Separate props, each transparent, each sized to the shared pixel density: bed (+ small foreground blanket-edge slice for the sleeping overlap), desk with PC, chair, ring light, shelf/plant decor set.
3. Composite mockup: room + props + character idle placed as they'll sit in-game, plus one with the character sleeping on the bed (blanket slice in front) and one sitting at the desk — proves the layering plan works visually.

**Gate 3 (human):** approve the composed room mockups.

## Phase 4 — Unity implementation (unity-implementer)

Required skills (name in brief; report states what was applied): `asset-import-pipeline`, `state-machine-architect`, `juice-game-feel`, `object-pooling-system`.
1. Archive ALL current art sprites to `_retired/`; import new assets with pixel-art settings: Point (no filter), compression None (or lossless), consistent Pixels Per Unit, no mipmaps; pack via Sprite Atlas.
2. Assemble/slice animations (frame lists per state; the montage strips can be packed as sheets or imported as individual frames — implementer picks the cleaner Unity workflow and documents it).
3. Scene layering: room bg → props → character → foreground slices (blanket). Character anchor points for desk-sitting and bed positions.
4. Ambient character state machine (presentation-only, zero Game.Core changes): idle at default spot; walk (side frames) between spots; selfie plays during the creating/filming flow; thinking plays on the topic-pick screen; sleeping on bed while the game clock is in a defined night window. Frame-swap animation at 8–12 fps (pixel art cadence), not crossfade (crossfade blurs pixels — retire the clay-era crossfade for character frames).
5. Effects sprites (sparkle/zzz/thought-dots) pooled and juiced.

**Gate:** every animation visible in-game in its correct state, full loop playable, screenshots per state, all tests green, console clean, Game.Core untouched.

## Phase 5 — Acceptance

- [ ] All five animations play in their states; loops don't pop at the wrap.
- [ ] One pixel density everywhere — no mixed-resolution sprites on screen.
- [ ] Character reads as the same person in every animation and against the room.
- [ ] Sit-on-chair and sleep-on-bed layering looks correct (character over prop, blanket slice over character).
- [ ] Old assets archived, not deleted; STATUS.md updated: art direction = pixel, style master recorded.
- Report: montage of in-game screenshots per state + suggested next plan (UI pixel restyle to match, via pencil-ui-designer for layout + sprite-artist for skin).

## Out of scope

UI restyle (next plan), new game mechanics, sound, additional characters, room upgrades/variants, walk pathfinding (fixed waypoints are fine).