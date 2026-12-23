from PIL import Image
import os

OUT = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/trends"
os.makedirs(OUT, exist_ok=True)

# Palette: outline = heart-icon dark brown; body = coral accent family;
# mid = wordmark mustard; core = mustard family light step.
PAL = {
    ".": (0, 0, 0, 0),
    "O": (0x4B, 0x2B, 0x20, 255),  # outline (matches icon_heart_filled)
    "C": (0xD9, 0x57, 0x6B, 255),  # coral accent
    "M": (0xE8, 0xA3, 0x3D, 255),  # wordmark mustard
    "L": (0xF8, 0xD0, 0x7A, 255),  # light mustard core
}

ROWS = [
    "........O.......",
    ".......OCO......",
    ".......OCO......",
    "......OCO.......",
    ".....OCCO.......",
    ".....OCCCO......",
    "....OCCMCCO.....",
    "...OCCCMMCCO....",
    "..OCCCMMMCCO....",
    "..OCCMMLMMCCO...",
    ".OCCMMLLLMMCCO..",
    ".OCCMLLLLLMCCO..",
    ".OCCMMLLLMMCCO..",
    "..OCCMMMMMCCO...",
    "...OCCCCCCCO....",
    "....OOOOOOO.....",
]
assert len(ROWS) == 16
for i, r in enumerate(ROWS):
    assert len(r) == 16, f"row {i} len {len(r)}"

img = Image.new("RGBA", (16, 16))
for y, row in enumerate(ROWS):
    for x, ch in enumerate(row):
        img.putpixel((x, y), PAL[ch])

img.save(os.path.join(OUT, "icon_flame.png"))

# verify binary alpha
alphas = {p[3] for p in img.getdata()}
print("alphas:", sorted(alphas))

# 5x nearest upscale
img.resize((80, 80), Image.NEAREST).save(os.path.join(OUT, "icon_flame_5x.png"))
print("written")
