# Shared pixel-art helpers for the content-depth art pack.
# All colors sampled from the live kit (Assets/_Game/Art/Pixel/UI + UIPixel).
from PIL import Image, ImageDraw

# ---- KIT PALETTE (UIPixel bright family, 16px icons / chrome) ----
OUT      = (0x4B, 0x2B, 0x20, 255)  # icon outline (coin/heart/flame)
PANEL_OUT= (0x5A, 0x39, 0x2B, 255)  # panel/button outline
CREAM    = (0xF5, 0xE8, 0xD4, 255)
CREAM_HI = (0xFF, 0xF6, 0xE3, 255)
CREAM_SH = (0xDE, 0xCB, 0xA8, 255)
PINK     = (0xD9, 0x57, 0x6B, 255)
PINK_HI  = (0xF0, 0x8A, 0x9B, 255)
PINK_SH  = (0xA8, 0x3E, 0x52, 255)
GOLD     = (0xF1, 0xAB, 0x23, 255)
GOLD_HI  = (0xF5, 0xC8, 0x6B, 255)
GOLD_SH  = (0xB8, 0x7E, 0x2C, 255)
GOLD_DK  = (0x72, 0x4C, 0x1E, 255)
ORANGE   = (0xC9, 0x71, 0x3F, 255)
# flame warm ramp (the allowed warm exception; hype = trend cousin)
FLAME_HI = (0xF8, 0xD0, 0x7A, 255)
FLAME_MID= (0xE8, 0xA3, 0x3D, 255)
FLAME_RED= PINK  # #D9576B shared

# ---- TOPIC PALETTE (Pixel/UI muted family, 24px topic icons) ----
T_OUT    = (0x36, 0x1D, 0x0E, 255)  # darkest outline (in all 3 existing)
T_MAROON = (0x46, 0x1B, 0x1D, 255)
OLIVE_HI = (0x98, 0x97, 0x81, 255)
OLIVE    = (0x83, 0x7F, 0x68, 255)
OLIVE_SH = (0x63, 0x5E, 0x4C, 255)
GRAY_HI  = (0x83, 0x7F, 0x68, 255)
GRAY     = (0x57, 0x56, 0x50, 255)
GRAY_SH  = (0x3E, 0x3D, 0x3A, 255)
BROWN_HI = (0xA5, 0x80, 0x62, 255)
BROWN    = (0x7D, 0x66, 0x54, 255)
BROWN_SH = (0x58, 0x49, 0x3E, 255)
T_CREAM  = (0xFB, 0xF0, 0xD4, 255)
T_GOLD   = (0xDD, 0xAF, 0x59, 255)
T_AMBER  = (0xDD, 0x9F, 0x53, 255)
MAROON_F = (0x49, 0x21, 0x21, 255)  # dark maroon fill

CLEAR = (0, 0, 0, 0)


class Px:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new('RGBA', (w, h), CLEAR)

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.im.putpixel((x, y), c)

    def hline(self, x0, x1, y, c):
        for x in range(x0, x1 + 1):
            self.px(x, y, c)

    def vline(self, x, y0, y1, c):
        for y in range(y0, y1 + 1):
            self.px(x, y, c)

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            self.hline(x0, x1, y, c)

    def grid(self, rows, key, ox=0, oy=0):
        """Paint from a list of strings; '.' = skip (leave as-is)."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch == '.':
                    continue
                self.px(ox + i, oy + j, key[ch])

    def save(self, path):
        # enforce strict alpha {0,255}
        d = self.im.getdata()
        fixed = [(r, g, b, 255 if a >= 128 else 0) for (r, g, b, a) in d]
        self.im.putdata(fixed)
        self.im.save(path)


def shape_mask(w, h):
    return Image.new('1', (w, h), 0)


def render_shape(px, m, base, hi=None, sh=None, out=T_OUT,
                 hi_frac=0.55, sh_frac=0.5):
    """Draw a filled shape from 1-bit mask m: 1px dark outline on the
    boundary, base fill, 1px inner highlight along top/left edges (upper
    part), 1px inner shade along bottom/right edges (lower part).
    Matches kit construction (coin, panel, topic icons)."""
    w, h = m.size
    get = m.load()

    def inside(x, y):
        return 0 <= x < w and 0 <= y < h and get[x, y]

    for y in range(h):
        for x in range(w):
            if not get[x, y]:
                continue
            is_edge = not (inside(x - 1, y) and inside(x + 1, y)
                           and inside(x, y - 1) and inside(x, y + 1))
            if is_edge:
                px.px(x, y, out)
    # second pass: interior fills + bevels
    for y in range(h):
        for x in range(w):
            if not get[x, y]:
                continue
            cur = px.im.getpixel((x, y))
            if cur == out:
                continue
            c = base
            up = px.im.getpixel((x, y - 1)) if y > 0 else None
            lf = px.im.getpixel((x - 1, y)) if x > 0 else None
            dnv = get[x, y + 1] if y < h - 1 else 0
            rtv = get[x + 1, y] if x < w - 1 else 0
            dn = px.im.getpixel((x, y + 1)) if y < h - 1 and dnv else None
            rt = px.im.getpixel((x + 1, y)) if x < w - 1 and rtv else None
            if hi and (up == out or lf == out) and y < h * hi_frac:
                c = hi
            elif sh and (dn == out or rt == out) and y > h * sh_frac:
                c = sh
            px.px(x, y, c)


def ellipse_mask(w, h, box):
    m = shape_mask(w, h)
    ImageDraw.Draw(m).ellipse(box, fill=1)
    return m


def rrect_mask(w, h, box, r):
    m = shape_mask(w, h)
    ImageDraw.Draw(m).rounded_rectangle(box, radius=r, fill=1)
    return m


def poly_mask(w, h, pts):
    m = shape_mask(w, h)
    ImageDraw.Draw(m).polygon(pts, fill=1)
    return m


def union(*ms):
    m = ms[0].copy()
    for other in ms[1:]:
        m = Image.composite(Image.new('1', m.size, 1), m, other)
    return m


def verify(path):
    """Return (ok, n_opaque, n_clear, n_partial, colors)."""
    im = Image.open(path).convert('RGBA')
    no = nc = npart = 0
    colors = set()
    for (r, g, b, a) in im.getdata():
        if a == 255:
            no += 1
            colors.add('#%02X%02X%02X' % (r, g, b))
        elif a == 0:
            nc += 1
        else:
            npart += 1
    return npart == 0, no, nc, npart, sorted(colors)
