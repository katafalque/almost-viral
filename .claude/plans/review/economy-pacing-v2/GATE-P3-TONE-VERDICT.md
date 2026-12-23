# PHASE 3 GATE — flavor pack tone self-review

**Pack:** `.claude/plans/CONTENT-PACK-economy-v1.md` (40 lines) · **Reviewer:** orchestrator (author)
**Date:** 2026-08-26 · **Verdict: ✅ PASS, parked for human reading with 6 flagged lines.**

**Note on drafting order:** the plan sequences Phase 3 after Phase 2, and the *gate* on this pack
remains blocked on nothing — but the drafting was done while the Phase-2 implementer was running,
because the two share no files (pack lives in `.claude/plans/`, implementation in `Assets/`) and every
slot count this pack fills was already frozen by the Phase-1 specs. The plan's parallelism rule
("never parallelize phases that share files or scenes") is honored. **No Phase-3 data enters the
project until Phase 2 is accepted and Phase 4 wires it.**

## Tone contract, judged against `EVENT-PACK-v1.md`

| Criterion | Verdict | Notes |
|---|---|---|
| Cozy-funny | ✅ | Specificity carries the warmth, as in the events pack: Biscuit the locally-famous dog, the napkin tip, the lamp that mostly works. Jokes are observational, never gags. |
| Self-aware creator humor | ✅ | The running joke is the gap between the creator fantasy and the shift roster — "You filmed nothing today. The rent, however, is closer." That is the plan's design intent stated as comedy. |
| No real brands | ✅ | Verified line by line. Generic throughout (oat milk, espresso machine, boxed-set DVDs). |
| No real people | ✅ | Only established in-game handles, all inherited from the events pack. |
| **No mean-spirited humor** | ✅ **with 3 flags** | The player is the affectionate butt, never the target. The two riskiest beats — `premium_overcooked` and the noodle-week comments — were written specifically to blame the *choice* and never the person; every consequence-week comment resolves on "we still love you." Flags at §7.1, §7.2, §7.3. |
| Character budgets | ✅ | All lines within the events pack's ≤120 (flavor) / ≤60 (toast) bands. |

## Consistency defects I caught in my own draft and fixed

1. **US/UK spelling drift** — "recognised" → **"recognized"**. The events pack is US-spelled
   ("favorite"), so the pack was internally inconsistent with the shipped corpus.
2. **Spelled-out numerals** — "a hundred and forty flat whites … a hundred and thirty-nine" →
   **"140 flat whites … 139 of them"**. The events pack uses digits ("9 followers", "14 emojis"); the
   long form was also 95 chars against a punchier 67.

## The one substantive finding

**`hustle_sellstuff` is specced with 8 flavor slots but only 4 reachable uses** (`FlavorLineCount = 8`
vs `MaxUses = 4`), so half its lines can never be seen. Written up in the pack's §6 with two clean
resolutions. I wrote for resolution (a) — reduce to 4, rung-specific lines in ladder order — while
labelling slots 4–7 as reserve, so either ruling ships without a rewrite. **No economy arithmetic is
affected** ($50 lifetime and 4-use exhaustion untouched). Needs an architect or human ruling.

## Six lines flagged rather than silently shipped

Detailed in the pack's §7 with a recommendation each. Summary: two are affectionate-but-slightly-real
(the "editing" social-life joke; the offline-for-three-hours joke — recommend keep), **one is a
body-commentary line I recommend replacing** (`rosemary.knits`' "you look thin" → "you look tired",
same warmth without the body reference — both left in the file for comparison), one is a deliberate
*absence* (no day-summary sign-off, because at 32 s/game-day it would become wallpaper within a minute
— revisit if F-C1 changes the clock), one is additive scope (the arrears dig-out toast, which no spec
requested but which fills a real silent beat), and one is a tonal judgment (the tier-2 bill line
congratulating the player mid-invoice).

## Ruling

**PASS.** Tone is coherent with the approved corpus, the two consistency defects are fixed, and
nothing in the pack targets the player. The pack is a draft for the human's morning reading — the
plan's Phase 3 is a **HUMAN gate**, so this verdict clears it for reading, not for shipping. The
`hustle_sellstuff` slot-count finding and flag §7.3 (the body-commentary line) are the two items that
most want an actual answer.
