"""The Cubic Expanse, the Watching Dark, the Lost Lands, the Tidepools and the Wreck Coast."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man

CUBE = ramp("#0a0e44", "#1e2c98", "#3454dc", "#6490ff", "#b4d8ff", "#ffffff")
MAGENTA = ramp("#38083c", "#8c1c80", "#dc48b8", "#ff94dc", "#ffdcf4", "#ffffff")


def cube(g, x, y, s, mat=CUBE, h=None, bias=0.0, rim=True):
    """A cube seen from over its near corner; (x, y) the middle of its top, s half its width."""
    h = h or s * 1.1
    top = [(x, y - s * .5), (x + s, y), (x, y + s * .5), (x - s, y)]
    g.part(g.poly([(x - s, y), (x, y + s * .5), (x, y + s * .5 + h), (x - s, y + h)]), mat, "flat", bias=bias)
    g.part(g.poly([(x, y + s * .5), (x + s, y), (x + s, y + h), (x, y + s * .5 + h)]), mat, "flat", bias=bias - 1.1)
    g.part(g.poly(top), mat, "flat", bias=bias + 1.1)
    if rim:
        g.stroke([(x - s + 1, y), (x - .5, y + s * .5), (x + s - 1, y)], "#ffffff", 220, smooth=False)
        g.stroke([(x - .5, y + s * .5), (x - .5, y + s * .5 + h - 1)], "#c8e4ff", 220, smooth=False)


def cubelet(p):
    g, t = fig(), (0, -2, 1, -1)[p]
    r = 0 if p < 3 else 3
    for k in range(4):     # its corners have come away and go round it
        a = k * math.pi / 2 + p * .5 + .4
        if math.sin(a) < 0:
            cube(g, 24 + math.cos(a) * (16 + r), 22 + t + math.sin(a) * 7, 3.6, CYAN, rim=False)
    cube(g, 24, 18 + t, 11, CUBE)
    g.halo(18, 28 + t, 5, "#64ecf0", 150)
    g.part(g.poly([(15, 24 + t), (21, 27 + t), (21, 32 + t), (15, 29 + t)]), CYAN if p < 3 else MAGENTA, "bevel", bevel=1.6, bias=.8)
    g.part(g.poly([(27, 27 + t), (33, 24 + t), (33, 29 + t), (27, 32 + t)]), CYAN if p < 3 else MAGENTA, "bevel", bevel=1.6, bias=0)
    g.part(g.poly([(24, 15 + t), (28, 17.4 + t), (24, 20 + t), (20, 17.4 + t)]), WHITE, "flat", bias=1)
    for k in range(4):
        a = k * math.pi / 2 + p * .5 + .4
        if math.sin(a) >= 0:
            cube(g, 24 + math.cos(a) * (16 + r), 22 + t + math.sin(a) * 9, 3.8, CYAN, rim=False)
    return g.image()


def prism_sentinel(p):
    """A tall prism that splits the light: rings of glass round its waist."""
    g, t = fig(), (0, -1, 1, 0)[p]
    m = CYAN if p < 3 else MAGENTA
    g.part(g.ring(24, 25 + t, 17, 2.6, ry=5, a0=180, a1=360), VIOLET, "round", bias=.4)
    for x, a, ln in ((14, -24, 15), (34, 24, 15)):
        crystal(g, x, 34 + t, a, ln, 6, CUBE)
    for pts, b in (([(24, 2), (15, 17), (20, 21)], .9), ([(24, 2), (20, 21), (29, 21)], 1.6), ([(24, 2), (29, 21), (33, 17)], -.4),
                   ([(15, 17), (20, 21), (24, 43)], .1), ([(20, 21), (29, 21), (24, 43)], .7), ([(29, 21), (33, 17), (24, 43)], -1.5)):
        g.part(g.poly([(x, y + t) for x, y in pts]), m, "flat", bias=b, shadow=False)
    g.stroke([(24, 3 + t), (20, 21 + t), (24, 42 + t), (29, 21 + t), (24, 3 + t)], "#ffffff", 230, smooth=False)
    g.stroke([(15, 17 + t), (20, 21 + t), (29, 21 + t), (32, 17 + t)], "#ffffff", 200, smooth=False)
    g.part(g.ring(24, 25 + t, 17, 2.6, ry=5, a0=0, a1=180), VIOLET, "round", bias=.8)
    g.halo(24, 25 + t, 6, "#ffffff", 120)
    g.part(g.poly([(17, 25 + t), (24, 21 + t), (31, 25 + t), (24, 29 + t)]), SCLERA, "flat", bias=.8)
    g.part(g.ell(24.5, 25 + t, 2.6), CUBE, "flat", bias=-.6, shadow=False); lit(g, 24, 24 + t, "#101440", 1, 2, None)
    if p == 3:
        for k, c in enumerate(("#ff6470", "#ffd84c", "#7cf07c", "#64c8ff")):
            g.part(g.limb([(31, 24 + k), (46, 14 + k * 7)], [1.6, 2.4], smooth=False), ramp(c, c, c, "#ffffff", "#ffffff", "#ffffff"), "flat", line=False, shadow=False)
    return g.image()


def shard_walker(p):
    """The cube that grew legs, and is very pleased about it."""
    g, t, s = fig(), (0, -1, 0, -2)[p], (0, 2, -2, 0)[p]
    g.shadow_on_floor(24, 45.4, 12, 1.8, 100)
    for d in (-1, 1):
        x = 24 + d * 5.4 + (s if d > 0 else -s)
        g.part(g.limb([(24 + d * 5, 34), (x, 42)], 3.6, smooth=False), CUBE, "round", bias=-.4)
        g.part(g.poly([(x - 3, 41), (x + 3, 41), (x + 5, 45.6), (x - 3, 45.6)]), CUBE, "bevel", bevel=1.6, bias=.2)
    up = -9 if p == 3 else 0
    g.part(g.limb([(11, 23 + t), (5.6, 27 + t + up * .4), (3.6, 32 + t + up * 1.6)], [4, 3.6, 3.6]), CUBE, "round")
    cube(g, 24, 13 + t, 14.6, CUBE, h=17)
    crystal(g, 20, 13 + t, -16, 10, 5, CYAN); crystal(g, 27, 13 + t, 14, 12, 5.4, CYAN, .3)
    g.part(g.limb([(37, 23 + t), (42.4, 26 + t + up * .5), (44, 31 + t + up * 1.7)], [4, 3.6, 3.8]), CUBE, "round", bias=.4)
    for x, y in ((13, 21 + t), (18, 23 + t)):
        g.dots([(x + i, y + j) for i in (0, 1) for j in (0, 1, 2)], "#0a0e44"); g.px(x, y, "#ffffff")
    g.dots([(28, 24 + t), (29, 24 + t), (28, 25 + t), (29, 25 + t), (28, 26 + t), (33, 22 + t), (34, 22 + t), (33, 23 + t), (34, 23 + t), (33, 24 + t)], "#0a0e44"); g.dots([(28, 24 + t), (33, 22 + t)], "#ffffff")
    if p == 3:
        g.part(g.ell(24, 31 + t, 5, 4), CRIMSON, "flat", bias=-1, shadow=False); g.dots([(22, 33 + t), (23, 34 + t), (24, 34 + t), (25, 33 + t)], "#ff80a0")
    else:
        g.stroke([(19, 28 + t), (22, 31 + t), (26, 31 + t), (30, 28 + t)], "#0a0e44", smooth=False)
    g.dots([(12, 26 + t), (13, 26 + t), (35, 26 + t), (36, 26 + t)], "#ff94dc")
    return g.image()


def cube_overseer(p):
    """A cube with an eye, wearing a crown of its own corners."""
    g, t = fig(), (0, -1, 1, 0)[p]
    for d in (-1, 1):
        cube(g, 24 + d * 19, 24 + t * 2 * d, 3.8, MAGENTA, h=7, rim=False)
    cube(g, 24, 14 + t, 15, CUBE, h=16)
    for x, y, h in ((14, 12, 8), (24, 7.6, 10), (34, 12, 8), (24, 17, 9)):
        crystal(g, x, y + t, (x - 24) * 1.4, h, 5, GOLD, .1)
    g.part(g.poly([(9, 14 + t), (24, 21.6 + t), (39, 14 + t), (39, 17 + t), (24, 24.6 + t), (9, 17 + t)]), GOLD, "bevel", bevel=1, bias=.2)
    g.halo(24, 31 + t, 11, "#ff94dc", 110)
    g.part(g.poly([(13, 28 + t), (24, 24 + t), (35, 28 + t), (24, 38 + t)]), SCLERA, "flat", bias=.7)
    g.part(g.ell(25, 30.6 + t, 5.2 + (p == 3)), MAGENTA, "round", bias=.2)
    g.part(g.ell(25, 30.6 + t, 1.6, 4.4), DARK, "flat", bias=-1.4, line=False, shadow=False)
    g.dots([(22, 28 + t), (23, 28 + t), (22, 29 + t)], "#ffffff")
    return g.image()


# ---- the Watching Dark

NIGHT = ramp("#08040e", "#201030", "#3c2054", "#603680", "#9464b8", "#d8b0f0")
BLOODEYE = ramp("#3c0408", "#a01018", "#e83428", "#ff7c48", "#ffd894", "#ffffff")


def floating_eye(p):
    """An eye the size of a man, its nerves trailing."""
    g, t = fig(), (0, -1, 1, 0)[p]
    for k, x in enumerate((-9, -5, 0, 5, 9)):
        s = math.sin(p * 2.1 + k * 1.7) * 2.4
        g.part(g.limb([(23 + x * .8, 28 + t), (22 + x + s, 36 + t), (21 + x * 1.2 - s, 43 - (k % 2) * 3)], [4, 3, .8]), FLESH, "round", bias=-.2 - .3 * (k % 2))
    eyeball(g, 23, 19 + t, 15, BLOODEYE, 4 if p < 3 else 6, .06 * (p == 3))
    g.part(g.poly([(7.6, 18 + t), (9, 9 + t), (16, 3.4 + t), (27, 3 + t), (35, 8 + t), (38, 14 + t - 3 * (p == 3)), (28, 10 + t - 2 * (p == 3)), (17, 11 + t - 2 * (p == 3))], smooth=False), FLESH, "bevel", bevel=2.6, bias=0)
    for x, y, a in ((12, 6, -40), (20, 3, -12), (29, 4, 16)):
        spike(g, x, y + t, a, 5, 2.4, BONE, .2)
    return g.image()


def eye_swarmer(p):
    """A small eye on bat's wings."""
    g, t = fig(), (0, -2, 1, -1)[p]
    up = (8, 12, -2, 10)[p]
    for d in (-1, 1):
        batwing(g, 24 + d * 7, 21 + t, d, 16, up, CRIMSON, FLESH, 3, 12, .1)
    g.part(g.limb([(23, 30 + t), (20 + p, 36 + t), (22 - p, 42 + t)], [4, 2.6, .8]), FLESH, "round")
    eyeball(g, 24, 23 + t, 9.4, BLOODEYE, 2.4, .04 * (p == 3), slit=True)
    g.part(g.poly([(14.4, 21 + t), (18, 14 + t), (26, 12.6 + t), (33.4, 18 + t), (26, 16.6 + t)]), FLESH, "bevel", bevel=1.8)
    return g.image()


def gazer(p):
    """A hooded thing that is nothing but its stare."""
    g, t, s = fig(), (0, 1, 0, 0)[p], (0, 1.4, -1.4, 0)[p]
    g.shadow_on_floor(23, 45.4, 11, 1.8, 90)
    hem = [(38 + s, 41), (34, 45), (30 + s, 41.6), (26, 45.6), (21 + s, 42), (16, 45.6), (12 + s, 41.4), (8, 44)]
    g.part(g.poly([(12, 8 + t), (18, 2.6 + t), (28, 2 + t), (36, 8 + t), (40, 22 + t)] + hem + [(6, 24 + t)]), NIGHT, "bevel", bevel=5.4, bias=.1)
    for x in (11, 17, 31, 36):
        g.crease([(23 + (x - 23) * .7, 34 + t), (x + s, 42)], -1)
    g.part(g.ell(24, 19 + t, 13, 12), DARK, "flat", bias=-1)
    g.halo(26, 19 + t, 13, "#a01018", 90)
    eyeball(g, 25, 19 + t, 10.4, BLOODEYE, 2.6, .08 * (p == 3))
    for k in range(5):     # lids like curtains, teeth of its hood
        a = -70 + k * 34
        P = along(24, 20 + t, a)
        g.part(g.poly([P(14.6, -3), P(14.6, 3), P(9.6 + (p == 3) * 1.6, 0)]), NIGHT, "bevel", bevel=1.4, bias=.5)
    for d in (-1, 1):
        g.part(g.limb([(23 + d * 13, 28 + t), (23 + d * 17, 33 + t), (23 + d * 13 + (p == 3) * 6 * (d > 0), 36 + t - (p == 3) * 6)], [5, 4, 3]), NIGHT, "round", bias=.5)
        for q in (-1, 0, 1):
            spike(g, 23 + d * 13 + (p == 3) * 6 * (d > 0), 36 + t - (p == 3) * 6, 180 - d * 30 + q * 26, 4.4, 1.8, BONE)
    return g.image()


def watcher_stalk(p):
    """Eyes on stalks, out of a knot of roots."""
    g, s = fig(), (0, 1.6, -1.6, 0)[p]
    g.shadow_on_floor(24, 45.4, 14, 1.8, 100)
    for x, h, r, b in ((13, 20, 5.4, -.3), (36, 23, 4.8, -.4)):
        g.part(g.limb([(24, 42), (x + s * .4, 36), (x + s, 45 - h)], [5, 4, 3]), NIGHT, "round", bias=b)
        eyeball(g, x + s, 45 - h - 3, r, BLOODEYE, 1.4, veins=None)
        g.part(g.poly([(x + s - r - .6, 45 - h - 4), (x + s - r * .4, 45 - h - 3 - r - 1), (x + s + r, 45 - h - 5), (x + s, 45 - h - 5.4)]), NIGHT, "bevel", bevel=1.2, bias=.4)
    g.part(g.limb([(23, 44), (20 - s * .5, 34), (25 + s, 26), (24 + s, 18)], [9, 7, 6, 5]), NIGHT, "round", bias=.1)
    for y in (24, 29, 34, 39):
        g.crease([(20, y), (24, y + 1), (28, y)], -1)
    eyeball(g, 24 + s, 13, 10, BLOODEYE, 3, .08 * (p == 3))
    g.part(g.poly([(13.4 + s, 13), (15 + s, 5), (22 + s, 1.6), (31 + s, 4), (34 + s, 9 - 2 * (p == 3)), (25 + s, 6.6 - (p == 3))]), NIGHT, "bevel", bevel=2, bias=.5)
    for k, x in enumerate((8, 14, 32, 40)):
        g.part(g.limb([(23, 41), ((23 + x) / 2, 39), (x, 45)], [6, 5, 1]), NIGHT, "round", bias=-.1 + .2 * (k % 2))
    g.part(g.ell(22, 42, 7, 4), NIGHT, "round", bias=.3)
    return g.image()


# ---- the Lost Lands

RUIN = ramp("#0a0e18", "#2a3448", "#4c5a74", "#7888a4", "#b0c0d8", "#f0f8ff")
WORN = ramp("#0c1c24", "#244450", "#447080", "#74a4ac", "#b4d8d4", "#f4fff8")
SOUL = "#7cf4ff"


def lost_sentry(p):
    """Armour still on watch with no one in it."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, k=1.12)
    b.cape(WORN, 13, 41, -.7)
    b.legs(RUIN, RUIN, 6.6)
    b.arm(-1, RUIN, b.at(-1, -2, 11), RUIN, pad=RUIN)
    b.torso(RUIN, 8.4, 6.4)
    g.stroke([(b.cx - 5 + b.lean, b.sy), (b.cx + b.lean, b.sy + 7), (b.cx + 5 + b.lean, b.sy)], "#74a4ac", smooth=False)
    g.part(g.poly([(b.cx - 7, 29), (b.cx + 8, 29), (b.cx + 9, 35), (b.cx + .5, 38), (b.cx - 8, 35)]), RUIN, "bevel", bevel=1.8, bias=-.1)
    g.halo(b.cx + b.lean, b.sy + 6, 5, SOUL, 120); g.dots([(b.cx + b.lean, b.sy + 5), (b.cx + b.lean, b.sy + 6), (b.cx + b.lean, b.sy + 7), (b.cx + 1 + b.lean, b.sy + 6)], SOUL)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 8, y + 5), (x + 3, y + 8), (x - 5, y + 7), (x - 7, y + 3)]), RUIN, "round", bias=.5, gain=1.2)
    g.part(g.poly([(x - .6, y - 1.4), (x + 8.4, y - 1.4), (x + 8, y + 1.6), (x + 4, y + 2), (x + 4, y + 6), (x + 2.6, y + 6), (x + 2.6, y + 2), (x - .6, y + 1.6)]), DARK, "flat", bias=-1.4, shadow=False)
    lit(g, x + 1, y - 1, SOUL, 2, 2); lit(g, x + 5, y - 1, SOUL, 2, 2)
    g.part(g.poly([(x - 2, y - 7), (x + 2, y - 12), (x + 3, y - 7)]), WORN, "bevel", bevel=1.2, bias=.4)
    if wide:
        blade(g, 46, 22, 88, 34, 5, STEEL, GOLD)
        b.arm(1, RUIN, (45, 22), RUIN, pad=RUIN)
    else:
        h = b.at(1, 4, 9); blade(g, *h, 12, 22, 4.6, STEEL, GOLD); b.arm(1, RUIN, h, RUIN, pad=RUIN)
    return g.image()


def forsaken_archer(p):
    """A hood with no face, and a bow taller than it is."""
    g = fig(); b = Man(g, p, 20)
    b.cape(WORN, 13, 43, -.5)
    b.legs(LEATHER, IRON, 5)
    b.torso(WORN, 7, 5.4)
    g.part(g.limb([(b.cx - 6 + b.lean, b.sy - 1), (b.cx + 5, b.hip - 2)], 2.4, smooth=False), LEATHER, "round", bias=.4)
    b.belt(LEATHER, w=6)
    x, y = b.hood(WORN)
    eyes(g, x - 2, y, SOUL, 5, 2, 2)
    bx = 37 + (p == 3) * 2
    g.part(g.limb([(bx - 6, 3), (bx + 3, 10), (bx + 1.6, 23), (bx + 3, 36), (bx - 6, 43)], [1.4, 3, 3.6, 3, 1.4]), WOOD, "round", bias=.3)
    pull = 17 if p == 3 else bx - 5.4
    g.stroke([(bx - 5.4, 4), (pull, 23), (bx - 5.4, 42)], "#e8f4ff", smooth=False)
    if p == 3:
        g.part(g.limb([(15, 23), (45, 23)], 1.6, smooth=False), WOOD, "round", bias=.6); g.part(g.poly([(42, 20.4), (47.4, 23), (42, 25.6)]), CYAN, "bevel", bevel=1, bias=.6)
        g.halo(44, 23, 4, SOUL, 150)
    b.arm(1, WORN, (bx - .6, 23), LEATHER, 4.6)
    b.arm(-1, WORN, (pull + 1, 23) if p == 3 else b.at(-1, 4, 10), LEATHER, 4.6, bias=.7)
    for k in range(3):
        g.part(g.limb([(b.cx - 9 - k * 2, b.sy + 3), (b.cx - 12 - k * 2.2, b.sy - 6 + k)], 1.4, smooth=False), WOOD, "flat"); g.part(g.ell(b.cx - 12.4 - k * 2.2, b.sy - 7 + k, 1.6, 2.2), CYAN, "round", bias=.4)
    return g.image()


def wailing_wraith(p):
    """A long pale mouth with a shroud after it."""
    g, t, s = fig(), (0, -1, 1, 0)[p], (0, 2, -2, 1)[p]
    g.part(g.poly([(14, 8 + t), (22, 2 + t), (32, 3 + t), (38, 11 + t), (37, 23 + t), (34, 31 + t), (26 + s, 34), (30 + s, 41), (20 + s, 38), (16 - s, 45), (13 + s, 37), (4 - s, 41), (9, 31), (3, 28 + s), (10, 22 + t)], smooth=True), GHOST, "round", bias=.1)
    for a in (12, 18, 24):
        g.crease([(a, 24 + t), (a - 2 + s, 35)], -1)
    for d in (-1, 1):
        ex, ey = 24 + d * 14 + (d > 0) * (4 if p == 3 else 0), 27 + t - (p == 3) * 8
        g.part(g.limb([(24 + d * 8, 20 + t), (24 + d * 13, 22 + t), (ex, ey)], [6, 5, 3]), GHOST, "round", bias=.3 - .5 * (d < 0))
        for q in (-1, 0, 1):
            spike(g, ex, ey, d * 110 + q * 28, 5, 1.8, WHITE)
    for x, w in ((21, 5), (30, 5)):
        g.part(g.ell(x, 12 + t, 2.8, 3.6), NAVY, "flat", bias=-1, shadow=False); lit(g, x, 12 + t, SOUL, 1, 2)
    g.part(g.ell(26.4, 23 + t, 3.4 + (p == 3) * 1.6, 5 + (p == 3) * 2.6), NAVY, "flat", bias=-1, shadow=False)
    if p == 3:
        for k in range(2):
            g.part(g.ring(27, 25, 14 + k * 5, 2.2, a0=-32, a1=32), CYAN, "round", bias=.8, line=False)
    return g.image()


def ruin_golem(p):
    """A piece of the fallen wall, up and walking: an arch for shoulders, ivy still on it."""
    wide = p == 3
    g, t, s = fig(wide), (0, 1, 0, 0)[p], (0, 1.4, -1.4, 0)[p]
    g.shadow_on_floor(24, 45.4, 18, 2, 110)
    def block(pts, b=0.0):
        g.part(g.poly(pts), RUIN, "bevel", bevel=2.6, bias=b)
    for d in (-1, 1):
        x = 24 + d * 8 + (s if d > 0 else -s)
        block([(x - 5.6, 33), (x + 5.6, 33), (x + 6.4, 45.6), (x - 6.4, 45.6)], -.2)
        g.crease([(x - 5, 39), (x + 5, 39)], -1, smooth=False)
    f = 38 if wide else 40
    block([(3, 20 + t), (13, 17 + t), (13, 28 + t), (11, 38 + t), (2, 38 + t), (1.6, 28 + t)], -.3)
    block([(10, 14 + t), (18, 8 + t), (31, 8 + t), (38, 14 + t), (38, 30 + t), (32, 36 + t), (16, 36 + t), (10, 30 + t)], .1)
    for a in ([(11, 21 + t), (37, 21 + t)], [(12, 29 + t), (36, 29 + t)], [(18, 21 + t), (18, 29 + t)], [(30, 21 + t), (30, 29 + t)], [(24, 29 + t), (24, 36 + t)], [(24, 13 + t), (24, 21 + t)]):
        g.crease(a, -1, smooth=False); g.crease([(x, y + 1) for x, y in a], 1, smooth=False)
    if wide:
        block([(34, 17), (44, 16), (62, 20), (62, 30), (44, 30), (35, 27)], .2)
        block([(58, 13), (74, 13), (78, 22), (75, 35), (60, 35), (56, 25)], .3)
        for a in ([(66, 14), (66, 34)], [(58, 24), (77, 24)]):
            g.crease(a, -1, smooth=False)
        for x, y, r in ((82, 14, 3), (86, 26, 2.4), (81, 36, 3)):
            g.part(g.ell(x, y, r), RUIN, "bevel", bevel=1.2, bias=.3)
    else:
        block([(35, 18 + t), (45, 21 + t), (46.6, 29 + t), (46, 39 + t), (36.4, 39 + t), (36, 28 + t)], .1)
        g.crease([(37, 29 + t), (46, 29 + t)], -1, smooth=False)
    block([(17, 4 + t), (31, 4 + t), (34, 8 + t), (32, 17 + t), (16, 17 + t), (14, 8 + t)], .4)
    g.part(g.poly([(17, 9 + t), (32, 9 + t), (31, 14 + t), (18, 14 + t)]), DARK, "flat", bias=-1.4, shadow=False)
    g.halo(25, 11 + t, 7, SOUL, 80); eyes(g, 20, 10 + t, SOUL, 7, 3, 2)
    for pts in ([(12, 13 + t), (15, 19 + t), (13, 26 + t), (17, 32 + t)], [(37, 15 + t), (33, 20 + t), (35, 26 + t)]):
        g.part(g.limb(pts, 1.6), LEAF, "flat", bias=-.8)
        for x, y in pts:
            g.part(g.ell(x + 1, y, 2, 1.6), LEAF, "round", bias=.4)
    return g.image()


# ---- the Tidepools

SHELL = ramp("#2c1010", "#7c3c2c", "#bc7048", "#eca874", "#ffdcb0", "#ffffff")
CRAB = ramp("#30060a", "#8c1c18", "#d44828", "#fc8850", "#ffc898", "#fff4e0")
KELP = ramp("#02140e", "#0c3c28", "#1c6c40", "#3ca058", "#84d480", "#dcffc0")


def claw(g, x, y, k, open_, mat=CRAB, deg=0, bias=.2):
    """A pincer whose wrist is at (x, y)."""
    P = along(x, y, deg)
    g.part(g.poly([P(0, -3 * k), P(4 * k, -6 * k), P(10 * k, -4.6 * k - open_), P(13.6 * k, -.6 * k - open_ * .8), P(8 * k, -1.6 * k), P(4 * k, 0), P(0, 2 * k)], smooth=False), mat, "bevel", bevel=2.2, bias=bias + .2)
    g.part(g.poly([P(0, -1 * k), P(4 * k, .4 * k), P(8 * k, 0), P(12.4 * k, .4 * k + open_ * .4), P(9 * k, 4.4 * k + open_ * .5), P(3 * k, 4.4 * k)]), mat, "bevel", bevel=1.8, bias=bias - .3)


def hermit_brute(p):
    """A hermit crab that has moved into something much too big."""
    wide = p == 3
    g, s = fig(wide), (0, 1.4, -1.4, 0)[p]
    g.shadow_on_floor(23, 45.4, 18, 2, 110)
    for k in range(4):
        x = 13 + k * 6.4 + (s if k % 2 else -s)
        g.part(g.limb([(18 + k * 3.4, 35), (x - 1, 34), (x + 1, 45)], [4, 3.6, 1], smooth=False), CRAB, "round", bias=-.3)
    # the shell: a spiral, whorl on whorl
    g.part(g.poly([(4, 33), (2.6, 22), (7, 10), (17, 3), (28, 5), (34, 15), (33, 28), (26, 36), (12, 38)], smooth=True), SHELL, "round", bias=-.1)
    g.part(g.ell(17.6, 18, 11, 11.4), SHELL, "round", bias=.1)
    g.part(g.ell(15.6, 16, 6.6), SHELL, "round", bias=.3)
    g.part(g.ell(14.6, 15, 3), CORAL, "round", bias=.4)
    for a in range(-70, 130, 32):
        P = along(17, 20, a)
        spike(g, *P(15.4, 0), a, 6, 4.6, SHELL, .3)
    for x, y, m in ((8, 30, LEAF), (12, 33, TEAL), (28, 9, TEAL)):
        g.part(g.ell(x, y, 2.6, 2), m, "round", bias=.3)
    # the crab
    g.part(g.poly([(23, 28), (32, 25), (39, 28), (40, 35), (34, 40), (24, 39)], smooth=True), CRAB, "round", bias=.2)
    for x, y in ((31, 17), (37, 18)):
        g.part(g.limb([(x, 28), (x + .4, y + 3)], 2.2, smooth=False), CRAB, "round", bias=.3); g.part(g.ell(x + .8, y + 1, 2.7), SCLERA, "round", bias=.4); g.dots([(x + 1, y), (x + 2, y), (x + 1, y + 1), (x + 2, y + 1)], INK)
    g.stroke([(33, 34), (36, 35), (38, 34)], "#30060a", smooth=False)
    if wide:
        g.part(g.limb([(37, 32), (48, 26), (58, 28)], [6, 6, 6]), CRAB, "round", bias=.1); claw(g, 58, 28, 1.5, 4, deg=92)
    else:
        g.part(g.limb([(36, 34), (41, 38), (40, 33)], [5, 5, 5]), CRAB, "round", bias=.1); claw(g, 38.6, 34, .98, 2 + (p == 1), deg=20)
    claw(g, 25, 40, .56, 1.4, deg=110)
    return g.image()


def tide_snapper(p):
    """A crab, all claw."""
    g, s = fig(), (0, 1.4, -1.4, 0)[p]
    o = 1 + (p == 3) * 4 + (p == 1)
    g.shadow_on_floor(24, 45.4, 17, 2, 110)
    for d in (-1, 1):
        for k in range(3):
            x = 24 + d * (12 + k * 3.6) + (s if (k + (d > 0)) % 2 else -s)
            g.part(g.limb([(24 + d * 7, 34), (24 + d * (13 + k * 3), 31 + k * 1.6), (x, 45)], [3.8, 3.4, .9], smooth=False), CRAB, "round", bias=-.3 - .2 * k)
        g.part(g.limb([(24 + d * 11, 31), (24 + d * 17, 29), (24 + d * 16, 22)], [5, 5, 5]), CRAB, "round", bias=.1)
    claw(g, 7.4, 23, 1.24, o, deg=8); claw(g, 38.6, 23, 1.24, o, deg=-2, bias=.4)
    g.part(g.poly([(9, 32), (13, 25), (24, 22.6), (35, 25), (39, 32), (34, 40), (24, 42.4), (14, 40)], smooth=True), CRAB, "round", bias=.2)
    for x, y in ((17, 29), (24, 27), (31, 29), (20, 32), (28, 32)):
        g.part(g.ell(x, y, 1.6, 1.2), CRAB, "flat", bias=1.4, line=False, shadow=False)
    for x in (20.6, 27.4):
        g.part(g.limb([(x, 27), (x, 20)], 2, smooth=False), CRAB, "round", bias=.3); g.part(g.ell(x + .4, 18.6, 2.7), SCLERA, "round", bias=.4); g.dots([(x + .4, 18), (x + 1.4, 18), (x + .4, 19), (x + 1.4, 19)], INK)
    g.stroke([(20, 37), (22, 38), (26, 38), (28, 37)], "#30060a", smooth=False)
    g.dots([(21, 38), (24, 39), (27, 38)], "#fff4e0")
    return g.image()


def barnacle_turret(p):
    """A cluster of barnacles on a rock, one of them a gun."""
    g = fig(); o = p == 3
    g.shadow_on_floor(24, 45.4, 18, 2, 110)
    g.part(g.poly([(3, 45.6), (6, 36), (14, 31), (32, 30), (41, 35), (45, 45.6)]), STONE, "bevel", bevel=4, bias=-.3)
    def barn(x, y, w, h, lip, b=0.0, open_=True):
        g.part(g.poly([(x - w, y), (x - w * .55, y - h), (x + w * .55, y - h), (x + w, y)]), SAND, "bevel", bevel=2.4, bias=b)
        for q in (-.5, 0, .5):
            g.crease([(x + q * w * .6, y - h + 1), (x + q * w * 1.5, y - 1)], -1, smooth=False)
        g.part(g.ell(x, y - h, w * .58, lip), SAND, "round", bias=b + .7)
        if open_:
            g.part(g.ell(x, y - h, w * .4, lip * .6), DARK, "flat", bias=-1.4, line=False, shadow=False)
    barn(10, 40, 7, 13, 2.2, -.2); barn(38, 41, 7, 12, 2.2, -.3)
    barn(24, 41, 13, 26, 4, .1)
    if o:
        g.halo(24, 15, 7, "#64ecf0", 160)
        g.part(g.poly([(18, 15), (20, 4), (24, 9), (27, 1.4), (30, 15)]), CYAN, "round", bias=.7, line=False)
    else:
        for k, x in enumerate((-5, -1.6, 2, 5.4)):
            g.part(g.limb([(24 + x * .6, 15), (24 + x + (p == 1), 9 - (k % 2) * 3), (24 + x * 1.7 + 2 * (p == 2), 6 + (k % 2))], [1.8, 1.6, .8]), TEAL, "round", bias=.6)
    barn(16, 45, 5.6, 9, 1.8, .2); barn(32, 45.4, 5, 8, 1.6, .1)
    for x, y in ((6, 43), (43, 43), (25, 44)):
        g.part(g.limb([(x, 46), (x - 2, 42), (x + 1, 38)], [2.4, 2, .8]), KELP, "round", bias=.3)
    eyes(g, 20, 27, "#64ecf0", 6, 2, 2)
    return g.image()


def kelp_lurker(p):
    """Weed with something in it: fronds, and a mouth where they part."""
    g, s = fig(), (0, 1.8, -1.8, 0)[p]
    g.shadow_on_floor(24, 45.4, 15, 1.8, 100)
    for k, (x, h, b) in enumerate(((8, 26, -.5), (15, 36, -.2), (24, 41, -.4), (33, 37, -.2), (41, 27, -.5))):
        w = s * (1 if k % 2 else -1)
        g.part(g.limb([(24 + (x - 24) * .5, 44), (x + w, 45 - h * .5), (x - w * .6 + (x - 24) * .1, 45 - h)], [6, 6, 1.4]), KELP, "round", bias=b)
        for q in (.35, .6, .82):
            d = 1 if int(q * 10 + k) % 2 else -1
            spike(g, x + w * .6, 45 - h * q, d * 62, 5.6, 3.6, KELP, .5)
    g.part(g.poly([(9, 44), (8, 31), (14, 21), (24, 17.6), (34, 21), (40, 31), (39, 44)], smooth=True), KELP, "round", bias=.1)
    for x0, x1 in ((13, 9), (19, 17), (30, 32), (35, 39)):
        g.crease([(24 + (x0 - 24) * .6, 21), (x0, 30), (x1, 43)], -1)
        g.crease([(24 + (x0 - 24) * .6 + 1.2, 22), (x0 + 1.4, 31), (x1 + 1.4, 42)], 1)
    for x in (18, 30):
        g.part(g.ell(x, 27, 3.8, 3.4), DARK, "flat", bias=-1.2, shadow=False); g.halo(x, 27, 3, "#ff4c5c", 120)
        lit(g, x - 1, 26, "#ff4c5c", 3, 2)
    mouth(g, 24.4, 36, 15, 5 + (p == 3) * 6, 5)
    for x, y in ((12, 38), (37, 36), (22, 21)):
        g.part(g.ell(x, y, 2), YELLOW, "round", bias=.4)
    return g.image()


# ---- the Wreck Coast

SOAKED = ramp("#04100e", "#123430", "#20584e", "#3a8874", "#78c4a4", "#d8ffe4")
ECTO = "#9cffb0"


def drowned_buccaneer(p):
    wide = p == 3
    g = fig(wide); b = Man(g, p)
    b.legs(NAVY, LEATHER, 5.6)
    b.arm(-1, SOAKED, b.at(-1, -3, 10), SPECTRE)
    b.torso(SOAKED, 7.6, 5.6)
    g.part(g.poly([(b.cx - 2 + b.lean, b.sy - 3), (b.cx + 5 + b.lean, b.sy - 3), (b.cx + 3, b.hip), (b.cx - 1, b.hip)]), CLOTH, "bevel", bevel=1.4, bias=-.4)
    for y in (3, 6, 9):
        g.stroke([(b.cx - 1 + b.lean, b.sy + y - 1), (b.cx + 3 + b.lean, b.sy + y - 1)], "#a41c24", smooth=False)
    b.belt(LEATHER)
    x, y = b.head(SPECTRE, 6, 6.6)
    g.part(g.limb([(x - 3, y + 5), (x + 1, y + 11), (x + 5, y + 5)], [3, 5, 3]), KELP, "round", bias=.3)
    g.part(g.poly([(x - 10, y - 3), (x - 5, y - 9), (x + 1, y - 7), (x + 7, y - 9.6), (x + 11, y - 3), (x + 5, y - 4.4), (x - 4, y - 4.4)]), NAVY, "bevel", bevel=2, bias=.6)
    g.dots([(x, y - 7), (x + 1, y - 7), (x, y - 6), (x + 1, y - 6)], "#e8fff4")
    lit(g, x + 3, y - 1, ECTO, 2, 2); g.dots([(x - 1, y - 1), (x, y - 1), (x - 1, y), (x, y)], INK)
    if wide:
        blade(g, 45, 21, 86, 30, 5.6, STEEL, GOLD, curve=2.4); b.arm(1, SOAKED, (44, 21), SPECTRE)
    else:
        h = b.at(1, 5, 8); blade(g, *h, 16, 20, 5.4, STEEL, GOLD, curve=2.4); b.arm(1, SOAKED, h, SPECTRE)
    g.part(g.limb([(b.cx - 8 + b.lean, b.sy - 2), (b.cx - 12, b.sy + 6), (b.cx - 9, b.sy + 15)], [2.4, 2.2, 1]), KELP, "round", bias=.4)
    return g.image()


def spectral_gull(p):
    g, t = fig(), (0, -2, 2, 0)[p]
    up = (14, 17, -6, 15)[p]
    for d, b in ((-1, -.3), (1, .1)):
        x0, y0 = 22 + d * 2, 23 + t
        pts = [(x0, y0 - 3), (x0 + d * 9, y0 - up), (x0 + d * 21, y0 - up * .5 - 2), (x0 + d * 17, y0 - up * .3 + 3), (x0 + d * 13, y0 + 3 - up * .2), (x0 + d * 9, y0 + 5), (x0 + d * 4, y0 + 6)]
        g.part(g.poly(pts), SPECTRE, "bevel", bevel=2.4, bias=b + .4)
        for q in ((.6, 5), (.8, 2)):
            g.crease([(x0 + d * 6, y0 - up * .5), (x0 + d * 20 * q[0], y0 - up * .3 + q[1])], -1, smooth=False)
    g.part(g.poly([(13, 26 + t), (3, 24 + t), (6, 28 + t), (3, 31 + t), (14, 31 + t)]), SPECTRE, "bevel", bevel=1.4, bias=-.2)
    g.part(g.poly([(11, 27 + t), (18, 21 + t), (28, 20 + t), (35, 24 + t), (31, 31 + t), (20, 34 + t)], smooth=True), SPECTRE, "round", bias=.2)
    g.part(g.ell(34, 21 + t, 6), SPECTRE, "round", bias=.6)
    o = 2.6 if p == 3 else .6
    g.part(g.poly([(38, 18 + t), (46.4, 20 + t), (46, 23 + t), (39, 22 + t)]), YELLOW, "bevel", bevel=1.1, bias=.3)
    g.part(g.poly([(38, 22 + t), (44, 22 + t + o), (39, 25 + t + o * .5)]), YELLOW, "bevel", bevel=.9, bias=-.4)
    g.part(g.ell(35.4, 20 + t, 1.9), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, 35, 19 + t, "#ff6c5c", 2, 2)
    for x in (22, 26):
        g.part(g.limb([(x, 32 + t), (x - 2, 36 + t)], 1.6, smooth=False), YELLOW, "flat")
    return g.image()


def bone_gunner(p):
    """A skeleton with a ship's gun on his shoulder."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 20)
    b.legs(NAVY, LEATHER, 5)
    b.torso(BONE, 6.6, 3.6, bias=-.2)
    for y in (0, 3, 6, 9):
        g.crease([(b.cx - 5 + b.lean, b.sy + y), (b.cx + b.lean, b.sy + y + 1), (b.cx + 5 + b.lean, b.sy + y)], -2, smooth=False)
    b.belt(RED, None, w=5)
    g.part(g.poly([(b.cx - 6, b.hip), (b.cx - 10, b.hip + 7 + b.s), (b.cx - 6, b.hip + 6)]), RED, "bevel", bevel=1.2)
    x, y = b.hx - 1, b.hy
    g.part(g.poly([(x - 6, y - 3), (x - 2, y - 7), (x + 4, y - 7), (x + 7, y - 2), (x + 6.4, y + 2), (x + 4, y + 3), (x + 4, y + 6), (x - 1, y + 6), (x - 2, y + 3), (x - 5.6, y + 2)]), BONE, "round", bias=.6)
    for ex in (0, 4):
        g.part(g.ell(x + ex, y - 1, 1.7, 2), DARK, "flat", bias=-1.4, line=False, shadow=False)
    lit(g, x, y - 1, ECTO, 1, 1, None); lit(g, x + 4, y - 1, ECTO, 1, 1, None)
    g.dots([(x, y + 5), (x + 2, y + 5)], INK)
    g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8.6), (x + 4, y - 8.6), (x + 7.6, y - 3.4)]), RED, "bevel", bevel=2, bias=.3)
    g.part(g.limb([(x - 7, y - 4), (x - 11, y - 2), (x - 13, y + 2 + b.s)], [3, 2.6, 1]), RED, "round")
    cy = b.sy + (1 if wide else 5)
    a, c = b.cx - 8, b.cx + 23 - (3 if wide else 0)
    b.arm(-1, BONE, (a + 6, cy + 5), None, 3)
    g.part(g.poly([(a, cy - 4), (a + 8, cy - 5.4), (c - 3, cy - 4.4), (c - 3, cy + 4.4), (a + 8, cy + 5.4), (a, cy + 4)]), IRON, "round", bias=.2)
    g.part(g.poly([(c - 4, cy - 6), (c, cy - 6), (c, cy + 6), (c - 4, cy + 6)]), IRON, "bevel", bevel=1.4, bias=.5)
    for q in (a + 8, a + 18):
        g.part(g.poly([(q, cy - 5.6), (q + 2.6, cy - 5.6), (q + 2.6, cy + 5.6), (q, cy + 5.6)]), GOLD, "bevel", bevel=1)
    g.part(g.ell(c - .4, cy, 1.4, 3.6), DARK, "flat", bias=-1.4, line=False, shadow=False)
    b.arm(1, BONE, (b.cx + 12, cy + 5), BONE, 3)
    if wide:
        star(g, c + 9, cy, 15, FIRE, 45, .2); star(g, c + 9, cy, 11, FIRE, 0, 1.2)
        for x, y, r in ((c + 20, cy - 8, 4.4), (c + 24, cy + 5, 5), (c + 15, cy + 11, 3.8)):
            g.part(g.ell(x, y, r), GREY, "round", bias=.5)
    return g.image()


def wreck_wraith(p):
    """What went down with the ship, still tangled in its rigging."""
    g, t, s = fig(), (0, -1, 1, 0)[p], (0, 1.8, -1.8, 1)[p]
    cx = 23
    g.part(g.poly([(cx - 8, 16 + t), (cx + 8, 16 + t), (cx + 12, 28 + t), (cx + 13 + s, 38), (cx + 7 + s, 36), (cx + 4 + s, 45), (cx - 1 + s, 37), (cx - 7 + s, 44), (cx - 9 + s, 36), (cx - 16 + s, 39), (cx - 12, 27 + t)]), SPECTRE, "bevel", bevel=4.6, bias=-.3)
    for x in (-6, 0, 6):
        g.crease([(cx + x * .7, 23 + t), (cx + x * 1.4 + s, 36)], -1)
    for a, c in (((cx - 9, 20 + t), (cx + 10, 30 + t)), ((cx + 9, 19 + t), (cx - 10, 31 + t))):
        g.part(g.limb([a, c], 2, smooth=False), WOOD, "round", bias=.4)
    for d in (-1, 1):
        far = 5 * (p == 3) * (d > 0)
        ex, ey = cx + d * 15 + far, 26 + t - (p == 3) * 9 * (d > 0)
        g.part(g.limb([(cx + d * 8, 18 + t), (cx + d * 13, 21 + t), (ex, ey)], [7, 6, 4]), SPECTRE, "round", bias=.3 - .5 * (d < 0))
        for q in (-1, 0, 1):
            spike(g, ex, ey, d * 120 + q * 26 if not far else 86 + q * 26, 5.4, 1.8, SPECTRE, .8)
    hy = 12 + t
    for k, x in enumerate((-7, -3, 3, 7)):     # its hair, floating
        g.part(g.limb([(cx + x * .6, hy - 4), (cx + x * 1.4 - s, hy - 9), (cx + x * 1.9 + s * (1 if k % 2 else -1), hy - 9 + abs(x) * .6)], [4, 3, .8]), KELP, "round", bias=.2)
    g.part(g.ell(cx + 1, hy, 7, 7.8), SPECTRE, "round", bias=.6)
    for x in (-2, 4):
        g.part(g.ell(cx + x + .5, hy - 1, 2, 2.6), DARK, "flat", bias=-1.3, line=False, shadow=False); lit(g, cx + x, hy - 1, "#fffca0", 1, 1, None)
    g.part(g.ell(cx + 1.6, hy + 5, 2 + (p == 3), 1.8 + (p == 3) * 2), DARK, "flat", bias=-1.3, line=False, shadow=False)
    return g.image()


def phantom_sloop(p):
    """A little ghost of a ship, sailing the land it was wrecked on."""
    g, t = fig(), (0, -1, 1, 0)[p]
    r = (0, 1, -1, 0)[p]
    g.part(g.limb([(20, 34 + t), (20 + r, 3 + t)], 2.6, smooth=False), WOOD, "round")
    g.part(g.limb([(37, 31 + t), (46, 25 + t)], [2.4, 1.4], smooth=False), WOOD, "round")
    g.part(g.poly([(37, 30 + t), (45, 25 + t), (23 + r, 8 + t)]), SPECTRE, "bevel", bevel=2, bias=-.1)
    g.part(g.poly([(5, 21 + t), (9, 24 + t), (13, 22 + t), (19, 25 + t), (25, 22 + t), (31, 24 + t), (34, 20 + t), (30 + r, 8 + t), (10 + r, 8 + t)]), SPECTRE, "bevel", bevel=3.4, bias=.4)
    for x in (12, 20, 27):
        g.crease([(x + r, 9 + t), (x, 22 + t)], -1)
    g.part(g.poly([(17, 11 + t), (23, 11 + t), (24.4, 15 + t), (22.6, 17 + t), (22.6, 19 + t), (17.6, 19 + t), (17.6, 17 + t), (15.6, 15 + t)]), DARK, "flat", bias=-.8, line=False, shadow=False)
    g.dots([(18, 14 + t), (22, 14 + t), (19, 19 + t), (21, 19 + t)], ECTO)
    g.part(g.poly([(20 + r, 2 + t), (11 + r, 3.4 + t - r), (13 + r, 5 + t), (11 + r, 7 + t + r), (20 + r, 6 + t)]), RED, "bevel", bevel=1)
    g.part(g.poly([(2, 26 + t), (11, 28 + t), (12, 31 + t), (36, 31 + t), (44, 28 + t), (39, 39 + t), (33, 44), (11, 44), (5, 37 + t)]), WOOD, "round", bias=0)
    for y in (34, 38, 41):
        g.crease([(5 + (y - 34) * .7, y + t), (41 - (y - 34) * .8, y + t)], -1, smooth=False)
    g.part(g.poly([(2, 25 + t), (11, 27 + t), (12, 32 + t), (36, 32 + t), (45, 28 + t), (44, 31 + t), (36, 35 + t), (11, 35 + t), (3, 29 + t)]), BRONZE, "bevel", bevel=1.1, bias=.2)
    for x in (14, 22, 30):
        g.part(g.ell(x, 38 + t, 2.4), DARK, "flat", bias=-1.4, shadow=False)
        g.dots([(x - 1, 37 + t), (x, 37 + t), (x - 1, 38 + t), (x, 38 + t)], ECTO if p < 3 else "#fff08c")
    if p == 3:
        for x in (14, 30):
            star(g, x, 38, 6.4, FIRE, 0, 1)
    for x in range(5, 42, 7):     # the sea it carries with it
        g.part(g.ell(x + (p % 2) * 2, 45, 4.4, 1.8), SPECTRE, "round", bias=.7, line=False, shadow=False)
    return g.image()


SPRITES = {
    "R2 Cubelet": cubelet, "R2 Prism Sentinel": prism_sentinel, "R2 Shard Walker": shard_walker, "R2 Cube Overseer": cube_overseer,
    "R2 Floating Eye": floating_eye, "R2 Eye Swarmer": eye_swarmer, "R2 Gazer": gazer, "R2 Watcher Stalk": watcher_stalk,
    "R2 Lost Sentry": lost_sentry, "R2 Forsaken Archer": forsaken_archer, "R2 Wailing Wraith": wailing_wraith, "R2 Ruin Golem": ruin_golem,
    "R2 Hermit Brute": hermit_brute, "R2 Tide Snapper": tide_snapper, "R2 Barnacle Turret": barnacle_turret, "R2 Kelp Lurker": kelp_lurker,
    "R2 Drowned Buccaneer": drowned_buccaneer, "R2 Spectral Gull": spectral_gull, "R2 Bone Gunner": bone_gunner, "R2 Wreck Wraith": wreck_wraith,
    "R2 Phantom Sloop": phantom_sloop,
}
