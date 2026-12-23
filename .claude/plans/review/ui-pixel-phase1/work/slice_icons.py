import sys, numpy as np
from PIL import Image
sys.path.insert(0, "/private/tmp/claude-501/-Users-alperen-Documents-Katafalk-Influence/94728902-853d-4e3c-823f-36766368bd17/scratchpad")
from pixkit import quant_palette, snap, despeckle, verify

def key(img):
    a = np.asarray(img.convert("RGBA")).astype(np.int32).copy()
    r,g,b = a[...,0],a[...,1],a[...,2]
    mag = ((r>150)&(b>140)&(g<120)) | (np.sqrt((r-255)**2+g**2+(b-255)**2)<130)
    a[...,3] = np.where(mag,0,a[...,3])
    return Image.fromarray(a.astype('uint8'))

def estimate_pitch(im):
    a = np.asarray(im)
    mask = a[...,3]>128
    if mask.sum()==0: return None
    ys,xs = np.where(mask)
    x0,x1,y0,y1 = xs.min(),xs.max(),ys.min(),ys.max()
    reg = a[y0:y1+1, x0:x1+1, :3].astype(np.float64)
    m = mask[y0:y1+1, x0:x1+1]
    reg[~m] = np.nan
    def sig(axis):
        d = np.nansum(np.abs(np.diff(reg, axis=axis)), axis=(2,)) # H x W-1 or H-1 x W
        s = np.nansum(d, axis=1-axis if axis==1 else 1)
        # collapse to 1D along the diff axis
        return np.nansum(d, axis=0) if axis==1 else np.nansum(d, axis=1)
    best=(0,None)
    sx = sig(1); sy = sig(0)
    for s in (sx, sy):
        s = s - s.mean()
        ac = np.correlate(s, s, 'full')[len(s)-1:]
        for lag in range(10, 61):
            if lag < len(ac):
                v = ac[lag]/ (ac[0]+1e-9)
                if v > best[0]: best=(v, lag)
    return best[1]

def cell(img, cx0, cy0, cx1, cy1, canvas, out, ncolors=10, pitch_override=None):
    c = img.crop((cx0, cy0, cx1, cy1))
    a = np.asarray(c)
    mask = a[...,3]>128
    if mask.sum()==0:
        print("EMPTY", out); return
    ys,xs = np.where(mask)
    bb = c.crop((xs.min(), ys.min(), xs.max()+1, ys.max()+1))
    p = pitch_override or estimate_pitch(c) or 24
    lw, lh = max(1,round(bb.width/p)), max(1,round(bb.height/p))
    # premultiplied BOX downscale
    arr = np.asarray(bb).astype(np.float64)
    al = arr[...,3:4]/255.0
    pm = np.concatenate([arr[...,:3]*al, arr[...,3:4]],2)
    pmi = Image.fromarray(np.clip(pm,0,255).astype('uint8')).resize((lw,lh), Image.BOX)
    sm = np.asarray(pmi).astype(np.float64)
    sa = sm[...,3:4]
    rgb = np.where(sa>0, sm[...,:3]*255.0/np.maximum(sa,1e-6), 0)
    small = Image.fromarray(np.concatenate([np.clip(rgb,0,255), sa],2).astype('uint8'))
    pal = quant_palette(bb, ncolors)
    small = snap(small, pal)
    small = despeckle(small)
    # trim then center on canvas
    a2 = np.asarray(small); m2 = a2[...,3]>0
    ys,xs = np.where(m2)
    small = small.crop((xs.min(), ys.min(), xs.max()+1, ys.max()+1))
    cw = ch = canvas
    if small.width > cw or small.height > ch:
        cw = ch = max(small.width, small.height)
        print(f"  note: {out} grew canvas to {cw}")
    canv = Image.new("RGBA",(cw,ch),(0,0,0,0))
    canv.paste(small, ((cw-small.width)//2, (ch-small.height)//2))
    canv.save(out)
    print(f"{out}: pitch={p} logical={lw}x{lh} final={cw}x{ch}")
    verify(out)

if __name__ == "__main__":
    G="/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/ui-pixel-phase1/work/gen"
    K="/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/ui-pixel-phase1/kit"
    ui = key(Image.open(f"{G}/icons_ui.png"))
    W,H = ui.size
    names = [["icon_heart_outline","icon_heart_filled","icon_share"],
             ["icon_plus","icon_profile","icon_day_chip"]]
    for r in range(2):
        for c in range(3):
            cell(ui, c*W//3, r*H//2, (c+1)*W//3, (r+1)*H//2, 16, f"{K}/{names[r][c]}.png")
    tp = key(Image.open(f"{G}/icons_topics.png"))
    W,H = tp.size
    tn = ["icon_topic_gaming","icon_topic_cooking","icon_topic_fitness"]
    for c in range(3):
        cell(tp, c*W//3, 0, (c+1)*W//3, H, 24, f"{K}/{tn[c]}.png")
