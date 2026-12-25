"""What hangs on the Elder dungeons' walls, stands before them or is cut in them (walls.py), and the edges of
their floors (tools/elder/tiles.py): the brink over nothing, a rug's border, the Forgotten King's steps."""
import math

from realm2.drawn.floors import BLACK, N, WHITE, Tile, blotch, h, mix, spots


def c(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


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


# ------------------------------------------------------------------------------------------------
# floors' edges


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


WAX = [c("#8c2834"), c("#305c80"), c("#44784c"), c("#9c7830"), c("#684488")]
PARCH = c("#ccb080")
GLYPHS = (("..####..", ".#kk##.#", "########", ".#....#.", "..#..##."), (".##.", "#..#", "#..#", ".##.", "####", ".##.", ".##.", ".##."), ("...##...", "..#++#..", ".#.##.#.", "..####..", ".#.##.#.", "..#..#.."),
          ("..##....", ".#k##...", "..####..", "...#####", "...####.", "...#..#."), ("#..##..#", ".######.", "##+##+##", ".######.", "#..##..#"), ("#......#", ".######.", ".#+##+#.", ".######.", "..####..", "...##..."), None, None, None, None)
SERPENTS = ((".####...", "#k#..#..", "###...#.", "..###.#.", "....##..", "..##....", ".#..####"), ("..####..", ".#+##+#.", ".######.", "..#..#..", "..k..k.."), ("#.#.#.#.", ".#.#.#.#", "#.#.#.#.", ".#.#.#.#"))
_face = {"p": c("#d8bca0"), "d": c("#241c2c"), "r": c("#a02438"), "e": c("#ff5050"), "w": c("#e8e4d8")}
_land = {"m": c("#d8d8b0"), "h": c("#2c3c34"), "t": c("#141c20"), "w": c("#54648c"), "r": c("#7c2838")}
_map = {"l": c("#6c5434"), "x": c("#c02c24"), "s": c("#5c7c84")}
MAPS = [picture(c("#6c5834"), PARCH, [rows], _map) for rows in (("..ll.sss", ".llll..s", ".lll.l..", "..l.lll.", "s...xll.", "ss...l.."), ("s...ll..", "ss.llll.", ".x..ll.s", "..l...ss", ".lll...s", "..ll.l.."))]
_faces = [("..dddd..", ".dppppd.", ".dedpep.", "..pppp..", ".rrwwrr.", "drrwwrrd", "dddwwddd"), ("..wwww..", ".wppppw.", ".wepped.", "..pppp..", "..drrd..", ".ddrrdd.", "dddrrddd")]
_shut = [[row.replace("e", "d") for row in q] for q in _faces]


def PORTRAITS(s, seed, f):
    """The family: their eyes shut when they think nobody looks."""
    picture(c("#b8883a"), c("#401c2a"), _shut if f == 3 else _faces, _face)(s, seed, f)


LANDSCAPE = (picture(c("#b8883a"), c("#28305a"), [(".........mm", ".........mm", "...t.......", "..tt.....hh", ".tttt..hhhh", "tttttthhhhh", "ttttttthhhh", "ttttttttttt")], _land, half="l"),
             picture(c("#b8883a"), c("#28305a"), [("...........", "......t....", ".....ttt...", "hh...trt...", "hhhh.ttt.t.", "hhhhhtrttt.", "hhhhhttttt.", "ttttttttttt")], _land, half="r"))
