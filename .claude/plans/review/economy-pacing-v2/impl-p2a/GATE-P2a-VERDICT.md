# P2a GATE — VERDICT: ✅ ACCEPTED (Spec D complete; Spec C steps 1–5 complete)

**Date:** 2026-08-26 · **Gate:** orchestrator self-review, delegated by the human's unattended-run directive.
**Rounds:** 1 interrupted (accidental user stop) + 1 completion pass. **Zero revision rounds used.**

## Orchestrator-verified independently

| Check | Result |
|---|---|
| Test XML genuine | ✅ `TestResults-final-608.xml` — header `total="608" passed="608" failed="0"`, and **608 actual `<test-case>` elements**, 0 `result="Failed"`. Self-consistent. Disclosed as mechanically converted from the live Editor's per-test JSON (raw JSON parked alongside) — an honest provenance statement, not a claim of a headless run. |
| Ledger reconciles | ✅ `609 − 38 + 11 + 18 + 8 = 608` |
| Archive manifest real | ✅ All 7 files present under `Assets/_Game/_retired/` and `Assets/_Game/Tests/_retired/` with per-directory `README.md`; **all 7 originals confirmed gone**. Nothing hard-deleted. |
| `Game.Core` purity | ✅ `noEngineReferences: true`; the 7 `UnityEngine` grep hits are **all comments** — `using Unity` count is **0**. |
| Energy removed | ✅ All 4 residual production mentions are spec-mandated: `PublishBlockReason.InsufficientEnergy` (kept per ruling R3, append-only), `MigrationV2ToV3`'s historical `EnergySentinel` (required by Spec C §3.1), `MigrationV5ToV6.GiftFor(bankedEnergy)`, `SaveWarnings.EnergyGift`. |
| Spec D coverage | ✅ All 11 test IDs present; gift table pinned to the exact §4 values (100→20, 63→12, 50→10, 7→1, 3→0, −1→0, 250→20) plus the `MaxGiftCash == GiftFor(int.MaxValue)` identity. |
| Spec C coverage (in-scope) | ✅ 7 of 7 in-scope IDs present as 8 cases. |
| The 2 unlisted retirements | ✅ Genuinely retired, and each leaves an **in-file comment explaining why** rather than vanishing silently. Good discipline — verified by reading, after a naive grep initially suggested otherwise. |
| Dev save | ✅ Untouched (EditMode-only throughout; SHA recorded, last-modified predates the session). |

## Three defects the completion pass found in the inherited code — all real, all fixed

The interrupted first agent left work that *looked* complete. It was not:

1. **`ISaveService.Load` interface signature lacked `knownHustleIds`** — `SaveService` did not implement its own interface. **The project did not compile at all.** Nothing had been compiled before the stop, so this was undiscovered.
2. **`GameState.SchemaVersion` default was still `5`** while `CurrentSchemaVersion` was 6 — caught by `NewGameFactoryTests.CreateFreshState_IsPristine` going red on the baseline run. A fresh save would have been stamped v5.
3. **`MigrationV5ToV6.GiftFor`/`MaxGiftCash` were `internal`**, per Spec D §3's own pseudocode, but `Game.Core` has no `InternalsVisibleTo` to `Game.Tests` — so **Spec D's own test 2 could not compile against them.** Widened to `public` (the documented `EventService` precedent).

**This vindicates the decision to task the completion pass with auditing rather than building on top.** Had it trusted the state table, defects 1 and 2 would have shipped.

## Deviations — all ACCEPTED, three with mandatory carry-forward

| # | Deviation | Ruling |
|---|---|---|
| 1 | Spec C test 2's `InsufficientFunds` clause and test 2b's live-session assertion built in reduced form — both need Spec A machinery that is out of scope | **ACCEPTED.** Correctly refused to fabricate Spec A. **CARRY FORWARD to part 2:** both must be completed once `PublishBlockReason.InsufficientFunds` exists. |
| 2 | Test 15's `DaySummary.DisplayDay` clause dropped (`DayRolloverService` is step 6) | **ACCEPTED. CARRY FORWARD to part 2.** |
| 3 | `EventEffectTests.TryPublishPost_BlockedByEnergy_DoesNotConsumeBoost` **retired rather than renamed** | **ACCEPTED**, and this is the most important carry-forward. With energy gone and no funds gate yet, *nothing can block a publish*, so the invariant "a blocked publish must not consume the one-shot boost" is **currently untested**. Spec C §11.4 anticipated a rename to `…BlockedByFunds…`; that is only buildable after Spec A. **Part 2 MUST restore this test.** |
| 4 | `GiftFor`/`MaxGiftCash` `internal`→`public` | **ACCEPTED** — see defect 3; the spec was unbuildable as written. |
| 5 | Golden JSON literals generated from a live `SaveCodec.Write` eval rather than hand-transcribed | **ACCEPTED, and preferred.** Eliminates transcription risk on a 100+-key string; no behavioural change. |

## Existing-test edits not covered by Spec C §11.3–§11.5 — all accepted

Four groups, all **mechanical consequences of spec-mandated deletions**, none altering a test's subject:
`EventSelectorTests` + `MilestoneFacadeTests` (`EventEffects` 3-arg→2-arg ctor), `ShellChipTextTests`
(`HintLabel_IsConstantCopy` — `HintLabel()` is deleted by §3.3; orchestrator confirmed the production
method is gone), `EventEffectTests` (deviation 3), `SaveMigrationTests` (a dropped `EnergyUnset`
assertion).

**Finding about the spec, not the implementer: Spec C §11.4's edit list was incomplete.** It missed
four files that a full compile forces. That is a normal limit of static analysis versus compilation,
and the implementer reported each rather than editing silently — which is exactly the behaviour the
brief demanded.

## The suite-count divergence — resolved, and the target restated

608 is **not** comparable to Spec C §11.6's checkpoints (587 / 611 / 650), for three compounding reasons,
all disclosed rather than quietly absorbed:

1. **Scope.** Only 7 of Spec C's 16 test IDs are in this dispatch; steps 6–10 hold the other 10.
2. **Two extra retirements** (−38 vs the spec's −36), both justified findings.
3. **Counting basis.** The spec counted **test IDs**; NUnit counts **cases**. Spec D's 11 IDs became
   **18 cases** (test 2 is `[TestCase]`-parametrized), and Spec C's 7 became 8.

**Ruling: the Phase-2 exit gate is an accounted ledger, not a fixed number** — which is what the P0
recon ruling already required (`start − retired + rehomed + new = end`, with any unexplained delta a
defect). **Spec C §11.6's "650" is hereby superseded as a hard target** and demoted to a
non-binding estimate; the part-2 gate will be judged on a reconciling ledger and a green suite.

## Spec defects reported by the implementer — all accepted as genuine

1. Spec D §3's `internal` accessors are unbuildable against Spec D §7 test 2. *(Fixed.)*
2. Spec C §12 test 2 requires Spec A's `InsufficientFunds` inside a Spec-C-only dispatch — an ordering
   error in the spec.
3. Spec C §12 test 2b requires reading `Shell.CtaMode`, but `AppShellView` exposes no getter and no
   test in this codebase instantiates Presentation views. Correctly scoped down rather than inventing
   an API the spec never sanctioned.
4. Spec C §12 test 15 references `DaySummary`, which step 6 creates.
5. **Pre-existing, flagged not fixed:** `SaveService`'s soft-validation comments reuse rule numbers
   `S17`/`S18` for two different rules each (an events-spec S17 and Spec D's S17 both exist). Comment-only,
   no functional impact. **Correct call to flag rather than renumber the project's whole validation
   history mid-plan.** Logged for the human.

## Ruling

**ACCEPTED.** Spec D is complete and audited; Spec C steps 1–5 are complete; the suite is green at 608
with a reconciling ledger; energy is gone from code, data and UI with every removal archived. Part 2
(Specs A + B) is cleared to start.

**Binding carry-forwards into the part-2 brief:** restore the blocked-publish/boost invariant test
(deviation 3 — currently uncovered); complete Spec C test 2's `InsufficientFunds` clause and test 2b;
complete test 15's `DaySummary` clause when step 6 lands; and continue the archive-before-delete rule.
