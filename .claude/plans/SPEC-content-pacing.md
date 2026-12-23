# SPEC: Pacing & the creation day (PLAN-content-depth R2, Spec B)

**Status:** ready for implementer. **Owns:** the TIME and ENERGY envelope of one creation, the burnout rule, the day rhythm, and the one balance retune. **Does not own:** what happens inside the creation (Spec C), score categories (Spec D), mastery (Spec E), gear (Spec F). **Depends on:** Spec A having bumped the save to v5.

*(Architect-authored 2026-08-24, orchestrator-saved. Orchestrator rulings on the shared A+B flag table: see §FLAGS at the end of this file.)*

## 1. Goal
A day means something. You wake at 06:00 with a full battery, spend the morning and afternoon actually making one piece of content — the clock visibly moves while you work — publish in the afternoon, watch the first likes arrive in the evening, go to bed, and wake up to the numbers. Posting twice in one day is possible and almost always a mistake: burnout content is visibly, arithmetically worse. Content stops being a button you spam and becomes the thing you do that day.

## 2. The retune (the one balance change; before/after math)

**Constraint discovered in code:** `GameClock.MaxTicksPerAdvance = 64` is a `const` and means "8 game days" only while `TicksPerGameDay == 8`; `SleepMaxTicks`, the offline cap and the player-facing "the world moves up to 8 days" copy all ride it. **Therefore `TicksPerGameDay` stays 8.** One tick = 3 in-game hours. Only `RealSecondsPerGameDay` moves.

| Quantity | Before | After |
|---|---|---|
| `RealSecondsPerGameDay` | 5.0 | **32.0** |
| real s / tick | 0.625 | **4.0** |
| in-game hours / tick | 3 | 3 (unchanged) |
| `MaxEnergy` / `CostPerPost` / `RegenPerTick` | 100 / 25 / 1 | **100 / 50 / 7** |
| energy per game day | 8 | **56** |
| game days per post (energy-bound) | 3.125 | **0.893** ⇒ ~1.1 posts/day |
| night window 21:00–06:00 in real s | 1.875 (unusable — SPEC-energy §3 F1) | **12.0** (usable) |
| post lifetime in real s | 70 | 448 |
| likes/real-s on day 1 of a 300-like post | 12.6 | 1.97 |
| offline cap | 64 ticks = 8 days = 40 real s away | 64 ticks = 8 days = **256 real s** away |
| posts / real hour, realistic play (30 s of decisions + energy wait) | ~230 | **~77** |

**How the retune is applied — no existing test is touched.** `BalanceConfig.Default()` and `EnergyConfig.Default()` are the **frozen unit-test fixtures** and keep their current values; shipped balance lives in `Assets/_Game/Data/BalanceConfig.asset` (`_realSecondsPerGameDay: 5 → 32`) and `EnergyConfig.asset` (`_costPerPost: 25 → 50`, `_regenPerTick: 1 → 7`). The SO *class* field initialisers also stay put, so `BalanceConfigSO_ToCore_MapsAllFields` and every `new GameClock(5.0, 8)` test stays green. The shipped values are pinned instead by new asset assertions in `DataValidationTests`, exactly like the existing `DataValidation_TrendConfigAssetMatchesSpec`. **This rule is now project policy: `*.Default()` = fixture, `*.asset` = balance.** (Flag F3 offers the alternative.)

**Economy impact — flagged, not silently absorbed.** Income *per post* is unchanged (the approved table is post-denominated, and so is the gear schedule: "Ring Light T1 at post 3"). What changes is overlap: at ~1 post/game-day, the undelivered-follower backlog at publish time is `Σ(1 − cum(k))` over k = 1..13 = **2.428 posts' worth**, up from 0.55 at the old 1-per-3.125-days rate. At the table's post-10 row (435 followers, ≈47 followers/post) that is ≈114 followers of lag ⇒ reach 562.6 instead of 672.9 (**−16.4% likes**), µ$ rate 66,685 instead of 68,827 (−3.1%) ⇒ **≈19% less cash on that post**, compounding mildly to an estimated **19–25% through posts 8–15**; gear purchases slip an estimated **1–3 posts**. Pushing the other way and excluded from the table: gear income growth, and Spec E's mastery bonuses. **Recommendation: accept and re-measure at Phase 5 acceptance** rather than patching the income formula now (the SPEC-money-gear F2 precedent: never double-nerf, never pre-tune against unshipped specs). This is a consequence of R2 itself — one post per day with a 14-day curve *is* 2.4 posts of overlap — not of a discretionary choice.

## 3. The creation envelope

**Time.** A creation session costs **3 ticks = 9 in-game hours**, split `{1, 1, 1}` across Spec C's Concept / Production / Polish stages (data: `DayCycleConfig.CreationStageTicks`).

**How time is spent — the key mechanic.** The game clock is **paused for the whole Create modal** and advanced explicitly, one tick per stage, at the moment the player *commits* that stage. Deliberating is free; committing costs hours. Consequences, all deliberate:
- No time pressure inside menus (a tycoon must not punish thinking), but the clock visibly steps `06:00 → 09:00` on each commit — the plan's "takes in-game hours, visible on the clock", literally.
- Deterministic: the tick cost is a constant, not a function of how long the player stared at the screen.
- `GameClock.Advance` returns **before** touching `_accumulatedSeconds` when paused (verified, `GameClock.cs:53`), so a 10-minute deliberation parks **zero** real seconds — there is no fast-forward burst on unpause.
- `AdvanceTicks` deliberately ignores `IsPaused` (`GameClock.cs:83-99`), so stage commits work while paused and fire the identical `Ticked`/`DayAdvanced` path — likes, cash, followers and day boundaries all land normally mid-creation.
- **This reverses `GameBootstrap`'s header note** ("the clock never pauses during the create/preview flow"). Justified: that note predates a creation that costs game time. See F1.

**Pause/resume choke points** (exactly two + one safety): `UIRootController.OnCreateClicked` (where `_tabs.BeginModal()` already runs) sets `Clock.IsPaused = true`; every modal exit path (`GoToTab(_tabs.EndModal())` — publish, cancel, back) sets it `false`. Safety: `OnApplicationPause(true)` force-cancels the session (§5) and restores it, mirroring the shipped "sleep never survives a background/resume" rule.

**Energy.** Charged **at publish only** (`TryPublishPost` unchanged): **50 of a 100 pool**. Entry is gated before the work by the shipped `CtaMode` morph (`[+]` reads REST while `Energy < CostPerPost`), so nobody does three stages and gets refused. **Verified safe:** the only paths that reduce energy are `TrySpendForPost` and `EventService.Resolve` (`EventService.cs:99-102`), and `Resolve` requires a player tap on an event card, which `TryPresentPendingOverlay`'s `Machine.Current is HomeFlowState` guard (SPEC-ui-layout-v2 R3) makes impossible during a modal. **Energy can therefore never drop between session start and publish** — no reservation mechanism is needed.

**Why 50/7/100 lands "one post per day":** 8 ticks × 7 = **56 energy per game day** vs **50 per post** ⇒ a sustainable 1.12 posts/day with a small surplus that banks toward an occasional second. `TicksToAfford()` from empty = `ceil(50/7)` = **8 ticks = exactly one game day**: *one day of living = one post.* The 100 pool is the bank (overflow still discarded — shipped rule), which is what makes a same-day second post *possible* without making four-post bursts possible.

## 4. The burnout rule

`k` = number of already-published posts inside a **rolling window** of `BurnoutWindowTicks = 8` ticks (24 in-game hours) *at the moment of publish*:
```
k = count(p in state.Posts : clock.TotalTicks - p.PublishTickAbsolute < BurnoutWindowTicks)
permille = BurnoutScorePermille[min(k, len-1)]        // {1000, 650, 400}
S_eff    = max(MinEffectiveScoreSum, RoundHalfAway(S_raw * permille / 1000.0))   // MinEffectiveScoreSum = 3
```
`S_eff` is stored in `ContentPiece.ScoreSum` and `permille` in the new `ContentPiece.BurnoutPermille` (int, default 1000). Because `LikeCurve.QualityMultiplier` and `FollowerConversion.QualityBonus` both read `ScoreSum`, the penalty reaches likes, cash and followers through the existing single funnel — **no new multiplicand, no `LikeCurve` signature change, no RNG draw touched** (burnout consumes zero RNG; guarded by test B9, the same discipline as gear/trend/events). The per-category scores (`Creativity/Freshness/Visuals`) stay **raw** — the piece records what you made *and* what burnout did to it.

**Rolling, not calendar** — this is what kills the obvious exploit of starting a session at 21:00 so it publishes at 00:00 and reads as "a new day" (test B21).

Because `M(S) = 0.2 + 0.002·S²`, the tax is **quadratic — it punishes your best work hardest**, which is exactly right: burnout wastes good ideas.

**Worked examples (arithmetic-exact):**
| S_raw | k=0 → S_eff, M | k=1 (650‰) → S_eff, M, Δlikes | k=2 (400‰) → S_eff, M, Δlikes |
|---|---|---|---|
| 27 (9/9/9) | 27, 1.658 | 17.55→**18**, 0.848 | **−48.9%** | 10.8→**11**, 0.442 | **−73.3%** |
| 24 (8/8/8) | 24, 1.352 | 15.6→**16**, 0.712 | **−47.3%** | 9.6→**10**, 0.400 | **−70.4%** |
| 20 (6/8/6) | 20, 1.000 | 13.0→**13**, 0.538 | **−46.2%** | 8.0→**8**, 0.328 | **−67.2%** |
| 12 (4/4/4) | 12, 0.488 | 7.8→**8**, 0.328 | **−32.8%** | 4.8→**5**, 0.250 | **−48.8%** |
| 5 | 5, 0.250 | 3.25→**3**, 0.218 | −12.8% | 2→clamped **3**, 0.218 | −12.8% |

**Full like totals** (followers 300, `audienceScale` 1.0, `u5 = 0.5` ⇒ `x = 1.0`, no trend, no boost):
`R = 300·0.40 + 1.0·(40 + 22·√300) = 120 + 40 + 381.05117766515305 = 541.0511776651531`
- k=0, S 20 → `round(1.000 · 541.0511776651531)` = **541 likes**
- k=1, S 20 → `round(0.538 · 541.0511776651531)` = `round(291.08553358)` = **291 likes**
- k=2, S 20 → `round(0.328 · 541.0511776651531)` = `round(177.46478628)` = **177 likes**

## 5. Day rhythm, sleep, and save/catch-up reconciliation

**Time of day** (`TicksPerGameDay = 8`, 3 h/tick): tickOfDay 0–7 ⇒ `00:00 03:00 06:00 09:00 12:00 15:00 18:00 21:00`.
`WakeTickOfDay = 2` (06:00) · `NightStartTickOfDay = 7` (21:00) · night = tickOfDay ∈ {7, 0, 1}.

**New game starts at 06:00**, not midnight: the new 4-arg `NewGameFactory.CreateFreshState(..., DayCycleConfig)` sets `ClockTotalTicks = WakeTickOfDay = 2`. The 2-/3-arg overloads are untouched, so `NewGameFactoryTests` T10–T12 stay green.

**Sleep changes (two clauses in `SleepFlowState.TickAsleep`):**
1. New exit condition — first of: **`TickOfDay == WakeTickOfDay`** · `Energy == Max` · `ticks ≥ SleepMaxTicks` · tap-to-wake. Sleeping therefore ends *at morning*, which is what makes the rhythm a rhythm; a bar-fill exit would have skipped ~2 days at a time under the new regen.
2. Bed/REST is offered only when `night || Energy < CostPerPost`. Tapping the bed at noon with a full bar plays the disabled shake. Over-posting therefore has a real consequence: you go to bed early and **sleep away the rest of the day**.
**Invariant E1 is untouched** — regen stays uniform per tick, sleep grants no bonus, `SleepClockSpeed` stays **2.0** (≤4 forever). Sleeping the 3-tick night = 12 real s at 1×, **6 real s** at 2×. The old SPEC-energy §3 F1 ruling ("a game-clock night is unusable — it would flicker 12×/minute") was an *arithmetic* consequence of the 1.67-second night; at 12 seconds it no longer holds, so the game clock is now the day/night authority (see F2 for the ambient-pose consequence).

**Mid-creation save/quit — the creation session is NEVER persisted.** `GameState` gains nothing for it. On `OnApplicationPause(true)` (or quit) during a session, `UIRootController` force-cancels: `Clock.IsPaused = false`, modal ended, back to the originating tab, **no energy spent** (it is charged at publish), and ticks already committed simply stand — you lose the piece and the hours you put into it. Friendly copy on return: *"You lost your train of thought."* Conservative and cheap: it needs no new save field, no partial-session schema, and it exactly mirrors the shipped "sleep is force-exited before `SaveController` writes" precedent.

**Offline catch-up is untouched and stays tick-for-tick identical.** `OfflineCatchUp.TicksFor` divides by `RealSecondsPerTick`, which now comes out of the retuned asset automatically; the 64-tick/8-day cap is unchanged in ticks, and simply now corresponds to 256 real seconds away instead of 40 (strictly better for the player). 64 ticks of regen = 448 energy → clamped to 100 = 2 posts (was 64 → 2.5). Burnout `k` is derived purely from `PublishTickAbsolute` and `clock.TotalTicks`, both already saved, so it survives quit/resume and reconstructs identically after catch-up — no new state, no new determinism risk.

## 6. Data & API
```
Game.Core:
  DayCycleConfig { int WakeTickOfDay = 2; int NightStartTickOfDay = 7;
                   int[] CreationStageTicks = {1,1,1};
                   int BurnoutWindowTicks = 8;
                   int[] BurnoutScorePermille = {1000, 650, 400};
                   int MinEffectiveScoreSum = 3;          // Spec D raises this to 5
                   static DayCycleConfig Default(); }

  enum DayPhase { Night, Morning, Midday, Evening }
  static class GameTime {
      int  TickOfDay(int totalTicks, int ticksPerGameDay);
      int  HourOfDay(int totalTicks, int ticksPerGameDay);              // tickOfDay*24/ticksPerGameDay
      bool IsNight(int totalTicks, int ticksPerGameDay, DayCycleConfig c);
      int  TicksUntilTickOfDay(int totalTicks, int tpd, int target);    // 1..tpd, never 0
      DayPhase PhaseFor(int tickOfDay, int tpd, DayCycleConfig c);
  }

  sealed class PacingService {
      PacingService(GameState state, GameClock clock, DayCycleConfig cfg);
      int  CreationTicksTotal { get; }        int TicksForStage(int stageIndex);
      int  AdvanceStage(int stageIndex);      // clock.AdvanceTicks(TicksForStage(i)); returns ticks advanced
      int  PostsInBurnoutWindow { get; }      // k for a publish at the CURRENT tick
      int  NextPostScorePermille { get; }     bool IsBurnoutNext { get; }
      int  TicksUntilFresh { get; }           // 0 when k == 0
      static int ApplyBurnout(int rawScoreSum, int permille, int minSum);
      event Action<int,int> BurnoutStateChanged;   // k, permille
  }

  ContentPiece { … int BurnoutPermille = 1000; }        // saved after "boostBonusPercent", TryGet default 1000

  SimulationFacade(… , DayCycleConfig dayCycle = null)  // appended LAST
      PacingService Pacing { get; }                     // null ⇒ zero behaviour change (all 404 tests green)
```
`PublishPostInternal` change is two lines: `permille = Pacing?.NextPostScorePermille ?? 1000;` and `scoreSum = PacingService.ApplyBurnout(scores.Sum, permille, cfg.MinEffectiveScoreSum);` — **after** the `u5` draw, so the RNG stream is byte-identical (the trend/boost precedent).
`Game.Data`: `DayCycleConfigSO` + `Assets/_Game/Data/DayCycleConfig.asset`. Wire in **both** `ContinueGame()` and `StartNewGame()`.

## 7. Presentation
- **Clock chip** in the top bar, left of `#energy-tray`: `D3 · 15:00` plus a `DayPhase` glyph. On a stage commit the hour label steps with a 0.4 s pop (reuse `CelebrationMotion.TitlePopScale`); this *is* the "hours passing" beat.
- **Burnout chip** on `[+]` when `Pacing.IsBurnoutNext`: `BURNOUT — FRESH IN {TicksUntilFresh×3}h`, using the existing left shell-chip slot (priority: REST hint > burnout > reach). This converts the wait into an informed decision instead of dead time.
- **Score preview** (`ScorePreviewCalculator.Peek`) must display the burnout-adjusted preview, with the raw value struck through, so the tax is visible **before** committing.
- **Energy pips: no UI change.** With cost 50 of 100 the shipped 4-pip / 160px track now reads "a post costs two pips" — legible, and zero USS churn (F4 has the alternative).
- **Like-tick cadence:** `FeedView.TickDuration` already equals `RealSecondsPerTick`, so counters animate smoothly across the now-4-second tick. Stagger up to 3 heart bursts across the tick when `likesThisTick ≥ 6` so the drip doesn't read as a stutter.

## 8. The 3-day play narrative (binding; test B22 asserts this ledger)
Fresh save: followers **100**, cash **$60**, energy **100**, tick **2** (Day 0, 06:00). Stipulated raw score sum **20** on every post; `audienceScale` 1.0; `u5 = 0.5`. Real-time stamps assume ~10 s of deliberation per stage.

| Real | Clock | Tick | Event | Energy | Followers | Cash |
|---|---|---|---|---|---|---|
| 0:00 | D0 06:00 | 2 | wake, tap `[+]`, **clock pauses** | 100 | 100 | 60 |
| 0:10 | D0 09:00 | 3 | Concept committed | 100 (cap) | | |
| 0:20 | D0 12:00 | 4 | Production committed | 100 | | |
| 0:30 | D0 15:00 | 5 | Polish committed → **publish A**, k=0, ×1000. R=300.0, M=1.000 → **300 likes**, daily `[63,81,50,33,22,16,11,8,5,4,3,2,1,1]` | **50** | | |
| 0:34 / 0:38 | 18:00 / 21:00 | 6,7 | evening: +8, +8 likes | 57 → 64 | | |
| 0:38→0:44 | → D1 06:00 | 8,9,10 | **sleep** 3 ticks @2× = 6 s; +24 likes | 71→78→**85** | | |
| 0:44 | D1 06:00 | 10 | "Good morning": +24 likes, +21 energy | 85 | 100 | 60 |
| 0:54–1:14 | 09:00→15:00 | 11,12,13 | 3 commits. At **tick 13** A's day 1 closes: cash rate `60000+⌊90000·100/4100⌋ = 62195`; `63·62195 = 3,918,285` → **+$3** (pending 918,285). Followers: qB `0.6+0.4·(20/30)=0.8666667`, rate `500/5100=0.09803922`; `63·rate·qB = 5.35294118` → **+5** (carry 0.35294118) | 92→99→100 | **105** | **63** |
| 1:14 | D1 15:00 | 13 | **publish B** — `13−5 = 8`, **not** < 8 ⇒ k=0, no burnout. R=307.4329169 → **307 likes**, daily[0]=64 | **50** | | |
| 1:22→1:28 | 21:00 → D2 06:00 | 15→18 | evening, then sleep 6 s | 64 → **85** | | |
| 1:38–1:58 | 09:00→15:00 | 19,20,21 | 3 commits. **Tick 21, two boundaries.** A day 2 (81 likes): rate `60000+⌊90000·105/4105⌋=62301`; `81·62301+918285 = 5,964,666` → **+$5**; followers `81·(500/5105)·0.8666667 = 6.87561214 + 0.35294118 = 7.22855332` → **+7**. Then B day 1 (64 likes) at followers 112: rate `60000+⌊90000·112/4112⌋=62451`; `64·62451 = 3,996,864` → **+$3**; followers `64·(500/5112)·0.8666667 = 5.42514345` → **+5** | 92→99→100 | 105→**112**→**117** | 63→68→**71** |
| 1:58 | D2 15:00 | 21 | **publish C** — `21−13 = 8` ⇒ k=0. R=324.7663842 → **325 likes** | **50** | | |
| 2:06 | D2 21:00 | 23 | evening; energy 64. **The greedy move:** start a 4th session instead of sleeping | 64 | | |
| 2:16–2:36 | D3 00:00→06:00 | 24,25,26 | worked through the night | 71→78→85 | | |
| 2:36 | D3 06:00 | 26 | **publish D** — `26−21 = 5 < 8` ⇒ **k=1, ×650**. S 20→**13**, M **0.538**. `round(0.538·324.7663842) = ` **175 likes** vs 325 fresh = **−46.2%** | **35** | 117 | 71 |
| 2:36 | D3 06:00 | 26 | energy 35 < 50 ⇒ `[+]` shows REST. Sleeping now runs to the **next** wake tick (34) = 8 ticks @2× = 16 s | | | |
| 2:52 | D4 06:00 | 34 | wake, energy 35+56 = **91**. **Day 3 is gone.** | 91 | | |

**What the narrative demonstrates:** a legible daily arc; hours visibly consumed by the work; the first payout landing exactly 24 in-game hours after publish (mid-next-creation — a "ka-ching" while you work); sleep as a 6-second beat, not a wait; and burnout costing 46% of a post's reach *plus* the following day.

## 9. Test cases (EditMode — 22 new)
1. `GameTime_TickAndHour` — (10,8)→tickOfDay 2, hour 6; (15,8)→7, 21; (16,8)→0, 0.
2. `GameTime_IsNight` — tickOfDay 7,0,1 → true; 2,3,4,5,6 → false.
3. `GameTime_TicksUntilTickOfDay` — (15,8,2)=3; (10,8,2)=**8** (never 0); (17,8,2)=1.
4. `Burnout_KFromRollingWindow` — post@5: now 12 → k=1; now 13 → k=0. Posts@5,9: now 12 → k=2.
5. `Burnout_PermilleTableClamps` — k 0→1000, 1→650, 2→400, 3→400, 9→400.
6. `Burnout_ApplyExactValues` — (24,650)=16; (20,650)=13; (12,650)=8; (27,650)=18; (24,400)=10; (20,400)=8; (5,400)=**3** (min clamp).
7. `Burnout_LikeTotals` — R via `LikeCurve.Reach(300,1.0,cfg) == 541.0511776651531`; totals **541 / 291 / 177** for k = 0/1/2 at S 20.
8. `Publish_StampsBurnoutPermilleAndEffectiveSum` — 1st post → `BurnoutPermille==1000`, `ScoreSum==C+F+V`; 2nd within 8 ticks → `650`, `ScoreSum == ApplyBurnout(raw,650,3)`, C/F/V **raw**.
9. `Burnout_ConsumesNoRng` — same seed/state published with and without a `DayCycleConfig`: `Creativity/Freshness/Visuals/RngFactor` bit-identical.
10. `Pacing_OptOut` — facade without `DayCycleConfig`: `Pacing == null`, every post `BurnoutPermille == 1000`, behaviour identical to today.
11. `Asset_EnergyConfigMatchesSpec` — `EnergyConfig.asset`: Max **100**, Cost **50**, Regen **7**, SleepMaxTicks **64**, SleepClockSpeed **2.0**.
12. `Asset_BalanceConfigMatchesSpec` — `BalanceConfig.asset`: `RealSecondsPerGameDay == 32`, `TicksPerGameDay == 8` ⇒ `RealSecondsPerTick == 4.0`.
13. `OneGameDayOfRegenBuysOnePost` — 8×7 = **56 ≥ 50**; `TicksToAfford(1)` from 0 == **8**.
14. `SteadyState_WakesFull` — energy 100, spend 50, `AdvanceTicks(8)` → **100** (50+56 capped; 6 discarded).
15. `SameDaySecondPost_ThenBlocked` — 100 → publish (50) → publish (0) → 3rd blocked, `Reason==InsufficientEnergy`, `Shortfall==50`, nothing mutated.
16. `SleepEndsAtWakeTick` — clock at tick 15 (tickOfDay 7): `TicksUntilTickOfDay(15,8,2)==3`; `AdvanceTicks(3)` → tick 18, tickOfDay 2, energy +21.
17. `CatchUp_StillTickForTickIdentical` — `CatchUp(40_000)` at 4.0 s/tick → **10 ticks**; vs 10 × `Advance(RealSecondsPerTick)` → **string-identical** save JSON. *(Orchestrator note: reconcile the 40_000 literal against `OfflineCatchUp`'s actual unit — seconds vs ms — so it means 40 real seconds = 10 ticks.)*
18. `CatchUp_CapUnchanged` — `CatchUp(1_000_000)` → 64 ticks, `WasCapped==true`, `DaysAdvanced==8`, energy 0 → **100** (448 clamped).
19. `PausedClock_DiscardsRealTime` — `IsPaused=true; Advance(600.0)` → `TotalTicks` unchanged; `IsPaused=false; Advance(0.0)` → still unchanged (**no parked accumulator**).
20. `AdvanceTicks_WorksWhilePaused` — `IsPaused=true; AdvanceTicks(3)` → +3 ticks, `Ticked` fired 3×, `DayAdvanced` per boundary.
21. `Burnout_MidnightIsNotAnEscape` — post@tick 5 (day 0), publish at tick 8 (day 1, 00:00) → **k==1**.
22. `ThreeDayNarrative_Ledger` — §8 replayed with stipulated scores: followers **100→105→112→117**, cash **60→63→68→71**, post totals **300 / 307 / 325**, post D **175** (vs 325 fresh), energy at each wake **100/85/85**, D3 wake at tick 34 with **91**.

## 10. Implementation order (each step leaves the project compiling and green)
0. *(prereq)* Spec A has bumped the save to v5.
1. `DayCycleConfig` + `GameTime` + tests 1–3, 5, 6. *(green)*
2. `ContentPiece.BurnoutPermille` + codec write/TryGet-1000 read (rides v5, **no new bump**) + round-trip assertion.
3. `PacingService` + facade opt-in + the two-line `PublishPostInternal` change + tests 4, 7–10, 21.
4. `DayCycleConfigSO` + asset + `GameBootstrap` wiring **in both entry points** + the 4-arg `NewGameFactory` overload (start at tick 2).
5. **Retune the two assets** (32.0 / 50 / 7) + `DataValidationTests` pins 11–13, and tests 14, 15, 17, 18.
6. Clock pause at modal begin/end + `AdvanceStage` on commit + force-cancel on `OnApplicationPause` + tests 19, 20.
7. Sleep-to-wake exit + night gating of bed/REST + test 16.
8. HUD clock chip, burnout chip, score-preview strike-through, heart-burst stagger.
9. Evidence: a recorded 3-day play matching §8's ledger (test 22), console clean, full XML run.

## 11. Tuning levers (in priority order — change one, re-run §8)
1. **`RealSecondsPerGameDay` (32.0)** — the master pacing knob. 24 = brisker (≈36 s/cycle), 48 = calmer (≈60 s/cycle). Nothing else needs to move.
2. **`RegenPerTick` (7)** — posts per day. 6 = 0.96/day (scarcer), 8 = 1.28/day.
3. **`CreationStageTicks` ({1,1,1})** — how much of the day the work eats. `{1,2,1}` = 12 h and an afternoon publish.
4. **`BurnoutScorePermille` ({1000,650,400})** — how brutal bunching is. 750 makes burnout a real option; 500 makes it a trap.
5. **`SleepClockSpeed`** — **do not touch.** Invariant E1's only safety number; ≤4 forever, never a sleep bonus.

## 12. Asset requests
**blender-artist: none.** **sprite-artist (optional, 2 items):** `icon_phase_sun.png` and `icon_phase_moon.png`, 16×16 native, kit palette, for the clock chip. Fallback: the chip ships text-only.

## 13. Out of scope
Anything inside the creation session (Spec C) · 5 score categories (Spec D — will raise `MinEffectiveScoreSum` to 5) · mastery/hype (Spec E) · gear-driven production speed (Spec F: a PC that shortens `CreationStageTicks`) · per-day post-count achievements · a "skip to tomorrow" button · energy IAP/ad refills · changing `TicksPerGameDay` or `MaxTicksPerAdvance` · re-tuning the gear price table (deferred to Phase 5 acceptance) · persisting an in-progress creation session.

---

## FLAGS — architect flags with orchestrator rulings (2026-08-24, unattended run)

| # | Flag | Orchestrator ruling |
|---|---|---|
| F1 | Game clock pauses during Create modal (reverses GameBootstrap header note) | **ACCEPTED** — deterministic, discards no real time, removes menu pressure. |
| F2 | Game-clock night replaces device-local-time night (SPEC-energy §3/F1 reversal; arithmetic justification no longer holds at 32 s/day) | **ACCEPTED** as spec'd: keep `LocalTimeNightWindow` + tests untouched, add `GameClockNightWindow : INightWindow`, swap the one construction site. |
| F3 | `*.Default()` = frozen test fixture; `*.asset` = shipped balance | **ACCEPTED** — becomes project policy; assets pinned via DataValidationTests. |
| F4 | Energy pips read "2 pips per post" (no UI change) | **ACCEPTED** — zero USS churn; open question logged for human. |
| F5 | Income deflates ~19–25%/post around posts 8–15, gear schedule slips 1–3 posts (mathematical consequence of R2's 1/day + 14-day curve) | **ACCEPTED + re-measure at Phase 5**; logged as the top open question for the human (Stage-2 economy table was human-gated). |
| F6 | Event pack energy deltas halve in relative value | **ACCEPTED** leave as-is; data-only fix later if events feel weak. |
| F7 | SimulationFacade ctor reaches 13 optional params | **ACCEPTED** leave; `SimulationConfigBundle` refactor = follow-up plan candidate. |
| F8 | Mid-creation background/quit discards the piece + committed hours (no energy lost) | **ACCEPTED** — conservative, no new save field, mirrors sleep force-exit. |
| F9 | Blocklist exclusions (incl. `coon`→tycoon) + scunthorpe accepted FP | **ACCEPTED** — test-guarded; human can extend the asset anytime. |
| F10 | Rename cooldown N=7 in-game days, first-run set free | **ACCEPTED**. |
