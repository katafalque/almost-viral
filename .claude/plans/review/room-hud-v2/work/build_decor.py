#!/usr/bin/env python3
"""Hand-pixelled new decor sprites for room-hud-v2 mockups (1x pixel grid).

Palette is sampled from the existing kit for harmony:
  terracotta  #d7805c / shade #c5724f / dark #a85c40  (bed blanket family)
  cream       #e6d7c2 / shade #c6b099                 (bed sheet family)
  wood        #a8683a / dark #6f4522                  (desk family)
  sage        #8e906e / dark #6f7355                  (plant family)
  butter glow #fcecd4 / #f0c878                       (ringlight family)
All new sprites: flat 2-3 tone ramps, no pure #000/#FFF fills, hard alpha edges.
Outputs -> mockups/decor/ (mockup-only until human approves an option).
"""
from PIL import Image, ImageDraw
import os

OUT = os.path.join(os.path.dirname(__file__), "..", "mockups", "decor")
os.makedirs(OUT, exist_ok=True)

TERRA = (215, 128, 92, 255)
TERRA_SH = (197, 114, 79, 255)
TERRA_DK = (168, 92, 64, 255)
CREAM = (230, 215, 194, 255)
CREAM_SH = (198, 176, 153, 255)
WOOD = (168, 104, 58, 255)
WOOD_DK = (111, 69, 34, 255)
SAGE = (142, 144, 110, 255)
SAGE_DK = (111, 115, 85, 255)
BUTTER = (240, 200, 120, 255)
BUTTER_HI = (252, 236, 212, 255)
PEACH = (235, 160, 120, 255)
PINK = (228, 160, 160, 255)
BLUE = (180, 197, 217, 255)  # char jeans blue for one poster accent
CLEAR = (0, 0, 0, 0)


def new(w, h):
    return Image.new("RGBA", (w, h), CLEAR)


# ---------------------------------------------------------------- rug (oval)
def rug():
    w, h = 132, 46
    im = new(w, h)
    d = ImageDraw.Draw(im)
    d.ellipse([0, 0, w - 1, h - 1], fill=TERRA_SH)          # border
    d.ellipse([5, 4, w - 6, h - 5], fill=CREAM)             # field
    d.ellipse([16, 9, w - 17, h - 10], outline=TERRA, width=2)  # inner ring
    # simple lozenge motif row
    for cx in range(34, w - 30, 16):
        d.polygon([(cx, 19), (cx + 4, 23), (cx, 27), (cx - 4, 23)], fill=SAGE)
    # bottom shade rows for a hint of thickness
    d.arc([0, 0, w - 1, h - 1], 30, 150, fill=TERRA_DK, width=2)
    im.save(os.path.join(OUT, "spr_decor_rug.png"))


# ------------------------------------------------------------- poster A (sun)
def poster_sun():
    w, h = 32, 42
    im = new(w, h)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w - 1, h - 1], fill=WOOD_DK)          # frame
    d.rectangle([2, 2, w - 3, h - 3], fill=CREAM)            # paper
    # flat banded sunset arch
    d.rectangle([4, 4, w - 5, 20], fill=PEACH)
    d.ellipse([11, 6, 20, 15], fill=BUTTER)                  # sun
    d.rectangle([4, 17, w - 5, 20], fill=TERRA_SH)
    d.rectangle([4, 21, w - 5, 23], fill=SAGE)               # horizon band
    # ground + tiny house
    d.rectangle([4, 24, w - 5, 37], fill=CREAM)
    d.rectangle([12, 28, 19, 34], fill=TERRA)
    d.polygon([(11, 28), (20, 28), (15, 24)], fill=WOOD_DK)
    im.save(os.path.join(OUT, "spr_decor_poster_sun.png"))


# ----------------------------------------------------------- poster B (heart)
def poster_heart():
    w, h = 26, 34
    im = new(w, h)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w - 1, h - 1], fill=WOOD)             # frame
    d.rectangle([2, 2, w - 3, h - 3], fill=BLUE)             # paper
    # chunky pixel heart (like counter)
    hx, hy = 7, 8
    heart = ["_XX_XX_", "XXXXXXX", "XXXXXXX", "_XXXXX_", "__XXX__", "___X___"]
    for r, row in enumerate(heart):
        for c, ch in enumerate(row):
            if ch == "X":
                d.rectangle([hx + c * 2 - 2, hy + r * 2, hx + c * 2 - 1, hy + r * 2 + 1], fill=TERRA)
    d.rectangle([7, 24, 18, 26], fill=CREAM)                 # caption bar
    im.save(os.path.join(OUT, "spr_decor_poster_heart.png"))


# ------------------------------------------------- fairy-light string (warm)
def fairy_lights():
    w, h = 200, 16
    im = new(w, h)
    d = ImageDraw.Draw(im)
    # scalloped wire: two dips
    import math
    for x in range(w):
        y = int(4 + 5 * abs(math.sin(x * math.pi / 100)))
        d.point((x, y), fill=WOOD_DK)
    bulbs = [(10, BUTTER), (35, PINK), (60, PEACH), (85, BUTTER), (110, PINK),
             (135, PEACH), (160, BUTTER), (185, PINK)]
    for bx, col in bulbs:
        by = int(4 + 5 * abs(math.sin(bx * math.pi / 100)))
        d.rectangle([bx - 1, by, bx, by + 1], fill=WOOD_DK)          # cap
        d.ellipse([bx - 2, by + 2, bx + 2, by + 6], fill=col)        # bulb
        d.point((bx - 1, by + 3), fill=BUTTER_HI)                    # glint
    im.save(os.path.join(OUT, "spr_decor_fairy_lights.png"))


# --------------------------------------------------------- windowsill plant
def sill_plant():
    w, h = 14, 15
    im = new(w, h)
    d = ImageDraw.Draw(im)
    d.rectangle([3, 9, 10, 14], fill=TERRA_SH)               # pot
    d.rectangle([2, 9, 11, 10], fill=TERRA)                  # rim
    d.rectangle([4, 13, 9, 14], fill=TERRA_DK)               # pot shade
    # succulent blob
    d.ellipse([3, 2, 10, 9], fill=SAGE)
    d.ellipse([5, 1, 8, 5], fill=SAGE_DK)
    d.point((5, 4), fill=(168, 172, 134, 255))
    im.save(os.path.join(OUT, "spr_decor_sill_plant.png"))


if __name__ == "__main__":
    rug(); poster_sun(); poster_heart(); fairy_lights(); sill_plant()
    print("decor sprites written to", os.path.abspath(OUT))
