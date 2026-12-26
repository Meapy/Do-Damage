"""What makes each of the Elder dungeons' smaller monsters, traps and things an Elder's: the lights, fires and
strikes put on its own 8x8 or 16x16 picture (lift.py). `WHAT` names each one's steps; one that isn't named
there takes the steps of the one whose picture it wears. The stock game gives many of them a single still
picture: those are walked, floated, hopped or flapped from it (`bend`)."""
import math

from PIL import Image

from . import bosses
from .lift import (BLOOD, CELL, CLEAR, FIRE, FROST, GHOST, GOLD, LEAF, OX, OY, SAND, SMOKE, SOUL, STAR, STEEL, VENOM, VOID,
                   WATER, Frame, mix)

HEXES = bosses.HEXES
CONFETTI = bosses.CONFETTI
STONE = bosses.STONE
WHITE = ("#ffffff", "#ffffff", "#f0f4ff", "#c8d0e8", "#98a0c0")
IRON = ("#e0e4f0", "#9ca2b4", "#5c6070", "#343644", "#181822")
BOLT = ("#ffffff", "#fff8a0", "#ffd820", "#f09010", "#a04808")
INK = ("#8088a8", "#484c68", "#26283c", "#14141f", "#08080e")
MUD = ("#e8d090", "#b89048", "#80602c", "#543c1c", "#30200e")
PINK = ("#ffffff", "#ffd0f0", "#ff80d0", "#c83cb0", "#701c80")
AQUA = ("#ffffff", "#c0fff4", "#50f0dc", "#10b0a8", "#0a6878")
SNOW = ("#ffffff", "#f0faff", "#ccecff", "#94c4ec", "#6090c8")
AZURE = ("#ffffff", "#c0dcff", "#60a0ff", "#2458e0", "#102c90")


# ---- how a still picture moves: where each pixel of the finer picture, `w` by `h`, comes from in a pose

def legs(x, y, p, w, h, lo):
    foot = y >= h - 3
    if p == 1:
        return 0, -1 if not foot or x < w / 2 else 0
    if p == 2:
        return 0, -1 if not foot or x >= w / 2 else 0
    if p == 3:
        return (-1 if y < h * .7 else 0), 0
    if p == 4:
        return (2 if y < h * .5 else 1 if y < h * .8 else 0), 0
    return 0, 0


def floats(x, y, p, w, h, lo):
    d = max(0, y - h * .6) / (h * .4)
    return round(math.sin(y * .8 + p * 2.1) * 1.2 * d) + (0, 0, 0, -1, 2)[p], (0, -1, -2, -1, -1)[p]


def hops(x, y, p, w, h, lo):
    k = (0, .16, -.16, .2, -.1)[p]
    return (2 if p == 4 else 0), round((h - y) * k)


def flaps(x, y, p, w, h, lo):
    k = abs(x + .5 - w / 2) / (w / 2)
    return (2 if p == 4 else 0), round((0, -3.4, 3, -3.4, 2)[p] * max(0, k - .25)) + (0, 1, -1, 0, 0)[p]


def slithers(x, y, p, w, h, lo):
    d = 1 - y / h
    return round(math.sin(y * .55 + (0, 2.1, 4.2, 1, 0)[p]) * 1.1) + round((0, 0, 0, -1, 4)[p] * d), 0


def crawls(x, y, p, w, h, lo):
    if y >= lo:
        return (2 if p == 4 else 0), -1 if p in (1, 2) and (x // 2 + p) % 2 else 0
    return (0, 0, 0, -1, 2)[p], (0, 0, -1, 1, 0)[p]


def pulses(x, y, p, w, h, lo):
    return 0, 0


MOVES = {"legs": legs, "floats": floats, "hops": hops, "flaps": flaps, "slithers": slithers, "crawls": crawls, "pulses": pulses}


class Small(Frame):
    """A pose of a smaller monster. `move` names how it's bent from its one picture, or is None when the pose
    is its own. `n` is the side of its own picture: 8 or 16."""

    def __init__(self, src, p=0, move=None, n=8, dark=False, salt=0):
        self.move, self.n, self.pose = move, n, p
        self.rows = None
        super().__init__(src, p, dark=dark, salt=salt)
        self.k = 1 if n == 8 else 1.55
        b = self.body.getbbox() or (OX, OY, OX + 32, CELL)
        self.l, self.t, self.r, self.b = b
        self.mx, self.my = (b[0] + b[2]) / 2, (b[1] + b[3]) / 2

    def _off(self, x, y):
        """In the picture itself, not the cell it's padded to."""
        x0, y0 = (0, 0) if self.n == 16 else (8, 16)
        s = 2 * self.n
        return MOVES[self.move](x - x0, y - y0, self.pose, s, s, s * .6)

    def bent(self, im):
        if not self.move or not self.pose:
            return im
        s, out = im.load(), Image.new("RGBA", im.size, CLEAR)
        d = out.load()
        for y in range(im.height):
            for x in range(im.width):
                i, j = self._off(x, y)
                if 0 <= x - i < im.width and 0 <= y - j < im.height:
                    d[x, y] = s[x - i, y - j]
        return out

    def pts(self, *hexes, tol=10):
        q = super().pts(*hexes, tol=tol)
        if self.rows is None or not q:
            return q
        top = self.src.getbbox()[1]
        return [(x, y) for x, y in q if self.rows[0] <= y - top <= self.rows[1]]

    def at(self, x, y):
        i, j = self._off(2 * x, 2 * y) if self.move and self.pose else (0, 0)
        return OX + 2 * x + i, OY + 2 * y + j


# ---- the steps

def eyes(f, hexes, ramp, trail=0, light=.4, rows=None):
    """`rows`: only where they lie this far under the top of it, for a colour it has elsewhere too."""
    f.rows = rows
    f.eyes(*hexes, ramp=ramp, tol=6, trail=trail, light=light * (.7 if f.n == 8 else 1), r=2 if f.n == 8 else 4)
    f.rows = None


def spots(f, places, ramp):
    """Eyes where its picture has no colour of their own for them."""
    for x, y in places:
        cx, cy = f.at(x + 4 * (f.n == 8), y + 8 * (f.n == 8))
        f.pool(cx, cy, 2 * f.k, ramp[2], .35)
        for i, j, c in ((0, 0, 0), (1, 0, 1), (0, 1, 1), (1, 1, 2)):
            f.px(cx + i, cy + j, ramp[c])


MARBLE = ("72656e", "93888f", "b5adb2")


def gem(f):
    """The Colossus's pillars and stones: the gem in one lit in its own colour, brighter as it charges."""
    s = f.src.load()
    q = [(x, y) for y in range(16) for x in range(f.src.width) if s[x, y][3] and "%02x%02x%02x" % s[x, y][:3] not in MARBLE]
    if not q or f.strike and len(q) > 60:
        return
    c = max((s[a][:3] for a in q), key=lambda c: (max(c) - min(c)) * 4 + max(c))
    ramp = [mix(c, "#ffffff", .75), mix(c, "#ffffff", .4), c, mix(c, "#000000", .3), mix(c, "#000000", .55)]
    for x, y in q:
        cx, cy = f.at(x, y)
        f.pool(cx + .5, cy + .5, 3, c, .3)
    for x, y in q:
        cx, cy = f.at(x, y)
        for i, j, k in ((0, 0, 1), (1, 0, 2), (0, 1, 2), (1, 1, 3)):
            f.px(cx + i, cy + j, ramp[k])
        if f.p % 3 == 1 and (x, y) == q[0]:
            f.spark(cx, cy, 2, ramp)


def apex(f, ramp):
    f.ball(f.mx, f.t + 1, 1.5 + (f.p % 3 == 1), ramp)
    f.spark(f.mx, f.t + 1, 3 + (f.p % 3 == 1), ramp)


def glow(f, hexes, ramp, light=.3, r=None):
    f.glow(*hexes, ramp=ramp, tol=8, light=light + .1 * (f.p % 3 == 1), r=r or (2 if f.n == 8 else 3))


def fire(f, ramp, h=4, sides=1, foot=CELL, gaps=.2, lean=0.0, top=0):
    f.flames(ramp, h=h * (1 if f.n == 8 else 1.5), seed=f.salt % 97 or 1, sides=sides, foot=foot, gaps=gaps, lean=lean, top=top)


def motes(f, ramp, n=4, rise=1, on="back"):
    f.motes(round(n * (1 if f.n == 8 else 1.5)), ramp, seed=3, box=(max(1, f.l - 4), max(1, f.t - 5), min(f.w - 2, f.l + 2 * f.n + 5), 47),
            rise=rise, on=on, big=.2 if f.n == 8 else .35)


def glint(f, hexes, ramp, s=2):
    """Light catching the top of a blade, a staff's head, a jewel."""
    q = f.pts(*hexes, tol=8)
    if q and f.p in (0, 3):
        x, y = f.at(*min(q, key=lambda a: (a[1], -a[0])))
        f.spark(x, y, s + (f.p == 3), ramp)


def pool(f, hexes, ramp, r=5, light=.5):
    for x, y in [f.mid(*hexes, tol=8)] if f.mid(*hexes, tol=8) else []:
        f.pool(x, y, r * f.k, ramp[1], light + .12 * (f.p % 3 - 1))


def ring(f, ramp, r=9, n=10):
    """Lights going round it."""
    for k in range(n):
        a = (k + f.p % 3 / 3) / n * 2 * math.pi
        f.px(f.mx + r * f.k * math.cos(a), f.my + r * f.k * .8 * math.sin(a), ramp[k % 3], "back" if math.sin(a) < 0 else "front")


def core(f, ramp, r=2.2, dx=0, dy=0):
    """A light in the middle of it, swelling and sinking."""
    s = r * f.k * (1, 1.25, .85, 1.3, 1.4)[f.p]
    f.pool(f.mx + dx, f.my + dy, s * 2.2, ramp[2], .5)
    f.ball(f.mx + dx, f.my + dy, s, ramp)


def sheen(f, ramp, s=2, dx=-3, dy=-3):
    if f.p != 2:
        f.spark(f.mx + dx * f.k, f.my + dy * f.k, s + (f.p == 1), ramp)


def strike(f, kind, ramp, size=1.0, dy=0, two=None):
    """Its strike, from the edge of its body out into the next cell."""
    if not f.strike:
        return
    s = f.k * size
    x, y = f.r, f.my + 1 + dy
    room = f.w - 2 - x
    if kind == "slash":
        f.arc(x - 11 * s, y, 18 * s, 6 * s, -56, 50, ramp, squash=.85)
        if two:
            f.arc(x - 12 * s, y, 14 * s, 2.4 * s, -44, 40, two, squash=.85)
    elif kind == "claws":
        for k in (-1, 0, 1):
            f.arc(x - 9 * s + (k + 1) * 4 * s, y + k, 12 * s, 2.6 * s, -48, 44, ramp, squash=.8)
    elif kind == "bolt":
        f.trailed(x + 11 * s, y, 3 * s, ramp, 11 * s, seed=2)
        f.spark(x + 16 * s, y - 4 * s, 1, ramp)
        f.px(x + 9 * s, y + 5 * s, ramp[1])
    elif kind == "skull":
        f.trailed(x + 12 * s, y, max(3.6, 3.2 * s), ramp, 12 * s, seed=2, skull=True)
    elif kind == "three":
        for k in (-1, 0, 1):
            f.trailed(x + (12 - 3 * abs(k)) * s, y + 6 * k * s, (2.5 - .5 * abs(k)) * s, two if two and k else ramp, 8 * s, seed=k + 3)
    elif kind == "shards":
        for k, (i, j, n) in enumerate(((3, 0, 12), (1, -5, 8), (1, 5, 8))):
            f.dart(x + i * s, y + j * s, int(n * s), ramp, half=max(1, round((2 - (k > 0)) * s)))
    elif kind == "arrow":
        n = int(15 * s)
        for i in range(n):
            f.px(x + i, y, "#e0c080" if i % 5 else "#a87c40")
            if i < n * .7:
                f.px(x + i, y + (1 if i % 3 else -1), f.ramp(ramp)[2 + i % 2], "back")
        f.dart(x + n - 1, y, int(6 * s), ramp, half=2)
        for i in (0, 1, 2):
            f.px(x + i, y - 1, ramp[1])
            f.px(x + i, y + 1, ramp[2])
    elif kind == "breath":
        f.breath(x - 1, y, min(room, 22 * s), 3 * s, 12 * s, ramp, seed=f.salt % 89 + 1, taper=.5)
    elif kind == "bite":
        f.arc(x - 3 * s, y + 6 * s, 14 * s, 4 * s, -110, -18, ramp)
        f.arc(x - 3 * s, y - 6 * s, 14 * s, 4 * s, 18, 110, ramp)
        for i, n in ((2, 4), (5, 3), (8, 2)):
            for d in range(int(n * s)):
                for q in range(max(1, int(1.6 * s - d * .45))):
                    f.px(x + i * s + q, y - 6 * s + d + i * .35, "#ffffff" if not q else "#d8d0b8")
                    f.px(x + i * s + q, y + 6 * s - d - i * .35, "#f4ecd4" if not q else "#b8ac8c")
    elif kind == "gun":
        f.blast(x + 3 * s, y, 5.5 * s, FIRE, n=8, seed=4)
        f.ball(x + 15 * s, y, 2.6 * s, ramp)
        for i, j, r in ((9, -3, 1.5), (7, 4, 1.8), (11, 3, 1)):
            f.ball(x + i * s, y + j * s, r * s, SMOKE, "back")
    elif kind == "burst":
        f.blast(x + 7 * s, y, 8.5 * s, ramp, n=10, seed=3)
        if two:
            f.blast(x + 7 * s, y, 5 * s, two, n=8, seed=5)
    elif kind == "spit":
        for i, j, r in ((13, 0, 3), (6, -4, 1.8), (7, 4, 2), (2, 0, 1.4), (17, -4, 1)):
            f.ball(x + i * s, y + j * s, r * s, ramp)
    elif kind == "web":
        bosses.web(f, x - 2, y, int(20 * s))
        f.ball(x + 17 * s, y, 2.4 * s, ramp)
    elif kind == "lance":
        n = int(min(room, 21 * s))
        for i in range(n):
            r = 2.2 * s * math.sin(min(1, i / (n * .3)) * math.pi / 2) * (1 - max(0, i / n - .45) / .55)
            for j in range(-int(r + .5), int(r + .5) + 1):
                f.px(x + i, y + j, ramp[min(4, int(abs(j) / (r + .6) * 3 + i % 4 * .2))])
        for i in (6, 11, 15):
            f.px(x + i * s, y - 4 * s, ramp[1])
            f.px(x + (i - 2) * s, y + 4 * s, ramp[2])
    elif kind == "spikes":
        for i, n in ((2, 5), (6, 9), (11, 12), (16, 7)):
            top = int(n * s)
            for d in range(top):
                r = d / top * 2.2 * s
                for q in range(-int(r), int(r) + 1):
                    f.px(x + i * s + q, 47 - (top - 1 - d), ramp[1 if q < 0 else 2 if q < r * .6 else 3])
    elif kind == "zap":
        for seed, col in ((1, ramp[2]), (0, ramp[0])):
            yy = y
            for i in range(int(min(room, 22 * s))):
                yy += (1.4 if (i // 4) % 2 else -1.4) * (1 if i > 1 else 0)
                f.px(x + i, yy + seed, col)
                f.px(x + i, yy - seed, col)
        f.spark(x + min(room - 4, 22 * s), y, int(3 * s), ramp)
    elif kind == "star":
        f.spark(x + 9 * s, y, int(6 * s), ramp)
        f.spark(x + 3 * s, y - 5 * s, int(2 * s), ramp)
        f.spark(x + 16 * s, y + 5 * s, int(2 * s), ramp)
    elif kind == "party":
        rnd = f.rng(5)
        f.blast(x + 3 * s, y, 4 * s, GOLD, n=8, seed=2)
        for k in range(int(26 * s)):
            a, d = rnd.uniform(-.7, .7), rnd.uniform(4, 20) * s
            c = CONFETTI[k % 5]
            f.px(x + d * math.cos(a), y + d * math.sin(a), c)
            if k % 3 == 0:
                f.px(x + d * math.cos(a) + 1, y + d * math.sin(a), c)
    elif kind == "ram":
        f.blast(x + 3 * s, y, 6 * s, ramp, n=8, seed=6)
        for j in (-5, -1, 4):
            for i in range(int(9 * s)):
                f.px(f.l - 3 - i, y + j * s, ramp[2 + (i > 4 * s)], "back")
    elif kind == "nova":
        for r, c in ((12, 2), (11, 1), (15, 3)):
            for a in range(0, 360, 4):
                if r != 15 or a % 16 < 8:
                    f.px(f.mx + r * s * math.cos(math.radians(a)), f.my + r * s * .8 * math.sin(math.radians(a)), ramp[c], "back" if a > 180 else "front")
    else:
        raise KeyError(kind)


# ---- the table: a step is (its name, what it's given)

def E(*hexes, r=FIRE, trail=0, light=.4):
    return ("eyes", tuple("#" + h for h in hexes), r, trail, light)


def V(h, a, b, r=BLOOD, trail=0, light=.4):
    """Eyes `a` to `b` pixels under the top of its head."""
    return ("eyes", ("#" + h,), r, trail, light, (a, b))


def G(*hexes, r=GOLD, light=.3, rad=None):
    return ("glow", tuple("#" + h for h in hexes), r, light, rad)


def F(r, h=4, sides=1, foot=CELL, gaps=.2, lean=0.0, top=0):
    return ("fire", r, h, sides, foot, gaps, lean, top)


def M(r, n=4, rise=1, on="back"):
    return ("motes", r, n, rise, on)


def S(kind, r, size=1.0, dy=0, two=None):
    return ("strike", kind, r, size, dy, two)


def L(*hexes, r=STEEL, s=2):
    return ("glint", tuple("#" + h for h in hexes), r, s)


def P(*hexes, r=GOLD, rad=5, light=.5):
    return ("pool", tuple("#" + h for h in hexes), r, rad, light)


def R(r, rad=9, n=10):
    return ("ring", r, rad, n)


def C(r, rad=2.2, dx=0, dy=0):
    return ("core", r, rad, dx, dy)


def Z(r, s=2, dx=-3, dy=-3):
    return ("sheen", r, s, dx, dy)


DEMON = lambda *s: (E("dcff4f", "f9fd36", r=BOLT), F(FIRE, 3, sides=0, gaps=.45), M(FIRE, 3)) + s  # noqa: E731
LEADER = lambda eye, r, *s: (E(*eye, r=r, trail=2), M(r, 5)) + s  # noqa: E731
CULTIST = lambda r: (E("eeeeee", r=r, trail=1), M(r, 3), S("bolt", r))  # noqa: E731
SPECTRE = lambda *s: (E("1a4a6b", r=BLOOD, light=.2), F(GHOST, 3, sides=0, gaps=.4), M(GHOST, 3)) + s  # noqa: E731
SOULFIRE = lambda r: (F(r, 4, sides=1, gaps=.15), P("ffffff", r=r), M(r, 5))  # noqa: E731
ORB = lambda r: (("ring", r, 7, 8), Z(r, 3), M(r, 4))  # noqa: E731
OBELISK = (F(LEAF, 2, sides=0, gaps=.5), M(LEAF, 5))

WHAT = {
    # the Abyss
    "Imp of the Abyss": ("floats", DEMON(S("bolt", FIRE, .8))),
    "Demon of the Abyss": ("legs", DEMON(S("bolt", FIRE))),
    "Demon Warrior of the Abyss": ("legs", DEMON(S("slash", FIRE))),
    "Demon Mage of the Abyss": ("floats", DEMON(G("fdff87", r=BOLT), S("three", FIRE))),
    "Brute of the Abyss": ("legs", (E("000000", r=FIRE), F(FIRE, 3, sides=0, gaps=.4), M(SMOKE, 3), S("spikes", FIRE))),
    "Brute Warrior of the Abyss": ("legs", (E("000000", r=FIRE), F(FIRE, 3, sides=0, gaps=.4), L("9d9d9d"), S("slash", STEEL, 1.1, two=FIRE))),
    "Malphas Protector": (None, (F(FIRE, 5, gaps=.12), E("ffef61", r=WHITE, light=.1), M(FIRE, 5), S("breath", FIRE, .9))),
    "Malphas Missile": ("pulses", (F(FIRE, 5, gaps=.1), C(FIRE, 2.4), M(FIRE, 5), S("nova", FIRE, .7))),
    "Abyss Idol": ("pulses", (F(FIRE, 3, sides=1, gaps=.3), P("f7d933", r=GOLD, rad=5, light=.25), M(GOLD, 5), S("nova", FIRE))),
    "Malphas Hound": (None, (E("aa0a14", r=FIRE, trail=2), F(FIRE, 4, sides=0, gaps=.35, foot=42), M(FIRE, 4), S("breath", FIRE, .9))),
    "Red Demon of the Abyss": ("flaps", (E("14121c", r=BOLT, trail=1), F(FIRE, 4, sides=0, gaps=.35), M(FIRE, 5), S("breath", FIRE, .9))),
    "Magus of the Abyss": (None, (G("d26414", r=FIRE), M(FIRE, 5), S("three", FIRE, .85))),
    "Sorceress of the Abyss": (None, (G("ffe478", r=GOLD, light=.15), M(FIRE, 5), S("burst", FIRE, .75))),
    "Native White Demon": (None, (E("000000", r=FROST, trail=2), F(FROST, 4, sides=0, gaps=.35), M(FROST, 5), S("shards", FROST, .9))),
    # the Beach
    "Captain Pinch": (None, (L("ecce82", r=GOLD), S("claws", WATER, .9), M(WATER, 4, rise=-1))),
    "Coconut Monkey": (None, (E("0d0d12", r=GOLD, light=.2), S("bolt", MUD))),
    "Conga Dancer": (None, (G("ffa53a", "ffe45a", r=GOLD, light=.15), M(CONFETTI, 5, rise=-1), S("party", GOLD))),
    "Flaming Tiki": (None, (F(FIRE, 6, sides=0, gaps=.1, foot=34), E("0d0d12", r=FIRE), M(FIRE, 6), S("breath", FIRE, .8))),
    "Giant Beach Ball": (None, (Z(WHITE, 3), S("nova", WATER, .8))),
    "Party Crab": (None, (E("0d0d12", r=WHITE, light=0), M(CONFETTI, 4), S("claws", FIRE, .9))),
    "Sunburnt Tourist": (None, (G("f0765a", r=("#ffe0d0", "#ff9a80", "#f0765a", "#d85040", "#a03028"), light=.1), S("party", GOLD, .8))),
    "Surfing Shark": (None, (E("0d0d12", r=BLOOD, light=.2), M(WATER, 6, rise=1, on="front"), S("bite", WATER))),
    "The Big Kahuna": (None, (E("e8402c", r=BLOOD, light=.1), M(WATER, 7), S("bite", WATER, .9))),
    "Tiki Barkeep": (None, (F(FIRE, 3, sides=0, gaps=.4, foot=26), E("0d0d12", r=FIRE), S("burst", FIRE, .8))),
    # the Haunted Cemetery
    "Arena Mushroom": (None, (M(BLOOD, 4),)),
    "Arena Skeleton": (None, (E("000000", r=FROST), L("c5fefc", r=FROST), S("slash", FROST))),
    "Troll 1": (None, (E("aa2a00", r=FIRE), M(LEAF, 4, rise=-1), S("bite", LEAF, .8))),
    "Troll 2": (None, (E("541500", r=FIRE), S("bolt", MUD))),
    "Troll 3": (None, (E("ded309", r=GOLD, trail=2), M(HEXES, 6), S("three", HEXES, .8))),
    "Blue Zombie": (None, (E("d63333", r=BLOOD), M(VENOM, 3, rise=-1), S("claws", VENOM, .85))),
    "Classic Ghost": (None, (E("3d3d3d", r=SOUL, light=.15), F(SOUL, 3, gaps=.3), M(SOUL, 4), S("skull", SOUL, .8))),
    "Mini Werewolf": (None, (E("0ede76", r=VENOM, trail=1), S("claws", STEEL, .8))),
    "Werewolf": (None, (E("0ede76", r=VENOM, trail=3), F(SMOKE, 3, sides=0, gaps=.45), S("claws", BLOOD))),
    "Zombie Hulk": (None, (E("e53620", "e52920", r=BLOOD, trail=1), M(VENOM, 5, rise=-1), S("spikes", MUD))),
    "Arena Ghost 1": (None, (E("1a4a6b", r=WHITE, light=.1), F(GHOST, 3, gaps=.3), M(GHOST, 4), S("bolt", GHOST))),
    "Arena Ghost 2": (None, (E("b50000", r=BLOOD, trail=1), F(GHOST, 3, gaps=.3), M(GHOST, 4), S("bolt", GHOST))),
    "Arena Possessed Girl": (None, (E("000000", r=BLOOD), F(BLOOD, 3, gaps=.3), M(BLOOD, 5), S("nova", BLOOD, .9))),
    "Arena Statue Left": (None, (E("ff3c36", r=FIRE, trail=2), F(GOLD, 2, sides=0, gaps=.5), M(GOLD, 4), S("lance", GOLD, .8))),
    "Arena Statue Right": (None, (E("ff3739", r=BLOOD, trail=2), F(FIRE, 2, sides=0, gaps=.5), M(FIRE, 4), S("lance", FIRE, .8))),
    "Arena Blue Flame": (None, (F(FROST, 5, gaps=.12), P("128be2", r=FROST), M(FROST, 5), S("nova", FROST, .7))),
    "Arena Risen Archer": (None, (E("f2d42e", r=FIRE), M(SOUL, 3), S("arrow", SOUL))),
    "Arena Risen Brawler": (None, (E("f2d42e", r=FIRE), M(SOUL, 3), S("claws", SOUL, .8))),
    "Arena Risen Mage": (None, (E("f2d12e", r=FIRE), G("340078", r=VOID), M(VOID, 4), S("skull", VOID, .85))),
    "Arena Risen Warrior": (None, (E("f2d12e", r=FIRE), M(SOUL, 3), L("777676"), S("slash", SOUL))),
    # the Cultist Hideout
    "Argus": (None, LEADER(("b2642c",), HEXES, G("f6e5ff", "dfd8ff", r=HEXES), S("bolt", HEXES))),
    "Basaran": (None, LEADER(("b2642c",), FROST, G("d8f2ff", r=FROST, light=.2), S("shards", FROST, .9))),
    "Dirge": (None, LEADER(("1e2326",), WHITE, G("cde6f2", r=SNOW), S("bolt", SNOW))),
    "Gaius": (None, LEADER(("2b160c",), FIRE, G("ffee32", r=BOLT), S("slash", BOLT, .9, two=FIRE))),
    "Balaam": (None, (G("00f2ff", r=FROST), E("e30c21", r=BLOOD), M(VENOM, 5), S("three", VENOM, .8))),
    "Balaam 1": (None, (E("00c809", r=VENOM, trail=2), M(VENOM, 6), S("nova", VENOM))),
    "Balaam 2": (None, (G("00f2ff", r=FROST), G("cc5800", r=FIRE), M(GOLD, 5), S("spikes", MUD))),
    "Balaam 3": (None, (E("e30c21", r=BLOOD, trail=2), F(BLOOD, 3, sides=0, gaps=.4), M(BLOOD, 5), S("ram", BLOOD))),
    "Black Cultist": (None, CULTIST(SMOKE)),
    "Blue Cultist": (None, CULTIST(FROST)),
    "Green Cultist": (None, CULTIST(LEAF)),
    "Purple Cultist": (None, CULTIST(HEXES)),
    "Red Cultist": (None, CULTIST(BLOOD)),
    "White Cultist": (None, CULTIST(WHITE)),
    "Yellow Cultist": (None, CULTIST(GOLD)),
    "Fire Demon": (None, (E("ff9f19", r=FIRE), F(FIRE, 4, gaps=.2), M(FIRE, 4), S("breath", FIRE, .8))),
    "Ice Demon": (None, (E("60f2f2", r=FROST), F(FROST, 4, gaps=.2), M(FROST, 4), S("shards", FROST, .9))),
    "Lightning Demon": (None, (E("ffd819", r=BOLT), F(BOLT, 4, gaps=.3), M(BOLT, 4), S("zap", BOLT, .9))),
    "Molek": (None, (E("fff962", r=FIRE, trail=2), F(FIRE, 5, sides=0, gaps=.3, foot=40), M(FIRE, 7), S("breath", FIRE))),
    "Molek Flame": ("pulses", (F(FIRE, 4, gaps=.15), M(FIRE, 6), S("nova", FIRE, .8))),
    # the Lair of Draconis
    "NM Green Dragon Shield": (None, (Z(VENOM, 2), M(VENOM, 3))),
    "NM Altar of Draconis": ("pulses", (R(FROST, 8, 10), C(FROST, 2, dy=0), M(FROST, 6))),
    "NM Black Dragon Minion": ("legs", (E("9e2a60", r=VOID, trail=1), F(HEXES, 3, sides=0, gaps=.4), M(HEXES, 3), S("breath", HEXES, .8))),
    "NM Blue Dragon Minion": ("legs", (E("051e3f", r=FROST), M(FROST, 4), S("breath", FROST, .8))),
    "NM Green Dragon Minion": (None, (E("000000", r=VENOM), M(VENOM, 4), S("breath", VENOM, .8))),
    "NM Red Dragon Minion": ("flaps", (E("de8f80", r=FIRE), M(FIRE, 4), S("breath", FIRE, .8))),
    "NM Black Dragon Soul": ("pulses", SOULFIRE(HEXES)),
    "NM Blue Dragon Soul": ("pulses", SOULFIRE(FROST)),
    "NM Green Dragon Soul": ("pulses", SOULFIRE(VENOM)),
    "NM Red Dragon Soul": ("pulses", SOULFIRE(FIRE)),
    "LOD Abundant Shield": ("floats", (Z(LEAF, 2), M(LEAF, 5, rise=-1))),
    "LOD Azure Soul Shard": (None, (E("051e3f", r=FROST), F(FROST, 3, gaps=.3), M(FROST, 4), S("shards", FROST, .8))),
    "LOD Crimson Soul Shard": (None, (E("f98d1b", r=FIRE), F(FIRE, 3, gaps=.3), M(FIRE, 4), S("breath", FIRE, .8))),
    "LOD Obsidian Soul Shard": (None, (E("fbd0ff", r=VOID, light=.2), F(HEXES, 3, gaps=.3), M(HEXES, 4), S("bolt", HEXES))),
    "LOD Veridian Soul Shard": (None, (E("73ff2f", r=VENOM), F(VENOM, 2, gaps=.4), M(VENOM, 4), S("spit", VENOM))),
    "LOD Black Dragon Orb": ("pulses", ORB(HEXES)),
    "LOD Blue Dragon Orb": ("pulses", ORB(FROST)),
    "LOD Green Dragon Orb": ("pulses", ORB(VENOM)),
    "LOD Red Dragon Orb": ("pulses", ORB(FIRE)),
    "LOD White Dragon Orb": ("pulses", ORB(WHITE)),
    "LOD Blue Egg": (None, (Z(FROST, 2), M(FROST, 3))),
    "LOD Shade Tornado": ("slithers", (R(HEXES, 8, 9), M(HEXES, 8))),
    "lod Black Soul Flame": ("pulses", (F(HEXES, 3, gaps=.25), M(HEXES, 5))),
    "lod Blue Soul Flame": ("pulses", (F(FROST, 3, gaps=.25), M(FROST, 5))),
    "lod Green Soul Flame": ("pulses", (F(LEAF, 3, gaps=.25), M(LEAF, 5))),
    "lod Red Soul Flame": ("pulses", (F(FIRE, 3, gaps=.25), M(FIRE, 5))),
    # the Lost Halls
    "Agonized Titan": (None, (E("ab9740", r=FIRE, trail=1), G("243691", r=FROST), M(GOLD, 4), S("spikes", STONE))),
    "Champion of Oryx": (None, (E("334047", r=BLOOD, trail=2), F(BLOOD, 3, sides=0, gaps=.45), S("lance", BLOOD, .9))),
    "Colossus Pillar": (None, (("gem",),)),
    "Colossus Rock 1": (None, ()),
    "Colossus Rock 10": (None, (("gem",), M(STONE, 3, rise=-1))),
    "Commander of the Crusade": (None, (E("a22123", r=BLOOD, trail=1), F(BLOOD, 2, sides=0, gaps=.5), S("slash", IRON, 1.05, two=BLOOD))),
    "Crusade Explorer": (None, (E("a22123", r=FIRE), G("ffbf00", "ff3f00", r=FIRE, light=.5, rad=4), M(FIRE, 4), S("breath", FIRE, .8))),
    "Crusade Shipwright": (None, (E("a22123", r=BLOOD), S("slash", STEEL))),
    "Crusade Soldier": (None, (E("a22123", r=BLOOD), S("lance", STEEL, .8))),
    "Evil Spirit 1": (None, (F(PINK, 5, gaps=.15), P("f7e26b", r=PINK), M(PINK, 5), S("skull", PINK, .85))),
    "Golem of Anger": (None, (E("561118", r=FIRE), F(FIRE, 4, sides=0, gaps=.3), M(FIRE, 5), S("breath", FIRE, .85))),
    "Golem of Fear": (None, (E("bf1633", r=BLOOD, trail=2), F(HEXES, 3, sides=1, gaps=.35), M(HEXES, 4), S("claws", VOID, .9))),
    "Golem of Sorrow": (None, (G("99a5bf", r=SNOW), F(FROST, 2, sides=0, gaps=.45), M(WATER, 6, rise=-1), S("shards", SNOW, .9))),
    "Grenade Trap": (None, (G("ff3f4f", "e52d3d", r=BLOOD, light=.6, rad=4),)),
    "Grotto Bat": (None, (E("a22123", r=BLOOD, trail=1), S("bite", BLOOD, .8))),
    "Grotto Blob": (None, (Z(VENOM, 2, dx=-3, dy=-4), M(VENOM, 4), S("spit", VENOM, .9))),
    "Grotto Rat": (None, (E("000000", r=BLOOD), S("bite", STEEL, .8))),
    "Grotto Slime": (None, (M(VENOM, 4), S("spit", VENOM))),
    "Marble Core 1": (None, (C(GOLD, 2.4), R(GOLD, 9, 10), M(GOLD, 4), S("nova", GOLD, .8))),
    "Marble Defender": (None, (V("3f4754", 3, 3, BOLT, 1), M(GOLD, 4), S("slash", GOLD, .95))),
    "Oryx Admiral": (None, (E("ffffff", r=FIRE), S("slash", STEEL, 1.05, two=FIRE))),
    "Oryx Armorbearer": (None, (V("a22123", 1, 2, BLOOD, 1), F(BLOOD, 2, sides=0, gaps=.5), S("slash", STEEL, 1.05, two=BLOOD))),
    "Oryx Swordsman": (None, (E("a22123", r=BLOOD, trail=1), F(BLOOD, 2, sides=0, gaps=.5), S("lance", STEEL, .9))),
    "Pot 1": (None, (Z(WHITE, 1, dx=-2, dy=-2),)),
    "Spectral Sentry E": (None, (F(SOUL, 3, gaps=.35), M(SOUL, 6), S("slash", SOUL, .9))),
    "Tormented Golem": (None, (V("141008", 2, 2, FIRE, 1), M(FIRE, 5), S("spikes", MUD))),
    # the Ice Cave
    "Big Yeti": (None, (E("d5ed20", r=VENOM, trail=2), M(SNOW, 6, rise=-1), S("claws", FROST))),
    "CC": (None, (F(HEXES, 3, sides=0, gaps=.35), M(HEXES, 6), S("burst", HEXES, .8))),
    "Mini Yeti": (None, (E("d5ed20", r=VENOM), M(SNOW, 4, rise=-1), S("bolt", SNOW))),
    "Snow Bat": (None, (M(FROST, 4, rise=-1), S("shards", FROST, .7))),
    "Snow Bat Mama": (None, (M(FROST, 6, rise=-1), S("shards", FROST, .9))),
    "ic CreepyTime": (None, (G("adc200", "bdff00", r=VENOM), E("812530", r=BLOOD, light=.3), M(SNOW, 5, rise=-1), S("spit", VENOM, .8))),
    "ic Whirlwind": (None, (R(FROST, 9, 9), M(SNOW, 7), S("nova", FROST, .7))),
    # the Forbidden Jungle
    "Boss Totem": (None, (V("5b5181", 2, 3, FIRE), M(LEAF, 5), S("nova", LEAF))),
    "Totem Spirit": (None, (E("ee0000", r=BLOOD, trail=2), F(SOUL, 3, gaps=.3), M(SOUL, 4), S("skull", SOUL, .85))),
    "Great Temple Snake": (None, (E("000000", r=VENOM), S("bite", VENOM, .85))),
    "Great Snake Egg": ("pulses", (Z(FIRE, 2), M(FIRE, 3))),
    "Great Coil Snake": (None, (E("dda22e", r=VENOM), M(FIRE, 4), S("bite", VENOM, .85))),
    "Basilisk": (None, (G("fd7745", "fd1e0d", r=FIRE), M(VENOM, 5), S("breath", VENOM, .85))),
    "Basilisk Baby": (None, (E("ffef61", r=GOLD), M(VENOM, 3), S("spit", VENOM, .85))),
    "Jungle Fire": ("pulses", (F(FIRE, 3, gaps=.2), M(FIRE, 6))),
    "Jungle Plant Solid": (None, (M(LEAF, 3),)),
    "Jungle Totem": (None, (E("fc001a", r=BLOOD, trail=1), G("bbbbbb", r=WHITE, light=0), M(FIRE, 5), S("three", FIRE, .8))),
    "Mask Hunter": (None, (E("ff2020", r=BLOOD, trail=1), L("e6e6e6"), S("arrow", VENOM))),
    "Mask Shaman": (None, (G("e69100", "e02b17", "f25241", r=FIRE, light=.4), M(FIRE, 5), S("three", FIRE, .9))),
    "Mask Warrior": (None, (E("10afc4", r=FROST, trail=1), S("slash", GOLD, two=FIRE))),
    # Davy Jones's Locker
    "GhostShip Rat": (None, (E("8e292d", r=BLOOD), S("bite", GHOST, .8))),
    "Lil' Ghost Pirate": (None, (E("52668c", r=GHOST), F(GHOST, 3, gaps=.35), M(GHOST, 3), S("slash", GHOST))),
    "Violent Spirit": (None, (E("980002", r=BLOOD, trail=2), F(GHOST, 3, gaps=.3), M(GHOST, 4), S("skull", GHOST, .85))),
    "Zombie Pirate Jr": (None, (E("ff2521", r=BLOOD), M(WATER, 3, rise=-1), S("slash", STEEL))),
    "Zombie Pirate Sr": (None, (E("ff3232", "ff3131", r=BLOOD, trail=1), M(WATER, 4, rise=-1), S("slash", STEEL, .95, two=VENOM))),
    "School of Ghostfish": (None, (E("753e3e", r=BLOOD), M(GHOST, 6), S("bite", GHOST, .75))),
    "Ghost of Roger": (None, (V("000000", 4, 5, FROST), F(GHOST, 4, gaps=.25), M(GHOST, 6), S("skull", GHOST, .9))),
    "Lost Soul": ("floats", (F(HEXES, 5, gaps=.15), P("a97fff", r=HEXES), M(HEXES, 5), S("bolt", HEXES, .8))),
    "Ghost Lanturn Off": ("pulses", (M(SMOKE, 3),)),
    "Ghost Lanturn On": ("pulses", (G("ffcf22", r=GOLD, light=.4), F(GOLD, 3, gaps=.4), M(FIRE, 5), S("nova", GOLD, .8))),
    "Ghost Pirate Sr": (None, (E("ff2020", r=BLOOD, trail=2), F(GHOST, 3, sides=1, gaps=.35), M(GHOST, 5), S("slash", GHOST))),
    "GhostShip Barrel": (None, (Z(GHOST, 1, dx=-2, dy=-2), M(GHOST, 3))),
    "Sunken Treasure": (None, (G("fffece", r=GOLD, light=.3), Z(GOLD, 3, dx=4, dy=-4), M(GOLD, 6))),
    # the Manor of the Immortals
    "Vampire Bat": (None, (E("980002", r=BLOOD, trail=1), S("bite", BLOOD, .8))),
    "Coffin Creature": ("pulses", (F(BLOOD, 3, gaps=.35), M(BLOOD, 5), S("nova", BLOOD, .9))),
    "Coffin": ("pulses", (F(BLOOD, 2, gaps=.45), M(BLOOD, 4))),
    "Coffin Deux": ("pulses", (F(BLOOD, 2, gaps=.45), M(BLOOD, 4))),
    "Nosferatu": (None, (V("000000", 2, 2, BLOOD, 1, light=.18), F(BLOOD, 3, sides=0, gaps=.45), M(BLOOD, 5), S("claws", BLOOD))),
    "Armor Guard": (None, (V("161616", 2, 2, BLOOD, 1), F(HEXES, 3, sides=0, gaps=.4), M(HEXES, 5), S("slash", HEXES, .95))),
    "RockBomb": ("pulses", (C(HEXES, 2), F(HEXES, 3, gaps=.3), M(HEXES, 4), S("nova", HEXES, .8))),
    "Hellhound": (None, (E("b50000", r=FIRE, trail=3), F(FIRE, 4, sides=0, gaps=.35, foot=42), M(FIRE, 6), S("breath", FIRE, .85))),
    "Lesser Bald Vampire": (None, (E("de1d1d", r=BLOOD), M(BLOOD, 3), S("claws", BLOOD, .9))),
    "Lil Feratu": (None, (V("000000", 1, 2), M(BLOOD, 3), S("claws", BLOOD, .9))),
    "Helmet Head": ("floats", (E("161616", r=BLOOD), F(HEXES, 3, gaps=.35), M(HEXES, 4), S("skull", HEXES, .8))),
    # the Pirate Cave
    "Pirate Lieutenant": ("legs", (L("bfbfbd"), S("slash", STEEL, two=AZURE),)),
    "Pirate Commander": ("legs", (L("bfbfbf"), S("gun", IRON),)),
    "Pirate Captain": ("legs", (L("bfbfbf", "bfbfbd"), G("a29446", r=GOLD, light=.2), S("gun", IRON),)),
    "Pirate Admiral": ("legs", (L("bfbfbf"), G("ffffff", r=GOLD, light=.1), S("slash", STEEL, 1.1, two=GOLD),)),
    "Cave Pirate Brawler": ("legs", (S("ram", GOLD, .8),)),
    "Cave Pirate Sailor": ("legs", (L("bfbfbf"), S("slash", STEEL),)),
    "Cave Pirate Veteran": ("legs", (L("bfbfbf"), S("slash", STEEL, 1.1, two=BLOOD),)),
    "Cave Pirate Moll": ("legs", (M(PINK, 2), S("burst", PINK, .75),)),
    "Cave Pirate Parrot": ("flaps", (S("claws", AZURE, .75),)),
    "Cave Pirate Macaw": ("flaps", (S("claws", FIRE, .75),)),
    "Cave Pirate Monkey": ("legs", (S("bolt", GOLD, .8),)),
    "Cave Pirate Hunchback": ("legs", (L("9a9a9a"), S("lance", STEEL, .7),)),
    "Cave Pirate Cabin Boy": ("legs", (L("9a9a9a"), S("lance", STEEL, .7),)),
    # the Shatters
    "Abandoned Switch 1": (None, (G("6d8b17", "6e8a14", r=VENOM, light=.2), M(LEAF, 4))),
    "Archmage of Flame": (None, (F(FIRE, 4, sides=0, gaps=.25), E("1c1c1c", r=FIRE), M(FIRE, 5), S("three", FIRE))),
    "Blizzard": (None, (F(FROST, 4, sides=0, gaps=.3), M(SNOW, 8), S("breath", FROST))),
    "Blobomb": (None, (G("ad0098", r=PINK, light=.2), M(VOID, 5), S("spit", VOID))),
    "Blue Crystal": (None, (Z(FROST, 2, dx=-1, dy=-1), F(FROST, 3, gaps=.4), M(FROST, 4), S("star", FROST, .8))),
    "Green Crystal": (None, (Z(LEAF, 2, dx=-1, dy=-1), F(LEAF, 3, gaps=.4), M(LEAF, 4), S("star", LEAF, .8))),
    "Red Crystal": (None, (Z(BLOOD, 2, dx=-1, dy=-1), F(BLOOD, 3, gaps=.4), M(BLOOD, 4), S("star", BLOOD, .8))),
    "Yellow Crystal": (None, (Z(BOLT, 2, dx=-1, dy=-1), F(BOLT, 3, gaps=.4), M(BOLT, 4), S("star", BOLT, .8))),
    "Bridge Obelisk A": (None, OBELISK),
    "Bridge Obelisk C": ("floats", (Z(GOLD, 3, dx=0, dy=-6), F(GOLD, 2, gaps=.45), M(FROST, 5))),
    "Fire Adept": (None, (E("1c1c1c", r=FIRE), M(FIRE, 4), S("bolt", FIRE))),
    "Fire Mage": (None, (F(FIRE, 2, sides=0, gaps=.45), M(FIRE, 4), S("breath", FIRE, .75))),
    "Ice Adept": (None, (E("1c1c1c", r=FROST), M(FROST, 4), S("bolt", FROST))),
    "Ice Mage": (None, (F(FROST, 2, sides=0, gaps=.45), M(FROST, 4), S("shards", FROST, .8))),
    "Glassier Archmage": (None, (F(FROST, 4, sides=0, gaps=.25), E("1c1c1c", "565f7f", r=FROST), M(SNOW, 5), S("shards", FROST))),
    "Fire Portal": ("pulses", (R(FIRE, 10, 14), F(FIRE, 5, gaps=.15), M(FIRE, 8))),
    "Ice Portal": ("pulses", (R(FROST, 10, 14), F(FROST, 5, gaps=.15), M(FROST, 8))),
    "Firebomb": ("pulses", (("apex", FIRE), Z(WHITE, 1, dx=-1, dy=1), S("nova", FIRE, .8))),
    "Ice Shield": (None, (Z(FROST, 2), M(FROST, 4), R(FROST, 9, 8))),
    "Inferno": (None, (F(FIRE, 4, sides=0, gaps=.3), M(FIRE, 8), S("breath", FIRE))),
    "Lava Souls": (None, (E("ff9328", r=BOLT, trail=1), F(FIRE, 4, gaps=.2), M(FIRE, 5), S("spit", FIRE))),
    "MagiGenerators": ("pulses", (P("ffffff", "f7f4ff", r=HEXES, rad=5), R(HEXES, 8, 10), M(HEXES, 6))),
    "Royal Guardian J": (None, (V("000000", 2, 2, BLOOD, 2), F(BLOOD, 2, sides=0, gaps=.45), M(BLOOD, 4), S("slash", BLOOD, 1, two=STEEL))),
    "Stone Knight": (None, (E("111111", r=VENOM), M(LEAF, 3), S("slash", STONE, two=LEAF))),
    "Stone Mage": (None, (E("1c1c1c", r=VENOM), M(LEAF, 4), S("bolt", LEAF))),
    "Stone Paladin": (None, (V("000000", 2, 2, VENOM), M(LEAF, 3), S("slash", STONE, 1.05, two=LEAF))),
    # the Snake Pit
    "Fire Python": ("slithers", (E("f7e26b", r=FIRE), M(FIRE, 4), S("breath", FIRE, .7))),
    "Brown Python": ("slithers", (E("f7e26b", r=GOLD), S("bite", GOLD, .75))),
    "Yellow Python": ("slithers", (E("be2633", r=BLOOD), S("bite", GOLD, .75))),
    "Greater Pit Snake": ("slithers", (E("000000", "ee0000", "e62a2a", r=BLOOD), M(VENOM, 4), S("spit", VENOM))),
    "Greater Pit Viper": ("slithers", (E("000000", "ee0000", "e62a2a", r=BLOOD), M(HEXES, 4), S("spit", HEXES))),
    "Pit Snake": ("slithers", (E("000000", r=BLOOD), S("spit", VENOM, .8))),
    "Pit Viper": ("slithers", (E("000000", r=BLOOD), S("spit", HEXES, .8))),
    "Stheno Pet": (None, (E("980002", r=BLOOD, trail=2), M(VENOM, 5), S("bite", VENOM, .9))),
    "Stheno Swarm": (None, (E("e62a2a", r=BLOOD), M(VENOM, 3), S("bite", VENOM, .75))),
    "Snakepit Guard": (None, (E("e7b609", r=GOLD, trail=2), M(BLOOD, 4), S("bite", BLOOD, .9))),
    "Snakepit Button": (None, ()),
    # the Spider Den
    "Red Spider": ("crawls", (E("beb151", r=VENOM), S("web", BLOOD, .75))),
    "Red Spotted Den Spider": ("crawls", (E("beb151", r=VENOM), G("706ecb", r=AZURE, light=.1), S("web", BLOOD, .75))),
    "Brown Den Spider": ("crawls", (E("000000", r=FIRE), S("web", MUD, .75))),
    "Black Den Spider": ("crawls", (E("be2633", r=BLOOD, trail=1), S("web", BLOOD, .75))),
    "Black Spotted Den Spider": ("crawls", (E("be2633", r=BLOOD, trail=1), G("eeee73", r=GOLD, light=.1), S("web", GOLD, .75))),
    "Green Den Spider Hatchling": ("crawls", (E("ffffff", r=VENOM), S("web", VENOM, .7))),
    "Spider Egg Sac": ("pulses", (P("26ad26", r=VENOM, rad=4), Z(VENOM, 1, dx=-2, dy=-3), M(VENOM, 4), S("burst", VENOM, .7))),
    "Arachna Web Spoke 1": (None, (Z(WHITE, 1, dx=0, dy=0),)),
    # the Sprite World
    "Native Fire Sprite": (None, (E("000000", r=WHITE, light=.1), F(FIRE, 5, sides=0, gaps=.15, foot=42), M(FIRE, 5), S("bolt", FIRE))),
    "Native Ice Sprite": (None, (E("ffffff", r=WHITE, light=.1), F(FROST, 4, sides=0, gaps=.25, foot=42), M(FROST, 5), S("shards", FROST, .8))),
    "Native Magic Sprite": (None, (E("ffffff", r=WHITE, light=.1), F(AQUA, 4, sides=0, gaps=.25, foot=42), M(AQUA, 5), S("star", AQUA))),
    "Native Nature Sprite": ("floats", (E("ffffff", r=WHITE, light=.1), F(LEAF, 4, sides=0, gaps=.25, foot=42), M(LEAF, 5), S("bolt", LEAF))),
    "Native Darkness Sprite": ("floats", (E("ffffff", r=VOID, light=.2), F(SMOKE, 5, sides=0, gaps=.15, foot=42), M(SMOKE, 5), S("bolt", HEXES))),
    "Native Sprite God": (None, (E("fdfdfd", r=WHITE, trail=2, light=.1), F(VOID, 4, sides=0, gaps=.25), M(VOID, 6), S("three", VOID, .85))),
    "Limon Element 1": (None, (R(STAR, 8, 8), C(STAR, 1.6), M(STAR, 5), S("star", STAR))),
    "Tree": ("pulses", (M(LEAF, 5, rise=-1, on="front"),)),
    "Tree Roots": (None, ()),
    "Blue Sprite Tree": (None, (G("abadff", r=AZURE, light=.3), M(AZURE, 4))),
    "Green Sprite Tree": (None, (G("a4f0c1", r=LEAF, light=.3), M(LEAF, 4))),
    "Purple Sprite Tree": (None, (G("df98ff", r=PINK, light=.3), M(PINK, 4))),
    "Red Sprite Tree": (None, (G("ffa2a2", r=BLOOD, light=.3), M(BLOOD, 4))),
    "Yellow Sprite Tree": (None, (G("feffca", r=GOLD, light=.3), M(GOLD, 4))),
    # the Tomb of the Ancients
    "Jackal Warrior": (None, (E("de1d1d", r=BLOOD, trail=1), G("ffcc00", r=GOLD, light=.1), S("slash", GOLD))),
    "Jackal Veteran": (None, (E("de1d1d", r=BLOOD, trail=1), G("00d640", r=VENOM), S("slash", VENOM, 1.05))),
    "Jackal Assassin": (None, (E("de1d1d", r=BLOOD, trail=1), G("30a4f2", r=FROST), S("claws", FROST, .9))),
    "Jackal Lord": (None, (G("ee0000", r=BLOOD), G("09de41", "00b82e", r=VENOM), E("340078", r=GOLD), M(SAND, 5), S("slash", GOLD))),
    "Sphinx Artifact 1": (None, (R(LEAF, 9, 12), G("86db85", r=LEAF), M(LEAF, 4), S("nova", LEAF, .8))),
    "Nile Artifact 1": (None, (R(FROST, 9, 12), C(FROST, 1.4), M(WATER, 4), S("nova", FROST, .8))),
    "Pyramid Artifact 1": (None, (("apex", GOLD), M(SAND, 5), S("nova", GOLD, .8))),
    "Active Sarcophagus": ("pulses", (E("ee0000", r=BLOOD, trail=2), G("38b7f2", r=FROST), F(GOLD, 3, gaps=.35), M(SAND, 6), S("nova", GOLD))),
    "Inactive Sarcophagus": ("pulses", (G("38b7f2", r=FROST, light=.15), M(SAND, 4, rise=-1))),
    "Beam Priest": (None, (G("ff0000", r=BLOOD), E("000000", r=GOLD), S("lance", BOLT))),
    "Beam Priestess": (None, (G("ff0000", r=BLOOD), E("000000", r=GOLD, light=.2), S("lance", BOLT))),
    "Eagle Sentry": (None, (E("000000", r=GOLD), L("9d9d9d"), S("lance", STEEL, .85))),
    "Lion Archer": (None, (E("000000", r=FIRE, light=.2), S("arrow", GOLD))),
    "Bloated Mummy": (None, (E("ee0000", r=BLOOD, trail=1), G("c98b18", r=GOLD, light=.1), M(SAND, 4, rise=-1), S("spit", VENOM))),
    "Scarab": (None, (E("b50000", r=BLOOD), Z(FROST, 1, dx=-3, dy=-1), S("bite", SAND, .7))),
    # the Ocean Trench
    "Fishman Warrior": (None, (E("d45131", r=FIRE), M(WATER, 5), S("lance", WATER, .85))),
    "Coral Bomb Big": (None, (C(PINK, 2.2), M(PINK, 5), S("nova", PINK, .8))),
    "Coral Bomb Small": (None, (C(PINK, 1.6), M(PINK, 4), S("nova", PINK, .7))),
    "Coral Gift": (None, (Z(FIRE, 2), M(FIRE, 4))),
    "Deep Sea Beast": (None, (E("d6bb0d", r=BOLT, trail=2), M(WATER, 6), S("spit", WATER, .9))),
    "Fishman": (None, (E("000000", r=FIRE), M(WATER, 4), S("lance", WATER, .8))),
    "Sea Horse": (None, (E("ded309", r=BOLT, trail=1), M(WATER, 6), S("bolt", WATER))),
    "Sea Mare": (None, (E("a7ea09", r=VENOM, trail=3), F(WATER, 3, sides=0, gaps=.35), M(WATER, 6), S("ram", WATER, .9))),
    "Giant Squid": (None, (E("d30017", r=BLOOD, trail=1), M(WATER, 6), S("spit", INK, .95))),
    "Sea Slurp Home": (None, (M(WATER, 5),)),
    "Grey Sea Slurp": (None, (E("ffff3d", r=BOLT, trail=1), M(WATER, 4), S("spit", WATER, .85))),
    "Ink Bubble": (None, (Z(WHITE, 1, dx=-2, dy=-2), F(HEXES, 2, gaps=.45), M(INK, 4), S("nova", HEXES, .8))),
    # the Undead Lair
    "Lair Skeleton": ("legs", (V("000000", 1, 2, SOUL, light=.12), S("claws", SOUL, .8))),
    "Lair Skeleton Swordsman": ("legs", (V("000000", 1, 2, SOUL, light=.12), L("9d9d9d"), S("slash", STEEL))),
    "Lair Skeleton Veteran": ("legs", (V("000000", 1, 2, SOUL, light=.12), L("9d9d9d"), S("slash", STEEL, 1.1, two=SOUL))),
    "Lair Skeleton Mage": ("floats", (V("000000", 1, 2, SOUL, light=.12), G("eb8931", r=FIRE), M(HEXES, 4), S("skull", HEXES, .85))),
    "Lair Skeleton King": ("floats", (V("000000", 1, 2, SOUL, light=.12), G("dcff4f", r=BOLT, light=.1), M(GOLD, 4), S("three", SOUL, two=GOLD))),
    "Lair Mummy": ("legs", (E("000000", r=BLOOD), M(SAND, 3, rise=-1), S("claws", SAND, .85))),
    "Lair Mummy King": ("legs", (E("000000", r=BLOOD), G("dcff4f", r=BOLT, light=.1), M(SAND, 4, rise=-1), S("bolt", SAND))),
    "Lair Mummy Pharaoh": ("legs", (E("171717", r=BLOOD), G("fff700", r=GOLD, light=.1), M(SAND, 4, rise=-1), S("three", SAND, two=GOLD))),
    "Lair Construct Giant": ("legs", (E("ffffff", r=FROST, trail=1), M(FROST, 4), S("spikes", FROST))),
    "Lair Construct Titan": ("legs", (E("dcff4f", r=BOLT, trail=1), M(GOLD, 4), S("spikes", MUD, 1.1))),
    "Lair Big Black Slime": ("hops", (E("ee0000", r=BLOOD), M(SMOKE, 3), S("spit", INK))),
    "Lair Big Brown Slime": ("hops", (E("ffffff", r=GOLD), M(MUD, 3), S("spit", MUD))),
    "Lair Brown Bat": ("flaps", (E("beb151", r=FIRE), S("bite", BLOOD, .7))),
    "Lair Ghost Bat": ("flaps", (E("ffffff", r=FROST), F(GHOST, 2, gaps=.45), M(GHOST, 3), S("bite", GHOST, .7))),
    "Lair Reaper": ("floats", (E("be2633", r=BLOOD, trail=1), F(SMOKE, 3, gaps=.35), M(SOUL, 4), L("9d9d9d"), S("slash", STEEL, 1.2, two=BLOOD))),
    "Lair Vampire": ("legs", (("spots", ((3, 2), (5, 2)), BLOOD), M(BLOOD, 3), S("claws", BLOOD, .9))),
    "Lair Vampire King": ("legs", (("spots", ((3, 2), (5, 2)), BLOOD), F(BLOOD, 2, gaps=.45), M(BLOOD, 4), S("claws", BLOOD))),
    "Lair Grey Spectre": ("floats", (E("ffffff", r=WHITE, light=.1), F(SMOKE, 3, gaps=.35), M(SMOKE, 3), S("bolt", SMOKE))),
    "Lair Blue Spectre": ("floats", (E("ffffff", r=WHITE, light=.1), F(GHOST, 3, gaps=.35), M(GHOST, 3), S("bolt", GHOST))),
    "Lair White Spectre": ("floats", (E("000000", r=SOUL, light=.15), F(WHITE, 3, gaps=.35), M(WHITE, 3), S("skull", SOUL, .8))),
    "Lair Ghost Archer": ("floats", SPECTRE(S("arrow", GHOST))),
    "Lair Ghost Warrior": ("floats", SPECTRE(S("slash", GHOST))),
    "Lair Ghost Mage": ("floats", SPECTRE(S("three", GHOST, .9))),
    "Lair Ghost Rogue": ("floats", SPECTRE(S("claws", GHOST, .85))),
    "Lair Ghost Paladin": ("floats", SPECTRE(S("slash", GHOST, 1.1, two=GOLD))),
    "Lair Ghost Knight": ("floats", SPECTRE(S("lance", GHOST, .85))),
    "Living Armor": (None, (E("14121c", r=HEXES, trail=1), M(HEXES, 5), S("slash", HEXES))),
    "Living Skeleton": (None, (E("14121c", r=SOUL, light=.12), M(SOUL, 4), S("slash", SOUL, .95))),
    "Spectral Skeleton": (None, (F(GHOST, 3, gaps=.4), M(GHOST, 5), S("skull", GHOST))),
    "Lair Burst Trap": (None, ()),
    "Lair Blast Trap": (None, ()),
    "Lair Boomerang Trap": (None, ()),
    "Lair Silence Trap": (None, ()),
    "Lair Spiral Trap": (None, ()),
    "Lair Split Trap": (None, ()),
    # the Void
    "Greater Void Shade": (None, (E("82105f", r=VOID, trail=2), F(VOID, 3, gaps=.4), M(VOID, 6), S("claws", VOID))),
    "Void Fragment": (None, (C(VOID, 1.8), F(HEXES, 3, gaps=.35), M(VOID, 5), S("nova", VOID, .8))),
    "Void Shade": (None, (E("82105f", r=VOID, trail=1), F(HEXES, 3, gaps=.35), M(VOID, 4), S("bolt", VOID))),
}
WHAT["Ice Sprite"], WHAT["Magic Sprite"] = WHAT["Native Ice Sprite"], WHAT["Native Magic Sprite"]
# how much taller than its own picture each stands: these keep to their square, or are walls to the fight
STEADY = ("Web Spoke|Snakepit Button|Trap$|Colossus|Marble Core|Pillar|Shield|Obelisk|Switch|Artifact|Sarcophagus|Sprite Tree|^Tree|"
          "Pot |Bookshelf|Beach Ball|Generators|Portal|Totem$|Coffin|Barrel|Treasure|Whirlwind|Tornado|Plant|Altar")
