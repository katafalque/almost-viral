<!-- Spec authored by unity-game-architect 2026-08-23; orchestrator-saved verbatim. HUMAN RULINGS 2026-08-23: F1 accepted (no game-clock night; energy-gated sleep), F2 accepted (REST CTA morph, no forced auto-sleep), F3 accepted (no lastSeenUnixMs field; envelope savedAtUnixMs is single authority). §2.4 economy-table verdict accepted (no re-gate). -->


# SPEC: Energy & Day Cycle (PLAN-mechanics-campaign Stage 4)

**Feeds:** Stage 4 item 2 (implementer). **Assumes shipped:** save v2, economy+gear, trends, deferred session start, 256 green EditMode tests.

## 0. Verified facts from the code (everything below is built on these, not guesses)

| Fact | Source |
|---|---|
| `GameClock`: `MaxTicksPerAdvance = 64`, `Advance(double)` **keeps the un-drained accumulator** when it hits the cap (`GameClockTests.Advance_LongStall…` proves `Advance(70.0)` → 64 ticks, then `Advance(0.0)` → 112) | `Core/GameClock.cs`, `Tests/GameClockTests.cs` |
| `Speed` exists (`float`, default 1) and multiplies the real delta before accumulation; nothing in the shipped game ever writes it | `Core/GameClock.cs` (grep: no writer) |
| `RestoreTo(int)` throws if `TotalTicks != 0` — restore-before-advance only | `Core/GameClock.cs:38` |
| A game day = **5.0 real s**, **8 ticks/day** ⇒ **0.625 real s/tick**; post lifetime 14 days = 70 real s | `BalanceConfig.Default()` |
| `PostSimulator.OnTicked` does likes → (day boundary) cash → followers → `PostDayAdvanced` → `PostCompleted`; cash uses `state.Followers` **before** that day's conversion | `Core/PostSimulator.cs:51-101` |
| `SimulationFacade` construction order is pinned (SPEC-trends §8): clock → Trends → `DayAdvanced` rebroadcast → `PostSimulator` → RegisterPost loop | `Core/SimulationFacade.cs:70-93` |
| `TrendService.EnsureCycle` self-heals on any clock jump (±n cycles) — **verified**, no Resync API needed | `Core/Trends/TrendService.cs:83-101` |
| Envelope already carries `savedAtUnixMs`, written by `SaveService.Save` from `_nowUnixMs()`, **never read back**; `LoadResult` does not expose it | `Core/Saves/SaveService.cs:44-59`, `LoadResult.cs` |
| `SaveController` T3 = `OnApplicationPause(true)` → `ForceSave()` (guarded by `_facade == null`) | `Presentation/Saves/SaveController.cs:99` |
| Migrations are config-free by rule; `MigrationV1ToV2` writes literal `0` for cash for exactly this reason | `Core/Saves/MigrationV1ToV2.cs` |
| Ambient night = **device local time 22:00–06:00**, `INightWindow`/`LocalTimeNightWindow`, polled 1×/s in `UIRootController.Update`; the §3.5 ruling says a game-clock night is unusable at 5 s/day | `Presentation/Character/LocalTimeNightWindow.cs`, `UIRootController.cs:522-529` |
| `AmbientState.Sleeping` + `Anim_Sleeping.asset` + `char-sleeping-slot` at room px (1,184) + `FxKind.Zzz` all exist and work | `RoomDioramaView.cs:113,168-172,350` |
| Bed is a prop sprite 200×69 at room (0,332); every diorama element is `PickingMode.Ignore` | `RoomDioramaView.cs:116`, STATUS S2.3-r2 |
| Pip strip already exists as a **percentage-filled tiled sprite** (`.progress-track` / `.progress-fill`, `ui_score_pip.png` / `_empty.png`, 8×12 native @ 40×60 on screen) | `UI/Theme.uss:433-451` |
| Top bar content row: 140 px tall, `[avatar 100][handle flex-grow, 60px font][follower-stat][cash-stat]`, 80px side padding | `UI/HudBar.uxml`, `Theme.uss:149-214` |
| Publish flow floor = 2.5 s fixed `CreatingFlowState` + 3 taps | `Flow/CreatingFlowState.cs:17` |
| Tests hardcoding schema `2`: `SaveMigrationTests:108`, `:165`, `SaveValidationTests:200`, the `Save_ProducesExpectedJsonText` literal `SaveRoundTripTests:145`. `NewGameFactoryTests:43` compares against `SaveService.CurrentSchemaVersion` (dynamic) | grep |

---

## 1. Goal

Posting costs energy, so the free-fire post button becomes a pacing decision. Energy trickles back with game time and the bed lets you skip the wait at a bounded speed, with a "good morning" summary of what your posts earned while you were out. Close the app mid-curve and reopen: the world has moved on by up to 8 game days, your posts advanced, your energy refilled, and a "welcome back" card tells you exactly what you missed.

---

## 2. Energy model

### 2.1 Constants (all in `EnergyConfigSO` → `EnergyConfig`, none hardcoded)

| Field | Value | Meaning |
|---|---|---|
| `MaxEnergy` | **100** | Pool. |
| `CostPerPost` | **25** | ⇒ **1 pip = 1 post**, 4 pips. |
| `RegenPerTick` | **1** | 8/game-day = 1.6 energy/real-s. |
| `SleepMaxTicks` | **64** | Same ceiling as offline (§5). |
| `SleepClockSpeed` | **2.0** | `GameClock.Speed` while asleep. **Never raise above 4 — it is a direct income multiplier (§4.4).** |

Derived: **25 ticks = 15.625 real s per post** sustained; a full bar = **4 posts** = 12.5 game days ≈ one post lifetime.

### 2.2 Rules

* **Regen** fires on `GameClock.Ticked`: `Energy = min(Max, Energy + RegenPerTick)`. Overflow is **discarded** (no banking) — the pool is the bank; this is what stops "leave the app for a week, come back with 20 posts".
* **Spend** happens at publish only: requires `Energy >= CostPerPost`, then `Energy -= CostPerPost`. Nothing else in the game costs energy (see Out of scope).
* **Can't-post-at-zero** is enforced in Core (`TryPublishPost` returns `InsufficientEnergy`) *and* surfaced before the tap: the Home CTA **morphs from "Create Content" to "REST"** the moment `Energy < CostPerPost`. Tapping REST starts the sleep sequence. The player is never allowed to burn 3 taps + 2.5 s and get refused at the end.
* **New game / migrated save:** energy resolves to **full** (§6.2).
* **Energy consumes zero RNG** — pure integer arithmetic, no `DeterministicRng` call anywhere in `EnergyService` (guarded by test T22).

### 2.3 Pacing: does this close F2?

Publish floor from code = 2.5 s (Creating) + ~1 s of taps ≈ **3.5 s/post**; realistic human ≈ 5 s.

| Scenario | Posts/hour | vs SPEC-money-gear's sequential model (51.4/h) |
|---|---|---|
| **Before** — bot-speed spam | **1,028** | 20× |
| **Before** — realistic spam | **720** | 14× |
| **After** — passive (regen only; flow time overlaps regen, so it is `max(15.625, 3.5)`) | **230** | 4.5× |
| **After** — perfect sleep micromanagement (§4.4 math) | **377** | 7.3× |

⇒ a **2.7–4.5× reduction**, which is exactly the "spam ≈ 3–5× the table" gap F2 named. F2 is closed by the mechanic the flag nominated, with no change to the income formula (as F2 demanded).

### 2.4 Does the Stage-2 economy table still hold? **Yes — no re-approval needed.**

The table is denominated in **posts**, not hours, so raw rate cannot break it. The only way overlap distorts it is via follower lag at publish time. At 1 post per 15.625 s = **1 post per 3.125 game days**, with `CurveWeightsPerMille` cumulative 645‰ by day 3 / 882‰ by day 6 / ~950‰ by day 9, the steady-state pending (undelivered) follower gain is ≈ 0.355 + 0.12 + 0.05 + 0.02 ≈ **0.55 posts' worth**. At table row "post 10" (435 followers, +47/post) that is a **~26-follower / ~6% deficit**, → ~4% fewer likes → **~5% less cash per post**. The table already declares itself ~2% optimistic on `M`, ~$0.5/post optimistic on flooring, and **excludes gear income growth entirely** (which pushes the other way, harder). Verdict: inside its own stated error bars. **The sequential model remains the honest conservative floor and the approved pricing/pacing stands unchanged.**

---

## 3. Night window — one authority, decided

**Decision: no new night window is added. Ambient visual night stays on device local time (22:00–06:00). Sleep is gated by *energy*, not by time of day.**

Arithmetic that forces this: a game day is 8 ticks × 0.625 s = 5.0 real s. A 22:00–06:00 window is 8/24 of a day = **2.67 ticks = 1.67 real seconds**. Gating the bed on that means the bed becomes tappable for 1.67 s out of every 5 s — **it would flicker on and off 12 times a minute**, and a player who wants to rest would have to time-attack a 1.7-second window. That is not a mechanic, it is a reflex test. The shipped `SPEC-pixel-pivot-phase4` §3.5 ruling ("real device local time, not the game clock — a last-N-ticks rule would flip the pose every ~1.25 s") is still correct and Stage 4 gives no reason to revisit it.

**Consequences, binding:**
* `INightWindow`, `LocalTimeNightWindow`, `LocalTimeNightWindowTests` — **untouched, zero edits**. Same for `UIRootController`'s 1 Hz night poll and `_debugForceNight`.
* Where the plan says "night window on the existing clock", what Stage 4 actually takes from the clock is the **day boundary** (`DayAdvanced`), which is what the wake/welcome-back summary counts in ("2 days passed").
* **No sleep bonus at night.** Conservative per the brief, and it would be a timing puzzle for the reasons above.
* Ambient `Sleeping` (device night) and mechanical sleep can coexist: mechanical sleep uses `ForceState`-equivalent entry and, on wake, `SetScreen(Home)` re-derives — if it happens to be 2 a.m. on the device, the character goes back to the ambient sleeping pose. That reads correctly and needs no special case.

⚠️ **F1 (flag for the human):** this is a deviation from the plan's literal wording. Cheapest reversal if you want a game-clock night anyway: add `int NightStartTickOfDay` to `EnergyConfig` and a `bool IsGameNight` on the clock, and use it only as a **cosmetic** cue (e.g. the bed glows) — ~20 lines, no mechanical gate. Do not make it a gate.

---

## 4. Sleep

### 4.1 Entry points

1. **Tap the bed** (any time, on Home, session active).
2. **Tap the CTA when it reads REST** (`Energy < CostPerPost`). This is the "auto at empty energy" the plan asks for, in its non-hostile form: the game routes you to bed the moment posting is impossible, **but never hijacks an idle player mid-watch**. A true auto-sleep (force the cinematic when energy hits 0 on its own) is rejected — it would steal control while the player is watching their post curve tick, which is the game's core idle pleasure. ⚠️ **F2** — one-line change if you want literal auto-sleep.

### 4.2 Sequence (state machine)

`SleepFlowState : IFlowState` owns a private 3-phase enum machine (`WalkingToBed → Asleep → Waking`), matching the project's existing enum+transition-table style rather than the skill's class-per-state pattern. Justification (state-machine-architect, adapted): the skill's `StateMachine<TContext>` + `IState<T>` class explosion is not earned by 3 linear, mutually-exclusive phases inside one flow state — `AmbientStateMachine` set this precedent for exactly this reason and it is documented in its header. What is taken from the skill: **transition logic lives inside the phase handler, never in the caller**; a single `PhaseChanged` hook for debugging; **types/enums, never strings**; the context object (`UIRootController`) carries the shared data.

| Phase | Enter | Exit condition |
|---|---|---|
| `WalkingToBed` | `ShowScreen(ScreenKind.Sleep)`; `_ambient.BeginSleepSequence()`; snapshot sim state | `AmbientStateMachine.ReachedBed` **or** 2.0 s timeout (safety) |
| `Asleep` | `clock.Speed = SleepClockSpeed`; record `startTick` | `Energy == Max` **or** `clock.TotalTicks - startTick >= SleepMaxTicks` **or** player taps anywhere ("tap to wake") |
| `Waking` | `clock.Speed = 1.0`; diff snapshot → `CatchUpSummary`; `ShowScreen(Home)` (ambient re-derives, character stands at the bed waypoint); show the summary card titled **"Good morning"** | card dismissed → `HomeFlowState` |

**Time acceleration mechanism:** `GameClock.Speed = 2.0` only. The existing `GameBootstrap.Update → Facade.Advance(Time.deltaTime)` pump does all the work — **no `AdvanceTicks` shortcut during sleep**, deliberately (§4.4). `Exit()` unconditionally restores `Speed` to the value captured on entry, and `OnApplicationPause(true)` force-exits the sleep before `SaveController` writes (so **sleep never survives a background/resume**, and no "asleep" flag is ever persisted).

### 4.3 Ambient additions (additive, ~15 lines, existing tests unaffected)

```
AmbientStateMachine:
  public event Action ReachedBed;
  public void BeginSleepSequence();   // targets waypoint index 0 (x = 72f, the leftmost, beside the bed),
                                      // sets facing, SetCurrent(Walk), keeps _isHomeContext so Tick() drives AdvanceWalk
  // Arrive(): if a sleep was requested -> _isHomeContext = false; SetCurrent(Sleeping); ReachedBed?.Invoke();
  //           else -> EnterHomeIdle()   (unchanged path)
```
`ScreenKind.Sleep` is appended **last** in the enum (Title/Shop precedent). `UIRootController.ShowScreen` must **not** call `_ambient.SetScreen(ScreenKind.Sleep)` (it would fall into the "Home, not night" branch and start random walks) — guard: `if (inGame && kind != ScreenKind.Sleep) _ambient.SetScreen(kind);`. Zzz FX need no work: `Anim_Sleeping`'s `FxKind.Zzz` already fires from `RoomDioramaView`.

**Bed tap target:** one new `bed-hit` element inside `RoomDioramaView` at room rect (0, 332, 200, 69) with `PickingMode.Position` and a `ClickEvent` callback → `public event Action BedClicked`. (`PickingMode.Ignore` on the diorama wrapper does not block pickable children.) At ×5 that is 1000×345 device px, far above the 132 px floor. **Implementation check:** confirm Home's `feed-sheet` does not occlude the bed rect at portrait and at 4:3; if it does, shrink the hit rect to the visible band and rely on the REST CTA as the primary affordance.

### 4.4 Exploit ceiling — the invariant that makes this safe

> **Invariant E1.** Regen is uniform per tick, awake or asleep, and sleep grants **no** bonus energy. Therefore sleeping is *exactly* equivalent to waiting the same number of game ticks; the only quantity sleep changes is the real-seconds-per-tick ratio, bounded by `SleepClockSpeed`. **The maximum multiplier a player can extract from the bed — on energy, likes, cash, followers, everything — is exactly `SleepClockSpeed` (2×), and only while doing nothing else.**

This is why there is no "well-rested bonus" and no instant `AdvanceTicks` sleep. Both were designed and rejected: in a game whose day is 5 real seconds, *any* on-demand time grant is an income multiplier, and a per-day or per-night bonus is unbounded because days are cheap (a +50 bonus per night at an instant-advance sleep is ~2,900 posts/hour — worse than the exploit we are fixing). The one safety number is `SleepClockSpeed`.

Sleep-micromanagement steady state (the 377/h row above): asleep = 3.2 energy/s, awake = 1.6; the player must be awake ≈3.5 s per publish, contributing 5.6 energy; `3.2·t + 5.6 = 25 → t = 6.06 s`; cycle = 9.56 s.

---

## 5. Offline catch-up v1

### 5.1 Ticks

```
TicksFor(elapsedMs, realSecondsPerTick):
    if elapsedMs <= 0            -> 0                 // device clock moved backwards
    raw = floor(elapsedMs / (realSecondsPerTick * 1000))     // 625 ms/tick
    return clamp(raw, 0, GameClock.MaxTicksPerAdvance)        // 64
wasCapped = raw > 64
```
Speed is ignored (catch-up is always 1×). **Player-facing meaning of the 64 cap: "while you're away, the world advances at most 8 game days" ⇒ at most +64 energy (2.5 posts) and at most 8 of any post's 14 days.** Being away 10 minutes and 10 hours give the same result; this is a deliberate, stated ceiling (and it is also the mitigation for device-clock cheating).

### 5.2 Advance mechanism — new Core API

```
GameClock:
    /// Fires Ticked/DayAdvanced for exactly `ticks` ticks. Ignores IsPaused and Speed,
    /// never touches the sub-tick accumulator. Clamps to [0, MaxTicksPerAdvance];
    /// returns the number actually advanced.
    public int AdvanceTicks(int ticks);
```
**This is mandatory — do not implement catch-up by calling `Advance(elapsedSeconds)`.** Proven hazard: `Advance` retains the un-drained accumulator at the cap (`GameClockTests.Advance_LongStall…`), so feeding it 2 hours would leave ~11,456 ticks parked in the accumulator and the game would then fast-forward 64 ticks *per frame* until drained. `AdvanceTicks` is the second additive `GameClock` change of the project (after `RestoreTo`), same precedent, same justification style.

Because `AdvanceTicks` drives the identical `Ticked`/`DayAdvanced` path, **"catch-up ≡ online play tick-for-tick" is structural, not a coincidence** — and directly testable (T15).

Interactions, all free: in-flight post curves advance normally; day boundaries credit cash then followers in the normal order; `TrendService.EnsureCycle` rotates correctly across any number of cycles (verified in code, tested in T17); energy regen rides the same `Ticked` (T14).

### 5.3 Summary payload

```
readonly struct SimSnapshot { int Followers; long Cash; int Energy; long TotalLikes; int CompletedPosts; }
    static SimSnapshot Capture(GameState state, EnergyService energy /*nullable*/);

readonly struct CatchUpSummary {
    int  TicksAdvanced;      int  DaysAdvanced;   // TicksAdvanced / TicksPerGameDay, floor
    bool WasCapped;          long RealSecondsAway;
    int  LikesGained;        long CashEarned;     int FollowersGained;
    int  EnergyRestored;     int  PostsCompleted;
    bool HasContent => TicksAdvanced > 0;
}

static class OfflineCatchUp {
    static int TicksFor(long elapsedMs, double realSecondsPerTick);
    static CatchUpSummary Apply(SimulationFacade facade, long elapsedRealMs);   // snapshot → AdvanceTicks → diff
}
```
Diffing snapshots (rather than counting events) is what makes `Apply` a **pure function of (state, elapsedMs)** and keeps the determinism test trivial.

### 5.4 Where it hooks

**Cold boot / Continue** — `GameBootstrap.ContinueGame()`, after the facade is constructed and **before** `IsSessionActive = true` / `SessionStarted` fires:
```
elapsed = now - result.SavedAtUnixMs            // new additive LoadResult field, §6.4
if (result.Outcome == Loaded && result.SavedAtUnixMs > 0)
    LastCatchUp = Facade.CatchUp(elapsed)
```
Running before `SessionStarted` means **nothing is subscribed yet** — no 64 heart bursts, no counter tweens, and `UIRootController.RebuildFeedFromSave` then rebuilds from the already-caught-up state. Free correctness. Skipped entirely on `StartNewGame`, on `NoSaveFound`, on corruption recovery, and when `savedAtUnixMs <= 0` (which is the `saved-at-unknown` case: pre-Stage-0 dev saves and the in-memory test store — otherwise they would silently receive a free 8-day advance).

**Pause-resume** — `GameBootstrap.OnApplicationPause`: on `true`, record `_pausedAtUnixMs`; on `false`, if the session is active and `_pausedAtUnixMs > 0`, `Facade.CatchUp(now - _pausedAtUnixMs)`. Uses memory, not the save file (equivalent, and independent of `SaveController`'s own pause handler on the same GameObject — the two do not order-depend). Here subscribers **are** live, so `SimulationFacade` raises `CatchUpStarted` / `CatchUpCompleted(summary)` around the advance; `UIRootController` sets `_inCatchUp` and, while set, **ignores every per-post event** (`LikesTicked`, `PostDayAdvanced`, `PostCompleted`, `PostCashEarned`), then on completion calls a new `ResyncFeedFromState()` — extracted verbatim from the hydration half of `RebuildFeedFromSave` (`vm.ApplyLikesTick(0, p.LikesSoFar)` + `ApplyDayAdvanced` + `ApplyCompleted` + recount `_activePostCount`). `FollowersChanged`/`CashChanged` are **not** suppressed: the HUD counters tweening up to the new totals is the welcome-back moment.

### 5.5 The card — what it shows

Shown only when `summary.HasContent`. One view, two titles:

| | Sleep | Offline |
|---|---|---|
| Title | **"Good morning"** | **"Welcome back"** |
| Subtitle | "You slept for **{Days} days**" (omit if 0) | "You were away **{humanized RealSecondsAway}**" + when `WasCapped`: "(the world moves up to 8 days while you're away)" |

Body rows, in this fixed order, each **omitted when zero**:
`⚡ +{EnergyRestored} energy` · `♥ +{LikesGained} likes` · `$ +{CashEarned}` · `+{FollowersGained} followers` · `{PostsCompleted} post(s) finished`
Footer: one button, "Let's go". Scrim tap also dismisses (the S2.4b-proven pattern).

Not on first run, not on New Game, not when 0 ticks advanced.

---

## 6. Save v2 → v3

### 6.1 Fields

* `GameState.Energy` (int), field initializer = **`GameState.EnergyUnset` (−1)**. Every other `GameState` field is unchanged.
* **No `lastSeenUnixMs` field is added.** ⚠️ **F3 — deviation from the plan's literal "energy + last-seen timestamp".** The envelope's `savedAtUnixMs` already exists, is already written at exactly the right moments (T1 publish, T2 every 7 days, **T3 on background**, T4 on quit) and has been written-not-read since Stage 0 for precisely this. A second timestamp inside `state` would need its own writer and could silently disagree with the envelope — two truths for one fact. It is also file metadata, not world state, and the state POCO has stayed world-only by design (cf. "TickLikes derived, not saved"). Instead: **`LoadResult` gains `SavedAtUnixMs`** (additive trailing ctor param defaulting to 0, so no test that constructs a `LoadResult` breaks). Reversal cost if you disagree: ~10 lines.

### 6.2 The full-energy migration, solved

Migrations are config-free (v0→v1 and v1→v2 precedent) but energy must initialise to **full**, which requires `MaxEnergy`. Resolution: the **sentinel is the same value as the field default**.

* `MigrationV2ToV3` (config-free, mirrors `MigrationV1ToV2` line for line): `schemaVersion → 3`; `if (!state.TryGet("energy")) state["energy"] = -1`.
* `EnergyService` ctor (the first config-aware layer to touch the state) does the one line that covers *all three* cases — migration, brand-new game, and a designer lowering `MaxEnergy`:
  `state.Energy = state.Energy < 0 ? cfg.MaxEnergy : Math.Min(state.Energy, cfg.MaxEnergy);`
* Therefore `NewGameFactory` needs **no change**: a fresh state carries −1 and resolves to 100 at facade construction.

### 6.3 Why v3 at all (and the alternative rejected)

`energy` is written as a **`RequireInt`** key, which is what forces a migration (SPEC-trends §6.3's own rule: bump the version only when a `Require*` key appears). The additive-TryGet-default route would work mechanically and need no v3 — it is rejected because (a) the plan and the campaign acceptance list both name v3 and reserve it for this, (b) energy is the game's new gating resource and a silently-defaulted gate is exactly the thing that should be explicit on disk, (c) it exercises the migration pipeline a third time, which the campaign acceptance requires.

### 6.4 Canonical v3 write order

Envelope unchanged: `schemaVersion, savedAtUnixMs, ticksPerGameDay, state`.
State body — **`energy` inserted immediately after `cash`** (the two consumable resources adjacent, mirroring how `cash` was inserted after `followers`):

```
seed, followers, cash, energy, nextPostIndex, clockTotalTicks,
ownedGearIds, recentTopicIds, posts
```
`posts[]` entries: **no change** (still `… wasOnTrend, trendBonusLikes, daysCompleted`).

### 6.5 Validation

* **Hard:** `energy < -1` → corrupt (`"energy < -1"`). No upper hard bound (a designer lowering `MaxEnergy` must never brick a save).
* **Soft:** none in `SaveService` — the upper clamp lives in `EnergyService` (§6.2), which keeps `SaveService` free of any `EnergyConfig` dependency.

### 6.6 Authorized existing-test updates — exhaustive (mirrors SPEC-trends §6.3 discipline)

**Any other red test is a spec bug: report it, do not patch it.**

1. `SaveRoundTripTests.Save_ProducesExpectedJsonText` — literal: `"schemaVersion": 3`, and `"energy": -1,` inserted after `"cash": 342,`. (`BuildCanonicalState` leaves Energy at its default.)
2. `SaveMigrationTests.Load_MigratesV1PayloadToV2` — line 108 `2` → `3`; rename → `…ToCurrentVersion`; add `Assert.AreEqual(GameState.EnergyUnset, result.State.Energy)`.
3. `SaveMigrationTests.Load_MigratesVersionZeroPayloadToCurrentVersion` — line 165 `2` → `3`.
4. `SaveValidationTests.Load_PreTrendV2Payload_DefaultsTrendFieldsAndDoesNotMigrate` — line 200 `2` → `3` (line 199 `LoadedFromVersion == 2` stays); rename → `Load_PreTrendV2Payload_DefaultsTrendFieldsAndMigratesToV3` (it now migrates; the test's real intent, trend-field defaults, is preserved).
5. `GameState.SchemaVersion` default `2 → 3` alongside `SaveService.CurrentSchemaVersion = 3` (the S2.2 precedent) — this keeps `NewGameFactoryTests:43` green **unmodified**.

---

## 7. HUD energy pips

**Reuse the shipped pip strip verbatim — zero new art.** `.progress-track` (`ui_score_pip_empty.png`, repeat-x, 40×60) + `.progress-fill` (`ui_score_pip.png`) is already a percentage-driven pip bar; `width: {Energy/Max×100}%` gives partial pips for free and is *by construction* consistent with the score pips.

**Placement.** Wrap the handle in a column and put the bar under it:
```
top-bar__content-row
  ├ avatar (100)
  ├ identity-stack  (column, flex-grow: 1)
  │    ├ handle-label            (60px font)
  │    └ energy-bar  .progress-track  width 160px (4 pips × 8 native × 5), height 60px
  ├ follower-stat
  └ cash-stat
```
60 + 8 + 60 = 128 ≤ the row's 140 px; horizontal budget is ~540 px free against 160 px needed. ⚠️ **F4:** alternative is a full-width strip immediately under the top bar (more prominent, costs 60 px of room view) — 4 USS lines to switch.

**Events / juice** (juice-game-feel, adapted: layered feedback, <0.3 s, no input blocking, easing not linear — DOTween is *not* in this project, so use the existing `Easing` util + per-frame lerp, the shipped `AnimatedCounter` pattern):
* `EnergyChanged(newValue, delta)` → `HudViewModel.SetEnergy(current, max, delta)` → `HudBarView` lerps fill width over **0.25 s ease-out**.
* **Spend** (delta < 0): a 0.12 s coral tint flash on the fill + a −6 % scale punch on `identity-stack`, settling with `Easing`'s back-out.
* **Low** (`Energy < CostPerPost`): `.energy-bar--low` class, fill tinted `--color-accent`, 1.2 s breathing tint loop; the bed gets one sparkle from the existing `FxSpritePool` every 3 s.
* **Regen** ticks: no per-tick effect (8/s would be noise) — only the smooth lerp.
* **Wake/welcome-back card:** slide-up reuse of `ShopMotion`'s sheet curve; the four number rows count up with `AnimatedCounter` staggered 80 ms apart.

---

## 8. API surface

**Game.Core**
```
EnergyConfig { int MaxEnergy; int CostPerPost; int RegenPerTick; int SleepMaxTicks; double SleepClockSpeed; static Default(); }

GameState { public const int EnergyUnset = -1;  public int Energy = EnergyUnset; }

EnergyService(GameState state, EnergyConfig cfg, GameClock clock)
    int Current { get; }   int Max { get; }   int CostPerPost { get; }
    bool CanPost => Current >= CostPerPost;   int PostsAffordable => Current / CostPerPost;
    float Fill01 => Current / (float)Max;
    int TicksToAfford(int posts = 1);          // ceil((posts*Cost - Current) / RegenPerTick), min 0
    event Action<int,int> EnergyChanged;       // newValue, delta
    bool TrySpendForPost();

enum PublishBlockReason { None, InsufficientEnergy }
readonly struct PublishAttempt { bool Success; ContentPiece Piece; PublishBlockReason Reason; int Shortfall; }

GameClock.AdvanceTicks(int ticks) : int

SimulationFacade(..., TrendConfig trends = null, EnergyConfig energy = null)   // appended LAST
    EnergyService Energy { get; }              // null when no EnergyConfig was supplied
    PublishAttempt TryPublishPost(string topicId);
    ContentPiece  PublishPost(string topicId); // unchanged signature; delegates, throws InvalidOperationException if blocked
    CatchUpSummary CatchUp(long elapsedRealMs);
    event Action<int,int> EnergyChanged;
    event Action CatchUpStarted;  event Action<CatchUpSummary> CatchUpCompleted;

LoadResult.SavedAtUnixMs { get; }              // additive trailing ctor param, default 0
```
**Energy is opt-in**, exactly like `eco`/`wallet` in `PostSimulator` (SPEC-money-gear §6): a facade built without an `EnergyConfig` has `Energy == null`, spends nothing and blocks nothing — which is why all 256 existing tests keep passing untouched. `EnergyService` is constructed **after** `PostSimulator` so that within a tick, likes/cash/followers land before `EnergyChanged` (no shared state; pinned only for event-order stability).

⚠️ **Wiring hazard, test it:** `GameBootstrap` must pass `_energyConfig` in **both** `ContinueGame()` **and** `StartNewGame()`. This is precisely the class of defect S3.2b found (`StartNewGame` silently missing `TrendConfig`) — T24 guards it.

**Game.Data:** `EnergyConfigSO` + `ToCore()`; asset `Assets/_Game/Data/EnergyConfig.asset`.

**Game.Presentation:** `SleepFlowState`; `ScreenKind.Sleep`; `AmbientStateMachine.BeginSleepSequence()/ReachedBed`; `RoomDioramaView.BedClicked` + `bed-hit`; `SummaryCardView` + `SummaryCard.uxml`/`.uss`; `HudViewModel.SetEnergy` + `EnergyChanged`; `HomeScreenView.SetCtaMode(CtaMode.Create|Rest)` + `RestClicked`; `UIRootController._inCatchUp` + `ResyncFeedFromState()`; `GameBootstrap.LastCatchUp` + pause/resume hooks.

---

## 9. Test cases (Game.Tests, EditMode) — 24

*All numbers below are binding. Write the tests before the code.*

**Energy core**
1. `Regen_AddsOnePerTick` — Energy 40, `AdvanceTicks(10)` → **50**.
2. `Regen_ClampsAtMaxAndDiscardsOverflow` — Energy 96, `AdvanceTicks(10)` → **100** (not 106).
3. `Spend_FourPostsDrainsFullBar` — Energy 100, 4 × `TryPublishPost` → 75 / 50 / 25 / **0**, all `Success`.
4. `Spend_FifthPostBlocked` — from state 3, 5th attempt → `Success == false`, `Reason == InsufficientEnergy`, `Shortfall == 25`, Energy still 0, `state.Posts.Count == 4`, `NextPostIndex == 4` (**nothing is mutated on a blocked publish**).
5. `Spend_BlockedOneShortThenAllowedAfterOneTick` — Energy 24 → blocked (shortfall 1); `AdvanceTicks(1)` → 25 → publish succeeds → 0.
6. `TicksToAfford_ExactValues` — Energy 0 → 25; Energy 24 → 1; Energy 25 → 0; `TicksToAfford(4)` at Energy 0 → 100.
7. `PublishPost_ThrowsWhenBlocked` — `Assert.Throws<InvalidOperationException>`.
8. `EnergyDisabled_WhenNoConfigSupplied` — facade built without `EnergyConfig`: `Energy == null`, 10 publishes all succeed, `state.Energy` untouched at −1.

**Sleep (Core-side arithmetic only; the walk/animation is Presentation)**
9. `SleepTargetTicks_FromEmpty_ClampsToSleepMaxTicks` — Energy 0 → needed 100 → target **64**.
10. `SleepTargetTicks_NearFull` — Energy 90 → target **10**; after `AdvanceTicks(10)` Energy == 100.
11. `AmbientStateMachine_BeginSleepSequence_WalksThenSleeps` — from Idle at waypoint 1 (112f): `BeginSleepSequence()` → `Current == Walk`, facing −1; tick until arrival → `ReachedBed` fired **once**, `Current == Sleeping`, `WaypointIndex == 0`. Then `SetScreen(Home)` → `Current == Idle`, `CharacterCentreX == 72f`.

**Catch-up: ticks & boundaries**
12. `TicksFor_TenSeconds` — 10,000 ms → **16** ticks, `WasCapped == false`.
13. `TicksFor_ExactlyAtCap` — 40,000 ms → **64**, `WasCapped == false` (raw == cap is not capped).
14. `TicksFor_TwoHours_Caps` — 7,200,000 ms → raw 11,520 → **64**, `WasCapped == true`; `EnergyRestored` from Energy 0 → **64**.
15. `TicksFor_SubTick_And_Negative` — 300 ms → 0; −5,000 ms → 0; both produce a summary with `HasContent == false` and leave `clock.TotalTicks` unchanged.

**Catch-up: determinism (the gate)**
16. `CatchUp_IsTickForTickIdenticalToOnlinePlay` — two facades from two deep copies of the same fixture; A: `CatchUp(10_000)`; B: 16 × `Advance(clock.RealSecondsPerTick)`. Assert `JsonWriter.Write(SaveCodec.Write(envelope), pretty:true)` is **string-identical** for both.
17. `CatchUp_IsAPureFunctionOfStateAndElapsed` — same fixture, same elapsed, run twice on independent copies → identical JSON; and `LikesGained/CashEarned/FollowersGained/EnergyRestored/PostsCompleted` identical.
18. `CatchUp_RotatesTrendsCorrectlyAcrossCycles` — clock restored to tick 40 (day 5, cycle 0), `CatchUp(40_000)` → tick 104 → day 13 → cycle 1: `Trends.CurrentTopicId == TrendSelector.TrendForCycle(seed, 1, ids, cfg)` and `TrendChanged` fired **exactly once** (exercises `EnsureCycle`'s +1-cycle `PickForCycle` path — same as online).

**Catch-up: the binding worked example (W-E14)**
19. `CatchUp_WorkedExample_ProducesExactSummary` — fixture = the canonical save state (`seed 12345, followers 137, cash 342, clockTotalTicks 41`, energy **30**) with post 0 (`ScoreSum 23`, `DailyLikes [87,111,68,45,31,21,15,11,7,5,4,3,2,2]`, `PublishTickAbsolute 12`, `LikesSoFar 296`, `FollowersGained 22`, `PendingFollowerFraction 0.42187500000000011`, `CashEarned 18`, `PendingCashMicros 658500`, `DaysCompleted 3`) and `EconomyConfig.Default()`. `CatchUp(10_000)`:

| Quantity | Expected | Derivation |
|---|---|---|
| TicksAdvanced / DaysAdvanced | **16 / 2** | 10000/625 |
| LikesGained | **61** | ages 30-32 = 5+5+5 = 15; ages 33-40 (day 4, 31 split 8) = 31; ages 41-45 (day 5, 21 → [3,3,3,3,3,2,2,2]) first 5 = 15 |
| LikesSoFar after | **357** | 296 + 61 |
| Followers day 3 | 137 → **141** (+4) | qBonus = 0.6+0.4·(23/30) = 0.9066667; rate = 500/5137 = 0.0973331; 45·rate·qB = 3.9711894; +0.421875 = 4.3930655 → floor 4, carry 0.3930655 |
| Cash day 3 | **+3** | rate = 60000+floor(90000·137/4137) = **62980**; 45·62980 + 658500 = 3,492,600 → 3, pending 492,600 |
| Followers day 4 | 141 → **144** (+3) | rate = 500/5141 = 0.0972573; 31·rate·qB = 2.7335796; +0.3930655 = 3.1266452 → floor 3, carry 0.1266452 |
| Cash day 4 | **+2** | followers already 141 (cash before conversion); rate = 60000+floor(90000·141/4141) = **63064**; 31·63064 + 492,600 = 2,447,584 → 2, pending 447,584 |
| **Summary** | Likes **+61**, Cash **+5** (342→347), Followers **+7** (137→144), Energy **+16** (30→46), PostsCompleted **0**, WasCapped false | |

20. `CatchUp_CompletesPostsAndCountsThem` — same fixture with `PublishTickAbsolute = 41 - 108` so the post is at day 13.5; `CatchUp(10_000)` → `PostsCompleted == 1`, `PostCompleted` semantics unchanged, `piece.IsComplete`.

**Save v3**
21. `Migration_V2ToV3_SetsEnergyUnsetAndBumpsVersion` — seed the existing v2 canonical fixture text → `LoadedFromVersion == 2`, `State.SchemaVersion == 3`, `State.Energy == -1`; every other asserted field byte-identical to the pre-trend fixture test.
22. `Migration_V2ToV3_ResolvesToFullEnergyAtServiceConstruction` — take the loaded state from 21, construct a facade with `EnergyConfig.Default()` → `Energy.Current == 100`, and the very next `Save` writes `"energy": 100`.
23. `Save_V3_KeyOrderAndHardValidation` — round-trip Energy 46 → JSON contains `"cash": …,\n    "energy": 46,\n    "nextPostIndex"` in that exact adjacency; a fixture with `"energy": -2` → `RecoveredFromCorruption` with detail containing `energy`; a fixture with `"energy": 500` and `MaxEnergy 100` → loads, then clamps to 100 at service construction (no warning, no corruption).

**Guards**
24. `Energy_AddsNoRngDraws` **and** `BothSessionEntryPointsWireEnergy` — (a) publish the same topic from the same seed/state twice, once on a facade with `EnergyConfig` and once without: `Creativity/Freshness/Visuals/ScoreSum/RngFactor/TotalLikesTarget/DailyLikes` all identical (bit-exact on `RngFactor`); (b) `NewGameFactory`+facade path and load+facade path both produce a non-null `Energy` with `Current == 100` (the `StartNewGame`-missing-config defect class).

---

## 10. Implementation order (each step leaves the project compiling and green)

1. **Core data:** `EnergyConfig`, `GameState.EnergyUnset` + `Energy` field. No behaviour. *(256 green)*
2. **`GameClock.AdvanceTicks`** + tests 12–15's clock half. *(green)*
3. **`EnergyService`** + facade opt-in wiring (`Energy` property, `EnergyChanged` rebroadcast, construction after `PostSimulator`) + tests 1–2, 6, 8.
4. **`TryPublishPost` / `PublishAttempt` / `PublishPost` delegation** + tests 3–5, 7, 24a.
5. **Save v3:** codec key, `RequireInt`, hard rule, `MigrationV2ToV3`, `SaveMigrations.All`, `CurrentSchemaVersion = 3`, `GameState.SchemaVersion = 3`, **the 4 authorized test edits** + tests 21–23.
6. **`SimSnapshot` / `CatchUpSummary` / `OfflineCatchUp` / `SimulationFacade.CatchUp`** + `LoadResult.SavedAtUnixMs` + tests 16–20.
7. **`EnergyConfigSO` + asset + `GameBootstrap` wiring** (both entry points) + catch-up on Continue + `LastCatchUp` + test 24b.
8. **HUD:** `HudViewModel.SetEnergy`, `identity-stack` + `.energy-bar` USS, `HudBarView` lerp/flash/low state.
9. **CTA gating:** `HomeScreenView.SetCtaMode` + `RestClicked`, driven from `EnergyChanged`.
10. **Sleep:** `ScreenKind.Sleep`, `AmbientStateMachine.BeginSleepSequence/ReachedBed` (+ test 11), `bed-hit` + `BedClicked`, `SleepFlowState`, `ShowScreen` guard, pause-cancels-sleep.
11. **Summary card:** `SummaryCard.uxml/.uss` + `SummaryCardView`, wired to both wake and catch-up; `_inCatchUp` suppression + `ResyncFeedFromState()`; pause-resume catch-up hook.
12. **Evidence pass:** real-click proofs (CTA→REST→bed→wake card), background/foreground with a live post curve, save-restart with energy intact, full XML test run.

---

## 11. Asset requests

**None.** Zero new art: pips reuse `ui_score_pip.png`/`_empty.png`, the sleep animation and Zzz FX ship already, the card reuses the kit panel/scrim/button, the bed sprite is in the room.

---

## 12. Out of scope (explicitly deferred)

Stage 5 events/comments · push notifications ("your energy is full!") · energy IAP / ad-refills / sleep-skip purchases · offline beyond the 8-day cap (no long-absence "you missed a lot" path) · day/night visual tinting of the room · energy costs for anything other than publishing (shop, replies, collabs) · a real-time (wall-clock) cooldown system · changing `RealSecondsPerGameDay` · pruning `GameState.Posts` (still unbounded, still a future cleanup).

---

## 13. Skills applied

* **state-machine-architect** — used for the sleep sequence: transitions live *inside* the phase handler, a single `PhaseChanged`/`ReachedBed` hook for debugging, enum/type identity never strings, context object carries shared data. **Diverged** on the `IState<TContext>`+`StateMachine<TContext>` class-per-state scaffold: three linear phases inside one existing `IFlowState` do not earn it, and `AmbientStateMachine` already set (and documented) this precedent in this codebase. The skill's TDD-contract boilerplate is a `Assert.Fail` stub template — replaced with the 24 concrete cases in §9.
* **save-load-serialization** — took: version migration hooks, validate-on-load, never store SO references (gear ids, topic ids as strings), `[Serializable]`-style plain POCO. **Diverged** on `ISaveable`/`SaveManager`/`FindAllSaveables` and multi-slot/encryption: this project deliberately ships an explicit reflection-free `SaveCodec` + single-file envelope (SPEC-save-load §4) and adopting the skill's discovery pattern would be a rewrite of a shipped, 100 %-tested system. Its "handle migration for version changes" line is the direct source of §6.2's sentinel design.
* **juice-game-feel** — took: layered feedback (tint + punch + easing), effects < 0.3 s, never block input, scale feedback to importance, no linear easing. **Diverged** on DOTween (not a project dependency) — effects ride the existing `Easing` util, `AnimatedCounter` and `FxSpritePool`. Explicitly *declined* hitstop/`Time.timeScale` tricks: this game's authority is `GameClock`, and touching `Time.timeScale` would corrupt the sim clock.

---

## 14. Open questions and flags

* **F1 — no game-clock night window** (§3). Deviates from the plan's literal wording; justified by the 1.67-real-second night arithmetic. Cosmetic-only version is ~20 lines if wanted.
* **F2 — "auto at empty energy" is implemented as a CTA morph to REST**, not a forced cinematic (§4.1). One line to make it literal; I recommend against it.
* **F3 — no `lastSeenUnixMs` state field**; the envelope's `savedAtUnixMs` is the single authority (§6.1). v3 therefore adds exactly one key. ~10 lines to reverse.
* **F4 — energy bar sits under the handle inside the top bar** (§7); full-width strip below the bar is the alternative, 4 USS lines.
* **F5 — device-clock cheating is possible** (set the phone forward → up to 64 free ticks). Bounded and accepted for v1; the real fix is a server clock, which is out of scope for this campaign.
* **F6 — `SleepClockSpeed = 2.0` is the single safety number** (Invariant E1, §4.4). It is the one value a designer must never raise casually; consider a tooltip on the SO field saying so. If sleeping tests as "pointless", the correct knob is `SleepClockSpeed` (up to 4) — **never** a sleep energy bonus, which is an unbounded income multiplier at a 5-second game day.
* **Needs a human ruling only if you disagree with §2.4:** I concluded the approved Stage-2 economy table survives unchanged (~5 % optimistic in the post domain, inside its own stated error bars). No re-gate requested.

---

**Files I relied on (all absolute):** `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/GameClock.cs`, `.../Core/GameState.cs`, `.../Core/SimulationFacade.cs`, `.../Core/PostSimulator.cs`, `.../Core/FollowerConversion.cs`, `.../Core/LikeCurve.cs`, `.../Core/BalanceConfig.cs`, `.../Core/Economy/EconomyConfig.cs`, `.../Core/Economy/EconomyMath.cs`, `.../Core/Trends/TrendService.cs`, `.../Core/Saves/{SaveService,SaveCodec,SaveEnvelope,LoadResult,MigrationV1ToV2,SaveMigrations}.cs`, `.../Presentation/{GameBootstrap,UIRootController,NewGameFactory}.cs`, `.../Presentation/Saves/SaveController.cs`, `.../Presentation/Character/{AmbientStateMachine,AmbientState,LocalTimeNightWindow}.cs`, `.../Presentation/Room/{RoomDioramaView,RoomAnchors}.cs`, `.../Presentation/Views/{HudBarView,ScreenKind,HomeScreenView}.cs`, `.../Presentation/ViewModels/HudViewModel.cs`, `.../Presentation/Flow/{FlowStateMachine,HomeFlowState,CreatingFlowState}.cs`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/UI/{HudBar.uxml,HomeScreen.uxml,Theme.uss}`, `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Tests/{GameClockTests,SaveRoundTripTests,SaveMigrationTests,SaveValidationTests,LocalTimeNightWindowTests}.cs`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/{PLAN-mechanics-campaign.md,SPEC-money-gear.md,SPEC-trends.md,STATUS.md}`, `/Users/alperen/Documents/Katafalk/Influence/.claude/skills/{state-machine-architect,save-load-serialization,juice-game-feel}/SKILL.md`.