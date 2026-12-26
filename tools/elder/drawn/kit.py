"""What the Elder bosses share: the realm's parts (tools/realm2/drawn/kit.py) and what a Necromantic Relic
does to a boss. A boss is a function of its pose p (0 standing, 1 and 2 its steps, 3 striking), whether it's
`dead` (its Necromantic form: raised, soul-fire where its life was) and, for those that change as they fight,
its state. All are 80x80 cells drawn in 48x48 units; a strike is twice as wide."""
import math

from crucible.forge import Figure, ramp
from realm2.drawn.kit import *  # noqa: F401,F403
from realm2.drawn.kit import DARK, Man, Zoom, along, spike
from realm2.drawn.lands2 import skull  # noqa: F401

SOUL = ramp("#064032", "#0c7458", "#1cbc8c", "#5cf0b8", "#c0ffe4", "#ffffff")
ROT = ramp("#0c1612", "#2a3e34", "#4a6654", "#78967c", "#acc6a2", "#e4f4d4")
SHROUD = ramp("#05070b", "#121820", "#232c36", "#3a4854", "#5e727c", "#9ab4b8")
OLDBONE = ramp("#1a1e1a", "#5a6250", "#929a80", "#c2caac", "#eaf0d4", "#ffffff")
VERD = ramp("#06141a", "#1a3a40", "#34666a", "#5a9a94", "#98d0bc", "#e0fff0")
ASH = ramp("#08080a", "#1e2024", "#36393e", "#54585c", "#7c8280", "#b8c4b8")
SOULEYE, SOULLIGHT = "#5cf0b8", "#d8fff0"


class Look(Zoom):
    """A cell whose materials are changed for the dead's: swap maps a living material to its own."""

    def __init__(self, wide=False, swap=None):
        super().__init__(Figure(160 if wide else 80, 80), 5 / 3)
        self.swap = {id(a): b for a, b in (swap or ())}

    def part(self, shape, mat, form="round", bevel=None, **kw):
        return super().part(shape, self.swap.get(id(mat), mat), form, bevel, **kw)


class Mini:
    """A part of a cell drawn `k` times its size about a point: a mask or a head made to fit."""

    def __init__(self, g, x, y, k):
        self.g, self.x, self.y, self.k = g, x, y, k

    def _q(self, x, y):
        return self.x + (x - self.x) * self.k, self.y + (y - self.y) * self.k

    def _p(self, pts):
        return [self._q(*q) for q in pts]

    def _w(self, w):
        return [q * self.k for q in w] if isinstance(w, (list, tuple)) else w * self.k

    def poly(self, pts, **kw):
        return self.g.poly(self._p(pts), **kw)

    def limb(self, pts, widths, **kw):
        return self.g.limb(self._p(pts), self._w(widths), **kw)

    def ell(self, cx, cy, rx, ry=None, *a):
        return self.g.ell(*self._q(cx, cy), rx * self.k, (rx if ry is None else ry) * self.k, *a)

    def ring(self, cx, cy, r, w, ry=None, **kw):
        return self.g.ring(*self._q(cx, cy), r * self.k, w * self.k, ry=(r if ry is None else ry) * self.k, **kw)

    def part(self, shape, mat, form="round", bevel=None, **kw):
        return self.g.part(shape, mat, form, None if bevel is None else bevel * self.k, **kw)

    def crease(self, pts, by=-1, **kw):
        return self.g.crease(self._p(pts), by, **kw)

    def stroke(self, pts, *a, **kw):
        return self.g.stroke(self._p(pts), *a, **kw)

    def px(self, x, y, *a):
        return self.g.px(*self._q(x, y), *a)

    def dots(self, pts, *a):
        (x0, y0), q = pts[0], self._q(*pts[0])
        return self.g.dots([(q[0] + x - x0, q[1] + y - y0) for x, y in pts], *a)


def soulfire(g, x, y, h, w, f, n=3, lean=0.0, bias=0.0):
    """Tongues of soul-fire standing on (x, y)."""
    for k in range(n):
        d = (k - (n - 1) / 2) * w / n
        hh = h * (.68 + .32 * math.sin(f * 2.09 + k * 2.3)) * (1.1 - abs(d) / w)
        q = w / n * .72
        g.part(g.poly([(x + d - q, y), (x + d - q * .9, y - hh * .4), (x + d + lean + math.sin(f * 2 + k) * 1.3, y - hh), (x + d + q * .9, y - hh * .36), (x + d + q, y)], smooth=True), SOUL, "round", bias=bias - .5 + (k % 2) * .6, line=False, shadow=False)
    g.part(g.poly([(x - w * .26, y), (x - w * .16, y - h * .3), (x + lean * .5, y - h * .54), (x + w * .16, y - h * .3), (x + w * .26, y)], smooth=True), SOUL, "round", bias=bias + 1.4, line=False, shadow=False)


def crack(g, pts, core=SOULLIGHT, glow=SOULEYE):
    """A split the soul-fire shows through."""
    g.stroke([(x + .6, y) for x, y in pts], glow, 200, smooth=False)
    g.stroke(pts, core, smooth=False)


def skullhead(g, x, y, r, mat=OLDBONE, eye=SOULEYE, open=0.0, teeth=4):
    """A skull looking right, a soul in each socket; `open` drops the jaw."""
    if open:
        g.part(g.poly([(x - r * .3, y + r * .4), (x + r * .9, y + r * .5), (x + r * .8, y + r * .9 + open), (x - r * .2, y + r * .9 + open)]), DARK, "flat", bias=-1.4)
    g.part(g.poly([(x - r * .5, y + r * .5 + open), (x + r * .9, y + r * .62 + open), (x + r * .76, y + r * 1.2 + open), (x - r * .1, y + r * 1.22 + open), (x - r * .66, y + r * .7 + open * .4)]), mat, "bevel", bevel=1.2, bias=-.2)
    g.part(g.poly([(x - r, y - r * .1), (x - r * .8, y - r * .74), (x - r * .1, y - r), (x + r * .66, y - r * .8), (x + r, y - r * .2), (x + r * .94, y + r * .44), (x + r * .84, y + r * .82), (x - r * .24, y + r * .8), (x - r * .5, y + r * .46), (x - r * .9, y + r * .36)], smooth=False), mat, "round", bias=.4, gain=1.1)
    for dx, w in ((-.1, .34), (.62, .27)):
        g.part(g.ell(x + r * dx, y + r * .04, r * w, r * .34), DARK, "flat", bias=-1.4, line=False, shadow=False)
        g.dots([(x + r * dx, y + r * .04), (x + r * dx + 1, y + r * .04), (x + r * dx, y + r * .04 + 1), (x + r * dx + 1, y + r * .04 + 1)], eye)
        g.px(x + r * dx, y + r * .04, SOULLIGHT)
    g.stroke([(x + r * .34, y + r * .34), (x + r * .34, y + r * .5)], "#101410", smooth=False)
    for k in range(teeth):
        tx = x - r * .1 + k * r * .86 / teeth
        g.stroke([(tx, y + r * .62), (tx, y + r * .8)], "#2c342a", smooth=False)


def ribs(g, x, y, w, h, n=4, mat=OLDBONE, glow=True):
    """An open chest: a dark hollow with a soul in it, ribs across."""
    g.part(g.ell(x, y, w * .56, h * .56), DARK, "flat", bias=-1.4)
    if glow:
        g.part(g.ell(x, y, w * .26, h * .3), SOUL, "round", bias=.8, line=False, shadow=False)
    g.part(g.limb([(x, y - h * .54), (x, y + h * .5)], w * .14, smooth=False), mat, "round", bias=.1)
    for k in range(n):
        yy = y - h * .42 + k * h * .84 / max(1, n - 1)
        q = w * (.54 - .05 * abs(k - 1))
        for d in (-1, 1):
            g.part(g.limb([(x, yy - .6), (x + d * q * .7, yy - 1.2), (x + d * q, yy + 1.4)], [1.5, 1.6, 1.0]), mat, "round", bias=.4)


def rags(g, pts, mat, depth=4.0, n=5, bias=0.0, bevel=3.0):
    """A cloth hanging from its first two points' line to a torn hem between the last two."""
    (ax, ay), (bx, by), (cx, cy), (dx, dy) = pts
    low = []
    for i in range(2 * n + 1):
        t = i / (2 * n)
        low.append((cx + (dx - cx) * t, cy + (dy - cy) * t - (depth if i % 2 else 0) * (.6 + .4 * math.sin(i * 2.7))))
    g.part(g.poly([(ax, ay), (bx, by)] + low), mat, "bevel", bevel=bevel, bias=bias)


def chain(g, pts, mat, step=2.6, r=1.3):
    """Links along a line."""
    (x0, y0) = pts[0]
    for (x1, y1) in pts[1:]:
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / step))
        for i in range(n):
            g.part(g.ell(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n, r, r * (.6 if i % 2 else 1)), mat, "round", bias=.3)
        x0, y0 = x1, y1
