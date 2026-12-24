"""The camps' small creatures: the tavern's pirates, the pack, the smuggler's beasts, the rebels, the
critters and what the Infernal Ironsmith forged."""
import math

from ice_tomb.dead import wolf

from .kit import *  # noqa: F401,F403
from .kit import along, Man
from .lands3 import spider

HAIR = ramp("#1c0c04", "#542c0c", "#8c5414", "#c88c28", "#f4c858", "#fff0b0")
WOLF = ramp("#0e0a10", "#2c2630", "#4c434e", "#74686e", "#a89c9c", "#e4dcd4")
WOLF_IN = ramp("#0a080c", "#1e1a22", "#363038", "#544c54", "#7c7278", "#b0a6a6")


def tavern_brawler(p):
    """A big man with a tankard and an opinion."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 22, 1.2, 1)
    b.legs(NAVY, LEATHER, 6)
    b.arm(-1, TAN, b.at(-1, -2, 11), TAN, 6)
    b.torso(CLOTH, 8, 7, .1, 4.4)
    for y in (2, 6, 10):
        g.part(g.poly([(b.cx - 9 + b.lean * .8, b.sy + y - 1), (b.cx + 9 + b.lean * .8, b.sy + y - 1), (b.cx + 9 + b.lean * .8, b.sy + y + 1), (b.cx - 9 + b.lean * .8, b.sy + y + 1)]) & g.poly([(b.cx - 9.6 + b.lean, b.sy - 3), (b.cx + 9.6 + b.lean, b.sy - 3), (b.cx + 8, b.hip), (b.cx - 8, b.hip)]), RED, "flat", bias=-.2, line=False, shadow=False)
    b.belt(LEATHER, GOLD, w=7.4)
    x, y = b.head(SKIN, 6.6, 6.6)
    g.part(g.poly([(x - 6, y + 1), (x, y + 2), (x + 7, y + 1), (x + 6, y + 8), (x + 1, y + 12), (x - 5, y + 8)]), HAIR, "bevel", bevel=2, bias=-.2); g.stroke([(x, y + 4), (x + 4, y + 4)], "#38180e", smooth=False)
    eyes(g, x - 1, y - 1, INK, 4, 1, 2, None); g.part(g.ell(x + 3, y + 1, 1.8), RED, "round", bias=.8, line=False)
    g.part(g.poly([(x - 7.4, y - 2), (x - 5, y - 8), (x + 4, y - 8.6), (x + 7.6, y - 3), (x, y - 3.6)]), RED, "bevel", bevel=2, bias=.4); g.part(g.limb([(x - 7, y - 3), (x - 11, y), (x - 12 - b.s * .4, y + 5)], [3.4, 3, 1]), RED, "round")
    if wide:
        g.part(g.limb([(b.cx + 10 + b.lean, b.sy), (44, 20), (55, 22)], [7.4, 7, 6]), TAN, "round", bias=.3); g.part(g.ell(58, 22, 6), SKIN, "round", bias=.4)
        for q in (-2, 1, 4):
            g.crease([(59, 22 + q), (63, 22 + q)], -1, smooth=False)
        star(g, 73, 22, 8, YELLOW, 0, .8)
    else:
        h = b.at(1, 5, 6)
        g.part(g.poly([(h[0] - 1, h[1] - 6), (h[0] + 7, h[1] - 6), (h[0] + 6.4, h[1] + 4), (h[0] - .4, h[1] + 4)]), WOOD, "bevel", bevel=1.6, bias=.3); g.part(g.ell(h[0] + 3, h[1] - 7, 5, 2.6), WHITE, "round", bias=.4); g.stroke([(h[0], h[1] + 1), (h[0] + 5, h[1] + 1)], "#c8d4e2", smooth=False)
        b.arm(1, TAN, h, SKIN, 6)
    return g.image()


def tavern_cutlass(p):
    """Lean, eyepatched, and quicker than she looks."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21, .96)
    b.legs(LEATHER, DARK, 5)
    b.arm(-1, TEAL, b.at(-1, -2, 10), SKIN, 5)
    b.torso(TEAL, 7.4, 5.4)
    g.part(g.poly([(b.cx - 2 + b.lean, b.sy - 3), (b.cx + 5 + b.lean, b.sy - 3), (b.cx + 2 + b.lean, b.sy + 5)]), CLOTH, "bevel", bevel=1.2)
    g.part(g.poly([(b.cx - 7, 30), (b.cx + 7, 30), (b.cx + 9 - b.s, 38), (b.cx + 3, 36), (b.cx - 3, 36), (b.cx - 9 - b.s, 39)]), TEAL, "bevel", bevel=1.8, bias=-.1)
    b.belt(RED, GOLD, y=30)
    x, y = b.hx, b.hy
    g.part(g.limb([(x - 4, y - 3), (x - 9, y + 3), (x - 9 - b.s * .5, y + 11)], [6, 6, 1.4]), CRIMSON, "round", bias=.1)
    b.head(SKIN, 5.8, 6.4)
    g.part(g.limb([(x - 5, y - 4), (x + 1, y - 1), (x + 6, y - 2)], 1.6, smooth=False), DARK, "flat"); g.part(g.ell(x + .6, y, 2), DARK, "flat", bias=0, line=False, shadow=False)
    g.dots([(x + 4, y), (x + 4, y + 1)], INK); g.stroke([(x + 1, y + 4), (x + 4, y + 3)], "#8c4c30", smooth=False)
    g.part(g.poly([(x - 8, y - 3), (x - 4, y - 9), (x + 5, y - 9), (x + 9.4, y - 2.6), (x + 1, y - 5)]), DARK, "bevel", bevel=2, bias=1.4); g.stroke([(x - 7, y - 4), (x + 1, y - 6), (x + 8, y - 4)], "#f0bc44", smooth=False)
    g.part(g.limb([(x - 4, y - 8), (x - 9, y - 12), (x - 13, y - 9)], [2.4, 3.4, 1]), RED, "round", bias=.5)
    if wide:
        blade(g, 42, 22, 86, 31, 5.4, STEEL, GOLD, curve=2.4); b.arm(1, TEAL, (41, 22), SKIN, 5)
    else:
        h = b.at(1, 5, 7); blade(g, *h, 14, 22, 5, STEEL, GOLD, curve=2.4); b.arm(1, TEAL, h, SKIN, 5)
    return g.image()


def pack_wolf(p, pelt=WOLF, inner=WOLF_IN, eye="#ffb42c", k=.8):
    g = fig(p == 3); g.shadow_on_floor(23, 45.4, 17, 2, 110)
    wolf(g, 23, 28.6 if p != 3 else 29, k, p if p < 3 else 0, pelt, inner, eye, p == 3)
    return g.image()


TIGER = ramp("#2c0c04", "#8c3a08", "#d8701c", "#fca03c", "#ffd48c", "#fff8e8")


def smuggled_tiger(p):
    wide = p == 3
    g, s = fig(wide), (0, 2, -2, 5)[p]
    x0 = 0 if not wide else 8
    g.shadow_on_floor(23 + x0, 45.4, 17, 2, 110)
    X = lambda x: x + x0  # noqa: E731
    g.part(g.limb([(X(10), 28), (X(3), 25), (X(3), 16), (X(8), 11)], [4, 3.6, 3.4, 2.6]), TIGER, "round", bias=.1)
    for q in ((3, 22), (3, 16), (6, 12)):
        g.dots([(X(q[0]) + i, q[1]) for i in (-1, 0, 1)], "#1e1614")
    for hx, d in ((14, -1), (32, 1)):
        g.part(g.limb([(X(hx + 2), 33), (X(hx + 2) + s * d, 43)], [7, 5.4]), TIGER, "round", bias=-.7)
    g.part(g.poly([(X(8), 29), (X(14), 23), (X(26), 22), (X(36), 23), (X(38), 33), (X(28), 38), (X(12), 37)], smooth=True), TIGER, "round", bias=0)
    g.part(g.poly([(X(14), 36), (X(28), 35), (X(34), 36), (X(24), 39)]), CLOTH, "round", bias=.3, line=False)
    for x in (13, 18, 23, 28):
        g.part(g.poly([(X(x), 23), (X(x + 2.4), 22.6), (X(x + .6), 32)]), DARK, "flat", bias=0, line=False, shadow=False)
    for hx, d in ((12, 1), (31, -1)):
        xx = X(hx) + s * d
        g.part(g.limb([(X(hx), 31), (xx, 42)], [9, 6]), TIGER, "round", bias=.2); g.part(g.poly([(xx - 3.4, 41), (xx + 3, 41), (xx + 6, 45.6), (xx - 3.4, 45.6)]), CLOTH, "bevel", bevel=1.6, bias=.2)
        g.dots([(xx - 2, 35), (xx - 1, 35), (xx, 36), (xx + 1, 38), (xx, 39)], "#1e1614"); g.dots([(xx + 2, 44), (xx + 4, 44)], "#5c5458")
    x, y = X(36) + (3 if wide else 0), 20
    for d in (-6, 5):
        g.part(g.ell(x + d, y - 7, 3.4), TIGER, "round", bias=.1); g.part(g.ell(x + d, y - 7, 1.6), DARK, "flat", line=False, shadow=False)
    g.part(g.ell(x, y, 9.4, 8.6), TIGER, "round", bias=.3)
    for d in (-1, 1):
        g.part(g.ell(x + d * 3.4 + 1, y + 4, 4, 3.2), CLOTH, "round", bias=.5, line=False)
        for q in (0, 3):
            g.stroke([(x + d * 9 - .5, y - 1 + q), (x + d * 6 - .5, y + q)], "#1e1614", smooth=False)
        g.part(g.ell(x + d * 3.6 + 1, y - 2, 2, 1.6), LEAF, "flat", bias=1.4); g.px(x + d * 3.6 + 1, y - 2, INK)
    g.dots([(x, y - 7), (x + 1, y - 7), (x, y - 5), (x + 1, y - 5), (x - 2, y - 6), (x + 3, y - 6)], "#1e1614")
    g.part(g.poly([(x - 1, y + 1), (x + 3, y + 1), (x + 1, y + 3.4)]), PINK, "flat", shadow=False)
    if wide:
        mouth(g, x + 1, y + 7, 9, 6, 3)
        for k in range(3):
            g.part(g.limb([(56 + k * 7, 14), (62 + k * 7, 24), (60 + k * 7, 36)], [.8, 4, .8]), WHITE, "flat", bias=1, line=False)
    else:
        g.stroke([(x - 2, y + 6), (x + 1, y + 5), (x + 4, y + 6)], INK, smooth=False)
    g.part(g.poly([(x - 8, y + 7), (x + 6, y + 9), (x + 4, y + 12), (x - 8, y + 10)]), LEATHER, "bevel", bevel=1, bias=.2); g.part(g.ell(x, y + 11, 2), IRON, "round", bias=.8)
    return g.image()


BASILISK = ramp("#04140c", "#0c3820", "#1c6434", "#3c9848", "#8cd468", "#e8ffb0")


def smuggled_basilisk(p):
    """Six legs, a rooster's comb and a look you shouldn't meet."""
    g, s = fig(), (0, 1.6, -1.6, 0)[p]
    g.shadow_on_floor(23, 45.4, 18, 2, 110)
    g.part(g.limb([(12, 36), (4, 37), (2, 27), (8, 22), (11, 26)], [7, 5.4, 4, 2.6, .8]), BASILISK, "round", bias=-.1)
    for k in range(3):
        for d, b in ((-1, -.6), (1, .2)):
            x = 13 + k * 8 + d * 2; f = s * (1 if (k + (d > 0)) % 2 else -1)
            g.part(g.limb([(x, 37), (x + 1, 41), (x + f, 45)], [5, 3.4, 2.6], smooth=False), BASILISK, "round", bias=b); g.dots([(x + f + 1, 45), (x + f + 3, 45)], "#dccfae")
    g.part(g.poly([(7, 36), (11, 28), (22, 25), (33, 27), (36, 35), (30, 41), (13, 41)], smooth=True), BASILISK, "round", bias=0)
    g.part(g.poly([(12, 40), (22, 37), (32, 38), (26, 42), (15, 42)]), SAND, "bevel", bevel=1.3, bias=0, line=False)
    for k, x in enumerate((9, 14, 19, 24)):
        g.part(g.poly([(x - 2.4, 30 - k), (x - 1, 21 - k * 1.4), (x + 3.4, 28 - k)]), CRIMSON, "bevel", bevel=1.3, bias=.3)
    g.part(g.limb([(30, 32), (35, 25), (34, 17)], [11, 9, 8]), BASILISK, "round", bias=.2)
    x, y = 34, 13
    for d, h in ((-6, 6), (-3, 9), (1, 9.4), (4, 6.4)):
        g.part(g.poly([(x + d - 2, y - 3), (x + d - .6, y - 3 - h), (x + d + 2.4, y - 3)]), RED, "bevel", bevel=1.3, bias=.4)
    o = 3 * (p == 3)
    g.part(g.poly([(x + 1, y + 2), (x + 12, y + 3 + o), (x + 8, y + 6 + o), (x + 1, y + 7)]), SAND, "bevel", bevel=1.2, bias=-.3)
    g.part(g.poly([(x - 7, y), (x - 3, y - 5), (x + 4, y - 4), (x + 13, y + 1), (x + 12, y + 4), (x + 3, y + 5), (x - 5, y + 6)]), BASILISK, "bevel", bevel=2.2, bias=.5)
    g.part(g.ell(x + 1, y, 3.4), YELLOW, "round", bias=.6); g.dots([(x + 1, y - 2), (x + 1, y - 1), (x + 1, y), (x + 1, y + 1)], INK)
    g.part(g.limb([(x, y + 6), (x + 1, y + 11)], [3.4, 2.4], smooth=False), RED, "round", bias=.3)
    if p == 3:
        for a in (70, 95, 120):
            P = along(x + 4, y, a); g.part(g.poly([P(4, -.8), P(11, -2), P(11, 2), P(4, .8)]), YELLOW, "flat", bias=1, line=False, shadow=False)
    return g.image()


def smuggled_unicorn(p):
    g, s = fig(), (0, 2, -2, 0)[p]
    r = 5 * (p == 3)
    g.shadow_on_floor(22, 45.4, 15, 1.8, 100)
    q = math.sin(p * 2) * 1.6
    g.part(g.limb([(9, 27), (3, 30), (3 + q, 38), (6 + q, 43)], [6, 7, 5.4, 1]), PINK, "round", bias=.1); g.crease([(6, 29), (4, 38)], 1)
    for hx, d in ((14, -1), (29, 1)):
        lift = r * 1.6 if hx > 20 else 0
        g.part(g.limb([(hx + 2, 34), (hx + 3 + s * d * .4 + lift * .5, 39 - lift), (hx + 2 + s * d, 45 - lift)], [5, 3.4, 3], smooth=False), WHITE, "round", bias=-.8)
    g.part(g.poly([(8, 28), (14, 24), (26, 24 - r * .4), (34, 24 - r), (34, 33 - r), (26, 37 - r * .4), (12, 37)], smooth=True), WHITE, "round", bias=0)
    for hx, d in ((11, 1), (28, -1)):
        lift = r if hx > 20 else 0
        x = hx + s * d
        g.part(g.limb([(hx, 32 - lift * .4), (hx - 1 + s * d * .4 + lift, 39 - lift), (x + lift, 44 - lift)], [7.4, 4, 3.4], smooth=False), WHITE, "round", bias=.1)
        g.part(g.poly([(x - 2 + lift, 42 - lift), (x + 2 + lift, 42 - lift), (x + 3 + lift, 45.6 - lift), (x - 2.4 + lift, 45.6 - lift)]), GOLD, "bevel", bevel=1, bias=.1)
    ny = 14 - r
    g.part(g.poly([(24, 28 - r * .5), (29, ny + 1), (36, ny), (37, ny + 8), (35, 32 - r)]), WHITE, "bevel", bevel=2.6, bias=.2)
    g.part(g.poly([(30, ny - 3), (36, ny - 5), (41, ny + 2), (46, ny + 7), (44, ny + 11), (39, ny + 9.4), (33, ny + 9)]), WHITE, "bevel", bevel=2.4, bias=.4)
    g.part(g.poly([(32, ny - 2), (32, ny - 8), (36, ny - 3)]), WHITE, "bevel", bevel=1, bias=.2)
    P = along(38, ny - 1.6, 32); g.part(g.poly([P(0, -2), P(13, 0), P(0, 2)]), GOLD, "bevel", bevel=1.1, bias=.6)
    for u in (3, 6, 9):
        g.px(*P(u, 0), "#bc8420")
    for x, y in ((33, -4), (30, 1), (28, 7), (26, 13)):
        g.part(g.limb([(x, ny + y), (x - 5, ny + y + 3), (x - 6 + q, ny + y + 8)], [6, 5.4, 1]), PINK, "round", bias=.3)
    g.dots([(39, ny + 2), (39, ny + 3), (40, ny + 2)], INK); g.px(40, ny + 1, "#ffffff"); g.px(44, ny + 8, "#7888a4")
    if p == 3:
        star(g, *P(15, 0), 6, YELLOW, 0, 1)
    return g.image()


def smuggled_parrot(p):
    g, t = fig(), (0, -2, 1, 0)[p]
    up = (3, 14, -8, 12)[p]
    g.part(g.poly([(16, 33 + t), (8, 45 + t * .5), (13, 44 + t * .5), (15, 46), (20, 37 + t)]), BLUE, "bevel", bevel=1.6); g.part(g.poly([(18, 34 + t), (14, 44 + t), (22, 38 + t)]), RED, "bevel", bevel=1.2, bias=.3)
    if p:
        g.part(g.poly([(22, 22 + t), (13, 22 + t - up), (3, 23 + t - up), (6, 28 + t - up * .5), (10, 31 + t - up * .2), (20, 32 + t)]), BLUE, "bevel", bevel=2, bias=-.3)
    g.part(g.poly([(17, 35 + t), (16, 25 + t), (21, 16 + t), (30, 15 + t), (33, 23 + t), (30, 33 + t), (23, 38 + t)], smooth=True), RED, "round", bias=.1)
    g.part(g.poly([(27, 24 + t), (32, 24 + t), (29, 34 + t), (25, 36 + t)]), YELLOW, "bevel", bevel=1.4, bias=.1, line=False)
    if p:
        w = [(27, 21 + t), (35, 20 + t - up), (46, 18 + t - up), (43, 24 + t - up * .6), (39, 29 + t - up * .3), (29, 31 + t)]
    else:
        w = [(24, 20 + t), (17, 22 + t), (12, 31 + t), (11, 39 + t), (18, 35 + t), (25, 29 + t)]
    g.part(g.poly(w), YELLOW, "bevel", bevel=2, bias=.2)
    m = [((a[0] * .6 + w[0][0] * .4), (a[1] * .6 + w[0][1] * .4)) for a in w]
    g.part(g.poly(m), RED, "bevel", bevel=1.6, bias=.4, shadow=False)
    g.part(g.poly([w[1], w[2], w[3], ((w[1][0] + w[3][0]) / 2, (w[1][1] + w[3][1]) / 2)]) & g.poly(w), BLUE, "bevel", bevel=1.6, bias=.3)
    g.part(g.ell(29, 13 + t, 8), RED, "round", bias=.4)
    g.part(g.limb([(25, 7 + t), (22, 3 + t), (18, 3 + t)], [4, 3, 1]), YELLOW, "round", bias=.3)
    g.part(g.ell(31, 13 + t, 4), WHITE, "round", bias=.1, line=False); g.dots([(31, 12 + t), (32, 12 + t), (31, 13 + t), (32, 13 + t)], INK); g.px(31, 12 + t, "#ffffff")
    o = 2.4 * (p == 3)
    g.part(g.poly([(35, 16 + t), (40, 17 + t + o), (37, 21 + t + o)]), DARK, "bevel", bevel=1, bias=1)
    g.part(g.poly([(34, 9 + t), (40, 9 + t), (44, 14 + t), (43, 19 + t), (39, 16 + t), (35, 16 + t)]), BONE, "bevel", bevel=1.6, bias=.2)
    for x in (23, 27):
        spike(g, x, 37 + t, 170, 4, 2, GREY, .4)
    return g.image()


REBEL = ramp("#0a1428", "#1e3860", "#3460a0", "#5c90d4", "#a4c8f4", "#f0f8ff")


def rebel(g, p, k=1.0, cx=21, low=0):
    b = Man(g, p, cx, k, low)
    b.legs(NAVY, LEATHER, 5.4)
    return b


def star_badge(g, b):
    star(g, b.cx + 4 + b.lean, b.sy + 3, 3, GOLD, 0, .6)


def rebel_engineer(p):
    """Goggles, a satchel of parts, a spanner as long as her arm."""
    g = fig(); b = rebel(g, p, .98)
    b.arm(-1, REBEL, b.at(-1, -2, 10), LEATHER, 5)
    b.torso(REBEL, 7.6, 6); g.part(g.poly([(b.cx - 5, b.sy + 4), (b.cx + 5, b.sy + 4), (b.cx + 7, 37), (b.cx - 7, 37)]), LEATHER, "bevel", bevel=1.8, bias=.2); b.belt(LEATHER, GOLD); star_badge(g, b)
    g.part(g.poly([(b.cx - 13, 28), (b.cx - 5, 28), (b.cx - 5, 36), (b.cx - 13, 36)]), LEATHER, "bevel", bevel=1.4); g.part(g.ell(b.cx - 10, 27, 2.4), STEEL, "round", bias=.4); g.part(g.limb([(b.cx - 7, 28), (b.cx - 6, 23)], 1.8, smooth=False), GOLD, "round")
    x, y = b.head(SKIN, 6, 6.2)
    g.part(g.poly([(x - 7, y + 3), (x - 7.4, y - 4), (x - 3, y - 8), (x + 4, y - 8), (x + 7, y - 3), (x - 1, y - 4), (x - 4, y + 4)]), HAIR, "bevel", bevel=2)
    g.part(g.limb([(x - 7, y - 2), (x + 7, y - 2)], 2, smooth=False), LEATHER, "flat")
    for d in (-1, 4.4):
        g.part(g.ell(x + d, y - 1.6, 2.7), GOLD, "round", bias=.1); g.part(g.ell(x + d, y - 1.6, 1.6), CYAN, "flat", bias=1, line=False, shadow=False)
    g.stroke([(x + 1, y + 4), (x + 4, y + 4)], "#8c4c30", smooth=False)
    h = b.at(1, 6, 7 - 11 * (p == 3)); P = along(*h, 20 if p != 3 else 48)
    g.part(g.limb([P(-4, 0), P(11, 0)], 3, smooth=False), STEEL, "round", bias=.2)
    g.part(g.poly([P(10, -2), P(12, -5), P(18, -5.4), P(18.4, -2), P(14, -1), P(14, 1.4), P(18.4, 2.4), P(17.6, 5.6), P(12, 5), P(10, 2)]), STEEL, "bevel", bevel=1.4, bias=.5)
    b.arm(1, REBEL, h, LEATHER, 5)
    if p == 3:
        star(g, *P(17, 0), 6, YELLOW, 0, 1)
    return g.image()


def rebel_sharpshooter(p):
    """A wide hat and a long gun."""
    wide = p == 3
    g = fig(wide); b = rebel(g, p, .98, 19)
    b.cape(REBEL, 12, 41, -.6)
    b.torso(REBEL, 7.6, 5.8); g.part(g.limb([(b.cx - 6 + b.lean, b.sy - 1), (b.cx + 6, b.hip - 2)], 2.6, smooth=False), LEATHER, "round", bias=.2)
    for k in range(3):
        g.px(b.cx - 3 + b.lean + k * 3, b.sy + 2 + k * 3, "#ffe898")
    b.belt(LEATHER, GOLD)
    x, y = b.head(SKIN, 5.8, 6)
    g.part(g.poly([(x - 5, y + 2), (x + 6, y + 1), (x + 5, y + 7), (x, y + 8), (x - 4, y + 6)]), RED, "bevel", bevel=1.6, bias=.1)
    g.dots([(x + 1, y - 1), (x + 5, y - 1), (x + 1, y), (x + 5, y)], INK)
    g.part(g.ell(x, y - 3.6, 12, 2.8), REBEL, "round", bias=.4); g.part(g.poly([(x - 5.6, y - 4), (x - 4, y - 11), (x + 1, y - 9.4), (x + 5, y - 11), (x + 6, y - 4)]), REBEL, "bevel", bevel=2, bias=.6); g.stroke([(x - 5, y - 5), (x + 5, y - 5)], "#f0bc44", smooth=False)
    gy = b.sy + (2 if wide else 6)
    a = 88 if wide else 66
    P = along(b.cx + 4, gy + 3, a)
    ln = 30
    b.arm(-1, REBEL, P(15, 0), LEATHER, 4.8, elbow=(b.cx + 4, gy + 9))
    g.part(g.poly([P(-10, -1), P(-9, 5), P(-1, 3), P(12, 2.6), P(12, -1.6), P(-1, -1.6)]), WOOD, "bevel", bevel=1.4, bias=.3)
    g.part(g.limb([P(8, -.4), P(ln, -.4)], 2.6, smooth=False), IRON, "round", bias=.6)
    g.part(g.limb([P(3, -4), P(12, -4)], 2.4, smooth=False), GOLD, "round", bias=.2); lit(g, *P(12.6, -4), "#64ecf0", 1, 1, None)
    b.arm(1, REBEL, P(-1, 2), LEATHER, 4.8)
    if wide:
        star(g, *P(ln + 5, 0), 9, FIRE, 0, .8); star(g, *P(ln + 5, 0), 6, FIRE, 45, 1.4)
        g.part(g.limb([P(ln + 10, 0), P(ln + 34, 0)], [2.6, 1.4], smooth=False), YELLOW, "flat", bias=1)
    return g.image()


def rebel_brawler(p):
    """A shield, a short blade and a bandaged head: the first over the wall."""
    wide = p == 3
    g = fig(wide); b = rebel(g, p, 1.14)
    b.torso(REBEL, 8, 6.4); g.part(g.poly([(b.cx - 7 + b.lean, b.sy - 3), (b.cx + 7 + b.lean, b.sy - 3), (b.cx + 6 + b.lean, b.sy + 7), (b.cx + b.lean, b.sy + 10), (b.cx - 6 + b.lean, b.sy + 7)]), STEEL, "bevel", bevel=2.4, bias=.1); b.belt(LEATHER, GOLD)
    x, y = b.head(TAN, 6.4, 6.6)
    g.part(g.poly([(x - 6, y + 2), (x + 7, y + 2), (x + 5, y + 8), (x - 3, y + 8)]), WHITE, "bevel", bevel=2, bias=-.3)
    g.part(g.poly([(x - 7, y - 2), (x - 4, y - 8), (x + 4, y - 8), (x + 7.4, y - 2), (x + 7, y - .4), (x - 7, y - .4)]), REBEL, "bevel", bevel=2, bias=.4); g.part(g.limb([(x - 7, y - 1), (x - 11, y + 1), (x - 12, y + 6)], [2.6, 2.4, 1]), REBEL, "round")
    eyes(g, x, y, INK, 4, 1, 2, None); g.stroke([(x + 3, y - 1), (x + 5, y + 3)], "#ffc8ac", smooth=False)
    if wide:
        blade(g, 45, 21, 88, 27, 5.4, STEEL, GOLD); b.arm(1, REBEL, (44, 21), TAN, 5.6, pad=STEEL)
    else:
        h = b.at(1, 4, 9); blade(g, *h, 16, 18, 5, STEEL, GOLD); b.arm(1, REBEL, h, TAN, 5.6, pad=STEEL)
    sx, sy = b.cx - 7, 28 + b.t
    g.part(g.ell(sx, sy, 9), STEEL, "round", bias=0); g.part(g.ell(sx, sy, 7), REBEL, "round", bias=.1, shadow=False); star(g, sx, sy, 6, GOLD, 0, .3, 5, .44)
    return g.image()


# ---- the critters

CRITTER = ramp("#1c1006", "#543410", "#94641c", "#d09838", "#f4d078", "#fff4c8")
EGG = ramp("#141c06", "#46581a", "#7c9430", "#b4cc50", "#e8f498", "#ffffff")


def critter_egg(p):
    g = fig(); s = (0, 1, -1, 0)[p]
    g.shadow_on_floor(24, 45.4, 16, 2, 110)
    for x, r in ((9, 5), (38, 6), (16, 4), (31, 4.4)):
        g.part(g.ell(x, 44, r, 3), CRIMSON, "round", bias=.1)
    g.part(g.poly([(12 , 38), (11 + s, 26), (17 + s, 12), (24 + s, 7), (31 + s, 12), (37 + s, 26), (36, 38), (30, 45), (18, 45)], smooth=True), EGG, "round", bias=0)
    for x, y, r in ((18, 20, 2.6), (30, 24, 3), (20, 34, 3), (31, 36, 2.2), (25, 13, 2)):
        g.part(g.ell(x + s * .6, y, r), LEAF, "round", bias=0, line=False)
    for pts in ([(11, 36), (16, 30), (15, 22)], [(37, 38), (33, 31), (35, 24)]):
        g.part(g.limb(pts, [3, 2.4, .8]), CRIMSON, "round", bias=.2)
    if p == 3:
        g.part(g.poly([(18, 20), (22, 24), (25, 19), (29, 25), (33, 21), (32, 33), (28, 30), (24, 35), (20, 30), (16, 33)]), DARK, "flat", bias=-1)
        eyes(g, 20, 26, "#ff6c3c", 6, 3, 3)
    else:
        g.halo(24, 28, 7, "#ff9c50", 100)
        g.stroke([(27, 9), (24, 14), (28, 18), (25, 22)], "#46581a", smooth=False)
        if p:
            eyes(g, 21, 27, "#ff6c3c", 5, 2, 1, None)
    return g.image()


def critter_hatchling(p):
    """All jaws and a scrap of shell."""
    g, s = fig(), (0, 1.6, -1.6, 0)[p]
    t = -5 if p == 3 else 0
    g.shadow_on_floor(24, 45.4, 14, 1.8, 110)
    for x, d in ((15, 1), (20, -1), (27, 1), (32, -1)):
        g.part(g.limb([(x, 37 + t), (x + (x - 23) * .4, 37 + t), (x + (x - 23) * .5 + s * d, 45)], [4, 3.4, .9], smooth=False), CRITTER, "round", bias=-.2)
    g.part(g.limb([(13, 33 + t), (6, 31 + t), (4, 25 + t)], [6, 4, 1]), CRITTER, "round", bias=-.1)
    g.part(g.poly([(9, 32 + t), (13, 22 + t), (24, 17 + t), (35, 20 + t), (40, 29 + t), (35, 38 + t), (17, 40 + t)], smooth=True), CRITTER, "round", bias=.1)
    g.part(g.poly([(12, 24 + t), (15, 17 + t), (24, 13 + t), (32, 16 + t), (34, 21 + t), (30, 19 + t), (27, 23 + t), (23, 19 + t), (19, 24 + t), (16, 21 + t)]), EGG, "bevel", bevel=2.2, bias=.4)
    for ex in (24, 32):
        g.part(g.ell(ex, 26 + t, 3, 3.2), DARK, "flat", bias=-1); lit(g, ex - 1, 25 + t, "#ff6c3c", 3, 2)
    mouth(g, 30, 34 + t, 17, 6 + 5 * (p == 3), 5)
    for d in (0, 1):
        spike(g, 22 + d * 15, 36 + t, 150 + d * 40, 6, 3, BONE)
    return g.image()


def critter_skitterer(p):
    g = fig(); g.shadow_on_floor(24, 45.4, 17, 1.8, 100)
    spider(g, 24, 33, 1.05, p, CRITTER, CRITTER, "#ff6c3c", CRIMSON, BONE)
    return g.image()


# ---- the Ironsmith's work: weapons that swing themselves

HOT = ramp("#2c0804", "#7c1c08", "#d04c10", "#fc9428", "#ffdc74", "#ffffff")


def _forged(p, draw):
    g, t = fig(), (0, -2, 1, 0)[p]
    P = along(22 + (p == 3) * 2, 27 + t, (32, 28, 36, 62)[p])
    draw(g, P, p)
    return g.image()


def _grip(g, P, u0, u1):
    g.part(g.limb([P(u0, 0), P(u1, 0)], 3.4, smooth=False), IRON, "round", bias=.1)
    n = int((u1 - u0) / 4)
    for k in range(n):
        g.stroke([P(u0 + 2 + k * 4, -1.4), P(u0 + 3 + k * 4, 1)], "#fc9428", smooth=False)


def _embers(g, P, p, u):
    for k in range(3):
        a, b = P(u - k * 5, (-1) ** k * 6)
        flame(g, a, b + 2, 8 + (p == 3) * 3, 5, p + k, FIRE, 1, .2)


def forged_sword(p):
    def draw(g, P, p):
        _embers(g, P, p, 16)
        g.part(g.poly([P(0, -4.6), P(16, -4), P(21, -5.4), P(27, 0), P(21, 5.4), P(16, 4), P(0, 4.6)]), IRON, "bevel", bevel=2.2, bias=.5)
        g.part(g.poly([P(1, -1.6), P(21, -1.4), P(24, 0), P(21, 1.4), P(1, 1.6)]), HOT, "bevel", bevel=1, bias=.7, shadow=False)
        g.part(g.poly([P(-2, -10), P(2, -8), P(1.6, 0), P(2, 8), P(-2, 10), P(-3, 0)]), IRON, "bevel", bevel=1.6, bias=.3)
        g.part(g.ell(*P(0, 0), 3.4), FIRE, "round", bias=.6); lit(g, *P(0, 0), "#6c1004", 1, 2, None)
        _grip(g, P, -13, -3); g.part(g.ell(*P(-14.4, 0), 3), HOT, "round", bias=.1)
    return _forged(p, draw)


def forged_axe(p):
    def draw(g, P, p):
        _embers(g, P, p, 18); _grip(g, P, -18, 19)
        for d in (-1, 1):
            k = 1 if d > 0 else .7
            g.part(g.poly([P(6, d * 1.6), P(4, d * 7 * k), P(1, d * 14 * k), P(11, d * 16 * k), P(20, d * 13 * k), P(16, d * 6 * k), P(15, d * 1.6)]), IRON, "bevel", bevel=2.6, bias=.5)
            g.stroke([P(2, d * 13.4 * k), P(11, d * 15.4 * k), P(19, d * 12.6 * k)], "#ffdc74", smooth=True); g.stroke([P(3, d * 12.4 * k), P(11, d * 14 * k), P(18, d * 11.6 * k)], "#fc9428", smooth=True)
        g.part(g.poly([P(4, -3.4), P(17, -3.4), P(17, 3.4), P(4, 3.4)]), IRON, "bevel", bevel=1.4, bias=.2); g.part(g.ell(*P(10.6, 0), 2.8), FIRE, "round", bias=.6); lit(g, *P(10.6, 0), "#6c1004", 1, 2, None)
        g.part(g.poly([P(17, -2), P(24, 0), P(17, 2)]), HOT, "bevel", bevel=1.1, bias=.6)
    return _forged(p, draw)


def forged_spear(p):
    def draw(g, P, p):
        _embers(g, P, p, 17); _grip(g, P, -25, 12)
        for d in (-1, 1):
            g.part(g.poly([P(8, d * 1), P(4, d * 7), P(10, d * 6), P(13, d * 2)]), IRON, "bevel", bevel=1.4, bias=.3)
        g.part(g.poly([P(9, 0), P(13, -5.4), P(28, 0), P(13, 5.4)]), IRON, "bevel", bevel=2, bias=.6)
        g.part(g.poly([P(12, 0), P(14.6, -2), P(25, 0), P(14.6, 2)]), HOT, "bevel", bevel=1, bias=.7, shadow=False)
        g.part(g.ell(*P(8.6, 0), 3), FIRE, "round", bias=.6); lit(g, *P(8.6, 0), "#6c1004", 1, 2, None)
        g.part(g.poly([P(-24, -2), P(-29, 0), P(-24, 2)]), HOT, "bevel", bevel=1)
    return _forged(p, draw)


SPRITES = {
    "R2 Tavern Brawler": tavern_brawler, "R2 Tavern Cutlass": tavern_cutlass, "R2 Pack Wolf": pack_wolf,
    "R2 Smuggled Tiger": smuggled_tiger, "R2 Smuggled Basilisk": smuggled_basilisk, "R2 Smuggled Unicorn": smuggled_unicorn, "R2 Smuggled Parrot": smuggled_parrot,
    "R2 Rebel Engineer": rebel_engineer, "R2 Rebel Sharpshooter": rebel_sharpshooter, "R2 Rebel Brawler": rebel_brawler,
    "R2 Critter Egg": critter_egg, "R2 Critter Hatchling": critter_hatchling, "R2 Critter Skitterer": critter_skitterer,
    "R2 Forged Sword": forged_sword, "R2 Forged Axe": forged_axe, "R2 Forged Spear": forged_spear,
}
