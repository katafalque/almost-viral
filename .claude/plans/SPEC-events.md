<!-- Spec authored by unity-game-architect 2026-08-23; orchestrator-saved verbatim. Human ruling on §15 Q (cash effects) recorded below the header once decided. -->

I read the three skills, `PLAN-mechanics-campaign.md` Stage 5, `SPEC-trends.md` (full), `SPEC-energy.md` §5/§6, and the real code (`SimulationFacade`, `DeterministicRng`, `TrendSelector`, `EnergyService`, `GameClock`, `OfflineCatchUp`, `GameState`, `SaveCodec`, `SaveService`, `LikeCurve`, `PostSimulator`, `Wallet`, `FollowerConversion`, `GameBootstrap`, `UIRootController`, `SummaryCardView`, `SleepFlowState`, `HomeFlowState`, `ScreenKind`, `HudViewModel`, `PostCardViewModel`, `GearSO`/`TopicSO`/`GearCatalogSO`, `Theme.uss`, `SummaryCard.uxml/uss`, the `Art/` tree). Spec follows verbatim.

---

# SPEC: Events & Comments — Stage 5 item 1

*Architect spec for `PLAN-mechanics-campaign.md` Stage 5 item 1. Authored against the real code as of 2026-08-23 (281 EditMode tests green, save schema v3 shipped; `SPEC-money-gear.md`, `SPEC-trends.md`, `SPEC-energy.md` binding). Feeds Stage 5 item 2 (orchestrator authors the pack against §2's schema) and item 3 (implementer).*

---

## 0. Verified facts from the code (everything below is built on these, not guesses)

| Fact | Source | Consequence |
|---|---|---|
| `PublishPostInternal` draws exactly `u1,u2→Creativity; u3,u4→Visuals; u5→X`; post seed = `Seed*0x9E3779B97F4A7C15 + (postIndex+1)*0xD1B54A32D192ED03` | `Core/SimulationFacade.cs:161-167` | Event rolls must use a **disjoint** derivation. §4 |
| `TrendSelector.CycleSeed` uses `0xA24BAED4963EE407` / `0x9FB21C651E98DF25`, one-shot `DeterministicRng` per cycle, exactly one `NextDouble()` | `Core/Trends/TrendSelector.cs:18-22,55-56` | The precedent §4 follows literally |
| `LikeCurve.ComputeTotal(m,r,x)` forwards to the 4-arg with `1.0`; `×1.0` is exact in IEEE-754 | `Core/LikeCurve.cs:24-39` | A **5th** multiplicand is bit-safe the same way. §3.3 |
| The existing 5-arg `ComputeTotal(int,int,float,double,BalanceConfig)` exists | `Core/LikeCurve.cs:42` | A new all-`double` 5-arg overload does **not** collide (first param `double` vs `int`, last `double` vs `BalanceConfig`). Verified, but the implementer must not reorder params |
| `GameClock.AdvanceTicks` fires the **identical** `Ticked`/`DayAdvanced` path as `Advance` | `Core/GameClock.cs:83-99` | Catch-up ≡ online is structural. §5 turns this into the whole catch-up answer |
| `OfflineCatchUp.Apply` is a pure function of (state, elapsedMs) because it **diffs two `SimSnapshot`s**, never tallies events | `Core/OfflineCatchUp.cs:41-62` | Events firing during catch-up cannot corrupt the summary. §5 |
| `SaveCodec.ReadState` uses `Require*` for `seed/followers/cash/energy/nextPostIndex/clockTotalTicks`, `TryGet`-with-default for every array and for `pendingFollowerFraction`/`cashEarned`/`pendingCashMicros`/`wasOnTrend`/`trendBonusLikes` | `Core/Saves/SaveCodec.cs:105-183` | §6 stays at **v3**, no migration — a `Require*` key is the only thing that forces a bump (`SPEC-trends.md` §6.3 rule, restated in `SPEC-energy.md` §6.3) |
| `SaveService.SoftValidateAndRepair` warns `unknown-topic-id:{id}`, `unknown-gear-id:{id}`, clamps + warns, trims + warns; `Load(cfg, knownTopicIds, knownGearIds = null)` | `Core/Saves/SaveService.cs:208-321,63` | §6.3's S14–S16 mirror this exactly, and `knownEventIds` is a 4th trailing optional param |
| `EnergyService` clamps at ctor, regen rides `Ticked`, `TrySpendForPost` never spends blind; `TryPublishPost` checks the gate **before touching any state** | `Core/EnergyService.cs`, `Core/SimulationFacade.cs:124-134` | §3.2's `ApplyDelta` is additive; §3.3's boost must be consumed **after** the gate. Test 22 |
| `Wallet.Credit` throws on negative; `FollowerConversion.ApplyDay` mutates `state.Followers` directly and reports via an `Action<int,int>` callback | `Core/Economy/Wallet.cs:24-31`, `Core/FollowerConversion.cs:41-46` | Follower deltas from events use the **callback** pattern, not a new service. §7 |
| `SummaryCardView` is an **overlay**, not a `ScreenKind`: built once in `BuildViews`, `display:none`, scrim-tap dismiss, ticked from `UIRootController.Update` | `Presentation/Views/SummaryCardView.cs`, `UIRootController.cs:236,284,686` | §8 copies this shell verbatim — **no new `ScreenKind`** |
| `.btn-hit { min-height: 132px }` wrapping `.btn { height: 120px }` is the shipped two-layer tap-target pattern; `.sheet` is the 9-sliced `ui_panel_frame.png` (8/8/8/8, slice-scale 5px); `.chip-muted` / `.chip-trend` exist | `UI/Theme.uss:225-238,276-294,477-519` | §8 needs **zero new UI art** |
| Character art exists (idle/walk/selfie/thinking/sleeping/sitting); `icon_profile.png` (16×16) is the shipped avatar glyph; there are **no** commenter portraits | `Art/Pixel/Character/*`, `Art/UIPixel/icon_profile.png`, `Theme.uss:175-192` | §8's portrait side reuses the avatar disc + `icon_profile.png` + a per-event tint. One **optional** asset in §9 |
| `GameBootstrap` constructs `SimulationFacade` in **two** places (`ContinueGame`, `StartNewGame`) — the S3.2b defect class that already bit Stage 3 and Stage 4 | `Presentation/GameBootstrap.cs:129,165` | §10 step 9 calls this out explicitly |
| No loyalty stat exists anywhere in `Game.Core` | grep-verified | §3.4 reconciles the plan's "loyalty" wording |

---

## 1. Trigger model, pacing, and the pending slot

### 1.1 Goal

Between posts, the world talks back. A comment, a collab DM, a small viral moment, a hater — one at a time, always answerable in one tap, always with a visible consequence. Events never block the loop and never queue up into a backlog.

### 1.2 Two triggers, one roll each

| Trigger | Fired from | Key | Shipped chance |
|---|---|---|---|
| `AfterPublish` | `SimulationFacade.PublishPostInternal`, at the very end (after `PostPublished`) | `postIndex` | `PublishTriggerChance = 0.45` |
| `OnDayChange` | `GameClock.DayAdvanced`, subscribed **last** (§7) | `absoluteDay` | `DayTriggerChance = 0.12` |

Exactly **one roll per trigger occurrence**. "Max 1 event per post" from the plan is therefore *structural*, not enforced by a counter: there is one publish trigger per post, and it rolls once.

### 1.3 The pending slot — the single mechanism that caps everything

`GameState.PendingEventId` holds **at most one** unresolved event.

```
Roll(trigger, key):
    if state.PendingEventId != ""                         -> return   (slot occupied)
    if LastEventTick >= 0 and clock.TotalTicks - LastEventTick < cfg.MinTicksBetweenEvents -> return
    rng = DeterministicRng(RollSeed(seed, trigger, key))
    if rng.NextDouble() >= ChanceFor(trigger)             -> return   (did not fire)
    pool = Eligible(catalog, trigger, followers, RecentEventIds)
    if pool.Count == 0                                    -> return
    def = PickByWeight(rng.NextDouble(), pool)
    state.PendingEventId = def.Id
    raise EventRaised(def)
```

Three consequences that do a lot of work for free:
1. **No queue, ever.** A second event cannot fire while one is pending — so an 8-day offline catch-up cannot produce 8 cards (§5).
2. **Deferral is free.** Core sets a flag; Presentation decides *when* to show it (§8). Core never learns what a screen is.
3. **Save-safety is free.** The pending slot is one string in `GameState` (§6).

### 1.4 Cooldown — decision: `MinTicksBetweenEvents = 24` (3 game days = 15 real seconds), stamped at **resolve**

`LastEventTick` is written when the player *resolves* the card, not when it fires. Rationale: no roll can fire while pending anyway, so a fire-time stamp would only measure how long the card sat unread. Resolve-time means "cooldown counts from the last time you dealt with someone", which is the human-legible reading.

Sentinel `GameState.EventTickNever = -1` means "no event yet" and disables the cooldown — mirrors `GameState.EnergyUnset` (`SPEC-energy.md` §6.2) so a fresh game and a pre-event v3 save behave identically, and the player's **first** post can produce an event (the teaching moment).

**Cadence arithmetic (this is the tuning justification, not a guess).** One create cycle ≈ 8 real s ≈ 1.6 game days ≈ 13 ticks. One energy bar = 4 posts (100/25).
* 4 publish rolls at 0.45 → 1.8 expected fires, but two consecutive posts sit 13 ticks apart < 24, so a fire on post *n* always blocks post *n+1* → ≈ **1.3 events per energy bar**.
* Idling on Home, day rolls at 0.12 with a 3-day cooldown → mean gap `3 + 1/0.12 ≈ 11.3` days ≈ **57 real seconds**.
* Net: **1–2 events per 1–2 minutes of play.** Inside the plan's 2–5-minute cycle target, never twice in one cycle.

Tuning levers, in order: `DayTriggerChance` first (idle noise), then `MinTicksBetweenEvents`, then `PublishTriggerChance` last (it is the *interesting* one).

### 1.5 "Skippable" — decision: skip resolves the event's designated passive choice, it is **not** a free escape

`EventDef.SkipChoiceIndex` (authored as `-1` = "last choice", resolved by `ToCore()`). Scrim tap, and any dismissal that is not a choice button, call `Resolve(SkipChoiceIndex)`.

Rejected: "skip = zero effects." If any choice can be net-negative and skipping is free, skipping is strictly dominant and the whole system becomes decorative — which fails the stage gate's "choices matter visibly" outright. Making skip *be* the passive choice ("Ignore", "Maybe next time", "…") means:
* skipping is always a legitimate play, never a punishment for impatience;
* the pending slot **always** clears — no state can leak;
* there is exactly **one** resolution path in code (`Resolve(int)`), so the viral moment's single button and the comment's three buttons share it.

Out-of-range index (`< 0` or `>= Choices.Count`) → resolves with `SkipChoiceIndex`. Defensive, tested (test 18).

**No timer, no auto-resolve.** The card waits. The clock keeps running behind it — consistent with the project (the clock never pauses for create/preview or the summary card), and harmless because the pending slot blocks every roll while the card is up.

---

## 2. Authoring schema — ONE `EventSO` covers all four archetypes

### 2.1 Why one schema (justification, since the plan lists four archetypes)

The four archetypes differ in exactly three things: how many choices, the flavour text, and which effects hang off each choice. There is **zero behavioural difference**. Four SO types would mean four validators, four `ToCore()`s, four UI branches, and would break the campaign acceptance criterion *"adding one test item of each kind with zero code."*

`EventKind` is kept as an enum but is **cosmetic only** — it drives the avatar tint, the kind label, and juice. It never branches logic. The mechanic is `Choices.Count`.

| Plan archetype | `_kind` | Choices | Skip index |
|---|---|---|---|
| Comment to reply to | `Comment` | 3 | 2 (last) |
| Collab offer | `Collab` | 2 (`Let's do it` / `Maybe next time`) | 1 |
| Mini viral moment | `Viral` | **1** (`Whoa!`) — one-button acknowledgement, not zero-choice | 0 |
| Hater comment | `Hater` | 2 (`Kill 'em with kindness` / `Ignore`) | 1 |

### 2.2 `EventSO` (Game.Data) — this is exactly what the pack is authored in

```csharp
[Serializable]
public struct EventChoiceEntry            // inline, NOT a separate asset (TrendWeightEntry precedent)
{
    [SerializeField] string _label;                        // button text,  <= 28 chars
    [SerializeField, TextArea] string _resultText;         // one flavour line after the tap, <= 60 chars
    [SerializeField, Range(-500, 2000)] int _followersDelta;      // 0 = none
    [SerializeField, Range(-50, 50)]    int _energyDelta;         // 0 = none
    [SerializeField, Range(-50, 100)]   int _nextPostReachBonusPercent; // 0 = none
}

[CreateAssetMenu(menuName = "Influence/Event", fileName = "Event")]
public sealed class EventSO : ScriptableObject
{
    [SerializeField] string _id;                       // stable, unique, e.g. "evt_first_fan"
    [SerializeField] EventKind _kind = EventKind.Comment;   // COSMETIC ONLY
    [SerializeField, Min(0.0001f)] float _weight = 1f;
    [SerializeField] EventTriggerMask _triggers = EventTriggerMask.Any;

    [SerializeField, Min(0)] int _minFollowers = 0;
    [SerializeField, Min(0)] int _maxFollowers = 0;    // 0 == unbounded

    [SerializeField] string _fromName;                 // "mossy_pancake", <= 18 chars
    [SerializeField, TextArea] string _bodyText;       // <= 120 chars  (§8 layout budget)
    [SerializeField] Color _avatarTint = <--color-avatar #A3724D>;
    [SerializeField] Sprite _avatarIcon;               // optional; null -> icon_profile.png

    [SerializeField] List<EventChoiceEntry> _choices;  // 1..3
    [Tooltip("-1 = last choice. The skip/scrim tap resolves THIS choice — it must be the passive option.")]
    [SerializeField] int _skipChoiceIndex = -1;

    public EventDef ToCore();   // resolves -1 -> Count-1
}

[CreateAssetMenu(menuName = "Influence/Event Catalog", fileName = "EventCatalog")]
public sealed class EventCatalogSO : ScriptableObject
{
    [SerializeField] List<EventSO> _events;
    public IEnumerable<EventDef> ToCore();
    public List<string> AllEventIds();      // for SaveService.Load's knownEventIds
}
```

**`OnValidate` errors (all binding, test 30 asserts the shipped pack):** empty `_id`; duplicate `_id` in the catalog; `_choices.Count` outside 1..3; any empty `_label`; `_weight <= 0` (the `SPEC-trends.md` F3 ruling — a zero-weight entry is silently unpickable); `_skipChoiceIndex` not `-1` and not in `[0, Count-1]`; `_triggers == None`; `_maxFollowers != 0 && _maxFollowers <= _minFollowers`; `_fromName.Length > 18`; `_bodyText.Length > 120`; any `_label.Length > 28`; any `_resultText.Length > 60`.

**The zero-trap invariant (design decision, not incidental):** every effect field is an **int whose neutral value is 0**, including the reach modifier, which is authored as a *percent bonus* (`+30`, `-15`) rather than a multiplier. Unity's list-element default-construction would have made a `float _multiplier` field default to `0f` — silently zeroing a post's reach. Percent-int makes `default` correct at every layer: the struct, the SO list element, the save file's `TryGet` default, and `GameState`'s field initializer. **Do not change this to a float multiplier.**

### 2.3 Conditions — minimal set, decided

Only `_triggers`, `_minFollowers`, `_maxFollowers`. Deliberately **no** topic condition, no gear condition, no "requires N posts", no once-per-game flag. Rationale: each of those needs new persisted state or a new lookup, and a 12–16-event pack has no room to make them read as anything but arbitrary. The follower band is what makes the pack *grow with the player* ("your first comment ever" caps at `_maxFollowers = 500`), which is the one condition the tone of the pack genuinely needs. Flagged F4/F5 for later.

---

## 3. Effect vocabulary — three verbs, and nothing else

### 3.1 The complete vocabulary

```csharp
public readonly struct EventEffects           // default(EventEffects) == fully neutral, by construction
{
    public readonly int FollowersDelta;
    public readonly int EnergyDelta;
    public readonly int NextPostReachBonusPercent;
    public double NextPostReachMultiplier => 1.0 + NextPostReachBonusPercent / 100.0;
    public bool IsNeutral => FollowersDelta == 0 && EnergyDelta == 0 && NextPostReachBonusPercent == 0;
}
```

Nothing else may be added without a new spec. Explicitly **no cash effects in v1** — the Stage-2 economy table was human-approved with posts as the only income, and a free-cash event perturbs approved gear pacing. Followers raise the cash rate indirectly, which is the correct indirection. This is the one open question for the human (§13).

### 3.2 Application, bounds, and what "applied" means

Order inside `Resolve`: **followers → energy → next-post modifier → `EventResolved`**.

| Verb | Applied as | Clamp | Event raised |
|---|---|---|---|
| `FollowersDelta` | `state.Followers = max(0, state.Followers + delta)` | floor 0 | `FollowersChanged(newTotal, actualDelta)` via the `FollowerConversion.ApplyDay` callback pattern, forwarded to `SimulationFacade.FollowersChanged` — the HUD counter tween is free |
| `EnergyDelta` | new `EnergyService.ApplyDelta(int)` → `Energy = clamp(Energy + delta, 0, Max)` | `[0, Max]` | `EnergyChanged(newValue, actualDelta)`, existing path |
| `NextPostReachBonusPercent` | `state.NextPostReachBonusPercent = clamp(percent, BoostPercentMin, BoostPercentMax)` — **assignment, not accumulation** | `[-50, 100]` | `NextPostModifierChanged(multiplier)` |

Zero deltas are **silent** (no event) — the `Wallet.Credit(0)` precedent. `EventResolved` carries the **actual, post-clamp** effects, which is what makes §8's result rows honest (test 17).

Assignment-not-accumulation for the boost: two events cannot stack into a ×1.69 monster, and there is no "how do two modifiers combine" question to answer. Last event wins.

### 3.3 The next-post modifier — decision: a **one-shot reach multiplier**, a 5th multiplicand on the like total

`LikeCurve.ComputeTotal(m, r, x, trendMultiplier, boostMultiplier)` → `raw = ((((m*r)*x)*T)*B)`. The 4-arg overload forwards `boostMultiplier: 1.0`; `×1.0` is exact, so every off-boost post is **bit-identical** to today (test 19).

Why reach, not a one-shot `ScoreModifiers`:
1. **Peek parity is structural, for free.** `ScorePreviewCalculator.Peek` returns a `ScoreTriple` and runs `ScoreGenerator`. A score-side modifier would have to be threaded into `Peek` too or the preview would lie. On the reach side, `Peek` needs **no change at all** — the identical argument that settled `SPEC-trends.md` §5.2.
2. **`ScoreModifiers` is a cached gear aggregate** (`GearService.CurrentModifiers`, recomputed only on ownership change). Injecting a one-shot means invalidating and restoring that cache — a mutable-cache hazard for zero gain.
3. `M(S)` is the unbounded quadratic; inflating `S` rescales the whole curve and invalidates the tuning 281 tests encode (`SPEC-money-gear.md` §4.2's argument, cashed in again).
4. Semantics: a viral moment is *distribution*, not craft. Same as a trend.

**Stacking with gear and trend.** Gear acts on score (`M`), trend on reach (`T`), boost on reach (`B`) — three orthogonal knobs, multiplicative, no special-casing. Best case is on-trend + boosted = `1.45 × 1.30 = 1.885` on a single post that also cost a choice and a rested topic. That pop is the payoff and it is one-shot; the penalty case (`0.85`) is the mirror.

**Consumption.** `SimulationFacade.PublishPostInternal` calls `Events?.ConsumeNextPostMultiplier()` **after the `u5` draw** (draw order untouched, §4) and exactly once per published post; the consume resets the state to 0% and raises `NextPostModifierChanged(1.0)`. A **blocked** `TryPublishPost` must not consume it — the energy gate returns before `PublishPostInternal` is ever entered, which is already true in the shipped code (test 22 pins it).

**Attribution.** `ContentPiece` gains `BoostBonusPercent` (int, default 0). `TrendBonusLikes` keeps its meaning by computing its baseline **with the boost included**:
```
total         = ComputeTotal(m, r, x, T, B)
trendBaseline = ComputeTotal(m, r, x, 1.0, B)
TrendBonusLikes = onTrend ? max(0, total - trendBaseline) : 0
BoostBonusPercent = the consumed percent (0 when none)
```

### 3.4 "Loyalty" — reconciled: **dropped, mapped to followers**

The plan says "small follower/loyalty/energy effects". There is no loyalty stat in `Game.Core` (grep-verified). Adding one would create a persisted number that nothing reads — dead data that fails the "no premature patterns" rule and would have to be surfaced somewhere to matter.

**Ruling: loyalty is expressed as followers.** A kind reply earns followers who stay; there is no churn model for them to *not* leave. The pack's writing carries the loyalty *feeling* ("they added you to their close friends"); the number is followers. **Flagged F1** — if playtest wants a real retention stat, it belongs with Stage 6 milestones, not here.

---

## 4. Determinism and RNG-stream discipline

### 4.1 Roll seed — disjoint constants, exactly as `TrendSelector` established

```
RollSeed(gameSeed, trigger, key) =
      (ulong)gameSeed        * 0xC2B2AE3D27D4EB4FUL
    + (ulong)(key + 1)       * 0x165667B19E3779F9UL
    + (ulong)((int)trigger+1)* 0x27D4EB2F165667C5UL
```
All three multipliers are distinct from the four already in the project (`0x9E3779B97F4A7C15`, `0xD1B54A32D192ED03`, `0xA24BAED4963EE407`, `0x9FB21C651E98DF25`). The `trigger` term guarantees a publish roll at `postIndex 3` can never alias a day roll at `day 3`. `+1` on `key` mirrors both existing formulas so key 0 is not degenerate. `(ulong)` on a negative `int` sign-extends — identical to both existing formulas, deliberately consistent.

Each roll builds its **own one-shot `DeterministicRng`** and draws at most two `NextDouble()`s: `u_fire`, then (only if it fires) `u_pick`. Because the instance is one-shot per `(trigger, key)`, the conditional second draw cannot desync anything — there is no long-lived stream to advance.

### 4.2 The non-negotiable guard

`PublishPostInternal` still draws exactly `u1..u5` in exactly that order. The event roll happens **after** the post is fully constructed and `PostPublished` has fired. **Consequence: for any saved seed, `Creativity` / `Freshness` / `Visuals` / `RngFactor` are bit-identical to the pre-event build, and `TotalLikesTarget` is bit-identical whenever the boost is neutral.** Test 24 guards this and is the single most important test in this spec.

### 4.3 Catalog-order dependency (must be in `EventSelector`'s XML doc)

The eligible pool is built in `EventCatalogSO` list order, and `PickByWeight` walks it. Reordering or inserting into `EventCatalog.asset` changes which event a given `(seed, trigger, key)` picks. Nothing historical is affected — a resolved event has already mutated state and is gone. Same class of consequence as `SPEC-trends.md` §1.5 item 5, same disclosure requirement.

### 4.4 Pure, hand-testable seams

Because splitmix64 output cannot be hand-computed in a spec, the two decisions are exposed as pure functions the tests drive with literal `u` values:

```csharp
public static bool     WouldFire(double u, EventTrigger trigger, EventConfig cfg);   // u < ChanceFor(trigger)
public static EventDef PickByWeight(double u, IReadOnlyList<EventDef> eligible);     // null when empty
public static List<EventDef> Eligible(IReadOnlyList<EventDef> catalogInOrder, EventTrigger t,
                                      int followers, IReadOnlyList<string> recentEventIds);
```
`Roll` is `WouldFire ∘ Eligible ∘ PickByWeight` over one `DeterministicRng`. **Do not add golden-master literals for which event a 3-event seed picks** — that pins an implementation detail, not a design decision (`SPEC-trends.md` §9 note).

### 4.5 No-immediate-repeat

`RecentEventIds` (most-recent-first, capped at `EventHistoryLength = 6`) is excluded from the eligible pool. If exclusion would empty the pool, **the exclusion is dropped** — the one-line `SPEC-trends.md` §1.7 rule, which generalises to any catalog size including 1. Ids are pushed at **resolve**, not at fire, so an unresolved-then-reloaded event is still exclusion-free.

---

## 5. Offline catch-up — decision: **events fire during catch-up, exactly as online, and the pending slot caps the result at one**

This is the load-bearing decision of the spec, so the reasoning is explicit.

**Why not suppress.** `OfflineCatchUp.Apply` drives `GameClock.AdvanceTicks`, which fires the *identical* `Ticked`/`DayAdvanced` path as online play. That identity is what makes `SPEC-energy.md` test 16 ("catch-up ≡ online play tick-for-tick, string-identical save JSON") a structural property rather than a coincidence. Suppressing event rolls during catch-up would require a Core-visible "am I in catch-up" flag consulted inside the day handler — and the save JSON after a 64-tick catch-up would then differ from the save JSON after 64 ticks of online play. **That breaks test 16 directly.** Suppression is not a tuning choice here; it is a correctness regression.

**Why not spam.** The naive fear is 8 days of catch-up producing 8 cards. It cannot: §1.3's pending slot means the *first* day whose roll fires occupies the slot, and every subsequent roll returns immediately. The cap is not a special case for catch-up — it is the same rule that governs online play, applied to a compressed timeline.

**Why not queue.** A queue would need an array in `GameState`, a "which one first" policy, N cards on resume, and a determinism story for the queue order. All of that to deliver a worse experience than one card.

**Resulting behaviour, all three paths:**

| Path | What happens |
|---|---|
| Cold boot / Continue | Catch-up runs before `SessionStarted`, so nothing is subscribed — `EventRaised` is unobserved, but `state.PendingEventId` is set. `UIRootController.EnterGameplay` → `HomeFlowState.Enter()` presents it, **after** the "Welcome back" card is dismissed (§8.4) |
| Pause-resume | Subscribers are live. `EventRaised` fires mid-catch-up; §8.4's presentation guard (`Machine.Current is HomeFlowState && !SummaryView.IsShowing`) defers it until the "Welcome back" card is dismissed |
| Sleep (`SleepFlowState`, `Clock.Speed = 2.0`) | Day rolls fire normally; the card surfaces after the "Good morning" card. This is deliberate and charming — *you woke up to a comment*. No suppression, no new code |

`CatchUpSummary` gains **nothing** — it diffs `SimSnapshot`s, and event effects are not applied during catch-up (nobody resolved anything). A follower delta from an event resolved *after* the card is dismissed lands outside the snapshot window and correctly does not appear in the "Welcome back" numbers.

Chronology note: the pending event on resume is the **chronologically first** eligible day's pick, which reads correctly ("this came in while you were away"). Test 26.

---

## 6. Data & save — decision: **stay at v3, additive-with-defaults, no v4, no migration**

### 6.1 `GameState` additions (four fields, all with correct defaults)

```csharp
public const int EventTickNever  = -1;
public const int BoostPercentMin = -50;
public const int BoostPercentMax = 100;
public const int MaxRecentEventIds = 16;      // structural bound for SaveService; design cap is EventConfig.EventHistoryLength

public string PendingEventId = "";            // "" == none
public int    LastEventTick  = EventTickNever;
public int    NextPostReachBonusPercent = 0;  // 0 == neutral
public List<string> RecentEventIds = new List<string>();   // most-recent-first
```

### 6.2 `ContentPiece` addition

```csharp
/// <summary>Locked at publish (SPEC-events §3.3). 0 == no event boost. Attribution only.</summary>
public int BoostBonusPercent;
```

### 6.3 Why v3 stays v3 (this is the version-number call, applying `SPEC-trends.md` §6.3's rule)

1. **No `Require*` key is added.** All five new keys are `TryGet`-with-default, and every default is the *semantically correct* value for a pre-event save: no pending event, never fired, neutral boost, empty history, unboosted posts. `SaveCodec.ReadPost` already reads five keys this way.
2. A `MigrationV3ToV4` would be a literal no-op. `SPEC-save-load.md` §6 makes the version number a **migration gate**, not a changelog — `SPEC-energy.md` §6.3 bumped to v3 precisely *because* `energy` was a `RequireInt`. Nothing here is.
3. **v4 is preserved for Stage 6.** Milestones will persist claimed-threshold state that genuinely wants to be explicit on disk.
4. Cost, accepted and stated: two files can both claim `schemaVersion: 3` with different key sets. Already true at v2 for `pendingFollowerFraction` and at v3 today.

**Canonical v3 state-body write order** (scalars grouped with scalars, before the arrays; `recentEventIds` immediately after `recentTopicIds`):
```
seed, followers, cash, energy, nextPostIndex, clockTotalTicks,
pendingEventId, lastEventTick, nextPostReachBonusPercent,
ownedGearIds, recentTopicIds, recentEventIds, posts
```
**`posts[]` entries** gain one key before `daysCompleted` (the same insertion position trends used):
```
… pendingCashMicros, wasOnTrend, trendBonusLikes, boostBonusPercent, daysCompleted
```

### 6.4 Validation additions (all soft — a bad event field is never corrupting)

* **S14 (soft, repair):** `PendingEventId != ""` and not in `knownEventIds` → clear to `""`, warn `unknown-event-id:{id}`. Mirrors S1/S9 exactly. `SaveService.Load` gains a **4th trailing optional** param `IReadOnlyCollection<string> knownEventIds = null` (null → check skipped; no existing call site breaks).
* **S15 (soft, repair):** `NextPostReachBonusPercent` outside `[BoostPercentMin, BoostPercentMax]` → clamp, warn `next-post-boost-clamped:{old}->{new}`.
* **S16 (soft, repair):** `RecentEventIds.Count > MaxRecentEventIds` → trim, warn `recent-events-trimmed:{old}->{new}`. Also: unknown id **inside** `RecentEventIds` → keep verbatim, warn `unknown-event-id-in-history:{id}` (mirrors `unknown-topic-id-in-history`).
* **S17 (soft, repair):** `BoostBonusPercent` on a post outside the bounds → clamp, warn `boost-percent-clamped@post{n}`.
* **No new hard rule.** `LastEventTick < -1` is *not* corruption — clamp to `EventTickNever` and warn `last-event-tick-repaired`.

### 6.5 Authorized existing-test updates — **exhaustive**

**Any other red test is a spec bug: report it, do not patch it.**
1. `SaveRoundTripTests.Save_ProducesExpectedJsonText` — the canonical literal gains `"pendingEventId": "",` `"lastEventTick": -1,` `"nextPostReachBonusPercent": 0,` after `"clockTotalTicks"`, `"recentEventIds": [],` after `"recentTopicIds"`, and `"boostBonusPercent": 0,` before `"daysCompleted"` in each post.

That is the complete list. `schemaVersion` stays 3, so no migration test and no `NewGameFactoryTests` line changes.

---

## 7. API surface

New files under `Assets/_Game/Scripts/Core/Events/`.

```csharp
namespace Game.Core
{
    public enum EventTrigger { AfterPublish = 0, OnDayChange = 1 }
    [Flags] public enum EventTriggerMask { None = 0, AfterPublish = 1, OnDayChange = 2, Any = 3 }
    /// COSMETIC ONLY — never branches logic (SPEC-events §2.1).
    public enum EventKind { Comment = 0, Collab = 1, Viral = 2, Hater = 3 }

    public readonly struct EventEffects { /* §3.1 */ }
    public sealed class EventChoiceDef  { string Label; string ResultText; EventEffects Effects; }
    public sealed class EventDef        { /* §2.2 mirror; SkipChoiceIndex already resolved */ }
    public sealed class EventCatalog
    {
        public EventCatalog(IEnumerable<EventDef> defs);
        public IReadOnlyList<EventDef> All { get; }         // catalog order preserved (§4.3)
        public bool TryGet(string id, out EventDef def);
    }

    public sealed class EventConfig
    {
        public double PublishTriggerChance;   // 0.45
        public double DayTriggerChance;       // 0.12
        public int    MinTicksBetweenEvents;  // 24
        public int    EventHistoryLength;     // 6
        public static EventConfig Default();
    }

    public static class EventSelector       // pure, stateless, allocation-light
    {
        public static ulong RollSeed(int gameSeed, EventTrigger trigger, int key);
        public static bool  WouldFire(double u, EventTrigger trigger, EventConfig cfg);
        public static List<EventDef> Eligible(IReadOnlyList<EventDef> catalogInOrder,
                                              EventTrigger trigger, int followers,
                                              IReadOnlyList<string> recentEventIds);
        public static EventDef PickByWeight(double u, IReadOnlyList<EventDef> eligible);
        public static EventDef Roll(int gameSeed, EventTrigger trigger, int key,
                                    IReadOnlyList<EventDef> catalogInOrder, EventConfig cfg,
                                    int followers, IReadOnlyList<string> recentEventIds);
    }

    public sealed class EventService
    {
        public EventService(GameState state, EventCatalog catalog, EventConfig cfg,
                            GameClock clock, EnergyService energy /*nullable*/);

        public EventDef Pending { get; }              // null when none, or when the id is unknown
        public bool     HasPending { get; }
        public int      NextPostReachBonusPercent { get; }
        public double   NextPostReachMultiplier   { get; }   // 1.0 + percent/100

        public event Action<EventDef> EventRaised;
        public event Action<EventDef, int, EventEffects> EventResolved;   // def, choiceIndex, APPLIED effects
        public event Action<double> NextPostModifierChanged;
        public event Action<int, int> FollowersChanged;                    // forwarded by the facade

        internal void   OnPostPublished(int postIndex);        // AfterPublish roll
        public   void   Resolve(int choiceIndex);              // out-of-range -> SkipChoiceIndex
        public   void   Skip();                                // == Resolve(Pending.SkipChoiceIndex)
        internal double ConsumeNextPostMultiplier();           // returns the multiplier, resets to 0%
    }
}
```

`EnergyService` gains exactly one method: `public int ApplyDelta(int delta)` — clamps to `[0, Max]`, raises `EnergyChanged` with the actual delta (silent on 0), returns the actual delta.

`LikeCurve` gains one overload: `public static int ComputeTotal(double m, double r, double x, double trendMultiplier, double boostMultiplier)`; the 4-arg forwards `1.0`.

**`SimulationFacade` changes (all additive, opt-in exactly like `Energy`):**
* ctor gains trailing `EventCatalog events = null, EventConfig eventCfg = null`. `Events` is **null** when no catalog is supplied → every pre-Stage-5 test keeps passing untouched, and the boost consume is a `?.` no-op.
* `public EventService Events { get; }` + forwarded `EventRaised`, `EventResolved`, `NextPostModifierChanged`; `Events.FollowersChanged` is forwarded into the existing `FollowersChanged`.
* **Pinned construction order** (extends the `SPEC-trends.md` §8 ordering): `GameClock` → `TrendService` (subscribes `DayAdvanced`) → facade `DayAdvanced` forwarder → `PostSimulator` → `EnergyService` → **`EventService` (subscribes `DayAdvanced` LAST)**. Consequence: on a day boundary, the trend has rotated and the UI has already handled `DayAdvanced` before any `EventRaised` can fire. Test 25b.
* `PublishPostInternal`, after the `u5` draw and after `trendMul` (draw order untouched):
  ```
  double boost = Events?.ConsumeNextPostMultiplier() ?? 1.0;
  int total         = LikeCurve.ComputeTotal(m, r, x, trendMul, boost);
  int trendBaseline = onTrend ? LikeCurve.ComputeTotal(m, r, x, 1.0, boost) : total;
  // piece.BoostBonusPercent = round((boost - 1.0) * 100)
  ```
  and, as the **last statement of the method after `PostPublished?.Invoke(piece)`**: `Events?.OnPostPublished(postIndex);`

---

## 8. Presentation

### 8.1 Where it interrupts — decision: an **overlay**, not a new `ScreenKind`

`EventCardView` is built once in `UIRootController.BuildViews` from `EventCard.uxml`, added **immediately after** the summary instance (so it paints above the HUD, below Title), `display:none` until shown, ticked from `Update`. Verbatim the `SummaryCardView` shell.

Rejected: a `ScreenKind.Event`. It would force an `_ambient.SetScreen` branch, a flow-state class for a modal with no phases, and would hide the room behind it — when a comment arriving *over your room* is the whole cozy beat. `SummaryCardView` is the exact, shipped precedent for a modal that is not a screen.

### 8.2 Layout — pixel kit panel, portrait on the side

```
.event-card  (.sheet, position absolute, left/right 60px, top 50%, translate 0 -50%, padding 80px)
├── .event-card__head            (flex-direction: row, align-items: flex-start)
│   ├── .event-card__portrait    (200x200; reuses .top-bar__avatar's disc treatment,
│   │                             background tinted by EventDef.AvatarTint,
│   │                             containing an 80x80 .icon-16-scale glyph = AvatarIcon
│   │                             ?? icon_profile.png)
│   └── .event-card__head-text   (column, flex-grow: 1, margin-left: var(--space-20))
│       ├── Label .event-card__from    ("mossy_pancake")
│       └── VisualElement .chip-muted  > Label .chip-muted__label  ("NEW COMMENT")
├── Label .event-card__body      (white-space: normal; the <=120-char body)
├── .event-card__choices         (column)  — 1..3 x
│   └── Button .btn-hit .event-card__choice > VisualElement .btn .btn-secondary (picking-mode Ignore)
│                                            > Label .btn__label (picking-mode Ignore)
└── .event-card__result          (column, display:none until resolved)
```
* **Tap targets:** every choice is `.btn-hit` (132px min-height) wrapping `.btn` (120px) — the shipped two-layer pattern, unchanged. All choices use `.btn-secondary`; **no choice is styled as "the right one."**
* **Picking:** every non-interactive child is `picking-mode="Ignore"` (the S2.4b lesson), every `Q<>` scoped to the card root.
* **Scrim:** `.scrim` behind the card; `ClickEvent` → `Skip()`.
* Body text is capped at 120 chars by `OnValidate` + test 30, which is what keeps the card inside the ≤4:3 compact aspect without a scroll view (the Stage-4 compact-sheet lesson).

### 8.3 Effects visible — one beat, no second required tap

On a choice tap: `UIRootController` calls `Facade.Events.Resolve(i)`, receives `EventResolved(def, i, appliedEffects)`, and calls `EventCardView.ShowResult(lines)` — `.event-card__choices` hides, `.event-card__result` fades in with, in fixed order, omitting zero rows (the `SummaryCardView` rule):

```
{choice.ResultText}            (always shown)
+120 followers   /   -30 followers
⚡ +10 energy    /   ⚡ -5 energy
Next post: +30% reach   /   Next post: -15% reach
```
Numbers are the **applied, post-clamp** values from `EventResolved`. Meanwhile the HUD followers/energy counters tween on their own existing `FollowersChanged`/`EnergyChanged` paths — free, and already juiced.

The card auto-dismisses after `ResultHoldSeconds = 1.4` (ticked in `EventCardView.Tick`, the `SummaryCardView.Tick` precedent); **any tap dismisses immediately.**

### 8.4 Presentation gate — one method, three call sites

```
TryPresentPendingEvent():
    if EventCardView.IsShowing or SummaryView.IsShowing: return
    if not (Machine.Current is HomeFlowState):           return
    def = Facade.Events?.Pending;  if def == null:        return
    EventCardView.Show(new EventCardViewModel(def))
```
Called from: (a) `HomeFlowState.Enter()` — covers publish→Home and shop/picker→Home and cold boot; (b) a `Facade.EventRaised` subscription — covers a day-change fire while idling on Home; (c) `UIRootController.OnSummaryDismissed` — covers "Welcome back"/"Good morning" then the event. Idempotent, so all three can fire.

`SummaryCardView` gains one additive `public bool IsShowing { get; }`.

### 8.5 The next-post modifier badge

`.chip-muted`-based chip reading `NEXT POST +30% REACH` (accent tint) or `NEXT POST −15% REACH` (`--color-text-secondary` tint), shown when `NextPostReachBonusPercent != 0`, in **two** places — mirroring the trend chip's picker+preview placement:
* **Home**, directly above the CREATE CTA (`HomeViewModel.NextPostReachBonusPercent`, refreshed on `Facade.NextPostModifierChanged`).
* **Score preview** (`ScorePreviewViewModel.NextPostReachBonusPercent`, trailing optional ctor param — the `IsTrending` precedent exactly).

`PostCardViewModel` gains `int BoostBonusPercent` (trailing optional ctor param, set from `ContentPiece` in both `OnPostPublished` and `RebuildFeedFromSave`); `PostCardView` shows a `×1.30 BOOST` chip beside the trend line when non-zero. Set once in `Bind`, no subscription.

---

## 9. Asset request (sprite-artist) — **zero required, one optional**

Nothing in §8 needs new art: the panel is `ui_panel_frame.png`, the buttons are `ui_btn_secondary.png`, the chip is `ui_chip_overdone.png`, the avatar disc is `.top-bar__avatar` + `icon_profile.png`, tinted per event.

**Optional, one asset:**

| Field | Value |
|---|---|
| **Name** | `icon_speech.png` |
| **Path** | `Assets/_Game/Art/UIPixel/` |
| **Native size** | 16 × 16 px (rendered 80 × 80 by `.icon-16`, ×5 room density) |
| **Purpose** | Corner glyph on the event card marking a `Comment`/`Hater` event at a glance, distinguishing it from a `Collab` DM or a `Viral` moment (which reuse `icon_profile.png` / `icon_flame.png`) |
| **Import** | Match `icon_chevron_right.png` exactly: Point filter, uncompressed, no mips, NPOT = None (**not** under `Art/Pixel/`, so `PixelArtImportPostprocessor` does not apply) |
| **Colour** | Tinted silhouette (the normal UIPixel convention — `icon_flame.png` remains the one exception) |
| **Alpha** | Binary only ({0, 255}), machine-verified — standing pixel contract |

If it is not delivered, §8 ships with the `.chip-muted` kind label only and nothing is blocked.

---

## 10. Test cases (Game.Tests, EditMode) — 31

New fixtures: `EventSelectorTests`, `EventServiceTests`, `EventEffectTests`, `EventCatchUpTests`; additions to `LikeCurveTests`, `SimulationFacadeTests`, `SaveRoundTripTests` / `SaveValidationTests`, `DataValidationTests`.

**Pure selector**
1. `EventSelector_WouldFire_UsesStrictLessThan` — `[TestCase]`: `(0.44, Publish)→true` · `(0.45, Publish)→false` · `(0.0, Publish)→true` · `(0.999, Publish)→false` · `(0.11, Day)→true` · `(0.12, Day)→false`.
2. `EventSelector_PickByWeight_MatchesWorkedExamples` — pool `[A(1), B(3), C(1)]`, W-E8: `u=0.10→A` · `u=0.50→B` · `u=0.90→C` · `u=0.0→A` · `u=0.999→C`. Plus single-element pool → that element for every `u`; empty pool → `null`.
3. `EventSelector_Eligible_FiltersTriggerFollowersAndRecent` — W-E10 exact, both trigger directions.
4. `EventSelector_Eligible_DropsRecentExclusion_WhenItWouldEmptyThePool` — catalog `[A]`, recent `[A]` → eligible `[A]`, no throw (§4.5).
5. `EventSelector_SameSeedAndKey_ReturnsSameEvent` — `Roll(12345, Publish, k)` twice for `k ∈ 0..49` → identical; and over those 50 keys, `Roll(…Publish…)` and `Roll(…OnDayChange…)` differ at least once (trigger-disjointness smoke).
6. `EventSelector_RollSeed_IsDisjointFromPostAndCycleSeeds` — seed 12345, `key ∈ 0..99`, both triggers: `RollSeed` never equals `Seed*0x9E3779B97F4A7C15 + (k+1)*0xD1B54A32D192ED03` nor `TrendSelector.CycleSeed(12345, k)`.
7. `EventSelector_DifferentSeeds_ProduceDifferentSequences` — seeds 12345 vs 999, 200 publish rolls → sequences differ (guards a constant-folded seed).
8. `EventSelector_FireRate_IsCloseToConfiguredChance` — 2000 publish rolls, chance 0.45, no pending/cooldown: fire count ∈ **[820, 980]** (expected 900).

**Service & pacing**
9. `EventService_PublishTrigger_FiresAtMostOncePerPost` — chance 1.0, cooldown 0, resolving between: 5 publishes → exactly 5 `EventRaised`. Without resolving: exactly **1**.
10. `EventService_NoRollWhilePending` — chance 1.0; publish, then advance 10 game days: `EventRaised` fired exactly once, `PendingEventId` unchanged throughout.
11. `EventService_CooldownBlocksNextEvent_AndIsStampedAtResolve` — chance 1.0, cooldown 24. Publish → raise; `LastEventTick == EventTickNever` **before** resolve; `Resolve(0)` at tick `T` → `LastEventTick == T`. Publish at `T+8` → no raise. Advance to `T+24`, publish → raise.
12. `EventService_RecentEventIds_ExcludeAndTrim` — history length 6, resolve 8 distinct events: `RecentEventIds.Count == 6`, most-recent-first, and none of the 6 appears in `Eligible` while in the ring.

**All four archetypes, exact numbers**
13. `EventService_CommentReply_AppliesFollowersAndEnergy` — 3-choice comment, choice 0 = `(+40, −5, 0%)`. `F=200, E=60` → `F=240, E=55`; `FollowersChanged(240, +40)`; `EnergyChanged(55, −5)`; `EventResolved(def, 0, (+40,−5,0))`; `PendingEventId == ""`.
14. `EventService_Collab_AcceptAppliesCost_DeclineIsSilent` — accept `(+150, −20, 0%)` → `F=350, E=40`. Decline `(0,0,0)` → **no** `FollowersChanged`, **no** `EnergyChanged`, `EventResolved` still fires with a neutral payload.
15. `EventService_ViralMoment_SingleChoice_AppliesBoost_AndSkipEqualsResolve` — one choice `(+80, 0, +30%)`: `NextPostReachBonusPercent == 30`, `NextPostReachMultiplier == 1.30`, `NextPostModifierChanged(1.30)` once. `Skip()` on a fresh instance produces the identical state (SkipChoiceIndex resolves to 0).
16. `EventService_Hater_SnarkAppliesPenalty_IgnoreIsNeutral` — snark `(+10, 0, −15%)` → multiplier `0.85`; ignore `(0,0,0)` → multiplier stays `1.0`, no `NextPostModifierChanged`.
17. `EventService_ClampsFollowersAndEnergy` — W-E5: `Max 100, E 92, +15` → `E=100`, `EnergyChanged(100, +8)`. W-E6: `E 6, −10` → `E=0`, `EnergyChanged(0, −6)`. W-E7: `F 30, −50` → `F=0`, `FollowersChanged(0, −30)`. In all three, `EventResolved`'s payload carries the **clamped** deltas.
18. `EventService_ResolveOutOfRangeIndex_FallsBackToSkipChoice` — `Resolve(-1)` and `Resolve(99)` each apply `SkipChoiceIndex`'s effects exactly once and clear pending.

**Like curve & publish integration**
19. `LikeCurve_ComputeTotal_WithUnitBoost_IsBitIdenticalToFourArg` — `[TestCase]` over ≥10 `(m,r,x,T)` tuples incl. every §11 value: `ComputeTotal(m,r,x,T,1.0) == ComputeTotal(m,r,x,T)`, and `== ComputeTotal(m,r,x)` when `T == 1.0`.
20. `LikeCurve_ComputeTotal_WithBoost_MatchesWorkedExamples` — `[TestCase]`: `(1.000, 300, 1.0, 1.0, 1.30) → 390` · `(1.000, 300, 1.0, 1.45, 1.30) → 566` · `(1.000, 1135.7010852, 1.0, 1.0, 0.85) → 965` · `(1.000, 6240, 1.0, 1.0, 1.30) → 8112` · controls `(1.000, 300, 1.0, 1.45, 1.0) → 435` · `(1.000, 300, 1.0, 1.0, 1.0) → 300`.
21. `PublishPost_ConsumesBoostExactlyOnce` — set `+30%`; publish A → `A.BoostBonusPercent == 30`, `state.NextPostReachBonusPercent == 0`, `NextPostModifierChanged(1.0)` fired; publish B → `B.BoostBonusPercent == 0`.
22. `TryPublishPost_BlockedByEnergy_DoesNotConsumeBoost` — energy below cost, `+30%` pending: attempt fails with `InsufficientEnergy`, `state.NextPostReachBonusPercent` still 30, `Posts.Count` and `NextPostIndex` unchanged.
23. `PublishPost_OnTrendAndBoosted_AttributesTrendAgainstBoostedBaseline` — W-E2 exact: `TotalLikesTarget == 566`, `TrendBonusLikes == 176`, `BoostBonusPercent == 30`, `WasOnTrend == true`.
24. **`PublishPost_ScoresAndRngFactor_AreUnchangedByEvents`** — seed 12345, 20 consecutive posts, facade **with** an event catalog (chance 1.0, every event resolved with a neutral choice) vs facade **without**: `Creativity`, `Freshness`, `Visuals`, `RngFactor` identical, and `TotalLikesTarget` identical. **The RNG-stream-discipline guard** (mirrors `SPEC-trends.md` test 8, `SPEC-money-gear.md` test 20).

**Catch-up**
25. `CatchUp_ProducesIdenticalEventStateToOnlinePlay` — same seed/state, Run A advances 64 ticks online, Run B calls `facade.CatchUp(elapsed)` for the same span: identical `PendingEventId`, `LastEventTick`, `RecentEventIds`, `NextPostReachBonusPercent`, and **string-identical save JSON** (extends `SPEC-energy.md`'s test 16 fixture).
    Plus **25b** `EventRaised_FiresAfterFacadeDayAdvanced` — observation order across a day boundary: `TrendChanged` → `DayAdvanced` → `EventRaised` (pins §7's construction order).
26. `CatchUp_LongAbsence_LeavesExactlyOnePendingEvent` — day chance 1.0, 8 days (64 ticks) of catch-up → exactly **one** `EventRaised`; `PendingEventId` equals `Roll(seed, OnDayChange, firstCrossedDay)`'s pick.

**Save**
27. `SaveLoad_RoundTripsEventFields` — `PendingEventId = "evt_first_fan"`, `LastEventTick = 96`, `NextPostReachBonusPercent = 30`, `RecentEventIds = ["evt_a","evt_b"]`, one post with `BoostBonusPercent = 30` → save → load → exact; canonical JSON contains the keys in §6.3's positions.
28. `Load_PreEventV3Payload_DefaultsEventFieldsAndStaysV3` — the existing v3 fixture **without** the five new keys → `Outcome == Loaded`, `LoadedFromVersion == 3`, `State.SchemaVersion == 3`, `PendingEventId == ""`, `LastEventTick == EventTickNever`, `NextPostReachBonusPercent == 0`, `RecentEventIds` empty, every post `BoostBonusPercent == 0`, and every other field byte-identical (incl. `RngFactor == 0.9612345678901234` exactly). **The "v3 stays v3" proof.**
29. `Load_BadEventState_IsRepairedWithWarnings` — `pendingEventId: "evt_ghost"` not in `knownEventIds` → cleared, warning `unknown-event-id:evt_ghost`; `nextPostReachBonusPercent: 500` → 100, warning `next-post-boost-clamped:500->100`; 20 `recentEventIds` → 16, warning `recent-events-trimmed:20->16`; `lastEventTick: -7` → `-1`, warning `last-event-tick-repaired`. All `Outcome == Loaded`.

**Data & zero-code**
30. `DataValidation_EventCatalogAssetIsWellFormed` — every `EventSO` in the shipped `EventCatalog.asset`: unique non-empty `_id`; `_choices.Count ∈ [1,3]`; every `_label` non-empty and ≤28 chars; `_weight > 0`; `_skipChoiceIndex == -1 || ∈ [0, Count-1]`; `_triggers != None`; `_minFollowers >= 0`; `_maxFollowers == 0 || > _minFollowers`; every effect percent ∈ `[-50, 100]`; `_fromName` ≤18 chars; `_bodyText` ≤120 chars; `_resultText` ≤60 chars. Plus: the pack has ≥1 event of each `EventKind`, and ≥1 event whose skip choice is fully neutral.
31. `EventCatalog_NewEventAsset_ParticipatesWithZeroCode` — build an `EventCatalog` from the shipped defs **plus** one synthetic `EventDef` constructed in-test; roll 500 publish rolls at chance 1.0 → the synthetic id appears at least once, and resolving each of its choices applies the exact authored effects. **This is the campaign-acceptance "add one test item of each kind with zero code" proof, expressed as a test.**

---

## 11. Worked examples (binding — write these as tests before the code)

All use `X = 1.0` (the mean), `audienceScale = 1.0`, `RoundHalfAway`, and the shipped reach values pinned by `LikeCurveTests` (`R(100)=300`, `R(1000)=1135.7010852`, `R(10000)=6240`).

**W-E1 — boost only, off-trend, F=100, steady state `S=20 → M=1.000`, `B=1.30`**
`((1.000 × 300) × 1.0) × 1.0 × 1.30 = 390.0` → **390 likes** (vs 300). Δ **+90 (+30.0 %)**.

**W-E2 — boost **and** trend, F=100, `T=1.45`, `B=1.30`**
`((((1.000 × 300) × 1.0) × 1.45) × 1.30) = 435.0 × 1.30 = 565.5` → **566 likes**.
Attribution: `trendBaseline = ComputeTotal(1.000, 300, 1.0, 1.0, 1.30) = 390` → **`TrendBonusLikes = 566 − 390 = 176`**, `BoostBonusPercent = 30`. (**+88.7 %** over the 300-like steady state — the single-post excitement number, one-shot and earned by two correct decisions.)

**W-E3 — penalty boost, F=1,000, `B=0.85`, `T=1.0`**
`1135.7010852 × 0.85 = 965.34592242` → **965 likes** (vs 1136). Δ **−171 (−15.0 %)**. A snarky reply costs a real, legible post.

**W-E4 — boost at scale, F=10,000, `B=1.30`**
`6240 × 1.30 = 8112.0` → **8112 likes** (vs 6240). Δ **+1872**. Exactly **+30 %** at F=100, 1,000 and 10,000 — whole-reach scaling keeps events relevant at every audience size (the `SPEC-trends.md` §2.1 argument, reused deliberately).

**W-E5 — energy ceiling.** `Max 100`, `Current 92`, `EnergyDelta +15` → `Energy = 100`, applied delta **+8**, `EnergyChanged(100, +8)`; the result row reads `⚡ +8 energy`, not `+15`.
**W-E6 — energy floor.** `Current 6`, `EnergyDelta −10` → `Energy = 0`, applied delta **−6**, `EnergyChanged(0, −6)`.
**W-E7 — follower floor.** `Followers 30`, `FollowersDelta −50` → `Followers = 0`, applied delta **−30**, `FollowersChanged(0, −30)`.

**W-E8 — weighted pick, RNG-independent.** Pool in catalog order `[A(w=1), B(w=3), C(w=1)]`, `totalWeight = 5`:

| `u_pick` | `target = u × 5` | accumulate | result |
|---|---|---|---|
| 0.10 | 0.5 | A→1 (0.5 < 1) | **A** |
| 0.50 | 2.5 | A→1, B→4 (2.5 < 4) | **B** |
| 0.90 | 4.5 | A→1, B→4, C→5 (4.5 < 5) | **C** |

**W-E9 — fire decision.** `u_fire = 0.44` at `PublishTriggerChance 0.45` → **fires**. `u_fire = 0.45` → **does not** (strict `<`). `u_fire = 0.11` at `DayTriggerChance 0.12` → **fires**.

**W-E10 — eligibility.** Catalog in order: `E1(Any, min 0)`, `E2(AfterPublish, min 0)`, `E3(OnDayChange, min 1000)`, `E4(Any, min 0)`. Recent = `["E4"]`.
* `trigger = OnDayChange, F = 200` → eligible **`[E1]`** (E2 wrong trigger, E3 below `minFollowers`, E4 in recent).
* `trigger = AfterPublish, F = 200` → eligible **`[E1, E2]`**.
* `trigger = OnDayChange, F = 2000` → eligible **`[E1, E3]`**.
* Degenerate: catalog `[E4]`, recent `["E4"]` → the exclusion is dropped → eligible **`[E4]`**.

**W-E11 — pacing gate trace** (chance forced to 1.0 for both triggers, cooldown 24, `TicksPerGameDay 8`; this is exactly test 11's script):

| Tick | Action | Gate outcome |
|---|---|---|
| 0 | publish post 0 | `LastEventTick == −1` → cooldown inert → **fires**, pending set |
| 8 | day boundary | pending occupied → **no roll** |
| 12 | player resolves | effects applied, pending cleared, `LastEventTick = 12` |
| 16 | day boundary | `16 − 12 = 4 < 24` → **blocked** |
| 20 | publish post 1 | `20 − 12 = 8 < 24` → **blocked** (this is "max 1 event per post" biting in the sub-cooldown window) |
| 36 | publish post 2 | `36 − 12 = 24 ≥ 24` → **fires** |

---

## 12. Implementation order (each step leaves the project compiling and green)

1. `Core/Events/`: `EventTrigger`, `EventTriggerMask`, `EventKind`, `EventEffects`, `EventChoiceDef`, `EventDef`, `EventCatalog`, `EventConfig`, `EventSelector`. **Tests 1–8.** *(Pure addition, nothing wired.)*
2. `LikeCurve.ComputeTotal` 5-arg overload; 4-arg forwards `1.0`. **Tests 19, 20. Gate: all 281 existing tests green, unmodified.**
3. `GameState` four fields + three constants; `ContentPiece.BoostBonusPercent`. *(Data only, no behaviour.)* Gate: compiles, green.
4. `EnergyService.ApplyDelta(int)`. **Test 17 (energy half).**
5. `EventService`. **Tests 9–18.**
6. `SimulationFacade` wiring: ctor params, `Events`, three forwarded events, pinned `DayAdvanced` subscription order, `PublishPostInternal` boost consume + attribution + trailing `OnPostPublished`. **Tests 21–24, 25b.**
7. Catch-up. **Tests 25, 26.**
8. `SaveCodec` five additive keys + key order; S14–S17 in `SoftValidateAndRepair`; `SaveService.Load` trailing `knownEventIds`. **Tests 27–29 + the ONE authorized `Save_ProducesExpectedJsonText` literal update. Gate: full suite green.**
9. `Game.Data`: `EventChoiceEntry`, `EventSO`, `EventCatalogSO` (+ both `OnValidate`s), `EventConfigSO` + `EventConfig.asset`. Wire into `GameBootstrap`: serialized fields, `ToCore()`, `AllEventIds()` into `SaveService.Load`, and passed to **both** `SimulationFacade` constructions — `ContinueGame` **and** `StartNewGame` (the S3.2b defect that already bit Stage 3 and Stage 4; a facade missing the catalog silently disables events end to end). **Tests 30, 31.**
10. `EventCardViewModel`, `EventCardView`, `EventCard.uxml` / `EventCard.uss`; `SummaryCardView.IsShowing`; `UIRootController.TryPresentPendingEvent` wired from `HomeFlowState.Enter`, the `EventRaised` subscription, and `OnSummaryDismissed`; `Update` ticks the card. Add a `DebugForceEventChoice(int)` editor hook (the `DebugForce*` precedent) for gate evidence.
11. Badges: `HomeViewModel` / `ScorePreviewViewModel.NextPostReachBonusPercent` + `NextPostModifierChanged` subscription; `PostCardViewModel.BoostBonusPercent` + `PostCardView` boost chip; pass-through in `OnPostPublished` and `RebuildFeedFromSave`.
12. `icon_speech.png` import + USS. *(Optional; steps 10–11 ship label-only without it.)*

---

## 13. Out of scope (explicitly deferred)

Stage 6 milestones. Event **chains** / multi-step quests / follow-up events referencing a previous choice. Per-commenter portraits (beyond the tinted avatar disc). Once-per-game / one-shot events and any permanent seen-set. Topic-conditioned, gear-conditioned or trend-conditioned events. Cash effects (§13 question). A real loyalty/retention stat (F1). Events during the create/preview flow (they defer to Home by construction). Notification integration and any push/local-notification hook. Event history or an inbox screen. Multiple simultaneous pending events, or any queue. Localization of reply text. Sound. Save schema v4.

---

## 14. Skills applied

* **`scriptableobject-architecture`** — adopted wholesale for §2: `[SerializeField] private` + public getters, `[CreateAssetMenu]` under the existing `Influence/` path, validation attributes (`[Range]`, `[Min]`) *plus* real rules in `OnValidate`, SO as a pure data container with **zero logic** (all behaviour is `Game.Core`), mapped across the assembly boundary by `ToCore()` exactly like `TopicSO`/`GearSO`/`TrendConfigSO`. Its "designers tweak values without code changes" driver is what produced the single-schema decision (§2.1) and the `EventCatalogSO` registry — adding an event is *create asset + drag*, which is literally the campaign-acceptance criterion, and test 31 proves it. **Did not adopt** `GameEventSO` channels, `GameEventListener`, or `RuntimeSetSO`: this project has zero SO event channels and uses plain C# events end-to-end.
* **`event-bus-system`** — **deliberately not adopted as an architecture; adopted as discipline.** The name collision is the trap: this is a *content* event system (narrative beats authored as data), not a cross-system message bus. Three prior rulings already settled the bus question (STATUS.md S0 open question — "no event bus exists, grep-verified", resolved to `SimulationFacade` plain C# events; `SPEC-trends.md` §12; `SPEC-energy.md`), and this feature adds exactly **three** subscribers, all in `UIRootController`. Introducing a static `EventBus` now would create two messaging paradigms for one card. What **is** taken from the skill: (a) **immutable, value-type payloads** — `EventEffects` is a `readonly struct` passed by value, and it carries *applied* values so no subscriber can be lied to; (b) its "**NEVER** forget to unsubscribe" rule → §8.4's presentation subscription is registered in `EnterGameplay`/`Enter()` and torn down symmetrically, matching `TopicSelectFlowState`'s shipped `Enter`/`Exit` pattern; (c) "**NEVER** put heavy logic in event handlers" → `EventRaised` handlers only present a card; every mutation already happened in Core before the event fired; (d) "group related events in a single file" → all three facade events are declared together with the existing block. `EventDef` stays a **class**, not a struct, because it is catalog-lifetime data with a list inside, never a per-frame allocation — the skill's zero-alloc guidance targets hot paths, and this is a once-per-minute path.
* **`mvvm-binding-system`** — adopted: the Model/ViewModel/View split (`EventDef` → `EventCardViewModel` → `EventCard.uxml`), a ViewModel that is plain C# and unit-testable without Play Mode, display-ready strings computed in the VM (result rows, kind label), a View with **zero** game logic, `[Range]`-style guards against redundant notification, and USS kept strictly separate from UXML. **Deliberately diverged** from its `[CreateProperty]` / `INotifyBindablePropertyChanged` / `rootVisualElement.dataSource` mechanism: every shipped view in this project (`HudBarView`, `PostCardView`, `ShopScreenView`, `SummaryCardView`, `TitleScreenView`) uses hand-wired plain C# events plus an explicit `Bind(vm)` / `Unbind()`, and adding Unity 6 runtime binding for one card would leave the project with two UI paradigms and a `com.unity.properties` source-generator dependency the manifest does not currently lean on. Its TDD contract is honoured structurally: §11 and §10 are written before §12, so every formula has arithmetic a test can be written from before any code exists.
* *(Consulted, in-repo conventions, not skill files)* — `MethodName_Condition_ExpectedResult` naming and `[TestCase]` parameterisation matching `LikeCurveTests`; the `SPEC-money-gear.md` §4.4 / `SPEC-trends.md` §2.1 "additive overload, RNG draw order sacred, legacy signature forwards a neutral value" pattern, reproduced exactly for `LikeCurve.ComputeTotal`; `SPEC-trends.md` §6.3's version-gate rule, applied to reach the opposite conclusion from Stage 4 for the correct reason; the S2.4b "scope your queries / `Ignore` your children" UI lesson.

---

## 15. Open questions and flags

**The one question for the human at the gate:**

> **Q — should events be allowed to move CASH?** I have ruled **no** for v1 (§3.1): the plan explicitly narrows the vocabulary to "followers ±, energy ±, next-post modifier", and the Stage-2 economy table was human-approved with posts as the only income, so a free-cash event silently re-tunes the approved gear ramp. The cost of that ruling is that **collab offers cannot pay you** — they pay in followers, which is thematically fine ("they shouted you out") but will feel slightly off when the orchestrator writes a sponsorship-flavoured event in the pack. If you want money in the pack, it is one `int _cashDelta` field, one `Wallet.Credit`/`TrySpend` call, one save key, and a bound (I would cap a single event at **≤ 1 post's income at the player's current follower level** — roughly $20 at F=100, $130 at F=1,000). Say the word before item 2 is drafted; after the pack is written it costs a rewrite of the collab entries.

Other flags, ruled by me, logged for STATUS.md:

1. **F1 — "loyalty" is dropped and mapped to followers** (§3.4). No loyalty stat exists; adding one creates a persisted number nothing reads. The pack's *writing* carries the loyalty feeling. If a real retention stat is wanted, it belongs with Stage 6, not here.
2. **F2 — events fire during offline catch-up, by necessity, not by preference** (§5). Suppressing them would break `SPEC-energy.md` test 16's tick-for-tick save-JSON identity. The pending slot caps an 8-day absence at exactly one card. This also means an event can fire **during sleep** and surface after "Good morning" — deliberate, and I think charming; say so if it reads as intrusive and the fix is a one-field `DayTriggerChance` tune, not a code change.
3. **F3 — skip is not free** (§1.5): the scrim tap resolves the event's designated passive choice. The pack MUST therefore make its last choice the passive one for every event; `OnValidate` and test 30 enforce the index, but only a human read can enforce that the *text* is passive. This is a pack-review item at the item-2 gate.
4. **F4 — the boost is assignment, not accumulation** (§3.2). Two events in a row cannot stack; the second overwrites the first. This is deliberate (no ×1.69 monsters, no combination rule to design) but means a player who gets two boosts back-to-back "loses" one. Cheap to change to `max()` if playtest complains.
5. **F5 — conditions are only trigger + follower band** (§2.3). No topic-conditioned comments ("someone replied to your cooking post"), which is the single most obvious missing flavour. Adding it needs `ContentPiece`-of-the-triggering-post context threaded into `Roll` — real work, and it makes the pack harder to write. Deferred; flag if the pack feels generic.
6. **F6 — save stays at v3** (§6.3). All five new keys are `TryGet`-with-default with semantically correct defaults, and no `Require*` key is added. This preserves v4 for Stage 6. Consequence to accept, already true twice before: two files can both say `schemaVersion: 3` with different key sets.
7. **F7 — `Save_ProducesExpectedJsonText` is the ONLY authorized existing-test edit** (§6.5). Any second red test is a spec bug — report it, do not patch it.
8. **F8 — the event catalog's list ORDER affects which event a seed picks** (§4.3), the same way `TopicCatalogSO` order affects trends. Reordering the pack is a design change, not a refactor. Must be stated in `EventSelector`'s XML doc.
9. **F9 — no new `ScreenKind`** (§8.1). The card is an overlay on the `SummaryCardView` model. If a future stage wants events to be a full screen (e.g. a DM inbox), that is a new spec, not an extension of this one.
10. **F10 — the pack must supply ≥1 event per `EventKind` and ≥1 fully-neutral skip choice** (test 30), and every body must fit 120 chars / every button label 28 chars. These are hard layout budgets, not style suggestions — they are what keeps the card inside the ≤4:3 compact aspect that already bit Stage 4's feed sheet.

---

**Relevant absolute paths**

Files this spec changes: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/LikeCurve.cs`, `.../Scripts/Core/GameState.cs`, `.../Scripts/Core/ContentPiece.cs`, `.../Scripts/Core/SimulationFacade.cs`, `.../Scripts/Core/EnergyService.cs`, `.../Scripts/Core/Saves/SaveCodec.cs`, `.../Scripts/Core/Saves/SaveService.cs`, `.../Scripts/Presentation/GameBootstrap.cs`, `.../Scripts/Presentation/UIRootController.cs`, `.../Scripts/Presentation/Flow/HomeFlowState.cs`, `.../Scripts/Presentation/Views/SummaryCardView.cs`, `.../Scripts/Presentation/Views/PostCardView.cs`, `.../Scripts/Presentation/ViewModels/HomeViewModel.cs`, `.../Scripts/Presentation/ViewModels/ScorePreviewViewModel.cs`, `.../Scripts/Presentation/ViewModels/PostCardViewModel.cs`, `.../Assets/_Game/UI/Theme.uss`, `.../Assets/_Game/UI/PostCardView.uss`, `.../Assets/_Game/UI/HomeScreen.uxml`, `.../Assets/_Game/Tests/SaveRoundTripTests.cs` *(one authorized literal update)*

New code roots: `/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Scripts/Core/Events/` (`EventTrigger.cs`, `EventKind.cs`, `EventEffects.cs`, `EventChoiceDef.cs`, `EventDef.cs`, `EventCatalog.cs`, `EventConfig.cs`, `EventSelector.cs`, `EventService.cs`), `.../Scripts/Data/EventSO.cs`, `.../Scripts/Data/EventCatalogSO.cs`, `.../Scripts/Data/EventConfigSO.cs`, `.../Assets/_Game/Data/Events/*.asset`, `.../Assets/_Game/Data/EventCatalog.asset`, `.../Assets/_Game/Data/EventConfig.asset`, `.../Scripts/Presentation/ViewModels/EventCardViewModel.cs`, `.../Scripts/Presentation/Views/EventCardView.cs`, `.../Assets/_Game/UI/EventCard.uxml`, `.../Assets/_Game/UI/EventCard.uss`, `.../Assets/_Game/Art/UIPixel/icon_speech.png` *(optional)*, `.../Assets/_Game/Tests/EventSelectorTests.cs`, `.../Tests/EventServiceTests.cs`, `.../Tests/EventEffectTests.cs`, `.../Tests/EventCatchUpTests.cs`

Key reference files read for this spec: `.../Core/SimulationFacade.cs`, `.../Core/DeterministicRng.cs`, `.../Core/Trends/TrendSelector.cs`, `.../Core/Trends/TrendService.cs`, `.../Core/EnergyService.cs`, `.../Core/EnergyConfig.cs`, `.../Core/GameClock.cs`, `.../Core/OfflineCatchUp.cs`, `.../Core/CatchUpSummary.cs`, `.../Core/GameState.cs`, `.../Core/BalanceConfig.cs`, `.../Core/LikeCurve.cs`, `.../Core/PostSimulator.cs`, `.../Core/ScoreGenerator.cs`, `.../Core/Gear/ScoreModifiers.cs`, `.../Core/Gear/GearService.cs`, `.../Core/Economy/Wallet.cs`, `.../Core/FollowerConversion.cs`, `.../Core/Saves/SaveCodec.cs`, `.../Core/Saves/SaveService.cs`, `.../Core/Saves/MigrationV2ToV3.cs`, `.../Data/TopicSO.cs`, `.../Data/GearSO.cs`, `.../Data/GearCatalogSO.cs`, `.../Presentation/GameBootstrap.cs`, `.../Presentation/UIRootController.cs`, `.../Presentation/Flow/{HomeFlowState,SleepFlowState,FlowStateMachine}.cs`, `.../Presentation/Views/{SummaryCardView,ScreenKind}.cs`, `.../Presentation/ViewModels/{HudViewModel,PostCardViewModel}.cs`, `.../UI/Theme.uss`, `.../UI/SummaryCard.uxml`, `.../UI/SummaryCard.uss`, `.../Art/` tree listing, `/Users/alperen/Documents/Katafalk/Influence/.claude/plans/PLAN-mechanics-campaign.md`, `.../plans/SPEC-trends.md`, `.../plans/SPEC-energy.md`, `.../plans/STATUS.md`, `.../skills/scriptableobject-architecture/SKILL.md`, `.../skills/event-bus-system/SKILL.md`, `.../skills/mvvm-binding-system/SKILL.md`