#!/usr/bin/env python3
"""Hand-authored kit addendum icons: icon_chevron_right, icon_arrow_up_right.
Kit palette: outline 5A392B, fill F9E8C3, shade D1BD9B. 16x16, hard alpha."""
from PIL import Image

OUT = (0x5A, 0x39, 0x2B, 255)   # kit brown outline
FIL = (0xF9, 0xE8, 0xC3, 255)   # cream fill (sampled icon_share/profile)
SHD = (0xD1, 0xBD, 0x9B, 255)   # shade (sampled icon_profile)

def build(fill_px, size=16):
    fill = set(fill_px)
    # outline = 4-neighbour dilation minus fill
    outline = set()
    for (x, y) in fill:
        for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)):
            p = (x+dx, y+dy)
            if p not in fill:
                outline.add(p)
    img = Image.new("RGBA", (size, size), (0,0,0,0))
    px = img.load()
    for (x, y) in outline:
        if 0 <= x < size and 0 <= y < size:
            px[x, y] = OUT
    for (x, y) in fill:
        # shade: fill pixels whose south neighbour is outline (bottom-facing edge)
        if (x, y+1) not in fill:
            px[x, y] = SHD
        else:
            px[x, y] = FIL
    return img

def runs(rows):
    """rows: list of (y, x0, x1) inclusive -> pixel set"""
    s = set()
    for y, x0, x1 in rows:
        for x in range(x0, x1+1):
            s.add((x, y))
    return s

# --- chevron right: two 3px-wide diagonal arms, apex pointing RIGHT ---
chevron = runs([
    (2, 5, 7), (3, 6, 8), (4, 7, 9), (5, 8, 10), (6, 9, 11), (7, 10, 12),
    (8, 10, 12), (9, 9, 11), (10, 8, 10), (11, 7, 9), (12, 6, 8), (13, 5, 7),
])

# --- arrow up-right (variant A2): solid triangular head, right-angle corner at
# (13,2), legs 6 (x >= y+6); 3px-wide shaft centered on the symmetry axis x+y=15 ---
head = {(x, y) for y in range(2, 8) for x in range(y + 6, 14)}
shaft = {(x, y) for y in range(5, 13) for x in range(14 - y, 17 - y)}
arrow = head | shaft

import sys
dst = sys.argv[1]
build(chevron).save(f"{dst}/icon_chevron_right.png")
build(arrow).save(f"{dst}/icon_arrow_up_right.png")
print("written")
