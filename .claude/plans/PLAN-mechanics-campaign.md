# PLAN: Mechanics Campaign — From Demo to Game

**Executor:** Orchestrator. This is a CAMPAIGN: six stages, each a self-contained mini-plan (spec → build → art → gate) executed IN ORDER. The project must be shippable-green at every stage boundary — the campaign can park indefinitely between stages. Update STATUS.md per stage, not just per campaign.

Standing rules for every stage: architect specs anything with formulas/data shapes BEFORE implementation, with worked examples; implementer briefs name required skills and reports what was applied; all new content is ScriptableObject-driven (adding an item/event/milestone = new asset, zero code); sim logic stays in `Game.Core` with tests; sprite-artist follows the art bible + pixel technical contract (style master + character master + current game screenshot as references, alpha verified, critique loops).

---

## Stage 0 — Save/Load

Execute the existing `.claude/plans/PLAN-save-load.md` as written (no human gates; mechanical gates only). Everything after this stage assumes persistence exists.

## Stage 1 — Title Screen

*Why now: "Continue / New Game" needs saves (Stage 0), and it's the game's face — cheap, high-satisfaction.*

1. **Human input first (blocking, ask before generating):** the game's actual name. "Influencer Tycoon" is a placeholder — the wordmark bakes the name in, so decide now. Orchestrator asks and waits.
2. sprite-artist: title key art — the character in a hero pose in front of a stylized room vignette, portrait composition with clear space for wordmark and buttons. 2–3 candidates.
3. Wordmark, two routes generated for comparison: (a) sprite-artist pixel logotype of the name (the ONE sanctioned exception to the no-text-in-assets rule — must be perfectly legible at 60% screen width, else auto-fail), (b) pixel-font-rendered title with generated decorative frame/ornaments. Human picks at the gate.
4. implementer: Boot flow becomes Title screen → Continue (if save exists) / New Game (confirm-overwrite if save exists) / a small settings stub (sound toggle placeholder, version label). Skills: `ui-toolkit-modern`, `juice-game-feel` (title idle motion: character blink loop, subtle parallax or shimmer).

**Gate (human):** key art + wordmark choice, then implemented title screen screenshot.

## Stage 2 — Money & Gear (the tycoon spine)

1. Architect spec: income formula (likes → cash per post, follower-scaled with diminishing returns), starting balance, and a **gear catalog**: 4 gear lines (phone, PC/editing, ring light, mic), 2 tiers above stock each; every tier = cost + which score it boosts (raises cap or adds bonus — architect decides and justifies) + its room prop sprite. Economy worked examples REQUIRED: a table of "posts needed to afford each tier" at 3 follower levels — pacing must show meaningful choices by post ~5 and no dead grinding walls. **Gate (human): approve the economy table before any code.**
2. implementer: `Game.Core` economy + tests from worked examples; `GearSO` catalog assets; save schema migration (v1→v2: cash + owned gear — the Stage 0 migration pipeline earns its keep here).
3. sprite-artist: gear shop icons + room prop sprites per tier (upgraded desk PC, better ring light, mic on desk…) — each tier visibly cooler in the room. Composite mockups per tier combo.
4. implementer: cash in top bar, shop screen (gear lines, tiers, prices, owned state), room prop swapping driven by owned gear, purchase juice. Skills: `scriptableobject-architecture`, `mvvm-binding-system`, `object-pooling-system`, `juice-game-feel`, `asset-import-pipeline`.

**Gate:** buy flow works end-to-end, room visibly upgrades, saves survive restart with gear intact, tests green. Human: screenshot review of room at stock vs maxed gear.

## Stage 3 — Trends

1. Architect spec: trend cycle (one trending topic at a time, rotates every N in-game days, weighted-random with no immediate repeats), on-trend reach multiplier, interaction with Freshness (riding the same trend repeatedly still tanks Freshness — the tension is the point), and how trends surface pre-choice (visible in topic picker). Worked examples: on-trend vs off-trend outcomes at fixed scores/followers.
2. implementer: `Game.Core` trend service + tests; `TrendConfigSO`; topic picker shows the trending badge; post results attribute the trend bonus visibly ("🔥 trend bonus" line in the live view — pixel flame icon from sprite-artist, one small asset).

**Gate:** mechanical + one human sanity pass: does choosing topics now feel like a decision? (Orchestrator includes a written play-narrative of 6 posts demonstrating the tension.)

## Stage 4 — Energy & Day Cycle

1. Architect spec: energy pool, cost per post, passive regen vs sleep (sleeping = fast restore + triggers the sleep animation on the bed), night window on the existing clock, and **offline catch-up v1**: on app resume, advance curves and regen energy up to the existing 64-tick cap — spec what the "welcome back" summary shows. No new art needed (sleeping animation exists).
2. implementer: `Game.Core` energy + offline catch-up + tests (catch-up determinism!); energy bar in HUD (pixel pips, consistent with score pips); sleep interaction (tap bed / auto at empty energy → character walks to bed, sleeps, time accelerates, wake summary); save schema v2→v3 (energy + last-seen timestamp). Skills: `state-machine-architect`, `save-load-serialization`, `juice-game-feel`.

**Gate:** post-spam is now paced; close app mid-curve, reopen → correct catch-up + summary; tests green including catch-up determinism.

## Stage 5 — Events & Comments

1. Architect spec: lightweight event system — after posts / on day change, weighted-random events fire from an `EventSO` pool: a comment to reply to (2–3 reply choices → small follower/loyalty/energy effects), a collab offer (accept/decline), a mini viral moment, a hater comment (respond/ignore). Spec the effect vocabulary (what events are ALLOWED to modify — keep it small: followers ±, energy ±, next-post modifier) and pacing caps (max 1 event per post, skippable).
2. Content: orchestrator drafts the v1 event pack (12–16 events) as SO data with all reply texts — tone: cozy, funny, kind; no real brands/people. **Gate (human): read and approve the event pack text before implementation** — this is the game's voice.
3. implementer: event system + tests (deterministic given seed), event card UI (pixel kit panel + portrait-side layout), effects applied and visible. Skills: `scriptableobject-architecture`, `event-bus-system`, `mvvm-binding-system`.

**Gate:** events fire at spec'd pacing, choices matter visibly, save-safe, tests green.

## Stage 6 — Milestones

1. Architect spec: follower thresholds (1K → 10K → 100K → 1M), each granting: a title (shown in top bar by the handle), a room decor item (sprite-artist: one small decor sprite per milestone — gold play-button-style plaques on the wall, plant upgrades…), and a one-time cash bonus. Celebration moment spec (confetti + character celebrate animation + card).
2. implementer + sprite-artist per spec. Skills: `scriptableobject-architecture`, `juice-game-feel`, `tech-tree-research` (consult for unlock-chain structure).
3. **Deferred explicitly:** the second social platform (original vision) — big enough for its own future plan; note in STATUS.md as the next horizon after this campaign.

**Gate:** hit 1K in a test save → full celebration fires, plaque on wall, title in bar; tests green.

## Campaign acceptance

- [ ] A new player's first 30 minutes: title screen → create → earn → buy gear → see room improve → ride a trend → manage energy → answer a comment → hit 1K milestone. Orchestrator writes this play-through narrative with screenshots as the final report.
- [ ] Every stage's content is SO-driven (verified by adding one test item of each kind with zero code).
- [ ] Full test suite green; save migrations v1→v2→v3 all covered; STATUS.md complete.

## Out of scope (campaign-wide)

IAP/monetization (characters-as-data prep is NOT in this campaign — separate plan), second platform, sound, notifications, cloud saves, localization, staff/hiring mechanics.
