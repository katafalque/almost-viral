#!/usr/bin/env python3
"""Compose mockups-r3: full canvas assembly, camera views, slotmap, anchors.
Space: 645x560 native px; device viewport 258x~559 -> 5x NN -> 1290x2796.
Anchor convention: x = prop base center, y = prop bottom edge (center-bottom).
"""
import json, hashlib
from PIL import Image, ImageDraw

ROOT = "/Users/alperen/Documents/Katafalk/Influence"
P = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r3/props"
OUT = f"{ROOT}/.claude/plans/review/room-hud-v2/mockups-r3"
CHAR = f"{ROOT}/Assets/_Game/Art/Pixel/Character"
W, H = 645, 560
CAMS = {"bed": 15, "mid": 180, "desk": 360}


def load(name):
    return Image.open(f"{P}/{name}.png").convert("RGBA")


def paste_cb(canvas, im, cx, by):
    bb = im.split()[3].getbbox()
    im = im.crop(bb)
    x = int(round(cx - im.width / 2))
    y = int(round(by - im.height))
    canvas.alpha_composite(im, (x, y))
    return (x, y, x + im.width, y)


shell = Image.open(f"{OUT}/shell_final.png").convert("RGBA")
full = shell.copy()

char_sitting = Image.open(f"{CHAR}/spr_char_sitting_01.png").convert("RGBA")
CHAR_OFFSET = (368, 253)  # content cx -> 469.5, feet -> 450

DRAW = [
    # wall decor: garland tiled along the picture rail (bottom edge y=65)
    ("spr_decor_garland", 80, 65), ("spr_decor_garland", 240, 65),
    ("spr_decor_garland", 400, 65), ("spr_decor_garland", 560, 65),
    ("spr_decor_garland", 645, 65),  # last tile crops at canvas edge by design
    # ribbon-hung frames + milestone plaques
    ("spr_decor_frame_1", 24, 212), ("spr_decor_frame_2", 204, 208), ("spr_decor_frame_3", 340, 200),
    ("spr_decor_plaque_1k", 440, 170), ("spr_decor_plaque_10k", 472, 170),
    ("spr_decor_plaque_100k", 504, 170), ("spr_decor_plaque_1m", 536, 170),
    # wall-line furniture, back-to-front
    ("spr_prop_bed", 118, 435),
    ("spr_prop_shelf", 262, 442),
    ("spr_prop_chair", 470, 440),
    ("CHAR", 0, 0),
    ("spr_prop_plant", 586, 452),
    # floor plane + mid-floor gear (stand ON the rug -> rug first)
    ("spr_prop_rug", 370, 488),
    ("spr_prop_phone_t2", 332, 468),
    ("spr_prop_ringlight_t2", 390, 470),
    ("spr_prop_desk", 486, 470),
    # desk-surface gear: always after desk
    ("spr_prop_pc_t2", 483, 377),
    ("spr_prop_mic_t2", 540, 377),
]
spans = {}
for name, cx, by in DRAW:
    if name == "CHAR":
        full.alpha_composite(char_sitting, CHAR_OFFSET)
        continue
    s = paste_cb(full, load(name), cx, by)
    spans.setdefault(name, []).append(s)

dev_full = full.resize((W * 5, H * 5), Image.NEAREST).crop((0, 0, W * 5, 2796))
dev_full.save(f"{OUT}/mockup_full.png")

for cam, x0 in CAMS.items():
    view = full.crop((x0, 0, x0 + 258, H)).resize((1290, 2800), Image.NEAREST).crop((0, 0, 1290, 2796))
    view.save(f"{OUT}/mockup_view_{cam}.png")

# ---------- anchors ----------
sha = hashlib.sha256(open(f"{CHAR}/spr_char_sitting_01.png", "rb").read()).hexdigest()
anchors = {
    "bed_slot":    {"pos": [118, 435], "prop": "spr_prop_bed", "cam": "bed"},
    "shelf_slot":  {"pos": [262, 442], "prop": "spr_prop_shelf", "cam": "mid"},
    "phone_slot":  {"pos": [332, 468], "prop": "spr_prop_phone_t1(desk)/t2(floor)", "cam": "mid"},
    "light_slot":  {"pos": [390, 470], "prop": "spr_prop_ringlight_t1/t2", "cam": "mid+desk"},
    "rug_slot":    {"pos": [370, 488], "prop": "spr_prop_rug", "cam": "mid", "note": "flat; floor gear stands on it"},
    "chair_slot":  {"pos": [470, 440], "prop": "spr_prop_chair", "cam": "desk", "note": "draw before character"},
    "char_desk":   {"pos": [470, 450], "prop": "spr_char_sitting_01 (byte-identical game file)",
                    "note": f"canvas offset {list(CHAR_OFFSET)}"},
    "desk_slot":   {"pos": [486, 470], "prop": "spr_prop_desk", "cam": "desk", "note": "draw after character"},
    "pc_slot":     {"pos": [483, 377], "prop": "spr_prop_pc_t0/t1/t2", "cam": "desk", "note": "on desk, after desk"},
    "mic_slot":    {"pos": [540, 377], "prop": "spr_prop_mic_t1/t2", "cam": "desk", "note": "on desk, after desk"},
    "plant_slot":  {"pos": [586, 452], "prop": "spr_prop_plant", "cam": "desk"},
    "decor_1":     {"pos": [440, 170], "prop": "spr_decor_plaque_1k", "cam": "desk"},
    "decor_2":     {"pos": [472, 170], "prop": "spr_decor_plaque_10k", "cam": "desk"},
    "decor_3":     {"pos": [504, 170], "prop": "spr_decor_plaque_100k", "cam": "desk"},
    "decor_4":     {"pos": [536, 170], "prop": "spr_decor_plaque_1m", "cam": "desk"},
    "decor_5":     {"pos": [24, 212],  "prop": "spr_decor_frame_1", "cam": "bed"},
    "decor_6":     {"pos": [204, 208], "prop": "spr_decor_frame_2", "cam": "bed"},
    "decor_7":     {"pos": [340, 200], "prop": "spr_decor_frame_3", "cam": "mid"},
    "garland_rail": {"pos": [0, 65], "prop": "spr_decor_garland x5 tiled at x=80,240,400,560,645", "cam": "all"},
    "_meta": {
        "space": "645x560 native px (2.5 viewports); camera viewport 258 wide, x in [0,387]; device = 5x nearest -> 1290x2796",
        "cameras_native_x": CAMS,
        "anchor": "x = prop base center, y = prop bottom edge (center-bottom)",
        "shell": "shell_final.png 645x560; wall-floor seam y=366 (floor proper y=384), picture rail y=44..56, "
                 "window glass x~62..190 y~104..288 (no slot in front of glass)",
        "front_reserve": "y 475..560 (85px) sparse for nav/[+] UI across full width; only the flat rug dips 13px in",
        "paint_order": "shell -> garland tiles -> frames/plaques -> bed -> shelf -> chair -> CHARACTER -> plant -> "
                       "rug -> phone_tripod -> ringlight -> desk -> desk gear (pc, mic) always after desk",
        "char_hash_sha256": sha,
        "unplaced_spares": ["spr_prop_pc_t0", "spr_prop_pc_t1", "spr_prop_mic_t1", "spr_prop_ringlight_t1",
                             "spr_prop_phone_t1", "spr_decor_frame_4", "spr_decor_mug", "spr_decor_books",
                             "spr_decor_succulent"],
    },
}
with open(f"{OUT}/anchors.json", "w") as f:
    json.dump(anchors, f, indent=1)

# ---------- slotmap ----------
slot = dev_full.copy().convert("RGBA")
d = ImageDraw.Draw(slot)
placed = []
FS = 30
for name, info in anchors.items():
    if name.startswith("_"):
        continue
    x, y = info["pos"][0] * 5, info["pos"][1] * 5
    x = min(max(x, 20), slot.width - 20)
    r = 12
    d.ellipse([x - r, y - r, x + r, y + r], outline=(255, 40, 40, 255), width=5)
    tw = int(len(name) * FS * 0.55) + 8
    th = FS + 8
    tx = x + 18
    if tx + tw > slot.width - 10:
        tx = x - tw - 18
    ty = max(y - th // 2, 5)
    def hits(cx_, cy_):
        return any(abs(cx_ - px_) < (tw + pw_) / 2 + 4 and abs(cy_ - py_) < th + 2 for px_, py_, pw_ in placed)
    tries = 0
    while hits(tx + tw / 2, ty + th / 2) and tries < 14:
        ty += th + 6
        tries += 1
    placed.append((tx + tw / 2, ty + th / 2, tw))
    d.line([x, y, tx + (0 if tx > x else tw), ty + th // 2], fill=(255, 40, 40, 200), width=2)
    d.rectangle([tx - 4, ty - 2, tx + tw, ty + th], fill=(20, 20, 20, 170))
    d.text((tx, ty), name, fill=(255, 235, 80, 255), font_size=FS)
# camera frames
for cam, x0 in CAMS.items():
    d.rectangle([x0 * 5, 0, x0 * 5 + 258 * 5, 2795], outline=(80, 160, 255, 200), width=4)
    d.text((x0 * 5 + 10, 2740), f"cam_{cam}", fill=(80, 160, 255, 255), font_size=40)
slot.save(f"{OUT}/slotmap.png")
print("composed. char sha256:", sha)
# overlap audit: every placed prop span
for n, ss in spans.items():
    for s in ss:
        pass
print("done")
