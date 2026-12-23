# 4 mastery tier badges, 16x16, escalating flair:
# t0 plain cream chip -> t1 bronze shield -> t2 silver shield + chevron
# -> t3 gold shield + star + ribbon tails.
import os
from common import *

OUTDIR = os.path.join(os.path.dirname(__file__), '..', 'badges')
S = 16


def save(px, name):
    px.save(os.path.join(OUTDIR, name))
    print('wrote', name)


def shield_mask():
    return poly_mask(S, S, [(2, 2), (13, 2), (13, 8), (8, 14),
                            (7, 14), (2, 8)])


def tier0():
    # plain cream chip (round)
    p = Px(S, S)
    m = ellipse_mask(S, S, (2, 2, 13, 13))
    render_shape(p, m, CREAM, hi=CREAM_HI, sh=CREAM_SH, out=PANEL_OUT)
    # subtle inner dot so it doesn't read as "empty slot"
    p.px(7, 7, CREAM_SH); p.px(8, 7, CREAM_SH)
    p.px(7, 8, CREAM_SH); p.px(8, 8, CREAM_SH)
    save(p, 'icon_mastery_tier0.png')


def tier1():
    # bronze shield
    p = Px(S, S)
    render_shape(p, shield_mask(), ORANGE, hi=T_AMBER, sh=GOLD_DK,
                 out=PANEL_OUT)
    save(p, 'icon_mastery_tier1.png')


def tier2():
    # silver shield with cream chevron
    p = Px(S, S)
    render_shape(p, shield_mask(), OLIVE_HI, hi=T_CREAM, sh=OLIVE_SH,
                 out=PANEL_OUT)
    K = {'c': T_CREAM, 's': OLIVE_SH}
    p.grid([
        "..cc..",
        ".cccc.",
        "cc..cc",
        "s....s",
    ], K, ox=5, oy=6)
    save(p, 'icon_mastery_tier2.png')


def tier3():
    # gold shield, cream star, pink ribbon tails
    p = Px(S, S)
    # ribbon tails behind (drawn first)
    K = {'r': PINK, 'd': PINK_SH}
    p.grid([
        "rr....rr",
        "rr....rr",
        "dr....rd",
    ], K, ox=4, oy=11)
    render_shape(p, shield_mask(), GOLD, hi=GOLD_HI, sh=GOLD_SH,
                 out=PANEL_OUT)
    # star
    K2 = {'c': T_CREAM, 's': CREAM_SH}
    p.grid([
        "...c...",
        "..ccc..",
        "ccccccc",
        ".ccccc.",
        ".cc.cc.",
    ], K2, ox=4, oy=4)
    save(p, 'icon_mastery_tier3.png')


if __name__ == '__main__':
    tier0(); tier1(); tier2(); tier3()
