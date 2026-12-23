# Room v2 — real-click audit (SPEC-room-v2.md §9.2, hazard §3 falsification)

Method: `panel.Pick()` at the target device coords, then a real
`PointerDownEvent`+`PointerUpEvent` constructed via `GetPooled(Event)` and dispatched
through `panel.visualTree.SendEvent()` — Down+Up ONLY, never a manual ClickEvent (the
ui-layout-v2 audit methodology, verbatim). Device frame: Game view fixed at 1290x2796;
PanelSettings reference 1290x2796 => panel px == device px 1:1. Staging (teleports,
energy drain, slow-motion walks) used only to stage state — never to simulate a tap.
Full timestamped log: `harness-log.txt`. Harness deleted after the pass.

Save file was byte-copied before the Play session and restored after (see
save-sha-before.txt / save-sha-after.txt — identical SHA 3eec1441...).

| # | camera | tap (device px) | Pick result | outcome | verdict |
|---|---|---|---|---|---|
| 1 | camX 0 (wp0 snap) | bed centre (590.0, 2003.5) | **bed-hit** | machine -> SleepFlowState | PASS |
| 2 | camX 45 (wp1, genuine follow-settled cam)* | visible right part of bed (495.0, 2003.5) = native x 144 | **bed-hit** | machine -> SleepFlowState, char walked to bed, camera followed | PASS |
| 3 | camX 341 (wp3 snap) | **same device coords as row 1** (590.0, 2003.5) | **null** (bed-hit worldBound at x=-1607, off-panel) | machine stays HomeFlowState, **no Sleep** | PASS (required negative) |
| 4 | camX 341 | REST CTA `#create-button` (649.0, 2626.0), energy drained -> CtaMode.Rest | **create-button** | machine -> SleepFlowState (off-viewport bed still has a sleep path) | PASS |
| 5 | camX 341 | 5 nav controls: feed (396.5,2698) / shop (893.5,2698) / profile (1158,2698) / home (132,2698) / create (649,2626) | each Pick = its own Button | Feed/Shop/Profile/Home/ConceptFlowState — 5/5 switch, panning room swallows nothing | PASS |
| 6 | camX ~120 (room visible on Shop) | Shop tab -> `ringlight_t1` row (633.0, 861.0) -> row tap = Buy | shop-row VisualElement | purchase OK (cash 999620->999500, OwnedTier(ringlight)=1), room slot element [sort 49] display None->**Flex**, still Flex after nav Home | PASS |
| 7 | camX 69.0 **mid-pan** (char Walk at x=197.2, 0.15x slow-mo) | bed centre at its LIVE rect: (245.0, 2003.5) = (118-69)*5 — cam read + click atomic | **bed-hit** | machine -> SleepFlowState -> Sleeping | PASS |

\* Row 2 note: the spec's illustrative camX was 81 (Snap of wp1). The character was
already at wp1 when staged, so no teleport-snap occurred and the camera sat at its
genuine follow rest for focus 210 (DesiredCam = 210-165 = 45). The row's substance —
the bed only partially on screen (left edge at panel x -127), tapped on its visible
part — holds; arguably a stronger proof, since it exercises the follow-resting camera.

Also observed during staging (not audit rows): wake taps Pick = summary-card /
sleep-wake path, summary-button dismissals, event-card scrim skips — all real clicks,
all landed on the expected elements (see log). Row-7 first attempt was intercepted by
a randomly-firing event card (Pick = event-scrim — correctly swallowed by the modal,
as designed); re-run clean after dismissal.

Cross-checks captured in harness-log/status lines:
- bed-hit worldBound tracked the translate exactly at every camera: camX 0 -> x 98;
  camX 45 -> x -127; camX 341 -> x -1607 ((19.5-341)*5 = -1607.5, rounded translate).
- Follow camera worked-example confirmed live: walk into desk rested at camX 305.0
  (spec §2.3: "converges to 305"); deadzone hold confirmed (focus 210 -> cam 45 rest).
