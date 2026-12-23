# SPEC-character-roster.md — Six characters, three platforms, one save (PLAN-platforms-roster-store, Stage 1 item 2)

**Status:** ready for implementer. **Owns:** `CharacterSO`/`CharacterSpriteSetSO`/`CharacterCatalogSO`, the entitlement model, the character-select flow, the data-driven sprite/portrait swap, and the **v6 → v7 save migration** (both `platformId` and `characterId`). **Does not own:** platform archetype data (SPEC-platform-archetypes.md), the Store (Stage 3), IAP (Stage 5), character art (Stages 2–3). **Depends on:** SPEC-platform-archetypes (Spec A — build it first), SPEC-save-load (`Require`/`TryGet` house rule §6.1), SPEC-economy-migration (migration house style), SPEC-content-identity (the username flow this screen precedes), SPEC-pixel-pivot-phase4 (`Flipbook`/`AmbientStateMachine`/`CharacterAnimSO`).

*(Architect-authored 2026-08-26. Orchestrator rulings R1–R6 applied. **R6 accepted without objection — see §12.** One orchestrator editorial correction in §5.2.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| One character exists: 6 `CharacterAnimSO` assets (`Anim_Idle/Walk/Selfie/Thinking/Sleeping/Celebrate`) + a sitting `Sprite`, all held on **`RoomArtLibrarySO`**, not on a character asset | `Data/RoomArtLibrarySO.cs:36-69`, `Data/Art/Anim_*.asset` |
| `RoomDioramaView` reads them as `_art.Idle` … `_art.Celebrate` / `_art.CharSitting` at **23 sites** (lines 207–226, 418–443, 676–720) | `Presentation/Room/RoomDioramaView.cs` |
| `Flipbook` is built from `anim.FrameDurationsSeconds / LoopMode / LoopDelayMs` — it never knows which character it is animating | `Presentation/Character/Flipbook.cs:38-48`, `RoomDioramaView.cs:849-852` |
| `AmbientStateMachine` is screen-driven and character-agnostic | `Presentation/Character/AmbientStateMachine.cs:129-167` |
| HUD portrait is a **USS-hardcoded** background image on an unnamed child of `#avatar-icon`: 48×48 UI px, in the banner's baked 20×20-native socket at 3× | `UI/HudBar.uxml:7-9`, `UI/HudBar.uss:19-25`, `UI/Theme.uss:187-209` |
| New-game flow today: Title → `UsernameFlowState` → `UIRootController.CompleteFirstRun(username)` → `GameBootstrap.StartNewGame(username)` | `Flow/UsernameFlowState.cs`, `GameBootstrap.cs:258-277` |
| `NewGameFactory` grows by **appended overloads**, never by editing existing ones | `Presentation/NewGameFactory.cs:12-61` |
| `ScreenKind` grows by **appending members only** | `Views/ScreenKind.cs:10-44` |
| Save chain is v0→v6, six migrations, looked up by `FromVersion`; a gap fails loudly. `CurrentSchemaVersion = 6` | `Saves/SaveMigrations.cs`, `Saves/SaveService.cs:16,127-150` |
| Migrations are **config-free** node-tree transforms; key order in a migrated tree is irrelevant (`ReadState` binds by key) | `MigrationV5ToV6.cs`, SPEC-economy-migration §3 |
| House rule §6.1: `Require` is only for entitlement/money-class keys; everything cosmetic is `TryGet` with a default | `SaveCodec.cs:220-236, 321-329` |
| Unknown-id house rule: keep verbatim, warn, stay inert (S9 gear, S19 hustles, mastery topics) | `SaveService.cs:305-315, 468-494, 527-538` |
| `SaveService.Load` takes optional `known*Ids` collections; a null one skips its rule | `SaveService.cs:64` |
| Soft-rule labels S1–S27 are already taken across specs | `SaveService.cs` |

## 1. Goal

You start a new game and choose who you are from six people, each standing under a platform badge. Three of them are free — one per platform — so every archetype in the game is playable without spending a cent. The other three are cosmetic alternates you can buy, and buying one changes the person you look at all day and nothing else whatsoever. You pick, you name yourself, you play. Your existing save opens exactly as it was, now belonging to the girl who was always there.

## 2. `CharacterSO` (Game.Data) — data model and the R4 no-power proof

`[CreateAssetMenu(menuName = "Influence/Character", fileName = "Character")]`

| # | Field | Type | Purpose |
|---|---|---|---|
| 1 | `_id` | string | Frozen, neutral: `char_photo_1`, `char_photo_2`, `char_video_1`, `char_video_2`, `char_live_1`, `char_live_2`. `char_photo_1` is the canonical existing girl. Save key + IAP product-id stem. **No name is baked in** (R1). |
| 2 | `_displayName` | string | Card + HUD tooltip. Authored. |
| 3 | `_platform` | `PlatformSO` reference | Which platform this character plays. **A reference, not a copy** — see §2.2. |
| 4 | `_personalityBlurb` | string, TextArea | One or two lines on the select card. |
| 5 | `_spriteSet` | `CharacterSpriteSetSO` reference, **may be null** | The whole animation set (§5). Null ⇒ the canonical set, so Stage 4 can ship before Stage 3's art lands. |
| 6 | `_portrait` | `Sprite`, may be null | 48×48 px, circle + rim baked in (matching `spr_avatar_neutral.png`). HUD + select card. Null ⇒ `spr_avatar_neutral`. |
| 7 | `_selectCardArt` | `Sprite`, may be null | Full-body card render. Null ⇒ `_spriteSet.Idle.Frames[0]`. |
| 8 | `_accentColor` | `Color` | Card border/glow. |
| 9 | `_priceTier` | `CharacterPriceTier` enum | `Free` / `Tier1` / `Tier2`. **`Free` is a first-class state** (R6.1). |
| 10 | `_storeProductId` | string | **Empty iff `_priceTier == Free`** (validated, §2.3). |

```csharp
namespace Game.Data {
  public enum CharacterPriceTier { Free = 0, Tier1 = 1, Tier2 = 2 }
}
```

### 2.1 R4 / R6 no-power proof — structural, not commentary

1. **`CharacterSO` declares zero numeric serialized fields.** Every field above is `string`, `Sprite`, `Color`, an enum, or an SO reference. There is no int, float, double or long, and therefore **no shape in which a designer could express a stat**. (This is exactly the technique SPEC-economy-costs used to make "budget tiers can't grant Freshness": remove the field, not add a comment.)
2. **`CharacterSO` has no `ToCore()`.** `Game.Core` contains **no `CharacterDef` and no `CharacterCatalog`**. Core's total knowledge of characters is one string, `GameState.CharacterId`, whose only readers are `SaveCodec.WriteState` and `SaveCodec.ReadState`.
3. **The only sim-relevant thing a character carries is `_platform`, and it is a shared reference.** `char_photo_1` and `char_photo_2` point at the *same* `Platform_Photo.asset` — proven by reference equality in test 3, not by convention.
4. Pinned by tests 1 (reflection: no numeric field), 2 (`CharacterId` never influences a publish), 3 (paid sibling shares the platform asset), 4 (every platform has ≥1 free character).

### 2.2 Roster (3 platforms × 2 characters; **not** a 1:1 mapping in either direction)

| id | platform | price tier | product id | notes |
|---|---|---|---|---|
| `char_photo_1` | `platform_photo` | **Free** | *(none)* | The canonical existing girl. Migration target (R3). |
| `char_photo_2` | `platform_photo` | Tier1 | `iap.char_photo_2` | |
| `char_video_1` | `platform_video` | **Free** | *(none)* | **R6: video is playable for $0.** |
| `char_video_2` | `platform_video` | Tier1 | `iap.char_video_2` | |
| `char_live_1` | `platform_live` | **Free** | *(none)* | **R6: live is playable for $0.** |
| `char_live_2` | `platform_live` | Tier2 | `iap.char_live_2` | |

`CharacterCatalogSO`: `List<CharacterSO> _characters`; `IReadOnlyList<CharacterSO> Characters`; `List<string> AllCharacterIds()`; `bool TryGet(string id, out CharacterSO c)`; `CharacterSO FreeCharacterFor(PlatformSO platform)`.

### 2.3 `OnValidate`

**`CharacterSO`:** `_id` non-empty and matches `^char_[a-z]+_[0-9]+$`; `_platform` non-null; `_priceTier == Free` ⇔ `string.IsNullOrEmpty(_storeProductId)` (error either way — a free character with a product id, or a paid one without, is a monetization bug).
**`CharacterCatalogSO`:** duplicate `_id` → error; duplicate `_storeProductId` → error; **for every distinct `_platform` in the list, at least one entry has `_priceTier == Free`** → error otherwise. That last rule is R6 enforced at authoring time.

## 3. Price tiers and the unlock-state model

### 3.1 Price tiers — shape only

`Free` / `Tier1` / `Tier2`. **No dollar amounts are specified here, and none should be invented.** Actual price points and App Store product identifiers are a **Stage 5 item and a human decision**; the `_storeProductId` strings in §2.2 are placeholder stems following the plan's own `char_<id>` convention and must be re-confirmed against the App Store Connect records the human creates. Two paid tiers exist so the roster can eventually price a "premium" character differently; if the human wants one price for all, `Tier2` simply goes unused. **Proposed, flagged, not approved** (F-B1).

### 3.2 Where "owned" lives — and why it is not in the save

Three states, resolved by a pure Core function:

```csharp
namespace Game.Core.Store {
  public enum CharacterAvailability { Free = 0, Owned = 1, Locked = 2 }

  public interface IEntitlementStore {                 // synchronous, offline-safe, no network
      bool IsOwned(string productId);
      void Grant(string productId);                    // only the purchase/restore layer calls this
      IReadOnlyCollection<string> All { get; }
  }
  public sealed class InMemoryEntitlementStore : IEntitlementStore { }   // tests + editor

  public static class EntitlementRules {
      // isFreeTier == true  -> Free, WITHOUT touching store (R6.2)
      // store == null or !IsOwned(productId) -> Locked
      public static CharacterAvailability Resolve(bool isFreeTier, string productId, IEntitlementStore store);
  }
}
```

Presentation supplies `PlayerPrefsEntitlementStore : IEntitlementStore` (key `entitlements.v1`, `;`-joined product ids).

**The argument, because this is a genuine decision.** Entitlements must **not** live in `GameState`:

- The player paid real money. A save wipe, a corruption recovery (`SaveService` moves a bad file to backup and starts fresh), a "delete save" button, or — in the multi-slot future (§8) — a second slot must never revoke a purchase. `GameState` is exactly the thing this game is willing to throw away on corruption; entitlements are exactly the thing it must never throw away.
- v1 is single-save (R5). Putting a purchase in the one save file means "purchase" and "current playthrough" are the same lifetime, which is wrong on its face and becomes a support incident the first time a save goes bad.
- The store platform already owns the truth. Apple's receipt is authoritative; Restore Purchases exists precisely because the local record is disposable. A device-level cache that can be rebuilt from a receipt is the correct shape; a save-file record that cannot is not.

**`PlayerPrefs` is a cache, not the truth.** It is trivially editable on a rooted device. That is acceptable for v1 because nothing in the game *checks* it except which sprite renders, and Stage 5 makes the receipt the authority (`Restore Purchases` re-queries and rewrites the cache). Flagged **F-B2**.

**Offline behaviour (R6.2), stated as rules the implementer must not soften:**
- A `Free` character is resolved **without a single call to `IEntitlementStore`** — `EntitlementRules.Resolve` returns `Free` before touching `store`. A free character can never be gated behind a network call, a store initialisation, or a null store.
- An `Owned` character resolves from the local cache, synchronously, offline. Losing connectivity never re-locks a character you own.
- Only *initiating a new purchase* requires the store to be reachable. When it isn't, the locked-card sheet shows its CTA disabled with an offline message; the rest of the select screen is fully usable.
- `store == null` (e.g. an EditMode test, or an IAP layer that failed to initialise) ⇒ paid characters read `Locked`, free ones read `Free`, and the game is fully playable on all three platforms. **This is the failure mode R6 was written to guarantee.**

## 4. Monetization audit (R6.3) — the two sets are disjoint

**Everything real money can buy, exhaustively:** three non-consumable IAPs, `iap.char_photo_2`, `iap.char_video_2`, `iap.char_live_2`. Each grants exactly one thing: the ability to select that `CharacterSO` at new game. That selection supplies `_displayName`, `_personalityBlurb`, `_spriteSet`, `_portrait`, `_selectCardArt`, `_accentColor`, and a `_platform` reference **identical to its free sibling's**.

**Everything that affects the simulation, exhaustively, and where it comes from:**

| Simulation input | Authoritative source | Purchasable with real money? |
|---|---|---|
| 14-day audience curve | `PlatformSO._curveWeightsPerMille` | **No** — same asset as the free sibling (test 3) |
| Format roster | `PlatformSO._formatIds` | **No** — same asset |
| Format weights / bias / cost / stage ticks | `FormatSO` | **No** — `CharacterSO` has no format field |
| Trend pool, rotation, on-trend multiplier | `PlatformSO` trend fields | **No** — same asset |
| Gear existence and effects | `GearCatalogSO` + in-game cash via `GearService` | **No** |
| Effort budget, category caps | `CreationConfig` + gear + mastery + budget tier | **No** |
| Topic mastery XP, tiers, hype, churn | `MasteryConfig` + play | **No** |
| Starting cash / starting followers | `EconomyConfig`, `CreatorProfileSO` | **No** |
| RNG seed and all four streams | `GameState.Seed` + `postIndex` | **No** |
| Burnout, day cycle, bills, hustles | `DayCycleConfig`, `BillConfig`, `HustleCatalog` | **No** |
| Score sums, like totals, follower conversion, cash rate | `Core` formulas | **No** |

Every row is No, and each No has a structural reason, not a policy reason: **`Game.Core` cannot read a character at all** (§2.1 point 2). Platform access sits entirely on the free side of the line because every platform has a free character, enforced by `CharacterCatalogSO.OnValidate` and pinned by test 4.

## 5. Character → sprite/animator swap (data-driven, no per-character branch)

### 5.1 New asset type

```csharp
[CreateAssetMenu(menuName = "Influence/Character Sprite Set", fileName = "CharacterSpriteSet")]
public sealed class CharacterSpriteSetSO : ScriptableObject {
    [SerializeField] private CharacterAnimSO _idle, _walk, _selfie, _thinking, _sleeping, _celebrate;
    [SerializeField] private Sprite _sitting;
    // public getters, same shape as RoomArtLibrarySO's character block
}
```
This is deliberately the **same seven slots** `RoomArtLibrarySO` already exposes, so the swap is a source substitution and not a redesign. `_celebrate` may be null (the shipped `SPEC-milestones §7.3` fallback to Idle survives).

### 5.2 The exact files that change

> ⚠️ **ORCHESTRATOR EDITORIAL CORRECTION (2026-08-26).** As delivered this section said the
> character-art references in `RoomDioramaView` number **13 sites**. Verified by grep: there
> are **23**, at lines 207, 208, 211, 212, 216, 217, 221, 222, 226, 418, 420, 431, 441, 443,
> 676, 682, 688, 694, 699, 700, 708, 713, 720. The **line ranges quoted below are correct** —
> all 23 fall inside them — but an implementer working to a count of 13 could stop early and
> leave a character rendering canonical art in some poses. Count corrected; nothing else
> changed.

- **`Assets/_Game/Scripts/Presentation/Room/RoomDioramaView.cs`** — ctor gains an appended-optional `CharacterSpriteSetSO characterSet = null`. Immediately after `_art = art;` it resolves seven private readonly fields once:
  `_animIdle = characterSet?.Idle ?? art.Idle` (and Walk/Selfie/Thinking/Sleeping/Celebrate), `_charSitting = characterSet?.Sitting ?? art.CharSitting`.
  **All 23** `_art.Idle` / `_art.Walk` / `_art.Selfie` / `_art.Thinking` / `_art.Sleeping` / `_art.Celebrate` / `_art.CharSitting` references in the ranges 207–226, 418–443 and 676–720 are replaced by the corresponding field. This is a mechanical substitution — **no `if`, no switch, no character id anywhere in this file**. A completion check is cheap and mandatory: after the edit, `grep -c "_art\.\(Idle\|Walk\|Selfie\|Thinking\|Sleeping\|Celebrate\|CharSitting\)"` on this file must return **0**. `Flipbook` and `AmbientStateMachine` are **not edited at all**: `Flipbook` already builds from whatever `CharacterAnimSO` it is handed, and the ambient state machine has never known who it was animating.
- **`Assets/_Game/Scripts/Presentation/UIRootController.cs`** — resolves the active `CharacterSO` from `Facade.State.CharacterId` via a new `[SerializeField] CharacterCatalogSO _characterCatalog` on `GameBootstrap` (exposed as `CharacterCatalogAsset`, the `FormatCatalogAsset` precedent), and passes `character?.SpriteSet` into the `RoomDioramaView` ctor and `character?.Portrait` into `HudBarView.SetPortrait`. An unresolvable id yields null and therefore the canonical art (the inert-id house rule, §6.4).
- **`Assets/_Game/Scripts/Data/RoomArtLibrarySO.cs`** — **unchanged**. Its character block stays as the fallback. *(No git in this project: nothing is deleted; if the block is ever retired it is archived to `_retired/` with a recorded SHA.)*
- **`Assets/_Game/Scripts/Data/CharacterAnimSO.cs`** — unchanged.

### 5.3 Asset requests (Stages 2–3, sprite-artist) — recorded here, not blocking

Per new character (×5): a full set matching the canonical girl's pixel density and motion patterns — idle (4), walk (4), thinking (3), sleeping (3), platform-flavoured creating pose (3), celebrate (3), sitting (1) = **21 frames** (see `ROSTER-BRIEFS-v1.md` finding F1: the shipped `AmbientState` enum has seven poses, not the five the plan's Stage 3 lists); plus a **48×48 portrait** with the cream circle + wood rim baked in (match `spr_avatar_neutral.png` exactly), plus a full-body select-card render. One `CharacterSpriteSetSO` per character wiring the six `CharacterAnimSO` assets + sitting sprite. **The canonical character needs one new `CharacterSpriteSetSO` only** — it re-references the six existing `Anim_*.asset` files and `RoomArtLibrary`'s sitting sprite; zero new art.

## 6. Save migration v6 → v7

`SaveService.CurrentSchemaVersion = 7`. **Two keys added, none removed, nothing else touched.** This is deliberately the smallest migration in the chain: an existing player's cash, followers, gear, mastery, milestones, bills, hustles, posts and username are not read and not written.

### 6.1 The v7 key table

`state` scalar block, appended **after `dayStartFollowers` (#19)**, before the array block (`ownedGearIds` …):

| # | Key | Type | v6 | v7 | Read rule / default |
|---|---|---|---|---|---|
| **20** | **`platformId`** | string | — | **NEW** | `TryGet` → `GameState.DefaultPlatformId` (`"platform_photo"`) |
| **21** | **`characterId`** | string | — | **NEW** | `TryGet` → `GameState.DefaultCharacterId` (`"char_photo_1"`) |

**Both `TryGet`, neither `Require`** (house rule §6.1): a character is a cosmetic selection, and the *entitlement* — the money-class fact — deliberately does not live in this file at all (§3.2). A hand-truncated v7 file therefore yields the canonical photo pair, which is playable, not a failure.

`posts[]` is **unchanged**. A post's `dailyLikes` array is baked at publish and saved, so history replays correctly regardless of platform, and one save has exactly one platform for its whole life (R5). Adding a per-post `platformId` would be a key that is constant across every row in the file. Recorded as the first thing needed if multi-platform-per-save ever ships (§8).

`GameState` additions:
```csharp
public const string DefaultPlatformId  = "platform_photo";   // R1: an ID, never a display name
public const string DefaultCharacterId = "char_photo_1";
public string PlatformId  = DefaultPlatformId;
public string CharacterId = DefaultCharacterId;
```
Defaulting the **fields** (not just the read rule) to the canonical pair means every directly-constructed `GameState` in the 662 existing tests reports photo — whose curve is byte-identical to `BalanceConfig.CurveWeightsPerMille` (Spec A §6.1) — so the suite is untouched even once a `PlatformCatalog` is wired.

### 6.2 `MigrationV6ToV7` — the ordered transform

```
sealed class MigrationV6ToV7 : ISaveMigration {
    public int FromVersion => 6;
    public JsonValue Migrate(JsonValue root);
}
```
Registered as the **7th** entry of `SaveMigrations.All`. Config-free, mirroring `MigrationV4ToV5` line for line.

```
 1. root["schemaVersion"] = Int(7)
 2. state = root["state"]
 3. if (!state.has("platformId"))  state["platformId"]  = Str(GameState.DefaultPlatformId)
 4. if (!state.has("characterId")) state["characterId"] = Str(GameState.DefaultCharacterId)
 5. return root
```
Every write is `if (!has)`, so a double-run is a no-op and a partially hand-edited file survives. No cash is touched, no post is touched, no array is touched, no `__migrationNotices` carrier is used (there is no gift and no joke to tell — the player simply keeps being who they were). Key order in the migrated tree is non-canonical (appended after `posts`) and that is correct, shipped precedent: `SaveCodec.ReadState` binds by key lookup and the next `Save` writes canonical order from the typed `GameState`.

### 6.3 Before / after

**Before (v6, an existing player at day 30, two posts, gear owned):**
```json
{ "schemaVersion": 6, "savedAtUnixMs": 1756200000000, "ticksPerGameDay": 8,
  "state": {
    "seed": 12345, "followers": 4821, "cash": 137, "nextPostIndex": 2, "clockTotalTicks": 243,
    "pendingEventId": "", "lastEventTick": 228, "nextPostReachBonusPercent": 0,
    "pendingMilestoneId": "", "username": "mika", "lastUsernameChangeTick": 96,
    "lastPivotAnnounceTick": -1,
    "billArrears": 0, "lastBillDay": 28, "consequenceUntilDay": -1,
    "hustleTicksUsedToday": 2, "dayCashIn": 41, "dayCashOut": 40, "dayStartFollowers": 4790,
    "ownedGearIds": ["pc_t1","ringlight_t2"], "recentTopicIds": ["cooking","cozy"],
    "recentEventIds": ["evt_first_fan"], "recentCardIds": ["card_golden_hour"],
    "claimedMilestoneIds": ["ms_1k"], "masteryXp": [{"topicId":"cooking","xp":412}],
    "hustles": [{"id":"hustle_cafe","uses":6,"flavorIndex":2}],
    "posts": [ /* 2 posts, untouched */ ] } }
```

**After (v7):**
```json
{ "schemaVersion": 7, "savedAtUnixMs": 1756200000000, "ticksPerGameDay": 8,
  "state": {
    "seed": 12345, "followers": 4821, "cash": 137, "nextPostIndex": 2, "clockTotalTicks": 243,
    "pendingEventId": "", "lastEventTick": 228, "nextPostReachBonusPercent": 0,
    "pendingMilestoneId": "", "username": "mika", "lastUsernameChangeTick": 96,
    "lastPivotAnnounceTick": -1,
    "billArrears": 0, "lastBillDay": 28, "consequenceUntilDay": -1,
    "hustleTicksUsedToday": 2, "dayCashIn": 41, "dayCashOut": 40, "dayStartFollowers": 4790,
    "ownedGearIds": ["pc_t1","ringlight_t2"], "recentTopicIds": ["cooking","cozy"],
    "recentEventIds": ["evt_first_fan"], "recentCardIds": ["card_golden_hour"],
    "claimedMilestoneIds": ["ms_1k"], "masteryXp": [{"topicId":"cooking","xp":412}],
    "hustles": [{"id":"hustle_cafe","uses":6,"flavorIndex":2}],
    "posts": [ /* 2 posts, byte-identical */ ],
    "platformId": "platform_photo",
    "characterId": "char_photo_1" } }
```
`cash 137`, `followers 4821`, both gear ids, the mastery row, the claimed milestone, the hustle record, the username and both posts are byte-identical. Test 9 asserts exactly that, key by key.

### 6.4 Validation — two warn-only rules, no repair

`SaveService.Load` gains two appended-optional parameters, `IReadOnlyCollection<string> knownPlatformIds = null, IReadOnlyCollection<string> knownCharacterIds = null` (the `knownHustleIds` precedent; a null collection skips its rule, so no existing call site changes).

| # | Rule | Repair | Warning |
|---|---|---|---|
| **S28** | `platformId` not in the platform catalog | **none — inert** | `unknown-platform-id:{id}` |
| **S29** | `characterId` not in the roster | **none — inert** | `unknown-character-id:{id}` |

**Why inert and not repaired.** Both degrade safely by construction: an unresolvable `platformId` makes `SimulationFacade` fall back to `BalanceConfig.CurveWeightsPerMille` (Spec A §3) — i.e. exactly pre-v7 behaviour; an unresolvable `characterId` yields a null sprite set, so `RoomDioramaView` renders the canonical art (§5.2). This is the shipped S9/S19 house rule: *never destroy a record because an asset was renamed*. **Rejected alternative:** repairing `characterId` to "the platform's first free character" would require the roster inside `Game.Core` and would silently move a video player's identity on a bad load; repairing `platformId` would silently change a player's future curves. Both are worse than a warning plus a graceful fallback. No repair also means no new knowledge in Core and no `HARD` rule added — H1–H9 stand unchanged.

## 7. New-game flow and the HUD portrait

### 7.1 Screens and states

`ScreenKind` gains **`CharacterSelect`, appended last** (the `Username`/`Concept` precedent; `AmbientStateMachineTests` uses named members only). It reuses `ShellMode.Title` — no top bar, no nav, no room, no ambient, exactly like `Username`.

```
Title ──[New Game tap; TitleMenuModel already resolved the erase-confirm]──► CharacterSelect
CharacterSelect ──[free/owned card tap]──► Username ──[Confirm | Skip]──► StartNewGame(username, characterId) ──► Home
CharacterSelect ──[back chevron / device back]──► Title
Username        ──[back chevron / device back]──► CharacterSelect      (selection preserved)
Title ──[Continue]──► (unchanged; the loaded state already carries platformId/characterId)
```

New `CharacterSelectFlowState : IFlowState`, mirroring `UsernameFlowState` exactly: `Enter()` configures the view, shows the screen, subscribes; `Exit()` unsubscribes; `Tick()` empty.

**Screen content.** A 2×3 portrait grid of six cards, one per `CharacterCatalogSO` entry in catalog order. Each card: `_selectCardArt` (or idle frame 0), `_displayName`, the platform badge (`PlatformSO._badgeIcon` + `_displayName` — **authored, so the human's name pick changes zero code**, R1), `_personalityBlurb`, and a state chip:

| Availability | Chip | Tap |
|---|---|---|
| `Free` | *(none — the card is simply selectable)* | selects |
| `Owned` | a small owned tick | selects |
| `Locked` | the price-tier label (Stage 5 substitutes the real localized price string from the store product) | opens the purchase sheet, **does not select, does not start a game** |

Selection highlights the card with `_accentColor` and enables the single primary CTA ("Continue"). Nothing is committed until Continue: the id is held in a `UIRootController` field (`_pendingCharacterId`) and is not written to any state.

**Locked-card tap → the purchase sheet.** A bottom sheet: card art, name, blurb, platform badge, and — critically — the line *"[Free character] also plays [platform]"* naming the free sibling, so the player can see at a glance that the money buys a face and not a platform (R6 made visible in UI, not only in code). The CTA is disabled in v1 with copy "Available in the store"; it is disabled with an offline message when the store is unreachable. **The seam Stage 5 fills:**

```csharp
namespace Game.Presentation.Store {
  public interface ICharacterPurchaseFlow {
      bool IsAvailable { get; }                 // false => CTA disabled, offline copy
      void Begin(string characterId);
      event Action<string> Purchased;           // characterId; the select screen re-resolves that card to Owned
      event Action<string, string> Failed;      // characterId, reason
      void RestorePurchases();
  }
  public sealed class NullCharacterPurchaseFlow : ICharacterPurchaseFlow { /* IsAvailable == false */ }
}
```
v1 registers `NullCharacterPurchaseFlow`. Stage 5 swaps in the Unity IAP implementation, which calls `IEntitlementStore.Grant(productId)` on a validated receipt and raises `Purchased`. **No other file changes at Stage 5.** The Restore Purchases button lives on the Store's Characters tab (Stage 3/5), not on this screen.

**Back navigation.** `UsernameScreenView` gains a `BackRequested` event fired by a new back chevron. This is *distinct from* the existing `SkippedOrCancelled`, which must keep its shipped meaning ("use the default handle and start the game") — conflating the two would silently change the identity flow. `CharacterSelectScreenView` gains `BackRequested` (→ Title) and `Selected(string characterId)`.

### 7.2 Bootstrap plumbing

- `NewGameFactory`: **appended** 7-arg overload
  `CreateFreshState(int seed, CreatorProfile profile, EconomyConfig eco, string username, DayCycleConfig dayCycle, string characterId, string platformId)`, setting the two fields (null/empty ⇒ the `GameState` defaults). Existing 2/3/4/5-arg overloads untouched, so title tests T10–T12 do not move.
- `GameBootstrap.StartNewGame(string username = GameState.DefaultUsername, string characterId = null)`. `null` ⇒ `GameState.DefaultCharacterId`. The character's `_platform.Id` supplies `platformId` — **the platform is never chosen directly; it is always derived from the character**, which is what makes "one save = one character = one platform" true by construction. Every existing call site and both `DebugForce*` hooks compile unmodified.
- `GameBootstrap` also gains `[SerializeField] CharacterCatalogSO _characterCatalog` + `public CharacterCatalogSO CharacterCatalogAsset`, and passes `_knownPlatformIds`/`_knownCharacterIds` into `SaveService.Load` (the wiring hazard documented at `GameBootstrap.cs:213-222` applies: they must be threaded in `ContinueGame` — `StartNewGame` does not load).

### 7.3 HUD portrait

The shipped HUD already has the socket: `#avatar-icon` (48×48 UI px, `margin-left 17`, sitting in the banner texture's baked 20×20-native socket at 3×) containing one **unnamed** child carrying `spr_avatar_neutral.png` from USS.

Changes, minimal and layout-neutral:
- `UI/HudBar.uxml:8` — add `name="avatar-glyph"` to that child (it currently carries only `class="top-bar__avatar-glyph hud-bar__avatar-glyph-icon"`). Nothing else.
- `HudBarView` — `Q<VisualElement>("avatar-glyph")` in the ctor; new `public void SetPortrait(Sprite portrait)` setting `style.backgroundImage` when non-null (the shipped `SetClockIcons` pattern — views take sprites from the controller, never by runtime path load).
- `UI/HudBar.uss` — **unchanged**: `spr_avatar_neutral.png` remains the stylesheet default, so a null portrait renders today's art pixel-for-pixel.
- `UIRootController` calls `SetPortrait(character?.Portrait)` once, in the same place it calls `SetClockIcons`.

Size and position are therefore **identical to shipped**: 48×48 px, centred on the baked socket, portrait art carrying its own circle + rim. The select-card portrait reuses the same 48×48 asset at 2× (96 px) plus the full-body `_selectCardArt`.

## 8. Forward compatibility: multi-slot saves — **NOT BUILT** (R5)

v1 is one save, one character, locked at new game. Recorded so a future slot system is an addition rather than a rewrite; **the implementer must build none of this now.**

- **File layout.** `FileSaveFileStore` takes a single path today (`savegame.json`). Slots would become `savegame_{n}.json` with a sibling `slots.json` index: `[{ "slot": 0, "characterId": "...", "platformId": "...", "username": "...", "followers": n, "savedAtUnixMs": n }]` — enough to render a slot-picker without opening each save.
- **What does NOT move.** `entitlements.v1` stays device-level and slot-independent — that is the whole point of §3.2. A purchased character is available in every slot.
- **Schema.** No v7 key changes. The slot index is a *new file*, not a `GameState` field; `platformId`/`characterId` already live in each save and are exactly what a slot card needs.
- **Flow.** Title's "New Game" would route to slot-select → character-select → username. `GameBootstrap` would take a slot index in `ContinueGame(slot)`/`StartNewGame(..., slot)`.
- **Switching character** remains impossible within a slot, in v1 and after. It would invalidate every baked `DailyLikes` array's platform and the trend sequence's rotation period. "Switch character" = "new slot", always.

## 9. Test cases (EditMode — 14 new; exact expected values)

1. **`Character_HasNoNumericField`** — reflection over `CharacterSO`'s serialized fields: **zero** fields of type `int`, `float`, `double`, `long`, `short`, `byte`, `decimal`, or an array/List thereof. **The R4 structural pin, never delete.**
2. **`Character_IdDoesNotAffectSimulation`** — two facades, same `Seed = 12345`, same topic/format/allocation, `CharacterId` `"char_photo_1"` vs `"char_photo_2"`: `ScoreSum`, `TotalLikesTarget`, `RngFactor`, `DailyLikes`, `WasHyped`, `BudgetOutcomeIndex` all identical.
3. **`Character_PaidSiblingSharesPlatformAsset`** — for each platform, `ReferenceEquals(freeChar.Platform, paidChar.Platform)` is true. **R6/R4 pin.**
4. **`Character_EveryPlatformHasAFreeCharacter`** — every distinct `_platform` in `CharacterCatalog.asset` has ≥1 entry with `_priceTier == Free`; the free set is exactly `{char_photo_1, char_video_1, char_live_1}` and covers all 3 platform ids. **The R6 pin, never delete.**
5. **`Character_FreeTierHasNoProductId`** — `_priceTier == Free` ⇔ `_storeProductId == ""`, for all six; no two paid characters share a product id.
6. **`Entitlement_ResolveThreeStates`** — `Resolve(true, "", null) == Free`; `Resolve(true, "", store) == Free` **and the store is never queried** (spy store asserts `IsOwned` call count == 0); `Resolve(false, "iap.char_live_2", null) == Locked`; `Resolve(false, "iap.char_live_2", emptyStore) == Locked`; after `Grant("iap.char_live_2")` ⇒ `Owned`.
7. **`Entitlement_NullStorePlaysAllPlatforms`** — with `store == null`, the set of platforms reachable through `Free` characters is all three ids. **The offline/no-IAP guarantee.**
8. **`Migration_V6ToV7_ExactTransform`** — the §6.3 fixture: after migration `schemaVersion == 7`, `platformId == "platform_photo"`, `characterId == "char_photo_1"`.
9. **`Migration_V6ToV7_PreservesExistingKeys`** — every §6.3 key other than `schemaVersion` compares **literally equal** before/after: `cash 137`, `followers 4821`, `nextPostIndex 2`, `clockTotalTicks 243`, `username "mika"`, `ownedGearIds ["pc_t1","ringlight_t2"]`, `claimedMilestoneIds ["ms_1k"]`, `masteryXp [{cooking,412}]`, `hustles [{hustle_cafe,6,2}]`, `billArrears 0`, `lastBillDay 28`, and both `posts` entries. **The "nothing an existing player owns is lost" pin.**
10. **`Migration_V6ToV7_RespectsExistingValues`** — a v6 file hand-edited to already contain `"platformId":"platform_live"` / `"characterId":"char_live_2"` keeps both after migration (the `if (!has)` guard).
11. **`Migration_ChainV0ToV7_EndToEnd`** — the SPEC-save-load §4.7 v0 fixture loads clean at v7: `LoadedFromVersion == 0`, `State.SchemaVersion == 7`, no `energy` anywhere, `claimedMilestoneIds` intact, `lastBillDay == 20/8 == 2`, `platformId == "platform_photo"`, `characterId == "char_photo_1"`. **The chain-integrity pin — never delete.**
12. **`SaveRoundTrip_V7KeyOrderIsCanonical`** — a full v7 state written by `SaveCodec.Write` matches a golden string with `platformId`/`characterId` as the **last two scalar keys, immediately after `dayStartFollowers` and before `ownedGearIds`**, and reloads field-for-field identical with `Warnings.Count == 0`.
13. **`SaveValidation_S28AndS29`** — a v7 file with `platformId: "platform_ghost"` / `characterId: "char_ghost_9"` loads with outcome `Loaded`, warnings `unknown-platform-id:platform_ghost` and `unknown-character-id:char_ghost_9`, **both ids kept verbatim in the bound state**, and a facade built on it publishes with `DailyLikes.Length == 14` and totals identical to the `platforms: null` baseline. Passing `knownPlatformIds: null` produces **no** warning.
14. **`NewGame_CharacterDrivesPlatform`** — `StartNewGame("mika", "char_video_1")` yields `State.CharacterId == "char_video_1"` and `State.PlatformId == "platform_video"`; `StartNewGame("mika")` yields the canonical pair; and the file written by that new game already contains both keys at v7.

## 10. Implementation order (each step leaves the project compiling and green)

**Precondition: SPEC-platform-archetypes.md steps 1–12 have landed** (this spec needs `PlatformSO`, `PlatformCatalogSO`, `GameState.PlatformId` and the catalog wiring).

1. `Game.Core.Store`: `CharacterAvailability`, `IEntitlementStore`, `InMemoryEntitlementStore`, `EntitlementRules.Resolve`. + test 6. *(nothing wired)*
2. `Game.Core`: `GameState.CharacterId` + `DefaultCharacterId` const. *(field only)*
3. `SaveCodec`: write `platformId` then `characterId` after `dayStartFollowers`; read both `TryGet`-defaulted to the constants. + test 12.
4. `MigrationV6ToV7` + registration in `SaveMigrations.All` + `SaveService.CurrentSchemaVersion = 7`. + tests 8, 9, 10, 11. **Suite must be green here.**
5. `SaveService.Load`: appended-optional `knownPlatformIds`/`knownCharacterIds`; soft rules S28/S29 (warn only, no repair). + test 13.
6. `Game.Data`: `CharacterPriceTier`, `CharacterSpriteSetSO`, `CharacterSO` (+ `OnValidate`), `CharacterCatalogSO` (+ `OnValidate` incl. the free-per-platform rule).
7. **Author assets:** `CharacterSpriteSet_Photo1` re-referencing the six existing `Anim_*.asset` + `RoomArtLibrary`'s sitting sprite; six `CharacterSO` assets per §2.2 (the five new ones with null `_spriteSet`/`_portrait`/`_selectCardArt` until Stages 2–3 deliver art); `CharacterCatalog.asset`. + tests 1, 3, 4, 5.
8. `GameBootstrap`: `_characterCatalog` serialized field + `CharacterCatalogAsset`; thread `knownPlatformIds`/`knownCharacterIds` into `ContinueGame`'s `SaveService.Load`.
9. `NewGameFactory` 7-arg overload; `GameBootstrap.StartNewGame(username, characterId = null)` deriving `platformId` from the character's `_platform.Id`. + tests 2, 14.
10. `RoomDioramaView`: appended-optional `CharacterSpriteSetSO characterSet = null`; resolve the seven fields once; substitute **all 23** `_art.*` character references, then verify the grep in §5.2 returns 0. **No behaviour change when null** — existing diorama tests must stay green untouched.
10b. **Rename `AmbientState.Selfie` → `AmbientState.Creating`** (gate ruling F6, 2026-08-26). Once four of six characters are filming, streaming or gimbal-walking rather than taking selfies, `Selfie` actively misleads. The value is **presentation-only** — no save key, no `Game.Core` dependency, no serialized asset field carries it — so this is a pure rename across `AmbientState.cs`, `AmbientStateMachine.cs`, `RoomDioramaView.cs` and `AmbientStateMachineTests.cs`. **Do it in one atomic step and run the suite immediately**; `AmbientStateMachineTests` references enum members by name, so a partial rename fails loudly rather than silently. `CharacterSpriteSetSO._selfie` and `RoomArtLibrarySO`'s slot are renamed to `_creating` in the same step for consistency; the `Anim_Selfie.asset` **filename stays** (renaming a Unity asset re-imports it and churns the GUID for zero gain — the field points at it by reference, not by name).
11. `HudBar.uxml`: `name="avatar-glyph"`; `HudBarView.SetPortrait(Sprite)`.
12. `UIRootController`: resolve the active `CharacterSO` from `Facade.State.CharacterId`; pass `SpriteSet` into `RoomDioramaView` and `Portrait` into `HudBarView.SetPortrait`.
13. `Game.Presentation.Store`: `ICharacterPurchaseFlow` + `NullCharacterPurchaseFlow`; `PlayerPrefsEntitlementStore`.
14. `ScreenKind.CharacterSelect` (appended last); `CharacterCardVM` + `CharacterSelectViewModel`; `CharacterSelectScreen.uxml` / `.uss`; `CharacterSelectScreenView` (grid, badges, selection highlight, `Selected`/`BackRequested`).
15. The locked-card purchase sheet (card art, name, blurb, badge, the free-sibling line, disabled CTA, offline copy) wired to `ICharacterPurchaseFlow`; subscribe `Purchased` → re-resolve that card to `Owned`.
16. `UsernameScreenView.BackRequested` + back chevron (distinct from the existing `SkippedOrCancelled`).
17. `CharacterSelectFlowState`; `UIRootController` routing Title → CharacterSelect → Username → `CompleteFirstRun`, holding `_pendingCharacterId`, with back nav both ways and the selection preserved on back.
18. + test 7; full suite green; record the new count and the roster/product-id table in STATUS.md.

**Self-check performed.** I walked §1–§8 prose and confirmed every described behaviour has a numbered step: the three SO types → 6; the enum → 6; the free-per-platform rule → 6 (+test 4); no-power proof → 6, 7 (+tests 1, 2, 3); price tiers → 6 (shape only, amounts deferred); entitlement store + resolve + offline rules → 1, 13 (+tests 6, 7); the purchase seam → 13, 15; save keys → 3; migration → 4; S28/S29 + the `Load` params → 5, 8; `GameState` fields → 2 (and Spec A step 3 for `PlatformId`); new-game flow and both back paths → 14, 16, 17; locked-card tap + free-sibling line → 15; character-derives-platform → 9 (+test 14); sprite-set swap → 10; HUD portrait → 11, 12; the null-art fallbacks → 6 (fields nullable), 10, 11; asset authoring → 7; sprite-artist requests → §5.3, deferred to Stages 2–3 and explicitly non-blocking because step 7 authors null-art characters. Multi-slot (§8) intentionally has **no** step — it is labelled NOT BUILT.

## 11. FLAGS

1. **F-B1 — price points and product ids are proposed, not approved.** `iap.char_photo_2` / `iap.char_video_2` / `iap.char_live_2` and the Tier1/Tier2 split are placeholders following the plan's `char_<id>` convention. Real ids must match App Store Connect records the human creates (Stage 5's manual checklist). Changing them is one string per asset.
2. **F-B2 — `PlayerPrefs` entitlements are a cache, not proof.** Trivially editable on a rooted device. Acceptable in v1 (nothing but a sprite depends on it); Stage 5's receipt validation becomes the authority and `Restore Purchases` rewrites the cache.
3. **F-B3 — the free-sibling line on the purchase sheet is a design call.** Showing "[free character] also plays [platform]" on a paywall is unusual — it actively tells the player they don't need to buy. The architect judges it the honest expression of R6, and it protects the game from a "pay to unlock content" reading in a store review. If the human finds it too self-defeating, deleting one label is the whole reversal.
4. **F-B4 — `UsernameScreenView` gains a back chevron** distinct from Skip. Small UI addition to a shipped screen; required by "including back navigation" in the brief. Skip's shipped meaning is untouched.
5. **F-B5 — S28/S29 warn without repairing.** Consequence: a save whose platform asset was renamed silently reverts to the balance-config curve rather than announcing a problem in-game. Deliberate, per the S9/S19 house rule; the warning reaches the console via the existing `GameBootstrap` loop.
6. **F-B6 — the five new characters ship with null art in step 7.** They will select and play correctly, rendering the canonical girl, until Stages 2–3 deliver sprites. This is what lets Stage 4 land without waiting on the art quota; it is also a state that must not reach a build. Add a `DataValidation` test **at Stage 3 completion**, not now, asserting every `CharacterSO` has a non-null `_spriteSet` and `_portrait`.

## 12. Architect's note on R6 — accepted without objection

> R6 is right and I'd have raised it if you hadn't. Gating a platform behind a purchase means real money buys curves, formats, trend pools and a gear line — content and mechanics — and the Stage 6 audit item "no IAP grants stats" would have passed only on a technicality. Three free / three paid is the correct shape. All four consequences handled explicitly: §2 (`Free` as an enum state, product id absent by validation, not zero-priced), §3.2 (three-state model, device-level entitlements with the argument, offline rules stated as non-negotiable), §4 (the disjointness audit as an exhaustive two-column table), and §2.2/§5 (nothing assumes 1:1 character↔platform in either direction — the catalog is a flat list, `FreeCharacterFor(platform)` is a lookup, and the platform is playable via any of its characters).

## 13. Out of scope

Character names and personalities (Stage 2, human gate — `ROSTER-BRIEFS-v1.md`) · character art (Stages 2–3) · the Store restructure and Characters tab (Stage 3) · Unity IAP, receipt validation, Restore Purchases implementation (Stage 5) · multi-slot saves (§8, NOT BUILT) · switching character mid-save (never) · character-specific mechanics of any kind (forbidden by R4) · room variants per character · per-post platform tagging.
