# SPEC-content-scores.md — Score categories (PLAN-content-depth R9, Spec D)

**Status:** ready for implementer. **Owns:** the 5 score categories, per-format reach weights, the weighted ScoreSum, migration of legacy 3-category posts, the `MinEffectiveScoreSum` bump. **Does not own:** how scores are earned (Spec C), mastery (E), gear numbers (F). **Depends on:** Spec A (v5 bump), Spec B (`DayCycleConfig`, burnout). **Read Spec D before Spec C — C consumes D's weighting.**

*(Architect-authored 2026-08-24, orchestrator-saved. Shared C+D flag table with orchestrator rulings at the end of SPEC-content-creation.md.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| `M(S) = QualityFloor + QualityGain·S²` = `0.2 + 0.002·S²` | `Core/LikeCurve.cs:8-11`, `BalanceConfig.cs:44-45` |
| `qB(S) = 0.60 + 0.40·(S/30.0)` | `Core/FollowerConversion.cs:10-13`, `BalanceConfig.cs:52-54` |
| Category scores are clamped **1..10** (not 0..10); `ScoreTriple.Sum ∈ [3,30]` | `ScoreGenerator.cs:62-63`, `ScoreTriple.cs:16` |
| `ComputeFreshness` consumes **zero RNG**, is a pure lookup on `RecentTopicIds` with penalties `[4,3,2,1]` | `ScoreGenerator.cs:72-92`, `BalanceConfig.cs:49` |
| Gear touches only Creativity/Visuals baseline+variance; **never** Freshness; **never** raises the 1..10 clamp | `Gear/GearEffects.cs:27-42`, `SPEC-money-gear.md:245-250` |
| Trend `×1.45` band is bounded below by the Freshness crossover; ride 3 must lose | `SPEC-trends.md:141-151, 191-202` |
| `ContentPiece` stores `creativity/freshness/visuals/scoreSum` with **`RequireInt`** | `Saves/SaveCodec.cs:73-76, 202-205` |
| `LikeCurve.ComputeTotal` floors at 1 like | `LikeCurve.cs:50` |
| `RoundHalfAway(x) = floor(x+0.5)` for x ≥ 0 | `Core/MathUtil.cs:14-19` |

**Contradiction to the brief (reported):** the brief said "scores 0–10-ish". They are hard-clamped **1..10**, so `ScoreSum ∈ [3,30]`, never 0. Every number below uses the real domain.

## 1. Goal

Five numbers instead of three, and each one means something you did. Creativity and Visuals stay what they were; **Production** is "does this look technically made, not thrown together" and is where gear lands; **Engagement** is "does anyone stay past the first two seconds" and is where knowing your topic and picking the right format lands. Freshness stays the tax on repeating yourself. Crucially, a tutorial and a challenge are no longer scored the same: the same five pips convert to reach through *per-format weights*, so choosing the wrong format for your effort is now a real mistake.

## 2. The five categories

| # | Category | Driven by | Downstream |
|---|---|---|---|
| 0 | **Creativity** | effort points; PC/mic gear; mastery ×1.0 | heaviest in Review (275‰) and Story (275‰) |
| 1 | **Freshness** | *nothing the player allocates* — `ScoreGenerator.ComputeFreshness` on `RecentTopicIds`. Zero RNG, zero gear, zero mastery. | **flat 250‰ in every format** (§3.1); the view-side "Overdone" chip at ≤4 (`ScorePreviewScreenView.cs:25`) is unchanged |
| 2 | **Visuals** | effort points; ringlight/phone gear; mastery ×0.5 | heaviest in Challenge (200‰) and Story (200‰) |
| 3 | **Production** *(new)* | effort points; mic/pc gear (technical); format `ProductionBias`; mastery ×0.5 | **dominates Tutorial (300‰)**, strong in Review (250‰) |
| 4 | **Engagement** *(new)* | effort points; format `EngagementBias`; mastery ×1.0 (no gear) | **dominates Challenge (300‰)** and Vlog (275‰) |

`ScoreCategory` enum order is **pinned** (`Creativity, Freshness, Visuals, Production, Engagement` = indices 0–4) — it is the pip-row order, the save key order, and the index into every length-5 array in Specs C–F. Never reorder.

## 3. Weighting: 5 categories → the unchanged `S ∈ [3,30]` domain

**The whole design decision.** `M(S)` and `qB(S)` are **not touched**. Instead the five categories collapse into the *same* 3..30 score sum the like curve already consumes, via a weighted average scaled by 3:

```
sumPermille = Σ over 5 categories of  weight_i · score_i        // int, 1000..10000
S           = clamp(RoundHalfAway(3.0 * sumPermille / 1000.0), 3, 30)
```

Multiply-then-divide (`3.0 * sumPermille` ≤ 30000 is exact in IEEE-754 double), never accumulate per-category floats — that removes all drift and makes every worked example reproducible by hand.

**Why this and not a 5..50 sum:** rescaling `M` to a 5..50 domain is a pure reparametrisation (`0.2 + 0.00072·S₅²` is identical) that buys nothing and invalidates the trend band, the burnout permille table, the SPEC-money-gear economy table, and ~40 tuning constants baked into 404 green tests. Keeping `S ∈ [3,30]` means **`LikeCurve`, `FollowerConversion`, `PostSimulator`, `EconomyMath`, the `scoreSum` save key and every existing test are literally unchanged**; only the *derivation* of `scoreSum` moves. Max sum is still 30, `M`max still 2.0.

Consequence, worth stating for the player-facing copy: any **uniform** score vector maps to exactly 3× its value regardless of format (all-9 → 27, all-10 → 30, all-1 → 3). Format weights redistribute, they never inflate.

### 3.1 Freshness weight is a locked constant, not designer data

`ScoringConfig.FreshnessWeightPermille = 250` in **every** format. `FormatSO` authors only four weights (C, V, P, E) that must sum to `1000 − 250 = 750`.

**Why it must be locked** (the arithmetic that protects SPEC-trends). With Freshness at weight β, three consecutive rides of the same trending topic give `F = 10 → 6 → 3` (penalties `[4,3,2,1]`), so `ΔS(ride1→ride3) = 3·β·7 = 21β`. The SPEC-trends invariant is `M(S₁)/M(S₃) > 1.45`. Substituting `M(S)=0.2+0.002S²` and `d = 21β`:

```
−0.0009·S₃² + 0.004·S₃·d + 0.002·d² > 0.09
```

At the old β = 1/3 (d = 7) this holds for S₃ up to **31.4** — i.e. always. At β = 0.10 (a designer-authored "evergreen tutorial") it holds only to S₃ ≈ 6 — **the trend trap disappears and SPEC-trends' locked test 16 fails.** At **β = 0.25 (d = 5.25)** the roots are `S₃ ∈ (1.80, 21.53)`, which covers all realistic play. Letting a designer author this number is letting a designer silently delete a gated mechanic; so they can't.

**Verified at β = 0.25, four categories uniform at q = 8** (format-independent, because the F weight is identical everywhere):

| Ride | F | sumPermille = 750·8 + 250·F | S | M |
|---|---|---|---|---|
| 1 | 10 | 6000 + 2500 = 8500 | `RoundHalfAway(25.5)` = **26** | `0.2+0.002·676` = **1.552** |
| 2 | 6 | 6000 + 1500 = 7500 | `RoundHalfAway(22.5)` = **23** | `0.2+0.002·529` = **1.258** |
| 3 | 3 | 6000 + 750 = 6750 | `RoundHalfAway(20.25)` = **20** | `0.2+0.002·400` = **1.000** |

Ride 2 needs trend `1.552/1.258 = 1.2337` — **1.45 clears, ride 2 is right.** Ride 3 needs `1.552/1.000 = 1.552` — **1.45 fails, ride 3 is wrong.** The SPEC-trends invariant survives.

**Documented softening (FLAG F-C3).** At uniform craft `q = 8.75`: ride 1 `sumPermille = 6562.5+2500 = 9062.5 → S = RoundHalfAway(27.1875) = 27 → M = 1.658`; ride 3 `7312.5 → S = RoundHalfAway(21.9375) = 22 → M = 1.168`; ratio `1.4195 < 1.45` ⇒ ride 3 becomes marginally *right*. Boundary measured: **crossover holds for q ≤ 8.5 (`1.658/1.082 = 1.5324` ✓), breaks at q ≥ 8.75.** That is fully-maxed late game only. Lever if it bites in playtest: `BalanceConfig.asset._freshnessPenaltiesByLag` `[4,3,2,1] → [5,4,2,1]` (asset-only under the F3 policy, zero test churn: `d = 3·0.25·9 = 6.75` restores the hold to S₃ = 30).

### 3.2 The 5 launch formats — full weight table

Authored: 4 weights summing to **750**, each ∈ **[100, 300]**. Freshness is implicit 250.

| Format | Creativity | *Freshness* | Visuals | Production | Engagement | Σ | ProductionBias | EngagementBias |
|---|---|---|---|---|---|---|---|---|
| **Tutorial** | 125 | *250* | 175 | **300** | 150 | 1000 | **+0.5** | −0.5 |
| **Vlog** | 200 | *250* | 175 | 100 | **275** | 1000 | −0.3 | **+0.5** |
| **Challenge** | 150 | *250* | 200 | 100 | **300** | 1000 | −0.5 | **+0.5** |
| **Review** | **275** | *250* | 125 | 250 | 100 | 1000 | +0.3 | −0.5 |
| **Story** | **275** | *250* | 200 | 100 | 175 | 1000 | 0.0 | 0.0 |

Column sums (authored 4): C 1025, V 875, P 850, E 1000 = 3750 = 5×750 ✓. Bias columns each sum to **exactly 0.0** across the roster, so no format is globally strongest — they trade. Only the two *new* categories carry bias; adding bias to Creativity/Visuals over-parametrises a matrix that already differentiates through weights.

`FormatWeights.Balanced = {200,200,200,200,200}` is the fallback for a post with no `formatId` (every legacy post). See §5.

## 4. Formulas — what changes and what does not

| Function | Change |
|---|---|
| `LikeCurve.QualityMultiplier(S, cfg)` | **none** (`0.2 + 0.002·S²`) |
| `LikeCurve.Reach / RngFactor / ComputeTotal / SplitDaily / SplitTicks` | **none** |
| `FollowerConversion.QualityBonus/Rate/ApplyDay` | **none** (`S/30.0` domain preserved) |
| `PostSimulator`, `EconomyMath` | **none** |
| `PublishPostInternal` | one line: `int scoreSum = ScoreWeighting.ScoreSum(scoreSet, weights);` replaces `scores.Sum`, then Spec B's burnout line as before |
| `DayCycleConfig.MinEffectiveScoreSum` | **3 → 5** (§4.1) |

New pure Core type:

```
namespace Game.Core.Scoring

public enum ScoreCategory { Creativity = 0, Freshness = 1, Visuals = 2, Production = 3, Engagement = 4 }

public readonly struct ScoreSet {              // all five clamped 1..10
    public readonly int Creativity, Freshness, Visuals, Production, Engagement;
    public ScoreSet(int c, int f, int v, int p, int e);
    public int this[ScoreCategory cat] { get; }
    public int RawSum { get; }                 // 5..50 — DISPLAY/telemetry only, never fed to LikeCurve
    public static ScoreSet FromLegacy(ScoreTriple t);   // §5 mean-fill
}

public readonly struct FormatWeights {         // length-5 permille, Σ == 1000
    public readonly int[] Permille;
    public static readonly FormatWeights Balanced;      // {200,200,200,200,200}
    public static FormatWeights FromAuthored(int c, int v, int p, int e, ScoringConfig cfg); // inserts F
}

public static class ScoreWeighting {
    public static int WeightedSumPermille(ScoreSet s, FormatWeights w);   // 1000..10000
    public static int ScoreSum(ScoreSet s, FormatWeights w);              // clamp(RoundHalfAway(3.0*sum/1000.0),3,30)
}

public sealed class ScoringConfig {
    public int FreshnessWeightPermille = 250;
    public int WeightScale = 1000;
    public int MinScoreSum = 3, MaxScoreSum = 30;
    public int MinCategoryWeightPermille = 100, MaxCategoryWeightPermille = 300;
    public static ScoringConfig Default();      // frozen fixture (project policy F3)
}
```

`ScoreTriple` is **kept untouched** — 404 tests, `ScorePreviewCalculator`, `CreatingFlowState` and `ScorePreviewScreenView` reference it; the legacy publish path still returns it (FLAG F-C7).

### 4.1 `MinEffectiveScoreSum` 3 → 5

Spec B §6 pre-authorises this (`// Spec D raises this to 5`). Independent justification now that it is being cashed: with allocation-driven scores the player can no longer blame the dice, so the burnout floor should be a mercy, not a humiliation. `M(5) = 0.25` vs `M(3) = 0.218` — the very bottom of the curve gains 14.7 % and the promise "a post always reaches somebody" holds. The clamp only ever binds for `S_raw ≤ 12` at 400‰.

**Authorized amendments to Spec B (exhaustive — any other red test is a spec bug):**
1. `DayCycleConfig.Default().MinEffectiveScoreSum` `3 → 5`; `DayCycleConfig.asset` same.
2. Spec B test 6 `Burnout_ApplyExactValues`: row `(5,650)` expected `3 → **5**`; row `(5,400)` expected `3 → **5**`. All other rows (24,650)=16, (20,650)=13, (12,650)=8, (27,650)=18, (24,400)=10, (20,400)=8 are **unchanged**.
3. Spec B §4 table last row: `S_raw 5, k=1 → S_eff 5, M 0.250, Δ 0 %`; `k=2 → S_eff 5, M 0.250, Δ 0 %`.

## 5. Migration of existing saved posts — provably sum-preserving

**Rule.** A legacy post gets `Production = Engagement = m` where

```
m = RoundHalfAway((creativity + freshness + visuals) / 3.0)      // the post's own mean craft level
```

Semantics: "we don't know how it was produced; assume it matched the piece's overall quality." Arithmetic: **exactly sum-preserving for every one of the 1000 possible legacy triples.**

**Proof.** Let `T = C+F+V ∈ [3,30]` and `m = RoundHalfAway(T/3)`. Then `m = T/3 + ε` with `ε = 0` if `T≡0 (mod 3)`, `ε = −1/3` if `T≡1`, `ε = +1/3` if `T≡2`. Under `Balanced` weights:
```
sumPermille = 200·(C+F+V+m+m) = 200·(T + 2m)
S_new = RoundHalfAway(3.0 · 200·(T+2m) / 1000) = RoundHalfAway(0.6T + 1.2m)
      = RoundHalfAway(0.6T + 0.4T + 1.2ε) = RoundHalfAway(T + 1.2ε)
```
`|1.2ε| ≤ 0.4 < 0.5` ⇒ `S_new = T` **exactly, always.** ∎

Spot checks (test D6 rows): `(9,9,9)` T=27 m=9 → 200·45 = 9000 → `RoundHalfAway(27.0)` = **27** ✓ · `(8,6,7)` T=21 m=7 → 200·35 = 7000 → `RoundHalfAway(21.0)` = **21** ✓ · `(10,1,10)` T=21 m=7 → 7000 → **21** ✓ · `(4,4,5)` T=13 m=4 → 200·21 = 4200 → `RoundHalfAway(12.6)` = **13** ✓ · `(5,5,4)` T=14 m=5 → 200·24 = 4800 → `RoundHalfAway(14.4)` = **14** ✓ · `(2,2,1)` T=5 m=2 → 200·9 = 1800 → `RoundHalfAway(5.4)` = **5** ✓.

**And in-flight posts are bit-identical regardless**, because migration **never recomputes `scoreSum`** — the stored value is carried verbatim, `DailyLikes`/`TickLikes` were baked at publish (`ContentPiece.cs:3-6`), and `FollowerConversion.ApplyDay` reads the same `ScoreSum` it read yesterday. The mean-fill exists so the 5-pip UI has something honest to draw and so *any* future recompute is a no-op.

### 5.1 Save keys (v5, `TryGet`-defaulted — **no v6**, Spec A owns the bump)

`ContentPiece` gains 4 fields → `WritePost` key order, appended after Spec B's `burnoutPermille`, before `daysCompleted`:
```
… "boostBonusPercent", "burnoutPermille", "production", "engagement", "formatId", "polishCardId", "daysCompleted"
```
Read defaults (all `TryGet`, never `Require` — a score is not an entitlement): `production`/`engagement` → `m` computed inline from the already-parsed `creativity/freshness/visuals`; `formatId` → `""`; `polishCardId` → `""`.

`GameState` gains one array (Spec C's card history, listed here because it rides the same key block): `"recentCardIds"` → `[]`, written immediately after Spec A's `lastUsernameChangeTick`.

**Append to `MigrationV4ToV5` (Spec A's file, config-free, belt-and-braces):**
```
foreach (post in root["state"]["posts"].Items) {
    int mean = RoundHalfAway((post["creativity"] + post["freshness"] + post["visuals"]) / 3.0);
    if (!post.TryGet("production",  out _)) post["production"]  = Int(mean);
    if (!post.TryGet("engagement",  out _)) post["engagement"]  = Int(mean);
    if (!post.TryGet("formatId",    out _)) post["formatId"]    = Str("");
    if (!post.TryGet("polishCardId",out _)) post["polishCardId"]= Str("");
}
if (!state.TryGet("recentCardIds", out _)) state["recentCardIds"] = Array();
```
Soft validation **S24**: `production`/`engagement` outside 1..10 → clamp, warn `post-score-repaired`. Unknown `formatId` needs no repair — `FormatCatalog.WeightsFor` falls back to `Balanced` (S9 inert-id semantics).

**Authorized existing-test edits (exhaustive):** `SaveRoundTripTests.Save_ProducesExpectedJsonText` (the 4 post keys + `recentCardIds`, exact adjacency above); `SaveMigrationTests` (add the four post-key assertions + `ScoreSum` unchanged).

## 6. Regression worked examples (arithmetic-exact — these become tests verbatim)

Common: followers 300, `audienceScale` 1.00, `u5 = 0.5 ⇒ X = 1.0`, no trend, no boost, no burnout.
`R = 300·0.40 + 1.0·(40 + 22·√300) = 120 + 40 + 381.05117766515305 = **541.0511776651531**` (identical to Spec B §4, reused deliberately).

| # | Post | Categories | sumPermille | S | M | likes = `RoundHalfAway(M·R)` |
|---|---|---|---|---|---|---|
| **R1** | legacy 9/9/9, migrated | 9,9,9,**9**,**9** (Balanced) | 200·45 = 9000 | **27** | `0.2+0.002·729` = **1.658** | `1.658 × 541.0511776651531 = 897.0628525688239` → **897** |
| **R2** | new, all five at 10 | 10,10,10,10,10 (any weights) | 10000 | **30** | `0.2+0.002·900` = **2.000** | `2.0 × 541.0511776651531 = 1082.1023553303062` → **1082** |
| **R3** | new, realistically maxed (Spec C §7 kit, Tutorial) | 7,10,10,10,9 | `125·7+250·10+175·10+300·10+150·9` = `875+2500+1750+3000+1350` = 9475 | `RoundHalfAway(28.425)` = **28** | `0.2+0.002·784` = **1.768** | `1.768 × 541.0511776651531 = 956.5784821119907` → **957** |
| **R4** | legacy 8/6/7, migrated | 8,6,7,**7**,**7** | 200·35 = 7000 | **21** (== old 21) | **1.082** | `585.4173742336957` → **585** |

**Verdicts the gate should check:** R1 lands on **exactly** its old ScoreSum (27) and therefore its old like output — tolerance **0**, not "within a band". R2 beats R1 by `2.000/1.658 = 1.2063` ⇒ **+20.6 %**. R3, the *achievable* ceiling, beats R1 by `1.768/1.658 = 1.0663` ⇒ **+6.6 %** — so a 9/9/9-equivalent still outperforms almost everything a live player will make, exactly as the plan demands, while the true ceiling is meaningfully higher. Follower side moves identically and gently: `qB(27) = 0.6+0.4·(27/30) = 0.960`, `qB(30) = 1.000` (+4.2 %).

## 7. Presentation implication — 5 pips

`ScorePreviewScreenView` grows from 3 rows to 5, in `ScoreCategory` order: Creativity / **Freshness** / Visuals / Production / Engagement. The "Overdone" chip stays on the Freshness row only, threshold `≤ 4` unchanged (`ScorePreviewScreenView.cs:25`, `TopicOptionVM.cs:27`). The headline number on the card is **S (3–30)**, not the raw pip total — Spec C example 2 shows a post with *more* raw pips scoring 4 points lower, and the UI must not teach the wrong lesson. Implementer must verify the sheet does not overflow at 20:9 portrait; if it does, shrink the row-height token rather than dropping a row (FLAG F-C11).

## 8. Test cases (EditMode — 16 new)

1. `ScoreCategory_OrderIsPinned` — enum values 0..4 in the §2 order.
2. `FormatWeights_AssetsAreValid` — every `FormatSO`: 4 authored weights sum to **750**, each ∈ [100,300]; `FromAuthored` inserts F = 250 and the result sums to 1000.
3. `WeightedSumPermille_ExactRows` — 7125, 5600, 7900, 6125 (Spec C creations 1–4), plus Balanced 9000 / 7000.
4. `ScoreSum_ExactRows` — 7125→**21**, 5600→**17**, 7900→**24**, 6125→**18**, 9475→**28**, 10000→**30**, 1000→**3**.
5. `ScoreSum_UniformVectorIsThriceTheValue` — all-9 → 27, all-10 → 30, all-1 → 3, asserted against **all five** format weight sets *and* Balanced.
6. `Migration_MeanFill_SumPreserving_Rows` — the 6 spot rows of §5.
7. `Migration_MeanFill_SumPreserving_Exhaustive` — all 1000 triples `C,F,V ∈ 1..10`: recomputed `S == C+F+V`. **The theorem, brute-forced. Never delete.**
8. `Migration_V4ToV5_PostsGainProductionEngagement` — v4 fixture posts (9,9,9) and (4,4,5) → production == engagement == 9 and 4; `formatId == ""`; `polishCardId == ""`; **`scoreSum` untouched (27, 13)**; `recentCardIds == []`.
9. `Save_V5_PostKeyOrderAndRoundTrip` — exact adjacency of the 4 post keys per §5.1; reload → equal.
10. `LegacyPost_LikeOutputBitIdentical` — v4 save with a mid-flight post, run to completion: `TotalLikesTarget`, `DailyLikes`, `CashEarned`, `FollowersGained` all bit-identical to golden pre-Spec-D values.
11. `Regression_OldNineVsNewMax` — the R1/R2/R3/R4 table: 897 / 1082 / 957 / 585 likes; ratios 1.2063 and 1.0663.
12. `MinEffectiveScoreSum_IsFive` — `Default()` and asset both 5; `ApplyBurnout(5,650,5)==5`, `(5,400,5)==5`, `(12,400,5)==5`, `(18,650,5)==12`, `(24,650,5)==16`.
13. `FreshnessCrossover_HoldsAtQEight` — for all 5 formats with C=V=P=E=8: S = 26/23/20 at F = 10/6/3; `M(26)/M(20) = 1.552 > 1.45`; `M(26)/M(23) = 1.2337 < 1.45`.
14. `FreshnessCrossover_DocumentedSofteningAtMaxedQ` — q = 8.5 → ratio 1.5324 (holds); q = 8.75 → S 27/22, ratio `1.658/1.168 = 1.4195` (breaks). Pins FLAG F-C3 so a tuning change is caught.
15. `Overdone_ThresholdUnchangedOnFiveRowList` — Freshness ≤ 4 flags; it is row index **1** of 5.
16. `DataValidation_ScoringConfigAssetMatchesSpec` — `FreshnessWeightPermille == 250`; the five format weight rows match §3.2 exactly.

## 9. Implementation order

1. `ScoreCategory`, `ScoreSet`, `FormatWeights`, `ScoreWeighting`, `ScoringConfig` + tests 1, 3, 4, 5. *(green, nothing consumes them yet)*
2. `ContentPiece.Production/Engagement/FormatId/PolishCardId` + codec write/`TryGet` read + `MigrationV4ToV5` clauses + `GameState.RecentCardIds` + tests 6, 7, 8, 9, 10 + the 2 authorized existing-test edits.
3. `MinEffectiveScoreSum` 3→5 in `DayCycleConfig.Default()` + asset + the 2 Spec-B test-row amendments + test 12.
4. `FormatSO`/`FormatCatalogSO` + the 5 format assets (§3.2) + `ScoringConfigSO` + asset + tests 2, 16. *(Spec C step 1 depends on this.)*
5. Wire `ScoreWeighting.ScoreSum` into `PublishPostInternal` behind Spec C's plan overload (legacy path untouched) + tests 11, 13, 14.
6. 5-row pip UI + test 15.

## 10. Tuning levers (priority order)

1. **`FreshnessWeightPermille` (250)** — the anti-repeat pressure *and* the trend-crossover guard. **Never lower below 240** (§3.1 arithmetic). Raising to 275 hardens the late-game crossover.
2. **Format weight spread (100–300)** — how much format choice matters. Narrow to 150–250 to soften; widen only with a re-run of §3.1.
3. **`FreshnessPenaltiesByLag` asset `[4,3,2,1] → [5,4,2,1]`** — the F-C3 fix; asset-only, zero test churn.
4. **`MinEffectiveScoreSum` (5)** — burnout mercy floor.
5. **`QualityFloor` / `QualityGain` (0.2 / 0.002)** — **do not touch.** They anchor the trend band, the economy table and the burnout permille table simultaneously.

## 11. Out of scope

Hype (Spec E) · mastery XP/tiers (Spec E) · gear→category mapping numbers (Spec F) · per-category follower conversion · showing weights in-game as numbers (a bar-length hint is enough) · a 6th category (plan guardrail) · any change to `LikeCurve`/`FollowerConversion` signatures.
