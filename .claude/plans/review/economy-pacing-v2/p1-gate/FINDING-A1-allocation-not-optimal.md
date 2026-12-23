# Gate finding A1 — Spec A's "best allocation" is not the best allocation

**Found by:** orchestrator independent recompute, 2026-08-26. **Status:** held for the Phase-1 suite gate.
**Evidence:** `verify_ab.py` + `verify_ab_output.txt` (this directory). Script recomputes from the shipped
Core formulas (`BalanceConfig.Default()`, `CreationConfig.Default()`, `CreationScoring.ComputeCategory`,
`ScoreWeighting.ScoreSum`, `EconomyMath`, `FollowerConversion`, the two real format assets) — not from the
spec's restatement of them.

## What passed

**Every declared number in Specs A and B is arithmetically correct.** 100+ independent checks, zero
errors:

- §6.1 both score ladders — all 6 sumPermille values, all 6 S values, all 6 M values, budget-spend totals.
- §6 follower-level constants — `R(200/4000/40000)` to 10 dp, `rate(...)` exact.
- §6.2 Vlog — all 18 likes/cash cells across 3 follower levels × 3 tiers × every outcome branch.
- §2.2 E[reach] — 1.000 / 1.0375 / 1.270 exact.
- §6.2/§6.3 EV — all 9 Vlog and all 9 Tutorial `E[$] net` figures to the cent.
- §4/G2 anti-softlock — `CheapestTotal == 0`.
- §2.4 budget/cap coherence — all 4 rows, no row where budget exceeds Σ caps.
- Spec B §3.4 consequence table — all 4 rows (permille, S_eff, M, likes) incl. the `MinEffectiveScoreSum`
  floor case, plus both clean baselines the −14.8 % / −13.2 % deltas are measured against.
- Spec B §4 coverage guardrail — ceiling 168, café 168, dog-walk 147, 130×1.25 = 162.5 ≤ 168, max debt 260,
  full-cap reading 217, sell-stuff lifetime 50.
- Spec B §2.3 fade table — all 4 income figures, `rate(100) = 62195`, all 3 percentages.

## What failed

Spec A §6.1 introduces its allocations as **"best allocation at each budget"**. Brute-forcing all valid
allocations (caps 6, Freshness unallocatable) shows **5 of 6 are not optimal**:

| Cell | Spec allocation | Spec S | True optimum | Optimal S |
|---|---|---|---|---|
| vlog / scrappy | C6 V0 P0 E6 | 21 | **C3 V3 P0 E6** | **22** |
| vlog / standard | C6 V1 P0 E6 | 22 | **C4 V2 P1 E6** | **23** |
| vlog / premium | C6 V3 P0 E6 | 25 | (same) | 25 |
| tutorial / scrappy | C0 V6 P6 E0 | 21 | **C1 V3 P6 E2** | **22** |
| tutorial / standard | C1 V6 P6 E0 | 22 | **C3 V3 P5 E2** | **23** |
| tutorial / premium | C3 V6 P6 E0 | 24 | **C3 V4 P6 E2** | **25** |

**Cause:** `CreationConfig.EffortYield = {0, 1.6, 3.0, 4.2, 5.2, 6.0, 6.6, 7.0, 7.2}` — deltas
1.6/1.4/1.2/1.0/0.8/0.6/0.4/0.2. The 6th point in a category yields 0.6; the 1st point in a fresh one
yields 1.6. Spreading beats maxing, even into a low-weighted category. The spec's allocations are the
*intuitive* play (dump everything into the two categories the format weights highest), not the optimal one.

### Consequences that matter

1. **A design claim in §6.1 is false.** The parenthetical — *"Premium is worth **+4 S** on a Vlog and
   **+3 S** on a Tutorial, because Tutorial's V/P are already capped at 6 and can only absorb baseline,
   not points"* — does not survive. Under optimal play both formats read **S 22 / 23 / 25**, i.e.
   **Premium is +3 on both** and the asymmetry the sentence explains does not exist.
2. **Flag F-A5's rationale evaporates.** F-A5 asks for a ruling on "budget grants no `CategoryCapBonus`,
   so Premium is format-dependent, +3 instead of +4." There is no format-dependence to rule on.
3. **Tests 9 and 10 would pin the wrong thing.** `Scores_VlogLadder` / `Scores_TutorialLadder` pin
   7050/7400/8200 and 7050/7300/7975 as *the* ladder. Pinning these exact allocations is fine; pinning
   them while calling them optimal is not.
4. **§6.2/§6.3 understate a skilled player's return by ~1 S (~+9 % likes) across the board.** The three
   conclusions the tables exist to prove all survive unharmed: Scrappy is profitable at every level,
   Premium's 50 % branch still loses money at 4 000 followers, and Tutorial+Premium is still −$51 early.

### Not a guardrail failure

All three plan guardrails are untouched by this: the $0 floor holds, the coverage arithmetic holds, no
softlock. This is a labelling-and-claim defect, not an economy defect.

## Orchestrator disposition

**Held for the Phase-1 suite gate, not fixed editorially.** Reasoning: the P2a precedent permits editorial
fixes for *cosmetic* defects (a test-tally typo). This one changes a design claim and voids a flag, and the
underlying fact — **the intuitive allocation is not the optimal one, by a full point of S** — is a genuine
skill-expression property of the creation minigame that the architect should decide what to *do* with
(surface it? flatten the yield curve? leave it as the reward for players who experiment?). That is design,
which the orchestrator does not arbitrate.

Folded into a single combined revision dispatch with any Spec C/D findings, so the plan spends **one**
revision cycle, not two.
