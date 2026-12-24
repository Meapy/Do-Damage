"""Floor X, the Summit, apart from its champion (caedryn.py): his shots, the emblem over his head that
says whose craft comes next, the memories of the nine champions below, the banners the climbers left
and the floor itself, stone gone rose in the dawn. tools/build_crucible.py puts them on the sheets;
stormspire.py says how the shots and floors work.

`EMBLEMS` is in the order of Summit.cs `Craft`, and `MEMORIES` in that of the floors."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from crucible import bosses
from crucible.caedryn import BLADE, CAPE, CRAFTS, DAWN, GOLD, LEATHER, STEEL, SUN, along, ghost_book, ghost_bow, ghost_knives, ghost_staff, ghost_sword
from crucible.forge import Figure, mix, ramp, rgb
from crucible.gallery import _liquid
from crucible.stormspire import FRAMES, SPAN, TILE, _brick, _cut, _stone

SHOT = 32
SNOW = ramp("#3c4470", "#8094c4", "#b8ccec", "#e8f2ff", "#ffffff", "#ffffff")
CAIRN = ramp("#1c1428", "#4a3450", "#7c5c78", "#b08ca0", "#e0c0c4", "#fff0e8")


def _shot():
    return Figure(SHOT, SHOT)


# ---- his shots ----

def dawn_crescent(f):
    """A cut that kept going: the dawn along the edge of it."""
    g = _shot()
    for s in (-1, 1):
        g.stroke([(13, 15.5 + s * (9 + f % 2)), (6, 15.5 + s * (8 - f)), (0 + f, 15.5 + s * (6 - f))], "#ff9c4a", 230)
        g.stroke([(17, 15.5 + s * 5), (8 + f, 15.5 + s * 4)], "#ffe07a", 180, smooth=False)
    outer = [(8 + math.cos(math.radians(a)) * 21, 16 + math.sin(math.radians(a)) * 15) for a in range(-84, 85, 7)]
    inner = [(8 + math.cos(math.radians(a)) * (21 - 12.6 * math.cos(math.radians(a * .98)) ** .8), 16 + math.sin(math.radians(a)) * 13) for a in range(84, -85, -7)]
    g.part(g.poly(outer + inner), DAWN, "round", gain=1.3, bias=.3, shadow=False)
    core = [(8 + math.cos(math.radians(a)) * 19.4, 16 + math.sin(math.radians(a)) * 13) for a in range(-56, 57, 7)]
    back = [(8 + math.cos(math.radians(a)) * (19.4 - 5.6 * math.cos(math.radians(a * 1.5))), 16 + math.sin(math.radians(a)) * 12) for a in range(56, -57, -7)]
    g.part(g.poly(core + back), SUN, "round", bias=1.2, line=False, shadow=False)
    g.stroke([(8 + math.cos(math.radians(a)) * 20.4, 15.5 + math.sin(math.radians(a)) * 14.6) for a in range(-62, 63, 6)], "#ffffff")
    return g.image()


def pathfinder(f):
    """An arrow of green light, its fletching long and split, wind turning round the shaft."""
    g = _shot()
    m = CRAFTS["bow"]
    for s in (-1, 1):
        g.part(g.poly([(11, 16), (6, 16 + s * 6), (0, 16 + s * 6.6), (4, 16 + s * 2), (2, 16)]), m, "bevel", bevel=1.6, bias=.2 if s < 0 else -.4)
    g.part(g.limb([(4, 16), (24, 16)], 2.4, smooth=False), m, "round", bias=.9)
    # the wind off its head, in two long lines
    for s in (-1, 1):
        g.stroke([(27, 15.5 + s * 9), (19 - f, 15.5 + s * (10 - f)), (9 - f * 2, 15.5 + s * 8)], "#98f4a8", 235)
        g.stroke([(17 + f * 2, 15.5 + s * 3), (11 + f * 2, 15.5 + s * 3)], "#ffffff", 200, smooth=False)
    g.part(g.poly([(31.6, 16), (21, 8.6), (23.6, 16), (21, 23.4)]), m, "bevel", bevel=2.4, bias=.8)
    g.stroke([(22, 9.4), (30, 15)], "#ffffff", smooth=False)
    g.stroke([(5, 15.5), (22, 15.5)], "#ffffff", smooth=False)
    return g.image()


def climbing_star(f):
    """A star drawn down out of a spell: six points, turning, a smaller one turning the other way in it."""
    g = _shot()
    m = CRAFTS["staff"]

    def star(r, ri, turn, n=6):
        return [(16 + math.cos(math.radians(turn + 180 / n * k)) * (r if k % 2 == 0 else ri), 16 + math.sin(math.radians(turn + 180 / n * k)) * (r if k % 2 == 0 else ri)) for k in range(n * 2)]
    g.halo(15.5, 15.5, 13, "#a064f4", 90)
    g.part(g.poly(star(14.4, 6, f * 20)), m, "bevel", bevel=4, bias=.2)
    g.part(g.poly(star(8, 4, 30 - f * 20)), m, "bevel", bevel=2, bias=1.4, line=False, shadow=False)
    g.part(g.ell(16, 16, 3), m, "flat", bias=3, line=False, shadow=False)
    for k in range(3):
        a = math.radians(k * 120 + f * 40 + 20)
        g.px(15.5 + math.cos(a) * 13, 15.5 + math.sin(a) * 13, "#ffffff")
    return g.image()


def shadow_knife(f):
    """A knife of red glass, end over end, the smoke of where he was coming off it."""
    g = _shot()
    m = CRAFTS["knives"]
    for s, ln in ((-1, 12 + f * 2), (1, 15 - f * 2)):
        g.stroke([(10, 15.5 + s * 3), (6, 15.5 + s * (5 + f % 2)), (13 - ln, 15.5 + s * 3)], "#5a2048", 235)
        g.stroke([(10, 15.5 + s * 1), (13 - ln + 3, 15.5 + s * 1)], "#a81c40", 235, smooth=False)
    g.part(g.poly([(31.4, 16), (24, 9.6), (13, 10.4), (11, 16), (13, 19.6), (22, 20.4)]), m, "bevel", bevel=3.2, bias=.4)
    g.part(g.poly([(28, 15.6), (22, 12), (14.6, 12.6), (14, 15.4)]), m, "flat", bias=1.6, line=False, shadow=False)
    g.part(g.limb([(11.4, 8), (10.6, 16), (11.4, 23)], [2, 3, 2]), GOLD, "round", bias=.2)
    g.part(g.limb([(10, 16), (4, 16)], [3, 2.4], smooth=False), LEATHER, "round", bias=.4)
    g.dots([(3, 15), (3, 16)], "#f4c450")
    x = 15 + f * 5
    g.stroke([(x, 12), (x + 4, 12)], "#ffffff", smooth=False)
    return g.image()


def sun_lance(f):
    """His signature: a lance with the sunrise behind it."""
    g = _shot()
    for k, (y, ln, c) in enumerate(((-9, 12, "#e8622a"), (9, 12, "#e8622a"), (-6, 18, "#ffa63c"), (6, 18, "#ffa63c"), (-3, 21, "#ffe07a"), (3, 21, "#ffe07a"))):
        g.stroke([(17, 15.5 + y), (10, 15.5 + y * .95), (19 - ln + (k * 5 + f * 3) % 5, 15.5 + y * .5)], c, 240)
    g.part(g.ell(13.4, 16, 5, 10.4), SUN, "bevel", bevel=2, bias=-.3)
    for s in (-1, 1):
        g.part(g.poly([(13, 16 + s * 6), (6 - f % 2, 16 + s * 14.6), (19, 16 + s * 9)]), DAWN, "bevel", bevel=1.6, bias=.5)
    g.part(g.poly([(31.8, 16), (22, 9.4), (11, 11.6), (8, 16), (11, 20.4), (22, 22.6)]), SUN, "bevel", bevel=4, bias=.7)
    g.stroke([(10, 15.5), (30, 15.5)], "#ffffff", smooth=False)
    g.stroke([(13, 14.5), (25, 14.5)], "#ffffff", smooth=False)
    g.stroke([(12, 12), (22, 10), (29, 14)], "#ffffff", 235, smooth=False)
    return g.image()


def dawn_spark(f):
    """A spark off the rising sun: a hot bead, four rays by turns long and short."""
    g = _shot()
    for k in range(8):
        a = k * 45 + f * 15
        P = along(16, 16, a)
        ln = 14 if (k + f) % 2 == 0 else 10
        g.part(g.poly([P(5, -2.4), P(ln, 0), P(5, 2.4)]), DAWN if k % 2 else SUN, "bevel", bevel=1.2, bias=.4, shadow=False)
    g.part(g.ell(16, 16, 7), SUN, "round", gain=1.3, bias=.5)
    g.dots([(13, 12), (14, 12), (13, 13)], "#ffffff")
    return g.image()


def echo_shard(f):
    """A splinter of a memory: blue glass that was never quite there."""
    g = _shot()
    t = f * 24
    for k in range(3):
        a = t + k * 120
        P = along(16, 16, a)
        g.part(g.poly([P(14, 0), P(5, -5), P(1, -2), P(1, 2), P(5, 5)]), BLADE, "bevel", bevel=2.6, bias=.2 - k * .2)
        g.stroke([P(12, 0), P(5, -3.6)], "#ffffff", smooth=False)
    g.part(g.ell(16, 16, 3), GOLD, "round", bias=1)
    return g.image()


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it)"""
    return {
        "Dawn Crescent": ([dawn_crescent(f) for f in range(FRAMES)], .06, 3),
        "Pathfinder": ([pathfinder(f) for f in range(FRAMES)], .06, 3),
        "Climbing Star": ([climbing_star(f) for f in range(FRAMES)], .07, 0),
        "Shadow Knife": ([shadow_knife(f) for f in range(FRAMES)], .06, 2),
        "Sun Lance": ([sun_lance(f) for f in range(FRAMES)], .06, 4),
        "Dawn Spark": ([dawn_spark(f) for f in range(FRAMES)], .08, 0),
        "Echo Shard": ([echo_shard(f) for f in range(FRAMES)], .07, 0),
    }


# ---- whose craft ----

def _emblem(f, kind, draw):
    """A shield-shaped badge of the craft's light, its weapon on it, a crown of rays turning behind."""
    g = Figure(48, 48)
    m = CRAFTS[kind]
    y = 23 + (0, -1, 0)[f]
    for k in range(12):
        P = along(24, y, k * 30 + f * 10)
        g.part(g.poly([P(15, -2), P(22 if k % 2 == 0 else 19, 0), P(15, 2)]), m, "bevel", bevel=1, bias=.4, shadow=False)
    q = lambda k: [(24, y - 17 + k), (37 - k, y - 12 + k * .6), (37 - k, y + 3), (24, y + 18 - k * 1.2), (11 + k, y + 3), (11 + k, y - 12 + k * .6)]
    g.part(g.poly(q(0)), GOLD, "bevel", bevel=1.6, bias=.2)
    dark = ramp(*[mix(m[0], c, .28) for c in m[:4]], m[2], m[3])
    g.part(g.poly(q(2.4)), dark, "round", shadow=False, bias=.1)
    draw(g, 24, y)
    return g.image()


EMBLEMS = [
    lambda f: _emblem(f, "blade", lambda g, x, y: ghost_sword(g, x, y + 5, 0, 1.05)),
    lambda f: _emblem(f, "bow", lambda g, x, y: ghost_bow(g, x - 1, y + 1, 45, .86)),
    lambda f: _emblem(f, "staff", lambda g, x, y: ghost_staff(g, x - 2, y + 2, 32, 1.0, f)),
    lambda f: _emblem(f, "knives", lambda g, x, y: ghost_knives(g, x, y + 5, 0, 1.0)),
    lambda f: _emblem(f, "book", lambda g, x, y: ghost_book(g, x, y + 1, 0, .98)),
]


# ---- what the tower remembers ----

def _memory(img, f):
    """A champion as the tower remembers it: its shape in blue light, brightest at its edges,
    breaking up towards the feet."""
    if img.size[0] < 48:
        img = img.resize((img.size[0] * 2, img.size[1] * 2), Image.NEAREST)
    a = np.array(img.convert("RGBA")).astype(float)
    on = a[..., 3] > 150
    lum = (a[..., 0] * .35 + a[..., 1] * .5 + a[..., 2] * .15) / 255
    cols = [np.array(rgb(c), float) for c in ("#1a3c9c", "#2c6cd8", "#5cacf8", "#a8e0ff", "#f0fcff")]
    edge = on & ~ndimage.binary_erosion(on)
    lev = np.clip(np.round(lum * 4.4), 0, 4).astype(int)
    lev[edge] = 3
    out = np.zeros(a.shape)
    h, w = on.shape
    ys = np.nonzero(on.any(1))[0]
    top, bottom = ys.min(), ys.max()
    rnd = np.random.default_rng(5)
    keep = rnd.random((h, w))
    for y in range(h):
        t = (y - top) / max(1, bottom - top)
        for x in range(w):
            if not on[y, x]:
                continue
            # gone in flecks from the knees down
            if t > .68 and keep[(y + f * 2) % h, x] < (t - .68) * 2.7:
                continue
            al = 225 if edge[y, x] else 168
            if (y + f * 2) % 6 == 0:
                al -= 46
            out[y, x] = (*cols[lev[y, x]], al)
    return Image.fromarray(out.astype("uint8"), "RGBA")


def _of(fn, *a):
    return lambda f: _memory(fn(f, *a), f)


def memories():
    from crucible import upper
    looks = [bosses.ferrogrim, bosses.nerissa, bosses.pyrrhax, bosses.chronarch, bosses.vaelith,
             upper.tavrex, upper.nocthul, upper.ouroveth, upper.mirabel]
    return [[_memory(fn(f), f) for f in range(3)] for fn in looks]


# ---- what a fight there is played with ----

def light(f):
    """A light left on the last stair, for whoever is quick enough: a flame of the dawn in a cup of gold."""
    g = Figure(48, 48)
    g.shadow_on_floor(24, 44, 9, 2.2, 120)
    w = (0, 1.4, -1.2)[f % 3]
    for k in range(8):
        P = along(24, 20, k * 45 + f * 15)
        g.stroke([P(15, 0), P(19 if (k + f) % 2 else 17, 0)], "#ffe07a", 235, smooth=False)
    g.part(g.poly([(13, 26), (15.6, 16), (20, 11), (22 + w, 3), (27, 10), (32, 15), (35, 26), (30, 33), (18, 33)]), DAWN, "round", gain=1.2, bias=.4)
    g.part(g.poly([(17.4, 27), (20, 19), (24 + w * .6, 10), (28.6, 19), (31, 27), (27, 32), (21, 32)]), SUN, "round", bias=.9, line=False, shadow=False)
    g.part(g.ell(24, 26, 3.4, 5), SUN, "flat", bias=3, line=False, shadow=False)
    g.part(g.poly([(12, 30), (36, 30), (32, 38), (16, 38)]), GOLD, "bevel", bevel=2, bias=.1)
    g.part(g.limb([(24, 38), (24, 42)], 4, smooth=False), GOLD, "round", bias=-.2)
    g.part(g.ell(24, 43, 7, 2.2), GOLD, "round")
    return g.image()


def iron(f, strike=False):
    """The Iron Warden's turret, remembered: an enemy, so it is solid, iron gone blue with age."""
    g = Figure(48, 48)
    g.shadow_on_floor(24, 45, 15, 2.6, 120)
    m = BLADE
    for x in (-1, 1):
        g.part(g.limb([(24, 32), (24 + x * 9, 38), (24 + x * 13, 45)], [5, 4, 3], smooth=False), STEEL, "round", bias=-.2)
    g.part(g.limb([(24, 32), (24, 45)], [6, 5], smooth=False), STEEL, "round", bias=.1)
    g.part(g.ell(24, 23, 13, 11.4), STEEL, "round", gain=1.3, bias=.1)
    g.part(g.limb([(11.6, 25), (24, 28.4), (36.4, 25)], 3), GOLD, "round", bias=.1)
    for x in (-1, 1):
        g.part(g.poly([(24 + x * 9, 14), (24 + x * 17, 5), (24 + x * 14.4, 19)]), STEEL, "bevel", bevel=1.4, bias=.4 * x)
    # its eye: opening as it fires
    g.part(g.ell(24, 21, 6.4, 6.4 if strike else 5), GOLD, "bevel", bevel=1.4)
    g.part(g.ell(24, 21, 4.4, 4.4 if strike else 3), m, "round", bias=1.6 if strike else .8, shadow=False)
    if strike:
        g.halo(24, 21, 10, "#a8e0ff", 130)
    P = along(24, 21, f * 40)
    g.stroke([P(-3, 0), P(3, 0)], "#ffffff", smooth=False)
    for x in (15, 20, 28, 33):
        g.dots([(x, 26 if x in (15, 33) else 27)], "#fff2b8")
    return g.image()


# ---- what stands on it ----

def banner(f):
    """What the climbers left: a pole driven into the rock, a lantern hung from it, and a banner of
    the sun, torn by every wind since."""
    g = Figure(48, 48)
    g.shadow_on_floor(24, 45, 15, 2.4, 110)
    w = (0, 1.5, -1.2)[f % 3]
    g.part(g.limb([(18, 42), (18, 2)], 2.8, smooth=False), LEATHER, "round", bias=.4)
    g.part(g.poly([(18, -1), (21, 3), (18, 7), (15, 3)]), GOLD, "bevel", bevel=1.4, bias=.5)
    g.part(g.limb([(10, 8), (39, 8)], 2.2, smooth=False), GOLD, "round", bias=.1)
    g.part(g.poly([(20, 9), (38, 9), (38 + w, 20), (39 + w * 1.4, 32), (35.4 + w, 28), (33 + w, 35), (29.6 + w, 29.6), (26 + w, 36), (23.4 + w * .6, 30), (20.4 + w * .4, 33), (20, 20)]), CAPE, "round", gain=1.1, bias=.2)
    g.crease([(25, 10), (25 + w * .5, 20), (25 + w, 30)], -1)
    g.crease([(33, 10), (33 + w * .5, 20), (34 + w, 30)], -1)
    for k in range(8):
        P = along(29 + w * .5, 18, k * 45)
        g.stroke([P(5, 0), P(7.4 if k % 2 == 0 else 6.2, 0)], "#ffe07a", smooth=False)
    g.part(g.ell(29 + w * .5, 18, 3.8), SUN, "round", bias=.5, shadow=False)
    # the lantern
    g.stroke([(10.5, 9), (10.5, 12)], "#c8882a", smooth=False)
    g.halo(10.5, 16.5, 8, "#ffd84e", 130)
    g.part(g.poly([(7.4, 13), (13.6, 13), (14.4, 21), (6.6, 21)]), GOLD, "bevel", bevel=1)
    g.part(g.poly([(8.8, 14.6), (12.2, 14.6), (12.6, 19.6), (8.4, 19.6)]), SUN, "round", bias=1.2, shadow=False, line=False)
    g.dots([(10 + (f == 1), 16), (10, 17), (11, 17)], "#ffffff")
    # rock, squared off by frost, snow along the tops
    for pts, b in (([(8, 45), (6, 38), (12, 33), (20, 35), (22, 45)], 0), ([(18, 45), (17, 36), (24, 31), (33, 35), (35, 45)], .2), ([(30, 45), (31, 39), (38, 36), (43, 41), (42, 45)], -.3)):
        g.part(g.poly(pts), CAIRN, "bevel", bevel=3, bias=b, gain=1.2)
    for pts in ([(6.4, 38.6), (12, 32.4), (19.6, 34.6), (15, 36.4), (12, 36), (9, 39)], [(17.4, 36.4), (24, 30.4), (32.6, 34.6), (28, 35.6), (25, 34.4), (21, 37)], [(31.4, 39.4), (38, 35.4), (42.4, 40.4), (37.4, 39)]):
        g.part(g.poly(pts), SNOW, "round", bias=.9, line=False)
    return g.image()


def band_icon():
    """The First Climber's Band, the white bag (16x16): a plain ring worn bright, the sun coming up
    over it for a stone."""
    g = Figure(16, 16)
    for k, ln in ((-2, 3.4), (-1, 4.6), (0, 5.4), (1, 4.6), (2, 3.4)):
        P = along(8, 6, k * 34)
        g.stroke([P(3.4, 0), P(ln + 1, 0)], "#ffe07a" if k % 2 else "#ffffff", smooth=False)
    g.part(g.ring(8, 10.2, 4.4, 2.6, ry=4), GOLD, "round", gain=1.2, bias=.1)
    g.part(g.ell(8, 5.6, 3), SUN, "round", bias=.6)
    g.dots([(7, 4), (6, 5)], "#ffffff")
    g.dots([(4, 9), (4, 10)], "#ffffff")
    g.dots([(8, 14), (10, 13)], "#3c8cf0")
    return g.image()


# ---- the floor ----

N = TILE * SPAN
ROSE = [rgb(c) for c in ("#33233f", "#4a3252", "#634363", "#7e5874", "#a07888")]


def _vein(out, seed, n, c, hi):
    """Gold in the cracks, wrapped."""
    rnd = random.Random(seed)
    for _ in range(n):
        x, y, a = rnd.random() * N, rnd.random() * N, rnd.random() * 6.28
        for i in range(rnd.randrange(14, 34)):
            a += (rnd.random() - .5) * .9
            x, y = x + math.cos(a), y + math.sin(a)
            out[int(y) % N, int(x) % N] = rgb(hi if i % 7 == 3 else c)
    return out


def stone():
    """Great slabs of the summit's rock, rose in the early light, gold run into the cracks."""
    plates = [(0, 0, 32, 32), (32, 0, 32, 16), (32, 16, 32, 32), (0, 32, 16, 32), (16, 32, 16, 16), (16, 48, 48, 16)]
    out = _stone(101, plates, ROSE, "#1e1428", wear=.8)
    return _cut(_vein(out, 3, 4, "#c8883a", "#ffe07a"))


def snow():
    """Its edge: snow blown up against the drop, blue in its hollows."""
    out, v = _liquid(102, ("#8ca0d0", "#b0c4e8", "#d4e4fa", "#f2f8ff", "#ffffff"), stretch=(3, 6), k=8, base=2.0)
    rnd = random.Random(12)
    for _ in range(18):
        x, y = rnd.randrange(N), rnd.randrange(N)
        out[y, x] = rgb("#ffffff")
        out[(y + 1) % N, (x + 1) % N] = rgb("#8ca0d0")
    for x0, y0 in ((9, 22), (44, 50), (52, 10)):
        # stone showing through
        for j in range(-3, 4):
            for i in range(-5, 6):
                if (i / 5.4) ** 2 + (j / 3) ** 2 <= 1:
                    out[(y0 + j) % N, (x0 + i) % N] = ROSE[3 if j < -1 else 2 if j < 2 else 1]
    return _cut(out)


def sigil():
    """The tower's last mark: a chain of gold diamonds let into darker stone. The stone stays dim, so
    that his shots, gold themselves, are what's bright."""
    out = _stone(103, _brick(N, 16, 16), [rgb(c) for c in ("#2c1c38", "#3e2a46", "#523a54", "#684c62", "#846478")], "#1a1022", wear=.8)
    for j in range(4):
        for i in range(4):
            x, y = i * 16 + 8, j * 16 + 8
            for dx in range(-6, 7):
                for dy in range(-6, 7):
                    d = abs(dx) + abs(dy)
                    if d == 6:
                        out[(y + dy) % N, (x + dx) % N] = rgb("#e8b050" if dy < 0 else "#a8682c")
                    elif d == 7 and dy > 0:
                        out[(y + dy) % N, (x + dx) % N] = rgb("#1a1022")
                    elif d <= 1:
                        out[(y + dy) % N, (x + dx) % N] = rgb("#ffe8a8" if d == 0 else "#c8883a")
    return _cut(out)


def step():
    """The last stair: treads of pale stone, the light on the lip of each, shadow under it."""
    out = _stone(104, [(0, k * 8, 64, 8) for k in range(8)], [rgb(c) for c in ("#4e3858", "#6c4e6a", "#8c6c7c", "#ac8a8c", "#ccaca0")], "#33233f", wear=.7)
    for k in range(8):
        y = k * 8
        for x in range(N):
            out[y, x] = rgb("#f0d0b0" if (x * 7 + k * 5) % 11 else "#ffe07a")
            if (x + k * 21) % 32 == 0:
                for d in range(8):
                    out[(y + d) % N, x] = rgb("#5c4060")
    return _cut(out)


def crown():
    """The very top: white stone the sun has got to first, its joints gold."""
    out = _stone(105, [(0, 0, 32, 32), (32, 0, 32, 32), (16, 32, 32, 32), (48, 32, 32, 32)], [rgb(c) for c in ("#7c6478", "#988090", "#b49ca4", "#d0bab8", "#ecdcd0")], "#a8682c", wear=.6)
    return _cut(_vein(out, 9, 3, "#f0b84c", "#ffffff"))


def tiles():
    """ground name -> its picture's tiles, row by row"""
    return {"Summit Stone": stone(), "Summit Snow": snow(), "Summit Sigil": sigil(), "Ascent Step": step(), "Crown Stone": crown()}


def kit_rows():
    """Everything else, for a look at it."""
    m = memories()
    return [[e(0) for e in EMBLEMS] + [banner(0), banner(1), band_icon(), light(0), light(1), iron(0), iron(1, True)], [q[0] for q in m[:5]], [q[0] for q in m[5:]]]
