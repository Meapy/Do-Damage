"""Realm 2's floors and walls, 16 by 16 (tools/build_realm2.py). A floor's painter is made from its
colours and draws one tile from a seed: its variants lie beside each other at random, so nothing
draws the eye to a tile's edge, and it stays quiet enough to read a shot over. Water and dunes are
one field that runs on from tile to tile; only the glints differ."""
import math

from PIL import Image

N = 16
TAU = math.tau


def h(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFFFFFF) / 0xFFFFFFFF


def mix(a, b, f):
    return tuple(int(round(x + (y - x) * f)) for x, y in zip(a, b))


BLACK, WHITE = (0, 0, 0), (255, 255, 255)


class Tile:
    def __init__(self, fn):
        self.p = [[fn(x, y) for x in range(N)] for y in range(N)]

    def put(self, x, y, c, f=1.0):
        x, y = int(x), int(y)
        if 0 <= x < N and 0 <= y < N:
            self.p[y][x] = mix(self.p[y][x], c, f)

    def image(self):
        img = Image.new("RGBA", (N, N))
        img.putdata([tuple(c) + (255,) for row in self.p for c in row])
        return img


def blotch(x, y, seed, cell=5):
    """Smooth noise, 0 to 1, that calms to its middle at the tile's edge."""
    gx, gy = x / cell, y / cell
    ix, iy = int(gx), int(gy)
    fx, fy = gx - ix, gy - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    v = (h(ix, iy, seed) * (1 - fx) + h(ix + 1, iy, seed) * fx) * (1 - fy) + (h(ix, iy + 1, seed) * (1 - fx) + h(ix + 1, iy + 1, seed) * fx) * fy
    e = min(1, (min(x, y, N - 1 - x, N - 1 - y) + 1) / 3)
    return .5 + (v - .5) * e


def earth(base, dark, light, seed, k=.3):
    """Ground in three quiet tones."""
    def fn(x, y):
        v = blotch(x, y, seed) + (h(x, y, seed + 5) - .5) * .16
        return mix(base, dark, k) if v < .38 else mix(base, light, k * .7) if v > .66 else base
    return fn


def pebble(t, x, y, w, dark, light, base):
    for i in range(w):
        t.put(x + i, y, light, .55 if i < w - 1 else .3)
        t.put(x + i, y + 1, base, 1)
        t.put(x + i + (i == w - 1), y + 2, dark, .5)
    t.put(x + w - 1, y + 1, dark, .35)


def tuft(t, x, y, dark, light, tall=3, k=1.0):
    t.put(x - 1, y + 1, dark, .5 * k); t.put(x, y + 1, dark, .6 * k); t.put(x + 1, y + 1, dark, .5 * k)
    for i in range(tall):
        t.put(x, y - i, light, (.35 + .2 * i) * k)
    t.put(x - 2, y - 1, light, .5 * k); t.put(x - 1, y, light, .3 * k)
    t.put(x + 2, y - 1, light, .35 * k); t.put(x + 1, y, dark, .3 * k)


def spots(seed, n, lo=1, hi=13, gap=4):
    """`n` places kept `gap` apart."""
    out = []
    for k in range(80):
        x, y = lo + int(h(k, 1, seed) * (hi - lo)), lo + int(h(k, 2, seed) * (hi - lo))
        if all(abs(x - a) + abs(y - b) >= gap for a, b in out):
            out.append((x, y))
            if len(out) == n:
                break
    return out


def p_speckle(base, dark, light, density=.14, kind="soil"):
    def paint(seed):
        t = Tile(earth(base, dark, light, seed, .34 if kind != "snow" else .5))
        n = 2 + int(density * 12)
        if kind == "grass":
            for k, (x, y) in enumerate(spots(seed, n + 2, 2, 14, 5)):
                tuft(t, x, y, dark, light, 3 if k % 3 else 2, .9)
        elif kind == "kelp":
            for x, y in spots(seed, n, 2, 13, 5):
                for i in range(5):
                    t.put(x + (i // 2) % 2, y + 2 - i, light, .3 + i * .1)
                    t.put(x + 1 + (i // 2) % 2, y + 2 - i, dark, .4)
        elif kind == "shingle":
            pts = [(1.5 + 4 * i + (j % 2) * 2 + h(i, j, seed) * 1.4, 1.5 + 4 * j + h(j, i, seed + 1) * 1.4) for i in range(-1, 5) for j in range(-1, 5)]
            for y in range(N):
                for x in range(N):
                    d = sorted((math.hypot(x - a, y - b), k) for k, (a, b) in enumerate(pts))
                    (d0, k), (d1, _) = d[0], d[1]
                    a, b = pts[k]
                    c = mix(base, light if h(k, 3, seed) > .5 else dark, .35 * h(k, 4, seed))
                    if d1 - d0 < .9:
                        c = mix(base, dark, .85)
                    elif (x - a) + (y - b) < -1.2:
                        c = mix(c, light, .6)
                    elif (x - a) + (y - b) > 1.6:
                        c = mix(c, dark, .35)
                    t.p[y][x] = c
        elif kind == "sand":
            for x, y in spots(seed, 3, 1, 11, 6):
                for i in range(5):
                    t.put(x + i, y + (1 if i in (0, 4) else 0), light, .4)
                    t.put(x + i, y + 1 + (1 if i in (0, 4) else 0), dark, .22)
            for x, y in spots(seed + 9, 3, 1, 14, 5):
                t.put(x, y, dark, .5); t.put(x, y - 1, light, .7)
        elif kind == "snow":
            for x, y in spots(seed, 3, 1, 10, 6):
                for i in range(6):
                    t.put(x + i, y + (1 if i in (0, 5) else 0), light, .8)
                    t.put(x + i, y + 1 + (1 if i in (0, 5) else 0), dark, .45)
            for x, y in spots(seed + 4, 2, 2, 14, 6):
                t.put(x, y, WHITE)
        else:
            for k, (x, y) in enumerate(spots(seed, n, 1, 12, 5)):
                pebble(t, x, y, 2 + k % 2, dark, light, mix(base, light, .25))
            for x, y in spots(seed + 7, 5, 0, 16, 3):
                t.put(x, y, dark if (x + y) % 2 else light, .4)
        return t.image()
    return paint


def p_grid(base, line, glow=None):
    def paint(seed):
        lo, hi = mix(base, BLACK, .28), mix(base, line, .5)

        def fn(x, y):
            if x == 0 or y == 0:
                return mix(base, line, .75)
            if x == 15 or y == 15:
                return lo
            if x == 1 or y == 1:
                return mix(base, line, .28)
            if (x in (4, 12) and 4 <= y <= 12) or (y in (4, 12) and 4 <= x <= 12):
                return mix(base, line, .22) if x == 4 or y == 4 else lo
            return mix(base, lo, .35 * blotch(x, y, seed))
        t = Tile(fn)
        k = seed // 7 % 4
        if k == 1:
            for i in range(3):
                t.put(6 + i, 8, hi, .8); t.put(8, 6 + i, hi, .8)
        if glow and k in (0, 2):
            for d in range(-3, 4):
                for e in range(-3, 4):
                    r = abs(d) + abs(e)
                    if r <= 3:
                        t.put(8 + d, 8 + e, glow, (.95, .7, .4, .18)[r])
        elif k == 3:
            for i in range(4):
                t.put(12 + i, 8, glow or hi, .45); t.put(8, 12 + i, glow or hi, .45)
        return t.image()
    return paint


LAYOUTS = (
    ((0, 0, 9, 8), (9, 0, 7, 5), (9, 5, 7, 11), (0, 8, 5, 8), (5, 8, 4, 8)),
    ((0, 0, 6, 6), (6, 0, 10, 9), (0, 6, 6, 10), (6, 9, 5, 7), (11, 9, 5, 7)),
    ((0, 0, 11, 6), (11, 0, 5, 10), (0, 6, 5, 10), (5, 6, 6, 10), (11, 10, 5, 6)),
    ((0, 0, 7, 10), (7, 0, 9, 7), (7, 7, 9, 9), (0, 10, 7, 6)),
)


def slabs(stone, mortar, light, seed, crack=True):
    t = Tile(lambda x, y: mortar)
    for k, (x0, y0, w, q) in enumerate(LAYOUTS[seed // 7 % 4]):
        tone = mix(stone, light if h(k, 1, seed) > .5 else mortar, .22 * h(k, 2, seed))
        for y in range(y0 + 1, y0 + q):
            for x in range(x0 + 1, x0 + w):
                c = mix(tone, mortar, .16 * (blotch(x, y, seed + k) > .6))
                if x == x0 + 1 or y == y0 + 1:
                    c = mix(tone, light, .42)
                elif x == x0 + w - 1 or y == y0 + q - 1:
                    c = mix(tone, mortar, .4)
                if h(x, y, seed + 3) > .95:
                    c = mix(c, mortar, .35)
                t.p[y][x] = c
        for cx, cy in ((x0 + 1, y0 + 1), (x0 + w - 1, y0 + q - 1)):
            t.put(cx, cy, mortar, .5)
        if crack and h(k, 5, seed) > .78 and w > 5:
            x, y = x0 + w // 2, y0 + 1
            while y < y0 + q - 1:
                t.put(x, y, mortar, .75)
                x += 1 if h(x, y, seed) > .55 else -1 if h(x, y, seed) < .3 else 0
                y += 1
    return t


def p_flagstones(stone, mortar, light):
    return lambda seed: slabs(stone, mortar, light, seed).image()


def p_cracks(base, crack, glow=None, density=.2):
    def paint(seed):
        lite = mix(base, WHITE, .18)
        t = Tile(earth(base, mix(base, BLACK, .5), lite, seed, .3))

        def run(x, y, a, n):
            for i in range(n):
                t.put(x + 1, y + 1, lite, .5)
                hot = glow and h(int(x), int(y), seed + 1) > .35
                t.put(x, y, glow if hot else crack)
                if glow:
                    t.put(x - 1, y, crack, .55); t.put(x, y - 1, crack, .45)
                if i == n // 2 and n > 6:
                    run(x, y, a + 1.1 * (1 if h(i, n, seed) > .5 else -1), n // 2)
                a += (h(i, int(x), seed) - .5) * 1.1
                x += math.cos(a); y += math.sin(a)
        k = seed // 7 % 4
        run(*((0, 5, .5, 15), (12, 0, 1.9, 13), (3, 15, -.9, 14), (15, 11, 3.3, 11))[k])
        return t.image()
    return paint


def p_petals(base, dark, petals, leaves=False):
    def paint(seed):
        light = mix(base, WHITE, .22)
        t = Tile(earth(base, dark, light, seed, .4))
        if not leaves:
            for x, y in spots(seed, 4, 2, 14, 5):
                tuft(t, x, y, dark, light, 3)
            for k, (x, y) in enumerate(spots(seed + 3, 3, 2, 14, 6)):
                c = petals[k % len(petals)]
                if k == 0:      # a whole flower
                    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                        t.put(x + dx, y + dy, c)
                    t.put(x, y, (255, 224, 110)); t.put(x + 1, y + 1, dark, .5); t.put(x, y + 2, dark, .5)
                else:
                    t.put(x, y, c); t.put(x + 1, y, mix(c, WHITE, .3)); t.put(x + 1, y + 1, dark, .4)
        else:
            for k, (x, y) in enumerate(spots(seed, 9, 0, 14, 4)):
                c = mix(petals[k % len(petals)], base, .3)
                shape = (((0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0)), ((1, 0), (0, 1), (1, 1), (2, 1), (1, 2)), ((0, 0), (1, 1), (0, 1), (1, 2), (2, 2)))[k % 3]
                for dx, dy in shape:
                    t.put(x + dx + 1, y + dy + 1, dark, .6)
                for dx, dy in shape:
                    t.put(x + dx, y + dy, c)
                t.put(x + shape[1][0], y + shape[1][1], mix(c, WHITE, .3))
        return t.image()
    return paint


def hexes(x, y):
    """Which cell of a honeycomb, how far in from its rim, and where in it."""
    best = []
    for j in range(-1, 4):
        for i in range(-1, 4):
            cx, cy = 3.5 + 8 * i + (4 if j % 2 else 0), 3.5 + 8 * j
            dx, dy = abs(x - cx), abs(y - cy)
            best.append((max(dx, dx * .5 + dy * .87), (i % 2, j % 2), x - cx, y - cy))
    best.sort()
    return best[0][1], best[1][0] - best[0][0], best[0][2], best[0][3]


def p_comb(base, line, light):
    def paint(seed):
        def fn(x, y):
            (i, j), rim, dx, dy = hexes(x, y)
            if rim < 1.1:
                return mix(base, line, .62)
            v = h(i, j, seed)
            c = mix(base, line, .3) if v > .7 else mix(base, light, .22) if v < .25 else base
            if rim < 2.2:
                return mix(c, line, .28) if dx + dy < 0 else mix(c, light, .4)
            return mix(c, light, .75) if v < .5 and (dx, dy) in ((-1.5, -1.5), (-.5, -1.5), (-1.5, -.5)) else c
        return Tile(fn).image()
    return paint


def field(x, y):
    """Water's light: one pattern, sixteen pixels round, that runs on from tile to tile."""
    a = math.sin(TAU * (x + y) / 16 + 1.4 * math.sin(TAU * y / 16))
    b = math.sin(TAU * (x - 2 * y) / 16 + 1.1 * math.sin(TAU * x / 16) + 1.3)
    c = math.sin(TAU * (2 * x + y) / 16 + 4)
    return 1 - abs(a + b + .7 * c) / 2.7


def p_water(dark, light, crest):
    def paint(seed):
        def fn(x, y):
            v = field(x, y)
            return mix(dark, light, .08 if v < .5 else .3 if v < .76 else .6 if v < .93 else .9)
        t = Tile(fn)
        tops = sorted(((field(x, y), x, y) for x in range(N - 1) for y in range(N)), reverse=True)
        for x, y in [(a, b) for v, a, b in tops[:24] if h(a, b, seed) > .8][:3]:
            t.put(x, y, crest, .8); t.put(x + 1, y, crest, .45)
        return t.image()
    return paint


def p_planks(wood, gap, light):
    def paint(seed):
        t = Tile(lambda x, y: wood)
        for k, (y0, q) in enumerate(((0, 5), (5, 5), (10, 6))):
            joint = int(h(k, 1, seed) * 12) + 2 if h(k, 2, seed) > .35 else -9
            tone = mix(wood, light if h(k, 3, seed) > .5 else gap, .25 * h(k, 4, seed))
            for y in range(y0, y0 + q):
                for x in range(N):
                    grain = math.sin(x * .5 + k * 2 + 2.2 * math.sin(y * 1.7 + x * .16 + seed))
                    c = mix(tone, gap, .28) if grain > .72 else tone
                    if y == y0:
                        c = gap
                    elif y == y0 + 1:
                        c = mix(tone, light, .6)
                    elif y == y0 + q - 1:
                        c = mix(tone, gap, .4)
                    if x == joint and y > y0:
                        c = gap
                    t.p[y][x] = c
            if joint > 0:
                for x in (joint - 2, joint + 2):
                    t.put(x, y0 + 3, gap, .9); t.put(x, y0 + 2, light, .5)
        return t.image()
    return paint


RUNES = (
    ("..#..", ".#.#.", "#...#", ".#.#.", "..#..", "..#..", "..#.."),
    ("#...#", "#...#", ".#.#.", "..#..", "..#..", ".#.#.", "#...#"),
    ("#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"),
    ("..#..", ".###.", "#.#.#", "..#..", "..#..", ".#.#.", "#...#"),
)


def p_runes(base, dark, rune):
    def paint(seed):
        k = seed // 7 % 4

        def fn(x, y):
            if x == 0 or y == 0:
                return mix(base, dark, .9) if sum(dark) < sum(base) else mix(base, BLACK, .5)
            if x == 1 or y == 1:
                return mix(base, WHITE, .12)
            if x == 15 or y == 15:
                return mix(base, BLACK, .25)
            return mix(base, dark, .5 * blotch(x, y, seed))
        t = Tile(fn)
        if k != 3:
            for y, row in enumerate(RUNES[k]):
                for x, c in enumerate(row):
                    if c == "#":
                        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                            t.put(6 + x + dx, 5 + y + dy, rune, .14)
            for y, row in enumerate(RUNES[k]):
                for x, c in enumerate(row):
                    if c == "#":
                        t.put(6 + x, 5 + y, rune, .9 if (x + y) % 3 else 1); t.put(6 + x, 5 + y, WHITE, .3 if y < 2 else 0)
        else:
            for a in range(0, 360, 15):
                t.put(8 + 4.6 * math.cos(math.radians(a)), 8 + 4.6 * math.sin(math.radians(a)), rune, .6)
        return t.image()
    return paint


def p_quicksand(base, dark, light):
    """Sand on the move: slow eddies, a hollow opening here and there."""
    def paint(seed):
        def fn(x, y):
            v = math.sin(TAU * (y + 1.6 * math.sin(TAU * x / 16) + 1.2 * math.sin(TAU * (x + y) / 16)) / 8)
            return mix(base, light, .55) if v > .84 else mix(base, dark, .35) if v < -.8 else mix(base, dark, .14) if v < -.2 else base
        t = Tile(fn)
        x0, y0 = spots(seed, 1, 5, 11)[0]
        for y in range(-2, 3):
            for x in range(-4, 5):
                r = math.hypot(x / 4, y / 2)
                if r <= 1.05:
                    t.put(x0 + x, y0 + y, dark if r < .8 else light if y > 0 else dark, .75 if r < .5 else .5)
        return t.image()
    return paint


def p_stars(base, star, dim):
    def paint(seed):
        t = Tile(lambda x, y: mix(base, dim, .22) if blotch(x, y, seed) > .62 else mix(base, BLACK, .3) if blotch(x, y, seed) < .36 else base)
        for x, y in spots(seed + 2, 5, 0, 16, 4):
            t.put(x, y, dim, .9)
        x, y = spots(seed, 1, 3, 13)[0]
        if seed // 7 % 2 == 0:
            for d, f in ((1, .7), (2, .3)):
                for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d)):
                    t.put(x + dx, y + dy, star, f * .6)
        t.put(x, y, star)
        return t.image()
    return paint


def p_dunes(base, light, dark):
    def paint(seed):
        def fn(x, y):
            p = TAU * (2 * y + x) / 16 + .9 * math.sin(TAU * x / 16)
            v = math.sin(p)
            if v > .86:
                return mix(base, light, .8)
            if v > .5:
                return mix(base, light, .3)
            if v < -.82 and math.cos(p) > -.6:
                return mix(base, dark, .5)
            return mix(base, dark, .16) if v < -.2 else base
        t = Tile(fn)
        for x, y in spots(seed, 3, 1, 15, 5):
            t.put(x, y, dark, .6); t.put(x, y - 1, light, .8)
        return t.image()
    return paint


def p_hoard(stone, dark, gold, shine):
    def paint(seed):
        t = slabs(stone, dark, mix(stone, WHITE, .3), seed, False)
        for k, (x, y) in enumerate(spots(seed + 1, 6, 0, 14, 5)):
            g = mix(gold, dark, .12 * (k % 3))
            for dx, dy in ((0, 2), (1, 2), (2, 2), (3, 1)):
                t.put(x + dx, y + dy, dark, .8)
            for dx, dy in ((0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1)):
                t.put(x + dx, y + dy, g)
            t.put(x, y, shine); t.put(x + 1, y, shine, .5); t.put(x + 2, y + 1, dark, .45)
        return t.image()
    return paint


def p_carpet(base, border, pattern):
    def paint(seed):
        def fn(x, y):
            a, b = min(x, 15 - x), min(y, 15 - y)
            e = min(a, b)
            d = abs(x - 7.5) + abs(y - 7.5)
            if e == 0:
                return mix(border, BLACK, .25)
            if e == 1:
                return pattern if (x + y) % 2 else mix(border, pattern, .35)
            if e == 2:
                return border
            if 4.5 <= d <= 5.5:
                return pattern
            if d <= 2:
                return pattern if d > 1 else mix(pattern, WHITE, .4)
            if a + b <= 7:
                return mix(base, border, .5) if a + b == 7 else mix(base, WHITE, .1)
            return mix(base, border, .22) if y % 2 else base
        return Tile(fn).image()
    return paint


# ------------------------------------------------------------------------------------------------
# walls


def _shade(t):
    """A wall's face: its top edge catches the light, its foot is in the dark."""
    for x in range(N):
        t.put(x, 0, WHITE, .16)
        t.put(x, 14, BLACK, .14)
        t.put(x, 15, BLACK, .34)


def _stones(f, dark, light, seed, step=5.4):
    """Boulders fitted together, each lit from the upper left."""
    pts = [((i + .5) * step + (j % 2) * step / 2 - 1 + (h(i, j, seed) - .5) * 2.4, (j + .5) * step - 1 + (h(j, i, seed + 1) - .5) * 2.2) for i in range(-1, 4) for j in range(-1, 4)]

    def fn(x, y):
        d = sorted((math.hypot(x - a, y - b), k) for k, (a, b) in enumerate(pts))
        (d0, k), (d1, _) = d[0], d[1]
        a, b = pts[k]
        if d1 - d0 < 1.0:
            return dark
        c = mix(f, light if h(k, 7, seed) > .5 else dark, .28 * h(k, 8, seed))
        s = (x - a) + (y - b)
        return mix(c, light, .55) if s < -2 else mix(c, dark, .4) if s > 2.2 else c
    return fn


def wall(face, top, style, seed, accent=None, glow=None):
    """(side, top) for a wall in a land's two colours. `accent` is what's on it: moss, ice, seams of
    fire or light (in `glow`), coral, bones."""
    dark, light = mix(face, BLACK, .5), mix(face, WHITE, .3)
    if style == "brick":
        t = Tile(lambda x, y: dark)
        for j in range(4):
            off = (0, 4, 1, 5)[j]
            for i in range(-1, 3):
                x0 = i * 8 + off
                k = (i % 2) * 9 + j
                tone = mix(face, light if h(k, 1, seed) > .5 else dark, .3 * h(k, 2, seed))
                for x in range(x0 + 1, x0 + 8):
                    for y in range(j * 4 + 1, j * 4 + 4):
                        c = mix(tone, light, .5) if y == j * 4 + 1 or x == x0 + 1 else mix(tone, dark, .35) if y == j * 4 + 3 or x == x0 + 7 else tone
                        t.put(x, y, c)
    elif style == "grid":
        def fn(x, y):
            if x in (0, 15) or y in (0, 15):
                return dark
            if x == 1 or y == 1:
                return light
            if x == 14 or y == 14:
                return mix(face, dark, .6)
            d = abs(x - 7.5) + abs(y - 7.5)
            if d <= 5:
                return mix(glow, WHITE, .5) if d <= 1 else glow if d <= 3 else mix(face, dark, .7)
            return mix(face, light, .25) if x + y < 15 else mix(face, dark, .15)
        t = Tile(fn)
    elif style == "planks":
        def fn(x, y):
            k, u = x // 4, x % 4
            tone = mix(face, light if h(k, 1, seed) > .5 else dark, .3 * h(k, 2, seed))
            if u == 0:
                return dark
            if u == 1:
                return mix(tone, light, .45)
            return mix(tone, dark, .35) if math.sin(y * .6 + 2 * math.sin(x * 2 + k + seed)) > .7 or u == 3 else tone
        t = Tile(fn)
        for y0 in (3, 11):
            for x in range(N):
                t.put(x, y0, (138, 146, 164)); t.put(x, y0 + 1, (66, 72, 88)); t.put(x, y0 + 2, BLACK, .3)
            for k in range(4):
                t.put(k * 4 + 2, y0, (214, 222, 236))
    elif style == "comb":
        def fn(x, y):
            (i, j), rim, dx, dy = hexes(x, y)
            if rim < 1.2:
                return light if dy > 0 else mix(face, light, .5)
            full = h(i, j, seed) > .45
            if full:
                return glow if dx + dy < -1.4 else mix(glow, face, .35) if dx + dy < 2 else mix(glow, face, .7)
            return mix(dark, BLACK, .35) if dx + dy < 1 else dark
        t = Tile(fn)
    else:
        t = Tile(_stones(face, dark, light, seed))
    if accent == "moss":
        for x in range(N):
            n = 1 + int(h(x // 2, 3, seed) * 5)
            for y in range(n):
                t.put(x, y, glow, .85 if y < n - 1 else .6)
            t.put(x, 0, WHITE, .2); t.put(x, n, BLACK, .3)
    elif accent == "ice":
        for x in range(N):
            n = 1 + int(h(x // 2, 5, seed) * 4 + (2 if x % 5 == seed % 5 else 0))
            for y in range(n):
                t.put(x, y, glow, .95 if y < 2 else .6)
    elif accent == "seams":
        for y in range(N):
            for x in range(N):
                if t.p[y][x] == dark and h(x // 3, y // 3, seed) > .42:
                    t.p[y][x] = mix(glow, WHITE, .35) if h(x, y, seed) > .75 else glow
    elif accent == "studs":
        for x, y in spots(seed, 3, 3, 13, 6):
            for dx, dy, f in ((0, 0, 1), (1, 0, .8), (0, 1, .8), (1, 1, .5)):
                t.put(x + dx, y + dy, mix(glow, WHITE, .5) if (dx, dy) == (0, 0) else glow, f)
            t.put(x + 1, y + 2, BLACK, .4); t.put(x + 2, y + 1, BLACK, .3)
    elif accent == "skulls":
        x, y = 5, 5
        for dy, row in enumerate((".www.", "wwwww", "wkwkw", "wwkww", ".w.w.")):
            for dx, c in enumerate(row):
                if c != ".":
                    t.put(x + dx, y + dy, mix(glow, WHITE, .3) if c == "w" and dx + dy < 4 else glow if c == "w" else (20, 8, 8))
        for dx in range(5):
            t.put(x + dx, y + 5, BLACK, .4)
    elif accent == "band":
        for x in range(N):
            t.put(x, 5, mix(glow, WHITE, .35)); t.put(x, 6, glow); t.put(x, 9, glow); t.put(x, 10, mix(glow, BLACK, .45))
            u = x % 8
            for y in (7, 8):
                t.put(x, y, mix(glow, WHITE, .5) if (u, y) in ((3, 7), (4, 8), (3, 8), (4, 7)) else mix(face, BLACK, .45))
    _shade(t)

    tl, td = mix(top, WHITE, .32), mix(top, BLACK, .32)

    def cap(x, y):
        e = min(x, y, 15 - x, 15 - y)
        if e == 0:
            return mix(top, BLACK, .5)
        if e == 1:
            return tl if x == 1 or y == 1 else td
        v = blotch(x, y, seed + 3)
        return mix(top, tl, .4) if v > .6 else mix(top, td, .4) if v < .4 else top
    c = Tile(cap)
    if accent in ("moss", "ice"):
        for y in range(1, 15):
            for x in range(1, 15):
                if accent == "ice" or blotch(x, y, seed + 8, 4) > .46:
                    c.put(x, y, glow, .8 if blotch(x, y, seed, 4) > .45 else .6)
    elif style == "grid":
        for d in range(-3, 4):
            for e in range(-3, 4):
                if abs(d) + abs(e) <= 3:
                    c.put(7.5 + d, 7.5 + e, glow, .9 if abs(d) + abs(e) < 2 else .5)
    elif accent == "seams":
        for k in range(12):
            c.put(3 + k * .9, 5 + 3 * math.sin(k * .8 + seed), glow, .9)
    elif style == "planks":
        for y in (5, 10):
            for x in range(1, 15):
                c.put(x, y, BLACK, .4); c.put(x, y + 1, WHITE, .14)
    elif style == "comb":
        for y in range(2, 14):
            for x in range(2, 14):
                if hexes(x, y)[1] < 1.1:
                    c.put(x, y, face, .6)
    elif style == "brick":
        for x in range(2, 14):
            c.put(x, 7, BLACK, .3); c.put(x, 8, WHITE, .1)
        for y in range(2, 14):
            c.put(5 if y < 7 else 10, y, BLACK, .3)
    return t.image(), c.image()


# what each wall carries: (accent, colour)
ACCENTS = {
    "R2 Cube Wall": (None, "#3fc6e0"), "R2 Dark Wall": ("seams", "#a01828"), "R2 Lost Wall": ("moss", "#3a8a7c"),
    "R2 Coral Wall": ("studs", "#ffd0b4"), "R2 Hull Wall": (None, None), "R2 Tomb Wall": ("band", "#2a6ac0"),
    "R2 Bone Wall": ("skulls", "#f0e6cc"), "R2 Garden Wall": ("moss", "#4e8c34"), "R2 Obsidian Wall": ("seams", "#f0701c"),
    "R2 Kingdom Wall": ("band", "#6a46a8"), "R2 Honeycomb Wall": (None, "#ffc830"), "R2 Bazaar Wall": ("band", "#8a3478"),
    "R2 Meteor Wall": ("seams", "#5ad8ff"), "R2 Blight Wall": ("studs", "#a8e040"), "R2 Rime Wall": ("ice", "#e6f6ff"),
    "R2 Church Wall": ("moss", "#6a8c2c"), "R2 Hollow Wall": (None, None), "R2 Jungle Wall": ("moss", "#3c9440"),
    "R2 Tavern Wall": (None, None),
}
