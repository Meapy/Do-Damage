"""How the Realm Pass's skins from Emberwake on move (emberwake.py, starfall.py; drawn by
tools/draw_pass_skins.py): the First White Star's way (tools/draw_white_star_skin.py).

A figure is drawn once for each way it faces, standing, without its weapon or its cloth. Every
other frame is posed from that drawing, cut into parts (head, trunk, arms, and the legs or the
hem), over a piece of cloth drawn for the pose, so it looks the same in all of them: the arms
swing against the legs, the body sinks and rises, the cloth hangs, swings back and streams. It
winds up and strikes in a way of its own, two frames wide whichever way it faces: each weapon here
is one skin's, with its blow (`wind` and `blow`), so no two skins fight alike.

The parts' places, the same in every drawing:
- rows 0 to 6 the head, rows 7 to 12 the trunk (its belt on row 12), 13 to 15 the legs or the hem;
- facing down or up the trunk is columns 4 to 11, an arm on each side of it, rows 7 to 10;
- the weapon stands down the frame's edge: column 13 facing right, 14 down, 0 and 1 from behind.
"""
import math

from PIL import Image

CELL = 16
HEAD = (0, 0, 16, 7)
ARM_L, ARM_R = (0, 7, 4, 12), (12, 7, 16, 12)
TRUNK_R = (3, 7, 13, 13)


# --- cloth --------------------------------------------------------------------------------------
# Its light placed by hand: p to s from lit to deep fold, Y G O B the trim the same way; a skin's
# `cloth` gives each letter its colour, and may add letters of its own.

# a heavy cape, its hem in scallops
SOLID = {
    "hang": (0, 7, ["....pq", "...ppqr", "...pqrs", "..ppqrs", "..pqqrs", ".ppqrrs", ".pqqrss", ".YGGOOB"]),
    "swing": (0, 7, ["....pq", "...ppqr", "..ppqrs", "..pqqrs", ".ppqrrs", ".pqqrs", "ppqrrs", "YGGOB"]),
    "stream": (0, 7, ["....pqr", "..pppqrs", ".ppqqqrs", "ppqqrrss", "pqqrrss", "YGqrrs", "..YGOB"]),
    "front": (0, 10, ["..pr........qs..", "..pr........qs..", ".pqr........qrs.", ".pqs........qrs.", ".YGO........GOB."]),
    "back": (2, 8, [".pppqqqqqrr.", ".pqrppqrqrs.", ".pqrppqrqrs.", "ppqrppqrqqrs", "pqqspqqrsqrs", "pqqOpqqsOqrO",
                    "YGGOYGGOrGOB"]),
}
# burnt to rags, the rags' ends alight
RAGGED = {
    "hang": (0, 7, ["....pq", "...ppqr", "...pqrs", "..ppqrs", "..pqqrs", ".ppqGrs", ".pOqrOs", ".Y.G.B"]),
    "swing": (0, 7, ["....pq", "...ppqr", "..ppqrs", "..pqqrs", ".ppqrrs", ".pqGrs", "pOqrOs", "Y.G.B"]),
    "stream": (0, 7, ["....pqr", "..pppqrs", ".ppqqqrs", "ppqqrrss", "pGqrOss", "Y.qGrs", "..Y.OB"]),
    "front": (0, 10, ["..pr........qs..", "..pr........qs..", ".pqr........qrs.", ".pGs........qOs.", ".Y.O........G.B."]),
    "back": (2, 8, [".pppqqqqqrr.", ".pqrppqrqrs.", ".pqrppqrqrs.", "ppqrppqrqqrs", "pqqspqqrsqrs", "pqGspqOsqGrs",
                    "YG.OY.G.rO.B"]),
}
# the night, a few stars (x) in it, its hem even
STARRY = {
    "hang": (0, 7, ["....pq", "...ppqr", "...xqrs", "..ppqrs", "..pqqxs", ".ppqrrs", ".xqqrss", ".YGGOOB"]),
    "swing": (0, 7, ["....pq", "...ppqr", "..pxqrs", "..pqqrs", ".ppqrxs", ".xqqrs", "ppqrrs", "YGGOB"]),
    "stream": (0, 7, ["....pqr", "..ppxqrs", ".ppqqqrs", "pxqqrrxs", "pqqrrss", "YGxrrs", "..YGOB"]),
    "front": (0, 10, ["..pr........qs..", "..px........qs..", ".pqr........xrs.", ".xqs........qrs.", ".YGO........GOB."]),
    "back": (2, 8, [".pppqqqqqrr.", ".pqrpxqrqrs.", ".xqrppqrqxs.", "ppqrppqrqqrs", "pqqspxqrsqrs", "pxqrpqqsrqxs",
                    "YGGGGGGOOOOB"]),
}


class Frame:
    def __init__(self, skin, wide=False):
        self.skin = skin
        self.img = Image.new("RGBA", (CELL * (2 if wide else 1), CELL), (0, 0, 0, 0))

    def dot(self, x, y, rgb):
        if 0 <= x < self.img.width and 0 <= y < CELL:
            self.img.putpixel((x, y), tuple(rgb[:3]) + (255,))

    def lay(self, img, dx=0, dy=0, box=None):
        """`img`, or its part in `box` (left, top, right, bottom), moved by (dx, dy)."""
        x0, y0, x1, y1 = box or (0, 0) + img.size
        for y in range(y0, y1):
            for x in range(x0, x1):
                c = img.getpixel((x, y))
                if c[3]:
                    self.dot(x + dx, y + dy, c)
        return self

    def draw(self, parts):
        """Pieces as text, (x, y, text), shaded as the rest of the figure."""
        g = [["."] * self.img.width for _ in range(CELL)]
        for x, y, text in parts:
            for i, ch in enumerate(text):
                if ch != "." and 0 <= y < CELL and 0 <= x + i < self.img.width:
                    g[y][x + i] = ch
        return self.lay(self.skin.shade(g))

    def cloth(self, name, dx=0, dy=0, lean=0):
        """A piece of the skin's cloth by name, its lower half leaning `lean` across."""
        if name not in self.skin.cloths:
            return self
        x, y, rows = self.skin.cloths[name]
        half = len(rows) // 2
        for j, row in enumerate(rows):
            swing = round(lean * max(0, j - half + 1) / (len(rows) - half))
            for i, ch in enumerate(row):
                if ch != ".":
                    self.dot(x + dx + i + swing, y + dy + j, self.skin.colors[ch])
        return self

    def cut(self, cx, cy, rx, ry, start, end=0, thick=0.36):
        """The crescent of light round (cx, cy), its outer edge `rx` by `ry`, from angle `start`
        (degrees, 0 right, 90 down), where it's thinnest, to the blade at `end`."""
        light = self.skin.light
        for y in range(CELL):
            for x in range(self.img.width):
                dx, dy = (x - cx) / rx, (y - cy) / ry
                k = (math.degrees(math.atan2(dy, dx)) - start) / (end - start)
                d = 1 - math.hypot(dx, dy)
                if 0 <= k <= 1:
                    t = thick * k ** 0.8
                    if 0 <= d < t:
                        self.dot(x, y, light[0 if d < t * 0.45 else 1 if d < t * 0.78 else 2])
        return self


def moved(parts, dx, dy):
    return [(x + dx, y + dy, t) for x, y, t in parts]


# --- weapons and their blows ----------------------------------------------------------------------
# `hold(way)`: the weapon's pieces as the figure stands; `wind(skin, way)` and `blow(skin, way)`: the
# two frames of an attack. `skin.braced` poses the body for them.

def noise(x, y):
    """0 to 1, the same each time for a place."""
    n = (x * 374761393 + y * 668265263) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535


def mirrored(parts, axis):
    """Pieces turned left to right about a column (text kept as it reads, so its light stays)."""
    return [(2 * axis - x - len(t) + 1, y, t[::-1]) for x, y, t in parts]


class Katana:
    """The Ronin's: worn long and thin; drawn from the hip and through in one flat cut."""

    def hold(self, way):
        x = {"right": 13, "down": 14, "up": 1}[way]
        blade = [(x, 0, "x")] + [(x, y, "h") for y in range(1, 9)]
        return blade + [(x - 1, 9, "ggg"), (x, 10, "r"), (x, 11, "r"), (x, 12, "g"), (x - (-1 if way == "up" else 1), 10, "s")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        # crouched, the blade back along the hip, only its first inch out and shining
        f.draw([(0, 12, "kkkkkkkk"), (0, 13, "g"), (8, 11, "g"), (8, 12, "x"), (8, 13, "g"), (9, 12, "ggrr")])
        return f.draw([(9, 11, "rrR"), (11, 12, "ss"), (9, 10, "x"), (7, 10, "x"), (8, 9, "x"), (8, 10, "x")])

    def blow(self, skin, way):
        f = Frame(skin, wide=True).cut(7, 9, 24.5, 6.5, -178, 4, thick=0.5)
        skin.braced(f, way, "cut", 2, dx=1, dy=1)
        f.draw([(11, 8, "gG"), (11, 9, "rrR"), (14, 9, "ss"), (16, 9, "r"), (17, 8, "g"), (17, 9, "g"), (17, 10, "g")])
        f.draw([(18, 9, "h" * 12), (30, 9, "x")])
        # sparks off its edge
        return f.draw([(x, y, "o") for x, y in ((14, 2), (19, 12), (23, 13), (27, 12), (30, 5))])


class Maul:
    """The Slagborn Knight's: a block of slag on a pole, molten within. It comes down, and the
    ground ahead splits open."""
    head = ["ippI", "pqqP", "pqqP", "IPPI"]

    def hold(self, way):
        x = 0 if way == "up" else 12
        pole = 1 if way == "up" else 14 if way == "down" else 13
        return [(pole, y, "i") for y in range(4, 15)] + [(x, i, row) for i, row in enumerate(self.head)] + \
            [(pole - (0 if way == "up" else 1), 10, "ii")]

    def big(self, x, y):
        rows = ["iipppI", "ipqqpP", "pqyqqP", "pqqqqP", "IpqqPI", ".IPPI."]
        return [(x, y + i, row) for i, row in enumerate(rows)]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        if way == "up":
            return f.draw(skin.raised(1, -1)).draw([(2, 2, "iiiiiiii"), (3, 3, "ii")] + self.big(10, 0))
        return f.draw(skin.raised(13, 1)).draw([(6, 2, "iiiiiiii"), (12, 3, "ii")] + self.big(0, 0))

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        # what bursts out of the ground: tongues of lava, highest past the hammer, and thrown slag
        for cx, high, half in ((20, 8, 2), (24, 12, 2.4), (28, 8, 1.8), (31, 5, 1.2)):
            for y in range(high):
                wide = half * (1 - y / high) ** 0.7
                for x in range(int(cx - 3), int(cx + 4)):
                    d = abs(x - cx + 0.6 * math.sin(y * 0.9 + cx))
                    if d <= wide:
                        k = d / max(0.6, wide) * 0.6 + y / high * 0.6
                        f.dot(x, 15 - y, skin.light[0 if k < 0.3 else 1 if k < 0.68 else 2])
        f.draw([(17, 4, "P"), (21, 2, "p"), (27, 1, "P"), (30, 5, "p"), (19, 6, "q")])
        skin.braced(f, way, "cut", 2, dx=1, dy=2)
        f.draw([(16, 15, "PPpPPPpPPPpPPPpP"), (9, 10, "iI"), (10, 11, "pppP"), (14, 11, "ii"), (12, 12, "ii")])
        return f.draw([(14, 12, "i"), (15, 12, "ii"), (16, 13, "ii")]).draw(self.big(17, 9))


class Flame:
    """Pyreheart's: a wand with a lick of fire at its end; he gathers it over his head and throws
    a jet of it."""

    def hold(self, way):
        x = {"right": 13, "down": 14, "up": 1}[way]
        return [(x, 3, "f"), (x - 1, 4, "ff"), (x - 1, 5, "fxf"), (x - 1, 6, "fFf"), (x, 7, "g"), (x, 8, "e"), (x, 9, "e"),
                (x, 10, "e"), (x, 11, "g"), (x - (-1 if way == "up" else 1), 10, "k")]

    def ball(self, f, cx, cy, rad):
        for y in range(CELL):
            for x in range(f.img.width):
                d = math.hypot(x - cx, y - cy) + 1.1 * noise(x, y) - 0.4
                if d <= rad:
                    f.dot(x, y, f.skin.light[0 if d < rad * 0.45 else 1 if d < rad * 0.75 else 2])
        return f

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        x = 2 if way == "up" else 13
        f.draw([(x - 1, 8, "ccC"), (x - 1, 7, "cC"), (x, 6, "kk")])
        self.ball(f, x, 3, 3.3)
        return f.draw([(x + dx, y, "f") for dx, y in ((-4 if x > 8 else 4, 1), (-3 if x > 8 else 3, 6), (2 if x < 14 else 0, 0))])

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        skin.braced(f, way, "cut", 2, dy=1)
        f.draw([(10, 8, "cC"), (10, 9, "cccC"), (14, 9, "kk")])
        # the jet: a root of white, widening into tongues
        for x in range(16, 32):
            k = (x - 16) / 15
            half = 0.8 + 6.2 * k ** 0.8
            for y in range(CELL):
                d = abs(y - 9 - 0.8 * math.sin(x * 0.8)) / half
                ragged = 1 - 0.75 * k * noise(x // 2, y)
                if d <= ragged:
                    hot = d + 0.75 * k
                    f.dot(x, y, skin.light[0 if hot < 0.42 else 1 if hot < 0.95 else 2])
        return f


class Sunbird:
    """The Phoenix's: a sceptre with a sun on it; the wings go up, and a bird of fire flies out."""
    bird = ["....OG..........", "....GsG.........", ".....rss........", ".....qrrs.......", "O....pqqr.......",
            ".OG..wpqqrr.ff..", "..GsrqwwpqqpwxgG", ".OGsrqqwwppppf..", "O...Gs.wpqqr....", ".....pqqr.......",
            "....qrrs........", "...rsG..........", "...GO..........."]

    def hold(self, way):
        x = {"right": 13, "down": 14, "up": 1}[way]
        return [(x, 0, "g"), (x - 1, 1, "gxg"), (x, 2, "g")] + [(x, y, "G") for y in range(3, 15)] + \
            [(x - (-1 if way == "up" else 1), 10, "k")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=1)
        x = 2 if way == "up" else 13
        # the sceptre lifted, its sun burning larger
        f.draw([(x, 0, "g"), (x - 1, 1, "gxg"), (x - 2, 2, "gxxxg"), (x - 1, 3, "gxg"), (x, 4, "g")])
        return f.draw([(x, y, "g") for y in range(5, 12)] + [(x - 1, 7, "kk"), (x - 1, 8, "wW"), (x - 1, 9, "wW")])

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        for j, row in enumerate(self.bird):
            for i, ch in enumerate(row):
                if ch != ".":
                    f.dot(16 + i, 2 + j, skin.glows.get(ch) or skin.colors[ch])
        skin.braced(f, way, "cut", 2, dy=1)
        return f.draw([(10, 8, "gG"), (10, 9, "wwwW"), (14, 9, "kk")])


class Comet:
    """The Stargazer's: a staff with the heavens turning in a ring of gold; the stars answer it,
    and one falls."""
    ring = ["ggg", "gog", "GgG"]

    def hold(self, way):
        x = {"right": 13, "down": 14, "up": 1}[way]
        return [(x - 1, i, row) for i, row in enumerate(self.ring)] + [(x, y, "l") for y in range(3, 15)] + \
            [(x - (-1 if way == "up" else 1), 10, "k")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        x = 2 if way == "up" else 13
        f.draw([(x, y, "l") for y in range(5, 13)] + [(x - 1, 8, "kk"), (x - 1, 9, "nN"), (x - 1, 10, "nN")])
        # the ring opened wide, worlds in it
        f.draw([(x - 1, 0, "ggg"), (x - 2, 1, "g.o.g"), (x - 2, 2, "gozog"), (x - 2, 3, "g.o.G"), (x - 1, 4, "gGG")])
        side = 1 if way == "up" else -1
        return f.draw([(x + side * 4, 1, "x"), (x + side * 6, 0, "z"), (x + side * 8, 2, "x"), (x + side * 10, 1, "z")])

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        # down out of the sky: a tail widening behind a star
        for x in range(12, 28):
            for y in range(CELL):
                # along the fall (0 high up, 1 at the star) and off it
                ax, ay, bx, by = 13.0, -1.0, 26.0, 11.0
                k = ((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2)
                off = abs((x - ax) * (by - ay) - (y - ay) * (bx - ax)) / math.hypot(bx - ax, by - ay)
                if 0 <= k <= 1.02 and off <= 0.4 + 2.6 * k:
                    hot = off / (0.4 + 2.6 * k) * 0.6 + (1 - k) * 0.7
                    f.dot(x, y, skin.light[0 if hot < 0.34 else 1 if hot < 0.72 else 2])
        f.draw([(26, 8, "x"), (26, 9, "x"), (24, 10, "xxxxx"), (23, 11, "xxxxxxx"), (25, 12, "xxx"), (24, 13, "xx.xx"),
                (24, 14, "x...x")])
        f.draw([(29, 4, "o"), (30, 6, "z"), (20, 12, "z"), (22, 14, "x"), (29, 14, "x"), (18, 9, "o"), (28, 1, "x")])
        skin.braced(f, way, "cut", 2, dy=1)
        return f.draw([(10, 9, "nnnN"), (13, 9, "kk")] + moved(self.hold("down"), 0, 0))


class Daggers:
    """Voidstep's: one in each hand. They come apart into dust, and are through you in a crossed cut."""

    def hold(self, way):
        if way == "right":
            return [(13, 4, "z"), (13, 5, "qQ"), (13, 6, "qQ"), (13, 7, "qQ"), (13, 8, "qQ"), (12, 9, "lll"), (13, 10, "v"),
                    (12, 10, "v")]
        near = [(14, 4, "z"), (14, 5, "qQ"), (14, 6, "qQ"), (14, 7, "qQ"), (14, 8, "qQ"), (13, 9, "lll"), (14, 10, "v")]
        # the other turned down along the arm
        far = [(1, 10, "v"), (0, 11, "lll"), (0, 12, "qQ"), (0, 13, "qQ"), (0, 14, "qQ"), (1, 15, "z")]
        return near + far

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=1)
        # half gone already, from behind forward
        ghost = [skin.colors[c] for c in "pqa"]
        for y in range(CELL):
            for x in range(CELL):
                gone = noise(x, y) > (x + 3) / 13
                if gone and f.img.getpixel((x, y))[3]:
                    f.img.putpixel((x, y), (0, 0, 0, 0))
                    if noise(y, x) > 0.45 and x > 0:
                        f.dot(x - 1 - int(2 * noise(x + 9, y)), y, ghost[int(noise(x, y + 5) * 2.99)])
        return f.draw([(9, 9, "q"), (10, 8, "q"), (11, 7, "q"), (12, 6, "q"), (13, 5, "z"), (13, 10, "Q"), (12, 9, "Q"), (11, 8, "Q"),
                       (10, 10, "vv"), (14, 11, "z")])

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        # where they were: a shade of themself
        was = Frame(skin)
        skin.braced(was, way, "up", 0)
        for y in range(CELL):
            for x in range(CELL):
                if was.img.getpixel((x, y))[3] and noise(x, y) > 0.58 + 0.02 * x:
                    f.dot(x, y, skin.colors["abpq"[int(noise(y, x) * 3.99)]])
        # the two cuts, crossing
        for x in range(17, 32):
            k = (x - 17) / 14
            for flip in (1, -1):
                mid = 7.5 + flip * (k - 0.45) * 13
                half = 1.5 * math.sin(math.pi * min(1, k * 0.9 + 0.1)) + 0.25
                for y in range(CELL):
                    d = abs(y - mid)
                    if d <= half:
                        f.dot(x, y, skin.light[0 if d < half * 0.5 else 1 if flip > 0 else 2])
        skin.braced(f, way, "cut", 2, dx=6, dy=1)
        return f.draw([(16, 7, "nnN"), (19, 6, "v"), (20, 5, "q"), (21, 4, "q"), (22, 3, "z"), (16, 10, "nnN"), (19, 11, "v"), (20, 12, "q"),
                       (21, 13, "q"), (22, 14, "z")])


class Moonbow:
    """The Huntress's: the moon's own crescent, strung with light; it looses another."""
    limb = ["l...", ".ll.", "..ll", "..lm", "..lm", "..lm", "..ll", ".ll.", "l..."]

    def stave(self, x, y, front=1, pull=0):
        parts = [(x, y + i, row) for i, row in enumerate(self.limb)]
        if pull:
            parts += [(x - round(pull * (1 - abs(i - 4) / 4)), y + i, "z") for i in range(1, 8)]
        else:
            parts += [(x, y + i, "z") for i in range(1, 8)]
        return parts if front > 0 else [(x + 3 - (px - x) - len(t) + 1, py, t[::-1]) for px, py, t in parts]

    def hold(self, way):
        if way == "up":
            return self.stave(0, 5, -1) + [(1, 9, "k")]
        return self.stave(12, 5) + [(13, 9, "k")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=1)
        return f.draw(self.stave(12, 4, pull=4)).draw([(8, 9, "nnN"), (9, 8, "cccccx"), (8, 8, "k"), (13, 8, "k"), (14, 8, "xx"),
                                                       (15, 7, "x"), (15, 9, "x")])

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        f.cut(13, 8, 15.5, 7.6, -66, thick=0.34).cut(13, 8, 15.5, 7.6, 66, thick=0.34)
        f.draw([(19, 8, "c" * 11), (30, 8, "x"), (28, 7, "x"), (28, 9, "x"), (18, 3, "x"), (18, 13, "x"), (21, 5, "z"), (21, 11, "z")])
        skin.braced(f, way, "cut", 2, dy=1)
        return f.draw(self.stave(14, 4)).draw([(10, 9, "l"), (10, 8, "nnnN"), (14, 8, "kk")])


class Scythe:
    """The Living Constellation's: stars strung into a reaper's blade; its sweep leaves a piece of
    the night sky hanging."""

    def hold(self, way):
        if way == "up":
            return [(2, y, "j") for y in range(1, 15)] + [(0, 0, "xzx"), (0, 1, "z"), (0, 2, "x"), (0, 3, "z"), (2, 6, "x"), (2, 10, "x")]
        x = 13 if way == "right" else 13
        return [(x, y, "j") for y in range(1, 15)] + [(x, 0, "xzx"), (15, 1, "z"), (15, 2, "x"), (15, 3, "z"), (x, 6, "x"), (x, 10, "x")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        rod = [(3, 2, "jjxjjjjxjj")]
        blade = [(0, 1, "xzz"), (0, 2, "xz"), (0, 3, "xzz"), (0, 4, "xz"), (1, 5, "xz"), (2, 6, "x")]
        if way == "up":
            return f.draw([(1, y, "j") for y in range(3, 9)] + rod + mirrored(blade, 7) + [(14, 1, "z"), (15, 3, "x")])
        return f.draw([(13, y, "j") for y in range(3, 9)] + rod + blade)

    def blow(self, skin, way):
        f = Frame(skin, wide=True).cut(9, 12, 20.5, 12.5, -112, 12, thick=0.46)
        skin.braced(f, way, "cut", 2, dx=1, dy=1)
        f.draw([(11, 10, "j"), (12, 11, "jj"), (14, 12, "jjxjjjxjjj"), (24, 11, "xzz"), (26, 12, "xzx"), (27, 13, "zx"), (27, 14, "z"), (26, 15, "x")])
        # a constellation in the light it leaves, joined
        stars = [(13, 1), (18, 3), (22, 2), (25, 6), (28, 8)]
        for (x0, y0), (x1, y1) in zip(stars, stars[1:]):
            n = max(abs(x1 - x0), abs(y1 - y0))
            f.draw([(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), "j") for i in range(1, n)])
        return f.draw([(x, y, "z") for x, y in stars] + [(21, 8, "x"), (18, 9, "j"), (30, 3, "x"), (16, 6, "x")])


# --- a skin -------------------------------------------------------------------------------------

class Skin:
    """`figures`: the standing drawing each way. `arm`: its sleeve, trim and hand letters.
    `legs`: (cloth, boot) letters for legs, or None for a hem that sways over feet of `boot`.
    `cloths` and `colors`: its cape's pieces and their colours. `light`: the crescent's three
    colours. `crowns`: for each way, what rows 0 on become in the two steps (flames licking, a hat
    nodding). `steps`: its own rows 13 to 15 for the two steps and the strike, where it has no legs at all."""

    def __init__(self, cls, figures, weapon, arm, materials, glows, light, legs=None, boot="b", cloths=None, colors=None,
                 crowns=None, steps=None):
        self.cls, self.figures, self.weapon, self.arm = cls, figures, weapon, arm
        self.materials, self.glows, self.light = materials, glows, light
        self.legs, self.boot, self.cloths, self.colors = legs, boot, cloths or {}, colors or {}
        self.crowns, self.steps = crowns or {}, steps

    def shade(self, g):
        # (here, not above: draw_pass_skins imports the skins)
        from draw_pass_skins import shade
        return shade(g, self.materials, self.glows)

    def body(self, way, step=0):
        """The standing figure, its crown as it is in a step (0 standing)."""
        rows = list(self.figures[way])
        assert len(rows) == CELL and all(len(r) == CELL for r in rows), (way, [(i, r) for i, r in enumerate(rows) if len(r) != CELL])
        if step and way in self.crowns:
            new = self.crowns[way][step - 1]
            assert all(len(r) == CELL for r in new), new
            rows[:len(new)] = new
        return self.shade([list(r) for r in rows])

    def feet(self, f, way, pose, body):
        """Rows 13 to 15 in a pose: "one" and "two" the steps, "wide" braced to strike."""
        if self.steps:
            rows = self.steps[way][("one", "two", "wide").index(pose)]
            return f.draw([(0, 13 + i, r) for i, r in enumerate(rows)])
        side = way == "right"
        if self.legs:
            a, b = self.legs
            foot = b * 2 + b.upper()
            near, far, mid = a * 2 + a.upper(), a + a.upper() * 2, a * 3 + a.upper()
            return f.draw({
                (True, "one"): [(4, 14, near), (2, 15, foot), (10, 14, far), (11, 15, foot)],
                (True, "two"): [(5, 14, a * 5 + a.upper() * 2), (6, 15, b * 4 + b.upper())],
                (True, "wide"): [(4, 14, near), (2, 15, foot), (10, 14, far), (11, 15, foot)],
                (False, "one"): [(3, 13, mid), (3, 14, foot), (9, 14, a * 2 + a.upper() * 2), (10, 15, foot)],
                (False, "two"): [(3, 14, mid), (3, 15, foot), (9, 13, a * 2 + a.upper() * 2), (10, 14, foot)],
                (False, "wide"): [(2, 14, mid), (1, 15, foot), (10, 14, a * 2 + a.upper() * 2), (11, 15, foot)],
            }[side, pose])
        # a hem: it sways, and a foot comes out from under it
        foot = self.boot * 2 + self.boot.upper()
        sway = {"one": -1, "two": 1, "wide": 0}[pose]
        if pose == "wide":
            f.draw([(2, 15, foot), (11, 15, foot)])
            f.lay(body, dx=-1, box=(0, 14, 16, 16)).lay(body, dx=1, box=(0, 14, 16, 16))
            return f.lay(body, box=(0, 13, 16, 15))
        f.draw([((11 if pose == "one" else 7) if side else (3 if pose == "one" else 10), 15, foot)])
        f.lay(body, box=(0, 13, 16, 14)).lay(body, dx=0 if side and pose == "two" else sway, box=(0, 14, 16, 15))
        hem = Frame(self).lay(body, box=(0, 15, 16, 16))
        f.lay(hem.img, dx=sway, box=(0, 15, 16, 16))
        toe = {("one", True): (10, 15), ("two", True): (7, 15), ("one", False): (4, 15), ("two", False): (9, 15)}[pose, side]
        return f.draw([(toe[0], toe[1], foot)])

    def pieces(self, way, name):
        """The cloth's piece for a pose: one drawn for that way and pose, else the usual one."""
        own = f"{way}-{name}"
        return own if own in self.cloths else {"right": {"stand": "hang", "one": "stream", "two": "swing", "up": "swing",
                                                         "cut": "stream"}[name], "down": "front", "up": "back"}[way]

    def raised(self, x, way):
        """The arm held straight up at columns x, x+1, its shoulder in towards the trunk."""
        s, g, h = self.arm
        up = [(x, 2, h * 2)] + [(x, y, s + s.upper()) for y in range(3, 7)]
        if way > 0:
            return up + [(x - 1, 7, s * 2 + s.upper()), (x - 1, 8, s * 2 + s.upper()), (x - 1, 9, g + g.upper())]
        return up + [(x, 7, s * 2 + s.upper()), (x, 8, s * 2 + s.upper()), (x + 1, 9, g * 2)]

    def back(self, f, name, img, sway=0, dx=0, dy=0):
        """From behind: the trunk, the cloth over it with its foot swung `sway` across, the head."""
        f.lay(img, dx=dx, dy=dy, box=(4, 7, 12, 13)).lay(img, dx=dx, dy=dy, box=(2, 7, 14, 8))
        return f.cloth(self.pieces("up", name), dx=dx, dy=dy, lean=sway).lay(img, dx=dx, dy=dy, box=HEAD)

    def braced(self, f, way, name, step, dx=0, dy=0):
        """Feet apart and sunk by `dy`, `dx` forward, without the arm that strikes: a blow's body.
        `name` picks the cloth ("up" winding up, "cut" striking), `step` the crown."""
        body, img = self.body(way), self.body(way, step)
        legs = Frame(self)
        self.feet(legs, way, "wide", body)
        if way == "up":
            f.lay(legs.img, dx=dx).lay(img, dx=dx, dy=dy, box=ARM_R if name == "up" else ARM_L)
            return self.back(f, name, img, sway=-2 if name == "cut" else 0, dx=dx, dy=dy)
        f.cloth(self.pieces(way, name), dx=dx if way == "down" else 0, dy=dy if name == "up" else 0)
        f.lay(legs.img, dx=dx)
        if way == "right":
            return f.lay(img, dx=dx, dy=dy, box=TRUNK_R).lay(img, dx=dx, dy=dy, box=HEAD)
        return f.lay(img, dx=dx, dy=dy, box=(4, 7, 12, 13)).lay(img, dx=dx, dy=dy, box=ARM_L).lay(img, dx=dx, dy=dy, box=HEAD)

    def walk(self, way):
        """Standing, and the two steps."""
        body, one_, two_ = (self.body(way, i) for i in range(3))
        hold = self.weapon.hold(way)
        if way == "right":
            stand = Frame(self).cloth(self.pieces(way, "stand")).lay(body).draw(hold)
            one = self.feet(Frame(self).cloth(self.pieces(way, "one")), way, "one", body)
            one.lay(one_, dy=1, box=TRUNK_R).lay(one_, dy=1, box=HEAD).draw(moved(hold, 0, 1))
            two = self.feet(Frame(self).cloth(self.pieces(way, "two")), way, "two", body)
            return [stand, one, two.lay(two_, box=TRUNK_R).lay(two_, box=HEAD).draw(moved(hold, 0, -1))]
        out = []
        for pose, img, left in (("stand", body, 0), ("one", one_, -1 if way == "down" else 1), ("two", two_, 1 if way == "down" else -1)):
            f = Frame(self)
            if way == "down":
                f.cloth(self.pieces(way, pose), lean=left)
            f = f.lay(body, box=(0, 13, 16, 16)) if pose == "stand" else self.feet(f, way, pose, body)
            f.lay(img, dy=left, box=ARM_L).lay(img, dy=-left, box=ARM_R)
            if way == "down":
                f.lay(img, box=(4, 7, 12, 13)).lay(img, box=HEAD).draw(moved(hold, 0, -left))
            else:
                self.back(f, pose, img, sway=2 * left).draw(moved(hold, 0, left))
            out.append(f)
        return out

    def frames(self, way):
        return self.walk(way) + [None, self.weapon.wind(self, way), self.weapon.blow(self, way)]

    def block(self):
        """Its 112 by 48 block: three rows (right, down, up) of seven frames, the classes' layout."""
        out = Image.new("RGBA", (CELL * 7, CELL * 3), (0, 0, 0, 0))
        for r, frames in enumerate(map(self.frames, ("right", "down", "up"))):
            for i, f in enumerate(frames):
                if f is not None:
                    out.paste(f.img, (i * CELL, r * CELL))
        return out


def cloth(ramp, trim, **more):
    """A cloth's colours: its ramp for p to s, its trim's for Y G O B, and letters of its own."""
    return {**dict(zip("pqrs", ramp)), **dict(zip("YGOB", trim)), **more}
