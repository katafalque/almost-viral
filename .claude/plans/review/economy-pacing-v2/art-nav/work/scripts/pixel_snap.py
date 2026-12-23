#!/usr/bin/env python3
"""Deterministic pixel-grid snap: downscale a clean transparent PNG to a target
native pixel grid, quantize every opaque pixel to the nearest color in a fixed
hex palette, and force binary alpha (0 or 255). No new art is created; this is
a compositing/quantization step over an already-generated, already chroma-keyed
image, per ART-BIBLE pixel addendum sec 1 ("generate at high-res, downscale
nearest-neighbor to the target grid... snap to a true pixel grid").
"""
import sys, argparse
from PIL import Image

def nearest(rgb, palette):
    r, g, b = rgb
    best = None
    bestd = None
    for hexcode in palette:
        pr = int(hexcode[0:2], 16)
        pg = int(hexcode[2:4], 16)
        pb = int(hexcode[4:6], 16)
        d = (r - pr) ** 2 + (g - pg) ** 2 + (b - pb) ** 2
        if bestd is None or d < bestd:
            bestd = d
            best = hexcode
    return best

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--input", required=True)
    ap.add_argument("--output", required=True)
    ap.add_argument("--size", type=int, required=True, help="target NxN pixel grid")
    ap.add_argument("--palette", required=True, help="comma-separated hex colors, no #")
    ap.add_argument("--alpha-threshold", type=int, default=110)
    args = ap.parse_args()

    palette = [p.strip().upper() for p in args.palette.split(",") if p.strip()]

    src = Image.open(args.input).convert("RGBA")
    # Pre-downsample with a high-quality box/area filter to average AA edges
    # into a soft small image, which we then hard-threshold + quantize.
    small = src.resize((args.size, args.size), Image.Resampling.BOX)

    out = Image.new("RGBA", (args.size, args.size), (0, 0, 0, 0))
    px_in = small.load()
    px_out = out.load()
    for y in range(args.size):
        for x in range(args.size):
            r, g, b, a = px_in[x, y]
            if a < args.alpha_threshold:
                px_out[x, y] = (0, 0, 0, 0)
                continue
            hexcode = nearest((r, g, b), palette)
            pr = int(hexcode[0:2], 16)
            pg = int(hexcode[2:4], 16)
            pb = int(hexcode[4:6], 16)
            px_out[x, y] = (pr, pg, pb, 255)

    out.save(args.output)
    print(f"wrote {args.output} ({args.size}x{args.size})")

if __name__ == "__main__":
    main()
