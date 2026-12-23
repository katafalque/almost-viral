# SPEC-economy-time.md — Time without sleep (PLAN-economy-pacing-v2, Spec C)

**Status:** ready for implementer. **Owns:** the complete removal of energy from code/data/UI, the
removal of sleep as a mechanic (and its survival as ambience), the day-rollover service + day-summary
toast, the ambient day/night tint, the post-spam pacing verification, and the test-retirement plan.
**Does not own:** creation costs (Spec A), hustles/bills (Spec B), the v6 migration (Spec D — read
alongside; C defines the keys, D defines the transform). **Depends on:** SPEC-content-pacing (the
burnout rule and the 32 s/day retune, both of which SURVIVE), SPEC-room-v2 (the diorama subtree),
SPEC-save-load (validation classes).

*(Architect-authored 2026-08-26. Orchestrator rulings R1–R6 applied; new flags in §12.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| `GameState.Energy` (int, sentinel `EnergyUnset = -1`) is the only energy state; `EnergyService` resolves the sentinel at construction | `Core/GameState.cs:15,45`, `Core/EnergyService.cs:42` |
| Shipped `EnergyConfig.asset` = Max 100 / Cost 50 / Regen 7 / SleepMaxTicks 64 / SleepClockSpeed 2.0; `Default()` = 100/25/1 (frozen fixture, policy F3) | `Data/EnergyConfig.asset`, `Core/EnergyConfig.cs:16-26` |
| `SleepFlowState` is the ONLY writer of `GameClock.Speed` other than its own restore | `Flow/SleepFlowState.cs:91,142,63` |
| The ambient sleeping pose is already driven purely by `GameClockNightWindow` → `AmbientStateMachine.SetNight` — **zero energy involvement** | `Character/GameClockNightWindow.cs:31`, `AmbientStateMachine.cs:16` |
| `#bed-hit` is `PickingMode.Position`, a child of `diorama`; `diorama-wrapper`/`diorama` are `Ignore`; wrapper is `overflow: hidden` at panel-root index 0 | `Room/RoomDioramaView.cs:160-175,317-321`, SPEC-room-v2 §3 |
| Room backdrop is a solid `#8C6243` element, sibling-before `diorama` inside `diorama-wrapper` | `RoomDioramaView.cs:166-170` |
| A toast system EXISTS: `ToastView`, FIFO-queued, single `Label`, slide-in 0.28 s / hold 2.4 s / fade 0.35 s, reuses `Easing.EaseOutCubic` | `Views/ToastView.cs` |
| Overlay precedence is one method, `TryPresentPendingOverlay()`: summary card → milestone → event, guarded to `HomeFlowState` | `UIRootController.cs:835-855` |
| `EventEffects.EnergyDelta` is a live effect verb; 13 non-zero deltas across 11 of the 14 shipped event assets | `Core/Events/EventEffects.cs:10`, `Data/Events/*.asset` |
| Burnout: `k = count(TotalTicks - PublishTickAbsolute < 8)`, permille `{1000, 650, 400}`, `MinEffectiveScoreSum = 5` | `Core/DayCycleConfig.cs:12-20`, `PacingService.cs:56` |
| Freshness: `FreshnessPenaltiesByLag = {4,3,2,1}`, `TopicHistoryLength = 8`, `F = clamp(10 − RHA(Σpenalty × resistance), 1, 10)` | `BalanceConfig.cs:49-50`, `ScoreGenerator.cs:72-92` |
| Score identity used throughout: **`S = RoundHalfAway(sumPermille × 3 / 1000)`**, `M(S) = 0.2 + 0.002·S²` | Spec A §6.1 rows verified against `LikeCurve` |
| Migrations bind a node tree that is NEVER re-serialized verbatim — `MigrationV3ToV4` already appends out of canonical order and is green | `Saves/MigrationV3ToV4.cs:23-30`, `SaveCodec.ReadState` (order-independent) |

## 1. Goal

Time stops being something you manage and becomes something that happens to you. There is no bar to
watch, no bed to tap for permission, no "come back later". The clock runs; committing a stage of a
shoot pushes it three hours; working a shift pushes it nine. At midnight the day closes with a small
card that reads like a chapter heading — *DAY 7 WRAPPED · +$21 in · −$65 out · +30 followers · 4 posts
running* — and the room dims to a cozy indigo while your creator, if you're idling at home, walks over
and goes to sleep because that is what people do at night. Nothing is gated. What paces you is that
posting three times in a row makes all three worse, and that the good version of a post costs money.

## 2. §-NOTE — the clock ruling (R1), stated so it is cheap to reverse

**The real-time clock is UNCHANGED.** `RealSecondsPerGameDay = 32`, `TicksPerGameDay = 8`,
4.0 real s/tick. Time advances **both** from real seconds (`GameClock.Advance`, whenever unpaused)
**and** from actions (`AdvanceTicks` on stage commits and hustles). The plan's phrase "time advances
from actions" is read as *"actions, not energy, are what doing things costs"* — not as "the world
clock stops".

Consequences of the ruling, each of which is what makes it load-bearing:
1. The offline-catch-up invariant (catch-up is tick-for-tick identical to online play, asserted by a
   **string-identical save JSON** test) survives untouched. An action-only clock would delete it.
2. "Day rolls over naturally at midnight" (plan §Spec C) and "the character sleeps ambiently at
   game-night" both require a clock that runs while the player does nothing.
3. **Spec B's 7-day ledger stands unchanged** — every tick stamp in it is a running-clock stamp.

**If the human reverses this**, the blast radius is: §5's `DayRolloverService` is unaffected (it rides
`DayAdvanced` either way); §7's pacing arithmetic must be re-run; `OfflineCatchUp` and its 9 tests
become meaningless; Spec B §7 must be re-authored. Reversal is therefore ~1 spec-day, not a rewrite —
but it is not free.

## 3. Removal — the exact inventory

### 3.1 Deleted outright (Core)

| File | Action |
|---|---|
| `Core/EnergyService.cs` | **DELETE** |
| `Core/EnergyConfig.cs` | **DELETE** |
| `Data/EnergyConfigSO.cs` + `Data/EnergyConfig.asset` | **DELETE** (archive-copy first, §11 rule) |
| `GameState.Energy`, `GameState.EnergyUnset` | **DELETE both.** `EnergyUnset` moves *into* `MigrationV2ToV3` as `private const int EnergySentinel = -1;` — the constant belongs to the historical v3 schema, not to live state, and v2→v3 must keep writing it (§Spec D §3). |
| `SimSnapshot.Energy` + the `EnergyService` ctor param of `Capture` | **DELETE.** `Capture(GameState state)` — one argument. |
| `CatchUpSummary.EnergyRestored` + its ctor param | **DELETE.** Struct drops to 8 fields. |
| `SimulationFacade`: the `EnergyConfig energy = null` ctor param, the `Energy` property, the `EnergyChanged` forwarded event, the `TrySpendForPost` call in `TryPublishPost` | **DELETE.** Removing a mid-list optional param is a **compile-time** break at every positional call site — safe, not silent. |
| `PublishBlockReason.InsufficientEnergy` | **KEEP (R3).** Append-only house rule; do NOT renumber. It becomes unreachable and §9 test C2 pins that. |
| `PublishAttempt` | unchanged. |

### 3.2 Deleted outright (Presentation)

`Flow/SleepFlowState.cs` (**DELETE**, whole file — see §4) · `Views/SummaryCardView`'s energy row,
counter and `MakeRow("summary-row-energy")` · `ViewModels/HudViewModel`'s `Energy/EnergyMax/
LastEnergyDelta/EnergyLow/SetEnergy/EnergyChanged` · `Views/HudBarView`'s `_energyTray/_energyTrack/
_energyFill` and the five `TickEnergy*`/`ApplyEnergy*` members · `UIRootController.OnEnergyChanged`
and the boot sync at `:299-306` · `UIRootController.SleepWakeCatcher` and the wake-catcher element ·
`ScreenKind.Sleep` **KEPT** (enum append-only, same rule as R3; `NavPolicy` keeps handling it).

### 3.3 Renamed, not deleted (these are the "the dock survives, energy doesn't" cases)

| From | To | Why |
|---|---|---|
| `NavPolicy.IsEnergyDockVisible(mode, tab)` | `NavPolicy.IsWalletDockVisible(mode, tab)` | The policy is about the bottom-left dock, which Phase 4 refills with the wallet-delta chip. Body and truth table are **byte-identical**. |
| `HudDockMetrics.DockHeightPx/DockTopPx` doc comments | reworded | Geometry numbers unchanged — the dock keeps its size and position. |
| `#energy-tray` (uxml/uss id) | `#wallet-dock` | Phase 4 fills it. Files: `HudBar.uxml`, `HudBar.uss`, `Theme.uss`, `HudBarView`. |
| `#energy-bar`, `#energy-bar-fill`, `.energy-bar--low`, `.energy-bar__fill--flash` | **DELETE** | The bar itself is gone. |
| `AppShellView.SetEnergyFull(bool)` | `AppShellView.SetCreateReady(bool)` | Same body, same `NavMotion` idle pulse. **New driver: `!Pacing.IsBurnoutNext`** — "you're fresh, go make something" is a strictly better trigger than "the bar is full", and reuses the shipped motion verbatim. |
| `ShellChipText`'s low-energy hint | **DELETE that arm**; chip priority becomes **burnout > reach** (was REST > burnout > reach) | The REST hint has no referent. |

USS/UXML files touched: `AppShell.uss`, `ConceptScreen.uss`, `HudBar.uss`, `HudBar.uxml`,
`PolishScreen.uss`, `ProductionScreen.uss`, `ScorePreviewScreen.uss`, `SummaryCard.uss`, `Theme.uss`
(9 files — all are rule deletions or the `#energy-tray` → `#wallet-dock` rename; no layout math moves).

### 3.4 The create-entry path (R2, confirmed)

`CtaMode.Rest` is **never set again**. `UIRootController` stops subscribing `Shell.RestClicked`.
`CtaMode` (enum), `AppShellView.SetCtaMode` and the `RestClicked` event **remain declared and inert**
(append-only). **Nothing replaces the REST morph** — Spec A guard G3 holds: `[+]` is never disabled,
never morphed, never gated, for any reason. Test C2b pins `Shell.CtaMode == Create` after a session,
a publish, a $0 balance and an overdue bill.

## 4. Sleep — deleted as a mechanic, kept as ambience

**Deleted:** `SleepFlowState` (all 3 phases), the wake catcher, `ScreenKind.Sleep` *routing*, the
"Good morning" summary-on-wake path, `EnergyConfig.SleepMaxTicks`, `EnergyConfig.SleepClockSpeed`,
`EnergyService.SleepTargetTicks`, and the `night || Energy < CostPerPost` bed gate.

**Kept, and this is the whole flavor deliverable:**
* `AmbientStateMachine` priority 1 (`Home && IsNight → Sleeping`) — **already energy-free**, driven by
  `GameClockNightWindow`. Zero edits. The creator still walks over and sleeps at 21:00 and gets up at
  06:00 while you idle on Home.
* `AmbientStateMachine.BeginSleepSequence()` / `ReachedBed` — **kept**, and gain a new caller.
* `RoomDioramaView.PlayBedDeniedShake()` / `PlayBedSparkleFx()` — kept.

**The bed tap, restated as a pure-flavor rule** (new pure static, `Game.Core` — testable, no Unity):
```
enum BedTapOutcome { AmbientSleep, Denied }
static class BedInteraction { BedTapOutcome Resolve(bool isNight); }   // night -> AmbientSleep, else Denied
```
`UIRootController.OnRestOrBedClicked` → `OnBedTapped`: `Resolve(GameClockNightWindow.IsNight(...))`
→ `AmbientSleep` ⇒ `_ambient.BeginSleepSequence()` **and nothing else** (no screen change, no
`Clock.Speed`, no ticks, no summary, no state); `Denied` ⇒ `_diorama.PlayBedDeniedShake()`.

**Invariant E1 is RETIRED BY CONSTRUCTION.** It said "`SleepClockSpeed` ≤ 4 forever, never a sleep
bonus". With `SleepFlowState` gone there is no writer of `GameClock.Speed` anywhere in production
code. It is replaced by a stronger, cheaper invariant:

> **E1′ — `GameClock.Speed` is never written by production code.** Pinned by test C3.

`GameClock.Speed` stays on the class (it is read by `Advance`) and stays at its `1.0f` initializer.

## 5. The day rollover — service, summary, toast

### 5.1 `DayRolloverService` (Core, `Game.Core`)

```
readonly struct DaySummary {
    int  DisplayDay;              // §5.2 — the day that just ended, 1-indexed
    long CashIn, CashOut;         long NetCash => CashIn - CashOut;
    int  FollowerDelta;
    int  PostsRunning;            // count(!piece.IsComplete) at the boundary
    int  PostsFinishingTomorrow;  // count(DaysCompleted == bal.PostLifetimeDays - 1)
}

sealed class DayRolloverService {
    DayRolloverService(GameState state, GameClock clock, Wallet wallet, BalanceConfig bal,
                       Func<bool> isCreationActive);
    bool Suppressed { get; set; }          // set around OfflineCatchUp.Apply — §5.5
    DaySummary Live { get; }               // today so far; feeds the Phase-4 wallet-delta chip
    event Action<DaySummary> DayRolled;
}
```

Behaviour, in order:
1. Subscribes `wallet.CashChanged(newTotal, delta)`: `delta > 0 ⇒ state.DayCashIn += delta`,
   `delta < 0 ⇒ state.DayCashOut += -delta`. **This is the only accumulation point** — hustle pay,
   post payouts, gear purchases, budget spend and bills all already flow through `Wallet`.
2. Subscribes `clock.DayAdvanced` **LAST in the construction chain** (see §5.3).
3. On `DayAdvanced(absoluteDay)`:
   a. build `DaySummary` from the accumulators + `state.Followers - state.DayStartFollowers` + the
      two post counts;
   b. **reset**: `DayCashIn = 0`, `DayCashOut = 0`, `DayStartFollowers = state.Followers`,
      **`HustleTicksUsedToday = 0`** (R4 — see §5.4);
   c. emit: `Suppressed ⇒ drop` · `isCreationActive() ⇒ park in the one-slot _deferred (overwrite,
      never queue)` · else `DayRolled?.Invoke(summary)`.
4. `SessionEnded()` (called by `SimulationFacade` at publish/cancel): if `_deferred` is set, emit it
   and clear. `_deferred` is **in-memory only**, exactly like Spec B's bill-deferral flag — a creation
   session is never persisted, so nothing to reconcile.

Constructed whenever `dayCycle != null` (the `PacingService` opt-in precedent). **No new
`SimulationFacade` ctor parameter.** `SimulationFacade` exposes `DayRolloverService DayRollover { get; }`
and forwards `DayRolled`.

### 5.2 The off-by-one, killed once

`GameClock.CurrentDay` is 0-indexed; `DayAdvanced(d)` fires at the **start** of core day `d`, closing
core day `d − 1`. Player-facing copy must never say "DAY 0".

```
Game.Core.GameTime:  static int DisplayDay(int totalTicks, int ticksPerGameDay) => totalTicks / ticksPerGameDay + 1;
```
**`DaySummary.DisplayDay = absoluteDay`** — which is exactly `DisplayDay(closedDayLastTick)`. The HUD
clock chip **also switches to `DisplayDay`** (one-line Presentation change, `D{n} · HH:00`). After
this the whole player-facing game is 1-indexed and Core stays 0-indexed. Pinned by test C-D1.

*Worked:* boundary at tick 8 → `DayAdvanced(1)` → `DisplayDay = 1` → "DAY 1 WRAPPED" (your first day
is done). Boundary at tick 56 → `DayAdvanced(7)` → "DAY 7 WRAPPED", and the HUD chip simultaneously
reads `D8 · 00:00`. Coherent: yesterday wrapped, today is day 8.

### 5.3 Construction order — PINNED (extends Spec B §6's chain)

```
PostSimulator → TrendService → MilestoneService → MasteryService → BillService → DayRolloverService
```
Every one of these subscribes `clock.DayAdvanced` in construction order, so at a boundary the summary
observes: that tick's post payouts, the trend rotation, the milestone grant, **and the bill charge**.
Rent on a rent day therefore lands inside that day's `CashOut` — which is what a player expects.
Pinned by test C7.

### 5.4 R4 — the hustle counter reset lives HERE (amends Spec B)

**Binding amendment to SPEC-economy-income §3.2/§5/§6:**
1. Spec B's lazy-reset branch is **DELETED**. Do not build it.
2. Spec B's save key **`hustleDayIndex` is DELETED**. Spec B's key count drops from 7 to **6**.
3. `HustleService.TryWork` **charges `state.HustleTicksUsedToday += def.Ticks` BEFORE
   `clock.AdvanceTicks(def.Ticks)`**, and credits pay after. This ordering is what preserves Spec B
   test 4 ("a 3-tick shift started on D3 spilling into D4 counts against D3, and a shift at tick 33 is
   then allowed"): the charge lands on D3's counter, the boundary inside the shift zeroes it, D4
   starts fresh. Spec B test 4 stands **verbatim** and now also pins this ordering.
4. `DayRolloverService` resets the counter in step 3b above — **once, in one place**.

### 5.5 The toast — content, trigger, and the three edge cases

**Reuse `ToastView`. Do not build a second toast system.** (Verified: `Views/ToastView.cs` exists,
FIFO-queued, used for tier-up / specialization / churn / pivot.) Two additive changes:
```
ToastView.Show(string text, bool isSummary = false)     // isSummary => .toast-pill--summary + HoldSeconds 4.0f
Toast.uss gains  .toast-pill--summary { white-space: normal; }  + a wider max-width
```

**Exact content** (Presentation formats; Core supplies the numbers):
```
line 1   DAY {DisplayDay} WRAPPED
line 2   +${CashIn} in · −${CashOut} out          CashOut == 0  =>  "+${CashIn} in"
                                                  CashIn  == 0  =>  "−${CashOut} out"
                                                  both 0        =>  omit the line
line 3   {+|−}{|FollowerDelta|} followers          0 => "no new followers"
line 4   {PostsRunning} post{s} running · {n} finishing tomorrow    (n > 0)
         {PostsRunning} post{s} running                            (n == 0, running > 0)
         Nothing running                                            (running == 0)
```
Numbers use the existing `NumberFormatter`. **Juice** (per `juice-game-feel`, layered but short):
reuse `ToastView`'s shipped slide-in verbatim (scale 0.92→1.0, opacity 0→1, `Easing.EaseOutCubic`,
0.28 s) and layer exactly **one** extra beat — the `DAY {n}` token gets a 0.4 s
`CelebrationMotion.TitlePopScale` pop on arrival. No new curve, no new pool, no screen shake (a day
ending is a comma, not an exclamation mark).

**Trigger point:** `DayRolled` → `UIRootController.OnDayRolled` → `ToastView.Show(text, isSummary:true)`.
Emitted from `DayRolloverService` **after** the bill, per §5.3.

**Precedence with the blocking overlays — the answer is "no interaction, by construction":**
`TryPresentPendingOverlay()` (summary card → milestone → event) is **not touched, not reordered, not
gated on the toast, and not consulted by it.** The toast is non-blocking, lives in its own root, has
no picking surface, and queues behind any toast already playing. A milestone card and a day toast can
legitimately co-exist on screen — that is a good moment, not a collision. The one ordering fact worth
pinning: because `DayRolloverService` subscribes last, a milestone granted at the same boundary is
already `Pending` when the toast is enqueued, so the card and the toast appear together rather than
the card arriving after the toast has faded.

**Edge case 1 — offline catch-up crosses N days.** `DayRolloverService.Suppressed = true` is set by
`GameBootstrap.ContinueGame` / `UIRootController.OnApplicationPause(false)` **around**
`OfflineCatchUp.Apply`, and cleared in a `finally`. **Zero toasts fire, not one, not N.** Rationale:
the existing "Welcome back" `SummaryCardView` *is* the multi-day summary (likes / cash / followers /
posts completed) — a second, per-day summary of the same span is noise. Accumulators still reset per
boundary, so the first *live* day after the return is accurate. Pinned by test C9.

**Edge case 2 — a boundary lands during a creation session.** Deferred, not dropped (§5.1 step 3c),
and emitted at session end. At most one boundary can be crossed per session (a session costs 3 ticks,
a day is 8) but the one-slot overwrite makes that a safety property rather than an assumption. Pinned
by test C10.

**Edge case 3 — a boundary during a hustle that spans it.** Not special-cased: `TryWork` advances
ticks with no session active, so the toast fires immediately, *before* the wage is credited (Spec B
§2.4's pinned "time first, money second"). The wage therefore lands in the **new** day's `CashIn`.
This is correct and matches Spec B's tick-13 ledger row. Called out because it looks like a bug.

## 6. Worked examples — three day summaries from Spec B's own ledger

Every number below is read off SPEC-economy-income §7.1 and re-derived; `NetCash` is cross-checked
against the wallet delta, which is the testable invariant.

### 6.1 Day 2 (core day 1, ticks 8–15; boundary at tick 16 fires `DayAdvanced(2)`)
| Item | Arithmetic |
|---|---|
| `CashIn` | t13 post-A day-1 payout **+$4**, then the café wage **+$24** = **$28** |
| `CashOut` | nothing spent = **$0** |
| `NetCash` | `28 − 0 = 28`; wallet check `67 → 95 = +28` ✅ |
| `FollowerDelta` | `105 − 100` = **+5** |
| `PostsRunning` | post A only = **1** · `PostsFinishingTomorrow` = 0 |
```
DAY 2 WRAPPED
+$28 in
+5 followers
1 post running
```

### 6.2 Day 3 (core day 2, ticks 16–23; boundary at tick 24 → `DayAdvanced(3)`)
| Item | Arithmetic |
|---|---|
| `CashIn` | t21 post-A day-2 payout **+$5** = **$5** |
| `CashOut` | t21 publish B at Standard **−$25** = **$25** |
| `NetCash` | `5 − 25 = −20`; wallet check `95 → 75 = −20` ✅ |
| `FollowerDelta` | `113 − 105` = **+8** |
| `PostsRunning` | A (day 2 of 14), B (day 0) = **2** · finishing tomorrow 0 |
```
DAY 3 WRAPPED
+$5 in · −$25 out
+8 followers
2 posts running
```

### 6.3 Day 7 — the rent day (core day 6, ticks 48–55; boundary at tick 56 → `DayAdvanced(7)`)
| Item | Arithmetic |
|---|---|
| `CashIn` | t53 A-day-6 **+$1**, t53 B-day-4 **+$2**, t55 C-day-2 **+$18** = **$21** |
| `CashOut` | t53 publish D at Standard **−$25**, **boundary rent −$40** = **$65** |
| `NetCash` | `21 − 65 = −44`; wallet check `105 → 61 = −44` ✅ |
| `FollowerDelta` | `192 − 162` = **+30** |
| `PostsRunning` | A (6/14), B (4/14), C (2/14), D (0/14) = **4** · finishing tomorrow 0 |
```
DAY 7 WRAPPED
+$21 in · −$65 out
+30 followers
4 posts running
```
**This is the shape the plan wanted: the rent shows up inside the chapter that paid it.** Note the
summary is a *net loss* day that nonetheless gained 30 followers — the toast makes the game's actual
thesis (cash is fuel, followers are progress) legible without a tutorial.

## 7. ★ WHAT LIMITS POST SPAM — the worked active hour ★

### 7.1 Stipulations (all reproducible)
32 real s/game-day, 8 ticks/day ⇒ **4.0 real s/tick**. The clock is **paused for the whole create
modal** and advanced 1 tick per stage commit (SPEC-content-pacing §3, unchanged). Followers **200**,
topic rotation across the 5 shipped topics, Vlog + Scrappy (**$0**), no trend, no card, no hype,
`u5 = 0.5 ⇒ X = 1.0`. `R(200) = 431.1269837220809`, rate `64 285 µ$/like`, conv `500/5200`.
Two archetypes, both tapping at the same speed inside the modal (**18 s per session**):

* **SPAM** — publishes and immediately re-enters. ~2 s on Home per cycle. **Cycle = 20 s.**
* **PACED** — publishes and waits out the burnout window on Home. Needs 8 ticks between publishes;
  3 come from commits, so **5 ticks = 20 s** of Home time. **Cycle = 38 s.**

### 7.2 The first five real minutes, SPAM (the timeline)

| Real | Clock | Tick | Action | k / permille | S_eff / M | likes | cash |
|---|---|---|---|---|---|---|---|
| 0:00 | D1 06:00 | 2 | tap `[+]`, clock pauses | | | | |
| 0:06 / 0:12 / 0:18 | 09:00 / 12:00 / 15:00 | 3,4,5 | 3 commits | | | | |
| 0:18 | D1 15:00 | 5 | **publish 1** (−$0) | 0 / 1000 | 21 / **1.082** | `RHA(466.479…)` = **466** | +$29 over 14 d |
| 0:20 | D1 18:00 | 6 | on Home 2 s ⇒ +0.5 tick | | | | |
| 0:38 | D2 00:00 | 8 | **publish 2** | posts@5 within 8 ⇒ **1 / 650** | `RHA(13.65)` = **14** / **0.592** | `RHA(255.2)` = **255** | ≈$16 |
| 0:58 | D2 12:00 | 12 | **publish 3** | posts@5 (age 7), @8 (age 4) ⇒ **2 / 400** | `RHA(8.4)` = **8** / **0.328** | `RHA(141.4)` = **141** | ≈$9 |
| 1:18 | D2 21:00 | 15 | **publish 4** | @8 (7), @12 (3) ⇒ **2 / 400** | 8 / 0.328 | **141** | ≈$9 |
| 1:38 | D3 09:00 | 19 | **publish 5** | @12 (7), @15 (4) ⇒ **2 / 400** — steady state | 8 / 0.328 | **141** | ≈$9 |
| … | | | every 20 s thereafter, forever | **2 / 400** | 8 / 0.328 | **141** | ≈$9 |
| 5:00 | D6 ~00:00 | ~46 | 15 posts published, ~41 ticks elapsed | | | Σ ≈ **2 190 likes** | ≈**$137** |

**The steady state is arithmetic, not a guess:** each cycle advances 3 commit-ticks plus ~0.5 real
ticks, i.e. **3.5 ticks — so publish ticks alternate +3, +4, +3, +4** (5 → 8 → 12 → 15 → 19 → 22 …).
At every publish from the third onward, exactly two prior posts sit strictly inside the 8-tick window
and the third has just aged out at exactly 8 (the window is `age < 8`, so an age of exactly 8 is
**out**). `k` therefore pins at 2 and never falls. **From post 3 onward every spam post is worth
30.3 % of a paced post** (`0.328 / 1.082`).

> ⚠️ **Do not "simplify" this cadence to a uniform 4 ticks.** At an even +4 spacing the previous-but-one
> post is always exactly 8 ticks old and drops out, giving **k = 1 (×650), not k = 2** — spam would be
> ~40 % better than this table says. The half-tick of real time between sessions is load-bearing.
> *(Orchestrator note: the tick stamps in this table were corrected editorially at the Phase-1 gate —
> the original read 5/9/13/17/21, a uniform +4 that contradicts the k = 2 conclusion. The conclusion,
> §7.3's whole table, and test 11's pinned cadence were all verified correct.)*

### 7.3 The hour, both archetypes

| | SPAM | PACED |
|---|---|---|
| cycle | 20 s | 38 s |
| **posts / real hour** | **180** | **94** |
| ticks/hour (commits + unpaused real time) | `180·3 + 180·0.5` = **630** | `94·3 + 94·5` = **752** |
| **game days / real hour** | **78.8** | **94.0** |
| per-post `S_eff / M` | 8 / 0.328 | 21 / 1.082 |
| per-post likes / cash | 141 / **$9** | 466 / **$29** |
| **likes / hour** | `180·141` = **25 380** | `94·466` = **43 804** |
| **cash / hour** | ≈ **$1 620** | ≈ **$2 726** |
| followers / post | `141·0.0961538·qB(8)=0.70667` = **9.58** | `466·0.0961538·qB(21)=0.88` = **39.43** |
| **followers / hour** | **1 724** | **3 706** |
| bills incurred (tier 0, $40/7 d) | 11.3 → **$450** | 13.4 → **$537** |

**Verdict on post spam: the combination works.** Paced play yields **2.15× the followers** and
**1.68× the cash per real minute** while making **48 % fewer posts**. Spam is strictly dominated at
every follower level (the ratio is scale-free — both sides scale with `R(F)`), and it is dominated
*without a single gate*: the spammer is never told no. That is precisely the plan's thesis.

Two further limiters that are real but were not counted above (so the table is a floor, not a
ceiling):
* **Freshness fatigue.** A spammer who does *not* rotate topics eats `Σ{4,3,2,1} = 10` penalty by the
  4th repeat ⇒ `F = 1` ⇒ Vlog `sumPermille = 1800+250+175+100+2475 = 4800` ⇒ `S = RHA(14.4) = 14`
  ⇒ with `k = 2`: `S_eff = max(5, RHA(5.6)) = 6`, `M = 0.272`. **25.1 % of a paced post.** Rotating
  5 topics puts each repeat at lag 5, outside the 4-lag penalty window, so the spammer *must* rotate —
  a small, free, correct tax on laziness.
* **Money gates the good version, absolutely.** 180 Premium posts/hour costs **$14 400** against
  **$1 620** of income — 8.9× underwater. The $0 floor guarantees a spammer can always post; it
  guarantees nothing about posting *well*. This is "money gates WITH choices", delivered.

### 7.4 What the hour does NOT pace — reported, not hidden

**Finding: hustle-idling out-earns creating below ≈630 followers.** Ticks are cheap in real time, and
every per-game-day allowance is therefore an allowance per ~20 real seconds. Spec B's cap is 4
hustle-ticks/day; the optimal loop is *café (3 ticks, +$24) → dog walk (1 tick, +$7) → idle 4 ticks
(16 s) for the day to roll → repeat*, i.e. **$31 per ~18 real seconds ≈ $6 200/hour with zero taps
inside the create flow.** Crossover against paced posting (`94 · cash(F)`) lands at `cash(F) ≈ $66`,
i.e. **F ≈ 630** (at F = 600: `R = 818.888…`, likes `RHA(886.04) = 886`, rate `71 739`, cash **$63**,
so paced yields `94 × 63 = $5 922` against the hustle loop's `$6 200` — still behind at 600, which is
what puts the crossover just above it). *(Orchestrator note: `R` and the like count were corrected
editorially at the Phase-1 gate from 819.9/887; the cash figure and therefore the crossover are
unchanged.)*

This does **not** break progression — hustles grant **zero followers**, and followers are the only
progression axis — but it does mean an optimizer's early game is "grind the café, then Premium-spam",
which is a legitimate and arguably fun strategy the 7-day narrative already dramatizes. I am reporting
it rather than patching it, because every patch costs more than the problem.

**Levers, in priority order (change one, re-run §7.3 and Spec B §7):**
1. **`RealSecondsPerGameDay` 32 → 48** (one asset field). Halves days/hour to ~47–63, halves the
   hustle faucet, and stretches Spec B's 7-day narrative from ~4 real minutes to ~6. **Frozen by R1 —
   flagged to the human as F-C1, not taken.**
2. **`HustleConfig.MaxTicksPerDay` 4 → 3** (data-only). Kills the café+walk combo: $24/day instead of
   $31, **−23 %**. Spec B §4's coverage ceiling is computed from *creation* hours (`floor(3/3)·$24·7 =
   $168`) and is therefore **unchanged** — the guardrail still holds. Cheapest real fix.
3. **`BurnoutScorePermille {1000,650,400} → {1000,650,400,150}`** (data-only) if post spam ever *feels*
   bad despite being dominated — k ≥ 3 becomes near-worthless.
4. **Do NOT** reach for `CreationStageTicks {1,1,1} → {1,2,1}`: at 4 ticks/session the steady-state
   `k` drops from **2 to 1** (×650 instead of ×400) and spam gets *better*. Verified, counter-intuitive,
   recorded here so nobody tries it.

## 8. Ambient day/night tint

### 8.1 Implementation — one element, zero contract changes

A single `VisualElement` **`room-ambient-tint`**, `PickingMode.Ignore`, `position: absolute`,
stretched to `diorama-wrapper`, **added to `_wrapper` as its LAST child** (after `diorama`) in
`RoomDioramaView`'s constructor. It has **no children**.

Why this cannot disturb the room's sorting or picking contracts (SPEC-room-v2 §3, item 6):
1. **Sorting:** paint order is child order. `backdrop → diorama → tint` means the wash lands over every
   prop, the character and the FX layer, and `RoomSortOrders` (0…70) is untouched — the tint is not
   *in* that space.
2. **Picking:** `panel.Pick` skips a `PickingMode.Ignore` element **and** the element has no
   descendants, so it can contribute nothing to a hit test. `#bed-hit` (`PickingMode.Position`, a
   child of the earlier sibling `diorama`) remains the single pickable room element.
3. **Bleed:** `_wrapper` is already `overflow: hidden`, so the tint is clipped to the panel rect and
   never touches HUD, nav, cards or toasts — all of which are siblings of `diorama-wrapper` at
   **higher** panel-root indices and therefore paint above it.
4. **Panning:** the tint is a child of `_wrapper`, **not** of `_diorama`, so it does not receive the
   camera `translate` and covers the viewport uniformly at every camera offset.

**This is the project's 7th encounter with the tap-swallow bug class.** The gate MUST include a real
`#bed-hit` click audit **with the tint active at night alpha**, at three camera offsets and both
aspect ratios — guilty until proven innocent, per SPEC-room-v2 §9.

### 8.2 Data — `DayTintConfigSO` (per `scriptableobject-architecture`)

```
Game.Core:  sealed class DayTintConfig { Rgba32[] ByTickOfDay;  static DayTintConfig Default(); }
            readonly struct Rgba32 { byte R,G,B; float A; }        // A in [0,1]
            static class DayTint { Rgba32 For(DayTintConfig cfg, int tickOfDay); }  // index modulo length
Game.Data:  DayTintConfigSO  ([SerializeField] Color[] _byTickOfDay, length validated == TicksPerGameDay)
Asset:      Assets/_Game/Data/DayTintConfig.asset
```
Keyed on **tickOfDay, not `DayPhase`** — 8 authored colours is the whole feature, a designer can shift
sunset by one slot without code, and it survives any future `TicksPerGameDay` change by construction.
`OnValidate` errors if any alpha > 0.40 (the palette-preservation guard the plan asked for).

| tickOfDay | clock | RGBA |
|---|---|---|
| 0 | 00:00 | `(38, 48, 92, 0.36)` |
| 1 | 03:00 | `(38, 48, 92, 0.34)` |
| 2 | 06:00 | `(255, 196, 128, 0.14)` |
| 3 | 09:00 | `(255, 214, 160, 0.06)` |
| 4 | 12:00 | `(0, 0, 0, 0.00)` — **the art exactly as authored** |
| 5 | 15:00 | `(255, 236, 200, 0.04)` |
| 6 | 18:00 | `(255, 138, 92, 0.18)` |
| 7 | 21:00 | `(46, 56, 100, 0.28)` |

**Worked composites over the shipped backdrop `#8C6243` = (140, 98, 67)** — `out = bg·(1−α) + tint·α`,
rounded half away:

| tickOfDay | arithmetic | result |
|---|---|---|
| 4 (noon) | α = 0 | **(140, 98, 67)** — unchanged |
| 2 (06:00) | `140·.86+255·.14 = 156.1` · `98·.86+196·.14 = 111.72` · `67·.86+128·.14 = 75.54` | **(156, 112, 76)** — warm morning |
| 6 (18:00) | `140·.82+255·.18 = 160.7` · `98·.82+138·.18 = 105.2` · `67·.82+92·.18 = 71.5` | **(161, 105, 72)** — golden hour |
| 0 (00:00) | `140·.64+38·.36 = 103.28` · `98·.64+48·.36 = 80.0` · `67·.64+92·.36 = 76.0` | **(103, 80, 76)** — dim cozy mauve, never black |

### 8.3 Motion (per `juice-game-feel`: short, eased, layered, never blocking)

Driven off `GameClock.Ticked` (already subscribed in `UIRootController`). On each tick, cross-fade
`backgroundColor` from the current colour to `DayTint.For(newTickOfDay)` over **0.8 s** with
`Easing.EaseOutCubic` — a fifth of a 4 s tick, so it reads as light shifting rather than a cut. On
boot / after `RestoreTo` / after catch-up, **apply immediately with no fade** (a fade there would
animate 8 days of light in 0.8 s). Zero allocation per frame: one cached `StyleColor`, one float.

### 8.4 The baked-day window — stated, per the brief

The C1 shell art has an **always-day sky baked into the window**. The tint pass **improves but does not
fix it**: at night the sky is washed to 36 % indigo, so it reads *dim* rather than *midday-bright*,
which removes the worst of the dissonance. It is still, factually, a day sky at midnight. **A night-sky
sprite swap (a second shell variant, or a small `window_night` overlay prop at
`RoomSortOrders.Shell + 1`) remains an open sprite-artist task and is explicitly OUT of scope here.**
Recorded as F-C4.

## 9. Save keys owned by this spec (Spec D owns the v6 bump)

| Owner | Key | Type | Read rule | Default | Write position |
|---|---|---|---|---|---|
| `GameState` | `dayCashIn` | long | `TryGet` | `0` | scalar block, **after Spec B's `hustleTicksUsedToday`** |
| `GameState` | `dayCashOut` | long | `TryGet` | `0` | immediately after `dayCashIn` |
| `GameState` | `dayStartFollowers` | int | `TryGet` | `-1` (`DayStartFollowersUnset`) | immediately after `dayCashOut` |
| `GameState` | `energy` | — | **REMOVED** | — | — |

`DayStartFollowersUnset = -1` is resolved to `state.Followers` at `DayRolloverService` construction —
one line, covering a fresh game, a migrated save and a hand-truncated file identically (the
`EnergyService` sentinel device, kept because it was the good part of that class).

**Soft validation** (SPEC-save-load §6.3 class): `dayCashIn < 0` or `dayCashOut < 0` ⇒ clamp to 0, warn
`day-cash-clamped`; `dayStartFollowers > state.Followers` ⇒ clamp to `state.Followers`, warn
`day-start-followers-clamped` (a negative follower delta on the first summary after a hand-edit is
cosmetic, not corruption). **No hard rules added** — nothing here is entitlement-class.

## 10. Events — what happens to the 13 live energy deltas (the content-data problem)

Shipped inventory (from the assets, **not** the pack doc — verified identical): 11 negative and 2
positive deltas across 11 of the 14 events. `evt_viral_meme`, `evt_viral_repost`, `evt_hater_expert`
have none.

| Event | choice | Δenergy | | Event | choice | Δenergy |
|---|---|---|---|---|---|---|
| `evt_first_fan` | 1 | −5 | | `evt_night_owl` | 0, 1 | −5, −5 |
| `evt_recipe_question` | 0 | −10 | | `evt_collab_podcast` | 0 | −15 |
| `evt_shy_creator` | 1 | −8 | | `evt_collab_duet` | 0 | −10 |
| `evt_grandma` | 0 | **+5** | | `evt_collab_charity` | 0 | −20 |
| `evt_mom_found_account` | 0, 1 | **+10**, −5 | | `evt_hater_grump` | 0 | −5 |
| `evt_plant_stan` | 1 | −10 | | | | |

**DEFAULT (build this unless the human rules otherwise): DROP.**
`EventEffects` loses `EnergyDelta` and becomes `(FollowersDelta, NextPostReachBonusPercent)`;
`EventChoiceEntry._energyDelta` and `EventSO`'s mapping are deleted; the 14 assets lose the field on
next serialize (Unity drops unknown serialized fields silently). `EventService.Resolve` loses its
energy arm; its `EnergyService` ctor param is deleted. The zero-trap invariant (`default(EventEffects)`
is fully neutral) is preserved. Spec D does **nothing** about events — effects are read from the
catalog at resolve time, never from the save, so no migration clause is needed.

**Cost of the default, stated honestly:** 11 of 14 events lose their cost half; their "best" choices
become strictly-positive with no trade-off. The pack stays playable and in-tone; it gets *softer*.

**Why not simply convert to cash:** because a **prior human ruling binds** — `EVENT-PACK-v1.md`'s
header records "Human ruling applied: **NO cash effects**". Converting energy→cash would silently
overturn it. **This is the one question I am escalating (F-C2).** If the human lifts that ruling, the
conversion is a 30-minute change and the table is pre-computed at **$0.40 per energy point, rounded
half away, magnitude-floored at $1**:

| Δenergy | −5 | −8 | −10 | −15 | −20 | +5 | +10 |
|---|---|---|---|---|---|---|---|
| Δcash | **−$2** | **−$3** | **−$4** | **−$6** | **−$8** | **+$2** | **+$4** |

Max drain **$8** = a third of a café shift, a fifth of rent — pressure, not punishment, and it fades
exactly like hustles do. A third option (convert to *ticks*, "the hours it cost you") was evaluated and
**rejected**: advancing the clock moves posts *out* of the burnout window, so a tick cost is partly a
reward. Recorded so it is not re-proposed.

## 11. Test retirement plan (R6) — archive-move, never delete

**There is no git in this project.** "Retire" means **move the file to
`Assets/_Game/Tests/_retired/<Name>.cs.txt`** (the `.txt` suffix takes it out of the compile set
without an asmdef edit; the directory gets a `_retired/README.md` naming the plan and date). **Nothing
is ever deleted.** Same rule for `EnergyConfig.asset` / `EnergyConfigSO.cs` → `Assets/_Game/_retired/`.

### 11.1 Retired wholesale (file archived)

| File | Tests | Justification |
|---|---|---|
| `EnergyTests.cs` | **24** | Subject is energy. **11 of its 24 are re-homed** (§11.2) because their subject is offline catch-up or the migration chain, not energy. |
| `SleepWakeRuleTests.cs` | **7** | Subject is `SleepFlowState.ShouldWake`, a deleted method on a deleted class. |

### 11.2 Re-homed out of `EnergyTests.cs` (+11, new/existing files)

→ **new `OfflineCatchUpTests.cs` (9)**: `TicksFor_TenSeconds`, `TicksFor_ExactlyAtCap`,
`TicksFor_TwoHours_Caps`, `TicksFor_SubTick_And_Negative`, `CatchUp_IsTickForTickIdenticalToOnlinePlay`,
`CatchUp_IsAPureFunctionOfStateAndElapsed`, `CatchUp_RotatesTrendsCorrectlyAcrossCycles`,
`CatchUp_WorkedExample_ProducesExactSummary`, `CatchUp_CompletesPostsAndCountsThem`.
Edits: drop `EnergyRestored` assertions; `SimSnapshot.Capture(state)` one-arg.
**`CatchUp_IsTickForTickIdenticalToOnlinePlay` (the string-identical-JSON pin) must survive verbatim
except for the fixture's `energy` key — it is R1's evidence.**
→ **existing `SaveMigrationTests.cs` (+2)**: `Migration_V2ToV3_SetsEnergyUnsetAndBumpsVersion`
(rewritten to call `MigrationV2ToV3.Migrate` on a node tree directly — after v6 the key no longer
survives the full chain, but the **step** must still work, §Spec D §3) and `Save_V3_KeyOrderAndHardValidation`.

### 11.3 Shrunk (tests removed, file kept)

| File | −N | Which, and why |
|---|---|---|
| `PacingTests.cs` | **−4** | `OneGameDayOfRegenBuysOnePost`, `SteadyState_WakesFull`, `SameDaySecondPost_ThenBlocked`, `SleepEndsAtWakeTick` — all four assert energy arithmetic or the sleep exit. The other 16 stay. |
| `DataValidationTests.cs` | **−1** | `Asset_EnergyConfigMatchesSpec` — the asset is archived. |

### 11.4 Edited, subject NOT energy — each with its named justification

| File | Tests touched | Justification (required by R6) |
|---|---|---|
| `PacingTests.cs` | `ThreeDayNarrative_Ledger` → **rewritten** as `DayRhythmLedger` | Its *subject* is the day rhythm + burnout, both of which survive; only its energy column dies. Re-derive against §7.2's tick stamps. |
| `PacingTests.cs` | `CatchUp_CapUnchanged`, `Publish_StampsBurnoutPermilleAndEffectiveSum`, `Burnout_ConsumesNoRng`, `Pacing_OptOut` | Facade ctor loses the `energy` param; `CatchUp_CapUnchanged` loses its "448 clamped to 100" clause. Mechanical. |
| `NavPolicyDockTests.cs` | **5** (rename only) | The dock survives and hosts the wallet chip; the policy never was about energy. Bodies and truth values byte-identical. |
| `EventServiceTests.cs` | **10** | `MakeRig` loses `energyStart/maxEnergy`; `EventService` ctor loses its `EnergyService`. `…_AppliesFollowersAndEnergy` → `…_AppliesFollowers`; `…_ClampsFollowersAndEnergy` → `…_ClampsFollowers` (**shrinks from 3 scenarios to 1** — the surviving W-E7 follower clamp). Subject remains the event service. |
| `EventEffectTests.cs` | **4** | `TryPublishPost_BlockedByEnergy_DoesNotConsumeBoost` → **`TryPublishPost_BlockedByFunds_DoesNotConsumeBoost`**. The *subject* — "a blocked publish must not consume the one-shot boost" — is unchanged and now matters more, because Spec A makes `InsufficientFunds` the live block reason. |
| `CreationTests.cs` | **1** | The force-cancel test's "nothing mutated" assertion drops its energy clause; cash / `NextPostIndex` clauses carry the meaning. |
| `MasteryTests.cs` | **1** | `TryAnnouncePivot` "costs nothing" is asserted via energy; the surviving `clock.TotalTicks` clause already says it. Drop the energy line. |
| `GearEffortTests.cs` | **1 + fixture** | `PcSpeed_DayRhythmLedger` asserts `Energy.Current == 85 / 99` as a **proxy for elapsed ticks**. Rewrite to assert `Clock.TotalTicks` directly — the test becomes *more* honest about its own subject (`StageTickReduction`). |
| `SaveRoundTripTests.cs` | **~4** | Golden JSON literals must be regenerated for v6 (no `energy`, +7 scalars, +`hustles`, +3 post keys). Subject is the codec, which is exactly what changed. |
| `SaveValidationTests.cs` | **~4** | Fixture literals only. |
| `MilestoneSaveTests.cs` | **2** | The v3 fixture literal **keeps** `"energy": -1` (it is a v3 file); the `Assert.AreEqual(GameState.EnergyUnset, result.State.Energy)` assertion goes with the field. |
| `EventCatchUpTests.cs` | **1 line** | A `GameState` clone helper copies `Energy`. |
| `DataValidationTests.cs` | **2** | Event-pack validators read `EnergyDelta` (§10 drops the field). |

### 11.5 Untouched (energy appears only in a comment)

`AmbientStateMachineTests.cs` (10) · `HudDockMetricsTests.cs` (7) · `MilestoneFacadeTests.cs` (6) —
doc-comment citations of SPEC-energy only. Comment refresh is optional and counts as zero edits.

### 11.6 THE LEDGER

```
609  current, green
−36  retired      (EnergyTests 24 + SleepWakeRuleTests 7 + PacingTests 4 + DataValidationTests 1)
+11  re-homed     (OfflineCatchUpTests 9 + SaveMigrationTests 2)
+27  new          (Spec C 16 — §12; Spec D 11 — SPEC-economy-migration §7)
= 611  after Specs C+D
```
Specs A (**+18**) and B (**+21**) bring the Phase-2 exit target to **650**. Any other number is a defect.

*(Corrected at Phase-1 revision 1 per Spec B flag F-B10: Spec B gained test 21,
`SpendersWeek_MissesRentAtDaySeven`, the reachable-missed-bill pin. Spec A's count stayed at 18 — its
two allocation defects were fixed by extending tests 9 and 10 rather than adding one, deliberately to
keep this ledger stable. `609 − 36 + 11 + 27 + 18 + 21 = 650`.)*

## 12. Test cases (EditMode — 16 new for Spec C)

1. `Energy_TypesAndFieldsAreGone` — reflection over the `Game.Core` assembly: no type named
   `EnergyService` or `EnergyConfig`; `typeof(GameState).GetField("Energy") == null`;
   `typeof(SimSnapshot).GetField("Energy") == null`; `typeof(CatchUpSummary).GetField("EnergyRestored") == null`.
   **The removal pin — never delete.**
2. `PublishBlockReason_InsufficientEnergyDeclaredButUnreachable` — the member exists and its numeric
   value equals its pre-Spec-C value (R3); publishing a Tutorial+Premium at cash 0 returns
   `InsufficientFunds`, and no code path in a 200-post fuzz ever returns `InsufficientEnergy`.
2b. `Cta_IsAlwaysCreate` — after boot, a full session, a publish, cash 0 and `BillArrears = 40`:
   `Shell.CtaMode == CtaMode.Create` at every step. **Spec A G3's Presentation-side pin.**
3. `Clock_SpeedIsNeverWrittenByProduction` — E1′: boot → session → publish → night bed tap → day bed
   tap; `Clock.Speed == 1.0f` throughout (asserted after each step).
4. `BedInteraction_ResolveByNight` — `Resolve(true) == AmbientSleep`, `Resolve(false) == Denied`.
5. `DayRollover_AccumulatesInAndOut` — within one day: credit 24, spend 80, credit 13 ⇒
   `DayCashIn == 37`, `DayCashOut == 80`, `NetCash == −43`, and `NetCash == cash − cashAtDayStart`.
6. `DayRollover_ResetsAtBoundary` — after `DayAdvanced`: `DayCashIn == 0`, `DayCashOut == 0`,
   `DayStartFollowers == state.Followers`, **`HustleTicksUsedToday == 0`** (R4's pin).
7. `DayRollover_FiresAfterPayoutsAndBill` — day-7 boundary with rent due: observed order is
   post-payout `CashChanged` → `BillPaid` → `DayRolled`, and `summary.CashOut` **includes** the $40.
8. `DayRollover_WorkedExamples` — §6.1/§6.2/§6.3 exactly: `(28, 0, +5, 1, 0)`, `(5, 25, +8, 2, 0)`,
   `(21, 65, +30, 4, 0)`, with `DisplayDay` **2 / 3 / 7**.
9. `DayRollover_SuppressedDuringCatchUp` — `Suppressed = true`, `AdvanceTicks(24)` (3 days) ⇒ **zero**
   `DayRolled`; after clearing, the next boundary fires exactly one with correct accumulators.
10. `DayRollover_DeferredDuringCreationSession` — a stage commit crosses a boundary with a session
    active ⇒ 0 events; `SessionEnded()` ⇒ exactly 1, carrying the boundary's numbers. Killing the
    session instead also emits exactly 1.
11. `Burnout_SteadyStateAtThreeTickCadence` — publishes at ticks 0, 3, 6, 9, 12 ⇒ `k` = 0, 1, 2, 2, 2
    and permille 1000, 650, 400, 400, 400. Publishes at 0, 8, 16 ⇒ `k` = 0, 0, 0.
12. `SpamVsPaced_HourlyYield` — pure arithmetic over §7.3: per-post likes **466** (`k=0, S 21`) vs
    **141** (`k=2, S_eff 8`); hourly `94·466 = 43 804` vs `180·141 = 25 380`; ratio `1.7259…`; and
    followers/hour `3 706` vs `1 724`, ratio `2.150…`. **The pacing pin — never delete.**
13. `Freshness_CollapsesOnFourthRepeat` — history `["cooking","cooking","cooking","cooking"]`,
    resistance 1.0 ⇒ `ComputeFreshness == 1`; a 5-topic rotation ⇒ `10`; and the Vlog/Scrappy
    `sumPermille` at `F=1` is **4800** ⇒ `S == 14`.
14. `DayTint_TableAndComposite` — `DayTint.For` for tickOfDay 0..7 matches §8.2; `For(8) == For(0)`;
    the four §8.2 composites over `#8C6243` are **(140,98,67) / (156,112,76) / (161,105,72) /
    (103,80,76)**; `OnValidate` rejects an alpha of 0.5.
15. `GameTime_DisplayDayIsOneIndexed` — `DisplayDay(0,8) == 1`, `DisplayDay(7,8) == 1`,
    `DisplayDay(8,8) == 2`, `DisplayDay(56,8) == 8`; and `DaySummary.DisplayDay` at
    `DayAdvanced(7) == 7`.
16. `RoomTint_DoesNotSwallowBedTap` — EditMode-testable half: the tint element's `pickingMode` is
    `Ignore` and `childCount == 0`, and it is `_wrapper`'s last child while `#bed-hit` is a descendant
    of `_diorama`. *(The real-click half is a gate-evidence requirement, §14.)*

## 13. Implementation order (each step leaves the project compiling and green)

0. *(prereq)* Spec D's `MigrationV5ToV6` and the v6 codec land **first** — the `GameState` field
   deletion in step 3 is uncompilable before the codec stops reading `energy`.
1. Archive-move `EnergyTests.cs` + `SleepWakeRuleTests.cs` to `_retired/`; create `OfflineCatchUpTests.cs`
   with the 9 re-homed tests **still referencing energy**. *(Suite: 609 − 31 + 9 = 587, green.)*
2. `GameTime.DisplayDay` + `BedInteraction` + `DayTintConfig`/`DayTint` + `DayTintConfigSO` + asset +
   tests 4, 14, 15. *(pure, nothing wired)*
3. Delete `EnergyService`/`EnergyConfig`/`EnergyConfigSO`/asset, `GameState.Energy`/`EnergyUnset`
   (move the sentinel into `MigrationV2ToV3`), `SimSnapshot.Energy`, `CatchUpSummary.EnergyRestored`,
   the `SimulationFacade` energy param/property/event and the publish-time spend. Fix every call site.
   Apply §11.3–§11.5 test edits. + tests 1, 2. *(This is the big red-to-green step; do nothing else in it.)*
4. `EventEffects.EnergyDelta` drop + `EventChoiceEntry`/`EventSO` + `EventService` ctor + the 14
   assets + `EventCardViewModel`'s energy row + §11.4's `EventServiceTests`/`EventEffectTests`/
   `DataValidationTests` edits.
5. Delete `SleepFlowState`, the wake catcher, the REST subscription; rewire the bed tap to
   `OnBedTapped`; `IsBedAvailable` → `IsNight`. + tests 2b, 3.
6. `DayRolloverService` + `DaySummary` + the 3 save keys (rides Spec D's v6) + facade wiring +
   construction-order pin + **Spec B's `hustleDayIndex` deletion and lazy-reset removal (R4)** +
   tests 5, 6, 7, 8, 9, 10.
7. `ToastView.Show(text, isSummary)` + `.toast-pill--summary` + `UIRootController.OnDayRolled` +
   the `DAY {n}` pop.
8. `room-ambient-tint` element + the `Ticked` cross-fade + test 16.
9. UI removal sweep: HUD bar energy elements, `#energy-tray` → `#wallet-dock`, `SetEnergyFull` →
   `SetCreateReady` driven by `!Pacing.IsBurnoutNext`, `ShellChipText` REST arm, `SummaryCardView`
   energy row, the 9 USS/UXML files.
10. Tests 11, 12, 13 (the pacing pins) + the §14 evidence set.

## 14. Gate evidence (beyond green tests)

1. **Real-click audit of `#bed-hit` with the tint live at night alpha**, three camera offsets
   (bed on-screen left, centred, off-screen) × two aspect ratios — including the offset where it must
   *fail* to fire. 7th tap-swallow encounter; assume guilt.
2. A recorded ~90 s play crossing three midnights: three day-summary toasts with correct numbers, the
   tint stepping 12:00 → 18:00 → 21:00 → 00:00 → 06:00, and the creator walking to bed at 21:00 and up
   at 06:00 **with no screen change and no clock-speed change**.
3. A cold boot after 4+ real minutes away: the Welcome Back card appears and **zero** day toasts do.
4. Console clean; `Game.Core` still `noEngineReferences`.

## 15. FLAGS — for orchestrator ruling

1. **F-C1 — `RealSecondsPerGameDay = 32` produces 79–94 game-days per real hour** (§7.3), which makes
   Spec B's 7-day narrative a ~4-real-minute experience and makes weekly bills fire ~12×/hour. R1
   freezes the clock, so I have not touched it. **Escalate to the human**: the master knob is one asset
   field (32 → 48 costs nothing but a re-run of Spec B §7).
2. **F-C2 — the events' 13 energy deltas.** Default built = **DROP** (§10). The design-coherent answer
   is cash, but `EVENT-PACK-v1.md` records a **human "NO cash effects" ruling**. **This is the one
   question only the human can answer**, and the conversion table is pre-computed so a "yes" is a
   30-minute change. *(Tick conversion evaluated and rejected — advancing the clock reduces burnout.)*
3. **F-C3 — hustle-idling out-earns creating below ≈630 followers** (§7.4). Recommend accepting +
   taking lever 2 (`MaxTicksPerDay` 4 → 3, data-only, guardrail unaffected) if it shows in playtest.
4. **F-C4 — the baked-day window is improved but not fixed** by the tint (§8.4). A `window_night`
   overlay prop is a small sprite-artist task; recommend deferring to the Phase-4 art batch.
5. **F-C5 — `ScreenKind.Sleep`, `CtaMode.Rest`, `AppShellView.SetCtaMode` and `Shell.RestClicked`
   survive as declared-but-inert** (append-only, consistent with R3). ~25 lines of dead-but-harmless
   Presentation code. Alternative is deleting an enum member, which the house rule forbids.
6. **F-C6 — `DisplayDay` makes the HUD clock chip 1-indexed**, a visible change to a shipped element
   (`D0` becomes `D1`). One line, and it is the only way the toast's day number and the chip agree.
7. **F-C7 — R4 deletes one of Spec B's save keys** (`hustleDayIndex`) and one of its code branches.
   Stated here so the implementer builds one mechanism, not two. Spec B test 4 is unaffected.
8. **F-C8 — 36 existing tests retire and ~30 more are edited.** The zero-existing-test-edits norm is
   formally suspended for this plan only. Archive-move, never delete (§11).

## 16. Out of scope

Creation costs / budget tiers (Spec A) · hustles / bills / the consequence week (Spec B) · the v6
migration transform (Spec D) · the wallet-delta chip's visuals and the Bills screen (plan Phase 4) ·
flavor copy for the summary toast (Phase 3) · a night-sky sprite · a "skip to tomorrow" button ·
`RealSecondsPerGameDay` retuning · post-list pruning (`GameState.Posts` still grows unbounded — the
180-posts/hour figure in §7.3 makes this a *nearer* problem than it was; logged, not solved) ·
sound · haptics.

---
SPEC END (C)
