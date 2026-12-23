#!/usr/bin/env python3
import re, os
W = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/room-hud-v2/work-r3s2/raw"

def load(name):
    txt = open(f"{W}/{name}.prompt.txt").read()
    size = txt.split("\n")[0].replace("size: ", "")
    prompt = txt.split("---\n", 1)[1].strip()
    return size, prompt

# --- shell_r2: fix seam height + deeper wall ---
size, p = load("shell")
p = p.replace(
 "one long back wall filling roughly the upper 65 percent of the image, a floor band filling the lower 35 percent",
 "one long back wall filling EXACTLY the upper 65 percent of the image, and the honey-blond parquet floor band filling the ENTIRE lower 35 percent — the wall-floor boundary line sits at 65 percent of image height, clearly LOWER than a typical room shot, giving a deep generous floor")
p = p.replace(
 "around #E9C9A6 flat fill with #DDB891 shading",
 "around #E6C29C flat fill with #D9AF85 shading, CLEARLY a full shade deeper and more muted than the concept reference wall")
p += (" IMPORTANT proportions summary: picture rail at 14 percent of image height; window sill bottom at 50 percent; "
 "wall-floor seam at 65 percent; the bottom 35 percent of the image is entirely parquet floor.")
open(f"{W}/shell_r2.prompt.txt","w").write(f"size: {size}\n---\n{p}\n")

# --- desk_r2: compact aspect ---
size, p = load("desk")
p = p.replace(
 "Slightly wider than tall, desk-height proportions.",
 "COMPACT silhouette: total width only about 1.2 times total height — a short worktop slab, the two trestles close together, desk-height proportions. NOT a long wide table.")
open(f"{W}/desk_r2.prompt.txt","w").write(f"size: {size}\n---\n{p}\n")

# --- ringlights_r2: solid opaque stands ---
size, p = load("ringlights_1x2")
p = p.replace("on a slim ivory tripod stand with brass joints",
 "on a slim tripod stand made of SOLID pale birch wood with brass joints")
p = p.replace("on a taller sturdier ivory tripod with brass fittings",
 "on a taller sturdier SOLID pale birch tripod with brass fittings")
p += (" CRITICAL: every part of both tripods — legs, center pole, knobs, feet — must be fully OPAQUE solid pixels in warm birch tan "
 "(around #D9B98C) with a thin dark warm-brown outline around every leg. No white legs, no ivory legs, no translucent or "
 "ghosted parts, no magenta showing through any solid part. Only the open air between the legs and the hole inside each "
 "glowing ring shows the magenta background. The warm glow halo around each ring must stay TIGHT, within a few pixels of the ring.")
open(f"{W}/ringlights_r2.prompt.txt","w").write(f"size: {size}\n---\n{p}\n")

# --- plaques_r2: opaque saturated ribbons ---
size, p = load("plaques_2x2")
p = p.replace("each hanging from a thin muted blush ribbon with a small bow at the top (ribbon and bow included in the sprite)",
 "each hanging from a clearly visible muted blush-pink ribbon (around #E39AA6, with a darker rose outline) with a chunky bow at the top — ribbon and bow included in the sprite, drawn thick and fully OPAQUE, at least 3 pixels wide, never pale, never white, never translucent, no magenta showing through the ribbon or bow")
open(f"{W}/plaques_r2.prompt.txt","w").write(f"size: {size}\n---\n{p}\n")
print("r2 prompts written")
