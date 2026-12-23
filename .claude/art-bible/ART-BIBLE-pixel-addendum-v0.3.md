# ART BIBLE v0.3 — Pixel Art Addendum (PLAN-pixel-pivot)

> APPROVED by human at Gate 1, 2026-08-22 (with character master = candidate C, cozy-casual).
> Scope: this addendum is the style authority for ALL pixel-art assets. Where it
> conflicts with ART-BIBLE.md v0.2 §3 (chibi 2.5–3 heads recipe — clay/render era),
> THIS FILE WINS for pixel assets. v0.2 sections that remain in force: §5 spirit
> (never-list, extended below), §6 critique loop (adapted: sprite-artist, not blender-artist).

## 0. Style authority

- **Style master:** `.claude/art-bible/refs/pixel_style_master.png` (1254×1254, human-made
  reference). Every generation prompt attaches it as a reference image.
- Character master (chosen at Gate 1) lives at `.claude/art-bible/refs/pixel_char_master.png`
  and is the identity authority for all subsequent edits.

## 1. Pixel grid & density

- ONE pixel density across every asset on screen: character, props, room, effects.
- Generate at 1024px, downscale nearest-neighbor to the target grid so the standing
  character is **~192px tall** (defines the game's pixel unit). No asset may have
  visibly smaller or larger pixels than the character.
- Review copies: 4x nearest-neighbor upscale. Never review at generation resolution.
- Sprites snap to a true pixel grid — no sub-pixel offsets, no rotated pixels.

## 2. Proportions & construction

- **~4.5 heads tall** (style master authority) — modern stylized, NOT 8-bit chibi,
  NOT realistic. Head reads large but body has real fashion presence.
- Strong, readable silhouette; silhouette test at 25% size must still read.
- Soft contact shadow under feet, baked into character frames (ellipse, low-contrast,
  never pure black). No wall shadows ever.

## 3. Face & identity

- Expressive face mandatory: visible eyes with highlights, brows, lips. Faces carry
  emotion — a frame that reads "nothing" is redone.
- Hair is the #1 identity feature; outfit is fashion-forward influencer wear with
  1–2 signature accessories (e.g. sunglasses-on-head, hoop earrings, shoulder bag).
- Identity lock for chained edits: hair shape+color, outfit pieces, face, palette,
  accessories are named UNCHANGED in every edit prompt.

## 4. Palette rules

- Clean, deliberate palette per asset (~16–32 colors for the character); no muddy
  near-duplicate ramps. Shading in 2–3 tone ramps per material, hue-shifted
  (shadows lean cool/warm, not just darker).
- Character owns the most saturated colors on screen; room/props stay one step
  more muted, same palette family (warm beige/gray walls per approved room style).
- Never pure #000 or pure #FFF as large fills; outline (if any) is a dark
  palette color, used consistently everywhere or nowhere.

## 5. Anti-aliasing & cleanliness

- Deliberate AA inside the sprite only (hand-placed intermediate pixels on interior
  curves). **Sprite edges against transparency are hard** — zero semi-transparent
  halo pixels at the boundary.
- Clean pixel clusters: no orphan single-pixel noise, no dithering unless it's a
  deliberate texture (denim, hair sheen).

## 6. Delivery format

- Transparent background, alpha verified per file (`sips`/`magick` check). The style
  master's dark background appearing in any output = auto-reject.
- Naming: `spr_char_<anim>_<frame>.png`, `spr_prop_<name>.png`, `spr_room_bg.png`.
- Character frames contain the character (+ contact shadow) ONLY — no furniture,
  no effects. Sparkle / thought-dots / zzz are separate tiny sprites.

## 7. Never-list (pixel additions — auto-reject)

- ❌ Mixed pixel densities in one asset or between assets on screen
- ❌ Blurry AA halos / semi-transparent fringe at sprite edges
- ❌ Muddy palette (banded near-identical ramps, gray-shifted shadows)
- ❌ Style master's dark background leaking into any output
- ❌ Smooth vector/painterly rendering pretending to be pixel art
- ❌ 8-bit chibi regression (tiny 2–3 head proportions) — that era is retired
- ❌ Furniture or effects baked into character frames
- ❌ Sub-pixel misalignment / rotated pixel clusters

## 8. Sign-off

- v0.3 approved by human at Gate 1: ✅ 2026-08-22
- Character master: candidate C (copper messy bun, round glasses, cream cable-knit,
  cuffed mom jeans, mustard sneakers, striped tote) → `refs/pixel_char_master.png`.
  Candidates A/B retained for possible later use: `refs/candidates/`.
- Orchestrator concern logged at pick (no revision requested by human): C has the most
  muted palette — Phase 3 room/props must stay a clear step more muted than the character
  (§4) and the composite mockups must include a grayscale contrast check vs the room.
