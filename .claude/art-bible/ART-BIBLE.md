# ART BIBLE — Influencer Tycoon (v0.2)

> Single source of truth for all visual output. Every asset is checked against this file before delivery. If an instruction elsewhere conflicts with this file, this file wins.
> v0.2 — room style from v0 approved as baseline; character recipe rewritten after v0 rejection.

## 1. Reference baseline

- **R0 — the approved room** (`refs/v0_room_approved.png` — save the current home-screen screenshot here): muted pastel diorama, soft big shapes, warm beige/gray walls. This is the environment style. KEEP.
- ⬜ TODO (optional but recommended): 2–3 character reference screenshots from games whose characters feel alive (e.g. chibi/casual mobile style) into `refs/`, listed here.

**Golden rule:** environment matches R0. Character follows section 3 exactly — it deliberately does NOT match the room's muted stiffness.

## 2. Palette

- Room: keep v0's palette (extract the exact hexes from R0 into this table when convenient). Muted pastels, warm beige base, one global soft shadow tint — never pure black.
- Character: same family but **noticeably more saturated** — the character owns the most saturated colors on screen (see 3, contrast rule).
- Shading: flat, max 2 tones per surface. No gradients, no glossy specular.

| Role | Hex | Notes |
|---|---|---|
| Room base / accents | ⬜ from R0 | approved as-is |
| Character skin | ⬜ warm tone | not gray-beige |
| Outfit main | ⬜ | e.g. hoodie |
| Outfit accent | ⬜ punchy | the "pop" color; also used for likes/hearts UI |
| Hair | ⬜ | |
| Shadow tint | ⬜ | one global, never #000 |

## 3. Character recipe (FILLED from v0 review)

**Proportions & construction**
- **2.5–3 heads tall.** Head is 35–40% of total silhouette height. Big head = cute = attachment.
- **Every edge beveled/rounded.** Bevel modifier (2–3 segments) or light subsurf on ALL character meshes. Zero raw cube edges anywhere on the character — if an edge looks sharp at 128px, round it more.
- Body: soft rounded torso (capsule-ish), NOT a box.
- Limbs: short, chunky, tapered capsules. Arms end in **mitten sphere hands**; legs end in **rounded oversized shoes** (oversized shoes read as charming).
- Neck: none or minimal — head sits nearly on shoulders.

**Face (mandatory — this is where "alive" lives)**
- Two large oval/dot eyes, dark, placed LOW on the face (below vertical center) and wide apart.
- Simple eyebrows (two small bars) — they carry emotion in poses.
- Small mouth: subtle smile by default; open happy mouth for the celebrate pose.
- Two blush spots under the eyes.
- No nose (tiny bump at most), no ears.

**Identity**
- Hair is THE identity feature: one chunky sculpted shape with personality (swoosh, bun, curls) — never a flat cap. Rounded, exaggerated.
- Outfit: modern creator look — oversized hoodie or tee with ONE accent detail (headphones around neck, rolled sleeves, phone in hand).

**Pose & attitude (never symmetric, never static)**
- Default idle: weight on one leg, slight head tilt (5–10°), one arm doing something (holding phone, resting on hip).
- Every pose must answer "what is this character feeling?" — if the answer is "nothing," redo the pose.
- Silhouette test: pose readable from a solid-black silhouette at 128px.

**Color & contrast vs room**
- Character is the MOST saturated element on screen.
- Grayscale test: desaturate the screenshot — if the character doesn't clearly separate from the wall behind it, contrast fails.

## 4. Environment & props

- Approved as-is from v0 (R0). Rounded shapes, low detail density, background quieter than character.
- One change: **no blurry shadow blobs on walls** behind the character — one soft contact shadow under feet only.

## 5. Never-list (auto-reject)

- ❌ Un-beveled primitives on characters — raw cube torso/limbs ("geometric schema" look, v0 failure)
- ❌ Faceless or near-faceless characters — eyes/brows/mouth mandatory (v0 failure)
- ❌ Realistic/lanky proportions: small head, long legs (v0 failure)
- ❌ Symmetric stiff standing pose (v0 failure)
- ❌ Character at same saturation as the background (v0 failure)
- ❌ Blurry soft-shadow blobs on walls (v0 failure)
- ❌ Gradients, glossy specular, render noise; pure #000 anywhere
- ❌ Any asset that reads as "default Blender render" (gray studio lighting)

## 6. Delivery critique loop (mandatory for blender-artist)

For every asset, before delivery:
1. Render → **view the image** with your own vision. Never deliver unseen.
2. Score against sections 2–5 as a written checklist, one pass/fail line per item.
3. Any fail → revise and re-render. Minimum 3 iterations before first delivery unless all items pass earlier.
4. Characters: deliver **3 variants** (different hair/outfit-accent/pose within this bible) so the human picks.
5. Report includes: filled checklist, full-size render, 128px thumbnail, black-silhouette version, and a composite over the approved room background for the contrast test.

## 7. Sign-off

- v0.2 approved by human: ⬜ date ______
- Style changes after sign-off require human approval + version bump.