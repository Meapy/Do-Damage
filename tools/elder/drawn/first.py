"""The Pirate Cave's, the Spider Den's, the Jungle's, the Snake Pit's, the Undead Lair's and the Sprite
World's bosses."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man

COAT = ramp("#070a22", "#141c4c", "#24347c", "#3c54b4", "#6c88e0", "#c4d4ff")
CHITIN = ramp("#040c08", "#0c2414", "#184424", "#2c6c34", "#5ca84c", "#c4f08c")
VENOM = ramp("#0c2404", "#2c640c", "#58a814", "#94e428", "#d4ff74", "#ffffff")
JADE = ramp("#02201c", "#0a4c40", "#18806a", "#34b890", "#88ecc0", "#e8fff4")
STRIPE = ramp("#3c1818", "#8c5c54", "#c8a494", "#ecdccc", "#fff8ec", "#ffffff")
NIGHTSKY = ramp("#04040c", "#0c0c20", "#181838", "#2c2c58", "#54548c", "#b0b0e0")
BRONZESKIN = ramp("#1c1004", "#54340c", "#8c6018", "#c49434", "#ecc868", "#fff4c0")
SCALE = ramp("#06140a", "#143c18", "#28682c", "#4c9c38", "#8cd454", "#e0ffa0")
BELLY = ramp("#2c200c", "#7c6428", "#b89c48", "#e4cc7c", "#fcf0b8", "#ffffff")
PALE = ramp("#101c3c", "#30508c", "#5c8cc8", "#98ccf0", "#d8f4ff", "#ffffff")
ROYAL = ramp("#0c0420", "#280c50", "#481c84", "#7038bc", "#a470e8", "#e4c8ff")


def dreadstump(p, dead=False):
    """The Pirate King: a mountain of navy coat and white beard on a peg leg, a cutlass in one fist and a
    ship's gun in the other. Drowned, he comes back as bones, his beard gone to kelp and soul-fire."""
    wide = p == 3
    g = Look(wide, [(COAT, SHROUD), (GOLD, VERD), (SKIN, OLDBONE), (RED, ROT), (CLOTH, ROT), (LEATHER, SHROUD), (STEEL, VERD)] if dead else None)
    t, s = (0, 1, 0, 0)[p], (0, 1.8, -1.8, 2)[p]
    cx = 22
    g.shadow_on_floor(cx, 45.6, 16, 2, 110)
    # coat tails behind
    rags(g, [(10, 24 + t), (34, 24 + t), (37 - s * .4, 42), (6 - s * .6, 42.6)], COAT, 3.4 if dead else 1.2, 5, -.7)
    # the peg and the boot
    x = cx - 6 + s * .6
    g.part(g.poly([(x - 3, 34), (x + 3, 34), (x + 2, 39), (x - 2, 39)]), LEATHER, "bevel", bevel=1.2)
    g.part(g.limb([(x, 38), (x, 45.6)], [3.2, 2.2], smooth=False), WOOD, "round", bias=.2)
    g.part(g.ell(x, 39, 2.6, 1), GOLD, "round", bias=.2)
    x = cx + 6 - s * .6
    g.part(g.limb([(cx + 4, 33), (x, 39)], [7, 6], smooth=False), OLDBONE if dead else CLOTH, "round", bias=-.3)
    g.part(g.poly([(x - 4, 37), (x + 4, 37), (x + 3.4, 41), (x + 7.4, 43.4), (x + 7.4, 45.8), (x - 3.6, 45.8)]), LEATHER, "bevel", bevel=1.6, bias=.3)
    g.part(g.poly([(x - 4.6, 35.6), (x + 4.6, 35.6), (x + 4.2, 38.6), (x - 4.2, 38.6)]), LEATHER, "bevel", bevel=1.1, bias=.9)
    # the far arm and its cutlass
    if wide:
        g.part(g.limb([(11, 21), (5, 18), (5, 11)], [7, 6, 5]), COAT, "round", bias=-.4)
        blade(g, 5, 9, 12, 18, 5.6, STEEL, GOLD, curve=2.2, guard=3.4)
    else:
        g.part(g.limb([(11, 22 + t), (5, 27 + t), (4, 33 + t + s * .4)], [7, 6.4, 5.4]), COAT, "round", bias=-.4)
        blade(g, 4, 33.4 + t + s * .4, -14, 20, 5.6, STEEL, GOLD, curve=-2, guard=3.4)
    g.part(g.ell(*((5, 9.6) if wide else (4.2, 33.6 + t + s * .4)), 2.8), SKIN, "round", bias=.3)
    # the belly and the coat over it
    g.part(g.poly([(11, 19 + t), (33, 19 + t), (35, 28 + t), (32, 36), (12, 36), (9, 28 + t)], smooth=True), CLOTH, "round", bias=.1)
    if dead:
        ribs(g, 22, 29 + t, 15, 12, 4)
    else:
        for k in range(3):
            g.crease([(12, 25 + k * 3.6 + t), (22, 26.6 + k * 3.6 + t), (33, 25 + k * 3.6 + t)], -2)
    for d in (-1, 1):
        x0 = cx + d * 13.4
        g.part(g.poly([(cx + d * 5, 17 + t), (x0, 18 + t), (x0 + d * 2.4, 28 + t), (x0 + d * 1.4, 39), (cx + d * 8.6, 38), (cx + d * 9.4, 27 + t)]), COAT, "bevel", bevel=2.8, bias=.2 - .3 * (d < 0))
        g.stroke([(cx + d * 5.4, 18 + t), (cx + d * 9.2, 27 + t), (cx + d * 8.4, 37)], "#98d0bc" if dead else "#ffe898", smooth=False)
        g.stroke([(cx + d * 6.2, 18 + t), (cx + d * 10, 27 + t), (cx + d * 9.2, 37)], "#34666a" if dead else "#bc8420", smooth=False)
        for y in (24, 28, 32):
            g.part(g.ell(cx + d * 11.6, y + t, 1), GOLD, "round", bias=.7)
        g.part(g.ell(x0 + d * .2, 18.6 + t, 5, 3), GOLD, "round", bias=.2)
        for k in range(4):
            g.part(g.limb([(x0 + d * .2 - 3.6 + k * 2.4, 20 + t), (x0 + d * .2 - 3.8 + k * 2.5, 23.4 + t)], 1.4, smooth=False), GOLD, "round", bias=-.1)
    # belt and buckle
    g.part(g.poly([(11, 33), (33, 33), (33, 36.8), (11, 36.8)]), LEATHER, "bevel", bevel=1.2, bias=-.2)
    g.part(g.poly([(18, 32), (26, 32), (26, 38), (18, 38)]), GOLD, "bevel", bevel=1.4, bias=.4)
    skull(g, 21.4, 34, .42, BONE, "#40160c")
    # the head: a beard the size of a hearth-rug
    hx, hy = cx + 1.4 + (1.4 if wide else 0), 13 + t
    if dead:
        skullhead(g, hx, hy, 7, open=2.6 if wide else 0)
        for k, (dx, ln) in enumerate(((-6, 10), (-3, 15), (0, 18), (3.4, 16), (6.6, 11))):
            q = math.sin(p * 2.1 + k * 1.9) * 1.6
            g.part(g.limb([(hx + dx, hy + 7), (hx + dx * 1.2 + q, hy + 7 + ln * .5), (hx + dx * 1.1 - q, hy + 7 + ln)], [3.6, 2.8, .8]), (MOSS, ROT)[k % 2], "round", bias=.2)
    else:
        g.part(g.ell(hx, hy, 7, 7), SKIN, "round", bias=.4)
        g.part(g.poly([(hx - 8.4, hy + 1), (hx - 3, hy + 3), (hx + 1, hy + 4.4), (hx + 6, hy + 3), (hx + 8.6, hy + 1), (hx + 9.6, hy + 8), (hx + 7, hy + 14), (hx + 3.6, hy + 13), (hx + 1, hy + 18.6), (hx - 2, hy + 14), (hx - 6, hy + 14), (hx - 9.6, hy + 8)], smooth=True), WHITE, "bevel", bevel=4, bias=.1)
        for dx in (-5, -1.6, 2, 5.6):
            g.crease([(hx + dx * .8, hy + 6), (hx + dx * 1.2, hy + 9), (hx + dx, hy + 13.4)], -1)
        for d in (-1, 1):
            g.part(g.limb([(hx + 1.6, hy + 4), (hx + 1.6 + d * 4.4, hy + 5), (hx + 1.6 + d * 7.6, hy + 3)], [3, 3, .9]), WHITE, "round", bias=.7)
        if wide:
            g.part(g.ell(hx + 2, hy + 7, 2.6, 1.8), CRIMSON, "flat", bias=-1.3)
        g.part(g.ell(hx + 2.4, hy + 1.6, 2, 1.8), CORAL, "round", bias=.1)
        g.part(g.ell(hx - 1.4, hy - 1, 2, 1.8), DARK, "flat", bias=-.8, shadow=False)     # the patch
        g.stroke([(hx - 7, hy - 3.6), (hx + 6.6, hy - 2)], "#08080e", smooth=False)
        g.part(g.ell(hx + 4.6, hy - .6, 1.6, 1.5), WHITE, "flat", bias=1); g.dots([(hx + 4.8, hy - .6), (hx + 5.4, hy - .6)], "#1c1008")
    # the hat: three corners, a skull, a plume
    g.part(g.limb([(hx - 5, hy - 9), (hx - 12, hy - 12), (hx - 17, hy - 6), (hx - 18, hy - 1 + s * .4)], [3, 5, 4.4, 1]), SOUL if dead else RED, "round", bias=.2)
    g.part(g.poly([(hx - 7, hy - 4), (hx - 6.4, hy - 11), (hx + 1, hy - 13), (hx + 7, hy - 10), (hx + 7.4, hy - 4)], smooth=True), COAT, "round", bias=-.2)
    g.part(g.poly([(hx - 14, hy - 6.4), (hx - 9, hy - 9.6), (hx, hy - 7), (hx + 9.4, hy - 9), (hx + 13.6, hy - 5.4), (hx + 8, hy - 2.6), (hx + .6, hy - 1.6), (hx - 8, hy - 3)], smooth=False), COAT, "bevel", bevel=2.4, bias=.6)
    g.stroke([(hx - 14, hy - 6.6), (hx - 9, hy - 9.6), (hx, hy - 7.2), (hx + 9.4, hy - 9), (hx + 13.6, hy - 5.6)], "#98d0bc" if dead else "#f0bc44", smooth=False)
    skull(g, hx, hy - 6.6, .5, BONE, "#5cf0b8" if dead else "#40160c")
    # the near arm and the gun
    if wide:
        g.part(g.limb([(33, 21), (39, 24), (45, 23)], [7.6, 7, 6]), COAT, "round", bias=.3)
        P = along(46, 22, 90)
        g.part(g.poly([P(-6, -4), P(4, -4.6), P(20, -5), P(20, 5), P(4, 4.6), P(-6, 4)]), DARK if not dead else VERD, "round", bias=1)
        for u in (-3, 8, 18):
            g.part(g.poly([P(u, -5.6), P(u + 2.6, -5.6), P(u + 2.6, 5.6), P(u, 5.6)]), GOLD, "bevel", bevel=1.2, bias=.2)
        mat = SOUL if dead else FIRE
        g.part(g.poly([(67, 22), (71, 12), (74, 17), (82, 12), (80, 18), (90, 22), (80, 26), (82, 32), (74, 27), (71, 32)]), mat, "bevel", bevel=4, bias=.1)
        g.part(g.poly([(68, 22), (73, 18), (80, 22), (73, 26)]), mat, "flat", bias=1.8, line=False, shadow=False)
        g.part(g.ell(85, 22, 5), DARK, "round", bias=1.2)
        if dead:
            skull(g, 84.6, 21.6, .5, OLDBONE, SOULEYE)
        g.part(g.ell(46, 26, 3), SKIN, "round", bias=.3)
    else:
        g.part(g.limb([(33, 22 + t), (39, 26 + t), (38, 32 + t)], [7.6, 7, 6]), COAT, "round", bias=.3)
        P = along(38, 32 + t - s * .3, 28)
        g.part(g.limb([P(-7, 0), P(2, 0)], [4, 5], smooth=False), WOOD, "round")
        g.part(g.poly([P(1, -3.4), P(16, -4), P(16, 4), P(1, 3.4)]), DARK if not dead else VERD, "round", bias=1)
        for u in (3, 13.6):
            g.part(g.poly([P(u, -4.6), P(u + 2.4, -4.6), P(u + 2.4, 4.6), P(u, 4.6)]), GOLD, "bevel", bevel=1, bias=.2)
        if dead:
            soulfire(g, *P(18, 0), 6, 6, p, 2)
        g.part(g.ell(38, 32.6 + t - s * .3, 3), SKIN, "round", bias=.3)
    return g.image()


def arachna(p, dead=False):
    """The Spider Queen: a crowned widow, more abdomen than spider, her eyes a cluster of rubies. Raised,
    she is her own cast skin, and what glows inside it isn't hers."""
    wide = p == 3
    g = Look(wide, [(CHITIN, ASH), (VENOM, SOUL), (GOLD, OLDBONE), (CRIMSON, SOUL)] if dead else None)
    t = (0, .8, 0, -1)[p]
    cx, cy = 24, 27 + t
    g.shadow_on_floor(cx, 45.6, 22, 2.2, 110)

    def leg(d, k, front):
        a = math.sin(p * 2.1 + k * 1.9 + (d > 0)) * 1.8 * (p in (1, 2))
        kx, ky = ((15, 5), (19, 11), (20, 18), (17, 24))[k]
        fx, fy = ((22, 28), (23.4, 37), (22, 43), (14, 45.6))[k]
        if wide and d > 0 and k < 2:     # she rears and stabs
            kx, ky, fx, fy = ((18, 2, 46, 10), (22, 9, 50, 30))[k]
        x1, y1, x2, y2 = cx + d * kx, ky + t + a, cx + d * fx + a * d * .6, fy
        b = .1 - .5 * (d < 0) - .3 * (not front)
        g.part(g.limb([(cx + d * 5, cy + 2), (x1, y1)], [4.4, 3.4], smooth=False), CHITIN, "round", bias=b)
        g.part(g.limb([(x1, y1), (x2, y2)], [3.6, 1], smooth=False), CHITIN, "round", bias=b + .4)
        for u in (.3, .6):
            q = (x1 + (x2 - x1) * u, y1 + (y2 - y1) * u)
            g.part(g.ell(*q, 1.5, 1.1), VENOM, "flat", bias=.1, line=False, shadow=False)
        g.part(g.ell(x1, y1, 2.4), CHITIN, "round", bias=b + .8)
        spike(g, x1, y1 - 1, d * 20, 4, 1.8, VENOM, .1)

    for k in (0, 1, 2, 3):
        for d in (-1, 1):
            leg(d, k, k > 1)
    # the abdomen, up behind her
    ax, ay = cx - 3, 15 + t * 1.4
    g.part(g.ell(ax, ay, 14.4, 13), CHITIN, "round", bias=.1)
    if dead:
        g.part(g.poly([(ax - 7, ay - 5), (ax - 1, ay - 9), (ax + 7, ay - 6), (ax + 9, ay + 2), (ax + 3, ay + 8), (ax - 5, ay + 6)], smooth=True), DARK, "flat", bias=-1.4)
        soulfire(g, ax + 1, ay + 7, 14, 12, p, 3)
        for q in ((-9, -4, 3, -10), (-10, 3, 6, 9), (6, -8, 10, 4), (0, -12, 1, 9)):
            g.part(g.limb([(ax + q[0], ay + q[1]), ((2 * ax + q[0] + q[2]) / 2 + 2, (2 * ay + q[1] + q[3]) / 2), (ax + q[2], ay + q[3])], [2, 1.6, 2]), ASH, "round", bias=1)
    else:
        # the mark on her back: a crowned skull in venom
        g.part(g.poly([(ax - 5.4, ay - 7), (ax - 2.6, ay - 4), (ax, ay - 9), (ax + 2.6, ay - 4), (ax + 5.4, ay - 7), (ax + 6, ay + 1), (ax + 3, ay + 4), (ax + 3, ay + 7), (ax - 3, ay + 7), (ax - 3, ay + 4), (ax - 6, ay + 1)]), VENOM, "bevel", bevel=1.6, bias=.1)
        for d in (-1, 1):
            g.part(g.ell(ax + d * 2.8, ay - .2, 1.7, 1.9), CHITIN, "flat", bias=-1.4, line=False, shadow=False)
            for k in range(3):
                g.part(g.ell(ax + d * (10.4 - k * .6), ay - 4 + k * 4.4, 1.6, 1.2), VENOM, "round", bias=.2)
        g.crease([(ax, ay + 4), (ax, ay + 7)], -3)
    for d in (-1, 1):     # hairs of the abdomen's edge
        for k in range(4):
            spike(g, ax + d * (13 - k), ay - 6 + k * 3.6, d * (62 + k * 18), 3.4, 1.4, CHITIN, .5)
    # thorax and head
    g.part(g.ell(cx, cy + 1, 9.6, 7.4), CHITIN, "round", bias=.3)
    hx, hy = cx + 2 + 3 * wide, cy + 9 - 2 * wide
    g.part(g.poly([(hx - 9, hy - 3), (hx - 5, hy - 7), (hx + 5, hy - 7), (hx + 9, hy - 3), (hx + 7, hy + 4), (hx, hy + 6.4), (hx - 7, hy + 4)], smooth=True), CHITIN, "round", bias=.7)
    for x, y, r in ((-3.6, -1, 2.3), (3.4, -1, 2.3), (-7, -2.6, 1.3), (6.8, -2.6, 1.3), (-1.6, -4.6, 1.2), (1.6, -4.6, 1.2)):
        g.part(g.ell(hx + x, hy + y, r), CRIMSON, "round", bias=.9)
        g.px(hx + x - .6, hy + y - .6, "#ffffff")
    for d in (-1, 1):     # fangs
        g.part(g.limb([(hx + d * 3, hy + 3), (hx + d * 5.6, hy + 7), (hx + d * 2, hy + 12 + 2 * wide)], [4, 3.4, .8]), VENOM if not dead else OLDBONE, "round", bias=.3)
        g.part(g.limb([(hx + d * 6, hy + 2), (hx + d * 10, hy + 6), (hx + d * 8.4, hy + 11)], [2.6, 2.2, 1]), CHITIN, "round", bias=.4)
    # her crown
    P = [(hx - 7, hy - 5), (hx - 9, hy - 13), (hx - 4.6, hy - 9.4), (hx, hy - 16), (hx + 4.6, hy - 9.4), (hx + 9, hy - 13), (hx + 7, hy - 5), (hx, hy - 7)]
    g.part(g.poly(P), GOLD, "bevel", bevel=1.4, bias=.4)
    for x, y in ((0, -10), (-6, -8), (6, -8)):
        g.part(g.ell(hx + x, hy + y, 1.5), CRIMSON, "round", bias=.8)
    if wide:     # a net of webs, thrown
        c = "#c0ffe4" if dead else "#e8f4e0"
        for k, a in enumerate((58, 74, 90, 106, 122)):
            Q = along(44, 24, a)
            g.stroke([Q(0, 0), Q(40, 0)], c, smooth=False)
        for r in (14, 23, 32, 40):
            g.stroke([along(44, 24, a)(r * (.94 if i % 2 else 1), 0) for i, a in enumerate(range(58, 123, 8))], c, smooth=False)
        for x, y in ((68, 18), (76, 30), (60, 32)):
            g.part(g.ell(x, y, 3), VENOM, "round", bias=.6)
    return g.image()


def mixcoatl(p, dead=False, state=0):
    """The Masked God, hunter of the stars: red and white stripes down a body of night, the star-specked
    mask, an eagle's crown of plumes. State 1 and 2: the mask lit. Raised, the mask is cracked."""
    wide = p == 3
    g = Look(wide, [(JADE, VERD), (GOLD, OLDBONE), (STRIPE, OLDBONE), (RED, SHROUD), (ORANGE, SOUL), (TEAL, ROT), (CRIMSON, SOUL), (TAN, ROT)] if dead else None)
    b = Man(g, p, 22, 1.14, 6)
    s, t, l = b.s, b.t, b.lean
    # the plumes: a wheel of them behind him
    n = 9
    for k in range(n):
        a = -82 + k * 164 / (n - 1)
        P = along(b.hx, b.hy + 1, a + math.sin(p * 2 + k) * 2)
        ln = 18.6 - abs(k - 4) * .5
        g.part(g.poly([P(4, -1.6), P(ln * .72, -3.3), P(ln, 0), P(ln * .72, 3.3), P(4, 1.6)], smooth=True), (TEAL, RED, JADE)[k % 3], "bevel", bevel=1.4, bias=.1)
        g.stroke([P(6, 0), P(ln * .9, 0)], "#0a2c28" if not dead else "#121820", smooth=False)
        g.part(g.ell(*P(ln * .82, 0), 1.7, 1.4), ORANGE if k % 2 else GOLD, "round", bias=.7, shadow=False)
    # the loincloth and legs, striped
    for d in (-1, 1):
        x = b.cx + d * 6 + (s if d < 0 else -s)
        g.part(g.limb([(b.cx + d * 4, 33), (x, 42)], [7.6, 6], smooth=False), STRIPE, "round", bias=.1 - .5 * (d < 0))
        for y in (35.4, 38.6):
            g.crease([(x - 4, y), (x + 4, y + .6)], -2, smooth=False)
        g.part(g.poly([(x - 4, 38.6), (x + 4, 38.6), (x + 4, 41.4), (x - 4, 41.4)]), JADE, "bevel", bevel=1, bias=.2)
        g.part(g.poly([(x - 3.4, 41), (x + 3.4, 41), (x + 6.6, 44), (x + 6.6, 45.8), (x - 3.4, 45.8)]), GOLD, "bevel", bevel=1.2, bias=-.1)
    # chest: stripes, a jade pectoral
    g.part(g.poly([(12 + l, 20 + t), (33 + l, 20 + t), (34, 26 + t), (30, 34), (15, 34), (11, 26 + t)], smooth=True), STRIPE, "round", bias=.2)
    if dead:
        ribs(g, 22 + l * .5, 28.6 + t, 14, 10, 4)
    else:
        for x in (15, 18.6, 25.6, 29.4):
            g.part(g.limb([(x + l * .7, 21 + t), (x * .9 + 2.4, 34)], 1.8, smooth=False), RED, "flat", bias=-.2, line=False, shadow=False)
    rags(g, [(16, 33), (29, 33), (28 - s, 42.6), (17 - s, 42.6)], TEAL, 2.4, 3, .1, 1.6)
    g.part(g.poly([(13, 31.6), (31, 31.6), (31, 34.8), (13, 34.8)]), GOLD, "bevel", bevel=1.2, bias=.2)
    skull(g, 21.6, 33, .5, BONE, "#40160c" if not dead else SOULEYE)
    # the far arm: the bow
    def arrow(x, y, a, ln=22):
        P = along(x, y, a)
        g.part(g.limb([P(0, 0), P(ln, 0)], 1.4, smooth=False), WOOD, "round")
        g.part(g.poly([P(ln - 2, -2.6), P(ln + 5, 0), P(ln - 2, 2.6)]), JADE, "bevel", bevel=1, bias=.7)
        for d in (-1, 1):
            g.part(g.poly([P(0, 0), P(-2, d * 2.6), P(4, d * 2.4), P(6, 0)]), RED, "flat", bias=.2)
    if wide:
        b.arm(-1, STRIPE, (19, 25), TAN, 5.6)
        g.part(g.limb([(48, 4), (53, 13), (54, 23), (53, 33), (48, 42)], [1.6, 3.4, 3.8, 3.4, 1.6]), GOLD, "round", bias=.1)
        for y in (13, 33):
            g.part(g.ell(53, y, 2.4), JADE, "round", bias=.4)
        g.stroke([(48, 4), (30, 23), (48, 42)], "#d8fff0" if dead else "#fff4d0", smooth=False)
        arrow(30, 23, 90, 34)
        mat = SOUL if dead else JADE
        for k, u in enumerate((74, 82, 89)):     # a star goes with it
            star(g, u, 23, (7, 4.6, 2.6)[k], mat, 0, .9)
    else:
        b.arm(-1, STRIPE, (7, 32 + t), TAN, 5.6)
        g.part(g.limb([(5, 12 + t), (1.6, 22 + t), (2.4, 32 + t), (6, 41)], [1.4, 3, 3.2, 1.4]), GOLD, "round", bias=-.1)
        g.stroke([(5, 12 + t), (7.4, 26 + t), (6, 41)], "#fff4d0", smooth=False)
        b.arm(1, STRIPE, (37, 31 + t), TAN, 5.8)
        for k in (-1, 0, 1):
            arrow(37 + k, 33 + t, 14 + k * 11, 14)
        g.part(g.ell(37.4, 31.4 + t, 2.8), TAN, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 10 + l, 20.6 + t, 4.6, 3.6), JADE, "round", bias=.3)
        g.part(g.ell(b.cx + d * 10 + l, 20.6 + t, 1.8, 1.5), GOLD, "round", bias=.5)
    # the mask, as big as his chest
    x, y = b.hx, b.hy + 3
    lit_ = state or wide
    X, Y = x, y
    raw = g
    g = Mini(raw, X, Y, .84)
    g.part(g.poly([(x - 9, y - 7), (x + 9, y - 7), (x + 10, y), (x + 8, y + 7), (x + 3.6, y + 10), (x - 3.6, y + 10), (x - 8, y + 7), (x - 10, y)]), JADE, "bevel", bevel=2.6, bias=.3)
    g.part(g.poly([(x - 9, y - 7), (x - 10, y + 1), (x - 4, y + 2.4), (x + 4, y + 2.4), (x + 10, y + 1), (x + 9, y - 7), (x, y - 5)]), NIGHTSKY, "bevel", bevel=1.4, bias=-.4)     # the hunter's black band
    for dx, dy in ((-8, -4), (-6, .8), (0, -3), (6.4, .6), (8, -4)):
        g.px(x + dx, y + dy, "#ffffff" if not dead else SOULLIGHT)
    for d in (-1, 1):
        g.part(g.ell(x + d * 4.4, y - 1.4, 3, 2.6), GOLD, "round", bias=.3)
        g.part(g.ell(x + d * 4.4, y - 1.4, 1.9, 1.6), CRIMSON if not lit_ else ORANGE, "flat", bias=1.4 if (lit_ or dead) else .4, line=False, shadow=False)
        g.part(g.ell(x + d * 11, y + 2, 2.4), GOLD, "round", bias=.4); g.part(g.ell(x + d * 11, y + 2, 1.1), JADE, "round", bias=.6)
    g.part(g.poly([(x - 1.6, y - 2), (x + 1.6, y - 2), (x + 2.6, y + 3), (x - 2.6, y + 3)]), JADE, "bevel", bevel=1, bias=.9)
    mouth(g, x, y + 6, 10, 4.4 + 1.4 * wide, 4, BONE, CRIMSON)
    g.part(g.poly([(x - 9.6, y - 9.4), (x + 9.6, y - 9.4), (x + 9.2, y - 6.4), (x - 9.2, y - 6.4)]), GOLD, "bevel", bevel=1.2, bias=.3)
    for k in (-1, 0, 1):
        g.part(g.ell(x + k * 6, y - 8, 1.4), CRIMSON if k else TEAL, "round", bias=.6)
    if dead:
        crack(g, [(x + 2, y - 7), (x + .4, y - 3), (x + 2.6, y), (x + 1, y + 4), (x + 3, y + 9)])
        crack(g, [(x + 1, y - 2), (x - 3, y + 2.6), (x - 7, y + 5)])
        soulfire(g, x - 5, y - 9.4, 8, 6, p, 2); soulfire(g, x + 5, y - 9.4, 9, 6, p + 1, 2)
    return raw.image()


def stheno(p, dead=False):
    """The gorgon: a round staring face with its tongue out, living vipers for hair, two wings and a
    serpent's coils under a bronze breastplate. Raised, the snakes are bones."""
    wide = p == 3
    g = Look(wide, [(SCALE, ROT), (BELLY, OLDBONE), (BRONZESKIN, VERD), (GOLD, VERD), (CRIMSON, SHROUD), (VIOLET, SHROUD), (PLUM, SHROUD)] if dead else None)
    t, s = (0, 1, 0, 0)[p], (0, 1.6, -1.6, 0)[p]
    cx = 23
    g.shadow_on_floor(cx, 45.6, 19, 2.2, 110)
    # wings
    for d in (-1, 1):
        batwing(g, cx + d * 5, 21 + t, d, 19, (10, 13, 6, 14)[p], VIOLET, PLUM, 3, 15, -.4 + .2 * (d > 0)) if not dead else batwing(g, cx + d * 5, 21 + t, d, 19, (10, 13, 6, 14)[p], SHROUD, OLDBONE, 3, 15, -.4)
    # the coils
    g.part(g.limb([(34, 42), (41, 40), (44, 34), (42, 28 + s)], [6, 5, 3.4, 1]), SCALE, "round", bias=-.2)
    for k in range(3):
        g.part(g.ell(43 - k * .2, 30 + k * 2 + s * (1 - k * .3), 1.8 + k * .3, 1.2), BONE, "round", bias=.3)     # a rattle
    for (x, y, rx, ry), q in zip(((24, 41, 18, 5), (22, 36, 13.6, 4.8), (23.4, 31, 9.6, 4.4)), (0, .2, .4)):
        g.part(g.ell(x + s * (.5 - q), y, rx, ry), SCALE, "round", bias=q)
        g.part(g.poly([(x - rx * .5, y + ry * .1), (x + rx * .5, y + ry * .1), (x + rx * .4, y + ry * .94), (x - rx * .4, y + ry * .94)]), BELLY, "bevel", bevel=1.4, bias=q - .3, line=False)
        for u in (-.3, -.1, .1, .3):
            g.crease([(x + rx * u, y + ry * .2), (x + rx * u, y + ry * .9)], -1, smooth=False)
        for u in (-.8, -.66, .66, .8):
            g.crease([(x + rx * u, y - ry * .2), (x + rx * u * 1.04, y + ry * .3)], 1, smooth=False)
    # body in bronze
    lean = 2.4 if wide else 0
    if dead:
        ribs(g, cx + lean * .6, 25 + t, 13, 11, 4)
        for d in (-1, 1):
            g.part(g.ell(cx + d * 6 + lean, 20 + t, 4, 3), VERD, "round", bias=.2)
    else:
        g.part(g.poly([(cx - 8 + lean, 18 + t), (cx + 8 + lean, 18 + t), (cx + 7 + lean * .6, 25 + t), (cx + 5.4, 31), (cx - 5.4, 31), (cx - 7 + lean * .6, 25 + t)]), GOLD, "bevel", bevel=3, bias=.1)
        g.part(g.ell(cx + lean * .7, 24.6 + t, 3.4), CRIMSON, "round", bias=.3)
        for d in (-1, 1):
            g.crease([(cx + d * 6 + lean, 20 + t), (cx + d * 4, 25 + t), (cx + d * 4.6, 30)], -1)
    def hand(x, y, d):
        g.part(g.ell(x, y, 2.4), BRONZESKIN, "round", bias=.5)
        for a in (-40, 0, 40):
            spike(g, x, y, 180 - a if y > 20 else a + 90 * d, 4, 1.4, GOLD, .6)
    pts = [((cx - 8 + lean, 20 + t), (8, 25 + t), (7, 31 + t - s))]
    pts += [((cx + 8 + lean, 20 + t), (41, 21), (51, 19))] if wide else [((cx + 8, 20 + t), (38, 25 + t), (38, 31 + t + s))]
    for k, q in enumerate(pts):
        g.part(g.limb(list(q), [5, 4.6, 4]), BRONZESKIN if not dead else OLDBONE, "round", bias=.1 + .3 * k)
        u = ((q[0][0] + 2 * q[1][0]) / 3, (q[0][1] + 2 * q[1][1]) / 3)
        g.part(g.ell(*u, 3, 2.4), GOLD, "round", bias=.3)
        hand(*q[2], 1 if k else -1)
    # the vipers
    hx, hy = cx + 1 + lean * 1.4, 14.6 + t
    for k in range(9):
        a = -112 + k * 28
        w = math.sin(p * 2.1 + k * 1.7) * 3
        P = along(hx, hy, a)
        ln = 11.6 + (k % 2) * 1.6 + 3.4 * (abs(a) > 60)
        tip = P(ln, w)
        g.part(g.limb([P(5, 0), P(ln * .62, -w * .8), tip], [3.4, 2.8, 2.4]), (SCALE, VENOM)[k % 2] if not dead else OLDBONE, "round", bias=.1)
        Q = along(*tip, a + w * 4)
        g.part(g.poly([Q(-1.6, -1.9), Q(1.4, -2), Q(3.8, 0), Q(1.4, 2), Q(-1.6, 1.9)]), (SCALE, VENOM)[k % 2] if not dead else OLDBONE, "round", bias=.6)
        g.px(*Q(1, 0), "#ff3838" if not dead else SOULEYE)
        if k % 3 == p % 3 and not dead:
            g.stroke([Q(3.8, 0), Q(6, .5)], "#ff5070", smooth=False)
    # the face: round, staring, tongue out
    if dead:
        skullhead(g, hx, hy, 8, open=3 if wide else 1)
    else:
        g.part(g.ell(hx, hy, 8.4, 8.2), BRONZESKIN, "round", bias=.5)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 3.4 + .4, hy - 1.6, 2.7, 2.5), WHITE, "round", bias=.8)
            g.part(g.ell(hx + d * 3.4 + .8, hy - 1.5, 1.3, 1.6), VENOM, "flat", bias=.4, line=False)
            g.dots([(hx + d * 3.4 + .8, hy - 2), (hx + d * 3.4 + .8, hy - 1.4)], "#08080e")
            g.crease([(hx + d * 6.6, hy - 5), (hx + d * 1.6, hy - 3.8)], -3, smooth=False)
        mouth(g, hx + .4, hy + 4.2, 10, 4.4 + 1.6 * wide, 4, BONE, CRIMSON)
        for d in (-1, 1):
            spike(g, hx + .4 + d * 4, hy + 5, d * 16, 5, 2, BONE, .6)
        g.part(g.limb([(hx + .4, hy + 4.6), (hx + 1, hy + 6.6), (hx + 1.6, hy + 8.4 + wide * 2)], [3, 2.8, 1.4]), FLESH, "round", bias=.3)
    if wide:     # what she sends: two vipers of venom
        mat = SOUL if dead else VENOM
        for y0, k in ((14, 1), (27, -1)):
            pts = [(54, 19), (62, y0 + 4 * k), (70, y0 - 3 * k), (79, y0 + 3 * k), (87, y0)]
            g.part(g.limb(pts, [2, 4, 4.6, 5, 4.4]), mat, "round", bias=.4)
            Q = along(87, y0, 84)
            g.part(g.poly([Q(-3, -3.6), Q(2, -4), Q(7, -1), Q(3, 0), Q(7, 1.4), Q(2, 4), Q(-3, 3.6)]), mat, "round", bias=.8)
            g.dots([Q(1, -1.6), Q(1.6, -1.6)], "#40080c" if not dead else "#ffffff")
    return g.image()


def septavius(p, dead=False):
    """The Ghost God: a king who never left his tomb, half of him mist, in a royal mantle with a lantern
    of the lair's dead. Raised, the mist is burnt off him and the bones have the crown."""
    wide = p == 3
    g = Look(wide, [(PALE, OLDBONE), (ROYAL, SHROUD), (GOLD, VERD), (SKY, SOUL)] if dead else None)
    t, s = (0, -1.4, .8, 0)[p], (0, 1.6, -1.6, 2)[p]
    cx, l = 23, 2.6 if wide else 0
    g.shadow_on_floor(cx, 45.6, 13, 1.8, 80)
    # the mantle behind, ermine at its edge
    rags(g, [(12 + l, 17 + t), (34 + l, 17 + t), (41 - s, 41 + t), (4 - s, 43 + t)], ROYAL, 4.6, 6, -.5, 3.4)
    # the mist he stands on, or the bones
    if dead:
        g.part(g.limb([(cx + l, 20 + t), (cx, 32 + t), (cx - 2 - s * .4, 38 + t)], [3.4, 3, 2]), OLDBONE, "round")
        rags(g, [(15 + l, 28 + t), (31 + l, 28 + t), (31 - s, 42 + t), (12 - s, 43 + t)], SHROUD, 6, 5, .5, 2.4)
        soulfire(g, cx - 2 - s * .5, 44 + t, 9, 14, p, 4)
        ribs(g, cx + l * .6, 25 + t, 14, 12, 4)
    else:
        g.part(g.poly([(14 + l, 18 + t), (32 + l, 18 + t), (33 + l * .5, 30 + t), (31, 37 + t), (27 - s, 41 + t), (22 - s, 38 + t), (15 - s * 1.6, 45 + t), (17 - s, 38 + t), (12, 35 + t), (12 + l * .5, 28 + t)], smooth=True), PALE, "bevel", bevel=5, bias=.2)
        for q in (-5, 0, 5):
            g.crease([(cx + q + l * .7, 24 + t), (cx + q * 1.1, 31 + t), (cx + q * .8 - s, 37 + t)], -1)
            g.crease([(cx + q + 1.4 + l * .7, 25 + t), (cx + q * 1.1 + 1.4, 32 + t)], 1)
    for d in (-1, 1):     # the mantle's front, its ermine
        g.part(g.poly([(cx + d * 4 + l, 15.6 + t), (cx + d * 13 + l, 18 + t), (cx + d * 15, 30 + t), (cx + d * 13 - s * .6, 40 + t), (cx + d * 9 - s * .6, 36 + t), (cx + d * 9, 26 + t)]), ROYAL, "bevel", bevel=2.8, bias=.3 - .4 * (d < 0))
        g.part(g.limb([(cx + d * 4 + l, 17 + t), (cx + d * 9.4, 26 + t), (cx + d * 9.6 - s * .5, 36 + t)], [3.4, 3, 2.2]), WHITE if not dead else ROT, "round", bias=.1)
        for x, y in ((6.6, 21), (9.4, 27), (9.6, 32)):
            g.dots([(cx + d * x + l * .4, y + t), (cx + d * x + l * .4, y + t + .6)], "#181828")
    g.part(g.poly([(cx - 10 + l, 17 + t), (cx + l, 21 + t), (cx + 10 + l, 17 + t), (cx + 7 + l, 14 + t), (cx - 7 + l, 14 + t)]), WHITE if not dead else ROT, "round", bias=.2)
    g.part(g.ell(cx + l, 20 + t, 2.4), GOLD, "round", bias=.4); g.part(g.ell(cx + l, 20 + t, 1.2), SKY, "round", bias=1)
    # the face
    hx, hy = cx + 1 + l * 1.5, 11 + t
    if dead:
        skullhead(g, hx, hy, 6.8, open=3 if wide else 0)
    else:
        for d in (-1, 1):
            g.part(g.limb([(hx + d * 5, hy - 3), (hx + d * 8.4, hy + 3), (hx + d * 6.6 - s * .5, hy + 9)], [4, 4, 1.4]), WHITE, "round", bias=-.1)     # long white hair
        g.part(g.poly([(hx - 6, hy - 4), (hx, hy - 7), (hx + 6, hy - 4), (hx + 6, hy + 2), (hx + 2.6, hy + 7.4), (hx - 2.6, hy + 7.4), (hx - 6, hy + 2)], smooth=True), PALE, "round", bias=.8)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 2.9 + .6, hy - .6, 1.7, 1.5), DARK, "flat", bias=-1, shadow=False); g.dots([(hx + d * 2.9 + .6, hy - .8), (hx + d * 2.9 + 1.2, hy - .8)], "#ff4848"); g.crease([(hx + d * 5, hy - 3.6), (hx + d * 1.4, hy - 2)], -2, smooth=False)
        g.part(g.ell(hx + .8, hy + 3.8, 1.6, 1.2 + 1.6 * wide), DARK, "flat", bias=-1, shadow=False)
    # the crown
    g.part(g.poly([(hx - 7, hy - 4), (hx - 9, hy - 11), (hx - 4.4, hy - 7.6), (hx - 2.6, hy - 13), (hx + .4, hy - 8), (hx + 3.6, hy - 13), (hx + 5.2, hy - 7.6), (hx + 9.6, hy - 11), (hx + 7.4, hy - 4), (hx, hy - 5.4)]), GOLD, "bevel", bevel=1.4, bias=.4)
    for q in (-4.6, .4, 5):
        g.part(g.ell(hx + q, hy - 6.6, 1.2), SKY, "round", bias=.9)
    if dead:
        soulfire(g, hx, hy - 9, 7, 9, p, 3)
    # hands: one raised, the other with the lantern
    g.part(g.limb([(13 + l, 20 + t), (6, 25 + t), (6 - wide * 2, 29 + t - s)], [6, 5.4, 4.4]), ROYAL, "round", bias=-.2)
    g.part(g.ell(6 - wide * 2, 30 + t - s, 2.4), PALE, "round", bias=.4)
    lx, ly = 5 - wide * 2, 38 + t - s
    g.part(g.ring(lx, ly - 5.4, 2, 1), GOLD, "round", bias=.3)
    g.part(g.poly([(lx - 4, ly - 3.6), (lx + 4, ly - 3.6), (lx + 3.4, ly + 4.4), (lx - 3.4, ly + 4.4)]), DARK, "flat", bias=.2)
    g.part(g.ell(lx, ly + .4, 2.6, 3.2), SKY, "round", bias=1.2, line=False)
    for d in (-1, 1):
        g.part(g.limb([(lx + d * 3.6, ly - 3), (lx + d * 3.2, ly + 4)], 1.2, smooth=False), GOLD, "round")
    for y in (-3.6, 4.6):
        g.part(g.poly([(lx - 4.8, ly + y - 1), (lx + 4.8, ly + y - 1), (lx + 4.2, ly + y + 1), (lx - 4.2, ly + y + 1)]), GOLD, "bevel", bevel=.8, bias=.3)
    if wide:
        g.part(g.limb([(33 + l, 20), (41, 20), (48, 16)], [6.4, 5.6, 4.4]), ROYAL, "round", bias=.3)
        for a in (30, 62, 94, 126):
            P = along(50, 16, a); g.part(g.limb([P(0, 0), P(3, .6), P(6, 0)], [2.2, 1.6, .7]), PALE, "round", bias=.5)
        for k, (x, y, r) in enumerate(((63, 9, 4.4), (75, 17, 5.4), (64, 28, 4.6), (87, 9, 3.6), (86, 29, 3.8))):     # the dead he sends
            g.part(g.limb([(x - r * 2.6, y + 1), (x - r, y - .6), (x, y)], [.8, r, r * 1.8]), SKY, "round", bias=-.2)
            g.part(g.ell(x, y, r, r * .94), SKY, "round", bias=.6)
            for d in (-.3, .4):
                g.part(g.ell(x + d * r, y - r * .1, r * .22, r * .3), DARK, "flat", bias=-1, line=False, shadow=False)
            g.part(g.ell(x + r * .1, y + r * .5, r * .2, r * .24), DARK, "flat", bias=-1, line=False, shadow=False)
    else:
        g.part(g.limb([(33, 20 + t), (40, 23 + t), (41, 16 + t + s * .6)], [6.4, 5.8, 4.4]), ROYAL, "round", bias=.3)
        for a in (-40, -10, 20, 50):
            P = along(41, 15 + t + s * .6, a); g.part(g.limb([P(0, 0), P(3, .6), P(5.6, 0)], [2.2, 1.6, .7]), PALE, "round", bias=.5)
        star(g, 42, 6 + t + s * .6, 3.6, SKY, p * 22, .9)
    return g.image()


RAINBOW = ((FIRE, "#ffbc34"), (SKY, "#c8f0ff"), (LEAF, "#98d868"), (VIOLET, "#b88cff"))


def limon(p, dead=False):
    """The Sprite God: a body of cut crystal, half ember and half ice, the four sprites' colours turning
    round it. Raised, the colours are gone out of it."""
    wide = p == 3
    grey = [(FIRE, SHROUD), (ORANGE, SHROUD), (SKY, VERD), (BLUE, VERD), (LEAF, ROT), (VIOLET, SHROUD), (WHITE, OLDBONE), (GOLD, OLDBONE), (YELLOW, OLDBONE)]
    g = Look(wide, grey if dead else None)
    t, s = (0, -1.2, 1, 0)[p], (0, 1.4, -1.4, 0)[p]
    cx, cy, l = 23, 25 + t, 2.4 if wide else 0
    g.shadow_on_floor(cx, 45.6, 12, 1.8, 90)
    # the ring of elements, the far half
    turn = p * 30 + (15 if wide else 0)
    orb = [(cx + 20 * math.cos(math.radians(a + turn)), cy + 1 + 7 * math.sin(math.radians(a + turn)), k) for k, a in enumerate((0, 90, 180, 270))]

    def el(x, y, k):
        m = RAINBOW[k][0]
        if k == 0:
            flame(g, x, y + 4, 10, 7, p, m, 3, .2)
        elif k == 1:
            for a in (0, 60, 120, 180, 240, 300):
                crystal(g, x, y, a, 5, 2.2, m, .2)
        elif k == 2:
            for a in (-50, 0, 50):
                P = along(x, y + 3, a); g.part(g.poly([P(0, 0), P(4, -2.2), P(8, 0), P(4, 2.2)], smooth=True), m, "bevel", bevel=1, bias=.4)
        else:
            star(g, x, y, 5.4, m, 20, .5, n=5)
    for x, y, k in orb:
        if y < cy + 1:
            el(x, y, k)
    g.part(g.ring(cx, cy + 1, 20, 1.4, ry=7, a0=180, a1=360), GOLD, "round", bias=-.3)
    # hair: a crest of crystal
    hx, hy = cx + 1 + l, 15.6 + t
    for k, (a, ln) in enumerate(((-64, 12), (-38, 13.6), (-12, 14), (14, 14), (40, 13.6), (66, 12))):
        crystal(g, hx, hy - 1, a + s, ln, 5.4, (FIRE, ORANGE, YELLOW, WHITE, SKY, BLUE)[k], .1)
    # legs come to points
    for d, m in ((-1, FIRE), (1, BLUE)):
        g.part(g.poly([(cx + d * 1 + l * .3, 30 + t), (cx + d * 8 + l * .3, 30 + t), (cx + d * 6 - s * d, 37 + t), (cx + d * 4 - s * 1.4 * d, 45), (cx + d * 2, 37 + t)]), m, "bevel", bevel=2, bias=.1)
        g.crease([(cx + d * 5 + l * .3, 31 + t), (cx + d * 4.4 - s * d, 41 + t)], 1, smooth=False)
    # the body: two halves
    for d, m in ((-1, FIRE), (1, SKY)):
        g.part(g.poly([(cx + l, 19 + t), (cx + d * 9 + l, 19.6 + t), (cx + d * 11 + l * .6, 24 + t), (cx + d * 6, 31 + t), (cx, 34 + t)]), m, "bevel", bevel=3, bias=-.1)
        g.part(g.poly([(cx + d * 3 + l, 20 + t), (cx + d * 8.6 + l, 20.4 + t), (cx + d * 6 + l * .6, 25 + t)]), m, "flat", bias=1.2, line=False, shadow=False)
        g.crease([(cx + d * 6 + l * .6, 25 + t), (cx + d * 4, 31 + t)], 1, smooth=False)
    star(g, cx + l * .6, 25.4 + t, 5.6, WHITE if not dead else SOUL, 0, .9, inner=.4)
    if dead:
        crack(g, [(cx + 1, 19 + t), (cx + 4, 22 + t), (cx + 2, 28 + t), (cx + 5, 32 + t)])
        crack(g, [(cx - 3, 28 + t), (cx - 7, 25 + t), (cx - 10, 26 + t)])
    # the head, the same
    for d, m in ((-1, ORANGE), (1, SKY)):
        g.part(g.poly([(hx, hy - 7), (hx + d * 5.4, hy - 6), (hx + d * 8.4, hy), (hx + d * 5.4, hy + 6), (hx, hy + 8)]), m, "bevel", bevel=2.6, bias=.4)
    for d, c in ((-1, CRIMSON), (1, BLUE)):
        g.part(g.poly([(hx + d * 1.6 + .4, hy - .6), (hx + d * 6 + .4, hy - 3), (hx + d * 5.4 + .4, hy + 1.6), (hx + d * 2.4 + .4, hy + 2)]), WHITE if not dead else SOUL, "flat", bias=1.6)
        if not dead:
            g.dots([(hx + d * 3.8 + .6, hy - .6), (hx + d * 3.8 + .6, hy)], "#0a0810")
    if wide:
        mouth(g, hx + .6, hy + 4.6, 5, 3, 3)
    else:
        g.crease([(hx - 1.6, hy + 4.4), (hx + .8, hy + 5), (hx + 3, hy + 4.2)], -3)
    # hands float free of the arms
    for d, m in ((-1, FIRE), (1, SKY)):
        x, y = (cx + d * 15, 27 + t - s * d) if not (wide and d > 0) else (42, 20)
        for a in ((150, 180, 210) if not (wide and d > 0) else (50, 90, 130)):
            crystal(g, x, y, a - 10 * d, 6.4, 3, m, .3)
        g.part(g.poly([(x, y - 4.4), (x + 3.6, y), (x, y + 4), (x - 3.6, y)]), m, "bevel", bevel=1.6, bias=.4)
    for x, y, k in orb:
        if y >= cy + 1 and not (wide and k in (0, 1) and x > cx):
            el(x, y, k)
    if wide:     # all four at once
        for k, (y0, y1) in enumerate(((22, 8), (21, 17), (19, 27), (18, 36))):
            m = RAINBOW[k][0] if not dead else SOUL
            g.part(g.limb([(48, 20), (64, y0 + (y1 - y0) * .8), (86, y1)], [1.2, 3.4, 4.6]), m, "round", bias=.3)
            star(g, 86, y1, 6, m, k * 20, .8)
    return g.image()


SPRITES = {
    "Elder Dreadstump the Pirate King": dreadstump, "Elder Arachna the Spider Queen": arachna,
    "Elder Mixcoatl the Masked God": mixcoatl, "Elder Stheno the Snake Queen": stheno,
    "Elder Septavius the Ghost God": septavius, "Elder Limon the Sprite God": limon,
}
