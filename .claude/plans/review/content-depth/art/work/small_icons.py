# 5 format icons + 4 extras, 16x16, UIPixel bright-kit family
# (outline #4B2B20, pink/gold/cream ramps — siblings of coin/heart/flame).
import os
from common import *

HERE = os.path.dirname(__file__)
ICONS = os.path.join(HERE, '..', 'icons')
EXTRAS = os.path.join(HERE, '..', 'extras')
S = 16


def save(px, folder, name):
    px.save(os.path.join(folder, name))
    print('wrote', name)


# ---------- format icons ----------

def fmt_tutorial():
    # graduation cap: dark board, gold tassel
    p = Px(S, S)
    K = {'o': OUT, 'g': GRAY, 'h': GRAY_HI, 'd': GRAY_SH,
         't': GOLD, 'u': GOLD_SH}
    p.grid([
        #0123456789012345 (16)
        ".......oo.......",  # y2
        ".....oohhoo.....",  # y3
        "...oohhhhhhoo...",  # y4
        ".oohhhhhhhhhhoo.",  # y5
        "oghhhhhhhhhhhhto",  # y6
        "oggggggggggggoto",  # y7
        ".ooggggggggoo.t.",  # y8
        "...ogddddgo...t.",  # y9
        "...ogddddgo..tt.",  # y10
        "...oggggggo..ut.",  # y11
        "....oooooo......",  # y12
    ], K, ox=0, oy=2)
    save(p, ICONS, 'icon_format_tutorial.png')


def fmt_vlog():
    # camcorder: cream body, dark lens, rec dot
    p = Px(S, S)
    body = rrect_mask(S, S, (1, 4, 10, 12), 1)
    render_shape(p, body, CREAM, hi=CREAM_HI, sh=CREAM_SH, out=OUT)
    # lens cone to the right
    K = {'o': OUT, 'c': CREAM, 's': CREAM_SH}
    p.grid([
        "...o",
        ".occ",
        "occc",
        "occc",
        ".ocs",
        "...o",
    ], K, ox=11, oy=5)
    p.vline(14, 6, 9, OUT)
    # dark lens on body
    p.rect(3, 6, 6, 9, OUT)
    p.rect(4, 7, 5, 8, GRAY_SH)
    p.px(4, 7, GRAY_HI)
    # rec dot
    p.px(8, 6, PINK)
    save(p, ICONS, 'icon_format_vlog.png')


def fmt_challenge():
    # target: pink/cream rings, gold bull
    p = Px(S, S)
    m = ellipse_mask(S, S, (1, 1, 14, 14))
    render_shape(p, m, PINK, hi=PINK_HI, sh=PINK_SH, out=OUT)
    ring = ellipse_mask(S, S, (4, 4, 11, 11))
    render_shape(p, ring, CREAM, hi=None, sh=CREAM_SH, out=OUT)
    p.rect(7, 7, 8, 8, GOLD)
    p.px(7, 7, GOLD_HI)
    p.px(8, 8, GOLD_SH)
    save(p, ICONS, 'icon_format_challenge.png')


def fmt_review():
    # rating star, gold
    p = Px(S, S)
    K = {'o': OUT, 'g': GOLD, 'h': GOLD_HI, 's': GOLD_SH}
    p.grid([
        #0123456789012345
        ".......oo.......",  # y1
        "......ohho......",  # y2
        "......ohho......",  # y3
        ".....ohhhho.....",  # y4
        "oooooohhhhoooooo",  # y5
        "ohhhhhhhhhhhhhho",  # y6
        ".oghhhhhhhhhhgo.",  # y7
        "..oggggggggggo..",  # y8
        "...oggggggggo...",  # y9
        "...oggggggggo...",  # y10
        "..osgggoogggso..",  # y11
        "..osoo....osso..",  # y12
        "..ooo......ooo..",  # y13
    ], K, ox=0, oy=1)
    save(p, ICONS, 'icon_format_review.png')


def fmt_story():
    # speech bubble with three pink dots
    p = Px(S, S)
    m = rrect_mask(S, S, (1, 2, 14, 11), 3)
    render_shape(p, m, CREAM, hi=CREAM_HI, sh=CREAM_SH, out=OUT)
    # tail
    K = {'o': OUT, 'c': CREAM, 's': CREAM_SH}
    p.grid([
        "occo",
        "oco.",
        "oo..",
    ], K, ox=4, oy=11)
    p.hline(5, 6, 11, CREAM)  # open the bubble into the tail
    # dots
    for x in (4, 7, 10):
        p.px(x, 6, PINK)
        p.px(x + 1, 6, PINK)
        p.px(x, 7, PINK_SH)
        p.px(x + 1, 7, PINK_SH)
    save(p, ICONS, 'icon_format_story.png')


# ---------- extras ----------

def lock():
    p = Px(S, S)
    # shackle
    K = {'o': OUT, 'g': GRAY, 'h': GRAY_HI}
    p.grid([
        ".oooo.",
        "ohggho",
        "ogoogo",
        "ogo.og",
    ], {'o': OUT, 'g': GRAY, 'h': GRAY_HI}, ox=5, oy=1)
    p.px(10, 4, OUT)
    # body
    body = rrect_mask(S, S, (3, 5, 12, 13), 1)
    render_shape(p, body, GOLD, hi=GOLD_HI, sh=GOLD_SH, out=OUT)
    # keyhole
    p.rect(7, 8, 8, 9, OUT)
    p.px(7, 10, OUT); p.px(8, 10, OUT)
    save(p, EXTRAS, 'icon_lock.png')


def phase_sun():
    p = Px(S, S)
    # rays
    for (x0, y0, x1, y1) in ((7, 0, 8, 1), (7, 14, 8, 15),
                             (0, 7, 1, 8), (14, 7, 15, 8)):
        p.rect(x0, y0, x1, y1, GOLD)
    for (x, y) in ((2, 2), (13, 2), (2, 13), (13, 13)):
        p.px(x, y, GOLD); p.px(x + (1 if x < 8 else -1), y + (1 if y < 8 else -1), GOLD)
    m = ellipse_mask(S, S, (3, 3, 12, 12))
    render_shape(p, m, GOLD, hi=GOLD_HI, sh=GOLD_SH, out=OUT)
    save(p, EXTRAS, 'icon_phase_sun.png')


def phase_moon():
    p = Px(S, S)
    m = ellipse_mask(S, S, (2, 2, 13, 13))
    bite = ellipse_mask(S, S, (6, 0, 17, 11))
    bl = bite.load(); ml = m.load()
    for y in range(S):
        for x in range(S):
            if bl[x, y]:
                ml[x, y] = 0
    render_shape(p, m, CREAM, hi=CREAM_HI, sh=CREAM_SH, out=OUT)
    p.px(5, 9, CREAM_SH)   # crater
    p.px(7, 12, CREAM_SH)
    save(p, EXTRAS, 'icon_phase_moon.png')


def edit_pencil():
    # diagonal pencil, gold body, pink eraser, tip lower-left
    p = Px(S, S)
    K = {'o': OUT, 'g': GOLD, 'h': GOLD_HI, 's': GOLD_SH,
         'e': PINK, 'E': PINK_SH, 'w': CREAM, 'd': GRAY_SH}
    p.grid([
        #0123456789012345
        "..........ooo...",  # y1
        ".........oeeEo..",  # y2
        "........oeeEo...",  # y3
        ".......ohgso....",  # y4
        "......ohgso.....",  # y5
        ".....ohgso......",  # y6
        "....ohgso.......",  # y7
        "...ohgso........",  # y8
        "..owwso.........",  # y9
        ".owwwo..........",  # y10
        ".odwo...........",  # y11
        ".ooo............",  # y12
    ], K, ox=0, oy=1)
    save(p, EXTRAS, 'icon_edit.png')


if __name__ == '__main__':
    fmt_tutorial(); fmt_vlog(); fmt_challenge(); fmt_review(); fmt_story()
    lock(); phase_sun(); phase_moon(); edit_pencil()
