#!/usr/bin/env python3
"""Canonical pixel builders for 9-slice UI pieces (colors sampled from Codex generations)."""
from PIL import Image

# palette sampled from generated art (panel_keyed / button gens), spec fallbacks
PAL = dict(
    cream="#F5E8D4", cream_hi="#FFF6E3", cream_sh="#DECBA8",
    brown="#5A392B", wood="#A3724D", stitch="#C9713F",
    coral="#D9576B", coral_hi="#F08A9B", coral_sh="#A83E52", coral_dn="#C24C60",
    ghost="#EFE5D0", ghost_sh="#D9C9A8",
    mustard="#E8A33D", mustard_hi="#F5C86B", mustard_sh="#B87E2C",
    terra="#C67F60", terra_hi="#DA9578", terra_sh="#9E5A40",
    slot="#E6D7B8",
)
def C(name):
    h = PAL[name].lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)

T = (0, 0, 0, 0)

def rounded_mask(w, h, r):
    """Set of (x,y) inside a pixel-rounded rect with stepped corner cut radius r."""
    cut = {2: [(0,0),(1,0),(0,1)], 3: [(0,0),(1,0),(2,0),(0,1),(1,1),(0,2)],
           1: [(0,0)], 0: []}[r]
    bad = set()
    for dx, dy in cut:
        bad |= {(dx, dy), (w-1-dx, dy), (dx, h-1-dy), (w-1-dx, h-1-dy)}
    return {(x, y) for y in range(h) for x in range(w) if (x, y) not in bad}

def draw(w, h, r, border, fill, hi=None, sh=None, border_px=1):
    img = Image.new("RGBA", (w, h), T)
    px = img.load()
    m = rounded_mask(w, h, r)
    inner = rounded_mask(w, h, max(r-1, 0))
    for (x, y) in m:
        px[x, y] = C(border)
    for (x, y) in m:
        if all((x+dx, y+dy) in m for dx in range(-border_px, border_px+1)
                                  for dy in range(-border_px, border_px+1)):
            px[x, y] = C(fill)
    # inner bevel highlight (top) and shade (bottom)
    b = border_px
    if hi:
        for x in range(w):
            for y in range(h):
                if px[x, y] == C(fill) and px[x, min(y+h, h-1)] is not None:
                    pass
        for x in range(w):
            # first fill pixel from top in each column
            for y in range(h):
                if px[x, y] == C(fill):
                    px[x, y] = C(hi); break
    if sh:
        for x in range(w):
            for y in range(h-1, -1, -1):
                if px[x, y] == C(fill):
                    px[x, y] = C(sh); break
    return img

def panel(path):
    w = h = 48
    img = draw(w, h, 2, "brown", "cream", hi="cream_hi", sh="cream_sh", border_px=2)
    px = img.load()
    # left bevel column + right shade column (between border and fill zone)
    for y in range(4, 44):
        if px[3, y][:3] == C("cream")[:3]:
            px[3, y] = C("cream_hi")
        if px[44, y][:3] == C("cream")[:3]:
            px[44, y] = C("cream_sh")
    # corner stitches 2x2 terracotta
    for cx, cy in [(5, 5), (41, 5), (5, 41), (41, 41)]:
        for dx in range(2):
            for dy in range(2):
                px[cx+dx, cy+dy] = C("stitch")
    img.save(path)

def topbar(path):
    w, h = 258, 28
    img = Image.new("RGBA", (w, h), C("ghost"))
    px = img.load()
    for x in range(w):
        px[x, 0] = C("brown")
        px[x, 24] = C("wood")
        px[x, 25] = C("brown")
        px[x, 26] = C("brown")
        px[x, 27] = C("terra_sh")
        px[x, 1] = C("cream_hi")
    # avatar slot frame 20x20 at (4,4): rounded square, dark border, darker interior
    fx, fy, fs = 4, 4, 20
    m = rounded_mask(fs, fs, 2)
    inner = rounded_mask(fs, fs, 2)
    for (x, y) in m:
        px[fx+x, fy+y] = C("brown")
    for (x, y) in m:
        if all((x+dx, y+dy) in m for dx in (-1, 0, 1) for dy in (-1, 0, 1)):
            px[fx+x, fy+y] = C("slot")
    img.save(path)

def button(path, fill, hi, sh, w=96, h=24, pressed=False):
    if not pressed:
        img = draw(w, h, 3, "brown", fill, hi=hi, sh=None, border_px=1)
        px = img.load()
        # 2px chunky bottom bevel inside
        for x in range(w):
            ys = [y for y in range(h) if px[x, y][3] > 0]
            if not ys:
                continue
            y1 = max(ys)
            for yy in (y1-1, y1-2):
                if px[x, yy][:3] in (C(fill)[:3], C(hi)[:3]):
                    px[x, yy] = C(sh)
        img.save(path)
    else:
        # pressed: body sits 2px lower, no bottom bevel, darker fill, no highlight
        img = Image.new("RGBA", (w, h), T)
        body = draw(w, h-2, 3, "brown", PRESSED_FILL[fill], hi=None, sh=None, border_px=1)
        img.paste(body, (0, 2))
        img.save(path)

PRESSED_FILL = {"coral": "coral_dn", "ghost": "ghost_sh"}

def chip(path):
    img = draw(48, 16, 2, "brown", "terra", hi="terra_hi", sh="terra_sh", border_px=1)
    img.save(path)

def pip(path, empty=False):
    if empty:
        PAL["_f"], PAL["_h"], PAL["_s"] = "#DDD1B8", "#EDE4D0", "#BFB094"
        img = draw(8, 12, 1, "brown", "_f", hi="_h", sh="_s", border_px=1)
    else:
        img = draw(8, 12, 1, "brown", "mustard", hi="mustard_hi", sh="mustard_sh", border_px=1)
    img.save(path)

if __name__ == "__main__":
    import sys
    out = sys.argv[1]
    panel(f"{out}/ui_panel_frame.png")
    topbar(f"{out}/ui_topbar.png")
    button(f"{out}/ui_btn_primary.png", "coral", "coral_hi", "coral_sh")
    button(f"{out}/ui_btn_primary_pressed.png", "coral", None, None, pressed=True)
    button(f"{out}/ui_btn_secondary.png", "ghost", "cream_hi", "ghost_sh")
    button(f"{out}/ui_btn_secondary_pressed.png", "ghost", None, None, pressed=True)
    chip(f"{out}/ui_chip_overdone.png")
    pip(f"{out}/ui_score_pip.png")
    pip(f"{out}/ui_score_pip_empty.png", empty=True)
    print("built")
