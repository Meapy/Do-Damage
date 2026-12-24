"""Floor VIII, the Wyrmcoil, apart from its champion's head and heart (upper.py's Ouroveth): his
body, his shots, what lives on him and in him, and the floors, over the clouds and down his throat.
tools/build_crucible.py puts them on the sheets; stormspire.py says how the shots and floors work.

His body is seen from above, pointing right, and the client turns each piece the way it's going
(<Heading/>): pieces overlap by about a third, so they read as one long animal."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from crucible.forge import Figure, ramp, rgb
from crucible.gallery import _liquid
from crucible.stormspire import FRAMES, SPAN, TILE, _cut, _stone
from crucible.upper import (EYE, FLESH, FLESH_B, GOLDEN, IVORY, JADE, JADE_DEEP, MAW, PLUME, PLUME_B, SKYGLOW, VEIN, plume)

SHOT, BODY = 32, 48
SKY = ramp("#0a2c4a", "#1c6ea8", "#3cb4e4", "#9aeaff", "#ffffff", "#ffffff")
ACID = ramp("#1a2a04", "#4a7a0c", "#8cc41c", "#ccf04a", "#f4ffa4", "#ffffff")
STONE = ramp("#2a2230", "#6a5a5c", "#a08c7c", "#ccb898", "#f0e2c0", "#fffbe8")


def _shot():
    return Figure(SHOT, SHOT)


# ---- his shots ----

def sky_fang(f):
    """One of his fangs, shed as he bites: a curved tusk, wind torn off it in ribbons."""
    g = _shot()
    g.halo(20, 15.5, 9, SKYGLOW, 80)
    for s, ln in ((-1, 15 + f * 2), (1, 19 - f * 2)):
        g.stroke([(19, 15.5 + s * 4), (12, 15.5 + s * (6 + f % 2)), (19 - ln, 15.5 + s * (3 + f))], SKYGLOW, 230)
        g.stroke([(17, 15.5 + s * 2), (10, 15.5 + s * 3), (17 - ln * .7, 15.5 + s * (5 - f))], "#ffffff", 170)
    g.part(g.poly([(9, 11), (15, 8.6), (23, 10), (31.4, 16.4), (22, 16.6), (15, 19.6), (9, 21), (11, 16)], smooth=True), IVORY, "round", bias=.4, gain=1.2)
    g.part(g.limb([(8, 11.6), (10.4, 16), (8, 20.6)], [3, 4.2, 3]), FLESH, "round", bias=.4)
    g.stroke([(14, 11), (21, 11.4), (27, 14)], "#ffffff")
    return g.image()


def plume_dart(f):
    """A plume shaken from his flank: crimson, gold down the quill, its barbs rippling."""
    g = _shot()
    b = (0, .8, -.8)[f]
    for s in (-1, 1):
        for k in range(4):
            x = 6 + k * 5.4
            g.part(g.poly([(x + 5, 16), (x + 1, 16 + s * (6.6 - k * .7 + b * (.5 if k % 2 else -.5))), (x - 4, 16 + s * (7 - k * .6)), (x - 1, 16)]), PLUME if k % 2 == 0 else PLUME_B, "bevel", bevel=1.8, shadow=False, bias=.5 if s < 0 else -.3)
    g.part(g.poly([(20, 12.4), (31.4, 16), (20, 19.6), (23, 16)]), GOLDEN, "round", bias=.5)
    g.stroke([(0, 15.5), (22, 15.5)], "#ffe07a", smooth=False)
    x = 4 + f * 6
    g.dots([(x, 15), (x + 1, 15), (x + 2, 15)], "#ffffff")
    return g.image()


def wind_scale(f):
    """A scale the size of a shield, spinning flat on the wind: jade, gold-edged."""
    g = _shot()
    g.halo(15.5, 15.5, 13, SKYGLOW, 60)
    a0 = f * 40
    pts = []
    for k in range(3):
        for (da, r) in ((0, 13), (34, 8.2), (76, 9.4)):
            a = math.radians(a0 + k * 120 + da)
            pts.append((16 + math.cos(a) * r, 16 + math.sin(a) * r))
    g.part(g.poly(pts, smooth=False), GOLDEN, "bevel", bevel=2, shadow=False)
    g.part(g.poly([(16 + (x - 16) * .74, 16 + (y - 16) * .74) for x, y in pts], smooth=False), JADE, "bevel", bevel=3, bias=.3, shadow=False)
    g.part(g.ell(16, 16, 3), VEIN, "round", bias=1.6, shadow=False)
    g.px(15, 15, "#ffffff")
    for k in range(3):
        a = math.radians(a0 + k * 120 - 30)
        g.stroke([(16 + math.cos(a - t) * 13.6, 16 + math.sin(a - t) * 13.6) for t in (0, .3, .6)], "#ffffff", 190)
    return g.image()


def swallowed_star(f):
    """The big one: a star he had swallowed, coughed back up, the teeth that held it still round it."""
    g = _shot()
    g.halo(17, 15.5, 14.5, SKYGLOW, 110)
    for k in range(3):
        y = 15.5 + (k - 1) * 5
        g.stroke([(13, y), (6, y + (k - 1) * 2 + (f - 1)), (0, y + (k - 1) * 3 - (f - 1) * 2)], ("#3cb4e4", "#ffffff", "#3cb4e4")[k])
    for k in range(9):
        a = math.radians(k * 40 + f * 13)
        q = a + math.pi / 2
        x, y = 18 + math.cos(a) * 12.6, 16 + math.sin(a) * 12.6
        g.part(g.poly([(x + math.cos(q) * 2.4, y + math.sin(q) * 2.4), (x - math.cos(a) * 7, y - math.sin(a) * 7), (x - math.cos(q) * 2.4, y - math.sin(q) * 2.4)]), IVORY if k % 3 else GOLDEN, "round", shadow=False, bias=.4)
    g.part(g.ell(18, 16, 7.4), SKY, "round", bias=.5, shadow=False)
    ln = (6.6, 7.6, 5.8)[f]
    for a in (0, 90, 180, 270):
        b = math.radians(a + 45)
        g.stroke([(18, 15.5), (18 + math.cos(b) * ln, 15.5 + math.sin(b) * ln)], "#ffffff", smooth=False)
    g.part(g.ell(18, 16, 3), ramp(*["#ffffff"] * 6), "flat", line=False, shadow=False)
    return g.image()


def acid_gob(f):
    """What he digests with: a gob of it, fuming, drops coming off behind."""
    g = _shot()
    g.halo(18, 15.5, 11, "#b8f03a", 80)
    w = (0, 1.2, -1)[f]
    g.part(g.poly([(3, 14 + w), (11, 10), (19, 7 - w * .5), (27, 10), (29.6, 16), (27, 22), (19, 25 + w * .5), (11, 21), (6, 19 - w), (9, 16.4)], smooth=True), ACID, "round", gain=1.2, bias=.1)
    for x, y, r in ((21, 13, 3), (16, 19, 2.2), (24, 19, 1.8)):
        g.part(g.ell(x + (f - 1) * .7, y, r), ACID, "round", bias=2, shadow=False)
        g.px(x - 1, y - 1, "#ffffff")
    for x, y, r in ((3 + f, 9, 1.8), (6 - f, 24, 1.6), (1.5 + f, 17, 1.2)):
        g.part(g.ell(x, y, r), ACID, "round", bias=1, shadow=False)
    return g.image()


def blood_pearl(f):
    """Thrown off by the heart as it beats: a bead of dark blood, a ring of light round it that
    swells and fades."""
    g = _shot()
    r = (10, 12, 14)[f]
    for k in range(28):
        a = 2 * math.pi * k / 28
        g.px(15.5 + math.cos(a) * r, 15.5 + math.sin(a) * r, "#ff8f86", (230, 170, 100)[f])
    g.part(g.ell(16, 16, 7.6), FLESH, "round", gain=1.25, bias=.2)
    g.part(g.ell(17.6, 18, 3.4), VEIN, "round", line=False, shadow=False, bias=1.6)
    g.dots([(13, 12), (12, 13), (13, 13), (14, 12)], "#ffffff")
    return g.image()


def coil_shock(f):
    """Thrown up where he crashes into the floor: a wedge of broken stone riding a front of wind."""
    g = _shot()
    outer, cut = g.ell(13, 16, 15.6, 15), g.ell(7, 16, 15.4, 16.8)
    g.part(outer - cut, SKY, "round", bias=.4)
    for k, (x, y, r, a) in enumerate(((17, 9, 4.6, 20), (20.6, 16, 5.4, 70), (16.6, 23, 4.4, 120), (10, 13, 3.2, 40), (9, 20, 2.8, 10))):
        t = math.radians(a + f * 26 * (1 if k % 2 else -1))
        g.part(g.poly([(x + math.cos(t + q) * r * m, y + math.sin(t + q) * r * m) for q, m in ((0, 1), (1.1, .8), (2.2, 1), (3.6, .85), (4.9, 1))]), STONE if k % 2 == 0 else JADE, "bevel", bevel=1.8)
    return g.image()


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it)"""
    return {
        "Sky Fang": ([sky_fang(f) for f in range(FRAMES)], .07, 3),
        "Plume Dart": ([plume_dart(f) for f in range(FRAMES)], .06, 2),
        "Wind Scale": ([wind_scale(f) for f in range(FRAMES)], .06, 0),
        "Swallowed Star": ([swallowed_star(f) for f in range(FRAMES)], .07, 4),
        "Acid Gob": ([acid_gob(f) for f in range(FRAMES)], .1, 0),
        "Blood Pearl": ([blood_pearl(f) for f in range(FRAMES)], .1, 0),
        "Coil Shock": ([coil_shock(f) for f in range(FRAMES)], .07, 2),
    }


# ---- his body ----

def _scaled(g, cy, half, x0=0, x1=BODY):
    """Scales over a length of him, laid towards his tail: `half`(x) is how wide he is there."""
    ln, wd = 8, 7
    for y in range(BODY):
        for x in range(x0, x1):
            if abs(y + .5 - cy) > half(x) - 1.2:
                continue
            col = int((x + 40) // ln)
            row = (y + .5 - cy) / wd + (.5 if col % 2 else 0)
            u, v = (x + 40) % ln, (row - math.floor(row)) * 2 - 1
            edge = u - v * v * 4.6  # each scale's end is round, towards the tail
            if -.9 <= edge < .4:
                g.tone(x, y, -1)
            elif .4 <= edge < 1.4 and v < .25:
                g.tone(x, y, 1)


def _rounded(img, back=5.5, front=5.5, cy=24, half=12):
    """Its ends rounded off, so piece laps piece without a corner showing: only his body, its middle
    `half` rows either way."""
    p = img.load()
    for y in range(img.size[1]):
        k = min(1.0, abs(y + .5 - cy) / half) ** 2
        for x in range(img.size[0]):
            if abs(y + .5 - cy) <= half + 1.5 and (back and x < back * k or front and x > img.size[0] - 1 - front * k):
                p[x, y] = (0, 0, 0, 0)
    return img


def coil(f, look=0):
    """A length of him from above. look: 0 whole; 1 gorged, with a slice of the floor in his belly,
    its light coming out between the scales; 2 burst open, healing."""
    g = Figure(BODY, BODY)
    cy, sw = 24, (0, 3.4, -2.8)[f]
    fat = {0: 0, 1: 4.6 + f * .5, 2: -1.4}[look]
    half = lambda x: 11.6 + fat * math.sin(math.pi * min(1, max(0, x / 47))) ** .8
    # fins of feathers off both flanks, beating in turn down his length
    for s in (-1, 1):
        for k, (x, ln, w, mat) in enumerate(((17, 19, 7, PLUME_B), (27, 21, 7.6, PLUME), (37, 17, 6.6, PLUME_B))):
            plume(g, x, cy + s * (7 + fat * .8), 180 - s * (47 - k * 7 + sw * (2.2 if k != 1 else -1.6)), ln, w, mat, "#ffe49a" if mat is PLUME else "#ffb0a0")
    # (drawn past both ends of the cell, so the light runs along him and not round each piece)
    xs = list(range(-14, 63, 4))
    body = g.poly([(x, cy - half(x)) for x in xs] + [(x, cy + half(x)) for x in reversed(xs)])
    g.part(body, JADE if look != 2 else JADE_DEEP, "round", gain=1.15)
    _scaled(g, cy, half)
    if look == 1:
        # the floor he ate, blazing through him
        for (x, y, ln, tilt) in ((12, -7, 6, 24), (24, 8, 8, -16), (34, -7, 6, -30), (16, 10, 5, 40), (35, 7, 6, 26), (24, -11, 6, 4)):
            t = math.radians(tilt)
            q = [(x - math.cos(t) * ln, cy + y - math.sin(t) * ln * .7), (x, cy + y + 1.4), (x + math.cos(t) * ln, cy + y + math.sin(t) * ln * .7)]
            g.stroke([(u, v + 1) for u, v in q], "#ff9a2a", smooth=False)
            g.stroke([(u, v - 1) for u, v in q], "#ffd23a", (120, 180, 230)[f], smooth=False)
            g.stroke(q, "#fffbd0", smooth=False)
    if look == 2:
        g.part(g.ell(24, cy, 14, 8.4), MAW, "flat", bias=-.6)
        g.part(g.ell(24, cy, 10, 5), FLESH, "flat", bias=-.6, shadow=False, line=False)
        for x in (15, 21, 27, 33):
            for s in (-1, 1):
                g.part(g.limb([(x, cy + s * 9), (x + 1.4, cy + s)], [2.8, 1], smooth=False), IVORY, "round", shadow=False)
    else:
        # plates of gold down his back, a spine on each
        for x in (8, 24, 40):
            w = 5.6 + fat * .3
            g.part(g.poly([(x - 7, cy), (x, cy - w), (x + 7, cy), (x, cy + w)]), GOLDEN, "bevel", bevel=2)
            g.part(g.limb([(x + 3, cy), (x - 6, cy)], [3.2, 1], smooth=False), IVORY, "round", shadow=False, bias=.5)
    return _rounded(g.image())


def tail(f):
    """The end of him: a taper, and a fan of plumes that sweeps."""
    g = Figure(BODY, BODY)
    cy, sw = 24, (0, 6, -6)[f]
    for rank, (ln, w, mat, tip) in enumerate(((25, 7.4, PLUME_B, "#ffb0a0"), (19, 6.4, PLUME, "#ffe49a"))):
        for k in range(-2, 3):
            plume(g, 25, cy + k * 1.6, 180 - k * (17 + rank * 5) + sw, ln - abs(k) * 2, w, mat, tip)
    half = lambda x: 2.4 + max(0, x - 20) * .335
    xs = list(range(20, 63, 3))
    g.part(g.poly([(x, cy - half(x)) for x in xs] + [(x, cy + half(x)) for x in reversed(xs)]), JADE, "round", gain=1.15)
    _scaled(g, cy, half, 21)
    for x, w in ((42, 4.4), (34, 3.6), (27, 2.6)):
        g.part(g.poly([(x - 4.4, cy), (x, cy - w), (x + 4.4, cy), (x, cy + w)]), GOLDEN, "bevel", bevel=1.6)
    g.dots([(22, cy)], SKYGLOW)
    return _rounded(g.image(), back=0)


# ---- what lives on him ----

def skymite(f, leap=False):
    """The lice of a god: a gold-shelled mite with a round mouth of its own, hung off four wings."""
    g = Figure(40, 40)
    up = (0, -2, 1)[f] if not leap else -3
    cy = 21 + up
    g.shadow_on_floor(20, 37, 8, 2, 90)
    beat = ((-34, -4), (-52, 18), (-14, -24))[f] if not leap else (-60, -30)
    glass = ramp("#1c6ea8", "#3cb4e4", "#7adcf4", "#c4f6ff", "#ffffff", "#ffffff")
    for s in (-1, 1):
        for a, ln in zip(beat, (15, 11)):
            t = math.radians(a)
            x, y = 20 + s * 5, cy - 4
            ex, ey = x + s * math.cos(t) * ln, y + math.sin(t) * ln
            g.part(g.limb([(x, y), ((x + ex) / 2, (y + ey) / 2 - 1.4), (ex, ey)], [2, 7, 3.4]), glass, "bevel", bevel=2, shadow=False, bias=.3 if s < 0 else -.4)
            g.stroke([(x, y), (ex, ey)], "#ffffff", 160, smooth=False)
    for s in (-1, 1):
        for k in range(3):
            g.part(g.limb([(20 + s * 4, cy + 3 + k * 2), (20 + s * (10 + k), cy + 6 + k * 2), (20 + s * (9 + k), cy + 11 + k)], [2, 1.8, 1]), GOLDEN, "round", shadow=False, bias=-.8)
    g.part(g.poly([(12, cy - 3), (15, cy - 9), (20, cy - 11), (25, cy - 9), (28, cy - 3), (27, cy + 7), (20, cy + 12), (13, cy + 7)], smooth=True), GOLDEN, "round", gain=1.2)
    for y in (-5, 0):
        g.crease([(13, cy + y + 1), (20, cy + y - 1), (27, cy + y + 1)], -2)
    r = 5.4 if not leap else 6.6
    g.part(g.ell(20, cy + 5, r, r * .94), MAW, "flat", bias=-1)
    for k in range(8):
        a = math.radians(k * 45 + f * 15)
        q = a + math.pi / 2
        x, y = 20 + math.cos(a) * r, cy + 5 + math.sin(a) * r * .94
        g.part(g.poly([(x + math.cos(q) * 1.2, y + math.sin(q) * 1.2), (x - math.cos(a) * 3, y - math.sin(a) * 3), (x - math.cos(q) * 1.2, y - math.sin(q) * 1.2)]), IVORY, "flat", bias=1, shadow=False, line=False)
    for s in (-1, 1):
        g.part(g.ell(20 + s * 5.4, cy - 4.6, 2.6), ramp("#3a0a10", "#a01c2c", "#ff5a4a", "#ffc0a0", "#ffffff", "#ffffff"), "round", bias=.6)
        g.px(19.5 + s * 5.4, cy - 5.6, "#ffffff")
    return g.image()


def artery(f, reach=False):
    """One of the vessels that feed his heart, rooted in the floor of him, a valve like a mouth on
    top, the light he drinks going up it in pulses."""
    g = Figure(48, 48)
    k = (0, 1, 2)[f]
    g.shadow_on_floor(24, 45, 15, 2.6, 100)
    for (x0, x1, y1) in ((20, 7, 43), (28, 41, 43), (22, 15, 46), (27, 34, 46)):
        g.part(g.limb([(24, 34), ((x0 + x1) / 2, 38), (x1, y1)], [9, 6, 2]), FLESH_B, "round")
    g.part(g.limb([(24, 42), (21.6, 31), (26, 21), (24, 13)], [15, 13, 12, 13]), VEIN, "round", gain=1.2, bias=-.2)
    for y, x in ((37, 23), (30, 22.4), (23, 25)):
        g.crease([(x - 6, y), (x, y + 2), (x + 6, y)], -1)
    y = 38 - k * 9
    g.halo(24, y, 8, SKYGLOW, 170)
    g.part(g.ell(24 + (0, -1, 1)[k], y, 4.4, 3), VEIN, "flat", bias=2.6, line=False, shadow=False)
    for s in (-1, 1):
        g.stroke([(24 + s * 6, 42), (24 + s * 5 - 2, 32), (24 + s * 6 + 1, 22), (24 + s * 6, 14)], "#ff8f86")
    # the valve
    o = 1.6 if reach else (0, .6, 1.1)[f]
    g.part(g.ell(24, 11, 10.4, 6.6 + o * .4), FLESH, "round", gain=1.2)
    g.part(g.ell(24, 11.4, 6.4 + o, 3 + o), MAW, "flat", bias=-2)
    for j in range(6):
        a = math.radians(j * 60 + 30)
        g.part(g.poly([(24 + math.cos(a + .2) * 7, 11.4 + math.sin(a + .2) * 4), (24 + math.cos(a) * 3.4, 11.4 + math.sin(a) * 1.8), (24 + math.cos(a - .2) * 7, 11.4 + math.sin(a - .2) * 4)]), IVORY, "flat", bias=.8, shadow=False, line=False)
    g.stroke([(17, 7), (21, 5.4), (26, 5.2)], "#fff4ec")
    return g.image()


def totem(f):
    """What is left of whoever built here: his own head in stone, moss on it, a flame in its jaws."""
    g = Figure(32, 48)
    g.shadow_on_floor(16, 45, 12, 2.4, 100)
    g.part(g.poly([(5, 38), (27, 38), (29, 46), (3, 46)]), STONE, "bevel", bevel=2)
    g.part(g.poly([(8, 20), (24, 20), (25, 39), (7, 39)]), STONE, "bevel", bevel=3)
    for y in (25, 31):
        g.crease([(8, y), (24, y)], -2, smooth=False)
    for k in range(4):
        g.part(g.poly([(9 + k * 4, 35), (11 + k * 4, 32), (13 + k * 4, 35), (11 + k * 4, 38)]), JADE, "bevel", bevel=1, shadow=False)
    for s in (-1, 1):
        g.part(g.limb([(16 + s * 7, 10), (16 + s * 12, 6), (16 + s * 13, 0)], [4.4, 3.4, 1]), IVORY, "round", bias=-.4)
    g.part(g.poly([(6, 9), (11, 4), (21, 4), (26, 9), (26, 20), (21, 25), (11, 25), (6, 20)]), STONE, "bevel", bevel=3, bias=.2)
    g.part(g.poly([(13, 3), (16, 0), (19, 3), (16, 9)]), GOLDEN, "bevel", bevel=1.4)
    g.part(g.poly([(9, 15), (23, 15), (21, 23), (11, 23)]), MAW, "flat", bias=-2)
    for x in (10.6, 14, 18, 21.4):
        g.part(g.poly([(x - 1.4, 15), (x, 18.6), (x + 1.4, 15)]), IVORY, "flat", bias=.6, shadow=False, line=False)
    h = (0, 1.4, .6)[f]
    g.halo(15.5, 20, 8, SKYGLOW, 120)
    g.part(g.poly([(12.6, 23), (13, 20), (15 - h, 17 - h), (17, 19), (18.6 + h * .4, 17.4), (19.4, 23)], smooth=True), VEIN, "flat", bias=2.2, shadow=False, line=False)
    for s in (-1, 1):
        g.dots([(15.5 + s * 5, 11), (15.5 + s * 4, 11), (15.5 + s * 5, 12)], EYE)
        g.halo(15.5 + s * 4.6, 11, 3, EYE, 100)
    g.dots([(7, 28), (8, 29), (8, 28), (23, 22), (24, 23), (24, 36), (6, 44), (7, 44), (8, 45)], "#24a68e")
    return g.image()


def _in48(img):
    """In the middle of a 48x48 cell, on its foot."""
    out = Image.new("RGBA", (48, 48))
    out.paste(img, ((48 - img.width) // 2, 48 - img.height))
    return out


def mite48(f, leap=False):
    return _in48(skymite(f, leap))


def totem48(f):
    return _in48(totem(f))


def fang_icon():
    """Ouroveth's Fang, the white bag (16x16): a tusk capped in gold, a jade ribbon wound about it
    and a drop of his light at the point."""
    g = Figure(16, 16)
    g.part(g.poly([(1.4, 9.6), (6.4, 14.8), (11.6, 11.4), (14.4, 6), (15.4, .4), (11, 4), (6.6, 6)], smooth=True), IVORY, "round", bias=.5)
    g.part(g.poly([(.2, 10), (3, 8), (8.2, 13.4), (6, 16), (3, 15.4)], smooth=True), GOLDEN, "round")
    g.part(g.limb([(7, 5.4), (10.8, 11.6)], 2.2, smooth=False), JADE, "round", shadow=False)
    g.part(g.limb([(10.6, 3.6), (13.4, 7.6)], 1.8, smooth=False), JADE, "round", shadow=False)
    g.dots([(3, 11), (4, 13)], SKYGLOW)
    g.dots([(14, 1), (15, 0)], "#ffffff")
    return g.image()


# ---- the floors ----

def _relief(out, lift, by=26):
    """Cut a raised pattern into a picture of stone: lit at its upper left, dark at its lower right."""
    lit = lift - np.roll(lift, (1, 1), (0, 1))
    out += (lit * by * 2.2)[..., None] + (lift * by * .35)[..., None]
    return out


def stone():
    """Sun-bleached flags over the clouds, a serpent biting its tail carved over each four."""
    n = TILE * SPAN
    out = _stone(81, [(0, 0, 32, 32), (32, 0, 32, 32), (0, 32, 32, 32), (32, 32, 32, 32)], [rgb(c) for c in ("#94806c", "#b09a80", "#ccb898", "#dfceaf", "#efe2c8")], "#5a4a44")
    lift = np.zeros((n, n))
    for y in range(n):
        for x in range(n):
            dx, dy = x - 31.5, y - 31.5
            r, a = math.hypot(dx, dy), math.atan2(dy, dx)
            w = 4.4 - 2.6 * ((a + math.pi) / (2 * math.pi))
            if abs(r - 22) <= w and not (-3.1 < a < -2.9):
                lift[y, x] = .7 + .3 * (int((a + math.pi) * 12) % 2)
            if math.hypot(dx + 22, dy - 4) < 5.4:
                lift[y, x] = 1
            if r < 5.5 and (abs(dx) + abs(dy)) < 7:
                lift[y, x] = .8
    out = _relief(out, lift)
    for (x, y) in ((9, 33), (10, 33)):
        out[y, x] = rgb("#24a68e")
    return _cut(out)


def rim():
    """The edge: a wall of jade scales in gold beading."""
    return _cut(_scales(82, ("#0a3a3c", "#126a64", "#24a68e", "#6ee4bc"), "#c07e1c", "#ffe888"))


def _scales(seed, cols, edge, hi, size=16):
    n = TILE * SPAN
    rnd = np.random.default_rng(seed)
    out = np.zeros((n, n, 3))
    tone = rnd.random((n // 8 + 1, n // size + 1))
    c = [np.array(rgb(q), float) for q in cols]
    for y in range(n):
        for x in range(n):
            # the scale lying uppermost here: rows lap downwards, half a scale over each time
            best = None
            for row in range(y // 8 - 2, y // 8 + 1):
                off = (row % 2) * size / 2
                cx = (math.floor((x - off) / size) + .5) * size + off
                d = math.hypot((x + .5 - cx) / (size / 2), (y + .5 - row * 8) / 14)
                if y >= row * 8 and d <= 1:
                    best = (row, cx, d)
            if best is None:
                best = (y // 8 - 2, x, .5)
            row, cx, d = best
            t = tone[row % (n // 8), int(cx // size) % (n // size)]
            if d > .9:
                q = np.array(rgb(edge), float)
            elif d > .78 and x < cx:
                q = np.array(rgb(hi), float)
            else:
                k = 1.2 + t * .8 + (cx - x) / size * 1.4 - (y - row * 8) / 14 * .8
                q = c[int(min(len(c) - 1, max(0, round(k))))]
            out[y, x] = q
    return out


def scale():
    """The coil that runs through the floor: dark jade scales, the light catching few of them."""
    return _cut(_scales(83, ("#062426", "#0a3a3c", "#0f5450", "#1c8474"), "#04181a", "#38ac90"))


def fang_mark():
    """Where he is about to come down: the stone gone blood-red, bitten through with light."""
    out, v = _liquid(84, ("#4a0614", "#8a1024", "#c42c30", "#f05a3c", "#ff9c5e", "#ffe0a0"), k=9, base=1.7)
    n = 64
    for y in range(n):
        for x in range(n):
            u, w = x % 32, (y + (x // 32) * 16) % 32
            t = (u % 8 - 4) / 4
            if w < 12 * (1 - abs(t)) or 31 - w < 5 * (1 - abs(t)):
                out[y, x] = rgb("#fff0c4" if abs(t) < .55 else "#ffb45a")
    return _cut(out)


def flesh():
    """Down his throat: folds of wet muscle."""
    n = 64
    out, v = _liquid(85, ("#2c0818", "#54102a", "#7c1a38", "#a62c48", "#d04c5e", "#ff9a90"), stretch=(2, 6), k=9, base=1.9)
    w = ndimage.gaussian_filter(np.random.default_rng(9).random((n, n)), 5, mode="wrap")
    w = (w - w.mean()) / w.std() * 2.2
    for y in range(n):
        for x in range(n):
            q = (y + w[y, x]) % 16
            if q < 1.2:
                out[y, x] = rgb("#22061a")
            elif q < 2.6:
                out[y, x] = out[y, x] * .5 + np.array(rgb("#ff8f86"), float) * .5
            elif q > 14.4:
                out[y, x] = out[y, x] * .72
    return _cut(out)


def rib():
    """The rings of gristle that hold it open."""
    n = 64
    out, v = _liquid(86, ("#6a4a44", "#9a7a66", "#c4a68a", "#e4ceae", "#fff2d8"), k=7, base=2)
    for y in range(n):
        for x in range(n):
            q = y % 16
            if q in (0, 15):
                out[y, x] = rgb("#3a1424")
            elif q in (1, 2):
                out[y, x] = np.minimum(255, out[y, x] * 1.12)
            elif q in (13, 14):
                out[y, x] = out[y, x] * .7
            if (x + (y // 16) * 11) % 32 < 1:
                out[y, x] = out[y, x] * .6
    return _cut(out)


def acid():
    """A tide of it."""
    out, v = _liquid(87, ("#3a6008", "#68a010", "#a0d424", "#d0f454", "#f6ffb0", "#ffffff"), k=11, base=1.6)
    rnd = random.Random(11)
    for _ in range(12):
        x, y, r = rnd.randrange(64), rnd.randrange(64), rnd.choice((2, 3, 3, 4))
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                d = math.hypot(dx, dy)
                if d <= r + .2:
                    out[(y + dy) % 64, (x + dx) % 64] = rgb("#ffffff" if dx + dy < -r * .7 and d > r - 1.4 else "#4a7a0c" if d > r - .8 else "#c4ec48")
    return _cut(out)


def froth():
    """Where the next tide will run: the flesh sweating, beads of acid coming up through it."""
    out, v = _liquid(88, ("#4a1c1a", "#6e3a20", "#94602a", "#b89238"), k=8, base=1.3)
    rnd = random.Random(12)
    for _ in range(46):
        x, y, r = rnd.randrange(64), rnd.randrange(64), rnd.choice((1, 1, 2, 2, 3))
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                if math.hypot(dx, dy) <= r + .3:
                    out[(y + dy) % 64, (x + dx) % 64] = rgb("#f6ffb0" if dx + dy < 0 else "#a0d424")
    return _cut(out)


def tiles():
    """ground name -> its picture's tiles, row by row"""
    return {"Coil Stone": stone(), "Coil Rim": rim(), "Coil Scale": scale(), "Fang Mark": fang_mark(), "Throat Flesh": flesh(),
            "Throat Rib": rib(), "Stomach Acid": acid(), "Acid Froth": froth()}


def kit_rows():
    """Everything else, for a look at it."""
    return [[coil(f, k) for f in range(3)] for k in range(3)] + [[tail(f) for f in range(3)], [skymite(f) for f in range(3)] + [skymite(0, True)], [artery(f) for f in range(3)] + [artery(0, True)], [totem(f) for f in range(3)] + [fang_icon()]]
