#!/usr/bin/env python3
"""spr_room_floor_ext.png — deterministic 258x176 floor extension per SPEC-ui-layout-v2 §8.3.

Continues spr_room_bg.png below its last row (src row 558). Extension row 0 == src row 559.
Palette: strict subset of colours present in spr_room_bg rows 495..558 (6 of the 7 used).
Plank rhythm learned from the source:
  - horizontal seam = 2 rows (mortar row 'm' with sparse 's' runs, then dark row 'D' with
    sparse 'd' runs), followed by one full-width highlight row 'h', then body rows of base
    with sparse 's' grain speckles.
  - source seam-pair start rows: 371,390,410,431,451,472,494,515,537 (gaps 19..22, growing
    toward the viewer). Extension continues the perspective growth: gaps 26,26,27,28,29,30.
  - vertical butt joints: 1px 'D' column spanning a band's body, 1px 'h' column at x+1
    (lit edge), 'D' continuing through the next mortar row (as src x=125 does through 494).
    Source joint x history: 41,176,-,95,251,-,125,-,-,- ; extension staggers: 203,-,61,150,25,-.
  - the partial highlight sheen motifs bleeding off src rows 555-558 (window light on the
    floor) are closed off in extension rows 0..3.
  - depth: ordered-dither (Bayer 4x4) ramp of base -> 's' (one palette step darker) over the
    last ~52 rows.
Every row is guaranteed distinct from its neighbours (>=1 grain px per body row, checked).
"""
import random
from PIL import Image

SRC = "/Users/alperen/Documents/Katafalk/Influence/Assets/_Game/Art/Pixel/Room/spr_room_bg.png"
OUT = "/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/ui-layout-v2/kit/spr_room_floor_ext.png"

W, H = 258, 176
Y0 = 559  # src-row index of extension row 0

BASE = (162, 114, 77, 255)   # plank base
S    = (154, 111, 78, 255)   # grain speckle / half-step dark
M    = (151, 106, 72, 255)   # mortar (seam row A)
D    = (140,  98, 67, 255)   # dark seam / joints (seam row B)
Dd   = (135,  94, 64, 255)   # darkest accent inside seam row B
HL   = (168, 119, 81, 255)   # highlight (row under seam, sheen, joint lit edge)

rng = random.Random(8301)  # fixed seed -> fully deterministic

# ---- band layout in src-row coordinates -------------------------------------
# last src seam pair starts at 537; continue with growing gaps
seam_starts = []
y, gaps = 537, [26, 26, 27, 28, 29, 30]
for g in gaps:
    y += g
    seam_starts.append(y)          # 563, 589, 616, 644, 673, 703
seam_rows_A = set(seam_starts)
seam_rows_B = {s + 1 for s in seam_starts}
hl_rows     = {s + 2 for s in seam_starts}

# vertical joints: (band body start srcy, band body end srcy inclusive, x) -----
joints = []
for i, s in enumerate(seam_starts):
    body_a = s + 3
    body_b = (seam_starts[i + 1] - 1) if i + 1 < len(seam_starts) else Y0 + H - 1
    jx = [203, None, 61, 150, 25, None][i]
    if jx is not None:
        joints.append((body_a, body_b, jx))

def joint_at(srcy):
    for a, b, jx in joints:
        if a <= srcy <= b:
            return jx
        if srcy == b + 1:          # joint 'D' continues through next mortar row
            return jx
    return None

# ---- sheen motif closure (extension rows 0..3, src 559..562) ----------------
# diamond centred x30-37 (src 555-558 widths 2,4,6,8 -> hold 8, then 6,4,2)
# corner glow x4-14 (src 558 solid 4..14 -> taper 5..13, 6..11, 8..10)
# twinkle ~x156-163 -> two fading px then out
SHEEN = {
    559: list(range(30, 38)) + list(range(4, 15)) + [158, 163],
    560: list(range(31, 37)) + list(range(5, 14)) + [162],
    561: list(range(32, 36)) + list(range(6, 12)),
    562: list(range(33, 35)) + list(range(8, 11)),
}

# ---- ordered-dither darkening ramp ------------------------------------------
BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
RAMP_START, RAMP_END, RAMP_MAX = 682, Y0 + H - 1, 0.60

def dark_p(srcy):
    if srcy < RAMP_START:
        return 0.0
    return RAMP_MAX * (srcy - RAMP_START) / (RAMP_END - RAMP_START)

# ---- row builders -----------------------------------------------------------
def sparse_runs(base, accent, n_runs_choices, run_len):
    row = [base] * W
    for _ in range(rng.choice(n_runs_choices)):
        ln = rng.randint(*run_len)
        x0 = rng.randint(0, W - ln)
        for x in range(x0, x0 + ln):
            row[x] = accent
    return row

def body_row(srcy):
    row = [BASE] * W
    # grain: mostly 1-2 small dashes, occasional busy scatter (matches src distribution)
    r = rng.random()
    if r < 0.06:                                # busy scatter row (src 498/502-like)
        for _ in range(rng.randint(4, 8)):
            ln = rng.randint(1, 4)
            x0 = rng.randint(0, W - ln)
            for x in range(x0, x0 + ln):
                row[x] = S
    else:
        for _ in range(rng.randint(1, 2)):      # >=1 px guarantees row uniqueness
            ln = rng.randint(1, 3)
            x0 = rng.randint(0, W - ln)
            for x in range(x0, x0 + ln):
                row[x] = S
    # depth ramp
    p = dark_p(srcy)
    if p > 0:
        for x in range(W):
            if row[x] == BASE and (BAYER4[srcy % 4][x % 4] + 0.5) / 16.0 < p:
                row[x] = S
    # sheen closure
    for x in SHEEN.get(srcy, ()):
        row[x] = HL
    # vertical joint
    jx = joint_at(srcy)
    if jx is not None:
        row[jx] = D
        body_a = next(a for a, b, j in joints if j == jx)
        if srcy > body_a and any(a <= srcy <= b for a, b, j in joints if j == jx):
            row[jx + 1] = HL                    # lit edge, skipped on first body row
    return row

def seam_row(srcy):
    if srcy in seam_rows_A:                     # mortar row: m + sparse s runs
        row = sparse_runs(M, S, [2, 3, 4], (1, 8))
    else:                                       # dark row: D + sparse d runs
        row = sparse_runs(D, Dd, [3, 4, 5], (2, 9))
    jx = joint_at(srcy)
    if jx is not None and srcy in seam_rows_A:
        row[jx] = D
    return row

# ---- assemble ---------------------------------------------------------------
img = Image.new("RGBA", (W, H))
px = img.load()
rows = []
for ey in range(H):
    srcy = Y0 + ey
    if srcy in seam_rows_A or srcy in seam_rows_B:
        row = seam_row(srcy)
    elif srcy in hl_rows:
        row = [HL] * W
    else:
        row = body_row(srcy)
    rows.append(row)

# uniqueness guard: no two identical adjacent rows (re-roll grain if collision)
for i in range(1, H):
    while rows[i] == rows[i - 1]:
        x0 = rng.randint(0, W - 1)
        if rows[i][x0] == BASE:
            rows[i][x0] = S

for ey in range(H):
    for x in range(W):
        px[x, ey] = rows[ey][x]

img.save(OUT)
print("saved", OUT)
