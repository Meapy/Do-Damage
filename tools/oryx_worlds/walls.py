"""The walls of Oryx's Sanctuary, Inferno and Elysium: columns two storeys high (the model "Candy Col Whole"), so a
side is 16 by 32 and a top 16 by 16. The same in all three, in each one's stone: heavy courses under a cornice, a
niche, a fluted pilaster, a free column, the bars of a gate, and in the Elysium the eye its rays come from. The tops
are much darker than the floors, so that it's plain where nobody can walk.

WALLS: a wall's name -> (paint(seed) -> its side, how many of it there are, its top's colours)."""
import math

import numpy as np

from elder.drawn.ground import BLACK, WHITE, Floor, c, calm, mix, ramp
from elder.drawn.walls import SOFT

from .floors import tri

W, H = 16, 32
yy, xx = np.mgrid[0:H, 0:W]
LOOKS = {
    # stone, trim (the cornice and what's set in it), what's deep in a niche, a light in there, embers in the joints
    "O3": dict(stone=tri("#2b4069", "#0a1126", "#4c6796"), trim=tri("#4d6793", "#1b2948", "#8ca6d0"), deep=c("#070b1c"), light=c("#5a48d8"),
               metal=tri("#3a4c72", "#0c1228", "#7288b4"), embers=None, top=tri("#22314f", "#080d1c", "#3d5379"), seed=11),
    "O4": dict(stone=tri("#472a24", "#140807", "#74473a"), trim=tri("#5c3a30", "#220f0c", "#a06a4c"), deep=c("#140403"), light=c("#f0701c"),
               metal=tri("#41343a", "#120b0e", "#80686a"), embers=(c("#ffb040"), c("#d8440e")), top=tri("#3a211d", "#0e0605", "#5c372d"), seed=23),
    "O5": dict(stone=tri("#ced3e6", "#8a92b6", "#f0f3fc"), trim=tri("#d8a63e", "#8c5c18", "#ffe694"), deep=c("#2a3c88"), light=c("#78c8f4"),
               metal=tri("#d8a63e", "#7c5014", "#fff0ac"), embers=None, top=tri("#8d95b8", "#4c5478", "#b4bcd8"), seed=37),
}


def rgb_of(q, lv):
    r = np.array(ramp(*q), float)
    lv = np.clip(lv, 0, 5.999)
    i = lv.astype(int)
    return r[i] * (1 - (lv - i))[..., None] + r[i + 1] * (lv - i)[..., None]


class Side(Floor):
    """A side being drawn: `L` its levels, `rgb` once baked."""

    def __init__(self, look, seed):
        super().__init__(1, 2, look["stone"], look["seed"] * 100 + seed)
        self.look, self.rng = look, np.random.default_rng(look["seed"] * 100 + seed)

    def courses(self, y0=5, y1=28, high=6):
        off = int(self.rng.integers(0, 8))
        for n, y in enumerate(range(y0, y1, high)):
            off += 7 + int(self.rng.integers(0, 3))
            for x0, w in ((off, 9), (off + 9, 7)):
                t = (self.rng.random() - .5) * 1.5
                for j in range(min(high, y1 - y)):
                    for i in range(w):
                        q = 3.2 + t + (1.4 if j == 1 else 0) + (.8 if i == 1 else 0) - (1.2 if j == high - 1 else 0) - (.9 if i == w - 1 else 0) + (self.rng.random() - .5) * .7
                        edge = i == 0 or j == 0
                        self.L[y + j, (x0 + i) % W] = .1 if edge else q
                        self.joint[y + j, (x0 + i) % W] = edge
        self.L -= np.clip(yy - 8, 0, 99) * .028          # darker toward the floor

    def trim(self, y, levels):
        for k, lv in enumerate(levels):
            self.rgb[y + k] = rgb_of(self.look["trim"], np.full(W, lv) + (self.rng.random(W) - .5) * .4)

    def finish(self, studs=True):
        """The cornice along the top and the foot it stands on."""
        self.trim(0, (5.6, 4.6, 3.2, 1.8))
        self.rgb[4] = self.rgb[4] * .4
        if studs:
            for x in (3, 11):
                self.rgb[2, x], self.rgb[2, x + 1] = rgb_of(self.look["trim"], np.array([5.8, 1.0]))
        self.rgb[27] = self.rgb[27] * .5
        for k, lv in enumerate((4.6, 3.4, 2.6, 1.4)):
            self.rgb[28 + k] = rgb_of(self.look["stone"], np.full(W, lv) + (self.rng.random(W) - .5) * .5)

    def out(self):
        self.rgb = calm(self.rgb, SOFT)
        return self.image()


def wall(look):
    def paint(seed):
        s = Side(look, seed)
        s.courses()
        if seed % 3 == 1:
            x = 3 + int(s.rng.integers(0, 9))        # a crack
            for y in range(6, 6 + int(s.rng.integers(8, 16))):
                s.L[y, x % W] = .2
                s.L[y, (x + 1) % W] += .8
                x += int(s.rng.integers(-1, 2))
        s.bake()
        if look["embers"]:
            v = s.rng.random((8, 4)).repeat(4, 0).repeat(4, 1)
            m = s.joint & (v > .62) & (yy > 5) & (yy < 27)
            s.shine(m, *look["embers"], 2.6, .34)
        s.finish()
        return s.out()
    return paint


def niche(look, eye=False):
    """A tall arch cut into the wall, a light far back in it."""
    def paint(seed):
        s = Side(look, seed)
        s.courses()
        s.bake()
        d = np.where(yy < 13, np.hypot((xx - 7.5) / 5.6, (yy - 13) / 6.4), abs(xx - 7.5) / 5.6)
        on = (yy >= 6) & (yy < 27)
        frame, hole = on & (d <= 1.12), on & (d <= .82)
        s.lay(frame & ~hole, look["trim"][0])
        s.lay(frame & ~hole & (xx < 8), look["trim"][2], .65)
        s.lay(frame & ~hole & (xx > 8), look["trim"][1], .45)
        s.lay(on & (d > 1.12) & (d < 1.3), BLACK, .3)
        s.lay(hole, look["deep"])
        g = np.clip(1 - np.hypot((xx - 7.5) / 5, (yy - 17) / 9), 0, 1)
        s.lay(hole, look["light"], np.round(g * .42 * 6) / 6)
        s.lay(hole & (xx < 5), BLACK, .3)
        for x in (7, 8):                              # the keystone
            for y in (5, 6, 7):
                s.rgb[y, x] = look["trim"][2] if x == 7 else look["trim"][0]
        s.lay((yy >= 25) & (yy < 27) & (abs(xx - 7.5) < 7), look["trim"][0])
        s.lay((yy == 25) & (abs(xx - 7.5) < 7), look["trim"][2], .7)
        if eye:
            gold, hot = look["trim"], c("#fff8d8")
            for y in range(H):
                for x in range(W):
                    u, v = (x - 7.5) / 6.2, (y - 15.5) / 4.6
                    lid = 1 - abs(u) ** 1.6
                    if abs(u) <= 1 and abs(v) <= lid:
                        s.rgb[y, x] = hot if abs(v) < lid - .3 else gold[2] if v < 0 else gold[0]
                        r = math.hypot((x - 7.5), (y - 15.5) * .95)
                        if r < 3.2:
                            s.rgb[y, x] = c("#1c4c9c") if r > 2.4 else c("#58c4f4")
                        if abs(x - 7.5) < 1 and abs(y - 15.5) < 3:
                            s.rgb[y, x] = c("#0c1230")
            s.rgb[14, 9] = WHITE
            for k, (x, y) in enumerate(((7.5, 9), (3, 10), (12, 10), (7.5, 22), (4, 21), (11, 21))):
                for t in range(2 if k in (0, 3) else 1):
                    s.rgb[int(y + t), int(x)] = gold[2]
        s.finish()
        return s.out()
    return paint


ROUND = np.array([-1.7, .4, 1.5, 1.9, 1.3, .7, .1, -.5, -1.1, -1.8])


def shaft(s, look, x0, y0, y1, colours, flutes=True, core=None):
    """A round column between two rows, lit from the left."""
    n = 16 - 2 * x0
    cur = np.interp(np.linspace(0, 9, n), np.arange(10), ROUND)
    for i in range(n):
        q = 3.1 + cur[i] + (s.rng.random(y1 - y0) - .5) * .35
        if flutes and i % 2 and 0 < i < n - 1:
            q = q - .75
        s.rgb[y0:y1, x0 + i] = rgb_of(colours, q)


def ring(s, x0, y, colours, high=2):
    n = 16 - 2 * x0
    cur = np.interp(np.linspace(0, 9, n), np.arange(10), ROUND) * .7
    for j in range(high):
        s.rgb[y + j, x0:16 - x0] = rgb_of(colours, 3.7 - j * 1.2 + cur)


def pilaster(look):
    def paint(seed):
        s = Side(look, seed)
        s.courses()
        s.bake()
        s.lay((abs(xx - 7.5) > 5) & (abs(xx - 7.5) < 7) & (yy > 4), BLACK, .38)
        shaft(s, look, 3, 5, 28, look["stone"])
        s.finish(False)
        ring(s, 2, 5, look["trim"], 3)
        ring(s, 3, 9, look["trim"], 1)
        ring(s, 2, 25, look["trim"], 3)
        return s.out()
    return paint


def column(look):
    """One that stands alone: a base, a shaft and a capital the whole width of its square, a band round it."""
    def paint(seed):
        s = Side(look, seed)
        s.bake()
        shaft(s, look, 0, 4, 28, look["stone"])
        ring(s, 0, 15, look["trim"], 1)
        ring(s, 0, 17, look["trim"], 1)
        s.rgb[16] = np.array(look["light"], float) * .55 + s.rgb[16] * .45
        for x in (3, 8, 13):
            s.rgb[16, x] = mix(look["light"], WHITE, .4)
        s.finish(False)
        ring(s, 0, 4, look["trim"], 2)
        return s.out()
    return paint


def gate(look):
    """Bars with spikes to them, nothing between."""
    def paint(seed):
        s = Side(look, seed)
        s.bake()
        out = np.zeros((H, W, 4), np.uint8)

        def put(x, y, lv):
            if 0 <= y < H:
                out[y, x % W, :3] = rgb_of(look["metal"], np.array([lv]))[0].round()
                out[y, x % W, 3] = 255
        for x in (1, 5, 9, 13):
            for y in range(0, 30):
                put(x, y, 4.8), put(x + 1, y, 2.2)
            put(x, 30, 3.6), put(x + 1, 30, 1.6), put(x, 31, 2.4)
        for y in (6, 15, 24):
            for x in range(W):
                put(x, y, 5.0), put(x, y + 1, 3.0), put(x, y + 2, 1.2)
            for x in (1, 5, 9, 13):
                put(x, y, 6), put(x + 1, y + 1, 1.4)
        for x in range(W):
            for y, lv in enumerate((5.6, 4.4, 3.0, 1.4)):
                put(x, y, lv)
        return out
    return paint


def top(look, k):
    """What's seen of it from above: a capstone, plain, cracked or in two, edged in the cornice's stone."""
    f = Floor(1, 1, look["top"], look["seed"] * 7 + k)
    rng = np.random.default_rng(look["seed"] * 7 + k)
    y, x = np.mgrid[0:16, 0:16]
    d = np.minimum(np.minimum(x, 15 - x), np.minimum(y, 15 - y))
    lit_ = x + y < 15
    f.L = 2.9 + (rng.random() - .5) * .5 + (rng.random((16, 16)) - .5) * .7 - (x + y) * .02
    f.L[d == 0] = np.where(lit_[d == 0], 5.0, 1.4)
    f.L[d == 3] = np.where(lit_[d == 3], 1.5, 3.9)
    f.L[(d > 0) & (d < 3)] += .35
    if k == 1:
        a = 6 + int(rng.integers(0, 4))
        for j in range(4, 13):
            f.L[j, a], f.L[j, a + 1] = .8, 4.0
            a = min(11, max(4, a + int(rng.integers(-1, 2))))
    if k == 2:
        f.L[4:12, 7], f.L[4:12, 8] = .9, 4.0
    f.bake()
    f.rgb = calm(f.rgb, SOFT)
    return f.image()


def cell(paint, look, seed, k):
    """The model's picture, 32 by 32: the side on its left, foot up, and the top, twice, on its right."""
    out = np.zeros((32, 32, 4), np.uint8)
    out[:, :16] = paint(seed)[::-1]
    out[:16, 16:] = out[16:, 16:] = top(look, k % 3)
    return out


WALLS = {}
for _o, _l in LOOKS.items():
    WALLS[_o + " Wall 1"] = (wall(_l), _l, 6)
    WALLS[_o + " Wall Arch 1"] = (niche(_l), _l, 2)
    WALLS[_o + " Wall Arch 2"] = (pilaster(_l), _l, 2)
    WALLS[_o + " Wall Column 1"] = (column(_l), _l, 1)
    WALLS[_o + (" Holy Gate" if _o == "O5" else " Wall Gate")] = (gate(_l), _l, 1)
WALLS["O5 Wall Eye"] = (niche(LOOKS["O5"], True), LOOKS["O5"], 1)


def cells(name):
    paint, look, n = WALLS[name]
    return [cell(paint, look, 3 + 5 * k, k) for k in range(n)]
