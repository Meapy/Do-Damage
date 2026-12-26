"""The Elder dungeons' floors as pictures many squares wide (tools/elder/tiles.py cuts them up and lays them by
position, `<Mosaic>`): stones bigger than a square, cut in relief and lit from the top left, a carving across
several of them, growth and drifts that run on. Each repeats without a seam: every measure here goes round the
picture's edges. They stay darker and quieter than what's fought on them.

A painter is `fn() -> array (16 h, 16 w, 4)`. Stone starts as levels, 0 (the joints) to 6 (a lit edge), and is
baked into its ramp; what grows or shines on it goes on after."""
import functools
import math

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

TAU = math.tau
BLACK, WHITE = (0, 0, 0), (255, 255, 255)


def c(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def mix(a, b, f):
    return tuple(int(round(x + (y - x) * f)) for x, y in zip(a, b))


def ramp(base, dark, light):
    return [mix(dark, BLACK, .5), dark, mix(dark, base, .55), base, mix(base, light, .5), light, mix(light, WHITE, .3)]


def noise(w, h, cell, seed):
    """Smooth, 0 to 1, going round at the edges."""
    g = np.random.default_rng(seed).random((h // cell, w // cell))
    y, x = np.mgrid[0:h, 0:w] / cell
    ix, iy = x.astype(int), y.astype(int)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = lambda j, i: g[j % g.shape[0], i % g.shape[1]]
    return (a(iy, ix) * (1 - fx) + a(iy, ix + 1) * fx) * (1 - fy) + (a(iy + 1, ix) * (1 - fx) + a(iy + 1, ix + 1) * fx) * fy


def cloud(w, h, seed, big=16):
    v = noise(w, h, big, seed) * .55 + noise(w, h, big // 2, seed + 1) * .3 + noise(w, h, max(2, big // 4), seed + 2) * .15
    return (v - v.min()) / (v.max() - v.min())


def grain(w, h, seed):
    return np.random.default_rng(seed).random((h, w))


def around(fn, m):
    """A measure of a picture that goes round at its edges."""
    h, w = m.shape
    return fn(np.tile(m, (3, 3)))[h:2 * h, w:2 * w]


def away(m):
    """How far each pixel is from the mask."""
    return around(ndimage.distance_transform_edt, ~m) if m.any() else np.full(m.shape, 99.0)


def alone(w, h, seed=0):
    """A patch of its own in the middle of every square, 1 to 0 and never at the edges: for a ground laid a
    square here and a square there."""
    out = np.zeros((h, w))
    rng = np.random.default_rng(seed + 77)
    y, x = np.mgrid[0:16, 0:16]
    for ty in range(0, h, 16):
        for tx in range(0, w, 16):
            cx, cy, a, b, q = 6.5 + rng.random() * 2, 6.5 + rng.random() * 2, rng.random() * TAU, rng.random() * TAU, 5.2 + rng.random() * 1.8
            t = np.arctan2(y - cy, x - cx)
            r = np.hypot(x - cx, y - cy) / (q * (1 + .22 * np.sin(2 * t + a) + .16 * np.sin(5 * t + b)))
            edge = np.minimum(np.minimum(x, 15 - x), np.minimum(y, 15 - y))
            out[ty:ty + 16, tx:tx + 16] = np.where(edge > 0, np.clip(1.5 - r, 0, 1), 0)
    return out


def seam(v):
    """Where a field changes sign: a line a pixel wide that never breaks."""
    q = v > 0
    return (q != roll(q, 1, 0)) | (q != roll(q, 0, 1))


def roll(a, dx, dy):
    return np.roll(np.roll(a, dx, 1), dy, 0)


CALM = .4           # how much of its contrast a floor gives up, so that monsters and shots stand out on it


def calm(rgb, k=CALM):
    """A picture drawn in towards its own blurred self: every edge, crack and light in it softer by `k`."""
    rgb = np.asarray(rgb, float)
    soft = ndimage.gaussian_filter(rgb, (5, 5, 0), mode="wrap")
    return rgb * (1 - k) + soft * k


def dimmed(rgb):
    """Its strong bright colours (gold, a red rug, lava) brought down; what's grey, pale or dark stays."""
    rgb = np.asarray(rgb, float)
    top = rgb.max(-1, keepdims=True)
    vivid = (top - rgb.min(-1, keepdims=True)) / np.maximum(top, 1)
    return rgb * (1 - .75 * vivid * np.clip(top - 120, 0, None) / np.maximum(top, 1))


class Floor:
    def __init__(self, w, h, colours, seed):
        self.w, self.h, self.seed = w * 16, h * 16, seed
        self.ramp = ramp(*colours) if len(colours) == 3 else list(colours)
        self.L = np.full((self.h, self.w), 3.0)
        self.joint = np.zeros((self.h, self.w), bool)
        self.rgb = None

    # -- stone, before it's baked
    def ashlar(self, sizes, fixed=(), unit=8, tone=1.0, seed=0):
        """Squared stones of many sizes (in units), biggest first where there's room; `fixed` ones laid before."""
        gw, gh = self.w // unit, self.h // unit
        rng = np.random.default_rng(self.seed * 31 + seed)
        taken = np.full((gh, gw), -1)
        rects = []

        def lay(x, y, a, b):
            for j in range(b):
                for i in range(a):
                    taken[(y + j) % gh, (x + i) % gw] = len(rects)
            rects.append((x * unit, y * unit, a * unit, b * unit))
        for r in fixed:
            lay(*r)
        n = len(rects)
        for y in range(gh):
            for x in range(gw):
                if taken[y, x] >= 0:
                    continue
                order = list(sizes)
                rng.shuffle(order)
                for a, b in order + [(1, 1)]:
                    if all(taken[(y + j) % gh, (x + i) % gw] < 0 for j in range(b) for i in range(a)):
                        lay(x, y, a, b)
                        break
        self.stones(rects, tone, rng, n)
        return rects

    def stones(self, rects, tone, rng, plain=0):
        for k, (x0, y0, w, h) in enumerate(rects):
            t = 0 if k < plain else (rng.random() - .5) * 1.5 * tone
            slope = (rng.random() - .5) * .5
            y, x = np.mgrid[0:h, 0:w]
            q = np.full((h, w), 3 + t) + slope * (x - w / 2) / w
            q[(x == 1) | (y == 1)] += 1.6
            q[((x == 2) | (y == 2)) & (x > 1) & (y > 1)] += .45
            q[(x == w - 1) | (y == h - 1)] -= 1.2
            q[((x == w - 2) | (y == h - 2)) & (x < w - 1) & (y < h - 1)] -= .4
            j = (x == 0) | (y == 0)
            for cx, cy in ((1, 1), (w - 1, 1), (1, h - 1), (w - 1, h - 1)):
                j[cy, cx] |= rng.random() < .8
            q[1, 1] = q[1, 2]
            if rng.random() < .3 and w > 8 and h > 8 and k >= plain:       # a corner knocked off it
                n = 2 + int(rng.random() * 3)
                far_x, far_y = rng.random() < .5, rng.random() < .5
                d = ((w - 1 - x) if far_x else x - 1) + ((h - 1 - y) if far_y else y - 1)
                j |= d < n
                q[d == n] += -1 if far_x and far_y else 1
            q[j] = 0
            yy, xx = (y + y0) % self.h, (x + x0) % self.w
            self.L[yy, xx] = q
            self.joint[yy, xx] = j

    def cobbles(self, cell, seed=0, tone=1.0, gap=1.1):
        """Rounded stones, each as it was found."""
        rng = np.random.default_rng(self.seed * 17 + seed)
        gw, gh = self.w // cell, self.h // cell
        pts = [((i + .5 * (j % 2) + .25 + rng.random() * .5) * cell, (j + .2 + rng.random() * .6) * cell, rng.random()) for j in range(gh) for i in range(gw)]
        y, x = np.mgrid[0:self.h, 0:self.w]
        d = np.stack([np.hypot((x - a + self.w / 2) % self.w - self.w / 2, ((y - b + self.h / 2) % self.h - self.h / 2) * 1.12) for a, b, _ in pts])
        o = np.argsort(d, 0)[:2]
        d0, d1 = np.take_along_axis(d, o, 0)
        k = o[0]
        t = np.array([p[2] for p in pts])[k]
        px, py = np.array([p[0] for p in pts])[k], np.array([p[1] for p in pts])[k]
        dx, dy = (x - px + self.w / 2) % self.w - self.w / 2, (y - py + self.h / 2) % self.h - self.h / 2
        self.joint = d1 - d0 < gap
        near = d1 - d0
        self.L = 3 + (t - .5) * 1.4 * tone - (dx + dy) / cell * 2.6 - np.where(near < gap + 1.3, .5, 0)
        self.L[self.joint] = .2
        return k

    def flags(self, size, tone=.8, seed=0):
        """Big square slabs, all alike."""
        rng = np.random.default_rng(self.seed * 7 + seed)
        self.stones([(x, y, size, size) for y in range(0, self.h, size) for x in range(0, self.w, size)], tone, rng)

    def planks(self, high=8, seed=0, tone=1.0, ends=(24, 56), nails=True):
        """Boards lying across, their ends staggered, grain and knots in them."""
        rng = np.random.default_rng(self.seed * 13 + seed)
        self.nails = []
        for y0 in range(0, self.h, high):
            x, cuts = int(rng.random() * 40), []
            end = x + self.w
            while x < end:
                n = int(rng.integers(ends[0], ends[1]))
                n = end - x if end - x - n < ends[0] else n
                cuts.append((x, n))
                x += n
            for x0, n in cuts:
                t = (rng.random() - .5) * 1.7 * tone
                y, x = np.mgrid[0:high, 0:n]
                s = rng.random() * 99
                q = 3 + t + .55 * np.sin((y * 2.2 + 1.5 * np.sin(x * .07 + s) + s)) + .3 * np.sin(x * .16 + y * 1.7 + s)
                if n > 26 and rng.random() < .55:
                    kx, ky = rng.integers(8, n - 8), high / 2
                    d = np.hypot((x - kx) * .55, y - ky)
                    q = np.where(d < 3.2, 3 + t - 1.4 + .9 * np.sin(d * 3), q)
                q[y == 1] += 1.1
                q[y == high - 1] -= 1.1
                q[x == 1] += .7
                q[x == n - 1] -= .8
                j = (y == 0) | (x == 0)
                q[j] = 0
                yy, xx = (y + y0) % self.h, (x + x0) % self.w
                self.L[yy, xx] = q
                self.joint[yy, xx] = j
                if nails:
                    self.nails += [((x0 + a) % self.w, (y0 + b) % self.h) for a in (2, n - 3) for b in (2, high - 2)]

    def rough(self, k=.5, big=16, pits=.012):
        """Uneven, worn, pitted."""
        m = ~self.joint
        self.L += np.where(m, (cloud(self.w, self.h, self.seed + 40, big) - .5) * 2.4 * k + (grain(self.w, self.h, self.seed + 41) - .5) * .7 * k, 0)
        p = (grain(self.w, self.h, self.seed + 42) < pits) & m & roll(m, 1, 1)
        self.L[p] -= 1.7
        self.L[roll(p, 1, 1) & m] += .9

    def cracks(self, n, seed=0, long=26, fork=.12):
        """Cracks that run on over whatever they meet; the mask of them."""
        rng = np.random.default_rng(self.seed * 5 + seed)
        m = np.zeros((self.h, self.w), bool)
        todo = [(rng.random() * self.w, rng.random() * self.h, rng.random() * TAU, long * (.6 + rng.random() * .8)) for _ in range(n)]
        while todo:
            x, y, a, left = todo.pop()
            while left > 0:
                m[int(y) % self.h, int(x) % self.w] = True
                x += math.cos(a)
                y += math.sin(a)
                a += (rng.random() - .5) * 1.0
                left -= 1
                if left > 8 and rng.random() < fork:
                    todo.append((x, y, a + (1 if rng.random() < .5 else -1) * (.7 + rng.random() * .5), left * .5))
        self.L[m] = np.minimum(self.L[m], .5)
        e = roll(m, 1, 1) & ~m & ~self.joint
        self.L[e] += 1.1
        return m

    def cracked(self, seed=0):
        """Every square broken by itself: a star of cracks that stops short of its edges."""
        rng = np.random.default_rng(self.seed * 5 + seed)
        m = np.zeros((self.h, self.w), bool)
        for ty in range(0, self.h, 16):
            for tx in range(0, self.w, 16):
                cx, cy, a0 = 5 + rng.random() * 6, 5 + rng.random() * 6, rng.random() * TAU
                arms = 3 + int(rng.random() * 2)
                for k in range(arms):
                    x, y, a = cx, cy, a0 + k * TAU / arms + (rng.random() - .5) * .8
                    for i in range(14):
                        if not (0 <= x < 16 and 0 <= y < 16):
                            break
                        m[ty + int(y), tx + int(x)] = True
                        x += math.cos(a)
                        y += math.sin(a)
                        a += (rng.random() - .5) * .9
        self.L[m] = np.minimum(self.L[m], .5)
        self.L[roll(m, 1, 1) & ~m & ~self.joint] += 1.1
        return m

    def carve(self, mask, x, y, deep=1.7):
        """Something cut into the stone, its far side catching the light."""
        m = np.zeros((self.h, self.w), bool)
        n, k = mask.shape
        yy, xx = np.mgrid[0:n, 0:k]
        m[(yy + y) % self.h, (xx + x) % self.w] = mask
        self.L[m] -= deep * .75
        self.L[m & ~roll(m, 1, 1)] -= .5
        self.L[roll(m, 1, 1) & ~m & ~self.joint] += .8
        return m

    def bake(self, step=.5):
        lv = np.clip(np.round(self.L / step) * step, 0, len(self.ramp) - 1)
        r = np.array(self.ramp, float)
        i = np.minimum(lv.astype(int), len(r) - 2)
        f = (lv - i)[..., None]
        self.rgb = r[i] * (1 - f) + r[i + 1] * f
        return self

    # -- on top of it
    def lay(self, m, colour, f=1.0):
        f = np.asarray(f, float)
        f = (np.where(m, f, 0) if f.ndim else m * f)[..., None]
        self.rgb = self.rgb * (1 - f) + np.array(colour, float) * f

    def shine(self, m, core, halo, reach=4, strong=.55):
        """Light coming up through it, falling off over the stone beside."""
        d = away(m)
        f = np.clip(1 - d / reach, 0, 1) ** 1.6 * strong * .5
        self.lay(d < reach, halo, np.round(f * 8) / 8)
        self.lay(m, mix(core, halo, .45), .85)

    def grow(self, colours, amount, seed=0, hug=.16, big=16, leaf=True, spots=False):
        """Moss and the like, thickest along the joints."""
        r = ramp(*colours)
        v = cloud(self.w, self.h, self.seed + 70 + seed, big) + hug * np.clip(1 - away(self.joint) / 3, 0, 1) + (grain(self.w, self.h, self.seed + 71 + seed) - .5) * .12
        if spots:
            v = v * .22 + 1.02 * alone(self.w, self.h, seed + self.seed) - .1
        m = v > 1 - amount
        m = around(lambda q: ndimage.binary_opening(q, np.ones((2, 2))), m)
        self.lay(roll(m, 1, 1) & ~m, BLACK, .4)
        t = 2.6 + 2.2 * (cloud(self.w, self.h, seed + 5, 8) - .5) + (1.1 * (grain(self.w, self.h, seed + 6) - .5) if leaf else 0)
        t = t + np.where(m & ~roll(m, 1, 1), 1.4, 0) - np.where(m & ~roll(m, -1, -1), .9, 0)
        i = np.clip(np.round(t), 1, 6).astype(int)
        self.rgb = np.where(m[..., None], np.array(r, float)[i], self.rgb)
        return m

    def drift(self, colours, amount, seed=0, big=32, spots=False):
        """Sand blown over it, rippled, deepest in the hollows."""
        r = ramp(*colours)
        v = cloud(self.w, self.h, self.seed + 90 + seed, big)
        if spots:
            v = v * .22 + 1.02 * alone(self.w, self.h, seed + self.seed) - .1
        m = v > 1 - amount
        y, x = np.mgrid[0:self.h, 0:self.w]
        t = 3 + 1.1 * np.sin((x * 1 + y * 3) * TAU / 32 + 5 * v) * np.clip((v - 1 + amount) * 8, 0, 1) + (grain(self.w, self.h, seed + 3) - .5) * .7
        t = t + np.where(m & ~roll(m, 1, 1), 1.3, 0)
        self.lay(roll(m, 1, 1) & ~m, BLACK, .35)
        i = np.clip(np.round(t * 2) / 2, 1, 5.5)
        rr = np.array(r, float)
        a = i.astype(int)
        q = rr[a] * (1 - (i - a))[..., None] + rr[a + 1] * (i - a)[..., None]
        self.rgb = np.where(m[..., None], q, self.rgb)

    def pool(self, colours, amount, seed=0, big=32, spots=False):
        """Something spilled, glossy."""
        r = [np.array(q, float) for q in ramp(*colours)]
        v = cloud(self.w, self.h, self.seed + 60 + seed, big) + (grain(self.w, self.h, seed + 8) - .5) * .03
        if spots:
            v = v * .2 + 1.0 * alone(self.w, self.h, seed + self.seed) - .08
        m = v > 1 - amount
        rng = np.random.default_rng(seed + 11)
        for _ in range(self.w * self.h // 260):
            x, y = int(rng.random() * self.w), int(rng.random() * self.h)
            if v[y, x] > .82 - amount:
                m[y, x] = True
                if rng.random() < .4:
                    m[y, (x + 1) % self.w] = m[(y + 1) % self.h, x] = m[(y + 1) % self.h, (x + 1) % self.w] = True
        self.lay(m, r[2], .86)
        self.lay(m & ~roll(m, -1, -1), r[1], .9)
        self.lay(m & ~roll(m, 1, 1), r[4], .8)
        s = m & roll(m, 2, 2) & ~roll(m, 3, 3)
        self.lay(s, r[5], .45)
        return m

    def put(self, x, y, rows, key, shadow=.5):
        """A little thing lying on it, drawn by hand."""
        pts = [(i, j, q) for j, row in enumerate(rows) for i, q in enumerate(row) if q in key]
        on = {(i, j) for i, j, _ in pts}
        for i, j, _ in pts:
            if (i + 1, j + 1) not in on:
                a, b = (y + j + 1) % self.h, (x + i + 1) % self.w
                self.rgb[a, b] = self.rgb[a, b] * (1 - shadow)
        for i, j, q in pts:
            self.rgb[(y + j) % self.h, (x + i) % self.w] = key[q]

    def scatter(self, things, n, seed=0, apart=14):
        """`things`: [(rows, key), ...], `n` of them strewn about."""
        rng = np.random.default_rng(self.seed * 3 + seed + 1)
        n = (n + 1) // 2
        at = []
        for _ in range(n * 12):
            x, y = int(rng.random() * self.w), int(rng.random() * self.h)
            if all(math.hypot((x - a + self.w / 2) % self.w - self.w / 2, (y - b + self.h / 2) % self.h - self.h / 2) >= apart for a, b in at):
                at.append((x, y))
                rows, key = things[int(rng.random() * len(things))]
                if rng.random() < .5:
                    rows = [r[::-1] for r in rows]
                self.put(x, y, rows, key)
                if len(at) == n:
                    break

    def rim(self, m):
        return m & ~around(lambda q: ndimage.binary_erosion(q), m)

    def image(self):
        out = np.full((self.h, self.w, 4), 255, np.uint8)
        out[..., :3] = np.clip(np.round(self.rgb), 0, 255)
        return out


# ------------------------------------------------------------------------------------------------
# what's carved: `sign(n, fn)`, fn drawing in -1..1


def sign(n, fn, m=None):
    k = 8
    img = Image.new("L", (n * k, n * k))
    d = ImageDraw.Draw(img)

    class Pen:
        def _p(self, pts):
            return [((x + 1) * n * k / 2, (y + 1) * n * k / 2) for x, y in pts]

        def poly(self, pts, on=1):
            d.polygon(self._p(pts), fill=255 * on)

        def line(self, pts, w, on=1):
            p = self._p(pts)
            r = w * n * k / 4
            d.line(p, fill=255 * on, width=max(1, int(r * 2)), joint="curve")
            for x, y in p:
                d.ellipse((x - r, y - r, x + r, y + r), fill=255 * on)

        def disc(self, x, y, r, on=1, ry=None):
            ry = ry or r
            (a, b), (e, f) = self._p([(x - r, y - ry), (x + r, y + ry)])
            d.ellipse((a, b, e, f), fill=255 * on)

        def ring(self, x, y, r, w):
            self.line([(x + r * math.cos(k * TAU / 60), y + r * math.sin(k * TAU / 60)) for k in range(62)], w)
    fn(Pen())
    return np.array(img.resize((n, n), Image.BOX)) > 112


def rays(p, n, r0, r1, w, turn=0.0):
    for k in range(n):
        a = k * TAU / n + turn
        x, y = math.cos(a), math.sin(a)
        p.poly([(r0 * x - w * y, r0 * y + w * x), (r1 * x, r1 * y), (r0 * x + w * y, r0 * y - w * x)])


def s_sun(p):
    rays(p, 12, .48, .96, .11)
    p.disc(0, 0, .52); p.disc(0, 0, .4, 0); p.disc(0, 0, .28)
    p.poly([(-.2, 0), (0, -.13), (.2, 0), (0, .13)], 0); p.disc(0, 0, .08)


def s_scarab(p):
    for s in (-1, 1):
        p.line([(s * .3, -.1), (s * .72, -.34), (s * .66, -.66)], .13)
        p.line([(s * .34, .16), (s * .8, .16), (s * .9, .44)], .13)
        p.line([(s * .28, .42), (s * .6, .62), (s * .56, .92)], .13)
    p.disc(0, .2, .44, ry=.6); p.disc(0, -.46, .3, ry=.24); p.disc(0, -.8, .17)
    p.line([(-.5, -.2), (.5, -.2)], .07, 0); p.line([(0, -.18), (0, .8)], .07, 0)


def s_coil(p):
    pts = []
    for i in range(80):
        u = i / 79
        a = u * TAU * 2.35 + .5
        r = .1 + .74 * u
        pts.append((r * math.cos(a), r * math.sin(a)))
    p.line(pts, .25)
    x, y = pts[-1]
    p.poly([(x - .2, y - .12), (x + .02, y - .3), (x + .24, y - .1), (x + .14, y + .3), (x - .08, y + .3)])
    p.disc(x + .02, y, .07, 0)


def s_skull(p):
    p.disc(0, -.2, .62, ry=.56); p.poly([(-.36, .1), (.36, .1), (.3, .72), (-.3, .72)])
    p.disc(-.26, -.12, .17, 0); p.disc(.26, -.12, .17, 0); p.poly([(0, .1), (.09, .3), (-.09, .3)], 0)
    for x in (-.15, 0, .15):
        p.line([(x, .5), (x, .72)], .045, 0)


def s_grave(p):
    s_skull(p)
    for s in (-1, 1):
        p.line([(-.8 * s, .62), (-.44 * s, .74)], .16)


def s_star(p):
    p.ring(0, 0, .86, .1); p.ring(0, 0, .62, .05)
    pts = [(.8 * math.cos(-TAU / 4 + k * 2 * TAU / 5), .8 * math.sin(-TAU / 4 + k * 2 * TAU / 5)) for k in range(6)]
    p.line(pts, .085)


def s_crown(p):
    p.poly([(-.8, .5), (-.86, -.4), (-.44, .06), (0, -.72), (.44, .06), (.86, -.4), (.8, .5)])
    p.line([(-.76, .72), (.76, .72)], .14)
    for x, y in ((-.86, -.5), (0, -.82), (.86, -.5)):
        p.disc(x, y, .12)
    for x in (-.42, 0, .42):
        p.disc(x, .3, .1, 0)


def s_eye(p):
    for k in range(9):
        a = -TAU / 2 * (k + .5) / 9
        p.line([(.7 * math.cos(a), .46 * math.sin(a)), (.98 * math.cos(a), .84 * math.sin(a))], .06)
    up = [(-.92 + 1.84 * i / 20, -.52 * math.sin(math.pi * i / 20)) for i in range(21)]
    lo = [(-.92 + 1.84 * i / 20, .46 * math.sin(math.pi * i / 20)) for i in range(20, -1, -1)]
    p.poly(up + lo); p.poly([(x * .82, y * .72) for x, y in up + lo], 0); p.disc(0, -.02, .29); p.poly([(0, -.24), (.08, 0), (0, .22), (-.08, 0)], 0)


def s_cult(p):
    tri = [(0, -.92), (.86, .6), (-.86, .6), (0, -.92)]
    p.line(tri, .11); p.ring(0, .1, .36, .09); p.poly([(0, -.16), (.1, .1), (0, .36), (-.1, .1)])
    for x, q in ((-.5, .92), (0, .98), (.5, .88)):
        p.line([(x, .6), (x, q)], .07)


def s_compass(p):
    p.ring(0, 0, .66, .07)
    rays(p, 4, .08, .96, .16); rays(p, 4, .06, .6, .1, TAU / 8); p.disc(0, 0, .1, 0)


def s_knot(p):
    for k in range(4):
        a = k * TAU / 4
        p.ring(.36 * math.cos(a), .36 * math.sin(a), .4, .1)
    p.ring(0, 0, .86, .08)


def s_rune(k):
    marks = ([(-.4, -.9), (-.4, .9)], [(-.4, -.6), (.5, -.1), (-.4, .4)]), ([(0, -.9), (0, .9)], [(-.6, -.4), (0, .1), (.6, -.4)]), ([(-.5, -.9), (.5, 0), (-.5, .9)], [(0, -.45), (0, .45)]), ([(-.5, .9), (-.5, -.9), (.5, -.3), (.5, .9)],)

    def fn(p):
        for line in marks[k % 4]:
            p.line(line, .24)
    return fn


# ------------------------------------------------------------------------------------------------
# little things to lie about

BONE = {"a": c("#c8c0a4"), "b": c("#8c846c"), "k": c("#241c18")}
THINGS = {
    "bones": [(["aa...", ".ab..", "..ab.", "..abb"], BONE), ([".aaa.", "akaka", "aabab", ".aab."], BONE), (["ab", "ab", "ab"], BONE), (["aabbb", "b...."], BONE)],
    "stones": [([".aa.", "aabb", "bbbk"], None), (["ab", "bk"], None), ([".aab", "abbk"], None)],
}


def stones_of(r):
    return [(rows, {"a": r[5], "b": r[3], "k": r[1]}) for rows, _ in THINGS["stones"]]


# ------------------------------------------------------------------------------------------------
# ground that wasn't laid


def soil(w, h, colours, seed, stones=.6, roots=0, big=16):
    f = Floor(w, h, colours, seed)
    v = cloud(f.w, f.h, seed, big)
    # clods: the slope of it lit from the top left
    lumps = noise(f.w, f.h, 4, seed + 3) * .7 + noise(f.w, f.h, 8, seed + 4)
    f.L = 2.9 + (v - .5) * 2.0 + (lumps - roll(lumps, 1, 1)) * 5.2 + (grain(f.w, f.h, seed + 5) - .5) * .7
    if roots:
        m = f.cracks(roots, 3, 34, .1)
        f.L[m] = 1.0
        f.L[roll(m, 0, -1) & ~m] = 4.2
    f.bake()
    f.scatter(stones_of(f.ramp), int(w * h * stones), 1, 9)
    return f


def grass(w, h, colours, seed, tall=5, thick=1.0, big=32):
    """Tuft behind tuft, each a fan of blades with light on their tips; barer and lusher patches."""
    f = Floor(w, h, colours, seed)
    v = cloud(f.w, f.h, seed, big)
    f.L = 1.7 + (v - .5) * .8 + (grain(f.w, f.h, seed + 5) - .5) * .9
    f.bake()
    rng = np.random.default_rng(seed + 9)
    r = f.ramp
    pts = sorted(((rng.random() * f.h, rng.random() * f.w) for _ in range(int(f.w * f.h / 27 * thick))))
    for y, x in pts:
        t = v[int(y), int(x)]
        lv = 1.9 + t * 1.5 + rng.random() * 1.1
        f.rgb[int(y + 1) % f.h, int(x) % f.w] = r[0]
        f.rgb[int(y + 1) % f.h, int(x + 1) % f.w] = r[1]
        for lean, k in ((-.75, .7), (.7, .75), (-.3, .95), (.25, 1.0)):
            n = max(2, int(tall * k * (.6 + .4 * rng.random()) + .5))
            for i in range(n):
                u = i / max(1, n - 1)
                q = int(min(5, max(1, round(lv - 1.1 + 2.3 * u + (.5 if lean < 0 else -.3)))))
                f.rgb[int(y - i) % f.h, int(x + lean * i * (.6 + .5 * u)) % f.w] = r[q]
    f.v = v
    return f


def flowers(f, cols, n, seed, leaf=None):
    things = []
    for q in cols:
        k = {"a": mix(q, WHITE, .35), "b": q, "o": c("#e8c040") if not leaf else mix(q, BLACK, .4), "g": f.ramp[1]}
        things += [([".a.", "aob", ".b."], k), (["ab", "b."], k), ([".a.a.", "aobob", ".b.b."], k)] if not leaf else [(["ab.", ".bo"], k), (["a", "b"], k), ([".ab", "bo."], k)]
    f.scatter(things, n, seed, 7)


def dunes(w, h, colours, seed, waves=3, bend=1.0):
    f = Floor(w, h, colours, seed)
    y, x = np.mgrid[0:f.h, 0:f.w]
    v = cloud(f.w, f.h, seed, 32)
    ph = (y * waves * w + x * w) * TAU / f.w + 7 * bend * v
    s = np.sin(ph) + .35 * np.sin(2 * ph + .8)
    f.L = 3 + s * 1.15 * (.35 + v) + (v - .5) * 1.2 + (grain(f.w, f.h, seed + 5) - .5) * .75
    f.bake()
    return f


def snow(w, h, colours, seed):
    """Drifts, each with a sharp lip where the wind left off."""
    f = Floor(w, h, colours, seed)
    v = noise(f.w, f.h, 32, seed) * .65 + noise(f.w, f.h, 16, seed + 1) * .35
    y, x = np.mgrid[0:f.h, 0:f.w]
    q = (v * 3 + (x * 1 + y * 2) / f.w * 2) % 1
    f.L = 2.5 + q * 1.9 + (grain(f.w, f.h, seed + 5) - .5) * .5
    f.L[q > .94] = 4.9
    f.L[q < .07] = 1.9
    f.bake()
    rng = np.random.default_rng(seed + 2)
    for _ in range(w * h):
        x, y = int(rng.random() * f.w), int(rng.random() * f.h)
        f.rgb[y, x] = WHITE
        if rng.random() < .25:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                f.rgb[(y + dy) % f.h, (x + dx) % f.w] = f.ramp[6]
    return f


def web(w, h, seed, cell, wide=1.0):
    """Where the cells of a net meet: 0 on its lines, growing inwards."""
    rng = np.random.default_rng(seed)
    gw, gh = w // cell, h // cell
    y, x = np.mgrid[0:h, 0:w]
    wx = x + 3.2 * np.sin((y + 3 * np.sin(x * TAU / 32)) * TAU / 32)
    wy = y + 3.2 * np.sin((x + 3 * np.sin(y * TAU / 32)) * TAU / 32)
    pts = [((i + rng.random()) * cell, (j + rng.random()) * cell) for j in range(gh) for i in range(gw)]
    d = np.sort(np.stack([np.hypot((wx - a + w / 2) % w - w / 2, (wy - b + h / 2) % h - h / 2) for a, b in pts]), 0)
    return (d[1] - d[0]) * wide


def ice(w, h, deep, ice_, shine, seed):
    f = Floor(w, h, [mix(deep, BLACK, .45), mix(deep, BLACK, .2), deep, mix(deep, ice_, .4), mix(deep, ice_, .75), ice_, mix(ice_, WHITE, .4)], seed)
    v = cloud(f.w, f.h, seed, 32)
    y, x = np.mgrid[0:f.h, 0:f.w]
    sheen = np.sin((x + y) * TAU / 64 + 3 * v)
    f.L = 1.2 + v * 3.0 + np.where(sheen > .82, .9, 0) + np.where(np.abs(sheen - .6) < .06, .6, 0)
    # plates, frozen together again: broad white seams, and hair cracks off them
    n = web(f.w, f.h, seed + 7, 32)
    f.bake()
    f.lay(n < 2.6, ice_, .35)
    f.lay(n < 1.1, shine, .85)
    f.lay(roll(n < 1.1, 1, 1) & (n >= 1.1), mix(deep, BLACK, .3), .6)
    q = Floor(w, h, (deep, deep, deep), seed)
    m = q.cracks(w * h // 5, 2, 18, .2)
    f.lay(m, shine, .6)
    f.lay(roll(m, 1, 1) & ~m, mix(deep, BLACK, .3), .4)
    # air caught in it
    f.scatter([([".a.", "a.b", ".b."], {"a": shine, "b": ice_}), (["a"], {"a": shine}), (["ab", "b."], {"a": WHITE, "b": ice_})], w * h // 2, 4, 9)
    return f


# ------------------------------------------------------------------------------------------------
# what flows: a wide picture under every square (it runs on), and often a second one moving over it


def molten(w, h, seed, cols):
    """The melt: slow bright currents."""
    f = Floor(w, h, cols, seed)
    a = web(f.w, f.h, seed, 16)
    v = cloud(f.w, f.h, seed + 1, 32)
    f.L = 5.2 - np.clip(a, 0, 9) * .5 - (1 - v) * 1.7 + (grain(f.w, f.h, seed) - .5) * .4
    return f.bake().image()


def crust(w, h, seed, cols, cover=.55, cell=16):
    """The skin on it, broken into rafts; nothing between them."""
    f = Floor(w, h, cols, seed)
    a = web(f.w, f.h, seed + 20, cell)
    v = cloud(f.w, f.h, seed + 21, 16)
    m = (a > 3.0) & (v > 1 - cover - .1)
    m = around(lambda q: ndimage.binary_opening(q, np.ones((3, 3))), m)
    lump = noise(f.w, f.h, 8, seed + 22)
    d = away(~m)
    f.L = 1.7 + (lump - roll(lump, 1, 1)) * 5 + (grain(f.w, f.h, seed + 5) - .5) * .8
    f.L[m & ~roll(m, 1, 1)] = 3.6
    f.bake()
    f.lay(m & (d < 2) & roll(m, 1, 1), cols[6], .8)     # its underside, still hot
    f.lay(m & (d >= 2) & (d < 3.2), cols[5], .35)
    out = f.image()
    out[~m] = 0
    return out


def water(w, h, seed, deep, mid, light, cell=16):
    """Deep water, light wandering through it."""
    f = Floor(w, h, [mix(deep, BLACK, .3), deep, mix(deep, mid, .4), mix(deep, mid, .75), mid, mix(mid, light, .4), mix(mid, light, .75)], seed)
    a = web(f.w, f.h, seed, cell)
    v = cloud(f.w, f.h, seed + 1, 32)
    f.L = 1.2 + v * 2.3 + np.clip(2.6 - a, 0, 2.6) * .75
    return f.bake().image()


def glints(w, h, seed, light, cell=16, strong=.5):
    """The net of light on the water, and where the sun catches it."""
    W, H = w * 16, h * 16
    a = web(W, H, seed, cell)
    v = cloud(W, H, seed + 1, 32)
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = light
    f = np.where(a < 1.2, strong, np.where(a < 2.4, strong * .36, 0)) * np.where(v > .4, 1, .3)
    out[..., 3] = np.round(f * 255)
    rng = np.random.default_rng(seed + 3)
    for _ in range(w * h // 2):
        x, y, n = int(rng.random() * W), int(rng.random() * H), int(2 + rng.random() * 3)
        for i in range(n):
            out[y, (x + i) % W] = (*mix(light, WHITE, .6), 230)
    return out


def deep_void(w, h, seed, dark, glow, hot):
    """What the void is made of: slow arms of light, very far down."""
    f = Floor(w, h, [mix(dark, BLACK, .55), dark, mix(dark, glow, .22), mix(dark, glow, .45), mix(dark, glow, .75), glow, mix(glow, hot, .5)], seed)
    v = cloud(f.w, f.h, seed, 32)
    a = web(f.w, f.h, seed + 2, 32)
    fold = np.abs(np.sin(v * 9 + noise(f.w, f.h, 16, seed + 5) * 4))
    f.L = .4 + v * 2.2 + (1 - fold) ** 3 * 2.3 + np.clip(2 - a, 0, 2) * .35
    f.bake()
    rng = np.random.default_rng(seed + 4)
    for _ in range(w * h * 2):
        x, y = int(rng.random() * f.w), int(rng.random() * f.h)
        f.rgb[y, x] = mix(glow, hot, .5) if rng.random() < .7 else WHITE
    return f.image()


def drifting(w, h, seed, hot, cool):
    """What floats up out of it: motes, stars, and now and then an eye that opens."""
    out = np.zeros((h * 16, w * 16, 4), np.uint8)
    H, W = h * 16, w * 16
    rng = np.random.default_rng(seed)

    def put(x, y, rows, key):
        for j, row in enumerate(rows):
            for i, q in enumerate(row):
                if q in key:
                    out[(y + j) % H, (x + i) % W] = key[q]
    k = {"a": (*WHITE, 255), "b": (*hot, 235), "c": (*hot, 110), "d": (*cool, 150), "k": (12, 4, 24, 255)}
    things = [(["..c..", "..b..", "cbabc", "..b..", "..c.."], 3), ([".c.", "cbc", ".c."], 6), (["b"], 9), (["d", "d", "c"], 5), ([".dd.", "d..d", ".dd."], 2),
              (["..ccccc..", ".cbbbbbc.", "cbbakabbc", "cbbakabbc", ".cbbbbbc.", "..ccccc.."], 1)]
    pool = [t for t, n in things for _ in range(n)]
    at = []
    for _ in range(999):
        x, y = int(rng.random() * W), int(rng.random() * H)
        if all(math.hypot((x - a + W / 2) % W - W / 2, (y - b + H / 2) % H - H / 2) > 13 for a, b in at):
            at.append((x, y))
            put(x, y, pool[int(rng.random() * len(pool))], k)
            if len(at) >= w * h * .7:
                break
    return out


# ------------------------------------------------------------------------------------------------
# overlays of one square, laid over a floor's own picture at each position


def gold_line(rgb, sides, gold):
    """The Lost Halls' inlay along these sides of every square."""
    out = rgb.copy()
    h, w = out.shape[:2]
    y, x = np.mgrid[0:h, 0:w]
    x, y = x % 16, y % 16
    d = {"l": x, "r": 15 - x, "u": y, "d": 15 - y}
    run = {"l": y, "r": y, "u": x, "d": x}
    near = np.min([d[s] for s in sides], 0)
    for k, q, f in ((1, BLACK, .55), (2, mix(gold, WHITE, .35), 1), (3, gold, 1), (4, mix(gold, BLACK, .45), 1), (5, BLACK, .4)):
        m = near == k
        out[m, :3] = out[m, :3] * (1 - f) + np.array(q) * f
    # beads between the lines
    for s in sides:
        m = (d[s] == 3) & (run[s] % 8 == 3)
        out[m, :3] = mix(gold, WHITE, .75)
    return out


@functools.lru_cache(None)
def once(fn):
    return fn()
