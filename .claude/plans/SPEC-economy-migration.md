# SPEC-economy-migration.md — Save migration v5 → v6 (PLAN-economy-pacing-v2, Spec D)

**Status:** ready for implementer. **Owns:** the v6 schema bump, the complete v6 key table with exact
write positions, `MigrationV5ToV6` as an ordered transform, the energy→cash gift, the v6 validation
rules, and the migration-chain integrity guarantees. **Does not own:** what the new keys mean (Specs
A/B/C own their semantics). **Depends on:** SPEC-save-load (the pipeline, hard/soft validation classes,
`Require` vs `TryGet` house rule §6.1), Specs A, B and C (whose keys this spec schedules).

*(Architect-authored 2026-08-26. Orchestrator rulings R1–R6 applied; new flags in §8.)*

## 0. Verified facts this is built on

| Fact | Source |
|---|---|
| Chain is v0→v5, five migrations, looked up by `FromVersion`; a gap fails loudly | `Saves/SaveMigrations.cs`, SPEC-save-load §6.1 step 6 |
| A migration mutates the **node tree**; `SaveCodec.ReadState` binds by key lookup, so **key order in a migrated tree is irrelevant** — `MigrationV3ToV4` already appends out of canonical order and is shipped green | `MigrationV3ToV4.cs:23-30`, `SaveCodec.cs:165-268` |
| `JsonValue`'s `this[key]` setter appends when absent and preserves position when present; `Remove` preserves the order of everything else | `Saves/Json/JsonValue.cs` |
| `MigrationV2ToV3` writes `energy = GameState.EnergyUnset` — the v2→v3 **step** must keep doing so even after v6 removes the key | `MigrationV2ToV3.cs:22-27` |
| `claimedMilestoneIds` is the one `Require` key added by a migration (entitlement class); everything cosmetic is `TryGet` | `SaveCodec.cs:251-254`, SPEC-save-load §6.1 |
| `Load` **never throws**; every failure is a `LoadResult`; warnings are a `IReadOnlyList<string>` already surfaced to `GameBootstrap` | `SaveService.Load`, SPEC-save-load §6.1/§9.2 |
| Shipped `EconomyConfig.StartingCash = 60`; `Wallet.Cash < 0` is hard-corruption **H9** | `Core/Economy/EconomyConfig.cs:16`, SPEC-money-gear §5.4 |
| Shipped `EnergyConfig.asset` `MaxEnergy = 100` — the ceiling of any banked value | `Data/EnergyConfig.asset` |

## 1. Goal

An existing save opens, the energy bar is gone, and the game hands you a small apology in cash with a
joke attached — *"Sold your energy drinks. +$14."* — and then behaves as if energy never existed. No
save is lost, no entitlement is dropped, no bill fires on the first midnight after the update, and
every new system (budget tiers, hustles, bills, the consequence week, the day ledger) starts from a
defined state rather than a lucky default.

## 2. The complete v6 schema

`SaveService.CurrentSchemaVersion = 6`. **One key removed, eleven added.**

### 2.1 `state` scalar block — canonical write order (`SaveCodec.WriteState`)

| # | Key | Type | v5 | v6 | Owner | Read rule / default |
|---|---|---|---|---|---|---|
| 1 | `seed` | int | ✓ | ✓ | — | `Require` |
| 2 | `followers` | int | ✓ | ✓ | — | `Require` |
| 3 | `cash` | long | ✓ | ✓ | — | `Require` |
| — | ~~`energy`~~ | int | ✓ | **REMOVED** | Spec C | — |
| 4 | `nextPostIndex` | int | ✓ | ✓ | — | `Require` |
| 5 | `clockTotalTicks` | int | ✓ | ✓ | — | `Require` |
| 6 | `pendingEventId` | string | ✓ | ✓ | — | `TryGet` `""` |
| 7 | `lastEventTick` | int | ✓ | ✓ | — | `TryGet` `-1` |
| 8 | `nextPostReachBonusPercent` | int | ✓ | ✓ | — | `TryGet` `0` |
| 9 | `pendingMilestoneId` | string | ✓ | ✓ | — | `TryGet` `""` |
| 10 | `username` | string | ✓ | ✓ | — | `TryGet` `"creator"` |
| 11 | `lastUsernameChangeTick` | int | ✓ | ✓ | — | `TryGet` `-1` |
| 12 | `lastPivotAnnounceTick` | int | ✓ | ✓ | — | `TryGet` `-1` |
| **13** | **`billArrears`** | long | — | **NEW** | Spec B | `TryGet` `0` |
| **14** | **`lastBillDay`** | int | — | **NEW** | Spec B | `TryGet` `0` |
| **15** | **`consequenceUntilDay`** | int | — | **NEW** | Spec B | `TryGet` `-1` |
| **16** | **`hustleTicksUsedToday`** | int | — | **NEW** | Spec B | `TryGet` `0` |
| **17** | **`dayCashIn`** | long | — | **NEW** | Spec C | `TryGet` `0` |
| **18** | **`dayCashOut`** | long | — | **NEW** | Spec C | `TryGet` `0` |
| **19** | **`dayStartFollowers`** | int | — | **NEW** | Spec C | `TryGet` `-1` |

**Spec B's `hustleDayIndex` is NOT in this table.** Spec C §5.4 (ruling R4) deletes it: the daily
counter is reset by `DayRolloverService` on `DayAdvanced`, so there is nothing to compare a day index
against. **Spec B's "7 new keys" is amended to 6.**

### 2.2 `state` array block — canonical write order

`ownedGearIds` · `recentTopicIds` · `recentEventIds` · `recentCardIds` · `claimedMilestoneIds` ·
`masteryXp` · **`hustles` (NEW, Spec B)** · `posts`.

`hustles` element: `{ "id": string, "uses": int, "flavorIndex": int }`, written **sorted ascending by
`id` ordinal**, entries with `uses == 0 && flavorIndex == 0` **skipped** — the `masteryXp` shape
verbatim. `TryGet`, default `[]`. Unknown ids are **kept verbatim and inert** (S9 semantics).

### 2.3 `posts[]` tail — canonical write order

… `wasHyped` · `hypeBonusLikes` · `offSpecChurn` · **`budgetTierId` (NEW, A)** ·
**`budgetOutcomeIndex` (NEW, A)** · **`wasConsequenceWeek` (NEW, B)** · `daysCompleted`.

| Key | Type | Read rule | Default |
|---|---|---|---|
| `budgetTierId` | string | `TryGet` | `""` ⇒ the free tier |
| `budgetOutcomeIndex` | int | `TryGet` | `-1` ⇒ "unknown / legacy" |
| `wasConsequenceWeek` | bool | `TryGet` | `false` |

**Every new key is `TryGet`, none is `Require`.** House rule §6.1: `Require` is reserved for
entitlement/money-class data whose absence must fail loud. Arrears is a *debt*, not an entitlement;
losing it favours the player and cannot corrupt anything. Nothing here is claimed-forever.

## 3. `MigrationV5ToV6` — the ordered transform

```
sealed class MigrationV5ToV6 : ISaveMigration {
    public int FromVersion => 5;
    // SPEC-content-pacing §2: TicksPerGameDay is a frozen project invariant (GameClock.
    // MaxTicksPerAdvance = 64 pins it). Used only when the envelope reports 0 (v0-origin files).
    internal const int AssumedTicksPerGameDay = 8;
    internal const long MaxGiftCash = 20;
    internal static long GiftFor(int bankedEnergy);      // §4
    public JsonValue Migrate(JsonValue root);
}
```
Registered as the 6th entry of `SaveMigrations.All`. **`MigrationV2ToV3` is NOT touched** — it keeps
writing `energy = -1`, because the chain runs v2→v3→v4→v5→**v6**, and it is v6 that removes the key.
Its only edit is that `GameState.EnergyUnset` is gone, so it declares `private const int
EnergySentinel = -1;` locally. **The constant belongs to the historical schema, not to live state.**

**The transform, in exactly this order:**

```
 1. root["schemaVersion"] = 6

 2. state = root["state"]

 3. // --- the gift, before anything else touches cash ---
    banked = state.TryGet("energy", v) ? clamp(v.AsInt(), 0, 100) : 0        // -1 sentinel -> 0
    gift   = GiftFor(banked)                                                 // §4
    if (gift > 0) state["cash"] = Int(state["cash"].AsLong() + gift)
    state.Remove("energy")
    if (gift > 0) MARK_GIFT(root, gift)                                      // §5

 4. // --- Spec B (R5: a fresh grace week for existing players) ---
    tpd        = root.TryGet("ticksPerGameDay", t) && t.AsInt() > 0 ? t.AsInt() : AssumedTicksPerGameDay
    currentDay = max(0, state["clockTotalTicks"].AsInt()) / tpd              // integer floor
    if (!state.has("billArrears"))          state["billArrears"]          = Int(0)
    if (!state.has("lastBillDay"))          state["lastBillDay"]          = Int(currentDay)
    if (!state.has("consequenceUntilDay"))  state["consequenceUntilDay"]  = Int(-1)
    if (!state.has("hustleTicksUsedToday")) state["hustleTicksUsedToday"] = Int(0)
    if (!state.has("hustles"))              state["hustles"]              = Array()

 5. // --- Spec C ---
    if (!state.has("dayCashIn"))         state["dayCashIn"]         = Int(0)
    if (!state.has("dayCashOut"))        state["dayCashOut"]        = Int(0)
    if (!state.has("dayStartFollowers")) state["dayStartFollowers"] = Int(state["followers"].AsInt())

 6. // --- Spec A + B post keys (belt-and-braces, the MigrationV3ToV4 precedent) ---
    foreach p in state["posts"].Items:
        if (!p.has("budgetTierId"))       p["budgetTierId"]       = Str("")
        if (!p.has("budgetOutcomeIndex")) p["budgetOutcomeIndex"] = Int(-1)
        if (!p.has("wasConsequenceWeek")) p["wasConsequenceWeek"] = Bool(false)

 7. return root
```

**Key order in the migrated tree is deliberately NOT canonical** (appended keys land after `posts`).
This is correct and shipped precedent: the tree is *bound* by `SaveCodec.ReadState`, which is
order-independent, and it is never re-serialized verbatim — the next `Save` writes canonical order
from the typed `GameState`. §7 test D7 pins canonical order against `SaveCodec.Write` **only**.

**Every write is guarded by `if (!has)`** so the migration is safe against a partially-hand-edited
file and against a future re-run. `state["cash"]` is `Require`-class in the codec and therefore
guaranteed present at v5 — reading it directly is safe.

### 3.1 R5 answered — `lastBillDay = currentDay`, and how the migration gets the day

**Ruling adopted.** A migrated save at day 30 must not eat rent at its next midnight; that is a
terrible first impression of a system the player has never seen. `lastBillDay = currentDay` gives
every existing player a **full fresh grace week**, matching what a brand-new save gets from
`BillConfig.FirstBillDay = 7`.

The day is derived **entirely from the file** — no config is injected, preserving the "migrations are
config-free" property: `clockTotalTicks` is a `Require` key of the state, and `ticksPerGameDay` is an
envelope key written since v1. The literal-8 fallback fires only for v0-origin files (whose envelope
records `ticksPerGameDay: 0`) and is justified by a frozen project invariant, not a guess. A wrong
`tpd` can only make `lastBillDay` *too small*, which delays a bill — the safe direction; and §6's soft
rule catches the *unsafe* direction.

*Worked:* `clockTotalTicks = 243`, `ticksPerGameDay = 8` ⇒ `currentDay = 30` ⇒ `lastBillDay = 30` ⇒
Spec B's `day − LastBillDay < 7` blocks until **day 37**. For a young save at `clockTotalTicks = 26`
⇒ day 3 ⇒ first charge at day 10 (both the `FirstBillDay = 7` and the 7-day-cycle guards must clear).

## 4. The energy → cash gift

```
GiftFor(banked) = clamp(banked, 0, 100) / 5        // integer division, i.e. floor
```
Ceiling **$20** by construction (`100 / 5`), and `MaxGiftCash = 20` is asserted against
`GiftFor(int.MaxValue)` so the constant cannot drift from the formula.

| banked energy | arithmetic | gift | comment |
|---|---|---|---|
| **100** (full bar — the maximum possible) | `100 / 5` | **$20** | the only interesting case for balance |
| **63** | `63 / 5 = 12.6` → floor | **$12** | a typical mid-session bar |
| **50** (one post's worth under the old cost) | `50 / 5` | **$10** | |
| **7** | `7 / 5 = 1.4` → floor | **$1** | |
| **3** | `3 / 5 = 0.6` → floor | **$0** | no gift, no toast, no warning |
| **−1** (the `EnergyUnset` sentinel) | clamped to 0 | **$0** | a v2→v3-migrated file never loaded |
| **250** (hand-edited / designer raised `MaxEnergy`) | clamped to 100 | **$20** | |

### 4.1 The economy check (the maximum gift against Specs A and B)

| Compared against | Value | Max gift $20 is… |
|---|---|---|
| Spec A — cheapest content (Vlog + Scrappy) | **$0** | irrelevant; the floor is free and stays free |
| Spec A — cheapest *paid* upgrade (Standard) | **$25** | **not enough** — cannot buy even one tier upgrade outright |
| Spec A — Premium | **$80** | 25 % of one gamble |
| Spec A — Tutorial base + Scrappy | **$18** | buys exactly one, once |
| Spec B — rent tier 0 | **$40** | **50 % of one bill** — cannot clear a bill |
| Spec B — max possible debt at tier 0 | **$80** | 25 % |
| Spec B — one café shift (3 ticks, 9 in-game hours) | **$24** | **83 % of one shift** — the gift is worth less than one day of work |
| Fresh-save starting cash | **$60** | +33 %, one time |

**Conclusion: the gift cannot distort anything.** It cannot fund a Premium gamble, cannot clear a
bill, cannot skip a hustle day, and cannot buy a budget tier. It is a top-up worth under one shift —
which is exactly the scale a joke should operate at. Migrated players land somewhere between a fresh
save and a fresh save plus one afternoon of dog-walking.

*(Rejected: `banked / 2` → max $50, which buys two Standard posts and half a rent — a migrated player
would start meaningfully ahead of a new one. Rejected: a flat $25 regardless of banked energy — it
rewards players who never played the old system as much as those who did, and it is not a joke about
energy drinks.)*

## 5. Surfacing the toast without adding a save key

`MARK_GIFT(root, gift)` writes **nothing to the save**. It appends the string
`energy-converted-to-cash:{gift}` to the load's warning list, via the existing, already-plumbed
channel:

```
Game.Core.Saves:
  static class SaveWarnings {
      const string EnergyGiftPrefix = "energy-converted-to-cash:";
      static string EnergyGift(long cash);                        // formats
      static bool TryParseEnergyGift(string warning, out long cash);   // pure, tested
  }
```
Mechanism: the migration cannot reach `LoadResult`, so it stashes the value on the envelope-level
key **`__migrationNotices`** (a `JsonValue.Array` of strings). `SaveService.Load`, **immediately after
the migration loop and before `SaveCodec.Read`**, drains that array into `LoadResult.Warnings` and
**`root.Remove("__migrationNotices")`**. The key therefore never reaches the codec, never reaches
`GameState`, and never reaches a written file. It is a single-frame carrier, not schema.

Presentation: `GameBootstrap` (which already iterates `result.Warnings` and logs each) additionally
calls `SaveWarnings.TryParseEnergyGift(w, out gift)`; on a hit it queues one
`ToastView.Show("Sold your energy drinks. +${gift}")` after `SessionStarted`. **String parsing lives in
Core and is unit-tested**, so Presentation never handles a raw literal.

**Why not a persisted `pendingMigrationGiftCash` key:** it would be a `GameState` field and a save key
that is meaningful exactly once in the product's lifetime, plus a consume-and-zero rule. The only
thing it buys is surviving an app kill between load and toast — i.e. not losing a *joke*, while the
money has already been credited and persisted. **Not worth a schema key.** Recorded as F-D2 in case
the human disagrees; the swap is ~20 lines.

*Phase 3 owns the exact copy. The string above is a placeholder with the plan's own words in it.*

## 6. Validation for the new keys (SPEC-save-load §6.3 classes)

**HARD (corruption path): none added.** No v6 key is entitlement-class; nothing here can make
`PostSimulator` index out of range or `Wallet` go negative. H1–H9 stand unchanged. In particular
`cash` after the gift is still checked by H9 (`cash < 0`), and the gift is strictly non-negative, so
it cannot create a hard failure.

**SOFT (warn + repair, load proceeds):**

| # | Rule | Repair | Warning |
|---|---|---|---|
| S17 | `billArrears < 0` | clamp to 0 | `bill-arrears-clamped` |
| S18 | `hustleTicksUsedToday` outside `[0, HustleConfig.MaxTicksPerDay]` | clamp | `hustle-ticks-clamped` |
| S19 | a `hustles[]` id not in the catalog | **none — kept verbatim, inert** (the `ownedGearIds` precedent: never destroy a record because an asset was renamed) | `unknown-hustle-id:{id}` |
| S20 | `lastBillDay > currentDay` (`clockTotalTicks / cfg.TicksPerGameDay`) | clamp to `currentDay` | `bill-last-day-clamped:{old}->{new}` |
| S21 | `consequenceUntilDay > currentDay + BillConfig.ConsequenceDays` | clamp | `consequence-until-clamped` |
| S22 | `dayCashIn < 0` or `dayCashOut < 0` | clamp to 0 | `day-cash-clamped` |
| S23 | `dayStartFollowers > followers` | clamp to `followers` | `day-start-followers-clamped` |
| S24 | `budgetOutcomeIndex` outside `[-1, tier.OutcomePermille.Length-1]` | set `-1` | `budget-outcome-unknown@post{n}` |

S20 is the safety net for R5's `tpd` fallback: if a v0-origin file's real `ticksPerGameDay` was ever
something other than 8, the derived `lastBillDay` could land in the future, which would postpone rent
forever. S20 pulls it back to today — the player still gets a grace week, never an infinite one.

## 7. Test cases (EditMode — 11 new for Spec D)

1. `Migration_V5ToV6_ExactTransform` — the §3 pseudocode against a hand-authored v5 fixture: after
   migration `schemaVersion == 6`, `state` has **no** `energy` key, and all 7 new scalars + `hustles`
   + the 3 post keys are present with the specified values. Before/after JSON compared literally.
2. `Migration_V5ToV6_GiftAtEveryLevel` — `[TestCase]`s over §4's table: `100→20`, `63→12`, `50→10`,
   `7→1`, `3→0`, `-1→0`, `250→20`; and `GiftFor(int.MaxValue) == MaxGiftCash == 20`.
3. `Migration_V5ToV6_GiftAddsToCashAndNeverReplaces` — `cash: 342`, `energy: 100` ⇒ `cash == 362`;
   `cash: 0`, `energy: 0` ⇒ `cash == 0` and **no** warning emitted.
4. `Migration_V5ToV6_LastBillDayIsCurrentDay` — `clockTotalTicks: 243`, envelope `ticksPerGameDay: 8`
   ⇒ `lastBillDay == 30`; envelope `ticksPerGameDay: 0` ⇒ falls back to 8 ⇒ still `30`;
   `clockTotalTicks: 0` ⇒ `0`. **R5's pin.**
5. `Migration_V5ToV6_GiftWarningSurfacesAndCarrierIsStripped` — `LoadResult.Warnings` contains
   `energy-converted-to-cash:20`; `SaveWarnings.TryParseEnergyGift` round-trips it and rejects
   `"unknown-topic-id:x"`; and **`__migrationNotices` is absent from the bound state and from the
   file written by the next `Save`**.
6. `Migration_ChainV0ToV6_EndToEnd` — the §4.7 v0 fixture (SPEC-save-load) loads clean at v6:
   `LoadedFromVersion == 0`, `State.SchemaVersion == 6`, no `energy` anywhere, `claimedMilestoneIds`
   intact, `lastBillDay == 20/8 == 2`, both posts' `budgetTierId == ""` and
   `budgetOutcomeIndex == -1`. **The chain-integrity pin — never delete.**
7. `SaveRoundTrip_V6KeyOrderIsCanonical` — a full v6 state written by `SaveCodec.Write` matches a
   golden string with §2.1/§2.2/§2.3 order exactly, `energy` absent, `hustles` sorted ascending with
   zero-state entries omitted, and reloads field-for-field identical (`Warnings.Count == 0`).
8. `SaveValidation_V6SoftRules` — S17, S18, S20, S22, S23, S24 each fire, repair, and warn with the
   specified strings; the load still returns `Loaded`.
9. `Migration_V5ToV6_UnknownHustleIdSurvivesVerbatim` — a v6 file with `hustles: [{"id":"hustle_ghost",…}]`
   loads with the entry intact and warning `unknown-hustle-id:hustle_ghost` (S19).
10. `Migration_V5ToV6_NotRunForV6File` — a v6 file yields `LoadedFromVersion == 6` and a spy migration
    whose `Migrate` sets a flag leaves it **false**.
11. `Migration_V5ToV6_LeavesEventStateUntouched` — `pendingEventId`, `lastEventTick`,
    `nextPostReachBonusPercent` and `recentEventIds` are byte-identical before and after. *(The events'
    energy deltas are a catalog problem, not a save problem — Spec C §10.)*

Companion, owned by Spec C's list but asserted here too: `MigrationV2ToV3` still writes
`energy: -1` when called directly on a v2 node tree (the re-homed
`Migration_V2ToV3_SetsEnergyUnsetAndBumpsVersion`, Spec C §11.2).

## 8. Implementation order (each step leaves the project compiling and green)

1. `SaveWarnings` (pure) + test 5's parser half. *(nothing wired)*
2. `MigrationV5ToV6` + registration in `SaveMigrations.All` + `CurrentSchemaVersion = 6`, **writing
   the new keys but with the codec still reading `energy`** — i.e. the migration removes the key while
   `SaveCodec` still `Require`s it. **This step is deliberately red on load-a-v5-file** and must be
   paired with step 3 in the same commit; do not gate between them.
3. `SaveCodec`: drop the `energy` write and its `RequireInt`; add the 7 scalars, `hustles`, and the 3
   post keys in canonical order. + tests 1, 2, 3, 4, 7, 10, 11.
4. `SaveService.Load`: drain and strip `__migrationNotices` between the migration loop and
   `SaveCodec.Read`. + tests 5, 6.
5. Soft rules S17–S24 in the validation pass. + tests 8, 9.
6. Hand back to Spec C §13 step 3 (the `GameState.Energy` field deletion), which is only compilable
   once step 3 above has landed.

## 9. FLAGS — for orchestrator ruling

1. **F-D1 — R5 adopted: `lastBillDay = currentDay`.** Existing players get a fresh grace week. The
   alternative (`lastBillDay = 0`) bills a day-30 save at its very next midnight; I judge that a worse
   first impression than a week of quiet. Reversal is one literal.
2. **F-D2 — the gift toast rides `LoadResult.Warnings`, not a save key** (§5). Cheapest option;
   the cost is that killing the app between load and toast loses the joke (never the money).
   Alternative — a persisted `pendingMigrationGiftCash` — is ~20 lines and one schema key.
3. **F-D3 — the `__migrationNotices` carrier key** is a new (single-frame, stripped-before-binding)
   concept in the save pipeline. It is the only way for a node-tree migration to talk to `LoadResult`
   without changing the `ISaveMigration` interface. The alternative is
   `JsonValue Migrate(JsonValue root, IList<string> notices)` — a signature change rippling through all
   six migrations. Recommend the carrier; flagging because it is a pipeline concept, not a schema one.
4. **F-D4 — gift ceiling $20** (`banked / 5`). §4.1 shows it cannot buy a budget tier, clear a bill,
   or skip a shift. If the human wants it to *feel* like more, `banked / 4` → max $25 buys exactly one
   Standard post, which is the next defensible stop. Do not go past `banked / 3` ($33) — that starts
   funding Premium.
5. **F-D5 — every new key is `TryGet`, none is `Require`.** Consequence: a hand-truncated v6 file
   silently forgives debt and resets the hustle ladder rather than failing loud. Deliberate, per house
   rule §6.1 (`Require` is for entitlement/money-class data only, and arrears is neither).
6. **F-D6 — Spec B's `hustleDayIndex` is deleted from the schema** by ruling R4 (Spec C §5.4). Spec B's
   key count is 6, not 7. Restated here because Spec B's own §5 table still lists it.
7. **F-D7 — the migration is not idempotent by structure, only by guard.** Every write is `if (!has)`
   and `energy` removal is a no-op when absent, so a double-run is harmless — but the **gift would
   double-pay** if `energy` were somehow re-present. It cannot be (the codec never writes it again),
   and test 10 pins that no migration runs for a v6 file. Recorded so nobody "improves" it.

## 10. Out of scope

Cloud saves · multiple slots · encryption · save compaction / post pruning (`GameState.Posts` is still
unbounded — see Spec C §7.3's 180-posts-per-hour figure) · a "delete save" UI · migrating the event
catalog's energy deltas (Spec C §10 — a data question, and one for the human) · any v7 planning.

---
SPEC END (D)
