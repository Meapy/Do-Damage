"""Floor VI, the Stormspire, apart from its champion (upper.py's Tavrex): his shots, the storm rods,
the thunderhawks, the scenery and the floor. tools/build_crucible.py puts them on the sheets.

The upper floors' shots are 32x32 with frames of their own (the client plays a shot's <Animation> as
it flies and draws <Afterimage> copies behind it), pointing right; each attack has a shape of its
own, so what's coming can be told at a glance: lances are long and straight, orbs round and
crackling, sparks small and four-pointed, the drum's beat a broad crescent, the javelin huge.
The floors are 16x16 a tile, cut from one picture that spans several tiles (<Mosaic>), so a floor
is a pattern laid over its whole width and not one tile repeated."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from crucible.forge import Figure, mix, ramp, rgb
from crucible.upper import (BOLT, BOLT_GLOW, BOLT_MID, CLOUD, COPPER, DRUM, DRUM_LIT, ORB, STEEL, STORM_GLASS)

SHOT = 32
FRAMES = 3
BLADE = ramp("#1c2040", "#5a68a4", "#97a8dc", "#d4def8", "#ffffff", "#ffffff")
FEATHER = ramp("#0b0c1c", "#232a58", "#3e4c8c", "#6a80c8", "#a8bcf4", "#f0f6ff")
VIOLET, PALE, GOLD = "#8a6cff", "#c8b4ff", "#ffe45a"


def _shot():
    return Figure(SHOT, SHOT)


def storm_lance(f):
    """The forked head of his spear, thrown: steel and copper on a shaft of lightning."""
    g = _shot()
    g.halo(21, 16, 7, VIOLET, 90)
    for s in (-1, 1):
        g.bolt(1 + f, 16 + s * (1 + f % 2), 17, 16, 3 + f * 7 + s, PALE if s > 0 else BOLT_MID, VIOLET, VIOLET, 3.0, fork=.25)
    g.bolt(0, 16, 18, 16, 40 + f, BOLT, BOLT_MID, None, 1.4)
    for s in (-1, 1):
        g.part(g.limb([(14, 16), (17, 16 + s * 4.6), (22, 16 + s * 5), (27, 16 + s * 3)], [2.4, 2.6, 2.2, 1]), COPPER, "round")
    g.part(g.poly([(14, 14.2), (21, 13.2), (31, 16), (21, 18.8), (14, 17.8)]), BLADE, "round")
    g.part(g.limb([(12, 16), (15, 16)], 4.4, smooth=False), COPPER, "round")
    g.stroke([(17, 15.5), (27, 15.5)], "#ffffff", smooth=False)
    return g.image()


def static_orb(f):
    """Ball lightning: a white heart in violet glass, arcs crawling round it."""
    g = _shot()
    g.halo(15.5, 15.5, 14, VIOLET, 80)
    for k in range(4):
        a = math.radians(k * 90 + f * 30)
        b = a + 0.9
        g.bolt(16 + math.cos(a) * 9, 16 + math.sin(a) * 9, 16 + math.cos(b) * 13, 16 + math.sin(b) * 13, k + f * 9, BOLT_MID, PALE, None, 2.4, step=2.2)
    g.part(g.ell(16, 16, 9), STORM_GLASS, "round", shadow=False, bias=-1.4)
    g.part(g.ell(15.4, 15.4, 5.4), ORB, "round", line=False, shadow=False, bias=.5)
    for k in range(3):
        a = math.radians(k * 120 - f * 40)
        g.bolt(16, 16, 16 + math.cos(a) * 8, 16 + math.sin(a) * 8, 20 + k + f * 5, BOLT, GOLD, None, 2, step=2)
    return g.image()


def storm_spark(f):
    """A four-pointed spark, its points stretching in turn."""
    g = _shot()
    g.halo(15.5, 15.5, 8, "#6ab4ff", 100)
    blue = ramp("#1a2a7a", "#3a6ae0", "#6ab4ff", "#c0e8ff", "#ffffff", "#ffffff")
    for k in range(4):
        a = math.radians(k * 90)
        ln = 12 if (k + f) % 2 else 8.5
        q = a + math.pi / 2
        g.part(g.poly([(16 + math.cos(q) * 2.8, 16 + math.sin(q) * 2.8), (16 + math.cos(a) * ln, 16 + math.sin(a) * ln), (16 - math.cos(q) * 2.8, 16 - math.sin(q) * 2.8)]), blue, "round", line=False, shadow=False)
    g.part(g.ell(16, 16, 3.8), blue, "round", line=False, shadow=False, bias=2)
    for k in range(4):
        a = math.radians(k * 90 + 45)
        g.px(15.5 + math.cos(a) * (6 + f), 15.5 + math.sin(a) * (6 + f), "#c0e8ff")
    return g.image()


def thunder_javelin(f):
    """The big one: a whole javelin of the storm, gold-hot at the point, two blades of lightning
    swept back from it like wings."""
    g = _shot()
    g.halo(21, 15.5, 11, GOLD, 70)
    glow = ramp("#3a1c6a", "#6a4cff", "#a48cff", "#dcd0ff", "#ffffff", "#ffffff")
    b = (0, 1.6, .8)[f]
    for s in (-1, 1):
        # each wing a jagged blade, the points running back
        g.part(g.poly([(20, 16 + s * 2), (13, 16 + s * (7 + b * .4)), (14.5, 16 + s * 7), (5, 16 + s * (13 + b)), (8.5, 16 + s * 8), (1 + b, 16 + s * (9 - b * .5)), (7, 16 + s * 4.4), (10, 16 + s * 2)]), glow, "bevel", bevel=2.4, shadow=False, bias=.2)
        g.stroke([(18, 15.5 + s * 3), (13, 15.5 + s * 5), (6, 15.5 + s * (11 + b * .5))], "#ffffff", smooth=False)
        g.px(3 + f * 2, 15.5 + s * (12 - f), BOLT_MID)
        g.px(1 + f, 15.5 + s * (6 + f), PALE)
    g.part(g.limb([(0, 16), (18, 16)], [1.4, 4.4], smooth=False), COPPER, "round")
    for x in (6, 10, 14):
        g.crease([(x, 14), (x, 18)], -2, smooth=False)
    hot = ramp("#7a4a10", "#e09a2a", "#ffe45a", "#fff6b0", "#ffffff", "#ffffff")
    g.part(g.poly([(15, 13.4), (19, 10.6), (32, 16), (19, 21.4), (15, 18.6), (17.4, 16)]), hot, "round", bias=(0, .7, .3)[f])
    g.stroke([(19, 15.5), (29, 15.5)], "#ffffff", smooth=False)
    return g.image()


def drum_beat(f):
    """The beat of his drums: a broad crescent of pressed air, its edge sparking."""
    g = _shot()
    air = ramp("#3a1c6a", "#5a34b0", "#8a6cff", "#c8b4ff", "#ffffff", "#ffffff")
    outer, cut = g.ell(12, 16, 15.4, 15), g.ell(6.6, 16, 15.6, 16.6)
    g.part(outer - cut, air, "round", bias=.4)
    for k, (r, a) in enumerate(((12.5, 150), (8.5, 90))):
        for t in range(-34, 35, 3):
            q = math.radians(t)
            g.px(6 - k * 2.5 + math.cos(q) * r + f * .7, 15.5 + math.sin(q) * (r + 1), PALE if k == 0 else VIOLET, a)
    for k in range(3):
        a = math.radians((k - 1) * 38 + f * 12 - 12)
        x, y = 12 + math.cos(a) * 14.6, 16 + math.sin(a) * 14
        g.bolt(x - 1, y, x + 3, y + (k - 1) * 3, k + f * 3, BOLT, GOLD, None, 1.8, step=1.8)
    return g.image()


def storm_feather(f):
    """A thunderhawk's steel feather, point first, its vanes notched, a spark running up the quill."""
    g = _shot()
    for s in (-1, 1):
        g.part(g.poly([(31, 16), (24, 16 + s * 4.4), (18, 16 + s * 5.6), (16.6, 16 + s * 3.4), (14, 16 + s * 6), (9.6, 16 + s * 5.6), (9.4, 16 + s * 3), (6, 16 + s * 4.6), (4.6, 16)]), FEATHER, "bevel", bevel=2, bias=.5 if s < 0 else -.7, shadow=False)
        for x in (12, 16, 20, 24):
            g.crease([(x + 2.4, 15.5 + s), (x - .6, 15.5 + s * 4)], -1, smooth=False)
    g.stroke([(0, 15.5), (27, 15.5)], "#dc7e3a", smooth=False)
    g.stroke([(24, 15.5), (30, 15.5)], "#ffffff", smooth=False)
    x = 5 + f * 7
    g.halo(x + 2, 15.5, 4, GOLD, 120)
    g.bolt(x - 3, 13, x + 6, 18, 4 + f, BOLT, BOLT_MID, None, 2.6, step=2)
    return g.image()


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it)"""
    return {
        "Storm Lance": ([storm_lance(f) for f in range(FRAMES)], .06, 3),
        "Static Orb": ([static_orb(f) for f in range(FRAMES)], .08, 0),
        "Storm Spark": ([storm_spark(f) for f in range(2)], .09, 0),
        "Thunder Javelin": ([thunder_javelin(f) for f in range(FRAMES)], .06, 4),
        "Drum Beat": ([drum_beat(f) for f in range(FRAMES)], .08, 2),
        "Storm Feather": ([storm_feather(f) for f in range(FRAMES)], .07, 2),
    }


# ------------------------------------------------------------------------------------------------
# what stands on the floor (32x32)

def rod(f=0, lit=False):
    """A storm rod: a copper spire coiled round a glass heart on a steel foot, dark until a bolt
    fills it, then blazing."""
    g = Figure(32, 48)
    g.shadow_on_floor(16, 45, 10, 2.4, 90)
    if lit:
        g.halo(16, 14, 13, GOLD, 90)
    g.part(g.poly([(6, 46), (8, 41), (24, 41), (26, 46)]), STEEL, "bevel", bevel=2)
    g.part(g.poly([(9, 41.5), (11, 37), (21, 37), (23, 41.5)]), COPPER, "bevel", bevel=1.6)
    g.part(g.limb([(16, 38), (16, 22)], [6, 4.4], smooth=False), STEEL, "round")
    for k in range(4):
        y = 35 - k * 3.6
        g.part(g.limb([(12.4, y + 1), (16, y + 1.8), (19.6, y)], 2.1), COPPER, "round", shadow=False)
    # the cage of prongs round the glass
    glass = DRUM_LIT if lit else ramp("#0a0a1c", "#1c1a3c", "#322e60", "#4e4888", "#8078b8", "#c8c0f0")
    for s in (-1, 1):
        g.part(g.limb([(16 + s * 2, 23), (16 + s * 7.4, 18), (16 + s * 7, 11), (16 + s * 3.4, 6.4)], [2.6, 2.8, 2.2, 1.2]), COPPER, "round")
    g.part(g.ell(16, 15, 5.4, 6), glass, "round", bias=.8 if lit else 0)
    g.part(g.limb([(16, 9), (16, 1.5)], [2.6, .8], smooth=False), COPPER, "round")
    g.px(15.5, 1, "#ffffff")
    if lit:
        for k in range(4):
            a = math.radians(k * 90 + f * 30 + 20)
            g.bolt(16 + math.cos(a) * 3, 15 + math.sin(a) * 3, 16 + math.cos(a) * 13, 15 + math.sin(a) * 12, k + f * 7, BOLT, BOLT_MID, VIOLET, 3, step=2.6)
        g.bolt(12, 38, 20, 24, 60 + f, BOLT_MID, BOLT, None, 3)
    else:
        g.px(14 + f, 12, "#c8b4ff")
        g.px(17, 16 + f % 2, "#8a6cff")
    return g.image()


def pylon(f=0):
    """The spire's own pylons: thunder drums hung in a copper arch, lit by turns."""
    g = Figure(32, 48)
    g.shadow_on_floor(16, 45.5, 13, 2.4, 90)
    for s in (-1, 1):
        g.part(g.limb([(16 + s * 10.5, 44), (16 + s * 11, 26), (16 + s * 8.5, 13), (16 + s * 2, 7)], [4.4, 3.8, 3.4, 2.6]), STEEL, "round")
        g.part(g.poly([(16 + s * 6.4, 46), (16 + s * 7.4, 41), (16 + s * 13.6, 41), (16 + s * 14.6, 46)]), COPPER, "bevel", bevel=1.6)
        g.part(g.limb([(16 + s * 11.6, 29), (16 + s * 8.6, 29)], 4.6, smooth=False), COPPER, "round")
        g.part(g.limb([(16 + s * 9.4, 13), (16 + s * 13.4, 7), (16 + s * 12, 2)], [2.8, 2.4, .9]), COPPER, "round")
    g.part(g.ell(16, 7.5, 3.4), COPPER, "round")
    for k, (y, r) in enumerate(((18.5, 6.6), (32.6, 5.6))):
        lit = (f + k) % 4 == 0
        if lit:
            g.halo(16, y, r + 5, GOLD, 90)
        g.part(g.ell(16, y, r), COPPER, "round")
        g.part(g.ell(16, y, r - 1.7), DRUM_LIT if lit else DRUM, "flat", shadow=False, grad=(-1, -1, .5))
        # the storm-mark on its skin: a jagged bolt
        c = "#ffffff" if lit else "#d8c0ff"
        g.stroke([(17, y - 3.6), (14, y - .2), (17, y - .2), (14, y + 3.4)], c, smooth=False)
    if f % 4 == 1:
        g.bolt(4, 3, 28, 3, 9 + f, BOLT_MID, BOLT, VIOLET, 3)
    return g.image()


def hawk(f=0, dive=False):
    """A thunderhawk, flying right: a storm-steel raptor, copper-beaked, its great wings edged with
    lightning."""
    g = Figure(40, 40)
    g.shadow_on_floor(19, 37.5, 9, 1.8, 70)
    y = 21 + (1, -1, 0)[f % 3]

    def wing(up, near):
        # the leading edge out to the tip, then each long feather back to the body
        s = -1 if up else 1
        rx, ry = (20, y - 1) if near else (22, y - 2)
        reach = (17 if near else 14)
        tip = (rx - 9, ry + s * reach)
        pts = [(rx + 2, ry), (rx - 1, ry + s * reach * .62), tip]
        for k in range(1, 5):
            q = k / 5
            pts.append((tip[0] - 5 + k * 1.2 - (1 - q) * 3, tip[1] - s * (reach * q * .82 - 1.4)))
            pts.append((tip[0] + 1.6 + q * 2.6, tip[1] - s * (reach * q * .82 + 1)))
        pts.append((rx - 6, ry + 1))
        g.part(g.poly(pts), FEATHER, "bevel", bevel=2.2, bias=.4 if near else -1.4)
        g.part(g.limb([(rx + 1, ry), (rx - 1.4, ry + s * reach * .6), (tip[0] + .6, tip[1] - s)], [3.2, 2.8, 1.2]), COPPER if near else FEATHER, "round", shadow=False, bias=0 if near else -1)
        if near:
            g.bolt(rx - 2, ry + s * 3, tip[0] - 2, tip[1] - s * 3, 7 + f, BOLT, BOLT_MID, None, 2.6, step=2.4, fork=.3)

    if dive:
        ups = None
        g.part(g.poly([(22, y - 2), (12, y - 9), (1, y - 12), (6, y - 7), (2, y - 6), (9, y - 2), (16, y + 1)]), FEATHER, "bevel", bevel=2, bias=-1.2)
    else:
        ups = (True, True, False)[f % 3]
        wing(ups, False)
    g.part(g.poly([(12, y - 1), (3, y - 4), (5, y), (0, y + 2), (5, y + 4), (3, y + 8), (13, y + 5)]), FEATHER, "bevel", bevel=1.6, bias=-.4)
    g.part(g.poly([(9, y + 2), (15, y - 4), (25, y - 4), (30, y + 1), (24, y + 7), (15, y + 7)], smooth=True), FEATHER, "round")
    for k in range(3):
        g.crease([(16 + k * 4, y + 2), (18 + k * 4, y + 5)], -1, smooth=False)
    # the head: a steel hood, a copper brow swept back, a hooked beak
    g.part(g.ell(29.5, y - 2, 5, 4.6), STEEL, "round", bias=.4)
    for k in (0, 1):
        g.part(g.limb([(29 - k, y - 5), (23 - k * 2, y - 8 - k * 1.4), (18 - k * 2, y - 8.4 - k * 2.6)], [2.4, 1.8, .7]), COPPER, "round", shadow=False)
    g.part(g.poly([(32.4, y - 4.4), (37, y - 3.6), (39.4, y + 1.6), (36.4, y + .4), (32.6, y + 1)]), ramp("#4a2a08", "#a86a14", "#f0b030", "#ffe070", "#ffffff"), "round")
    g.px(31, y - 3, "#ffffff")
    g.px(32, y - 3, GOLD)
    g.px(30, y - 4, "#ffe45a")
    for x in (18, 23):
        g.part(g.limb([(x, y + 6), (x + 1 + dive * 5, y + 10 - dive * 2)], [2.2, 1.2]), COPPER, "round", shadow=False)
    if dive:
        g.part(g.poly([(22, y - 1), (11, y - 5), (0, y - 5), (6, y - 1), (1, y + 1), (9, y + 3), (18, y + 4)]), FEATHER, "bevel", bevel=2.2, bias=.4)
        g.part(g.limb([(21, y - 1), (11, y - 4.6), (2, y - 5)], [3, 2.2, 1]), COPPER, "round", shadow=False)
        g.bolt(18, y, 3, y - 1, 9, BOLT, BOLT_MID, None, 2.4, step=2.4)
    else:
        wing(ups, True)
    return g.image()


# ------------------------------------------------------------------------------------------------
# the floor: pictures of 4x4 tiles, 16 pixels a tile

TILE, SPAN = 16, 4


def _stone(seed, plates, mat, seam, wear=.5, light=(-1, -1)):
    """A picture that repeats every SPAN tiles: plates of stone (boxes x, y, w, h in pixels), each
    bevelled, worn and shaded a little differently, dark seams between them."""
    n = TILE * SPAN
    rnd = np.random.default_rng(seed)
    out = np.zeros((n, n, 3), float)
    out[:] = rgb(seam)
    cols = [np.array(c, float) for c in mat]
    grain = rnd.random((n, n))
    soft = ndimage.gaussian_filter(rnd.random((n, n)), 3, mode="wrap")
    soft = (soft - soft.min()) / (soft.max() - soft.min())
    for (px, py, pw, ph) in plates:
        k = 1.5 + rnd.random() * .5
        for j in range(ph - 1):
            for i in range(pw - 1):
                x, y = (px + i) % n, (py + j) % n
                v = k + (soft[y, x] - .5) * 1.5 * wear
                if i == 0 or j == 0:
                    v += .85
                if i == pw - 2 or j == ph - 2:
                    v -= .75
                v += .3 if grain[y, x] > .94 else (-.35 if grain[y, x] < .06 else 0)
                # cut to the material's tones: pixel art, not a blur
                q = min(len(cols) - 1, max(0, round(v)))
                out[y, x] = cols[q]
    return out


def _cut(out):
    img = Image.fromarray(np.clip(out, 0, 255).astype("uint8"), "RGB").convert("RGBA")
    return [img.crop((x * TILE, y * TILE, (x + 1) * TILE, (y + 1) * TILE)) for y in range(SPAN) for x in range(SPAN)]


def _brick(n, w, h):
    return [((i * w + (j % 2) * w // 2), j * h, w, h) for j in range(n // h) for i in range(n // w)]


SLATE = [rgb(c) for c in ("#171a30", "#20243f", "#2a3052", "#353d66", "#46507e")]
SLATE_RIM = [rgb(c) for c in ("#3a1a14", "#6a2e1c", "#964822", "#c06a30", "#e89a58")]


def deck():
    """The spire's deck: slabs of storm-slate, bolted at the corners, a hairline of copper here and
    there."""
    n = TILE * SPAN
    plates = [(0, 0, 32, 32), (32, 0, 32, 16), (32, 16, 16, 16), (48, 16, 16, 16), (0, 32, 16, 32), (16, 32, 32, 32), (48, 32, 16, 16), (48, 48, 16, 16)]
    out = _stone(61, plates, SLATE, "#0c0e1e")
    for (x, y, w, h) in plates:
        if w * h >= 512:
            for (bx, by) in ((x + 3, y + 3), (x + w - 5, y + 3), (x + 3, y + h - 5), (x + w - 5, y + h - 5)):
                out[by % n, bx % n] = rgb("#dc7e3a")
                out[(by + 1) % n, (bx + 1) % n] = rgb("#0c0e1e")
    return _cut(out)


def deck_rim():
    """Its edge: copper plate, riveted."""
    out = _stone(62, _brick(64, 16, 16), SLATE_RIM, "#2a0e0c", wear=.9)
    for j in range(4):
        for i in range(4):
            x, y = i * 16 + (j % 2) * 8, j * 16
            out[(y + 7) % 64, (x + 7) % 64] = rgb("#ffd8a8")
            out[(y + 8) % 64, (x + 8) % 64] = rgb("#3a1a14")
    return _cut(out)


def inlay():
    """Storm-glass set in the deck: violet light under a net of copper."""
    n = 64
    out = _stone(63, _brick(64, 16, 16), [rgb(c) for c in ("#241a52", "#34267a", "#4c3aa8", "#6e58d8", "#a894ff")], "#a84c24", wear=1.4)
    rnd = random.Random(5)
    for _ in range(26):
        x, y = rnd.randrange(n), rnd.randrange(n)
        out[y, x] = rgb("#e0d4ff")
    return _cut(out)


def live():
    """A live wire: the deck gone white-gold with the current through it."""
    n = 64
    out = _stone(64, _brick(64, 16, 16), [rgb(c) for c in ("#5a34b0", "#8a6cff", "#c8b4ff")], "#3a1c6a", wear=1.6)
    rnd = random.Random(8)
    for k in range(7):
        x, y = rnd.randrange(n), rnd.randrange(n)
        horiz = k % 2
        for i in range(n):
            for d in (0, 1):
                a, b = ((x + i) % n, (y + d) % n) if horiz else ((x + d) % n, (y + i) % n)
                out[b, a] = rgb("#ffffff" if d == 0 else "#ffe45a")
            if rnd.random() < .5:
                s = rnd.choice((-1, 1))
                x, y = (x, y + s) if horiz else (x + s, y)
    return _cut(out)


def cloud(cols=("#231f42", "#312b58", "#433c74", "#5a5292", "#7c74b4")):
    """Packed thundercloud, what the spire stands on once its outer deck has blown away."""
    n = 64
    rnd = np.random.default_rng(66)
    v = sum(ndimage.gaussian_filter(rnd.random((n, n)), s, mode="wrap") * s for s in (2, 4, 7))
    v = (v - v.min()) / (v.max() - v.min())
    lit = v - np.roll(v, (2, 2), (0, 1))
    cols = [np.array(rgb(c), float) for c in cols]
    out = np.zeros((n, n, 3))
    lev = np.clip(np.round(1.6 + (v - .5) * 1.6 + lit * 9), 0, 4).astype(int)
    for y in range(n):
        for x in range(n):
            out[y, x] = cols[lev[y, x]]
    return _cut(out)


def tiles():
    """ground name -> its picture's tiles, row by row"""
    return {"Storm Deck": deck(), "Storm Rim": deck_rim(), "Storm Glass": inlay(), "Live Wire": live(), "Packed Thunderhead": cloud(),
            "Storm Omen": omen(),
            # lit from inside by its own lightning
            "Lit Thunderhead": cloud(("#4a3aa0", "#6450c4", "#8a78e6", "#b4a6fa", "#e6e0ff"))}


def kit_rows():
    """What isn't a shot or a tile, for previews."""
    return [[rod(f) for f in range(2)] + [rod(f, True) for f in range(3)], [pylon(f) for f in range(4)],
            [hawk(f) for f in range(3)] + [hawk(0, True)]]


def omen():
    """The deck lit white by far lightning: where the Blackout's next sweep will strike. Harmless."""
    return _cut(_stone(67, _brick(64, 32, 16), [rgb(c) for c in ("#6e6ab0", "#9a94dc", "#c4c0f8", "#eceaff")], "#4a4684", wear=1.2))


def conductor():
    """Tavrex's Conductor, the white bag (16x16): a copper scepter, a coil of storm-glass caged in
    its fork, a spark leaping between the tines."""
    g = Figure(16, 16)
    g.part(g.limb([(2, 14), (9.5, 6.5)], [2.6, 2.2], smooth=False), COPPER, "round")
    g.part(g.limb([(4.4, 11.6), (5.6, 10.4)], 3.4, smooth=False), STEEL, "round", shadow=False)
    g.part(g.limb([(8, 8), (6.6, 4.4), (9.4, 1.2)], [2, 1.8, 1]), COPPER, "round", shadow=False)
    g.part(g.limb([(8, 8), (11.6, 9.4), (14.8, 6.6)], [2, 1.8, 1]), COPPER, "round", shadow=False)
    g.part(g.ell(10.4, 5.6, 2.7), STORM_GLASS, "round", shadow=False)
    g.dots([(11, 1), (12, 2), (11, 2), (13, 3), (13, 4), (14, 5)], BOLT_MID)
    g.dots([(12, 1), (13, 2), (14, 4)], BOLT)
    g.px(9, 4, BOLT)
    g.px(1, 14, "#ffeccc")
    return g.image()
