#!/usr/bin/env python3
"""HUD avatar portraits — byte-derived from spr_char_idle_01.png (PLAN-room-hud-v2 P3.4).
Base: 1:1 crop of head region, orig rect (76,6)-(124,54) -> 48x48 canvas (no scaling).
Backing: filled circle + 1px rim, colors byte-sampled from approved C1 bed sprite.
Expressions: hand-pixel ops (mouth/brow/eyelid only), every painted color is a color
already present in the character sprite (palette-preserving). Coords below are ORIGINAL
sprite coords; transform to canvas = (x-76, y-6)."""
from PIL import Image, ImageDraw

CHAR = '/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Art/Pixel/Character/spr_char_idle_01.png'
BED  = '/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/room-hud-v2/mockups-r3/props/spr_prop_bed.png'
OUTD = '..'
CROP = (76, 6, 124, 54)   # 48x48
S = 48

char = Image.open(CHAR).convert('RGBA')
cpx = char.load()
bed = Image.open(BED).convert('RGBA')
FILL = bed.load()[140, 50][:3] + (255,)   # cream rail highlight (C1)
RIM  = bed.load()[140, 59][:3] + (255,)   # dark wood outline (C1)
print('backing fill', FILL, 'rim', RIM)

def sample(x, y):  # original coords
    return cpx[x, y]

# palette-preserving paint colors, all sampled from the character sprite itself
SKIN_FOREHEAD = sample(96, 33)   # fec18f
SKIN_CHEEK    = sample(95, 45)   # fdaf7a
LID_LINE      = sample(91, 33)   # 501108 dark auburn
MOUTH_DARK    = sample(98, 46)   # cf3125
MOUTH_RED     = sample(99, 47)   # ea4232
BAG_TONE      = sample(91, 40)   # d29a80 grayish rose (eye bags)

def base_head():
    return char.crop(CROP)

def put(img, ox, oy, color):
    x, y = ox - CROP[0], oy - CROP[1]
    if 0 <= x < S and 0 <= y < S:
        img.putpixel((x, y), color)

def cp(img, sx, sy, dx, dy):   # copy source pixel to dest (orig coords)
    put(img, dx, dy, sample(sx, sy))

def ops_happy(im):
    # brows raised 1px: copy brow rows up, refill old with forehead skin above
    for x in range(90, 94):          # left brow y33-34 -> y32-33
        cp(im, x, 33, x, 32); cp(im, x, 34, x, 33); put(im, x, 34, sample(x, 35) if sample(x,35)[3] else SKIN_FOREHEAD)
    for x in range(100, 107):        # right brow y32 -> y31
        cp(im, x, 32, x, 31); put(im, x, 32, SKIN_FOREHEAD)
    # bigger open smile: widen 1px each side, deepen 1 row
    put(im, 95, 46, MOUTH_DARK); put(im, 102, 46, MOUTH_DARK)
    put(im, 96, 47, MOUTH_RED);  put(im, 101, 47, MOUTH_RED)
    for x in range(97, 101):
        put(im, x, 48, MOUTH_DARK)

def ops_tired(im):
    # half-closed lids: skin over eye tops, 1px dark lid line; bottom rows stay visible
    for x in range(91, 97):          # left eye rows 36-37
        put(im, x, 36, SKIN_FOREHEAD)
        put(im, x, 37, LID_LINE)
    for x in range(102, 108):        # right eye rows 35-37
        put(im, x, 35, SKIN_FOREHEAD)
        put(im, x, 36, SKIN_FOREHEAD)
        put(im, x, 37, LID_LINE)
    # brows drop 1px onto lids
    for x in range(90, 94):          # left brow y33-34 -> y34-35
        c33, c34 = sample(x, 33), sample(x, 34)
        put(im, x, 33, SKIN_FOREHEAD); put(im, x, 34, c33); put(im, x, 35, c34)
    for x in range(100, 107):        # right brow y32 -> y33
        put(im, x, 33, sample(x, 32)); put(im, x, 32, SKIN_FOREHEAD)
    # eye bags
    for x in (93, 94, 95): put(im, x, 41, BAG_TONE)
    for x in (103, 104, 105): put(im, x, 41, BAG_TONE)
    # mouth: small flat line instead of smile
    put(im, 96, 46, SKIN_CHEEK); put(im, 101, 46, SKIN_CHEEK)
    for x in range(97, 101): put(im, x, 46, MOUTH_DARK)
    for x in range(97, 101): put(im, x, 47, SKIN_CHEEK)

def with_backing(head):
    out = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    d.ellipse([0, 0, S-1, S-1], fill=FILL, outline=RIM, width=1)
    out.alpha_composite(head)
    return out

variants = {}
for name, ops in (('neutral', None), ('happy', ops_happy), ('tired', ops_tired)):
    h = base_head()
    if ops: ops(h)
    v = with_backing(h)
    v.save(f'{OUTD}/spr_avatar_{name}.png', optimize=True)
    variants[name] = v
    print('saved spr_avatar_%s.png' % name)

# sheet: 1x row + 5x row
pad = 4
w1 = 3*S + 4*pad
sheet = Image.new('RGBA', (max(w1, 3*S*5 + 4*pad), S + S*5 + 3*pad), (40, 40, 46, 255))
for i, n in enumerate(('neutral', 'happy', 'tired')):
    sheet.alpha_composite(variants[n], (pad + i*(S+pad), pad))
    big = variants[n].resize((S*5, S*5), Image.NEAREST)
    sheet.alpha_composite(big, (pad + i*(S*5+pad), S + 2*pad))
sheet.save(f'{OUTD}/avatar_sheet.png', optimize=True)
print('saved avatar_sheet.png')
