# SPEC: Identity — player-chosen username (PLAN-content-depth R1, Spec A)

**Status:** ready for implementer. **Assemblies:** `Game.Core` (new pure rules + service), `Game.Data` (1 SO + 1 asset), `Game.Presentation` (1 screen, 2 flow hooks), `Game.Tests`. **Owns the v4→v5 save bump** — Specs B–F add TryGet-defaulted keys to v5 and must NOT bump again.

*(Architect-authored 2026-08-24, orchestrator-saved. Orchestrator flag rulings in SPEC-content-pacing.md §FLAGS — shared flag table for Specs A+B.)*

## 0. Verified facts this is built on
| Fact | Source |
|---|---|
| Top bar renders a **static** `@creator`: `<ui:Label name="handle-label" text="@creator" class="top-bar__handle"/>` | `Assets/_Game/UI/HudBar.uxml:10` |
| `HudBarView` has no handle field ("static — no handle field on HudViewModel") | `Views/HudBarView.cs:8-9` |
| Save chain is v0→v4; `SaveService.CurrentSchemaVersion = 4`; `GameState.SchemaVersion = 4` | `Saves/SaveService.cs:15`, `GameState.cs:27` |
| `MigrationV3ToV4` is config-free and belt-and-braces-writes both new keys | `Saves/MigrationV3ToV4.cs` |
| House rule: `Require*` keys only for entitlement/money-class data; everything else TryGet-defaults | `SPEC-milestones.md §6.1`, `SaveCodec.cs:136-180` |
| Title → New Game → `bootstrap.StartNewGame()` → `SessionStarted` → `EnterGameplay()`; **no facade, no clock, no autosave** exist before that | `SPEC-title-screen.md §1.2`, `GameBootstrap.cs:176-194` |
| `NewGameFactory` has a 2-arg (test-pinned, T10) and a 3-arg (eco) overload — the established way to add fresh-state data without breaking T10 | `NewGameFactory.cs:12-31` |
| `ScreenKind` is append-only; `NavPolicy.ModeFor` is a pure tested table | `SPEC-ui-layout-v2.md §2.1` |

## 1. Goal
The player names themselves in the first thirty seconds and sees that name at the top of every screen for the rest of the game. `@creator` stops being a placeholder and becomes *their* handle — typed at first run, changeable later from Profile but not casually, and filtered so the game never renders something ugly in its own HUD.

## 2. Rules (all pure, all in `Game.Core`)

**Structural** — evaluated in this exact order, first failure wins:
| # | Rule | Rejection |
|---|---|---|
| 1 | Trim leading/trailing whitespace first, then test length ∈ [3, 15] chars | `TooShort` / `TooLong` |
| 2 | Every char ∈ `a–z A–Z 0–9 _ .` | `IllegalCharacter` |
| 3 | First and last char must be a letter or digit | `BadEdge` |
| 4 | No two adjacent separators (`..`, `__`, `._`, `_.`) | `DoubleSeparator` |
| 5 | Normalized form not in blocklist (substring) | `Blocked` |
| 6 | Normalized form not in reserved list (exact) | `Reserved` |

**Normalization** (`UsernameRules.Normalize`) — lowercase → delete every `.` and `_` → leet-fold `0→o 1→i 3→e 4→a 5→s 7→t`. Nothing else (no accent folding: rule 2 already bans non-ASCII).

**Blocklist** (`UsernameBlocklist.asset`, 26 entries, substring match on the normalized form). Authored conservatively — every entry below was checked for false positives:
`fuck shit bitch cunt whore slut dick pussy penis vagina porn rapist nigg fag chink kike tranny retard nazi hitler pedoph molest incest kkk twat wank`

**Deliberately excluded** (documented so nobody "fixes" it later): `ass` (assassin/class/bass/pass), `cock` (peacock/cocktail/hitchcock), `coon` (**tycoon** — this game's own genre), `rape` (grape/drape/scrape), `anal` (analytics/canal/banal), `spic` (spice/spicy), `pedo` (torpedo/pedometer), `sex` (essex/sussex), `kys` (whiskys). Known accepted false positive: `scunthorpe` → Blocked. That trade is correct at this list size.

**Reserved** (exact match on normalized form): `admin moderator mod support staff official system null undefined almostviral`.

**Rename cooldown = 7 in-game days** (`IdentityConfig.RenameCooldownDays = 7`, i.e. `7 × TicksPerGameDay = 56` ticks). Rationale: 7 days is already the game's natural "week" (`TrendConfig.RotationPeriodDays = 7`), so the cooldown reads as one trend cycle; at the Spec-B day length that is ~3.7 real minutes — long enough that renaming is a decision, short enough that a typo is not a punishment. **The first-run set does not start the cooldown** (`LastUsernameChangeTick` stays `-1`), so a player who regrets their very first choice can fix it once, immediately; the first Profile rename starts it.

**No-op rule:** `TryRename(x)` where `x == Username` (ordinal, exact) returns `Unchanged`, mutates nothing, and does **not** consume the cooldown. A case-only edit (`mia`→`Mia`) *is* a real rename and does consume it.

## 3. Data
```
Game.Core:
  IdentityConfig { int RenameCooldownDays = 7;
                   IReadOnlyList<string> Blocklist;      // normalized, lowercase
                   IReadOnlyList<string> Reserved;
                   static IdentityConfig Default(); }    // empty lists; asset supplies content

Game.Data:
  UsernameBlocklistSO  : ScriptableObject { List<string> _blocked; List<string> _reserved; ToCore() }
  Asset: Assets/_Game/Data/UsernameBlocklist.asset       (26 + 9 entries, §2)
  IdentityConfigSO     : ScriptableObject { int _renameCooldownDays = 7; UsernameBlocklistSO _blocklist; ToCore() }
  Asset: Assets/_Game/Data/IdentityConfig.asset
```
`GameState` (2 additive fields, both cosmetic → TryGet-defaulted, never `Require`):
```
public const string DefaultUsername = "creator";
public const int    UsernameNeverChanged = -1;
public string Username = DefaultUsername;
public int    LastUsernameChangeTick = UsernameNeverChanged;
```

## 4. Core logic
```
namespace Game.Core.Identity

public enum UsernameRejection { None, TooShort, TooLong, IllegalCharacter, BadEdge,
                                DoubleSeparator, Blocked, Reserved, Unchanged, CooldownActive }

public static class UsernameRules {
    public const int MinLength = 3, MaxLength = 15;
    public static string Normalize(string raw);
    public static UsernameRejection Validate(string raw, IdentityConfig cfg);   // structural + lists, §2 order
    public static string Display(string username);                              // "@" + username
}

public static class UsernameCopy { public static string For(UsernameRejection r, int daysRemaining = 0); }

public sealed class IdentityService {
    public IdentityService(GameState state, GameClock clock, IdentityConfig cfg);
    public string Username { get; }
    public bool   CanRename { get; }        // Last == -1 || clock.TotalTicks - Last >= cfg.RenameCooldownDays * clock.TicksPerGameDay
    public int    TicksUntilRename { get; } // 0 when CanRename
    public int    DaysUntilRename { get; }  // ceil(TicksUntilRename / clock.TicksPerGameDay)
    public UsernameRejection TryRename(string raw);   // trims; None == success
    public event Action<string> UsernameChanged;      // fires once, only on success
}
```
`SimulationFacade`: appended **last** in the ctor (`IdentityConfig identity = null`), exposes `public IdentityService Identity { get; }` — **null when not supplied**, exactly like `Energy`/`Events`/`Milestones`, which is what keeps all 404 existing tests green untouched. Facade re-broadcasts `event Action<string> UsernameChanged`.

**Copy map** (exact strings — pinned by test A23, guards silent drift):
```
TooShort         "A bit short — 3 characters or more."
TooLong          "That's a long one — 15 characters max."
IllegalCharacter "Letters, numbers, dot and underscore only."
BadEdge          "Start and end with a letter or number."
DoubleSeparator  "No double dots or underscores."
Blocked          "Let's try another one."
Reserved         "That one's taken by the app. Try another."
CooldownActive   "You can change your handle again in {n} day(s)."
None, Unchanged  ""                                   (empty; the button simply stays inert)
```

## 5. Save: v4 → v5
**Write order** (`SaveCodec.WriteState`) — appended after the last scalar, before the arrays, for minimum diff:
```
… pendingMilestoneId, username, lastUsernameChangeTick, ownedGearIds, recentTopicIds, …
```
**Read:** `TryGet` defaults — `"username" → GameState.DefaultUsername`, `"lastUsernameChangeTick" → -1`. **No `Require`**: a handle is cosmetic, not an entitlement (house rule).

**`MigrationV4ToV5` (config-free, mirrors `MigrationV3ToV4` line for line):**
```
FromVersion => 4
root["schemaVersion"] = 5
state = root["state"]
if (!state.TryGet("username", out _))               state["username"] = Str("creator")
if (!state.TryGet("lastUsernameChangeTick", out _)) state["lastUsernameChangeTick"] = Int(-1)
// Specs E/F append their v5 keys to THIS migration — no v6.
```
Register in `SaveMigrations.All`; `SaveService.CurrentSchemaVersion = 5`; `GameState.SchemaVersion = 5` (the S2.2 precedent that keeps `NewGameFactoryTests:43` green unmodified).

**Validation.** Hard: none — a bad handle must never corrupt a save. Soft (new, in `SoftValidateAndRepair`):
- **S22** `Validate(username)` fails structurally (rules 1–4 only; the blocklist is **not** re-run on load, so adding a word later never silently renames a player) → set to `"creator"`, warn `username-repaired`.
- **S23** `lastUsernameChangeTick < -1` → set `-1`, warn `last-username-change-repaired`.

**Authorized existing-test edits — exhaustive. Any other red test is a spec bug: report, do not patch.**
1. `SaveRoundTripTests.Save_ProducesExpectedJsonText` — `"schemaVersion": 5`; insert `"username": "creator",` and `"lastUsernameChangeTick": -1,` immediately after `"pendingMilestoneId": "",`.
2. `SaveMigrationTests` — every literal that means *current schema version* (`4` → `5`); rename the v3→v4 test to `…ToCurrentVersion` if it is not already; add `Assert.AreEqual("creator", result.State.Username)`.
3. `SaveValidationTests` — same literal `4` → `5` (the `LoadedFromVersion == n` assertions stay as-is).
4. `NavPolicyTests` — **additive assertions only** for `ScreenKind.Username` (§6): `ModeFor(Username) == ShellMode.Title`; `IsTabScreen(Username) == false`; `TabFor(Username)` throws.

## 6. Presentation
**`ScreenKind.Username`** appended last. `NavPolicy.ModeFor(Username) → ShellMode.Title` — reuses every existing "no top bar, no nav, no room, no ambient" rule for free; **no new `ShellMode`**.

**First-run screen** (`UI/UsernameScreen.uxml/.uss`, `Views/UsernameScreenView.cs`, `Flow/UsernameFlowState.cs`), shown **after** the title's New Game (and after the erase-confirm dialog when a save existed), **before** any facade exists:
```
#username-root .screen.username-screen
├ Label  "WHAT SHOULD WE CALL YOU?"   .section-label
├ #handle-preview  .username-screen__preview        ← live "@" + typed text, --font-title
├ TextField #handle-field (maxLength 15)  .username-screen__field
├ Label  #handle-error  .username-screen__error     ← UsernameCopy.For(rejection); empty = hidden
├ Button #confirm-button .btn-hit  → .btn .btn-primary   "Looks good"   (disabled while invalid)
└ Button #skip-button    .btn-hit  → .btn .btn-secondary "Skip for now"
```
Preview + validation run on every `ChangeEvent<string>`; the error line shows only after the first blur or a failed confirm tap (no yelling at someone mid-type). Skip → `"creator"`. Confirm → `bootstrap.StartNewGame(username)`.

`GameBootstrap.StartNewGame(string username = GameState.DefaultUsername)` passes it to a **new 4-arg** `NewGameFactory.CreateFreshState(seed, profile, eco, username)` — the 2-arg and 3-arg overloads are untouched, so T10–T12 stay green. The username is therefore already in the state when `StartNewGame` writes the first save.

**Top bar.** `HudViewModel` gains `Handle` + `event Action<string> HandleChanged`; `HudBarView` queries `#handle-label` once in its ctor and sets `UsernameRules.Display(handle)`; on `UsernameChanged` it re-labels with the existing `TitlePopScale` pop (already implemented for `#title-label` — reuse, do not invent). Remove the "static handle" comment at `HudBarView.cs:8`. `HudBar.uxml`'s `text="@creator"` stays as the design-time placeholder.

**Profile edit.** `ProfileScreen.uxml` gains a `#profile-handle-row` above `#profile-title`: `@username` + a `#handle-edit-button` (`.btn-hit`, 132px). Tap → the same `UsernameScreenView` component presented as a modal sheet over the Profile tab (scrim + sheet, the shipped pattern). When `Identity.CanRename == false` the button renders at 55% opacity and the row shows the `CooldownActive` copy with `DaysUntilRename`; tapping plays the `ShopMotion` disabled shake. On success: `UsernameChanged` → HUD + Profile relabel, then `SaveController.ForceSave()` (a rename is exactly the class of change a player expects to survive a crash — mirrors trigger T1/publish).

## 7. Worked examples (implementer turns these into tests verbatim)
**Validation** (blocklist/reserved of §2):
| Input | Normalized | Result |
|---|---|---|
| `alperen` | `alperen` | **Valid** |
| `Ka` | — | TooShort |
| `almostviralcreator1` (19) | — | TooLong |
| `mia-vlogs` | — | IllegalCharacter |
| `mia vlogs` / `miá` / `mia😀` | — | IllegalCharacter |
| `.mia` / `mia.` / `_mia` / `mia_` | — | BadEdge |
| `mia..v` / `mia__v` / `mia._v` / `mia_.v` | — | DoubleSeparator |
| `mia.v_x` | `miavx` | **Valid** |
| `a_b` (3, min boundary) | `ab` | **Valid** |
| `  mia  ` | `mia` | **Valid**, stored `mia` |
| `Sh1tposter` | `shitposter` | **Blocked** (leet 1→i) |
| `s.h.i.t.l.o.r.d` (15) | `shitlord` | **Blocked** (separators stripped) |
| `5hitlord` | `shitlord` | **Blocked** (leet 5→s) |
| `admin` / `4dmin` / `Almost.Viral` | `admin`/`admin`/`almostviral` | **Reserved** |
| `peacock` / `tycoon.life` / `classic_bass` / `grapevine` / `analytics` | — | **Valid** (FP guards) |
| `scunthorpe` | `scunthorpe` | **Blocked** (documented accepted FP) |
| `MiA.VloGs` | `miavlogs` | **Valid**, stored verbatim, displays `@MiA.VloGs` |
| `creator` | `creator` | **Valid** (the default is itself legal) |

**Cooldown** (`TicksPerGameDay = 8`, `RenameCooldownDays = 7` ⇒ 56 ticks):
| # | LastChangeTick | clock.TotalTicks | CanRename | TicksUntilRename | DaysUntilRename |
|---|---|---|---|---|---|
| C1 | −1 | 12 | **true** | 0 | 0 |
| C2 | 100 | 100 | false | 56 | 7 |
| C3 | 100 | 132 | false | 24 | 3 |
| C4 | 100 | 155 | false | 1 | **1** |
| C5 | 100 | 156 | **true** | 0 | 0 |

## 8. Test cases (EditMode, `Game.Tests` — 23 new)
1. `Length_Boundaries` — `"ab"`→TooShort; `"abc"`→None; 15-char→None; 16-char→TooLong.
2. `Charset_RejectsEverythingElse` — the four IllegalCharacter rows above.
3. `Edges_RejectSeparatorFirstOrLast` — the four BadEdge rows.
4. `AdjacentSeparators_Rejected` — the four DoubleSeparator rows; `"mia.v_x"`→None.
5. `Whitespace_IsTrimmedNotRejected` — `"  mia  "`→None; `IdentityService.TryRename("  mia  ")` stores `"mia"`.
6. `Normalize_ExactValues` — `Normalize("Sh1t.P0ster") == "shitposter"`; `Normalize("MiA.VloGs") == "miavlogs"`; `Normalize("4dmin") == "admin"`.
7. `Blocklist_CatchesLeetAndSeparatorEvasion` — the three Blocked rows.
8. `Blocklist_FalsePositiveGuards` — peacock, tycoon.life, classic_bass, grapevine, analytics all → None. **This test is the regression guard for the exclusion list; never delete it.**
9. `Blocklist_ScunthorpeIsAcceptedFalsePositive` — `"scunthorpe"` → Blocked (documents the trade).
10. `Reserved_ExactOnNormalized` — admin, 4dmin, Almost.Viral → Reserved.
11. `Default_IsItselfValid` — `Validate("creator")` → None; `GameState.DefaultUsername == "creator"`.
12. `Display_PrefixesAt` — `Display("MiA.VloGs") == "@MiA.VloGs"`.
13. `Cooldown_NeverChanged_AllowsImmediately` — row C1.
14. `Cooldown_ExactBoundaries` — rows C2–C5.
15. `TryRename_Success_MutatesAndFiresOnce` — from C1: `TryRename("mia")` → None, `Username=="mia"`, `LastUsernameChangeTick == clock.TotalTicks (12)`, event fired **once** with `"mia"`.
16. `TryRename_OnCooldown_IsNoOp` — from C3: → CooldownActive; Username, LastUsernameChangeTick unchanged; **0** events.
17. `TryRename_Same_IsUnchangedAndFree` — Username `"mia"`, `TryRename("mia")` → Unchanged; `LastUsernameChangeTick` unchanged; 0 events. Then `TryRename("Mia")` → None (case-only counts).
18. `TryRename_Blocked_IsNoOp` — `TryRename("Sh1tposter")` → Blocked; no mutation; 0 events.
19. `FreshState_Defaults` — `CreateFreshState(12345, profile, eco)` → `Username=="creator"`, `LastUsernameChangeTick==-1`; 4-arg with `"mia"` → `Username=="mia"`, **`LastUsernameChangeTick==-1`** (first-run set does not start the cooldown).
20. `Migration_V4ToV5_AddsUsernameDefaults` — v4 canonical fixture → `LoadedFromVersion==4`, `SchemaVersion==5`, `Username=="creator"`, `LastUsernameChangeTick==-1`, every other asserted field byte-identical to the v4 test.
21. `Save_V5_KeyOrderAndRoundTrip` — Username `"MiA.VloGs"`, tick 41 → JSON contains, in this exact adjacency, `"pendingMilestoneId": "",\n    "username": "MiA.VloGs",\n    "lastUsernameChangeTick": 41,\n    "ownedGearIds"`; reload → equal.
22. `SoftRepair_BadUsernameAndTick` — `"username": "-bad-"` → Loaded, `Username=="creator"`, warning contains `username-repaired`; `"lastUsernameChangeTick": -7` → `-1`, warning contains `last-username-change-repaired`; a blocklisted-but-structurally-valid stored name (`"shitlord"`) → **kept verbatim, no warning** (blocklist is input-time only).
23. `Copy_MapIsExact` — all 8 non-empty strings from §4 asserted verbatim; `For(CooldownActive, 3)` == `"You can change your handle again in 3 day(s)."`.

## 9. Implementation order (each step leaves the project compiling and green)
1. `UsernameRejection`, `UsernameRules`, `UsernameCopy`, `IdentityConfig` + tests 1–12, 23. *(404 green + 13)*
2. `GameState.Username`/`LastUsernameChangeTick` + `IdentityService` + facade opt-in + tests 13–18.
3. Save v5: codec keys, `MigrationV4ToV5`, `SaveMigrations.All`, `CurrentSchemaVersion = 5`, `GameState.SchemaVersion = 5`, S22/S23, **the 3 authorized test edits** + tests 19–22.
4. `UsernameBlocklistSO` + `IdentityConfigSO` + both assets (26 + 9 entries) + `GameBootstrap` wiring **in both `ContinueGame()` and `StartNewGame()`** (the S3.2b defect class — a facade missing the config silently disables the whole system).
5. `ScreenKind.Username` + `NavPolicy` case + `UsernameFlowState` + the 4th `NewGameFactory` overload + `StartNewGame(string)` (+ NavPolicyTests additions).
6. `UsernameScreen.uxml/.uss` + `UsernameScreenView`, wired into the title New Game path.
7. HUD: `HudViewModel.Handle`/`HandleChanged`, `HudBarView` label + pop.
8. Profile: `#profile-handle-row`, edit button, cooldown state, modal reuse, `ForceSave` on success.
9. Evidence: first-run screenshot, invalid-input screenshot, top bar showing the handle, Profile cooldown state, full XML test run.

## 10. Asset requests
**blender-artist: none** (this project is 2D pixel UI). **sprite-artist (optional, 1 item):** `icon_edit.png`, 16×16 native, pencil glyph, kit palette, for `#handle-edit-button`. If not delivered, the button ships as a text button reading `EDIT` — no blocker.

## 11. Out of scope
Uniqueness/server checks · display-name separate from handle · avatar customisation · profanity filtering of anything else the player types (nothing else is typed) · localisation of the blocklist or copy · rename cost in cash · handle history · re-running the blocklist on load.
