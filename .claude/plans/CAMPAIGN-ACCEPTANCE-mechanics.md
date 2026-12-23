# PLAN-mechanics-campaign — Campaign Acceptance Report

*Orchestrator final report, 2026-08-23. All six stages complete. Test suite: 106 (campaign start) → **360/360 green**.*

---

## A new player's first 30 minutes (the required play-through narrative)

Every beat below shipped this campaign and is backed by a live capture in `.claude/plans/review/`.

**Minute 0 — the title.** The app opens on *Almost Viral*: the creator waving out of a gold phone on coral, the arcade-slab wordmark bobbing gently, hearts drifting. No save yet, so the only big button is **New Game**. One tap and you're in her room. *(title: `review/title-screen/impl/title_firstrun.png`)*

**Minutes 1–3 — first post.** $60 in your pocket, 100 followers, four energy pips. You tap **Create Content**, and the topic picker slides up — **Gaming has a flame on it: TRENDING.** You pick it, watch her film, and the preview shows your scores. Post. The card goes LIVE and likes start rolling in — **"+151 from trend"** glows under the bar. The follower counter starts climbing. *(picker: `review/trends/impl/picker_trending.png`; live card: `review/trends/impl/postcard_trend.png`)*

**Minutes 3–8 — money appears.** Each in-game day, your live posts pay out — the cash counter ticks up in the top bar. By your third post you have ~$120 and the **SHOP** button is worth pressing: four gear lines, tiers, prices. The Clip-On Ring Light ($120) is affordable *right now* — but the USB Mic ($150) is one post away. Your first real decision. You buy the ring light; **the room visibly changes** — a better ring light appears by the bed, with a sparkle. *(shop: `review/money-gear/impl/shop_states.png`; room stock vs maxed: `review/money-gear/impl/room_live_stock.png` / `room_live_maxed_v3.png`)*

**Minutes 8–12 — the trend teaches you.** Gaming's still hot, so you ride it again — good, but the preview warned Freshness dropped. The third time, the preview says **OVERDONE**, and the math agrees: a rested topic beats a stale trend. You rotate. At day 7 the flame moves to Cooking — post it fresh while it's hot and the numbers pop. *(rotation: `review/trends/impl/picker_trending_after_rotation.png`)*

**Minutes 12–16 — energy bites.** Four posts in, the pips are empty and the big button now says **REST**. You tap it — she walks to the bed, lies down, zzz's rise, time speeds up — then a **"Good morning"** card: you slept 3 days, +75 energy, and your live posts kept earning the whole time. *(low energy: `review/energy/impl/hud_energy_low_rest_cta.png`; sleeping: `review/energy/impl/sleeping.png`; wake: `review/energy/impl/wake_summary.png`)*

**Minutes 16–20 — the world talks back.** After a post, a card slides in over the room: **mossy_pancake** — *"i've watched every single one of your posts. you're my favorite creator. don't tell the big accounts."* Three replies. You answer kindly: **+15 followers**, and the counter tweens. Later a viral repost hands you a **NEXT POST +30% REACH** badge — your next post is the biggest yet. *(comment: `review/events/impl/event_comment.png`; result: `review/events/impl/event_result.png`; boost: `review/events/impl/badge_boost_home.png`)*

**Minutes 20–28 — you close the app.** Dinner. When you come back: **"Welcome back — you were away 2 hours (the world moves up to 8 days while you're away)"** — +462 likes, +$28, +38 followers, +25 energy. Nothing lost, nothing farmable. *(`review/energy/impl/welcome_back.png`)*

**Minute ~30 — 1,000 followers.** A post's payout tips you over. Confetti falls, she throws her arms up and hops, and the card declares **1,000 FOLLOWERS — New title: Rising Star — $ +250**. When you dismiss it, a bronze play-button plaque hangs on the wall and **Rising Star** sits next to your handle forever. Three more frames wait empty on that wall. *(celebration: `review/milestones/celebration_card_settled.png`; plaque+title: `review/milestones/plaque_and_title.png`)*

---

## Acceptance checklist

- [x] **First-30-minutes loop** — title → create → earn → buy gear → room improves → ride a trend → manage energy → answer a comment → 1K milestone. Narrative above; every beat has a live capture.
- [x] **Every stage's content is SO-driven, verified by adding one test item of each kind with zero code**: Topic #4 (Stage-5 of first-playable, historical) · gear (test 31-class proofs + GearCatalog wiring) · trend weights (TrendConfigSO entries) · event (`EventCatalog` synthetic-def test 31 + live pack authoring was itself zero-code) · milestone (`ms_test_500.asset` fired live, then removed — S6.3 gate item 8).
- [x] **Full test suite green**: 360/360 (orchestrator-verified XML at every stage boundary).
- [x] **Save migrations covered**: the plan asked for v1→v2→v3; the shipped chain is **v0→v1→v2→v3→v4**, exercised end-to-end by `Load_MigratesV0ToV4_FullChain` (green).
- [x] **STATUS.md complete**: per-stage logs, all human gates recorded, every deviation and system action logged.

## Out-of-scope confirmations (campaign-wide, all honored)

No IAP/monetization, no second platform, no sound, no notifications, no cloud saves, no localization, no staff mechanics.

## The next horizon (per Stage 6 item 3)

**The second social platform** — the original vision's next big step — is explicitly deferred and sized as its own future plan. Other logged candidates, smaller: cash sinks past 3.5K followers (tier-3 gear/staff/room upgrades), topic-conditioned events, a trophies screen, sound pass, real-device build checklist, `GameState.Posts` retention policy, compact-aspect bed occlusion fix, kit-styled scrollbar.
