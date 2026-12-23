# Phase 5.2 — Play-mode evidence session log (2026-08-25, device local ~20:08–20:20)

Editor 6000.5.5f1, Unity Pipeline CLI. Game view custom rendering resolution 1290x2796
(portrait reference); UI panel verified `worldBound (0,0,1290,2796)`. Captures via
`capture_game_view --source screen` at 645x1398 (half res). Save byte-copied before Play,
restored bit-identical after (save_shas.txt). No script edits during Play. No scene
saved (Game.unity mtime 17:40 local predates this session's first action ~19:40 local).

Device local time throughout: **20:08–20:20** — outside the old 22:00–06:00 device-night
window. That makes the night captures below the LIVE half of TIMELINE C direction 2:
with the old code, ambient Sleeping at device 20:1x was IMPOSSIBLE; every "sleeping under
the moon chip" frame in this session exists only because the game clock is now the pose
authority. Direction 1 (device night / game day) cannot be staged at this hour —
`DateTime.Now` is not mockable — and is proven by the driven timelines
(timeline_before/after.txt) + `GameClockNightWindowTests.IsNight_IgnoresDeviceWallTimeEntirely`.

## Steps (each line = one eval/capture; staging explicitly labelled)

1. `editor_play` → Title. Probe: machine=TitleFlowState, deviceLocal=20:08.
2. Staging: `DebugForceTitleContinue()` → HomeFlowState. Load ran offline catch-up.
3. State dump: D281 06:00 tick=2250 tod=2 gameNight=False energy=100/100 ambient=Idle camX=81.0.
4. **cap1**: "Welcome back" card (+22 energy/+135 likes/+9$/+10 followers); chip already
   D282 00:00 + MOON with the character lying in the bed behind the card — the swap
   visibly consistent on the very first frame sequence after load.
5. Staging: dismiss summary; `Clock.IsPaused=true`; `AdvanceTicks` to tod 2 (06:00);
   `State.Energy=100` → "day + full energy" (bed UNAVAILABLE).
6. Real-tap poll (atomic read+tap, 15 tries while the character wandered): off-screen taps
   Pick=null (correct negatives), two intercepted by an event card (Pick=event-card/
   event-scrim, correctly swallowed; scrim tap skipped the event). Try 15: camX 25.0,
   tap (465.5,2003.5), **Pick=bed-hit → HomeFlowState stays, shakeActive=true** (shake
   translate consumed by an eval-inflated first frame — instrumentation artifact).
7. Staging: `Time.captureDeltaTime=1/60` (runtime setting). Re-tap: camX 28.7, tap
   (447.5,2003.5), Pick=bed-hit → no sleep, shake ran fully:
   **DebugBedShakeMaxAbsOffsetPx = 15.00 device px** (3 native px × 5). **cap2** taken
   right after (shake settled — decayed sine, 0.24s).
8. Staging: `State.Energy=30` (low), `Clock.IsPaused=false` — tick still 2266, tod 2
   (EXACTLY 06:00, the B-EDGE). Real tap: camX 45.0, (365.5,2003.5), **Pick=bed-hit →
   SleepFlowState (WalkingToBed), start tick 2266**.
9. Sleep ran (high editor fps under captureDeltaTime compressed it): woke via the
   wake-tick exit after 8 ticks (energy 30→86 during sleep; clock kept running while the
   "Good morning" card waited, regen continued to 100 by poll time — normal unpaused-Home
   behaviour). **cap3**: "Good morning — You slept for 1 days, +56 energy" (= 8 ticks × 7,
   the exact morning-exit arithmetic; pre-fix this tap woke instantly with +0).
10. Staging: dismiss summary; pause clock; `AdvanceTicks` to tod 7 (21:00 night);
    `State.Energy=100` (nudge must come from the night arm alone). Ambient poll (1 Hz)
    flipped Sleeping within ~1s: `ambient=Sleeping tod=7 energy=100`.
    An event card intercepted the first capture (skipped, staging).
11. **cap4** (the night-nudge deliverable): chip **MOON D328 21:00**, character in the
    Sleeping pose on the bed, **Zzz puffs** drifting above her, **bed sparkle** visible on
    the mattress, energy pips FULL, [+] CTA + nav fully visible and input-unblocked —
    at device local 20:18 (impossible pre-fix). All FX in diorama space (pan-correct).
12. Staging: `AdvanceTicks` to tod 4 (12:00). Ambient flipped Idle within ~1s.
    **cap5**: chip **SUN D329 12:00**, character standing awake, no zzz, no sparkle.
13. `Time.captureDeltaTime=0`, `editor_stop`, save restored (SHA pair in save_shas.txt).

## Caveats / artifacts (all instrumentation-side, none in shipped code)
- Eval roundtrips block the player loop → the first frame after an eval carries a >1s
  deltaTime. Consequences during the session: the first shake completed in one frame
  (fixed by captureDeltaTime for measurement), and at high editor fps with
  captureDeltaTime=1/60 the game clock raced (~days per real minute) while cards were up.
  Real devices tick 1 frame ≈ 1/60s; none of this affects shipped behaviour.
- The event-skip and the session's tick/energy mutations were staging; the save restore
  discarded all of it.
