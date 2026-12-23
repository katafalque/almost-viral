# CARD-PACK v1 — Opportunity cards for the Polish stage (PLAN-content-depth Phase 3)

**Authored by orchestrator 2026-08-24 (unattended run; content gate = self-review per plan header — human retains right to edit any card text/values later; all values are pure data).**

Schema per SPEC-content-creation §4.4. Rules honored: `CategoryDelta[Freshness] == 0` on every card (test C20); `ReachPercent ∈ [−50, +100]`; no follower/cash/energy effects (out of scope); deltas re-clamped 1..10 after application; every card's value is format-dependent (the roguelike decision); skip card always shown last, never in the pool.

The 5 launch cards from SPEC-content-creation §4.4 are already shipped (P2b): `card_trending_sound`, `card_reshoot`, `card_clickbait_thumb`, `card_pin_comment`, `card_ship_it` (skip). This pack adds **7** → total roster **12** (11 pool + skip), inside the plan's 10–14 band.

| Id | Title | BodyText | Triggers | ReqFormat | MinF | MaxF | ΔC | ΔF | ΔV | ΔP | ΔE | Reach% | Weight |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `card_golden_hour` | "Golden hour!" | "The light outside is perfect right now. Drop everything and shoot. +2 Visuals, −1 Production." | Always | — | 0 | 0 | 0 | 0 | **+2** | −1 | 0 | 0 | 1.0 |
| `card_collab_cameo` | "A friend drops by" | "A creator friend offers a quick cameo. Fun, but it derails the plan. +1 Creativity, +1 Engagement, −1 Production." | Always | — | **500** | 0 | **+1** | 0 | 0 | −1 | **+1** | 0 | 0.8 |
| `card_deep_cut` | "Go niche" | "You've covered this before — so go deeper than anyone else would. +2 Creativity, −1 Engagement, −10% reach." | **RequiresLowFreshness** | — | 0 | 0 | **+2** | 0 | 0 | 0 | −1 | **−10** | 0.9 |
| `card_total_rewrite` | "Scrap the script" | "It's not good enough. Start the writing over from zero. +2 Creativity, −1 Visuals, −1 Production." | **RequiresHighEffort** | — | 0 | 0 | **+2** | 0 | −1 | −1 | 0 | 0 | 0.8 |
| `card_stock_footage` | "Pad it out" | "Fill the gaps with slick stock footage. Polished, but it's not really *you*. +2 Production, −2 Creativity." | Always | — | 0 | 0 | **−2** | 0 | 0 | **+2** | 0 | 0 | 0.9 |
| `card_ride_the_wave` | "Name-drop the trend" | "Your topic isn't trending — but you can still reference what is. +1 Engagement, −1 Creativity, +10% reach." | **RequiresOffTrend** | — | 0 | 0 | −1 | 0 | 0 | 0 | **+1** | **+10** | 0.8 |
| `card_slow_zoom` | "Dramatic zooms" | "Slow zooms. Moody pauses. Cinema. +1 Visuals, +1 Engagement, −1 Production." | Always | **story** | 0 | 0 | 0 | 0 | **+1** | −1 | **+1** | 0 | 0.7 |

## Design notes (why each exists)

- **golden_hour** — the pure Visuals spike; a bargain in Challenge/Story (V 200‰), mediocre in Review (V 125‰).
- **collab_cameo** — first follower-gated card (unlocks at 500 — mid-game texture); the generalist's card, weak only where Production is king (Tutorial).
- **deep_cut** — the ONLY card that rewards an overdone topic (trigger F≤4): converts a Freshness problem into a Creativity play at a small reach cost. Shines in Review/Story (C 275‰).
- **total_rewrite** — exercises RequiresHighEffort (≥80% budget spent): the perfectionist's card, +2 into Review/Story's heaviest weight at the cost of two lighter ones.
- **stock_footage** — Tutorial's bargain (P 300‰ vs C 125‰: net +0.35 weighted) and a trap in Review (net −0.30 weighted). The clearest "know your format" teaching card.
- **ride_the_wave** — the off-trend consolation (trigger: topic NOT trending), mirroring `card_trending_sound`'s on-trend slot; keeps the Polish stage interesting on off-trend days.
- **slow_zoom** — first RequiredFormatId card (story only); exercises that code path in live data (test C19 covers it synthetically).

Roster balance check: pool cards by trigger — Always 6, trend-conditional 2 (one each way), effort 1, freshness 1, format 1, follower-gated 1 (overlaps Always). ΔC net across pool = +2−2−1+1+2+2−1 = **+3**; ΔE net = +2+2−1+1+1 = **+5**... per-card sums are small and every positive is paired with a cost or a condition; no card is a strict upgrade over shipping as-is (skip remains rational when the drawn pair fights your allocation).

## Instantiation

SO assets to be created by the Phase 3 data pass (implementer, mechanical): `Assets/_Game/Data/Cards/OpportunityCard_{GoldenHour,CollabCameo,DeepCut,TotalRewrite,StockFootage,RideTheWave,SlowZoom}.asset`, appended to `OpportunityCardCatalog.asset` after the launch five. Verification: catalog loads clean; `DataValidation`-class test asserting all 12 cards' F-delta = 0 and ReachPercent bounds (extend the existing card asset pin test); draw pool still functions with history exclusion (existing tests cover logic).
