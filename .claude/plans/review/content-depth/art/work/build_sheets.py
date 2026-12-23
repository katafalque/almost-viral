# Builds contact_sheet.png (1x + 4x on neutral + dark backing) and
# composite_gate.png (assets over a real game screenshot at 5 device
# px per native px, incl. 9-slice-stretched HYPED burst + card frame).
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, '..')
REPO = os.path.abspath(os.path.join(HERE, *(['..'] * 6)))
KIT_TOPIC = os.path.join(REPO, 'Assets', '_Game', 'Art', 'Pixel', 'UI')

NEUTRAL = (0xEF, 0xE1, 0xC6, 255)
DARK = (0x3A, 0x3A, 0x42, 255)


def load(rel):
    return Image.open(os.path.join(ART, rel)).convert('RGBA')


def scale(im, f):
    return im.resize((im.width * f, im.height * f), Image.NEAREST)


GROUPS = [
    ('topics (new 9)', [f'icons/icon_topic_{n}.png' for n in
     ('comedy', 'tech', 'fashion', 'music', 'travel', 'art', 'study',
      'pets', 'cozy')]),
    ('formats', [f'icons/icon_format_{n}.png' for n in
     ('tutorial', 'vlog', 'challenge', 'review', 'story')]),
    ('mastery', [f'badges/icon_mastery_tier{i}.png' for i in range(4)]),
    ('hype', ['hype/frame_hyped_burst.png', 'hype/badge_hyped.png']),
    ('frames', ['frames/frame_opportunity_card.png']),
    ('extras', ['extras/icon_lock.png', 'extras/icon_phase_sun.png',
                'extras/icon_phase_moon.png', 'extras/icon_edit.png']),
]


def contact_sheet():
    pad = 12
    rows = []
    for _, files in GROUPS:
        ims = [load(f) for f in files]
        h1 = max(i.height for i in ims)
        h4 = h1 * 4
        w = sum(i.width + pad for i in ims) + sum(i.width * 4 + pad for i in ims) + pad * 3
        rows.append((ims, h4 + pad, w))
    W = max(r[2] for r in rows) + pad * 2
    H = sum(r[1] + pad for r in rows) + pad
    sheet = Image.new('RGBA', (W * 2, H))
    # neutral left, dark right
    for (bg, x0) in ((NEUTRAL, 0), (DARK, W)):
        panel = Image.new('RGBA', (W, H), bg)
        sheet.paste(panel, (x0, 0))
        y = pad
        for ims, rh, _ in rows:
            x = x0 + pad
            for im in ims:
                sheet.alpha_composite(im, (x, y + rh - pad - im.height * 4 + (im.height * 3)))
                x += im.width + pad
            x += pad * 2
            for im in ims:
                b = scale(im, 4)
                sheet.alpha_composite(b, (x, y + rh - pad - b.height))
                x += b.width + pad
            y += rh + pad
    sheet.convert('RGB').save(os.path.join(ART, 'contact_sheet.png'))
    print('wrote contact_sheet.png', sheet.size)


def nine_slice(im, m, tw, th, f=5):
    """Scale 9-slice image im (uniform margin m, native px) to target
    device size tw x th with corners at factor f, nearest neighbor."""
    w, h = im.size
    cw, ch = m * f, m * f
    mid_w, mid_h = tw - 2 * cw, th - 2 * ch
    out = Image.new('RGBA', (tw, th), (0, 0, 0, 0))

    def part(x0, y0, x1, y1, dw, dh, dx, dy):
        piece = im.crop((x0, y0, x1, y1))
        if dw > 0 and dh > 0:
            piece = piece.resize((dw, dh), Image.NEAREST)
            out.alpha_composite(piece, (dx, dy))

    part(0, 0, m, m, cw, ch, 0, 0)
    part(w - m, 0, w, m, cw, ch, tw - cw, 0)
    part(0, h - m, m, h, cw, ch, 0, th - ch)
    part(w - m, h - m, w, h, cw, ch, tw - cw, th - ch)
    part(m, 0, w - m, m, mid_w, ch, cw, 0)
    part(m, h - m, w - m, h, mid_w, ch, cw, th - ch)
    part(0, m, m, h - m, cw, mid_h, 0, ch)
    part(w - m, m, w, h - m, cw, mid_h, tw - cw, ch)
    part(m, m, w - m, h - m, mid_w, mid_h, cw, ch)
    return out


def composite_gate():
    shot = Image.open(os.path.join(REPO, '.claude', 'plans', 'review',
                                   'ui-layout-v2', 'impl',
                                   'feed_1290x2796.png')).convert('RGBA')
    F = 5  # device px per native px

    def put(im, x, y):
        shot.alpha_composite(scale(im, F), (x, y))

    # HYPED flair around the real "Cooking" post card (~x26..1264, y661..1025)
    burst = nine_slice(load('hype/frame_hyped_burst.png'), 16,
                       1278, 424, F)
    shot.alpha_composite(burst, (6, 631))
    put(load('hype/badge_hyped.png'), 660, 835)

    # all 12 topic icons: existing 3 + new 9, two rows of 6
    names = ['gaming', 'cooking', 'fitness']
    ims = [Image.open(os.path.join(KIT_TOPIC, f'icon_topic_{n}.png'))
           .convert('RGBA') for n in names]
    ims += [load(f'icons/icon_topic_{n}.png') for n in
            ('comedy', 'tech', 'fashion', 'music', 'travel', 'art',
             'study', 'pets', 'cozy')]
    x0, y0 = 65, 1560
    for i, im in enumerate(ims):
        put(im, x0 + (i % 6) * 200, y0 + (i // 6) * 190)

    # format icons row
    fmts = [load(f'icons/icon_format_{n}.png') for n in
            ('tutorial', 'vlog', 'challenge', 'review', 'story')]
    for i, im in enumerate(fmts):
        put(im, 105 + i * 150, 2010)

    # mastery badges row
    for i in range(4):
        put(load(f'badges/icon_mastery_tier{i}.png'), 105 + i * 180, 2160)

    # extras row
    for i, n in enumerate(('icon_lock', 'icon_phase_sun',
                           'icon_phase_moon', 'icon_edit')):
        put(load(f'extras/{n}.png'), 105 + i * 180, 2310)

    # opportunity card frame, 84x110 native -> 420x550 device
    card = nine_slice(load('frames/frame_opportunity_card.png'), 12,
                      420, 550, F)
    shot.alpha_composite(card, (845, 2060))

    shot.convert('RGB').save(os.path.join(ART, 'composite_gate.png'))
    print('wrote composite_gate.png', shot.size)


if __name__ == '__main__':
    contact_sheet()
    composite_gate()
