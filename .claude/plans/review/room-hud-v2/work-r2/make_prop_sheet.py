#!/usr/bin/env python3
"""Labeled prop sheet: every delivered prop at contract scale next to the character."""
import os
from PIL import Image, ImageDraw

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
P = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r2/props"
OUT = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r2"
CHAR = f"{ROOT}/Assets/_Game/Art/Pixel/Character/spr_char_idle_01.png"

SCALE = 3
BGC = (72, 76, 68, 255)
GAP = 34
LABEL = 46

char = Image.open(CHAR).convert("RGBA")
char = char.crop(char.split()[3].getbbox())  # 73x191
files = sorted((f[:-4] for f in os.listdir(P) if f.endswith(".png")),
               key=lambda n: -Image.open(f"{P}/{n}.png").height)

# pack rows: max row width for prop area
AREA_W = 1290
items = []
for n in files:
    im = Image.open(f"{P}/{n}.png").convert("RGBA")
    items.append((n, im))

rows, cur, curw = [], [], 0
for n, im in items:
    w = im.width * SCALE
    if cur and curw + w + GAP > AREA_W:
        rows.append(cur)
        cur, curw = [], 0
    cur.append((n, im))
    curw += w + GAP
if cur:
    rows.append(cur)

row_h = [max(im.height * SCALE for _, im in r) + LABEL + 24 for r in rows]
H = max(sum(row_h) + 120, char.height * SCALE + 160)
char_w = char.width * SCALE + 80
W = char_w + AREA_W + 40

canvas = Image.new("RGBA", (W, H), BGC)
d = ImageDraw.Draw(canvas)

# character reference column
cy = 80
char_big = char.resize((char.width * SCALE, char.height * SCALE), Image.NEAREST)
canvas.alpha_composite(char_big, (24, cy))
d.text((24, 30), "CHARACTER = 1.0 U (191 native px)", fill=(255, 255, 255), font_size=26)
d.text((24, cy + char_big.height + 8), "spr_char_idle_01 (game file)", fill=(255, 235, 80), font_size=20)
d.line([(0, cy), (W, cy)], fill=(255, 90, 90, 130), width=2)
d.line([(0, cy + char_big.height), (W, cy + char_big.height)], fill=(255, 90, 90, 130), width=2)

y = 40
for r, rh in zip(rows, row_h):
    x = char_w
    base = y + rh - LABEL - 24  # bottom line of props in this row
    for n, im in r:
        big = im.resize((im.width * SCALE, im.height * SCALE), Image.NEAREST)
        canvas.alpha_composite(big, (x, base - big.height))
        lab = n.replace("spr_prop_", "").replace("spr_decor_", "d·")
        d.text((x, base + 8), lab, fill=(255, 235, 80), font_size=17)
        bb = im.split()[3].getbbox(); ch = bb[3]-bb[1] if bb else im.height
        d.text((x, base + 28), f"{bb[2]-bb[0] if bb else im.width}x{ch}px  {ch/191:.2f}U",
               fill=(205, 205, 205), font_size=15)
        x += big.width + GAP
    y += rh

canvas.convert("RGB").save(f"{OUT}/prop_sheet.png")
print("prop_sheet.png", canvas.size, "props:", len(items))
