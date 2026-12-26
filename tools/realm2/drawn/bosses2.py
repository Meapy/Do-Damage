"""The bosses of the next five lands at 80x80, two a land: the Sunken Tombs, the Bonefields, the Jade
Garden, the Dragon's Roost and the Fallen Kingdom."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .lands2 import EMBER, JADE, LAPIS, LINEN, ROBE, SCALE, SOULFIRE, drake_head, skull

SUNFIRE = ramp("#5c1c04", "#b04c08", "#ec8c14", "#ffc43c", "#fff094", "#ffffff")


# ---- the Sunken Tombs

def pharaoh(p):
    """The Tomb Pharaoh: gold and lapis over linen, crook in one hand, flail in the other, a sun risen
    behind his head."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 24, 1.04, 4)
    x, y, l = b.hx, b.hy, b.lean
    for k in range(16):     # the sun behind him
        P = along(x, y, k * 22.5 + p * 5); g.part(g.poly([P(10, -2), P(16.4 if k % 2 else 13.6, 0), P(10, 2)]), SUNFIRE, "bevel", bevel=.9, bias=.2 - .4 * (k % 2))
    g.part(g.ell(x, y, 12.4), SUNFIRE, "round", bias=-.2); g.part(g.ring(x, y, 12, 1.6), GOLD, "round", bias=.4)
    b.robe(LINEN, 6.6, 9, 44.4, .1)
    for d in (-1, 1):
        g.part(g.poly([(b.cx + d * 4.4 - 2.4, 43), (b.cx + d * 4.4 + 2.4, 43), (b.cx + d * 4.4 + 4, 45.6), (b.cx + d * 4.4 - 2.6, 45.6)]), GOLD, "bevel", bevel=1)
    g.part(g.poly([(b.cx - 3, 30), (b.cx + 3.4, 30), (b.cx + 4.4 + b.s * .4, 43.4), (b.cx - 3.6 + b.s * .4, 43.4)]), LAPIS, "bevel", bevel=1.4)
    for k in range(4):
        g.part(g.poly([(b.cx - 3.2, 32.4 + k * 2.8), (b.cx + 3.8, 32.4 + k * 2.8), (b.cx + 3.8, 33.6 + k * 2.8), (b.cx - 3.2, 33.6 + k * 2.8)]), GOLD, "flat", bias=.6, line=False, shadow=False)
    b.belt(GOLD, RED, y=30, w=6.4)
    g.part(g.poly([(b.cx - 9.6 + l, b.sy - 3.4), (b.cx + 9.6 + l, b.sy - 3.4), (b.cx + 8 + l, b.sy + 3), (b.cx + l, b.sy + 8), (b.cx - 8 + l, b.sy + 3)]), GOLD, "bevel", bevel=1.6, bias=.1)
    for q, c in ((1.4, "#2458c8"), (3.8, "#dc3c34")):
        g.stroke([(b.cx - 8 + q + l, b.sy - 1), (b.cx - 6 + q * .6 + l, b.sy + 2.4 - q * .4), (b.cx + l, b.sy + 6.6 - q), (b.cx + 6 - q * .6 + l, b.sy + 2.4 - q * .4), (b.cx + 8 - q + l, b.sy - 1)], c, smooth=False)
    # the nemes
    g.part(g.poly([(x - 9.4, y + 10), (x - 9, y - 1), (x - 5.4, y - 7.6), (x, y - 9.4), (x + 5.8, y - 7.6), (x + 9.4, y - 1), (x + 9.8, y + 10), (x + 5, y + 10.6), (x + 4, y + 4), (x - 4, y + 4), (x - 4.6, y + 10.6)]), GOLD, "bevel", bevel=2, bias=.1)
    for k in range(5):
        for d in (-1, 1):
            g.part(g.poly([(x + d * 5, y - 3 + k * 2.7), (x + d * 9.2, y - 2.4 + k * 2.7), (x + d * 9.2, y - 1.2 + k * 2.7), (x + d * 5, y - 1.8 + k * 2.7)]), LAPIS, "flat", bias=.5, line=False, shadow=False)
    g.part(g.poly([(x - 4.6, y - 4), (x + 5.4, y - 4), (x + 5.2, y + 3.6), (x + 2, y + 7), (x - 1.4, y + 7), (x - 4.4, y + 3.6)]), GOLD, "round", bias=.9)
    g.part(g.poly([(x - 5, y - 5.6), (x + 5.8, y - 5.6), (x + 5.8, y - 3.6), (x - 5, y - 3.6)]), LAPIS, "bevel", bevel=.8, bias=.2)
    for q in (-3, 2.2):
        g.stroke([(x + q - .8, y - 1.6), (x + q + 2.4, y - 1.6)], "#0a0810", smooth=False); lit(g, x + q, y - .8, "#5cf4ff", 2, 2); g.px(x + q + (-1.6 if q < 0 else 3), y + .4, "#142c80")
    g.stroke([(x - 1, y + 4), (x + 2, y + 4)], "#744610", smooth=False)
    g.part(g.limb([(x + .6, y + 6.4), (x + 1, y + 11.6)], [2.4, 1.6], smooth=False), LAPIS, "round", bias=.2)
    g.part(g.limb([(x + .4, y - 6), (x - .4, y - 11), (x + 2.4, y - 13.4), (x + 4.6, y - 11.4)], [2.4, 3.4, 2.8, 1]), GOLD, "round", bias=.4); g.px(x + 3, y - 12.6, "#dc3c34")
    # the crook, and the flail
    h = b.at(-1, -3, 10); P = along(*h, -8)
    g.part(g.limb([P(-9, 0), P(12, 0), P(17, -1.6), P(18, -5.4), P(14.6, -7), P(12.6, -4.8)], [2, 2, 2.2, 2.2, 2, 1.2], smooth=False), GOLD, "round", bias=.2)
    for q in (-7, -3, 3, 7, 11):
        g.part(g.limb([P(q, -1), P(q + .6, 1)], 1.6, smooth=False), LAPIS, "flat", bias=.4, line=False, shadow=False)
    b.arm(-1, LINEN, h, BRONZE, 4.6)
    if wide:
        h = (b.cx + 18, b.sy - 1); P = along(*h, 62)
        g.part(g.limb([P(-5, 0), P(9, 0)], 2.2, smooth=False), GOLD, "round", bias=.2); a, c = P(9, 0)
        for k, (ex, ey) in enumerate(((88, 11), (91, 21), (86, 31))):
            pts = [(a, c), ((a * 2 + ex) / 3, c + (ey - c) * .5 - 2), ((a + ex * 2) / 3, c + (ey - c) * .8), (ex, ey)]
            g.part(g.limb(pts, 1.6), GOLD, "round", bias=.2)
            for u in range(1, 4):
                g.part(g.ell(*pts[u], 2.4 + u * .6), (LAPIS, RED, LAPIS)[k] if u < 3 else GOLD, "round", bias=.4)
    else:
        h = b.at(1, 4, 9); P = along(*h, 14)
        g.part(g.limb([P(-6, 0), P(12, 0)], 2.2, smooth=False), GOLD, "round", bias=.2)
        for k in range(3):
            q = P(12, 0); e = (q[0] + 1 + k * 1.8 - b.s * .3, q[1] + 11 - k * 1.4)
            g.part(g.limb([q, (q[0] + 2 + k * 1.4, q[1] + 3), e], 1.2), LAPIS if k % 2 else RED, "round", bias=.4); g.part(g.ell(*e, 1.3, 1.9), GOLD, "round", bias=.4)
    b.arm(1, LINEN, h, BRONZE, 4.6)
    for d in (-1, 1):
        e = (b.cx + d * 9.4 + l, b.sy + 4); g.part(g.ell(*e, 2.6, 1.6), GOLD, "round", bias=.3 - .3 * (d < 0))
    return g.image()


CARAPACE = ramp("#1c0c04", "#583008", "#9c6412", "#dca02c", "#fcd870", "#fff8d0")


def scourge(p):
    """A scorpion the size of a chapel, its sting a lamp over its back."""
    wide = p == 3
    g, s = big(wide), (0, 1.4, -1.4, 0)[p]
    g.shadow_on_floor(23, 45.4, 20, 2, 120)
    for k in range(4):     # far legs
        x = 13 + k * 5.4; q = s * (1 if k % 2 else -1)
        g.part(g.limb([(x, 33), (x - 3 + k * 1.4, 28), (x - 6 + k * 3 + q, 43)], [3, 2.6, .8], smooth=False), CARAPACE, "round", bias=-.9)
    # the tail, bead by bead, over its back
    tail = [(7, 32), (3.6, 26.6), (3.4, 20), (6, 13.6), (11.6, 9), (18.4, 7.6)] if not wide else [(7, 32), (4, 26), (5, 19), (10, 13), (17.4, 9.4), (26, 8.6), (34, 10)]
    for i, (x, y) in enumerate(tail):
        r = 5.4 - i * .36
        g.part(g.ell(x, y, r, r * .92), CARAPACE, "round", bias=-.1 + .1 * i)
        if i:
            a = tail[i - 1]; P = along((x + a[0]) / 2, (y + a[1]) / 2, math.degrees(math.atan2(x - a[0], a[1] - y)))
            g.part(g.limb([P(0, -r * .7), P(.8, 0), P(0, r * .7)], 1.4), BRONZE, "round", bias=.7, shadow=False)
    ex, ey = tail[-1]
    if wide:
        g.halo(50, 17, 12, "#b4ff5c", 140)
        g.part(g.poly([(ex + 1, ey - 5), (ex + 9, ey - 4), (ex + 12, ey + 2), (ex + 6, ey + 5), (ex, ey + 4)], smooth=True), LEAF, "round", bias=.8); g.part(g.limb([(ex + 9, ey), (ex + 18, ey + 4), (ex + 24, ey + 14)], [6, 4, .8]), DARK, "round", bias=.8)
        for q in ((62, 28, 2.4), (59, 34, 1.7), (66, 35, 1.4)):
            g.part(g.ell(*q), LEAF, "round", bias=1)
    else:
        g.halo(ex + 7, ey + 1, 9, "#b4ff5c", 140)
        g.part(g.ell(ex + 6, ey + .4, 4.8, 4.2), LEAF, "round", bias=.8); g.part(g.limb([(ex + 8.6, ey + 1), (ex + 13, ey + 3), (ex + 13, ey + 9)], [3.8, 3, .7]), DARK, "round", bias=.8)
    # the body, plate over plate
    for k in range(6):
        x = 9 + k * 4.4; y = 33.4 - math.sin((k + 1) / 7 * 3.14) * 2.6
        g.part(g.ell(x, y, 5.6, 6.8), CARAPACE, "round", bias=.1); g.part(g.limb([(x + 2, y - 5.4), (x + 4, y), (x + 2.4, y + 5)], 1), BRONZE, "round", bias=1, line=False, shadow=False)
        g.part(g.ell(x - .4, y - 4.6, 1.2, .9), RED, "round", bias=.6, line=False, shadow=False)
    for k in range(4):     # near legs
        x = 14 + k * 5; q = -s * (1 if k % 2 else -1)
        g.part(g.limb([(x, 36), (x - 3.4 + k * 1.8, 34), (x - 6.4 + k * 3.6 + q, 45.4)], [3.4, 3, .9], smooth=False), CARAPACE, "round", bias=.2)
    g.part(g.poly([(27, 28), (33, 25.6), (39, 28.6), (40, 34), (35, 39), (28, 38)], smooth=True), CARAPACE, "round", bias=.5)
    for q, w in (((34, 29), 3), ((37.6, 30.4), 2), ((31, 28.6), 1)):
        lit(g, *q, "#ff4c28", w, 2 if w > 1 else 1)
    for d in (-1, 1):
        spike(g, 37 + d * 1.6, 36.4, 150 + d * 22, 4.6, 2.2, BONE, .2)

    def pincer(x, y, k, deg, o, bias):
        P = along(x, y, deg); q = lambda a, c: P(a * k, c * k)  # noqa: E731
        g.part(g.ell(*q(4, 0), 5.4 * k, 4.4 * k, deg - 90), CARAPACE, "round", bias=bias)
        g.part(g.limb([q(6, -3), q(11, -4.6 - o), q(15.4, -1 - o * .6)], [4.4 * k, 3.4 * k, .8]), CARAPACE, "round", bias=bias + .2); g.part(g.limb([q(6.6, 2.4), q(11, 3.4 + o * .5), q(14.4, .8 + o * .4)], [3.4 * k, 2.6 * k, .8]), CARAPACE, "round", bias=bias - .3)
        g.crease([q(1.4, -1.4), q(5, -2.6)], 1); g.part(g.ell(*q(3.4, .4), 1.2 * k), RED, "round", bias=.7, line=False, shadow=False)
    if wide:
        g.part(g.limb([(35, 34), (42, 37), (48, 34)], [4.4, 4.2, 4]), CARAPACE, "round", bias=-.2); pincer(48, 34, 1.25, 84, 2.6, -.1)
        g.part(g.limb([(33, 37), (40, 42), (46, 41)], [4.4, 4.2, 4]), CARAPACE, "round", bias=.1); pincer(46, 41, 1, 100, 1.4, .2)
    else:
        g.part(g.limb([(35, 32), (41, 31), (40, 26)], [4.4, 4, 3.6]), CARAPACE, "round", bias=-.4); pincer(40, 26, .8, 14, 1.4, -.2)
        g.part(g.limb([(33, 37), (38, 41), (41, 37.4)], [4.6, 4.4, 4]), CARAPACE, "round", bias=.2); pincer(38.4, 38.4, .72, 78, 1.6 + (p == 1), .2)
    return g.image()


# ---- the Bonefields

def shrine_keeper(p):
    """The keeper of the Skull Shrine: an ox's skull for a head, red robes hung with charms, a staff with
    a burning skull of its own."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23, 1.14, 5)
    b.robe(CRIMSON, 7.4, 13.4, 45.4, 0, True)
    l, s = b.lean, b.s
    g.part(g.poly([(b.cx - 3.4 + l, b.sy), (b.cx + 4 + l, b.sy), (b.cx + 5 + s * .5, 42), (b.cx + 1 + s * .5, 45), (b.cx - 4 + s * .5, 42)]), ROBE, "bevel", bevel=1.4, bias=.1)
    for k in range(3):
        g.stroke([(b.cx - 1.6 + s * .3, 32 + k * 4), (b.cx + .6 + s * .3, 34 + k * 4), (b.cx + 2.8 + s * .3, 32 + k * 4)], "#ff8064", smooth=False)
    g.part(g.limb([(b.cx - 8, 30), (b.cx, 32.4), (b.cx + 8, 30)], 2), WOOD, "round", bias=.3)
    for k, (q, yy) in enumerate(((-6.4, 32.6), (-2.6, 34), (3, 34), (7, 32.4))):     # charms on his belt
        w = s * .3
        if k % 2:
            skull(g, b.cx + q + w, yy + 1.4, .36)
        else:
            spike(g, b.cx + q + w, yy, 178, 5, 2.2, BONE, .3)
    g.part(g.poly([(b.cx - 11 + l, b.sy + 1), (b.cx - 7 + l, b.sy - 6), (b.cx + 7 + l, b.sy - 6), (b.cx + 11 + l, b.sy + 1), (b.cx + 5 + l, b.sy + 5), (b.cx + l, b.sy + 7), (b.cx - 5 + l, b.sy + 5)]), LEATHER, "bevel", bevel=1.8, bias=0)
    for a in (-60, -30, 30, 60):     # a mantle of ribs
        P = along(b.cx + l, b.sy - 4, 180 + a); spike(g, *P(6, 0), 180 + a * .5, 6, 2.4, BONE, .2, a * .03)
    x, y = b.hx + 1, b.hy - 1
    for d in (-1, 1):     # the horns, wide as a door
        g.part(g.limb([(x + d * 4, y - 4), (x + d * 11, y - 4.4), (x + d * 16.4, y - 8), (x + d * 18, y - 14)], [4.6, 4.2, 3, .7]), BONE, "round", bias=.2 - .4 * (d > 0))
        for q in ((7, -4.4), (10, -4.6), (13.4, -6)):
            g.stroke([(x + d * q[0], y + q[1] - 1.6), (x + d * q[0], y + q[1] + 1.4)], "#72624e", smooth=False)
        g.part(g.limb([(x + d * 14, y - 5.4), (x + d * 14.4, y + 1)], [1.2, 1], smooth=False), GOLD, "round"); g.part(g.ell(x + d * 14.4, y + 2.4, 1.5, 1.8), RED, "round", bias=.5)
    g.part(g.poly([(x - 6, y - 5), (x - 2, y - 7.6), (x + 3, y - 7.6), (x + 7, y - 5), (x + 6, y + 1), (x + 4, y + 5), (x + 3.4, y + 11), (x - 2, y + 11), (x - 3, y + 5), (x - 5, y + 1)]), BONE, "round", bias=.5, gain=1.15)
    for q in (-3.4, 4):
        g.part(g.poly([(x + q - 1.8, y - 2.4), (x + q + 2, y - 2.6), (x + q + 1.4, y + 1.6), (x + q - 1, y + 1.4)]), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, x + q - .8, y - 1.2, "#ff5c28", 2, 2)
    g.dots([(x - .6, y + 7.6), (x - .6, y + 8.6), (x + 2, y + 7.6), (x + 2, y + 8.6)], INK); g.crease([(x + .6, y - 6), (x + .8, y + 5)], -1, smooth=False)
    star(g, x + .6, y - 4.6, 2.4, RED, 0, .4)
    # the staff
    if wide:
        P = along(46, 26, 80); g.part(g.limb([P(-26, 0), P(20, 0)], 2.4, smooth=False), WOOD, "round", bias=.2); c = P(26, 0)
        g.halo(c[0] + 6, c[1], 15, "#ff7c28", 150)
        for k, (dx, h, w) in enumerate(((13, 4, 11), (8, 9, 12), (3, 13, 13))):
            g.part(g.poly([(c[0] - 6, c[1] - w * .6), (c[0] + dx, c[1] - w * .62), (c[0] + 24 - k * 4, c[1] - 3 + k * 2), (c[0] + dx + 2, c[1] + 1), (c[0] + 21 - k * 4, c[1] + 6), (c[0] + dx - 3, c[1] + w * .62), (c[0] - 6, c[1] + w * .5)], smooth=True), FIRE, "round", bias=-.8 + k * .7, line=k == 0, shadow=False)
        skull(g, *c, 1.06, jaw=2.4)
    else:
        P = along(b.cx + 16.6, 26, 3); g.part(g.limb([P(-19, 0), P(12, 0)], 2.4, smooth=False), WOOD, "round", bias=.2); c = P(15, 0)
        g.halo(*c, 10, "#ff7c28", 150); flame(g, c[0] + .4, c[1] + 2, 12, 11, p, FIRE, 3); skull(g, *c, .62)
    for q in (7, 9.4):
        g.part(g.limb([P(q, -1.6), P(q, 1.6)], 1.4, smooth=False), RED, "flat", bias=.5)
    b.arm(1, CRIMSON, P(0, 0), BONE, 5.4); b.arm(-1, CRIMSON, b.at(-1, -3, 11), BONE, 5.4)
    return g.image()


def marrow_fiend(p):
    """A hound of other things' bones: ribs with a red heart in them, scythes for forelegs."""
    wide = p == 3
    g, s, t = big(wide), (0, 2, -2, 0)[p], (0, -.8, 0, 0)[p]
    g.shadow_on_floor(23, 45.4, 19, 2, 110)

    def bone(a, c, w, b=.2, knob=1.25):
        g.part(g.limb([a, ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2), c], [w, w * .7, w], smooth=False), BONE, "round", bias=b)
        for q in (a, c):
            g.part(g.ell(*q, w * knob * .6), BONE, "round", bias=b + .2)

    def scythe(x, y, deg, k, b):
        P = along(x, y, deg); g.part(g.poly([P(0, -2 * k), P(8 * k, -3.6 * k), P(16 * k, -1 * k), P(22 * k, 5 * k), P(14 * k, 2.6 * k), P(6 * k, 1.4 * k), P(0, 2 * k)], smooth=False), BONE, "bevel", bevel=1.6 * k, bias=b)
        g.crease([P(2 * k, -.4 * k), P(9 * k, -1 * k), P(17 * k, 2 * k)], -1); g.crease([P(2 * k, -1.4 * k), P(9 * k, -2.2 * k), P(16 * k, .4 * k)], 1)
        for u in range(3, 15, 3):     # its edge, notched by use
            g.crease([P(u * k, 1.4 * k), P((u + .6) * k, .2 * k)], -2, smooth=False)
        g.part(g.ell(*P(1 * k, 0), 2.6 * k), BONE, "round", bias=b + .3)
    # tail, far legs
    pts = [(8, 24), (3.4, 20), (2.4, 13.4), (6, 7.4)]
    for i in range(3):
        bone(pts[i], pts[i + 1], 2.8 - i * .5, -.1)
    spike(g, 6, 8, 40, 6, 2.6, BONE, .4)
    bone((13, 27 + t), (18 - s, 34), 3, -.7); bone((18 - s, 34), (14 - s, 43), 2.6, -.7)
    if not wide:
        bone((32, 27 + t), (37 + s, 22 + t), 3, -.6); scythe(37 + s, 22 + t, 168, .98, -.4)
    # the ribs, and what's alight in them
    g.part(g.poly([(13, 22 + t), (30, 21 + t), (33, 30 + t), (26, 36 + t), (17, 34 + t)], smooth=True), CRIMSON, "round", bias=-1.4)
    g.halo(24, 28 + t, 9, "#ff3c28", 150)
    r = 4.4 + .8 * (p % 2) + 1 * wide
    g.part(g.ell(24, 28.4 + t, r, r * .94), RED, "round", bias=.8); g.dots([(22, 26 + t), (23, 26 + t)], "#ffffff")
    for k in range(5):
        x = 14.4 + k * 4
        g.part(g.limb([(x, 21 + t), (x + 4.4, 26 + t), (x + 2.4, 34.6 + t - abs(k - 2.4))], [2.4, 2.2, 1]), BONE, "round", bias=.2)
    for k in range(9):     # the spine
        x = 8 + k * 3.3; y = 21.6 - math.sin(k / 8 * 3.1) * 2.4 + t
        P = along(x, y, -20 + k * 5); g.part(g.poly([P(1, -1.6), P(6.6, -.6), P(1, 1.6)]), BONE, "bevel", bevel=.9, bias=-.1); g.part(g.ell(x, y, 2.4, 2), BONE, "round", bias=.4)
    g.part(g.poly([(6, 22 + t), (12, 20.4 + t), (14.4, 25 + t), (11, 30 + t), (6, 28 + t)], smooth=True), BONE, "round", bias=0); g.part(g.ell(10, 25 + t, 1.8), DARK, "flat", bias=-1, line=False, shadow=False)
    bone((9.4, 28 + t), (14 + s, 35), 3.6, .3); bone((14 + s, 35), (8 + s, 42.6), 3, .3)
    for q in (0, 2.4, 4.8):
        spike(g, 8 + s + q, 43, 112, 4.4, 1.9, BONE, .4)
    g.part(g.poly([(30, 21 + t), (36, 20 + t), (36, 26 + t), (31, 30 + t)], smooth=True), BONE, "round", bias=.1)
    if wide:
        bone((34, 24), (45, 13), 3.6, .1); scythe(45, 13, 104, 1.6, .2)
        bone((33, 27), (43, 32), 3.6, .3); scythe(43, 32, 96, 1.36, .4)
    else:
        bone((33.4, 26 + t), (40 - s, 28 + t), 3.6, .3); scythe(40 - s, 28 + t, 176, .84, .5)
    # the skull: a wolf's, horned
    hx, hy = (38, 15) if not wide else (39, 19)
    bone((33, 21 + t), (hx - 4, hy + 2 + t), 3.4, .1)
    o = 4 if wide else 1.6
    for a in (-52, -28):
        P = along(hx - 2, hy - 3 + t, a); g.part(g.limb([P(0, 0), P(7, -1), P(11, 2)], [2.8, 2, .7]), BONE, "round", bias=-.1)
    g.part(g.poly([(hx - 1, hy + 3 + t), (hx + 6.4, hy + 3 + o + t), (hx + 7.6, hy + 4.6 + o + t), (hx - 1, hy + 6 + o * .4 + t)]), BONE, "bevel", bevel=.9, bias=-.3)
    g.part(g.poly([(hx - 5, hy - 1 + t), (hx - 2.6, hy - 5 + t), (hx + 2.4, hy - 4.6 + t), (hx + 5, hy - 1.4 + t), (hx + 9.4, hy - .4 + t), (hx + 9, hy + 2.6 + t), (hx + 2, hy + 3 + t), (hx - 3.4, hy + 4 + t)]), BONE, "round", bias=.6, gain=1.1)
    g.part(g.ell(hx + .8, hy - 1 + t, 2.2, 1.8), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, hx + .4, hy - 1.4 + t, "#ff4c28", 2, 2); g.px(hx + 8, hy + t, INK)
    for q in (3, 5, 7):
        g.part(g.poly([(hx + q - .9, hy + 2.4 + t), (hx + q + .9, hy + 2.4 + t), (hx + q, hy + 5 + t)]), WHITE, "flat", bias=0, shadow=False)
    return g.image()


# ---- the Jade Garden

ONI = ramp("#300608", "#80160e", "#c83420", "#f46844", "#ffa884", "#ffe0cc")
OSTEEL = ramp("#06080e", "#1c2230", "#38425a", "#5c6a86", "#94a4bc", "#dce6f0")


def oni(p):
    """An oni in a tiger's skin, a studded iron club on his shoulder."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23.4, 1.36, 4.6)

    def club(P, u0, u1, w0, w1):
        g.part(g.limb([P(-4, 0), P(u0 + 2, 0)], 2.6, smooth=False), LEATHER, "round", bias=.2); g.part(g.ell(*P(-5, 0), 2.2), GOLD, "round", bias=.2)
        g.part(g.poly([P(u0, -w0 / 2), P(u1 - 1.6, -w1 / 2), P(u1, -w1 * .3), P(u1, w1 * .3), P(u1 - 1.6, w1 / 2), P(u0, w0 / 2)]), OSTEEL, "round", bias=.2)
        n = int((u1 - u0) / 4.4)
        for k in range(n):
            u = u0 + 2.6 + k * 4.4; w = w0 + (w1 - w0) * (u - u0) / (u1 - u0)
            for v in (-w * .5, 0, w * .5):
                g.part(g.ell(*P(u + (2 if v == 0 else 0), v), 1.35), GOLD, "round", bias=.5)
    if not wide:
        C = along(b.cx - 15, 25 + b.t, -12); club(C, 2, 23, 5, 8.6)
    b.legs(ONI, None, 6)
    for d in (-1, 1):
        x = b.cx + d * 6 + (b.s if d < 0 else -b.s * .8)
        for c in (1, 3.4):
            spike(g, x + c, 44.6, 104, 2.6, 1.7, BONE, .4)
        g.part(g.poly([(x - 3, 38.6), (x + 3, 38.6), (x + 3, 41), (x - 3, 41)]), GOLD, "bevel", bevel=.8)
    b.torso(ONI, 8, 6, .1, 6, "round")
    l = b.lean
    g.crease([(b.cx - 8 + l, b.sy + 5), (b.cx - 3 + l, b.sy + 7), (b.cx + l, b.sy + 4), (b.cx + 3 + l, b.sy + 7), (b.cx + 8 + l, b.sy + 5)], -1, smooth=False); g.crease([(b.cx + l, b.sy), (b.cx, b.hip - 3)], -1, smooth=False); g.crease([(b.cx - 4, b.sy + 11), (b.cx + 4, b.sy + 11)], -1, smooth=False)
    # the tiger
    g.part(g.poly([(b.cx - 9, 31), (b.cx + 9, 31), (b.cx + 11, 40), (b.cx + 6, 38), (b.cx + 2, 42), (b.cx - 3, 38.6), (b.cx - 7, 41), (b.cx - 11, 38.6)]), YELLOW, "bevel", bevel=1.6, bias=.1)
    for q in ((-7, 33), (-3, 35), (1.4, 34), (5, 33), (8, 35), (-8, 37), (2, 38.6), (5.4, 36.4)):
        g.part(g.poly([(b.cx + q[0] - 1.2, q[1]), (b.cx + q[0] + 1.6, q[1] - .4), (b.cx + q[0] + .4, q[1] + 2.6)]), DARK, "flat", bias=0, line=False, shadow=False)
    g.part(g.limb([(b.cx - 9, 31), (b.cx, 32.6), (b.cx + 9, 31)], 2.8), CLOTH, "round", bias=.2); g.part(g.ell(b.cx + 1, 33, 2.6, 2.2), CLOTH, "round", bias=.5)
    # a rosary of skulls and beads
    for k in range(7):
        a = math.radians(20 + k * 23.4); q = (b.cx + math.cos(a) * 8.6 + l, b.sy - 1 + math.sin(a) * 6.6)
        if k in (2, 4):
            skull(g, *q, .34)
        else:
            g.part(g.ell(*q, 1.7), JADE, "round", bias=.5)
    x, y = b.hx, b.hy
    for a, ln in ((-116, 11), (-88, 13), (-60, 13), (-34, 11), (34, 11), (60, 13), (88, 13), (116, 11)):     # the mane
        P = along(x, y, a + p * 2); g.part(g.poly([P(3, -4), P(ln * .7, -2.2), P(ln, .6), P(3, 4)]), WHITE, "bevel", bevel=1.4, bias=.1 - .4 * (a > 0))
    b.head(ONI, 7, 7.4)
    for d in (-1, 1):
        g.part(g.limb([(x + d * 3.8, y - 5), (x + d * 6.4, y - 10), (x + d * 5, y - 14.6)], [3.8, 3, .7]), GOLD, "round", bias=.4 - .3 * (d > 0)); g.crease([(x + d * 4, y - 7.4), (x + d * 7, y - 8)], -1, smooth=False)
        g.part(g.poly([(x + d * 1.2, y - 1.4), (x + d * 6.4, y - 5), (x + d * 7, y - 2.4), (x + d * 2, y + .4)]), WHITE, "bevel", bevel=.9, bias=.2)
    eyes(g, x - 3.6, y - .6, "#ffe84c", 5.4, 3, 2)
    g.part(g.ell(x + .8, y + 2.4, 2.4, 1.5), ONI, "round", bias=.8)
    o = 2 * wide
    mouth(g, x + .6, y + 5.4 + o * .3, 10, 3.6 + o, 5)
    for d in (-1, 1):
        g.part(g.limb([(x + .6 + d * 3.6, y + 7), (x + .6 + d * 4.6, y + 2.4)], [2, .7], smooth=False), BONE, "round", bias=.6)
    if wide:
        P = along(b.cx + 19, b.sy - 1, 96); club(P, 3, 46, 6, 15)
        b.arm(1, ONI, P(0, 0), ONI, 6); b.arm(-1, ONI, b.at(-1, -3, 10), ONI, 6)
    else:
        b.arm(-1, ONI, C(0, 0), ONI, 5.6, elbow=(b.cx - 13.6, b.sy + 6)); b.arm(1, ONI, b.at(1, 2.6, 11), ONI, 6)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 13.4 + l * .8, b.sy + 4.4, 3.4, 1.7, d * 20), GOLD, "round", bias=.2) if not (wide and d > 0) else None
    return g.image()


def jade_golem(p):
    """A temple guard carved from one piece of jade: a lion's mane, gold seams where it was mended, moss
    in every join and a little tree on its shoulder."""
    wide = p == 3
    g, s, t = big(wide), (0, 1.6, -1.6, 0)[p], (0, .8, 0, 0)[p]
    g.shadow_on_floor(24, 45.4, 19, 2, 120)

    def stone(pts, b=0.0, bv=2.6):
        g.part(g.poly(pts), JADE, "bevel", bevel=bv, bias=b)
    for d in (1, -1):
        x = 24 + d * 7.4 + (s if d < 0 else -s)
        stone([(x - 5.4, 32), (x + 5.4, 32), (x + 6, 41), (x - 6, 41)], -.1 - .4 * (d > 0)); stone([(x - 6.4, 40), (x + 6.4, 40), (x + 7.4, 45.6), (x - 7.4, 45.6)], .2 - .4 * (d > 0), 1.8)
        g.part(g.limb([(x - 5.6, 40), (x + 5.6, 40)], 1.2, smooth=False), GOLD, "round", bias=.4)
    # the tree on its shoulder
    g.part(g.limb([(39, 13 + t), (41, 7 + t), (38, 3.6 + t)], [2.4, 1.8, 1.2]), WOOD, "round", bias=.2); g.part(g.limb([(41, 8 + t), (44.6, 5.6 + t)], [1.4, 1], smooth=False), WOOD, "round")
    for x, y, rx in ((36.6, 3.4, 4.2), (42, 2.6, 4), (45, 6, 2.8)):
        g.part(g.ell(x, y + t, rx, rx * .6), LEAF, "round", bias=.2)
        g.px(x - 1, y + t - 1, "#e0ffb0")
    stone([(9, 14 + t), (16, 9 + t), (32, 9 + t), (39, 14 + t), (38, 25 + t), (33, 35 + t), (15, 35 + t), (10, 25 + t)], 0, 4)
    for q in ([(10, 24), (18, 27), (30, 27), (38, 24)], [(24, 27), (24, 35)]):
        g.crease([(x, y + t) for x, y in q], -1, smooth=False)
    g.part(g.poly([(14, 31 + t), (34, 31 + t), (33, 35 + t), (15, 35 + t)]), GOLD, "bevel", bevel=1.2, bias=-.1); g.part(g.ell(24, 33 + t, 2.8), RED, "round", bias=.4)
    for q in ([(13, 15), (15, 19), (12.6, 23), (15, 28)], [(34, 27), (32, 23), (35, 19)], [(29, 30), (27, 28)]):     # mended with gold
        g.stroke([(x, y + t) for x, y in q], "#ffd84c", smooth=False); g.stroke([(x + .6, y + t) for x, y in q], "#bc8420", smooth=False)
    for d in (-1, 1):     # arms
        if d > 0 and wide:
            g.part(g.limb([(36, 18), (46, 20), (57, 22)], [10, 9, 9]), JADE, "round", bias=-.1)
            g.part(g.limb([(52, 15.4), (52.6, 28)], 2.6, smooth=False), GOLD, "round", bias=.3)
            stone([(55, 12), (69, 11), (74, 16), (74, 29), (69, 34), (55, 32)], .3, 3)
            for y in (17, 22, 27.4):
                g.crease([(63, y), (74, y)], -1, smooth=False); g.crease([(63, y + 1), (73, y + 1)], 1, smooth=False)
            for k in range(3):
                g.part(g.ring(66, 22, 14 + k * 5, 2.4 - k * .4, a0=-36, a1=36), JADE, "round", bias=1.1, line=False)
            continue
        h = (24 + d * 18.6, 36 + t)
        g.part(g.limb([(24 + d * 14.4, 16 + t), (24 + d * 19.4, 25 + t), h], [9, 8, 7.4]), JADE, "round", bias=.1 - .4 * (d > 0))
        g.part(g.limb([(h[0] - 4, h[1] - 5), (h[0] + 4, h[1] - 5)], 2, smooth=False), GOLD, "round", bias=.2)
        stone([(h[0] - 5, h[1] - 4), (h[0] + 5, h[1] - 4), (h[0] + 5, h[1] + 4), (h[0] + 2, h[1] + 6), (h[0] - 3, h[1] + 6), (h[0] - 5, h[1] + 3)], .3 - .4 * (d > 0), 2)
        for q in (-1.8, 1.4):
            g.crease([(h[0] + q, h[1] + .6), (h[0] + q, h[1] + 5)], -1, smooth=False)
    for d in (-1, 1):
        g.part(g.ell(24 + d * 13.6, 13.4 + t, 6, 5), JADE, "round", bias=.4 - .4 * (d > 0)); g.part(g.ell(24 + d * 13.6 - 1, 9.4 + t, 4, 1.8), MOSS, "round", bias=.5)
    # the lion's head, its mane in curls
    x, y = 24, 11 + t
    for a in range(-150, 151, 30):
        P = along(x, y, a); q = P(9.8, 0)
        g.part(g.ell(*q, 4), JADE, "round", bias=.5 - .4 * (a > 30)); g.crease([(q[0] - 1.4, q[1]), (q[0], q[1] - 1), (q[0] + .8, q[1] + .6)], -2)
    g.part(g.poly([(x - 8, y - 5), (x + 8, y - 5), (x + 8.4, y + 3), (x + 5, y + 8.6), (x - 5, y + 8.6), (x - 8.4, y + 3)], smooth=True), JADE, "round", bias=.5)
    g.part(g.limb([(x - 7, y - 3.4), (x - 3.6, y - 4.4), (x - .8, y - 1.4)], [2.4, 2.6, 1.6]), GOLD, "round", bias=.2); g.part(g.limb([(x + 7, y - 3.4), (x + 3.6, y - 4.4), (x + .8, y - 1.4)], [2.4, 2.6, 1.6]), GOLD, "round", bias=0)
    lit(g, x - 5, y - 1, "#ffe84c", 3, 2); lit(g, x + 3, y - 1, "#ffe84c", 3, 2)
    g.part(g.ell(x, y + 2, 2.8, 1.8), JADE, "round", bias=.8)
    mouth(g, x, y + 5.4, 11, 3.6 + 1.6 * wide, 5)
    g.part(g.ell(x, y - 6.4, 2, 1.8), RED, "round", bias=.5)
    return g.image()


# ---- the Dragon's Roost

def matriarch(p):
    """The matriarch of the roost on the wing: crowned with horns, her belly lit from inside."""
    wide = p == 3
    g, t = big(wide), (0, -1.6, 1.6, 0)[p]
    up = (13, 17, 2, 15)[p]
    for d in (1, -1):
        batwing(g, 23 + d * 4, 21 + t, d, 19.6, up, CRIMSON, SCALE, 4, 19, -.2 - .4 * (d > 0))
    # her tail
    g.part(g.limb([(22, 31 + t), (17, 38 + t), (23, 43.4 + t * .5), (31, 42 + t), (34, 37 + t)], [9, 6.4, 4.6, 3, 1]), SCALE, "round", bias=0)
    g.part(g.poly([(32, 39 + t), (31, 34 + t), (35.4, 30 + t), (39.4, 35 + t), (35.4, 39 + t)]), EMBER, "bevel", bevel=1.3, bias=.2)
    for q in ((16.4, 36), (18, 41), (24, 45)):
        spike(g, q[0], q[1] + t * .8, -110 if q[0] < 20 else 170, 3, 2.2, EMBER, .3)
    for d in (1, -1):     # legs held up
        g.part(g.limb([(23 + d * 5, 30 + t), (23 + d * 8.4, 33 + t), (23 + d * 7.6, 37.4 + t)], [6.4, 4.6, 3.4]), SCALE, "round", bias=.2 - .4 * (d > 0))
        for q in (-24, 0, 24):
            spike(g, 23 + d * 7.6, 37.4 + t, 180 + q, 4.6, 1.8, BONE, .3)
    g.part(g.poly([(15, 20 + t), (20, 15 + t), (28, 15 + t), (32, 20 + t), (31, 29 + t), (24, 36 + t), (16.4, 29 + t)], smooth=True), SCALE, "round", bias=.1, gain=1.1)
    g.halo(24, 25 + t, 10, "#ffb43c", 110)
    g.part(g.poly([(20, 17 + t), (28, 17 + t), (29, 26 + t), (24, 33.6 + t), (19, 26 + t)]), SUNFIRE, "bevel", bevel=2.6, bias=.2)
    for y in (20, 23, 26, 29):
        g.crease([(19.4, y + t), (24, y + 1.4 + t), (28.6, y + t)], -1)
    for x, y in ((16.6, 22), (17.4, 26), (30.4, 23), (17.8, 18.4)):
        g.crease([(x - 1, y + t), (x, y + 1 + t), (x + 1, y + t)], -1, smooth=False)
    hx, hy = (24, 9.6 + t) if not wide else (27, 11)
    g.part(g.limb([(24, 18 + t), (22, 13 + t), (hx - 1, hy)], [9.4, 8, 7]), SCALE, "round", bias=.2)
    for a, ln in ((-88, 8), (-66, 10), (-44, 11), (-22, 9)):     # the crown
        P = along(hx - 2, hy - 1, a); g.part(g.limb([P(1, 0), P(ln * .6, -.8), P(ln, 1.4)], [3, 2.2, .7]), BONE, "round", bias=.1)
    drake_head(g, hx, hy, .98, 4.6 * wide, SCALE)
    if wide:
        for k, (w, m) in enumerate(((1, -.5), (.72, .4), (.4, 1.4))):
            g.part(g.poly([(41, 14), (54, 13 - 6 * w), (66, 16 - 10 * w), (78, 18 - 12 * w), (90 - k * 5, 16 - 9 * w), (86 - k * 5, 20), (94 - k * 6, 25), (86 - k * 5, 28 + 2 * w), (89 - k * 6, 24 + 13 * w), (76, 24 + 12 * w), (62, 21 + 9 * w), (50, 18 + 4 * w)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
    return g.image()


OBSIDIAN = ramp("#060408", "#18121c", "#302834", "#50444e", "#807076", "#c8b8b4")


def elder_drake(p):
    """The oldest drake, gone to obsidian: fire shows in every crack of him, and his back smokes."""
    wide = p == 3
    g, s, t = big(wide), (0, 1.8, -1.8, 0)[p], (0, .7, 0, 0)[p]
    g.shadow_on_floor(23, 45.4, 20, 2, 120)
    g.part(g.limb([(8, 29 + t), (2.6, 31 + t), (1.6, 38), (6, 43)], [8, 6, 4, 1]), OBSIDIAN, "round", bias=-.2)
    for x, d in ((14, -1), (32, 1)):
        g.part(g.limb([(x, 33 + t), (x + 1 + s * d, 43)], [8, 6]), OBSIDIAN, "round", bias=-.7); g.part(g.ell(x + 2 + s * d, 44, 4.6, 2), OBSIDIAN, "round", bias=-.6)
    for k, (x, y, a, ln) in enumerate(((5, 26, -44, 8), (9.4, 21, -30, 11), (15, 18, -16, 13), (21, 17, -6, 14.4), (27, 17.4, 4, 12), (32, 18, 14, 9))):     # shards of his back
        P = along(x, y + t, a)
        g.part(g.poly([P(-3, -3.6), P(ln * .6, -2.4), P(ln, .4), P(ln * .5, 2.8), P(-3, 3.6)]), OBSIDIAN, "bevel", bevel=1.5, bias=.3)
        g.stroke([P(0, .4), P(ln * .5, .6)], "#fc7c14" if k % 2 else "#ffbc34", smooth=False)
    g.part(g.poly([(4, 28 + t), (9, 20 + t), (20, 17 + t), (32, 18 + t), (37, 25 + t), (34, 36 + t), (22, 39 + t), (9, 37 + t)], smooth=True), OBSIDIAN, "round", bias=0, gain=1.1)
    g.part(g.poly([(12, 36 + t), (32, 34 + t), (33, 37 + t), (22, 40 + t), (12, 39 + t)]), EMBER, "bevel", bevel=1.4, bias=-.2)
    for q in ([(8, 26), (12, 28), (11, 32), (15, 35)], [(18, 20), (20, 25), (17, 29), (21, 33)], [(20, 25), (25, 26)], [(30, 20), (28, 24), (32, 28), (29, 33)], [(12, 28), (17, 29)]):     # the fire in him
        q = [(x, y + t) for x, y in q]
        g.stroke([(x + .7, y + .7) for x, y in q], "#a01c04", smooth=False); g.stroke(q, "#fc8c1c" if not wide else "#fff08c", smooth=False)
    for x, d in ((11.4, 1), (29, -1)):     # near legs
        xx = x + s * d
        g.part(g.limb([(x, 31 + t), (xx - 1, 37), (xx, 42)], [10, 7.4, 6.4]), OBSIDIAN, "round", bias=.3); g.part(g.poly([(xx - 3.6, 41), (xx + 3.4, 41), (xx + 6, 45.6), (xx - 4, 45.6)]), OBSIDIAN, "bevel", bevel=1.6, bias=.3)
        for c in (0, 2.8, 5.4):
            spike(g, xx + c, 44, 104, 3, 1.8, BONE, .3)
        g.stroke([(x - 2, 31 + t), (x, 34 + t), (x - 1, 37)], "#fc7c14", smooth=False)
    hx, hy = (44, 20) if wide else (35.4, 21 + t)
    g.part(g.limb([(31, 25 + t), ((31 + hx) / 2, 23 + t), (hx, hy + 1)], [13, 11, 9]), OBSIDIAN, "round", bias=.2)
    for q in (0, 3, 6):
        spike(g, 31 + q * (1 + wide * .8), 19 + t - q * .2, -28 + q * 3, 6, 3, OBSIDIAN, .4)
    k = 1.24 if wide else .92; o = 5 if wide else 1.6
    q = lambda a, c: (hx + a * k, hy + c * k)  # noqa: E731
    g.part(g.limb([q(-1, -4), q(-6, -8), q(-11, -7.4)], [3.4 * k, 2.6 * k, .8]), BONE, "round", bias=.1); g.part(g.limb([q(2, -4.4), q(-1, -10), q(-6, -12)], [3 * k, 2.2 * k, .7]), BONE, "round", bias=.3)
    g.part(g.poly([q(-1, 3), q(8, 4 + o), q(13, 3 + o), q(11.4, 6.4 + o), q(3, 8 + o * .5), q(-3, 6)]), OBSIDIAN, "bevel", bevel=1.5, bias=-.1)
    g.part(g.poly([q(1, 2), q(12.6, 2), q(11.4, 4 + o), q(3, 5 + o * .5)]), FIRE, "flat", bias=0 if wide else -1, line=False, shadow=False)
    g.part(g.poly([q(-5, -1), q(-2, -5.6), q(4, -5.4), q(8, -3), q(13.6, -2), q(14.4, 1.8), q(8, 3), q(0, 5), q(-5, 4)]), OBSIDIAN, "bevel", bevel=2 * k, bias=.5)
    for a in (5, 8, 11):
        g.part(g.poly([q(a - 1, 2.2), q(a + 1, 2), q(a, 5.2)]), BONE, "flat", bias=1.6, shadow=False)
    ex, ey = q(3, -2); lit(g, ex, ey, "#ffbc34", 3, 2); g.stroke([(ex - 1, ey - 1), (ex + 2, ey - 1), (ex + 4, ey + 1)], INK, smooth=False); g.px(*q(12.4, -.6), INK); g.stroke([q(-3, 0), q(-.6, 2.6)], "#fc7c14", smooth=False)
    if wide:
        for k, (w, m) in enumerate(((1, -.7), (.66, .3), (.34, 1.3))):     # what comes out is half stone
            g.part(g.poly([(58, 24), (66, 25 - 5 * w), (75, 25 - 9 * w), (84 - k * 5, 22 - 7 * w), (81 - k * 5, 25), (92 - k * 8, 27), (83 - k * 6, 30 + w), (88 - k * 7, 31 + 7 * w), (76, 31 + 7 * w), (66, 30 + 4 * w), (59, 29)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
        for x, y, r in ((70, 23, 2.6), (77, 32, 3), (82, 22, 2), (87, 29, 1.8), (67, 31, 1.8)):
            g.part(g.ell(x, y, r, r * .86), OBSIDIAN, "bevel", bevel=1, bias=.3); g.px(x, y, "#fc8c1c")
    return g.image()


# ---- the Fallen Kingdom

NIGHTROBE = ramp("#060824", "#121c54", "#24368c", "#4058c8", "#7c98f0", "#d8e4ff")


def tome(g, x, y, w, h, mat, open_=False, tilt=0):
    P = along(x, y, tilt)
    if open_:
        for d in (-1, 1):
            g.part(g.poly([P(h * .5, d * .2), P(h * .62, d * w * .5), P(h * .4, d * w), P(-h * .5, d * w), P(-h * .32, d * w * .5), P(-h * .5, d * .2)]), mat, "bevel", bevel=1, bias=-.2); g.part(g.poly([P(h * .4, 0), P(h * .5, d * w * .5), P(h * .3, d * w * .86), P(-h * .4, d * w * .86), P(-h * .24, d * w * .5), P(-h * .4, 0)]), CLOTH, "bevel", bevel=.8, bias=.3 - .3 * (d > 0))
            for q in (-.12, .12):
                g.stroke([P(h * q, d * w * .24), P(h * q, d * w * .7)], "#4080e8", smooth=False)
    else:
        g.part(g.poly([P(h / 2, -w / 2), P(h / 2, w / 2 + 1), P(-h / 2, w / 2 + 1), P(-h / 2, -w / 2)]), CLOTH, "flat", bias=.8); g.part(g.poly([P(h / 2 + .6, -w / 2), P(h / 2 + .6, w / 2), P(-h / 2 - .6, w / 2), P(-h / 2 - .6, -w / 2)]), mat, "bevel", bevel=1.1, bias=.2); g.part(g.ell(x, y, w * .2), GOLD, "round", bias=.4)


def archmage(p):
    """The court's last archmage, reading still: a robe with the night sky in it, four books that turn
    round him, an eye of cold light where his face was."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 24, 1.06, 5)
    turn = p * 22
    books = [(RED, 0), (LEAF, 90), (GOLD, 180), (VIOLET, 270)]
    spots = []
    for m, a in books:
        q = math.radians(a + turn + 30); spots.append((math.sin(q), 24 + math.cos(q) * 19.4, 24 + math.sin(q) * 8 + b.t, m))
    for z, x, y, m in spots:
        if z < 0:
            tome(g, x, y, 6, 8, m, tilt=(x - 24) * .8)
    b.robe(NIGHTROBE, 7, 13, 45.4, .1, True)
    l, s = b.lean, b.s
    for x, y in ((15, 36), (19, 41), (30, 34), (33, 41), (21, 32), (28, 42), (14, 42), (31, 38)):
        g.px(x + s * .3, y, "#ffffff"); g.px(x + 1 + s * .3, y, "#7c98f0")
    g.part(g.poly([(b.cx - 2.6 + l, b.sy), (b.cx + 3.4 + l, b.sy), (b.cx + 4 + s * .5, 43), (b.cx + .6 + s * .5, 45), (b.cx - 3 + s * .5, 43)]), GOLD, "bevel", bevel=1, bias=-.1)
    g.part(g.poly([(b.cx - 1.2 + l, b.sy), (b.cx + 2 + l, b.sy), (b.cx + 2.4 + s * .5, 42), (b.cx - 1.4 + s * .5, 42)]), NIGHTROBE, "bevel", bevel=.9, bias=.6)
    for y in (31, 35, 39):
        star(g, b.cx + .6 + s * .3, y, 1.9, CYAN, 0, .8)
    x, y = b.hx, b.hy
    for d in (-1, 1):     # a high collar
        g.part(g.poly([(x + d * 4, y + 9), (x + d * 9, y + 7), (x + d * 13, y - 6), (x + d * 10.6, y - 1), (x + d * 6, y + 2)]), NIGHTROBE, "bevel", bevel=1.4, bias=.2 - .5 * (d > 0)); g.stroke([(x + d * 9, y + 6), (x + d * 12.6, y - 5)], "#f0bc44", smooth=False)
        g.part(g.ell(b.cx + d * 8.4 + l, b.sy - .4, 4.4, 3.2), GOLD, "round", bias=.1 - .3 * (d > 0))
    b.hood(NIGHTROBE, DARK, 6.4, .4)
    g.stroke([(x - 5.6, y + 4), (x - 5, y - 2.4), (x + 1, y - 6), (x + 6.6, y - 2.4), (x + 6.6, y + 4)], "#f0bc44", smooth=False)
    g.halo(x + 1, y + 1, 7, "#5cf4ff", 150)
    e = 3.4 + 1 * wide
    g.part(g.poly([(x + 1 - e * 1.1, y + 1), (x + 1, y + 1 - e), (x + 1 + e * 1.1, y + 1), (x + 1, y + 1 + e)]), CYAN, "bevel", bevel=1.6, bias=.7); g.part(g.ell(x + 1, y + 1, 1, 2.2), WHITE, "flat", bias=1, line=False, shadow=False)
    if wide:
        h = (b.cx + 17, b.sy); tome(g, h[0] + 1, h[1] + 4, 8, 9, BLUE, True, 6)
        b.arm(1, NIGHTROBE, h, GHOST, 6)
        g.halo(64, 20, 17, "#8cb4ff", 130)
        g.part(g.ring(64, 20, 13, 1.8), CYAN, "round", bias=.3); g.part(g.ring(64, 20, 9.4, 1.2), VIOLET, "round", bias=.8)
        for k in range(8):
            P = along(64, 20, k * 45); g.part(g.limb([P(11, -1.4), P(11.6, 1.4)], 1, smooth=False), WHITE, "flat", bias=1, line=False)
        star(g, 64, 20, 9, SKY, 22, .2, 4); star(g, 64, 20, 10.4, CYAN, 0, .6, 4); g.part(g.ell(64, 20, 2.8), WHITE, "round", bias=1, line=False)
        for x, y, a in ((82, 11, 70), (87, 20, 90), (82, 29, 110)):
            crystal(g, x - 3, y, a, 9, 3.6, SKY, .3)
    else:
        h = (b.cx + 5, b.sy + 9); tome(g, h[0] - 4, h[1] + 1, 8, 9, BLUE, True, 0)
        b.arm(1, NIGHTROBE, (h[0] + 3, h[1] + 3), GHOST, 5.6)
    b.arm(-1, NIGHTROBE, (b.cx - 9.6, b.sy + 11) if wide else (b.cx - 7, b.sy + 13), GHOST, 5.6)
    for z, x, y, m in spots:
        if z >= 0:
            tome(g, x, y, 7, 9, m, tilt=(x - 24) * .8)
    return g.image()


PALE = ramp("#14141e", "#444654", "#7c8090", "#b4bac8", "#e8ecf4", "#ffffff")


def champion(p):
    """The king's champion in white plate gone grey, a crown he took off the king, a sword with the
    kingdom's light still in it."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 24, 1.24, 4.4)
    b.cape(CRIMSON, 17, 45, -.1)
    g.part(g.poly([(b.cx + 5, b.sy), (b.cx + 11, b.sy), (b.cx + 16 + b.s, 40), (b.cx + 11 + b.s, 44)]), CRIMSON, "bevel", bevel=2, bias=-.8)
    b.legs(PALE, PALE, 6)
    for d in (-1, 1):
        x = b.cx + d * 5.4 + (b.s if d < 0 else -b.s * .8); g.part(g.poly([(x - 2.8, 37), (x, 34.8), (x + 2.8, 37), (x, 40)]), GOLD, "bevel", bevel=.9)
    b.torso(PALE, 8, 5.4, 0, 4)
    l = b.lean
    g.part(g.poly([(b.cx - 4 + l, b.sy - 2), (b.cx + 5 + l, b.sy - 2), (b.cx + 4, 31), (b.cx + 6, 41), (b.cx + .6, 43.4), (b.cx - 5, 41), (b.cx - 3, 31)]), CRIMSON, "bevel", bevel=1.6, bias=0)
    g.part(g.poly([(b.cx - 2.4 + l, b.sy + 9), (b.cx - 3 + l, b.sy + 4), (b.cx - 1 + l, b.sy + 6), (b.cx + .6 + l, b.sy + 2.6), (b.cx + 2.2 + l, b.sy + 6), (b.cx + 4.2 + l, b.sy + 4), (b.cx + 3.6 + l, b.sy + 9)]), GOLD, "bevel", bevel=.9, bias=.3)
    b.belt(LEATHER, GOLD, y=32, w=6)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 6.8, y - 4), (x + 7, y - 4), (x + 7.6, y + 3), (x + 4, y + 8.4), (x - 3.4, y + 8.4), (x - 7, y + 3)]), PALE, "round", bias=.5, gain=1.2)
    g.part(g.poly([(x - .4, y - 4), (x + 2, y - 4), (x + 1.8, y + 8), (x, y + 8)]), GOLD, "bevel", bevel=.8, bias=.3)
    g.part(g.poly([(x - 5, y - .4), (x + 6.4, y - .4), (x + 5.8, y + 2.2), (x - 4.4, y + 2.2)]), DARK, "flat", bias=-1.4, shadow=False); lit(g, x - 3.4, y + .4, "#ffdc5c", 3, 2); lit(g, x + 3, y + .4, "#ffdc5c", 3, 2)
    for q in (-3.4, -1.6, 3.2, 5):
        g.px(x + q, y + 5, INK); g.px(x + q, y + 6, INK)
    # the crown he took
    g.part(g.poly([(x - 7.6, y - 2.6), (x - 9, y - 11), (x - 4.6, y - 7), (x, y - 13.4), (x + 4.8, y - 7), (x + 9.4, y - 11), (x + 8, y - 2.6)]), GOLD, "bevel", bevel=1.6, bias=.2)
    for q, m in ((-5, BLUE), (.2, RED), (5.4, BLUE)):
        g.part(g.ell(x + q, y - 4.8, 1.5), m, "round", bias=.5)
    for q in ((-9, -11), (0, -13.4), (9.4, -11)):
        g.part(g.ell(x + q[0], y + q[1], 1.4), WHITE, "round", bias=.4)
    if wide:
        P = along(b.cx + 20, b.sy, 88); ln = 50; w = 8.4
    else:
        h = b.at(1, 3.4, 11); P = along(*h, 12); ln = 30; w = 5.4
    for u in range(3):
        g.halo(*P(ln * (.3 + u * .3), 0), w * 1.2, "#ffe88c", 120)
    g.part(g.limb([P(-5, 0), P(2, 0)], 2.4, smooth=False), LEATHER, "round"); g.part(g.ell(*P(-5.6, 0), 1.8), GOLD, "round", bias=.3)
    g.part(g.poly([P(3, -w / 2), P(ln - w, -w * .42), P(ln, 0), P(ln - w, w * .42), P(3, w / 2)]), SUNFIRE, "bevel", bevel=w * .3, bias=.7); g.part(g.poly([P(4, -w * .12), P(ln - w, -w * .1), P(ln - w * .4, 0), P(ln - w, w * .12), P(4, w * .12)]), WHITE, "flat", bias=1, line=False, shadow=False)
    g.part(g.poly([P(1, -5.4), P(4.6, -7), P(4, 0), P(4.6, 7), P(1, 5.4), P(1.6, 0)]), GOLD, "bevel", bevel=1.1, bias=.2)
    b.arm(1, PALE, P(-1.4, 0), GOLD, 5.4); b.arm(-1, PALE, b.at(-1, -2.6, 11), GOLD, 5.4)
    for d in (-1, 1):
        px_, py = b.cx + d * 10.6 + l, b.sy - .6
        g.part(g.ell(px_, py + 1.4, 5.4, 4.4), PALE, "round", bias=.1 - .4 * (d > 0)); g.part(g.ell(px_, py - .6, 4.8, 3.8), PALE, "round", bias=.6 - .4 * (d > 0)); g.stroke([(px_ - 4.4, py + 2), (px_, py + 3.4), (px_ + 4.4, py + 2)], "#f0bc44", smooth=False)
    for q in ((-7, 6), (6.4, 9)):     # dents and rust
        g.stroke([(b.cx + q[0] + l, b.sy + q[1]), (b.cx + q[0] + 1.4 + l, b.sy + q[1] + 2)], "#444654", smooth=False)
    return g.image()


SPRITES = {
    "R2 Tomb Sentinel": pharaoh, "R2 Sand Scourge": scourge, "R2 Shrine Keeper": shrine_keeper, "R2 Marrow Fiend": marrow_fiend,
    "R2 Oni Warlord": oni, "R2 Jade Golem": jade_golem, "R2 Wyrm Matriarch": matriarch, "R2 Elder Drake": elder_drake,
    "R2 Forgotten Archmage": archmage, "R2 King's Champion": champion,
}
