#!/usr/bin/env python3
"""Deterministic pixel-grid snap v2: majority-vote block downscale.
Classifies every source pixel to the nearest fixed palette color (or
transparent), then downsamples to the target NxN grid by per-block majority
vote instead of averaging, so a thin one-native-pixel outline stroke is not
diluted into a false blended color. Post-process only: no new art invented,
operates on an already forge-generated, already chroma-keyed image.
"""
import argparse
from collections import Counter
from PIL import Image

def nearest(rgb, palette_rgb):
    r, g, b = rgb
    best, bestd = None, None
    for hexcode, (pr, pg, pb) in palette_rgb.items():
        d = (r - pr) ** 2 + (g - pg) ** 2 + (b - pb) ** 2
        if bestd is None or d < bestd:
            bestd, best = d, hexcode
    return best

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--input", required=True)
    ap.add_argument("--output", required=True)
    ap.add_argument("--size", type=int, required=True)
    ap.add_argument("--palette", required=True)
    ap.add_argument("--alpha-threshold", type=int, default=110)
    ap.add_argument("--opaque-fraction", type=float, default=0.35,
                     help="min fraction of opaque source pixels in a block to keep it opaque")
    args = ap.parse_args()

    palette_rgb = {}
    for p in args.palette.split(","):
        p = p.strip().upper()
        if not p:
            continue
        palette_rgb[p] = (int(p[0:2], 16), int(p[2:4], 16), int(p[4:6], 16))

    src = Image.open(args.input).convert("RGBA")
    w, h = src.size
    n = args.size
    bw = w / n
    bh = h / n
    px = src.load()

    # Pre-classify every source pixel.
    labels = [[None] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < args.alpha_threshold:
                labels[y][x] = None
            else:
                labels[y][x] = nearest((r, g, b), palette_rgb)

    out = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    outpx = out.load()
    for oy in range(n):
        y0 = int(oy * bh)
        y1 = max(y0 + 1, int((oy + 1) * bh))
        for ox in range(n):
            x0 = int(ox * bw)
            x1 = max(x0 + 1, int((ox + 1) * bw))
            counts = Counter()
            total = 0
            for y in range(y0, min(y1, h)):
                for x in range(x0, min(x1, w)):
                    total += 1
                    lab = labels[y][x]
                    counts[lab] += 1
            opaque_count = sum(v for k, v in counts.items() if k is not None)
            if total == 0 or opaque_count / total < args.opaque_fraction:
                outpx[ox, oy] = (0, 0, 0, 0)
                continue
            # majority among opaque labels only
            opaque_counts = {k: v for k, v in counts.items() if k is not None}
            best_label = max(opaque_counts.items(), key=lambda kv: kv[1])[0]
            r, g, b = palette_rgb[best_label]
            outpx[ox, oy] = (r, g, b, 255)

    out.save(args.output)
    print(f"wrote {args.output} ({n}x{n})")

if __name__ == "__main__":
    main()
