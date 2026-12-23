# HYPED flair: 9-slice burst frame + small badge chip.
# Warm ramp allowed here (hype = trend cousin of icon_flame):
# #D9576B / #E8A33D / #F8D07A. Additive-friendly: no dark outline,
# bright emissive colors, transparent interior.
import os
from common import *

HERE = os.path.dirname(__file__)
HYPE = os.path.join(HERE, '..', 'hype')


def ring(p, x0, y0, x1, y1, c, r=0):
    """1px rounded-rect ring."""
    for x in range(x0 + r, x1 - r + 1):
        p.px(x, y0, c); p.px(x, y1, c)
    for y in range(y0 + r, y1 - r + 1):
        p.px(x0, y, c); p.px(x1, y, c)
    if r:
        for (cx, cy, dx, dy) in ((x0 + r, y0 + r, -1, -1),
                                 (x1 - r, y0 + r, 1, -1),
                                 (x0 + r, y1 - r, -1, 1),
                                 (x1 - r, y1 - r, 1, 1)):
            p.px(cx + dx, cy, c)
            p.px(cx, cy + dy, c)


def sparkle(p, cx, cy, c_core, c_tip, arm=2):
    for d in range(1, arm + 1):
        p.px(cx + d, cy, c_tip if d == arm else c_core)
        p.px(cx - d, cy, c_tip if d == arm else c_core)
        p.px(cx, cy + d, c_tip if d == arm else c_core)
        p.px(cx, cy - d, c_tip if d == arm else c_core)
    p.px(cx, cy, CREAM_HI)


def burst_frame():
    # 48x48, 9-slice margins 16/16/16/16.
    # Straight 3-band glow ring on the stretchable edge middles;
    # spark flair confined to the 16px corner zones.
    S = 48
    p = Px(S, S)
    ring(p, 5, 5, 42, 42, FLAME_RED, r=3)
    ring(p, 6, 6, 41, 41, FLAME_MID, r=2)
    ring(p, 7, 7, 40, 40, FLAME_HI, r=2)
    # corner diagonal spikes (outward), inside 16px corner zones
    for (cx, cy, dx, dy) in ((6, 6, -1, -1), (41, 6, 1, -1),
                             (6, 41, -1, 1), (41, 41, 1, 1)):
        for d in range(1, 5):
            c = FLAME_MID if d < 3 else FLAME_RED
            p.px(cx + dx * d, cy + dy * d, c)
        p.px(cx + dx, cy, FLAME_HI)
        p.px(cx, cy + dy, FLAME_HI)
    # corner sparkles just outside the ring, still in corner zones
    sparkle(p, 13, 2, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 2, 13, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 34, 2, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 45, 13, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 2, 34, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 13, 45, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 45, 34, FLAME_HI, FLAME_MID, arm=2)
    sparkle(p, 34, 45, FLAME_HI, FLAME_MID, arm=2)
    # tiny drift dots in corners
    for (x, y) in ((9, 1, ), (1, 9), (38, 1), (46, 9),
                   (1, 38), (9, 46), (46, 38), (38, 46)):
        p.px(x, y, FLAME_MID)
    p.save(os.path.join(HYPE, 'frame_hyped_burst.png'))
    print('wrote frame_hyped_burst.png')


def badge():
    # 28x12 chip, same construction language as ui_badge_live
    # (rounded chip + left motif, label text renders at runtime).
    W, H = 28, 12
    p = Px(W, H)
    m = rrect_mask(W, H, (0, 0, 27, 11), 2)
    render_shape(p, m, GOLD, hi=GOLD_HI, sh=GOLD_SH, out=PANEL_OUT)
    # left motif: tiny flame (pink outer, gold-hi core)
    K = {'r': PINK, 'm': FLAME_MID, 'h': FLAME_HI}
    p.grid([
        "..r..",
        ".rr..",
        ".rmr.",
        "rmhmr",
        "rmhmr",
        ".rmr.",
    ], K, ox=3, oy=3)
    p.save(os.path.join(HYPE, 'badge_hyped.png'))
    print('wrote badge_hyped.png')


if __name__ == '__main__':
    burst_frame(); badge()
