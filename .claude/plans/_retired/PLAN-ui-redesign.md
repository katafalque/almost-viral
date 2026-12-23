# PLAN: UI Redesign — Minimalist Social

**Executor:** Orchestrator. New specialist joins: **pencil-ui-designer** (designs via pen.dev CLI). Design phases go to it; Unity phases to unity-implementer. The designer and implementer never run simultaneously on the same screen.

## Context

Replace the v0 game-menu-feeling UI with a minimalist Instagram-like presentation: the player should feel inside a clean social app. Sim (`Game.Core`) is untouched by this plan. Character/room sprites stay (approved art). Authority chain: ART-BIBLE.md for palette → pencil-ui-designer's style contract for UI rules → UI-TOKENS.md (produced in Phase 1) as the USS-level contract.

**Preflight (orchestrator):** confirm `pen status` reports authenticated (via a quick pencil-ui-designer delegation) BEFORE starting phases. If not, stop and ask the human to run `pen login`.

Required skills for implementer phases — name in every brief, reports state what was applied: `ui-toolkit-modern`, `mvvm-binding-system`, `responsive-ui-design`, `juice-game-feel`, `asset-import-pipeline` (icon import settings).

## Screens in scope (the full v0 flow, redesigned)

1. **Home** — room+character as the "profile header" backdrop, slim top bar (avatar circle, follower count as profile stat), feed of past post cards below, "Create Content" as the primary CTA (pill or floating +, bottom third).
2. **Topic picker** — clean sheet/modal, 3+ topic rows or cards, thin icons.
3. **Score preview card** — the pre-post moment: three labeled 1–10 scores (Creativity / Freshness / Visuals) with minimal bars or dots, Post button. Include the "Overdone" freshness chip state.
4. **Live post view** — Instagram-post-shaped card: content placeholder, heart + like count ticking, Day n/14 as a subtle chip, followers-gained line.
5. **Shared components** — post card (feed + live states), top bar, buttons (default/pressed/disabled), icon set (heart outline/filled, share, plus, profile, per-topic ×3).

## Phase 1 — Design system + Home (pencil-ui-designer)

1. Establish tokens: palette from art bible, spacing scale, radii, type scale → first `UI-TOKENS.md`.
2. Design shared components + the Home screen; full review loop; deliver exports + tokens + handoff notes.

**Gate (human):** human approves Home + component sheet. This sets the visual language — nothing else proceeds without it.

## Phase 2 — Remaining screens (pencil-ui-designer)

Topic picker, score preview, live post view — reusing Phase 1 components strictly (no new one-off styles without updating UI-TOKENS.md).

**Gate (human):** approve all screens as a set (consistency check side by side).

## Phase 3 — UI Toolkit implementation (unity-implementer)

1. Translate UI-TOKENS.md into a base USS (variables for colors/spacing/radii/type) — one source, all screens consume it.
2. Rebuild screens in UXML/USS to match the reference PNGs; import icon assets with correct settings; native USS drawing preferred over image slices wherever tokens allow.
3. Rewire existing MVVM bindings (view models unchanged — this is a skin, not a logic change). Keep the like-tick, popup-burst, and score-reveal juice, restyled to fit.
4. Side-by-side evidence per screen: reference PNG vs Game view screenshot at 1290×2796, plus 4:3 iPad portrait check.

**Gate:** all screens visually match references (orchestrator compares side-by-sides), full flow playable, 79+ tests green, console clean, no Game.Core/view-model changes.

## Phase 4 — Acceptance

- [ ] Every v0 screen replaced; no game-y chrome remains.
- [ ] One accent color + heart-red only; hairline dividers; typography hierarchy per tokens.
- [ ] Follower count visible on every screen (slim top bar).
- [ ] CTA reachable in thumb zone at both aspect ratios.
- [ ] Tap targets ≥ 44pt equivalent.
- [ ] Adding topic #4 still needs zero code AND zero design changes (topic rows are data-driven).
- Update STATUS.md; final report; suggested next: sound pass or offline catch-up.

## Out of scope

New features/stats, sim changes, character/room art changes, dark mode, localization, real Instagram trade dress (icons/logo lookalikes beyond generic conventions).