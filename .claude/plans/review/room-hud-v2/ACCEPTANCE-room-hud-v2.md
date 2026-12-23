# ACCEPTANCE — PLAN-room-hud-v2 (Phase 6, orchestrator, 2026-08-25)

Run mode: gates delegated (human directive 2026-08-25, "don't wait for my approvals — finish the plan").
Suite trajectory: **530/530 → 609/609** green at every phase boundary. Zero existing-test edits across the whole plan. Zero deletions (retires are moves; archives in `archive/`). Save byte-restored after every Play session.

## Plan §6 checklist

- [x] **Room reads dense and cozy; zero prop stacking/overlap errors at any character position.**
  C1 "Golden Hour Atelier" panoramic room (645×560, human-approved), explicit sort-order scheme with desk-group proof; P2 regression set (`impl-p2/`: 4 camera positions, 2 mid-walk, sitting, sleeping) — the v1 desk/chair/PC stacking bug is dead (`sitting.png`). Upper-wall sparseness = progression headroom, human-accepted.
- [x] **Every owned gear tier visibly present at its slot; buying an upgrade changes the room immediately.**
  PropSlotSO system driven by existing purchase events; P2 gear matrix (baseline/mid/max) + real-click row 6 (shop buy → room slot updates on return). Ringlight slot starts empty until t1 (ruled F3 — new-game visible change).
- [x] **Top banner ≤ ~60% of its previous height, one row; window art visible behind; big-number clip test passes.**
  84px = exactly 60% of 140 (test-pinned); one row (variant A, measured cheaper than B 148px); `impl-p3/stress_1p2M_999K_home.png` — 1.2M / $999.0K / moon chip, nothing clips; garland + window read behind.
- [x] **Energy visible consistently at its single home.**
  Bottom-left dock above nav, never above the room-art seam (HudDockMetrics, test-pinned across aspects); visible Home + create flow + Sleep, absent Feed/Shop/Profile (proofs on file).
- [x] **Allocation screen: no scroll, numbers self-explanatory, time-cost buttons in words.**
  `impl-p4/after_production_allocated.png`: 5 rows one screen (scroller display None, live-dumped), "points → projected score" legend, "N pts" + "→ N/10" model, "Start Production (3h)" / "Start Polish (3h)" (+ free variants unworded-suffix-free), Polish card caption states its 3h.
- [x] **Shop fully readable to the last row.**
  Viewport inset (not padding) 380px; full-scroll capture + last-row real buy (`impl-p4/after_shop_fullscroll.png`, `after_shop_lastrow_bought.png`); spec-true effect copy shipped (Spec-F audit: zero data deviations — drift was shop copy rendering legacy axis fields).
- [x] **Day/night rhythm matches spec (or documented deviation approved).**
  5.1 investigation → ruled: creation at 00:00 = designed (Spec B §8); sleeping-at-09:00 root cause (device-time ambient window) FIXED via the approved F2 swap; soft night nudge (existing assets), bed disabled-shake wired, 06:00 wake-tick edge fixed. NO forced auto-sleep (human ruling upholding SPEC-energy F2). Before/after timelines: `impl-p5/timeline_{before,after}.txt`.
- [x] **STATUS.md updated; before/after evidence for every fix.**
  Phase rows + gate verdicts at every boundary; before/after capture pairs in `impl-p4/` (all screens), P3 banner before-from-P2 pair, P2 regression set vs prior-plan home captures, P5 timelines.

## Open items for the human (also in per-phase STATUS rows)

1. **Taste/veto review of delegated rulings:** ringlight paints behind the walking character (F1); ringlight slot empty until t1 (F3); banner at 3× texel density vs app 5× (only crisp 84px option); plaque star/diamond badges (never explicitly confirmed); shop effect-copy strings (implementer-authored); ScorePreview "Post" costs 50 energy — word it on the button?
2. **Known polish candidates:** C1 window is baked always-day sky (moon chip over blue sky at night); title label inline-ellipsized but not visually exercised; pip track's 5-pip optical read; Concept "Freshness: (0/10)" empty band word.
3. **Latent hazards logged:** Feed's nav-clearance padding is dead CSS (the Unity 6000.5 ScrollView `>`-chain selector finding — mechanically confirmed; Feed has no interactive content in the band today, but a follow-up item is recommended); night full-energy instant sleep-exit arm unguarded (documented, out of ruled scope).
4. **Cleanup needing your OK (delete checkpoint):** Phase-4 leftover `Assets/.claude/.../impl-p4/_probe.png` (importer-invisible); stale pre-rename v4 save at `Katafalk/Influencer Tycoon/`; RoomAnchors + dead SO fields retire (F5/F6, with test removal authorization); orphaned TopicSelect/Creating UXML (carried from content-depth).
5. **Still no git** — recommendation repeated for the third plan running.

## Suggested next plans
- Feed/Profile sheet-pattern hardening (the dead-selector fix applied project-wide) — small.
- Window day/night variant + room theme hooks (IAP idea logged in plan's out-of-scope).
- `SimulationConfigBundle` facade refactor (ctor ~18 optional params — flagged by 3 specs, deferred twice).
