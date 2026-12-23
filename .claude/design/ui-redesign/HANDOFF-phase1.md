# HANDOFF — Phase 1: Design system + Home screen

For unity-implementer. Visual targets: `exports/home_full.png` (1290×2796, real render composited into the backdrop) and `exports/components_sheet.png`. All measurements + hexes: `UI-TOKENS.md` (the USS contract). Sources: `ui-home.pen`, `ui-components.pen`. `exports/home_full_placeholder.png` shows the same layout with the backdrop viewport as a flat rect — useful for seeing exact UI bounds.

## Home screen — layout structure (top → bottom, 430×932 @1x)

Stack order (back → front):
1. **Backdrop** — the live 3D room+character camera renders full-screen behind everything. No UI paints this region.
2. **Top bar** — opaque white, status-safe-area (47) + 44 content row, 1px bottom hairline. Left: avatar circle 32 + @handle. Right: follower count stat (number over "followers" caption). This is the game's follower counter — it lives here permanently, like a profile stat.
3. **Feed sheet** — opaque white, top edge at y548, top corners r20, runs to screen bottom. Contains "RECENT POSTS" label + post rows separated by inset hairlines. **The character viewport is the gap between top bar and sheet (91→548, ~457pt tall): the 3D camera must be framed so the character + desk sit inside this window** (see home_full.png — head near the top third of the window, feet above the sheet edge). Do not reuse the old full-screen camera framing.
4. **Floating CTA** — "Create Content" primary pill, centered, bottom edge 42 from screen bottom (clears home indicator). The only shadowed element.

### Scrolling
The feed list scrolls **inside the sheet**; the sheet edge, top bar, backdrop, and CTA are static in v1 (simplest model, matches the design). Give the list bottom content padding of ~96 so the last row can scroll clear of the floating CTA. (A later phase may make the sheet itself draggable over the backdrop — nothing in this design blocks that.)

### Data binding
- Post rows are one prefab/template bound to: topic icon, title, platform+age caption OR live state, like count, follower gain. **Topic is data-driven: a 4th topic only needs a new 24-grid icon asset — no layout changes.**
- Live row = same row with: caption swapped for LIVE badge + progress bar, heart filled, all three stat texts tinted accent. When publishing completes it relaxes into the past-post state (colors → default, badge → "Platform · time" caption).
- Numbers use compact notation (1.2K / 3.4K).
- ⚠️ Data check: the design shows a **@handle** in the top bar and a **per-post follower gain**. Follower count exists in GameState; confirm handle and per-post gain exist — if not, the handle can be a static profile label and the gain line can be dropped without breaking the row (title/caption/likes carry it).

## Interaction states (all shown on components_sheet.png)

- **Primary button:** default = accent + shadow → pressed = `#D14E6A`, shadow removed (reads as "pushed down") → disabled = `#F4CAD4`, white content, no shadow.
- **Secondary button:** white + hairline border → pressed fill `#EFECE8` → disabled text `#C9C3BC`.
- **Heart:** outline gray = idle metric; filled accent = active/live counting.
- **Post rows:** whole row is a tap target (80pt). Row pressed feedback (not drawn): fill the row `#EFECE8` while held — same value as secondary pressed.
- No hover states (touch only). All interactive targets ≥44pt: rows 80, buttons 56, top bar row 44.

## Responsive intent — 4:3 portrait (1290×1720, i.e. 430×573 @1x)

Fixed: top bar height, post row height, CTA size/bottom gap, all paddings/radii/type. Flexible: **the character viewport is the flex region** — sheet top pins at `screenBottom − 384` and the viewport shrinks to whatever remains (~138pt at 4:3; camera zooms/reframes tighter on the character's upper body — the character must remain visible, never fully covered). If the viewport would drop below ~120pt, cap the sheet to 2 visible rows instead. Feed shows fewer rows before scrolling; nothing reflows horizontally (single column, full width).

## Assets

- `exports/icons/*.png` — 128px transparent, single-color glyphs (see UI-TOKENS §6). Tint at runtime if needed (they're flat single-color, safe for USS `-unity-background-image-tint-color`).
- Everything else (bars, sheet, pills, badges, hairlines, progress) is flat fill + radius + 1px border — **draw natively in USS, no image slices needed.** The one shadow (CTA) per UI Toolkit's shadow support or a pre-rendered 9-slice if unavailable — if 9-slice is needed, request it from ui-designer rather than approximating.

## Never-list for implementation fidelity

No gradients; no pure `#000`; no extra colors beyond UI-TOKENS §1; no borders heavier than 1px; no shadows besides the CTA; max two font sizes inside any one component.
