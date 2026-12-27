"""The Frozen Court at 80x80 (tools/build_ice_tomb.py puts them on their sheet), drawn with the
Crucible's forge (tools/crucible/forge.py): three idle frames, a strike two cells wide reaching out to
the right, and a row more for each form.

- Kaldrun, the Rime Warden: a knight the glacier grew over. Midnight plate edged in old gold, a
  ridge of ice standing out of his back, great curled horns, a slab of clear ice with a star frozen in
  it for a shield, a frost blade as tall as he is. In his Permafrost there is more ice than knight.
- Ysolde, the Aurora Oracle; Hrimgar, the Frost Reaver: each with its own section below."""
import math

from black_between.bosses import spectral
from crucible.caedryn import along
from crucible.forge import Figure, ramp
from crucible.upper import pair

CELL = 80

ICE = ramp("#0a2448", "#1e5a94", "#3f94d0", "#7ecbf4", "#c8f0ff", "#ffffff")
ICE_DEEP = ramp("#061430", "#102e60", "#1f5490", "#3a82c0", "#74b8e6", "#c0ecff")
FROST = ramp("#1c6a9c", "#3cb0dc", "#7ce4fa", "#c4faff", "#ffffff", "#ffffff")
MIDNIGHT = ramp("#050a1a", "#101e44", "#203a74", "#3a60a8", "#729cdc", "#c8e2ff")
NAVY = ramp("#03060f", "#0a1228", "#142242", "#22365e", "#3a5484", "#6486b8")
GOLD = ramp("#2a1406", "#744610", "#bc8420", "#f0bc44", "#ffe898", "#ffffff")
FUR = ramp("#2c3a56", "#6a7e9e", "#a4b8d2", "#d8e6f4", "#ffffff", "#ffffff")
HORN = ramp("#1e1c28", "#565468", "#948fa0", "#cfc8c8", "#f6f0e4", "#ffffff")
DARK = ramp("#02040a", "#050a18", "#0a1226", "#121e38", "#1c2c4c", "#2c4066")


# what the Elder tomb's run asks for (elder.py): `lively`, a second step for those that had none and a pose of
# its own before the strike; `ready`, that pose, while it's drawn. The regular tomb leaves both be.
POSE = {"lively": False, "ready": False}


def readied(fn, *a):
    """What `fn` draws as it makes ready to strike."""
    POSE["ready"] = True
    try:
        return fn(*a)
    finally:
        POSE["ready"] = False


def foot(f, d, strike=False):
    """How far a foot is off the floor: one, then the other."""
    return 2.6 if POSE["lively"] and not strike and not POSE["ready"] and d == (0, -1, 1)[f] else 0


def spire(g, x, y, deg, ln, w, mat=ICE, bias=0.0, split=True):
    """A crystal of ice rooted at (x, y): a lit face and a dark one, meeting at a ridge."""
    P = along(x, y, deg)
    g.part(g.poly([P(-1, -w / 2), P(ln * .72, -w * .46), P(ln, w * .08), P(ln * .8, w * .46), P(-1, w / 2)]), mat, "flat", bias=bias + .7)
    if split:
        g.part(g.poly([P(-1, w * .06), P(ln * .74, w * .04), P(ln, w * .08), P(ln * .8, w * .46), P(-1, w / 2)]), mat, "flat", bias=bias - 1.0, line=False, shadow=False)
        g.stroke([P(ln * .2, -w * .24), P(ln * .66, -w * .22)], "#ffffff", 150, smooth=False)


def glint(g, x, y, r=3, c="#ffffff", c2="#7ce4fa"):
    """A four-pointed sparkle."""
    for d in range(1, r + 1):
        for ex, ey in ((d, 0), (-d, 0), (0, d), (0, -d)):
            g.px(x + ex, y + ey, c if d < r else c2, 255 if d < r else 220)
    g.px(x, y, c)


# =================================================================================================
# Kaldrun, the Rime Warden

def frostblade(g, x, y, deg, ln, k=1.0, ice=False):
    """His sword: gold guard like a snowflake's arm, a blade of blue ice with a white edge."""
    P = along(x, y, deg)
    g.part(g.limb([P(-9 * k, 0), P(2, 0)], 2.8 * k, smooth=False), NAVY, "round", bias=.5)
    g.part(g.ell(*P(-10.4 * k, 0), 2.5 * k), GOLD if not ice else FROST, "round", bias=.2)
    w = 4.3 * k
    g.part(g.poly([P(3, -w), P(ln * .5, -w * .82), P(ln * .84, -w * .9), P(ln, 0), P(ln * .84, w * .9), P(ln * .5, w * .82), P(3, w)]), ICE, "flat", bias=.8)
    g.part(g.poly([P(3, .2), P(ln * .84, .2), P(ln, 0), P(ln * .84, w * .9), P(ln * .5, w * .82), P(3, w)]), ICE, "flat", bias=-1, line=False, shadow=False)
    g.stroke([P(5, 0), P(ln * .8, 0)], "#ffffff", smooth=False)
    for u in (.24, .42, .6):   # runes down the fuller
        g.px(*P(ln * u, -1.6 * k), "#3cb0dc")
        g.px(*P(ln * u + 1.4, 1.4 * k), "#c4faff")
    m = FROST if ice else GOLD
    g.part(g.poly([P(1, -8.4 * k), P(4.6 * k, -10 * k), P(4.4 * k, -4 * k), P(6 * k, 0), P(4.4 * k, 4 * k), P(4.6 * k, 10 * k), P(1, 8.4 * k), P(-1, 0)]), m, "bevel", bevel=1.5 * k, bias=.1)
    g.part(g.ell(*P(2.4 * k, 0), 2 * k), FROST, "round", bias=.8, shadow=False)


def horn(g, x, y, d, mat=HORN, k=1.0):
    """A great horn: out, down a little and up to a point."""
    pts = [(x, y), (x + d * 6 * k, y - 1.5 * k), (x + d * 11 * k, y - 6 * k), (x + d * 11.6 * k, y - 13 * k), (x + d * 8 * k, y - 18.5 * k)]
    g.part(g.limb(pts, [6.4 * k, 6 * k, 4.8 * k, 3 * k, .8]), mat, "round", bias=.2, gain=1.15)
    for q in range(1, 4):
        px, py = pts[q]
        g.crease([(px - 2 * k, py + 1.6 * k), (px + 2 * k, py - 1 * k)] if q == 1 else [(px - 2.4 * k, py - .6), (px + 2.4 * k, py + .6)], -1, smooth=False)


def kaldrun(frame=0, strike=False, permafrost=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 40 + (2 if strike else 0)
    t = (0, 1, int(POSE["lively"]))[f] if not strike else 2
    ready = POSE["ready"]
    ice = permafrost
    trim = FROST if ice else GOLD
    line = "#c4faff" if ice else "#f0bc44"
    plate = ICE_DEEP if ice else MIDNIGHT
    g.shadow_on_floor(cx, 77.2, 29, 2.8, 100)

    # ---- the glacier on his back
    spires = [(-15, -34, 26, 8, -.7), (15, 34, 26, 8, -.9), (-10, -20, 33, 9, -.3), (11, 21, 34, 9, -.5), (-20, -52, 20, 7, -.9), (20, 52, 20, 7, -1.1)]
    if ice:
        spires += [(-3, -10, 29, 9, 0), (4, 11, 29, 9, -.2), (-22, -72, 18, 7, -.9), (22, 72, 16, 7, -1.1)]
    for x, a, ln, w, b in spires:
        spire(g, cx + x, 34 + t, a, ln + (3 if ice else 0) + (f == 1), w, ICE if ice or abs(a) < 40 else ICE_DEEP, b)

    # ---- the cloak: heavy, torn, stiff with rime at the hem
    s = (0, 1, -1)[f]
    hem = [(cx + 23 + s, 70), (cx + 18, 74.6), (cx + 14 + s, 70), (cx + 8, 75.6), (cx, 71), (cx - 8, 75.6), (cx - 14 + s, 70), (cx - 19, 74.6), (cx - 24 + s, 69)]
    g.part(g.poly([(cx - 15, 28 + t), (cx + 15, 28 + t), (cx + 21, 46)] + hem + [(cx - 21, 46)]), NAVY, "bevel", bevel=5, bias=.2)
    for x in (-18, -13, 13, 18):
        g.crease([(cx + x * .8, 42), (cx + x * 1.05 + s, 70)], -1)
    for k, (x, y) in enumerate(hem):
        if k % 2:
            g.part(g.poly([(x - 2.6, y - 3), (x + 2.6, y - 3), (x + .3, y + 2.4)]), FROST, "bevel", bevel=1, line=False)

    # ---- legs
    for d in (-1, 1):
        kx, fx, u = cx + d * 8.6, cx + d * 10.4, foot(f, d, strike)
        g.part(g.limb([(cx + d * 6.6, 53), (kx, 62 - u)], [11, 9.4]), NAVY, "round", bias=.4)
        g.part(g.poly([(kx - 5.4, 62 - u), (kx + 5.4, 62 - u), (fx + 5.8, 73 - u), (fx - 5.8, 73 - u)]), plate, "round", gain=1.2, bias=.1)
        g.part(g.poly([(fx - d * 6, 77.2 - u), (fx - d * 6, 71.6 - u), (fx + d * 3, 71.6 - u), (fx + d * 9, 75 - u), (fx + d * 9.6, 77.2 - u)]), plate, "bevel", bevel=2.2, bias=.2)
        g.stroke([(fx - 5.4, 71.6 - u), (fx + 4.6, 71.6 - u)], line, smooth=False)
        g.part(g.poly([(kx, 54.6 - u), (kx + 5, 58.6 - u), (kx + 3.6, 64.6 - u), (kx, 68 - u), (kx - 3.6, 64.6 - u), (kx - 5, 58.6 - u)]), trim, "bevel", bevel=1.5)
        g.part(g.poly([(kx, 57.6 - u), (kx + 2.4, 60 - u), (kx, 64.6 - u), (kx - 2.4, 60 - u)]), FROST, "bevel", bevel=1.1, bias=.2, shadow=False)

    # ---- the tabard between the hip plates
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 4, 47), (cx + d * 14.6, 46), (cx + d * 18, 55), (cx + d * 14.6, 62.6), (cx + d * 5, 58)]), plate, "bevel", bevel=2.2)
        g.stroke([(cx + d * 5.4 - .5, 57), (cx + d * 14 - .5, 61), (cx + d * 17 - .5, 55)], line, smooth=False)
        g.crease([(cx + d * 6, 51.6), (cx + d * 15.6, 53)], -1, smooth=False)
    g.part(g.poly([(cx - 5, 48), (cx + 5, 48), (cx + 5.6, 64), (cx, 70), (cx - 5.6, 64)]), ICE_DEEP, "bevel", bevel=2, bias=.1)
    g.stroke([(cx - 5, 63), (cx - .5, 68.4), (cx + 4.4, 63)], line, smooth=False)
    glint(g, cx - .5, 57.5, 3)

    # ---- the breastplate, a keel down it, ribs of gold, winter alight under the heart
    g.part(g.poly([(cx - 17, 28 + t), (cx + 17, 28 + t), (cx + 15.6, 40 + t), (cx + 10.6, 50), (cx - 10.6, 50), (cx - 15.6, 40 + t)]), plate, "bevel", bevel=5.6, bias=.1)
    g.crease([(cx - .5, 32 + t), (cx - .5, 48)], 1, smooth=False)
    for k, y in enumerate((41, 44.6, 48)):
        w = 13 - k * 1.8
        g.stroke([(cx - w - .5, y - 2 + t * .6), (cx - .5, y + 1 + t * .6), (cx + w - .5, y - 2 + t * .6)], line if k != 1 else "#0a1228", 255 if k != 1 else 180, smooth=False)
    g.part(g.poly([(cx - 11.4, 46.6), (cx + 11.4, 46.6), (cx + 11, 50.6), (cx - 11, 50.6)]), trim, "bevel", bevel=1.4)
    g.halo(cx - .5, 36 + t, 9, "#7ce4fa", 110 + 60 * ice)
    g.part(g.poly([(cx, 29.6 + t), (cx + 5.6, 35.6 + t), (cx, 43 + t), (cx - 5.6, 35.6 + t)]), trim, "bevel", bevel=1.5)
    g.part(g.poly([(cx, 31.8 + t), (cx + 3.6, 35.6 + t), (cx, 40.6 + t), (cx - 3.6, 35.6 + t)]), FROST, "bevel", bevel=1.4, bias=(.4, 1, .7)[f], shadow=False)
    if ice:   # rime splitting the plate
        for d in (-1, 1):
            for x, y, a, ln in ((12, 44, 118, 9), (15, 37, 96, 9), (11, 54, 140, 10)):
                spire(g, cx + d * x, y + t * .5, d * a, ln, 4.4, ICE, .1)

    # ---- the collar of white fur
    for k in range(9):
        a = -80 + k * 20
        x, y = cx + math.sin(math.radians(a)) * 14.4, 28.4 + t - math.cos(math.radians(a)) * 2.4 + abs(a) * .012
        g.part(g.poly([(x - 3.4, y - 3), (x + 3.4, y - 3), (x + a * .02 + 1.6, y + 3.4), (x + a * .03, y + 5.4), (x + a * .02 - 1.8, y + 3)]), FUR if not ice else FROST, "bevel", bevel=1.6, bias=-.1)

    # ---- the helm
    hy = 20 + t
    for d in (-1, 1):
        horn(g, cx + d * 6.6, hy - 4, d, FROST if ice else HORN)
        g.part(g.poly([(cx + d * 5.4, hy - 8), (cx + d * 9.4, hy - 8.4), (cx + d * 9.8, hy), (cx + d * 5.4, hy + .6)]), trim, "bevel", bevel=1.4)
    g.part(g.poly([(cx - 8.4, hy - 6), (cx - 4, hy - 11), (cx, hy - 12.4), (cx + 4, hy - 11), (cx + 8.4, hy - 6), (cx + 8.4, hy + 4), (cx + 5, hy + 10), (cx, hy + 13), (cx - 5, hy + 10), (cx - 8.4, hy + 4)]), plate, "round", bias=.4, gain=1.2)
    g.part(g.poly([(cx - 1.8, hy - 14.6), (cx + 1.8, hy - 14.6), (cx + 1.8, hy - 3), (cx, hy - .4), (cx - 1.8, hy - 3)]), trim, "bevel", bevel=1.2, bias=.1)
    g.part(g.poly([(cx - 7.4, hy - 1.8), (cx - 1.2, hy + .6), (cx + 1.2, hy + .6), (cx + 7.4, hy - 1.8), (cx + 6.8, hy + 3), (cx + 1.6, hy + 4), (cx + 1.4, hy + 9), (cx - 1.4, hy + 9), (cx - 1.6, hy + 4), (cx - 6.8, hy + 3)]), DARK, "flat", bias=-1.4, shadow=False)
    g.halo(cx - .5, hy + 1, 8, "#2f8cff", 60)
    for k, c in ((2, "#3cb0dc"), (3, "#c4faff"), (4, "#ffffff"), (5, "#7ce4fa")):
        pair(g, cx, k, hy + 1, c)
    pair(g, cx, 5, hy, "#3cb0dc"); pair(g, cx, 4, hy, "#7ce4fa"); pair(g, cx, 3, hy + 2, "#3cb0dc")
    for yy in (5, 7):
        pair(g, cx, 4, hy + yy, "#050a1a")
        pair(g, cx, 5, hy + yy, "#050a1a")
    # icicles off his chin: the beard the cold gave him
    for x, ln in ((-4.4, 5), (-2, 8), (.6, 10 + (f == 1)), (3, 7), (5, 4)):
        spire(g, cx + x, hy + 10 - abs(x) * .5, 180, ln, 2.6, FROST, -.1, split=False)

    # ---- pauldrons: three plates, a crown of ice standing on each
    def pauldron(d):
        x, y = cx + d * 20.6, 31 + t
        for a, ln in ((d * 14, 12), (d * 40, 11), (d * 66, 9)) if not ice else ((d * 4, 15), (d * 26, 17), (d * 50, 14), (d * 74, 11)):
            spire(g, x + d * 1.5, y, a, ln + 2, 5.4, ICE, 0)
        # the lames down the arm, then the great cap over them
        for q in (2, 1):
            g.part(g.poly([(x - d * 5.4, y + q * 4), (x + d * (8.6 - q), y + q * 4), (x + d * (7.6 - q), y + 5.4 + q * 4), (x + d * 1, y + 7 + q * 4), (x - d * 4.6, y + 5 + q * 4)]), plate, "bevel", bevel=2, bias=-.2)
            g.stroke([(x + d * (7 - q) - .5, y + 4.6 + q * 4), (x + d - .5, y + 6 + q * 4), (x - d * 4 - .5, y + 4.4 + q * 4)], line, smooth=False)
        g.part(g.poly([(x - d * 8.4, y - 3), (x - d * 4, y - 7), (x + d * 3, y - 7.6), (x + d * 8.6, y - 3), (x + d * 10, y + 3), (x + d * 7.4, y + 6.6), (x, y + 5.6), (x - d * 7.4, y + 4)]), plate, "round", bias=.4, gain=1.2)
        g.stroke([(x + d * 9.4 - .5, y + 2.6), (x + d * 7 - .5, y + 5.8), (x - .5, y + 4.8), (x - d * 7 - .5, y + 3.2)], line, smooth=False)
        g.part(g.poly([(x + d * 1, y - 5), (x + d * 3.4, y - 1.6), (x + d * 1, y + 2), (x - d * 1.4, y - 1.6)]), FROST, "bevel", bevel=1, bias=.3, shadow=False)

    if strike:
        g.part(g.limb([(cx + 20, 38), (cx + 28, 45)], [9.4, 8]), NAVY, "round", bias=.5)
    else:
        g.part(g.limb([(cx + 21, 38 + t), (cx + 25.4, 48 + t)], [9.4, 8]), NAVY, "round", bias=.5)
    g.part(g.limb([(cx - 21, 38 + t), (cx - 25, 48 + t)], [9.4, 8]), NAVY, "round", bias=.3)
    for d in (-1, 1):
        pauldron(d)

    if strike:
        # the blade driven down in the next cell; the floor comes up in teeth of ice, away from it
        hx, hy2 = cx + 35, 38
        for k, (x, a, ln, w) in enumerate(((98, 6, 26, 9), (110, 12, 34, 10), (123, 20, 40, 11), (136, 30, 32, 10), (147, 42, 20, 7))):
            spire(g, x, 76, a, ln, w, ICE_DEEP, -.2)
        g.halo(92, 72, 18, "#7ce4fa", 120)
        frostblade(g, hx, hy2, 163, 44, 1.12, ice)
        for k, (x, a, ln, w) in enumerate(((91, -14, 13, 6), (103, 16, 19, 7), (115, 24, 24, 8), (128, 34, 25, 8), (140, 46, 18, 7), (150, 60, 10, 5), (84, -34, 9, 5))):
            spire(g, x, 78, a, ln, w, ICE, .2)
        g.part(g.limb([(cx + 25, 43), (hx, hy2)], [9, 7]), plate, "round", bias=.1)
        g.part(g.poly([(cx + 24, 38), (cx + 30, 36.4), (cx + 31.6, 44), (cx + 25.4, 46)]), trim, "bevel", bevel=1.4)
        g.part(g.ell(hx, hy2 - 1, 4.4), plate, "round", bias=.3)
        for x, y in ((118, 30), (140, 36), (106, 40)):
            glint(g, x, y, 3)
    else:
        hx, hy2 = (cx + 28, 53 + t) if not ready else (cx + 29, 42)
        if ready:   # the blade up, the cold gathering to it
            g.halo(hx, 16, 15, "#7ce4fa", 130)
        frostblade(g, hx, hy2, 7 if not ready else -4, 46 if not ready else 41, 1.0, ice)
        if ready:
            for x, y in ((-9, 12), (7, 20), (-7, 27)):
                glint(g, hx + x, y, 2)
        g.part(g.limb([(cx + 25, 46.6 + t), (hx, hy2)], [8.4, 7]), plate, "round", bias=.1)
        g.part(g.poly([(cx + 20.6, 44 + t), (cx + 29.6, 43 + t), (cx + 30, 47.6 + t), (cx + 21.6, 49 + t)]), trim, "bevel", bevel=1.3)
        g.part(g.ell(hx, hy2, 4.4), plate, "round", bias=.3)
        for yy in (-2, 0, 2):
            g.crease([(hx - 3, hy2 + yy), (hx + 1.6, hy2 + yy)], -1, smooth=False)

    # ---- the shield: a slab of the glacier, bound in gold, a star frozen in it
    sx, sy = (cx - 25.6, 55 + t) if not ready else (cx - 22, 52)
    out = [(sx - 10, sy - 21), (sx - 2, sy - 25), (sx + 9.6, sy - 21), (sx + 12.4, sy - 4), (sx + 8.4, sy + 14), (sx, sy + 22), (sx - 8.4, sy + 13), (sx - 12.4, sy - 4)]
    if ice:
        for a, ln in ((-30, 30), (-8, 33), (16, 30), (-128, 20), (150, 22), (180, 27)):
            spire(g, sx, sy, a, ln, 9, ICE_DEEP, .1)
    g.part(g.poly(out), trim, "bevel", bevel=1.8, bias=-.1)
    inn = [(sx + (x - sx) * .82, sy - 1 + (y - sy + 1) * .86) for x, y in out]
    g.part(g.poly(inn), ICE, "bevel", bevel=2.6, bias=.1, shadow=False)
    # its facets
    g.part(g.poly([inn[0], inn[1], (sx - 1, sy - 4), (sx - 6, sy - 2)]), ICE, "flat", bias=1.4, line=False, shadow=False)
    g.part(g.poly([(sx + 1, sy + 2), inn[3], inn[4], inn[5]]), ICE, "flat", bias=-1.2, line=False, shadow=False)
    g.part(g.poly([(sx - 1, sy - 4), inn[1], inn[2], (sx + 5, sy - 6)]), ICE, "flat", bias=.2, line=False, shadow=False)
    g.stroke([inn[7], (sx - 3, sy + 3), inn[5]], "#c8f0ff", 200, smooth=False)
    g.stroke([(sx + 5, sy - 17), (sx + 2, sy - 9), (sx + 6, sy - 3)], "#ffffff", 180, smooth=False)
    g.halo(sx - .5, sy - 2, 8, "#ffffff", 90)
    r = (7, 8, 7)[f]
    for k in range(6):
        a = math.radians(k * 60 + 30)
        ex, ey = sx + math.cos(a) * r, sy - 2 + math.sin(a) * r
        g.stroke([(sx - .5, sy - 2.5), (ex - .5, ey - .5)], "#ffffff", smooth=False)
        for s2 in (-1, 1):
            b = a + s2 * .8
            mx, my = sx + math.cos(a) * r * .6, sy - 2 + math.sin(a) * r * .6
            g.px(mx + math.cos(b) * 2 - .5, my + math.sin(b) * 2 - .5, "#e8ffff")
    g.part(g.ell(sx, sy - 2, 2), trim, "round", bias=.6, shadow=False)
    for x, y in (out[0], out[2], out[5]):
        g.part(g.ell(sx + (x - sx) * .93, sy + (y - sy) * .95, 1.9), trim, "round", bias=.4, shadow=False)
    g.part(g.ell(sx + 11, sy - 6, 3.4), plate, "round", bias=.2)
    return g.image()


# =================================================================================================
# Ysolde, the Aurora Oracle: she reads the northern lights and wears them. A tall, still figure in
# white over violet, floating; a veil over her face with only the eyes coming through, an arc of ice
# spines for a crown, two curtains of aurora standing up behind her like a mantle, a staff with a star
# in it. In her Polar Night the sun behind her goes out: the robes are black, the lights burn violet and
# a third eye opens.

SNOWROBE = ramp("#3a3a72", "#8088c4", "#b8c2ec", "#e4ecff", "#ffffff", "#ffffff")
VIOLET = ramp("#1a0a40", "#3c1c80", "#6838c0", "#9c6cf0", "#d0b0ff", "#ffffff")
NIGHT = ramp("#04020e", "#100a2c", "#20164c", "#382878", "#5c48ac", "#9c8ae0")
VEIL = ramp("#2a3468", "#5c74b4", "#94b0e4", "#c8dcff", "#f0f8ff", "#ffffff")
AURORA = ("#0a6a5c", "#12a87c", "#2ee89a", "#8effc4", "#eafff4")
DUSK = ("#3a1480", "#6a2cd0", "#a05cff", "#d49cff", "#fbeaff")


def curtain(g, x0, y0, d, f, cols, tail, width=25, height=44, seed=0):
    """A curtain of aurora on one side: folds of light standing on a wavering hem, brightest low down,
    fading to the other colour at the top. Drawn solid: the client outlines whatever is see-through."""
    for k in range(width):
        u = k / width
        fold = math.sin(k * .62 + f * 2.09 + seed)
        x = x0 + d * k
        hem = y0 + math.sin(k * .34 + f * 1.05 + seed) * 2.4 - u * u * 11
        top = hem - height * (.62 + .38 * math.sin(math.pi * (.25 + u * .75))) - fold * 4 + (k * 7 % 5)
        top = max(1, top)
        n = hem - top
        for j in range(int(n) + 1):
            v = j / max(1, n)
            lit = 3.4 - 3.1 * v + fold * .9
            pal = cols if v < .56 + fold * .1 else tail
            i = max(0, min(4, int(round(lit))))
            g.px(x, hem - j, pal[i])


def star(g, x, y, r, mat, turn=0.0, bias=.4, n=4, inner=.36):
    pts = [along(x, y, turn + k * 180 / n)(r if k % 2 == 0 else r * inner, 0) for k in range(n * 2)]
    g.part(g.poly(pts), mat, "bevel", bevel=max(1, r * .3), bias=bias)


def ysolde(frame=0, strike=False, polar=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 39 + (2 if strike else 0)
    t = (0, -1, -2)[f]
    robe = NIGHT if polar else SNOWROBE
    under = VIOLET
    lights, tail = (DUSK, AURORA) if polar else (AURORA, DUSK)
    trim = ramp(*DUSK, "#ffffff") if polar else GOLD
    tline = "#d49cff" if polar else "#f0bc44"
    lit = "#d49cff" if polar else "#8effc4"
    g.shadow_on_floor(cx, 77.6, 16, 2, 90)

    # ---- the lights behind her
    for d in (-1, 1):
        curtain(g, cx + d * 9 - (d < 0), 66 + t, d, f, lights, tail, 28, 58, seed=1.7 * (d > 0))
    if polar:   # the sun put out: a black disc, its corona
        g.part(g.ell(cx, 22 + t, 20), ramp(*DUSK, "#ffffff"), "flat", bias=1.6)
        for k in range(16):
            P = along(cx, 22 + t, k * 22.5 + f * 7)
            g.part(g.poly([P(18.6, -2.4), P(18.6, 2.4), P(23 + (k % 2) * 3.6, 0)]), ramp(*DUSK, "#ffffff"), "flat", bias=.4 + (k % 2), line=False)
        g.part(g.ell(cx, 22 + t, 17.4), DARK, "flat", bias=-1.6, line=False, shadow=False)

    # ---- the train of the robe: a long bell that never touches the floor
    s = (0, 1.4, -1)[f]
    hem = [(cx + 21 + s, 70), (cx + 15 + s, 73.4), (cx + 9 + s, 70.6), (cx + 3, 76), (cx - 4, 71.6), (cx - 10 + s, 75), (cx - 15 + s, 70), (cx - 21 + s, 72)]
    g.part(g.poly([(cx - 7, 42 + t), (cx + 7, 42 + t), (cx + 12, 55)] + hem + [(cx - 12.6, 55)]), under, "bevel", bevel=5, bias=-.1)
    for x in (-9, -3, 4, 10):
        g.crease([(cx + x * .5, 48), (cx + x * 1.3 + s, 71)], -1)
        g.crease([(cx + x * .5 + 1.4, 50), (cx + x * 1.3 + 1.6 + s, 70)], 1)
    # stars sewn along the hem
    for k, (x, y) in enumerate(((-15, 67), (-8, 70), (-1, 67.4), (6, 70), (13, 66.6))):
        glint(g, cx + x + s, y, 1 + (k + f) % 2, "#ffffff", lit)
    # the over-robe, open down the front
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 2, 41 + t), (cx + d * 8.4, 41 + t), (cx + d * 13.4, 54), (cx + d * 18 + s, 65), (cx + d * 13 + s, 68.4), (cx + d * 9.4, 62), (cx + d * 5, 52)]), robe, "bevel", bevel=3, bias=.1)
        g.stroke([(cx + d * 2.6 - .5, 43 + t), (cx + d * 5.6 - .5, 52), (cx + d * 10 - .5, 61.6), (cx + d * 13 + s - .5, 67)], tline, smooth=True)
        g.crease([(cx + d * 8, 45), (cx + d * 14 + s, 62)], -1)

    # ---- the body: slender, a violet sash, a clasp like an eye
    g.part(g.poly([(cx - 8.4, 27 + t), (cx + 8.4, 27 + t), (cx + 7.4, 35 + t), (cx + 5, 40 + t), (cx + 6.6, 45 + t), (cx - 6.6, 45 + t), (cx - 5, 40 + t), (cx - 7.4, 35 + t)]), robe, "bevel", bevel=3, bias=.2)
    g.part(g.poly([(cx - 6, 39.6 + t), (cx + 6, 39.6 + t), (cx + 7, 44.4 + t), (cx, 46.6 + t), (cx - 7, 44.4 + t)]), under, "bevel", bevel=1.6, bias=.2)
    g.part(g.poly([(cx - 2.2, 45 + t), (cx + 2.2, 45 + t), (cx + 3, 62), (cx, 66), (cx - 3, 62)]), under, "bevel", bevel=1.4, bias=.5)
    for y in (50, 54, 58):
        g.px(cx - .5, y, tline)
    g.part(g.poly([(cx, 38.6 + t), (cx + 4, 42 + t), (cx, 45.6 + t), (cx - 4, 42 + t)]), trim, "bevel", bevel=1.2)
    g.dots([(cx - 1, 42 + t), (cx, 42 + t), (cx - 1, 41 + t), (cx, 41 + t)], lit)
    for d in (-1, 1):
        g.stroke([(cx + d * 7 - .5, 28 + t), (cx + d * 3 - .5, 34 + t), (cx - .5, 38 + t)], tline, smooth=False)

    # ---- sleeves
    def sleeve(pts, hand, d, open_=8.0):
        (x0, y0), (x1, y1), (x2, y2) = pts
        g.part(g.poly([(x2 - open_ * .55, y2), (x2 + open_ * .55, y2 - 1), (x2 + d * 3, y2 + open_ * 1.5 + s), (x2 - d * 1, y2 + open_ * .9)]), under, "bevel", bevel=2, bias=-.2)
        g.part(g.limb(pts, [6, 6.6, open_]), robe, "round", bias=.2)
        g.stroke([(x2 - open_ * .45, y2 + open_ * .32), (x2 + open_ * .4, y2 + open_ * .3)], tline, smooth=False)
        g.part(g.ell(hand[0], hand[1], 2.3), VEIL, "round", bias=.6)

    # ---- the veil, the eyes in it, the crown of ice
    hx, hy = cx, 18 + t
    for d in (-1, 1):
        for k, (a, ln) in enumerate(((64, 13), (46, 16), (28, 19), (10, 21))):
            spire(g, hx + d * (6.4 - k * .9), hy - 4, d * a, ln - 3, 4, ICE if not polar else VIOLET, -.3 + k * .15, split=k > 1)
    g.part(g.poly([(hx - 7, hy - 6), (hx, hy - 10), (hx + 7, hy - 6), (hx + 9, hy + 3), (hx + 11 + s * .6, hy + 14), (hx + 13 + s, hy + 25), (hx + 8 + s, hy + 21), (hx + 6, hy + 12), (hx - 6, hy + 12), (hx - 8 + s, hy + 21), (hx - 13 + s, hy + 25), (hx - 11 + s * .6, hy + 14), (hx - 9, hy + 3)]), VEIL if not polar else NIGHT, "bevel", bevel=3, bias=.2 if not polar else .6)
    g.part(g.poly([(hx - 5.6, hy - 4), (hx, hy - 6.4), (hx + 5.6, hy - 4), (hx + 5.8, hy + 3), (hx + 3.4, hy + 9), (hx, hy + 12.6), (hx - 3.4, hy + 9), (hx - 5.8, hy + 3)]), VEIL if not polar else NIGHT, "round", bias=-.7 if not polar else -.2)
    for x in (-3, 3):
        g.crease([(hx + x, hy + 4), (hx + x * .5, hy + 10)], -1, smooth=False)
    g.halo(hx - .5, hy + 1, 7, lit, 90)
    for d in (-1, 1):
        ex = round(hx - .5 + d * 3)
        g.dots([(ex - 1, hy), (ex, hy), (ex + 1, hy), (ex + d * 2, hy - 1)], "#1a0a40")
        g.dots([(ex - 1, hy + 1), (ex, hy + 1), (ex + 1, hy + 1)], lit)
        g.dots([(ex, hy + 1), (ex, hy + 2)], "#ffffff")
    g.part(g.poly([(hx - 8, hy - 5.4), (hx, hy - 8.4), (hx + 8, hy - 5.4), (hx + 7.4, hy - 2.4), (hx, hy - 5), (hx - 7.4, hy - 2.4)]), trim, "bevel", bevel=1.3, bias=.1)
    if polar:
        g.halo(hx - .5, hy - 5, 5, "#fbeaff", 150)
        g.part(g.poly([(hx - 4.4, hy - 5.6), (hx, hy - 9), (hx + 4.4, hy - 5.6), (hx, hy - 2.4)]), VIOLET, "bevel", bevel=1, bias=1.2)
        g.dots([(hx - 1, hy - 6), (hx, hy - 6), (hx - 1, hy - 7), (hx, hy - 7), (hx - 1, hy - 5), (hx, hy - 5)], "#ffffff")
    else:
        g.part(g.ell(hx, hy - 6, 2.2), ramp(*AURORA, "#ffffff"), "round", bias=.8)

    # ---- the staff
    def staff(x, y, deg, up, down, k=1.0):
        P = along(x, y, deg)
        g.part(g.limb([P(-down, 0), P(up - 6, 0)], 2.4, smooth=False), ICE_DEEP if not polar else VIOLET, "round", bias=.6)
        for u in range(-int(down) + 3, int(up) - 8, 6):
            g.px(*P(u, -.6), "#ffffff")
        for s2 in (-1, 1):   # two horns of ice holding the star
            g.part(g.limb([P(up - 7, 0), P(up - 3, s2 * 6 * k), P(up + 4 * k, s2 * 6.6 * k), P(up + 9 * k, s2 * 3 * k)], [3, 3, 2.4, .8]), trim, "round", bias=.2)
        tx, ty = P(up + 2.4 * k, 0)
        g.halo(tx - .5, ty - .5, 9 * k, lights[3], 130)
        star(g, tx, ty, 5.6 * k + (f == 1), ramp(*lights, "#ffffff"), f * 15, .8)
        g.dots([(tx - 1, ty - 1), (tx, ty - 1), (tx - 1, ty), (tx, ty)], "#ffffff")

    if strike:
        hx2, hy2 = cx + 25, 37
        # the lights let go: a river of them pouring out along the staff
        for j, (amp, off, wd, pal) in enumerate(((7, 0, 9, tail), (6, 2.1, 9, lights), (4, 4, 5, lights))):
            for i in range(74, 158):
                u = (i - 74) / 84
                yc = 34 + math.sin(i * .11 + off) * amp * (.4 + u) + (j - 1) * 6
                w = wd * (1 - u * .86) * min(1, (i - 70) / 12)
                for v in range(-int(w), int(w) + 1):
                    q = abs(v) / max(1, w)
                    g.px(i, yc + v, pal[max(0, min(4, int(round(3.6 - 3 * q - u * .8 + .8 * math.sin(i * .5 + v * .4 + off)))))])
        for x, y, r in ((100, 22, 4), (118, 47, 5), (134, 26, 4), (148, 42, 3.4)):
            star(g, x, y, r, ramp(*lights, "#ffffff"), 0, .9)
        sleeve([(cx - 8, 30 + t), (cx - 15, 37 + t), (cx - 21, 33 + t)], (cx - 25, 29 + t), -1)
        staff(hx2, hy2, 84, 27, 24, 1.15)
        sleeve([(cx + 8, 30 + t), (cx + 15, 35), (cx + 21, 36.4)], (hx2, hy2), 1)
    else:
        up = 9 * POSE["ready"]      # both hands lifted, the light in one of them grown
        sleeve([(cx - 8, 30 + t), (cx - 14, 37 + t - up * .4), (cx - 19, 43 + t - up)], (cx - 21, 40 + t - up), -1)
        # what she reads: a small light over the open hand
        g.halo(cx - 22, 33 + t - up, 6 + up, lights[3], 120)
        star(g, cx - 21.4, 33 + t + (f == 1) - up * 1.2, 5 + up * .4, ramp(*lights, "#ffffff"), f * 22 + up * 5, .7, inner=.45)
        staff(cx + 22.4, 45 + t - up * .4, 4 - up * .9, 31, 29, 1 + up * .015)
        if up:
            g.halo(cx + 22, 10, 14, lights[3], 110)
        sleeve([(cx + 8, 30 + t), (cx + 14, 38 + t - up * .2), (cx + 18.6, 44 + t - up * .4)], (cx + 22, 44 + t - up * .4), 1)
    for d in (-1, 1):   # the mantle over the shoulders
        g.part(g.poly([(cx + d * 2.6, 29 + t), (cx + d * 9, 26.4 + t), (cx + d * 13.4, 30 + t), (cx + d * 12, 35 + t), (cx + d * 6, 33.4 + t)]), robe, "bevel", bevel=1.8, bias=.4)
        g.stroke([(cx + d * 12.6 - .5, 31 + t), (cx + d * 11.4 - .5, 34 + t), (cx + d * 6 - .5, 32.6 + t)], tline, smooth=False)
    return g.image()


# =================================================================================================
# Hrimgar, the Frost Reaver: a giant under the skin of a white wolf, its head his hood, its paws
# knotted on his chest. Bare arms blue with cold and cut with runes, a beard of icicles, an axe of
# black ice in each fist. Shattered, the cold has split him and something red is beating in the cracks.

SKIN = ramp("#0e1e3c", "#2c5078", "#4e84aa", "#7cb6d2", "#b4e0ee", "#ecfcff")
PELT = ramp("#3a4662", "#7c8eac", "#b4c4da", "#e2ecf6", "#ffffff", "#ffffff")
PELT_IN = ramp("#141a2e", "#2c3854", "#4a5a7c", "#7080a2", "#9caaca", "#d0daec")
LEATHER = ramp("#0a0a16", "#1c2034", "#343c58", "#525e80", "#7e8cb0", "#b8c4e0")
RED = ramp("#4a0420", "#a01038", "#ee2c50", "#ff7a80", "#ffd0c8", "#ffffff")


def axe(g, x, y, deg, ln, flip=1, k=1.0, hot=False):
    """One of his axes, gripped at (x, y): a bearded blade of ice on a bound haft, `flip` the side it
    bites on."""
    P = along(x, y, deg)
    g.part(g.limb([P(-11 * k, 0), P(ln + 4 * k, 0)], 3 * k, smooth=False), LEATHER, "round", bias=.4)
    for u in range(-9, int(ln) - 9, 4):
        g.crease([P(u, -1.6), P(u + 1.4, 1.6)], 1, smooth=False)
    g.part(g.poly([P(-11 * k, -1.6 * k), P(-15 * k, 0), P(-11 * k, 1.6 * k)]), FROST, "bevel", bevel=1)
    q = flip
    blade = [P(ln + 4 * k, q * 1), P(ln + 7 * k, q * 7 * k), P(ln + 11 * k, q * 15 * k), P(ln + 3 * k, q * 17.6 * k), P(ln - 5 * k, q * 16.4 * k), P(ln - 12 * k, q * 11 * k), P(ln - 6 * k, q * 7 * k), P(ln - 4 * k, q * 1)]
    g.part(g.poly(blade), ICE, "bevel", bevel=4.4 * k, bias=.1)
    g.stroke([P(ln + 10 * k, q * 14 * k), P(ln + 3 * k, q * 16.6 * k), P(ln - 5 * k, q * 15.4 * k), P(ln - 11 * k, q * 10.6 * k)], "#ffffff", smooth=False)
    g.part(g.poly([P(ln + 3 * k, -q * 1), P(ln + 4.6 * k, -q * 7 * k), P(ln - .5, -q * 10 * k), P(ln - 2.4 * k, -q * 5 * k), P(ln - 3 * k, -q * 1)]), ICE_DEEP, "bevel", bevel=1.8 * k, bias=.3)
    g.part(g.poly([P(ln + 5.4 * k, -3 * k), P(ln + 5.4 * k, 3 * k), P(ln - 5 * k, 3 * k), P(ln - 5 * k, -3 * k)]), LEATHER, "bevel", bevel=1.4 * k, bias=.7)
    g.part(g.ell(*P(ln, 0), 1.7 * k), RED if hot else FROST, "round", bias=.8, shadow=False)
    if hot:
        g.stroke([P(ln + 1, q * 5 * k), P(ln + 4 * k, q * 9 * k), P(ln, q * 12 * k), P(ln + 2 * k, q * 16 * k)], "#ee2c50", smooth=False)
        g.stroke([P(ln, q * 12 * k), P(ln - 6 * k, q * 11 * k)], "#ff7a80", smooth=False)


def tufts(g, pts, ln, w, mat=PELT, bias=0.0, lean=0.0):
    """A ragged edge of fur: a lock at each point, hanging down."""
    for k, (x, y) in enumerate(pts):
        n = ln * (1 + .3 * ((k * 5) % 3 - 1))
        g.part(g.poly([(x - w / 2, y - 2), (x + w / 2, y - 2), (x + w * .34 + lean * .5, y + n * .5), (x + lean, y + n), (x - w * .4 + lean * .4, y + n * .45)]), mat, "bevel", bevel=1.6, bias=bias)


def hrimgar(frame=0, strike=False, shattered=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 40 + (3 if strike else 0)
    t = (0, 1, 1)[f] if not strike else 2
    hot = shattered
    eye = "#ff7a80" if hot else "#3ef0ff"
    g.shadow_on_floor(cx, 77.2, 27, 2.8, 100)

    # ---- the pelt down his back
    s = (0, 1.2, -1)[f]
    g.part(g.poly([(cx - 18, 26 + t), (cx + 18, 26 + t), (cx + 23, 44), (cx + 21 + s, 62), (cx - 21 + s, 62), (cx - 23, 44)]), PELT_IN, "bevel", bevel=5)
    tufts(g, [(cx + x + s, 61 + (abs(x) % 3)) for x in range(-20, 21, 6)], 8, 7, PELT_IN, .3, s)
    # its tail
    g.part(g.limb([(cx + 15, 56), (cx + 23 + s, 64), (cx + 27 + s * 2, 71)], [7, 8, 2]), PELT, "round", bias=-.3)

    # ---- legs, wrapped in hide, planted wide
    for d in (-1, 1):
        kx, fx, u = cx + d * 9.6, cx + d * 12.4, foot(f, d, strike)
        g.part(g.limb([(cx + d * 6, 53), (kx, 62 - u)], [12, 10]), LEATHER, "round", bias=.1)
        g.part(g.poly([(kx - 5.4, 61 - u), (kx + 5.4, 61 - u), (fx + 5.6, 73 - u), (fx - 5.6, 73 - u)]), PELT_IN, "round", bias=.2)
        for y in (64 - u, 67.6 - u, 71 - u):
            g.stroke([(kx + (y + u - 61) * .23 * d - 5, y), (kx + (y + u - 61) * .23 * d + 4.6, y + 1.4)], "#343c58", smooth=False)
        g.part(g.poly([(fx - d * 6, 77.2 - u), (fx - d * 6, 72 - u), (fx + d * 3, 71.6 - u), (fx + d * 8.4, 74.6 - u), (fx + d * 9.4, 77.2 - u)]), LEATHER, "bevel", bevel=2.2, bias=.4)
        tufts(g, [(kx + x, 60 - u) for x in (-4.4, 0, 4.4)], 5, 5.6, PELT)
        for q in range(3):
            g.part(g.poly([(fx + d * (3 + q * 2.4), 74.4 - u), (fx + d * (5 + q * 2.4), 74.8 - u), (fx + d * (5.4 + q * 2.4), 77.6 - u)]), FROST, "flat", line=False, shadow=False)

    # ---- the belt and what hangs from it
    g.part(g.poly([(cx - 12, 47), (cx + 12, 47), (cx + 14, 57), (cx + 7, 61), (cx, 65.6), (cx - 7, 61), (cx - 14, 57)]), LEATHER, "bevel", bevel=2.4, bias=.2)
    tufts(g, [(cx + x, 53) for x in (-11, -6.6, 6.6, 11)], 8, 5.6, PELT, -.1)

    # ---- the chest: bare, broad, scarred
    g.part(g.poly([(cx - 19, 28 + t), (cx + 19, 28 + t), (cx + 17, 40 + t), (cx + 11.6, 51), (cx - 11.6, 51), (cx - 17, 40 + t)]), SKIN, "bevel", bevel=6, bias=.1)
    g.crease([(cx - .5, 32 + t), (cx - .5, 48)], -1, smooth=False)
    for d in (-1, 1):
        g.crease([(cx + d * 1.5, 40 + t), (cx + d * 8, 40.6 + t), (cx + d * 13, 37 + t)], -1)
        g.crease([(cx + d * 2, 44.6 + t * .5), (cx + d * 8, 44.6 + t * .5)], -1, smooth=False)
        g.crease([(cx + d * 2, 48), (cx + d * 7, 47.6)], -1, smooth=False)
        # runes cut in him
        c = "#ee2c50" if hot else "#c4faff"
        g.stroke([(cx + d * 12 - .5, 31 + t), (cx + d * 9 - .5, 35 + t), (cx + d * 12 - .5, 37 + t)], c, smooth=False)
        g.stroke([(cx + d * 7 - .5, 33 + t), (cx + d * 5 - .5, 36 + t)], c, smooth=False)
    g.part(g.poly([(cx - 13, 48.4), (cx + 13, 48.4), (cx + 13, 53), (cx - 13, 53)]), LEATHER, "bevel", bevel=1.4, bias=.5)
    g.part(g.poly([(cx, 45.6), (cx + 5.6, 49.6), (cx + 3.6, 55.6), (cx - 3.6, 55.6), (cx - 5.6, 49.6)]), HORN, "bevel", bevel=1.6, bias=.2)   # a skull for a buckle
    pair(g, cx, 1, 50, "#050a18"); pair(g, cx, 2, 50, "#050a18"); pair(g, cx, 1, 51, eye); pair(g, cx, 0, 54, "#050a18")

    # ---- arms
    def arm(sh, el, ha, d):
        g.part(g.limb([sh, el], [11, 9]), SKIN, "round", bias=.1, gain=1.1)
        g.part(g.limb([el, ha], [9.4, 6.4]), SKIN, "round", bias=.3, gain=1.1)
        mx, my = (el[0] + ha[0]) / 2, (el[1] + ha[1]) / 2
        a = math.degrees(math.atan2(ha[0] - el[0], -(ha[1] - el[1])))
        P = along(mx, my, a)
        g.part(g.poly([P(-3.6, -5), P(3.4, -4.4), P(3.4, 4.4), P(-3.6, 5)]), LEATHER, "bevel", bevel=1.5, bias=.4)
        g.stroke([P(0, -3.6), P(0, 3)], "#ee2c50" if hot else "#c4faff", smooth=False)
        g.part(g.ell(*ha, 4.6), SKIN, "round", bias=.4)

    if strike:
        # both axes brought round and down across the next cell, the cold following them
        for k, (r, w, m, b) in enumerate(((52, 15, ICE_DEEP, -.6), (52, 10, ICE, .1), (54, 4.6, FROST, .7))):
            g.part(g.ring(cx + 44, 42, r - k * 1.5, w, ry=(r - k * 1.5) * .68, a0=-74 + k * 6, a1=62 - k * 9), m, "round", bias=b, line=False, shadow=False)
        if hot:
            g.part(g.ring(cx + 44, 42, 43, 2.4, ry=43 * .68, a0=-60, a1=46), RED, "round", bias=.5, line=False, shadow=False)
        axe(g, cx + 38, 26, 78, 26, 1, 1.05, hot)
        arm((cx - 18, 34 + t), (cx - 2, 44), (cx + 15, 47), -1)
        axe(g, cx + 39, 52, 112, 28, 1, 1.05, hot)
        arm((cx + 14, 44), (cx + 27, 50), (cx + 39, 52), 1)
        arm((cx + 19, 32 + t), (cx + 29, 27), (cx + 38, 26), 1)
        for x, y, a, ln in ((128, 70, 40, 9), (140, 66, 60, 8), (118, 74, 20, 8), (148, 56, 80, 7), (134, 16, -40, 7)):
            spire(g, x, y, a, ln, 4.4, ICE, .3)
    else:
        for d in (-1, 1):
            hx, hy2 = cx + d * 25, 53 + t
            if POSE["ready"]:       # both axes hauled up beside his head
                hx, hy2 = cx + d * 24, 41
                axe(g, hx, hy2, -d * 2, 29, d, .84, hot)
                arm((cx + d * 20, 34), (cx + d * 28.6, 46), (hx, hy2), d)
                continue
            axe(g, hx, hy2, d * 3, 35, d, .8, hot)
            arm((cx + d * 20, 34 + t), (cx + d * 26.4, 44 + t), (hx, hy2), d)

    # ---- the pelt over his shoulders, its forepaws crossed on his chest
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 5, 25 + t), (cx + d * 15, 22 + t), (cx + d * 24, 26 + t), (cx + d * 27.6, 34 + t), (cx + d * 21, 38 + t), (cx + d * 12, 34 + t), (cx + d * 6, 33 + t)]), PELT, "bevel", bevel=4, bias=.1)
        tufts(g, [(cx + d * x, y + t) for x, y in ((26, 33), (21.6, 36), (17, 35.4), (12.4, 33))], 7, 6, PELT, .1, d)
        g.crease([(cx + d * 10, 27 + t), (cx + d * 18, 26 + t), (cx + d * 23, 31 + t)], -1)
        if hot:   # torn loose: his chest is open
            continue
        g.part(g.limb([(cx + d * 9, 31 + t), (cx + d * 5, 36 + t), (cx - d * 2.4, 40 + t)], [6.4, 5.4, 5.4]), PELT, "round", bias=.1)
        for k in range(3):
            g.px(cx - d * (4 - k * 1.8) - .5, 42.6 + t - k * .3, "#141a2e")

    if hot:   # what is beating in him, and the cracks it has made
        for pts in (((-6, 41), (-11, 43), (-13, 39), (-17, 41)), ((5, 39), (10, 36), (13, 39), (17, 37)), ((-4, 37), (-8, 34)), ((3, 44), (8, 46), (11, 44)), ((-3, 44), (-7, 47)), ((4, 37), (7, 33))):
            for o, c in ((1, "#4a0420"), (0, "#ff5868")):
                g.stroke([(cx + x, y + t + o) for x, y in pts], c, smooth=False)
        g.part(g.poly([(cx - 1, 34 + t), (cx + 4, 36.6 + t), (cx + 7.6, 35.6 + t), (cx + 5.6, 42 + t), (cx + 1, 48 + t), (cx - 3, 43.4 + t), (cx - 8, 42 + t), (cx - 4.6, 37 + t)]), RED, "bevel", bevel=2.2, bias=(.4, 1.3, .8)[f])
        g.dots([(cx - 1, 40 + t), (cx, 40 + t), (cx, 41 + t), (cx + 1, 39 + t)], "#ffffff")

    # ---- his face under the wolf's
    hy = 23 + t
    g.part(g.poly([(cx - 7, hy - 3), (cx + 7, hy - 3), (cx + 7, hy + 5), (cx + 4, hy + 10), (cx - 4, hy + 10), (cx - 7, hy + 5)]), SKIN, "round", bias=-.5)
    g.part(g.poly([(cx - 7, hy - 3.4), (cx + 7, hy - 3.4), (cx + 6.6, hy + 1.4), (cx, hy + .4), (cx - 6.6, hy + 1.4)]), DARK, "flat", bias=-.6, line=False, shadow=False)
    for k, c in ((2, eye), (3, "#ffffff"), (4, eye)):
        pair(g, cx, k, hy + 1, c)
    pair(g, cx, 4, hy, eye)
    g.part(g.poly([(cx, hy + 1), (cx + 1.8, hy + 5), (cx, hy + 6), (cx - 1.8, hy + 5)]), SKIN, "bevel", bevel=1, bias=.5, shadow=False)
    # the beard: icicles, and two braids bound in gold
    for x, ln in ((-6, 8), (6, 8), (-3.6, 12), (3.6, 12), (-1.2, 14 + (f == 1)), (1.4, 13)):
        # broken short once he's split open
        spire(g, cx + x, hy + 6.6, 180 - x * 1.4, ln * (.55 if hot else .86), 3.6, FROST, 0, split=False)
    for d in (-1, 1) if not hot else ():
        g.part(g.poly([(cx + d * 2.6, hy + 12), (cx + d * 5.4, hy + 12), (cx + d * 5.4, hy + 14.4), (cx + d * 2.6, hy + 14.4)]), GOLD, "bevel", bevel=.9, bias=.3, shadow=False)

    # ---- the wolf's head for a hood: ears, brow, muzzle and fangs over his eyes
    face, hy = hy, hy - 4
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 5, hy - 12), (cx + d * 11, hy - 18.4), (cx + d * 13.4, hy - 9), (cx + d * 9, hy - 5)]), PELT, "bevel", bevel=2)
        g.part(g.poly([(cx + d * 8, hy - 12), (cx + d * 10.6, hy - 15), (cx + d * 11.4, hy - 9.6)]), PELT_IN, "flat", line=False, shadow=False)
        g.part(g.poly([(cx + d * 6, hy - 9), (cx + d * 12, hy - 8), (cx + d * 13.4, face + 1), (cx + d * 11, face + 9), (cx + d * 7.6, face + 4)]), PELT, "bevel", bevel=2.4, bias=-.1)
        tufts(g, [(cx + d * 11.6, face + 4), (cx + d * 9, face + 6)], 7, 5, PELT, 0, d * 1.5)
    g.part(g.poly([(cx - 10.6, hy - 8), (cx - 6, hy - 13.6), (cx, hy - 15), (cx + 6, hy - 13.6), (cx + 10.6, hy - 8), (cx + 8.6, hy - 2.4), (cx, hy - 1), (cx - 8.6, hy - 2.4)]), PELT, "round", bias=.4, gain=1.1)
    g.part(g.poly([(cx - 4.4, hy - 9), (cx + 4.4, hy - 9), (cx + 5, hy - 3), (cx + 2.4, hy - .4), (cx - 2.4, hy - .4), (cx - 5, hy - 3)]), PELT, "bevel", bevel=2, bias=.4)
    g.part(g.poly([(cx - 2.4, hy - 3.6), (cx + 2.4, hy - 3.6), (cx + 1, hy - 1), (cx - 1, hy - 1)]), DARK, "flat", shadow=False)
    for d in (-1, 1):
        ex = round(cx - .5 + d * 6.6)
        g.dots([(ex - 1, hy - 8), (ex, hy - 8), (ex + 1, hy - 8), (ex + d, hy - 9), (ex, hy - 7)], "#141a2e")
        g.dots([(ex, hy - 8), (ex - d, hy - 8)], eye)
        for q, ln in ((3, 4), (5.4, 3)):
            g.part(g.poly([(cx + d * q - 1.2, hy - 2), (cx + d * q + 1.2, hy - 2), (cx + d * q, hy - 2 + ln)]), HORN, "flat", bias=1.4, shadow=False)
    g.crease([(cx - .5, hy - 14), (cx - .5, hy - 9)], -1, smooth=False)
    return g.image()


# =================================================================================================
# before the Heart of Winter breaks, each of them stands frozen in a block of it; and in the end, the
# fallen's shades

def encased(img):
    """One of them inside a block of clear ice."""
    g = Figure(CELL, CELL)
    out = [(7, 77.6), (3.4, 58), (5, 26), (12, 9), (27, 2), (51, 1.4), (67, 8), (75, 24), (76.6, 57), (72, 77.6)]
    g.part(g.poly(out), ICE_DEEP, "bevel", bevel=7, bias=.5)
    # its great facets
    for pts, b in (([(12, 9), (27, 2), (30, 15), (15, 24)], 1.5), ([(27, 2), (51, 1.4), (53, 13), (30, 15)], 1.9), ([(51, 1.4), (67, 8), (64, 24), (53, 13)], .7),
                   ([(5, 26), (12, 9), (15, 24), (11, 56), (3.4, 58)], .9), ([(67, 8), (75, 24), (76.6, 57), (68, 54), (64, 24)], -.9), ([(3.4, 58), (11, 56), (17, 77.6), (7, 77.6)], .1), ([(68, 54), (76.6, 57), (72, 77.6), (62, 77.6)], -1.5)):
        g.part(g.poly(pts), ICE, "flat", bias=b, line=False, shadow=False)
    block = g.image()
    px, src = block.load(), img.load()
    for y in range(CELL):
        for x in range(CELL):
            r, gg, b, a = src[x, y]
            if a > 190 and px[x, y][3]:   # who is in it, blue and dim
                l = (r * 3 + gg * 6 + b) / 10
                c = (r * .34 + l * .22 + 14, gg * .4 + l * .22 + 44, b * .5 + l * .2 + 84)
                px[x, y] = tuple(min(255, int(v)) for v in c) + (255,)
    # the light on its face: long pale edges, a crack or two, snow on its brow
    top = Figure(CELL, CELL)
    edges = [[(15, 24), (30, 15), (53, 13), (64, 24), (68, 54), (62, 77)], [(15, 24), (11, 56), (17, 77)], [(27, 2), (30, 15)], [(51, 2), (53, 13)], [(12, 9), (15, 24)], [(67, 8), (64, 24)]]
    for e in edges:
        top.stroke(e, "#e8fbff", 210, smooth=False)
    for e in ([(20, 32), (34, 18)], [(20, 37), (39, 18)], [(47, 70), (62, 55)], [(52, 70), (62, 60)]):
        top.stroke(e, "#ffffff", 175, smooth=False)
    for e in ([(58, 26), (52, 34), (56, 41), (50, 48)], [(16, 64), (24, 59), (27, 66)]):
        top.stroke(e, "#ffffff", 235, smooth=False)
    for x, w in ((20, 9), (31, 11), (44, 12), (56, 9)):
        top.part(top.ell(x, 5.4 + abs(x - 40) * .1, w, 3.2), FUR, "round", bias=.8, line=False, shadow=False)
    for x, ln in ((14, 7), (24, 5), (36, 8), (49, 6), (60, 8), (66, 5)):
        spire(top, x, 8 + abs(x - 40) * .14, 180, ln, 3, FROST, .2, split=False)
    block.alpha_composite(top.image())
    return block


SHADES = {"Kaldrun Shade": ("Kaldrun, the Rime Warden", (150, 190, 255)),
          "Ysolde Shade": ("Ysolde, the Aurora Oracle", (150, 255, 215)),
          "Hrimgar Shade": ("Hrimgar, the Frost Reaver", (205, 235, 255))}


def court(sprites):
    """The Court's other rows, made from their own: encased and as shades."""
    def solid(img):   # without its soft light, which spectral() would make as solid as the rest
        out = img.copy()
        out.putalpha(img.getchannel("A").point(lambda a: a if a > 190 else 0))
        return out

    out = {}
    for name in ("Kaldrun, the Rime Warden", "Ysolde, the Aurora Oracle", "Hrimgar, the Frost Reaver"):
        out[name.split(",")[0] + " Encased"] = [encased(sprites[name][0])] * len(sprites[name])
    for name, (src, rgb) in SHADES.items():
        out[name] = [spectral(solid(f), rgb) for f in sprites[src]]
    return out


# where each one's head is in its cell, for its pet's icon (upper.pet_icon): (x, y, width)
HEADS = {"Kaldrun, the Rime Warden": (24, 1, 32), "Ysolde, the Aurora Oracle": (23, 0, 32), "Hrimgar, the Frost Reaver": (24, 0, 32)}


FRAMES = lambda *extra: [(0, False) + extra, (1, False) + extra, (2, False) + extra, (0, True) + extra]  # noqa: E731
SPRITES = {
    "Kaldrun, the Rime Warden": (kaldrun, FRAMES()),
    "Kaldrun, Permafrost": (kaldrun, FRAMES(True)),
    "Ysolde, the Aurora Oracle": (ysolde, FRAMES()),
    "Ysolde, Polar Night": (ysolde, FRAMES(True)),
    "Hrimgar, the Frost Reaver": (hrimgar, FRAMES()),
    "Hrimgar, Shattered": (hrimgar, FRAMES(True)),
}


def all_sprites(only=""):
    """name -> its three idle frames, its strike (twice as wide) and, `lively`, how it makes ready for that."""
    out = {name: [fn(*a) for a in frames] + ([readied(fn, *frames[0])] if POSE["lively"] else []) for name, (fn, frames) in SPRITES.items() if only in name}
    if not only:
        out.update(court(out))
    return out
