#!/usr/bin/env python3
"""Deterministic magenta-despill pass over the Room v2 prop pack (27 PNGs).

Defect: residual magenta/plum chroma-key fringe on OPAQUE pixels (the R3 fringe
audit only checked semi-transparent alpha, so magenta-contaminated opaque edge
pixels slipped through).

Classifier (tuned against the known offenders desk/plant/shelf/chair/bed and
visually verified per file on 2026-08-25):
    contaminated(px) :=
        alpha > 0
        AND hue(px) in [290, 335] degrees      (magenta..warm-plum band)
        AND chroma(px) = max(r,g,b)-min(r,g,b) > 10
        AND r >= b - 2                          (warm-magenta side; excludes the
                                                 violet gem facets, includes the
                                                 near-pure-magenta mic_t2 px)
    EXEMPTION: spr_decor_plaque_1m.png pixels inside the gem rect
        x in [6,26], y in [16,32] — the 1M plaque's diamond legitimately uses
        violet/orchid facet colors (visually verified art, 0 edge candidates
        on that file). Exempt pixels are reported, never modified.

Fix (minimal, deterministic, no resampling):
    For each contaminated pixel, replace ONLY its RGB with the per-channel
    median of all NON-contaminated opaque pixels of the ORIGINAL image found in
    the smallest Chebyshev ring (radius 1, then 2, ...) around it. If the median
    itself would classify as contaminated, fall back to the first source pixel
    in scan order (guaranteed clean). Alpha is never touched anywhere; pixels
    not classified are copied through byte-identically.

Special case: phase3-assets/spr_prop_bed_front.png is a pixel-identical masked
crop of spr_prop_bed.png. It is regenerated from the despilled bed using the
RECORDED mask = alpha>0 of the existing bed_front (per phase3-assets/notes.md:
pixels outside the mask are alpha 0), so the bed/bed_front pixel-identity
invariant holds on the cleaned pair. The overlay proof is refreshed and the
composite diff bbox asserted None.

Idempotent/re-runnable: originals are archived to props_pre_despill/ on first
run; later runs re-read the archive, so output is a pure function of it.
shell_final.png is CHECKED for contamination but never modified. Character
sprites and Assets/ are never touched.
"""
import os
import shutil
import sys

import numpy as np
from PIL import Image, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)                      # .../review/room-hud-v2
PROPS = os.path.join(ROOT, "mockups-r3", "props")
ARCHIVE = os.path.join(ROOT, "mockups-r3", "props_pre_despill")
SHELL = os.path.join(ROOT, "mockups-r3", "shell_final.png")
BED_FRONT = os.path.join(ROOT, "phase3-assets", "spr_prop_bed_front.png")
PROOF = os.path.join(ROOT, "phase3-assets", "bed_front_overlay_proof.png")

HUE_LO, HUE_HI, CHROMA_MIN, RB_TOL = 290.0, 335.0, 10.0, 2.0
# file -> exempt rect (x0, y0, x1, y1) inclusive; legit art that trips the hue window
EXEMPT = {"spr_decor_plaque_1m.png": (6, 16, 26, 32)}


def hue_chroma(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx = np.maximum(np.maximum(r, g), b)
    mn = np.minimum(np.minimum(r, g), b)
    c = mx - mn
    safe = np.where(c == 0, 1, c)
    hue = np.zeros_like(r)
    m = c > 0
    i = m & (mx == r)
    hue[i] = (60.0 * ((g - b) / safe) % 360.0)[i]
    i = m & (mx == g) & (mx != r)
    hue[i] = (60.0 * ((b - r) / safe) + 120.0)[i]
    i = m & (mx == b) & (mx != r) & (mx != g)
    hue[i] = (60.0 * ((r - g) / safe) + 240.0)[i]
    return hue, c


def classify(im, fname=None):
    """im: HxWx4 float array. Returns (contaminated_mask, exempt_hits)."""
    rgb, a = im[..., :3], im[..., 3]
    hue, c = hue_chroma(rgb)
    cand = (
        (a > 0)
        & (hue >= HUE_LO)
        & (hue <= HUE_HI)
        & (c > CHROMA_MIN)
        & (rgb[..., 0] >= rgb[..., 2] - RB_TOL)
    )
    exempt_hits = 0
    if fname in EXEMPT:
        x0, y0, x1, y1 = EXEMPT[fname]
        rect = np.zeros_like(cand)
        rect[y0 : y1 + 1, x0 : x1 + 1] = True
        exempt_hits = int((cand & rect).sum())
        cand &= ~rect
    return cand, exempt_hits


def classify_px(rgb_tuple):
    px = np.array(rgb_tuple + (255,), dtype=float).reshape(1, 1, 4)
    return bool(classify(px)[0][0, 0])


def fix(im, cand):
    """Replace RGB of contaminated pixels from the nearest clean opaque ring
    (per-channel median). Alpha and clean pixels are copied byte-identically."""
    H, W = cand.shape
    out = im.copy()
    a = im[..., 3]
    clean = (a > 0) & ~cand
    for y, x in zip(*np.nonzero(cand)):
        for rad in range(1, max(H, W)):
            y0, y1 = max(0, y - rad), min(H - 1, y + rad)
            x0, x1 = max(0, x - rad), min(W - 1, x + rad)
            ring = []
            for ny in range(y0, y1 + 1):
                for nx in range(x0, x1 + 1):
                    if max(abs(ny - y), abs(nx - x)) == rad and clean[ny, nx]:
                        ring.append(im[ny, nx, :3])
            if ring:
                med = np.round(np.median(np.array(ring), axis=0))
                if classify_px(tuple(med)):  # paranoia: median landed in the band
                    med = ring[0]
                out[y, x, :3] = med
                break
        else:
            raise RuntimeError(f"no clean neighbor found for ({x},{y})")
    return out


def load(path):
    return np.array(Image.open(path).convert("RGBA")).astype(float)


def save(arr, path):
    Image.fromarray(arr.astype("uint8"), "RGBA").save(path, optimize=True)


def checker(h, w, a):
    yy, xx = np.mgrid[0:h, 0:w]
    chk = np.where(((yy // 4 + xx // 4) % 2) == 0, 70, 100).astype(float)
    return np.dstack([chk] * 3)


def main():
    files = sorted(f for f in os.listdir(PROPS) if f.endswith(".png"))
    assert len(files) == 27, f"expected 27 props, found {len(files)}"

    # -- archive-once; re-runs read from the archive ------------------------
    os.makedirs(ARCHIVE, exist_ok=True)
    for f in files:
        dst = os.path.join(ARCHIVE, f)
        if not os.path.exists(dst):
            shutil.copy2(os.path.join(PROPS, f), dst)
    bf_arch = os.path.join(ARCHIVE, "spr_prop_bed_front.png")
    if not os.path.exists(bf_arch):
        shutil.copy2(BED_FRONT, bf_arch)

    print(f"{'file':34s} {'before':>6s} {'after':>5s} {'diffpx':>6s} {'exempt':>6s} alpha")
    rows, total_before, total_diff = [], 0, 0
    for f in files:
        src = load(os.path.join(ARCHIVE, f))
        cand, exempt = classify(src, f)
        n = int(cand.sum())
        total_before += n
        out = fix(src, cand) if n else src.copy()
        # verification
        after = int(classify(out, f)[0].sum())
        alpha_ok = bool((out[..., 3] == src[..., 3]).all())
        diffpx = int((out != src).any(axis=-1).sum())
        untouched_ok = bool((out[~cand] == src[~cand]).all())
        assert after == 0, f"{f}: {after} contaminated px remain"
        assert alpha_ok, f"{f}: alpha changed"
        assert untouched_ok, f"{f}: non-classified pixels changed"
        assert diffpx <= n, f"{f}: diff {diffpx} > classified {n}"
        total_diff += diffpx
        save(out, os.path.join(PROPS, f))
        print(f"{f:34s} {n:6d} {after:5d} {diffpx:6d} {exempt:6d} {'identical' if alpha_ok else 'CHANGED'}")
        rows.append((f, n, after, diffpx, exempt))
    print(f"{'TOTAL':34s} {total_before:6d} {0:5d} {total_diff:6d}")

    # -- bed_front regeneration from recorded mask --------------------------
    bed = load(os.path.join(PROPS, "spr_prop_bed.png"))          # despilled
    mask = load(bf_arch)[..., 3] > 0                              # recorded mask
    bf = np.zeros_like(bed)
    bf[mask] = bed[mask]
    save(bf, BED_FRONT)
    # invariant proof: composite bed_front over bed == bed (diff bbox None)
    bed_im = Image.fromarray(bed.astype("uint8"), "RGBA")
    bf_im = Image.fromarray(bf.astype("uint8"), "RGBA")
    comp = Image.alpha_composite(bed_im, bf_im)
    bbox = ImageChops.difference(comp, bed_im).getbbox()
    assert bbox is None, f"bed_front invariant broken, diff bbox {bbox}"
    kept = int(mask.sum())
    assert (bf[..., 3] == load(bf_arch)[..., 3]).all(), "bed_front alpha changed"
    print(f"bed_front: kept {kept} px, composite diff bbox = {bbox} (None = identical)")

    # -- refreshed overlay proof -------------------------------------------
    h, w = bed.shape[:2]
    chk = checker(h, w, None)
    def over(arr):
        al = arr[..., 3:4] / 255.0
        return arr[..., :3] * al + chk * (1 - al)
    diff = np.abs(np.array(comp, dtype=float) - bed)
    rows_img = [over(bed), over(bf),
                over(np.array(comp).astype(float)),
                np.clip(diff[..., :3] * 64, 0, 255)]
    gap = np.ones((3, w, 3)) * 255
    sheet = np.concatenate(sum(([r, gap] for r in rows_img), [])[:-1], axis=0)
    Image.fromarray(sheet.astype("uint8")).resize((w * 3, sheet.shape[0] * 3), Image.NEAREST).save(PROOF)
    print(f"overlay proof -> {PROOF}")

    # -- shell check (report only, never modified) --------------------------
    shell = load(SHELL)
    sc, _ = classify(shell)
    print(f"shell_final.png: {int(sc.sum())} contaminated px (check-only, not modified)")

    return rows


if __name__ == "__main__":
    sys.exit(0 if main() is not None else 1)
