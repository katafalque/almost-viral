# SPEC-content-creation.md — The creation process (PLAN-content-depth R3, Spec C)

**Status:** ready for implementer. **Owns:** the 3-stage creation session, formats, topic×format affinity, effort allocation, opportunity cards, the final-score formula, preview/publish parity. **Does not own:** score weighting (Spec D — read first), time/energy/burnout envelope (Spec B), mastery tiers (E), gear numbers (F). **Consumes Spec D's `ScoreSet`/`ScoreWeighting` and Spec B's `PacingService`.**

*(Architect-authored 2026-08-24, orchestrator-saved. Shared C+D flag table with orchestrator rulings at the end of this file.)*

## 1. Goal

Making a video stops being a button. You pick what it's *about* and what *shape* it is — and some pairs sing (a cooking tutorial) while others fight (a comedy review). Then, while your character films and edits, you spend a limited pool of effort across the four things you can actually control, knowing the format decides which of them the algorithm cares about. Finally you get one small gambler's choice: two opportunity cards and the option to just ship it. Three commits, three in-game hours each. The dice are still in the room — they just stopped being the dungeon master.

## 2. Verified facts this is built on

| Fact | Source |
|---|---|
| `PublishPostInternal` draws exactly u1..u4 (scores) then u5 (reach), from `postSeed = seed·0x9E3779B97F4A7C15 + (postIndex+1)·0xD1B54A32D192ED03` | `SimulationFacade.cs:215-220` |
| `ScorePreviewCalculator.Peek` byte-duplicates that seed + draw order in Presentation | `Simulation/ScorePreviewCalculator.cs:35-39` |
| Optional-ctor-params-appended-last is the house opt-in pattern (`Energy`/`Events`/`Milestones` are null when not supplied) | `SimulationFacade.cs:71-82, 130-163` |
| Current flow: `TopicSelectFlowState → CreatingFlowState` (2.5 s real-time) `→ ScorePreviewFlowState → PublishPending()` | `Flow/CreatingFlowState.cs:16-67`, `UIRootController.cs:743-748` |
| Weighted-pick-with-history is already the house pattern (events, trends) | `Core/Events/*`, `Core/Trends/TrendSelector.cs` |
| Stock profile: Creativity baseline 6.0, Visuals 5.6, variance 4.0 | `Data/CreatorProfile.asset:16-18` |

## 3. The three stages

Spec B binds this: clock **paused** for the whole modal; `CreationStageTicks = {1,1,1}`; one tick charged per **commit**; energy 50 charged at publish only; mid-creation background/quit force-cancels and the session is never persisted.

| Stage | Player decides | Resolves | Cost |
|---|---|---|---|
| **1 Concept** | topic + format (trend flag visible) | **Freshness** locks (`ScoreGenerator.ComputeFreshness`, zero RNG); affinity tier locks | 1 tick on commit |
| **2 Production** | allocate the effort budget across **Creativity / Visuals / Production / Engagement** while the character plays the creating animations | those four category scores (live-previewed **exactly**, §6) | 1 tick on commit |
| **3 Polish** | one of **3 options**: 2 drawn opportunity cards + "Ship it as is" | card deltas applied, final `ScoreSet` | 1 tick on commit |

Then the existing ScorePreview screen (now 5 pips + burnout strike-through) and the Post button, which costs no tick and spends the 50 energy.

### 3.1 Freshness is shown but not allocatable — logged deviation (FLAG F-C1)

The plan guardrail says "sliders ARE the categories". **Four sliders, five categories.** Freshness cannot be bought with effort without breaking two *gated, shipped* promises: `SPEC-money-gear.md:250` ("gear never touches Freshness… gear that offset it would pre-emptively defuse the next stage's core mechanic") and `SPEC-trends.md:182` ("that promise was made specifically to protect this stage and is now cashed in"). Spec D §3.1 then shows the trend crossover collapses if Freshness becomes purchasable.

The resolution is cheaper than it looks and is arguably a better design: **Concept decides Freshness (the situation), Production decides the other four (the work), Polish can nudge any of the four.** The stage structure maps 1:1 onto the categories, the player sees five pips throughout, and no locked mechanic dies. Opportunity cards are forbidden a nonzero Freshness delta (validated).

## 4. Data

### 4.1 Formats

```
Game.Core:
  FormatDef { string Id; FormatWeights Weights; double[] CategoryBias;   // len 5, F entry MUST be 0
              static FormatDef Fallback; }                                // Balanced weights, zero bias
  FormatCatalog { FormatCatalog(IEnumerable<FormatDef>); bool TryGet(id, out FormatDef);
                  FormatWeights WeightsFor(string formatId);              // "" / unknown -> Balanced }

Game.Data:
  FormatSO : ScriptableObject   // mirrors TopicSO's shape exactly
    _id, _displayName, _icon (Sprite), _accentColor, _flavorText,
    [Range(100,300)] _weightCreativity, _weightVisuals, _weightProduction, _weightEngagement,   // Σ == 750
    [Range(-1f,1f)]  _biasCreativity, _biasVisuals, _biasProduction, _biasEngagement,
    ToCore()
  FormatCatalogSO : ScriptableObject { List<FormatSO> _formats }          // mirrors TopicCatalogSO
```
Assets: `Assets/_Game/Data/Formats/Format_{Tutorial,Vlog,Challenge,Review,Story}.asset` + `FormatCatalog.asset`. Values = Spec D §3.2 table. Adding a 6th format is zero-code.

### 4.2 Topic × format affinity — sparse, authored on the topic

**Data shape.** `TopicSO` gains `List<string> _strongFormatIds` and `List<string> _weakFormatIds`. Unlisted = Neutral. This is deliberately *not* a 12×5 grid asset: a designer adding a topic authors that topic's own row and touches nothing else, preserving the proven zero-code-add property, and adding a format doesn't force-edit 12 assets.

**Authoring rules (validated by test C6):** 1–2 Strong and 1–2 Weak per topic; no id in both lists; unknown ids are **inert, not errors** (S9 semantics).

**Core:** `TopicDef` gains two appended-optional ctor params (`strongFormats = null, weakFormats = null`) so every existing `new TopicDef(id, scale, resistance)` call site and test compiles unchanged.
```
AffinityPermille(TopicDef t, string formatId, CreationConfig cfg)
    -> 1150 (Strong) | 1000 (Neutral) | 850 (Weak)
```

**Provisional 12-topic matrix — Spec E owns the final list and may re-author every row freely. Only the shape and the authoring rules above are binding (FLAG F-C8).**

| Topic | Strong | Weak | | Topic | Strong | Weak |
|---|---|---|---|---|---|---|
| gaming | challenge, review | story | | travel | vlog, story | review |
| cooking | tutorial, vlog | challenge | | art | tutorial, story | challenge |
| fitness | tutorial, challenge | review | | comedy | challenge, vlog | review |
| fashion | story, vlog | tutorial | | study | tutorial, review | vlog |
| tech | review, tutorial | vlog | | pets | vlog, challenge | review |
| music | story, challenge | tutorial | | cozy | vlog, story | challenge |

Tallies: Strong — tutorial 5, vlog 6, challenge 5, review 3, story 5 (= 24 = 12×2) ✓. Weak — story 1, challenge 3, review 4, tutorial 2, vlog 2 (= 12) ✓.

### 4.3 Effort budget, caps, yield

```
Game.Core:
  CreationConfig {
      int    BasePoints             = 12;
      int    BaseCategoryCap        = 6;
      double CategoryFloor          = 1.0;        // score at 0 points, before bias/gear/mastery
      double[] EffortYield          = {0.0, 1.6, 3.0, 4.2, 5.2, 6.0, 6.6, 7.0, 7.2};   // index = points, 0..8
      double RngJitterSpan          = 1.0;
      int[]    MasteryPointsByTier      = {0, 1, 2, 3};                 // Spec E supplies the tier
      double[] MasteryScoreBonusByTier  = {0.0, 0.3, 0.7, 1.2};
      double[] MasteryCategoryWeight    = {1.0, 0.0, 0.5, 0.5, 1.0};    // by ScoreCategory; F is 0 — locked
      int StrongAffinityPermille = 1150, NeutralAffinityPermille = 1000, WeakAffinityPermille = 850;
      int CardsDrawn = 2;  int CardHistoryLength = 6;
      static CreationConfig Default();            // frozen fixture (project policy F3)
  }

  EffortModifiers {                               // *** SPEC F FILLS THIS. Placeholder = None. ***
      int      BonusPoints;                       // 0 stock … +6 full kit (placeholder)
      int[]    CategoryCapBonus;                  // len 5, F entry must be 0
      double[] CategoryBaselineBonus;             // len 5, F entry must be 0 (SPEC-money-gear:250)
      static readonly EffortModifiers None;
  }

  interface IMasteryProvider { int TierFor(string topicId); }   // *** SPEC E FILLS THIS. null => tier 0. ***
```

```
EffortBudget = cfg.BasePoints + gear.BonusPoints + cfg.MasteryPointsByTier[tier]     // 12 … 21
CapFor(c)    = (c == Freshness) ? 0 : cfg.BaseCategoryCap + gear.CategoryCapBonus[c] // 6 … 8
```
`EffortYield` deltas are 1.6, 1.4, 1.2, 1.0, 0.8, 0.6, 0.4, 0.2 — **diminishing returns are a data table**, not a formula, so a designer retunes without touching code. Points above index 8 clamp to the last entry. Validation: strictly non-decreasing, `[0] == 0`, and `Σ CapFor(allocatable) ≥ EffortBudget` (stock 24 ≥ 12; maxed placeholder 29 ≥ 21).

*(Orchestrator note at gate: the Creation-3 placeholder caps `{0,0,+2,+1,0}` sum to 27, not the 29 quoted in test 24's "maxed placeholder kit" — the full-kit placeholder is not defined in this spec. Spec F owns the real table (F-C9); implementer computes test 24's maxed figure from Spec F's final grid.)*

### 4.4 Opportunity cards — a new SO type

```
Game.Core:
  [Flags] enum OpportunityTrigger { Always=0, RequiresTrend=1, RequiresOffTrend=2,
                                    RequiresHighEffort=4,     // ≥80% of budget spent
                                    RequiresLowFreshness=8 }  // F <= 4
  OpportunityCardDef {
      string Id, Title, BodyText;
      float  Weight;                    // > 0
      OpportunityTrigger Triggers;
      string RequiredFormatId;          // "" = any
      int MinFollowers, MaxFollowers;   // 0 = unbounded (mirrors EventDef.cs:17-18)
      int[] CategoryDelta;              // len 5, ints; Freshness entry MUST be 0 (validated)
      int   ReachPercent;               // -50..+100 (mirrors GameState.BoostPercentMin/Max)
      bool  IsSkip;
  }
  OpportunityCardCatalog { ... TryGet(id, out def); IReadOnlyList<OpportunityCardDef> All; }

Game.Data: OpportunityCardSO + OpportunityCardCatalogSO   // shaped exactly like EventSO/EventCatalogSO
```

**Draw rules — deterministic, own RNG stream.** Drawn at `CommitProduction()` (so `RequiresHighEffort` can read the allocation), from
```
cardSeed = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0x27BB2EE687B0B0FDUL
```
Eligible = trigger mask satisfied ∧ (`RequiredFormatId` empty or matching) ∧ follower window ∧ `Id ∉ state.RecentCardIds` ∧ `!IsSkip`. Then **weighted pick without replacement, `CardsDrawn = 2`**, using the existing weighted-selection helper (same as `TrendSelector`/`EventService`). The skip card `card_ship_it` is **appended last, always**, and is never in the pool — so the player always sees 3 options and at least one is neutral. Pool < 2 ⇒ show what exists + skip, never throw (mirrors `TrendSelector`'s `candidates.Count == 0` grace).

`state.RecentCardIds` is pushed **at publish, with the chosen id only** (a card you declined stays offerable) — mirroring `SPEC-events.md`'s "pushed at resolve, not at fire". Capped at `CardHistoryLength = 6` (design) / `GameState.MaxRecentCardIds = 8` (structural).

**4 launch cards + skip (Phase 3 authors 10–14 total):**

| Id | Title | Triggers | ΔC | ΔF | ΔV | ΔP | ΔE | Reach% | Weight |
|---|---|---|---|---|---|---|---|---|---|
| `card_trending_sound` | "A trending sound just blew up. Use it?" | Always | −1 | 0 | 0 | 0 | **+2** | 0 | 1.0 |
| `card_reshoot` | "Reshoot the messy take." | Always | 0 | 0 | **+1** | **+1** | −1 | 0 | 1.0 |
| `card_clickbait_thumb` | "Slap a clickbait thumbnail on it." | Always | **−2** | 0 | 0 | 0 | +1 | **+20** | 0.8 |
| `card_pin_comment` | "Pin a comment that starts an argument." | Always | 0 | 0 | −1 | −1 | **+2** | 0 | 0.7 |
| `card_ship_it` | "Ship it as is." | `IsSkip` | 0 | 0 | 0 | 0 | 0 | 0 | — |

`card_trending_sound` is the plan's own "+Trend synergy, −Authenticity" example, translated into this vocabulary. Every card is format-dependent in value: `card_clickbait_thumb` is a bargain in a Challenge (C 150‰, E 300‰) and a disaster in a Review (C 275‰, E 100‰) — that is the roguelike decision.

**`ReachPercent` composition (FLAG F-C5):** `boost = eventBoost × (1.0 + ReachPercent/100.0)`, feeding the **existing** 5th multiplicand (`LikeCurve.cs:46-51`) — no new `LikeCurve` parameter, no new save field on the like path. `ContentPiece.BoostBonusPercent` therefore becomes *combined* attribution; `ContentPiece.PolishCardId` keeps it recoverable.

## 5. The final-score formula

For each of the **four allocatable** categories `i ∈ {Creativity, Visuals, Production, Engagement}`:

```
raw_i = cfg.CategoryFloor                                            // 1.0
      + cfg.EffortYield[points_i] * (affinityPermille / 1000.0)
      + format.CategoryBias[i]
      + gear.CategoryBaselineBonus[i]
      + cfg.MasteryScoreBonusByTier[tier] * cfg.MasteryCategoryWeight[i]
      + (jitter_i - 0.5) * cfg.RngJitterSpan
score_i = clamp(RoundHalfAway(raw_i), 1, 10)

score_Freshness = ScoreGenerator.ComputeFreshness(state, topic, balanceCfg)     // UNCHANGED code, zero RNG

// then, for all five (Freshness delta is always 0):
score_i = clamp(score_i + chosenCard.CategoryDelta[i], 1, 10)

S_raw = ScoreWeighting.ScoreSum(scoreSet, format.Weights)             // Spec D §3
S_eff = PacingService.ApplyBurnout(S_raw, permille, cfg.MinEffectiveScoreSum)   // Spec B §4
```
Term order is **pinned** — do not reassociate; the worked examples depend on it.

**Affinity multiplies the yield, not the floor**, so a strong topic×format pairing rewards *investment* rather than handing out a flat bonus. Card deltas apply **after** rounding and clamping and are re-clamped, so a card can never push past 10 or below 1.

### 5.1 The RNG's role, bounded and quantified

`jitter_i = craftRng.NextDouble()`, four draws, in the pinned order **Creativity, Visuals, Production, Engagement**, all drawn **once at session construction** (§6). With `RngJitterSpan = 1.0` the shift is `∈ [−0.5, +0.5)` — **at most one pip per category, usually zero.**

Bound on the score sum: the four allocatable categories carry `1000 − 250 = 750‰`, so `|ΔA| ≤ 0.5 × 0.75 = 0.375` and `|ΔS| ≤ 3 × 0.375 = 1.125` before rounding — **S moves by at most 1 (2 in a rounding-aligned worst case)**. Compare the system it replaces: a triangular draw with `ScoreVariance = 4.0` swung a single category ±4 raw points (`ScoreGenerator.cs:57-65`). Randomness went from deciding the outcome to seasoning it. The remaining big dice are the untouched `u5` reach factor (`X = 0.85 + 0.30·u5`, ±15 %) and the trend — a clean fiction: **your craft is deterministic; the algorithm is not.**

### 5.2 RNG stream design — three disjoint streams

```
postSeed  = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex+1) * 0xD1B54A32D192ED03UL  // EXISTING, untouched
craftSeed = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex+1) * 0xC2B2AE3D27D4EB4FUL  // NEW: 4 jitter draws
cardSeed  = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex+1) * 0x27BB2EE687B0B0FDUL  // NEW: card draw
```
Three distinct odd multipliers on `(postIndex+1)` over a common base term — the same disjointness argument the shipped code already relies on, extended, not replaced.

**Stream-position preservation (non-negotiable, mirrors `SPEC-money-gear.md` §4.4 and `SPEC-trends.md` §8).** On the new plan path, `PublishPostInternal` still consumes **exactly four draws** from `postSeed` before `u5`, discarding them:
```
for (int i = 0; i < 4; i++) rng.NextDouble();   // stream-position preservation — DO NOT REMOVE
double u5 = rng.NextDouble();
```
Consequence, pinned by tests C15/C16: **`ContentPiece.RngFactor` is bit-identical whether a post is published via the legacy `TryPublishPost(topicId)` or the new `TryPublishPost(plan)`, at the same `postIndex`** — and every pre-existing saved seed still reproduces its old Creativity/Freshness/Visuals on the legacy path.

## 6. Session model & preview/publish parity

```
namespace Game.Core.Creation

public enum CreationStage { Concept, Production, Polish, Ready }

public readonly struct CreationPlan {                 // immutable value handed to publish
    public readonly string TopicId, FormatId, PolishCardId;   // PolishCardId "" == none
    public readonly int[] Points;                              // len 5, Freshness entry always 0
}

public readonly struct CreationContext {
    public readonly TopicDef Topic; public readonly FormatDef Format;
    public readonly int MasteryTier; public readonly EffortModifiers Gear;
    public readonly int PostIndex, Seed;
}

/// PURE. No RNG inside — jitter is passed in. This is what makes parity structural.
public static class CreationScoring {
    public static double[] DrawJitter(ref DeterministicRng craftRng);              // len 4, pinned order
    public static ScoreSet Evaluate(CreationPlan plan, GameState state,
                                    CreationContext ctx, CreationConfig cfg,
                                    BalanceConfig bal, OpportunityCardDef chosenCard,
                                    double[] jitter);
}

public sealed class CreationSession {
    public CreationStage Stage { get; }
    public string TopicId { get; }  public string FormatId { get; }
    public int EffortBudget { get; }  public int EffortSpent { get; }  public int EffortRemaining { get; }
    public int CapFor(ScoreCategory c);   public int PointsIn(ScoreCategory c);
    public int AffinityPermille { get; }  public int Freshness { get; }      // valid after Concept commit
    public IReadOnlyList<OpportunityCardDef> Options { get; }                // 3: 2 drawn + skip
    public int ChosenCardIndex { get; }                                      // -1 until chosen

    public bool TrySetConcept(string topicId, string formatId);   // Concept only
    public bool TryAllocate(ScoreCategory c, int delta);          // Production only; rejects Freshness
    public bool TryChooseCard(int index);                         // Polish only
    public ScoreSet PreviewScores();                              // EXACT from Concept commit onward
    public CreationPlan ToPlan();
    public event Action<CreationStage> StageChanged;
    public event Action ScoresChanged;
}
```

**Parity is now identity, not duplication.** The four jitter values are drawn **once, at session construction** (the moment `postIndex` is fixed), so every allocation change re-runs the same pure `Evaluate` on the same jitter array. The live preview during Production is therefore *exact* — it is not an estimate and it never lies. At publish, Core **recomputes** from the plan (Presentation cannot inject a forged score), and test C14 asserts recompute == preview.

`ScorePreviewCalculator.Peek` stops being a byte-copy of the read half of `PublishPost` and becomes a **thin forwarder** to `CreationSession.PreviewScores()`. The structural-duplication hazard called out in its own header (`ScorePreviewCalculator.cs:9-21`) is deleted, not managed. The legacy 5-arg `Peek` overload stays for the legacy path until Phase 4 retires it.

**What is previewable, when:**

| After | Exact | Estimate only |
|---|---|---|
| Concept commit | Freshness, affinity tier, format weights, effort budget & caps | — |
| Production commit | all 5 categories, `S_raw`, `M(S)` | — |
| Polish commit | final `ScoreSet`, `S_raw`, `S_eff` after burnout, `B` | like total (depends on `u5`, drawn at publish) |

Two live-recompute obligations for Presentation, both consequences of Spec B's tick-per-commit: **the trend can rotate on a stage commit** (re-read `Trends.MultiplierFor` after each commit; the multiplier is only locked at publish, `SPEC-trends.md` §1.6), and **burnout `k` can decrease mid-session** as a post ages out of the 8-tick window (re-read `Pacing.NextPostScorePermille` for display).

## 7. Facade surface

```
SimulationFacade(… , DayCycleConfig dayCycle = null,          // Spec B, existing tail
                     FormatCatalog formats = null,            // NEW, appended
                     OpportunityCardCatalog cards = null,
                     CreationConfig creation = null,
                     ScoringConfig scoring = null,
                     IMasteryProvider mastery = null)          // Spec E fills; null => tier 0

    public CreationSession Creation { get; }                   // null when formats == null
    public CreationSession BeginCreation();                    // throws if one is active
    public bool CommitCreationStage();                         // session commit + Pacing?.AdvanceStage(stageIndex)
    public void CancelCreation();                              // drops the session; mutates no GameState field
    public PublishAttempt TryPublishPost(CreationPlan plan);    // NEW overload; old string overload unchanged
```
`CommitCreationStage()` is the **single choke point** that pairs a stage commit with its tick — Presentation never calls `Pacing.AdvanceStage` directly, so the two can't desync. Null `formats` ⇒ `Creation == null`, `BeginCreation()` throws, `TryPublishPost(plan)` throws, and every one of the 404 existing tests is untouched (FLAG F-C22 pattern, identical to `Energy`/`Events`/`Milestones`).

**Cancel semantics (Spec B §5, binding):** the session object is simply dropped. No `GameState` mutation, no energy spent (it is charged at publish), committed ticks stand. `UIRootController.OnApplicationPause(true)` calls `CancelCreation()`, `Clock.IsPaused = false`, ends the modal. Copy: *"You lost your train of thought."*

## 8. Save additions

Spec D §5.1 already lists them — restated for the implementer's convenience, all **v5 `TryGet`-defaulted, no v6**:

| Owner | Key | Default |
|---|---|---|
| `ContentPiece` | `formatId` | `""` (⇒ `FormatWeights.Balanced`) |
| `ContentPiece` | `polishCardId` | `""` |
| `ContentPiece` | `production`, `engagement` | mean-fill (Spec D §5) |
| `GameState` | `recentCardIds` | `[]` |

The **session itself is never persisted** (Spec B §5). `GameState` gains nothing for it.

## 9. Four full worked creations

**Common stipulations (tests construct these inline):** followers 300, `u5 = 0.5 ⇒ X = 1.0`, `BalanceConfig.Default()`, `CreationConfig.Default()`, `ScoringConfig.Default()`.
`R(audienceScale 1.00) = 300·0.40 + 1.00·(40 + 22·√300) = 120 + 40 + 381.05117766515305 = **541.0511776651531**`
`R(audienceScale 1.05) = 120 + 1.05 × 421.05117766515305 = 120 + 442.1037365484107 = **562.1037365484107**`

---

### Creation 1 — "The competent newbie" (calibration anchor)

Stock: no gear (`EffortModifiers.None`), mastery tier **0**, budget `12 + 0 + 0 = 12`, caps 6/6/6/6.
Concept: topic **cooking** (`audienceScale 1.00`), format **Tutorial**. cooking ∈ tutorial's Strong ⇒ affinity **1150**. No recent cooking ⇒ **F = 10**. Not trending.
Production: **P 6, V 3, E 3, C 0** = 12. Jitter all `u = 0.5` ⇒ all `+0.0`. Tutorial bias: P **+0.5**, E **−0.5**.

| Cat | pts | yield | × 1.15 | + bias/gear/mastery | raw | score |
|---|---|---|---|---|---|---|
| C | 0 | 0.0 | 0.00 | +0 | `1.0 + 0.00` = **1.00** | **1** |
| V | 3 | 4.2 | 4.83 | +0 | `1.0 + 4.83` = **5.83** | **6** |
| P | 6 | 6.6 | 7.59 | +0.5 | `1.0 + 7.59 + 0.5` = **9.09** | **9** |
| E | 3 | 4.2 | 4.83 | −0.5 | `1.0 + 4.83 − 0.5` = **5.33** | **5** |
| F | — | — | — | — | — | **10** |

Polish: chose `card_ship_it` (all Δ 0). **ScoreSet = (1, 10, 6, 9, 5)**, RawSum 31.
`sumPermille = 125·1 + 250·10 + 175·6 + 300·9 + 150·5 = 125 + 2500 + 1050 + 2700 + 750 = **7125**`
`S = RoundHalfAway(3.0 × 7125 / 1000) = RoundHalfAway(21.375) = **21**`
`M = 0.2 + 0.002·441 = **1.082**`
`likes = RoundHalfAway(1.082 × 541.0511776651531 × 1.0 × 1.0 × 1.0) = RoundHalfAway(585.4173742336957) = **585**`

*Calibration note:* a competent stock player lands S ≈ 19–21 — the old steady state was S = 20, M = 1.000 (`SPEC-money-gear.md` §3.A). The new system starts the player exactly where the tuned economy expects them.

---

### Creation 2 — "Same player, wrong allocation" (the R3 skill-expression proof)

**Identical** to Creation 1 in every input — same stats, same topic, same format, same affinity, same F = 10, same jitter, same skip card — **except** the allocation: **C 6, E 6, V 0, P 0** = 12 (dumping into Tutorial's two weakest weights).

| Cat | pts | yield | × 1.15 | + bias | raw | score |
|---|---|---|---|---|---|---|
| C | 6 | 6.6 | 7.59 | +0 | `1.0 + 7.59` = **8.59** | **9** |
| V | 0 | 0.0 | 0.00 | +0 | **1.00** | **1** |
| P | 0 | 0.0 | 0.00 | +0.5 | `1.0 + 0.5` = **1.50** | **2** *(`RoundHalfAway(1.5)=2`)* |
| E | 6 | 6.6 | 7.59 | −0.5 | `1.0 + 7.59 − 0.5` = **8.09** | **8** |
| F | — | — | — | — | — | **10** |

**ScoreSet = (9, 10, 1, 2, 8)**, RawSum **30**.
`sumPermille = 125·9 + 250·10 + 175·1 + 300·2 + 150·8 = 1125 + 2500 + 175 + 600 + 1200 = **5600**`
`S = RoundHalfAway(16.8) = **17**` · `M = 0.2 + 0.002·289 = **0.778**`
`likes = RoundHalfAway(0.778 × 541.0511776651531) = RoundHalfAway(420.93781622349) = **421**`

> **585 vs 421 = +38.95 % for the good allocation, at identical stats and identical RNG.** And note the trap the UI must not fall into: the bad post has *31 vs 30* raw pips — a one-pip difference — yet 39 % fewer likes. The headline number on the score card must be **S**, never the pip total (Spec D §7).

---

### Creation 3 — "Mid-game, geared, Skilled, on-trend, with a card"

Gear (**placeholder — Spec F supplies the real table, FLAG F-C9**): `BonusPoints +3`; `CategoryCapBonus = {C 0, F 0, V +2, P +1, E 0}`; `CategoryBaselineBonus = {C 0, F 0, V +0.8, P +0.3, E 0}`.
Mastery tier **2 (Skilled)** ⇒ `+2` points; `MasteryScoreBonus 0.7` × `{1.0, 0, 0.5, 0.5, 1.0}` ⇒ C +0.7, V +0.35, P +0.35, E +0.7.
Budget `12 + 3 + 2 = **17**`; caps C 6, V 8, P 7, E 6.
Concept: topic **comedy** (`audienceScale 1.05`), format **Challenge**. comedy ∈ challenge's Strong ⇒ **1150**. comedy at lag 2 in `RecentTopicIds` ⇒ penalty 3, resistance 1.0 ⇒ **F = 7**. comedy **is trending** ⇒ `T = 1.45`.
Production: **E 6, V 6, C 4, P 1** = 17. Jitter `u = {0.9, 0.2, 0.5, 0.7}` ⇒ `{+0.4, −0.3, 0.0, +0.2}`. Challenge bias: P **−0.5**, E **+0.5**.

| Cat | pts | yield×1.15 | bias | gear | mastery | jitter | raw | score |
|---|---|---|---|---|---|---|---|---|
| C | 4 | 5.98 | 0 | 0 | +0.7 | +0.4 | `1.0+5.98+1.1` = **8.08** | **8** |
| V | 6 | 7.59 | 0 | +0.8 | +0.35 | −0.3 | `1.0+7.59+0.85` = **9.44** | **9** |
| P | 1 | 1.84 | −0.5 | +0.3 | +0.35 | 0.0 | `1.0+1.84+0.15` = **2.99** | **3** |
| E | 6 | 7.59 | +0.5 | 0 | +0.7 | +0.2 | `1.0+7.59+1.4` = **9.99** | **10** |
| F | — | — | — | — | — | — | — | **7** |

Polish: drew `{card_trending_sound, card_reshoot}` + skip; chose **`card_trending_sound`** (ΔC −1, ΔE +2) ⇒ C `8−1` = **7**; E `10+2 = 12 → clamp` **10**.
**ScoreSet = (7, 7, 9, 3, 10)**, RawSum 36.
`sumPermille = 150·7 + 250·7 + 200·9 + 100·3 + 300·10 = 1050 + 1750 + 1800 + 300 + 3000 = **7900**`
`S = RoundHalfAway(23.7) = **24**` · `M = 0.2 + 0.002·576 = **1.352**`
```
M × R      = 1.352 × 562.1037365484107 = 759.9642518134513
× X (1.0)  = 759.9642518134513
× T (1.45) = 1101.9481651295044
× B (1.0)  = 1101.9481651295044          → likes = 1102
baseline   = RoundHalfAway(759.9642518134513) = 760
TrendBonusLikes = 1102 − 760 = 342
```
**1102 likes**, `WasOnTrend = true`, `TrendBonusLikes = 342`, `BoostBonusPercent = 0`, `PolishCardId = "card_trending_sound"`.

---

### Creation 4 — "Burnout + wrong format + clickbait" (the cautionary tale)

Same player as Creation 3 (budget 17, same gear, tier 2), same day, **second post within the 8-tick window ⇒ k = 1 ⇒ 650‰** (Spec B §4).
Concept: **comedy again immediately** ⇒ lag 1, penalty 4 ⇒ **F = 6**. Format **Review** — comedy ∈ review's **Weak** ⇒ affinity **850**. Still trending ⇒ `T = 1.45`.
Production: **C 6, P 6, V 3, E 2** = 17. Jitter all `u = 0.5` ⇒ 0. Review bias: P **+0.3**, E **−0.5**.

| Cat | pts | yield×0.85 | bias | gear | mastery | raw | score |
|---|---|---|---|---|---|---|---|
| C | 6 | 5.61 | 0 | 0 | +0.7 | `1.0+5.61+0.7` = **7.31** | **7** |
| V | 3 | 3.57 | 0 | +0.8 | +0.35 | `1.0+3.57+1.15` = **5.72** | **6** |
| P | 6 | 5.61 | +0.3 | +0.3 | +0.35 | `1.0+5.61+0.95` = **7.56** | **8** |
| E | 2 | 2.55 | −0.5 | 0 | +0.7 | `1.0+2.55+0.2` = **3.75** | **4** |
| F | — | — | — | — | — | — | **6** |

Polish: chose **`card_clickbait_thumb`** (ΔC −2, ΔE +1, Reach **+20 %**) ⇒ C **5**, E **5**.
**ScoreSet = (5, 6, 6, 8, 5)**, RawSum 30 — *stored raw, per Spec B: the piece records what you made and what burnout did to it separately.*
`sumPermille = 275·5 + 250·6 + 125·6 + 250·8 + 100·5 = 1375 + 1500 + 750 + 2000 + 500 = **6125**`
`S_raw = RoundHalfAway(18.375) = **18**`
Burnout: `18 × 650 / 1000 = 11.7 → RoundHalfAway → 12`; `max(5, 12) = **S_eff 12**` (stored in `ScoreSum`, `BurnoutPermille = 650`).
`M = 0.2 + 0.002·144 = **0.488**` · `B = 1 + 20/100 = **1.20**`
```
M × R      = 0.488 × 562.1037365484107 = 274.3066234356244
× X (1.0)  = 274.3066234356244
× T (1.45) = 397.74460398165536
× B (1.20) = 477.2935247779864           → likes = 477
baseline (T=1.0) = RoundHalfAway(274.3066234356244 × 1.20) = RoundHalfAway(329.16794812274926) = 329
TrendBonusLikes = 477 − 329 = 148
```
**477 likes** vs Creation 3's 1102 = **−56.7 %**, from the same player on the same day. Attribution: `BoostBonusPercent = 20`, `PolishCardId = "card_clickbait_thumb"`, `BurnoutPermille = 650`, `WasOnTrend = true`, `TrendBonusLikes = 148`.

## 10. Presentation (describe, don't script)

New `ScreenKind` members appended (enum is append-only): **`Concept`, `Production`, `Polish`**. `NavPolicy.ModeFor` → the same modal mode `TopicSelect` uses today. `TopicSelect`/`Creating` members remain in the enum after Phase 4 retires their flow states (FLAG F-C10).

- **Concept** — 12-topic grid (mastery badges land in Spec E), a 5-chip format row, the trending chip, and a live affinity readout (`SHINES` / `—` / `CLASHES`). Freshness prediction chip stays as-is (`TopicOptionVM.cs:27`).
- **Production** — 4 sliders/pip-steppers in `ScoreCategory` order (Freshness row present but **inert and visibly locked**, captioned with the topic-repeat reason), a budget meter (`EffortRemaining / EffortBudget`), and the live 5-pip preview that is *exact*. The character plays the existing filming/editing flipbooks here (`CreatingViewModel.Pose`) — the animation is the backdrop to the decision, not a timer.
- **Polish** — 3 cards in a portrait column; the skip card always last and visually plainer. Card body copy states its deltas literally.
- **Score preview** — Spec D's 5 pips + Spec B's burnout strike-through; unchanged Post button.
- Commit buttons show the cost (`+3h`) and step the Spec-B clock chip with the existing `TitlePopScale` pop.

## 11. Asset requests

**blender-artist: none** (2D pixel UI). **sprite-artist (Phase 3, per the plan):** 5 format icons (16×16 native, kit palette, must read next to the existing topic icons), 1 opportunity-card frame (9-slice, empty — text renders live), 1 small lock glyph for the inert Freshness row. Fallbacks: text-only chips, no blocker.

## 12. Test cases (EditMode — 24 new)

1. `EffortYield_TableIsValid` — length 9, `[0] == 0`, strictly non-decreasing; index > 8 clamps to 7.2.
2. `EffortBudget_Exact` — `(gear 0, tier 0) → 12`; `(3, 2) → 17`; `(6, 3) → 21`.
3. `CapFor_Exact` — stock → 6/0/6/6/6 by `ScoreCategory`; with `CategoryCapBonus {0,0,2,1,0}` → 6/0/8/7/6.
4. `TryAllocate_Rejections` — Freshness always false; over-cap false; over-budget false; each rejection mutates nothing and fires no `ScoresChanged`.
5. `Affinity_Exact` — cooking+tutorial → **1150**; comedy+review → **850**; cooking+story → **1000**; unknown format id → **1000**.
6. `TopicAffinity_AuthoringRules` — for every `TopicSO`: 1–2 Strong, 1–2 Weak, no id in both lists.
7. `CategoryScore_ExactRows` — all 16 allocatable rows from §9 (raw double **and** rounded int), incl. `RoundHalfAway(1.5) == 2` and the `9.99 → 10` / `12 → clamp 10` boundaries.
8. `ScoreSet_ExactForFourCreations` — (1,10,6,9,5) · (9,10,1,2,8) · (7,7,9,3,10) · (5,6,6,8,5).
9. `ScoreSum_ExactForFourCreations` — 7125→**21**, 5600→**17**, 7900→**24**, 6125→**18**.
10. **`SkillExpression_GoodAllocationBeatsBad`** — Creations 1 vs 2, identical inputs but allocation: S 21 vs 17, M 1.082 vs 0.778, likes **585 vs 421**, ratio ≥ 1.30. *The R3 acceptance test — never delete.*
11. `Creation3_FullPipeline` — S 24, M 1.352, R 562.1037365484107, T 1.45, likes **1102**, `TrendBonusLikes` **342**.
12. `Creation4_BurnoutCardAndAffinity` — `S_raw` 18 → `S_eff` **12**, M 0.488, B 1.20, likes **477**, `BoostBonusPercent` 20, `TrendBonusLikes` 148, categories stored **raw** (5,6,6,8,5).
13. `Jitter_IsBounded` — for `u ∈ {0.0, 0.5, 0.9999}` the raw shift ∈ [−0.5, +0.5]; across 1000 pseudo-random plans, `|S(jitter) − S(no jitter)| ≤ 2` and mean `|Δ| < 1`.
14. `PreviewEqualsPublish` — session at `Ready`; `PreviewScores()` equals the published `ContentPiece`'s five categories and its **pre-burnout** `S_raw`, for the same plan.
15. `RngParity_LegacyPathUntouched` — golden seed/state via `TryPublishPost(topicId)` → Creativity/Freshness/Visuals/`RngFactor` bit-identical to pre-Spec-C values.
16. `RngParity_PlanPathPreservesU5` — `TryPublishPost(plan)` and `TryPublishPost(topicId)` at the same `postIndex` produce **identical `RngFactor`**.
17. `CraftStream_IsDisjointAndReproducible` — `craftSeed(s,i) != postSeed(s,j)` for all `i,j ∈ 0..999`; two sessions with the same seed/postIndex draw the same 4 jitters in the same order.
18. `CardDraw_Deterministic` — same seed/postIndex/state → same 2 ids in the same order; skip card always index 2; `Options.Count == 3`.
19. `CardDraw_RespectsHistoryAndTriggers` — an id in `RecentCardIds` is excluded; a `RequiredFormatId` mismatch is excluded; empty pool → `Options.Count == 1` (skip only), no throw.
20. `CardEffect_AppliesAfterClampAndReclamps` — 10 + (+2) → 10; 1 + (−2) → 1; **every card asset has `CategoryDelta[Freshness] == 0`** and `ReachPercent ∈ [−50, 100]`.
21. `Session_StateMachine` — `TryAllocate` in Concept → false; `TryChooseCard` in Production → false; each commit advances exactly one stage; `CancelCreation()` clears `Creation` and leaves `Followers/Cash/Energy/NextPostIndex/Posts/RecentTopicIds/RecentCardIds` untouched.
22. `Facade_OptOut` — facade without a `FormatCatalog`: `Creation == null`, `BeginCreation()` throws, `TryPublishPost(topicId)` behaves exactly as today.
23. `StageCommit_AdvancesExactlyOneTick` — 3 commits → `clock.TotalTicks += 3`, one per commit, **while `IsPaused == true`** (Spec B test 20's guarantee).
24. `BudgetCapCoherence` — `Σ CapFor(allocatable) ≥ EffortBudget` at stock (24 ≥ 12) and at the maxed kit (recompute the maxed figure from Spec F's final grid — see §4.3 orchestrator note).

## 13. Implementation order (each step leaves the project compiling and green)

0. *(prereq)* Spec A (v5), Spec B (`PacingService`, `DayCycleConfig`), **Spec D steps 1–4** (`ScoreSet`, `ScoreWeighting`, format assets).
1. `CreationConfig`, `EffortModifiers`, `IMasteryProvider`, affinity helper + `TopicDef` appended-optional ctor + tests 1–6, 24.
2. `CreationScoring.Evaluate` (pure, jitter injected) + tests 7–9, **10**, 13.
3. `OpportunityCardDef`/`Catalog` + `DrawJitter` + card draw + `GameState.RecentCardIds` + tests 17–20.
4. `CreationSession` + `CreationPlan` + tests 14, 21.
5. `SimulationFacade` opt-in tail + `TryPublishPost(plan)` + the 4-draw stream-position preservation + `ContentPiece.FormatId/PolishCardId` codec keys + tests 11, 12, 15, 16, 22, 23.
6. `FormatSO`/`FormatCatalogSO` + `OpportunityCardSO`/`CatalogSO` + the 5 format assets + the 5 launch cards + `GameBootstrap` wiring **in both `ContinueGame()` and `StartNewGame()`** (the S3.2b defect class).
7. Presentation: 3 new `ScreenKind`s + Concept/Production/Polish flow states + `ScorePreviewCalculator.Peek` reduced to a forwarder + `UIRootController` create-flow rewire + clock pause/commit choke points.
8. Evidence: a recorded creation matching Creation 1 and Creation 2 back-to-back, both screenshots + the like totals; full XML test run.

## 14. Out of scope

Mastery XP/tiers/specialization/hype (Spec E) · real gear numbers (Spec F) · gear that shortens `CreationStageTicks` (Spec F) · more than 5 formats or 5 categories (plan guardrail) · cards with follower/cash/energy effects · saving an in-progress session · a "redo the allocation" refund · per-category follower conversion · tutorialization of the affinity matrix.

---

## FLAGS — Specs C+D shared table, with orchestrator rulings (2026-08-24, unattended run)

| # | Flag | Orchestrator ruling |
|---|---|---|
| F-C1 | Freshness displayed but not allocatable — 4 sliders, 5 categories (deviates from "sliders ARE the categories") | **ACCEPTED** — protects two gated shipped promises (money-gear, trends) and the crossover math; Concept-decides-F / Production-decides-rest maps stages to categories cleanly. Logged as a plan-guardrail deviation with justification. |
| F-C2 | `FreshnessWeightPermille = 250` locked constant, not designer data | **ACCEPTED** — a designer must not be able to delete a gated mechanic by typing a number. |
| F-C3 | Trend crossover softens at maxed craft (breaks at uniform q ≥ 8.75) | **ACCEPTED + re-measure at Phase 5**; pinned by test D14; asset-only lever documented. |
| F-C4 | `MinEffectiveScoreSum` 3 → 5 amends 2 Spec-B test rows | **ACCEPTED** — Spec B pre-authorized it; exhaustive edit list in Spec D §4.1. |
| F-C5 | Card `ReachPercent` composes into the existing event-boost multiplicand (combined attribution) | **ACCEPTED** — `PolishCardId` keeps attribution recoverable. |
| F-C6 | "React to the trend" = trend visibility at Concept + trend-reactive cards, not a separate toggle | **ACCEPTED** — multiplier already locks at publish; a toggle would be redundant. |
| F-C7 | `ScoreTriple` + 2-value `ScoreAxis` retained; Spec F retires `ScoreAxis`, Phase 4 retires `ScoreTriple`'s last consumer | **ACCEPTED**. |
| F-C8 | 12-topic list + affinity rows provisional (Spec E owns R4) | **ACCEPTED** — shape + authoring rules binding, rows re-authorable. |
| F-C9 | Gear numbers in Creations 3–4 are placeholders; tests 11–12 marked placeholder-gear, Spec F must recompute; tests 9–10 stock and binding | **ACCEPTED** — plus orchestrator note in §4.3: test 24's maxed-cap figure is Spec F's to fix (placeholder text said 29; Creation-3 caps sum 27). |
| F-C10 | 3 new ScreenKinds appended; TopicSelect/Creating orphaned after Phase 4 | **ACCEPTED** — enum append-only house rule. |
| F-C11 | 5-pip score sheet height at 20:9 — implementer must verify; shrink row-height token, never drop a row | **ACCEPTED** — carried into Phase 4 brief. |
| F-C12 | SimulationFacade ctor reaches 17 optional params | **ACCEPTED for now**; `SimulationConfigBundle` refactor logged as a strongly recommended follow-up plan (open question for human). |
| F-C13 | `ScorePreviewCalculator.Peek` demoted to forwarder (deletes the documented duplication hazard) | **ACCEPTED** — parity becomes identity, strictly stronger. |
| F-C14 | Unspent effort points are wasted (no carry/refund) | **ACCEPTED** — budget meter + commit-time nag makes it legible. |
