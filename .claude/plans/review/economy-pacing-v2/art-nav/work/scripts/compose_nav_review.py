#!/usr/bin/env python3
from PIL import Image

BASE = "/Users/alperen/Documents/Katafalk/Influence"
SHOT = f"{BASE}/.claude/plans/review/room-hud-v2/impl-p5/cap2_shake_tap_day_fullenergy.png"
ICONS = f"{BASE}/.claude/plans/review/economy-pacing-v2/art-nav/icons"
OUT = f"{BASE}/.claude/plans/review/economy-pacing-v2/art-nav/nav_composite_review.png"

im = Image.open(SHOT).convert("RGBA")
src = Image.open(SHOT).convert("RGBA")  # untouched copy for row-clean sampling
spx = src.load()

def clear_rect_rowclone(x0, y0, x1, y1, clean_x):
    """Reproduce the bar's per-row gradient by cloning each row's color from a
    known icon-free x column at the same y, instead of a single flat fill --
    the nav bar art has a soft vertical highlight gradient baked in."""
    for y in range(y0, y1):
        color = spx[clean_x, y]
        for x in range(x0, x1):
            im.putpixel((x, y), color)

def paste_icon(path, size, cx, cy):
    icon = Image.open(path).convert("RGBA")
    icon_scaled = icon.resize((size, size), Image.NEAREST)
    x0 = int(cx - size / 2)
    y0 = int(cy - size / 2)
    im.alpha_composite(icon_scaled, (x0, y0))

# home is the active tab in this screenshot; keep the pink dot below untouched.
clear_rect_rowclone(45, 1333, 87, 1371, clean_x=15)
paste_icon(f"{ICONS}/icon_nav_home_active.png", 34, 65.5, 1352)

clear_rect_rowclone(178, 1332, 219, 1370, clean_x=145)
paste_icon(f"{ICONS}/icon_nav_feed_inactive.png", 34, 198, 1350)

clear_rect_rowclone(426, 1332, 467, 1370, clean_x=395)
paste_icon(f"{ICONS}/icon_nav_shop_inactive.png", 30, 446, 1349)

clear_rect_rowclone(557, 1332, 599, 1370, clean_x=525)
paste_icon(f"{ICONS}/icon_nav_profile_inactive.png", 32, 577.5, 1350)

# create button overhangs onto the room floor / divider (not flat nav-bar cream),
# so we do NOT rect-clear here -- just paste the new button (very slightly larger
# than the measured old bbox) directly on top to fully cover the old artwork
# without introducing a wrongly-colored background patch.
paste_icon(f"{ICONS}/ui_btn_create.png", 84, 327, 1312)

im.convert("RGB").save(OUT.replace(".png", "_flat.png"))
im.save(OUT)
print("wrote", OUT)
