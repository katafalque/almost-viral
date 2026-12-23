# Room v2 — Phase 1 R3, Stage 1: Two From-Zero Room Concepts

Human directive: redo from zero, surprise with 2 distinct concepts as rough empty shells; winner gets the
full prop pass in stage 2. Nothing here recomposes v1 (`spr_room_bg`: sage wall, brown plank floor,
brown 4-pane window, rust curtains) or the R2 shell.

## Canvas contract (both concepts)

- Native resolution: **258×560** px (same pixel grid family as the live room's 258×559).
- Device render: single 5× nearest-neighbor upscale → 1290×2800, bottom-cropped 4 rows → **1290×2796**
  (portrait full-bleed device frame). No mixed-density scaling anywhere: one NN downscale from the raw
  generation to native, one NN upscale to device.
- Unit: **1 U = 191 native px** = standing character content height (`spr_char_idle_01.png` alpha bbox,
  per R2 `scale_contract.md`). Canvas ≈ 2.93 U tall.
- Front-bottom floor strip: bottom ~85–90 px (~0.45 U) is plain floor on both shells — reserved for the
  in-game nav / [+] UI.
- Shells are concept references: EMPTY of furniture; the light wall decor shown is the concept pitch for
  the redesigned decor system and will be regenerated as separate transparent props in stage 2
  (production shell will be foundation-only, per the forge layer-separation contract).

---

## Concept 1 — "Golden Hour Atelier" (`concept1_shell.png`)

**Pitch:** an airy morning studio — tall arched window, sheer tie-back curtain, warm peach-blush plaster,
ivory picture rail, honey herringbone parquet. The room feels like soft daylight and fresh starts.

**What's new vs v1:** every element — arched window (vs brown 4-pane), sheer white curtain (vs rust
drapes), peach plaster + picture rail + ivory baseboard (vs flat sage), herringbone parquet (vs plain
brown planks), rail-hung decor system (vs floating frames).

**Palette (sampled from shell, muted warm family — approved warm-beige direction shifted peach):**
- Wall fill `#F3D7BC`, wall shade `#F0DEC6`; rail/baseboard ivory `#EFDCC3`
- Floor `#E0B37E` / mid `#DCAF79` / shade `#CD9E69`; window frame cream `#EBD9BD`
- Sky `#CFEBF9`; curtain `#EBF3F7`; garland scallops blush/sage/cream (`#F0B9C0`-family, `#EFDFC7`)
- Justification: low-saturation pastels one step under the character (copper hair, denim, mustard shoes
  own the screen saturation). Grayscale composite QC: silhouette separates via hair/jeans/outline;
  NOTE — wall value sits close to the sweater cream (same relationship as the live game's sage wall);
  stage 2 can deepen the wall shade one step if the human wants more sweater pop.

**Architecture (native px / U above the wall-floor seam):**
- Wall-floor seam at y=365; floor band 195 px = **1.02 U** (ivory baseboard 14 px, floor proper 0.95 U)
- Picture rail at y≈78–88 → **1.48 U** above the seam (well over character head height of 1.0 U)
- Arched window 137×207 px = **0.72×1.08 U**; sill bottom 64 px = **0.34 U** above the seam
  (tall French-style window; front-standing gear will overlap it like today's ring light — see open Qs)

**Redesigned wall-decor concept:** a picture-rail system — everything hangs FROM the rail: continuous
scalloped paper garland along the rail (replaces the fairy-light string), small frames on visible ribbons
with bows. Stage 2: milestone plaques become ribbon-hung mini-frames added along the rail; posters become
rail-hung canvas prints. Decor grows outward from the window symmetrically as the player progresses.

**Furniture direction (stage 2, described only):** light Scandinavian/rattan set — cane-frame daybed with
peach + sage bedding; pale birch trestle desk; rattan chair with blush cushion; leaning ladder shelf
(replaces wall-bracket shelf); round jute rug; olive tree pot. Gear tiers in ivory/brass finishes.

---

## Concept 2 — "Attic Nook at Dusk" (`concept2_shell.png`)

**Pitch:** a snug attic hideout — gable wall in dusty lavender under cream ceiling slopes with exposed
honey beams, a round porthole window holding a peach-to-periwinkle dusk sky, star lights dangling from a
beam. The room feels like the cozy end of a creator's day.

**What's new vs v1:** attic architecture with sloped ceiling planes + beams (v1 had no ceiling at all),
round porthole window, dusty-lavender wall, plum baseboard, pale gray-washed planks, beam-based decor.

**Palette (sampled, cool-dusty family kept gray-muted inside the cozy pastel range; warm balance from
cream slopes + honey beams):**
- Wall fill `#BBABB9` / shade `#B19DAB`; slope cream `#E1CAAF`; beams `#C59362` / `#C1905B`
- Baseboard plum `#8C707E`; floor `#B7A08C` / shade `#A28B79`
- Dusk sky apricot `#FBB890` → periwinkle `#6F7FB8`; star glow `#FAE1B8`; bunting `#F0B2A5`/`#E7D3B9`/mustard
- Justification: lavender is a new hue but desaturated to wall-neutral levels; character (copper, denim,
  mustard, cream sweater) is clearly the most saturated element — strongest grayscale separation of the
  two concepts.

**Architecture (native px / U above the wall-floor seam):**
- Wall-floor seam at y=378; floor band 182 px = **0.95 U** (plum baseboard 11 px, floor proper 0.90 U)
- Ceiling slopes: apex at top-center (y=0), slope undersides meet the side edges at y≈130 → clear wall
  height at the screen edges ≈ 248 px = **1.30 U** (side furniture under the slopes still clears 1.0 U char)
- Porthole window outer Ø ≈ 105 px = **0.55 U**, deep cream sill; sill bottom y≈262 → **0.61 U** above
  the seam (window sits at/above head height — clean furniture wall below it)
- Bunting sag bottoms out at y≈117, fully above the window (y≈143)

**Redesigned wall-decor concept:** beam-based decor — pennant bunting strung beam-to-beam (replaces
fairy-light string), star-light strings dangling from the beams, washi-taped polaroid cloud on the wall.
Stage 2: milestone plaques become polaroids/pennants added to the cluster; posters become taped prints;
decor density grows by extending the polaroid cloud and adding star strings.

**Furniture direction (stage 2, described only):** snug loft set — low walnut platform bed with cream +
mustard quilt tucked under the right slope; compact walnut desk + brass task lamp under the left slope;
crate-stack shelf; oval braided rug in plum/taupe; floor cushion. Gear tiers matte-black/walnut with warm
LEDs — the glowing ring light reads beautifully against the dusk palette.

---

## Provenance (forge workflow — hard gate)

Both SKILL.md files read before any generation: `~/.claude/skills/generate2dsprite/SKILL.md` and
`~/.claude/skills/generate2dmap/SKILL.md`.

**Route chosen:** `generate2dmap`, `map_mode: baked_scene_mode` (`visual_model: baked_raster`,
`art_style: retro_pixel` / project-native, `visual_asset_source: image_gen`). Rationale: this stage is an
explicitly reference-only concept pass (human asked for rough shells, pick-one) — baked_scene_mode is the
skill's designated mode for flat concept/visual scenes, and the skill permits stopping at concept imagery
when the user explicitly requests reference-only output. Stage 2 (winner) moves to the layered
scene/prop pipeline with a foundation-only shell + `generate2dsprite` prop passes, as adopted in R2.
No magenta chroma-key: shells are opaque full-bleed backgrounds (alpha contract N/A by design —
`spr_room_bg` is likewise opaque; verified `srgb`, opaque=true). `video2dsprite` not used.

Image generation executed through the authorized Codex CLI route (built-in image_gen inside
`codex exec`), style master `.claude/art-bible/refs/pixel_style_master.png` attached as the
pixel-density/style reference on every generation per pixel addendum §0. All generations serial.

| asset | forge skill / mode | generator | processors (deterministic) | raw + prompt (kept) |
|---|---|---|---|---|
| `concept1_shell.png` | generate2dmap / baked_scene_mode | Codex CLI image_gen (1024×1536) | `magick` center-crop 708×1536 → NN point-resize 258×560 | `work-r3/concept1_r3a_raw.png`, `work-r3/concept1_r3.prompt.txt` |
| `concept1_shell_5x.png` | derived from above | — | `magick` NN point-resize 500% → crop 1290×2796 | same |
| `concept2_shell.png` | generate2dmap / baked_scene_mode | Codex CLI image_gen (1024×1536) | `magick` center-crop 708×1536 → NN point-resize 258×560 | `work-r3/concept2_r4a_raw.png`, `work-r3/concept2_r4.prompt.txt` |
| `concept2_shell_5x.png` | derived from above | — | `magick` NN point-resize 500% → crop 1290×2796 | same |

Final prompts also copied beside deliverables as `concept1_shell.prompt.txt` / `concept2_shell.prompt.txt`.

**Generation / QC counts:** 7 image generations total — Concept 1: 3 rounds (r1a orange wall + decor
outside crop band → r2a right frame edge-clipped → r3a PASS); Concept 2: 4 rounds (r1a bunting over sill,
polaroids clipped → r2a star light edge-clipped → r3a star string still at edge → r4a PASS). Every
candidate viewed at native-res 5× device frame and checklisted against ART-BIBLE v0.2 §5 + pixel addendum
§4/§7 (frontal, empty, sparse bottom strip, one density, muted-vs-character palette, no text/UI/people).
QC evidence in `work-r3/`: all raws, all intermediate natives/5x renders, `qc_composite_3x.png` +
`qc_composite_gray_3x.png` (character composited 1:1 native px into both shells, color + grayscale
contrast check — character never scaled, never regenerated).

## Open questions for the human pick

1. Which concept wins — or cross-pollinate (e.g. Concept 1 architecture with Concept 2's dusk window)?
2. Concept 2 bakes permanent twilight into the window. Happy with always-dusk, or want a daytime-sky
   variant of the porthole before stage 2?
3. Concept 1's wall value sits close to the character's cream sweater in grayscale (hair/jeans carry the
   separation, same as the live sage room). If C1 wins: deepen the wall one shade in stage 2, or keep?
4. Concept 1's tall window has a low sill (0.34 U) — floor-standing gear placed in front will overlap it
   (like today's ring light over the window). Acceptable, or raise the sill in stage-2 polish?
