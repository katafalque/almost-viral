# Gate findings C1 / C2 — Specs C+D, both fixed editorially

**Found by:** orchestrator independent recompute, 2026-08-26. **Status:** FIXED IN THE SAVED SPEC.
**Evidence:** `verify_cd.py` / `verify_cd_output.txt` (this directory).

## What passed — including the load-bearing parts

Recomputed from the shipped `PacingService` semantics (`k = count(now − PublishTickAbsolute < 8)`,
permille `{1000,650,400}` clamped at index 2, `S_eff = max(5, RHA(raw·permille/1000))`) and the real
`BalanceConfig`/`CreationConfig` constants:

- **§7.3's entire hourly table is exact** — the whole post-spam argument. Per-post likes 141 vs 466,
  180 vs 94 posts/hour, 630 vs 752 ticks/hour, 78.8 vs 94.0 game-days/hour, 25 380 vs 43 804
  likes/hour, the 1.7259 ratio, $1 620 vs $2 726 cash/hour, 9.58 vs 39.43 followers/post, 1 724 vs
  3 706 followers/hour, the 2.150 ratio, and the 30.3 % figure. Every cell.
- **§12 test 11's pinned cadence is correct** — ticks 0/3/6/9/12 → k = 0,1,2,2,2; ticks 0/8/16 → k = 0,0,0.
- **§7.3 freshness fatigue** — F = 1 after four repeats, `sumPermille` 4800, S 14, S_eff 6, M 0.272, 25.1 %.
- **§8.2 all four tint composites** over `#8C6243` — (140,98,67) / (156,112,76) / (161,105,72) / (103,80,76).
- **Spec D §4 the whole gift table** — 100→20, 63→12, 50→10, 7→1, 3→0, −1→0, 250→20, and the
  `MaxGiftCash` identity against `int.MaxValue`.
- **Spec D §3.1 migration day math** — 243/8 = 30, 26/8 = 3, 20/8 = 2, 0/8 = 0.
- **§11.6 the entire suite ledger** — 36 retired, 11 re-homed, 27 new, 611 after C+D, 649 Phase-2
  exit, and the 587 intermediate at step 1.

**The architect's file-level claims were also verified directly against the repository** — not taken on
trust. Test counts are exact: `EnergyTests` 24, `SleepWakeRuleTests` 7, `PacingTests` 20 (so "the other
16 stay" after −4 is right), `NavPolicyDockTests` 5, `EventServiceTests` 10, `EventEffectTests` 4,
`AmbientStateMachineTests` 10, `HudDockMetricsTests` 7, `MilestoneFacadeTests` 6. All 11 named
re-homed tests exist in `EnergyTests.cs`; all 4 named `PacingTests` drops exist. The event inventory is
exactly as claimed — **13 non-zero `_energyDelta` values across 11 of 14 assets**, with the three
zero-delta events being precisely `evt_hater_expert`, `evt_viral_meme`, `evt_viral_repost`.

## C1 — §7.2's spam timeline tick stamps contradict its own conclusion (FIXED)

The table listed publishes at ticks **5, 9, 13, 17, 21** — a uniform +4. Because the burnout window is
`age < 8` (strict), at an even +4 spacing the previous-but-one post is always **exactly** 8 ticks old
and drops out, giving **k = 1 (×650)**, not the k = 2 (×400) the rows claim.

The *conclusion* is nonetheless right. The stated cycle is 3 commit-ticks + ~0.5 real ticks = **3.5
ticks**, so publish ticks actually alternate **+3, +4** (5 → 8 → 12 → 15 → 19 → 22 …), and under that
cadence k pins at 2 from the third publish onward — confirmed by replay. §7.3, which depends on k = 2,
is exact, and test 11 pins a correct cadence.

**Editorial fix applied:** tick stamps corrected to 5/8/12/15/19 with per-row window ages shown, the
3.5-tick alternation explained, and a warning added that "simplifying" the cadence to a uniform 4
ticks silently makes spam ~40 % better than the table says. Orchestrator note left inline.

## C2 — §7.4's `R(600)` and like count (FIXED)

`R(600) = 240 + 40 + 22·√600 = 818.888…`, not 819.9; likes `RHA(1.082 × 818.888) = 886`, not 887.
**The cash figure ($63) and therefore the crossover conclusion are unchanged.** Fix applied, plus the
explicit comparison the paragraph was missing: paced at F = 600 yields `94 × $63 = $5 922` against the
hustle loop's `$6 200` — still behind at 600, which is exactly what places the crossover just above it
and substantiates the "≈630" claim.

## Why these were fixed editorially rather than sent back

Both are arithmetic slips in illustrative material whose conclusions are independently verified
correct, with no design content — the P2a precedent ("one cosmetic defect fixed editorially in the
saved spec"). Neither changes a mechanic, a tuning value, a test, or a flag. Findings
[A1](FINDING-A1-allocation-not-optimal.md) and [B1](FINDING-B1-consequence-branch-unreachable.md), which
*do* touch design, were sent back instead.
