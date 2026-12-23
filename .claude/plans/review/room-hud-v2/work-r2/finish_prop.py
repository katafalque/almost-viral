#!/usr/bin/env python3
"""Deterministic finishing for room-hud-v2 props.

Steps per prop: (input = alpha-cleaned image or cell crop)
  1. binarize alpha (>=96 -> 255 else 0)  [pixel addendum: hard edges, no fringe]
  2. trim to alpha bbox
  3. nearest-neighbor resize to the scale-contract size (fit by 'h' or 'w' axis)
  4. save to props dir + print verification line
"""
import sys, os
from PIL import Image

# name -> (axis, target_px)  from mockups-r2/scale_contract.md
CONTRACT = {
    "spr_prop_desk": ("h", 100),
    "spr_prop_chair": ("h", 112),
    "spr_prop_bed": ("w", 200),
    "spr_prop_blanket_edge": ("w", 96),
    "spr_prop_shelf": ("w", 112),
    "spr_prop_shelf_books": ("h", 22),
    "spr_prop_shelf_clock": ("h", 16),
    "spr_prop_shelf_plant": ("h", 22),
    "spr_prop_rug": ("w", 132),
    "spr_prop_plant": ("h", 66),
    "spr_prop_pc_t0": ("h", 22),
    "spr_prop_pc_t1": ("h", 36),
    "spr_prop_pc_t2": ("h", 44),
    "spr_prop_mic_t1": ("h", 24),
    "spr_prop_mic_t2": ("h", 34),
    "spr_prop_ringlight_t1": ("h", 130),
    "spr_prop_ringlight_t2": ("h", 150),
    "spr_prop_phone_t1": ("h", 40),
    "spr_prop_phone_t2": ("h", 120),
    "spr_decor_plaque_1k": ("h", 20),
    "spr_decor_plaque_10k": ("h", 20),
    "spr_decor_plaque_100k": ("h", 20),
    "spr_decor_plaque_1m": ("h", 20),
    "spr_decor_garland": ("w", 150),
    "spr_decor_frame_1": ("h", 18),
    "spr_decor_frame_2": ("h", 18),
    "spr_decor_frame_3": ("h", 18),
    "spr_decor_frame_4": ("h", 18),
    "spr_decor_poster_1": ("h", 42),
    "spr_decor_poster_2": ("h", 42),
    "spr_decor_mug": ("h", 11),
    "spr_decor_magazines": ("h", 12),
}


def finish(in_path, name, out_dir):
    axis, target = CONTRACT[name]
    im = Image.open(in_path).convert("RGBA")
    r, g, b, a = im.split()
    a = a.point(lambda v: 255 if v >= 96 else 0)
    im.putalpha(a)
    bbox = a.getbbox()
    if bbox is None:
        print(f"FAIL {name}: empty alpha")
        return False
    im = im.crop(bbox)
    w, h = im.size
    scale = (target / h) if axis == "h" else (target / w)
    nw, nh = max(1, round(w * scale)), max(1, round(h * scale))
    im = im.resize((nw, nh), Image.NEAREST)
    # re-binarize alpha post-resize (nearest keeps it binary, but be safe)
    r2, g2, b2, a2 = im.split()
    a2 = a2.point(lambda v: 255 if v >= 128 else 0)
    im.putalpha(a2)
    out = os.path.join(out_dir, f"{name}.png")
    im.save(out)
    # verification
    a3 = im.split()[3]
    vals = set(a3.getdata())
    binary = vals <= {0, 255}
    corners = [a3.getpixel(p) for p in [(0, 0), (im.width - 1, 0), (0, im.height - 1), (im.width - 1, im.height - 1)]]
    print(f"OK {name}: {im.width}x{im.height} axis={axis} target={target} "
          f"binary_alpha={binary} corners={corners}")
    return True


if __name__ == "__main__":
    # usage: finish_prop.py <in_path> <contract_name> <out_dir>
    finish(sys.argv[1], sys.argv[2], sys.argv[3])
