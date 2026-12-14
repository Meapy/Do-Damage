"""Builds the White Star Monument in the Nexus's Arena court as a 3D model: a marble statue of
Shoop, the first player to reach the white star (every class quest of every class), as his Paladin,
on a stepped marble plinth trimmed in gold, his name on the die and FIRST WHITE STAR round the base
in raised gold letters, on all four sides.

    python tools/build_white_star_monument.py [--preview <png>]

Writes the model `custom/objects/whiteStarMonument.obj` and its texture
`custom/images/WhiteStarMonument128x128.png` (one 128 by 128 cell), both registered for the Rust
client by tools/gen_rs_manifest.py; the object (`White Star Monument`, CustomObjects.xml) draws
them, and tools/build_nexus_islands.py stands it in the court (`WHITE_STAR`). The Rust client
draws the white star over the figure's head and the sparkles off the plinth (`monument.rs`, whose
`PLINTH_TOP` and `FIGURE_TOP` are the heights this prints).

The statue is a knight in a tabard and pauldrons, a cape behind him, a plumed helmet, both hands on
the pommel of a gilded greatsword planted point down before him, a white star on his chest, gold trim on his armour, a T-shaped
visor in his helm. Its parts
overlap at the same heights, so the object asks the client to draw its faces back to front for the
view (`<ModelDepthSort/>`) rather than lowest first.

Units are tiles: x east, y south (the statue faces south), z up, from the middle of the object's
tile (as the Nexus garden's models: tools/nexus_garden/models.py). The letters are painted a texel
to about a screen pixel, in a 5 by 7 pixel font, as the garden's signs are."""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from nexus_garden.models import Mesh  # noqa: E402
from nexus_garden.px import dither, hash2, hexc as C, put  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
OBJ_OUT = os.path.join(ASSETS, "custom", "objects", "whiteStarMonument.obj")
TEX_OUT = os.path.join(ASSETS, "custom", "images", "WhiteStarMonument128x128.png")
NAME = "White Star Monument"
WHO = "SHOOP"

TEX = 128
TEXEL = 2.6 / 128             # tiles a texel: the base band's 128 texels across 2.6 tiles

# the plinth, bottom up: (half width, z from, z to)
STEP = (1.42, 0.0, 0.16)
BAND = (1.3, STEP[2], STEP[2] + 16 * TEXEL)
TRIM = (1.36, BAND[2], BAND[2] + 0.065)
DIE = (0.65, TRIM[2], TRIM[2] + 24 * TEXEL)
CORNICE = (0.8, DIE[2], DIE[2] + 0.1)
FOOT = CORNICE[2]
SCALE = 1.85                  # the statue's own measures below are a man's, made larger than life

# texture regions (u0, v0, u1, v1)
R_MARBLE = (0, 0, 32, 32)
R_MARBLE_TOP = (32, 0, 64, 32)
R_GOLD = (64, 0, 96, 8)
R_GOLD_FLAT = (64, 8, 96, 16)
R_BAND = (0, 32, 128, 48)
R_NAME = (0, 48, 64, 72)
R_CAPE = (64, 48, 96, 80)
R_FOLDS = (0, 80, 32, 112)    # the tabard's skirt
R_FACE = (96, 0, 128, 32)     # the helm's face: a T-shaped visor
R_EMBLEM = (32, 80, 64, 112)  # the white star on his chest

MARBLE = [C("#6e7488"), C("#8e93a6"), C("#b2b6c6"), C("#d2d5e0"), C("#eceef4"), C("#fafbfe")]
VEIN = C("#7c8296")
GOLD = [C("#5a3c10"), C("#8e6418"), C("#c8902a"), C("#eabd4a"), C("#ffe08a"), C("#fff4c8")]
STONE = [C("#14161f"), C("#1c1f2c"), C("#262a3c")]

# a 5 by 7 capital font
FONT = {
    "A": ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
    "B": ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
    "C": ["01110", "10001", "10000", "10000", "10000", "10001", "01110"],
    "D": ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
    "E": ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
    "F": ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
    "G": ["01110", "10001", "10000", "10111", "10001", "10001", "01111"],
    "H": ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
    "I": ["11111", "00100", "00100", "00100", "00100", "00100", "11111"],
    "J": ["00111", "00010", "00010", "00010", "00010", "10010", "01100"],
    "K": ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
    "L": ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
    "M": ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
    "N": ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
    "O": ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
    "P": ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
    "Q": ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
    "R": ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
    "S": ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
    "T": ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    "U": ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
    "V": ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
    "W": ["10001", "10001", "10001", "10101", "10101", "10101", "01010"],
    "X": ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
    "Y": ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
    "Z": ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
    " ": ["000"] * 7,
}


# --- the figure's sprite -------------------------------------------------------------------------



def paint_marble(img, rect, seed, top=False):
    u0, v0, u1, v1 = rect
    for y in range(v0, v1):
        for x in range(u0, u1):
            t = 0.78 + (0.1 if top else 0.0) + 0.06 * (hash2(x, y, seed) - 0.5) - 0.1 * (y - v0) / (v1 - v0)
            c = dither(MARBLE, t, x, y)
            # veins: a few thin diagonal streaks
            if not top and (x * 3 + y * 2 + int(6 * hash2(y, 0, seed))) % 31 == 0 and hash2(x, y, seed + 9) < 0.35:
                c = VEIN
            put(img, x, y, c)


def paint_gold(img, rect):
    u0, v0, u1, v1 = rect
    for y in range(v0, v1):
        for x in range(u0, u1):
            t = 0.85 - 0.5 * (y - v0) / max(1, v1 - v0 - 1)
            c = dither(GOLD, t + 0.1 * (hash2(x, y, 5) - 0.5), x, y)
            if (x - u0) % 6 == 0 and y == v0 + 1:
                c = GOLD[5]
            put(img, x, y, c)


def letters(img, text, cx, cy):
    """`text` in raised gold letters centred on (cx, cy): each stroke's sides stepping back into
    the stone below and to the right, its top lit, its face gold."""
    glyphs = [FONT.get(ch, FONT[" "]) for ch in text.upper()]
    width = sum(len(g[0]) + 1 for g in glyphs) - 1
    x0, y0 = cx - width // 2, cy - 3
    on = set()
    x = x0
    for g in glyphs:
        for j, row in enumerate(g):
            for i, bit in enumerate(row):
                if bit == "1":
                    on.add((x + i, y0 + j))
        x += len(g[0]) + 1
    for (x, y) in on:                                   # the sides, going back into the stone
        for d in ((1, 1), (1, 0), (0, 1)):
            q = (x + d[0], y + d[1])
            if q not in on:
                put(img, q[0], q[1], GOLD[0] if d == (1, 1) else GOLD[1])
    for (x, y) in on:                                   # the face, lit from the top left
        lit = (x - 1, y) not in on or (x, y - 1) not in on
        dark = (x, y + 1) not in on and (x + 1, y) not in on
        put(img, x, y, GOLD[5] if lit and not dark else GOLD[2] if dark and not lit else GOLD[4] if lit else GOLD[3])


def panel(img, rect):
    """Polished dark stone in a gold frame, lit along its top."""
    u0, v0, u1, v1 = rect
    for y in range(v0, v1):
        for x in range(u0, u1):
            edge = x in (u0, u1 - 1) or y in (v0, v1 - 1)
            if edge:
                c = GOLD[4] if y == v0 else GOLD[1] if y == v1 - 1 or x == u1 - 1 else GOLD[3]
            else:
                c = dither(STONE, 0.55 - 0.4 * (y - v0) / (v1 - v0) + 0.1 * (hash2(x, y, 3) - 0.5), x, y)
                if y == v0 + 1:
                    c = STONE[2]
            put(img, x, y, c)


def laurel(img, x, y, flip):
    """A gold laurel sprig curving up beside the name."""
    leaves = [(0, 6), (1, 5), (0, 4), (1, 3), (0, 2), (1, 1), (2, 0)]
    for k, (dx, dy) in enumerate(leaves):
        px = x - dx if flip else x + dx
        put(img, px, y + dy, GOLD[4] if k % 2 else GOLD[3])
        put(img, px + (1 if flip else -1), y + dy, GOLD[2])




def folds(img, rect, seed, every=4):
    """Marble falling in folds: darker grooves every few texels, lit to their left."""
    paint_marble(img, rect, seed)
    u0, v0, u1, v1 = rect
    for y in range(v0, v1):
        for x in range(u0, u1):
            k = (x - u0) % every
            if k == 0:
                put(img, x, y, MARBLE[1])
            elif k == every - 1:
                put(img, x, y, MARBLE[5])


def texture():
    img = Image.new("RGBA", (TEX, TEX), (0, 0, 0, 0))
    paint_marble(img, R_MARBLE, 1)
    paint_marble(img, R_MARBLE_TOP, 2, top=True)
    paint_gold(img, R_GOLD)
    u0, v0, u1, v1 = R_GOLD_FLAT
    for y in range(v0, v1):
        for x in range(u0, u1):
            put(img, x, y, dither(GOLD, 0.62 + 0.12 * (hash2(x, y, 8) - 0.5), x, y))
    folds(img, R_FOLDS, 9)
    # the helm's face: a T-shaped visor, the eye slit across and the breath slit down
    paint_marble(img, R_FACE, 6, top=True)
    u0, v0, u1, v1 = R_FACE
    for x in range(u0 + 5, u1 - 5):
        put(img, x, v0 + 10, MARBLE[1])
        for y in (11, 12, 13):
            put(img, x, v0 + y, STONE[0])
        put(img, x, v0 + 14, MARBLE[5])
    for y in range(v0 + 14, v1 - 5):
        for x in (14, 15, 16):
            put(img, u0 + x, y, STONE[0])
        put(img, u0 + 17, y, STONE[1])
    # the chest's emblem: a white star on dark stone in a gold frame
    u0, v0, u1, v1 = R_EMBLEM
    panel(img, R_EMBLEM)
    import math
    cx, cy = (u0 + u1) / 2 - 0.5, (v0 + v1) / 2
    pts = [(cx + (13 if k % 2 == 0 else 5.2) * math.sin(k * math.pi / 5),
            cy - (13 if k % 2 == 0 else 5.2) * math.cos(k * math.pi / 5)) for k in range(10)]

    def inside(x, y):
        hit = False
        for k in range(10):
            (ax, ay), (bx, by) = pts[k], pts[(k + 1) % 10]
            if (ay > y) != (by > y) and x < ax + (y - ay) * (bx - ax) / (by - ay):
                hit = not hit
        return hit
    for y in range(v0 + 2, v1 - 2):
        for x in range(u0 + 2, u1 - 2):
            if inside(x + 0.5, y + 0.5):
                edge = not all(inside(x + 0.5 + dx, y + 0.5 + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                put(img, x, y, GOLD[3] if edge else (255, 255, 255) if y < cy + 2 else MARBLE[4])
    # the base's band: marble lips round a gold-framed dark panel and the inscription
    u0, v0, u1, v1 = R_BAND
    paint_marble(img, R_BAND, 3)
    panel(img, (u0 + 4, v0 + 2, u1 - 4, v1 - 2))
    letters(img, "FIRST WHITE STAR", (u0 + u1) // 2, (v0 + v1) // 2)
    # the die: the name panel between laurels, a small white star over it
    u0, v0, u1, v1 = R_NAME
    paint_marble(img, R_NAME, 4)
    panel(img, (u0 + 9, v0 + 6, u1 - 9, v1 - 4))
    letters(img, WHO, (u0 + u1) // 2, (v0 + v1) // 2 + 1)
    laurel(img, u0 + 3, v0 + 9, False)
    laurel(img, u1 - 4, v0 + 9, True)
    sx = (u0 + u1) // 2
    for dx, dy in ((0, 1), (-1, 2), (0, 2), (1, 2), (0, 3), (-2, 2), (2, 2)):
        put(img, sx + dx, v0 + dy, (255, 255, 255))
    return img


# --- the model -----------------------------------------------------------------------------------

def tbox(m, cx, cy, z0, z1, w0, d0, w1=None, d1=None, side=R_MARBLE, top=R_MARBLE_TOP, front=None, back=None, lid=True):
    """A box, tapered from w0 by d0 at its foot to w1 by d1 at its top, its middle on (cx, cy);
    the measures before SCALE, set on the plinth."""
    s = SCALE
    w1 = w0 if w1 is None else w1
    d1 = d0 if d1 is None else d1
    cx, cy = cx * s, cy * s
    z0, z1 = FOOT + z0 * s, FOOT + z1 * s
    b = [(cx - w0 * s / 2, cy - d0 * s / 2), (cx + w0 * s / 2, cy + d0 * s / 2)]
    t = [(cx - w1 * s / 2, cy - d1 * s / 2), (cx + w1 * s / 2, cy + d1 * s / 2)]
    mid = (cx, cy, (z0 + z1) / 2)
    front = front or side
    back = back or side
    m.quad((t[0][0], t[1][1], z1), (t[1][0], t[1][1], z1), (b[1][0], b[1][1], z0), (b[0][0], b[1][1], z0), front, mid)
    m.quad((t[1][0], t[0][1], z1), (t[0][0], t[0][1], z1), (b[0][0], b[0][1], z0), (b[1][0], b[0][1], z0), back, mid)
    m.quad((t[1][0], t[1][1], z1), (t[1][0], t[0][1], z1), (b[1][0], b[0][1], z0), (b[1][0], b[1][1], z0), side, mid)
    m.quad((t[0][0], t[0][1], z1), (t[0][0], t[1][1], z1), (b[0][0], b[1][1], z0), (b[0][0], b[0][1], z0), side, mid)
    if lid:
        m.quad((t[0][0], t[0][1], z1), (t[1][0], t[0][1], z1), (t[1][0], t[1][1], z1), (t[0][0], t[1][1], z1), top, (cx, cy, z0))


def limb(m, a, b, thick, uv=R_MARBLE):
    """A square limb from point a to point b (before SCALE, set on the plinth)."""
    s = SCALE
    at = lambda p: (p[0] * s, p[1] * s, FOOT + p[2] * s)
    m.beam(at(a), at(b), thick * s, uv)


def plinth(m):
    w, z0, z1 = STEP
    m.box(-w, -w, z0, w, w, z1, R_MARBLE, top=R_MARBLE_TOP)
    w, z0, z1 = BAND
    m.box(-w, -w, z0, w, w, z1, R_BAND, top=R_MARBLE_TOP)
    w, z0, z1 = TRIM
    m.box(-w, -w, z0, w, w, z1, R_GOLD, top=R_MARBLE_TOP)
    w, z0, z1 = DIE
    m.box(-w, -w, z0, w, w, z1, R_NAME, top=R_MARBLE_TOP)
    w, z0, z1 = CORNICE
    m.box(-w, -w, z0, w, w, z1, R_GOLD, top=R_MARBLE_TOP)


def statue(m):
    """The knight, facing south: returns the top of his plume above the plinth, in tiles."""
    # a low round base he stands on
    tbox(m, 0, 0, 0.0, 0.06, 0.78, 0.7, 0.74, 0.66)
    # boots and greaves
    for side in (-1, 1):
        x = side * 0.11
        tbox(m, x, 0.03, 0.06, 0.16, 0.15, 0.26, 0.14, 0.22)
        tbox(m, x, 0.0, 0.16, 0.58, 0.13, 0.15, 0.15, 0.16)
    # knee guards
    for side in (-1, 1):
        tbox(m, side * 0.11, 0.09, 0.3, 0.4, 0.15, 0.04, 0.13, 0.04, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
    # the cape behind, falling from the shoulders to his heels, flaring, its hem gilded
    tbox(m, 0, -0.2, 0.08, 1.28, 0.7, 0.07, 0.5, 0.06, side=R_CAPE, front=R_CAPE, back=R_CAPE)
    tbox(m, 0, -0.2, 0.06, 0.13, 0.73, 0.09, 0.72, 0.09, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
    # the tabard's skirt over his thighs, the gilded belt, the chest broadening to the shoulders
    tbox(m, 0, 0.0, 0.46, 0.8, 0.42, 0.3, 0.36, 0.26, side=R_FOLDS, front=R_FOLDS, back=R_FOLDS)
    tbox(m, 0, 0.0, 0.8, 0.86, 0.38, 0.28, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
    tbox(m, 0, 0.0, 0.86, 1.26, 0.36, 0.26, 0.48, 0.28)
    # on the tabard, raised: the belt's buckle and the white star
    tbox(m, 0, 0.155, 0.79, 0.87, 0.09, 0.03, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
    tbox(m, 0, 0.16, 0.97, 1.2, 0.23, 0.035, side=R_GOLD_FLAT, top=R_GOLD_FLAT, front=R_EMBLEM)
    # the pauldrons, gold-rimmed
    for side in (-1, 1):
        tbox(m, side * 0.28, 0.0, 1.14, 1.2, 0.2, 0.3, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
        tbox(m, side * 0.28, 0.0, 1.2, 1.32, 0.2, 0.3, 0.14, 0.24)
    # the arms: from the shoulders down and in, both hands on the pommel before his belt
    for side in (-1, 1):
        shoulder, elbow, wrist = (side * 0.3, 0.0, 1.16), (side * 0.3, 0.1, 0.92), (side * 0.08, 0.28, 0.9)
        limb(m, shoulder, elbow, 0.12)
        limb(m, elbow, wrist, 0.11)
    tbox(m, 0, 0.29, 0.84, 0.95, 0.24, 0.13, side=R_MARBLE)
    tbox(m, 0, 0.29, 0.82, 0.86, 0.27, 0.15, side=R_GOLD_FLAT, top=R_GOLD_FLAT)                # gauntlets' cuffs    # the greatsword, gilded, its point on the plinth before his feet
    tbox(m, 0, 0.3, 0.95, 1.0, 0.08, 0.08, 0.06, 0.06, side=R_GOLD_FLAT, top=R_GOLD_FLAT)      # pommel
    tbox(m, 0, 0.3, 0.74, 0.84, 0.05, 0.05, side=R_GOLD_FLAT, top=R_GOLD_FLAT)                # grip
    tbox(m, 0, 0.3, 0.69, 0.74, 0.4, 0.07, side=R_GOLD_FLAT, top=R_GOLD_FLAT)                 # guard
    tbox(m, 0, 0.3, 0.0, 0.69, 0.02, 0.03, 0.11, 0.035, side=R_GOLD, top=R_GOLD_FLAT)         # blade
    # the gorget, the helmet with its visor and gilded brow, its crown, a gilded crest from
    # front to back
    tbox(m, 0, 0.0, 1.24, 1.32, 0.22, 0.2, 0.17, 0.17)
    tbox(m, 0, 0.0, 1.32, 1.6, 0.27, 0.27, 0.25, 0.25, front=R_FACE)
    tbox(m, 0, 0.0, 1.54, 1.59, 0.29, 0.3, 0.28, 0.29, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
    tbox(m, 0, 0.0, 1.6, 1.66, 0.25, 0.25, 0.16, 0.16)
    tbox(m, 0, -0.01, 1.66, 1.8, 0.04, 0.3, 0.04, 0.2, side=R_GOLD_FLAT, top=R_GOLD_FLAT)
    return 1.8 * SCALE


def build():
    m = Mesh(TEX)
    plinth(m)
    top = statue(m)
    return m, texture(), top


def main():
    m, img, top = build()
    with open(OBJ_OUT, "w", newline="\n") as f:
        f.write(m.obj(NAME).replace("tools/build_nexus_garden.py", "tools/build_white_star_monument.py"))
    img.save(TEX_OUT)
    print("written", os.path.relpath(OBJ_OUT, ROOT), "and", os.path.relpath(TEX_OUT, ROOT),
          "(%d faces; the plinth's top at %.3f, the statue's at %.3f tiles)" % (len(m.faces), FOOT, FOOT + top))
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        img.resize((TEX * 4, TEX * 4), Image.NEAREST).save(path)


if __name__ == "__main__":
    main()
