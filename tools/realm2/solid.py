"""Solid scenery for Realm 2 (tools/build_realm2.py): a `Kit` is one model and its 128 by 128 texture,
painted material by material, with the shapes the camps, waystones and lands are built of on top of
the Nexus garden's (nexus_garden/models.py): turned ones (barrels, spires, eggs, tents), crystals,
ribs and skulls. South (y up) faces the camera as a realm is first seen; a tile is 1."""
import math

from PIL import Image

from nexus_garden import models

from .big import C, R

TEX = models.TEX


def h2(x, y, s=0):
    h = (int(x) * 374761393 + int(y) * 668265263 + int(s) * 1442695041) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535


def pick(ramp, t):
    return ramp[max(0, min(len(ramp) - 1, int(t * len(ramp))))]


class Kit(models.Mesh):
    """A model being built: `mat` paints a material into the next free part of its texture."""

    def __init__(self):
        super().__init__()
        self.img = Image.new("RGBA", (TEX, TEX), (0, 0, 0, 255))
        self.cells = 0

    def mat(self, style, ramp, **kw):
        """A 32 by 32 part of the texture: "stone" blocks, "rock", "wood" planks, "iron" with rivets,
        "cloth", "stripes", "scales", "bone", "fur", "lava", "glow", "gem", "coins", "slime"."""
        i = self.cells
        self.cells += 1
        if i >= 16:
            raise SystemExit("a model's texture holds 16 materials")
        u, v = i % 4 * 32, i // 4 * 32
        n = len(ramp)
        for y in range(32):
            for x in range(32):
                g = h2(x, y, i)
                c = ramp[n // 2]
                if style == "stone":
                    row = y // 8
                    e = y % 8 == 0 or (x + row * 5) % 11 == 0
                    c = ramp[0] if e else pick(ramp[1:], 0.45 + 0.35 * (g - 0.5) + (0.25 if y % 8 == 1 else -0.15 if y % 8 == 7 else 0) + 0.2 * (h2((x + row * 5) // 11, row, 9) - 0.5))
                elif style == "rock":
                    k = h2((x + y // 3) // 5, (y + x // 4) // 6, i)
                    c = pick(ramp, 0.25 + 0.5 * k + 0.2 * (g - 0.5) + 0.2 * (1 - y / 32))
                elif style == "wood":
                    p = x % 8
                    grain = h2(x // 2, y // 9 + x // 8 * 7, i)
                    c = ramp[0] if p == 0 or (y + x // 8 * 11) % 32 == 0 else pick(ramp[1:], 0.35 + 0.4 * grain + (0.2 if p == 1 else 0))
                elif style == "iron":
                    rivet = x % 8 in (3, 4) and y % 8 in (3, 4)
                    c = ramp[-1] if rivet and (x % 8, y % 8) == (3, 3) else ramp[0] if rivet or y % 16 == 0 else pick(ramp[1:], 0.4 + 0.3 * (1 - y % 16 / 16) + 0.2 * (g - 0.5))
                elif style == "cloth":
                    fold = math.sin(x * 0.8 + math.sin(y * 0.2) * 1.5)
                    c = pick(ramp, 0.5 + 0.28 * fold + 0.1 * (g - 0.5) - (0.35 if y > 29 else 0))
                elif style == "stripes":
                    b = ramp if (x // 4) % 2 == 0 else kw["other"]
                    c = pick(b, 0.65 + 0.2 * (g - 0.5) - 0.3 * (y / 32) + (0.2 if x % 4 == 1 else 0))
                elif style == "scales":
                    row = y // 4
                    dx = (x + (row % 2) * 3) % 6 - 2.5
                    d = math.hypot(dx / 3, (y % 4 - 0.5) / 4)
                    c = pick(ramp, 0.85 - d * 0.75 + 0.15 * (g - 0.5))
                elif style == "bone":
                    c = ramp[0] if h2(x // 2, y // 5, i) > 0.93 else pick(ramp[1:], 0.6 + 0.35 * (g - 0.5) - 0.25 * (y / 32))
                elif style == "fur":
                    c = pick(ramp, 0.25 + 0.6 * h2(x, (y + x * 5) // 5, i))
                elif style == "lava":
                    k = math.sin(x * 0.45 + 2 * math.sin(y * 0.3)) * math.sin(y * 0.4 + 1.5 * math.sin(x * 0.25))
                    c = pick(ramp, 0.5 + 0.45 * k + 0.12 * (g - 0.5))
                elif style == "glow":
                    d = math.hypot((x - 15.5) / 16, (y - 15.5) / 16)
                    c = pick(ramp, 1 - d * 0.75 + 0.06 * (g - 0.5))
                elif style == "gem":
                    k = (x + y) / 62
                    c = pick(ramp, 0.2 + 0.6 * (1 - k) + (0.25 if (x - y) % 13 == 0 else 0) + 0.15 * (g - 0.5))
                elif style == "coins":
                    cx, cy = x % 6 - 2.5 + (y // 5 % 2), y % 5 - 2
                    c = ramp[-1] if (int(cx), int(cy)) == (-1, -1) and g > 0.4 else ramp[0] if abs(cx) + abs(cy) > 3.2 else pick(ramp[1:], 0.4 + 0.5 * h2((x + y // 5 % 2) // 6, y // 5, i))
                elif style == "slime":
                    k = h2(x // 4, y // 4, i)
                    c = pick(ramp, 0.35 + 0.35 * k + (0.35 if (x % 7, y % 9) in ((2, 2), (3, 2)) else 0) + 0.12 * (g - 0.5))
                self.img.putpixel((u + x, v + y), tuple(c[:3]) + (255,))
        return (u, v, u + 32, v + 32)

    def paint(self, rows, key, back=None):
        """A material drawn by hand: a pixel map (up to 32 by 32) centred on `back`, see `key`."""
        i = self.cells
        self.cells += 1
        u, v = i % 4 * 32, i // 4 * 32
        h, w = len(rows), max(len(r) for r in rows)
        for y in range(h):
            for x in range(w):
                ch = rows[y][x] if x < len(rows[y]) else "."
                c = key.get(ch, back)
                self.img.putpixel((u + x, v + y), tuple(c[:3]) + (255,) if c else (0, 0, 0, 0))
        return (u, v, u + w, v + h)

    # ---- shapes

    def turned(self, x, y, rings, uv, n=8, mat=None, turn=0.0, squash=1.0, plan=0.0):
        """A shape turned on a lathe: `rings` is [(radius, z)] or [(radius, z, dx, dy)] from the foot
        up; `uv` one material, or one for each band. The foot is open; a top of radius 0 closes.
        `plan`: the material laid flat over it, reaching this far from its middle (a heap)."""
        pts = []
        for ring in rings:
            r, z = ring[:2]
            dx, dy = ring[2:] if len(ring) > 2 else (0, 0)
            pts.append([(x + dx + math.cos(turn + 2 * math.pi * k / n) * r, y + dy + math.sin(turn + 2 * math.pi * k / n) * r * squash, z) for k in range(n)])
        for b in range(len(rings) - 1):
            m = uv[b] if isinstance(uv, list) else uv
            g = mat[b] if isinstance(mat, list) else mat
            u0, v0, u1, v1 = m
            lo, hi = rings[b], rings[b + 1]
            mid = (x + sum(p[2] if len(p) > 2 else 0 for p in (lo, hi)) / 2, y + sum(p[3] if len(p) > 2 else 0 for p in (lo, hi)) / 2, (lo[1] + hi[1]) / 2 - (0.4 if hi[0] < lo[0] else -0.4) * (abs(hi[0] - lo[0]) > abs(hi[1] - lo[1])))
            for k in range(n):
                j = (k + 1) % n
                a, d = pts[b][k], pts[b][j]
                e, f = pts[b + 1][k], pts[b + 1][j]
                ua, ub = u0 + 0.5 + (u1 - u0 - 1) * k / n, u0 + 0.5 + (u1 - u0 - 1) * (k + 1) / n
                if plan:
                    flat = lambda p: (u0 + 0.5 + (u1 - u0 - 1) * max(0, min(1, (p[0] - x) / plan / 2 + 0.5)), v0 + 0.5 + (v1 - v0 - 1) * max(0, min(1, (p[1] - y) / plan / 2 + 0.5)))
                    ring = [e, a, d] if hi[0] < 1e-6 else [e, f, d, a]
                    self.face(ring, [flat(p) for p in ring], mid, g)
                elif hi[0] < 1e-6:
                    self.face([e, a, d], [((ua + ub) / 2, v0 + 0.5), (ua, v1 - 0.5), (ub, v1 - 0.5)], mid, g)
                elif lo[0] < 1e-6:
                    self.face([a, e, f], [((ua + ub) / 2, v1 - 0.5), (ua, v0 + 0.5), (ub, v0 + 0.5)], mid, g)
                else:
                    self.face([e, f, d, a], [(ua, v0 + 0.5), (ub, v0 + 0.5), (ub, v1 - 0.5), (ua, v1 - 0.5)], mid, g)

    def lid(self, x, y, z, r, uv, n=8, mat=None, turn=0.0):
        """A flat top, round."""
        u0, v0, u1, v1 = uv
        cu, cv, ru, rv = (u0 + u1) / 2, (v0 + v1) / 2, (u1 - u0) / 2 - 0.5, (v1 - v0) / 2 - 0.5
        ring = [(math.cos(turn + 2 * math.pi * k / n), math.sin(turn + 2 * math.pi * k / n)) for k in range(n)]
        for k in range(n):
            a, b = ring[k], ring[(k + 1) % n]
            self.face([(x, y, z), (x + a[0] * r, y + a[1] * r, z), (x + b[0] * r, y + b[1] * r, z)],
                      [(cu, cv), (cu + a[0] * ru, cv + a[1] * rv), (cu + b[0] * ru, cv + b[1] * rv)], (x, y, z - 1), mat)

    def crystal(self, x, y, h, r, uv, lean=(0, 0), z=0.0, mat=None, n=5, turn=0.3):
        """A crystal, or a fang of rock: widest a little above its foot, leaning."""
        lx, ly = lean
        self.turned(x, y, [(r * 0.7, z), (r, z + h * 0.28, lx * 0.28, ly * 0.28), (r * 0.6, z + h * 0.72, lx * 0.72, ly * 0.72), (0, z + h, lx, ly)], uv, n, mat, turn)

    def tube(self, pts, radii, uv, n=6, mat=None):
        """A round limb along a path: horns, ribs, roots, chains."""
        rings = []
        for i, p in enumerate(pts):
            a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
            d = models.norm([b[k] - a[k] for k in range(3)])
            up = (0, 0, 1) if abs(d[2]) < 0.9 else (1, 0, 0)
            s = models.norm(models.cross(d, up))
            u = models.norm(models.cross(s, d))
            r = radii[i]
            rings.append([tuple(p[k] + (s[k] * math.cos(t) + u[k] * math.sin(t)) * r for k in range(3)) for t in (2 * math.pi * q / n for q in range(n))])
        u0, v0, u1, v1 = uv
        for i in range(len(pts) - 1):
            mid = tuple((pts[i][k] + pts[i + 1][k]) / 2 for k in range(3))
            for q in range(n):
                j = (q + 1) % n
                ua, ub = u0 + 0.5 + (u1 - u0 - 1) * q / n, u0 + 0.5 + (u1 - u0 - 1) * (q + 1) / n
                self.face([rings[i][q], rings[i][j], rings[i + 1][j], rings[i + 1][q]], [(ua, v1 - 0.5), (ub, v1 - 0.5), (ub, v0 + 0.5), (ua, v0 + 0.5)], mid, mat)

    def arc(self, a, top, b, radii, uv, n=6, segs=7, mat=None):
        """A tube bent from a to b through (near) `top`."""
        pts, rr = [], []
        for i in range(segs + 1):
            t = i / segs
            pts.append(tuple((1 - t) ** 2 * a[k] + 2 * t * (1 - t) * top[k] + t * t * b[k] for k in range(3)))
            f = t * (len(radii) - 1)
            j = min(len(radii) - 2, int(f))
            rr.append(radii[j] + (radii[j + 1] - radii[j]) * (f - j))
        self.tube(pts, rr, uv, n, mat)

    def flag(self, x, y, z0, z1, w, uv):
        """Cloth hung flat toward the south and north, seen from both sides."""
        for s in (1, -1):
            self.quad((x, y + 0.01 * s, z1), (x + w, y + 0.01 * s, z1), (x + w, y + 0.01 * s, z0), (x, y + 0.01 * s, z0), uv, (x + w / 2, y - s, (z0 + z1) / 2))

    def slab(self, pts, z0, z1, side, top=None, mat=None):
        """A prism on a ground plan, its corners in order."""
        cx, cy = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
        for i, a in enumerate(pts):
            b = pts[(i + 1) % len(pts)]
            self.quad((a[0], a[1], z1), (b[0], b[1], z1), (b[0], b[1], z0), (a[0], a[1], z0), side, (cx, cy, (z0 + z1) / 2), mat)
        u0, v0, u1, v1 = top or side
        x0, x1, y0, y1 = min(p[0] for p in pts), max(p[0] for p in pts), min(p[1] for p in pts), max(p[1] for p in pts)
        self.face([(p[0], p[1], z1) for p in pts], [(u0 + 0.5 + (u1 - u0 - 1) * (p[0] - x0) / (x1 - x0), v0 + 0.5 + (v1 - v0 - 1) * (p[1] - y0) / (y1 - y0)) for p in pts], (cx, cy, z0 - 1), mat)


# ramps, dark to light
WOOD = R("#1e0f0a", "#3c2012", "#5e351c", "#84502a", "#aa703e")
PALE = R("#4a3422", "#74553a", "#a07c54", "#cca878")
IRON = R("#121319", "#262933", "#3f4452", "#646b7e", "#98a1b6")
GOLD = R("#5a3006", "#945410", "#cf8f1c", "#f6c640", "#fff2a0")
LAMP = R("#c25a10", "#f09024", "#ffc850", "#fff6c4")
FIRE = R("#5e1204", "#b42c06", "#f0640e", "#ffa826", "#ffe070", "#fffbd6")
GREY = R("#1b1d27", "#333745", "#525868", "#767e90", "#a0a9ba")
BASALT = R("#0c0a12", "#1c1824", "#302a3c", "#4a4258", "#6c6280")
BONE = R("#5a4c3c", "#96856a", "#c8b896", "#ece2c4", "#fffbe8")
CREAM = R("#8a7458", "#c4ac84", "#ecdcb4", "#fff8dc")
RED = R("#3c0a10", "#701620", "#a82a2c", "#d8503c")
BLUE = R("#0e1c40", "#1c3c74", "#2e64ae", "#58a0e8")
GREEN = R("#14240e", "#28441a", "#467030", "#70a048", "#a8d070")
AMBER = R("#301408", "#6a300c", "#b06414", "#eca42c", "#ffe080")
SLIME = R("#2c3c0c", "#546c14", "#8cac24", "#c8e848", "#f8ffb0")
VIOLET = R("#1e0c3c", "#401c7c", "#7038c8", "#b070ff", "#ecd0ff")
TEAL = R("#06282e", "#0e5458", "#1c9088", "#58dcc0", "#d8fff0")
ICE = R("#16304e", "#2c5c8c", "#5c9ccc", "#a4dcf4", "#f0fcff")
