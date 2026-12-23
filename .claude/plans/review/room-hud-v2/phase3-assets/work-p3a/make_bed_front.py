#!/usr/bin/env python3
"""spr_prop_bed_front.png — deterministic crop of spr_prop_bed.png (SPEC-room-v2 §7).
Keeps: (a) full-width front band y>=Y_BAND (mattress front lip + rail + legs),
(b) right arm columns x>=X_ARM all rows, (c) draped-throw pixels above the band
(olive classifier + dark-plum outline pixels 8-adjacent to olive, restricted to
the throw x-window). All kept pixels are byte-identical source pixels in place;
everything else alpha 0. Canvas = full source canvas (same anchor as the bed)."""
from PIL import Image

SRC = '../../mockups-r3/props/spr_prop_bed.png'
OUT = '../spr_prop_bed_front.png'
Y_BAND = 39        # first row of the mattress front lip (edge highlight row)
X_ARM  = 170       # left edge of the right-arm region (kept full height)
THROW_X0, THROW_X1 = 130, 170   # throw search window for y < Y_BAND

im = Image.open(SRC).convert('RGBA')
W, H = im.size
src = im.load()

def olive(p):
    r, g, b, a = p
    return a > 0 and r > 90 and (r - g) < 30 and (g - b) > 20

def plum(p):
    r, g, b, a = p
    return a > 0 and r > g and b > g and (b - g) > 20

keep = [[False]*W for _ in range(H)]
for y in range(H):
    for x in range(W):
        if src[x, y][3] == 0:
            continue
        if y >= Y_BAND or x >= X_ARM:
            keep[y][x] = True
        elif THROW_X0 <= x < THROW_X1 and olive(src[x, y]):
            keep[y][x] = True

# plum outline pixels 8-adjacent to an accepted olive pixel (throw window only)
added = True
while added:
    added = False
    for y in range(Y_BAND):
        for x in range(THROW_X0, THROW_X1):
            if keep[y][x] or not plum(src[x, y]):
                continue
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    ny, nx = y+dy, x+dx
                    if 0 <= ny < H and 0 <= nx < W and keep[ny][nx] and olive(src[nx, ny]):
                        keep[y][x] = True; added = True; break
                if keep[y][x]: break

out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
dst = out.load()
n = 0
for y in range(H):
    for x in range(W):
        if keep[y][x]:
            dst[x, y] = src[x, y]; n += 1
out.save(OUT, optimize=True)
print(f'kept {n} px on {W}x{H} canvas -> {OUT}')
