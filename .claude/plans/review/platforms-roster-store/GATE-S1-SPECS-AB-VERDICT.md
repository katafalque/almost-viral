# GATE VERDICT — Stage 1 items 1+2 (Specs A + B)

**Verdict: ACCEPTED with 3 orchestrator editorial corrections. Zero revision rounds sent back.**
Orchestrator, 2026-08-26. Specs saved as `SPEC-platform-archetypes.md`, `SPEC-character-roster.md`.

## Method

Every number in Spec A was recomputed **from the shipped Core source**, not from the spec's
restatement of it. Constants were read out of the actual files before any arithmetic:

| Constant | Verified value | Source read |
|---|---|---|
| `FollowerReachRate` | 0.40 | `Core/BalanceConfig.cs` `Default()` |
| `DiscoveryFlat` / `DiscoveryCoefficient` | 40.0 / 22.0 | same |
| `QualityFloor` / `QualityGain` | 0.20 / 0.002 | same |
| `RngMin` / `RngSpan` | 0.85 / 0.30 | same |
| `PostLifetimeDays` | 14 | same |
| `CurveWeightsPerMille` | `[210,270,165,110,75,52,36,26,18,13,9,7,5,4]` — **independently summed to exactly 1000** | same |
| `ConversionBaseRate/SoftCap/QualityFloor/QualityGain` | 0.10 / 5000 / 0.60 / 0.40 | same |
| `FreshnessWeightPermille` | 250 (locked constant) | `Core/Scoring/ScoringConfig.cs` |
| category weight range | `[100,300]` | same |
| `ScoreSum` | `clamp(RoundHalfAway(3.0·sumPermille/1000), 3, 30)` | `Core/Scoring/ScoreWeighting.cs:23-31` |
| `EffortYield` | `{0, 1.6, 3.0, 4.2, 5.2, 6.0, 6.6, 7.0, 7.2}` | `Core/Creation/CreationConfig.cs:31` |
| `EffectiveStageTicks` | zeroes from LAST stage backward, never index 0, clamped to `MaxReduction = 2` | `Core/Creation/CreationTicks.cs:16-28` — **read in full** |
| like total | `m·r·x·T·B·H`, `RoundHalfAway`, `max(1, …)` | `Core/LikeCurve.cs:58-63` |
| curve call site | **exactly one**: `SimulationFacade.cs:630` | grep-confirmed |

## What passed

**Spec A's architectural core is right, and it found the same hook the orchestrator had
pre-verified independently before the spec arrived**: `LikeCurve.SplitDaily(total,
curveWeightsPerMille)` is already a parameter with a single call site, so per-platform audience
curves are one authored 14-number array and **zero new engine**. It also independently caught
the constraint that made this safe — `PostLifetimeDays` must stay global at 14 because
`SaveService` validates `DailyLikes.Length` against it — and specced a length guard that falls
back to the balance curve rather than bricking a save. That is the correct answer to the
question, arrived at from the source.

**Recomputed and exact (Spec A §7, the three worked examples):**

- Shared reach `r = 1000·0.40 + 1·(40 + 22·√1000)` = **1135.7010852370436** ✓ (√1000 = 31.6227766016838)
- **photoset:** categories `C3 V3 P2 E7 F10` ✓ → `5250‰` ✓ → `S = round(15.75) = 16` ✓ → `m = 0.712` ✓ → `raw = 808.6191727` → **809** ✓
- **documentary:** `C2 V3 P3 E7 F10` ✓ → `4950‰` ✓ → `S = 15` ✓ → `m = 0.650` ✓ → `raw = 738.2057054` → **738** ✓
- **livestream:** `C3 V2 P2 E8 F10` ✓ → `5975‰` ✓ → `S = round(17.925) = 18` ✓ → `m = 0.848` ✓ → `raw = 963.0745203` → **963** ✓
- **All three `SplitDaily` arrays reproduced exactly**, including the floor sets (803 / 731 / 954), the leftover counts (6 / 7 / 9), the full remainder orderings, and the **ties-to-lower-index** rule firing on the live curve's `d13`/`d14` pair at remainder .926. Each array re-summed to its total ✓
- All three curve arrays independently summed to **exactly 1000** ✓
- Day-1 percentages 21.0/48.0/2.5, 10.0/22.1/12.5, 52.0/73.0/1.3 ✓
- `SplitTicks` day-1 buckets `[22,22,21×6]`, `[10,10,9×6]`, `[63×5,62×3]` ✓
- Follower conversion +11 / +4 / +35 with carries .5222 / .9333 / .07 ✓
- Cash rate `78000`µ; $13 / $5 / $39 with pending 260000 / 772000 / 78000 ✓
- §7.3 trend totals **1396 / 1204 / 1782** ✓ (all three multiplications recomputed)
- §9 test 1's three standalone 963-splits ✓ including the `.668` vs `.667` ordering at indices 6 and 10
- All four new formats: weights sum **750** each, every weight inside `[100,300]`, every bias inside `[-1,1]`, **bias nets to exactly 0** on all four ✓
- §5 tick table: `[1,1,1]=3`, `[1,2,1]=4`, `[1,3,1]=5` ✓; waking window ticks 2..6 = 5 ✓; and the maxed-PC claim `EffectiveStageTicks([1,3,1], 2) == [1,0,0] == 1 tick` ✓ **verified against the real implementation**, which zeroes whole stages rather than ticks — so the 3-tick stage-1 cost is wiped entirely. The spec's F-A2 flag is correct to call this a large gear swing.

**Spec B:** the HUD claim was verified in-file — `#avatar-icon` does contain exactly one unnamed
child (`class="top-bar__avatar-glyph hud-bar__avatar-glyph-icon"`), so the `name="avatar-glyph"`
addition is correct and minimal. The no-power proof is genuinely structural (a type with zero
numeric serialized fields and no `ToCore()` cannot express a stat), and the entitlement argument
— purchases must outlive a save the game is willing to discard on corruption — is correct and
well made.

## The three corrections applied editorially (no design content changed)

### 1. ⭐ Spec A §7.2 — a wrong total that would have shipped a RED test

As delivered, §7.2 claimed the flat allocation `C=V=P=E=3` produces a lifetime total of **963**
on all three platforms, and §9 test 3 pinned `TotalLikesTarget == 963` with `DailyLikes[0]` of
`202 / 96 / 501`.

**963 is the `S = 18` total from §7C, carried forward by mistake.** The flat allocation gives
`S = 20` on all three (verified: 6550‰ → 19.65, 6700‰ → 20.1, 6550‰ → 19.65, all rounding to 20),
hence `m = 0.20 + 0.002·400 = **1.000**` and `raw = 1.000 · 1135.7010852370436` ⇒ **1136**.

Corrected values, recomputed by the orchestrator and each re-summed to 1136:

| curve | `SplitDaily(1136, curve)` | day 1 |
|---|---|---|
| photo | `[239,307,187,125,85,59,41,29,20,15,10,8,6,5]` | 239 |
| video | `[114,136,131,119,108,97,85,77,68,59,51,37,31,23]` | 114 |
| live | `[591,239,108,62,40,28,20,15,10,8,6,5,2,2]` | 591 |

**Ruled editorial, not a revision round**, on the P1b precedent: pure arithmetic, zero design
content, and the section's *conclusion* — all three platforms yield the same lifetime total,
differing only in shape — is unaffected and correct. But it is worth recording that this was
**not cosmetic**: it sat inside a test with exact expected values, so an implementer working the
spec faithfully would have written a test that fails. This is the fourth consecutive plan in
which independent recomputation at the spec gate caught something a green-looking document hid.

### 2. Spec A §7.2 — an overclaim, narrowed

The section called itself "the proof that no platform is stronger than another." It proves the
three are equal *at that one allocation*; §7's own example shows `S` varying **15–18** across
platforms at a different allocation. Platforms genuinely differ, because they offer different
formats with different weights and biases — which is fine, because every platform is free to
reach (R6). The claim was narrowed to what the arithmetic shows, with a pointer to the real
guarantee (Spec B's structural one), and logged as **F-A7** for the human. Nothing else changed.

### 3. Spec B §5.2 — an undercount that could truncate the work

The spec said `RoomDioramaView` reads character art at **13 sites**. Grep says **23**, at lines
207, 208, 211, 212, 216, 217, 221, 222, 226, 418, 420, 431, 441, 443, 676, 682, 688, 694, 699,
700, 708, 713, 720. **The quoted line ranges are correct** — all 23 fall inside 207–226,
418–443 and 676–720 — so only the count was wrong. Left uncorrected, an implementer could stop
at 13 and ship a character that renders canonical art in some poses and its own in others: a
silent, art-only defect that no test would catch. Count corrected, and a **`grep` completion
check that must return 0** added to §5.2 and to implementation step 10.

## Guardrail audit

| Guardrail | Status | How it is enforced |
|---|---|---|
| **R2** — no new engines | ✅ **held, with one declared exception** | Spec A §8's audit lists `none` for `LikeCurve`, `PostSimulator`, `LargestRemainder`, all scoring, all economy, all gear, all mastery and every RNG type. Zero RNG streams added, zero draws added, zero reordered. The **one** new behaviour — per-format stage ticks — is confined to a new pure function plus one existing choke point, defaults to bit-identity via `Compose(base, null)`, and is honestly declared rather than smuggled. Backed by test 16, which asserts no Core file outside six named ones mentions `PlatformId`. |
| **R4/R6** — no power for money | ✅ **structural** | `CharacterSO` has zero numeric serialized fields and no `ToCore()`; `Game.Core` has no character type at all. Same-platform characters share one `PlatformSO` **by reference**, pinned by `ReferenceEquals`. Free-per-platform enforced in `OnValidate` and pinned by a test named never-delete. |
| **R6.2** — free never gated | ✅ | `EntitlementRules.Resolve` returns `Free` before touching the store; the spy-store test asserts `IsOwned` call count == 0. `store == null` ⇒ all three platforms still playable. |
| **$0 floor per platform** | ✅ | `vlog` on all three rosters, `livestream` also $0. Keeps the two shipped anti-softlock tests green **unmodified**, plus a new per-platform pin (test 6). |
| **R3** — migration preserves everything | ✅ | Smallest migration in the chain: 2 keys added, none removed, all `if (!has)` so it is re-run-safe. `platform_photo`'s trend config is deliberately **byte-identical to the shipped `TrendConfig.asset`** so migrating saves' future trends do not silently change — a subtle and correct catch. Test 9 compares every existing key literally. |
| **Implementation-order coverage** | ✅ | Both specs carry an explicit prose-walk self-check naming which step covers each behaviour, including the deliberate non-steps (multi-slot NOT BUILT; signature gear lines authored-but-unread). This is the countermeasure to the three prose-only defects that shipped last plan, and it was actually performed rather than asserted. |

## Carried forward

- **Build order is A then B.** Spec B's §10 declares Spec A steps 1–12 a precondition.
- **`GameBootstrap` wiring hazard** (`GameBootstrap.cs:213-222`) is named by both specs and affects
  four separate things here: `_platformCatalogCore`, `_characterCatalog`, and the two new
  `SaveService.Load` parameters. A catalog threaded into `ContinueGame` but not `StartNewGame`
  silently disables a system end-to-end — this has bitten the project before.
- **Suite target at the Stage-4 gate is an accounted ledger + green suite**, per the standing P0
  ruling — not a hard predicted number. Spec A adds 16 tests, Spec B adds 14.
- **F1 from `ROSTER-BRIEFS-v1.md`** (7 poses / 21 sprites per character, not 5) is now reflected in
  Spec B §5.3.
