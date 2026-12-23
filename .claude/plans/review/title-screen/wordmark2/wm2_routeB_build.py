#!/usr/bin/env python3
"""Route B v2: no glyph outlines (plates carry contrast), computed layout."""
from PIL import Image, ImageFont, ImageDraw

FONT = "/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/UI/Fonts/monogram-extended.ttf"
OUT = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/title-screen/wordmark2"

CREAM = (242, 231, 212, 255)
CORAL = (217, 87, 107, 255)
CORAL_D = (176, 67, 90, 255)
MUSTARD = (224, 163, 62, 255)
BROWN = (90, 57, 43, 255)
BROWN_D = (62, 40, 30, 255)
CLEAR = (0, 0, 0, 0)


def text_mask(text, size, spacing=0):
    f = ImageFont.truetype(FONT, size)
    img = Image.new("L", (800, 100), 0)
    d = ImageDraw.Draw(img)
    x = 8
    for ch in text:
        d.text((x, 8), ch, font=f, fill=255)
        x += int(f.getlength(ch)) + spacing
    return img.crop(img.getbbox())


def colorize(mask, color):
    img = Image.new("RGBA", mask.size, CLEAR)
    solid = Image.new("RGBA", mask.size, color)
    img.paste(solid, (0, 0), mask.point(lambda p: 255 if p else 0))
    return img


def word(text, size, fill, shadow=None, spacing=1):
    m = text_mask(text, size, spacing)
    w, h = m.size
    if shadow:
        img = Image.new("RGBA", (w + 1, h + 1), CLEAR)
        sh = colorize(m, shadow)
        img.paste(sh, (1, 1), sh)
        main = colorize(m, fill)
        img.paste(main, (0, 0), main)
        return img
    return colorize(m, fill)


def upscale(img, n):
    return img.resize((img.width * n, img.height * n), Image.NEAREST)


def rounded_rect(draw, x0, y0, x1, y1, fill, outline, ow=2, corner=4):
    c = corner
    draw.rectangle([x0 + c, y0, x1 - c, y1], fill=outline)
    draw.rectangle([x0, y0 + c, x1, y1 - c], fill=outline)
    draw.rectangle([x0 + 2, y0 + 2, x1 - 2, y1 - 2], fill=outline)  # corner diag blocks
    draw.rectangle([x0 + c, y0 + ow, x1 - c, y1 - ow], fill=fill)
    draw.rectangle([x0 + ow, y0 + c, x1 - ow, y1 - c], fill=fill)
    draw.rectangle([x0 + c - 1, y0 + c - 1, x1 - c + 1, y1 - c + 1], fill=fill)


def flatten_alpha(img):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 128 else (0, 0, 0, 0)
    return img


def save(img, name):
    img = flatten_alpha(img)
    img.save(f"{OUT}/{name}.png")
    upscale(img, 5).save(f"{OUT}/{name}_5x.png")
    print(name, img.size)


def diamond(d, cx, cy, color):
    d.point([(cx, cy - 1), (cx - 1, cy), (cx, cy), (cx + 1, cy), (cx, cy + 1)], fill=color)


# ---------------- Variant B: sticker badge plate ----------------
def build_B():
    viral = upscale(word("VIRAL", 16, CORAL, shadow=CORAL_D, spacing=1), 4)
    almost = upscale(word("ALMOST", 16, BROWN, spacing=1), 2)
    pad_top, gap = 6, 3
    plate_w = max(viral.width, almost.width) + 12
    plate_h = pad_top + almost.height + gap + viral.height + 10
    W, H = plate_w + 4, plate_h + 4  # room for shadow
    img = Image.new("RGBA", (W, H), CLEAR)
    # hard drop shadow of plate silhouette
    sh = Image.new("RGBA", (W, H), CLEAR)
    rounded_rect(ImageDraw.Draw(sh), 0, 0, plate_w - 1, plate_h - 1, BROWN_D, BROWN_D)
    img.paste(sh, (4, 4), sh)
    d = ImageDraw.Draw(img)
    rounded_rect(d, 0, 0, plate_w - 1, plate_h - 1, CREAM, BROWN)
    # inner mustard accent line across top
    d.rectangle([4, 4, plate_w - 5, 4], fill=MUSTARD)
    ay = pad_top + 2
    ax = (plate_w - almost.width) // 2
    img.paste(almost, (ax, ay), almost)
    d = ImageDraw.Draw(img)
    diamond(d, ax - 7, ay + almost.height // 2, MUSTARD)
    diamond(d, ax + almost.width + 6, ay + almost.height // 2, MUSTARD)
    vy = ay + almost.height + gap
    vx = (plate_w - viral.width) // 2
    img.paste(viral, (vx, vy), viral)
    save(img, "wm2_routeB")


# ---------------- Variant B1: ribbon banner ----------------
def build_B1():
    viral = upscale(word("VIRAL", 16, BROWN, spacing=1), 4)
    almost = upscale(word("ALMOST", 16, BROWN, spacing=1), 2)
    band_h = viral.height + 10
    band_w = viral.width + 12
    tab_w, tab_h = almost.width + 12, almost.height + 8
    W = band_w + 8  # flags stick out 4 each side
    H = tab_h + band_h + 2
    img = Image.new("RGBA", (W, H), CLEAR)
    d = ImageDraw.Draw(img)
    band_x0 = 4
    band_x1 = band_x0 + band_w - 1
    band_y = tab_h - 2  # tab overlaps band top slightly? no: band starts under tab
    # side flags (behind band, offset down, V notch outer edge)
    flag_w = 16
    flag_h = band_h - 8
    fy = band_y + 8
    for side in ("L", "R"):
        flag = Image.new("RGBA", (flag_w, flag_h), CLEAR)
        fd = ImageDraw.Draw(flag)
        fd.rectangle([0, 0, flag_w - 1, flag_h - 1], fill=CORAL_D, outline=BROWN, width=2)
        notch = 5
        mid = flag_h // 2
        for i in range(notch):
            depth = notch - i
            xx = i if side == "L" else flag_w - 1 - i
            fd.rectangle(sorted((xx, mid - depth), (xx, mid + depth)), fill=CLEAR)
        for i in range(notch + 2):
            xx = i if side == "L" else flag_w - 1 - i
            yA = mid - (notch - i) - 1
            yB = mid + (notch - i) + 1
            fd.point([(xx, yA), (xx, yA + 1), (xx, yB), (xx, yB - 1)], fill=BROWN)
        fx = 0 if side == "L" else W - flag_w
        img.paste(flag, (fx, fy), flag)
    # main band
    d.rectangle([band_x0, band_y, band_x1, band_y + band_h - 1], fill=CORAL, outline=BROWN, width=2)
    # cream sheen line top inner
    d.rectangle([band_x0 + 3, band_y + 3, band_x1 - 3, band_y + 3], fill=(232, 130, 145, 255))
    # VIRAL on band
    vx = band_x0 + (band_w - viral.width) // 2
    img.paste(viral, (vx, band_y + 5), viral)
    # ALMOST tab (drawn last, on top)
    tx = (W - tab_w) // 2
    d = ImageDraw.Draw(img)
    d.rectangle([tx, 0, tx + tab_w - 1, tab_h - 1], fill=CREAM, outline=BROWN, width=2)
    img.paste(almost, (tx + 6, 4), almost)
    save(img, "wm2_routeB1")


def sorted(a, b):
    return [min(a[0], b[0]), min(a[1], b[1]), max(a[0], b[0]), max(a[1], b[1])]


build_B()
build_B1()
