# Retired production files — PLAN-economy-pacing-v2 (Spec C, energy removal)

Date: 2026-08-26. There is no git in this project, so retirement is archive-move, never
delete (SPEC-economy-time.md §11, orchestrator ruling R6). Production `.cs` files are
suffixed `.cs.txt`; the `.asset` is suffixed `.asset.txt` (both take the file out of
Unity's asset database import with no other configuration).

| File | Was | Why |
|---|---|---|
| `EnergyService.cs.txt` | `Assets/_Game/Scripts/Core/EnergyService.cs` | The pacing gate on publishing (SPEC-energy.md §2). SPEC-economy-time.md §3.1: deleted outright — money + burnout replace it as the pacer. |
| `EnergyConfig.cs.txt` | `Assets/_Game/Scripts/Core/EnergyConfig.cs` | Pure mirror of EnergyConfigSO. Deleted alongside EnergyService — nothing in Core references it any more. |
| `EnergyConfigSO.cs.txt` | `Assets/_Game/Scripts/Data/EnergyConfigSO.cs` | The Data-layer ScriptableObject mirror. Deleted per SPEC-economy-time.md §3.1. |
| `EnergyConfig.asset.txt` | `Assets/_Game/Data/EnergyConfig.asset` | The shipped tuning asset (100/50/7/64/2.0). Archived before its backing script (`EnergyConfigSO`) was deleted, so it never ships as a broken-script asset. |
| `SleepFlowState.cs.txt` | `Assets/_Game/Scripts/Presentation/Flow/SleepFlowState.cs` | SPEC-economy-time.md §4: sleep is deleted as a *mechanic* (all 3 phases, the wake catcher, `ShouldWake`) and survives only as ambience — `AmbientStateMachine` (unchanged, already energy-free) plus the new pure `BedInteraction.Resolve` rule. The bed tap now calls `_ambient.BeginSleepSequence()` directly from `UIRootController.OnBedTapped`. |

Every one of these is superseded by SPEC-economy-costs.md (Spec A, budget-tier costs) and
SPEC-economy-income.md (Spec B, hustles/bills) — the plan's replacement pacer — which are
**out of scope for this dispatch** (PLAN-economy-pacing-v2 Phase 2, part 2). Nothing in
`Game.Core`/`Game.Data`/`Game.Presentation` references these files after this dispatch;
verified by project-wide grep for `Energy` (see the phase report).

## Phase 4 — bottom-nav icon redo (PLAN-economy-pacing-v2 Phase 4 item 5)

Date: 2026-08-26. GUID-preserving overwrite — each live file at
`Assets/_Game/Art/UIPixel/<name>` was byte-replaced with the sprite-artist's forge-delivered
art (`.claude/plans/review/economy-pacing-v2/art-nav/icons/`, gate `GATE-P4a-ART-VERDICT.md`
ACCEPTED). The `.meta` (and therefore the GUID every USS/UXML/scene reference points at) was
never touched, so nothing else in the project needed re-wiring. Old bytes archived here with
the SHA-256 (first 16 hex chars) recorded at overwrite time so the change is byte-provable.

| File | Was | Old SHA-256 (16) | New SHA-256 (16) |
|---|---|---|---|
| `icon_nav_home_active.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_home_active.png` | `8a277ca9ab511a23` | `d8eccc903c6b6c14` |
| `icon_nav_home_inactive.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_home_inactive.png` | `ce6405c5066f7ad4` | `c762199b134095de` |
| `icon_nav_feed_active.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_feed_active.png` | `51f1c09e0bb37989` | `96c8957343414516` |
| `icon_nav_feed_inactive.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_feed_inactive.png` | `09c2e6b85b36e573` | `3c54befdc1c3df48` |
| `icon_nav_shop_active.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_shop_active.png` | `3cde06a49727a234` | `13f501213ae993a8` |
| `icon_nav_shop_inactive.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_shop_inactive.png` | `3825543db8349ae8` | `e528a3bb7abaa26a` |
| `icon_nav_profile_active.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_profile_active.png` | `d127137031b8200e` | `267409d1cfb617a9` |
| `icon_nav_profile_inactive.png.txt` | `Assets/_Game/Art/UIPixel/icon_nav_profile_inactive.png` | `f919e147fb6f8312` | `f99afe8ad6a1d75a` |
| `ui_btn_create.png.txt` | `Assets/_Game/Art/UIPixel/ui_btn_create.png` | `084ad4b0008c99f0` | `cb90ab1e268bef7e` |
| `ui_btn_create_pressed.png.txt` | `Assets/_Game/Art/UIPixel/ui_btn_create_pressed.png` | `7db36b232a557fdd` | `aebe8575f58fc051` |

Two brand-new files (no prior asset to archive): `Assets/_Game/Art/UIPixel/icon_bill.png` and
`icon_hustle.png`, both 16×16, wired into the new Shop Bills view and Home hustle affordance.
Reason for the whole batch: `GATE-P4a-ART-VERDICT.md` confirmed the old feed-active and 3 of 4
inactive nav states were thin hollow-outline glyphs while every banner icon was filled/shaded —
the redo brings the nav bar into the same pixel language as the banner.
