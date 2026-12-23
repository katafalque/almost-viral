# PLAN-content-depth Phase 3 art pack — MANIFEST

Produced by sprite-artist, 2026-08-24. **Route: 100% hand-pixelled in Python
(PIL), 0 AI generations.** Every asset is reproducible: run the scripts in
`work/` (`python3 topics.py && python3 small_icons.py && python3 badges.py &&
python3 hype.py && python3 frames.py && python3 build_sheets.py`).

Style authority: `.claude/art-bible/ART-BIBLE-pixel-addendum-v0.3.md`.
All hexes below were sampled from the live kit
(`Assets/_Game/Art/Pixel/UI/*.png`, `Assets/_Game/Art/UIPixel/*.png`).
**Zero new hexes introduced** (two invented tones from an early draft were
replaced with kit colors before delivery).

Alpha verification (machine, per file): mode RGBA, alpha strictly {0,255}
(`partial=0` on all 25 files), all 4 corner pixels alpha=0, and
`magick identify "%[channels] %[opaque]"` = `srgba 4.0 False` for every file.
Full log in the phase report; re-runnable via `work/common.py:verify`.

## Liberties / flags for the gate

1. **Topic icons are 24×24, not 16×16.** The brief said 16×16 native, but the
   existing siblings `icon_topic_{gaming,cooking,fitness}.png` are 24×24.
   "Must read as siblings / match exactly" won. Flag if 16×16 was load-bearing.
2. **Format icons are 16×16 in the UIPixel bright family** (outline `#4B2B20`,
   pink/gold/cream ramps like coin/heart/flame) — intentionally a distinct
   silhouette family + palette register from the 24×24 muted topic icons,
   since they sit side-by-side on the Concept screen.
3. `badge_hyped.png` bakes **no text**, matching `ui_badge_live.png` (LIVE
   label is rendered at runtime over the chip). It is a gold chip + flame
   motif; render "HYPED" over it at runtime.
4. HYPED assets use the warm flame ramp `#D9576B/#E8A33D/#F8D07A` (allowed
   exception, cousin of `icon_flame`). The burst frame has **no dark
   outline** by design — additive-friendly (all bright emissive colors).
5. Existing topic icons mix two outline darks (`#361D0E`/`#461B1D`,
   AI-era inconsistency). New topic icons use `#361D0E` consistently
   (present in all three originals).
6. Composite scale is 5 device px per native px, matching how the kit
   renders on the 1290×2796 screenshots.

## Files

### icons/ — 9 topic icons (24×24, muted topic family, outline #361D0E)

| file | motif | palette |
|---|---|---|
| icon_topic_comedy.png | smiling theater mask, gold brow band | #361D0E #B87E2C #DDAF59 #DECBA8 #FBF0D4 |
| icon_topic_tech.png | microchip, gold core+legs | #361D0E #3E3D3A #575650 #724C1E #837F68 #B87E2C #DDAF59 #FBF0D4 |
| icon_topic_fashion.png | t-shirt, dusty rose | #361D0E #492121 #A83E52 #D9576B |
| icon_topic_music.png | beamed eighth notes | #361D0E #3E3D3A #575650 #989781 |
| icon_topic_travel.png | suitcase, gold clasps | #361D0E #58493E #7D6654 #A58062 #DD9F53 #DDAF59 |
| icon_topic_art.png | painter's palette, 4 paint blobs | #361D0E #492121 #635E4C #7D6654 #837F68 #A58062 #A83E52 #DD9F53 #DDAF59 #DECBA8 #FBF0D4 |
| icon_topic_study.png | open book, maroon cover | #361D0E #461B1D #492121 #DECBA8 #FBF0D4 |
| icon_topic_pets.png | paw print | #361D0E #58493E #7D6654 #A58062 |
| icon_topic_cozy.png | steaming mug, gold band (ASMR/cozy) | #361D0E #58493E #7D6654 #989781 #A58062 #DD9F53 #DDAF59 #DECBA8 #FBF0D4 |

### icons/ — 5 format icons (16×16, bright kit family, outline #4B2B20)

| file | motif | palette |
|---|---|---|
| icon_format_tutorial.png | graduation cap + gold tassel | #3E3D3A #4B2B20 #575650 #837F68 #B87E2C #F1AB23 |
| icon_format_vlog.png | camcorder, pink REC dot | #3E3D3A #4B2B20 #837F68 #D9576B #DECBA8 #F5E8D4 #FFF6E3 |
| icon_format_challenge.png | target, gold bull | #4B2B20 #A83E52 #B87E2C #D9576B #DECBA8 #F08A9B #F1AB23 #F5C86B #F5E8D4 |
| icon_format_review.png | gold rating star | #4B2B20 #B87E2C #F1AB23 #F5C86B |
| icon_format_story.png | speech bubble, 3 pink dots | #4B2B20 #A83E52 #D9576B #DECBA8 #F5E8D4 #FFF6E3 |

### badges/ — 4 mastery tiers (16×16, outline #5A392B, escalating flair)

| file | tier | design | palette |
|---|---|---|---|
| icon_mastery_tier0.png | Newbie | plain cream chip | #5A392B #DECBA8 #F5E8D4 #FFF6E3 |
| icon_mastery_tier1.png | Familiar | bronze shield | #5A392B #724C1E #C9713F #DD9F53 |
| icon_mastery_tier2.png | Skilled | silver (pewter) shield + cream chevron | #5A392B #635E4C #989781 #FBF0D4 |
| icon_mastery_tier3.png | Expert | gold shield + star + pink ribbon tails | #5A392B #A83E52 #B87E2C #D9576B #F1AB23 #F5C86B #FBF0D4 |

Readable at 32px+ display; verified in composite at 80px (5× of 16 native).

### hype/

| file | size | notes |
|---|---|---|
| frame_hyped_burst.png | 48×48 | **9-slice margins 16/16/16/16 (L/T/R/B).** 3-band warm glow ring (#D9576B outer, #E8A33D, #F8D07A inner) with sparkle flair confined to the non-stretching 16px corner zones; edge middles are straight bands so they stretch cleanly. Transparent interior — sits behind/around a feed post card. No dark pixels → safe for additive blending. |
| badge_hyped.png | 28×12 | Gold chip, same construction as ui_badge_live (rounded, hi/shade bevel) + flame motif left. No baked text; "HYPED" label renders at runtime. Horizontal 9-slice safe: margins 10 (left, protects flame) / 4 / 4 / 4 if stretching is needed. |

### frames/

| file | size | notes |
|---|---|---|
| frame_opportunity_card.png | 48×64 | **9-slice margins 12/12/12/12.** Portrait card, empty interior (flat #F5E8D4 fill — title/body text renders live). Same construction as ui_panel_frame (2px #5A392B border, 1px #FFF6E3 inner highlight top/left, 1px #DECBA8 inner shade bottom/right) but with gold corner diamonds (#F1AB23/#F5C86B/#B87E2C) instead of orange rivets to read "special opportunity". |

### extras/ (16×16, bright kit family)

| file | motif | palette |
|---|---|---|
| icon_lock.png | gold padlock, gray shackle | #4B2B20 #575650 #837F68 #B87E2C #F1AB23 #F5C86B |
| icon_phase_sun.png | gold sun, 8 rays | #4B2B20 #B87E2C #F1AB23 #F5C86B |
| icon_phase_moon.png | cream crescent | #4B2B20 #DECBA8 #F5E8D4 #FFF6E3 |
| icon_edit.png | diagonal pencil (gold body, pink eraser) | #3E3D3A #4B2B20 #A83E52 #B87E2C #D9576B #F1AB23 #F5C86B #F5E8D4 |

## Review artifacts

- `contact_sheet.png` — all 25 assets at 1× and 4× on neutral (#EFE1C6) and
  dark (#3A3A42) backing.
- `composite_gate.png` — 1290×2796 feed screenshot with: all 12 topic icons
  (existing 3 + new 9) at 5×, format icon row, mastery row, extras row,
  HYPED burst 9-slice-stretched around the real "Cooking" post card with
  badge_hyped beside it, and the opportunity card frame 9-slice-stretched
  to 420×550.

## Self-critique summary (2+ rounds per group)

- Topics R1: comedy read sinister/chin-heavy → redrawn happy grid; fashion
  asymmetric → hand-gridded symmetric; music beam sagged → rebuilt; travel
  handle buried → raised with hole; art palette read as croissant → smaller
  thumb hole + real blobs; cozy cocoa invisible → redrawn. R2: pass; two
  off-palette hexes replaced with kit colors.
- Small icons R1: mastery tier2 chevron read as bat → clean ^ chevron;
  tier3 ribbons misaligned grid → redrawn tails; review star shading
  asymmetric → fixed; badge_hyped flame mangled at 4px → 5×6 motif. R2: pass.
- Composite R1: badge_hyped covered the like counter, story icon overlapped
  card frame → layout fixed. R2: pass.
