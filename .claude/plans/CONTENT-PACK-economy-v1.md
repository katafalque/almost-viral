# Content Pack — Economy v1 (PLAN-economy-pacing-v2, Phase 3)

*Authored by the orchestrator, 2026-08-26. Tone contract inherited from `EVENT-PACK-v1.md`: cozy,
funny, kind. No real brands or people. No mean-spirited humor — the player is the affectionate butt of
the joke, never the target of one. Self-aware creator humor. Char budgets follow the events pack:
short lines ≤60, longer flavor ≤120.*

**Status: DRAFT — awaiting human reading.** Slot counts come from `SPEC-economy-income.md` §2.2 and
`SPEC-economy-costs.md` §2.2. §7 lists every line I was unsure about rather than shipping it quietly,
per the plan's Phase-3 instruction, plus one **structural finding** about slot counts (§6).

---

## 1. Side-hustle flavor lines

Rotating, deterministic (`FlavorIndex` increments modulo `FlavorLineCount` per successful use — no
RNG). Shown in the hustle picker alongside hours and pay.

### 1.1 `hustle_cafe` — Café shift (3 ticks / 9 h / $24) — 10 slots

| # | Line |
|---|---|
| 0 | Nine hours of oat milk and small talk. Your manager thinks "influencer" is a phase. |
| 1 | You made 140 flat whites and thought about content during 139 of them. |
| 2 | A regular asked what you do for fun. You said "editing." They looked concerned. |
| 3 | Someone left two dollars and a napkin that said "you seem tired." Both accepted, gratefully. |
| 4 | You wiped the same table four times, composing a caption in your head. |
| 5 | The espresso machine screamed. You screamed internally. Excellent teamwork. |
| 6 | A co-worker asked if you're "still doing the video thing." Still doing the video thing. |
| 7 | Nine hours. Your feet hurt in a way that feels like character development. |
| 8 | You filmed nothing today. The rent, however, is closer. |
| 9 | A customer recognized you — from the café, not the internet. Baby steps. |

### 1.2 `hustle_dogwalk` — Dog walking (1 tick / 3 h / $7) — 8 slots

| # | Line |
|---|---|
| 0 | Three hours, one dog, zero regrets, mild leash burn. |
| 1 | The dog has better hair than you and no upload schedule. Living the dream. |
| 2 | You walked a dog named Biscuit who is, locally, more famous than you are. |
| 3 | Fresh air. Sunlight. The faint horror of being offline for three whole hours. |
| 4 | The dog stopped at every tree. You planned an entire video between two of them. |
| 5 | Seven dollars and a wet handshake. Business is business. |
| 6 | You took forty photos of the dog. None are content. All are keepers. |
| 7 | The owner tipped you in compliments. Your landlord does not accept these. |

### 1.3 `hustle_sellstuff` — Sell something you own (1 tick / 3 h; ladder $20/$15/$10/$5, 4 uses) — 8 slots

**Ordering is load-bearing — see the finding in §6.** Slots 0–3 are rung-specific and are the only
ones a player can reach at `MaxUses = 4`; slots 4–7 are written and held in reserve.

| # | Rung | Line |
|---|---|---|
| 0 | $20 | The guitar. You played it twice. Someone across town will also play it twice. |
| 1 | $15 | Your winter coat, in spring. Optimism is basically a currency. |
| 2 | $10 | A boxed set of DVDs. The buyer asked if they still work. You both laughed nervously. |
| 3 | $5 | A lamp that mostly works. Five dollars and a dignified goodbye. |
| 4 | *(reserve)* | Someone drove across the city for this. You felt briefly important. |
| 5 | *(reserve)* | Sold. Fifteen messages, three no-shows, one handshake. |
| 6 | *(reserve)* | You photographed it better than most of your content. Sad. Effective. |
| 7 | *(reserve)* | Your room is emptier. Your wallet is louder. |

---

## 2. Budget-tier outcome lines

One per `OutcomeId` (`SPEC-economy-costs.md` §2.2). Shown **after** publishing, on the score sheet —
never before, so the bet stays honest.

| Outcome id | Tier · reach | Line |
|---|---|---|
| `scrappy_asis` | Scrappy · ×1.00 | Shot on a phone propped against a mug. It is what it is. |
| `standard_clean` | Standard · ×1.00 | You paid for decent light. It shows, quietly. |
| `standard_lucky` | Standard · ×1.15 | The light did something lovely at exactly the right moment. Free gift. |
| `premium_blessed` | Premium · ×2.20 | Everything worked. The shot, the sound, the one take. Frame this day. |
| `premium_solid` | Premium · ×1.40 | Money well spent. It looks like you meant it. |
| `premium_overcooked` | Premium · ×0.90 | You over-produced it. Eighty dollars of polish and it lost the spark. |

*`premium_overcooked` is the one that has to land right: it must read as a rueful lesson, not a
punishment. "Lost the spark" blames the choice, not the player.*

---

## 3. Bills

### 3.1 Paid — one per tier

| Bill id | Toast |
|---|---|
| `bill_room_and_wifi` | RENT PAID · −$40 — the room and the wifi live another week. |
| `bill_better_internet` | PAID · −$80 — upload speeds worth crying over slightly less. |
| `bill_actual_studio` | PAID · −$130 — you pay rent on a room you film in. That's a business. |

### 3.2 Due-soon warning (added at Phase-1 revision 1, `SPEC-economy-income.md` §8)

Format is fixed by the spec — `RENT IN 2 DAYS · $40 · YOU HAVE $33`. No flavor variants: this line
exists to be read fast and acted on, and a joke would slow it down. **Deliberate absence, not an
oversight.**

### 3.3 Missed

| Situation | Toast |
|---|---|
| First miss | RENT MISSED — noodle week begins. |
| Second consecutive miss (arrears clamp, `§3.3`) | Your landlord has stopped asking, which is somehow worse. |

*The second line is the spec's own; I kept it verbatim because it is better than anything I wrote to
replace it.*

### 3.4 Paid out of arrears (the dig-out moment)

| Situation | Toast |
|---|---|
| `TryPayNow()` clears arrears | ALL SQUARE · −$80 — the noodles were starting to taste normal. |

---

## 4. The consequence week ("noodle week")

### 4.1 Home chip

`NOODLE WEEK · {n} DAYS` — cheerful-not-scolding per `SPEC-economy-income.md` §8.

### 4.2 Feed mood-flavored comments

Shown in the feed during a consequence week. **These are the highest-risk lines in the pack** — they
must read as an affectionate audience noticing you're having a week, never as the game mocking the
player. Every one lands on "we still love you."

| # | From | Comment |
|---|---|---|
| 0 | `mossy_pancake` | are you ok? this one feels a little tired. we can wait, you know |
| 1 | `left_on_read` | not your best!! but honestly same. rest up |
| 2 | `3am_toast` | the vibes are slightly off today and i say that with love |
| 3 | `quiet_quokka` | you sound how i feel. solidarity |
| 4 | `rosemary.knits` | dear you look thin. eat something that isn't from a packet |
| 5 | `linda.hearts.u` | sweetie are you eating properly. call me |

*Slots 4 and 5 reuse the events pack's grandma and mum — established characters showing up when
you're down is exactly the warmth this beat needs.*

### 4.3 Room

Instant-noodle prop on the desk (art, Phase 4). No text.

---

## 5. Day summary and migration

### 5.1 Day-summary toast

Structure is fixed by `SPEC-economy-time.md` §5.5 and is assembled from Core numbers. Flavor is
confined to the three edge-case strings the spec already defines:

| Case | Line |
|---|---|
| `FollowerDelta == 0` | no new followers |
| `PostsRunning == 0` | Nothing running |
| `CashIn == 0 && CashOut == 0` | *(line omitted entirely — per spec)* |

**I deliberately did not add a rotating sign-off line.** A day summary fires every ~32 real seconds
(`F-C1`); anything with personality becomes wallpaper within a minute, and the spec's "a day ending is
a comma, not an exclamation mark" is right. Flagged as §7.4 in case the human disagrees.

### 5.2 Migration toast (one-time, v5 → v6)

| Gift | Toast |
|---|---|
| `> 0` | Sold your energy drinks. +${n} — you won't be needing those. |
| `== 0` | *(no toast — per `SPEC-economy-migration.md` §3, `MARK_GIFT` only fires above zero)* |

---

## 6. STRUCTURAL FINDING — `hustle_sellstuff` has twice the slots it can use

`SPEC-economy-income.md` §2.2 gives `hustle_sellstuff` **`FlavorLineCount = 8`** ("one per rung + 4
generic") but also **`MaxUses = 4`**. `FlavorIndex` increments once per *successful* use, so a player
can only ever reach indices **0–3**. **Slots 4–7 are unreachable in shipped play.**

Two clean resolutions, neither of which I took unilaterally because both touch a specced number:

- **(a) Reduce `FlavorLineCount` to 4** and keep the four rung-specific lines. Honest, and the
  rung-specific lines are the better writing anyway (a declining ladder deserves lines that know which
  rung they're on).
- **(b) Keep 8 and reserve slots 4–7** for a future `MaxUses` increase or a second finite hustle.

I have **written the pack for (a)** — rung lines first, in ladder order — while retaining slots 4–7
as clearly-labelled reserve, so either resolution ships without a rewrite. **Orchestrator recommends
(a); a human or architect ruling closes it.** Note this does not affect any economy arithmetic: the
$50 lifetime total and the 4-use exhaustion are untouched.

---

## 7. Lines I was unsure about — flagged rather than silently included

Per the plan's Phase-3 instruction.

1. **§1.1 slot 2 — "You said 'editing.' They looked concerned."** The joke is at the expense of the
   player's social life. It is affectionate and self-aware, and it is the kind of thing a creator
   would say about themselves — but it is the closest line in the pack to punching at the player
   rather than alongside them. **Recommend keep; cut if the tone reads even slightly bleak in
   context.**
2. **§1.2 slot 3 — "the faint horror of being offline for three whole hours."** Leans on
   phone-dependency as a punchline. In tone for a creator game; could read as a bit real. **Recommend
   keep.**
3. **§4.2 slot 4 — "dear you look thin."** Body commentary, even kind and grandmotherly. It is exactly
   what `rosemary.knits` would say and it mirrors her established "eat something green today," but
   body-adjacent lines deserve a deliberate yes. **Recommend replacing with "dear, you look tired. eat
   something that isn't from a packet" — same warmth, no body reference.** I have left the original in
   the table so the human can compare; **my recommendation is the replacement.**
4. **§5.1 — the absent day-summary sign-off.** I chose to add no personality line at all. If days
   should feel more like chapters than the spec's "comma," this is where that would go, and it would
   need ~8 rotating lines to survive the cadence. **Recommend keeping the absence until F-C1 (clock
   speed) is settled** — at 32 s/day a sign-off is noise; at 48 s/day it might earn its place.
5. **§3.4 — the dig-out toast.** Not requested by any spec; I added it because clearing arrears is a
   real emotional beat that otherwise passes silently. **Recommend keep, but it is additive scope and
   the human may cut it.**
6. **Bill tier 2 line — "That's a business."** Slightly congratulatory for a bill. It is the one moment
   the game acknowledges the player has actually made it, which I think earns its place at 10 000
   followers. **Recommend keep.**

---

## 8. Slot-count reconciliation

| Consumer | Slots required by spec | Lines delivered | Status |
|---|---|---|---|
| `hustle_cafe` | 10 | 10 | ✅ |
| `hustle_dogwalk` | 8 | 8 | ✅ |
| `hustle_sellstuff` | 8 (4 reachable) | 8 (4 + 4 reserve) | ⚠️ see §6 |
| Budget outcomes | 6 | 6 | ✅ |
| Bills — paid | 3 (one per tier) | 3 | ✅ |
| Bills — missed | 2 | 2 | ✅ |
| Bills — dig-out | 0 (not specced) | 1 | ➕ additive, §7.5 |
| Consequence-week comments | not fixed by spec | 6 | ✅ |
| Day-summary edge cases | 3 | 3 | ✅ |
| Migration toast | 1 | 1 | ✅ |

**Total: 40 authored lines**, 0 real brands, 0 real people, 0 lines targeting the player.
