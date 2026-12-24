"""Floor VII, the Lightless Gallery, apart from its champion (upper.py's Nocthul): his shots, the
unfinished portraits, the inklings, the scenery and the floor. As stormspire.py: shots 32x32 pointing
right, floors one picture over several tiles.

Everything of his is made of paint: the lash a stroke laid by a loaded brush, the blots wet and
heavy, the pigments three pure colours turning over each other, the palette knives plain steel, the
master's stroke a whole brush head with every colour on it."""
import math
import random

import numpy as np
from scipy import ndimage

from crucible.forge import Figure, mix, ramp, rgb
from crucible.stormspire import FRAMES, SPAN, TILE, _brick, _cut
from crucible.upper import GILT, INK, MASK, PAINTS, VOID, WOOD

SHOT = 32
CYAN, VIOLET = "#7af0ff", "#8a5cff"
MARBLE = ramp("#4a4458", "#8c8698", "#c2bcc8", "#e6e0e4", "#fbf8f6", "#ffffff")
STEEL = ramp("#1a2030", "#4a5670", "#8494b0", "#c0cce0", "#ffffff", "#ffffff")


def _shot():
    return Figure(SHOT, SHOT)


def _paint(c):
    return ramp(mix(c, "#000000", .8), mix(c, "#000000", .5), mix(c, "#000000", .15), c, mix(c, "#ffffff", .55), "#ffffff")


def _wet(im, edge, glow):
    """A bright wet edge round a dark shot, and a softer one round that: it has to show on ink."""
    im = im.convert("RGBA")
    w, h = im.size
    src = im.load()
    solid = {(x, y) for x in range(w) for y in range(h) if src[x, y][3] > 200}
    near = lambda s: {(x + a, y + b) for x, y in s for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x + a < w and 0 <= y + b < h} - s
    first = near(solid)
    for q in near(solid | first) - solid:
        src[q] = (*rgb(glow), 170)
    for q in first:
        src[q] = (*rgb(edge), 255)
    return im


def ink_lash(f):
    """One stroke of a loaded brush: blunt and wet in front, breaking into dry bristles behind."""
    g = _shot()
    g.halo(20, 15.5, 10, VIOLET, 70)
    b = (0, 1.4, -1.2)[f]
    for k, (y, x0, w) in enumerate(((10.4, 6, 1.7), (13.2, 1, 2.2), (18.6, 0, 2.4), (21.4, 5, 1.8), (16, 3, 1.4))):
        g.part(g.limb([(x0 + (k * 2 + f) % 3, y + b * (.4 if k % 2 else -.4)), (12, y * .8 + 3.2), (20, 16)], [.8, w, 3]), INK, "round", line=False, shadow=False, bias=.2)
    g.part(g.poly([(12, 11.4), (19, 9.6 + b * .3), (27, 12.4), (31, 16), (27, 19.6), (19, 22.4 + b * .3), (12, 20.6), (15.6, 16)], smooth=True), INK, "round", bias=.5, gain=1.3)
    g.stroke([(15, 12.8), (21, 11.6), (27, 14)], CYAN, smooth=True)
    g.stroke([(4, 13 + b * .3), (10, 13.4), (14, 13)], "#4c5a96", smooth=False)
    g.dots([(28, 15), (27, 15)], "#ffffff")
    for k in range(3):
        g.px(2 + (k * 9 + f * 4) % 14, 7 + k * 8, "#4c5a96")
    return _wet(g.image(), CYAN, VIOLET)


def blot(f):
    """A heavy drop of living ink, wobbling, a glint like an eye turning in it."""
    g = _shot()
    g.halo(15.5, 15.5, 14.5, VIOLET, 60)
    pts = []
    for k in range(10):
        a = 2 * math.pi * k / 10
        r = 9.4 + (1.6 if (k + f) % 3 == 0 else -.5)
        pts.append((16 + math.cos(a) * r, 16 + math.sin(a) * r))
    g.part(g.poly(pts, smooth=True), INK, "round", bias=.35, gain=1.25)
    for k in range(4):
        a = math.radians(k * 90 + 25 + f * 24)
        g.part(g.ell(16 + math.cos(a) * 12.6, 16 + math.sin(a) * 12.6, 1.6 - .2 * (k % 2)), INK, "round", bias=.9)
    # the light on it, and the eye
    g.stroke([(9.6, 13), (11.4, 10), (14.4, 8.6)], "#d8fbff")
    g.stroke([(22, 21), (19, 23)], VIOLET, smooth=False)
    ex = (15, 16.6, 18)[f]
    g.part(g.ell(ex, 16.6, 3.6, 2.6), MASK, "flat", shadow=False, bias=1)
    g.dots([(ex, 15.6), (ex, 16.6), (ex, 17.6)], "#0a0612")
    g.px(ex + 1, 16, CYAN)
    return _wet(g.image(), "#c9b4ff", VIOLET)


def pigment(f):
    """Three drops of pure colour chasing each other round a white heart."""
    g = _shot()
    for k, c in enumerate((PAINTS[0], PAINTS[2], PAINTS[1])):
        a = math.radians(k * 120 + f * 40)
        x, y = 16 + math.cos(a) * 6, 16 + math.sin(a) * 6
        g.halo(x - .5, y - .5, 5.5, c, 90)
        t = a - 1.15
        g.part(g.limb([(16 + math.cos(t) * 10, 16 + math.sin(t) * 10), (16 + math.cos(a - .5) * 7.4, 16 + math.sin(a - .5) * 7.4), (x, y)], [.8, 3, 5.8]), _paint(c), "round", shadow=False)
        g.px(x - 1.6, y - 1.6, "#ffffff")
    g.part(g.ell(16, 16, 2.4), MASK, "round", line=False, shadow=False, bias=2)
    return g.image()


def palette_knife(f):
    """A painter's knife thrown point first: a long leaf of steel on a cranked neck, wet colour along
    its edge."""
    g = _shot()
    c = (PAINTS[0], PAINTS[1], PAINTS[2])[f]
    g.part(g.limb([(0, 16), (7, 16)], [3.4, 3.0], smooth=False), WOOD, "round")
    g.part(g.limb([(7, 16), (9, 16)], 3.6, smooth=False), GILT, "round")
    g.part(g.limb([(9, 16), (11.6, 14), (14, 15)], 1.8), STEEL, "round")
    g.part(g.poly([(13, 13), (19, 11.4), (31.6, 16), (19, 20.6), (13, 18.6)]), STEEL, "bevel", bevel=2.4, bias=.5)
    g.stroke([(15, 15), (28, 15.4)], "#ffffff", smooth=False)
    g.part(g.poly([(14, 17.6), (20, 18), (30, 16.4), (20, 21.6), (17, 23.6 + f % 2), (14, 20.4)]), _paint(c), "round", shadow=False)
    return g.image()


def masters_stroke(f):
    """The big one: the head of his great brush itself, every colour on it, dragging a wake."""
    g = _shot()
    g.halo(20, 15.5, 12, "#ffffff", 60)
    b = (0, 1, -1)[f]
    for k, c in enumerate((PAINTS[0], PAINTS[1], PAINTS[2], PAINTS[3])):
        y = 7.6 + k * 5.4
        g.part(g.limb([(0 + (k + f) % 3, y + b * (1 if k % 2 else -1)), (8, 16 + (y - 16) * .9), (16, 16 + (y - 16) * .55)], [1, 3.4, 4.4]), _paint(c), "round", line=False, shadow=False)
        g.px(2 + (k * 5 + f * 3) % 6, y - 1, "#ffffff")
    g.part(g.poly([(12, 10), (18, 6.8), (25, 9.6), (32, 16), (25, 22.4), (18, 25.2), (12, 22), (15, 16)], smooth=True), INK, "round", bias=.4, gain=1.3)
    for k, c in enumerate((PAINTS[0], PAINTS[1], PAINTS[2], PAINTS[3])):
        y = 11.4 + k * 3
        g.stroke([(15, y), (21, 15.5 + (y - 15.5) * .8), (27, 15.5 + (y - 15.5) * .3)], c)
    g.stroke([(18, 9.4), (24, 11.4), (29, 15)], CYAN)
    g.dots([(29, 15), (30, 15), (28, 15)], "#ffffff")
    return g.image()


def gilt_shard(f):
    """A splinter of his frame, turning as it flies, its carving bright."""
    g = _shot()
    g.halo(15.5, 15.5, 8, PAINTS[1], 80)
    t = math.radians(f * 30)

    def at(u, v):
        return (16 + math.cos(t) * u - math.sin(t) * v, 16 + math.sin(t) * u + math.cos(t) * v)
    g.part(g.poly([at(11, 0), at(4, -5), at(-3, -4), at(-10, -6), at(-7, 0), at(-9, 5), at(0, 4), at(5, 5)]), GILT, "bevel", bevel=2.6, bias=.2)
    g.stroke([at(-6, -3), at(2, -1.6), at(8, 0)], "#fffbe0", smooth=False)
    g.crease([at(-6, 2), at(4, 2)], -1, smooth=False)
    return g.image()


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it)"""
    return {
        "Ink Lash": ([ink_lash(f) for f in range(FRAMES)], .07, 3),
        "Living Blot": ([blot(f) for f in range(FRAMES)], .12, 0),
        "Pure Pigment": ([pigment(f) for f in range(FRAMES)], .07, 0),
        "Palette Knife": ([palette_knife(f) for f in range(FRAMES)], .12, 2),
        "Master's Stroke": ([masters_stroke(f) for f in range(FRAMES)], .06, 5),
        "Gilt Splinter": ([gilt_shard(f) for f in range(FRAMES)], .06, 2),
    }


# ---- the portraits ----

def portrait(f, stage):
    """A canvas on an easel in a gilded frame (48x48): bare but for a sketch, half painted, all but
    done, its eyes alight; and wiped clean, shining (stage 3)."""
    g = Figure(48, 48)
    g.shadow_on_floor(24, 45.5, 15, 2.2, 100)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 7, 30), (24 + d * 13, 46)], 2.4, smooth=False), WOOD, "round", bias=-.3)
    g.part(g.limb([(24, 32), (24, 44)], 2.2, smooth=False), WOOD, "round", bias=-.8)
    linen = ramp("#5a4c44", "#a89684", "#d8c8b0", "#f0e6d2", "#fffaf0", "#ffffff")
    canvas = g.poly([(12, 6), (36, 6), (36, 37), (12, 37)])
    if stage == 3:
        g.part(canvas, ramp("#c89028", "#ffd860", "#fff0a8", "#fffbe6", "#ffffff", "#ffffff"), "flat", bias=1.2)
        for k in range(6):
            a = math.radians(k * 60 + f * 20)
            g.stroke([(24 + math.cos(a) * 3, 21 + math.sin(a) * 3), (24 + math.cos(a) * (10 + f % 2 * 2), 21 + math.sin(a) * (10 + f % 2 * 2))], "#ffd860", 200, smooth=False)
        g.part(g.ell(24, 21.5, 3.4), ramp("#ffd860", "#fff0a8", "#ffffff", "#ffffff", "#ffffff", "#ffffff"), "round", line=False, shadow=False, bias=1)
    else:
        g.part(canvas, linen if stage == 0 else VOID, "flat", bias=0 if stage == 0 else -1)
        if stage == 0:
            # charcoal: a head and shoulders, no face yet
            c = "#6a5c60"
            g.stroke([(17, 34), (18, 28), (22, 25), (20, 19), (21, 13), (25, 11), (28, 14), (28, 20), (26, 25), (30, 28), (31, 34)], c)
            g.stroke([(24, 11), (24, 24)], c, 120, smooth=False)
            g.stroke([(20, 17), (28, 17)], c, 120, smooth=False)
        else:
            g.part(g.poly([(14, 37), (16, 29), (22, 25), (26, 25), (32, 29), (34, 37)]), INK, "round", bias=.3)
            for d in (-1, 1):
                g.part(g.limb([(24 + d * 3, 12), (24 + d * 7, 17), (24 + d * 6.6, 25)], [4, 3, .8]), INK, "round", bias=.1)
            g.part(g.poly([(20, 14), (24, 9.6), (28, 14), (27, 21), (24, 26), (21, 21)]), MASK if stage == 2 else ramp("#2a2438", "#5a5268", "#8a8098", "#b0a6b4", "#c8bcc4", "#efe6e0"), "bevel", bevel=2, bias=.5)
            if stage == 2:
                for d in (0, 1):
                    x = 21.6 + d * 3.6
                    g.dots([(x, 17), (x + 1, 17), (x, 18), (x + 1, 18)], "#0a0612")
                    g.px(x + (f % 2), 17, "#ff3d6e")
                    g.halo(x + .5, 17, 3, "#ff3d6e", 90)
                g.stroke([(22, 22), (24, 23), (26, 22)], "#0a0612")
                # reaching out of it
                g.part(g.limb([(30, 32), (35, 34 - f % 2), (39, 31 - f % 2)], [3, 2.6, 2]), INK, "round", bias=.5)
                for k in range(3):
                    g.part(g.limb([(39, 31 - f % 2), (41.6, 28.6 + k * 2.4 - f % 2)], [1.6, .8]), INK, "round", shadow=False, bias=.8)
            else:
                g.stroke([(15, 30 + f), (15, 34)], "#4c5a96", smooth=False)
    frame = g.poly([(8, 2.6), (40, 2.6), (40, 40.6), (8, 40.6)]) - canvas
    g.part(frame, GILT, "bevel", bevel=2.2, bias=.3 if stage == 3 else 0)
    for (x, y) in ((9.6, 4), (38.4, 4), (9.6, 39), (38.4, 39)):
        g.part(g.ell(x, y, 2.8), GILT, "round", bias=.3)
    for x in (24,):
        g.part(g.poly([(19, 3.4), (24, -.4), (29, 3.4), (24, 6)]), GILT, "round", bias=.3)
    if stage in (1, 2):
        for k, x in enumerate((13, 22, 33)):
            ln = 2 + (f + k) % 3 + stage
            g.part(g.limb([(x, 38), (x, 38 + ln)], [2, 1.2], smooth=False), INK, "round", line=False, shadow=False)
            g.px(x - .5, 38 + ln, "#4c5a96")
    return g.image()


def inkling(f, leap=False):
    """A splash of ink that got up and ran (40x40): a big soft head, two lit eyes, a paint brush for a
    tail."""
    g = Figure(40, 40)
    hop = (0, -3, -1)[f] if not leap else -4
    g.shadow_on_floor(20, 37, 9 + (hop > -2), 1.8, 100)
    tail = (0, 2, 1)[f]
    c = PAINTS[(0, 2, 1)[f]] if False else PAINTS[0]
    g.part(g.limb([(13, 29 + hop), (6, 27 + hop), (4, 19 + hop - tail)], [4, 3, 2]), INK, "round", bias=.3)
    g.part(g.poly([(2.4, 19 + hop - tail), (1.4, 13 + hop - tail), (5, 8 + hop - tail), (7, 13 + hop - tail), (6, 19 + hop - tail)], smooth=True), _paint(c), "round")
    for d, x in ((-1, 15), (1, 24)):
        k = (f + (d > 0)) % 2
        g.part(g.limb([(x, 30 + hop), (x + (4 if leap else 0) * d, 35.6 + (hop if leap else -k * 1.4))], [4, 3.2]), INK, "round", bias=.1)
    g.part(g.ell(20, 23 + hop * 1.0, 12.4 if not leap else 13.6, 10.4 if not leap else 9.4), INK, "round", bias=.4, gain=1.2)
    for k, (x, h) in enumerate(((13, 6), (18, 8), (24, 7), (28, 5))):
        g.part(g.limb([(x, 15.6 + hop), (x + 1 + (f - 1) * .8, 15 - h + hop)], [4.4, .9]), INK, "round", shadow=False, bias=.4)
    g.stroke([(11, 20 + hop), (13, 17 + hop), (16, 15.4 + hop)], "#d8fbff")
    for x in (19, 26):
        g.part(g.ell(x + .5, 22.5 + hop, 2.8, 3.4), MASK, "flat", shadow=False, bias=1)
        g.dots([(x + 1, 22 + hop), (x + 1, 23 + hop), (x + 1, 21 + hop)], "#0a0612")
        g.px(x, 21 + hop, CYAN)
    if leap:
        g.part(g.poly([(19, 27.4 + hop), (28, 27 + hop), (26, 31 + hop), (21, 31 + hop)]), ramp("#3a0a1e", "#8a1c40", "#d83a68", "#ff7a9a", "#ffd0dc", "#ffffff"), "flat")
        g.dots([(20, 27.6 + hop), (23, 27.6 + hop), (26, 27.4 + hop)], "#ffffff")
    else:
        g.stroke([(21, 28 + hop), (24, 29 + hop), (27, 28 + hop)], "#a8e4f0")
    return g.image()


def shade(f, reach=False):
    """What steps out of a portrait nobody wiped (48x48): half of someone, still wet, the frame's
    corner on its shoulder like a pauldron."""
    g = Figure(48, 48)
    bob = (0, -1, -2)[f]
    g.shadow_on_floor(24, 45.5, 10, 2, 100)
    hem = [(12, 41), (15, 44 + bob), (18, 40), (22, 45 + bob), (26, 40), (30, 44), (34, 39)]
    g.part(g.poly([(19, 20 + bob), (30, 20 + bob), (32, 30)] + hem[::-1] + [(16, 30)]), INK, "bevel", bevel=5, bias=.3)
    for x in (20, 25, 29):
        g.crease([(x, 24 + bob), (x - (24 - x) * .4, 40)], 1)
    for d in (-1, 1):
        far = 9 if reach and d > 0 else 0
        g.part(g.limb([(24 + d * 7, 21 + bob), (24 + d * 11 + far * .5, 28 + bob - far * .6), (24 + d * 11 + far, 34 + bob - far * 1.2)], [4.8, 3.6, 2.4]), INK, "round", bias=.4)
        for k in range(3):
            x, y = 24 + d * 11 + far, 34 + bob - far * 1.2
            g.part(g.limb([(x, y), (x + d * (1 + k) + far * .35, y + 4 - k - far * .3)], [1.6, .7]), INK, "round", shadow=False, bias=.8)
    g.part(g.poly([(29, 14 + bob), (39, 15 + bob), (38, 25 + bob), (34.6, 24 + bob), (35, 18.6 + bob), (29, 18 + bob)]), GILT, "bevel", bevel=2)
    g.part(g.ell(36.6, 17 + bob, 2.4), GILT, "round")
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 3, 6 + bob), (24 + d * 7, 11 + bob), (24 + d * 7, 20 + bob)], [4.4, 3.2, .8]), INK, "round")
    g.part(g.poly([(19, 9 + bob), (24, 3.6 + bob), (29, 9 + bob), (28, 16 + bob), (24, 21.6 + bob), (20, 16 + bob)]), MASK, "bevel", bevel=2.4, bias=.8)
    # one side of the face never painted
    g.part(g.poly([(24.6, 4 + bob), (29.4, 9 + bob), (28.4, 16 + bob), (24.6, 21.6 + bob)]) , INK, "flat", bias=-.4, line=False, shadow=False)
    g.dots([(21, 11 + bob), (22, 11 + bob), (21, 12 + bob), (22, 12 + bob)], "#0a0612")
    g.px(22, 11 + bob, "#ff3d6e")
    g.halo(26, 11.5 + bob, 3, "#ff3d6e", 130)
    g.dots([(26, 11 + bob), (26, 12 + bob)], "#ffd0dc")
    g.stroke([(21, 16 + bob), (23, 17 + bob)], "#0a0612", smooth=False)
    return g.image()


def lamp(f):
    """A marble column with a lamp gone out on it, ink running down (32x48)."""
    g = Figure(32, 48)
    g.shadow_on_floor(16, 45, 11, 2.4, 110)
    g.part(g.poly([(6, 41), (26, 41), (27.6, 46), (4.4, 46)]), MARBLE, "bevel", bevel=2)
    g.part(g.poly([(9.6, 14), (22.4, 14), (23.4, 41), (8.6, 41)]), MARBLE, "round")
    for x in (12, 16, 20):
        g.crease([(x, 16), (x, 40)], -1, smooth=False)
    g.part(g.poly([(6.4, 10), (25.6, 10), (23, 15), (9, 15)]), GILT, "bevel", bevel=1.8)
    # the glass: a black flame shut in it
    g.part(g.ell(16, 5.8, 5.4, 5.6), ramp("#0a0814", "#1a1430", "#2e2654", "#4c5a96", "#a8e4f0", "#ffffff"), "round", bias=-.4)
    b = (0, .8, -.6)[f % 3]
    g.part(g.poly([(16 + b, 1), (18.6, 6), (16, 9.6), (13.4, 6)], smooth=True), INK, "flat", bias=-1, line=False, shadow=False)
    g.px(13, 3.4, "#ffffff")
    for k, (x, ln) in enumerate(((10, 14), (14, 21), (21, 11), (18, 6))):
        ln += (f + k) % 4
        g.part(g.limb([(x, 14), (x, 14 + ln)], [2.4, 1.5], smooth=False), INK, "round", line=False, shadow=False, bias=.3)
        g.px(x - .5, 13.6 + ln, "#a8e4f0")
    g.part(g.ell(12, 45, 5, 1.6), INK, "round", line=False, shadow=False)
    return g.image()


def brush_icon():
    """Nocthul's Brush, the white bag (16x16): laid corner to corner, gilt ferrule, its head wet."""
    g = Figure(16, 16)
    g.part(g.limb([(1.6, 14.4), (8, 8)], [1.6, 2.4], smooth=False), WOOD, "round")
    g.part(g.limb([(8, 8), (9.8, 6.2)], 3.4, smooth=False), GILT, "round")
    g.part(g.poly([(8.6, 5.4), (10.6, 2.2), (15.4, .6), (13.8, 5.4), (10.6, 7.4)], smooth=True), INK, "round", bias=.6)
    g.dots([(12, 3), (13, 2)], CYAN)
    g.px(14, 1, "#ffffff")
    g.dots([(11, 9), (4, 8)], PAINTS[0])
    g.dots([(13, 8)], PAINTS[1])
    g.px(6, 6, PAINTS[2])
    return g.image()


# ---- the floor ----

def _slabs(seed, cols, veins, seam, block=32):
    """Big polished slabs, a vein or two wandering across each."""
    n = 64
    rnd = np.random.default_rng(seed)
    out = np.zeros((n, n, 3))
    cols = [np.array(rgb(c), float) for c in cols]
    base = sum(ndimage.gaussian_filter(rnd.random((n, n)), s, mode="wrap") * s for s in (3, 6))
    base = (base - base.min()) / (base.max() - base.min())
    # veins: where a wandering field crosses its middle
    w = ndimage.gaussian_filter(rnd.random((n, n)), 5, mode="wrap")
    w = (w - w.mean()) / w.std() + .35 * ndimage.gaussian_filter(rnd.random((n, n)) - .5, 1.2, mode="wrap") * 6
    for y in range(n):
        for x in range(n):
            bx, by = x // block, y // block
            k = (bx * 3 + by * 5) % 2
            v = int(np.clip(1 + base[y, x] * 1.7 + (k - .5) * .5, 0, 2))
            c = cols[v]
            q = w[(y + by * 13) % n, (x + bx * 29) % n]
            if abs(q) < .045:
                c = np.array(rgb(veins[0]), float)
            elif abs(q - .02) < .12:
                c = c * .55 + np.array(rgb(veins[1]), float) * .45
            ex, ey = x % block, y % block
            if ex == 0 or ey == 0:
                c = np.array(rgb(seam), float)
            elif ex == 1 or ey == 1:
                c = c * .35 + np.array(rgb(cols_hi(cols)), float) * .65
            elif ex == block - 1 or ey == block - 1:
                c = c * .82
            out[y, x] = c
    return out


def cols_hi(cols):
    return tuple(int(v) for v in np.minimum(255, cols[-1] + 14))


def marble():
    out = _slabs(71, ("#a39cb0", "#b9b2c2", "#cdc7d2"), ("#6e6680", "#958da4"), "#5c546c")
    # a small black lozenge where four slabs meet
    for cx in (0, 32):
        for cy in (0, 32):
            for dy in range(-4, 5):
                for dx in range(-4, 5):
                    d = abs(dx) + abs(dy)
                    if d <= 4:
                        out[(cy + dy) % 64, (cx + dx) % 64] = rgb("#b0701e" if d == 4 else "#2a2438" if dx + dy > -2 else "#4a4460")
    return _cut(out)


def inlay():
    """Black marble veined in gold, the gallery's lines."""
    return _cut(_slabs(72, ("#1a1428", "#241c36", "#302646"), ("#e8ac38", "#6e4a2a"), "#0a0714", 16))


def rim():
    """Gilded moulding at the edge: a run of carved leaves between two beads."""
    n = 64
    out = np.zeros((n, n, 3))
    c = [np.array(rgb(h), float) for h in ("#4a260c", "#8a5418", "#c4852a", "#ecb846", "#ffe690")]
    for y in range(n):
        for x in range(n):
            u, v = x % 16, y % 16
            d = math.hypot(u - 7.5, v - 7.5)
            a = math.atan2(v - 7.5, u - 7.5)
            petal = 5.6 + 1.6 * math.cos(4 * a)
            lit = (-(u - 7.5) * .5 - (v - 7.5) * .65) / 8
            if d < 1.9:
                k = 3 + (lit > 0)
            elif d < petal:
                k = 2 + (lit > .12) - (lit < -.28) + (abs(math.sin(2 * a)) < .16)
            elif d < petal + 1:
                k = 0
            else:
                k = 1 + (lit > .3)
            if u == 0 or v == 0:
                k = 0
            out[y, x] = c[min(4, max(0, k))]
    return _cut(out)


def canvas():
    """The great canvas in the gallery's floor: primed linen, its weave, old pencil on it."""
    n = 64
    rnd = np.random.default_rng(73)
    tone = ndimage.gaussian_filter(rnd.random((n, n)), 6, mode="wrap")
    tone = (tone - tone.min()) / (tone.max() - tone.min())
    out = np.zeros((n, n, 3))
    a, b = np.array(rgb("#b8a488"), float), np.array(rgb("#d6c6aa"), float)
    for y in range(n):
        for x in range(n):
            c = a + (b - a) * round(tone[y, x] * 3) / 3
            weave = ((x % 2) ^ (y % 2))
            c = c * (1.0 if weave else .93)
            if (x + 2 * y) % 32 == 0 or (3 * x - y) % 64 == 7:
                c = c * .84
            out[y, x] = c
    return _cut(out)


def _liquid(seed, cols, stretch=(2.2, 5), k=9, base=1.4):
    """Something thick and wet, lit from the upper left."""
    n = 64
    rnd = np.random.default_rng(seed)
    v = sum(ndimage.gaussian_filter(rnd.random((n, n)), (s * .7, s * 1.5), mode="wrap") * s for s in stretch)
    v = (v - v.min()) / (v.max() - v.min())
    lit = v - np.roll(v, (2, 2), (0, 1))
    cols = [np.array(rgb(c), float) for c in cols]
    lev = np.clip(np.round(base + (v - .5) * 1.2 + lit * k), 0, len(cols) - 1).astype(int)
    out = np.zeros((n, n, 3))
    for y in range(n):
        for x in range(n):
            out[y, x] = cols[lev[y, x]]
    return out, v


def ink():
    """Living ink: near black, slick, oil-blue where it catches the light, small bubbles."""
    out, v = _liquid(74, ("#06040c", "#0c0916", "#151024", "#221a3c", "#3a3a78", "#5aa0c0"), k=11)
    rnd = random.Random(7)
    for _ in range(9):
        x, y = rnd.randrange(64), rnd.randrange(64)
        for dx, dy, c in ((0, 0, "#0c0916"), (1, 0, "#29244a"), (0, 1, "#29244a"), (-1, 0, "#4c5a96"), (0, -1, "#4c5a96"), (-1, -1, "#a8e4f0")):
            out[(y + dy) % 64, (x + dx) % 64] = rgb(c)
    return _cut(out)


def devouring():
    """Ink gone hungry (Blot): the same, red under its skin. It hurts."""
    out, v = _liquid(75, ("#0a0208", "#1c0614", "#380c24", "#6a1434", "#c0284c", "#ff7a8a"), k=12, base=1.7)
    for x0, y0 in ((10, 12), (42, 8), (26, 38), (54, 44)):
        # eyes opening in it
        for dy in range(-3, 4):
            for dx in range(-5, 6):
                if (dx / 5) ** 2 + (dy / 2.6) ** 2 <= 1:
                    c = "#0a0208" if abs(dx) <= 1 else "#ffe0c8" if (dx / 4) ** 2 + (dy / 2) ** 2 <= 1 else "#ff5a6a"
                    out[(y0 + dy) % 64, (x0 + dx) % 64] = rgb(c)
    return _cut(out)


def light():
    """Where someone has walked: the canvas lit gold from under, a brighter thread through it."""
    out, v = _liquid(76, ("#e8a83c", "#ffc858", "#ffdc80", "#ffecae", "#fff8dc", "#ffffff"), stretch=(3, 7), k=7, base=1.8)
    rnd = random.Random(3)
    for _ in range(16):
        x, y = rnd.randrange(64), rnd.randrange(64)
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            out[(y + dy) % 64, (x + dx) % 64] = (255, 255, 255)
    return _cut(out)


def omen():
    """Ink about to turn: cracked all over with white."""
    out, v = _liquid(77, ("#0a0814", "#1a1430", "#2c2450", "#4a3e84"), k=8, base=1.2)
    rnd = np.random.default_rng(5)
    w = ndimage.gaussian_filter(rnd.random((64, 64)), 3.2, mode="wrap")
    w = (w - w.mean()) / w.std()
    for y in range(64):
        for x in range(64):
            if abs(w[y, x]) < .10:
                out[y, x] = (255, 255, 255)
            elif abs(w[y, x]) < .24:
                out[y, x] = rgb("#b094ff")
    return _cut(out)


def burst():
    """Ink turning: white fire, violet at its roots."""
    out, v = _liquid(78, ("#4a1c9a", "#7a3cf0", "#b48cff", "#e4d4ff", "#ffffff", "#ffffff"), k=14, base=2.3)
    return _cut(out)


def tiles():
    """ground name -> its picture's tiles, row by row"""
    return {"Gallery Marble": marble(), "Gallery Rim": rim(), "Gallery Inlay": inlay(), "Bare Canvas": canvas(), "Living Ink": ink(),
            "Devouring Ink": devouring(), "Gallery Light": light(), "Ink Omen": omen(), "Ink Turning": burst()}


def kit_rows():
    """Everything else, for a look at it."""
    return [[portrait(f, s) for f in range(2)] for s in range(4)] + [[inkling(f) for f in range(3)] + [inkling(0, True)], [shade(f) for f in range(3)] + [shade(0, True)], [lamp(f) for f in range(3)] + [brush_icon()]]
