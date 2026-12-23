#!/usr/bin/env python3
"""Full-screen mockup composites for PLAN-ui-layout-v2 Phase 1."""
from PIL import Image, ImageFont, ImageDraw
import numpy as np

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
KIT = f"{ROOT}/.claude/plans/review/ui-layout-v2/kit"
LIVEKIT = f"{ROOT}/Assets/_Game/Art/UIPixel"
PIXUI = f"{ROOT}/Assets/_Game/Art/Pixel/UI"
WORK = f"{ROOT}/.claude/plans/review/ui-layout-v2/work"
MOCK = f"{ROOT}/.claude/plans/review/ui-layout-v2/mockups"

FONT = ImageFont.truetype(f"{ROOT}/Assets/_Game/UI/Fonts/monogram-extended.ttf", 16)
OL = (90, 57, 43, 255); BW = (158, 90, 64, 255); CH = (255, 246, 227, 255)
AO = (114, 76, 30, 255); CR = (239, 229, 208, 255)

def load(path): return Image.open(path).convert("RGBA")
def x5(img): return img.resize((img.width*5, img.height*5), Image.NEAREST)

def text_img(s, scale, color):
    w = int(ImageDraw.Draw(Image.new("L", (1, 1))).textlength(s, font=FONT)) + 4
    img = Image.new("RGBA", (w, 20), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.text((1, 1), s, font=FONT, fill=color)
    bbox = img.getbbox()
    img = img.crop(bbox)
    return img.resize((img.width*scale, img.height*scale), Image.NEAREST)

def nine_h(img, native_w, cap_l=4, cap_r=4):
    """stretch horizontally keeping caps, native res"""
    w, h = img.size
    out = Image.new("RGBA", (native_w, h))
    out.paste(img.crop((0, 0, cap_l, h)), (0, 0))
    out.paste(img.crop((w-cap_r, 0, w, h)), (native_w-cap_r, 0))
    mid = img.crop((w//2, 0, w//2+1, h))
    for x in range(cap_l, native_w-cap_r):
        out.paste(mid, (x, 0))
    return out

def nine_box(img, nw, nh, cap=6):
    w, h = img.size
    out = Image.new("RGBA", (nw, nh))
    # corners
    out.paste(img.crop((0, 0, cap, cap)), (0, 0))
    out.paste(img.crop((w-cap, 0, w, cap)), (nw-cap, 0))
    out.paste(img.crop((0, h-cap, cap, h)), (0, nh-cap))
    out.paste(img.crop((w-cap, h-cap, w, h)), (nw-cap, nh-cap))
    # edges
    for x in range(cap, nw-cap):
        out.paste(img.crop((w//2, 0, w//2+1, cap)), (x, 0))
        out.paste(img.crop((w//2, h-cap, w//2+1, h)), (x, nh-cap))
    for y in range(cap, nh-cap):
        out.paste(img.crop((0, h//2, cap, h//2+1)), (0, y))
        out.paste(img.crop((w-cap, h//2, w, h//2+1)), (nw-cap, y))
    mid = img.crop((w//2, h//2, w//2+1, h//2+1))
    for y in range(cap, nh-cap):
        for x in range(cap, nw-cap):
            out.paste(mid, (x, y))
    return out

# ---------- assets ----------
topbar = x5(load(f"{LIVEKIT}/ui_topbar.png"))                     # 1290x140
navstrip = x5(load(f"{KIT}/ui_navbar.png"))                       # 1290x200
pip = x5(load(f"{LIVEKIT}/ui_score_pip.png"))                     # 40x60
pip_empty = x5(load(f"{LIVEKIT}/ui_score_pip_empty.png"))
chip_info_n = load(f"{KIT}/ui_chip_info.png")
chip_reach_n = load(f"{KIT}/ui_chip_reach.png")
badge_live_n = load(f"{KIT}/ui_badge_live.png")
panel_n = load(f"{LIVEKIT}/ui_panel_frame.png")
heart = x5(load(f"{LIVEKIT}/icon_heart_filled.png"))
arrow = x5(load(f"{LIVEKIT}/icon_arrow_up_right.png"))
daychip = x5(load(f"{LIVEKIT}/icon_day_chip.png"))
ic = {n: x5(load(f"{KIT}/icon_nav_{n}.png"))
      for n in ["home_active","home_inactive","feed_active","feed_inactive",
                "shop_active","shop_inactive","profile_active","profile_inactive"]}
ic_fol = x5(load(f"{KIT}/icon_stat_followers.png"))
ic_coin = x5(load(f"{KIT}/icon_stat_coin.png"))
btn_create = x5(load(f"{KIT}/ui_btn_create.png"))                 # 180x180
navdot = x5(load(f"{KIT}/ui_nav_dot.png"))                        # 30x20

# avatar silhouette: profile icon recolored to dark brown
pa = np.asarray(load(f"{KIT}/icon_nav_profile_active.png")).copy()
mask = pa[..., 3] > 0
pa[mask] = OL
avatar = x5(Image.fromarray(pa))                                   # 80x80

def make_chip(chip_native, icon, txt, txt_color, scale=4):
    t = text_img(txt, scale, txt_color)
    pad, gap = 15, 10
    wpx = pad + icon.width + gap + t.width + pad
    nw = (wpx + 4) // 5 + 1
    c = x5(nine_h(chip_native, nw))
    y_ic = (c.height - icon.height) // 2
    c.alpha_composite(icon, (pad, y_ic))
    c.alpha_composite(t, (pad + icon.width + gap, (c.height - t.height)//2 + 2))
    return c

def top_bar_layer(W, bar_y, canvas):
    canvas.alpha_composite(topbar, (0, bar_y))
    canvas.alpha_composite(avatar, (25, bar_y + 30))
    handle = text_img("@creator", 4, OL)
    title = text_img("Actually Viral", 3, BW)
    canvas.alpha_composite(handle, (135, bar_y + 25))
    canvas.alpha_composite(title, (135, bar_y + 85))
    chip_coin = make_chip(chip_info_n, ic_coin, "$277.8K", OL)
    chip_fol = make_chip(chip_info_n, ic_fol, "1.0M", OL)
    xc = W - 15 - chip_coin.width
    xf = xc - 15 - chip_fol.width
    canvas.alpha_composite(chip_fol, (xf, bar_y + 30))
    canvas.alpha_composite(chip_coin, (xc, bar_y + 30))
    # energy pips tray below bar, right-aligned
    tray_wpx = 5*40 + 4*8 + 2*16
    nw = (tray_wpx + 4)//5 + 1
    tray = x5(nine_h(chip_info_n, nw))
    tx = W - 15 - tray.width
    ty = bar_y + 140 + 12
    canvas.alpha_composite(tray, (tx, ty))
    for i in range(5):
        p = pip if i < 4 else pip_empty
        canvas.alpha_composite(p, (tx + 16 + i*48, ty + 10))
    return canvas

def nav_bar_layer(W, H, canvas, active, indicator_fill=True):
    bar_y = H - 294 if indicator_fill else H - 200
    canvas.alpha_composite(navstrip, (0, bar_y))
    if indicator_fill:
        d = ImageDraw.Draw(canvas)
        d.rectangle([0, bar_y + 200, W, H], fill=CR)
    slots = {"home": W//10, "feed": 3*W//10, "shop": 7*W//10, "profile": 9*W//10}
    icon_y = bar_y + 60
    for name, cx in slots.items():
        key = f"{name}_{'active' if name == active else 'inactive'}"
        canvas.alpha_composite(ic[key], (cx - 40, icon_y))
        if name == active:
            canvas.alpha_composite(navdot, (cx - 15, icon_y + 92))
    canvas.alpha_composite(btn_create, (W//2 - 90, bar_y - 58))
    return bar_y

def reach_chip():
    t = text_img("+30% REACH", 3, AO)
    wpx = 15 + arrow.width + 8 + t.width + 15
    nw = (wpx + 4)//5 + 1
    c = x5(nine_h(chip_reach_n, nw))
    c.alpha_composite(arrow, (15, (c.height - arrow.height)//2))
    c.alpha_composite(t, (15 + arrow.width + 8, (c.height - t.height)//2 + 2))
    return c

def curve_chip():
    t = text_img("DAY 3/14", 3, OL)
    wpx = 15 + daychip.width + 8 + t.width + 15
    nw = (wpx + 4)//5 + 1
    c = x5(nine_h(chip_info_n, nw))
    c.alpha_composite(daychip, (15, (c.height - daychip.height)//2))
    c.alpha_composite(t, (15 + daychip.width + 8, (c.height - t.height)//2 + 2))
    return c

# ================= HOME 1290x2796 =================
W, H = 1290, 2796
room = load(f"{WORK}/room_fullbleed.png")
home = room.copy()
top_bar_layer(W, 315, home)
nav_y = nav_bar_layer(W, H, home, "home")
rc = reach_chip()
home_b = home.copy()
home.alpha_composite(rc, (30, nav_y - rc.height - 25))
home.convert("RGB").save(f"{MOCK}/home_1290x2796.png")
# variant: live curve running
cc = curve_chip()
home_b.alpha_composite(cc, (W - 30 - cc.width, nav_y - cc.height - 25))
home_b.convert("RGB").save(f"{MOCK}/home_curve_running_1290x2796.png")

# ================= FEED 1290x2796 =================
feed = Image.new("RGBA", (W, H), (245, 232, 212, 255))
top_bar_layer(W, 315, feed)
nav_y = nav_bar_layer(W, H, feed, "feed")
cap = text_img("RECENT POSTS", 3, BW)
feed.alpha_composite(cap, (75, 520))
topics = [("Gaming", "gaming", "12.4K", True), ("Cooking", "cooking", "8.1K", False),
          ("Fitness", "fitness", "300", False), ("Gaming", "gaming", "1.2K", False)]
card_h, card_y = 430, 600
for name, icon, likes, live in topics:
    card = x5(nine_box(panel_n, 246, card_h//5, cap=6))
    tic = load(f"{PIXUI}/icon_topic_{icon}.png")
    tic = tic.resize((tic.width*5, tic.height*5), Image.NEAREST)
    sq = Image.new("RGBA", (200, 200), (230, 215, 184, 255))
    d = ImageDraw.Draw(sq)
    d.rectangle([0, 0, 199, 199], outline=(217, 201, 168, 255), width=5)
    sq.alpha_composite(tic, ((200 - tic.width)//2, (200 - tic.height)//2))
    card.alpha_composite(sq, (50, (card.height - 200)//2))
    nm = text_img(name, 4, OL)
    card.alpha_composite(nm, (290, 110))
    if live:
        # live badge + day
        bt = text_img("LIVE", 3, CH)
        bw_px = 50 + bt.width + 18
        nwb = (bw_px + 4)//5 + 1
        bd = x5(nine_h(badge_live_n, nwb, cap_l=9, cap_r=4))
        bd.alpha_composite(bt, (50, (bd.height - bt.height)//2 + 2))
        card.alpha_composite(bd, (290 + nm.width + 25, 108))
        sub = text_img("DAY 3/14", 3, BW)
    else:
        sub = text_img("PUBLISHED", 3, BW)
    card.alpha_composite(sub, (290, 200))
    lk = text_img(likes, 4, OL)
    card.alpha_composite(lk, (card.width - 60 - lk.width, (card.height - lk.height)//2))
    card.alpha_composite(heart, (card.width - 60 - lk.width - 95, (card.height - heart.height)//2 - 5))
    feed.alpha_composite(card, (30, card_y))
    card_y += card_h + 25
feed.convert("RGB").save(f"{MOCK}/feed_1290x2796.png")

# ================= 4:3 (1290x1720) =================
H2 = 1720
room43 = room.crop((0, 300, W, 300 + H2)).copy()
top_bar_layer(W, 40, room43)
nav_y2 = nav_bar_layer(W, H2, room43, "home", indicator_fill=False)
rc2 = reach_chip()
room43.alpha_composite(rc2, (30, nav_y2 - rc2.height - 25))
room43.convert("RGB").save(f"{MOCK}/home_4x3_1290x1720.png")

# ================= top bar close-ups =================
cu = load(f"{MOCK}/home_1290x2796.png").crop((0, 295, W, 700))
cu = cu.resize((cu.width*2, cu.height*2), Image.NEAREST)
cu.convert("RGB").save(f"{MOCK}/topbar_closeup_19x9.png")
cu2 = load(f"{MOCK}/home_4x3_1290x1720.png").crop((0, 20, W, 425))
cu2 = cu2.resize((cu2.width*2, cu2.height*2), Image.NEAREST)
cu2.convert("RGB").save(f"{MOCK}/topbar_closeup_4x3.png")
print("mockups done")
