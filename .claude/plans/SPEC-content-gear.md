# SPEC-content-gear.md — Gear → stats pipeline (PLAN-content-depth R8, Spec F)

**Status:** ready for implementer. **Owns:** the 8-item `EffortModifiers` grid, the stacking rule, the PC editing-speed mechanic, the stock/mid/maxed budget table, and the resolution of Spec C's F-C9 and test C24. **Does not own:** gear **prices or progression** (SPEC-money-gear §3 is human-approved and untouched), effort/score math (C), weights (D), mastery (E). **Adds ZERO save keys.**

*(Architect-authored 2026-08-24, orchestrator-saved. Shared E+F flag table with orchestrator rulings at the end of this file.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| Saves store gear as **id strings only** (`List<string> OwnedGearIds`); no effect value is ever persisted | `GameState.cs:44`, `SaveCodec.cs:38-42, 141-148` |
| `GearEffects.Aggregate` = highest owned tier per line, cross-line stacks, unknown ids skipped silently | `Gear/GearEffects.cs:13-43` |
| `GearDef` carries `ScoreAxis Axis; double BaselineBonus; double VarianceDelta` feeding the legacy triangular draw | `SPEC-money-gear.md §4.1, §4.2` |
| Prices: ringlight 120/480, mic 150/600, phone 180/720, pc 210/840; T2 requires T1; full kit ≈ post 35 | `SPEC-money-gear.md §3.B, §3.C` |
| `EffortYield` has **9 entries (index 0..8)**; points above 8 clamp to the last entry (7.2) | `SPEC-content-creation.md §4.3` |
| Gear must **never** touch Freshness | `SPEC-money-gear.md:250`, `SPEC-trends.md:182`, Spec D §3.1 |
| `CreationStageTicks = {1,1,1}`, one tick charged per commit, clock paused for the modal | `SPEC-content-pacing.md §3` |
| Energy: 50 per post of a 100 pool, +7/tick ⇒ 56/game-day; burnout window 8 ticks | `SPEC-content-pacing.md §2, §4` |

**Finding that changes a Spec C number (§3.1 below): a category cap above 8 is dead data**, because `EffortYield` saturates at index 8. Spec C's `CapFor` range "6 … 8" is therefore not a coincidence but a hard coherence bound, and this spec makes it a validated invariant.

## 1. Goal

Gear stops being a quiet nudge to two hidden numbers and becomes the thing that changes what you can *do* in a creation session. A ring light gives you the headroom to actually max out Visuals. A mic does the same for Production. A phone gives you both a little more room and a little more polish. And an editing PC gives you back your afternoon — with a real rig, the Polish stage, and then the Production stage, stop costing you in-game hours at all, so you publish before lunch instead of at 3 p.m.

## 2. The grid — all 8 items

```
Game.Core:
  EffortModifiers {
      int      BonusPoints;              // added to CreationConfig.BasePoints
      int[]    CategoryCapBonus;         // len 5, index [Freshness] ALWAYS 0
      double[] CategoryBaselineBonus;    // len 5, index [Freshness] ALWAYS 0
      int      StageTickReduction;       // NEW (FLAG F2) — 0..2
      static readonly EffortModifiers None;      // 0, {0,0,0,0,0}, {0,0,0,0,0}, 0
  }
```

| Line | Tier | Cost | Bonus­Points | CapBonus {C, *F*, V, P, E} | BaselineBonus {C, *F*, V, P, E} | StageTick­Reduction |
|---|---|---|---|---|---|---|
| `ringlight` | 1 | $120 | **0** | {0, *0*, **+1**, 0, 0} | {0, *0*, **+0.5**, 0, 0} | 0 |
| `ringlight` | 2 | $480 | **+1** | {0, *0*, **+1**, 0, 0} | {0, *0*, **+1.1**, 0, 0} | 0 |
| `mic` | 1 | $150 | **+1** | {0, *0*, 0, **+1**, 0} | {0, *0*, 0, **+0.3**, 0} | 0 |
| `mic` | 2 | $600 | **+2** | {0, *0*, 0, **+2**, 0} | {0, *0*, 0, **+0.9**, 0} | 0 |
| `phone` | 1 | $180 | **+1** | {0, *0*, **+1**, 0, 0} | {0, *0*, **+0.3**, 0, 0} | 0 |
| `phone` | 2 | $720 | **+2** | {0, *0*, **+1**, 0, 0} | {0, *0*, **+0.9**, **+0.3**, 0} | 0 |
| `pc` | 1 | $210 | **+1** | {0, *0*, 0, 0, 0} | {0, *0*, 0, 0, 0} | **1** |
| `pc` | 2 | $840 | **+2** | {**+2**, *0*, 0, 0, 0} | {**+0.7**, *0*, 0, 0, 0} | **2** |

Engagement is **never** touched by gear (Spec D §2: "no gear") — it is the category that only knowing your audience buys. Freshness is never touched, and §5 makes that **structurally impossible** rather than merely validated.

**Stacking rule — identical to the shipped aggregator, no new semantics:** highest owned tier per line only (tiers replace); cross-line effects **sum** for `BonusPoints`, `CategoryCapBonus` and `CategoryBaselineBonus`; `StageTickReduction` takes the **maximum, never the sum** (stated now so a future second speed item cannot compound into a free session), then clamps to `CreationConfig.MaxStageTickReduction = 2`. Unresolvable ids skipped silently (S9).

**Line character, in one line each (shop copy input):** ring light = *headroom + polish on Visuals*; mic = *the same for Production, plus effort*; phone = *a bit of everything visual, and effort*; PC = *effort and your afternoon back*.

## 3. Stock vs mid vs maxed

| Kit | Bonus­Points | Budget @ mastery 0 / 3 | Caps C / *F* / V / P / E | Σ allocatable caps | Stage ticks | Session cost |
|---|---|---|---|---|---|---|
| **Stock** (none) | 0 | **12** / 15 | 6 / *0* / 6 / 6 / 6 | **24** | {1,1,1} | 3 ticks = 9 h |
| **All T1** (mid) | **+3** | **15** / 18 | 6 / *0* / **8** / **7** / 6 | **27** | {1,1,**0**} | 2 ticks = 6 h |
| **All T2** (maxed) | **+7** | **19** / **22** | **8** / *0* / **8** / **8** / 6 | **30** | {1,**0**,**0**} | 1 tick = 3 h |

`BonusPoints` maxed = ringlight 1 + mic 2 + phone 2 + pc 2 = **7**. Caps maxed: C 6+2 = 8; V 6+1+1 = 8; P 6+2 = 8; E 6.

**Budget-vs-caps coherence (resolves Spec C test C24):** stock **24 ≥ 12** ✓, mid **27 ≥ 18** ✓, **maxed 30 ≥ 22** ✓. *(The placeholder "29 ≥ 21" in Spec C test 24 is superseded: the correct maxed figures are **30 ≥ 22**.)* Progression shape: gear moves you from filling **50 %** of your caps (12/24) to **73 %** (22/30) — you can nearly fill three categories, never all four. The choice survives the full kit.

### 3.1 New validated invariant: `MaxCategoryCap = 8`

`EffortYield` is a 9-entry table (`0..8`), so the 9th point and beyond yield nothing. Any authored cap above 8 is dead data that would lie to the player through the Production screen's cap indicator. `CreationConfig.MaxCategoryCap = 8`; `CapFor(c) = min(MaxCategoryCap, BaseCategoryCap + gear.CategoryCapBonus[c])` for allocatable categories, 0 for Freshness. This is precisely why `ringlight` and `phone` hold their cap bonus flat at **+1** across both tiers — T2 sells baseline and effort, not headroom that cannot exist. **Amend Spec C §4.3's `CapFor` line accordingly** (validated, not just documented).

## 4. F-C9 resolved: Spec C's tests C11 and C12 STAND VERBATIM

Spec C's Creation 3/4 placeholder mid-kit was `BonusPoints +3`, caps `{0,0,+2,+1,0}`, baselines `{0,0,+0.8,+0.3,0}`. The **all-T1 kit** — which is exactly what SPEC-money-gear §3.C's greedy schedule owns at posts 15–20, i.e. precisely "mid-game" — aggregates to:

| | ringlight T1 | mic T1 | phone T1 | pc T1 | **Σ** | placeholder |
|---|---|---|---|---|---|---|
| BonusPoints | 0 | +1 | +1 | +1 | **+3** | +3 ✓ |
| CapBonus V | +1 | 0 | +1 | 0 | **+2** | +2 ✓ |
| CapBonus P | 0 | +1 | 0 | 0 | **+1** | +1 ✓ |
| CapBonus C / *F* / E | 0 | 0 | 0 | 0 | **0** | 0 ✓ |
| Baseline V | +0.5 | 0 | +0.3 | 0 | **+0.8** | +0.8 ✓ |
| Baseline P | 0 | +0.3 | 0 | 0 | **+0.3** | +0.3 ✓ |
| Baseline C / *F* / E | 0 | 0 | 0 | 0 | **0** | 0 ✓ |

**Exact match on all ten values.** The grid was designed backwards from the placeholder on purpose — the preferred F-C9 resolution. **No recomputation is required:** Spec C's Creation 3 (S 24, M 1.352, likes **1102**, `TrendBonusLikes` 342) and Creation 4 (S_raw 18 → S_eff 12, likes **477**) and therefore tests **C11 and C12 stand verbatim**, with the placeholder caveat removed and the kit named: *ring light T1 + mic T1 + phone T1 + PC T1*.

**Cross-check against Spec D's R3 "realistically maxed" ceiling (S 28).** Maxed kit + Expert (tier 3, score bonus 1.2 × weights {1.0,0,0.5,0.5,1.0}), Tutorial format (bias P +0.5, E −0.5), Strong affinity 1150, fresh topic, jitter 0, allocation **P 8, V 6, E 6, C 2 = 22**:

| Cat | pts | yield ×1.15 | bias | gear | mastery | raw | score |
|---|---|---|---|---|---|---|---|
| C | 2 | 3.45 | 0 | 0 | +1.2 | `1.0+3.45+1.2` = **5.65** | **6** |
| V | 6 | 7.59 | 0 | +2.0 | +0.6 | `1.0+7.59+2.6` = **11.19** | **10** (clamp) |
| P | 8 | 8.28 | +0.5 | +1.2 | +0.6 | `1.0+8.28+2.3` = **11.58** | **10** (clamp) |
| E | 6 | 7.59 | −0.5 | 0 | +1.2 | `1.0+7.59+0.7` = **9.29** | **9** |
| F | — | — | — | — | — | — | **10** |

`sumPermille = 125·6 + 250·10 + 175·10 + 300·10 + 150·9 = 750+2500+1750+3000+1350 = 9350` → `S = RoundHalfAway(28.05) = **28**` — **exactly Spec D's R3 S value** *(orchestrator note: Spec D's R3 row used vector (7,10,10,10,9)/9475; this kit produces (6,10,10,10,9)/9350 — both collapse to S 28 and identical likes, so no conflict; each test asserts its own table)*. A *perfectly optimised* maxed Expert (C 5, V 4, P 7, E 6) reaches `(10,10,10,10,9) = 9850 → S = 30, M = 2.0` — the absolute ceiling is reachable, but only with all 8 items ($3 300), Expert tier, Strong affinity and a fresh topic. See FLAG F4.

## 5. GearSO changes and asset migration

```
GearSO gains (all [SerializeField] private):
  [Range(0,3)] int   _bonusPoints
  [Range(0,2)] int   _capBonusCreativity, _capBonusVisuals, _capBonusProduction, _capBonusEngagement
  [Range(0f,2f)] float _baselineCreativity, _baselineVisuals, _baselineProduction, _baselineEngagement
  [Range(0,2)] int   _stageTickReduction
GearSO KEEPS untouched: _axis, _baselineBonus, _varianceDelta   (legacy path — §6)
```
**There is no Freshness field.** `ToCore()` writes literal `0` into index 1 of both arrays. The "gear never touches Freshness" promise stops being a validation rule a designer can argue with and becomes a shape a designer cannot express. This is strictly stronger than SPEC-money-gear §4.2's prose guarantee.

`GearDef` gains the same payload via **appended-optional ctor params** (the `TopicDef` precedent from Spec C §4.2), so every existing `new GearDef(...)` call site and test compiles unchanged. New `GearEffects.AggregateEffort(IReadOnlyList<string> ownedIds, GearCatalog catalog) → EffortModifiers`, a second aggregator beside the existing `Aggregate`, sharing the same highest-tier-per-line pass. `GearService` exposes `public EffortModifiers CurrentEffortModifiers { get; }` (cached, recomputed on ownership change) and appends `EffortModifiersChanged` to its event tail; the pinned success order becomes `CashChanged → GearPurchased → ModifiersChanged → EffortModifiersChanged`.

`GearCatalogSO.OnValidate` additions: `_bonusPoints ∈ [0,3]`; each cap bonus `∈ [0,2]`; each baseline `∈ [0,2]`; `_stageTickReduction ∈ [0,2]`; **and monotonic within a line** — every T2 field `>=` its T1 counterpart (tiers *replace*, so a non-monotonic tier would be a downgrade the player paid for).

**Migration = asset re-authoring only.** Saves store nothing but `ownedGearIds` (verified, §0), so **Spec F adds zero save keys, zero migration clauses, and has zero effect on any existing save**. A player who already owns `ringlight_t1` simply gets the new effect on their next post. Steps: open each of the 8 `Assets/_Game/Data/Gear/*.asset`, fill the new fields per §2, leave `_cost`/`_axis`/`_baselineBonus`/`_varianceDelta` **exactly as they are**, re-run `GearCatalogSO.OnValidate`.

## 6. The legacy path — decision (preserves Spec C test C15)

**Decision: the legacy publish path keeps `GearEffects.Aggregate` → `ScoreModifiers` → the triangular draw, byte-for-byte. The plan path consumes `EffortModifiers` only and never constructs a `ScoreModifiers`. `ScoreAxis`, `ScoreModifiers`, `GearDef._axis/_baselineBonus/_varianceDelta` are all RETAINED.**

Justification: C15 demands the legacy path be bit-identical, and the cheapest guarantee of that is to not touch it. Retiring `ScoreAxis` now would require deleting the very asset fields the legacy path reads, which breaks C15 by construction. This is a **deviation from Spec C's FLAG F-C7** ("Spec F retires `ScoreAxis`"): `ScoreAxis` and `ScoreTriple` are retired **together in Phase 4**, when the legacy `TryPublishPost(topicId)` overload and `ScorePreviewCalculator`'s 5-arg `Peek` are retired — one deletion, one test-churn event, instead of two. Logged as FLAG F3.

Consequence to state in the shop UI: while both paths exist, a post published through the plan path is priced by `EffortModifiers` and one published through the legacy path by `ScoreModifiers` — they never mix, and after Phase 4 only the former exists.

## 7. The PC editing-speed mechanic

`CreationStageTicks {1,1,1}` are **ints**, so the only honest lever is *which stage stops costing a tick*. Reduction is applied **from the last stage backward, and never to Concept**:

```
namespace Game.Core.Creation
public static class CreationTicks {
    public static int[] EffectiveStageTicks(int[] baseTicks, int reduction);   // zeroes from the END; index 0 untouched
    public static int   TotalTicks(int[] baseTicks, int reduction);
}
```
`({1,1,1}, 0) → {1,1,1}` (3) · `(…,1) → {1,1,0}` (2) · `(…,2) → {1,0,0}` (1) · `(…,3) → {1,0,0}` (1, clamped by `MaxStageTickReduction = 2`).

Concept is never free: it is the visible "the day starts moving" beat and a zero-tick session would make content instantaneous. `PacingService.AdvanceStage(int stageIndex, int tickReduction = 0)` gains one appended-optional param; `SimulationFacade.CommitCreationStage()` — already the single choke point (Spec C §7) — is the only caller and sources the reduction from `Gear.CurrentEffortModifiers.StageTickReduction`. Presentation shows `+3h` or `FREE` on the commit button.

### 7.1 Worked day-rhythm example (Spec B §8's Day 0, re-run with PC T2)

Fresh save: wake **tick 2** (D0 06:00), energy 100. Regen 7/tick; post costs 50; burnout window 8 ticks.

| | **Stock ({1,1,1})** | **PC T2 ({1,0,0})** |
|---|---|---|
| Concept commit | → tick 3, 09:00 | → tick 3, 09:00 |
| Production commit | → tick 4, 12:00 | → tick 3 (**0 ticks**) |
| Polish commit | → tick 5, 15:00 | → tick 3 (**0 ticks**) |
| **Publish** | **tick 5 = D0 15:00** | **tick 3 = D0 09:00** |
| Energy after publish | 50 | 50 |
| Energy at next wake (tick 10) | 50 + 5×7 = **85** | 50 + 7×7 = **99** |
| Burnout clears (`+8` ticks) | tick 13 = **D1 15:00** | tick 11 = **D1 09:00** |
| Energy when burnout clears | 50 + 8×7 = 106 → cap **100** | 50 + 8×7 = 106 → cap **100** |
| Ticks of like-accrual by D1 06:00 | 5 | **7** |

**PC buys time-of-day, not throughput — and this is the load-bearing claim.** Posts per day are bounded by the **8-tick burnout window** (= exactly one game day) and by **energy** (56 regen/day vs 50/post), neither of which the PC touches. The fast player publishes at 09:00 instead of 15:00, banks 14 more energy by morning, and accrues 2 extra ticks of likes per post before bed. Total likes per post are **identical** (the 14-day curve is shifted, not scaled), so **the PC adds no income inflation** on top of Spec E's hype correction — it is a genuine quality-of-life purchase with a score kicker at T2. Pinned by test F10.

## 8. Interaction with mastery (Spec E)

The two systems compose additively and never on the same axis: gear buys **points, caps and baselines**; mastery buys **points, a score bonus weighted per category, and hype chance**. Maxed everything (all 8 items + Expert): budget `12 + 7 + 3 = **22**`, caps `8 / 0 / 8 / 8 / 6` (Σ **30**), baselines `C +0.7, V +2.0, P +1.2` plus mastery `C +1.2, V +0.6, P +0.6, E +1.2`, session cost **1 tick**, hype chance up to **324‰**. Worked out fully in §4's ceiling check: **S 28** on a sane allocation, **S 30** on a perfect one.

## 9. Test cases (EditMode — 14 new)

1. `GearEffort_PerItemExactRows` — all 8 items' `BonusPoints`, 5-entry cap array, 5-entry baseline array, `StageTickReduction` exactly per §2; **every item's index-`Freshness` entry is 0 in both arrays**.
2. `GearEffort_MidKitMatchesSpecCPlaceholder` — `{ringlight_t1, mic_t1, phone_t1, pc_t1}` → `BonusPoints 3`, caps `{0,0,2,1,0}`, baselines `{0,0,0.8,0.3,0}` (exact doubles), reduction **1**. *The F-C9 pin — never delete.*
3. `GearEffort_MaxedKitExact` — all four T2 → `BonusPoints 7`, caps `{2,0,2,2,0}`, baselines `{0.7,0,2.0,1.2,0}`, reduction **2**.
4. `GearEffort_TiersReplaceWithinLine_StackAcrossLines` — owning `ringlight_t1` **and** `ringlight_t2` yields T2's values only (baseline V **+1.1**, not +1.6); `StageTickReduction` from `{pc_t1, pc_t2}` is **2** (max), and a hypothetical two-line reduction is still **max, not sum**.
5. `GearEffort_UnknownIdSkippedSilently` — `["mic_t1","ghost_t9"]` ≡ `["mic_t1"]`, no throw.
6. `CapFor_ClampsAtMaxCategoryCap` — an authored cap bonus of +3 on Visuals still yields `CapFor(V) == 8`; `CapFor(Freshness) == 0` always.
7. `BudgetCapCoherence_AllKits` — the §3 table (24≥12, 27≥18, **30≥22**) **plus an exhaustive sweep of all 81 line/tier combinations × mastery tiers 0–3**: `Σ CapFor(allocatable) >= EffortBudget` in every one. *(Supersedes Spec C test 24's placeholder maxed figure.)*
8. `GearAssets_MatchSpecFGrid` — every `GearSO` asset's 10 new values match §2 and its `_cost`/`_axis`/`_baselineBonus`/`_varianceDelta` are **unchanged** from SPEC-money-gear.
9. `GearAssets_ValidationRules` — cap ∈[0,2], baseline ∈[0,2], points ∈[0,3], reduction ∈[0,2], **T2 ≥ T1 field-by-field** in all four lines.
10. `CreationTicks_EffectiveStages` — `({1,1,1},0)={1,1,1}`; `,1={1,1,0}`; `,2={1,0,0}`; `,3={1,0,0}`; `TotalTicks` = 3/2/1/1; **index 0 is never 0**.
11. `PcSpeed_DayRhythmLedger` — §7.1 replayed: stock publishes at tick **5**, PC T2 at tick **3**; energy at tick 10 = **85** vs **99**; burnout clears at tick **13** vs **11**; **`TotalLikesTarget` is identical between the two runs** at the same seed/postIndex/followers.
12. `LegacyPath_BitIdenticalWithNewGearFields` — a golden seed/state published via `TryPublishPost(topicId)` with the **re-authored** gear assets → `Creativity/Freshness/Visuals/ScoreSum/RngFactor/TotalLikesTarget` bit-identical to the pre-Spec-F values. *(The C15 companion — never delete.)*
13. `GearService_ExposesBothAggregatesAndEventOrder` — after a purchase, `CurrentModifiers` (legacy) and `CurrentEffortModifiers` both refresh; observed event order is exactly `CashChanged, GearPurchased, ModifiersChanged, EffortModifiersChanged`.
14. `Gear_AddsNoSaveKeys` — a round-trip with all 8 items owned produces JSON **string-identical** to the pre-Spec-F expectation except for nothing: `ownedGearIds` is the only gear-related key present.

## 10. Implementation order (each step leaves the project compiling and green)

0. *(prereq)* Spec C steps 1–5 (`EffortModifiers` exists as a placeholder `None`).
1. `EffortModifiers.StageTickReduction` + `CreationConfig.MaxStageTickReduction`/`MaxCategoryCap` + `CapFor` clamp + `CreationTicks` + tests 6, 10. *(pure)*
2. `GearDef` appended-optional payload + `GearEffects.AggregateEffort` + tests 1–5. *(legacy `Aggregate` untouched)*
3. `GearService.CurrentEffortModifiers` + `EffortModifiersChanged` + test 13.
4. `PacingService.AdvanceStage(stageIndex, tickReduction = 0)` + `CommitCreationStage` sourcing the reduction + tests 7, 11.
5. `GearSO` new fields + `GearCatalogSO.OnValidate` + **re-author the 8 assets** + tests 8, 9, 12, 14.
6. Presentation: commit-button cost label (`+3h` / `FREE`), Production-screen cap indicators reflecting `CapFor`, shop copy per §2's line characters.
7. Evidence: a screenshot of the Production screen at stock vs all-T1 (budget 12/24 vs 15/27 with visibly higher V and P caps); a recorded PC-T2 session publishing at 09:00; full XML test run.

## 11. Tuning levers (priority order)

1. **`BonusPoints` per item (Σ 7)** — the master gear knob; every point is worth ~1.15 raw score in a Strong pairing. Σ must stay ≤ `Σ CapFor − BasePoints − 3` (= 15) or §3's coherence invariant breaks.
2. **Baseline bonuses (Σ V 2.0 / P 1.2 / C 0.7)** — how much gear alone lifts a lazy allocation. Raising these past ~2.5 per category starts clipping against the 1..10 clamp and buys nothing.
3. **Cap bonuses** — hard-bounded by `MaxCategoryCap = 8`. The only free room left is **Engagement**.
   ⬆ **AMENDED 2026-08-26 by human ruling at the PLAN-platforms-roster-store Stage 1 gate (F-C1), narrowed.** The reservation now splits in two:
   - **Engagement CAP — partially released.** `mic_t3` (`SPEC-store-v2.md` §4.3) grants `_capBonusEngagement = 2`, taking `CapFor(Engagement)` to **8** for a player who owns it. **This is the only asset permitted to do so.** Rationale: `livestream`'s heaviest weight is Engagement at 300‰, so without it the livestream archetype is the one platform gear structurally cannot serve. `Σ CapFor(allocatable)` therefore rises 30 → **32**, which *relaxes* the §3 coherence invariant (fill at mastery 3 drops 80 % → **75 %**, closer to the shipped 73 %).
   - **Engagement BASELINE — still fully reserved**, on every line and every tier, for the future staff/mastery line. A cap governs how many points a player may *spend* on Engagement, which they still have to earn by allocating; a baseline hands Engagement score out for free. Only the first was released.
   - Pinned by `SPEC-store-v2.md` tests 7 and 9: `CategoryCapBonus == {2,0,2,2,2}` **and** `CategoryBaselineBonus[Engagement] == 0.0` for every kit including the maxed one.
4. **`StageTickReduction` tiers (pc 1 / 2)** — moving T1 to 0 makes the PC a pure score item; moving `MaxStageTickReduction` to 3 would make sessions free. **Do not.**
5. **Prices** — human-approved (`SPEC-money-gear.md` §3). **Do not touch** without a new human gate.

## 12. Out of scope

Prices, ~~tier-3 gear~~, staff, consumables (SPEC-money-gear §11) · gear that touches Freshness (structurally impossible now) · ~~gear that touches Engagement (reserved)~~ · gear affecting cash rate or energy directly · room prop/shop art (Stage-2 item 3) · retiring `ScoreAxis`/`ScoreTriple` (Phase 4) · selling or refunding gear · any save-schema change.

> ⬆ **TWO ENTRIES SUPERSEDED 2026-08-26** by human rulings at the PLAN-platforms-roster-store Stage 1 gate. Struck through rather than deleted, so the change is visible to anyone who remembers the old rule:
> - **"tier-3 gear"** — superseded. Three T3 items ship: `ringlight_t3` $1,440, `mic_t3` $1,800, `phone_t3` $2,160 (`SPEC-store-v2.md` §4). This is the pre-registered fix to `SPEC-money-gear.md` §3.E flag **F1** ("past ~10K followers cash has no sink… a future Tier 3 plan adds sinks"). `pc` deliberately gets no T3 — its only non-baseline lever, `_stageTickReduction`, is already at the hard max of 2.
> - **"gear that touches Engagement (reserved)"** — superseded **for caps only, on one asset only**. See §11 lever 3 above for the exact split. Engagement **baselines** remain out of scope here and everywhere.
>
> Everything else in this list stands unchanged.

---

## FLAGS — Specs E+F shared table, with orchestrator rulings (2026-08-24, unattended run)

| # | Flag | Orchestrator ruling |
|---|---|---|
| E1 | Spec C's facade tail `IMasteryProvider mastery = null` → `MasteryConfig mastery = null` (interface can't be constructed outside the facade) | **ADOPTED** — MUST be in the Phase 2 implementer brief before Spec C step 5. |
| E2 | v5 state key order contested by A/D — Spec E §7.1 is the single authoritative order (2 enumerated test-literal edits) | **ADOPTED**. |
| E3 | masteryXp saves TryGet, not Require | **ADOPTED** — ownedGearIds precedent; absence re-grants nothing. |
| E4 | XP from S_raw, not S_eff | **ACCEPTED** — pinned by test E18. |
| E5 | LikeCurve 6th multiplicand (6-arg overload) | **ACCEPTED** — shipped 3→4→5 pattern; ×1.0 exact. |
| E6 | Trend/hype attributions marginal, not a partition | **ACCEPTED** — copy must never present them as a sum. |
| E7 | Hype adds +11…+32% expected income vs human-approved cash table | **ACCEPTED + re-measure at Phase 5** — §4.2 shows it lands BELOW the approved table through post ~30 (net of Spec B's F5 deficit) and only over-corrects ~7% at full max. Open question for human: is a 2.2× spike on ~9–27% of posts the right lumpiness? |
| E8 | Churn peaks at 22% of one post's follower gain (40 @ 10K) | **ACCEPTED** — Expert-only, zero below 250 followers, bought down by grinding, quartered by Pivot. |
| E9 | Pivot costs no energy/ticks (cooldown is the cost) | **ACCEPTED**. |
| E10 | 3 existing topic assets extended in place; Spec C affinity rows ratified verbatim | **ACCEPTED**. |
| E11 | freshnessResistance stays 1.0 on all 12 (lever deliberately unused) | **ACCEPTED**. |
| **E12 (orchestrator-added)** | Architect's churn draft applied grace before the cap — made Pivot inert above ~40K followers and contradicted its own worked table | **AMENDED at gate: cap first, grace after** (§5 pseudocode + test E16 pin). Worked table now consistent. |
| F1 | MaxCategoryCap = 8 validated invariant (EffortYield saturates at index 8) | **ADOPTED** — amends Spec C §4.3's CapFor line. |
| F2 | EffortModifiers gains 4th field `StageTickReduction` | **ACCEPTED**. |
| F3 | Deviation from F-C7: ScoreAxis/ScoreModifiers RETAINED; retired together with ScoreTriple in Phase 4 | **ACCEPTED** — one deletion event instead of two; C15 preserved by construction. |
| F4 | Fully-maxed perfect play reaches S 30, past Spec D F-C3's crossover break | **ACCEPTED + re-measure at Phase 5** — asset-only lever pre-documented. |
| F5 | Spec D §2 prose gear attributions corrected (Creativity ← pc only; Production ← mic + phone) | **AMEND PROSE ONLY** — no arithmetic depends on it. |
| F6 | Spec C prose ranges superseded: budget 12…22, caps enforced ≤8, C24 maxed = 30 ≥ 22; C2 rows stand, append (7,3)→22 | **AMENDED** (orchestrator note already in SPEC-content-creation §4.3). |
| F7 | E and F ship together; sequence C → D-remainder → F steps 1–5 → E | **ADOPTED** — Phase 2 build order. |
| F8 | Facade ctor ~18 optional params after E | **ACCEPTED for now** — `SimulationConfigBundle` refactor = strongly recommended follow-up plan (3rd spec to flag it); open question for human. |
