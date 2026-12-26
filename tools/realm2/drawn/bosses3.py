"""The bosses of five more lands at 80x80, two a land: the Hive, the Thieves' Bazaar, the Starfall
Crater, the Blightwood and the Frozen Barrow."""
import math

from ice_tomb.dead import wolf

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .events import GLOW, NEBULA, RIME
from .lands2 import SOULFIRE, skull
from .lands3 import AMBER, BEE, CAP, COSMOS, HONEY, HORNET, ROT, SPORE, STARLIGHT, cap

ROYAL = ramp("#2c1804", "#7c4c0c", "#c88c1c", "#f8cc48", "#fff0a0", "#ffffff")


# ---- the Hive

def wings4(g, x, y, p, k=1.0):
    beat = (0, 16, -14, 8)[p]
    for d in (1, -1):
        for a, ln in ((62, 19), (100, 15)):
            wing(g, x + d * 3, y, d * (a - beat * (1 if a < 90 else -.5)), ln * k, 10 * k, WHITE if a < 90 else GHOST)


def belly(g, pts, ws, light, dark, n=4):
    """A striped abdomen along its points."""
    g.part(g.limb(pts, ws), light, "round", bias=.1)
    m = len(pts) - 1
    for i in range(n):
        u = (i + .8) / (n + .4) * m; k = min(m - 1, int(u)); u -= k
        a, c = pts[k], pts[k + 1]; w = ws[k] + (ws[k + 1] - ws[k]) * u
        S = along(a[0] + (c[0] - a[0]) * u, a[1] + (c[1] - a[1]) * u, math.degrees(math.atan2(c[0] - a[0], -(c[1] - a[1]))))
        g.part(g.poly([S(-1.2, -w * .5), S(1, -w * .5), S(1.8, 0), S(1, w * .5), S(-1.2, w * .5), S(-.4, 0)]), dark, "bevel", bevel=1.2, bias=.5, line=False, shadow=False)


def bee_head(g, x, y, light, dark, eye, k=1.0):
    for d in (-1, 1):
        g.part(g.limb([(x + d * 2 * k, y - 4 * k), (x + d * 4 * k, y - 10 * k), (x + d * 8.4 * k, y - 11.4 * k)], [1.8, 1.4, 1]), dark, "round", bias=.6); g.part(g.ell(x + d * 8.8 * k, y - 11.4 * k, 1.5), light, "round", bias=.4)
    g.part(g.ell(x, y, 6.6 * k, 6.2 * k), light, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.ell(x + d * 4 * k + .6, y - .4 * k, 2.6 * k, 3.7 * k, d * -12), eye, "round", bias=.2); g.dots([(x + d * 4 * k - .6, y - 2.4 * k), (x + d * 4 * k + .4, y - 2.4 * k)], "#ffffff")


def guard_bee(p):
    """A bee of the royal guard: gilt helm and breastplate, a glaive as long as he is."""
    wide = p == 3
    g, t = big(wide), (0, -1.4, 1.2, 0)[p]
    cx, l = 23, 2 * wide
    wings4(g, cx, 19 + t, p, 1.04)
    g.part(g.poly([(cx - 2, 42.6 + t), (cx + .6, 47.4), (cx + 2.4, 42.6 + t)]), STEEL, "bevel", bevel=1, bias=.6)
    belly(g, [(cx, 28 + t), (cx - .6, 35 + t), (cx, 43 + t)], [11, 14.4, 5], HONEY, BEE, 4)
    for d in (-1, 1):     # legs, booted
        g.part(g.limb([(cx + d * 5, 29 + t), (cx + d * 10, 33 + t), (cx + d * 9, 40 + t)], [3.6, 3, 2.2]), BEE, "round", bias=.4); g.part(g.limb([(cx + d * 9.8, 35.4 + t), (cx + d * 9, 41 + t)], [3.8, 3], smooth=False), ROYAL, "round", bias=.1)
    g.part(g.poly([(cx - 8 + l, 17 + t), (cx + 8 + l, 17 + t), (cx + 8.6 + l, 24 + t), (cx + 5, 31 + t), (cx - 5, 31 + t), (cx - 8.6 + l, 24 + t)]), ROYAL, "bevel", bevel=3, bias=.1)
    g.crease([(cx + l, 18 + t), (cx, 30 + t)], 1, smooth=False)
    for y in (25, 28):
        g.crease([(cx - 6, y + t), (cx, y + 1.6 + t), (cx + 6, y + t)], -1, smooth=False)
    g.part(g.poly([(cx + l, 19 + t), (cx + 2.8 + l, 22 + t), (cx + l, 26 + t), (cx - 2.8 + l, 22 + t)]), RED, "bevel", bevel=1, bias=.4)
    for a in range(-70, 71, 20):     # the ruff
        P = along(cx + l, 13 + t, 180 + a); g.part(g.poly([P(2, -2.6), P(7.6, 0), P(2, 2.6)]), CLOTH, "bevel", bevel=1, bias=.3)
    x, y = cx + l * 1.6, 11 + t
    bee_head(g, x, y + 1, HONEY, BEE, DARK, .94)
    g.part(g.poly([(x - 7, y - .6), (x - 6, y - 5), (x - 2, y - 8), (x + 3, y - 8), (x + 7, y - 5), (x + 7.6, y - .6), (x + 2, y - 2.6), (x + .4, y + 3), (x - 1.4, y - 2.6)]), ROYAL, "bevel", bevel=1.6, bias=.3)
    g.part(g.limb([(x + .4, y - 7), (x - 3, y - 11), (x - 9, y - 9.4), (x - 11, y - 3)], [2, 4.4, 4, .8]), RED, "round", bias=.2)
    if wide:
        P = along(43, 23, 90); g.part(g.limb([P(-24, 0), P(26, 0)], 2.2, smooth=False), WOOD, "round", bias=.2); u, k = 26, 1.5
    else:
        P = along(cx + 14.4, 24 + t, 4); g.part(g.limb([P(-21, 0), P(9, 0)], 2.2, smooth=False), WOOD, "round", bias=.2); u, k = 9, 1
    g.part(g.poly([P(u, -1.6), P(u + 3 * k, -3.6 * k), P(u + 10 * k, -4 * k), P(u + 15.4 * k, -.6 * k), P(u + 9 * k, .4 * k), P(u + 4 * k, 2.4 * k), P(u, 1.6)]), STEEL, "bevel", bevel=1.5, bias=.4)
    g.part(g.poly([P(u + 2.6 * k, 1.4 * k), P(u + 5 * k, 5 * k), P(u, 3.4 * k), P(u, 1.2)]), STEEL, "bevel", bevel=.9, bias=.2); g.part(g.limb([P(u - 2.4, 0), P(u + 1, 0)], 3.8, smooth=False), ROYAL, "round", bias=.2)
    g.part(g.limb([P(u - 3, 1), P(u - 7, 3 + k), P(u - 10, 1.6)], [1.6, 2, .7]), RED, "round", bias=.3)
    for d in (-1, 1):
        h = P(1, 0) if d > 0 else (P(-9, 0) if wide else (cx - 9.4, 28 + t))
        g.part(g.limb([(cx + d * 7 + l, 20 + t), ((cx + d * 11 + h[0]) / 2, 24 + t), h], [4.4, 3.6, 3]), BEE, "round", bias=.5 - .3 * (d < 0)); g.part(g.ell(*h, 2), BEE, "round", bias=.8)
        g.part(g.ell(cx + d * 8 + l, 18.4 + t, 4.4, 3.6), ROYAL, "round", bias=.4 - .4 * (d < 0))
    return g.image()


def hornet_queen(p):
    """The hornets' queen: a waist like thread, a striped belly coiled under her to the sting, a crown of
    her own comb."""
    wide = p == 3
    g, t = big(wide), (0, -1.4, 1.2, 0)[p]
    cx = 25
    wings4(g, cx, 18 + t, p, 1.1)
    if wide:
        pts, ws = [(cx - 1, 27), (cx - 9, 33), (cx - 3, 41), (cx + 12, 39), (cx + 26, 33)], [6, 13, 14, 10, 5]
    else:
        pts, ws = [(cx - 1, 27 + t), (cx - 10, 30 + t), (cx - 13, 38 + t), (cx - 3, 43 + t * .4), (cx + 5, 40 + t * .4)], [5, 12, 13, 9.4, 4.4]
    e = pts[-1]
    if wide:
        g.part(g.poly([(e[0], e[1] - 2.4), (90, 25), (e[0] + 2, e[1] + 2.2)]), STEEL, "bevel", bevel=1.4, bias=.5); g.stroke([(e[0] + 4, e[1] - 1), (82, 27)], "#ffffff", smooth=False)
        for q in ((78, 35, 2.6), (86, 32, 1.8), (71, 37, 1.6)):
            g.part(g.ell(*q), LEAF, "round", bias=1)
    else:
        P = along(*e, 58); g.part(g.poly([P(0, -1.8), P(10, 0), P(0, 1.8)]), STEEL, "bevel", bevel=1, bias=.6)
    belly(g, pts, ws, HORNET, BEE, 6)
    for d in (-1, 1):
        for k, (a, c) in enumerate(((10, 36), (6, 39))):
            if d < 0 and wide:
                continue
            g.part(g.limb([(cx + d * 3, 27 + t), (cx + d * (a + 1), 30 + t), (cx + d * a + 1, c + t)], [2.8, 2.4, .9]), BEE, "round", bias=.4 - .3 * (d < 0))
    g.part(g.poly([(cx - 6, 16 + t), (cx + 6, 16 + t), (cx + 6.6, 21 + t), (cx + 2, 28 + t), (cx - 2.6, 28 + t), (cx - 6.6, 21 + t)], smooth=True), BEE, "round", bias=.5)
    g.part(g.poly([(cx - 3, 18 + t), (cx + 3.4, 18 + t), (cx + .4, 25 + t)]), HORNET, "bevel", bevel=1.2, bias=.3); g.part(g.ell(cx + .2, 19.6 + t, 1.7), RED, "round", bias=.6)
    for a in range(-90, 91, 20):     # a collar like a mane
        P = along(cx, 14 + t, 180 + a); g.part(g.poly([P(2, -3), P(9.4, 0), P(2, 3)]), AMBER, "bevel", bevel=1.1, bias=.4)
    x, y = cx + .6 + wide, 10.6 + t
    bee_head(g, x, y, HORNET, BEE, RED, 1)
    o = 1.4 * wide
    for d in (-1, 1):
        g.part(g.limb([(x + d * 2, y + 4.6), (x + d * (4 + o), y + 7.4), (x + d * .8, y + 9.6)], [2.4, 2, .7]), BONE, "round", bias=.2)
    g.part(g.poly([(x - 7, y - 3.4), (x - 7.6, y - 9), (x - 4, y - 6.4), (x - 3, y - 11), (x + .4, y - 7), (x + 3.6, y - 11), (x + 4.6, y - 6.4), (x + 8, y - 9), (x + 7.4, y - 3.4), (x + .4, y - 5)]), ROYAL, "bevel", bevel=1.2, bias=.3)
    g.part(g.ell(x + .4, y - 6, 1.6), RED, "round", bias=.6)
    for d in (-1, 1):
        h = (cx + d * 13, 25 + t) if not (wide and d > 0) else (cx + 16, 15)
        g.part(g.limb([(cx + d * 5, 18.6 + t), (cx + d * 11, 20.4 + t), h], [3.6, 3, 2.2]), BEE, "round", bias=.6 - .4 * (d < 0)); spike(g, *h, 130 * d if not (wide and d > 0) else 80, 5.4, 2, BONE, .2)
    return g.image()


# ---- the Thieves' Bazaar

SILK = ramp("#021c1c", "#0a4844", "#148078", "#30bca8", "#84ecd0", "#e8fff4")


def bandit_king(p):
    """The king of the bazaar's thieves: a turban with somebody else's ruby, a sash of keys, a scimitar
    for each hand."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23.4, 1.24, 5)
    l, s = b.lean, b.s
    b.cape(CRIMSON, 16, 45, -.3)
    for d in (1, -1):     # trousers full of wind
        x = b.cx + d * 6 + (s if d < 0 else -s * .8)
        g.part(g.poly([(b.cx + d * .6, 30.6), (b.cx + d * 7.4, 30.6), (x + d * 5.6, 36), (x + d * 3.4, 41.6), (x - d * 3, 41.6), (x - d * 4.4, 36)], smooth=True), SILK, "round", bias=.2 - .4 * (d > 0)); g.crease([(x - 1, 33), (x - 1.6, 40)], -1); g.crease([(x + 2, 34), (x + 1, 40)], -1)
        g.part(g.poly([(x - 2.8, 41), (x + 2.6, 41), (x + 4, 43), (x + 7, 41.4), (x + 6, 45.6), (x - 3, 45.6)]), GOLD, "bevel", bevel=1.2, bias=.1)
    b.torso(TAN, 8, 6.4, .1, 5, "round")
    g.crease([(b.cx - 7 + l, b.sy + 5), (b.cx - 3 + l, b.sy + 6.4), (b.cx + l, b.sy + 4), (b.cx + 3.4 + l, b.sy + 6.4), (b.cx + 7.4 + l, b.sy + 5)], -1, smooth=False)
    for d in (-1, 1):     # a waistcoat of gold thread
        g.part(g.poly([(b.cx + d * 5 + l, b.sy - 3.4), (b.cx + d * 10 + l, b.sy - 3), (b.cx + d * 10, b.sy + 6), (b.cx + d * 7.6, 31), (b.cx + d * 4, 31)]), RED, "bevel", bevel=1.4, bias=.1 - .4 * (d > 0)); g.stroke([(b.cx + d * 5 + l, b.sy - 2), (b.cx + d * 4.4, 30)], "#f0bc44", smooth=False)
    g.part(g.limb([(b.cx - 9, 31), (b.cx, 33), (b.cx + 9, 31)], 4), VIOLET, "round", bias=.2); g.part(g.poly([(b.cx - 6, 33), (b.cx - 2.6, 33.6), (b.cx - 4 + s * .4, 42), (b.cx - 8 + s * .4, 40)]), VIOLET, "bevel", bevel=1.2, bias=-.1)
    for k in range(3):     # other people's keys
        x = b.cx + 2 + k * 2.8; g.part(g.ring(x, 35.4, 1.5, .9), GOLD, "round", bias=.3); g.part(g.limb([(x, 36.6), (x + s * .2, 40 - k * .6)], 1.1, smooth=False), GOLD, "round", bias=.3)
    for q in ((-4, 2), (0, 3.6), (4, 2)):
        g.part(g.ell(b.cx + q[0] + l, b.sy + q[1] - 1.4, 1.5), GOLD, "round", bias=.4)
    x, y = b.hx, b.hy
    b.head(TAN, 6, 6.8, .4)
    g.part(g.poly([(x - 6, y + 1.4), (x - 2, y + 2.6), (x + .6, y + 1.8), (x + 3.6, y + 2.6), (x + 6.6, y + 1), (x + 5, y + 7.6), (x + 1, y + 11), (x - 4, y + 7.6)]), DARK, "bevel", bevel=1.6, bias=1); g.stroke([(x - 1, y + 5), (x + 2.6, y + 4.8)], "#ffffff", smooth=False); g.px(x + 1.4, y + 5, "#f0bc44")
    g.stroke([(x - 4.4, y - 3), (x - 1, y - 2)], "#0a0810", smooth=False); g.stroke([(x + 6, y - 3.4), (x + 2.6, y - 2)], "#0a0810", smooth=False)
    lit(g, x - 3, y - .6, "#ffe84c", 2, 2); lit(g, x + 3.2, y - .6, "#ffe84c", 2, 2)
    for r, (dy, rx, ry) in enumerate(((-4.6, 8.6, 3.4), (-7.4, 8, 3.6), (-10, 5.6, 3))):     # the turban
        g.part(g.ell(x + .4, y + dy, rx, ry, -6 + r * 6), CLOTH, "round", bias=.1 + r * .1)
    g.crease([(x - 6, y - 8), (x, y - 5), (x + 7, y - 7)], -1); g.part(g.limb([(x + 1, y - 9), (x + 1.4, y - 14), (x - 2, y - 15.6)], [2, 3.4, .8]), SILK, "round", bias=.5)
    g.part(g.ell(x + 1.4, y - 6.6, 3, 3.2), GOLD, "round", bias=.2); g.part(g.ell(x + 1.4, y - 6.6, 1.9, 2.1), RED, "round", bias=.5); g.px(x + .8, y - 7.4, "#ffffff")
    for d in (-1, 1):
        g.part(g.ring(x + d * 6.8, y + 3, 1.5, .9), GOLD, "round", bias=.4)
    if wide:
        for h, deg, ln, w, c in (((b.cx + 17, b.sy - 3), 80, 44, 6.4, 5), ((b.cx + 15, b.sy + 7), 98, 38, 6, 5)):
            blade(g, *h, deg, ln, w, STEEL, GOLD, curve=c, guard=3.4)
        b.arm(-1, TAN, (b.cx + 15, b.sy + 7), TAN, 5.2, bias=.4, elbow=(b.cx, b.sy + 9)); b.arm(1, TAN, (b.cx + 17, b.sy - 3), TAN, 5.2)
        g.part(g.ell(b.cx + 12, b.sy - 2, 2, 3.4), GOLD, "round", bias=.1)
    else:
        for d in (-1, 1):
            h = b.at(d, d * 5, 9); blade(g, *h, d * 16, 21, 5, STEEL, GOLD, curve=d * 3.4, guard=3); b.arm(d, TAN, h, TAN, 5.2); g.part(g.ell(h[0] - d * .8, h[1] - 3.2, 3, 1.6), GOLD, "round", bias=.2)
    return g.image()


def effigy(p):
    """A golden idol nobody could steal, because it walks: four arms, a face on each cheek, an emerald in
    its brow and a flame in every palm."""
    g, s, t, hit = big(), (0, 1.6, -1.6, 0)[p], (0, .8, 0, 0)[p], p == 3
    g.shadow_on_floor(24, 45.4, 16, 2, 120)
    for k in range(12):     # a nimbus
        P = along(24, 13 + t, k * 30 + p * 6); g.part(g.poly([P(9, -2), P(15 + hit, 0), P(9, 2)]), BRONZE, "bevel", bevel=1, bias=.2)
    g.part(g.ring(24, 13 + t, 11.4, 2), GOLD, "round", bias=-.2)
    for d in (1, -1):
        x = 24 + d * 5.6 + (s if d < 0 else -s)
        g.part(g.limb([(24 + d * 4.6, 32), (x, 41)], [7.6, 6], smooth=False), GOLD, "round", bias=.1 - .5 * (d > 0)); g.part(g.poly([(x - 4, 41), (x + 4, 41), (x + 5.4, 45.6), (x - 5.4, 45.6)]), GOLD, "bevel", bevel=1.6, bias=.2 - .5 * (d > 0)); g.part(g.limb([(x - 3.4, 38.6), (x + 3.4, 38.6)], 1.6, smooth=False), RED, "round", bias=.2)
    # arms: two up, two down
    fl = []
    for d in (1, -1):
        for up in (True, False):
            if up:
                e, h = (24 + d * 15.4, 19 + t), (24 + d * 18.4, 8.6 + t - 1.4 * hit)
            else:
                e, h = (24 + d * 15, 27 + t), (24 + d * 19, 33 + t - 5 * hit)
            g.part(g.limb([(24 + d * 7, 19 + t + 3 * (not up)), e, h], [6, 5, 4.4]), GOLD, "round", bias=.2 - .5 * (d > 0) - .2 * (not up))
            m = ((e[0] + h[0]) / 2, (e[1] + h[1]) / 2); g.part(g.ell(*m, 3, 1.9, d * (70 if up else -40) + 90), RED, "round", bias=.2)
            fl.append((h, d, up))
    g.part(g.poly([(14, 17 + t), (34, 17 + t), (35, 23 + t), (31, 34 + t), (17, 34 + t), (13, 23 + t)]), GOLD, "bevel", bevel=4, bias=0)
    g.part(g.poly([(15, 32 + t), (33, 32 + t), (36 - s * .4, 39), (29, 38), (24, 42), (19, 38), (12 - s * .4, 39)]), BRONZE, "bevel", bevel=1.6, bias=.1)
    for x in (17, 21, 27, 31):
        g.crease([(x, 33 + t), (x + (x - 24) * .3, 38)], -1, smooth=False)
    g.part(g.limb([(15, 32 + t), (24, 33.6 + t), (33, 32 + t)], 2.4), GOLD, "round", bias=.6)
    g.part(g.poly([(14, 17 + t), (34, 17 + t), (31, 22 + t), (24, 26 + t), (17, 22 + t)]), LAPISG, "bevel", bevel=1.4, bias=.1)
    for q in (-6, -3, 0, 3, 6):
        g.part(g.ell(24 + q, 21.6 + t + (6 - abs(q)) * .4, 1.3), GOLD, "round", bias=.6)
    g.part(g.ell(24, 28.4 + t, 3), RED, "round", bias=.4); g.px(23, 27.4 + t, "#ffffff")
    x, y = 24, 11 + t
    for d in (-1, 1):     # the faces on its cheeks
        g.part(g.ell(x + d * 6.6, y + .4, 4, 6), GOLD, "round", bias=.1 - .5 * (d > 0)); g.stroke([(x + d * 7.6, y - .6), (x + d * 9.4, y - 1)], "#2a1406", smooth=False); g.stroke([(x + d * 8, y + 3), (x + d * 9, y + 2.6)], "#2a1406", smooth=False)
    g.part(g.poly([(x - 6, y - 5), (x + 6, y - 5), (x + 6, y + 3), (x + 2.6, y + 7.6), (x - 2.6, y + 7.6), (x - 6, y + 3)], smooth=False), GOLD, "round", bias=.8, gain=1.1)
    g.part(g.poly([(x - 7.6, y - 3.4), (x - 5.4, y - 8), (x - 2.6, y - 7), (x, y - 11.6), (x + 2.6, y - 7), (x + 5.4, y - 8), (x + 7.6, y - 3.4)]), GOLD, "bevel", bevel=1.4, bias=.2)
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1, y - .4), (x + d * 5, y - 1.6), (x + d * 4.4, y + 1), (x + d * 1.6, y + 1.4)]), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, x + d * 3 - 1, y - .8, "#ff5c28" if hit else "#5cffb0", 2, 2)
    g.part(g.poly([(x - 1, y + .6), (x + 1, y + .6), (x + 1.6, y + 3), (x - 1.6, y + 3)]), GOLD, "bevel", bevel=.8, bias=.8)
    if hit:
        mouth(g, x, y + 5.2, 6, 3, 4)
    else:
        g.stroke([(x - 2, y + 5), (x, y + 5.6), (x + 2, y + 5)], "#744610", smooth=False)
    g.halo(x, y - 5.4, 5, "#5cffb0", 140); g.part(g.ell(x, y - 5.4, 2.1, 2.5), LEAF, "round", bias=.8); g.px(x - .6, y - 6.4, "#ffffff")
    for h, d, up in fl:
        g.halo(h[0], h[1] - 4, 8, "#ffb43c", 130); flame(g, h[0], h[1] - 1, 8.4 + 4 * hit, 6 + 1.4 * hit, p + d + up, FIRE, 3, .2)
        g.part(g.poly([(h[0] - 3.4, h[1] - 1.6), (h[0] + 3.4, h[1] - 1.6), (h[0] + 2, h[1] + 2), (h[0] - 2, h[1] + 2)]), GOLD, "bevel", bevel=1, bias=.4)
    return g.image()


LAPISG = ramp("#040c20", "#0c2c58", "#185c94", "#3094c8", "#88d8f0", "#ffffff")


# ---- the Starfall Crater

PRISM = ramp("#241c58", "#5c50b0", "#a098ec", "#dcd8ff", "#ffffff", "#ffffff")


def star_prism(p):
    """A prism that fell with the star: white light goes in, and what comes out has edges."""
    wide = p == 3
    g, t = big(wide), (0, -1.2, 1.2, 0)[p]
    cx, cy = 24, 24 + t
    if wide:     # white in, colours out
        cols = (RED, ORANGE, YELLOW, LEAF, CYAN, BLUE, VIOLET)
        n = len(cols)
        for k, m in enumerate(cols):
            a0, a1 = (k - n / 2), (k + 1 - n / 2)
            g.part(g.poly([(30, cy + a0 * .8), (60, cy + a0 * 3), (88 - abs(k - 3) * 2.4, cy + a0 * 4.6), (93 - abs(k - 3) * 2.4, cy + (a0 + a1) * 2.4), (88 - abs(k - 3) * 2.4, cy + a1 * 4.6), (60, cy + a1 * 3), (30, cy + a1 * .8)]), m, "bevel", bevel=1.4, bias=.8, line=k in (0, n - 1), shadow=False)
        g.part(g.poly([(0, cy - 1.4), (14, cy - 1), (14, cy + 1), (0, cy + 1.4)]), WHITE, "flat", bias=1)
    mats = (RED, YELLOW, LEAF, CYAN, BLUE, VIOLET)
    orb = [(math.radians(k * 60 + p * 20), m) for k, m in enumerate(mats)]
    def shard(a, m):
        x, y = cx + math.cos(a) * 19, cy + math.sin(a) * 8.4
        P = along(x, y, math.cos(a) * 24); g.part(g.poly([P(6, 0), P(0, -2.6), P(-6, 0), P(0, 2.6)]), m, "bevel", bevel=1.3, bias=.4); g.stroke([P(3, -.4), P(-1, -1)], "#ffffff", smooth=False)
    for a, m in orb:
        if math.sin(a) < 0 and not (wide and math.cos(a) > 0):
            shard(a, m)
    for d, a in ((-1, -24), (1, 24)):
        crystal(g, cx + d * 5, cy + 8, 180 + a * -1, 13, 5.4, PRISM, -.5); crystal(g, cx + d * 5, cy - 6, a, 14, 6, PRISM, -.4 - .3 * (d > 0))
    # the great prism: four faces
    T, B = (cx + .6, cy - 22.6), (cx + .6, cy + 22.6)
    L, R, M = (cx - 10, cy - 3), (cx + 10.4, cy - 3), (cx - 1.4, cy + 2)
    g.part(g.poly([T, L, B, R]), PRISM, "flat", bias=0)
    g.part(g.poly([T, L, M]), PRISM, "flat", bias=1.4, line=False, shadow=False); g.part(g.poly([T, M, R]), PRISM, "flat", bias=-.2, line=False, shadow=False)
    g.part(g.poly([L, M, B]), PRISM, "flat", bias=-.4, line=False, shadow=False); g.part(g.poly([M, R, B]), PRISM, "flat", bias=-1.4, line=False, shadow=False)
    for q in ((T, M), (L, M), (M, R), (M, B)):
        g.stroke(q, "#ffffff", smooth=False)
    for q, c in ((((cx + 2, cy - 14), (cx + 6, cy - 5)), "#8cf4ff"), (((cx + 3.4, cy - 14), (cx + 7.6, cy - 5)), "#ff94dc"), (((cx + 2, cy + 4), (cx + 1.6, cy + 14)), "#fff08c"), (((cx + 4, cy + 3), (cx + 2.6, cy + 13)), "#98ffb0"), (((cx - 5, cy + 3), (cx - 1.6, cy + 12)), "#b88cff")):
        g.stroke(q, c, 200, smooth=False)
    r = 7 + 2 * wide
    g.halo(cx - .6, cy + .4, r + 5, "#fff4b0", 150); star(g, cx - .6, cy + .4, r, YELLOW, 45, .6); star(g, cx - .6, cy + .4, r + 2, WHITE, p * 10, .4, inner=.28); g.part(g.ell(cx - .6, cy + .4, 2.2), WHITE, "round", bias=1, line=False, shadow=False)
    for a, m in orb:
        if math.sin(a) >= 0 and not (wide and math.cos(a) > 0):
            shard(a, m)
    return g.image()


COMET = ramp("#081c54", "#1448a8", "#2888ec", "#64c4ff", "#bcf0ff", "#ffffff")


def comet_wraith(p):
    """A wraith with a comet for a heart: hooded in burning ice, its robe the tail it fell with."""
    wide = p == 3
    g, t = big(wide), (0, -1.2, 1, 0)[p]
    f = p * 1.7
    x, y = (25, 14 + t) if not wide else (28, 15)
    for k, (dx, dy, ln, w) in enumerate(((-3, -6, 17, 7), (-5, -1, 18, 8), (-4, 5, 15, 7), (0, -8, 13, 6))):     # what streams off it
        a = -64 - k * 6 if k < 3 else -34; P = along(x + dx, y + dy, a + math.sin(f + k) * 5)
        g.part(g.poly([P(-3, -w * .5), P(ln * .5, -w * .44), P(ln, 0), P(ln * .46, w * .3), P(-3, w * .5)]), COMET, "bevel", bevel=2, bias=-.3 + .3 * (k % 2))
    g.part(g.poly([(x - 8, y + 6), (x + 8, y + 6), (x + 10, 30 + t), (x + 6, 38 + t), (x + 3, 34 + t), (x - 1, 44 + t), (x - 5, 37 + t), (x - 10, 46), (x - 11, 37 + t), (x - 18, 42 + t), (x - 13, 29 + t)]), COMET, "bevel", bevel=3.4, bias=.1)
    for q in ([(-4, 9), (-6, 20), (-9, 28)], [(1, 10), (0, 20), (-2, 27)], [(6, 10), (6, 18), (5, 21)]):
        g.crease([(x + a, y + c) for a, c in q], -1); g.crease([(x + a + 1.4, y + c) for a, c in q], 1)
    g.halo(x, y + 13, 10, "#ffffff", 140)     # the heart
    for a in (200, 230, 262):
        P = along(x, y + 13, a); g.part(g.poly([P(1, -2.6), P(11, 0), P(1, 2.6)]), WHITE, "bevel", bevel=1, bias=-.2, line=False, shadow=False)
    g.part(g.ell(x, y + 13, 4.4), ORANGE, "round", bias=.9); g.part(g.ell(x + .6, y + 13.4, 2.4), YELLOW, "round", bias=1.2, line=False, shadow=False)
    if wide:
        hs = (((44, 17), 84), ((42, 26), 96))
    else:
        hs = (((x + 13, y + 11), 130), ((x - 11, y + 14), 200))
    for k, (h, a) in enumerate(hs):
        d = 1 if (k == 0 or wide) else -1
        g.part(g.limb([(x + d * 7, y + 7), ((x + d * 8 + h[0]) / 2 + d, y + 11), h], [7, 6.4, 7.6]), COMET, "round", bias=.3 - .4 * k)
        for q in (-26, 0, 26):
            spike(g, *h, a + q, 7.4, 2.4, WHITE, .1)
    if wide:
        for k, (yy, ln, r) in enumerate(((11, 80, 4), (22, 90, 5.4), (33, 78, 4))):     # three comets thrown
            g.part(g.poly([(56 - (k == 1) * 2, yy + (22 - yy) * .3), (ln - r, yy - r), (ln, yy), (ln - r, yy + r)]), COMET, "bevel", bevel=2, bias=.5); g.part(g.ell(ln - r * .4, yy, r), WHITE, "round", bias=.2); g.part(g.ell(ln - r * .2, yy, r * .5), ORANGE, "round", bias=1, line=False, shadow=False)
    # the hood
    g.part(g.poly([(x - 9, y + 8), (x - 9.4, y), (x - 13, y - 6), (x - 6, y - 7), (x - 7, y - 13), (x, y - 9), (x + 6, y - 7), (x + 9.4, y), (x + 9, y + 7), (x + 3, y + 10), (x - 4, y + 10)]), COMET, "bevel", bevel=3, bias=.5)
    g.part(g.poly([(x - 5, y + 4), (x - 4.6, y - 2), (x + 1, y - 5.4), (x + 7, y - 2), (x + 7, y + 4), (x + 1, y + 7.6)]), COSMOS, "flat", bias=-1.6)
    eyes(g, x - 2.4, y - .6, "#ffffff", 5, 3, 2, None)
    for q in ((-1, 3), (3, 4), (5, 2)):
        g.px(x + q[0], y + q[1], "#6c84dc")
    return g.image()


# ---- the Blightwood

GORE = ramp("#0c0408", "#2c1420", "#54283a", "#7e4454", "#b07880", "#e8c4c0")


def mycelial_horror(p):
    """What the wood grows from: a heap of rot with a mouth down its middle, caps all over its back,
    roots for hands."""
    wide = p == 3
    g, s, t = big(wide), (0, 1.4, -1.4, 0)[p], (0, .8, 0, 0)[p]
    g.shadow_on_floor(24, 45.4, 21, 2, 120)
    for x, y, w, h, m in ((11, 14, 8, 8, PINK), (37, 15, 8, 7.4, PINK), (24, 9, 11, 9, PINK), (4.6, 22, 4.4, 4, CAP), (43.4, 23, 4.4, 4, CAP)):
        g.part(g.limb([(24 + (x - 24) * .7, 24 + t), (x, y + t)], [5, 4], smooth=False), MUSH, "round", bias=-.2); cap(g, x, y + t, w, h, m, 4)
    for k in range(6):     # roots for feet
        x = 9 + k * 6; q = s * (1 if k % 2 else -1)
        g.part(g.limb([(16 + k * 3.2, 38), (x + q * .5, 41), (x - 2 + k * .8 + q, 45.6)], [7, 5, 1.2]), GORE, "round", bias=-.2 + .2 * (k % 2))
    g.part(g.poly([(6, 34 + t), (7, 22 + t), (14, 14 + t), (24, 12 + t), (34, 14 + t), (41, 22 + t), (42, 34 + t), (36, 42), (12, 42)], smooth=True), GORE, "round", bias=.1, gain=1.1)
    for q in ([(12, 19), (9, 28), (13, 37)], [(36, 19), (39, 28), (35, 37)], [(16, 16), (14, 24)], [(32, 16), (34, 24)]):
        g.crease([(x, y + t) for x, y in q], -1); g.crease([(x + 1, y + t) for x, y in q], 1)
    # the mouth, down the middle
    o = 7 + 3 * wide
    g.part(g.poly([(24, 20 + t), (24 + o * .8, 26 + t), (24 + o, 33 + t), (24 + o * .5, 40 + t), (24, 42 + t * .5), (24 - o * .5, 40 + t), (24 - o, 33 + t), (24 - o * .8, 26 + t)], smooth=True), CRIMSON, "flat", bias=-1.3)
    g.part(g.limb([(24, 40), (24.6, 35 + t), (23.4, 30 + t)], [5, 4.4, 2]), PINK, "round", bias=-.1)
    for k in range(5):
        y = 24 + k * 3.7 + t; w = o * math.sin((k + 1) / 6 * 3.14) ** .6
        for d in (-1, 1):
            g.part(g.poly([(24 + d * (w + 1), y - 1.6), (24 + d * (w + 1), y + 1.8), (24 + d * w * .34, y + .6)]), BONE, "bevel", bevel=.9, bias=.5 - .3 * (d > 0))
    for x, y, r in ((13.4, 23, 3.4), (34.6, 23, 3.4), (17.6, 17.6, 2.6), (30, 17.4, 2.6), (10.6, 30.4, 2)):     # five eyes
        eyeball(g, x, y + t, r, LEAF, .5, .12, None)
    for d in (-1, 1):     # arms of root
        if d > 0 and wide:
            g.part(g.limb([(38, 26), (50, 18), (64, 21), (76, 17)], [10, 8.4, 7, 6]), GORE, "round", bias=.1)
            for k, (ex, ey) in enumerate(((92, 7), (95, 16), (93, 26), (84, 31))):
                g.part(g.limb([(75, 17), ((75 + ex) / 2, (17 + ey) / 2 - 1.4), (ex, ey)], [4.6, 3.4, .8]), GORE, "round", bias=.3 - .1 * k)
            for x, y, w in ((52, 15, 4.4), (62, 17, 5), (45, 19, 3.4)):
                cap(g, x, y, w, w, PINK, 3)
            continue
        h = (24 + d * 20.4, 38 + t)
        g.part(g.limb([(24 + d * 15, 23 + t), (24 + d * 21.4, 29 + t), h], [9, 7.4, 6]), GORE, "round", bias=.2 - .4 * (d > 0))
        for q in (-30, 0, 30):
            g.part(g.limb([h, along(*h, 180 + q * .8 - d * 8)(4, 0), along(*h, 180 + q - d * 4)(7.6, 0)], [3.4, 2.4, .8]), GORE, "round", bias=.4 - .4 * (d > 0))
    for x, y in ((15, 34), (33, 35), (37, 30), (20, 15)):
        g.part(g.ell(x, y + t, 1.4), GLOW, "round", bias=.4)
    return g.image()


OLDCAP = ramp("#2c0a06", "#74200e", "#b8461c", "#e87c3c", "#ffc08c", "#fff0dc")


def rotcap(p):
    """The eldest rotcap: a bent old man of a mushroom, moss for a beard, a staff with a lantern of
    glowing spores."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 22.4, 1.16, 9)
    s = b.s
    b.robe(MUSH, 7.4, 10.6, 45.4, -.2, True)
    for k, x in enumerate((-9, -4, 1.4, 6.8)):
        g.part(g.poly([(b.cx + x - 3, 33), (b.cx + x + 3.4, 33), (b.cx + x * 1.15 + s * .4, 43 - (k % 2) * 2)]), MOSS, "bevel", bevel=1.3, bias=.1 - .2 * (k % 2))
    b.belt(WOOD, GOLD, y=33, w=8)
    g.part(g.ell(b.cx - 9, 36.4, 3.4, 3), LEATHER, "round", bias=.1); cap(g, b.cx - 9, 34, 2.6, 2.6, OLDCAP, 0)
    x, y = b.hx, b.hy + 3
    g.part(g.poly([(x - 7, y - 7), (x + 7.6, y - 7), (x + 8, y + 2), (x + 3, y + 7), (x - 4, y + 7), (x - 7.4, y + 2)], smooth=True), MUSH, "round", bias=.4)
    for k, (dx, ln) in enumerate(((-6, 12), (6.6, 12), (-3.4, 17), (4.2, 17), (.4, 20))):     # the beard
        w = math.sin(p * 2 + k) * .8; g.part(g.poly([(x + dx - 3, y + 1.4), (x + dx + 3, y + 1.4), (x + dx * .7 + 1.6 + w, y + ln * .7), (x + dx * .5 + w, y + ln)]), MOSS, "bevel", bevel=1.4, bias=.5 - .2 * (k % 2))
    g.part(g.ell(x + 1.6, y + .4, 2.8, 2.4), MUSH, "round", bias=.7)
    for d in (-1, 1):
        g.part(g.limb([(x + .6 + d * 1.4, y - 3), (x + .6 + d * 6.4, y - 2)], [2.6, 1.4], smooth=False), CLOTH, "round", bias=.7)
    lit(g, x - 3.4, y - 1, "#c0dc58", 2, 2); lit(g, x + 4.4, y - 1, "#c0dc58", 2, 2)
    cap(g, x, y - 5, 21, 17, OLDCAP, 6); g.stroke([(x - 14, y - 11), (x - 9, y - 16)], "#ffc08c")
    for q in ((-16, -6.6, 2.6), (15, -8, 2.2)):
        g.part(g.ell(x + q[0], y + q[1], q[2], q[2] * .7), MOSS, "round", bias=.3)
    for q in (-18, -13, 13.4, 18):
        g.part(g.limb([(x + q, y - 4), (x + q + .3, y - .6 + (q % 3))], [1.4, .8], smooth=False), MUSH, "round", bias=.2)
    if wide:
        P = along(44, 28, 84); g.part(g.limb([P(-24, 0), P(-4, 1), P(16, 0), P(22, -4)], [2.6, 3, 2.6, 1.6]), WOOD, "round", bias=.1); c = P(25, 0); r = 6.6
        g.halo(*c, 20, "#d0ff5c", 130)
        for q in ((79, 12, 4), (87, 20, 5), (82, 33, 4.4), (91, 31, 2.6), (90, 11, 2.4), (75, 37, 2.4)):     # spores
            g.part(g.ell(*q), GLOW, "round", bias=.1); g.part(g.ell(q[0] + q[2] * .2, q[1] + q[2] * .2, q[2] * .36), LEAF, "round", bias=0, line=False, shadow=False)
    else:
        P = along(b.cx + 16.4, 29 + b.t, 2); g.part(g.limb([P(-16.4, 0), P(-2, 1), P(8, 0), P(14, -2), P(16, 1)], [2.6, 3, 2.6, 2, 1.2]), WOOD, "round", bias=.1); c = P(9.4, 3.4); r = 3.8
    g.halo(*c, r + 5, "#d0ff5c", 150); g.part(g.ell(*c, r), GLOW, "round", bias=.4)
    for k in (-1, 1):
        g.part(g.limb([(c[0], c[1] - r), (c[0] + k * r * .8, c[1]), (c[0], c[1] + r)], 1), WOOD, "round", bias=.2, shadow=False)
    b.arm(1, MUSH, P(0, 0), MUSH, 5.2); b.arm(-1, MUSH, b.at(-1, -2.4, 9), MUSH, 5.2)
    return g.image()


# ---- the Frozen Barrow

DEADICE = ramp("#0c1c38", "#264a78", "#4a80b4", "#84bce4", "#c8ecff", "#ffffff")
BARROW = ramp("#0a0e18", "#262e40", "#48546c", "#74829c", "#acbcd0", "#eaf2fc")


def barrow_colossus(p):
    """The barrow's giant, buried in irons and walked out in them: ice for flesh, a coffin's lid for a
    shield, a fist of frozen grave."""
    wide = p == 3
    g, s, t = big(wide), (0, 1.6, -1.6, 0)[p], (0, .8, 0, 0)[p]
    g.shadow_on_floor(24, 45.4, 20, 2, 120)
    for d in (1, -1):
        x = 25 + d * 7.4 + (s if d < 0 else -s)
        g.part(g.limb([(25 + d * 6, 31), (x, 41)], [11, 9], smooth=False), DEADICE, "round", bias=0 - .5 * (d > 0)); g.part(g.poly([(x - 5.4, 38), (x + 5.4, 38), (x + 5.4, 40.4), (x - 5.4, 40.4)]), IRON, "bevel", bevel=.9, bias=.2); g.part(g.poly([(x - 6, 41), (x + 6, 41), (x + 7.4, 45.6), (x - 7, 45.6)]), DEADICE, "bevel", bevel=1.8, bias=.1 - .4 * (d > 0))
    for k, (x, a, ln) in enumerate(((10, -38, 14), (15, -22, 16), (20.4, -8, 14), (30, 8, 14), (35, 22, 16), (40, 38, 14))):     # ice through his shoulders
        crystal(g, x, 14 + t + abs(x - 25) * .16, a, ln, 5.4, RIME, -.3 - .3 * (x > 25))
    g.part(g.poly([(8, 16 + t), (16, 11 + t), (34, 11 + t), (42, 16 + t), (39, 27 + t), (34, 35 + t), (16, 35 + t), (11, 27 + t)]), DEADICE, "bevel", bevel=5, bias=.1)
    g.crease([(12, 23 + t), (20, 25.6 + t), (25, 22 + t), (30, 25.6 + t), (38, 23 + t)], -1, smooth=False); g.crease([(25, 14 + t), (25, 33 + t)], -1, smooth=False)
    g.halo(25, 20 + t, 8, "#8cf4ff", 120); g.part(g.poly([(25, 15 + t), (28.4, 20 + t), (25, 26 + t), (21.6, 20 + t)]), CYAN, "bevel", bevel=1.4, bias=.5)
    for q in ([(10, 18), (18, 24), (28, 30), (36, 33)], [(40, 18), (32, 24), (22, 30), (14, 33)]):     # the chains he was laid down in
        for i in range(9):
            u = i / 8 * 3; k = min(2, int(u)); v = u - k; x = q[k][0] + (q[k + 1][0] - q[k][0]) * v; y = q[k][1] + (q[k + 1][1] - q[k][1]) * v
            if abs(x - 25) > 4.4 or y > 27:
                g.part(g.ell(x, y + t, 2, 1.4, 36 if q[0][0] < 20 else -36), IRON, "round", bias=.5 * (i % 2))
    g.part(g.poly([(14, 32 + t), (36, 32 + t), (37, 38), (31, 36.6), (25, 40), (19, 36.6), (13, 38)]), BARROW, "bevel", bevel=1.6, bias=0); g.part(g.limb([(14, 32 + t), (36, 32 + t)], 2.8, smooth=False), IRON, "round", bias=.4); skull(g, 25, 33 + t, .5, eye="#8cf4ff")
    # the head: a helm frozen on
    x, y = 26, 8.6 + t
    g.part(g.poly([(x - 7, y + 3), (x - 6.4, y - 4), (x - 2, y - 7.4), (x + 3, y - 7.4), (x + 7.4, y - 4), (x + 8, y + 3), (x + 4, y + 8), (x - 3, y + 8)]), BARROW, "round", bias=.4, gain=1.2)
    g.part(g.poly([(x - 1, y - 7), (x + 2, y - 7), (x + 1.6, y + 3), (x - .6, y + 3)]), IRON, "bevel", bevel=.8, bias=.6)
    g.part(g.poly([(x - 5, y - 1.4), (x + 6.4, y - 1.4), (x + 6, y + 1.6), (x - 4.6, y + 1.6)]), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, x - 3.4, y - .8, "#8cf4ff", 3, 2); lit(g, x + 3, y - .8, "#8cf4ff", 3, 2)
    for k, q in enumerate((-4, -1.6, .8, 3.2, 5.4)):     # a beard of icicles
        g.part(g.poly([(x + q - 1.6, y + 4.6), (x + q + 1.6, y + 4.6), (x + q, y + 13 - abs(k - 2) * 2)]), RIME, "bevel", bevel=.9, bias=.1 - .2 * (k % 2))
    # the arm with the fist
    if wide:
        g.part(g.limb([(38, 18), (48, 19), (58, 21)], [11, 10, 9]), DEADICE, "round", bias=0); g.part(g.limb([(53, 14), (54, 27)], 2.6, smooth=False), IRON, "round", bias=.4)
        for a, ln in ((20, 11), (48, 13), (74, 15), (100, 15), (128, 13), (156, 10)):
            P = along(68, 21, a); crystal(g, *P(7, 0), a, ln, 6, RIME, 0)
        g.part(g.poly([(57, 13), (69, 10), (78, 14), (80, 23), (75, 32), (62, 33), (56, 27)]), BARROW, "bevel", bevel=3, bias=.3)
        for q in ([(66, 12), (68, 20), (64, 28)], [(68, 20), (77, 22)]):
            g.crease(q, -1, smooth=False); g.stroke([(a + .8, c) for a, c in q], "#8cf4ff", smooth=False)
    else:
        g.part(g.limb([(39, 17 + t), (44, 26 + t), (42, 33 + t)], [9.4, 8, 7.4]), DEADICE, "round", bias=-.2); g.part(g.limb([(38.4, 30 + t), (46, 30 + t)], 2.2, smooth=False), IRON, "round", bias=.4)
        for a in (110, 150, 200):
            P = along(42, 36 + t, a); crystal(g, *P(3, 0), a, 7, 3.6, RIME, 0)
        g.part(g.poly([(37, 32 + t), (45.6, 32 + t), (47, 37 + t), (44, 41.6 + t), (38, 41.6 + t), (36.4, 37 + t)]), BARROW, "bevel", bevel=2, bias=.3)
    # the coffin's lid
    x, y = 8.6, 27 + t
    g.part(g.poly([(x - 4.4, y - 15), (x + 4.4, y - 15), (x + 8, y - 8), (x + 5, y + 15), (x - 5, y + 15), (x - 8, y - 8)]), BARROW, "bevel", bevel=1.8, bias=.2)
    g.part(g.poly([(x - 2.8, y - 12.4), (x + 2.8, y - 12.4), (x + 5.6, y - 7), (x + 3.2, y + 12.6), (x - 3.2, y + 12.6), (x - 5.6, y - 7)]), DEADICE, "bevel", bevel=1.4, bias=-.1)
    g.part(g.poly([(x - .9, y - 9), (x + .9, y - 9), (x + .9, y - 5), (x + 3.4, y - 5), (x + 3.4, y - 3.2), (x + .9, y - 3.2), (x + .9, y + 8), (x - .9, y + 8), (x - .9, y - 3.2), (x - 3.4, y - 3.2), (x - 3.4, y - 5), (x - .9, y - 5)]), IRON, "bevel", bevel=.7, bias=.8)
    for q in ((-5.4, 15), (-1, 15), (3.6, 15)):
        g.part(g.poly([(x + q[0] - 1.4, y + q[1] - 1), (x + q[0] + 1.6, y + q[1] - 1), (x + q[0], y + q[1] + 4)]), RIME, "bevel", bevel=.8, bias=.2)
    g.part(g.ell(x + 6.4, y + 1, 3.8, 3.4), DEADICE, "round", bias=.3)
    return g.image()


SNOW = ramp("#24365c", "#5c7cac", "#9cbce0", "#d4e8fa", "#ffffff", "#ffffff")
SNOW_IN = ramp("#141e3c", "#344c7c", "#6484b4", "#98b8dc", "#d0e6fa", "#ffffff")


def packmother(p):
    """The packmother: white as the snow she comes out of, ice along her spine, breath that bites."""
    hit = p == 3
    g = big(hit); r = g.raw
    x = 36
    r.shadow_on_floor(x + 1, 76, 30, 3, 110)
    q = wolf(r, x, 47, 1.4, p if p < 3 else 0, SNOW, SNOW_IN, "#5cf4ff", hit, True)
    for a, c in ((11, 1), (13, 5), (15, 9)):     # teeth of her own dead, on a cord
        r.part(r.ell(*q(a, c), 2.2, 1.8), BONE, "round", bias=.3)
    for pts in ([(4, -3), (5.4, 1), (4, 5)], [(6.4, -3), (7.8, 1), (6.4, 5)]):
        r.stroke([q(*v) for v in pts], "#8c2038", smooth=False)
    if hit:
        for k, (w, m) in enumerate(((1, -.4), (.62, .4), (.3, 1.2))):     # her breath
            r.part(r.poly([(94, 45), (106, 44 - 10 * w), (120, 42 - 14 * w), (134 - k * 7, 43 - 18 * w), (130 - k * 7, 43 - 6 * w), (150 - k * 12, 46), (134 - k * 8, 50 + 4 * w), (140 - k * 9, 50 + 16 * w), (120, 50 + 14 * w), (104, 49 + 8 * w), (95, 49)], smooth=True), DEADICE if k == 0 else RIME, "round", bias=m, line=k == 0, shadow=False)
        for a, c, d in ((116, 30, 60), (132, 36, 80), (128, 60, 112), (146, 46, 92)):
            P = along(a, c, d); r.part(r.poly([P(-3, -2.4), P(9, 0), P(-3, 2.4)]), RIME, "bevel", bevel=1.4, bias=.3)
    return g.image()


SPRITES = {
    "R2 Royal Guard Bee": guard_bee, "R2 Hornet Queen": hornet_queen, "R2 Bandit King": bandit_king, "R2 Gilded Effigy": effigy,
    "R2 Star Prism": star_prism, "R2 Comet Wraith": comet_wraith, "R2 Mycelial Horror": mycelial_horror, "R2 Rotcap Elder": rotcap,
    "R2 Barrow Colossus": barrow_colossus, "R2 Frostfang Packmother": packmother,
}
