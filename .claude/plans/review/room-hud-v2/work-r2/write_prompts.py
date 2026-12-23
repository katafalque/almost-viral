#!/usr/bin/env python3
"""Write all generation prompt files for room-hud-v2 Phase 1 R2."""
import os

RAW = os.path.join(os.path.dirname(os.path.abspath(__file__)), "raw")

STYLE = (
    "Art style: clean modern pixel art for a cozy pastel mobile tycoon game, matching the "
    "attached room screenshot (first attached image): warm muted pastel palette (sage-green "
    "wall tones, warm wood browns, terracotta/rust accents, cream highlights), 2-3 tone "
    "hue-shifted shading ramps per material, thin dark warm-brown outline, never pure black, "
    "no dithering noise, crisp clean pixel clusters. Projection: strictly frontal side-view "
    "room sprite, seen straight on from the front, with only a small top face visible on "
    "horizontal surfaces. NOT isometric, NOT 3/4 diagonal rotation, NOT flat vector, NOT "
    "anime, NOT photorealistic, no gradients-as-decoration, no glossy specular, no gray "
    "studio lighting. The attached screenshot is a style/palette/projection reference ONLY - "
    "do not copy the character, furniture, or UI from it."
)

BG = (
    "Background must be 100% solid flat #FF00FF magenta, absolutely uniform: no gradients, "
    "no texture, no shadows, no floor plane, no contact shadow, no vignette. The subject must "
    "fit fully inside the image with generous magenta margin on all sides; no part may touch "
    "or cross the image edge. No text, no readable letters or numbers, no labels, no UI, no "
    "watermark, no borders, no grid lines."
)

GUIDE = (
    "The second attached image is a layout guide. Use it ONLY to understand the rows, "
    "columns, equal invisible cell slots, centering, spacing and safe padding. Do not "
    "reproduce the guide: no visible boxes, no rectangles, no center marks, no labels, no "
    "borders, no guide background."
)

PROMPTS = {
    # ---- one-by-one props ----
    "desk": (
        "1024x1024",
        f"Create a single prop sprite: one cozy wooden writing desk for a bedroom creator "
        f"studio. Frontal view: warm mid-brown wood, slightly lighter chunky tabletop with a "
        f"thin visible top face, a simple apron rail with one small drawer detail, two sturdy "
        f"visible front legs and a subtle hint of the back legs. Slightly wider than tall, "
        f"chunky cozy proportions. The desk is EMPTY - nothing on top of it. {STYLE} {BG}",
    ),
    "chair": (
        "1024x1024",
        f"Create a single prop sprite: one cozy desk chair seen from directly BEHIND (rear "
        f"view, as it will sit behind a desk facing away from the viewer). A rounded "
        f"sage-green padded backrest fills most of the sprite, small seat cushion edge "
        f"visible below it, four simple warm-brown wooden legs. Soft rounded silhouette, "
        f"cozy and chunky. {STYLE} {BG}",
    ),
    "bed": (
        "1536x1024",
        f"Create a single prop sprite: one cozy single bed seen from its front side (long "
        f"side facing the viewer). Low warm-brown wooden frame with a slightly taller rounded "
        f"headboard on the LEFT end and a low footboard on the RIGHT end, a terracotta/rust "
        f"quilted blanket covering the mattress with a cream sheet fold visible at the left, "
        f"one cream pillow leaning at the headboard. Long and low: about 3x wider than tall. "
        f"{STYLE} {BG}",
    ),
    "blanket_edge": (
        "1024x1024",
        f"Create a single prop sprite: a draped blanket-edge overlay piece - just the "
        f"front-hanging fold of a terracotta/rust quilted blanket, a soft rectangle of fabric "
        f"with a gently wavy bottom hem and 2-3 vertical fold creases, cream trim line along "
        f"the top edge. It will be layered over a lying character in bed. Wider than tall "
        f"(about 2:1). No bed frame, only the fabric drape. {STYLE} {BG}",
    ),
    "shelf": (
        "1536x1024",
        f"Create a single prop sprite: one EMPTY wooden wall shelf, frontal view - a single "
        f"horizontal warm-brown wooden board with a thin visible top face and two small "
        f"triangular wooden brackets underneath. Nothing on the shelf. Long and thin: about "
        f"5x wider than tall. {STYLE} {BG}",
    ),
    "rug": (
        "1536x1024",
        f"Create a single prop sprite: one flat oval area rug as seen lying on the floor of "
        f"a frontal side-view room: a strongly flattened horizontal ellipse (about 3x wider "
        f"than tall), cream woven base, terracotta border band, a few small sage-green "
        f"diamond motifs inside. Completely flat, no perspective tilt other than the "
        f"flattened ellipse shape. {STYLE} {BG}",
    ),
    "garland": (
        "1536x1024",
        f"Create a single prop sprite: a string of warm fairy lights (light garland) for a "
        f"bedroom wall. A thin dark-brown cord gently sagging in two shallow swags between "
        f"three attachment points, with about 8-10 small round bulbs hanging from it in soft "
        f"pastel warm colors (pale yellow, blush pink, mint, peach). Each lit bulb has a "
        f"small OPAQUE pale-yellow glow ring drawn in solid pixels tight around the bulb - "
        f"no wide halos, no transparency effects. Long and thin: about 5x wider than tall. "
        f"{STYLE} {BG}",
    ),
    "phone_t2": (
        "1024x1536",
        f"Create a single prop sprite: a modern smartphone mounted in portrait orientation "
        f"at the top of a full-height floor tripod. Slim dark-gray tripod with three splayed "
        f"legs, a center column, and a small phone clamp; the phone screen faces the viewer "
        f"showing a simple soft-gradient-free pastel camera UI abstract blocks (no readable "
        f"text). Tall and thin: about 2.5x taller than wide. Clean creator-gear look, cozy "
        f"palette accents. {STYLE} {BG}",
    ),
    # ---- custom 1x2 tall pack: ring lights ----
    "ringlights_1x2": (
        "1536x1024",
        f"Create exactly one 1x2 asset sheet (one row, two equal tall cells side by side) of "
        f"two related prop sprites for a creator bedroom studio. {GUIDE} LEFT CELL: tier-1 "
        f"ring light - a slim circular ring lamp with a warm glowing inner rim drawn as "
        f"opaque pale-yellow pixels, mounted on a simple slim tripod floor stand with three "
        f"small legs; the ring takes about 40% of the total height, the stand the rest. "
        f"RIGHT CELL: tier-2 professional ring light - a slightly larger, thicker ring with "
        f"brighter warm inner rim and a small phone clamp in its center, on a sturdier "
        f"tripod stand with a visible cable loop detail. Both are the same pixel-art style "
        f"and scale family; the right one is modestly larger overall (about 15% taller). "
        f"Each prop centered in its own cell within the central 60%, generous magenta "
        f"margin, nothing touching or crossing cell edges. {STYLE} {BG}",
    ),
    # ---- 3x3 gear pack ----
    "gear_3x3": (
        "1024x1024",
        f"Create exactly one 3x3 prop sheet (9 equal cells) of separate desk-scale prop "
        f"sprites for a creator bedroom studio, in row-major order: "
        f"1. a worn old budget laptop, open, dim pale screen facing the viewer, a small "
        f"sticker on the lid edge. "
        f"2. a modern flat desktop monitor on a slim stand, screen ON facing the viewer with "
        f"a simple pastel editing-app abstract layout (blocks only, no readable text). "
        f"3. a dual-monitor setup: two modern monitors side by side on low stands, screens "
        f"ON with abstract pastel content. "
        f"4. a small USB podcast microphone on a round desk base, dark body with a warm "
        f"copper grille accent. "
        f"5. a studio microphone hanging from a small desk boom arm with shock mount, "
        f"compact, clearly a desk-clamped arm (short arm, small clamp at its base). "
        f"6. a smartphone held upright in a mini tabletop tripod (tiny three-leg stand). "
        f"7. a leafy potted floor plant: terracotta pot, 5-6 big rounded sage-green leaves. "
        f"8. a small ceramic mug in terracotta with a cream heart motif (solid shape, not "
        f"text). "
        f"9. a small tidy stack of three pastel magazines/books lying flat. "
        f"{GUIDE} All props share the same style and frontal projection. Each prop centered "
        f"in its own cell within the central 55%, generous magenta gutters on all four "
        f"sides of every cell; no prop, cable, glow or fragment may touch or cross a cell "
        f"edge. This sheet contains only compact props. {STYLE} {BG}",
    ),
    # ---- 2x2 plaque pack ----
    "plaques_2x2": (
        "1024x1024",
        f"Create exactly one 2x2 prop sheet (4 equal cells) of four milestone award wall "
        f"plaques for a creator bedroom, in row-major order: "
        f"1. bronze tier: small warm-wood frame, cream mat, a solid bronze five-point star "
        f"badge in the center. "
        f"2. silver tier: same frame design, a solid silver star badge with a small shine "
        f"pixel. "
        f"3. gold tier: same frame design, a solid gold star badge with two shine pixels. "
        f"4. diamond tier: same frame design, an iridescent pale-blue/pink diamond-shaped "
        f"badge with sparkle pixels. "
        f"{GUIDE} All four share one identical frame design and scale so they read as a "
        f"progression; only the badge changes. Absolutely no letters or numbers. Each "
        f"plaque centered in its cell within the central 50%, generous magenta gutters, "
        f"nothing touching cell edges. {STYLE} {BG}",
    ),
    # ---- 3x3 decor pack ----
    "decor_3x3": (
        "1024x1024",
        f"Create exactly one 3x3 prop sheet (9 equal cells) of separate wall/shelf decor "
        f"prop sprites for a cozy creator bedroom, in row-major order: "
        f"1. small square picture frame, warm wood, tiny abstract pastel sun artwork. "
        f"2. small square picture frame, terracotta, tiny abstract sage leaf artwork. "
        f"3. small square picture frame, cream, tiny abstract blush heart artwork. "
        f"4. small square picture frame, dark walnut, tiny abstract mountain artwork. "
        f"5. a vertical wall poster: warm sunset scene in flat pastel shapes (sun circle "
        f"over arches), thin paper edge, one corner slightly lifted. "
        f"6. a vertical wall poster: pale blue background with a big pixel heart motif and "
        f"a small underline block (solid shapes, no readable text). "
        f"7. a row of four books leaning together (for a shelf), pastel spines in "
        f"terracotta, sage, cream, dusty blue. "
        f"8. a small round retro alarm clock, cream body, terracotta bells. "
        f"9. a tiny succulent in a small cream pot. "
        f"{GUIDE} All props share the same style and frontal projection. Each prop centered "
        f"in its own cell within the central 55%, generous magenta gutters; nothing may "
        f"touch or cross a cell edge. Absolutely no letters or numbers anywhere. "
        f"{STYLE} {BG}",
    ),
}

for name, (size, prompt) in PROMPTS.items():
    with open(os.path.join(RAW, f"{name}.prompt.txt"), "w") as f:
        f.write(f"size: {size}\n---\n{prompt}\n")
print(f"wrote {len(PROMPTS)} prompt files")
