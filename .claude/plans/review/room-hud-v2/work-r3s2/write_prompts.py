#!/usr/bin/env python3
import os
W = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/room-hud-v2/work-r3s2/raw"
os.makedirs(W, exist_ok=True)

STYLE = ("Art style: clean modern pixel art for a cozy pastel mobile tycoon game. "
 "The FIRST attached image defines pixel density and rendering style ONLY: crisp chunky pixels with hard pixel edges, "
 "clean pixel clusters, flat 2-3 tone hue-shifted shading ramps per material, thin dark warm-brown outline, never pure black, "
 "no dithering noise — do NOT copy its dark background, its characters, or any of its content. "
 "The SECOND attached image is the room this prop must live in ('Golden Hour Atelier': muted peach-blush plaster wall, ivory picture rail, "
 "honey-blond herringbone parquet, soft warm morning light) — match its palette temperature, light and pixel density; do not copy its window or wall into the prop. "
 "Material language for this furniture set: pale birch wood, natural rattan and woven cane, ivory painted wood, textiles in muted blush pink, "
 "soft sage green and cream, small warm brass accents. "
 "Projection: strictly frontal side-view room sprite, seen straight on from the front, with only a small top face visible on horizontal surfaces. "
 "NOT isometric, NOT 3/4 diagonal rotation, NOT flat vector, NOT anime, NOT photorealistic, no gradients-as-decoration, no glossy specular, no gray studio lighting. "
 "Background must be 100% solid flat #FF00FF magenta, absolutely uniform: no gradients, no texture, no shadows, no floor plane, no contact shadow, no vignette. "
 "The subject must fit fully inside the image with generous magenta margin on all sides; no part may touch or cross the image edge. "
 "No text, no readable letters or numbers, no labels, no UI, no watermark, no borders, no grid lines.")

GUIDE = ("The THIRD attached image is a layout guide. Use it ONLY to understand the rows, columns, equal invisible cell slots, centering, "
 "spacing and safe padding. Do not reproduce the guide: no visible boxes, no rectangles, no center marks, no labels, no borders, no guide background. "
 "All props share the same style and frontal projection. Each prop centered in its own cell within the central 55 percent of the cell, "
 "generous magenta gutters on all four sides of every cell; no prop, cable, glow or fragment may touch or cross a cell edge. ")

P = {}

P["shell"] = ("1536x1024",
 "Pixel art video game background for a cozy mobile tycoon game, landscape 1536x1024 — a WIDE empty bedroom wall, "
 "this image will be cropped and used as a side-scrolling room. "
 "Crisp chunky pixel art with hard pixel edges and clean pixel clusters, flat shading with 2-3 tones per surface, muted pastel palette, "
 "soft warm morning light. NOT smooth painting, NOT vector art, NOT 3D render, no gradients, no soft airbrushed texture, no speckle noise. "
 "The FIRST attached image defines pixel density and rendering style ONLY — do NOT copy its dark background, characters or content. "
 "The SECOND attached image is the approved concept of this exact room: same plaster wall language, same ivory picture rail, same baseboard, "
 "same arched window design with sheer tied curtain, same herringbone parquet — reproduce that room's architecture EXACTLY but with the changes below. "
 "Subject: a completely EMPTY wide bedroom interior in flat frontal projection: one long back wall filling roughly the upper 65 percent of the image, "
 "a floor band filling the lower 35 percent. Straight-on orthographic front view — no perspective depth, no side walls, no ceiling, full bleed to all four edges. "
 "Back wall: muted peach-blush plaster, ONE SHADE DEEPER than the concept reference — around #E9C9A6 flat fill with #DDB891 shading — still light, "
 "desaturated and pastel, not orange, not brown. A slim ivory picture-rail molding runs horizontally across the FULL width of the wall near its top "
 "(about 14 percent of image height from the top), and a slim ivory baseboard runs the full width where wall meets floor. "
 "Window: exactly ONE tall arched window (rounded top, ivory-white chunky frame, small sill, fan-shaped muntins in the arch, four tall panes below, "
 "flat pale blue morning sky and one small pixel cloud through the glass, one sheer white curtain gathered and tied to the right side), "
 "positioned with its center around 25 percent of the image width from the LEFT edge — NOT centered. "
 "The window is SHORTER than in the concept reference: its sill bottom sits at about 50 percent of image height, clearly HIGH on the wall, "
 "well above the floor — a high sill so furniture below never covers the glass. Window top stays just below the picture rail. "
 "Floor: honey-blond herringbone wood parquet, zigzag pattern, muted warm tan around #D9B98C with #C7A578 shading, chunky readable planks, "
 "continuous across the full width. "
 "The rest of the wall is COMPLETELY BARE: no second window, no garland, no picture frames, no shelves, no hooks, no decor of any kind — "
 "the wall decor from the concept reference must be OMITTED. The room is EMPTY: no furniture, no plants, no rug, no people, no animals, "
 "no text, no logos, no UI. The bottom 15 percent of the image is plain uncluttered floor.")

P["bed"] = ("1536x1024",
 "Create a single prop sprite: one cozy CANE DAYBED seen from its front long side. Rounded pale-birch frame with TWO symmetric low rounded arms "
 "(same height left and right — a daybed, not a bed with tall headboard), each arm holding an inset panel of woven natural cane mesh; "
 "small rounded birch feet. Mattress with a muted blush-pink quilted cover, a folded soft sage-green throw blanket draped over the right end, "
 "two plump pillows (one cream, one blush with thin cream stripes) leaning against the left arm. Long and low: about 2.5x wider than tall. " + STYLE)

P["desk"] = ("1024x1024",
 "Create a single prop sprite: one pale BIRCH TRESTLE DESK seen straight from the front. A thick rounded light-birch worktop slab resting on two "
 "A-frame trestle legs (angled leg pairs with a horizontal cross-bar, clearly open air between them — NOT solid panel legs, NOT drawers), "
 "small brass caps on the feet, one slim ivory open shelf-rail spanning between the trestles near the floor holding a couple of pastel boxes. "
 "Slightly wider than tall, desk-height proportions. The desktop surface is EMPTY — no computer, no lamp, no objects on top. " + STYLE)

P["chair"] = ("1024x1024",
 "Create a single prop sprite: one RATTAN CHAIR facing the viewer. Rounded barrel-shaped rattan back that curves down into the armrest line, "
 "the back panel filled with woven cane mesh, warm natural rattan frame in pale honey tone, a round muted blush-pink seat cushion, "
 "four slightly splayed pale birch legs. Taller than wide, cozy and rounded. " + STYLE)

P["shelf"] = ("1024x1536",
 "Create a single prop sprite: one LEANING LADDER SHELF seen straight from the front — a pale birch A-ladder-style bookshelf that leans back "
 "against a wall, with THREE shelf boards that get slightly deeper toward the bottom, ivory-painted shelf boards on a birch ladder frame. "
 "The shelves are styled with a few small objects: top shelf a tiny trailing ivy plant in a cream pot and a small round brass clock, "
 "middle shelf a short row of four pastel books (blush, sage, cream, muted blue spines, no readable text) and a tiny woven basket, "
 "bottom shelf a stack of two magazines and a small candle jar. Clearly taller than wide. " + STYLE)

P["rug"] = ("1536x1024",
 "Create a single prop sprite: one ROUND JUTE RUG lying flat on the floor, seen in frontal room projection so it reads as a wide squashed ellipse "
 "(about 3x wider than tall). Natural woven jute in warm sandy beige with visible concentric braid rings, a single muted blush-pink border ring "
 "near the edge, subtle stitch texture. Flat floor object, no perspective tilt beyond the squash, no shadow. " + STYLE)

P["plant"] = ("1024x1536",
 "Create a single prop sprite: one small potted OLIVE TREE floor plant. A round ivory ceramic pot with a single muted blush stripe, "
 "slim pale twisting trunk, and an airy rounded crown of small silvery sage-green leaves in readable pixel clusters. "
 "Clearly taller than wide, tree crown wider than the pot. " + STYLE)

P["phone_t2"] = ("1024x1536",
 "Create a single prop sprite: one smartphone mounted upright on a FLOOR TRIPOD. Ivory-painted slim tripod legs with warm brass joint fittings "
 "and a brass phone clamp holding a modern smartphone vertically, screen facing the viewer showing a simple abstract pastel camera-app layout "
 "(plain blocks only, no readable text). Clearly taller than wide, elegant and slim. " + STYLE)

P["garland"] = ("1536x1024",
 "Create a single prop sprite: one horizontal SCALLOPED PAPER GARLAND strip — a straight string with a row of small half-circle paper scallops "
 "hanging from it, alternating muted blush pink, soft sage green and cream, with a tiny stitch dot where each scallop meets the string. "
 "The strip runs perfectly horizontal across the middle of the image, both ends cut clean at a scallop boundary so the strip can tile seamlessly "
 "when repeated side by side. Very wide and short: about 8x wider than tall, centered vertically with large magenta margins above and below. " + STYLE)

P["ringlights_1x2"] = ("1536x1024",
 "Create exactly one 1x2 prop sheet (two equal side-by-side cells) of two tiers of RING LIGHT on tripod stands, in order: "
 "1. LEFT cell: tier-1 ring light — a modest warm-glowing LED ring (soft warm white glow, simple round frame) on a slim ivory tripod stand with "
 "brass joints, compact hobby size. "
 "2. RIGHT cell: tier-2 PRO ring light — a larger, brighter warm-glowing LED ring with a small phone clamp in its center, on a taller sturdier "
 "ivory tripod with brass fittings and a small control box on one leg. The tier-2 unit is clearly taller and more premium than tier-1. "
 + GUIDE + STYLE)

P["gear_3x3"] = ("1024x1024",
 "Create exactly one 3x3 prop sheet (9 equal cells) of separate desk-scale prop sprites for a creator bedroom studio, in row-major order: "
 "1. a worn old budget laptop in cream plastic, open, dim pale screen facing the viewer, one small sticker on the lid edge. "
 "2. a modern flat monitor in an ivory casing on a slim stand with brass foot, screen ON facing the viewer with a simple pastel editing-app "
 "abstract layout (blocks only, no readable text). "
 "3. a dual-monitor setup: two modern ivory monitors side by side on low brass-footed stands, screens ON with abstract pastel content. "
 "4. a small USB podcast microphone: cream body, warm brass grille, on a round weighted desk base. "
 "5. a studio microphone on a small desk boom arm with shock mount: ivory arm segments with brass hinges, small desk clamp at its base, compact. "
 "6. a smartphone held upright in a tiny tabletop tripod with brass legs. "
 "7. a small ceramic mug in muted blush with a cream heart motif (solid shape, not text). "
 "8. a tidy small stack of three pastel hardcover books lying flat (blush, sage, cream). "
 "9. a tiny succulent in a small cream pot. " + GUIDE + STYLE)

P["plaques_2x2"] = ("1024x1024",
 "Create exactly one 2x2 prop sheet (4 equal cells) of milestone award mini-frames for a creator's wall, each hanging from a thin muted blush "
 "ribbon with a small bow at the top (ribbon and bow included in the sprite), each a small ivory pixel-art frame with a badge inside, "
 "in row-major order: 1. a small BRONZE star badge on a cream field. 2. a SILVER star badge on a cream field. 3. a GOLD star badge on a cream "
 "field. 4. a shiny IRIDESCENT pastel diamond badge on a cream field, clearly the most premium. Same frame size across all four; only the badge "
 "changes. No numbers, no letters. " + GUIDE + STYLE)

P["frames_2x2"] = ("1024x1024",
 "Create exactly one 2x2 prop sheet (4 equal cells) of small framed pictures for a cozy wall, each hanging from a thin ribbon with a small bow "
 "at the top (ribbon and bow included in the sprite, ribbons in muted blush or sage), each a small pixel-art frame in birch or ivory, "
 "in row-major order: 1. a tiny potted flower artwork. 2. a tiny sun over hills artwork. 3. a tiny abstract arch shapes artwork in blush and "
 "sage. 4. a tiny heart artwork on cream. Simple readable pixel art inside each frame, no text. " + GUIDE + STYLE)

for name, (size, prompt) in P.items():
    with open(f"{W}/{name}.prompt.txt", "w") as f:
        f.write(f"size: {size}\n---\n{prompt}\n")
    print(name, size, len(prompt))
