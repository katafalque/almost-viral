# P0 — Orchestrator reconnaissance (2026-08-26)

Baseline facts established before Phase 1 dispatch. Fed verbatim into every specialist brief.

## Suite & save

- Suite baseline: **609/609 green** (end of PLAN-room-hud-v2).
- Save chain v0→v5 live; this plan's migration is **v6** (Spec D).
- No git. Fourth consecutive plan running with the `git init` recommendation outstanding.

## Energy blast radius (the thing Phase 2 must remove)

**41 production C# files** reference energy:

| Layer | Files |
|---|---|
| Core (18) | CatchUpSummary, EnergyConfig, EnergyService, Events/EventEffects, Events/EventService, GameClock, GameState, Mastery/MasteryService, Milestones/MilestoneService, OfflineCatchUp, PublishAttempt, PublishBlockReason, Saves/LoadResult, Saves/MigrationV2ToV3, Saves/SaveCodec, Saves/SaveService, SimSnapshot, SimulationFacade |
| Data (4) | DayCycleConfigSO, EnergyConfigSO, EventChoiceEntry, EventSO |
| Presentation (19) | Character/AmbientStateMachine, Flow/SleepFlowState, GameBootstrap, Room/RoomDioramaView, Saves/SaveController, UIRootController, Util/NumberFormatter, ViewModels/EventCardViewModel, ViewModels/HudViewModel, Views/AppShellView, Views/CtaMode, Views/HudBarView, Views/HudDockMetrics, Views/NavMotion, Views/NavPolicy, Views/ScreenKind, Views/ShellChipText, Views/SummaryCardView, Views/TopicSelectScreenView |

Plus **9 UI files**: AppShell.uss, ConceptScreen.uss, HudBar.uss, HudBar.uxml, PolishScreen.uss, ProductionScreen.uss, ScorePreviewScreen.uss, SummaryCard.uss, Theme.uss.

**Tests: 268 energy mentions across 18 of 68 test files** — AmbientStateMachineTests, CreationTests, DataValidationTests, EnergyTests, EventCatchUpTests, EventEffectTests, EventServiceTests, GearEffortTests, HudDockMetricsTests, MasteryTests, MilestoneFacadeTests, MilestoneSaveTests, NavPolicyDockTests, PacingTests, SaveMigrationTests, SaveRoundTripTests, SaveValidationTests, SleepWakeRuleTests.

### Orchestrator ruling carried into Phase 2

Every prior plan in this project held a **zero-existing-test-edits** norm. **Energy removal makes that impossible** — 268 mentions across 18 files. This is plan-sanctioned (Phase 2 lists "energy removal" explicitly), but the ruling is:

1. Test edits are **permitted only where the test's subject is energy itself**. Any other test literal changing is a defect, not a chore — the implementer must report each such edit with a one-line justification.
2. **Archive before delete**, never hard-delete: retired test files move to a `_retired/` sibling (the F12 precedent from SPEC-room-v2), because there is still no git.
3. `EnergyTests.cs` and `SleepWakeRuleTests.cs` are expected to retire wholesale or be repurposed; every other file should shrink, not vanish.
4. The suite total will DROP before it climbs. The Phase 2 gate criterion is therefore "green, with an accounted-for delta" — the implementer must give a ledger (`609 − X retired + Y new = Z`), not just a number.

## Live tuning constants (fed to architect)

- `EnergyConfig`: Max 100 / CostPerPost 25 in `Default()`; the shipped `.asset` is retuned to 100/50/7 per SPEC-content-pacing. Sleep 64 ticks max, 2.0× clock.
- `EconomyConfig`: StartingCash **60**, RateMicrosBase 60_000, RateMicrosBonus 90_000, RateHalfFollowers 4_000, MinScoreVariance 0.5. Money is integer-only end to end (micro-dollars per like internally).
- Day cycle: 32 real seconds per game day, 8 ticks/day ⇒ **1 tick = 3 in-game hours**. Creation = 3 ticks = 9 in-game hours, charged one per stage-commit, clock PAUSED inside the create modal.
- Burnout: rolling 8-tick window, ×650‰ / ×400‰ on ScoreSum.
- Standing economy note from PLAN-content-depth: pacing ⊕ hype nets −7.6% → −1.6% vs the human-approved Stage-2 cash table through post ~30, +6.7% at full max. **This plan's cost model rides on top of that** and must state its own delta.
