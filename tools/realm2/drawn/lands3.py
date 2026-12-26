"""The Honey Meadow, the Gilded Bazaar, the Astral Steppe, the Blighted Grove and the Frozen Barrows."""
import math

from ice_tomb import dead

from .kit import *  # noqa: F401,F403
from .kit import along, Man
from .lands2 import chest

HONEY = ramp("#3c1c04", "#a05c08", "#e89c14", "#ffcc3c", "#fff08c", "#ffffff")
AMBER = ramp("#2c0c02", "#7c3006", "#c86410", "#f49c28", "#ffd070", "#fff8d0")
BEE = ramp("#0c0808", "#1e1614", "#362824", "#543f38", "#7c6458", "#b89c8c")


# ---- the Honey Meadow

def bee(g, x, y, k, p, light, dark, eye="#0a0810", sting=6.0, stripes=3, mandible=False):
    """A bee or hornet in flight, facing right: (x, y) the middle of its chest."""
    q = lambda a, b: (x + a * k, y + b * k)  # noqa: E731
    beat = (0, 24, -26, 10)[p]
    for d, a in ((0, -36), (1, -8)):
        wing(g, *q(-2 + d * 2, -5), a - beat * (1 if d else .7), 19 * k, 10 * k, WHITE if d else GHOST)
    # the abdomen, curled under when it stings
    tip = (-16, 12) if p != 3 else (-4, 17)
    mid = (-11, 3) if p != 3 else (-10, 7)
    a, b = q(*mid), q(*tip)
    P = along(*q(*tip), math.degrees(math.atan2(tip[0] - mid[0], -(tip[1] - mid[1]))))
    g.part(g.poly([P(-1, -1.6 * k), P(sting * k, 0), P(-1, 1.6 * k)]), STEEL, "bevel", bevel=1, bias=.6)
    pts = [q(-5, 0), a, b]
    ws = [10 * k, 13 * k, 5 * k]
    g.part(g.limb(pts, ws), light, "round", bias=.1)
    for i in range(stripes):
        t = .34 + i * .24
        if t < .5:
            u = t / .5; c0, c1, w = pts[0], pts[1], ws[0] + (ws[1] - ws[0]) * u
        else:
            u = (t - .5) / .5; c0, c1, w = pts[1], pts[2], ws[1] + (ws[2] - ws[1]) * u
        cx, cy = c0[0] + (c1[0] - c0[0]) * u, c0[1] + (c1[1] - c0[1]) * u
        S = along(cx, cy, math.degrees(math.atan2(c1[0] - c0[0], -(c1[1] - c0[1]))))
        g.part(g.poly([S(-1.3 * k, -w * .5), S(1.3 * k, -w * .5), S(1.9 * k, 0), S(1.3 * k, w * .5), S(-1.3 * k, w * .5), S(-.7 * k, 0)]), dark, "bevel", bevel=1.2, bias=.4, line=False, shadow=False)
    for i, a in enumerate((-3, 1, 4)):
        g.part(g.limb([q(a, 4), q(a + 1, 9), q(a + (3 if p == 3 else -1) + i, 13 - (p == 3) * 2)], [2.2 * k, 1.8 * k, .8], smooth=False), dark, "round", bias=.3)
    g.part(g.ell(*q(0, 0), 7 * k, 6.4 * k), light, "round", bias=.2)
    for c in range(6):     # the ruff
        A = along(*q(1, 0), 20 + c * 28)
        g.part(g.poly([A(4 * k, -2 * k), A(8.4 * k, 0), A(4 * k, 2 * k)]), CLOTH if light is HONEY else dark, "bevel", bevel=1, bias=.5, shadow=False)
    hx, hy = q(9.6, -1.6)
    for d in (0, 3):
        g.part(g.limb([(hx + d * k, hy - 4 * k), (hx + (3 + d) * k, hy - 9 * k), (hx + (7 + d) * k, hy - 9.6 * k)], [1.8 * k, 1.6 * k, 2 * k]), dark, "round", bias=.4)
    g.part(g.ell(hx, hy, 5.8 * k, 5.6 * k), light if not mandible else dark, "round", bias=.5)
    g.part(g.ell(hx + 2.2 * k, hy - .6 * k, 2.8 * k, 3.6 * k), DARK if not mandible else RED, "round", bias=.4 if mandible else -.4)
    g.dots([(hx + 1.6 * k, hy - 2.4 * k), (hx + 1.6 * k + 1, hy - 2.4 * k)], "#ffffff")
    if mandible:
        for s in (-1, 1):
            spike(g, hx + 4 * k, hy + 3 * k, 130 + s * 24, 5 * k, 2 * k, BONE)


def worker_bee(p):
    g = fig(); bee(g, 24, 22 + (0, -2, 2, 0)[p], 1.06, p, HONEY, BEE, sting=5)
    return g.image()


HORNET = ramp("#240804", "#701c0a", "#bc4414", "#f07c28", "#ffb868", "#fff0d0")


def hornet_drone(p):
    g = fig(); bee(g, 25, 21 + (0, -2, 2, 0)[p], 1.16, p, HORNET, BEE, sting=9, stripes=4, mandible=True)
    return g.image()


def slime(g, x, y, w, h, mat, inner=None, drips=(), bias=0.1):
    """A heap of something wet standing on (x, y)."""
    g.part(g.poly([(x - w, y), (x - w * 1.02, y - h * .3), (x - w * .74, y - h * .74), (x - w * .1, y - h), (x + w * .6, y - h * .84), (x + w * .98, y - h * .36), (x + w, y)], smooth=False), mat, "round", bias=bias, gain=1.1)
    for dx, r in drips:
        g.part(g.ell(x + dx, y - r * .4, r * 1.5, r * .9), mat, "round", bias=bias + .3, shadow=False)
    g.dots([(x - w * .5, y - h * .72), (x - w * .5 + 1, y - h * .72), (x - w * .5, y - h * .72 + 1), (x - w * .5 - 1, y - h * .72 + 1), (x - w * .5 - 1, y - h * .72 + 2)], "#ffffff")


def honey_slime(p):
    """Honey that ate the bee."""
    g = fig()
    w, h = ((17, 26), (18.6, 23), (16, 28), (15, 34))[p]
    g.shadow_on_floor(24, 45.4, 19, 2, 110)
    slime(g, 24, 45.4, w, h, HONEY, drips=((-15, 3), (13, 4), (4, 3)))
    top = 45 - h
    g.part(g.ell(31, top + h * .56, 4.4, 3.4), AMBER, "round", bias=0, line=False)
    g.part(g.limb([(28, top + h * .5), (34, top + h * .6)], 1.6, smooth=False), BEE, "flat", line=False)
    for x, y in ((14, 38), (36, 33), (19, top + 6), (28, 41)):
        g.part(g.ell(x, y, 1.6), HONEY, "flat", bias=2, line=False, shadow=False)
    for ex in (17, 25):
        g.part(g.ell(ex + .5, top + h * .4, 2.2, 3), AMBER, "flat", bias=-3, line=False, shadow=False); g.px(ex + .5, top + h * .4 - 2, "#ffffff")
    if p == 3:
        g.part(g.ell(22, top + h * .62, 5, 4), AMBER, "flat", bias=-3, shadow=False); g.dots([(20, top + h * .62 + 2), (22, top + h * .62 + 3), (24, top + h * .62 + 2)], "#fff08c")
    else:
        g.stroke([(19, top + h * .58), (22, top + h * .62), (25, top + h * .58)], "#7c3006", smooth=False)
    wood = [(24, top + 3), (30, top - 6)]
    g.part(g.limb(wood, 2.4, smooth=False), WOOD, "round", bias=.3)
    for k in range(3):
        g.part(g.ell(31 + k * 1.5, top - 7 - k * 2.4, 4.4 - k * .5, 1.8, 28), WOOD, "round", bias=.5)
    g.part(g.limb([(29, top - 5), (28, top - 1), (29, top + 3)], [3, 2.4, 3]), HONEY, "round", bias=.6)
    return g.image()


def pollen_sprite(p):
    """A flower that got up."""
    g, t = fig(), (0, -2, 1, -1)[p]
    r = (0, 8, -8, 18)[p]
    for d in (-1, 1):
        wing(g, 24 + d * 4, 26 + t, d * (74 - (p % 2) * 22), 17, 9, WHITE)
    g.part(g.limb([(24, 24 + t), (24 + r * .1, 33 + t), (23, 38 + t)], [6, 7, 4]), LEAF, "round", bias=.1)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 2, 36 + t), (24 + d * 4, 41 + t), (24 + d * 5, 44 + t * .5)], [3, 2.4, 2.8]), LEAF, "round", bias=.2)
        g.part(g.limb([(24 + d * 3, 27 + t), (24 + d * 9, 31 + t - 9 * (p == 3)), (24 + d * 12, 28 + t - 12 * (p == 3))], [3, 2.4, 2.6]), LEAF, "round", bias=.3)
    n = 10
    for ring_, (rr, w, b) in enumerate(((15, 7.6, -.3), (12.4, 6.4, .3))):
        for k in range(n):
            P = along(24, 15 + t, k * 360 / n + r + ring_ * 18)
            g.part(g.poly([P(3, -w * .3), P(rr * .7, -w * .5), P(rr, 0), P(rr * .7, w * .5), P(3, w * .3)]), YELLOW if ring_ else ORANGE, "bevel", bevel=1.4, bias=b)
    g.part(g.ell(24, 15 + t, 7), WOOD, "round", bias=.4)
    for ex in (20, 26):
        g.dots([(ex, 13 + t), (ex + 1, 13 + t), (ex, 14 + t), (ex + 1, 14 + t), (ex, 15 + t), (ex + 1, 15 + t)], INK); g.px(ex, 13 + t, "#ffffff")
    if p == 3:
        g.part(g.ell(24.5, 19, 2, 1.8), CRIMSON, "flat", bias=-1, line=False, shadow=False)
    else:
        g.stroke([(22, 18 + t), (24, 19 + t), (26, 18 + t)], INK, smooth=False)
    return g.image()


# ---- the Gilded Bazaar

FURB = ramp("#180c08", "#40261a", "#6c442c", "#986846", "#c8987a", "#f0d0b0")


def hoard_rat(p):
    """A fat rat with a coin it will not give back, on a heap of the rest."""
    g, s = fig(), (0, 1.6, -1.6, 2)[p]
    g.shadow_on_floor(23, 45.4, 18, 2, 110)
    g.part(g.limb([(11, 38), (3, 40), (3, 31), (8 + s, 27)], [3.4, 2.8, 2.2, 1]), PINK, "round", bias=-.3)
    for hx, d in ((14, 1), (30, -1)):
        g.part(g.poly([(hx + s * d - 3, 42), (hx + s * d + 3, 42), (hx + s * d + 6, 45.6), (hx + s * d - 3, 45.6)]), PINK, "bevel", bevel=1.2, bias=-.3)
    g.part(g.poly([(6, 38), (9, 27), (18, 20), (28, 22), (34, 30), (32, 41), (20, 44), (10, 43)], smooth=True), FURB, "round", bias=.1)
    for a, c in (((13, 28), (11, 33)), ((19, 25), (17, 31)), ((25, 27), (24, 32))):
        g.crease([a, c], -1, smooth=False)
    g.part(g.poly([(13, 23), (24, 20), (27, 30), (16, 34)]), CRIMSON, "bevel", bevel=1.8, bias=.1); g.stroke([(13, 24), (16, 33), (27, 30)], "#f0bc44", smooth=False)
    x, y = 33, 26 - 2 * (p == 3)
    g.part(g.ell(x - 5, y - 6, 4.4), FURB, "round", bias=.1); g.part(g.ell(x - 5, y - 6, 2.4), PINK, "flat", line=False, shadow=False)
    g.part(g.poly([(x - 8, y - 1), (x - 3, y - 6), (x + 4, y - 4), (x + 12, y + 2), (x + 11, y + 5), (x + 3, y + 7), (x - 6, y + 6)], smooth=False), FURB, "bevel", bevel=2.6, bias=.4)
    g.part(g.ell(x + 1, y - 6, 4), FURB, "round", bias=.4); g.part(g.ell(x + 1, y - 6, 2.2), PINK, "flat", bias=.4, line=False, shadow=False)
    g.part(g.ell(x + 12, y + 2.4, 1.7), PINK, "round", bias=.6); lit(g, x + 3, y - 1, "#ff4c3c", 2, 2)
    g.part(g.poly([(x + 7, y + 5), (x + 9.6, y + 5), (x + 8.6, y + 9)]), BONE, "flat", bias=1.4, shadow=False)
    for e in (0, 2):
        g.stroke([(x + 9, y + 3 + e * .5), (x + 5, y + 4 + e)], "#f0d0b0", 220, smooth=False)
    cx, cy = 39, 38 - 13 * (p == 3) * 0
    g.part(g.ell(cx, cy, 5), GOLD, "round", bias=.4); g.part(g.ell(cx, cy, 2.8), GOLD, "flat", bias=-1, shadow=False); g.part(g.limb([(30, 36), (35, 38)], [4, 3.4], smooth=False), FURB, "round", bias=.4)
    for q, w in ((8, 45), (15, 45.4), (43, 45), (24, 45.4)):
        g.part(g.ell(q, w, 3, 1.6), GOLD, "round", bias=.3)
    return g.image()


def cutpurse(p):
    """Two knives and your purse."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21, .92, 3, 1)
    b.cape(PLUM, 14, 43, -.3)
    b.legs(NAVY, LEATHER, 5)
    h = b.at(-1, -5, 8); blade(g, *h, 208, 13, 3.4, STEEL, GOLD, guard=2.6); b.arm(-1, PLUM, h, LEATHER, 4.8)
    b.torso(LEATHER, 7, 5.4)
    g.part(g.limb([(b.cx - 5 + b.lean, b.sy - 1), (b.cx + 5, b.hip - 2)], 2, smooth=False), GOLD, "round", bias=-.2)
    b.belt(RED, None)
    g.part(g.ell(b.cx - 6, b.hip + 2, 3.4, 3.8), GOLD, "round", bias=0); g.stroke([(b.cx - 8, b.hip - 1), (b.cx - 5, b.hip - 1)], "#a41c24", smooth=False)
    x, y = b.hood(PLUM, DARK, 3)
    g.part(g.poly([(x - 4, y - 2.4), (x + 6, y - 2.4), (x + 6, y + 1.4), (x - 4, y + 1.4)]), TAN, "flat", bias=.6, line=False, shadow=False)
    g.part(g.poly([(x - 5, y + 1.4), (x + 6.6, y + 1.4), (x + 5, y + 7), (x, y + 8), (x - 4, y + 6)]), RED, "bevel", bevel=1.8, bias=.1)
    eyes(g, x - 2, y - 1, "#ffffff", 5, 2, 1, None); g.dots([(x - 1, y - 1), (x + 4, y - 1)], INK)
    if wide:
        blade(g, 42, 24, 88, 22, 4, STEEL, GOLD, guard=3); b.arm(1, PLUM, (41, 24), LEATHER, 4.8)
    else:
        h = b.at(1, 6, 7); blade(g, *h, 28, 14, 3.6, STEEL, GOLD, guard=2.6); b.arm(1, PLUM, h, LEATHER, 4.8)
    return g.image()


def bazaar_bruiser(p):
    """He's on the door. He is the door."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 23, 1.32, 1)
    g.part(g.poly([(12, 30), (34, 30), (36, 38), (34, 43), (24, 40), (13, 43), (10, 38)]), CRIMSON, "bevel", bevel=3, bias=.1)
    b.legs(CRIMSON, GOLD, 6.4, 5)
    def fist(x, y, r=5):
        g.part(g.ell(x, y, r), TAN, "round", bias=.4)
        g.part(g.poly([(x - r, y - 1.4), (x + r, y - 1.4), (x + r, y + 1.6), (x - r, y + 1.6)]), GOLD, "bevel", bevel=1, bias=.3)
    h = b.at(-1, -2, 13); b.arm(-1, TAN, h, None, 6.4); fist(*h)
    b.torso(TAN, 8.4, 6.8, .1, 4.6)
    l = b.lean
    g.crease([(b.cx - 7 + l, b.sy + 5), (b.cx + l, b.sy + 6), (b.cx + 7 + l, b.sy + 5)], -1); g.crease([(b.cx + l, b.sy), (b.cx + l * .5, b.sy + 12)], -1, smooth=False)
    for d in (-1, 1):
        g.part(g.poly([(b.cx + d * 5 + l, b.sy - 4), (b.cx + d * 11 + l, b.sy - 4), (b.cx + d * 9, b.hip - 1), (b.cx + d * 5.4, b.hip - 1)]), PLUM, "bevel", bevel=1.6, bias=.2 - .4 * (d < 0))
    b.belt(GOLD, RED, w=7.4)
    x, y = b.head(TAN, 6.4, 6.4)
    g.part(g.poly([(x - 7, y - 2), (x - 6, y - 7), (x, y - 10), (x + 6, y - 7), (x + 7.4, y - 2), (x, y - 3.4)]), CLOTH, "bevel", bevel=2, bias=.4); g.part(g.ell(x + 1, y - 5, 1.9), RED, "round", bias=.8)
    eyes(g, x - 2, y - 1, INK, 5, 2, 1, None); g.stroke([(x - 3, y - 2), (x, y - 1)], "#6c3a20", smooth=False); g.stroke([(x + 5, y - 2), (x + 2, y - 1)], "#6c3a20", smooth=False)
    g.part(g.poly([(x - 4, y + 2), (x + 5, y + 2), (x + 3.6, y + 7.4), (x - 2.4, y + 7.4)]), LEATHER, "bevel", bevel=1.6, bias=-.3); g.stroke([(x - 1, y + 3), (x + 3, y + 3)], "#f0bc8c", smooth=False)
    if wide:
        g.part(g.limb([(b.cx + 11 + l, b.sy), (45, 21), (56, 23)], [8, 8, 7]), TAN, "round", bias=.3); fist(60, 23, 7)
        star(g, 74, 23, 9, YELLOW, 0, .8); star(g, 74, 23, 6, WHITE, 45, .8)
    else:
        h = b.at(1, 3, 12); b.arm(1, TAN, h, None, 6.6); fist(*h, 5.2)
    return g.image()


GREMLIN = ramp("#1c1804", "#5c5010", "#988c24", "#ccc044", "#f4ec90", "#ffffff")


def gold_gremlin(p):
    """A gremlin that eats coins and wears a hat."""
    g = fig(); b = Man(g, p, 23, .84, 7)
    b.legs(GREMLIN, LEATHER, 5)
    b.torso(PLUM, 7.6, 6.6, .2)
    g.part(g.poly([(b.cx - 2 + b.lean, b.sy - 2), (b.cx + 4 + b.lean, b.sy - 2), (b.cx + 3, b.hip), (b.cx - 1, b.hip)]), CLOTH, "bevel", bevel=1.2, bias=-.2)
    for y in (24, 28):
        g.px(b.cx + 1, y, "#bc8420")
    b.arm(-1, PLUM, b.at(-1, -3, 8), GREMLIN, 4.6)
    x, y = b.hx, b.hy
    for d in (-1, 1):
        g.part(g.poly([(x + d * 5, y - 3), (x + d * 18, y - 8 + (p == 1) * 2), (x + d * 14, y - 1), (x + d * 6, y + 4)]), GREMLIN, "bevel", bevel=1.8, bias=.2 - .5 * (d < 0)); g.part(g.poly([(x + d * 7, y - 2), (x + d * 14, y - 5 + (p == 1) * 2), (x + d * 8, y + 2)]), PINK, "flat", bias=-.8, line=False, shadow=False)
    b.head(GREMLIN, 8, 7)
    for d in (-3.4, 3.4):
        g.part(g.ell(x + d + .6, y - 1, 3, 3.2), YELLOW, "round", bias=.8); g.dots([(x + d + 1, y - 1), (x + d + 1, y)], INK)
    if p == 3:
        mouth(g, x + 1, y + 4.6, 11, 6, 4)
    else:
        g.stroke([(x - 4, y + 3), (x, y + 5), (x + 6, y + 3)], INK, smooth=False); g.dots([(x - 2, y + 4), (x + 2, y + 5), (x + 5, y + 4)], "#ffffff")
    g.part(g.poly([(x - 9, y - 5), (x + 10, y - 6), (x + 9, y - 3), (x - 8, y - 2.4)]), PLUM, "bevel", bevel=1.2, bias=.3); g.part(g.poly([(x - 5, y - 5), (x - 5.4, y - 14), (x + 6, y - 15), (x + 6, y - 5.4)]), PLUM, "bevel", bevel=2, bias=.4); g.part(g.poly([(x - 5, y - 8), (x + 6, y - 8.6), (x + 6, y - 5.8), (x - 5, y - 5)]), GOLD, "bevel", bevel=1)
    h = b.at(1, 7, 6 - 12 * (p == 3))
    g.part(g.ell(h[0] + 1, h[1] - 4, 5), GOLD, "round", bias=.3); g.part(g.ell(h[0] + 1, h[1] - 4, 2.6), GOLD, "flat", bias=-1, shadow=False); b.arm(1, PLUM, h, GREMLIN, 4.6)
    return g.image()


# ---- the Astral Steppe

COSMOS = ramp("#040414", "#10143c", "#20286c", "#3848a4", "#6c84dc", "#c8d8ff")
STARLIGHT = ramp("#1c3c7c", "#4488d8", "#8cd0ff", "#d8f8ff", "#ffffff", "#ffffff")


def star_mote(p):
    """A splinter of a star, small stars round it."""
    g, t = fig(), (0, -2, 1, 0)[p]
    for k in range(3):
        a = k * 2.09 + p * .7
        if math.sin(a) < 0:
            star(g, 24 + math.cos(a) * 16, 24 + t + math.sin(a) * 7, 4, YELLOW, p * 15, .4)
    star(g, 24, 23 + t, 13 + (p == 3) * 3, COSMOS, 45, .8, inner=.44)
    star(g, 24, 23 + t, 20 + (p == 3) * 2, STARLIGHT, 0, .1, inner=.34)
    g.part(g.ell(24, 23 + t, 4.6), STARLIGHT, "round", bias=1, line=False, shadow=False)
    for ex in (22, 25):
        g.dots([(ex, 22 + t), (ex, 23 + t)], "#20286c")
    for k in range(3):
        a = k * 2.09 + p * .7
        if math.sin(a) >= 0:
            star(g, 24 + math.cos(a) * 16, 24 + t + math.sin(a) * 9, 4.6, YELLOW, p * 15, .6)
    return g.image()


def astral_sentinel(p):
    """Armour of night with the constellations still in it; under the hood, one bright line."""
    g = fig(); b = Man(g, p, 23, 1.16)
    b.robe(COSMOS, 8, 13, bias=0)
    for d in (-1, 1):
        b.arm(d, COSMOS, b.at(d, d * 1 - (3 if p == 3 and d > 0 else 0) * 0, 12), STEEL, 6)
    pts = [(16, 28), (19, 33), (25, 31), (30, 36), (27, 41), (19, 39)]
    g.stroke(pts, "#6c84dc", 200, smooth=False)
    for x, y in pts:
        g.dots([(x, y), (x + 1, y)], "#ffffff")
    g.part(g.poly([(b.cx - 2, b.sy + 1), (b.cx + 3, b.sy + 1), (b.cx + 3.4, 44), (b.cx - 2.4, 44)]), STARLIGHT, "bevel", bevel=1.4, bias=-.2)
    for d in (-1, 1):
        x0 = b.cx + d * 11
        g.part(g.poly([(x0 - d * 6, b.sy - 6), (x0 + d * 7, b.sy - 9), (x0 + d * 5, b.sy + 1), (x0 - d * 4, b.sy + 4)]), COSMOS, "bevel", bevel=2, bias=.7 - .5 * (d < 0)); g.stroke([(x0 - d * 5, b.sy - 5), (x0 + d * 6, b.sy - 8)], "#d8f8ff", smooth=False)
    x, y = b.hx, b.hy
    for d in (-1, 1):
        g.part(g.limb([(x + d * 5, y - 4), (x + d * 10, y - 7), (x + d * 9, y - 13)], [4, 3.4, .8]), STEEL, "round", bias=.5)
    g.part(g.poly([(x - 7, y - 3), (x - 3, y - 8), (x + 3, y - 8), (x + 7, y - 3), (x + 7, y + 5), (x, y + 9), (x - 7, y + 5)]), COSMOS, "bevel", bevel=2.6, bias=.8)
    g.part(g.poly([(x - 5, y - 1), (x + 5, y - 1), (x + 4, y + 2), (x - 4, y + 2)]), CYAN, "flat", bias=1.4, shadow=False); g.halo(x, y, 8, "#8cd0ff", 100)
    star(g, x, y - 6, 3.4, YELLOW, 0, 1)
    if p == 3:
        for d in (-1, 1):
            hx, hy = b.at(d, d * 1, 12); star(g, hx + d * 2, hy + 1, 7, STARLIGHT, 20, .6)
    return g.image()


def meteorling(p):
    """A small meteor that landed on its feet, still burning on top."""
    g, s = fig(), (0, 1.6, -1.6, 0)[p]
    t = (0, -1, 0, -3)[p]
    g.shadow_on_floor(24, 45.4, 13, 1.8, 110)
    flame(g, 21, 24 + t, 24, 27, p, FIRE, 5, -.1, -4)
    for d in (-1, 1):
        x = 24 + d * 7 + (s if d < 0 else -s)
        g.part(g.poly([(x - 4, 37), (x + 4, 37), (x + 5, 45.6), (x - 4.4, 45.6)]), PLUM, "bevel", bevel=2, bias=-.3)
        g.part(g.poly([(24 + d * 12, 24 + t), (24 + d * 18, 28 + t - (p == 3) * 8), (24 + d * 20, 35 + t - (p == 3) * 14), (24 + d * 14, 36 + t - (p == 3) * 10)]), PLUM, "bevel", bevel=2, bias=.1 - .3 * (d < 0))
    g.part(g.poly([(10, 27 + t), (14, 17 + t), (24, 13 + t), (34, 17 + t), (38, 27 + t), (35, 37 + t), (24, 41 + t), (13, 37 + t)]), PLUM, "bevel", bevel=5, bias=.1)
    for pts in ([(12, 24), (17, 26), (16, 32), (20, 37)], [(36, 25), (31, 28), (33, 33)], [(20, 15), (22, 19), (27, 18)]):
        g.stroke([(x, y + t) for x, y in pts], "#fc7c14", smooth=False); g.stroke([(x, y + 1 + t) for x, y in pts], "#6c1004", smooth=False)
    for x, y, r in ((31, 20, 2.4), (15, 21, 1.8), (28, 38, 2)):
        g.part(g.ell(x, y + t, r), DARK, "flat", bias=1.4, line=False, shadow=False)
    for ex in (18, 27):
        g.part(g.poly([(ex, 25 + t), (ex + 5, 26 + t), (ex + 4.4, 30 + t), (ex, 30 + t)]), FIRE, "flat", bias=.8)
        g.dots([(ex + 2, 27 + t), (ex + 2, 28 + t)], INK)
    if p == 3:
        mouth(g, 24.5, 35 + t, 11, 6, 4, inside=FIRE)
    else:
        g.stroke([(20, 34 + t), (24, 33 + t), (28, 34 + t)], "#ffbc34", smooth=False)
    return g.image()


def void_watcher(p):
    """A dark with eyes in it, and none of them blink together."""
    g, t = fig(), (0, -1, 1, 0)[p]
    for k in range(7):
        a = 60 + k * 40; s = math.sin(p * 2 + k * 1.4) * 9
        P = along(24, 24 + t, a + s); Q = along(24, 24 + t, a + s * 2.4)
        g.part(g.limb([P(9, 0), P(16, 0), Q(21, 0)], [7, 4.4, .8]), COSMOS, "round", bias=-.1 + .3 * (k % 2))
    g.part(g.poly([(9, 24 + t), (12, 13 + t), (24, 8 + t), (36, 13 + t), (39, 24 + t), (35, 35 + t), (24, 39 + t), (13, 35 + t)], smooth=True), COSMOS, "round", bias=0)
    for x, y in ((14, 20), (35, 28), (29, 36), (12, 29)):
        g.px(x, y + t, "#ffffff")
    eyeball(g, 24, 26 + t, 8.6, BLUE, 1.6, .06 * (p == 3), None)
    for i, (x, y, r) in enumerate(((13, 12, 5.4), (34, 11, 6), (38, 32, 4), (24, 8, 3.6))):
        if i == p:
            g.part(g.ell(x, y + t, r), COSMOS, "round", bias=.6); g.stroke([(x - r * .7, y + t), (x, y + 1 + t), (x + r * .6, y + t)], INK, smooth=False)
        else:
            eyeball(g, x, y + t, r, CYAN, 1, 0, None)
    return g.image()


# ---- the Blighted Grove

CAP = ramp("#180820", "#46204e", "#7c3c80", "#b464ac", "#eca4d8", "#ffe4f8")
ROT = ramp("#0c1006", "#28341a", "#4a5c2a", "#788c3c", "#b4c864", "#ecf8b0")
SPORE = "#d0ff5c"


def cap(g, x, y, w, h, mat=CAP, spots=5, bias=0.1, spot=MUSH):
    """A toadstool's cap, its rim at y."""
    g.part(g.ell(x, y, w * .94, h * .26), MUSH, "round", bias=-.7)
    g.part(g.poly([(x - w, y + .6), (x - w * .94, y - h * .36), (x - w * .56, y - h * .82), (x, y - h), (x + w * .56, y - h * .82), (x + w * .94, y - h * .36), (x + w, y + .6), (x + w * .5, y - h * .06), (x - w * .5, y - h * .06)], smooth=False), mat, "round", bias=bias, gain=1.1)
    for k in range(spots):
        sx, sy, r = ((-.5, .5, 2.6), (.08, .76, 2.4), (.52, .44, 2.8), (-.1, .32, 2), (-.78, .24, 1.6), (.8, .18, 1.6))[k]
        g.part(g.ell(x + sx * w, y - sy * h, r * w / 15, r * w / 19), spot, "round", bias=.7, line=False, shadow=False)


def spore_puff(p):
    """A puffball, very full."""
    g = fig(); w, h = ((14, 25), (15, 23), (13.4, 27), (17, 30))[p]
    g.shadow_on_floor(24, 45.4, 14, 1.8, 100)
    g.part(g.poly([(18, 45.6), (17, 38), (31, 38), (30, 45.6)]), MUSH, "bevel", bevel=2, bias=-.4)
    g.part(g.ell(24, 43 - h / 2, w, h / 2), MUSH, "round", bias=.1)
    for x, y, r in ((14, 22, 2), (33, 25, 2.4), (18, 35, 1.8), (30, 35, 2), (24, 38, 1.6)):
        g.part(g.ell(x, y, r, r * .8), CAP, "round", bias=.3, line=False)
    top = 43 - h
    g.part(g.ell(24, top + 2, 4.4, 2.4), CAP, "round"); g.part(g.ell(24, top + 2, 2.4, 1.1), DARK, "flat", bias=-1, line=False, shadow=False)
    for ex in (19, 27):
        g.dots([(ex, top + h * .5), (ex + 1, top + h * .5), (ex, top + h * .5 + 1), (ex + 1, top + h * .5 + 1), (ex, top + h * .5 - 1), (ex + 1, top + h * .5 - 1)], "#46204e"); g.px(ex, top + h * .5 - 1, "#ffffff")
    g.dots([(16, top + h * .66), (17, top + h * .66), (30, top + h * .66), (31, top + h * .66)], "#eca4d8")
    if p == 3:
        g.part(g.ell(24.4, top + h * .68, 2.4), CRIMSON, "flat", bias=-1, shadow=False)
        for x, y, r in ((18, 8, 3.4), (25, 5, 4), (32, 8.6, 3.2), (24, 11, 3)):
            g.part(g.ell(x, y, r), MOSS, "round", bias=.8)
    else:
        g.stroke([(22, top + h * .64), (24, top + h * .68), (26, top + h * .64)], "#46204e", smooth=False)
    return g.image()


def rot_shambler(p):
    """A dead tree's worth of rot, walking."""
    g = fig(); s = (0, 1.4, -1.4, 0)[p]; t = (0, 1, 0, 0)[p]
    g.shadow_on_floor(23, 45.4, 15, 1.8, 110)
    for d in (-1, 1):
        x = 23 + d * 6 + (s if d < 0 else -s)
        g.part(g.limb([(23 + d * 4, 33), (x, 42)], [9, 7.4]), WOOD, "round", bias=-.2)
        for q in (-3, 0, 3):
            g.part(g.limb([(x + q * .6, 42), (x + q * 1.6, 45.4)], [3.4, 1.2], smooth=False), WOOD, "round", bias=.1)
    g.part(g.poly([(11, 19 + t), (17, 11 + t), (30, 11 + t), (36, 19 + t), (33, 31), (30, 38), (16, 38), (13, 31)], smooth=True), ROT, "round", bias=-.1)
    for pts in ([(17, 14), (15, 24), (18, 35)], [(29, 14), (32, 24), (28, 35)], [(23, 27), (22, 36)]):
        g.crease([(x, y + t) for x, y in pts], -1)
    for d in (-1, 1):
        up = 12 * (p == 3) * (d > 0)
        e = (23 + d * 18, 25 + t - up); h = (23 + d * (17 + (4 if up else 0)), 36 + t - up * 1.7)
        g.part(g.limb([(23 + d * 11, 19 + t), e, h], [8, 6.4, 5]), WOOD, "round", bias=.1 - .4 * (d < 0))
        for q in (-1, 0, 1):
            spike(g, *h, (180 if not up else 40) - d * 10 + q * 30, 7, 2.4, WOOD, .3)
    g.part(g.ell(23.6, 19 + t, 8, 7.4), DARK, "flat", bias=-.6)
    eyes(g, 19, 17 + t, SPORE, 6, 3, 3); g.halo(24, 18 + t, 9, SPORE, 70)
    mouth(g, 24, 28 + t, 13, 4 + 4 * (p == 3), 5, inside=DARK)
    for x, y, w, h in ((14, 13, 7, 6), (32, 14, 6.4, 5.6), (22, 9, 9, 7)):
        cap(g, x, y + t, w, h, spots=3)
    for x, y in ((12, 31), (34, 27), (28, 37)):
        g.part(g.ell(x, y, 2.4, 1.6), CAP, "round", bias=.4)
    return g.image()


def shroom_brute(p):
    """A toadstool with arms, and somewhere to be."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 22, 1.2, 4)
    b.legs(MUSH, ROT, 6.4)
    b.arm(-1, MUSH, b.at(-1, -3, 11), MUSH, 6.6)
    b.torso(MUSH, 8.4, 8.6, 0, 6, "round")
    b.belt(MOSS, WOOD, w=8)
    for x in (15, 20, 25, 30):
        g.part(g.poly([(x - 3, 32), (x + 3, 32), (x, 39)]), MOSS, "bevel", bevel=1.2, bias=.1)
    x, y = b.hx, b.hy + 3
    g.part(g.poly([(x - 7, y - 6), (x + 8, y - 6), (x + 8, y + 4), (x + 3, y + 7), (x - 4, y + 7), (x - 7, y + 4)]), MUSH, "round", bias=.4)
    eyes(g, x - 3, y - 1, "#46204e", 6, 2, 3)
    g.stroke([(x - 4, y - 3), (x - 1, y - 2)], "#46204e", smooth=False); g.stroke([(x + 6, y - 3), (x + 3, y - 2)], "#46204e", smooth=False)
    if wide:
        mouth(g, x + 1, y + 4, 8, 4, 3)
    else:
        g.stroke([(x - 2, y + 4), (x + 1, y + 3), (x + 4, y + 4)], "#46204e", smooth=False)
    cap(g, x, y - 4, 17, 13, spots=6)
    if wide:
        P = along(42, 26, 74); b.arm(1, MUSH, (42, 26), None, 6.6); ln = 32
    else:
        h = b.at(1, 5, 8); P = along(*h, 22); ln = 19
    g.part(g.limb([P(-6, 0), P(ln, 0)], [3, 6]), WOOD, "round", bias=.1)
    g.part(g.ell(*P(ln, 0), 4.6), WOOD, "round", bias=.2)
    for u, v in ((ln * .6, -3), (ln * .7, 3), (ln, -4.6), (ln + 1, 4.6), (ln + 4, 0)):
        g.part(g.ell(*P(u, v), 1.6), BONE, "round", bias=.6)
    if wide:
        g.part(g.ell(*P(0, 0), 3.4), MUSH, "round", bias=.4)
    else:
        b.arm(1, MUSH, P(0, 0), MUSH, 6.6)
    return g.image()




def spider(g, x, y, k, p, body, leg, eye, mark=None, spines=None):
    """A spider coming at you: (x, y) the middle of its head, four legs a side, its belly up behind."""
    hit = p == 3
    for d in (-1, 1):
        for i, (ex, ey, fx, fy) in enumerate(((13, -17, 21, 3), (15, -12, 20, 11), (13, -6, 17, 14), (8, -2, 10, 14))):
            s = math.sin(p * 2.1 + i * 2.4 + d) * 1.6
            if hit and i == 0:
                ex, ey, fx, fy = 15, -18, 21, -14
            g.part(g.limb([(x + d * 4 * k, y - 2 * k), (x + d * ex * k, y + ey * k), (x + d * (fx * k + s), min(45, y + fy * k))], [3.2 * k, 2.8 * k, .8], smooth=False), leg, "round", bias=(-.5 + i * .25) - .3 * (d > 0))
    g.part(g.ell(x, y - 11 * k, 11 * k, 9.6 * k), body, "round", bias=0)
    if spines:
        for u, a in ((-7, -34), (0, 0), (7, 34)):
            spike(g, x + u * k, y - (18 - abs(u) * .4) * k, a, 8 * k, 4 * k, spines, .1)
    if mark:
        for u, v, r in ((-5, -14, 2.4), (5, -14, 2.4), (0, -17, 1.8), (0, -10, 2.6)):
            g.part(g.ell(x + u * k, y + v * k, r * k), mark, "round", bias=.6, line=False)
    g.part(g.ell(x, y, 7.4 * k, 6.4 * k), body, "round", bias=.5)
    for u, v, w in ((-4.6, -1.4, 1), (3.8, -1.4, 1), (-2.4, 0, 2), (1.2, 0, 2), (-1.6, -3.4, 1), (1, -3.4, 1)):
        lit(g, x + u * k, y + v * k, eye, w, w, None)
    for d in (-1, 1):
        spike(g, x + d * 2.6 * k, y + 4.4 * k, 180 + d * (18 if hit else 4), 6.6 * k, 2.8 * k, BONE, .2, d * -1.4)


def blight_webspinner(p):
    g = fig(); g.shadow_on_floor(24, 45.4, 16, 1.8, 90)
    spider(g, 24, 33, 1.05, p, CAP, ROT, SPORE, LEAF)
    return g.image()


# ---- the Frozen Barrows: the Ice Tomb's own dead, out in the realm

def _tomb(fn):
    return lambda p: fn(p if p < 3 else 0, p == 3)


SPRITES = {
    "R2 Worker Bee": worker_bee, "R2 Hornet Drone": hornet_drone, "R2 Honey Slime": honey_slime, "R2 Pollen Sprite": pollen_sprite,
    "R2 Hoard Rat": hoard_rat, "R2 Cutpurse": cutpurse, "R2 Bazaar Bruiser": bazaar_bruiser, "R2 Gold Gremlin": gold_gremlin,
    "R2 Star Mote": star_mote, "R2 Astral Sentinel": astral_sentinel, "R2 Meteorling": meteorling, "R2 Void Watcher": void_watcher,
    "R2 Spore Puff": spore_puff, "R2 Rot Shambler": rot_shambler, "R2 Shroom Brute": shroom_brute, "R2 Blight Webspinner": blight_webspinner,
    "R2 Ice Mite": _tomb(dead.scarab), "R2 Barrow Mummy": _tomb(dead.mummy), "R2 Rime Wraith": _tomb(dead.wraith), "R2 Frostfang Wolf": _tomb(dead.hound),
}
