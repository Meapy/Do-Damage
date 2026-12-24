"""What the realm's drawn monsters share: materials, bodies to dress, wings, weapons, eyes. A monster is
a function of its pose p (0 standing, 1 and 2 its steps, 3 striking) that returns its picture: 48x48,
or twice as wide for a strike that reaches. Everything faces right; feet stand near y = 46."""
import math

from crucible.caedryn import along
from crucible.forge import Figure, ramp

STAND, STEP1, STEP2, STRIKE = range(4)

INK = "#0a0810"
DARK = ramp("#020206", "#08080e", "#0e0e18", "#181824", "#262636", "#383850")
STEEL = ramp("#0c101c", "#2c364a", "#566278", "#8a98ae", "#c8d4e2", "#ffffff")
IRON = ramp("#08090e", "#1c1f2a", "#363c4a", "#5a6274", "#8c96aa", "#d0d8e4")
GOLD = ramp("#2a1406", "#744610", "#bc8420", "#f0bc44", "#ffe898", "#ffffff")
BRONZE = ramp("#1e0e06", "#56300f", "#93591e", "#cc8c3a", "#f2c878", "#fff4d0")
WOOD = ramp("#180c06", "#40240f", "#6c421e", "#986434", "#c89458", "#f0cc90")
LEATHER = ramp("#140a06", "#3a2214", "#623c22", "#8e5e38", "#bc8c5c", "#e8c498")
BONE = ramp("#241c18", "#72624e", "#b09c7c", "#dccfae", "#faf4de", "#ffffff")
SKIN = ramp("#38180e", "#8c4c30", "#c67e54", "#eeb084", "#ffd8b4", "#fff2e0")
TAN = ramp("#2a120a", "#6c3a20", "#a4623a", "#d08e5c", "#f0bc8c", "#ffe4c4")
CLOTH = ramp("#1e1a20", "#5c5458", "#9a9088", "#cec4b0", "#f0e8d4", "#ffffff")
RED = ramp("#24040a", "#640e18", "#a41c24", "#dc3c34", "#ff8064", "#ffd4bc")
CRIMSON = ramp("#1c0410", "#4e0a20", "#841634", "#b82c4c", "#ec6c80", "#ffc4cc")
ORANGE = ramp("#2c0e04", "#80300a", "#c85a12", "#f48c28", "#ffc060", "#fff0c0")
FIRE = ramp("#6c1004", "#d03c08", "#fc7c14", "#ffbc34", "#fff08c", "#ffffff")
YELLOW = ramp("#38200a", "#92600e", "#d8a01c", "#fcd040", "#fff094", "#ffffff")
LEAF = ramp("#06180a", "#164420", "#2c7430", "#54a842", "#98d868", "#e0ffb0")
MOSS = ramp("#0c1408", "#2a3a16", "#4a6022", "#748a34", "#a8ba5c", "#e0e8a0")
TEAL = ramp("#021a20", "#0a444c", "#167678", "#2cb0a0", "#7ce4c8", "#e0fff0")
BLUE = ramp("#060a2c", "#142468", "#2448ac", "#4080e8", "#84bcff", "#e0f4ff")
SKY = ramp("#0a2448", "#1e5a94", "#3f94d0", "#7ecbf4", "#c8f0ff", "#ffffff")
CYAN = ramp("#063448", "#0c7490", "#1cb8cc", "#64ecf0", "#c4fffc", "#ffffff")
NAVY = ramp("#03060f", "#0c1430", "#182450", "#2a3c78", "#4a64ac", "#90b0e8")
VIOLET = ramp("#10062c", "#2e1464", "#5428a4", "#8048dc", "#b88cff", "#ecdcff")
PLUM = ramp("#120618", "#34143e", "#5a2866", "#884490", "#bc78c0", "#f0c8f0")
PINK = ramp("#380c28", "#8c2c60", "#d05a90", "#f898bc", "#ffd0e0", "#ffffff")
GREY = ramp("#0a0a12", "#2a2c38", "#4c505e", "#787e8c", "#acb4c0", "#e8ecf4")
STONE = ramp("#0c0e16", "#2e3442", "#525c6c", "#808c9c", "#b4c0cc", "#eef4fa")
WHITE = ramp("#30384c", "#7888a4", "#b0c0d8", "#e0eaf6", "#ffffff", "#ffffff")
SPECTRE = ramp("#022420", "#0a5c50", "#1ca084", "#5ce0b4", "#b8ffe0", "#ffffff")
GHOST = ramp("#1c2840", "#50688c", "#8caac8", "#c4dcf0", "#f4fcff", "#ffffff")
SAND = ramp("#2c1c0c", "#745428", "#b48c48", "#e0c07c", "#fce8b8", "#ffffff")
CORAL = ramp("#340c0c", "#8c3024", "#cc5c40", "#f49070", "#ffc8ac", "#fff0e4")
FLESH = ramp("#2c0610", "#7c1c30", "#c04458", "#ec8088", "#ffc0bc", "#ffffff")
SCLERA = ramp("#4c2030", "#a08898", "#d8ccd0", "#f8f2ec", "#ffffff", "#ffffff")
MUSH = ramp("#28201c", "#7c6c5c", "#b8a890", "#e4dabe", "#fffae4", "#ffffff")


def fig(wide=False):
    return Figure(96 if wide else 48, 48)


def lit(g, x, y, c="#ffd84c", w=2, h=2, core="#ffffff"):
    """A bright eye or lamp, its first pixel at (x, y)."""
    g.dots([(x + i, y + j) for i in range(w) for j in range(h)], c)
    if core:
        g.px(x + w - 1, y, core)


def eyes(g, x, y, c="#ffd84c", gap=4, w=2, h=2, core="#ffffff"):
    lit(g, x, y, c, w, h, core)
    lit(g, x + gap, y, c, w, h, core)


def star(g, x, y, r, mat, turn=0.0, bias=.4, n=4, inner=.36):
    g.part(g.poly([along(x, y, turn + k * 180 / n)(r if k % 2 == 0 else r * inner, 0) for k in range(2 * n)]), mat, "bevel", bevel=2, bias=bias)


def crystal(g, x, y, deg, ln, w, mat=SKY, bias=0.0):
    """A long crystal rooted at (x, y): a lit face, a dark one."""
    P = along(x, y, deg)
    g.part(g.poly([P(-1, -w / 2), P(ln * .72, -w * .46), P(ln, w * .08), P(ln * .8, w * .46), P(-1, w / 2)]), mat, "flat", bias=bias + .7)
    g.part(g.poly([P(-1, w * .06), P(ln * .74, w * .04), P(ln, w * .08), P(ln * .8, w * .46), P(-1, w / 2)]), mat, "flat", bias=bias - 1, line=False, shadow=False)
    g.stroke([P(ln * .2, -w * .24), P(ln * .66, -w * .22)], "#ffffff", 170, smooth=False)


def spike(g, x, y, deg, ln, w, mat=BONE, bias=0.0, bend=0.0):
    """A horn, claw or thorn, bending as it goes."""
    P = along(x, y, deg)
    g.part(g.limb([P(0, 0), P(ln * .5, bend * .4), P(ln, bend)], [w, w * .7, .7]), mat, "round", bias=bias, gain=1.1)


def flame(g, x, y, h, w, f, mat=FIRE, n=3, bias=0.0, lean=0.0):
    """Tongues of fire standing on (x, y)."""
    for k in range(n):
        d = (k - (n - 1) / 2) * w / n
        hh = h * (.7 + .3 * math.sin(f * 2.09 + k * 2.2)) * (1.1 - abs(d) / w)
        q = w * .3
        g.part(g.poly([(x + d - q, y), (x + d - q, y - hh * .4), (x + d + lean + math.sin(f * 2 + k) * 1.4, y - hh), (x + d + q, y - hh * .36), (x + d + q, y)], smooth=True), mat, "round", bias=bias - .3 + (k % 2) * .5, line=False, shadow=False)
    g.part(g.poly([(x - w * .3, y), (x - w * .2, y - h * .3), (x + lean * .4, y - h * .56), (x + w * .2, y - h * .3), (x + w * .3, y)], smooth=True), mat, "round", bias=bias + 1.3, line=False, shadow=False)


# ---- weapons ----

def blade(g, x, y, deg, ln, w=4.4, mat=STEEL, hilt=GOLD, grip=LEATHER, curve=0.0, guard=4.0):
    """A sword held at (x, y): curved for a cutlass."""
    P = along(x, y, deg)
    g.part(g.limb([P(-3, 0), P(2, 0)], 2.2, smooth=False), grip, "round")
    if curve:
        out = [P(2, -w * .4), P(ln * .5, -w * .4 + curve * .5), P(ln, curve * 1.6), P(ln * .7, w * .8 + curve), P(ln * .4, w * .6 + curve * .4), P(2, w * .4)]
    else:
        out = [P(2, -w / 2), P(ln - w, -w / 2), P(ln, 0), P(ln - w, w / 2), P(2, w / 2)]
    g.part(g.poly(out), mat, "bevel", bevel=w * .36, bias=.5)
    if guard:
        g.part(g.poly([P(1, -guard), P(3.2, -guard), P(3.2, guard), P(1, guard)]), hilt, "bevel", bevel=1)


def staff(g, x, y, deg, up, down, w=2.4, mat=WOOD):
    P = along(x, y, deg)
    g.part(g.limb([P(-down, 0), P(up, 0)], w, smooth=False), mat, "round", bias=.1)
    return P(up, 0)


# ---- bodies ----

class Man:
    """Someone on two legs, seen from three quarters: call its parts back to front. k scales the
    shoulders, `low` lowers the head and shoulders of someone short or stooped."""

    def __init__(self, g, p, cx=22.0, k=1.0, low=0.0, lean=0.0):
        self.g, self.p, self.k, self.low = g, p, k, low
        self.t = (0, 1, 0, 0)[p]
        self.s = (0, 1.6, -1.6, 2.4)[p]
        self.cx = cx
        self.lean = lean + (2 if p == STRIKE else 0)
        self.sy = 19 + low + self.t       # the shoulders
        self.hip = 32 + low * .3
        self.hx, self.hy = cx + self.lean * 1.3 + .5, 11 + low + self.t   # the middle of the head
        g.shadow_on_floor(cx, 45.4, 11 * k + 2, 1.8, 100)

    def legs(self, mat, boot=None, w=6.0, spread=4.4, foot=5.4):
        g = self.g
        for d in (-1, 1):
            x = self.cx + d * spread * self.k + (self.s if d < 0 else -self.s * .8)
            g.part(g.limb([(self.cx + d * 3.6 * self.k, self.hip - 1), (x, 41.6)], [w * 1.1 * self.k, w * .84 * self.k], smooth=False), mat, "round", bias=.1 - .4 * (d < 0))
            b = boot or mat
            g.part(g.poly([(x - 2.7, 39), (x + 2.7, 39), (x + 3, 42), (x + foot, 43.4), (x + foot, 45.6), (x - 2.9, 45.6)]), b, "bevel", bevel=1.5, bias=.2 - .3 * (d < 0))

    def torso(self, mat, w=8.0, waist=6.0, bias=0.1, bevel=3.0, form="bevel"):
        g, c, l, k = self.g, self.cx, self.lean, self.k
        g.part(g.poly([(c - w * k + l, self.sy - 3), (c + w * k + l, self.sy - 3), (c + w * k * 1.04 + l * .8, self.sy + 4), (c + waist * k, self.hip), (c - waist * k, self.hip), (c - w * k * 1.04 + l * .8, self.sy + 4)]), mat, form, bevel=bevel, bias=bias)

    def robe(self, mat, w=7.5, hem=12.0, y=45.0, bias=0.1, ragged=False, folds=True):
        g, c, l, k, s = self.g, self.cx, self.lean, self.k, self.s
        n = 6
        low = []
        for i in range(n + 1):
            x = c + hem - 2 * hem * i / n + s * .5
            low.append((x, y - ((3.4 if i % 2 else 0) if ragged else (abs(i - n / 2) < 1) * -.4)))
        g.part(g.poly([(c - w * k + l, self.sy - 3), (c + w * k + l, self.sy - 3), (c + w * k + l * .6 + 1, self.sy + 6)] + low + [(c - w * k + l * .6 - 1, self.sy + 6)]), mat, "bevel", bevel=4.4, bias=bias)
        if folds:
            for q in (-.55, -.05, .5):
                g.crease([(c + q * w + l * .6, self.sy + 9), (c + q * hem * 1.3 + s * .5, y - 2)], -1)
                g.crease([(c + q * w + l * .6 + 1.4, self.sy + 11), (c + q * hem * 1.3 + 1.6 + s * .5, y - 3)], 1)

    def belt(self, mat, buckle=GOLD, y=None, w=7.0):
        g, c = self.g, self.cx + self.lean * .3
        y = self.hip - 2 if y is None else y
        g.part(g.poly([(c - w * self.k, y - 1.4), (c + w * self.k, y - 1.4), (c + w * self.k, y + 1.6), (c - w * self.k, y + 1.6)]), mat, "bevel", bevel=1, shadow=False)
        if buckle:
            g.part(g.poly([(c - 1.6, y - 1.8), (c + 2, y - 1.8), (c + 2, y + 2), (c - 1.6, y + 2)]), buckle, "bevel", bevel=.9, bias=.3)

    def cape(self, mat, hem=13.0, y=42.0, bias=-.4):
        g, c, l, s = self.g, self.cx, self.lean, self.s
        g.part(g.poly([(c - 8 * self.k + l, self.sy - 3), (c + 6 * self.k + l, self.sy - 3), (c + 7, y - 4), (c + 2 + s * .5, y), (c - 3 + s, y - 3), (c - 8 + s, y + 1), (c - hem + s, y - 3), (c - hem * .84, self.sy + 9)]), mat, "bevel", bevel=3, bias=bias)

    def at(self, d, dx, dy):
        """A place for a hand, from its shoulder."""
        return self.cx + d * 8 * self.k + self.lean + dx, self.sy + dy

    def arm(self, d, mat, to, hand=None, w=5.2, pad=None, bias=0.2, elbow=None):
        g = self.g
        x0, y0 = self.cx + d * 7.6 * self.k + self.lean, self.sy - .4
        x1, y1 = to
        ex, ey = elbow or ((x0 + x1) / 2 + d * 1.4 * (abs(x1 - x0) < 6), (y0 + y1) / 2 + 1.6)
        g.part(g.limb([(x0, y0), (ex, ey), (x1, y1)], [w * self.k * 1.1, w * self.k, w * self.k * .84]), mat, "round", bias=bias - .5 * (d < 0))
        if pad:
            g.part(g.ell(x0 + d * .4, y0 - 1, w * self.k * .92, w * self.k * .8), pad, "round", bias=.4 - .3 * (d < 0))
        if hand:
            g.part(g.ell(x1, y1, w * self.k * .46), hand, "round", bias=.4)

    def head(self, mat, rx=6.0, ry=6.4, bias=.4, jaw=True):
        g, x, y = self.g, self.hx, self.hy
        g.part(g.poly([(x - rx, y - ry * .3), (x - rx * .5, y - ry), (x + rx * .6, y - ry), (x + rx * 1.05, y - ry * .3), (x + rx, y + ry * .4), (x + rx * .5, y + ry * (1 if jaw else .8)), (x - rx * .5, y + ry * .9), (x - rx, y + ry * .3)], smooth=True), mat, "round", bias=bias, gain=1.1)
        return x, y

    def hood(self, mat, inside=DARK, peak=4.0, bias=.3, deep=6.0):
        g, x, y = self.g, self.hx, self.hy
        g.part(g.poly([(x - 8.6, y + 7), (x - 8.4, y - 2), (x - 4, y - 8), (x + 1 - peak * .4, y - 8 - peak * .7), (x + 6, y - 7), (x + 8.8, y - 1), (x + 8.6, y + 6), (x + 3, y + 10), (x - 4, y + 10)]), mat, "bevel", bevel=3, bias=bias)
        if inside:
            g.part(g.poly([(x - deep * .8, y + 4), (x - deep * .76, y - 2), (x + 1, y - 5.4), (x + deep, y - 2), (x + deep, y + 4), (x + 1, y + 7.6)]), inside, "flat", bias=-1.2)
        return x, y


def wing(g, x, y, deg, ln, w, mat=GHOST, veins="#8caac8"):
    """An insect's wing."""
    P = along(x, y, deg)
    g.part(g.poly([P(0, -w * .12), P(ln * .4, -w * .5), P(ln * .86, -w * .42), P(ln, 0), P(ln * .8, w * .4), P(ln * .3, w * .3)], smooth=True), mat, "bevel", bevel=1.6, bias=.3)
    g.stroke([P(2, 0), P(ln * .84, -w * .06)], veins, 220, smooth=False)
    g.stroke([P(ln * .4, 0), P(ln * .7, w * .24)], veins, 200, smooth=False)


def batwing(g, x, y, d, span, up, skin, bone, fingers=3, drop=14, bias=0.0):
    """A leather wing from a shoulder at (x, y), out to side d: `up` how high its wrist is."""
    wx, wy = x + d * span * .42, y - up
    tips = [(x + d * span * (1 - .2 * k), wy + 3 + drop * (.25 + .4 * k)) for k in range(fingers)]
    pts = [(x, y - 1), (wx, wy)]
    for k, q in enumerate(tips):
        pts.append(q)
        nx = tips[k + 1] if k + 1 < fingers else (x + d * span * .16, y + drop * .7)
        pts.append(((q[0] + nx[0]) / 2 - d * 1.2, (q[1] + nx[1]) / 2 - 3))
    pts.append((x, y + 5))
    g.part(g.poly(pts), skin, "bevel", bevel=2.4, bias=bias)
    for q in tips:
        g.part(g.limb([(wx, wy), q], [2, .8], smooth=False), bone, "round", bias=.3, shadow=False)
    g.part(g.limb([(x, y), (wx, wy)], [3.6, 2.6], smooth=False), bone, "round", bias=.4)
    spike(g, wx, wy, d * 20, 4, 1.8, BONE, .4)


def legs8(g, x, y, f, mat, reach=11, n=3, h=8, w=2.4, bias=0.0):
    """Jointed legs either side of a body at (x, y), to the floor."""
    for d in (-1, 1):
        for k in range(n):
            s = math.sin(f * 2.1 + k * 2 + (d > 0)) * 1.6
            fx = x + d * (reach * (.55 + .28 * k)) + s
            g.part(g.limb([(x + d * 3, y), (x + d * (reach * (.4 + .22 * k)), y - h * (.7 - .1 * k)), (fx, 45)], [w, w * .9, .8], smooth=False), mat, "round", bias=bias - .4 * (d < 0))


def eyeball(g, x, y, r, iris, look=0.0, wide=0.0, veins="#d8606c", slit=False):
    """An eye looking right by `look` pixels."""
    g.part(g.ell(x, y, r), SCLERA, "round", bias=-.1)
    if veins:
        for a in (150, 195, 235, 110):
            P = along(x, y, a)
            g.stroke([P(r * .95, 0), P(r * .7, 1), P(r * .5, 0)], veins, 230, smooth=False)
    ix, q = x + look, r * (.56 + wide)
    g.part(g.ell(ix, y, q), iris, "round", bias=.2)
    g.part(g.ell(ix, y, q * (.2 if slit else .46), q * (.84 if slit else .46)), DARK, "flat", bias=-1.4, line=False, shadow=False)
    g.dots([(ix - q * .5, y - q * .56), (ix - q * .5 + 1, y - q * .56), (ix - q * .5, y - q * .56 + 1)], "#ffffff")


def mouth(g, x, y, w, h, teeth=4, mat=None, inside=None):
    """An open mouth full of teeth, its middle at (x, y)."""
    g.part(g.ell(x, y, w / 2, h / 2), inside or CRIMSON, "flat", bias=-1.4, shadow=False)
    for k in range(teeth):
        tx = x - w / 2 + w * (k + .7) / (teeth + .4)
        for s in (-1, 1):
            e = math.sqrt(max(0, 1 - ((tx - x) / (w / 2)) ** 2)) * h / 2
            g.part(g.poly([(tx - w / teeth * .36, y + s * e), (tx + w / teeth * .36, y + s * e), (tx, y + s * e * .24)]), mat or BONE, "flat", bias=1.4, line=False, shadow=False)


class Zoom:
    """A bigger cell drawn in 48x48 units: the same parts at `k` times the size, their outlines still a
    pixel wide, so what a god adds can be finer than a monster's. Dots keep their own size."""

    def __init__(self, g, k):
        self.raw, self.k = g, k

    def _p(self, pts):
        return [(x * self.k, y * self.k) for x, y in pts]

    def _w(self, w):
        return [q * self.k for q in w] if isinstance(w, (list, tuple)) else w * self.k

    def poly(self, pts, **kw):
        return self.raw.poly(self._p(pts), **kw)

    def limb(self, pts, widths, **kw):
        return self.raw.limb(self._p(pts), self._w(widths), **kw)

    def ell(self, cx, cy, rx, ry=None, *a):
        return self.raw.ell(cx * self.k, cy * self.k, rx * self.k, (rx if ry is None else ry) * self.k, *a)

    def ring(self, cx, cy, r, w, ry=None, **kw):
        return self.raw.ring(cx * self.k, cy * self.k, r * self.k, w * self.k, ry=(r if ry is None else ry) * self.k, **kw)

    def part(self, shape, mat, form="round", bevel=None, **kw):
        if bevel is not None:
            kw["bevel"] = bevel * self.k
        return self.raw.part(shape, mat, form, **kw)

    def crease(self, pts, by=-1, **kw):
        return self.raw.crease(self._p(pts), by, **kw)

    def stroke(self, pts, *a, **kw):
        return self.raw.stroke(self._p(pts), *a, **kw)

    def px(self, x, y, *a):
        return self.raw.px(round(x * self.k), round(y * self.k), *a)

    def dots(self, pts, *a):
        x0, y0 = pts[0]
        return self.raw.dots([(round(x0 * self.k) + x - x0, round(y0 * self.k) + y - y0) for x, y in pts], *a)

    def halo(self, x, y, r, *a):
        return self.raw.halo(x * self.k, y * self.k, r * self.k, *a)

    def shadow_on_floor(self, cx, cy, rx, ry, *a):
        return self.raw.shadow_on_floor(cx * self.k, cy * self.k, rx * self.k, ry * self.k, *a)

    def image(self):
        return self.raw.image()


def big(wide=False):
    """An 80x80 cell, drawn in 48x48 units: twice as wide for a strike that reaches."""
    return Zoom(Figure(160 if wide else 80, 80), 5 / 3)
