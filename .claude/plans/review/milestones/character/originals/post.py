#!/usr/bin/env python3
"""Post pass at 204: neutral-light edge-halo removal + detached speck removal + re-register.
Usage: post.py <in204.png> <out204.png> [--target-bottom N] [--cx N]"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage
sys.path.insert(0, "/private/tmp/claude-501/-Users-alperen-Documents-Katafalk-Influence/cfc935e1-ffda-405b-905d-a2dd130d07bd/scratchpad/celebgen")
from process import register

inp, outp = sys.argv[1], sys.argv[2]
tb = int(sys.argv[sys.argv.index("--target-bottom") + 1]) if "--target-bottom" in sys.argv else 196
cx = int(sys.argv[sys.argv.index("--cx") + 1]) if "--cx" in sys.argv else 102

b = np.array(Image.open(inp).convert("RGBA"))
hr = 0
for _ in range(2):
    al = b[..., 3]
    rgb = b[..., :3].astype(int)
    op = al > 0
    trans_adj = ndimage.binary_dilation(~op) & op
    halo = trans_adj & (rgb.min(axis=2) > 228) & ((rgb[..., 0] - rgb[..., 2]) < 10) & ((rgb.max(axis=2) - rgb.min(axis=2)) < 12)
    if not halo.any():
        break
    b[halo] = 0
    hr += int(halo.sum())
al = b[..., 3]
op = al > 0
lbl, n = ndimage.label(op, structure=np.ones((3, 3)))
sizes = ndimage.sum(op, lbl, range(1, n + 1))
main = sizes.argmax() + 1
det = 0
for i in range(1, n + 1):
    if i != main and sizes[i - 1] < 20:
        b[lbl == i] = 0
        det += int(sizes[i - 1])
b, dx, dy = register(b, cx, tb)
al = b[..., 3]
ys, xs = np.nonzero(al)
semi = int(((al > 0) & (al < 255)).sum())
print(f"post: bbox x[{xs.min()},{xs.max()}] y[{ys.min()},{ys.max()}] cx={(xs.min()+xs.max())/2} "
      f"halo={hr} detached={det} translate=({dx},{dy}) alpha={np.unique(al)} semi={semi}")
Image.fromarray(b).save(outp)
