# Phase 5.2 — real-click audit (bed disabled-shake + sleep branch)

Method: identical to the Phase-2 audit — `panel.Pick()` at the target panel coords, then a
real `PointerDownEvent` + `PointerUpEvent` constructed via `GetPooled(Event)` and dispatched
through `panel.visualTree.SendEvent()`. Down+Up only, never a manual ClickEvent. Panel
1290x2796 (verified live: `rootVisualElement.worldBound = (0,0,1290,2796)`); panel px ==
device px 1:1. Tap coordinates computed LIVE from `DebugBedHitWorldBound` in the same eval
as the dispatch (atomic read+tap — the camera pans with the wandering character, so a stale
coordinate would be invalid; taps only count when Pick returned the target). Staging
(clock pause, `AdvanceTicks`, energy set, `Time.captureDeltaTime=1/60`) used only to stage
state — never to simulate a tap. Save byte-copied before Play and restored after
(save_shas.txt). Full step log: play_session_log.md.

| # | scenario | camera | tap (panel px) | Pick | outcome | verdict |
|---|---|---|---|---|---|---|
| 1 | day (06:00) + energy 100/100, bed OFF-screen | camX 257.4 | (-696.5, 2003.5) live bed centre | **null** (bed-hit x:-1189, off-panel) | no-op, machine stays HomeFlowState | PASS (required negative — off-viewport bed not tappable, matches P2 row 3) |
| 2 | day (06:00) + energy 100/100, bed on-screen — **disabled branch** | camX 25.0 → 28.7 | (465.5, 2003.5) / (447.5, 2003.5) | **bed-hit** | machine STAYS HomeFlowState (no SleepFlowState), `DebugBedShakeActive=true` immediately post-dispatch, shake max abs translate **15.00 device px** (= 3 native px × 5, the exact ShopMotion denied-shake amplitude) applied to the bed element + #bed-hit | **PASS — Spec B §5 disabled shake fires on a real tap; no sleep** |
| 3 | 06:00 EXACTLY (tod 2 = wake tick) + energy 30 (low) — **available branch, B-EDGE live** | camX 45.0 | (365.5, 2003.5) | **bed-hit** | machine → SleepFlowState (phase WalkingToBed), sleep start tick 2266 (tod 2); slept 8 ticks to the next 06:00; "Good morning — You slept for 1 days, **+56 energy**" (cap3) | **PASS — sleep works as today on the available branch, and the 06:00-entry edge now restores 56 energy instead of 0** |

Notes:
- Row 2 first ran without `captureDeltaTime`: the click path fired (`shakeActive=true`,
  no sleep) but the first post-eval frame's inflated deltaTime (>0.24s, an artifact of the
  eval blocking the player loop) completed the shake before any translate frame rendered,
  so max offset read 0. Re-run with `Time.captureDeltaTime=1/60` (runtime setting, no
  script edit) recorded the true curve: max |offset| 15.00 device px. Real-device taps have
  no such stall; the artifact is instrumentation-only.
- During row-2 polling, a pending event card intercepted two taps (Pick = event-card /
  event-scrim — correctly swallowed by the modal, the P2 row-7 precedent); the scrim tap
  skipped that event (state change, discarded by the save restore).
- CTA route cannot reach the disabled branch: `AppShellView` raises `RestClicked` only in
  `CtaMode.Rest` (energy low), and low energy is itself an arm of `IsBedAvailable` — so
  the shake is bed-tap-only, as Spec B §5 describes.
