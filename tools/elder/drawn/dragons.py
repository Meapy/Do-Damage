"""The Lair of Draconis: Limoz, Nikao, Pyyr and Feargus, awake, asleep and as statues of ivory, and the
Ivory Wyvern with its egg of light and its gold. A dragon is drawn awake (a pose) or lying; `ivory` turns
either to a statue."""
import math

import numpy as np
from PIL import Image

from .kit import *  # noqa: F401,F403
from .kit import along

VERID = ramp("#081408", "#1c3818", "#34602a", "#54903c", "#8cc85c", "#dcffa0")
BARK = ramp("#140c08", "#342418", "#5c442c", "#886844", "#bc9868", "#ecd4a4")
AZURE = ramp("#040a28", "#0c2460", "#1848a0", "#2c78dc", "#68b4fc", "#d4f4ff")
FIN = ramp("#062030", "#0c5470", "#1c90a8", "#4ccce0", "#a8f4f8", "#ffffff")
CRIM = ramp("#1c0408", "#540c14", "#941820", "#cc3028", "#f8684c", "#ffd0a8")
OBSID = ramp("#040208", "#120a20", "#241440", "#40246c", "#7048ac", "#c8a0ff")
AMETH = ramp("#1c0838", "#481c80", "#8038cc", "#b46cf8", "#e4bcff", "#ffffff")
IVORY = ramp("#241c14", "#6c5a44", "#a89070", "#d8c49c", "#f4e8c8", "#ffffff")
SLATE = ramp("#080c14", "#1a2430", "#2e3e4c", "#48606c", "#74909c", "#bcd4d8")
GOLDEN = ramp("#3c2004", "#946008", "#d8a010", "#fcd428", "#fff07c", "#ffffff")
PALESTONE = ramp("#1c1814", "#5c5044", "#94846c", "#c4b494", "#e8dcc0", "#ffffff")

ALL = (VERID, BARK, AZURE, FIN, CRIM, OBSID, AMETH, BONE, FIRE, LEAF, GOLD, CRIMSON, WHITE, DARK, SKY, MOSS, IVORY, SLATE, ORANGE, YELLOW)


def cell(wide, dead, ivory, living):
    if ivory:
        return Look(wide, [(m, PALESTONE) for m in ALL + (VENOMG,) if m is not DARK])
    return Look(wide, living if dead else None)


def dhead(g, x, y, k, mat, under, eye, jaw=0.0, horns=(), horn=BONE, shut=False, dead=False, ivory=False, brow=True):
    """A dragon's head looking right: its middle at (x, y), the snout reaching 11k past it."""
    for a, ln, w, bend in horns:
        spike(g, x - 2 * k, y - 3 * k, a, ln * k, w * k, horn, .3, bend * k)
    if jaw:
        g.part(g.poly([(x, y + 1 * k), (x + 10 * k, y + 2 * k), (x + 9 * k, y + 3.4 * k + jaw), (x + 1 * k, y + 4 * k + jaw * .6)]), CRIMSON if not dead else SOUL, "flat", bias=-1.2)
    g.part(g.poly([(x - 4 * k, y + 1.6 * k), (x + 3 * k, y + 2.6 * k + jaw * .6), (x + 10 * k, y + 2.8 * k + jaw), (x + 9 * k, y + 4.8 * k + jaw), (x + 1 * k, y + 5.8 * k + jaw * .7), (x - 4 * k, y + 4 * k)]), under, "bevel", bevel=1.2 * k, bias=.1)
    g.part(g.poly([(x - 5.6 * k, y - 1 * k), (x - 3 * k, y - 5 * k), (x + 2 * k, y - 5 * k), (x + 5 * k, y - 2.2 * k), (x + 10 * k, y - 1.8 * k), (x + 11.6 * k, y + .6 * k), (x + 10.4 * k, y + 2.8 * k), (x + 3 * k, y + 2.6 * k), (x - 2 * k, y + 4 * k), (x - 5.4 * k, y + 2.4 * k)]), mat, "round", bias=.6)
    for q in (4.4, 6.8, 9.2):     # teeth
        g.part(g.poly([(x + (q - .8) * k, y + 2.4 * k), (x + (q + .8) * k, y + 2.4 * k), (x + q * k, y + 4.8 * k)]), BONE if not dead else OLDBONE, "flat", bias=1.4, line=False, shadow=False)
    g.px(x + 9.6 * k, y - .6 * k, "#08060c")
    if brow:
        g.part(g.limb([(x - 2 * k, y - 4.8 * k), (x + 2 * k, y - 4.2 * k), (x + 5 * k, y - 2.6 * k)], [2 * k, 2 * k, 1 * k]), mat, "round", bias=1.1)
    if shut:
        g.stroke([(x - .4 * k, y - 1.4 * k), (x + 3.6 * k, y - .8 * k)], "#08060c", smooth=False)
        g.stroke([(x - .4 * k, y - .8 * k), (x + 3.2 * k, y - .2 * k)], "#08060c", smooth=False)
    else:
        g.part(g.poly([(x - 1.2 * k, y - 3 * k), (x + 4.6 * k, y - 1.6 * k), (x + 3 * k, y + .2 * k), (x - .2 * k, y - .2 * k)]), DARK, "flat", bias=-1, shadow=False)
        g.dots([(x + .6 * k + i, y - 1.9 * k + j) for i in range(4) for j in range(2) if (i, j) != (3, 0)], eye); g.dots([(x + 1.4 * k, y - 1.9 * k), (x + 1.4 * k + 1, y - 1.9 * k)], "#ffffff")


def claw_foot(g, x, y, mat, r=4.0, bias=0.2, horn=BONE):
    g.part(g.ell(x + 1, y - 1.6, r, 2.6), mat, "round", bias=bias)
    for q in (-.4, .3, 1):
        spike(g, x + 1 + q * r, y - 1.4, 118, 2.8, 1.8, horn, .4)


def skeletal_neck(g, pts, r=2.4):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / 3))
        for i in range(n):
            g.part(g.ell(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n, r), OLDBONE, "round", bias=.3)


# ---- Limoz: an old wood on four feet

def limoz(p, dead=False, lying=None, ivory=False):
    wide = p == 3 and not lying
    g = cell(wide, dead, ivory, [(VERID, ROT), (BARK, OLDBONE), (LEAF, SHROUD), (MOSS, SHROUD), (GOLD, OLDBONE)])
    t, s = ((0, .8, 0, 0)[p], (0, 1.6, -1.6, 0)[p]) if not lying else (6 + (.6 if p in (1, 2) else 0), 0)
    eye = "#ff3838" if ivory and False else (SOULEYE if dead else "#f4ff50")
    g.shadow_on_floor(23, 45.6, 21, 2.2, 120)
    # the far wing: a bough
    batwing(g, 24, 22 + t, 1, 21, 15 if not lying else 10, VERID, BARK, 4, 15, -.6)
    # tail with a burr
    g.part(g.limb([(10, 34 + t * .8), (4, 38), (3, 43), (9, 44.6), (15, 43.6)], [9, 6, 4.6, 3.6, 2]), VERID, "round", bias=-.2)
    for x, y, a in ((3, 36, -70), (.8, 41, -95), (15, 43, 60), (14, 42, 10)):
        spike(g, x, y, a, 4.6, 2.4, BARK, .2)
    # far legs
    if not lying:
        for x, d in ((15, s), (32, -s)):
            g.part(g.limb([(x, 34 + t), (x + d, 43)], [7, 5.4], smooth=False), VERID, "round", bias=-.8); claw_foot(g, x + d, 45.8, VERID, 3.6, -.4)
    # the hump of a back, mossed
    g.part(g.poly([(5, 36 + t * .7), (8, 25 + t), (17, 19 + t), (28, 21 + t), (36, 28 + t), (37, 36 + t * .8), (30, 41 + t * .5), (13, 42 + t * .4)], smooth=True), VERID, "round", bias=0)
    if dead:
        g.part(g.poly([(12, 30 + t), (20, 26 + t), (29, 28 + t), (30, 36 + t * .8), (20, 39 + t * .6), (12, 37 + t * .7)], smooth=True), DARK, "flat", bias=-1.4)
        g.part(g.ell(21, 33 + t, 5, 3.6), SOUL, "round", bias=.5, line=False)
        for k in range(5):
            x = 12.6 + k * 4.2; g.part(g.limb([(x + 1, 25 + t), (x + 2.6, 32 + t), (x, 39 + t * .6)], [2, 1.8, 1.2]), OLDBONE, "round", bias=.3)
    else:
        for k in range(5):
            g.crease([(12 + k * 4.6, 37 + t * .6), (14 + k * 4.6, 39.6 + t * .5), (16.4 + k * 4.6, 37 + t * .6)], 1)
    for x, y, r in ((12, 23, 4), (18, 19.6, 4.6), (25, 20.6, 4), (31, 24, 3.4)):
        g.part(g.ell(x, y + t, r, r * .7), MOSS, "round", bias=.4)
        g.dots([(x - 1, y - 1 + t), (x + 1, y - .4 + t)], "#dcffa0" if not dead else "#5e727c")
    for x, a, ln in ((9, -44, 7), (15, -18, 9), (22, 2, 10), (29, 20, 8)):     # thorns down the back
        spike(g, x, 23 - (x > 11) * 3.6 + (x > 26) * 3 + t, a, ln, 3.4, BARK, .3)
    # near wing, leaved
    batwing(g, 17, 25 + t, -1, 17, 18 if not lying else 12, VERID, BARK, 4, 16, .2)
    for x, y, a in ((9, 10, -40), (4, 13, -80), (13, 12, 10)):
        P = along(x, y + t + 2, a); g.part(g.poly([P(0, 0), P(2.4, -2.2), P(6, 0), P(2.4, 2.2)], smooth=True), LEAF, "bevel", bevel=1, bias=.5)
    # near legs
    if lying:
        g.part(g.limb([(14, 40), (17, 44), (25, 44.6)], [9, 6, 4.6]), VERID, "round", bias=.4); claw_foot(g, 26, 46, VERID, 3.6, .5)
    else:
        for x, d, y0 in ((11, -s, 34), (31, s, 33)):
            g.part(g.limb([(x, y0 + t), (x - 1 + d * .5, 39), (x + d, 43.6)], [10, 7.6, 6.4]), VERID, "round", bias=.4); claw_foot(g, x + d, 46, VERID, 4.4, .5)
            g.part(g.ell(x - 1, y0 - 1 + t, 3.6, 2.4), MOSS, "round", bias=.4)
    # neck and head
    if lying:
        hx, hy = 34, 39.4
        neck = [(30, 33 + t * .5), (35, 36), (hx, hy)]
    elif wide:
        hx, hy = 41, 24; neck = [(31, 27), (36, 25), (hx, hy)]
    else:
        hx, hy = 37, 26 + t + s * .4; neck = [(30, 29 + t), (35, 28 + t), (hx, hy)]
    (skeletal_neck(g, neck, 3.6) if dead else g.part(g.limb(neck, [12, 10, 8]), VERID, "round", bias=.3))
    k = .92
    dhead(g, hx - 1, hy, k, VERID if not dead else OLDBONE, VERID if not dead else OLDBONE, eye, 4.4 * wide, (), shut=lying == "sleep", dead=dead)
    for a0, d in ((-28, 1), (14, 1)):     # antlers, still in leaf
        P = along(hx - 2, hy - 4, a0); ln = 13 if a0 < 0 else 11
        g.part(g.limb([P(0, 0), P(ln * .5, 1.4), P(ln, 0)], [2.8, 2.2, .9]), BARK, "round", bias=.4)
        for u, a in ((.4, a0 + 48), (.62, a0 - 42), (.8, a0 + 40)):
            Q = along(*P(ln * u, .8), a); g.part(g.limb([Q(0, 0), Q(4.4, 0)], [1.8, .7], smooth=False), BARK, "round", bias=.4)
            if not dead:
                g.part(g.ell(*Q(4.8, 0), 1.7, 1.4), LEAF, "round", bias=.5)
    if dead:
        soulfire(g, hx - 1, hy - 4, 7, 7, p, 3)
    if wide:
        m = SOUL if dead else VENOMG
        for k, (x, y, r) in enumerate(((58, 28, 4), (66, 23, 5.4), (68, 34, 4.4), (78, 27, 6.8), (88, 18, 4.6), (89, 35, 5))):
            g.part(g.ell(x, y, r), m, "round", bias=.1 + (k % 2) * .4); g.px(x - r * .4, y - r * .4, "#ffffff")
        for x, y, a in ((60, 18, 70), (74, 13, 60), (76, 39, 110), (90, 27, 90)):
            spike(g, x, y, a, 9, 3, BARK, .4)
    return g.image()


VENOMG = ramp("#0c2404", "#2c640c", "#58a814", "#94e428", "#d4ff74", "#ffffff")


# ---- Nikao: the deep, standing up out of itself

def nikao(p, dead=False, lying=None, ivory=False):
    wide = p == 3 and not lying
    g = cell(wide, dead, ivory, [(AZURE, VERD), (FIN, SHROUD), (WHITE, OLDBONE), (SKY, SOUL)])
    t, s = (0, -.8, .6, 0)[p], (0, 1.4, -1.4, 0)[p]
    eye = SOULEYE if dead else "#a8f4ff"
    g.shadow_on_floor(23, 45.6, 19, 2, 110)
    if lying:
        t = .5 if p in (1, 2) else 0
        for d, b in ((1, -.4), (-1, .1)):     # wings closed over it like a tent
            g.part(g.poly([(22 + d * 3, 40), (21 + d * 2, 26 + t), (19 + d * 6, 12 + t), (21 + d * 9, 7 + t), (24 + d * 12, 16 + t), (25 + d * 13, 28 + t), (22 + d * 18, 42)]), FIN, "bevel", bevel=3, bias=b)
            for q in (8, 12):
                g.part(g.limb([(21 + d * 9, 7 + t), (22 + d * q, 26 + t), (22 + d * (q + 3), 41)], [2.2, 1.6, 1]), AZURE, "round", bias=.4)
        g.part(g.limb([(12, 36 + t), (5, 40), (8, 44), (20, 44.4), (32, 43.6)], [9, 7, 6, 5, 3]), AZURE, "round", bias=0)
        g.part(g.ell(20, 37 + t, 13, 7), AZURE, "round", bias=.2)
        for k in range(4):
            g.part(g.poly([(11 + k * 5, 33 + t), (13 + k * 5, 27 + t), (16 + k * 5, 32.6 + t)]), FIN, "bevel", bevel=1, bias=.4)
        g.part(g.limb([(28, 36 + t), (34, 38), (35, 41)], [9, 7, 6]), AZURE, "round", bias=.3)
        dhead(g, 35, 40.4, .84, AZURE, WHITE, eye, 0, ((-70, 9, 3, 1), (-40, 7, 2.6, 1)), WHITE, lying == "sleep", dead)
        return g.image()
    up = (12, 15, 7, 17)[p]
    batwing(g, 24, 20 + t, 1, 20, up, FIN, AZURE if not dead else OLDBONE, 4, 18, -.5)
    # coils for a stand
    g.part(g.limb([(31, 41), (39, 41), (43, 36), (41, 30 + s), (44, 26 + s)], [6, 5, 4, 3, 1.4]), AZURE, "round", bias=-.2)
    for d in (-1, 1):
        g.part(g.poly([(44, 28 + s), (44 + d * 4, 21 + s), (44 + d * 1, 23 + s)]), FIN, "bevel", bevel=1, bias=.5)
    g.part(g.ell(23, 41, 17, 5), AZURE, "round", bias=0)
    g.part(g.ell(22, 36.4, 13, 5), AZURE, "round", bias=.2)
    for u in (-9, -4, 1, 6):
        g.crease([(22 + u, 37), (23.6 + u, 39.4), (25 + u, 37)], 1)
    # the body: a long S
    neck = [(20, 36 + t * .4), (15, 28 + t), (21, 20 + t), (25, 13 + t)] if not wide else [(20, 36), (14, 28), (21, 20), (32, 18)]
    if dead:
        g.part(g.limb(neck, [6, 6, 5, 4]), OLDBONE, "round", bias=0)
        for k in range(8):
            u = k / 7.6 * 2.6; i = min(2, int(u)); f = u - i
            x, y = neck[i][0] + (neck[i + 1][0] - neck[i][0]) * f, neck[i][1] + (neck[i + 1][1] - neck[i][1]) * f
            for d in (-1, 1):
                g.part(g.limb([(x, y), (x + d * (6.4 - k * .4), y + 1), (x + d * (7 - k * .5), y + 4)], [2, 1.8, .9]), OLDBONE, "round", bias=.2 + .2 * (d > 0))
        soulfire(g, 19, 34 + t, 12, 8, p, 3)
    else:
        g.part(g.limb(neck, [15, 14, 11, 8]), AZURE, "round", bias=.2)
        g.part(g.limb([(x + 2.6, y + .6) for x, y in neck], [8, 8, 6, 4]), WHITE, "round", bias=-.5, shadow=False)
        for k in range(8):
            u = k / 7.4 * 2.6; i = min(2, int(u)); f = u - i
            x, y = neck[i][0] + (neck[i + 1][0] - neck[i][0]) * f, neck[i][1] + (neck[i + 1][1] - neck[i][1]) * f
            g.crease([(x - .6, y), (x + 2.6, y + 1.4), (x + 6, y)], -1)
    for x, y, a in ((9, 31, -84), (8.6, 25, -66), (13, 19, -48)) + (((19, 11, -56),) if not wide else ((22, 14, -30),)):     # the crest down the back
        P = along(x + 1, y + t, a); g.part(g.poly([P(-1, -3), P(8, -1.4), P(5, 1), P(5, 4), P(-1, 3)]), FIN, "bevel", bevel=1.2, bias=.4)
    batwing(g, 16, 24 + t, -1, 16, up + 3, FIN, AZURE if not dead else OLDBONE, 4, 18, .2)
    for d, (x, y) in ((1, (29, 27)), (-1, (13, 31))):     # small foreclaws
        g.part(g.limb([(x - 6 * (d > 0), y - 2 + t), (x, y + 2 + t), (x + 4, y + t)], [4, 3.4, 2.4]), AZURE, "round", bias=.4)
        for a in (60, 95, 130):
            spike(g, x + 4, y + t, a, 3.6, 1.4, WHITE, .5)
    hx, hy = neck[-1][0] + 1, neck[-1][1] - .6
    for a, ln in ((-120, 9), (-92, 11), (-64, 10)):     # the frill
        P = along(hx - 2, hy + 1, a); g.part(g.poly([P(0, -3), P(ln, -1), P(ln * .7, 2), P(0, 3)]), FIN, "bevel", bevel=1.1, bias=.4)
    dhead(g, hx, hy, .95, AZURE if not dead else OLDBONE, WHITE, eye, 4 * wide, ((-46, 11, 3, -2), (-20, 9, 2.8, -1)), WHITE, dead=dead)
    if dead:
        soulfire(g, hx - 3, hy - 4, 8, 6, p, 2)
    if wide:
        m = SOUL if dead else AZURE; w = SOUL if dead else FIN
        g.part(g.poly([(46, 20), (56, 11), (70, 8), (84, 11), (93, 20), (91, 30), (84, 24), (80, 32), (72, 27), (66, 34), (58, 27)], smooth=True), m, "round", bias=0)
        g.part(g.poly([(48, 20.4), (60, 15), (74, 13), (88, 20), (76, 20), (66, 24), (56, 23)], smooth=True), w, "round", bias=1, line=False, shadow=False)
        for x, y, r in ((62, 38, 2), (75, 36, 2.6), (87, 35, 2), (70, 4, 1.8), (86, 6, 2)):
            g.part(g.ell(x, y, r), w, "round", bias=.9)
        for x, y, a in ((80, 17, 90), (70, 18, 80), (86, 25, 110)):
            crystal(g, x, y, a, 7, 2.6, SKY, .4)
    return g.image()


# ---- Pyyr: a forge that learned to fly

def pyyr(p, dead=False, lying=None, ivory=False):
    wide = p == 3 and not lying
    g = cell(wide, dead, ivory, [(CRIM, ASH), (FIRE, SOUL), (BONE, OLDBONE), (ORANGE, SOUL), (GOLD, OLDBONE)])
    t, s = (0, .8, 0, 0)[p], (0, 1.6, -1.6, 0)[p]
    eye = SOULEYE if dead else "#fff08c"
    g.shadow_on_floor(23, 45.6, 19, 2.2, 120)
    if lying:
        t = .6 if p in (1, 2) else 0
        batwing(g, 24, 30 + t, 1, 21, 22, CRIM, BONE, 3, 13, -.6)
        g.part(g.limb([(9, 36 + t), (3, 40), (6, 44.4), (18, 44.6), (27, 43)], [9, 7, 5.6, 4.4, 2]), CRIM, "round", bias=-.1)
        g.part(g.poly([(24, 43.6), (31, 40), (30, 45.6)]), FIRE, "bevel", bevel=1.2)
        g.part(g.ell(19, 36 + t, 14, 8), CRIM, "round", bias=.1)
        for k in range(5):
            spike(g, 9 + k * 4.6, 31.4 - math.sin(k * .8) * 3 + t, -24 + k * 10, 6, 3, BONE, .3)
        for q in ((11, 38, 15, 41), (17, 37, 20, 42), (23, 37, 26, 41)):
            g.stroke([(q[0], q[1] + t), (q[2], q[3])], SOULEYE if dead else "#ffbc34" if not ivory else "#94846c", smooth=False)
        batwing(g, 16, 32 + t, -1, 15, 24, CRIM, BONE, 3, 14, .2)
        g.part(g.limb([(29, 36 + t), (34, 37), (35, 40)], [9, 8, 6.4]), CRIM, "round", bias=.3)
        dhead(g, 34, 39.6, .92, CRIM, CRIM, eye, 0, ((-66, 10, 3.4, -2), (-34, 8, 3, -2)), shut=lying == "sleep", dead=dead)
        if lying != "sleep" and not ivory:
            (soulfire if dead else flame)(g, 44, 40.4, 5, 4, p) if dead else flame(g, 44.4, 41, 6, 4, p, FIRE, 2)
        return g.image()
    up = (13, 17, 7, 18)[p]
    batwing(g, 25, 21 + t, 1, 21, up, CRIM, BONE, 4, 18, -.6)
    # tail, aflame at the end
    g.part(g.limb([(14, 37), (5, 41), (2, 36 + s), (6, 30 + s)], [9, 6, 4, 2]), CRIM, "round", bias=-.2)
    (soulfire(g, 6, 32 + s, 10, 8, p, 3) if dead else flame(g, 6, 32 + s, 11, 8, p, FIRE, 3))
    # haunches
    for x, d, b in ((30, -s, -.4), (15, s, .3)):
        g.part(g.limb([(x - 2, 33 + t), (x + 3, 37 + t * .5), (x - 1 + d, 41), (x + d, 44)], [11, 9, 5.6, 5]), CRIM, "round", bias=b); claw_foot(g, x + 1 + d, 46, CRIM, 4.4, b)
    # the trunk
    l = 2.4 if wide else 0
    g.part(g.poly([(12, 22 + t), (19, 16 + t), (28 + l, 17 + t), (32 + l, 24 + t), (31, 34 + t), (25, 39), (15, 38), (11, 31 + t)], smooth=True), CRIM, "round", bias=.2)
    # the furnace of a belly
    if dead:
        ribs(g, 23.6 + l * .6, 28 + t, 14, 16, 5)
    else:
        for k in range(6):
            y, w = 19.6 + k * 3.2 + t, (4, 5.4, 6.2, 6.2, 5.4, 4)[k]
            g.part(g.poly([(24 + l * (1 - k / 6) - w, y), (24 + l * (1 - k / 6) + w, y), (24 + l * (1 - k / 6) + w * .9, y + 3), (24 + l * (1 - k / 6) - w * .9, y + 3)], smooth=False), FIRE if k in (1, 2, 3) else ORANGE, "bevel", bevel=1.2, bias=-.6 + .3 * (k in (2, 3)) + .7 * wide)
    for x, y, a in ((12, 22, -60), (10, 27, -76), (17, 17, -40)):
        spike(g, x, y + t, a, 6, 3, BONE, .2)
    batwing(g, 16, 23 + t, -1, 16, up + 3, CRIM, BONE, 4, 18, .2)
    # arms
    for d, pts in ((1, [(29 + l, 23 + t), (35, 27 + t), (39, 24 + t - s * .4)] if not wide else [(30, 23), (37, 27), (43, 28)]), (-1, [(14, 25 + t), (12, 31 + t), (17, 33 + t + s * .4)])):
        g.part(g.limb(pts, [6.4, 5.4, 4]), CRIM, "round", bias=.4 if d > 0 else .3)
        for a in (40, 75, 110):
            spike(g, *pts[2], a, 4.6, 1.9, BONE, .5)
    # neck, head
    hx, hy = (27, 11.4 + t) if not wide else (33, 13.4)
    neck = [(20 + l, 19 + t), (20 + l * 1.6, 14 + t), (hx - 1, hy + 1)]
    (skeletal_neck(g, neck, 3) if dead else g.part(g.limb(neck, [11, 9, 8]), CRIM, "round", bias=.3))
    if dead:
        soulfire(g, hx - 5, hy + 1, 11, 9, p, 4, -3)
    else:
        for k in range(4):     # a mane of fire
            flame(g, hx - 7 - k * .8, hy + 1 + k * 3.4, 8, 6, p + k, FIRE, 2, -.1, -4)
    dhead(g, hx, hy, 1, CRIM if not dead else OLDBONE, CRIM if not dead else OLDBONE, eye, 5 * wide, ((-52, 12, 3.8, -3), (-22, 10, 3.4, -2)), dead=dead)
    if wide:
        m = SOUL if dead else FIRE
        g.part(g.poly([(44, 16), (56, 10), (64, 12), (72, 4), (78, 10), (90, 6), (87, 14), (95, 20), (86, 25), (91, 34), (79, 30), (72, 37), (65, 28), (56, 26)], smooth=True), m, "bevel", bevel=6, bias=-.2)
        g.part(g.poly([(46, 17), (60, 14.6), (76, 14), (86, 19), (74, 24), (60, 22)], smooth=True), m, "flat", bias=1.8, line=False, shadow=False)
        for x, y in ((60, 34), (84, 40), (69, 41)):
            star(g, x, y, 3, m, 0, .8)
    return g.image()


# ---- Feargus: what's left when the light is cut out

def feargus(p, dead=False, lying=None, ivory=False):
    wide = p == 3 and not lying
    g = cell(wide, dead, ivory, [(OBSID, SHROUD), (AMETH, SOUL), (BONE, OLDBONE)])
    t, s = ((0, .8, 0, 0)[p], (0, 1.8, -1.8, 0)[p]) if not lying else (6 + (.6 if p in (1, 2) else 0), 0)
    eye = SOULEYE if dead else "#f0a8ff"
    g.shadow_on_floor(23, 45.6, 21, 2.2, 130)
    up = (15, 18, 8, 20)[p] if not lying else 13
    # wings with blades of crystal for fingers
    for d, x, b in ((1, 26, -.5),):
        batwing(g, x, 24 + t, d, 21, up, OBSID, AMETH, 4, 17, b)
    g.part(g.limb([(9, 34 + t * .8), (3, 34 + t * .5), (1.6, 27 + s + t), (6, 22 + s + t)], [7, 5, 3.4, 1.6]), OBSID, "round", bias=-.1)
    for y, a in ((33, -90), (28, -80)):
        crystal(g, 3, y + t * .8 + s * .4, a, 0.1, .1, AMETH) if False else spike(g, 2.6, y + t * .8 + s * .4, a, 4.4, 2, AMETH, .2)
    crystal(g, 5.6, 23 + s + t, 24, 9, 3.6, AMETH, .1)
    if not lying:
        for x, d in ((13, s), (33, -s)):
            g.part(g.limb([(x, 32 + t), (x + 3 + d * .4, 38), (x + d, 43.4)], [6.6, 5, 3.8]), OBSID, "round", bias=-.7); claw_foot(g, x + d, 45.8, OBSID, 3, -.3, AMETH)
    g.part(g.poly([(6, 34 + t * .8), (9, 27 + t), (18, 24 + t), (29, 23 + t), (37, 27 + t), (36, 35 + t * .8), (28, 38 + t * .6), (13, 39 + t * .6)], smooth=True), OBSID, "round", bias=.1)
    if dead:
        g.part(g.ell(22, 32 + t * .9, 9, 5), DARK, "flat", bias=-1.4); g.part(g.ell(22, 32.4 + t * .9, 5, 2.8), SOUL, "round", bias=.6, line=False)
        for k in range(5):
            x = 13.6 + k * 4; g.part(g.limb([(x + 1, 26 + t), (x + 2.4, 32 + t * .9), (x, 37 + t * .7)], [1.8, 1.7, 1]), OLDBONE, "round", bias=.3)
    else:
        for q in ((12, 34, 17, 30, 21, 35), (24, 35, 28, 30, 33, 33)):
            g.stroke([(q[0], q[1] + t * .8), (q[2], q[3] + t * .8), (q[4], q[5] + t * .8)], "#b46cf8" if not ivory else "#94846c", 230, smooth=False)
    for x, y, a, ln, w in ((11, 27, -44, 9, 4), (17, 25, -22, 12, 4.6), (23.6, 24, -4, 13, 5), (30, 24, 14, 10, 4)):
        crystal(g, x, y + t, a, ln, w, AMETH, .1)
    batwing(g, 18, 27 + t, -1, 17, up + 1, OBSID, AMETH, 4, 17, .3)
    if lying:
        g.part(g.limb([(13, 41), (17, 44), (25, 44.6)], [7, 5, 3.8]), OBSID, "round", bias=.5); claw_foot(g, 26, 46, OBSID, 3, .5, AMETH)
    else:
        for x, d, y0 in ((9.6, -s, 34), (30, s, 33)):
            g.part(g.limb([(x, y0 + t), (x + 3.4 + d * .4, 39), (x + d, 43.6)], [8, 6, 4.4]), OBSID, "round", bias=.5); claw_foot(g, x + d, 46, OBSID, 3.6, .5, AMETH)
    if lying:
        hx, hy = 35, 40; neck = [(31, 34 + t * .5), (36, 37), (hx, hy)]
    elif wide:
        hx, hy = 41, 25; neck = [(32, 28), (37, 27), (hx, hy)]
    else:
        hx, hy = 36.6, 30 + t + s * .4; neck = [(32, 29 + t), (36, 27 + t), (hx, hy)]
    (skeletal_neck(g, neck, 2.8) if dead else g.part(g.limb(neck, [9, 8, 7]), OBSID, "round", bias=.4))
    dhead(g, hx, hy, .88, OBSID if not dead else OLDBONE, OBSID if not dead else OLDBONE, eye, 4.4 * wide, (), shut=lying == "sleep", dead=dead)
    for a, ln in ((-62, 11), (-36, 13), (-8, 9)):
        crystal(g, hx - 2, hy - 2.6, a, ln * .9, 3, AMETH, .3)
    if wide:
        m = SOUL if dead else AMETH
        g.part(g.poly([(52, 25), (60, 20), (78, 22), (94, 25), (78, 29), (60, 30)]), m, "bevel", bevel=3, bias=.5)     # a ray, shards about it
        g.stroke([(53, 25), (92, 25)], "#ffffff", smooth=False)
        for x, y, a, ln in ((60, 13, 78, 10), (72, 8, 84, 12), (86, 14, 90, 9), (62, 38, 100, 10), (76, 42, 96, 12), (89, 36, 90, 8)):
            crystal(g, x, y, a, ln, 4, m, .1)
    return g.image()


# ---- the Ivory Wyvern

def wyvern(p, dead=False, gold=0.0):
    """Two legs, two wings, and armour of its own bone over slate; gold: 0 to 1, how much of it has turned."""
    wide = p == 3
    g = Look(wide, [(SLATE, SHROUD), (IVORY, OLDBONE), (GOLD, VERD), (ORANGE, SOUL), (LEATHER, SHROUD)] if dead else None)
    t, s = (0, -1, .8, 0)[p], (0, 1.6, -1.6, 0)[p]
    g.shadow_on_floor(23, 45.6, 18, 2, 110)
    up = (14, 18, 7, 20)[p]
    batwing(g, 26, 23 + t, 1, 21, up, SLATE, IVORY, 4, 19, -.5)
    g.part(g.limb([(13, 34 + t), (5, 38), (3, 43), (11, 44.6), (20, 43)], [9, 6.4, 5, 3.6, 2]), SLATE, "round", bias=-.1)
    for x, y, a in ((7, 34, -60), (2.4, 38, -80), (3, 43, -120), (20, 42.4, 70)):
        spike(g, x, y, a, 5, 2.8, IVORY, .3)
    for x, d, b in ((30, -s, -.4), (17, s, .3)):
        g.part(g.limb([(x - 2, 33 + t), (x + 3, 37), (x - 1 + d, 41), (x + d, 44)], [10, 8, 5, 4.4]), SLATE, "round", bias=b); g.part(g.ell(x + 2, 35.6 + t * .4, 3.6, 3), IVORY, "round", bias=b); claw_foot(g, x + 1 + d, 46, SLATE, 4, b, IVORY)
    l = 2.4 if wide else 0
    g.part(g.poly([(11, 27 + t), (17, 19 + t), (27 + l, 18 + t), (32 + l, 24 + t), (31, 33 + t), (24, 38 + t * .5), (14, 37 + t * .5)], smooth=True), SLATE, "round", bias=.1)
    if dead:
        ribs(g, 25 + l * .6, 28 + t, 13, 15, 5)
    else:
        for k in range(5):     # breastplates
            y, w = 19.6 + k * 3.6 + t, (5, 6.4, 7, 6, 4.4)[k]
            x = 25.6 + l * (1 - k / 5) - k * .5
            g.part(g.poly([(x - w, y), (x, y - 1.4), (x + w, y), (x + w * .7, y + 3.4), (x, y + 5), (x - w * .7, y + 3.4)]), IVORY, "bevel", bevel=1.4, bias=.2)
    for x, y, a, ln in ((11, 25, -62, 8), (14, 20, -42, 10), (19, 17, -24, 10)):
        spike(g, x, y + t, a, ln, 3.6, IVORY, .3)
    batwing(g, 16, 24 + t, -1, 16, up + 2, SLATE, IVORY, 4, 19, .2)
    hx, hy = (29, 12.6 + t) if not wide else (35, 14)
    neck = [(23 + l, 20 + t), (23 + l * 1.6, 15 + t), (hx - 1, hy + 1)]
    (skeletal_neck(g, neck, 3) if dead else g.part(g.limb(neck, [10, 8.6, 7.6]), SLATE, "round", bias=.3))
    if not dead:
        for (x, y) in ((21, 19), (22, 15.4)):
            g.part(g.ell(x + l, y + t, 3.4, 2.4), IVORY, "round", bias=.2)
    dhead(g, hx, hy, 1.02, IVORY, IVORY, SOULEYE if dead else "#ff8c1c", 4.8 * wide, ((-78, 11, 3.6, -3), (-48, 14, 4.2, -4), (-20, 11, 3.6, -3)), IVORY, dead=dead)
    g.part(g.poly([(hx + 6, hy - 2.4), (hx + 9, hy - 7.6), (hx + 9.6, hy - 1.6)]), IVORY, "bevel", bevel=1, bias=.5)
    if dead:
        soulfire(g, hx - 4, hy - 3, 9, 7, p, 3)
    if wide:
        cols = [(WHITE, 0)] * 5 if dead else [(AZURE, 0), (VERID, 0), (IVORY, 0), (CRIM, 0), (AMETH, 0)]
        for k, (y1, (m, _)) in enumerate(zip((4, 13, 22, 31, 40), cols)):     # the four and its own
            m = SOUL if dead else m
            g.part(g.limb([(47, 18), (62, 18 + (y1 - 18) * .7), (84, y1)], [1.4, 3.2, 4.4]), m, "round", bias=.5)
            g.part(g.ell(86, y1, 4.4 - .5 * (k != 2)), m, "round", bias=.6); g.px(84.6, y1 - 1.4, "#ffffff")
    img = g.image()
    return gilded(img, gold) if gold else img


def gilded(img, f):
    """The same picture turned to gold from the feet up, as far as f."""
    a = np.array(img).astype(float); h = a.shape[0]
    lum = (a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11) / 255
    ramp_ = np.array(GOLDEN, float)
    i = np.clip(lum ** .7 * 5, 0, 4.999); lo = i.astype(int); fr = (i - lo)[..., None]
    col = ramp_[lo] * (1 - fr) + ramp_[np.minimum(lo + 1, 5)] * fr
    edge = h * (1 - f) + 3 * np.sin(np.arange(a.shape[1]) * .7)
    on = (np.arange(h)[:, None] >= edge[None, :]) & (a[..., 3] > 200)
    a[..., :3] = np.where(on[..., None], np.round(col / 6) * 6, a[..., :3])
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8"), "RGBA")


def light(step, dead=False):
    """What it hatches from: a mote of light, growing, stretching, then the wyvern's own shape in white."""
    m = SOUL if dead else SKY
    if step == 3:
        a = np.array(wyvern(0, dead)); solid = a[..., 3] > 200
        a[solid] = (216, 255, 240, 255) if dead else (255, 255, 255, 255); a[~solid] = 0
        return Image.fromarray(a, "RGBA")
    g = Look()
    if step == 2:
        g.part(g.ell(24, 24, 9, 20), m, "round", bias=.8); g.part(g.ell(24, 24, 6.4, 17), WHITE, "flat", bias=2, line=False, shadow=False)
        return g.image()
    r = (7, 9.4)[step]
    for k in range(8):
        P = along(24, 26, k * 45 + step * 22); g.part(g.poly([P(r * .7, -2), P(r * (1.9 if k % 2 else 1.5), 0), P(r * .7, 2)]), m, "bevel", bevel=1, bias=.4)
    g.part(g.ell(24, 26, r), m, "round", bias=.5); g.part(g.ell(24, 26, r * .62), WHITE, "flat", bias=2, line=False, shadow=False)
    return g.image()


def sunk(img, f):
    """A dragon gone down into the water by a share of its height."""
    w, h = img.size; d = int(h * f)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0)); out.paste(img.crop((0, 0, w, h - d)), (0, d)); return out


def smoke(step, dead=False):
    """Feargus coming out of his own smoke: five steps."""
    a = SOUL if dead else AMETH; b = SHROUD if dead else OBSID
    if step == 4:
        return feargus(1, dead)
    g = Look()
    if step < 2:
        puffs = (((24, 30, 8), (18, 36, 6), (31, 36, 6), (22, 22, 5), (32, 26, 4)), ((22, 28, 11), (13, 34, 8), (34, 33, 9), (28, 20, 7), (15, 24, 6), (38, 25, 4.6)))[step]
        for k, (x, y, r) in enumerate(puffs):
            g.part(g.ell(x, y, r, r * .9), (a, b)[k % 2] if step else a, "round", bias=-.5 + .2 * k)
        return g.image()
    img = np.array(feargus(0, dead)); solid = img[..., 3] > 200
    lum = img[..., :3].mean(-1) / 255
    mat = np.array(b if step == 2 else a, float)
    idx = np.clip((lum * 4 + 1).astype(int), 1, 4 - (step == 2))
    img[..., :3] = np.where(solid[..., None], mat[idx], 0); img[~solid] = 0
    yy, xx = np.mgrid[0:80, 0:80]     # holes where it hasn't closed yet
    hole = np.sin(xx * .34 + yy * .2) + np.sin(yy * .41 - xx * .13) > (1.15 if step == 2 else 1.6)
    img[hole] = 0
    return Image.fromarray(img, "RGBA")


SPRITES = {"Limoz": limoz, "Nikao": nikao, "Pyyr": pyyr, "Feargus": feargus, "Ivory Wyvern": wyvern}
