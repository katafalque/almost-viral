# SPEC: Save/Load v1 — local JSON persistence

*Spec for `PLAN-save-load.md` Phase 1, authored by unity-game-architect 2026-08-22 (orchestrator-saved verbatim; architect has no Write). Target: `Game.Core` (`Game.Core.Saves` namespace) + thin `Game.Presentation` adapter. Read against the real code as of 2026-08-22 (106 EditMode tests green).*

---

## 1. Goal

Player progress — followers, seed, post history with live like-curves, and clock position — survives app kill, backgrounding, and editor play-mode restart. The save is a human-readable JSON file in `Application.persistentDataPath`, written atomically, versioned from day one with a working migration pipeline, and resilient to corruption (back up the evidence, start fresh, never crash). Zero change to simulation behaviour: determinism, the like curve, and all 106 existing tests are untouched.

---

## 2. Findings from the existing code (constraints the implementer must respect)

| Finding | Consequence for this spec |
|---|---|
| `GameState` (`Assets/_Game/Scripts/Core/GameState.cs`) has exactly 7 fields incl. a redundant `SchemaVersion` | Envelope is authoritative; the POCO field is not written, only set on load (§4.4) |
| `ContentPiece.TickLikes` is 112 ints (14 days × 8 ticks) and is a **pure function** of `DailyLikes` via `LikeCurve.SplitTicks` | Not saved; recomputed on load (§5.2) |
| `ContentPiece.IsComplete` is a computed property hardcoding 14 | Not saved |
| `GameClock.TotalTicks` has a **private setter** and starts at 0 | Requires one additive method `RestoreTo(int)` (§7.1). Without it, restored posts have negative `age` in `PostSimulator.OnTicked` and **never tick again** — this is the single load-blocking defect in the current code |
| `DeterministicRng` carries **no persistent state**: every post's stream is derived fresh from `(state.Seed, postIndex)` in `SimulationFacade.PublishPost` | Nothing RNG-related needs saving. Round-tripping `Seed` + `NextPostIndex` exactly is *sufficient* for bit-identical future scores, including `ScorePreviewCalculator.Peek` |
| **No event bus exists.** Grep for `EventBus\|IEvent\|Publish(` across `Assets/_Game` → zero matches. The project uses plain C# events (`SimulationFacade`, ViewModels) | Autosave triggers hang off `SimulationFacade` events, not a new static bus (§8). Deviation from the plan's wording — flagged in §13 |
| `Game.Core.asmdef` has `noEngineReferences: true`, `references: []`; `Packages/manifest.json` has **no** Newtonsoft/System.Text.Json | Hand-rolled JSON in Core (§3). `System.IO` and `System.Globalization` are BCL and **are** available under `noEngineReferences` — only `UnityEngine.*` is excluded |
| `UIRootController` builds feed cards **only** in `OnPostPublished`, and looks up `TopicAssetsById[piece.TopicId]` with the **indexer** | Loading needs a feed-rebuild pass and a `TryGetValue` fallback, or a renamed topic asset throws `KeyNotFoundException` (§9.3) |
| `HomeViewModel.AddPost` does `_feed.Insert(0, vm)` | Rebuild must iterate **ascending** `PostIndex` so newest lands on top |
| `GameBootstrap.Awake` constructs the fresh `GameState` inline | That block becomes `CreateFreshState()`; load-on-boot chooses between it and the loaded state (§7.2) |

---

## 3. Serialization approach (decision + justification)

**Decision: a hand-rolled, reflection-free JSON reader/writer inside `Game.Core.Saves.Json`.**

Rejected alternatives:
- `UnityEngine.JsonUtility` — unavailable under `noEngineReferences`, and it cannot round-trip `double` precisely nor represent a node tree for migration.
- `com.unity.nuget.newtonsoft-json` — requires editing `Packages/manifest.json`, which the plan forbids ("do not touch project settings"), and pulls a 600 KB dependency for a 6-field schema.
- `System.Text.Json` — not shipped in Unity's .NET Standard 2.1 profile.

Why hand-rolled is low-risk here: we own **both** ends, the schema is a closed set of `int`, `long`, `double`, `string`, `int[]`, `List<string>`, `List<ContentPiece>`; and migration *requires* a generic node tree anyway (you must read `schemaVersion` before you can bind the body). The parser's failure mode is exactly the corruption path we must build regardless.

**Types (all in `Game.Core.Saves.Json`):**

```csharp
public enum JsonKind { Null, Bool, Number, String, Array, Object }

public sealed class JsonValue
{
    public JsonKind Kind { get; }
    public static JsonValue Object();                 // ordered: preserves insertion order
    public static JsonValue Array();
    public static JsonValue Str(string v);
    public static JsonValue Num(double v);
    public static JsonValue Int(long v);              // written without a decimal point
    public static JsonValue Bool(bool v);
    public static JsonValue Null { get; }

    public bool TryGet(string key, out JsonValue v);  // Object only
    public JsonValue this[string key] { get; set; }   // Object; setter appends if absent
    public bool Remove(string key);
    public bool Rename(string from, string to);       // preserves position; false if absent
    public IReadOnlyList<JsonValue> Items { get; }    // Array
    public void Add(JsonValue v);                     // Array
    public IReadOnlyList<string> Keys { get; }

    public int AsInt();       // throws SaveFormatException if non-integral or out of Int32 range
    public long AsLong();
    public double AsDouble();
    public string AsString();
    public bool AsBool();
}

public static class JsonParser { public static JsonValue Parse(string text); }   // throws SaveFormatException
public static class JsonWriter { public static string Write(JsonValue root, bool pretty); }

public sealed class SaveFormatException : Exception
{
    public SaveFormatException(string message, int lineNumber = 0, int column = 0);
}
```

Non-negotiable formatting rules (tests depend on them):
- Objects preserve **insertion order** (use a `List<KeyValuePair<string, JsonValue>>` + index dictionary, not `Dictionary<,>`).
- Numbers: integers via `long.ToString(CultureInfo.InvariantCulture)`; doubles via `ToString("R", CultureInfo.InvariantCulture)`. Parse with `double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture)`.
- Strings escape `"` `\` `\b \f \n \r \t` and all chars `< 0x20` as `\u00XX`. Parse handles `\uXXXX`.
- Pretty mode: 2-space indent, **`\n` only** (never `Environment.NewLine`), no trailing newline at EOF, `": "` after keys.
- Empty array → `[]` on one line. Non-empty `int[]` → one element per line (accepted verbosity; keeps diffs readable).
- Parser rejects: trailing commas, comments, `NaN`/`Infinity`, unquoted keys, single quotes, trailing non-whitespace after the root value.

---

## 4. Save schema v1

### 4.1 File locations

| Role | Path |
|---|---|
| Save | `<persistentDataPath>/savegame.json` |
| Temp (write target) | `<persistentDataPath>/savegame.json.tmp` |
| Backup (corruption evidence) | `<persistentDataPath>/savegame.json.bak` |

Single slot. `.bak` is a **single slot too** — a second corruption overwrites the first backup, with a warning. (Timestamped backups grow unbounded on a phone; rejected.)

### 4.2 Envelope

| Key | Type | Meaning |
|---|---|---|
| `schemaVersion` | int | `1`. Absent ⇒ treated as version **0**. |
| `savedAtUnixMs` | long | UTC ms at write time. **Written but never read in v1** — deliberate forward-compat for the offline-catch-up plan, so that feature needs no v1→v2 migration. `0` = unknown. |
| `ticksPerGameDay` | int | `BalanceConfig.TicksPerGameDay` at write time. Validation-only. `0` = unknown (v0 migrations emit 0). |
| `state` | object | The `GameState` body (§4.3). |

### 4.3 `state` body (mirrors `GameState`, camelCase, fixed key order)

| Key | Type | Source | Notes |
|---|---|---|---|
| `seed` | int | `GameState.Seed` | Must round-trip exactly — determinism depends on it |
| `followers` | int | `GameState.Followers` | ≥ 0 |
| `nextPostIndex` | int | `GameState.NextPostIndex` | ≥ 0; must exceed every `postIndex` |
| `clockTotalTicks` | int | `GameState.ClockTotalTicks` | ≥ 0 |
| `recentTopicIds` | string[] | `GameState.RecentTopicIds` | Most-recent-first, trimmed to `cfg.TopicHistoryLength` on load |
| `posts` | object[] | `GameState.Posts` | Ascending `postIndex` on write |

### 4.4 `posts[]` element (mirrors `ContentPiece`, fixed key order)

| Key | Type | Notes |
|---|---|---|
| `postIndex` | int | Unique within the array |
| `topicId` | string | **Stable string id only** — never SO name, path, GUID, or index |
| `creativity` / `freshness` / `visuals` | int | 1..10 |
| `scoreSum` | int | Written as stored (not recomputed) |
| `rngFactor` | double | `"R"` format |
| `publishTickAbsolute` | int | |
| `totalLikesTarget` | int | |
| `dailyLikes` | int[] | Length = `cfg.PostLifetimeDays` (14) |
| `likesSoFar` | int | |
| `followersGained` | int | |
| `pendingFollowerFraction` | double | `"R"` format; `[0, 1)` |
| `daysCompleted` | int | `[0, dailyLikes.Length]` |

**Not present in `posts[]`:** `tickLikes` (derived), `isComplete` (computed property).

### 4.5 Deliberately NOT saved (complete list)

1. `GameClock._accumulatedSeconds` — sub-tick remainder, worst case 0.625 s of real time (5 s/day ÷ 8 ticks). Not worth a field.
2. `GameClock.IsPaused`, `GameClock.Speed` — transient; no speed UI exists yet.
3. `ContentPiece.TickLikes` — derived, `SplitTicks(dailyLikes, cfg.TicksPerGameDay)`; ~112 of the ~126 ints per post. Omitting it shrinks the file ~85 % and keeps it readable.
4. `ContentPiece.IsComplete` — computed property.
5. `GameState.SchemaVersion` field — envelope wins; loader assigns `CurrentSchemaVersion` after binding. (Redundant field left in place: removing it is a sim-file edit the plan forbids. Cleanup candidate.)
6. Everything from `BalanceConfig`, `CreatorProfile`, `TopicDef` — design data owned by ScriptableObjects. A save must never pin balance values.
7. Topic display data (`DisplayName`, `Icon`, `AccentColor`, `AudienceScale`, `FreshnessResistance`) — only the id crosses the boundary. This is what makes reorder/rename survival work.
8. All ViewModels — `HomeViewModel`, `HudViewModel`, `PostCardViewModel`, `TopicSelectViewModel`, `CreatingViewModel`, `ScorePreviewViewModel`. Rebuilt from `GameState`.
9. `FlowStateMachine` current state / `ScreenKind` — the game **always resumes at Home**.
10. `UIRootController.PendingTopicId` and `PendingScores` — mid-Create scratch. Safe to drop: `NextPostIndex` was not incremented, so re-entering the flow re-derives the identical peek from `ScorePreviewCalculator.Peek`.
11. `AmbientStateMachine` state, night flag, waypoint, `Flipbook` frame timers — cosmetic, driven by device local time.
12. Pools (`ObjectPool`, `FxSpritePool`, `HeartBurstPool`) and in-flight `AnimatedCounter` tweens.
13. `PostSimulator._order` — rebuilt by `RegisterPost` in the `SimulationFacade` ctor.
14. `UIRootController._activePostCount` — recomputed as `count(!piece.IsComplete)`.
15. Any RNG state — none exists by design (`DeterministicRng` is a value type constructed per publish).

### 4.6 Worked example — v1 payload (canonical fixture, use verbatim in tests)

Player: seed 12345, 137 followers, 3 posts issued (indices 0 and 1 retained), clock at tick 41. `dailyLikes` arrays below are the **exact** `LargestRemainder.Split` output for the default `CurveWeightsPerMille` — verify against them.

```json
{
  "schemaVersion": 1,
  "savedAtUnixMs": 1755878400000,
  "ticksPerGameDay": 8,
  "state": {
    "seed": 12345,
    "followers": 137,
    "nextPostIndex": 2,
    "clockTotalTicks": 41,
    "recentTopicIds": ["fitness", "gaming", "gaming"],
    "posts": [
      {
        "postIndex": 0,
        "topicId": "gaming",
        "creativity": 7,
        "freshness": 10,
        "visuals": 6,
        "scoreSum": 23,
        "rngFactor": 0.9612345678901234,
        "publishTickAbsolute": 12,
        "totalLikesTarget": 412,
        "dailyLikes": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],
        "likesSoFar": 296,
        "followersGained": 22,
        "pendingFollowerFraction": 0.4218750000000001,
        "daysCompleted": 3
      },
      {
        "postIndex": 1,
        "topicId": "fitness",
        "creativity": 6,
        "freshness": 6,
        "visuals": 8,
        "scoreSum": 20,
        "rngFactor": 1.0453210987654321,
        "publishTickAbsolute": 33,
        "totalLikesTarget": 158,
        "dailyLikes": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],
        "likesSoFar": 33,
        "followersGained": 3,
        "pendingFollowerFraction": 0.7999999999999999,
        "daysCompleted": 1
      }
    ]
  }
}
```

Cross-checks the implementer can assert (these are exact, not illustrative):
- `sum(post0.dailyLikes) == 412`, `sum(post1.dailyLikes) == 158`.
- post 0: `age = 41 − 12 = 29` ticks = 3 full days + 5 ticks. `sum(days 0..2) = 266`; day 3 (45 likes) splits to `[6,6,6,6,6,5,5,5]`, first 5 ticks = 30 ⇒ `likesSoFar = 296`, `daysCompleted = 3`. ✔
- post 1: `age = 41 − 33 = 8` ticks = exactly 1 day ⇒ `likesSoFar = 33`, `daysCompleted = 1`. ✔
- `followersGained` / `pendingFollowerFraction` are illustrative (they depend on the evolving follower count); the two odd-looking doubles are chosen deliberately to prove `"R"` round-trip.

*Note the mismatch on purpose:* `nextPostIndex` is `2` here so the fixture is internally valid. The `3` case is exercised separately by Test 12.

### 4.7 Worked example — fabricated v0 fixture (the migration test input)

v0 is defined (retroactively, for this project) as the pre-versioning shape: **no envelope, no `schemaVersion`, `topic` instead of `topicId`, inline `tickLikes`, no `recentTopicIds`, no `pendingFollowerFraction`.** Posts are deliberately stored out of order to prove the history reconstruction sorts.

```json
{
  "seed": 777,
  "followers": 90,
  "nextPostIndex": 2,
  "clockTotalTicks": 20,
  "posts": [
    {
      "postIndex": 1,
      "topic": "cooking",
      "creativity": 5,
      "freshness": 9,
      "visuals": 5,
      "scoreSum": 19,
      "rngFactor": 1.0,
      "publishTickAbsolute": 12,
      "totalLikesTarget": 158,
      "dailyLikes": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],
      "tickLikes": [0, 0, "... 112 integers total, all zero ..."],
      "likesSoFar": 33,
      "followersGained": 2,
      "daysCompleted": 1
    },
    {
      "postIndex": 0,
      "topic": "gaming",
      "creativity": 7,
      "freshness": 10,
      "visuals": 6,
      "scoreSum": 23,
      "rngFactor": 0.96,
      "publishTickAbsolute": 0,
      "totalLikesTarget": 412,
      "dailyLikes": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],
      "tickLikes": [0, 0, "... 112 integers total, all zero ..."],
      "likesSoFar": 405,
      "followersGained": 30,
      "daysCompleted": 14
    }
  ]
}
```

The `tickLikes` arrays in the fixture are **112 literal zeros each** (the migration discards them; zeros make the "was it really discarded?" assertion unambiguous — after load they must be the real non-zero recomputed split).

Expected v1 result of migrating this fixture:
```
schemaVersion   = 1
savedAtUnixMs   = 0
ticksPerGameDay = 0            (unknown at migration time — validation skips the S5 check)
state.recentTopicIds = ["cooking", "gaming"]     (descending postIndex: 1 then 0)
posts[*].topicId exists; posts[*].topic removed; posts[*].tickLikes removed
posts[*].pendingFollowerFraction == 0.0
```

---

## 5. Core API

Namespace `Game.Core.Saves`. All files under `Assets/_Game/Scripts/Core/Saves/`.

### 5.1 Contracts

```csharp
public enum SaveLoadOutcome
{
    Loaded,                     // GameState non-null and valid
    NoSaveFound,                // first run — caller creates a fresh state
    RecoveredFromCorruption,    // unreadable/malformed/hard-invalid; .bak written
    RecoveredFromFutureVersion, // schemaVersion > CurrentSchemaVersion; .bak written
}

public sealed class LoadResult
{
    public SaveLoadOutcome Outcome { get; }
    public GameState State { get; }                        // null unless Outcome == Loaded
    public int LoadedFromVersion { get; }                  // version found in the file; -1 if none
    public IReadOnlyList<string> Warnings { get; }         // never null; empty on a clean load
    public string BackupPath { get; }                      // null unless a .bak was written
    public string FailureDetail { get; }                   // null unless recovery occurred
}

/// <summary>Where the bytes live. Implemented by FileSaveFileStore (Core, System.IO)
/// and by InMemorySaveFileStore (Game.Tests).</summary>
public interface ISaveFileStore
{
    bool Exists();
    string Read();                      // throws IOException on failure
    void WriteAtomic(string contents);  // temp file + rename; throws IOException on failure
    string MoveToBackup();              // moves save -> .bak, returns backup path; null if no save existed
    string DisplayPath { get; }         // for logs only
}

public interface ISaveService
{
    bool HasSave { get; }
    void Save(GameState state);
    LoadResult Load(BalanceConfig cfg, IReadOnlyCollection<string> knownTopicIds); // knownTopicIds may be null => skip topic checks
}

public interface ISaveMigration
{
    int FromVersion { get; }                  // migrates FromVersion -> FromVersion + 1
    JsonValue Migrate(JsonValue root);        // operates on the parsed node tree; may return a new root
}
```

### 5.2 Implementations

```csharp
public sealed class SaveService : ISaveService
{
    public const int CurrentSchemaVersion = 1;

    public SaveService(ISaveFileStore store,
                       Func<long> nowUnixMs = null,                    // default: () => 0  (tests inject a constant)
                       IReadOnlyList<ISaveMigration> migrations = null); // default: SaveMigrations.All

    public event Action<int> Saved;   // characters written; used by Phase-3 verification logging
}

public static class SaveMigrations
{
    public static IReadOnlyList<ISaveMigration> All { get; }   // { new MigrationV0ToV1() }
}

public sealed class MigrationV0ToV1 : ISaveMigration { public int FromVersion => 0; ... }

public sealed class SaveEnvelope
{
    public int SchemaVersion;
    public long SavedAtUnixMs;
    public int TicksPerGameDay;
    public GameState State;
}

/// <summary>Explicit, reflection-free GameState <-> JsonValue mapping. Key order per §4.</summary>
public static class SaveCodec
{
    public static JsonValue Write(SaveEnvelope env);
    public static SaveEnvelope Read(JsonValue root);   // throws SaveFormatException on hard-invalid shape
}

/// <summary>System.IO-backed store. Absolute path supplied by the Presentation adapter.
/// Uses System.IO only — no UnityEngine — so Game.Core stays engine-free.</summary>
public sealed class FileSaveFileStore : ISaveFileStore
{
    public FileSaveFileStore(string absoluteFilePath);
}
```

`TickLikes` rehydration and validation live inside `SaveService.Load` so a partially-built `GameState` can never escape:

```
foreach piece in state.Posts:
    piece.TickLikes = LikeCurve.SplitTicks(piece.DailyLikes, cfg.TicksPerGameDay)
```

**Atomic write** (`FileSaveFileStore.WriteAtomic`), pseudocode:
```
Directory.CreateDirectory(dirOf(path))
using fs = new FileStream(path + ".tmp", Create, Write, None):
    write UTF8 bytes, NO BOM
    fs.Flush(flushToDisk: true)
try   File.Move(tmp, path, overwrite: true)      // rename(2) on Unix — atomic
catch (PlatformNotSupportedException or IOException):
    if File.Exists(path): File.Delete(path)
    File.Move(tmp, path)                          // fallback, small non-atomic window
finally: if File.Exists(tmp): File.Delete(tmp)    // best effort, swallow
```

`MoveToBackup()` **moves** (does not copy) `savegame.json` → `savegame.json.bak`, overwriting any existing `.bak`. After the move the save file no longer exists, so the next `Exists()` naturally yields the clean first-run path.

---

## 6. Load pipeline, migration, validation, corruption

### 6.1 Pipeline (`SaveService.Load`)

```
1. if !store.Exists()            -> LoadResult(NoSaveFound, version -1)
2. text = store.Read()           -- IOException  -> CORRUPTION(reason "io: <msg>")
3. root = JsonParser.Parse(text) -- SaveFormatException -> CORRUPTION(reason "parse: <msg>")
4. version = root has "schemaVersion" ? root["schemaVersion"].AsInt() : 0
   (non-integral / non-number   -> CORRUPTION(reason "bad schemaVersion"))
5. if version > CurrentSchemaVersion -> FUTURE_VERSION
6. while version < CurrentSchemaVersion:
       m = migrations.FirstOrDefault(x => x.FromVersion == version)
       if m == null -> CORRUPTION(reason "no migration from v{version}")
       root = m.Migrate(root)          -- any exception -> CORRUPTION(reason "migration v{n}->v{n+1}: <msg>")
       version++
7. env = SaveCodec.Read(root)          -- SaveFormatException -> CORRUPTION(reason "bind: <msg>")
8. hard-validate (§6.3 H1..H8)         -- any failure -> CORRUPTION(reason "invalid: <rule>")
9. soft-validate + repair (§6.3 S1..S8) -> collect warnings
10. rehydrate TickLikes; env.State.SchemaVersion = CurrentSchemaVersion
11. -> LoadResult(Loaded, env.State, LoadedFromVersion = original version, warnings)
```

`CORRUPTION(reason)` and `FUTURE_VERSION` both do:
```
backupPath = store.MoveToBackup()
return LoadResult(RecoveredFromCorruption | RecoveredFromFutureVersion,
                  State: null, BackupPath: backupPath, FailureDetail: reason)
```
`Load` **never throws.** Every failure path is a `LoadResult`. This is the contract; Test 16 asserts it against three distinct garbage inputs.

Rationale for backing up a *future*-version file: if we left it in place, the first autosave would overwrite a newer save with older data. Backing it up preserves the evidence and satisfies "never silently overwrite".

### 6.2 Migration design

Migrations operate on the **parsed node tree**, never on typed objects — so a v0 shape that cannot bind to today's `GameState` is still migratable. Each `ISaveMigration` bumps exactly one version. `SaveMigrations.All` is ordered but looked up by `FromVersion`, so gaps fail loudly (step 6 above) rather than silently skipping.

`MigrationV0ToV1.Migrate(root)`, in order:
1. `state = root` (v0 root *is* the state). Build `newRoot = { schemaVersion: 1, savedAtUnixMs: 0, ticksPerGameDay: 0, state: state }`.
2. For each element of `state["posts"]`: `Rename("topic", "topicId")`; `Remove("tickLikes")`; if `pendingFollowerFraction` absent, set `Num(0.0)`.
3. If `state` has no `recentTopicIds`: build it from `posts` sorted by **descending `postIndex`**, taking each post's `topicId`; assign the array. (Reconstructing rather than resetting preserves the freshness-fatigue curve across the migration.) Trimming to `cfg.TopicHistoryLength` happens later at load-time normalization (S8), so the migration stays config-free.
4. Return `newRoot`.

### 6.3 Validation rules

**HARD — trigger the corruption path:**

| # | Rule |
|---|---|
| H1 | JSON unparseable |
| H2 | Root not an object, or `state` missing / not an object |
| H3 | `schemaVersion` present but not an integer |
| H4 | After migration, version ≠ `CurrentSchemaVersion` |
| H5 | A post is missing `topicId` (null/absent) or `dailyLikes` (null/absent/not an array) |
| H6 | A post has `dailyLikes.Length < cfg.PostLifetimeDays` (would `IndexOutOfRange` in `PostSimulator`) |
| H7 | Duplicate `postIndex` values within `posts` |
| H8 | `followers < 0`, `nextPostIndex < 0`, or `clockTotalTicks < 0` |

**SOFT — warn (and repair where noted), load proceeds:**

| # | Rule | Repair | Warning string |
|---|---|---|---|
| S1 | Post `topicId` not in `knownTopicIds` | none — id kept verbatim | `unknown-topic-id:{id}@post{n}` |
| S2 | Entry in `recentTopicIds` not in `knownTopicIds` | none — kept | `unknown-topic-id-in-history:{id}` |
| S3 | `dailyLikes.Length > cfg.PostLifetimeDays` | none (`PostSimulator` never reads past `lifetimeTicks`) | `daily-likes-too-long@post{n}` |
| S4 | `nextPostIndex <= max(postIndex)` | set to `max(postIndex)+1` | `next-post-index-repaired:{old}->{new}` |
| S5 | file `ticksPerGameDay` ≠ 0 and ≠ `cfg.TicksPerGameDay` | none; `TickLikes` recomputed with the **current** cfg | `ticks-per-day-changed:{file}->{cfg}` |
| S6 | `daysCompleted` outside `[0, dailyLikes.Length]` | clamp | `days-completed-clamped@post{n}` |
| S7 | `savedAtUnixMs` absent or 0 | set 0 | `saved-at-unknown` |
| S8 | `recentTopicIds.Count > cfg.TopicHistoryLength` | trim tail | `history-trimmed:{old}->{new}` |

S1 is the "missing-topic-id" answer: **retain the post, warn, and make Presentation degrade gracefully** (§9.3). Dropping the post would silently destroy player history — rejected.

---

## 7. Required Core changes (minimal, additive)

The plan says "do not modify existing sim logic beyond Phase 3 integration points". Exactly two additive changes are required; both leave existing behaviour and all 106 tests byte-identical.

**7.1 `GameClock.RestoreTo(int totalTicks)`**
```csharp
/// <summary>Places the clock at a saved absolute tick. Fires no events. Must be called
/// before any Advance(); throws InvalidOperationException if TotalTicks != 0.
/// Throws ArgumentOutOfRangeException if totalTicks < 0.</summary>
public void RestoreTo(int totalTicks)
```
Sets `TotalTicks = totalTicks`. Leaves `_accumulatedSeconds` at 0. **Without this the feature does not work** — `PostSimulator.OnTicked` computes `age = absoluteTick − piece.PublishTickAbsolute`, and a clock reset to 0 makes every restored post's age negative forever.

**7.2 `SimulationFacade` ctor — one line**, immediately after `_clock = new GameClock(...)` and before `_simulator` is constructed:
```csharp
if (state.ClockTotalTicks > 0) _clock.RestoreTo(state.ClockTotalTicks);
```
Doing it inside the ctor (rather than letting callers remember) makes the invariant unforgettable. Fresh states have `ClockTotalTicks == 0`, so every existing test is unaffected.

---

## 8. Autosave triggers

There is **no event bus** in this project (§2). Autosave hangs off the existing plain-C# `SimulationFacade` events — that *is* this project's event pattern, and introducing a static `EventBus` for three call sites would violate "no premature patterns".

Owner: a new `Game.Presentation.SaveController : MonoBehaviour`, sitting alongside `GameBootstrap` on the same GameObject.

| # | Trigger | Source | Throttled? |
|---|---|---|---|
| T1 | Post published | `SimulationFacade.PostPublished` | yes |
| T2 | Every N game days | `SimulationFacade.DayAdvanced`, when `absoluteDay % N == 0` | yes |
| T3 | App backgrounded | `OnApplicationPause(true)` | **no — always writes** |
| T4 | App quit / play-mode stop | `OnApplicationQuit()` | **no — always writes** |

- `N = 7` (serialized `[SerializeField] private int _autosaveEveryNDays = 7`). Justification: a game day is 5 real seconds, so N=1 would write every 5 s; N=7 ≈ every 35 s of play.
- Throttle: `[SerializeField] private float _minSecondsBetweenAutosaves = 2f`, measured on `Time.unscaledTime`. Prevents a double write when a publish coincides with a day boundary. T3/T4 bypass it — those are the last chance to persist.
- `OnApplicationFocus` is deliberately **excluded**: redundant with pause on mobile, noisy in the editor.
- Every `Save` call is wrapped in try/catch. An `IOException` becomes one `Debug.LogWarning` — a failed save must never interrupt play.

---

## 9. Presentation integration (Phase 3 contract)

**9.1 Path adapter.** `SaveController` (or `GameBootstrap`) constructs:
```
new FileSaveFileStore(Path.Combine(Application.persistentDataPath, "savegame.json"))
new SaveService(store, () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
```
`Application.persistentDataPath` is the **only** Unity API in the save path.

**9.2 Load-on-boot (`GameBootstrap.Awake`, replacing the inline state construction):**
```
1. Profile / Config / topicDefs                       (unchanged)
2. knownTopicIds = topicDefs.Select(t => t.Id)
3. result = SaveService.Load(Config, knownTopicIds)
4. state = result.Outcome == Loaded ? result.State : CreateFreshState()
   CreateFreshState() == today's code: new GameState { Seed = _seed, Followers = Profile.StartingFollowers }
5. Facade = new SimulationFacade(state, Config, Profile, topicDefs)   -- clock restored inside (§7.2)
6. if result.Outcome != Loaded:
       Debug.LogWarning($"[Save] {result.Outcome}: {result.FailureDetail}; backup at {result.BackupPath}")
   foreach w in result.Warnings: Debug.LogWarning($"[Save] {w}")
```
First-run detection is `Outcome == NoSaveFound`. There is no separate "is first run" flag and no attempt to distinguish "never played" from "wiped" — both are a fresh state.

**9.3 Feed rebuild (`UIRootController.Start`, after `BindFacadeEvents()`):**
- Selection: **all posts with `!IsComplete`, plus the 20 most-recent posts by `postIndex`** (union, deduped). Prevents rebuilding a 200-card feed on boot.
- Iterate the selection in **ascending `postIndex`** (because `HomeViewModel.AddPost` inserts at index 0).
- Per post, in this exact order: build the `PostCardViewModel` → hydrate it (`ApplyLikesTick(0, piece.LikesSoFar)`, `ApplyDayAdvanced(piece.DaysCompleted)`, and `ApplyCompleted()` if complete) → **then** `Home.AddPost(vm)`. Hydrating before `AddPost` means the VM has no subscribers yet, so no phantom heart-burst fires for the synthetic `LikesTicked(0)`.
- `_activePostCount = count(!piece.IsComplete)` across **all** posts (not just the rebuilt subset); then `Hud.SetActivePostCount`.
- **Topic lookup must become defensive.** `UIRootController.OnPostPublished` and the rebuild path both currently do `TopicAssetsById[piece.TopicId]`; switch to `TryGetValue` with a fallback VM (`TopicName = piece.TopicId`, `TopicIcon = null`, `AccentColor = Color.gray`). Without this, one renamed topic asset throws `KeyNotFoundException` on boot.
- Flow always starts at `HomeFlowState` (unchanged).

---

## 10. Test cases (Game.Tests, EditMode)

New fixtures: `SaveRoundTripTests`, `SaveMigrationTests`, `SaveCorruptionTests`, `SaveValidationTests`, `JsonCodecTests`, `SaveIntegrationTests`. Test double `InMemorySaveFileStore : ISaveFileStore` lives in **Game.Tests** (backed by a `string` field + an injectable `ThrowOnRead` flag), so no test-only type ships in `Game.Core`.

| # | Name | Input | Expected |
|---|---|---|---|
| 1 | `Save_ThenLoad_RoundTripsEveryFieldExactly` | The §4.6 state built as objects; `Save` → `Load` on an `InMemorySaveFileStore` | `Outcome == Loaded`; `Seed==12345`, `Followers==137`, `NextPostIndex==2`, `ClockTotalTicks==41`; `RecentTopicIds` sequence-equal `["fitness","gaming","gaming"]`; `Posts.Count==2`; every scalar field equal; `Posts[0].RngFactor` **exactly** `0.9612345678901234` (`Assert.AreEqual(a,b)` with no delta); `Posts[1].PendingFollowerFraction` exactly `0.7999999999999999`; `Warnings.Count == 0` |
| 2 | `Save_ProducesExpectedJsonText` | Same state, `nowUnixMs = () => 1755878400000L` | The written string equals the §4.6 payload verbatim (LF newlines, 2-space indent, key order per §4.3/§4.4). Guards formatting drift |
| 3 | `Save_OmitsDerivedFields` | Same state (its `TickLikes` populated, `SchemaVersion` deliberately set to `99`) | Written text contains neither `"tickLikes"` nor `"isComplete"`; the `state` object contains no `"schemaVersion"` key; envelope `schemaVersion == 1` |
| 4 | `Load_RecomputesTickLikesFromDailyLikes` | The §4.6 payload placed in the store | `Posts[0].TickLikes.Length == 112`; sequence-equal to `LikeCurve.SplitTicks(Posts[0].DailyLikes, 8)`; `TickLikes[24..28] == {6,6,6,6,6}` and `TickLikes[29..31] == {5,5,5}` (day-3 split of 45) |
| 5 | `Load_MigratesVersionZeroPayloadToVersionOne` | The §4.7 v0 fixture verbatim | `Outcome == Loaded`; `LoadedFromVersion == 0`; `State.SchemaVersion == 1`; `Seed==777`, `Followers==90`; `Posts[0].TopicId=="gaming"` and `Posts[1].TopicId=="cooking"` (assert by looking up `PostIndex`); `RecentTopicIds` sequence-equal `["cooking","gaming"]`; both posts' `PendingFollowerFraction == 0.0` |
| 6 | `Migration_DiscardsInlineTickLikesAndRecomputes` | Same v0 fixture (its `tickLikes` are 112 zeros) | Post 0's `TickLikes` is **not** all zeros; sequence-equal `SplitTicks([87,111,68,...], 8)`; `TickLikes[0] == 11` (87 over 8 ticks: floors 10, remainder 7 → indices 0..6 get +1 ⇒ `[11,11,11,11,11,11,11,10]`) |
| 7 | `Load_MissingSchemaVersion_TreatedAsVersionZero` | A v0-shaped payload with a single post, no `schemaVersion` key | `Outcome == Loaded`, `LoadedFromVersion == 0`, no corruption, `BackupPath == null` |
| 8 | `Load_CorruptJson_BacksUpAndReportsRecovery` | Store contains `{"schemaVersion":1,"state":{"seed":` (truncated) | `Outcome == RecoveredFromCorruption`; `State == null`; `BackupPath` non-null; `FailureDetail` starts with `"parse:"`; `store.Exists() == false`; the backup content equals the original truncated text byte-for-byte |
| 9 | `Load_FutureVersion_BacksUpAndStartsFresh` | `{"schemaVersion":99,...valid v1 state...}` | `Outcome == RecoveredFromFutureVersion`; `State == null`; `LoadedFromVersion == 99`; `BackupPath` non-null; `FailureDetail` mentions `99`; **no migration is attempted** (assert via a spy migration whose `Migrate` sets a flag — flag stays false) |
| 10 | `Load_UnknownTopicId_KeepsPostAndWarns` | §4.6 payload, `knownTopicIds = {"gaming","fitness"}` changed to `{"gaming"}` | `Outcome == Loaded`; `Posts.Count == 2`; `Posts[1].TopicId == "fitness"` (unchanged); `Warnings` contains `"unknown-topic-id:fitness@post1"`; also contains `"unknown-topic-id-in-history:fitness"` |
| 11 | `Load_NoFile_ReturnsNoSaveFound` | Empty store | `Outcome == NoSaveFound`; `State == null`; `BackupPath == null`; `Warnings.Count == 0`; `HasSave == false` |
| 12 | `Load_NextPostIndexBehindMaxPostIndex_IsRepaired` | §4.6 payload with `"nextPostIndex": 1` (max postIndex is 1) | `Outcome == Loaded`; `State.NextPostIndex == 2`; `Warnings` contains `"next-post-index-repaired:1->2"` |
| 13 | `Load_DuplicatePostIndex_IsCorruption` | §4.6 payload with both posts' `postIndex` set to `0` | `Outcome == RecoveredFromCorruption`; `FailureDetail` contains `"invalid"` and `"postIndex"`; backup written |
| 14 | `Load_DailyLikesShorterThanLifetime_IsCorruption` | §4.6 payload, post 0's `dailyLikes` truncated to 10 entries, `cfg.PostLifetimeDays == 14` | `Outcome == RecoveredFromCorruption`; `FailureDetail` mentions `dailyLikes`; backup written |
| 15 | `Load_TicksPerDayChanged_WarnsAndRecomputesWithCurrentConfig` | §4.6 payload (`ticksPerGameDay: 8`), loaded with a `BalanceConfig` whose `TicksPerGameDay == 4` | `Outcome == Loaded`; `Warnings` contains `"ticks-per-day-changed:8->4"`; `Posts[0].TickLikes.Length == 56` |
| 16 | `Load_NeverThrows_ForAnyGarbageInput` | `[TestCase]`s: `""`, `"null"`, `"[1,2,3]"`, `"{}"`, `" binary"`, `"{\"schemaVersion\":\"one\",\"state\":{}}"` | No exception escapes; every case returns `RecoveredFromCorruption` or `NoSaveFound`; never `Loaded` |
| 17 | `SaveLoadCycle_DoesNotPerturbDeterminism` | Build state A, `PublishPost("gaming")` ×2 on facade A; save; load into a **new** `SimulationFacade` B with the same cfg/profile/topics; then `PublishPost("gaming")` on **both** A and B | B's new post's `Creativity`, `Freshness`, `Visuals`, `RngFactor`, `TotalLikesTarget`, and full `DailyLikes` array are **equal to A's**. Also asserts `ScorePreviewCalculator.Peek` parity is preserved by construction (`Seed` + `NextPostIndex` round-trip) |
| 18 | `RestoredClockAndPosts_ContinueTicking` | Load the §4.6 payload into a fresh `SimulationFacade`; `Advance(cfg.RealSecondsPerTick * 8)` (8 ticks) | `Clock.TotalTicks == 49`; post 0 `daysCompleted == 4`; post 0 `LikesSoFar == 296 + (45−30) + first 5 ticks of day 4 (31 → [4,4,4,4,4,4,4,3], first 5 = 20) == 331`; post 1 `daysCompleted == 2`, `LikesSoFar == 33 + 43 == 76`; `PostDayAdvanced` fired for both |
| 19 | `WriteAtomic_LeavesNoTempFileAndPreservesOldFileOnFailure` | `FileSaveFileStore` against `Path.GetTempPath()`; write A; write B; then attempt a write whose serialization throws mid-way | After the successful writes, `savegame.json` contains B and `savegame.json.tmp` does not exist; after the failing write, `savegame.json` still contains B (unchanged) |
| 20 | `Json_RoundTripsEdgeValues` | `JsonValue` tree containing `""`, `"quote\"back\\slash\nnewline\ttab"`, `"emoji 🎬"`, `0.0`, `-0.0`, `1e-300`, `double.MaxValue`, `int.MinValue`, `[]`, `{}` | `Parse(Write(v))` is structurally equal to `v`; all doubles bit-equal (`BitConverter.DoubleToInt64Bits`); parser rejects `"{a:1}"`, `"[1,]"`, `"{\"a\":NaN}"`, `"{} trailing"` with `SaveFormatException` |

Existing-suite guard for every gate: **106 pre-existing tests remain green and unmodified.**

---

## 11. Implementation order (each step leaves the project compiling)

1. `Game.Core/Saves/Json/` — `JsonKind`, `JsonValue`, `JsonParser`, `JsonWriter`, `SaveFormatException`. Tests 20 first.
2. `SaveEnvelope`, `SaveCodec` (explicit field mapping, key order per §4). Tests 2, 3.
3. `ISaveFileStore`, `FileSaveFileStore`; `InMemorySaveFileStore` in Game.Tests. Test 19.
4. `SaveLoadOutcome`, `LoadResult`, `ISaveService`, `SaveService` — save path + happy load path only. Tests 1, 4, 11.
5. Validation (§6.3) inside `SaveService.Load`. Tests 10, 12, 13, 14, 15.
6. `ISaveMigration`, `SaveMigrations`, `MigrationV0ToV1`; author the v0 fixture as a `const string` in `SaveMigrationTests`. Tests 5, 6, 7.
7. Corruption + future-version paths. Tests 8, 9, 16.
8. `GameClock.RestoreTo` + the one-line `SimulationFacade` ctor call (§7). Tests 17, 18.
   *— Phase 2 gate here: all new tests + 106 existing green, `Game.Core` still `noEngineReferences`, console clean.*
9. `Game.Presentation/Saves/SaveController.cs` + `GameBootstrap` load-on-boot (§9.1, §9.2).
10. `UIRootController` feed rebuild + `TryGetValue` topic fallback (§9.3).
11. Autosave triggers T1–T4 with throttle (§8).
12. Phase-3 editor evidence: play → publish → stop → play → followers/history intact; then overwrite the save with garbage via a script → play → fresh start + `.bak` present with the garbage intact.

---

## 12. Out of scope

Cloud/iCloud saves; multiple slots; encryption or obfuscation; **offline catch-up simulation** (next plan — `savedAtUnixMs` is written now precisely so that plan needs no migration); settings/audio persistence; save-file compaction or post pruning; a settings/"delete save" UI; PlayMode tests.

---

## 13. Skills applied (architect's report)

- **`save-load-serialization`** — took the version-field + migration requirement, "never store a ScriptableObject directly, use an ID" (→ §4.4 `topicId`, §4.5 item 7), "never assume save data exists" (→ `NoSaveFound` as a first-class outcome), and "validate data on load" (→ §6.3). **Diverged** from its `ISaveable`/`SaveManager` reflection-discovery architecture: this game has exactly one aggregate root (`GameState`), so per-object `CaptureState`/`RestoreState` and slot management would be pure ceremony. Also diverged from its `JsonUtility` assumption (impossible under `noEngineReferences`). Its `tdd_first: true` flag drove §10-before-§11.
- **`scriptableobject-architecture`** — its "SO as data container, never persisted state" rule is why the save stores only `topicId` and never `AudienceScale`/`FreshnessResistance`/`DisplayName`/`Icon`, and why `BalanceConfig`/`CreatorProfile` values are excluded entirely (§4.5 items 6–7). Did **not** adopt `GameEventSO` channels for autosave: the project has zero SO event channels today and adding one for three triggers is a new pattern for no gain.
- **`event-bus-system`** — applied its publish/subscribe *discipline* (autosave subscribes to sim events, never polls; every subscription in `OnEnable` has a matching `OnDisable` unsubscribe on `SaveController`). Did **not** introduce its static `EventBus`/`IEvent` types: grep confirms none exist in this project, and the plan's "existing event bus" premise is factually wrong. Using the existing `SimulationFacade` C# events is the cheaper, in-pattern resolution.
- **`automated-unit-testing`** — EditMode-only (all logic is pure C#); `MethodName_Condition_ExpectedResult` naming throughout §10; interface-mocked dependency (`InMemorySaveFileStore`, injected `Func<long> nowUnixMs`) rather than touching disk in most tests; test-only doubles kept in `Game.Tests`, not shipped in `Game.Core`; `[TestCase]` parameterization for Test 16; tests independent, no shared state.

## 14. Open questions / flags (orchestrator rulings 2026-08-22)

1. **No event bus exists** despite the plan's wording — RULING: accepted, use `SimulationFacade` events (conservative, in-pattern). Logged in STATUS.
2. **Two additive Core-file changes** (`GameClock.RestoreTo`, one `SimulationFacade` ctor line) cross the plan's "don't modify sim logic" boundary but are load-blocking-required — RULING: accepted; behaviour-preserving for fresh states, all 106 existing tests must stay untouched and green.
3. **`TickLikes` derived, not saved** — RULING: accepted as spec'd.
4. **Unbounded `GameState.Posts` growth** — logged as future-plan item, not v1.
5. **`GameState.SchemaVersion` redundant** — left in place; cleanup candidate logged.
6. **`savedAtUnixMs` written-not-read** — RULING: accepted (Stage 4 offline catch-up will need it; avoids a migration).
7. **`.bak` single slot** — RULING: accepted.

## 15. Phase-2 addendum (orchestrator, 2026-08-22 — binding for Phase 3)

Spec gaps found and resolved during Phase 2 implementation; these rulings supersede the sections they touch:

1. **Save signature** (supersedes §5.1/§5.2): `ISaveService.Save(GameState)` alone cannot fill the envelope's `ticksPerGameDay`. `SaveService` now has a public overload `Save(GameState, BalanceConfig)`; the interface method forwards with `null` cfg. **Phase 3's `SaveController` MUST call `Save(state, Config)` with the real `BalanceConfig`.**
2. **Canonical "R" doubles** (§4.6): three illustrative doubles corrected to this runtime's actual Mono `ToString("R")` output (`0.42187500000000011`, `1.045321098765432`, `0.79999999999999993`); Test 2's expected literal uses the runtime values.
3. **`-0` parsing**: `JsonParser` special-cases the literal `-0` → `-0.0` (Mono `double.TryParse` doesn't reliably preserve the sign bit).
4. **Array formatting** (§3 prose vs §4.6 fixture contradiction): fixture wins — scalar-only arrays print inline; arrays containing objects/arrays print multi-line.
5. **Atomicity** (§5.2): `File.Move(src, dest, overwrite:true)` doesn't compile on this API profile; `WriteAtomic` uses the spec's documented Delete-then-Move fallback as the only path. Small non-atomic window accepted (Test 19 covers old-file preservation on failure).
6. **Test 1 vs S7**: default `nowUnixMs = () => 0` triggers S7's `saved-at-unknown` warning by design; Test 1 injects a nonzero clock. Ctor default and S7 both unchanged.

## Relevant absolute paths

- Files this spec requires changing: `Assets/_Game/Scripts/Core/GameClock.cs`, `Assets/_Game/Scripts/Core/SimulationFacade.cs`, `Assets/_Game/Scripts/Presentation/GameBootstrap.cs`, `Assets/_Game/Scripts/Presentation/UIRootController.cs`
- New code root: `Assets/_Game/Scripts/Core/Saves/` and `Assets/_Game/Scripts/Presentation/Saves/`
- Key reference files: `Assets/_Game/Scripts/Core/GameState.cs`, `Core/ContentPiece.cs`, `Core/PostSimulator.cs`, `Core/LikeCurve.cs`, `Core/LargestRemainder.cs`, `Core/BalanceConfig.cs`, `Data/TopicSO.cs`, `Presentation/Simulation/ScorePreviewCalculator.cs`
