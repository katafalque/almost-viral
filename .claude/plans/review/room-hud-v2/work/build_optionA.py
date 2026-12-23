#!/usr/bin/env python3
"""Option A — Enhanced frontal mockup (PLAN-room-hud-v2 Phase 1).

Composites EXISTING game sprites (byte-identical, only pasted) + new mockup
decor onto the existing room bg at 1x pixel grid (258x560), then nearest-
neighbor 5x -> 1290x2800 -> crop to 1290x2796.

Framing: room_bg offset -128 (live game uses ~-115; extra 13px = 'floor band
deepened slightly' per plan). floor_ext appended below bg, exactly like the
live Home screen stack. Floor line lands at canvas y=209 (1x).

All positions are 1x canvas coords, paste order = z-order (back -> front).
"""
from PIL import Image
import os, json

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
PIX = os.path.join(ROOT, "Assets/_Game/Art/Pixel")
HERE = os.path.dirname(os.path.abspath(__file__))
MOCK = os.path.join(HERE, "..", "mockups")
DECOR = os.path.join(MOCK, "decor")

W, H = 258, 560
BG_OFFSET = -128          # deepened floor band (live game ~ -115)


def L(path):
    return Image.open(path).convert("RGBA")


def build(char_mode="desk", out_name="optionA_full.png", anchors_out="optionA_anchors.json"):
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    bg = L(os.path.join(PIX, "Room/spr_room_bg.png"))
    ext = L(os.path.join(PIX, "Room/spr_room_floor_ext.png"))
    canvas.paste(bg, (0, BG_OFFSET))
    canvas.paste(ext, (0, BG_OFFSET + bg.height))   # authored continuation

    # led strip cropped to shelf width (under-shelf run)
    fairy = L(os.path.join(DECOR, "spr_decor_fairy_lights.png"))
    led_shelf = fairy.crop((0, 0, 111, 16))

    # (name, image, (x, y))  — paste order = z-order
    items = [
        # --- wall layer ---
        ("shelf",       L(os.path.join(PIX, "Props/spr_prop_shelf_decor.png")), (142, 30)),
        ("led_strip",   led_shelf,                                              (142, 86)),
        ("sill_plant",  L(os.path.join(DECOR, "spr_decor_sill_plant.png")),     (60, 92)),
        ("plaque_1k",   L(os.path.join(PIX, "Props/spr_decor_plaque_1k.png")),   (164, 110)),
        ("plaque_10k",  L(os.path.join(PIX, "Props/spr_decor_plaque_10k.png")),  (188, 110)),
        ("plaque_100k", L(os.path.join(PIX, "Props/spr_decor_plaque_100k.png")), (212, 110)),
        ("plaque_1m",   L(os.path.join(PIX, "Props/spr_decor_plaque_1m.png")),   (236, 110)),
        ("poster_sun",  L(os.path.join(DECOR, "spr_decor_poster_sun.png")),     (170, 140)),
        ("poster_heart",L(os.path.join(DECOR, "spr_decor_poster_heart.png")),   (212, 148)),
        # --- floor layer, far -> near ---
        ("bed",         L(os.path.join(PIX, "Props/spr_prop_bed.png")),         (-42, 160)),
        ("plant",       L(os.path.join(PIX, "Props/spr_prop_plant.png")),       (14, 262)),
        ("ringlight",   L(os.path.join(PIX, "Props/spr_prop_ringlight_t2.png")),(80, 168)),
        ("rug",         L(os.path.join(DECOR, "spr_decor_rug.png")),            (58, 412)),
        ("chair",       L(os.path.join(PIX, "Props/spr_prop_chair.png")),       (150, 205)),
    ]
    if char_mode == "desk":
        items.append(("char_sitting", L(os.path.join(PIX, "Character/spr_char_sitting_01.png")), (105, 175)))
    items += [
        ("desk",        L(os.path.join(PIX, "Props/spr_prop_desk.png")),        (154, 260)),
        ("pc",          L(os.path.join(PIX, "Props/spr_prop_pc_t2.png")),       (157, 258)),
        ("mic",         L(os.path.join(PIX, "Props/spr_prop_mic_t2.png")),      (214, 255)),
        ("phone",       L(os.path.join(PIX, "Props/spr_prop_phone_t2.png")),    (100, 384)),
    ]

    for name, im, (x, y) in items:
        canvas.alpha_composite(im, dest=(max(x, 0), max(y, 0)),
                               source=(max(-x, 0), max(-y, 0)))

    # slot anchors (1x canvas coords; bottom-center for floor, center for wall)
    anchors = {
        "bed_slot":   (30, 227),   "desk_slot": (204, 405),
        "chair_slot": (202, 344),  "pc_slot":   (201, 317),
        "mic_slot":   (234, 310),  "light_slot": (118, 360),
        "phone_slot": (113, 435),
        "decor_1": (174, 120), "decor_2": (198, 120),
        "decor_3": (222, 120), "decor_4": (246, 120),
        "decor_5": (41, 332),  "decor_6": (124, 435),
        "decor_7": (186, 161), "decor_8": (225, 165),
        "shelf_slot": (197, 60), "led_slot": (197, 92),
    }

    big = canvas.resize((W * 5, H * 5), Image.NEAREST).crop((0, 0, 1290, 2796))
    out = os.path.join(MOCK, out_name)
    big.convert("RGB").convert("RGBA").save(out)
    with open(os.path.join(MOCK, anchors_out), "w") as f:
        json.dump(anchors, f, indent=1)
    print("wrote", os.path.abspath(out))


if __name__ == "__main__":
    build()
