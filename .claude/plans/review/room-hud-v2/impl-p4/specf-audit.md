# Spec-F audit — shipped gear SOs vs SPEC-content-gear.md §2 grid

**Date:** 2026-08-25 · **Auditor:** unity-implementer (PLAN-room-hud-v2 Phase 4 item 4)
**Method:** raw YAML of all 8 `Assets/_Game/Data/Gear/*.asset` read field-by-field against the spec's
§2 grid (BonusPoints / CapBonus {C,F,V,P,E} / BaselineBonus {C,F,V,P,E} / StageTickReduction) plus cost.
Freshness and Engagement have no serialized fields on `GearSO` (spec §5: structurally impossible to author) —
they are listed as `—` below and verified 0 in `ToCore()` by construction.

## Verdict summary

**ALL 8 ASSETS MATCH THE SPEC GRID EXACTLY — zero data deviations, zero data fixes needed.**

The "mic granting Creativity per screenshots" drift the plan flags is real but lives in the **shop UI copy,
not the data**: `ShopViewModel.DescribeEffect` (SPEC-shop-room.md §3.2 era) renders the LEGACY
`_axis`/`_baselineBonus` fields, and mic/pc carry legacy `_axis: 0` (= ScoreAxis.Creativity) for the retained
legacy publish path (SPEC-content-gear.md §7 keeps those fields byte-for-byte on purpose). Since the live
plan path prices posts by `EffortModifiers` (spec §7's own "state in the shop UI" consequence), the shop now
renders a new `DescribeEffortEffect` built from the effort payload (mic → Production, ring light/phone →
Visuals, pc → Creativity + editing speed); `DescribeEffect` and its worked-value test pins are untouched.
All 8 new copy strings are pinned to the grid in `CreationStageLabelsTests`.

## Per-field table (shipped = raw YAML value; spec = §2 grid)

| Asset | Field | Shipped | Spec | Verdict |
|---|---|---|---|---|
| ringlight_t1 | _cost | 120 | $120 | MATCH |
| ringlight_t1 | _bonusPoints | 0 | 0 | MATCH |
| ringlight_t1 | _capBonus C/V/P/E | 0/1/0/0 | {0,*0*,+1,0,0} | MATCH |
| ringlight_t1 | _baseline C/V/P/E | 0/0.5/0/0 | {0,*0*,+0.5,0,0} | MATCH |
| ringlight_t1 | _stageTickReduction | 0 | 0 | MATCH |
| ringlight_t2 | _cost | 480 | $480 | MATCH |
| ringlight_t2 | _bonusPoints | 1 | +1 | MATCH |
| ringlight_t2 | _capBonus C/V/P/E | 0/1/0/0 | {0,*0*,+1,0,0} | MATCH |
| ringlight_t2 | _baseline C/V/P/E | 0/1.1/0/0 | {0,*0*,+1.1,0,0} | MATCH |
| ringlight_t2 | _stageTickReduction | 0 | 0 | MATCH |
| mic_t1 | _cost | 150 | $150 | MATCH |
| mic_t1 | _bonusPoints | 1 | +1 | MATCH |
| mic_t1 | _capBonus C/V/P/E | 0/0/1/0 | {0,*0*,0,+1,0} | MATCH |
| mic_t1 | _baseline C/V/P/E | 0/0/0.3/0 | {0,*0*,0,+0.3,0} | MATCH |
| mic_t1 | _stageTickReduction | 0 | 0 | MATCH |
| mic_t2 | _cost | 600 | $600 | MATCH |
| mic_t2 | _bonusPoints | 2 | +2 | MATCH |
| mic_t2 | _capBonus C/V/P/E | 0/0/2/0 | {0,*0*,0,+2,0} | MATCH |
| mic_t2 | _baseline C/V/P/E | 0/0/0.9/0 | {0,*0*,0,+0.9,0} | MATCH |
| mic_t2 | _stageTickReduction | 0 | 0 | MATCH |
| phone_t1 | _cost | 180 | $180 | MATCH |
| phone_t1 | _bonusPoints | 1 | +1 | MATCH |
| phone_t1 | _capBonus C/V/P/E | 0/1/0/0 | {0,*0*,+1,0,0} | MATCH |
| phone_t1 | _baseline C/V/P/E | 0/0.3/0/0 | {0,*0*,+0.3,0,0} | MATCH |
| phone_t1 | _stageTickReduction | 0 | 0 | MATCH |
| phone_t2 | _cost | 720 | $720 | MATCH |
| phone_t2 | _bonusPoints | 2 | +2 | MATCH |
| phone_t2 | _capBonus C/V/P/E | 0/1/0/0 | {0,*0*,+1,0,0} | MATCH |
| phone_t2 | _baseline C/V/P/E | 0/0.9/0.3/0 | {0,*0*,+0.9,+0.3,0} | MATCH |
| phone_t2 | _stageTickReduction | 0 | 0 | MATCH |
| pc_t1 | _cost | 210 | $210 | MATCH |
| pc_t1 | _bonusPoints | 1 | +1 | MATCH |
| pc_t1 | _capBonus C/V/P/E | 0/0/0/0 | {0,*0*,0,0,0} | MATCH |
| pc_t1 | _baseline C/V/P/E | 0/0/0/0 | {0,*0*,0,0,0} | MATCH |
| pc_t1 | _stageTickReduction | 1 | 1 | MATCH |
| pc_t2 | _cost | 840 | $840 | MATCH |
| pc_t2 | _bonusPoints | 2 | +2 | MATCH |
| pc_t2 | _capBonus C/V/P/E | 2/0/0/0 | {+2,*0*,0,0,0} | MATCH |
| pc_t2 | _baseline C/V/P/E | 0.7/0/0/0 | {+0.7,*0*,0,0,0} | MATCH |
| pc_t2 | _stageTickReduction | 2 | 2 | MATCH |

Legacy fields (`_axis`, `_baselineBonus`, `_varianceDelta`) spot-checked unchanged against the
SPEC-money-gear-era values (e.g. pc_t2 `_baselineBonus: 1.6`, `_cost: 840`) — spec §6 requires them
left exactly as they are, and they are. Aggregation cross-check: BonusPoints maxed
1+2+2+2 = **7**, all-T1 sum = **+3** / caps {0,0,+2,+1,0} / baselines {0,0,+0.8,+0.3,0} —
equals the spec's §3/§4 tables (and the F2/C-placeholder test pins already green in the suite).

## Consequence shipped this phase (UI copy, zero data edits)

- `ShopViewModel.DescribeEffortEffect` (new, pure static) + `ShopItemSource` effort payload fields;
  `UIRootController.BuildShopViewModel` fills them from `GearSO`. Legacy `DescribeEffect` untouched
  (its ShopViewModelTests pins compile and pass unmodified — zero test-file edits).
- New copy pinned per item in `CreationStageLabelsTests.DescribeEffortEffect_AllEightGearItems_MatchSpecFGrid`.
