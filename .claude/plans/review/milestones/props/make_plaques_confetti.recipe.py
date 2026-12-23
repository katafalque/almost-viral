#!/usr/bin/env python3
"""Hand-pixel generator: 4 milestone plaques (20x20) + 3 confetti (4x6).
Recipe file — rerun to regenerate deterministically.
Palette: room-wood frame (#AE7E55/#8C6243/#5F4129), cream mat (#F5E8D4/#D8C9AE),
metal ramps per tier, kit coral ribbon for 1m.
"""
from PIL import Image
import os

OUT = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/milestones/props"
FX = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/milestones/fx"
os.makedirs(OUT, exist_ok=True)
os.makedirs(FX, exist_ok=True)

def hx(s):
    return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), 255)

# wood + mat
OUTLINE = hx("#5F4129")
WOOD    = hx("#8C6243")
WOOD_L  = hx("#AE7E55")
WOOD_D  = hx("#6E4C30")
MAT     = hx("#F5E8D4")
MAT_SH  = hx("#D8C9AE")

METALS = {
    "bronze": dict(light=hx("#D29A66"), base=hx("#B0703C"), dark=hx("#7C4A26")),
    "silver": dict(light=hx("#DDE1E4"), base=hx("#ADB3B9"), dark=hx("#767D85")),
    "gold":   dict(light=hx("#F6CC72"), base=hx("#E8A33D"), dark=hx("#A96F22")),
}

CORAL   = hx("#D9576B")
CORAL_D = hx("#A93E52")

W = H = 20
FRAME_H = 16  # frame occupies rows 0..15; rows 16..19 reserved for the 1m ribbon tails

def base_plaque(metal):
    m = METALS[metal]
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = im.load()
    # --- frame ---
    for y in range(FRAME_H):
        for x in range(W):
            on_border = x in (0, W - 1) or y in (0, FRAME_H - 1)
            second = x in (1, W - 2) or y in (1, FRAME_H - 2)
            if on_border:
                px[x, y] = OUTLINE
            elif second:
                # bevel: top+left light, bottom+right dark
                if y == 1 or (x == 1 and y < FRAME_H - 2):
                    px[x, y] = WOOD_L
                elif y == FRAME_H - 2 or x == W - 2:
                    px[x, y] = WOOD_D
                else:
                    px[x, y] = WOOD
            else:
                px[x, y] = MAT
    # inner mat shadow (top row of mat + left col of mat)
    for x in range(2, W - 2):
        px[x, 2] = MAT_SH
    for y in range(2, FRAME_H - 2):
        px[2, y] = MAT_SH
    # --- disc: centered in mat area x2..17, y2..13 -> center (9.5, 7.5) ---
    cx, cy, r = 9.5, 7.5, 4.3
    for y in range(2, FRAME_H - 2):
        for x in range(2, W - 2):
            dx, dy = x + 0.5 - cx - 0.5, y + 0.5 - cy - 0.5  # sample at pixel center vs (9.5,7.5)
            d2 = (x - cx) ** 2 + (y - cy) ** 2
            if d2 <= r * r:
                # rim-only shading: light arc top-left rim, dark arc bottom-right rim
                on_rim = d2 >= (r - 0.9) ** 2
                if on_rim and (x - cx) + (y - cy) <= -3.2:
                    px[x, y] = m["light"]
                elif on_rim and (x - cx) + (y - cy) >= 3.2:
                    px[x, y] = m["dark"]
                else:
                    px[x, y] = m["base"]
    # rim: darken disc boundary pixels lightly on bottom-right arc
    # --- play triangle (points right), dark tone, centered on disc ---
    tri = {8: range(5, 10), 9: range(6, 9), 10: range(7, 8)}
    for x, ys in tri.items():
        for y in ys:
            px[x, y] = m["dark"]
    return im

def add_ribbon(im):
    """Coral rosette ribbon hanging below frame bottom, centered."""
    px = im.load()
    # knot on frame bottom border rows 14-15, centered
    for x in (8, 9, 10, 11):
        px[x, 14] = CORAL
        px[x, 15] = CORAL_D if x in (8, 11) else CORAL
    # single wide tail rows 16-18, V-notch at row 19
    for y in (16, 17, 18):
        for x in (8, 9, 10, 11):
            px[x, y] = CORAL
        px[11, y] = CORAL_D
    px[8, 19] = CORAL_D
    px[11, 19] = CORAL_D
    return im

plaques = {
    "spr_decor_plaque_1k": base_plaque("bronze"),
    "spr_decor_plaque_10k": base_plaque("silver"),
    "spr_decor_plaque_100k": base_plaque("gold"),
    "spr_decor_plaque_1m": add_ribbon(base_plaque("gold")),
}
for name, im in plaques.items():
    im.save(f"{OUT}/{name}.png")

# --- confetti 4x6 ---
def confetti(main, dark, parallelogram=False):
    im = Image.new("RGBA", (4, 6), (0, 0, 0, 0))
    px = im.load()
    if not parallelogram:
        for y in range(6):
            for x in range(4):
                px[x, y] = dark if y == 5 else main
    else:
        # skewed: rows 0-2 use x0-2, rows 3-5 use x1-3
        for y in range(6):
            xs = range(0, 3) if y < 3 else range(1, 4)
            for x in xs:
                px[x, y] = dark if y == 5 else main
    return im

confetti(CORAL, CORAL_D).save(f"{FX}/spr_fx_confetti_01.png")
confetti(hx("#E8A33D"), hx("#B0742A"), parallelogram=True).save(f"{FX}/spr_fx_confetti_02.png")
confetti(hx("#F5E8D4"), hx("#D8C9AE")).save(f"{FX}/spr_fx_confetti_03.png")
print("written")
