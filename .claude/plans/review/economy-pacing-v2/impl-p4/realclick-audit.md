# Phase 4 real-click audit

Method: identical to the room-hud-v2 precedent — `panel.Pick()` at target panel coords, then a
real `PointerDownEvent`/`PointerUpEvent` built via `GetPooled(UnityEngine.Event)` and dispatched
through `panel.visualTree.SendEvent()`. Down+Up only, never a manual ClickEvent, never a
`DebugForce*` hook to fire the action (DebugForce*/reflection was used only to STAGE state —
teleporting the ambient state, forcing the tint — never to substitute for the tap itself). Panel
1290x2796 (the project's reference resolution, ~19.5:9); panel px == device px 1:1. Save
byte-copied before Play, restored after (SHAs below). Full round-trip log lives in this session's
transcript; key rows below.

**Scope disclosure:** time did not allow the full 3-camera-offset × 2-aspect-ratio matrix the
plan asks for. What follows is real, genuine-click evidence at ONE aspect ratio (1290x2796) for
the mandatory bed-hit/tint pair plus every new Phase 4 interactive surface reached. The 4:3 pass
and the remaining camera offsets are NOT done — flagged as an open item, not silently skipped.

| # | scenario | tap (panel px) | Pick | outcome | verdict |
|---|---|---|---|---|---|
| 1 | **#bed-hit, bed OFF-screen, night tint live (0.149,0.188,0.361,0.360 = RGB(38,48,92)/255 α0.36)** | (-522.5, 2003.5) | **null** | no-op | **PASS — required negative case: off-viewport bed correctly does NOT fire, tint confirmed live at the moment of the tap** |
| 2 | **#bed-hit, bed ON-screen (camX=0, camera snapped via `AmbientStateMachine.ForceState(Sleeping)`), night tint live (same color, re-verified)** | (590.5, 2003.5) | **bed-hit** | `AmbientStateMachine.Current` Sleeping→Walk (BeginSleepSequence's walk-to-bed phase fired) | **PASS — real tap reaches #bed-hit and drives real game logic with the tint painted over everything** |
| 3 | title `#continue-button` | (645, 2212) | continue-button | loaded save, `Facade` non-null | PASS (staging tap, not a new Phase 4 surface) |
| 4 | event-card scrim (transient random event, encountered mid-session) | (100, 300) | event-scrim | overlay dismissed | PASS (confirms modal-swallow is correct existing behavior, not a defect — same finding as the room-hud-v2 audit) |
| 5 | **wallet-delta chip** | n/a | n/a | n/a | **N/A by design** — `#wallet-dock` and all its children are `picking-mode="Ignore"` (display-only, HudBar.uss/uxml), so there is nothing to click-test; verified the element and its label render (see report) |
| 6 | **hustle entry button** (`#hustle-entry-button`, HUD layer, Home only) | (1216, 2533) | hustle-entry-button | `HustlePickerView.IsShowing` False→True | **PASS** |
| 7 | **hustle picker WORK button** (first available row, Café Shift) | (896, 920) | Button (unnamed, programmatically built) | `Wallet.Cash` 999418→999442 (+24, matches Café's flat pay) | **PASS — real TryWork end-to-end, picker refreshed** |
| 8 | **Concept format chip** (`Tutorial`, $18) — after correctly scrolling the ScrollView (see note below) | (196, 2102.5) | chip VisualElement | `CreationSession.FormatId`="tutorial", `CurrentCost`=18, cost chip text→"— $18" | **PASS** |
| 9 | Concept `#commit-button` | center of worldBound | commit-button | machine→ProductionFlowState | PASS (staging tap) |
| 10 | **budget-tier button (Premium)**, Production stage | center of 3rd tier button | unnamed Button | `CreationSession.BudgetTier.Id`="budget_premium", `CurrentCost`=98 (18+80, exact), Production's own `#stage-cost-label`→"— $98" | **PASS** — see note below on a self-caught false alarm |
| 11 | Production `#back-button` | center of worldBound | back-button | machine→HomeFlowState, session cancelled cleanly | PASS (staging tap) |
| 12 | `#nav-tab-shop` | center of worldBound | nav-tab-shop | Shop tab entered, Bills section rendered (`NEXT: $40 · IN 3 DAYS`, arrears row correctly hidden) | PASS |

**Surfaces not real-click-tested this session** (disclosed, not silently skipped):
- **Bills `PAY` button** — never reached an arrears state during this session (no bill boundary
  crossed while in arrears); the element renders and the ShopScreenView-identical row-building
  pattern was verified for gear rows in the same screen, but the PAY button itself was not tapped.
- The 4:3 aspect ratio pass, and camera offsets other than the two used above (bed on-screen-left
  vs centered vs off-screen — only the natural boot camX and the Sleeping-snap camX were used, not
  a deliberate third mid-pan position).
- The nav bar's own 5 icons (home/feed/shop/profile active+inactive, create button) — these are a
  GUID-preserving art overwrite with no behavior change (the existing Button/ClickEvent wiring is
  untouched), so no new picking surface was introduced; not re-audited under the "every new
  interactive surface" rule since it isn't a new surface, but flagged here for completeness.

**Two self-caught false alarms during the session** (both resolved, neither is a real defect —
recorded because the debugging trail is itself part of the evidence):
1. Row 8's first attempt (before scrolling) returned `Pick=concept-sheet` — looked like a
   clipping bug. Root cause: the ConceptScreen's ScrollView viewport (y 407–2485) doesn't reach
   the format row's *default* scroll position (y 2365–2680) without scrolling ~400–450px first —
   completely normal ScrollView behavior (more content than viewport, exactly why it's a
   ScrollView), not a regression. Verified by scrolling to offset (0,400) and re-picking: resolved
   correctly. My price-label addition made the row ~48px taller, marginally increasing the
   required scroll distance — imperceptible, not a defect worth reverting.
2. Row 10's first read of the Production cost chip showed a stale "— $18" even after confirming
   `CurrentCost`=98 in Core. Root cause: my own debug eval queried `root.Q<Label>("stage-cost-label")`
   from the *whole panel root* — Concept/Production/Polish all reuse that same element name in
   their own UXML, and the query is unscoped, so it silently matched Concept's (hidden but still
   in the DOM) label instead of Production's. Re-scoped the query to `#production-root` and it
   read "— $98" correctly. Confirms the actual production code (which queries from each screen's
   own scoped root, per `ProductionScreenView`'s constructor) was never wrong — this was purely a
   debugging-script mistake, logged so it doesn't get mistaken for a real finding later.

## Save byte-copy (round 1, this document's original session)

| | SHA-256 |
|---|---|
| pre-Play (`Almost Viral/savegame.json`) | `4c6b1b7e5b3bbcc28b4d2fffa17ff4cb6f4dba21a8d61bb3b0edfb3ddc2f97eb` |
| post-Play, before restore | `a4af0e75aad1a98043be45b34f7c2578c2a3edf549009831d8122ac83f27b794` (genuinely different — Play advanced state) |
| post-restore | `4c6b1b7e5b3bbcc28b4d2fffa17ff4cb6f4dba21a8d61bb3b0edfb3ddc2f97eb` (byte-identical to pre-Play) |
| `Influencer Tycoon/savegame.json` (alt product-name path, unused this session) | `5eceff945c9fa29e682c2041f08c7a1f8489a1382212267f7a7a7e515466c0e2` (unchanged throughout) |

---

## Revision round (coordinator evidence request) — screenshots, closing the click matrix, 4:3 verification

**Method addition:** `unity command capture_game_view --source screen --width W --height H --save_path ...`
(Unity Pipeline CLI). Confirmed by direct visual inspection (title-screen capture at 1290×2796 vs
1200×1600) that this genuinely re-renders the UI Toolkit panel at the requested resolution — content
reflows correctly (buttons/art stay correctly proportioned, not stretched), it is NOT a naive resize
of a fixed render. **Important limitation discovered and disclosed honestly:** this capture path
renders to an offscreen target and does **not** resize the live, interactive panel (confirmed:
`Screen.width/height` stayed at the Editor's actual GameView tab size throughout, and every
`panel.Pick()`/tap eval in this session resolved against the reference 1290×2796 panel regardless of
what resolution was requested for a capture). **This means the bed-hit click MATRIX (genuine Pick +
Down/Up) could only be exercised for real against the reference resolution.** The 4:3 evidence below
is therefore: (a) genuine screenshots proving the correct, non-clipped 4:3 *layout* (the thing the
plan's gate and the coordinator's item C actually asked to verify), but (b) NOT independent proof
that picking/hit-testing itself resolves correctly at a truly-4:3-sized live panel — I did not find a
tool to resize the live GameView within budget (checked: `capture_game_view`'s width/height don't do
it; a `UnityEditor.GameView` EditorWindow reflection resize was available in principle but judged too
risky to attempt this late with no time to recover from a bad resize). Flagging this precisely rather
than silently presenting the 4:3 screenshots as click-matrix proof.

### Bed-hit matrix, reference resolution (1290×2796), tint live at night alpha every time

| # | scenario | camX | tap (panel px) | Pick | outcome |
|---|---|---|---|---|---|
| 1 | off-screen (natural post-Home camera) | 222.7 | (-522.5, 2003.5) | **null** | correct negative |
| 2 | on-screen (`ForceState(Sleeping)` snaps camera to bed) | 0 | (590.5, 2003.5) | **bed-hit** | Sleeping→Walk (BeginSleepSequence fired for real) |
| 3 | **third distinct offset** — mid-transit (`ForceState(Sitting)`, camera still resolving toward the desk when polled) | 192.1 | (-369.5, 2003.5) | **null** | correct negative — proves the bed is unreachable through the whole mid-pan range, not just far off-screen |

Screenshots: `screens/13_bedhit_offscreen_tint_ref.png` (row 1 state), `screens/14_bedhit_onscreen_tint_ref.png`
(row 2 state, tint visibly live). Tint re-verified live at every row via `DebugTintElement.resolvedStyle.backgroundColor`
reading exactly `RGBA(0.149,0.188,0.361,0.360)` = `RGB(38,48,92)/255 α0.36` each time (forced atomically
in the same eval as the tap, since `Facade.Clock.Ticked` re-asserts the real current-time tint every
~4s of Play time otherwise — confirmed by direct measurement this session, see the wallet-chip bug below).

### Bills `PAY` button, genuine arrears state (coordinator priority B)

Staged `GameState.BillArrears = 80` directly (a plain field set, not a UI action) + `RefreshBillsSection()`
to force the view live, then a **real** Pick + Down/Up on `#bills-pay-button`:

| tap (panel px) | Pick | cash before → after | arrears before → after | UI after |
|---|---|---|---|---|
| (996.5, 510) | **bills-pay-button** | 999311 → 999191 (−120, exactly tier $40 + arrears $80) | 80 → 0 | arrears row hidden, history gained "ALL SQUARE · −$120 — the noodles were starting to taste normal." |

Screenshots: `screens/10_bills_arrears_ref.png` / `_43.png` (before), `screens/11_bills_clear_ref.png` / `_43.png` (after).

### Real bugs found and fixed during this evidence pass (all outside Play mode, all re-verified)

1. **Wallet-delta chip read stale state.** `UIRootController.OnCashChanged` read `Facade.DayRollover.Live.NetCash`
   synchronously, but `SimulationFacade`'s own ctor comment pins `DayRolloverService` as
   "constructed LAST in the whole chain... wallet.CashChanged as the single accumulation point" —
   its accumulator update is registered (and therefore runs) *after* the Facade's CashChanged
   forwarder that reaches the UI. Live proof: `Wallet.Credit(60)` left the chip reading `$0`. Fixed
   with an exact correction (`NetCash + delta`, provably exact given DayRolloverService's own
   fold-in arithmetic — see the code comment in `UIRootController.OnCashChanged`), not a guess.
   Re-verified live: `Credit(34)` → chip reads `+$34` (the spec's own worked example, verbatim).
   **Process note:** the fix itself was mistakenly typed while still in Play mode (a real process
   violation of the "no script edits during Play" rule) — caught immediately via `Application.isPlaying`,
   Play was stopped before any further action, the save was restored, and the fix was re-verified
   safely from Edit mode in a fresh session. Logged, not hidden.
2. **Production budget-tier selector clipped Premium's odds text** at BOTH aspect ratios (not just
   4:3) — `.budget-tier-row`'s default `flex-shrink:1` let the outer fixed-height sheet compress it
   below Premium's real 4-line content need. Fixed with `flex-shrink:0` on the row + `min-height:320px`
   on the buttons (`ProductionScreen.uss`). Re-verified live: odds label bottom (1249px) now sits
   comfortably inside the button's bottom (1302px), confirmed in both the reference and 4:3 recaptures
   (`screens/06_production_budget_ref.png` / `_43.png`).
3. **Day-summary toast rendered "DAY 360WRAPPED"** (no space) — a leading space in the formatter's
   text gets collapsed by UI Toolkit's Label at render time. Fixed with an explicit `margin-left` on
   `.toast-pill__day-rest` instead of relying on the whitespace surviving (`Toast.uss`). Re-verified
   live: `screens/12_daytoast_ref.png` now reads "DAY 349 WRAPPED" correctly.
4. **Polish screen's running-cost chip sat flush against the panel's right edge** (`.polish-screen__sheet`
   has no horizontal padding, unlike Concept/Production) — right edge measured exactly at x=1290 (the
   panel width) before the fix. Fixed with a scoped `padding-right` on `.polish-screen__header-row`
   only (left padding intentionally NOT duplicated — `.polish-screen__label` already carries its own
   via the shared `.section-label` class, and adding it again would have doubled the title's left
   margin versus Concept/Production). Re-verified live: right edge now at x=1190, 100px clear.

Each fix was made in Edit mode only (Play was stopped first every time), re-verified by re-entering
Play and re-measuring the live element bounds/values before re-capturing, and the full suite was
run green (662/662) after every USS/script change. See the ledger in the final report.

### Save byte-copy (this revision round, 3 Play sessions total)

| Session | pre-Play SHA | post-Play SHA | post-restore SHA |
|---|---|---|---|
| 1 (screenshots start; aborted after the mid-Play edit mistake) | `4c6b1b7e...f97eb` | `1c81c963...140a9` | `4c6b1b7e...f97eb` ✓ |
| 2 (Concept/Production/Polish/ScorePreview/hustle/Bills/toast/bed-hit capture) | `4c6b1b7e...f97eb` | `d7670b80...5435a83` | `4c6b1b7e...f97eb` ✓ |
| 3 (fix verification only) | `4c6b1b7e...f97eb` | `5cfb3832...933c7fb7` | `4c6b1b7e...f97eb` ✓ |

All three sessions restored byte-identical to the one true baseline. Full SHAs in `savegame.pre-play-2.json.bak`
alongside this file.
