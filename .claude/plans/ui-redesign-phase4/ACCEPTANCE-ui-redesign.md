# PLAN-ui-redesign — Phase 4 Acceptance Pass

Verification only. Zero production changes remain after this phase (see item 7 file-change audit).
Capture technique: a temporary Play-mode MonoBehaviour (`Phase4CaptureRunner.cs`, self-spawned via
`RuntimeInitializeOnLoadMethod` so it never touched the persisted scene) drove the flow through
`UIRootController`'s editor-only `DebugForce*` hooks, called `PlayModeWindow.SetCustomRenderingResolution`
inside the play-mode coroutine, and wrote backbuffer `ReadPixels` PNGs directly to this folder. The
script and its `.meta` were deleted at the end of the phase; see item 7 for the file-change audit.

---

## 1. Every v0 screen replaced; no game-y chrome remains — **PASS**

Full flow walked in Play mode. Actual runtime screen order (per `FlowStateMachine`/`ScreenKind`) is
**Home → TopicSelect → Creating → ScorePreview → Home**, not the Home→topic→score→post→live-post→home
order implied by the acceptance item's example filenames. This is because `CreatingScreenView` is the
design's "post (Creating)" **and** "live post" screen merged into one filming/editing beat — a Phase 3
deviation already logged in GATE-VERDICTS item 6 ("live-post day chip replaced by FILMING/EDITING pose
badge"), not a new finding. Screenshots follow actual chronology:

| File | Screen | Notes |
|---|---|---|
| `01_home.png` | Home | Empty feed (known logged gap, GATE-VERDICTS item 7 — "empty-feed Home has a large white void"), still present, not re-flagged as new. |
| `02_topic_picker.png` | Topic picker (modal sheet + scrim) | 3 rows, Cancel button. |
| `03_creating_filming.png` | Creating — FILMING pose, t≈0.1s | Maps to plan's "post (Creating)" step. |
| `04_live_post_editing.png` | Creating — EDITING pose, t≈1.6s | Same `ScreenKind.Creating` screen, later in its 2.5s beat; maps to plan's "live post" step per the CreatingScreenView doc comment ("Live post" screen (Phase 2 §3), wired to the filming/editing beat). |
| `05_score_preview.png` | Score preview | Creativity 5/10, Freshness 10/10, Visuals 4/10; reached automatically after the Creating beat, not before it. |
| `06_home_return.png` | Home (post-publish) | Post card added to feed, LIVE badge + progress bar, 0 likes. |
| `06b_heart_burst_1.png`, `06b_heart_burst_2.png` | Home, heart-burst juice | Captured via live polling for an active `.heart-popup` element (opacity>0), not blind timing — both hits show the rising rose heart above the like counter. Animated like counter also confirmed ticking 0→9→17→26→35 across the earlier blind-interval pass (superseded by the detection-based capture, not kept as separate files). |

No toast system exists in the codebase (`Unity_Grep -i "toast"` returns nothing) — nothing to capture there;
this is an absence, not a bug.

**No v0-styled element found anywhere**: no purple `#8C71FF`, no game-menu chrome, no borders/shadows
outside the token set. Confirmed both visually and via the pixel color audit in item 2.

---

## 2. One accent color + heart-red only; hairline dividers; typography hierarchy per tokens — **PASS**

**Pixel color audit** (Python/PIL, all 9 main-flow screenshots, top ~20 flat colors by pixel count ≥0.15%
of frame): every high-frequency flat color in every screenshot is either an exact token hex or a
photographic room/character backdrop color (exempt per UI-TOKENS §1 room reference palette).

- `#FFFFFF` (surface) — present at 44-49% coverage on every screen, exact match.
- `#FAF9F7` (bg) — 48.8% on Creating/flat-bg screens, exact match.
- `#EFECE8` (thumb) — 43.3% on Creating (media placeholder fill), exact match.
- `#ECE8E3` (hairline) — 0.15-0.24% on topic picker / Creating, exact match.
- `#E8607D` (accent) — 0.28-0.41% on every screen with a CTA/badge/heart, exact match. **No separate
  heart-red** — hearts use this same accent hex (confirmed in `PostCardView.cs`: hardcoded
  `AccentColor = new Color(0.9098039f, 0.3764706f, 0.4901961f) // #E8607D`).
- Backdrop-only colors present (all attributable to the room/character render, not UI chrome):
  `#B5-B9,AC-AE,A2-A6` family (wall `#B5ADA5`), `#8FA5AF`/`#90A6B0` (window), `#75-77,75-79` (character
  shading) — all within the exempt room reference palette.
- **Zero occurrences** of the old v0 purple `#8C71FF` or any other non-token color at meaningful pixel
  counts, across all 9 screenshots.

**Scrim/top-bar interaction** (spot check, `02_topic_picker.png`): top bar surface stays pure
`(255,255,255)` under the scrim; the viewport directly below it is measurably dimmed
(`(146,139,132)` vs. `(181,173,165)` on the equivalent Home pixel, i.e. `--color-scrim` applied). This
reproduces the already-logged Phase 3 gap "top bar not dimmed under scrim" (GATE-VERDICTS item 7) — still
present, not a new finding.

**Hairlines**: `.hairline-bottom`/`.hairline-top` use `border-*-width: 1px` with `--color-hairline` —
confirmed literally 1 device pixel thick in the live capture (pixel scan on `03_creating_filming.png`
at x=5: white 0–89, hairline `#ECE8E3` at y=90 only, background `#FAF9F7` from y=91) — genuinely a
hairline, not a thick decorative border.

**Typography spot-check** (4 elements, against UI-TOKENS §2, all declared in `Theme.uss`/screen USS,
confirmed rendering in captures):
| Element | Token | Declared value | Screen |
|---|---|---|---|
| Top-bar follower count | `--font-stat-lg` | 18px / Bold / lh 22 | all screens, e.g. "100" in `06_home_return.png` |
| Post/topic row title | `--font-title` | 15px / SemiBold(bold) / lh 20 | "Gaming" in `02_topic_picker.png`, "Music" in `10_topic_4_playthrough.png` |
| Button label | `--font-button` | 16px / SemiBold(bold) / lh 20 | "Create Content" / "Post" / "Cancel" / "Back" |
| Section label | `--font-label` | 11px / Bold / lh 14, letter-spacing 1px, UPPERCASE | "RECENT POSTS" / "PICK A TOPIC" / "READY TO POST" / "PUBLISHING" — authored as literal uppercase text in UXML (no CSS text-transform used, since UI Toolkit USS has none), matches token intent. |

No violations found.

---

## 3. Follower count visible on every screen (slim top bar) — **PASS**

Confirmed present in all 6 main-flow screenshots (`01`–`06`) plus both topic-4 states (`09`, `11`): top-bar
avatar + `@creator` + right-aligned follower count/"followers" caption, persistent overlay painted above
every screen (`UIRootController.BuildViews` adds the HUD instance last). Value updates correctly across
the flow (40 → 78 → 93 → 100, reflecting follower gains from ticking posts).

---

## 4. CTA reachable in thumb zone at both aspect ratios — **PASS**

- `07_cta_1290x2796.png` (full iPhone-style portrait) — "Create Content" primary CTA centered, `bottom: 42px`
  fixed offset from frame edge (`.floating-cta` in Theme.uss) — sits in the bottom ~2% margin, comfortably
  in the bottom third.
- `08_cta_1290x1720.png` (4:3 iPad portrait) — same fixed 42px bottom offset; CTA still clearly in the
  bottom third of the shorter frame. The `.compact` breakpoint (`ResponsiveAspect`, C#-driven per the
  `responsive-ui-design` skill pattern used in Phase 3) correctly re-pins the sheet (`height: 384px`)
  while the CTA placement is untouched, so it stays reachable.
- On the Creating/"live post" screen, the secondary "Back" button also uses `.floating-cta` (same 42px
  bottom placement) — confirmed in `03_creating_filming.png`/`04_live_post_editing.png`.

No violations.

---

## 5. Tap targets ≥ 44pt equivalent — **PASS**

Measured from declared USS/UXML values (not screenshots), at the 932pt design-frame height per
UI-TOKENS.md's own reference frame — this is the method the acceptance item specifies.

| Element | Declared value | Source | ≥44pt? |
|---|---|---|---|
| Top bar content row | 44pt (91pt total − 47pt safe area) | `Theme.uss` `.top-bar { height: 91px; }` + inline comment "47 safe-area + 44 content row, per UI-TOKENS §7" | Yes (exactly at minimum) |
| Primary/secondary buttons | 56pt | `Theme.uss` `.btn { height: 56px; }` (all buttons: Create Content, Post, Cancel, Back) | Yes |
| Post row / topic row | 80pt | `PostCardView.uss` `.post-row { height: 80px; }` (shared by feed rows and topic-picker rows) | Yes |

Cross-validated against the live capture: the top-bar/backdrop boundary measured at pixel row 90–91 in
`03_creating_filming.png` (flat-bg screen), matching the declared 91px value almost exactly (1px is
anti-aliasing), confirming the declared values are what's actually live in the build, not overridden
elsewhere. No element under 44pt.

---

## 6. Adding topic #4 needs zero code AND zero design changes — **PASS**

**Pre-change state recorded**: `TopicCatalog.asset` `_topics` list = 3 entries (guids
`c13e248c559464abcb4c1f28c73369a7`, `c124e852422504729aee90cda667ddb7`, `8f96cdd42e6da4ccb86c6f9b14357a82`).

**Added**: `Assets/_Game/Data/Topics/Topic_Music.asset` (+ `.meta`), a `TopicSO` matching the existing
3 assets' field pattern exactly (`_id: music`, `_displayName: Music`, reused `icon_topic_fitness.png` as
a deliberate placeholder icon — chosen because a dumbbell glyph on a "Music" topic can't be mistaken for
a real design asset having been created), `_audienceScale/_freshnessResistance: 1`. Appended one line to
`TopicCatalog.asset`'s `_topics` list referencing the new guid.

**Verified in Play mode**:
- `PHASE4_TOPIC_ROW_COUNT=4` logged from the live `topic-rows` container child count.
- `09_topic_4_added.png` — 4th row "Music" renders correctly, sheet grew by 80pt with the same anatomy
  as the other 3 rows (56×56 thumb, chevron, hairline separators), no clipping/overflow.
- `10_topic_4_playthrough.png` — picked Music, played through the Creating beat into Score Preview,
  which correctly shows topic name "Music" and computed scores (5/10, 10/10, 4/10).
- `10b_topic_4_home_return.png` — Post succeeded, "Music" post card live in the Home feed.

**Files touched to add topic #4**: `Topic_Music.asset` + `.meta` (new), `TopicCatalog.asset` (data-only,
one array append). **Zero `.uxml`/`.uss`/`.cs` files touched** — confirmed no edits made to any UI or
code file during this step.

**Reverted**: `Topic_Music.asset`/`.meta` deleted; `TopicCatalog.asset`'s `_topics` list restored — a
byte-for-byte diff against the recorded pre-change content confirms an exact match (same 3 guids, same
order, no stray content). `11_topic_4_removed.png` + `PHASE4_TOPIC_ROW_COUNT=3` confirm the picker is
back to 3 rows in Play mode. No stray temp asset files remain anywhere under `Assets/_Game/Data/` or
elsewhere (verified via `ls`).

---

## 7. Full regression — **PASS**

- EditMode tests run via `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` (driven through
  `Unity_RunCommand`, since no dedicated test-runner MCP tool is exposed in this session). Unity wrote
  its own NUnit3 XML to the default results path; copied verbatim to
  `TestResults-uiredesign-p4.xml` in this folder.
- **Result: 79/79 passed, 0 failed, 0 inconclusive, 0 skipped**
  (`testcasecount="79" result="Passed" total="79" passed="79" failed="0"` at the root `<test-run>`;
  zero `result="Failed"` occurrences anywhere in the tree). Matches the expected 79/79.
- Console: only the pre-existing unrelated "Account API did not become accessible within 30 seconds"
  editor warning (same one logged in Phase 3) — no new errors or warnings at any point in this phase,
  including through both compile-refresh cycles and both Play-mode sessions.
- **File-change audit**: `Assets/_Game/Scripts/Core/*.cs` (Game.Core assembly) all last modified
  2026-08-19 (pre-Phase-4); `Assets/_Game/Scripts/Presentation/ViewModels/*.cs` all last modified
  2026-08-19 21:14-21:15 (Phase 3) — **zero files in either location were touched during this phase**,
  confirmed via filesystem mtimes and by direct recollection of every Write/Edit call made this session
  (listed below). Scene `Assets/_Game/Scenes/Game.unity` hierarchy unchanged (4 root objects, `isDirty:
  false`) — the capture runner self-spawned at runtime and never touched the persisted scene.

**Every file touched this phase**, all temporary except the evidence deliverables:
1. `Assets/_Game/Scripts/Presentation/Phase4CaptureRunner.cs` (+ `.meta`) — created, used, deleted.
2. `.claude/plans/ui-redesign-phase4/_capture_mode.txt` — created, used, deleted.
3. `Assets/_Game/Data/Topics/Topic_Music.asset` (+ `.meta`) — created, used, deleted (item 6).
4. `Assets/_Game/Data/TopicCatalog.asset` — edited, reverted to byte-identical original (item 6).
5. This evidence folder's screenshots + `TestResults-uiredesign-p4.xml` + this report — new deliverables,
   expected to remain.

---

## Summary

| Item | Verdict |
|---|---|
| 1. v0 screens replaced, no game-y chrome | PASS |
| 2. One accent + hairlines + type hierarchy | PASS |
| 3. Follower count on every screen | PASS |
| 4. CTA in thumb zone, both aspect ratios | PASS |
| 5. Tap targets ≥44pt | PASS |
| 6. Topic #4 = zero code/design changes | PASS |
| 7. Full regression (79/79, console clean, no Core/VM changes) | PASS |

All 7 items pass. Two items already-logged from Phase 3 remain present and are called out above as
confirmed-not-new, per the brief: empty-feed Home void (item 1), top bar not dimmed under scrim (item 2).
One factual correction to the acceptance item's assumed flow order is documented in item 1 (Creating
precedes Score Preview at runtime, and "post (Creating)" / "live post" are the same merged screen) —
this reflects Phase 3's actual implementation, not a Phase 4 finding of a defect.
