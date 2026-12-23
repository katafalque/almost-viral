# Phase 5.2 item 4 — REST at the exact 06:00 wake tick: FIXED (with tests)

**Defect (5.1 TIMELINE B-EDGE):** `SleepFlowState.TickAsleep`'s first check found
`TickOfDay == WakeTickOfDay` true when sleep was entered exactly at 06:00 → instant wake,
0 ticks slept, 0 energy restored, summary suppressed.

**Fix:** exit rule extracted to a pure static `SleepFlowState.ShouldWake(ticksSlept,
tickOfDay, wakeTickOfDay, energyFull, tickCapped, wakeTapped)`; the wake-tick arm now
requires `ticksSlept >= 1`. The full / tick-cap / tap arms are deliberately unguarded, so
the night bed-tap at a full bar still exits instantly (Spec B §5 "first of" list,
out of 5.2's ruled scope — documented in the method's doc comment).

**Why it is provably safe:**
- Presentation-layer only (`Game.Presentation/Flow/SleepFlowState.cs`); **zero Game.Core
  edits**, so the zero-RNG-drift legacy-path proof pattern is not triggered — no publish
  path, no RNG draw, no `u5` ordering is touched. Sleep ticks advance through the same
  `GameClock`/facade tick path as before; only the *number* of ticks a degenerate
  06:00-entry sleeps changes (0 → up to one day), which is the intended §5 clause-2
  behaviour every other daytime entry already has.
- No save impact: the sleep session is never persisted (Spec B §5); all state advances
  through the ordinary tick APIs.
- No existing test touches `SleepFlowState` (verified by grep before editing); no existing
  test file was edited.

**Tests (additive, `Assets/_Game/Tests/SleepWakeRuleTests.cs`, 7 tests):** entry-at-wake-tick
does not wake instantly; wake tick after real sleep wakes; the full 06:00-entry timeline
tick-by-tick (stays asleep through tod 3..7,0,1, wakes at ticksSlept 8); mid-day tick stays
asleep; full-bar/tick-cap/tap exits still immediate.

**Live proof (Play mode, real tap):** REST tapped at exactly tick 2266 (tod 2, 06:00) with
energy 30 → slept 8 ticks to the next 06:00, "Good morning — You slept for 1 days,
+56 energy" (cap3_goodmorning_after_0600_rest.png; realclick-audit.md row 3). Before the
fix the same tap woke instantly with 0 energy restored (timeline_before.txt B-EDGE).
