"""The bosses of the first five lands at 80x80, two a land: the Shifting Cube, the Watching Dark, the
Lost Lands, the Tidepools and the Ghost Fleet."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .lands1 import BLOODEYE, CRAB, CUBE, KELP, MAGENTA, NIGHT, SHELL, SOAKED, SOUL, WORN, claw, cube
from .lands2 import skull

GLASS = ramp("#061038", "#0e2470", "#1c40a8", "#3468d8", "#70a4f8", "#c8e8ff")
VOIDP = ramp("#08081c", "#141440", "#24246c", "#3c3c9c", "#6868d0", "#b0b8ff")


# ---- the Shifting Cube

def tesseract(p):
    """A cube turning inside a cage of itself, an eye where no side is."""
    g, hit = big(), p == 3
    cx, cy, r = 24, 24 + (0, -.8, .8, 0)[p], 21.6
    q = 11 + 2.4 * hit
    V = [along(cx, cy, k * 60)(r, 0) for k in range(6)]
    W = [along(cx, cy, k * 60 + (0, 12, -12, 30)[p])(q, 0) for k in range(6)]
    g.part(g.poly(V), VOIDP, "flat", bias=-1.4)
    for k in range(6):     # its sides, each leaning in to the cube inside
        a, b = V[k], V[(k + 1) % 6]
        g.part(g.poly([a, b, W[(k + 1) % 6], W[k]]), GLASS, "flat", bias=(1.4, -.5, -1.6, -1.9, -.7, .7)[k] + .6 * hit, line=False, shadow=False)
        m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        n = ((W[k][0] + W[(k + 1) % 6][0]) / 2, (W[k][1] + W[(k + 1) % 6][1]) / 2)
        g.crease([(m[0] * .8 + n[0] * .2, m[1] * .8 + n[1] * .2), (m[0] * .3 + n[0] * .7, m[1] * .3 + n[1] * .7)], 1, smooth=False)
    for k in range(6):
        g.part(g.limb([W[k], V[k]], [1.3, 2], smooth=False), SKY, "round", bias=-.2)
    for k in range(6):
        g.part(g.limb([V[k], V[(k + 1) % 6]], 2.8, smooth=False), SKY, "round", bias=.5 - .5 * (k in (2, 3)))
    # the cube inside
    c = (cx, cy)
    for k, b in ((5, 1.6), (1, -1), (3, .1)):
        g.part(g.poly([c, W[k], W[(k + 1) % 6], W[(k + 2) % 6]]), CUBE, "flat", bias=b)
    for k in range(6):
        g.part(g.limb([W[k], W[(k + 1) % 6]], 1.5, smooth=False), SKY, "round", bias=.7)
    for k in range(6):
        star(g, *V[k], 3.8 + hit * .9, WHITE, 0, .4, inner=.5)
        if hit:
            P = along(*V[k], k * 60 + 180); crystal(g, *P(3, 0), k * 60 + 180, 6.6, 3.4, MAGENTA, .3)
    # the eye
    g.halo(cx, cy, 11, "#7cc4ff", 130)
    e = 7.4 + 1.6 * hit
    g.part(g.poly([(cx - e * 1.16, cy), (cx - e * .5, cy - e * .66), (cx + e * .5, cy - e * .66), (cx + e * 1.16, cy), (cx + e * .5, cy + e * .66), (cx - e * .5, cy + e * .66)]), WHITE, "bevel", bevel=1.4, bias=.1)
    g.part(g.ell(cx, cy, e * .62), MAGENTA if hit else VIOLET, "round", bias=.4)
    g.part(g.ell(cx, cy, e * .2 if hit else e * .28, e * .5 if hit else e * .3), DARK, "flat", bias=-1.4, line=False, shadow=False)
    g.dots([(cx - 2, cy - 2), (cx - 1, cy - 2), (cx - 2, cy - 1)], "#ffffff")
    return g.image()


def hypercube_warden(p):
    """A guard of stacked cubes, each a step off the next, a wall of crystal on its arm."""
    wide = p == 3
    g, t, s = big(wide), (0, .8, 0, 0)[p], (0, 1.6, -1.6, 1.4)[p]
    g.shadow_on_floor(23, 45.4, 16, 2, 110)
    for d in (1, -1):     # legs
        x = 24 + d * 6 + (s if d < 0 else -s)
        cube(g, x, 33, 4.2, CUBE, 5, -.3 - .4 * (d > 0), False); cube(g, x + .4, 40, 4.8, CUBE, 3.6, .1 - .4 * (d > 0), False)
    if wide:     # the fist, thrown out cube by cube
        for x, y, k in ((38, 23, 3.2), (47, 22, 3.8), (57, 21, 4.6)):
            cube(g, x, y, k, CUBE, k * 1.1, -.2, False)
        g.halo(72, 21, 13, "#ff94dc", 120)
        cube(g, 72, 15.4, 9, MAGENTA, 9.4)
        for a, ln in ((20, 6), (60, 8), (92, 8), (128, 7)):
            P = along(74, 21, a); crystal(g, *P(10, 0), a, ln, 3.4, SKY, .2)
    else:
        cube(g, 37.6, 21 + t, 3.8, CUBE, 4.6, -.4, False)
        cube(g, 40.4 + s * .4, 29 + t, 5.2, MAGENTA, 5.8)
    cube(g, 24, 17 + t, 11.4, CUBE, 13)
    cube(g, 24, 29.6 + t, 7.4, VOIDP, 4, .5, False)
    g.part(g.poly([(12.4, 18 + t), (24, 23.8 + t), (35.6, 18 + t), (35.6, 20.6 + t), (24, 26.6 + t), (12.4, 20.6 + t)]), SKY, "bevel", bevel=1, bias=.3)
    for d in (-1, 1):
        cube(g, 24 + d * 12, 13.6 + t, 4.6, SKY, 5, -.8 - .3 * (d > 0), False)
    # the heart
    g.halo(24, 30 + t, 7, "#b88cff", 130)
    g.part(g.poly([(24, 24.6 + t), (28.4, 29 + t), (24, 36 + t), (19.6, 29 + t)]), VIOLET, "bevel", bevel=1.8, bias=.7); g.dots([(22, 28 + t), (23, 27 + t)], "#ffffff")
    # the head, turned a step off the body
    cube(g, 25, 5.4 + t, 7, CUBE, 8, .3)
    for x, h in ((19.6, 5), (25, 6.6), (30.4, 5)):
        crystal(g, x, 5.4 + t - (x == 25) * 2.4, (x - 25) * 4, h, 3.4, VIOLET, .4)
    g.part(g.poly([(18.6, 9.4 + t), (25, 12.6 + t), (31.4, 9.4 + t), (31.4, 13 + t), (25, 16.2 + t), (18.6, 13 + t)]), DARK, "flat", bias=-1.2, shadow=False)
    lit(g, 20.6, 11.4 + t, "#8cfcff", 3, 2); lit(g, 27.4, 11.8 + t, "#8cfcff", 3, 2)
    # the shield: three panes of the same crystal
    x, y = 10 + (2 if wide else 0), 27 + t
    g.part(g.poly([(x - 8, y - 9), (x, y - 14), (x + 8, y - 9), (x + 7.4, y + 8), (x, y + 17), (x - 7.4, y + 8)]), SKY, "bevel", bevel=2, bias=-.2)
    g.part(g.poly([(x - 5.4, y - 7.6), (x, y - 11), (x, y + 13), (x - 5, y + 6.6)]), GLASS, "flat", bias=1.6)
    g.part(g.poly([(x, y - 11), (x + 5.4, y - 7.6), (x + 5, y + 6.6), (x, y + 13)]), GLASS, "flat", bias=.2, line=False)
    g.stroke([(x - 4, y - 5), (x - 1.6, y - 8)], "#ffffff", smooth=False); g.stroke([(x - 4, y - 2), (x - 1, y - 6)], "#ffffff", 180, smooth=False)
    star(g, x, y + .4, 4.6, MAGENTA, 0, .5)
    return g.image()


# ---- the Watching Dark

HELL = ramp("#1c0404", "#4c0c08", "#8c1c0c", "#cc3c10", "#fc7c24", "#ffd47c")


def pentagram_eye(p):
    """One great eye in a burning pentagram, hooks of flesh holding it there."""
    g, hit = big(), p == 3
    cx, cy = 24, 24 + (0, -.8, .8, 0)[p]
    turn = (0, 5, -5, 36)[p]
    g.part(g.ell(cx, cy, 21), HELL, "round", bias=-1.6)
    S = [along(cx, cy, turn + k * 144)(19.6, 0) for k in range(6)]
    for k in range(5):
        g.part(g.limb([S[k], S[k + 1]], 2.8, smooth=False), HELL, "round", bias=.4 + hit * .8, shadow=False)
        g.stroke([S[k], S[k + 1]], "#ffbc34" if not hit else "#fff08c", smooth=False)
    g.part(g.ring(cx, cy, 20.6, 3.4), DARK, "round", bias=.8)
    for k in range(20):     # what's written round it
        P = along(cx, cy, k * 18 + turn)
        g.dots([P(20.6, 0)] if k % 2 else [P(19.8, 0), P(21.2, 0)], "#ff6c24" if (k + p) % 3 else "#ffe898")
    for k in range(5):
        x, y = along(cx, cy, turn + k * 72)(20.4, 0)
        flame(g, x, y + 2.6, 7 + 3 * hit, 5.4, p + k, FIRE, 3, .2)
    for k in range(5):     # the hooks
        P = along(cx, cy, turn + 36 + k * 72)
        g.part(g.limb([P(18, 0), P(14.6, 2), P(11, .6)], [3.4, 2.8, 1.2]), FLESH, "round", bias=-.4)
    for k in range(9):     # torn lids
        P = along(cx, cy, k * 40 + 14)
        g.part(g.poly([P(9, -3.4), P(14.6, .6), P(9, 3.4)]), CRIMSON, "bevel", bevel=1.2, bias=-.3)
    eyeball(g, cx, cy, 11.6, BLOODEYE, 1.6, .04 + .1 * hit, "#c01c28", True)
    for a, ln in ((160, 4), (205, 5), (240, 4), (120, 4), (300, 3)):
        P = along(cx, cy, a); g.stroke([P(11, 0), P(9, 1.4), P(11.4 - ln, .4)], "#c01c28", smooth=False)
    g.part(g.poly([(cx - 12, cy - 2), (cx - 8, cy - 9.6), (cx, cy - 12.6), (cx + 8, cy - 9.6), (cx + 12, cy - 2), (cx + 6, cy - 7 - 2.4 * hit), (cx - 1, cy - 8.4 - 2 * hit), (cx - 7, cy - 6 - 2 * hit)]), HELL, "bevel", bevel=2, bias=.1)
    g.part(g.poly([(cx - 9.6, cy + 6.4), (cx - 4, cy + 9.4), (cx + 4, cy + 9.4), (cx + 9.6, cy + 6.4), (cx + 5, cy + 12), (cx - 5, cy + 12)]), HELL, "bevel", bevel=1.6, bias=-.2)
    return g.image()


def elder_watcher(p):
    """A watcher so old that its eyes have eyes: a floating bulk, one great eye over a wall of teeth."""
    g, hit, t = big(), p == 3, (0, -1, 1, 0)[p]
    for k, (x, h) in enumerate(((13, 7), (18, 10), (24, 11), (30, 10), (35, 7))):     # feelers
        w = math.sin(p * 2 + k * 1.7) * 2
        g.part(g.limb([(x, 34 + t), (x + w, 38 + t), (x - w * .6, 35 + h + t)], [4.4, 3.4, .9]), NIGHT, "round", bias=-.3 + .3 * (k % 2))
    for k, (x, y, r) in enumerate(((5, 14, 3.6), (12.4, 6, 4), (23.4, 4, 4), (34.6, 5.4, 4.2), (43, 13, 3.6))):     # stalks
        w = math.sin(p * 2.2 + k * 2) * 1
        g.part(g.limb([(24 + (x - 24) * .56, 17 + t), (24 + (x - 24) * .92, y + 8 + t), (x + w, y + 2 + t)], [4.8, 3.6, 3]), NIGHT, "round", bias=.1 - .3 * (k > 2))
        eyeball(g, x + w, y + t, r, (LEAF, BLOODEYE, VIOLET, BLOODEYE, LEAF)[k], (x - 24) * .04 + .6, .1, None)
        g.part(g.poly([(x + w - r - .3, y + t - .4), (x + w - r * .5, y + t - r - .4), (x + w + r * .7, y + t - r), (x + w + r, y + t - 1), (x + w, y + t - r * .5)]), NIGHT, "bevel", bevel=.9, bias=.4)
    g.part(g.poly([(5.6, 24 + t), (9, 15 + t), (17, 10.4 + t), (31, 10.4 + t), (39, 15 + t), (42.4, 24 + t), (39, 34 + t), (30, 39 + t), (18, 39 + t), (9, 34 + t)], smooth=True), NIGHT, "round", bias=.1, gain=1.1)
    for x, y, r in ((9.6, 20, 1.8), (12.4, 15.6, 1.4), (37.4, 18, 1.8), (35, 13.6, 1.3), (8.4, 27, 1.4), (39.6, 25, 1.4)):
        g.part(g.ell(x, y + t, r), NIGHT, "round", bias=1.2, line=False, shadow=False)
    o = 5.6 * hit
    # the mouth, ear to ear
    g.part(g.poly([(9.6, 28.6 + t), (17, 30.6 + t), (31, 30.6 + t), (38.4, 28.6 + t), (36, 35 + t + o * .5), (28, 38 + t + o * .7), (20, 38 + t + o * .7), (12, 35 + t + o * .5)]), CRIMSON, "flat", bias=-1.6, shadow=False)
    for k in range(9):
        x = 11.6 + k * 3.1; e = 1 - abs(k - 4) / 6
        g.part(g.poly([(x - 1.5, 29 + e * 1.8 + t), (x + 1.5, 29 + e * 1.8 + t), (x, 32.4 + e * 3 + t)]), BONE, "bevel", bevel=.8, bias=.7, shadow=False)
        g.part(g.poly([(x - 1.4 + 1.2, 34 + e * 4 + t + o * .7), (x + 1.4 + 1.2, 34 + e * 4 + t + o * .7), (x + 1.2, 31.6 + e * 2 + t + o * .7)]), BONE, "bevel", bevel=.8, bias=.3, shadow=False)
    eyeball(g, 24, 21 + t, 9.4, MAGENTA if hit else VIOLET, 2, .06 * hit, "#b85c94")
    g.part(g.poly([(13, 21 + t), (15, 13.6 + t), (22, 10.4 + t), (30, 11.4 + t), (35, 18 + t), (29, 15.6 + t - hit), (22, 14.6 + t - hit * 1.4), (17, 17 + t - hit)]), NIGHT, "bevel", bevel=2, bias=.6)
    g.part(g.poly([(14, 24 + t), (19, 28.6 + t), (28, 29 + t), (34, 24 + t), (30, 31 + t), (18, 31 + t)]), NIGHT, "bevel", bevel=1.4, bias=.3)
    if hit:
        for d in (-1, 1):
            g.stroke([(24 + d * 11, 18), (24 + d * 14, 15), (24 + d * 13, 11)], "#ff94dc", smooth=False)
    return g.image()


# ---- the Lost Lands

def sentry_captain(p):
    """A captain of a garrison nobody relieved: verdigris plate with nothing in it but light, a tower
    shield, a spear longer than he is."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 25, 1.16, 2)
    b.cape(CRIMSON, 15, 44, -.4)
    b.legs(WORN, WORN, 6)
    for d in (-1, 1):
        x = b.cx + d * 5.1 + (b.s if d < 0 else -b.s * .8); g.part(g.ell(x, 37.6, 2.6, 2.2), GOLD, "round", bias=0)
    b.torso(WORN, 8, 5.8, 0)
    l = b.lean
    g.crease([(b.cx + l, b.sy), (b.cx + l * .4, b.hip - 3)], 1, smooth=False)
    for d in (-1, 1):
        g.crease([(b.cx + d * 2 + l, b.sy + 6), (b.cx + d * 7 + l, b.sy + 4)], -1, smooth=False)
    g.halo(b.cx + l, b.sy + 5, 5, SOUL, 130); star(g, b.cx + l, b.sy + 5, 3.4, CYAN, 0, .6)
    for k, x in enumerate((-6, -2, 2, 6)):     # a skirt of straps
        g.part(g.poly([(b.cx + x - 2.2, 30.6), (b.cx + x + 2.2, 30.6), (b.cx + x * 1.24 + 2, 38), (b.cx + x * 1.24 - 2, 38)]), LEATHER if k % 2 else WORN, "bevel", bevel=1, bias=.1)
    b.belt(GOLD, CYAN, y=30.6, w=6.4)
    x, y = b.hx, b.hy
    g.part(g.limb([(x + 2, y - 8), (x - 4, y - 11.4), (x - 10, y - 8), (x - 13 - b.s * .4, y + 1)], [2.4, 5, 5.6, 1]), RED, "round", bias=.1)
    for q in (-2, -6, -9.4):
        g.crease([(x + q, y - 10.4), (x + q - 1.6, y - 7)], -1, smooth=False)
    g.part(g.poly([(x - 6, y - 3), (x - 4, y - 7.4), (x + 2, y - 8.6), (x + 6, y - 6), (x + 7.4, y - 1), (x + 7, y + 5), (x + 2, y + 8), (x - 5, y + 6)]), WORN, "round", bias=.5, gain=1.2)
    g.part(g.poly([(x - .6, y - 2), (x + 7.4, y - 2), (x + 7.2, y + .8), (x + 4, y + 1.2), (x + 4, y + 6), (x + 2.4, y + 6.4), (x + 2.4, y + 1.2), (x - .6, y + .8)]), DARK, "flat", bias=-1.4, shadow=False)
    lit(g, x + .6, y - 1.2, SOUL, 3, 2); lit(g, x + 4.8, y - 1.2, SOUL, 3, 2)
    g.part(g.limb([(x - 4, y - 5.6), (x + 3, y - 8), (x + 7, y - 3.4)], [1.4, 2, 1.4]), GOLD, "round", bias=.3)
    if wide:
        P = along(44, 24, 88)
        g.part(g.limb([P(-24, 0), P(34, 0)], 2.2, smooth=False), WOOD, "round", bias=.3); u = 34
    else:
        P = along(b.cx + 14.6, 24 + b.t, 3); u = 15
        g.part(g.limb([P(-21, 0), P(u, 0)], 2.2, smooth=False), WOOD, "round", bias=.3)
    g.part(g.poly([P(u, -3.4), P(u + 4, -2.4), P(u + 11 + wide * 4, 0), P(u + 4, 2.4), P(u, 3.4), P(u + 1, 0)]), CYAN, "bevel", bevel=1.4, bias=.2)
    g.part(g.limb([P(u - 2, 0), P(u + 1, 0)], 3.4, smooth=False), GOLD, "round", bias=.2)
    b.arm(1, WORN, P(0, 0), GOLD, 4.6); g.part(g.ell(b.cx + 9.6 + l, b.sy - .4, 4.2, 3.6), WORN, "round", bias=.4); g.stroke([(b.cx + 6.6 + l, b.sy + 1.4), (b.cx + 10 + l, b.sy + 2.6), (b.cx + 13 + l, b.sy + 1)], "#f0bc44", smooth=False)
    # the shield
    x, y = b.cx - 12 + l, 27 + b.t
    g.part(g.poly([(x - 8, y - 12), (x, y - 14.4), (x + 8, y - 12), (x + 8, y + 9), (x, y + 16), (x - 8, y + 9)]), GOLD, "bevel", bevel=1.4, bias=-.1)
    g.part(g.poly([(x - 6, y - 10), (x, y - 12), (x + 6, y - 10), (x + 6, y + 8), (x, y + 13.4), (x - 6, y + 8)]), WORN, "bevel", bevel=2.4, bias=.2)
    g.crease([(x, y - 11), (x, y + 13)], 1, smooth=False); g.crease([(x - 6, y + 1), (x + 6, y + 1)], -1, smooth=False)
    star(g, x, y, 6, GOLD, 0, .2); g.part(g.ell(x, y, 2.6), CYAN, "round", bias=.4)
    for q in ((-4, -8), (4, -8), (-4, 7), (4, 7)):
        g.px(x + q[0], y + q[1], "#f0bc44")
    g.stroke([(x + 2, y + 4), (x + 4, y + 8), (x + 3, y + 10)], "#0c1c24", smooth=False)
    return g.image()


GRAVE = ramp("#07050c", "#1a1424", "#342a42", "#564a68", "#8a7c9c", "#d0c4dc")


def forgotten_warlord(p):
    """The warlord nobody remembers the name of, himself included: horned black plate with a violet fire
    under it, a flail whose head is a cage."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 24, 1.36, 4)
    b.cape(PLUM, 18, 45, -.8)
    b.legs(GRAVE, GRAVE, 6)
    b.torso(GRAVE, 8.2, 5.6, 0, 4)
    l = b.lean
    for q in ([(-8, -1), (-3, 3), (0, 1), (3, 3), (8, -1)], [(-7, 5), (0, 8), (7, 5)]):
        g.crease([(b.cx + u + l, b.sy + v) for u, v in q], -1, smooth=False)
    g.halo(b.cx + l, b.sy + 5, 7, "#b050ff", 140)
    for q in ([(0, 0), (-1.4, 4), (1, 7), (0, 11)], [(-1.4, 4), (-5, 6)], [(1, 7), (5, 5)]):     # the fire inside
        g.stroke([(b.cx + u + l, b.sy + v) for u, v in q], "#d890ff", smooth=False); g.stroke([(b.cx + u + l + .6, b.sy + v) for u, v in q], "#8048dc", smooth=False)
    for d in (-1, 0, 1):
        g.part(g.poly([(b.cx + d * 5 - 3.4, 31.6), (b.cx + d * 5 + 3.4, 31.6), (b.cx + d * 6 + 2.6, 40), (b.cx + d * 6, 42), (b.cx + d * 6 - 2.6, 40)]), GRAVE, "bevel", bevel=1.4, bias=.2 - .3 * abs(d))
    b.belt(IRON, VIOLET, y=32, w=6)
    x, y = b.hx, b.hy
    for d in (-1, 1):     # the horns
        g.part(g.limb([(x + d * 5, y - 2), (x + d * 12, y - 3), (x + d * 15, y - 8), (x + d * 12.4, y - 13)], [4.6, 4, 2.8, .8]), BONE, "round", bias=.1 - .4 * (d > 0))
        for q in ((8.6, -2.6), (12, -4.4), (13.8, -7.4)):
            g.px(x + d * q[0], y + q[1], "#72624e")
    g.part(g.poly([(x - 7, y - 2), (x - 4.4, y - 7.6), (x + 4.4, y - 7.6), (x + 7.4, y - 2), (x + 7, y + 4), (x + 3, y + 8.4), (x - 3, y + 8.4), (x - 6.6, y + 4)]), GRAVE, "round", bias=.6, gain=1.2)
    g.part(g.poly([(x - 1, y - 8), (x + 1.6, y - 8), (x + 1.4, y + 1), (x - .8, y + 1)]), GRAVE, "bevel", bevel=.9, bias=.8)
    g.part(g.poly([(x - 5, y - 1.6), (x + .4, y + .6), (x + 6, y - 1.6), (x + 5, y + 2), (x + .4, y + 3), (x - 4.4, y + 2)]), DARK, "flat", bias=-1.4, shadow=False)
    lit(g, x - 3.6, y - .2, "#d070ff", 3, 2); lit(g, x + 2.4, y - .2, "#d070ff", 3, 2)
    for q in (-2, .4, 2.8):
        g.stroke([(x + q, y + 4.4), (x + q, y + 7)], "#07050c", smooth=False)
    for d in (-1, 1):     # pauldrons with spikes
        px_, py = b.cx + d * 11.4 + l, b.sy - 1
        for a in (d * 20, d * 58):
            P = along(px_, py, a); spike(g, *P(3, 0), a, 7, 3.4, BONE, .1)
        g.part(g.ell(px_, py, 6, 5.2), GRAVE, "round", bias=.5 - .4 * (d > 0)); g.crease([(px_ - 5, py + 1.6), (px_, py + 3), (px_ + 5, py + 1.6)], -1)
    # the flail
    if wide:
        h, c = (b.cx + 19, b.sy - 1), (78, 27)
        links = [(48, 15), (54, 13.4), (60, 14.4), (66, 18), (70.6, 22)]
    else:
        h, c = b.at(-1, -3.4, 10), (9.6 - b.s * .5, 36)
        links = []
    r = 7.4 if wide else 5.8
    g.halo(*c, r + 5, "#b050ff", 130)
    for a in range(0, 360, 45):
        P = along(*c, a + 12); g.part(g.poly([P(r - 1, -2), P(r + 4, 0), P(r - 1, 2)]), IRON, "bevel", bevel=.9, bias=.3)
    g.part(g.ell(*c, r), VIOLET, "round", bias=1)
    for k in (-1, 0, 1):
        g.part(g.limb([(c[0] + k * r * .4, c[1] - r * .92), (c[0] + k * r * .86, c[1]), (c[0] + k * r * .4, c[1] + r * .92)], 1.4), IRON, "round", bias=.1)
    g.part(g.limb([(c[0] - r, c[1]), (c[0], c[1] + 1.6), (c[0] + r, c[1])], 1.6), IRON, "round", bias=.2)
    if wide:
        P = along(*h, 66); g.part(g.limb([P(-6, 0), P(12, 0)], 2.8, smooth=False), WOOD, "round", bias=.2)
        for x, y in links:
            g.part(g.ell(x, y, 2.6, 1.9), IRON, "round", bias=.6)
        b.arm(1, GRAVE, h, IRON, 5.4); b.arm(-1, GRAVE, b.at(-1, -3, 11), IRON, 5.4)
    else:
        g.part(g.limb([(h[0] + 3, h[1] - 6), (h[0] - 1.6, h[1] + 3)], 2.6, smooth=False), WOOD, "round", bias=.2)
        g.part(g.ell(h[0] - 1.6, h[1] + 4, 1.8), IRON, "round", bias=.6)
        b.arm(-1, GRAVE, h, IRON, 5.4); b.arm(1, GRAVE, b.at(1, 3.6, 11), IRON, 5.4)
    return g.image()


# ---- the Tidepools

PURPLE = ramp("#1c0c20", "#4c2448", "#7e4470", "#b07898", "#e0b4c4", "#fff0f0")


def big_claw(g, x, y, k, open_, deg):
    """The champion's own: ridged, toothed, knobbed along its back."""
    P = along(x, y, deg)
    q = lambda a, c: P(a * k, c * k)  # noqa: E731
    for a, c in ((3, -5.4), (6.4, -6.6), (10, -6 - open_ * .3)):
        spike(g, *q(a, c + 1), deg - 62 + a * 2, 3 * k, 2.4 * k, CRAB, .5)
    g.part(g.poly([q(1, .6), q(5, 0), q(10, .6 + open_ * .2), q(15, .4 + open_ * .5), q(12, 4.4 + open_ * .5), q(7, 5.6 + open_ * .3), q(2, 4)], smooth=True), CRAB, "round", bias=-.3)
    g.part(g.poly([q(-1, 1), q(-.6, -4), q(4, -6.8), q(10, -6 - open_ * .4), q(15, -2.6 - open_ * .7), q(16.6, .4 - open_ * .5), q(12, -1.4 - open_ * .5), q(7, -.6 - open_ * .1), q(3, 2.4)], smooth=True), CRAB, "round", bias=.2, gain=1.15)
    for a in (7.4, 10, 12.6):
        g.part(g.poly([q(a - 1, -1 - open_ * .3), q(a + 1, -1 - open_ * .4), q(a, 1 - open_ * .3)]), BONE, "flat", bias=1.2, shadow=False)
        g.part(g.poly([q(a - 1, .8 + open_ * .3), q(a + 1, .8 + open_ * .4), q(a, -1 + open_ * .3)]), BONE, "flat", bias=.8, shadow=False)
    for a, c in ((3.4, -3), (6.4, -4), (9.6, -4.2 - open_ * .3), (5, -1.6)):
        g.part(g.ell(*q(a, c), .7 * k), SHELL, "round", bias=.9, line=False, shadow=False)


def shellback(p):
    """A hermit that outgrew every shell until it found a temple's: a spiral tower on its back, one claw
    bigger than the rest of it."""
    wide = p == 3
    g, s = big(wide), (0, 1.2, -1.2, 0)[p]
    g.shadow_on_floor(23, 45.4, 19, 2, 110)
    for k in range(4):
        x = 9 + k * 6.6 + (s if k % 2 else -s)
        g.part(g.limb([(15 + k * 3.6, 36), (x - 1.4, 34.4), (x + .6, 45)], [4, 3.6, 1], smooth=False), CRAB, "round", bias=-.4)
    # the tower: whorl on whorl, a band of pearl between
    ws = [(18, 34.6, 15.4, 6.6), (17.4, 27.4, 13.4, 5.8), (16.4, 20.6, 11, 5), (15.2, 14.6, 8.4, 4.2), (13.8, 9.4, 5.8, 3.4), (12.6, 5.2, 3.4, 2.6)]
    for k, (x, y, rx, ry) in enumerate(ws):
        g.part(g.ell(x, y, rx, ry, -10), PURPLE, "round", bias=-.1 + .1 * k)
        g.part(g.limb([(x - rx * .94, y + ry * .5), (x, y + ry * .98), (x + rx * .92, y + ry * .1)], [1, 2, 1]), SHELL, "round", bias=.8, line=False)
        for q in (-.5, 0, .5):
            g.crease([(x + q * rx, y - ry * .5), (x + q * rx * 1.1, y + ry * .4)], -1, smooth=False)
    spike(g, 12, 4, -14, 4.4, 2.4, SHELL, .6)
    for x, y, m in ((5.4, 34, LEAF), (8, 24, TEAL), (24.6, 17, CORAL), (27.4, 29, TEAL)):
        g.part(g.ell(x, y, 2.4, 1.9), m, "round", bias=.4)
    g.part(g.limb([(7, 30), (4, 33), (5, 38)], [1.6, 1.6, .7]), KELP, "round", bias=.4)
    # the crab
    g.part(g.poly([(20, 31), (28, 27), (37, 29), (40, 35), (35, 41), (23, 41)], smooth=True), CRAB, "round", bias=.1)
    for q in ((25, 31), (28, 30), (33, 31), (30, 33)):
        g.part(g.ell(*q, 1), CRAB, "round", bias=1.4, line=False, shadow=False)
    for x, y in ((29.6, 17.4), (36, 18.6)):
        g.part(g.limb([(x - .4, 30), (x + .4, y + 3)], 2, smooth=False), CRAB, "round", bias=.2); g.part(g.ell(x + .8, y + 1, 2.8), SCLERA, "round", bias=.4); g.part(g.ell(x + 1.8, y + 1.2, 1.3), DARK, "flat", bias=-1.4, line=False, shadow=False); g.part(g.poly([(x - 2.4, y), (x, y - 2.4), (x + 4, y - .8), (x + 1, y - .4)]), CRAB, "bevel", bevel=.8, bias=.4)
    for x in (29, 32, 35):
        g.part(g.limb([(x, 35.4), (x + .6, 39)], [1.8, .8]), CRAB, "round", bias=.7)
    claw(g, 22, 41, .62, 1.2, deg=112)
    if wide:
        g.part(g.limb([(36, 34), (46, 25), (56, 26)], [6, 6.4, 7]), CRAB, "round", bias=.1); big_claw(g, 55, 26, 2, 7, 90)
    else:
        g.part(g.limb([(35, 35), (41, 38), (39.6, 32)], [5.4, 5.6, 5.4]), CRAB, "round", bias=.1); big_claw(g, 39.6, 35, 1.02, 2.4 + 1.4 * (p == 1), 28)
    return g.image()


TURTLE = ramp("#0c140c", "#2c3c24", "#506440", "#7c9460", "#b4c890", "#eef8cc")
REEF = ramp("#140e0a", "#38281a", "#624a30", "#8e7250", "#bea47c", "#ecdcb8")


def snapper(p):
    """A snapping turtle as old as the bay: a reef grown on its shell, a beak that has had ships."""
    wide = p == 3
    g, s, t = big(wide), (0, 1.6, -1.6, 0)[p], (0, .6, 0, 0)[p]
    g.shadow_on_floor(23, 45.4, 20, 2, 120)
    g.part(g.limb([(6, 36), (1.4, 39), (1, 43)], [4, 3, .9]), TURTLE, "round", bias=-.1)
    for x, d in ((14, 1), (33, -1)):
        g.part(g.limb([(x, 35), (x + s * d, 43.6)], [7.4, 6]), TURTLE, "round", bias=-.8)
    g.part(g.poly([(4, 35 + t), (12, 32 + t), (34, 32 + t), (40, 35 + t), (34, 40 + t), (10, 40 + t)]), MUSH, "bevel", bevel=2, bias=-.3)
    # the shell, a hill of plates
    g.part(g.poly([(1.6, 35 + t), (3, 26 + t), (9, 17 + t), (18, 12.4 + t), (28, 13.4 + t), (36, 20 + t), (40, 29 + t), (40, 35 + t), (30, 37 + t), (10, 37 + t)], smooth=True), REEF, "round", bias=0)
    for q in ([(11, 18), (14, 25), (10, 34)], [(22, 13), (22, 24), (23, 36)], [(32, 17), (31, 25), (35, 34)], [(5, 27), (14, 25), (22, 24), (31, 25), (39, 28)]):
        g.crease([(x, y + t) for x, y in q], -2, smooth=False); g.crease([(x + 1, y + t + 1) for x, y in q], 1, smooth=False)
    g.part(g.limb([(1.6, 34 + t), (12, 37.4 + t), (30, 37.4 + t), (40.4, 34 + t)], [2, 3, 3, 2]), TURTLE, "round", bias=.3)
    for x, y, a, h, m in ((8, 19, -30, 8, CORAL), (11.6, 16, -10, 9, CORAL), (15, 14.6, 8, 6, CORAL)):     # corals
        P = along(x, y + t, a); g.part(g.limb([P(-1, 0), P(h, 0)], [3.4, 2.4], smooth=False), m, "round", bias=.2); g.part(g.limb([P(h * .4, 0), P(h * .8, 3)], [2, 1.6], smooth=False), m, "round", bias=.4)
    for x, y, a in ((21, 13, -14), (24.4, 12, 4), (28, 13.4, 22)):
        spike(g, x, y + t, a, 8.4, 4.4, STONE, .2)
    g.part(g.ell(33, 16.4 + t, 3.6, 3), PINK, "round", bias=0)
    for a in (-50, -20, 10, 40):
        P = along(33, 15 + t, a); g.part(g.limb([P(1, 0), P(5.4, 0)], [1.6, 1.4], smooth=False), PINK, "round", bias=.5)
    for x, y in ((7, 27), (17, 20), (27, 21), (18, 31), (36, 30)):
        g.part(g.ell(x, y + t, 2.1, 1.7), SHELL, "round", bias=.4); g.px(x, y + t, INK)
    for x in (5, 26):
        g.part(g.limb([(x, 34 + t), (x - 1.4, 38 + t), (x + .4, 42 + t)], [2.4, 2, .8]), KELP, "round", bias=.4)
    for x, d in ((9.4, -1), (28, 1)):     # near legs
        xx = x + s * d
        g.part(g.limb([(x, 36), (xx, 43)], [9, 7.4]), TURTLE, "round", bias=.1)
        for c in (-2.6, .2, 3):
            spike(g, xx + c, 43.4, 100 + c * 4, 3.6, 2, BONE, .3)
        g.crease([(xx - 3, 38), (xx + 3, 38.4)], -1); g.crease([(xx - 3, 40.4), (xx + 3, 41)], -1)
    # neck and beak
    hx, hy = (56, 26) if wide else (40, 28 + t)
    g.part(g.limb([(33, 32 + t), ((33 + hx) / 2, 32), (hx - 2, hy + 1)], [11, 10, 9]), TURTLE, "round", bias=-.1)
    for q in range(3 if not wide else 6):
        x = 35 + q * (2 if not wide else 3); g.crease([(x, 26 + t), (x - 1, 37 + t)], -1)
    o = 6 if wide else 0
    k = 1.24 if wide else .92
    q = lambda a, c: (hx + a * k, hy + c * k)  # noqa: E731
    g.part(g.poly([q(-4, 3), q(4, 4 + o * .5), q(9.4, 1.4 + o), q(8, 6.4 + o), q(0, 8 + o * .4), q(-5, 6)]), TURTLE, "bevel", bevel=1.8, bias=-.2)
    if wide:
        g.part(g.poly([q(-1, 2), q(9, 1.6), q(7.6, 3 + o), q(1, 4.6 + o * .4)]), CRIMSON, "flat", bias=-.8, line=False, shadow=False)
    g.part(g.poly([q(-6.4, 1), q(-5, -5), q(0, -7.4), q(5, -6), q(9, -2.6), q(10.4, 5.6), q(7.4, 2.4), q(0, 4), q(-5, 5)]), TURTLE, "round", bias=.5, gain=1.1)
    g.part(g.poly([q(5.4, -5), q(9.4, -2.4), q(11, 6), q(7.4, 2.4), q(5, 2.6)]), BONE, "bevel", bevel=1.4, bias=-.3)
    g.part(g.poly([q(-2, -4), q(3.6, -4.6), q(4.6, -1.6), q(-1, -1)]), DARK, "flat", bias=-1, shadow=False); lit(g, *q(.8, -3.2), "#ffb42c", 3, 2)
    spike(g, *q(-4, -4.6), -40, 5 * k, 3, TURTLE, .4); spike(g, *q(-.6, -6.6), -24, 5 * k, 3, TURTLE, .4)
    return g.image()


# ---- the Ghost Fleet

SEACOAT = ramp("#0e0814", "#2c1c30", "#4c3450", "#705474", "#a4849c", "#e0c8d4")


def quartermaster(p):
    """The quartermaster still counting a hold that sank: a ghost in a long coat, his lantern held out,
    the keg of shot he throws from under his arm."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 24, 1.14, 3.4)
    b.robe(SPECTRE, 6, 9, 45, 0, True)
    l, s = b.lean, b.s
    for d in (-1, 1):     # the coat, open down the front
        g.part(g.poly([(b.cx + d * 2 + l, b.sy - 3), (b.cx + d * 9 + l, b.sy - 3), (b.cx + d * 10 + l * .5, b.sy + 7), (b.cx + d * 14 + s * .5, 42), (b.cx + d * 10 + s * .5, 44.4), (b.cx + d * 8 + s * .5, 41), (b.cx + d * 5 + s * .5, 43), (b.cx + d * 3.6, b.sy + 9)]), SEACOAT, "bevel", bevel=2.4, bias=.1 - .4 * (d > 0))
        g.stroke([(b.cx + d * 2.6 + l, b.sy), (b.cx + d * 4 + l * .5, b.sy + 9), (b.cx + d * 6 + s * .4, 41)], "#cc8c3a", smooth=False)
        for y in (3, 6, 9):
            g.px(b.cx + d * 5 + l * .5, b.sy + y, "#ffe898")
    g.part(g.poly([(b.cx - 8 + l, b.sy - 2), (b.cx - 4 + l, b.sy - 3), (b.cx + 7, b.hip - 3), (b.cx + 6, b.hip)]), LEATHER, "bevel", bevel=1.1, bias=.1)
    b.belt(LEATHER, GOLD, y=31, w=6.4)
    g.part(g.limb([(b.cx + 4, 32), (b.cx + 5, 36), (b.cx + 4 + s * .4, 39)], [1, 1, 1]), GOLD, "round", bias=.2); g.part(g.ring(b.cx + 4 + s * .4, 40.6, 1.8, 1), GOLD, "round", bias=.3)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 6, y - 3), (x + 6, y - 3), (x + 6.4, y + 3), (x + 3, y + 7), (x - 3, y + 6.6), (x - 6, y + 2)], smooth=True), SPECTRE, "round", bias=.3)
    for q in (-1.4, 3.6):
        g.part(g.ell(x + q, y - .2, 1.9, 2.1), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, x + q - .6, y - .4, "#c4ffb0", 2, 2)
    for k, q in enumerate((-4, -1.6, 1, 3.4, 5.4)):     # a beard of weed
        w = math.sin(p * 2 + k) * .8
        g.part(g.limb([(x + q, y + 4), (x + q + w, y + 9), (x + q - w, y + 13 - abs(q - 1) * .5)], [3, 2.6, .9]), KELP, "round", bias=.5 - .3 * (k % 2))
    g.part(g.poly([(x - 13, y - 3), (x - 8, y - 9.6), (x + 1, y - 11.4), (x + 10, y - 9.6), (x + 14, y - 3), (x + 6, y - 5), (x - 5, y - 5)]), SEACOAT, "bevel", bevel=2.2, bias=.2)
    g.stroke([(x - 11.4, y - 4), (x - 7, y - 8), (x + 1, y - 9.6), (x + 9, y - 8), (x + 12.4, y - 4)], "#f0bc44", smooth=False)
    skull(g, x + .4, y - 6.8, .36)
    # the keg under his arm
    kx, ky = b.cx - 12 + l, b.sy + 12
    g.part(g.ell(kx, ky, 7.4, 5.4, -14), WOOD, "round", bias=.1)
    for q in (-4, 3.4):
        P = along(kx, ky, 76); g.part(g.limb([P(q, -4.6), P(q + .8, 0), P(q, 4.6)], 1.4), IRON, "round", bias=.4)
    g.part(g.ell(kx - 6, ky + 1.4, 1.8, 3.4, -14), WOOD, "flat", bias=-1)
    b.arm(-1, SEACOAT, (kx + 1, ky - 3), SPECTRE, 5.4)
    if wide:
        h = (b.cx + 19, b.sy - 2)
        b.arm(1, SEACOAT, h, SPECTRE, 5.4)
        c = (72, 23)     # the lantern, swung out on its chain
        for q in range(5):
            g.part(g.ell(47 + q * 4.4, 15.4 + q * .9, 1.7, 1.2), IRON, "round", bias=.5)
    else:
        h = b.at(1, 6, 5); b.arm(1, SEACOAT, h, SPECTRE, 5.4); c = (h[0] + 1 - s * .4, h[1] + 9)
    k = 1.6 if wide else 1
    g.part(g.limb([(c[0], c[1] - 8 * k), (c[0] - 3 * k, c[1] - 5 * k), (c[0] + 3 * k, c[1] - 5 * k), (c[0], c[1] - 8 * k)], 1.1, smooth=False), BRONZE, "round", bias=.4)
    g.part(g.poly([(c[0] - 3.4 * k, c[1] - 4 * k), (c[0] + 3.4 * k, c[1] - 4 * k), (c[0] + 3.8 * k, c[1] + 4 * k), (c[0] - 3.8 * k, c[1] + 4 * k)]), SOAKED, "flat", bias=-1)
    flame(g, c[0], c[1] + 3.4 * k, 7 * k, 4.6 * k, p, SPECTRE, 3, 1)
    for y0, y1, w in ((-5.4, -3.4, 4.4), (3.4, 5.6, 4.8)):
        g.part(g.poly([(c[0] - w * k, c[1] + y0 * k), (c[0] + w * k, c[1] + y0 * k), (c[0] + w * k, c[1] + y1 * k), (c[0] - w * k, c[1] + y1 * k)]), BRONZE, "bevel", bevel=.9, bias=.2)
    for d in (-1, 1):
        g.part(g.limb([(c[0] + d * 3.4 * k, c[1] - 4 * k), (c[0] + d * 3.8 * k, c[1] + 4 * k)], 1.1, smooth=False), BRONZE, "round", bias=.1)
    return g.image()


KRAKEN = ramp("#1c041c", "#501046", "#8c2474", "#c44c9c", "#f090c4", "#ffe0f0")


def kraken(p):
    """What took the ships: a mantle like a bell, a wheel of arms with a beak in it."""
    wide = p == 3
    g, t = big(wide), (0, -.8, .8, 0)[p]

    def tentacle(pts, w, b, suck=1):
        g.part(g.limb(pts, w), KRAKEN, "round", bias=b)
        for i in range(1, len(pts)):
            for u in (.3, .75):
                x = pts[i - 1][0] + (pts[i][0] - pts[i - 1][0]) * u; y = pts[i - 1][1] + (pts[i][1] - pts[i - 1][1]) * u
                r = w[i] * .22
                if r > .5:
                    g.part(g.ell(x + suck * w[i] * .22, y + w[i] * .16, r), PINK, "round", bias=.7, line=False, shadow=False)
    w = lambda k: math.sin(p * 2 + k * 1.9) * 1.6  # noqa: E731
    g.shadow_on_floor(24, 45.4, 20, 2, 110)
    for d in (-1, 1):     # the far arms
        if d > 0 and wide:
            tentacle([(31, 30), (44, 22), (60, 26), (75, 17), (88, 21), (91, 14)], [8, 8, 7.4, 6, 4, 1], .2, 0)
            tentacle([(31, 33), (46, 36), (62, 34), (76, 41), (86, 36)], [7, 7, 6, 4, 1], -.2, 0)
        else:
            tentacle([(24 + d * 7, 30 + t), (24 + d * 17, 25 + t + w(d)), (24 + d * 21, 17 + t), (24 + d * 17.4, 12 + t + w(d + 1))], [7, 6, 4.4, 1], -.4, -d)
        tentacle([(24 + d * 6, 33 + t), (24 + d * 16, 34 + t), (24 + d * 21, 40 + w(d)), (24 + d * 17, 44.6)], [7, 6, 4.4, 1.2], -.1, -d)
    # the mantle
    g.part(g.poly([(24 - 13, 11 + t), (24 - 19.4, 17 + t), (24 - 11, 20 + t)]), KRAKEN, "bevel", bevel=2, bias=.1)
    g.part(g.poly([(24 + 13, 11 + t), (24 + 19.4, 17 + t), (24 + 11, 20 + t)]), KRAKEN, "bevel", bevel=2, bias=-.4)
    g.part(g.poly([(24, .8 + t), (31, 4 + t), (36, 12 + t), (36, 21 + t), (33, 30 + t), (24, 33 + t), (15, 30 + t), (12, 21 + t), (12, 12 + t), (17, 4 + t)], smooth=True), KRAKEN, "round", bias=.2, gain=1.1)
    for x, y, r in ((19, 8, 2), (26, 5.4, 1.6), (30, 10, 2.2), (22, 13, 1.4), (15.6, 14, 1.6), (33, 16, 1.4), (25, 11, 1)):
        g.part(g.ell(x, y + t, r, r * .8), VIOLET, "round", bias=.5, line=False, shadow=False)
    for pts in ([(20, 3), (17, 10), (16, 17)], [(28, 3), (31, 9), (32, 17)]):
        g.crease([(x, y + t) for x, y in pts], -1)
    for d in (-1, 1):     # its eyes, a goat's
        x, y = 24 + d * 6.4, 21.6 + t
        g.part(g.ell(x, y, 4.6, 3.6), YELLOW, "round", bias=.5); g.part(g.ell(x + .6, y + .2, 3, 1.1), DARK, "flat", bias=-1.4, line=False, shadow=False); g.px(x - 1.6, y - 1.6, "#ffffff")
        g.part(g.poly([(x - d * 5, y - .6), (x - d * 4, y - 3), (x + d * 4, y - 5.6), (x + d * 5.6, y - 2), (x, y - 2)]), KRAKEN, "bevel", bevel=1.2, bias=.4 - .3 * (d > 0))
    o = 2.6 * wide
    g.part(g.ell(24.4, 30.6 + t, 5.4, 4 + o * .4), CRIMSON, "flat", bias=-1.4)
    g.part(g.poly([(20.4, 28.6 + t - o * .3), (28.4, 28.6 + t - o * .3), (24.6, 34.4 + t - o * .5)]), BONE, "bevel", bevel=1.4, bias=.1)
    g.part(g.poly([(21.6, 33 + t + o * .6), (27.4, 33 + t + o * .6), (24.4, 30.4 + t + o * .8)]), BONE, "bevel", bevel=1, bias=-.4)
    for k, (d, x1, x2) in enumerate(((-1, 11, 13.4), (1, 11, 13.4), (-1, 5, 4), (1, 5, 5))):     # and the near arms
        tentacle([(24 + d * (4 + k % 2), 34 + t), (24 + d * x1, 38 + t + w(k) * .5), (24 + d * x2, 45)], [6.4, 5.4, 2], .3 - .2 * (d > 0), d)
    return g.image()


SPRITES = {
    "R2 Tesseract": tesseract, "R2 Hypercube Warden": hypercube_warden, "R2 Eye of the Pentagram": pentagram_eye,
    "R2 Elder Watcher": elder_watcher, "R2 Sentry Captain": sentry_captain, "R2 Forgotten Warlord": forgotten_warlord,
    "R2 Shellback Champion": shellback, "R2 Ancient Snapper": snapper, "R2 Phantom Quartermaster": quartermaster,
    "R2 Abyssal Kraken": kraken,
}
