"""The three newest lands: the Plaguebound Church, the Hollow Patch and the Primal Basin. Their bosses
and event monsters at 80x80, their small ones at 48x48."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .events import GLOW, RAVEN
from .lands2 import skull

PLAGUE = ramp("#0c2408", "#2c6414", "#5ca41c", "#98dc30", "#d8fc84", "#ffffff")
ROTTEN = ramp("#1c1c10", "#505438", "#848c5c", "#b4bc88", "#dce0b8", "#fcfce8")
GOWN = ramp("#08070c", "#1c1a24", "#34303e", "#524c5e", "#807890", "#c0b8cc")
GOURD = ramp("#2c0a02", "#7c2c06", "#c85c0c", "#f89428", "#ffc868", "#fff4c8")
VINE = ramp("#0a1806", "#244814", "#447824", "#70a838", "#a8d468", "#e8ffb8")
WITCH = ramp("#0e0620", "#261248", "#44247c", "#6c40b0", "#a47ce0", "#e4d0ff")


# ---- the Plaguebound Church

def vial(g, x, y, r, mat, cork=True):
    g.part(g.limb([(x, y - r), (x, y - r * 1.9)], r * .8, smooth=False), GHOST, "round", bias=.2)
    if cork:
        g.part(g.ell(x, y - r * 2, r * .56, r * .4), WOOD, "round", bias=.3)
    g.part(g.ell(x, y, r), mat, "round", bias=.4); g.px(x - r * .4, y - r * .4, "#ffffff")


def plague_doctor(p):
    """The Plague Doctor: a beak full of herbs, red glass for eyes, a coat hung with cures."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23, 1.2, 4.6)
    l, s = b.lean, b.s
    b.robe(GOWN, 7.2, 12.4, 45.4, 0, True)
    g.part(g.poly([(b.cx - 11 + l, b.sy + 3), (b.cx - 8 + l, b.sy - 5), (b.cx + 9 + l, b.sy - 5), (b.cx + 12 + l, b.sy + 3), (b.cx + 7 + l, b.sy + 6), (b.cx + .6 + l, b.sy + 10), (b.cx - 6 + l, b.sy + 6)]), GOWN, "bevel", bevel=2.2, bias=.7)
    g.part(g.ell(b.cx + .6 + l, b.sy + 5.4, 2), RED, "round", bias=.4); g.part(g.ring(b.cx + .6 + l, b.sy + 5.4, 2.8, 1), GOLD, "round", bias=.2)
    g.part(g.limb([(b.cx - 9, 30.6), (b.cx, 32.4), (b.cx + 9.4, 30.6)], 2.4), LEATHER, "round", bias=.4)
    for x, m in ((-7.4, PLAGUE), (-3, RED), (4.4, CYAN), (8.4, PLAGUE)):     # cures
        vial(g, b.cx + x + s * .2, 36.4 - abs(x) * .16, 2, m)
    g.part(g.poly([(b.cx - 1.4, 33), (b.cx + 2.8, 33), (b.cx + 3 + s * .3, 41), (b.cx - 1.4 + s * .3, 41)]), CLOTH, "bevel", bevel=.9, bias=-.2)
    for y in (35, 37, 39):
        g.stroke([(b.cx - .2 + s * .2, y), (b.cx + 1.8 + s * .2, y)], "#5c5458", smooth=False)
    x, y = b.hx, b.hy + 1
    g.part(g.ell(x, y, 7, 7.4), GOWN, "round", bias=.4)
    g.part(g.ell(x + 1.6, y + .4, 6, 6), LEATHER, "round", bias=.5)
    d = 1.6 * wide     # the beak
    beak = [(x + 3, y - 3.6), (x + 8, y - 3), (x + 13, y + 1 + d), (x + 17, y + 8 + d), (x + 18, y + 14 + d), (x + 13, y + 10 + d), (x + 8, y + 7), (x + 3, y + 6)]
    g.part(g.ell(x + 2.4, y - 1, 3), BRONZE, "round", bias=.3); g.part(g.ell(x + 2.4, y - 1, 2), RED, "round", bias=.9, line=False, shadow=False); g.dots([(x + 1.6, y - 2), (x + 2.6, y - 2)], "#ffffff")
    g.part(g.ell(x + .6, y - 5.4, 14.4, 3.4), GOWN, "round", bias=.5); g.part(g.poly([(x - 7, y - 6), (x - 6, y - 14), (x + 6.6, y - 15), (x + 8, y - 6), (x, y - 4.6)]), GOWN, "bevel", bevel=2.2, bias=.6); g.part(g.limb([(x - 6.8, y - 7), (x + .6, y - 6), (x + 7.8, y - 7)], 2.4), CRIMSON, "round", bias=.4); g.part(g.poly([(x + 2, y - 8.6), (x + 5.4, y - 8.6), (x + 5.4, y - 5), (x + 2, y - 5)]), GOLD, "bevel", bevel=.9, bias=.2)
    h = b.at(-1, -3, 10); P = along(*h, 196)     # a case of knives
    b.arm(-1, GOWN, h, LEATHER, 5.4, bias=.6); g.part(g.poly([(h[0] - 5, h[1] + 2), (h[0] + 5, h[1] + 2), (h[0] + 5, h[1] + 9), (h[0] - 5, h[1] + 9)]), LEATHER, "bevel", bevel=1.6, bias=.1); g.part(g.limb([(h[0] - 5, h[1] + 5), (h[0] + 5, h[1] + 5)], 1.4, smooth=False), GOLD, "round", bias=.2)
    if wide:
        P = along(b.cx + 17, b.sy + 1, 80); g.part(g.limb([P(-6, 0), P(14, 0), P(19, -3)], [2.6, 2.6, 2]), WOOD, "round", bias=.2); b.arm(1, GOWN, P(0, 0), LEATHER, 5.4, bias=.6)
        g.halo(70, 21, 22, "#98dc30", 130)
        for k, (x, y, r, m) in enumerate(((66, 28, 7, -.5), (78, 27, 8, -.4), (88, 21, 6, -.3), (68, 13, 6.4, -.3), (79, 12, 6.6, -.2), (72, 20, 9, .4), (82, 19, 5, .7))):     # what's in the flask is out
            g.part(g.ell(x, y, r, r * .9), PLAGUE, "round", bias=m, line=k < 5, shadow=False)
        skull(g, 73, 20, 1.04, PLAGUE, "#0c2408", 2, 1)
        for x, y, a in ((61, 14, 300), (60, 22, 262), (63, 31, 226)):
            g.part(g.poly([along(x, y, a)(3, 0), along(x, y, a)(-2, 1.8), along(x, y, a)(-1, -2)]), GHOST, "bevel", bevel=.8, bias=.6)
    else:
        P = along(b.cx + 17, 28 + b.t, 2); g.part(g.limb([P(-17, 0), P(8, 0), P(13, -2), P(15, 2), P(11, 4)], [2.6, 2.6, 2.4, 2, 1.2]), WOOD, "round", bias=.2); c = P(6, 4.4); g.halo(*c, 9, "#98dc30", 150); g.stroke([P(11, 4), c], "#808c9c", smooth=False); vial(g, c[0], c[1] + 1, 3.6, PLAGUE); b.arm(1, GOWN, P(-1, 0), LEATHER, 5.4, bias=.6)
    x, y = b.hx, b.hy + 1
    g.part(g.poly(beak), BONE, "bevel", bevel=2.4, bias=.4)     # the beak, over everything
    g.crease([(x + 5, y + 2.4), (x + 10, y + 4 + d), (x + 16.4, y + 11 + d)], -1, smooth=False); g.dots([(x + 9, y), (x + 9, y + 1)], INK)
    for q in (4.6, 7, 9.4):
        g.stroke([(x + q, y + 3), (x + q + .4, y + 5)], "#72624e", smooth=False)
    g.part(g.ell(x + 3, y - 1.6, 3), BRONZE, "round", bias=.3); g.part(g.ell(x + 3, y - 1.6, 2), RED, "round", bias=.9, line=False, shadow=False); g.px(x + 2.4, y - 2.4, "#ffffff")
    return g.image()


def plague_cure(p):
    """A still on iron legs, boiling something that isn't ready."""
    g = fig(); hit = p == 3; f = p
    g.shadow_on_floor(23, 45.6, 14, 2, 110); g.halo(22, 23, 19, "#98dc30", 90 + 60 * hit)
    for d in (-1, 1):
        g.part(g.limb([(23 + d * 8, 31), (23 + d * 12, 38), (23 + d * 11, 45)], [3, 2.8, 2]), IRON, "round", bias=.3 - .4 * (d > 0))
    flame(g, 23, 44, 10 + 3 * hit, 13, f, FIRE, 3)
    for x in (17, 23, 29):
        g.part(g.limb([(x - 3, 44.6), (x + 3, 43.6)], 2.6, smooth=False), WOOD, "round", bias=-.1)
    g.part(g.limb([(25, 12), (31, 5), (39, 7), (40, 16), (39, 24)], [4, 3.6, 3.4, 3, 2.4]), BRONZE, "round", bias=.2)     # its coil
    g.part(g.poly([(36, 24), (42, 24), (42.6, 30), (35.4, 30)]), GHOST, "bevel", bevel=1.2, bias=.2); g.part(g.poly([(36, 27), (42, 27), (42.4, 30), (35.6, 30)]), PLAGUE, "flat", bias=.6, line=False, shadow=False)
    if f:
        g.part(g.ell(39, 25.6 - .4 * f, 1, 1.4), PLAGUE, "round", bias=1)
    g.part(g.limb([(23, 20), (23, 11)], 7, smooth=False), GHOST, "round", bias=.1); g.part(g.ell(23, 10, 4.6, 2.2), BRONZE, "round", bias=.4)
    g.part(g.ell(23, 26, 12.4, 10.4), GHOST, "round", bias=.1)
    w = math.sin(f * 2) * 1.2
    g.part(g.poly([(12, 24 + w), (18, 23), (24, 24.6), (29, 23), (34, 24 - w), (32, 31), (26, 35), (20, 35), (14, 31)], smooth=True), PLAGUE, "round", bias=.4, line=False)
    for k, (x, y, r) in enumerate(((17, 29, 1.7), (24, 31, 2), (29, 28, 1.6), (22, 26, 1.2))):
        g.part(g.ell(x, y - (f * 1.7 + k) % 4, r), PLAGUE, "round", bias=1.2, shadow=False)
    skull(g, 23, 29, .72, PLAGUE, "#0c2408", 0, 1)
    g.stroke([(13.4, 25), (14, 21), (17, 18)], "#ffffff", smooth=False); g.part(g.ring(23, 32, 11, 2, ry=4, a0=90, a1=270), IRON, "round", bias=.3)
    for k in range(3 + 2 * hit):
        x = 22 + math.sin(k * 2 + f) * (3 + hit * 3); g.part(g.ell(x, 6 - k * (1.6 if not hit else 1.2) + (k == 0) * 1.4, 3.4 - k * .4), PLAGUE, "round", bias=-.2 + k * .3)
    return g.image()


CURE = ramp("#601838", "#c04874", "#f084a8", "#ffbcd0", "#ffe8f0", "#ffffff")


def spilt_cure(p):
    """The one that works: a warm pool, little crosses rising off it, the flask it came out of."""
    g = fig(); w = (0, 1.2, -1.2, 1.6)[p]
    g.halo(24, 34, 22, "#ff94bc", 120)
    g.part(g.poly([(2, 38), (6, 33 - w * .4), (14, 34), (19, 30), (29, 30), (35, 33), (43, 32 + w * .4), (46.6, 38), (42, 43), (34, 42), (27, 45.6), (17, 44), (9, 44.6)], smooth=True), CURE, "bevel", bevel=2.6, bias=0)
    g.part(g.poly([(9, 38), (15, 36), (23, 33.6), (33, 35.6), (40, 36.6), (36, 40), (26, 42), (15, 41)], smooth=True), CURE, "round", bias=.7, line=False, shadow=False)
    for x, y, r in ((13, 39, 1.8), (28, 38, 2.4), (36, 38.4, 1.6), (20, 41, 1.6)):
        g.part(g.ell(x + w * .3, y, r, r * .7), CURE, "round", bias=1.2, shadow=False)
    g.part(g.poly([(33, 26), (40, 29), (42, 35), (37, 38), (31, 35), (29.6, 30)], smooth=True), GHOST, "round", bias=.3); g.part(g.limb([(33, 28), (27, 24)], 4, smooth=False), GHOST, "round", bias=.4); g.part(g.limb([(28.4, 22), (25.4, 26)], 2.2, smooth=False), GOLD, "round", bias=.3); g.part(g.poly([(32, 32), (41, 32), (40, 36), (36, 37), (32, 35)], smooth=True), CURE, "flat", bias=.6, line=False)
    for k, (x, y, r) in enumerate(((10, 27, 3.4), (20, 17, 4.6), (34, 13, 3.6), (13, 9, 2.6))):
        y -= (p * 2.4 + k) % 5 - 2; c = r * .36
        g.part(g.poly([(x - c, y - r), (x + c, y - r), (x + c, y - c), (x + r, y - c), (x + r, y + c), (x + c, y + c), (x + c, y + r), (x - c, y + r), (x - c, y + c), (x - r, y + c), (x - r, y - c), (x - c, y - c)]), CURE if k % 2 else WHITE, "bevel", bevel=.9, bias=.6)
    return g.image()


def bell(g, x, y, k, deg=0.0, mat=BRONZE, glow=None):
    """A church bell hanging from (x, y)."""
    P = along(x, y, 180 + deg); q = lambda u, v: P(u * k, v * k)  # noqa: E731
    g.part(g.ell(*q(17.4, 0), 2.4 * k), IRON, "round", bias=.4)
    g.part(g.poly([q(0, -2.4), q(0, 2.4), q(3, 5), q(10, 6.4), q(14, 9), q(17, 11), q(17, -11), q(14, -9), q(10, -6.4), q(3, -5)]), mat, "round", bias=.3, gain=1.2)
    g.part(g.poly([q(14.4, 10.4), q(17, 11.6), q(17, -11.6), q(14.4, -10.4)]), mat, "bevel", bevel=1, bias=.7); g.part(g.limb([q(5, -5), q(5, 5)], 1.6 * k, smooth=False), GOLD, "round", bias=.2, shadow=False)
    g.part(g.poly([q(7, 0), q(9.4, 2), q(12, 0), q(9.4, -2)]), GOLD, "bevel", bevel=.9, bias=.5); g.crease([q(12, 3), q(9, 5), q(6, 3.4)], -2, smooth=False)


def bellringer(p):
    """The Hollow Bellringer: a hunchback who tore his bell down, and rings it with people."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23, 1.36, 7.4)
    l, s = b.lean, b.s
    b.legs(LEATHER, ROTTEN, 6)
    b.torso(CLOTH, 7.6, 6.6, -.5, 4, "round")
    g.part(g.poly([(b.cx - 10 + l, b.sy - 2), (b.cx - 4 + l, b.sy - 3), (b.cx + 3, 30), (b.cx - 9, 31)]), LEATHER, "bevel", bevel=1.8, bias=.2)
    for q in (3, 7, 11):
        g.stroke([(b.cx - 1 + l, b.sy + q), (b.cx + 4 + l, b.sy + q + 1.4)], "#5c5458", smooth=False)
    g.part(g.limb([(b.cx - 9.6, 32), (b.cx, 33.6), (b.cx + 9.6, 32)], 3), WOOD, "round", bias=.1)
    for q in (-6, -1, 5):
        g.part(g.poly([(b.cx + q - 2, 33), (b.cx + q + 2.4, 33), (b.cx + q + s * .2, 39.4)]), CLOTH, "bevel", bevel=1, bias=-.4)
    # the hump, and what's grown on it
    g.part(g.ell(b.cx - 5 + l, b.sy - 6, 12.4, 9.4, -12), ROTTEN, "round", bias=.1, gain=1.1)
    g.crease([(b.cx - 13 + l, b.sy - 7), (b.cx - 6 + l, b.sy - 3), (b.cx + 1 + l, b.sy - 5)], -1); g.crease([(b.cx - 9 + l, b.sy - 13), (b.cx - 7 + l, b.sy - 7)], -1)
    for x, y, r in ((-12, -10, 2), (-6, -12.6, 2.6), (0, -11, 1.8), (-9, -5, 1.6), (-14, -4, 1.7)):
        g.part(g.ell(b.cx + x + l, b.sy + y, r), FLESH, "round", bias=.4); g.px(b.cx + x + l, b.sy + y - .6, "#d8fc84")
    b.arm(-1, ROTTEN, b.at(-1, -3.4, 13) if not wide else b.at(-1, -3, 11), ROTTEN, 6.4)
    if wide:
        h = (b.cx + 19, b.sy + 1)
        for k in range(6):
            u = k / 5; g.part(g.ell(h[0] + 2 + u * 17, h[1] - 3 - math.sin(u * 3.1) * 5, 2.4, 1.7, -30 + u * 70), IRON, "round", bias=.5 * (k % 2))
        for k in range(3):
            for d in (-1, 1):
                g.part(g.ring(75, 23, 16 + k * 5.4, 2 - k * .3, a0=(-26 if d > 0 else 154), a1=(26 if d > 0 else 206)), GOLD, "round", bias=.8, line=k < 2) if d > 0 else None
        bell(g, 63.4, 15.4, 1.34, -58); b.arm(1, ROTTEN, h, ROTTEN, 6.6)
    else:
        h = b.at(1, 6, 5); bell(g, h[0] + .6, h[1] + 1, .84, (0, 8, -8, 0)[p]); b.arm(1, ROTTEN, h, ROTTEN, 6)
    x, y = b.hx + 3.4, b.hy + 1
    g.part(g.ell(x, y, 6.4, 6.6), ROTTEN, "round", bias=.5); g.part(g.ell(x - 5.4, y + .6, 2, 2.6), ROTTEN, "round", bias=.1)
    g.part(g.poly([(x - 6, y - 2.4), (x - 4, y - 7.4), (x + 3, y - 7.6), (x + 6.4, y - 3), (x + 2, y - 4.4)]), WOOD, "bevel", bevel=1.4, bias=-.3)
    g.part(g.ell(x + 3.6, y - 1, 2.8, 2.6), SCLERA, "round", bias=.2); g.dots([(x + 4, y - 1.6), (x + 5, y - 1.6), (x + 4, y - .6), (x + 5, y - .6)], INK); g.stroke([(x - 2.6, y - .4), (x - .4, y)], "#1c1c10", smooth=False)
    g.part(g.ell(x + 2, y + 2, 2, 1.6), FLESH, "round", bias=.1); mouth(g, x + 1.6, y + 4.6, 6.6, 1.8 + 1.8 * wide, 3)
    return g.image()


def abbess(p):
    """The Plague Abbess: a crown of candles over a veil over nothing well, a censer smoking green."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23.6, 1.08, 7)
    l, s = b.lean, b.s
    b.robe(GOWN, 7.2, 13, 45.4, .1)
    g.part(g.poly([(b.cx - 3.6 + l, b.sy + 1), (b.cx + 4.6 + l, b.sy + 1), (b.cx + 5.4 + s * .5, 43), (b.cx + .8 + s * .5, 45), (b.cx - 4 + s * .5, 43)]), CLOTH, "bevel", bevel=1.4, bias=0)
    for a, c in (((0, 31), (0, 41)), ((-2.6, 34), (2.6, 34))):
        g.part(g.limb([(b.cx + .7 + a[0] + s * .3, a[1]), (b.cx + .7 + c[0] + s * .3, c[1])], 1.8, smooth=False), PLAGUE, "round", bias=0, shadow=False)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 8, y - 5), (x + 8.6, y - 5), (x + 10, y + 6), (x + 13, y + 17), (x + 5, y + 14), (x - 5, y + 14), (x - 13, y + 17), (x - 9.6, y + 6)]), GOWN, "bevel", bevel=2.6, bias=.7)     # the veil
    for d in (-1, 1):
        g.crease([(x + d * 8, y + 1), (x + d * 10, y + 13)], -1); g.stroke([(x + d * 6, y - 4), (x + d * 7, y + 5), (x + d * 5, y + 12)], "#807890", smooth=False)
    g.part(g.poly([(x - 6.4, y + 4), (x + 7, y + 4), (x + 8, y + 11), (x, y + 13.6), (x - 7.4, y + 11)]), CLOTH, "bevel", bevel=1.6, bias=.2)
    g.part(g.poly([(x - 4.8, y - 3.4), (x + 5.6, y - 3.4), (x + 6, y + 3), (x + 3, y + 8), (x - 2, y + 8), (x - 5, y + 3)], smooth=True), ROTTEN, "round", bias=.6)
    for d in (-1, 1):
        g.part(g.ell(x + .6 + d * 2.8, y + .4, 1.9, 1.7), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, x + .2 + d * 2.8, y, "#98dc30", 2, 2); g.stroke([(x + .6 + d * 3, y + 2.6), (x + .6 + d * 3.2, y + 6.4)], "#5ca41c", smooth=False)
    g.stroke([(x - 1, y + 5.6), (x + 2.6, y + 5.6)], "#1c1c10", smooth=False)
    g.part(g.poly([(x - 8, y - 6.4), (x + 8.8, y - 6.4), (x + 8, y - 2.4), (x - 7.2, y - 2.4)]), GOLD, "bevel", bevel=1.2, bias=.1); g.part(g.ell(x + .6, y - 4.4, 1.6), PLAGUE, "round", bias=.6)
    for k, q in enumerate((-6.6, -3, .6, 4.2, 7.6)):     # her candles
        h_ = (4, 6, 7.4, 6, 4)[k]; g.halo(x + q, y - 8 - h_, 5, "#ffb43c", 110); g.part(g.limb([(x + q, y - 6), (x + q, y - 6 - h_)], 2.4, smooth=False), CLOTH, "round", bias=.5); g.part(g.ell(x + q - .8, y - 5.4 - h_ * .4, .9, 1.6), CLOTH, "round", bias=.9, line=False); flame(g, x + q, y - 6 - h_, 4.4, 2.6, p + k, FIRE, 1, .7)
    # the book, the censer
    h = (b.cx - 5, b.sy + 12); b.arm(-1, GOWN, h, ROTTEN, 5.6, bias=.5); g.part(g.poly([(h[0] - 6, h[1] - 3), (h[0] + 1, h[1] - 4), (h[0] + 2, h[1] + 4), (h[0] - 5, h[1] + 5)]), CRIMSON, "bevel", bevel=1.1, bias=.2); g.part(g.ell(h[0] - 2, h[1] + .4, 1.4), GOLD, "round", bias=.4); g.part(g.ell(h[0] + 1.4, h[1] + 1.6, 2), ROTTEN, "round", bias=.4)

    def censer(x, y, k):
        g.halo(x, y, 11 * k, "#98dc30", 140); g.part(g.poly([(x - 4 * k, y - 1 * k), (x - 2.4 * k, y - 5 * k), (x, y - 7 * k), (x + 2.4 * k, y - 5 * k), (x + 4 * k, y - 1 * k)]), GOLD, "bevel", bevel=1.1 * k, bias=.4); g.part(g.ell(x, y + 1.6 * k, 4.6 * k, 3.8 * k), GOLD, "round", bias=.1); g.part(g.limb([(x - 4.4 * k, y), (x + 4.4 * k, y)], 1.6 * k, smooth=False), PLAGUE, "flat", bias=1); g.part(g.poly([(x - 1.6 * k, y + 5 * k), (x + 1.6 * k, y + 5 * k), (x, y + 8 * k)]), GOLD, "bevel", bevel=.7, bias=.2)
        for q in (-2, 0, 2):
            g.px(x + q * k, y + 2 * k, "#98dc30")
    if wide:
        h = (b.cx + 16, b.sy - 1); c = (71, 22)
        for x, y, r, m in ((82, 14, 6.4, -.5), (88, 22, 6, -.3), (82, 30, 6.6, -.4), (79, 21, 6, .3), (74, 11, 4, 0), (73, 34, 4, 0)):
            g.part(g.ell(x, y, r, r * .9), PLAGUE, "round", bias=m, line=m < .2, shadow=False)
        for k in range(8):
            u = k / 7; g.part(g.ell(h[0] + 1 + u * (c[0] - h[0] - 5), h[1] + (c[1] - h[1]) * u - math.sin(u * 3.1) * 4, 1.8, 1.3), GOLD, "round", bias=.4 * (k % 2))
        censer(*c, 1.6); b.arm(1, GOWN, h, ROTTEN, 5.6, bias=.5)
    else:
        h = b.at(1, 5.4, 1); c = (h[0] + 2.4 - s * .6, h[1] + 11)
        for k in range(4):
            u = k / 3; g.part(g.ell(h[0] + (c[0] - h[0]) * u, h[1] + 1 + 6 * u, 1.3, 1.5), GOLD, "round", bias=.4 * (k % 2))
        censer(*c, .84); b.arm(1, GOWN, h, ROTTEN, 5.6, bias=.5)
        for k in range(3):
            g.part(g.ell(c[0] + 3 + math.sin(p + k) * 1, c[1] + 6 - 0 * k, 1.4), PLAGUE, "round", bias=.2) if k == 0 else None
    return g.image()


VERMIN = ramp("#120c10", "#342830", "#5c4850", "#8a7074", "#bca4a0", "#ecdcd4")


def plague_rat(p):
    """A rat the size of a dog, with sores that glow."""
    wide = p == 3
    g, s, t = fig(wide), (0, 2.4, -2.4, 0)[p], (0, -1, 0, 0)[p]; dx = 5 * wide
    g.shadow_on_floor(23 + dx, 45, 17, 2, 110)
    g.part(g.limb([(9 + dx, 36), (3 + dx * .6, 40), (1 + dx * .4, 34), (4, 26), (2, 20)], [4, 3, 2.4, 2, .8]), FLESH, "round", bias=.1)
    for x, d in ((14, -1), (32, 1)):
        g.part(g.limb([(x + dx, 36), (x + 2 + s * d + dx, 43)], [5, 2.6]), VERMIN, "round", bias=-.6); g.part(g.ell(x + 4 + s * d + dx, 44.4, 3, 1.3), FLESH, "round", bias=-.3)
    g.part(g.poly([(6 + dx, 37 + t), (8 + dx, 27 + t), (17 + dx, 20 + t), (28 + dx, 22 + t), (36 + dx, 29 + t), (35 + dx, 37 + t), (26 + dx, 41 + t), (12 + dx, 42 + t)], smooth=True), VERMIN, "round", bias=.1)
    for k in range(7):     # matted fur
        P = along(9 + k * 3.8 + dx, 26 - math.sin(k / 6 * 3.1) * 5 + t, -56 + k * 6); g.part(g.poly([P(-2, -2.4), P(4.4, 0), P(-2, 2.4)]), VERMIN, "bevel", bevel=1, bias=.1)
    for x, y, r in ((13, 28, 2.4), (19, 24.6, 3), (25.6, 27, 2.2), (17, 34, 2)):
        g.halo(x + dx, y + t, r + 3, "#98dc30", 120); g.part(g.ell(x + dx, y + t, r), PLAGUE, "round", bias=.5); g.px(x - .6 + dx, y - .8 + t, "#ffffff")
    for x, d in ((11, 1), (28, -1)):
        g.part(g.limb([(x + dx, 36 + t), (x - 2 + s * d + dx, 40), (x + s * d + dx, 44)], [8 if x < 20 else 6, 4, 2.6]), VERMIN, "round", bias=.3); g.part(g.poly([(x - 1 + s * d + dx, 43), (x + 4 + s * d + dx, 43.4), (x + 6 + s * d + dx, 45.6), (x - 1 + s * d + dx, 45.6)]), FLESH, "bevel", bevel=.9, bias=.3)
    hx, hy = 35 + dx * 1.4, 30 + t; o = 4 * wide
    for q, m in ((-5, -.3), (-.6, .3)):
        g.part(g.ell(hx + q, hy - 6.4, 3.6, 4.2), VERMIN, "round", bias=m); g.part(g.ell(hx + q + .4, hy - 6, 2, 2.6), FLESH, "round", bias=m, line=False, shadow=False)
    if wide:
        g.part(g.poly([(hx, hy + 3), (hx + 8, hy + 3 + o), (hx + 6, hy + 6 + o), (hx - 2, hy + 6)]), VERMIN, "bevel", bevel=1.2, bias=-.2); g.part(g.poly([(hx + 1, hy + 2), (hx + 9, hy + 2), (hx + 7, hy + 4 + o)]), CRIMSON, "flat", bias=-1)
    g.part(g.poly([(hx - 7, hy - 2), (hx - 2, hy - 5.6), (hx + 4, hy - 3), (hx + 11, hy + 1), (hx + 10, hy + 4), (hx + 2, hy + 5), (hx - 6, hy + 4)], smooth=True), VERMIN, "round", bias=.5)
    g.part(g.ell(hx + 11, hy + 1.4, 1.7), FLESH, "round", bias=.5); lit(g, hx + 1.6, hy - 1.6, "#d8fc84", 3, 2)
    for q in (7, 9):
        g.part(g.poly([(hx + q - 1, hy + 3), (hx + q + 1, hy + 3), (hx + q, hy + 7.4)]), WHITE, "flat", bias=.4)
    for q in (-1, 1):
        g.stroke([(hx + 8, hy + 2), (hx + 4, hy + 5 + q * 2)], "#ecdcd4", smooth=False)
    if wide:
        for x, y, r in ((68, 33, 4), (77, 29, 5), (86, 34, 4), (80, 40, 3), (72, 25, 2.4), (90, 26, 2.4)):
            g.part(g.ell(x, y, r), PLAGUE, "round", bias=.3); g.px(x - r * .4, y - r * .4, "#ffffff")
    return g.image()


def penitent(p):
    """A hooded penitent who rings for the dead, and doesn't stop."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21, 1.06, 3)
    b.robe(CLOTH, 7.4, 11.6, 45.4, -.6, True)
    g.part(g.limb([(b.cx - 8, 31), (b.cx, 33), (b.cx + 8, 31)], 2.2), WOOD, "round", bias=.4); g.part(g.limb([(b.cx + 3, 32), (b.cx + 4 + b.s * .4, 41)], [1.8, 1.4]), WOOD, "round", bias=.3)
    for k in range(5):
        a = math.radians(200 - k * 36); g.part(g.ell(b.cx + math.cos(a) * 6.4 + b.lean, b.sy + 1 + math.sin(a) * -1 + abs(k - 2) * -1.4 + 4, 1.4), WOOD, "round", bias=.6)
    x, y = b.hood(CLOTH, DARK, 5, 0)
    for q in (-2.6, 2.6):
        lit(g, x + q, y - 1, "#98dc30", 2, 2)
    g.stroke([(x - 1.6, y + 1.4), (x - 1.6, y + 4)], "#5ca41c", smooth=False)
    h = b.at(-1, -1, 11); b.arm(-1, CLOTH, h, ROTTEN, 5.4, bias=0); skull(g, h[0] - 1, h[1] + 4.6, .62)
    if wide:
        h = (42, 20); g.part(g.limb([h, (48, 20)], 2.6, smooth=False), WOOD, "round", bias=.2)
        for k in range(3):
            g.part(g.ring(60, 21, 12 + k * 7, 2.6 - k * .4, a0=-34, a1=34), GOLD, "round", bias=.6)
        bell(g, 47, 19, 1, -84); b.arm(1, CLOTH, h, ROTTEN, 5.4)
    else:
        h = b.at(1, 5, 4 - 2 * (p == 1)); bell(g, h[0] + 1, h[1] + 2.4, .8, (0, 14, -14, 0)[p]); b.arm(1, CLOTH, h, ROTTEN, 5.4)
    return g.image()


LEECH = ramp("#0c060c", "#28141e", "#4c2430", "#783848", "#b0606c", "#f0b0b0")


def leech(g, pts, w):
    g.part(g.limb(pts, [w * .8] + [w] * (len(pts) - 2) + [w * .7]), LEECH, "round", bias=.1); e, d = pts[-1], pts[-2]; a = math.degrees(math.atan2(e[0] - d[0], d[1] - e[1])); c = along(*e, a)(w * .16, 0)
    g.part(g.ell(*c, w * .46), FLESH, "round", bias=.4); g.part(g.ell(*c, w * .22), DARK, "flat", bias=-1, line=False, shadow=False)


def leech_bearer(p):
    """A jar of leeches on two legs, its lid not quite on."""
    wide = p == 3
    g, s, t = fig(wide), (0, 1.8, -1.8, 0)[p], (0, 1, 0, 0)[p]
    g.shadow_on_floor(23, 45.4, 13, 2, 110)
    for d in (1, -1):
        x = 23 + d * 5 + (s if d < 0 else -s); g.part(g.limb([(23 + d * 5, 37), (x, 42)], [6, 5], smooth=False), LEATHER, "round", bias=-.4 * (d > 0)); g.part(g.poly([(x - 3, 41), (x + 3, 41), (x + 5.4, 45.6), (x - 3.4, 45.6)]), IRON, "bevel", bevel=1.2, bias=.3 - .4 * (d > 0))
    w = math.sin(p * 2)
    if wide:
        leech(g, [(30, 14), (44, 9), (58, 13), (72, 9)], 5.6); leech(g, [(32, 27), (48, 31), (64, 26), (86, 30)], 7); leech(g, [(30, 20), (46, 19), (62, 20), (79, 18)], 5)
        leech(g, [(10, 22), (4, 27), (6, 34)], 5)
    else:
        leech(g, [(11, 21 + t), (4, 25 + t), (5 + w, 34 + t)], 6); leech(g, [(35, 21 + t), (43, 24 + t), (41 - w, 33 + t)], 6); leech(g, [(24, 9), (30, 3 + t), (37, 5 + t + w)], 4.6)
    g.part(g.poly([(12, 13 + t), (34, 13 + t), (37, 20 + t), (37, 33 + t), (32, 39 + t), (14, 39 + t), (9, 33 + t), (9, 20 + t)]), GHOST, "bevel", bevel=2.6, bias=-.4)
    g.part(g.poly([(12, 17 + t), (34, 17 + t), (35, 32 + t), (31, 36.6 + t), (15, 36.6 + t), (11, 32 + t)]), CRIMSON, "round", bias=-.7, line=False, shadow=False)
    for k, pts in enumerate(([(14, 33), (18, 27), (16, 21)], [(32, 34), (27, 30), (31, 24)], [(21, 35), (24, 31), (20, 25)])):
        g.part(g.limb([(x + w * (k - 1), y + t) for x, y in pts], [3.4, 4, 2.4]), LEECH, "round", bias=.4, shadow=False)
    lit(g, 18, 23 + t, "#d8fc84", 3, 3); lit(g, 26, 23 + t, "#d8fc84", 3, 3); g.stroke([(12, 32 + t), (11.4, 21 + t), (14, 17 + t)], "#ffffff", smooth=False)
    for y in (15, 35.6):
        g.part(g.limb([(10, y + t), (36, y + t)], 3, smooth=False), BRONZE, "round", bias=.2)
        for x in (13, 23, 33):
            g.px(x, y - .6 + t, "#fff4d0")
    g.part(g.poly([(10, 13 + t), (13, 8 + t), (33, 6 + t), (36, 11 + t)]), BRONZE, "bevel", bevel=1.6, bias=.3); g.part(g.ell(22, 6 + t, 2.4, 2), GOLD, "round", bias=.4)
    return g.image()


# ---- the Hollow Patch

def gourd(g, x, y, rx, ry, mat=GOURD, bias=0.0):
    """A ribbed pumpkin, its lobes from the sides in."""
    for q, w in ((-.62, .42), (.62, .42), (-.32, .44), (.32, .44), (0, .4)):
        g.part(g.ell(x + q * rx, y, w * rx, ry * (1 - abs(q) * .22)), mat, "round", bias=bias + .2 - abs(q) * .5 - (.3 if q > 0 else 0), line=True, shadow=False)


def carve(g, pts, hot=1.0):
    g.part(g.poly(pts), FIRE, "flat", bias=hot, shadow=False)


def grin(g, x, y, w, h, teeth=4, hot=1.0, bend=2.0):
    """A carved smile with square teeth in it."""
    n = teeth * 2 + 1; up, dn = [], []
    for i in range(n + 1):
        u = i / n * 2 - 1; c = -bend * (u * u) + bend * .5
        up.append((x + u * w / 2, y - h / 2 + c + (h * .4 if i % 4 in (1, 2) else 0))); dn.append((x + u * w / 2, y + h / 2 * (1 - abs(u) * .8) + c - (h * .34 if i % 4 in (3, 0) and 0 < i < n else 0)))
    carve(g, up + dn[::-1], hot)


def stem(g, x, y, k=1.0, lean=1.0):
    g.part(g.limb([(x, y + 1 * k), (x + lean * .6 * k, y - 4 * k), (x + lean * 4 * k, y - 7 * k)], [5 * k, 3.6 * k, 2.6 * k]), VINE, "round", bias=.2); g.crease([(x + .4 * k, y), (x + lean * 1.4 * k, y - 4 * k)], -1)


def leafy(g, x, y, deg, k, mat=VINE, bias=.2):
    P = along(x, y, deg); g.part(g.poly([P(0, -1 * k), P(3 * k, -4 * k), P(5 * k, -2.4 * k), P(9 * k, -3 * k), P(8 * k, 0), P(9 * k, 3 * k), P(5 * k, 2.4 * k), P(3 * k, 4 * k), P(0, 1 * k)]), mat, "bevel", bevel=1.2 * k, bias=bias); g.crease([P(1 * k, 0), P(7 * k, 0)], -1, smooth=False)


def possessed_pumpkin(p):
    """The Possessed Pumpkin: king of the patch, a fire laughing inside, vines for arms."""
    wide = p == 3
    g = big(wide); t = (0, 1, -.6, 0)[p]; w = math.sin(p * 2.1) * 1.6; q = (0, .6, -.6, 1)[p]
    g.shadow_on_floor(24, 45.4, 22, 2, 140); g.halo(24, 28, 23, "#ff9428", 90)
    for d in (-1, 1):
        for k in range(2):
            g.part(g.limb([(24 + d * 10, 41), (24 + d * (17 + k * 4), 43 - k * 2), (24 + d * (22 + k), 45 - k * 5 + w * .4)], [4, 3, .8]), VINE, "round", bias=-.2)
    if not wide:
        g.part(g.limb([(39, 24), (45, 18 - w), (43, 9 - w), (46, 4 - w)], [4.6, 4, 3, .8]), VINE, "round", bias=-.1); leafy(g, 44, 14 - w, 60, .6); spike(g, 45, 18 - w, 110, 3, 1.8, VINE, .4)
    g.part(g.limb([(9, 24), (3, 18 + w), (5, 9 + w), (2, 4 + w)], [4.6, 4, 3, .8]), VINE, "round", bias=.2); leafy(g, 4.4, 13 + w, -60, .6); spike(g, 3, 18 + w, 250, 3, 1.8, VINE, .4)
    gourd(g, 24, 28.6 + t * .4, 22.6 + q * .3, 17 - q * .3)
    g.part(g.poly([(13, 15 + t), (17, 11 + t), (24, 12.4 + t), (31, 11 + t), (35, 15 + t), (30, 14.6 + t), (28, 18 + t), (24, 15 + t), (20, 18 + t), (18, 14.6 + t)]), VINE, "bevel", bevel=1.4, bias=.1)
    stem(g, 24, 13 + t, 1.5, 1); leafy(g, 20, 12 + t, -66, .9)
    hot = .7 + .4 * (p % 2) + .5 * wide
    for d in (-1, 1):     # eyes with something looking out
        x = 24 + d * 9
        carve(g, [(x - d * 6, 24.6 + t), (x + d * 6.4, 18.6 + t), (x + d * 5, 27.4 + t), (x - d * 2, 29 + t)], hot); g.part(g.ell(x + d * .4, 25 + t, 1.6, 2), DARK, "flat", bias=-1, line=False, shadow=False)
    carve(g, [(24, 27 + t), (26.4, 31.4 + t), (21.6, 31.4 + t)], hot)
    grin(g, 24, 36.4 + t, 32, 8.4 + 2 * wide, 5, hot, 5)
    for x, y in ((17, 37), (24, 38.6), (31, 37)):
        flame(g, x, y + t + 1, 3.4, 3, p + x, FIRE, 1, .4)
    for pts in ([(7, 27), (9, 30), (7.6, 34)], [(40, 30), (38.6, 34)]):
        g.crease([(x, y + t) for x, y in pts], -2, smooth=False)
    if wide:
        g.part(g.limb([(41, 27), (50, 19), (60, 25), (68, 20)], [6, 5.4, 5, 4.4]), VINE, "round", bias=.2); leafy(g, 52, 19, 10, .8); leafy(g, 60, 26, 170, .8)
        for a in (30, 150):
            spike(g, 56, 22, a, 4, 2.2, VINE, .4)
        for k, (y0, m) in enumerate(((9, -.4), (32, -.3))):
            g.part(g.limb([(66, 21), (73, y0 + 6 * (1 if k == 0 else -1) + 2), (84, y0 + 2)], [3, 2.6, .8]), VINE, "round", bias=.2)
        for k, (ww, m) in enumerate(((1, -.6), (.6, .5))):
            g.part(g.poly([(72, 14), (78, 8), (74 - k, 3 + k * 4), (84, 8), (86, 2 + k * 5), (92 - k * 2, 11), (95.6 - k * 3, 20), (91 - k * 2, 32), (84, 36 - k * 4), (74, 33 - k * 2)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
        gourd(g, 80, 21, 10.6, 9.6, GOURD, .2); stem(g, 80, 12.6, .7, 1)
        for d in (-1, 1):
            carve(g, [(80 + d * 1.6, 20), (80 + d * 6.6, 16.6), (80 + d * 5.4, 21)], 1.4)
        grin(g, 80, 25.4, 13.4, 4.4, 3, 1.4, 2.4)
    return g.image()


def pumpkinling(p):
    """As cross as the big one, and it can walk."""
    wide = p == 3
    g, s = fig(wide), (0, 2, -2, 0)[p]; t = (0, -1.6, -1, -2)[p]
    g.shadow_on_floor(23, 45.4, 11, 2, 110)
    for d in (-1, 1):
        x = 23 + d * 5 + (s if d < 0 else -s); g.part(g.limb([(23 + d * 4, 36 + t), (x + d * 1.4, 40), (x, 44)], [4, 3, 2.6]), VINE, "round", bias=.2 - .4 * (d > 0)); g.part(g.poly([(x - 2, 43), (x + 3, 43), (x + 5.4, 45.6), (x - 2.4, 45.6)]), VINE, "bevel", bevel=1, bias=.3 - .4 * (d > 0))
    for d in (-1, 1):
        if not (wide and d > 0):
            g.part(g.limb([(23 + d * 12, 26 + t), (23 + d * 18, 29 + t + s * d * .6), (23 + d * 17, 34 + t + s * d)], [3, 2.6, 2]), VINE, "round", bias=.1)
    gourd(g, 23, 26 + t, 15, 13); stem(g, 23, 14 + t, 1.1, 1); leafy(g, 20, 14 + t, -64, .9)
    for d in (-1, 1):
        carve(g, [(23 + d * 2.4, 23.6 + t), (23 + d * 9.4, 18.6 + t), (23 + d * 8, 25.6 + t)], .9 + .6 * wide)
    grin(g, 23, 32 + t, 19, 6 + 2 * wide, 3, .9 + .6 * wide, 3.4)
    if wide:
        for k, (w, m) in enumerate(((1, -.5), (.62, .5), (.3, 1.4))):
            g.part(g.poly([(37, 27), (48, 25 - 6 * w), (62, 25 - 10 * w), (76 - k * 5, 25 - 11 * w), (72 - k * 5, 22), (90 - k * 8, 25), (75 - k * 5, 30), (82 - k * 7, 30 + 9 * w), (64, 30 + 9 * w), (48, 30 + 5 * w), (37, 31)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
    return g.image()


HORSE = ramp("#050408", "#121018", "#242030", "#3c364c", "#645c7c", "#a89cc0")
FELFIRE = ramp("#0c3c14", "#28902c", "#64dc3c", "#b8ff6c", "#f0ffc8", "#ffffff")


def headless_rider(p):
    """The Headless Rider: a black horse with green fire for a mane, and his own head in his hand."""
    wide = p == 3
    g = big(wide); s, t = (0, 2.6, -2.6, 0)[p], (0, -1, .4, 0)[p]
    g.shadow_on_floor(24, 45.6, 21, 2, 130)
    for k in range(3):     # tail
        g.part(g.poly([(7, 26 + t), (3 - k * .6, 26 + k * 3 + t), (.4 + k, 36 + k * 2 + t + math.sin(p * 2 + k) * 1.6), (6, 33 + t)], smooth=True), FELFIRE, "round", bias=-.3 + k * .4, line=k == 0)
    legs = (((11, 31), (8 - s, 37), (10 - s, 43.4), -.7), ((31, 31), (35 + s, 36), (33 + s, 43.4), -.7), ((13.6, 32), (10 + s, 38), (13 + s, 44), .1), ((29, 32), (31 - s, 38), (28 - s, 44), .1))
    if wide:
        legs = (((10, 32), (6, 38), (9, 43.4), -.7), ((13, 33), (10, 39), (13, 44), .1), ((31, 28), (39, 26), (41, 33), -.6), ((32, 30), (40, 31), (43, 38), .2))
    for a, m, e, b in legs:
        g.part(g.limb([(a[0], a[1] + t), m, e], [7, 4, 3]), HORSE, "round", bias=b); flame(g, e[0], e[1] + 1, 5, 4.6, p, FELFIRE, 2, -.3 if b < 0 else 0); g.part(g.poly([(e[0] - 2.2, e[1] - .6), (e[0] + 2.4, e[1] - .6), (e[0] + 3.4, e[1] + 2), (e[0] - 2.6, e[1] + 2)]), IRON, "bevel", bevel=.9, bias=b + .3)
    g.part(g.poly([(6, 30 + t), (8, 23 + t), (18, 22 + t), (29, 21 + t), (35, 26 + t), (33, 33 + t), (24, 35 + t), (11, 35 + t)], smooth=True), HORSE, "round", bias=.1)
    hx, hy = 41, 14 + t
    g.part(g.limb([(30, 27 + t), (35, 20 + t), (39, 13 + t)], [12, 9, 6.4]), HORSE, "round", bias=.2)
    for k in range(5):     # the mane burns
        P = along(38 - k * 2.4, 9 + k * 3.6 + t, -62 - k * 4 + math.sin(p * 2 + k) * 7); g.part(g.poly([P(-1, -2.6), P(8, -1), P(11 - k, 1), P(-1, 2.8)]), FELFIRE, "bevel", bevel=1.2, bias=-.1 + .3 * (k % 2))
    g.part(g.poly([(hx - 4, hy - 5), (hx - 1.4, hy - 9.6), (hx + .4, hy - 4)]), HORSE, "bevel", bevel=1, bias=.4)
    g.part(g.poly([(hx - 5, hy - 2), (hx - 1, hy - 5), (hx + 3, hy - 2), (hx + 6.4, hy + 4.4), (hx + 5, hy + 7.4), (hx + 1.6, hy + 7), (hx - 2, hy + 3.4)]), HORSE, "round", bias=.6); lit(g, hx, hy - 1.6, "#b8ff6c", 2, 2); g.px(hx + 4.6, hy + 4.4, "#64dc3c")
    g.stroke([(hx - 3, hy + 2), (hx + 2, hy + 1), (hx + 4, hy + 3)], "#cc8c3a", smooth=False); g.stroke([(hx - 1, hy + 3), (31, 24 + t), (26, 22 + t)], "#93591e", smooth=False)
    # the cloak, the saddle, the man
    cx, sy = 21 + 1.6 * wide, 12 + t; w = math.sin(p * 2.1) * 1.4
    g.part(g.poly([(cx - 4, sy - 2), (cx + 3, sy - 1), (cx, 24 + t), (cx - 6, 33 + t), (cx - 11, 30 + w + t), (cx - 15, 35 + w + t), (cx - 19, 30 + w + t), (cx - 11, 20 + t)]), WITCH, "bevel", bevel=2.4, bias=0)
    g.part(g.poly([(14, 22 + t), (28, 21 + t), (29, 29 + t), (14, 30 + t)]), CRIMSON, "bevel", bevel=1.6, bias=0); g.stroke([(14, 29 + t), (29, 28 + t)], "#f0bc44", smooth=False)
    g.part(g.limb([(cx + 1, 21 + t), (cx + 7, 26 + t), (cx + 5, 35 + t)], [7, 6, 4.6]), GOWN, "round", bias=.4); g.part(g.poly([(cx + 2.4, 33 + t), (cx + 7.6, 33 + t), (cx + 10.4, 38 + t), (cx + 2.4, 38 + t)]), LEATHER, "bevel", bevel=1.2, bias=.3)
    g.part(g.poly([(cx - 6, sy), (cx + 6, sy), (cx + 5.4, 23 + t), (cx - 4.4, 23 + t)]), CRIMSON, "bevel", bevel=2, bias=.2)
    for q in (2, 5, 8):
        g.part(g.ell(cx + 1.4, sy + q, 1.1), GOLD, "round", bias=.4)
    g.part(g.poly([(cx - 7, sy + 2), (cx - 7.4, sy - 4), (cx - 3, sy - 1.6), (cx + 3, sy - 1.6), (cx + 7.6, sy - 4), (cx + 7, sy + 2), (cx, sy + 3)]), WITCH, "bevel", bevel=1.4, bias=.5)     # a collar, and nothing in it
    g.part(g.ell(cx, sy - 1, 2.8, 1.3), CRIMSON, "flat", bias=-1); flame(g, cx, sy - .4, 9 + 3 * wide, 6, p, FELFIRE, 3)

    def head(x, y, k, hot):
        g.halo(x, y, 12 * k, "#ffb43c", 120); gourd(g, x, y, 7 * k, 6 * k, GOURD, .2); stem(g, x, y - 5.4 * k, .5 * k, 1)
        for d in (-1, 1):
            carve(g, [(x + d * 1.2 * k, y - .6 * k), (x + d * 4.6 * k, y - 3 * k), (x + d * 3.8 * k, y + .4 * k)], hot)
        grin(g, x, y + 2.8 * k, 9 * k, 3 * k, 2, hot, 1.6 * k)
    if wide:     # he throws it
        for k, (u, m) in enumerate(((1, -.3), (.6, .6))):
            g.part(g.poly([(78, 19 - 8 * u), (66, 17 - 5 * u), (48 + k * 6, 13 - u), (60, 19), (46 + k * 8, 24), (62, 25 + 2 * u), (78, 21 + 9 * u)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
        head(82, 21, 1.6, 1.4); g.part(g.limb([(cx + 5, sy + 1), (cx + 13, sy - 2), (cx + 20, sy - 4)], [6, 5, 4]), WITCH, "round", bias=.4); g.part(g.ell(cx + 21, sy - 4.4, 2.8), DARK, "round", bias=1.6)
    else:
        g.part(g.limb([(cx + 5, sy + 1), (cx + 9.4, sy + 6), (cx + 13, sy + 5)], [6, 5, 4]), WITCH, "round", bias=.4); g.part(g.ell(cx + 13, sy + 5, 2.4, 2), DARK, "round", bias=1.6); g.part(g.limb([(cx - 5, sy + 2), (cx - 11, sy + 6), (cx - 12, sy + 1)], [6, 5.4, 4]), WITCH, "round", bias=.6); head(cx - 12, sy - 4.6, 1.14, .9 + .4 * (p % 2)); g.part(g.ell(cx - 12, sy + 2, 3, 1.8), DARK, "round", bias=1.6)
    return g.image()


HAG = ramp("#0c1c14", "#2c5038", "#548458", "#88b878", "#c0e0a0", "#f4ffdc")


def hollow_witch(p):
    """The Hollow Witch, bent over her broom, a hat older than the wood."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23, 1.08, 8)
    l, s = b.lean, b.s
    b.robe(WITCH, 7.4, 12.4, 45.4, 0, True)
    for x, y, m in ((-6, 40, GOURD), (4, 42, RED), (8, 37, LEAF)):     # patches
        g.part(g.poly([(b.cx + x - 2.2 + s * .4, y - 2), (b.cx + x + 2 + s * .4, y - 2.2), (b.cx + x + 2.2 + s * .4, y + 2), (b.cx + x - 2 + s * .4, y + 2)]), m, "bevel", bevel=.9, bias=-.2)
    g.part(g.limb([(b.cx - 9, 33), (b.cx, 35), (b.cx + 9, 33)], 2.6), LEATHER, "round", bias=.2); g.part(g.poly([(b.cx - 1.4, 32.6), (b.cx + 2.4, 32.6), (b.cx + 2.4, 36.6), (b.cx - 1.4, 36.6)]), GOLD, "bevel", bevel=.9, bias=.3); vial(g, b.cx - 6, 38, 1.8, PLAGUE); vial(g, b.cx + 6, 38, 1.8, PINK)
    g.part(g.poly([(b.cx - 10 + l, b.sy + 3), (b.cx - 8 + l, b.sy - 4), (b.cx + 8 + l, b.sy - 4), (b.cx + 10 + l, b.sy + 3), (b.cx + 5 + l, b.sy + 5), (b.cx + l, b.sy + 9), (b.cx - 5 + l, b.sy + 5)]), WITCH, "bevel", bevel=2, bias=.5)
    x, y = b.hx + 2, b.hy
    for q, a in ((-6, 12), (-3.6, 15), (6.6, 12)):     # hair
        g.part(g.limb([(x + q, y - 2), (x + q * 1.4, y + a * .5), (x + q * 1.3 + math.sin(p + q) * .6, y + a)], [4, 3.4, .8]), WHITE, "round", bias=-.3)
    g.part(g.poly([(x - 5, y - 4), (x + 5, y - 4), (x + 6, y + 2), (x + 8, y + 7.4), (x + 3, y + 7), (x - 2, y + 6.4), (x - 5, y + 2)], smooth=False), HAG, "round", bias=.4)
    g.part(g.poly([(x + 3, y - 2), (x + 9, y + 1), (x + 11, y + 4.4), (x + 7, y + 3.6), (x + 3, y + 3)]), HAG, "bevel", bevel=1.2, bias=.7); g.part(g.ell(x + 8, y + .4, 1), HAG, "round", bias=0)
    lit(g, x + .4, y - 2, "#ffe84c", 3, 2); g.stroke([(x - .6, y - 3.4), (x + 3.6, y - 2.4)], INK, smooth=False); g.stroke([(x + 1, y + 5), (x + 5.4, y + 4.6)], "#0c1c14", smooth=False); g.px(x + 4, y + 5, "#ffffff")
    g.part(g.ell(x, y - 4.4, 14, 3.4, 4), WITCH, "round", bias=.4)     # the hat
    g.part(g.poly([(x - 7.4, y - 5), (x - 5, y - 11), (x - 3, y - 16), (x - 8, y - 20), (x + 1, y - 19), (x + 4, y - 12), (x + 8, y - 4.6), (x, y - 3)]), WITCH, "bevel", bevel=2.2, bias=.4); g.part(g.limb([(x - 7, y - 6.4), (x + .4, y - 5), (x + 7.6, y - 6)], 2.8), GOURD, "round", bias=.1); g.part(g.poly([(x + 1, y - 8.4), (x + 5, y - 8.2), (x + 4.8, y - 4), (x + .8, y - 4.2)]), GOLD, "bevel", bevel=.9, bias=.3); g.crease([(x - 3, y - 15), (x + 1, y - 14)], -2)

    def broom(P, u0, u1):
        g.part(g.limb([P(u0, 0), P((u0 + u1) / 2, .8), P(u1, 0)], 2.2), WOOD, "round", bias=.2)
        for q in (-3.4, -1.6, 0, 1.6, 3.4):
            g.part(g.limb([P(u0 + 1, q * .3), P(u0 - 5, q * .9), P(u0 - 11, q * 1.2)], [2, 2.4, .8]), YELLOW, "round", bias=-.4 + .2 * (q < 0))
        g.part(g.limb([P(u0 - 1.4, -2), P(u0 - 1.4, 2)], 1.8, smooth=False), RED, "round", bias=.2)
    if wide:
        h = (b.cx + 17, b.sy - 2); b.arm(1, WITCH, h, HAG, 5.4, bias=.4)
        for q in (60, 85, 112):
            spike(g, *h, q, 5, 1.7, HAG, .3)
        g.halo(68, 21, 24, "#a47ce0", 130)
        for k in range(3):     # the hex
            pts = [(50 + u * 38, 21 + math.sin(u * 7 + k * 2.1) * (3 + u * 9)) for u in [i / 14 for i in range(15)]]; g.part(g.limb(pts, [1] + [2.4] * 13 + [.8]), (VIOLET, FELFIRE, PINK)[k], "round", bias=.4)
        skull(g, 74, 21, 1.36, GHOST, "#b88cff", 3)
        for x, y, r, m in ((59, 11, 3, PINK), (88, 9, 3.4, YELLOW), (62, 34, 2.8, YELLOW), (90, 32, 3, PINK)):
            star(g, x, y, r, m, 12, .7)
        P = along(b.cx - 12, 28, -8); broom(P, -8, 14); b.arm(-1, WITCH, P(2, 0), HAG, 5.4, bias=.3)
    else:
        P = along(b.cx + 14.6, 27 + b.t, 4); broom(P, -7, 19); b.arm(1, WITCH, P(1, 0), HAG, 5.4, bias=.4)
        h = b.at(-1, -5, 6); b.arm(-1, WITCH, h, HAG, 5.4, bias=.3); g.halo(h[0], h[1] - 5, 8, "#a47ce0", 150); flame(g, h[0], h[1] - 1, 8, 6, p, VIOLET, 3, .6)
    return g.image()


STRAW = ramp("#38200a", "#8c5c18", "#cc9830", "#f0cc5c", "#fff0a4", "#ffffff")


def straw(g, x, y, deg, n=4, k=1.0):
    for i in range(n):
        P = along(x, y, deg + (i - (n - 1) / 2) * 17); g.part(g.limb([P(0, 0), P(5 * k, 0)], [1.7 * k, .8], smooth=False), STRAW, "round", bias=.2 - .2 * (i % 2))


def scarecrow(p):
    """Off its pole, and nobody took the sickles away."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21.6, 1.02, 1.6)
    b.legs(NAVY, None, 5, foot=2.6)
    for d in (-1, 1):
        straw(g, b.cx + d * 4.6 + (b.s if d < 0 else -b.s * .8), 42, 180, 4, .8)
    b.torso(CRIMSON, 7.6, 6.4, .1)
    for y in (3, 8):
        g.stroke([(b.cx - 7 + b.lean, b.sy + y), (b.cx + 7.4 + b.lean * .8, b.sy + y)], "#ec6c80", smooth=False)
    g.part(g.poly([(b.cx + 1, b.sy + 5), (b.cx + 6, b.sy + 5), (b.cx + 6, b.sy + 10), (b.cx + 1, b.sy + 10)]), GOURD, "bevel", bevel=1, bias=0); straw(g, b.cx - 3, b.hip - 1, 180, 4, .9); b.belt(WOOD, None, w=6.6)
    x, y = b.hx, b.hy
    straw(g, x - 3, y + 7, 214, 3, .9); straw(g, x + 5, y + 7, 146, 3, .9)
    g.part(g.ell(x, y + .6, 6.8, 7), SAND, "round", bias=.1); g.crease([(x - 5, y - 2), (x - 3, y + 6)], -1)
    for q in (-3, 2.6):
        g.part(g.poly([(x + q - 1.6, y - 2), (x + q + 2, y - 1), (x + q + 1, y + 1.6), (x + q - 1, y + 1.4)]), DARK, "flat", bias=-1, line=False); lit(g, x + q, y - .4, "#ffbc34", 2, 1)
    g.stroke([(x - 4, y + 3.4), (x, y + 5), (x + 5, y + 3)], INK, smooth=False)
    for q in (-3, -.6, 1.8, 4):
        g.stroke([(x + q, y + 3), (x + q, y + 5.4)], INK, smooth=False)
    g.part(g.ell(x, y - 4, 11, 2.8, -4), LEATHER, "round", bias=.2); g.part(g.poly([(x - 6, y - 4.6), (x - 4, y - 11), (x - 7, y - 14), (x + 2, y - 13), (x + 5.4, y - 9), (x + 6.4, y - 4.6)]), LEATHER, "bevel", bevel=1.8, bias=.3); g.part(g.limb([(x - 5.6, y - 5.4), (x + 6, y - 5.4)], 2, smooth=False), CRIMSON, "round", bias=.2); straw(g, x + 5, y - 5, 60, 3, .7)

    def sickle(h, a, k, d):
        P = along(*h, a); g.part(g.limb([P(-3 * k, 0), P(4 * k, 0)], 2.2 * k, smooth=False), WOOD, "round", bias=.2)
        g.part(g.poly([P(3 * k, -1.6 * d * k), P(9 * k, -2.4 * d * k), P(15 * k, 2 * d * k), P(16 * k, 9 * d * k), P(11 * k, 15 * d * k), P(12 * k, 9 * d * k), P(10 * k, 4.4 * d * k), P(4 * k, 2 * d * k)], smooth=True), STEEL, "bevel", bevel=1.4 * k, bias=.5)
    if wide:
        sickle((44, 16), 76, 1.7, 1); sickle((40, 29), 92, 1.5, 1); b.arm(1, CRIMSON, (43, 16), STRAW, 5); b.arm(-1, CRIMSON, (39, 29), STRAW, 5, bias=.4)
    else:
        for d in (-1, 1):
            h = b.at(d, d * 3.4, 9); sickle(h, 180 - d * 14, .74, -d); b.arm(d, CRIMSON, h, STRAW, 5)
    return g.image()


def hollow_bat(p):
    """A great bat with a lamp of a belly."""
    wide = p == 3
    g, t = fig(wide), (0, -2.4, 2, 0)[p]; up = (9, 14, -3, 10)[p]; cx = 24
    for d in (1, -1):
        batwing(g, cx + d * 4, 23 + t, d, 20, up, WITCH, VIOLET, 4, 15, .1 - .4 * (d > 0))
    for d in (-1, 1):
        spike(g, cx + d * 2.6, 35 + t, 180 - d * 14, 6, 2.2, WITCH, .2)
    g.halo(cx, 29 + t, 12, "#ff9428", 140)
    g.part(g.ell(cx, 27 + t, 7.6, 10), WITCH, "round", bias=.3); g.part(g.ell(cx, 30 + t, 5.4, 6.6), GOURD, "round", bias=.6)
    for y in (27, 30, 33):
        g.crease([(cx - 4, y + t), (cx, y + 1.4 + t), (cx + 4, y + t)], -1)
    x, y = cx, 18 + t
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1.4, y - 4), (x + d * 7, y - 2), (x + d * 7.6, y - 13)]), WITCH, "bevel", bevel=1.4, bias=.3 - .4 * (d > 0)); g.part(g.poly([(x + d * 3.4, y - 4), (x + d * 6, y - 3.4), (x + d * 6.6, y - 9.4)]), PINK, "flat", bias=-1, line=False, shadow=False)
    g.part(g.ell(x, y, 7.2, 6.4), WITCH, "round", bias=.6)
    lit(g, x - 5, y - 2.4, "#ffd040", 3, 3); lit(g, x + 2.4, y - 2.4, "#ffd040", 3, 3); g.part(g.ell(x, y + .6, 1.8, 1.2), PINK, "round", bias=-.2)
    if wide:
        mouth(g, x, y + 4, 8, 5, 4)
        for k in range(4):
            g.part(g.ring(34, 23, 14 + k * 11, 3 - k * .3, a0=-30, a1=30), GOURD if k % 2 == 0 else VIOLET, "round", bias=.5)
    else:
        for q in (-2.4, 2.4):
            g.part(g.poly([(x + q - 1, y + 2.6), (x + q + 1, y + 2.6), (x + q, y + 6)]), WHITE, "flat", bias=.4)
    return g.image()


def harvest_ghost(p):
    """A ghost that found a face it liked, and carries a candle to see with."""
    wide = p == 3
    g, t = fig(wide), (0, -1.4, 1.2, 0)[p]; cx, l, w = 22, 2.4 * wide, math.sin(p * 2.1) * 1.8
    g.part(g.poly([(cx - 9 + l, 21 + t), (cx + 9 + l, 21 + t), (cx + 12, 32 + t), (cx + 13 + w, 44 + t), (cx + 8 + w, 40 + t), (cx + 4 + w, 46), (cx - 1 + w, 41 + t), (cx - 6 + w, 46), (cx - 9 + w, 40 + t), (cx - 13 + w, 43 + t), (cx - 12, 32 + t)]), GHOST, "bevel", bevel=3.4, bias=.1)
    for q in (-6, 0, 6):
        g.crease([(cx + q + l, 26 + t), (cx + q * 1.2 + w * .6, 40 + t)], -1)
    for x, a in ((-7, 200), (-2, 180), (4, 170), (8, 150)):
        leafy(g, cx + x + l, 20 + t, a, .7, VINE if x % 2 else GOURD, .1)
    x, y = cx + l * 1.4, 13 + t
    gourd(g, x, y, 11.6, 10); stem(g, x, y - 9, .9, 1)
    for d in (-1, 1):
        carve(g, [(x + d * 1.8, y - .6), (x + d * 7.4, y - 5), (x + d * 6.4, y + 1)], .9 + .6 * wide)
    grin(g, x, y + 5, 15, 5 + wide, 3, .9 + .6 * wide, 3)

    def candle(x, y, k):
        g.halo(x, y - 9 * k, 9 * k, "#ffb43c", 150); g.part(g.ell(x, y, 4 * k, 1.6 * k), GOLD, "round", bias=.2); g.part(g.limb([(x, y - .6 * k), (x, y - 7 * k)], 3 * k, smooth=False), CLOTH, "round", bias=.6); flame(g, x, y - 7 * k, 6 * k, 3.6 * k, p, FIRE, 1, .6)
    g.part(g.limb([(cx - 8 + l, 24 + t), (cx - 14, 28 + t), (cx - 14.6, 33 + t)], [6.4, 5.6, 4]), GHOST, "round", bias=.2)
    if wide:
        g.part(g.limb([(cx + 8 + l, 24), (38, 24), (47, 23)], [6.6, 6, 4.4]), GHOST, "round", bias=.4); candle(49, 22, 1.1)
        for k, (w_, m) in enumerate(((1, -.5), (.6, .5), (.3, 1.4))):
            g.part(g.poly([(52, 16), (60, 14 - 5 * w_), (72, 15 - 9 * w_), (84 - k * 5, 14 - 6 * w_), (80 - k * 5, 15), (93 - k * 8, 18), (82 - k * 5, 21), (84 - k * 6, 21 + 7 * w_), (70, 20 + 7 * w_), (58, 18 + 4 * w_)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
    else:
        g.part(g.limb([(cx + 8, 24 + t), (cx + 14, 27 + t), (cx + 17, 24 + t)], [6.4, 5.6, 4]), GHOST, "round", bias=.4); candle(cx + 18, 23 + t, .8)
    return g.image()


# ---- the Primal Basin

HIDE = ramp("#04181a", "#0c3a38", "#186458", "#309078", "#70c8a0", "#d8ffe0")
UNDER = ramp("#3c3014", "#847030", "#bca858", "#e4d48c", "#fcf4c8", "#ffffff")
CHARGE = ramp("#0c3c8c", "#2084e0", "#5cc8ff", "#b4f0ff", "#f0fcff", "#ffffff")


def kaiju(p):
    """The Ancient Kaiju: a mountain that stood up. When the plates down its back light, move."""
    hit = p == 3
    g = big(hit); s, t = (0, 1.8, -1.8, 0)[p], (0, .8, 0, 0)[p]
    plate = CHARGE if hit else RUINP
    g.shadow_on_floor(24, 45.6, 21, 2, 150)
    if hit:
        g.halo(15, 20, 18, "#5cc8ff", 150)
    g.part(g.limb([(15, 36), (7, 38), (2, 33 + s * .5), (1.4, 25 + s)], [15, 10, 6, 1.4]), HIDE, "round", bias=-.2)
    for x, y, a, k in ((3.4, 30, -62, .6), (6, 32, -50, .8)):
        P = along(x, y + s * .3, a); g.part(g.poly([P(-1, -3 * k), P(5 * k, -3.6 * k), P(9 * k, 0), P(4 * k, 2.4 * k), P(-1, 3 * k)]), plate, "bevel", bevel=1, bias=.3)
    for x, y, a, k in ((9, 31, -66, 1), (9.4, 25, -60, 1.24), (12, 18.6, -50, 1.4), (17, 12.6, -40, 1.24), (22, 8.6, -30, .9)):     # the plates
        P = along(x, y + t, a); g.part(g.poly([P(-2, -4 * k), P(5 * k, -5.6 * k), P(7 * k, -2.4 * k), P(12 * k, -.4 * k), P(7 * k, 1.6 * k), P(6 * k, 4.6 * k), P(-2, 4 * k)]), plate, "bevel", bevel=1.8, bias=.2); g.stroke([P(0, 0), P(8 * k, -.4 * k)], "#ffffff" if hit else "#b0c0d8", smooth=False)
    for d in (1, -1):     # legs like piers
        x = 25 + d * 7.4 + (s if d < 0 else -s) * .8; g.part(g.limb([(24 + d * 6, 33 + t), (x, 41)], [15, 11]), HIDE, "round", bias=.1 - .7 * (d > 0)); g.part(g.poly([(x - 6, 40), (x + 5, 40), (x + 8, 45.6), (x - 6.4, 45.6)]), HIDE, "bevel", bevel=1.8, bias=.2 - .6 * (d > 0))
        for c in (0, 3.4, 6.8):
            spike(g, x + c, 44, 104, 3.4, 2.4, BONE, .4 - .4 * (d > 0))
    if not hit:
        g.part(g.limb([(34, 23 + t), (41, 26 + t), (42, 30 + t)], [7, 5.4, 4.4]), HIDE, "round", bias=-.7)
    g.part(g.poly([(11, 34 + t), (11, 24 + t), (16, 15 + t), (25, 11 + t), (33, 15 + t), (37, 25 + t), (35, 36 + t), (25, 41 + t), (15, 40 + t)], smooth=True), HIDE, "round", bias=0, gain=1.15)
    g.part(g.poly([(27, 16 + t), (34, 18 + t), (37, 27 + t), (34, 36 + t), (26, 40 + t), (24, 32 + t), (27, 24 + t)], smooth=True), UNDER, "round", bias=0)
    for y in (21, 25, 29, 33):
        g.crease([(26, y + t), (31, y + 1.4 + t), (37, y + t)], -1)
    for x, y in ((15, 25), (18, 30), (14, 33), (19, 20), (21, 35), (22, 26)):
        g.part(g.ell(x, y + t, 1.8, 1.3), HIDE, "round", bias=.6, shadow=False, line=False)
    hx, hy = (34, 10 + t) if not hit else (38, 12)
    g.part(g.limb([(26, 19 + t), (30, 14 + t), (hx - 1, hy + .6)], [15, 13, 10]), HIDE, "round", bias=.2)
    o = 5.4 if hit else 2; q = lambda a, c: (hx + a, hy + c)  # noqa: E731
    for a, c, dg, ln in ((-5, -4, -52, 6), (-2, -5.4, -36, 6), (1.4, -5.6, -16, 4.6)):
        spike(g, *q(a, c), dg, ln, 3, BONE, .1)
    g.part(g.poly([q(-2, 3), q(7, 4 + o), q(12, 2.4 + o), q(12, 5.4 + o), q(5, 8 + o * .7), q(-4, 7)]), HIDE, "bevel", bevel=1.6, bias=-.2); g.part(g.poly([q(0, 2), q(12, 1.6), q(11, 4 + o), q(3, 5 + o * .5)]), CHARGE if hit else CRIMSON, "flat", bias=1 if hit else -1.2, line=False, shadow=False)
    g.part(g.poly([q(-7, 0), q(-4, -5.4), q(2, -6), q(6, -4), q(12.4, -2.6), q(13.4, 1), q(8, 2.6), q(0, 4), q(-6, 5)]), HIDE, "round", bias=.6, gain=1.2)
    for a in (3, 5.6, 8.2, 10.8):
        g.part(g.poly([q(a - 1, 1.6), q(a + 1, 1.6), q(a, 4.6)]), WHITE, "flat", bias=.4, shadow=False)
        g.part(g.poly([q(a - .6, 4 + o), q(a + 1.4, 3.8 + o), q(a + .4, 1.4 + o)]), WHITE, "flat", bias=0, shadow=False)
    lit(g, *q(2.4, -2.6), "#ffc84c" if not hit else "#b4f0ff", 3, 2); g.stroke([q(1, -4), q(6, -2.4)], "#04181a", smooth=False); g.px(*q(11, -1), INK)
    # the near arm
    if hit:
        g.part(g.limb([(22, 23), (30, 27), (38, 26)], [9, 7, 5.4]), HIDE, "round", bias=.4)
        for a in (66, 92, 118):
            spike(g, *along(39, 26, a)(1, 0), a, 6, 2.4, BONE, .4)
        for k, (w, m) in enumerate(((1, -.5), (.62, .4), (.3, 1.3))):     # and the light
            g.part(g.poly([(50, 16), (58, 17 - 5 * w), (74, 18 - 9 * w), (88, 18 - 12 * w), (95.6, 18 - 11 * w), (95.6, 19 + 11 * w), (88, 19 + 12 * w), (74, 18 + 9 * w), (58, 18 + 5 * w), (50, 19)]), CHARGE, "round", bias=m, line=k == 0, shadow=False)
        for x in (62, 73, 85):
            g.part(g.ring(x, 18, 9 + (x - 62) * .22, 2, ry=None, a0=-50, a1=50), CHARGE, "round", bias=1.4, shadow=False)
    else:
        g.part(g.limb([(21, 22 + t), (28, 28 + t), (36, 28 + t)], [9.4, 7.4, 5.6]), HIDE, "round", bias=.5); g.part(g.ell(37, 28.4 + t, 3.4), HIDE, "round", bias=.5)
        for a in (80, 112, 144):
            spike(g, *along(37, 28.4 + t, a)(2, 0), a, 5.4, 2.4, BONE, .4)
    return g.image()


RUINP = ramp("#101c2c", "#30506c", "#5c88a0", "#98c4cc", "#d4f0ec", "#ffffff")
TYRANT = ramp("#141804", "#363e10", "#5c6a1c", "#8c9c34", "#c4cc68", "#f8f8c0")


def dino_leg(g, hip, knee, ank, toe, w, mat, bias, k=1.0):
    g.part(g.limb([hip, knee, ank, toe], [w, w * .7, w * .36, w * .36]), mat, "round", bias=bias); x, y = toe
    g.part(g.poly([(x - 2.4 * k, y - 1.4 * k), (x + 3 * k, y - 1.4 * k), (x + 7 * k, y + 1.6 * k), (x - 2.4 * k, y + 1.6 * k)]), mat, "bevel", bevel=1.1 * k, bias=bias + .1)
    for c in (2, 4.4, 6.8):
        spike(g, x + c * k, y + .6 * k, 108, 2.6 * k, 1.6 * k, BONE, .4 + bias)


def plume(g, x, y, deg, ln, mat):
    P = along(x, y, deg); g.part(g.poly([P(0, -.8), P(ln * .5, -ln * .2), P(ln, 0), P(ln * .5, ln * .18), P(0, .8)], smooth=True), mat, "bevel", bevel=1.1, bias=.2); g.crease([P(1, 0), P(ln * .8, 0)], 1, smooth=False)


def tyrant(p):
    """The Tyrant King: all head, one eye scarred, a crown of feathers it grew itself."""
    wide = p == 3
    g = big(wide); s, t = (0, 2.4, -2.4, 0)[p], (0, .8, -.4, 0)[p]
    g.shadow_on_floor(23, 45.6, 18, 2, 130)
    g.part(g.limb([(15, 27 + t), (7, 25 + t), (2.4, 19 + t), (1, 12 + t)], [14, 9, 5, 1]), TYRANT, "round", bias=0)
    dino_leg(g, (24, 30 + t), (29 - s, 35), (24 - s, 40), (26 - s, 44), 11, TYRANT, -.7, 1.1)
    g.part(g.poly([(7, 27 + t), (13, 19 + t), (24, 15 + t), (33, 17 + t), (35, 25 + t), (28, 34 + t), (16, 35 + t)], smooth=True), TYRANT, "round", bias=.1, gain=1.1)
    g.part(g.poly([(35, 23 + t), (33, 31 + t), (25, 36 + t), (16, 35.6 + t), (25, 31 + t), (30, 26 + t)]), UNDER, "bevel", bevel=1.5, bias=-.1)
    for k in range(6):     # war paint: stripes
        x = 6.6 + k * 4; y = 22.6 - k * 1.1 + t; g.part(g.poly([(x - 1.4, y - .4), (x + 1.8, y - 1), (x + 1.4, y + 7 - abs(k - 3))]), CRIMSON, "flat", bias=.3, line=False, shadow=False)
    dino_leg(g, (15, 29 + t), (20 + s, 36), (13 + s, 40.4), (16 + s, 44), 14, TYRANT, .3, 1.2)
    for d, b in ((1, -.4), (0, .3)):     # arms nobody mentions
        x = 31 + d * 1.6; g.part(g.limb([(x, 28 + t), (x + 4, 31 + t), (x + 7, 29.6 + t)], [3.6, 2.8, 2]), TYRANT, "round", bias=b); spike(g, x + 7, 29.4 + t, 80, 3, 1.5, BONE, .3); spike(g, x + 7, 30.4 + t, 124, 3, 1.5, BONE, .3)
    hx, hy = (34, 12 + t) if not wide else (44, 17)
    g.part(g.limb([(27, 22 + t), ((26 + hx) / 2, 17 + t), (hx - 3, hy)], [16, 14, 13]), TYRANT, "round", bias=.2)
    for k, (a, ln, m) in enumerate(((-104, 12, RED), (-84, 14, CRIMSON), (-64, 15, RED), (-44, 14, GOURD), (-24, 11, RED))):
        plume(g, hx - 6 + k * .8, hy - 4 + abs(k - 2) * .4, a, ln, m)
    k_ = 1.0 if not wide else 1.46; o = 3 if not wide else 7
    q = lambda a, c: (hx + a * k_, hy + c * k_)  # noqa: E731
    g.part(g.poly([q(-4, 3), q(5, 4 + o), q(11, 3 + o), q(12, 6 + o), q(4, 9 + o * .7), q(-6, 8)]), TYRANT, "bevel", bevel=1.8, bias=-.1); g.part(g.poly([q(-2, 2), q(12.4, 1.6), q(11, 4 + o), q(3, 5 + o * .7), q(-2, 5)]), CRIMSON, "flat", bias=-1.1, line=False, shadow=False)
    g.part(g.limb([q(0, 5 + o * .4), q(6, 5 + o * .7), q(9, 3.6 + o * .8)], [2.4 * k_, 2.4 * k_, 1]), FLESH, "round", bias=.1)
    g.part(g.poly([q(-7, 0), q(-5, -6), q(1, -7.4), q(6, -5), q(12, -4), q(14.4, 0), q(13, 2.4), q(6, 2.6), q(0, 4.6), q(-6, 5.6)]), TYRANT, "round", bias=.6, gain=1.2)
    g.part(g.ell(*q(3, -5.4), 3.4 * k_, 1.8 * k_, 10), TYRANT, "round", bias=1); g.crease([q(5, -1), q(12, 0)], -1)
    for a in range(5):
        x = 2 + a * 2.6; ln = 4.6 if a % 2 == 0 else 3.4
        g.part(g.poly([q(x - 1.1, 2), q(x + 1.2, 1.8), q(x, 2 + ln)]), WHITE, "flat", bias=.4, shadow=False)
        g.part(g.poly([q(x - .8, 4.4 + o), q(x + 1.2, 4.2 + o), q(x + .4, 1.4 + o)]), WHITE, "flat", bias=0, shadow=False)
    lit(g, *q(1.6, -3.4), "#ffc84c", 3, 2); g.stroke([q(.4, -4.6), q(5, -3)], INK, smooth=False); g.stroke([q(4, -7), q(2.4, -1), q(4, 2)], "#ff8064", smooth=False); g.px(*q(13, -1.4), INK)
    if wide:     # the roar
        for k in range(3):
            g.part(g.ring(58, 22, 13 + k * 8, 3 - k * .4, a0=-32, a1=36), UNDER, "round", bias=.7)
    return g.image()


ELDERH = ramp("#120c1c", "#34264a", "#5c4878", "#8c74a8", "#c4b0d8", "#f8f0ff")


def horned_elder(p):
    """The Three-Horned Elder: a frill painted by somebody long gone, moss in every fold."""
    wide = p == 3
    g = big(wide); s, t = (0, 1.8, -1.8, 0)[p], (0, .8, 0, 0)[p]; dx = 0
    g.shadow_on_floor(23, 45.6, 21, 2, 140)
    g.part(g.limb([(8, 27 + t), (3, 31 + t), (1.4, 38)], [9, 5, 1]), ELDERH, "round", bias=-.1)
    for x, d in ((14, -1), (31, 1)):
        g.part(g.limb([(x, 32 + t), (x + s * d, 43)], [9, 7]), ELDERH, "round", bias=-.8); g.part(g.ell(x + s * d, 44.4, 4.4, 1.6), ELDERH, "round", bias=-.7)
    g.part(g.poly([(4, 30 + t), (7, 19 + t), (17, 13 + t), (28, 15 + t), (36, 22 + t), (35, 34 + t), (24, 38 + t), (9, 37 + t)], smooth=True), ELDERH, "round", bias=.1, gain=1.1)
    for pts in ([(10, 21), (9, 27), (11, 33)], [(17, 27), (18, 34)], [(24, 18), (25, 25)]):
        g.crease([(x, y + t) for x, y in pts], -1)
    for x, y, w in ((10, 17.6, 5), (18, 13.6, 6.4), (26, 15.4, 4.6)):     # a garden on its back
        g.part(g.ell(x, y + t, w, 2.6), MOSS, "round", bias=.3)
    for x, y, m in ((8, 15, PINK), (15, 11, YELLOW), (20, 11.4, PINK), (26, 13, WHITE)):
        g.part(g.ell(x, y + t, 1.4), m, "round", bias=.5)
    for x, d in ((11, 1), (28, -1)):
        g.part(g.limb([(x, 31 + t), (x + s * d, 42)], [12, 8]), ELDERH, "round", bias=.3); g.part(g.poly([(x - 4.4 + s * d, 41), (x + 4 + s * d, 41), (x + 5 + s * d, 45.6), (x - 5 + s * d, 45.6)]), ELDERH, "bevel", bevel=1.4, bias=.3)
        for c in (-2.4, .4, 3.2):
            g.part(g.ell(x + s * d + c, 45, 1.5, 1.2), BONE, "round", bias=.3)
    hx, hy = (37, 24 + t) if not wide else (43, 25)
    F = along(hx - 6, hy - 3, 0)     # the frill
    pts = []
    for k in range(9):
        a = math.radians(-112 + k * 26); pts.append((hx - 6 + math.sin(a) * 11, hy - 4 - math.cos(a) * 13.4))
    for k, (x, y) in enumerate(pts):
        spike(g, x, y, -112 + k * 26, 3.4, 3, BONE, .2)
    g.part(g.poly(pts + [(hx - 2, hy + 6), (hx - 10, hy + 6)], smooth=True), ELDERH, "bevel", bevel=2.4, bias=.3)
    for k in (1, 3, 5, 7):     # painted
        x, y = pts[k]; mx, my = hx - 6 + (x - hx + 6) * .66, hy - 4 + (y - hy + 4) * .66; g.part(g.ell(mx, my, 2.7, 2.3), RED, "round", bias=.1, shadow=False); g.part(g.ell(mx, my, 1.2, 1), YELLOW, "flat", bias=.6, line=False, shadow=False)
    q = lambda a, c: (hx + a, hy + c)  # noqa: E731
    k_ = 1 if not wide else 2
    g.part(g.limb([q(-2, -5), q(4, -11 if not wide else -9), q(9 if not wide else 26, -15 if not wide else -10)], [4.6, 3.8, .8]), BONE, "round", bias=-.2)
    g.part(g.poly([q(-8, -3), q(-3, -6.4), q(3, -4), q(8, 0), q(10, 5), q(6, 9), q(0, 8), q(-7, 6)], smooth=True), ELDERH, "round", bias=.6, gain=1.1)
    g.part(g.poly([q(5, 1), q(9.4, 2.4), q(10.6, 7), q(8, 10.4), q(6.4, 6.4)]), BONE, "bevel", bevel=1.2, bias=0); g.crease([q(1, 6), q(7, 6.4)], -2)
    g.part(g.limb([q(-4, -3), q(3, -6 if not wide else -4), q(10 if not wide else 30, -8 if not wide else -2)], [5.4, 4.4, .8]), BONE, "round", bias=.4)
    spike(g, *q(7, 1), 40 if not wide else 78, 6 if not wide else 12, 3.4, BONE, .4)
    for x in (.4, 2.4):
        g.stroke([q(x - 2, -6 + x), q(x - 1, -2 + x * .2)], "#72624e", smooth=False)
    lit(g, *q(0, -.4), "#ffc84c", 3, 2); g.stroke([q(-1, -1.8), q(4, -.4)], INK, smooth=False)
    if wide:     # the charge
        for y, x0, x1, m in ((13, 74, 93, -.1), (21, 77, 95, .2), (30, 60, 88, 0)):
            g.part(g.limb([(x0, y), (x1, y)], [.8, 2.8], smooth=False), WHITE, "round", bias=m)
        for x, y, r in ((60, 40, 4), (68, 36, 3), (76, 42, 3.6), (55, 44, 2.6), (84, 38, 2.4)):
            g.part(g.poly([(x - r, y + r * .6), (x - r * .6, y - r * .7), (x + r * .5, y - r), (x + r, y + .2), (x + r * .5, y + r * .8)]), STONE, "bevel", bevel=1, bias=.3)
    return g.image()


RAPT = ramp("#2c0c04", "#74280c", "#b85418", "#ec8c34", "#ffc478", "#fff0c8")


def raptor(p):
    """Striped, feathered, and there's always another one."""
    wide = p == 3
    g, s, t = fig(wide), (0, 3, -3, 0)[p], (0, -1.4, .6, -2)[p]; dx = 4 * wide
    g.shadow_on_floor(22 + dx, 45.4, 12, 2, 100)
    g.part(g.limb([(16 + dx, 26 + t), (8 + dx, 25 + t), (2 + dx * .5, 19 + t)], [8, 4.6, 1]), RAPT, "round", bias=0)
    for a, m in ((-88, BLUE), (-66, TEAL), (-46, BLUE)):
        plume(g, 3.4 + dx * .5, 20 + t, a, 8, m)
    dino_leg(g, (21 + dx, 29 + t), (25 - s + dx, 34), (20 - s + dx, 39), (22 - s + dx, 44), 7, RAPT, -.7)
    g.part(g.poly([(10 + dx, 27 + t), (15 + dx, 21 + t), (25 + dx, 19 + t), (31 + dx, 22 + t), (28 + dx, 30 + t), (18 + dx, 33 + t)], smooth=True), RAPT, "round", bias=.1); g.part(g.poly([(31 + dx, 23 + t), (27 + dx, 31 + t), (18 + dx, 33 + t), (25 + dx, 28 + t)]), UNDER, "bevel", bevel=1.2, bias=-.1)
    for k in range(4):
        x = 12 + k * 4.4 + dx; y = 22.6 - k * .9 + t; g.part(g.poly([(x - 1.2, y), (x + 1.4, y - .6), (x + .8, y + 6)]), DARK, "flat", bias=1.4, line=False, shadow=False)
    dino_leg(g, (17 + dx, 28 + t), (22 + s + dx, 35), (16 + s + dx, 39), (18 + s + dx, 44), 9, RAPT, .3); spike(g, 20 + s + dx, 41, 40, 5, 2.4, BONE, .5, 2)
    hx, hy = 35 + dx * 1.6, 12 + t + 4 * wide; o = 4 * wide
    g.part(g.limb([(27 + dx, 24 + t), (30 + dx, 17 + t), (hx - 2, hy)], [9, 6.6, 6]), RAPT, "round", bias=.2)
    for a, m in ((-96, TEAL), (-74, BLUE), (-52, RED), (-32, BLUE)):
        plume(g, hx - 4, hy - 2, a, 10, m)
    g.part(g.poly([(hx - 1, hy + 2), (hx + 9, hy + 2 + o), (hx + 8, hy + 5 + o), (hx - 3, hy + 5)]), RAPT, "bevel", bevel=1, bias=-.2)
    if wide:
        g.part(g.poly([(hx + 1, hy + 1), (hx + 10, hy + 1), (hx + 8, hy + 3 + o)]), CRIMSON, "flat", bias=-1)
    g.part(g.poly([(hx - 5, hy - 1), (hx - 2, hy - 5), (hx + 3, hy - 4), (hx + 11, hy - .6), (hx + 10.4, hy + 2), (hx + 1, hy + 3), (hx - 5, hy + 3)]), RAPT, "round", bias=.6)
    for a in (4, 6.4, 8.8):
        g.part(g.poly([(hx + a - .9, hy + 1.6), (hx + a + .9, hy + 1.6), (hx + a, hy + 4)]), WHITE, "flat", bias=.4)
    lit(g, hx + 1, hy - 2.4, "#ffe84c", 3, 2); g.px(hx + 2, hy - 1.4, INK)
    for d, b in ((1, -.3), (0, .4)):     # feathered arms
        x, y = 28 + dx + d * 2, 25 + t
        if wide:
            e = (43 + d * 3, 24 + d * 6)
        else:
            e = (x + 8, y + 5)
        g.part(g.limb([(x, y), ((x + e[0]) / 2, (y + e[1]) / 2 + 2), e], [4.6, 3.6, 2.6]), RAPT, "round", bias=b)
        for k in range(3):
            plume(g, x + (e[0] - x) * (.3 + k * .3), y + (e[1] - y) * (.3 + k * .3) + 1.4, 196 - k * 14, 7, BLUE if k % 2 else TEAL)
        for a in (70, 100, 130):
            spike(g, *e, a, 4.4, 1.6, BONE, .4)
    if wide:
        for k in range(3):
            x = 60 + k * 8; g.part(g.poly([(x, 9), (x + 9, 16), (x + 11, 25), (x + 7, 34), (x - 2, 41), (x + 4, 32), (x + 6, 25), (x + 4, 16)], smooth=True), WHITE, "bevel", bevel=1.3, bias=.1 + .2 * k)
    return g.image()


ARMOUR = ramp("#14140a", "#383a1a", "#626832", "#929a54", "#c8cc8c", "#f8f8dc")


def club_tail(p):
    """A hill with a grudge, and what it swings."""
    wide = p == 3
    g, s, t = fig(wide), (0, 1.6, -1.6, 0)[p], (0, .8, 0, 0)[p]
    g.shadow_on_floor(24, 45.6, 19, 2, 120)

    def club(x, y, k):
        for a in range(0, 360, 45):
            spike(g, *along(x, y, a + 20)(4.6 * k, 0), a + 20, 4 * k, 3 * k, BONE, 0)
        g.part(g.ell(x, y, 6 * k, 5.6 * k), STONE, "round", bias=.4); g.crease([(x - 3 * k, y - 2 * k), (x, y + 1 * k), (x + 3 * k, y - 1 * k)], -1)
    if not wide:
        g.part(g.limb([(35, 31 + t), (42, 28 + t), (43, 20 + t + s * .5)], [8, 5, 4]), ARMOUR, "round", bias=-.1)
    for x, d in ((14, -1), (32, 1)):
        g.part(g.limb([(x, 36 + t), (x + s * d, 44)], [6.4, 5]), MOSS, "round", bias=-.7)
    g.part(g.poly([(6, 34 + t), (10, 24 + t), (20, 18 + t), (30, 20 + t), (38, 28 + t), (38, 36 + t), (28, 41 + t), (12, 41 + t)], smooth=True), MOSS, "round", bias=-.2)
    for row, (y0, n, b) in enumerate(((36, 6, 0), (30, 6, .2), (24, 4, .4))):     # plate over plate
        for k in range(n):
            u = (k + .5) / n; x = 22.6 + (u - .5) * (32 - row * 6.4); y = y0 - math.sin(u * 3.14) * 4 + t
            g.part(g.ell(x, y, 3.9, 3.1), ARMOUR, "round", bias=b); spike(g, x, y - 1, (u - .5) * 90, 4.6 + row, 2.6, BONE, .1)
    for x, d in ((11, 1), (30, -1)):
        g.part(g.limb([(x, 37 + t), (x + s * d, 43)], [8, 6]), MOSS, "round", bias=.2); g.part(g.ell(x + s * d, 44.6, 4, 1.5), BONE, "round", bias=-.2)
    hx, hy = 7, 35 + t     # the head, low, looking back over its shoulder
    g.part(g.poly([(hx + 5, hy - 5), (hx - 1, hy - 5), (hx - 6, hy), (hx - 5.6, hy + 4), (hx + 1, hy + 6), (hx + 6, hy + 4)], smooth=True), ARMOUR, "round", bias=.5); spike(g, hx + 3, hy - 4, -20, 5, 3, BONE, .2); spike(g, hx + 5, hy + 2, 60, 4, 2.6, BONE, .1); lit(g, hx - 3, hy - 1, "#ffc84c", 2, 2, None); g.px(hx - 3, hy - 1, INK); g.stroke([(hx - 5, hy + 2.6), (hx - 1, hy + 3.4)], INK, smooth=False)
    if wide:
        g.part(g.limb([(35, 31), (46, 33), (58, 26), (68, 25)], [9, 7, 6, 5]), ARMOUR, "round", bias=.2)
        for x, y in ((44, 29), (51, 26.6), (58, 22)):
            spike(g, x, y, 4, 5, 3, BONE, .2)
        g.part(g.ring(60, 25, 27, 2.6, a0=20, a1=76), WHITE, "round", bias=.4); g.part(g.ring(60, 25, 22, 2, a0=26, a1=70), WHITE, "round", bias=.2); club(76, 24, 1.7)
    else:
        club(43, 16 + t + s * .5, .86)
    return g.image()


PTERO = ramp("#04181c", "#0e4048", "#207480", "#48a8ac", "#98dcd0", "#f0fff4")


PTBONE = ramp("#06242c", "#14606c", "#3498a0", "#78d0cc", "#ccfcec", "#ffffff")


def pterosaur(p):
    """More beak than bird."""
    wide = p == 3
    g, t = fig(wide), (0, -2, 2, 0)[p]; up = (9, 14, -4, 12)[p]; cx, cy = (21, 25 + t) if not wide else (24, 24)
    batwing(g, cx + 3, cy, 1, 20, up, PTERO, PTBONE, 3, 15, -.5)
    g.part(g.limb([(cx - 4, cy + 4), (cx - 9, cy + 11), (cx - 12, cy + 13)], [4, 2.4, .8]), PTERO, "round", bias=-.1)
    for d in (0, 1):
        g.part(g.limb([(cx - 2 + d * 3, cy + 6), (cx - 3 + d * 3, cy + 11)], [2.6, 1.6]), GOURD, "round", bias=-.2 + .3 * d); spike(g, cx - 3 + d * 3, cy + 11, 150, 3.4, 1.6, BONE, .3); spike(g, cx - 3 + d * 3, cy + 11, 200, 3.4, 1.6, BONE, .3)
    g.part(g.poly([(cx - 7, cy + 4), (cx - 4, cy - 4), (cx + 4, cy - 5), (cx + 7, cy + 1), (cx + 2, cy + 8), (cx - 4, cy + 8)], smooth=True), PTERO, "round", bias=.3); g.part(g.poly([(cx + 5, cy - 1), (cx + 6, cy + 3), (cx + 1, cy + 8), (cx - 3, cy + 7), (cx + 1, cy + 3)]), UNDER, "bevel", bevel=1.1, bias=.1)
    batwing(g, cx - 1, cy - 1, -1, 20, up, PTERO, PTBONE, 3, 16, .3)
    hx, hy = cx + 8 + 4 * wide, cy - 13 + 7 * wide
    g.part(g.limb([(cx + 3, cy - 3), (cx + 7, cy - 7), (hx, hy)], [6, 4.6, 4.4]), PTERO, "round", bias=.3)
    g.part(g.poly([(hx - 1, hy - 3), (hx - 6, hy - 9), (hx - 13, hy - 12), (hx - 9, hy - 6), (hx - 3, hy + 1)]), GOURD, "bevel", bevel=1.4, bias=.1)
    o = 4 * wide; ln = 18 if not wide else 26
    g.part(g.poly([(hx, hy + 1.6), (hx + ln * .92, hy + 3.4 + o), (hx + 4, hy + 5 + o * .4)]), YELLOW, "bevel", bevel=1, bias=-.4)
    if wide:
        g.part(g.poly([(hx + 2, hy + 1), (hx + ln * .8, hy + 1.6), (hx + 6, hy + 4)]), CRIMSON, "flat", bias=-1)
    g.part(g.poly([(hx - 3, hy - 3), (hx + 2, hy - 3.6), (hx + ln * .5, hy - .8), (hx + ln, hy + 1.4), (hx + 3, hy + 3), (hx - 3, hy + 3)]), YELLOW, "bevel", bevel=1.4, bias=.2); g.part(g.ell(hx, hy - .4, 3.8, 3.4), PTERO, "round", bias=.6); lit(g, hx, hy - 1.6, "#ff5c28", 2, 2)
    if wide:
        for y0, x0 in ((12, 74), (20, 86), (29, 76)):     # what it throws off
            P = along(x0, y0, 90 + (y0 - 20) * 1.4); g.part(g.poly([P(-9, 0), P(-4, -3), P(3, -2.6), P(8, 0), P(3, 2.6), P(-4, 3)], smooth=True), PTERO, "bevel", bevel=1.2, bias=.5); g.stroke([P(-9, 0), P(6, 0)], "#f0fff4", smooth=False)
    return g.image()


SPRITES = {
    "Plague Doctor": plague_doctor, "Plague Cure": plague_cure, "Spilt Cure": spilt_cure, "R2 Hollow Bellringer": bellringer,
    "R2 Plague Abbess": abbess, "R2 Plague Rat": plague_rat, "R2 Bell Penitent": penitent, "R2 Leech Bearer": leech_bearer,
    "Possessed Pumpkin": possessed_pumpkin, "Possessed Pumpkinling": pumpkinling, "R2 Headless Rider": headless_rider,
    "R2 Hollow Witch": hollow_witch, "R2 Sickle Scarecrow": scarecrow, "R2 Hollow Bat": hollow_bat, "R2 Harvest Ghost": harvest_ghost,
    "Ancient Kaiju": kaiju, "R2 Tyrant King": tyrant, "R2 Horned Elder": horned_elder, "R2 Raptor": raptor,
    "R2 Club Tail": club_tail, "R2 Pterosaur": pterosaur,
}
