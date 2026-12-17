"""Drawing for Realm 2's 32 by 32 monsters (camps32.py and the rest): shapes filled with a ramp and
lit as if they were solid, the light from the upper left, as the Black Between's bosses are
(black_between/bosses.py, whose canvas and wings these use). The client draws the black outline.

`Fig` is a canvas with a drawing for each part of a body: `vol` fills a set of pixels as a rounded
solid, `limb` a tapering arm or leg through its joints, `ball`, `poly`, `line` and `dots` the rest.
Hand-placed pixels (`map`) go on last. A monster is a function of its pose (STAND, WALK1, WALK2, WIND,
STRIKE) that returns a Fig; `strip` lays the poses out as an animated sheet's seven frames.
"""
import math

from PIL import Image

from black_between import bosses as bb

STAND, WALK1, WALK2, WIND, STRIKE = range(5)
C, R = bb.C, bb.R
SIZE = 32


def ell(cx, cy, rx, ry):
    return bb.ell_mask(cx, cy, rx, ry)


def poly(pts):
    return bb.poly_mask(pts)


def capsule(a, b, ra, rb):
    """The pixels of a limb from a (radius ra) to b (radius rb)."""
    out = set()
    dx, dy = b[0] - a[0], b[1] - a[1]
    ln2 = dx * dx + dy * dy or 1e-9
    top = max(ra, rb) + 1
    for y in range(int(min(a[1], b[1]) - top), int(max(a[1], b[1]) + top) + 1):
        for x in range(int(min(a[0], b[0]) - top), int(max(a[0], b[0]) + top) + 1):
            px, py = x + 0.5 - a[0], y + 0.5 - a[1]
            t = max(0.0, min(1.0, (px * dx + py * dy) / ln2))
            r = ra + (rb - ra) * t
            if (px - dx * t) ** 2 + (py - dy * t) ** 2 <= r * r:
                out.add((x, y))
    return out


def joints(points, radii):
    """A limb through `points`, as thick at each as `radii` says (spread along it when there are fewer)."""
    n = len(points)
    if len(radii) != n:
        at = [i * (len(radii) - 1) / (n - 1) for i in range(n)]
        radii = [radii[int(t)] + (radii[min(len(radii) - 1, int(t) + 1)] - radii[int(t)]) * (t % 1) for t in at]
    out = set()
    for i in range(n - 1):
        out |= capsule(points[i], points[i + 1], radii[i], radii[i + 1])
    return out


def curve(p0, p1, p2, n=10):
    """Points along a quadratic curve, for tails, horns and necks."""
    return [tuple((1 - t) ** 2 * p0[k] + 2 * t * (1 - t) * p1[k] + t * t * p2[k] for k in (0, 1)) for t in (i / (n - 1) for i in range(n))]


class Fig(bb.Canvas):
    def __init__(self, w=SIZE, h=SIZE):
        super().__init__(w, h)

    def vol(self, mask, ramp, round_=3.0, lift=0.0, light=(-0.55, -0.72, 0.55), seam=None):
        """A rounded solid: each pixel's height grows from the edge in, its slope lit. `round_` is how
        far in the rounding reaches (large: a ball; small: a flat plate with a bevel); `lift` shifts
        every shade; `seam` a colour drawn just outside, over what's already there, so a part stands
        off the one behind it."""
        mask = set(mask)
        if not mask:
            return self
        if seam is not None:
            for x, y in mask:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    p = (x + dx, y + dy)
                    if p not in mask and self.get(*p)[3] == 255:
                        self.px(p[0], p[1], seam)
        # distance in from the edge, a few steps of it
        depth, edge, d = {}, mask, 0
        reach = int(math.ceil(round_)) + 1
        while edge and d < reach:
            rim = {(x, y) for x, y in edge if any(q not in edge for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))}
            d += 1
            for p in rim:
                depth[p] = d
            edge = edge - rim
        for p in edge:
            depth[p] = reach

        def height(x, y):
            t = min(1.0, depth.get((x, y), 0) / round_)
            return round_ * math.sqrt(max(0.0, 1 - (1 - t) ** 2))

        ln = math.sqrt(sum(v * v for v in light))
        n = len(ramp)
        for x, y in mask:
            gx = (height(x + 1, y) - height(x - 1, y)) / 2
            gy = (height(x, y + 1) - height(x, y - 1)) / 2
            m = math.sqrt(gx * gx + gy * gy + 1)
            lit = (-gx * light[0] - gy * light[1] + light[2]) / (m * ln)
            v = 0.5 + (lit - 0.5) * 1.05 + lift
            self.px(x, y, ramp[max(0, min(n - 1, int(v * n)))])
        return self

    def ball(self, cx, cy, rx, ry, ramp, **kw):
        kw.setdefault("round_", max(2.0, min(rx, ry)))
        return self.vol(ell(cx, cy, rx, ry), ramp, **kw)

    def limb(self, points, radii, ramp, **kw):
        kw.setdefault("round_", max(1.5, max(radii)))
        return self.vol(joints(points, radii), ramp, **kw)

    def plate(self, pts, ramp, **kw):
        kw.setdefault("round_", 1.6)
        return self.vol(poly(pts), ramp, **kw)

    def line(self, a, b, c, alpha=255):
        n = int(max(abs(b[0] - a[0]), abs(b[1] - a[1]))) or 1
        for i in range(n + 1):
            self.px(round(a[0] + (b[0] - a[0]) * i / n), round(a[1] + (b[1] - a[1]) * i / n), c, alpha)
        return self

    def dots(self, c, *pts):
        for x, y in pts:
            self.px(x, y, c)
        return self

    def map(self, x0, y0, rows, pal):
        """Hand-placed pixels from (x0, y0): a letter of `pal` each, '.' leaves one alone, '_' clears it."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch == "_":
                    if 0 <= x0 + i < self.w and 0 <= y0 + j < self.h:
                        self.img.putpixel((x0 + i, y0 + j), (0, 0, 0, 0))
                elif ch != ".":
                    self.px(x0 + i, y0 + j, pal[ch])
        return self

    def glow(self, cx, cy, r, c, strength=120):
        """Light on whatever is there already: nothing is drawn past the figure."""
        c = C(c) if isinstance(c, str) else c
        for x, y in ell(cx, cy, r, r):
            if self.get(x, y)[3]:
                d = math.dist((x + 0.5, y + 0.5), (cx, cy)) / r
                self.px(x, y, c, max(1, int(strength * (1 - d))))
        return self

    def spark(self, x, y, c, big=False):
        bb.sparkle(self, x, y, c, big)
        return self

    def ghostly(self, alpha):
        """See-through by `alpha` of 255."""
        a = self.img.getchannel("A").point(lambda v: v * alpha // 255)
        self.img.putalpha(a)
        return self

    def over(self, other, dx=0, dy=0):
        self.img.alpha_composite(other.img, (max(0, dx), max(0, dy)), (max(0, -dx), max(0, -dy)))
        return self

    def shift(self, dx, dy):
        out = Image.new("RGBA", self.img.size, (0, 0, 0, 0))
        out.paste(self.img, (dx, dy))
        self.img = out
        return self


def strip(draw, size=SIZE):
    """A monster's seven frames: stand, two steps, (none), wind up, and the strike, two cells wide."""
    out = Image.new("RGBA", (size * 7, size), (0, 0, 0, 0))
    for pose, cell in ((STAND, 0), (WALK1, 1), (WALK2, 2), (WIND, 4)):
        out.paste(draw(pose).img, (cell * size, 0))
    last = draw(STRIKE).img
    out.paste(last, (5 * size, 0))
    return out


def preview(figs, path, zoom=8, cols=5, back=(74, 92, 58)):
    """Every pose of each monster, with the client's outline, enlarged."""
    rows = []
    for draw in figs:
        row = Image.new("RGBA", ((cols + 1) * (SIZE + 4), SIZE + 4), back + (255,))
        for p in range(cols):
            img = bb.outline(draw(p).img) if hasattr(bb, "outline") else draw(p).img
            row.alpha_composite(img, (p * (SIZE + 4) + 2, 2))
        rows.append(row)
    out = Image.new("RGB", (rows[0].width, sum(r.height for r in rows)), back)
    y = 0
    for r in rows:
        out.paste(r.convert("RGB"), (0, y))
        y += r.height
    out.resize((out.width * zoom, out.height * zoom), 0).save(path)
