# ACCEPTANCE — PLAN-content-depth (2026-08-24, orchestrator self-review per plan header)

Suite at acceptance: **530/530 green** (`review/content-depth/TestResults-phase4-fix.xml`, final). Baseline at plan start: 404. Console clean at every gate. All evidence in `.claude/plans/review/content-depth/`.

## 1. R1–R9 — each demonstrably present

| R | Requirement | Proof (tests are named leaf tests in the green suite; screenshots in `impl/screenshots/`) |
|---|---|---|
| R1 | Player-chosen username replaces @creator | IdentityTests 1–23 (rules/blocklist/cooldown/copy); real-click proof: typed invalid → friendly error, typed valid → confirm → **"@D2Audit.Mia" in the top bar**; rename via Profile modal relabels HUD+Profile + ForceSave (`"username":"chef.mia"` read off disk). Shots `d2_01..04`, `d2_10..12`, 4:3 `d2_13`. |
| R2 | ~1 post/day pacing tied to day/night | Retune 32s/day + energy 100/50/7 (asset-pinned tests B11–B13); burnout tests B4–B9, B21; binding 3-day ledger test B22; sleep-exits-at-wake B16; clock chip stepping D0·06:00→09:00 on commit (P4a proof); night moon glyph live (`05_production_allocated_r1`). |
| R3 | Creation is a 3-stage process | Real-click full flow: [+] → Concept → Production → Polish → ScorePreview → Post (P4a completion pass) with **in-vivo preview↔publish parity** (`PARITY OK`); session tests C1–C24; **skill expression test C10: 585 vs 421 likes at identical stats+RNG** (+39% for good allocation). Shots `02..08*_r1`. |
| R4 | Many more topics (12) | 12 TopicSO assets, pinned order, Σ audienceScale = 12.00 (tests E1–E3); concept grid shot `03_concept_selected_r1`. |
| R5 | Specialization: sticking builds experience, dabbling lowers hype | Mastery grants (tier points + score bonus, tests E4–E6, E17); hype chance table E7 (tier 0 vs 3 = 1.8–2.3× gap), hype-off bit-identical E10; live: TierUps fired at posts 4/13/30, hype hit +760 likes observed (`d2_06_feed_hyped`). |
| R6 | Switching possible but with real challenges | Churn tests E12/E13 (Expert-only, integer, capped, milestone-safe); Pivot cooldown/grace E14–E16; **real-click enabled Pivot → `PIVOTING · 7 DAYS LEFT` + ForceSave** after a genuine 31-post Expert grind (fix-pass proof). |
| R7 | Visible mastery marker | Tier pips on all 12 Concept tiles; Profile specialization headline "TECH · EXPERT" + gold badge + 12-row mastery list (`d2_07/08`, `d2_15`, 4:3 `d2_14`); tier-up + specialization toasts fired live. |
| R8 | Gear boosts creator stats → content power | 8-item effort grid (tests F1–F9), mid-kit ≡ Spec-C placeholder on all 10 values (F2 — tests C11/C12 stand), budget/caps coherence sweep F7, PC time-of-day ledger F11 (no income inflation), legacy path bit-identical with re-authored assets F12, zero save keys F14. |
| R9 | 5 score categories | ScoreCategory/weighting tests D1–D5; per-format weight table asset-pinned D16; 5-pip preview + S headline (`08_score_preview_r1`); Overdone unchanged D15. |

## 2. Five-day play narrative (systems as shipped; numbers are spec-ledger/test-pinned or live-observed)

**Day 0.** Wake 06:00 — 100 followers, $60, full energy. Tap [+]: the clock freezes while you think. Cooking + Tutorial (SHINES — cooking is a tutorial topic). Commit: 09:00. Twelve effort points: six into Production (tutorials live or die on it), three each Visuals/Engagement. Commit: 12:00. Polish offers "Reshoot the messy take" and "Pin a comment that starts an argument" — ship it as is. 15:00: publish, S 21, 50 energy gone. The first ~63 likes drip in over the evening. 21:00: bed. Six real seconds of night. **Day 1, 06:00:** "Good morning" — the overnight likes, and around mid-morning of the next creation, the first cash lands: +$3 while you work.
**Day 1.** Same rhythm, cooking again — Freshness dips (10→6, the picker warned you). The discipline question arrives on day two of play, exactly as designed. *(Had you dumped those 12 points into Creativity/Engagement instead — Tutorial's two weakest weights — the same day, same stats, same dice would have produced S 17 and 421 likes instead of 585: test C10, the R3 proof.)*
**Day 2.** Comedy is TRENDING (flame chip in the grid). Pivot to comedy + Challenge (SHINES): the trend multiplier ×1.45 locks at publish. HYPE CHANCE reads low single digits at Newbie — the specialist's carrot, visible and honest.
**Day 3.** Fourth post in your main topic → **"Familiar" tier-up toast + character celebration** (live-observed at post 4): +1 effort point and better hype odds in that topic from here on.
**Day 4, the greedy night.** Energy allows a second same-day post; you take it. The score preview shows the burnout strike-through before you commit: −46% reach on your best-work quality (ledger row: 325 → 175 likes), and the [+] reads REST when it's done — the rest of day 4 is sleep. One full-quality post per day isn't a rule the game states; it's the shape the numbers make.
**Later, at Expert (live-observed epilogue, ~post 17 and ~post 30):** one comedy Challenge goes **HYPED — 1.4K likes against ~600-like neighbors, "+760 from hype"** on the card. And after "TECH · EXPERT" lands on the profile, posting Gaming costs a few loyal followers ("−4 · they came for tech") — unless you tap **ANNOUNCE A PIVOT** first: "PIVOTING · 7 DAYS LEFT" quarters the churn while you grind the new lane from Newbie.

*(Interpretation note, logged: the churn moment requires Expert (~26 focused posts), unreachable inside 5 in-game days at 1/day by design — shown as the live-observed epilogue instead.)*

## 3. Old save migrates
- Live v4→v5 load (P2a): `Outcome=Loaded LoadedFromVersion=4 SchemaVersion=5 Username='creator' LastUsernameChangeTick=-1 Warnings=0`.
- Username defaults: migration test 20 + soft-repairs S22/S23. Mastery/pivot/card/post keys: TryGet-defaulted, migration tests green (E20, D8).
- Legacy posts: mean-fill **provably sum-preserving for all 1000 possible triples** (test D7 brute-forces the theorem); in-flight posts bit-identical (D10); a migrated 9/9/9 lands on exactly its old like output, tolerance 0 (D11).
- Gear remap: asset-level only — **zero save keys** (F14), owned ids untouched, legacy publish path bit-identical with the re-authored assets (F12).

## 4. Bad vs good allocation at equal stats — test-proven
`SkillExpression_GoodAllocationBeatsBad` (C10): identical stats, topic, format, jitter, card — allocation alone: S 21/M 1.082/**585 likes** vs S 17/M 0.778/**421 likes** (ratio ≥1.30 asserted). Marked never-delete.

## 5. Tests, STATUS, before/after
- 530/530 green (404 at start; +126 across 6 specs + data pins). STATUS.md updated at every phase boundary.
- Before/after creation flow: BEFORE = one-tap TopicSelect→auto-Creating (e.g. `review/ui-pixel-phase2/` `02_topicselect.png` era shots — pick topic, get random stats); AFTER = `impl/screenshots/02..08*_r1` (three player-decision stages, exact live preview, earned scores).

## 6. Economy re-measure (the Phase-5 obligation from flags B-F5 / E7 / F-C3 / F4)
Analytic re-measure stands as computed and test-pinned: pacing deflates per-post income (−19–25% mid-game) and hype restores it from below — **net −7.6% (post 10) → −1.6% (post 20) vs the human-approved Stage-2 table, +6.7% only at full max** (where F1 already noted no cash sink). Trend-crossover softening at maxed craft is pinned by test D14 with a documented asset-only lever. A long-horizon empirical playtest was not run unattended (would need hours of simulated play); levers and re-run instructions are in the specs. **Logged as the top open item for a human balance pass.**

## Verdict: ACCEPTED (orchestrator self-review; human retains right to reject).
