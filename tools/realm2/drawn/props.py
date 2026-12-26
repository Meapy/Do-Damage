"""What stands and lies about Realm 2's lands, at 48x48 (tools/build_realm2.py): each a function that
draws itself on a cell, f its frame and v which of its looks (a land's trees aren't all one tree).
What stands has its foot near y = 46; what lies flat fills the middle. Here are the forms they share
and the first six lands'; props2.py has the rest and PROPS, the list of all."""
import math
import random

from crucible.caedryn import along
from crucible.forge import ramp
from .kit import (BLUE, BONE, BRONZE, CORAL, CRIMSON, CYAN, DARK, FIRE, FLESH, GHOST, GOLD, GREY, IRON, LEAF, LEATHER, MOSS, MUSH, NAVY,
                  ORANGE, PINK, PLUM, RED, SAND, SCLERA, SKY, SPECTRE, STEEL, STONE, TEAL, VIOLET, WHITE, WOOD, YELLOW, CLOTH, crystal, flame)
from .shots import AMETHYST, AZURE, FOAM, INKY, JADE, RUBY, TOXIC, glint, skull

BARK = ramp("#0c0608", "#2a1a1c", "#48302c", "#6c4c40", "#987460", "#c8a890")
DEADWOOD = ramp("#0a070c", "#221a26", "#3c3040", "#5c4c5c", "#887684", "#b8a8b4")
SLATE = ramp("#06080e", "#1c2230", "#343e52", "#546078", "#808ea8", "#bcc8dc")
SANDSTONE = ramp("#2c1a0a", "#744e20", "#ac7e3a", "#d8b066", "#f6dca0", "#fff8dc")


# ------------------------------------------------------------------------------------------------
# the forms


def rubble(g, x0, x1, y, mat, seed=1, n=6, r=3.2):
    """Loose stones round a foot."""
    rnd = random.Random(seed)
    for k in range(n):
        x = x0 + (x1 - x0) * (k + rnd.random() * .7) / n
        q = r * (.55 + rnd.random() * .6)
        yy = y - q * .4 + rnd.random() * 1.6
        g.part(g.poly([(x - q, yy + q * .7), (x - q * .8, yy - q * .3), (x, yy - q * .9), (x + q * .8, yy - q * .4), (x + q, yy + q * .7)]), mat, "bevel", bevel=1.4, bias=.2 - rnd.random() * .4)


def rock(g, pts, mat, seams=(), bevel=5, bias=.1):
    g.part(g.poly(pts), mat, "bevel", bevel=bevel, bias=bias)
    for s in seams:
        g.crease(s, -2, smooth=False)
        g.crease([(x + 1, y + 1) for x, y in s], 1, smooth=False)


def cluster(g, items, mat, deep=None, foot=None, fy=45, seed=2):
    """Crystals out of one root: (x, y, lean, length, width), back ones first."""
    for k, (x, y, a, ln, w) in enumerate(items):
        crystal(g, x, y, a, ln, w, (deep or mat) if k < len(items) // 2 else mat, -.1 + .12 * k)
    if foot:
        rubble(g, 9, 39, fy, foot, seed, 7, 3.6)


def tree(g, seed, mat, x=24.0, h=17.0, w=7.0, spread=34.0, depth=4, lean=0.0, twigs=None, roots=True):
    """A bare tree, grown from a seed; returns the ends of its branches."""
    rnd = random.Random(seed)
    ends = []
    if roots:
        for a, q in ((-70, 10), (68, 10), (-40, 7), (36, 7)):
            P = along(x, 41, 180 + a * -1)
            g.part(g.limb([(x, 40), P(q * .5, 0), P(q, a * .03)], [w * .7, w * .44, 1]), mat, "round", bias=-.1)

    def grow(x, y, a, ln, w, d):
        P = along(x, y, a)
        b = (rnd.random() - .5) * ln * .3
        x1, y1 = P(ln, 0)
        g.part(g.limb([(x, y), P(ln * .5, b), (x1, y1)], [w, w * .84, w * .68]), mat, "round", bias=.05, shadow=False)
        if d == 0 or w < 1.5:
            ends.append((x1, y1, a))
            return
        for s in (-1, 1):
            grow(x1, y1, a + s * spread * (.6 + rnd.random() * .7), ln * (.62 + rnd.random() * .22), w * .64, d - 1)
        if d > 2 and rnd.random() < .7:
            grow(*P(ln * .6, 0), a + rnd.choice((-1, 1)) * (50 + rnd.random() * 20), ln * .5, w * .44, d - 3)

    grow(x, 43, lean, h, w, depth)
    for (y0, y1, dx) in ((40, 32, -1.4), (38, 30, 1.2)):
        g.crease([(x + dx, y0), (x + dx + lean * .1, y1)], -1, smooth=False)
    return ends


def fluted(g, x0, x1, y0, y1, mat, n=4, bias=.1):
    g.part(g.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)]), mat, "round", bias=bias, gain=1.2)
    for k in range(1, n):
        x = x0 + (x1 - x0) * k / n
        g.crease([(x, y0 + 1), (x, y1 - 1)], -1, smooth=False)


def plinth(g, x0, x1, y, mat, h=5.0, step=True, bias=.2):
    if step:
        g.part(g.poly([(x0 - 2.4, y - h * .5), (x1 + 2.4, y - h * .5), (x1 + 3, y), (x0 - 3, y)]), mat, "bevel", bevel=1.4, bias=bias)
        g.part(g.poly([(x0, y - h), (x1, y - h), (x1 + .6, y - h * .5), (x0 - .6, y - h * .5)]), mat, "bevel", bevel=1.2, bias=bias + .2)
    else:
        g.part(g.poly([(x0, y - h), (x1, y - h), (x1 + 1, y), (x0 - 1, y)]), mat, "bevel", bevel=1.6, bias=bias)


def blades(g, x, y, items, mat, bias=0.0):
    """Blades of grass or leaves from one root: (lean, length, width, bend)."""
    for k, (a, ln, w, b) in enumerate(items):
        P = along(x + (k - len(items) / 2) * .7, y, a)
        g.part(g.limb([P(0, 0), P(ln * .55, b * .3), P(ln, b)], [w, w * .8, .7]), mat, "round", bias=bias + (.35 if k % 2 else -.15), shadow=False)


def leafball(g, x, y, r, mat, seed=0, n=9, bias=0.0, squash=.8):
    """A mass of leaves: clumps over clumps, lit from the upper left."""
    rnd = random.Random(seed)
    g.part(g.ell(x, y, r, r * squash), mat, "round", bias=bias - .6)
    pts = []
    for k in range(n):
        a = k * 2.4 + rnd.random()
        q = r * (.3 + .55 * ((k * 7) % n) / n)
        pts.append((x + math.cos(a) * q, y + math.sin(a) * q * squash))
    for px, py in sorted(pts, key=lambda q: -q[1] - q[0] * .3):
        d = ((x - px) + (y - py)) / r
        g.part(g.ell(px, py, r * .42, r * .36), mat, "round", bias=bias + d * .8, shadow=False)


# ------------------------------------------------------------------------------------------------
# the Cubic Expanse


def _iso(g, x, y, r, mat, bias=0.0, h=1.0):
    """A cube standing on a corner's edge: x, y the middle of its top face; r half its width."""
    q = r * .5
    H = r * 1.1 * h
    top = [(x - r, y), (x, y - q), (x + r, y), (x, y + q)]
    g.part(g.poly([(x - r, y), (x, y + q), (x, y + q + H), (x - r, y + H)]), mat, "flat", bias=bias + .2)
    g.part(g.poly([(x + r, y), (x, y + q), (x, y + q + H), (x + r, y + H)]), mat, "flat", bias=bias - 1.3)
    g.part(g.poly(top), mat, "flat", bias=bias + 1.7)
    g.stroke([(x - r + 1, y), (x, y + q), (x + r - 1, y)], tuple(mat[-1]), smooth=False)


def cube_crystal(g, f, v):
    sets = (((15, 42, -34, 21, 9), (33, 42, 32, 22, 9), (20, 43, -14, 32, 11), (29, 43, 12, 28, 10), (24, 44, -2, 40, 13)),
            ((13, 43, -26, 26, 9), (34, 42, 40, 18, 9), (31, 43, 16, 36, 11), (18, 43, -6, 30, 11), (25, 44, 6, 26, 12)))[v]
    cluster(g, sets, CYAN, AZURE)
    for x, y, r in ((9, 40, 4.4), (38, 40, 4), (24, 41, 4.6)):
        _iso(g, x, y, r, BLUE, -.2, .9)
    glint(g, *((24, 14), (20, 22), (30, 24))[f], 2)


def floating_cube(g, f, v):
    y = (0, -1.4, -2.4, -1.4)[f]
    g.part(g.ell(24, 44, 9 + y * .6, 2.2), NAVY, "flat", bias=-1)
    _iso(g, 24, 16 + y, 14, AZURE, 0, 1)
    P = [(24, 24 + y), (24, 37 + y)]
    for s in (-1, 1):
        x = 24 + s * 7
        yy = 25.6 + y
        g.part(g.poly([(x - 4, yy - s * 2 - 3), (x + 4, yy + s * -2 * -1 * -1 - 3), (x + 4, yy - s * -2 * -1 + 4), (x - 4, yy + s * -2 * -1 * -1 + 6)]), CYAN, "bevel", bevel=1.4, bias=.8 if s < 0 else -.4)
    g.part(g.ell(24, 16 + y, 6, 3), CYAN, "round", bias=1.2)
    for a, r in ((0, 20), (120, 21), (240, 20)):
        a += f * 22
        x, yy = 24 + math.cos(math.radians(a)) * r, 26 + y + math.sin(math.radians(a)) * 6
        g.part(g.poly([(x - 2.4, yy), (x, yy - 2.6), (x + 2.4, yy), (x, yy + 2.6)]), SKY, "bevel", bevel=1, bias=.6)
    del P


def cube_monolith(g, f, v):
    plinth(g, 12, 36, 47, BLUE, 6)
    g.part(g.poly([(14, 8), (24, 12), (24, 43), (14, 40)]), BLUE, "flat", bias=.5)
    g.part(g.poly([(34, 8), (24, 12), (24, 43), (34, 40)]), BLUE, "flat", bias=-1)
    g.part(g.poly([(14, 8), (24, 3), (34, 8), (24, 12)]), AZURE, "flat", bias=1.6)
    for k, y in enumerate((16, 24, 32)):
        lit = (k + f) % 3 == 0
        g.part(g.poly([(16, y), (22, y + 1.6), (22, y + 7), (16, y + 5.4)]), AMETHYST if lit else VIOLET, "bevel", bevel=1.2, bias=1 if lit else .2)
        g.part(g.poly([(32, y), (26, y + 1.6), (26, y + 7), (32, y + 5.4)]), AMETHYST if lit else VIOLET, "bevel", bevel=1.2, bias=.2 if lit else -.6)
    g.stroke([(15, 9), (24, 13), (33, 9)], "#d0f0ff", smooth=False)
    g.stroke([(24, 13), (24, 42)], "#7cc8ff", smooth=False)
    _iso(g, 9, 40, 4.6, AZURE, -.1); _iso(g, 39, 41, 3.8, AZURE, -.3)


def cube_shards(g, f, v):
    rnd = random.Random(11 + v)
    for k in range(7):
        x, y = 8 + (k * 13 + v * 5) % 34, 9 + (k * 17 + v * 7) % 31
        a = rnd.random() * 180
        if k % 3 == 0:
            _iso(g, x, y, 4 + rnd.random() * 1.6, (AZURE, BLUE)[k % 2], 0, .8)
        else:
            P = along(x, y, a)
            ln = 5 + rnd.random() * 3.4
            g.part(g.poly([P(-ln, 0), P(0, -2.6), P(ln, 0), P(0, 2.6)]), CYAN, "flat", bias=.9)
            g.part(g.poly([P(-ln, 0), P(0, 2.6), P(ln, 0)]), CYAN, "flat", bias=-.9, line=False, shadow=False)


# ------------------------------------------------------------------------------------------------
# the Watching Dark


def dead_tree(g, f, v):
    """It has eyes. Of course it has eyes."""
    ends = tree(g, (5, 12, 23)[v], DEADWOOD, 24, 14, 8, 32, 4, (-3, 4, 0)[v])
    x = 24 + (-1, 1, 0)[v]
    g.part(g.ell(x, 34, 3.4, 4.4), DARK, "flat", bias=-1, shadow=False)
    g.part(g.ell(x, 34, 2.4, 2.4), RUBY, "round", bias=1)
    g.stroke([(x, 32.4), (x, 35)], "#140810", smooth=False)
    for ex, ey, a in ends[:: 4]:
        g.part(g.limb([(ex, ey), (ex, ey + 4)], [1, 1.4], smooth=False), DEADWOOD, "round")
        g.part(g.ell(ex, ey + 5.4, 2), SCLERA, "round", bias=.2)
        g.px(ex, ey + 5, "#a01020")


def dead_sapling(g, f, v):
    tree(g, (3, 9)[v], DEADWOOD, 24, 13, 4.6, 36, 3, (-6, 7)[v])


def eye_stalk(g, f, v):
    """An eye on a stalk, watching whoever comes."""
    w = (0, 1, 0, -1)[f]
    rubble(g, 14, 35, 46, DEADWOOD, 4, 5, 3)
    for a, ln in ((-50, 12), (48, 13), (-24, 9)):
        P = along(24, 45, a)
        g.part(g.limb([(24, 45), P(ln * .6, 0), P(ln, -a * .06)], [4, 2.6, .9]), PLUM, "round", bias=-.3)
    g.part(g.limb([(24, 45), (20, 37), (27 + w, 29), (24 + w * 1.6, 20)], [8, 6, 5, 6.4]), PLUM, "round", bias=.1)
    for x, y in ((21, 40), (22.6, 35), (26, 30)):
        g.crease([(x - 3, y), (x + 3, y + 1)], -1, smooth=False)
    cx, cy = 24 + w * 1.6, 14
    for k in range(7):
        P = along(cx, cy, -78 + k * 26)
        g.part(g.limb([P(9, 0), P(13 + (k % 2), (k - 3) * .5)], [2.4, .8], smooth=False), PLUM, "round", bias=.2)
    g.part(g.ell(cx, cy, 11), SCLERA, "round", bias=-.1)
    for pts in ([(-10, 2), (-6, 4), (-3, 8)], [(-9, -4), (-5, -4)], [(8, 6), (5, 7), (2, 9)], [(6, -8), (5, -5)]):
        g.stroke([(cx + x, cy + y) for x, y in pts], "#d8606c", smooth=False)
    ix = cx + (1, 3, 1, -2)[f]
    g.part(g.ell(ix, cy + 1, 5.6, 6), RUBY, "round", bias=.2)
    g.part(g.ell(ix, cy + 1, 1.8, 4.6), DARK, "flat", bias=-1, line=False, shadow=False)
    g.dots([(ix - 3, cy - 3), (ix - 2, cy - 3), (ix - 3, cy - 2)], "#ffffff")


def _longbone(g, x, y, a, ln, w=2.6, mat=BONE, bias=.2):
    P = along(x, y, a)
    for u in (-ln / 2, ln / 2):
        for s in (-1, 1):
            g.part(g.ell(*P(u, s * w * .6), w * .72), mat, "round", bias=bias - .1)
    g.part(g.limb([P(-ln / 2, 0), P(ln / 2, 0)], w, smooth=False), mat, "round", bias=bias + .2)


def bone_pile(g, f, v):
    for k, (x, y, a, ln) in enumerate(((12, 31, 70, 15), (35, 33, 118, 15), (24, 37, 88, 20), (14, 24, 30, 11), (34, 22, 148, 12), (24, 26, 60, 15))):
        _longbone(g, x, y, a + v * 24, ln, 3, BONE, -.3 + k * .1)
    for x, y, s in (((17, 21, .84), (31, 25, .96), (23, 33, .74)), ((29, 18, .84), (16, 29, .96), (32, 33, .7)))[v]:
        skull(g, x, y, s, BONE, None, None)


# ------------------------------------------------------------------------------------------------
# the Lost Lands


def broken_pillar(g, f, v):
    plinth(g, 11, 37, 47, STONE, 8)
    if v == 0:
        fluted(g, 14, 34, 13, 40, STONE, 5)
        g.part(g.poly([(14, 16), (14, 8), (17, 11), (20, 3.4), (24, 9), (28, 6), (31, 13), (34, 11), (34, 18), (26, 15), (19, 18)]), STONE, "bevel", bevel=2, bias=.6)
    else:
        fluted(g, 14, 34, 21, 40, STONE, 5)
        g.part(g.poly([(14, 24), (14, 17), (19, 20), (23, 14), (28, 19), (34, 16), (34, 25), (25, 22)]), STONE, "bevel", bevel=2, bias=.6)
        g.part(g.poly([(34, 41), (38, 34), (46, 37), (45, 45), (36, 46)]), STONE, "bevel", bevel=2.4, bias=.1)
    y = 28 if v == 0 else 31
    g.part(g.poly([(13, y), (35, y), (35, y + 4), (13, y + 4)]), SLATE, "bevel", bevel=1.2, bias=.3)
    for k in range(4):
        x = 16 + k * 5
        g.stroke([(x, y + 1), (x, y + 3), (x + 2, y + 1)], "#7ce8ff" if k != v + 1 else "#1480a4", smooth=False)
    for pts in ([(17, 40), (14.6, 30), (17, 22)], [(32, 40), (33.6, 33)]):
        g.part(g.limb(pts, [2.6, 2, 1][:len(pts)]), TEAL, "round", bias=.1)
    for x, yy in ((14, 33), (17, 27), (15.4, 23), (34, 36), (12, 41), (18, 41)):
        g.part(g.ell(x, yy, 2.2, 1.6), LEAF, "round", bias=-.1, shadow=False)
    rubble(g, 5, 16, 46, STONE, 7 + v, 3, 3)


def lost_crystal(g, f, v):
    sets = (((14, 43, -38, 18, 8), (34, 43, 36, 17, 8), (30, 43, 14, 29, 10), (21, 44, -8, 37, 12)),
            ((13, 43, -24, 25, 9), (35, 43, 26, 24, 9), (24, 44, 2, 34, 13), (30, 44, 30, 15, 7)))[v]
    cluster(g, sets, FOAM, TEAL, STONE)
    glint(g, *((20, 14), (24, 22), (30, 24))[f], 2)


def gravestone(g, f, v):
    g.part(g.ell(24, 44, 18, 3.6), SLATE, "round", bias=-.6)
    if v == 0:
        g.part(g.poly([(11, 45), (10, 17), (15, 8), (24, 4.6), (33, 8), (38, 17), (36.6, 45)], smooth=False), STONE, "bevel", bevel=3.4, bias=.1)
        g.part(g.poly([(14.6, 42), (14, 19), (18, 11.6), (24, 9), (30, 11.6), (34, 19), (33, 42)]), STONE, "bevel", bevel=1.4, bias=-.5)
        g.part(g.poly([(22, 13), (26, 13), (26, 18), (30, 18), (30, 22), (26, 22), (26, 30), (22, 30), (22, 22), (18, 22), (18, 18), (22, 18)]), STONE, "bevel", bevel=1, bias=.6)
        for y, a, b in ((33, 18, 30), (36, 19, 28)):
            g.crease([(a, y), (b, y)], -2, smooth=False)
    else:
        g.part(g.poly([(14, 45), (12, 20), (8, 20), (8, 12), (17, 12), (17, 4), (27, 3), (28, 11), (37, 10), (38, 18), (29, 19.4), (32, 45)]), STONE, "bevel", bevel=3, bias=.2)
        g.part(g.ell(22.6, 15.4, 4.4), FOAM, "round", bias=.1)
        for y in (26, 30, 34):
            g.crease([(18, y), (27, y - .6)], -2, smooth=False)
    g.crease([(34, 14), (30, 22), (33, 28)] if v == 0 else [(29, 20), (26, 27), (30, 34)], -2, smooth=False)
    for x in (10, 15, 32, 37):
        blades(g, x, 46, ((-16, 6, 2, 0), (4, 8, 2, 1), (20, 6, 2, 0)), MOSS, .1)


def withered_shrub(g, f, v):
    for k, a in enumerate((-62, 60, -40, 38, -20, 18, 0)):
        P = along(24, 45, a + v * 6 - 3)
        ln = 22 + (k * 5 + v * 3) % 9
        g.part(g.limb([(24, 45), P(ln * .55, a * .05), P(ln, -a * .07)], [3.2, 2.4, 1]), BARK, "round", bias=-.3 + k * .1, shadow=False)
        for u in (.55, .78):
            for s in (-1, 1):
                Q = along(*P(ln * u, 0), a + s * 40)
                g.part(g.limb([Q(0, 0), Q(6, s)], [1.8, .9], smooth=False), BARK, "round", bias=.1, shadow=False)
        if (k + v) % 3 == 0:
            g.part(g.ell(*P(ln, -a * .07), 2.2, 1.8), BRONZE, "round", bias=.2)
    rubble(g, 15, 34, 46, SLATE, 3, 5, 2.4)


# ------------------------------------------------------------------------------------------------
# the Tidepools


def coral(g, f, v):
    mat, tip = ((CORAL, WHITE), (PINK, WHITE), (ORANGE, YELLOW))[v]
    rock(g, [(9, 46), (11, 40), (20, 37), (31, 38), (38, 41), (39, 46)], STONE, ([(20, 38), (23, 45)],), 3)
    rnd = random.Random(4 + v * 9)

    def grow(x, y, a, ln, w, d):
        P = along(x, y, a)
        e = P(ln, 0)
        g.part(g.limb([(x, y), P(ln * .5, rnd.random() * 2 - 1), e], [w, w * .92, w * .86]), mat, "round", bias=.1, shadow=False)
        if d == 0:
            g.part(g.ell(*e, w * .62), tip, "round", bias=.1, line=False, shadow=False)
            return
        for s in (-1, 1):
            grow(*e, a * .7 + s * (24 + rnd.random() * 16), ln * .78, w * .8, d - 1)

    for a, d in ((-30, 2), (30, 2), (0, 3)):
        grow(24 + a * .13, 41, a, 10 + (d == 3) * 1, 6, d)
    for x, y in ((14, 41), (33, 42)):
        g.part(g.ell(x, y, 3.4, 2.6), TEAL, "round", bias=.4)


def giant_shell(g, f, v):
    if v == 0:      # a scallop, stood on its edge
        c = (24, 43)
        n = 9
        for k in range(n):
            a = -72 + k * 144 / (n - 1)
            P = along(*c, a)
            r = 35 - abs(a) * .11
            g.part(g.poly([c, P(r * .8, -4.8), P(r, -2.6), P(r + 1, 0), P(r, 2.6), P(r * .8, 4.8)], smooth=False), (PINK, CORAL)[k % 2], "bevel", bevel=2.4, bias=.3 - abs(a) * .004 - (a > 0) * .3, shadow=False)
        for r in (14, 23, 30):
            pts = [along(*c, a)(r - abs(a) * .06, 0) for a in range(-70, 71, 10)]
            g.crease(pts, 1, smooth=False)
        g.part(g.poly([(14, 40), (34, 40), (31, 46), (17, 46)]), CORAL, "bevel", bevel=2, bias=.2)
        g.part(g.ell(24, 43, 3.4), WHITE, "round", bias=.3)
    else:           # a conch
        g.part(g.poly([(4, 30), (12, 20), (26, 15), (40, 22), (45, 33), (38, 43), (22, 46), (9, 41)], smooth=True), PINK, "round", bias=.1)
        for k, (x, y, r) in enumerate(((31, 22, 11), (34, 15, 7.6), (36.4, 9.6, 5), (38, 5.6, 2.8))):
            g.part(g.ell(x, y, r, r * .8, -20), (CORAL, PINK)[k % 2], "round", bias=.2)
        g.part(g.poly([(6, 30), (14, 24), (25, 25), (30, 33), (24, 41), (12, 40)], smooth=True), CORAL, "round", bias=1)
        g.part(g.poly([(10, 32), (17, 28), (25, 30), (22, 37), (14, 38)], smooth=True), CRIMSON, "flat", bias=-.8, shadow=False)
        for x, y in ((17, 18), (26, 13), (41, 26)):
            g.part(g.poly([(x - 3, y + 3), (x - 1, y - 5), (x + 3, y + 2)]), PINK, "bevel", bevel=1.4, bias=.5)


def seaweed(g, f, v):
    w = (0, 1.8, 0, -1.8)[f]
    for k, (x, h, m) in enumerate(((12, 27, TEAL), (36, 29, TEAL), (18, 37, LEAF), (31, 34, LEAF), (24, 42, JADE))):
        h -= v * ((k * 5) % 7)
        pts = [(x, 46)]
        for i in range(1, 6):
            u = i / 5
            pts.append((x + math.sin(i * 1.5 + k) * 3 + w * u * u * 1.6, 46 - h * u))
        g.part(g.limb(pts, [3, 4.8, 5, 4.6, 3.6, .8]), m, "round", bias=-.1 + k * .06)
        g.crease(pts[:-1], 1)
        for i in (2, 3):
            if (k + i) % 2:
                g.part(g.ell(pts[i][0] + 3, pts[i][1], 2), YELLOW, "round", bias=0)
    rubble(g, 11, 38, 46.6, STONE, 9 + v, 6, 2.8)


def barnacle_rock(g, f, v):
    pts = [(4, 45), (5, 32), (12, 21), (20, 13), (30, 15), (39, 25), (44, 37), (44, 45)] if v == 0 else [(4, 45), (8, 30), (15, 25), (19, 10), (28, 7), (34, 20), (41, 29), (44, 45)]
    rock(g, pts, SLATE, ([(20, 16), (24, 26), (18, 36)], [(33, 22), (30, 31), (37, 41)]), 7, .2)
    g.part(g.poly([(4, 45), (6, 38), (14, 41), (24, 38), (33, 42), (43, 37), (44, 45)]), LEAF, "bevel", bevel=2, bias=-.4)
    for x, y, r in ((14, 29, 4.4), (22, 22, 3.6), (31, 27, 4.6), (24, 33, 3.4), (36, 35, 3.4), (12, 36, 3)):
        g.part(g.poly([(x - r, y + r * .7), (x - r * .5, y - r * .7), (x + r * .5, y - r * .7), (x + r, y + r * .7)]), BONE, "bevel", bevel=1.4, bias=.1)
        g.part(g.ell(x, y - r * .6, r * .44, r * .3), DARK, "flat", bias=-1, line=False, shadow=False)
        g.crease([(x - r * .3, y), (x - r * .5, y + r * .6)], -1, smooth=False)
    g.part(g.poly([along(37, 22, k * 36)(4.6 if k % 2 == 0 else 2, 0) for k in range(10)]), CORAL, "bevel", bevel=1.4, bias=.4)


# ------------------------------------------------------------------------------------------------
# the Wreck Coast

WET = ramp("#0a0806", "#2a1e16", "#483426", "#6a5038", "#927454", "#bca480")
SAIL = ramp("#1c2420", "#56685c", "#869c88", "#b4c8b0", "#dcead4", "#ffffff")


def broken_mast(g, f, v):
    w = (0, 1.2, 0, -1.2)[f]
    rubble(g, 12, 37, 46, SLATE, 5, 6, 3)
    g.part(g.limb([(23, 46), (24, 26), (26, 5)], [6.4, 5.4, 4.6], smooth=False), WET, "round", bias=.2)
    g.part(g.poly([(23.6, 6), (24, 1), (26, 4), (28, .6), (28.6, 6)]), WET, "bevel", bevel=1, bias=.7)
    g.part(g.limb([(8, 15), (41, 10)], [2.6, 3.4], smooth=False), WET, "round", bias=.4)
    g.part(g.poly([(26, 13), (40, 11), (42 + w, 20), (38 + w * 1.4, 26), (40 + w, 32), (34 + w, 29), (31 + w, 35), (27, 29)]), SAIL, "bevel", bevel=3, bias=.1)
    for x in (31, 36):
        g.crease([(x, 13), (x + w, 27)], -1, smooth=False)
    g.part(g.poly([(9, 16), (22, 14), (21, 21), (17 + w, 20), (14 + w, 26), (11, 22)]), SAIL, "bevel", bevel=2, bias=-.2)
    g.stroke([(9, 15), (22, 38)], "#927454", smooth=False); g.stroke([(41, 11), (27, 40)], "#6a5038", smooth=False)
    g.part(g.ring(24, 33, 4, 2.2, ry=2), IRON, "round", bias=.5)


def wreck_hull(g, f, v):
    """A ship's side, sunk in the shingle, its ribs bare."""
    for k in range(5):
        x = 8 + k * 8
        h = (30, 36, 33, 37, 26)[k] - v * (k * 3 % 7)
        g.part(g.limb([(x, 45), (x - 2, 45 - h * .6), (x + 2, 45 - h)], [4.4, 3.8, 2]), WET, "round", bias=-.2)
    for k, y in enumerate((26, 32, 38)):
        x1 = (32, 45, 46)[k] if v == 0 else (45, 36, 46)[k]
        x0 = (3, 3, 2)[k] if v == 0 else (14, 3, 2)[k]
        g.part(g.poly([(x0, y), (x1, y - 1), (x1 - 2, y + 2), (x1, y + 5.6), (x0 + 1, y + 6)]), WET, "bevel", bevel=1.6, bias=.3 - k * .1)
        for x in range(int(x0) + 5, int(x1) - 2, 8):
            g.dots([(x, y + 2), (x, y + 3)], "#1c1210")
    g.part(g.ell(21, 34.6, 4.6), IRON, "round", bias=.3)
    g.part(g.ell(21, 34.6, 2.8), DARK, "flat", bias=-1, shadow=False)
    g.dots([(20, 33), (21, 33)], "#3ac080")
    g.part(g.poly([(2, 46), (4, 42), (14, 44), (24, 41), (34, 44), (44, 41), (46, 46)]), MOSS, "bevel", bevel=1.6, bias=-.2)


def anchor(g, f, v):
    a = (0, 14)[v]
    P = along(24, 26, a)
    rubble(g, 8, 40, 46, SLATE, 8 + v, 7, 3)
    g.part(g.ring(*P(18, 0), 4, 2.8), IRON, "round", bias=.4)
    g.part(g.limb([P(14, 0), P(-15, 0)], [4, 5.4], smooth=False), IRON, "round", bias=.3)
    g.part(g.limb([P(9, -10), P(9, 10)], 3.6, smooth=False), WET, "round", bias=.4)
    for s in (-1, 1):
        g.part(g.ell(*P(9, s * 10.4), 2.6), IRON, "round", bias=.4)
        g.part(g.limb([P(-15, 0), P(-13, s * 9), P(-4, s * 16)], [5.6, 4.8, 3]), IRON, "round", bias=.2 - .3 * s)
        g.part(g.poly([P(-8, s * 11), P(4, s * 17), P(-5, s * 20)]), IRON, "bevel", bevel=1.4, bias=.4 - .3 * s)
    for k, (u, q) in enumerate(((14, 4), (9, 7), (4, 5), (0, 8), (-4, 6))):
        g.part(g.ell(*P(u, q), 2, 1.5, 30 + k * 40), BRONZE, "round", bias=.1 - (k % 2) * .4)
    for x, y in ((21, 30), (25, 36), (14, 36)):
        g.part(g.ell(x, y, 1.4), BRONZE, "flat", bias=-.4, line=False, shadow=False)


def _keg(g, x0, x1, y0, y1, wood, hoop, bias=0.0):
    m = (x0 + x1) / 2
    b = (x1 - x0) * .1
    out = [(x0 + 1, y0), (x1 - 1, y0), (x1 + b, (y0 + y1) / 2), (x1 - 1, y1), (x0 + 1, y1), (x0 - b, (y0 + y1) / 2)]
    g.part(g.poly(out, smooth=False), wood, "round", bias=bias, gain=1.1)
    for k in range(1, 5):
        x = x0 + (x1 - x0) * k / 5
        g.crease([(x, y0 + 1), (x + (x - m) * .14, (y0 + y1) / 2), (x, y1 - 1)], -1)
    for u in (.12, .44, .8):
        y = y0 + (y1 - y0) * u
        q = b * math.sin(u * math.pi)
        g.part(g.poly([(x0 - q + .4, y), (x1 + q - .4, y), (x1 + q - .4, y + 3), (x0 - q + .4, y + 3)]), hoop, "round", bias=.3, shadow=False)
    g.part(g.ell(m, y0, (x1 - x0) / 2 - 1, 3.4), wood, "flat", bias=1)
    g.part(g.ell(m, y0, (x1 - x0) / 2 - 3, 2), wood, "flat", bias=-.6, line=False, shadow=False)


def barrel(g, f, v):
    _keg(g, 11, 37, 11, 45, WOOD, IRON)
    if v:
        g.part(g.poly([(20, 24), (28, 22), (27, 33), (22, 34)]), DARK, "flat", bias=-1)
        g.part(g.limb([(24, 32), (27, 38), (25, 45)], [3, 3.4, 2]), FOAM, "round", bias=.1)
    else:
        g.part(g.ell(24, 28, 3), DARK, "flat", bias=-.8)
        skull(g, 24, 28, .5, BONE, None, None)
    for x in (9, 38):
        blades(g, x, 46, ((-20, 7, 2, 0), (6, 9, 2, 1), (24, 7, 2, 0)), TEAL, 0)


# ------------------------------------------------------------------------------------------------
# the Sunken Tombs


def obelisk(g, f, v):
    plinth(g, 12, 36, 47, SANDSTONE, 9)
    g.part(g.poly([(17, 10), (24, 11), (24, 39), (14.4, 39)]), SANDSTONE, "flat", bias=.8)
    g.part(g.poly([(31, 10), (24, 11), (24, 39), (33.6, 39)]), SANDSTONE, "flat", bias=-.8)
    g.part(g.poly([(24, .6), (17, 10), (24, 12)]), GOLD, "flat", bias=1.4)
    g.part(g.poly([(24, .6), (31, 10), (24, 12)]), GOLD, "flat", bias=-.4)
    for k, y in enumerate((15, 21, 27, 33)):
        c = "#2448ac" if (k + v) % 2 else "#a41c24"
        if k == 0:
            g.stroke([(18, y + 1), (20, y - 1), (22, y + 1), (20, y + 3), (18, y + 1)], c, smooth=False); g.px(20, y + 1, c)
        elif k == 1:
            g.stroke([(17.6, y), (22, y)], c, smooth=False); g.stroke([(18, y + 2), (20, y + 3), (22, y + 2)], c, smooth=False)
        elif k == 2:
            g.stroke([(19, y - 1), (19, y + 4)], c, smooth=False); g.stroke([(17, y + 1), (21, y + 1)], c, smooth=False)
        else:
            g.stroke([(17, y + 3), (18, y), (20, y + 3), (22, y)], c, smooth=False)
        for x in (27, 30):
            g.crease([(x, y), (x, y + 3)], -2, smooth=False)
    g.stroke([(24, 13), (24, 38)], "#fff8dc", smooth=False)
    g.part(g.poly([(4, 47), (9, 42), (18, 45), (30, 43), (41, 46), (44, 47)], smooth=True), SAND, "round", bias=.3)


def broken_statue(g, f, v):
    """What's left of a king: his head, and the sand's had the rest."""
    g.part(g.poly([(8, 44), (6, 24), (11, 10), (20, 3.6), (30, 4), (38, 11), (42, 25), (40, 44)]), SANDSTONE, "bevel", bevel=5, bias=0)
    for k in range(6):
        y = 13 + k * 5.4
        for s in (-1, 1):
            x0, x1 = (24 + s * 10, 24 + s * (16 + min(k, 3) * .6))
            g.part(g.poly([(x0, y), (x1, y + .6), (x1, y + 3), (x0, y + 2.4)]), BLUE, "flat", bias=.6 - .7 * (s > 0), line=False, shadow=False)
    g.part(g.poly([(15, 13), (24, 11), (33, 13), (33, 28), (29, 36), (24, 38), (19, 36), (15, 28)]), SANDSTONE, "bevel", bevel=4, bias=.7)
    for x in (19.6, 28.4):
        g.part(g.poly([(x - 3, 21), (x, 19.4), (x + 3, 21), (x, 23)]), DARK, "flat", bias=-1, shadow=False)
        g.stroke([(x - 3, 18), (x + 3, 17.6)], "#2c1a0a", smooth=False)
        g.px(x, 21, "#80b8ff")
    if v == 0:
        g.part(g.poly([(23, 20), (25.4, 20), (27, 28), (21.6, 28)]), SANDSTONE, "bevel", bevel=1.4, bias=.8)
    g.stroke([(20.6, 32), (24, 33), (27.6, 32)], "#744e20", smooth=False)
    g.part(g.limb([(24, 5), (24, 11)], [4, 3], smooth=False), GOLD, "round", bias=.4)
    g.crease([(32, 6), (29, 15), (33, 22), (30, 30)], -3, smooth=False)
    g.part(g.poly([(2, 47), (5, 39), (15, 42), (26, 38), (36, 42), (44, 39), (46, 47)], smooth=True), SAND, "round", bias=.2)


def sandstone_block(g, f, v):
    g.part(g.poly([(3, 20), (30, 25), (30, 46), (3, 40)]), SANDSTONE, "bevel", bevel=2, bias=.2)
    g.part(g.poly([(30, 25), (45, 18), (45, 38), (30, 46)]), SANDSTONE, "bevel", bevel=2, bias=-1)
    g.part(g.poly([(3, 20), (19, 13), (45, 18), (30, 25)]), SANDSTONE, "bevel", bevel=1.6, bias=1.3)
    if v == 0:
        g.part(g.ell(16, 31.4, 5.6, 5.8), SANDSTONE, "bevel", bevel=1.4, bias=-.6)
        g.stroke([(12, 31), (16, 28), (20, 32), (16, 34), (12, 31)], "#2448ac", smooth=False); g.px(16, 31, "#80b8ff")
        g.stroke([(17, 35), (15, 38)], "#2448ac", smooth=False)
    else:
        for x in (8, 14, 20):
            g.stroke([(x, 27 + x * .16), (x, 35 + x * .16)], "#744e20", smooth=False)
            g.stroke([(x, 29 + x * .16), (x + 3, 29 + x * .16)], "#744e20", smooth=False)
        g.part(g.poly([(30, 25), (24, 24), (27, 30), (30, 33)]), DARK, "flat", bias=1, shadow=False)
    g.crease([(36, 23), (38, 30), (35, 38)], -2, smooth=False)
    g.part(g.poly([(1, 47), (6, 40), (17, 43.6), (29, 45), (41, 41), (47, 47)], smooth=True), SAND, "round", bias=.2)


def tomb_urn(g, f, v):
    a, b = ((BLUE, GOLD), (RED, GOLD))[v]
    g.part(g.poly([(17, 41), (31, 41), (33, 46), (15, 46)]), b, "bevel", bevel=1.4, bias=.1)
    g.part(g.poly([(20, 17), (28, 17), (36, 23), (37.4, 30), (31, 42), (17, 42), (10.6, 30), (12, 23)], smooth=True), a, "round", bias=.1)
    g.part(g.poly([(10.6, 25), (37.4, 25), (37.4, 30.6), (10.8, 30.6)]) & g.poly([(20, 17), (28, 17), (36, 23), (37.4, 30), (31, 42), (17, 42), (10.6, 30), (12, 23)], smooth=True), b, "round", bias=.4)
    for x in (15, 21, 27, 33):
        g.stroke([(x - 1, 29), (x, 26), (x + 1, 29)], "#2a1406", smooth=False)
    # the lid is a jackal's head
    g.part(g.poly([(17, 18), (17, 11), (20, 8), (28, 8), (31, 11), (31, 18)]), b, "bevel", bevel=2, bias=.2)
    for x in (18, 27):
        g.part(g.poly([(x, 9), (x + 1, 1), (x + 3.6, 9)]), b, "bevel", bevel=1, bias=.4)
    g.part(g.poly([(24, 11), (36, 13.4), (36, 16), (24, 17)]), b, "bevel", bevel=1.4, bias=.5)
    g.dots([(35, 13), (36, 13), (36, 14)], "#2a1406"); g.dots([(26, 11), (27, 11)], "#140a04"); g.px(27, 11, "#80b8ff")
    g.stroke([(15, 23), (14, 26)], "#ffffff", smooth=False)
