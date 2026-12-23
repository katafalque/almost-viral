# HANDOFF — Phase 2: Topic picker, Score preview, Live post

For unity-implementer. Visual targets (1290×2796): `exports/topic_picker.png`, `exports/score_preview.png`, `exports/score_preview_overdone.png`, `exports/live_post.png`. Set-consistency reference: `exports/consistency_sheet.png` (all four screens incl. Phase 1 Home). Sources: `ui-topic-picker.pen`, `ui-score-preview.pen` (2 frames), `ui-live-post.pen`, `ui-icons-phase2.pen`. All hexes/measurements: `UI-TOKENS.md` — **Phase 2 added exactly one new token, `--color-scrim` (see its §1a); everything else reuses Phase 1 tokens verbatim.**

All three screens keep the Phase 1 top bar (avatar + @handle left, follower count right) pixel-identical. The grey "ROOM + CHARACTER" rect in topic-picker/score-preview exports marks the live 3D camera viewport, exactly like `home_full_placeholder.png` did in Phase 1.

## 1. Topic picker (modal over Home)

Presentation: this is not a navigation push — it is Home with two layers added on top (see stack in UI-TOKENS §7a):
1. **Scrim** — full-screen `--color-scrim` (`#2B2723` @ 40%). Covers everything, including the floating Create Content CTA. Tapping the scrim = Cancel.
2. **Bottom sheet** — white, top r20, flush to screen bottom, height 420 (top y512 @1x). Grabber 36×4 → section label "PICK A TOPIC" → topic rows → Cancel button.

Behavior:
- **Topic rows are data-driven**: one template bound to (icon, name, caption). Current three: Gaming / Cooking / Fitness with the Phase 1 topic icons. A 4th topic = one more 80pt row + one new 24-grid icon; the sheet grows 80 taller (top edge moves up) — zero design changes. Row press feedback: fill `--color-thumb` while held (same rule as Phase 1 post rows).
- ⚠ Data check: the row **captions** ("Fast trends, high energy" / "Cozy and steady" / "Loyal niche audience") are flavor copy — if topic descriptions don't exist in data, either add static strings per topic or drop the caption line (row then vertically centers the title alone; height stays 80). Do not invent live stats here.
- Chevron (`exports/icons/icon_chevron_right.png`) is decorative affordance; the whole 80pt row is the tap target.
- Cancel = Phase 1 secondary button, dismisses to Home. Suggested (not designed): sheet slides up ~250ms ease-out, scrim fades in.

## 2. Score preview (pre-post moment)

Presentation: full screen reusing the Home architecture — top bar / character viewport / white sheet (top y500, r20, flush bottom) / floating primary CTA. The character stays on screen (she just finished filming); camera framing rule from Phase 1 handoff applies to the viewport (91→500 here, slightly shorter than Home's 91→548).

Sheet contents: "READY TO POST" label → header row (topic tile + post title + caption "Gaming · not posted yet") → hairline → three score rows.

- **Score bar mapping (1–10):** bar fill width = score/10 × track width (track = 390 @1x, full sheet inner width). Fill `--color-accent`, track `--color-hairline`, 4h r2 — the Phase 1 progress bar at full width. Value text is literal "n/10". Scores shown: Creativity 7, Freshness 6, Visuals 8 (sample data).
- **Overdone variant** (`score_preview_overdone.png`, frame 2 of the .pen): when the freshness system flags the topic as overdone, (a) the "OVERDONE" chip appears inline 8 after the Freshness label — muted chip: `--color-thumb` fill, `--font-badge` text in `--color-text-secondary` (deliberately NOT accent: gray = stale, accent = positive); (b) freshness score/bar are simply the low value (2/10 shown). Nothing else changes; the chip is the only conditional element. Hook: bind chip visibility to the sim's overdone/freshness-penalty flag.
- **Post CTA** = Phase 1 primary button (56 pill, accent, the one shadow, bottom gap 42) with `icon_arrow_up_right_white` 20 + "Post". Pressed/disabled states follow Phase 1 exactly (`#D14E6A` pressed / `#F4CAD4` disabled — disabled could be used while the score animation plays, optional).
- ⚠ Data check: header caption assumes topic name is known; "Speedrun Fails #4" is a sample title. If the sim exposes platform at this point, caption may be "Gaming · YouTube"-style instead — same slot, same fonts.

## 3. Live post (publishing in progress)

Presentation: full app surface (no 3D viewport — the player is "looking at their phone inside the phone"). Bg `--color-bg`, top bar, "PUBLISHING" label, the post card, floating secondary "Skip".

Card anatomy (UI-TOKENS §7a "Live post card"): header (avatar + @handle + day chip) / 390×390 media placeholder with LIVE badge / footer (heart + like count + gain line, all accent).

Bindings & behavior:
- **Like count** (`--font-stat-lg`, accent): ticks up in real time from the sim. Suggested tick presentation: value interpolates (count-up), heart does a small scale pulse (1.0→1.15→1.0, ~200ms) on each visible increment. Heart is `icon_heart_filled` (accent) for the whole live phase — it relaxes to outline+gray only in the Home feed after publishing ends (Phase 1 rule).
- **Day chip** "Day n/14": bind n = current publish day, 14 = publish window length from the sim. Chip is static styling (thumb fill, caption font) — it never turns accent; it's a subtle clock, not an alert. ⚠ If the publish window isn't exactly 14 days in data, bind both numbers — the chip auto-sizes (pill hugs text with 10 side padding).
- **Followers-gained line** "+58 followers so far": bind to followers gained by THIS post since publish; accent while live (Phase 1 live-row rule). Compact notation (1.2K) per Phase 1.
- **Media placeholder**: `--color-thumb` fill + centered 48 topic outline icon + "content preview" caption. This is the designated slot for future content art — grey placeholder is correct for now.
- **LIVE badge**: exact Phase 1 badge (34×18, accent, white "LIVE"), overlaid 12,12 on the media.
- **Skip** = Phase 1 secondary button (bottom gap 42): fast-forwards the publish simulation, then transitions back to Home where the row appears in RECENT POSTS in its live/past state. When publishing completes naturally, same transition. ⚠ Data check: confirm a "skip publishing" action exists in the sim; if not, this button becomes "Back" (identical styling) and the post keeps ticking on Home's live row.

## Interaction state summary (all reuse Phase 1 states)

- Primary Post: default/pressed/disabled = Phase 1 primary spec.
- Secondary Cancel/Skip: default/pressed/disabled = Phase 1 secondary spec.
- Topic rows: pressed fill `--color-thumb`; whole row tappable (80pt ≥44 ✓).
- No new hover/focus states; touch only. Tap targets: rows 80, buttons 56, scrim = full screen.

## 4:3 survivability (per Phase 1 responsive intent)

- Topic picker: sheet is bottom-anchored fixed-height — unaffected; scrim covers whatever remains above.
- Score preview: viewport is the flex region (same rule as Home). At 4:3 pin sheet top at `screenBottom − 432`; if the viewport drops below ~120pt, it's acceptable for this screen to cover the character further — the sheet content is the point here.
- Live post: card + Skip fit in 573pt @1x? Card ends at ~y663 on the 932 frame — at 4:3, shrink the media square to `width − (overflow)` or cap media at 260×390 (width stays 390, height shrinks; icon stays centered). Skip keeps bottom gap 42. Media is the flex region of this screen.

## Assets (new in Phase 2)

- `exports/icons/icon_chevron_right.png` — 128px, `#8C8680`, transparent.
- `exports/icons/icon_arrow_up_right.png` — 128px, `#8C8680`, transparent (gray form, for tinting).
- `exports/icons/icon_arrow_up_right_white.png` — 128px, white, transparent (Post CTA).
- Everything else on all three screens is flat fill + radius + 1px hairline — draw natively in USS. Scrim = one full-screen VisualElement with `--color-scrim` background. No 9-slices needed.

## Never-list (unchanged)

No gradients; no pure `#000`; no colors beyond UI-TOKENS §1 + §1a; no borders >1px; the CTA shadow is still the only shadow in the app (Post button here; Cancel/Skip cast none); max two font sizes per component.
