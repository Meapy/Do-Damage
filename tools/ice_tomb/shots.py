"""The Ice Tomb's shots at 32x32, three frames each, pointing right (tools/build_ice_tomb.py; Realm 2's
frozen monsters and the Ringborn throw some of them too). What's aimed at you is long and sharp; what
comes in rings is round; the Oracle's are light, the Reaver's have an edge."""
import math

from crucible.caedryn import along
from crucible.forge import Figure, ramp
from ice_tomb.court import AURORA, DARK, DUSK, FROST, ICE, ICE_DEEP, MIDNIGHT, axe, glint, spire, star

GREEN = ramp(*AURORA, "#ffffff")
DUSKY = ramp(*DUSK, "#ffffff")
STEEL = ramp("#0a1024", "#2c3c60", "#5a729c", "#92accc", "#d0e0f0", "#ffffff")
GHOST = ramp("#1a1450", "#4438a0", "#7c78dc", "#b4b8ff", "#e6eaff", "#ffffff")


def _shot():
    return Figure(32, 32)


def _blade(g, pts, split, mat, bias=.8):
    """A crystal lying along the shot: lit above its ridge, dark below."""
    g.part(g.poly(pts), mat, "flat", bias=bias)
    g.part(g.poly(split), mat, "flat", bias=bias - 1.9, line=False, shadow=False)


def _streaks(g, f, cols, n=3, x0=9, spread=3.4):
    for k in range(n):
        y = 15.5 + (k - (n - 1) / 2) * spread
        ln = 6 + ((k + f) % 3) * 2
        g.stroke([(x0 - abs(k - 1), y), (x0 - ln, y)], cols[k % len(cols)], 255, smooth=False)


def rime_shard(f):
    g = _shot()
    _streaks(g, f, ("#7ce4fa", "#ffffff"))
    for a, x, ln in ((-128, 12, 9), (128, 12, 9)):
        spire(g, x, 16, a + 0, ln + (f == 1), 5, ICE_DEEP, .3)
    _blade(g, [(4, 15), (10, 9.4), (21, 10), (31.4, 16), (21, 22), (10, 22.6)], [(4, 16.4), (31.4, 16), (21, 22), (10, 22.6)], ICE)
    g.stroke([(9, 15.5), (28, 15.5)], "#ffffff", smooth=False)
    g.stroke([(12, 12), (19 + f, 12)], "#ffffff", smooth=False)
    return g.image()


def frost_bolt(f):
    """A star of cold with a tail of splinters."""
    g = _shot()
    for k, (y, x, ln, w) in enumerate(((9.6, 15, 9, 4.6), (22.4, 15, 9, 4.6), (12.6, 15, 14, 5.4), (19.4, 15, 14, 5.4), (16, 15, 15, 6))):
        spire(g, x, y, -90 + (16 - y) * -3, ln + ((k + f) % 3) * 1.4 - 1, w, (ICE_DEEP, ICE)[k > 1], .2)
    star(g, 20, 16, 11.6, ICE, 45 + f * 8, .1, inner=.5)
    star(g, 20, 16, 11.8, FROST, f * 8, .7, inner=.36)
    g.dots([(19, 15), (20, 15), (19, 16), (20, 16), (20, 14)], "#ffffff")
    return g.image()


def snowflake(f):
    """Six arms, each with its barbs; it turns as it flies (SPIN)."""
    g = _shot()
    r = 14.6
    for k in range(6):
        P = along(16, 16, k * 60 + 30)
        g.part(g.limb([P(0, 0), P(r - 1, 0)], 2.8, smooth=False), FROST, "round", bias=.5)
    for k in range(6):
        P = along(16, 16, k * 60 + 30)
        for u, b in ((6.6, 3.6), (10.4, 3)):
            for s in (-1, 1):
                g.part(g.limb([P(u, 0), P(u + b * .8, s * b)], [2, 1.5], smooth=False), ICE, "round", bias=1, shadow=False)
        g.stroke([P(1, -.5), P(r - 1, -.5)], "#ffffff", smooth=False)
    g.part(g.poly([along(16, 16, k * 60)(5, 0) for k in range(6)]), ICE, "bevel", bevel=2, bias=(.2, .7, .4)[f])
    g.part(g.ell(16, 16, 2), FROST, "round", bias=1, shadow=False)
    return g.image()


def glacial_lance(f):
    """The Warden's: a spear of the glacier, barbed, bound in gold behind the head."""
    g = _shot()
    _streaks(g, f, ("#7ce4fa", "#c4faff"), 3, 5, 4)
    g.part(g.limb([(0, 16), (16, 16)], 3.2, smooth=False), ICE_DEEP, "round", bias=.6)
    for s in (-1, 1):
        g.part(g.poly([(14, 16), (9, 16 + s * 8), (12.6, 16 + s * 7.4), (20, 16 + s * 3)]), ICE, "bevel", bevel=1.4, bias=.3 - .5 * (s > 0))
    _blade(g, [(12, 16), (16, 10.4), (22, 11.6), (32, 16), (22, 20.4), (16, 21.6)], [(12, 16.2), (32, 16), (22, 20.4), (16, 21.6)], FROST, .6)
    g.stroke([(14, 15.5), (29, 15.5)], "#ffffff", smooth=False)
    for x in (5, 9):
        g.part(g.poly([(x, 13.4), (x + 2, 13.4), (x + 2, 18.6), (x, 18.6)]), ramp("#2a1406", "#744610", "#bc8420", "#f0bc44", "#ffe898", "#ffffff"), "bevel", bevel=.8, bias=.3)
    if f == 1:
        glint(g, 25, 13, 2)
    return g.image()


def frost_axe(f):
    """The Reaver's axe, thrown end over end (SPIN)."""
    g = _shot()
    axe(g, 13.4, 18.4, 45, 7.6, 1, .8)
    if f == 1:
        glint(g, 23, 18, 2)
    return g.image()


def _ribbon(f, pal, other):
    """A length of the aurora, rippling along itself."""
    g = _shot()
    for i in range(0, 31):
        u = i / 30
        w = 1.4 + 6.4 * math.sin(math.pi * min(1, .12 + u * .84)) * (.5 + .5 * u)
        yc = 15.5 + math.sin(i * .42 - f * 2.09) * 3.4 * (1 - u * .55)
        for v in range(-int(w), int(w) + 1):
            q = (v + w) / (2 * w)
            fold = math.sin(i * .9 - f * 2.09)
            lit = 3.9 - 3.4 * q + fold * .7
            g.px(i, yc + v, (pal if q < .72 else other)[max(0, min(4, int(round(lit))))])
    g.part(g.poly([(23, 11.4), (31.6, 16), (23, 20.6), (26, 16)]), ramp(*pal, "#ffffff"), "bevel", bevel=1.4, bias=1)
    g.dots([(26, 15), (27, 15), (28, 15), (29, 15)], "#ffffff")
    return g.image()


def aurora_ribbon(f):
    return _ribbon(f, AURORA, DUSK)


def violet_ribbon(f):
    return _ribbon(f, DUSK, AURORA)


def aurora_spark(f):
    g = _shot()
    star(g, 16, 16, 12.4, DUSKY, 45 + f * 6, -.2, inner=.42)
    star(g, 16, 16, 15.4 - (f == 1), GREEN, f * 6, .4, inner=.34)
    g.part(g.ell(16, 16, 3.6), GREEN, "round", bias=1.4, line=False, shadow=False)
    g.dots([(15, 15), (16, 15), (15, 16), (16, 16)], "#ffffff")
    return g.image()


def hailstone(f):
    """A lump of hail, knobbled where it has gathered (SPIN)."""
    g = _shot()
    for x, y, r in ((10, 8.6, 5.6), (22.6, 9, 6), (25, 20, 5.4), (15, 25.6, 5.4), (6.6, 18.4, 5)):
        g.part(g.ell(x, y, r), ICE, "round", bias=.2)
    g.part(g.ell(16, 16, 10.6), ICE, "round", bias=.6, line=False)
    g.part(g.ell(13.6, 13, 4), FROST, "round", bias=1, line=False, shadow=False)
    for pts in ([(20, 9), (19, 13), (23, 16)], [(9, 20), (13, 21), (14, 25)], [(23, 22), (19, 20)]):
        g.stroke(pts, ("#e8fbff", "#ffffff", "#e8fbff")[f], smooth=False)
    g.dots([(11, 11), (12, 10), (11, 10)], "#ffffff")
    return g.image()


def frost_fang(f):
    """A curved tooth of ice, its edge above."""
    g = _shot()
    for k in range(2):
        y = 12 + k * 8
        g.stroke([(6 - k * 2, y), (1 + f % 2, y + 1)], ("#c4faff", "#7ce4fa")[k], smooth=False)
    g.part(g.poly([(3, 21), (6, 12), (13, 7), (22, 7.4), (31.6, 14), (31, 16), (22, 14), (15, 16), (11, 21), (9, 25.6)], smooth=False), ICE, "bevel", bevel=4, bias=.3)
    g.stroke([(6, 13), (13, 8), (22, 8.4), (30, 14)], "#ffffff", smooth=True)
    g.part(g.poly([(3, 20), (11, 21), (9, 26.4), (3, 25)]), ICE_DEEP, "bevel", bevel=1.6, bias=.3)
    g.crease([(12, 13), (22, 11.6)], 1, smooth=True)
    if f == 1:
        glint(g, 25, 10, 2)
    return g.image()


def wraith_wisp(f):
    """A little ghost of cold violet fire, tongues streaming off it."""
    g = _shot()
    w = (-1.4, 1.2, 0)[f]
    for (x0, y0, x1, y1, r) in ((19, 9, 1, 6 + w, 7), (18, 23, 2, 26 - w, 7), (18, 16, 0, 16 + w, 9)):
        g.part(g.limb([(x0, y0), ((x0 + x1) / 2 + 1, (y0 + y1) / 2 - w), (x1, y1)], [r, r * .7, .8]), DUSKY, "round", bias=-.3)
    g.part(g.ell(21, 16, 9.6, 10), DUSKY, "round", bias=0)
    g.part(g.ell(22, 16, 6.6, 7), GHOST, "round", bias=1, line=False, shadow=False)
    for y in (13, 18):
        g.dots([(23, y), (24, y), (23, y + 1), (24, y + 1), (25, y + (y > 15))], "#0a0630")
    g.dots([(27, 15), (27, 16)], "#3a1480")
    return g.image()


def ice_boulder(f):
    """A block out of the glacier, stone in its heart (SPIN)."""
    g = _shot()
    out = [(10, 2), (21, 1.4), (29.6, 8), (31, 18), (25, 28), (14, 31), (4, 25.4), (1.4, 14)]
    g.part(g.poly(out), ICE_DEEP, "bevel", bevel=5, bias=.5)
    mid = [(12, 9), (20, 8.4), (24.6, 15), (20, 23), (11, 23), (7, 16)]
    for i, (a, b) in enumerate(((0, 1), (1, 2), (3, 4), (5, 6), (6, 7))):
        j = (0, 1, 3, 4, 5)[i]
        g.part(g.poly([out[a], out[b], mid[(j + 1) % 6], mid[j]]), ICE, "flat", bias=(1.5, .5, -1.6, -.7, .8)[i], line=False, shadow=False)
    g.part(g.poly(mid), ICE, "bevel", bevel=2.6, bias=.7, shadow=False)
    g.part(g.poly([(13, 13), (18, 12), (20.4, 16), (16, 20), (11.4, 18)]), STEEL, "bevel", bevel=1.6, bias=(-.2, .2, 0)[f])
    g.stroke([(10, 3), (12, 9)], "#ffffff", 220, smooth=False); g.stroke([(21, 2), (20, 8.4)], "#ffffff", 220, smooth=False)
    g.dots([(12, 5), (14, 5), (13, 4)], "#ffffff")
    return g.image()


def frozen_soul(f):
    """Someone's soul with the ice still on it: a face, a trailing shroud."""
    g = _shot()
    w = (0, 1.6, -1.4)[f]
    g.part(g.poly([(0, 11 + w), (7, 9.6), (13, 5), (23, 4.4), (30.6, 11), (31, 20), (24, 27.4), (14, 27), (8, 22), (1, 23.6 - w), (5, 19), (0, 17 + w * .5), (6, 14.4)], smooth=True), GHOST, "round", bias=.2)
    g.part(g.ell(20.4, 15.6, 8.6, 9.2), GHOST, "round", bias=1, line=False, shadow=False)
    for x in (17, 23):
        g.part(g.ell(x + .5, 14, 2.4, 3), DARK, "flat", bias=-1, line=False, shadow=False)
        g.dots([(x, 14), (x + 1, 14)], "#3ef0ff")
    g.part(g.ell(20.6, 21.4, 2, 2.6 + (f == 1)), DARK, "flat", bias=-1, line=False, shadow=False)
    for x, y, a in ((13, 7, -34), (18, 4.6, -10), (24, 5, 16)):
        spire(g, x, y + 1, a, 5, 3.6, FROST, .2)
    return g.image()


def steel_shard(f):
    """A splinter of the Warden's plate, gold still along one edge."""
    g = _shot()
    _streaks(g, f, ("#729cdc", "#d0e0f0"), 2, 8, 5)
    g.part(g.poly([(3, 13), (9, 8.4), (13, 11), (21, 8), (31.6, 16), (21, 21), (16, 20), (8, 24), (6, 19)]), MIDNIGHT, "bevel", bevel=3, bias=.8)
    g.part(g.poly([(20, 9.4), (31.6, 16), (21, 20.6), (24, 15.6)]), STEEL, "bevel", bevel=1.6, bias=.8, line=False, shadow=False)
    g.stroke([(9, 9), (13, 11.6), (20, 9)], "#f0bc44", smooth=False)
    g.crease([(7, 17), (18, 15)], -1, smooth=False)
    if f == 1:
        glint(g, 25, 14, 2)
    return g.image()


# the ones that turn as they fly (ms a radian)
SPIN = {"Tomb Snowflake": 200, "Frost Axe": 55, "Hailstone": 130, "Ice Boulder": 170, "Aurora Spark": 180}


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it); in this order on the sheet"""
    three = lambda fn: [fn(f) for f in range(3)]  # noqa: E731
    return {
        "Rime Shard": (three(rime_shard), .07, 1),
        "Frost Bolt": (three(frost_bolt), .08, 2),
        "Tomb Snowflake": (three(snowflake), .12, 0),
        "Glacial Lance": (three(glacial_lance), .06, 3),
        "Frost Axe": (three(frost_axe), .08, 2),
        "Aurora Ribbon": (three(aurora_ribbon), .08, 2),
        "Violet Ribbon": (three(violet_ribbon), .08, 2),
        "Aurora Spark": (three(aurora_spark), .1, 0),
        "Hailstone": (three(hailstone), .12, 0),
        "Frost Fang": (three(frost_fang), .06, 2),
        "Wraith Wisp": (three(wraith_wisp), .09, 1),
        "Ice Boulder": (three(ice_boulder), .12, 0),
        "Frozen Soul": (three(frozen_soul), .11, 1),
        "Steel Shard": (three(steel_shard), .08, 1),
    }


def all_sprites(only=""):
    """For previews."""
    names = list(shots().items())
    return {a[0] + b[0]: a[1][0] + b[1][0] for a, b in zip(names[::2], names[1::2])}
