"""The Elder dungeons' shots, 32x32, three frames each, pointing right (tools/elder/shots.py): for every
dungeon, what each of the stock shots its monsters fired is now, in that dungeon's own terms. The forms are
Realm 2's (tools/realm2/drawn/shots.py) and those below. As there, a shape says what a shot does: long and
sharp flies straight, round comes in rings, a wide crescent sweeps. A shot that was one colour among several
of its dungeon keeps it, so that a pattern is read as it was."""
import math
import zlib

import numpy as np
from PIL import Image

from crucible.caedryn import along
from crucible.forge import ramp
from realm2.drawn import shots as S
from realm2.drawn import shots2 as T
from realm2.drawn.kit import *  # noqa: F401,F403
from realm2.drawn.shots import (AMETHYST, AZURE, FOAM, INKY, JADE, MAGENTA, RUBY, TOXIC, arrow, bolt, boulder, cell, claw, cloud, drop, feather, fireball,
                                glaive, glint, lance, orb, shard, shield, skull, slash, star, streaks, tail, wave)
from .kit import ASH, OLDBONE, ROT, SHROUD, SOUL, VERD

VOID = ramp("#04021a", "#120a48", "#2a1a80", "#4c2cb8", "#8060e8", "#c8b8ff")
HOT = ramp("#30001c", "#8c0850", "#dc1878", "#ff48a4", "#ffa8d4", "#ffffff")
MARBLE = ramp("#1c1e2c", "#5c6078", "#9498b0", "#c8ccdc", "#f0f2fa", "#ffffff")
SLATE = ramp("#080c14", "#1a2430", "#34485a", "#547082", "#88a8b8", "#d4ecf0")
GINGER = ramp("#2c1004", "#7c3408", "#c05c10", "#f08c28", "#ffc46c", "#fff0c8")
EMBER = ramp("#140404", "#3c0c08", "#701808", "#ac3010", "#ec6c24", "#ffd484")
FROST = ramp("#0c2444", "#1c5c94", "#3c98d0", "#84d0f8", "#d0f4ff", "#ffffff")
BLOOD = ramp("#200008", "#600414", "#a00c20", "#e02838", "#ff7470", "#ffd8c8")


# ------------------------------------------------------------------------------------------------
# more forms


def beam(f, mat, core="#ffffff"):
    """A length of a beam: edge to edge, so that a row of them is one."""
    g = cell()
    for q, b in ((8.4, -.9), (6, .1), (3.4, 1.2)):
        w = [q + math.sin((x + f * 5.33) * .39) * .9 for x in range(-2, 36, 4)]
        g.part(g.poly([(x, 16 - w[k]) for k, x in enumerate(range(-2, 36, 4))] + [(x, 16 + w[-1 - k]) for k, x in enumerate(range(34, -3, -4))]), mat, "flat", bias=b, line=False, shadow=False)
    g.stroke([(-1, 15.5), (33, 15.5)], core, smooth=False)
    for k in range(3):
        x = (k * 11 + f * 4) % 32
        g.stroke([(x, 12 + k * 3), (x + 5, 12 + k * 3)], core, smooth=False)
    return g.image()


def ring(f, mat, back=None, gems=None):
    """A hoop flying flat on: a hole in the middle to stand in, if you're quick."""
    g = cell()
    g.part(g.ring(16, 16, 12.4 + (f == 1) * .6, 4.2), mat, "round", bias=.2)
    for k in range(6):
        P = along(16, 16, k * 60 + f * 20)
        g.part(g.poly([P(10.4, -2), P(15.4, 0), P(10.4, 2)]), back or mat, "bevel", bevel=1, bias=.7)
        if gems:
            g.part(g.ell(*along(16, 16, k * 60 + 30 + f * 20)(12.2, 0), 1.7), gems, "round", bias=.8)
    return g.image()


def boomerang(f, mat, trim=None, eye=None):
    """Two blades and an elbow, the elbow first (SPIN)."""
    g = cell()
    g.part(g.poly([(3, 2), (9, 1), (22, 8), (30.4, 16), (22, 24), (9, 31), (3, 30), (5, 25), (15, 19), (17.6, 16), (15, 13), (5, 7)], smooth=False), mat, "bevel", bevel=3.4, bias=.3)
    if trim:
        for q in (0, 1):
            pts = [(3, 2), (9, 1), (13, 3.2), (9, 9.2), (5, 7)]
            g.part(g.poly([(x, 32 - y) if q else (x, y) for x, y in pts]), trim, "bevel", bevel=1.4, bias=.3)
    g.stroke([(10, 3), (21, 9), (27, 15)], "#ffffff", smooth=False)
    g.part(g.ell(23, 16, 3.2), eye or trim or mat, "round", bias=.7)
    glint(g, *((11, 4), (24, 13), (11, 28))[f], 2)
    return g.image()


def dagger(f, mat, hilt=GOLD, grip=LEATHER, trail=None, curve=0.0):
    """A knife, point first: a long blade with a groove down it, a guard wider than the hand."""
    g = cell()
    c = curve
    g.part(g.limb([(2.4, 16), (9, 16)], 3, smooth=False), grip, "round", bias=.3)
    for x in (4.6, 6.8):
        g.crease([(x, 14), (x + .8, 18)], -2, smooth=False)
    g.part(g.ell(1.8, 16, 2), hilt, "round", bias=.5)
    up = [(10, 12.6), (17, 11.6 - c * .5), (24, 11.4 - c * .9), (31.9, 16 - c * .9)]
    low = [(24, 19.4 - c * .1), (17, 20 + c * .2), (10, 19.4)]
    g.part(g.poly(up + low), mat, "flat", bias=1.1)
    g.part(g.poly([(10, 16), (18, 16 - c * .2), (25, 15.8 - c * .55), (31.9, 16 - c * .9)] + low), mat, "flat", bias=-.9, line=False, shadow=False)
    g.crease([(12, 16), (18, 16 - c * .2), (25, 15.6 - c * .5)], -2, smooth=False)
    g.stroke([(12, 13), (17, 12.6 - c * .5), (25, 12.8 - c * .85)], "#ffffff", smooth=False)
    g.part(g.poly([(8, 7.4), (10.6, 6.6), (12, 12), (12, 20), (10.6, 25.4), (8, 24.6), (9.2, 16)]), hilt, "bevel", bevel=1.2, bias=.4)
    g.part(g.ell(10.2, 16, 1.7), trail and FIRE or hilt, "round", bias=1.2)
    return g.image()


def shard(f, mat, deep=None, w=6.4, x0=4, wings=True, glow="#ffffff"):
    """A long crystal lying along its flight, cut in facets, a light running through it."""
    g = cell()
    deep = deep or mat
    if wings:
        for a in (-130, -50):
            P = along(11, 16, a)
            q = 12.4 + (f == 1)
            g.part(g.poly([P(0, -2.6), P(q * .7, -2), P(q, 0), P(q * .7, 2), P(0, 2.6)]), deep, "bevel", bevel=1.4, bias=.3)
    up = [(x0, 15), (x0 + 6, 16 - w), (21, 16 - w * .92), (31.9, 16)]
    low = [(21, 16 + w * .92), (x0 + 6, 16 + w), (x0, 17)]
    g.part(g.poly(up + low), mat, "flat", bias=.4)
    for pts, b in (([(x0 + 6, 16 - w), (14, 16 - w * .97), (17, 14.4), (10, 14)], 1.5), ([(14, 16 - w * .97), (21, 16 - w * .92), (24, 14.6), (17, 14.4)], .7), ([(21, 16 - w * .92), (31.9, 16), (24, 14.6)], 1.9),
                   ([(x0, 16), (10, 14), (17, 14.4), (16, 17.8), (9, 17.6)], -.1), ([(17, 14.4), (24, 14.6), (31.9, 16), (23, 17.4), (16, 17.8)], .9),
                   ([(x0, 17), (9, 17.6), (12, 16 + w), (x0 + 6, 16 + w)], -.9), ([(9, 17.6), (16, 17.8), (20, 16 + w * .93), (12, 16 + w)], -.5), ([(16, 17.8), (23, 17.4), (31.9, 16), (21, 16 + w * .92), (20, 16 + w * .93)], -1.2)):
        g.part(g.poly(pts) & g.poly(up + low), mat, "flat", bias=b, line=False, shadow=False)
    g.stroke([(9, 16 - w + 1.4), (15 + f, 16 - w + 1.3)], glow, smooth=False)
    g.stroke([(18, 15.5), (29, 15.5)], glow, smooth=False)
    g.dots([((8, 13, 18)[f], 16), ((9, 14, 19)[f], 16)], glow)
    return g.image()


def spinner(f, mat, hub=GOLD, n=6, r=14.6, teeth=.62):
    """A toothed wheel (SPIN)."""
    g = cell()
    P = []
    for k in range(n):
        q = along(16, 16, k * 360 / n)
        P += [q(r * teeth, -r * .34), q(r, -1), q(r * .92, 2.4), q(r * teeth, r * .3)]
    g.part(g.poly(P), mat, "bevel", bevel=2.6, bias=.3)
    g.part(g.ell(16, 16, r * .4), hub, "round", bias=.2)
    g.part(g.ell(16, 16, r * .17), mat, "round", bias=1.4, shadow=False)
    q = along(16, 16, f * 120)
    glint(g, *q(r * .7, 0), 1)
    return g.image()


def spiral(f, mat, back=None):
    """A little storm turning on itself (SPIN)."""
    g = cell()
    for k in range(3):
        pts = [along(16, 16, k * 120 + u * 34 + f * 14)(2 + u * 2.7, 0) for u in range(6)]
        g.part(g.limb(pts, [6.4, 6, 5.2, 4.4, 3.2, 1]), back if back and k == 1 else mat, "round", bias=.1 + .2 * k)
    g.part(g.ell(16, 16, 4.4), mat, "round", bias=1.2, shadow=False)
    g.dots([(15, 15), (16, 15), (15, 16), (16, 16)], "#ffffff")
    return g.image()


def skullshot(f, mat=BONE, eye="#ff4848", fire=None, s=1.12):
    """A skull with its own wake."""
    g = cell()
    if fire:
        tail(g, f, fire, 15, 15.4, 15, 13, 4, -.4)
    skull(g, 20, 14.6, s, mat, eye, (0, 1.6, .6)[f])
    return g.image()


def bone(f, mat=BONE):
    g = cell()
    g.part(g.limb([(6, 16), (26, 16)], 5.4, smooth=False), mat, "round", bias=.2)
    for x in (5, 27):
        for y in (12, 20):
            g.part(g.ell(x, y, 4.4), mat, "round", bias=.4)
    g.crease([(10, 17.6), (22, 17.6)], -1, smooth=False)
    glint(g, (9, 16, 23)[f], 14.4, 1)
    return g.image()


def ghostly(f, mat, eye="#0c1c28", mouth=True):
    """Someone's spirit coming straight at you."""
    g = cell()
    tail(g, f, mat, 16, 16, 15, 14, 4, -.5)
    g.part(g.poly([(9, 8), (18, 5.4), (27, 8.6), (30.6, 16), (27, 23.4), (18, 26.6), (9, 24)], smooth=True), mat, "round", bias=.4)
    for y in (12.4, 19.6):
        g.part(g.ell(23, y, 2.4, 1.9), DARK, "flat", bias=-1, line=False, shadow=False)
        g.px(23.6, y - .4, "#ffffff")
    if mouth:
        g.part(g.ell(16.6, 16, (2, 2.8, 2.4)[f], 2.4), DARK, "flat", bias=-1, line=False, shadow=False)
    return g.image()


def fang(f, mat=BONE, drip=TOXIC):
    """A fang, still wet."""
    g = cell()
    g.part(g.poly([(3, 7), (11, 5), (22, 9), (31.8, 19), (19, 19), (8, 23), (3, 21)], smooth=True), mat, "round", bias=.4)
    g.part(g.poly([(2, 5), (8, 4.6), (9, 23), (3, 24)], smooth=True), FLESH, "round", bias=.1)
    g.crease([(11, 17), (20, 16)], -1)
    for x, y in ((28 - f * 2, 23 + f * 2), (20, 23 + (f + 1) % 3 * 1.6)):
        g.part(g.ell(x, y, 1.9, 2.4), drip, "round", bias=.5)
    return g.image()


def coin(f):
    """A doubloon turning as it goes."""
    g = cell()
    w = (13, 9, 5)[f]
    streaks(g, f, ("#ffe898", "#bc8420"), 2, 5, 7, 2)
    g.part(g.ell(17, 16, w, 13), GOLD, "round", bias=-.1)
    g.part(g.ell(17, 16, w * .72, 10), GOLD, "flat", bias=.5)
    if f < 2:
        skull(g, 16.4, 16, .62 if f == 0 else .46, GOLD, None, None)
    g.stroke([(17 - w * .5, 7), (17 - w * .72, 12)], "#ffffff", smooth=False)
    return g.image()


def confetti(f, mat, other):
    """A twist of paper."""
    g = cell()
    for k, (x, y, a, q) in enumerate(((20, 14, 24, 9), (9, 9, 70, 5), (10, 23, -30, 5.6), (24, 25, 60, 4))):
        P = along(x, y, a + f * 40)
        g.part(g.poly([P(-q, -q * .5), P(0, -q * .8), P(q, -q * .4), P(q, q * .5), P(0, q * .2), P(-q, q * .6)], smooth=k == 0), mat if k != 2 else other, "bevel", bevel=1.6, bias=.4)
    return g.image()


def beachball(f):
    g = cell()
    for k, m in enumerate((RED, WHITE, YELLOW, WHITE, BLUE, WHITE)):
        a, b = k * 60, k * 60 + 60
        g.part(g.poly([(16, 16)] + [along(16, 16, a + (b - a) * u / 5)(14.4, 0) for u in range(6)]), m, "flat", bias=.4, line=False, shadow=False)
    ball = g.ring(16, 16, 14.2, 1.4)
    g.part(ball, WHITE, "flat", bias=-.6)
    g.part(g.ell(16, 16, 3), WHITE, "round", bias=.6)
    g.part(g.ell(11, 9, 3, 2, -30), WHITE, "flat", bias=2, line=False, shadow=False)
    return g.image()


def cocktail(f, mat):
    """A glass, umbrella and all."""
    g = cell()
    g.part(g.poly([(12, 5), (30, 6), (30, 26), (12, 27), (6, 16)]), mat, "bevel", bevel=2.4, bias=.2)
    g.part(g.poly([(24, 7), (30, 6), (30, 26), (24, 25)]), WHITE, "flat", bias=.4, line=False)
    g.part(g.limb([(6, 16), (1.6, 16)], 2.6, smooth=False), WHITE, "round", bias=.2)
    g.part(g.poly([(0, 11), (2.6, 11), (2.6, 21), (0, 21)]), WHITE, "bevel", bevel=.8, bias=.3)
    g.part(g.poly([(26, 2), (31.4, 8), (25, 11), (20, 6)]), PINK if mat is not PINK else YELLOW, "bevel", bevel=1.4, bias=.4)
    for x, y in ((14, 12), (18, 21), (15, 18)):
        g.part(g.ell(x + f, y, 1.4), mat, "round", bias=1.4, line=False, shadow=False)
    g.stroke([(13, 8.6), (20, 8.4)], "#ffffff", smooth=False)
    return g.image()


def coconut(f):
    g = cell()
    g.part(g.ell(16, 16, 14), WOOD, "round", bias=0)
    for k in range(9):
        P = along(16, 16, k * 40 + 8)
        g.crease([P(5, 0), P(9, 2), P(13, 1)], -1 if k % 2 else 1)
    for a in (0, 120, 240):
        g.part(g.ell(*along(18, 15, a + f * 30)(4, 0), 1.9), DARK, "flat", bias=-.6, line=False)
    g.dots([(9, 8), (10, 7), (11, 7)], "#f0cc90")
    return g.image()


def lump(f, mat, spots=None):
    """A cube of something, tumbling."""
    g = cell()
    S._cube(g, 16, 16, 14.6, mat, f * 12)
    g.stroke([(9, 9), (14, 6.4)], "#ffffff", smooth=False)
    return g.image()


def bubble(f, mat=FOAM):
    g = cell()
    r = (13, 14, 13.4)[f]
    g.part(g.ell(16, 16, r), mat, "round", bias=-.4)
    g.part(g.ell(17, 17, r * .74), mat, "flat", bias=-1.2, line=False, shadow=False)
    g.part(g.ell(11, 10, 4, 2.6, -40), WHITE, "flat", bias=1.4, line=False, shadow=False)
    g.stroke([(22, 25), (25, 21)], "#e4ffff", smooth=False)
    g.part(g.ell(27, 5 + f, 2.4), mat, "round", bias=.6)
    return g.image()


def trident(f, mat=GOLD, tip=None, storm=None):
    """Three points and the shaft behind them."""
    g = cell()
    if storm:
        for s in (-1, 1):
            g.bolt(2, 16 + s * 8, 29, 16 + s * (10 + f), 3 + f, storm[0], storm[1], storm[2], 2.4, .3, 4)
    g.part(g.limb([(0, 16), (20, 16)], 3, smooth=False), mat, "round", bias=.1)
    g.part(g.limb([(22, 6), (16, 8), (15, 16), (16, 24), (22, 26)], 3.2), mat, "round", bias=.3)
    for y, x in ((6, 29), (16, 31.8), (26, 29)):
        g.part(g.poly([(x - 10, y - 1.6), (x - 6, y - 3.6), (x, y), (x - 6, y + 3.6), (x - 10, y + 1.6)]), tip or mat, "bevel", bevel=1.4, bias=.6)
    glint(g, (24, 27, 24)[f], (6, 16, 26)[f], 2)
    return g.image()


def lightning(f, mat, ln=30):
    """A bolt with elbows."""
    g = cell()
    k = (0, 2, -2)[f]
    g.part(g.poly([(1, 13 + k), (12, 7), (11, 13), (21, 9), (20, 13.4), (31.8, 15), (19, 23 - k), (19.6, 18), (9, 24), (10.4, 18), (1, 18 + k)]), mat, "flat", bias=.5)
    g.part(g.poly([(5, 15 + k * .6), (13, 11), (13, 15), (22, 12.4), (22, 15), (29, 15.6), (20, 19), (20, 16.4), (11, 20), (11.4, 16.4)]), mat, "flat", bias=1.9, line=False, shadow=False)
    return g.image()


def tentacle(f, mat, sucker):
    g = cell()
    w = (0, 2.4, -2.4)[f]
    g.part(g.limb([(1, 16 - w), (9, 10 + w), (18, 20 - w), (25, 13 + w * .4), (31, 17)], [10, 9.4, 8, 5.6, 1.6]), mat, "round", bias=.1)
    for x, y in ((5, 15 - w * .4), (11, 14.6 + w * .4), (17, 21 - w), (23, 17)):
        g.part(g.ell(x, y, 1.9), sucker, "round", bias=.5, shadow=False)
    return g.image()


def web(f):
    """A knot of web, opening."""
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45 + 10)
        g.part(g.limb([P(0, 0), P(14 + (k + f) % 2, 0)], 1.5, smooth=False), WHITE, "flat", bias=.2, line=True, shadow=False)
    for r in (5, 9.4, 13):
        pts = [along(16, 16, k * 45 + 10)(r, 0) for k in range(9)]
        g.stroke(pts, "#e0eaf6", smooth=False)
    g.part(g.ell(16, 16, 3.4), TOXIC, "round", bias=.5)
    return g.image()


def page(f, mat, sign):
    """A seal burnt on the air (it doesn't spin; its rim does)."""
    g = cell()
    g.part(g.ring(16, 16, 13.4, 2.8), mat, "round", bias=.1)
    for k in range(8):
        P = along(16, 16, k * 45 + f * 15)
        g.part(g.poly([P(11.4, -1.6), P(15.8, 0), P(11.4, 1.6)]), mat, "bevel", bevel=.9, bias=.8)
    g.part(g.ell(16, 16, 10), DARK, "flat", bias=-1, line=False)
    sign(g, 16, 16, f)
    return g.image()


def eyesign(mat):
    def draw(g, x, y, f):
        g.part(g.poly([(x - 8, y), (x, y - 5.4), (x + 8, y), (x, y + 5.4)], smooth=True), mat, "round", bias=.5)
        g.part(g.ell(x + (f - 1) * 1.4, y, 2.6, 3.4), DARK, "flat", bias=-1, shadow=False)
        g.px(x + (f - 1) * 1.4 - 1, y - 1.4, "#ffffff")
    return draw


def masks(f, mat, trim, glow):
    """The god's mask itself, flung."""
    g = cell()
    tail(g, f, glow, 13, 16, 13, 14, 4, -.2)
    g.part(g.poly([(9, 4), (22, 2.6), (30, 9), (31, 16), (30, 23), (22, 29.4), (9, 28), (12, 16)]), mat, "bevel", bevel=2.6, bias=.3)
    for y in (10.4, 21.6):
        g.part(g.poly([(19, y - 3), (26, y - 1), (26, y + 1.6), (19, y + 3)]), DARK, "flat", bias=-1)
        g.dots([(22, y - .6), (23, y - .6), (23, y + .4)], tuple(glow[4]))
    g.part(g.poly([(12, 14), (18, 13), (18, 19), (12, 18)]), trim, "bevel", bevel=1.1, bias=.4)
    for y in (6, 26):
        g.part(g.ell(17, y, 2), trim, "round", bias=.4)
    return g.image()


def bat(f, mat, eye="#ff4040"):
    g = cell()
    u = (10, 2, -6)[f]
    for s in (-1, 1):
        g.part(g.poly([(18, 16), (14, 16 + s * (6 + u * .2)), (5, 16 + s * (13.6 + u * .1)), (6.6, 16 + s * 8), (1.4, 16 + s * (7 - u * .1)), (8, 16 + s * 3)]), mat, "bevel", bevel=1.8, bias=.1 - .4 * (s > 0))
    g.part(g.ell(19, 16, 8, 5), mat, "round", bias=.5)
    for s in (-1, 1):
        g.part(g.poly([(22, 16 + s * 3), (21, 16 + s * 8), (26, 16 + s * 4)]), mat, "bevel", bevel=1, bias=.6)
        g.dots([(24, 16 + s * 2 - .5), (25, 16 + s * 2 - .5)], eye)
    return g.image()


def coffin(f):
    g = cell()
    streaks(g, f, ("#5a6274", "#8c96aa"), 3, 5, 7, 2)
    g.part(g.poly([(4, 9), (22, 5), (31, 11), (31, 21), (22, 27), (4, 23)]), WOOD, "bevel", bevel=2.8, bias=.1)
    g.part(g.poly([(7, 11), (21, 8), (28, 12.4), (28, 19.6), (21, 24), (7, 21)]), WOOD, "flat", bias=-.4)
    g.part(g.poly([(10, 14.8), (26, 14.8), (26, 17.2), (10, 17.2)]), GOLD, "bevel", bevel=.8, bias=.4)
    g.part(g.poly([(19, 11), (21.6, 11), (21.6, 21), (19, 21)]), GOLD, "bevel", bevel=.8, bias=.4)
    return g.image()


def cross(f, mat, glow=None):
    """A cross, its long arm first."""
    g = cell()
    if glow:
        tail(g, f, glow, 20, 16, 19, 17, 5, .2)
    g.part(g.poly([(3, 13.4), (19, 13.4), (18, 5), (25, 5), (24, 13.4), (31.4, 12.4), (31.4, 19.6), (24, 18.6), (25, 27), (18, 27), (19, 18.6), (3, 18.6)]), mat, "bevel", bevel=2.2, bias=.5)
    g.part(g.ell(21.4, 16, 2.6), glow or RUBY, "round", bias=.9)
    g.stroke([(5, 14.6), (17, 14.6)], "#ffffff", smooth=False)
    return g.image()


def exx(f, mat, glow):
    """Two cuts crossed."""
    g = cell()
    for a in (45, 135):
        P = along(16, 16, a)
        g.part(g.poly([P(-15.4, 0), P(-7, -3.6), P(7, -3.6), P(15.4, 0), P(7, 3.6), P(-7, 3.6)]), mat, "bevel", bevel=2.4, bias=.3)
        g.stroke([P(-10, 0), P(10, 0)], "#ffffff", smooth=False)
    g.part(g.ell(16, 16, 4.4 + (f == 1)), glow, "round", bias=.8)
    return g.image()


def rose(f, mat=CRIMSON):
    g = cell()
    g.part(g.limb([(0, 18), (9, 16.4), (15, 16)], 2.4), LEAF, "round", bias=0)
    g.part(g.poly([(6, 16), (8, 9), (14, 12)]), LEAF, "bevel", bevel=1.2, bias=.4)
    for k in range(6):
        P = along(21, 16, k * 60 + f * 8)
        g.part(g.ell(*P(5.4, 0), 5), mat, "round", bias=(-.4, .1)[k % 2])
    g.part(g.ell(21, 16, 5), mat, "round", bias=.7)
    g.crease([(18, 15), (21, 13), (24, 16), (21, 19), (19, 17)], -2)
    return g.image()


def lantern(f, fire=FIRE):
    g = cell()
    fireball_ = tail
    fireball_(g, f, fire, 12, 16, 12, 12, 3, -.2)
    g.part(g.poly([(10, 8), (26, 8), (30, 12), (30, 20), (26, 24), (10, 24)]), BRONZE, "bevel", bevel=2, bias=.2)
    g.part(g.ell(20, 16, 7, 6), fire, "round", bias=.8)
    g.part(g.ell(21, 16, 3.4, 3), fire, "flat", bias=2, line=False, shadow=False)
    for y in (12, 20):
        g.part(g.limb([(11, y), (28, y)], 1.3, smooth=False), BRONZE, "flat", bias=0)
    return g.image()


def spade(f):
    g = cell()
    g.part(g.limb([(0, 16), (18, 16)], 3, smooth=False), WOOD, "round", bias=.2)
    g.part(g.poly([(15, 9), (25, 8.6), (31.6, 16), (25, 23.4), (15, 23)]), STEEL, "bevel", bevel=2.2, bias=.3)
    g.crease([(18, 16), (28, 16)], -1, smooth=False)
    glint(g, 24, 12, 1 + (f == 1))
    return g.image()


def feathered(f, mat, stone=JADE):
    """An arrow with a chipped head and parrot's plumes."""
    return arrow(f, stone, WOOD, mat, (tuple(stone[4]),), 7)


def sun(f, mat=GOLD, face=True):
    g = cell()
    for k in range(10):
        P = along(16, 16, k * 36 + f * 12)
        g.part(g.poly([P(8, -3), P(15.4, 0), P(8, 3)]), ORANGE if k % 2 else mat, "bevel", bevel=1.2, bias=.3)
    g.part(g.ell(16, 16, 9.4), mat, "round", bias=.2)
    if face:
        for y in (12.6, 19.4):
            g.part(g.ell(18.6, y, 2, 1.4), DARK, "flat", bias=-1, shadow=False)
        g.part(g.poly([(11, 13), (13, 13), (13, 19), (11, 19)]), CRIMSON, "flat", bias=0)
    return g.image()


def ankh(f, mat=GOLD, gem=TEAL):
    g = cell()
    g.part(g.ring(8.4, 16, 6.4, 3.6, ry=5.6), mat, "round", bias=.2)
    g.part(g.poly([(13, 14), (31, 12.6), (31, 19.4), (13, 18)]), mat, "bevel", bevel=1.6, bias=.3)
    g.part(g.poly([(14, 5), (19.4, 6), (18.6, 26), (13.4, 27)]), mat, "bevel", bevel=1.6, bias=.4)
    g.part(g.ell(16.4, 16, 2.4), gem, "round", bias=.7)
    glint(g, (18, 24, 29)[f], 14.6, 1)
    return g.image()


def scarab(f, mat=TEAL):
    return T.scarab_shot(f)


def orbit(f, mat, back):
    """A core with things circling it."""
    g = cell()
    g.part(g.ell(16, 16, 8), mat, "round", bias=.1)
    g.part(g.ell(14.6, 14, 3.4), mat, "round", bias=1.4, line=False, shadow=False)
    for k in range(3):
        P = along(16, 16, k * 120 + f * 40)
        g.part(g.limb([along(16, 16, k * 120 + f * 40 - 60)(12.6, 0), along(16, 16, k * 120 + f * 40 - 28)(13, 0), P(12.6, 0)], [.8, 2, 3.4]), back, "round", bias=0)
        g.part(g.ell(*P(12.6, 0), 3.2), back, "round", bias=.7)
    return g.image()


# ------------------------------------------------------------------------------------------------
# what each dungeon's shots are: stock shot -> (its new name, its painter[, its spin])


# the forms that leave copies of themselves behind, and those too heavy to flicker
GHOSTS = {slash: 2, dagger: 1, lance: 1, trident: 1, arrow: 1, lightning: 1, boomerang: 1, glaive: 1}
HEAVY = (boulder, page, spinner, cloud, orbit, ring, shield)


def _(fn, *a, **kw):
    def draw(f):
        return fn(f, *a, **kw)
    draw.form, draw.args = fn.__name__, a
    draw.ghosts = GHOSTS.get(fn, 0)
    draw.time = .12 if fn in HEAVY else .08
    return draw


def soul_bolt(f):
    """What every raised boss throws: the soul the Relic put in it, howling."""
    g = cell()
    tail(g, f, SOUL, 14, 16, 16, 15, 4, -.5)
    tail(g, f + 1, SOUL, 16, 16, 10, 10, 3, .5)
    skull(g, 20, 14.4, 1.14, PALL, "#5cffc0", (0, 2, 1)[f])
    return g.image()


SPIN, SLOW, WHEEL = 110, 220, 160

PIRATE = {
    "Blade": ("Boarding Cutlass", T.sabre_slash), "Black Ball": ("Grapeshot", _(S.cannonball)), "Gold Shot": ("Cursed Doubloon", coin),
    "Cannonball": ("Drowned Broadside", _(boulder, IRON, ("#ff9c34", "#fff094")), SLOW),
}
SPIDER = {
    "Green Magic": ("Widow's Venom", _(drop, TOXIC, 8.4)), "Green Blob": ("Egg Sac", _(orb, TOXIC, WHITE, 10.4, 19, None, 11, 3)), "Web Thread": ("Strangling Web", web, SLOW),
    "Blue Magic": ("Chilled Venom", _(drop, AZURE, 8.4)), "Purple Magic": ("Nightshade Venom", _(drop, AMETHYST, 8.4)),
}
JUNGLE = {
    "Mask Powerwave": ("Jade Sunwave", _(wave, JADE, 3, [CRIMSON, GOLD, JADE])), "Mask Powershot": ("Mixcoatl's Star-Arrow", _(feathered, RED)), "Fireball 2": ("Fire-Drill Ember", _(fireball, FIRE, CRIMSON, 9)),
    "Mask Blast": ("Flung Mask", _(masks, JADE, GOLD, FIRE)), "Basilisk Acid": ("Basilisk Acid Gob", _(drop, TOXIC, 8.4, ((18, 19), (23, 17)))), "Basilisk Beam": ("Basilisk's Stare", _(beam, TOXIC)),
    "Ghost Shot": ("Ancestor's Shade", _(ghostly, S.SPECTRE)), "Hunter Spear": ("Obsidian Spear", _(lance, INKY, WOOD, 6)), "Shaman Star": ("Shaman's Sun", sun, SLOW),
    "Snake Shot": ("Emerald Fang", _(fang, BONE, TOXIC)), "Snake Shot Yellow": ("Amber Fang", _(fang, YELLOW, ORANGE)), "Totem Blast": ("Totem Breath", _(fireball, JADE, GOLD, 8.6)),
    "Totem Fire Wall": ("Totem Fire", _(fireball, FIRE, RED, 9.6)),
}
SNAKE = {
    "Blade": ("Gorgon's Talon", _(dagger, BRONZE, GOLD, LEATHER, None, 5)), "White Bullet": ("Petrifying Glare", _(page, STONE, eyesign(TOXIC))), "Aqua Missile": ("River Viper", _(tentacle, TEAL, YELLOW)),
    "Blue Magic": ("Blue Krait Venom", _(drop, AZURE, 8)), "Green Bolt": ("Spat Venom", _(bolt, TOXIC)), "Green Magic": ("Pit Venom", _(drop, TOXIC, 8)), "Purple Magic": ("Asp Venom", _(drop, AMETHYST, 8)),
    "Red Fire": ("Fire Asp Spit", _(fireball, FIRE, CRIMSON)), "Snake Ball Spinner": ("Knotted Vipers", _(spiral, LEAF, YELLOW), WHEEL), "Snake Spinner": ("Coiling Viper", _(spiral, TOXIC, BRONZE), WHEEL),
    "Snake Spit": ("Viper Fang", fang), "Snakepit Dart": ("Fang Dart", _(arrow, BONE, WOOD, LEAF, ("#a8ec3c",), 6)),
}
UNDEAD = {
    "White Bullet": ("Mourning Spirit", _(ghostly, GHOST)), "Brown Magic": ("Grave Dirt", _(boulder, WOOD), SLOW), "Yellow Star": ("Corpse-Candle", _(star, YELLOW, ORANGE, 5, 14.6, .46, FIRE), WHEEL),
    "Black Magic": ("Shade Bolt", _(orb, INKY, SHROUD, 9)), "Blade": ("Rusted Sword", _(dagger, BRONZE, IRON, LEATHER)), "Blue Arrow": ("Barrow Arrow", _(arrow, AZURE, BONE, SHROUD, ("#7cc8ff",))),
    "Blue Bolt": ("Cold Hand", _(bolt, AZURE)), "Blue Magic": ("Will-o'-Wisp", _(orb, AZURE, None, 8.6)), "Blue Star": ("Frost Candle", _(star, AZURE, NAVY, 5, 14.6, .46), WHEEL),
    "Fire Bolt": ("Pyre Bolt", _(bolt, FIRE)), "Green Bolt": ("Lich Bolt", _(bolt, S.SPECTRE)), "Green Magic": ("Lich-Light", _(orb, S.SPECTRE, None, 8.6)), "Green Star": ("Lich's Star", _(star, S.SPECTRE, TEAL, 5, 14.6, .46), WHEEL),
    "Grey Star": ("Bone Star", _(star, BONE, STONE, 5, 14.6, .4), WHEEL), "Pink Bolt": ("Heart's Blood Bolt", _(bolt, MAGENTA)), "Red Fire": ("Funeral Pyre", _(fireball, FIRE, CRIMSON)), "White Bolt": ("Thrown Bone", bone, WHEEL),
    "Purple Magic": ("Mourner's Light", _(orb, AMETHYST, None, 8.6)), "Purple Bolt": ("Mourner's Bolt", _(bolt, AMETHYST)), "Spirit Bolt": ("Lost Spirit", _(ghostly, S.SPECTRE)),
    "Green Missile": ("Lich Missile", _(shard, S.SPECTRE, TEAL)), "Fireball": ("Pyre Skull", _(skullshot, BONE, "#ff9c34", FIRE)), "Orange Magic": ("Corpse-Light", _(orb, ORANGE, None, 8.6)), "Red Bolt": ("Blood Bolt", _(bolt, RUBY)),
}
SPRITE = {
    "Red Fire": ("Prismfire", _(fireball, MAGENTA, AZURE, 9)), "Darkness Bolt": ("Unlight", _(shard, INKY, AMETHYST)), "Green Bolt": ("Earth Mote", _(shard, LEAF, TEAL, 5.6)), "Green Magic": ("Nature Mote", _(orb, LEAF, YELLOW, 8.6)),
    "Grey Boomerang": ("Prism Boomerang", _(boomerang, WHITE, PINK, AZURE), SPIN), "Ice Spinner": ("Snow Mote", _(star, FROST, AZURE, 6, 14.8, .4), WHEEL), "Purple Magic": ("Dream Mote", _(orb, AMETHYST, PINK, 8.6)),
    "White Flame": ("White Sprite-Fire", _(fireball, WHITE, SKY, 9)),
    "FS Stick Proj": ("Lashing Root", _(tentacle, WOOD, LEAF)),
}
ABYSS = {
    "White Bullet": ("Damned Soul", _(skullshot, BONE, "#ff5c14", FIRE)), "Silver Shield": ("Hell-Gate Shield", _(shield, EMBER, BRONZE, lambda g, x, y, f: skull(g, x, y, .8, BONE, "#ff5c14", None))), "Blade": ("Brimstone Blade", _(dagger, EMBER, BRONZE, DARK, ("#ffbc34",), 3)),
    "Fire Bolt": ("Hellfire Bolt", _(bolt, FIRE)), "Idol Blast": ("Idol's Wrath", _(page, FIRE, eyesign(FIRE))), "Idol Wave": ("Idol's Roar", _(wave, FIRE, 3, [CRIMSON, RED, FIRE])), "Red Fire": ("Abyssal Fire", _(fireball, FIRE, CRIMSON, 9)),
    "Red Star": ("Pentacle", _(star, FIRE, CRIMSON, 5, 15, .4), WHEEL), "White Demon Shot": ("White-Hot Horn", _(shard, FIRE, EMBER, 5.4)), "White Flame": ("Whitefire", _(fireball, YELLOW, FIRE, 9)),
    "Green Magic": ("Brimstone Bile", _(drop, TOXIC, 8.4)), "Purple Magic": ("Sinner's Light", _(orb, AMETHYST, CRIMSON, 8.6)), "Blue Magic": ("Cold Sin", _(orb, AZURE, NAVY, 8.6)), "Fireball": ("Lava Bomb", _(boulder, EMBER, ("#ff8c1c", "#fff08c")), SLOW),
    "Red Bolt": ("Demon's Bolt", _(bolt, RUBY)), "Green Bolt": ("Bile Bolt", _(bolt, TOXIC)), "White Bolt": ("Bleached Bolt", _(bolt, YELLOW)), "Purple Bolt": ("Sin Bolt", _(bolt, AMETHYST)),
}
MANOR = {
    "Dagger": ("Count's Rapier", _(dagger, STEEL, GOLD, CRIMSON, ("#ffc4cc",))), "Ruthven Shot": ("Bloodbat", _(bat, BLOOD, "#ffffff")), "Cross Bullet": ("Unholy Cross", _(cross, IRON, BLOOD)),
    "ArmorGuard Attack": ("Halberd Sweep", _(slash, STEEL, "#ffffff", CRIMSON)), "Bone Swipe": ("Bone Swipe Arc", _(claw, BONE)), "Coffin Bullet": ("Flying Coffin", coffin), "HellHoundAttack": ("Hound's Fire", _(fireball, FIRE, CRIMSON)),
    "Rockbomb Spike": ("Gargoyle Shard", _(shard, STONE, GREY)), "Vampire Magic": ("Blood Drop", _(drop, BLOOD, 7.6, None, True)), "Vampire Magic Ball": ("Orb of Blood", _(orb, BLOOD, CRIMSON, 10)),
}
BEACH = {
    "Party Confetti Pink": ("Pink Confetti", _(confetti, PINK, YELLOW), WHEEL), "Party Confetti Blue": ("Blue Confetti", _(confetti, SKY, WHITE), WHEEL), "Party Confetti Green": ("Green Confetti", _(confetti, LEAF, PINK), WHEEL),
    "Party Confetti Yellow": ("Yellow Confetti", _(confetti, YELLOW, SKY), WHEEL), "Beach Ball Bullet": ("Beach Ball", beachball, WHEEL), "Party Note": ("Conga Note", T.piano_note), "Fire Missile": ("Firework", T.rocket),
    "Party Cocktail Blue": ("Blue Lagoon", _(cocktail, SKY)), "Party Cocktail Green": ("Green Mojito", _(cocktail, LEAF)), "Party Cocktail Orange": ("Sunset Punch", _(cocktail, ORANGE)), "Party Cocktail Pink": ("Pink Colada", _(cocktail, PINK)),
    "Party Coconut": ("Coconut", coconut, WHEEL), "Party Crab Claw Shot": ("Crab Pincer", S.pincer), "Party Ice Cube": ("Ice Cube", _(lump, FROST), SLOW), "Party Shark Tooth": ("Shark Tooth", _(shard, BONE, WHITE, 8, 4, False)),
    "Party Sun Lotion": ("Squirt of Lotion", _(drop, WHITE, 7.4)), "Party Surf Wave": ("Surf's Up", _(wave, FOAM, 3, [AZURE, SKY, FOAM])),
}
LOCKER = {
    "Ghost Boss Slash": ("Kraken's Cutlass", _(slash, S.SPECTRE, "#ffffff", TEAL)), "Ghost Boss Spinner": ("Dutchman's Wheel", S.ships_wheel, WHEEL), "Fish Shot": ("Dead Fish Scale", _(bolt, TEAL, FOAM)), "Ghost Sr Slash": ("First Mate's Cut", _(slash, SKY, "#ffffff", NAVY)),
    "Ghost Swipe": ("Drowned Grasp", _(claw, S.SPECTRE)), "Ghostly Arrow": ("Harpoon", _(lance, STEEL, WOOD, 5.4)), "Lanturn Blast": ("Lantern Blast", lantern), "Rat Tail": ("Rat's Tail", _(tentacle, FLESH, PINK)),
    "Roger Blast": ("Jolly Roger", _(skullshot, BONE, "#5ce0b4", INKY)), "Skull Bolt": ("Drowned Skull", _(skullshot, BONE, "#5ce0b4", S.SPECTRE)), "Spirit Bolt": ("Lost Sailor", _(ghostly, S.SPECTRE)), "Zombie Shot": ("Bilge Glob", _(drop, MOSS, 8)),
}
TRENCH = {
    "Thunder Swirl": ("Stormspout", _(spiral, YELLOW, TEAL), WHEEL), "Trident": ("Coral Trident", _(trident, CORAL, WHITE)), "Super Trident": ("Thessal's Trident", _(trident, GOLD, YELLOW, ("#ffffff", "#fff094", "#d8a01c"))), "Yellow Wall": ("Storm Surge", _(wave, YELLOW, 3, [TEAL, YELLOW, YELLOW])),
    "Bubble": ("Trapped Breath", bubble), "Coral Shot": ("Coral Shard", _(shard, CORAL, PINK, 6)), "Coral Spike": ("Coral Spine", _(lance, CORAL, FLESH, 5)), "Deep Sea Blast": ("Angler's Light", _(orb, FOAM, NAVY, 9.6)),
    "FishWarrior Spear": ("Swordfish Lance", _(lance, STEEL, TEAL, 5.4)), "Fishman Boomerang": ("Shell Boomerang", _(boomerang, CORAL, WHITE), SPIN), "Fishman Spear": ("Reef Spear", _(lance, BONE, WOOD, 5.4)), "Ink Blot": ("Ink Cloud", _(cloud, INKY), SLOW),
    "Oryx Insect Sting": ("Urchin Spine", _(lance, AMETHYST, PLUM, 4.6)), "Oryx Insect Sting Status": ("Poisoned Urchin Spine", _(lance, TOXIC, MOSS, 4.6)), "Purple Spit": ("Anemone Spit", _(drop, AMETHYST, 8)), "Sea Horse Spinner": ("Seahorse Coil", _(spiral, ORANGE, YELLOW), WHEEL),
    "Squid Shot": ("Squid's Beak", _(tentacle, CORAL, WHITE)), "Squid Sucker": ("Torn Sucker", _(orbit, FLESH, CORAL), WHEEL), "Yellow Wave": ("Golden Swell", _(wave, YELLOW, 3, [TEAL, GOLD, YELLOW])),
}
TOMB = {
    "Darkness Bolt": ("Eclipse Bolt", _(shard, INKY, GOLD)), "Fire Boomerang": ("Ra's Boomerang", _(boomerang, FIRE, GOLD), SPIN), "Silver Shield": ("Shield of Bes", _(shield, SAND, GOLD, lambda g, x, y, f: eyesign(TEAL)(g, x, y, f))), "Dark Gray Spinner": ("Millstone", _(spinner, STONE, GOLD, 8), WHEEL),
    "Grey Boomerang": ("Moon Boomerang", _(boomerang, WHITE, GOLD, SKY), SPIN), "Blue Boomerang": ("Night Boomerang", _(boomerang, BLUE, GOLD, SKY), SPIN), "Green Boomerang": ("Geb's Boomerang", _(boomerang, LEAF, GOLD, YELLOW), SPIN), "Purple Boomerang": ("Dusk Boomerang", _(boomerang, VIOLET, GOLD, PINK), SPIN),
    "Black Arrow": ("Jet Arrow", _(arrow, INKY, GOLD, NAVY, ("#cc94ff",))), "Spring Green Arrow": ("Reed Arrow", _(arrow, JADE, WOOD, LEAF, ("#b8ffd0",), 7.4)), "Ice Magic": ("Starlight of Nut", _(star, SKY, NAVY, 4, 15, .34), WHEEL), "Fire Magic": ("Desert Fire", _(fireball, FIRE, ORANGE, 8.4)),
    "Fireball": ("Burning Scarab", _(fireball, GOLD, FIRE, 9.4)), "Beam": ("Beam of the Eye", _(beam, YELLOW)), "Black Missile": ("Obelisk Shard", _(shard, INKY, STONE)), "Blade": ("Khopesh", _(dagger, BRONZE, GOLD, LEATHER, None, 6)), "Blue Missile": ("Lapis Shard", _(shard, BLUE, GOLD)),
    "Brown Claw": ("Jackal's Claw", _(claw, BRONZE)), "Violet Claw": ("Veteran's Claw", _(claw, VIOLET)), "Green Magic": ("Canopic Bile", _(drop, TOXIC, 8.4)), "Green Spinner": ("Emerald Ankh", _(ankh, JADE, GOLD), WHEEL), "Green Star": ("Emerald Star", _(star, JADE, GOLD, 5, 14.8, .42), WHEEL),
    "Hellfire": ("Sun's Wrath", _(sun, FIRE), WHEEL), "Ice Spinner": ("Sapphire Ankh", _(ankh, SKY, GOLD), WHEEL), "Indigo Arrow": ("Lapis Arrow", _(arrow, BLUE, GOLD, VIOLET, ("#84bcff",))), "Stick": ("Priest's Crook", _(bone, BRONZE), WHEEL),
    "Thunderbolt": ("Wrath of Set", _(lightning, YELLOW)), "Violet Missile": ("Amethyst Shard", _(shard, VIOLET, GOLD)),
}
_LIMOZ = ramp("#081408", "#1c4418", "#3c7c28", "#6cbc3c", "#b4ec6c", "#f4ffc8")
DRAGON = {
    "LOD Black Bullet": ("Obsidian Splinter", _(shard, AMETHYST, INKY, 5.4)), "LOD Black Ray": ("Feargus's Ray", _(lance, AMETHYST, INKY, 6.4, True, ("#cc94ff",))), "LOD Black Shot": ("Shadowflame", _(fireball, AMETHYST, INKY, 9)), "LOD Black Spin": ("Obsidian Blade", _(glaive, AMETHYST, INKY), SPIN),
    "LOD Blue Blast": ("Nikao's Breath", _(wave, FROST, 3, [BLUE, AZURE, FROST])), "LOD Blue Bullet": ("Ice Fang", _(shard, FROST, BLUE, 6)), "LOD Blue Fireball": ("Coldfire", _(fireball, AZURE, BLUE, 9)), "LOD Blue Storm": ("Tide Coil", _(spiral, AZURE, FOAM), WHEEL),
    "LOD Green Arrow": ("Limoz's Quill", _(feather, _LIMOZ, WOOD, LEAF)), "LOD Green Ball": ("Verdant Seed", _(orb, _LIMOZ, LEAF, 10)), "LOD Green Bullet": ("Thorn Shard", _(shard, _LIMOZ, WOOD, 6)), "LOD Green Spin Ball": ("Thorn Burr", _(spinner, _LIMOZ, WOOD, 7), WHEEL), "LOD Green Spine": ("Dragon Thorn", _(lance, _LIMOZ, WOOD, 5.4)),
    "LOD Red Big Fireball": ("Pyyr's Great Fire", _(fireball, FIRE, CRIMSON, 10.6, 20, None, 5)), "LOD Red Firewave": ("Pyyr's Breath", _(wave, FIRE, 3, [CRIMSON, RED, FIRE])), "LOD Red Orb": ("Molten Heart", _(orb, RUBY, FIRE, 10)), "LOD Red Small Fireball": ("Cinder", _(fireball, FIRE, RED, 8)), "LOD Red Spinning Fireball": ("Wheel of Embers", _(spiral, FIRE, RUBY), WHEEL),
    "LOD White Ball": ("Ivory Orb", _(orb, WHITE, SLATE, 10)), "LOD White Blast": ("Ivory Breath", _(wave, WHITE, 3, [SLATE, BONE, WHITE])), "LOD White Shot": ("Ivory Fang", _(fang, BONE, SKY)), "Beam": ("Soulfire Beam", _(beam, FROST)),
    "Black Missile": ("Scale of Feargus", _(shard, INKY, AMETHYST, 6)), "Red Fire": ("Dragonfire", _(fireball, FIRE, CRIMSON, 9.4)), "Silver Shield": ("Dragonscale", _(shield, SLATE, STEEL)), "Water Storm": ("Nikao's Whirlpool", S.maelstrom, WHEEL), "White Demon Shot": ("Ivory Horn", _(shard, BONE, SLATE, 5.4)),
    "Green Missile": ("Limoz's Scale", _(shard, _LIMOZ, LEAF, 6)), "Orange Magic": ("Dragon Spark", _(orb, ORANGE, None, 8.6)),
}
for _k in ("Black Bullet", "Black Ray", "Black Shot", "Black Spin", "Blue Blast", "Blue Bullet", "Blue Fireball", "Green Arrow", "Green Ball", "Green Bullet", "Green Spin Ball", "Green Spine", "Red Big Fireball", "Red Firewave", "Red Orb", "Red Small Fireball", "Red Spinning Fireball"):
    DRAGON["Dragon Attack " + _k] = DRAGON["LOD " + _k]
SHATTERS = {
    "White Bullet": ("Broken Oath", _(shard, STONE, IRON, 7)), "Large White Bullet": ("Bridge's Keystone", _(boulder, STONE, ("#7ecbf4", "#ffffff")), SLOW), "Small White Bullet": ("Bridge Stone", _(boulder, STONE), SLOW), "Small White Shuriken": ("Sentinel's Star", _(star, STEEL, IRON, 4, 15, .32), SPIN), "Large White Shuriken": ("Royal Star", _(star, STEEL, GOLD, 4, 15.4, .36), SPIN),
    "Archmage Shield": ("Twilight Ward", _(page, VIOLET, eyesign(GOLD))), "Large Blue Shuriken": ("Twilight Star", _(star, SKY, VIOLET, 4, 15.4, .34), SPIN), "Directed Explosion": ("Archmage's Blast", _(fireball, FIRE, VIOLET, 10.4)), "Armor Pierce Bullet": ("Piercing Decree", _(lance, RUBY, GOLD, 6)),
    "Paralyze Bullet": ("Binding Decree", _(page, YELLOW, lambda g, x, y, f: g.part(g.poly([(x - 7, y - 2), (x + 1, y - 7), (x, y - 2), (x + 7, y + 1), (x - 1, y + 7), (x, y + 2)]), YELLOW, "bevel", bevel=1.2, bias=.7))), "Confuse Shuriken": ("Maddening Star", _(star, MAGENTA, VIOLET, 5, 15, .4), SPIN), "Ball Of Hurt": ("Twilight's End", _(orbit, VIOLET, FIRE), WHEEL),
    "Fire Bullet": ("King's Ember", _(fireball, FIRE, CRIMSON, 9)), "Ice Bullet": ("King's Frost", _(shard, FROST, BLUE, 7)), "Blue Boomerang": ("Glacial Edge", _(boomerang, FROST, BLUE), SPIN), "Blue Missile": ("Icicle", _(shard, FROST, AZURE, 6)), "Darkness Bolt": ("Forgotten Name", _(shard, INKY, VIOLET)),
    "Fire Bolt": ("Inferno Bolt", _(bolt, FIRE)), "Fire Missile": ("Inferno Lance", _(shard, FIRE, CRIMSON, 6)), "Grey Missile": ("Rubble Shard", _(shard, STONE, GREY, 6)), "Icey Magic Attack": ("Blizzard Mote", _(orb, FROST, AZURE, 9)), "LavaBombBlast": ("Lava Burst", _(boulder, EMBER, ("#ff8c1c", "#fff08c")), SLOW),
    "Silver Shield": ("Kingsguard Shield", _(shield, STEEL, GOLD, lambda g, x, y, f: T._crown(g, x, y, .9))), "Stone Slash": ("Stonecutter", _(slash, STONE, "#ffffff", IRON)),
}
HALLS = {
    "Colossal Dark Boomerang": ("Eclipse Crescent", _(boomerang, INKY, GOLD, AMETHYST), SPIN), "Colossal Light Boomerang": ("Marble Crescent", _(boomerang, MARBLE, GOLD, YELLOW), SPIN), "Colossal Slash": ("Colossal Cut", _(slash, MARBLE, "#ffffff", GOLD)), "Colossal Bullet": ("Gilded Column", _(shard, MARBLE, GOLD, 7)),
    "Colossal Blast": ("Pediment Blast", _(wave, GOLD, 3, [MARBLE, GOLD, YELLOW])), "Colossal Spear": ("Titan's Spear", _(lance, MARBLE, GOLD, 6.4)), "Colossal Star": ("Gilded Star", _(star, GOLD, MARBLE, 4, 15.4, .36), SPIN), "Colossal Wheel": ("Marble Wheel", _(spinner, MARBLE, GOLD, 8), WHEEL), "Colossal Rock": ("Falling Marble", _(boulder, MARBLE, ("#f0a81c", "#fff4a8")), SLOW),
    "Colossal Ball": ("Titan's Orb", _(orb, MARBLE, GOLD, 10.4)), "Colossal Spinner": ("Inlaid Glaive", _(glaive, MARBLE, GOLD), SPIN), "Colossal Spike": ("Marble Spike", _(shard, MARBLE, MARBLE, 5.4, 4, False)),
    "Black Arrow": ("Lost Arrow", _(arrow, INKY, BONE, IRON, ("#6e54a0",))), "Crusade Commander Bolt": ("Commander's Brand", _(bolt, RUBY, GOLD)), "Crusade Explorer Torch": ("Hurled Torch", _(fireball, FIRE, WOOD, 8.4)), "Crusade Shipwright Bolt": ("Shipwright's Nail", _(lance, IRON, IRON, 4.6, False)), "Crusade Soldier Bolt": ("Crossbow Bolt", _(arrow, STEEL, WOOD, RED, ("#c8d4e2",))),
    "Defender Spear": ("Defender's Spear", _(lance, MARBLE, WOOD, 5.4)), "Evil Spirit Shot": ("Evil Spirit", _(ghostly, AMETHYST)), "Golem Anger Fireball": ("Golem's Anger", _(fireball, FIRE, RUBY, 9.4)), "Golem Anger Flame": ("Angry Flame", _(fireball, RUBY, FIRE, 8.4)), "Golem Fear Bolt": ("Golem's Fear", _(lightning, AMETHYST)), "Golem Fear Magic": ("Fearful Light", _(orb, AMETHYST, INKY, 9)),
    "Golem Sorrow Missile": ("Golem's Sorrow", _(drop, AZURE, 8.4)), "Golem Sorrow Spike": ("Frozen Tear", _(shard, FROST, AZURE, 6)), "Golem Tormented Wave": ("Torment", _(wave, MAGENTA, 3, [INKY, PLUM, MAGENTA])), "Grotto Bat Teeth": ("Grotto Bat", _(bat, PLUM)), "Grotto Blob Spin": ("Grotto Slime", _(cloud, TOXIC), SLOW), "Grotto Rat Teeth": ("Rat's Teeth", _(claw, BONE, "#ffffff", 2)), "Grotto Slime Wave": ("Slime Wave", _(wave, TOXIC, 3, [MOSS, LEAF, TOXIC])),
    "Oryx Admiral Dagger": ("Admiral's Dirk", _(dagger, STEEL, GOLD, NAVY)), "Oryx Admiral Spike": ("Boarding Pike", _(lance, STEEL, WOOD, 5)), "Oryx Armorbearer Wave": ("Armourer's Clang", _(wave, STEEL, 3, [IRON, STEEL, WHITE])), "Oryx Champion Slash": ("Champion's Cut", _(slash, RUBY, "#ffffff", CRIMSON)), "Oryx Swordsman Slash": ("Swordsman's Cut", _(slash, STEEL, "#ffffff", IRON)),
}
for _k, _m in (("Black", INKY), ("Blue", AZURE), ("Green", TOXIC), ("Orange", ORANGE), ("Pink", MAGENTA), ("Purple", AMETHYST), ("Red", RUBY), ("White", WHITE)):
    HALLS[_k + " Spiral"] = ("Lost %s Spiral" % _k, _(spiral, _m, GOLD), WHEEL)
for _k, _m in (("Blue", SKY), ("Green", S.SPECTRE), ("Red", RUBY)):
    HALLS["Spectral Slash " + _k] = ("Spectral %s Cut" % _k, _(slash, _m, "#ffffff", _m))
    HALLS["Spectral Spinner " + _k] = ("Spectral %s Glaive" % _k, _(glaive, _m, WHITE), SPIN)
CULT = {
    "Cultist Malus Shot": ("Malus's Sigil", _(page, RUBY, eyesign(RUBY))), "Cultist Argus Shot": ("Argus's Hex", _(page, AMETHYST, eyesign(AMETHYST))), "Cultist Gaius Shot": ("Gaius's Thunder", _(lightning, YELLOW)), "Cultist Basaran Shot": ("Basaran's Rime", _(shard, FROST, NAVY, 6.4)), "Cultist Dirge Shot": ("Dirge's Light", _(star, WHITE, GREY, 4, 15.4, .3), WHEEL),
    "Cultist Fire Shot": ("Cultfire", _(fireball, FIRE, RUBY, 9)), "Cultist Ice Shot": ("Cult Ice", _(shard, FROST, BLUE, 7)), "Cultist Lightning Shot": ("Cult Lightning", _(lightning, AMETHYST)), "Cultist Light Shot": ("False Dawn", _(bolt, WHITE, YELLOW)), "Cultist Unstable Shot": ("Unstable Rift", _(orbit, INKY, MAGENTA), WHEEL),
    "Cultist Dark Shot": ("Dark Prayer", _(orb, INKY, RUBY, 9.4)), "Cultist Sick Shot": ("Sick Prayer", _(drop, TOXIC, 8.4)), "Cultist Phaedra Shot": ("Phaedra's Kiss", _(bolt, MAGENTA)), "Cultist Valus Shot": ("Valus's Brand", _(bolt, ORANGE, GOLD)),
    "Balaam Blue Shot": ("Balaam's Blue Eye", _(orb, AZURE, NAVY, 9.4)), "Balaam Green Shot": ("Balaam's Green Eye", _(orb, TOXIC, MOSS, 9.4)), "Balaam Red Shot": ("Balaam's Red Eye", _(orb, RUBY, CRIMSON, 9.4)), "Molek Shockwave": ("Molek's Stamp", _(wave, FIRE, 3, [INKY, CRIMSON, FIRE])),
}
VOIDS = {
    "Void Bullet": ("Void Splinter", _(shard, VOID, HOT, 6)), "Void Blast": ("Void Rupture", _(orb, HOT, VOID, 9.6)), "Void Small Shuriken": ("Void Barb", _(star, VOID, HOT, 3, 15, .34), SPIN), "Void Shuriken": ("Void Caltrop", _(star, HOT, VOID, 4, 15.4, .36), SPIN), "Void Wheel": ("Void Wheelhead", _(spinner, VOID, HOT, 8), WHEEL),
    "Void Spin": ("Void Coil", _(spiral, VOID, HOT), WHEEL), "Void Shockwave": ("Void Tremor", _(wave, VOID, 3, [INKY, VOID, HOT])), "Void Wave": ("Void Swell", _(wave, HOT, 3, [VOID, VOID, HOT])), "Void Spear": ("Void Lance", _(lance, HOT, VOID, 6)), "Void Large Bullet": ("Void Maw", _(orbit, VOID, HOT), WHEEL),
    "Void Ring": ("Void Halo", _(ring, VOID, HOT)), "Void Vortex": ("Hungry Dark", _(cloud, VOID, lambda g, x, y, f: g.part(g.ell(x, y, 5 + (f == 1)), HOT, "round", bias=1)), WHEEL), "Void Laser": ("Void Beam", _(beam, HOT)), "Void Shot": ("Void Bolt", _(bolt, VOID, HOT)),
}
HALLS.update({k: VOIDS[k] for k in ("Void Blast", "Void Bullet", "Void Large Bullet", "Void Laser", "Void Ring", "Void Shot", "Void Spear", "Void Vortex")})
HALLS.update({k: CULT[k] for k in ("Cultist Argus Shot", "Cultist Basaran Shot", "Cultist Dirge Shot", "Cultist Gaius Shot", "Cultist Malus Shot", "Cultist Phaedra Shot", "Cultist Valus Shot")})
CEMETERY = {
    "Ghost Bride Attack 1": ("Wedding Rose", rose), "Ghost Big Blast": ("Bride's Wail", _(wave, GHOST, 3, [CRIMSON, GHOST, WHITE])), "Angry Ghost": ("Angry Mourner", _(ghostly, FROST)), "Fire Spinner": ("Swung Lantern", _(lantern), WHEEL), "Ghost Cross": ("Skuld's Grave-Cross", _(cross, STONE, LEAF)),
    "Ghost X": ("Skuld's Crossing", _(exx, S.SPECTRE, LEAF), WHEEL), "Giga Ghost X": ("Skuld's Sentence", _(exx, LEAF, CRIMSON), WHEEL), "Big Zombie Blast": ("Rotten Retch", _(drop, MOSS, 9, ((18, 19), (24, 17)))), "Big Zombie Wave": ("Rotten Moan", _(wave, MOSS, 3, [WOOD, MOSS, TOXIC])), "Blue Ghost Blast": ("Cold Mourner", _(ghostly, SKY)),
    "Blue Magic": ("Grave-Light", _(orb, AZURE, None, 8.6)), "Green Arrow": ("Gravedigger's Arrow", _(arrow, LEAF, WOOD, MOSS, ("#98d868",))), "Nature Wave": ("Creeping Ivy", _(wave, LEAF, 3, [MOSS, LEAF, TOXIC])), "Purple Bolt": ("Requiem Bolt", _(bolt, AMETHYST)), "Purple Magic": ("Requiem", _(orb, AMETHYST, None, 8.6)), "Purple Magic Blast": ("Requiem's End", _(orb, AMETHYST, PLUM, 10.4)),
    "Skeleton Attack": ("Knucklebone", bone, WHEEL), "Thousand Shot Arrow": ("Volley Arrow", _(arrow, STEEL, WOOD, WHITE)), "Troll 1 Attack 1": ("Troll's Club", _(spade)), "Troll 2 Attack 1": ("Troll's Tombstone", _(boulder, STONE), SLOW), "Troll 3 Attack 1": ("Troll's Boulder", _(boulder, MOSS, None, STONE), SLOW), "Wereblast": ("Were-Howl", _(wave, ORANGE, 3, [WOOD, BRONZE, ORANGE])), "Wereshot": ("Were-Claw", _(claw, BONE)),
    "White Ghost Shot": ("Pale Mourner", _(ghostly, GHOST)), "Yellow Grey Ball": ("Marsh-Light", _(orb, YELLOW, STONE, 9)), "Blue Zombie Wave": ("Drowned Moan", _(wave, SKY, 3, [NAVY, BLUE, SKY])), "Skull Wave": ("Procession of Skulls", _(skullshot, BONE, "#64c864", LEAF)), "Assassin Slash": ("Assassin's Cut", _(slash, STEEL, "#ffffff", INKY)), "Demon Fire Blast": ("Demon's Fire", _(fireball, FIRE, CRIMSON, 9.4)), "Ruby": ("Statue's Ruby", _(lump, RUBY), SLOW),
}
ICE = {
    "Orange Sonic Bat Wave": ("Esben's Howl", _(wave, FROST, 3, [BLUE, SKY, WHITE])), "Armor Pierce Bullet": ("Black Icicle", _(lance, AZURE, INKY, 6)), "Ice Burst": ("Shattered Ice", _(star, FROST, AZURE, 6, 15, .42), WHEEL), "Grey Boomerang": ("Frozen Sickle", _(boomerang, FROST, STEEL), SPIN), "Confuse Shuriken": ("Snow-Blind Star", _(star, MAGENTA, FROST, 6, 14.8, .4), SPIN),
    "Crystal Shard": ("Ice Crystal", _(shard, FROST, SKY, 6)), "Ghost Boss Slash": ("Frostbitten Cut", _(slash, FROST, "#ffffff", BLUE)), "Ice Sonic Bat Spinner": ("Screech of Ice", _(spiral, FROST, WHITE), WHEEL), "Paralyze Bullet": ("Frozen Stiff", _(page, YELLOW, lambda g, x, y, f: g.part(g.ell(x, y, 6), FROST, "round", bias=.6))), "Stinger": ("Ice Stinger", _(lance, FROST, TEAL, 4.6)),
    "Yeti Boulder": ("Frozen Boulder", _(boulder, FROST, None, BLUE), SLOW), "Yeti Snowball": ("Snowball", _(orb, WHITE, SKY, 10.4, 18, None, 9, 3)), "pD Maw Shot 3": ("Cold Maw", _(claw, FROST)),
}
LAB = {
    "Blade": ("Surgeon's Scalpel", _(dagger, STEEL, STEEL, IRON)), "Red Gas": ("Crimson Fumes", _(cloud, MAGENTA), WHEEL), "Green Gas": ("Acrid Fumes", _(cloud, TOXIC), WHEEL),
    "Science Fire Ball": ("Unstable Reaction", _(fireball, FIRE, ORANGE, 9)), "Purple Energy Shot": ("Magenta Pulse", _(bolt, MAGENTA, MAGENTA, 5.6)), "Yellow Energy Shot": ("Overload Pulse", _(bolt, TOXIC, YELLOW, 5.6)),
    "Directed Explosion": ("Shaped Charge", _(slash, SKY, "#ffffff", BLUE)), "Robot Attack": ("Acid Needle", _(shard, JADE, TOXIC, 4.8, 4, False)), "Lightning Spiral": ("Coil Storm", _(spiral, YELLOW, WHITE), WHEEL),
    "Lightning Blast": ("Coil Arc", _(lightning, YELLOW)), "Shockwave Blast": ("Shock Front", _(wave, FOAM)), "Green Star": ("Turret Cog", _(spinner, JADE, STEEL, 6), WHEEL),
    "H Creation Wave": ("Mutant Howl", _(wave, TOXIC, 3, (YELLOW, TOXIC, TOXIC))), "White Ball": ("White Cell", _(orb, WHITE, GHOST, 10)), "H Creation Energy": ("Vat Heart", _(orb, TOXIC, LEAF, 10.4, 19, None, 11, 3)),
    "H Creation Shockwave": ("Rending Arc", _(slash, YELLOW, "#ffffff", TOXIC)), "H Creation Blast": ("Vat Comet", _(fireball, TOXIC, LEAF, 9.4)),
}
THEMES = {"pirate": PIRATE, "spider": SPIDER, "jungle": JUNGLE, "snake": SNAKE, "undead": UNDEAD, "sprite": SPRITE, "abyss": ABYSS, "manor": MANOR, "beach": BEACH, "locker": LOCKER,
          "trench": TRENCH, "tomb": TOMB, "dragon": DRAGON, "shatters": SHATTERS, "halls": HALLS, "cult": CULT, "void": VOIDS, "cemetery": CEMETERY, "ice": ICE, "lab": LAB}

GRAVE = ramp("#0c0418", "#2c1450", "#5c30a0", "#9c68e4", "#d8b8ff", "#ffffff")


PALL = ramp("#0c1418", "#2c4448", "#5c8480", "#98c0b4", "#d4f0e0", "#ffffff")


def raised(img):
    """The same shot from someone raised: what was cold or green burns with soul-fire, what burnt burns with
    the grave's violet light, gold and wood are old bone, steel and stone have a pallor. The darks go to shroud."""
    a = np.array(img).astype(float)
    r, g, b = (a[..., i] / 255 for i in range(3))
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    d = np.where(mx > mn, mx - mn, 1)
    hue = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    lum = (.3 * r + .59 * g + .11 * b)
    idx = np.clip(lum * 5.6 + .4, 0, 4.999)
    lo = idx.astype(int); fr = (idx - lo)[..., None]

    def shade(m):
        m = np.array(m, float)
        return m[lo] * (1 - fr) + m[np.minimum(lo + 1, 5)] * fr
    sat = (mx - mn) > .22
    fire = sat & ((hue < 34) | (hue >= 330)) & (mx > .55)
    warm = sat & (hue < 74)
    violet = sat & (hue >= 224) & (hue < 330)
    out = shade(SOUL)
    for on, m in ((~sat, PALL), (warm, OLDBONE), (fire | violet, GRAVE)):
        out = np.where(on[..., None], shade(m), out)
    out = np.where((lum < .16)[..., None], np.array(SHROUD[1], float), out)
    a[..., :3] = np.where((a[..., 3] > 0)[..., None], np.round(out / 4) * 4, 0)
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8"), "RGBA")


NAMES = {id(v): k for k, v in list(globals().items()) if isinstance(v, list) and len(v) == 6}


def look_of(theme, stock):
    """What `charge` puts round a dungeon's shot: its form's wake in the colours of its first material that
    burns or shines, and that dungeon's bits, or the material's own."""
    from .charge import BITS, Look, OWN, seen
    spec = THEMES[theme][stock]
    draw, spin = spec[1], len(spec) > 2
    form, args = getattr(draw, "form", draw.__name__), getattr(draw, "args", ())
    mats = [a for a in args if id(a) in NAMES]
    # a skull's fire, a lance's head: the wake is its fire's where it has one, and its own light where not
    lit = WAKES.get(spec[0]) or (mats[1] if form in ("skullshot", "cross") and len(mats) > 1 else mats[-1] if form == "masks" else mats[0] if mats else None)
    if form == "boulder" and len(args) > 1 and args[1]:
        form = "lantern"        # it's alight inside: it burns as one does
        lit = lit if lit is not mats[0] else {"MARBLE": GOLD, "STONE": SKY, "IRON": FIRE}.get(NAMES[id(mats[0])], FIRE)
    if lit is None:
        lit = seen(draw(0))
    if form in ("lance", "arrow", "dagger", "shard", "slash", "orb", "bolt", "star") and lit in (INKY, STONE, IRON, WOOD, SLATE) and len(mats) > 1:
        lit = mats[1] if mats[1] not in (INKY, STONE, IRON, WOOD, SLATE, LEATHER) else lit
    kind = OWN.get(NAMES.get(id(lit)), BITS[theme])
    if kind == "drip" and form not in ("drop", "bolt", "tentacle", "fang", "wave", "spiral", "beam", "cloud", "page", "orb", "shard"):
        kind = BITS[theme]
    if form in ("beachball", "beam", "bubble"):
        kind = {"bubble": "bubble"}.get(form)
    return Look(form, lit, kind, spin, zlib.crc32(spec[0].encode()))


# wakes of their own
WAKES = {"Grapeshot": FIRE, "Cursed Doubloon": GOLD, "Boarding Cutlass": SKY, "Flying Coffin": VIOLET, "Troll's Club": MOSS, "Viper Fang": TOXIC, "Emerald Fang": TOXIC, "Amber Fang": ORANGE, "Ivory Fang": SKY, "Petrifying Glare": TOXIC}


def soul_bolt_look():
    from .charge import Look
    return Look("skullshot", SOUL, "soul", False, 7)
