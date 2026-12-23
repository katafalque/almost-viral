# PLAN: Platforms, Roster & Store — The Expansion Campaign

**Executor:** Orchestrator. CAMPAIGN structure (like mechanics-campaign): stages in order, shippable-green at every boundary, parkable between stages. Specialists: architect (Opus), implementer, sprite-artist (forge pipeline). This is also the FIRST real-money plan: IAP work follows the official `implement-in-app-purchases` Unity skill; monetization principle is fixed — real money buys cosmetic characters ONLY, gameplay power is in-game cash forever.

## Stage 1 — Specs & naming

1. **Platform archetypes (architect):** three platforms — photo/reel (Instagram-like), video (YouTube-like), livestream (Twitch-like). Per platform: format list (filtered from existing formats + 1–2 new per platform, e.g. Livestream format with duration-based mechanics for streamers), audience curve flavor (streams spike live then die; videos burn long; photos burst fast), trend pool flavor, and how existing systems (mastery, hype, gear) map. Guardrail: platforms share the core sim — archetype = data/tuning, not new engines. Worked examples per platform.
2. **Character = platform (architect):** `CharacterSO` — id, name, platform, personality blurb, sprite-set refs, portrait, price tier, unlock state. New-game flow: character select (6 cards, platform badges, locked ones show price) → username → play. Existing saves migrate to the current character. One save = one character; switching character = new save slot question → v1: single save, character locked at new game (spec the future multi-slot path).
3. **Store (architect):** Shop tab becomes the Store: tabs — **Gear** (in-game cash; catalog expanded with per-platform signature lines: streamer capture rig, YouTuber camera/lens tiers, IG lighting/lens), **Characters** (real money, non-consumable IAP, Restore Purchases button), **Bills** (existing). Gear expansion worked examples: cost/benefit tables consistent with the live economy.
4. **Platform names (orchestrator drafts 4–5 candidates per platform, evocative but non-imitative; no -gram/-tube near-clones without flagging risk).**

**Gate (HUMAN):** platform names pick + spec approval + roster brief sign-off (see Stage 2.1 — approve the six identity briefs together with this gate).

## Stage 2 — Character masters (sprite-artist, forge)

1. Roster identity briefs (drafted with Stage 1 gate): current girl (IG #1, canonical) + 5 new — IG #2, YouTuber ×2, Streamer ×2. Each: personality, look direction, signature accessory tying them to their platform (streamer headset, YouTuber camera, etc.), distinct silhouette + palette accent so the select screen reads variety at a glance.
2. Generate masters: 2–3 candidates per character, full critique loop, style-consistent with the canonical girl (same pixel density, art bible law). Portraits (avatar crop) per master.
**Gate (HUMAN — these are sellable products):** pick all 5 masters from candidates. Park candidates; morning-swappable.

## Stage 3 — Animation sets (sprite-artist, forge) — QUOTA-STAGED

> ⬆ **AMENDED 2026-08-26 by human ruling at the Stage 1 gate (finding F1).** This stage originally listed **five** poses per character. The shipped `AmbientState` enum has **seven** — `Idle, Walk, Selfie, Thinking, Sleeping, Sitting, Celebrate` (`Assets/_Game/Scripts/Presentation/Character/AmbientState.cs`) — and `Celebrate` is wired to the milestone system (`SPEC-milestones.md` §7.3). **A character shipped with only five poses would break milestone celebrations for anyone playing them.** The canonical girl's real shipped set is **21 files**. Corrected below. Batching stays per-character, per the same ruling.

Per character, the full set — **all seven poses, 21 frames**: idle (4), walk (4), thinking (3), sleeping (3), **creating** (3, platform-flavored: streamer talks at desk cam, YouTuber films handheld, IG selfie), **celebrate (3)**, **sitting (1)**. Master-anchored chaining, montage consistency checks, alpha verification — the established recipe.
- Batch per character (**21 sprites each**); each batch is a parkable unit. Expect multiple sessions/nights; park cleanly on quota, log progress per character in STATUS.md.
- **Total Stage 3 quota: 5 new characters × 21 = 105 sprites.** The canonical girl (`char_photo_1`) needs **zero** new art — she is re-referenced by a new `CharacterSpriteSetSO` (`SPEC-character-roster.md` §5.3).
- Platform-specific creating poses are the only NEW animation designs; **`celebrate` and `sitting` follow the canonical girl's motion exactly and are the cheapest frames in the batch.** The rest follow her motion patterns.
- `char_live_1`'s creating pose is **seated at the desk** (gate ruling F4, option a) and must align to the shipped desk/PC prop anchors — reuse the existing `Sitting` pose's solution to that same problem rather than inventing one.
**Gate per character (self-review + parked evidence):** consistency sheet vs master; human spot-checks in the morning.

## Stage 4 — Systems implementation (implementer)

1. Platform archetype system per spec: format filtering, curve flavors, per-platform gear lines; migration (+1 schema: platform + character on GameState; existing saves → IG + canonical girl, owned gear intact).
2. Character select flow (new game), character-swap of sprite sets/animator (data-driven from CharacterSO), portrait in HUD.
3. Store restructure: three tabs; gear catalog expansion authored.
4. Tests-first throughout; full suite green.

## Stage 5 — IAP integration (implementer, follows the official implement-in-app-purchases skill)

1. Unity IAP package; non-consumable product per paid character (`char_<id>`), purchase flow from the Characters tab, receipt-based unlock flags in GameState, **Restore Purchases** button (mandatory), graceful offline/failure states.
2. Editor/fake-store testing first (Unity IAP's fake store): full flow testable without store accounts.
3. **Manual steps for the human (the plan CANNOT do these — produce a checklist):** App Store Connect app record + IAP products + banking/tax agreements, product ids matching, sandbox tester account; Google Play later with Android. Real-device sandbox purchase test is a human task on the device-build day.
**Gate:** fake-store purchase + restore round-trip proven in editor with evidence; unlock survives save/load; suite green.

## Stage 6 — Campaign acceptance

- [ ] New game: pick any of 6 characters (locked ones purchasable), platform identity flows through formats/curves/gear/trends.
- [ ] Canonical save migrates untouched; existing players lose nothing.
- [ ] Power = in-game cash only (audit: no IAP grants stats); characters = cosmetic + platform flavor.
- [ ] Restore Purchases works; $0 softlock test still passes post-migration.
- [ ] Roster select screen reads 6 distinct silhouettes at a glance (squint test screenshot).
- [ ] STATUS.md: per-character sprite inventory, IAP product id table, manual store-setup checklist for the human.

## Out of scope

Android/Google Play billing (deferred with Android build), subscriptions/battle pass, soft currency, character-specific mechanics beyond platform archetype, room variants per character, sale pricing/LiveOps.