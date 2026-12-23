#!/usr/bin/env python3
"""Option B — 3/4 depth (Stardew-style) mockup (PLAN-room-hud-v2 Phase 1).

New room shell is hand-pixelled HERE from the existing kit's exact pixels:
  - back wall: flat fill in spr_room_bg's wall color, window+curtains cropped
    1:1 from spr_room_bg (no redraw)
  - trim + floor: cropped/tiled 1:1 from spr_room_bg's own trim+plank rows
  - left wall return: darkened wall fill as a stair-stepped parallelogram with
    its own slanted baseboard -> sells the receding floor plane
Floor plane = ~67% of screen; furniture along back + left walls, y-sorted.
Character/props: EXISTING sprites pasted unchanged (the point of the test).

Variants: char at desk (optionB_desk.png) and asleep on bed (optionB_bed.png).
1x canvas 258x560 -> nearest-neighbor 5x -> crop 1290x2796.
"""
from PIL import Image, ImageDraw
import os, json

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
PIX = os.path.join(ROOT, "Assets/_Game/Art/Pixel")
HERE = os.path.dirname(os.path.abspath(__file__))
MOCK = os.path.join(HERE, "..", "mockups")
DECOR = os.path.join(MOCK, "decor")

W, H = 258, 560
WALL_H = 176                 # back wall height (near-frontal, shorter than A)
WALL = (149, 151, 133, 255)  # exact spr_room_bg wall color
WALL_L = (133, 135, 117, 255)  # left wall, one step darker (turn cue)
TRIM_TOP = (136, 115, 96, 255)
TRIM_DK = (92, 65, 45, 255)
TRIM_MID = (135, 94, 64, 255)
CORNER = (120, 122, 105, 255)


def L(p):
    return Image.open(p).convert("RGBA")


def build_shell():
    bg = L(os.path.join(PIX, "Room/spr_room_bg.png"))
    c = Image.new("RGBA", (W, H), WALL)
    # floor: reuse bg trim+plank rows 1:1 (trim starts at bg y=337)
    c.paste(bg.crop((0, 337, W, 559)), (0, WALL_H))            # 176..398
    c.paste(bg.crop((0, 392, W, 559)), (0, 398))               # 398..565 (both cuts on plank seams)
    # window + curtains cropped 1:1 from bg onto the back wall
    c.paste(bg.crop((18, 100, 142, 250)), (44, 8))
    # left wall return: parallelogram (0,0)-(44,0)-(44,WALL_H)-(0,262)
    d = ImageDraw.Draw(c)
    d.polygon([(0, 0), (43, 0), (43, WALL_H - 1), (0, 261)], fill=WALL_L)
    d.line([(44, 0), (44, WALL_H - 1)], fill=CORNER)           # corner seam
    # slanted baseboard along the left wall's floor edge
    for off, col in ((0, TRIM_TOP), (1, TRIM_DK), (2, TRIM_MID), (3, TRIM_MID)):
        d.line([(0, 262 + off * 2), (43, WALL_H - 1 + off * 2)], fill=col, width=2)
    return c


def build(char_mode, out_name, anchors_out=None):
    c = build_shell()
    fairy = L(os.path.join(DECOR, "spr_decor_fairy_lights.png"))
    led_shelf = fairy.crop((0, 0, 111, 16))

    items = [
        # --- back wall ---
        ("shelf",       L(os.path.join(PIX, "Props/spr_prop_shelf_decor.png")), (147, 14)),
        ("led_strip",   led_shelf,                                              (147, 72)),
        ("sill_plant",  L(os.path.join(DECOR, "spr_decor_sill_plant.png")),     (74, 143)),
        ("plaque_1k",   L(os.path.join(PIX, "Props/spr_decor_plaque_1k.png")),   (146, 96)),
        ("plaque_10k",  L(os.path.join(PIX, "Props/spr_decor_plaque_10k.png")),  (174, 96)),
        ("plaque_100k", L(os.path.join(PIX, "Props/spr_decor_plaque_100k.png")), (202, 96)),
        ("plaque_1m",   L(os.path.join(PIX, "Props/spr_decor_plaque_1m.png")),   (230, 96)),
        ("poster_sun",  L(os.path.join(DECOR, "spr_decor_poster_sun.png")),     (152, 122)),
        ("poster_heart",L(os.path.join(DECOR, "spr_decor_poster_heart.png")),   (200, 128)),
        # --- floor plane, far -> near (y-sorted by baseline) ---
        ("chair",       L(os.path.join(PIX, "Props/spr_prop_chair.png")),       (136, 150)),  # baseline 289
    ]
    if char_mode == "desk":
        items.append(("char_sitting", L(os.path.join(PIX, "Character/spr_char_sitting_01.png")), (91, 120)))
    items += [
        ("plant",       L(os.path.join(PIX, "Props/spr_prop_plant.png")),       (224, 238)),  # baseline 308, right of desk
        ("desk",        L(os.path.join(PIX, "Props/spr_prop_desk.png")),        (140, 200)),  # baseline 345
        ("pc",          L(os.path.join(PIX, "Props/spr_prop_pc_t2.png")),       (143, 198)),
        ("mic",         L(os.path.join(PIX, "Props/spr_prop_mic_t2.png")),      (196, 195)),
        ("ringlight",   L(os.path.join(PIX, "Props/spr_prop_ringlight_t2.png")),(40, 135)),   # baseline 327, left corner
        ("bed",         L(os.path.join(PIX, "Props/spr_prop_bed.png")),         (-10, 330)),  # baseline 397, along left wall
    ]
    if char_mode == "bed":
        items.append(("char_sleeping", L(os.path.join(PIX, "Character/spr_char_sleeping_01.png")), (-17, 180)))
        items.append(("blanket_edge",  L(os.path.join(PIX, "Props/spr_prop_blanket_edge.png")),    (-10, 330)))
    items += [
        ("rug",         L(os.path.join(DECOR, "spr_decor_rug.png")),            (62, 420)),   # nearest
        ("phone",       L(os.path.join(PIX, "Props/spr_prop_phone_t2.png")),    (100, 400)),
    ]

    for name, im, (x, y) in items:
        c.alpha_composite(im, dest=(max(x, 0), max(y, 0)),
                          source=(max(-x, 0), max(-y, 0)))

    anchors = {
        "bed_slot":   (90, 397),  "desk_slot": (191, 345),
        "chair_slot": (188, 289), "pc_slot":   (187, 257),
        "mic_slot":   (218, 250), "light_slot": (78, 327),
        "phone_slot": (113, 451),
        "decor_1": (156, 106), "decor_2": (184, 106),
        "decor_3": (212, 106), "decor_4": (240, 106),
        "decor_5": (251, 308),  "decor_6": (128, 466),
        "decor_7": (168, 143), "decor_8": (213, 145),
        "shelf_slot": (202, 43), "led_slot": (202, 80),
    }

    big = c.resize((W * 5, H * 5), Image.NEAREST).crop((0, 0, 1290, 2796))
    big.save(os.path.join(MOCK, out_name))
    if anchors_out:
        with open(os.path.join(MOCK, anchors_out), "w") as f:
            json.dump(anchors, f, indent=1)
    print("wrote", os.path.abspath(os.path.join(MOCK, out_name)))


if __name__ == "__main__":
    build("desk", "optionB_desk.png", "optionB_anchors.json")
    build("bed", "optionB_bed.png")
