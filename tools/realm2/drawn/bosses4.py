"""The camps' bosses at 80x80, and what stands with them at 48x48: the drowned captain's piano, the
pack's alpha, the beast merchant, the false sword, the rebels' commander, the brood, the smith, the
sleeping dragon, the marshal, the magistrate and the prophet."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .camps import CRITTER, EGG, HOT, REBEL, WOLF, WOLF_IN
from .events import NEBULA
from .lands2 import skull

COAT = ramp("#060c18", "#122238", "#20395c", "#345a88", "#6490bc", "#b0d4ec")
DROWNED = ramp("#04302c", "#107068", "#2cac98", "#70e4c0", "#c4ffe4", "#ffffff")
PIANO = ramp("#140806", "#3a1a10", "#6a321a", "#9c5428", "#d08c4c", "#f8cc8c")


# ---- the tavern

def note(g, x, y, k, mat=DROWNED, two=False):
    """A note of music, its head at (x, y)."""
    g.part(g.limb([(x + 1.6 * k, y), (x + 1.6 * k, y - 8 * k)], 1.2 * k, smooth=False), mat, "flat", bias=.6)
    if two:
        g.part(g.limb([(x + 7.6 * k, y - 1 * k), (x + 7.6 * k, y - 9 * k)], 1.2 * k, smooth=False), mat, "flat", bias=.6); g.part(g.poly([(x + 1 * k, y - 8.4 * k), (x + 8.2 * k, y - 9.8 * k), (x + 8.2 * k, y - 7.4 * k), (x + 1 * k, y - 6 * k)]), mat, "flat", bias=.8); g.part(g.ell(x + 6 * k, y - .6 * k, 2.4 * k, 1.8 * k, -20), mat, "round", bias=.4)
    else:
        g.part(g.limb([(x + 1.6 * k, y - 8 * k), (x + 5 * k, y - 5.6 * k), (x + 4.4 * k, y - 3 * k)], [2 * k, 1.8 * k, .7]), mat, "flat", bias=.7)
    g.part(g.ell(x, y, 2.4 * k, 1.8 * k, -20), mat, "round", bias=.4)


def piano(p):
    """The tavern's piano plays by itself, the regulars say. It doesn't: a drowned captain sits behind it."""
    hit = p == 3
    g = big(hit); t = (0, -1, 0, -1)[p]; play = (0, -1.6, 1.6, 0)[p]
    g.shadow_on_floor(24, 45.4, 21, 2, 120)
    # the captain
    x, y = 24, 11 + t
    g.part(g.poly([(x - 11, 24), (x - 10, 15 + t), (x - 5, 12.6 + t), (x + 5, 12.6 + t), (x + 10, 15 + t), (x + 11, 24)]), COAT, "bevel", bevel=2.6, bias=.1)
    for d in (-1, 1):
        g.part(g.ell(x + d * 9.4, 15.4 + t, 4.2, 2.6), GOLD, "round", bias=.2)
        for q in (-2.4, 0, 2.4):
            g.part(g.limb([(x + d * 9.4 + q, 17 + t), (x + d * 9.8 + q, 19.6 + t)], 1.2, smooth=False), GOLD, "round", bias=.1)
    g.part(g.ell(x, y, 6.6, 6.4), DROWNED, "round", bias=.3)
    for k, q in enumerate((-4.4, -2.2, 0, 2.2, 4.4)):     # a beard of weed
        g.part(g.limb([(x + q, y + 3), (x + q * 1.1 + math.sin(p + k) * .6, y + 8), (x + q * .9, y + 12.6 - abs(q) * .8)], [2.8, 2.2, .8]), LEAF if k % 2 else DROWNED, "round", bias=-.2 + .2 * (k % 2))
    for d in (-1, 1):
        g.part(g.ell(x + d * 2.9, y - .4, 2.2, 2.1), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, x + d * 2.9 - .4, y - .8, "#ffe84c" if hit else "#c4ffe4", 2, 2)
    if hit:
        g.part(g.ell(x, y + 4, 2.6, 2.2), DARK, "flat", bias=-1.4, line=False)
    g.part(g.poly([(x - 14, y - 2.4), (x - 11, y - 5.6), (x - 7, y - 10), (x, y - 11), (x + 7, y - 10), (x + 11, y - 5.6), (x + 14, y - 2.4), (x + 6, y - 4.4), (x, y - 5), (x - 6, y - 4.4)]), COAT, "bevel", bevel=2, bias=-.2)
    g.stroke([(x - 13, y - 3.2), (x - 7, y - 5), (x, y - 5.8), (x + 7, y - 5), (x + 13, y - 3.2)], "#f0bc44", smooth=False); skull(g, x, y - 7.6, .4, eye="#0a0810")
    # the lid, its candles
    for d in (-1, 1):
        cx = 24 + d * 19; g.halo(cx, 14, 8, "#ffb43c", 130); g.part(g.limb([(cx, 23), (cx, 17)], 2.6, smooth=False), CLOTH, "round", bias=.3); g.part(g.ell(cx, 23, 3, 1.4), GOLD, "round", bias=.2); flame(g, cx, 17, 6, 3.4, p + d, FIRE, 1, .6)
    g.part(g.poly([(4, 24), (44, 24), (45, 34), (3, 34)]), PIANO, "bevel", bevel=2, bias=-.1); g.part(g.poly([(2, 22), (46, 22), (46, 25), (2, 25)]), PIANO, "bevel", bevel=1.2, bias=.5)
    for d in (-1, 1):     # its carved scrolls; the grille shows who's in there
        g.part(g.ring(24 + d * 15.4, 29, 2.8, 1.4), GOLD, "round", bias=.1); g.part(g.ell(24 + d * 15.4, 29, 1), RED, "round", bias=.6)
        for k in range(3):
            g.part(g.limb([(24 + d * (5 + k * 2.4), 26.8), (24 + d * (5 + k * 2.4), 31)], 1.4, smooth=False), DROWNED, "flat", bias=1 if hit else -.2, shadow=False)
    g.part(g.poly([(24, 26), (26.6, 29), (24, 32), (21.4, 29)]), GOLD, "bevel", bevel=1.2, bias=.2); g.part(g.ell(24, 29, 1.2), RED, "round", bias=.5)
    # the legs, a beast's
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 17, 38), (24 + d * 19, 41), (24 + d * 17.4, 45)], [5, 4, 2.4]), PIANO, "round", bias=.1 - .3 * (d > 0)); g.part(g.ell(24 + d * 17.6, 45, 2.8, 1.5), GOLD, "round", bias=.2)
    g.part(g.poly([(15, 38), (33, 38), (31, 43), (17, 43)]), PIANO, "bevel", bevel=1.4, bias=-.8)
    for q in (-3, 0, 3):
        g.part(g.limb([(24 + q, 42), (24 + q * 1.2, 45)], 1.8, smooth=False), GOLD, "round", bias=.2)
    # keys like teeth
    g.part(g.poly([(1.4, 33), (46.6, 33), (47, 40), (1, 40)]), PIANO, "bevel", bevel=1.4, bias=.2); g.part(g.poly([(3, 33.6), (45, 33.6), (45, 38.6), (3, 38.6)]), DARK, "flat", bias=-1.4, line=False, shadow=False)
    for k in range(18):
        dn = .9 if (k * 5 + p * 3) % 7 == 0 and p else 0
        g.part(g.poly([(3.4 + k * 2.3, 33.8 + dn), (5.3 + k * 2.3, 33.8 + dn), (5.3 + k * 2.3, 38.2 + dn), (3.4 + k * 2.3, 38.2 + dn)]), WHITE if not dn else DROWNED, "flat", bias=.4, line=False, shadow=False)
        if k % 7 not in (2, 6):
            g.part(g.poly([(4.8 + k * 2.3, 33.4), (6.2 + k * 2.3, 33.4), (6.2 + k * 2.3, 36.2), (4.8 + k * 2.3, 36.2)]), DARK, "flat", bias=.6, line=False, shadow=False)
    for d in (-1, 1):     # the hands
        if hit and d > 0:
            continue
        h = (24 + d * (12 + play * d), 33.4 + (1 if play * d > 0 else 0))
        g.part(g.limb([(24 + d * 9.4, 17 + t), (24 + d * 15.6, 24), h], [6, 5.6, 4.6]), COAT, "round", bias=.3 - .4 * (d > 0)); g.part(g.limb([(h[0] - 2.6, h[1] - 3), (h[0] + 2.6, h[1] - 3)], 1.8, smooth=False), GOLD, "round", bias=.3)
        for q in (-2.2, 0, 2.2):
            g.part(g.limb([(h[0], h[1] - .6), (h[0] + q, h[1] + 3)], [2.6, 1.4], smooth=False), DROWNED, "round", bias=.4)
    if hit:     # the wrong chord
        for k in range(5):
            pts = [(46 + u * 46, 11 + k * 5.4 + math.sin(u * 7 + k * .2) * 3.4 * (.4 + u) + (k - 2) * u * 3) for u in [i / 12 for i in range(13)]]
            g.part(g.limb(pts, [2.2] + [1.6] * 11 + [.7]), DROWNED, "round", bias=.2 + .3 * (k % 2))
        for x, y, k, two in ((56, 17, 1, False), (66, 35, 1.1, True), (74, 18, 1.2, True), (86, 34, 1, False)):
            note(g, x, y, k, (SPECTRE, GOLD, SPECTRE, RED)[(x // 10) % 4], two)
        h = (43, 23); g.part(g.limb([(33.4, 16), (38, 22), h], [6, 5.6, 4.6]), COAT, "round", bias=.2); g.part(g.limb([(40.4, 20.4), (40.8, 25.6)], 1.8, smooth=False), GOLD, "round", bias=.3)
        for a in (50, 85, 120):
            P = along(*h, a); g.part(g.limb([P(0, 0), P(4.6, 0)], [2.6, 1.2], smooth=False), DROWNED, "round", bias=.4)
    return g.image()


# ---- the pack

MANE = ramp("#242c40", "#4c5a78", "#8494b4", "#bccce4", "#eef6ff", "#ffffff")
ALPHA = ramp("#0c0e18", "#242a3c", "#404a64", "#62708e", "#94a4c0", "#d4e0f0")


def pack_alpha(p):
    """The pack's alpha, who was a man on some nights: a silver mane, somebody's trousers, a scar."""
    wide = p == 3
    g = big(wide); s, t = (0, 2, -2, 0)[p], (0, .8, 0, 1)[p]; l = 3 * wide
    g.shadow_on_floor(22, 45.4, 15, 2, 120)
    g.part(g.limb([(13, 32 + t), (6, 34 + t), (2.6, 28 + t), (4, 20 + t)], [4, 6.4, 6, .9]), ALPHA, "round", bias=-.1); g.part(g.limb([(3, 25 + t), (4, 20 + t)], [4, .8], smooth=False), MANE, "round", bias=0)
    for d in (1, -1):     # legs, bent back at the hock
        x = 21 + d * 6; f = x + (s if d < 0 else -s); b = .1 - .6 * (d > 0)
        g.part(g.limb([(x - 1, 31 + t), (x + 4, 36), (f - 2, 40), (f, 44)], [9, 6.6, 3.6, 3.4]), ALPHA, "round", bias=b); g.part(g.poly([(f - 2.4, 42.6), (f + 3, 42.6), (f + 6, 45.6), (f - 2.6, 45.6)]), ALPHA, "bevel", bevel=1.2, bias=b + .1)
        for c in (1.4, 3.6, 5.6):
            spike(g, f + c, 44.6, 110, 2.6, 1.5, BONE, .5)
    if not wide:     # the far arm
        g.part(g.limb([(29, 18 + t), (36, 24 + t), (37, 32 + t)], [7.4, 6, 5]), ALPHA, "round", bias=-.6)
        for q in (-2, 0, 2, 4):
            spike(g, 36 + q, 33 + t, 176 - q * 5, 5, 1.8, BONE, .1)
    g.part(g.poly([(12 + l, 15 + t), (32 + l, 15 + t), (33 + l * .7, 23 + t), (28, 33 + t), (16, 33 + t), (12 + l * .6, 24 + t)], smooth=True), ALPHA, "round", bias=.1)
    g.part(g.poly([(20 + l, 18 + t), (32 + l, 18 + t), (30 + l * .6, 27 + t), (26, 31 + t), (21, 27 + t)], smooth=True), MANE, "round", bias=-.5)
    g.crease([(21 + l, 24 + t), (26 + l, 25.4 + t), (31 + l, 23 + t)], -1, smooth=False); g.crease([(26 + l, 19 + t), (25, 31 + t)], -1, smooth=False)
    g.part(g.poly([(14, 30 + t), (29.6, 30 + t), (32, 38 + t), (28, 36 + t), (25, 40 + t), (21, 36 + t), (17, 41 + t), (12, 37 + t)]), LEATHER, "bevel", bevel=1.6, bias=.1); g.part(g.limb([(14, 31 + t), (30, 31 + t)], 2.4, smooth=False), WOOD, "round"); g.part(g.poly([(20, 29.4 + t), (24, 29.4 + t), (24, 33 + t), (20, 33 + t)]), GOLD, "bevel", bevel=.9, bias=.2)
    # the mane, three rows
    for row, (r, n, b) in enumerate(((13, 9, -.4), (10.4, 7, 0), (7, 5, .3))):
        for k in range(n):
            a = -118 + k * (236 / (n - 1)); P = along(22 + l, 15 + t, a + 180 * 0)
            ln = r * (1 if abs(a) > 60 else .8); g.part(g.poly([P(1, -3.4), P(ln, -.8), P(ln + 3, 1.4), P(1, 3.4)]), MANE, "bevel", bevel=1.4, bias=b - .3 * (a > 40))
    x, y = 27 + l, 11 + t
    for dx, b in ((-6, -.1), (-1.6, .3)):     # ears
        g.part(g.poly([(x + dx - 2.4, y - 3), (x + dx + 2.8, y - 4.4), (x + dx - 2.4, y - 11.6)]), ALPHA, "bevel", bevel=1.4, bias=b); g.part(g.poly([(x + dx - 1.2, y - 4), (x + dx + 1, y - 4.8), (x + dx - 1.4, y - 9)]), FLESH, "flat", bias=-.6, line=False, shadow=False)
    o = 5 if wide else 2
    g.part(g.poly([(x - 1, y + 3), (x + 9, y + 4 + o), (x + 10.6, y + 3 + o), (x + 9, y + 6.4 + o), (x, y + 7.4 + o * .5)]), ALPHA, "bevel", bevel=1.2, bias=-.2); g.part(g.poly([(x + 1, y + 2), (x + 11, y + 2), (x + 9.4, y + 4.4 + o), (x + 2, y + 5 + o * .4)]), CRIMSON, "flat", bias=-1.2, line=False, shadow=False)
    if wide:
        g.part(g.limb([(x + 2, y + 6), (x + 6, y + 6.6), (x + 9, y + 6)], [2.6, 2.4, 1]), FLESH, "round", bias=.3)
    g.part(g.poly([(x - 7, y - 1), (x - 4, y - 5.6), (x + 2, y - 5.4), (x + 5, y - 2.4), (x + 12, y - 1.4), (x + 13, y + 1.6), (x + 8, y + 3.4), (x, y + 4.4), (x - 6, y + 4)], smooth=False), ALPHA, "round", bias=.5, gain=1.2)
    for a in (4, 6.6, 9.2, 11.4):
        g.part(g.poly([(x + a - 1, y + 2.2), (x + a + 1, y + 2), (x + a, y + 5.4)]), WHITE, "flat", bias=.6, shadow=False)
    if wide:
        for a in (5.4, 8):
            g.part(g.poly([(x + a - .9, y + 4.6 + o), (x + a + .9, y + 4.8 + o), (x + a, y + 1.8 + o)]), WHITE, "flat", bias=.6, shadow=False)
    g.part(g.ell(x + 12.4, y - .6, 1.7, 1.5), DARK, "round", bias=1.2); lit(g, x + .6, y - 2, "#ffd830", 3, 2); g.stroke([(x - .6, y - 3.4), (x + 4, y - 1.8)], INK, smooth=False); g.stroke([(x - 3.6, y - 4), (x - 2.4, y), (x - 3.4, y + 3)], "#d05a68", smooth=False)
    if wide:
        for k, (rx, b) in enumerate(((0, -.1), (7.6, .2), (15.2, .5))):     # the rake of the claws
            g.part(g.poly([(58 + rx, 3), (70 + rx, 10), (74 + rx, 22), (69 + rx, 35), (56 + rx, 45), (64.6 + rx, 33), (67.4 + rx, 22), (65 + rx, 12)], smooth=True), RIMEY, "bevel", bevel=1.6, bias=b)
        g.part(g.limb([(16 + l, 19), (30, 27), (44, 27)], [8.6, 7.4, 6.4]), ALPHA, "round", bias=.4); g.part(g.ell(46, 27, 4.4), ALPHA, "round", bias=.4)
        for a in (62, 84, 106, 128):
            spike(g, *along(46, 27, a)(3, 0), a, 9, 2.4, BONE, .4, 1.6)
    else:
        h = (9 - s * .4, 33 + t); g.part(g.limb([(13, 18 + t), (7.4, 25 + t), h], [8.6, 7, 5.6]), ALPHA, "round", bias=.4)
        for k in range(3):
            P = along(8 + k * .4, 22 + t + k * 3, 214); g.part(g.poly([P(-2, -2), P(4, 0), P(-1, 2)]), ALPHA, "bevel", bevel=.9, bias=.3)
        g.part(g.ell(h[0], h[1], 3.4), ALPHA, "round", bias=.5)
        for q in (-2.6, -.4, 1.8, 4):
            spike(g, h[0] + q, h[1] + 1.4, 180 - q * 6, 6, 2, BONE, .4)
    return g.image()


RIMEY = ramp("#28508c", "#5c94d0", "#a4d0f4", "#e0f4ff", "#ffffff", "#ffffff")


# ---- the smuggler

COATG = ramp("#0a160a", "#1e3a1a", "#38602a", "#5c8a3e", "#94bc64", "#d8f0a4")


def merchant(p):
    """The beast merchant: a green coat, a feather in the hat, a sack that growls."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 25, 1.16, 4.4)
    l, s = b.lean, b.s
    # the sack, and what's in it
    g.part(g.poly([(3, 20 + b.t), (8, 12 + b.t), (15, 12 + b.t), (20, 20 + b.t), (19, 33 + b.t), (11, 37 + b.t), (3, 32 + b.t)], smooth=True), TAN, "round", bias=-.1)
    g.part(g.poly([(7, 13 + b.t), (5, 6 + b.t), (10, 9 + b.t), (14, 5 + b.t), (16, 13 + b.t)]), TAN, "bevel", bevel=1.4, bias=.1); g.part(g.limb([(6.6, 13.4 + b.t), (16, 13.4 + b.t)], 2.2), RED, "round", bias=.3)
    g.part(g.poly([(5.6, 21 + b.t), (14, 21 + b.t), (13, 27 + b.t), (7, 27 + b.t)]), DARK, "flat", bias=-1.2); eyes(g, 7, 22.6 + b.t, "#ffd84c", 3.6, 2, 2)
    for q in (7.4, 9.6, 11.8):
        g.part(g.poly([(q - 1, 27 + b.t), (q + 1, 27 + b.t), (q, 24.8 + b.t)]), BONE, "flat", bias=1.4, line=False, shadow=False)
    b.legs(LEATHER, DARK, 5.6)
    b.torso(CLOTH, 7.6, 6.4, 0, 3)
    for q in (4, 8, 12):
        g.part(g.ell(b.cx + 1 + l, b.sy + q, 1.1), GOLD, "round", bias=.4)
    for d in (-1, 1):     # the coat, open
        g.part(g.poly([(b.cx + d * 2.6 + l, b.sy - 3.4), (b.cx + d * 10 + l, b.sy - 3), (b.cx + d * 10.4 + l * .6, b.sy + 8), (b.cx + d * 13 + s * .5, 41), (b.cx + d * 6 + s * .5, 43), (b.cx + d * 4, 31), (b.cx + d * 5 + l, b.sy + 6)]), COATG, "bevel", bevel=2.2, bias=.1 - .4 * (d > 0)); g.stroke([(b.cx + d * 3 + l, b.sy - 2), (b.cx + d * 5 + l, b.sy + 6), (b.cx + d * 4.2, 31), (b.cx + d * 6 + s * .5, 42)], "#d8a01c", smooth=False)
    b.belt(LEATHER, GOLD, y=32, w=5.6)
    for x, m in ((-6, RED), (7.4, CYAN), (10.4, VIOLET)):     # vials
        g.part(g.poly([(b.cx + x - 1.2, 33), (b.cx + x + 1.2, 33), (b.cx + x + 1.4, 37.6), (b.cx + x - 1.4, 37.6)]), m, "round", bias=.5); g.part(g.ell(b.cx + x, 32.6, 1.2, .8), WOOD, "round", bias=.2)
    x, y = b.hx, b.hy
    b.head(SKIN, 6, 6.6, .3)
    g.part(g.poly([(x - 5.6, y + 1.6), (x - 1, y + 2.6), (x + 3, y + 1.8), (x + 7, y + 2.6), (x + 5.6, y + 8), (x + 1.6, y + 12), (x - 3.6, y + 8.4)]), WOOD, "bevel", bevel=1.6, bias=-.1)
    for d in (-1, 1):
        g.part(g.limb([(x + 1.8, y + 3), (x + 1.8 + d * 4, y + 3.6), (x + 1.8 + d * 7, y + 1)], [2.4, 2, .7]), WOOD, "round", bias=.4)
    g.part(g.ell(x + 2, y + 1.2, 1.8, 1.4), SKIN, "round", bias=.8); eyes(g, x - 2, y - 1, "#f8f2ec", 5.4, 2, 2, INK)
    g.part(g.ell(x + .6, y - 3.8, 12, 3), LEATHER, "round", bias=.3); g.part(g.poly([(x - 6.4, y - 4), (x - 6, y - 10), (x + 6, y - 11), (x + 7.4, y - 4), (x, y - 3)]), LEATHER, "bevel", bevel=2, bias=.4); g.part(g.limb([(x - 6.2, y - 5.2), (x + .6, y - 4.4), (x + 7, y - 5.2)], 2), RED, "round", bias=.2)
    g.part(g.limb([(x + 5, y - 6), (x + 1, y - 14), (x - 8, y - 14.4), (x - 14, y - 9)], [2, 4.6, 4.4, .8]), SKY, "round", bias=.2); g.crease([(x + 4, y - 7), (x, y - 13), (x - 8, y - 13.6)], -1)
    b.arm(-1, COATG, b.at(-1, -2, 11), LEATHER, 5.4)
    if wide:     # a blunderbuss, loaded with whatever was in the pockets
        P = along(b.cx + 14, b.sy + 1, 88)
        g.part(g.poly([P(-9, 1), P(-1, -2), P(6, -1.8), P(6, 1.8), P(-1, 2.4), P(-9, 5)]), WOOD, "bevel", bevel=1.4, bias=.2); g.part(g.poly([P(4, -1.8), P(16, -2), P(22, -4.6), P(22, 4.6), P(16, 2), P(4, 1.8)]), BRONZE, "round", bias=.3); g.part(g.limb([P(22, -4.6), P(22, 4.6)], 2, smooth=False), GOLD, "round", bias=.3); b.arm(1, COATG, P(0, 0), LEATHER, 5.4)
        a, c = P(24, 0); g.halo(a + 6, c, 12, "#ffb43c", 140); star(g, a + 6, c, 10, FIRE, 0, .4, 7, .5); star(g, a + 6, c, 6, YELLOW, 20, 1, 6, .5)
        for x, y, k, m in ((78, 13, 2.4, IRON), (84, 22, 3, IRON), (79, 32, 2.4, GOLD), (91, 14, 1.8, GOLD), (92, 28, 2.2, IRON)):
            g.part(g.limb([(x - 7, y + (24 - y) * .3), (x, y)], [.7, k], smooth=False), FIRE, "round", bias=.6, line=False); g.part(g.ell(x, y, k), m, "round", bias=.4)
    else:
        h = b.at(1, 4.4, 8); b.arm(1, COATG, h, LEATHER, 5.4); P = along(*h, 20); g.part(g.limb([P(0, 0), P(4, 0)], 2, smooth=False), WOOD, "round")     # a cage on a ring
        c = (h[0] + 1.6, h[1] + 9 + b.t * .4); g.part(g.ring(c[0], c[1] - 7.4, 1.8, 1), GOLD, "round", bias=.3); g.part(g.ell(c[0], c[1] + .6, 4.6, 5), DARK, "flat", bias=-.6)
        for q in (-4, -1.4, 1.4, 4):
            g.part(g.limb([(c[0], c[1] - 5.4), (c[0] + q, c[1] - 2), (c[0] + q, c[1] + 5)], 1), GOLD, "round", bias=.3)
        g.part(g.limb([(c[0] - 4.6, c[1] + 5.4), (c[0] + 4.6, c[1] + 5.4)], 2, smooth=False), GOLD, "round", bias=.2); lit(g, c[0] - 2.8, c[1], "#ff5c28", 2, 2); lit(g, c[0] + 1.8, c[1], "#ff5c28", 2, 2)
    return g.image()


# ---- the false sword

FALSE = ramp("#0c0618", "#241440", "#442470", "#7444b0", "#b48cec", "#f0dcff")


def false_sword(p):
    """A king's sword in a stone, until it opens its eye."""
    awake, hit = p > 0, p == 3
    g = big(); t = (0, -1, 1, -1)[p]
    g.shadow_on_floor(24, 45.4, 21, 2, 130)
    if awake:     # roots out of the stone
        for d in (-1, 1):
            for k in range(3):
                a = math.sin(p * 2 + k * 2 + d); r = 13 + k * 4
                g.part(g.limb([(24 + d * 7, 38), (24 + d * (r - 1), 30 - k * 3 + a), (24 + d * (r + 3), 23 - k * 6 + a * 3 - 3 * hit), (24 + d * (r - 1 + k), 17 - k * 5 + a * 3 - 3 * hit)], [6, 4.6, 3, .8]), FALSE, "round", bias=-.1 - .3 * (d > 0))
    g.part(g.poly([(3, 45.4), (5, 38), (11, 33.6), (19, 31), (30, 31), (38, 34), (43, 38.4), (45.4, 45.4)]), STONE, "bevel", bevel=3, bias=-.3)
    g.part(g.poly([(11, 34), (19, 31), (30, 31), (38, 34), (31, 37), (17, 37)]), STONE, "bevel", bevel=1.6, bias=.3)
    for x, w in ((8, 5), (36, 6), (16, 4)):
        g.part(g.ell(x, 40.4 - (x == 16) * 6, w, 2), MOSS, "round", bias=.2)
    for q in ([(24, 33), (21, 37), (23, 41), (19, 45)], [(25, 33), (31, 37), (30, 42), (34, 45)], [(21, 37), (13, 39), (10, 44)]):
        g.stroke([(a, c + .6) for a, c in q], "#0c0618", smooth=False); g.stroke(q, "#d87cff" if awake else "#7444b0", smooth=False)
    if awake:
        g.halo(24, 19, 17, "#a854ff", 110)
    y = t * .5
    g.part(g.poly([(18.4, 14 + y), (29.6, 14 + y), (29, 27 + y), (27, 33.6), (21, 33.6), (19, 27 + y)]), STEEL if not awake else FALSE, "bevel", bevel=2.6, bias=.4)
    if awake:     # the blade was a lid
        r = 7 + .8 * hit
        g.part(g.poly([(24, 13 + y), (24 + r, 20 + y), (24, 33), (24 - r, 20 + y)], smooth=True), SCLERA, "round", bias=0)
        for q in ((-5, 18), (-4, 25), (5, 18.6), (4, 25)):
            g.stroke([(24 + q[0], q[1] + y), (24 + q[0] * .5, 22 + y)], "#d8486c", smooth=False)
        g.part(g.ell(24, 22 + y, 4.6 + hit), VIOLET if not hit else CRIMSON, "round", bias=.5); g.part(g.ell(24, 22 + y, 1.5, 4.4), DARK, "flat", bias=-1.4, line=False, shadow=False); g.dots([(22, 19.6 + y), (23, 19.6 + y), (22, 20.6 + y)], "#ffffff")
        for d in (-1, 1):
            for k in range(4):
                P = along(24 + d * (3 + k * 1.2), 14.6 + k * 1.7 + y, d * (100 + k * 14)); g.part(g.poly([P(0, -1.2), P(4.4, 0), P(0, 1.2)]), BONE, "flat", bias=.8)
    else:
        g.stroke([(24, 15), (24, 32)], "#8a98ae", smooth=False); g.stroke([(25, 15), (25, 32)], "#ffffff", smooth=False)
        for q in (18, 22, 26):     # the seam a careful eye would find
            g.stroke([(22, q), (24, q + 1), (26.4, q)], "#5428a4", smooth=False)
    w = -2.4 * awake - 2 * hit     # the hilt: wings, once it's awake
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 2, 12 + y), (24 + d * 9, 12.6 + y), (24 + d * 15, 11 + y + w), (24 + d * 18.4, 5.6 + y + w * 1.6)], [5, 5, 4.4, .9]), GOLD, "round", bias=.3 - .4 * (d > 0))
        for k in range(3):
            P = along(24 + d * (7 + k * 3.4), 13 + y + w * k * .3, d * (150 - k * 14)); g.part(g.poly([P(0, -1.8), P(5.4 - k * .6, 0), P(0, 1.8)]), GOLD, "bevel", bevel=1, bias=.1 - .4 * (d > 0))
    g.part(g.ell(24, 12 + y, 4, 3.6), GOLD, "round", bias=.4); g.part(g.ell(24, 12 + y, 2.2), RED if not awake else VIOLET, "round", bias=.6); g.px(23, 11 + y, "#ffffff")
    g.part(g.limb([(24, 9 + y), (24, 4 + y)], 3.6, smooth=False), CRIMSON, "round", bias=.1)
    for q in (5, 7):
        g.part(g.limb([(22.4, q + y + .8), (25.6, q + y - .4)], 1, smooth=False), GOLD, "flat", bias=.5, shadow=False)
    g.part(g.ell(24, 2.6 + y, 2.8, 2.6), GOLD, "round", bias=.4); g.part(g.ell(24, 2.6 + y, 1.2), CYAN if not awake else RED, "round", bias=.6)
    if hit:
        for x, yy, r in ((6, 32, 2), (42, 31, 2.2), (10, 27, 1.5), (38, 26, 1.4)):
            g.part(g.poly([(x - r, yy), (x, yy - r), (x + r, yy - .4), (x + .4, yy + r)]), STONE, "bevel", bevel=.8, bias=.4)
    return g.image()


# ---- the rebels

def commander(p):
    """The rebels' commander: blue steel, a star on the shield, the colours on their back."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 24, 1.18, 4.4)
    l, s = b.lean, b.s
    g.part(g.limb([(b.cx - 7, 34), (b.cx - 11.4, 2)], 1.8, smooth=False), WOOD, "round", bias=.2); g.part(g.ell(b.cx - 11.6, 2, 1.8), GOLD, "round", bias=.4)     # the banner
    w = (0, 1.4, -1.4, 1)[p]
    g.part(g.poly([(b.cx - 11, 3), (b.cx - 17, 4 + w), (b.cx - 23, 3 - w), (b.cx - 23, 15 - w), (b.cx - 20, 13), (b.cx - 17, 17 + w), (b.cx - 9.6, 15)]), REBEL, "bevel", bevel=1.8, bias=.1); star(g, b.cx - 16, 9.6, 4.4, WHITE, 0, .4, 5, .45)
    b.cape(RED, 14, 43, -.3)
    b.legs(REBEL, STEEL, 5.6)
    for d in (-1, 1):
        x = b.cx + d * 5.2 + (s if d < 0 else -s * .8); g.part(g.ell(x, 37, 2.8, 2.4), STEEL, "round", bias=.3)
    b.torso(STEEL, 7.8, 5.6, .1, 3.6)
    g.part(g.poly([(b.cx - 5 + l, b.sy - 2), (b.cx + 6 + l, b.sy - 2), (b.cx + 5, 31), (b.cx + 6.4, 40), (b.cx + .6, 42), (b.cx - 5.4, 40), (b.cx - 4, 31)]), REBEL, "bevel", bevel=1.8, bias=.1); star(g, b.cx + .6 + l * .8, b.sy + 6, 4.6, GOLD, 0, .4, 5, .45)
    b.belt(LEATHER, GOLD, y=32, w=6)
    x, y = b.hx, b.hy
    b.head(SKIN, 6, 6.8, .4)
    g.part(g.limb([(x - 1, y + 4.4), (x + 3.6, y + 4)], 1, smooth=False), LEATHER, "flat"); g.stroke([(x + 3, y - 1), (x + 5, y + 3)], "#c04458", smooth=False)
    eyes(g, x - 2, y - .4, "#f8f2ec", 5, 2, 2, INK); g.stroke([(x - 3, y - 2.4), (x + .4, y - 1.6)], INK, smooth=False); g.stroke([(x + 6, y - 2.6), (x + 2.6, y - 1.6)], INK, smooth=False)
    g.part(g.poly([(x - 7.6, y + 4), (x - 7.8, y - 3), (x - 4, y - 8.4), (x + 4, y - 8.6), (x + 8, y - 3), (x + 8, y + 3), (x + 6, y + 3), (x + 5.6, y - 2.4), (x + .6, y - 3.6), (x - 4.4, y - 2.4), (x - 4.6, y + 5)]), STEEL, "bevel", bevel=1.8, bias=.3)
    g.part(g.limb([(x - 5, y - 3.6), (x + .8, y - 5), (x + 7, y - 3.6)], 1.6), GOLD, "round", bias=.3); g.part(g.limb([(x + 2, y - 8), (x - 3, y - 13), (x - 10, y - 11.4), (x - 13, y - 4)], [2.6, 5, 4.6, .9]), RED, "round", bias=.2)
    if wide:
        blade(g, b.cx + 17, b.sy, 88, 42, 6.4, STEEL, GOLD, guard=5); b.arm(1, STEEL, (b.cx + 16, b.sy), LEATHER, 5.4)
        for k, (a, r) in enumerate(((78, 5), (88, 6.4), (82, 4))):
            star(g, a, (12, 24, 35)[k], r, REBEL if k != 1 else YELLOW, 12, .6, 5, .45)
    else:
        h = b.at(1, 4.4, 9); blade(g, *h, 14, 25, 5, STEEL, GOLD, guard=4); b.arm(1, STEEL, h, LEATHER, 5.4)
    for d in (1, -1):
        g.part(g.ell(b.cx + d * 9.4 + l, b.sy - .6, 4.6, 3.8), STEEL, "round", bias=.5 - .3 * (d > 0)); g.stroke([(b.cx + d * 9.4 - 3.4 + l, b.sy + 1.4), (b.cx + d * 9.4 + l, b.sy + 2.4), (b.cx + d * 9.4 + 3.4 + l, b.sy + 1.4)], "#f0bc44", smooth=False)
    x, y = b.cx - 9.4 + l * .5, 31 + b.t     # the shield
    g.part(g.poly([(x - 7.4, y - 10), (x, y - 11.6), (x + 7.4, y - 10), (x + 7, y + 3), (x, y + 11.6), (x - 7, y + 3)]), STEEL, "bevel", bevel=1.6, bias=.3); g.part(g.poly([(x - 5.4, y - 8), (x, y - 9.4), (x + 5.4, y - 8), (x + 5, y + 2), (x, y + 8.6), (x - 5, y + 2)]), REBEL, "bevel", bevel=1.6, bias=.1); star(g, x, y - 1.4, 5, YELLOW, 0, .5, 5, .45)
    return g.image()


# ---- the critters

CHITIN = ramp("#160604", "#461608", "#863410", "#cc6c22", "#f8b058", "#fff0c0")


def scythe_leg(g, a, m, e, w, mat, bias):
    g.part(g.limb([a, m, e], [w, w * .8, .9], smooth=False), mat, "round", bias=bias); g.part(g.ell(*m, w * .54), mat, "round", bias=bias + .3)


def brood(p):
    """The brood's mother: more eggs than body, and the first of them hatching."""
    hit = p == 3
    g = big(); s, t = (0, 1.4, -1.4, 0)[p], (0, -.8, .4, -1.4)[p]
    g.shadow_on_floor(24, 45.4, 21, 2, 130)
    for k in range(4):     # far legs
        x = 20 + k * 5; q = s * (1 if k % 2 else -1); scythe_leg(g, (x, 32), (x + 2 + k * 2, 25), (x + 3 + k * 3.4 + q, 43), 3.2, CHITIN, -1)
    # the sac, full of eggs
    g.part(g.poly([(2, 26 + t), (4, 14 + t), (13, 6 + t), (24, 7 + t), (31, 15 + t), (31, 28 + t), (22, 36 + t), (9, 36 + t)], smooth=True), EGG, "round", bias=-.5)
    eggs = ((10, 14, 5), (19, 11.6, 5), (26, 17, 4.8), (6.8, 23, 4.6), (15.4, 22, 5.6), (24.4, 26, 4.8), (11, 31, 4.6), (19, 31.6, 4.4))
    for i, (x, y, r) in enumerate(eggs):
        rr = r * (1 + .06 * math.sin(p * 2 + i)); g.part(g.ell(x, y + t, rr, rr * 1.04), EGG, "round", bias=.4)
        if i in (0, 2, 4, 6):     # somebody inside
            g.part(g.ell(x + .6, y + .6 + t, rr * .5, rr * .42), CRITTER, "flat", bias=-.4, line=False, shadow=False); lit(g, x + .8, y + t, "#ff5c28", 2, 1, None)
    if hit:     # one hatched
        g.part(g.poly([(14, 7 + t), (16, 1 + t), (19, 5), (22, .6), (24, 7 + t)]), EGG, "bevel", bevel=1, bias=.6)
        for d in (-1, 1):
            g.part(g.limb([(19 + d * 2, 5), (19 + d * 6, 1.4), (19 + d * 8, 7)], [2, 1.6, .7], smooth=False), CHITIN, "round", bias=.2)
        g.part(g.ell(19, 5.6, 3.6, 3), CHITIN, "round", bias=.6); eyes(g, 17.4, 4.4, "#ff5c28", 2.4, 1, 1, None)
    for x, y, a in ((28, 9, 24), (33, 13, 40), (31, 20, 52)):     # plates over her shoulders
        spike(g, x, y + t, a, 8, 4, CHITIN, -.1, 1)
    g.part(g.poly([(26, 20 + t), (33, 17 + t), (40, 22 + t), (40, 32 + t), (33, 37 + t), (26, 34 + t)], smooth=True), CHITIN, "round", bias=0)
    for q in (28, 31.6, 35.2):     # plate over plate
        g.part(g.limb([(q, 19 + t), (q + 2.4, 27 + t), (q, 35 + t)], [2.4, 3.2, 2.4]), CRITTER, "round", bias=.5, shadow=False)
    for k in range(4):     # near legs
        x = 23 + k * 4.6; q = -s * (1 if k % 2 else -1); scythe_leg(g, (x, 34 + t), (x - 5 + k * 2.6, 30 + t), (x - 8 + k * 4 + q, 45.4), 3.8, CHITIN, .2)
    x, y = 40, 27 + t     # the head, low
    for d, b in ((1, -.2), (-1, .3)):
        g.part(g.limb([(x + 2, y + 3 + d), (x + 6.4 + hit, y + 5 + d * 2.4), (x + 5, y + 9.6 + d - 2 * hit)], [3.4, 2.8, .8]), BONE, "round", bias=b)
    g.part(g.poly([(x - 5, y - 3), (x, y - 6), (x + 5.4, y - 3), (x + 6.4, y + 2), (x + 2, y + 5.4), (x - 4, y + 4)], smooth=True), CHITIN, "round", bias=.6)
    g.part(g.poly([(x - 5, y - 2), (x - 3, y - 7.4), (x + 1, y - 5.4), (x + 2.4, y - 9), (x + 5, y - 3.4), (x, y - 2)]), CHITIN, "bevel", bevel=1.3, bias=.2)
    for q, w in (((x - .6, y - .4), 2), ((x + 3.4, y - .4), 2)):
        lit(g, *q, "#ff5c28", w, 2)
    g.dots([(x + 1.4, y - 2), (x + 5, y + 2)], "#ff5c28")
    return g.image()


def goliath(p):
    """What a critter becomes when nobody stops it: horns, a gorilla's back, two scythes."""
    wide = p == 3
    g, s, t = fig(wide), (0, 1.8, -1.8, 0)[p], (0, 1, 0, 0)[p]
    g.shadow_on_floor(23, 45.4, 14, 2, 120)
    for d in (1, -1):
        for k in range(2):
            x = 23 + d * (5 + k * 4); g.part(g.limb([(23 + d * 4, 34 + t), (x + d * 3, 33 + k * 2), (x + d * 3 + s * (1 if k else -1) * d, 45.4)], [5, 4, 1], smooth=False), CHITIN, "round", bias=-.1 - .5 * (d > 0))
    g.part(g.poly([(9, 17 + t), (17, 11 + t), (30, 11 + t), (37, 17 + t), (34, 28 + t), (28, 36 + t), (18, 36 + t), (12, 28 + t)], smooth=True), CHITIN, "round", bias=0)
    for y in (24, 28, 32):
        g.crease([(15, y + t), (23, y + 2 + t), (31, y + t)], -1); g.crease([(16, y + 1 + t), (23, y + 3 + t), (30, y + 1 + t)], 1)
    for k, y in enumerate((19, 23.4, 27.6, 31.4)):     # a belly of pale plates
        g.part(g.poly([(23 - 7 + k, y + t), (23 + 7 - k, y + t), (23 + 5.6 - k, y + 4 + t), (23 - 5.6 + k, y + 4 + t)]), CRITTER, "bevel", bevel=1.2, bias=.5)
    for x, a in ((11, -40), (16, -18), (30, 18), (35, 40)):
        spike(g, x, 14 + t, a, 8, 4, CHITIN, .1)
    x, y = 24 + 2 * wide, 13 + t
    for d in (-1, 1):
        g.part(g.limb([(x + d * 4, y - 4), (x + d * 9, y - 7), (x + d * 8, y - 12)], [4, 3.2, .8]), BONE, "round", bias=.3 - .4 * (d > 0))
    g.part(g.ell(x, y, 6.4, 5.8), CHITIN, "round", bias=.6); eyes(g, x - 3.6, y - 1.6, "#ff5c28", 5.4, 3, 2)
    mouth(g, x + .4, y + 3.4, 8, 3.6 + 1.6 * wide, 4)
    for d in (1, -1):
        if wide:
            y0 = 19 if d > 0 else 25
            g.part(g.limb([(23 + d * 9, 20), (38, y0), (47, y0 + d * -3)], [7, 6, 5]), CHITIN, "round", bias=.2 - .3 * (d > 0)); P = along(47, y0 - d * 3, 92 - d * 14)
            g.part(g.poly([P(-3, -3), P(12, -5), P(30, -2), P(44, 6), P(26, 3.4), P(8, 2.4), P(-3, 3)]), BONE, "bevel", bevel=2, bias=.4 - .3 * (d > 0)); g.crease([P(0, 0), P(16, -1), P(32, 1)], -1)
        else:
            e = (23 + d * 17, 24 + t); g.part(g.limb([(23 + d * 11, 18 + t), e], [8, 6], smooth=False), CHITIN, "round", bias=.3 - .5 * (d > 0)); P = along(*e, 180 + d * 4)
            g.part(g.poly([P(-3, -3), P(8, -3.4), P(19, d * 3), P(8, 3), P(-3, 3)]), BONE, "bevel", bevel=1.6, bias=.4 - .5 * (d > 0)); g.crease([P(0, 0), P(13, d)], -1)
    return g.image()


# ---- the smith

SMITH = ramp("#280806", "#6c1c10", "#ac3a20", "#e06c3c", "#ffa878", "#ffe0c4")
COAL = ramp("#08080c", "#1e1e28", "#383a48", "#5a5e70", "#8c92a4", "#ccd4e0")


def molten_hammer(g, P, u, w, h, hot=1.0):
    g.part(g.poly([P(u - h / 2, -w), P(u + h / 2, -w), P(u + h / 2, w), P(u - h / 2, w)]), COAL, "bevel", bevel=h * .2, bias=.3)
    for d in (-1, 1):
        g.part(g.poly([P(u - h * .58, d * w), P(u + h * .58, d * w), P(u + h * .58, d * w * .7), P(u - h * .58, d * w * .7)]), COAL, "bevel", bevel=.9, bias=.6)
    g.part(g.poly([P(u - h * .2, -w * .5), P(u + h * .2, -w * .5), P(u + h * .2, w * .5), P(u - h * .2, w * .5)]), HOT, "flat", bias=hot, shadow=False)


def ironsmith(p):
    """The Infernal Ironsmith: chimneys on the back, a furnace behind the apron, a hammer that's never
    cooled."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23.4, 1.42, 4.6)
    l, s = b.lean, b.s
    for d in (-1, 1):     # chimneys
        x = b.cx + d * 13 + l * .6
        for k in range(3):
            g.part(g.ell(x + math.sin(p * 2 + k) * 1.4, 4.4 - k * 2.4 + b.t, 3 - k * .5), GREY, "round", bias=-.3 + k * .3, line=k == 0)
        g.part(g.limb([(x, 26 + b.t), (x, 9 + b.t)], 6, smooth=False), COAL, "round", bias=0); g.part(g.limb([(x - 3, 9 + b.t), (x + 3, 9 + b.t)], 2.6, smooth=False), COAL, "round", bias=.5); g.part(g.ell(x, 8 + b.t, 2.2, 1), HOT, "flat", bias=1, line=False)
    b.legs(COAL, COAL, 5.4)
    b.torso(SMITH, 7.8, 7, 0, 5, "round")
    g.part(g.poly([(b.cx - 6.4 + l, b.sy + 2), (b.cx + 7.4 + l, b.sy + 2), (b.cx + 9, 30), (b.cx + 10 + s * .3, 41), (b.cx - 9 + s * .3, 41), (b.cx - 8, 30)]), LEATHER, "bevel", bevel=2, bias=-.1)
    for d in (-1, 1):
        g.part(g.limb([(b.cx + .4 + d * 5.6 + l, b.sy + 3), (b.cx + d * 6 + l, b.sy - 4)], 2, smooth=False), LEATHER, "round", bias=.3)
    c = (b.cx + .6 + l * .6, b.sy + 9.4)     # the furnace
    g.halo(*c, 9, "#ff7c14", 140); g.part(g.ell(*c, 5.6, 5), COAL, "round", bias=.3); g.part(g.ell(*c, 4, 3.4), HOT, "flat", bias=.8 + wide); flame(g, c[0], c[1] + 3, 5, 5, p, FIRE, 3, .6)
    for q in (-2.4, 0, 2.4):
        g.part(g.limb([(c[0] + q, c[1] - 3.4), (c[0] + q, c[1] + 3.4)], 1, smooth=False), COAL, "flat", bias=.4, line=False, shadow=False)
    g.part(g.limb([(b.cx - 9, 33.4), (b.cx + 9.6, 33.4)], 2.4, smooth=False), WOOD, "round", bias=.2)
    for q in (-6, 5):
        g.part(g.limb([(b.cx + q, 33), (b.cx + q + .6, 39)], 1.8, smooth=False), STEEL, "round", bias=.2); g.part(g.ell(b.cx + q + .6, 39, 1.8, 1.2), STEEL, "round", bias=.5)
    x, y = b.hx, b.hy
    b.head(SMITH, 6.6, 7, .4)
    g.part(g.poly([(x - 7, y + 1), (x - 3, y + 3), (x + 1, y + 2.4), (x + 5, y + 3), (x + 8, y + 1), (x + 7.4, y + 8), (x + 4, y + 13), (x + 1, y + 10), (x - 2, y + 14), (x - 6, y + 8)]), FIRE, "bevel", bevel=2, bias=-.5); g.stroke([(x - 1.6, y + 5.4), (x + 3, y + 5.4)], "#2c0804", smooth=False)
    for q in (-4, 0, 4):
        g.crease([(x + q, y + 5), (x + q * .8, y + 10)], 1)
    g.part(g.ell(x + 1.4, y + 1.4, 2.2, 1.7), SMITH, "round", bias=.9)
    g.part(g.poly([(x - 7.4, y - 1.6), (x - 6, y - 7), (x, y - 9.4), (x + 6.4, y - 7), (x + 8, y - 1.6), (x + .6, y - 3.4)]), COAL, "bevel", bevel=1.8, bias=.4)
    for d in (-1, 1):     # goggles
        g.part(g.ell(x + .8 + d * 3.2, y - 1.4, 2.9, 2.6), BRONZE, "round", bias=.3); g.part(g.ell(x + .8 + d * 3.2, y - 1.4, 1.7, 1.5), HOT, "flat", bias=1, line=False, shadow=False); g.px(x + .4 + d * 3.2, y - 2.2, "#ffffff")
        spike(g, x + d * 6, y - 6, d * 42, 6, 3, BONE, .3, -d * 1.6)
    if wide:
        P = along(b.cx + 20, b.sy + 1, 90); g.part(g.limb([P(-6, 0), P(24, 0)], 2.8, smooth=False), WOOD, "round", bias=.2)
        for k, (w, m) in enumerate(((1, -.6), (.66, .4), (.36, 1.4))):
            for d in (-1, 1):
                g.part(g.poly([P(18, d * 9), P(33, d * 9 * w), P(39 - k * 3, d * 12 * w), P(37 - k * 3, d * 5 * w), P(44 - k * 4, 0), P(20, 0)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
        molten_hammer(g, P, 27, 12.4, 14, 1.2); b.arm(1, SMITH, P(0, 0), LEATHER, 5.6); b.arm(-1, SMITH, b.at(-1, -3, 10), LEATHER, 5.6)
    else:
        h = b.at(1, 5.4, 10); P = along(*h, 176); g.part(g.limb([P(-7, 0), P(11, 0)], 2.4, smooth=False), WOOD, "round", bias=.2); g.halo(*P(11, 0), 9, "#ff7c14", 130); molten_hammer(g, P, 10.4, 6, 7.4); b.arm(1, SMITH, h, LEATHER, 5.6)
        h = b.at(-1, -4, 11); b.arm(-1, SMITH, h, LEATHER, 5.6); P = along(*h, 196); g.part(g.limb([P(-3, 0), P(9, -1)], 1.6, smooth=False), COAL, "round", bias=.3); g.part(g.limb([P(-3, 1), P(9, 1.6)], 1.6, smooth=False), COAL, "round", bias=.5); g.part(g.poly([P(7, -2), P(11, -2), P(11, 3), P(7, 3)]), HOT, "bevel", bevel=.8, bias=.8)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 11.4 + l, b.sy - 1.4, 5, 3.8), COAL, "round", bias=.4 - .4 * (d > 0)); g.px(b.cx + d * 11.4 + l, b.sy - 2, "#fc9428")
    return g.image()


def anvil(p):
    """The smith's anvil, with a pool of what everything's made of."""
    g = fig(); f, hit = p, p == 3
    g.shadow_on_floor(24, 45.4, 18, 2, 130); g.halo(26, 14, 15, "#ff7c14", 110 + 60 * hit)
    g.part(g.poly([(8, 45.6), (10, 38), (16, 35), (34, 35), (40, 38), (42, 45.6)]), COAL, "bevel", bevel=2.6, bias=-.1); g.part(g.poly([(17, 37), (19, 28), (31, 28), (33, 37)]), COAL, "bevel", bevel=2.4, bias=.1)
    for x in (15, 25, 35):
        g.part(g.poly([(x - 1.6, 39.4), (x + 1.6, 39.4), (x + 1.2, 43.4), (x - 1.2, 43.4)]), HOT, "flat", bias=.6 + .5 * hit)
    g.part(g.poly([(2, 18), (12, 16), (44, 16), (46, 20), (42, 26), (32, 30), (18, 30), (12, 25), (6, 23)]), COAL, "bevel", bevel=3, bias=.2)
    g.part(g.ell(28, 17, 15, 3), COAL, "round", bias=.6); g.part(g.ell(28, 17, 13, 2), HOT, "flat", bias=.5 + .6 * hit, shadow=False); g.stroke([(19, 17), (25, 16.4), (32, 17.2), (37, 16.6)], "#fff08c", smooth=False)
    for x in (22, 28, 34):     # runes
        g.stroke([(x - 1, 21), (x + 1, 23), (x - 1, 25)], "#ffdc74" if hit else "#fc9428", smooth=False)
    for k, (x, h, w) in enumerate(((20, 7, 5), (28, 10, 7), (36, 7, 5))):
        flame(g, x, 17, h * (1.4 if hit else 1), w, f + k, FIRE, 3)
    for x, y in ((14, 8), (40, 7), (24, 3), (34, 2)) if hit else ((40, 9 - f),):
        g.part(g.ell(x, y, 1.5), HOT, "round", bias=.8)
    return g.image()


# ---- the dragon

AURUM = ramp("#2c1002", "#743404", "#bc6c0c", "#f0a824", "#ffdc6c", "#fffadc")
WINGR = ramp("#1c0408", "#540e14", "#942420", "#d04c30", "#f8905c", "#ffd8b0")
BELLY = ramp("#50280c", "#a0642c", "#dca860", "#fcdc9c", "#fff8d8", "#ffffff")


def gold_head(g, x, y, k, open_, asleep=False):
    q = lambda a, c: (x + a * k, y + c * k)  # noqa: E731
    for a, m in ((-7, -.2), (-3.6, .2)):
        g.part(g.limb([q(a + 4, -3), q(a - 2, -7.4), q(a - 8, -8)], [3.4 * k, 2.6 * k, .7]), BONE, "round", bias=m)
    g.part(g.poly([q(-4, 1), q(-9, 2.4), q(-6, 4), q(-9, 6.4), q(-3, 6)]), WINGR, "bevel", bevel=1, bias=.2)
    g.part(g.poly([q(-1, 3), q(7, 4 + open_), q(12, 3 + open_), q(11, 6 + open_), q(3, 7.4 + open_ * .5), q(-3, 6)]), AURUM, "bevel", bevel=1.4 * k, bias=-.2)
    if open_:
        g.part(g.poly([q(0, 2), q(12, 2), q(11, 4 + open_), q(3, 5 + open_ * .4)]), CRIMSON, "flat", bias=-1.3, line=False, shadow=False)
    g.part(g.poly([q(-5, -1), q(-2, -5.4), q(3, -5), q(6, -2.4), q(12.4, -2), q(13.4, 1.6), q(7, 3), q(0, 4.6), q(-5, 4)]), AURUM, "round", bias=.6, gain=1.2)
    for a in (5, 8, 11):
        g.part(g.poly([q(a - .9, 2.2), q(a + .9, 2), q(a, 4.8)]), WHITE, "flat", bias=.6, shadow=False)
    if asleep:
        g.stroke([q(1.4, -1.4), q(3, -.6), q(4.6, -1.4)], "#743404", smooth=False)
    else:
        lit(g, *q(1.8, -2.4), "#ff4c28", 3, 2); g.stroke([q(.8, -3.6), q(5, -1.8)], "#2c1002", smooth=False)
    g.px(*q(11.4, -.8), INK)


def dragon(p):
    """A dragon of gold, asleep on gold. Then somebody touches the treasure."""
    hit = p == 3
    g = big(hit)
    if p == 0:     # curled up, chin on its tail
        g.shadow_on_floor(24, 45.4, 22, 2, 130)
        for x, y, r in ((5, 43, 3), (43, 43.4, 3), (12, 44.4, 2.6), (36, 44.6, 2.6)):
            g.part(g.ell(x, y, r, 1.4), GOLD, "round", bias=.3)
        g.part(g.poly([(4, 38), (6, 27), (15, 20), (27, 20), (37, 27), (39, 37), (32, 43), (12, 43)], smooth=True), AURUM, "round", bias=0)
        for k in range(8):     # the ridge
            a = math.radians(196 + k * 19); x, y = 21.6 + math.cos(a) * 16, 32 + math.sin(a) * 11.4; spike(g, x, y, 196 + k * 19 + 90 - 8, 4.4, 3, WINGR, .1)
        g.part(g.poly([(8, 31), (12, 18), (17, 14), (24, 18), (30, 21), (33, 30), (27, 28), (24, 34), (19, 30), (15, 36), (12, 31)]), WINGR, "bevel", bevel=2.6, bias=.2)     # a wing folded over
        for q in ((24, 34), (15, 36), (33, 30)):
            g.part(g.limb([(17, 15), q], [2.4, .9], smooth=False), AURUM, "round", bias=.3)
        g.part(g.limb([(6, 36), (5, 42), (16, 44), (30, 43.4), (40, 44)], [6, 6.4, 6, 4.4, 1]), AURUM, "round", bias=.2)
        for x in (10, 15, 20, 25):
            g.crease([(x, 41.4), (x + 1, 44)], -1, smooth=False)
        g.part(g.limb([(33, 27), (39, 28), (38, 35)], [9, 8, 7]), AURUM, "round", bias=.1)
        gold_head(g, 31.4, 36.6, 1.02, 0, True)
        for x, y, k in ((42, 22, 1), (45, 15, .7)):     # it snores
            for w, c in ((3.4 * k, "#8c96aa"), (0, "#ffffff")):
                g.stroke([(x - 2.4 * k, y - 2.4 * k), (x + 1.6 * k, y - 2.4 * k), (x - 2.4 * k, y + 1.6 * k), (x + 1.6 * k, y + 1.6 * k)], "#ffffff", smooth=False)
        return g.image()
    s, t = (0, 1.8, -1.8, 0)[p], (0, .6, 0, 0)[p]
    g.shadow_on_floor(22, 45.4, 20, 2, 130)
    batwing(g, 21, 19 + t, 1, 21, 15 + (p == 2) * 2, WINGR, AURUM, 4, 10, -.7)
    g.part(g.limb([(10, 35), (3, 36), (2, 42), (9, 44.6), (16, 43.4)], [9, 6.6, 4.6, 3, 1]), AURUM, "round", bias=-.1)
    for x, d in ((30, 1), (15, -1)):
        g.part(g.limb([(x, 33 + t), (x + 1 - s * d, 42)], [7.6, 5.4]), AURUM, "round", bias=-.7); g.part(g.ell(x + 3 - s * d, 44, 4.4, 1.9), AURUM, "round", bias=-.6)
    g.part(g.poly([(5, 34 + t), (8, 25 + t), (18, 20 + t), (29, 17 + t), (35, 23 + t), (34, 34 + t), (26, 39 + t), (10, 40 + t)], smooth=True), AURUM, "round", bias=.1, gain=1.1)
    g.part(g.poly([(34, 21 + t), (35.4, 30 + t), (30, 38 + t), (18, 40 + t), (24, 35 + t), (29, 28 + t)]), BELLY, "bevel", bevel=1.8, bias=0)
    for q in ((31, 26), (30, 30), (27, 34)):
        g.crease([(q[0] - 1, q[1] + t), (q[0] + 4, q[1] + 1.6 + t)], -1, smooth=False)
    for x, d in ((10, 1), (27.6, -1)):
        xx = x + s * d; g.part(g.limb([(x, 33 + t), (xx - 1, 38), (xx, 42.4)], [10, 6.6, 5.4]), AURUM, "round", bias=.3); g.part(g.poly([(xx - 3, 41.6), (xx + 3, 41.6), (xx + 6, 45.6), (xx - 3.4, 45.6)]), AURUM, "bevel", bevel=1.4, bias=.4)
        for c in (.6, 3, 5.4):
            spike(g, xx + c, 44.4, 104, 3, 1.8, BONE, .4)
    batwing(g, 17, 22 + t, -1, 17, 17 + (p == 2) * 2 + 2 * hit, WINGR, AURUM, 4, 11, .1)
    hx, hy = (35, 9.4 + t) if not hit else (39, 14)
    g.part(g.limb([(29, 23 + t), (33 - 1 * hit, 16 + t), (hx - 1, hy + 1)], [12, 9.4, 7.4]), AURUM, "round", bias=.2)
    for k in range(4):
        spike(g, 24 + k * 1.6 + hit * k, 19 - k * 2.8 + t + hit * k * .6, -50 + k * 5, 4.6, 2.8, WINGR, .2)
    gold_head(g, hx, hy, .98 if not hit else 1.12, 5 * hit)
    if hit:
        for k, (w, m) in enumerate(((1, -.5), (.68, .4), (.34, 1.4))):
            g.part(g.poly([(54, 19), (62, 20 - 6 * w), (72, 20 - 11 * w), (84 - k * 5, 19 - 12 * w), (81 - k * 5, 18), (94 - k * 7, 21), (84 - k * 5, 25), (91 - k * 7, 25 + 11 * w), (77, 24 + 12 * w), (64, 23 + 8 * w), (55, 22)], smooth=True), FIRE, "round", bias=m, line=k == 0, shadow=False)
    return g.image()


def treasure(p):
    """The dragon's treasure: a chest, a crown, a hill of coins and somebody's last sword."""
    g = fig(); hit = p == 3; j = (0, .6, -.6, 1)[p]
    g.shadow_on_floor(24, 45.4, 22, 2, 130); g.halo(24, 30, 20, "#ffd84c", 80)
    blade(g, 37, 14, 176, 24, 4.6, STEEL, GOLD, BLUE, guard=4.4); g.part(g.ell(37, 9.8, 2), RED, "round", bias=.4)
    g.part(g.poly([(8, 34), (8, 17), (28, 17), (28, 34)]), WOOD, "bevel", bevel=2, bias=.1)
    o = -3 - 2 * hit
    g.part(g.poly([(6, 17 + o * .4), (8, 9 + o), (14, 5 + o), (24, 5 + o), (29, 9 + o), (30, 17 + o * .4)]), WOOD, "bevel", bevel=2.4, bias=.3); g.part(g.poly([(8, 17), (28, 17), (27, 13), (9, 13)]), DARK, "flat", bias=-1)
    for x in (10.4, 25.6):
        g.part(g.limb([(x, 34), (x, 17)], 2.4, smooth=False), GOLD, "round", bias=.1); g.part(g.limb([(x, 15 + o * .4), (x, 7 + o)], 2.4, smooth=False), GOLD, "round", bias=.3)
    for x, y in ((11, 15), (15, 13.6), (19, 14.4), (23, 13.4), (26, 15), (17, 16.4), (21, 16.4)):
        g.part(g.ell(x, y, 2.6, 1.8), GOLD, "round", bias=.4)
    g.part(g.poly([(14.4, 21), (21.6, 21), (21.6, 27), (18, 29), (14.4, 27)]), GOLD, "bevel", bevel=1.2, bias=.2); g.dots([(17.4, 23), (18.4, 23), (18, 24), (18, 25)], INK)
    g.part(g.poly([(1, 45.6), (5, 39), (12, 35), (20, 32), (31, 31), (39, 35), (44, 40), (47, 45.6)]), GOLD, "bevel", bevel=4, bias=-.4)
    for k in range(26):
        a = (k * 37) % 100 / 100; b = (k * 61) % 100 / 100; y = 34.6 + b * 10; w = 6 + (y - 33) * 1.4; x = 25 + (a - .5) * 2 * w * 1.06
        g.part(g.ell(x, y, 2.4, 1.5), GOLD, "round", bias=.2 + .5 * a, shadow=False)
    for x, y, m in ((9, 42, RED), (17, 38.4, CYAN), (29, 36, RED), (37, 41, VIOLET), (24, 43, LEAF)):
        g.part(g.poly([(x - 2, y), (x, y - 2.2), (x + 2, y), (x, y + 2.2)]), m, "bevel", bevel=.9, bias=.4); g.px(x - 1, y - 1, "#ffffff")
    y = 33 - abs(j)     # a crown on top
    g.part(g.poly([(26, y), (25, y - 6), (28, y - 3.6), (30, y - 7.4), (32, y - 3.6), (35, y - 6), (34, y)]), GOLD, "bevel", bevel=1, bias=.7); g.px(30, y - 2, "#dc3c34")
    for x, y in (((4, 30), (42, 26), (32, 4), (3, 14)) if hit else ((42, 27),)):
        g.part(g.ell(x, y, 2, 1.6), GOLD, "round", bias=.6)
    star(g, 12 + 9 * (p % 3), 38 - 2 * (p % 2), 3, WHITE, 0, 1, 4, .25)
    return g.image()


# ---- the marshal

SCARLET = ramp("#1c0408", "#500c14", "#8c1a20", "#c4343a", "#f07468", "#ffc8b4")
HAT = ramp("#04060c", "#0e1420", "#1c2638", "#304058", "#546c8c", "#a0b8d0")


def marshal(p):
    """The Iron Marshal: dead since the last war and still winning it, one eye a coal."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23.6, 1.28, 4.8)
    l, s = b.lean, b.s
    b.cape(SCARLET, 15, 45, -.7)
    b.legs(HAT, HAT, 5.6)
    for d in (-1, 1):
        x = b.cx + d * 5.6 + (s if d < 0 else -s * .8); g.part(g.limb([(x - 3, 37.6), (x + 3, 37.6)], 1.8, smooth=False), GOLD, "round", bias=.1)
    b.torso(SCARLET, 7.8, 6, .1, 3.6)
    for d in (-1, 1):     # the coat's skirts
        g.part(g.poly([(b.cx + d * 2, 31), (b.cx + d * 8, 31), (b.cx + d * 12 + s * .6, 42), (b.cx + d * 5 + s * .6, 40)]), SCARLET, "bevel", bevel=1.8, bias=.2 - .5 * (d > 0)); g.stroke([(b.cx + d * 2.4, 32), (b.cx + d * 5.2 + s * .6, 39.4), (b.cx + d * 11.4 + s * .6, 41.4)], "#f0bc44", smooth=False)
    g.part(g.poly([(b.cx - 3.6 + l, b.sy - 3), (b.cx + 4.6 + l, b.sy - 3), (b.cx + 3.6, 31), (b.cx - 2.6, 31)]), HAT, "bevel", bevel=1.4, bias=.5)
    for q in (0, 3.4, 6.8, 10.2):     # frogging
        for d in (-1, 1):
            g.part(g.limb([(b.cx + .6 + l * .8, b.sy + q), (b.cx + .6 + d * 5.4 + l * .8, b.sy + q - 1)], 1.3, smooth=False), GOLD, "round", bias=.3, shadow=False)
    for q, m in ((-7, CYAN), (-5, RED)):     # medals
        g.part(g.poly([(b.cx + q - .8 + l, b.sy + 1.4), (b.cx + q + .8 + l, b.sy + 1.4), (b.cx + q + l, b.sy + 5)]), m, "flat", bias=.4); g.part(g.ell(b.cx + q + l, b.sy + 6, 1.4), GOLD, "round", bias=.4)
    b.belt(HAT, GOLD, y=32, w=6)
    x, y = b.hx, b.hy
    skull(g, x + .6, y + 1, 1.12, eye="#ff4c28", jaw=1.2 * wide)
    g.part(g.ell(x + 4.4, y + .4, 2.6), GOLD, "round", bias=.2); g.part(g.ell(x + 4.4, y + .4, 1.5), RED, "round", bias=1, line=False, shadow=False)     # the monocle's a coal
    for d in (-1, 1):
        g.part(g.limb([(x + 1, y + 4.4), (x + 1 + d * 5, y + 5), (x + 1 + d * 8.4, y + 2)], [2.2, 2, .7]), GREY, "round", bias=.4)
    g.part(g.poly([(x - 17, y - 1.4), (x - 14, y - 7), (x - 7, y - 11.4), (x + 1, y - 12.6), (x + 9, y - 11.4), (x + 15.4, y - 7), (x + 18, y - 1.4), (x + 9, y - 4.4), (x + .6, y - 5.4), (x - 8, y - 4.4)]), HAT, "bevel", bevel=2.4, bias=.3); g.stroke([(x - 16, y - 2.4), (x - 7.6, y - 5), (x + .8, y - 6.2), (x + 8.6, y - 5), (x + 17, y - 2.4)], "#f0bc44", smooth=False)
    skull(g, x + 1, y - 8.4, .44, GOLD, "#0a0810"); g.part(g.limb([(x + 8, y - 9), (x + 6, y - 15), (x - 2, y - 14.4)], [2.4, 4, .8]), RED, "round", bias=.3)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 9.8 + l, b.sy - 1, 5, 3), GOLD, "round", bias=.3 - .3 * (d > 0))
        for q in (-3.4, -1.1, 1.2, 3.5):
            g.part(g.limb([(b.cx + d * 9.8 + q + l, b.sy + 1), (b.cx + d * 10.2 + q + l, b.sy + 4)], 1.4, smooth=False), GOLD, "round", bias=.1 - .3 * (d > 0))
    if wide:     # the sabre points, and everybody fires
        blade(g, b.cx + 17, b.sy - 1, 84, 44, 5.4, STEEL, GOLD, curve=-2, guard=4); P = along(b.cx + 17, b.sy - 1, 84); g.part(g.limb([P(-3, 3), P(0, 4.6), P(3, 3)], 1.4), GOLD, "round", bias=.3); b.arm(1, SCARLET, (b.cx + 16.4, b.sy - 1), WHITE, 5.2)
        for y0, x0 in ((11, 78), (33, 74), (39, 84)):
            g.part(g.limb([(x0 - 16, y0), (x0, y0)], [.7, 2.4], smooth=False), FIRE, "round", bias=.6); g.part(g.ell(x0, y0, 2.6), IRON, "round", bias=.5)
    else:
        h = b.at(1, 4, 9); blade(g, *h, 12, 25, 4.4, STEEL, GOLD, curve=2, guard=3.4); P = along(*h, 12); g.part(g.limb([P(-3, -3), P(0, -4), P(3, -3)], 1.2), GOLD, "round", bias=.3); b.arm(1, SCARLET, h, WHITE, 5.2)
    h = b.at(-1, -2.4, 10.6); P = along(*h, 200); g.part(g.limb([P(-4, 0), P(7, 0)], 2.4, smooth=False), HAT, "round", bias=.6); g.part(g.ell(*P(7.6, 0), 1.8), GOLD, "round", bias=.3); g.part(g.ell(*P(-4.4, 0), 1.6), GOLD, "round", bias=.3); b.arm(-1, SCARLET, h, WHITE, 5.2)
    return g.image()


def soldier(p):
    """One of the marshal's regiment, at attention since they fell."""
    wide = p == 3
    g = fig(wide); b = Man(g, p, 21, 1, 3)
    b.legs(CLOTH, DARK, 5)
    b.torso(SCARLET, 7.6, 5.4, .1)
    for d in (-1, 1):
        g.part(g.limb([(b.cx + d * 6 + b.lean, b.sy - 2), (b.cx - d * 4.6, b.hip - 2)], 2.2, smooth=False), CLOTH, "round", bias=.4)
    g.part(g.ell(b.cx + .6 + b.lean * .6, b.sy + 5.6, 1.7), GOLD, "round", bias=.4); b.belt(DARK, GOLD, w=6)
    x, y = b.hx, b.hy + 1
    skull(g, x + .4, y + .6, .96, eye="#ff4c28", jaw=1.4 * wide)
    g.part(g.poly([(x - 6.6, y - 3), (x - 6.4, y - 13.4), (x + 6.8, y - 13.4), (x + 7, y - 3)]), HAT, "bevel", bevel=2, bias=.4); g.part(g.limb([(x - 6.6, y - 3.4), (x + 9.6, y - 2.6)], 2.4, smooth=False), HAT, "round", bias=.7); g.part(g.poly([(x - 1, y - 11), (x + 4, y - 11), (x + 3.6, y - 6.6), (x + 1.4, y - 5), (x - .8, y - 6.6)]), GOLD, "bevel", bevel=1, bias=.3); g.part(g.ell(x + .4, y - 14.4, 2.4, 2), RED, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 8 + b.lean, b.sy - 1.6, 3.4, 2), GOLD, "round", bias=.2)
    if wide:
        P = along(40, 22, 90); g.part(g.poly([P(-14, 0), P(-4, -2), P(16, -1.6), P(16, 1.4), P(-4, 2), P(-14, 5)]), WOOD, "bevel", bevel=1.2, bias=.2); g.part(g.limb([P(2, -1.4), P(24, -1.4)], 2.2, smooth=False), STEEL, "round", bias=.1); g.part(g.poly([P(23, .4), P(36, .2), P(23, 2.2)]), STEEL, "bevel", bevel=.7, bias=.5)
        star(g, *P(28, -1.6), 8, FIRE, 0, .4, 6, .4); star(g, *P(28, -1.6), 4.6, YELLOW, 30, 1, 6, .5); g.part(g.limb([(76, 20.4), (88, 20.4)], [.7, 2.6], smooth=False), FIRE, "round", bias=.5); g.part(g.ell(88, 20.4, 2.4), IRON, "round", bias=.4)
        b.arm(-1, SCARLET, (39, 24), WHITE, 5, bias=.4); b.arm(1, SCARLET, (48, 23), WHITE, 5)
    else:
        P = along(b.cx + 13, 30 + b.t, 4); g.part(g.poly([P(-13, -2.4), P(-12, 2.6), P(-2, 1.4), P(8, 1.2), P(8, -1.2), P(-2, -1.4)]), WOOD, "bevel", bevel=1.2, bias=.2); g.part(g.limb([P(0, -.8), P(16, -.8)], 1.8, smooth=False), STEEL, "round", bias=.1); g.part(g.poly([P(15, -.4), P(26, 0), P(15, 1.6)]), STEEL, "bevel", bevel=.7, bias=.5)
        b.arm(1, SCARLET, P(0, 0), WHITE, 5); b.arm(-1, SCARLET, b.at(-1, -1.4, 11.4), WHITE, 5)
    return g.image()


# ---- the magistrate

JUDGE = ramp("#0e0628", "#28125c", "#48249a", "#6e44d0", "#a888f4", "#e4d8ff")
WIG = ramp("#403430", "#8c7c6c", "#c4b49c", "#ece0c8", "#fffcec", "#ffffff")


def magistrate(p):
    """The Gilded Magistrate: a golden face, a wig, a verdict already written, a gavel to end it."""
    wide = p == 3
    g = big(wide); b = Man(g, p, 23.6, 1.24, 4.8)
    l, s = b.lean, b.s
    b.robe(CLOTH, 7, 9.4, 45, 0)
    g.part(g.poly([(b.cx - 1.6 + l, b.sy), (b.cx + 2.8 + l, b.sy), (b.cx + 3.4 + s * .5, 44), (b.cx - 2.2 + s * .5, 44)]), GOLD, "bevel", bevel=1, bias=-.1)
    for q in range(5):
        g.part(g.ell(b.cx + .6 + s * .1 * q, 26 + q * 4, 1.2), RED, "round", bias=.4, shadow=False)
    for d in (-1, 1):     # the gown, open
        g.part(g.poly([(b.cx + d * 4 + l, b.sy - 3.6), (b.cx + d * 10.4 + l, b.sy - 3), (b.cx + d * 13, 32), (b.cx + d * 16 + s * .6, 45), (b.cx + d * 7 + s * .6, 45), (b.cx + d * 5.4, 31)]), JUDGE, "bevel", bevel=2.6, bias=.1 - .4 * (d > 0)); g.stroke([(b.cx + d * 4.6 + l, b.sy - 2), (b.cx + d * 6, 31), (b.cx + d * 7.8 + s * .6, 44)], "#f0bc44", smooth=False)
        g.crease([(b.cx + d * 9, 30), (b.cx + d * 11.4 + s * .6, 43)], -1)
        for y in (35, 40):
            star(g, b.cx + d * 11 + s * .4, y, 1.7, GOLD, 0, .6)
    x, y = b.hx, b.hy
    for d in (-1, 1):     # the wig falls in curls
        for k in range(5):
            g.part(g.ell(x + .4 + d * (7.6 + k * .5), y - 3 + k * 3.7, 3.4, 2.5), WIG, "round", bias=.2 - .4 * (d > 0)); g.crease([(x + d * (6.6 + k * .5), y - 3 + k * 3.7), (x + d * (8.6 + k * .5), y - 2.4 + k * 3.7)], -1, smooth=False)
    g.part(g.poly([(x - 4.6, y - 5), (x + 5.6, y - 5), (x + 6, y + 2), (x + 2.6, y + 7.4), (x - 1.4, y + 7.4), (x - 5, y + 2)]), GOLD, "round", bias=.8, gain=1.1)
    for d in (-1, 1):
        ex = x + .6 + d * 2.7; g.part(g.poly([(ex - 1.9, y - .6 + (d < 0) * .6), (ex + 1.9, y - .6 + (d > 0) * .6), (ex + 1.4, y + 1.2), (ex - 1.4, y + 1.2)]), DARK, "flat", bias=-1.4, line=False, shadow=False); lit(g, ex - .4, y - .2, "#b88cff" if not wide else "#ff5c48", 2, 1)
        g.stroke([(ex - 2, y - 2.4 - d * .6), (ex + 2, y - 2.4 + d * .6)], "#744610", smooth=False)
    g.part(g.poly([(x - .2, y - 1), (x + 1.4, y - 1), (x + 2.2, y + 2.8), (x - .8, y + 2.8)]), GOLD, "bevel", bevel=.7, bias=.9); g.stroke([(x - 1.6, y + 5), (x + .6, y + 4.4), (x + 2.8, y + 5)], "#56300f", smooth=False); g.stroke([(x - 3, y + 1.8), (x - 3.4, y + 4.4)], "#5cd4ff", smooth=False)
    for q, r in ((-5, 3.2), (-1.8, 3.8), (2.4, 3.8), (6, 3.2)):
        g.part(g.ell(x + q, y - 6 - (r > 3.5) * 1, r, 3), WIG, "round", bias=.4)
    g.part(g.poly([(x - 6, y - 8), (x + 7, y - 8), (x + 5.4, y - 12.4), (x - 4.4, y - 12.4)]), DARK, "bevel", bevel=1.4, bias=1.6); g.part(g.limb([(x - 6, y - 8.4), (x + 7, y - 8.4)], 1.8, smooth=False), GOLD, "round", bias=.3)
    # the scales in one hand
    h = b.at(-1, -5.4, 2 if not wide else 5); tilt = (0, 1.6, -1.6, 3)[p]
    g.part(g.limb([(h[0], h[1] + 4), (h[0], h[1] - 7)], 1.6, smooth=False), GOLD, "round", bias=.3); g.part(g.limb([(h[0] - 6.4, h[1] - 6 + tilt * .5), (h[0] + 6.4, h[1] - 6 - tilt * .5)], 1.6, smooth=False), GOLD, "round", bias=.3)
    for d in (-1, 1):
        a = (h[0] + d * 6, h[1] - 5.4 - d * tilt * .5)
        for q in (-2.4, 2.4):
            g.stroke([a, (a[0] + q, a[1] + 6)], "#f0bc44", smooth=False)
        g.part(g.poly([(a[0] - 3.4, a[1] + 6), (a[0] + 3.4, a[1] + 6), (a[0] + 1.8, a[1] + 8.4), (a[0] - 1.8, a[1] + 8.4)]), GOLD, "bevel", bevel=.9, bias=.3)
    b.arm(-1, JUDGE, h, GOLD, 5.6)

    def gavel(P, u, w, h_):
        g.part(g.poly([P(u - h_ / 2, -w), P(u + h_ / 2, -w), P(u + h_ / 2, w), P(u - h_ / 2, w)]), WOOD, "round", bias=.3)
        for v in (-w, -w * .44, w * .44, w) if w > 8 else (-w, w):
            g.part(g.limb([P(u - h_ * .56, v), P(u + h_ * .56, v)], h_ * .2, smooth=False), GOLD, "round", bias=.3)
    if wide:
        P = along(b.cx + 18, b.sy + 1, 88); g.part(g.limb([P(-5, 0), P(24, 0)], 2.8, smooth=False), WOOD, "round", bias=.2)
        for k in range(8):
            a = -75 + k * 21.4; Q = along(*P(30, 0), 90 + a); g.part(g.poly([Q(9, -1.8), Q(18 + 3 * (k % 2), 0), Q(9, 1.8)]), YELLOW if k % 2 else VIOLET, "bevel", bevel=1, bias=.5)
        gavel(P, 28, 13, 13); b.arm(1, JUDGE, P(0, 0), GOLD, 5.6)
    else:
        h = b.at(1, 4.4, 10); P = along(*h, 168); g.part(g.limb([P(-6, 0), P(9, 0)], 2.2, smooth=False), WOOD, "round", bias=.2); gavel(P, 9.4, 5.6, 7); b.arm(1, JUDGE, h, GOLD, 5.6)
    return g.image()


# ---- the prophet

DAWN = ramp("#4c1c04", "#b05a10", "#f09c28", "#ffd454", "#fff4a8", "#ffffff")
DUSK = ramp("#080418", "#1c1044", "#38207c", "#5c3cb8", "#9c84f0", "#e0d4ff")
PALEROBE = ramp("#403848", "#888094", "#c0b8c8", "#ece6f0", "#ffffff", "#ffffff")


def prophet(p):
    """The Pale Prophet: one half robed for the dawn, one for the dusk, and nobody inside."""
    hit = p == 3
    g = big(); t = (0, -1.2, 1, -1.6)[p]; w = (0, 1, -1, 0)[p]
    g.shadow_on_floor(24, 45.6, 11, 1.6, 90)
    for k in range(16):     # half a sun, half a moon's night behind the head
        P = along(24, 13 + t, k * 22.5 + 11); sun = k >= 8
        g.part(g.poly([P(9, -1.9), P(15 + 2 * (k % 2) + 1.4 * hit, 0), P(9, 1.9)]), DAWN if sun else DUSK, "bevel", bevel=.9, bias=.3)
    g.part(g.ring(24, 13 + t, 11, 1.8, a0=90, a1=270), GOLD, "round", bias=.3); g.part(g.ring(24, 13 + t, 11, 1.8, a0=-90, a1=90), VIOLET, "round", bias=.4)
    hem = [(35 + w, 43 + t), (31 + w, 40 + t), (28 + w, 45 + t), (24, 41 + t)]
    g.part(g.poly([(24, 15 + t), (32, 16 + t), (34, 26 + t)] + hem), DUSK, "bevel", bevel=2.8, bias=.2)
    g.part(g.poly([(24, 15 + t), (16, 16 + t), (14, 26 + t), (12 + w, 43 + t), (16 + w, 40 + t), (20 + w, 45 + t), (24, 41 + t)]), PALEROBE, "bevel", bevel=2.8, bias=0)
    for q in ((-6, 28, -8, 40), (-3, 25, -4, 40)):
        g.crease([(24 + q[0], q[1] + t), (24 + q[2] + w, q[3] + t)], -1)
    for x, y in ((28, 30), (31, 35), (29, 39), (33, 28), (27, 35)):
        g.px(x, y + t, "#e0d4ff")
    g.part(g.poly([(21.6, 19 + t), (26.4, 19 + t), (27, 38 + t), (24, 42 + t), (21, 38 + t)]), GOLD, "bevel", bevel=1.2, bias=.1)
    for k, y in enumerate((23, 28, 33)):
        g.part(g.ell(24, y + t, 1.9), RED, "round", bias=.3); g.part(g.ell(24.8, y - .4 + t, 1), GOLD, "flat", bias=.4, line=False, shadow=False)
    x, y = 24, 13 + t     # the hood, two halves
    g.part(g.poly([(x, y - 12), (x - 5, y - 8), (x - 8.6, y - 1), (x - 8.4, y + 6), (x - 4, y + 9.4), (x, y + 9.6)]), PALEROBE, "bevel", bevel=2.4, bias=.3); g.part(g.poly([(x, y - 12), (x + 5, y - 8), (x + 8.6, y - 1), (x + 8.4, y + 6), (x + 4, y + 9.4), (x, y + 9.6)]), DUSK, "bevel", bevel=2.4, bias=.5)
    g.part(g.poly([(x - 5.4, y + 3), (x - 4.8, y - 2.6), (x, y - 6), (x + 4.8, y - 2.6), (x + 5.4, y + 3), (x, y + 7.4)]), DARK, "flat", bias=-1.4)
    lit(g, x - 3.8, y - 1, "#ffd454", 3, 2); lit(g, x + 2, y - 1, "#b88cff", 3, 2); g.part(g.poly([(x, y - 11), (x + 2, y - 8), (x, y - 5), (x - 2, y - 8)]), GOLD, "bevel", bevel=.9, bias=.4)
    for d in (-1, 1):     # what each hand holds up
        h = (24 + d * 16.4, 22 + t - 3 * hit); m = PALEROBE if d < 0 else DUSK
        g.part(g.poly([(24 + d * 6, 17 + t), (24 + d * 10, 17 + t), (h[0] + d * 2.6, h[1] + 1), (h[0] + d * 1, h[1] + 11), (24 + d * 10, 29 + t)]), m, "bevel", bevel=2, bias=.2 - .1 * (d > 0)); g.part(g.limb([(h[0] - 2.6, h[1] + 1), (h[0] + 2.6, h[1] + 1)], 1.6, smooth=False), GOLD, "round", bias=.2); g.part(g.ell(h[0], h[1] - .4, 2.4, 1.8), DARK, "round", bias=1.6)
        c = (h[0] + d * .4, h[1] - 7 - hit); r = 4.2 + 1.2 * hit
        g.halo(*c, r + 6, "#ffd454" if d < 0 else "#8048dc", 160)
        if d < 0:
            for k in range(10):
                P = along(*c, k * 36 + p * 12); g.part(g.poly([P(r - 1, -1.5), P(r + 2.8, 0), P(r - 1, 1.5)]), DAWN, "flat", bias=.2)
            g.part(g.ell(*c, r), DAWN, "round", bias=.7)
        else:
            g.part(g.ell(*c, r), DUSK, "round", bias=0); g.part(g.ell(*c, r) - g.ell(c[0] - r * .5, c[1] - r * .2, r * .9), DUSK, "flat", bias=1.8, line=False, shadow=False)
            for k in range(5):
                P = along(*c, k * 72 + p * 14); g.part(g.ell(*P(r + 2, 0), 1), VIOLET, "round", bias=.8)
    return g.image()


def orb(light):
    def draw(p):
        g = fig(); t = (0, -1.2, 1.2, 0)[p]; hit = p == 3; c = (24, 24 + t); r = 11.4 + 2 * hit; m = DAWN if light else DUSK
        g.halo(*c, 23, "#ffd454" if light else "#8048dc", 130)
        n = 12 if light else 9
        for k in range(n):
            P = along(*c, k * 360 / n + p * 9); ln = (8 if k % 2 else 5.4) + 1.4 * hit
            if light:
                g.part(g.poly([P(r - 2, -3), P(r + ln, 0), P(r - 2, 3)]), DAWN, "bevel", bevel=1.4, bias=-.1 + .3 * (k % 2))
            else:
                g.part(g.limb([P(r - 2, 0), P(r + ln * .5, 1.6), P(r + ln, 5)], [5, 3.4, .8]), VIOLET, "round", bias=-.1 + .3 * (k % 2))
        g.part(g.ell(*c, r), m, "round", bias=.2 if light else -.1, gain=1.2)
        if light:
            g.part(g.ring(*c, r * .8, 1.4, a0=150, a1=290), DAWN, "flat", bias=1.6, line=False, shadow=False)
        else:
            g.part(g.ell(*c, r - .6) - g.ell(c[0] - r * .44, c[1] - r * .16, r * .96), DUSK, "round", bias=1.6, line=False, shadow=False)
            for x, y in ((-6, -5), (-2, -8), (-7, 3), (1, 6)):
                g.px(c[0] + x, c[1] + y, "#e0d4ff")
        dk = "#7c3404" if light else "#e0d4ff"; x, y = c[0] - (0 if light else 2.4), c[1]
        for d in (-1, 1):     # a face: shut, until it strikes
            e = x + d * 4.4
            if hit:
                g.part(g.ell(e, y - 1.4, 2.2, 1.7), WHITE if light else VIOLET, "flat", bias=1, shadow=False); g.px(e, y - 1.4, INK)
            else:
                g.stroke([(e - 2, y - 1.6), (e, y - .4), (e + 2, y - 1.6)], dk, smooth=False)
        if hit:
            g.part(g.ell(x, y + 4.6, 2.4, 2.8), DARK, "flat", bias=-1, shadow=False)
        else:
            g.stroke([(x - 2.4, y + 4), (x, y + 5.2), (x + 2.4, y + 4)], dk, smooth=False)
        return g.image()
    return draw


SPRITES = {
    "R2 Haunted Piano": piano, "R2 Pack Alpha": pack_alpha, "R2 Beast Merchant": merchant, "R2 False Sword": false_sword,
    "R2 Rebel Commander": commander, "R2 Critter Brood": brood, "R2 Critter Goliath": goliath, "R2 Infernal Ironsmith": ironsmith,
    "R2 Infernal Anvil": anvil, "R2 Slumbering Dragon": dragon, "R2 Dragon's Treasure": treasure, "R2 Iron Marshal": marshal,
    "R2 Marshal's Soldier": soldier, "R2 Gilded Magistrate": magistrate, "R2 Magistrate's Double": magistrate,
    "R2 Pale Prophet": prophet, "R2 Orb of Dawn": orb(True), "R2 Orb of Dusk": orb(False),
}
