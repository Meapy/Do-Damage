"""The Elder dungeons' floors and walls, 16 by 16 (tools/elder/tiles.py): one stone, wood or growth for each
dungeon instead of the regular ones darkened to the same brown. The makers are Realm 2's
(tools/realm2/drawn/floors.py) and those below.

FLOORS: a ground's name -> what paints one tile of it from a seed, and how many variants. WALLS: a wall's name
-> what paints (side, top) from a seed and a frame, the variants, and the frames if it burns. Floors stay dark
and quiet, to read a shot over; the braziers' light is laid on by the builder."""
import math

from realm2.drawn.floors import (BLACK, N, TAU, WHITE, Tile, blotch, earth, field, h, mix, p_cracks, p_dunes, p_flagstones, p_grid, p_petals, p_planks,
                                 p_speckle, p_stars, p_water, slabs, spots, wall)


def c(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


# ------------------------------------------------------------------------------------------------
# floors


def p_scales(base, dark, light, rim=None):
    """A dragon's own scales, overlapping, for its side of the hall."""
    def paint(seed):
        def fn(x, y):
            for j in (3, 2, 1, 0, -1):
                cy = j * 4 + .6
                for i in range(-1, 4):
                    cx = i * 5.334 + (2.667 if j % 2 else 0)
                    d = math.hypot((x - cx) / 3.05, (y - cy) / 4.9)
                    if y >= cy - 1 and d <= 1.02:
                        v = h(i % 3, j % 4, seed)
                        q = mix(base, light if v > .5 else dark, .3 * abs(v - .5) * 2)
                        if d > .78:
                            return mix(q, dark, .8)
                        if d > .58 and y > cy + 1:
                            return mix(q, rim or light, .55)
                        return mix(q, light, .32) if x < cx - .4 else q
            return mix(base, dark, .85)
        return Tile(fn).image()
    return paint


def p_marble(stone, vein, gold, sides="", inlay=False):
    """Polished slabs with a vein through them; `sides` are those with a line of gold (u, d, l, r)."""
    def paint(seed):
        lite = mix(stone, WHITE, .14)

        def fn(x, y):
            v = math.sin((x * .5 + y * .9) + 3 * blotch(x, y, seed, 6) + seed)
            q = mix(stone, vein, .55) if abs(v) < .1 else mix(stone, lite, .8) if v > .6 else stone
            if x == 0 or y == 0:
                return mix(stone, BLACK, .42)
            if x == 1 or y == 1:
                return mix(q, WHITE, .12)
            if x == 15 or y == 15:
                return mix(q, BLACK, .2)
            return q
        t = Tile(fn)
        for s in sides:
            for k in range(N):
                for off, m in ((3, 1), (4, .55)):
                    x, y = {"u": (k, off), "d": (k, 15 - off), "l": (off, k), "r": (15 - off, k)}[s]
                    t.put(x, y, mix(gold, BLACK, .3) if off == 4 else gold, m)
        if inlay:
            for y in range(N):
                for x in range(N):
                    d = abs(x - 7.5) + abs(y - 7.5)
                    if d in (6, 5):
                        t.put(x, y, gold if d == 6 else mix(gold, BLACK, .4), .9)
                    elif d < 3:
                        t.put(x, y, inlay, .85 if d > 1 else 1)
            t.put(7, 7, mix(inlay, WHITE, .6))
        return t.image()
    return paint


def p_seal(stone, mortar, light, mark, kind, every=1):
    """A slab with something carved in it, one in `every`."""
    def paint(seed):
        if seed // 7 % every:
            return slabs(stone, mortar, light, seed).image()
        t = Tile(lambda x, y: mix(stone, mortar, .55) if x in (0, 15) or y in (0, 15) else mix(stone, light, .4) if x == 1 or y == 1
                 else mix(stone, mortar, .3) if x == 14 or y == 14 else mix(stone, mortar, .2 * (blotch(x, y, seed) > .58)))
        if kind == "ring":
            for a in range(0, 360, 8):
                x, y = 7.5 + 4.8 * math.cos(math.radians(a)), 7.5 + 4.8 * math.sin(math.radians(a))
                t.put(round(x + .4), round(y + .4), light, .22)
                t.put(round(x), round(y), mark, .8)
            for x, y in ((7, 7), (8, 7), (7, 8), (8, 8)):
                t.put(x, y, mark, .7)
        elif kind == "skull":
            for y, row in enumerate((".####.", "######", "#..#..", "######", ".#.##.", ".#.#..")):
                for x, q in enumerate(row):
                    t.put(5 + x, 5 + y, mark if q == "#" else BLACK, .62 if q == "#" else .4 if 0 < y < 5 else 0)
        elif kind == "quad":
            for k in range(1, 15):
                t.put(7, k, mortar, .7); t.put(8, k, light, .25); t.put(k, 7, mortar, .7); t.put(k, 8, light, .25)
            for x, y in ((3, 3), (12, 3), (3, 12), (12, 12)):
                t.put(x, y, mark, .55)
        elif kind == "snake":
            for k in range(40):
                u = k / 39
                a = u * TAU * 1.7 - .6
                r = 1.4 + 4.4 * u
                t.put(round(7.5 + r * math.cos(a)), round(7.5 + r * math.sin(a)), mark, .7 if k % 3 else .95)
        elif kind == "flame":
            for y, row in enumerate(("...#...", "..##...", "..###.#", ".#####.", "###.###", "##...##", ".##.##.")):
                for x, q in enumerate(row):
                    if q == "#":
                        t.put(4 + x, 4 + y, mark, .75)
        elif kind == "studs":
            for x, y in ((3, 3), (12, 3), (3, 12), (12, 12)):
                t.put(x, y, mix(mark, WHITE, .3)); t.put(x + 1, y, mark, .8); t.put(x, y + 1, mark, .8); t.put(x + 1, y + 1, mortar, .8)
        elif kind == "stripes":
            for y in (4, 7, 10):
                for x in range(3, 13):
                    t.put(x, y, mark, .8); t.put(x, y + 1, mortar, .8)
        return t.image()
    return paint


def p_signs(base, dark, mark, *signs):
    """A slab with a sign cut in it and filled: `signs` in turn, None a plain one."""
    def paint(seed):
        t = Tile(lambda x, y: mix(base, dark, .85) if x == 0 or y == 0 else mix(base, WHITE, .12) if x == 1 or y == 1 else mix(base, BLACK, .25) if x == 15 or y == 15
                 else mix(base, dark, .5 * blotch(x, y, seed)))
        rows = signs[seed // 7 % len(signs)] or ()
        x0, y0 = 8 - (len(rows[0]) if rows else 0) // 2, 8 - len(rows) // 2
        for y, row in enumerate(rows):
            for x, q in enumerate(row):
                if q == "#":
                    t.put(x0 + x + 1, y0 + y + 1, dark, .6)
        for y, row in enumerate(rows):
            for x, q in enumerate(row):
                if q == "#":
                    t.put(x0 + x, y0 + y, mix(mark, WHITE, .22) if y < 2 else mark, .9)
        return t.image()
    return paint


NILE = (("..####..", ".#.##.#.", "#######.", ".#...#..", "..#...##"), (".##.", "#..#", "#..#", ".##.", "####", ".##.", ".##."), (".#.#.#.", "..###..", "#######", "..###..", ".#.#.#."),
        ("..##...", ".#.#...", "..###..", "..#####", "...##.#", "...#..."))
CROWNS = (("#..#..#", "##.#.##", "#######", ".#####.", ".......", ".#####."), (".#####.", "#..#..#", "#.###.#", ".#####.", "..#.#.."), None, ("...#...", "..###..", ".#.#.#.", "##.#.##", ".#.#.#.", "..###..", "...#..."))
EYES = (("..####..", ".##..##.", "##.##.##", ".##..##.", "..####.."), None, ("...#...", ".#.#.#.", "..###..", "#######", "..###..", ".#.#.#.", "...#..."), None)


def p_crust(crust, hot, bright):
    """Lava with its skin breaking up; it flows, so it runs on from tile to tile."""
    def paint(seed):
        def fn(x, y):
            v = field(x, y)
            return bright if v > .95 else hot if v > .87 else mix(hot, crust, .55) if v > .78 else mix(crust, hot, .16) if v > .5 else crust
        return Tile(fn).image()
    return paint


def p_deep(dark, glow, star):
    """What the void is made of: slow currents of light far down, and what looks back."""
    def paint(seed):
        def fn(x, y):
            v = field(x, y)
            return mix(dark, glow, .1 if v < .55 else .26 if v < .78 else .5 if v < .93 else .8)
        t = Tile(fn)
        for x, y in spots(seed, 3, 1, 15, 5):
            t.put(x, y, star, .9); t.put(x + 1, y, star, .25); t.put(x, y + 1, star, .25)
        return t.image()
    return paint


def p_seabed(sand, dark, light, weed):
    def paint(seed):
        t = Tile(lambda x, y: (lambda v: mix(sand, light, .4) if v > .8 else mix(sand, dark, .35) if v < -.7 else sand)(math.sin(TAU * (2 * y + math.sin(TAU * x / 16) * 1.6) / 16 + 1)))
        k = seed // 7 % 4
        if k == 0:
            for x, y in spots(seed, 2, 3, 13, 6):
                for i in range(5):
                    t.put(x + (i // 2) % 2, y + 2 - i, weed, .5 + i * .08); t.put(x + 1 + (i // 2) % 2, y + 2 - i, dark, .5)
        elif k == 1:        # a shell
            x, y = spots(seed, 1, 4, 11)[0]
            for dx, dy in ((0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1), (1, 2)):
                t.put(x + dx, y + dy, mix(light, WHITE, .4 - .2 * dy), .8)
            t.put(x + 1, y, dark, .4); t.put(x + 1, y + 3, dark, .6); t.put(x + 2, y + 2, dark, .5)
        else:
            for x, y in spots(seed, 4, 1, 14, 4):
                t.put(x, y, light, .7); t.put(x, y + 1, dark, .5)
        return t.image()
    return paint


def p_mould(stone, mortar, light, growth, amount=.62):
    """Flagstones something is growing over."""
    def paint(seed):
        t = slabs(stone, mortar, light, seed)
        for y in range(N):
            for x in range(N):
                v = blotch(x, y, seed + 11, 5)
                if v > amount and h(x, y, seed) > .25:
                    t.put(x, y, growth, .55 if v > amount + .1 else .32)
        return t.image()
    return paint


def p_dusted(stone, mortar, light, sand):
    """Slabs half under a drift."""
    def paint(seed):
        t = slabs(stone, mortar, light, seed)
        for y in range(N):
            for x in range(N):
                v = blotch(x, y, seed + 5, 6) + .1 * math.sin(x * .7 + y)
                if v > .52:
                    t.p[y][x] = mix(sand, light, .3) if v > .7 else mix(sand, mortar, .12) if h(x, y, seed) > .8 else sand
                elif v > .47:
                    t.put(x, y, mortar, .3)
        return t.image()
    return paint


def p_ice(deep, ice, shine):
    """A frozen floor: cracks running white, a bubble or two under it."""
    def paint(seed):
        t = Tile(lambda x, y: mix(deep, ice, .25 + .5 * blotch(x, y, seed, 6)))
        k = seed // 7 % 4
        for a, b, d, n in (((0, 11, -.5, 12),), ((4, 0, 1.2, 10),), ((15, 9, 2.7, 9), (9, 15, -1.9, 5)), ())[k]:
            x, y = a, b
            for i in range(n):
                t.put(x, y, shine, .75); t.put(x, y + 1, deep, .35)
                x += math.cos(d); y += math.sin(d)
                d += (h(i, k, seed) - .5) * .8
        for x, y in spots(seed + 3, 2, 2, 13, 6):
            t.put(x, y, shine, .8); t.put(x + 1, y, shine, .35); t.put(x, y + 1, shine, .35)
        for i in range(4):
            t.put(3 + i, 5 - i, WHITE, .16)
        return t.image()
    return paint


def p_blood(paint_, blood, amount=.6):
    def paint(seed):
        img = paint_(seed)
        t = Tile(lambda x, y: img.getpixel((x, y))[:3])
        for y in range(N):
            for x in range(N):
                v = blotch(x, y, seed + 21, 6)
                if v > amount:
                    t.put(x, y, blood, .85 if v > amount + .12 else .6)
        for x, y in spots(seed + 2, 4, 1, 14, 4):
            t.put(x, y, blood, .8)
        return t.image()
    return paint


def rug(base, border, gold, mark):
    """A rug many tiles wide: (its middle, the edge on its west, its outer corner, its inner corner)."""
    def middle(seed):
        def fn(x, y):
            d = abs(x - 7.5) + abs(y - 7.5)
            e = min(d, abs(15 - d))
            q = mix(base, BLACK, .16) if (x + y) % 2 else base
            return mix(q, mark, .55) if d == 7 or d == 8 else mark if d <= 1 else mix(q, mark, .5) if d <= 3 and d != 2 else mix(q, mark, .3) if d >= 13 else q
        return Tile(fn).image()

    def band(k):
        return (mix(border, BLACK, .45), gold, mix(border, BLACK, .12), border, gold)[k]

    def only(test):
        def paint(seed):
            img = Tile(lambda x, y: band(min(4, test(x, y)[1]))).image()
            for y in range(N):
                for x in range(N):
                    if not test(x, y)[0]:
                        img.putpixel((x, y), (0, 0, 0, 0))
            return img
        return paint
    edge = only(lambda x, y: (x < 5, x))
    outer = only(lambda x, y: (min(x, y) < 5, min(x, y)))
    inner = only(lambda x, y: (max(x, y) < 5, max(x, y)))
    return middle, edge, outer, inner


def drop_edge(rim, corner=None):
    """The brink of a floor over nothing: `None`, "corner" (only the diagonal is empty) or "inner" (both sides are)."""
    def paint(seed):
        def d(x, y):
            return max(x, y) if corner == "corner" else min(x, y) if corner == "inner" else x
        img = Tile(lambda x, y: BLACK if d(x, y) < 2 + (h(x + y, 3, 5) > .6) else mix(rim, BLACK, .5) if d(x, y) == 3 else rim).image()
        for y in range(N):
            for x in range(N):
                if d(x, y) > 3:
                    img.putpixel((x, y), (0, 0, 0, 0))
        return img
    return paint


def p_stair(k):
    """The Forgotten King's steps, their carpet in rags: nine pieces, the gold on the outer rows."""
    row, col = (k - 1) // 3, (k - 1) % 3

    def paint(seed):
        base, border, gold, stone = c("#6c1020"), c("#3c0814"), c("#b88428"), c("#34343e")

        def fn(x, y):
            Y = y + row * 16
            step = y % 8
            cloth = blotch(x, y, 31 + k * 17, 6) + .06 * math.sin(x * 1.3 + y)
            if cloth > .64:
                q = mix(stone, WHITE, .16) if step == 0 else mix(stone, BLACK, .45) if step == 7 else mix(stone, BLACK, .2 * h(x, y, k))
                return q
            if cloth > .6:
                return mix(base, BLACK, .55)
            q = gold if Y in (2, 45) else border if Y < 4 or Y > 43 else base if (x + y) % 2 else mix(base, BLACK, .12)
            return mix(q, WHITE, .14) if step == 0 else mix(q, BLACK, .4) if step == 7 else q
        return Tile(fn).image()
    return paint


def p_strip(cloth, gold, across):
    """A runner laid over the floor (a ground's Top): nothing at its sides."""
    def paint(seed):
        def at(x, y):
            return y if across else x
        img = Tile(lambda x, y: gold if at(x, y) in (4, 11) else mix(cloth, BLACK, .35) if at(x, y) in (3, 12) else mix(cloth, WHITE, .12) if (x + y) % 4 == 0 else cloth).image()
        for y in range(N):
            for x in range(N):
                if not 3 <= at(x, y) <= 12:
                    img.putpixel((x, y), (0, 0, 0, 0))
        return img
    return paint


# ------------------------------------------------------------------------------------------------
# walls: what hangs on one, stands before it or is cut in it


class Side:
    """A wall's side to draw on, by hand."""

    def __init__(self, img):
        self.t = Tile(lambda x, y: img.getpixel((x, y))[:3])
        self.put = self.t.put

    def art(self, x, y, rows, key):
        for j, row in enumerate(rows):
            for i, q in enumerate(row):
                if q in key:
                    v = key[q]
                    self.put(x + i, y + j, *(v if isinstance(v[0], tuple) else (v,)))

    def box(self, x0, y0, x1, y1, q, f=1.0):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, q, f)


FLAME = {"r": c("#c8320c"), "o": c("#f07c14"), "y": c("#ffcc40"), "w": c("#fff4b8"), "k": (18, 14, 16), "g": c("#6c5a44"), "i": c("#5c5a66"), "I": c("#8c8a98")}
GLIMMER = {"r": c("#146a5a"), "o": c("#28b48c"), "y": c("#84f0c4"), "w": c("#e8fff4"), "k": (12, 14, 20), "g": c("#5a6470"), "i": c("#4a5464"), "I": c("#8494a4")}


def torch(key=FLAME):
    frames = ((".r.", "roy", "oyo", ".w."), ("..r", "oyr", "oyo", ".w."), ("r..", "ryo", "owo", ".y."))

    def put(s, seed, f):
        for dx in range(-3, 4):
            for dy in range(-3, 4):
                if dx * dx + dy * dy < 13:
                    s.put(7 + dx, 5 + dy, key["o"], .16 if dx * dx + dy * dy > 5 else .3)
        s.art(6, 3, frames[f], key)
        s.art(5, 7, ("IiiiI", ".iIi.", "..i..", "..i..", "..k.."), key)
    return put


def candles(key=FLAME):
    def put(s, seed, f):
        s.box(2, 11, 13, 11, key["I"]); s.box(2, 12, 13, 12, key["i"]); s.box(3, 13, 12, 13, (0, 0, 0), .4)
        for n, (x, q) in enumerate(((3, 3), (7, 5), (11, 4))):
            s.box(x, 11 - q, x + 1, 10, c("#e8dcc0")); s.box(x + 1, 11 - q, x + 1, 10, c("#a89878"))
            up = (f + n) % 3
            s.put(x, 10 - q, key["w"]); s.put(x + (up == 1), 9 - q, key["y"]); s.put(x + (up != 2), 8 - q, key["o"], .8 if up else .4)
            for dx, dy in ((-1, 0), (2, 0), (0, -2), (1, -2)):
                s.put(x + dx, 9 - q + dy, key["o"], .25)
    return put


def shelf(woods, books):
    def put(s, seed, f):
        s.box(1, 1, 14, 14, woods[0]); s.box(2, 2, 13, 13, (14, 10, 12))
        for j, y in enumerate((2, 6, 10)):
            x = 2
            k = 0
            while x < 13:
                w = 1 + (h(k, j, seed) > .55)
                if h(k, j + 9, seed) > .14:
                    q = books[int(h(k, j + 4, seed) * len(books)) % len(books)]
                    top = y + (h(k, j + 2, seed) > .6)
                    s.box(x, top, min(13, x + w - 1), y + 2, q); s.box(x, top, x, y + 2, mix(q, WHITE, .3)); s.put(x, top + 1, c("#d8b050"), .7)
                x += w
                k += 1
            s.box(2, y + 3, 13, y + 3, woods[1])
    return put


def bars(iron):
    def put(s, seed, f):
        s.box(1, 2, 14, 14, (8, 8, 12))
        for x in (2, 5, 8, 11, 14):
            s.box(x - 1, 2, x - 1, 14, iron); s.box(x, 2, x, 14, mix(iron, BLACK, .5))
        for y in (4, 11):
            s.box(1, y, 14, y, mix(iron, WHITE, .25)); s.box(1, y + 1, 14, y + 1, mix(iron, BLACK, .5))
        if seed % 2:
            s.art(6, 6, ("www", "kwk", "www"), {"w": c("#d8d4c0"), "k": (0, 0, 0)})
    return put


def window(frame, glass, moon=None, flash=None):
    def put(s, seed, f):
        g = flash if f and flash else glass
        for y in range(2, 14):
            w = 4 if y > 4 else (2, 3, 4)[y - 2]
            for x in range(8 - w, 8 + w):
                s.put(x, y, mix(g, WHITE, .18) if (x + y) % 5 == 0 else mix(g, BLACK, .25) if y > 9 else g)
            s.put(7 - w, y, frame); s.put(8 + w, y, mix(frame, BLACK, .4))
        for x in range(5, 11):
            s.put(x, 1, frame)
        s.box(3, 14, 12, 14, frame); s.box(7, 2, 7, 13, mix(frame, BLACK, .2)); s.box(4, 8, 11, 8, mix(frame, BLACK, .2))
        if moon:
            for x, y in ((9, 4), (10, 4), (9, 5), (10, 5), (10, 6)):
                s.put(x, y, moon)
    return put


def picture(gold, back, rows, key, y=3, half=None):
    def put(s, seed, f):
        x0, x1 = (2, 13) if not half else (2, 15) if half == "l" else (0, 13)
        s.box(x0, 2, x1, 13, mix(gold, BLACK, .35)); s.box(x0, 2, x1, 2, mix(gold, WHITE, .35)); s.box(x0 + (half != "r"), 3, x1 - (half != "l"), 12, gold)
        s.box(x0 + 2 * (half != "r"), 4, x1 - 2 * (half != "l"), 11, back)
        r = rows[seed // 7 % len(rows)]
        s.art(x0 + 2 * (half != "r"), 4, r, key)
        s.box(x0, 14, x1, 14, (0, 0, 0), .5)
    return put


def carved(mark, *signs):
    def put(s, seed, f):
        r = signs[seed // 7 % len(signs)]
        if not r:
            return
        x0, y0 = 8 - (len(r[0]) + 1) // 2, 8 - (len(r) + 1) // 2
        for j, row in enumerate(r):
            for i, q in enumerate(row):
                if q != ".":
                    s.put(x0 + i + 1, y0 + j + 1, WHITE, .16)
        s.art(x0, y0, r, {"#": mark, "+": mix(mark, WHITE, .5), "k": (10, 10, 14)})
    return put


def holes(s, seed, f):
    for x, y in spots(seed, 3, 2, 12, 5):
        s.box(x, y, x + 2, y + 2, (8, 8, 10)); s.box(x + 1, y - 1, x + 1, y + 3, (8, 8, 10)); s.box(x, y + 3, x + 2, y + 3, WHITE, .14)
        if h(x, y, seed) > .4:
            s.put(x, y + 1, c("#d8f048")); s.put(x + 2, y + 1, c("#d8f048"))


def broken(s, seed, f):
    x, y = 4 + seed % 5, 0
    while y < 15:
        s.put(x, y, BLACK, .85); s.put(x + 1, y, BLACK, .5); s.put(x - 1, y, WHITE, .2)
        x += (h(x, y, seed) > .5) * 2 - 1
        y += 1
    for x, y in ((2, 11), (11, 5), (12, 12)):
        s.box(x, y, x + 2, y + 1, BLACK, .6)


def arch(stone):
    def put(s, seed, f):
        for y in range(1, 16):
            for x in range(1, 15):
                d = math.hypot((x - 7.5) / 6, (y - 9) / 7.4) if y < 9 else abs(x - 7.5) / 6
                if d <= 1.1:
                    s.put(x, y, (10, 9, 16) if d < .7 else mix(stone, WHITE, .22) if d < .84 and x < 8 else stone if d < .95 else mix(stone, BLACK, .5))
        s.box(7, 1, 8, 3, mix(stone, WHITE, .3))
    return put


def pillar(stone, gold=None):
    def put(s, seed, f):
        for x in range(4, 12):
            q = (.1, .32, .2, .06, -.1, -.24, -.4, -.55)[x - 4]
            s.box(x, 0, x, 15, mix(stone, WHITE if q > 0 else BLACK, abs(q)))
            if x % 2 and 4 < x < 11:
                s.box(x, 3, x, 12, BLACK, .2)
        for y0 in (0, 13):
            s.box(3, y0, 12, y0 + 2, gold or mix(stone, WHITE, .1)); s.box(3, y0, 12, y0, WHITE, .3); s.box(3, y0 + 2, 12, y0 + 2, BLACK, .45)
    return put


def grown(vine, leaf):
    def put(s, seed, f):
        x = 3 + seed % 9
        for y in range(0, 14):
            s.put(x, y, vine); s.put(x + 1, y, BLACK, .3)
            if y % 3 == 1:
                q = 1 if y % 2 else -1
                s.put(x + q, y, leaf); s.put(x + 2 * q, y, leaf); s.put(x + 2 * q, y - 1, mix(leaf, WHITE, .25))
            x += (h(x, y, seed) > .72) - (h(x, y, seed + 1) > .72)
    return put


def coral(cols):
    def put(s, seed, f):
        for n, (x, y) in enumerate(spots(seed, 3, 2, 12, 5)):
            q = cols[n % len(cols)]
            for dx, dy in ((1, 3), (1, 2), (0, 1), (2, 1), (0, 0), (2, 0), (1, 1), (3, 0)):
                s.put(x + dx, y + dy, mix(q, WHITE, .3) if dy == 0 else q)
            s.box(x, y + 4, x + 3, y + 4, BLACK, .3)
    return put


def scaled(base, dark, light, gold):
    """A dragon's wall: scales over the whole of it between bands of gold; its top a hoard-stone."""
    floor = p_scales(base, dark, light)

    def paint(seed, f=0):
        s = Side(floor(seed))
        for y, q in ((0, mix(gold, WHITE, .35)), (1, gold), (2, mix(gold, BLACK, .6)), (13, mix(gold, WHITE, .2)), (14, gold), (15, mix(gold, BLACK, .6))):
            s.box(0, y, 15, y, q)
        _, top = wall(base, dark, "brick", seed)
        s2 = Side(top)
        for k in range(1, 15):
            for x, y in ((k, 1), (k, 14), (1, k), (14, k)):
                s2.put(x, y, gold, .8)
        return s.t.image(), s2.t.image()
    return paint


def made(face, top, style, accent=None, glow=None, *over):
    """A wall of Realm 2's kinds with something on it."""
    def paint(seed, f=0):
        side, cap = wall(face, top, style, seed, accent, glow)
        if over:
            s = Side(side)
            for fn in over:
                fn(s, seed, f)
            side = s.t.image()
        return side, cap
    return paint


def flat_top(paint_, stone, line):
    """The same wall, its top one plain course, to join its neighbours whichever way they lie."""
    def paint(seed, f=0):
        def fn(x, y):
            return mix(stone, line, .5) if (y % 8 == 0 or (x + (y // 8) * 6) % 12 == 0) else mix(stone, WHITE, .14) if y % 8 == 1 else mix(stone, line, .16 * (blotch(x, y, 4) > .55))
        return paint_(seed, f)[0], Tile(fn).image()
    return paint


# ------------------------------------------------------------------------------------------------
# the dungeons

SANDS = (c("#5c4a30"), c("#2c2216"), c("#8c744a"))              # the Tomb's
JADE = (c("#2c4438"), c("#121e1a"), c("#4e7460"))               # the Snake Pit's
CRYPT = (c("#383e48"), c("#15181f"), c("#5c6674"))              # the Undead Lair's
BASALT = (c("#34201f"), c("#120808"), c("#5e3a34"))             # the Abyss's
SHIP = (c("#24403f"), c("#0b1719"), c("#4a7470"))               # Davy's
NIGHT = (c("#2c2a40"), c("#100e1a"), c("#4c4868"))              # the Manor's
WARDS = (c("#3a3a48"), c("#16161e"), c("#5e6072"))              # the Shatters'
ALTAR = (c("#28202a"), c("#0c080e"), c("#483a4a"))              # the Cultists'
WHITESTONE, VEIN, GILT = c("#5c5c6a"), c("#3a3a48"), c("#c89438")
SOIL = (c("#3a2c22"), c("#1c1410"), c("#5c4836"))
GRASS = (c("#24402a"), c("#101f16"), c("#467048"))
BLUEGRASS = (c("#1e3c40"), c("#0e1e22"), c("#3c6c6c"))
WINE = c("#8c1428")
DRAKES = {"Black": (c("#3a2658"), c("#140c24"), c("#7050a4")), "Blue": (c("#1e4076"), c("#0a1830"), c("#4a84c8")),
          "Green": (c("#305424"), c("#10200c"), c("#68983c")), "Red": (c("#782018"), c("#280a0a"), c("#c85030"))}
WAX = [c("#7c2430"), c("#2c5474"), c("#3c6c44"), c("#8c6c2c"), c("#5c3c78")]

_rug_manor = rug(c("#5c1020"), c("#340810"), c("#a87828"), c("#94303c"))
_rug_ship = rug(c("#1c3458"), c("#0e1c34"), c("#7c8c78"), c("#3c6c94"))


def _slab(p, crack=True):
    return p_flagstones(*p)


FLOORS = {
    # the Tomb of the Ancients
    "Sandstone Tile": (_slab(SANDS), 6), "Cracked Sandstone Tile": (p_cracks(SANDS[0], SANDS[1]), 5), "Sand Covered Tile": (p_dusted(*SANDS, c("#7a6238")), 6),
    "Missing Tile": (p_dunes(c("#6c5632"), c("#94784a"), c("#40301c")), 4), "Gold Tile": (p_signs(c("#5c4418"), c("#2c1e08"), c("#d8a434"), *NILE), 4),
    # the Pirate Cave
    "Brown Lines": (p_planks(c("#4a3424"), c("#1c1210"), c("#7a5a3c")), 5), "Light Sand": (p_speckle(c("#6c5c40"), c("#40342a"), c("#988460"), .2, "sand"), 6), "Shallow Water": (p_water(c("#14384c"), c("#2c7080"), c("#a4e4e0")), 3),
    # the Spider Den, the Forbidden Jungle
    "Dirt": (p_speckle(*SOIL, .3), 6), "Dirt Hole": (p_speckle(c("#241a16"), c("#0c0808"), c("#443428"), .3), 4), "SpiderDirt": (p_speckle(c("#342a26"), c("#16100e"), c("#564840"), .3), 6), "Spider Dirt Hole": (p_speckle(c("#1e1816"), c("#0a0808"), c("#3a302c"), .3), 4),
    "Dark Cobblestone": (p_speckle(c("#38403a"), c("#141a16"), c("#5e6c5c"), .3, "shingle"), 5), "Undergrowth": (p_speckle(c("#28401e"), c("#101e0c"), c("#507434"), .5, "grass"), 6),
    # the Snake Pit
    "Brown Closed": (p_seal(*JADE, c("#6cb48c"), "snake", 6), 6), "Brown Quad": (_slab(JADE), 6), "Brown Closed Broken 1": (p_cracks(JADE[0], JADE[1]), 4), "Brown Closed Broken 2": (p_mould(*JADE, c("#4c7c2c"), .5), 5),
    "Metal Plates": (p_seal(c("#4c4028"), c("#1c1810"), c("#786844"), c("#a88c4c"), "studs"), 3), "Metal Plate Stripes": (p_seal(c("#4c4028"), c("#1c1810"), c("#786844"), c("#a88c4c"), "stripes"), 2),
    # the Undead Lair
    "Grey Closed": (_slab(CRYPT), 6), "Grey Quad": (p_mould(*CRYPT, c("#3c6450")), 6), "Grey Circle": (p_seal(*CRYPT, c("#8c98a0"), "skull"), 2),
    # the Abyss of Demons
    "Red Closed": (_slab(BASALT), 6), "Red Quad": (p_cracks(BASALT[0], c("#5c140c"), c("#d84c14")), 5), "Red Checker Board": (p_seal(*BASALT, c("#c4401c"), "flame"), 2), "Red Small Checks": (p_grid(c("#301a1e"), c("#6c2c28"), c("#c8481c")), 4),
    "Lava": (p_crust(c("#3a0e0a"), c("#c43c0c"), c("#fca024")), 2), "Hot Lava": (p_crust(c("#40120c"), c("#d0480c"), c("#ffb030")), 2),
    # the Ocean Trench
    "OceanFloor": (p_seabed(c("#263e60"), c("#101e38"), c("#4c7494"), c("#3c8c74")), 8),
    # the Party Zone, kept bright
    "Dark Sand": (p_speckle(c("#6c5438"), c("#443020"), c("#94784e"), .2, "sand"), 6), "Gold Sand": (p_dunes(c("#8c6c3c"), c("#b89458"), c("#5c4428")), 5), "Bridge Light": (p_planks(c("#7c5230"), c("#30200f"), c("#b07c48")), 4), "Yellow Grass": (p_speckle(c("#546424"), c("#2c3812"), c("#8c9c3c"), .5, "grass"), 5),
    "Tropical Water Deep": (p_water(c("#0c3c6c"), c("#1c6c9c"), c("#8cdcec")), 3), "Tropical Water Mid": (p_water(c("#14587c"), c("#2c8cac"), c("#a4ecec")), 3), "Tropical Water Surf": (p_water(c("#286c80"), c("#5cacb4"), c("#ecffff")), 3),
    # the Manor of the Immortals
    "Gothic Floor Slabs": (_slab(NIGHT), 6), "Gothic Floor Slabs 2": (p_cracks(NIGHT[0], NIGHT[1]), 4), "Gothic Floor Slabs 3": (p_mould(*NIGHT, c("#4c2c50"), .6), 5), "Gothic Big Tile": (p_marble(c("#302c48"), c("#5c4870"), c("#8c7038")), 5), "Gothic Rug": (_rug_manor[0], 1),
    "Black Water": (p_water(c("#0c0a18"), c("#2c2848"), c("#8480b0")), 3), "Black Water Light": (p_water(c("#16142a"), c("#3c3864"), c("#a4a0d0")), 3),
    # Davy Jones's Locker
    "GhostGround Dark": (p_planks(c("#142628"), c("#060d10"), c("#2a4a4a")), 5), "GhostGround Mid": (p_planks(c("#1c3436"), c("#091316"), c("#386060")), 5), "GhostGround Light": (p_planks(*SHIP), 5), "GhostGround ExLight": (p_planks(c("#2e4e4c"), c("#102022"), c("#5c8c84")), 5), "Ghostship Rug": (_rug_ship[0], 1),
    # the Lair of Draconis, a dragon's scales for each side; ivory for the Wyvern
    "LOD White Tile": (p_marble(c("#6c6458"), c("#4c4438"), GILT), 5), "LOD White Tile Dark": (p_marble(c("#524c46"), c("#38322c"), GILT), 5),
    "Dragon Tile Cream": (p_marble(c("#6c6458"), c("#4c4438"), GILT), 5), "Dragon Tile Cream 2": (p_marble(c("#5c5448"), c("#40382e"), GILT), 5), "GhostWater Slows": (p_water(c("#141c4c"), c("#344c94"), c("#a4c4fc")), 3),
    "Golden Earth Sand": (p_dunes(c("#6c5228"), c("#987a3c"), c("#403014")), 4), "Nexus Shop Tile tg": (p_signs(c("#5c4418"), c("#2c1e08"), c("#d8a434"), *NILE), 4),
    # the Shatters
    "shtrs Shattered Floor": (p_cracks(WARDS[0], WARDS[1]), 5), "shtrs Disaster Floor": (p_mould(*WARDS, c("#2c5c3c"), .5), 6), "Castle Stone Floor Tile": (p_seal(*WARDS, c("#8c90b0"), "ring"), 2), "shtrs Bridge": (p_flagstones(c("#484454"), c("#1a1824"), c("#726c84")), 6),
    "Oryx Room": (p_signs(c("#262c4c"), c("#10142a"), c("#7c8cdc"), *CROWNS), 4), "Green BigSmall Squares": (p_signs(c("#1e3c2c"), c("#0c1c14"), c("#54c884"), *CROWNS), 4), "Arena Dirt": (p_speckle(c("#4a3a2a"), c("#241a12"), c("#70583e"), .3), 5), "Dark Grass": (p_speckle(c("#243020"), c("#10180e"), c("#485a38"), .5, "grass"), 5),
    "Tutorial Wood Floor": (p_planks(c("#4a2e20"), c("#1c100c"), c("#784c34")), 5), "shtrs Pure Evil": (p_deep(c("#0a0416"), c("#5c1c9c"), c("#e0a0ff")), 3),
    # the Lost Halls
    "LH Hall Tile": (p_flagstones(c("#44424e"), c("#1a1922"), c("#6c6a7a")), 6), "LH Main Tile": (p_marble(WHITESTONE, VEIN, GILT), 6), "LH Titan Tile": (p_marble(WHITESTONE, VEIN, GILT, "", c("#a83c50")), 3), "LH Gem Tile": (p_marble(WHITESTONE, VEIN, GILT, "", c("#4c9cdc")), 3),
    "LH Water Tile": (p_water(c("#24304c"), c("#4c6890"), c("#c4dcf4")), 3),
    # the Cultist Hideout
    "LH Cult Main Tile": (_slab(ALTAR), 6), "LH Cult Bloody Tile": (p_blood(_slab(ALTAR), c("#5c0c16"), .55), 5), "LH Cult Top Tile H": (_slab(ALTAR), 6), "LH Cult Top Tile V": (_slab(ALTAR), 6),
    # the Void
    "LH Void Platform": (p_signs(c("#2a1e58"), c("#100a2c"), c("#e83c94"), *EYES), 4),
    # the Haunted Cemetery
    "Cemetery Grass": (p_speckle(*GRASS, .45, "grass"), 6), "Cemetery Grass No Walk": (p_speckle(*GRASS, .45, "grass"), 6), "Cemetery Grass Blue": (p_speckle(*BLUEGRASS, .45, "grass"), 6), "Cemetery Grass Blue Walkable": (p_speckle(*BLUEGRASS, .45, "grass"), 6),
    "Cemetery Grass Flowers": (p_petals(GRASS[0], GRASS[1], [c("#c8c8d8"), c("#a884c0"), c("#d8d8e4")]), 5), "Cemetery Grass Yellow": (p_petals(GRASS[0], GRASS[1], [c("#8c6c24"), c("#a8742c"), c("#6c5420")], True), 5), "Cemetery Stone Path": (p_mould(c("#444a50"), c("#1a2020"), c("#6c747a"), c("#345c38"), .5), 6),
    "Cemetery Stone Path No Walk": (p_mould(c("#444a50"), c("#1a2020"), c("#6c747a"), c("#345c38"), .5), 6), "Cemetery Dirt Pile": (p_speckle(c("#3c2e24"), c("#1a1410"), c("#5c4a3a"), .4), 4), "Cracked Purple Stone": (p_cracks(c("#40344c"), c("#1a1422")), 4),
    # the Ice Cave and the Inner Sanctum
    "Ice Slide": (p_ice(c("#1c3c5c"), c("#48789c"), c("#c4e8fc")), 8), "Snow": (p_speckle(c("#64748e"), c("#46546e"), c("#8c9cb4"), .2, "snow"), 6), "Snow White": (p_speckle(c("#6a7a96"), c("#4a5a74"), c("#92a2bc"), .2, "snow"), 6),
}
for _k, _p in DRAKES.items():
    FLOORS["LOD %s Tile" % _k] = (p_scales(*_p), 4)
    FLOORS["Dragon Tile " + _k.replace("Black", "Purple")] = (p_scales(*_p), 4)
for _k, _s in (("B", "d"), ("BL", "dl"), ("BR", "dr"), ("L", "l"), ("R", "r"), ("U", "u"), ("UL", "ul"), ("UR", "ur")):
    FLOORS["LH Main Tile " + _k] = (p_marble(WHITESTONE, VEIN, GILT, _s), 4)
for _k in ("Pure Evil", "LH Void Pure Evil Deep", "LH Void Pure Evil Depths", "LH Void Landmark E", "LH Void Landmark N", "LH Void Landmark S", "LH Void Landmark Stop", "LH Void Landmark W"):
    FLOORS[_k] = (p_deep(c("#0c0420"), c("#4c1c9c"), c("#ff6cc0")), 3)
for _k, _c, _d, _g in (("Blue", "#1c3474", "#0c163c", "#6ca4fc"), ("Green", "#1a4c2c", "#0a2414", "#6ce48c"), ("Purple", "#4a1c70", "#1e0a34", "#cc84fc"), ("Red", "#6c1c2c", "#300a14", "#fc7c8c"), ("White", "#50546c", "#24283a", "#ecf0ff")):
    FLOORS[_k + " Alpha Square"] = (p_grid(c(_c), mix(c(_g), c(_c), .45), c(_g)), 4)
for _k in range(1, 10):
    FLOORS["shtrs broken stair %d" % _k] = (p_stair(_k), 1)

# a ground's other pictures: its Edge, Corner, InnerCorner and Top
EDGES = {
    "Gothic Rug": {"Edge": _rug_manor[1], "InnerCorner": _rug_manor[2], "Corner": _rug_manor[3]}, "Ghostship Rug": {"Edge": _rug_ship[1], "InnerCorner": _rug_ship[2], "Corner": _rug_ship[3]},
    "LH Cult Top Tile H": {"Top": p_strip(c("#5c0c1a"), c("#a87828"), True)}, "LH Cult Top Tile V": {"Top": p_strip(c("#5c0c1a"), c("#a87828"), False)},
}
for _k, _r in (("Gothic Big Tile", NIGHT[2]), ("Gothic Floor Slabs", NIGHT[2]), ("Gothic Floor Slabs 2", NIGHT[2]), ("Gothic Floor Slabs 3", NIGHT[2]), ("SpiderDirt", SOIL[2]), ("Spider Dirt Hole", SOIL[0]),
               ("GhostGround Dark", SHIP[0]), ("GhostGround Mid", SHIP[2]), ("OceanFloor", c("#4c7494"))):
    EDGES[_k] = {"Edge": drop_edge(_r), "Corner": drop_edge(_r, "corner"), "InnerCorner": drop_edge(_r, "inner")}

GLYPHS = (("..####..", ".#kk##.#", "########", ".#....#.", "..#..##."), (".##.", "#..#", "#..#", ".##.", "####", ".##.", ".##.", ".##."), ("...##...", "..#++#..", ".#.##.#.", "..####..", ".#.##.#.", "..#..#.."),
          ("..##....", ".#k##...", "..####..", "...#####", "...####.", "...#..#."), ("#..##..#", ".######.", "##+##+##", ".######.", "#..##..#"), ("#......#", ".######.", ".#+##+#.", ".######.", "..####..", "...##..."), None, None, None, None)
SERPENTS = ((".####...", "#k#..#..", "###...#.", "..###.#.", "....##..", "..##....", ".#..####"), ("..####..", ".#+##+#.", ".######.", "..#..#..", "..k..k.."), ("#.#.#.#.", ".#.#.#.#", "#.#.#.#.", ".#.#.#.#"))
_stone_sand, _stone_jade, _stone_crypt = c("#8c7040"), c("#4a6c58"), c("#5a626e")
_ship, _night, _ward = c("#345654"), c("#403c58"), c("#585a6a")
_door = c("#5c3a26")
_face = {"p": c("#d8bca0"), "d": c("#241c2c"), "r": c("#a02438"), "e": c("#ff5050"), "w": c("#e8e4d8")}
_land = {"m": c("#d8d8b0"), "h": c("#2c3c34"), "t": c("#141c20"), "w": c("#54648c"), "r": c("#7c2838")}
_map = {"l": c("#6c5434"), "x": c("#c02c24"), "s": c("#5c7c84")}
PARCH = c("#c4a878")

WALLS = {
    "Tomb Wall": (flat_top(made(_stone_sand, c("#a08450"), "brick", None, None, carved(c("#3c2c14"), *GLYPHS)), c("#7c6438"), c("#40301a")), 10, 1),
    "Brown Wall": (made(_stone_jade, c("#38584a"), "brick", "moss", c("#4c7c2c")), 3, 1), "Brown Wall Drawing": (made(_stone_jade, c("#38584a"), "brick", None, None, carved(c("#1c3024"), *SERPENTS)), 3, 1), "Brown Wall Holes": (made(_stone_jade, c("#38584a"), "brick", None, None, holes), 4, 1),
    "Brown Wall Candles Light": (made(_stone_jade, c("#38584a"), "brick", None, None, candles()), 1, 3), "Destructible Brown Wall": (made(_stone_jade, c("#38584a"), "brick", None, None, broken), 1, 1),
    "Grey Wall": (made(_stone_crypt, c("#444c58"), "brick", "moss", c("#3c6450")), 3, 1), "Grey Wall Candle": (made(_stone_crypt, c("#444c58"), "brick", None, None, candles(GLIMMER)), 1, 3), "Grey Wall Crack": (made(_stone_crypt, c("#444c58"), "brick", None, None, broken), 5, 1),
    "Red Wall": (made(c("#5c3430"), c("#3c2020"), "rock", "seams", c("#e8541c")), 3, 1), "Red Torch Wall": (made(c("#5c3430"), c("#3c2020"), "rock", None, None, torch()), 1, 3),
    "LH Cult Wall": (made(c("#40323c"), c("#2a1e28"), "brick", "band", c("#a01c2c")), 2, 1), "LH Main Wall": (made(c("#8c8c9c"), c("#74747f"), "brick", "band", GILT), 2, 1),
    "Ocean Wall": (made(c("#3c4c70"), c("#2c3a5c"), "rock", None, None, coral([c("#e0685c"), c("#c884d8")])), 3, 1), "Ocean Wall2": (made(c("#3c4c70"), c("#2c3a5c"), "rock", "moss", c("#2c7c6c")), 3, 1), "Cave Wall": (made(c("#5c5044"), c("#463c34"), "rock", "moss", c("#4c6450")), 1, 1),
    "Ice Destructible Wall": (made(c("#5c90b8"), c("#84b4d4"), "rock", "ice", c("#ecf8ff")), 1, 1),
    "Wooden Wall": (made(c("#6c4a30"), c("#543a26"), "planks"), 3, 1), "Wooden Wall Torch Tutorial": (made(c("#6c4a30"), c("#543a26"), "planks", None, None, torch()), 1, 3),
    "shtrs Shattered Walls": (made(_ward, c("#444656"), "brick", "moss", c("#3c6c44"), broken), 4, 1), "shtrs Dirt Wall Destructible": (made(c("#54402e"), c("#402f22"), "rock", None, None, broken), 1, 1),
    "GhostShip Wall": (made(_ship, c("#28403f"), "planks"), 3, 1), "GhostShip Panel": (made(_ship, c("#28403f"), "planks", None, None, carved(c("#122424"), ("########", "#......#", "#......#", "#......#", "#......#", "########"))), 1, 1), "GhostShip Window": (made(_ship, c("#28403f"), "planks", None, None, window(c("#8c7438"), c("#1c6c74"))), 1, 1),
    "GhostShip Brig": (made(_ship, c("#28403f"), "planks", None, None, bars(c("#7c8c94"))), 2, 1), "GhostShip Column": (made(_ship, c("#28403f"), "planks", None, None, pillar(c("#5c8480"), c("#8c7438"))), 1, 1),
    "GhostShip Map 1": (made(_ship, c("#28403f"), "planks", None, None, picture(c("#5c4a30"), PARCH, [("..ll.sss", ".llll..s", ".lll.l..", "..l.lll.", "s...xll.", "ss...l..")], _map)), 1, 1), "GhostShip Map 2": (made(_ship, c("#28403f"), "planks", None, None, picture(c("#5c4a30"), PARCH, [("s...ll..", "ss.llll.", ".x..ll.s", "..l...ss", ".lll...s", "..ll.l..")], _map)), 1, 1),
    "GhostShip Bookshelf Lf": (made(_ship, c("#28403f"), "planks", None, None, shelf((c("#1a2c2c"), c("#3c5c58")), WAX)), 1, 1), "GhostShip Bookshelf Rt": (made(_ship, c("#28403f"), "planks", None, None, shelf((c("#1a2c2c"), c("#3c5c58")), WAX[::-1])), 1, 1),
    "Gothic Bricks": (made(_night, c("#2e2a42"), "brick"), 3, 1), "Gothic Arch": (made(_night, c("#2e2a42"), "brick", None, None, arch(c("#5c5680"))), 2, 1), "Gothic Pillar": (made(_night, c("#2e2a42"), "brick", None, None, pillar(c("#6c668c"), c("#8c7038"))), 2, 1),
    "Gothic Window 1": (made(_night, c("#2e2a42"), "brick", None, None, window(c("#6c668c"), c("#14183c"), c("#f0ecd0"), c("#a8b4fc"))), 1, 2), "Gothic Bookshelf": (made(_night, c("#2e2a42"), "brick", None, None, shelf((c("#38222a"), c("#6c4434")), WAX)), 3, 1),
    "Gothic Portrait": (made(_night, c("#2e2a42"), "brick", None, None, picture(c("#a07830"), c("#3c1c28"), [("..dddd..", ".dppppd.", ".dedpep.", "..pppp..", ".rrwwrr.", "drrwwrrd", "dddwwddd"), ("..wwww..", ".wppppw.", ".wepped.", "..pppp..", "..drrd..", ".ddrrdd.", "dddrrddd")], _face)), 2, 1),
    "Gothic Landscape Lf": (made(_night, c("#2e2a42"), "brick", None, None, picture(c("#a07830"), c("#28304c"), [(".........mm", ".........mm", "...t.......", "..tt.....hh", ".tttt..hhhh", "tttttthhhhh", "ttttttthhhh", "ttttttttttt")], _land, half="l")), 1, 1),
    "Gothic Landscape Rt": (made(_night, c("#2e2a42"), "brick", None, None, picture(c("#a07830"), c("#28304c"), [("...........", "......t....", ".....ttt...", "hh...trt...", "hhhh.ttt.t.", "hhhhhtrttt.", "hhhhhttttt.", "ttttttttttt")], _land, half="r")), 1, 1),
    "Dragon Wall Gold": (scaled(c("#8c6420"), c("#3c2808"), c("#d8a83c"), c("#f0d078")), 3, 1), "LOD White Wall": (scaled(c("#8c8474"), c("#443e34"), c("#d0c8b4"), GILT), 3, 1),
}
for _k, _p in DRAKES.items():
    _b, _d, _l = (mix(_p[0], _p[2], .35), _p[1], mix(_p[2], WHITE, .1))
    WALLS["LOD %s Wall" % _k] = (scaled(_b, _d, _l, GILT), 3, 1)
    WALLS["Dragon Wall " + _k.replace("Black", "Purple")] = (scaled(_b, _d, _l, GILT), 3, 1)
for _k in ("", " 2", " 3", " 4", " 5"):
    WALLS["shtrs Wooden Gate" + _k] = (made(_door, c("#442a1c"), "planks", None, None, carved(c("#1a1010"), (".####.", "#+..##", "#....#", ".#..#.", "..##.."))), 1, 1)
