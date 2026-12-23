# PLAN: First Playable — Content Loop v0

**Executor:** Orchestrator (main session). Delegate per phase; enforce every gate. Log to `.claude/plans/STATUS.md`.

## Vision (read first, include in every delegation brief)

Influencer Tycoon first playable, **2D portrait** presentation. The player watches their influencer character create a piece of content, previews its quality scores, posts it, and watches likes roll in over a **14 in-game-day** window with growth that starts fast and slows down. Followers accumulate across posts. That's the whole first playable — no money, no upgrades, no monetization, no multiple platforms yet.

Player-facing loop:
1. Home screen: character in their room (2D art), **follower count always visible**.
2. Tap "Create Content" → pick a **topic** (3 at launch: e.g. Gaming, Cooking, Fitness — data-driven, more later).
3. Character plays a short "creating" moment (2D pose swap / simple animation, seconds not minutes).
4. **Score preview card** before posting: `Creativity 7/10 · Freshness 9/10 · Visuals 6/10` — player sees this and then posts (no reroll in v0).
5. Post → likes tick up live; a 14-day timeline advances in accelerated time (target: full curve watchable in ~60–90 real seconds, with the player able to start the next post before the old curve finishes).
6. Followers increase as a function of the post's performance. Repeat.

Art comes from **Blender, rendered to 2D sprites** (orthographic renders, transparent PNGs) — NOT FBX exports. This overrides the blender-artist's default export contract for this plan; the render contract is in Phase 3.

## Constraints

- All sim logic in `Game.Core` (pure C#, deterministic, injected seed) with EditMode tests. Data as ScriptableObjects in `Game.Data`. UI in `Game.Presentation`.
- Topics must be pure data: adding topic #4 later = one new SO asset, zero code changes.
- Relevant skills for the implementer: `scriptableobject-architecture`, `event-bus-system`, `state-machine-architect`, `automated-unit-testing`, `ui-toolkit-modern`, `mvvm-binding-system`, `responsive-ui-design`, `juice-game-feel`, `object-pooling-system` (like popups), `asset-import-pipeline` (sprite import settings).
- No save/load in v0 (session-only state is fine); design `GameState` so saves bolt on later.

---

## Phase 1 — Spec (unity-game-architect)

Architect produces the first-playable spec covering:

1. **Data model.** `TopicSO` (id, display name, icon ref, base audience size, affinity weights), `ContentPiece` runtime model (topic, scores, timestamps, like history), `GameState` (followers, post history, clock).
2. **Score generation.** How Creativity / Freshness / Visuals (each 1–10) are generated in v0 with no player skill sliders yet. Required behaviors:
   - **Freshness** drops when the player repeats the same topic back-to-back and recovers when they rotate topics (this is the v0 strategy layer).
   - Creativity/Visuals: seeded randomness around a character baseline — some variance so posts feel different, no nonsense (define distribution).
3. **Like curve.** Daily likes over 14 days per post: front-loaded growth that decays — day 1–2 spike, long tail, near-zero by day 14. Total likes driven by score triple + follower count + topic audience + RNG factor. Must include **at least 4 worked examples** (e.g. 100 followers with 9/9/9 vs 4/4/4; 10k followers same scores) with full 14-day expected arrays, so the implementer writes tests before code.
4. **Follower conversion.** Likes → new followers formula, with diminishing returns as follower count grows (no runaway exponential in the first hour of play). Worked examples required.
5. **Game clock.** Accelerated time service: real-seconds-per-game-day, pause, and how overlapping posts age simultaneously.
6. **Screen flow + view models.** Home → topic pick → creating → score preview → post → live feed; which values each screen binds to (MVVM), and the event list (`PostPublished`, `LikesTicked`, `FollowersChanged`, `DayAdvanced`).
7. **Asset request list** for blender-artist (feeds Phase 3): every render, its purpose, and target resolution.

**Gate:** spec exists with all worked examples numeric and complete; human approves the like-curve feel targets (show the human the example curves as numbers) before Phase 2.

## Phase 2 — Simulation core (unity-implementer)

1. Implement `Game.Core` sim from the spec: score generation, like curve, follower conversion, game clock — tests first, from the spec's worked examples.
2. Implement `Game.Data` SOs and author the 3 launch topic assets under `Assets/_Game/Data/Topics/`.
3. No UI in this phase.

**Gate:** all EditMode tests green (report count), console clean, `Game.Core` still references no UnityEngine, determinism verified (same seed → same 14-day array).

## Phase 3 — 2D art (blender-artist) — MAY run parallel to Phase 2

**Render contract for this plan (overrides FBX contract):** orthographic camera, transparent background PNG, consistent light rig across all renders so sprites match, 2x resolution of target display size, exported to `Assets/_Game/Art/Sprites/`, named `spr_<subject>_<state>.png`.

Deliverables:
1. `spr_character_idle` — influencer at rest in room, 2–3 frame variants for a subtle idle loop. Portrait-frame friendly (character reads at ~1/3 screen height). ~1024px tall @2x.
2. `spr_character_creating` — 2–3 poses: filming / editing / celebrating small win.
3. `spr_room_bg` — vertical room background, 1290×2796 native (fills modern iPhone portrait), safe margins top (status/followers bar) and bottom (action button).
4. Topic icons ×3 (gaming / cooking / fitness) — simple, readable at 128px.
5. Keep the low-poly palette style; render style must look cohesive as 2D (flat shading, minimal AA halos on transparency).

**Gate:** all PNGs delivered at spec'd sizes with clean alpha; a contact-sheet check that character and background read together; human approves the look before Phase 4 wires them in.

## Phase 4 — UI & presentation (unity-implementer)

1. Import sprites with correct settings (Sprite 2D, ASTC, no mipmaps for UI, pixels-per-unit consistent).
2. Build the screen flow from the spec in UI Toolkit + MVVM: home (character, room, follower count top bar), topic picker, creating moment, score preview card (`Creativity n/10` rows), live post view with ticking like counter and day indicator (Day 3/14).
3. Juice minimums: animated number ticks (lerped, K/M formatted), like popup bursts (pooled), score card reveal animation. Portrait-only layout verified against tall (19.5:9) and iPad aspect.
4. Wire to `Game.Core` via the spec's events. Presentation reads sim state; sim never references UI.

**Gate:** full loop playable in the editor Game view at portrait resolution: create → preview scores → post → watch 14-day curve → followers rise → create again with a second post's curve overlapping the first. Console clean.

## Phase 5 — Feel pass & acceptance

1. Tune real-seconds-per-game-day so a curve is satisfying to watch (~60–90s full, front-loaded so the first 10 seconds are the most active).
2. Verify freshness strategy is perceivable: posting Gaming 3× in a row visibly tanks the freshness score vs rotating topics.
3. Run the acceptance script below; record results in STATUS.md; produce final report with a build-on-device checklist as "manual steps for the human."

**Acceptance script (all must pass):**
- [ ] Follower count visible at all times on every screen.
- [ ] 3 topics selectable; adding a 4th topic SO in the editor makes it appear with zero code changes (actually test this).
- [ ] Score preview shows three 1–10 scores before posting, and they correlate with outcomes (9/9/9 post outperforms 4/4/4 at same follower count).
- [ ] Likes visibly slow down over the 14-day window; day 14 gain ≈ near zero.
- [ ] Same seed reproduces identical outcomes in tests.
- [ ] 60fps in Game view; no per-frame GC allocs from counters/popups (profiler spot check).

## Out of scope (do not build, even if tempting)

Money/sponsorships, upgrades/gear, multiple platforms, save/load, sound, tutorials, notifications, reroll/boost mechanics, character customization.
