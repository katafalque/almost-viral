# PLAN: Economy & Pacing v2 — Money Makes Content, Time Just Passes

**Executor:** Orchestrator. Specialists: architect (specs first — this is a core-loop redesign), implementer, sprite-artist (nav icons + small UI assets via forge). Replaces the energy system with a money-driven creation economy, removes sleeping as a mechanic (keeps it as ambience), and fixes the bottom-nav icon mismatch.

## Design intent (include in every architect brief)

The early game must feel like being a broke, scrappy creator: funny, a little desperate, full of small money decisions. Energy failed because it gated action without offering choices; money gates WITH choices. Time should pass as a consequence of doing things, not as a resource the player manages. Nothing may ever softlock: there is ALWAYS a free path to creating something.

## Phase 1 — Architect spec suite

**Spec A — Creation costs money.** Every content production has a cost determined by choices in the existing 3-stage creation flow:
- Format base costs (a phone vlog is cheap/free; a produced tutorial costs real money) + a **production budget choice** in the Production stage: Scrappy / Standard / Premium — budget adds effort points and category bonuses (money literally buys production quality, stacking with gear).
- Guardrail: the cheapest path (scrappy phone content) costs $0 forever — the anti-softlock floor. Its ceiling is low, but it always exists.
- Worked examples: cost/return tables at 3 follower levels; show that early posts roughly break even at Scrappy, and that Premium is a meaningful gamble (spend $80 for a shot at a much bigger post).

**Spec B — Early-game income & pressure (the fun).**
- **Side hustles:** 2–3 tappable actions that trade in-game hours for small cash (café shift, dog walking, selling old stuff) — with rotating funny flavor lines (drafted in Phase 3). They're the early-game bridge: fund your first real productions by grinding hours you'd rather spend creating. They fade in usefulness as sponsorship income grows.
- **Recurring bills:** a gentle weekly cost (rent/internet — "creator life isn't free"). Miss it → NO game over: a funny consequence week instead (eating instant noodles, mood-flavored comments, small score malus) and the bill rolls over once. Guardrail: bills never exceed what side hustles alone can cover; pressure, not punishment.
- Worked example REQUIRED: a full 7-day "day 1 broke → first real production" narrative with every transaction, showing at least two genuine dilemmas (e.g. pay rent vs fund a Premium post before a trend expires).

**Spec C — Time without sleep.**
- Remove energy entirely; remove sleep as a player action/gate. Time advances from actions: creation stages cost hours (exists), side hustles cost hours, publishing/etc. Day rolls over naturally at midnight → a compact **day-summary toast** (earnings, spend, follower delta, curve progress) so days feel like chapters.
- Ambient life keeps the art: the character still *visibly* sleeps at game-night when idle (pure ambience, zero mechanics — the sleeping animation and bed interaction survive as flavor), and the room gets a day/night ambient tint pass (warm day, dim cozy night) so time is FELT on screen.
- Retune: with no energy cap, what limits post spam? Answer: money (production costs) + the existing daily-quality rhythm from content-depth (burnout quality penalty stays). Verify the combination actually paces a play session; worked timeline of an active hour.

**Spec D — Save migration.** Energy removed from GameState (+1 schema version), bills/hustle state added; migration mapping for existing saves (banked energy converts to a small one-time cash gift with a funny toast — "sold your energy drinks").

**Gate (self-review, overnight):** orchestrator judges the economy tables + 7-day narrative strictly: every guardrail honored ($0 floor, bills coverable by hustles alone, no softlock), at least TWO genuine player dilemmas present in the narrative, numbers coherent across tables. One revision cycle on fail. Park the full spec + narrative + verdict in `.claude/plans/review/` — the human reads it in the morning and may still reject; that risk is accepted.

## Phase 2 — Core implementation (implementer)

Tests-first from worked examples: cost engine, budget tier effects, hustle actions, bill cycle + consequence week, day rollover/summary, energy removal, migration. Full suite green (609 + new), determinism preserved.

## Phase 3 — Flavor content (orchestrator drafts, HUMAN gate)

Side-hustle flavor lines (8–10 per hustle, rotating), bill/noodle-week event texts, day-summary copy, migration toast. Tone: cozy-funny, self-aware creator humor, no real brands. **Overnight self-review:** judge tone against the existing approved events pack (cozy-funny, self-aware, no real brands, no mean-spirited humor); park the pack for morning reading. Flag any line you were unsure about rather than silently including it.

## Phase 4 — UI & art (implementer + sprite-artist via forge)

1. Remove energy pips everywhere; the freed bottom-left dock hosts the **wallet-delta chip** (today's net: "+$34" green / "-$120" red) — money is now the resource, so it gets the glanceable slot.
2. Creation flow: budget tier selector in the Production stage (three pixel buttons with cost + what it buys), running cost total visible through all 3 stages, publish button shows final spend.
3. Side hustle access: small board/phone-app style entry on Home (tap the phone tripod or a corkboard prop — implementer proposes); hustle picker with flavor line + hours + pay.
4. Day summary toast card; ambient day/night tint on the room (subtle, palette-preserving).
5. **Bottom nav icon redo (sprite-artist, forge):** current icons don't match the shipped banner/room style — regenerate all 5 (home, feed, center +, shop, profile) + active/inactive states in the same pixel language, palette, and frame weight as the new top banner; composite-over-screenshot review before wiring. Bill/hustle icons in the same batch.
6. Shop gains a "Bills" line item view (next due, history) — one screen, minimal.

**Gate (self-review):** icon sheet composited over the current screenshot, judged against the banner's palette/frame weight per the art bible checklist — park the composite for morning review. Then full flow evidence: create-with-budget, hustle, bill week, day summary, both aspect ratios, tests green.

## Phase 5 — Acceptance

- [ ] Energy is gone from code, save, and UI; old saves migrate with the gift toast.
- [ ] A new player's first 7 days match the spec narrative's shape: scrappy start, hustle bridge, first funded production, first bill scare — verified by a scripted playthrough with screenshots.
- [ ] $0 path to content creation exists at all times (softlock test at $0 balance with bill overdue).
- [ ] Days feel like chapters: rollover summary fires, ambient tint shifts, character sleeps ambiently at night.
- [ ] Bottom nav matches the banner style; no visual seam between HUD elements.
- [ ] Full suite green; STATUS.md updated with the new economy's tuning values for future balance passes.

## Out of scope

IAP/premium currency, second platform, sound, staff/hiring, difficulty modes, localization of flavor text.