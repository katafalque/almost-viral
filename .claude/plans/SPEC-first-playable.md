# SPEC: First Playable — Content Loop v0

**Plan:** `.claude/plans/PLAN-first-playable.md` Phase 1
**Status:** awaiting human approval on the like-curve feel (Checkpoint A)

## Goal

The player runs the smallest complete influencer loop: pick a topic, watch their character make a post, see its three quality scores, publish, and watch likes roll in over a 14 in-game-day window (~70 real seconds) while followers climb. Rotating topics keeps Freshness high; spamming one topic tanks it. Nothing else — no money, no upgrades, no save.

## Touched systems

All four assemblies are currently empty placeholders. Everything below is new. Dependency direction is enforced: `Game.Core` (no UnityEngine) ← `Game.Data` (SOs + mappers) ← `Game.Presentation` (UI Toolkit). `Game.Tests` references Core + Data only.

---

## 1. Data model

### 1.1 `Game.Data` — ScriptableObjects

**`TopicSO`** — `[CreateAssetMenu(menuName = "Influence/Topic")]`, assets in `Assets/_Game/Data/Topics/`

| Field | Type | Notes |
|---|---|---|
| `Id` | `string` | stable key, lowercase, never renamed (`gaming`, `cooking`, `fitness`) |
| `DisplayName` | `string` | UI label |
| `Icon` | `Sprite` | 128px readable |
| `AccentColor` | `Color` | UI tint for the topic card / post card |
| `AudienceScale` | `float` | multiplies discovery reach. Default `1.00` |
| `FreshnessResistance` | `float` | multiplies fatigue penalty. Default `1.00` |
| `FlavorText` | `string` `[TextArea]` | optional, one line |

**Launch assets (all `FreshnessResistance = 1.00` in v0 so the worked examples hold exactly):**

| Asset | Id | DisplayName | AudienceScale | AccentColor |
|---|---|---|---|---|
| `Topic_Gaming` | `gaming` | Gaming | 1.10 | `#7B5BFF` |
| `Topic_Cooking` | `cooking` | Cooking | 1.00 | `#FF8A3D` |
| `Topic_Fitness` | `fitness` | Fitness | 0.95 | `#2ED47A` |

**`TopicCatalogSO`** — single asset `Assets/_Game/Data/TopicCatalog.asset`, field `List<TopicSO> Topics`. This is the only place the game learns which topics exist. **Adding topic #4 = create the SO + drag it into this list. Zero code changes.** Do not scan Resources folders; do not enum topics.

**`CreatorProfileSO`** — single asset `Assets/_Game/Data/CreatorProfile.asset`

| Field | Default |
|---|---|
| `StartingFollowers` | `100` |
| `CreativityBaseline` | `6.0` |
| `VisualsBaseline` | `5.6` |
| `ScoreVariance` | `4.0` |

**`BalanceConfigSO`** — single asset `Assets/_Game/Data/BalanceConfig.asset`

| Field | Default | Used in |
|---|---|---|
| `PostLifetimeDays` | `14` | curve |
| `FollowerReachRate` | `0.40` | reach |
| `DiscoveryFlat` | `40.0` | reach |
| `DiscoveryCoefficient` | `22.0` | reach |
| `QualityFloor` | `0.20` | quality mult |
| `QualityGain` | `0.002` | quality mult |
| `RngMin` | `0.85` | rng factor |
| `RngSpan` | `0.30` | rng factor |
| `CurveWeightsPerMille` | `int[14] {210,270,165,110,75,52,36,26,18,13,9,7,5,4}` | day split (must sum to 1000) |
| `FreshnessPenaltiesByLag` | `int[4] {4,3,2,1}` | freshness |
| `TopicHistoryLength` | `8` | freshness |
| `ConversionBaseRate` | `0.10` | followers |
| `ConversionSoftCap` | `5000.0` | followers |
| `ConversionQualityFloor` | `0.60` | followers |
| `ConversionQualityGain` | `0.40` | followers |
| `RealSecondsPerGameDay` | `5.0` | clock |
| `TicksPerGameDay` | `8` | clock |

`BalanceConfigSO.OnValidate` must assert `CurveWeightsPerMille.Length == PostLifetimeDays` and `Sum == 1000`, logging an error otherwise.

### 1.2 `Game.Core` — pure mirrors

Core never sees a ScriptableObject. `Game.Data` provides `ToCore()` mappers producing plain structs so tests can construct balance data without assets:

```
readonly struct TopicDef { string Id; float AudienceScale; float FreshnessResistance; }
sealed class BalanceConfig { /* same fields as BalanceConfigSO, no Unity types */ }
sealed class CreatorProfile { /* same fields as CreatorProfileSO */ }
```

`BalanceConfig.Default()` is a static factory returning the table above — tests use it directly.

### 1.3 `ContentPiece` (Game.Core, mutable runtime model)

```
int    PostIndex               // 0-based ordinal, drives the per-post seed
string TopicId
int    Creativity, Freshness, Visuals   // each 1..10
int    ScoreSum                          // C+F+V, 3..30
double RngFactor                         // pinned draw, kept for debug/replay
int    PublishTickAbsolute
int    TotalLikesTarget
int[]  DailyLikes                        // length 14, sums to TotalLikesTarget
int[]  TickLikes                         // length 14*TicksPerGameDay, sums to TotalLikesTarget
int    LikesSoFar
int    FollowersGained
double PendingFollowerFraction
int    DaysCompleted                     // 0..14
bool   IsComplete => DaysCompleted >= 14
```

Both arrays are computed **once at publish time** (fully deterministic, no per-tick RNG). Nothing is randomised after publish.

### 1.4 `GameState` (Game.Core, save-ready POCO)

```
int          SchemaVersion    // = 1
int          Seed
int          Followers
int          NextPostIndex
int          ClockTotalTicks
List<string> RecentTopicIds   // most-recent-FIRST, capped at TopicHistoryLength
List<ContentPiece> Posts      // all posts, active and complete
```

No `Dictionary`, no Unity types, no interfaces, all fields public and concrete — this is what makes `JsonUtility`/`System.Text.Json` bolt on later without a rewrite. v0 constructs it in memory and throws it away.

### 1.5 Determinism / seeding

`System.Random` is not guaranteed stable across runtimes. Implement `DeterministicRng` in `Game.Core` as a splitmix64 struct:

```
struct DeterministicRng {
    ulong _state;
    DeterministicRng(ulong seed);
    ulong NextULong();   // state += 0x9E3779B97F4A7C15;
                         // z = state; z = (z ^ (z>>30)) * 0xBF58476D1CE4E5B9;
                         // z = (z ^ (z>>27)) * 0x94D049BB133111EB;
                         // return z ^ (z>>31);
    double NextDouble(); // (NextULong() >> 11) * (1.0 / 9007199254740992.0)  -> [0,1)
}
```

Per-post stream:
```
ulong postSeed = (ulong)state.Seed * 0x9E3779B97F4A7C15UL
               + (ulong)(postIndex + 1) * 0xD1B54A32D192ED03UL;
```

**Fixed draw order per post — never reorder, it breaks every saved seed:**
1. `u1` → Creativity triangular part A
2. `u2` → Creativity triangular part B
3. `u3` → Visuals triangular part A
4. `u4` → Visuals triangular part B
5. `u5` → like-curve RNG factor

Freshness consumes no randomness.

---

## 2. Score generation

`ScoreGenerator` (Game.Core), stateless, all inputs explicit:

```
ScoreTriple Generate(GameState state, TopicDef topic, CreatorProfile profile,
                     BalanceConfig cfg, ref DeterministicRng rng)
```

### 2.1 Creativity & Visuals — triangular around baseline

```
tri   = u_a + u_b - 1.0            // (-1, 1), mode 0, symmetric
raw   = baseline + variance * tri
score = clamp( round_half_away(raw), 1, 10 )
```

With `CreativityBaseline 6.0`, `VisualsBaseline 5.6`, `Variance 4.0`:
- Creativity `raw ∈ (2.0, 10.0)` → scores 2–10, mode 6.
- Visuals `raw ∈ (1.6, 9.6)` → scores 2–10, mode 6 (5.6 rounds up).
- P(score ≥ 9) per stat ≈ 7% (tail of triangular: `(1−t)²/2` with `t = 0.625`). A 9 feels rare and earned; a 2 or 3 is an equally rare bad night.

Worked examples (round half away from zero):

| `u_a` | `u_b` | `tri` | Creativity raw | Creativity | Visuals raw | Visuals |
|---|---|---|---|---|---|---|
| 0.50 | 0.50 | 0.00 | 6.00 | **6** | 5.60 | **6** |
| 0.90 | 0.85 | 0.75 | 9.00 | **9** | 8.60 | **9** |
| 0.10 | 0.20 | −0.70 | 3.20 | **3** | 2.80 | **3** |
| 0.99 | 0.99 | 0.98 | 9.92 | **10** | 9.52 | **10** |
| 0.00 | 0.00 | −1.00 | 2.00 | **2** | 1.60 | **2** |

### 2.2 Freshness — deterministic topic fatigue (the v0 strategy layer)

Freshness uses **no RNG**. It reads `GameState.RecentTopicIds` (most-recent-first) *before* the new post is appended:

```
penaltyRaw = 0
for lag in 1..4:
    if RecentTopicIds[lag-1] == topic.Id:
        penaltyRaw += FreshnessPenaltiesByLag[lag-1]     // 4, 3, 2, 1
penalty   = round_half_away( penaltyRaw * topic.FreshnessResistance )
Freshness = clamp( 10 - penalty, 1, 10 )
```

After the post is created, `RecentTopicIds.Insert(0, topic.Id)` and trim to `TopicHistoryLength`.

Worked sequence (all resistances 1.00):

| # | Topic | History before (recent→old) | penalty | **Freshness** |
|---|---|---|---|---|
| 1 | Gaming | — | 0 | **10** |
| 2 | Gaming | G | 4 | **6** |
| 3 | Gaming | G,G | 4+3=7 | **3** |
| 4 | Gaming | G,G,G | 4+3+2=9 | **1** |
| 5 | Gaming | G,G,G,G | 4+3+2+1=10 → clamp | **1** |
| 6 | Cooking | G,G,G,G,G | 0 | **10** |
| 7 | Gaming | C,G,G,G,G | 0+3+2+1=6 | **4** |
| 8 | Cooking | G,C,G,G,G | 0+3=3 | **7** |
| 9 | Fitness | C,G,C,G,G | 0 | **10** |
| 10 | Gaming | F,C,G,C,G | 0+0+2+0=2 | **8** |

Design payoff: perfect 3-topic rotation settles at **Freshness 8**; spamming one topic bottoms out at **1**. Legible, teachable, no dice.

---

## 3. Like curve

`LikeCurve` (Game.Core), pure static functions.

### 3.1 Formulas

```
S  = Creativity + Freshness + Visuals                      // 3..30

QualityMultiplier
M  = QualityFloor + QualityGain * S^2
   = 0.20 + 0.002 * S^2                                    // 0.218 .. 2.000

Reach
R  = followers * FollowerReachRate
   + AudienceScale * ( DiscoveryFlat + DiscoveryCoefficient * sqrt(followers) )
   = followers * 0.40 + AudienceScale * ( 40 + 22 * sqrt(followers) )

RngFactor
X  = RngMin + RngSpan * u5 = 0.85 + 0.30 * u5              // [0.85, 1.15), mean 1.00

Total
T  = max( 1, (int)round_half_away( M * R * X ) )
```

`followers` is snapshotted **at publish time** and never re-read.

### 3.2 Day split — integer largest-remainder (exact, no float drift)

```
weights = {210,270,165,110,75,52,36,26,18,13,9,7,5,4}      // per mille, sums to 1000
for i in 0..13:
    exact_i = T * weights[i] / 1000.0
    day_i   = floor(exact_i)
    rem_i   = exact_i - day_i
leftover = T - sum(day_i)
distribute leftover, one unit each, to days ordered by rem DESC, ties broken by LOWER day index
```

Guarantees `sum(DailyLikes) == T` exactly, for every `T`. Shape: day 2 is the peak (27%), days 1–3 carry 64.5% of lifetime likes, day 14 is 0.4% — visibly near zero.

### 3.3 Tick split (see §5)

Each day's integer total is split across `TicksPerGameDay = 8` ticks with **equal weights (125 per mille each)** using the same largest-remainder routine (ties → lower tick index). `sum(TickLikes) == sum(DailyLikes) == T`.

### 3.4 Worked examples — FOR HUMAN FEEL APPROVAL

All four pin **`u5 = 0.5` → `X = 1.000`** and **`AudienceScale = 1.00` (Cooking)**. These are the implementer's unit-test fixtures; every integer below is exact.

**Derivations**

| Ex | Followers | Scores | S | M | R | `M·R·X` | **T** |
|---|---|---|---|---|---|---|---|
| A | 100 | 9/9/9 | 27 | 0.20+0.002·729 = **1.658** | 40 + (40+220) = **300** | 497.400 | **497** |
| B | 100 | 4/4/4 | 12 | 0.20+0.002·144 = **0.488** | **300** | 146.400 | **146** |
| C | 10,000 | 9/9/9 | 27 | **1.658** | 4000 + (40+2200) = **6240** | 10345.920 | **10346** |
| D | 10,000 | 4/4/4 | 12 | **0.488** | **6240** | 3045.120 | **3045** |
| E | 1,000 | 7/7/7 | 21 | 0.20+0.002·441 = **1.082** | 400 + (40+695.7011) = **1135.7011** | 1228.8286 | **1229** |

---

**Example A — 100 followers, Creativity 9 / Freshness 9 / Visuals 9**

| Day | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Likes | **104** | **134** | **82** | **55** | **37** | **26** | **18** | **13** | **9** | **6** | **4** | **4** | **3** | **2** |
| Cumulative | 104 | 238 | 320 | 375 | 412 | 438 | 456 | 469 | 478 | 484 | 488 | 492 | 495 | **497** |

*Leftover 8 went to days 14, 9, 8, 7, 6, 4, 13, 12 (remainders .988 .946 .922 .892 .844 .670 .485 .479).*

---

**Example B — 100 followers, 4 / 4 / 4**

| Day | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Likes | **31** | **39** | **24** | **16** | **11** | **8** | **5** | **4** | **3** | **2** | **1** | **1** | **1** | **0** |
| Cumulative | 31 | 70 | 94 | 110 | 121 | 129 | 134 | 138 | 141 | 143 | 144 | 145 | 146 | **146** |

*Leftover 7 → days 5, 10, 8, 13, 1, 9, 6.*

---

**Example C — 10,000 followers, 9 / 9 / 9**

| Day | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| Likes | **2173** | **2793** | **1707** | **1138** | **776** | **538** | **373** |
| Cumulative | 2173 | 4966 | 6673 | 7811 | 8587 | 9125 | 9498 |

| Day | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|
| Likes | **269** | **186** | **135** | **93** | **72** | **52** | **41** |
| Cumulative | 9767 | 9953 | 10088 | 10181 | 10253 | 10305 | **10346** |

*Leftover 7 → days 8, 6, 5, 13, 1, 10, 7.*

---

**Example D — 10,000 followers, 4 / 4 / 4**

| Day | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| Likes | **640** | **822** | **503** | **335** | **228** | **158** | **110** |
| Cumulative | 640 | 1462 | 1965 | 2300 | 2528 | 2686 | 2796 |

| Day | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|
| Likes | **79** | **55** | **40** | **27** | **21** | **15** | **12** |
| Cumulative | 2875 | 2930 | 2970 | 2997 | 3018 | 3033 | **3045** |

*Leftover 6 → days 4, 9, 7, 10, 1, 3.*

---

**Example E (mid-tier bonus) — 1,000 followers, 7 / 7 / 7**

| Day | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Likes | **258** | **332** | **203** | **135** | **92** | **64** | **44** | **32** | **22** | **16** | **11** | **9** | **6** | **5** |
| Cumulative | 258 | 590 | 793 | 928 | 1020 | 1084 | 1128 | 1160 | 1182 | 1198 | 1209 | 1218 | 1224 | **1229** |

*Leftover 7 → days 10, 8, 14, 6, 2, 3, 12.*

**Feel summary for approval:** a perfect post at 100 followers earns ~5× your follower count in likes (497) — a real win, not a viral explosion. The same post at 10k earns ~1× follower count (10,346) — 21× bigger in absolute terms, which is what a tycoon player wants to see, while the engagement *rate* falls the way real accounts do. A bad post is ~3.4× worse than a great one at any size. Day 14 always trickles to 0–41 likes, so "it's over" is unmistakable.

---

## 4. Follower conversion

`FollowerConversion` (Game.Core). Runs **once per completed post-day**, not per tick.

```
qualityBonus = ConversionQualityFloor + ConversionQualityGain * (S / 30.0)
             = 0.60 + 0.40 * (S / 30.0)                       // 0.64 .. 1.00

rate(f)      = ConversionBaseRate * ConversionSoftCap / (ConversionSoftCap + f)
             = 0.10 * 5000 / (5000 + f)   ==  500 / (5000 + f)

per completed day d, evaluated in exactly this order:
    piece.PendingFollowerFraction += DailyLikes[d] * rate(state.Followers) * qualityBonus
    gained = (int)floor(piece.PendingFollowerFraction)
    piece.PendingFollowerFraction -= gained
    piece.FollowersGained += gained
    state.Followers        += gained
    if gained > 0 -> raise FollowersChanged(state.Followers, gained)
```

The fractional accumulator is per-post, so long thin tails still eventually convert and nothing is lost to rounding. `state.Followers` is re-read each day, so growth self-throttles inside a single post's life.

### Worked examples (single post in isolation, no overlap)

**Small — 100 followers, 9/9/9 (Example A likes), `qualityBonus = 0.96`**

| Day | Likes | rate·QB | Δpending | pending after | **+Followers** | Followers |
|---|---|---|---|---|---|---|
| 1 | 104 | 0.09411765 | 9.78824 | 0.78824 | 9 | 109 |
| 2 | 134 | 0.09395186 | 12.58955 | 0.37778 | 13 | 122 |
| 3 | 82 | 0.09371339 | 7.68450 | 0.06228 | 8 | 130 |
| 4 | 55 | 0.09356725 | 5.14620 | 0.20848 | 5 | 135 |
| 5 | 37 | 0.09347613 | 3.45862 | 0.66710 | 3 | 138 |
| 6 | 26 | 0.09342156 | 2.42896 | 0.09606 | 3 | 141 |
| 7 | 18 | 0.09336705 | 1.68061 | 0.77667 | 1 | 142 |
| 8 | 13 | 0.09334889 | 1.21354 | 0.99020 | 1 | 143 |
| 9 | 9 | 0.09333074 | 0.83998 | 0.83018 | 1 | 144 |
| 10 | 6 | 0.09331260 | 0.55988 | 0.39005 | 1 | 145 |
| 11 | 4 | 0.09329446 | 0.37318 | 0.76323 | 0 | 145 |
| 12 | 4 | 0.09329446 | 0.37318 | 0.13641 | 1 | 146 |
| 13 | 3 | 0.09327633 | 0.27983 | 0.41624 | 0 | 146 |
| 14 | 2 | 0.09327633 | 0.18655 | 0.60279 | 0 | 146 |

**Total: +46 followers (100 → 146, +46.0%)**

**Small dud — 100 followers, 4/4/4 (Example B likes), `qualityBonus = 0.76`**

Daily gains: `2, 3, 2, 1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0` → **total +10 (100 → 110, +10.0%)**

> Implementer note: on day 3 the pending accumulator lands at `2.001031` — floor 2. Evaluate the expression in the exact order written above; do not pre-multiply or reorder terms.

**Medium — 1,000 followers, 7/7/7 (Example E likes), `qualityBonus = 0.88`**

Daily gains: `18, 25, 14, 10, 7, 5, 3, 2, 2, 1, 1, 0, 1, 0` → **total +89 (1000 → 1089, +8.9%)**

**Large — 10,000 followers, 9/9/9 (Example C likes), `qualityBonus = 0.96`**

| Day | Likes | +Followers | Followers |
|---|---|---|---|
| 1 | 2173 | 69 | 10069 |
| 2 | 2793 | 89 | 10158 |
| 3 | 1707 | 54 | 10212 |
| 4 | 1138 | 36 | 10248 |
| 5 | 776 | 24 | 10272 |
| 6 | 538 | 17 | 10289 |
| 7 | 373 | 12 | 10301 |
| 8 | 269 | 8 | 10309 |
| 9 | 186 | 6 | 10315 |
| 10 | 135 | 5 | 10320 |
| 11 | 93 | 2 | 10322 |
| 12 | 72 | 3 | 10325 |
| 13 | 52 | 1 | 10326 |
| 14 | 41 | 2 | 10328 |

**Total: +328 followers (10,000 → 10,328, +3.28%)**

**Diminishing-returns check:** +46.0% @ 100 → +8.9% @ 1k → +3.28% @ 10k on an identical-quality post. No runaway. The single tuning knob if it feels too slow late is `ConversionSoftCap`.

---

## 5. Game clock

`GameClock` (Game.Core) — the one authoritative time source. Nothing else calls `Time.deltaTime` for simulation.

```
sealed class GameClock {
    double RealSecondsPerGameDay { get; }   // 5.0
    int    TicksPerGameDay       { get; }   // 8
    double RealSecondsPerTick    => RealSecondsPerGameDay / TicksPerGameDay;  // 0.625
    int    TotalTicks            { get; }   // monotonic since run start
    int    CurrentDay            => TotalTicks / TicksPerGameDay;
    bool   IsPaused              { get; set; }
    float  Speed                 { get; set; }  // 1.0 in v0; field exists for 2x/4x later

    void Advance(double realDeltaSeconds);
    event Action<int> Ticked;       // absolute tick index
    event Action<int> DayAdvanced;  // absolute day index
}
```

`Advance` accumulates `realDeltaSeconds * Speed` when unpaused and drains the accumulator in a `while` loop, so a frame hitch produces multiple ticks rather than losing time. Cap at 64 ticks per call to bound a worst-case stall (unreachable in v0; free insurance for offline catch-up later).

**Timing target:** `5.0 s/day × 14 days = 70 real seconds` for a full curve — inside the 60–90 s window. Because 64.5% of likes land in days 1–3, the first ~15 seconds are the exciting part, which is exactly the intended shape.

**Tick granularity:** 0.625 s per tick, 112 ticks per post lifetime. Each day's integer like total is pre-split across its 8 ticks at publish time (equal weights + largest remainder, ties → lower tick index), so `TickLikes` is fixed and replayable. Examples:
- Example A day 1 = 104 likes → `13,13,13,13,13,13,13,13`.
- Example A day 14 = 2 likes → `1,1,0,0,0,0,0,0` (all remainders tie at .25; the two lowest indices win).
- Example C day 2 = 2793 likes → floors of 349.125 → `349×8 = 2792`, leftover 1 → tick 1 → `350,349,349,349,349,349,349,349`.

Presentation additionally lerps the *displayed* counter between ticks so the number is always in motion; the simulated value only changes on ticks.

**Overlapping posts.** `PostSimulator` (Game.Core) subscribes to `GameClock.Ticked` and, on every tick, iterates active posts **in ascending `PublishTickAbsolute`, ties broken by ascending `PostIndex`** — a fixed order, so concurrency is deterministic. For each active post:

```
age = clock.TotalTicks - piece.PublishTickAbsolute      // 1-based after the publish tick
if age > 14 * TicksPerGameDay: mark complete, skip
likes = piece.TickLikes[age - 1]
piece.LikesSoFar += likes
raise PostLikesTicked(piece.PostIndex, likes, piece.LikesSoFar)
if age % TicksPerGameDay == 0:
    d = age / TicksPerGameDay - 1                        // 0-based day just finished
    piece.DaysCompleted = d + 1
    FollowerConversion.ApplyDay(state, piece, d)         // may raise FollowersChanged
    raise PostDayAdvanced(piece.PostIndex, d + 1, piece.DailyLikes[d])
    if piece.DaysCompleted == 14: raise PostCompleted(...)
```

The clock **never pauses during the create/preview flow** — that's what makes overlapping curves happen naturally while the player picks their next topic. Global `IsPaused` exists for app-background handling only.

---

## 6. Screen flow + view models

### 6.1 Flow states

Use `state-machine-architect`. States in `Game.Presentation`: `HomeState → TopicSelectState → CreatingState → ScorePreviewState → HomeState`. There is no separate "feed" screen — the live feed is the lower half of Home, so the follower count and running posts are visible the whole time.

| From | Trigger | To |
|---|---|---|
| Home | tap `Create Content` | TopicSelect |
| TopicSelect | tap a topic card | Creating |
| TopicSelect | tap back | Home |
| Creating | 2.5 s elapsed (real time, not game time) | ScorePreview |
| ScorePreview | tap `Post` | Home (post published, feed card added) |

Scores are generated **on entry to CreatingState** (so the preview reads a value that already exists); the `ContentPiece` is only published — and `PublishTickAbsolute` stamped — on the `Post` tap.

### 6.2 Screens & UXML documents

`Assets/_Game/UI/` — one `.uxml` + `.uss` per screen, portrait-only, single `UIDocument` with a screen-swap container. **UI Toolkit confirmed** (no UGUI anywhere); tradeoff acknowledged: worse out-of-box sprite-animation support than UGUI, which is why the character/room are a single `VisualElement` background-image swap rather than an Animator.

| Screen | Elements | Binds to |
|---|---|---|
| `HudBar` (persistent overlay, top safe area) | avatar chip, follower count, active-post pip | `HudViewModel` |
| `HomeScreen` | room bg, character idle sprite, `Create Content` CTA (bottom safe area), scrollable live-feed list | `HomeViewModel` |
| `TopicSelectScreen` | 3 topic cards (icon, name, accent, freshness chip), back | `TopicSelectViewModel` |
| `CreatingScreen` | character in creating pose, progress bar, flavor line | `CreatingViewModel` |
| `ScorePreviewScreen` | card with 3 score rows (label + 1–10 pips + number), overall label, `Post` CTA | `ScorePreviewViewModel` |
| Feed row (`PostCardView`, pooled) | topic icon + accent, score triple, big like counter, `Day n/14` chip, progress bar | `PostCardViewModel` |

### 6.3 View models (`mvvm-binding-system`, `INotifyPropertyChanged` or equivalent observable fields)

```
HudViewModel          : Followers:int, FollowersFormatted:string ("1.2K"), LastDelta:int, ActivePostCount:int
HomeViewModel         : CharacterPose:enum{IdleA,IdleB,IdleC}, CanCreate:bool, Feed:ObservableList<PostCardViewModel>
TopicSelectViewModel  : Options:IReadOnlyList<TopicOptionVM>
TopicOptionVM         : TopicId, DisplayName, Icon:Sprite, AccentColor, PredictedFreshness:int, FreshnessLabel:string
CreatingViewModel     : Pose:enum{Filming,Editing,Celebrating}, Progress:float(0..1), TopicName
ScorePreviewViewModel : TopicName, TopicIcon, Creativity:int, Freshness:int, Visuals:int, OverallLabel:string
PostCardViewModel     : PostIndex, TopicName, TopicIcon, AccentColor, Creativity, Freshness, Visuals,
                        DisplayLikes:int (lerped), DayIndex:int(1..14), Progress:float, IsComplete:bool
```

`OverallLabel` from `S`: 3–9 `Rough`, 10–15 `Okay`, 16–21 `Solid`, 22–26 `Great`, 27–30 `Banger`.

**Recommended (cuttable) UX addition:** show `PredictedFreshness` as a chip on the topic cards (`Fresh` for 9–10, `Warm` for 5–8, `Overdone` for 1–4). Freshness is fully deterministic pre-roll, so this costs nothing and it is the only way a v0 player will learn the rotation mechanic without a tutorial. If the human prefers the score card to be the sole reveal, drop the chip — no code impact beyond hiding the element.

### 6.4 Event list

Plain C# events on a `SimulationFacade` in `Game.Core` (or an `EventBus` per `event-bus-system` — same signatures either way). **Core never references Presentation.**

| Event | Payload | Consumers |
|---|---|---|
| `PostPublished` | `ContentPiece` | Home feed (spawn pooled card), juice burst |
| `LikesTicked` | `postIndex, likesThisTick, postTotalLikes` | `PostCardViewModel`, heart-popup pool |
| `PostDayAdvanced` | `postIndex, postDay(1..14), likesThatDay` | `Day n/14` chip, progress bar |
| `PostCompleted` | `postIndex, totalLikes, totalFollowersGained` | card dims / "wrapped" state |
| `FollowersChanged` | `newTotal, delta` | `HudViewModel`, count-up + pulse |
| `DayAdvanced` | `absoluteDay` | debug HUD only in v0 |
| `ClockTicked` | `absoluteTick` | internal; presentation should prefer the higher-level events |

Juice minimums (`juice-game-feel`, `object-pooling-system`): follower counter counts up over 0.4 s with an ease-out and a scale pulse on delta; heart popups pooled (prewarm 32, hard cap 12 concurrent regardless of like magnitude — a 2793-like tick must not spawn 2793 objects); score card rows reveal staggered 80 ms apart. Zero per-frame allocations from counters and popups.

---

## 7. Asset request list — for `blender-artist`

**Render contract (overrides the default FBX contract):** Blender, orthographic camera, transparent-background PNG (RGBA, straight alpha, no premultiplied halos), one shared light rig reused across every render so sprites match, flat/low-poly shading, rendered at 2× the target display size. Deliver to `Assets/_Game/Art/Sprites/`. Naming: `spr_<subject>_<state>.png`.

| # | File | Purpose | Resolution (@2x) | Notes |
|---|---|---|---|---|
| 1 | `spr_character_idle_a.png` | Home screen resting pose | 1024 × 1024 | Character occupies ~1/3 of a 2796-tall portrait frame. Consistent pivot across all character renders. |
| 2 | `spr_character_idle_b.png` | Idle loop frame 2 | 1024 × 1024 | Subtle breath/blink delta from `_a`; identical camera & pivot. |
| 3 | `spr_character_idle_c.png` | Idle loop frame 3 (optional) | 1024 × 1024 | Ship 2 minimum, 3 preferred. |
| 4 | `spr_character_creating_filming.png` | Creating moment pose 1 | 1024 × 1024 | Phone/camera up, facing viewer. |
| 5 | `spr_character_creating_editing.png` | Creating moment pose 2 | 1024 × 1024 | Hunched at desk/laptop. |
| 6 | `spr_character_creating_celebrating.png` | Score-preview / small-win pose | 1024 × 1024 | Arms up, used on `PostPublished`. |
| 7 | `spr_room_bg.png` | Home + creating background | 1290 × 2796 | Native modern-iPhone portrait. Keep the top 220 px and bottom 260 px visually quiet — HUD bar and CTA sit there. Composition must read with the character centred at ~55% height. |
| 8 | `spr_icon_gaming.png` | Topic icon | 256 × 256 | Must read at 128 px. Single silhouette, no fine detail. |
| 9 | `spr_icon_cooking.png` | Topic icon | 256 × 256 | Same. |
| 10 | `spr_icon_fitness.png` | Topic icon | 256 × 256 | Same. |
| 11 | `spr_fx_heart.png` | Pooled like-burst popup | 128 × 128 | Solid shape, tintable in UI Toolkit (render white/light so it can be coloured). |
| 12 | *Contact sheet* (not shipped) | Approval artifact | any | Character + room composited, plus the 3 icons at 128 px, so the human can approve cohesion in one image. |

Import settings for the implementer (`asset-import-pipeline`): Texture Type `Sprite (2D and UI)`, Mesh Type `Full Rect`, Generate Mip Maps **off**, Filter Mode `Bilinear`, Compression `ASTC 6×6` for Android/iOS, Max Size 2048, `sRGB` on, pivot centre-bottom for character sprites.

---

## Test cases (EditMode, `Game.Tests`)

Write these **before** any implementation; they are the contract.

**RNG / determinism**
1. `DeterministicRng` with seed 42 produces the same first 10 `NextDouble()` values across two instances.
2. `NextDouble()` over 10,000 draws stays within `[0, 1)`.
3. Same `GameState.Seed` + same topic sequence → byte-identical `DailyLikes` arrays for all posts (run the whole loop twice, compare).

**Score generation**
4. `tri` table from §2.1: five `(u_a, u_b)` pairs → exact Creativity/Visuals integers.
5. Scores always clamp to `[1, 10]` across 10,000 seeded draws.
6. Freshness sequence from §2.2 rows 1–10 → `10, 6, 3, 1, 1, 10, 4, 7, 10, 8`.
7. `FreshnessResistance = 0.5` with lag-1 repeat → penalty `round(4 × 0.5) = 2` → Freshness 8.
8. Freshness consumes zero RNG: generating a score with an identical rng state twice yields identical Creativity/Visuals regardless of topic history.

**Like curve**
9. `M(27) == 1.658`, `M(12) == 0.488`, `M(30) == 2.0`, `M(3) == 0.218` (tolerance 1e-9).
10. `R(100, scale 1.0) == 300`, `R(10000, scale 1.0) == 6240`, `R(1000, scale 1.0) ≈ 1135.7011` (1e-4).
11. `T` for Examples A–E: `497, 146, 10346, 3045, 1229` with `u5 = 0.5`.
12. **Full 14-day array equality** for Examples A, B, C, D, E against the tables in §3.4.
13. `sum(DailyLikes) == T` for `T` in `{1, 2, 7, 99, 146, 497, 1229, 3045, 10346, 999999}`.
14. `sum(TickLikes) == T` for the same set; `TickLikes.Length == 112`.
15. Tick split of day 14 in Example A (`2` likes) → `{1,1,0,0,0,0,0,0}`.
16. Tick split of day 2 in Example C (`2793`) → `{350,349,349,349,349,349,349,349}`.
17. `T` never drops below 1 (scores 1/1/1 at 0 followers).
18. Day 14 likes ≤ 1% of `T` for all five examples (the "it's over" guarantee).

**Follower conversion**
19. Example A → per-day gains `9,13,8,5,3,3,1,1,1,1,0,1,0,0`; total `46`; final followers `146`.
20. Example B → total `10`; final `110`.
21. Example E (1000, 7/7/7) → per-day `18,25,14,10,7,5,3,2,2,1,1,0,1,0`; total `89`; final `1089`.
22. Example C (10000, 9/9/9) → per-day `69,89,54,36,24,17,12,8,6,5,2,3,1,2`; total `328`; final `10328`.
23. `rate(0) == 0.10`, `rate(5000) == 0.05`, `rate(45000) == 0.01`.
24. `qualityBonus(30) == 1.0`, `qualityBonus(3) == 0.64`, `qualityBonus(12) == 0.76`.
25. Fractional carry: a post whose every day yields `< 1` follower still eventually converts (assert `FollowersGained > 0` for a 14-day drip of 0.3/day).

**Clock**
26. `Advance(5.0)` at 1× → `TotalTicks == 8`, `CurrentDay == 1`, `DayAdvanced` fired once.
27. `Advance(0.3)` twice → 0 ticks then 0 ticks then 1 tick at 0.9 total (accumulator does not lose remainder).
28. `Advance(70.0)` in one call → 112 ticks fired (subject to the 64-tick cap → assert 64 and remainder retained, or assert the cap is configurable and disabled in the test).
29. `IsPaused = true` → `Advance(10.0)` fires nothing; unpausing does not retroactively fire.

**Overlap**
30. Publish post A at tick 0 and post B at tick 20; at tick 30, A is on day 3 (age 30) and B on day 1 (age 10); both received likes on tick 30; `FollowersChanged` deltas applied in publish order.
31. Publishing a second post mid-curve does not alter the first post's remaining `DailyLikes` array (snapshot immutability).

**Data**
32. `TopicCatalogSO` with a 4th `TopicSO` dragged in exposes 4 `TopicOptionVM`s with no code change (EditMode test constructing a catalog with 4 entries).
33. `BalanceConfigSO.CurveWeightsPerMille` sums to 1000 and has length `PostLifetimeDays`.

---

## Implementation order

Each step leaves the project compiling and green.

1. **Core primitives.** `DeterministicRng`, `MathUtil.RoundHalfAway`, `LargestRemainder.Split(int total, int[] weightsPerMille)`. Tests 1, 2, 13.
2. **Core balance types.** `BalanceConfig` (+ `Default()`), `TopicDef`, `CreatorProfile`, `ScoreTriple`. No behaviour.
3. **`GameState` + `ContentPiece`** POCOs. No behaviour.
4. **`ScoreGenerator`.** Tests 4–8.
5. **`LikeCurve`.** Tests 9–18 — this is the gate for Checkpoint A approval numbers.
6. **`FollowerConversion`.** Tests 19–25.
7. **`GameClock`.** Tests 26–29.
8. **`PostSimulator` + `SimulationFacade`** (events). Tests 3, 30, 31.
9. **`Game.Data` SOs + `ToCore()` mappers**, author the 3 topic assets + catalog + configs. Tests 32, 33. **Phase 2 gate: all green, `Game.Core` still `noEngineReferences: true`.**
10. **Presentation shell.** `UIDocument`, screen container, flow state machine, HUD bar with follower count. Placeholder rectangles for art.
11. **Screens + view models**, MVVM bindings, pooled feed cards.
12. **Art wiring** (after Checkpoint B): sprite import, character pose swaps, room bg, topic icons.
13. **Juice pass:** count-up, heart pool, staggered score reveal, portrait verification at 19.5:9 and 4:3.
14. **Feel tuning:** `RealSecondsPerGameDay` only. Do not touch curve weights without re-running the approved tables past the human.

## Out of scope

Money, sponsorships, ad revenue, upgrades, gear, staff, multiple platforms, save/load persistence, offline catch-up, audio, tutorial, notifications, reroll/boost, character customization, trends, 2×/4× speed UI (the `Speed` field exists but is fixed at 1.0), localisation, analytics.

## Open decision for the human

Everything needed to build is specified. The one judgement call defaulted to "include": **should the topic-select cards show a freshness hint chip (`Fresh` / `Warm` / `Overdone`) before the player commits?** It makes the only strategy layer in v0 legible without a tutorial, but it removes the surprise from one of the three numbers on the score card. Default in this spec is to include it; say the word and it's a one-element deletion.
