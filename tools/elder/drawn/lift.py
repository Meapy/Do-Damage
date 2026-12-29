"""The Elder bosses' and monsters' pictures, made from their own 16x16 and 8x8 ones: each pose is brought to twice the
detail with its shape and colours kept (`finer`, `lit`), then given what makes it an Elder's (drawn/bosses.py)
through a `Frame`: light in its eyes, fire at its back, a flash as it strikes. A cell is 48x48 with the boss, 32x32,
standing at the middle of its foot; a strike's is twice as wide."""
import colorsys
import math
import random

from PIL import Image

CELL, OX, OY = 48, 8, 16
FLASH = 5       # how far a boss's strike flashes, in the cell's pixels
LOOSE = 24      # a piece of the body smaller than this is an ember or a drop
CLEAR = (0, 0, 0, 0)

FIRE = ("#fffbd0", "#ffdc48", "#ff9a1c", "#e84a10", "#8a1a0a")
FROST = ("#ffffff", "#c8f8ff", "#6cd4fa", "#2a86d8", "#184a96")
VOID = ("#ffe0ff", "#ff5cd0", "#b02cf0", "#5414b8", "#24086a")
BLOOD = ("#ffe0d0", "#ff6a4c", "#e01c24", "#96081c", "#4a0414")
VENOM = ("#f8ffd0", "#d2ff61", "#7ad42c", "#2e8a24", "#12501c")
LEAF = ("#f0ffc0", "#a0f060", "#3cc83c", "#14862e", "#0a4a24")
GOLD = ("#fffbe0", "#ffe680", "#ffc02c", "#d0800c", "#7a4408")
SAND = ("#fff6dc", "#ffe4ab", "#ffcd63", "#c9a24e", "#8a6a34")
WATER = ("#ffffff", "#b8fff0", "#52dcd0", "#1a96a8", "#105a80")
STEEL = ("#ffffff", "#f0f4ff", "#c4ccdc", "#8890a4", "#4c5268")
STAR = ("#ffffff", "#d4f4ff", "#86c4ff", "#6a78f0", "#5a3cb0")
GHOST = ("#ffffff", "#d8f4ff", "#9cdcf4", "#5a9cd8", "#3c4ca8")
SMOKE = ("#8a8794", "#6e6a72", "#58555b", "#3e3d42", "#28282b")
VIOLET = ("#ffffff", "#e6d8ff", "#a87cf4", "#6234b4", "#34186c")     # what the raised strike with
SOUL = ("#f0fff4", "#a4ffd0", "#3ce8a4", "#109c78", "#0a4c48")
GRAVE = ("#0a1014", "#1e2c30", "#40564e", "#7c927c", "#c0d0ae", "#f8ffe8")


def rgb(c):
    return c[:3] if isinstance(c, tuple) else tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


def lum(c):
    return .3 * c[0] + .59 * c[1] + .11 * c[2]


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(int(round(p + (q - p) * t)) for p, q in zip(a, b))


def along(ramp, t):
    t = max(0, min(1, t)) * (len(ramp) - 1)
    i = min(len(ramp) - 2, int(t))
    return mix(ramp[i], ramp[i + 1], t - i)


def shade(c, k):
    """Lighter, toward the warm, by `k`; darker, toward the cool, by a negative one."""
    h, l, s = colorsys.rgb_to_hls(*[v / 255 for v in c[:3]])
    to = .14 if k > 0 else .68
    l, s = (l + (1 - l) * k, min(1, s * 1.05)) if k > 0 else (l * (1 + k), min(1, s * 1.12))
    if s > .08:
        h = (h + (((to - h + .5) % 1) - .5) * abs(k) * .22) % 1
    return tuple(int(round(v * 255)) for v in colorsys.hls_to_rgb(h, l, s))


def same(a, b):
    if not a[3] or not b[3]:
        return a[3] == b[3]
    return sum(abs(p - q) for p, q in zip(a[:3], b[:3])) <= 40


def finer(im):
    """Twice the size, its steps cut to slopes: each pixel becomes four, and a corner of it takes the
    colour of the two neighbours it lies between when they're alike. A pixel on its own stays whole."""
    w, h = im.size
    s, out = im.load(), Image.new("RGBA", (w * 2, h * 2), CLEAR)
    d = out.load()

    def at(x, y):
        return s[x, y] if 0 <= x < w and 0 <= y < h and s[x, y][3] else CLEAR
    for y in range(h):
        for x in range(w):
            p = at(x, y)
            up, rt, dn, lf = at(x, y - 1), at(x + 1, y), at(x, y + 1), at(x - 1, y)
            q = [p] * 4
            alone = p[3] and not any(n[3] and same(n, p) for n in (up, rt, dn, lf))
            if not alone and not same(up, dn) and not same(lf, rt):
                q = [lf if same(lf, up) else p, rt if same(up, rt) else p, lf if same(lf, dn) else p, rt if same(dn, rt) else p]
            for k, c in enumerate(q):
                d[2 * x + k % 2, 2 * y + k // 2] = c
    return out


def lit(im, ink=(30, 28, 46)):
    """Light from the upper left on every edge, shadow under them; black gets enough to be seen in."""
    w, h = im.size
    s, out = im.load(), im.copy()
    d = out.load()

    def at(x, y):
        return s[x, y] if 0 <= x < w and 0 <= y < h else CLEAR
    for y in range(h):
        for x in range(w):
            p = s[x, y]
            if not p[3]:
                continue
            c, k = p[:3], 0
            if max(c) < 60:         # a black: the ink's, or a deep colour's own a little up
                c = mix(ink, c, .25) if max(c) - min(c) < 16 else tuple(min(255, int(v * 1.25 + 8)) for v in c)
            for q, open_, step, sign in ((at(x, y - 1), .3, .16, 1), (at(x - 1, y), .16, .07, 1),
                                         (at(x, y + 1), .36, .17, -1), (at(x + 1, y), .22, .1, -1)):
                k += sign * (open_ if not q[3] else step if lum(q) < lum(p) - 22 else 0)
            d[x, y] = shade(c, max(-.44, min(.42, k))) + (p[3],)
    return out


def grave(im, keep=.38):
    """A body dug up: its colours gone to old bone and mould, `keep` of them left."""
    out = im.copy()
    d = out.load()
    for y in range(im.height):
        for x in range(im.width):
            p = d[x, y]
            if p[3]:
                d[x, y] = mix(along(GRAVE, (lum(p) / 255) ** .8), p, keep) + (p[3],)
    return out


class Frame:
    """One pose: `p` 0 standing, 1 and 2 its steps, 3 ready to strike, 4 striking. What a painter gives it
    goes `back`, behind the body, or `front`. Colours are looked up in the boss's own picture (`pts`), so a
    light stays on its eyes however it moves. A ramp runs from its hottest colour out."""

    def __init__(self, src, p=0, dead=False, alt=0, dark=False, salt=0):
        self.src, self.p, self.dead, self.alt = src, p, dead, alt
        body = self.bent(finer(src))
        body = body if dark else lit(body)
        self.w = CELL * (src.width // 16)
        self.body = Image.new("RGBA", (self.w, CELL), CLEAR)
        self.body.paste(grave(body) if dead and not dark else body, (OX, OY))
        self.back = Image.new("RGBA", (self.w, CELL), CLEAR)
        self.front = Image.new("RGBA", (self.w, CELL), CLEAR)
        self.found = {}
        self._blobs = None
        self.salt = salt            # its own, so no two bosses' sparks lie alike
        s = src.load()
        for y in range(16):
            for x in range(src.width):
                if s[x, y][3]:
                    self.found.setdefault("#%02x%02x%02x" % s[x, y][:3], []).append((x, y))

    def bent(self, im):
        """The finer picture, moved for its pose: a boss has one of its own for each."""
        return im

    def at(self, x, y):
        """Where a pixel of the picture it's made from is in the cell."""
        return OX + 2 * x, OY + 2 * y

    @property
    def strike(self):
        return self.p == 4

    def rng(self, seed, moving=True):
        return random.Random(seed * 101 + (self.p if moving else 0))

    def ramp(self, ramp):
        return SOUL if self.dead and ramp is not VIOLET else ramp

    # where things are
    def pts(self, *hexes, tol=10):
        """The places in the boss's own picture of these colours."""
        out = []
        for h in hexes:
            c = rgb(h)
            for k, v in self.found.items():
                if max(abs(a - b) for a, b in zip(rgb(k), c)) <= tol:
                    out += v
        return sorted(set(out))

    def mid(self, *hexes, tol=10):
        """The middle of a colour, in the cell's own pixels."""
        q = self.pts(*hexes, tol=tol)
        if not q:
            return None
        return OX + 2 * sum(x for x, _ in q) / len(q) + 1, OY + 2 * sum(y for _, y in q) / len(q) + 1

    def true(self, *hexes):
        """Keeps these pale colours their own in the shading, which can turn them lurid (a pale green neon)."""
        if self.dead:
            return
        for h in hexes:
            c = rgb(h)
            for x, y in self.pts(h, tol=0):
                cx, cy = self.at(x, y)
                for i, j in ((0, 0), (1, 0), (0, 1), (1, 1)):
                    p = self.body.getpixel((cx + i, cy + j))
                    if p[3] and p[1] >= p[0] and lum(p) > lum(c) * .6:
                        k = lum(p) / lum(c)
                        self.body.putpixel((cx + i, cy + j), tuple(min(255, int(v * k)) for v in c) + (p[3],))

    def solid(self, x, y):
        x, y = int(x), int(y)
        return 0 <= x < self.w and 0 <= y < CELL and self.body.getpixel((x, y))[3] > 0

    def blobs(self):
        """The body's pieces, the largest first: a loose ember is one of its own."""
        if self._blobs is None:
            left = {(x, y) for y in range(CELL) for x in range(self.w) if self.solid(x, y)}
            self._blobs = []
            while left:
                todo, blob = [left.pop()], set()
                while todo:
                    x, y = todo.pop()
                    blob.add((x, y))
                    for q in ((x + i, y + j) for i in (-1, 0, 1) for j in (-1, 0, 1)):
                        if q in left:
                            left.remove(q)
                            todo.append(q)
                self._blobs.append(blob)
            self._blobs.sort(key=len, reverse=True)
        return self._blobs

    def tip(self, side=1):
        """The furthest point of the body to the right (or the left, -1): a hand, a blade, a snout."""
        blob = self.blobs()[0]
        x = max(x * side for x, _ in blob) * side
        ys = [b for a, b in blob if abs(a - x) < 2]
        return x, sum(ys) / len(ys)

    # marks
    def px(self, x, y, c, on="front"):
        x, y = int(math.floor(x)), int(math.floor(y))
        im = getattr(self, on)
        if 0 <= x < self.w and 0 <= y < CELL:
            im.putpixel((x, y), rgb(c) + (255,))

    def tint(self, x, y, c, t):
        """Light falling on the body."""
        x, y = int(math.floor(x)), int(math.floor(y))
        if self.solid(x, y):
            self.body.putpixel((x, y), mix(self.body.getpixel((x, y)), c, t) + (255,))

    def pool(self, x, y, r, c, t=.5):
        """A round of light on the body, going out toward `r`."""
        for j in range(-int(r), int(r) + 1):
            for i in range(-int(r), int(r) + 1):
                d = math.hypot(i, j)
                if d <= r:
                    self.tint(x + i, y + j, c, t * (1 - d / (r + 1)))

    def lamp(self, cx, cy, x, y, spots, ramp, warm):
        """A lit pixel of the boss's own picture as the four it's made of, shaded as part of all that's lit
        about it: hot at the upper left corner, bright along the top, deeper within and at the lower right.
        `warm` keeps the right end of the top as bright as the rest of it."""
        up, dn, lf, rt = ((x + i, y + j) in spots for i, j in ((0, -1), (0, 1), (-1, 0), (1, 0)))
        for j in (0, 1):
            for i in (0, 1):
                if not (up or lf or i or j):
                    c = 0
                elif not up and not j:
                    c = 1
                elif not (warm or up or dn or lf or i):     # a lone eye, or the left end of a flat one
                    c = 1
                else:
                    c = 2
                self.px(cx + i, cy + j, ramp[c])

    def eyes(self, *hexes, ramp=FIRE, tol=10, trail=0, light=.42, r=4):
        """Its eyes alight: white hot at their middles, their light on the face about them; `trail`
        draws it off behind them."""
        ramp = self.ramp(ramp)
        spots = self.pts(*hexes, tol=tol)
        for x, y in spots:
            cx, cy = self.at(x, y)
            self.pool(cx + .5, cy + .5, r, ramp[2], light)
        for x, y in spots:
            cx, cy = self.at(x, y)
            self.lamp(cx, cy, x, y, spots, ramp, 0)
            for k in range(trail):
                self.px(cx - 1 - k, cy - (k + 1) // 2, ramp[min(4, 2 + k)])

    def glow(self, *hexes, ramp=GOLD, tol=10, light=.3, r=3):
        """A lit thing it wears or holds: hot at the upper left, its light around it."""
        ramp = self.ramp(ramp)
        spots = self.pts(*hexes, tol=tol)
        for x, y in spots:
            cx, cy = self.at(x, y)
            self.pool(cx + .5, cy + .5, r, ramp[2], light)
        for x, y in spots:
            cx, cy = self.at(x, y)
            self.lamp(cx, cy, x, y, spots, ramp, 1)

    def spark(self, x, y, s, ramp, on="front"):
        """A four-pointed glint."""
        ramp = self.ramp(ramp)
        for k in range(1, s + 1):
            for dx, dy in ((k, 0), (-k, 0), (0, k), (0, -k)):
                self.px(x + dx, y + dy, ramp[min(4, 1 + (2 * k) // max(1, s))], on)
        if s > 2:
            for dx, dy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
                self.px(x + dx, y + dy, ramp[2], on)
        self.px(x, y, ramp[0], on)

    def ball(self, x, y, r, ramp, on="front", soft=0.0):
        """A round of fire or light: hottest at its upper left."""
        ramp = self.ramp(ramp)
        for j in range(-int(r) - 1, int(r) + 2):
            for i in range(-int(r) - 1, int(r) + 2):
                if math.hypot(i, j) <= r + soft * math.sin(math.atan2(j, i) * 5 + self.p):
                    d = math.hypot(i + r * .28, j + r * .28) / (r * 1.28 + .01)
                    self.px(x + i, y + j, ramp[min(4, int(d * 4.6))], on)

    def motes(self, n, ramp, seed=1, box=None, big=.35, rise=1, on="back"):
        """Embers, flakes or dust about it, drifting from step to step. `box` is in the cell's pixels."""
        ramp = self.ramp(ramp)
        x0, y0, x1, y1 = box or (2, 6, 45, 44)
        fixed = random.Random(seed * 101 + self.salt)
        for k in range(n):
            x, y, b, s = fixed.uniform(x0, x1), fixed.uniform(y0, y1), fixed.random(), fixed.uniform(3, 7)
            y = y0 + (y - y0 - rise * s * (self.p % 3)) % (y1 - y0)
            x += math.sin(self.p * 2 + k) * 1.5
            c = 1 + k % 3
            if b < big:
                for i, j, q in ((0, 0, -1), (1, 0, 0), (0, 1, 0), (1, 1, 1)):
                    self.px(x + i, y + j, ramp[max(0, min(4, c + q))], on)
            else:
                self.px(x, y, ramp[c], on)

    def flames(self, ramp, h=7, seed=1, sides=1, top=0, foot=CELL, lean=0.0, x0=0, x1=CELL, gaps=.2, open_=False):
        """Fire standing off the back of it: tongues up from every edge that looks up, `sides` pixels of it
        round the rest, between the rows `top` and `foot`; `open_`, only where nothing of the body is above."""
        ramp = self.ramp(ramp)
        rnd = random.Random(seed)
        phase = [rnd.uniform(0, 6.3) for _ in range(4)]
        whole = set().union(*(b for b in self.blobs() if len(b) >= LOOSE))      # an ember loose of it doesn't burn itself

        def solid(x, y):
            return (int(x), int(y)) in whole
        for x in range(max(0, x0), min(self.w, x1)):
            wave = .5 + .28 * math.sin(x * .9 + phase[0] + self.p * 2.1) + .22 * math.sin(x * .43 + phase[1] - self.p * 1.7)
            reach = h * max(0, wave - gaps) / (1 - gaps)
            for y in range(top, min(foot, CELL)):
                if self.solid(x, y):
                    if open_:
                        break
                    continue
                for d in range(1, int(reach) + 1):
                    if y + d < foot and solid(x - lean * d, y + d):
                        self.px(x, y, ramp[min(4, 1 + int(d / max(1, reach) * 3.4))], "back")
                        break
                else:
                    near = min((abs(i) + abs(j) for i in range(-sides, sides + 1) for j in range(-sides, sides + 1)
                                if abs(i) + abs(j) <= sides and solid(x + i, y + j)), default=0)
                    if near:
                        self.px(x, y, ramp[min(4, 2 + near)], "back")

    def limb(self, pts, widths, ramp, on="back"):
        """A round limb through points, lit from above: legs, tentacles, trails."""
        ramp = self.ramp(ramp)
        n = 12 * (len(pts) - 1)
        dots = []
        for i in range(n + 1):
            t = i / n * (len(pts) - 1)
            k = min(len(pts) - 2, int(t))
            q = [pts[max(0, min(len(pts) - 1, k + d))] for d in (-1, 0, 1, 2)]
            u = t - k
            x, y = (0.5 * (2 * q[1][a] + (q[2][a] - q[0][a]) * u + (2 * q[0][a] - 5 * q[1][a] + 4 * q[2][a] - q[3][a]) * u * u
                           + (3 * q[1][a] - q[0][a] - 3 * q[2][a] + q[3][a]) * u ** 3) for a in (0, 1))
            dots.append((x, y, widths[k] + (widths[k + 1] - widths[k]) * u))
        area = {}
        for x, y, w in dots:
            r = w / 2
            for j in range(-int(r) - 1, int(r) + 2):
                for i in range(-int(r) - 1, int(r) + 2):
                    if math.hypot(i, j) <= max(.6, r):
                        k = (int(x + i), int(y + j))
                        v = (j + i * .5) / max(.8, r)
                        area[k] = min(area.get(k, 9), v)
        for (x, y), v in area.items():
            self.px(x, y, ramp[1 if v < -.5 else 2 if v < .3 else 3], on)

    def arc(self, cx, cy, r, w, a0, a1, ramp, squash=1.0, on="front"):
        """A slash: a crescent from one angle to another (degrees, 0 to the right, down is up), thickest in
        its middle and hot along its outer edge."""
        ramp = self.ramp(ramp)
        for y in range(CELL):
            for x in range(self.w):
                dx, dy = x - cx, (y - cy) / squash
                a = math.degrees(math.atan2(dy, dx))
                while a < a0:
                    a += 360
                if a > a1:
                    continue
                t = (a - a0) / (a1 - a0)
                thick = w * math.sin(t * math.pi) ** .7
                d = r - math.hypot(dx, dy)
                if 0 <= d < thick:
                    self.px(x, y, ramp[min(4, int(d / max(.1, thick) * 4.2))], on)

    def blast(self, x, y, r, ramp, n=8, seed=1, on="front", turn=0.0):
        """A burst with spikes, long and short by turns."""
        ramp = self.ramp(ramp)
        rnd = random.Random(seed)
        spikes = [(turn + (k + rnd.uniform(-.2, .2)) / n * 2 * math.pi, r * (1 if k % 2 == 0 else .62)) for k in range(n)]
        for j in range(-int(r) - 1, int(r) + 2):
            for i in range(-int(r) - 1, int(r) + 2):
                a, d = math.atan2(j, i), math.hypot(i, j)
                edge = r * .4
                for s, length in spikes:
                    off = abs((a - s + math.pi) % (2 * math.pi) - math.pi)
                    if off < .5:
                        edge = max(edge, r * .4 + (length - r * .4) * (1 - off / .5) ** 1.5)
                if d <= edge:
                    self.px(x + i, y + j, ramp[min(4, int(d / edge * (2.4 + d / r * 2.2)))], on)

    def flash(self, x, y, ramp, s=FLASH, light=.4):
        """What it strikes with going off: a small burst at its hand, mouth or blade, the same whichever way it
        aims. The shot itself is the game's to draw, so nothing here flies, reaches out or points."""
        self.pool(x, y, s * 2, self.ramp(ramp)[1], light)
        self.blast(x, y, s, ramp, n=8, seed=4)

    def breath(self, x, y, length, w0, w1, ramp, seed=1, tilt=0.0, on="front", taper=.8):
        """Fire (or what it breathes) out of its mouth to the right, wider and more broken as it goes."""
        ramp = self.ramp(ramp)
        rnd = random.Random(seed)
        ph = [rnd.uniform(0, 6.3) for _ in range(4)]
        for i in range(int(length)):
            t = i / length
            half = (w0 + (w1 - w0) * t ** .8) / 2 * (1 if t < taper else math.sqrt(max(0, 1 - ((t - taper) / (1 - taper)) ** 2)))
            cy = y + tilt * i
            up = half * (1 + .3 * math.sin(i * .7 + ph[0]) * t + .18 * math.sin(i * 1.7 + ph[1]) * t)
            dn = half * (1 + .3 * math.sin(i * .6 + ph[2]) * t + .18 * math.sin(i * 1.5 + ph[3]) * t)
            for j in range(-int(up) - 1, int(dn) + 2):
                lim = up if j < 0 else dn
                if abs(j) <= lim:
                    v = abs(j) / max(.6, lim) * 2.6 + t * 1.9 + .35 * math.sin(i * .9 + j * 1.3 + ph[0])
                    self.px(x + i, cy + j, ramp[max(0, min(4, int(v)))], on)

    def dart(self, x, y, n, ramp, half=2, on="front"):
        """A shard flying right: its point first, lit along its top."""
        ramp = self.ramp(ramp)
        for i in range(n):
            r = min(half, (n - 1 - i) // 2, i + 1)
            for j in range(-r, r + 1):
                self.px(x + i, y + j, ramp[0 if j == -r and i < n - 2 else 1 if j < 0 else 2 if j == 0 else 3], on)

    def stamp(self, rows, colours, x, y, on="front", flip=False):
        """A small picture, a letter a pixel, its upper left at (x, y)."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row[::-1] if flip else row):
                if ch in colours:
                    self.px(x + i, y + j, colours[ch], on)

    def skull(self, x, y, on="front", eye=None):
        """A little skull, its middle at (x, y)."""
        c = {"w": "#fffbe8", "b": "#d8cfae", "d": "#8c8264", "k": eye or "#1c1420"}
        self.stamp((" www ", "wwwbb", "wkbkb", "bbkbd", " bdb "), c, int(x) - 2, int(y) - 2, on)

    def trailed(self, x, y, r, ramp, length=9, seed=1, skull=False, on="front"):
        """A bolt flying right with its tail behind it."""
        for k in range(int(length), 0, -1):
            t = k / length
            half = r * (1 - t) * .95
            wob = math.sin(k * .9 + seed) * t * 1.2
            for j in range(-int(half), int(half) + 1):
                self.px(x - k, y + j + wob, self.ramp(ramp)[min(4, 1 + int(t * 3 + abs(j) / max(1, half)))], on)
        self.ball(x, y, r, ramp, on)
        if skull:
            self.skull(x, y, on)

    def cracks(self, n=5, seed=1, ramp=SOUL):
        """Splits in the body with a light in them, in the same places at every step."""
        rnd = random.Random(seed)
        done = tries = 0
        while done < n and tries < 200:
            tries += 1
            x, y = rnd.randint(OX + 4, OX + 27), rnd.randint(OY + 8, OY + 28)
            line = [(x, y)]
            for _ in range(rnd.randint(2, 4)):
                x, y = x + rnd.choice((-1, 0, 1)), y + 1
                line.append((x, y))
            if all(self.solid(a + i, b + j) for a, b in line for i, j in ((0, 0), (1, 0), (-1, 0), (0, 1))):
                for a, b in line:
                    self.tint(a + 1, b, ramp[4], .7)
                    self.tint(a, b, ramp[1], .9)
                done += 1

    def done(self):
        out = self.back
        out.alpha_composite(self.body)
        out.alpha_composite(self.front)
        return out


def poses(strip):
    """A boss's own row of seven cells as its five poses, the last twice as wide. An 8x8 one stands at the
    middle of a 16x16 one's foot."""
    n = strip.height
    if n == 8:
        big = Image.new("RGBA", (112, 16), CLEAR)
        for k in range(6):
            big.paste(strip.crop((k * 8, 0, k * 8 + (16 if k == 5 else 8), 8)), (k * 16 + 4, 8))
        strip = big
    return [strip.crop((x, 0, x + w, 16)) for x, w in ((0, 16), (16, 16), (32, 16), (64, 16), (80, 32))]


def row(frames):
    """Five drawn poses as a sheet's row of seven cells."""
    out = Image.new("RGBA", (CELL * 7, CELL), CLEAR)
    for im, cell in zip(frames, (0, 1, 2, 4, 5)):
        out.paste(im, (cell * CELL, 0))
    return out
