# PLAN: Pixel UI — Skin the Interface to Match the World

**Executor:** Orchestrator. Specialists: sprite-artist (pixel UI kit generation), unity-implementer (apply). This plan REPLACES the old PLAN-ui-redesign.md (clay-era Instagram-minimal skin — archive that file to `.claude/plans/_retired/`). The Instagram-like STRUCTURE survives (top bar, feed of post cards, primary CTA, score card); only the visual skin changes to pixel art.

## Style authority

References attached to every generation: `pixel_style_master.png` + the approved character master + a current full-screen game screenshot (human has saved it as `.claude/art-bible/refs/game_current.jpeg` — the UI kit must share the room's exact palette family and pixel density).

**Text rule (absolute):** no readable text baked into any generated asset. Panels and buttons generate EMPTY. All labels/numbers render as UI Toolkit text in a pixel font. Any generated asset containing legible text fails review automatically.

## Phase 0 — Preflight

Codex Route A live; refs present (style master, character master, `game_current.jpeg`); **pixel font decision**: human downloads a licensed pixel font before Phase 2 — recommended: monogram (CC0, no strings) or m5x7 (free) — drop the .ttf in `Assets/_Game/UI/Fonts/`. Log which font in STATUS.md.

## Phase 1 — Pixel UI kit (sprite-artist)

Generate the kit as individual transparent assets on the shared grid (NOT one big sheet — each piece is a file the implementer can 9-slice):
1. **Panel/card frame** — the post-card and score-card body: pixel border frame with subtle corner detail, flat fill, built for 9-slice stretching (uniform edges, decorated corners).
2. **Top bar strip** — slim, matches room palette, with a small avatar frame slot.
3. **Buttons** — primary CTA (pill-ish pixel button) in default + pressed states (pressed = 1–2px shifted/darkened, classic pixel affordance); secondary/ghost button pair.
4. **Icons @ shared density** — heart outline + filled, share, plus, profile, calendar/day chip, and the three topic icons redrawn pixel (gaming/cooking/fitness).
5. **Score bar element** — small segment/pip unit for the 1–10 scores (unit repeats to fill), plus the "Overdone" chip frame (empty — text renders live).
6. **Micro-effects** — pixel heart burst frames (3) for the like popup, replacing the old smooth burst.
Critique loop per asset; every asset composited over the game screenshot and viewed — kit must look native to the room. Alpha verified.

**Gate (human):** kit contact sheet composited over the current game screenshot. This sets the UI language — pick/revise before any Unity work.

## Phase 2 — Apply in Unity (unity-implementer)

Required skills (name in brief; reports state what was applied): `ui-toolkit-modern`, `asset-import-pipeline`, `responsive-ui-design`, `juice-game-feel`, `object-pooling-system`.
1. Import kit with pixel settings (Point filter, no compression, no mipmaps, correct PPU); set up 9-slice borders on panels/buttons; Sprite Atlas.
2. Import the pixel font as a UI Toolkit font asset; define pixel-appropriate type scale (few sizes, integer multiples — no fractional scaling that blurs).
3. Restyle the base USS: swap the clay-era tokens for pixel kit sprites + font; layout structure, MVVM bindings, and screen flow remain UNTOUCHED — this is a reskin, not a rebuild.
4. Replace the smooth like-burst with the pixel heart frames (pooled, frame-swap animation); button pressed-states wired.
5. Screens in scope: home (top bar, feed cards, CTA), topic picker, score preview (pip bars + chip), live post view. Verify at 1290×2796 and 4:3 portrait; tap targets still ≥44pt.

**Gate:** side-by-side per screen (before/after), full flow playable, all tests green, console clean, no Game.Core or view-model changes.

## Phase 3 — Acceptance

- [ ] No screen element reads as "web page" — every visible surface is pixel-native (kit sprite or pixel font).
- [ ] One pixel density across world + UI; no blurry scaled text anywhere.
- [ ] All generated assets are text-free; all live text renders in the pixel font.
- [ ] Like burst, pressed states, and score pips animate in pixel style.
- [ ] Feed card legibility over the room: contrast re-checked (the old low-contrast bug must not return with the new skin).
- Archive replaced UI sprites to `_retired/`; STATUS.md updated; report with full-screen before/after.

## Out of scope

Layout/flow changes, new screens, UI sounds, the pencil-ui-designer (its layout thinking is already embodied in the current structure; pen.dev's vector aesthetic no longer matches the art direction — note in STATUS.md that the agent is dormant, not deleted).