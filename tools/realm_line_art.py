"""The realm's signature lines' art, drawn by hand: each UT, each Realmforged item and their shots.

Used by tools/build_realm_lines.py, which lays them out in `realmLines8x8` and `realmLines16x16`.
The 16x16 items are drawn on their classes' own shapes (the halos, pearls, censers, blueprints,
palms, wings and lutes of tools/draw_*.py), so they sit with the rest of their class's tiers; the
8x8 ones are grids, a character a pixel. A Realmforged item is its UT remade, not recoloured: more
of what the UT is (more cubes, a brighter fire, gold where the UT has iron) and a glow in its
event's colour.

Shots are drawn pointing up and to the right (AngleCorrection 1) unless they spin.
"""

import math
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_bard  # noqa: E402
import draw_censers  # noqa: E402
import draw_halos  # noqa: E402
import draw_monk  # noqa: E402
import draw_pearls  # noqa: E402
import draw_vaelith  # noqa: E402


class Canvas:
    """The class tools' canvas: pixels by (x, y), RGBA."""

    def __init__(self, size=16):
        self.size = size
        self.px = {}

    def set(self, x, y, c, a=None):
        x, y = int(x), int(y)
        if 0 <= x < self.size and 0 <= y < self.size:
            if a is not None:
                c = tuple(c[:3]) + (a,)
            self.px[(x, y)] = c if len(c) == 4 else tuple(c) + (255,)

    def get(self, x, y):
        return self.px.get((int(x), int(y)))

    def under(self, x, y, c, a=None):
        if (int(x), int(y)) not in self.px:
            self.set(x, y, c, a)

    def clear(self, x, y):
        self.px.pop((int(x), int(y)), None)

    def image(self):
        img = Image.new("RGBA", (self.size, self.size), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            img.putpixel((x, y), c)
        return img


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def grid(rows, colours, cv=None):
    """A grid of characters onto a canvas: `.` nothing, every other its colour (RGB or RGBA)."""
    cv = cv or Canvas(len(rows))
    for y, row in enumerate(rows):
        assert len(row) == cv.size, (row, len(row))
        for x, ch in enumerate(row):
            if ch != ".":
                cv.set(x, y, colours[ch])
    return cv


def glow(cv, colour, alpha, reach=1, solid=200):
    """A soft edge of `colour` round what's drawn (only round its solid pixels)."""
    filled = {p for p, c in cv.px.items() if c[3] >= solid}
    for (x, y) in list(filled):
        for dy in range(-reach, reach + 1):
            for dx in range(-reach, reach + 1):
                d = abs(dx) + abs(dy)
                if d == 0 or d > reach:
                    continue
                cv.under(x + dx, y + dy, colour, alpha // d)


def sparkle(cv, x, y, core=(255, 255, 255), arm=None, a=200):
    arm = arm or core
    cv.set(x, y, core)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        cv.under(x + dx, y + dy, arm, a)


WHITE = (255, 255, 255)
GOLD = [(120, 76, 10), (196, 140, 30), (240, 192, 64), (255, 226, 120), (255, 248, 200)]


# ---- the 8x8 items ----------------------------------------------------------------------------

CUBE = {"W": WHITE, "4": (210, 246, 255), "3": (96, 200, 255), "2": (40, 112, 210), "1": (20, 56, 120),
        "G": GOLD[3], "g": GOLD[1], "h": (84, 44, 150), "H": (140, 96, 220)}


def dirk_forged():
    # the Dirk of Cronus remade in the Cube God's crystal: a blade of stacked cubes, a gold guard,
    # a cube for a pommel and two more cut loose and floating beside it
    cv = grid([
        ".......W",
        "......43",
        ".....W3.",
        "....432.",
        ".g.W32..",
        "..G2..43",
        ".H.g..32",
        "4h...4..",
    ], CUBE)
    cv.set(5, 7, CUBE["4"])
    cv.set(6, 7, CUBE["2"], 160)
    glow(cv, (96, 200, 255), 70)
    return cv


SAND = {"1": (110, 72, 24), "2": (184, 132, 52), "3": (232, 192, 104), "4": (255, 240, 196),
        "b": (36, 64, 150), "B": (90, 140, 230), "G": GOLD[3], "g": GOLD[1], "r": (214, 170, 90), "W": WHITE}


def wraps():
    # a fist bound in the Sphinx's sand-coloured wraps, a lapis band across its back with a gold
    # eye, the wraps' loose end trailing
    return grid([
        "..444...",
        ".43344..",
        "4332433.",
        "4324332.",
        ".243322.",
        ".bbGbb..",
        "..3232.r",
        "..2121rr",
    ], SAND)


def wraps_forged():
    # the riddle answered: gold-capped knuckles, the band all gold round a waking lapis eye, sand
    # glittering off it
    cv = grid([
        ".GWG..W.",
        ".43G44.g",
        "4332G33.",
        "43G4332.",
        ".G43322G",
        ".GGBGG..",
        "..3G32.r",
        "..2121rg",
    ], SAND)
    glow(cv, (255, 214, 90), 60)
    return cv


COIN = {"W": WHITE, "4": (220, 226, 240), "2": (120, 130, 160), "C": (255, 208, 64), "w": (255, 248, 200),
        "c": (196, 140, 30), "h": (86, 40, 110), "H": (150, 80, 190), "g": GOLD[2], "Y": GOLD[3]}


def twinblades():
    # two thieves' knives crossed over a stolen coin
    return grid([
        "W......W",
        "42....24",
        ".42..24.",
        "..4Cw4..",
        "..hcCh..",
        ".h....h.",
        "h......h",
        "g......g",
    ], COIN)


def twinblades_forged():
    # gold-edged, the coin spinning loose above them and another caught between
    cv = grid([
        "W..wC..W",
        "4Y.cC.Y4",
        ".4Y..Y4.",
        "..YCwY..",
        "..HcCH..",
        ".H....H.",
        "H......H",
        "Y......Y",
    ], COIN)
    glow(cv, (255, 208, 64), 60)
    return cv


JADE = {"J": (130, 244, 180), "j": (40, 170, 100), "k": (16, 86, 52), "R": (255, 120, 130),
        "r": (196, 34, 64), "q": (112, 12, 32), "G": GOLD[3], "g": GOLD[1], "o": (30, 20, 20)}

KAGE = [
    "...J....",
    "...Jj...",
    "...Jj...",
    ".rrGgRRR",
    "RRRgGrr.",
    "...jJ...",
    "...jJ...",
    "....J...",
]


def kageboshi_forged():
    # Kageboshi remade as the statues' star: two arms of jade, two of garnet, a gold hub, and its
    # jade echo just behind it
    cv = Canvas(8)
    for (x, y) in ((1, 0), (0, 1), (6, 7), (7, 6)):
        cv.set(x, y, JADE["J"], 90)
    grid(KAGE, JADE, cv)
    glow(cv, (80, 224, 144), 70)
    return cv


DRAGON = {"1": (96, 20, 16), "2": (176, 52, 32), "3": (224, 80, 48), "4": (255, 196, 140), "W": (255, 244, 220),
          "T": (232, 176, 64), "t": (150, 100, 30), "h": (44, 26, 26), "s": (210, 196, 170), "r": (224, 60, 40),
          "R": (255, 120, 60), "Y": (255, 232, 130), "y": (255, 140, 40)}


def wakizashi():
    # a short blade of overlapping red scales, a round gold guard, a red tassel
    return grid([
        "......4W",
        ".....432",
        "....342.",
        "...432..",
        "..TT2...",
        ".hTt....",
        "h..r....",
        "...r....",
    ], DRAGON)


def wakizashi_forged():
    # the dragon's breath along its edge, white-hot at the point, embers coming off it
    cv = grid([
        "......YW",
        ".....Y42",
        "....Y43.",
        "...Y42..",
        "..TT2...",
        ".hTt....",
        "h..R....",
        "...r....",
    ], DRAGON)
    for x, y, a in ((3, 0, 200), (1, 3, 150), (7, 4, 200), (6, 6, 130), (5, 3, 120)):
        cv.set(x, y, DRAGON["y"], a)
    glow(cv, (255, 110, 40), 60)
    return cv


SPECTRE = {"k": (16, 22, 24), "d": (44, 54, 60), "m": (80, 96, 100), "l": (134, 156, 156),
           "g": (52, 160, 110), "G": (144, 255, 200), "W": (230, 255, 240), "Y": GOLD[3], "y": GOLD[1]}


def cannon():
    # an iron gun off the Ghost Ship, green spirit fire pouring from its mouth, on a spectral wheel
    return grid([
        "......GW",
        "....llgG",
        "..llmmdg",
        ".lmmdd..",
        "kmdd.gg.",
        "kd..gmdg",
        "....gdmg",
        ".....gg.",
    ], SPECTRE)


def cannon_forged():
    # gold-banded, its fire burning higher, the crew's ghosts drifting off it
    cv = grid([
        "......WW",
        "....lYGW",
        "..llmydG",
        ".lYmdd..",
        "kmyd.GG.",
        "kd..GYdG",
        "....GdYG",
        ".....GG.",
    ], SPECTRE)
    for x, y, a in ((1, 1, 150), (2, 0, 110), (0, 2, 90), (7, 4, 120), (5, 0, 140)):
        cv.set(x, y, SPECTRE["G"], a)
    glow(cv, (80, 255, 170), 60)
    return cv


CRYSTAL = {"1": (20, 40, 64), "2": (38, 84, 124), "3": (62, 130, 172), "c": (60, 160, 200), "C": (159, 232, 255),
           "W": (236, 252, 255), "Y": GOLD[3], "y": GOLD[1]}


def coat():
    # a long coat, the Lost Lands' crystals growing from its shoulders and set down its front
    return grid([
        "..C..c..",
        ".CW11Wc.",
        "33331222",
        "3.3C12.2",
        "3.3312.2",
        "..3C12..",
        "..3312..",
        "..33.2..",
    ], CRYSTAL)


def coat_forged():
    # the crystals grown tall and burning white, a gold hem and gold-set clasps
    cv = grid([
        "W.C..C.W",
        "CCW11WCC",
        "33331222",
        "W.3W12.W",
        "3.3Y12.2",
        "..3W12..",
        "..3312..",
        "..YY.Y..",
    ], CRYSTAL)
    glow(cv, (140, 226, 255), 70)
    return cv


SPORE = {"r": (86, 56, 36), "R": (150, 108, 64), "p": (204, 214, 150), "P": (160, 172, 108), "q": (112, 124, 72),
         "m": (140, 50, 170), "M": (220, 130, 255), "s": (236, 226, 204), "g": (154, 208, 64), "G": (210, 250, 140),
         "Y": GOLD[3]}


def scroll():
    # a scroll gone soft with blight, the Blight Mother's mushroom drawn on it, a spore falling
    return grid([
        "rRRRRRRr",
        ".pppppP.",
        ".ppMMpP.",
        ".pMMmmP.",
        ".ppsqPP.",
        ".ppsqPq.",
        "rRRRRRRr",
        "..g.....",
    ], SPORE)


def scroll_forged():
    # the mushroom glowing, gold-capped rods, spores rising all round it
    cv = grid([
        "YRRRRRRY",
        ".pppGpP.",
        ".pMMMMP.",
        ".MMmMmm.",
        ".ppsqPP.",
        "gppsqPq.",
        "YRRRRRRY",
        "..G...g.",
    ], SPORE)
    for x, y, a in ((7, 1, 160), (0, 3, 140), (5, 7, 120)):
        cv.set(x, y, SPORE["g"], a)
    glow(cv, (190, 110, 255), 55)
    return cv


# ---- the 16x16 items --------------------------------------------------------------------------

EYE_RING = [(84, 40, 136), (130, 70, 200), (176, 118, 246), (216, 178, 255), (246, 234, 255)]
HALO_GOLD = [(120, 72, 10), (188, 124, 18), (236, 176, 40), (255, 214, 90), (255, 244, 186)]


def eye(cv, x, y, iris, lid, white=(244, 240, 255)):
    """A small almond eye: whites either side of its iris, its lid over it."""
    cv.set(x - 1, y, white)
    cv.set(x + 1, y, white)
    cv.set(x, y, iris)
    cv.set(x, y - 1, lid)
    cv.set(x, y + 1, lid)
    cv.set(x - 2, y, lid)
    cv.set(x + 2, y, lid)


def halo(forged):
    # the Pentaract's five eyes set round a halo, wide open
    cv = Canvas()
    draw_halos.ring(cv, HALO_GOLD if forged else EYE_RING, rx=6.2, ry=3.2, w=1.8, cy=10.0)
    iris = (255, 60, 120) if forged else (255, 80, 110)
    lid = (40, 10, 60)
    for x, y in ((2, 10), (13, 10), (5, 13), (10, 13), (7, 7)):
        eye(cv, x, y, iris, lid)
    if forged:
        # the great eye above it, all-seeing, rays off it
        for x, y in ((5, 3), (10, 3), (7, 1), (8, 1)):
            cv.set(x, y, (255, 230, 140), 170)
        cv.set(6, 3, (244, 240, 255))
        cv.set(9, 3, (244, 240, 255))
        cv.set(7, 3, (255, 60, 120))
        cv.set(8, 3, (255, 140, 180))
        cv.set(7, 2, (120, 40, 140))
        cv.set(8, 2, (120, 40, 140))
        cv.set(7, 4, (120, 40, 140), 180)
        cv.set(8, 4, (120, 40, 140), 180)
        sparkle(cv, 1, 6, WHITE, (255, 226, 140))
        sparkle(cv, 14, 5, WHITE, (255, 226, 140))
        glow(cv, (255, 200, 90), 50)
    else:
        cv.set(7, 4, (200, 140, 255), 170)
        cv.set(8, 4, (200, 140, 255), 120)
        glow(cv, (170, 100, 240), 45)
    return cv


SHELL = [(24, 70, 78), (42, 112, 116), (70, 170, 160), (128, 224, 208), (210, 255, 244)]
PEARL = [(150, 170, 180), (200, 220, 226), (236, 248, 250), (255, 255, 255)]
PEARL_FORGED = [(120, 150, 200), (170, 210, 230), (230, 240, 255), (255, 255, 255)]


def pearl(forged):
    # the Hermit God's pearl in its own half-shell, the shell ribbed and fanned
    cv = Canvas()
    tint = (lambda x, y, t: draw_pearls.lerp(draw_pearls.ramp(PEARL_FORGED, t), (255, 200, 240), 0.25)
            if (x + y) % 5 == 0 else None) if forged else None
    draw_pearls.sphere(cv, PEARL_FORGED if forged else PEARL, cx=7.5, cy=7.0, r=4.4, shade=tint)
    draw_pearls.shine(cv, cx=7.5, cy=7.0)
    # the shell under it: a fan of ribs from its hinge at the bottom
    hinge = (7.5, 15.2)
    for y in range(8, 16):
        for x in range(16):
            dx, dy = x + 0.5 - hinge[0], y + 0.5 - hinge[1]
            d = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(-dy, dx))
            if d > 7.4 or ang < 12 or ang > 168:
                continue
            if cv.get(x, y) and y < 11:
                continue
            rib = int(ang / 22) % 2
            t = 0.35 + 0.4 * (d / 7.4) + (0.15 if rib else -0.1) - 0.2 * (dx > 2)
            c = draw_halos.ramp(SHELL, t)
            if forged and d > 6.4:
                c = GOLD[3] if rib else GOLD[2]
            cv.set(x, y, c)
    if forged:
        # the tide it pulls, curling round the pearl
        for x, y, a in ((1, 6, 220), (1, 5, 180), (2, 4, 150), (3, 3, 110), (14, 8, 220), (14, 9, 180), (13, 10, 140)):
            cv.set(x, y, (120, 230, 255), a)
        sparkle(cv, 12, 2, WHITE, (180, 240, 255))
        glow(cv, (110, 230, 230), 55)
    else:
        glow(cv, (110, 210, 200), 35)
    return cv


BONE = [(110, 96, 76), (170, 154, 126), (214, 202, 176), (240, 234, 214), (255, 252, 240)]
BONE_TRIM = [(70, 54, 40), (120, 96, 70), (160, 130, 96), (196, 170, 130), (230, 210, 170)]


def censer(forged):
    # the Skull Shrine's censer: bone for metal, a skull's face on its bowl, its fire through
    # every hole
    cv = Canvas()
    draw_censers.chain(cv, [(90, 80, 70), (200, 190, 170)] if not forged else [GOLD[1], GOLD[3]])
    draw_censers.body(cv, BONE, GOLD if forged else BONE_TRIM, (40, 30, 24))
    fire = [(255, 120, 30), (255, 200, 80)] if not forged else [(255, 160, 60), (255, 244, 180)]
    for n, (x, y) in enumerate(draw_censers.HOLES):
        cv.set(x, y, fire[n % 2])
    # the skull: two eyes burning, a nose, a row of teeth
    for x, y in ((6, 10), (9, 10)):
        cv.set(x, y, fire[1] if forged else (40, 24, 16))
    cv.set(7, 11, (60, 40, 30))
    cv.set(8, 11, (60, 40, 30))
    for x in (6, 7, 8, 9):
        cv.set(x, 12, (250, 246, 230) if x % 2 else (150, 130, 110))
    if forged:
        draw_censers.smoke(cv, [(255, 170, 60), (255, 230, 150)], tall=True, alpha=200)
        for x, y in ((1, 12), (14, 9), (2, 7), (13, 14)):
            cv.set(x, y, (255, 150, 50), 200)
        glow(cv, (255, 130, 40), 60)
    else:
        draw_censers.smoke(cv, [(150, 140, 130), (200, 190, 180)], alpha=160)
        glow(cv, (255, 130, 40), 30)
    return cv


def blueprint(forged):
    # the Avatar's defense system on a stolen sheet: a turret of three barrels and the dome of
    # shield it throws up
    cv = Canvas()
    dark, mid, grid_, ink = (12, 40, 56), (22, 82, 104), (34, 110, 134), (200, 252, 255)
    if forged:
        dark, mid, grid_, ink = (16, 26, 60), (28, 50, 110), (42, 70, 140), (255, 240, 190)
    seal = (96, 240, 255)
    for y in range(2, 14):
        for x in range(3, 15):
            cv.set(x, y, grid_ if (x % 3 == 0 or y % 3 == 0) else mid)
    for p in ((14, 13), (13, 13), (14, 12)):
        cv.clear(*p)
    cv.set(13, 12, dark)
    cv.set(12, 13, dark)
    cv.set(13, 13, grid_)
    lit = tuple(min(255, v + 70) for v in seal)
    deep = tuple(v * 3 // 5 for v in seal)
    for y in range(1, 15):
        cv.set(1, y, dark)
        cv.set(2, y, mid if y % 2 else grid_)
        cv.set(3, y, dark)
    for y in (1, 14):
        cv.set(1, y, deep)
        cv.set(2, y, GOLD[3] if forged else lit)
        cv.set(3, y, GOLD[2] if forged else seal)
    if forged:
        for x in range(4, 15):
            cv.set(x, 2, GOLD[2])
        for y in range(2, 12):
            cv.set(14, y, GOLD[2])
    # the shield's dome over the turret
    dome = (120, 255, 255) if not forged else (255, 214, 90)
    for x, y in ((5, 6), (5, 5), (6, 4), (7, 3), (8, 3), (9, 3), (10, 4), (11, 5), (11, 6)):
        cv.set(x, y, dome, 200)
    # the turret: feet, a body, three barrels
    for x in range(6, 11):
        cv.set(x, 11, ink)
    cv.set(6, 10, ink)
    cv.set(10, 10, ink)
    cv.set(8, 10, ink)
    for x in range(7, 10):
        cv.set(x, 7, ink)
        cv.set(x, 9, ink)
    cv.set(7, 8, ink)
    cv.set(9, 8, ink)
    cv.set(8, 8, seal if not forged else (255, 255, 255))
    for y in (6, 7, 8):
        cv.set(10, y, ink)
        cv.set(11, y, ink)
        cv.set(12, y, ink)
    # the seal
    for x, y in ((4, 10), (5, 10), (4, 11), (5, 11), (4, 12), (5, 12)):
        cv.set(x, y, GOLD[2] if forged else seal)
    cv.set(5, 11, GOLD[4] if forged else lit)
    cv.set(4, 12, GOLD[0] if forged else deep)
    if forged:
        sparkle(cv, 13, 4, WHITE, (255, 230, 150))
    glow(cv, (96, 240, 255), 60 if forged else 35)
    return cv


HONEY = (255, 196, 40)
HONEY_DEEP = (190, 110, 10)
HONEY_LIGHT = (255, 240, 160)


def bee(cv, x, y):
    cv.set(x, y, (255, 210, 40))
    cv.set(x + 1, y, (40, 30, 10))
    cv.set(x + 2, y, (255, 210, 40))
    cv.set(x + 1, y - 1, (230, 240, 255), 200)


def heart(forged):
    # an open palm of honey, the hive's royal jelly bright at its heart, in a ring of amber combs
    cv = Canvas()
    if forged:
        for y in range(16):
            for x in range(16):
                d = math.hypot(x - 7.5, y - 7.5)
                if d < 6:
                    cv.set(x, y, HONEY, int(90 * (1 - d / 6)))
    for y, row in enumerate(draw_monk.PALM):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            c = HONEY_DEEP if ch == "P" else HONEY
            above = draw_monk.PALM[y - 1][x] if y > 0 else "."
            left = row[x - 1] if x > 0 else "."
            if ch == "p" and (above == "." or left == "."):
                c = HONEY_LIGHT
            cv.set(x, y, c)
    for x, y in ((7, 8), (8, 9)):
        cv.set(x, y, WHITE)
    # the ring of combs: little hexes of amber, gold on the Realmforged
    beads = (GOLD[4], GOLD[2], GOLD[0]) if forged else ((255, 220, 120), (214, 140, 30), (130, 70, 10))
    n = 14 if forged else 12
    for i in range(n):
        a = 2 * math.pi * i / n - math.pi / 2
        x, y = int(round(7.5 + 6.6 * math.cos(a))), int(round(7.5 + 6.6 * math.sin(a)))
        k = -math.cos(a + math.pi / 4)
        cv.set(x, y, beads[0] if k > 0.35 else beads[2] if k < -0.35 else beads[1])
    for x, y, c in ((7, 15, beads[1]), (8, 15, beads[2]), (7, 14, beads[0])):
        cv.set(x, y, c)
    bee(cv, 11, 3)
    if forged:
        bee(cv, 2, 12)
        bee(cv, 12, 11)
        sparkle(cv, 3, 3, WHITE, HONEY_LIGHT)
    return cv


NIGHT = ((150, 160, 240), (64, 64, 160), (30, 28, 90))
NIGHT_FORGED = ((200, 210, 255), (90, 96, 200), (36, 34, 110))
STARLIGHT = (255, 244, 192)


def wings(forged):
    # wings of the night sky, stars caught in their feathers, a star for a halo
    cv = Canvas()
    lit, base, shadow = NIGHT_FORGED if forged else NIGHT
    shades = {"l": lit, "m": base, "d": shadow}
    rows = ["l......"] + draw_vaelith.WING
    wx, wy = draw_vaelith.WING_AT[0], draw_vaelith.WING_AT[1] - 1
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            c = shades[ch]
            if forged and (x <= 1 or y >= len(rows) - 2):
                c = STARLIGHT if (x + y) % 2 else (255, 220, 130)
            for px in (wx + x, 15 - (wx + x)):
                cv.set(px, wy + y, c)
    # stars in the feathers
    for x, y in ((2, 7), (4, 10), (3, 5)):
        cv.set(x, y, WHITE)
        cv.set(15 - x, y + 1, WHITE)
    # the halo: a star
    sparkle(cv, 7, 2, WHITE, STARLIGHT, a=255)
    cv.set(8, 2, WHITE)
    cv.set(8, 1, STARLIGHT)
    cv.set(8, 3, STARLIGHT)
    cv.set(9, 2, STARLIGHT)
    for x, y in ((7, 5), (8, 5), (7, 6), (8, 6)):
        cv.set(x, y, (120, 130, 230) if not forged else STARLIGHT)
    cv.set(7, 5, WHITE)
    if forged:
        # a star falling past it
        for k, (x, y) in enumerate(((14, 0), (13, 1), (12, 2))):
            cv.set(x, y, STARLIGHT, 110 + 60 * k)
        sparkle(cv, 11, 3, WHITE, STARLIGHT)
        glow(cv, (160, 150, 255), 55)
    else:
        glow(cv, (110, 110, 230), 35)
    return cv


RIME = ((200, 236, 255), (110, 170, 222), (60, 100, 164))
RIME_FORGED = ((226, 246, 255), (140, 200, 240), (70, 120, 190))
FROST = (184, 232, 255)


def lute(forged):
    # a lute of the Rime Herald's ice, a snowflake in its sound hole, its strings frost-white
    cv = Canvas()
    lit, base, shadow = RIME_FORGED if forged else RIME
    neck = GOLD[2] if forged else (90, 130, 180)
    peg = GOLD[3] if forged else (200, 230, 255)
    shades = {"l": lit, "m": base, "d": shadow, "o": (30, 50, 90), "n": neck, "k": peg, "r": shadow}
    if forged:
        for y in range(16):
            for x in range(16):
                d = math.hypot(x - 5.5, y - 10.5)
                if d < 7:
                    cv.set(x, y, FROST, int(90 * (1 - d / 7)))
    for y, row in enumerate(draw_bard.LUTE):
        for x, ch in enumerate(row):
            if ch != ".":
                cv.set(x, y, shades[ch])
    for x, y in ((6, 11), (7, 10), (7, 9), (8, 8)):
        cv.set(x, y, WHITE)
    # the snowflake in its sound hole
    cv.set(4, 10, FROST)
    # frost along its edge, icicles off its bottom
    for x, y in ((0, 11), (1, 8), (2, 14)):
        cv.set(x, y, WHITE)
    cv.set(5, 15, FROST, 200)
    if forged:
        for x, y in ((12, 6), (10, 12), (14, 10)):
            sparkle(cv, x, y, WHITE, FROST)
        glow(cv, (140, 210, 255), 50)
    else:
        sparkle(cv, 12, 8, WHITE, FROST)
        glow(cv, (140, 210, 255), 30)
    return cv


# ---- the shots (8x8) --------------------------------------------------------------------------


def cube_shot():
    # a spinning cube of the Cube God's crystal
    cv = grid([
        "........",
        "...44...",
        "..4W443.",
        "..34422.",
        "..33222.",
        "...322..",
        "........",
        "........",
    ], CUBE)
    glow(cv, (96, 200, 255), 110)
    return cv


def arc(cv, cx, cy, r0, r1, a0, a1, colours):
    """Pixels between radii r0 and r1 round (cx, cy), from angle a0 to a1 (degrees, up from the
    right), shaded from the inside out with `colours`."""
    for y in range(cv.size):
        for x in range(cv.size):
            dx, dy = x + 0.5 - cx, cy - (y + 0.5)
            d = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dy, dx))
            if r0 <= d <= r1 and a0 <= ang <= a1:
                t = (d - r0) / max(0.01, r1 - r0)
                cv.set(x, y, colours[min(len(colours) - 1, int(t * len(colours)))])


def sand_shot():
    # a crescent of sand and gold, thrown with the punch
    cv = Canvas(8)
    arc(cv, 1.5, 6.5, 3.4, 5.6, -5, 95, [SAND["3"], SAND["4"], (255, 255, 255)])
    for x, y, a in ((1, 5, 180), (2, 6, 140), (0, 6, 110), (1, 7, 90)):
        cv.set(x, y, SAND["G"], a)
    glow(cv, (232, 192, 104), 90)
    return cv


def coin_blade_shot():
    # a thrown knife, gold along its edge
    cv = grid([
        ".......W",
        "......YC",
        ".....Y4.",
        "....Y4..",
        "...Y4...",
        "..HC....",
        ".h......",
        "........",
    ], COIN)
    glow(cv, (255, 208, 64), 80)
    return cv


def ghost_ball(alpha=255):
    # a ball of the Ghost Ship's spirit fire, its trail streaming behind
    cv = Canvas(8)
    core = [(30, 90, 64), (60, 180, 120), (144, 255, 200), (230, 255, 240)]
    for y in range(8):
        for x in range(8):
            dx, dy = x + 0.5 - 5.0, y + 0.5 - 3.0
            d = math.hypot(dx, dy)
            if d <= 2.6:
                lit = 1 - d / 2.6 + (-dx - dy) * 0.12
                cv.set(x, y, core[max(0, min(3, int(lit * 4)))], alpha)
    for k, (x, y) in enumerate(((2, 5), (1, 6), (0, 7), (3, 6), (2, 4), (1, 7))):
        cv.under(x, y, core[2], max(60, (alpha * 3 // 4) - 30 * k))
    glow(cv, (80, 255, 170), 90 if alpha == 255 else 60, solid=100)
    return cv


def star_shot(echo):
    # the statues' star, spinning; its echo all jade and half there
    cv = Canvas(8)
    if echo:
        colours = dict(JADE, R=JADE["J"], r=JADE["j"], q=JADE["k"], G=JADE["J"], g=JADE["j"])
        grid(KAGE, {k: v + (150,) for k, v in colours.items()}, cv)
        glow(cv, (80, 224, 144), 90, solid=100)
    else:
        grid(KAGE, JADE, cv)
        glow(cv, (255, 180, 160), 70)
    return cv


def scale_shot():
    # a blade of dragon scale, burning along its edge
    cv = grid([
        ".......W",
        "......Y4",
        ".....Y3.",
        "....Y3..",
        "...y2...",
        "..y.....",
        ".y......",
        "........",
    ], DRAGON)
    glow(cv, (255, 110, 40), 100)
    return cv


def spore_shot():
    # one of the Blight Mother's spores, spiked and glowing
    cv = grid([
        "........",
        "...g....",
        "..mMm.g.",
        ".gMGMm..",
        "..mMmg..",
        ".g..m...",
        "....g...",
        "........",
    ], SPORE)
    glow(cv, (190, 110, 255), 100)
    return cv


def sentry_shot():
    # a bolt from the Avatar's defense system: white at its heart, cyan round it
    cv = Canvas(8)
    for k in range(6):
        x, y = 1 + k, 6 - k
        cv.set(x, y, (220, 255, 255) if k > 1 else (96, 240, 255))
        if k < 5:
            cv.set(x + 1, y, (32, 150, 180) if k < 2 else (96, 240, 255))
    cv.set(7, 0, WHITE)
    glow(cv, (96, 240, 255), 110)
    return cv


# ---- the Plague Doctor's, the Possessed Pumpkin's and the Ancient Kaiju's (16x16) ---------------


def shade(ramp_, t):
    return ramp_[max(0, min(len(ramp_) - 1, int(t * len(ramp_))))]


CURE = [(22, 58, 30), (40, 108, 44), (84, 170, 52), (156, 226, 70), (222, 255, 138)]
CURE_FORGED = [(46, 20, 82), (92, 44, 150), (70, 170, 92), (150, 244, 96), (240, 255, 176)]
GLASS = [(92, 120, 124), (150, 182, 182), (206, 230, 226), (246, 255, 252)]


def flask(forged):
    # a round-bellied flask from the Doctor's bag, half full of something that bubbles, a red cross
    # on its label; remade, a cage of gold holds it, and his beaked mask looks out of the brew
    cv = Canvas()
    cx, cy, r = 7.5, 9.8, 5.6
    brew = CURE_FORGED if forged else CURE
    for y in range(16):
        for x in range(16):
            dx, dy = x - cx, y - cy
            d = math.hypot(dx, dy)
            if d > r:
                continue
            lit = 0.55 - (dx + dy) * 0.075 - (d / r) ** 3 * 0.25
            surface = 7.6 + 0.6 * math.sin(x * 1.1)
            if y >= surface and d <= r - 0.9:
                cv.set(x, y, shade(brew, lit + 0.1))
            elif d > r - 0.9:
                cv.set(x, y, shade(GLASS, lit))
            else:
                cv.set(x, y, shade(GLASS, lit + 0.15), 150)
            if int(surface + 0.99) == y and d <= r - 0.9:
                cv.set(x, y, brew[4])
    # the neck, its lip and the cork
    for y in range(2, 5):
        for x, c in ((6, GLASS[3]), (7, GLASS[2]), (8, GLASS[1]), (9, GLASS[0])):
            cv.set(x, y, c, 235)
    for x in range(5, 11):
        cv.set(x, 2, GLASS[3] if x < 8 else GLASS[1])
    cork = GOLD if forged else [(84, 50, 26), (128, 82, 44), (172, 120, 70), (206, 158, 102)]
    for x, k in ((6, 3), (7, 2), (8, 2), (9, 1)):
        cv.set(x, 1, cork[k])
        cv.set(x, 0, cork[min(3, k + 1)] if x in (7, 8) else cork[k - 1])
    if forged:
        # the cage: a band round its belly and two ribs down its sides
        for x, y, k in ((2, 10, 3), (2, 8, 3), (3, 6, 3), (12, 6, 1), (13, 8, 1), (13, 10, 1), (3, 13, 2), (12, 13, 0),
                        (2, 9, 4), (13, 9, 2), (2, 11, 2), (13, 11, 0), (5, 15, 2), (6, 15, 3), (7, 15, 3), (8, 15, 2),
                        (9, 15, 2), (10, 15, 1), (4, 5, 3), (11, 5, 2), (5, 4, 3), (10, 4, 1)):
            cv.set(x, y, GOLD[k])
        # the mask in the brew: a hood, two round eyes, the beak
        bone, dark = (236, 226, 200), (34, 18, 48)
        for y, row in enumerate(("..hhhh..", ".hbbbbh.", "hbrbbrbh", "hbbbbbbh", ".hbddbh.", "..hbbh..", "...bb...")):
            for x, ch in enumerate(row):
                if ch != ".":
                    cv.set(x + 4, y + 8, {"h": dark, "b": bone if x < 5 else (190, 176, 150), "r": (255, 60, 50), "d": (120, 104, 90)}[ch])
        # what comes off it
        for x, y, a in ((12, 2, 200), (13, 1, 150), (13, 3, 120), (3, 2, 170), (2, 1, 120), (14, 5, 130), (1, 4, 120)):
            cv.set(x, y, brew[3], a)
        sparkle(cv, 4, 7, WHITE, (255, 255, 220))
        glow(cv, (140, 240, 90), 65)
    else:
        # the label, crossed in red
        for y in range(9, 13):
            for x in range(6, 10):
                cv.set(x, y, (240, 232, 206) if x < 9 else (206, 194, 164))
        for x, y in ((7, 9), (7, 10), (7, 11), (7, 12), (6, 10), (8, 10)):
            cv.set(x, y, (206, 44, 48))
        cv.set(4, 8, WHITE)
        cv.set(4, 9, GLASS[3])
        for x, y in ((11, 9), (10, 12), (4, 12)):
            cv.set(x, y, brew[4])
        glow(cv, (110, 210, 70), 40)
    return cv


PUMPKIN = [(104, 40, 12), (164, 70, 14), (216, 106, 22), (250, 148, 40), (255, 196, 92)]
PUMPKIN_DARK = [(52, 22, 44), (96, 38, 44), (164, 62, 28), (226, 104, 30), (255, 166, 66)]
IRON = [(48, 50, 60), (86, 90, 104), (136, 142, 158), (198, 206, 218)]

# `d` the cut's dark edge, `e` the light behind it, `E` its brightest
GRIN = [
    "dd........dd",
    "deed....deed",
    "deEed..deEed",
    ".dddd..dddd.",
    "d....dd....d",
    "ded.d..d.ded",
    "deEeEeeEeEed",
    ".ded.dd.ded.",
]


def lantern(forged):
    # a jack-o'-lantern sat in the jaws of a huntress's trap, its candle lit; remade, the jaws are
    # gold, its lid is blown off and the fire inside it stands up green and orange
    cv = Canvas()
    skin = PUMPKIN_DARK if forged else PUMPKIN
    cx, cy, rx, ry = 7.5, 8.6, 7.0, 5.4
    for y in range(16):
        for x in range(16):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            d = math.hypot(dx, dy)
            if d > 1.0:
                continue
            # its ribs: three lobes, dark between them
            lobe = abs(math.sin((dx / max(0.35, math.sqrt(max(0.0, 1 - dy * dy)))) * 1.5 * math.pi + math.pi / 2))
            cv.set(x, y, shade(skin, 0.30 + 0.42 * lobe - 0.20 * dx - 0.28 * dy - 0.18 * d ** 4))
    flame = [(255, 120, 30), (255, 200, 60), (255, 250, 190)] if not forged else [(70, 220, 90), (190, 255, 110), (250, 255, 220)]
    cut = (44, 14, 10) if not forged else (30, 8, 30)
    for y, row in enumerate(GRIN):
        for x, ch in enumerate(row):
            if ch != ".":
                cv.set(x + 2, y + 5, {"d": cut, "e": flame[1], "E": flame[2]}[ch])
    if forged:
        # no lid: the fire standing out of it
        for x, y, c in ((5, 3, 0), (6, 3, 1), (7, 3, 2), (8, 3, 2), (9, 3, 1), (10, 3, 0), (6, 2, 0), (7, 2, 1), (8, 2, 2),
                        (9, 2, 0), (7, 1, 0), (8, 1, 1), (8, 0, 0), (5, 1, 0), (10, 1, 0), (11, 2, 0)):
            cv.set(x, y, ((255, 130, 30), (255, 206, 70), (255, 252, 200))[c])
    else:
        stem = [(46, 78, 30), (80, 126, 44), (128, 178, 70)]
        for x, y, k in ((6, 3, 0), (7, 3, 1), (8, 3, 1), (9, 3, 0), (7, 2, 2), (8, 2, 1), (8, 1, 2), (9, 1, 1), (9, 0, 1),
                        (4, 3, 1), (3, 4, 2), (5, 2, 1)):
            cv.set(x, y, stem[k])
    # the jaws: teeth standing up round its foot, a hinge at each end
    jaw = GOLD if forged else IRON
    for x in range(0, 16):
        cv.set(x, 14, jaw[2] if x < 8 else jaw[1])
        cv.set(x, 15, jaw[1] if x < 8 else jaw[0])
    for x in (1, 4, 7, 10, 13):
        cv.set(x, 13, jaw[3])
        cv.set(x + 1, 13, jaw[1])
        cv.set(x, 12, jaw[3])
    for x in (0, 15):
        cv.set(x, 13, jaw[2])
        cv.clear(x, 15)
    if forged:
        for x, y, a in ((1, 3, 200), (14, 4, 170), (2, 1, 130), (13, 1, 150), (0, 6, 110)):
            cv.set(x, y, flame[1], a)
        glow(cv, (150, 255, 90), 60)
    else:
        glow(cv, (255, 140, 40), 45)
    return cv


HIDE = [(18, 26, 40), (34, 48, 68), (56, 76, 98), (88, 112, 132), (130, 158, 172)]
FIN = [(40, 70, 110), (60, 130, 190), (110, 206, 250), (214, 250, 255)]
FIN_FORGED = [(20, 90, 200), (60, 180, 255), (170, 244, 255), (255, 255, 255)]

# a tall shield of hide (its left half: the right is its mirror, in shadow)
BACK = [
    "......hh",
    "...hhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    ".hhhhhhh",
    "..hhhhhh",
    "..hhhhhh",
    "...hhhhh",
    "....hhhh",
    ".....hhh",
    ".......h",
]

# one great plate off its back, jagged as a torn leaf, and a small one either side of it
PLATE = [
    "....4....",
    "...443...",
    "...432...",
    ".4.4322.3",
    ".44433223",
    "..443322.",
    "4.443221.",
    "444332213",
    ".44332211",
    "..433211.",
    "...3221..",
    "....21...",
]
SMALL = ["..4", ".43", "443", ".32", "..2"]


def backplate(forged):
    # a shield cut from the Kaiju's back: scaled hide, three of its plates standing down the middle;
    # remade, the light has climbed them again
    cv = Canvas()
    for y, row in enumerate(BACK):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            for px, side in ((x, 0), (15 - x, 1)):
                edge = x == 0 or row[x - 1] == "." or y in (0, 15) or BACK[y - 1][x] == "." or (y < 15 and BACK[y + 1][x] == ".")
                scale = ((px + (y // 2 % 2) * 2) % 4 == 0) or y % 3 == 0
                k = 3 - side - (1 if scale else 0)
                c = HIDE[max(0, k)]
                if edge:
                    c = (GOLD[3] if not side else GOLD[1]) if forged else HIDE[4 if not side else 1]
                cv.set(px, y, c)
    fin = FIN_FORGED if forged else FIN
    dark = HIDE[0]
    for rows, top, left, flip in ((SMALL, 4, 1, False), (SMALL, 4, 12, True), (PLATE, 2, 3, False)):
        cells = {(left + x, top + y): int(ch) - 1
                 for y, row in enumerate(rows) for x, ch in enumerate(row[::-1] if flip else row) if ch != "."}
        for (x, y) in cells:
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q not in cells and cv.get(*q) and cv.get(*q)[3] == 255:
                    cv.set(q[0], q[1], dark)
        for (x, y), k in cells.items():
            cv.set(x, y, fin[max(0, k - 1) if flip else k])
    if forged:
        # spikes of it out past the rim, sparks of it coming off
        for x, y in ((0, 4), (15, 4), (0, 8), (15, 8), (1, 11), (14, 11)):
            cv.set(x, y, FIN_FORGED[2])
        sparkle(cv, 7, 3, WHITE, (200, 250, 255))
        for x, y, a in ((1, 1, 180), (13, 0, 150), (14, 14, 150), (2, 14, 130)):
            cv.set(x, y, FIN_FORGED[1], a)
        glow(cv, (70, 180, 255), 75)
    else:
        glow(cv, (70, 150, 220), 35)
    return cv


def titan_shot():
    # a wave of the Kaiju's light off the shield's face
    cv = Canvas(8)
    arc(cv, 0.8, 7.2, 3.6, 7.0, 2, 88, [(40, 110, 220), (90, 200, 255), (200, 248, 255), (255, 255, 255)])
    for x, y, a in ((2, 5, 170), (1, 6, 120), (3, 6, 120)):
        cv.set(x, y, (90, 200, 255), a)
    glow(cv, (70, 170, 255), 100)
    return cv


# ---- what build_realm_lines.py lays out -------------------------------------------------------

# item id: its picture (the Realmforged items' and the UTs' by the line's names)
ITEMS = {
    "Realmforged Dirk of Cronus": dirk_forged,
    "Halo of the Watching Eyes": lambda: halo(False),
    "Realmforged Halo of the Watching Eyes": lambda: halo(True),
    "Coat of the Lost Lands": coat,
    "Realmforged Coat of the Lost Lands": coat_forged,
    "Vile Spirit Cannon": cannon,
    "Realmforged Vile Spirit Cannon": cannon_forged,
    "Wraps of the Sand Riddle": wraps,
    "Realmforged Wraps of the Sand Riddle": wraps_forged,
    "Hermit's Pearl": lambda: pearl(False),
    "Realmforged Hermit's Pearl": lambda: pearl(True),
    "Censer of the Bonefields": lambda: censer(False),
    "Realmforged Censer of the Bonefields": lambda: censer(True),
    "Realmforged Kageboshi": kageboshi_forged,
    "Dragonscale Wakizashi": wakizashi,
    "Realmforged Dragonscale Wakizashi": wakizashi_forged,
    "Defense System Turret": lambda: blueprint(False),
    "Realmforged Defense System Turret": lambda: blueprint(True),
    "Heart of the Hive": lambda: heart(False),
    "Realmforged Heart of the Hive": lambda: heart(True),
    "Pickpocket's Twinblades": twinblades,
    "Realmforged Pickpocket's Twinblades": twinblades_forged,
    "Starfallen Wings": lambda: wings(False),
    "Realmforged Starfallen Wings": lambda: wings(True),
    "Scroll of the Blight Mother": scroll,
    "Realmforged Scroll of the Blight Mother": scroll_forged,
    "Rimesong Lute": lambda: lute(False),
    "Realmforged Rimesong Lute": lambda: lute(True),
    "Flask of the Last Cure": lambda: flask(False),
    "Realmforged Flask of the Last Cure": lambda: flask(True),
    "Jack-o'-Lantern Trap": lambda: lantern(False),
    "Realmforged Jack-o'-Lantern Trap": lambda: lantern(True),
    "Titan's Backplate": lambda: backplate(False),
    "Realmforged Titan's Backplate": lambda: backplate(True),
}

# shot id: (picture, spin (ms a turn, 0 for none), particle trail (colour, intensity, ms) or None)
SHOTS = {
    "Realm Cube Shard": (cube_shot, 300, (0x60C8FF, 0.5, 300)),
    "Realm Sand Crescent": (sand_shot, 0, (0xE8C068, 0.6, 350)),
    "Realm Gilded Knife": (coin_blade_shot, 0, (0xFFD040, 0.4, 250)),
    "Realm Spectral Cannonball": (lambda: ghost_ball(), 0, (0x90FFC8, 1.0, 500)),
    "Realm Ghost Crew Cannonball": (lambda: ghost_ball(170), 0, (0x90FFC8, 0.6, 400)),
    "Realm Garnet and Jade Star": (lambda: star_shot(False), 160, (0x50E090, 0.5, 300)),
    "Realm Jade Echo Star": (lambda: star_shot(True), 160, (0x50E090, 0.8, 400)),
    "Realm Dragonscale Blade": (scale_shot, 0, (0xFF6A28, 0.7, 350)),
    "Realm Blight Spore": (spore_shot, 220, (0x9AD040, 0.5, 400)),
    "Realm Sentry Bolt": (sentry_shot, 0, (0x60F0FF, 0.5, 250)),
    "Realm Titan Wave": (titan_shot, 0, (0x5AC8FF, 0.8, 300)),
}


def item(name):
    return ITEMS[name]().image()


def shot(name):
    return SHOTS[name][0]().image()
