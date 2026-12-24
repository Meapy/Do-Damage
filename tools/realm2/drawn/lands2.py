"""The Sunken Tombs, the Bonefields, the Jade Garden, the Dragon's Roost and the Forgotten Kingdom."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man

LAPIS = ramp("#060c30", "#142c80", "#2458c8", "#4c94f4", "#a0d4ff", "#ffffff")
LINEN = ramp("#2c2018", "#7c6448", "#b89c70", "#e4cfa0", "#fff4d4", "#ffffff")
JACKAL = ramp("#040408", "#12121c", "#242436", "#3e3e58", "#68688c", "#a8a8c8")
SUN = "#ffd84c"


# ---- the Sunken Tombs

def scarab(p):
    """A beetle of gold and lapis, wing cases parting as it strikes."""
    g, o = fig(), (1, 0, 1, 6)[p]
    g.shadow_on_floor(23, 45.4, 15, 1.8, 100)
    legs8(g, 22, 37, p, JACKAL, 17, 3, 9, 3)
    if p == 3:
        for d in (-1, 1):
            wing(g, 22, 26, -50 + d * 34, 22, 11, SAND, "#b48c48")
    for d in (-1, 1):
        g.part(g.poly([(22 + d * o * .3, 21), (22 + d * 7, 21 - o * .3), (22 + d * (12 + o), 28 - o * .6), (22 + d * (11 + o), 37 - o), (22 + d * (3 + o), 42 - o * .5), (22 + d * o * .4, 40)], smooth=False), LAPIS, "bevel", bevel=4.6, bias=.3 - .5 * (d > 0))
        for k in (4, 8):
            g.crease([(22 + d * (k * .8), 23), (22 + d * (k + o), 38 - o)], -1)
        g.stroke([(22 + d * 6, 21 - o * .3), (22 + d * (11.6 + o), 28 - o * .6), (22 + d * (10.6 + o), 36.6 - o)], "#f0bc44")
    g.part(g.poly([(12, 23), (15, 16), (22, 14), (29, 16), (32, 23), (22, 26)], smooth=True), GOLD, "round", bias=0)
    g.part(g.ell(22, 19.6, 3.4), RED, "round", bias=.6); g.px(21, 18, "#ffffff")
    g.part(g.poly([(16, 15), (18, 10), (26, 10), (28, 15), (22, 17)]), LAPIS, "bevel", bevel=1.8, bias=.2)
    for d in (-1, 1):
        g.part(g.limb([(22 + d * 3, 11), (22 + d * 7, 8), (22 + d * 6.4, 3), (22 + d * 2.6, 2)], [3.4, 3.4, 2.6, .8]), GOLD, "round", bias=.2)
    eyes(g, 18, 12, "#ff6c5c", 6, 2, 1)
    return g.image()


def bandaged(g, a, b, w0, w1, n, bias=0.0):
    """A limb wound in linen."""
    deg = math.degrees(math.atan2(b[0] - a[0], -(b[1] - a[1]))); P = along(*a, deg); ln = math.dist(a, b)
    g.part(g.limb([a, b], [w0 - 1, w1 - 1]), LINEN, "flat", bias=-2.4)
    for k in range(n):
        u0, u1, w = ln * k / n, ln * (k + 1) / n, w0 + (w1 - w0) * (k + .5) / n
        t = (1.1, -.9, .7, -1.2)[k % 4]
        g.part(g.poly([P(u0 - t, -w / 2), P(u0 + t, w / 2), P(u1 + t - .5, w / 2 + .2), P(u1 - t - .5, -w / 2 - .2)]), LINEN, "bevel", bevel=1.3, bias=bias + .3 * (k % 3 == 0), shadow=False)


def tomb_mummy(p):
    """A lord of the tomb: the linen has gone, the headdress hasn't."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21)
    s = b.s
    for d in (-1, 1):
        x = b.cx + d * 4.4 + (s if d < 0 else -s)
        bandaged(g, (b.cx + d * 3.6, 31), (x, 43), 7, 5.4, 4, -.4 * (d < 0))
        g.part(g.poly([(x - 2.8, 42), (x + 3, 42), (x + 5.6, 45.6), (x - 2.8, 45.6)]), LINEN, "bevel", bevel=1.3)
    bandaged(g, (b.cx - 7 + b.lean, b.sy), (b.cx - 11, b.sy + 11), 5.6, 4.6, 4, -.5)
    bandaged(g, (b.cx + b.lean, b.sy - 4), (b.cx, 33), 15, 11.6, 5)
    g.part(g.poly([(b.cx - 8 + b.lean, b.sy - 4), (b.cx + 8 + b.lean, b.sy - 4), (b.cx + 7 + b.lean, b.sy + 1), (b.cx + b.lean, b.sy + 4), (b.cx - 7 + b.lean, b.sy + 1)]), GOLD, "bevel", bevel=1.4)
    for k in (-4, 0, 4):
        g.dots([(b.cx + b.lean + k, b.sy - 1 + (k == 0)), (b.cx + b.lean + k + 1, b.sy - 1 + (k == 0))], "#2458c8")
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 9, y + 9), (x - 8, y - 4), (x - 3, y - 9), (x + 4, y - 9), (x + 8.6, y - 4), (x + 9, y + 9), (x + 4, y + 8), (x - 4, y + 8)]), GOLD, "bevel", bevel=2, bias=0)
    for k in range(5):
        for d in (-1, 1):
            g.stroke([(x + d * 5.4 - .5, y - 4 + k * 3), (x + d * 8 - .5, y - 3 + k * 3)], "#2458c8", smooth=False)
    g.part(g.ell(x + .6, y + .4, 5, 6.4), LINEN, "round", bias=.4)
    for q in (-3, 3, 5):
        g.crease([(x - 4, y + q), (x + 5, y + q - 1)], -1, smooth=False)
    g.part(g.poly([(x - 3.6, y - 1.6), (x + 5, y - 1.6), (x + 5, y + 1.6), (x - 3.6, y + 1.6)]), DARK, "flat", bias=-1.4, line=False, shadow=False)
    eyes(g, x - 2, y - 1, "#7cf07c", 4, 2, 2)
    g.part(g.limb([(x + 1, y - 8), (x + 2, y - 12), (x + 5, y - 11)], [2.6, 2.4, 1.4]), GOLD, "round", bias=.4)
    if wide:
        bandaged(g, (b.cx + 7 + b.lean, b.sy), (b.cx + 24, b.sy + 1), 5.6, 5, 6, .3)
        for k, dy in enumerate((-4, 0, 5)):
            g.part(g.limb([(b.cx + 24, b.sy + 1), (b.cx + 36, b.sy + dy), (b.cx + 46 + k * 4, b.sy + dy * 2 + (k % 2) * 3)], [3.4, 3, 1.2]), LINEN, "round", bias=.4 - .3 * k)
    else:
        bandaged(g, (b.cx + 7 + b.lean, b.sy), (b.cx + 15, b.sy + 6), 5.6, 5, 4, .3)
        g.part(g.limb([(b.cx + 15, b.sy + 6), (b.cx + 17, b.sy + 14), (b.cx + 15 + s, b.sy + 20)], [2.6, 2, .8]), LINEN, "round", bias=.4)
    return g.image()


def jackal_guard(p):
    """Anubis's own watch: a black jackal's head, a collar of gold, a crescent axe."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 20)
    b.legs(JACKAL, GOLD, 5.4)
    b.torso(JACKAL, 7.8, 5)
    g.part(g.poly([(b.cx - 7, 29), (b.cx + 7, 29), (b.cx + 9, 38), (b.cx + 3, 40), (b.cx - 3, 40), (b.cx - 9, 38)]), CLOTH, "bevel", bevel=2, bias=.1)
    g.part(g.poly([(b.cx - 2, 30), (b.cx + 3, 30), (b.cx + 3.6, 42), (b.cx - 2.4, 42)]), LAPIS, "bevel", bevel=1.4)
    b.belt(GOLD, RED, y=29.6)
    b.arm(-1, JACKAL, b.at(-1, -2, 10), JACKAL)
    l = b.lean
    g.part(g.poly([(b.cx - 9 + l, b.sy - 4), (b.cx + 9 + l, b.sy - 4), (b.cx + 7 + l, b.sy + 2), (b.cx + l, b.sy + 6), (b.cx - 7 + l, b.sy + 2)]), GOLD, "bevel", bevel=1.8, bias=.1)
    g.stroke([(b.cx - 6 + l, b.sy), (b.cx + l, b.sy + 3), (b.cx + 5 + l, b.sy)], "#2458c8", smooth=False)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 7, y - 2), (x - 3, y - 6), (x + 2, y + 9), (x - 7, y + 10)]), LAPIS, "bevel", bevel=1.6)
    for dx, bb in ((-4.6, -.2), (.6, .5)):
        g.part(g.poly([(x + dx - 1.4, y - 3), (x + dx - 1, y - 14), (x + dx + 3.6, y - 4)]), JACKAL, "bevel", bevel=1.5, bias=bb)
    o = 2.4 if wide else 0
    g.part(g.poly([(x, y + 3), (x + 9, y + 3.6 + o), (x + 7, y + 6 + o), (x, y + 6)]), JACKAL, "bevel", bevel=1, bias=-.3)
    g.part(g.poly([(x - 5, y - 1), (x - 1, y - 5.6), (x + 4, y - 3.6), (x + 13, y + .4), (x + 13, y + 3), (x + 5, y + 4), (x - 1, y + 7), (x - 5, y + 5)]), JACKAL, "bevel", bevel=2.2, bias=.6)
    g.dots([(x + 12, y), (x + 13, y)], "#a8a8c8"); lit(g, x + 2, y - 2, SUN, 2, 1); g.stroke([(x, y - 1), (x + 1, y)], "#f0bc44", smooth=False)
    if wide:
        P = along(38, 24, 78); g.part(g.limb([P(-14, 0), P(30, 0)], 2.4, smooth=False), WOOD, "round", bias=.3)
    else:
        P = along(b.cx + 15, 27, 4); g.part(g.limb([P(-18, 0), P(20, 0)], 2.4, smooth=False), WOOD, "round", bias=.3)
    u = 30 if wide else 19
    g.part(g.poly([P(u - 9, 1), P(u - 10, 6), P(u - 4, 9.4), P(u + 3, 6.4), P(u + 1, 1)]), STEEL, "bevel", bevel=1.8, bias=.5)
    g.part(g.poly([P(u - 9, -1.6), P(u - 2, -1.6), P(u - 2, 2), P(u - 9, 2)]), GOLD, "bevel", bevel=1)
    b.arm(1, JACKAL, P(0, 0), JACKAL)
    g.part(g.poly([(b.cx + 10 + l, b.sy + 3), (b.cx + 14 + l, b.sy + 1.6), (b.cx + 15 + l, b.sy + 4.4), (b.cx + 11 + l, b.sy + 6)]), GOLD, "bevel", bevel=.9)
    return g.image()


def sun_idol(p):
    """A shrine with the sun's face, which opens its eyes at you."""
    g = fig()
    g.shadow_on_floor(24, 45.4, 15, 1.8, 110)
    g.part(g.poly([(8, 45.6), (10, 40), (38, 40), (40, 45.6)]), SAND, "bevel", bevel=1.8)
    g.part(g.poly([(12, 40), (14, 20), (34, 20), (36, 40)]), SAND, "bevel", bevel=3, bias=.1)
    for x in (18, 24, 30):
        for y in (25, 30, 35):
            g.dots([(x - 1, y), (x, y), (x + (y // 5) % 2, y + 1)], "#2458c8")
    n = 12
    for k in range(n):
        P = along(24, 14, k * 360 / n + p * 7)
        ln = 13.4 + (k % 2) * -2.4 + (p == 3) * (2 if k % 2 else .2)
        g.part(g.poly([P(8, -2.4), P(ln, 0), P(8, 2.4)]), GOLD if k % 2 else ORANGE, "bevel", bevel=1.1, bias=.4)
    g.part(g.ell(24, 14, 9.4), GOLD, "round", bias=.1)
    g.part(g.ell(24, 14, 7), GOLD, "round", bias=.5, shadow=False)
    if p == 3:
        eyes(g, 19, 11, "#ffffff", 7, 3, 3); g.halo(24, 13, 9, "#ffffff", 90)
        g.part(g.ell(24, 18, 2.6, 2), DARK, "flat", bias=-1, shadow=False)
    else:
        for x in (20, 27):
            g.stroke([(x - 1, 13), (x, 14), (x + 2, 13)], "#744610", smooth=False)
        g.stroke([(21, 18), (24, 19), (27, 18)], "#744610", smooth=False)
    g.dots([(23, 9), (24, 9), (23, 10), (24, 10)], "#dc3c34")
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 11, 40), (24 + d * 16, 33), (24 + d * 14, 27)], [4, 3.4, 3]), LAPIS, "round", bias=.1)
        g.part(g.ell(24 + d * 14.4, 25.4, 3, 2.4), LAPIS, "round", bias=.5); lit(g, 24 + d * 14.4, 25, SUN, 1, 1, None)
    return g.image()


# ---- the Bonefields

def skull(g, x, y, k=1.0, mat=BONE, eye="#ff6c3c", jaw=0.0, bias=.5):
    """A skull facing right."""
    g.part(g.poly([(x - 2 * k, y + 5 * k + jaw), (x + 6 * k, y + 4.6 * k + jaw), (x + 6 * k, y + 7.6 * k + jaw), (x - 1 * k, y + 8 * k + jaw)]), mat, "bevel", bevel=1.1, bias=bias - .4)
    if jaw:
        g.part(g.poly([(x - 1 * k, y + 4 * k), (x + 5.6 * k, y + 4 * k), (x + 5.4 * k, y + 5.4 * k + jaw), (x, y + 5.4 * k + jaw)]), DARK, "flat", bias=-1.4, line=False, shadow=False)
    g.part(g.poly([(x - 7.4 * k, y - 2 * k), (x - 4 * k, y - 7.6 * k), (x + 3 * k, y - 8 * k), (x + 7.6 * k, y - 3 * k), (x + 7.4 * k, y + 2 * k), (x + 5.6 * k, y + 5 * k), (x - 1 * k, y + 5 * k), (x - 5.6 * k, y + 3 * k)], smooth=False), mat, "round", bias=bias, gain=1.1)
    for ex in (-1, 4.4):
        g.part(g.ell(x + ex * k, y - .4 * k, 2 * k, 2.4 * k), DARK, "flat", bias=-1.4, line=False, shadow=False)
        lit(g, x + ex * k - .5, y - .4, eye, 1 if k < 1 else 2, 1 if k < 1 else 2)
    g.dots([(x + 2 * k, y + 3 * k)], INK)
    for tx in (0, 2, 4):
        g.px(x + tx * k, y + 4.6 * k, "#72624e")


def bone_flayer(p):
    """A skeleton that has sharpened its own arms."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21)
    s, l = b.s, b.lean
    for d in (-1, 1):
        x = b.cx + d * 4.6 + (s if d < 0 else -s)
        for a, c in (((b.cx + d * 3, 31), (x + 1, 37)), ((x + 1, 37), (x, 44))):
            g.part(g.limb([a, c], [3.4, 2.6], smooth=False), BONE, "round", bias=.1 - .5 * (d < 0))
        g.part(g.poly([(x - 2, 43.4), (x + 2, 43.4), (x + 5, 45.6), (x - 2, 45.6)]), BONE, "bevel", bevel=1)
    g.part(g.limb([(b.cx + l, b.sy - 2), (b.cx, 31)], 3, smooth=False), BONE, "round", bias=-.3)
    def scythe(d, x0, y0, x1, y1, deg, ln):
        g.part(g.limb([(x0, y0), ((x0 + x1) / 2 + d, (y0 + y1) / 2 + 2), (x1, y1)], [3.4, 3, 3]), BONE, "round", bias=.2 - .5 * (d < 0))
        P = along(x1, y1, deg)
        g.part(g.poly([P(-2, -2), P(ln * .5, -3.6), P(ln, 3), P(ln * .5, 1.4), P(-2, 2.4)]), BONE, "bevel", bevel=1.3, bias=.8)
        g.stroke([P(ln * .4, -2), P(ln * .8, .6)], "#c8d4e2", smooth=False)
    scythe(-1, b.cx - 6 + l, b.sy, b.cx - 13, b.sy + 6, 196, 15)
    for k in range(4):     # ribs
        y = b.sy - 1 + k * 3.2
        w = 7.4 - k * .9
        g.part(g.limb([(b.cx + l - w, y + 1.6), (b.cx + l * .8 + .5, y), (b.cx + l + w, y + 1.6)], [1.6, 2.2, 1.6]), BONE, "round", bias=.3)
    g.part(g.poly([(b.cx - 5, 29), (b.cx + 5, 29), (b.cx + 4, 33), (b.cx, 35), (b.cx - 4, 33)]), BONE, "bevel", bevel=1.4)
    g.part(g.poly([(b.cx - 6, 30), (b.cx + 6, 30), (b.cx + 5, 39), (b.cx + 1, 36), (b.cx - 2 + s, 41), (b.cx - 6, 37)]), CRIMSON, "bevel", bevel=1.6)
    skull(g, b.hx, b.hy, .92, jaw=2 * wide)
    if wide:
        scythe(1, b.cx + 6 + l, b.sy, b.cx + 20, b.sy - 1, 82, 30)
    else:
        scythe(1, b.cx + 6 + l, b.sy, b.cx + 15, b.sy + 6, 14, 19)
    return g.image()


def skull_wisp(p):
    """A skull that never stopped burning."""
    g, t = fig(), (0, -2, 1, 0)[p]
    k = 1.42
    flame(g, 21, 33 + t, 31 + (p == 3) * 3, 24, p, FIRE, 4, -.2, -5)
    for x, y in ((8, 24), (6, 16)):
        flame(g, x, y + t, 9, 6, p + 1, FIRE, 1, 0, -2)
    skull(g, 23, 25 + t, k, BONE, "#ffbc34", 3.4 * (p == 3))
    g.crease([(17, 14 + t), (20, 18 + t), (18, 21 + t)], -2, smooth=False)
    for x, y in ((14, 39), (22, 42), (29, 40)):
        g.part(g.ell(x, y + t * .5, 2 - (x == 22) * .6, 2.6), FIRE, "round", bias=.4)
    return g.image()


def blood_imp(p):
    g = fig(); b = Man(g, p, 23, .84, 5)
    up = (8, 11, 1, 13)[p]
    for d in (-1, 1):
        batwing(g, 23 + d * 4, b.sy + 1, d, 19, up, CRIMSON, RED, 3, 13, -.2)
    g.part(g.limb([(21, 35), (12, 38), (8, 33 + b.s), (10, 28)], [3, 2.6, 2, 1.2]), RED, "round"); g.part(g.poly([(7.4, 29), (10, 23.6), (13, 28.4)]), RED, "bevel", bevel=1.1, bias=.4)
    b.legs(RED, DARK, 5, foot=4.6)
    b.torso(RED, 7.4, 5, .1, 3)
    for y in (24, 27, 30):
        g.crease([(20, y + 1), (24, y), (28, y + 1)], -1)
    x, y = b.head(RED, 7.4, 6.6)
    for d in (-1, 1):
        spike(g, x + d * 4.6, y - 4, d * 26, 9, 3.8, BONE, .2, -d * 2.4)
        g.part(g.poly([(x + d * 6, y - 2), (x + d * 12.4, y - 4), (x + d * 7, y + 2.6)]), RED, "bevel", bevel=1.1, bias=.2)
    eyes(g, x - 3, y - 2, "#ffe84c", 5, 3, 2)
    g.dots([(x - 4, y - 3), (x + 4, y - 3), (x - 1, y - 3), (x + 1, y - 3)], INK)
    if p == 3:
        mouth(g, x + .6, y + 3.6, 8, 5, 3)
    else:
        g.stroke([(x - 3, y + 3), (x, y + 4), (x + 4, y + 2.6)], INK, smooth=False); g.dots([(x - 2, y + 4), (x + 3, y + 4)], "#ffffff")
    for d in (-1, 1):
        h = b.at(d, d * 3 + (3 if p == 3 and d > 0 else 0), 8 - 13 * (p == 3 and d > 0))
        b.arm(d, RED, h, None, 4.6)
        for q in (-1, 0, 1):
            spike(g, *h, (180 if not (p == 3 and d > 0) else 20) + q * 28, 4, 1.7, BONE)
    if p == 3:
        flame(g, b.at(1, 6, -9)[0], b.at(1, 6, -6)[1], 12, 8, 1)
    return g.image()


ROBE = ramp("#0c0408", "#28101c", "#482030", "#703848", "#a46070", "#e0a8ac")


def shrine_cultist(p):
    """One of the shrine's: a robe, a mask of bone, a fire that comes when it's called."""
    g = fig(); b = Man(g, p, 21)
    b.robe(ROBE, 7.6, 12, ragged=True)
    b.arm(-1, ROBE, b.at(-1, 3, 11), SKIN)
    g.part(g.poly([(b.cx - 2.4 + b.lean, b.sy), (b.cx + 3 + b.lean, b.sy), (b.cx + 3.4, 41), (b.cx + .4, 44), (b.cx - 2.6, 41)]), RED, "bevel", bevel=1.4, bias=.1)
    for y in (24, 30, 36):
        g.dots([(b.cx, y), (b.cx - 1, y + 1), (b.cx + 1, y + 1), (b.cx, y + 2)], "#ffbc34")
    b.belt(LEATHER, BONE, y=30)
    x, y = b.hood(ROBE, DARK, 5)
    g.part(g.poly([(x - 3.4, y - 2.4), (x + 1, y - 4.4), (x + 5, y - 2.4), (x + 4.4, y + 3), (x + 1, y + 7.4), (x - 2.8, y + 3)]), BONE, "bevel", bevel=1.6, bias=.4)
    for ex in (-2, 3):
        g.dots([(x + ex, y - 1), (x + ex + 1, y - 1), (x + ex, y)], INK); g.px(x + ex, y - 1, "#ff6c3c")
    h = b.at(1, 6 + 2 * (p == 3), 5 - 7 * (p == 3))
    g.halo(h[0], h[1] - 4, 9, "#ff8c18", 100)
    flame(g, h[0] + 1, h[1] - 2, 12 + 6 * (p == 3), 9 + 3 * (p == 3), p)
    b.arm(1, ROBE, h, SKIN, 5.6)
    return g.image()


# ---- the Jade Garden

JADE = ramp("#02201c", "#0c5040", "#1c8464", "#48bc88", "#a4ecb8", "#f0fff0")


def komainu(p):
    """A lion-dog of grey stone, its mane in curls, a paw on nothing now."""
    wide = p == 3
    g, s = fig(wide), (0, 1.8, -1.8, 4)[p]
    x0 = 0 if not wide else 5
    g.shadow_on_floor(23 + x0, 45.4, 17, 2, 110)
    for x, y, r in ((6, 21, 5), (9, 15, 4.4), (4.6, 27, 4)):
        g.part(g.ell(x + x0, y, r), JADE, "round", bias=.1)
    for hx, d in ((13, -1), (31, 1)):
        g.part(g.limb([(hx + 3 + x0, 31), (hx + 3 + x0 + s * d, 43)], [8, 6]), STONE, "round", bias=-.5)
    g.part(g.poly([(9 + x0, 27), (14 + x0, 20), (28 + x0, 19), (37 + x0, 24), (36 + x0, 35), (24 + x0, 37), (12 + x0, 37)], smooth=True), STONE, "round", bias=0)
    for hx, d in ((12, 1), (30, -1)):
        xx = hx + x0 + s * d
        g.part(g.limb([(hx + x0, 29), (xx, 41)], [10, 7]), STONE, "round", bias=.2)
        g.part(g.poly([(xx - 3.8, 40), (xx + 4, 40), (xx + 6.4, 45.6), (xx - 3.8, 45.6)]), STONE, "bevel", bevel=1.8, bias=.3)
        for c in (1, 3.6):
            g.px(xx + c, 44, "#0c0e16")
    hx, hy = 33 + x0 + (5 if wide else 0), 17
    for a in range(0, 360, 36):
        P = along(hx - 3, hy + 2, a)
        g.part(g.ell(*P(10, 0), 4.2), JADE, "round", bias=.2)
    g.part(g.ell(hx - 1, hy + 1, 10), JADE, "round", bias=-.2)
    g.part(g.poly([(hx - 6, hy - 4), (hx - 1, hy - 8), (hx + 6, hy - 6), (hx + 12, hy - 1), (hx + 12, hy + 4), (hx + 4, hy + 7), (hx - 5, hy + 6)], smooth=False), STONE, "bevel", bevel=3, bias=.4)
    mouth(g, hx + 5, hy + 6 + wide, 12, 5 + 4 * wide, 4)
    g.part(g.poly([(hx + 7, hy - 3), (hx + 12.4, hy - 2.4), (hx + 12.4, hy + 1), (hx + 8, hy + 1)]), STONE, "bevel", bevel=1.4, bias=.6)
    g.part(g.limb([(hx - 3, hy - 5), (hx + 3, hy - 4.6), (hx + 6, hy - 6.6)], [3, 2.8, 1]), JADE, "round", bias=.6)
    lit(g, hx + 1, hy - 3, "#ffbc34", 3, 2)
    for d in (-6, 0):
        g.part(g.poly([(hx + d - 1, hy - 7), (hx + d + 1, hy - 13), (hx + d + 4, hy - 7)]), STONE, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(hx + 1, hy + 13, 2.4), GOLD, "round", bias=.4)
    if wide:
        for k in range(3):
            g.part(g.ring(hx + 10, hy + 5, 12 + k * 7, 3 - k * .4, a0=-34, a1=34), GHOST, "round", bias=.6, line=False)
    return g.image()


def oni_mask(p):
    """A red mask with nothing behind it but temper."""
    g, t = fig(), (0, -1, 1, 0)[p]
    o = 5 * (p == 3)
    for d in (-1, 1):     # its cords
        g.part(g.limb([(24 + d * 15, 20 + t), (24 + d * 19, 29 + t + (p == 1) * 2), (24 + d * 17, 39 + t)], [3, 2.6, 1.2]), GOLD, "round", bias=.1)
    g.part(g.poly([(7, 13 + t), (13, 7 + t), (24, 9 + t), (35, 7 + t), (41, 13 + t), (41, 26 + t), (36, 36 + t + o), (24, 42 + t + o), (12, 36 + t + o), (7, 26 + t)], smooth=False), RED, "bevel", bevel=6, bias=.1)
    for d in (-1, 1):
        spike(g, 24 + d * 9, 10 + t, d * 24, 13, 7, GOLD, .1, -d * 4)
        g.part(g.poly([(24 + d * 3, 17 + t), (24 + d * 8, 11 + t), (24 + d * 16, 11 + t), (24 + d * 12, 15.4 + t), (24 + d * 5, 20 + t)]), DARK, "bevel", bevel=1.4, bias=1)
        g.part(g.poly([(24 + d * 4, 20.4 + t), (24 + d * 14, 16.6 + t), (24 + d * 13, 22.4 + t), (24 + d * 6, 23.4 + t)]), YELLOW, "flat", bias=.8)
        g.dots([(24 + d * 8 - .5, 19 + t), (24 + d * 8 - .5, 20 + t), (24 + d * 8 - .5, 21 + t), (24 + d * 9 - .5, 20 + t)], INK)
        g.part(g.ell(24 + d * 12, 28 + t, 4, 3.4), RED, "round", bias=.6, line=False)
    g.part(g.poly([(20, 20 + t), (28, 20 + t), (30, 27 + t), (24, 29.4 + t), (18, 27 + t)]), RED, "bevel", bevel=2, bias=.6)
    g.dots([(21, 27 + t), (27, 27 + t)], INK)
    mouth(g, 24, 33 + t + o * .5, 22, 7 + o * 1.3, 6)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 6, 36 + t + o), (24 + d * 9.6, 35.6 + t + o), (24 + d * 9, 27.4 + t)]), BONE, "bevel", bevel=1.1, bias=.6)
    if p == 3:
        flame(g, 24, 38, 8, 12, 1, FIRE, 3, .4)
    return g.image()


def kitsune(p):
    """A white fox with a flame at the tip of every tail."""
    g, s = fig(), (0, 1.8, -1.8, 3)[p]
    g.shadow_on_floor(24, 45.4, 15, 1.8, 90)
    for k, (tx, ty, w) in enumerate(((3, 17, -.4), (8, 7, -.2), (18, 4, 0), (3, 28, .1))):
        q = math.sin(p * 2 + k) * 1.6
        g.part(g.limb([(15, 31), ((15 + tx) / 2 - 3 + q, (31 + ty) / 2 + 3), (tx + q, ty + 3)], [5, 8, 4]), WHITE, "round", bias=w)
        flame(g, tx + q, ty + 4, 7 + 2 * (p == 3), 5, p + k, PINK if k % 2 else CYAN, 2, .2)
    for hx, d in ((17, -1), (31, 1)):
        g.part(g.limb([(hx + 2, 34), (hx + 2 + s * d, 44.6)], [4.6, 2.6], smooth=False), WHITE, "round", bias=-.7)
    g.part(g.poly([(12, 32), (18, 26), (29, 25), (36, 28), (34, 37), (22, 38), (14, 38)], smooth=True), WHITE, "round", bias=-.1)
    for hx, d in ((15, 1), (30, -1)):
        g.part(g.limb([(hx, 34), (hx + s * d, 44.4)], [6.4, 3], smooth=False), WHITE, "round", bias=.1)
        g.part(g.poly([(hx + s * d - 1.6, 43), (hx + s * d + 1.8, 43), (hx + s * d + 3.6, 45.6), (hx + s * d - 1.6, 45.6)]), RED, "bevel", bevel=1)
    g.part(g.poly([(28, 28), (31, 21), (38, 22), (37, 33), (32, 36)]), WHITE, "bevel", bevel=2, bias=.4)
    x, y = 36, 19
    for d in (-5, 1):
        g.part(g.poly([(x + d - 1.4, y - 3), (x + d, y - 13), (x + d + 4.4, y - 4)]), WHITE, "bevel", bevel=1.4, bias=.1); g.part(g.poly([(x + d + .4, y - 4), (x + d + .8, y - 9.4), (x + d + 2.8, y - 4)]), RED, "flat", line=False, shadow=False)
    g.part(g.poly([(x - 7, y), (x - 4, y - 5), (x + 3, y - 5), (x + 7, y - 1), (x + 11.4, y + 3), (x + 9, y + 5), (x + 2, y + 6), (x - 4, y + 6)]), WHITE, "bevel", bevel=2.2, bias=.5)
    g.px(x + 11, y + 3, INK); g.dots([(x + 1, y), (x + 2, y), (x + 3, y - 1)], INK); g.px(x + 2, y - 1, "#ff3c5c"); g.stroke([(x, y - 2), (x + 3, y - 3)], "#dc3c34", smooth=False); g.dots([(x - 2, y - 3), (x - 1, y - 4)], "#dc3c34")
    g.part(g.ell(33, 32, 2.2), GOLD, "round", bias=.4)
    if p == 3:
        flame(g, 45, 23, 12, 7, 2, CYAN, 2, .3)
    return g.image()


def blossom_wisp(p):
    """A lotus with a light in it."""
    g, t = fig(), (0, -2, 1, 0)[p]
    o = (0, 1, 0, 5)[p]
    for d in (-1, 1):
        g.part(g.poly([(24, 34 + t), (24 + d * 9, 30 + t), (24 + d * 19, 35 + t), (24 + d * 11, 40 + t)]), LEAF, "bevel", bevel=2, bias=.1 - .4 * (d > 0))
    g.part(g.limb([(24, 36 + t), (22, 41 + t), (25, 45 + t * .5)], [4, 3, 1]), LEAF, "round")
    def petal(deg, ln, w, b):
        P = along(24, 33 + t, deg)
        g.part(g.poly([P(0, -w * .3), P(ln * .45, -w * .56), P(ln * .8, -w * .34), P(ln, 0), P(ln * .8, w * .34), P(ln * .45, w * .56), P(0, w * .3)]), PINK, "bevel", bevel=2.2, bias=b)
        g.crease([P(3, 0), P(ln * .8, 0)], 1, smooth=False)
    for deg, b in ((-24, -.5), (24, -.6), (0, -.3)):
        petal(deg * (1 + o * .1), 27 - o, 12, b)
    if o >= 5:
        g.part(g.ell(24, 20, 6.4), YELLOW, "round", bias=1); g.halo(24, 20, 10, "#fff094", 150)
    for deg, b in ((-52, 0), (52, -.2)):
        petal(deg + (o * 5 if deg > 0 else -o * 5), 23, 11, b)
    for deg, b in ((-82, .2), (82, -.1)):
        petal(deg + (o * 3 if deg > 0 else -o * 3), 17, 9, b)
    if o < 5:
        petal(-13, 21, 11, .3); petal(14, 21, 11, .2)
    eyes(g, 20, 27 + t, "#8c2c60", 6, 2, 2)
    return g.image()


# ---- the Dragon's Roost

SCALE = ramp("#2c0406", "#7c1410", "#c43818", "#f07030", "#ffb464", "#fff0c4")
EMBER = ramp("#1c0c0c", "#4c1c18", "#8c3420", "#cc5c2c", "#f8a050", "#ffe8b0")


def drake_head(g, x, y, k, open_, mat, bias=.4):
    """A dragon's head facing right, the back of its skull at (x, y)."""
    q = lambda a, b: (x + a * k, y + b * k)  # noqa: E731
    for a, b in ((0, -4), (3, -4.6)):
        spike(g, *q(a, b), -58 + a * 5, 9 * k, 3.4 * k, BONE, .1, -1.6)
    g.part(g.poly([q(1, 2), q(10, 3 + open_), q(14, 2.4 + open_ * 1.2), q(12, 5.4 + open_ * 1.2), q(3, 6.6 + open_ * .5)]), mat, "bevel", bevel=1.3, bias=bias - .5)
    if open_:
        g.part(g.poly([q(3, 1), q(14, 1), q(12, 3 + open_), q(4, 4 + open_ * .4)]), CRIMSON, "flat", bias=-1, line=False, shadow=False)
    g.part(g.poly([q(-4, -1), q(-1, -5.6), q(5, -5), q(9, -2.6), q(15.4, -2), q(16, 1.4), q(8, 2.6), q(1, 5), q(-4, 4)]), mat, "bevel", bevel=2.2 * k, bias=bias)
    for a in (7, 10, 13):
        g.part(g.poly([q(a - 1, 1.6), q(a + 1, 1.4), q(a, 4.2)]), BONE, "flat", bias=1.6, shadow=False, line=bool(open_))
    ex, ey = q(4, -2); lit(g, ex, ey, "#ffe84c", 2, 1); g.dots([(ex - 1, ey - 1), (ex, ey - 1), (ex + 1, ey - 1), (ex + 2, ey)], INK)
    g.px(*q(14, -1), INK)


def drakeling(p):
    """A young drake, all wings and appetite."""
    wide = p == 3
    g, t = fig(wide), (0, -2, 1, 0)[p]
    up = (13, 16, 0, 15)[p]
    batwing(g, 20, 23 + t, 1, 20, up - 2, EMBER, SCALE, 3, 14, -.7)
    g.part(g.limb([(16, 29 + t), (8, 34 + t), (4, 40 + t), (9, 44 + t * .5)], [7, 5, 3.4, 1]), SCALE, "round", bias=-.1); g.part(g.poly([(7, 41.6), (14, 41), (10, 46)]), EMBER, "bevel", bevel=1.1)
    for x in (20, 26):
        g.part(g.limb([(x, 33 + t), (x + 3, 38 + t), (x + 1, 42 + t)], [5.4, 3.6, 2.6]), SCALE, "round", bias=-.1); spike(g, x + 1, 42 + t, 120, 4, 1.8)
    g.part(g.poly([(13, 28 + t), (18, 21 + t), (29, 21 + t), (33, 27 + t), (28, 36 + t), (18, 36 + t)], smooth=True), SCALE, "round", bias=.1)
    g.part(g.poly([(24, 24 + t), (32, 25 + t), (28, 35 + t), (21, 36 + t)]), SAND, "bevel", bevel=1.6, bias=.2)
    for y in (28, 31, 34):
        g.crease([(23, y + t), (30, y - 1 + t)], -1, smooth=False)
    g.part(g.limb([(28, 25 + t), (31, 19 + t), (30, 14 + t)], [9, 7.4, 6.4]), SCALE, "round", bias=.2)
    batwing(g, 19, 24 + t, -1, 19, up, EMBER, SCALE, 3, 15, .1)
    drake_head(g, 30, 13 + t, .92, 4 * wide, SCALE)
    if wide:
        g.part(g.poly([(46, 17), (55, 13), (62, 14), (70, 9), (76, 12), (85, 10), (82, 16), (93, 19), (84, 23), (89, 30), (77, 29), (70, 32), (62, 27), (54, 26), (46, 20)], smooth=False), FIRE, "bevel", bevel=4, bias=-.4)
        g.part(g.poly([(47, 18), (57, 16.6), (68, 15), (80, 18.6), (70, 24), (58, 22.6), (47, 19.4)], smooth=True), FIRE, "round", bias=1.2, line=False, shadow=False)
    return g.image()


KOBOLD = ramp("#241008", "#64301a", "#a4562c", "#d88848", "#f8c484", "#fff0d0")


def kobold_hoarder(p):
    """A kobold bent under more gold than he can carry."""
    g = fig(); b = Man(g, p, 24, .86, 6, 1)
    g.part(g.limb([(20, 36), (12, 41), (4, 40 + b.s)], [5, 3.6, 1]), KOBOLD, "round", bias=-.2)
    g.part(g.poly([(3, 27), (6, 15), (13, 10), (21, 13), (24, 24), (20, 34), (9, 35)], smooth=True), LEATHER, "round", bias=.2)
    for x, y in ((9, 12), (13, 9), (17, 11), (11, 8)):
        g.part(g.ell(x, y, 3, 2.4), GOLD, "round", bias=.3)
    g.part(g.ell(16, 7, 2.4), RED, "round", bias=.7); g.crease([(6, 22), (12, 25), (20, 22)], -1); g.stroke([(9, 15), (14, 17), (19, 15)], "#dccfae")
    b.legs(KOBOLD, None, 5)
    b.torso(KOBOLD, 7, 5.6)
    g.part(g.poly([(22, 22), (30, 22), (30, 34), (22, 34)]), SAND, "bevel", bevel=1.8, bias=.1)
    b.belt(LEATHER, GOLD, w=6)
    x, y = b.hx + 2, b.hy
    g.part(g.poly([(x - 5, y - 2), (x - 12, y - 7), (x - 4, y + 2)]), KOBOLD, "bevel", bevel=1.2, bias=-.2)
    for a in (-3, 1):
        spike(g, x + a, y - 4, -34, 7, 2.8, BONE, .1)
    g.part(g.poly([(x - 6, y - 1), (x - 3, y - 6), (x + 3, y - 5), (x + 12, y), (x + 12, y + 3.6), (x + 3, y + 6), (x - 5, y + 5)]), KOBOLD, "bevel", bevel=2.4, bias=.4)
    lit(g, x + 2, y - 2, "#ffe84c", 2, 2); g.px(x + 3, y - 1, INK); g.px(x + 11, y, INK)
    g.stroke([(x + 3, y + 3), (x + 11, y + 3)], INK, smooth=False); g.dots([(x + 5, y + 4), (x + 8, y + 4)], "#ffffff")
    if p == 3:
        h = b.at(1, 5, -7); g.part(g.ell(h[0], h[1] - 5, 5), GOLD, "round", bias=.1); g.part(g.limb([(h[0] - 1, h[1] - 9), (h[0] + 2, h[1] - 12)], 1.6, smooth=False), WOOD, "flat"); star(g, h[0] + 3, h[1] - 13, 4.4, FIRE, 0, 1)
    else:
        h = b.at(1, 4, 9); g.part(g.ell(h[0] + 1, h[1] - 4, 3.6), GOLD, "round", bias=.4)
    b.arm(1, KOBOLD, h, KOBOLD, 5)
    return g.image()


def ember_wyvern(p):
    """Two wings, two legs and a furnace: it hangs over you, breathing."""
    g, t = fig(), (0, -2, 2, 0)[p]
    up = (12, 16, -3, 14)[p]
    for d in (-1, 1):
        batwing(g, 24 + d * 3, 22 + t, d, 21, up, FIRE if p == 3 else ORANGE, EMBER, 3, 15, -.6 + .3 * (d < 0))
    g.part(g.limb([(24, 30 + t), (21, 38 + t), (27, 43 + t), (33, 40 + t)], [8, 5, 3, 1]), EMBER, "round", bias=0); g.part(g.poly([(31, 42 + t), (37, 36 + t), (36, 42 + t)]), FIRE, "bevel", bevel=1.1)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 4, 31 + t), (24 + d * 7, 36 + t)], [5, 3.4], smooth=False), EMBER, "round", bias=.1)
        for q in (-1, 1):
            spike(g, 24 + d * 7, 36 + t, 180 + q * 26, 4.4, 1.8)
    g.part(g.poly([(17, 20 + t), (24, 16 + t), (31, 20 + t), (30, 29 + t), (24, 35 + t), (18, 29 + t)], smooth=True), EMBER, "round", bias=.1)
    g.part(g.poly([(21, 20 + t), (27, 20 + t), (28, 27 + t), (24, 33 + t), (20, 27 + t)]), FIRE, "bevel", bevel=2, bias=-.1)
    for y in (23, 26, 29):
        g.crease([(21, y + t), (24, y + 1 + t), (27, y + t)], -1)
    g.part(g.limb([(24, 20 + t), (25, 15 + t), (24, 11 + t)], [8, 6.4, 6]), EMBER, "round", bias=.2)
    drake_head(g, 23, 10 + t, .94, 3.6 * (p == 3), EMBER)
    if p == 3:
        flame(g, 42, 21, 14, 9, 1, FIRE, 3, .3)
    return g.image()


def chest(g, x, y, w, h, open_, wood=WOOD, band=GOLD, tongue=True, eye="#ffe84c", gold=True):
    """A treasure chest standing on (x, y), its lid lifted by `open_`: over 3 and there are teeth."""
    top = y - h
    if gold and not open_ > 5:
        for k in range(5):
            g.part(g.ell(x - w * .34 + k * w * .17, top - 1 - (k % 2) * 1.6 - (1.5 if k == 2 else 0) - open_ * .2, 3, 2.4), GOLD, "round", bias=.4)
    lid = top - open_
    if open_ > 5:
        g.part(g.poly([(x - w * .46, top + 1), (x - w * .48, lid - 2), (x + w * .48, lid - 2), (x + w * .46, top + 1)]), DARK, "flat", bias=-1.4)
        for d in (-1, 1):
            g.part(g.ell(x + d * w * .22, lid + open_ * .42, 2.6, 2.2), DARK, "flat", bias=-1, line=False, shadow=False); lit(g, x + d * w * .22 - 1, lid + open_ * .4, eye, 3, 2)
    g.part(g.poly([(x - w / 2, top), (x + w / 2, top), (x + w * .46, y), (x - w * .46, y)]), wood, "bevel", bevel=2)
    for k in (.33, .66):
        g.crease([(x - w * .46, top + h * k), (x + w * .46, top + h * k)], -1, smooth=False)
    g.part(g.poly([(x - w * .52, lid), (x - w * .5, lid - h * .34), (x - w * .34, lid - h * .62), (x + w * .34, lid - h * .62), (x + w * .5, lid - h * .34), (x + w * .52, lid)]), wood, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.poly([(x + d * w * .33 - 1.6, top), (x + d * w * .33 + 1.6, top), (x + d * w * .32 + 1.6, y), (x + d * w * .32 - 1.6, y)]), band, "bevel", bevel=1)
        g.part(g.poly([(x + d * w * .33 - 1.6, lid), (x + d * w * .33 + 1.6, lid), (x + d * w * .28 + 1.6, lid - h * .6), (x + d * w * .28 - 1.6, lid - h * .6)]), band, "bevel", bevel=1, bias=.3)
    g.part(g.poly([(x - w * .52, lid - 1.4), (x + w * .52, lid - 1.4), (x + w * .52, lid + 1.4), (x - w * .52, lid + 1.4)]), band, "bevel", bevel=1)
    g.part(g.poly([(x - w * .51, top - 1), (x + w * .51, top - 1), (x + w * .51, top + 1.8), (x - w * .51, top + 1.8)]), band, "bevel", bevel=1, bias=-.2)
    if open_ > 5:
        n = 6
        for k in range(n):
            tx = x - w * .42 + w * .84 * (k + .5) / n
            g.part(g.poly([(tx - 2, lid + 1), (tx + 2, lid + 1), (tx, lid + 6.4)]), BONE, "bevel", bevel=1, bias=.5)
            g.part(g.poly([(tx - 2, top - .6), (tx + 2, top - .6), (tx, top - 5)]), BONE, "bevel", bevel=1, bias=.3)
        if tongue:
            g.part(g.limb([(x, top - 1), (x + 5, top + 3), (x + 9, top + 9), (x + 14, top + 8)], [6, 5.4, 5, 2]), PINK, "round", bias=0)
    else:
        g.part(g.poly([(x - 2.6, top - 2), (x + 2.6, top - 2), (x + 2.6, top + 3.6), (x, top + 5.4), (x - 2.6, top + 3.6)]), band, "bevel", bevel=1.1, bias=.5); g.dots([(x - .5, top), (x - .5, top + 1)], INK)


def hoard_mimic(p):
    """The best chest in the hoard. It noticed you first."""
    g = fig()
    g.shadow_on_floor(24, 45.4, 18, 2, 110)
    for x, y in ((6, 43), (12, 45), (37, 44.4), (43, 45), (30, 45.4)):
        g.part(g.ell(x, y, 3, 1.8), GOLD, "round", bias=.4)
    if p == 0:
        chest(g, 24, 45, 32, 16, 2)
    else:
        for d in (-1, 1):
            g.part(g.limb([(24 + d * 10, 40), (24 + d * 13 + (p == 1) * 2, 45)], [6, 4], smooth=False), EMBER, "round"); spike(g, 24 + d * 13 + (p == 1) * 2, 44, 110, 4, 2)
        chest(g, 24, 43 - (p == 1), 32, 14, (0, 8, 10, 15)[p])
    return g.image()


# ---- the Forgotten Kingdom

DUSKSTEEL = ramp("#06080e", "#1a2230", "#323e52", "#546880", "#8ca4b8", "#dcecf4")
WISPGREEN = "#5cf4dc"
SOULFIRE = ramp("#043c40", "#0c8c88", "#2cd8c4", "#8cfce4", "#e4fff8", "#ffffff")


def shattered_knight(p):
    """A knight of the lost king: struck to pieces, and held together by not having noticed."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21, 1.1)
    l = b.lean
    b.cape(TEAL, 13, 42, -.6)
    b.legs(DUSKSTEEL, DUSKSTEEL, 6.4)
    g.part(g.limb([(b.cx + l, b.sy), (b.cx, 34)], 9, smooth=False), SOULFIRE, "round", bias=-.2)
    b.torso(DUSKSTEEL, 8.4, 6.4)
    for pts in ([(-6, -2), (-1, 4), (-4, 8), (1, 13)], [(-1, 4), (6, 3), (8, 7)], [(-4, 8), (-8, 9)]):
        g.stroke([(b.cx + l + x, b.sy + y) for x, y in pts], WISPGREEN, smooth=False)
        g.stroke([(b.cx + l + x + 1, b.sy + y) for x, y in pts], "#043c40", smooth=False)
    b.belt(LEATHER, GOLD)
    b.arm(-1, DUSKSTEEL, b.at(-1, -3, 11), DUSKSTEEL, 5.6)
    g.part(g.ell(b.cx - 11 + l, b.sy - 3, 5, 4), DUSKSTEEL, "round", bias=.2)
    x, y = b.hx, b.hy - 1
    g.halo(x, y + 8, 5, WISPGREEN, 160)
    g.part(g.poly([(x - 7, y - 3), (x - 3, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 8, y + 4), (x + 3, y + 7.4), (x - 5, y + 6.6), (x - 7, y + 3)]), DUSKSTEEL, "round", bias=.6, gain=1.2)
    g.part(g.poly([(x - 1, y - 2), (x + 8.4, y - 1), (x + 8, y + 1.4), (x - 1, y + .8)]), DARK, "flat", bias=-1.4, shadow=False); lit(g, x + 2, y - 1, WISPGREEN, 2, 1); lit(g, x + 6, y, WISPGREEN, 1, 1)
    g.stroke([(x - 4, y - 7), (x - 1, y - 4), (x - 3, y - 1)], WISPGREEN, smooth=False)
    for d, a in ((-1, -40), (1, 30)):
        spike(g, x + d * 6, y - 5, a, 9, 3.4, GOLD, 0, d * 2)
    if wide:
        P = along(44, 23, 86); ln = 31
    else:
        P = along(b.cx + 15, 28 + b.t, 12); ln = 20
    g.part(g.limb([P(-4, 0), P(2, 0)], 2.4, smooth=False), LEATHER, "round")
    g.part(g.poly([P(2, -3), P(ln * .5, -3), P(ln * .54, 0), P(ln * .5, 3), P(2, 3)]), DUSKSTEEL, "bevel", bevel=1.5, bias=.7)
    g.part(g.poly([P(ln * .66, -3), P(ln * .84, -3), P(ln, 0), P(ln * .84, 3), P(ln * .62, 3), P(ln * .7, 0)]), DUSKSTEEL, "bevel", bevel=1.5, bias=.7)
    g.stroke([P(ln * .52, 0), P(ln * .7, 0)], WISPGREEN, smooth=False)
    g.part(g.poly([P(0, -5), P(2.6, -5), P(2.6, 5), P(0, 5)]), GOLD, "bevel", bevel=1)
    b.arm(1, DUSKSTEEL, P(-1, 0), DUSKSTEEL, 5.6, pad=DUSKSTEEL)
    return g.image()


def forgotten_mage(p):
    """A court mage, still teaching. The lesson is you."""
    g = fig(); b = Man(g, p, 20)
    b.robe(VIOLET, 7.4, 12, ragged=True, bias=-.1)
    g.part(g.poly([(b.cx - 3 + b.lean, b.sy - 1), (b.cx + 4 + b.lean, b.sy - 1), (b.cx + 5, 43), (b.cx - 3, 43)]), NAVY, "bevel", bevel=1.4, bias=.3)
    for y in (25, 31, 37):
        g.dots([(b.cx, y), (b.cx + 1, y), (b.cx, y + 2), (b.cx + 1, y + 2), (b.cx - 1, y + 1), (b.cx + 2, y + 1)], "#5cf4dc")
    b.arm(-1, VIOLET, b.at(-1, 1, 11), GHOST, 5.6)
    sx = b.cx + 16
    top = staff(g, sx, 27, 3, 20, 18, 2.6, IRON)
    for d in (-1, 1):
        spike(g, top[0], top[1] + 3, d * 48, 7, 2.6, GOLD, .2, -d * 4)
    g.part(g.ell(top[0], top[1] - .6, 3.6 + (p == 3) * 1.4), SOULFIRE, "round", bias=.6); g.halo(top[0], top[1], 8, WISPGREEN, 110)
    x, y = b.hood(VIOLET, DARK, 6)
    g.stroke([(x - 6, y - 4), (x + 1, y - 7), (x + 7, y - 4)], "#f0bc44")
    eyes(g, x - 2, y, WISPGREEN, 5, 2, 2)
    b.arm(1, VIOLET, (sx, 26), GHOST, 5.6)
    if p == 3:
        g.part(g.ell(38, 38, 7.6), VIOLET, "round", bias=.4); star(g, 38, 38, 6, SOULFIRE, 20, .8)
    else:
        g.part(g.poly([(31, 35), (37, 33), (43, 35), (43, 42), (37, 40), (31, 42)]), LEATHER, "bevel", bevel=1.2); g.part(g.poly([(32, 34), (37, 32), (42, 34), (42, 40), (37, 38.4), (32, 40)]), CLOTH, "bevel", bevel=1, bias=.4); g.crease([(37, 32), (37, 38)], -2, smooth=False)
    return g.image()


def stone_gargoyle(p):
    """Off the king's roof, its trident with it."""
    g = fig(); b = Man(g, p, 22, .96, 3)
    up = (12, 15, 5, 16)[p]
    for d in (-1, 1):
        batwing(g, 22 + d * 5, b.sy, d, 19, up, GREY, STONE, 3, 15, -.3)
    b.legs(STONE, None, 6)
    b.torso(STONE, 8, 5.4)
    for y in (25, 28, 31):
        g.crease([(18, y), (22, y + 1), (26, y)], -1)
    x, y = b.head(STONE, 6.8, 6.4)
    for d in (-1, 1):
        spike(g, x + d * 5, y - 3, d * 42, 9, 4, STONE, .2, -d * 4)
    g.part(g.poly([(x - 1, y), (x + 8, y + .6), (x + 8, y + 4.6), (x, y + 6)]), STONE, "bevel", bevel=1.6, bias=.6)
    eyes(g, x - 2, y - 2, "#5cf4dc", 5, 2, 2); g.stroke([(x + 1, y + 4), (x + 7, y + 4)], INK, smooth=False); g.dots([(x + 2, y + 5), (x + 6, y + 5)], "#ffffff")
    for px_, py in ((15, 24), (29, 33), (18, 36)):
        g.part(g.ell(px_, py, 2.2, 1.4), MOSS, "round", bias=.4, line=False)
    b.arm(-1, STONE, b.at(-1, -1, 10), STONE)
    deg = 60 if p == 3 else 6
    hx, hy = (37, 23) if p == 3 else (b.cx + 14, 28)
    P = along(hx, hy, deg)
    a, c = (-20, 6) if p == 3 else (-17, 13)
    g.part(g.limb([P(a, 0), P(c, 0)], 2.4, smooth=False), IRON, "round", bias=.4)
    g.part(g.limb([P(c + 4, -4), P(c - 1, -3), P(c - 1, 3), P(c + 4, 4)], 2, smooth=False), CYAN, "round", bias=.1)
    for v in (-4, 0, 4):
        g.part(g.poly([P(c, v - 1.2), P(c + 7, v), P(c, v + 1.2)]), CYAN, "bevel", bevel=.9, bias=.5)
    b.arm(1, STONE, P(0, 0), STONE)
    return g.image()


def soul_lantern(p):
    """A lantern no one carries, someone inside it."""
    g, t = fig(), (0, -2, 1, 0)[p]
    r = (0, 1, -1, 0)[p]
    g.part(g.ring(24 + r, 7 + t, 5, 2.4), GOLD, "round", bias=.1)
    g.part(g.poly([(13, 16 + t), (19 + r, 9 + t), (29 + r, 9 + t), (35, 16 + t)]), DUSKSTEEL, "bevel", bevel=2, bias=.4)
    g.part(g.poly([(14, 16 + t), (34, 16 + t), (36, 26 + t), (33, 36 + t), (15, 36 + t), (12, 26 + t)]), SOULFIRE, "round", bias=-.5 + (p == 3) * .6)
    flame(g, 24, 35 + t, 15, 12, p, SOULFIRE, 3, .2)
    for ex in (20, 26):
        g.part(g.ell(ex + .5, 25 + t, 2, 2.8), DARK, "flat", bias=-1.2, line=False, shadow=False)
    g.part(g.ell(24, 31.4 + t, 1.8 + (p == 3), 1.8 + 1.6 * (p == 3)), DARK, "flat", bias=-1.2, line=False, shadow=False)
    for x0, x1 in ((14, 12), (34, 36)):
        g.part(g.limb([(x0, 16 + t), (x1, 26 + t), (x0 + (24 - x0) * .08, 36 + t)], 2.6), DUSKSTEEL, "round", bias=.5)
    g.part(g.poly([(12, 35 + t), (36, 35 + t), (33, 40 + t), (15, 40 + t)]), DUSKSTEEL, "bevel", bevel=1.8, bias=.2)
    g.part(g.poly([(11, 14.6 + t), (37, 14.6 + t), (37, 17.4 + t), (11, 17.4 + t)]), GOLD, "bevel", bevel=1.1)
    for x in (16, 24, 32):
        g.part(g.limb([(x, 39 + t), (x + r, 43 + t + (x == 24) * 2)], [2.4, .8], smooth=False), GOLD, "round", bias=.3)
    if p == 3:
        for d in (-1, 1):
            flame(g, 24 + d * 18, 30, 12, 7, 1, SOULFIRE, 2, .4)
    return g.image()


SPRITES = {
    "R2 Scarab": scarab, "R2 Tomb Mummy": tomb_mummy, "R2 Jackal Guard": jackal_guard, "R2 Sun Obelisk": sun_idol,
    "R2 Bone Flayer": bone_flayer, "R2 Skull Wisp": skull_wisp, "R2 Blood Imp": blood_imp, "R2 Shrine Cultist": shrine_cultist,
    "R2 Komainu": komainu, "R2 Oni Mask": oni_mask, "R2 Kitsune Spirit": kitsune, "R2 Lantern Wisp": blossom_wisp,
    "R2 Drakeling": drakeling, "R2 Magma Salamander": kobold_hoarder, "R2 Ember Wyrm": ember_wyvern, "R2 Obsidian Golem": hoard_mimic,
    "R2 Shattered Knight": shattered_knight, "R2 Forgotten Mage": forgotten_mage, "R2 Stone Gargoyle": stone_gargoyle, "R2 Soul Lantern": soul_lantern,
}
