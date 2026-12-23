# P4 GATE — VERDICT: ✅ ACCEPTED — PHASE 4 COMPLETE (662/662)

**Date:** 2026-08-26 · **Gate:** orchestrator eyes-on + independent verification.
**Rounds:** implementation → evidence round → targeted 2-defect fix. **One quality-gate failure, resolved.**

## Orchestrator-verified independently

| Check | Result |
|---|---|
| Test XML | ✅ `TestResults-662-final-defectfix.xml` — `testcasecount="662" passed="662" failed="0"`, **662 actual `<test-case>` elements**, 0 failed. |
| Both fixes in source | ✅ `ProductionScreen.uss:197-198` — the `--selected` descendant rules for `__buys`/`__odds`; `min-height: 360px`. `ShopScreen.uxml:21` — the `HISTORY` Label; `ShopScreen.uss:181/185` — its show/hide rules. |
| Screens re-captured | ✅ All four fresh (09:52–09:54), at the correct dims (1290×2796 and 1200×1600). |
| **Defect 1 fixed — eyes-on** | ✅ The selected Premium button now renders `+3 pts, ++polish, big swing` and `15 % huge · 35 % good · 50 % meh` in **cream, fully legible**, on **one line, clear of the bevel**. SPEC-economy-costs §9's "the bet must be honest, never a mystery box" is now actually satisfied. Fix is generic to the `--selected` modifier, not Premium-specific — correct. |
| **Defect 2 fixed — eyes-on** | ✅ A `HISTORY` header now separates the arrears/PAY row from past entries, matching the `BILLS`/`GEAR SHOP` treatment. The contradiction is gone: current status reads as status, history reads as history. Header hides on an empty log — no orphan header. |

## What Phase 4 shipped

All six plan items: the wallet-delta chip in the freed energy dock; the budget-tier selector with running cost through all three creation stages and spend-on-publish; the Home hustle entry + picker; the day-summary toast (with the `DAY {n}` pop that Phase 2 deferred) and the ambient day/night tint; 12 GUID-preserving nav-icon overwrites; and the Shop Bills view. Plus the Phase-3 flavor pack wired in, with both orchestrator rulings applied (`sell_something` at 4 rung-specific lines; the no-body-commentary `rosemary.knits` line).

## Eyes-on quality notes (passing)

- **Hustle picker is the standout.** Hours/pay per row, flavor lines live, and the exhausted hustle showing **"NOTHING LEFT TO SELL"** rather than a bare grey-out — the spec's explicit requirement, honored.
- Running cost arithmetic correct in-context (`— $98` for Tutorial+Premium, `— $80` for Vlog+Premium).
- Bills arithmetic correct (`PAY $120` = $40 next + $80 arrears).
- Footer-bar pattern throughout; no floating CTAs over scroll content — the failure mode that sank two prior phases.
- Locked-Freshness row renders with its lock and reason.

## Six real bugs caught by this gate that a green suite could not see

Four found by the implementer while *gathering* evidence, two by my eyes-on pass:

1. Wallet-delta chip read stale state — a genuine event-ordering issue against the pinned "`DayRolloverService` constructed last" invariant; fixed with an exact `NetCash + delta` correction rather than a workaround.
2. Premium odds text clipped at both aspect ratios (`flex-shrink`).
3. Day toast rendered `DAY 360WRAPPED` — UI Toolkit collapses leading whitespace.
4. Polish cost chip sat flush against the panel edge.
5. **(orchestrator)** Selected Premium button text unreadable — a direct spec violation.
6. **(orchestrator)** Bills history contradicting current status.

**This is the argument for the evidence requirement, in one list.** All six were invisible to 662 passing tests.

## Disclosures accepted, not penalized

- **A script edit typed while Play was running.** Self-caught via `Application.isPlaying`, Play stopped, save restored, fix redone from Edit mode. **Ruled not a defect** — the rule exists to prevent silent corruption; self-caught-and-recovered is its opposite, and disclosing it is the behaviour to reinforce.
- **Capture-tool caching bug**: `capture_game_view` at exactly 1290×2796 returned a byte-identical stale PNG across confirmed-live layout changes, while every other resolution rendered fresh. Worked around by capturing at 1289×2796 / 1199×1600 and resizing NEAREST to canonical. **Accepted** — a 1-px-axis nearest resize is imperceptible and non-interpolating, the live state was independently confirmed via `resolvedStyle`/`layout` queries, and disclosing it beats shipping stale-looking or mis-sized evidence. **Logged as a tooling hazard for future phases.**
- **4:3 hit-testing limitation**: `capture_game_view` renders offscreen and does not resize the live panel, so the 4:3 evidence proves *layout* but not that hit-testing re-resolves on a truly 4:3-sized live panel. **Accepted as stated** — precise, and building a live GameView resize was correctly judged out of budget. **Carried to Phase 5 as a known coverage edge.**

## Non-defects, logged not fixed

Hustle-picker dead space between the last row and Close; an exhausted `sell_something` showing rung 0's flavor line beside the `$5` rung-3 price (flavorIndex wraps at 4 uses / 4 lines — inherent to the 4-and-4 resolution); the 9 previously-accepted deviations.

## Protocol note

Round 1 was an **evidence** failure — the implementation was never in question, I simply could not see it — so by my reading this counted as the first true quality gate, and one targeted round was within protocol rather than the second strike that parks a plan. I stated in advance that a second unclean return would park Phase 4 and escalate. It came back clean. **Flagged here so the human can disagree with the counting.**

## Ruling

**ACCEPTED — PHASE 4 COMPLETE.** Phase 5 (acceptance) is cleared to start.
