#!/usr/bin/env python3
"""Celebrate pipeline (selfie/walk-proven recipe):
raw -> key (modal-tone +/-2, warmth exclusion R-B>6, bg-adjacency pockets)
    -> scale-fix vs idle anchor -> Lanczos->1024 -> center-crop 1020 -> exact 1/5 NN -> 204
    -> de-speckle (boundary orphans, interior near-white -> local median; gold/glint protect)
    -> integer-translate registration.
Usage: process.py <raw.png> <out204.png> [--target-bottom N] [--cx N]
"""
import sys
import numpy as np
from PIL import Image
from collections import Counter
from scipy import ndimage

SG = "/private/tmp/claude-501/-Users-alperen-Documents-Katafalk-Influence/cfc935e1-ffda-405b-905d-a2dd130d07bd/scratchpad/celebgen"

def load(p):
    return np.array(Image.open(p).convert("RGBA"))

def key_raw(a):
    """Return RGBA with keyed background. Handles real-alpha and checkerboard/solid bg."""
    al = a[..., 3]
    if (al < 128).any():  # real alpha present
        out = a.copy()
        out[..., 3] = np.where(al >= 128, 255, 0)
        out[out[..., 3] == 0] = 0
        return out
    rgb = a[..., :3].astype(int)
    h, w = rgb.shape[:2]
    # near-white neutral background (soft gradient 246-255 seen on celebrate raws)
    tone_mask = (rgb.min(axis=2) >= 238) & ((rgb.max(axis=2) - rgb.min(axis=2)) <= 3)
    # background = tone pixels connected to border
    lbl, n = ndimage.label(tone_mask)
    border_labels = set(lbl[0]) | set(lbl[-1]) | set(lbl[:, 0]) | set(lbl[:, -1])
    border_labels.discard(0)
    bg = np.isin(lbl, list(border_labels))
    # enclosed pockets: tone-matching, NOT warm (cream knit is warm: R-B>6), small, adjacent to bg
    warm = (rgb[..., 0] - rgb[..., 2]) > 6
    pocket_cand = tone_mask & ~bg & ~warm
    lbl2, n2 = ndimage.label(pocket_cand)
    bg_dil = ndimage.binary_dilation(bg, iterations=2)
    for i in range(1, n2 + 1):
        comp = lbl2 == i
        sz = comp.sum()
        # remove enclosed neutral pockets: any size if bg-adjacent, or >=300 anywhere
        # (eye glints / knit glints are tiny AND warm-adjacent; big neutral pockets are bg remnants)
        if sz >= 300 or (comp & bg_dil).any():
            bg |= comp
    out = a.copy()
    out[..., 3] = np.where(bg, 0, 255)
    out[out[..., 3] == 0] = 0
    return out

def content_metrics(a, exclude_shadow=False):
    al = a[..., 3]
    ys, xs = np.nonzero(al)
    return xs.min(), xs.max(), ys.min(), ys.max()

def to_204(a1024c):
    """a1024c: RGBA numpy already 1024x1024 keyed. crop 1020 center, NN 1/5."""
    img = Image.fromarray(a1024c)
    img = img.crop((2, 2, 1022, 1022))
    img = img.resize((204, 204), Image.NEAREST)
    b = np.array(img)
    b[..., 3] = np.where(b[..., 3] >= 128, 255, 0)
    b[b[..., 3] == 0] = 0
    return b

def despeckle(b, protect_boxes=()):
    al = b[..., 3]
    # boundary orphans: opaque pixels with <=1 opaque neighbor (8-conn), iterated
    removed_b = 0
    for _ in range(3):
        op = al > 0
        nb = ndimage.convolve(op.astype(int), np.ones((3, 3), int), mode="constant") - op.astype(int)
        orphan = op & (nb <= 1)
        for (x0, x1, y0, y1) in protect_boxes:
            orphan[y0:y1, x0:x1] = False
        if not orphan.any():
            break
        removed_b += int(orphan.sum())
        al[orphan] = 0
        b[orphan] = 0
    # interior near-white speckle -> local 5x5 median of opaque neighbors
    rgb = b[..., :3].astype(int)
    op = al > 0
    interior = ndimage.binary_erosion(op, iterations=2)
    nearwhite = interior & (rgb.min(axis=2) > 235) & (np.abs(rgb[..., 0] - rgb[..., 2]) < 8)
    # glint protection: only recolor near-white clusters of >=6 px (eye/gold glints are 1-4 px)
    lblw, nw_n = ndimage.label(nearwhite, structure=np.ones((3, 3)))
    for i in range(1, nw_n + 1):
        if (lblw == i).sum() < 6:
            nearwhite[lblw == i] = False
    fixed = 0
    ys, xs = np.nonzero(nearwhite)
    for y, x in zip(ys, xs):
        y0, y1, x0, x1 = max(0, y - 2), y + 3, max(0, x - 2), x + 3
        patch = b[y0:y1, x0:x1]
        m = (patch[..., 3] > 0)
        vals = patch[m][:, :3]
        vals = vals[~((vals.min(axis=1) > 235))]
        if len(vals) >= 5:
            b[y, x, :3] = np.median(vals, axis=0).astype(np.uint8)
            fixed += 1
    return b, removed_b, fixed

def register(b, target_cx, target_bottom):
    al = b[..., 3]
    ys, xs = np.nonzero(al)
    cx = round((xs.min() + xs.max()) / 2)
    bot = ys.max()
    dx, dy = int(target_cx - cx), int(target_bottom - bot)
    out = np.zeros_like(b)
    src = b[max(0, -dy):204 - max(0, dy), max(0, -dx):204 - max(0, dx)]
    out[max(0, dy):max(0, dy) + src.shape[0], max(0, dx):max(0, dx) + src.shape[1]] = src
    return out, dx, dy

if __name__ == "__main__":
    raw_p, out_p = sys.argv[1], sys.argv[2]
    target_bottom = int(sys.argv[sys.argv.index("--target-bottom") + 1]) if "--target-bottom" in sys.argv else 196
    target_cx = int(sys.argv[sys.argv.index("--cx") + 1]) if "--cx" in sys.argv else 102
    scale = float(sys.argv[sys.argv.index("--scale") + 1]) if "--scale" in sys.argv else 1.0

    a = load(raw_p)
    k = key_raw(a)
    x0, x1, y0, y1 = content_metrics(k)
    print(f"keyed bbox @raw{a.shape[1]}: x[{x0},{x1}] y[{y0},{y1}] h={y1-y0+1}")
    img = Image.fromarray(k)
    if scale != 1.0:
        nw, nh = round(img.width * scale), round(img.height * scale)
        img = img.resize((nw, nh), Image.LANCZOS)
        # re-center onto canvas of original size
        canvas = Image.new("RGBA", (a.shape[1], a.shape[0]), (0, 0, 0, 0))
        canvas.paste(img, ((canvas.width - nw) // 2, (canvas.height - nh) // 2), img)
        img = canvas
    if img.width != 1024:
        img = img.resize((1024, 1024), Image.LANCZOS)
    a1024 = np.array(img)
    a1024[..., 3] = np.where(a1024[..., 3] >= 128, 255, 0)
    a1024[a1024[..., 3] == 0] = 0
    Image.fromarray(a1024).save(raw_p.replace("_raw.png", "_1024.png"))
    b = to_204(a1024)
    b, rb, fi = despeckle(b)
    b, dx, dy = register(b, target_cx, target_bottom)
    al = b[..., 3]
    ys, xs = np.nonzero(al)
    print(f"204 bbox: x[{xs.min()},{xs.max()}] y[{ys.min()},{ys.max()}] cx={(xs.min()+xs.max())/2} "
          f"despeckle bnd={rb} int={fi} translate=({dx},{dy}) alpha={np.unique(al)}")
    Image.fromarray(b).save(out_p)
