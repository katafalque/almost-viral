# frame_opportunity_card.png — 48x64 9-slice, margins 12/12/12/12.
# Same construction language as ui_panel_frame (2px #5A392B border,
# 1px #FFF6E3 inner highlight top/left, #F5E8D4 fill, 1px #DECBA8 inner
# shade bottom/right) but with gold corner diamonds instead of orange
# rivets to read as "opportunity / special".
import os
from common import *

HERE = os.path.dirname(__file__)
OUTDIR = os.path.join(HERE, '..', 'frames')


def diamond(p, cx, cy):
    p.px(cx, cy - 1, GOLD)
    p.px(cx - 1, cy, GOLD)
    p.px(cx, cy, GOLD_HI)
    p.px(cx + 1, cy, GOLD)
    p.px(cx, cy + 1, GOLD_SH)


def card():
    W, H = 48, 64
    p = Px(W, H)
    outer = rrect_mask(W, H, (0, 0, W - 1, H - 1), 3)
    ol = outer.load()
    # fill everything inside outer with border color first
    for y in range(H):
        for x in range(W):
            if ol[x, y]:
                p.px(x, y, PANEL_OUT)
    inner = rrect_mask(W, H, (2, 2, W - 3, H - 3), 2)
    il = inner.load()
    for y in range(H):
        for x in range(W):
            if il[x, y]:
                p.px(x, y, CREAM)
    # inner bevel: highlight top/left, shade bottom/right
    for y in range(H):
        for x in range(W):
            if not il[x, y]:
                continue
            up = p.im.getpixel((x, y - 1)) == PANEL_OUT
            lf = p.im.getpixel((x - 1, y)) == PANEL_OUT
            dn = p.im.getpixel((x, y + 1)) == PANEL_OUT
            rt = p.im.getpixel((x + 1, y)) == PANEL_OUT
            if up or lf:
                p.px(x, y, CREAM_HI)
            elif dn or rt:
                p.px(x, y, CREAM_SH)
    # gold corner diamonds (inside the 12px slice margins)
    diamond(p, 6, 6)
    diamond(p, W - 7, 6)
    diamond(p, 6, H - 7)
    diamond(p, W - 7, H - 7)
    p.save(os.path.join(OUTDIR, 'frame_opportunity_card.png'))
    print('wrote frame_opportunity_card.png')


if __name__ == '__main__':
    card()
