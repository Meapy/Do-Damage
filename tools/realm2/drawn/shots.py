"""The shots of Realm 2's own monsters, 32x32, three frames each, pointing right
(tools/build_realm2.py). Here are the forms many of them share (a shard, an orb, a fireball, a
sword's slash...) and the first lands' shots; shots2.py has the rest and SHOTS, the list of all.

What a shot does can be told from its shape: long and sharp flies straight at you, round comes in
rings, a wide crescent passes through people (the MultiHit ones). Nothing is see-through: the client
draws black under every see-through pixel."""
import math

from crucible.caedryn import along
from crucible.forge import Figure, ramp
from .kit import (BLUE, BONE, BRONZE, CORAL, CRIMSON, CYAN, DARK, FIRE, FLESH, GHOST, GOLD, GREY, IRON, LEAF, LEATHER, MOSS, NAVY,
                  ORANGE, PINK, PLUM, RED, SAND, SCLERA, SKY, SPECTRE, STEEL, STONE, TEAL, VIOLET, WHITE, WOOD, YELLOW)

JADE = ramp("#032014", "#0c5a3a", "#1e9c62", "#58d894", "#b8ffd0", "#ffffff")
AZURE = ramp("#081a5c", "#1a4cc8", "#3c8cfc", "#7cc8ff", "#d0f0ff", "#ffffff")
AMETHYST = ramp("#220a54", "#5c22b4", "#9c50f4", "#cc94ff", "#f0dcff", "#ffffff")
RUBY = ramp("#3c0210", "#980a28", "#e82848", "#ff7480", "#ffd0cc", "#ffffff")
FOAM = ramp("#063c54", "#1480a4", "#3cc0d8", "#90f0f0", "#e4ffff", "#ffffff")
INKY = ramp("#04020c", "#120a24", "#241640", "#3e2a64", "#6e54a0", "#b8a0ec")
TOXIC = ramp("#0e2404", "#2e6410", "#62ac1c", "#a8ec3c", "#e8ff9c", "#ffffff")
MAGENTA = ramp("#340424", "#8c1064", "#dc34a0", "#ff80cc", "#ffd0f0", "#ffffff")


def cell():
    return Figure(32, 32)


# ------------------------------------------------------------------------------------------------
# the forms


def glint(g, x, y, r=2, c="#ffffff"):
    g.stroke([(x - r, y), (x + r, y)], c, smooth=False)
    g.stroke([(x, y - r), (x, y + r)], c, smooth=False)


def streaks(g, f, cols, n=3, x0=9, spread=3.6, ln=6):
    """Lines of speed behind it, running."""
    for k in range(n):
        y = 15.5 + (k - (n - 1) / 2) * spread
        q = ln + ((k + f) % 3) * 2
        g.stroke([(x0 - abs(k - (n - 1) / 2), y), (max(0, x0 - q), y)], cols[k % len(cols)], smooth=False)


def tail(g, f, mat, x=14, y=16, ln=13, w=9, n=3, bias=-.4):
    """What a flying light trails behind it: tongues, licking."""
    for k in range(n):
        o = (k - (n - 1) / 2) * w * .62
        wag = math.sin(f * 2.09 + k * 1.7) * 1.8
        q = ln * (1 - .32 * abs(k - (n - 1) / 2) / max(1, (n - 1) / 2)) + ((k + f) % 3) - 1
        g.part(g.limb([(x, y + o * .7), (x - q * .5, y + o * .84 - wag * .5), (x - q, y + o * .62 + wag)], [w * .62, w * .42, .8]), mat, "round", bias=bias, line=False, shadow=False)


def orb(f, mat, back=None, r=9.0, x=19, core="#ffffff", ln=15, swirl=2, extra=None):
    """A ball of light with its own weather turning in it."""
    g = cell()
    tail(g, f, back or mat, x - 3, 16, ln, r * 1.05)
    g.part(g.ell(x, 16, r), mat, "round", bias=-.2)
    for k in range(swirl):
        a = f * 120 / swirl + k * 360 / swirl
        P = along(x, 16, a)
        g.crease([P(r * .8, 0), P(r * .62, r * .5), P(r * .1, r * .62)], 2)
        g.crease([P(r * .5, -r * .5), P(r * .2, -r * .2)], -1)
    if core:
        g.part(g.ell(x, 16, r * .4), mat, "round", bias=1.6, line=False, shadow=False)
        g.dots([(x - 1, 15), (x, 15), (x - 1, 16), (x, 16)], core)
    if extra:
        extra(g, x, 16, r, f)
    return g.image()


def shard(f, mat, deep=None, w=6.4, x0=4, wings=True, glow="#ffffff", trail=None):
    """A long crystal lying along its flight, lit above its ridge."""
    g = cell()
    deep = deep or mat
    if trail:
        streaks(g, f, trail)
    if wings:
        for a in (-130, -50):
            P = along(11, 16, a)
            q = 12.4 + (f == 1)
            g.part(g.poly([P(0, -2.6), P(q * .7, -2), P(q, 0), P(q * .7, 2), P(0, 2.6)]), deep, "bevel", bevel=1.4, bias=.2)
    top = [(x0, 15), (x0 + 6, 16 - w), (21, 16 - w * .92), (31.6, 16), (21, 16 + w * .92), (x0 + 6, 16 + w)]
    g.part(g.poly(top), mat, "flat", bias=.8)
    g.part(g.poly([(x0, 16.4), (31.6, 16), (21, 16 + w * .92), (x0 + 6, 16 + w)]), mat, "flat", bias=-1.1, line=False, shadow=False)
    g.part(g.poly([(x0 + 6, 16 - w), (12, 16), (x0 + 6, 16 + w), (x0, 15.6)]), mat, "flat", bias=-.4, line=False, shadow=False)
    g.stroke([(12, 15.5), (28, 15.5)], glow, smooth=False)
    g.stroke([(12, 12.6), (17 + f * 2, 12.6)], glow, smooth=False)
    return g.image()


def bolt(f, mat, head=None, w=5.0, ln=20):
    """A dart of light: a bright point, a tail thinning to nothing."""
    g = cell()
    for k, s in ((0, -1), (1, 1)):
        g.part(g.limb([(22, 16 + s * 2), (14, 16 + s * (4 + (f + k) % 3 * .6)), (22 - ln * .9, 16 + s * (3 + (f + k) % 3))], [w * .8, w * .5, .7]), mat, "round", bias=-.7, line=False, shadow=False)
    g.part(g.poly([(24 - ln, 16), (16, 16 - w * .8), (24, 16 - w), (31.6, 16), (24, 16 + w), (16, 16 + w * .8)], smooth=False), head or mat, "bevel", bevel=2.6, bias=.3)
    g.part(g.poly([(14, 16), (23, 16 - w * .42), (29, 16), (23, 16 + w * .42)]), head or mat, "flat", bias=1.8, line=False, shadow=False)
    g.dots([(22 + f, 15), (23 + f, 15), (24 + f, 15)], "#ffffff")
    return g.image()


def fireball(f, mat=FIRE, back=None, r=8.4, x=21, face=None, tongues=4):
    """Fire with a head to it."""
    g = cell()
    tail(g, f, back or mat, x, 16, 20, r * 1.16, tongues, -.9)
    tail(g, f + 1, mat, x + 1, 16, 14, r * .9, 3, .1)
    g.part(g.ell(x, 16, r, r * .96), mat, "round", bias=.1, line=False)
    g.part(g.ell(x + 1.6, 16, r * .62, r * .6), mat, "round", bias=1.4, line=False, shadow=False)
    if face:
        face(g, x + 1, 16, f)
    else:
        g.dots([(x + 2, 14), (x + 3, 14), (x + 3, 15), (x + 2, 15)], "#ffffff")
    return g.image()


def slash(f, mat, edge="#ffffff", back=None, r=14.0, w=8.0, lines=3):
    """The arc a blade leaves in the air, thin at its horns, its edge the brightest."""
    g = cell()
    cx = 15.4
    for k in range(lines):
        y = 16 + (k - (lines - 1) / 2) * 6.4
        q = 9 + (k + f) % 3 * 2.4 - abs(k - (lines - 1) / 2) * 1.6
        g.part(g.poly([(21, y - 1.8), (21 - q - 4, y - .3), (21, y + 1.8)]), back or mat, "flat", bias=-1.2, line=False, shadow=False)
    out = [(cx + math.cos(math.radians(a)) * r * 1.06, 16 + math.sin(math.radians(a)) * r) for a in range(-104, 105, 13)]
    inn = [(cx - w + math.cos(math.radians(a)) * r * 1.02, 16 + math.sin(math.radians(a)) * r * .86) for a in range(78, -79, -13)]
    g.part(g.poly(out + inn), mat, "bevel", bevel=4.4, bias=.2, grad=(1, 0, .5))
    for d in (.6, 1.6):
        pts = [(cx - d + math.cos(math.radians(a)) * r * 1.04, 16 + math.sin(math.radians(a)) * (r - 1)) for a in range(-78 + int(d * 16), 79 - int(d * 16), 6)]
        g.stroke(pts, edge, smooth=False)
    a = (-46, 0, 46)[f]
    glint(g, cx + math.cos(math.radians(a)) * (r - 2), 16 + math.sin(math.radians(a)) * (r - 2), 2, edge)
    return g.image()


def wave(f, mat, n=3, mats=None, thick=4.2):
    """Rings of sound (or light) spreading as they go: the front one the widest."""
    g = cell()
    for k in range(n):
        r = 6 + k * 4.4 + (f - 1) * .6
        x = 9 + k * 5
        w = thick * (.62 + .2 * k)
        out = [(x + math.cos(math.radians(a)) * r * .72, 16 + math.sin(math.radians(a)) * r) for a in range(-84, 85, 12)]
        inn = [(x - w + math.cos(math.radians(a)) * r * .72, 16 + math.sin(math.radians(a)) * r * .9) for a in range(72, -73, -12)]
        g.part(g.poly(out + inn), (mats or [mat] * n)[k], "bevel", bevel=1.8, bias=(-.6, 0, .6)[k] + ((k + f) % 3 == 0) * .5)
    return g.image()


def arrow(f, head=STEEL, shaft=WOOD, fletch=WHITE, trail=("#ffffff",), size=6.0):
    g = cell()
    streaks(g, f, trail, 2, 6, 8, 3)
    g.part(g.limb([(3, 16), (24, 16)], 2.6, smooth=False), shaft, "round", bias=.4)
    for s in (-1, 1):
        for k in range(3):
            x = 2 + k * 3.4
            g.part(g.poly([(x + 3.4, 16 + s), (x - 1 + (f == 1) * .6, 16 + s * 6.4), (x + 2.4, 16 + s * 6.4), (x + 6.4, 16 + s)]), fletch, "bevel", bevel=1, bias=.3 - .8 * (s > 0), shadow=False)
    g.part(g.poly([(20, 16), (18.4, 16 - size), (31.8, 16), (18.4, 16 + size)]), head, "flat", bias=.9)
    g.part(g.poly([(20, 16.2), (31.8, 16), (18.4, 16 + size)]), head, "flat", bias=-.9, line=False, shadow=False)
    g.stroke([(21, 15.5), (29, 15.5)], "#ffffff", smooth=False)
    return g.image()


def feather(f, mat, quill=BONE, bar=None):
    g = cell()
    b = (-1.2, 0, 1.2)[f]
    g.part(g.poly([(5, 17), (9, 10.4), (18, 7.6 + b * .3), (27, 9.4 + b), (31.4, 14.6 + b), (25, 20.4), (16, 23), (9, 21)], smooth=True), mat, "bevel", bevel=3, bias=.2)
    if bar:
        for x in (14, 20, 26):
            g.part(g.poly([(x - 2, 8.6), (x + 1, 8.4), (x + 2.6, 15), (x + .4, 21.4 - (x - 14) * .1), (x - 2.4, 22), (x - .4, 15)]) & g.poly([(5, 17), (9, 10.4), (18, 7.6), (27, 9.4 + b), (31.4, 14.6 + b), (25, 20.4), (16, 23), (9, 21)], smooth=True), bar, "flat", bias=.2, line=False, shadow=False)
    for x, s in ((12, -1), (17, -1), (22, -1), (12, 1), (17, 1), (22, 1)):
        g.crease([(x, 16), (x + 4.6, 16 + s * 6)], -1, smooth=False)
    g.part(g.limb([(0, 17), (14, 16), (28, 14.6 + b)], [2.2, 1.8, .8]), quill, "round", bias=.6, shadow=False)
    return g.image()


def star(f, mat, back=None, n=4, r=14.6, inner=.38, core=None, turn=9):
    """A star, a darker one turned behind it (SPIN)."""
    g = cell()
    if back:
        P = [along(16, 16, 180 / n + f * turn + k * 180 / n)(r * .82 if k % 2 == 0 else r * .82 * inner * 1.2, 0) for k in range(2 * n)]
        g.part(g.poly(P), back, "bevel", bevel=2, bias=-.2)
    P = [along(16, 16, k * 180 / n)((r - (f == 1)) if k % 2 == 0 else r * inner, 0) for k in range(2 * n)]
    g.part(g.poly(P), mat, "bevel", bevel=3, bias=.3)
    for k in range(n):
        q = along(16, 16, k * 360 / n)
        g.stroke([q(2, 0), q(r * .62, 0)], tuple(mat[-2]), smooth=False)
    if core:
        g.part(g.ell(16, 16, r * .3), core, "round", bias=.6)
    g.dots([(15, 15), (16, 15), (15, 16), (16, 16)], "#ffffff")
    return g.image()


def drop(f, mat, r=8.0, spots=None, bubbles=True):
    """A gob of something, stretching as it flies, drops shaken off behind."""
    g = cell()
    w = (0, 1.4, -1.2)[f]
    g.part(g.poly([(1 + abs(w), 16 - w), (9, 12.6), (16, 16 - r), (24, 16 - r * .96), (30.4, 16), (24, 16 + r * .96), (16, 16 + r), (9, 19.4)], smooth=True), mat, "round", bias=.1)
    g.part(g.ell(20.4, 12.6, 4, 2.4, -14), mat, "flat", bias=2.2, line=False, shadow=False)
    if bubbles:
        for x, y, q in ((5, 8 + w, 2.4), (8, 25 - w, 2), (2.4, 22 + w, 1.6)):
            g.part(g.ell(x, y, q), mat, "round", bias=.5)
    for x, y in spots or ():
        g.part(g.ell(x, y, 1.8), mat, "round", bias=-1, shadow=False)
        g.px(x - 1, y - 1, "#ffffff")
    g.dots([(19, 11), (20, 11), (18, 12)], "#ffffff")
    return g.image()


def boulder(f, mat, crack=None, deep=None):
    """A lump of rock, what burns or glows in it showing through (SPIN)."""
    g = cell()
    out = [(9, 3), (20, 1.4), (29, 7), (31, 17), (26, 27), (15, 31), (5, 26), (1.4, 14)]
    g.part(g.poly(out), mat, "bevel", bevel=6, bias=.3)
    g.part(g.poly([(10, 5), (19, 3.4), (21, 11), (12, 14), (5, 13)]), mat, "flat", bias=.9, line=False, shadow=False)
    g.part(g.poly([(22, 19), (29, 17), (25, 26), (17, 28)]), deep or mat, "flat", bias=-1.3, line=False, shadow=False)
    for pts in ([(5, 13), (12, 14), (14, 21), (9, 27)], [(12, 14), (21, 11), (29, 15)], [(14, 21), (22, 19), (26, 26)], [(21, 11), (20, 3)]):
        if crack:
            g.stroke(pts, (crack[1], crack[0], crack[1])[f], smooth=False)
            g.stroke([(x, y + 1) for x, y in pts], crack[0], smooth=False)
        else:
            g.crease(pts, -2, smooth=False)
            g.crease([(x, y + 1) for x, y in pts], 1, smooth=False)
    if crack:
        g.dots([(12, 14), (13, 14), (14, 21), (21, 11), (21, 12)], "#ffffff" if f == 1 else crack[1])
    g.dots([(10, 7), (11, 6), (12, 6)], "#ffffff")
    return g.image()


def claw(f, mat, edge="#ffffff", n=3):
    """Raking claws: as many cuts in the air, side by side."""
    g = cell()
    for k in range(n):
        o = (k - (n - 1) / 2) * 9
        x = 2 + abs(k - (n - 1) / 2) * 3 - (k + f) % 3
        r = 24 - abs(o) * .2
        pts = [(x, 16 + o - 4.4), (x + r * .5, 16 + o - 4.6), (x + r + 5, 16 + o + 3.4), (x + r * .5, 16 + o + .6), (x + 3, 16 + o - 1)]
        g.part(g.poly(pts, smooth=False), mat, "bevel", bevel=1.8, bias=.4 - .2 * k)
        g.stroke([(x + 4, 16 + o - 3.6), (x + r * .5, 16 + o - 3.6), (x + r + 2, 16 + o + 1.8)], edge, smooth=True)
    return g.image()


def shield(f, mat, trim=GOLD, emblem=None):
    """A shield thrown edge on to nothing: wide enough to pass through a crowd."""
    g = cell()
    streaks(g, f, (tuple(trim[3]), tuple(trim[4])), 3, 6, 7, 3)
    out = [(6, 4), (16, 2), (24, 4), (29, 9), (31.4, 16), (29, 23), (24, 28), (16, 30), (6, 28), (8.4, 16)]
    g.part(g.poly(out), trim, "bevel", bevel=2.4, bias=.3)
    inn = [(9, 7), (16, 5), (22.6, 6.6), (26.4, 10.4), (28.4, 16), (26.4, 21.6), (22.6, 25.4), (16, 27), (9, 25), (11, 16)]
    g.part(g.poly(inn), mat, "bevel", bevel=4, bias=.2)
    if emblem:
        emblem(g, 18, 16, f)
    g.stroke([(14 + f * 3, 7), (11 + f * 3, 11)], "#ffffff", smooth=False)
    return g.image()


def lance(f, mat, shaft=None, w=5.4, barbs=True, trail=None):
    """A spear thrown hard: a long head, two barbs swept back."""
    g = cell()
    if trail:
        streaks(g, f, trail, 3, 6, 4.4, 3)
    g.part(g.limb([(0, 16), (18, 16)], 3, smooth=False), shaft or mat, "round", bias=.2)
    if barbs:
        for s in (-1, 1):
            g.part(g.poly([(17, 16), (9 + (f == 1), 16 + s * 9), (13.4, 16 + s * 8), (23, 16 + s * 3)]), mat, "bevel", bevel=1.4, bias=.2 - .7 * (s > 0))
    g.part(g.poly([(13, 16), (17, 16 - w), (23, 16 - w * .74), (31.8, 16), (23, 16 + w * .74), (17, 16 + w)]), mat, "flat", bias=.8)
    g.part(g.poly([(13, 16.2), (31.8, 16), (23, 16 + w * .74), (17, 16 + w)]), mat, "flat", bias=-1, line=False, shadow=False)
    g.stroke([(15, 15.5), (29, 15.5)], "#ffffff", smooth=False)
    if f == 1:
        glint(g, 24, 13, 2)
    return g.image()


def glaive(f, mat, hub=GOLD, n=3, r=15.2):
    """Curved blades round a hub (SPIN)."""
    g = cell()
    for k in range(n):
        P = along(16, 16, k * 360 / n)
        g.part(g.poly([P(1, -5), P(r * .5, -7.6), P(r * .92, -4.6), P(r * 1.04, 3), P(r * .72, -.4), P(r * .4, .6), P(2, 5)]), mat, "bevel", bevel=2.2, bias=.4)
        g.stroke([P(4, -6), P(r * .5, -6.8), P(r * .88, -4), P(r, 1)], "#ffffff", smooth=True)
    g.part(g.ell(16, 16, 4.6), hub, "round", bias=.3)
    g.part(g.ell(16, 16, 1.8), mat, "round", bias=(.4, 1.2, .8)[f], shadow=False)
    glint(g, *along(16, 16, (20, 140, 260)[f])(9, -5), 1)
    return g.image()


def cloud(f, mat, face=None, bits=None):
    """A puff of something you shouldn't breathe, rolling over itself (SPIN, slowly)."""
    g = cell()
    for k in range(6):
        P = along(16, 16, k * 60 + f * 12)
        q = 5.6 + (k * 7 + f) % 3 * .7
        g.part(g.ell(*P(9, 0), q), mat, "round", bias=(-.6, .1, -.2)[k % 3], line=k % 2 == 0, shadow=False)
    g.part(g.ell(16, 16, 9), mat, "round", bias=.5, line=False, shadow=False)
    for k in range(3):
        P = along(16, 16, k * 120 + f * 40)
        g.crease([P(2, 0), P(6, 3), P(8, 8)], -1)
    for k, c in enumerate(bits or ()):
        P = along(16, 16, k * 95 + f * 30)
        g.part(g.ell(*P(7.4, 0), 1.7), c, "round", bias=.8, shadow=False)
    if face:
        face(g, 16, 16, f)
    return g.image()


def skull(g, x, y, s=1.0, mat=BONE, eye=None, jaw=0.0):
    """A skull looking right, its middle at (x, y)."""
    if jaw is not None:
        g.part(g.poly([(x - 2 * s, y + 4 * s), (x + 6 * s, y + 3.4 * s), (x + 6.6 * s, y + (6.4 + jaw) * s), (x + 1 * s, y + (8 + jaw) * s), (x - 3 * s, y + (6 + jaw) * s)]), mat, "bevel", bevel=1.4, bias=-.2)
    g.part(g.poly([(x - 8 * s, y - 1 * s), (x - 5 * s, y - 7 * s), (x + 2 * s, y - 8 * s), (x + 7.4 * s, y - 4 * s), (x + 8.4 * s, y + 1 * s), (x + 7 * s, y + 5 * s), (x - 1 * s, y + 5 * s), (x - 6 * s, y + 4 * s)], smooth=True), mat, "round", bias=.4)
    for dx in (0, 5.4):
        g.part(g.ell(x + dx * s, y - 1 * s, (2.4 if dx == 0 else 1.9) * s, 2.5 * s), DARK, "flat", bias=-1, line=False, shadow=False)
        if eye:
            g.dots([(x + dx * s, y - 1), (x + dx * s, y - 2)], eye)
    g.part(g.poly([(x + 3.4 * s, y + 3 * s), (x + 4.6 * s, y + 1 * s), (x + 5.4 * s, y + 3 * s)]), DARK, "flat", bias=-1, line=False, shadow=False)
    for k in range(3):
        g.stroke([(x + (0 + k * 2.4) * s, y + 4.4 * s), (x + (0 + k * 2.4) * s, y + 5 * s)], "#3a2c20", smooth=False)


# ------------------------------------------------------------------------------------------------
# the Cubic Expanse


def _cube(g, x, y, r, mat, turn=0.0, bias=0.0):
    """A cube seen from a corner: three faces, each its own light."""
    q = [along(x, y, turn + k * 60)(r, 0) for k in range(6)]
    c = (x, y)
    g.part(g.poly(q), mat, "flat", bias=bias)
    for idx, b in (((5, 0, 1), 1.6), ((1, 2, 3), -1.5), ((3, 4, 5), .1)):
        g.part(g.poly([q[i] for i in idx] + [c]), mat, "flat", bias=bias + b, line=False, shadow=False)
    for k in (1, 3, 5):
        g.stroke([c, q[k]], tuple(mat[-2]), smooth=False)


def cube_bolt(f):
    g = cell()
    streaks(g, f, ("#7cc8ff", "#d0f0ff"), 3, 11, 5)
    _cube(g, 8.6, 9.4 + f % 2, 3.4, BLUE, f * 20, -.3)
    _cube(g, 7, 23.4 - f % 2, 2.8, BLUE, f * 30, -.3)
    _cube(g, 20.4, 16, 10.4, AZURE, f * 20, 0)
    return g.image()


def prism_shard(f):
    return shard(f, SKY, AMETHYST, 6.2, 3, True, "#ffffff", ("#84bcff", "#cc94ff"))


def lattice_bolt(f):
    """Rhombs of cyan light, nose to tail."""
    g = cell()
    for x, r, b in ((4, 3.4, -.8), (10.4, 5.4, -.3), (20.6, 9.6, .3)):
        r += (f == (0, 1, 2)[int(x) % 3]) * .6
        q = [(x - r, 16), (x, 16 - r * .84), (x + r * 1.14, 16), (x, 16 + r * .84)]
        g.part(g.poly(q), CYAN, "flat", bias=b + .4)
        g.part(g.poly([q[0], q[2], q[3]]), CYAN, "flat", bias=b - 1.2, line=False, shadow=False)
        g.part(g.poly([(x - r * .4, 16), (x, 16 - r * .36), (x + r * .5, 16), (x, 16 + r * .36)]), CYAN, "flat", bias=2.2, line=False, shadow=False)
    return g.image()


def cube_star(f):
    g = cell()
    for k in range(4):
        P = along(16, 16, k * 90 + 45)
        g.part(g.poly([P(3, -2.6), P(13 - (f == 1), 0), P(3, 2.6)]), BLUE, "bevel", bevel=1.2, bias=.2)
    for k in range(4):
        P = along(16, 16, k * 90)
        g.part(g.poly([P(3, -4), P(15.4, 0), P(3, 4)]), SKY, "bevel", bevel=1.6, bias=.4)
    _cube(g, 16, 16, 6.6, AZURE, f * 20, .2)
    return g.image()


def cube_orb(f):
    """A cube's bare edges with a light caught inside."""
    g = cell()
    g.part(g.ell(16, 16, 7), CYAN, "round", bias=.6)
    g.dots([(14, 14), (15, 14), (14, 15), (15, 15)], "#ffffff")
    q = [along(16, 16, f * 20 + k * 60)(14.6, 0) for k in range(6)]
    for k in range(6):
        g.part(g.limb([q[k], q[(k + 1) % 6]], 2.8, smooth=False), AZURE, "round", bias=.2 + (k in (0, 5)) * .7 - (k in (2, 3)) * .8, shadow=False)
    for k in (1, 3, 5):
        g.part(g.limb([q[k], (16, 16)], 1.6, smooth=False), AZURE, "round", bias=.9, shadow=False)
    for k in range(6):
        g.part(g.ell(*q[k], 2), SKY, "round", bias=.8, shadow=False)
    return g.image()


def hypercube(f):
    """A cube within a cube, one turning as the other stands."""
    g = cell()
    a = [along(16, 16, 45 + k * 90 + f * 10)(15.2, 0) for k in range(4)]
    b = [along(16, 16, 45 + k * 90 - f * 20)(7.4, 0) for k in range(4)]
    g.part(g.poly(a), VIOLET, "flat", bias=-1.2)
    for k in range(4):
        g.part(g.poly([a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]]), VIOLET, "flat", bias=(-.6, -1.6, -.9, .2)[k], shadow=False)
    for k in range(4):
        g.part(g.limb([a[k], a[(k + 1) % 4]], 2.4, smooth=False), AMETHYST, "round", bias=.3, shadow=False)
        g.part(g.limb([a[k], b[k]], 1.5, smooth=False), AMETHYST, "round", bias=.7, shadow=False)
    g.part(g.poly(b), AMETHYST, "bevel", bevel=2, bias=.9)
    g.dots([(15, 15), (16, 15), (15, 16), (16, 16)], "#ffffff")
    return g.image()


def warden_plate(f):
    def emblem(g, x, y, f):
        _cube(g, x, y, 6.4, CYAN, 0, (.1, .6, .2)[f])
    return shield(f, BLUE, STEEL, emblem)


# ------------------------------------------------------------------------------------------------
# the Watching Dark


def pentagram(f):
    g = cell()
    q = [along(16, 16, k * 72 + 0)(12.6, 0) for k in range(5)]
    g.part(g.ring(16, 16, 13.4, 3.4), CRIMSON, "round", bias=.2)
    for k in range(5):
        g.part(g.limb([q[k], q[(k + 2) % 5]], 2.6, smooth=False), RUBY, "round", bias=(.5, 1, .2)[f], shadow=False)
    g.part(g.ell(16, 16, 3.4), RUBY, "round", bias=1.3)
    for k in range(5):
        g.px(*q[k], "#ffffff" if (k + f) % 2 else "#ffd0cc")
    return g.image()


def hex_flame(f):
    def eye(g, x, y, f):
        g.part(g.ell(x, y, 5, 4), YELLOW, "round", bias=.3, shadow=False)
        g.part(g.ell(x + .6, y, 1.2, 3.6), DARK, "flat", bias=-1, line=False, shadow=False)
        g.px(x - 2, y - 2, "#ffffff")
    return fireball(f, RUBY, CRIMSON, 8.6, 21, eye)


def gaze(f):
    """An eye torn loose, its nerves streaming."""
    g = cell()
    for k in range(4):
        w = math.sin(f * 2.09 + k * 1.5) * 2
        y = 10 + k * 4
        g.part(g.limb([(14, y), (7, y + (k - 1.5) * 1.2 - w), (0 + k % 2 * 2, y + (k - 1.5) * 2 + w)], [3, 2.2, .8]), FLESH, "round", bias=.2 - k * .2)
    g.part(g.ell(20.4, 16, 11), SCLERA, "round", bias=-.1)
    for pts in ([(10, 12), (14, 11), (16, 9)], [(10, 20), (14, 22), (17, 24)], [(10, 16), (13, 17)], [(14, 7), (17, 8)]):
        g.stroke(pts, "#d8384c", smooth=False)
    g.part(g.ell(24.4, 16, 6, 6.6), RUBY, "round", bias=.4)
    g.part(g.ell(25.6, 16, 2.8, 3.6), DARK, "flat", bias=-1.2, line=False, shadow=False)
    g.dots([(22, 12), (23, 12), (22, 13), (27, 18 + (f == 1))], "#ffffff")
    return g.image()


def blinding_eye(f):
    """An eye whose pupil is a star: look at it and you'll see nothing else."""
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45 + f * 15)
        g.part(g.poly([P(8, -2.4), P(15.4 - (k + f) % 2 * 2, 0), P(8, 2.4)]), AMETHYST, "bevel", bevel=1.2, bias=.3 - (k % 2) * .7)
    g.part(g.ell(16, 16, 10.4), VIOLET, "round", bias=-.2)
    g.part(g.poly([(5.6, 16), (11, 10.8), (21, 10.8), (26.4, 16), (21, 21.2), (11, 21.2)], smooth=True), SCLERA, "round", bias=.5)
    g.part(g.ell(16, 16, 5), AMETHYST, "round", bias=.2, shadow=False)
    P = [along(16, 16, k * 45)(4.4 if k % 2 == 0 else 1.4, 0) for k in range(8)]
    g.part(g.poly(P), DARK, "flat", bias=-1.4, line=False, shadow=False)
    g.dots([(13, 13), (14, 13)], "#ffffff")
    return g.image()


def dark_tear(f):
    def rim(g, x, y, r, f):
        g.stroke([(x - 5, y - 6), (x, y - 8), (x + 5, y - 6), (x + 8, y - 1)], "#cc94ff")
        P = along(x, y, f * 120)
        g.dots([P(4, 0), P(-4, 3), P(-1, -5)], "#f0dcff")
    g = orb(f, INKY, VIOLET, 9.6, 20, None, 19, 3, rim)
    return g


def blood_thorn(f):
    return shard(f, RUBY, CRIMSON, 5.6, 2, True, "#ffd0cc", ("#e82848", "#980a28"))


# ------------------------------------------------------------------------------------------------
# the Lost Lands


def _rune(g, x, y, f, c="#7ce8ff"):
    c = (c, "#ffffff", c)[f]
    g.stroke([(x, y - 4), (x, y + 4)], c, smooth=False)
    g.stroke([(x, y - 4), (x + 3, y - 1)], c, smooth=False)
    g.stroke([(x, y + 1), (x + 3, y - 1)], c, smooth=False)


def sentry_slash(f):
    return slash(f, FOAM, "#ffffff", STEEL)


def relic_shard(f):
    g = cell()
    streaks(g, f, ("#7ce8ff", "#c8f8ff"), 3, 8, 4.6)
    g.part(g.poly([(4, 12), (9, 7), (19, 8), (23, 10), (31.6, 16.4), (22, 21), (14, 25), (6, 22), (7, 17)]), STONE, "bevel", bevel=3.4, bias=.4)
    g.crease([(9, 21), (13, 17), (12, 12)], -1, smooth=False)
    _rune(g, 16, 16, f)
    g.stroke([(24, 15), (28, 16)], "#ffffff", smooth=False)
    return g.image()


def spectral_arrow(f):
    return arrow(f, FOAM, SKY, GHOST, ("#90f0f0", "#e4ffff"), 6.6)


def wail(f):
    """A face with a scream going through it."""
    g = cell()
    w = (0, 1.8, -1.6)[f]
    g.part(g.poly([(0, 9 + w), (8, 9), (14, 4.6), (23, 4), (30.4, 10), (31, 19), (26, 27), (17, 28), (10, 23), (1, 25 - w), (6, 19.6), (0, 17 + w * .5), (7, 14)], smooth=True), GHOST, "round", bias=.3)
    for x, r in ((18.6, 2.6), (25.4, 2.2)):
        g.part(g.ell(x, 12, r, 3.2), DARK, "flat", bias=-1, line=False, shadow=False)
        g.px(x, 12, "#7ce8ff")
    g.part(g.ell(22, 21, 3, 4 + (f == 1)), DARK, "flat", bias=-1, line=False, shadow=False)
    return g.image()


def ruin_stone(f):
    return boulder(f, STONE, ("#3cc0d8", "#90f0f0"), GREY)


def warlord_flail(f):
    """The ball off a flail, its broken chain after it (SPIN)."""
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45)
        g.part(g.poly([P(8, -2.8), P(15.6, 0), P(8, 2.8)]), STEEL, "bevel", bevel=1.2, bias=.4 - (k in (3, 4, 5)) * .8)
    g.part(g.ell(16, 16, 9.8), IRON, "round", bias=.4)
    for k in range(3):
        g.part(g.ell(*along(16, 16, k * 120 + 40)(5, 0), 1.7), STEEL, "round", bias=.6, shadow=False)
    g.stroke([(10, 13), (12, 10), (15, 8.6)], "#ffffff" if f == 1 else "#c8d4e2")
    return g.image()


def sentry_shield(f):
    return shield(f, NAVY, STEEL, lambda g, x, y, f: (g.part(g.poly([(x, y - 7), (x + 5, y), (x, y + 7), (x - 5, y)]), FOAM, "bevel", bevel=1.8, bias=(.1, .7, .3)[f]), g.px(x - 1, y - 3, "#ffffff")))


# ------------------------------------------------------------------------------------------------
# the Tidepools


def water_jet(f):
    g = cell()
    for s in (-1, 1):
        g.part(g.limb([(20, 16 + s * 3), (11, 16 + s * (6 + (f + (s > 0)) % 3)), (1, 16 + s * (4 + (f * 2) % 3))], [6, 4, 1]), TEAL, "round", bias=-.2 * s, line=False)
    g.part(g.poly([(0, 16), (9, 11), (19, 9.4), (27, 11.4), (31.8, 16), (27, 20.6), (19, 22.6), (9, 21)], smooth=True), FOAM, "round", bias=.2)
    for y, o in ((13, 0), (16, 1), (19, 2)):
        q = (f + o) % 3 * 3
        g.stroke([(7 + q, y), (14 + q, y - .4)], "#ffffff", smooth=False)
    for x, y, r in ((27, 11, 2.6), (30, 15, 2), (27, 21, 2.4)):
        g.part(g.ell(x, y, r), WHITE, "round", bias=.8, shadow=False)
    for x, y in ((5, 6 + f), (9, 26 - f), (13, 5)):
        g.part(g.ell(x, y, 1.6), FOAM, "round", bias=.8)
    return g.image()


def pincer(f):
    """A crab's claw, thrown and coming round again (SPIN)."""
    g = cell()
    o = (0, 1.2, .4)[f]
    g.part(g.limb([(3, 27), (9, 22)], [6, 7]), CORAL, "round", bias=-.2)
    g.part(g.poly([(7, 24), (4.6, 14), (10, 5 - o), (20, 1.6 - o), (30 - o, 4), (22, 7.4), (17.6, 12), (15.4, 18)], smooth=True), CORAL, "round", bias=.3)
    g.part(g.poly([(12, 27), (22, 26.4), (29.6 + o * .5, 19), (30.4, 10 + o), (25.6, 14.6), (19, 16.6), (13, 18)], smooth=True), CORAL, "round", bias=-.1)
    for x, y in ((19, 8), (21.6, 6), (22, 16), (25, 14)):
        g.part(g.ell(x, y, 1.3), BONE, "round", bias=1, shadow=False)
    g.dots([(9, 11), (10, 10), (11, 9), (12, 8)], "#ffffff")
    for x, y in ((8, 17), (11, 14), (10, 20)):
        g.px(x, y, "#ffe0c8")
    return g.image()


def kelp_twist(f):
    """Weed knotted round itself, whipping as it spins (SPIN)."""
    g = cell()
    for k in range(4):
        P = along(16, 16, k * 90 + (0, 8, 16)[f])
        g.part(g.limb([P(0, 0), P(6, 3.4), P(11, 2), P(15.4, -4)], [6, 5.4, 4, 1]), (LEAF, TEAL)[k % 2], "round", bias=.1)
        g.part(g.ell(*P(10, -2.2), 1.9), YELLOW, "round", bias=.1)
    g.part(g.ell(16, 16, 4.4), TEAL, "round", bias=.6)
    g.dots([(14, 14), (15, 14)], "#ffffff")
    return g.image()


def pearl(f):
    g = cell()
    streaks(g, f, ("#90f0f0", "#ffd0e0", "#e4ffff"), 3, 13, 5, 9)
    g.part(g.ell(21, 16, 9.8), WHITE, "round", bias=-.3)
    g.stroke([(15, 21), (20, 24), (26, 21)], "#ffd0e0"); g.stroke([(16, 22), (21, 23)], "#ffb0d0")
    g.stroke([(27, 11), (29, 16), (27, 20)], "#90f0f0")
    g.part(g.ell(17.6, 12, 3.4, 2.6, -30), WHITE, "flat", bias=2, line=False, shadow=False)
    if f == 1:
        glint(g, 17, 11, 3)
    return g.image()


def tide_orb(f):
    """The sea wound up into a ball."""
    g = cell()
    g.part(g.ell(16, 16, 14), TEAL, "round", bias=-.1)
    for k in range(4):
        P = along(16, 16, k * 90 + f * 30)
        g.part(g.poly([P(13.6, -3), P(13, 4), P(8, 8), P(2, 5), P(7, 4), P(10, 0)], smooth=True), FOAM, "bevel", bevel=1.6, bias=.3, shadow=False)
        g.stroke([P(13, 0), P(11.6, 4), P(8, 7)], "#ffffff")
    g.part(g.ell(16, 16, 3), BLUE, "round", bias=-.6, shadow=False)
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Wreck Coast


def cutlass_slash(f):
    return slash(f, STEEL, "#ffffff", SPECTRE)


def ship_hook(f):
    """A boathook's head, thrown (SPIN)."""
    g = cell()
    g.part(g.limb([(8, 28), (13, 20)], [5, 4.6]), WOOD, "round", bias=.2)
    g.part(g.poly([(9, 19), (17, 23), (15, 26), (7, 22)]), GOLD, "bevel", bevel=1, bias=.2)
    g.part(g.limb([(13, 21), (17, 12), (24, 11), (28, 17), (25, 24)], [4.4, 4.6, 4.8, 4, .8]), STEEL, "round", bias=.3)
    g.part(g.poly([(13, 14), (4, 8), (1.4, 2), (9, 4), (17, 9)]), STEEL, "bevel", bevel=2, bias=.6)
    g.stroke([(17, 10.6), (23, 9.4), (27, 13)], "#ffffff" if f == 1 else "#c8d4e2")
    return g.image()


def ghost_feather(f):
    return feather(f, GHOST, SPECTRE)


def cannonball(f):
    """Shot, still smoking from the gun."""
    g = cell()
    for x, y, r, b in ((3.6, 13 + f, 3, -.7), (6, 21 - f, 3.6, -.5), (9.4, 13, 4.6, 0), (10.6, 19.4, 4.6, .2)):
        g.part(g.ell(x, y, r), GREY, "round", bias=b, line=False, shadow=False)
    for s in (-1, 1):
        g.part(g.poly([(18, 16 + s * 9), (8 - f, 16 + s * 6.6), (17, 16 + s * 4)]), FIRE, "bevel", bevel=1, bias=-.2, line=False)
    g.part(g.ell(20.6, 16, 10.6), IRON, "round", bias=-.1)
    g.crease([(12, 20), (19, 23.6), (28, 21)], -1)
    g.part(g.ell(16.8, 11.8, 3.2, 2.4, -36), STEEL, "flat", bias=1.4, line=False, shadow=False)
    g.dots([(16, 11), (17, 11)], "#ffffff")
    return g.image()


def drowned_soul(f):
    def face(g, x, y, f):
        for dx in (-2, 3):
            g.part(g.ell(x + dx, y - 1.4, 1.7, 2.4), DARK, "flat", bias=-1, line=False, shadow=False)
        g.part(g.ell(x + .8, y + 4, 1.6, 1.6 + (f == 1)), DARK, "flat", bias=-1, line=False, shadow=False)
    return fireball(f, SPECTRE, TEAL, 9.4, 20, face, 4)


def ships_wheel(f):
    """The wheel of a ship that went down, still turning (SPIN)."""
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45)
        g.part(g.limb([P(3, 0), P(15.2, 0)], [2.2, 3.2], smooth=False), SPECTRE, "round", bias=.4 - (k % 2) * .5)
    g.part(g.ring(16, 16, 9.4, 4), SPECTRE, "round", bias=(.1, .5, .2)[f])
    g.part(g.ell(16, 16, 4), GOLD, "round", bias=.3)
    g.dots([(15, 15)], "#ffffff")
    return g.image()


def ink_jet(f):
    g = cell()
    tail(g, f, INKY, 22, 16, 21, 12, 3, .2)
    g.part(g.poly([(8, 16), (15, 9.4), (24, 9), (31.6, 16), (24, 23), (15, 22.6)], smooth=True), INKY, "round", bias=.4)
    g.stroke([(15, 11), (22, 10.4), (27, 13)], "#b8a0ec")
    for x, y, r in ((6, 7 + f, 1.9), (4, 25 - f, 1.7), (12, 27, 1.5), (13, 5, 1.4)):
        g.part(g.ell(x, y, r), INKY, "round", bias=.9)
    g.dots([(19, 12), (20, 12), (20, 13)], "#ffffff")
    return g.image()


def maelstrom(f):
    g = cell()
    g.part(g.ell(16, 16, 14.4), NAVY, "round", bias=.2)
    for k in range(3):
        P = along(16, 16, k * 120 + f * 40)
        g.part(g.limb([P(13.4, 0), P(10, 8), P(2, 9), P(-3, 4), P(0, 0)], [2.2, 3.4, 3, 2, 1]), SPECTRE, "round", bias=.3, shadow=False)
    g.part(g.ell(16, 16, 2.6), DARK, "flat", bias=-1, shadow=False)
    return g.image()
