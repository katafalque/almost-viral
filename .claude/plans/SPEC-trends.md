<!-- Spec authored by unity-game-architect 2026-08-23; orchestrator-saved verbatim. Orchestrator ruling on §13 F1: picker + preview chip only (as recommended); Home banner logged as open question for the stage gate. -->


# SPEC: Trends — Stage 3 item 1

*Architect spec for `PLAN-mechanics-campaign.md` Stage 3 item 1. Authored against the real code as of 2026-08-23 (210 EditMode tests green, save schema v2 shipped, `SPEC-money-gear.md` binding). Feeds Stage 3 item 2 (implementer) and one sprite-artist asset.*

---

## 0. Verified facts from the code (everything below is built on these, not on guesses)

| Fact | Source | Consequence |
|---|---|---|
| `M(S) = 0.20 + 0.002·S²`; `R(F,a) = 0.40F + a(40 + 22√F)`; `X = 0.85 + 0.30·u5`; `T = max(1, RoundHalfAway(M·R·X))` | `Core/LikeCurve.cs`, `Core/BalanceConfig.Default()` | The trend factor has exactly one clean insertion point: a 4th multiplicand in `ComputeTotal` |
| `R(100,1.0)=300`, `R(1000,1.0)=1135.7010852`, `R(10000,1.0)=6240` | asserted in `Tests/LikeCurveTests.cs` | §4's worked examples use these exact numbers |
| `Freshness = clamp(10 − round(Σ penalty[lag]·topic.FreshnessResistance), 1, 10)`, penalties `[4,3,2,1]` by position in `RecentTopicIds` (most-recent-first, capped 8); **consumes zero RNG** | `Core/ScoreGenerator.ComputeFreshness` | Trends never enter the score pipeline. Freshness is untouched by this spec (§3) |
| `PublishPost` RNG draw order is `u1,u2→Creativity; u3,u4→Visuals; u5→X`. Post seed = `(ulong)Seed*0x9E3779B97F4A7C15 + (ulong)(postIndex+1)*0xD1B54A32D192ED03` | `Core/SimulationFacade.cs:92-98` | **Trend selection must not touch this stream.** §1.4 uses a disjoint derivation |
| `SPEC-money-gear.md` §4.2 explicitly refused to let gear touch Freshness *"because Stage 3 is built on the tension of riding the same trend tanking Freshness"* | `SPEC-money-gear.md` §4.2 | That promise is kept here verbatim: zero special-casing (§3) |
| `GameClock.CurrentDay = TotalTicks / TicksPerGameDay`; `DayAdvanced(CurrentDay)` fires on every `TotalTicks % TicksPerGameDay == 0`; `RestoreTo` fires **no** events; `MaxTicksPerAdvance = 64` | `Core/GameClock.cs` | Rotation rides `DayAdvanced`; a restored clock needs a ctor-time derivation |
| `ContentPiece.DailyLikes`/`TickLikes` are computed once at publish and never touched again | `Core/PostSimulator.cs` header, `SimulationFacade.PublishPost` | Mid-flight re-evaluation of a trend is architecturally impossible without breaking the largest-remainder invariant → §1.6 |
| `SaveCodec.ReadPost` uses `TryGet`-with-default for `pendingFollowerFraction`, `cashEarned`, `pendingCashMicros`; but `Require*` for `cash` — that `Require` is what forced v1→v2 | `Core/Saves/SaveCodec.cs:172-175`, `:109` | Additive post-level fields need **no** migration → §6.3 keeps v2 |
| `JsonValue.Bool` / `AsBool()` exist and `JsonWriter` emits `true`/`false`; no bool is used in the save file yet | `Core/Saves/Json/JsonValue.cs:75,216`, `JsonWriter.cs:29` | `wasOnTrend` can be a real bool, not an int-flag |
| `ScorePreviewCalculator.Peek` returns a `ScoreTriple` **only** — no like total, no reach | `Presentation/Simulation/ScorePreviewCalculator.cs` | Peek parity is *free* if the trend lands on reach, not on score (§5.2) |
| Only 3 topics exist: `gaming` (audienceScale 1.10), `cooking` (1.00), `fitness` (0.95); all `freshnessResistance = 1.00` | `Data/Topics/*.asset` | §1.7 reasons about n=0,1,2,3,N |
| UI icon convention: 16×16 native PNG in `Art/UIPixel/`, referenced from USS via `url(...)`, rendered at 80×80 by `.icon-16` (×5, room density) | `UI/Theme.uss:410`, `UI/TopicSelectScreen.uss:33-39` | §7's asset contract |
| `.chip-muted` is a 9-sliced `ui_chip_overdone.png` (48×16, 5/5/5/5) with a live text label | `UI/Theme.uss:474-499` | The trend badge reuses it tinted — only **one** new asset (§7) |

---

## 1. Trend cycle mechanics

### 1.1 Goal

Exactly one topic is "trending" at any moment. It rotates on a fixed in-game schedule, is visible **before** the player commits to a topic, and multiplies that post's reach. Riding the trend is strong; riding it three times in a row is a mistake, because Freshness is untouched and punishes repetition exactly as it does today. The whole feature is a timing decision layered on top of an anti-repetition decision.

### 1.2 Rotation period — decision: **N = 7 game days**

`TrendConfig.RotationPeriodDays = 7` → 35 real seconds at the shipped 5 s/game-day.

Justification:
1. **Exactly half a post lifetime (14 days).** Every published post's payout window therefore spans one or two rotations — a player watching a post finish *always* sees the trend change at least once. The world reads as alive without any extra UI.
2. **2–3 create cycles per window.** The create flow is 2.5 s of `CreatingFlowState` plus taps ≈ 6–10 s. 35 s affords 2–3 posts, which is precisely the range where the ride-2 / ride-3 decision (§3) is live every single window. At N=3 (15 s) the badge would flicker inside a single create flow; at N=14 (70 s) a specific topic's expected wait to trend again is ~140 s of staring.
3. **Rides the existing day boundary.** `GameClock.DayAdvanced` already exists, is tested, and is the same boundary cash and followers use. No new tick machinery.
4. **Freshness recovery aligns.** Riding a trend for a whole window (3 posts) drives Freshness 10 → 6 → 3 — a legible, self-limiting arc that resolves inside one window.

### 1.3 Selection: weighted-random, no immediate repeat

Weights live in `TrendConfigSO` as an **override list keyed by topic id**; any topic not listed uses `DefaultTopicWeight = 1.0`. Shipped default: the override list is **empty** — all three topics uniform.

Why the weights live on `TrendConfigSO` and not on `TopicSO`: a new topic then participates in trends at uniform weight with **zero edits anywhere** (drag into `TopicCatalogSO`, done), `TopicSO`/`TopicDef`/`ScoreGenerator` stay untouched, and all trend tuning sits in one designer asset.

Exact algorithm (write the tests against this pseudocode, it is binding):

```
PickForCycle(gameSeed, cycleIndex, topicIds, cfg, excludeTopicId):
    candidates = [id for id in topicIds if id != excludeTopicId]   // catalog order preserved
    if candidates.Count == 0: candidates = topicIds                // n==1 degenerate (§1.7)
    if candidates.Count == 0: return null                          // n==0
    totalWeight = Σ WeightOf(id)                                   // override, else DefaultTopicWeight
    rng = new DeterministicRng(CycleSeed(gameSeed, cycleIndex))
    u   = rng.NextDouble()                                         // EXACTLY ONE draw, ever
    target = u * totalWeight
    acc = 0
    for id in candidates:
        acc += WeightOf(id)
        if target < acc: return id
    return candidates[^1]                                          // float guard; unreachable for u < 1
```

`WeightOf` must be `> 0`; `TrendConfigSO.OnValidate` errors on `weight <= 0` (a zero-weight topic would be silently unpickable and could make the no-repeat rule unsatisfiable in a 2-topic catalog — designers who want a never-trending topic get an explicit flag in a future stage; flagged F3).

### 1.4 Determinism — the trend sequence is a pure function of (seed, cycleIndex), and consumes **no** post RNG

```
CycleSeed(gameSeed, cycleIndex) =
      (ulong)gameSeed   * 0xA24BAED4963EE407UL
    + (ulong)(cycleIndex + 1) * 0x9FB21C651E98DF25UL
```

* **Both multipliers are deliberately different** from `PublishPost`'s `0x9E3779B97F4A7C15` / `0xD1B54A32D192ED03`, so a cycle stream can never alias a post stream.
* `+1` on `cycleIndex` mirrors the post-seed formula so cycle 0 is not degenerate.
* Each cycle gets its **own** `DeterministicRng` value-struct and makes exactly **one** `NextDouble()`. Walking cycles 0..k therefore uses k+1 *independent* streams, not one long stream — which makes `PickForCycle` unit-testable in isolation, and makes the walk order-independent except through the `exclude` chain.
* **RNG-stream safety (non-negotiable, mirrors `SPEC-money-gear.md` §4.4):** `PublishPost` still draws exactly u1..u5 in exactly the same order. Trend evaluation consumes nothing from it. Consequence: **for any saved seed, Creativity / Freshness / Visuals / RngFactor are bit-identical to the pre-trend build, and an off-trend post's `TotalLikesTarget` is bit-identical too.** Only on-trend posts differ. Test 8 guards this.

`(ulong)gameSeed` on a negative `int` sign-extends; that is exactly what the existing post-seed formula does. Consistent, no change.

### 1.5 Cycle index, first trend, and save/load — decision: **derive, persist nothing**

```
CycleIndex           = clock.CurrentDay / cfg.RotationPeriodDays      // integer division
DaysRemainingInCycle = cfg.RotationPeriodDays - (clock.CurrentDay % cfg.RotationPeriodDays)
```
Days 0–6 → cycle 0; 7–13 → cycle 1; 14–20 → cycle 2. **A trend exists at day 0**, before any post is published — there is no "no trend yet" state to design around.

**`GameState` gains zero fields for the trend cycle.** The current trend is `TrendForCycle(state.Seed, CycleIndex, topicIds, cfg)`, and `Seed` + `ClockTotalTicks` are both already saved.

Justification:
1. It matches the established house rule. `SPEC-save-load.md` §4.5 item 15: *"Any RNG state — none exists by design."* Item 3 does the same for `TickLikes` (derived, not saved). Derived-from-seed is the pattern here, not an exception to it.
2. **Zero save-schema impact for the cycle**, which protects the version number for Stage 4 (§6.3).
3. **It cannot desync from the clock**, because it *is* a function of the clock. Stage 4's offline catch-up gets correct trends for free with zero extra work — whatever the clock ends up at, the trend follows.
4. The cost — that reordering/renaming `TopicCatalogSO` changes the trend *sequence* for a given seed — is bounded to the **current and future** trend only, because every post locks its own result at publish (§1.6). Nothing historical is re-derived, so nothing historical can be corrupted by a catalog edit. This is the same class of consequence as adding a topic, which the campaign already accepts.
5. **Documented determinism dependency (must go in the `TrendService` XML doc):** the trend sequence depends on `TopicCatalogSO` list **order**, not just membership. Reordering the catalog is a design change, not a refactor.

The ctor-time derivation walks cycles `0..CycleIndex` (one splitmix draw each) to honour the no-repeat chain. At 35 s/cycle, ten hours of play is ~1,030 cycles — a sub-millisecond one-time walk. Rotations after that are O(1) incremental. No cap needed; note the O(cycles) ctor cost in the doc comment.

### 1.6 Mid-flight posts across a rotation — decision: **evaluated at PUBLISH, locked into the post**

1. **Architectural:** `DailyLikes`/`TickLikes` are largest-remainder splits of `TotalLikesTarget`, computed once at publish. Re-evaluating a multiplier on day 5 would require re-splitting mid-flight, breaking `sum(DailyLikes) == TotalLikesTarget`, the `PendingCashMicros` carry proof (`SPEC-money-gear.md` §2.4 W2), and the follower carry.
2. **Legibility:** the score preview and the picker badge both promise a bonus *before* the tap. A bonus that evaporates on day 3 makes both screens liars.
3. **Design:** "post it while it's hot" is the whole decision. A post that keeps earning after the trend passes is the reward for timing it right, and it removes any incentive to babysit the app.

### 1.7 Topic-count edge cases (n = 0, 1, 2, 3, N)

| n | Behaviour | Rule that produces it |
|---|---|---|
| **0** | `CurrentTopicId == null`; `MultiplierFor(anything) == 1.0`; `TrendChanged` never fires; nothing throws | `candidates.Count == 0 → return null` |
| **1** | That topic is permanently trending; `TrendChanged` never fires (value never changes) | **"When the exclusion would eliminate every candidate, the exclusion is dropped."** No-immediate-repeat is unsatisfiable at n=1, so it yields |
| **2** | Strict alternation, forever, deterministic — weights are irrelevant | Exclusion removes exactly 1 of 2 candidates |
| **3** (today) | Each rotation picks between the 2 non-current topics, weighted (50/50 by default) | — |
| **N ≥ 2** | Exclusion removes at most 1 candidate, so ≥ 1 always remains; the degenerate branch is never taken | — |

The n=1 rule is one line and generalises; there is no special-casing anywhere else.

---

## 2. The on-trend multiplier

### 2.1 Where it enters — decision: a 4th multiplicand on the like total, `T_total = max(1, round(M · R · X · Trend))`

* `LikeCurve.ComputeTotal(double qualityMultiplier, double reach, double rngFactor)` **stays and is untouched**; it forwards to a new 4-arg overload with `trendMultiplier: 1.0`.
* New: `LikeCurve.ComputeTotal(double qualityMultiplier, double reach, double rngFactor, double trendMultiplier)`, computing `raw = qualityMultiplier * reach * rngFactor * trendMultiplier` (left-to-right, i.e. `((m*r)*x)*T`).
* Multiplying by `1.0` is exact in IEEE-754, so `ComputeTotal(m,r,x,1.0)` is **bit-identical** to `ComputeTotal(m,r,x)`. Test 9 pins this.

Why reach and not quality or Freshness:
* `M(S)` is the unbounded quadratic. Anything that inflates `S` rescales the entire curve and invalidates the tuning the 210 green tests encode — the same argument that stopped gear from raising the score cap (`SPEC-money-gear.md` §4.2).
* Semantically: quality is craft, reach is distribution. A trend is an algorithm boost — it is distribution, exactly.
* Peek parity becomes free (§5.2): the trend never enters the score pipeline, so `ScorePreviewCalculator.Peek` needs **no change at all**.

**Whole reach, not just the discovery term.** Considered and rejected: scaling only `a(40 + 22√F)` (the "new eyeballs" term). At F=100 discovery is 260 of 300 reach; at F=10,000 it is 2,240 of 6,240. A discovery-only bonus would be worth +26.7 % of a post at F=100 but only +10.8 % at F=10,000 — trends would quietly become irrelevant as the player grows, killing a mechanic that has to matter for the whole game. Scaling the whole reach keeps the bonus a constant **+45 %** at every audience size.

### 2.2 Magnitude — decision: `OnTrendReachMultiplier = 1.45`

**The tuning band is not arbitrary — it is bounded on both sides by the Freshness crossover (§3.3):**

| Multiplier | Consequence |
|---|---|
| `≤ 1.377` | The 2nd consecutive ride loses to a fresh off-trend topic → mechanic collapses to "post the trend once, then rotate." No tension. |
| **`1.38 – 1.79`** | **Ride exactly twice is optimal; the 3rd ride is a mistake.** The designed shape. |
| `≥ 1.797` | The 3rd consecutive ride still wins → Freshness becomes decorative. The stage's stated premise is destroyed. |

`1.45` sits in the lower third of the band deliberately: it makes the 2nd ride a *decision* (≈ +13 % in realistic play, inside the ±15 % `X` noise band, so it stays a gamble) rather than a formality, and makes the 3rd ride clearly wrong (≈ −13 %).

**Expected-value analysis vs the shipped economy.**

* *Trend-blind* player rotating for Freshness (the `SPEC-money-gear.md` §3.A steady state: `S=20`, `M=1.000`) hits the trend by luck ~1/3 of the time: `E[M·Trend] = ⅔(1.000) + ⅓(1.450) = 1.150`.
* *Trend-aware* player in the sustained ride-2 loop `A,A,B,B,C,C,…` (each topic rests 4 posts, so alternate posts are fully fresh):
  * post 1 of a pair: Freshness 10 → `S=22` → `M=1.168`, on-trend → `1.168 × 1.45 = 1.6936`
  * post 2 of a pair: same topic at lag 1 → penalty 4 → Freshness 6 → `S=18` → `M=0.848`, on-trend → `0.848 × 1.45 = 1.2296`
  * average `= (1.6936 + 1.2296)/2 = 1.4616`
* **Sustained gain for playing trends well: `1.4616 / 1.150 = +27.1 %` likes** (and therefore +27 % followers and +27 % cash, since both are functions of likes).

Against the shipped gear tree's **+42.6 %** expected likes for ~$3,120 and ~35 posts of grinding: trend mastery is worth about two-thirds of the entire gear tree, free, but requires attention every 35 seconds. Correct hierarchy — gear is the tycoon spine, trends are the skill lever — and a single perfectly-timed fresh on-trend post pops **+69 %** over the steady-state baseline (§4, W-T2), which is the "exciting" the plan asks for.

### 2.3 Does it also boost followers or cash? — decision: **no separate boost, and none is needed**

`FollowerConversion.ApplyDay` reads `piece.DailyLikes[d]`, and `EconomyMath.CreditDay` reads the same array. Both are already +45 % because the total was. A second multiplier anywhere would be triple-dipping. `QualityBonus(ScoreSum)` is deliberately untouched, because `ScoreSum` is untouched.

**The trend multiplier enters the simulation exactly once, in `PublishPost`, and never again.**

### 2.4 Interaction with `topic.AudienceScale`

They compose multiplicatively and independently: `Reach = (0.40F + audienceScale·(40 + 22√F))`, then `× Trend`. `AudienceScale` scales only the discovery term (existing behaviour, unchanged); `Trend` scales the whole reach. A designer can independently make a niche small-audience *and* frequently-trending — two orthogonal knobs, zero special-casing.

Worked: `gaming` (audienceScale 1.10) on-trend at F=100 → `R = 40 + 1.10 × 260 = 326`; `M=1.000, X=1.0` → `1.000 × 326 × 1.0 × 1.45 = 472.7 → **473** likes` (vs 326 off-trend).

---

## 3. Freshness tension

### 3.1 Confirmed: zero special-casing

`ScoreGenerator.ComputeFreshness` is **not modified by this spec.** It does not know trends exist. Riding the same trending topic repeatedly tanks Freshness with the identical `[4,3,2,1]` penalties as today. `ScoreModifiers` (gear) still never touches Freshness, per `SPEC-money-gear.md` §4.2 — that promise was made specifically to protect this stage and is now cashed in.

### 3.2 The marginal rule (this is the whole mechanic in one line)

```
Keep riding the trend iff   M(S_ride) · Trend  >  M(S_bestAlternative)
where M(S) = 0.20 + 0.002·S²
```

### 3.3 The crossover is always the **third** consecutive post

Consecutive rides of one topic from a rested start (`C=6, V=6`):

| Ride # | Freshness penalty | Freshness | S | M | Required `Trend` to beat a **fresh** alt (`M=1.168`) | to beat a **steady-state** alt (`M=1.000`) |
|---|---|---|---|---|---|---|
| 1 | 0 | 10 | 22 | 1.168 | — | — |
| 2 | 4 | 6 | 18 | 0.848 | `1.168/0.848 = ` **1.377** ✅ (1.45 clears) | `1.000/0.848 = ` **1.179** ✅ |
| 3 | 4+3 = 7 | 3 | 15 | 0.650 | `1.168/0.650 = ` **1.797** ❌ | `1.000/0.650 = ` **1.538** ❌ |
| 4 | 4+3+2 = 9 | 1 | 13 | 0.538 | 2.171 ❌ | 1.859 ❌ |

Every realistic alternative sits in `M ∈ [1.000, 1.168]`, so at `Trend = 1.45` **ride 2 is always right and ride 3 is always wrong.** The crossover is robust, teachable, and a binding test (test 16).

---

## 4. Worked examples (binding — write these as tests before the code)

All use `X = 1.0` (the mean), `audienceScale = 1.0`, and `RoundHalfAway`.

### W-T1 — on-trend vs off-trend at the three economy-table follower levels, steady state `S=20 → M=1.000`

| F | R | Off-trend (`Trend=1.0`) | On-trend (`Trend=1.45`) | Δ likes |
|---|---|---|---|---|
| **100** | 300 | `1.000×300×1.0 = 300.0` → **300** | `1.000×300×1.0×1.45 = 435.0` → **435** | +135 |
| **1,000** | 1135.7010852 | `1135.7010852` → **1136** | `×1.45 = 1646.7665735` → **1647** | +511 |
| **10,000** | 6240 | `6240.0` → **6240** | `×1.45 = 9048.0` → **9048** | +2808 |

Cash impact, using the shipped `RateMicrosPerLike` (`SPEC-money-gear.md` §2.4 W1) and integer floor:

| F | Rate µ$/like | Off-trend cash | On-trend micros | On-trend cash | Δ |
|---|---|---|---|---|---|
| 100 | 62,195 | $18 | `435 × 62,195 = 27,054,825` | **$27** (carry 54,825) | +$9 |
| 1,000 | 78,000 | $88 | `1647 × 78,000 = 128,466,000` | **$128** (carry 466,000) | +$40 |
| 10,000 | 124,285 | $775 | `9048 × 124,285 = 1,124,530,680` | **$1,124** (carry 530,680) | +$349 |

*(At F=100 a single on-trend post is 22 % of a Ring Light T1 instead of 15 % — trends visibly accelerate the gear ramp without touching the approved economy table.)*

### W-T2 — the "hot post" peak, F=100

Fresh topic (Freshness 10 → `S=22` → `M = 0.20 + 0.002·484 = 1.168`), on-trend:
`1.168 × 300 × 1.0 × 1.45 = 508.08` → **508 likes**, vs the steady-state off-trend **300**. **+69.3 %** — the single-post excitement number.

### W-T3 — the third-ride trap, F=100

* Ride 3 (Freshness 3 → `S=15` → `M = 0.20 + 0.002·225 = 0.650`), on-trend: `0.650 × 300 × 1.45 = 282.75` → **283**
* Best off-trend alternative that turn (Freshness 9 → `S=21` → `M = 0.20 + 0.002·441 = 1.082`): `1.082 × 300 = 324.6` → **325**

The trap costs **42 likes (−12.9 %)** and is legible in the preview, which already shows Freshness 3 as **OVERDONE**.

### W-T4 — realistic 3-post sequence, F=100 held fixed (binding for test 16)

`C=6, V=6, X=1.0, audienceScale=1.0`. History before post 1 (most-recent-first) = `[cooking, fitness, gaming, cooking]`. Trend = `gaming` for the whole window.

| Step | Topic | History at evaluation | Penalty | Freshness | S | M | Trend | raw | **likes** |
|---|---|---|---|---|---|---|---|---|---|
| P1 | gaming | `[C,F,G,C]` | lag 3 → 2 | 8 | 20 | 1.000 | 1.45 | 435.0 | **435** |
| P2 | gaming | `[G,C,F,G]` | lag 1 → 4, lag 4 → 1 ⇒ 5 | 5 | 17 | 0.778 | 1.45 | 338.43 | **338** |
| P3a | gaming | `[G,G,C,F]` | lag 1 → 4, lag 2 → 3 ⇒ 7 | 3 | 15 | 0.650 | 1.45 | 282.75 | **283** |
| P3b | fitness | `[G,G,C,F]` | lag 4 → 1 | 9 | 21 | 1.082 | 1.00 | 324.6 | **325** |

* **Ride-3** (P1+P2+P3a) = 435 + 338 + 283 = **1,056**
* **Ride-2-then-rotate** (P1+P2+P3b) = 435 + 338 + 325 = **1,098** ← optimal
* **Ride-1-then-rotate** (`G,F,C`: 435 + 300 + 300) = **1,035**

Ordering: **ride-2 > ride-3 > ride-1.** Both the marginal decision (283 vs 325, −12.9 %) and the window total (1,098 vs 1,056, −3.8 %) punish the third ride. That the third ride still beats *ignoring* the trend after the first post is intentional depth, not a defect — trends are strong enough that under-riding is also a mistake.

*(Verification: `M(17) = 0.20 + 0.002·289 = 0.778`; `0.778 × 300 = 233.4`; `× 1.45 = 338.43`; `floor(338.93) = 338`. `M(15) = 0.65`; `0.65 × 300 × 1.45 = 282.75`; `floor(283.25) = 283`. `M(21) = 1.082`; `1.082 × 300 = 324.6`; `floor(325.1) = 325`.)*

---

## 5. Surfacing

### 5.1 Topic picker badge (the primary surface)

* `TopicOptionVM` gains `public bool IsTrending { get; }` — a **trailing optional ctor param** (`bool isTrending = false`) so existing call sites compile unchanged.
* `UIRootController.BuildTopicOptions()` sets it from `Facade.Trends.IsTrending(topic.Id)`. It already loops `_bootstrap.TopicCatalog.Topics` and calls `ScoreGenerator.ComputeFreshness` — one more argument, no restructure.
* **Rotation while the modal is open:** `TopicSelectFlowState.Enter()` subscribes to `_ctrl.Facade.TrendChanged` and, on fire, calls `_ctrl.TopicSelectView.Bind(_ctrl.BuildTopicOptions())` again; `Exit()` unsubscribes. `Bind` already does a full `_rowsContainer.Clear()` + rebuild of 3 rows, so this needs no partial-update machinery. The rebuild is idempotent apart from the badge (`RecentTopicIds` cannot change while the modal is open, so `ComputeFreshness` returns the same values).
* **View:** `TopicSelectScreenView.Bind` adds, when `option.IsTrending`, a chip into `post-row__body` after the title: a `VisualElement` with classes `chip-muted chip-trend` containing an `.icon-16.chip-trend__flame` and a `Label("TRENDING")` with class `chip-muted__label`. `.chip-trend` tints the existing `ui_chip_overdone.png` 9-slice with `--color-accent` via `-unity-background-image-tint-color`, so **no new chip art** is needed. `picking-mode="Ignore"` on the chip and its children (the row is the click target — see the S2.4b "scope your queries / Ignore your children" lesson).

### 5.2 Score preview — Peek parity is structural, not enforced

**`ScorePreviewCalculator.Peek` requires no change and cannot drift.** It returns a `ScoreTriple`, and the trend multiplier never touches Creativity, Freshness, or Visuals. Peek is bit-identical on-trend and off-trend, and identical to `PublishPost`'s stamped scores. Test 20 pins this on both branches.

The preview screen still shows the trend, because that is the last screen before the commit tap:
* `ScorePreviewViewModel` gains `public bool IsTrending { get; }` (trailing optional ctor param), sourced by `ScorePreviewFlowState` from `_ctrl.Facade.Trends.IsTrending(_ctrl.PendingTopicId)`.
* `ScorePreviewFlowState` subscribes to `Facade.TrendChanged` and refreshes the chip live, unsubscribing in `Exit()`.
* No predicted like count is shown anywhere today, so there is **no number** to keep in parity — only the chip.

**Accepted hazard (deliberate, ruled):** the trend is authoritative at **publish** time, so if it rotates between the preview render and the Post tap, the post gets the new answer. The live subscription makes that window sub-second, and the chip vanishing under the player's thumb reads correctly as *"you missed it."* The rejected alternative — locking a flag in Presentation and passing it into `PublishPost` — would let a UI bug fabricate a bonus and would duplicate authority outside Core.

### 5.3 Live view — the "trend bonus" line

* `ContentPiece` carries the exact attribution (§6.2), so the UI never recomputes anything.
* `PostCardViewModel` gains `public bool WasOnTrend { get; }` and `public int TrendBonusLikes { get; }` (trailing optional ctor params). Both `UIRootController.OnPostPublished` and `RebuildFeedFromSave` pass them from the `ContentPiece`.
* `PostCardView`: a new element inside `post-row__body`, below `live-row` — `.post-row__trend` containing `.icon-16.post-row__trend-flame` and a `Label` reading **`+135 from trend`** (`NumberFormatter` compaction above 10K, matching the likes counter). `display: none` unless `vm.WasOnTrend`.
* **It persists after completion.** Being on-trend is a permanent property of the post, not a live status; the existing `caption-label` "Published" behaviour is unchanged.
* Set once in `Bind`; it never updates, so it needs no event subscription and no `Unbind` handling.

### 5.4 Is the current trend shown anywhere else? — decision: **no**

The trend appears in the topic picker and the score preview only. Not on the HUD, not on Home.

Justification: the HUD bar is already carrying followers + cash + active-post count in a portrait phone width, and Stage 4 needs room there for an energy bar. The trend only matters at the moment of choosing, and the picker is one tap from Home. A persistent trend ticker is only useful with a rotation countdown, and countdowns belong with the Stage-4 time HUD. `TrendService.DaysRemainingInCycle` is specified and tested now so that surface is free later. **Flagged as F1** — a Home-screen trend banner is the obvious upgrade if playtest says the picker is too late.

---

## 6. Data & save

### 6.1 `TrendConfig` (Core) / `TrendConfigSO` (Data)

```
Game.Core:
  public readonly struct TrendWeightOverride { public readonly string TopicId; public readonly double Weight; }

  public sealed class TrendConfig
  {
      public int    RotationPeriodDays;        // 7
      public double OnTrendReachMultiplier;    // 1.45
      public double DefaultTopicWeight;        // 1.0
      public TrendWeightOverride[] Weights;    // empty
      public static TrendConfig Default();
  }

Game.Data:
  [Serializable] TrendWeightEntry { string _topicId; float _weight = 1f; }

  [CreateAssetMenu(menuName = "Influence/Trend Config", fileName = "TrendConfig")]
  TrendConfigSO :
      [SerializeField, Min(1)]              int   _rotationPeriodDays = 7;
      [SerializeField, Range(1f, 3f)]       float _onTrendReachMultiplier = 1.45f;
      [SerializeField, Min(0.0001f)]        float _defaultTopicWeight = 1f;
      [SerializeField] List<TrendWeightEntry> _weights = new();
      → TrendConfig ToCore()
```

`_onTrendReachMultiplier` tooltip must state the design band: **"Below ~1.38 the mechanic collapses to 'ride once'; above ~1.80 Freshness stops mattering. See SPEC-trends §2.2."**

`OnValidate` errors on: duplicate `_topicId` in `_weights`; `_weight <= 0`; empty `_topicId`; `_rotationPeriodDays < 1`; `_onTrendReachMultiplier < 1`.

Asset: `Assets/_Game/Data/TrendConfig.asset`, all defaults, `_weights` empty. Wired into `GameBootstrap` as `[SerializeField] private TrendConfigSO _trendConfig;` → `ToCore()` → passed to both `SimulationFacade` constructions (`ContinueGame` and `StartNewGame`).

### 6.2 `GameState` / `ContentPiece` additions

**`GameState`: none.** (§1.5)

**`ContentPiece`:**
```csharp
/// <summary>Locked at publish (SPEC-trends §1.6). Never re-evaluated.</summary>
public bool WasOnTrend;

/// <summary>Likes attributable to the trend: TotalLikesTarget − ComputeTotal(m,r,x,1.0). >= 0; 0 when off-trend.</summary>
public int TrendBonusLikes;
```

Both are stored, not derived. `TrendBonusLikes` **cannot** be recomputed on load: `R` depends on the follower count *at publish*, which is deliberately not saved (`SPEC-save-load.md` §4.5). Both fields are kept even though `TrendBonusLikes > 0` almost always implies `WasOnTrend`, because at absurdly low reach the two rounded totals can coincide (`round(0.8) == round(1.16) == 1`); the flame icon and the number are then driven by the right field each. Explicitness over cleverness — the `PendingCashMicros` precedent.

### 6.3 Save schema — decision: **stay at v2, additive-with-defaults, no v3, no migration**

Justification (this is the version-number call):
1. `SaveCodec.ReadPost` already reads `pendingFollowerFraction`, `cashEarned` and `pendingCashMicros` via `TryGet`-with-default. Adding `wasOnTrend` (default `false`) and `trendBonusLikes` (default `0`) the same way means a pre-trend v2 file loads cleanly — and those defaults are the **semantically correct** values (there were no trends, so the post was not on one).
2. Nothing in the top-level `state` body changes. No `Require*` key is added anywhere; a missing `Require*` key is precisely what forced the v1→v2 migration (`cash` is `RequireLong`).
3. A migration would be a literal no-op. `SPEC-save-load.md` §6 makes the version number a *migration gate*, not a changelog.
4. **Stage 4 already needs v2→v3** for energy + `lastSeenUnixMs`, and energy must be initialised to *full* rather than 0 — a genuinely non-trivial, config-adjacent migration. Burning v3 here would push that to v4 for zero benefit.
5. **Cost, accepted and stated:** two files can both claim `schemaVersion: 2` with different key sets. This is already true today for `pendingFollowerFraction`. Forward direction is safe too — `SaveCodec` only reads keys it knows, so an older build silently ignores the new keys.

**v2 canonical `posts[]` write order becomes** (two keys inserted before `daysCompleted`, mirroring how the cash fields were inserted):

```
postIndex, topicId, creativity, freshness, visuals, scoreSum, rngFactor,
publishTickAbsolute, totalLikesTarget, dailyLikes, likesSoFar, followersGained,
pendingFollowerFraction, cashEarned, pendingCashMicros,
wasOnTrend, trendBonusLikes, daysCompleted
```

`wasOnTrend` is a real JSON bool (`JsonValue.Bool` / `AsBool` / `JsonWriter` all support it; this is the file's first bool).

**⚠️ One authorized existing-test update:** `Save_ProducesExpectedJsonText`'s expected literal gains the two keys. **No other existing test may be modified.** Any additional red test is a spec bug — report it, do not patch the test.

### 6.4 Validation additions (soft only; a bad trend bonus is cosmetic, never corrupting)

* **S12 (soft, repair):** `TrendBonusLikes < 0` → clamp to 0, warn `trend-bonus-negative@post{n}`.
* **S13 (soft, repair):** `TrendBonusLikes > TotalLikesTarget` → clamp to `TotalLikesTarget`, warn `trend-bonus-exceeds-total@post{n}`.

No new hard rule. No change to `ISaveService.Load`'s signature.

---

## 7. Asset request (sprite-artist — exactly one small asset)

| Field | Value |
|---|---|
| **Name** | `icon_flame.png` |
| **Path** | `Assets/_Game/Art/UIPixel/` |
| **Native size** | **16 × 16 px** (matches `icon_chevron_right.png`, `icon_heart_filled.png`; rendered at 80 × 80 by `.icon-16`, i.e. ×5 room density) |
| **Purpose** | The "trending" marker. Used in two places: the TRENDING chip on the topic-picker row / score-preview, and the "+N from trend" line on the live post card. |
| **Import** | Default Texture2D (NOT under `Art/Pixel/`, so `PixelArtImportPostprocessor` does not apply — match `icon_chevron_right.png`'s importer exactly: Point filter, uncompressed, no mips, **NPOT = None**) |
| **Colour** | **Full colour, NOT runtime-tinted** — the one deliberate exception to the UIPixel tint convention. A flame reads as *hot* only in its own warm ramp; 2–3 steps from the existing kit warm palette (the coral accent + the wordmark mustard). Every other UIPixel icon is a tinted silhouette; state this exception in the delivery note. |
| **Alpha** | Binary only ({0, 255}), machine-verified — standing pixel contract |
| **Budget** | One glyph, must read unambiguously as a flame at 16 px in a portrait phone frame beside 5-px-grid text; no outline unless needed for separation against the accent-tinted chip (test it on that chip background before delivering) |

**No new chip art.** The TRENDING chip reuses the shipped `ui_chip_overdone.png` 9-slice, accent-tinted via `-unity-background-image-tint-color` (`.chip-trend`).

---

## 8. API surface

New files under `Assets/_Game/Scripts/Core/Trends/`.

```csharp
namespace Game.Core
{
    public readonly struct TrendWeightOverride { public readonly string TopicId; public readonly double Weight; }

    public sealed class TrendConfig { /* §6.1 */ public static TrendConfig Default(); }

    /// Pure, stateless, allocation-light. Shares no RNG stream with posts (§1.4).
    public static class TrendSelector
    {
        public static ulong  CycleSeed(int gameSeed, int cycleIndex);
        public static string PickForCycle(int gameSeed, int cycleIndex,
                                          IReadOnlyList<string> topicIds, TrendConfig cfg,
                                          string excludeTopicId);
        /// Walks cycles 0..cycleIndex honouring the no-immediate-repeat chain. O(cycleIndex).
        public static string TrendForCycle(int gameSeed, int cycleIndex,
                                           IReadOnlyList<string> topicIds, TrendConfig cfg);
    }

    public sealed class TrendService
    {
        public TrendService(int gameSeed, GameClock clock, IReadOnlyList<string> topicIds, TrendConfig cfg);

        public string CurrentTopicId       { get; }   // null when the catalog is empty
        public int    CycleIndex           { get; }
        public int    DaysRemainingInCycle { get; }   // computed, never stored; UI hook for Stage 4+
        public bool   IsTrending(string topicId);
        public double MultiplierFor(string topicId);  // cfg.OnTrendReachMultiplier when trending, else 1.0

        public event Action<string, string> TrendChanged;  // newTopicId, previousTopicId
    }
}
```

**`TrendService` correctness contract:**
* Takes `int gameSeed`, **not** `GameState` — a deliberate signal that it persists nothing.
* Ctor derives the current trend from `clock.CurrentDay` via `TrendForCycle` (the one-time O(cycles) walk) and raises **no** event.
* Subscribes `clock.DayAdvanced`; on a cycle boundary it steps **one** `PickForCycle` (O(1), `exclude = current`) and raises `TrendChanged`.
* Every public getter first calls a private `EnsureCycle()` that compares `clock.CurrentDay / period` against the cached index and self-heals (stepping forward, or full re-walk if the clock ever moved backwards). This makes the service correct even if a future stage seeks the clock without firing `DayAdvanced` — Stage 4 offline catch-up needs no `Resync` API.

**`SimulationFacade` changes (all additive):**
* ctor gains a trailing `TrendConfig trends = null` (defaults to `TrendConfig.Default()`).
* Build a `List<string> _topicIdsInOrder` in the existing `foreach (TopicDef t in topics)` loop — the `Dictionary` loses catalog order, which §1.5 depends on.
* `public TrendService Trends { get; }` and `public event Action<string, string> TrendChanged;` (forwarded).
* **Construction order is pinned** so `TrendChanged` is always observed *before* the facade re-broadcasts `DayAdvanced` (any UI reacting to a day change must already see the new trend):
  1. `new GameClock(...)` → `RestoreTo` → `_clock.Ticked += …` (existing facade handler)
  2. **`Trends = new TrendService(...)`** ← subscribes `DayAdvanced` here
  3. `_clock.DayAdvanced += day => DayAdvanced?.Invoke(day)` (existing facade forwarder)
  4. `new PostSimulator(...)` (subscribes `Ticked`, existing relative order preserved)
* `PublishPost`, after the existing `m` / `r` / `x` lines and **after** the `u5` draw (draw order untouched):
  ```
  double trendMul = Trends.MultiplierFor(topicId);
  bool   onTrend  = trendMul > 1.0;
  int    total    = LikeCurve.ComputeTotal(m, r, x, trendMul);
  int    baseline = onTrend ? LikeCurve.ComputeTotal(m, r, x, 1.0) : total;
  // piece: WasOnTrend = onTrend; TrendBonusLikes = onTrend ? Math.Max(0, total - baseline) : 0;
  ```
  Everything downstream (`SplitDaily`, `SplitTicks`, cash, followers) is unchanged and reads the boosted total automatically.

---

## 9. Test cases (Game.Tests, EditMode) — 21

New fixtures: `TrendSelectorTests`, `TrendServiceTests`, `TrendTensionTests`; additions to `LikeCurveTests`, `SimulationFacadeTests`, `SaveRoundTripTests` / `SaveValidationTests`, `DataValidationTests`.

> **Note for the implementer:** splitmix64 output cannot be hand-computed in a spec, so no test below asserts *which* topic a 3-topic seed picks. Every RNG-dependent test is written as an invariant or as an exact case where the RNG cannot matter (n=1, n=2). Do **not** add golden-master literals for 3-topic picks — they would pin an implementation detail, not a design decision.

**Selection (pure)**
1. `TrendSelector_SameSeedAndCycle_ReturnsSameTopic` — `PickForCycle(12345, c, ids, cfg, null)` twice for `c ∈ 0..49` → identical; and `TrendForCycle(12345, 49, …)` equals the last element of an independently-run walk.
2. `TrendSelector_DifferentSeeds_ProduceDifferentSequences` — seeds 12345 vs 999 over 50 cycles produce non-identical sequences (guards a constant-folded seed).
3. `TrendSelector_NeverRepeatsImmediately_ThreeTopics` — walk cycles 0..499 with `["gaming","fitness","cooking"]`, uniform: `seq[i] != seq[i-1]` ∀ i, and all three ids appear at least once.
4. `TrendSelector_TwoTopics_StrictlyAlternates` — `["gaming","fitness"]`, cycles 0..99: `seq[i] != seq[i-1]` **and** `seq[i] == seq[i-2]`. **Exact, RNG-independent.**
5. `TrendSelector_SingleTopic_AlwaysThatTopic` — `["gaming"]`, cycles 0..99 all `"gaming"`, no exception (the §1.7 exclusion-dropped rule). **Exact.**
6. `TrendSelector_EmptyCatalog_ReturnsNullAndIsInert` — `[]` → `TrendForCycle` null; `TrendService.CurrentTopicId` null; `IsTrending("gaming") == false`; `MultiplierFor("gaming") == 1.0`; no throw.
7. `TrendSelector_WeightsBiasSelection` — `["gaming","fitness","cooking"]`, override `gaming = 100.0`, default 1.0, cycles 0..399: `gaming` count ∈ **[170, 200]** (theoretical stationary ≈ 199; capped at 200 by the no-repeat rule, which is itself the point), `gaming` never appears twice consecutively, and both `fitness` and `cooking` appear ≥ 1.

**Like curve**
8. `PublishPost_ScoresAndRngFactor_AreUnchangedByTrends` — seed 12345, 20 consecutive posts: `Creativity`, `Freshness`, `Visuals`, `RngFactor` are **identical** whether `OnTrendReachMultiplier` is 1.0 or 1.45. **The RNG-stream-discipline guard (mirrors `SPEC-money-gear.md` test 20).**
9. `LikeCurve_ComputeTotal_WithUnitTrend_IsBitIdenticalToThreeArg` — `[TestCase]` over ≥10 `(m, r, x)` triples including all of §4's: `ComputeTotal(m,r,x,1.0) == ComputeTotal(m,r,x)`.
10. `LikeCurve_ComputeTotal_OnTrend_MatchesWorkedExamples` — `[TestCase]`:
    `(1.000, 300, 1.0, 1.45) → 435` · `(1.000, 1135.7010852, 1.0, 1.45) → 1647` · `(1.000, 6240, 1.0, 1.45) → 9048` · `(1.168, 300, 1.0, 1.45) → 508` · `(0.778, 300, 1.0, 1.45) → 338` · `(0.650, 300, 1.0, 1.45) → 283` · controls: `(1.000, 300, 1.0, 1.0) → 300` · `(1.000, 1135.7010852, 1.0, 1.0) → 1136` · `(1.000, 6240, 1.0, 1.0) → 6240` · `(1.082, 300, 1.0, 1.0) → 325` · `(1.000, 326, 1.0, 1.45) → 473` *(the §2.4 audienceScale case)*.

**Service & clock**
11. `TrendService_FirstTrendExistsAtDayZero` — fresh state, `ClockTotalTicks == 0`: `CurrentTopicId != null`, `CycleIndex == 0`, `DaysRemainingInCycle == 7`.
12. `TrendService_RotatesOnCycleBoundaryOnly` — 5 s/day, 8 ticks/day, period 7. Advance day-by-day to day 21: `TrendChanged` fires **exactly 3 times**, at days 7, 14, 21 and never on 1–6 / 8–13 / 15–20. Assert `CycleIndex == 0` at days 0 and 6, `== 1` at 7 and 13, `== 2` at 14 and 20, `== 3` at 21; `DaysRemainingInCycle == 1` at day 6.
13. `TrendService_LoadMidCycle_DerivesSameTrendAsUninterruptedRun` — Run A: fresh state seed 12345, advance to day 17 (tick 136); record `CurrentTopicId` and `CycleIndex` (= 2). Run B: construct a `GameState` with `ClockTotalTicks = 136` and a fresh `TrendService` — **identical** `CurrentTopicId` and `CycleIndex`. *(The "save/load without saving anything" proof for §1.5.)*
14. `TrendChanged_FiresBeforeFacadeDayAdvanced` — subscribe to `SimulationFacade.TrendChanged` and `SimulationFacade.DayAdvanced`, record observation order across day 7: `TrendChanged` first. *(Pins §8's construction order.)*

**Publish integration**
15. `PublishPost_OnTrend_StampsFlagAndExactBonus` — 3 topics, seed pinned, F = 100, fresh state. Read `Facade.Trends.CurrentTopicId` and publish **that** topic: `WasOnTrend == true`; `TrendBonusLikes > 0`; and exactly `TotalLikesTarget - TrendBonusLikes == LikeCurve.ComputeTotal(M(ScoreSum), Reach(100, topic.AudienceScale), RngFactor, 1.0)` recomputed in-test from the stamped `ScoreSum` / `RngFactor`.
16. `PublishPost_OffTrend_StampsNothingAndMatchesLegacyTotal` — publish a topic that is **not** the current trend: `WasOnTrend == false`, `TrendBonusLikes == 0`, and `TotalLikesTarget == LikeCurve.ComputeTotal(m, r, x)` (3-arg).

**Freshness tension**
17. `FreshnessTension_RideTwoBeatsRideThree_MatchesWorkedExample` — pure math, no facade. Synthetic topics `a`/`b`/`c` all at `audienceScale = 1.0, freshnessResistance = 1.0`, `C = 6`, `V = 6`, `X = 1.0`, F = 100 fixed. Drive `ScoreGenerator.ComputeFreshness` from hand-built `RecentTopicIds` per §4 W-T4. Assert the exact per-step Freshness `[8, 5, 3]` and `[…, 9]`, the exact like totals `[435, 338, 283]` and `325`, the window totals **ride-3 = 1056**, **ride-2 = 1098**, and `1098 > 1056`.
18. `FreshnessTension_CrossoverIsAlwaysTheThirdRide` — `[TestCase]` over alternative `M ∈ {1.000, 1.082, 1.168}`: at `Trend = 1.45`, `M(18)·1.45 > M_alt` (ride 2 wins) **and** `M(15)·1.45 < M_alt` (ride 3 loses), for every alternative. Also assert the band endpoints: `M(22)/M(18) = 1.377…` and `M(22)/M(15) = 1.796…`.

**Save**
19. `SaveLoad_RoundTripsTrendFields` — a post with `WasOnTrend = true`, `TrendBonusLikes = 135` → save → load → exact; canonical JSON text contains `"wasOnTrend": true` and `"trendBonusLikes": 135` **in the §6.3 position** (between `pendingCashMicros` and `daysCompleted`).
20. `Load_PreTrendV2Payload_DefaultsTrendFieldsAndDoesNotMigrate` — the existing v2 canonical fixture **without** the two new keys → `Outcome == Loaded`, `LoadedFromVersion == 2`, `State.SchemaVersion == 2`, every post `WasOnTrend == false` / `TrendBonusLikes == 0`, and **every other field byte-identical** (incl. `RngFactor == 0.9612345678901234` exactly). *(The "v2 stays v2" proof for §6.3.)*
    Plus `Load_BadTrendBonus_IsRepairedWithWarning`: `trendBonusLikes: -5` → `Loaded`, value 0, warning `trend-bonus-negative@post0`; `trendBonusLikes` > `totalLikesTarget` → clamped, warning `trend-bonus-exceeds-total@post0`.

**Preview parity & data**
21. `ScorePreview_PeekIsUnaffectedByTrend` — `ScorePreviewCalculator.Peek` returns an identical `ScoreTriple` with `OnTrendReachMultiplier` 1.0 vs 1.45, for the trending topic **and** a non-trending topic, and matches the `ScoreTriple` `PublishPost` subsequently stamps.
    Plus `DataValidation_TrendConfigAssetMatchesSpec` — the shipped `TrendConfig.asset`: `_rotationPeriodDays == 7`, `_onTrendReachMultiplier == 1.45f`, `_defaultTopicWeight == 1f`, `_weights` empty; and if non-empty, every `_topicId` exists in `TopicCatalog.asset`.

---

## 10. Implementation order (each step leaves the project compiling and green)

1. `TrendWeightOverride`, `TrendConfig`, `TrendSelector` under `Core/Trends/`. Tests 1–7. *(Pure addition, nothing wired.)*
2. `LikeCurve.ComputeTotal` 4-arg overload; 3-arg forwards `1.0`. Tests 9, 10. **Gate: all 210 existing tests still green, unmodified.**
3. `TrendService`. Tests 11–13.
4. `ContentPiece.WasOnTrend` / `TrendBonusLikes`; `SimulationFacade` wiring (`_topicIdsInOrder`, pinned construction order, `Trends`, `TrendChanged`, ctor param, `PublishPost` changes). Tests 8, 14, 15, 16.
5. `TrendTensionTests` (pure math). Tests 17, 18.
6. `SaveCodec` two additive fields + key order; S12/S13 in `SoftValidateAndRepair`. Tests 19, 20 + the **one authorized** `Save_ProducesExpectedJsonText` literal update. **Gate: full suite green.**
7. `TrendConfigSO` + `OnValidate` + `TrendConfig.asset`; `GameBootstrap` serialized field, `ToCore()`, passed to both `SimulationFacade` constructions. Test 21.
8. `TopicOptionVM.IsTrending`; `UIRootController.BuildTopicOptions`; `TopicSelectFlowState` subscribe/rebind/unsubscribe; `TopicSelectScreenView` chip element.
9. `ScorePreviewViewModel.IsTrending`; `ScorePreviewFlowState` subscribe/refresh/unsubscribe; `ScorePreviewScreenView` chip.
10. `PostCardViewModel.WasOnTrend`/`TrendBonusLikes`; `PostCardView` trend line; `UIRootController.OnPostPublished` + `RebuildFeedFromSave` pass-through.
11. `icon_flame.png` import + `.chip-trend` / `.post-row__trend` USS. *(Blocked on the sprite-artist; steps 8–10 can ship with the label only and no icon.)*

---

## 11. Out of scope

Energy, day/night, offline catch-up and the "welcome back" summary (**Stage 4**). Events, comments, collabs (**Stage 5**). Milestones (**Stage 6**). Multiple simultaneous trends; trend *intensity* / decay curves within a window; player-triggerable or purchasable trends; trend history or a "past trends" screen; a Home-screen trend banner or rotation countdown UI (F1); a never-trending topic flag (F3); trend effects on cash rate, follower conversion, or Freshness directly; per-platform trends (there is one platform); any change to `ScoreGenerator`, `ScoreModifiers`, `FollowerConversion`, or `EconomyMath`; publish-moment juice for the flame (data is available, animation is the implementer's `juice-game-feel` call).

---

## 12. Skills applied

* **`scriptableobject-architecture`** — `[SerializeField] private` + public getters; `[CreateAssetMenu]` under the existing `Influence/` path; validation attributes (`[Min]`, `[Range]`) plus real rules in `OnValidate`; SO as a pure data container with **zero logic** (all behaviour is `Game.Core`), mapped across the assembly boundary by `ToCore()` exactly like `TopicSO`/`BalanceConfigSO`/`EconomyConfigSO`. Its "designers tweak values without code changes" driver is what put the trend weights in `TrendConfigSO` rather than in `TopicSO` (§1.3) — a new niche then participates at uniform weight with zero edits anywhere. **Did not adopt** `GameEventSO` channels, `GameEventListener`, or `RuntimeSetSO`: this project has zero SO event channels, uses plain C# events end-to-end, and Stage 0 already ruled against introducing an event bus for a handful of subscribers — `TrendService.TrendChanged` is a plain `Action<string,string>`, matching `Wallet.CashChanged` and `GearService.GearPurchased`. Its `tdd_first: true` drove §4 and §9 before §10, so every formula has arithmetic a test can be written from before any code exists.
* **`save-load-serialization`** — its version-field + migration-hook requirement, *"never store a ScriptableObject, store an ID"* (topic ids stay stable strings, per the campaign's standing rule), *"never assume save data exists"* (§6.3's `TryGet`-with-default), and *"validate data on load"* (→ S12/S13). Its `[Serializable]` state-struct pattern was **diverged from** for the same reason Stage 0 diverged: this project has one aggregate root (`GameState`) and an explicit reflection-free codec, not an `ISaveable`/`SaveManager` discovery system. The larger, deliberate divergence: the skill's instinct is *"persist the thing"* — §1.5 persists **nothing** for the trend cycle, because the project's own §4.5 "deliberately NOT saved" list already establishes derive-from-seed as the house pattern (`TickLikes`, "any RNG state"), and deriving is what makes Stage 4's offline catch-up correct for free. The skill's "handle migration for version changes" clause is honoured by *reasoning explicitly about whether a version change is warranted* (§6.3) rather than reflexively bumping it.
* *(Consulted, in-repo conventions, not a skill file)* — `MethodName_Condition_ExpectedResult` test naming and `[TestCase]` parameterisation matching `LikeCurveTests`/`EconomyMathTests`; the `SPEC-money-gear.md` §4.4 "additive overload, RNG draw order sacred, legacy signature forwards a neutral value" pattern, reproduced exactly for `LikeCurve.ComputeTotal`; the S2.4b UI lesson that every non-interactive child of a pressable row must be `picking-mode="Ignore"` and every `Q<>` scoped to its screen root.

---

## 13. Open questions and flags

**The one question for the human at the gate:**

> **F1 — is the topic picker (plus the score-preview chip) enough surfacing for the trend, or do you want a persistent Home-screen trend banner?** I recommend picker-only for now: the HUD bar is already carrying followers + cash + active-post count in a portrait width and Stage 4 needs room there for energy, and a persistent banner is only genuinely useful once it also shows a rotation countdown — which belongs with the Stage-4 time HUD. `TrendService.DaysRemainingInCycle` is specified and tested now so that upgrade is a pure-UI change later. Say the word at the gate and it's ~20 lines in `HudBarView`.

Other flags, ruled by me, logged for STATUS.md:

1. **The multiplier's tuning band is narrow and load-bearing: `(1.38, 1.79)`.** Below it the mechanic collapses to "ride once"; above it Freshness stops mattering. `1.45` is deliberately in the lower third so the second ride stays a gamble inside the ±15 % `X` noise. **If playtest says trends feel mandatory, do NOT drop below 1.38** — reduce `RotationPeriodDays` instead (fewer posts per window), which is also a one-field SO change.
2. **Save stays at v2 with additive-defaulting post fields — no migration.** (§6.3.) This deliberately preserves v3 for Stage 4's energy migration, which genuinely needs one. Consequence to accept: two files can both say `schemaVersion: 2` with different key sets — already true today for `pendingFollowerFraction`.
3. **F3 — `weight <= 0` is a validation error, not "never trends."** A silently unpickable topic could make the no-repeat rule unsatisfiable in a small catalog. If a designer wants a genuinely never-trending niche, that should be an explicit `_canTrend` bool in a later stage, not a magic zero.
4. **The trend sequence depends on `TopicCatalogSO` list order, not just membership** (§1.5). Reordering the catalog is a design change for existing saves' *future* trends. Nothing historical is affected (§1.6 locks each post). Must be stated in `TrendService`'s XML doc.
5. **The preview can go stale for a sub-second window** between render and the Post tap; publish is authoritative (§5.2). Mitigated by a live `TrendChanged` subscription. Ruled deliberately — the alternative hands trend authority to Presentation.
6. **`Save_ProducesExpectedJsonText` must be edited** (two new keys in the canonical literal). Expected schema churn, exactly one test, pre-authorised in §6.3 — the implementer must report the changed lines. **No other existing test may change; a second red test is a spec bug, not a test to patch.**
7. **`icon_flame.png` is intentionally the one un-tinted UIPixel icon.** Every other icon in that folder is a tinted silhouette. If the art review prefers consistency over heat, tinting it with `--color-accent` is a one-line USS change and the asset still works.
8. **Riding the trend three times still beats ignoring trends entirely** after the first post (§4 W-T4: 1,056 vs 1,035). That is intentional depth — under-riding is also a mistake — but it means the "punishment" for over-riding is felt in the *marginal* post (−12.9 %), not the window total (−3.8 %). The `OVERDONE` chip already in the score preview is what makes it legible; verify at the human sanity pass that players read it.

---

**Relevant absolute paths**

Files this spec changes: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/LikeCurve.cs`, `.../Scripts/Core/ContentPiece.cs`, `.../Scripts/Core/SimulationFacade.cs`, `.../Scripts/Core/Saves/SaveCodec.cs`, `.../Scripts/Core/Saves/SaveService.cs`, `.../Scripts/Presentation/GameBootstrap.cs`, `.../Scripts/Presentation/UIRootController.cs`, `.../Scripts/Presentation/Flow/TopicSelectFlowState.cs`, `.../Scripts/Presentation/Flow/ScorePreviewFlowState.cs`, `.../Scripts/Presentation/ViewModels/TopicOptionVM.cs`, `.../Scripts/Presentation/ViewModels/ScorePreviewViewModel.cs`, `.../Scripts/Presentation/ViewModels/PostCardViewModel.cs`, `.../Scripts/Presentation/Views/TopicSelectScreenView.cs`, `.../Scripts/Presentation/Views/ScorePreviewScreenView.cs`, `.../Scripts/Presentation/Views/PostCardView.cs`, `.../Assets/_Game/UI/Theme.uss`, `.../Assets/_Game/UI/PostCardView.uss`, `.../Assets/_Game/UI/PostCardView.uxml`, `.../Assets/_Game/Tests/SaveRoundTripTests.cs` *(one authorized literal update in `Save_ProducesExpectedJsonText`)*

New code roots: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/Trends/` (`TrendConfig.cs`, `TrendWeightOverride.cs`, `TrendSelector.cs`, `TrendService.cs`), `.../Scripts/Data/TrendConfigSO.cs`, `.../Assets/_Game/Data/TrendConfig.asset`, `.../Assets/_Game/Art/UIPixel/icon_flame.png`, `.../Assets/_Game/Tests/TrendSelectorTests.cs`, `.../Tests/TrendServiceTests.cs`, `.../Tests/TrendTensionTests.cs`

Key reference files read for this spec: `.../Scripts/Core/ScoreGenerator.cs`, `.../Core/LikeCurve.cs`, `.../Core/BalanceConfig.cs`, `.../Core/GameClock.cs`, `.../Core/DeterministicRng.cs`, `.../Core/SimulationFacade.cs`, `.../Core/PostSimulator.cs`, `.../Core/FollowerConversion.cs`, `.../Core/GameState.cs`, `.../Core/ContentPiece.cs`, `.../Core/MathUtil.cs`, `.../Core/Saves/SaveCodec.cs`, `.../Core/Saves/SaveService.cs`, `.../Core/Saves/MigrationV0ToV1.cs`, `.../Core/Saves/Json/JsonValue.cs`, `.../Core/Saves/Json/JsonWriter.cs`, `.../Data/TopicSO.cs`, `.../Data/TopicCatalogSO.cs`, `.../Data/Topics/Topic_{Gaming,Fitness,Cooking}.asset`, `.../Presentation/GameBootstrap.cs`, `.../Presentation/UIRootController.cs`, `.../Presentation/Simulation/ScorePreviewCalculator.cs`, `.../Presentation/ViewModels/{TopicOptionVM,TopicSelectViewModel,ScorePreviewViewModel,PostCardViewModel}.cs`, `.../Presentation/Views/{TopicSelectScreenView,PostCardView}.cs`, `.../Presentation/Flow/{TopicSelectFlowState,CreatingFlowState}.cs`, `.../Scripts/Editor/PixelArtImportPostprocessor.cs`, `.../UI/Theme.uss`, `.../UI/TopicSelectScreen.uss`, `.../UI/PostCardView.uxml`, `.../Tests/DataValidationTests.cs`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/PLAN-mechanics-campaign.md`, `.../plans/SPEC-money-gear.md`, `.../plans/SPEC-save-load.md`, `.../plans/STATUS.md`, `.../skills/scriptableobject-architecture/SKILL.md`, `.../skills/save-load-serialization/SKILL.md`