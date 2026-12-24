"""X. Caedryn, the First Climber (upper.py says how the champions are laid out): the first who ever
got to the top, and stayed. Worn silver plate over sapphire, a cape ragged from the climb and lined
with the dawn, both hands on a greatsword stood on its point; and behind him, in light, what every
climber since has carried: a blade, a bow, a staff, knives and a book. At the last his helm is off,
and the sun is his crown."""
import math

from crucible.forge import Figure, ramp

STEEL = ramp("#10142a", "#343e62", "#6c7ca4", "#aebcd8", "#e8f0fc", "#ffffff")
GOLD = ramp("#2a1408", "#7c4812", "#c8882a", "#f4c450", "#fff0a4", "#ffffff")
CAPE = ramp("#060a24", "#101c50", "#1c3488", "#2f56c4", "#6a94f0", "#c4dcff")
DAWN = ramp("#4a0c1c", "#a42a24", "#e8622a", "#ffa63c", "#ffe07a", "#fffbe0")
MAIL = ramp("#080a18", "#1a2038", "#303a5c", "#4e5c86", "#8494bc", "#d0dcf4")
BLADE = ramp("#1c3054", "#5480b8", "#98c8ec", "#d8f4ff", "#ffffff", "#ffffff")
HOT = ramp("#c8641c", "#ffb43c", "#ffe88c", "#ffffff", "#ffffff", "#ffffff")
SUN = ramp("#7a2408", "#e0701c", "#ffae2c", "#ffe05a", "#fffbc4", "#ffffff")
SKIN = ramp("#4a2420", "#b0745a", "#dca480", "#f8d0a8", "#ffe8cc", "#fff4e4")
HAIR = ramp("#30344e", "#7a80a0", "#b4bcd4", "#e4e8f4", "#ffffff", "#ffffff")
BEARD = ramp("#24202c", "#4c4858", "#767488", "#a4a4b8", "#d4d4e4", "#ffffff")
LEATHER = ramp("#120a08", "#38201a", "#643c28", "#96603c", "#c89464", "#f4d0a0")
WHITE_PLATE = ramp("#18204a", "#5068a4", "#94b0e0", "#dce8fc", "#ffffff", "#ffffff")
EYES, DAY = "#8ae4ff", "#ffe07a"
# the five crafts' lights: blade, bow, staff, knives, book (summit.py's emblems wear them too)
CRAFTS = {
    "blade": ramp("#1c2c54", "#3c68b0", "#6aa8ec", "#a8dcff", "#ffffff", "#ffffff"),
    "bow": ramp("#0c3420", "#1c7c48", "#3cc474", "#98f4a8", "#ffffff", "#ffffff"),
    "staff": ramp("#28104c", "#6430b4", "#a064f4", "#d8b0ff", "#ffffff", "#ffffff"),
    "knives": ramp("#4a0820", "#a81c40", "#f04868", "#ff9ca4", "#ffffff", "#ffffff"),
    "book": ramp("#4a2808", "#b46c14", "#f4b434", "#ffe88c", "#ffffff", "#ffffff"),
}


def along(x, y, deg):
    """(u, v) -> pixels: u along `deg` (0 up, clockwise), v to its right."""
    a = math.radians(deg)
    ux, uy, rx, ry = math.sin(a), -math.cos(a), math.cos(a), math.sin(a)
    return lambda u, v: (x + ux * u + rx * v, y + uy * u + ry * v)


def sword(g, x, y, deg, ln, w=4.6, mat=BLADE, hilt=GOLD, grip=LEATHER, line=True):
    """A greatsword, its guard at (x, y), pointing `deg`."""
    P = along(x, y, deg)
    g.part(g.poly([P(1, -w / 2), P(ln - w * 1.1, -w / 2 * .84), P(ln, 0), P(ln - w * 1.1, w / 2 * .84), P(1, w / 2)]), mat, "bevel", bevel=w * .42, bias=.3, line=line)
    g.crease([P(3, 0), P(ln * .7, 0)], -1, smooth=False)
    g.part(g.limb([P(-1, 0), P(-8, 0)], 2.4, smooth=False), grip, "round", line=line)
    g.part(g.poly([P(-1, -6.6), P(2.4, -7.6), P(1.4, -2), P(3, 0), P(1.4, 2), P(2.4, 7.6), P(-1, 6.6), P(-1.6, 0)]), hilt, "bevel", bevel=1.2, line=line)
    g.part(g.ell(*P(-9, 0), 2), hilt, "round", bias=.4, line=line)


def ghost_sword(g, x, y, deg, k=1.0):
    P, m = along(x, y, deg), CRAFTS["blade"]
    g.part(g.poly([P(-3 * k, -2.4 * k), P(11 * k, -2 * k), P(15 * k, 0), P(11 * k, 2 * k), P(-3 * k, 2.4 * k)]), m, "bevel", bevel=1.6, bias=.5)
    g.part(g.limb([P(-3.6 * k, -5.6 * k), P(-3.6 * k, 5.6 * k)], 2.2 * k, smooth=False), m, "round", bias=.6)
    g.part(g.limb([P(-4 * k, 0), P(-10 * k, 0)], 2 * k, smooth=False), m, "round")


def ghost_bow(g, x, y, deg, k=1.0):
    P, m = along(x, y, deg), CRAFTS["bow"]
    g.stroke([P(-4 * k, -10.4 * k), P(-5 * k, 0), P(-4 * k, 10.4 * k)], "#ffffff", 220, smooth=False)
    g.part(g.limb([P(-4 * k, -11 * k), P(3 * k, -7 * k), P(5 * k, 0), P(3 * k, 7 * k), P(-4 * k, 11 * k)], [1.4 * k, 2.8 * k, 3 * k, 2.8 * k, 1.4 * k]), m, "round", bias=.5)
    g.part(g.limb([P(-7 * k, 0), P(12 * k, 0)], 1.3 * k, smooth=False), m, "round", bias=1)
    g.part(g.poly([P(16 * k, 0), P(10.6 * k, -2.8 * k), P(10.6 * k, 2.8 * k)]), m, "bevel", bevel=1.2, bias=1)


def ghost_staff(g, x, y, deg, k=1.0, f=0):
    P, m = along(x, y, deg), CRAFTS["staff"]
    g.part(g.limb([P(-11 * k, 0), P(6 * k, 0)], 2.2 * k, smooth=False), m, "round", bias=.2)
    g.part(g.limb([P(5 * k, 0), P(8 * k, -4.6 * k), P(14 * k, -4 * k)], [2 * k, 2.4 * k, 1 * k]), m, "round", bias=.4)
    g.part(g.limb([P(5 * k, 0), P(8 * k, 4.6 * k), P(14 * k, 4 * k)], [2 * k, 2.4 * k, 1 * k]), m, "round", bias=.4)
    g.part(g.ell(*P(11.4 * k, 0), (2.8 + .4 * (f == 1)) * k), m, "round", bias=1.4)


def ghost_knives(g, x, y, deg, k=1.0):
    m = CRAFTS["knives"]
    for s in (-1, 1):
        P = along(x, y, deg + s * 26)
        g.part(g.poly([P(-1 * k, -1.8 * k), P(8 * k, -2.2 * k), P(14 * k, s * .4), P(8 * k, 2 * k), P(-1 * k, 1.8 * k)]), m, "bevel", bevel=1.4, bias=.5)
        g.part(g.limb([P(-1.4 * k, -3.6 * k), P(-1.4 * k, 3.6 * k)], 1.8 * k, smooth=False), m, "round", bias=.6)
        g.part(g.limb([P(-2 * k, 0), P(-7.6 * k, 0)], 1.8 * k, smooth=False), m, "round")


def ghost_book(g, x, y, deg, k=1.0):
    m = CRAFTS["book"]
    P = along(x, y, deg * .16)
    for s in (-1, 1):
        g.part(g.poly([P(-7.4 * k, 0), P(-5 * k, s * 11.4 * k), P(8.4 * k, s * 11.4 * k), P(6 * k, 0)]), m, "bevel", bevel=1.6, bias=-1)
    for s in (-1, 1):
        g.part(g.poly([P(-5.4 * k, 0), P(-4.4 * k, s * 5 * k), P(-3 * k, s * 9.6 * k), P(9 * k, s * 9.6 * k), P(8.8 * k, s * 5 * k), P(6 * k, 0)]), m, "bevel", bevel=2.4, bias=1.5 if s < 0 else 1.0, shadow=False)
        for u in (5, 2.4, -.2):
            g.stroke([P(u * k + .6, s * 3 * k), P(u * k + 1.2, s * 7.4 * k)], "#b46c14", smooth=False)
    g.part(g.limb([P(7 * k, 0), P(-6 * k, 0)], 1.2, smooth=False), m, "round", bias=-1, shadow=False)


GHOSTS = {"blade": ghost_sword, "bow": ghost_bow, "staff": ghost_staff, "knives": ghost_knives, "book": ghost_book}


def sunburst(g, x, y, f):
    """The sun, risen behind him: a disc in a ring, rays long and short turning round it."""
    for k in range(24):
        a = 15 * k + f * 5
        P = along(x, y, a)
        ln = 34 if k % 2 == 0 else 29.4
        g.part(g.poly([P(20, -2.4), P(ln, 0), P(20, 2.4)]), SUN, "bevel", bevel=1.6, bias=.1 if k % 2 == 0 else -.6, shadow=False)
    g.part(g.ell(x, y, 23.4), SUN, "bevel", bevel=2, bias=-.9, shadow=False)
    g.part(g.ring(x, y, 22, 2.2), GOLD, "round", shadow=False, bias=.4)
    g.part(g.ell(x, y, 18.4), SUN, "round", shadow=False, bias=.3, gain=.7)


def plume(g, x, y, f, mat, big=1.0):
    """The crest of his helm: three long feathers swept back."""
    for k, (a, ln) in enumerate(((-148, 15), (-126, 17), (-104, 15))):
        t = math.radians(a + math.sin(f * 2.1 + k) * 5)
        g.part(g.limb([(x, y), (x + math.cos(t) * ln * .6 * big, y + math.sin(t) * ln * .75 * big), (x + math.cos(t) * ln * 1.25 * big, y + math.sin(t) * ln * .62 * big)], [2.6, 5, 1]), mat, "round", bias=.2 - k * .15 + .3)


def helm(g, x, y, f, look=0):
    """A closed helm, a cross of light in it. `look`: pixels its face is turned."""
    plume(g, x - 1, y - 8, f, DAWN)
    g.part(g.poly([(x - 7.4, y - 3), (x - 5, y - 8.4), (x, y - 10), (x + 5, y - 8.4), (x + 7.4, y - 3), (x + 7, y + 4), (x + 3.4 + look * .4, y + 9.6), (x + look * .6, y + 10.6), (x - 3.4 + look * .4, y + 9.6), (x - 7, y + 4)], smooth=False), STEEL, "round", gain=1.25, bias=.1)
    # the comb, and the brow
    g.part(g.limb([(x + look * .3, y - 11), (x + look * .8, y - 3)], [3, 2.2], smooth=False), GOLD, "round", bias=.3)
    g.part(g.limb([(x - 7, y - 3), (x + look, y - 1.6), (x + 7, y - 3)], 2.4), GOLD, "round", bias=.2)
    lx = x + look
    g.stroke([(lx - 5, y), (lx + 4, y)], "#060818", smooth=False)
    g.stroke([(lx - 5, y + 1), (lx + 4, y + 1)], "#060818", smooth=False)
    for dx in (-1, 0):
        g.stroke([(lx + dx, y + 1), (lx + dx, y + 8)], "#060818", smooth=False)
    for s in (-1, 1):
        ex = lx - .5 + s * 2.8
        g.halo(ex, y, 3, EYES, 130)
        g.dots([(ex - .5, y), (ex + .5, y)], "#ffffff")
        g.dots([(ex - .5, y + 1), (ex + .5, y + 1)], EYES)
    for dy in (3, 5, 7):
        g.px(lx - 4, y + dy, "#1a2040")
        g.px(lx + 3, y + dy, "#1a2040")


def bare_head(g, x, y, f, look=0):
    """Helm off: a weathered face, silver hair thrown back by the wind, eyes that have looked at the
    sun too long, and a crown of light over it that nothing holds up."""
    w = math.sin(f * 2.1) * 1.4
    for k, (dx, dy, ex, ey, wd) in enumerate(((-3, -6, -17, -7, 6), (-5, -3, -19, 0, 6.4), (-5.4, 1, -16, 8, 5.4), (2, -7, -11, -12, 6))):
        g.part(g.limb([(x + dx, y + dy), (x + (dx + ex) * .55, y + (dy + ey) * .55 - 1.4 + w * .4), (x + ex, y + ey + w * (1 - k * .3))], [wd, wd * .8, .9]), HAIR, "round", bias=.15 - k * .12)
    g.part(g.poly([(x - 6.6, y - 5), (x - 2, y - 8), (x + 4, y - 7.6), (x + 6.8, y - 4), (x + 6.4, y + 3), (x + 3.4, y + 8), (x + .4, y + 9.4), (x - 3, y + 8), (x - 6.2, y + 3)], smooth=True), SKIN, "round", gain=.9, bias=.1)
    # a short beard along the jaw, and over the lip
    g.part(g.poly([(x - 6.6, y + 1), (x - 4.6, y + 4.4), (x - 2.4, y + 5.4), (x + 3, y + 5.4), (x + 5, y + 4.4), (x + 6.8, y + 1), (x + 5.4, y + 7.4), (x + .6, y + 11), (x - 4.6, y + 7.4)]), BEARD, "round", gain=1.1, bias=.1)
    lx = x + look
    g.stroke([(lx - 2.4, y + 4.4), (lx + 1.8, y + 4.4)], "#4c4858", smooth=False)
    g.stroke([(lx - 1.4, y + 6), (lx + .8, y + 6)], "#8a4438", smooth=False)
    g.part(g.limb([(x - 6.4, y - 4), (x - 3, y - 8.4), (x + 2.6, y - 8.6), (x + 6.6, y - 4)], [3.6, 4.6, 4.2, 2.8]), HAIR, "round", bias=.4)
    for s in (-1, 1):
        ex = lx - .5 + s * 3
        g.stroke([(ex - s * 2, y - 1), (ex + s * 1, y - 2)], "#4c4858", smooth=False)
        g.stroke([(ex - 1, y), (ex + 1, y)], "#4a2420", smooth=False)
        g.stroke([(ex - 1, y + 1), (ex + 1, y + 1)], "#fffbc4", smooth=False)
        g.px(ex, y + 1, "#ff9c1c")
    g.dots([(lx - .5, y + 2), (lx - .5, y + 3), (lx + .5, y + 3)], "#b0745a")
    g.stroke([(lx + 4, y - 3), (lx + 5, y + 2)], "#b0745a", smooth=False)  # an old scar
    cy = y - 14.4 + (0, -1, 0)[f % 3]
    g.part(g.poly([(x - 7.6, cy - 4.4), (x - 4.4, cy - .6), (x - 2.6, cy - 5.6), (x, cy - 1), (x + 2.6, cy - 5.6), (x + 4.4, cy - .6), (x + 7.6, cy - 4.4), (x + 6.4, cy + 3.4), (x - 6.4, cy + 3.4)]), GOLD, "bevel", bevel=1.2, bias=.7)
    g.dots([(x - 4.5, cy + 1.4), (x + 3.5, cy + 1.4)], "#3c8cf0")
    g.dots([(x - .5, cy + 1), (x - .5, cy + 2)], "#f04868")


def cape(g, cx, y, f, sw, crown, strike=False):
    HEM = "#ffe07a" if crown else "#f4c450"
    """Ragged at the hem, sapphire outside; its lining the colours of the dawn."""
    inner = SUN if crown else DAWN
    if strike:
        g.part(g.poly([(cx - 6, y), (cx + 6, y + 1), (cx - 4, y + 18), (cx - 14, y + 30), (cx - 22, y + 27), (cx - 27, y + 34), (cx - 30, y + 22), (cx - 38, y + 22), (cx - 33, y + 12), (cx - 24, y + 5)], smooth=False), CAPE, "round", gain=1.15)
        g.part(g.poly([(cx - 4, y + 8), (cx - 10, y + 24), (cx - 15, y + 29), (cx - 20, y + 25), (cx - 14, y + 14)]), inner, "round", bias=.1)
        for q in ([(cx - 8, y + 5), (cx - 22, y + 14), (cx - 32, y + 20)], [(cx - 6, y + 10), (cx - 18, y + 20), (cx - 26, y + 29)]):
            g.crease(q, -1)
        return
    hem = [(-25, 33), (-21, 38), (-18, 33.4), (-13, 39.4), (-9, 35), (-4, 40), (0, 36), (5, 40), (9, 35), (13, 39), (17, 33), (22, 37.4), (25, 32)]
    pts = [(cx - 9, y)] + [(cx - 17, y + 10)] + [(cx + x + sw * (1.2 if x < 0 else .8), y + dy) for x, dy in hem] + [(cx + 17, y + 10), (cx + 9, y)]
    g.part(g.poly(pts), inner, "round", bias=-.5)
    for s in (-1, 1):
        o = [(cx + s * 7, y - 1), (cx + s * 15, y + 6), (cx + s * 23 + sw, y + 22), (cx + s * 26 + sw, y + 32), (cx + s * 21.4 + sw, y + 37), (cx + s * 18 + sw, y + 32), (cx + s * 13.4 + sw, y + 35), (cx + s * 12, y + 18)]
        g.part(g.poly(o), CAPE, "round", gain=1.2, bias=.1 if s < 0 else -.3)
        g.crease([(cx + s * 12, y + 6), (cx + s * 18 + sw, y + 20), (cx + s * 20 + sw, y + 32)], -1)
        g.stroke([(cx + s * 26 + sw, y + 32), (cx + s * 21.4 + sw, y + 37)], HEM, smooth=False)


def pauldron(g, x, y, s, plate, big=False):
    for k, (dx, dy, rx, ry) in enumerate(((3, 5.4, 5.4, 3.6), (1.6, 2.6, 6.2, 4.2), (0, -.6, 6.4 + big, 5 + big * .6))):
        g.part(g.ell(x + s * dx, y + dy, rx, ry, s * 24), plate, "round", gain=1.2, bias=.1 + (s < 0) * .2)
    g.stroke([(x - s * 4.6, y + 1.6), (x + s * 1, y + 4), (x + s * 6, y + 1)], "#f4c450")
    g.part(g.poly([(x, y - 4), (x + 2, y - 1), (x, y + 2), (x - 2, y - 1)]), GOLD, "bevel", bevel=1, bias=.4)


def gauntlet(g, x, y, plate, r=2.9):
    g.part(g.ell(x, y, r), plate, "round", bias=.2)
    g.dots([(x - 1, y - 1), (x, y - 1)], "#ffffff")


def body(g, hx, sy, f, plate, crown, lean=0):
    """Mail skirts and tassets, a breastplate with a notch cut for each floor he's beaten."""
    g.part(g.poly([(hx - 8.4 - lean * .6, sy + 14), (hx + 8.4 - lean * .6, sy + 14), (hx + 11.6 - lean, sy + 26), (hx + 6 - lean, sy + 29), (hx - lean, sy + 26), (hx - 6 - lean, sy + 29), (hx - 11.6 - lean, sy + 26)]), MAIL, "round", gain=1.1)
    for yy in (18, 21, 24):
        for k in range(-4, 5):
            if (k + yy) % 2 == 0:
                g.px(hx - lean * .8 + k * 2, sy + yy, "#8494bc", 200)
    for s in (-1, 1):
        o = hx - lean * .7
        g.part(g.poly([(o + s * 3, sy + 14), (o + s * 9.4, sy + 13.4), (o + s * 12, sy + 22), (o + s * 7.4, sy + 25.4), (o + s * 3.6, sy + 21)]), plate, "bevel", bevel=2, bias=.1 if s < 0 else -.2)
        g.stroke([(o + s * 11.4, sy + 22), (o + s * 7.4, sy + 24.6), (o + s * 4, sy + 21)], "#f4c450", smooth=False)
    # the breastplate
    g.part(g.poly([(hx - 9.4, sy + 1), (hx - 4, sy - 1.4), (hx + 4, sy - 1.4), (hx + 9.4, sy + 1), (hx + 9, sy + 8), (hx + 6 - lean * .5, sy + 15), (hx - 6 - lean * .5, sy + 15), (hx - 9, sy + 8)], smooth=True), plate, "round", gain=1.3, bias=.05)
    g.crease([(hx, sy + 1), (hx - lean * .3, sy + 13)], 1, smooth=False)
    g.crease([(hx + 1, sy + 1), (hx + 1 - lean * .3, sy + 13)], -1, smooth=False)
    c = "#ffe07a" if not crown else "#ff9c1c"
    for k in range(5):  # ten notches, five a side
        for s in (-1, 1):
            x = hx - .5 + s * (3 + (k % 2) * 1.0) - lean * .1
            g.dots([(x, sy + 3 + k * 1.9), (x + s, sy + 2.4 + k * 1.9)], c)
    g.part(g.limb([(hx - 6.6 - lean * .5, sy + 14.4), (hx - lean * .5, sy + 15.8), (hx + 6.6 - lean * .5, sy + 14.4)], 3.2), LEATHER, "round")
    g.part(g.poly([(hx - lean * .5, sy + 12.4), (hx + 3 - lean * .5, sy + 15.4), (hx - lean * .5, sy + 18.4), (hx - 3 - lean * .5, sy + 15.4)]), GOLD, "bevel", bevel=1.2, bias=.4)


def leg(g, pts, plate, s=1):
    (ax, ay), (kx, ky), (fx, fy) = pts
    g.part(g.limb([(ax, ay), (kx, ky)], [6.4, 5.2], smooth=False), MAIL, "round")
    g.part(g.limb([(kx, ky), (fx, fy)], [5.6, 4.6], smooth=False), plate, "round", gain=1.2)
    g.part(g.poly([(kx - 3.4, ky - 1), (kx, ky - 4), (kx + 3.4, ky - 1), (kx, ky + 4)]), GOLD, "bevel", bevel=1.4, bias=.2)
    g.part(g.poly([(fx - 3.4, fy - 1), (fx + 3, fy - 1.4), (fx + 3.6 + s * 2, fy + 2.8), (fx - 3.6 + (s < 0) * -2, fy + 2.8)]), plate, "round", bias=.1)


def lantern(g, x, y, f):
    """The lantern he climbed by."""
    g.stroke([(x, y - 5), (x, y - 2)], "#c8882a", smooth=False)
    g.halo(x, y + 2, 6.4, "#ffd84e", 130)
    g.part(g.poly([(x - 2.4, y - 2), (x + 2.4, y - 2), (x + 2.8, y + 4.4), (x - 2.8, y + 4.4)]), GOLD, "bevel", bevel=1)
    g.dots([(x - .5, y + (f == 1)), (x - .5, y + 1), (x - .5, y + 2), (x + .5, y + 1), (x + .5, y + 2)], "#fffbe0")


def big_lantern(g, x, y, f):
    """The same lantern on its staff's hook, grown bright enough to see the whole way down by."""
    for k in range(8):
        P = along(x, y, k * 45 + f * 15)
        g.stroke([P(9, 0), P(12.4 + (k + f) % 2 * 2, 0)], ("#ffffff", "#ffe07a")[k % 2], smooth=False)
    g.part(g.limb([(x, y + 6), (x, y + 13)], 2.2, smooth=False), GOLD, "round")
    g.part(g.poly([(x - 4.4, y - 4), (x + 4.4, y - 4), (x + 5.4, y + 5), (x - 5.4, y + 5)]), SUN, "round", bias=1.2)
    g.part(g.poly([(x - 5.8, y - 3.4), (x, y - 8.8), (x + 5.8, y - 3.4)]), GOLD, "bevel", bevel=1.6, bias=.3)
    g.part(g.limb([(x - 5.6, y + 6), (x + 5.6, y + 6)], 2.4, smooth=False), GOLD, "round", bias=.2)
    for s in (-1, 1):
        g.stroke([(x - .5 + s * 2.6, y - 3), (x - .5 + s * 3, y + 4)], "#c8882a", smooth=False)


def caedryn(frame=0, strike=False, crown=False):
    f = frame
    g = Figure(160 if strike else 80, 80)
    cx = 40
    bob = (0, 1, 0)[f] if not strike else 0
    sw = (0, 1.8, -1.8)[f] if not strike else 0
    plate = WHITE_PLATE if crown else STEEL
    g.shadow_on_floor(cx + (8 if strike else 0), 77, 24, 2.6, 105)
    # what the climbers since have carried, in light behind him
    if crown:
        sunburst(g, cx - (4 if strike else 0), 31, f)
    for ghost, a, r in ((ghost_book, -78, 29), (ghost_bow, -42, 28), (ghost_staff, 42, 28), (ghost_knives, 78, 27)):
        if crown:
            break
        a += (f - 1) * 2.4
        t = math.radians(a)
        x, y = cx - (5 if strike else 0) + math.sin(t) * r * 1.02, 34 - math.cos(t) * r * .98 + (1 if (f + (ghost is ghost_bow)) % 3 == 0 else 0)
        ghost(g, x, y, a, .98, *((f,) if ghost is ghost_staff else ()))
    if not strike:
        hx, sy = cx, 31 + bob
        cape(g, hx, sy + 1, f, sw, crown)
        for s in (-1, 1):
            leg(g, [(hx + s * 5, sy + 23), (hx + s * 7, sy + 33 - bob * .5), (hx + s * 8, 72)], plate, s)
        body(g, hx, sy, f, plate, crown)
        if not crown:
            lantern(g, hx - 13.8, sy + 23, f)
            # the sword stood on its point before him, a hand over the other on its grip
            sword(g, hx, sy + 22.4, 180, 74.8 - sy - 22.4, w=5.8)
            g.stroke([(hx - 1.5, sy + 27 + f * 5), (hx - 1.5, sy + 30 + f * 5)], "#ffffff", smooth=False)
            for s in (-1, 1):
                g.part(g.limb([(hx + s * 11, sy + 5), (hx + s * 13.6, sy + 13.4), (hx + s * 3, sy + 15.4 + (s > 0) * 2)], [5.4, 5, 4.4], smooth=False), plate, "round", gain=1.15, bias=.2 if s < 0 else -.1)
                g.part(g.ell(hx + s * 13.4, sy + 13, 2.8), GOLD, "round", bias=.1)
            gauntlet(g, hx + 1.4, sy + 18.4, plate, 3.1)
            gauntlet(g, hx - 1, sy + 15.4, plate, 3.1)
        else:
            # held up, and burning
            wx, wy = hx + 19, sy - 1
            P = along(wx, wy, 24)
            for k, (v, ln, w) in enumerate(((-3.6, 20, 5), (3.4, 24, 6.4))):
                lean = math.sin(f * 2.1 + k * 2) * 2.6
                g.part(g.limb([P(3, v * .6), P(ln * .55, v + lean * .5), P(ln, v * .5 + lean)], [w, w * .8, .8]), DAWN, "round", bias=-.1, shadow=False)
            sword(g, wx, wy, 24, 27, w=5, mat=HOT)
            g.part(g.limb([(hx + 10, sy + 5), (hx + 18.4, sy + 11.4), (wx - 2.4, wy + 5)], [5.6, 5, 4.2], smooth=False), plate, "round", gain=1.15)
            g.part(g.ell(hx + 18, sy + 11, 2.8), GOLD, "round", bias=.2)
            gauntlet(g, wx - 2.2, wy + 4.8, plate, 3.1)
            # the other lifts the lantern he climbed by
            lx, ly = hx - 23, sy - 9 + (0, -1, 0)[f]
            g.part(g.limb([(hx - 10, sy + 5), (hx - 18.6, sy + 10), (lx + 1, ly + 8)], [5.6, 5, 4.2], smooth=False), plate, "round", gain=1.15, bias=.2)
            g.part(g.ell(hx - 18.4, sy + 10, 2.8), GOLD, "round", bias=.2)
            big_lantern(g, lx, ly - 6, f)
            gauntlet(g, lx + .6, ly + 6.6, plate, 3.1)
        pauldron(g, hx - 11, sy + 1.6, -1, plate, big=True)
        pauldron(g, hx + 11, sy + 1.6, 1, plate)
        g.part(g.limb([(hx - 6, sy - .6), (hx, sy + 1.4), (hx + 6, sy - .6)], 4), DAWN if not crown else GOLD, "round", bias=.1)
        (bare_head if crown else helm)(g, hx, 19.6 + bob, f)
    else:
        # the lunge: all his weight behind one cut, and the dawn along the edge of it
        hx, sy = cx + 5, 33
        cape(g, hx - 4, sy + 1, f, sw, crown, strike=True)
        leg(g, [(hx - 5, sy + 22), (hx - 14, sy + 31), (hx - 24, 72)], plate, -1)
        leg(g, [(hx + 2, sy + 22), (hx + 15, sy + 28), (hx + 17, 72)], plate, 1)
        body(g, hx, sy, f, plate, crown, lean=5)
        ox, oy = hx + 6, sy + 6
        arc = lambda r, a, sq=.62: (ox + math.cos(math.radians(a)) * r * 1.22, oy + math.sin(math.radians(a)) * r * sq + 2)
        outer, inner = [arc(75, a) for a in range(-78, 47, 5)], [arc(75 - 27 * math.sin(math.radians((a + 78) / 124 * 180)) ** .8, a) for a in range(46, -79, -5)]
        g.part(g.poly(outer + inner), SUN if crown else DAWN, "round", gain=1.2, bias=.1, line=False, shadow=False)
        mid = [arc(70, a) for a in range(-60, 34, 5)] + [arc(70 - 12 * math.sin(math.radians((a + 60) / 92 * 180)), a) for a in range(32, -61, -5)]
        g.part(g.poly(mid), SUN, "round", bias=1.2, line=False, shadow=False)
        g.stroke([arc(74.4, a) for a in range(-66, 38, 4)], "#ffffff")
        for r, a0, a1 in ((44, -48, 10), (36, -30, 24), (82, -30, 22)):
            g.stroke([arc(r, a) for a in range(a0, a1, 5)], "#ffe07a", 210)
        wx, wy = hx + 27, sy + 7
        sword(g, wx, wy, 104, 44, w=6, mat=SUN if crown else BLADE)
        for (ax, ay) in ((-7, 5), (8, 4)):
            g.part(g.limb([(hx + ax, sy + ay), (hx + 12 + ax * .3, sy + 11), (wx - 4, wy - .4)], [5.6, 5, 4.2], smooth=False), plate, "round", gain=1.15)
        g.part(g.ell(hx + 14, sy + 10.4, 2.8), GOLD, "round", bias=.2)
        gauntlet(g, wx - 3.4, wy - .8, plate, 3.1)
        gauntlet(g, wx - 7.4, wy - 1.8, plate, 3)
        pauldron(g, hx - 8, sy + 2, -1, plate, big=True)
        pauldron(g, hx + 9.6, sy + 1.4, 1, plate)
        g.part(g.limb([(hx - 5, sy - .4), (hx + 1, sy + 1.4), (hx + 7, sy - .6)], 4), DAWN if not crown else GOLD, "round", bias=.1)
        (bare_head if crown else helm)(g, hx + 4, 22, 1, look=1)
        for k in range(14):
            (x, y) = arc(80 + (k * 7) % 11, -70 + k * 8)
            g.px(x, y, ("#ffffff", "#ffe07a", "#ffa63c")[k % 3])
    if crown and not strike:
        for k in range(16):
            a = k * 2.4 + f * .5
            r = 31 + (k * 7) % 8
            g.px(cx + math.cos(a) * r, 40 + math.sin(a) * r * .9 - f, ("#ffffff", "#ffe05a", "#ffae2c")[k % 3])
    return g.image()
