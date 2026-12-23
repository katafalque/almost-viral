#!/usr/bin/env python3
"""Labeled contract-scale prop sheet: character at 1:1 native px beside every prop (also 1:1),
whole sheet rendered at 3x nearest for review legibility."""
from PIL import Image, ImageDraw

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
P = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r3/props"
CHAR = f"{ROOT}/Assets/_Game/Art/Pixel/Character/spr_char_idle_01.png"
OUT = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r3/prop_sheet.png"

ROWS = [
    ["spr_prop_bed", "spr_prop_desk", "spr_prop_chair", "spr_prop_shelf"],
    ["spr_prop_rug", "spr_prop_plant", "spr_prop_ringlight_t1", "spr_prop_ringlight_t2", "spr_prop_phone_t2"],
    ["spr_prop_pc_t0", "spr_prop_pc_t1", "spr_prop_pc_t2", "spr_prop_mic_t1", "spr_prop_mic_t2", "spr_prop_phone_t1"],
    ["spr_decor_plaque_1k", "spr_decor_plaque_10k", "spr_decor_plaque_100k", "spr_decor_plaque_1m",
     "spr_decor_frame_1", "spr_decor_frame_2", "spr_decor_frame_3", "spr_decor_frame_4"],
    ["spr_decor_garland", "spr_decor_mug", "spr_decor_books", "spr_decor_succulent"],
]

char = Image.open(CHAR).convert("RGBA")
cb = char.split()[3].getbbox()
char = char.crop(cb)  # 73x191 content

GAP, PAD, LABEL_H = 14, 20, 24
imgs = {}
for row in ROWS:
    for n in row:
        imgs[n] = Image.open(f"{P}/{n}.png").convert("RGBA")

row_ws, row_hs = [], []
for row in ROWS:
    wsum = sum(imgs[n].width for n in row) + GAP * (len(row) - 1)
    hmax = max(imgs[n].height for n in row)
    row_ws.append(wsum); row_hs.append(hmax + LABEL_H)

sheet_w = PAD + char.width + 30 + max(row_ws) + PAD
sheet_h = max(PAD * 2 + char.height + LABEL_H, PAD + sum(row_hs) + GAP * (len(ROWS) - 1) + PAD)
sheet = Image.new("RGBA", (sheet_w, sheet_h), (58, 52, 48, 255))
d = ImageDraw.Draw(sheet)

# character reference column (1:1)
cx, cy = PAD, PAD
sheet.alpha_composite(char, (cx, cy))
d.text((cx, cy + char.height + 2), "char 1.0U=191px", fill=(255, 235, 140, 255))
# 1U ruler line
d.line([cx - 6, cy, cx - 6, cy + 191], fill=(255, 120, 120, 255), width=1)

x0 = PAD + char.width + 30
y = PAD
for row, rh in zip(ROWS, row_hs):
    x = x0
    base = y + rh - LABEL_H  # bottom-align props in the row
    for i, n in enumerate(row):
        im = imgs[n]
        sheet.alpha_composite(im, (x, base - im.height))
        ly = base + 1 + (0 if i % 2 == 0 else 11)
        d.text((x, ly), n.replace("spr_prop_", "").replace("spr_decor_", "d:"), fill=(200, 220, 255, 255))
        x += im.width + GAP
    y += rh + GAP

sheet = sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST)
sheet.save(OUT)
print("prop_sheet:", sheet.size)
