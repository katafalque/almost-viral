#!/usr/bin/env python3
"""Slot-map overlays for the Phase-1 mockups (PLAN-room-hud-v2).

Reads optionA_full.png / optionB_desk.png + the anchor JSONs written by the
builders (1x coords), draws named anchors at device resolution (5x):
crosshair dot + leader line + label chip. Overlay is review-only chrome —
NOT pixel-art, so it is drawn at 1290x2796 for legibility on device.

Slot semantics (implementer turns these into PropSlotSO anchors verbatim):
  bed_slot, desk_slot, chair_slot          — furniture
  pc_slot, mic_slot, light_slot, phone_slot — the 4 gear lines; every tier of a
                                              line renders at its line's slot
  decor_1..4 — milestone plaques 1k/10k/100k/1m (wall)
  decor_5    — plant, decor_6 — rug (+ phone tripod parks on it),
  decor_7..8 — posters (future milestone decor)
  shelf_slot, led_slot — shelf styling + LED strip anchors
Anchor convention: floor/furniture = bottom-center pivot; wall = center pivot.
"""
from PIL import Image, ImageDraw, ImageFont
import os, json

HERE = os.path.dirname(os.path.abspath(__file__))
MOCK = os.path.join(HERE, "..", "mockups")
FONT = ImageFont.truetype("/System/Library/Fonts/Menlo.ttc", 34, index=1)  # Menlo Bold

DOT = (255, 80, 80, 255)
DOT_RING = (255, 255, 255, 255)
CHIP = (30, 30, 30, 210)
TXT = (255, 255, 255, 255)

# label side hints per slot to avoid collisions: (dx, dy) of chip rel. anchor
OFFS = {
    "bed_slot": (-380, 30), "desk_slot": (40, 70), "chair_slot": (170, -40),
    "pc_slot": (-320, -10), "mic_slot": (60, -80), "light_slot": (-60, 70),
    "phone_slot": (-300, 50), "decor_1": (60, -110), "decor_2": (-40, 60),
    "decor_3": (30, -90), "decor_4": (30, 60), "decor_5": (-60, 70),
    "decor_6": (200, 70), "decor_7": (-260, 40), "decor_8": (60, 40),
    "shelf_slot": (-300, -20), "led_slot": (-460, -10),
}


def overlay(mock_png, anchors_json, out_png):
    im = Image.open(os.path.join(MOCK, mock_png)).convert("RGBA")
    anchors = json.load(open(os.path.join(MOCK, anchors_json)))
    ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    for name, (ax1, ay1) in anchors.items():
        ax, ay = ax1 * 5, ay1 * 5          # 1x -> device px
        dx, dy = OFFS.get(name, (40, 40))
        cx, cy = ax + dx, ay + dy
        # label chip
        tw = d.textlength(name, font=FONT)
        pad = 10
        box = [cx, cy, cx + tw + 2 * pad, cy + 48]
        # clamp inside image
        if box[2] > im.width - 6:
            sh = box[2] - (im.width - 6); box[0] -= sh; box[2] -= sh; cx -= sh
        if box[0] < 6:
            sh = 6 - box[0]; box[0] += sh; box[2] += sh; cx += sh
        if box[3] > im.height - 6:
            sh = box[3] - (im.height - 6); box[1] -= sh; box[3] -= sh; cy -= sh
        # leader line to nearest chip edge midpoint
        lx = min(max(ax, box[0]), box[2]); ly = min(max(ay, box[1]), box[3])
        d.line([(ax, ay), (lx, ly)], fill=DOT_RING, width=3)
        d.line([(ax, ay), (lx, ly)], fill=DOT, width=1)
        d.rounded_rectangle(box, radius=12, fill=CHIP, outline=DOT_RING, width=2)
        d.text((box[0] + pad, cy + 6), name, font=FONT, fill=TXT)
        # anchor marker: ring + dot + crosshair
        d.ellipse([ax - 14, ay - 14, ax + 14, ay + 14], outline=DOT_RING, width=4)
        d.ellipse([ax - 7, ay - 7, ax + 7, ay + 7], fill=DOT)
        d.line([(ax - 22, ay), (ax + 22, ay)], fill=DOT_RING, width=2)
        d.line([(ax, ay - 22), (ax, ay + 22)], fill=DOT_RING, width=2)
    out = Image.alpha_composite(im, ov)
    out.save(os.path.join(MOCK, out_png))
    print("wrote", os.path.abspath(os.path.join(MOCK, out_png)))


if __name__ == "__main__":
    overlay("optionA_full.png", "optionA_anchors.json", "optionA_slotmap.png")
    overlay("optionB_desk.png", "optionB_anchors.json", "optionB_slotmap.png")
