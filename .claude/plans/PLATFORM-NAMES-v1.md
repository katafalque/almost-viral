# PLATFORM NAMES — candidates for the human pick

**Stage 1, item 4 of `PLAN-platforms-roster-store.md`.** Drafted by the orchestrator, 2026-08-26.

## ✅ DECIDED — human ruling, 2026-08-26

| Internal id | **Display name** | Note |
|---|---|---|
| `platform_photo` | **Bloom** | |
| `platform_video` | **Evergreen** | ⚠️ **Conditional — test at badge size FIRST.** If it fails, substitute **Slate**. |
| `platform_live` | **Wildfire** | |

The recommended set was taken whole. **`Jolt` is struck from the record** — it is removed from the
livestream table below and must not be revived; it was the one name deliberately adjacent in tone
to a real brand, and that adjacency was rejected.

**Binding follow-up for the implementer (Spec A step 10, authoring `Platform_*.asset`):**
before committing `Evergreen` to `_displayName`, render it in the character-select platform badge
and the Concept header at true device scale and confirm no truncation or ellipsis at **both**
shipped aspect ratios. If it clips, author **`Slate`** instead and note the substitution in
STATUS.md. Per R1 this is a one-field change with zero code impact — but it must be *checked*,
not assumed, because a clipped platform name is visible on the first screen of a new game.

*Original candidate document follows.*

Three platforms ship: a photo/reel platform, a long-form video platform, and a livestream
platform. Internal ids are frozen as `platform_photo`, `platform_video`, `platform_live`
(orchestrator ruling R1) — **the name you pick is authored `_displayName` data and changes
zero lines of code.** Picking late costs nothing; picking wrong and changing later costs one
asset field.

## The brief I wrote against

1. **Evocative, not imitative.** No `-gram`, `-tube`, `-tok`, `-itch` or `-nap` suffixes. No
   name that is a real platform with one letter moved. A player should recognize *what kind of
   place it is* without feeling like they're looking at a legal near-miss.
2. **Says something about the platform's curve.** The three archetypes differ mechanically —
   photos burst and die, videos burn long, streams spike live then collapse. A name that
   encodes its own curve is doing free tutorial work.
3. **Short enough for a badge.** These render on character-select cards as platform badges and
   in the HUD. Two syllables or fewer is safest; anything over eight characters gets tested at
   badge size before it's committed.
4. **Reads as a brand, not a noun.** "Bloom" reads as a company. "Photos" does not.

---

## Photo / reel platform (`platform_photo`) — bursts fast, dies fast

| Name | Why it works | Notes / risk |
|---|---|---|
| **Bloom** ⭐ | The audience curve *is* the word: opens fast, wilts fast. Warm, feminine-adjacent without being exclusive, and it fits the canonical character's cozy palette. Badge-friendly at 5 chars. | Common English word; several unrelated small apps use it. Lowest imitation risk in the set. |
| **Glimpse** | Names the player's actual product — a fast look someone gives you and then scrolls past. Slightly wistful, which suits a game about attention. | 7 chars, the longest here; test at badge size. |
| **Iris** | Camera aperture *and* the eye. Short, pretty, quietly technical. Pairs well with a lens-shaped badge icon. | Very common word/name; also a well-known messaging product. Fine as in-game fiction. |
| **Facet** | The curated self: many polished faces, one gem. The most thematically pointed name here — it's mildly about vanity. | Sharpest tone; may read cold next to a cozy art style. |
| **Flare** | A burst of light that dies. Punchy, one syllable, great icon potential. | The most "generic app name" of the five; also a lens artifact, which is either apt or confusing. |

## Long-form video platform (`platform_video`) — burns long

| Name | Why it works | Notes / risk |
|---|---|---|
| **Evergreen** ⭐ | The real industry term for video that keeps earning months after upload — which is *exactly* this platform's mechanic. Teaches the archetype by name alone. | 9 chars — the one genuine badge-size concern in this document. Abbreviating to "EG" on badges is an acceptable fallback. |
| **Slate** | The clapperboard. Production-flavored, implies planning and a body of work rather than a moment. Excellent short badge. | Common word; a well-known publication shares it. Low risk in-fiction. |
| **Runtime** | Video length as identity — the platform where duration is the currency. Techy, slightly dry, memorable. | Reads a bit developer-ish; may not feel like a consumer product to players. |
| **Backlot** | The studio behind the studio. Warm, cinematic, implies a place you build up over time. | Least obvious to non-film-literate players. |
| **Longtail** | The analytics term for the slow forever-earning curve. The most mechanically honest name in the whole document. | Jargon. Players who know it will love it; players who don't will read it as nonsense. Flagged as high-risk/high-reward. |

## Livestream platform (`platform_live`) — spikes live, then collapses

| Name | Why it works | Notes / risk |
|---|---|---|
| **Wildfire** ⭐ | Spreads fast, burns hot, leaves nothing. Names the spike *and* the collapse. Strongest single name in the document. | 8 chars. Common word, many unrelated uses. |
| **Tally** | The *tally light* — the red lamp on a broadcast camera that means you are live right now. Real broadcast vocabulary, almost nobody has taken it, and the icon writes itself. | Obscure origin; also a common word for counting, which is a mild misdirect. |
| **Livewire** | Energy, danger, on-air. Captures the streamer temperament more than the curve. | The most on-the-nose of the five. |
| **Pulse** | A spike, literally. Clean one-syllable badge, medical/signal connotation. | Very widely used product name; the most generic here. |
| ~~Jolt~~ | — | ❌ **STRUCK from the record by human ruling, 2026-08-26.** It was flagged as the one name deliberately adjacent in tone to a real brand; that adjacency was rejected. Not to be revived. |

---

## Orchestrator recommendation: pick the set, not the names

The three ⭐ names were chosen to work **as a system**, not individually:

> ### Bloom · Evergreen · Wildfire

All three are growth-and-decay metaphors, and each one encodes its own audience curve:
something that opens and wilts, something that never dies, something that spreads and burns out.
A player who has played all three platforms will have *felt* the difference the names describe.
It also gives the art and UI a free organizing principle — three plant/fire accent motifs for the
three platform badges — and no two of them are confusable at a glance or at badge size.

The cost of the set is **Evergreen's nine characters**, the only real production concern in this
document. If it fails the badge-size test, the same-family fallback is **Bloom · Slate · Wildfire**,
which loses the metaphor system but keeps every name under six characters.

Mixing across columns is completely fine — nothing downstream depends on the set being coherent.

## What I did not do

**No trademark or app-store search was performed.** Every name here is a common English word or
a real industry term, chosen specifically because generic vocabulary carries lower imitation risk
than an invented portmanteau. That is a design judgment, not a legal clearance — if this game
goes to a store with real money attached (and Stage 5 says it does), a name search before launch
is a human call I can't make for you. Flagging it once, here, so it isn't discovered later.

## Decision needed at the gate

- [ ] `platform_photo` display name: ______________
- [ ] `platform_video` display name: ______________
- [ ] `platform_live` display name: ______________
- [ ] Is **Jolt**'s deliberate tonal adjacency acceptable, or should it be struck from the list?
