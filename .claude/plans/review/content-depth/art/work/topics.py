# 9 topic icons, 24x24, siblings of icon_topic_{gaming,cooking,fitness}
# (24x24, 1px dark outline #361D0E, muted 2-3 tone fills, gold accents).
import os
from common import *

OUTDIR = os.path.join(os.path.dirname(__file__), '..', 'icons')
S = 24


def save(px, name):
    px.save(os.path.join(OUTDIR, name))
    print('wrote', name)


def comedy():
    # smiling theater mask: cream face, gold brow band, happy arched eyes
    p = Px(S, S)
    K = {'o': T_OUT, 'c': T_CREAM, 's': CREAM_SH, 'g': T_GOLD,
         'd': GOLD_SH}
    p.grid([
        #0123456789012345678901 23
        "......oooooooooooo......",  # y3
        "....ooggggggggggggoo....",  # y4
        "...oggggggggggggggggo...",  # y5
        "...ogddddddddddddddgo...",  # y6
        "..occcccccccccccccccco..",  # y7
        "..occoocccccccccoocco...",  # y8  eye arcs outer
        "..occcoocccccccoocccо...".replace('о', 'o'),  # y9 eye arcs inner
        "..occcccccccccccccccо...".replace('о', 'o'),  # y10
        "..ocooccccccccccoocco...",  # y11 smile ends up
        "...ocoocccccccctoocо....".replace('о', 'o').replace('t', 'c'),  # y12
        "...occooooooooooccco....",  # y13 smile line
        "...occcossssssoccccо....".replace('о', 'o'),  # y14 lower lip shade
        "....occcccccccccccо.....".replace('о', 'o'),  # y15
        "....osccccccccccsso.....",  # y16
        ".....osccccccccsso......",  # y17
        "......osccccccsso.......",  # y18
        ".......osccccso.........",  # y19
        "........oooooo..........",  # y20
    ], K, ox=0, oy=3)
    save(p, 'icon_topic_comedy.png')


def tech():
    # microchip: gray body, gold core + legs
    p = Px(S, S)
    for x in (7, 11, 15):
        p.rect(x, 2, x + 1, 4, T_GOLD)
        p.px(x, 2, GOLD_SH); p.px(x + 1, 2, GOLD_SH)
        p.rect(x, 19, x + 1, 21, T_GOLD)
        p.px(x, 21, GOLD_DK); p.px(x + 1, 21, GOLD_DK)
    for y in (8, 12, 16):
        p.rect(2, y, 4, y + 1, T_GOLD)
        p.rect(19, y, 21, y + 1, T_GOLD)
        p.px(2, y + 1, GOLD_DK); p.px(21, y + 1, GOLD_DK)
    m = rrect_mask(S, S, (4, 4, 19, 19), 2)
    render_shape(p, m, GRAY, hi=GRAY_HI, sh=GRAY_SH)
    p.rect(9, 9, 14, 14, T_OUT)
    p.rect(10, 10, 13, 13, T_GOLD)
    p.px(10, 10, T_CREAM)
    p.px(13, 13, GOLD_SH)
    for (x, y) in ((6, 6), (17, 6), (6, 17), (17, 17)):
        p.px(x, y, GRAY_SH)
    save(p, 'icon_topic_tech.png')


def fashion():
    # symmetric t-shirt, dusty rose (kit pink family, muted end)
    p = Px(S, S)
    K = {'o': T_OUT, 'p': PINK_SH, 'h': PINK, 'm': MAROON_F}
    p.grid([
        #0123456789012345678901 23
        "....oooooo....oooooo....",  # y4
        "...ophhhhomooomhhhhpo...",  # y5 collar dip
        "..ophhhhhpommophhhhhpo..",  # y6
        ".ophhhhppppoopppphhhhpo.",  # y7
        ".ophhpppppppppppppphppo.",  # y8
        ".oppppppppppppppppppppo.",  # y9
        ".oppooppppppppppppooppo.",  # y10
        ".opo.oppppppppppppo.opo.",  # y11 sleeve underside
        ".oo..opppppppppppppo.oo.",  # y12
        ".....opppppppppppppo....",  # y13
        ".....opppppppppppppo....",  # y14
        ".....opppppppppppppo....",  # y15
        ".....opppppppppppppo....",  # y16
        ".....ommmmmmmmmmmmmo....",  # y17 hem
        ".....ooooooooooooooo....",  # y18
    ], K, ox=0, oy=4)
    save(p, 'icon_topic_fashion.png')


def music():
    # beamed eighth notes, dark gray with olive sheen
    p = Px(S, S)
    beam = rrect_mask(S, S, (6, 3, 18, 6), 0)
    stem1 = rrect_mask(S, S, (6, 4, 7, 16), 0)
    stem2 = rrect_mask(S, S, (17, 4, 18, 16), 0)
    head1 = ellipse_mask(S, S, (2, 13, 9, 19))
    head2 = ellipse_mask(S, S, (13, 13, 20, 19))
    m = union(beam, stem1, stem2, head1, head2)
    render_shape(p, m, GRAY, hi=OLIVE_HI, sh=GRAY_SH, hi_frac=0.4)
    # olive sheen on heads
    p.px(4, 15, OLIVE_HI); p.px(5, 15, OLIVE_HI)
    p.px(15, 15, OLIVE_HI); p.px(16, 15, OLIVE_HI)
    save(p, 'icon_topic_music.png')


def travel():
    # suitcase: brown body, gold clasps, visible handle
    p = Px(S, S)
    handle = rrect_mask(S, S, (8, 2, 15, 8), 2)
    hole = rrect_mask(S, S, (10, 4, 13, 6), 1)
    hl = hole.load(); ml = handle.load()
    for y in range(S):
        for x in range(S):
            if hl[x, y]:
                ml[x, y] = 0
    render_shape(p, handle, BROWN_SH, hi=BROWN, sh=None)
    body = rrect_mask(S, S, (2, 8, 21, 20), 2)
    render_shape(p, body, BROWN, hi=BROWN_HI, sh=BROWN_SH)
    # straps
    p.vline(6, 9, 19, BROWN_SH); p.vline(7, 9, 19, BROWN_SH)
    p.vline(16, 9, 19, BROWN_SH); p.vline(17, 9, 19, BROWN_SH)
    p.px(6, 9, BROWN); p.px(16, 9, BROWN)
    # gold clasps at top of straps
    p.rect(6, 10, 7, 12, T_GOLD)
    p.rect(16, 10, 17, 12, T_GOLD)
    p.px(6, 12, T_AMBER); p.px(16, 12, T_AMBER)
    # seam line
    p.hline(3, 20, 14, BROWN_SH)
    save(p, 'icon_topic_travel.png')


def art():
    # painter's palette: kidney ellipse, small thumb hole, 4 paint blobs
    p = Px(S, S)
    m = ellipse_mask(S, S, (2, 5, 21, 19))
    hole = ellipse_mask(S, S, (14, 9, 18, 13))
    hl = hole.load(); ml = m.load()
    for y in range(S):
        for x in range(S):
            if hl[x, y]:
                ml[x, y] = 0
    render_shape(p, m, BROWN_HI, hi=CREAM_SH, sh=BROWN)
    # paint blobs (rounded 3x3)
    def blob(x, y, c, cd):
        p.rect(x, y, x + 2, y + 2, c)
        p.px(x, y, c); p.px(x + 2, y + 2, cd)
        p.px(x + 2, y, c); p.px(x, y + 2, c)
    blob(5, 8, T_GOLD, T_AMBER)
    blob(10, 7, PINK_SH, MAROON_F)
    blob(4, 13, OLIVE, OLIVE_SH)
    blob(9, 15, T_CREAM, CREAM_SH)
    save(p, 'icon_topic_art.png')


def study():
    # open book: cream pages, maroon cover
    p = Px(S, S)
    cover = poly_mask(S, S, [(2, 6), (11, 9), (12, 9), (21, 6),
                             (21, 19), (12, 21), (11, 21), (2, 19)])
    render_shape(p, cover, MAROON_F, hi=None, sh=T_MAROON)
    pageL = poly_mask(S, S, [(4, 6), (11, 8), (11, 18), (4, 16)])
    pageR = poly_mask(S, S, [(19, 6), (12, 8), (12, 18), (19, 16)])
    render_shape(p, pageL, T_CREAM, hi=None, sh=CREAM_SH)
    render_shape(p, pageR, T_CREAM, hi=None, sh=CREAM_SH)
    for (x0, x1, ys) in ((6, 9, (9, 11, 13)), (14, 17, (9, 11, 13))):
        for y in ys:
            p.hline(x0, x1, y, CREAM_SH)
    save(p, 'icon_topic_study.png')


def pets():
    # paw print: brown, big pad + 3 toes
    p = Px(S, S)
    pad = ellipse_mask(S, S, (5, 10, 18, 21))
    render_shape(p, pad, BROWN, hi=BROWN_HI, sh=BROWN_SH)
    for box in ((2, 5, 7, 11), (9, 2, 14, 8), (16, 5, 21, 11)):
        t = ellipse_mask(S, S, box)
        render_shape(p, t, BROWN, hi=BROWN_HI, sh=BROWN_SH)
    # inner pad marking (darker heart-ish pad)
    p.grid([
        ".mm.",
        "mmmm",
        ".mm.",
    ], {'m': BROWN_SH}, ox=10, oy=14)
    save(p, 'icon_topic_pets.png')


def cozy():
    # steaming mug: cream body, cocoa fill, gold band, visible steam
    p = Px(S, S)
    # steam curls (olive, quiet but visible on cream panels)
    st = {'s': OLIVE_HI}
    p.grid([
        ".s..s.",
        "s..s..",
        "s..s..",
        ".s..s.",
        ".s..s.",
    ], st, ox=7, oy=1)
    handle = ellipse_mask(S, S, (14, 10, 21, 18))
    hole = ellipse_mask(S, S, (16, 12, 19, 16))
    hl = hole.load(); ml = handle.load()
    for y in range(S):
        for x in range(S):
            if hl[x, y]:
                ml[x, y] = 0
    render_shape(p, handle, T_CREAM, hi=None, sh=CREAM_SH)
    body = rrect_mask(S, S, (3, 8, 16, 21), 2)
    render_shape(p, body, T_CREAM, hi=None, sh=CREAM_SH)
    # cocoa surface (below top rim)
    p.hline(4, 15, 9, BROWN_SH)
    p.hline(4, 15, 10, BROWN)
    p.px(4, 10, BROWN_SH); p.px(15, 10, BROWN_SH)
    p.hline(5, 14, 11, BROWN)
    p.px(6, 11, BROWN_HI); p.px(7, 11, BROWN_HI)
    p.hline(5, 14, 12, BROWN_SH)
    # gold band
    p.hline(4, 15, 17, T_GOLD)
    p.hline(4, 15, 18, T_AMBER)
    save(p, 'icon_topic_cozy.png')


if __name__ == '__main__':
    comedy(); tech(); fashion(); music(); travel()
    art(); study(); pets(); cozy()
