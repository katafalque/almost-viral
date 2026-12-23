# SPEC-content-mastery.md — Topics, mastery, hype, specialization (PLAN-content-depth R4–R7, Spec E)

**Status:** ready for implementer. **Owns:** the final 12-topic roster + affinity rows, per-topic Mastery XP and its 4 tiers, `IMasteryProvider`, the HYPE roll, specialization derivation, audience-expectation churn, the Pivot Announcement, and the **authoritative v5 save key order**. **Does not own:** effort/score math (Spec C), weighting (Spec D), gear numbers (Spec F), pacing (Spec B). **Depends on:** A (v5), B (`PacingService`), D (`ScoreSet`/`ScoreWeighting`), C (`CreationConfig`, `CreationPlan`).

*(Architect-authored 2026-08-24, orchestrator-saved. Shared E+F flag table with orchestrator rulings at the end of SPEC-content-gear.md. One orchestrator gate amendment in §5 — churn step order.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| Exactly 3 topic assets exist: `gaming` (audienceScale **1.1**), `cooking` (**1.0**), `fitness` (**0.95**), all `freshnessResistance 1` | `Assets/_Game/Data/Topics/Topic_{Gaming,Cooking,Fitness}.asset:15-20` |
| `MilestoneService.Evaluate` only ever *adds* to `ClaimedMilestoneIds` when `Threshold <= followers`; a follower **drop never unclaims** and never re-pays | `Milestones/MilestoneService.cs:80-110` |
| The negative-follower precedent is `after = Math.Max(0, before + delta); if (applied != 0) FollowersChanged?.Invoke(after, applied)` | `Events/EventService.cs:88-96` |
| `Events.FollowersChanged` is forwarded into the facade's single `FollowersChanged` funnel, and `Milestones.Evaluate` is subscribed **first, inside the ctor** | `SimulationFacade.cs:146, 162` |
| `LikeCurve.ComputeTotal` is a 3→4→5-arg forwarding chain; each new multiplicand was added as an appended overload defaulting to `1.0` (exact in IEEE-754) | `LikeCurve.cs:24-51` |
| `GameState` is a POCO with **no Dictionary**; per-entity collections are `List<T>` of POCOs (`List<ContentPiece>`) | `GameState.cs:5-8, 53` |
| `SaveCodec` writes all scalars first, then all arrays, then `posts` | `SaveCodec.cs:24-66` |
| `ownedGearIds` (a purchase record) reads with **TryGet**; only `claimedMilestoneIds` uses a hard Require | `SaveCodec.cs:141, 172-175` |
| RNG constants already in use: `9E3779B97F4A7C15, D1B54A32D192ED03, C2B2AE3D27D4EB4F, 165667B19E3779F9, 27D4EB2F165667C5, BF58476D1CE4E5B9, 94D049BB133111EB, A24BAED4963EE407, 9FB21C651E98DF25` (+ Spec C's `27BB2EE687B0B0FD`). `0x2545F4914F6CDD1D` is **unused**. | grep of `Assets/_Game/Scripts` |

**Contradiction to the brief (reported):** the brief said Spec C's `IMasteryProvider mastery = null` facade param is Spec E's to fill. It cannot be filled as an *interface* param — `MasteryService` needs `GameState` + `GameClock`, which only the facade owns. §6 changes that one Spec C line to `MasteryConfig mastery = null` (the Energy/Events/Milestones pattern). **This must reach the implementer before Spec C step 5.** See FLAG E1.

## 1. Goal

Every topic you post about remembers you. Post cooking four times and the game starts calling you a cooking creator: you get more effort to spend, better baseline craft, and a real shot at a post going **HYPED** — a burst of reach that turns a good day into a great one. Dabble in something you've never touched and you're a Newbie again, with a Newbie's odds. Once you're a genuine Expert, your audience has opinions: an off-brand post quietly loses you a few followers, unless you tell them you're pivoting first. Nothing is locked. Specialization is standing you earned, not a menu you picked.

## 2. The final 12 topics

`TopicCatalogSO` order is **pinned** (badge sort, picker order, specialization tie-break). The 3 existing assets are **reused and extended in place** — `_id`, `_audienceScale`, `_freshnessResistance` untouched, only `_strongFormatIds`/`_weakFormatIds` added.

| # | Id | Display | audienceScale | freshnessResistance | Strong formats | Weak formats |
|---|---|---|---|---|---|---|
| 0 | `gaming` *(exists)* | Gaming | **1.10** | 1.0 | challenge, review | story |
| 1 | `cooking` *(exists)* | Cooking | **1.00** | 1.0 | tutorial, vlog | challenge |
| 2 | `fitness` *(exists)* | Fitness | **0.95** | 1.0 | tutorial, challenge | review |
| 3 | `comedy` | Comedy | **1.05** | 1.0 | challenge, vlog | review |
| 4 | `tech` | Tech | 1.00 | 1.0 | review, tutorial | vlog |
| 5 | `fashion` | Fashion | 1.05 | 1.0 | story, vlog | tutorial |
| 6 | `music` | Music | 1.00 | 1.0 | story, challenge | tutorial |
| 7 | `travel` | Travel | 0.95 | 1.0 | vlog, story | review |
| 8 | `art` | Art | 0.95 | 1.0 | tutorial, story | challenge |
| 9 | `study` | Study | 0.90 | 1.0 | tutorial, review | vlog |
| 10 | `pets` | Pets | 1.10 | 1.0 | vlog, challenge | review |
| 11 | `cozy` | Cozy / ASMR | 0.95 | 1.0 | vlog, story | challenge |

**Spec C's provisional affinity rows are RATIFIED VERBATIM, not re-authored.** They satisfy the binding authoring rules and they are what tests C5/C6/C11/C12 are written against; re-authoring would churn four gated tests for zero design gain. Tallies re-verified: Strong — tutorial 5, vlog 6, challenge 5, review 3, story 5 = **24 = 12×2** ✓. Weak — story 1, challenge 3, review 4, tutorial 2, vlog 2 = **12** ✓. No id appears in both lists of any topic ✓.

`comedy = 1.05` is **pinned by Spec C's Creation 3/4** (`R(1.05) = 562.1037365484107`). `Σ audienceScale = 12.00` exactly ⇒ mean **1.000**, so the roster adds no global reach inflation (test E2, tolerance 1e-5 — these are `float` fields).

**`freshnessResistance` stays 1.0 on all twelve.** It is a live lever, deliberately unused: Spec D §3.1's trend-crossover arithmetic (`d = 21β`) assumes resistance 1.0, and per-topic resistance would silently move the crossover per topic. Logged as a tuning lever, not shipped.

## 3. Mastery XP

```
namespace Game.Core.Mastery

public sealed class TopicMastery { public string TopicId; public int Xp; }     // POCO, mirrors ContentPiece

public sealed class MasteryConfig {
    public int   XpBase            = 10;
    public int   XpPerScorePoint   = 1;
    public int[] TierThresholds    = { 0, 120, 360, 800 };                       // len 4, [0]==0, strictly increasing
    public string[] TierNames      = { "Newbie", "Familiar", "Skilled", "Expert" };
    public int   MinSpecializationTier = 1;

    public int    HypeMinScoreSum          = 14;
    public int    HypeBasePermille         = 15;
    public int    HypeScorePermillePerPoint= 9;
    public int    HypeTrendPermille        = 55;
    public int[]  HypeMasteryPermilleByTier= { 0, 25, 60, 110 };
    public int    HypeMaxPermille          = 400;
    public double HypeReachMultiplier      = 2.2;

    public int   OffSpecChurnPermille              = 4;
    public int   OffSpecChurnMaxPerPost            = 40;
    public int[] OffSpecChurnTierSoftenPermille    = { 1000, 750, 400, 0 };
    public int   OffSpecChurnMinTier               = 3;

    public int   PivotGraceDays          = 7;
    public int   PivotCooldownDays       = 21;
    public int   PivotGraceChurnPermille = 250;

    public static MasteryConfig Default();       // frozen fixture (project policy F3)
}
```
`Game.Data`: `MasteryConfigSO` + `Assets/_Game/Data/MasteryConfig.asset`, wired in **both** `ContinueGame()` and `StartNewGame()` (the S3.2b defect class).

**XP gain, granted once per published post, to the post's topic, zero RNG:**
```
XpGain(S_raw) = cfg.XpBase + cfg.XpPerScorePoint * S_raw          // S_raw = PRE-burnout ScoreWeighting.ScoreSum
```
**`S_raw`, not `S_eff`, deliberately:** burnout already taxes reach quadratically; taxing *learning* too would make a burnout post a total write-off and punish the exact player who is grinding a new topic. You still learned something from the work.

`Tier(xp)` = the highest `i` with `TierThresholds[i] <= xp`. `IMasteryProvider.TierFor(unknown or absent topic) == 0`.

**XP worked rows (test E4):** `S_raw 3 → 13` · `12 → 22` · `17 → 27` · `18 → 28` · `21 → 31` · `24 → 34` · `30 → 40`.

**Tier ladder at the calibration score (S_raw 21 ⇒ 31 XP/post), test E6:**

| Focused posts in one topic | 3 | **4** | 11 | **12** | 25 | **26** |
|---|---|---|---|---|---|---|
| Cumulative XP | 93 | **124** | 341 | **372** | 775 | **806** |
| Tier | 0 Newbie | **1 Familiar** | 1 | **2 Skilled** | 2 | **3 Expert** |

So: **Familiar at 4, Skilled at 12, Expert at 26 posts in that topic.** With realistic 4-topic rotation (Freshness forces rotation — Spec D §3.1) a focused player puts ~40 % of posts into their main, so Expert lands near overall post ~65 ≈ **50 real minutes** at Spec B's measured ~77 posts/real-hour. Expert is an achievement, not a formality.

**Tier grants** (`CreationConfig`, already locked by Spec C — restated, not re-decided): `MasteryPointsByTier {0,1,2,3}` effort points; `MasteryScoreBonusByTier {0.0,0.3,0.7,1.2}` × `MasteryCategoryWeight {1.0, 0.0, 0.5, 0.5, 1.0}`. **New here:** `HypeMasteryPermilleByTier {0, 25, 60, 110}`.

## 4. HYPE

`H` is a **sixth multiplicand** on the like total, locked at publish, rolled from its own disjoint stream.

```
hypeSeed = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex+1) * 0x2545F4914F6CDD1DUL   // NEW, verified unused
```
```
HypePermille(S_eff, onTrend, tier, cfg):
    if (S_eff < cfg.HypeMinScoreSum) return 0                      // hard gate — burnout/garbage never hypes
    p = cfg.HypeBasePermille
      + cfg.HypeScorePermillePerPoint * (S_eff - cfg.HypeMinScoreSum)
      + (onTrend ? cfg.HypeTrendPermille : 0)
      + cfg.HypeMasteryPermilleByTier[tier]
    return clamp(p, 0, cfg.HypeMaxPermille)

// exactly ONE draw, unconditionally (even when permille == 0), so the stream is a pure fn of postIndex
u      = hypeRng.NextDouble()
hyped  = (u * 1000.0) < HypePermille(...)
H      = hyped ? cfg.HypeReachMultiplier : 1.0
```
`S_eff` is the **post-burnout** sum (Spec B) — a tired post cannot go viral. Term order is **pinned**.

**Chance table (test E7):**

| # | S_eff | onTrend | tier | permille | % |
|---|---|---|---|---|---|
| H1 | 13 | false | 3 | **0** | 0.0 % |
| H2 | 14 | false | 0 | **15** | 1.5 % |
| H3 | 17 | false | 0 | **42** | 4.2 % |
| H4 | 21 | false | 0 | **78** | 7.8 % |
| H5 | 21 | true | 0 | **133** | 13.3 % |
| H6 | 21 | false | 1 | **103** | 10.3 % |
| H7 | 24 | true | 2 | **220** | 22.0 % |
| H8 | 28 | true | 3 | **306** | 30.6 % |
| H9 | 30 | true | 3 | **324** | 32.4 % ← max reachable; the 400 cap is a designer rail and **never binds at launch values** |
| H10 | 12 | true | 3 | **0** | 0.0 % (Creation 4, burnout) |

Off-specialty stick, quantified: same post, same score, tier 0 vs tier 3 on-trend = **133‰ vs 243‰ (1.8×)**; at a specialist's typical S 28 vs a dabbler's S 21 the gap is **306‰ vs 133‰ = 2.3×**.

### 4.1 Like-chain integration

`LikeCurve` gains a **6-arg appended overload**, exactly like the trend and boost multiplicands before it; the 5-arg forwards `hypeMultiplier: 1.0`, which is exact, so every non-hyped post is bit-identical to the pre-Spec-E build.
```
ComputeTotal(m, r, x, T, B, H)  =>  Max(1, RoundHalfAway(m*r*x*T*B*H))
```
Attribution — pinned, mirrors the shipped `WasOnTrend`/`TrendBonusLikes` convention (each bonus measured **marginally, holding every other multiplicand at its final value**; the two are display-only and are *not* a partition of the total):
```
total           = ComputeTotal(m, r, x, T, B, H)
trendBonusLikes = onTrend ? max(0, total - ComputeTotal(m, r, x, 1.0, B, H)) : 0
hypeBonusLikes  = hyped   ? max(0, total - ComputeTotal(m, r, x, T, B, 1.0)) : 0
```
`ContentPiece` gains `public bool WasHyped;` and `public int HypeBonusLikes;`. Nothing else persists — the roll is re-derivable from `(seed, postIndex)`, so offline catch-up is untouched (catch-up never republishes).

**Worked example E-H1 — Creation 3 goes hyped.** (S 24, M 1.352, R 562.1037365484107, X 1.0, T 1.45, B 1.0, tier 2, on-trend ⇒ 220‰; stipulate `u = 0.12` ⇒ 120 < 220 ⇒ **hyped**.)
```
M×R        = 1.352 × 562.1037365484107 = 759.9642518134513
×X 1.0     = 759.9642518134513
×T 1.45    = 1101.9481651295044
×B 1.0     = 1101.9481651295044
×H 2.2     = 2424.2859632849097      → total = 2424
noHype     = RoundHalfAway(1101.9481651295044) = 1102   → HypeBonusLikes  = 2424 − 1102 = 1322
noTrend    = RoundHalfAway(759.9642518134513 × 2.2)
           = RoundHalfAway(1671.9213539895929) = 1672    → TrendBonusLikes = 2424 − 1672 =  752
```
**2424 likes**, `WasHyped = true`, `HypeBonusLikes = 1322`, `TrendBonusLikes = 752`.

**Worked example E-H2 — Creation 1 goes hyped.** (S 21, M 1.082, R 541.0511776651531, no trend, no boost, tier 0 ⇒ 78‰; `u = 0.05` ⇒ 50 < 78 ⇒ hyped.)
`1.082 × 541.0511776651531 = 585.4173742336957`; `× 2.2 = 1287.9182233141305` → **1288 likes**; `HypeBonusLikes = 1288 − 585 = 703`; `TrendBonusLikes = 0`.

**Worked example E-H3 — Creation 4 cannot hype.** S_eff 12 < 14 ⇒ permille 0 ⇒ `u` is still drawn, `hyped = false`, `H = 1.0`, likes **477** — bit-identical to Spec C's Creation 4.

### 4.2 Economy bound (the F5 reconciliation — mandatory)

Stipulation: **25 % of posts are on-trend** (one trending topic of 12 rotating weekly; a pure trend-chaser tanks Freshness, so 25 % is the honest steady state). `E[H] = 1 + p·(2.2 − 1) = 1 + 1.2p`.

| Play state | tier | typical S_eff | p(off) | p(on) | p @25 % | **E[H]** | Δ likes & income / post |
|---|---|---|---|---|---|---|---|
| Stock, posts 1–5 | 0 | 21 | 78‰ | 133‰ | 0.09175 | **1.1101** | **+11.0 %** |
| Early-mid, post ~10 | 1 | 21 | 103‰ | 158‰ | 0.11675 | **1.1401** | **+14.0 %** |
| Mid, post ~20 | 2 | 24 | 165‰ | 220‰ | 0.17875 | **1.2145** | **+21.5 %** |
| Maxed, post 35+ | 3 | 28 | 251‰ | 306‰ | 0.26475 | **1.3177** | **+31.8 %** |

Net against Spec B's **F5** logged drift (−19 % at post 10, ≈−21 % at post 15, −19 % onward):

| Post | approved table | after F5 | × E[H] | vs approved |
|---|---|---|---|---|
| 10 | $46.3 | $37.5 | $42.8 | **−7.6 %** |
| 15 | $68.7 | $54.3 | $65.9 | **−4.1 %** |
| ~20 | $97.2 | $78.7 | $95.6 | **−1.6 %** |
| 35+ | — | ×0.81 | ×1.3177 | **+6.7 %** |

**Verdict: hype is a restorative, not an inflator.** Through post ~30 it approaches the human-approved Stage-2 cash table **from below** and never exceeds it; only at full max (all 8 gear items, Expert) does it over-correct by ~7 %, and SPEC-money-gear F1 already logged that cash has no sink there. Followers move by the same factor (conversion is linear in likes), so milestone crossings accelerate proportionally — no separate correction needed. **Do not additionally patch the income formula** (the F2 "never double-nerf, never pre-tune" precedent).

### 4.3 Presentation (data + trigger only — burst frame is Phase 3/4)

`SimulationFacade.PostHyped : Action<ContentPiece>`, fired immediately after `PostPublished`, only when `WasHyped`. Pre-publish, the score-preview screen may show `HYPE CHANCE 22 %` from the pure query `MasteryService.HypePermilleFor(sEff, onTrend, topicId)` — informative, never a promise. Post card shows the badge + `+1322 from hype`.

## 5. Specialization, churn, and the Pivot Announcement

**Specialization** = the topic with the highest tier; ties broken by **higher XP**, then by **catalog order** (§2). Requires `tier >= MinSpecializationTier (1)`; otherwise `SpecializationTopicId == ""` (no badge). Derived, never stored.

**Audience-expectation churn** — applied at publish, **after** the `ContentPiece` is built (so the post's own reach is priced on the pre-churn follower count), routed through the existing single `FollowersChanged` funnel:
```
if (SpecializationTier < cfg.OffSpecChurnMinTier)      return 0     // only Experts have expectations
if (postedTopicId == SpecializationTopicId)            return 0
step1 = state.Followers * cfg.OffSpecChurnPermille / 1000                                  // int floor
step2 = step1 * cfg.OffSpecChurnTierSoftenPermille[TierFor(postedTopicId)] / 1000          // int floor
step3 = min(step2, cfg.OffSpecChurnMaxPerPost)                                             // per-post cap
step4 = IsPivotGraceActive ? step3 * cfg.PivotGraceChurnPermille / 1000 : step3            // int floor
churn = min(step4, state.Followers)
state.Followers = max(0, state.Followers - churn);  if (churn != 0) FollowersChanged(state.Followers, -churn)
```
Term order pinned; every step is integer floor. **⚠ ORCHESTRATOR GATE AMENDMENT (2026-08-24):** the architect's draft applied the grace multiplier *before* the per-post cap, which made the Pivot Announcement inert above ~40K followers (grace result still above the cap → capped identically) — contradicting the draft's own worked table and R6's intent. Amended as shown: **cap first (step3), grace after (step4)**. The worked table below is authoritative and consistent with this order. **Milestones are structurally safe on a negative delta** — verified: `MilestoneService.Evaluate` only ever *adds* ids when `Threshold <= followers`, never unclaims, never re-pays (`MilestoneService.cs:86-110`).

**Worked churn table (test E12) — Expert specialist posts an off-spec topic:**

| Followers | posted-topic tier 0 | tier 1 | tier 2 | tier 3 | tier 0 **in grace** |
|---|---|---|---|---|---|
| 100 | **0** | 0 | 0 | 0 | 0 |
| 249 / 250 | **0 / 1** | 0 / 0 | 0 / 0 | 0 | 0 / 0 |
| **1 000** | **4** | **3** | **1** | **0** | **1** |
| **10 000** | **40** | **30** | **16** | **0** | **10** |
| 10 250 | **40** *(cap first binds)* | 30 | 16 | 0 | 10 |
| 100 000 | **40** | 40 | 40 | 0 | 10 |

Reading: at 1 K an off-spec post costs 4 followers against a ~82-follower gain (**4.9 %**); at 10 K it costs 40 against ~180 (**22 %**, the peak sting); above ~10 K the flat cap makes it decay in relative terms. It is **structurally impossible below 250 followers** and impossible before Expert — a beginner can never be hurt by this rule. Grinding the new topic buys it down (tier 1 → −25 %, tier 2 → −60 %, tier 3 → 0), which *is* R6's organic switch: the churn ends when the audience has actually followed you.

`ContentPiece` gains `public int OffSpecChurn;` (attribution for the post card: *"−4 · your audience came for gaming"*).

**Pivot Announcement.** Surface: **Profile**, under the specialization badge — `ANNOUNCE A PIVOT`, enabled only when `SpecializationTier == 3 && CanAnnouncePivot`. Blanket, no target topic (a target would need a picker screen and a second save key for zero mechanical gain — the posted topic's own tier already provides the directional soften). **Costs no energy and no ticks**: it is a post *about* content, not content, and charging a tick would force it through Spec B's clock-pause choke point while charging energy would tax the exact transition the mechanic exists to assist. It is cooldown-gated instead.

One save key does both jobs. `GameState.LastPivotAnnounceTick` (`PivotNeverAnnounced = -1`), mirroring `LastUsernameChangeTick`:
```
IsPivotGraceActive  = last >= 0 && clock.TotalTicks - last <  PivotGraceDays    * TicksPerGameDay   // 56
CanAnnouncePivot    = last <  0 || clock.TotalTicks - last >= PivotCooldownDays * TicksPerGameDay   // 168
```
**Boundary table (TicksPerGameDay 8 ⇒ 56 / 168 ticks; test E14):**

| # | LastPivotAnnounceTick | clock.TotalTicks | GraceActive | CanAnnounce | GraceDaysRemaining | DaysUntilAvailable |
|---|---|---|---|---|---|---|
| P1 | −1 | 40 | false | **true** | 0 | 0 |
| P2 | 100 | 100 | **true** | false | **7** | **21** |
| P3 | 100 | 155 | **true** | false | **1** | **15** |
| P4 | 100 | 156 | **false** | false | 0 | **14** |
| P5 | 100 | 267 | false | false | 0 | **1** |
| P6 | 100 | 268 | false | **true** | 0 | **0** |

7 days of grace then 14 days of lockout = 21 in-game days ≈ **11.2 real minutes** at Spec B's 32 s/day. `TryAnnouncePivot()` returns false (no mutation, no event) when not Expert or on cooldown; on success it sets the tick, fires `PivotAnnounced`, and the caller should `SaveController.ForceSave()` (the rename precedent, SPEC-content-identity §6).

## 6. API

```
namespace Game.Core.Mastery

public interface IMasteryProvider { int TierFor(string topicId); }        // Spec C's; null provider => 0

public sealed class MasteryService : IMasteryProvider {
    public MasteryService(GameState state, GameClock clock, MasteryConfig cfg,
                          IReadOnlyList<string> topicIdsInCatalogOrder);

    public int    XpFor(string topicId);                 // 0 when absent
    public int    TierFor(string topicId);               // 0..3
    public string TierName(int tier);
    public int    XpToNextTier(string topicId);          // 0 at Expert
    public string SpecializationTopicId { get; }         // "" == none
    public int    SpecializationTier { get; }

    public int  GrantXp(string topicId, int sRaw);       // returns xp granted; fires the two events
    public int  HypePermilleFor(int sEff, bool onTrend, string topicId);   // pure query, no RNG
    public int  ApplyOffSpecChurn(string postedTopicId); // returns followers removed (>= 0)

    public bool CanAnnouncePivot { get; }   public bool IsPivotGraceActive { get; }
    public int  TicksUntilPivotAvailable { get; }  public int DaysUntilPivotAvailable { get; }
    public int  PivotGraceDaysRemaining { get; }
    public bool TryAnnouncePivot();

    public event Action<string,int,int> MasteryXpGained;        // topicId, gained, newTotal
    public event Action<string,int>     MasteryTierUp;          // topicId, newTier
    public event Action<string,string>  SpecializationChanged;  // newTopicId, previousTopicId ("" == none)
    public event Action                 PivotAnnounced;
    public event Action<int,int>        FollowersChanged;       // newTotal, delta (NEGATIVE) — EventService pattern
}
```
**Facade (amends Spec C §7's tail — FLAG E1):** the last optional param becomes `MasteryConfig mastery = null`; the facade constructs `MasteryService` **last, after `Milestones`** (so the milestone handler is still the first `FollowersChanged` subscriber), exposes `public MasteryService Mastery { get; }` (null when the config is null), forwards `Mastery.FollowersChanged` into its own funnel exactly as `Events.FollowersChanged` is forwarded (`SimulationFacade.cs:146`), and passes **itself** (`Mastery`) as the `IMasteryProvider` into `CreationSession`. New forwarded facade events: `MasteryXpGained`, `MasteryTierUp`, `SpecializationChanged`, `PostHyped`, `PivotAnnounced`.

**Publish-path order (pinned, both the legacy and plan overloads):** scores → `u5` → trend → boost → **hype roll** → `ComputeTotal(…,H)` → build & register piece → `PostPublished` → `PostHyped` (if hyped) → `Mastery?.GrantXp(topicId, S_raw)` → `Mastery?.ApplyOffSpecChurn(topicId)` → `Events?.OnPostPublished`. XP and churn run on **both** overloads (mastery is a game system, not a scoring system); with `Mastery == null` every one of the 404 existing tests and Spec C's C15 golden parity test is untouched.

## 7. Save — the authoritative v5 key order

**Spec E adds 2 state keys and 3 post keys, all `TryGet`-defaulted, appended to Spec A's `MigrationV4ToV5`. No v6.**

`GameState`: `List<TopicMastery> TopicMasteries` (POCO list — `GameState` forbids Dictionary; this mirrors `List<ContentPiece>`), `int LastPivotAnnounceTick = PivotNeverAnnounced`.

**House-rule ruling on `masteryXp`: TryGet, not Require.** `claimedMilestoneIds` is Require because a vanished key would *re-pay every milestone* — a money-duplication hazard. A vanished `masteryXp` re-grants nothing; it costs the player bonuses and defaults benignly to tier 0. The nearer precedent is `ownedGearIds`, which is a purchase record and reads with **TryGet** (`SaveCodec.cs:141`). TryGet it is.

**§7.1 — the one authoritative v5 `state` write order** (this spec is last in the chain and rules it once; A/C/D each asserted an adjacency the others break, so exactly one edit is unavoidable either way):
```
seed, followers, cash, energy, nextPostIndex, clockTotalTicks,
pendingEventId, lastEventTick, nextPostReachBonusPercent, pendingMilestoneId,
username, lastUsernameChangeTick, lastPivotAnnounceTick,                  ← all scalars, contiguous
ownedGearIds, recentTopicIds, recentEventIds, recentCardIds,
claimedMilestoneIds, masteryXp, posts                                     ← all arrays, contiguous
```
This restores the shipped codec's shape (scalars then arrays, `SaveCodec.cs:24-66`); Spec D's placement of the `recentCardIds` **array** inside the scalar block is the deviation being corrected. `masteryXp` is written **sorted ascending by `topicId` (ordinal)** and skips entries with `Xp <= 0`, like `ownedGearIds`/`claimedMilestoneIds`:
```json
"masteryXp": [ { "topicId": "cooking", "xp": 372 }, { "topicId": "gaming", "xp": 124 } ]
```

**§7.2 — authoritative v5 `posts[]` key tail:**
```
… "boostBonusPercent", "burnoutPermille", "production", "engagement",
  "formatId", "polishCardId", "wasHyped", "hypeBonusLikes", "offSpecChurn", "daysCompleted"
```
Read defaults: `wasHyped` → `false`, `hypeBonusLikes` → `0`, `offSpecChurn` → `0`.

**Append to `MigrationV4ToV5` (Spec A's file, config-free):**
```
if (!state.TryGet("lastPivotAnnounceTick", out _)) state["lastPivotAnnounceTick"] = Int(-1)
if (!state.TryGet("masteryXp", out _))             state["masteryXp"]             = Array()
foreach (post in root["state"]["posts"].Items) {
    if (!post.TryGet("wasHyped",       out _)) post["wasHyped"]       = Bool(false)
    if (!post.TryGet("hypeBonusLikes", out _)) post["hypeBonusLikes"] = Int(0)
    if (!post.TryGet("offSpecChurn",   out _)) post["offSpecChurn"]   = Int(0)
}
```
**Soft validation:** **S25** `masteryXp` entry with `xp < 0` → clamp 0, warn `mastery-xp-repaired`; `xp > 100000` → clamp, same warning. **S26** duplicate `topicId` in `masteryXp` → keep the **larger** xp, warn `duplicate-mastery-topic:{id}`. **S27** `lastPivotAnnounceTick < -1` → `-1`, warn `pivot-tick-repaired`. An **unknown `topicId` is kept verbatim and is inert** (S9 semantics — never destroy progress because an asset was renamed).

**Authorized existing-test edits (exhaustive; anything else red is a spec bug):** `SaveRoundTripTests.Save_ProducesExpectedJsonText` — rewrite the expected literal to §7.1/§7.2 in full; `SaveMigrationTests` — add the 5 new-key assertions; **Spec A test 21's adjacency literal** becomes `"lastUsernameChangeTick": 41,\n    "lastPivotAnnounceTick": -1,\n    "ownedGearIds"`; **Spec D test 9's state-key leg** re-targets `recentCardIds` to between `recentEventIds` and `claimedMilestoneIds` (its 4 post-key adjacency assertions are unaffected).

## 8. Presentation (describe, don't script)

- **Concept screen** (Spec C): each of the 12 topic tiles carries a tier pip row (0–3 filled) and the specialization tile carries the **badge**; tier name + `XpToNextTier` in the tile's sub-label.
- **Score preview:** a `HYPE CHANCE nn %` chip beside the burnout chip.
- **Profile:** specialization badge + tier name headline (`"COOKING · EXPERT"`), a 12-row mastery list sorted by tier then XP, and the `ANNOUNCE A PIVOT` button (55 % opacity + `ShopMotion` disabled shake when gated, with `DaysUntilPivotAvailable` in the caption; during grace it reads `PIVOTING · {n} DAYS LEFT`).
- **Toasts:** tier-up (`MasteryTierUp`), specialization change (`SpecializationChanged`), churn (`AudienceChurned` → *"−4 followers · they came for gaming"*), reusing the existing `TitlePopScale`.
- **Hype:** burst frame + badge, Phase 3/4; this spec supplies only `PostHyped` + `ContentPiece.WasHyped/HypeBonusLikes`.

## 9. Asset requests

**blender-artist: none** (2D pixel UI). **sprite-artist, Phase 3:** 9 new 16×16 topic icons (`comedy, tech, fashion, music, travel, art, study, pets, cozy` — must read next to the 3 existing icons in the kit palette); 1 mastery badge frame (9-slice) + 4 tier pip states; 1 hype burst frame (9-slice, additive) + 1 `HYPED` ribbon. Every one has a text-only fallback; none is a blocker.

## 10. Test cases (EditMode — 22 new)

1. `TopicCatalog_HasTwelveTopicsInPinnedOrder` — 12 assets, ids and order exactly §2; the 3 existing ids/scales/resistances **unchanged**.
2. `TopicRoster_AudienceScaleSumIsTwelve` — `Σ == 12.00` (tol 1e-5); every `freshnessResistance == 1.0`.
3. `TopicAffinity_RowsMatchSpecE` — the 12 Strong/Weak rows verbatim; tallies 24 Strong / 12 Weak; no id in both lists (extends Spec C test C6 to the full roster).
4. `MasteryXp_GainExactRows` — `3→13, 12→22, 17→27, 18→28, 21→31, 24→34, 30→40`.
5. `MasteryTier_ThresholdBoundaries` — xp `0→0, 119→0, 120→1, 359→1, 360→2, 799→2, 800→3, 5000→3`; `TierFor("nope") == 0`; `TierName` = the 4 §3 strings.
6. `MasteryLadder_PostCountsAtCalibrationScore` — 26 grants of `S_raw 21`: tier flips to 1 at post **4** (124), 2 at **12** (372), 3 at **26** (806); `MasteryTierUp` fires exactly **3** times.
7. `HypePermille_ExactRows` — the 10 rows H1–H10 of §4.
8. `HypeRoll_IsDeterministicAndDisjoint` — same `(seed, postIndex)` → same result; `hypeSeed(s,i) != postSeed(s,j) != craftSeed(s,j) != cardSeed(s,j)` for all `i,j ∈ 0..999`; **exactly one draw** even when permille is 0.
9. `Hype_LikeChainExactRows` — E-H1: **2424** likes, `HypeBonusLikes` **1322**, `TrendBonusLikes` **752**. E-H2: **1288**, bonus **703**, trend **0**. E-H3: **477**, `WasHyped == false`, bonus **0**.
10. `Hype_OffIsBitIdentical` — 200 posts with `Mastery == null` vs `H = 1.0`: `TotalLikesTarget`/`DailyLikes`/`RngFactor` bit-identical to the pre-Spec-E golden.
11. `Specialization_DerivationAndTieBreaks` — `{}` → `""`, tier 0; `{gaming:119}` → `""`; `{gaming:120}` → `gaming`; `{gaming:360, cooking:800}` → `cooking`; `{gaming:800, cooking:900}` → `cooking`; `{gaming:800, cooking:800}` → **`gaming`** (catalog order).
12. `OffSpecChurn_ExactRows` — every cell of §5's 6×5 table (per the amended cap-then-grace order).
13. `OffSpecChurn_GatesAndFunnel` — no churn below Expert; none on the spec topic itself; `FollowersChanged` fires **once** with a **negative** delta and **only** when churn != 0; `Followers` never goes below 0; `ClaimedMilestoneIds` is **unchanged** after a churn that drops the player back under a claimed threshold, and no cash is credited.
14. `Pivot_CooldownAndGraceBoundaries` — rows P1–P6 of §5.
15. `Pivot_TryAnnounce` — from P1 as an Expert → true, tick stamped, `PivotAnnounced` fired **once**; from P2 → false, **0** events, no mutation; as a non-Expert → false, 0 events; **no energy and no ticks consumed** in every case.
16. `Pivot_SoftensChurn` — 10 000 followers, tier-0 off-spec post: **40** outside grace, **10** inside; **100 000 followers: 40 outside grace, 10 inside** (grace applies after the cap — the amendment's pin).
17. `MasteryProvider_FeedsCreation` — `CreationSession` built with a `MasteryService` at tier 2 gets budget `12 + gear + 2` and `MasteryScoreBonus 0.7`; with a null provider, `12 + gear + 0`.
18. `Publish_GrantsXpOnBothOverloads` — legacy `TryPublishPost(topicId)` and plan `TryPublishPost(plan)` both grant `10 + S_raw`; **`S_raw`, not `S_eff`** (burnout post: S_raw 18 → **28** XP, not 22).
19. `Facade_MasteryOptOut` — no `MasteryConfig`: `Mastery == null`, no XP, no churn, no hype, every existing test's behaviour identical.
20. `Migration_V4ToV5_AddsMasteryDefaults` — v4 fixture → `masteryXp == []`, `lastPivotAnnounceTick == -1`, posts `wasHyped false / hypeBonusLikes 0 / offSpecChurn 0`, every other field byte-identical.
21. `Save_V5_AuthoritativeKeyOrderAndRoundTrip` — the full §7.1 + §7.2 order asserted as one literal; `masteryXp` sorted ordinal, zero-xp entries omitted; reload → equal.
22. `SoftRepair_MasteryAndPivot` — S25 (`xp: -5` → 0 + warning), S26 (duplicate topic → larger kept + warning), S27 (`-7` → −1 + warning); an unknown `topicId` is **kept verbatim with no warning** and yields tier 0.

## 11. Implementation order (each step leaves the project compiling and green)

0. *(prereq)* Specs A, B, D, and **Spec C steps 1–5, built with `MasteryConfig mastery = null` per §6 / FLAG E1.**
1. `TopicMastery`, `MasteryConfig`, tier math, `IMasteryProvider` impl skeleton + tests 4, 5, 6. *(pure, nothing wired)*
2. `MasteryService` XP + specialization + events + tests 11, 17.
3. `GameState.TopicMasteries`/`LastPivotAnnounceTick` + codec + `MigrationV4ToV5` clauses + S25–S27 + the authoritative key order + tests 20, 21, 22 + the 4 authorized existing-test edits (§7.2).
4. `LikeCurve` 6-arg overload + `ContentPiece.WasHyped/HypeBonusLikes` + hype roll in `PublishPostInternal` + facade `PostHyped` + tests 7, 8, 9, **10**.
5. Churn + `ContentPiece.OffSpecChurn` + facade funnel forwarding + tests 12, 13.
6. Pivot Announcement + tests 14, 15, 16.
7. Facade tail (`MasteryConfig`), XP/churn grant order, opt-out + tests 18, 19.
8. `MasteryConfigSO` + asset + **9 new TopicSO assets** + affinity rows on all 12 + `GameBootstrap` wiring **in both entry points** + tests 1, 2, 3.
9. Presentation: tier pips, badge, hype chip, Profile mastery list + pivot button, toasts.
10. Evidence: a recorded run showing a tier-up toast, a hyped post, and an off-spec churn toast; full XML test run.

## 12. Tuning levers (priority order)

1. **`XpBase` (10)** — the whole ladder's speed. 14 ⇒ Expert at ~19 focused posts; 7 ⇒ ~35.
2. **`HypeReachMultiplier` (2.2)** — the size of the spike *and* the entire §4.2 economy correction. Changing it invalidates the F5 reconciliation; re-run the table.
3. **`HypeScorePermillePerPoint` (9)** — how much hype is a skill reward vs a lottery. Raising it steepens the specialist's advantage.
4. **`HypeMinScoreSum` (14)** — the "bad posts never go viral" gate. Never lower below 12 or burnout posts start hyping.
5. **`OffSpecChurnPermille` (4) / `MaxPerPost` (40)** — the sting. 3/30 makes it a whisper; **do not exceed 6** or a 10 K creator loses a third of a post per dabble.
6. **`freshnessResistance`** — per-topic, currently uniform 1.0. **Do not touch** without re-running Spec D §3.1's crossover arithmetic.

## 13. Out of scope

Gear numbers and the PC speed mechanic (Spec F) · hype burst VFX/badge art (Phase 3/4) · staff, sponsorships, brand deals keyed to specialization · a hard specialization lock or a "reset mastery" action · per-topic follower segments · mastery-gated topic unlocks · XP from anything but publishing · multi-topic collabs · localisation of tier names.
