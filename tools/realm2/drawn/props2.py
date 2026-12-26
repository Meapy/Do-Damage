"""The scenery of Realm 2's other lands and camps (props.py has the forms they share), and PROPS:
every piece by its object's name."""
import math
import random

from crucible.caedryn import along
from crucible.forge import ramp
from . import props as A
from .kit import (BLUE, BONE, BRONZE, CORAL, CRIMSON, CYAN, DARK, FIRE, FLESH, GHOST, GOLD, GREY, IRON, LEAF, LEATHER, MOSS, MUSH, NAVY,
                  ORANGE, PINK, PLUM, RED, SAND, SKY, SPECTRE, STEEL, STONE, TEAL, VIOLET, WHITE, WOOD, YELLOW, CLOTH, crystal, flame)
from .props import (BARK, SLATE, _iso, _keg, _longbone, blades, cluster, fluted, leafball, plinth, rock, rubble, tree)
from .shots import AMETHYST, AZURE, FOAM, INKY, JADE, RUBY, TOXIC, glint, skull

CRAG = ramp("#0e0806", "#2c1e18", "#4e3a30", "#745846", "#a08068", "#d8bca0")
OBSIDIAN = ramp("#050308", "#15101e", "#2a2238", "#483e5c", "#7c7296", "#d0c8e8")
CHAR = ramp("#060404", "#181214", "#2c2224", "#463836", "#6c5852", "#a08c84")
NIGHT = ramp("#06061a", "#14183e", "#283068", "#46549c", "#7c8cd0", "#ccd8ff")
ROT = ramp("#1a0a24", "#4c1c5c", "#8c3a9c", "#c46cd0", "#f0b4f4", "#ffffff")
SNOW = ramp("#28508c", "#6c9cd0", "#a8ccec", "#dceefa", "#ffffff", "#ffffff")
ICE = ramp("#0c2c74", "#1c64c0", "#3ca4ec", "#8cdcfc", "#dcfaff", "#ffffff")
SPIRIT = ramp("#043c3c", "#0a8080", "#20c4b8", "#80f4e4", "#e0fff8", "#ffffff")
COLD = ramp("#0a2c80", "#1460d0", "#2c9cf4", "#64dcff", "#c4faff", "#ffffff")
KINGSTONE = ramp("#08090e", "#20242e", "#3a404e", "#5c6476", "#8c96aa", "#ccd6e6")
HONEY = ramp("#4a2002", "#a4560a", "#e8960c", "#ffc830", "#fff090", "#ffffff")
CHURCH = ramp("#0c100a", "#2a3024", "#4a5442", "#707a62", "#a0aa8c", "#dce4c8")


# ------------------------------------------------------------------------------------------------
# the Bonefields


def skull_totem(g, f, v):
    g.part(g.limb([(24, 47), (24, 5)], [6, 4.6], smooth=False), WOOD, "round", bias=0)
    rubble(g, 13, 36, 47, CRAG, 4 + v, 6, 3)
    for s in (-1, 1):
        g.part(g.limb([(24 + s * 5, 10), (24 + s * 14, 9), (24 + s * 18, 1.6)], [4.4, 3.4, .8]), BONE, "round", bias=.4 - .5 * (s > 0))
    skull(g, 23.4, 12, 1.1, BONE, "#ff4030", None)
    for s in (-1, 1):
        g.part(g.limb([(24, 24), (24 + s * 15, 22 - s * v)], [3, 2.4], smooth=False), WOOD, "round", bias=.2)
        for k, (d, ln) in enumerate(((8, 7), (13, 10))):
            x = 24 + s * d
            g.stroke([(x, 24), (x, 24 + ln - 4)], "#c89458", smooth=False)
            g.part(g.poly([(x - 1.8, 21 + ln), (x + 1.8, 21 + ln), (x, 28 + ln)]), (RED, BONE)[(k + v) % 2], "bevel", bevel=1, bias=.4)
    skull(g, 23.6, 29, .8, BONE, None, None)
    g.part(g.poly([(20, 36), (28, 36), (29, 40), (19, 40)]), RED, "bevel", bevel=1, bias=.1)
    g.dots([(21, 41), (24, 42), (24, 43), (27, 41)], "#a41c24")


def rib_cage(g, f, v):
    """Something big lay down here and didn't get up."""
    y = 25
    for k in range(6):
        x = 9 + k * 6.4
        h = (11, 15, 17, 16, 14, 10)[k]
        g.part(g.limb([(x, y), (x + 4, y + h * .7), (x + 1, y + h + 1.6)], [3.4, 3, .9]), BONE, "round", bias=-.5)
    for k in range(6):
        x = 9 + k * 6.4
        h = (11, 15, 17, 16, 14, 10)[k]
        g.part(g.limb([(x, y), (x + 4, y - h * .7), (x + 1, y - h - 1.6)], [3.4, 3, .9]), BONE, "round", bias=.4)
    for k in range(10):
        g.part(g.ell(4 + k * 4.4, y + math.sin(k) * .6, 2.9, 2.6), BONE, "round", bias=.3)
    if v:
        g.part(g.limb([(33, 8), (27, 25), (24, 40)], [2.4, 2.8, 2], smooth=False), WOOD, "round", bias=.2)
        g.part(g.poly([(32, 9), (31, 1), (36, 8)]), STEEL, "bevel", bevel=1, bias=.4)


def bone_brazier(g, f, v):
    for s in (-1, 1):
        _longbone(g, 24 + s * 6, 38, s * -28, 17, 3.6, BONE, .1 - .3 * s)
    _longbone(g, 24, 38, 0, 15, 4, BONE, .3)
    flame(g, 24, 21, 21, 21, f, RED, 4, -.2)
    flame(g, 24, 21, 16, 16, f + 1, FIRE, 3, .3)
    g.part(g.poly([(8, 18), (40, 18), (37, 27), (30, 32), (18, 32), (11, 27)]), BONE, "round", bias=.1)
    g.crease([(12, 21), (24, 23), (36, 21)], -1)
    for x in (16, 32):
        g.part(g.ell(x, 25, 2, 2.6), DARK, "flat", bias=-1, line=False, shadow=False)
        g.px(x, 25, "#ffbc34")
    for x in (20, 24, 28):
        g.crease([(x, 29), (x, 31)], -2, smooth=False)
    for x, y in ((14, 8 - f), (34, 6 + f), (28, 2 + f)):
        g.px(x, y, "#ffbc34")


def blood_spike(g, f, v):
    sets = (((13, 44, -30, 19, 7), (36, 44, 28, 21, 7), (31, 44, 8, 27, 8), (18, 44, -14, 30, 9), (24, 45, 2, 40, 11)),
            ((12, 44, -18, 26, 8), (37, 44, 22, 17, 7), (24, 44, -8, 33, 9), (32, 45, 12, 38, 10)))[v]
    for k, (x, y, a, ln, w) in enumerate(sets):
        P = along(x, y, a)
        g.part(g.limb([P(0, 0), P(ln * .5, -a * .06), P(ln, a * .12)], [w, w * .62, .8]), RED, "round", bias=-.3 + k * .12, gain=1.1)
        g.crease([P(2, -w * .1), P(ln * .6, -a * .04)], 1)
        g.part(g.limb([P(ln * .72, 0), P(ln, a * .12)], [w * .34, .8]), BONE, "round", bias=.6, line=False, shadow=False)
    g.part(g.ell(24, 45, 18, 2.8), CRIMSON, "round", bias=.1)
    g.part(g.ell(20, 44.4, 6, 1.2), CRIMSON, "flat", bias=1.6, line=False, shadow=False)


# ------------------------------------------------------------------------------------------------
# the Jade Garden

BLOSSOM = ramp("#6c1c50", "#c04c88", "#f080b0", "#ffb4d0", "#ffe4ee", "#ffffff")


def blossom_tree(g, f, v):
    g.part(g.limb([(25, 46), (22 + v * 3, 37), (26 - v * 3, 28), (23, 19)], [9, 6.6, 6, 5]), BARK, "round", bias=.1)
    for s, x, y in ((-1, 9, 23), (1, 38, 22), (1, 32, 15)):
        g.part(g.limb([(24, 30), ((24 + x) / 2, 27), (x, y)], [4.4, 3.4, 2]), BARK, "round", bias=-.1)
    for a, q in ((-66, 9), (62, 9)):
        P = along(25, 45, a)
        g.part(g.limb([(25, 43), P(q, 0)], [6, 1]), BARK, "round")
    for x, y, r, s in (((10, 20, 8.4, 1), (38, 20, 8.6, 2), (30, 11, 9, 3), (18, 11, 9.4, 4), (24, 17, 9, 5)),
                       ((12, 17, 9, 6), (38, 23, 7.6, 7), (33, 13, 9.6, 8), (21, 9, 8.6, 9), (22, 19, 8, 3)))[v]:
        leafball(g, x, y, r, BLOSSOM, s + v * 10, 8, .1)
    rnd = random.Random(3 + v)
    for k in range(9):
        g.px(6 + rnd.random() * 36, 5 + rnd.random() * 20, "#ffffff")
    for k in range(5):
        x, y = 8 + rnd.random() * 32, 40 + rnd.random() * 6
        g.dots([(x, y), (x + 1, y)], "#ffb4d0")


def _lantern(g, y=0, lit=0, f=0):
    """A stone lantern standing, its light in its house."""
    plinth(g, 14, 34, 47 + y, STONE, 7)
    g.part(g.poly([(20, 28 + y), (28, 28 + y), (29, 41 + y), (19, 41 + y)]), STONE, "round", bias=0)
    g.part(g.poly([(12, 25 + y), (36, 25 + y), (32, 30 + y), (16, 30 + y)]), STONE, "bevel", bevel=1.4, bias=.3)
    g.part(g.poly([(15, 14 + y), (33, 14 + y), (33, 25 + y), (15, 25 + y)]), STONE, "bevel", bevel=1.4, bias=-.2)
    m = FIRE if lit == 0 else JADE
    g.part(g.poly([(18, 16 + y), (30, 16 + y), (30, 24 + y), (18, 24 + y)]), m, "round", bias=(.7, 1.3, 1)[f % 3])
    g.stroke([(24, 16 + y), (24, 24 + y)], "#2e3442", smooth=False)
    g.part(g.poly([(3, 15 + y), (13, 9 + y), (19, 4 + y), (29, 4 + y), (35, 9 + y), (45, 15 + y), (42, 17 + y), (6, 17 + y)]), STONE, "bevel", bevel=2, bias=.3)
    for x in (13, 24, 35):
        g.crease([(24 + (x - 24) * .4, 5 + y), (x, 15 + y)], -1, smooth=False)
    g.part(g.ell(24, 3 + y, 3, 2.8), STONE, "round", bias=.5)


def stone_lantern(g, f, v):
    _lantern(g, 0, v, f)
    for x, y in ((10, 14), (31, 9), (17, 38)):
        g.part(g.ell(x, y, 3, 1.8), MOSS, "round", bias=.2, shadow=False)


def bamboo(g, f, v):
    w = (0, .8, 0, -.8)[f]
    for k, (x, h, m) in enumerate(((10, 36, TEAL), (38, 33, TEAL), (17, 43, LEAF), (32, 40, LEAF), (24, 45, JADE))):
        x += v * ((k * 3) % 5 - 2)
        top = 46 - h + v * (k % 3)
        g.part(g.limb([(x, 46), (x + w * .3, 30), (x + w, top)], [4.6, 4.2, 3.4], smooth=False), m, "round", bias=-.1 + k * .06)
        for y in range(int(top) + 5, 44, 8):
            g.crease([(x - 2, y), (x + 2, y)], 2, smooth=False); g.crease([(x - 2, y + 1), (x + 2, y + 1)], -2, smooth=False)
        for i, y in enumerate((top + 2, top + 13)):
            for s in ((-1, 1) if i == 0 else ((-1, 1)[k % 2],)):
                P = along(x + w, y, s * (64 + i * 20 + f % 2 * 2))
                g.part(g.poly([P(0, 0), P(4, -2.2), P(11, 0), P(4, 1.8)]), LEAF, "bevel", bevel=1.2, bias=.5 - .4 * (s > 0), shadow=False)
    rubble(g, 8, 41, 47, STONE, 6 + v, 5, 2.4)


def garden_shrub(g, f, v):
    leafball(g, 24, 32, 18.4, LEAF, 2 + v, 14, .05, .72)
    rnd = random.Random(8 + v)
    m = (PINK, WHITE, RUBY)[v]
    for k in range(7):
        a, q = k * .9 + v, 5 + (k * 5) % 11
        x, y = 24 + math.cos(a) * q * 1.3, 30 + math.sin(a) * q * .8
        for b in range(5):
            g.part(g.ell(*along(x, y, b * 72)(1.8, 0), 1.5), m, "round", bias=.4 - (y > 32) * .4, line=b == 0, shadow=False)
        g.px(x, y, "#ffd84c")
    del rnd


def mossy_pillar(g, f, v):
    plinth(g, 12, 36, 47, STONE, 8)
    fluted(g, 15, 33, 12, 40, STONE, 4)
    g.part(g.poly([(10, 5), (38, 5), (35, 13), (13, 13)]), STONE, "bevel", bevel=2, bias=.3)
    g.part(g.ell(24, 9, 3), JADE, "round", bias=.5)
    pts = ([(12, 6), (22, 4), (30, 6), (28, 11), (24, 10), (22, 16), (18, 13), (14, 17), (12, 11)], [(37, 5), (26, 4), (18, 6), (22, 11), (27, 10), (29, 18), (33, 15), (36, 11)])[v]
    g.part(g.poly(pts), MOSS, "bevel", bevel=2, bias=.4)
    vx = (31, 17)[v]
    vine = [(vx, 14), (vx + 2, 21), (vx - 2, 28), (vx + 1, 36), (vx - 1, 42)]
    g.part(g.limb(vine, [2, 2, 2, 2, 1.4]), LEAF, "round", bias=-.1)
    for k, (x, y) in enumerate(vine):
        for s in (-1, 1):
            g.part(g.ell(x + s * 2.6, y + s, 2.3, 1.7), LEAF, "round", bias=.3 - .3 * (s > 0), shadow=False)
    blades(g, 11, 47, ((-18, 7, 2, 0), (2, 9, 2, 1), (20, 7, 2, 0)), MOSS, .1)


def toppled_lantern(g, f, v):
    g.part(g.ell(24, 43, 21, 3.4), MOSS, "round", bias=-.5)
    P = along(24, 34, 78)
    g.part(g.poly([P(-20, -6), P(-15, -7), P(-15, 7), P(-20, 6)]), STONE, "bevel", bevel=1.4, bias=.1)
    g.part(g.poly([P(-15, -4), P(-3, -4), P(-3, 4), P(-15, 4)]), STONE, "round", bias=0)
    g.part(g.poly([P(-3, -9), P(1, -9), P(1, 9), P(-3, 9)]), STONE, "bevel", bevel=1.2, bias=.3)
    g.part(g.poly([P(1, -8), P(11, -8), P(11, 8), P(1, 8)]), STONE, "bevel", bevel=1.4, bias=-.2)
    g.part(g.poly([P(3, -5), P(9, -5), P(9, 5), P(3, 5)]), DARK, "flat", bias=-.6)
    g.part(g.poly([P(10, -18), P(13, -18), P(20, -6), P(20, 6), P(13, 15), P(10, 15)]), STONE, "bevel", bevel=2, bias=.3)
    for x, y, r in ((12, 32, 4), (31, 22, 3.4), (22, 38, 3.6), (39, 28, 3)):
        g.part(g.ell(x, y, r, r * .6), MOSS, "round", bias=.3)
    g.part(g.limb([(24, 32), (22, 25), (27, 20)], [2, 1.8, 1]), LEAF, "round", bias=.4)
    g.part(g.ell(28, 19, 2.6), PINK, "round", bias=.6)
    rubble(g, 4, 17, 46, STONE, 3, 3, 2.6)


# ------------------------------------------------------------------------------------------------
# the Dragon's Roost


def dragon_bones(g, f, v):
    """A drake's skull and what's left of its neck."""
    for k in range(6):
        x, y = 5 + k * 4, 34 - math.sin(k * .7) * 7
        g.part(g.ell(x, y, 3.4, 3), BONE, "round", bias=-.1)
        g.part(g.poly([(x - 1.6, y - 2), (x, y - 7), (x + 1.8, y - 2)]), BONE, "bevel", bevel=1, bias=.3)
    g.part(g.poly([(24, 20), (29, 14), (36, 16), (45, 26), (46, 31), (41, 33), (33, 32), (27, 34), (23, 29)], smooth=True), BONE, "round", bias=.3)
    g.part(g.poly([(28, 33), (36, 33), (44, 35), (41, 38), (32, 38)]), BONE, "bevel", bevel=1.4, bias=-.3)
    for s, y in ((0, 16), (1, 20)):
        g.part(g.limb([(28 - s * 2, y), (21 - s * 2, y - 5), (13, y - 5 + s)], [4, 3, .8]), CRAG, "round", bias=.6)
    g.part(g.ell(33, 22.6, 3.2, 2.8), DARK, "flat", bias=-1, shadow=False)
    g.px(33, 22, "#fc7c14")
    g.part(g.ell(43, 27.4, 1.3, 1), DARK, "flat", bias=-1, line=False, shadow=False)
    for x in (33, 36.4, 39.8, 43):
        g.part(g.poly([(x - 1.2, 32), (x + 1.2, 32), (x, 36)]), BONE, "flat", bias=1.6, shadow=False)
    if v:
        _longbone(g, 14, 42, 74, 15, 2.8)


def obsidian_spire(g, f, v):
    sets = (((13, 45, -26, 20, 9), (36, 45, 24, 24, 9), (30, 45, 8, 34, 11), (20, 45, -6, 43, 14)),
            ((12, 45, -14, 30, 10), (37, 45, 32, 17, 8), (22, 45, -4, 34, 11), (30, 45, 6, 43, 13)))[v]
    for k, (x, y, a, ln, w) in enumerate(sets):
        P = along(x, y, a)
        g.part(g.poly([P(-1, -w / 2), P(ln * .6, -w * .48), P(ln, w * .1), P(ln * .74, w * .42), P(-1, w / 2)]), OBSIDIAN, "flat", bias=.5 + k * .15)
        g.part(g.poly([P(-1, w * .04), P(ln * .66, 0), P(ln, w * .1), P(ln * .74, w * .42), P(-1, w / 2)]), OBSIDIAN, "flat", bias=-1.1 + k * .1, line=False, shadow=False)
        g.stroke([P(ln * .1, -w * .3), P(ln * .6, -w * .32)], "#d0c8e8", smooth=False)
        g.stroke([P(1, w * .16), P(ln * .2, -w * .1), P(ln * .3, w * .2)], "#fc7c14", smooth=False)
    rubble(g, 6, 42, 47, CRAG, 5 + v, 7, 3.4)
    for x in (15, 25, 34):
        g.dots([(x, 45), (x + 1, 45), (x + 2, 46)], "#ffbc34")


def ember_vent(g, f, v):
    flame(g, 24, 32, 26, 13, f, RED, 3, 0)
    flame(g, 24, 32, 19, 10, f + 1, FIRE, 3, .4)
    g.part(g.poly([(4, 46), (9, 37), (15, 30), (20, 31), (28, 31), (33, 30), (40, 38), (44, 46)]), CRAG, "bevel", bevel=5, bias=.1)
    g.part(g.ell(24, 31, 8.6, 2.6), FIRE, "round", bias=1)
    for pts in ([(20, 33), (17, 38), (19, 42), (15, 46)], [(28, 33), (31, 37), (29, 41), (33, 45)]):
        g.stroke(pts, ("#fc7c14", "#ffbc34", "#d03c08", "#ffbc34")[f], smooth=False)
        g.stroke([(x + 1, y) for x, y in pts], "#d03c08", smooth=False)
    for k in range(4):
        y = 24 - (k * 6 + f * 4) % 22
        g.dots([(18 + k * 4 + (k + f) % 2, y)], ("#ffbc34", "#fc7c14")[k % 2])


def charred_tree(g, f, v):
    ends = tree(g, (17, 31)[v], CHAR, 24, 14, 8.4, 30, 4, (4, -3)[v])
    for k, pts in enumerate(([(23, 42), (25, 37), (22, 33), (24, 28)], [(26, 40), (27, 35)])):
        g.stroke(pts, "#fc7c14", smooth=False)
        g.dots([pts[1]], "#fff08c")
    for ex, ey, a in ends[1:: 4]:
        g.part(g.ell(ex, ey, 1.9), FIRE, "round", bias=.8, shadow=False)
    rubble(g, 12, 36, 47, CRAG, 2 + v, 5, 2.6)


def dragon_egg(g, f, v):
    m = (RED, TEAL, VIOLET)[v]
    for k, a in enumerate((-80, -56, 80, 56, -96, 96)):
        P = along(24, 43, a)
        g.part(g.limb([P(4, 0), P(20, (k % 2) * 2 - 1)], [3, 1.4]), WOOD, "round", bias=-.1 + .1 * (k % 3))
    egg = g.poly([(24, 4), (32, 9), (37.6, 21), (38, 32), (32, 42), (24, 45), (16, 42), (10, 32), (10.4, 21), (16, 9)], smooth=True)
    g.part(egg, m, "round", bias=.05)
    for r in range(6):
        y = 11 + r * 6
        hw = (6, 10, 12.4, 13, 11, 7)[r]
        n = (2, 3, 4, 4, 4, 2)[r]
        for k in range(n):
            x = 24 + ((k + .5) / n * 2 - 1) * hw
            g.crease([(x - 2.6, y), (x, y + 2.6), (x + 2.6, y)], -1, smooth=False)
            g.crease([(x - 1, y - 1), (x, y)], 1, smooth=False)
    g.part(g.ell(18.6, 14, 2.6, 4, 24), m, "flat", bias=2, line=False, shadow=False)
    c = ("#ffbc34", "#fff08c", "#ffbc34", "#fc7c14")[f]
    g.stroke([(28, 24), (30, 28), (27, 31), (31, 35)], c, smooth=False); g.stroke([(30, 28), (34, 29)], c, smooth=False)
    for k, a in enumerate((-70, 70, -84, 84)):
        P = along(24, 46, a)
        g.part(g.limb([P(2, 0), P(19, 1 - k % 2 * 2)], [3.2, 1.6]), WOOD, "round", bias=.3)


def _heap(g, seed, n, x0, x1, y0, y1, r=2.8):
    """Coins, back to front."""
    rnd = random.Random(seed)
    pts = sorted(((x0 + rnd.random() * (x1 - x0), y0 + rnd.random() * (y1 - y0)) for _ in range(n)), key=lambda q: q[1])
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for x, y in pts:
        if ((x - cx) / (x1 - x0) * 2) ** 2 + ((y - cy) / (y1 - y0) * 2) ** 2 > 1:
            continue
        g.part(g.ell(x, y, r, r * .62, rnd.random() * 40 - 20), GOLD, "bevel", bevel=1, bias=.2 + rnd.random() * .8 - .4 * (x > cx), shadow=False)


def gold_hoard(g, f, v):
    g.part(g.ell(24, 26, 21, 14), BRONZE, "round", bias=-.4)
    _heap(g, 5 + v, 80, 3, 45, 11, 41)
    for x, y, m in (((14, 20, RUBY), (33, 31, AZURE), (26, 15, JADE)), ((32, 19, AMETHYST), (15, 31, RUBY), (25, 36, AZURE)))[v]:
        g.part(g.poly([(x - 3.4, y), (x - 1.6, y - 3), (x + 1.6, y - 3), (x + 3.4, y), (x, y + 3.4)]), m, "bevel", bevel=1.4, bias=.6)
        g.px(x - 1, y - 2, "#ffffff")
    if v == 0:
        g.part(g.poly([(18, 30), (17, 23), (21, 26), (24, 21), (27, 26), (31, 23), (30, 30)]), GOLD, "bevel", bevel=1.4, bias=.8)
        g.dots([(21, 28), (24, 28), (27, 28)], "#e82848")
    else:
        g.part(g.limb([(20, 20), (24, 26)], 2.4, smooth=False), GOLD, "round", bias=.5)
        g.part(g.poly([(14, 13), (24, 13), (23, 19), (19, 21), (15, 19)]), GOLD, "round", bias=.6)
    glint(g, 12, 25, 2); glint(g, 36, 23, 2)


def dragon_nest(g, f, v):
    rnd = random.Random(2)
    g.part(g.ell(24, 25, 21, 18), WOOD, "round", bias=-1)
    for k in range(34):
        a = k * 360 / 34 * 3.1
        P = along(24, 25, a)
        r = 14 + rnd.random() * 6
        q = along(*P(r, 0), a + 90 + rnd.random() * 30 - 15)
        g.part(g.limb([q(-6, 0), q(6, 0)], [2.8, 1.6], smooth=False), (WOOD, BARK, LEATHER)[k % 3], "round", bias=-.2 + rnd.random() * .7, shadow=k % 3 == 0)
    g.part(g.ell(24, 25, 12, 10), CRAG, "flat", bias=-1.4)
    for k, (x, y) in enumerate(((19, 22), (29, 23), (24, 30))):
        m = (RED, ORANGE, RED)[k]
        g.part(g.ell(x, y, 5, 5.8, (-14, 12, 0)[k]), m, "round", bias=.2)
        g.dots([(x - 2, y - 3), (x - 2, y - 2), (x - 1, y - 3)], "#ffd4bc")
        for dx, dy in ((1, -2), (2, 1), (-1, 2), (0, 0)):
            g.tone(x + dx, y + dy, -1)
    if v:
        g.stroke([(27, 27), (29, 24), (31, 27)], "#fff08c", smooth=False)


# ------------------------------------------------------------------------------------------------
# the Shattered Kingdom


def fallen_column(g, f, v):
    g.part(g.ell(24, 43, 22, 3.4), KINGSTONE, "round", bias=-1)
    a = 82 if v == 0 else 98
    P = along(23, 33, a)
    g.part(g.poly([P(-19, -8), P(17, -8), P(20, -3), P(17, 1), P(21, 5), P(18, 8), P(-19, 8)]), KINGSTONE, "round", bias=.1)
    for q in (-4.4, -.4, 3.6):
        g.crease([P(-18, q), P(16, q)], -1, smooth=False)
    g.part(g.poly([P(-22, -11), P(-15, -11), P(-15, 11), P(-22, 11)]), KINGSTONE, "bevel", bevel=2, bias=.4)
    g.part(g.poly([P(-13, -8.4), P(-10, -8.4), P(-10, 8.4), P(-13, 8.4)]), GOLD, "round", bias=0)
    g.part(g.ell(*P(-18.4, 0), 3), VIOLET, "round", bias=.6)
    rubble(g, 32, 47, 46, KINGSTONE, 6, 4, 3.6)
    g.part(g.limb([(16, 41), (22, 32), (28, 36), (34, 27)], [2, 2.4, 2, 1]), VIOLET, "round", bias=.1)
    for x, y in ((19, 35), (25, 33), (31, 31)):
        g.part(g.ell(x, y, 2.2, 1.7), LEAF, "round", bias=.1)


def forgotten_statue(g, f, v):
    """A knight of the kingdom, hands on his sword, his name worn off."""
    plinth(g, 12, 36, 47, KINGSTONE, 8)
    g.part(g.poly([(17, 17), (31, 17), (35, 40), (13, 40)]), KINGSTONE, "bevel", bevel=3, bias=-.2)
    for x in (18, 30):
        g.crease([(x, 24), (x + (x - 24) * .3, 39)], -1, smooth=False)
    g.part(g.poly([(16, 16), (32, 16), (34, 25), (24, 29), (14, 25)]), KINGSTONE, "bevel", bevel=3, bias=.3)
    for s in (-1, 1):
        if v and s > 0:
            g.part(g.poly([(31, 16), (36, 18), (34, 22), (31, 21)]), KINGSTONE, "bevel", bevel=1.4, bias=-.4)
            continue
        g.part(g.limb([(24 + s * 9, 19), (24 + s * 11, 26), (24 + s * 2, 27)], [6.4, 5, 4]), KINGSTONE, "round", bias=.3 - .5 * (s > 0))
        g.part(g.ell(24 + s * 9, 17.6, 4.4, 3.6), KINGSTONE, "round", bias=.5 - .5 * (s > 0))
    g.part(g.poly([(22.6, 28), (25.4, 28), (25, 41), (24, 43), (23, 41)]), STEEL, "bevel", bevel=1, bias=0)
    g.part(g.poly([(18.6, 26.4), (29.4, 26.4), (29.4, 28.8), (18.6, 28.8)]), GOLD, "bevel", bevel=1, bias=-.3)
    g.part(g.poly([(18, 14), (18, 7), (21, 3), (27, 3), (30, 7), (30, 14), (27, 17), (21, 17)]), KINGSTONE, "bevel", bevel=2.4, bias=.5)
    g.part(g.poly([(19.6, 9), (28.6, 9), (28.6, 11), (25, 11), (25, 15), (23.4, 15), (23.4, 11), (19.6, 11)]), DARK, "flat", bias=-1, line=False, shadow=False)
    g.dots([(21, 10), (27, 10)], "#90fff0")
    g.part(g.limb([(24, 4), (20, .8), (14, 4)], [3, 3, 1]), VIOLET, "round", bias=.2)
    g.crease([(29, 18), (26, 23), (30, 31), (28, 38)], -3, smooth=False)
    for x, y in ((14, 38), (33, 25), (19, 17)):
        g.part(g.ell(x, y, 2.8, 1.7), MOSS, "round", bias=0, shadow=False)


def soul_brazier(g, f, v):
    plinth(g, 15, 33, 47, KINGSTONE, 6)
    flame(g, 24, 21, 21, 20, f, SPIRIT, 4, -.2)
    flame(g, 24, 21, 14, 13, f + 1, SPIRIT, 3, .8)
    # a face comes and goes in it
    if f in (1, 2):
        g.dots([(21, 14), (21, 15), (26, 14), (26, 15), (23, 18), (24, 18)], "#043c3c")
    g.part(g.limb([(24, 41), (24, 30)], [6, 5], smooth=False), IRON, "round", bias=.3)
    g.part(g.ell(24, 35.6, 4.4, 2.4), GOLD, "round", bias=.1)
    g.part(g.poly([(9, 19), (39, 19), (35, 27), (29, 31), (19, 31), (13, 27)]), IRON, "round", bias=.4)
    g.part(g.poly([(8, 18), (40, 18), (40, 21.4), (8, 21.4)]), GOLD, "bevel", bevel=1.2, bias=.1)
    for x in (14, 24, 34):
        g.part(g.ell(x, 19.8, 1.5), SPIRIT, "round", bias=1, shadow=False)
    for s in (-1, 1):
        g.part(g.limb([(24 + s * 14, 21), (24 + s * 15, 27), (24 + s * 9, 32)], [2.6, 2.4, 1.6]), IRON, "round", bias=.4)


def kingdom_rubble(g, f, v):
    rnd = random.Random(4 + v * 3)
    for k in range(9):
        x, y = 8 + (k * 11 + v * 6) % 33, 11 + (k * 17 + v * 9) % 28
        q = 3 + rnd.random() * 3.6
        a = rnd.random() * 60
        P = along(x, y, a)
        g.part(g.poly([P(-q, -q * 1.2), P(q * .9, -q), P(q, q * 1.1), P(-q * .8, q)]), KINGSTONE, "bevel", bevel=1.6, bias=.4 - rnd.random() * .5)
    g.part(g.poly([(20, 21), (30, 18), (33, 25), (24, 29)]), VIOLET, "bevel", bevel=1.4, bias=.3)
    g.stroke([(23, 24), (26, 22), (29, 24)], "#f0bc44", smooth=False)
    if v:
        g.part(g.limb([(10, 36), (24, 33)], [2.6, 1.4], smooth=False), STEEL, "bevel", bevel=1, bias=.3)
        g.part(g.limb([(12, 32), (13, 39)], 2, smooth=False), GOLD, "round", bias=.2)


# ------------------------------------------------------------------------------------------------
# the Golden Hive


def giant_flower(g, f, v):
    m, c = ((WHITE, YELLOW), (PINK, YELLOW), (AZURE, ORANGE))[v]
    w = (0, .8, 0, -.8)[f]
    g.part(g.limb([(24, 47), (22, 37), (24 + w, 24)], [4.6, 4, 3.6]), LEAF, "round", bias=0)
    for s in (-1, 1):
        P = along(23, 43, s * 58)
        g.part(g.poly([P(0, 0), P(6, -5), P(17, -1), P(8, 3.6)], smooth=True), LEAF, "bevel", bevel=2, bias=.3 - .4 * (s > 0))
        g.crease([P(1, 0), P(14, -1)], 1, smooth=False)
    cx, cy = 24 + w, 17
    for ring, (n, r, q, b) in enumerate(((8, 11, 6.2, -.4), (8, 9, 5.4, .3))):
        for k in range(n):
            P = along(cx, cy, k * 45 + ring * 22.5)
            g.part(g.poly([P(2, -q * .4), P(r, -q * .62), P(r + 5, 0), P(r, q * .62), P(2, q * .4)], smooth=True), m, "bevel", bevel=2, bias=b)
    g.part(g.ell(cx, cy, 6.4), c, "round", bias=.2)
    for k in range(8):
        g.px(*along(cx, cy, k * 45 + 10)(3.6, 0), "#92600e")


def sunflower(g, f, v):
    w = (0, .8, 0, -.8)[f]
    g.part(g.limb([(24, 47), (26, 36), (24 + w, 22)], [5, 4.2, 4]), LEAF, "round", bias=0)
    for s, y in ((-1, 41), (1, 36)):
        P = along(25, y, s * 62)
        g.part(g.poly([P(0, 0), P(6, -6), P(16, -1), P(7, 4)], smooth=True), LEAF, "bevel", bevel=2, bias=.3 - .4 * (s > 0))
        g.crease([P(1, 0), P(13, -1)], 1, smooth=False)
    cx, cy = 24 + w, 16
    for ring, (r, b, m) in enumerate(((15.4, -.3, ORANGE), (14, .4, YELLOW))):
        for k in range(13):
            P = along(cx, cy, k * 360 / 13 + ring * 14 + v * 7)
            g.part(g.poly([P(5, -2.6), P(10, -2.8), P(r, 0), P(10, 2.8), P(5, 2.6)]), m, "bevel", bevel=1.4, bias=b)
    g.part(g.ell(cx, cy, 8), BARK, "round", bias=.4)
    for k in range(18):
        P = along(cx, cy, k * 137.5)
        g.px(*P(1.6 + math.sqrt(k) * 1.4, 0), "#987460" if k % 2 else "#d8a01c")
    if v:
        g.part(g.ell(cx + 3, cy + 1, 3, 2.2, 20), YELLOW, "round", bias=.3)
        g.dots([(cx + 2, cy), (cx + 2, cy + 1), (cx + 4, cy + 1), (cx + 4, cy + 2)], "#20160c")
        g.dots([(cx + 1, cy - 3), (cx + 2, cy - 3), (cx + 4, cy - 2)], "#ffffff")


def small_hive(g, f, v):
    g.part(g.limb([(24, 47), (24, 38)], [7, 6], smooth=False), WOOD, "round", bias=0)
    plinth(g, 13, 35, 47, WOOD, 4, False)
    for k, (y, rx) in enumerate(((36, 13.6), (30, 16), (24, 16), (18, 13.6), (12.4, 10), (7.6, 6))):
        g.part(g.ell(24, y, rx, 4.8), HONEY, "round", bias=(-.4, -.1, .1, .2, .3, .4)[k])
        g.crease([(24 - rx * .7, y + 1), (24, y + 2.6), (24 + rx * .7, y + 1)], -1)
    g.part(g.ell(24, 28, 5, 4.8), BARK, "round", bias=.2)
    g.part(g.ell(24, 28, 3.4), DARK, "flat", bias=-1, shadow=False)
    g.part(g.limb([(33, 26), (34, 33), (33, 39 + f % 2)], [3.4, 3, 2.4]), HONEY, "round", bias=.8)
    bees = (((9, 12), (39, 18), (13, 36)), ((11, 9), (41, 15), (10, 34)), ((13, 11), (40, 12), (9, 37)), ((11, 14), (37, 15), (12, 39)))[f]
    for x, y in bees:
        g.part(g.ell(x, y, 2.4, 1.9), YELLOW, "round", bias=.4)
        g.dots([(x, y - 1), (x, y), (x, y + 1)], "#20160c")
        g.dots([(x - 1, y - 3), (x + 1, y - 3)], "#ffffff")


def clover_bush(g, f, v):
    rnd = random.Random(6 + v)
    pts = sorted(((7 + (k * 13 + v * 5) % 35, 24 + (k * 7) % 18) for k in range(15)), key=lambda q: q[1])
    g.part(g.ell(24, 40, 19, 6), LEAF, "round", bias=-1)
    for k, (x, y) in enumerate(pts):
        g.stroke([(x, y), (24 + (x - 24) * .7, 45)], "#2c7430", smooth=False)
        n = 4 if k == 7 else 3
        for b in range(n):
            P = along(x, y, b * 360 / n + rnd.random() * 20)
            g.part(g.ell(*P(3.2, 0), 3, 2.8), LEAF, "round", bias=.2 + (n == 4) * .8 - (x > 30) * .3 + (y < 30) * .2, line=b == 0, shadow=False)
        g.px(x, y, "#e0ffb0")
        if k % 5 == 1 + v % 2:
            for q in range(5):
                g.part(g.ell(*along(x + 2, y - 7, q * 72)(1.7, 0), 1.5), (PINK, WHITE)[v % 2], "round", bias=.4, line=q == 0, shadow=False)


def bridge_fence(g, f, v):
    """Rope and rail along a bridge: it runs on into the next."""
    for y, w in ((20, 4.4), (33, 4)):
        g.part(g.limb([(-2, y), (50, y)], w, smooth=False), WOOD, "round", bias=.1)
        g.crease([(0, y), (47, y)], -1, smooth=False)
    g.part(g.limb([(-2, 12), (10, 16), (24, 9)], 2.2), CLOTH, "round", bias=0)
    g.part(g.limb([(24, 9), (38, 16), (50, 12)], 2.2), CLOTH, "round", bias=-.1)
    g.part(g.poly([(19.6, 6), (28.4, 6), (28.8, 47), (19.2, 47)]), WOOD, "round", bias=.2)
    g.part(g.poly([(18, 3), (30, 3), (31, 7.4), (17, 7.4)]), IRON, "bevel", bevel=1.4, bias=.5)
    for y in (13, 24):
        for k in range(2):
            g.part(g.limb([(19, y + k * 2.4), (29, y + 1 + k * 2.4)], 2, smooth=False), CLOTH, "round", bias=.2 - k * .3, shadow=False)
    g.crease([(22, 28), (22, 42)], -1, smooth=False); g.crease([(26, 30), (26, 45)], -1, smooth=False)


# ------------------------------------------------------------------------------------------------
# the Thieves' Bazaar


def bazaar_tent(g, f, v):
    a, b = ((PLUM, GOLD), (TEAL, CLOTH))[v]
    top = (24, 6)
    n = 6
    for k in range(n):
        x0, x1 = 2 + 44 * k / n, 2 + 44 * (k + 1) / n
        g.part(g.poly([top, (24 + (x0 - 24) * .62, 24), (x0, 43), (x1, 43), (24 + (x1 - 24) * .62, 24)]), (a, b)[k % 2], "bevel", bevel=1.8, bias=.5 - k * .22)
    g.part(g.poly([(24, 22), (31, 45), (17, 45)]), DARK, "flat", bias=-.4)
    g.part(g.poly([(24, 20), (18, 34), (13, 45), (19, 45), (22, 34)]), a, "bevel", bevel=1.6, bias=.8)
    g.part(g.poly([(24, 20), (30, 34), (35, 45), (29, 45), (26, 34)]), a, "bevel", bevel=1.6, bias=.1)
    g.part(g.ell(24, 40, 3, 2.4), FIRE, "round", bias=1, shadow=False)
    for k in range(n):      # the valance
        x = 2 + 44 * (k + .5) / n
        xx = 24 + (x - 24) * .74
        g.part(g.poly([(xx - 3.4, 27), (xx + 3.4, 27), (xx, 31.4)]), GOLD, "bevel", bevel=1, bias=.4 - k * .14)
    g.part(g.limb([(24, 8), (24, 1)], 1.8, smooth=False), GOLD, "round", bias=.4)
    w = (0, 1, 0, -1)[f]
    g.part(g.poly([(24, 1), (34, 3 + w), (31, 5 + w), (35, 7.4 + w), (24, 7)]), RED, "bevel", bevel=1.2, bias=.4)
    for x in (3, 45):
        g.part(g.limb([(x, 41), (x, 47)], 2, smooth=False), WOOD, "round", bias=.4)


def coin_pile(g, f, v):
    g.part(g.ell(24, 29, 17, 9), BRONZE, "round", bias=-.4)
    _heap(g, 21 + v, 52, 7, 41, 19, 39, 3)
    g.part(g.ell(25, 23, 6, 3.6), GOLD, "bevel", bevel=1.4, bias=.8)
    for x, y in ((7, 14), (40, 13), (42, 38), (6, 39)):
        g.part(g.ell(x + v, y, 2.8, 2), GOLD, "bevel", bevel=1, bias=.6)
    g.part(g.poly([(14, 25), (17, 21), (20, 25), (17, 29)]), (RUBY, JADE)[v], "bevel", bevel=1.4, bias=.6)
    glint(g, 31, 25, 2)


def loot_chest(g, f, v):
    """Its lid's up; somebody's been, or wants you to think so."""
    g.part(g.poly([(8, 20), (9, 10), (16, 4), (34, 4), (40, 10), (41, 20)]), WOOD, "bevel", bevel=2.4, bias=-.3)
    g.part(g.poly([(11, 19), (12, 11), (18, 7), (31, 7), (36, 11), (37.4, 19)]), DARK, "flat", bias=0)
    for x in (13, 33):
        g.part(g.poly([(x, 5), (x + 3.4, 5), (x + 3.4, 20), (x, 20)]), GOLD, "bevel", bevel=1, bias=-.1)
    _heap(g, 9, 44, 9, 40, 15, 28, 2.8)
    for x, y, m in ((17, 19, RUBY), (30, 18, AZURE)):
        g.part(g.poly([(x - 3, y), (x, y - 3), (x + 3, y), (x, y + 3)]), m, "bevel", bevel=1.2, bias=.7)
    g.part(g.poly([(24, 20), (34, 16), (36, 18), (27, 23)]), STEEL, "bevel", bevel=1, bias=.6)
    g.part(g.poly([(6, 24), (42, 24), (41, 46), (7, 46)]), WOOD, "bevel", bevel=2.4, bias=.2)
    for y in (31, 38):
        g.crease([(8, y), (40, y)], -1, smooth=False)
    for x in (11, 33):
        g.part(g.poly([(x, 23), (x + 4, 23), (x + 4, 46.6), (x, 46.6)]), GOLD, "bevel", bevel=1.2, bias=.2)
        for y in (26, 42):
            g.px(x + 2, y, "#2a1406")
    g.part(g.poly([(5.4, 22), (42.6, 22), (42.6, 26), (5.4, 26)]), GOLD, "bevel", bevel=1.2, bias=.4)
    g.part(g.poly([(20, 24), (28, 24), (28, 33), (24, 36), (20, 33)]), GOLD, "bevel", bevel=1.4, bias=.6)
    g.dots([(24, 28), (24, 29), (24, 30), (23, 28)], "#140a04")
    glint(g, *((14, 16), (27, 14), (36, 20), (22, 18))[f], 2)


def gilded_urn(g, f, v):
    m = (TEAL, CRIMSON)[v]
    body = [(19, 17), (29, 17), (37, 24), (37.6, 31), (30, 42), (18, 42), (10.4, 31), (11, 24)]
    for s in (-1, 1):
        g.part(g.limb([(24 + s * 5, 14), (24 + s * 15, 13), (24 + s * 14, 24)], [2.6, 3, 2.4]), GOLD, "round", bias=.3 - .4 * (s > 0))
    g.part(g.poly([(17, 41), (31, 41), (34, 47), (14, 47)]), GOLD, "bevel", bevel=1.6, bias=.1)
    g.part(g.poly(body, smooth=True), GOLD, "round", bias=.1)
    g.part(g.poly([(9, 25), (39, 25), (39, 33), (9, 33)]) & g.poly(body, smooth=True), m, "round", bias=.4)
    for x in (15, 21, 27, 33):
        g.part(g.poly([(x - 2.4, 29), (x, 26), (x + 2.4, 29), (x, 32)]), GOLD, "bevel", bevel=.9, bias=.6, shadow=False)
    g.part(g.poly([(20, 9), (28, 9), (29, 17), (19, 17)]), GOLD, "round", bias=0)
    g.part(g.ell(24, 8, 8, 3), GOLD, "round", bias=.6)
    g.part(g.ell(24, 7.6, 5, 1.6), DARK, "flat", bias=-.6, line=False, shadow=False)
    g.dots([(15, 21), (14, 22), (14, 23)], "#ffffff")


# ------------------------------------------------------------------------------------------------
# the Starfall Crater


def star_shard(g, f, v):
    """A piece of a star, still lit, standing in the hole it made."""
    g.part(g.ell(24, 43, 21, 4), NIGHT, "round", bias=-.6)
    sets = (((13, 42, -40, 15, 7), (36, 42, 40, 15, 7), (30, 42, 18, 27, 9), (22, 43, -8, 38, 14)), ((12, 42, -28, 20, 8), (35, 42, 24, 24, 8), (26, 43, 4, 39, 14)))[v]
    cluster(g, sets, AZURE, AMETHYST)
    P = along(*((22, 43), (26, 43))[v], (-8, 4)[v])
    b = (.6, 1.2, 1.8, 1.2)[f]
    g.part(g.poly([P(8, -2.6), P(20, -3), P(30, 0), P(20, 3), P(8, 2.6)]), WHITE, "round", bias=b, line=False, shadow=False)
    rubble(g, 6, 42, 47, NIGHT, 3 + v, 7, 3.2)
    for k, (x, y) in enumerate(((8, 18), (39, 12), (41, 26), (10, 30))):
        if (k + f) % 4 < 2:
            glint(g, x, y, 1 + (k + f) % 2, "#d0f0ff")


def meteor_rock(g, f, v):
    pts = [(4, 40), (3, 29), (10, 17), (21, 10), (33, 11), (43, 21), (45, 34), (40, 44), (12, 46)] if v == 0 else [(5, 42), (6, 26), (15, 20), (19, 8), (31, 6), (37, 16), (44, 28), (43, 41), (32, 46), (13, 46)]
    g.part(g.ell(24, 44, 22, 3), NIGHT, "round", bias=-1)
    rock(g, pts, OBSIDIAN, (), 7, .3)
    for x, y, r in ((15, 24, 4.4), (30, 18, 3.4), (36, 32, 4), (20, 38, 3.2)):
        g.part(g.ell(x, y, r, r * .8), OBSIDIAN, "flat", bias=-1.6, line=False, shadow=False)
        g.crease([(x - r * .8, y + r * .5), (x, y + r * .9), (x + r * .8, y + r * .4)], 2)
    c = ("#fc7c14", "#ffbc34", "#fff08c", "#ffbc34")[f]
    for q in ([(24, 13), (25, 20), (22, 27), (27, 32), (25, 40)], [(27, 32), (32, 36), (31, 42)], [(22, 27), (14, 31), (9, 37)]):
        g.stroke(q, c, smooth=False)
        g.stroke([(x + 1, y) for x, y in q], "#d03c08", smooth=False)


def stardust(g, f, v):
    rnd = random.Random(5 + v * 4)
    for k in range(15):
        x, y = 5 + rnd.random() * 38, 5 + rnd.random() * 38
        c = ("#7cc8ff", "#f0dcff", "#ffffff", "#ffe89c")[k % 4]
        if k % 4 == f:
            glint(g, x, y, 3, c); g.px(x, y, "#ffffff")
        else:
            g.dots([(x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1)] if k % 3 == 0 else [(x, y), (x + 1, y)], c)
    for x, y, r, m in ((15 + v * 8, 17, 5, AZURE), (32 - v * 6, 31, 6, AMETHYST)):
        g.part(g.poly([along(x, y, 20 + k * 36)(r if k % 2 == 0 else r * .44, 0) for k in range(10)]), m, "bevel", bevel=1.6, bias=.5)
        g.px(x, y, "#ffffff")


def astral_spire(g, f, v):
    """A needle of night rock with a ring of its own."""
    y = (0, -.8, -1.4, -.8)[f]
    g.part(g.ring(24, 21 + y, 17, 3, ry=5, a0=180, a1=360), GOLD, "round", bias=-.5)
    g.part(g.poly([(24, 1), (30, 14), (32, 30), (35, 46), (13, 46), (16, 30), (18, 14)]), NIGHT, "flat", bias=.6)
    g.part(g.poly([(24, 1), (30, 14), (32, 30), (35, 46), (24, 46)]), NIGHT, "flat", bias=-.9, line=False, shadow=False)
    g.stroke([(24, 3), (24, 45)], "#ccd8ff", smooth=False)
    stars = ((21, 14), (27, 19), (19, 28), (28, 33), (20, 38), (26, 41))
    for k in range(len(stars) - 1):
        g.stroke([stars[k], stars[k + 1]], "#46549c", smooth=False)
    for k, (x, yy) in enumerate(stars):
        g.dots([(x, yy), (x + 1, yy)], "#ffffff" if (k + f) % 3 else "#ffe89c")
    g.part(g.ring(24, 21 + y, 17, 3, ry=5, a0=0, a1=180), GOLD, "round", bias=.5)
    a = f * 90 + 20
    for q in (a, a + 180):
        x, yy = 24 + math.cos(math.radians(q)) * 17, 21 + y + math.sin(math.radians(q)) * 5
        if math.sin(math.radians(q)) > -.1:
            g.part(g.ell(x, yy, 3), AZURE, "round", bias=.7)
    rubble(g, 7, 41, 47.4, NIGHT, 8, 7, 3)


# ------------------------------------------------------------------------------------------------
# the Blightwood


def _mushroom(g, x, y, h, r, cap, spots, stem=MUSH, lean=0.0, gills=True, seed=1):
    tx, ty = x + lean, y - h
    g.part(g.limb([(x, y), (x + lean * .3, y - h * .5), (tx, ty)], [r * .56, r * .4, r * .44]), stem, "round", bias=.1)
    if gills:
        g.part(g.ell(tx, ty + r * .1, r * .84, r * .3), stem, "round", bias=-.9)
        for k in range(-3, 4):
            g.crease([(tx + k * r * .1, ty - r * .1), (tx + k * r * .24, ty + r * .32)], 1, smooth=False)
    g.part(g.poly([(tx - r, ty + r * .12), (tx - r * .84, ty - r * .44), (tx - r * .36, ty - r * .8), (tx + r * .36, ty - r * .8), (tx + r * .84, ty - r * .44), (tx + r, ty + r * .12), (tx + r * .5, ty - r * .04), (tx - r * .5, ty - r * .04)], smooth=True), cap, "round", bias=.15)
    rnd = random.Random(seed)
    for k in range(5):
        a = -66 + k * 33
        px, py = tx + math.sin(math.radians(a)) * r * .7, ty - r * .34 - math.cos(math.radians(a)) * r * .2 + (k % 2) * r * .22
        q = r * (.1 + rnd.random() * .08)
        g.part(g.ell(px, py, q * 1.2, q), spots, "round", bias=.7, shadow=False)


def giant_toadstool(g, f, v):
    if v == 0:
        _mushroom(g, 38, 46, 13, 7.4, ROT, TOXIC, MUSH, 2, True, 3)
        _mushroom(g, 23, 46, 27, 20, ROT, TOXIC, MUSH, 0, True, 1)
        _mushroom(g, 9, 46, 8, 5.4, ROT, TOXIC, MUSH, -1, False, 5)
    else:
        _mushroom(g, 10, 46, 17, 8, TOXIC, MUSH, MUSH, -2, True, 3)
        _mushroom(g, 26, 46, 26, 19, CRIMSON, MUSH, MUSH, 1, True, 2)
    for x in (16, 31):
        blades(g, x, 47, ((-20, 6, 1.8, 0), (0, 8, 1.8, 1), (18, 6, 1.8, 0)), MOSS, .1)


def blight_puffball(g, f, v):
    q = (0, .6, 1.2, .6)[f]
    g.part(g.ell(24, 44, 15, 3), MOSS, "round", bias=-.8)
    g.part(g.ell(24, 30 - q * .5, 15 + q, 14.6 + q), TOXIC, "round", bias=-.1)
    for k, (x, y, r) in enumerate(((17, 24, 3), (27, 21, 2.4), (32, 30, 3), (22, 34, 2.6), (13, 33, 2.2), (30, 39, 2.2))):
        g.part(g.ell(x, y, r, r * .9), ROT, "round", bias=.4)
        g.px(x - 1, y - 1, "#ffffff")
    g.part(g.ell(24, 15.6 - q, 4, 1.8), DARK, "flat", bias=0)
    for k in range(4):
        y = 13 - (k * 4 + f * 3) % 13
        g.dots([(21 + (k * 3) % 8, y), (22 + (k * 3) % 8, y)], ("#e8ff9c", "#c46cd0")[k % 2])
    if v:
        g.part(g.ell(39, 41, 5.4, 5), TOXIC, "round", bias=-.1)
        g.part(g.ell(39, 40, 1.6), ROT, "round", bias=.4)


def rot_stump(g, f, v):
    g.part(g.poly([(9, 22), (39, 22), (39, 36), (46, 45), (36, 44), (30, 47), (22, 45), (13, 47), (10, 43), (2, 45), (9, 36)]), BARK, "round", bias=.1)
    for x in (14, 20, 28, 34):
        g.crease([(x, 25), (x + (x - 24) * .2, 42)], -1, smooth=False)
    g.part(g.ell(24, 21, 15.6, 6), WOOD, "bevel", bevel=1.4, bias=.4)
    for r in (11, 7, 3.4):
        g.crease([(24 + math.cos(math.radians(a)) * r, 21 + math.sin(math.radians(a)) * r * .36) for a in range(0, 361, 20)], -1, smooth=False)
    if v == 0:
        g.part(g.ell(24, 21, 6, 2.4), DARK, "flat", bias=-1, shadow=False)
        g.part(g.limb([(24, 21), (28, 14), (24, 9)], [3, 2.4, 1]), TOXIC, "round", bias=.4)
    for x, y, r in ((12, 31, 5), (15, 37, 4.4), (36, 29, 4.4)):
        g.part(g.poly([(x - r, y), (x, y - r * .5), (x + r, y), (x, y + r * .5)], smooth=True), ORANGE if v else ROT, "round", bias=.4)
        g.crease([(x - r * .7, y + 1), (x + r * .7, y + 1)], -2)
    _mushroom(g, 33, 22, 8, 5, ROT, TOXIC, MUSH, 1, False, 4)
    for x in (18, 27):
        g.part(g.limb([(x, 26), (x + 1, 33), (x, 38)], [3, 2.4, 1]), TOXIC, "round", bias=.1)


def spore_patch(g, f, v):
    rnd = random.Random(7 + v)
    for k in range(4):
        x, y, r = 13 + (k * 19 + v * 6) % 24, 14 + (k * 13) % 22, 6 + rnd.random() * 3
        g.part(g.ell(x, y, r, r * .8), ROT if k % 2 else MOSS, "round", bias=-.5)
    for k in range(12):
        x, y = 6 + (k * 17 + v * 9) % 37, 7 + (k * 11 + v * 4) % 34
        r = 1.6 + rnd.random() * 1.8
        g.part(g.ell(x, y, r), (TOXIC, ROT, TOXIC)[k % 3], "round", bias=.5)
        g.px(x - .6, y - .8, "#ffffff")


def glowcap(g, f, v):
    b = (0, .5, 1, .5)[f]
    glow = ramp("#1c3c04", "#58a018", "#98e02c", "#d0ff70", "#f8ffd0", "#ffffff")
    sets = (((14, 46, 19, 9, -2), (35, 46, 14, 8, 2), (25, 46, 30, 12, 1)), ((12, 46, 13, 7, -1), (35, 46, 24, 10, 2), (22, 46, 28, 11, -1)))[v]
    for k, (x, y, h, r, ln) in enumerate(sets):
        g.part(g.limb([(x, y), (x + ln * .2, y - h * .5), (x + ln, y - h)], [r * .5, r * .34, r * .36]), MUSH, "round", bias=.3)
        g.part(g.poly([(x + ln - r, y - h + 2), (x + ln - r * .7, y - h - r * .7), (x + ln, y - h - r * 1.1), (x + ln + r * .7, y - h - r * .7), (x + ln + r, y - h + 2), (x + ln, y - h + .4)], smooth=True), glow, "round", bias=-.1 + b * .9)
        for d in (-.4, .3):
            g.dots([(x + ln + d * r, y - h - r * .3), (x + ln + d * r + 1, y - h - r * .3)], "#ffffff")
    for k in range(3):
        g.px(10 + k * 14, 14 - (f * 3 + k * 5) % 12, "#d0ff70")
    blades(g, 27, 47, ((-24, 7, 1.8, 0), (-6, 9, 1.8, 0), (16, 8, 1.8, 0)), MOSS, .1)


# ------------------------------------------------------------------------------------------------
# the Frozen Barrow


def _snowbank(g, x0, x1, y, h=4.0, seed=1):
    rnd = random.Random(seed)
    n = 5
    top = [(x0 + (x1 - x0) * k / n, y - h * (.3 + rnd.random() * .8) * math.sin(math.pi * (.12 + k / n * .76))) for k in range(n + 1)]
    g.part(g.poly([(x0 - 1, y + 1)] + top + [(x1 + 1, y + 1)], smooth=False), SNOW, "round", bias=.3)


def ice_spire(g, f, v):
    sets = (((12, 44, -30, 20, 9), (37, 44, 28, 22, 9), (31, 45, 12, 31, 11), (17, 45, -12, 32, 11), (24, 45, 0, 43, 14)),
            ((13, 44, -16, 28, 10), (37, 44, 34, 17, 8), (32, 45, 8, 42, 13), (22, 45, -6, 34, 12)))[v]
    cluster(g, sets, ICE, ramp("#0a1c5c", "#1444a0", "#2c78d4", "#6cb8f4", "#c4ecff", "#ffffff"))
    _snowbank(g, 5, 43, 46, 7, 2 + v)
    glint(g, *((20, 12), (28, 22), (15, 28))[f], 2)


def frozen_grave(g, f, v):
    """Whoever's under it, the ice has them too."""
    g.part(g.poly([(12, 46), (11, 18), (15, 10), (24, 6), (33, 10), (37, 18), (36, 46)]), SLATE, "bevel", bevel=3, bias=.3)
    g.part(g.poly([(16, 41), (15.4, 20), (18.6, 13.6), (24, 11), (29.4, 13.6), (32.6, 20), (32, 41)]), ICE, "bevel", bevel=1.6, bias=-.2)
    if v == 0:
        skull(g, 23.4, 23, .7, BONE, "#3ef0ff", None)
        g.crease([(20, 31), (24, 35), (28, 31)], -1, smooth=False)
    else:
        for y in (18, 24, 30):
            g.stroke([(20, y + 3), (20, y), (23, y + 2), (23, y - 1), (27, y + 3), (27, y - 1)], "#dcfaff", smooth=False)
    g.stroke([(18, 16), (17, 26)], "#ffffff", smooth=False); g.stroke([(30, 34), (27, 39)], "#ffffff", smooth=False)
    g.part(g.poly([(10, 19), (13, 9), (24, 3.4), (35, 9), (38, 19), (34, 15), (31, 17), (28, 11), (24, 13), (20, 11), (16, 17), (13, 15)]), SNOW, "bevel", bevel=2, bias=.4)
    for x, y, ln in ((14, 17, 7), (33, 17, 9), (29, 13, 5)):
        crystal(g, x, y, 180, ln, 2.8, ICE, .4)
    _snowbank(g, 5, 43, 46, 7, 4 + v)


def snow_drift(g, f, v):
    g.part(g.poly([(3, 30), (9, 20), (20, 15), (31, 18), (42, 16), (46, 27), (40, 36), (26, 39), (12, 37)], smooth=True), SNOW, "round", bias=0)
    for q in ([(8, 27), (18, 22), (30, 25), (41, 22)], [(10, 33), (22, 30), (36, 32)]):
        g.crease(q, -1); g.crease([(x, y + 1) for x, y in q], 1)
    for k, (x, y) in enumerate(((14, 20), (33, 21), (25, 34), (38, 29))):
        if (k + v) % 2:
            glint(g, x, y, 1, "#ffffff")
    if v:
        g.part(g.limb([(30, 30), (34, 22), (32, 14)], [3, 2.4, 1]), BARK, "round", bias=.1)
        g.part(g.limb([(33, 22), (38, 17)], [2, .9], smooth=False), BARK, "round", bias=.2)


def icicle_cluster(g, f, v):
    items = (((9, 43, -46, 16), (39, 43, 46, 16), (16, 44, -26, 24), (32, 44, 28, 22), (24, 45, 2, 33), (20, 45, -10, 17), (29, 45, 12, 19)),
             ((10, 43, -34, 22), (38, 43, 40, 18), (19, 44, -14, 32), (31, 44, 18, 28), (25, 45, 4, 20)))[v]
    for k, (x, y, a, ln) in enumerate(items):
        P = along(x, y, a)
        g.part(g.limb([P(0, 0), P(ln * .5, 0), P(ln, 0)], [6, 4, .8], smooth=False), ICE, "round", bias=.1 + (k % 2) * .4)
        g.stroke([P(3, -1.4), P(ln * .6, -.6)], "#ffffff", smooth=False)
    _snowbank(g, 7, 41, 46, 5, 6 + v)


def frost_brazier(g, f, v):
    for s in (-1, 0, 1):
        g.part(g.limb([(24 + s * 4, 29), (24 + s * 12, 46)], [3.4, 3], smooth=False), IRON, "round", bias=.4 - .3 * s)
    flame(g, 24, 21, 21, 21, f, COLD, 4, -.2)
    flame(g, 24, 21, 14, 14, f + 1, COLD, 3, .9)
    g.part(g.poly([(9, 19), (39, 19), (35, 28), (29, 32), (19, 32), (13, 28)]), IRON, "round", bias=.4)
    g.part(g.poly([(7.6, 17.6), (40.4, 17.6), (40, 21), (8, 21)]), STEEL, "bevel", bevel=1.2, bias=.1)
    for x, ln in ((11, 8), (17, 5), (29, 6), (36, 9)):
        crystal(g, x, 21, 180, ln, 3, ICE, .4)
    g.part(g.poly([(20, 24), (24, 22), (28, 24), (24, 29)]), ICE, "bevel", bevel=1.2, bias=.7)
    for x in (10, 38):
        g.part(g.ell(x, 46, 4, 1.8), SNOW, "round", bias=.4)


# ------------------------------------------------------------------------------------------------
# the Plaguebound Church and the Haunted Hollow


def torn_prayers(g, f, v):
    for k, (x, y, a, q) in enumerate(((13, 14, -20, 7), (33, 13, 24, 7.4), (24, 26, 8, 8.4), (11, 35, 38, 6.4), (36, 35, -30, 7))):
        P = along(x, y, a + v * 40)
        g.part(g.poly([P(-q, -q * .72), P(q * .5, -q * .76), P(q, -q * .2), P(q * .8, q * .74), P(-q * .4, q * .66), P(-q * .7, q * .8)]), CLOTH, "bevel", bevel=1, bias=.7 - .2 * (k % 2))
        for u in (-.4, 0, .4):
            g.stroke([P(u * q, -q * .5), P(u * q, q * (.4 - (k + u) % 1 * .5))], "#5c5458", smooth=False)
        if k in (1, 2):
            g.stroke([P(q * .5, -q * .5), P(q * .5, -q * .1)], "#a41c24", smooth=False)
    g.part(g.ell(29, 30, 3), CRIMSON, "round", bias=.5)
    g.px(28, 29, "#ffc4cc")


def plague_weed(g, f, v):
    for k, (a, ln, b) in enumerate(((-52, 23, 7), (50, 24, -7), (-26, 32, 5), (28, 30, -5), (0, 39, 2))):
        ln -= v * (k * 3 % 7)
        P = along(24, 46, a)
        g.part(g.limb([P(0, 0), P(ln * .5, b * .6), P(ln, b)], [3.2, 2.6, 2]), MOSS, "round", bias=-.1)
        for u, s in ((.34, 1), (.56, -1), (.74, 1)):
            Q = along(*P(ln * u, b * u), a + s * 58)
            g.part(g.poly([Q(0, 0), Q(4, -2.2), Q(8.4, 0), Q(4, 2.2)]), CHURCH if k % 2 else MOSS, "bevel", bevel=1.2, bias=.3 - .3 * (s > 0), shadow=False)
        x, y = P(ln, b)
        g.part(g.ell(x, y, 4.2, 4), TOXIC, "round", bias=.1)
        g.part(g.ell(x, y, 1.7, 2), CRIMSON, "round", bias=.3, shadow=False)
        g.px(x - 2, y - 2, "#ffffff")


def blown_leaves(g, f, v):
    ms = (RED, ORANGE, YELLOW, BRONZE)
    rnd = random.Random(3 + v * 5)
    for k in range(15):
        x, y = 6 + (k * 17 + v * 11) % 36, 6 + (k * 13 + v * 5) % 36
        P = along(x, y, rnd.random() * 360)
        q = 4 + rnd.random() * 2
        if k % 3 == 0:          # a maple's
            g.part(g.poly([P(-q, 0), P(-q * .3, -q * .5), P(-q * .4, -q), P(q * .2, -q * .6), P(q * 1.1, 0), P(q * .2, q * .6), P(-q * .4, q), P(-q * .3, q * .5)]), ms[k % 4], "bevel", bevel=1.2, bias=.4)
        else:
            g.part(g.poly([P(-q, 0), P(0, -q * .5), P(q, 0), P(0, q * .5)], smooth=True), ms[k % 4], "bevel", bevel=1.2, bias=.3)
        g.crease([P(-q, 0), P(q * .7, 0)], -1, smooth=False)


def spilt_candy(g, f, v):
    if v == 0:      # the bag it fell from
        g.part(g.poly([(4, 14), (17, 9), (22, 15), (20, 24), (8, 27), (3, 22)]), ORANGE, "bevel", bevel=2.4, bias=.1)
        g.dots([(9, 16), (10, 15), (14, 15), (15, 14)], "#2a0c04"); g.stroke([(9, 21), (12, 20), (15, 21), (17, 18)], "#2a0c04", smooth=False)
    items = ((29, 14, 0), (38, 23, 1), (26, 26, 2), (14, 34, 1), (35, 36, 0), (23, 39, 3), (41, 12, 3), (8, 40, 2))
    for k, (x, y, kind) in enumerate(items):
        x, y = (x, y) if v == 0 else (47 - x, y)
        m = (RUBY, AZURE, JADE, AMETHYST)[(k + v) % 4]
        if kind == 0:
            for s in (-1, 1):
                g.part(g.poly([(x + s * 3, y), (x + s * 7.4, y - 3), (x + s * 7.4, y + 3)]), m, "bevel", bevel=1, bias=.5)
            g.part(g.ell(x, y, 4), m, "round", bias=.3)
        elif kind == 1:         # a lolly
            g.part(g.limb([(x + 2, y + 2), (x + 8, y + 8)], 1.8, smooth=False), CLOTH, "round", bias=.6)
            g.part(g.ell(x, y, 5), m, "round", bias=.3)
            g.stroke([(x - 2, y), (x, y - 2), (x + 2, y), (x, y + 2)], "#ffffff", smooth=False)
        elif kind == 2:         # candy corn
            g.part(g.poly([(x - 4, y + 4), (x + 4, y + 4), (x, y - 5)]), YELLOW, "bevel", bevel=1.4, bias=.3)
            g.part(g.poly([(x - 2.8, y + 1), (x + 2.8, y + 1), (x, y - 5)]), ORANGE, "flat", bias=.6, line=False, shadow=False)
            g.part(g.poly([(x - 1.2, y - 2), (x + 1.2, y - 2), (x, y - 5)]), WHITE, "flat", bias=1, line=False, shadow=False)
        else:
            g.part(g.ell(x, y, 3.2, 2.6), m, "round", bias=.4)
        g.px(x - 1, y - 2, "#ffffff")


# ------------------------------------------------------------------------------------------------
# the Primeval Jungle


def fern_patch(g, f, v):
    w = (0, 1.2, 0, -1.2)[f]
    for k, (a, ln, b) in enumerate(((-78, 22, 6), (78, 22, -6), (-52, 30, 7), (54, 29, -7), (-24, 36, 5), (26, 35, -5), (2, 41, 1))):
        ln -= v * (k * 5 % 6)
        P = along(24, 46, a + w * (1 if k % 2 else .5))
        m = (JADE, LEAF)[k % 2]
        for i in range(8, 0, -1):
            u = i / 9
            q = (1 - u) * 7.4 + 1.8
            x, y = P(ln * u, b * u * u * 1.4)
            for s in (-1, 1):
                Q = along(x, y, a + s * 62 - b * u * 2)
                g.part(g.poly([Q(0, -1), Q(q * .5, -1.6), Q(q, .4), Q(q * .5, 1.2), Q(0, 1)]), m, "flat", bias=(.8 if s < 0 else -.4) - .3 * (k < 2), line=False, shadow=False)
        g.part(g.limb([P(0, 0), P(ln * .5, b * .35), P(ln, b * 1.4)], [2.6, 1.8, .8]), LEAF, "round", bias=.6, shadow=False)
    if v:
        for x, y in ((17, 42), (31, 41), (24, 38)):
            g.part(g.ell(x, y, 2.6), RED, "round", bias=.4)
            g.px(x - 1, y - 1, "#ffffff")


def old_footprint(g, f, v):
    """Three toes and a heel, and the rain's been in it since."""
    mud = ramp("#140e06", "#2c2010", "#4a381e", "#6c5430", "#94784a", "#c8b080")
    toes = ((-34, 20, 8), (0, 24, 9), (34, 20, 8))
    for a, ln, w in toes:
        P = along(24, 30, a)
        g.part(g.limb([P(0, 0), P(ln * .7, 0), P(ln + 1, 0)], [w + 5, w + 4, 4]), mud, "round", bias=.3, line=False, shadow=False)
    g.part(g.ell(24, 33, 13.4, 11), mud, "round", bias=.3, line=False, shadow=False)
    for a, ln, w in toes:
        P = along(24, 30, a)
        g.part(g.limb([P(0, 0), P(ln * .66, 0), P(ln - 1, 0)], [w, w - 1, 1.6]), mud, "flat", bias=-1.8, line=False, shadow=False)
    g.part(g.ell(24, 33, 9.6, 7.6), mud, "flat", bias=-1.8, line=False, shadow=False)
    g.part(g.ell(24, 34, 7, 5), TEAL if v == 0 else MOSS, "flat", bias=-.4, line=False, shadow=False)
    g.stroke([(19, 33), (23, 31.6), (28, 32)], "#7ce4c8" if v == 0 else "#a8ba5c")
    for x, y in ((9, 40), (39, 38), (12, 26)):
        blades(g, x, y + 4, ((-20, 6, 1.8, 0), (4, 8, 1.8, 0), (22, 6, 1.8, 0)), LEAF, .1)


# ------------------------------------------------------------------------------------------------
# the camps


def ale_keg(g, f, v):
    """On its side, tapped, and dripping."""
    for x in (12, 36):
        g.part(g.poly([(x - 5, 47), (x - 3, 38), (x + 3, 38), (x + 5, 47)]), WOOD, "bevel", bevel=1.4, bias=-.4)
    g.part(g.ell(24, 24, 20, 18.6), WOOD, "round", bias=-.4)
    g.part(g.ring(24, 24, 18.4, 3.6, ry=17), IRON, "round", bias=.4)
    g.part(g.ell(24, 24, 15.8, 14.6), WOOD, "bevel", bevel=2, bias=.2)
    for x in (14, 19, 29, 34):
        g.crease([(x, 24 - 14 + abs(x - 24) * .5), (x, 24 + 14 - abs(x - 24) * .5)], -1, smooth=False)
    if v == 0:
        g.part(g.poly([along(24, 18, k * 36)(5.4 if k % 2 == 0 else 2.6, 0) for k in range(10)]), RED, "flat", bias=.2)
    else:
        skull(g, 23.4, 18, .66, BONE, None, None)
    g.part(g.limb([(24, 30), (24, 36)], [4, 3.4], smooth=False), GOLD, "round", bias=.4)
    g.part(g.limb([(20, 29), (28, 29)], 2.4, smooth=False), GOLD, "round", bias=.6)
    y = 38 + (0, 2, 4, 6)[f]
    g.dots([(24, y), (24, y + 1)], "#f4bc48")
    g.part(g.ell(24, 46, 6, 1.6), HONEY, "round", bias=.2)


def gnawed_bones(g, f, v):
    for k, (x, y, a, ln) in enumerate(((14, 15, 58, 16), (33, 17, 128, 15), (24, 28, 92, 20), (13, 36, 28, 12), (36, 35, 156, 13))):
        _longbone(g, x, y, a + v * 33, ln, 3.2, BONE, .1)
        P = along(x, y, a + v * 33)
        g.crease([P(-2, -1.4), P(-1, 1.4)], -2, smooth=False); g.crease([P(2, -1.4), P(3, 1.4)], -2, smooth=False)
        if k % 2 == 0:
            g.part(g.ell(*P(ln * .3, 0), 2.4, 2), RED, "round", bias=.1, shadow=False)
    skull(g, 24, 38, .72, BONE, None, None)
    g.dots([(17, 25), (18, 25), (30, 9), (31, 24), (8, 27)], "#841634")


def rebel_banner(g, f, v):
    w = lambda x: math.sin(x * .24 - f * math.pi / 2) * 1.6 * (x - 10) / 34
    g.part(g.poly([(4, 47), (8, 41), (14, 41), (18, 47)]), STONE, "bevel", bevel=1.6, bias=.1)
    g.part(g.limb([(11, 46), (11, 3)], 3.4, smooth=False), WOOD, "round", bias=.3)
    g.part(g.ell(11, 2.6, 2.6), GOLD, "round", bias=.5)
    xs = list(range(12, 45, 4))
    top = [(x, 6 + w(x)) for x in xs]
    bot = [(x + (1 if i % 2 else -1.4), 30 + w(x) - (4 if i % 2 else 0)) for i, x in enumerate(xs)]
    g.part(g.poly(top + [(46, 13 + w(44)), (41, 18 + w(41)), (46, 23 + w(44))] + bot[::-1]), BLUE, "bevel", bevel=2, bias=.1)
    for x in (20, 28, 36):
        g.crease([(x, 8 + w(x)), (x + 1, 26 + w(x))], -1 if (x // 8 + f) % 2 else 1, smooth=False)
    cx, cy = 26, 17 + w(26)
    g.part(g.limb([(cx - 8, cy + 6), (cx + 8, cy - 6)], 3.2, smooth=False), WHITE, "round", bias=.1)
    g.part(g.limb([(cx - 8, cy - 6), (cx + 8, cy + 6)], 3.2, smooth=False), WHITE, "round", bias=.1)
    g.part(g.ell(cx, cy, 3.4), RED, "round", bias=.4)


# ------------------------------------------------------------------------------------------------
# the list

# (looks, frames, seconds a frame) of those with more than two looks, or that move
MOVES = {
    A.cube_crystal: (2, 3, .4), A.floating_cube: (1, 4, .25), A.cube_monolith: (1, 3, .4), A.cube_shards: (3, 1, 0),
    A.dead_tree: (3, 1, 0), A.eye_stalk: (1, 4, .45), A.lost_crystal: (2, 3, .4), A.coral: (3, 1, 0), A.seaweed: (3, 4, .3),
    A.broken_mast: (1, 4, .25), A.withered_shrub: (3, 1, 0),
    bone_brazier: (1, 4, .12), stone_lantern: (2, 3, .2), garden_shrub: (3, 1, 0), toppled_lantern: (1, 1, 0), bamboo: (3, 1, 0),
    ember_vent: (1, 4, .12), dragon_egg: (3, 4, .3), soul_brazier: (1, 4, .12), giant_flower: (3, 4, .3), sunflower: (2, 4, .3),
    small_hive: (1, 4, .16), bridge_fence: (1, 1, 0), bazaar_tent: (2, 4, .2), loot_chest: (1, 4, .3), star_shard: (2, 4, .2),
    meteor_rock: (2, 4, .22), stardust: (3, 4, .25), astral_spire: (1, 4, .2), blight_puffball: (2, 4, .25), glowcap: (2, 4, .3),
    ice_spire: (2, 3, .4), frost_brazier: (1, 4, .12), spore_patch: (3, 1, 0), blown_leaves: (3, 1, 0), kingdom_rubble: (3, 1, 0),
    fern_patch: (2, 4, .3), ale_keg: (2, 4, .2), rebel_banner: (1, 4, .16),
}


def picture(draw, f, v):
    from crucible.forge import Figure
    g = Figure(48, 48)
    draw(g, f, v)
    return g.image()


def _props():
    import inspect
    for mod in (vars(A), globals()):
        for fn in mod.values():
            if inspect.isfunction(fn) and list(inspect.signature(fn).parameters) == ["g", "f", "v"]:
                yield "R2 " + fn.__name__.replace("_", " ").title(), fn


# an object's name -> (what draws it, how many looks, frames, seconds a frame)
PROPS = {name: (fn,) + MOVES.get(fn, (2, 1, 0)) for name, fn in _props()}
