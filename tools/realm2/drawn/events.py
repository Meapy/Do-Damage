"""The Gilded Thief, the Starborn Colossus, the Blight Mother and the Rime Herald at 80x80, and what
each brings with it."""
import math

from ice_tomb import dead

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .lands2 import chest
from .lands3 import CAP, COSMOS, ROT, SPORE, STARLIGHT, cap

VELVET = ramp("#14041c", "#3c0c48", "#6c1c74", "#a038a0", "#dc78cc", "#ffd0f0")
RAVEN = ramp("#060408", "#140e18", "#28202c", "#443848", "#6c6070", "#a49cac")
GLOW = ramp("#3c4c0c", "#84a02c", "#c0dc58", "#ecfc98", "#ffffe0", "#ffffff")
KING = ramp("#04102c", "#0e2c6c", "#1c54b0", "#3c8ce8", "#90ccff", "#f0fcff")
RIME = ramp("#1c4c78", "#4498cc", "#88d0f4", "#ccf4ff", "#ffffff", "#ffffff")
ERMINE = ramp("#404c64", "#8c9cb8", "#c0d0e4", "#eaf4fc", "#ffffff", "#ffffff")


# ---- the Gilded Thief

def gilded_thief(p):
    """A mask, a feather and somebody else's fortune."""
    g = big(); b = Man(g, p, 24, .98, 2.6, .4)
    s = b.s
    g.part(g.poly([(2, 34), (3.4, 23), (10, 16.6), (17, 20), (19, 31), (15, 40), (6, 40.6)], smooth=True), LEATHER, "round", bias=.1)     # the sack
    for x, y in ((6, 19.4), (10, 16.4), (13.6, 18), (9, 20)):
        g.part(g.ell(x, y, 2.8, 2.2), GOLD, "round", bias=.3)
    g.part(g.ell(12, 14.4, 1.8), RED, "round", bias=.8); g.part(g.limb([(6, 17), (5, 11), (8, 10)], [1.4, 1.6, 1]), GOLD, "round", bias=.4)
    g.stroke([(4, 23), (10, 25), (17, 23)], "#dccfae"); g.crease([(6, 29), (12, 32), (17, 29)], -1)
    b.cape(VELVET, 14, 44, -.4)
    b.legs(RAVEN, LEATHER, 4.8)
    b.arm(-1, VELVET, (b.cx - 9, b.sy + 5), LEATHER, 4.8)
    b.torso(VELVET, 7.2, 5, .1)
    g.part(g.poly([(b.cx - 3.4 + b.lean, b.sy - 3), (b.cx + 4 + b.lean, b.sy - 3), (b.cx + 3, b.hip), (b.cx - 2, b.hip)]), GOLD, "bevel", bevel=1.4)
    for y in (0, 3, 6, 9):
        g.dots([(b.cx + .4 + b.lean * .6, b.sy + y)], "#744610")
    g.part(g.poly([(b.cx - 6.4, 31), (b.cx + 6.4, 31), (b.cx + 9 - s, 40), (b.cx + 4, 37), (b.cx - 3, 37), (b.cx - 9 - s, 40.6)]), VELVET, "bevel", bevel=1.6, bias=.2)
    g.stroke([(b.cx - 8 - s, 39), (b.cx - 3, 36), (b.cx + 4, 36), (b.cx + 8 - s, 39)], "#f0bc44", smooth=False)
    b.belt(RAVEN, GOLD, w=5.6)
    for d in (-1, 1):
        g.part(g.poly([(b.cx + d * 1 + b.lean, b.sy - 1), (b.cx + d * 9 + b.lean, b.sy - 5), (b.cx + d * 8 + b.lean, b.sy + 1)]), VELVET, "bevel", bevel=1.2, bias=.5)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 6, y - 4), (x + 5, y - 4), (x + 5.6, y + 3), (x - 4, y + 6), (x - 7, y + 5)]), RAVEN, "bevel", bevel=1.6)
    b.head(SKIN, 4.9, 5.7, .5)
    g.part(g.poly([(x - 4.8, y - 2.4), (x + 5.6, y - 2.4), (x + 6, y + .6), (x + 3, y + 1.6), (x + 1, y + .2), (x - 2, y + 1.6), (x - 4.8, y + .6)]), GOLD, "bevel", bevel=1, bias=.1)
    lit(g, x - 2.4, y - 1, "#38104a", 3, 2); lit(g, x + 2.4, y - 1, "#38104a", 3, 2)
    g.stroke([(x - .8, y + 3), (x + 1, y + 3.8), (x + 3.6, y + 2.4)], "#8c4c30", smooth=False)
    g.part(g.poly([(x - 9.6, y - 1.4), (x - 5, y - 8), (x, y - 6.6), (x + 5, y - 9), (x + 10, y - 2), (x + 4, y - 4), (x - 3, y - 3.6)]), RAVEN, "bevel", bevel=1.8, bias=.6)
    g.stroke([(x - 8.4, y - 2.4), (x - 3, y - 4.4), (x + 4, y - 4.8), (x + 8.8, y - 3)], "#f0bc44", smooth=False)
    g.part(g.limb([(x - 4, y - 5.6), (x - 9, y - 10), (x - 14, y - 9), (x - 16, y - 5)], [2, 4.4, 3.8, .8]), CRIMSON, "round", bias=.5); g.stroke([(x - 5, y - 6), (x - 10, y - 9), (x - 14, y - 7.4)], "#ffc4cc")
    if p == 3:
        h = (b.cx + 15, b.sy - 1); b.arm(1, VELVET, h, LEATHER, 4.8)
        for (cx, cy), r in (((h[0] + 4, h[1] - 6), 2.8), ((h[0] + 6.6, h[1]), 3), ((h[0] + 3, h[1] + 6), 2.6), ((h[0], h[1] - 11), 2.2)):
            g.part(g.ell(cx, cy, r), GOLD, "round", bias=.5); g.part(g.ell(cx, cy, r * .5), GOLD, "flat", bias=-.8, line=False, shadow=False)
    else:
        h = b.at(1, 5, 8); blade(g, *h, 20, 20, 2.6, STEEL, GOLD, guard=3); g.part(g.ring(h[0] + .5, h[1], 3.2, 1.4), GOLD, "round", bias=.2); b.arm(1, VELVET, h, LEATHER, 4.8)
    return g.image()


def gilded_coffer(p):
    """Three of them are treasure."""
    g = fig(); g.shadow_on_floor(24, 45.4, 18, 2, 110)
    for x, y in ((6, 44), (41, 44), (36, 45.4), (12, 45.4)):
        g.part(g.ell(x, y, 3, 1.8), GOLD, "round", bias=.4)
    chest(g, 24, 45, 33, 16, (3, 3, 3, 5)[p], VELVET, GOLD)
    return g.image()


def gilded_mimic(p):
    """One of them isn't."""
    if p == 0:
        return gilded_coffer(0)
    g = fig(); g.shadow_on_floor(24, 45.4, 18, 2, 110)
    for x, y in ((6, 44), (41, 44), (12, 45.4)):
        g.part(g.ell(x, y, 3, 1.8), GOLD, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 10, 40), (24 + d * 13 + (p == 1) * 2, 45)], [6, 4], smooth=False), VELVET, "round"); spike(g, 24 + d * 13 + (p == 1) * 2, 44, 110, 4, 2)
    chest(g, 24, 43 - (p == 1), 33, 14, (0, 9, 11, 16)[p], VELVET, GOLD, eye="#ff4c6c")
    return g.image()


# ---- the Starborn Colossus

NEBULA = ramp("#1c0c4c", "#5024a0", "#9050dc", "#cc90ff", "#f0d4ff", "#ffffff")


def colossus(p):
    """A giant the night sky was cut out of: plates of starlight over the dark, a sun for a heart."""
    g = big(); t = (0, .8, 0, 0)[p]; s = (0, 1.4, -1.4, 0)[p]; hit = p == 3
    g.shadow_on_floor(24, 45.4, 17, 2, 110)
    def plate(pts, b=.2, m=STARLIGHT, bv=1.8):
        g.part(g.poly(pts), m, "bevel", bevel=bv, bias=b - .7)
    for d in (-1, 1):
        x = 24 + d * 7.4 + (s if d > 0 else -s)
        g.part(g.limb([(24 + d * 5, 30), (x, 42)], [8, 7]), COSMOS, "round", bias=-.1)
        plate([(x - 3.6, 33), (x + 3.6, 33), (x + 4.4, 40), (x - 4.4, 40)], -.1 - .4 * (d > 0)); plate([(x - 4.6, 41), (x + 4.6, 41), (x + 6, 45.6), (x - 6, 45.6)], .1 - .4 * (d > 0))
    g.part(g.poly([(9, 14 + t), (17, 9 + t), (31, 9 + t), (39, 14 + t), (36, 25 + t), (30, 32 + t), (18, 32 + t), (12, 25 + t)]), COSMOS, "bevel", bevel=5, bias=.1)
    for x, y in ((14, 17), (34, 18), (17, 25), (31, 26), (21, 30), (27, 29), (36, 14), (12, 14)):
        g.px(x, y + t, "#ffffff")
    for pts in ([(14, 17), (17, 25), (21, 30)], [(34, 18), (31, 26), (27, 29)]):
        g.stroke([(x, y + t) for x, y in pts], "#6c84dc", 180, smooth=False)
    g.halo(24, 21 + t, 11 + 3 * hit, "#cc90ff", 130)
    star(g, 24, 21 + t, 8.6 + hit * 2, NEBULA, 45 + p * 8, .1); star(g, 24, 21 + t, 9.6 + hit * 3, STARLIGHT, p * 8, .5, inner=.3); g.part(g.ell(24, 21 + t, 2.8), WHITE, "round", bias=1, line=False, shadow=False)
    for d in (-1, 1):
        e, h = (24 + d * 18.6, 24 + t), (24 + d * 18, 35 + t)
        g.part(g.limb([(24 + d * 15, 14 + t), e, h], [8.4, 7, 7]), COSMOS, "round", bias=.1 - .4 * (d > 0))
        plate([(h[0] - 4, h[1] - 6), (h[0] + 4, h[1] - 6), (h[0] + 5, h[1] + 2), (h[0] + 3, h[1] + 6), (h[0] - 3, h[1] + 6), (h[0] - 5, h[1] + 2)], .2 - .4 * (d > 0))
        for q in (-1.4, 1.4):
            g.crease([(h[0] + q, h[1] + 1), (h[0] + q, h[1] + 5)], -1, smooth=False)
        if hit:
            star(g, h[0], h[1], 6.4, STARLIGHT, 20, .8)
        plate([(24 + d * 9, 13 + t), (24 + d * 12, 6 + t), (24 + d * 20, 7 + t), (24 + d * 23, 14 + t), (24 + d * 19, 19 + t), (24 + d * 13, 18 + t)], .4 - .5 * (d > 0), bv=2.4)
        for u, a, ln in ((21, 62, 6), (12.4, 6, 6.4), (17, 30, 10.4)):
            crystal(g, 24 + d * u, 9.4 + t, d * a, ln, 4.2, NEBULA, .1)
    g.part(g.poly([(17.6, 10 + t), (18.4, 3 + t), (24, 0.8 + t), (29.6, 3 + t), (30.4, 10 + t), (24, 14.6 + t)]), STARLIGHT, "bevel", bevel=2, bias=-.2)
    g.part(g.poly([(19.4, 6 + t), (24, 8 + t), (28.6, 6 + t), (28, 9.4 + t), (24, 11 + t), (20, 9.4 + t)]), DARK, "flat", bias=-1)
    eyes(g, 20.6, 7.2 + t, "#cc90ff" if not hit else "#ffffff", 5, 3, 2)
    star(g, 24, 3.4 + t, 3, YELLOW, 0, .8)
    return g.image()


def star_satellite(p):
    """A small moon with an eye, ringed."""
    g, t = fig(), (0, -1, 1, 0)[p]
    turn = (0, 10, 20, 0)[p]
    g.part(g.ring(24, 24 + t, 22, 3, ry=7, a0=180, a1=360), NEBULA, "round", bias=.1)
    g.part(g.ell(24, 24 + t, 14), STARLIGHT, "round", bias=-.7)
    for x, y, r in ((15, 17, 2.4), (32, 15, 2), (14, 31, 2)):
        g.part(g.ell(x, y + t, r), STARLIGHT, "round", bias=-1.6, line=False)
    g.part(g.ell(25, 23 + t, 8.4), COSMOS, "round", bias=0); g.part(g.ell(25, 23 + t, 5.4 + (p == 3)), NEBULA if p != 3 else YELLOW, "round", bias=.5); g.part(g.ell(25, 23 + t, 2.4), DARK, "flat", bias=-1.4, line=False, shadow=False)
    g.dots([(22, 19 + t), (23, 19 + t), (22, 20 + t)], "#ffffff")
    g.part(g.ring(24, 24 + t, 22, 3, ry=7, a0=0, a1=180), NEBULA, "round", bias=.6)
    for a in (20 + turn, 140 + turn):
        q = math.radians(a); star(g, 24 + math.cos(q) * 21, 24 + t + math.sin(q) * 6.6, 4.4, YELLOW, 0, .6)
    return g.image()


def star_fragment(p):
    """A chip off the Colossus, running about on its own."""
    g, t = fig(), (0, -2, 1, -1)[p]
    P = along(24, 25 + t, (18, 26, 10, 40)[p])
    for d, a in ((-1, 150), (1, 205)):
        crystal(g, *P(-4, d * 5), (18, 26, 10, 40)[p] + a, 14, 7, COSMOS, .3)
    for d in (-1, 1):
        crystal(g, *P(-2, d * 6), (18, 26, 10, 40)[p] + d * 42, 16, 8, SKY)
    g.part(g.poly([P(22, 0), P(9, -8), P(-8, -7), P(-15, 0), P(-8, 7), P(9, 8)]), STARLIGHT, "bevel", bevel=4, bias=-.3)
    g.crease([P(20, 0), P(6, -2), P(-12, 0)], -1, smooth=False)
    g.halo(24, 25 + t, 6, "#cc90ff", 150)
    for q in (-3.4, 3.4):
        ex, ey = P(1, q); g.part(g.ell(ex, ey, 2.4, 2.8), COSMOS, "flat", bias=-1, line=False, shadow=False); g.px(ex, ey - 1, "#ffffff")
    if p == 3:
        star(g, *P(20, 0), 8, YELLOW, 20, .8)
    return g.image()


# ---- the Blight Mother

def blight_mother(p):
    """The grove's oldest toadstool: what the rest of them grew from, and it hasn't stopped growing."""
    g = big(); q = (0, .8, -.4, 1.6)[p]; hit = p == 3
    g.shadow_on_floor(24, 45.4, 19, 2, 110)
    for x, a, w in ((7, 43, -.4), (13, 45, .1), (35, 45, .1), (42, 43.4, -.4), (24, 45.6, .3)):
        g.part(g.limb([(24 + (x - 24) * .4, 38), (24 + (x - 24) * .8, 40), (x, a)], [7, 5, 1.6]), ROT, "round", bias=w)
    for x, y, w, h in ((8, 38, 5.6, 5), (41, 39, 5, 4.6)):
        g.part(g.limb([(x + (24 - x) * .1, 44), (x, y - 1)], [3, 2.6], smooth=False), MUSH, "round", bias=-.3); cap(g, x, y, w, h, spots=3)
    g.part(g.poly([(12, 24), (36, 24), (38, 33 + q * .4), (35, 42), (24, 45), (13, 42), (10, 33 + q * .4)], smooth=True), GLOW, "round", bias=-.3)
    for x in (13, 17.4, 31, 35):
        g.crease([(24 + (x - 24) * .9, 27), (x, 34), (24 + (x - 24) * .84, 41)], -1)
    for x, y, r in ((14, 37, 1.6), (34, 38, 1.8), (29, 42, 1.2), (19, 42, 1.3)):
        g.part(g.ell(x, y, r), CAP, "round", bias=.4)
    g.part(g.poly([(13, 24), (35, 24), (38, 27), (33, 31), (30, 28.4), (26.4, 32), (23, 28.4), (18, 31.4), (15.4, 28), (10, 29)]), MUSH, "bevel", bevel=1.6, bias=-.1)     # her skirt
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 2.4, 33.6), (24 + d * 8.6, 31), (24 + d * 9, 35.4), (24 + d * 4.6, 36.8)]), DARK, "flat", bias=-1); g.halo(24 + d * 6, 34, 3.6, "#ff4cb0", 130); lit(g, 24 + d * 6 - .8, 33.6, "#ff74cc", 3, 2)
    mouth(g, 24, 40 + .3 * hit, 10 + hit * 2, 3 + 3.6 * hit, 6, inside=VELVET)
    y = 24 - q
    g.part(g.ell(24, y, 20.6, 5), MUSH, "round", bias=-.9)
    for k in range(-8, 9):
        g.stroke([(24 + k * 1.2, y + 1), (24 + k * 2.4, y + 4 - abs(k) * .28)], "#7c6c5c", 200, smooth=False)
    g.part(g.poly([(1.6, y + .6), (2.6, y - 7), (8, y - 14.6), (16, y - 19.6), (25, y - 21.4), (33, y - 19), (40, y - 14), (45.4, y - 6.4), (46.4, y + .6), (38, y - 1.4), (24, y - 2.4), (10, y - 1.4)], smooth=False), CAP, "round", bias=0, gain=1.15)
    for x, dy, r in ((14, -11.6, 3.4), (25, -16.6, 3.8), (36, -11, 3), (24, -8, 2.6), (7.6, -5.4, 2.2), (41, -5, 2), (31.6, -5.4, 1.8), (16.6, -5, 1.8), (18, -17.4, 1.6), (33, -16, 1.5)):
        g.part(g.ell(x, y + dy, r, r * .8), GLOW, "round", bias=.3, shadow=False)
    for x, dy, w, h in ((11, -15.6, 4.6, 4), (37.4, -15.4, 4.2, 3.6)):
        g.part(g.limb([(x, y + dy + 4), (x, y + dy)], 2, smooth=False), MUSH, "round"); cap(g, x, y + dy + .6, w, h, spots=2)
    if hit:
        for x, yy, r in ((14, y - 21, 2.2), (20, y - 21.4, 1.6), (32, y - 21, 2), (40, y - 17.6, 1.7), (5, y - 14, 1.8)):
            g.part(g.ell(x, max(2.4, yy), r), GLOW, "round", bias=.6)
    return g.image()


def spore_pod(p):
    """It swells, and then it doesn't."""
    g = fig(); w, h = ((13, 30), (14, 29), (12.6, 31), (16, 33))[p]
    g.shadow_on_floor(24, 45.4, 14, 1.8, 100)
    top = 44 - h
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 6, 40), (24 + d * 14, 42), (24 + d * 18, 45)], [6, 4, 1]), ROT, "round", bias=.1 - .4 * (d > 0))
    g.part(g.ell(24, 44 - h * .46, w, h * .47), GLOW, "round", bias=-.4)
    g.halo(24, 30, 9, "#ffffe0", 110)
    for d in (-1, 0, 1):
        g.crease([(24 + d * 3, top + 5), (24 + d * w * .66, 44 - h * .46), (24 + d * 3.4, 42)], -1)
    for x, y in ((19, 27), (28, 25), (24, 34), (30, 34), (18, 36)):
        g.part(g.ell(x, y, 1.9), ROT, "round", bias=.9, line=False)
    for d in (-1, 1):     # its husk, opening
        o = d * (2 + 4 * (p == 3))
        g.part(g.poly([(24 + d * 2, 45), (24 + d * (w + 1), 40), (24 + d * (w + 2.6), 30), (24 + d * (w - 1) + o, 20), (24 + d * (w - 4), 28), (24 + d * 6, 38)]), ROT, "bevel", bevel=2, bias=.3 - .4 * (d > 0))
    cap(g, 24, top + 7, 13, 9, spots=5)
    return g.image()


def sporeling(p):
    """A very young toadstool with a blade of grass."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 22, .8, 8)
    b.legs(MUSH, ROT, 5)
    b.arm(-1, MUSH, b.at(-1, -3, 7), None, 4.4)
    b.torso(MUSH, 7, 7, .1, 4, "round")
    g.part(g.poly([(b.cx - 6, 30), (b.cx + 6, 30), (b.cx + 7, 37), (b.cx + 3, 35), (b.cx, 38), (b.cx - 3, 35), (b.cx - 7, 37)]), LEAF, "bevel", bevel=1.4)
    x, y = b.hx, b.hy + 1
    g.part(g.ell(x, y, 8, 7), MUSH, "round", bias=.3)
    for ex in (-3, 4):
        g.dots([(x + ex, y), (x + ex + 1, y), (x + ex, y + 1), (x + ex + 1, y + 1), (x + ex, y + 2), (x + ex + 1, y + 2)], "#2c1430"); g.px(x + ex, y, "#ffffff")
    g.dots([(x - 5, y + 4), (x - 4, y + 4), (x + 6, y + 4), (x + 7, y + 4)], "#eca4d8")
    if wide:
        g.part(g.ell(x + 1.6, y + 5, 2, 1.6), CRIMSON, "flat", bias=-1, line=False, shadow=False)
    else:
        g.stroke([(x, y + 4), (x + 1, y + 5), (x + 2, y + 4)], "#2c1430", smooth=False)
    cap(g, x, y - 3, 15, 13)
    if wide:
        P, ln = along(38, 32, 84), 34; b.arm(1, MUSH, (39, 32), None, 4.4)
    else:
        h = b.at(1, 5, 5); P, ln = along(*h, 14), 27; b.arm(1, MUSH, h, None, 4.4)
    g.part(g.poly([P(-4, -1), P(ln * .5, -3), P(ln, 1), P(ln * .5, 2.4), P(-4, 1)]), LEAF, "bevel", bevel=1.2, bias=.4); g.stroke([P(0, 0), P(ln * .8, 0)], "#e0ffb0", smooth=False)
    g.part(g.ell(*P(0, 0), 2.6), MUSH, "round", bias=.5)
    return g.image()


# ---- the Rime Herald

def rime_herald(p):
    """The king the cold sends first: a crown, a beard of frost, an ermine mantle, a staff of ice."""
    g = big(); b = Man(g, p, 22, 1.16, 3)
    hit = p == 3
    l, s = b.lean, b.s
    for x, a, ln in ((7, -30, 13), (12, -16, 17), (33, 18, 15)):     # ice standing at his back
        crystal(g, x + l, 24, a, ln, 4.6, RIME, -.6)
    g.part(g.poly([(b.cx - 10 + l, b.sy - 3), (b.cx + 10 + l, b.sy - 3), (b.cx + 14, 38), (b.cx + 17 + s * .4, 45), (b.cx - 19 + s * .4, 45), (b.cx - 14, 34)]), KING, "bevel", bevel=4, bias=-.4)
    for k in range(9):
        g.part(g.ell(b.cx - 18 + s * .4 + k * 4.3, 44.4, 2.7, 1.9), ERMINE, "round", bias=.1)
    b.robe(ERMINE, 6, 7.6, 44, bias=-.3)
    g.part(g.poly([(b.cx - 2.4, b.hip), (b.cx + 3, b.hip), (b.cx + 3.6, 44), (b.cx - 3, 44)]), KING, "bevel", bevel=1.2, bias=.2)
    for y in (35, 39):
        g.part(g.poly([(b.cx + .3, y - 1.7), (b.cx + 1.8, y), (b.cx + .3, y + 1.7), (b.cx - 1.2, y)]), GOLD, "flat", bias=.8)
    for d in (-1, 1):
        g.part(g.poly([(b.cx + d * 4 + l, b.sy - 3), (b.cx + d * 10.6 + l, b.sy - 3), (b.cx + d * 11, 34), (b.cx + d * 12 + s * .3, 43.6), (b.cx + d * 7.4, 43.6), (b.cx + d * 5.4, 32)]), KING, "bevel", bevel=2.2, bias=.4 - .6 * (d > 0))
        g.stroke([(b.cx + d * 4.6 + l, b.sy), (b.cx + d * 5.6, 32), (b.cx + d * 7.6, 43)], "#f0bc44", smooth=False)
    b.belt(GOLD, SKY, w=5.6)
    b.arm(-1, KING, b.at(-1, -4, 11), RIME, 6)
    for k, (dx, dy) in enumerate(((-11, 1), (-9, -2.4), (-5, -3.4), (5, -3.4), (9, -2.4), (11, 1), (-7, 1.6), (7, 1.6), (-2.6, 1), (2.6, 1))):
        g.part(g.ell(b.cx + dx + l, b.sy + dy, 3.5, 3), ERMINE, "round", bias=.1)
        if k % 3 == 0:
            g.dots([(b.cx + dx + l, b.sy + dy), (b.cx + dx + l, b.sy + dy + 1)], "#141c34")
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 6.4, y - 4), (x + 6.4, y - 4), (x + 7.4, y + 6), (x, y + 8), (x - 7.4, y + 6)]), ERMINE, "bevel", bevel=1.6, bias=-.5)
    b.head(RIME, 5, 5.8, 0)
    g.part(g.poly([(x - 5.4, y + 1.4), (x - 1, y + 1), (x + .4, y + 2), (x + 2, y + 1), (x + 6, y + 1.4), (x + 5.4, y + 8), (x + 3, y + 12), (x + .6, y + 18), (x - 2, y + 12.6), (x - 5, y + 8)]), ERMINE, "bevel", bevel=1.8, bias=.3)
    for q in (-2.4, .4, 3):
        g.crease([(x + q, y + 4), (x + q * .5 + .3, y + 14)], -1)
    g.stroke([(x - 3.4, y - 2.4), (x - .6, y - 1.4)], "#ffffff", smooth=False); g.stroke([(x + 5, y - 2.4), (x + 2.2, y - 1.4)], "#ffffff", smooth=False)
    lit(g, x - 2.8, y - .8, "#10e0ff", 3, 2); lit(g, x + 2.2, y - .8, "#10e0ff", 3, 2)
    g.part(g.poly([(x - 6.6, y - 3), (x - 7.6, y - 9.6), (x - 4.2, y - 6.8), (x - 2.6, y - 12), (x + .2, y - 7), (x + 3, y - 12), (x + 4.6, y - 6.8), (x + 8, y - 9.6), (x + 6.8, y - 3), (x, y - 4.2)]), GOLD, "bevel", bevel=1.3, bias=.3)
    for dx, dy in ((-4.4, -4.8), (.2, -5.6), (4.8, -4.8)):
        g.part(g.ell(x + dx, y + dy, 1.2), CYAN, "round", bias=.5)
    sx = b.cx + 17
    P = along(sx, 27, 12 if hit else 3)
    g.part(g.limb([P(-18, 0), P(13, 0)], 2.2, smooth=False), STEEL, "round", bias=-.1)
    for u in (-9, 5):
        g.part(g.ell(*P(u, 0), 1.8, 1.4), GOLD, "round", bias=.2)
    top = P(16, 0)
    g.halo(*top, 9 + 3 * hit, "#88ecff", 120)
    for a, ln in ((-62, 7), (62, 7), (-30, 9.4), (30, 9.4), (0, 10 if not hit else 11)):
        crystal(g, *P(13, 0), a + (12 if hit else 3), ln, 3.4, RIME, .1)
    if hit:
        star(g, *top, 8, RIME, 20, .8); star(g, *top, 5, WHITE, 65, .8)
    b.arm(1, KING, P(0, 0), RIME, 6)
    return g.image()


def herald_sarcophagus(p):
    """A coffin of blue ice in a gold frame, somebody's face still showing."""
    g = fig(); sh = (0, 1, -1, 0)[p]
    g.shadow_on_floor(24, 45.4, 15, 2, 110)
    for x, a, ln in ((9, -26, 14), (39, 24, 13), (6, -44, 8), (42, 44, 8)):
        crystal(g, x, 45, a, ln, 6, RIME, -.3)
    g.part(g.poly([(24 + sh, 2), (34 + sh, 6), (39, 17), (35, 45.6), (13, 45.6), (9, 17), (14 + sh, 6)]), GOLD, "bevel", bevel=2.2, bias=-.1)
    g.part(g.poly([(24 + sh, 5), (32 + sh, 8.6), (35.6, 18), (32, 42.6), (16, 42.6), (12.4, 18), (16 + sh, 8.6)]), KING, "bevel", bevel=3, bias=.3)
    g.part(g.poly([(17, 13), (24, 9), (31, 13), (32, 21), (28, 26), (20, 26), (16, 21)]), GOLD, "bevel", bevel=1.4, bias=.1)
    g.part(g.ell(24, 18, 5, 6.4), RIME, "round", bias=-.3)
    for ex in (20, 26):
        g.dots([(ex, 17), (ex + 1, 17), (ex + 2, 17)], "#0e2c6c")
        if p == 3:
            lit(g, ex, 17, "#ffffff", 3, 2, None)
    g.stroke([(22, 21), (26, 21)], "#1c4c78", smooth=False)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 10, 26), (24 + d * 6, 31), (24 - d * 4, 29)], [4, 4, 3.4]), RIME, "round", bias=-.3 - .3 * (d > 0))
    star(g, 24, 30, 4, GOLD, 0, .5)
    for y in (35, 38.4):
        g.part(g.poly([(16, y), (32, y), (31.6, y + 1.8), (16.4, y + 1.8)]), GOLD, "bevel", bevel=.8)
    g.stroke([(15, 15), (17, 32)], "#ffffff", 200, smooth=False)
    if p:
        g.stroke([(30, 8), (27, 13), (32, 18), (29, 24)], "#f0fcff", smooth=False)
    if p == 3:
        g.halo(24, 20, 14, "#88ecff", 120)
    return g.image()


def _tomb(fn):
    return lambda p: fn(p if p < 3 else 0, p == 3)


SPRITES = {
    "Gilded Thief": gilded_thief, "Gilded Decoy": gilded_thief, "Gilded Coffer": gilded_coffer, "Gilded Mimic": gilded_mimic,
    "Starborn Colossus": colossus, "Star Satellite": star_satellite, "Star Fragment": star_fragment,
    "Blight Mother": blight_mother, "Blight Spore Pod": spore_pod, "Sporeling": sporeling,
    "Rime Herald": rime_herald, "Herald's Sarcophagus": herald_sarcophagus, "Herald's Dead": _tomb(dead.mummy),
}
