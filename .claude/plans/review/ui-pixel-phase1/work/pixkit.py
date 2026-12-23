#!/usr/bin/env python3
"""Pixel UI kit pipeline: downscale, palette-snap, de-speckle, verify."""
import sys, math, collections
from PIL import Image

def load(p):
    return Image.open(p).convert("RGBA")

def content_bbox(img, athr=24):
    a = img.split()[3]
    mask = a.point(lambda v: 255 if v >= athr else 0)
    return mask.getbbox()

def quant_palette(img, ncolors=32, athr=128):
    """Palette of opaque pixels via median cut."""
    px = [p for p in img.getdata() if p[3] >= athr]
    if not px:
        return []
    tmp = Image.new("RGB", (len(px), 1))
    tmp.putdata([(r, g, b) for r, g, b, _ in px])
    q = tmp.quantize(colors=ncolors, method=Image.MEDIANCUT)
    pal = q.getpalette()
    used = sorted(set(q.getdata()))
    return [tuple(pal[i*3:i*3+3]) for i in used]

def snap(img, pal, athr=128):
    """Hard alpha + nearest palette color."""
    out = []
    for r, g, b, a in img.getdata():
        if a < athr:
            out.append((0, 0, 0, 0))
        else:
            best = min(pal, key=lambda c: (c[0]-r)**2 + (c[1]-g)**2 + (c[2]-b)**2)
            out.append((best[0], best[1], best[2], 255))
    res = Image.new("RGBA", img.size)
    res.putdata(out)
    return res

def downscale(src_path, dst_path, tw, th, ncolors=32, crop=None, pad=0):
    img = load(src_path)
    if crop:
        img = img.crop(crop)
    bb = content_bbox(img)
    if bb:
        img = img.crop(bb)
    if pad:
        w, h = img.size
        c = Image.new("RGBA", (w + 2*pad, h + 2*pad), (0, 0, 0, 0))
        c.paste(img, (pad, pad))
        img = c
    pal = quant_palette(img, ncolors)
    # premultiplied-alpha BOX downscale (no transparent-RGB bleed)
    import numpy as np
    arr = np.asarray(img).astype(np.float64)
    a = arr[..., 3:4] / 255.0
    pm = np.concatenate([arr[..., :3] * a, arr[..., 3:4]], axis=2)
    pmi = Image.fromarray(np.clip(pm, 0, 255).astype('uint8'), 'RGBA').resize((tw, th), Image.BOX)
    sm = np.asarray(pmi).astype(np.float64)
    sa = sm[..., 3:4]
    rgb = np.where(sa > 0, sm[..., :3] * 255.0 / np.maximum(sa, 1e-6), 0)
    out = np.concatenate([np.clip(rgb, 0, 255), sm[..., 3:4]], axis=2).astype('uint8')
    small = Image.fromarray(out, 'RGBA')
    small = snap(small, pal)
    small = despeckle(small)
    small.save(dst_path)
    return small

def despeckle(img, warm_keep=True):
    """Remove opaque near-white COOL speckles adjacent to transparency, and
    orphan single pixels surrounded by transparency (warmth-gated)."""
    w, h = img.size
    px = img.load()
    def alpha(x, y):
        if 0 <= x < w and 0 <= y < h:
            return px[x, y][3]
        return 0
    removed = 0
    changed = True
    while changed:
        changed = False
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a == 0:
                    continue
                nbr_opaque = sum(1 for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)) if alpha(x+dx, y+dy) > 0)
                is_edge = nbr_opaque < 4
                lum = 0.299*r + 0.587*g + 0.114*b
                sat = (max(r,g,b) - min(r,g,b))
                cool = b >= r - 8          # warmth gate: warm cream (r >> b) is kept
                near_white = lum > 225 and sat < 26
                if nbr_opaque == 0:                       # orphan pixel
                    px[x, y] = (0, 0, 0, 0); removed += 1; changed = True
                elif is_edge and near_white and cool:     # cool white edge speckle
                    px[x, y] = (0, 0, 0, 0); removed += 1; changed = True
    if removed:
        print(f"  despeckle: removed {removed} px")
    return img

def verify(path):
    """Alpha + edge checks. Prints verdict lines."""
    img = load(path)
    w, h = img.size
    data = list(img.getdata())
    n_semi = sum(1 for p in data if 0 < p[3] < 255)
    n_trans = sum(1 for p in data if p[3] == 0)
    corners = [data[0][3], data[w-1][3], data[(h-1)*w][3], data[h*w-1][3]]
    # cool near-white edge speckles remaining
    px = img.load()
    def alpha(x, y):
        return px[x, y][3] if 0 <= x < w and 0 <= y < h else 0
    speck = 0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0: continue
            lum = 0.299*r+0.587*g+0.114*b
            sat = max(r,g,b)-min(r,g,b)
            edge = any(alpha(x+dx,y+dy) == 0 for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)))
            if edge and lum > 225 and sat < 26 and b >= r - 8:
                speck += 1
    ok = n_semi == 0 and n_trans > 0 and speck == 0
    print(f"{path}: {w}x{h} semi={n_semi} trans={n_trans} corners={corners} coolwhite_edge={speck} -> {'PASS' if ok else 'CHECK'}")
    return ok

def uniform_check(path, l, r, t, b):
    """9-slice: all columns in the horizontal-stretch zone identical; all rows in vertical zone identical."""
    img = load(path)
    w, h = img.size
    px = img.load()
    cols = [tuple(px[x, y] for y in range(h)) for x in range(l, w - r)]
    rows = [tuple(px[x, y] for x in range(w)) for y in range(t, h - b)]
    cu = len(set(cols)) == 1
    ru = len(set(rows)) == 1
    print(f"{path}: 9slice L{l} R{r} T{t} B{b} col-uniform={cu} row-uniform={ru} -> {'PASS' if cu and ru else 'FAIL'}")
    return cu and ru

def make_uniform(path, l, r, t, b, out=None):
    """Force 9-slice uniformity: replicate the column at l and row at t across stretch zones."""
    img = load(path)
    w, h = img.size
    px = img.load()
    ref_col = [px[l, y] for y in range(h)]
    for x in range(l, w - r):
        for y in range(t, h - b) if False else range(h):
            pass
    # replicate reference column across horizontal stretch zone (full height)
    for x in range(l, w - r):
        for y in range(h):
            px[x, y] = ref_col[y]
    ref_row = [px[x, t] for x in range(w)]
    for y in range(t, h - b):
        for x in range(w):
            px[x, y] = ref_row[x]
    img.save(out or path)
    return img

def chromakey(src, dst, fuzz=60):
    """Remove pure/near magenta background. fuzz = max distance."""
    img = load(src)
    import numpy as np
    a = np.asarray(img).astype(np.int32).copy()
    r, g, b = a[...,0], a[...,1], a[...,2]
    d = np.sqrt((r-255)**2 + g**2 + (b-255)**2)
    # near-magenta family (bright pink/magenta hues): high R, high B, low G
    mag = (d < fuzz*2.2) | ((r > 160) & (b > 160) & (g < 110) & (np.abs(r-b) < 70))
    a[...,3] = np.where(mag, 0, a[...,3])
    Image.fromarray(a.astype('uint8'), 'RGBA').save(dst)
    print(f"keyed {int(mag.sum())} px -> {dst}")

if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "downscale":
        # pixkit.py downscale src dst W H [ncolors]
        downscale(sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5]),
                  int(sys.argv[6]) if len(sys.argv) > 6 else 32)
        verify(sys.argv[3])
    elif cmd == "verify":
        for p in sys.argv[2:]:
            verify(p)
    elif cmd == "uniform":
        uniform_check(sys.argv[2], *map(int, sys.argv[3:7]))
    elif cmd == "chromakey":
        chromakey(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 60)
    elif cmd == "makeuniform":
        make_uniform(sys.argv[2], *map(int, sys.argv[3:7]))
        uniform_check(sys.argv[2], *map(int, sys.argv[3:7]))
