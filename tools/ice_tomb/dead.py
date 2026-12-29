"""The Ice Tomb's dead (tools/build_ice_tomb.py), drawn as its Court is (court.py): the three Seal
Keepers at 80x80 with a strike two cells wide, the tomb's monsters and the Court's relics at 48x48.
Those seen from the side face right; the client turns them round."""
import math

from crucible.caedryn import along
from crucible.forge import Figure, ramp
from crucible.upper import pair
from ice_tomb.court import (AURORA, DARK, DUSK, FROST, GOLD, HORN, ICE, ICE_DEEP, LEATHER, MIDNIGHT, NAVY, PELT, PELT_IN, POSE, RED, VIOLET,
                            curtain, foot, glint, readied, spire, star, tufts)

STONE = ramp("#070b18", "#1a2642", "#33466c", "#566e98", "#8aa4c8", "#cfe0f2")
LINEN = ramp("#1c1a26", "#645e6c", "#a49c9c", "#d8d0c2", "#f6f0e0", "#ffffff")
WRAP = ramp("#1a2238", "#4c5c7c", "#8496b0", "#bccadb", "#e6eef6", "#ffffff")
SHROUD = ramp("#060820", "#14205a", "#263c94", "#4468cc", "#86aaf4", "#dceaff")
SHELL = ramp("#241004", "#6c3c0c", "#b87c1c", "#eebc3c", "#ffec9c", "#ffffff")
CHITIN = ramp("#040a1c", "#0e2450", "#1c4488", "#3474c4", "#70b4f0", "#d4f2ff")
SCALE = ramp("#02161e", "#0a3e4c", "#14727e", "#2cb0ac", "#80e8d0", "#eafff4")
BELLY = ramp("#24505c", "#64a4a8", "#a8dcd4", "#dcfaec", "#ffffff", "#ffffff")
GREEN = ramp(*AURORA, "#ffffff")
DUSKY = ramp(*DUSK, "#ffffff")
EYE = "#3ef0ff"


def rock(g, pts, mat=STONE, bevel=3.0, bias=0.0, snow=True):
    """A boulder, snow lying on its top."""
    g.part(g.poly(pts), mat, "bevel", bevel=bevel, bias=bias)
    if snow:
        y0 = min(y for _, y in pts)
        xs = [x for x, y in pts if y < y0 + 3.6]
        if len(xs) > 1:
            a, b = min(xs), max(xs)
            g.part(g.poly([(a - .6, y0 + 1.8), (a + 1, y0 - 1.2), (b - 1, y0 - 1.2), (b + .6, y0 + 1.8), ((a + b) / 2 + 2, y0 + 3), ((a + b) / 2 - 2, y0 + 2)]), PELT, "bevel", bevel=1.4, bias=.6, line=False, shadow=False)


# =================================================================================================
# the Seal Keepers (80x80)

def colossus(f, strike=False):
    """The Rime Colossus: a gatehouse of old stone the ice holds together. The Warden's seal, a disc of
    gold, is set in its chest; its fists are boulders."""
    g = Figure(160 if strike else 80, 80)
    cx = 40 + (2 if strike else 0)
    t = (0, 1, 1)[f] if not strike else 1
    g.shadow_on_floor(cx, 77.4, 30, 2.6, 100)
    for x, a, ln, w in ((-13, -30, 25, 9), (13, 30, 25, 9), (-5, -10, 27, 10), (7, 13, 28, 10), (-20, -52, 19, 8), (20, 52, 19, 8)):
        spire(g, cx + x, 27 + t, a, ln, w, ICE, -.3)
    for d in (-1, 1):
        x, u = cx + d * 12, foot(f, d, strike)
        g.part(g.limb([(cx + d * 9, 54), (x, 64 - u)], [12, 11]), ICE_DEEP, "round", bias=.2)
        rock(g, [(x - 9, 64 - u), (x - 6, 60 - u), (x + 6, 60 - u), (x + 9, 64 - u), (x + 10.4, 77.4 - u), (x - 10.4, 77.4 - u)], bevel=3.4)
        g.crease([(x - 8, 70 - u), (x, 71 - u), (x + 9, 69.4 - u)], -1, smooth=False)
        g.crease([(x - 1, 71 - u), (x - 2, 77 - u)], -1, smooth=False)
        spire(g, x + d * 9, 77 - u, d * 34, 9, 5, ICE, .1)
    rock(g, [(cx - 15, 49), (cx + 15, 49), (cx + 16, 58), (cx + 7, 64), (cx - 7, 64), (cx - 16, 58)], bevel=3, bias=-.3, snow=False)
    g.part(g.poly([(cx - 22, 25 + t), (cx - 8, 20 + t), (cx + 8, 20 + t), (cx + 22, 25 + t), (cx + 25, 38 + t), (cx + 17, 52), (cx - 17, 52), (cx - 25, 38 + t)]), STONE, "bevel", bevel=6.4, bias=.1)
    for pts in (((-22, 33), (-13, 35), (-12, 27)), ((21, 32), (13, 36), (14, 44)), ((-19, 45), (-12, 43), (-11, 51)), ((11, 51), (10, 47)), ((-13, 35), (-11, 40)), ((14, 27), (13, 31))):
        g.crease([(cx + x, y + t * .7) for x, y in pts], -1, smooth=False)
        g.stroke([(cx + x, y + 1 + t * .7) for x, y in pts], EYE if (f == 1 or strike) else "#3a82c0", 200, smooth=False)
    # the seal in its chest
    r = 10.6
    g.halo(cx - .5, 37 + t, 14, "#f0bc44", 60)
    g.part(g.ell(cx, 37.4 + t, r), GOLD, "round", bias=.1)
    g.part(g.ell(cx, 37.4 + t, r - 2.6), NAVY, "flat", bias=-.4, shadow=False)
    for k in range(6):
        a = math.radians(60 * k + 30)
        g.stroke([(cx - .5, 37 + t), (cx - .5 + math.cos(a) * 6.4, 37 + t + math.sin(a) * 6.4)], ("#7ce4fa", "#ffffff", "#c4faff")[f] if not strike else "#ffffff", smooth=False)
    g.part(g.ell(cx, 37.4 + t, 2.4), FROST, "round", bias=.8, shadow=False)
    for k in range(8):
        a = math.radians(45 * k)
        g.px(cx - .5 + math.cos(a) * (r - 1.4), 37 + t + math.sin(a) * (r - 1.4), "#744610")
    # the head, sunk between the shoulders: a barred brow, two deep eyes
    hy = 17 + t
    rock(g, [(cx - 9, hy - 5), (cx - 6, hy - 10), (cx + 6, hy - 10), (cx + 9, hy - 5), (cx + 9, hy + 5), (cx + 5.4, hy + 10), (cx - 5.4, hy + 10), (cx - 9, hy + 5)], bevel=2.8, bias=.3)
    g.part(g.poly([(cx - 7.4, hy - 1.6), (cx + 7.4, hy - 1.6), (cx + 6.4, hy + 3), (cx - 6.4, hy + 3)]), DARK, "flat", bias=-1.4, shadow=False)
    for k, c in ((2, EYE), (3, "#ffffff"), (4, "#ffffff"), (5, EYE)):
        pair(g, cx, k, hy + 1, c)
    pair(g, cx, 3, hy, EYE); pair(g, cx, 4, hy, EYE)
    g.part(g.poly([(cx - 10, hy - 4), (cx, hy - 2), (cx + 10, hy - 4), (cx + 9, hy - .4), (cx, hy + 1.4), (cx - 9, hy - .4)]), STONE, "bevel", bevel=1.6, bias=.5)
    for x in (-4, -1.4, 1.4, 4):
        g.crease([(cx + x - .5, hy + 5), (cx + x - .5, hy + 9)], -1, smooth=False)
    for x, ln in ((-5, 5), (-2, 7), (1.6, 6), (4.8, 5)):
        spire(g, cx + x, hy + 8.6, 180, ln, 2.8, FROST, -.1, split=False)

    def fist(x, y, k=1.0):
        rock(g, [(x - 11 * k, y - 3 * k), (x - 6 * k, y - 9 * k), (x + 6 * k, y - 9 * k), (x + 11 * k, y - 2 * k), (x + 9 * k, y + 8 * k), (x + 2 * k, y + 11 * k), (x - 7 * k, y + 10 * k)], bevel=3.6 * k, bias=.2)
        for q in (-4.4, 0, 4.4):
            g.crease([(x + q * k, y + 3 * k), (x + q * k, y + 9.6 * k)], -1, smooth=False)
        g.stroke([(x - 8 * k, y - 1), (x, y + 1), (x + 8 * k, y - 1)], "#7ce4fa", 210, smooth=False)

    if strike:
        for x, a, ln, w in ((112, 10, 24, 9), (126, 22, 30, 10), (140, 36, 22, 8)):
            spire(g, x, 77, a, ln, w, ICE_DEEP, -.1)
        g.halo(104, 66, 18, "#7ce4fa", 110)
        g.part(g.limb([(cx + 22, 32), (cx + 38, 40), (cx + 56, 56)], [13, 11, 12]), ICE_DEEP, "round", bias=.3)
        fist(cx + 60, 63, 1.25)
        for x, a, ln, w in ((84, -20, 10, 6), (118, 28, 15, 7), (131, 44, 16, 7), (144, 58, 12, 6)):
            spire(g, x, 78, a, ln, w, ICE, .2)
        for x, y, q in ((124, 42, 3), (138, 34, 2.4), (114, 34, 2), (150, 48, 2.6), (131, 24, 1.8)):
            rock(g, [(x - q, y), (x, y - q), (x + q, y - q * .3), (x + q * .4, y + q), (x - q * .6, y + q * .8)], bevel=1.1, bias=.4, snow=False)
        ends = ((cx - 29, 57),)
    else:
        ends = ((cx - 29, 59 + t), (cx + 29, 59 + t if not POSE["ready"] else 14))
    for (x, y), d in zip(ends, (-1, 1)):
        if y < 30:      # hauled up over its shoulder
            g.part(g.limb([(cx + 23, 33), (cx + 32, 29), (x, y + 4)], [12, 10, 11]), ICE_DEEP, "round", bias=.3)
            fist(x, y)
            continue
        g.part(g.limb([(cx + d * 23, 33 + t), (cx + d * 29, 44 + t), (x, y - 4)], [12, 10, 11]), ICE_DEEP, "round", bias=.3)
        fist(x, y)
    for d in (-1, 1):
        x, y = cx + d * 24, 28 + t
        for a, ln in ((d * 12, 12), (d * 44, 11)):
            spire(g, x + d * 2, y - 2, a, ln, 6, ICE, .1)
        rock(g, [(x - 9.6, y - 3), (x - 4, y - 8), (x + 5, y - 8), (x + 9.8, y - 2), (x + 9, y + 7), (x, y + 10), (x - 9, y + 7)], bevel=3.6, bias=.3)
        g.crease([(x - 7, y + 2), (x, y + 4), (x + 8, y + 1)], -1)
    return g.image()


def matron(f, strike=False):
    """The Aurora Matron: a bell of violet cloth with nobody in it, a white mask under the hood and four
    long hands, mothering the lights the tomb's dead left behind."""
    g = Figure(160 if strike else 80, 80)
    cx = 40
    t = (0, -1, -2)[f]
    s = (0, 1.4, -1)[f]
    g.shadow_on_floor(cx, 77.4, 20, 2.2, 90)
    for d in (-1, 1):
        curtain(g, cx + d * 6 - (d < 0), 62 + t, d, f, AURORA, DUSK, 26, 50, seed=.8 + 2 * (d > 0))
    hem = [(cx + 29 + s, 69), (cx + 23 + s, 75), (cx + 17 + s, 70), (cx + 10, 77), (cx + 3, 71), (cx - 4, 77), (cx - 11 + s, 70.6), (cx - 17 + s, 76), (cx - 23 + s, 70), (cx - 29 + s, 74)]
    g.part(g.poly([(cx - 10, 24 + t), (cx + 10, 24 + t), (cx + 19, 40 + t), (cx + 25, 56)] + hem + [(cx - 25, 56), (cx - 19, 40 + t)]), VIOLET, "bevel", bevel=9, bias=0)
    for x in (-19, -11, -4, 5, 12, 20):
        g.crease([(cx + x * .55, 38 + t), (cx + x * .9, 54), (cx + x * 1.2 + s, 71)], -1)
        g.crease([(cx + x * .55 + 1.5, 41 + t), (cx + x * .9 + 1.8, 55), (cx + x * 1.2 + 2 + s, 70)], 1)
    # the hem alight, like the lights over the snow
    for k in range(-26, 27, 1):
        x = cx + k + s
        y = 66 + math.sin(k * .5 + f) * 1.6 + (1 - (k / 27) ** 2) * 2.6
        g.px(x, y, AURORA[3 if (k + f) % 3 else 4]); g.px(x, y + 1, AURORA[2]); g.px(x, y + 2, AURORA[1])
    # the shawl
    g.part(g.poly([(cx - 13, 22 + t), (cx + 13, 22 + t), (cx + 21, 37 + t), (cx + 15, 45 + t), (cx + 8, 41 + t), (cx, 48 + t), (cx - 8, 41 + t), (cx - 15, 45 + t), (cx - 21, 37 + t)]), DUSKY, "bevel", bevel=3.6, bias=-1.1)
    g.stroke([(cx + 20, 37 + t), (cx + 14.4, 44 + t), (cx + 8, 40 + t), (cx - .5, 47 + t), (cx - 9, 40 + t), (cx - 15.4, 44 + t), (cx - 21, 37 + t)], "#f0bc44", smooth=False)
    # the hood, tall and falling to one side, and the dark in it
    hy = 19 + t
    g.part(g.poly([(cx - 14, hy + 8), (cx - 13, hy - 5), (cx - 7, hy - 14), (cx + 3, hy - 18), (cx + 13, hy - 15 + s), (cx + 17, hy - 9 + s), (cx + 11, hy - 10), (cx + 14, hy + 8), (cx + 7, hy + 14), (cx - 7, hy + 14)], smooth=False), VIOLET, "bevel", bevel=5, bias=.4)
    g.part(g.poly([(cx - 9, hy + 6), (cx - 8.4, hy - 4), (cx, hy - 9.4), (cx + 8.4, hy - 4), (cx + 9, hy + 6), (cx, hy + 13)]), DARK, "flat", bias=-1.2)
    g.stroke([(cx - 10, hy + 6), (cx - 9.4, hy - 4), (cx - .5, hy - 10), (cx + 8.6, hy - 4), (cx + 9.4, hy + 6)], "#f0bc44", smooth=False)
    mask = [(cx - 5.4, hy - 3), (cx, hy - 5.6), (cx + 5.4, hy - 3), (cx + 5.2, hy + 3), (cx, hy + 10.6), (cx - 5.2, hy + 3)]
    g.part(g.poly(mask), WRAP, "round", bias=.8, gain=.8)
    for d in (-1, 1):   # eyes shut, and what runs down from them
        ex = round(cx - .5 + d * 3)
        g.dots([(ex - 1, hy + 1), (ex, hy + 2), (ex + 1, hy + 1)], "#1a0a40")
        g.dots([(ex, hy + 3), (ex, hy + 4), (ex, hy + 5)], AURORA[2]); g.px(ex, hy + 3, AURORA[3])
    g.part(g.poly([(cx, hy - 5), (cx + 1.8, hy - 2.6), (cx, hy), (cx - 1.8, hy - 2.6)]), GREEN, "bevel", bevel=1, bias=.6, shadow=False)

    def hand(pts, a, lit=False):
        g.part(g.limb(pts, [5.4, 4, 2.6]), VIOLET, "round", bias=.6)
        x, y = pts[-1]
        for q in (-32, -10, 12, 34):
            P = along(x, y, a + q)
            g.part(g.limb([P(0, 0), P(4, 0), P(8, q * .06)], [1.8, 1.4, .6]), WRAP, "round", bias=.6, shadow=False)
        if lit:
            g.px(x - .5, y - .5, "#ffffff")

    # what she holds: a light, cradled
    ready = POSE["ready"]
    ox, oy = (cx, 53 + t) if not strike else (cx + 62, 34)
    if strike:
        for j, (amp, off, pal) in enumerate(((9, 0, DUSK), (8, 2.4, AURORA), (4, 4.4, AURORA))):
            for i in range(58, 100):
                u = (i - 58) / 42
                yc = 38 - u * 4 + math.sin(i * .2 + off) * amp * u
                for v in range(-4, 5):
                    g.px(i, yc + v, pal[max(0, min(4, int(round(3.8 - abs(v) * .9))))])
        hand([(cx + 14, 32), (cx + 28, 40), (cx + 44, 45)], 78)
        hand([(cx + 14, 28), (cx + 28, 22), (cx + 44, 22)], 102)
        hand([(cx - 14, 32), (cx - 24, 27), (cx - 29, 17)], -8)
    else:
        for d in (-1, 1):
            if ready:   # her upper hands thrown up, the light between the lower ones swelling
                hand([(cx + d * 15, 31), (cx + d * 25, 27), (cx + d * 27, 13)], -d * 6)
            else:
                hand([(cx + d * 15, 31 + t), (cx + d * 25, 35 + t), (cx + d * 30, 25 + t - s * d)], d * 14)
    r = 15 if strike else 11.6 if ready else 9
    g.halo(ox - .5, oy - .5, r + 7, AURORA[3], 120)
    if strike:
        for k in range(8):
            star(g, ox + math.cos(k * .785 + .3) * 24, oy + math.sin(k * .785 + .3) * 24, 5.4, GREEN if k % 2 else DUSKY, k * 20, .7)
    if ready:
        for k in range(6):
            star(g, ox + math.cos(k * 1.047) * 17, oy + math.sin(k * 1.047) * 17, 3.4, GREEN if k % 2 else DUSKY, k * 20, .7)
    g.part(g.ell(ox, oy, r), GREEN, "round", bias=-.2)
    g.part(g.ell(ox - 1, oy - 1, r * .66), GREEN, "round", bias=1, line=False, shadow=False)
    star(g, ox, oy, r * .8 + (f == 1), DUSKY, f * 15, 1.4)
    g.dots([(ox - 1, oy - 1), (ox, oy - 1), (ox - 1, oy), (ox, oy)], "#ffffff")
    if not strike:
        for d in (-1, 1):
            hand([(cx + d * 13, 40 + t), (cx + d * 17, 53 + t), (cx + d * 9, 60 + t)], -d * 80)
    for k in range(3):   # the little ones that follow her
        a = f * .5 + k * 2.1
        x, y = cx + math.cos(a) * 31, 48 + math.sin(a) * 15 + t
        g.part(g.poly([(x - 2.4, y + 1), (x, y - 6), (x + 2.6, y + 1), (x, y + 3.4)], smooth=True), GREEN if k % 2 else DUSKY, "round", bias=.7)
        g.px(x - 1, y, "#0a1226"); g.px(x + 1, y, "#0a1226")
    return g.image()


def wolf(g, x, y, k, f, pelt, inner, eye, bite=False, mane=False):
    """A wolf in profile, facing right, head low and hackles up: (x, y) the middle of its back, k its
    size (1: 56 pixels long)."""
    q = lambda a, b: (x + a * k, y + b * k)  # noqa: E731
    ready = POSE["ready"]       # crouched, its head down, its teeth showing
    step = 5 if bite else -3 if ready else (0, 2.6, -2.4)[f]
    w = lambda *n: [v * k for v in n]  # noqa: E731
    # the brush, far legs
    tl = [q(-12, 0), q(-18, 2 - step * .3), q(-23, 7 - step * .4), q(-25.4, 13 - step * .4)]
    g.part(g.limb(tl, w(4, 7.6, 6.6, .8)), inner, "round", bias=.5)
    tufts(g, [q(-16, 4 - step * .3), q(-20, 7 - step * .3)], 6 * k, 4.4 * k, inner, .3, -2)
    for (hx, hy), s in (((-8, 6), -step), ((8, 8), step)):
        g.part(g.limb([q(hx, hy - 1), q(hx + s * .5 - (2.6 if hx < 0 else 0), hy + 6), q(hx + s, hy + 13)], w(6, 3.6, 2.4)), inner, "round", bias=.1)
        g.part(g.poly([q(hx + s - 1.6, hy + 12), q(hx + s + 2, hy + 12), q(hx + s + 4.4, hy + 15), q(hx + s - 1.6, hy + 15)]), inner, "bevel", bevel=1, bias=.2)
    # the body: lean behind, deep in front
    g.part(g.poly([q(-14, 0), q(-8, -4.4), q(1, -4), q(8, -9), q(15, -7), q(16, 3), q(12, 9.6), q(5, 9.6), q(-2, 4.6), q(-9, 7.6), q(-14.6, 6)], smooth=True), pelt, "round", bias=-.1, gain=1.1)
    for a in (-5, -1.4, 2.2):
        g.crease([q(a, .6), q(a - 1.4, 4)], -1, smooth=False)
    tufts(g, [q(a, 5.6 + max(0, a) * .32) for a in (-3, .6, 4.2)], 4.4 * k, 3.8 * k, inner, .5, -1)
    # hackles, or the ice that has grown through them
    for i, (a, ln) in enumerate(((-11, 5), (-7, 6.4), (-3, 7.4), (1, 9), (5, 10.4), (9, 10.4))):
        if mane:
            spire(g, *q(a, -2.6 - max(0, a) * .42), -34 + i * 5, (ln + 3) * k, 4.8 * k, ICE, .1)
        else:
            P = along(*q(a, -2.4 - max(0, a) * .42), -66 + i * 4)
            g.part(g.poly([P(-2 * k, -3 * k), P(ln * .7 * k, -.6 * k), P(-1 * k, 3 * k)]), pelt, "bevel", bevel=1.2, bias=.2)
    # near legs, thick in the haunch
    for (hx, hy), s in (((-10.6, 4), step), ((11, 7), -step)):
        haunch = hx < 0
        g.part(g.limb([q(hx, hy - 1), q(hx + s * .4 - (3.4 if haunch else -.6), hy + 8), q(hx + s, hy + 15 - (0 if haunch else 3))], w(10.4 if haunch else 7.4, 4, 2.8)), pelt, "round", bias=.1)
        if haunch:
            tufts(g, [q(-13.6, 7), q(-10.4, 8.6)], 4.6 * k, 3.6 * k, pelt, .1, -1)
        by = hy + (14 if haunch else 11)
        g.part(g.poly([q(hx + s - 2.2, by), q(hx + s + 2.4, by), q(hx + s + 5.4, by + 3.2), q(hx + s - 2.2, by + 3.2)]), pelt, "bevel", bevel=1, bias=.3)
        for c in (1.8, 3.8):
            g.px(*q(hx + s + c, by + 2.4), "#0a1226")
    # the ruff: three ragged rows round the neck
    hx, hy = (26, -3.6) if bite else (18.6, -2.6) if ready else (20, -6.4)
    g.part(g.limb([q(8, -2), q((9 + hx) / 2 + 1, (hy - 3) / 2 - 1), q(hx - 2, hy)], w(17, 14, 9)), pelt, "round", bias=-.1)
    for row, (ox, bias) in enumerate(((6, -.3), (10.4, 0), (14.6 + (3 if bite else 0), .3))):
        for j in range(4):
            px_, py = q(ox + j * .9, -9.4 + row * .8 + j * 4.4 + hy * .1)
            P = along(px_, py, 196 + j * 7)
            g.part(g.poly([P(-3 * k, -3 * k), P(1.4 * k, -2.6 * k), P(6.4 * k, .4 * k), P(1 * k, 2.6 * k), P(-3 * k, 3 * k)]), pelt, "bevel", bevel=1.4 * k, bias=bias)
    # ears laid back
    for a, m, bias in ((-4.4, inner, .2), (-1, pelt, .1)):
        g.part(g.poly([q(hx + a + 3.4, hy - 3), q(hx + a - .6, hy - 2.6), q(hx + a - 4.6, hy - 10.4)]), m, "bevel", bevel=1.2, bias=bias)
    jaw = 5 if bite else 2.6 if ready else 1
    g.part(g.poly([q(hx - 3, hy + 2), q(hx + 4, hy + 3 + jaw * .5), q(hx + 10.6, hy + 2.4 + jaw), q(hx + 9, hy + 4.6 + jaw), q(hx + 1, hy + 6 + jaw * .5)]), inner, "bevel", bevel=1.1, bias=.6)
    g.part(g.poly([q(hx, hy + 1.4), q(hx + 10.6, hy + 1.6), q(hx + 9.6, hy + 2.6 + jaw), q(hx + 2, hy + 3.6 + jaw * .4)]), RED if bite or ready else DARK, "flat", bias=-1.4, line=False, shadow=False)
    # the skull: a flat brow, a long muzzle wrinkled over the fangs
    g.part(g.poly([q(hx - 6, hy - .6), q(hx - 2.4, hy - 5.4), q(hx + 2.4, hy - 4.8), q(hx + 5.6, hy - 2.2), q(hx + 12.4, hy - 1.6), q(hx + 13, hy + 1), q(hx + 6, hy + 2.4), q(hx - 1.4, hy + 4.6)]), pelt, "bevel", bevel=2.2 * k, bias=.4)
    g.crease([q(hx + 5.6, hy - .6), q(hx + 8, hy + 1)], -1, smooth=False); g.crease([q(hx + 8, hy - .8), q(hx + 10, hy + .8)], -1, smooth=False)
    g.part(g.poly([q(hx + 10.8, hy - 2.4), q(hx + 13.6, hy - 1.8), q(hx + 13.2, hy + .4), q(hx + 11.4, hy - .2)]), DARK, "flat", shadow=False)
    for c in (4.6, 7.6, 10.8):
        g.part(g.poly([q(hx + c - 1, hy + 1.4), q(hx + c + 1, hy + 1.2), q(hx + c + .2, hy + 4.4)]), HORN, "flat", bias=1.8, shadow=False, line=bite)
    if bite:
        for c in (6, 9):
            g.part(g.poly([q(hx + c - .9, hy + 3 + jaw), q(hx + c + .9, hy + 3 + jaw), q(hx + c, hy + jaw)]), HORN, "flat", bias=1.8, shadow=False)
    ex, ey = q(hx + 2.4, hy - 1.4)
    g.dots([(ex - 2, ey - 2), (ex - 1, ey - 1), (ex, ey - 1), (ex + 1, ey - 1), (ex + 2, ey), (ex - 1, ey + 1)], "#0a1226")
    g.dots([(ex - 1, ey), (ex, ey), (ex + 1, ey)], eye); g.px(ex, ey, "#ffffff")
    return q


ALPHA = ramp("#1c2a48", "#4c6a98", "#8cb0d8", "#c8e0f6", "#ffffff", "#ffffff")


def alpha(f, strike=False):
    """The Frostfang Alpha: as big as a horse, a ridge of ice for a mane, an old chain still on it."""
    g = Figure(160 if strike else 80, 80)
    g.shadow_on_floor(36 if not strike else 50, 74.6, 28, 2.4, 100)
    y = 45.6 + (0, 1, 0)[f] + POSE["ready"]
    x = 35 if not strike else 48
    if strike:
        for a, (r, w, m, b) in enumerate(((36, 12, ICE_DEEP, 0), (35, 7.4, ICE, .2), (35, 2.6, FROST, .8))):
            g.part(g.ring(106, 42, r, w, ry=r * .9, a0=-66 + a * 7, a1=60 - a * 8), m, "round", bias=b, line=False, shadow=False)
        g.part(g.ring(106, 42, 27, 3, ry=25, a0=-46, a1=42), RED, "round", bias=.2, line=False, shadow=False)
    q = wolf(g, x, y, 1.36 if not strike else 1.44, f, ALPHA, PELT_IN, "#ff5868", bite=strike, mane=True)
    # the collar the Reaver put on it
    g.part(g.limb([q(11, -12), q(15.4, -6), q(16.4, 1.6)], 3.4), GOLD, "round", bias=.1)
    for a, b in ((12, -10), (15, -6), (16.2, -1)):
        g.part(g.poly([q(a - .4, b - 1.2), q(a + 3, b - .4), q(a, b + 1.2)]), ICE, "bevel", bevel=.9, bias=.5)
    g.part(g.poly([q(16.6, 1), q(18.8, 3.6), q(17, 7), q(14.8, 3.6)]), FROST, "bevel", bevel=1.2, bias=.4)
    # scars across the shoulder
    for a in (0, 3):
        g.stroke([q(-9 + a, 3), q(-7 + a, 7)], "#ff7a80" if strike else "#4c6a98", smooth=False)
    if strike:
        for x2, y2, a in ((128, 70, 60), (138, 62, 80), (118, 76, 30), (134, 20, -30)):
            spire(g, x2, y2, a, 9, 4.6, ICE, .3)
    return g.image()


# =================================================================================================
# the tomb's monsters (48x48)

def small(wide=False):
    """A cell, or two for a strike that reaches."""
    return Figure(96 if wide else 48, 48)


def wound(g, x0, y0, x1, y1, w0, w1, n, seed, bias=0.0):
    """A limb wound in linen: `n` turns, each lapping the last, slanting now one way and now the other."""
    a = math.degrees(math.atan2(x1 - x0, -(y1 - y0)))
    P = along(x0, y0, a)
    ln = math.hypot(x1 - x0, y1 - y0)
    g.part(g.limb([(x0, y0), (x1, y1)], [w0 - 1, w1 - 1]), LINEN, "flat", bias=-2.4)
    for k in range(n):
        u0, u1 = ln * k / n, ln * (k + 1) / n
        w = w0 + (w1 - w0) * (k + .5) / n
        t = (1.1, -.9, .7, -1.2)[(k + seed) % 4]
        g.part(g.poly([P(u0 - t, -w / 2), P(u0 + t, w / 2), P(u1 + t - .5, w / 2 + .2), P(u1 - t - .5, -w / 2 - .2)]), LINEN, "bevel", bevel=1.3, bias=bias + (.35 if (k + seed) % 3 == 0 else 0), shadow=False)


def mummy(f, attack=False):
    """A dead courtier wound in linen for the journey and frozen on the way: thin, stooped, the head
    sunk forward, two lights in the gap across its face, loose ends trailing."""
    g = small(attack)
    cx, t = 21, (0, 1, 0)[f]
    s = (0, 1.8, -1.6)[f]
    g.shadow_on_floor(22, 45.4, 11, 1.8, 100)
    # loose ends behind
    g.part(g.limb([(cx - 4, 20 + t), (cx - 11, 23 + s), (cx - 13, 30 + s), (cx - 17, 34 + s)], [2.8, 2.6, 2.2, .9]), LINEN, "flat", bias=-.8)
    g.part(g.limb([(cx - 4, 29), (cx - 9, 34 - s), (cx - 14, 41 - s)], [2.6, 2.2, .9]), LINEN, "flat", bias=-1)
    for d, k in ((1, -s), (-1, s)):
        x, b = cx + d * 3.4, -.7 if d > 0 else 0
        wound(g, x, 31, x + 1 + k * .5, 37.4, 6.6, 5.4, 3, 1 + d, b)
        wound(g, x + 1 + k * .5, 37, x + k, 43.4, 5.2, 4.4, 3, d, b)
        g.part(g.poly([(x + k - 2.6, 42), (x + k + 2.4, 42), (x + k + 6, 45.4), (x + k - 2.6, 45.4)]), LINEN, "bevel", bevel=1.2, bias=b)
        g.crease([(x + k + 1, 42.6), (x + k + 2, 45)], -1, smooth=False)
    # the far arm, crossed on its breast as it was buried
    ready = POSE["ready"]
    ax, ay = (cx + 18, 24) if attack else (cx + 12, 21) if ready else (cx + 10, 25 + t)
    wound(g, cx + 1, 18 + t, ax - 3, ay + 2, 5, 4, 3, 2, -.9)
    # the body, stooped forward
    wound(g, cx - 1.4, 32.6, cx + 1.4, 15.4 + t, 9.4, 13.4, 6, 0, .1)
    g.part(g.poly([(cx - 6.6, 14 + t), (cx + 8, 15 + t), (cx + 6, 20.4 + t), (cx + 1.6, 22.6 + t), (cx - 3.4, 20 + t)]), GOLD, "bevel", bevel=1.4)
    for x, y in ((-3, 17), (4.6, 17.6)):
        g.px(cx + x, y + t, "#3cb0dc")
    g.part(g.ell(cx + 1.4, 18.6 + t, 1.8), FROST, "round", bias=.6, shadow=False)
    # the near arm, reaching
    if attack:
        el, ha = (cx + 9, 16), (cx + 23, 14)
    elif ready:     # drawn back over its head
        el, ha = (cx + 12, 19), (cx + 18, 9)
    else:
        el, ha = (cx + 6, 24 + t), (cx + 17, 20 + t - s * .5)
    wound(g, cx - 3, 17 + t, *el, 6, 5, 3, 0, .2)
    wound(g, *el, *ha, 5, 3.8, 4, 1, .3)
    g.part(g.limb([(ha[0] - 3, ha[1] + 1), (ha[0] - 3, ha[1] + 8), (ha[0] - 5 + s * .5, ha[1] + 13)], [2.2, 2, .9]), LINEN, "flat", bias=-.3)
    for a in (58, 82, 106, 134):
        P = along(*ha, a - 62 * ready)
        g.part(g.limb([P(0, 0), P(3.4, 0), P(6, .8)], [1.9, 1.5, .7]), ICE_DEEP, "round", bias=1.2, shadow=False)
    # the head: wound over a skull, the jaw hanging in it
    hx, hy = cx + 5, 9 + t
    g.part(g.poly([(hx - 7, hy - 1), (hx - 5, hy - 6), (hx, hy - 8), (hx + 5, hy - 6), (hx + 6.6, hy - 1), (hx + 5.6, hy + 4), (hx + 4, hy + 8.4), (hx - 1, hy + 8.4), (hx - 5, hy + 4.6)]), LINEN, "flat", bias=-2.4)
    for pts, b in (([(-5, -5.6), (0, -8.4), (5.4, -6), (6, -3.4), (-6.8, -2.4)], .5), ([(-7.2, -2.6), (-2, -3.4), (-3, 1), (-6.4, 3)], -.2), ([(-6.4, 2.2), (6.4, 1.8), (5.8, 4.2), (-5, 5.2)], .3), ([(-4.8, 4.8), (.8, 4.4), (-.4, 8.8), (-2.4, 8.4)], -.1)):
        g.part(g.poly([(hx + x, hy + y) for x, y in pts]), LINEN, "bevel", bevel=1.6, bias=b, shadow=False)
    g.part(g.poly([(hx - 5, hy - 6), (hx + 1, hy - 8), (hx + 7, hy - 1.6), (hx + 5.8, hy - .2), (hx + .4, hy - 4.6)]), LINEN, "bevel", bevel=1.2, bias=.8, shadow=False)
    for x, w in ((0, 2), (4, 2)):
        g.dots([(hx + x, hy), (hx + x + 1, hy)], EYE); g.px(hx + x + (x == 0), hy, "#ffffff")
    for x in (1, 3):
        g.dots([(hx + x + .4, hy + 5), (hx + x + .4, hy + 6 + attack)], "#eae4d4")
    g.part(g.limb([(hx - 6, hy + 1), (hx - 10, hy + 3 + s * .6), (hx - 13, hy + 8 + s)], [2.2, 2, .8]), LINEN, "flat", bias=-.4)
    # what the cold did to it
    for x, y, a, ln in ((cx - 6, 18 + t, -58, 8), (cx - 5, 15 + t, -34, 9), (cx - 6, 23 + t, -80, 6)):
        spire(g, x, y, a, ln, 4, ICE, .2)
    for x, y, ln in ((ax - 3, ay + 3, 5), (cx + 2, 32, 4), (el[0], el[1] + 2, 5)):
        spire(g, x, y, 180, ln, 2.2, FROST, 0, split=False)
    if attack:
        glint(g, ha[0] + 11, ha[1] - 1, 4)
        for a, ln in ((70, 9), (92, 11), (114, 8)):
            P = along(ha[0] + 11, ha[1] - 1, a)
            spire(g, *P(4, 0), a, ln, 3.4, ICE, .3)
    return g.image()


def wraith(f, attack=False):
    """Cold with a shape: a hood, two eyes, sleeves that end in frost."""
    g = small(attack)
    t, s = (0, -1, -2)[f], (0, 1.4, -1.2)[f]
    cx = 24
    g.shadow_on_floor(24, 45.4, 8, 1.6, 90)
    hem = [(cx + 13 + s, 36), (cx + 10 + s, 43), (cx + 6, 37.4), (cx + 2 + s, 44), (cx - 3, 38), (cx - 8 + s, 43), (cx - 11, 36), (cx - 16 + s, 38)]
    g.part(g.poly([(cx - 8, 15 + t), (cx + 8, 15 + t), (cx + 11, 26 + t)] + hem + [(cx - 12, 26 + t)]), SHROUD, "bevel", bevel=5, bias=.1)
    for x in (-7, -1, 5):
        g.crease([(cx + x * .7, 22 + t), (cx + x * 1.3 + s, 38)], -1)
        g.crease([(cx + x * .7 + 1.4, 24 + t), (cx + x * 1.3 + 1.6 + s, 37)], 1)
    for x, y in hem[1::2]:
        g.part(g.poly([(x - 1.8, y - 3), (x + 1.8, y - 3), (x + .2, y + 2)]), FROST, "flat", bias=.2, line=False)
    for d in (-1, 1):
        far = 5 * attack * (d > 0)
        up = POSE["ready"] and d > 0      # one sleeve lifted, a light coming in it
        ex, ey = cx + d * 13 + far, 25 + t - 6 * attack * (d > 0) - 9 * up
        g.part(g.poly([(cx + d * 6, 16 + t), (cx + d * 11 + far * .6, 18 + t), (ex + d * 3, ey - 3), (ex + d * 2, ey + 7), (ex - d * 3, ey + 3), (cx + d * 6, 26 + t)]), SHROUD, "bevel", bevel=2.4, bias=.4)
        for q in (-1, 0, 1):
            P = along(ex + d * 2, ey, d * (84 + q * 22) if far else 30 + q * 26 if up else d * (100 + q * 24))
            g.part(g.limb([P(0, 0), P(6.4, 0)], [2, .7]), FROST, "round", bias=.4, shadow=False)
        if up:
            g.halo(ex + 5, ey - 8, 6, "#a05cff", 130)
            star(g, ex + 5, ey - 8, 4, DUSKY, 0, .9)
    hy = 13 + t
    g.part(g.poly([(cx - 9, hy + 6), (cx - 8.6, hy - 3), (cx - 3, hy - 9.4), (cx + 5, hy - 10.4), (cx + 11 + s * .4, hy - 7), (cx + 8, hy - 4), (cx + 9.4, hy + 6), (cx, hy + 11)]), SHROUD, "bevel", bevel=3.4, bias=.5)
    g.part(g.poly([(cx - 5, hy + 4), (cx - 4.6, hy - 2), (cx + 1.4, hy - 5.4), (cx + 6.4, hy - 2), (cx + 6.6, hy + 4), (cx + 1, hy + 8)]), DARK, "flat", bias=-1.3)
    g.halo(cx + 1, hy + 1, 5, "#a05cff", 110)
    for x in (-2, 3):
        g.dots([(cx + x, hy), (cx + x + 1, hy), (cx + x, hy + 1), (cx + x + 1, hy + 1), (cx + x + (x > 0) * 2 - .5, hy - 1)], "#d49cff"); g.px(cx + x + 1, hy, "#ffffff")
    if attack:
        g.dots([(cx, hy + 4), (cx + 1, hy + 4), (cx + 2, hy + 4), (cx, hy + 5), (cx + 1, hy + 5)], "#a05cff")
        star(g, cx + 27, 15, 7, DUSKY, 15, .8)
    g.part(g.poly([(cx - 6, hy + 8), (cx + 7, hy + 8), (cx + 1, hy + 13)]), GOLD, "bevel", bevel=1.2)
    return g.image()


def scarab(f, attack=False):
    """A burial scarab, its gold shell full of ice; it opens to bite."""
    g = small()
    g.shadow_on_floor(23, 41, 15, 2, 100)
    ready = POSE["ready"]       # down on its legs, the shell coming up, the jaws wide
    y = 29 + (0, -1, 0)[f] + ready
    k = (0, 1.6, -1.6)[f]
    for i, x in enumerate((12, 20, 28)):   # legs
        w = k * (1 if i % 2 else -1)
        g.part(g.limb([(x, y + 4), (x - 4 + w, y + 6), (x - 5 + w, 41)], [3, 2.4, 1.2], smooth=False), CHITIN, "round", bias=-.1)
        g.part(g.limb([(x + 4, y + 5), (x + 6 - w, y + 8), (x + 4 - w, 42)], [3, 2.4, 1.2], smooth=False), CHITIN, "round", bias=.4)
    if attack:   # the shell open, wings of frost
        for a, ln in ((-58, 18), (-34, 20), (-12, 17)):
            P = along(20, y - 4, a)
            g.part(g.poly([P(0, -2), P(ln * .7, -4.6), P(ln, 0), P(ln * .7, 3), P(0, 2)]), FROST, "bevel", bevel=1.4, bias=-.2)
    g.part(g.poly([(6, y + 5), (7, y - 4), (14, y - 12), (24, y - 13), (32, y - 7), (34, y + 5)], smooth=False), CHITIN, "round", bias=-.1)
    lift = 4 if attack else 2 * ready
    g.part(g.poly([(4 - lift, y + 3 - lift * 1.6), (6 - lift, y - 5 - lift * 1.6), (13 - lift, y - 13 - lift), (22, y - 14 - lift * .4), (29, y - 9), (30, y + 2), (18, y + 4)]), SHELL, "round", bias=.1, gain=1.15)
    g.crease([(5 - lift, y + 1 - lift), (15, y - 4 - lift * .6), (29, y - 4)], -1)
    g.crease([(12 - lift, y - 11 - lift), (15, y - 4 - lift * .6), (14, y + 3)], -1)
    for x, yy, a, ln in ((14, y - 12, -24, 8), (20, y - 13, 0, 10), (25, y - 11, 20, 7)):
        spire(g, x - lift * .6, yy + 2 - lift * .6, a, ln, 4.6, ICE, .2)
    g.part(g.ell(20 - lift * .5, y - 5 - lift * .4, 3.2), GOLD, "round", bias=.4)
    g.part(g.ell(20 - lift * .5, y - 5 - lift * .4, 1.9), FROST, "round", bias=(.2, .9, .5)[f], shadow=False)
    g.part(g.poly([(29, y - 7), (35, y - 7), (39, y - 2), (39, y + 3), (34, y + 6), (29, y + 4)]), CHITIN, "round", bias=.4)
    for s2, o in ((-1, -2), (1, 3)):   # horned jaws
        w = (2.4 * attack + 3.4 * ready) * s2
        g.part(g.limb([(37, y + o * .6), (42, y + o + w), (45.6, y + s2 * .6 + 1 + w * .5)], [3, 2.6, .8]), SHELL, "round", bias=.3)
    g.part(g.limb([(33, y - 6), (37, y - 12), (41, y - 13)], [3.4, 2.6, .8]), SHELL, "round", bias=.4)
    g.dots([(35, y - 2), (36, y - 2), (35, y - 1), (36, y - 1)], EYE); g.px(36, y - 2, "#ffffff")
    return g.image()


def hound(f, attack=False):
    g = small(attack)
    g.shadow_on_floor(22 + 4 * attack, 45, 16, 1.8, 100)
    q = wolf(g, 21.6 if not attack else 25, 28.6 + (0, .8, 0)[f] + .8 * POSE["ready"], .8, f, PELT, PELT_IN, EYE, bite=attack)
    for a, b, ln in ((-8, -4, 7), (-1, -4.6, 9)):
        spire(g, *q(a, b), -30, ln, 3.4, ICE, .2)
    if attack:
        g.part(g.ring(54, 26, 17, 4.4, ry=15, a0=-60, a1=54), FROST, "round", bias=.1, line=False)
    return g.image()


def golem(f, attack=False):
    """A Glacier Golem: a berg on legs, a cold star for a heart."""
    g = small()
    cx, t = 24, (0, 1, 1)[f]
    s = (0, 1, -1)[f]
    g.shadow_on_floor(24, 45.6, 17, 2, 100)
    for x, a, ln, w in ((-8, -30, 14, 7), (8, 30, 14, 7), (0, 0, 13, 7)):
        spire(g, cx + x, 15 + t, a, ln, w, ICE, 0)
    for d in (-1, 1):
        x = cx + d * 7 + s * d * .6
        g.part(g.poly([(x - 5, 33), (x + 5, 33), (x + 6.4, 45.4), (x - 6.4, 45.4)]), ICE_DEEP, "bevel", bevel=2.4, bias=.3)
        g.crease([(x - 4, 40), (x + 5, 39)], -1, smooth=False)
    g.part(g.poly([(cx - 14, 15 + t), (cx - 6, 11 + t), (cx + 6, 11 + t), (cx + 14, 15 + t), (cx + 15, 25 + t), (cx + 9, 36), (cx - 9, 36), (cx - 15, 25 + t)]), ICE, "bevel", bevel=4, bias=-.2)
    g.part(g.poly([(cx - 14, 15 + t), (cx - 6, 11 + t), (cx - 3, 20 + t), (cx - 10, 26 + t)]), ICE, "flat", bias=1, line=False, shadow=False)
    g.part(g.poly([(cx + 14, 16 + t), (cx + 15, 25 + t), (cx + 9, 35), (cx + 5, 28 + t)]), ICE_DEEP, "flat", bias=.4, line=False, shadow=False)
    g.stroke([(cx - 3, 20 + t), (cx - 10, 26 + t), (cx - 7, 35)], "#c8f0ff", 210, smooth=False)
    g.halo(cx, 26 + t, 8, "#ffffff", 100)
    star(g, cx + .5, 26 + t, 5.4, FROST, f * 15, .9)
    hy = 13 + t
    g.part(g.poly([(cx - 6, hy - 5), (cx + 6, hy - 5), (cx + 7.4, hy + 2), (cx + 4, hy + 7), (cx - 4, hy + 7), (cx - 7.4, hy + 2)]), ICE_DEEP, "bevel", bevel=2.2, bias=.4)
    g.part(g.poly([(cx - 5.4, hy - .6), (cx + 5.4, hy - .6), (cx + 4.6, hy + 2.6), (cx - 4.6, hy + 2.6)]), DARK, "flat", bias=-1.3, shadow=False)
    for k, c in ((1, EYE), (2, "#ffffff"), (3, EYE)):
        pair(g, cx, k, hy + 1, c)
    tufts(g, [(cx + x, 13 + t) for x in (-11, 11)], 4, 7, PELT, .5)
    for d in (-1, 1):
        up = 13 * attack + 6 * POSE["ready"]
        hx, hy2 = cx + d * (17.4 - 2 * attack), 34 + t - up * 1.7
        g.part(g.limb([(cx + d * 13, 18 + t), (cx + d * 18, 25 + t - up * .6), (hx, hy2 - 3 + up * .4)], [8, 6.4, 7]), ICE_DEEP, "round", bias=.4)
        g.part(g.poly([(hx - 6, hy2 - 3), (hx - 3, hy2 - 6), (hx + 4, hy2 - 6), (hx + 6, hy2 - 1), (hx + 4, hy2 + 5), (hx - 4, hy2 + 5)]), ICE, "bevel", bevel=2.4, bias=.2)
        g.crease([(hx - 1, hy2), (hx - 1, hy2 + 4)], -1, smooth=False); g.crease([(hx + 2, hy2), (hx + 2, hy2 + 4)], -1, smooth=False)
        spire(g, cx + d * 14, 15 + t, d * 40, 8, 5, ICE, .3)
    return g.image()


GARGOYLE = ramp("#0a1020", "#2c3a5a", "#566c92", "#88a2c4", "#c0d4ea", "#ffffff")


def gargoyle(f, attack=False):
    """An Icicle Gargoyle: grey stone crouched on its ledge, wings hung with ice, horns, a maw."""
    g = small()
    ready = POSE["ready"]
    cx, s = 24, (0, 2.6, -1.8)[f] if POSE["lively"] else (0, 1, .4)[f]
    g.shadow_on_floor(24, 45.6, 15, 1.8, 100)
    for d in (-1, 1):
        o = 3 * attack + s - 4 * ready
        pts = [(cx + d * 5, 21), (cx + d * 12, 10 - o), (cx + d * 20, 5 - o), (cx + d * 22.6, 16 - o * .5), (cx + d * 21, 25), (cx + d * 17, 21), (cx + d * 15, 29), (cx + d * 11, 24), (cx + d * 7, 30)]
        g.part(g.poly(pts), GARGOYLE, "bevel", bevel=2.6, bias=-.4)
        for a, b in ((pts[2], pts[4]), (pts[2], pts[6]), (pts[1], pts[8])):
            g.crease([a, b], 1, smooth=False)
        for x, y, ln in ((cx + d * 21, 24, 6), (cx + d * 15, 28, 8), (cx + d * 18, 20, 5)):
            spire(g, x, y, 180, ln, 3, FROST, 0, split=False)
    g.part(g.poly([(cx - 15, 40), (cx + 15, 40), (cx + 17, 45.6), (cx - 17, 45.6)]), GARGOYLE, "bevel", bevel=1.8)
    for x in (-8, 0, 8):
        g.crease([(cx + x, 41), (cx + x, 45)], -1, smooth=False)
    for d in (-1, 1):
        g.part(g.limb([(cx + d * 5, 33), (cx + d * 11, 30), (cx + d * 9, 39)], [8, 7, 4.4]), GARGOYLE, "round", bias=.2)
        g.part(g.limb([(cx + d * 6, 21), (cx + d * 8, 30), (cx + d * 4, 38)], [6, 5, 4]), GARGOYLE, "round", bias=.4)
        for q in (-1.6, 0.2, 2):
            g.part(g.limb([(cx + d * 4 + q, 38), (cx + d * 4 + q * 1.4, 41.4)], [1.6, .8]), HORN, "round", shadow=False)
    g.part(g.poly([(cx - 7, 19), (cx + 7, 19), (cx + 6, 30), (cx, 35), (cx - 6, 30)]), GARGOYLE, "bevel", bevel=3, bias=.3)
    for y in (25, 28.4):
        g.crease([(cx - 4, y), (cx + 4, y)], -1, smooth=False)
    hy = 14 - attack
    for d in (-1, 1):
        g.part(g.limb([(cx + d * 5, hy - 4), (cx + d * 9, hy - 7), (cx + d * 8.4, hy - 12)], [4, 3, .8]), HORN, "round", bias=.1)
        g.part(g.poly([(cx + d * 6, hy - 2), (cx + d * 12, hy - 5), (cx + d * 8, hy + 3)]), GARGOYLE, "bevel", bevel=1.2, bias=.2)
    g.part(g.poly([(cx - 7, hy - 4), (cx, hy - 7), (cx + 7, hy - 4), (cx + 7, hy + 4), (cx + 3.4, hy + 9), (cx - 3.4, hy + 9), (cx - 7, hy + 4)]), GARGOYLE, "round", bias=.5, gain=1.15)
    pair(g, cx, 2, hy, "#0a1226"); pair(g, cx, 3, hy, EYE); pair(g, cx, 4, hy, "#ffffff" if attack or ready or f == 1 else EYE); pair(g, cx, 5, hy - 1, "#0a1226"); pair(g, cx, 4, hy - 1, "#0a1226")
    g.part(g.poly([(cx - 4.4, hy + 3.4), (cx + 4.4, hy + 3.4), (cx + 3, hy + 5.6 + 3 * attack + 1.6 * ready), (cx - 3, hy + 5.6 + 3 * attack + 1.6 * ready)]), FROST if attack else DARK, "flat", shadow=False, bias=.6 if attack else -1)
    for x in (-3, 3):
        g.part(g.poly([(cx + x - 1, hy + 3), (cx + x + 1, hy + 3), (cx + x, hy + 6)]), HORN, "flat", bias=1.4, line=False, shadow=False)
    if attack:
        g.halo(cx, hy + 6, 7, EYE, 110)
    return g.image()


def wisp(f, attack=False):
    """A piece of the aurora that fell in and stayed: a flame of green over violet, with a face."""
    g = small()
    cx, y = 24, 25 + (0, -1.4, -2.6)[f]
    s = (0, 2, -1.6)[f]
    ready = POSE["ready"]       # drawn in on itself, its sparks with it
    k = 1.12 if attack else .82 if ready else 1
    g.shadow_on_floor(24, 45, 6, 1.4, 80)
    g.part(g.poly([(cx - 11 * k, y + 5), (cx - 12 * k, y - 4), (cx - 8 * k, y - 12), (cx - 8 + s, y - 20), (cx - 3, y - 13), (cx + 2 + s, y - 23), (cx + 6, y - 13), (cx + 11 + s, y - 17), (cx + 12 * k, y - 4), (cx + 11 * k, y + 6), (cx + 4, y + 13), (cx + 1 - s, y + 20), (cx - 4, y + 13)], smooth=True), DUSKY, "round", bias=-.3)
    g.part(g.poly([(cx - 8 * k, y + 4), (cx - 8.6 * k, y - 4), (cx - 5, y - 8), (cx - 4 + s * .7, y - 14), (cx, y - 9), (cx + 3 + s * .7, y - 15), (cx + 8, y - 6), (cx + 8 * k, y + 5), (cx + 1, y + 11)], smooth=True), GREEN, "round", bias=.1, line=False, shadow=False)
    g.part(g.ell(cx, y + 1, 5.6 * k, 6 * k), GREEN, "round", bias=1.2, line=False, shadow=False)
    for d in (-1, 1):
        g.dots([(cx + d * 3 - .5, y), (cx + d * 3 - .5, y + 1), (cx + d * 3 - .5, y - 1), (cx + d * 3 - .5 + d * .6, y)], "#0a3a4a")
    if attack:
        g.dots([(cx - 1, y + 4), (cx, y + 4), (cx - 1, y + 5), (cx, y + 5)], "#0a3a4a")
        for a in range(0, 360, 60):
            q = math.radians(a + 20)
            star(g, cx + math.cos(q) * 18, y + math.sin(q) * 17, 3.6, GREEN if a % 120 else DUSKY, 0, .8)
    if ready:
        for a in range(0, 360, 60):
            q = math.radians(a)
            star(g, cx + math.cos(q) * 12, y + math.sin(q) * 12, 2.8, GREEN if a % 120 else DUSKY, 0, .9)
    for q in range(3 * (not ready)):
        a = f * .7 + q * 2.1
        x2, y2 = cx + math.cos(a) * 16, y + 3 + math.sin(a) * 9
        g.part(g.ell(x2, y2, 1.6), GREEN if q % 2 else DUSKY, "round", bias=.9)
    return g.image()


def revenant(f, attack=False):
    """A knight of the old court, still on guard: a closed helm with a violet plume, a tattered cloak,
    a kite shield, a sword of ice."""
    g = small(attack)
    cx, t = 22, (0, 1, 0)[f]
    s = (0, 1, -1)[f]
    g.shadow_on_floor(23, 45.4, 13, 1.8, 100)
    g.part(g.poly([(cx - 8, 15 + t), (cx + 6, 15 + t), (cx + 8, 38), (cx + 3, 42), (cx - 2 + s, 38.4), (cx - 7 + s, 43), (cx - 11 + s, 38), (cx - 15 + s, 41), (cx - 12, 26)]), VIOLET, "bevel", bevel=3, bias=-.4)
    for d in (-1, 1):
        x = cx + d * 4.4 + (s if d < 0 else -s)
        g.part(g.limb([(cx + d * 4, 31), (x, 41)], [6.6, 5]), MIDNIGHT, "round", bias=.1)
        g.part(g.poly([(x - 2.8, 40), (x + 2.8, 40), (x + 5.4, 45.4), (x - 2.8, 45.4)]), MIDNIGHT, "bevel", bevel=1.4, bias=.2)
        g.part(g.poly([(x - 2.6, 33), (x + 1, 31.4), (x + 3, 33.6), (x + .6, 38)]), GOLD, "bevel", bevel=1.1)
    if attack:
        P = along(cx + 14, 23, 82)
    elif POSE["ready"]:     # the sword back over its shoulder
        P = along(cx + 15, 20, -22)
    else:
        P = along(cx + 14.4, 28 + t, 14)
    g.part(g.limb([P(-4, 0), P(2, 0)], 2.2, smooth=False), NAVY, "round")
    ln = 22 if not attack else 27
    g.part(g.poly([P(2, -2.4), P(ln - 3, -2.4), P(ln, 0), P(ln - 3, 2.4), P(2, 2.4)]), ICE, "bevel", bevel=1.4, bias=.6)
    g.part(g.poly([P(1, -5), P(3.4, -5), P(3, 0), P(3.4, 5), P(1, 5)]), GOLD, "bevel", bevel=1)
    g.part(g.poly([(cx - 8.4, 15 + t), (cx + 8.4, 15 + t), (cx + 7.4, 24 + t), (cx + 5.6, 32), (cx - 5.6, 32), (cx - 7.4, 24 + t)]), MIDNIGHT, "bevel", bevel=3, bias=.2)
    g.stroke([(cx - 7, 17 + t), (cx, 23 + t), (cx + 6.4, 17 + t)], "#f0bc44", smooth=False)
    g.part(g.poly([(cx - 6.6, 29), (cx + 6.6, 29), (cx + 7.4, 34.6), (cx, 37), (cx - 7.4, 34.6)]), MIDNIGHT, "bevel", bevel=1.6, bias=-.1)
    g.stroke([(cx - 7, 34), (cx - .5, 36), (cx + 6, 34)], "#f0bc44", smooth=False)
    hx, hy2 = P(-1, 0)
    g.part(g.limb([(cx + 8, 18 + t), (cx + 12, 23 + t - 3 * attack), (hx, hy2)], [6, 5, 4]), MIDNIGHT, "round", bias=.3)
    g.part(g.ell(cx + 8, 17 + t, 5, 4.4), MIDNIGHT, "round", bias=.5)
    hy = 10 + t
    g.part(g.limb([(cx - 1, hy - 7), (cx - 7, hy - 8 - s * .4), (cx - 12, hy - 3 + s), (cx - 13, hy + 4 + s)], [3.4, 5, 4, 1]), DUSKY, "round", bias=-.1)
    g.part(g.poly([(cx - 6.4, hy - 2), (cx - 3, hy - 7), (cx + 3, hy - 7), (cx + 7, hy - 2), (cx + 7.6, hy + 4), (cx + 3, hy + 8), (cx - 4.4, hy + 7), (cx - 6.4, hy + 3)]), MIDNIGHT, "round", bias=.6, gain=1.15)
    g.part(g.poly([(cx - .6, hy - 1), (cx + 8, hy - 1), (cx + 7.6, hy + 1.6), (cx - .6, hy + 1.6)]), DARK, "flat", bias=-1.3, shadow=False)
    g.dots([(cx + 2, hy), (cx + 3, hy), (cx + 5, hy), (cx + 6, hy)], EYE); g.px(cx + 3, hy, "#ffffff"); g.px(cx + 6, hy, "#ffffff")
    g.stroke([(cx + 1, hy - 7), (cx + 3.6, hy - 2)], "#f0bc44", smooth=False)
    for x in (2, 4, 6):
        g.px(cx + x, hy + 4, "#050a1a")
    # the shield
    sx, sy = cx - 6.4, 28 + t
    g.part(g.poly([(sx - 6.6, sy - 9), (sx, sy - 11), (sx + 6.6, sy - 9), (sx + 6, sy + 3), (sx, sy + 11), (sx - 6, sy + 3)]), GOLD, "bevel", bevel=1.3)
    g.part(g.poly([(sx - 5, sy - 7.6), (sx, sy - 9.2), (sx + 5, sy - 7.6), (sx + 4.6, sy + 2.4), (sx, sy + 8.6), (sx - 4.6, sy + 2.4)]), ICE_DEEP, "bevel", bevel=2, bias=.4, shadow=False)
    glint(g, sx - .5, sy - 2, 3)
    if attack:
        g.part(g.ring(cx + 32, 24, 17, 5, ry=15, a0=-66, a1=52), FROST, "round", bias=.1, line=False)
    return g.image()


def serpent(f, attack=False):
    """A Rime Serpent up through its hole in the ice: finned, sea green, a crest of spines."""
    g = small(attack)
    s = (0, 1.2, -1)[f]
    # the hole and the broken ice round it
    g.part(g.ell(22, 40.6, 18, 5.4), PELT, "bevel", bevel=1.6, bias=.2)
    g.part(g.ell(22, 40.4, 14.6, 3.8), NAVY, "flat", bias=-.6, shadow=False)
    ready = POSE["ready"]       # reared back
    ax = 7 * attack - 4 * ready
    path = [(18, 42), (13 + s, 34), (17 + s, 26), (25 + s, 21), (24 + ax * .4, 13), (29 + ax, 9 + ax * .5)]
    # the fin down its back, behind
    for x, y, a, ln in ((11 + s, 35, -96, 7), (12 + s, 29, -74, 9), (17 + s, 23, -46, 9), (20 + s, 17, -84, 9), (21 + ax * .4, 11, -50, 9)):
        spire(g, x, y, a, ln, 5.4, ICE, 0)
    g.part(g.limb(path, [11, 10.4, 9.6, 8.8, 8, 8]), SCALE, "round", bias=.1, gain=1.15)
    g.part(g.limb([(x + 2.6, y + .8) for x, y in path[:-1]], [4, 4, 3.6, 3, 2.4]), BELLY, "flat", bias=.1, line=False, shadow=False)
    for x, y in ((16 + s, 37), (16 + s, 33), (18 + s, 29.6), (21.6 + s, 26.6), (26 + s, 23.6), (28 + s, 19.6)):
        g.crease([(x - 1, y - 1), (x + 3, y)], -1, smooth=False)
    x, y = path[-1]
    for a, ln in ((-60, 9), (-84, 8), (-36, 8)):
        spire(g, x - 2, y - 2, a, ln, 4, FROST, 0)
    j = 3.4 * attack + 1.6 * ready
    g.part(g.poly([(x - 2, y + 2), (x + 5, y + 3 + j * .5), (x + 11, y + 3.6 + j), (x + 8, y + 6 + j), (x, y + 6.4)]), SCALE, "bevel", bevel=1.4, bias=-.3)
    if attack or ready:
        g.part(g.poly([(x + 2, y + 2), (x + 11, y + 1.6), (x + 9, y + 6), (x + 2, y + 5)]), RED, "flat", bias=-1.2, line=False, shadow=False)
    g.part(g.poly([(x - 5, y), (x - 2, y - 5), (x + 4, y - 5.4), (x + 8, y - 2), (x + 13, y - .4), (x + 12.4, y + 2.4), (x + 4, y + 3.4), (x - 3, y + 4)]), SCALE, "bevel", bevel=2.2, bias=.5)
    for q in (6, 9.4):
        g.part(g.poly([(x + q - 1, y + 2), (x + q + 1, y + 2), (x + q, y + 5 + attack)]), HORN, "flat", bias=1.4, shadow=False, line=bool(attack))
    g.dots([(x + 2, y - 2), (x + 3, y - 2), (x + 4, y - 2), (x + 2, y - 3)], "#0a1226"); g.dots([(x + 3, y - 2), (x + 4, y - 1)], "#ffec9c")
    for x2, y2, r in ((8, 41, 3), (17, 44, 3.4), (30, 43.6, 3), (37, 41, 2.6)):   # floes over the rim
        g.part(g.poly([(x2 - r, y2), (x2 - r * .3, y2 - r * .7), (x2 + r, y2 - r * .2), (x2 + r * .4, y2 + r * .6)]), PELT, "bevel", bevel=1, bias=.4)
    return g.image()


def serpent_below(f, attack=False):
    """Under the ice: only its shadow and the tip of a fin."""
    g = small()
    s = (0, 1.6, -1.4)[f]
    g.part(g.ell(23, 40.4, 18, 5.2), ICE, "bevel", bevel=1.4, bias=.2)
    g.part(g.limb([(9, 41 + s * .3), (17, 39 - s * .5), (25, 41 + s * .5), (34, 39.6)], [2, 5, 5, 3]), SCALE, "flat", bias=-1, line=False, shadow=False)
    for x, a, ln in ((19 + s, -28, 8), (23.6 + s, -18, 11), (28 + s, -12, 7)):
        spire(g, x, 40, a, ln, 5, SCALE, .8)
    g.stroke([(10, 37), (14, 36)], "#ffffff", smooth=False); g.stroke([(31, 44), (36, 43)], "#ffffff", smooth=False)
    return g.image()


# =================================================================================================
# the Court's relics (48x48): each a piece of its owner, turning in the air

def relic(who, f, attack=False):
    g = small()
    y = 23 + (0, -1.4, -2)[f] - 3 * POSE["ready"]
    cx = 24
    g.shadow_on_floor(24, 45, 8, 1.6, 90)
    if who == "warden":   # a shard of the shield, bound in gold
        for a, ln in ((-52, 15), (52, 15), (128, 14), (-128, 14)):
            spire(g, cx, y, a, ln + 2 * attack, 6, ICE_DEEP, .2)
        g.part(g.poly([(cx, y - 18), (cx + 9, y - 6), (cx + 8, y + 6), (cx, y + 17), (cx - 8, y + 6), (cx - 9, y - 6)]), GOLD, "bevel", bevel=1.6)
        g.part(g.poly([(cx, y - 15), (cx + 6.6, y - 5.4), (cx + 6, y + 5), (cx, y + 14), (cx - 6, y + 5), (cx - 6.6, y - 5.4)]), ICE, "bevel", bevel=2.4, bias=.2, shadow=False)
        g.part(g.poly([(cx, y - 15), (cx, y + 14), (cx - 6, y + 5), (cx - 6.6, y - 5.4)]), ICE, "flat", bias=1, line=False, shadow=False)
        heart, lit = FROST, "#7ce4fa"
    elif who == "oracle":   # the star off the staff, in its horns
        for d in (-1, 1):
            curtain(g, cx + d * 2 - (d < 0), y + 14, d, f, AURORA, DUSK, 14, 24, seed=d)
            g.part(g.limb([(cx + d * 2, y + 15), (cx + d * 11, y + 9), (cx + d * 13, y - 4), (cx + d * 6, y - 15)], [4.4, 4, 3.4, .8]), GOLD, "round", bias=.2)
        g.part(g.poly([(cx, y - 13), (cx + 8, y), (cx, y + 13), (cx - 8, y)]), GREEN, "bevel", bevel=3, bias=.1)
        heart, lit = DUSKY, AURORA[3]
    else:   # a tooth of his axe, still bleeding
        for d in (-1, 1):
            g.part(g.poly([(cx + d * 2, y - 5), (cx + d * 8, y - 12), (cx + d * 17, y - 15), (cx + d * 18.4, y - 2), (cx + d * 14, y + 9), (cx + d * 8, y + 5), (cx + d * 2, y + 5)]), ICE, "bevel", bevel=3, bias=.1)
            g.stroke([(cx + d * 16.4 - .5, y - 14), (cx + d * 17.6 - .5, y - 2), (cx + d * 13.6 - .5, y + 8)], "#ffffff", smooth=False)
        g.part(g.poly([(cx, y - 18), (cx + 5, y - 8), (cx + 4, y + 9), (cx, y + 18), (cx - 4, y + 9), (cx - 5, y - 8)]), LEATHER, "bevel", bevel=2, bias=.5)
        heart, lit = RED, "#ff7a80"
    g.halo(cx - .5, y, 10, lit, 110)
    star(g, cx, y, 6.4 + 3 * attack + (f == 1), heart, f * 22, .9)
    g.dots([(cx - 1, y - 1), (cx, y - 1), (cx - 1, y), (cx, y)], "#ffffff")
    if attack:
        for k in range(6):
            a = math.radians(k * 60 + 30)
            glint(g, cx + math.cos(a) * 19, y + math.sin(a) * 19, 2, "#ffffff", lit)
    return g.image()


def _frames(fn):
    """The idle frames, the strike and, `lively`, how it makes ready for that."""
    return ([fn(0), fn(1), fn(2)], fn(0, True)) + ((readied(fn, 0),) if POSE["lively"] else ())


KEEPERS = {"Rime Colossus": colossus, "Aurora Matron": matron, "Frostfang Alpha": alpha}
MINIONS = {"Rimebound Mummy": mummy, "Frost Wraith": wraith, "Glacial Scarab": scarab, "Frostfang Hound": hound, "Glacier Golem": golem,
           "Icicle Gargoyle": gargoyle, "Aurora Wisp": wisp, "Frozen Revenant": revenant, "Rime Serpent": serpent, "Rime Serpent Below": serpent_below}
RELICS = {"Rime Relic": "warden", "Aurora Relic": "oracle", "Reaver Relic": "reaver"}


def keepers():
    """name -> ([idle frames], the strike, two cells wide[, ready for it])"""
    return {name: _frames(fn) for name, fn in KEEPERS.items()}


def minions():
    return {name: _frames(fn) for name, fn in MINIONS.items()}


def relics():
    return {name: _frames(lambda f, attack=False, w=who: relic(w, f, attack)) for name, who in RELICS.items()}


def all_sprites(only=""):
    """For previews."""
    every = {**keepers(), **minions(), **relics()} if not only else keepers() if only == "keepers" else {**minions(), **relics()}
    return {n: fr + a for n, (fr, *a) in every.items()}
