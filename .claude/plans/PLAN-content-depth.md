# PLAN: Content Depth — Creation, Specialization, Identity

**Executor:** Orchestrator, UNATTENDED run (human asleep): every gate is orchestrator self-review — strict written pass/fail against this plan's requirements, one revision cycle on fail, all specs/mockups/verdicts parked in `.claude/plans/review/`, conservative option + logged question on anything ambiguous. Never block. Park cleanly at a phase boundary on repeated failure or quota exhaustion.

**Phase -1 (mandatory):** read STATUS.md fully and reconcile: this plan builds on whatever mechanics-campaign stages are complete (economy/gear, trends, energy/day-night, events, milestones). Where this plan touches an unfinished stage's territory, spec around what EXISTS, log the gap.

## The nine requirements (verbatim intent — the acceptance checklist)

R1. Player-chosen username: replaces `@creator` in the top bar.
R2. Content pacing: creating content becomes a scarcer, weightier act tied to the day/night cycle (~1 per day feel).
R3. Creation becomes a Game Dev Tycoon-style PROCESS (multi-step, player decisions, effort allocation) — not "pick topic, get random stats."
R4. Many more topics.
R5. Specialization: repeatedly creating in random/varied topics reduces "hype" chance; sticking to a topic builds experience → better content in it.
R6. Switching specialization is possible but carries real challenges.
R7. Visible mastery marker: "you are now good at this topic."
R8. Owned gear/props boost the creator's stats, feeding content power.
R9. More score categories beyond Creativity/Freshness/Visuals.

## Phase 1 — Architect spec suite (unity-game-architect)

Six specs, produced in order (each ≤2 pages, worked examples mandatory). Design guardrails below are constraints, not suggestions — the architect designs WITHIN them; deviations require a logged justification.

**Spec A — Identity (R1).** Username: set during first-run/new-game flow (after title screen), 3–15 chars, letters/digits/underscore/dot, live `@` preview, editable later in Profile (free, but max once per N in-game days to keep it meaningful). Ships with a basic blocklist filter (slurs/profanity substrings; conservative list authored in the spec) — filter failures show a friendly "try another" message. Stored in GameState (save migration). Default remains `creator` if player skips.

**Spec B — Pacing & the creation day (R2).** Reconcile with the existing energy/day-night system: creating a post consumes the day's core energy — effectively ONE full-quality post per day; a second same-day post (if energy allows) suffers a steep quality penalty ("burnout content"). The creation process itself takes in-game hours (visible on the clock). Spec must show the resulting rhythm: wake → prep/create (most of the day) → publish → evening results start → sleep → wake to numbers. Worked example: a full 3-day play narrative with timestamps. Retune curve-watching speed if needed so the rhythm feels active, not idle.

**Spec C — The creation process (R3) — the centerpiece.** Game Dev Tycoon translated to content creation. Structure (guardrail): 3 stages, each a short timed phase with allocation decisions:
 1. **Concept** — pick topic + a FORMAT (e.g. tutorial / vlog / challenge / review / story — formats are SOs, ~5 at launch) + optionally react to the current trend. Topic×format affinity matrix (some pairs shine, data-driven).
 2. **Production** — allocate limited effort points across production sliders (guardrail: exactly the score categories from Spec D — sliders ARE the categories). Points budget = base + gear bonuses (R8) + specialization bonus (R5). Allocation happens while the character plays the creating animations.
 3. **Polish** — one choice from 2–3 drawn "opportunity cards" (e.g. "trending sound available: +Trend synergy, -Authenticity"), adding a light roguelike decision.
 Final scores = f(allocation, topic mastery, gear, format affinity, small RNG) — the player now EARNS scores; randomness seasons rather than decides. Worked examples: 4 full creations with all inputs → scores → outcome, including one showing skill expression (good allocation beats bad at equal stats).

**Spec D — Score categories (R9).** Expand 3 → 5 (guardrail: exactly 5; more won't fit the pip UI or the player's head): keep **Creativity, Freshness, Visuals**; add **Production** (technical quality — gear-driven) and **Engagement** (hook/audience connection — format+mastery-driven). Each category: what drives it, what it does downstream (all five feed reach/likes with per-format weights — a tutorial leans Production, a challenge leans Engagement). Rebalance the like-curve formula for 5 inputs; regression-worked examples proving old saves' feel is preserved (a 9/9/9-equivalent still outperforms).

**Spec E — Topics, specialization, mastery (R4–R7).** 
 - Topics: expand to 12 at launch (guardrail: 12; list them — e.g. gaming, cooking, fitness, fashion, tech, music, travel, art, comedy, study, pets, ASMR/cozy — architect finalizes). Pure data; icons in Phase 3.
 - Per-topic **Mastery XP**: earned on publish (more for higher scores), 4 tiers — Newbie → Familiar → Skilled → Expert (guardrail: 4 tiers, named in spec). Tier grants: bonus effort points and hype-chance bonus in that topic.
 - **Hype** formalized: a post can go HYPED (multiplied reach + special presentation) with chance = f(scores, trend match, topic mastery, RNG). Off-specialty dabbling: low mastery = low hype chance (R5's stick — the carrot is mastery's bonuses).
 - **Specialization** = the topic where the player has highest tier; shown as a badge on the profile and next to the topic in pickers (R7 marker). No hard lock — specialization is EARNED standing, not a menu choice.
 - **Switching (R6):** organic (grind a new topic from Newbie while your audience expects the old one) + an "audience expectation" mechanic: publishing far from your specialization mildly disappoints loyal followers (small follower churn on off-spec posts once Expert — spec the numbers gently; challenge, not punishment). One assist: a once-per-N-days "Pivot Announcement" action that softens churn during a declared transition.
**Spec F — Gear → stats pipeline (R8).** Rework gear effects to grant **effort points and per-category caps/bonuses** (ring light → Visuals, mic → Production, PC → editing speed = shorter production phase, etc.), replacing/absorbing whatever Stage 2 shipped. Migration mapping for existing owned gear. Table: full gear grid → effort budget at stock vs maxed.

**Self-review gate:** every R1–R9 mapped to spec sections with worked examples present and numerically coherent; the 3-day narrative demonstrates the intended feel; 5-category regression preserves outcome sanity. One revision cycle max, then park with the verdict if still failing.

## Phase 2 — Core implementation (unity-implementer)

Tests-first from all worked examples. Sim additions in `Game.Core`: creation session model (stages, budgets, allocation), mastery/XP service, hype roll, 5-category scoring, audience-expectation churn, username in GameState. Save migration (+1 version: username, mastery map, gear remap). Determinism throughout. Skills: `scriptableobject-architecture`, `state-machine-architect`, `event-bus-system`, `save-load-serialization`, `automated-unit-testing`.
**Gate:** full suite green (old + new), migration test from a current-format save, console clean.

## Phase 3 — Content & art (sprite-artist + orchestrator authoring)

1. Orchestrator authors SO data per specs: 12 topics, 5 formats, affinity matrix, opportunity cards (10–14), mastery tier definitions, gear remap.
2. sprite-artist: 9 new topic icons (matching the existing 3), 4 mastery tier badges (small, readable at 32px, escalating flair), HYPED post flair (burst frame + badge), format icons (5), opportunity-card frame. Standard refs/critique/alpha rules.
**Gate (self-review):** icon/badge sheet composited over game screenshot; data files load clean in editor.

## Phase 4 — UI & flow (unity-implementer)

1. First-run username screen (after title, before room) + Profile edit per Spec A.
2. Creation flow rebuilt as the 3-stage process: topic/format picker (grid now — 12 topics with mastery badges + trend flag), production allocation screen (5 sliders/pips + live budget), polish card choice, then publish → existing live view. Character animations mapped to stages (thinking = concept, selfie/creating = production).
3. Mastery visibility: badges in picker + profile specialization display + tier-up celebration moment (toast + character celebrate).
4. HYPED presentation on the live view + feed. Audience-expectation surfaced honestly (a gentle warning icon when picking far-off-spec topics at Expert).
Skills: `ui-toolkit-modern`, `mvvm-binding-system`, `responsive-ui-design`, `juice-game-feel`, `object-pooling-system`.
**Gate:** full new-game→username→create(3-stage)→publish→hype-or-not→mastery-up loop playable; screenshots per screen both aspects; tests green.

## Phase 5 — Acceptance (self-review, evidence parked for the human)

- [ ] R1–R9 each demonstrably present (map to screenshots/tests in the report).
- [ ] Play narrative: 5 in-game days written out — shows daily rhythm, skill expression, a hype hit, mastery tier-up, and the off-spec churn moment.
- [ ] Old save migrates: username defaults, gear remapped, no data loss.
- [ ] A bad allocation player and a good one get visibly different outcomes at equal stats (test-proven).
- [ ] All tests green; STATUS.md updated; before/after creation-flow screenshots parked.

## Out of scope

Multiple characters/IAP, second platform, sound, cloud, localization, staff, seasonal trends, topic count beyond 12, category count beyond 5.
