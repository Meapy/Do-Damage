"""How the upper Crucible's champions are drawn (upper.py; floors VI to X, 80x80 cells): a figure is
put together from parts, back to front, each a shape with a material.

- A part is shaded as a solid: its height (rounded, bevelled or flat) gives each pixel a slope, lit
  from the upper left, and the light is cut into the few tones of its material, so it stays pixel art.
- Every part draws a dark line of its own material round itself where it lies over another, and
  throws a one-pixel shadow down and to the right, so parts read apart at the size of the game.
- Light (eyes, lightning, gems) goes on last as plain pixels, brighter than any material.

Materials run ink (the lines), dark, mid, light, high, and the glint. The client draws the outline
round the whole figure, so there is none here. Coordinates are pixels, y down; shapes may use
fractions."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

SS = 4  # shapes are cut at this many samples a pixel each way
LIGHT = np.array([-0.52, -0.66, 0.54])


def rgb(h):
    if not isinstance(h, str):
        return tuple(h)
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def ramp(*hs):
    """A material: ink, then dark to glint."""
    return [rgb(h) for h in hs]


def mix(a, b, t):
    a, b = (rgb(c) if isinstance(c, str) else c for c in (a, b))
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def spline(pts, closed=False, n=10):
    """A smooth line through the points (Catmull-Rom)."""
    p = [np.array(q, float) for q in pts]
    out = []
    count = len(p) if closed else len(p) - 1
    for i in range(count):
        if closed:
            a, b, c, d = p[i - 1], p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        else:
            a, b, c, d = p[max(0, i - 1)], p[i], p[i + 1], p[min(len(p) - 1, i + 2)]
        for k in range(n):
            t = k / n
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not closed:
        out.append(p[-1])
    return [(float(q[0]), float(q[1])) for q in out]


class Shape:
    """A mask at SS samples a pixel."""

    def __init__(self, fig, m):
        self.fig, self.m = fig, m

    def __or__(self, o):
        return Shape(self.fig, self.m | o.m)

    def __and__(self, o):
        return Shape(self.fig, self.m & o.m)

    def __sub__(self, o):
        return Shape(self.fig, self.m & ~o.m)


class Figure:
    def __init__(self, w=64, h=64, ox=0, oy=0):
        self.w, self.h = w, h
        self.ox, self.oy = ox, oy  # added to every coordinate: a pose moved about its cell
        self.ramps = []
        self.rid = np.full((h, w), -1, int)
        self.lv = np.zeros((h, w), float)
        self.over = {}  # (x, y) -> (colour, alpha), painted after the materials
        self.glow = set()  # where soft light has fallen (image() keeps it to what's solid)
        self.under = {}  # behind everything
        yy, xx = np.mgrid[0:h * SS, 0:w * SS]
        self.xs, self.ys = (xx + 0.5) / SS, (yy + 0.5) / SS

    # ---- shapes ----

    def poly(self, pts, smooth=False):
        if smooth:
            pts = spline(pts, closed=True)
        out = np.zeros(self.xs.shape, bool)
        box = self._box([q[0] for q in pts], [q[1] for q in pts], 0)
        xs, ys = self.xs[box] - self.ox, self.ys[box] - self.oy
        ins = np.zeros(xs.shape, bool)
        j = len(pts) - 1
        for i in range(len(pts)):
            (xi, yi), (xj, yj) = pts[i], pts[j]
            c = (yi > ys) != (yj > ys)
            with np.errstate(divide="ignore", invalid="ignore"):
                ins ^= c & (xs < (xj - xi) * (ys - yi) / ((yj - yi) or 1e-9) + xi)
            j = i
        out[box] = ins
        return Shape(self, out)

    def _box(self, xs, ys, pad):
        """The samples round some points, as slices."""
        lim = lambda v, n: min(max(int(v), 0), n * SS)
        return (slice(lim((min(ys) + self.oy - pad - 1) * SS, self.h), lim((max(ys) + self.oy + pad + 1) * SS, self.h)),
                slice(lim((min(xs) + self.ox - pad - 1) * SS, self.w), lim((max(xs) + self.ox + pad + 1) * SS, self.w)))

    def ell(self, cx, cy, rx, ry=None, turn=0.0):
        ry = rx if ry is None else ry
        dx, dy = self.xs - self.ox - cx, self.ys - self.oy - cy
        a = math.radians(turn)
        u, v = dx * math.cos(a) + dy * math.sin(a), -dx * math.sin(a) + dy * math.cos(a)
        return Shape(self, (u / rx) ** 2 + (v / ry) ** 2 <= 1)

    def limb(self, pts, widths, smooth=True):
        """A tube along the points, as wide at each as `widths` says (one number: all along)."""
        if smooth and len(pts) > 2:
            n = 8
            path = spline(pts, n=n)
        else:
            n = 1
            path = list(pts)
        if not isinstance(widths, (list, tuple)):
            widths = [widths] * len(pts)
        ws = np.interp(np.linspace(0, len(pts) - 1, len(path)), range(len(pts)), widths)
        m = np.zeros(self.xs.shape, bool)
        for (x0, y0), (x1, y1), w0, w1 in zip(path, path[1:], ws, ws[1:]):
            box = self._box((x0, x1), (y0, y1), max(w0, w1) / 2)
            xs, ys = self.xs[box] - self.ox, self.ys[box] - self.oy
            dx, dy = x1 - x0, y1 - y0
            ll = dx * dx + dy * dy or 1e-9
            t = np.clip(((xs - x0) * dx + (ys - y0) * dy) / ll, 0, 1)
            d = np.hypot(xs - x0 - t * dx, ys - y0 - t * dy)
            m[box] |= d <= (w0 + (w1 - w0) * t) / 2
        return Shape(self, m)

    def ring(self, cx, cy, r, w, ry=None, a0=0, a1=360):
        ry = r if ry is None else ry
        dx, dy = self.xs - self.ox - cx, self.ys - self.oy - cy
        d = np.hypot(dx, dy * r / ry)
        m = np.abs(d - r) <= w / 2
        if a1 - a0 < 360:
            ang = (np.degrees(np.arctan2(dy, dx)) - a0) % 360
            m &= ang <= a1 - a0
        return Shape(self, m)

    # ---- materials ----

    def _ramp(self, r):
        for i, q in enumerate(self.ramps):
            if q is r:
                return i
        self.ramps.append(r)
        return len(self.ramps) - 1

    def part(self, shape, mat, form="round", bevel=2.5, bias=0.0, gain=1.0, line=True, shadow=True, grad=None, tones=None):
        """Lay a shape down in a material. form: 'round' (a solid, domed right across), 'bevel'
        (a flat plate with rounded edges `bevel` wide), 'flat'. grad: (dx, dy, how much) lightens
        towards a direction. bias: lighter or darker overall (in tones)."""
        m = shape.m
        if not m.any():
            return set()
        cover = m.reshape(self.h, SS, self.w, SS).mean((1, 3))
        on = cover >= 0.5
        if not on.any():
            return set()
        if form == "flat":
            level = np.full(on.shape, 0.62)
        else:
            # only the pixels round it
            ry, rx = np.nonzero(cover > 0)
            y0, y1, x0, x1 = max(0, ry.min() - 1), min(self.h, ry.max() + 2), max(0, rx.min() - 1), min(self.w, rx.max() + 2)
            m = m[y0 * SS:y1 * SS, x0 * SS:x1 * SS]
            hh, ww = y1 - y0, x1 - x0
            d = ndimage.distance_transform_edt(np.pad(m, 1))[1:-1, 1:-1] / SS
            w = max(1.0, d.max() if form == "round" else bevel)
            t = np.clip(d / w, 0, 1)
            z = np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * w * (0.9 if form == "round" else 0.75)
            z = ndimage.gaussian_filter(z, SS * 0.55)
            gy, gx = np.gradient(z, 1 / SS)
            n = np.stack([-gx, -gy, np.ones_like(z)], -1)
            n /= np.linalg.norm(n, axis=-1, keepdims=True)
            lit = np.clip((n * LIGHT).sum(-1) / np.linalg.norm(LIGHT), -0.2, 1)
            lit = np.where(m, lit, 0)
            sums = lit.reshape(hh, SS, ww, SS).sum((1, 3))
            level = np.zeros(on.shape)
            level[y0:y1, x0:x1] = sums / np.maximum(1, m.reshape(hh, SS, ww, SS).sum((1, 3)))
        if grad:
            gx, gy, k = grad
            ys, xs = np.nonzero(on)
            proj = np.zeros(on.shape)
            yy, xx = np.mgrid[0:self.h, 0:self.w]
            proj = xx * gx + yy * gy
            lo, hi = proj[on].min(), proj[on].max()
            level = level + ((proj - lo) / max(1e-6, hi - lo) - 0.5) * k
        top = len(mat) - 1
        cuts = tones or (0.30, 0.56, 0.80, 0.955)
        v = (level - 0.6) * gain + 0.6 + bias * 0.2
        lv = np.ones(on.shape)
        for c in cuts[:top - 1]:
            lv += v > c
        # the line round it, where it lies over what's there, and its shadow
        grown = ndimage.binary_dilation(on, np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]], bool))
        edge = grown & ~on & (self.rid >= 0)
        if shadow:
            sh = np.zeros_like(on)
            sh[2:, 1:] = on[:-2, :-1]
            sh &= ~on & ~edge & (self.rid >= 0)
            self.lv[sh] = np.maximum(1, self.lv[sh] - 1)
        if line:
            self.lv[edge] = 0
        rid = self._ramp(mat)
        self.rid[on] = rid
        self.lv[on] = lv[on]
        ys, xs = np.nonzero(on)
        put = set(zip(xs.tolist(), ys.tolist()))
        for q in list(self.over):
            if q in put:
                del self.over[q]
        return put

    def tone(self, x, y, by):
        """One pixel of what's there lighter or darker by some tones."""
        x, y = int(round(x + self.ox)), int(round(y + self.oy))
        if 0 <= x < self.w and 0 <= y < self.h and self.rid[y, x] >= 0:
            self.lv[y, x] = min(len(self.ramps[self.rid[y, x]]) - 1, max(0, self.lv[y, x] + by))

    def crease(self, pts, by=-1, smooth=True):
        """A fold or seam: what's under the line darker (or lighter)."""
        for (x, y) in self._walk(pts, smooth):
            if 0 <= x < self.w and 0 <= y < self.h and self.rid[y, x] >= 0:
                self.lv[y, x] = min(len(self.ramps[self.rid[y, x]]) - 1, max(0, self.lv[y, x] + by))

    # ---- light and plain pixels ----

    def _walk(self, pts, smooth):
        path = spline(pts, n=12) if smooth and len(pts) > 2 else list(pts)
        seen, out = set(), []
        for (x0, y0), (x1, y1) in zip(path, path[1:]):
            n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
            for i in range(n + 1):
                q = (int(round(x0 + (x1 - x0) * i / n + self.ox)), int(round(y0 + (y1 - y0) * i / n + self.oy)))
                if q not in seen:
                    seen.add(q)
                    out.append(q)
        return out

    def px(self, x, y, c, a=255):
        x, y = int(round(x + self.ox)), int(round(y + self.oy))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.over[(x, y)] = self._blend(self.over.get((x, y)), rgb(c) if isinstance(c, str) else c, a)

    @staticmethod
    def _blend(had, c, a):
        if had is None or a >= 255:
            return (c, a)
        (hc, ha) = had
        return (mix(hc, c, a / 255), min(255, ha + a))

    def dots(self, pts, c, a=255):
        for (x, y) in pts:
            self.px(x, y, c, a)

    def stroke(self, pts, c, a=255, smooth=True):
        for (x, y) in self._walk(pts, smooth):
            if 0 <= x < self.w and 0 <= y < self.h:
                self.over[(x, y)] = self._blend(self.over.get((x, y)), rgb(c) if isinstance(c, str) else c, a)

    def halo(self, x, y, r, c, a=120, only_empty=False):
        """Soft light round a point, in three steps: it lights what it falls on. On empty space it
        isn't kept: the client's black outline goes under every see-through pixel, so a glow there
        would be a dark blot (image())."""
        for dy in range(-int(r) - 1, int(r) + 2):
            for dx in range(-int(r) - 1, int(r) + 2):
                d = math.hypot(dx, dy)
                if d > r:
                    continue
                q = (int(round(x + self.ox)) + dx, int(round(y + self.oy)) + dy)
                if not (0 <= q[0] < self.w and 0 <= q[1] < self.h):
                    continue
                if only_empty and self.rid[q[1], q[0]] >= 0:
                    continue
                k = (3 - int(d / r * 3)) / 3
                self.over[q] = self._blend(self.over.get(q), rgb(c) if isinstance(c, str) else c, int(a * k))
                self.glow.add(q)

    def bolt(self, x0, y0, x1, y1, seed, core, mid, glow=None, jag=2.2, fork=0.0, step=3.2):
        """Lightning: a crooked line, white-hot, its colour beside it."""
        rnd = random.Random(seed)
        n = max(2, int(math.hypot(x1 - x0, y1 - y0) / step))
        nx, ny = -(y1 - y0), (x1 - x0)
        ll = math.hypot(nx, ny) or 1
        pts = [(x0, y0)]
        for i in range(1, n):
            t = i / n
            o = (rnd.random() * 2 - 1) * jag
            pts.append((x0 + (x1 - x0) * t + nx / ll * o, y0 + (y1 - y0) * t + ny / ll * o))
        pts.append((x1, y1))
        walk = self._walk(pts, False)
        on = set(walk)
        if glow:
            for (x, y) in walk:
                for ex, ey in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = (x + ex, y + ey)
                    if q not in on and 0 <= q[0] < self.w and 0 <= q[1] < self.h:
                        self.over[q] = self._blend(self.over.get(q), rgb(glow), 120)
                        self.glow.add(q)
        for i, (x, y) in enumerate(walk):
            if 0 <= x < self.w and 0 <= y < self.h:
                self.over[(x, y)] = (rgb(core if i % 4 else mid), 255)
        if fork and n > 3:
            for i in range(1, n - 1):
                if rnd.random() < fork:
                    (x, y) = pts[i]
                    a = math.atan2(y1 - y0, x1 - x0) + rnd.choice((-1, 1)) * (0.6 + rnd.random() * 0.5)
                    ln = 3 + rnd.random() * 4
                    self.bolt(x, y, x + math.cos(a) * ln, y + math.sin(a) * ln, rnd.random(), mid, mid, None, 1.2)
        return pts

    # ---- out ----

    def shadow_on_floor(self, cx, cy, rx, ry, a=80):
        for y in range(self.h):
            for x in range(self.w):
                if ((x + .5 - cx - self.ox) / rx) ** 2 + ((y + .5 - cy - self.oy) / ry) ** 2 <= 1:
                    self.under[(x, y)] = ((0, 0, 0), a)

    def image(self):
        img = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))
        p = img.load()
        for (x, y), (c, a) in self.under.items():
            p[x, y] = tuple(c) + (a,)
        for y in range(self.h):
            for x in range(self.w):
                if self.rid[y, x] >= 0:
                    p[x, y] = tuple(self.ramps[self.rid[y, x]][int(self.lv[y, x])]) + (255,)
        for (x, y), (c, a) in self.over.items():
            old = p[x, y]
            if a < 170 and old[3] == 0 and (x, y) in self.glow:
                continue
            if a >= 255 or old[3] == 0:
                p[x, y] = tuple(c) + (min(255, a),)
            else:
                p[x, y] = mix(old[:3], c, a / 255) + (max(old[3], a),)
        return img


def outlined(img, pad=1):
    """As the client shows it: a black line round the figure, and black under anything see-through
    (previews only)."""
    w, h = img.size
    out = Image.new("RGBA", (w + 2 * pad, h + 2 * pad), (0, 0, 0, 0))
    a = np.zeros((h + 2 * pad, w + 2 * pad), bool)
    a[pad:-pad, pad:-pad] = np.array(img)[..., 3] > 0
    ring = ndimage.binary_dilation(a, np.ones((3, 3), bool))
    o = np.array(out)
    o[ring] = (0, 0, 0, 255)
    out = Image.fromarray(o)
    out.alpha_composite(img, (pad, pad))
    return out
