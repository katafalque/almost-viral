# Gate finding B1 — Spec B §7.4's consequence-week branch is wrong and unreachable

**Found by:** orchestrator independent replay, 2026-08-26. **Status:** held for the Phase-1 suite gate.
**Evidence:** `verify_ledger.py` / `verify_ledger_output.txt` (this directory), replaying the shipped
`PostSimulator` semantics — post-day boundaries at `age % 8 == 0`, posts ordered by
`(PublishTickAbsolute, PostIndex)`, cash credited before followers, per-post `PendingCashMicros` /
`PendingFollowerFraction` carries.

## The main ledger (§7.1) is perfect

Replayed tick by tick, independently. **Every value matches**: all 12 `rate(F)` figures
(62195, 62302, 62472, 62578, 62706, 62769, 62959, 63001, 63106, 63503, 63523, 63606), all 21 cash
values, the entire follower chain `100→105→113→118→124→127→136→138→143→162→163→167→192`, all four post
totals (325 / 373 / 1033 / 525), all three `SplitDaily` rows, and the closing books:
`60 + 106 hustles + 65 post income − 130 spend − 40 rent = $61`. Cash at t56 after rent = **$61**,
followers **192**. Exactly as written.

Both dilemmas are also genuine, and both check out numerically:
- **DILEMMA 1** (t10) — café shift vs post-today. Real trade: cash+buffer against a day of follower
  compounding, with the burnout window making the alternative land on the wrong side of the trend peak.
- **DILEMMA 2** (t38) — Premium $80 against an expiring ×1.45 trend. The "2.7×" claim verifies:
  `RHA(1.082 × 350.9618833731932) = 380` off-trend/Scrappy vs **1033**; `1033/380 = 2.72`.

## The defect

§7.4 exists to demonstrate the consequence week — a core Spec B deliverable. It claims a reachable
week-1 path to missing rent:

> *"Premium on D4 **and** Premium on D6 **and** no D5 shift: cash at t56 = `56 + 13 + 1 + 2 − 80 + 18 = 10 < 40` → **missed**"*

Two errors:

1. **The sum drops an entire payout row.** At t45, post A day 5 (+$1) and post B day 3 (+$4) both pay
   regardless of whether the player takes the D5 café shift — those are post-day boundaries, not
   hustles. The spec's term list goes `56 → 13 → 1 → 2` and never includes t45's `+$5`.
2. **With correct arithmetic the branch is unreachable — blocked by Spec A's own guard.** Real running
   balance: `56` (after C's Premium at t39) `+1+4` (t45) `+13` (t47) `+1+2` (t53) = **$77**. The
   Premium D costs **$80**. Spec A §3 guard 1 gates tier selection on affordability, so
   `TrySetBudgetTier("budget_premium")` returns `false` and the player cannot make this choice at all.

Replayed outcome of the spec's own branch: **cash $95 at t56, rent PAID** — the opposite of what §7.4
concludes.

## Wider check — is the consequence week reachable in week 1 at all?

Across the plausible variations of the §7.1 schedule, **no**:

| Variation | Cash at t56 (pre-rent) | Rent | Note |
|---|---|---|---|
| §7.1 as written (all hustles) | $101 | PAID | |
| Drop the D5 café + dog walk | $70 | PAID | |
| Drop **all** hustles | $75 | PAID | the $80 Premium at t39 is refused, so the money stays |
| Drop all but the t6 dog walk | $82 | PAID | same refusal |

The affordability guard is self-stabilising: skipping hustles makes Premium unaffordable, which
*preserves* the cash that would have paid for it. Missing rent in week 1 looks genuinely hard.

## Why this matters

This is **not** a guardrail failure — arguably it is the guardrails working. But:

1. The spec's **only** worked demonstration of the consequence week is invalid, and everything derived
   from it in that table (arrears $40, `ConsequenceUntilDay` 14, the −14.8 % next-post figure, the
   "$80 = 3.33 café shifts" dig-out) is now hanging off an unreachable premise. The individual numbers
   are each correct in isolation — §3.4's malus table verified clean — but the scenario framing them is not.
2. **Test 20 (`SevenDayNarrative_Ledger`) is safe** — it pins §7.1, which is correct. **No test pins §7.4**,
   so nothing red would have caught this.
3. It raises a real design question the architect should answer rather than the orchestrator:
   *if a week-1 rent miss is effectively impossible, when does a player first meet the consequence week?*
   Either that is intended (pressure arrives later, once bills tier up and Premium habits form) and §7.4
   should be re-set in a later week, or the grace week / first-bill day wants revisiting.

## Orchestrator disposition

Held for the Phase-1 suite gate and folded into the same single combined revision dispatch as
[FINDING-A1](FINDING-A1-allocation-not-optimal.md), so the plan spends **one** revision cycle total.
The ask on the architect is a corrected, *reachable* consequence-week worked example plus an answer to
"when does the player first realistically meet this mechanic" — not a patch to the arithmetic alone.
