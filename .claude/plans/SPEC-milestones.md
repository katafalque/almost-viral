---
spec: SPEC-milestones.md
stage: PLAN-mechanics-campaign — Stage 6 item 1 (FINAL campaign stage)
author: unity-game-architect
date: 2026-08-23
status: awaiting orchestrator ruling on §1 flags, then implementation
---

# SPEC: Milestones — Stage 6 item 1

## 0. Verified facts from the code (everything below is built on these, not guesses)

Read before writing: `SimulationFacade`, `FollowerConversion`, `EventService`, `Wallet`, `GameState`,
`SaveCodec`, `SaveService`, `MigrationV2ToV3`, `SaveMigrations`, `OfflineCatchUp`, `RoomDioramaView`,
`AmbientStateMachine`, `FxSpritePool`, `RoomAnchors`, `HudBarView`/`HudViewModel`/`HudBar.uxml`/`HudBar.uss`,
`Theme.uss`, `SummaryCardView`, `EventCardView`, `UIRootController`, `GameBootstrap`, `SaveController`,
`GearSO`/`GearLineSO`/`EventSO`/`EventCatalogSO`, `NumberFormatter`, `Easing`, `ShopMotion`,
`SPEC-events.md` §5/§6/§8, `SPEC-money-gear.md` §3.B, STATUS.md.

| # | Fact | Consequence for this spec |
|---|---|---|
| F0.1 | `SimulationFacade.FollowersChanged` is the **single** funnel: `PostSimulator.FollowersChanged` (post-day conversion) **and** `Events.FollowersChanged` (§3.2 event effects) both forward into it. Catch-up drives `GameClock.AdvanceTicks`, i.e. the identical tick path. | One subscription to `FollowersChanged` inside the facade covers **all three** paths. No new hooks in `FollowerConversion`/`EventService`. |
| F0.2 | Followers can **decrease**: `EventService.Resolve` does `Math.Max(0, before + delta)`. | A re-crossing rule is mandatory, not theoretical. |
| F0.3 | `SPEC-events.md` §6.3 point 3 states verbatim: *"v4 is preserved for Stage 6. Milestones will persist claimed-threshold state that genuinely wants to be explicit on disk."* | No cross-spec conflict in bumping to v4 — but the bump must still be justified on the **version-gate rule**, not on the promise. See §6.1. |
| F0.4 | `MigrationV2ToV3` + `GameState.EnergyUnset` establish the pattern for *"the correct default needs config the migration doesn't have"*: config-free migration writes a marker, the **service constructor** resolves it. | Milestones have exactly this problem (a v3 save at 40K followers must not re-grant four cash bonuses). Solved by a **reconciliation pass** in `MilestoneService`'s ctor, §4.3. |
| F0.5 | `RoomDioramaView` builds every prop as an absolutely-positioned `VisualElement` from a room-px anchor via `RoomAnchors.ToPercent`; gear slots are data-driven (`SetGearTier`), paint order == insertion order. | Plaques are the same mechanism, one band earlier. Zero new rendering tech. |
| F0.6 | `RoomAnchors.DioramaTop`: on 1290×2796, room y=0 lands at device y=−637 ⇒ **room y < 127 is off-screen**, and room y 190–218 sits behind the opaque `ui_topbar.png` band (device 315–455). On a 4:3 panel the clamp pushes it further: device y=0 == room y≈237. | **The only wall area reliably visible on every aspect is room y ≈ 255–332** (below the window, above the bed/floor line 337). Measured against `room_live_maxed_v3.png`. Plaques go there. This is a hard constraint, not a preference. |
| F0.7 | Ambient waypoints are `{72, 112, 152}`; the idle sprite's body bbox is ≈ ±25 room px from centre. | The character occupies room x ≈ 47–177 at all times. Wall decor at x ≥ 200 is never occluded. |
| F0.8 | `spr_prop_ringlight_t2` occupies room x 122–200, y 239–312 (measured from `composites_v2/room_maxed_v2.png`); shelf bottom ≈ y 253; chair top ≈ y 332. | Free wall block, all gear states: **x 202–252, y 258–332**. |
| F0.9 | `AmbientState.Sitting` is reachable **only** via `ForceState`, and `ForceState` sets `_isHomeContext=false`; `SetScreen(Home)` afterwards re-enters home idle. | A `Celebrate` pose needs **zero** `AmbientStateMachine` changes — same pattern as Sitting. |
| F0.10 | `FxSpritePool` hard cap = 12 concurrent, lives on the diorama's `fx-layer` (below every screen). | Confetti cannot use it: it needs ~16 pieces **above** the card. New small pool. |
| F0.11 | `ShopMotion`/`TitleMotion` are pure `System.Math`-only static classes in `Game.Presentation.Views`, EditMode-tested. | Precedent for a pure, tested `CelebrationMotion`. |
| F0.12 | HUD top bar at 1290 wide: inner width 1130; avatar+margin 140; `identity-stack` is `flex-grow:1` and already **full** (handle 60px + gap 20 + energy bar 60px = 140px row height). Glyph advance measured from `room_live_maxed_v3.png`: ≈46 device px/glyph at `--font-stat-lg` (100px), ≈18–20 px/glyph at 40px. | There is **no free line** for a title. §7.1 resolves this, and exposes a real pre-existing hazard: `FormatExact(1_000_000)` = `"1,000,000"` = 9 glyphs ≈ 414 px, which breaks the bar exactly when milestones start mattering. |
| F0.13 | Exactly **six** places hardcode the current schema version in tests (grep-verified): `SaveMigrationTests` :110, :169; `EnergyTests` :445; `SaveValidationTests` :203, :291; `SaveRoundTripTests` :145 (canonical literal). Everything else asserts `SaveService.CurrentSchemaVersion`. | The §6.5 authorized-edit list is genuinely exhaustive (the S4 "5th hardcoding" incident cannot recur). |
| F0.14 | Total gear catalog cost = **$3,300** (120+150+180+210+480+600+720+840); fully bought around post 35 / ≈3.5K followers (`SPEC-money-gear.md` §3.B). Nominal cash/post: $18 @100, $88 @1K, $775 @10K. | Cash-bonus calibration, §2.2, and the honest F3 sink flag. |

---

## 1. Player-facing text — **defaults proposed, human approves at the gate**

Titles are the game's voice, like the event pack. I propose defaults rather than blocking; the orchestrator
should surface them for approval at the S6 gate. Changing one later is a single string in one `.asset`.

**Constraint (hard, from F0.12):** title ≤ **14 characters**. Enforced in `MilestoneSO.OnValidate`.
At 999,999 followers the identity stack shrinks to ≈210–290 px of title room; 14 glyphs ≈ 250–280 px.
Longer titles will ellipsize rather than overflow (§7.1), but 14 is the "always fully legible" budget.

| Threshold | id | Title (≤14) | Card headline | Cash bonus | Decor |
|---|---|---|---|---|---|
| 1,000 | `ms_1k` | **Rising Star** (11) | `1,000 FOLLOWERS` | **$250** | bronze plaque |
| 10,000 | `ms_10k` | **Trend Setter** (12) | `10,000 FOLLOWERS` | **$2,500** | silver plaque |
| 100,000 | `ms_100k` | **Main Character** (14) | `100,000 FOLLOWERS` | **$25,000** | gold plaque |
| 1,000,000 | `ms_1m` | **Actually Viral** (14) | `1,000,000 FOLLOWERS` | **$250,000** | gold plaque + ribbon |

*"Actually Viral" is the payoff on the game's own name ("Almost Viral"). If the human wants one word
changed, it is one field on one asset — no code, no test churn beyond the fixture in §9 T8.*

Flavor lines (optional `_flavorText`, ≤60 chars, shown under the headline):
`ms_1k` "A thousand people chose to see your face today."
`ms_10k` "The algorithm knows your name now."
`ms_100k` "You are the main character. Statistically."
`ms_1m` "Not almost. Actually."

---

## 2. Model and formulas

### 2.1 Threshold semantics (decided, all three answers stated explicitly)

1. **Crossing:** a milestone is claimed the first time `followers >= threshold` is observed. `>=`, not `>`.
2. **Monotonic / claimed-forever:** claims are **never revoked**. Followers dropping below a claimed
   threshold (only possible via a negative event effect, F0.2) changes nothing — the title stays, the
   plaque stays, and re-crossing grants nothing. Rationale: the cash was already paid (double-granting is a
   real defect, and events would make it farmable-adjacent); and taking a title away is punitive and
   off-tone for this game.
3. **Multi-crossing in one evaluation:** **all** newly satisfied milestones are claimed, in ascending
   threshold order, and **every** cash bonus is credited (entitlements are never dropped). Only **one**
   celebration is presented: the **highest** milestone claimed in that evaluation. This is `SPEC-events.md`
   §1.3's pending-slot philosophy applied verbatim — *cap the presentation, never the mechanics, never a queue*.
   Accepted cost (F2 in §12): if two milestones are claimed at once, the card shows the higher one's cash
   figure while the HUD counter tweens the true total.

### 2.2 Cash-bonus rule — `bonus = threshold / 4` (integer dollars)

Not hardcoded anywhere: each `MilestoneSO` carries an explicit `_cashBonus`. The rule is the **authoring
guideline** so a designer adding a threshold picks a number that lands in the same place.

Worked examples (nominal likes/post = `Reach(F)` with m·x = 1.0, matching `SPEC-money-gear.md` §3.B's table):

| F | `Reach(F)` = 0.40F + 40 + 22√F | rate µ$/like = 60000 + 90000F/(F+4000) | cash/post | bonus = F/4 | **bonus in "posts of income"** |
|---|---|---|---|---|---|
| 1,000 | 400+40+695.7 = **1,136** | 60,000+18,000 = **78,000** | **$88** | **$250** | **2.84** |
| 10,000 | 4,000+40+2,200 = **6,240** | 60,000+64,286 = **124,286** | **$775** | **$2,500** | **3.23** |
| 100,000 | 40,000+40+6,957 = **46,997** | 60,000+86,538 = **146,538** | **$6,886** | **$25,000** | **3.63** |
| 1,000,000 | 400,000+40+22,000 = **422,040** | 60,000+89,641 = **149,641** | **$63,155** | **$250,000** | **3.96** |

The invariant the table proves: **every milestone bonus is worth ~3–4 posts of income at the follower level
where it lands.** That is "a gift, not a new economy" — it cannot outpace the like curve, and it never
shortens the gear ladder by more than a few posts. The $250 at 1K is the one that genuinely buys something
(a T1 line, or half of Ring Light T2); everything above lands in the post-$3,300 sink-less zone — see F3.

### 2.3 `Evaluate` — worked examples (write these as tests before the code)

Fixture catalog = the four in §1. `Wallet` starts at $60.

**W1 — single crossing.** `state.Followers = 1_000`; `Evaluate(1000)` →
returns `1`; `ClaimedIds == ["ms_1k"]`; `Cash 60 → 310`; `PendingMilestoneId == "ms_1k"`;
`MilestoneClaimed` fired exactly once with `(ms_1k, 250)`.

**W2 — idempotence.** Repeat `Evaluate(1000)` twice more → returns `0`, `0`;
`Cash` stays **310** (not 810); `ClaimedIds.Count == 1`; no further events.

**W3 — multi-crossing.** From a fresh service, `Evaluate(100_000)` →
returns `3`; `ClaimedIds == ["ms_1k","ms_10k","ms_100k"]` (ascending);
`Cash 60 → 310 → 2,810 → 27,810`; `MilestoneClaimed` fired 3× in ascending order;
`PendingMilestoneId == "ms_100k"` (highest only).

**W4 — drop and re-cross (the F0.2 rule).** After W1 (`Cash 310`, claimed `ms_1k`):
`Evaluate(500)` → `0`, cash **310**, claimed unchanged, `CurrentTitle == "Rising Star"`.
`Evaluate(1_200)` → `0`, cash **310**. Nothing re-fires, ever.

**W5 — reconciliation (the migrated-save case).** `state = { Followers: 40_000, Cash: 5_000,
ClaimedMilestoneIds: [] , PendingMilestoneId: "" }` → construct `MilestoneService` →
`ClaimedIds == ["ms_1k","ms_10k"]`; **`Cash` still 5,000**; `Pending == null`;
`MilestoneClaimed` **never fired**; `CurrentTitle == "Trend Setter"`.

---

## 3. Data (ScriptableObjects) — zero-code additions

### 3.1 `MilestoneSO` (`Game.Data`, `[CreateAssetMenu(menuName = "Influence/Milestone", fileName = "Milestone")]`)

| Field | Type | Example (`ms_1k`) | Notes |
|---|---|---|---|
| `_id` | string | `ms_1k` | stable save key |
| `_followerThreshold` | int, `[Min(1)]` | `1000` | |
| `_title` | string | `Rising Star` | ≤14 chars, top bar |
| `_cardHeadline` | string | `1,000 FOLLOWERS` | empty ⇒ derived `FormatExact(threshold) + " FOLLOWERS"` |
| `_flavorText` | string `[TextArea]` | see §1 | ≤60 chars, optional |
| `_cashBonus` | long, `[Min(0)]` | `250` | 0 is legal (a purely cosmetic milestone) |
| `_decorSpriteId` | string | `decor_plaque_1k` | save-safe/logging key even when the sprite is null — **mirrors `GearSO._roomPropSpriteId`** |
| `_decorSprite` | Sprite | `spr_decor_plaque_1k` | |
| `_decorAnchorRoomPx` | Vector2Int | `(208, 266)` | top-left, raw 258×559 room space — **same convention as `GearSO._roomPropAnchorRoomPx`** |
| `_decorPaintOrder` | int | `5` | wall band, §7.2 |
| `_cardIcon` | Sprite | null | optional; card falls back to the decor sprite |

`OnValidate` (mirrors `GearSO`/`EventSO` house style — `Debug.LogError` with `this` as context):
`_id` non-empty · `_followerThreshold > 0` · `_title` non-empty and `Length <= 14` ·
`_cashBonus >= 0` · `_decorSpriteId` non-empty · `_flavorText.Length <= 60`.

`ToCore()` → `MilestoneDef(_id, _followerThreshold, _title, ResolvedCardHeadline, _flavorText, _cashBonus)`.
**No Sprite/Vector2Int crosses into Core** (`noEngineReferences`) — Presentation resolves visuals by id via
`ResolveMilestoneVisuals`, exactly like `ResolveEventVisuals`/`ResolveTopicVisuals`.

### 3.2 `MilestoneCatalogSO`

`List<MilestoneSO> _milestones`; `IReadOnlyList<MilestoneSO> Milestones`; `IEnumerable<MilestoneDef> ToCore()`;
`List<string> AllMilestoneIds()`. `OnValidate`: duplicate id → error; thresholds not strictly ascending →
error (authoring hygiene only — the Core catalog sorts defensively, §4.1, so file order can never break the game).

### 3.3 Assets to author

`Assets/_Game/Data/Milestones/ms_1k.asset`, `ms_10k.asset`, `ms_100k.asset`, `ms_1m.asset`,
`Assets/_Game/Data/MilestoneCatalog.asset`. Wired on `GameBootstrap` in `Game.unity`.

**Zero-code proof (campaign acceptance):** adding `ms_test_500.asset` (threshold 500, title `Tester`,
cash `5`, any sprite) and dragging it into the catalog is the entire operation — asserted mechanically by §9 T23.

### 3.4 `RoomArtLibrarySO` addition

`[SerializeField] CharacterAnimSO _celebrate;` + `public CharacterAnimSO Celebrate => _celebrate;`
(new `Assets/_Game/Data/Art/Anim_Celebrate.asset`). May be left **null** — §7.3 falls back to Idle.

---

## 4. Core logic (`Game.Core`, no UnityEngine)

### 4.1 New types — `Assets/_Game/Scripts/Core/Milestones/`

```csharp
public sealed class MilestoneDef
{
    public string Id; public int FollowerThreshold; public string Title;
    public string CardHeadline; public string FlavorText; public long CashBonus;
}

public sealed class MilestoneCatalog
{
    /// Sorted ascending by FollowerThreshold (ties broken by ordinal Id) at construction —
    /// authoring order never affects behaviour. Throws ArgumentException on a duplicate Id.
    public MilestoneCatalog(IEnumerable<MilestoneDef> defs);
    public IReadOnlyList<MilestoneDef> All { get; }   // ascending
    public bool TryGet(string id, out MilestoneDef def);
}
```

### 4.2 `MilestoneService`

```csharp
public sealed class MilestoneService
{
    public MilestoneService(GameState state, MilestoneCatalog catalog, Wallet wallet);

    public IReadOnlyList<string> ClaimedIds { get; }        // == state.ClaimedMilestoneIds
    public bool IsClaimed(string id);
    public MilestoneDef Pending { get; }                    // null when "" OR unknown id (defensive — mirrors EventService.Pending)
    public bool HasPending { get; }
    public MilestoneDef CurrentTitleMilestone { get; }      // highest-threshold CLAIMED def, null if none
    public string CurrentTitle { get; }                     // "" if none

    /// Claims every catalog milestone with Threshold <= followers that is not already
    /// claimed, ascending; credits each CashBonus; assigns the pending slot to the
    /// HIGHEST claimed this call. Returns the number claimed. Never mutates followers.
    public int Evaluate(int followers);

    public void ClearPending();                             // card dismissed

    public event Action<MilestoneDef, long> MilestoneClaimed;        // def, cash actually credited
    public event Action<MilestoneDef> PendingCelebrationChanged;     // def, or null when cleared

#if UNITY_EDITOR-equivalent: plain public, DebugForce* precedent
    public void DebugForcePending(string milestoneId);      // gate evidence, bypasses thresholds
#endif
}
```

Pseudocode for `Evaluate` (order is binding — the tests pin it):

```
claimed = 0
foreach def in catalog.All (ascending):
    if def.FollowerThreshold > followers: break        // ascending ⇒ safe early-out
    if IsClaimed(def.Id): continue
    state.ClaimedMilestoneIds.Add(def.Id)
    long credited = def.CashBonus
    if credited > 0: wallet.Credit(credited)            // raises CashChanged -> HUD
    MilestoneClaimed(def, credited)
    if pendingDef == null || def.FollowerThreshold > pendingDef.FollowerThreshold:
        state.PendingMilestoneId = def.Id ; pendingChanged = true
    claimed++
if pendingChanged: PendingCelebrationChanged(Pending)
return claimed
```

*Pending assignment is **assignment, never accumulation** — the `SPEC-events.md` F4 boost precedent.*

### 4.3 Reconciliation (the ctor pass — this is what makes v3 saves safe)

At construction, for every catalog milestone with `Threshold <= state.Followers` that is not in
`ClaimedMilestoneIds`: **add the id, silently.** No cash, no `MilestoneClaimed`, no pending change.

Why this is correct for *every* save shape, not just migrated ones:
* A **v4 save mid-progress** cannot have an empty claim list at high followers (claims happen live and are
  never removed), so reconciliation is a no-op on it — idempotent.
* A **v3-migrated save** at 40K gets its two past milestones marked without a retroactive $2,750 payday and
  without two nonsense celebrations (W5).
* A **designer-added milestone below current progress** (e.g. `ms_500` added when the player is at 1,200) is
  absorbed silently — the right read for retroactive content: no free money, no confusing celebration for
  something long past. A milestone added **above** current progress fires live and normally (that is the one
  to add when demonstrating zero-code content at the gate).

### 4.4 `SimulationFacade` wiring — opt-in, exactly like Energy/Events

```csharp
public MilestoneService Milestones { get; }                 // null when built without a catalog
public event Action<MilestoneDef, long> MilestoneClaimed;
public event Action<MilestoneDef> MilestoneCelebrationPending;
```

Constructor gains a trailing optional `MilestoneCatalog milestones = null`, constructed **last** (after
`EventService` — extending the pinned construction order of `SPEC-trends.md` §8 / `SPEC-events.md` §7):

```csharp
if (milestones != null)
{
    Milestones = new MilestoneService(_state, milestones, Wallet);
    Milestones.MilestoneClaimed          += (d, c) => MilestoneClaimed?.Invoke(d, c);
    Milestones.PendingCelebrationChanged += d      => MilestoneCelebrationPending?.Invoke(d);

    // THE hook: this facade's own FollowersChanged is the single funnel for post-day
    // conversion, event effects (§3.2) and catch-up (F0.1). Subscribing here, inside the
    // ctor, makes this handler the FIRST subscriber — external subscribers attach later —
    // so a claim's CashChanged always lands before the UI's follower handler runs.
    FollowersChanged += (total, _) => Milestones.Evaluate(total);
}
```

Every pre-Stage-6 test keeps passing untouched: with `milestones == null`, `Milestones` is null and no
subscription exists (same opt-in shape as `Energy`/`Events`).

### 4.5 Offline catch-up semantics

Nothing to add and nothing to suppress. Catch-up drives the same ticks, so it drives the same
`FollowersChanged`, so it drives the same `Evaluate`. Consequences, stated for all three paths:

| Path | Behaviour |
|---|---|
| Cold boot / Continue | Catch-up runs before `SessionStarted` ⇒ `MilestoneClaimed` is unobserved, but cash **is** credited and `PendingMilestoneId` **is** persisted. `EnterGameplay` applies all claimed decor + title, then presents the card after "Welcome back" is dismissed (§7.5). |
| Pause-resume | Subscribers live. The card defers behind the "Welcome back" summary via the §7.5 precedence gate. |
| Sleep (`Speed = 2.0`) | Identical; the card surfaces after "Good morning". *You woke up to a plaque.* |
| Multiple thresholds crossed in one catch-up | All claimed, all cash credited, **one** card (the highest) — §2.1 rule 3. |

`CatchUpSummary` gains **nothing**: it diffs `SimSnapshot`s, so the bonus cash is already inside its
`CashEarned` figure for free, and the followers figure is already there. No new field, no new test churn.
The determinism invariant (`SPEC-energy.md` test 16 — catch-up ≡ online play, string-identical save JSON) is
**extended, not weakened**: §9 T15 re-asserts it including the two new save keys.

---

## 5. Presentation — see §7 (kept together with the layout constraints)

## 6. Save — **schema v4**

### 6.1 The version call, made on the rule (not on the §F0.3 promise)

The project's rule (`SPEC-save-load.md` §6, applied by `SPEC-trends.md` §6.3 and `SPEC-energy.md` §6.3):
*the version number is a **migration gate**, not a changelog — bump when a key's absence cannot be correctly
defaulted by the codec alone.*

`claimedMilestoneIds` fails that test. `[]` is **mechanically** acceptable but **semantically wrong** for any
pre-milestone save with ≥1,000 followers; correctness is only restored by the runtime reconciliation pass
(§4.3). That is precisely the `energy = -1` situation, which this project resolved with a `Require` key and a
bump. Second, weightier reason: the field records a **granted entitlement** (cash already paid). A key that
governs money must not be silently defaultable by a truncated or hand-edited file — `Require` routes that
into the loud corruption path instead.

So: **`claimedMilestoneIds` is a `Require` array; `pendingMilestoneId` is `TryGet`-with-default `""`**
(a missing pending slot genuinely means "no celebration owed"). `CurrentSchemaVersion` 3 → **4**.

### 6.2 `GameState` additions

```csharp
/// <summary>SPEC-milestones §2.1: "" == no celebration owed. At most one, highest wins.</summary>
public string PendingMilestoneId = "";

/// <summary>Claimed-forever (§2.1). Sorted ascending ordinal on write, exactly like
/// OwnedGearIds. Order in the file is irrelevant — MilestoneService reads catalog order.</summary>
public List<string> ClaimedMilestoneIds = new List<string>();
```
`GameState.SchemaVersion` default `3 → 4` (the S2.2 deviation-2 precedent, so `NewGameFactoryTests` stays green unmodified).

### 6.3 Canonical v4 state body write order

```
seed, followers, cash, energy, nextPostIndex, clockTotalTicks,
pendingEventId, lastEventTick, nextPostReachBonusPercent, pendingMilestoneId,
ownedGearIds, recentTopicIds, recentEventIds, claimedMilestoneIds, posts
```
(scalars with scalars; the new array immediately after `recentEventIds` — the same insertion discipline
trends/events used). `posts[]` entries are **unchanged**.

### 6.4 `MigrationV3ToV4` — mirrors `MigrationV2ToV3` line for line

```
root["schemaVersion"] = 4
state = root["state"]
if !state.TryGet("claimedMilestoneIds"): state["claimedMilestoneIds"] = []      // the Require key: this is the gate
if !state.TryGet("pendingMilestoneId"):  state["pendingMilestoneId"]  = ""      // belt-and-braces: migrated file == freshly-saved shape
```
Registered in `SaveMigrations.All` after `MigrationV2ToV3`. Config-free (the correct claim set needs the
catalog, which migrations never see — resolved at `MilestoneService` construction, §4.3).

**Chain verification (campaign acceptance):** `v0 → v1 → v2 → v3 → v4` all run in sequence in
`SaveService.Load`'s `while (version < CurrentSchemaVersion)` loop; §9 T18 asserts the full chain end-to-end
from the existing fabricated v0 fixture.

### 6.5 Validation additions — all soft, none corrupting

`SaveService.Load` gains a **5th trailing optional** parameter
`IReadOnlyCollection<string> knownMilestoneIds = null` (null ⇒ checks skipped; no existing call site breaks —
identical to how `knownEventIds` was added).

* **S18 (soft, repair):** duplicate id in `ClaimedMilestoneIds` → dedupe, first wins, warn `duplicate-milestone-id:{id}`. *(mirrors S10)*
* **S19 (soft, warn only):** unknown id in `ClaimedMilestoneIds` → **keep verbatim**, warn `unknown-milestone-id:{id}`. Keeping it is deliberate: a milestone temporarily removed from the catalog and later restored must not re-grant its cash. *(mirrors S9)*
* **S20 (soft, repair):** `PendingMilestoneId != ""` and unknown → clear to `""`, warn `unknown-pending-milestone-id:{id}`. *(mirrors S14)*
* **S21 (soft, repair):** `PendingMilestoneId != ""` but absent from `ClaimedMilestoneIds` → **add it to claimed**, warn `pending-milestone-not-claimed:{id}`. Invariant: *pending ⊆ claimed*. Repairing toward "claimed" (rather than clearing the pending) is the entitlement-preserving direction — it cannot cause a double payment.
* **No new hard rule.** No milestone field can produce `RecoveredFromCorruption` on its own; only the missing `claimedMilestoneIds` key can, and that is exactly the migration gate.

### 6.6 Authorized existing-test edits — **EXHAUSTIVE** (F0.13)

Any other red test is a spec bug: **report it, do not patch it.**

1. `SaveRoundTripTests.Save_ProducesExpectedJsonText` (:145) — canonical literal: `"schemaVersion": 4`, plus `"pendingMilestoneId": "",` after `"nextPostReachBonusPercent"` and `"claimedMilestoneIds": [],` after `"recentEventIds"`.
2. `SaveMigrationTests` :110 — `Assert.AreEqual(3, …SchemaVersion)` → `SaveService.CurrentSchemaVersion`.
3. `SaveMigrationTests` :169 — same.
4. `EnergyTests` :445 — same.
5. `SaveValidationTests` :203 — same.
6. `SaveValidationTests` :291 — same.

**Use `SaveService.CurrentSchemaVersion`, not the literal `4`, in all five assertion edits** — the S4 lesson,
so the next bump cannot silently desync them again. `LoadedFromVersion` assertions are unaffected
(they assert the *original* version). `SaveCorruptionTests`' `SchemaVersion = 99` future-version test stays valid.

### 6.7 Autosave trigger T5 (new)

`SaveController.OnSessionStarted`: `_facade.MilestoneClaimed += OnMilestoneClaimed;` (matching unsubscribe in
`OnDestroy`) → **`ForceSave()`**, bypassing the throttle. Rationale: a claim is money + a permanent
entitlement; it is the one non-quit event worth an unthrottled write. It can fire at most ~4 times per
playthrough. (A claim during *cold-boot* catch-up happens before `SessionStarted`, so no write occurs then —
harmless, the state is already in memory and the next autosave persists it.)

---

## 7. Presentation

### 7.1 Title in the top bar — layout decision, honestly

There is no free line (F0.12). Decision: **the title shares row 2 of `identity-stack` with the energy bar.**

`HudBar.uxml` change (one wrapper + one label):
```
identity-stack (column)
├── handle-label            "@creator"          (unchanged, --font-title 60px)
└── identity-row-2 (row, align-items:center)    ← NEW wrapper
    ├── energy-bar          (unchanged name/classes — HudBarView's Q<"energy-bar"> still resolves)
    └── title-label         "Rising Star"       ← NEW, display:None when title == ""
```
`.hud-bar__title` USS: `font-size: var(--font-stat-caption)` (40px) · `-unity-font-style: bold` ·
`color: var(--color-text-primary)` · `margin-left: var(--space-4)` (20px) ·
`white-space: nowrap; overflow: hidden; text-overflow: ellipsis; flex-shrink: 1;`
Energy bar keeps its fixed 160 px and **never shrinks** (`flex-shrink: 0`).

Deliberately **not** the accent coral: `Theme.uss`'s "one accent total" rule reserves coral for CTA + hearts.
The title earns weight from **bold + primary text color + the pop animation**, not from a second accent.

**Required companion fix (a real pre-existing hazard this stage exposes):**
`HudBarView` currently formats followers with `NumberFormatter.FormatExact`. At 1,000,000 that is 9 glyphs
≈ 414 device px, which pushes the stats block past the identity stack's budget and clips the title.
Add `NumberFormatter.FormatHudFollowers(long v) => v < 1_000_000 ? FormatExact(v) : FormatCount(v)` and use it
for the HUD follower counter only. Exact digits are preserved everywhere the Stage-1 design cared about
("1,248"), and compaction kicks in only where the bar would otherwise break ("1.0M").
*Flag F4: this narrows a Stage-1-era design choice; revert = one identifier.*

Title update timing: set **after the celebration card is dismissed** (the player's eye lands on the change),
via `Hud.SetTitle(...)`, then a `CelebrationMotion.TitlePopScale` tween on `title-label`.
On `EnterGameplay` (loaded save / silent reconciliation) it is set immediately with no pop.

### 7.2 Plaques in the room

**Placement (F0.6/F0.7/F0.8):** the wall block under the shelf, right of the ring light — free of the
character at every waypoint and free of every gear tier.

| Milestone | anchor (room px, top-left) | size |
|---|---|---|
| `ms_1k` | **(208, 266)** | 20×20 |
| `ms_10k` | **(232, 266)** | 20×20 |
| `ms_100k` | **(208, 290)** | 20×20 |
| `ms_1m` | **(232, 290)** | 20×20 |

2×2 grid, 24 px pitch, spanning x 208–252 / y 266–310. Margins: 8 px clear of `ringlight_t2`'s right edge
(200), 6 px from the room's right edge (258), 43 px above the floor line (337), below the shelf brackets (253).
Anchors are **per-milestone SO data** — moving one is one `Vector2Int`, no code.

**Paint order:** `_decorPaintOrder = 5`, built between `room-bg` and `prop-shelf_decor` — plaques are *on the
wall*, behind every physical object. `RoomDioramaView` gains `BuildMilestoneSlots(MilestoneCatalogSO)` called
at that position in the ctor, mirroring `BuildGearSlots` 1:1 (same `PickingMode.Ignore`, same
`ScaleMode.ScaleToFit`, same `RoomAnchors.ToPercent(anchor.x, anchor.y, sprite.rect.width, sprite.rect.height)`).

**API:**
```csharp
public void SetMilestoneDecor(string milestoneId, bool claimed);   // display Flex/None; no-op on unknown id
public void PlayMilestoneDecorFx(string milestoneId);              // pop + 3 sparkles
```
`PlayMilestoneDecorFx` reuses `SpawnGearSwapSparkle` verbatim (3 pooled sparkles at ±¼ rect offsets,
staggered 0/100/200 ms — zero new FX art in the room) and drives a scale pop on the slot element via
`CelebrationMotion.DecorPopScale`, ticked from the existing `RoomDioramaView.Tick`.

**Known non-issue to record:** `AmbientState.Sitting`'s canvas overlaps x ≈ 179–224 — but `Sitting` is
reachable only from a debug `ForceState` and is not a production state.

### 7.3 Character celebrate animation — **DECISION: commission it** (3 frames), with a null-safe fallback

The plan literally asks for "character celebrate animation", and the gap has been logged since PLAN-pixel-pivot
(`ScorePreview` falls back to Idle because no celebrate set exists). Reusing **Selfie** would mean *"she takes
a selfie"* at the moment she hits a million followers — the wrong read, and the one beat in the game where the
character should visibly react to the player's achievement. The sprite-artist pipeline for a 3-frame chained
animation is proven (selfie / thinking / sleeping were each one dispatch, mostly attempt-1), so the cost is
one dispatch — and it retires a logged asset gap in the campaign's final stage, which is the right place for it.

**Non-blocking:** `RoomDioramaView` treats `art.Celebrate == null` exactly like every other null anim —
`AmbientState.Celebrate` then renders Idle frames. Implementation can proceed before the art lands.

Wiring (all Presentation, **zero `AmbientStateMachine` changes** — F0.9):
* `AmbientState.Celebrate` enum value (after `Sitting`).
* `RoomDioramaView`: `_celebrateFlip`, a `CelebrateContentCx` constant (artist supplies; default 102 like Idle),
  `IsStandingState()` **must include `Celebrate`**, and an `ActivateState` case identical to `Idle`'s.
* Entering: `_ambient.ForceState(AmbientState.Celebrate)` when the card shows.
  Leaving: `_ambient.SetScreen(ScreenKind.Home)` on dismissal — verified against `ReevaluateContext`:
  `ForceState` left `_isHomeContext == false`, so the Home branch runs `EnterHomeIdle()` and normal ambient
  walking resumes cleanly.

### 7.4 Confetti

`FxSpritePool` cannot be used: hard cap 12, and it lives on the diorama layer *below* every screen (F0.10).
Confetti must fall **over** the card.

* **New `ConfettiPool`** (`Game.Presentation.Pooling`), modelled on `HeartBurstPool`/`FxSpritePool`:
  `ObjectPool<VisualElement>`, prewarm 16, hard cap 16, wrapper recycling (zero steady-state alloc).
* **Host layer:** a new `celebration-fx-layer` `VisualElement` added to the panel root **after** the milestone
  card instance and **before** the title instance; `StretchToFill` + `PickingMode.Ignore`.
* **Exact parameters:**

| Parameter | Value |
|---|---|
| Pieces | **16** |
| Spawn stagger | `delay_i = 0.35 * i / 16` s (deterministic, ascending) |
| Spawn y | `-0.05` (normalized panel height) |
| Spawn x | `0.08 + 0.84·u` (normalized), from `DeterministicRng` |
| Fall | linear, `-0.05 → 1.05` over `FallSeconds = 1.6 + 0.6·u` |
| Sway | `x + A·sin(2π·1.5·t)`, `A = 0.01 + 0.02·u` |
| Fade | last **0.4 s** of lifetime, linear opacity 1→0 |
| Rotation | **NONE** — rotating a pixel sprite breaks the pixel grid. Variety comes from 3 sprites + sway. |
| Sprite | `spriteIndex = i % 3` (deterministic colour spread) |

* **`CelebrationMotion` (pure, `System.Math` + `Game.Core.DeterministicRng` only — the `ShopMotion` precedent, F0.11):**
```csharp
public readonly struct ConfettiPiece { float XNormalized, DelaySeconds, FallSeconds, SwayAmplitude; int SpriteIndex; }
public static ConfettiPiece[] BuildConfettiPlan(int count, ulong seed);
public static float DecorPopScale(float t);   // t in [0,1] over 0.35 s
public static float TitlePopScale(float t);   // t in [0,1] over 0.30 s
```
Curves (worked values are the tests):
```
DecorPopScale(t) = t <= 0.55 ? Lerp(0.00, 1.15, EaseOutCubic(t/0.55))
                             : Lerp(1.15, 1.00, EaseOutCubic((t-0.55)/0.45))
TitlePopScale(t) = t <= 0.50 ? Lerp(1.00, 1.15, EaseOutCubic(t/0.50))
                             : Lerp(1.15, 1.00, EaseOutCubic((t-0.50)/0.50))
EaseOutCubic(x) = (x-1)^3 + 1     // the project's existing Easing.EaseOutCubic
```
| t | `DecorPopScale` | t | `TitlePopScale` |
|---|---|---|---|
| 0.000 | **0.00000** | 0.00 | **1.00000** |
| 0.275 | **1.00625** | 0.25 | **1.13125** |
| 0.550 | **1.15000** | 0.50 | **1.15000** |
| 0.775 | **1.01875** | 0.75 | **1.01875** |
| 1.000 | **1.00000** | 1.00 | **1.00000** |
*(`EaseOutCubic(0.5) = 0.875` drives both mid-values.)*

### 7.5 The celebration sequence and overlay precedence

**New `MilestoneCardView`** + `MilestoneCard.uxml`/`.uss`, built on the `EventCardView` shell pattern
(overlay → scrim → `.sheet` card). ⚠️ **This is the FOURTH element named `scrim` in the project** (TopicSelect,
Shop, EventCard) — the recurring automation bug class from S2.4b/S5.3b. Name it **`milestone-scrim`** and scope
**every** `Q<>` to the card root.

Card content (top → bottom):
```
kicker      "MILESTONE"                       (chip-muted, 40px, secondary)
icon        _cardIcon ?? _decorSprite          (60×60 device, centred)
headline    "1,000 FOLLOWERS"                 (--font-stat-lg 100px, bold)
title row   "New title: Rising Star"          (60px)
flavor      "A thousand people chose…"        (40px, secondary, hidden when empty)
cash row    "$ +250"                          (AnimatedCounter, formatter "$ +" + FormatCount — SummaryCardView's exact style; row hidden when CashBonus == 0)
decor row   "New wall decor unlocked"         (40px; hidden when _decorSprite == null)
button      "Nice!"                           (btn-primary, .btn-hit)
```
**Dismissal is an explicit tap** (button or scrim) — **not** auto-dismissed. This deliberately differs from
`EventCardView`'s 1.4 s auto-dismiss: this is the biggest moment in the game and must not be blinked past.

Timeline:

| t (s) | Beat |
|---|---|
| 0.00 | `MilestoneCardView.Show(vm)` → card scale 0.92→1.00 + opacity 0→1 over **0.28 s** `EaseOutCubic` (`SummaryCardView.ApplySlide` verbatim); `_ambient.ForceState(Celebrate)`; confetti plan starts |
| 0.00–0.35 | 16 confetti pieces spawn on the stagger above |
| 0.15 | `PlayMilestoneDecorFx(id)`: plaque `DecorPopScale` over **0.35 s** + 3 pooled sparkles at 0/100/200 ms |
| 0.28 | cash `AnimatedCounter` counts 0→bonus over **0.4 s** |
| ~2.2 | last confetti fades out; card waits for the tap |
| tap | card hides → `Milestones.ClearPending()` → `Hud.SetTitle(...)` + `TitlePopScale` over **0.30 s** → `_ambient.SetScreen(ScreenKind.Home)` → `TryPresentPendingOverlay()` (so an event queued behind it appears next) |

**Precedence gate — one method replaces `TryPresentPendingEvent`:**
```csharp
public void TryPresentPendingOverlay()
{
    if (MilestoneCardView.IsShowing || EventCardView.IsShowing || SummaryView.IsShowing) return;
    if (!(Machine.Current is HomeFlowState)) return;
    if (Facade?.Milestones?.Pending is MilestoneDef m) { MilestoneCardView.Show(BuildMilestoneVm(m)); return; }
    if (Facade?.Events?.Pending is EventDef e)          { EventCardView.Show(BuildEventCardViewModel(e)); }
}
```
Order: **summary card (context) → milestone card (the payoff) → event card**. Call sites: the three existing
`TryPresentPendingEvent` sites (`HomeFlowState.Enter`, the `EventRaised` subscription, `OnSummaryDismissed`)
plus **two new ones**: `OnMilestoneCardDismissed` and `OnEventCardDismissed` (whose existing comment already
names itself "a hook point for future chaining" — this is that future). Idempotent, so all five may fire.

### 7.6 `UIRootController` / `GameBootstrap` / VM wiring

* `GameBootstrap`: `[SerializeField] MilestoneCatalogSO _milestoneCatalog` → `_milestoneCatalogCore`,
  `_knownMilestoneIds`, passed to `SaveService.Load(...)` and to the facade ctor in **both** `ContinueGame`
  **and** `StartNewGame`. ⚠️ **This exact omission has now bitten twice** (S3.2b `TrendConfig`,
  `SPEC-events.md` §12 step 9) — treat it as a checklist item, not a detail.
* `UIRootController.BindFacadeEvents`: `MilestoneClaimed` → `_diorama.SetMilestoneDecor(def.Id, true)` +
  `PlayMilestoneDecorFx(def.Id)`; `MilestoneCelebrationPending` → `TryPresentPendingOverlay()`.
* `UIRootController.EnterGameplay`: for each catalog milestone `SetMilestoneDecor(id, Facade.Milestones?.IsClaimed(id) ?? false)`
  (mirrors the `SetGearTier` loop already there); `Hud.SetTitle(Facade.Milestones?.CurrentTitle ?? "")`;
  then `TryPresentPendingOverlay()` after the cold-boot summary path.
* `HudViewModel`: `public string Title { get; private set; } = ""`, `SetTitle(string)`, `event Action<string> TitleChanged`.
* `ResolveMilestoneVisuals(string id) → (Sprite decor, Sprite cardIcon)` — mirrors `ResolveEventVisuals` exactly.
* Editor gate hooks (DebugForce* precedent): `DebugForceMilestonePending(string id)`,
  `DebugForceMilestoneEvaluate(int followers)`, `DebugSetFollowers(int)` for the 1,000,000-follower HUD check.

---

## 8. Asset requests (sprite-artist)

Conventions: pixel addendum v0.3 · kit palette · alpha strictly {0,255} (machine-verified) · text-free ·
1 image px = 1 room px (258-grid) · references = `pixel_char_master.png` + `spr_room_bg.png` + a current
game screenshot.

**A. Milestone plaques — 4 sprites, `Assets/_Game/Art/Pixel/Props/`**

| File | id | Look |
|---|---|---|
| `spr_decor_plaque_1k.png` | `decor_plaque_1k` | wood-framed plaque, **bronze** disc, play-triangle |
| `spr_decor_plaque_10k.png` | `decor_plaque_10k` | same frame, **silver** disc |
| `spr_decor_plaque_100k.png` | `decor_plaque_100k` | same frame, **gold/mustard** disc |
| `spr_decor_plaque_1m.png` | `decor_plaque_1m` | gold disc + small **coral ribbon** below the frame |

* **20×20 px each**, identical frame silhouette (one base + 3 recolours — cheap chained edit or hand-pixelled).
* **No numerals, no text** — the four must be distinguishable at 1× in a 2×2 grid by material/ribbon alone.
* They will be viewed as a 2×2 block on a sage `#959785` wall at 5× — check contrast against that wall
  specifically, not against white.

**B. Confetti — 3 sprites, `Assets/_Game/Art/Pixel/Fx/`**
`spr_fx_confetti_01/02/03.png`, **4×6 px** each, one flat kit colour per file
(coral `#D9576B`, mustard, cream `#F5E8D4`), simple rectangle/parallelogram, 1 px darker bottom edge.
No rotation frames — motion is handled in code (rotation would break the pixel grid).

**C. Celebrate animation — 3 frames, `Assets/_Game/Art/Pixel/Character/`**
`spr_char_celebrate_01/02/03.png`, **204×204** canvas, chained edit from the idle master.
Arms-up cheer with a small hop: F1 arms rising, F2 hop peak (both arms up, body lifted 3–4 px — the hop is
**baked into the frame**, the element anchor never moves), F3 landing/settle.
Feet row at canvas y 197 on F1/F3 (idle parity); head size identical to idle (density invariant).
Suggested durations `{0.18, 0.16, 0.22}` s, `LoopMode.Loop`. Deliver the content-centre-x measurement for
`CelebrateContentCx`. Same de-speckle / chirality / identity checks as every prior animation.

---

## 9. Test cases (Game.Tests, EditMode) — 25

Shared fixture `MilestoneTestCatalog`: the four §1 milestones (1,000/$250 · 10,000/$2,500 · 100,000/$25,000 ·
1,000,000/$250,000). Wallet starts at **$60** unless stated.

| # | Name | Expected |
|---|---|---|
| 1 | `Evaluate_BelowThreshold_ClaimsNothing` | `Evaluate(999)` → 0; claims `[]`; cash **60**; `Pending == null` |
| 2 | `Evaluate_ExactThreshold_ClaimsAndCredits` | W1: → 1; `["ms_1k"]`; cash **310**; pending `ms_1k`; `MilestoneClaimed` once with `(ms_1k, 250)` |
| 3 | `Evaluate_Repeated_IsIdempotent` | W2: → 1,0,0; cash **310**; 1 event total |
| 4 | `Evaluate_MultiCross_ClaimsAllCreditsAll_PendingIsHighest` | W3: → 3; `["ms_1k","ms_10k","ms_100k"]`; cash **27,810**; 3 events ascending; pending **`ms_100k`** |
| 5 | `Evaluate_FollowersDrop_DoesNotUnclaimOrRefire` | W4: cash stays **310**; title stays `"Rising Star"`; re-cross → 0 claims |
| 6 | `Ctor_Reconciles_SilentlyBackClaims` | W5: `["ms_1k","ms_10k"]`; cash **5,000** unchanged; pending null; 0 events |
| 7 | `Ctor_Reconciliation_IsIdempotentOnV4Save` | claimed `["ms_1k"]`, followers 1,200 → after ctor still exactly `["ms_1k"]`, cash unchanged |
| 8 | `CurrentTitle_IsHighestClaimed` | `[]` → `""`; `["ms_1k"]` → `"Rising Star"`; `["ms_1k","ms_10k"]` → `"Trend Setter"` |
| 9 | `Pending_UnknownId_ReturnsNullWithoutThrowing` | `PendingMilestoneId="ms_ghost"` → `Pending == null`, `HasPending == true`; `ClearPending()` → `""` |
| 10 | `ClearPending_LeavesClaimsAndCashIntact` | after T2: `HasPending == false`; claims 1; cash **310** |
| 11 | `Catalog_SortsAscending_AndRejectsDuplicateIds` | defs given as 10k,1k,100k → `All` ascending; duplicate id → `ArgumentException` |
| 12 | `Facade_EventFollowerDelta_TriggersClaim` | followers 995, pending event with `FollowersDelta +10` → `Resolve(0)` → followers **1,005**, claims `["ms_1k"]`, cash **+250**, `MilestoneClaimed` once *(the §3.2 event path)* |
| 13 | `Facade_PostDayConversion_TriggersClaim` | seeded state at 999 followers with an in-flight post; advance ticks until one follower converts → cash includes **exactly one** +250, claims `["ms_1k"]` *(the conversion path)* |
| 14 | `Facade_NoMilestoneCatalog_IsFullyInert` | facade built without a catalog → `Milestones == null`; publishing/advancing 64 ticks throws nothing, cash matches the pre-Stage-6 expectation |
| 15 | `CatchUp_CrossesThreshold_ClaimsAndSetsPending` | state at 990 followers + in-flight post, `CatchUp` for 16 ticks → claims contains `ms_1k`, `PendingMilestoneId == "ms_1k"`, cash delta includes 250 |
| 16 | `CatchUp_MultiThreshold_AllClaimedOneCard` | designer-style catalog `1000/1050/1100` (bonus 10/20/30), start 999, catch-up past 1,100 → 3 claims, cash **+60**, pending == the 1,100 id |
| 17 | `CatchUp_IsStringIdenticalToOnlinePlay_IncludingMilestones` | 32 ticks online vs `CatchUp(32 ticks)` from the same seed → `JsonWriter.Write(SaveCodec.Write(...))` **identical**, incl. `claimedMilestoneIds` + `pendingMilestoneId` *(extends SPEC-energy test 16 to v4)* |
| 18 | `Save_ProducesExpectedJsonText_V4` | canonical literal per §6.3/§6.6 item 1 (`"schemaVersion": 4`) |
| 19 | `Load_MigratesV3ToV4` | v3 literal → `Loaded`; `LoadedFromVersion == 3`; `SchemaVersion == CurrentSchemaVersion`; claims `[]`; pending `""` |
| 20 | `Load_MigratesV0ToV4_FullChain` | existing v0 fixture → `Loaded`; `LoadedFromVersion == 0`; `SchemaVersion == CurrentSchemaVersion`; `Energy == -1`; `Cash == 0`; `OwnedGearIds` empty; `ClaimedMilestoneIds` empty *(campaign acceptance)* |
| 21 | `Load_MissingClaimedMilestoneIdsAtV4_IsCorruption` | a hand-built `"schemaVersion": 4` payload lacking the key → `RecoveredFromCorruption`, `.bak` written *(proves the Require gate)* |
| 22 | `Load_DuplicateClaimedMilestoneId_DedupesAndWarns` | `["ms_1k","ms_1k"]` → 1 entry; warning `duplicate-milestone-id:ms_1k` |
| 23 | `Load_UnknownClaimedMilestoneId_KeptAndWarns` | `["ms_ghost"]`, known `["ms_1k"]` → kept verbatim; warning `unknown-milestone-id:ms_ghost` |
| 24 | `Load_PendingRepairs` | (a) unknown pending → cleared + `unknown-pending-milestone-id:` ; (b) pending `ms_1k` with claims `[]` → claims become `["ms_1k"]` + `pending-milestone-not-claimed:ms_1k` |
| 25 | `ZeroCode_NewMilestoneFromCatalogAlone` | catalog + `ms_test_500` (500 / "Tester" / $5), state at 400 → `Evaluate(500)` → 1 claim, cash **+5**, `CurrentTitle == "Tester"`, pending `ms_test_500` — **no production code referenced by id** |
| 26 | `CelebrationMotion_Curves` | `DecorPopScale`/`TitlePopScale` at the five t-values in §7.4's table (tolerance 1e-4) |
| 27 | `CelebrationMotion_ConfettiPlan_IsDeterministicAndBounded` | `BuildConfettiPlan(16, 42)` → 16 pieces; `delay[0]==0f`, `delay[8]==0.175f`, `delay[15]==0.328125f`; all `X ∈ [0.08, 0.92]`; `SpriteIndex == i % 3`; same seed ⇒ element-wise identical; seed 43 ⇒ different `X` array |
| 28 | `NumberFormatter_HudFollowers` | `1248 → "1,248"` · `999_999 → "999,999"` · `1_000_000 → "1.0M"` · `12_400_000 → "12.4M"` |

*(28 listed; the brief's floor is 15. Tests 1–11, 25–28 are pure and fast; 12–17 use `SimulationFacade`;
18–24 use `InMemorySaveFileStore`.)*

---

## 10. Implementation order (each step leaves the project compiling and green)

1. **Core types.** `MilestoneDef`, `MilestoneCatalog` (sort + duplicate check). Tests 11. *No wiring yet.*
2. **Save v4.** `GameState` fields, `SaveCodec` write/read (`claimedMilestoneIds` = `Require`,
   `pendingMilestoneId` = `TryGet`), `MigrationV3ToV4`, `SaveMigrations.All`, `CurrentSchemaVersion 3→4`,
   `GameState.SchemaVersion` default `3→4`, S18–S21 validation, `Load`'s 5th optional param, **the six
   §6.6 edits and nothing else**. Tests 18–24. *Green here, before any behaviour exists.*
3. **`MilestoneService`** + facade opt-in wiring (§4.4). Tests 1–10, 12–17, 25.
4. **Data layer.** `MilestoneSO`, `MilestoneCatalogSO`, the 4 assets + catalog asset, `GameBootstrap`
   serialized field + core mapping + `knownMilestoneIds` + **both** `ContinueGame` and `StartNewGame`.
5. **`CelebrationMotion`** (pure) + `NumberFormatter.FormatHudFollowers`. Tests 26–28.
6. **Art import.** 4 plaques + 3 confetti + 3 celebrate frames (Point/uncompressed/no-mips, existing pixel
   import path); `RoomArtLibrarySO._celebrate` + `Anim_Celebrate.asset`.
7. **Diorama.** `BuildMilestoneSlots` / `SetMilestoneDecor` / `PlayMilestoneDecorFx` + pop tween;
   `AmbientState.Celebrate` + flipbook + `IsStandingState` + `CelebrateContentCx`.
8. **HUD.** `HudViewModel.Title`, `HudBar.uxml` row-2 wrapper + `title-label`, `HudBar.uss`, `HudBarView`
   bind + `TitlePopScale`, follower formatter swap.
9. **Card + confetti + wiring.** `MilestoneCard.uxml/.uss`, `MilestoneCardView` (scoped `milestone-scrim`
   queries!), `ConfettiPool` + `celebration-fx-layer`, `TryPresentPendingOverlay` replacing
   `TryPresentPendingEvent` at all five call sites, `SaveController` T5.
10. **Evidence.** Test XML; real synthetic clicks (Down+Up only — the S5.3b rule); the gate captures in §11.

---

## 11. Gate evidence checklist (Stage 6: *"hit 1K in a test save → full celebration fires, plaque on wall, title in bar; tests green"*)

1. Test-runner XML: **332 + new**, 0 failures, orchestrator-verified independently.
2. Console clean after every Play session (widen the filter past Error — the S2.4b tooling note).
3. A test save at 999 followers → one real follower conversion → screenshot of the **card mid-confetti**,
   the **plaque on the wall**, and the **title in the top bar** (three separate captures is fine).
4. Save → quit → Continue → plaque + title still present; `claimedMilestoneIds` visible in `savegame.json`.
5. Catch-up crossing: kill the app mid-curve below 1K, resume past it → "Welcome back" **then** the milestone
   card, in that order.
6. **Top-bar clip check:** `DebugSetFollowers(1_000_000)` with the longest title → capture, confirm no clipping.
7. Room capture with all four plaques claimed **and the character at each of the three waypoints** — confirm
   zero occlusion (if any plaque is covered, shift its anchor: it is one `Vector2Int` of SO data).
8. Zero-code proof: add `ms_test_500.asset`, drag into the catalog, no recompile of production code, it fires.

---

## 12. Flags and accepted costs

* **F1 (approval needed).** The four titles and flavor lines in §1 are architect drafts. Human approves at
  the gate; each is one string on one asset.
* **F2 (accepted).** Multi-claim in a single evaluation shows the **highest** milestone's cash on the card
  while the HUD tweens the true total. Only reachable with designer-added adjacent thresholds. Fixing it
  properly would need a persisted per-celebration cash field; not worth it.
* **F3 (accepted, matches S2 F1).** Bonuses at 10K+ land in a sink-less economy (the whole $3,300 gear catalog
  is bought by ≈3.5K followers). They read as trophies, not purchasing decisions, until a future plan adds a
  sink (staff, room upgrades, second platform). The **$250 at 1K is the one that genuinely buys something**,
  and that is the milestone this stage's gate actually tests.
* **F4 (cheap to revert).** HUD followers compact at ≥1,000,000 (`FormatHudFollowers`), narrowing the
  Stage-1-era `FormatExact` choice. Without it the title clips exactly when milestones matter.
* **F5 (recorded).** Plaques are 2×2 in the lower-right wall block because that is the **only** wall area
  visible on every aspect ratio (F0.6) and free of the character at every waypoint (F0.7). A "row of four"
  above the bed was rejected: the character stands in front of it 2 waypoints out of 3.
* **F6 (recorded).** The celebrate animation is a new asset commission, not a reuse — justified in §7.3.
  Implementation is null-safe, so a late delivery does not block the phase.

## 13. Out of scope (explicitly deferred)

* **The second social platform** — the plan's own deferral (Stage 6 item 3). Record in STATUS.md as *the next
  horizon after this campaign*, sized as its own plan.
* Milestone/achievement **list screen** (a "trophies" tab). The plaques and the title are the surface.
* Non-follower milestones (cash earned, posts published, gear completion) — the schema is deliberately
  follower-only; adding another axis means a second service, not a field.
* Player-chosen / equippable titles; sharing; notifications; sound (campaign-wide out of scope).
* Retro-celebrating milestones on a migrated save — deliberately silent (§4.3).

## 14. Skills applied — and what was rejected

* **`scriptableobject-architecture`** — applied: `[SerializeField] private` + public getters, `[Min]`
  validation attributes, hierarchical `[CreateAssetMenu]` paths, SOs as pure data containers with zero
  execution logic, `OnValidate` guards, catalog-as-the-only-registry. **Rejected:** `GameEventSO` channels and
  `GameEventListener` — this project has no event bus and deliberately uses plain C# events on
  `SimulationFacade` (a decision logged at Stage 0 and re-affirmed at Stages 3–5); introducing SO event
  channels for one feature would fork the pattern. **Rejected:** `RuntimeSetSO` — nothing here tracks live objects.
* **`juice-game-feel`** — applied: layered feedback (confetti + card pop + plaque pop + sparkles + counter +
  title pop), effects scaled to importance (this is the loudest moment in the game and the only overlay that
  refuses to auto-dismiss), short beats (0.28–0.35 s pops), ease-out curves everywhere, never blocking input
  (the scrim always dismisses). **Rejected:** DOTween (not in the project — the codebase tweens per-frame off
  `Easing`, as `HudBarView`/`SummaryCardView` already do); **rejected:** hitstop / `Time.timeScale` tricks
  (`GameClock.Speed` is load-bearing for the energy invariant — touching timescale near the sim is exactly the
  class of thing `SPEC-energy.md` F6 warns about); **rejected:** `DOShakePosition` screen shake (wrong emotion
  — shake reads as impact/damage, not delight).
* **`tech-tree-research`** — consulted, mostly rejected on purpose. **Taken:** node data lives in the SO
  (thresholds, visuals, rewards), **runtime state lives in the manager/save** (`ClaimedMilestoneIds`), saves
  use **string ids not object references**, and structure is **validated at author time**
  (`MilestoneCatalogSO.OnValidate`: unique ids + ascending thresholds — the analogue of the skill's
  "editor tools must reject cycles"), plus an `OnTechUnlocked`-shaped event (`MilestoneClaimed`).
  **Rejected, honestly:** the whole DAG apparatus — `List<TechNode> Prerequisites`, recursive
  `IsResearchable`, `CanResearch`, cycle detection, research costs. Milestones are a **strictly ordered linear
  chain keyed by one monotonic number**; the prerequisite *is* the threshold. A prerequisites list would be
  redundant data that can contradict the thresholds, and a recursive parent walk would be a slower way to ask
  `followers >= threshold`. The only DAG-flavoured idea worth keeping is the sorted-catalog invariant, which
  §4.1 enforces by sorting rather than by graph validation.
