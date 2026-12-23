#!/usr/bin/env python3
"""Hand-pixelled UI kit assets for PLAN-ui-layout-v2 Phase 1.
Palette sampled from live kit PNGs (Assets/_Game/Art/UIPixel)."""
from PIL import Image
import numpy as np, os

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
OUT = f"{ROOT}/.claude/plans/review/ui-layout-v2/kit"
os.makedirs(OUT, exist_ok=True)

# ---- palette (sampled from kit) ----
T  = (0, 0, 0, 0)          # transparent
OL = (90, 57, 43, 255)     # UI frame outline  #5A392B
OI = (75, 43, 32, 255)     # icon outline      #4B2B20
CR = (239, 229, 208, 255)  # cream fill        #EFE5D0
CH = (255, 246, 227, 255)  # cream highlight   #FFF6E3
CS = (217, 201, 168, 255)  # cream shade       #D9C9A8
FI = (249, 232, 196, 255)  # icon cream fill   #F9E8C4
FS = (209, 189, 155, 255)  # icon cream shade  #D1BD9B
PK = (217, 87, 107, 255)   # primary pink      #D9576B
PH = (240, 138, 155, 255)  # pink highlight    #F08A9B
PS = (168, 62, 82, 255)    # pink shade        #A83E52
PP = (194, 76, 96, 255)    # pink pressed      #C24C60
AM = (241, 171, 35, 255)   # amber             #F1AB23
AH = (245, 200, 107, 255)  # amber highlight   #F5C86B
AS = (184, 126, 44, 255)   # amber shade       #B87E2C
AO = (114, 76, 30, 255)    # amber dark        #724C1E
BR = (163, 114, 77, 255)   # warm brown edge   #A3724D
BW = (158, 90, 64, 255)    # warm under-edge   #9E5A40

KEY = {'.': T, 'o': OI, 'O': OL, 'F': FI, 'W': CH, 's': FS, 'A': AM, 'h': AH,
       'd': AS, 'D': AO, 'P': PK, 'p': PH, 'k': PS, 'C': CR, 'S': CS}

def from_map(rows, key=KEY):
    h, w = len(rows), len(rows[0])
    for i, r in enumerate(rows):
        assert len(r) == w, f"row {i} len {len(r)} != {w}: {r!r}"
    img = Image.new("RGBA", (w, h), T)
    px = img.load()
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            px[x, y] = key[c]
    return img

def save(img, name):
    img.save(f"{OUT}/{name}.png")
    a = np.asarray(img)
    assert set(np.unique(a[..., 3])) <= {0, 255}, f"{name}: bad alpha"
    print(f"{name}.png {img.size}")

def hollow(img, keep=(OI, OL, AO)):
    """Derive inactive (outline-only) icon from active."""
    a = np.asarray(img).copy()
    m = np.zeros(a.shape[:2], bool)
    for c in keep:
        m |= (a == np.array(c)).all(axis=2)
    a[~m] = (0, 0, 0, 0)
    return Image.fromarray(a)

# ================= nav bar strip (258x40, 9-slice) =================
bar = Image.new("RGBA", (258, 40), CR)
px = bar.load()
for x in range(258):
    px[x, 0] = BW
    px[x, 1] = OL
    px[x, 2] = OL
    px[x, 3] = BR
    px[x, 4] = CH
save(bar, "ui_navbar")  # slice: L4 R4 T6 B2 (uniform: any insets fine)

# ================= nav icons 16x16 =================
home = from_map([
    "................",
    "......oooo......",
    ".....oFFFFo.....",
    "....oFWFFFFo....",
    "...oFWFFFFFFo...",
    "..oFWFFFFFFFFo..",
    ".oFWFFFFFFFFFFo.",
    ".oooFFFFFFFFooo.",
    "..oFFFFFFFFFFo..",
    "..oFFooooooFFo..",
    "..oFFoAAAdoFFo..",
    "..oFFoAAAdoFFo..",
    "..oFFoAAAdoFFo..",
    "..ossoAAAdosso..",
    "..oooooooooooo..",
    "................",
])
save(home, "icon_nav_home_active")
save(hollow(home), "icon_nav_home_inactive")

# feed = grid of 4 rounded tiles
tile = [
    ".ooooo.",
    "oFWFFFo",
    "oWFFFFo",
    "oFFFFFo",
    "oFFFFFo",
    "oFFFsFo",
    ".ooooo.",
]
feed_rows = []
for y in range(16):
    if y in (0, 15):
        feed_rows.append("." * 16)
    else:
        yy = y - 1
        if yy < 7:
            row = "." + tile[yy] + tile[yy] + "."
        elif yy == 7:
            row = "." * 16
        else:
            row = "." + tile[yy - 8] + tile[yy - 8] + "."
        feed_rows.append(row)
feed = from_map(feed_rows)
save(feed, "icon_nav_feed_active")
save(hollow(feed), "icon_nav_feed_inactive")

shop = from_map([
    "................",
    ".....oooooo.....",
    "....oo....oo....",
    "....o......o....",
    "..oooooooooooo..",
    "..oFWFFFFFFFFo..",
    "..oWFFFFFFFFFo..",
    "..oFFFFFFFFFFo..",
    "..oFFFAAAAFFFo..",
    "..oFFFAAAdFFFo..",
    "..oFFFFFFFFFFo..",
    "..oFFFFFFFFFFo..",
    "..osssssssssso..",
    "..oooooooooooo..",
    "................",
    "................",
])
save(shop, "icon_nav_shop_active")
save(hollow(shop), "icon_nav_shop_inactive")

# profile: active derives from live icon_profile (identity), inactive hand-hollowed
prof = Image.open(f"{ROOT}/Assets/_Game/Art/UIPixel/icon_profile.png").convert("RGBA")
# snap to exact alpha + palette (source has near-dup shades)
pa = np.asarray(prof).copy()
pal = [OI, FI, FS, (79, 38, 40, 255)]
for y in range(16):
    for x in range(16):
        r, g, b, al = pa[y, x]
        if al < 128:
            pa[y, x] = (0, 0, 0, 0)
        else:
            best = min(pal, key=lambda c: (int(r)-c[0])**2+(int(g)-c[1])**2+(int(b)-c[2])**2)
            pa[y, x] = best
prof = Image.fromarray(pa)
save(prof, "icon_nav_profile_active")
save(hollow(prof, keep=(OI, (79, 38, 40, 255))), "icon_nav_profile_inactive")

# active-tab underline dot (6x4)
dot = from_map([
    ".oooo.",
    "oPppPo",
    "oPPPPo",
    ".oooo.",
], key={'.': T, 'o': OL, 'P': PK, 'p': PH})
save(dot, "ui_nav_dot")

# ================= center CREATE button 36x36 (+pressed) =================
def create_btn(pressed):
    s = 36
    img = Image.new("RGBA", (s, s), T)
    px = img.load()
    c = (s - 1) / 2
    R = 17.0
    fill = PP if pressed else PK
    for y in range(s):
        for x in range(s):
            r = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
            if r <= R - 1.2:
                px[x, y] = fill
            elif r <= R:
                px[x, y] = OL
    # inner highlight arc (top-left) / shade arc (bottom)
    if not pressed:
        for y in range(s):
            for x in range(s):
                r = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
                if R - 3.4 < r <= R - 1.2:
                    if (x - c) + (y - c) < -8:
                        px[x, y] = PH
                    elif (y - c) > 10:
                        px[x, y] = PS
    # amber plus (bars 4 wide, 14 long) with dark amber under-edge
    off = 1 if pressed else 0
    x0, x1 = 16, 20   # vertical bar cols 16..19
    y0, y1 = 11 + off, 25 + off
    for y in range(y0, y1):
        for x in range(x0, x1):
            px[x, y] = AM
    for y in range(16 + off, 20 + off):
        for x in range(11, 25):
            px[x, y] = AM
    # plus shading: bottom+right edge dark amber, top-left highlight
    def at(x, y):
        return px[x, y]
    for y in range(s):
        for x in range(s):
            if at(x, y) == AM:
                below = at(x, y + 1) if y + 1 < s else T
                right = at(x + 1, y) if x + 1 < s else T
                above = at(x, y - 1) if y > 0 else T
                left = at(x - 1, y) if x > 0 else T
                if below not in (AM, AS, AO):
                    px[x, y] = AO
                elif above not in (AM,):
                    px[x, y] = AH if not pressed else AM
    return img

save(create_btn(False), "ui_btn_create")
save(create_btn(True), "ui_btn_create_pressed")

# ================= stat chip icons =================
# followers: person + heart
fol = np.asarray(prof).copy()
heart = [
    ".oo.oo.",
    "opPoPPo",
    "oPPPPPo",
    ".oPPPo.",
    "..oPo..",
    "...o...",
]
hk = {'.': None, 'o': OI, 'P': PK, 'p': PH}
for hy, row in enumerate(heart):
    for hx, ch in enumerate(row):
        c = hk[ch]
        if c:
            fol[hy + 0, hx + 9] = c
save(Image.fromarray(fol), "icon_stat_followers")

coin = from_map([
    "................",
    ".....oooooo.....",
    "...oohhhhhhoo...",
    "..ohhhAAAAAAoo..",
    ".ohhAAAAAAAAAo..",
    ".ohAAAddddAAdo..",
    "ohAAAdAAAAoAAdo.",
    "ohAAAdAAooAAAdo.",
    "ohAAAAddAAAAAdo.",
    "ohAAAAAAddAAAdo.",
    "ohAAAoAAAAdAAdo.",
    ".oAAAAoodAAAdo..",
    ".odAAAAAAAAAdo..",
    "..oddddddddddo..",
    "...oooooooooo...",
    "................",
])
save(coin, "icon_stat_coin")

# ================= chips & badge =================
def chip(w, h, fill, hi, sh):
    rows = []
    for y in range(h):
        if y == 0 or y == h - 1:
            rows.append(".." + "O" * (w - 4) + "..")
        elif y == 1:
            rows.append(".O" + "H" * (w - 4) + "O.")
        elif y == 2:
            rows.append("OH" + "F" * (w - 4) + "HO")
        elif y == h - 3:
            rows.append("OS" + "F" * (w - 4) + "SO")
        elif y == h - 2:
            rows.append(".O" + "S" * (w - 4) + "O.")
        else:
            rows.append("O" + "F" * (w - 2) + "O")
    return from_map(rows, key={'.': T, 'O': OL, 'H': hi, 'F': fill, 'S': sh})

save(chip(48, 16, CR, CH, CS), "ui_chip_info")     # cream: stat chips / pip tray / day chip
save(chip(48, 16, AM, AH, AS), "ui_chip_reach")    # amber: +reach buff chip

# live badge 22x12, pink, baked dot
badge = chip(22, 12, PK, PH, PS)
bp = badge.load()
for (x, y) in [(4, 4), (5, 4), (6, 4), (3, 5), (4, 5), (5, 5), (6, 5), (7, 5),
               (3, 6), (4, 6), (5, 6), (6, 6), (7, 6), (4, 7), (5, 7), (6, 7)]:
    bp[x, y] = CH
save(badge, "ui_badge_live")

print("done")
