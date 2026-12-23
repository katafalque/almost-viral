# SPEC-economy-costs.md — Creation costs money (PLAN-economy-pacing-v2, Spec A)

**Status:** ready for implementer. **Owns:** per-format base costs, the Scrappy/Standard/Premium
production-budget choice, how budget composes with gear into `EffortModifiers`, the budget-outcome
reach gamble and its RNG stream, where cash is charged, and the $0 anti-softlock floor.
**Does not own:** income/bills/hustles (Spec B), energy removal & the time model (Spec C), the save
migration (Spec D). **Depends on:** SPEC-content-creation (the 3-stage session), SPEC-content-scores
(weights), SPEC-content-gear (`EffortModifiers`, `MaxCategoryCap = 8`), SPEC-money-gear (integer money,
`Wallet`).

*(Architect-authored 2026-08-26. Orchestrator rulings: see §12 FLAGS.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| Money is integer-only end to end; `Wallet.TrySpend` is all-or-nothing, no partial mutation, raises `CashChanged` | `Core/Economy/Wallet.cs:34-42` |
| `EconomyConfig`: StartingCash 60, RateMicrosBase 60 000, Bonus 90 000, HalfFollowers 4 000 | `Core/Economy/EconomyConfig.cs:16-26` |
| `EffortModifiers` = `BonusPoints`, `CategoryCapBonus[5]`, `CategoryBaselineBonus[5]`, `StageTickReduction`; aggregated by `GearEffects.AggregateEffort` | SPEC-content-gear §2 |
| `CreationConfig.EffortBudget(gearBonusPoints, masteryTier)` and `CapFor(cat, gear)` are the only budget/cap entry points | `Core/Creation/CreationConfig.cs:72-84` |
| `CreationSession` fixes `EffortBudget` at `TrySetConcept`; allocation is validated against `CapFor` and `EffortBudget` on every `TryAllocate` | `Core/Creation/CreationSession.cs:104-148` |
| `SimulationFacade.CommitCreationStage()` is the single stage-commit choke point | `SimulationFacade.cs:341-355` |
| Reach multiplicands, left-to-right: `M·R·X·T·B·H`; card `ReachPercent` composes into **B** (the event-boost slot), attribution kept via `PolishCardId` | `LikeCurve.cs:58-63`, SPEC-content-creation §4.4 F-C5 |
| Post RNG streams in use: post `0xD1B54A32D192ED03`, craft `0xC2B2AE3D27D4EB4F`, card `0x27BB2EE687B0B0FD`, hype `0x2545F4914F6CDD1D`, all over base `seed·0x9E3779B97F4A7C15 + (postIndex+1)·k` | `Creation/CreationRng.cs`, `Mastery/HypeRng.cs` |
| Exactly ONE hype draw happens per publish, unconditionally, even when hype is impossible — the stream is a pure function of `postIndex` | `SimulationFacade.cs:521-526` |
| `FormatSO` authors 4 weights (Σ 750) + 4 biases; 5 assets exist | `Data/FormatSO.cs`, `Data/Formats/*.asset` |

## 1. Goal

Making something costs money, and the amount is a decision you make twice. Picking a format is picking
a bill: a phone vlog costs nothing, a produced tutorial costs eighteen dollars of ingredients and
lighting before you've filmed a frame. Then, in the Production stage, you decide how much you're
throwing at *this one*: Scrappy (free, it is what it is), Standard ($25, one more point of effort and
a bit of polish), or Premium ($80 — three more points, real polish, and a roll of the dice on whether
the shoot actually comes together). Money buys production quality, stacking with gear, and Premium is
a genuine bet: fifteen percent of the time it's the best thing you've ever posted, half the time
you overcooked it and spent eighty dollars making it slightly worse. **And a scrappy phone vlog costs
$0 forever** — you are never, at any balance, unable to make something.

## 2. Data

### 2.1 Format base cost (one new field on an existing SO)

```
Game.Core:
  FormatDef { … existing …, long BaseCostCash }     // appended-optional ctor param (TopicDef precedent)
Game.Data:
  FormatSO gains [SerializeField, Min(0)] long _baseCostCash;   // ToCore() passes it through
```

| Format | `_baseCostCash` | Why |
|---|---|---|
| **Vlog** | **$0** | point the phone at your face. **THE FREE FLOOR.** |
| Challenge | $5 | props/ingredients you destroy on camera |
| Story | $10 | a location and a second take |
| Review | $14 | you have to buy the thing you're reviewing |
| Tutorial | $18 | materials, lighting, a script, a reshoot |

Cost correlates with `ProductionWeight` (Vlog 100‰ → Tutorial 300‰): the formats that pay you for
Production are the formats that charge you for it. Adding a 6th format is still zero-code.

### 2.2 Budget tiers — a new SO catalog (`TopicSO`/`GearSO` idiom, verbatim)

```
Game.Core.Creation:
  sealed class BudgetTierDef {
      string Id; int Index;                 // 0..2, pinned; index 0 IS the free floor
      long   Cost;
      int    BonusPoints;
      double VisualsBaselineBonus, ProductionBaselineBonus;   // NO C/E/F fields — see §2.3
      int[]  OutcomePermille;               // Σ == 1000
      int[]  OutcomeReachPercent;           // same length; applied as (1 + pct/100) into the B slot
      // OutcomeId[] for Phase-3 flavor lookup: string[] OutcomeIds
  }
  sealed class BudgetTierCatalog {
      BudgetTierCatalog(IEnumerable<BudgetTierDef>);          // ordered by Index, contiguous 0..n-1
      bool TryGet(string id, out BudgetTierDef);
      BudgetTierDef Free { get; }                             // == this[0]; Cost is VALIDATED == 0
      BudgetTierDef this[int index] { get; }
      IReadOnlyList<BudgetTierDef> All { get; }
  }
Game.Data: BudgetTierSO + BudgetTierCatalogSO   (shaped exactly like GearSO/GearCatalogSO)
Assets: Assets/_Game/Data/Budget/Budget_{Scrappy,Standard,Premium}.asset + BudgetTierCatalog.asset
```

| Tier | Id | Cost | BonusPoints | Baseline V / P | Outcomes (permille → reach %) | E[reach ×] |
|---|---|---|---|---|---|---|
| 0 | `budget_scrappy` | **$0** | +0 | +0.0 / +0.0 | `{1000}` → `{0}` | **1.000** |
| 1 | `budget_standard` | **$25** | **+1** | **+0.3 / +0.3** | `{250, 750}` → `{+15, 0}` | **1.0375** |
| 2 | `budget_premium` | **$80** | **+3** | **+0.9 / +0.9** | `{150, 350, 500}` → `{+120, +40, −10}` | **1.270** |

Outcome ids (flavor slots for Phase 3, copy NOT drafted here):
`scrappy_asis` · `standard_clean`, `standard_lucky` · `premium_blessed`, `premium_solid`, `premium_overcooked`.

E[reach] arithmetic: Standard `0.25·1.15 + 0.75·1.00 = 0.2875 + 0.75 = 1.0375`.
Premium `0.15·2.20 + 0.35·1.40 + 0.50·0.90 = 0.330 + 0.490 + 0.450 = 1.270`.

### 2.3 What money can and cannot buy — structural, not validated

`BudgetTierSO` **has no Creativity, Engagement or Freshness field.** `ToCore()` writes literal `0` into
those indices of the baseline array. This is the SPEC-content-gear §5 device applied to money:
"money never buys Freshness/Creativity/Engagement" stops being prose a designer can argue with and
becomes a shape a designer cannot express. Rationale: Freshness is the anti-repeat mechanic and the
trend-crossover guard (Spec D §3.1); Engagement is reserved as "the thing only knowing your audience
buys" (Spec F §2); Creativity is the one category that is purely you. **Budget also grants no
`CategoryCapBonus` and no `StageTickReduction`** — caps and time are gear's domain, quality is money's.
Lines stay distinct: *gear buys headroom and hours, money buys polish and a lottery ticket.*

### 2.4 Composition with gear

```
Game.Core:
  EffortModifiers.Plus(EffortModifiers other)   // pure; BonusPoints and both arrays sum,
                                                // StageTickReduction takes max (gear's §2 rule), clamped
  BudgetTierDef.ToEffortModifiers()             // BonusPoints, baselines {0,0,V,P,0}, caps all 0, reduction 0
```
`CreationSession` holds `_gear` (unchanged) and a new `_budget`, and every consumer reads
`_gear.Plus(_budgetTier.ToEffortModifiers())`. `CapFor` is unaffected (budget contributes no caps), so
`MaxCategoryCap = 8` is untouched.

**Budget-vs-cap coherence (amends SPEC-content-gear test 7's sweep — the tier is a new dimension):**

| Kit | Budget = 12 + gear + mastery + tier | Σ allocatable caps | OK |
|---|---|---|---|
| Stock, Scrappy | 12 + 0 + 0 + 0 = **12** | 24 | ✓ |
| Stock, Premium | 12 + 0 + 0 + 3 = **15** | 24 | ✓ |
| All-T1, Expert, Premium | 12 + 3 + 3 + 3 = **21** | 27 | ✓ |
| All-T2, Expert, Premium | 12 + 7 + 3 + 3 = **25** | 30 | ✓ |

Worst case 25 ≤ 30 — coherent. Gear+mastery+money together move you from filling 50 % of your caps
(12/24) to **83 %** (25/30). You can nearly fill three categories, never four. The choice survives
everything.

## 3. Where the money is charged, and why nothing can go wrong

**Cost = `format.BaseCostCash + tier.Cost`, charged once, atomically, at publish** (mirroring
"energy is charged at publish only", SPEC-content-pacing §3). Not at stage commits: a mid-session
force-cancel (`OnApplicationPause`) must never eat real money — Spec B §8 already accepts losing the
piece and the hours, and losing cash on top would be a support incident.

Two guards make an `InsufficientFunds` publish unreachable in normal play:

1. **Selection-time gating (the primary guard).** A format whose `BaseCostCash > Wallet.Cash` is shown
   in the Concept grid **with its price, visually disabled**; a tier whose `format.BaseCostCash +
   tier.Cost > Wallet.Cash` is disabled in the Production stage. `CreationSession.TrySetConcept` /
   `TrySetBudgetTier` return `false` for an unaffordable option and mutate nothing. Nobody does three
   stages and gets refused.
2. **Bills do not fire mid-session (binding requirement on Spec B).** The only thing that can reduce
   cash between the Concept commit and publish is the weekly bill, because stage commits advance
   ticks and can cross a day boundary. **Spec B §5 defers the bill charge while a creation session is
   active**, applying it at session end (publish or cancel). Your rent is not taken out mid-shoot.

The safety path remains and is tested: `TryPublishPost(plan)` checks `Wallet.Cash >= cost` **before
any state is touched** and returns `PublishAttempt(false, null, PublishBlockReason.InsufficientFunds,
shortfall)` — `NextPostIndex`, `Posts`, `RecentTopicIds`, `RecentCardIds` all untouched, zero RNG
consumed, zero events raised. `PublishBlockReason` gains `InsufficientFunds` (enum append-only).

**Charge order at publish is pinned:** `Wallet.TrySpend(cost)` **first**, then `PublishPostInternal`.
So `CashChanged(−cost)` is observed before `PostPublished`, and a failed spend cannot leave a
half-published post.

## 4. The $0 floor — anti-softlock, enforced in four places

| # | Enforcement | Where |
|---|---|---|
| G1 | `BudgetTierCatalog` ctor **throws** if `All[0].Cost != 0`. The free tier is index 0 by construction, not by a designer's number. | `Core/Creation/BudgetTierCatalog.cs` |
| G2 | `CostValidation.CheapestTotal(formats, tiers) == 0` — a pure Core function; `DataValidationTests` pins it, and `FormatCatalogSO.OnValidate` logs an error if no format has `_baseCostCash == 0`. | `Core/Economy/CostValidation.cs`, `Data/FormatCatalogSO.cs` |
| G3 | **There is no cash check anywhere on the create-entry path.** `[+]` is never disabled for money; `BeginCreation()` takes no cost argument and can never fail for funds. (Spec C removes the energy `CtaMode` REST morph that lived here; nothing replaces it.) | `UIRootController.OnCreateClicked`, `SimulationFacade.BeginCreation` |
| G4 | `CreationSession` starts every session with `BudgetTier = catalog.Free` and the cheapest-affordable format preselected, so the default path is always the free one. | `Core/Creation/CreationSession.cs` |

Consequence, stated as an acceptance claim: **at `Cash == 0` with a bill in arrears and a
consequence week running, Vlog + Scrappy is selectable, publishable, and costs $0.** Its ceiling is
low (S 21, no reach kicker) but it always exists, and it earns — so $0 is never a terminal state.

## 5. The gamble — exact mechanics and the RNG contract

### 5.1 What is deterministic and what is not

* **Deterministic and fully previewed:** `BonusPoints` and the V/P baselines. `CreationSession.
  PreviewScores()` stays *exact* — Spec C's "the preview never lies" invariant is untouched, because
  the budget's score contribution goes through the same pure `CreationScoring.Evaluate` via
  `EffortModifiers`.
* **Random and never previewed:** the reach outcome. It rides the **B (boost) multiplicand**, which
  already depends on `u5`-adjacent publish-time state and is *not* part of the score preview — exactly
  like the opportunity card's `ReachPercent` (F-C5). Nothing in the preview becomes a lie.

**Composition (one line in `BuildAndRegisterPiece`, no new `LikeCurve` parameter):**
```
boost = eventBoost × (1 + card.ReachPercent/100) × (1 + budgetOutcome.ReachPercent/100)
boostBonusPercent = RoundHalfAway((boost − 1.0) × 100)      // combined attribution, unchanged rule
```
Attribution stays recoverable through the new `ContentPiece.BudgetTierId` + `BudgetOutcomeIndex`
(§7), exactly as `PolishCardId` does for cards.

### 5.2 The stream — one new stream, one draw, always

```
budgetSeed = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0x8EBC6AF09C88C6E3UL
```
A 5th disjoint stream over the shared base term; `0x8EBC6AF09C88C6E3` is odd and used nowhere in the
codebase (verified against all five existing multipliers).

**Exactly ONE `NextDouble()` is drawn per publish, unconditionally, on BOTH publish overloads, even
for Scrappy and even on the legacy `TryPublishPost(topicId)` path** — the hype-draw discipline
(`SimulationFacade.cs:521-526`) applied verbatim. The stream position is therefore a pure function of
`postIndex`, independent of every player choice. **Legacy-path bit-identity is preserved by
construction:** the legacy path resolves to tier index 0, whose single outcome is `+0 %`, so
`boost` is multiplied by exactly `1.0` (exact in IEEE-754) and `BoostBonusPercent` is unchanged.
Tests C15 / F12 stand verbatim.

**Selection (deterministic, cumulative-permille, no allocation):**
```
u        = budgetRng.NextDouble()
scaled   = u * 1000.0
cum = 0; for i in 0..n-1 { cum += OutcomePermille[i]; if (scaled < cum) return i; }
return n-1                                   // unreachable while Σ == 1000; belt-and-braces
```
Pinned: `u < 0.150 → blessed`, `0.150 ≤ u < 0.500 → solid`, `u ≥ 0.500 → overcooked` for Premium.

### 5.3 Why this is a real gamble and not a flat multiplier

The three Premium outcomes are **+120 % / +40 % / −10 %**. The downside branch is not "less good" —
it is *worse than not having paid*, and it is the **most likely single outcome (50 %)**. §6 shows
that at 4 000 followers the overcooked branch nets **$335** against Scrappy's **$344**: half the
time, spending $80 makes you poorer than doing nothing. What you buy with certainty is the *score*
(S 25 vs S 21 on a Vlog) and therefore followers; what you bet is the cash. That asymmetry —
**certain followers, gambled cash** — is the whole decision.

## 6. Cost/return tables — three follower levels × three tiers × two formats

**Common stipulations** (every number below is reproducible by hand): stock gear, mastery 0, jitter 0,
Strong affinity **1150**, fresh topic **F = 10**, no trend (T = 1.0), no card, no burnout, no hype,
`u5 = 0.5 ⇒ X = 1.0`, `audienceScale = 1.00`, `BalanceConfig.Default()`.
`R(F) = 0.40F + 40 + 22√F` · `rate(F) = 60 000 + ⌊90 000F/(F+4 000)⌋` · `cash = ⌊likes·rate/10⁶⌋`.

**Follower levels chosen and justified:** **200** = posts 2–3 of a fresh save, the broke phase the
plan is about; **4 000** = `RateHalfFollowers`, so `rate` is exactly 105 000 (half-saturation
identity, auditable) and it is the mid-game the gear table tops out in; **40 000** = an order of
magnitude past that, where a flat $80 must visibly stop mattering.

| F | R(F) | rate µ$/like | conv. rate |
|---|---|---|---|
| 200 | `80 + 40 + 22·14.142135623730951` = **431.1269837220809** | `60000 + ⌊18 000 000/4200⌋ = 60000+4285` = **64 285** | 500/5200 |
| 4 000 | `1600 + 40 + 22·63.245553203367585` = **3 031.402170474087** | `60000 + 45000` = **105 000** | 500/9000 |
| 40 000 | `16000 + 40 + 4400` = **20 440.0** | `60000 + ⌊3 600 000 000/44 000⌋ = 60000+81 818` = **141 818** | 500/45000 |

### 6.1 The scores each tier buys (arithmetic per Spec C §5)

**Two allocations are tabulated, deliberately.** §6.1a is the *intuitive* play — dump points into the
two categories the format weights highest. §6.1b is the *optimal* play, found by exhausting the
allocation space. They differ by a full point of S, and **that gap is a designed feature, not an
error** — see §6.1c. Every downstream table (§6.2, §6.3) and Spec B's §7 narrative use the
**intuitive** rows, so the economy is costed against the play a first-time player actually produces.

Arithmetic: `raw = 1.0 + EffortYield[pts]·1.15 + bias + budgetBaseline`,
`score = clamp(RoundHalfAway(raw), 1, 10)`, `S = RoundHalfAway(3·sumPermille/1000)`.

#### §6.1a — Intuitive allocations (the costing basis)

**Vlog** (weights C200 *F250* V175 P100 E275; bias P −0.3, E +0.5):

| Tier | pts | Allocation | C | F | V | P | E | sumPermille | S | M |
|---|---|---|---|---|---|---|---|---|---|---|
| Scrappy | 12 | E6 C6 | `1+6.6·1.15=8.59`→**9** | **10** | `1.0`→**1** | `1.0−0.3=0.70`→**1** | `1+7.59+0.5=9.09`→**9** | `1800+2500+175+100+2475` = **7050** | `RHA(21.15)`=**21** | **1.082** |
| Standard | 13 | E6 C6 V1 | **9** | **10** | `1+1.84+0.3=3.14`→**3** | `1−0.3+0.3=1.00`→**1** | **9** | `1800+2500+525+100+2475` = **7400** | `RHA(22.2)`=**22** | **1.168** |
| Premium | 15 | E6 C6 V3 | **9** | **10** | `1+4.83+0.9=6.73`→**7** | `1−0.3+0.9=1.60`→**2** | **9** | `1800+2500+1225+200+2475` = **8200** | `RHA(24.6)`=**25** | **1.450** |

**Tutorial** (C125 *F250* V175 P300 E150; bias P +0.5, E −0.5):

| Tier | pts | Allocation | C | F | V | P | E | sumPermille | S | M |
|---|---|---|---|---|---|---|---|---|---|---|
| Scrappy | 12 | P6 V6 | **1** | **10** | `1+7.59=8.59`→**9** | `1+7.59+0.5=9.09`→**9** | `1−0.5=0.5`→clamp**1** | `125+2500+1575+2700+150` = **7050** | **21** | **1.082** |
| Standard | 13 | P6 V6 C1 | `1+1.84=2.84`→**3** | **10** | `1+7.59+0.3=8.89`→**9** | `1+7.59+0.5+0.3=9.39`→**9** | **1** | `375+2500+1575+2700+150` = **7300** | `RHA(21.9)`=**22** | **1.168** |
| Premium | 15 | P6 V6 C3 | `1+4.83=5.83`→**6** | **10** | `1+7.59+0.9=9.49`→**9** | `1+7.59+0.5+0.9=9.99`→**10** | **1** | `750+2500+1575+3000+150` = **7975** | `RHA(23.925)`=**24** | **1.352** |

#### §6.1b — Optimal allocations (verified by exhaustion)

`EffortYield` deltas are **1.6 / 1.4 / 1.2 / 1.0 / 0.8 / 0.6 / 0.4 / 0.2**, so the 6th point in a
category yields **0.6** while the 1st point in an empty one yields **1.6**. Concentration is therefore
always wrong at the margin: **spreading beats maxing.**

| Format | Tier | pts | Optimal allocation | Category scores (C·F·V·P·E) | sumPermille | S | M |
|---|---|---|---|---|---|---|---|
| **Vlog** | Scrappy | 12 | **C3 V3 P0 E6** | 6 · 10 · 6 · 1 · 9 | `1200+2500+1050+100+2475` = **7325** | `RHA(21.975)` = **22** | **1.168** |
| | Standard | 13 | **C4 V2 P1 E6** *(C5 V2 P0 E6 ties)* | 7 · 10 · 5 · 3 · 9 | `1400+2500+875+300+2475` = **7550** | `RHA(22.65)` = **23** | **1.258** |
| | Premium | 15 | **C6 V3 P0 E6** | 9 · 10 · 7 · 2 · 9 | **8200** | **25** | **1.450** |
| **Tutorial** | Scrappy | 12 | **C1 V3 P6 E2** | 3 · 10 · 6 · 9 · 4 | `375+2500+1050+2700+600` = **7225** | `RHA(21.675)` = **22** | **1.168** |
| | Standard | 13 | **C3 V3 P5 E2** | 6 · 10 · 6 · 9 · 4 | `750+2500+1050+2700+600` = **7600** | `RHA(22.8)` = **23** | **1.258** |
| | Premium | 15 | **C3 V4 P6 E2** | 6 · 10 · 8 · 10 · 4 | `750+2500+1400+3000+600` = **8250** | `RHA(24.75)` = **25** | **1.450** |

*(Orchestrator note: the three Tutorial rows' category tuples and two of their arithmetic strings were
corrected editorially at the Phase-1 gate — they listed Engagement as `2` (the point count) rather than
its score `4`, and Premium's Visuals as `7` rather than `8`. The sumPermille totals, S, M and the
optimality of every allocation were verified correct as delivered.)*

**Under optimal play both formats read S 22 / 23 / 25 — identical.** Format weights redistribute
where the points *go*, never how much S they can reach. Consequently:

> **Premium is worth exactly +3 S over Scrappy on BOTH formats.**

*(This supersedes an earlier §6.1 parenthetical claiming +4 on Vlog and +3 on Tutorial, and the
"Tutorial's V/P are already capped" explanation for it. The asymmetry does not exist; the claim was an
artefact of comparing two differently-suboptimal allocations. Flag F-A5 is re-founded in §12.)*

**Cash under optimal play (Vlog; deltas vs the §6.2 intuitive rows):**

| F | Tier | Cost | likes | cash | **net** | vs intuitive |
|---|---|---|---|---|---|---|
| **200** | Scrappy | $0 | `RHA(1.168·431.1269837220809)=RHA(503.5563369873905)` = **504** | `504·64 285 = 32 399 640` → **$32** | **+$32** | +$3 |
| | Standard | $25 | miss `RHA(542.3577455223778)` = **542** · hit `RHA(623.7114073507345)` = **624** | **$34** · **$40** → E `.25·40+.75·34` = **$35.50** | **+$10.50** | +$2.25 |
| | Premium | $80 | unchanged (this cell was already optimal) | E **$50.80** | **−$29.20** | — |
| **4 000** | Scrappy | $0 | `RHA(3540.6777351137336)` = **3541** | `3541·105 000 = 371 805 000` → **$371** | **+$371** | +$27 |
| | Standard | $25 | miss `RHA(3813.5039304564015)` = **3814** · hit `RHA(4385.529520024862)` = **4386** | **$400** · **$460** → E **$415.00** | **+$390** | +$30 |
| | Premium | $80 | unchanged | E **$585.85** | **+$505.85** | — |

At 40 000 followers the same +7–8 % applies: Scrappy **23 874** likes → **$3 385**; Standard E
**$3 782.75** → net **+$3 757.75**.

**All three §6.4 conclusions survive optimal play, and one strengthens:** at 4 000 followers the
Premium *overcooked* branch nets `415 − 80 =` **$335** against optimal Scrappy's **$371** — the
downside now loses by **$36** instead of $9. The gamble is *more* real under skilled play, because
skill raises the safe option's floor faster than it raises the gamble's.

#### §6.1c — The gap is the design decision (ruling: keep it, do not signpost it)

Optimal play is worth **+1 S at five of six cells ≈ +7.2 % to +7.9 % likes** (`1.168/1.082 = 1.0795`,
`1.258/1.168 = 1.0771`, `1.450/1.352 = 1.0725`). Three properties make keeping this gap correct
rather than a trap:

1. **It is smaller than the money decision it sits inside.** Optimal-vs-intuitive is +7.7 %;
   Scrappy→Standard is +7.7 % and Scrappy→Premium is **+24.1 %** (`1.450/1.168`). Cleverness never
   out-earns capital, so Spec A's thesis is intact — allocation skill *seasons* the budget decision
   instead of replacing it.
2. **It is fully discoverable in seconds, at zero risk, by anyone who fiddles.** The Production stage's
   5-pip preview is **exact** (SPEC-content-creation §6 — "it is not an estimate and it never lies"),
   so dragging a point from C6 to V0 shows the pips move *before* any commitment. This is the best
   possible shape for hidden depth: invisible to a player who doesn't experiment, immediate to one who
   does, and never punishing either.
3. **The alternative is expensive.** Flattening `EffortYield` to close the gap would touch a table
   pinned by shipped tests and by the whole of SPEC-content-gear's cap/point grid (F1's
   `MaxCategoryCap = 8` exists *because* the yield saturates at index 8). Rejected.

**Therefore: costing stays on §6.1a, tests pin both ladders explicitly, and no tooltip, hint or
auto-allocate button ever tells the player to spread.** Recorded as F-A9.

### 6.2 Vlog — cost, likes and cash at each level

> **Allocation basis: §6.1a (intuitive), NOT optimal.** These cells therefore understate a skilled
> player's return by roughly one point of S (≈ +7–8 % likes and cash) at every row except Vlog/Premium,
> which is already optimal. See §6.1b for the optimal ladder and §6.1c for why the costing is
> deliberately based on the pessimistic play.

`likes = RHA(M · R · B)`. Cash shown per outcome; **E[$]** is the permille-weighted mean.

| F | Tier | Cost | Outcome (p) | likes | cash | **E[$] net of cost** |
|---|---|---|---|---|---|---|
| **200** | Scrappy | $0 | — | `RHA(1.082·431.1269837220809)=RHA(466.4794163872315)` = **466** | `466·64 285 = 29 956 810` → **$29** | **+$29.00** |
| | Standard | $25 | miss .75 | `RHA(503.5563369873905)` = **504** | `504·64 285 = 32 399 640` → **$32** | **+$8.25** |
| | | | hit .25 | `RHA(503.5563369873905·1.15)=RHA(579.0897875354991)` = **579** | `579·64 285 = 37 220 015` → **$37** | (`.25·37+.75·32 = $33.25`) |
| | Premium | $80 | overcooked .50 | `RHA(625.1341263970173·0.90)=RHA(562.6207137573156)` = **563** | `563·64 285 = 36 192 455` → **$36** | **−$29.20** |
| | | | solid .35 | `RHA(875.1877769558242)` = **875** | `875·64 285 = 56 249 375` → **$56** | (`.15·88+.35·56+.50·36 = $50.80`) |
| | | | blessed .15 | `RHA(1375.295078073438)` = **1375** | `1375·64 285 = 88 391 875` → **$88** | |
| **4 000** | Scrappy | $0 | — | `RHA(3279.977148452962)` = **3280** | `3280·105 000 = 344 400 000` → **$344** | **+$344** |
| | Standard | $25 | miss / hit | **3541** / **4072** | **$371** / **$427** | **+$360.00** (E $385) |
| | Premium | $80 | overcooked | `RHA(4395.533147187426·0.9)=RHA(3955.979832468683)` = **3956** | **$415** | **+$505.85** (E $585.85) |
| | | | solid | `RHA(6153.746406062396)` = **6154** | **$646** | |
| | | | blessed | `RHA(9670.172923812337)` = **9670** | **$1 015** | |
| **40 000** | Scrappy | $0 | — | `RHA(22 116.08)` = **22 116** | `22 116·141 818 = 3 136 446 888` → **$3 136** | **+$3 136** |
| | Standard | $25 | miss / hit | **23 874** / **27 455** | **$3 385** / **$3 893** | **+$3 487** (E $3 512) |
| | Premium | $80 | overcooked | **26 674** | **$3 782** | **+$5 257.45** (E $5 337.45) |
| | | | solid | **41 493** | **$5 884** | |
| | | | blessed | **65 204** | **$9 247** | |

### 6.3 Tutorial — same three levels (base cost $18 on top of every tier)

> **Allocation basis: §6.1a (intuitive), NOT optimal.** Same ≈ +7–8 % understatement as §6.2; under
> optimal play Tutorial+Premium at 200 followers is **−$47.20** rather than −$51.

| F | Tier | Total cost | E[likes] | E[cash] | **E[$] net** |
|---|---|---|---|---|---|
| 200 | Scrappy | $18 | 466 | $29 | **+$11.00** |
| 200 | Standard | $43 | `.25·579+.75·504 = 522.75` | $33.25 | **−$9.75** |
| 200 | Premium | $98 | `.15·1282+.35·816+.50·525 = 739.35` | `.15·82+.35·52+.50·33 = $47.00` | **−$51.00** |
| 4 000 | Scrappy | $18 | 3 280 | $344 | **+$326** |
| 4 000 | Standard | $43 | 3 673.75 | $385 | **+$342** |
| 4 000 | Premium | $98 | `.15·9017+.35·5738+.50·3689 = 5209.5` | `.15·946+.35·602+.50·387 = $546.10` | **+$448.10** |
| 40 000 | Scrappy | $18 | 22 116 | $3 136 | **+$3 118** |
| 40 000 | Standard | $43 | 24 769.25 | $3 512 | **+$3 469** |
| 40 000 | Premium | $98 | `.15·60797+.35·38689+.50·24871 = 38 132.6` | **$4 976.90** | **+$4 878.90** |

*(Tutorial Premium likes: base = `20 440·1.352 = 27 634.88`; ×2.2 = 60 796.736 → **60 797**; ×1.4 =
38 688.832 → **38 689**; ×0.9 = 24 871.392 → **24 871**. Cash: 60 797·141 818 = 8 622 108 946 → $8 622;
38 689·141 818 = 5 486 796 602 → $5 486; 24 871·141 818 = 3 527 155 478 → $3 527.)*

### 6.4 What the tables prove

1. **Scrappy is the profit floor and never negative.** $0 cost, **+$29** at 200 followers on the
   intuitive allocation and **+$32** optimally. It is not "break even" — it is pure profit with a low
   ceiling. **Break-even lands at Standard** (**+$8.25** intuitive, **+$10.50** optimal at 200
   followers), which is the sentence the plan's "early posts roughly break even" is actually
   describing. Flagged as F-A1 rather than silently reinterpreted.
2. **Premium is a real bet at every scale.** At 200 followers it is EV-**negative in cash**
   (−$29.20) while buying **+32 expected followers** (71 vs 39 intuitive; 71 vs 43 optimal) — you are
   converting cash into growth. At 4 000 followers its *worst* branch nets **$335** against Scrappy's
   **$344** intuitive / **$371** optimal: the 50 % downside loses either way, and loses harder under
   skilled play. Only the mean wins.
3. **Expensive formats are aspirational, correctly.** Tutorial + Premium at 200 followers is **−$51**
   intuitive (**−$47.20** optimal). Early game, you make vlogs. That is the fantasy.
4. **Follower math (frozen-F approximation, stated as such — the real figure is ~3 % lower because
   `F` grows during payout):** at F = 200, `followers ≈ likes · (500/5200) · qB(S)`.
   *Intuitive:* Scrappy `466·0.09615385·0.88 = 39.43` → **≈39**; Standard
   `522.75·0.09615385·0.89333 = 44.90` → **≈45**; Premium `794.0·0.09615385·0.93333 = 71.26` →
   **≈71**; Premium-blessed `1375·0.08974359 = 123.4` → **≈123 from one post**.
   *Optimal:* Scrappy `504·0.09615385·0.893333 = 43.29` → **≈43**; Standard
   `562.5·0.09615385·0.906667 = 49.04` → **≈49**; Premium **≈71** (unchanged).
5. **Allocation skill is worth about one budget tier's worth of quality, and never more.** Optimal
   play converts a Scrappy post into the *quality* of an intuitive Standard post (both S 22, M 1.168)
   — for free. It cannot, at any allocation, turn a Scrappy post into a Premium one (S 22 vs S 25),
   because the extra 3 effort points and the +0.9 baselines are only purchasable. **Skill closes one
   rung of the ladder; money owns the other two.** This is the intended relationship between the two
   axes and §6.1c's ruling depends on it.

## 7. Save additions (Spec D owns the v6 bump — this is the key list)

| Owner | Key | Type | Read rule | Default |
|---|---|---|---|---|
| `ContentPiece` | `budgetTierId` | string | `TryGet` | `""` ⇒ treated as the free tier |
| `ContentPiece` | `budgetOutcomeIndex` | int | `TryGet` | `-1` ⇒ "unknown / legacy" |

Written in `WritePost` **appended after `offSpecChurn`, before `daysCompleted`** (the established tail
position). Never `Require` — a cosmetic attribution field is not an entitlement (house rule §6.1).
`GameState` gains **nothing**: the selected tier lives only in the never-persisted `CreationSession`
(SPEC-content-pacing §5), and the cost is charged atomically at publish.

## 8. Core API

```
Game.Core.Creation:
  BudgetTierDef / BudgetTierCatalog                                        (§2.2)
  EffortModifiers.Plus(EffortModifiers other)                              (§2.4)
  BudgetTierDef.ToEffortModifiers()
  static class BudgetRng { ulong Seed(int gameSeed, int postIndex); }      (§5.2)
  static class BudgetOutcome { int Select(double u, BudgetTierDef tier);
                               int ReachPercent(BudgetTierDef tier, int outcomeIndex); }
Game.Core.Economy:
  static class CreationCost {
      long For(FormatDef format, BudgetTierDef tier);                      // = base + tier cost
      long CheapestTotal(FormatCatalog f, BudgetTierCatalog t);            // MUST be 0 (G2)
  }

CreationSession additions:
  BudgetTierDef BudgetTier { get; }                 // defaults to catalog.Free
  long CurrentCost { get; }                         // format.BaseCostCash + BudgetTier.Cost
  bool TrySetBudgetTier(string tierId);             // Production stage only; false if unaffordable
  event Action<BudgetTierDef, long> BudgetChanged;  // tier, new total cost

SimulationFacade:
  ctor gains  BudgetTierCatalog budgets = null      // appended LAST; null ⇒ free-only catalog
  PublishAttempt TryPublishPost(CreationPlan plan)  // now spends CreationCost.For(...) first
  CreationPlan gains  string BudgetTierId           // appended field; "" ⇒ free tier
```

**Downgrade rule (deterministic, no RNG):** if `TrySetBudgetTier` lowers `EffortBudget` below
`EffortSpent`, points are removed one at a time from the category with the **most points, ties broken
to the lower `ScoreCategory` index** (the `LargestRemainder` tie convention already in the codebase),
until `EffortSpent == EffortBudget`. `ScoresChanged` fires once, after the trim.

## 9. Presentation (describe, don't script)

* **Concept stage** — each format chip shows its price (`FREE` for Vlog, `$18` for Tutorial);
  unaffordable chips are dimmed with the price still legible. Never hidden — the player must see what
  they're saving toward.
* **Production stage** — a three-button budget selector under the sliders: `SCRAPPY · FREE` /
  `STANDARD · $25 · +1 pt, +polish` / `PREMIUM · $80 · +3 pts, ++polish, big swing`. The Premium
  button carries a small odds readout (`15 % huge · 35 % good · 50 % meh`) — the bet must be honest,
  never a mystery box. Selecting a tier re-runs the exact preview live (the score half is
  deterministic, so the pips move immediately).
* **Running cost** — a `— $X` chip in the modal header from Concept onward; the Post button reads
  `POST · −$80`.
* **Publish** — the outcome is revealed *after* posting, as a one-line result card on the score sheet
  (`THE SHOOT CAME TOGETHER · reach ×2.2`), never before. Phase 3 writes the six lines.
* **Do NOT teach the allocation optimum.** No "spread your points" hint, no recommended-allocation
  badge, no auto-allocate button, no diminishing-returns curve drawn on the sliders. The exact live
  5-pip preview is the *only* teacher, and it already teaches perfectly to anyone who drags a point
  (§6.1c). A tooltip here would convert earned depth into a chore. The budget meter
  (`EffortRemaining / EffortBudget`) and the pips stay exactly as SPEC-content-creation §10 specifies.

## 10. Test cases (EditMode — 18 new)

1. `BudgetTier_CatalogRejectsNonZeroFreeTier` — a catalog whose index-0 tier has `Cost = 1` throws; the shipped catalog constructs.
2. `BudgetTier_AssetsMatchSpec` — the 3 assets: costs 0/25/80, points 0/1/3, baselines 0/0.3/0.9 on V and P, all other baseline indices exactly 0.0, `Σ OutcomePermille == 1000` each.
3. `BudgetTier_NeverTouchesCFE` — for all 3 tiers, `ToEffortModifiers().CategoryBaselineBonus[Creativity|Freshness|Engagement] == 0.0` and `CategoryCapBonus` all-zero and `StageTickReduction == 0`.
4. `CreationCost_ExactRows` — Vlog/Scrappy **0**; Vlog/Premium **80**; Tutorial/Scrappy **18**; Tutorial/Premium **98**; Review/Standard **39**.
5. `CreationCost_CheapestTotalIsZero` — against the shipped catalogs, `CheapestTotal == 0`. **The anti-softlock pin — never delete.**
6. `EffortModifiers_Plus_SumsAndMaxes` — points and both arrays sum; `StageTickReduction` is `max`, clamped to 2.
7. `EffortBudget_WithTier` — (gear 0, tier0 mastery0, Scrappy) → **12**; (…, Premium) → **15**; (gear 7, mastery 3, Premium) → **25**.
8. `BudgetCapCoherence_WithTiers` — the §2.4 table plus an exhaustive sweep of 81 gear combos × 4 mastery tiers × 3 budget tiers: `Σ CapFor(allocatable) ≥ EffortBudget` in every case. *(Extends SPEC-content-gear test 7.)*
9. `Scores_VlogLadder_BothAllocations` — pins **both** rows explicitly, by *stated allocation*, never
   by "the best":
   * **intuitive** (`C6 V0 P0 E6` / `C6 V1 P0 E6` / `C6 V3 P0 E6`): sumPermille **7050 / 7400 / 8200**,
     S **21 / 22 / 25**, M **1.082 / 1.168 / 1.450**;
   * **optimal** (`C3 V3 P0 E6` / `C4 V2 P1 E6` / `C6 V3 P0 E6`): sumPermille **7325 / 7550 / 8200**,
     S **22 / 23 / 25**, M **1.168 / 1.258 / 1.450**;
   * plus `C5 V2 P0 E6` at Standard also yields **7550** (the documented tie).
   *The test asserts the exact allocations named above — it must NOT search for a maximum, or it would
   silently absorb a future `EffortYield` retune instead of failing on it.*
10. `Scores_TutorialLadder_BothAllocations` — same structure:
    * **intuitive** (`C0 V6 P6 E0` / `C1 V6 P6 E0` / `C3 V6 P6 E0`): **7050 / 7300 / 7975**,
      S **21 / 22 / 24**;
    * **optimal** (`C1 V3 P6 E2` / `C3 V3 P5 E2` / `C3 V4 P6 E2`): **7225 / 7600 / 8250**,
      S **22 / 23 / 25**;
    * and the cross-format identity: **optimal S is 22 / 23 / 25 for Vlog and Tutorial alike**, so
      `S(Premium) − S(Scrappy) == 3` on both. *Pins the corrected §6.1b claim; the old +4/+3
      asymmetry must fail this test.*
11. `BudgetOutcome_SelectBoundaries` — Premium: `u = 0.0 → 0`, `0.1499 → 0`, `0.15 → 1`, `0.4999 → 1`, `0.5 → 2`, `0.999999 → 2`. Standard: `0.2499 → 0`, `0.25 → 1`. Scrappy: any `u → 0`.
12. `BudgetOutcome_ExpectedReachExact` — `Σ p·(1+pct/100)` = **1.000 / 1.0375 / 1.270**.
13. `BudgetStream_IsDisjointAndAlwaysDrawn` — `budgetSeed(s,i) ∉ {postSeed, craftSeed, cardSeed, hypeSeed}(s,j)` for all `i,j ∈ 0..999`; publishing at the same `postIndex` with Scrappy vs Premium leaves `RngFactor` **bit-identical**.
14. `LegacyPath_BitIdenticalWithBudgetStream` — a golden seed/state via `TryPublishPost(topicId)`: `Creativity/Freshness/Visuals/ScoreSum/RngFactor/BoostBonusPercent/TotalLikesTarget` bit-identical to pre-Spec-A values. *(The C15/F12 companion — never delete.)*
15. `Publish_ChargesExactlyOnce_EventOrderPinned` — Vlog+Premium from $200: cash **120**, one `CashChanged(120, −80)` observed **before** `PostPublished`.
16. `Publish_InsufficientFunds_ChangesNothing` — cash 79, Vlog+Premium → `Success == false`, `Reason == InsufficientFunds`, `Shortfall == 1`, cash 79, `NextPostIndex`/`Posts`/`RecentTopicIds`/`RecentCardIds` untouched, zero events.
17. `Softlock_FreePathAtZeroCashWithBillOverdue` — cash **0**, `BillArrears = 40`, consequence week active: `TrySetConcept("cooking","vlog")` true, `TrySetBudgetTier("budget_scrappy")` true, `CurrentCost == 0`, publish **succeeds**, cash still 0, and the piece's likes > 0. **The plan's Phase-5 acceptance test, written now.**
18. `BudgetDowngrade_TrimsHighestFirst` — budget 15 with allocation **C6 V3 P0 E6** (spent 15), switch
    to Scrappy (budget 12). Trim rule: remove one point at a time from the category with the most
    points, ties broken to the **lower** `ScoreCategory` index (C=0, F=1, V=2, P=3, E=4). Trace:
    `C6/E6 tie → C5` · `E6 unique max → E5` · `C5/E5 tie → C4`. Result **C4 V3 P0 E5**,
    `EffortSpent == 12`, exactly one `ScoresChanged`.
    *(Corrects a previously stated expectation of `C5 V3 E4`, which trimmed E first and contradicted
    this spec's own §8 tie rule — self-caught by the architect at revision 1 and independently
    re-traced by the orchestrator. The §8 rule itself is unchanged and correct.)*

## 11. Implementation order (each step leaves the project compiling and green)

1. `BudgetTierDef` / `BudgetTierCatalog` / `BudgetRng` / `BudgetOutcome` / `EffortModifiers.Plus` + tests 1, 3, 6, 11, 12, 13. *(pure, nothing wired)*
2. `FormatDef.BaseCostCash` appended-optional param + `CreationCost` + `CostValidation` + tests 4, 5.
3. `CreationSession.BudgetTier` / `TrySetBudgetTier` / `CurrentCost` / downgrade trim + tests 7, 8, 9, 10, 18.
4. `PublishBlockReason.InsufficientFunds`; `CreationPlan.BudgetTierId`; facade ctor tail; the spend-then-publish order; the budget draw in `BuildAndRegisterPiece` and its composition into `boost` + tests 14, 15, 16, 17.
5. `ContentPiece.BudgetTierId` / `BudgetOutcomeIndex` + codec keys (rides Spec D's v6) + round-trip assertion.
6. `BudgetTierSO` / `BudgetTierCatalogSO` + the 3 assets + `FormatSO._baseCostCash` on the 5 format assets + `GameBootstrap` wiring **in both `ContinueGame()` and `StartNewGame()`** (the S3.2b defect class) + test 2.
7. Presentation per §9.

## 12. FLAGS — for orchestrator ruling

1. **F-A1 — "break even at Scrappy" is arithmetically impossible.** Scrappy costs $0, so it can only
   profit (**+$29/post** intuitive, **+$32** optimal, at 200 followers). I read the plan's intent as
   "the cheapest path sustains itself" and put break-even at **Standard** (**+$8.25** intuitive,
   **+$10.50** optimal). Confirm, or move Standard to $30 to make it exactly neutral early.
   *(Numbers updated at revision 1; the ruling asked for is unchanged.)*
2. **F-A2 — Premium's downside is a 50 % chance of −10 % reach.** That is a harsher shape than "a
   shot at a bigger post" strictly implies. It is what makes the bet a bet (§6.4.2). Softening lever:
   `{150,350,500} → {+120,+40,0}` costs the design its teeth and raises E[reach] to 1.32.
3. **F-A3 — Premium stops being a cash gamble somewhere above ~40 000 followers** (a flat $80 against
   a $3 136 baseline). Same shape as SPEC-money-gear F1's "gear is an early/mid sink"; recommend
   accepting rather than scaling costs with followers, which would read as punishment.
4. **F-A4 — `EffortModifiers.Plus` is a new composition point.** Alternative was passing two
   modifier objects everywhere. `Plus` is cheaper and testable; it does mean a future "effect source"
   must remember to compose. Recommend accepting.
5. **F-A5 (RE-FOUNDED at revision 1) — budget grants no `CategoryCapBonus`, and the consequence is a
   gear↔money synergy, not a format asymmetry.** *The original F-A5 claimed Premium was worth +4 S on
   Vlog and +3 S on Tutorial "because Tutorial's V/P are already capped at 6". That is **withdrawn**:
   under optimal play Premium is +3 S on both formats and no format-dependence exists (§6.1b).* The
   real consequence of the no-cap-bonus decision is temporal: at stock caps (all 6, Σ 24) Premium's 15
   points already spread comfortably, so its extra points buy only the shallow end of the yield curve.
   Once **gear** raises caps (all-T1: C6 V8 P7 E6, Σ 27, budget 18 with Premium), those same purchased
   points reach further up the curve. **Money and gear compound in the intended direction — gear buys
   the room, money fills it** — and neither line can do the other's job. Flagging because this
   sequencing (gear-before-Premium is worth more than Premium-before-gear) is real, unspecified by the
   plan, and a live tuning consideration for the Phase-5 re-measure.
6. **F-A6 — one new save key pair on `ContentPiece`** (`budgetTierId`, `budgetOutcomeIndex`). Purely
   for attribution and the day summary. Droppable if Spec D wants a smaller v6.
7. **F-A7 — Spec B must defer bill charges while a creation session is active** (§3 guard 2). If
   Spec B declines, `InsufficientFunds` at publish becomes reachable and needs UI copy.
8. **F-A8 — `SimulationFacade` ctor reaches 19 optional params.** Third spec to flag
   `SimulationConfigBundle`; still recommending it as a follow-up plan, not now.
9. **F-A9 (NEW at revision 1) — the intuitive allocation is a full point of S worse than the optimal
   one, and I am keeping the gap.** Discovered at the Phase-1 gate by exhausting the allocation space.
   Worth **+7.2 %–7.9 % likes** at five of six cells. Ruling taken and justified in §6.1c: **keep it,
   cost the economy on the pessimistic (intuitive) play, pin both ladders in tests 9/10, and never
   signpost it in UI** — the exact live preview already makes it discoverable in seconds at zero risk,
   which is the best available shape for hidden depth. Rejected alternatives: re-basing every table on
   optimal play (makes the economy optimistic and mis-prices the first-time player's experience), and
   flattening `EffortYield` (touches a table pinned by shipped tests and by all of SPEC-content-gear's
   cap/point grid). **Orchestrator accepted the keep-and-don't-signpost ruling; the human may overturn
   it — it is a taste call about hidden depth, not an arithmetic one.**

## 13. Out of scope

Income, hustles, bills, the day summary (Spec B) · energy removal, sleep, the time model (Spec C) ·
the v6 migration itself (Spec D) · budget tiers that alter caps or stage ticks · a 4th tier · refunds
or partial spends · IAP · sponsorship contracts · per-format unlock gating · gear price changes
(human-approved, SPEC-money-gear §3).

---
SPEC END (A)
