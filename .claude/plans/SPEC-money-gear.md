<!-- Spec authored by unity-game-architect 2026-08-23; orchestrator-saved verbatim (architect has no Write). §3 is the human-gate artifact. -->


# SPEC: Money & Gear — Stage 2 item 1

*Architect spec for `PLAN-mechanics-campaign.md` Stage 2 item 1. Authored against the real code as of 2026-08-23 (150 EditMode tests green, save schema v1 shipped). **§3 is the human-gate artifact** — approve it before any code.*

---

## 0. Verified facts from the code (everything below is built on these, not on guesses)

| Fact | Source | Consequence |
|---|---|---|
| `M(S) = 0.20 + 0.002·S²`, `R(F,a) = 0.40F + a(40 + 22√F)`, `X ∈ [0.85,1.15]` mean 1.0, `T = max(1, round(M·R·X))` | `Core/LikeCurve.cs`, `Core/BalanceConfig.Default()` | Likes are already sub-linear in F at low F, linear at high F |
| `R(100,1.0)=300`, `R(1000,1.0)=1135.7011`, `R(10000,1.0)=6240` | `Tests/LikeCurveTests.cs` (asserted) | Table §3 uses these exact numbers |
| Scores are **RNG-generated, not player-allocated**. `ComputeTriangularScore(uA,uB,baseline,variance)`: `tri=uA+uB−1`, `raw=baseline+variance·tri`, `round half away`, `clamp(1,10)` | `Core/ScoreGenerator.cs`, `Presentation/ViewModels/CreatingViewModel.cs` (no sliders exist) | **The brief's "must not trivialize the sliders" maps today to "must not collapse the score RNG spread."** Gear that made scores deterministic would delete the only variance in the loop |
| `CreatorProfile`: StartingFollowers 100, CreativityBaseline 6.0, VisualsBaseline 5.6, **single shared** `ScoreVariance` 4.0 | `Data/CreatorProfile.asset` | Per-axis variance requires an additive Core change (§4.4) |
| Freshness = `10 − round(Σ penalty[lag]·topic.FreshnessResistance)`, penalties by position `[4,3,2,1]`; only **3 topics exist** | `Core/ScoreGenerator.ComputeFreshness`, `Data/Topics/*` | Strict 3-topic rotation puts the repeat at position 2 → penalty 2 → **Freshness 8 in steady state**. Typical `ScoreSum ≈ 6+8+6 = 20`, and `M(20) = 1.000` exactly |
| `FollowerConversion.ApplyDay` runs **once per completed post-day** inside `PostSimulator.OnTicked` at `age % TicksPerGameDay == 0`, using a float carry `PendingFollowerFraction` | `Core/PostSimulator.cs:63-77` | The day boundary is a proven, tested credit point — reuse it |
| `LargestRemainder.Split` ties break to **lower index** | `Core/LargestRemainder.cs:43` | §2.4 worked example depends on this |
| Save v1: envelope `{schemaVersion, savedAtUnixMs, ticksPerGameDay, state}`; `SaveService.CurrentSchemaVersion = 1`; hard rules H1–H8, soft rules S1–S8; `Load` **never throws**; migrations operate on the JSON node tree and are **config-free** | `Core/Saves/*`, `SPEC-save-load.md` §4, §6 | §5 mirrors this exactly |
| Existing SO catalog pattern: `TopicSO.ToCore()` → pure `TopicDef`; `TopicCatalogSO` holds `List<TopicSO>` and is "the only place the game learns which topics exist" | `Data/TopicSO.cs`, `Data/TopicCatalogSO.cs` | §4.1 clones it |
| `GameBootstrap` owns `Profile`/`Config`/`SaveService`; `NewGameFactory.CreateFreshState(seed, profile)` builds new-game state | `Presentation/GameBootstrap.cs`, `NewGameFactory.cs` | Both need additive changes only |

---

## 1. Goal

The player earns money from the attention their posts get, and spends it on gear that visibly upgrades the room and measurably improves the posts they make next. Cash ticks up alongside likes, one payout per in-game day, so watching a post pay out is its own small reward. By roughly the third post the shop has something they can afford; by the fifth they can afford one of two things but not both, and that choice is the first real decision the game asks them to make. Gear never makes posts a sure thing — it raises the floor and the average, and the two "consistency" lines deliberately trade a little peak for a lot of floor.

---

## 2. Income

### 2.1 Formula

Money is **integer-only, end to end**. No `float`/`double` ever touches a cash value. The rate is expressed in **micro-dollars per like** (µ$ = 1/1,000,000 of a cash unit), which gives sub-cent precision using `int` arithmetic.

```
RateMicrosPerLike(F) = RateMicrosBase + (int)( (long)RateMicrosBonus * F / (F + RateHalfFollowers) )
```
* Integer division, floor. Monotonic non-decreasing in `F`. Strictly bounded above by `Base + Bonus`.
* **The `(long)` cast is mandatory.** `90000 * F` overflows `int` at `F ≥ 23,861`. An `int` multiply here is a silent, save-corrupting bug at 24K followers.

Per completed post-day, with a per-post integer carry:
```
long micros   = (long)dayLikes * RateMicrosPerLike(followersAtDayStart) + piece.PendingCashMicros;
long cashDay  = micros / 1_000_000;              // floor
piece.PendingCashMicros = (int)(micros % 1_000_000);   // 0 .. 999,999, saved
piece.CashEarned += cashDay;
wallet.Credit(cashDay);
```

`EconomyConfig` defaults (mirrored by `EconomyConfigSO`):

| Field | Value | Meaning |
|---|---|---|
| `StartingCash` | `60` | New-game wallet |
| `RateMicrosBase` | `60_000` | $0.060 per like at 0 followers ($60 RPM) |
| `RateMicrosBonus` | `90_000` | Saturating bonus; hard ceiling $0.150/like ($150 RPM) |
| `RateHalfFollowers` | `4_000` | Followers at which exactly half the bonus is earned |
| `MinScoreVariance` | `0.5` | Floor gear can never push score variance below (§4.4) |

### 2.2 Rationale

* **Follower scaling with diminishing returns.** Two independent mechanisms, both real: (a) the *rate* per like saturates — $0.0622 at 100 followers, $0.0780 at 1K, $0.1243 at 10K, $0.1465 at 100K, asymptote $0.150. A 1000× audience buys only a 2.4× rate. (b) The like curve's discovery term `40 + 22√F` is already sub-linear, so small creators over-earn per follower (3.0 likes/follower at F=100 vs 0.62 at F=10K). Together: total income still grows with audience (correct — the fantasy is "bigger = richer"), but income *per follower* falls by ~5× over the first two orders of magnitude.
* **Why not a cap on income per post?** It would read as punishment and would double-nerf once Stage 4 energy limits post frequency. The saturating rate is invisible-but-felt; a cap is visible-and-resented.
* **Integer determinism.** The per-post `PendingCashMicros` carry means `sum(daily payouts) == floor(totalLikes × rate / 1e6)` exactly when the rate is constant, with zero accumulated drift, and it survives save/load (it is a saved field). Rounding is **floor, always** — the house never rounds in the player's favour, so cash can never exceed what the likes justify. Up to $0.999999 of residue is discarded when a post ends; that is <5% of post #1's income and <0.2% by post 10, and it always biases the pacing table conservative.

### 2.3 When cash is credited — decision

**Per completed post-day, at the existing `PostSimulator.OnTicked` day boundary, immediately *before* `FollowerConversion.ApplyDay` for that same `(piece, day)`.**

Justification:
1. It is an existing, tested insertion point with a proven deterministic iteration order (`_order` sorted by `PublishTickAbsolute`, then `PostIndex`).
2. One payout every 5 real seconds is the right drip for a HUD counter. Per-*tick* (0.625 s) would mean 112 events per post carrying amounts that floor to zero most ticks — all noise, no signal. On-*completion* would mean 70 real seconds of silence after publishing, killing the feedback loop the whole stage is built on.
3. Cash for day *d* is computed from the same frozen `DailyLikes[d]` the follower conversion uses, so a save taken mid-post resumes both systems consistently from one integer index (`DaysCompleted`).
4. **Cash before followers** so the day's rate is priced by the audience the creator had when the day started. This keeps the money math independent of the follower carry, which makes both unit-testable in isolation, and gives the HUD a stable read order.

Purchases are **never** applied retroactively: a published post's `DailyLikes` are frozen at publish, so gear affects the *next* post only. This must be stated in the shop UI copy (item 4).

### 2.4 Worked examples (write these as tests before the code)

**W1 — `RateMicrosPerLike`, five points**

| F | `(long)90000*F / (F+4000)` | Rate (µ$/like) |
|---|---|---|
| 0 | `0 / 4000` = 0 | **60,000** |
| 100 | `9,000,000 / 4,100` = 2,195 (floor of 2195.12) | **62,195** |
| 1,000 | `90,000,000 / 5,000` = 18,000 | **78,000** |
| 4,000 | `360,000,000 / 8,000` = 45,000 | **105,000** ← exact half-saturation identity |
| 10,000 | `900,000,000 / 14,000` = 64,285 (floor of 64285.71) | **124,285** |

**W2 — full post payout at F=100, day by day (the carry proof).**
Typical post, `S=20 → M=1.000`, `X=1.0` → `T = round(1.000 × 300 × 1.0) = 300`.
`SplitDaily(300, weights)` = `[63, 81, 50, 33, 22, 16, 11, 8, 5, 4, 3, 2, 1, 1]` (sum 300 ✓; leftover 6 units go to indices 9,6,7,10,5,2 by descending remainder, ties to lower index).
Rate constant at 62,195 µ$. Carry starts 0.

| Day | likes | micros in | cash | carry out |
|---|---|---|---|---|
| 1 | 63 | 3,918,285 | 3 | 918,285 |
| 2 | 81 | 5,956,080 | 5 | 956,080 |
| 3 | 50 | 4,065,830 | 4 | 65,830 |
| 4 | 33 | 2,118,265 | 2 | 118,265 |
| 5 | 22 | 1,486,555 | 1 | 486,555 |
| 6 | 16 | 1,481,675 | 1 | 481,675 |
| 7 | 11 | 1,165,820 | 1 | 165,820 |
| 8 | 8 | 663,380 | 0 | 663,380 |
| 9 | 5 | 974,355 | 0 | 974,355 |
| 10 | 4 | 1,223,135 | 1 | 223,135 |
| 11 | 3 | 409,720 | 0 | 409,720 |
| 12 | 2 | 534,110 | 0 | 534,110 |
| 13 | 1 | 596,305 | 0 | 596,305 |
| 14 | 1 | 658,500 | 0 | 658,500 |

**Total = $18**, final carry 658,500. Cross-check: `300 × 62,195 = 18,658,500 µ$` → `floor = 18`, `remainder = 658,500` ✓. **60% of the money arrives in the first 3 days** (weights 210+270+165 = 645‰).

**W3 — F=1,000.** `T = round(1.000 × 1135.7011 × 1.0) = 1136`. `1136 × 78,000 = 88,608,000` → **$88**, carry 608,000.

**W4 — F=10,000.** `T = 6240`. `6240 × 124,285 = 775,538,400` → **$775**, carry 538,400.

**W5 — floor boundary.** F=100, a post with `dayLikes = 16` on day 1 and 0 thereafter: `16 × 62,195 = 995,120 < 1,000,000` → **$0 credited, carry 995,120**. Confirms sub-$1 days pay nothing but lose nothing.

---

## 3. ★ THE ECONOMY TABLE — HUMAN GATE ARTIFACT ★

*Approve this before any code is written.*

### 3.A Model and assumptions (stated so the numbers can be audited)

* Typical post = 3-topic rotation → Creativity 6, **Freshness 8**, Visuals 6 → `S = 20` → `M = 1.000` exactly. `X` at its mean 1.0. `audienceScale = 1.0` (topics span 0.95–1.10, so ±10%).
* **Sequential-post model**: publish, let the post fully pay out over 14 game days (70 real seconds), then publish the next. This is the *slowest* honest model — real play overlaps posts and is faster.
* Cash/post shown un-floored (float); the implementation floors, costing <$1/post. Table is therefore ~$0.5/post optimistic and ~2% optimistic on `M` (true `E[M] ≈ 0.979`).
* **No gear effects modelled.** Every purchase raises subsequent income, so the real ramp is faster than this. Table is a conservative floor.
* Posts 1–3 use fresh topics (Freshness 10, `M = 1.133`) → the real first three posts earn ~13% more than shown.

### 3.B Gear prices and static "posts needed" at three follower levels

| Follower level | Likes/post | Rate µ$/like | **Cash/post** | Followers/post |
|---|---|---|---|---|
| **100** (start) | 300 | 62,195 | **$18** | +25 |
| **1,000** | 1,136 | 78,000 | **$88** | +82 |
| **10,000** | 6,240 | 124,285 | **$775** | +180 |

| Line | Tier | Item | Cost | posts @100 | posts @1K | posts @10K |
|---|---|---|---|---|---|---|
| Ring Light | 1 | Clip-On Ring Light | **$120** | 7 | 2 | 1 |
| Mic | 1 | USB Podcast Mic | **$150** | 9 | 2 | 1 |
| Phone | 1 | Refurb Flagship | **$180** | 10 | 3 | 1 |
| PC | 1 | Budget Editing Laptop | **$210** | 12 | 3 | 1 |
| Ring Light | 2 | Studio Softbox Ring | **$480** | 27 | 6 | 1 |
| Mic | 2 | Shotgun Mic + Boom | **$600** | 34 | 7 | 1 |
| Phone | 2 | Pocket Cinema Phone | **$720** | 40 | 9 | 1 |
| PC | 2 | Render Beast PC | **$840** | 47 | 10 | 2 |

*(Static reading: "how long if you were parked at this audience forever." Nobody parks — see 3.C.)*

### 3.C The real ramp from a fresh save (this is the pacing that matters)

Starting cash **$60**, starting followers 100. Per-post income and follower gain recomputed each post.

| Post | Followers at publish | Likes | Cash this post | Cumulative cash earned |
|---|---|---|---|---|
| 1 | 100 | 300 | $18.7 | $18.7 |
| 2 | 125 | 336 | $21.1 | $39.7 |
| 3 | 153 | 373 | $23.6 | $63.4 |
| 4 | 184 | 412 | $26.4 | $89.7 |
| 5 | 218 | 452 | $29.2 | $118.9 |
| 6 | 255 | 493 | $32.2 | $151.2 |
| 8 | 338 | 580 | $38.9 | $225.5 |
| 10 | 435 | 673 | $46.3 | $314.3 |
| 12 | 541 | 771 | $54.6 | $419.2 |
| 15 | 733 | 929 | $68.7 | $610.7 |
| 20 | 1,115 | 1,221 | $97.2 | $1,037 |
| 25 | 1,575 | 1,543 | $131.8 | $1,625 |

**Greedy cheapest-first purchase schedule** (balance = $60 + cumulative − spent):

| # | Item | Cost | Bought at post | Balance after | Gap since last buy |
|---|---|---|---|---|---|
| 1 | Ring Light T1 | $120 | **3** ($123) | $3 | — |
| 2 | Mic T1 | $150 | **8** ($162) | $12 | 5 |
| 3 | Phone T1 | $180 | **12** ($206) | $26 | 4 |
| 4 | PC T1 | $210 | **15** ($217) | $7 | 3 |
| 5 | Ring Light T2 | $480 | **21** ($537) | $57 | 6 |
| 6 | Mic T2 | $600 | **26** ($681) | $81 | 5 |
| 7 | Phone T2 | $720 | **30** ($728) | $8 | 4 |
| 8 | PC T2 | $840 | **35** ($1,051) | $211 | 5 |

### 3.D Pacing requirements — checked

* **Meaningful choice by post ~5.** ✅ At post 5 an un-spent player holds **$178**: affordable = Ring Light ($120) *or* Mic ($150), **not both**, with Phone ($180) one post away. At post 6 ($211) all four T1s are individually affordable and none can be doubled up — the strongest choice beat. A player who bought at post 3 spends posts 4–8 saving toward a three-way choice. Either path presents a real decision at post 5.
* **No instant gratification at post 0.** $60 start vs $120 cheapest item — the shop opens as a visible near-miss, which is the point of a starting balance at all.
* **No dead grinding walls.** ✅ Wall defined as **(a) ≥8 consecutive posts with no newly-affordable item, or (b) any single item costing >10 posts of income at the time it becomes the next target.** Measured: max gap **6 posts** (T1→T2 transition); worst single-item ratio **6.4 posts** (Ring Light T1 at post-1 income). Both comfortably inside the limits, and both are pessimistic because gear-driven income growth is excluded.
* **Rejected alternative:** T2 at 1.5–2× these prices (to keep gear relevant past 10K followers) produced an 8–10 post gap after PC T1 — a textbook wall. Rejected; see flag F1 instead.

### 3.E Flags on this table (please rule at the gate)

* **F1 — the gear catalog is an early/mid-game sink only.** The full kit completes around post 35 at ~3,500 followers. Past ~10K followers, every item is 1–2 posts of income and cash has no sink. Recommended resolution: leave it (Stage 6 milestones add cash bonuses, and a future Tier 3 / staff plan adds sinks) rather than distorting Stage-2 pacing to stretch it. **Do not** raise T2 prices to fix this — see 3.D.
* **F2 — post-spam prints money until Stage 4.** With no energy gate, a player can publish continuously; each concurrent post pays independently, so cash scales linearly with posting rate (roughly 3–5× the table). **This must not be patched in the income formula** — Stage 4 energy is the designed fix and patching now would double-nerf. Accepted as a known temporary exploit.
* **F3 — currency presentation.** This spec assumes a plain `$` prefix with `NumberFormatter`-style compaction above 10K (`$12.4K`). One-line human call if you want something else.

---

## 4. Gear

### 4.1 Data model (SO pattern, cloned from `TopicSO`/`TopicCatalogSO`)

```
Game.Core (pure):
  enum ScoreAxis { Creativity, Visuals }
  readonly struct GearDef {
      string Id; string LineId; int Tier; long Cost;
      ScoreAxis Axis; double BaselineBonus; double VarianceDelta;   // VarianceDelta <= 0
  }
  sealed class GearCatalog {                       // built from GearDefs at bootstrap
      GearCatalog(IEnumerable<GearDef> defs);
      bool TryGet(string gearId, out GearDef def);
      IReadOnlyList<string> LineIds { get; }
      IReadOnlyList<GearDef> TiersOf(string lineId);   // ascending Tier
      IReadOnlyList<string> AllIds { get; }            // for SaveService.knownGearIds
  }

Game.Data:
  GearSO      : _id, _lineId, _tier(1..n), _displayName, _description,
                _cost(long), _axis(ScoreAxis), _baselineBonus(float), _varianceDelta(float, <=0),
                _shopIcon(Sprite), _roomPropSpriteId(string), _roomPropSprite(Sprite)
                → GearDef ToCore()
  GearLineSO  : _id, _displayName, _roomSlotId(string),
                _stockPropSpriteId(string), _stockPropSprite(Sprite, may be null),
                _tiers(List<GearSO>, ordered tier 1..n)
  GearCatalogSO : _lines(List<GearLineSO>)   → IEnumerable<GearDef> ToCore()
  EconomyConfigSO : mirrors EconomyConfig, ToCore()
```

Adding a gear item = create a `GearSO` + drag it into its `GearLineSO`. Adding a whole line = create a `GearLineSO` + drag into `GearCatalogSO`. **Zero code either way.** `EconomyConfigSO` is separate from `BalanceConfigSO` deliberately: money tuning is a distinct designer concern, and `BalanceConfigSO.OnValidate` is curve-specific.

`GearCatalogSO.OnValidate` must error on: duplicate `_id` across all lines; `_tier` values that are not `1..n` contiguous within a line; `_varianceDelta > 0`; `_cost <= 0`; empty `_id` or `_roomPropSpriteId`.

### 4.2 Effect mechanism — decision and justification

**Decision: gear adjusts the *inputs* to the existing triangular score draw — `baseline` (additive) and `variance` (additive, negative) — per axis. The `[1,10]` clamp is NEVER raised.**

Why not "raise the cap":
1. `M(S) = 0.2 + 0.002S²` is unbounded quadratic. Lifting the clamp to 12 would push `S` to 36 and `M` to 2.79 (+39% over the current maximum), silently rescaling the entire like curve and invalidating the tuning that 150 green tests encode.
2. The score-pip UI and the `ScoreTriple` contract both assume 1..10.
3. The clamp already *is* the diminishing-returns device: as a baseline approaches 10, more of the distribution clips, so tier 2 buys less per dollar than tier 1 — exactly the tycoon shape, for free.

Why gear **never** touches Freshness: Freshness is the anti-repetition pressure, and Stage 3 (trends) is explicitly built on the tension of riding the same trend tanking Freshness. Gear that offset it would pre-emptively defuse the next stage's core mechanic.

Two effect fields, one uniform code path (no branching, so a designer's new asset needs no code), give each line a distinct *feel* from data alone:

| Line | Axis | Character | T1 | T2 |
|---|---|---|---|---|
| **Phone** (`phone`) | Visuals | ceiling | baseline **+0.7** | baseline **+1.6** |
| **Ring Light** (`ringlight`) | Visuals | consistency | baseline **+0.3**, variance **−0.6** | baseline **+0.8**, variance **−1.3** |
| **PC / Editing** (`pc`) | Creativity | ceiling | baseline **+0.7** | baseline **+1.6** |
| **Mic** (`mic`) | Creativity | consistency | baseline **+0.3**, variance **−0.6** | baseline **+0.8**, variance **−1.3** |

* **Tiers replace, they do not stack.** Only the highest owned tier in a line contributes.
* **Tiers are sequential**: T2 requires T1. Keeps the pacing table honest and the shop legible.
* Cross-line effects on the same axis **do** stack (Phone + Ring Light both feed Visuals).

**Full kit effect.** Creativity baseline 6.0 → 8.4, Visuals 5.6 → 8.0, variance 4.0 → 2.7 on both axes. `E[S]` rises 19.6 → 24.4, `E[M]` rises 0.979 → 1.396 = **+42.6% expected likes**; follower quality bonus 0.861 → 0.925 = **+7.4%**; combined follower rate **+53%**. Meaningful, not trivializing — the RNG spread survives (variance 2.7 still swings a score ±2.7 raw points).

**The consistency lines trade peak for floor, on purpose, and the shop copy must say so.** With Mic T2 alone (Creativity baseline 6.8, variance 2.7): a lucky draw that used to hit 10 now hits 9, while an unlucky draw that used to hit 2 now hits 4. Expected value still rises (6.0 → 6.8), so the purchase is never a trap — it reshapes rather than merely inflates.

### 4.3 Sprite naming contract (for Stage-2 item 3 — art is NOT designed here)

Room props → `Assets/_Game/Art/Pixel/Props/` (matches existing `spr_prop_ringlight.png`):

| Line | Tier 0 (stock) | Tier 1 | Tier 2 |
|---|---|---|---|
| `ringlight` | `spr_prop_ringlight.png` *(exists — do not rename)* | `spr_prop_ringlight_t1.png` | `spr_prop_ringlight_t2.png` |
| `pc` | `spr_prop_pc_t0.png` *(new)* | `spr_prop_pc_t1.png` | `spr_prop_pc_t2.png` |
| `mic` | *(none — null sprite, nothing drawn)* | `spr_prop_mic_t1.png` | `spr_prop_mic_t2.png` |
| `phone` | *(none)* | `spr_prop_phone_t1.png` | `spr_prop_phone_t2.png` |

Shop icons → `Assets/_Game/Art/UIPixel/icon_gear_<line>_t<tier>.png`, 8 files for the purchasable tiers.

Data contract: **`GearSO._roomPropSpriteId` == the sprite file name minus the `spr_` prefix and extension** (e.g. `prop_ringlight_t1`). The id is the save-safe/logging key; `_roomPropSprite` is the direct reference Presentation renders. A null `_roomPropSprite` renders nothing (legal for tier 0). `GearLineSO._roomSlotId` ∈ `{slot_ringlight, slot_desk_pc, slot_desk_mic, slot_tripod}` — anchor wiring is item 4's problem.

### 4.4 Exact insertion points into the existing score pipeline

1. **New Core type** `ScoreModifiers` (readonly struct): `CreativityBaselineBonus`, `VisualsBaselineBonus`, `CreativityVarianceDelta`, `VisualsVarianceDelta`, plus `static readonly ScoreModifiers None`.
2. **`ScoreGenerator.Generate` gains a 6-arg overload** `(state, topic, profile, cfg, ScoreModifiers mods, ref rng)`. **The existing 5-arg signature stays and forwards `ScoreModifiers.None`** — this is what keeps all 150 tests green and unmodified.
   ```
   cBase = profile.CreativityBaseline + mods.CreativityBaselineBonus
   cVar  = max(MinScoreVariance, profile.ScoreVariance + mods.CreativityVarianceDelta)
   creativity = ComputeTriangularScore(u1, u2, cBase, cVar)
   vBase = profile.VisualsBaseline + mods.VisualsBaselineBonus
   vVar  = max(MinScoreVariance, profile.ScoreVariance + mods.VisualsVarianceDelta)
   visuals    = ComputeTriangularScore(u3, u4, vBase, vVar)
   freshness  = ComputeFreshness(state, topic, cfg)     // UNCHANGED
   ```
   **RNG draw order is unchanged** (u1,u2 → Creativity; u3,u4 → Visuals; Freshness consumes none; u5 for the like RNG). Every saved seed stays valid.
3. **`SimulationFacade.PublishPost`** passes `_gearService.CurrentModifiers` to the 6-arg overload. No other line changes.
4. **`ScorePreviewCalculator.Peek`** gains a `ScoreModifiers mods` parameter and passes it through. **Non-negotiable: preview and actual must use identical modifiers**, or the preview lies. `UIRootController` must source both from the same `GearService.CurrentModifiers`.
5. **`PostSimulator.OnTicked`**, inside the existing `age % TicksPerGameDay == 0` block, immediately after `piece.DaysCompleted = d + 1` and **before** `FollowerConversion.ApplyDay`: credit the day's cash (§2.1) and raise `PostCashEarned`. Existing event signatures are untouched.

---

## 5. Save schema v1 → v2

### 5.1 `GameState` additions

```csharp
public long Cash;                                        // >= 0
public List<string> OwnedGearIds = new List<string>();   // stable ids, sorted ascending on write
```
`ContentPiece` additions: `public long CashEarned;` and `public int PendingCashMicros;` (0..999,999). Both **are** saved — `PendingCashMicros` is genuine carry state, not derived, and dropping it would lose up to $1 per in-flight post per load.

### 5.2 v2 key order (canonical write order; reading is order-independent)

* envelope: unchanged, `schemaVersion` becomes `2`.
* `state`: `seed, followers, cash, nextPostIndex, clockTotalTicks, ownedGearIds, recentTopicIds, posts`
* `posts[]`: `postIndex, topicId, creativity, freshness, visuals, scoreSum, rngFactor, publishTickAbsolute, totalLikesTarget, dailyLikes, likesSoFar, followersGained, pendingFollowerFraction, cashEarned, pendingCashMicros, daysCompleted`

A *migrated* tree will not match this order (migration appends). That is fine and expected — order only constrains `SaveCodec.Write` output, and the next save rewrites canonically.

### 5.3 `MigrationV1ToV2 : ISaveMigration { FromVersion => 1 }`

Config-free, mirroring `MigrationV0ToV1` exactly:
1. `root["schemaVersion"] = 2`.
2. `state = root["state"]`. If `state` lacks `cash`, set `Int(0)`. If it lacks `ownedGearIds`, set an empty array.
3. For each `posts[]` element: if `cashEarned` absent → `Int(0)`; if `pendingCashMicros` absent → `Int(0)`.
4. Return `root` (same root object — v1 already has the envelope).

**`cash` migrates to 0, not to `StartingCash`.** Migrations must stay config-free (the v0→v1 precedent, `SPEC-save-load.md` §6.2), and `StartingCash` lives in `EconomyConfigSO`. A v1 player resumes at $0 and starts earning within seconds from their in-flight posts. Only dev saves exist today, so the cost is nil. Granting the starting balance in the migration was considered and rejected: it would either hardcode a design constant in Core or force `ISaveMigration` to take config.

Register in `SaveMigrations.All`; bump `SaveService.CurrentSchemaVersion` to `2`.

### 5.4 Validation additions

* **H9 (hard, corruption):** `cash < 0`. Mirrors H8's `followers < 0`.
* **S9 (soft, warn):** an entry of `ownedGearIds` not in `knownGearIds` → warning `unknown-gear-id:{id}`, **id kept verbatim in `GameState`**. Mirrors S1 exactly: never destroy a purchase because an asset was renamed. The runtime aggregator silently skips unresolvable ids, so the gear is inert until the asset returns.
* **S10 (soft, repair):** duplicate id in `ownedGearIds` → dedupe (first occurrence wins), warn `duplicate-gear-id:{id}`.
* **S11 (soft, repair):** `PendingCashMicros` outside `[0, 999_999]` → clamp, warn `pending-cash-micros-clamped@post{n}`.

`ISaveService.Load` gains a third **optional** parameter: `Load(BalanceConfig cfg, IReadOnlyCollection<string> knownTopicIds, IReadOnlyCollection<string> knownGearIds = null)`. Additive; existing call sites compile unchanged. `null` skips the gear checks, matching the `knownTopicIds` convention.

### 5.5 Fixture deltas for tests

**v1 input fixture** = the existing `SPEC-save-load.md` §4.6 payload verbatim (already a `const string` in the test suite).
**Expected after migration + load:** `Outcome == Loaded`, `LoadedFromVersion == 1`, `State.SchemaVersion == 2`, `Cash == 0`, `OwnedGearIds.Count == 0`, both posts `CashEarned == 0` and `PendingCashMicros == 0`, and **every v1 field byte-identical** (`Seed 12345`, `Followers 137`, `NextPostIndex 2`, `ClockTotalTicks 41`, `RecentTopicIds == ["fitness","gaming","gaming"]`, `Posts[0].RngFactor` exactly `0.9612345678901234`).

**v2 canonical fixture** = the same payload with `"schemaVersion": 2`, `"cash": 342` after `followers`, `"ownedGearIds": ["mic_t1","ringlight_t1"]` after `clockTotalTicks`, and each post gaining `"cashEarned"` / `"pendingCashMicros"` before `daysCompleted` (post 0: `18` / `658500`; post 1: `2` / `123456`).

### 5.6 Existing tests that MUST be updated (the 150-green gate depends on knowing this up front)

| Test | Change |
|---|---|
| `Save_ProducesExpectedJsonText` | Expected literal → v2 (schemaVersion 2, new keys, new order) |
| `Save_OmitsDerivedFields` | Envelope assertion `schemaVersion == 1` → `== 2` |
| `Load_MigratesVersionZeroPayloadToVersionOne` | `State.SchemaVersion == 1` → `== 2`; rename to `…ToCurrentVersion`; chain now runs v0→v1→v2 |
| Anything referencing `SaveService.CurrentSchemaVersion` | Implementer must grep `Assets/_Game/Tests` and update |
| `Load_FutureVersion_…` (uses 99) | No change (99 > 2) |

No other existing test may be modified. Any additional red test is a spec bug — report, do not patch the test.

---

## 6. API surface

New files under `Assets/_Game/Scripts/Core/Economy/` and `Assets/_Game/Scripts/Core/Gear/`.

```csharp
namespace Game.Core
{
    public sealed class EconomyConfig { /* §2.1 fields */ public static EconomyConfig Default(); }

    public static class EconomyMath
    {
        public static int  RateMicrosPerLike(int followers, EconomyConfig eco);
        public static long CreditDay(int dayLikes, int followers, ref int pendingMicros, EconomyConfig eco);
    }

    /// Thin, event-raising view over GameState.Cash — one source of truth, saved for free.
    public sealed class Wallet
    {
        public Wallet(GameState state);
        public long Cash { get; }                          // => _state.Cash
        public event Action<long, long> CashChanged;       // newTotal, delta (delta may be negative)
        public void Credit(long amount);                   // amount >= 0; 0 is a silent no-op (no event)
        public bool TrySpend(long amount);                 // false if amount < 0 or amount > Cash; no partial state change
    }

    public enum PurchaseResult { Success, UnknownGear, AlreadyOwned, PrerequisiteMissing, InsufficientFunds }

    public sealed class GearService
    {
        public GearService(GameState state, GearCatalog catalog, Wallet wallet);
        public IReadOnlyList<string> OwnedIds { get; }     // sorted ascending
        public bool IsOwned(string gearId);
        public int  OwnedTier(string lineId);              // 0 == stock
        public ScoreModifiers CurrentModifiers { get; }    // cached; recomputed only on ownership change
        public PurchaseResult TryPurchase(string gearId);
        public event Action<GearDef> GearPurchased;
        public event Action<ScoreModifiers> ModifiersChanged;
    }

    public static class GearEffects
    {
        /// Highest owned tier per line only; unresolvable ids skipped silently (S9 semantics).
        public static ScoreModifiers Aggregate(IReadOnlyList<string> ownedIds, GearCatalog catalog);
    }
}
```

**`TryPurchase` transaction semantics — exact order, no partial mutation on any failure path:**
1. `catalog.TryGet(id)` fails → `UnknownGear`.
2. `IsOwned(id)` → `AlreadyOwned`. **Idempotent: no cash spent, no event raised.** (Double-tap protection lives here, in Core, not in UI.)
3. `def.Tier > 1 && OwnedTier(def.LineId) != def.Tier - 1` → `PrerequisiteMissing`.
4. `wallet.Cash < def.Cost` → `InsufficientFunds`.
5. `wallet.TrySpend(def.Cost)` → insert id into `OwnedIds` keeping ascending sort → recompute `CurrentModifiers` → `Success`.

**Event order on success is pinned:** `CashChanged` (raised inside `TrySpend`) → `GearPurchased` → `ModifiersChanged`. UI may rely on this.

**`SimulationFacade` changes (additive):**
* ctor gains `EconomyConfig eco = null` (defaults to `EconomyConfig.Default()`) and `GearCatalog gearCatalog = null` (defaults to empty). Constructs `Wallet` and `GearService` internally and exposes them: `public Wallet Wallet { get; }`, `public GearService Gear { get; }`.
* New forwarded events: `event Action<long,long> CashChanged;` and `event Action<int,long,long> PostCashEarned;` *(postIndex, cashThisDay, postTotalCash)*.
* `PostSimulator` ctor gains `EconomyConfig eco = null, Wallet wallet = null`; when either is null it credits nothing (preserves every existing direct-construction test).
* `NewGameFactory` gains `CreateFreshState(int seed, CreatorProfile profile, EconomyConfig eco)` setting `Cash = eco.StartingCash`. **The existing 2-arg overload is left alone** (Cash stays 0) so title-screen tests T10–T12 are untouched; `GameBootstrap` calls the 3-arg version.

---

## 7. Presentation (describe only — item 4 gets its own brief from this)

* `HudViewModel` gains `Cash` / `CashFormatted` / `LastCashDelta` + `CashChanged` event, driven by `SimulationFacade.CashChanged`. Top bar shows cash next to followers, using the existing `AnimatedCounter`.
* `PostCardViewModel` gains `CashEarned`, fed by `PostCashEarned`, so a card can show "earned $18".
* `GameBootstrap` gains serialized `GearCatalogSO` and `EconomyConfigSO` fields, maps them via `ToCore()`, passes `knownGearIds` to `SaveService.Load`, and calls the 3-arg `NewGameFactory`.
* `UIRootController` must source `ScoreModifiers` for `ScorePreviewCalculator.Peek` from `Facade.Gear.CurrentModifiers` — the same instance the facade publishes with.
* Shop screen, room prop swapping, and purchase juice: **item 4, not this spec.** This spec only guarantees the data and events they need.

---

## 8. Asset requests (Stage-2 item 3 — blender-artist not involved; this is the sprite-artist brief input)

10 room-prop sprites and 8 shop icons, per the naming contract in §4.3. Budget hints: props must read at the existing room's pixel density (same as `spr_prop_ringlight.png`) and each tier must be visibly cooler than the one below at a glance in a portrait phone frame; shop icons match the existing `Art/UIPixel/icon_*.png` grid. Tier 0 for `mic` and `phone` are intentionally absent (nothing drawn).

---

## 9. Test cases (Game.Tests, EditMode) — 22

New fixtures: `EconomyMathTests`, `WalletTests`, `GearServiceTests`, `GearEffectTests`, plus additions to `SaveMigrationTests` / `SaveRoundTripTests` / `SaveValidationTests`.

**Income formula**
1. `RateMicrosPerLike_WorkedValues_MatchSpec` — `[TestCase]` W1's five rows: `(0→60000)`, `(100→62195)`, `(1000→78000)`, `(4000→105000)`, `(10000→124285)`.
2. `RateMicrosPerLike_AtHalfFollowers_IsExactlyBasePlusHalfBonus` — `Rate(4000) == 60000 + 90000/2`.
3. `RateMicrosPerLike_IsMonotonicAndStrictlyBelowCeiling` — loop F ∈ {0,1,10,100,1K,10K,100K,1M,`int.MaxValue`}: non-decreasing, and always `< 150000`.
4. `RateMicrosPerLike_DoesNotOverflow_AtLargeFollowerCounts` — `Rate(int.MaxValue)` returns `149999` or `150000`, no `OverflowException`, no negative value. *(Guards the mandatory `(long)` cast; an int multiply overflows at F ≥ 23,861.)*
5. `CreditDay_FullPostAtHundredFollowers_MatchesWorkedExample` — feed W2's 14 daily values in order at F=100; assert the per-day cash sequence `[3,5,4,2,1,1,1,0,0,1,0,0,0,0]`, the running carry column, total **18**, final carry **658500**.
6. `CreditDay_TotalEqualsFlooredClosedForm` — `[TestCase]` W2/W3/W4: summing day-by-day at constant F equals `(long)T * Rate(F) / 1_000_000` (18, 88, 775) and the final carry equals `% 1_000_000` (658500, 608000, 538400).
7. `CreditDay_SubDollarDay_CreditsNothingAndCarriesEverything` — W5: `dayLikes=16, F=100, pending=0` → returns 0, `pending == 995120`.
8. `CreditDay_ZeroLikes_IsExactNoOp` — returns 0 and leaves `pending` bit-identical.

**Wallet & purchase flow**
9. `Wallet_Credit_RaisesEventWithDelta_AndZeroIsSilent` — `Credit(18)` → `CashChanged(78, 18)` once (from 60); `Credit(0)` raises nothing.
10. `TryPurchase_Success_DeductsCash_AddsId_RaisesEventsInOrder` — cash 200, buy `ringlight_t1` ($120) → `Success`, cash 80, `OwnedIds == ["ringlight_t1"]`, observed event order exactly `CashChanged, GearPurchased, ModifiersChanged`.
11. `TryPurchase_InsufficientFunds_ChangesNothing` — cash 119, buy `ringlight_t1` → `InsufficientFunds`, cash still 119, `OwnedIds` empty, **zero events raised**.
12. `TryPurchase_Duplicate_IsIdempotent` — buy `ringlight_t1` twice → second returns `AlreadyOwned`, cash unchanged after the second call, `OwnedIds.Count == 1`, only one `GearPurchased` total.
13. `TryPurchase_Tier2WithoutTier1_IsRejected` — cash 5000, buy `ringlight_t2` → `PrerequisiteMissing`, cash unchanged.
14. `TryPurchase_UnknownId_IsRejected` — `TryPurchase("laser_t9")` → `UnknownGear`, no mutation.

**Gear effects on scores**
15. `Aggregate_TiersReplaceWithinLine_AndStackAcrossLines` — owning `ringlight_t1` + `ringlight_t2` yields Visuals bonus `+0.8` / variance `−1.3` (T2 only, **not** `+1.1`); adding `phone_t2` yields Visuals bonus `+2.4`, variance `−1.3`.
16. `Aggregate_UnknownOwnedId_IsSkippedSilently` — `["ringlight_t1","ghost_t1"]` → identical to `["ringlight_t1"]`, no exception.
17. `ComputeTriangularScore_MedianDraw_ExactBeforeAfter` — `uA=uB=0.5` (tri 0): stock Creativity `6.0 → 6`; with `pc_t1` (+0.7) `6.7 → 7`; with full Creativity kit (baseline 8.4, variance 2.7) `8.4 → 8`.
18. `ComputeTriangularScore_UnluckyDraw_ShowsFloorLift` — `uA=uB=0.05` (tri −0.9): stock `6 − 3.6 = 2.4 → 2`; `mic_t2` only (6.8, σ 2.7) `→ 4`; `pc_t2` only (7.6, σ 4.0) `→ 4`; both (8.4, σ 2.7) `5.97 → 6`.
19. `ComputeTriangularScore_LuckyDraw_ShowsCeilingTradeoff` — `uA=uB=0.95` (tri +0.9): stock `9.6 → 10`; `mic_t2` only `9.23 → 9` *(the documented peak-for-floor trade)*; `pc_t2` only `11.2 → clamp 10`; both `10.83 → clamp 10`.
20. `ScoreGenerator_NoModifiers_IsBitIdenticalToLegacyOverload` — same seed, same state: 6-arg with `ScoreModifiers.None` == 5-arg, for 100 consecutive post indices. *(Guards the 150 green tests and every saved seed.)*

**Save**
21. `Load_MigratesV1PayloadToV2` — §5.5 v1 fixture → `Loaded`, `LoadedFromVersion == 1`, `SchemaVersion == 2`, `Cash == 0`, `OwnedGearIds` empty, both posts `CashEarned == 0` / `PendingCashMicros == 0`, and all v1 fields byte-identical incl. `RngFactor == 0.9612345678901234` exactly.
22. `SaveLoad_RoundTripsCashAndGear` + `Load_UnknownGearId_KeepsItAndWarns` — round-trip a state with `Cash == 1_234_567_890L`, `OwnedGearIds == ["mic_t1","phone_t1","ringlight_t2"]`, post carries `PendingCashMicros == 999999`: all exact after reload, ids still sorted. Then reload with `knownGearIds = {"mic_t1"}` → `Loaded`, all three ids retained verbatim, `Warnings` contains `unknown-gear-id:phone_t1` and `unknown-gear-id:ringlight_t2`, and `GearEffects.Aggregate` returns only the mic's contribution. Plus `Load_NegativeCash_IsCorruption` (`"cash": -1` → `RecoveredFromCorruption`, `FailureDetail` contains `"cash"`, backup written).

---

## 10. Implementation order (each step leaves the project compiling and green)

1. `EconomyConfig` + `EconomyConfigSO` + `EconomyMath`. Tests 1–8. *(Pure addition, nothing wired.)*
2. `Wallet` + `GameState.Cash`. Test 9.
3. `ScoreAxis`, `GearDef`, `GearCatalog`, `ScoreModifiers`, `GearEffects.Aggregate`. Tests 15, 16.
4. `ScoreGenerator` 6-arg overload (5-arg forwards `None`). Tests 17–20. **Gate: all 150 existing tests still green, unmodified.**
5. `GearService` + `GameState.OwnedGearIds`. Tests 10–14.
6. `ContentPiece.CashEarned` / `PendingCashMicros`; `PostSimulator` credit hook + `PostCashEarned`; `SimulationFacade` wiring (`Wallet`, `Gear`, `CashChanged`, `PostCashEarned`), `PublishPost` passes modifiers.
7. `GearSO`, `GearLineSO`, `GearCatalogSO` + `OnValidate`; author the 4 line assets + 8 gear assets with §3.B costs and §4.2 effects (sprite fields left null until item 3).
8. `SaveCodec` v2 fields + key order; `MigrationV1ToV2`; `SaveMigrations.All`; `CurrentSchemaVersion = 2`; H9 + S9/S10/S11; `Load` third optional param. Tests 21, 22, plus the §5.6 existing-test updates. **Gate: full suite green.**
9. `NewGameFactory` 3-arg overload; `GameBootstrap` serialized `GearCatalogSO` + `EconomyConfigSO`, `knownGearIds`, 3-arg fresh state; `ScorePreviewCalculator` modifier param; `UIRootController` sources modifiers from `Facade.Gear`.
10. `HudViewModel.Cash` + top-bar binding, `PostCardViewModel.CashEarned`. *(Minimal — the shop is item 4.)*

---

## 11. Out of scope

Shop screen layout, purchase juice, room prop swapping and anchor wiring (**item 4**, briefed from §4.1/§4.3/§6). All sprites (**item 3**). Tier 3+ gear, staff, consumables, gear that affects Freshness, gear that affects cash directly, sponsorships/brand deals as a separate income stream, offline cash catch-up (**Stage 4**), trend multipliers (**Stage 3**), milestone cash bonuses (**Stage 6**), selling/refunding gear, IAP or any soft/hard currency split.

---

## 12. Skills applied

* **`resource-management-system`** — took its integer-resource core, `CanAfford`/`Spend` split (→ `Wallet.TrySpend`), observer-not-polling UI rule (→ `CashChanged`/`GearPurchased` events, no `Update()` reads), and "validate cost before mutating" (→ §6's five-step no-partial-mutation transaction). **Diverged** from its "NEVER use strings as keys, use ScriptableObjects as keys" rule: `GameState` is a save POCO in `Game.Core`, which cannot reference a ScriptableObject, and Stage 0 already ruled that only **stable string ids** cross the save boundary (`SPEC-save-load.md` §4.4). SO-as-key applies to the *Data* layer (`GearCatalogSO` holds `GearSO` references); the string id is the persistence key. Also diverged from its `Dictionary<Resource,int>` inventory: this game has exactly one currency, so a dictionary would be ceremony.
* **`scriptableobject-architecture`** — `[SerializeField] private` + public getters, `[CreateAssetMenu]` under the existing `Influence/` path, validation in `OnValidate`, SOs as pure data containers with zero logic (all behaviour is in `Game.Core`), and its "never store heavy assets directly" concern answered by keeping a **string sprite id** as the contract alongside the direct `Sprite` reference (the project has no Addressables, and `TopicSO`/`RoomArtLibrarySO` already hold direct `Sprite` refs — matching in-pattern beats introducing `AssetReference`). **Did not adopt** `GameEventSO` channels or `RuntimeSetSO`: this project has zero SO event channels, uses plain C# events throughout, and Stage 0 already ruled against introducing an event bus for a handful of subscribers.
* **`save-load-serialization`** — its version-field + migration-hook requirement, "never store a ScriptableObject, store an ID" (→ `OwnedGearIds` as strings), "never assume save data exists", and "validate on load" (→ H9, S9–S11). Diverged from its `ISaveable`/`SaveManager` reflection architecture for the same reason Stage 0 did: one aggregate root. Its `tdd_first: true` drove §9-before-§10, and §2.4/§4.2 exist so every test can be written before any code.
* *(Consulted, not listed in the brief)* **`automated-unit-testing` conventions already in the repo** — `MethodName_Condition_ExpectedResult` naming and `[TestCase]` parameterisation matching `LikeCurveTests`, exact-integer assertions with no tolerance for money, tolerance only where doubles are unavoidable.

---

## 13. Open questions and flags

**The one question that needs a human answer at the gate** (beyond approving §3): **F1 — do you accept that gear is an early/mid-game sink that runs dry around 3,500 followers / post ~35, with the post-10K cash sink deferred to Stage 6 milestones and a later plan?** I recommend yes; the alternative (pricier T2) demonstrably creates an 8–10 post grinding wall, which the plan forbids.

Other flags, ruled by me, logged for STATUS.md:
1. **F2 — post-spam prints money until Stage 4 energy lands.** Deliberately not patched here. Table assumes sequential posting; real income is ~3–5× that if a player spams.
2. **F3 — currency symbol `$` with `NumberFormatter` compaction above 10K.** One-line change if you want otherwise.
3. **No effort sliders exist yet.** The brief's "don't trivialize the sliders" constraint has been reinterpreted as "don't collapse the score RNG spread" (§0, §4.2). If sliders are still planned, this spec's `ScoreModifiers` is the correct place for them to compose with gear — no rework needed.
4. **v1 saves migrate to `cash = 0`, not to the starting balance** (§5.3). Dev saves only; config-free migration is the Stage-0 rule.
5. **Three existing save tests must be edited** (§5.6). This is expected schema churn, not regression — but it means "150 green" becomes "150 green with 3 expected-value updates," and the implementer must report exactly which lines changed.
6. **`PostSimulator` cash crediting is opt-in via optional ctor params** so directly-constructed test instances are unaffected, but `SimulationFacade` always enables it — production can't accidentally ship a moneyless build.

---

**Relevant absolute paths**

Files this spec changes: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/GameState.cs`, `.../Core/ContentPiece.cs`, `.../Core/ScoreGenerator.cs`, `.../Core/PostSimulator.cs`, `.../Core/SimulationFacade.cs`, `.../Core/Saves/SaveCodec.cs`, `.../Core/Saves/SaveService.cs`, `.../Core/Saves/SaveMigrations.cs`, `.../Core/Saves/ISaveService.cs`, `.../Presentation/NewGameFactory.cs`, `.../Presentation/GameBootstrap.cs`, `.../Presentation/UIRootController.cs`, `.../Presentation/Simulation/ScorePreviewCalculator.cs`, `.../Presentation/ViewModels/HudViewModel.cs`, `.../Presentation/ViewModels/PostCardViewModel.cs`

New code roots: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/Economy/`, `.../Scripts/Core/Gear/`, `.../Scripts/Data/` (`GearSO.cs`, `GearLineSO.cs`, `GearCatalogSO.cs`, `EconomyConfigSO.cs`), `.../Assets/_Game/Data/Gear/` (12 new assets)

Key reference files read for this spec: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/LikeCurve.cs`, `.../Core/BalanceConfig.cs`, `.../Core/FollowerConversion.cs`, `.../Core/LargestRemainder.cs`, `.../Core/Saves/MigrationV0ToV1.cs`, `.../Data/TopicSO.cs`, `.../Data/TopicCatalogSO.cs`, `.../Data/RoomArtLibrarySO.cs`, `.../Assets/_Game/Data/CreatorProfile.asset`, `.../Assets/_Game/Tests/LikeCurveTests.cs`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/SPEC-save-load.md`, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/PLAN-mechanics-campaign.md`