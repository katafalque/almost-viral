# SPEC-economy-income.md — Early-game income & pressure (PLAN-economy-pacing-v2, Spec B)

**Status:** ready for implementer. **Owns:** side hustles (data shape, hours→cash, the daily cap),
the weekly bill cycle, arrears and the consequence week, the no-game-over guarantees, and the 7-day
opening narrative. **Does not own:** creation costs (Spec A — read first), energy removal / the time
model / the day-summary toast (Spec C), the v6 migration (Spec D). **Adds ZERO RNG draws.**

*(Architect-authored 2026-08-26. Orchestrator rulings: see §11 FLAGS.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| 1 tick = 3 in-game hours; `TicksPerGameDay = 8`; shipped `RealSecondsPerGameDay = 32` | `DayCycleConfig`, `BalanceConfig.asset`, SPEC-content-pacing §2 |
| `GameClock.AdvanceTicks(n)` ignores `IsPaused`, fires `Ticked` per tick and `DayAdvanced` on each boundary, clamps to 64 | `GameClock.cs:83-99` |
| A creation session costs 3 ticks = 9 in-game hours, one per stage commit | SPEC-content-pacing §3 |
| `Wallet.TrySpend` is all-or-nothing; `Cash < 0` is hard-corruption H9 | `Wallet.cs:34-42`, SPEC-money-gear §5.4 |
| `PostSimulator` credits cash then followers at each post-day boundary, in `PublishTickAbsolute` then `PostIndex` order | SPEC-money-gear §2.3 |
| Burnout composes into `S_eff` through the single `PacingService.ApplyBurnout` funnel; no new multiplicand, zero RNG | `PacingService.cs:115-120` |
| POCO lists (not dictionaries) are the `GameState` idiom; `masteryXp` is the precedent for a keyed sub-list | `GameState.cs:92`, `SaveCodec.cs:72-86` |

## 1. Goal

You are broke and it is funny. Rent is forty dollars a week and a café shift pays twenty-four, so the
week is a series of small, stupid, real decisions: walk a dog for three hours or spend those three
hours filming; sell the guitar you never learned or keep it and post scrappy for another week. Nothing
here can kill you — miss the rent and you get a week of instant noodles, a slightly worse algorithm
and some very funny comments, not a game over. And every one of these choices quietly stops mattering
as your posts start paying: a café shift is 83 % of a post's income at a hundred followers and 7 % of
it at four thousand. The bridge burns itself behind you.

## 2. Side hustles

### 2.1 Data (SO catalog, `TopicSO`/`GearSO` idiom)

```
Game.Core.Economy:
  sealed class HustleDef {
      string Id, DisplayName;
      int    Ticks;                 // in-game hours = Ticks × 3
      long   Pay;                   // flat, integer, never scaled — see §2.3
      int    MaxUses;               // 0 == unlimited
      long[] PayLadder;             // empty == flat Pay; else Pay for use #0,#1,… (finite hustles)
      int    MinFollowers, MaxFollowers;   // 0 == unbounded (EventDef.cs:17-18 precedent)
      int    FlavorLineCount;       // Phase 3 authors the strings; this is the SLOT COUNT
  }
  sealed class HustleCatalog { TryGet(id, out def); IReadOnlyList<HustleDef> All; }
Game.Data: HustleSO + HustleCatalogSO
Assets: Assets/_Game/Data/Hustles/Hustle_{Cafe,DogWalk,SellStuff}.asset + HustleCatalog.asset
```

### 2.2 The three launch hustles

| Id | Display | Ticks (hours) | Pay | Uses | $/tick | Flavor slots |
|---|---|---|---|---|---|---|
| `hustle_cafe` | Café shift | **3 (9 h)** | **$24** | ∞ | 8.00 | **10** |
| `hustle_dogwalk` | Dog walking | **1 (3 h)** | **$7** | ∞ | 7.00 | **8** |
| `hustle_sellstuff` | Sell something you own | **1 (3 h)** | ladder **$20, $15, $10, $5** | **4** | 20→5 | **8** (one per rung + 4 generic) |

**Why these three, exactly:**
* **Café = 3 ticks = 9 hours = exactly one creation session.** That is the dilemma engine of the
  whole early game: a shift and a post cost *the same day*. It is the highest $/tick of the unlimited
  hustles, which is the reward for committing a whole block instead of nibbling.
* **Dog walk = 1 tick.** The filler: it fits in the gap a café shift wouldn't, at a slightly worse
  rate. Lets a player top up $7 toward a $25 Standard post without burning the day.
* **Sell your stuff = finite by construction.** A declining ladder ($20/$15/$10/$5, $50 lifetime)
  that permanently runs dry. The classic broke move, and it **fades without any decay curve** — a
  designer cannot accidentally make it a grind because there are only four of them.

**Flavor lines are DATA, not copy.** Phase 3 authors `FlavorLineCount` strings per hustle into
`HustleSO._flavorLines` (a `List<string>`); this spec fixes only the slot counts above and the
rotation rule in §2.4.

### 2.3 Pay is flat forever — that IS the fade

No follower scaling, no multipliers, no upgrades. A café shift is $24 at 100 followers and $24 at
100 000. Measured against §6's Vlog/Scrappy income:

| Followers | Scrappy post income | Café shift | Shift as % of a post |
|---|---|---|---|
| 100 | `RHA(1.082·300) = 325` likes → `325·62 195 = 20 213 375` → **$20** | $24 | **120 %** |
| 200 | **$29** | $24 | **83 %** |
| 4 000 | **$344** | $24 | **7 %** |
| 40 000 | **$3 136** | $24 | **0.8 %** |

At 100 followers a shift out-earns a post; by 4 000 it is a rounding error. The bridge is
self-dismantling, with zero code and zero balance curve. **This is the single most important tuning
property in this spec — do not make hustle pay scale.**

### 2.4 Rules, all deterministic (zero RNG)

* **Time first, money second.** `HustleService.TryWork(id)` advances `clock.AdvanceTicks(def.Ticks)`
  and **then** credits `Pay`. You are paid at the end of the shift, so any post-day boundary crossed
  during the shift lands *before* the wage — pinned, testable, and it is why the §7 ledger's tick-13
  row reads `+$4 post, then +$24 shift`.
* **Daily cap: `HustleConfig.MaxTicksPerDay = 4` (12 in-game hours).** "You can only work so much in
  a day." Enforced against the day the hustle *starts* (`clock.CurrentDay`), so a shift may spill past
  midnight and still be charged to the day it began. This cap is what makes §4's coverage guarantee a
  bounded number instead of an infinite faucet.
* **Rejections mutate nothing and advance no ticks:** cap exceeded, `MaxUses` exhausted, follower
  window unmet, unknown id. `TryWork` returns a `HustleResult { Success, Reason, Paid, TicksSpent,
  FlavorIndex }`.
* **Flavor rotation is a saved counter, not a draw.** Each hustle keeps `FlavorIndex`, incremented
  modulo `FlavorLineCount` on every successful use. Deterministic by construction; offline catch-up
  and save/load reproduce the same line. **No RNG stream is added anywhere in this spec.**
* **No hustling inside a creation session.** `HustleService.TryWork` returns
  `Reason.CreationInProgress` when `Facade.Creation != null` — the modal owns the clock.

## 3. Bills

### 3.1 Data

```
Game.Core.Economy:
  sealed class BillConfig {
      int  DaysPerBillCycle      = 7;      // 56 ticks
      int  FirstBillDay          = 7;      // a full grace week on a fresh save
      int  ConsequenceDays       = 7;
      int  ConsequencePermille   = 900;    // −10 % on S_raw during a consequence week
      int  CoverageMarginPermille = 1250;  // §4's validated guardrail
      BillTier[] Tiers;                    // ascending by MinFollowers
      static BillConfig Default();         // frozen fixture (project policy F3)
  }
  readonly struct BillTier { int MinFollowers; long Amount; string Id; }
Game.Data: BillConfigSO + Assets/_Game/Data/BillConfig.asset
```

| Tier | MinFollowers | Amount | Id (flavor key) |
|---|---|---|---|
| 0 | 0 | **$40** | `bill_room_and_wifi` |
| 1 | 2 000 | **$80** | `bill_better_internet` |
| 2 | 10 000 | **$130** | `bill_actual_studio` |

The tier is resolved **at the moment the bill fires**, from `state.Followers`. Amounts are flat within
a tier — the ladder exists so the bill stays *felt* a little longer, and it stops at $130 because
that is the largest amount §4's guardrail permits.

### 3.2 The cycle

Evaluated on `clock.DayAdvanced` (an existing, tested boundary — the `MilestoneService` precedent):

```
if (day < cfg.FirstBillDay) return;
if (day - state.LastBillDay < cfg.DaysPerBillCycle) return;      // LastBillDay starts at 0
if (facade.Creation != null) { _deferred = true; return; }        // Spec A §3 guard 2 — never mid-shoot

long tier = TierAmountFor(state.Followers);
long due  = tier + state.BillArrears;

if (wallet.TrySpend(due)) {
    state.BillArrears = 0;
    state.ConsequenceUntilDay = -1;                // paying always ends the consequence week
    state.LastBillDay = day;
    BillPaid?.Invoke(due, tier);
} else {
    state.BillArrears = Math.Min(due, tier);       // ROLLS OVER ONCE — the clamp, see §3.3
    state.ConsequenceUntilDay = day + cfg.ConsequenceDays;
    state.LastBillDay = day;
    BillMissed?.Invoke(due, state.BillArrears);
}
```
The deferred flag is **in-memory only and self-healing**: the creation session is never persisted, so
if the app dies mid-session `LastBillDay` was never advanced and the next `DayAdvanced` (or the
offline catch-up's replay of it) charges the bill normally. No save key, no reconciliation code.

### 3.3 Arrears can never compound — the no-death-spiral clamp

`BillArrears = min(due, tierAmount)`. Missing twice in a row at tier 0 leaves arrears at **$40**, not
$80: the oldest bill is forgiven (flavor: *"your landlord has stopped asking, which is somehow worse"*).
The maximum you can ever owe at once is therefore `tierAmount + BillArrears = 2 × tierAmount`, i.e.
**$80 / $160 / $260**, and §4 shows every one of those is a few shifts.

### 3.4 The consequence week — pressure, never punishment

While `day <= state.ConsequenceUntilDay`:
* **Score malus `ConsequencePermille = 900`, composed through the existing burnout funnel — no new
  multiplicand, no new RNG:**
  ```
  permille = (Pacing?.NextPostScorePermille ?? 1000) * consequencePermille / 1000   // integer, floor
  S_eff    = PacingService.ApplyBurnout(S_raw, permille, cfg.MinEffectiveScoreSum)
  ```
  Stored in the existing `ContentPiece.BurnoutPermille` (now "combined score permille", exactly as
  `BoostBonusPercent` is combined attribution). The new `ContentPiece.WasConsequenceWeek` bool keeps
  it recoverable.
* **Worked malus values** (`MinEffectiveScoreSum = 5`, `R = 300`, no trend/boost/hype):

  | S_raw | k | permille | S_eff | M | likes | Δ vs clean |
  |---|---|---|---|---|---|---|
  | 21 | 0 | `1000·900/1000 = 900` | `RHA(18.9)` = **19** | `0.2+0.002·361` = **0.922** | `RHA(276.6)` = **277** | **−14.8 %** (vs 325) |
  | 25 | 0 | 900 | `RHA(22.5)` = **23** | `0.2+0.002·529` = **1.258** | `RHA(377.4)` = **377** | **−13.2 %** (vs 435) |
  | 21 | 1 | `650·900/1000 = 585` | `RHA(12.285)` = **12** | `0.2+0.002·144` = **0.488** | `RHA(146.4)` = **146** | −55.1 % |
  | 8 | 2 | `400·900/1000 = 360` | `RHA(2.88) = 3 → max(5,3)` = **5** | **0.250** | **75** | floor holds |
* **No other effect.** No cash penalty, no follower loss, no blocked actions, no forced screen. The
  room gets a noodle prop and the feed gets mood-flavored comments (Phase 3/4).
* **Ends early the moment you pay.** Paying the arrears from the Bills view clears
  `ConsequenceUntilDay` immediately — the player is never told to wait out a punishment.

### 3.5 No game over — enumerated guarantees

| # | Guarantee | Enforcement |
|---|---|---|
| N1 | Cash never goes negative | bills use `Wallet.TrySpend` (all-or-nothing) and never partial-charge; H9 already hard-fails a negative `cash` on load |
| N2 | You can always make content | Spec A G1–G4: Vlog + Scrappy = **$0**, and there is no cash check on the create-entry path |
| N3 | Debt is bounded | §3.3 clamp: `BillArrears ≤ tierAmount`, forever |
| N4 | The malus is bounded and floored | `ConsequencePermille` is a single flat 900; `MinEffectiveScoreSum = 5` floors `S_eff`; the consequence never stacks with itself |
| N5 | No lose state exists | there is no code path that sets a "game over", ends the run, or blocks input on money grounds — asserted by test 16 |

## 4. GUARDRAIL: bills never exceed what hustles alone can cover (the arithmetic)

**Definition used** (the plan's own wording): *hustle income achievable in a week using only the hours
the player would otherwise spend creating*. A creation session is **3 ticks/day** (SPEC-content-pacing
§3), so the honest budget is **21 ticks/week**.

```
WeeklyCeilingFromCreationHours(hustles, dayCycle) =
    max over unlimited hustles h of  ( floor(3 / h.Ticks) * h.Pay )  * 7
```
* Café: `floor(3/3) = 1` shift/day × $24 = $24/day → **$168/week**
* Dog walk: `floor(3/1) = 3` walks/day × $7 = $21/day → **$147/week**
* Sell-stuff is **excluded** — finite-stock hustles cannot be a sustainable coverage source, so
  excluding them biases the guardrail conservative (correct direction).

**Ceiling = $168/week.** Against the largest bill in the catalog:

| Check | Arithmetic | Verdict |
|---|---|---|
| Max single bill vs ceiling | `$130 × 1.25 (margin) = $162.50 ≤ $168` | ✅ 1.29× headroom |
| Max *possible debt* (bill + arrears, tier 2) vs ceiling | `$260 ≤ $168 + $168` (two weeks) | ✅ clears in 11 café shifts |
| Tier 0 (the phase this plan is about) | `$40` = **1.67 café shifts**, or 5 ticks of work | ✅ trivially coverable |
| Tier 0 max debt | `$80` = 3.33 shifts = 10 ticks = **half a week's creation hours** | ✅ |
| Full daily cap (4 ticks/day) reading | `1 café + 1 walk = $31/day → $217/week` | ✅ 1.67× the largest bill |

**Enforced in code, not just asserted here:**
```
Game.Core.Economy.BillCoverage {
    long WeeklyCeilingFromCreationHours(HustleCatalog h, DayCycleConfig d);
    bool IsCovered(BillConfig b, HustleCatalog h, DayCycleConfig d);   // max tier × margin ≤ ceiling
}
```
`BillConfigSO.OnValidate` logs an error when `IsCovered` is false, and `DataValidationTests` pins it
(test 12). A designer who raises rent to $200 gets a red test before a player gets a wall.

## 5. Save additions (Spec D owns the v6 bump — this is the key list)

| Owner | Key | Type | Read rule | Default |
|---|---|---|---|---|
| `GameState` | `billArrears` | long | `TryGet` | `0` |
| `GameState` | `lastBillDay` | int | `TryGet` | `0` (= "never billed"; the grace week is `FirstBillDay`) |
| `GameState` | `consequenceUntilDay` | int | `TryGet` | `-1` (`ConsequenceNever`, mirrors `PivotNeverAnnounced`) |
| `GameState` | `hustleDayIndex` | int | `TryGet` | `-1` |
| `GameState` | `hustleTicksUsedToday` | int | `TryGet` | `0` |
| `GameState` | `hustles` | array of `{id, uses, flavorIndex}` | `TryGet` | `[]` — **exactly the `masteryXp` shape**: POCO list, written sorted ascending by `id` ordinal, entries with `uses == 0 && flavorIndex == 0` skipped |
| `ContentPiece` | `wasConsequenceWeek` | bool | `TryGet` | `false` |

Write position: the five `GameState` scalars go in the scalar block after `lastPivotAnnounceTick`;
`hustles` goes in the array block after `masteryXp`; `wasConsequenceWeek` goes in the post tail after
Spec A's `budgetOutcomeIndex`, before `daysCompleted`. **Soft validation:** `billArrears < 0` →
clamp to 0, warn `bill-arrears-clamped`; `hustleTicksUsedToday` outside `[0, MaxTicksPerDay]` → clamp,
warn `hustle-ticks-clamped`; an unknown hustle id → **kept verbatim, inert** (S9 semantics, the
`ownedGearIds` precedent — never destroy a record because an asset was renamed).

## 6. Core API

```
Game.Core.Economy:
  sealed class HustleService {
      HustleService(GameState state, GameClock clock, Wallet wallet, HustleCatalog catalog,
                    HustleConfig cfg, Func<bool> isCreationActive);
      IReadOnlyList<HustleDef> Available { get; }        // follower window + uses remaining
      int  TicksRemainingToday { get; }
      long PayFor(string hustleId);                      // next rung of the ladder
      int  UsesRemaining(string hustleId);               // int.MaxValue when unlimited
      HustleResult TryWork(string hustleId);
      event Action<HustleDef, long, int> HustleWorked;   // def, paid, flavorIndex
  }
  enum HustleBlockReason { None, UnknownHustle, DailyCapReached, Exhausted, FollowerWindow, CreationInProgress }

  sealed class BillService {
      BillService(GameState state, GameClock clock, Wallet wallet, BillConfig cfg, Func<bool> isCreationActive);
      long CurrentTierAmount { get; }   long AmountDue { get; }   int DaysUntilDue { get; }
      bool IsInArrears { get; }         bool IsConsequenceWeek { get; }
      int  ConsequencePermille { get; } // 1000 when clear, cfg.ConsequencePermille while in a consequence week
      bool TryPayNow();                 // the Bills-view button; clears the consequence week on success
      event Action<long, long> BillPaid;      // amountPaid, tierAmount
      event Action<long, long> BillMissed;    // amountDue, arrearsAfter
      event Action<int> ConsequenceWeekChanged; // untilDay, -1 == ended
  }

SimulationFacade: ctor gains  HustleCatalog hustles = null, HustleConfig hustleCfg = null,
                              BillConfig bills = null    // appended LAST; all null ⇒ services null,
                                                         // ConsequencePermille reads 1000, zero behaviour change
  public HustleService Hustles { get; }   public BillService Bills { get; }
  forwarded events: HustleWorked, BillPaid, BillMissed, ConsequenceWeekChanged
```
`BuildAndRegisterPiece` change is **one line**: `int permille = (Pacing?.NextPostScorePermille ?? 1000)
* (Bills?.ConsequencePermille ?? 1000) / 1000;` — evaluated in the same place, after the `u5` draw, so
the RNG stream is byte-identical (the burnout/trend/boost precedent).

**Construction order is pinned** (extending the existing chain): `BillService` is constructed **after**
`MasteryService` and subscribes `clock.DayAdvanced` last, so a bill charge's `CashChanged` always lands
after that tick's post payouts — you are billed out of money you have already been paid.

## 7. ★ THE 7-DAY NARRATIVE — day 1 broke → first real production ★

**Setup.** Fresh save: followers **100**, cash **$60**, clock tick **2** (Day 0, 06:00).
8 ticks/day, 3 h/tick, 32 real s/day. Topic **cooking** (`audienceScale 1.00`), format **Vlog** all
week (Strong affinity 1150, so S is Spec A §6.1's Vlog ladder). Rent tier 0 = **$40**, first due at
the **day-7 boundary (tick 56)**. `qB(21) = 0.88`, `qB(22) = 0.893333…`, `qB(25) = 0.933333…`;
`convRate(F) = 500/(5000+F)`; `rate(F) = 60 000 + ⌊90 000F/(F+4000)⌋`.

**The four posts:**

| Post | Published | Tier | Cost | F@pub | R | S/M | outcome | likes | `SplitDaily` (first 6) |
|---|---|---|---|---|---|---|---|---|---|
| **A** | t5 (D0 15:00) | Scrappy | $0 | 100 | **300.0** | 21 / 1.082 | — | `RHA(324.6)` = **325** | 68, 88, 54, 36, 24, 17 |
| **B** | t21 (D2 15:00) | Standard | $25 | 113 | `45.2+40+233.8632078801623` = **319.0632078801623** | 22 / 1.168 | miss ×1.00 | `RHA(372.66582680402957)` = **373** | 78, 101, 62, 41, 28, 19 |
| **C** | t39 (D4 18:00) | **Premium** | **$80** | 136 | `54.4+40+256.56188337319322` = **350.9618833731932** | 25 / 1.450 | **solid ×1.40**, on-trend **×1.45** | `RHA(1033.0563037089942)` = **1033** | 217, 279, 170, 114, 78, 54 |
| **D** | t53 (D6 15:00) | Standard | $25 | 167 | `66.8+40+284.3026556330419` = **391.1026556330419** | 22 / 1.168 | **hit ×1.15** | `RHA(525.3290870462999)` = **525** | — (first payout t61, past day 7) |

### 7.1 The ledger

| Tick | Clock | Action | Cash before → after | Followers | What was being chosen between |
|---|---|---|---|---|---|
| 2 | D0 06:00 | wake, tap `[+]` | 60 | 100 | — |
| 3,4,5 | 09:00→15:00 | 3 commits; **Scrappy, $0** | 60 | 100 | Standard ($25) would leave $35 — not enough for anything else. Take the free one. |
| 5 | D0 15:00 | **publish A** | 60 → **60** | 100 | |
| 6 | D0 18:00 | dog walk (1 tick) | 60 → **67** | 100 | |
| 10 | D1 06:00 | **DILEMMA 1** → café shift (3 ticks) | | | see §7.2 |
| 13 | D1 15:00 | A day 1: `68·62 195 = 4 229 260` → **+$4** (carry 229 260); followers `68·(500/5100)·0.88 = 5.866666…` → **+5** | 67 → **71** | 100 → **105** | |
| 13 | D1 15:00 | …then the shift pays | 71 → **95** | 105 | **A whole game-day passed with no new post.** |
| 18,19,20,21 | D2 06:00→15:00 | begin creation B, 3 commits | 95 | 105 | |
| 21 | D2 15:00 | A day 2: rate `60 000+⌊9 450 000/4105⌋ = 62 302`; `88·62 302 + 229 260 = 5 711 836` → **+$5** (carry 711 836); followers `88·(500/5105)·0.88 = 7.584720861900098 + 0.866666… = 8.451387…` → **+8** | 95 → **100** | 105 → **113** | |
| 21 | D2 15:00 | **publish B — Standard, −$25** | 100 → **75** | 113 | $25 now, or bank toward the $80 Premium the trend forecast is pointing at? Took the sure upgrade. |
| 29 | D3 15:00 | A day 3: rate `62 472`; `54·62 472 + 711 836 = 4 085 324` → **+$4** (carry 85 324); followers `54·(500/5113)·0.88 = 4.647024760414 + 0.451387… = 5.098412…` → **+5** | 75 → **79** | 113 → **118** | |
| 29 | D3 15:00 | B day 1: rate `62 578`; `78·62 578 = 4 881 084` → **+$4** (carry 881 084); followers `78·(500/5118)·0.893333… = 6.807343896834712` → **+6** | 79 → **83** | 118 → **124** | |
| 29→30 | D3 15:00→18:00 | **sell the guitar** (rung 1) | 83 → **103** | 124 | Keep it and post again tomorrow, or sell it and afford Premium when the trend lands? |
| 30→33 | D3 18:00→D4 09:00 | café shift (3 ticks; **4/4 daily ticks used, charged to D3**) | 103 → **127** | 124 | |
| 36 | D4 09:00 | tap `[+]`; Concept commit → t37 | 127 | 124 | |
| 37 | D4 12:00 | A day 4: rate `62 706`; `36·62 706 + 85 324 = 2 342 740` → **+$2**; followers `36·(500/5124)·0.88 = 3.0913348946 + 0.098412… = 3.189747…` → **+3** | 127 → **129** | 124 → **127** | the ka-ching mid-session |
| 37 | D4 12:00 | B day 2: rate `62 769`; `101·62 769 + 881 084 = 7 220 753` → **+$7** (carry 220 753); followers `101·(500/5127)·0.893333… = 8.79916780531 + 0.807343… = 9.606511…` → **+9** | 129 → **136** | 127 → **136** | |
| 38 | D4 15:00 | **DILEMMA 2** → Production commit at **PREMIUM** | 136 | 136 | see §7.3 |
| 39 | D4 18:00 | Polish commit; **publish C — −$80** | 136 → **56** | 136 | |
| 42→45 | D5 06:00→15:00 | café shift | | | forced by the $80 — this is what the Premium cost |
| 45 | D5 15:00 | A day 5: rate `62 959`; `24·62 959 + 342 740 = 1 853 756` → **+$1**; followers `24·(500/5136)·0.88 = 2.05607476 + 0.189747… = 2.245821…` → **+2** | 56 → **57** | 136 → **138** | |
| 45 | D5 15:00 | B day 3: rate `63 001`; `62·63 001 + 220 753 = 4 126 815` → **+$4** (carry 126 815); followers `62·(500/5138)·0.893333… = 5.38990527617 + 0.606511… = 5.996416…` → **+5** | 57 → **61** | 138 → **143** | |
| 45 | D5 15:00 | …shift pays | 61 → **85** | 143 | |
| 45→46 | 15:00→18:00 | dog walk (4/4 used) | 85 → **92** | 143 | |
| 47 | D5 21:00 | **C day 1**: rate `63 106`; `217·63 106 = 13 694 002` → **+$13** (carry 694 002); followers `217·(500/5143)·0.933333… = 19.6901938` → **+19** | 92 → **105** | 143 → **162** | the Premium starts paying |
| 50,51,52,53 | D6 06:00→15:00 | creation D, 3 commits | 105 | 162 | |
| 53 | D6 15:00 | A day 6: rate `63 503`; `17·63 503 + 853 756 = 1 933 307` → **+$1**; followers `17·(500/5162)·0.88 = 1.44905075552 + 0.245821… = 1.694872…` → **+1** | 105 → **106** | 162 → **163** | |
| 53 | D6 15:00 | B day 4: rate `63 523`; `41·63 523 + 126 815 = 2 731 258` → **+$2** (carry 731 258); followers `41·(500/5163)·0.893333… = 3.5470333785 + 0.996416… = 4.543450…` → **+4** | 106 → **108** | 163 → **167** | |
| 53 | D6 15:00 | **publish D — Standard, −$25** | 108 → **83** | 167 | $25 now leaves $83 — rent is $40 in one day. Affordable, so: post. |
| 55 | D6 21:00 | C day 2: rate `63 606`; `279·63 606 + 694 002 = 18 440 076` → **+$18** (carry 440 076); followers `279·(500/5167)·0.933333… = 25.198374296 + 0.690193… = 25.888568…` → **+25** | 83 → **101** | 167 → **192** | |
| **56** | **D7 00:00** | **★ RENT DUE — $40 ★** paid automatically | 101 → **$61** | **192** | |

**Books balance (the auditor's check):** start **60** + hustles **106** (`7+24+20+24+24+7`) + post income
**65** (`A 4+5+4+2+1+1 = 17`, `B 4+7+4+2 = 17`, `C 13+18 = 31`) − spend **130** (`25+80+25`) − rent **40**
= **$61** ✅. Followers `100→105→113→118→124→127→136→138→143→162→163→167→192` ✅.

### 7.2 DILEMMA 1 — tick 10, D1 06:00, cash $67, 100 followers

**Option A — café shift (3 ticks, +$24).** Ends the day at $95, which is a Standard post *and* a
buffer against rent. **What you lose:** D1 produces no content. Post A is the only thing earning, and
a day with no post is a day of lost compounding — followers are the compounding variable, cash is not.
**Option B — post B today at Scrappy ($0).** Publishes at t13, starts earning a day earlier, adds
≈+29 followers over its life. **What you lose:** cash stays $67, so B is S 21 instead of S 22 — and
publishing at t13 puts the *next* post inside the 8-tick burnout window until t21, which is exactly
when the trend forecast said cooking would peak. You would be trading Wednesday's good post for
Tuesday's mediocre one.

Both are defensible; the narrative takes **A**, and the cost is visible in the ledger as an entire
empty game-day. *(This is the shape the plan asked for: "grinding hours you'd rather spend creating.")*

### 7.3 DILEMMA 2 — tick 38, D4 15:00, cash $136, 136 followers, cooking is trending and expires tonight

The player is mid-session, one commit from Production, with a ×1.45 trend multiplier on the table.
**Option A — Premium ($80).** S 25, and with the trend the post lands **1033 likes** — 2.7× what the
same post makes Scrappy and off-trend (`RHA(1.082·350.9618833731932) = 380`). **What you lose:** cash
drops to $56 with rent ($40) due in 2½ days, which forces D5 to become a hustle day; the week ends with
**3 posts + one hustle day instead of 4 posts**, and if the Premium roll had come up *overcooked*
(50 % — it did not here) the same $80 would have bought ×0.90 instead of ×1.40.
**Option B — Scrappy or Standard, keep the money.** Rent is never in doubt, D5 is a posting day, and
the week ends with 4 posts. **What you lose:** the best reach multiplier of the week, on the only day
it was available, on the topic you actually have. Trends do not wait.

Both are defensible; the narrative takes **A**, and the ledger shows the price paid at t42–45 (the
forced café shift) and again at t50 (post D is Standard, not Premium, because the wallet says so).

### 7.4 The Spender's Week — a reachable missed bill

*(This replaces an earlier §7.4 in full. The old version dropped tick 45's `+$5` of post payouts and
then proposed a Premium purchase that Spec A §3 guard 1 refuses — the branch was both mis-added and
unreachable. §3.4's malus table was verified correct at the Phase-1 gate and is NOT reworked.)*

**Same seven days, same four post slots, same cadence as §7.1 — one different money policy.** This
player always takes the best tier they can afford at the Production commit, and **never hustles**
("I'd rather be making things than walking dogs"). Every budget selection below is checked against
Spec A guard 1 at the moment of selection, and the refusals are shown.
Posts use §6.1a's intuitive allocations, exactly as §7.1 does, so the two weeks are comparable.
Budget outcomes: every Standard rolls **miss (×1.00, the 75 % branch)** — the unlucky-but-typical week.

**The four posts:**

| Post | Published | Tier taken | Cost | F@pub | R | S / M | k | likes | `SplitDaily` (first 6) |
|---|---|---|---|---|---|---|---|---|---|
| **A** | t5 (D0 15:00) | Standard | $25 | 100 | **300.0** | 22 / 1.168 | 0 | `RHA(350.4)` = **350** | 74, 95, 58, 38, 26, 18 |
| **B** | t21 (D2 15:00) | Standard | $25 | 114 | `45.6+40+234.89572154468884` = **320.4957215446889** | 22 / 1.168 | 0 | `RHA(374.33900276419656)` = **374** | 79, 101, 62, 41, 28, 19 |
| **C** | t39 (D4 18:00) | Standard | $25 | 138 | `55.2+40+258.44148273835606` = **353.64148273835605** | 22 / 1.168 | 0 | `RHA(413.0532518423999)` = **413** | 87, 112, 68, 45, 31, 21 |
| **D** | t53 (D6 15:00) | **Scrappy (forced)** | $0 | 157 | `62.8+40+275.65920989511669` = **378.4592098951167** | 21 / 1.082 | 0 | `RHA(409.4928…)` = **409** | first payout t61 — outside the week |

`qB(22) = 0.893333…`, `qB(21) = 0.88`. Boundaries: A at t13/21/29/37/45/53 · B at t29/37/45/53 ·
C at t47/55.

#### The ledger

| Tick | Clock | Action | Cash before → after | Followers | Guard check |
|---|---|---|---|---|---|
| 4 | D0 12:00 | Production commit | 60 | 100 | Premium $80 > $60 → **REFUSED (guard 1)**. Standard $25 → allowed. |
| 5 | D0 15:00 | **publish A — Standard, −$25** | 60 → **35** | 100 | |
| 13 | D1 15:00 | A d1: rate `62 195`; `74·62 195 = 4 602 430` → **+$4** (carry 602 430); followers `74·(500/5100)·0.893333… = 6.480686274509803` → **+6** | 35 → **39** | 100 → **106** | no hustle taken |
| 20 | D2 12:00 | Production commit | 39 | 106 | Premium $80 > $39 → **REFUSED**. Standard $25 → allowed. |
| 21 | D2 15:00 | A d2: rate `62 323`; `95·62 323 + 602 430 = 6 523 115` → **+$6** (carry 523 115); followers `95·(500/5106)·0.893333… = 8.310484397440919 + 0.480686… = 8.791170671950722` → **+8** | 39 → **45** | 106 → **114** | |
| 21 | D2 15:00 | **publish B — Standard, −$25** | 45 → **20** | 114 | |
| 29 | D3 15:00 | A d3: rate `62 493`; `58·62 493 + 523 115 = 4 147 709` → **+$4** (carry 147 709); followers `58·(500/5114)·0.893333… = 5.065832355625081 + 0.791170… = 5.857003027575803` → **+5** | 20 → **24** | 114 → **119** | |
| 29 | D3 15:00 | B d1: rate `62 600`; `79·62 600 = 4 945 400` → **+$4** (carry 945 400); followers `79·(500/5119)·0.893333… = 6.89327342579931` → **+6** | 24 → **28** | 119 → **125** | |
| 37 | D4 12:00 | A d4: rate `62 727`; `38·62 727 + 147 709 = 2 531 335` → **+$2** (carry 531 335); followers `38·(500/5125)·0.893333… = 3.311869918699187 + 0.857003… = 4.16887294627499` → **+4** | 28 → **30** | 125 → **129** | lands mid-session |
| 37 | D4 12:00 | B d2: rate `62 811`; `101·62 811 + 945 400 = 7 289 311` → **+$7** (carry 289 311); followers `101·(500/5129)·0.893333… = 8.795737539511667 + 0.893273… = 9.689010965310977` → **+9** | 30 → **37** | 129 → **138** | |
| 38 | D4 15:00 | Production commit | 37 | 138 | **★ Premium $80 > $37 → REFUSED (guard 1) ★** Standard $25 → allowed. *This is where the old §7.4 wrongly let the purchase through.* |
| 39 | D4 18:00 | **publish C — Standard, −$25** | 37 → **12** | 138 | |
| 45 | D5 15:00 | A d5: rate `63 001`; `26·63 001 + 531 335 = 2 169 361` → **+$2** (carry 169 361); followers `26·(500/5138)·0.893333… = 2.260282857748852 + 0.168873… = 2.429155804023842` → **+2** | 12 → **14** | 138 → **140** | **the row the old §7.4 dropped** |
| 45 | D5 15:00 | B d3: rate `63 043`; `62·63 043 + 289 311 = 4 197 977` → **+$4** (carry 197 977); followers `62·(500/5140)·0.893333… = 5.387808041504439 + 0.689011… = 6.076819006815416` → **+6** | 14 → **18** | 140 → **146** | **…and this one** |
| 47 | D5 21:00 | C d1: rate `63 169`; `87·63 169 = 5 495 703` → **+$5** (carry 495 703); followers `87·(500/5146)·0.893333… = 7.551496307812497` → **+7** | 18 → **23** | 146 → **153** | |
| 52 | D6 12:00 | Production commit | 23 | 153 | **★ Standard $25 > $23 → REFUSED (guard 1) ★** Scrappy $0 → **always allowed (G1–G4)**. |
| 53 | D6 15:00 | A d6: rate `63 315`; `18·63 315 + 169 361 = 1 309 031` → **+$1** (carry 309 031); followers `18·(500/5153)·0.88 = 1.560100135843198 + 0.429156… = 1.98925593986704` → **+1** | 23 → **24** | 153 → **154** | |
| 53 | D6 15:00 | B d4: rate `63 336`; `41·63 336 + 197 977 = 2 794 753` → **+$2** (carry 794 753); followers `41·(500/5154)·0.893333… = 3.552800879291476 + 0.076819… = 3.629619…` → **+3** | 24 → **26** | 154 → **157** | |
| 53 | D6 15:00 | **publish D — Scrappy, −$0** | 26 → **26** | 157 | the anti-softlock floor doing its job |
| 55 | D6 21:00 | C d2: rate `63 399`; `112·63 399 + 495 703 = 7 596 391` → **+$7** (carry 596 391); followers `112·(500/5157)·0.893333… = 9.700727… + 0.551496… = 10.252223…` → **+10** | 26 → **33** | 157 → **167** | |
| **56** | **D7 00:00** | **★ RENT DUE — $40. Cash $33. `Wallet.TrySpend(40)` REFUSES — nothing partial charged. ★** | **33 → 33** | **167** | |

*(Orchestrator note: the tick-53 B-day-4 row's fractional carry was corrected editorially at the
Phase-1 gate from `0.989256` to B's actual post-day-3 remainder `0.076819`, which moves that row from
+4 to +3 followers and the week's close from 168 to **167**. Cash, the books, all four guard refusals
and the rent miss are unaffected — the whole point of the section stands.)*

**State after the miss:** `BillArrears = min($40 + $0, $40) =` **$40** · `ConsequenceUntilDay = 7 + 7 =`
**14** · cash **$33** · one `BillMissed(40, 40)` raised · **no game over, no blocked action**.

**Books balance:** start **60** + post income **48** (`A 4+6+4+2+2+1 = 19`, `B 4+7+4+2 = 17`,
`C 5+7 = 12`, `D 0`) + hustles **0** − spend **75** (`25+25+25+0`) = **$33** ✅.
Followers `100→106→114→119→125→129→138→140→146→153→154→157→167` ✅.

**The day-7 summary toast that accompanies it** (Spec C §5.3 order: payouts → `BillMissed` → `DayRolled`;
`DayStartFollowers` was 153 at tick 48): `CashIn $10` · `CashOut $0` (the rent failed, so nothing left
the wallet) · `+14 followers` · `4 posts running`.

#### Why this player missed, and why §7.1's did not

| | §7.1 "The Hustler" | §7.4 "The Spender" |
|---|---|---|
| Hustle income | **$106** (6 sessions) | **$0** |
| Tier spend | $130 across 4 posts (one Premium) | $75 across 4 posts (three Standard) |
| Best post of the week | **1 033 likes** (Premium × on-trend) | **413 likes** |
| Followers at t56 | **192** | **167** |
| Cash at t56 | **$61**, rent PAID | **$33**, rent **MISSED** |

Two causes, and the second is the interesting one:
1. **Refusing to hustle removed the buffer.** $106 of the Hustler's $171 total income came from work.
   The bill is 1.67 café shifts; the Spender never did one.
2. **Spending small and constantly is worse than saving for the big swing.** The Spender spent $75 on
   three Standard upgrades (+1 S each) and never once had $80 in hand when the trend landed. The
   Hustler spent $80 on a single on-trend Premium and got a post worth **2.5× the Spender's best**.
   **Nine dollars a week of buffer is the difference between the two policies** — which is exactly the
   kind of decision the plan wanted the early game to be full of.

#### Digging out

`AmountDue` at the day-14 boundary = `$40 arrears + $40 current` = **$80** = **3.33 café shifts =
10 ticks** = under half of one week's creation hours (§4). Or `TryPayNow()` from the Bills view the
moment cash reaches $80 — which, from $33 plus C's and D's remaining payouts, is roughly two game days
away with no work at all. If it is still unpaid at day 14, arrears clamp to **$40** (§3.3 — rolls over
once, never compounds) and the consequence week extends to day 21. **At every point Vlog + Scrappy is
$0 and publishable** (Spec A test 17).

### 7.5 When does a player realistically first meet the consequence week?

**Answer: in week 1 or 2 or never, and it is a first-two-weeks mechanic by arithmetic. This is
intended; the numbers are below so the intent is auditable rather than assumed.**

Rent as a share of weekly income, at ~1 post/game-day (7 posts/week), optimal Scrappy (S 22, M 1.168):

| F | likes | rate µ$/like | $/post | $/week | bill tier | **rent as % of income** |
|---|---|---|---|---|---|---|
| 100 | `RHA(1.168·300)` = **350** | 62 195 | `350·62 195 = 21 768 250` → **$21** | **$147** | $40 | **27.2 %** |
| 200 | **504** | 64 285 | **$32** | **$224** | $40 | **17.9 %** |
| 500 | `R = 200+40+491.9349550499538 = 731.9349550499538`; `RHA(854.92003)` = **855** | `60 000+⌊45 000 000/4500⌋` = **70 000** | **$59** | **$413** | $40 | **9.7 %** |
| 2 000 | `R = 800+40+983.8699100999075 = 1823.8699100999075`; `RHA(2130.280055)` = **2130** | `60 000+⌊180 000 000/6000⌋` = **90 000** | **$191** | **$1 337** | $80 | **6.0 %** |
| 10 000 | `R = 4000+40+2200 = 6240`; `RHA(7288.32)` = **7288** | **124 285** | **$905** | **$6 335** | $130 | **2.1 %** |

**27 % → 2 % across the first two orders of magnitude.** The bill therefore *means* something between
roughly 100 and 400 followers and is texture thereafter — the same designed fade as hustle pay (§2.3),
produced the same way (a flat cost against a growing income) and for the same reason.

Three consequences, stated plainly:

1. **The first bill is meant to be paid, and taught.** At day 7 a player with $60 of starting cash and
   ~$20 of post income has to actively refuse to work in order to miss it. That is correct: the first
   encounter with a system should be *survivable*, so the lesson is "rent exists and one shift covers
   it", not "the game took my money before I understood it". Lowering `FirstBillDay` below 7 would
   invert that. **`FirstBillDay = 7` stands, unchanged.**
2. **The first *miss* comes from the player's own ambition, never from a system they haven't seen** —
   the §7.4 policy (spend every dollar on quality, refuse to work), or the shop (Ring Light T1 is
   **$120 = three weeks of rent** at 200 followers, and buying it the hour it becomes affordable is
   exactly what a tycoon player does). Both are coherent strategies with a visible price, which is the
   plan's "money gates WITH choices" delivered.
3. **The mechanic's window is narrow, and I am not widening it by retuning.** The bill numbers are
   verified coherent and frozen by this revision's scope. The one cheap thing that materially improves
   the mechanic *without* touching a single balance number is a **warning**, spec'd in §8 below: at two
   days out the Bills chip goes amber and a toast fires. That converts every miss from a surprise into
   a decision — which is the entire design intent — and costs one string and one comparison. If the
   human wants the mechanic to bite for longer than two weeks, the lever is F-B9.


## 8. Presentation (describe, don't script)

* **Hustle entry** — a small corkboard/phone-app affordance on Home (implementer proposes the prop);
  the picker lists each hustle with **hours, pay, the rotating flavor line, and `TicksRemainingToday`**.
  Unavailable hustles show *why* (`CAP REACHED — TOMORROW`, `NOTHING LEFT TO SELL`), never just grey out.
* **Bills** — one line in the Shop: `NEXT: $40 · IN 3 DAYS`, arrears in red with a `PAY $80` button,
  plus a short history list. A toast at the boundary (`RENT PAID · −$40` / `RENT MISSED — NOODLE WEEK`).
  **Plus a two-day warning (added at revision 1, and the only change that revision makes to any
  player-facing behaviour):** when `Bills.DaysUntilDue <= BillConfig.WarningDays (= 2)` and
  `Wallet.Cash < Bills.AmountDue`, the Bills chip renders amber and **one** toast fires per cycle —
  `RENT IN 2 DAYS · $40 · YOU HAVE $33`. Fired from `BillService` on `DayAdvanced` via a new
  `BillDueSoon(long amountDue, int daysUntil)` event, guarded by an in-memory once-per-cycle latch
  (no save key — a missed warning after an app kill is a lost toast, never a lost dollar, matching
  Spec D §5's F-D2 reasoning). **This adds no cost, no gate and no balance change** — it converts an
  ambush into a choice, which is §7.5's conclusion 3. `WarningDays` is a `BillConfig` field, not a
  magic number.
* **Consequence week** — a persistent, cheerful-not-scolding chip on Home (`NOODLE WEEK · 4 DAYS`),
  a noodle prop in the room, and the mood-flavored comment pool in the feed. The score sheet shows the
  malus in the same struck-through style burnout already uses.
* **Wallet-delta chip** (plan Phase 4) is fed by `CashChanged`; hustle pay, bills and creation costs
  all flow through `Wallet`, so it needs no special-casing.

## 9. Test cases (EditMode — 21 new)

1. `Hustle_AssetsMatchSpec` — 3 assets: ticks 3/1/1, pay 24/7/ladder `[20,15,10,5]`, uses ∞/∞/4, flavor slots 10/8/8.
2. `Hustle_TryWork_AdvancesTicksThenPays` — café from tick 10: `TotalTicks == 13`, cash `+24`, and a post-day boundary crossed at 13 credited **before** the wage (observed `CashChanged` order).
3. `Hustle_DailyCapBlocks` — 2 café shifts in one day: 2nd → `DailyCapReached`, **zero ticks advanced**, cash unchanged.
4. `Hustle_CapChargedToStartDay` — a 3-tick shift started at tick 30 (D3) spilling to tick 33 (D4) counts against **D3**; a shift at tick 33 is then allowed (D4's budget is fresh).
5. `Hustle_LadderAndExhaustion` — sell-stuff pays 20, 15, 10, 5, then `Exhausted`; lifetime total **$50**; `UsesRemaining` 4→0.
6. `Hustle_FlavorIndexRotatesDeterministically` — 12 café shifts → flavor indices `0..9,0,1`; identical after a save/load round-trip.
7. `Hustle_BlockedDuringCreation` — with an active session → `CreationInProgress`, zero ticks, zero cash.
8. `Hustle_ConsumesNoRng` — the full §7 hustle sequence run with and without hustles: every post's `Creativity/Freshness/Visuals/RngFactor` bit-identical. **The zero-RNG pin — never delete.**
9. `Bill_FirstBillIsDaySeven` — no charge on days 1–6; charge at day 7; next at day 14.
10. `Bill_TierByFollowers` — 0 → $40; 1 999 → $40; 2 000 → $80; 9 999 → $80; 10 000 → $130; 1 000 000 → $130.
11. `Bill_PaidExactly_ClearsArrearsAndConsequence` — arrears 40, cash 100, tier 40 → due 80, cash **20**, arrears 0, `ConsequenceUntilDay == -1`, one `BillPaid(80, 40)`.
12. `Bill_CoverageGuardrailHolds` — `BillCoverage.WeeklyCeilingFromCreationHours == 168`; `IsCovered(BillConfig.asset) == true`; and a mutated config with a $200 tier returns **false**. **The guardrail pin.**
13. `Bill_MissedOnce_SetsArrearsAndConsequence` — cash 10, due 40 → cash **still 10** (nothing partial), arrears **40**, `ConsequenceUntilDay == 14`, one `BillMissed(40, 40)`.
14. `Bill_MissedTwice_DoesNotCompound` — miss at day 7 and day 14 → arrears **40**, not 80; `AmountDue` at day 21 is **80**.
15. `Bill_DeferredDuringCreation_ThenAppliedAtSessionEnd` — a stage commit crossing day 7 with a session active charges nothing; the charge lands on publish; `LastBillDay` is correct either way; and killing the session instead still charges on the next `DayAdvanced`.
16. `NoGameOver_ZeroCashArrearsAndConsequence` — cash 0, arrears 40, consequence active: hustles work, creation works, publish succeeds at $0, no path sets any lose state. **N5's pin.**
17. `Consequence_PermilleComposesWithBurnout` — the §3.4 table: `(21,k0) → 900 → 19 / 0.922 / 277`; `(25,k0) → 23 / 1.258 / 377`; `(21,k1) → 585 → 12 / 0.488`; `(8,k2) → 360 → floor 5`.
18. `Consequence_ConsumesNoRngAndClearsOnPay` — same seed with and without a consequence week: `RngFactor` bit-identical; `TryPayNow()` sets `ConsequenceUntilDay == -1` immediately.
19. `SaveRoundTrip_HustlesAndBills` — arrears 40, lastBillDay 7, consequenceUntilDay 14, hustleDayIndex 3, hustleTicksUsedToday 4, hustles `[{cafe,7,3},{sellstuff,4,3}]`, a post with `wasConsequenceWeek = true`: all exact after reload, `hustles` sorted ascending, zero-state entries omitted; an unknown hustle id survives verbatim with warning `unknown-hustle-id:…`.
20. `SevenDayNarrative_Ledger` — §7.1 replayed with the four stipulated posts and outcomes: cash at each of the 24 ledger rows, followers `100→…→192`, post totals **325 / 373 / 1033 / 525**, rent paid at tick 56 leaving **$61**. **The plan's Phase-5 acceptance shape — never delete.**
21. `SpendersWeek_MissesRentAtDaySeven` — replays §7.4's ledger end to end with the four stipulated
    posts (350 / 374 / 413 / 409 likes, all Standard outcomes = **miss**), asserting:
    * the **four** guard refusals at their exact ticks — Premium at t4 (cash 60), Premium at t20
      (cash 39), Premium at t38 (cash **37**), Standard at t52 (cash **23**) — each returning `false`
      from `TrySetBudgetTier` and **mutating nothing**; and Scrappy accepted at t52;
    * cash at every ledger row, ending **$33** at tick 56;
    * followers `100 → … → 167`;
    * at t56: `TrySpend(40)` returns false, cash **still $33** (nothing partial),
      `BillArrears == 40`, `ConsequenceUntilDay == 14`, exactly one `BillMissed(40, 40)`;
    * the next post published inside the consequence week has combined permille **900** and, at
      `S_raw 21`, `ScoreSum == 19` (§3.4's verified row);
    * **no lose state is set** — a companion assertion to test 16.
    **The reachable-miss pin. §7.1 (test 20) proves the bill can be paid; this proves it can be
    missed. Never delete either.**

## 10. Implementation order (each step leaves the project compiling and green)

1. `HustleDef` / `HustleCatalog` / `HustleConfig` / `HustleResult` + `BillTier` / `BillConfig` / `BillCoverage` + tests 10, 12. *(pure)*
2. `GameState` fields + codec keys + soft validation (rides Spec D's v6) + test 19.
3. `HustleService` + facade opt-in + tests 2–8.
4. `BillService` + the `DayAdvanced` subscription in pinned construction order + tests 9, 11, 13, 14, 15.
4b. **`BillConfig.WarningDays` (= 2) + the `BillDueSoon(long amountDue, int daysUntil)` event + its
   once-per-cycle in-memory latch**, per §8's two-day warning. *(Added editorially 2026-08-26 by the
   orchestrator: the revision-1 warning was written into §8 and §9 but this §10 list was never updated,
   so Phase 2 had no step instructing anyone to build it and the event shipped missing. Caught by the
   Phase-4 implementer, who implemented it additively with 3 tests. The defect was the orchestrator's,
   not the implementer's.)* Guard the warning check against `DaysUntilDue`'s own formula — a
   `day < FirstBillDay` early-return silently skips it for every day before the first bill.
5. The one-line consequence-permille composition in `BuildAndRegisterPiece` + `ContentPiece.WasConsequenceWeek` + tests 17, 18.
6. `HustleSO` / `HustleCatalogSO` / `BillConfigSO` + the 4 assets + `GameBootstrap` wiring **in both `ContinueGame()` and `StartNewGame()`** + test 1.
7. Tests 16, 20 (the two acceptance pins) + Presentation per §8.

## 11. FLAGS — for orchestrator ruling

1. **F-B1 — the daily hustle cap (4 ticks) is a new constraint the plan didn't name.** Without it,
   hustles are an unbounded $8/tick faucet and §4's coverage guarantee becomes meaningless. Recommend
   accepting; the lever is `HustleConfig.MaxTicksPerDay`.
2. **F-B2 — bill tiers ($40/$80/$130) at 0/2 000/10 000 followers.** The plan said "a gentle weekly
   cost"; a flat $40 forever would be gentler but becomes invisible by 2 000 followers. $130 is the
   *maximum* the §4 guardrail permits; do not raise it without re-running `BillCoverage`.
3. **F-B3 — the consequence week is a flat −10 % on `S_raw`, composed into `BurnoutPermille`.** This
   makes that save field "combined score permille" rather than pure burnout (the `BoostBonusPercent`
   precedent). `WasConsequenceWeek` keeps attribution. Alternative — a separate multiplicand — costs a
   `LikeCurve` overload and a new save key for no gameplay gain.
4. **F-B4 — arrears are clamped, so a second miss *forgives* the older bill.** This is the
   no-death-spiral guarantee, but it is technically exploitable: a player who never intends to pay
   caps their debt at one bill and eats a permanent −10 %. I judge that fine (it is strictly worse than
   paying, and it is funny). Ruling requested.
5. **F-B5 — hustles are blocked during a creation session, and bills are deferred during one**
   (Spec A F-A7). Both are one-line guards on `Facade.Creation != null`.
6. **F-B6 — hustle pay is flat forever (§2.3).** The fade is the design. If playtest says hustles die
   *too* fast, the lever is a 4th unlockable hustle at a higher follower window, **not** scaling.
7. **F-B7 — Zero new RNG streams and zero new draws in this entire spec.** Payouts, ladders, flavor
   rotation and bill tiers are all deterministic-by-construction. Test 8 and test 18 pin it.
8. **F-B8 — `SimulationFacade` ctor reaches 22 optional params** after Specs A+B. The
   `SimulationConfigBundle` refactor is now flagged by four specs.
9. **F-B9 (NEW at revision 1) — the bill mechanic has a narrow window: rent is 27 % of weekly income at
   100 followers and 2 % at 10 000 (§7.5).** It is a first-two-weeks pressure device, fading exactly
   like hustle pay and for the same structural reason. I judge this **correct and in-plan** (the design
   intent is explicitly about the early game) and I have **not retuned anything** — the numbers are
   frozen by the revision's scope and were verified coherent at the gate. If the human wants the
   mechanic to bite for longer, the two levers, in order of cost:
   (i) **a smaller, earlier first bill** — `FirstBillDay 7 → 4` with a one-off `$20` introductory
   amount, teaching the mechanic while it still matters and leaving the weekly cadence alone;
   (ii) **a fourth bill tier** at ~40 000 followers. **Do not** scale rent with income — the §4
   coverage guardrail forbids it and SPEC-money-gear F1 already ruled that shape reads as punishment.
10. **F-B10 (NEW at revision 1, bookkeeping) — this spec now contributes 21 tests, not 20**, so Spec C
    §11.6's ledger reads **650**, not 649: `609 − 36 + 11 + 27 + 18 (A) + 21 (B) = 650`. Spec A's count
    is **unchanged at 18** — its two allocation defects were fixed by *extending* tests 9 and 10 rather
    than adding a test, precisely to keep the ledger stable. *(Orchestrator applied the corresponding
    one-line correction to Spec C §11.6.)*

## 12. Out of scope

Creation costs and budget tiers (Spec A) · energy removal, the day-summary toast, ambient day/night
(Spec C) · the v6 migration (Spec D) · flavor copy (Phase 3 — this spec fixes only slot counts) ·
sponsorship/brand-deal contracts as a distinct income stream · a jobs/career progression · loans,
credit or debt interest · a 4th hustle · bill *choices* (which bill to pay first) · difficulty modes.

---
SPEC END (B)
