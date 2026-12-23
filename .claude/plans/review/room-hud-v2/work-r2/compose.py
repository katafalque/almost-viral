#!/usr/bin/env python3
"""Compose shell.png, optionA_r2_full.png, slotmap and anchors for room-hud-v2 R2.

Composition space: 258x560 native px (spr_room_bg 258x559 + 1 extended floor row),
device frame = 5x nearest -> 1290x2800, cropped to 1290x2796.
Anchor convention (layered-map contract): x = center of prop base, y = bottom edge.
"""
import json, hashlib
from PIL import Image, ImageDraw

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
P = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r2/props"
OUT = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r2"
CHAR = f"{ROOT}/Assets/_Game/Art/Pixel/Character"

W, H = 258, 560


def load(name, base=P):
    return Image.open(f"{base}/{name}.png").convert("RGBA")


def paste_cb(canvas, im, cx, by):
    """center-bottom anchored paste, anchored on alpha-content bbox (props carry a
    1px transparent safety border that must not offset placement)"""
    bb = im.split()[3].getbbox()
    im = im.crop(bb)
    x = int(round(cx - im.width / 2))
    y = int(round(by - im.height))
    canvas.alpha_composite(im, (x, y))
    return (x, y)


# ---------- 1. shell ----------
bg = Image.open(f"{ROOT}/Assets/_Game/Art/Pixel/Room/spr_room_bg.png").convert("RGBA")
shell = Image.new("RGBA", (W, H))
shell.alpha_composite(bg, (0, 0))
shell.alpha_composite(bg.crop((0, 558, W, 559)), (0, 559))  # extend last floor row

WALL_DECOR = [
    ("spr_decor_garland", 183, 104),
    ("spr_decor_poster_1", 182, 205),
    ("spr_decor_poster_2", 222, 210),
    ("spr_decor_frame_1", 38, 285),
    ("spr_decor_frame_2", 62, 285),
    ("spr_decor_frame_3", 86, 285),
    ("spr_decor_frame_4", 110, 285),
]
for name, cx, by in WALL_DECOR:
    paste_cb(shell, load(name), cx, by)
shell.save(f"{OUT}/shell.png")

# ---------- 2. full assembly ----------
full = shell.copy()

# ordered paint list: (name, cx, by) in draw order (y-sort with desk-surface override)
char_sitting = Image.open(f"{CHAR}/spr_char_sitting_01.png").convert("RGBA")

DRAW = [
    # wall-mounted progression props
    ("spr_prop_shelf", 200, 68),
    ("spr_prop_shelf_books", 170, 54),
    ("spr_prop_shelf_plant", 200, 54),
    ("spr_prop_shelf_clock", 226, 54),
    ("spr_decor_plaque_1k", 170, 130),
    ("spr_decor_plaque_10k", 194, 130),
    ("spr_decor_plaque_100k", 218, 130),
    ("spr_decor_plaque_1m", 242, 130),
    # floor y-sort back-to-front
    ("spr_prop_bed", 90, 395),
    ("spr_prop_chair", 185, 440),
    ("spr_prop_plant", 24, 445),
    ("CHAR", 0, 0),  # character: canvas-anchored below
    ("spr_prop_ringlight_t2", 128, 455),
    ("spr_prop_rug", 110, 492),
    ("spr_prop_desk", 193, 470),
    ("spr_prop_phone_t2", 60, 470),
    # desk-surface gear: drawn after desk (paint-order fix)
    ("spr_prop_pc_t2", 193, 377),
    ("spr_decor_mug", 146, 377),
    ("spr_prop_mic_t2", 240, 377),
]
for name, cx, by in DRAW:
    if name == "CHAR":
        # sitting sprite content bbox (68,39)-(135,197); content center x=101.5, feet y=197
        # target: content center x=185 (chair), feet at y=450
        full.alpha_composite(char_sitting, (84, 253))
        continue
    paste_cb(full, load(name), cx, by)

dev = full.resize((W * 5, H * 5), Image.NEAREST).crop((0, 0, 1290, 2796))
dev.save(f"{OUT}/optionA_r2_full.png")

# ---------- 3. anchors ----------
anchors = {
    "bed_slot":    {"pos": [90, 395],  "prop": "spr_prop_bed", "note": "sleep scene; blanket_edge overlays here"},
    "chair_slot":  {"pos": [185, 440], "prop": "spr_prop_chair", "note": "draw before character"},
    "char_desk":   {"pos": [185, 450], "prop": "spr_char_sitting_01 (byte-identical game file)", "note": "canvas offset (84,253)"},
    "desk_slot":   {"pos": [193, 470], "prop": "spr_prop_desk", "note": "draw after character"},
    "pc_slot":     {"pos": [193, 377], "prop": "spr_prop_pc_t0/t1/t2", "note": "on desk, draw after desk"},
    "mic_slot":    {"pos": [240, 377], "prop": "spr_prop_mic_t1/t2", "note": "on desk, draw after desk"},
    "light_slot":  {"pos": [128, 455], "prop": "spr_prop_ringlight_t1/t2"},
    "phone_slot":  {"pos": [60, 470],  "prop": "spr_prop_phone_t1(desk)/t2(floor)"},
    "shelf_slot":  {"pos": [200, 68],  "prop": "spr_prop_shelf"},
    "led_slot":    {"pos": [183, 104], "prop": "spr_decor_garland", "note": "baked into shell for mockup"},
    "decor_1":     {"pos": [170, 130], "prop": "spr_decor_plaque_1k"},
    "decor_2":     {"pos": [194, 130], "prop": "spr_decor_plaque_10k"},
    "decor_3":     {"pos": [218, 130], "prop": "spr_decor_plaque_100k"},
    "decor_4":     {"pos": [242, 130], "prop": "spr_decor_plaque_1m"},
    "decor_5":     {"pos": [182, 205], "prop": "spr_decor_poster_1", "note": "in shell"},
    "decor_6":     {"pos": [222, 210], "prop": "spr_decor_poster_2", "note": "in shell"},
    "decor_7":     {"pos": [38, 285],  "prop": "spr_decor_frame_1", "note": "in shell"},
    "decor_8":     {"pos": [62, 285],  "prop": "spr_decor_frame_2", "note": "in shell"},
    "decor_9":     {"pos": [86, 285],  "prop": "spr_decor_frame_3", "note": "in shell"},
    "decor_10":    {"pos": [110, 285], "prop": "spr_decor_frame_4", "note": "in shell"},
    "decor_11":    {"pos": [24, 445],  "prop": "spr_prop_plant"},
    "decor_12":    {"pos": [110, 492], "prop": "spr_prop_rug"},
    "decor_13":    {"pos": [146, 377], "prop": "spr_decor_mug", "note": "on desk"},
    "decor_14":    {"pos": [170, 54],  "prop": "spr_prop_shelf_books", "note": "on shelf"},
    "decor_15":    {"pos": [200, 54],  "prop": "spr_prop_shelf_plant", "note": "on shelf"},
    "decor_16":    {"pos": [226, 54],  "prop": "spr_prop_shelf_clock", "note": "on shelf"},
    "_meta": {
        "space": "258x560 native room px; device = 5x nearest -> 1290x2796",
        "anchor": "x = prop base center, y = prop bottom edge (center-bottom)",
        "paint_order": "shell(walls+wall decor) -> shelf group -> plaques -> y-sort floor props "
                       "(bed 395, chair 440, plant 445, CHARACTER 450, ringlight 455, "
                       "rug 492*, desk 470, phone_tripod 470) -> desk-surface gear (pc, mug, mic) always after desk. "
                       "*rug is flat floor dressing drawn before desk despite higher y.",
        "char_hash_sha256": hashlib.sha256(open(f"{CHAR}/spr_char_sitting_01.png", "rb").read()).hexdigest(),
    },
}
with open(f"{OUT}/optionA_r2_anchors.json", "w") as f:
    json.dump(anchors, f, indent=1)

# ---------- 4. slotmap ----------
slot = dev.copy().convert("RGBA")
d = ImageDraw.Draw(slot)
placed = []  # label rects for collision avoidance
FS = 30
for name, info in anchors.items():
    if name.startswith("_"):
        continue
    x, y = info["pos"][0] * 5, info["pos"][1] * 5
    r = 12
    d.ellipse([x - r, y - r, x + r, y + r], outline=(255, 40, 40, 255), width=5)
    tw = int(len(name) * FS * 0.55) + 8
    th = FS + 8
    tx = x + 18
    if tx + tw > 1280:
        tx = x - tw - 18
    ty = y - th // 2
    def hits(a):
        ax, ay = a
        return any(abs(ax - px) < (tw + pw) / 2 + 4 and abs(ay - py) < th + 2
                   for px, py, pw in placed)
    tries = 0
    while hits((tx + tw / 2, ty + th / 2)) and tries < 12:
        ty += th + 6
        tries += 1
    placed.append((tx + tw / 2, ty + th / 2, tw))
    d.line([x, y, tx + (0 if tx > x else tw), ty + th // 2], fill=(255, 40, 40, 200), width=2)
    d.rectangle([tx - 4, ty - 2, tx + tw, ty + th], fill=(20, 20, 20, 170))
    d.text((tx, ty), name, fill=(255, 235, 80, 255), font_size=FS)
slot.save(f"{OUT}/optionA_r2_slotmap.png")
print("shell, full, anchors, slotmap written")
print("char sha256:", anchors["_meta"]["char_hash_sha256"])
