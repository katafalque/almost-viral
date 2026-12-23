# Phase 3 — real-click re-audit (post-HUD-slim-down)

Method: identical to impl-p2/ui-layout-v2 — `panel.Pick()` at target device coords,
then real `PointerDownEvent`+`PointerUpEvent` via `GetPooled(Event)` dispatched
through `panel.visualTree.SendEvent()`, Down+Up ONLY. Game view 1290x2796, panel px
== device px 1:1. File-command harness compiled BEFORE Play (no mid-Play edits),
deleted after the pass. Full timestamped log: `harness-log.txt`.

Save byte-copied before the session and restored after — identical SHA
3eec1441... (save-sha-before.txt / save-sha-after.txt).

| # | target | tap (device px) | Pick result | outcome | verdict |
|---|---|---|---|---|---|
| 1 | nav Feed | (396, 2698) | nav-tab-feed (Button) | Feed tab active, feed-root Flex 1290x2796; energy-tray display **None** | PASS |
| 2 | nav Shop | (893, 2698) | nav-tab-shop (Button) | Shop tab; energy-tray display **None** | PASS |
| 3 | nav Profile | (1158, 2698) | nav-tab-profile (Button) | Profile tab; energy-tray display **None** | PASS |
| 4 | nav Home | (132, 2698) | nav-tab-home (Button) | HomeFlowState; energy-tray display **Flex** (192x80 @ y2491) | PASS |
| 5 | [+] create | (645, 2628) | create-button (Button) | ConceptFlowState; on Concept the dock stays Flex @ (30,2491) and the clock reads in-banner (createflow_concept_pips.png) | PASS |
| 6 | bed tap at camX 0 | (590, 2003) after teleport wp0 | **bed-hit** | 1st tap correctly inert (daytime + full energy — bed gate, designed); after `drain` to 0 energy the same tap -> **SleepFlowState** (pips stay Flex throughout Sleep, log [406.39]) | PASS |
| 7 | REST CTA | (645, 2628) with energy 0 | create-button (Button) | SleepFlowState — character walked to bed, Sleeping | PASS |
| 8 | new-banner dead-zone probe | (645, 100) on Feed — 16px below the slimmed banner's bottom edge | unnamed feed Label (real scroll content) | banner (picking Ignore, all children Ignore) swallows nothing; content directly under the 84px edge is pickable | PASS (required negative for the tap-swallow class) |

Interceptions observed (correct modal behavior, the impl-p2 row-7 precedent):
- First Feed tap and first REST tap each Picked **event-scrim** — a randomly-firing
  event card was up; the modal correctly swallowed the tap. Both rows re-run clean
  after dismissal.
- One REST attempt legitimately resolved to Create mode because energy had
  regenerated past 50 (+7/tick) between drain and tap — staging artifact, not a
  defect; re-staged with an immediate tap.

Nav count: 4 tab buttons + [+] = the 5 nav slots, all Picked as their own Button.
