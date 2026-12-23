# ROSTER IDENTITY BRIEFS — the six characters

**Stage 2, item 1 of `PLAN-platforms-roster-store.md`, drafted early per the plan's instruction
to approve the briefs together with the Stage 1 gate.** Orchestrator, 2026-08-26.

## ✅ SIGNED OFF — human rulings, 2026-08-26. These briefs are now the sprite-artist's contract.

| Finding | Ruling |
|---|---|
| **The six briefs** | **APPROVED as drafted.** No per-character revisions requested. |
| **F1** — pose count | **AMENDED to the real seven poses / 21 sprites per character (105 total).** Batching stays per-character. `PLAN-platforms-roster-store.md` Stage 3 has been rewritten to match; `SPEC-character-roster.md` §5.3 already carried the corrected figure. |
| **F2** — cast composition | **Mixed roster APPROVED as drafted** — four women, two men, real skin-tone and body-language range. |
| **F3** — names | **Characters are named. Working names approved as FINAL: Wren · Nadia · Theo · Rafa · Juno · Kit.** The player's username stays the player's handle — the two are separate things and both ship. |
| **F4** — Juno's creating pose | **Option (a): seated, aligned to the shipped desk anchor.** Reuse the existing `Sitting` pose's anchor solution rather than inventing one. |
| **F5** — tone guardrail | Acknowledged; stands as written. |
| **F6** — `Selfie` → `Creating` | **APPROVED for Stage 4.** Added as step 10b of `SPEC-character-roster.md` §10, with the reasoning that it is presentation-only and must be one atomic rename. |

**Naming note for the artist:** the canonical girl is now formally **Wren**. That name has never
appeared in shipped content, so it is a new claim rather than a retcon — but from this point it is
her name and should be used consistently in briefs, filenames-in-prose, and any future flavor copy.

*Briefs follow, unchanged from the version that was approved.*

These briefs are the sprite-artist's contract for Stage 2 (masters) and Stage 3 (animation sets).
They are identity documents, not prompts — the artist writes the prompts, inside the art bible.

---

## 0. What every character inherits (non-negotiable)

From `.claude/art-bible/ART-BIBLE-pixel-addendum-v0.3.md`, which is style authority and wins over
anything written here:

- **~4.5 heads tall.** Not chibi, not realistic. Modern stylized with real fashion presence.
- **One pixel density across the entire game.** Standing character ~192px tall. Generate at 1024,
  nearest-neighbor down. A new character with visibly different pixel size is an auto-reject.
- **Expressive face mandatory** — visible eyes with highlights, brows, lips. A frame that reads
  "nothing" gets redone.
- **~16–32 colors**, 2–3 tone hue-shifted ramps, no muddy near-duplicate ramps. Character owns the
  most saturated colors on screen; the room stays a step more muted.
- **Hard sprite edges against transparency.** Zero semi-transparent halo pixels. Alpha verified
  per file. **Fringe audit scans opaque pixel COLOUR against the declared palette, not alpha** —
  the standing rule born from the 718-pixel defect that once passed an alpha-only check.
- **Contact shadow baked in** (low-contrast ellipse, never pure black). No wall shadows.
  Character frames contain the character only — no furniture, no effects.
- **Forge provenance is mandatory.** Standing human ruling: any asset produced outside the forge
  workflow is rejected regardless of quality. Raw magenta sheets kept as evidence.

**The canonical character is the style anchor.** `refs/pixel_char_master.png` — copper messy bun,
round gold-rim glasses, cream cable-knit sweater, cuffed light-wash mom jeans, mustard sneakers,
cream tote with a mustard stripe. Every new master is chained against her for density, line
weight, face construction and shading logic. The five newcomers must look like they were drawn by
the same hand on the same afternoon. **Variety lives in silhouette and palette accent, never in
rendering style.**

## 1. The distinctness contract

The select screen shows six cards at once. It must read as six people at a glance, and it must
survive the squint test in Stage 6 acceptance. So distinctness is specified up front and each
character is held to their row:

| # | Character | Platform | Hair mass | Garment volume | Overall silhouette | Palette accent |
|---|---|---|---|---|---|---|
| 1 | **Wren** (canonical) | photo | High round bun | Oversized knit, relaxed | **Round & cozy** — soft dome on a soft column | Mustard + copper |
| 2 | **Nadia** | photo | Blunt chin-length bob | Structured blazer, wide-leg | **Rectangular & sharp** — hard shoulders, straight lines | Oxblood |
| 3 | **Theo** | video | Short high-top curls | Fitted shirt, cargo trousers | **Narrow & tall** — the leanest column on the screen | Forest green |
| 4 | **Rafa** | video | Beanie, hair hidden | Puffer jacket, boots | **Bulky & wide** — the widest mass on the screen | Cobalt |
| 5 | **Juno** | live | Hood up over headset | Hoodie, loose joggers | **Hooded wedge** — the only unbroken head-to-shoulder shape | Violet |
| 6 | **Kit** | live | Twin high buns | Cropped zip track top, wide shorts | **Athletic & split** — two clear masses, most negative space | Teal |

Six distinct hues, no two adjacent on the wheel. Six distinct shapes: dome, rectangle, narrow
column, wide block, wedge, split. **Acceptance test: render all six as flat black silhouettes at
25% and confirm you can name each one.** If two are confusable, the newer one changes, not the
canonical.

*Names are working names — see flag F3.*

---

## 2. `char_wren` — the canonical girl · photo platform · FREE

**She already exists and she does not change.** Her 21 shipped sprites stay exactly as they are;
every existing save migrates onto her. She is included here only so the artist has all six in one
document and can chain the newcomers against her.

- **Personality.** Earnest, a little anxious, tries hard and shows it. She is the one who reshoots
  the same photo eleven times and posts the second one. Warm without being sunny — the player's
  default self, and the reason the game feels kind.
- **Look.** Copper messy bun, round gold-rim glasses, cream cable-knit, cuffed mom jeans, mustard
  sneakers, striped tote.
- **Signature accessory.** The tote — the "I left the house to take one photo" object.
- **Creating pose.** Selfie, held phone, weight on one hip. Already shipped.

---

## 3. `char_nadia` — photo platform · PAID

- **Personality.** Composed, exacting, faintly amused by everyone else's chaos. She treats the
  grid like a portfolio and has opinions about kerning. Not cold — *edited*. Where Wren posts the
  second take, Nadia posts the forty-first and tells you it was the first.
- **Look direction.** Blunt jet-black chin-length bob with a hard fringe — the hardest silhouette
  edge in the roster, deliberately opposite to Wren's soft dome. Oversized structured blazer in
  warm bone with strong square shoulders, worn over a fitted oxblood knit. Wide-leg trousers in a
  deeper bone. Chunky black loafers. One gold ear cuff.
- **Palette accent.** Oxblood — the knit, the lip, the phone case. It should be the only truly
  saturated note on her, which is what makes her read expensive.
- **Signature accessory.** A slim collapsible **tripod** carried like an umbrella. Ties her to the
  photo platform and, crucially, distinguishes her from Wren *within the same platform* — Wren
  shoots handheld and hopeful, Nadia sets up.
- **Silhouette contract.** Rectangular. Shoulders wider than hips, hair a flat plane, trousers a
  straight fall. No curves in the outline above the ankle.
- **Creating pose (Stage 3).** Framing a shot with the tripod set — one hand steadying it, head
  tilted to the screen, body angled away. Composed, not performing.
- **Risk.** The bone-on-bone outfit is the closest thing in the roster to the room's own palette;
  the grayscale contrast check against the room background is mandatory for her master, not
  optional. If she disappears into the wall, the blazer darkens.

## 4. `char_theo` — video platform · FREE

- **Personality.** Methodical, generous, slightly too long-winded. He is the "let me explain why
  that works" creator — the tutorial guy who genuinely wants you to understand. Calm energy, the
  quiet confidence of someone who has read the manual. He is the roster's counterweight to every
  character who is performing.
- **Look direction.** Short high-top curls, tight and sculpted, dark brown with a warm highlight
  ramp. Deep brown skin — **the roster needs real skin-tone range and this is where it starts**
  (see flag F2). Fitted olive button-up worn open over a plain forest tee. Utility trousers with
  visible pocket structure. Low brown boots. Wire-frame watch.
- **Palette accent.** Forest green, deepening to near-black in shadow with a warm hue shift.
- **Signature accessory.** A **mirrorless camera on a neck strap**, always on, even when he isn't
  shooting. The strap is the identity line — it crosses his chest in every frame and gives him a
  diagonal nothing else in the roster has.
- **Silhouette contract.** The narrowest column on the select screen. Nothing oversized, nothing
  bulky, no volume above the shoulders. He is defined by *restraint* in a roster of loud shapes.
- **Creating pose (Stage 3).** Camera raised to eye level, elbows tucked, talking to the lens
  mid-explanation — one hand caught gesturing. Not a selfie. He is filming *something*, and the
  lens points away from him.
- **Risk.** Restraint is hard at 192px. If his silhouette reads as "generic person" rather than
  "him", the camera strap and the curl mass carry it — those two elements must be exaggerated
  before anything else is.

## 5. `char_rafa` — video platform · PAID

- **Personality.** Loud, impulsive, funny, permanently outdoors. The vlog-the-whole-day creator
  whose best content is an accident and who knows it. Cheerfully mediocre at planning. Where Theo
  explains, Rafa *shows up somewhere* and the camera keeps rolling.
- **Look direction.** Charcoal beanie pulled low with hair entirely hidden — the only character
  whose head shape is a garment. Oversized cobalt puffer jacket, quilted in wide horizontal
  channels (excellent pixel texture at this density). Loose cargo shorts over thermal leggings.
  Heavy tan hiking boots, scuffed. Fingerless gloves.
- **Palette accent.** Cobalt — the puffer is the largest single block of saturated color in the
  entire roster, and that's the point. He is the character you spot first.
- **Signature accessory.** A **compact action camera clipped to his chest strap**, plus the strap
  itself. Small object, big read: it says "the footage is happening right now."
- **Silhouette contract.** The widest mass. Puffer volume roughly 1.4× the shoulder width of any
  other character. Beanie flattens the head. He should look like a comma — wide top, narrow legs.
- **Creating pose (Stage 3).** Arm fully extended holding the camera back at himself while walking
  forward, mouth open mid-sentence, other arm swinging. **The only creating pose with implied
  motion** — it should look like a frame pulled from a walk cycle, because that's what vlogging is.
- **Risk.** The puffer's channel quilting is the single most likely place for the palette to go
  muddy — it wants a 3-tone ramp and will try to become five. Hold it to three.

## 6. `char_juno` — livestream platform · FREE

- **Personality.** Nocturnal, dry, extremely online. Talks to chat like they're in the room because
  functionally they are. Deadpan delivery hiding real warmth — she'll roast a viewer and then
  remember their birthday. The roster's night creature; every other character works in daylight.
- **Look direction.** Hood up, worn over a chunky **over-ear headset** so the hood breaks around
  the cans — that interruption is her silhouette signature. Ash-blonde hair escaping at the jaw in
  two thin strands, the only softness on her. Heather-grey oversized hoodie with a violet drawcord
  and cuff. Loose black joggers. Slides over thick socks — she has not left the room today.
- **Palette accent.** Violet, used as *emitted* light: the headset ring, the drawcord, and a cool
  violet rim on her shadow side, as if a monitor is on just off-frame. **This rim light is unique
  to her in the roster** and is the strongest single identity move available at this pixel density.
- **Signature accessory.** The headset. Non-removable, present in every frame including sleeping
  (around the neck).
- **Silhouette contract.** A wedge — hood peak down to wide shoulders to narrow legs. The only
  character with no visible neck break. Head and torso read as one continuous mass.
- **Creating pose (Stage 3).** **Seated at the desk**, leaning into a desk mic, one hand on the
  mouse, half-turned to camera, mid-laugh. This is the pose that proves the livestream archetype
  visually — she is stationary and *talking*, where the video creators move and the photo creators
  pose. See flag F4 — a seated creating pose interacts with the room's desk prop.
- **Risk.** Violet rim light is a shading move, not a color swap, and it must not tip into a
  gradient (art bible §7 auto-reject). It is 1–2 pixels of a single cool violet on the shadow edge,
  no more.

## 7. `char_kit` — livestream platform · PAID

- **Personality.** Restless, sunny, chaotic-good. The just-chatting / IRL streamer who is doing
  four things at once and narrating all of them. Where Juno is nocturnal and still, Kit is midday
  and never sits down. Genuinely likes people, which is the whole product.
- **Look direction.** Two high twin buns with short escaped strands, warm black hair with a teal
  underlayer that shows when the buns catch light. Golden-brown skin. Cropped zip-up track top in
  cream with teal side stripes, worn half-zipped over a plain tee. Wide mid-thigh shorts, high
  socks, oversized cream-and-teal sneakers.
- **Palette accent.** Teal — the underlayer, the stripes, the sneaker flash. Cool where Wren is
  warm, so the two most "cheerful" characters can't be confused.
- **Signature accessory.** A **handheld gimbal with a phone mounted**, held out and slightly up.
  The gimbal's arm gives her an asymmetric extension no one else has.
- **Silhouette contract.** Split into two clear masses — the buns read as a separate shape above a
  gap of neck, and the cropped top separates torso from legs. **The most negative space in the
  roster**, which is what makes her read as fast and light.
- **Creating pose (Stage 3).** Mid-stride, gimbal held out ahead and angled back at her face,
  free hand gesturing at something off-frame, talking. Kit and Rafa are the two moving creators —
  they must be distinguished by mass and by *where the lens points* (Rafa's is close and at
  himself; Kit's is out ahead and sweeping).
- **Risk.** Cropped top: keep it modest and keep the tone squarely in "athletic sportswear",
  consistent with the rest of the roster's fashion register. If it reads as fanservice it is
  wrong for this game — flag F5.

---

## 8. Findings the human should read before signing off

### F1 — VERIFIED SCOPE FINDING: each character needs 21 sprites, not ~15

The plan's Stage 3 lists five poses per character: *idle, walk, creating, thinking, sleeping.*
**The shipped `AmbientState` enum has seven** (`Assets/_Game/Scripts/Presentation/Character/AmbientState.cs`):
`Idle, Walk, Selfie, Thinking, Sleeping, Sitting, Celebrate`. Sitting and Celebrate are reachable
via `ForceState` — Celebrate is wired to the milestone system (`SPEC-milestones.md` §7.3).

The canonical girl's real, shipped set is **21 files**: idle ×4, walk ×4, thinking ×3, sleeping ×3,
selfie ×3, celebrate ×3, sitting ×1.

**A character shipped with only the plan's five poses would break milestone celebrations and the
sitting state for anyone playing that character.** So:

- **True Stage 3 quota: 5 new characters × 21 = 105 sprites** (not the plan's implied ~75–100).
- Per-character batch is ~21, still a clean parkable unit — the plan's batching model survives.
- Only the **creating** pose is a genuinely new design per character. Sitting and Celebrate follow
  the canonical girl's motion exactly and are cheap.

*This is a plan-vs-code discrepancy found by reading the code, and it's the same class of defect
that bit this project three times in the last plan (behaviour in prose, missing from the build
list). Recommend amending Stage 3's pose list to the real seven rather than discovering it in
Stage 4.*

### F2 — Cast composition is a player-facing choice the plan didn't specify

I've drafted a mixed roster: four women, two men, with real skin-tone and body-language range.
Reasons: the select screen's job is variety at a glance, and six variations on one demographic
fights that; a roster people can see themselves in is also straightforwardly better commerce for
characters sold with real money.

**But the game's entire existing art, room and animation identity is one specific woman**, and
"cozy girl in her room" is a coherent thing you may have deliberately built. An all-female roster
is equally defensible and costs nothing extra to produce.

**This is your call, and it's cheap to make now and expensive to make in Stage 2.** Both versions
cost identical art time — every character gets their own 21 sprites either way.

### F3 — Names are placeholders

Wren, Nadia, Theo, Rafa, Juno, Kit are working names chosen to be short, era-appropriate and
non-confusable at a glance. The canonical girl has never been named in shipped content, so "Wren"
is a new claim, not a retcon. Rename freely — names are `CharacterSO._displayName` data.

Note a separate open question for the architect's spec: **the player already enters a username at
new game.** A character having a *name* as well as the player having a *handle* needs one clear
answer — is the character named, or is the character you and the name is just yours to pick? I
lean toward named characters (they're sold as personalities, and a nameless product is hard to
market), with the username remaining the player's handle. Flagged, not decided.

### F4 — Juno's seated creating pose touches the room

Every other creating pose is standing and room-agnostic. Juno's is **seated at the desk**, which
means her frame must align with the shipped desk/PC prop anchors (`PropSlot_desk_slot`,
`PropSlot_pc_slot`, and the gear-tier props that overwrite them at `_roomPropAnchorRoomPx`).

Two options: (a) align her seated frames to the existing desk anchor, accepting that gear tier
changes may shift the desk beneath her; (b) make her creating pose standing-with-headset and lose
some archetype flavor. **I recommend (a)** — the seated streamer is the single most legible visual
statement the livestream archetype has, and the existing `Sitting` pose already solves this exact
alignment problem for the canonical girl, so there's a shipped precedent to copy. Either way the
architect's spec should name the constraint so Stage 3 doesn't discover it at delivery.

### F5 — Tone guardrail

The roster is fashion-forward, not sexualized. Kit's cropped track top is the only item anywhere
near that line and it is drafted as sportswear. Stating the rule explicitly here so the artist has
it in writing rather than inferring it: **if a design choice would read as fanservice, it's wrong
for this game.**

### F6 — `AmbientState.Selfie` will be a misnomer

The enum value `Selfie` is presentation-only (no save keys, no Core dependency), but once four of
six characters aren't taking selfies, the name actively misleads. Recommend the architect's spec
include a rename to `Creating` as a Stage 4 step — trivial now, annoying later.

## 9. Sign-off checklist

- [ ] Six identity briefs approved (or per-character revisions noted)
- [ ] **F1** — amend Stage 3's pose list to the real seven poses / 21 sprites per character?
- [ ] **F2** — mixed cast as drafted, or all-female roster?
- [ ] **F3** — character names approved / renamed; character-name vs player-username question ruled
- [ ] **F4** — Juno seated at the desk (recommended) or standing?
- [ ] **F5** — tone guardrail acknowledged
- [ ] **F6** — `Selfie` → `Creating` rename folded into the spec?
