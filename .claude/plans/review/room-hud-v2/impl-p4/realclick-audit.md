# PLAN-room-hud-v2 Phase 4 — real-click audit log

**Session:** 2026-08-25, Editor 6000.5.5f1, Play mode, reference panel 1290×2796 (PlayModeWindow custom rendering resolution; captures are genuine `ScreenCapture.CaptureScreenshot` backbuffer PNGs at 1290×2796; 4:3 pass at 1200×1600).
**Method:** every audited control = `panel.Pick(center)` (pick target recorded) followed by synthetic `PointerDownEvent` + `PointerUpEvent` + `ClickEvent` dispatched at that position to the picked element, with the *observed state/label change* recorded as actuation proof. **DebugForce was NOT needed for any audited actuation this session** — synthetic Pick+Down/Up/Click actuated every Button (steppers, commits, Cancel/Back, Post, nav tab, [+]) with observable effects. (DebugForce* was used only for pre-audit navigation plumbing: TitleView Continue, and two early flow-opens later re-verified with real clicks.)
Note for future harnesses: multiple clicks inside ONE eval race the per-frame layout rebuild (Production rows rebuild wholesale on allocation; a freshly rebuilt element has a stale/zero worldBound until the next frame) — one click per eval is reliable.

## Full 3-stage commit path (new worded labels) — all real clicks

| # | Action | Pick result | Actuation proof |
|---|---|---|---|
| 1 | [+] create button @(649,2626) | `create-button` | state → ConceptFlowState |
| 2 | Topic tile 0 @(270,808) | `concept-tile` | `concept-tile--selected` on tile0 |
| 3 | Concept scroll → bottom; format chip 0 @(196,2032) | `concept-format-chip` | `concept-format-chip--selected` on fmt0; commit enabled |
| 4 | Concept commit @(905,2673) — label **"Start Production (3h)"** | `commit-button` | state → ProductionFlowState |
| 5 | Production row0 [+] @(1120,1153) | stepper SELF | points label "0 pts" → "1 pt" |
| 6 | Production row0 [−] | `stepper-btn` | "1 pt" → "0 pts" (budget followed) |
| 7 | Production rows 0/2/4 [+] (one eval each) | stepper SELF each | budget → "3 / 12 pts" |
| 8 | Production commit @(858,2648) — label **"Start Polish (3h)"** | `commit-button` | state → PolishFlowState |
| 9 | Polish skip card @(645,1614) | `polish-card.polish-card--skip` | state → ScorePreviewFlowState |
| 10 | Post @(645,2648) — label "Post" | `post-button` | state → Home, Posts 3→4, Energy 100→50 |

## Production allocation controls — pick audit, all 8 steppers

Every stepper button picks as itself (SELF): row0 −@(170,1153) +@(1120,1153); row2 −@(170,1619) +@(1120,1619); row3 −@(170,1897) +@(1120,1897); row4 −@(170,2175) +@(1120,2175). Row1 = locked Freshness, no steppers by construction.

## Locked-category tile (inert)

Locked Freshness row @(645,1335): pick = `production-row.production-row--locked` (row itself — reachable, not occluded). Down/Up/Click dispatched → budget unchanged ("3 / 12 pts" → "3 / 12 pts"), row stays locked. INERT confirmed. Caption "Locked - Warm (topic posted recently)" (pattern kept as-is per plan); locked preview renders "→ 8/10".

## Back/Cancel paths

| Action | Pick | Result |
|---|---|---|
| Production Back @(262,2648) | `back-button` | state → Home (session cancelled — CancelCreationAndReturn contract) |
| Concept Cancel @(189,2671) | `cancel-button` | state → Home |
| Polish footer Back @(645,2648) (NEW footer-bar, was floating-cta) | `back-button` | state → origin tab (Shop) |

## Shop — last-row tap + buy at full scroll

Sheet bottom inset 380px live: viewport 262..2298, nav-root top 2596, [+] top 2536 — viewport never enters either band.
At FULL scroll (max offset 696): last row (pc_t2) at y1898..2158 — fully visible, fully above nav/[+]/dock. Scroll indicator (vscroller) spans 262..2298, inside the sheet.

| Action | Pick | Result |
|---|---|---|
| Shop nav tab @(893,2698) | `nav-tab-shop` | state → ShopFlowState |
| pc_t1 row @(633,1768) at full scroll | `shop-row.row-pressable` | PURCHASED: owned=[pc_t1], cash 999622→999416 |
| pc_t2 LAST row @(633,2028) at full scroll | `shop-row.row-pressable` | PURCHASED: owned=[pc_t1,pc_t2], cash→998578, row state label "OWNED", effect copy "+2 effort, Creativity +0.7 (cap +2), Polish+Production cost no hours" |

## Free-variant labels (pc_t2 owned, StageTickReduction=2) — real-click flow re-run

- Concept commit label: **"Start Production (3h)"** (Concept never free — spec) → real-click → Production.
- Production commit label: **"Start Polish"** (stage zeroed — no "(0h)"/"FREE") → real-click → Polish.
- Polish caption: **"Picking a move finishes the edit (no time)"** (`after_polish_free.png`).
- Budget meter showed "0 / 14 pts" (BonusPoints +2 flowing through — consistency check).

## Concept fold-in verifications (live geometry)

- contentContainer resolved padding L/R/B = 100/100/80 (was 0/0/0 — dead `>` selector chain fixed); "TOPIC" at x=102 (was x=2 clipping at screen edge); "FORMAT" x=102.
- Scroll top y=442 (was 602) — dead space under "MAKE A POST" killed (margin-top 200→40).
- Energy dock rect x30..222, y2491..2571, pickingMode Ignore. Viewport bottoms: Concept 2481, Production 2435, Polish 2435, ScorePreview 2487 — ALL above dock top 2491 → no scrollable content can sit under the dock's rect on any creation screen (viewport insets, not padding).
- ScorePreview: viewport 945 ≥ content 910, vscroller display None → 5 rows + Post, zero scrolling (F-C11 intact after the 29.5% top + 48px margin changes).
- Production: content 1340 ≤ viewport 1452, vscroller display **None** → no scrollbar at reference resolution (acceptance).

## Overlay handling during session

Pending summary card + one event card appeared on session start (normal catch-up); both dismissed via real scrim clicks (pick = `summary-scrim` / `event-scrim`).

## Captures (all genuine backbuffer, 1290×2796 unless noted)

before_concept / before_production / before_polish / before_scorepreview / before_shop_top / before_shop_fullscroll;
after_concept / after_concept_scrolled / after_production / after_production_allocated / after_polish / after_polish_free / after_scorepreview / after_shop_top / after_shop_fullscroll / after_shop_lastrow_bought;
after_concept_43 / after_production_43 (1200×1600).

## Save + console

- Save byte-copied before Play (SHA 3eec1441…d62), mutated during audit (publish/buys, e9d2114f…045), restored byte-identical after (3eec1441…d62). No script edits during Play.
- Console at session end: 1 entry — the known pre-existing "Account API did not become accessible" Warning. Zero Errors, zero unexpected Logs (Log severity included in the check).

## Observations logged (not fixed — outside scope)

1. Feed and Profile scroll content-containers use the same dead `>` selector chain (Feed's 340px nav clearance padding therefore never applies — Feed's last-row occlusion/latent pick hazard P4b logged is CONFIRMED mechanically). Profile is protected by its sheet-bottom inset (340px) so only its breathing padding is dead. Flagged for orchestrator; not touched (out of phase scope).
2. Concept freshness readout can render "Freshness:  (0/10)" with an empty band word (seen in after_concept_43) — pre-existing ConceptFlowState copy, unrelated to this phase's changes.
3. Production Back cancels the whole session to Home (existing CancelCreationAndReturn contract), it does not step back to Concept — pre-existing design, recorded here because the button says "Back".
