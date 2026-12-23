# Retired tests — PLAN-economy-pacing-v2 (Spec C, energy removal)

Date: 2026-08-26. There is no git in this project, so retirement is archive-move, never
delete (SPEC-economy-time.md §11, orchestrator ruling R6). The `.cs.txt` suffix takes each
file out of the Unity compile set with no `.asmdef` edit required.

## EnergyTests.cs.txt (24 tests, subject is energy itself)

Retired wholesale: `EnergyService`/`EnergyConfig` no longer exist (SPEC-economy-time.md §3.1).
11 of its 24 tests were re-homed rather than lost outright (SPEC-economy-time.md §11.2):

- **9 re-homed to `Assets/_Game/Tests/OfflineCatchUpTests.cs`** (new file): `TicksFor_TenSeconds`,
  `TicksFor_ExactlyAtCap`, `TicksFor_TwoHours_Caps`, `TicksFor_SubTick_And_Negative`,
  `CatchUp_IsTickForTickIdenticalToOnlinePlay`, `CatchUp_IsAPureFunctionOfStateAndElapsed`,
  `CatchUp_RotatesTrendsCorrectlyAcrossCycles`, `CatchUp_WorkedExample_ProducesExactSummary`,
  `CatchUp_CompletesPostsAndCountsThem`. Rewritten to build facades without an `EnergyConfig`
  argument (the parameter no longer exists) and to drop `EnergyRestored`/`SimSnapshot.Capture`'s
  `EnergyService` argument accordingly. `CatchUp_IsTickForTickIdenticalToOnlinePlay` (the
  string-identical-JSON pin, R1's evidence for the unchanged real-time clock) survives
  byte-for-byte in intent, only the fixture's `Energy` field is gone.
- **2 re-homed to the existing `Assets/_Game/Tests/SaveMigrationTests.cs`**:
  `Migration_V2ToV3_SetsEnergyUnsetAndBumpsVersion` (rewritten to call
  `MigrationV2ToV3.Migrate` on a hand-built v2 node tree directly, per SPEC-economy-migration.md
  §3 — after v6 the `energy` key no longer survives the full v0→v6 chain, but the *step* must
  still emit it) and `Save_V3_KeyOrderAndHardValidation` (unchanged in substance — a v3 fixture's
  `energy` hard-validation rules, re-homed verbatim since its subject was always the save
  pipeline, not `EnergyService`).

The remaining 13 tests (Regen_AddsOnePerTick, Regen_ClampsAtMaxAndDiscardsOverflow,
Spend_FourPostsDrainsFullBar, Spend_FifthPostBlocked, Spend_BlockedOneShortThenAllowedAfterOneTick,
TicksToAfford_ExactValues, PublishPost_ThrowsWhenBlocked, EnergyDisabled_WhenNoConfigSupplied,
SleepTargetTicks_FromEmpty_ClampsToSleepMaxTicks, SleepTargetTicks_NearFull,
Migration_V2ToV3_ResolvesToFullEnergyAtServiceConstruction, Energy_AddsNoRngDraws,
BothSessionEntryPointsWireEnergy) retire with the file — each asserts `EnergyService`/
`EnergyConfig` behaviour directly and has no non-energy subject worth preserving.

## SleepWakeRuleTests.cs.txt (7 tests, subject is `SleepFlowState.ShouldWake`)

Retired wholesale: `SleepFlowState` (the whole 3-phase flow state, including the static
`ShouldWake` rule these 7 tests exercised) is deleted per SPEC-economy-time.md §4 — sleep
survives only as ambience (`AmbientStateMachine`, unchanged) with no wake mechanic left to
test. No re-homing candidates; nothing in this file's subject survives.
