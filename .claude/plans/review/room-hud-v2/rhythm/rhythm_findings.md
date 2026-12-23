# Day/night rhythm findings — PLAN-room-hud-v2 Phase 5.1 (investigation-only)

**Agent:** unity-implementer, 2026-08-25. **Zero production changes** (verification at the end).
**Anomaly under investigation:** human gameplay screenshots — character SLEEPING at game-clock 09:00; player ALLOCATING EFFORT at game-clock 00:00.

---

## 1. When is creation allowed?

**Any time, at any game hour, gated only by energy.** There is no time-of-day gate anywhere on the creation path:

- Entry: `UIRootController.OnCreateClicked` (`Assets/_Game/Scripts/Presentation/UIRootController.cs:679-688`) — begins the modal, sets `Clock.IsPaused = true`, opens Concept. No clock/night check. The only gate upstream is the CTA morph: `[+]` becomes REST when `Energy < CostPerPost` (`UIRootController.cs:1264-1273`, `AppShellView.SetCtaMode` at `Views/AppShellView.cs:208`). With energy ≥ 50 the player can start creating at 00:00 freely.
- Core: `SimulationFacade.BeginCreation` (`Core/SimulationFacade.cs:318-336`) checks only Formats-present and no-session-active. `CommitCreationStage` (`Core/SimulationFacade.cs:341-355`) → `PacingService.AdvanceStage` (`Core/PacingService.cs:45-53`) → `GameClock.AdvanceTicks` — no time gate at any layer.

**Midnight-spanning creation (where the hours land):** clock paused for the whole modal (`GameClock.Advance` returns at `Core/GameClock.cs:53` while paused — deliberation parks zero seconds); each stage commit advances exactly 1 tick (+3h) via `AdvanceTicks`, which ignores `IsPaused` and fires `Ticked`/`DayAdvanced` normally (`GameClock.cs:83-99`) — so a 21:00 start commits land 00:00 → 03:00 → 06:00, the day boundary fires mid-creation, and likes/cash/followers land normally. Reproduced deterministically: **timeline_log.txt, TIMELINE A** — allocation screen open and pinned at 00:00 with the clock paused. This exact overnight session is Spec B's own §8 narrative rows ("2:16–2:36 | D3 00:00→06:00 | worked through the night") — designed and punished by burnout only.

## 2. When does sleep trigger?

**Only by player tap — never scheduled, never automatic.** Both entries (bed tap, REST CTA) route to `OnRestOrBedClicked` (`UIRootController.cs:753-758`), gated by `IsBedAvailable()` (`UIRootController.cs:762-768`):

```
available = GameClockNightWindow.IsNight(gameClock)  ||  Energy < CostPerPost
```

- **`GameClockNightWindow` gates exactly one thing today: this bed/REST availability check** (`UIRootController.cs:765` is its only construction site; `Presentation/Character/GameClockNightWindow.cs:15-30`). Nothing else consumes game-clock night except the clock chip's moon glyph (`RefreshClockChip`, `UIRootController.cs:1244-1250`).
- There is **no auto-sleep at zero energy** — the CTA morphs to REST and a chip appears; the player must tap (SPEC-energy §4.1 F2, human-ruled: REST morph, not forced cinematic).
- Sleep exit: first of `TickOfDay == WakeTickOfDay(06:00)` / `Energy == Max` / `SleepMaxTicks` / tap-to-wake (`Flow/SleepFlowState.cs:96-109`), at bounded `SleepClockSpeed 2.0`.

**How the character can be ASLEEP at 09:00 — two distinct mechanisms, both reproduced:**

**(a) Ambient pose decoupled from the game clock — the probable screenshot mechanism.** The ambient Sleeping pose is driven by `_nightWindow = new LocalTimeNightWindow()` — **DEVICE local time 22:00–06:00** — at `UIRootController.cs:146`, polled 1 Hz (`UIRootController.cs:1500-1504`) into `AmbientStateMachine.SetNight`; priority rule `Home && IsNight → Sleeping` (`Character/AmbientStateMachine.cs:133-137`). Playing at device night (this project's humans demonstrably play at 01:21; STATUS preconditions row), the character sleeps on Home at ANY game hour — including under a chip reading "D{n} · 09:00" with a **sun** glyph. Conversely at game night + device day the character stays awake under a moon glyph. **TIMELINE C** reproduces both directions through the real classes. No Play session or odd state sequence is needed — it is a standing incoherence between two clock authorities.

**(b) Mechanical sleep-away-the-day — spec-intended.** Low energy at 09:00 → REST accepted (low-energy arm of the gate) → asleep from 09:00 through midday/evening/night, waking 06:00 next day (**TIMELINE B**: 7 ticks, 14 real s, energy 20→69). This is Spec B §5 clause 2 verbatim: "you go to bed early and sleep away the rest of the day." Note this shows 09:00 only at the entry moment (~2 real s) — a screenshot catching it is a narrow window, while mechanism (a) is persistent; and during (b) the screen is the Sleep screen, not Home. The screenshot almost certainly shows (a).

**Edge found (minor, logged not fixed):** REST tapped with low energy exactly during the 06:00 wake tick → `TickAsleep`'s `atWakeTick` is true on the first check → instant wake, 0 ticks slept, 0 energy restored, card suppressed (`SleepFlowState.cs:106-108`, `UIRootController.cs:1011-1013`). The player walks to bed and pops straight back up; sleep becomes useful again only from 09:00. **TIMELINE B-EDGE.** Similarly, a night bed-tap at full energy exits instantly via the `full` condition. Both are literal consequences of Spec B §5's "first of" exit list — spec-conformant, slightly odd feel.

## 3. What does the player SEE acting at odd hours?

- **Clock chip** `D{n} · HH:00` + sun/moon glyph — moon only at game night (`UIRootController.cs:1244-1250`). This is the ONLY game-night signal the player gets.
- **Low energy:** `[+]` dims to REST (opacity 0.55, `AppShellView.cs:212`) + left shell chip `LOW ENERGY — TAP TO REST` (`Views/ShellChipText.cs:12`).
- **Burnout pending:** chip `BURNOUT — FRESH IN {n}h` (`ShellChipText.cs:41`; priority REST > burnout > reach, `AppShellView.cs:132-146`).
- **Nothing else.** No yawn/zzz hint at game night, no nudge toward bed while energy lasts, no note on the Create flow that a session started at 21:00 will publish at dawn. Zzz FX + sleeping pose exist but fire on the device-time ambient path only. Bed tap at noon with a full bar is silently ignored (`OnRestOrBedClicked` early-returns; no shake feedback wired on the unavailable branch — Spec B §5's "disabled shake" is not present at `UIRootController.cs:753-758`).

## 4. VERDICT (split per anomaly)

| Anomaly | Verdict |
|---|---|
| **Allocating at 00:00** | **(c) Acceptable emergent — explicitly designed.** Spec B contains no creation time gate anywhere (§3, §5, §13), and its §8 binding narrative *showcases* the overnight session as "the greedy move," priced by the rolling burnout window (test B21 exists precisely because midnight is not an escape). No fix warranted; Phase 5.2's "creation costs day hours" is already true — day and night hours alike, by design. |
| **Sleeping at 09:00 (ambient pose, mechanism a)** | **(b) Missing gating — spec'd but unimplemented.** Spec B FLAGS F2, orchestrator-ruled ACCEPTED: "keep `LocalTimeNightWindow` + tests untouched, add `GameClockNightWindow : INightWindow`, **swap the one construction site**." The one construction site for the pose authority is `UIRootController.cs:146` — still `new LocalTimeNightWindow()`. §5 likewise: "the game clock is now the day/night authority (see F2 for the **ambient-pose consequence**)." The adapter was added but wired only into the bed gate (`:765`); the swap was **deferred** ("F2's cosmetic ambient-night swap deferred to Phase 4 — ACCEPTED", STATUS P2a deviations, item 6) and Phase 4's rows never picked it up. `GameClockNightWindow.cs:7-14`'s header claims F2 has a "keep it" clause for the ambient pose — that reading contradicts the ruling's swap clause and the §5 parenthetical; the deferral record confirms the swap was owed. |
| **Sleeping at 09:00+ (mechanical, mechanism b)** | **(c) Acceptable emergent — spec-intended** (§5 clause 2, "sleep away the rest of the day"). |

### Minimal fix sketch (scope estimate only — NOT implemented; pending ruling, Phase 5.2)

1. **The owed F2 swap** — make the game clock the ambient pose authority: construct `GameClockNightWindow(Facade.Clock, Facade.DayCycle)` in `EnterGameplay` (the field at `:146` can't hold it — no Facade at field-init time), keep `LocalTimeNightWindow` + its tests untouched as F2 requires. ~6 lines in `UIRootController` (field assignment + the two poll sites `:271`/`:1504`/`:1639` already read the interface). Consequence to verify on device: pose flips at 21:00/06:00 game time (~11 s night at 1×) — fine at 32 s/day per F2's own arithmetic. Removes the screenshot incoherence completely. ~0.5 day incl. re-audit of ambient tests.
2. **Soft night nudge** (plan 5.2: "the character yawns/zzz hint") — after the swap, game night on Home already yields the Sleeping pose + existing Zzz FX for free; if a milder awake-yawn is wanted instead, that is a sprite-artist request + one `AmbientState` branch (new art, ~1 day + art round).
3. **Plan-5.2 conflict to surface before any fix dispatch:** the plan's "auto-sleep only at zero energy" contradicts the human-approved SPEC-energy F2 ruling ("REST CTA morph, **no forced auto-sleep**" — hijacking an idle player mid-curve was explicitly rejected). Needs an architect/human ruling before 5.2 implements anything beyond the swap.
4. Optional polish while in there: wire the missing disabled-shake on unavailable bed taps; guard the 06:00 instant-wake edge (e.g. treat `atWakeTick` as an exit only after ≥1 tick slept — 1 line + 1 test).

---

## Evidence files

- `timeline_log.txt` — deterministic reproduction (TIMELINES A / B / B-EDGE / C), produced via Unity Pipeline `eval_file` against the warm Editor (6000.5.5f1), real shipped APIs, shipped balance values. No Play mode.
- `rhythm_harness_archived.cs` — the harness source (ran from the session scratchpad; never lived inside `Assets/`).
- Code cited: `UIRootController.cs` (146, 271, 679-688, 728-732, 753-768, 1244-1273, 1500-1504), `SleepFlowState.cs` (96-126), `GameClockNightWindow.cs`, `LocalTimeNightWindow.cs`, `AmbientStateMachine.cs` (129-137), `GameClock.cs` (51-99), `PacingService.cs` (45-53), `SimulationFacade.cs` (318-355), `GameTime.cs`, `AppShellView.cs` (132-146, 208-246), `ShellChipText.cs` (12, 41). Specs: `SPEC-content-pacing.md` §3/§5/§8/FLAGS-F2, `SPEC-energy.md` §3/§4.1, STATUS P2a row deviation (6).

## Cleanliness verification (investigation-only contract)

- **No Play mode entered; no Unity_RunCommand dynamic-compile during Play** — the entire reproduction is `eval_file` in the Editor's edit mode against pure C# classes. The byte-copy-save rule therefore never triggered; recorded anyway: `savegame.json` SHA-256 `5eceff945c9fa29e682c2041f08c7a1f8489a1382212267f7a7a7e515466c0e2` (mtime 2026-08-23 18:58:04 — predates this session, untouched), `.bak` `152affc503e908204ad870b9c904b9650edc01c31d34f0726cb6136d6f1af21d`.
- **Zero production diffs from this agent:** `/usr/bin/find Assets ProjectSettings Packages -type f -newermt 2026-08-24T23:00:00` → exactly 2 hits, `Packages/manifest.json` + `packages-lock.json`, both mtime 00:50–00:51 — **42 minutes before this session existed** (session scratchpad created 01:32:36) and consistent with the `com.unity.pipeline` 0.5.0-exp.1 install that enabled the new CLI routing; pre-existing, not this dispatch's footprint, reported for the record. This agent wrote no file inside the project; the harness lived in the session scratchpad and is deleted (archived copy in this review dir only). No scene opened/dirtied, no assets created, no package operations run.
- **Console:** 0 entries at start and end of session (checked with all severities including Log).
- **Test suite:** untouched (no code changed, baseline 530/530 stands; no run needed under the "suite untouched" clause).

## Skills applied

- **unity-cli (Unity official):** followed the live-Editor workflow — `unity status` (state `ready`) before any operation, `unity command` discovery instead of assuming names, `eval_file` for code evaluation, `--format json` for parsing. No hand-editing of project files while an Editor was reachable (none were edited at all). One environment fact learned: the Pipeline eval wrapper compiles snippets as a statement body — `using` directives are rejected; fully-qualified names required.
- **automated-unit-testing (project skill):** consciously NOT applied — no EditMode harness file was added to `Game.Tests`. Rationale: `eval_file` executes the same deterministic Core/Presentation APIs in the warm Editor with zero project mutation and zero recompiles, which is the stronger guarantee for an investigation-only dispatch whose hard constraint is zero production diffs. If Phase 5.2 ships a fix, its tests belong in `Game.Tests` per that skill.
