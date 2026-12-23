# ACCEPTANCE — PLAN-economy-pacing-v2 ("Money Makes Content, Time Just Passes")

**Plan:** `.claude/plans/PLAN-economy-pacing-v2.md` · **Run:** unattended, 2026-08-26 · **Orchestrator:** main session
**Suite:** 609 → **662/662 green** · **Save schema:** v5 → **v6**
**Verdict: ✅ ACCEPTED — 5 of 6 items PASS, 1 PARTIAL (visual record incomplete; the underlying behaviour is proven).**

---

## 1. The acceptance checklist

| # | Item | Verdict | Basis |
|---|---|---|---|
| 1 | **Energy gone from code, save and UI; old saves migrate with the gift toast** | ✅ **PASS** *(after a fix — see §3)* | Orchestrator-verified: both a fresh v6 save and a **live-migrated** v6 save contain **zero occurrences of the substring `energy`**; all 8 new economy keys present in the fresh save. Production code retains only the 4 spec-mandated survivors. A **real** v5→v6 migration ran end to end: warning `energy-converted-to-cash:20` raised, toast text read live as exactly `"Sold your energy drinks. +$20"`. |
| 2 | **First 7 days match the narrative's shape, verified by scripted playthrough with screenshots** | ⚠️ **PARTIAL** | **Behaviour PROVEN** through the real `SimulationFacade`/`HustleService`/`BillService` pipeline — all four beats confirmed in a live ledger: scrappy $0 start → café-shift hustle bridge (+$24) → first funded production (Standard, −$25) → automatic day-7 `BillPaid(40)` scare. **Visual record INCOMPLETE:** 2 of ~6 beats have clean captures; the rest are data-verified only, because the harness drove Core APIs directly and the UI therefore stayed on whatever screen it was on. See §4. |
| 3 | **$0 path to content creation exists at all times** (softlock test at $0 with bill overdue) | ✅ **PASS** | Strongest result of the run. Live in Play: cash drained to **exactly $0**, `BillArrears` $80 overdue, consequence week active → real `TryPublishPost` at Scrappy **succeeded** at cost $0; the paid Standard tier at $0 was **correctly refused** by guard 1. Backed by the permanent unit pins `CreationCost_CheapestTotalIsZero`, `Softlock_FreePathAtZeroCashWithBillOverdue`, `NoGameOver_ZeroCashArrearsAndConsequence`. |
| 4 | **Days feel like chapters** — rollover summary, ambient tint, ambient sleep | ✅ **PASS** | A real (not stipulated) `DayRolled` fired mid-script; toast read live as `"+$17 in · −$202 out / +12 followers / 18 posts running"`. Tint verified by `resolvedStyle.backgroundColor = RGBA(0.180,0.220,0.392,0.280)` — an exact match to `DayTintConfig.asset` index 7 — **before** capture. Ambient sleep captured with `AmbientState.Sleeping`, bed on-screen, tint live. |
| 5 | **Bottom nav matches banner style; no visual seam** | ✅ **PASS** | Clean Home capture shows banner chips and nav icons sharing pixel weight, palette and bevel treatment. Backed by Phase 4a's dedicated icon-vs-banner gate (accepted; one open cosmetic finding — see §5). |
| 6 | **Full suite green; STATUS.md updated with tuning values** | ✅ **PASS** | `TestResults-acceptance-662.xml`: **662 real `<test-case>` elements, 0 failed**, header self-consistent. Tuning table in §6, written into STATUS.md. |

---

## 2. What shipped

Energy is gone as a mechanic. In its place: **money gates creation, and it gates it with choices.**

- **Creation costs money.** Five format base costs ($0 Vlog → $18 Tutorial) plus a Scrappy/Standard/Premium production budget ($0/$25/$80) that buys effort points and category baselines. Premium is a genuine gamble — 15 % huge / 35 % good / **50 % worse than not paying** — resolved on its own disjoint RNG stream with exactly one unconditional draw per publish, so legacy save paths stay bit-identical.
- **A permanent $0 floor.** Vlog + Scrappy costs nothing, forever, enforced in five places including a catalog constructor that *throws* if index 0 isn't free, and the absence of any cash check on the create-entry path.
- **Side hustles** — café (3 ticks/$24), dog walk (1 tick/$7), and a finite sell-your-stuff ladder ($20/15/10/5, then gone). Pay is **flat forever**, which is the design: a café shift is 120 % of a post's income at 100 followers and 0.8 % at 40 000. The bridge dismantles itself.
- **Weekly bills** ($40/$80/$130 by follower tier) with arrears clamped so debt can never compound, and a missed bill producing a funny consequence week — a flat −10 % score malus composed through the existing burnout funnel — instead of a game over.
- **Time without sleep.** Sleep is deleted as a mechanic and survives entirely as ambience; the character still walks to bed at game-night. Days close with a summary toast, and the room carries an 8-step ambient day/night tint.
- **Save v6** with a migration that converts banked energy to cash at `floor(banked/5)`, capped at $20 — arithmetically incapable of buying a budget tier, clearing a bill, or replacing a shift.

---

## 3. Two spec'd behaviours that shipped missing — and the pattern behind them

Both were caught by *later* phases, not by the phase that owned them:

1. **`BillService.BillDueSoon`** (the two-day bill warning) — specced into Spec B §8/§9 during the Phase-1 revision, but **§10's implementation-order list was never updated**, so Phase 2 had no step telling anyone to build it. Found by the Phase-4 implementer; built additively with 3 tests. *(Orchestrator's defect — Spec B §10 has since been corrected with a new step 4b.)*
2. **The migration gift toast** — Spec D §5 explicitly specifies `GameBootstrap` queuing `ToastView.Show("Sold your energy drinks. +$N")`. The shipped code only logged a warning; **no on-screen toast existed anywhere in Presentation.** Found and fixed during Phase 5 acceptance, wired through the already-tested `SaveWarnings.TryParseEnergyGift`.

**The pattern is worth naming:** in both cases the *behaviour* was specified in a prose/presentation section while the spec's **implementation-order list omitted the corresponding step** — and implementers reasonably worked the ordered list. **Recommendation for future plans: treat a spec's implementation-order section as the contract, and gate it against the spec's own prose before dispatch.** My Phase-1 gate recomputed every number but did not cross-check step coverage; that is the hole.

---

## 4. Why item 2 is PARTIAL, and why it is *not* a product defect

Several intended screenshots show the Concept screen rather than Home/Shop. The acceptance agent flagged a possible "flow-state desync" but could not root-cause it and honestly labelled the files (`..._stuck_not_home`, `..._data_verified`) rather than passing them off.

**Orchestrator ruling — this is a harness artifact, with high confidence:**
`SimulationFacade.TryPublishPost` is a **Game.Core** call; `ProductionFlowState`/`PolishFlowState` are **Game.Presentation**. Publishing through Core *cannot* transition a Presentation flow state, and should not — that is the assembly boundary working exactly as designed. The harness drove Core directly, so the UI correctly stayed where it was. My eyes-on of the "stuck" capture confirms it: the screen renders **perfectly and completely** — full 12-topic grid, trending badge, format row, footer bar, wallet chip, correctly-disabled CTA. Nothing is broken; it is simply the wrong screen for the shot.

Phase 4's real-click audit independently drove the genuine tap-by-tap chain end to end and it worked.

**Residual risk, and the cheap way to close it:** Phase 4 proved *one* creation session. The acceptance agent's recommendation stands and I endorse it — **run a pure real-tap sequence across several back-to-back creation sessions in a single Play session.** That is the one scenario neither phase has covered.

---

## 5. Open items for the human

**Design decisions only you can make:**

1. **F-C1 — the clock is fast.** `RealSecondsPerGameDay = 32` yields **79–94 game-days per real hour**; the seven-day opening narrative plays out in roughly **four real minutes**, and rent fires ~12×/hour. Confirmed again live during acceptance. The lever is one asset field (32 → 48). **This is the largest open question in the plan** and was deliberately frozen by ruling R1 so the offline-catch-up invariant, midnight rollover and ambient night all kept working.
2. **F-C2 — the 13 event energy deltas.** Removing energy orphaned a cost-half across 11 of 14 events, so their "best" choices are now strictly positive with no trade-off. Converting to cash is the design-coherent answer but would overturn your recorded **"NO cash effects"** ruling in `EVENT-PACK-v1.md`, so the conservative option (drop) was built. Conversion table pre-computed at $0.40/point (max −$8).
3. **F-A9** — the intuitive effort allocation is a full point of S worse than the optimal one (~7.7 %). Kept as unsignposted hidden depth; a taste call, freely overturnable.
4. **F-B9 / F-C3** — the bill mechanic's window is narrow by arithmetic (27 % of weekly income at 100 followers, 2 % at 10 000); hustle-idling out-earns creating below ~630 followers. Both reported with levers, neither retuned.
5. **Phase-3 flavor pack** (`CONTENT-PACK-economy-v1.md`) remains a **human gate**. 40 lines, 6 flagged. The one I'd change: the grandma character's *"dear you look thin"* → *"you look tired"* — same warmth, no body commentary (the replacement is already wired; both are in the file to compare).
6. **Nav icons — inactive weight inconsistency.** feed-inactive reads nearly as loud as an active icon while shop/profile-inactive nearly vanish at 1×. One-line fix; parked because art direction is your checkpoint.

**Known defects, none blocking:**

7. **Orphaned `_energyDelta` YAML keys** persist in 11 of 14 event assets. Dead data (nothing reads it), and outside the checklist's letter (code/save/UI are clean), but worth a cleanup pass. **Not touched — asset edits at this scale want your OK.**
8. **`capture_game_view` staleness hazard** — at certain resolutions it returns byte-identical stale PNGs across genuinely different states. Hit in two separate phases. Mitigation that works: capture at a 1-px-offset resolution and/or re-verify live state via `resolvedStyle` before each capture that matters. **Logged as a standing tooling hazard.**
9. **4:3 hit-testing not independently proven** — `capture_game_view` renders offscreen and does not resize the live panel, so 4:3 evidence proves *layout*, not that hit-testing re-resolves on a truly 4:3-sized live panel.
10. **An exhausted `sell_something` shows rung 0's flavor line** beside the $5 rung-3 price (flavorIndex wraps at 4 uses / 4 lines). Cosmetic, inherent to the 4-and-4 resolution.

**Still no git — fifth consecutive plan carrying this recommendation, and it is now the most load-bearing it has been.** This plan retired 38 tests and deleted 7 production files. Everything is archived under `_retired/` with SHAs and nothing was lost, but that is a discipline standing in for a tool.

---

## 6. Tuning values (for future balance passes)

| Category | Parameter | Value |
|---|---|---|
| Clock | TicksPerGameDay / RealSecondsPerGameDay | 8 / 32 — ≈4 real min per game-week (**F-C1 open**) |
| Budget tiers | Scrappy / Standard / Premium | $0 / $25 / $80 |
| Budget tiers | bonus points | +0 / +1 / +3 |
| Budget tiers | V&P baseline | +0.0 / +0.3 / +0.9 |
| Premium outcomes | permille → reach % | 150→+120 · 350→+40 · 500→−10 (E[reach] 1.270) |
| Standard outcomes | permille → reach % | 250→+15 · 750→0 (E[reach] 1.0375) |
| Format base cost | Vlog/Challenge/Story/Review/Tutorial | **$0** / $5 / $10 / $14 / $18 |
| Hustle: café | ticks / pay / uses | 3 / $24 flat / ∞ |
| Hustle: dog walk | ticks / pay / uses | 1 / $7 flat / ∞ |
| Hustle: sell stuff | ticks / ladder / uses | 1 / $20,$15,$10,$5 / 4 (lifetime $50) |
| Hustle cap | MaxTicksPerDay | 4 |
| Bills | tier 0 / 1 / 2 by followers | $40 (0+) / $80 (2 000+) / $130 (10 000+) |
| Bills | FirstBillDay / WarningDays / ConsequenceDays | 7 / 2 / 7 |
| Bills | consequence malus | 900‰ on S_raw, floored by MinEffectiveScoreSum 5 |
| Bills | coverage guardrail | weekly ceiling $168 ≥ max bill $130 × 1.25 margin |
| Migration gift | formula / cap | `floor(clamp(banked,0,100)/5)` / **$20** |
| Ambient tint | 8 tickOfDay alphas | 0.36/0.34/0.14/0.06/0.00/0.04/0.18/0.28 (validated ≤0.40) |
| **Measured** | 30-post Scrappy run, gross content cash | **+$75** over 30 posts / 7 days, 100→178 followers |
| **Measured** | bills drag, same run | exactly **−$40** (one bill boundary) |

---

## 7. The economy re-measure — PARTIAL, and honest about it

Four effects now stack on player income: SPEC-content-pacing **F5** (−19–25 % around posts 8–15), SPEC-content-mastery **E7** (−7.6 % → −1.6 %, +6.7 % at max), this plan's **bills drag** (−20–28 % early, decaying to −0.6 %), and a **newly-live fourth term**.

**What was measured for real:** the bills drag (exactly −$40 on a 7-day run) and the gross content trajectory (+$75 over 30 Scrappy posts, 100→178 followers). Scrappy sits near break-even at the early band, as designed.

**What was not:** the F5/E7 deflation curve was not re-derived from live data, and **the newly-live `ReachPercent` term was not quantified.** Its liveness *was* re-confirmed (`CreationSession.Options` carries real +20/−10/0 values at the Polish stage), but the first measurement loop picked cards at the Concept stage — too early, `Options` is empty there — so the term never got exercised. An isolated A/B (with vs without a card pick) is the missing measurement.

**Recommendation: a human balance playtest before further tuning.** Three of four terms are analytic estimates, and the fourth is a mechanic that was **dead data until this plan** — three shipped opportunity cards had been advertising a reach effect (+20 %, +10 %, −10 %) that did nothing since PLAN-content-depth. No prior economy analysis includes it.

---

## 8. Run statistics

| | |
|---|---|
| Phases | 5, all complete |
| Specs authored | 4 (`SPEC-economy-{costs,income,time,migration}.md`) |
| Tests | 609 → **662** (+38 retired, +11 re-homed, +80 new) |
| Revision rounds | **2 total** — one on the Phase-1 spec suite, one quality round on Phase 4 |
| Gate failures | 1 evidence failure (P4), 1 quality failure (P4), both resolved |
| Files archived, never deleted | 7 production + 2 test files, with SHAs |
| Bugs found that a green suite could not see | **6** (Phase 4 alone) |
| Latent defects found in *existing* shipped code | **3** — dead `ReachPercent`, missing `BillDueSoon`, missing gift toast |
| Agent interruptions recovered | 2 (one accidental stop, one unresumable transcript) |

**Per the standing directive: no further plan started.**
