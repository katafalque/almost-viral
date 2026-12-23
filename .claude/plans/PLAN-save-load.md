# PLAN: Save/Load v1

**Executor:** Orchestrator. **This plan has NO human gates** — every gate is mechanical (tests, console, verification evidence). Designed to run unattended. If anything requires a human decision, log it to STATUS.md as an open question, choose the most conservative option, and continue; never block waiting.

## Context

First-playable is done (see STATUS.md). `GameState` is a save-ready POCO in `Game.Core`. Goal: player progress (followers, post history, clock state) survives app kill and editor restart. Local JSON only.

Required skills — every implementer delegation names these and requires the report to state what was applied from each: `save-load-serialization`, `scriptableobject-architecture` (SO references inside saved data), `event-bus-system` (autosave triggers), `automated-unit-testing`.

## Constraints

- Save logic lives in `Game.Core` behind `ISaveService` (pure C#, testable, no UnityEngine). A thin `Game.Presentation` adapter handles file I/O paths (`Application.persistentDataPath`) and lifecycle hooks.
- JSON, human-readable in v1 (debuggability beats obfuscation for now).
- **Schema version field + migration hook from day one.** v1 ships with version=1 and a working migration pipeline proven by a test that migrates a fabricated version-0 payload.
- Topic references serialize as stable string ids, never SO instance data — loading must survive topic assets being reordered/renamed in the editor.
- Corruption safety: write-to-temp-then-atomic-rename; on unreadable/corrupt save, back it up to `.bak` and start fresh — never crash, never silently overwrite the evidence.
- Do not modify existing sim logic or UI beyond the integration points in Phase 3. Do not touch project settings.

## Phase 1 — Spec (unity-game-architect)

Spec covers: exact save schema (field list with example JSON payload), what is deliberately NOT saved (derived/transient state — list it), `ISaveService` API, autosave trigger list (post published, day advanced every N days, app pause/quit), load-on-boot flow including first-run detection, migration pipeline design, corruption handling flow, and ≥10 concrete test cases including: round-trip equality, version-0→1 migration, corrupt-file recovery, unknown-future-version handling, missing-topic-id handling.

**Gate:** spec complete with example payload and all test cases concrete. Orchestrator checks completeness against this paragraph literally.

## Phase 2 — Core implementation (unity-implementer)

1. Tests first from the spec's cases, then implement `ISaveService` + JSON serializer + migration pipeline in `Game.Core`.
2. Author the version-0 fixture payload for the migration test.

**Gate:** all new tests green + full suite (79 existing + new) green, console clean, `Game.Core` still engine-free, determinism suite still passes.

## Phase 3 — Integration (unity-implementer)

1. Presentation adapter: persistentDataPath file provider, `OnApplicationPause/Quit` save hooks, load-on-boot in the Boot scene flow, first-run → fresh `GameState`.
2. Wire autosave triggers via the existing event bus (no polling).
3. Editor verification evidence required in report: play → post content → stop play → play again → followers/history intact (screenshots or logged values before/after); corrupt the save file manually via script → relaunch → fresh start + `.bak` exists.

**Gate:** evidence present for both flows, full test suite green, console clean.

## Phase 4 — Acceptance & wrap

- [ ] Progress survives editor play-mode restart (evidence in Phase 3).
- [ ] Corrupt save → graceful fresh start with `.bak` preserved.
- [ ] Fabricated v0 save migrates to v1 in test.
- [ ] Save file human-readable JSON; topic refs are string ids.
- [ ] Zero changes to sim behavior: determinism + all pre-existing tests untouched and green.
- Update STATUS.md (mark known-gap #2 resolved), final report with any open questions for the human, suggested next plan: offline catch-up (gap #3) which builds directly on this.

## Out of scope

Cloud saves, multiple slots, encryption, offline catch-up simulation (next plan), settings persistence, iCloud.
