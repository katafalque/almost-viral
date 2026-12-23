# UI-TOKENS — Influencer Tycoon (v1, Phase 1: design system + Home)

Source of truth for the USS variable sheet. All values are **1x logical points** on a 430×932pt portrait frame (reference render 1290×2796 @3x). Transcribe 1:1 into USS `:root` variables.

Design sources: `.claude/design/ui-redesign/ui-home.pen`, `ui-components.pen`.
Palette extracted 2026-08-20 from `Assets/_Game/Art/Sprites/spr_room_bg.png` (room) and `.claude/plans/character-redo/phase3/home_1.png` (shipped character render), per ART-BIBLE §2 (its hex table is TODO — this file records the actuals).

## 1. Color

### UI palette (use these in USS)

| Token | Hex | Role |
|---|---|---|
| `--color-bg` | `#FAF9F7` | App background (warm near-white; matches room's warm family) |
| `--color-surface` | `#FFFFFF` | Cards, sheets, top bar |
| `--color-hairline` | `#ECE8E3` | 1px dividers, secondary-button border, avatar ring, progress track |
| `--color-thumb` | `#EFECE8` | Thumbnail placeholder fill, secondary-button pressed fill |
| `--color-avatar` | `#D9CFC6` | Avatar placeholder fill |
| `--color-text-primary` | `#2B2723` | Titles, numbers, handles (near-black warm — NEVER `#000`) |
| `--color-text-secondary` | `#8C8680` | Captions, labels, inactive icons |
| `--color-text-disabled` | `#C9C3BC` | Disabled secondary-button text |
| `--color-text-inverse` | `#FFFFFF` | Text/icons on accent fills |
| `--color-accent` | `#E8607D` | THE one accent: primary CTA, LIVE badge, progress fill, filled hearts, live-state stats |
| `--color-accent-pressed` | `#D14E6A` | Primary button pressed |
| `--color-accent-disabled` | `#F4CAD4` | Primary button disabled |

Accent rationale: derived from the character's rose top (lit sample `#BC808E` in `home_1.png`, saturated/brightened to UI weight). ART-BIBLE §2 states the outfit accent ("pop" color) is *also used for likes/hearts UI*, so hearts use `--color-accent` — there is no separate heart-red. This replaces the v0 purple CTA (`#8C71FF`), which is not in the bible palette; flagged as a deliberate change for orchestrator review.

### Room reference palette (backdrop only — NOT for UI chrome)

Extracted for compositing/lighting checks; the 3D render provides these, USS never paints them:
wall `#B5ADA5` · wall shade `#958F89` · floor `#A99580` · desk `#817367` · window `#8FA5AF` · plant `#729276` · character top (lit) `#BC808E`.

## 2. Typography

Design font: **Inter** (map to the project's UI font; SF-adjacent geometric sans). Two sizes max per component.

| Token | Size / Weight / Line-height | Used for |
|---|---|---|
| `--font-stat-lg` | 18 / Bold 700 / 22 | Follower count (top bar) |
| `--font-title` | 15 / SemiBold 600 / 20 | Post titles, @handle |
| `--font-button` | 16 / SemiBold 600 / 20 | Button labels |
| `--font-stat-sm` | 13 / SemiBold 600 / 16 | Like counts on cards |
| `--font-caption` | 12 / Regular 400 / 16 | Card captions, follower-gain lines |
| `--font-label` | 11 / Bold 700 / 14, letter-spacing 1px, UPPERCASE | Section labels ("RECENT POSTS") |
| `--font-stat-caption` | 11 / Regular 400 / 14 | "followers" under the top-bar count |
| `--font-badge` | 10 / Bold 700 / 12, letter-spacing 0.5px, UPPERCASE | LIVE badge |

## 3. Spacing scale

`4, 8, 12, 16, 20, 24, 32, 40` (pt). Screen side padding: **20** inside sheets/cards, **16** in the top bar. Icon-to-text gaps: 8 (buttons, stats), 10 (avatar→handle), 12 (thumbnail→text).

## 4. Radii

| Token | Value | Used for |
|---|---|---|
| `--radius-badge` | 9 (pill on 18h) | LIVE badge |
| `--radius-progress` | 2 | Progress bar (4h) |
| `--radius-thumb` | 12 | 56×56 thumbnails |
| `--radius-card` | 16 | Standalone post cards |
| `--radius-sheet` | 20 (top corners only) | Feed sheet |
| `--radius-pill` | 28 (pill on 56h) | Buttons |
| avatars | perfect circle | 32×32 top bar |

## 5. Elevation & dividers

- **Hairlines:** 1px `--color-hairline`. Top bar bottom edge (full width); feed-row separators (inset 20 left+right). No other borders except the secondary button's 1px `--color-hairline` ring.
- **One shadow in the whole app:** floating primary CTA only — `0 4 16 rgba(43,39,35,0.18)`. Pressed/disabled primary: no shadow. Nothing else casts shadows.
- No gradients anywhere.

## 6. Icons

- Grid **24×24**, stroke **2px** (plus glyph 2.5px), round caps + round joins. Outline = default (`--color-text-secondary`), filled = active (`--color-accent`).
- In-context sizes: 24 in thumbnails, 20 in CTA (white), 16 for card stat hearts, 16 avatar glyph.
- Delivered @128px transparent PNGs in `exports/icons/`: `icon_heart_outline`, `icon_heart_filled` (accent), `icon_share`, `icon_plus`, `icon_plus_white` (CTA), `icon_profile`, `icon_topic_gaming`, `icon_topic_cooking`, `icon_topic_fitness`. A 4th topic = one new 24-grid outline icon, zero layout changes.

## 7. Per-component measurements (from the design, 1x)

**Top bar** — full width × 44 content row, below status safe area (47 on the reference frame); `--color-surface` fill, bottom hairline. Side padding 16. Avatar 32ø + 1px hairline ring; 10 gap; handle `--font-title`. Right block right-aligned: count `--font-stat-lg` over "followers" `--font-stat-caption`.

**Feed sheet** — full width, top at y548 on 932 frame (header viewport above = 91→548); `--color-surface`, top radius 20, no shadow. Section label at 20,20 from sheet top-left.

**Post row** — height **80** (≥44 tap ✓), side padding 20. Thumbnail 56×56 r12 `--color-thumb` + centered 24 topic icon; 12 gap; title `--font-title` + 4 gap + caption `--font-caption`. Right stat block right-aligned: heart 16 + 6 gap + count `--font-stat-sm`; below 4 gap: gain line `--font-caption`. Live state: caption row → LIVE badge (~34×18 pill, accent, badge type) + 8 gap + progress bar 96×4 (track hairline, fill accent); heart filled accent, count + gain line in accent.

**Buttons** — height **56** (≥44 tap ✓), pill r28, horizontal padding 24, label `--font-button`.
- Primary: accent fill, white content, 20 plus icon + 8 gap; the one shadow. Pressed `--color-accent-pressed`, no shadow. Disabled `--color-accent-disabled`, white content, no shadow.
- Secondary: surface fill + 1px hairline border, text `--color-text-primary`. Pressed fill `--color-thumb`. Disabled text `--color-text-disabled`.

**Floating CTA placement** — centered, bottom gap 42 to frame edge (y834 on 932 = above the 34pt home-indicator zone; thumb zone ✓).

---

# Phase 2 additions (topic picker, score preview, live post)

Design sources: `ui-topic-picker.pen`, `ui-score-preview.pen` (2 frames: default + Overdone), `ui-live-post.pen`. All Phase 1 values unchanged; everything below reuses the §1–§6 tokens. **One genuinely new token was added — flagged below.**

## 1a. NEW color token (⚠ addition, not in Phase 1)

| Token | Value | Role |
|---|---|---|
| `--color-scrim` | `rgba(43, 39, 35, 0.40)` (`#2B2723` @ 40%) | Full-screen dim layer under modal sheets (topic picker). The ONLY translucent color in the app. |

No other new colors, fonts, radii, or shadows were introduced in Phase 2.

## 7a. Per-component measurements — Phase 2 (1x)

**Modal bottom sheet (topic picker)** — full width × 420, anchored flush to frame bottom (top edge y512 on 932), `--color-surface`, top radius 20 (same as feed sheet), no shadow, no border. Sits above `--color-scrim` which covers the entire frame (including the floating CTA). Grabber: 36×4, r2, `--color-hairline`, centered, 8 from sheet top. Section label ("PICK A TOPIC", `--font-label`) at x20, 24 below grabber.

**Topic row** — identical anatomy to the Phase 1 post row: height **80** (≥44 tap ✓), content inset 20; 56×56 r12 `--color-thumb` tile + centered 24 outline topic icon; 12 gap; title `--font-title` + 4 + caption `--font-caption`. Right-aligned: chevron-right 16×16, 2px stroke, `--color-text-secondary` (chevron glyph is new to the icon set — delivered as `icon_chevron_right`). Rows separated by 1px hairlines inset 20 L/R. **Data-driven: a 4th topic = one more 80pt row; the sheet grows 80 taller (top edge moves up), nothing else changes.**

**"Cancel" in modal** — Phase 1 secondary button verbatim (56 pill, hairline ring), centered, 16 below last row.

**Score row (score preview)** — label line: name `--font-stat-sm` left + value "n/10" `--font-stat-sm` right, both `--color-text-primary`; 8 below: bar **390×4**, r2, track `--color-hairline`, fill `--color-accent`, fill width = n/10 × 390 (left-aligned). Rows stacked with 22 gap. Bar is the Phase 1 progress bar at full sheet inner width — same height/radius/colors.

**"OVERDONE" chip (freshness variant)** — pill 18h (r9), fill `--color-thumb`, horizontal padding 8, text `--font-badge` in `--color-text-secondary`; sits inline 8 after the "Freshness" label. Deliberately muted (NOT accent): accent = positive emphasis, thumb-gray = stale/warning. Same geometry/type as the LIVE badge, inverted mood.

**Day chip (live post)** — pill 22h (r11), fill `--color-thumb`, horizontal padding 10, text `--font-caption` in `--color-text-secondary`. Right-aligned in the post-card header.

**Live post card** — x20, width 390, r16, `--color-surface`, no border/shadow, clips children. Header 60h, side padding 16: avatar 32ø `--color-avatar` + 1px hairline ring + 16 profile glyph; 10 gap; handle `--font-title`; day chip right. Media placeholder: **390×390**, `--color-thumb`, square corners (card clips), centered 48 topic outline icon (2.5px stroke) + 10 + "content preview" `--font-caption`; LIVE badge (Phase 1 spec, 34×18) overlaid 12,12 from media top-left. Footer side padding 16, top 14, bottom 16: filled heart 24 `--color-accent` + 8 gap + like count `--font-stat-lg` in accent; 6 below: gain line `--font-caption` in accent.

**Sheet-top positions on the 932 frame** — Home feed sheet y548 (Phase 1) · score preview sheet y500 · topic picker modal sheet y512. All flush to frame bottom.

