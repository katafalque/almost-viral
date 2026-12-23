# SPEC-platform-archetypes.md — Three platforms, one simulation (PLAN-platforms-roster-store, Stage 1 item 1)

**Status:** ready for implementer. **Owns:** `PlatformSO`/`PlatformCatalogSO`, the Core `PlatformDef`/`PlatformCatalog` mirrors, the per-platform audience curve, the per-platform trend config, the per-platform format roster, the 4 new `FormatSO` assets, and the format-duration (stage-tick) mechanic. **Does not own:** characters, the character-select screen, the save migration (all SPEC-character-roster.md), the Store restructure (Stage 3), IAP (Stage 5). **Depends on:** SPEC-first-playable (`LikeCurve`), SPEC-content-creation (`CreationSession`/`FormatDef`), SPEC-content-scores (`ScoreWeighting`), SPEC-content-gear (`CreationTicks`), SPEC-content-pacing (`PacingService`), SPEC-trends, SPEC-economy-costs (`CreationCost`, the $0 floor).

*(Architect-authored 2026-08-26. Orchestrator rulings R1–R6 applied. §7.2 and §9 test 3 carry an orchestrator editorial correction — see the banner in §7.2.)*

## 0. Verified facts this is built on (do not re-derive; every number below traces here)

| Fact | Source |
|---|---|
| Like total = `((((m·r)·x)·T)·B)·H`, rounded half-away, floored at 1 | `Core/LikeCurve.cs:58-63` |
| `m = QualityFloor + QualityGain·S²` = `0.20 + 0.002·S²` | `LikeCurve.QualityMultiplier`, `BalanceConfig.asset` |
| `r = F·0.40 + audienceScale·(40 + 22·√F)` | `LikeCurve.Reach`, `BalanceConfig.asset` |
| `x = 0.85 + 0.30·u5` | `LikeCurve.RngFactor` |
| **The 14-day audience curve is already a parameter**: `LikeCurve.SplitDaily(total, curveWeightsPerMille)` | `Core/LikeCurve.cs:75-78` |
| It has exactly **one** call site in the sim: `SimulationFacade.cs:630`, passing `_cfg.CurveWeightsPerMille` | `Core/SimulationFacade.cs:630` |
| Shipped curve `[210,270,165,110,75,52,36,26,18,13,9,7,5,4]`, sums 1000, length 14 | `Data/BalanceConfig.asset:23` (hex-decoded) |
| Largest-remainder split: floor, then leftover to largest remainders, **ties to lower index** | `Core/LargestRemainder.cs:14-57` |
| Score sum = `clamp(round(3.0·Σ(weight_i·score_i)/1000), 3, 30)`; Freshness weight is locked at 250, the 4 authored weights sum to 750, each in `[100,300]` | `Scoring/ScoreWeighting.cs:23-31`, `Scoring/ScoringConfig.cs:11`, `Data/FormatSO.cs:19-22,66-70` |
| Category score = `round(1.0 + yield(points)·affinity + format.bias + gear.baseline + mastery + (jitter−0.5)·1.0)`, clamped 1..10; `EffortYield = [0,1.6,3.0,4.2,5.2,6.0,6.6,7.0,7.2]` | `Creation/CreationScoring.cs:59-73`, `Creation/CreationConfig.cs:31` |
| Trend is a pure function of `(gameSeed, cycleIndex)` over a **weighted** topic list; `TrendConfig` supplies `RotationPeriodDays`, `OnTrendReachMultiplier`, `DefaultTopicWeight`, `Weights[]` | `Trends/TrendSelector.cs`, `Trends/TrendConfig.cs` |
| Shipped `TrendConfig.asset`: `7 / 1.45 / 1.0 / []` | `Data/TrendConfig.asset:15-18` |
| Stage ticks: `DayCycleConfig.CreationStageTicks = [1,1,1]`; wake tick 2, night tick 7 ⇒ **5 waking ticks/day**; 8 ticks/day, 32 real s/day | `Data/DayCycleConfig.asset`, `Data/BalanceConfig.asset:30-31` |
| `CreationTicks.EffectiveStageTicks(base, reduction)` zeroes stages from the LAST backward, never Concept, clamped to 2 | `Creation/CreationTicks.cs:16-28` |
| Shipped formats: `vlog` C200/V175/P100/E275, bias 0/0/−0.3/+0.5, **$0**; `story` 275/200/100/175, bias 0, $10; `tutorial` 125/175/300/150, bias 0/0/+0.5/−0.5, $18; `review` 275/125/250/100, bias 0/0/+0.3/−0.5, $14; `challenge` 150/200/100/300, bias 0/0/−0.5/+0.5, $5 | `Data/Formats/*.asset` |
| $0 floor is test-pinned (`CreationCost_CheapestTotalIsZero`) **and** `FormatCatalogSO.OnValidate` errors if no format costs 0 | `Tests/EconomyCostsTests.cs:123`, `Data/FormatCatalogSO.cs:38-46` |
| 12 topic ids: `fitness cooking gaming tech study travel music cozy pets comedy art fashion` | `Data/Topics/*.asset` |
| Follower/day: `pending += dayLikes·(0.10·5000/(5000+F))·(0.60+0.40·S/30)`, floor | `Core/FollowerConversion.cs:33-41` |
| Cash/day: `rate = 60000 + floor(90000·F/(F+4000))` micros/like, floor to dollars | `Economy/EconomyMath.cs:14-32` |

## 1. Goal

Three platforms that feel like three different jobs, running on one simulation. Photos burst and are over by the weekend. Videos trickle for two weeks and are still paying you when the photo person has moved on. Streams pay you *today*, enormously, and are worthless by Wednesday — and they eat your whole waking day to make. Nothing about that sentence is a new formula: it is one authored 14-number array per platform, one authored trend config, one format roster, and one integer of stage duration.

## 2. `PlatformSO` (Game.Data) — the complete data model

`[CreateAssetMenu(menuName = "Influence/Platform", fileName = "Platform")]`

| # | Field | Type / range | Consumed by | New **data** or new **behaviour**? |
|---|---|---|---|---|
| 1 | `_id` | string, one of `platform_photo` / `platform_video` / `platform_live` (**R1: frozen, neutral**) | `GameState.PlatformId`, `PlatformCatalog.TryGet` | new data |
| 2 | `_displayName` | string | UI badge/HUD only. **Authored; never a code literal, never a save key, never a test literal** (R1) | new data |
| 3 | `_tagline` | string, TextArea | character-select card subtitle | new data |
| 4 | `_badgeIcon` | Sprite | select-card badge, Concept header | new data |
| 5 | `_accentColor` | Color, default white | badge tint | new data |
| 6 | `_formatIds` | `List<string>`, ≥1 entry, ≥1 of them a `$0` format | Presentation format filter (§4); `PlatformDef.OffersFormat` | new data |
| 7 | `_curveWeightsPerMille` | `int[]`, length **must equal `BalanceConfig.PostLifetimeDays` (14)**, each ≥0, **sum exactly 1000** | `LikeCurve.SplitDaily(total, ‹this›)` — an **existing parameter** | **new field read** |
| 8 | `_trendRotationPeriodDays` | int, `[1,28]` | `TrendConfig.RotationPeriodDays` | new field read |
| 9 | `_onTrendReachMultiplier` | double, `[1.0, 3.0]` | `TrendConfig.OnTrendReachMultiplier` | new field read |
| 10 | `_defaultTopicWeight` | double, `[0.0, 5.0]`, default 1.0 | `TrendConfig.DefaultTopicWeight` | new field read |
| 11 | `_trendWeights` | `List<TrendWeightEntry>` (the shipped `Game.Data.TrendWeightEntry`) | `TrendConfig.Weights` | new field read |
| 12 | `_signatureGearLineIds` | `List<string>` | **Stage 3 only** — the Store's Gear tab orders/highlights these lines. Gear *effects* stay global (§6). | new data |

**Nothing else.** In particular there is **no** reach multiplier, no follower-conversion field, no cash-rate field, no score bonus — adding one of those would be a new multiplicand in `LikeCurve.Reach`/`FollowerConversion`/`EconomyMath`, i.e. a new engine, and is forbidden by R2.

### 2.1 `OnValidate` (PlatformSO)

- `_id` non-empty; `_id` matches `^platform_[a-z]+$`.
- `_curveWeightsPerMille` length == 14 (literal, with a comment naming `BalanceConfigSO._postLifetimeDays` as the authority; a cross-asset check is pinned in tests instead) and sums to exactly 1000; no negative entries.
- `_formatIds` non-empty and contains no duplicates.
- `_trendWeights`: no duplicate topic ids; **at least 3 topics must end up with weight > 0** (`_defaultTopicWeight > 0` satisfies this trivially; if `_defaultTopicWeight == 0`, at least 3 explicit entries must be > 0). Rationale: `TrendSelector.PickForCycle` with total weight 0 degenerates to "return the last id" — legal but degenerate.

### 2.2 `PlatformCatalogSO`

Mirrors `FormatCatalogSO` exactly: `List<PlatformSO> _platforms`, `IReadOnlyList<PlatformSO> Platforms`, `IEnumerable<PlatformDef> ToCore()`, `List<string> AllPlatformIds()`.
`OnValidate`: duplicate ids error; **at least one platform whose `_formatIds` contains a `$0` format** cannot be checked here (formats are ids, not refs) — pinned in `DataValidation` tests instead (§9 test 6).

### 2.3 Core mirrors (`Game.Core`, zero UnityEngine)

```csharp
namespace Game.Core {
  public readonly struct PlatformDef {
      public readonly string Id;
      public readonly int[] CurveWeightsPerMille;          // may be null => caller falls back
      public readonly IReadOnlyList<string> FormatIds;     // never null
      public PlatformDef(string id, int[] curveWeightsPerMille, IReadOnlyList<string> formatIds = null);
      public bool OffersFormat(string formatId);
      public static PlatformDef Fallback { get; }          // ("", null, empty)
  }

  public sealed class PlatformCatalog {
      public PlatformCatalog(IEnumerable<PlatformDef> defs);
      public IReadOnlyList<PlatformDef> All { get; }
      public bool TryGet(string id, out PlatformDef def);
  }
}
```

## 3. Wiring the curve — the ONLY sim change for §2 fields 7–11

`SimulationFacade` gains **one appended-optional ctor parameter**, `PlatformCatalog platforms = null` (the shipped opt-in pattern used by `formats`/`cards`/`mastery`). It resolves once, in the ctor:

```
_platform = (platforms != null && platforms.TryGet(_state.PlatformId, out var p)) ? p : PlatformDef.Fallback;
_curve = (_platform.CurveWeightsPerMille != null &&
          _platform.CurveWeightsPerMille.Length == _cfg.PostLifetimeDays)
       ? _platform.CurveWeightsPerMille
       : _cfg.CurveWeightsPerMille;                       // length guard: never produce a short DailyLikes
```

`SimulationFacade.cs:630` changes from `LikeCurve.SplitDaily(total, _cfg.CurveWeightsPerMille)` to `LikeCurve.SplitDaily(total, _curve)`. **That is the entire audience-curve implementation.** `LikeCurve`, `PostSimulator`, `LargestRemainder`, `FollowerConversion` and `EconomyMath` are not edited.

The length guard is load-bearing: `SaveService.HardValidate` rejects any post whose `DailyLikes.Length < PostLifetimeDays`, so a mis-authored 13-entry curve would brick a save. The guard silently falls back to the balance curve instead (test 5).

Trend config: `GameBootstrap` builds `TrendConfig` from the **resolved platform** rather than from `_trendConfig` (the global asset), via `PlatformSO.ToTrendConfig()`. `TrendService`/`TrendSelector`/`TrendConfig` are not edited — they already take a `TrendConfig` instance. When no platform resolves, the global `TrendConfig.asset` is used exactly as today.

## 4. Format rosters — including the $0 floor on every platform

| Platform | Formats offered (in Concept-screen order) | $0 path |
|---|---|---|
| `platform_photo` | `vlog` ($0) · `story` ($10) · `challenge` ($5) · **`photoset`** ($6, NEW) | `vlog` |
| `platform_video` | `vlog` ($0) · `review` ($14) · `tutorial` ($18) · **`documentary`** ($30, NEW) | `vlog` |
| `platform_live`  | `vlog` ($0) · **`livestream`** ($0, NEW) · **`clip`** ($8, NEW) · `challenge` ($5) | `vlog`, `livestream` |

**`vlog` is offered on all three platforms, deliberately.** It is the shipped anti-softlock floor ($0), it is fiction-true everywhere ("film yourself talking" is a format on every platform in the real world), and keeping it universal means `CreationCost_CheapestTotalIsZero` and `Softlock_FreePathAtZeroCashWithBillOverdue` remain green **without modification** on every platform. Rejected alternative: three separate free formats — three more assets, three more balance surfaces, and a real risk that a platform loses its $0 path in a later edit.

### 4.1 The four new `FormatSO` assets (authored, permille idiom, weights sum 750)

| Field | `photoset` | `documentary` | `livestream` | `clip` |
|---|---|---|---|---|
| `_id` | `photoset` | `documentary` | `livestream` | `clip` |
| `_displayName` | Photo Set | Documentary | Livestream | Clip |
| `_weightCreativity` | 200 | 200 | 175 | 225 |
| `_weightVisuals` | **300** | 200 | 100 | 175 |
| `_weightProduction` | 100 | **250** | 175 | 100 |
| `_weightEngagement` | 150 | 100 | **300** | 250 |
| *(sum)* | 750 ✓ | 750 ✓ | 750 ✓ | 750 ✓ |
| `_biasCreativity` | 0.0 | −0.3 | 0.0 | +0.3 |
| `_biasVisuals` | **+0.6** | +0.3 | −0.4 | 0.0 |
| `_biasProduction` | −0.4 | **+0.6** | −0.2 | −0.4 |
| `_biasEngagement` | −0.2 | −0.6 | **+0.6** | +0.1 |
| *(bias net)* | 0.0 | 0.0 | 0.0 | 0.0 |
| `_baseCostCash` | 6 | 30 | **0** | 8 |
| `_extraStageTicks` (NEW field, §5) | `[0,0,0]` | `[0,1,0]` | **`[0,2,0]`** | `[0,0,0]` |

Every weight is inside the shipped `[100,300]` range; every bias inside `[-1,1]`; bias nets to 0 per format, matching `tutorial`/`challenge` precedent. `documentary` at $30 is the new most-expensive format (previous max `tutorial` $18); with Premium ($80) that is a $110 post — the top of the ladder, and the $0 path is untouched.

### 4.2 Topic affinity for the new formats (`TopicSO._strongFormatIds` / `_weakFormatIds`)

Without this step the four new formats are permanently Neutral (1000‰) on all 12 topics and the "signature format" fantasy never lands. Authored additions only — **no existing entry is removed**:

| Topic | add to `_strongFormatIds` | add to `_weakFormatIds` |
|---|---|---|
| `fashion` | `photoset` | `livestream` |
| `art` | `photoset` | `clip` |
| `travel` | `photoset` | — |
| `tech` | `documentary` | `clip` |
| `study` | `documentary` | `clip` |
| `gaming` | `livestream` | `photoset` |
| `comedy` | `clip` | `documentary` |
| `music` | `livestream` | — |
| `cooking` | — | `livestream` |
| `cozy` | — | `documentary` |
| `pets` | `clip` | `documentary` |
| `fitness` | `livestream` | — |

Constraint enforced by the shipped `TopicSO.OnValidate`: no id in both lists. Design constraint (test 7): every one of the four new format ids appears as Strong on ≥2 topics and Weak on ≥1.

### 4.3 Format filtering

Filtering is **Presentation-only**. `UIRootController.BuildConceptViewModel` (`UIRootController.cs:1149-1163`) additionally skips any `FormatSO` whose `Id` is not in the active platform's `_formatIds`. `CreationSession.TrySetConcept` is **not** changed: an off-roster format id stays accepted-and-inert (the shipped S9 semantics at `CreationSession.cs:122-124`), so no existing test moves and a save containing a legacy off-roster post still loads and replays. Flagged as **F-A1**.

## 5. The Livestream duration mechanic, through the existing tick/stage system

**This is the one new behaviour in this spec, and R2 requires me to justify it explicitly.** In a game whose only time currency is integer ticks, "streaming takes longer" cannot be expressed as a field read of anything that exists — `PacingService.AdvanceStage` charges `_cfg.CreationStageTicks[stageIndex]` and knows nothing about the format. The minimal extension is one authored array on `FormatSO` and one pure composition function:

```csharp
// Game.Core.Creation.CreationTicks — NEW pure static, sits beside EffectiveStageTicks
public static int[] Compose(int[] baseTicks, int[] extraTicks);
// null / shorter extraTicks -> (int[])baseTicks.Clone();
// result[i] = max(0, baseTicks[i] + (i < extraTicks.Length ? extraTicks[i] : 0))

// Game.Core.Creation.FormatDef — appended-optional ctor param (the TopicDef/BaseCostCash precedent)
public FormatDef(string id, FormatWeights weights, double[] categoryBias,
                 long baseCostCash = 0, int[] extraStageTicks = null);
public readonly int[] ExtraStageTicks;   // null => no extra ticks

// Game.Core.PacingService — appended-optional param, default null == today's behaviour byte-for-byte
public int AdvanceStage(int stageIndex, int tickReduction = 0, int[] extraStageTicks = null);
//   int[] composed  = CreationTicks.Compose(_cfg.CreationStageTicks, extraStageTicks);
//   int[] effective = CreationTicks.EffectiveStageTicks(composed, tickReduction);
//   _clock.AdvanceTicks(effective[stageIndex]);
public int CreationTicksTotalFor(int[] extraStageTicks, int reduction);   // UI readout

// Game.Core.Creation.CreationSession — read-through, no logic
public int[] FormatExtraStageTicks => _format.ExtraStageTicks;

// Game.Core.SimulationFacade.CommitCreationStage — the single existing choke point
Pacing?.AdvanceStage(stageIndex,
                     _gearService.CurrentEffortModifiers.StageTickReduction,
                     _creationSession.FormatExtraStageTicks);
```

`Compose(base, null)` returns a clone of `[1,1,1]`, so every one of the 662 shipped tests and every existing `AdvanceStage(i, r)` call site is bit-identical. **No new RNG stream, no new draw, no per-platform branch anywhere.**

What it buys, in shipped units: the waking window is ticks 2..6 = **5 ticks/day** (`WakeTickOfDay 2`, `NightStartTickOfDay 7`).

| Format | composed stage ticks | session total | share of the waking day | ticks left for a hustle |
|---|---|---|---|---|
| `vlog` / `photoset` / `clip` / `challenge` / `story` | `[1,1,1]` | **3** | 60 % | 2 |
| `documentary` | `[1,2,1]` | **4** | 80 % | 1 |
| `livestream` | `[1,3,1]` | **5** | **100 %** | 0 |

A livestream consumes your entire waking day; a photoset leaves room for a side hustle. With a maxed PC (`_stageTickReduction = 2`), `EffectiveStageTicks([1,3,1], 2)` = `[1,0,0]` = **1 tick** — the PC line becomes the streamer's must-buy, which is a good gear story, not a bug. Flagged as **F-A2** for balance review; the whole knob is two integers on one asset.

## 6. Mastery / hype / gear / burnout mapping — what crosses platforms

| System | Scope | Reasoning |
|---|---|---|
| **Topic mastery XP & tiers** | **Global**, unchanged | `MasteryService` keys on `topicId` only. A save has exactly one platform for its whole life (character is locked at new game, R5), so per-platform mastery would be a distinction with no observable difference — and would be a new key in `masteryXp` for zero gameplay. |
| **Hype** | **Global**, unchanged | `HypePermilleFor(scoreSum, onTrend, topicId)`. `onTrend` already varies per platform, because the trend pool and rotation period do — so hype *frequency* differs per platform for free, via data. No code change. |
| **Off-spec churn / pivot** | **Global**, unchanged | Same argument. |
| **Gear effects** | **Global**, unchanged | `GearService` aggregates `OwnedGearIds` against one catalog. **Critical for R3**: a migrating player's owned gear keeps working identically. |
| **Gear storefront** | **Platform-flavoured**, `_signatureGearLineIds`, **Stage 3 consumes it** | The Store may order/highlight per platform; it must never hide a purchasable line, or a migrated player could lose access to an upgrade path they can already afford. |
| **Burnout window / day cycle / bills / hustles** | **Global**, unchanged | `DayCycleConfig` is one asset. Platforms already differ in tick cost via §5, which is the honest lever. |
| **Budget tiers** | **Global**, unchanged | Scrappy/Standard/Premium apply everywhere. |
| **Trends** | **Platform-scoped data** (§2 fields 8–11) | `TrendConfig` is already an injected instance. |
| **Audience curve** | **Platform-scoped data** (§2 field 7) | |
| **Format roster + duration** | **Platform-scoped data** (§2 field 6, §5) | |

### 6.1 Authored trend configs

| | `platform_photo` | `platform_video` | `platform_live` |
|---|---|---|---|
| `_trendRotationPeriodDays` | **7** | 14 | 3 |
| `_onTrendReachMultiplier` | **1.45** | 1.25 | 1.85 |
| `_defaultTopicWeight` | **1.0** | 1.0 | 1.0 |
| `_trendWeights` | **(empty)** | `tech 2.0, study 2.0, art 2.0, music 1.5, fashion 0.5, travel 0.5` | `gaming 3.0, comedy 2.0, music 1.5, cooking 0.5, cozy 0.5, study 0.5` |

**`platform_photo` is byte-identical to the shipped `TrendConfig.asset` (7 / 1.45 / 1.0 / []).** That is not laziness, it is R3: every migrating save becomes `platform_photo`, and the trend sequence is a pure function of `(seed, cycleIndex)` over the weighted list — any change would silently rewrite an existing player's *future* trends. Photo's trend flavour is therefore "the baseline", and the other two are defined against it. Flagged as **F-A3**.

## 7. Worked examples — one full publish per platform, same allocation, same seed

**Shared fixture** (state it exactly in tests; use a synthetic topic so the example is asset-independent): `F = 1000` followers, `TopicDef("t", audienceScale 1.00f, freshnessResistance 1.00f)`, no recent history ⇒ **Freshness = 10**, neutral affinity (1000‰), no gear, mastery tier 0, budget Scrappy, `u5 = 0.5` ⇒ `x = 0.85 + 0.30·0.5 = 1.00`, all four craft jitter `u = 0.5` ⇒ jitter term `(0.5−0.5)·1.0 = 0`, no trend (T=1), no boost (B=1), no hype (H=1), burnout permille 1000.

**Shared allocation — an engagement dump:** `C=1, V=1, P=1, E=6` (12 points, every cap ≤ 6 ✓). `EffortYield[1] = 1.6`, `EffortYield[6] = 6.6`.
Per `CreationScoring.ComputeCategory`: `raw = 1.0 + yield·1.0 + bias + 0 + 0 + 0`, so `raw = 2.6 + bias` for C/V/P and `raw = 7.6 + bias` for E.

**Shared reach:** `r = 1000·0.40 + 1.00·(40 + 22·√1000)` = `400 + 40 + 22·31.6227766016838` = `400 + 40 + 695.701085237` = **1135.701085237**.

### A — `platform_photo` / `photoset`

Bias `0 / +0.6 / −0.4 / −0.2`.
`C = round(2.6) = 3` · `V = round(3.2) = 3` · `P = round(2.2) = 2` · `E = round(7.4) = 7` · `F = 10`.
Weights `C200 F250 V300 P100 E150`: `200·3 + 250·10 + 300·3 + 100·2 + 150·7 = 600+2500+900+200+1050 = 5250`‰.
`S = round(3.0·5250/1000) = round(15.75) = **16**`.
`m = 0.20 + 0.002·256 = **0.712**`. `raw = 0.712 · 1135.701085237 · 1 = 808.6191727` ⇒ **total = 809 likes**.

`SplitDaily(809, [210,270,165,110,75,52,36,26,18,13,9,7,5,4])`: floors `169,218,133,88,60,42,29,21,14,10,7,5,4,3` = 803; leftover 6 to remainders `.99(d4), .89(d1), .675(d5), .663(d12), .562(d9), .517(d10)`:

> **`[170, 218, 133, 89, 61, 42, 29, 21, 15, 11, 7, 6, 4, 3]`** — sums to 809 ✓

Day 1 = 170 (**21.0 %**) · Day 1+2 = 388 (**48.0 %**) · Days 11–14 = 20 (**2.5 %**).
Day-1 ticks (`SplitTicks`, 8 equal 125‰ buckets, 170·0.125 = 21.25 ⇒ floors 21×8 = 168, leftover 2 to ticks 0,1): `[22,22,21,21,21,21,21,21]`.
Day-1 followers: `qb = 0.60+0.40·(16/30) = 0.81333…`, `rate = 0.10·5000/6000 = 0.0833333…`; `170·0.0833333 = 14.1666667`, `·0.8133333 = 11.5222…` ⇒ **+11 followers**, carry 0.5222.
Day-1 cash: rate = `60000 + floor(90000·1000/5000) = 78000`µ; `170·78000 = 13,260,000` ⇒ **$13**, pending 260 000µ.
Session cost: **3 ticks** (of 5 waking).

### B — `platform_video` / `documentary`

Bias `−0.3 / +0.3 / +0.6 / −0.6`.
`C = round(2.3) = 2` · `V = round(2.9) = 3` · `P = round(3.2) = 3` · `E = round(7.0) = 7` · `F = 10`.
Weights `C200 F250 V200 P250 E100`: `400+2500+600+750+700 = 4950`‰. `S = round(14.85) = **15**`.
`m = 0.20 + 0.002·225 = **0.650**`. `raw = 0.650 · 1135.701085237 = 738.2057054` ⇒ **total = 738 likes**.

`SplitDaily(738, [100,120,115,105,95,85,75,68,60,52,45,33,27,20])`: floors `73,88,84,77,70,62,55,50,44,38,33,24,19,14` = 731; leftover 7 to `.926(d13), .87(d3), .80(d1), .76(d14), .73(d6), .56(d2), .49(d4)`:

> **`[74, 89, 85, 78, 70, 63, 55, 50, 44, 38, 33, 24, 20, 15]`** — sums to 738 ✓

Day 1 = 74 (**10.0 %**) · Day 1+2 = 163 (**22.1 %**) · Days 11–14 = 92 (**12.5 %**).
Day-1 ticks: `74·0.125 = 9.25` ⇒ `[10,10,9,9,9,9,9,9]`.
Day-1 followers: `qb = 0.60+0.40·0.5 = 0.80`; `74·0.0833333 = 6.1666667`, `·0.80 = 4.9333` ⇒ **+4 followers**, carry 0.9333.
Day-1 cash: `74·78000 = 5,772,000` ⇒ **$5**, pending 772 000µ.
Session cost: **4 ticks**.

### C — `platform_live` / `livestream`

Bias `0 / −0.4 / −0.2 / +0.6`.
`C = round(2.6) = 3` · `V = round(2.2) = 2` · `P = round(2.4) = 2` · `E = round(8.2) = 8` · `F = 10`.
Weights `C175 F250 V100 P175 E300`: `525+2500+200+350+2400 = 5975`‰. `S = round(17.925) = **18**`.
`m = 0.20 + 0.002·324 = **0.848**`. `raw = 0.848 · 1135.701085237 = 963.0745203` ⇒ **total = 963 likes**.

`SplitDaily(963, [520,210,95,55,35,25,18,13,9,7,5,4,2,2])`: floors `500,202,91,52,33,24,17,12,8,6,4,3,1,1` = 954; leftover 9 to `.965(d4), .926(d13), .926(d14 — tie, lower index first), .852(d12), .815(d11), .760(d1), .741(d10), .705(d5), .667(d9)`:

> **`[501, 202, 91, 53, 34, 24, 17, 12, 9, 7, 5, 4, 2, 2]`** — sums to 963 ✓

Day 1 = 501 (**52.0 %**) · Day 1+2 = 703 (**73.0 %**) · Days 11–14 = 13 (**1.3 %**).
Day-1 ticks: `501·0.125 = 62.625` ⇒ floors 62×8 = 496, leftover 5 to ticks 0–4: `[63,63,63,63,63,62,62,62]`.
Day-1 followers: `qb = 0.60+0.40·0.6 = 0.84`; `501·0.0833333 = 41.75`, `·0.84 = 35.07` ⇒ **+35 followers**, carry 0.07.
Day-1 cash: `501·78000 = 39,078,000` ⇒ **$39**, pending 78 000µ.
Session cost: **5 ticks — the whole waking day**.

### 7.1 The archetypes, side by side

| | photo / `photoset` | video / `documentary` | live / `livestream` |
|---|---|---|---|
| score sum S | 16 | 15 | **18** |
| lifetime likes | 809 | 738 | **963** |
| day 1 | 170 (21.0 %) | 74 (10.0 %) | **501 (52.0 %)** |
| first two days | 388 (48.0 %) | 163 (22.1 %) | **703 (73.0 %)** |
| last four days | 20 (2.5 %) | **92 (12.5 %)** | 13 (1.3 %) |
| day-1 followers | +11 | +4 | **+35** |
| day-1 cash | $13 | $5 | **$39** |
| session tick cost | 3 | 4 | **5 (whole day)** |
| format cost | $6 | $30 | **$0** |

Same allocation, same seed, same six-multiplicand formula, **one** `SplitDaily` call. The stream is free to make, pays you three times as much today, and is dead by Wednesday — and it costs your entire day. The documentary costs $30 and one extra tick, pays almost nothing on launch day, and is still delivering 12.5 % of its audience in week two. The photo set is the middle path with the best cost/effort ratio. That is three jobs.

### 7.2 A second worked pass — a *flat* allocation, to show the archetype is the curve, not a bonus

> ⚠️ **ORCHESTRATOR EDITORIAL CORRECTION (2026-08-26).** As delivered, this section stated a
> lifetime total of **963** for the flat allocation and §9 test 3 pinned that value. That is
> wrong: `S = 20` ⇒ `m = 0.20 + 0.002·400 = **1.000**` ⇒ `raw = 1.000 · 1135.701085237` ⇒
> **1136**, not 963 (963 is the `S = 18` total carried forward from §7C by mistake). The
> section's *conclusion* is unaffected — all three platforms still produce the same `S` and
> therefore the same lifetime total — but the number and the three split arrays were wrong,
> and test 3 would have shipped **red**. All values below are the orchestrator's, recomputed
> from `LikeCurve` + `LargestRemainder` and cross-checked to sum exactly. No design content
> changed. Precedent: the P1b "fixed editorially" ruling.

Same fixture, allocation `C=V=P=E=3` (`EffortYield[3] = 4.2`, `raw = 5.2 + bias`):
`photoset` → `C5 V6 P5 E5 F10` → `6550‰` → `S = round(19.65) = 20`.
`documentary` → `C5 V6 P6 E5 F10` → `6700‰` → `S = round(20.1) = 20`.
`livestream` → `C5 V5 P5 E6 F10` → `6550‰` → `S = round(19.65) = 20`.

**All three produce S = 20**, hence `m = 1.000` and an identical lifetime total of **1136 likes** each. The only thing that differs is *when* those 1136 likes arrive:

| curve | `SplitDaily(1136, curve)` | day 1 |
|---|---|---|
| photo | `[239,307,187,125,85,59,41,29,20,15,10,8,6,5]` | **239** |
| video | `[114,136,131,119,108,97,85,77,68,59,51,37,31,23]` | **114** |
| live | `[591,239,108,62,40,28,20,15,10,8,6,5,2,2]` | **591** |

All three sum to 1136 ✓. These are the third split fixture for tests.

> **Orchestrator note on the claim this section makes.** As delivered the section called this
> "the proof that no platform is stronger than another." That overstates it: it proves the
> three are equal *at this allocation*, and §7's own example shows `S` varying 15–18 across
> platforms at a different one. Platforms genuinely differ, because they offer different
> formats with different weights and biases — and that is fine, because **every platform is
> reachable for free** (R6). The real no-pay-to-win guarantee is the structural one in
> SPEC-character-roster.md §2.1/§4: a character cannot touch the simulation at all, and two
> characters on the same platform provably share the same `PlatformSO` asset. Claim narrowed
> to what the arithmetic actually shows; nothing else changed. Logged for the human as
> **F-A7**.

### 7.3 Trend worked example (same fixture, topic on trend, S=18, m·r·x = 963.0745203)

| platform | T | `round(963.0745203 · T)` |
|---|---|---|
| photo | 1.45 | `1396.4580544` ⇒ **1396** |
| video | 1.25 | `1203.8431504` ⇒ **1204** |
| live | 1.85 | `1781.6878625` ⇒ **1782** |

Being on-trend is worth +433 likes on photo, +241 on video, +819 on live — and live's trend rotates every 3 days while video's rotates every 14. That is "chase the meta" versus "build a library", in two authored numbers.

## 8. "No new engines" audit (R2)

| Existing Core type | Change | Classification |
|---|---|---|
| `LikeCurve` | **none** | — |
| `LargestRemainder` | **none** | — |
| `PostSimulator` | **none** | — |
| `ScoreGenerator`, `CreationScoring`, `ScoreWeighting`, `FormatWeights`, `ScoringConfig`, `CreationConfig` | **none** | — |
| `FollowerConversion`, `EconomyMath`, `EconomyConfig`, `Wallet`, `CreationCost` | **none** | — |
| `GearService`, `GearCatalog`, `GearDef`, `EffortModifiers` | **none** | — |
| `MasteryService`, `MasteryConfig`, `HypeRng`, `BudgetRng`, `CreationRng`, `DeterministicRng` | **none** | — |
| `TrendService`, `TrendSelector`, `TrendConfig` | **none** (a different instance is supplied) | new data |
| `GameState` | `+ string PlatformId` | new data |
| `SimulationFacade` | `+ PlatformCatalog platforms = null` ctor param; resolve `_platform`/`_curve` once; line 630 reads `_curve`; `CommitCreationStage` forwards `FormatExtraStageTicks` | **2 new field reads + 1 new argument pass-through** |
| `FormatDef` | `+ int[] ExtraStageTicks` (appended-optional ctor param) | new data |
| `CreationSession` | `+ int[] FormatExtraStageTicks` read-through property | new data |
| `CreationTicks` | `+ static int[] Compose(base, extra)` | new **pure** helper |
| `PacingService.AdvanceStage` | `+ int[] extraStageTicks = null` param | **the one new behaviour**, justified in §5 |
| **RNG streams** | **zero added, zero draws added, zero reordered** | — |
| **Per-platform `if`/`switch` anywhere in Core** | **zero** | — |

Exactly one new behaviour ships; it is confined to a pure function plus one existing choke point, and defaults to bit-identity.

## 9. Test cases (EditMode — 16 new)

Fixture helper for 1–4: the §7 shared fixture; assert on `piece.TotalLikesTarget` and `piece.DailyLikes`.

1. **`Platform_CurveSplits_PhotoVideoLive`** — `LikeCurve.SplitDaily(963, curve)` for the three authored curves returns exactly `[202,260,159,106,72,50,35,25,17,12,9,7,5,4]`, `[96,116,111,101,92,82,72,65,58,50,43,32,26,19]`, `[501,202,91,53,34,24,17,12,9,7,5,4,2,2]`; each sums to 963. *(video floors 957, leftover 6 to d6,d9,d12,d3,d2,d5.)*
2. **`Platform_PublishUsesPlatformCurve`** — the §7 fixture published on each platform yields totals **809 / 738 / 963** and `DailyLikes` exactly the §7A/§7B/§7C arrays.
3. **`Platform_SameLifetimeTotal_DifferentShape`** — the §7.2 flat allocation yields `ScoreSum == 20` and `TotalLikesTarget == 1136` on **all three** platforms, while `DailyLikes[0]` is **239 / 114 / 591** and the full arrays are exactly the §7.2 table. *(Values corrected by the orchestrator — see the §7.2 banner.)*
4. **`Platform_Day1ConversionAndCash`** — after advancing one game day: followers gained **11 / 4 / 35** and post cash **$13 / $5 / $39**; `PendingCashMicros` **260000 / 772000 / 78000**.
5. **`Platform_MisAuthoredCurveFallsBackToBalance`** — a `PlatformDef` with a 13-entry curve publishes with `DailyLikes.Length == 14` and totals identical to a facade built with `platforms: null`.
6. **`Platform_EveryPlatformHasAFreeFormat`** — loads `PlatformCatalog.asset` + `FormatCatalog.asset` + `BudgetTierCatalog.asset`; for each platform, `min(format.BaseCostCash over _formatIds) + tiers.Free.Cost == 0`. **The per-platform anti-softlock pin, never delete.**
7. **`Platform_NewFormatsHaveAffinity`** — each of `photoset/documentary/livestream/clip` is Strong on ≥2 topics and Weak on ≥1 across `TopicCatalog.asset`.
8. **`Format_NewAssetsValidate`** — each new `FormatSO`'s 4 weights sum to 750, each in `[100,300]`; each bias in `[-1,1]`; `livestream.BaseCostCash == 0`.
9. **`Format_ScoreSumsForEngagementDump`** — the §7 allocation gives `ScoreSum` **16 / 15 / 18** for `photoset` / `documentary` / `livestream`, with category sets `(3,10,3,2,7)` / `(2,10,3,3,7)` / `(3,10,2,2,8)`.
10. **`CreationTicks_Compose`** — `Compose([1,1,1], null) == [1,1,1]`; `Compose([1,1,1], [0,2,0]) == [1,3,1]`; `Compose([1,1,1], [0,1]) == [1,2,1]`; `Compose([1,1,1], [0,-5,0]) == [1,0,1]`.
11. **`Pacing_LivestreamCostsFiveTicks`** — `CreationTicksTotalFor([0,2,0], 0) == 5`; `([0,1,0],0) == 4`; `(null,0) == 3`; and `CreationTicksTotalFor([0,2,0], 2) == 1` (the maxed-PC case: `EffectiveStageTicks([1,3,1],2) == [1,0,0]`).
12. **`Pacing_AdvanceStageDefaultIsUnchanged`** — `AdvanceStage(i, r)` and `AdvanceStage(i, r, null)` advance the identical tick count for `i ∈ {0,1,2}`, `r ∈ {0,1,2}`.
13. **`Platform_TrendMultipliers`** — with the §7 fixture on-trend, totals are **1396 / 1204 / 1782**.
14. **`Platform_PhotoTrendConfigMatchesShippedAsset`** — `Platform_photo.ToTrendConfig()` equals `TrendConfig.asset.ToCore()` field-for-field (rotation 7, multiplier 1.45, default weight 1.0, zero overrides). **R3 pin.**
15. **`Platform_CatalogValidates`** — every `PlatformSO`'s curve has length `BalanceConfig.PostLifetimeDays` and sums to 1000; ids are unique and match `platform_[a-z]+`; every `_formatIds` entry resolves in `FormatCatalog.asset`; every `_signatureGearLineIds` entry resolves in `GearCatalog.asset`; ≥3 topics have trend weight > 0 per platform.
16. **`Platform_NoCoreBranchOnPlatformId`** — reflection/text assertion: no file under `Assets/_Game/Scripts/Core/` other than `SimulationFacade.cs`, `GameState.cs`, `PlatformDef.cs`, `PlatformCatalog.cs`, `Saves/SaveCodec.cs` and `Saves/MigrationV6ToV7.cs` contains the string `PlatformId`, and no Core file contains a string literal `"platform_photo"`/`"platform_video"`/`"platform_live"` except `GameState.DefaultPlatformId`. **The R2 guardrail as a test.**

## 10. Implementation order (each step leaves the project compiling and green)

1. `Game.Core`: `PlatformDef` + `PlatformCatalog`. *(nothing wired; tests 1, 10 authorable)*
2. `Game.Core.Creation.CreationTicks.Compose` + test 10.
3. `Game.Core`: `GameState.PlatformId` (+ `DefaultPlatformId` const) — **field only**; no codec change yet (SPEC-character-roster.md §6 owns the save keys). Field defaults to `DefaultPlatformId` so every existing fixture reports photo.
4. `FormatDef`: appended-optional `int[] extraStageTicks`; `CreationSession.FormatExtraStageTicks`.
5. `PacingService.AdvanceStage(+extraStageTicks)` + `CreationTicksTotalFor`; `SimulationFacade.CommitCreationStage` forwards the session's array. + tests 11, 12.
6. `SimulationFacade`: `PlatformCatalog platforms = null` ctor param, `_platform`/`_curve` resolution with the length guard, line 630 reads `_curve`. + tests 2, 3, 4, 5. **Suite must still be 662 green here** (no platform catalog is wired yet).
7. `Game.Data`: `PlatformSO` (all 12 fields + `OnValidate` + `ToCore()` + `ToTrendConfig()`), `PlatformCatalogSO`.
8. `Game.Data`: `FormatSO._extraStageTicks` (`int[]`, tooltip, `OnValidate`: length 3 or empty, entries in `[0,3]`) threaded into `FormatSO.ToCore`.
9. **Author assets:** `Format_Photoset`, `Format_Documentary`, `Format_Livestream`, `Format_Clip` per §4.1; add all four to `FormatCatalog.asset`. + test 8. *(`CreationCost_CheapestTotalIsZero` must still pass.)*
10. **Author assets:** `Platform_Photo`, `Platform_Video`, `Platform_Live` per §2/§4/§6.1; `PlatformCatalog.asset`. + tests 1, 6, 14, 15.
11. **Author data:** the §4.2 topic affinity additions across the 12 `TopicSO` assets. + test 7.
12. `GameBootstrap`: `[SerializeField] PlatformCatalogSO _platformCatalog`; build `_platformCatalogCore` in `Awake`; pass it into **both** `ContinueGame()` and `StartNewGame()` facade constructions (the documented wiring hazard at `GameBootstrap.cs:213-222`); source `TrendConfig` from the resolved platform, falling back to `_trendConfig.ToCore()`. + test 13.
13. `UIRootController.BuildConceptViewModel`: filter `_bootstrap.FormatCatalogAsset.Formats` by the active platform's `_formatIds`; extend `ConceptFormatVM` with `int TickCost` (from `CreationTicksTotalFor(format.ExtraStageTicks, gear.StageTickReduction)`) and render it on the format chip.
14. `DataValidationTests`: tests 6, 7, 8, 15, 16.
15. `ShopViewModel`/Store: **not this spec** — record `_signatureGearLineIds` as authored-and-unread, consumed by Stage 3. (Authoring happens in step 10; nothing reads it yet, and `Platform_CatalogValidates` still checks the ids resolve.)
16. Full suite green; record the new count in STATUS.md.

**Self-check performed.** I walked §1–§8 prose and confirmed each described behaviour has a numbered step: platform data model → 7, 10; curve → 1, 6, 10; trend flavour → 7, 10, 12; format rosters → 9, 10, 13; new format assets → 9; topic affinity → 11; the $0 floor per platform → 9 + test 6; duration mechanic → 2, 4, 5, 8, 9; the format-chip tick readout → 13; format filtering → 13; the length-guard fallback → 6; mastery/hype/gear "unchanged" → no step needed by construction, pinned by test 16; signature gear lines → 10 (authoring) with consumption deferred and explicitly recorded in 15; migration → deferred to Spec B §6 by design and named in step 3.

## 11. FLAGS

1. **F-A1 — off-roster formats stay inert, not blocked.** `CreationSession.TrySetConcept` is unchanged, so a hand-built plan can publish a format the platform doesn't offer. Blocking it would add a Core branch on platform (R2 violation) and would break the S9 inert-id house rule. The UI never offers one.
2. **F-A2 — `livestream` costs 100 % of the waking day.** Deliberate, and the trade is quantified (§5, §7.1), but it is the single most reversible number in this spec (one integer). A maxed PC reduces it to 1 tick, which is a very large gear swing — worth a human look after first play.
3. **F-A3 — `platform_photo`'s trend config is frozen at the shipped values** to protect migrating saves' future trends (§6.1). Photo therefore has no *authored* trend identity. If the human wants one, it must land in the same breath as a decision to accept that existing saves' upcoming trends change.
4. **F-A4 — `vlog` on all three platforms.** Defended in §4. If it reads as lazy, the fix is three bespoke $0 formats and a corresponding change to the `CheapestTotal` fixtures.
5. **F-A5 — `documentary` at $30** is a 67 % jump over the previous ceiling. Chosen so video has a real "you must save up" format; unverified against the live bill/hustle economy in long play.
6. **F-A6 — one save = one platform** is assumed throughout (character locked at new game, R5). Nothing in this spec supports switching platform mid-save, and posts deliberately do **not** store a platform id (their `DailyLikes` are baked at publish, so history replays correctly regardless). If multi-platform-per-save ever ships, a `platformId` key on `posts[]` is the first thing needed.
7. **F-A7 (orchestrator) — platforms are not balanced against each other, and do not need to be.** §7 shows the same allocation yielding `S` 16 / 15 / 18 across the three. That is a design outcome, not a defect: the no-pay-to-win guarantee is structural (a character cannot reach the sim; same-platform characters share one `PlatformSO`), and every platform is free to reach (R6). Worth a human eye anyway — if one platform turns out to dominate in long play, the fix is authored weights, not architecture.

## 12. Out of scope

Platform display names (human gate, `PLATFORM-NAMES-v1.md`) · the Store restructure and per-platform gear lines (Stage 3) · character art (Stage 2/3) · IAP (Stage 5) · platform switching · multi-platform saves · per-platform milestones, events, or opportunity cards · per-platform bills/hustles.
