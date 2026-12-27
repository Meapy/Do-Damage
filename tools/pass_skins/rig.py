"""How the Realm Pass's skins from Emberwake on move (emberwake.py, starfall.py; drawn by
tools/draw_pass_skins.py): the First White Star's way (tools/draw_white_star_skin.py).

A figure is drawn once for each way it faces, standing, without its weapon or its cloth. Every
other frame is posed from that drawing, cut into parts (head, trunk, arms, and the legs or the
hem), over a piece of cloth drawn for the pose, so it looks the same in all of them: the arms
swing against the legs, the body sinks and rises, the cloth hangs, swings back and streams. It
winds up and strikes in a way of its own: each weapon here is one skin's, with its blow (`wind` and
`blow`), so no two skins fight alike. A blow is small, at most half the figure, held in the hand and
pointing the way it faces (`strike`): larger ones, and ones out to the side from the front or from
behind, looked out of place in the game.

The parts' places, the same in every drawing:
- rows 0 to 6 the head, rows 7 to 12 the trunk (its belt on row 12), 13 to 15 the legs or the hem;
- facing down or up the trunk is columns 4 to 11, an arm on each side of it, rows 7 to 10;
- the weapon stands down the frame's edge: column 13 facing right, 14 down, 0 and 1 from behind.
"""
import math

from PIL import Image

CELL = 16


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

    def text(self, x, y, rows, colors):
        """A picture as text in colours of its own, unshaded: a letter with none is left out."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch in colors:
                    self.dot(x + i, y + j, colors[ch])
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
    """The Ronin's: worn long and thin; drawn from the hip and out level."""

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
        # the blade out straight, fire along it
        return skin.strike(way, ["...o...", "g..ooyy", "gyyyyxx", "g..ooy.", "..o...."],
                           {"g": (206, 146, 52), "y": (255, 224, 120), "x": (255, 255, 236), "o": (250, 132, 40)})


class Maul:
    """The Slagborn Knight's: a block of slag on a pole, molten within. It comes down with
    its molten end foremost."""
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
        # the block brought down, its molten end foremost
        return skin.strike(way, ["..iiii.", "..pqqpo", "iipqyqo", "..pqqpo", "..iiii."],
                           {"i": (168, 144, 136), "p": (222, 84, 28), "q": (255, 176, 58), "y": (255, 252, 210), "o": (255, 130, 40)})


class Flame:
    """Pyreheart's: a wand with a lick of fire at its end; he gathers it over his head and
    lets it lick out."""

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
        # a lick of fire off the wand
        return skin.strike(way, ["...oo.o", "..oyyo.", "eoyxxyo", "..oyyo.", "...oo.o"],
                           {"e": (150, 84, 48), "o": (255, 116, 36), "y": (255, 196, 70), "x": (255, 252, 214)})


class Sunbird:
    """The Phoenix's: a sceptre with a sun on it; the wings go up, and a small bird of fire leaves it."""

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
        # a small bird of fire off the sceptre
        return skin.strike(way, ["..r....", "..ro...", "g..oy..", "ggoyxxw", "g..oy..", "..ro...", "..r...."],
                           {"g": (204, 138, 40), "r": (212, 56, 34), "o": (255, 130, 40), "y": (255, 206, 80), "x": (255, 250, 214), "w": (255, 255, 255)})


class Spyglass:
    """The Stargazer's: a great brass telescope, its glass blue with the sky. Carried upright, put to
    the eye, then pointed."""

    def hold(self, way):
        x = 0 if way == "up" else 13
        near = x if way == "up" else x + 1
        return [(x, 0, "ooo"), (x, 1, "ggg"), (x, 2, "ggG"), (x, 3, "lll"), (x, 4, "gG"), (x, 5, "gG"), (x, 6, "gG"), (x, 7, "ll"),
                (x, 8, "gG"), (x, 9, "gG"), (x, 10, "kk"), (x, 11, "gG"), (near, 12, "l")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=1)
        if way == "right":
            return f.draw([(11, 7, "l"), (12, 7, "gg"), (12, 8, "GG"), (14, 6, "go"), (14, 7, "gx"), (14, 8, "Go"), (12, 9, "kk"), (12, 10, "nN")])
        x = 0 if way == "up" else 13
        f.draw([(x, 0, "oxo"), (x, 1, "ggg"), (x, 2, "ggG"), (x, 3, "lll"), (x, 4, "gG"), (x, 5, "gG"), (x, 6, "gG"), (x, 7, "kk"), (x, 8, "nN"), (x, 9, "nN")])
        return f

    def blow(self, skin, way):
        # pointed, the sky shining in its glass
        return skin.strike(way, ["....ggo", "GggLggx", "GggLggx", "....GGo"],
                           {"g": (250, 206, 84), "G": (184, 128, 44), "L": (120, 78, 34), "o": (96, 196, 255), "x": (240, 252, 255)})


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
        # coming apart already, at the back
        ghost = [skin.colors[c] for c in "pqa"]
        for y in range(CELL):
            for x in range(CELL):
                gone = x < 6 and noise(x, y) > (x + 3) / 9
                if gone and f.img.getpixel((x, y))[3]:
                    f.img.putpixel((x, y), (0, 0, 0, 0))
                    if noise(y, x) > 0.45 and x > 0:
                        f.dot(x - 1 - int(2 * noise(x + 9, y)), y, ghost[int(noise(x, y + 5) * 2.99)])
        return f.draw([(9, 9, "q"), (10, 8, "q"), (11, 7, "q"), (12, 6, "q"), (13, 5, "z"), (13, 10, "Q"), (12, 9, "Q"), (11, 8, "Q"),
                       (10, 10, "vv"), (14, 11, "z")])

    def blow(self, skin, way):
        # one dagger through, the other cut trailing it
        return skin.strike(way, ["...pp..", "....ppp", "lqqqqqz", "lQQQQQ.", "....ppp", "...pp.."],
                           {"l": (214, 220, 244), "q": (156, 224, 255), "Q": (96, 164, 240), "z": (250, 244, 255), "p": (240, 102, 202)})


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
        # the bow level, a crescent-headed arrow leaving it
        return skin.strike(way, ["ll.....", ".ll..m.", ".mm...m", "zzcccxx", ".mm...m", ".ll..m.", "ll....."],
                           {"l": (255, 228, 116), "m": (255, 240, 170), "z": (222, 232, 255), "c": (150, 196, 255), "x": (255, 255, 255)})


class Scythe:
    """The Living Constellation's: stars strung into a reaper's blade; he reaches out with it and
    hooks."""

    def hold(self, way):
        if way == "up":
            return [(2, y, "j") for y in range(1, 15)] + [(1, 0, "zzx"), (0, 1, "zzz"), (0, 2, "zz"), (0, 3, "z"), (0, 4, "x"), (2, 10, "x")]
        return [(13, y, "j") for y in range(1, 15)] + [(12, 0, "xzz"), (13, 1, "zzz"), (14, 2, "zz"), (15, 3, "z"), (15, 4, "x"), (13, 10, "x")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        rod = [(3, 2, "jjxjjjjxjj")]
        blade = [(0, 1, "xzz"), (0, 2, "xz"), (0, 3, "xzz"), (0, 4, "xz"), (1, 5, "xz"), (2, 6, "x")]
        if way == "up":
            return f.draw([(1, y, "j") for y in range(3, 9)] + rod + mirrored(blade, 7) + [(14, 1, "z"), (15, 3, "x")])
        return f.draw([(13, y, "j") for y in range(3, 9)] + rod + blade)

    def blow(self, skin, way):
        # the scythe reached out, its blade of stars hooked over
        return skin.strike(way, ["..xzz..", "....xzz", "jjxjjjz", "......z", "......x"],
                           {"x": (255, 255, 255), "z": (255, 240, 176), "j": (160, 174, 255)})


# --- a skin -------------------------------------------------------------------------------------

class Skin:
    """`figures`: the standing drawing each way. `arm`: its sleeve, trim and hand letters.
    `legs`: (cloth, boot) letters for legs, or None for a hem that sways over feet of `boot`.
    `cloths` and `colors`: its cape's pieces and their colours. `light`: the crescent's three
    colours. `crowns`: for each way, what rows 0 on become in the two steps (flames licking, a hat
    nodding). `steps`: its own rows 13 to 15 for the two steps and the strike, where it has no legs at all."""
    frame = Frame

    def __init__(self, cls, figures, weapon, arm, materials, glows, light, legs=None, boot="b", cloths=None, colors=None,
                 crowns=None, steps=None, head=7):
        self.cls, self.figures, self.weapon, self.arm = cls, figures, weapon, arm
        self.materials, self.glows, self.light = materials, glows, light
        self.legs, self.boot, self.cloths, self.colors = legs, boot, cloths or {}, colors or {}
        self.crowns, self.steps, self.head = crowns or {}, steps, head
        # its head, its arms and its trunk from the side: the head as tall as it needs (`head`, in rows)
        self.HEAD, self.TRUNK_R = (0, 0, CELL, head), (3, head, 13, 13)
        self.ARM_L, self.ARM_R = (0, head, 4, 12), (12, head, CELL, 12)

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
        f.lay(img, dx=dx, dy=dy, box=(4, self.head, 12, 13)).lay(img, dx=dx, dy=dy, box=(2, self.head, 14, self.head + 1))
        return f.cloth(self.pieces("up", name), dx=dx, dy=dy, lean=sway).lay(img, dx=dx, dy=dy, box=self.HEAD)

    def braced(self, f, way, name, step, dx=0, dy=0):
        """Feet apart and sunk by `dy`, `dx` forward, without the arm that strikes: a blow's body.
        `name` picks the cloth ("up" winding up, "cut" striking), `step` the crown."""
        body, img = self.body(way), self.body(way, step)
        legs = Frame(self)
        self.feet(legs, way, "wide", body)
        if way == "up":
            f.lay(legs.img, dx=dx).lay(img, dx=dx, dy=dy, box=self.ARM_R)
            return self.back(f, name, img, sway=-2 if name == "cut" else 0, dx=dx, dy=dy)
        f.cloth(self.pieces(way, name), dx=dx if way == "down" else 0, dy=dy if name == "up" else 0)
        f.lay(legs.img, dx=dx)
        if way == "right":
            return f.lay(img, dx=dx, dy=dy, box=self.TRUNK_R).lay(img, dx=dx, dy=dy, box=self.HEAD)
        return f.lay(img, dx=dx, dy=dy, box=(4, self.head, 12, 13)).lay(img, dx=dx, dy=dy, box=self.ARM_L).lay(img, dx=dx, dy=dy, box=self.HEAD)

    def strike(self, way, weapon, colors, mark=None, at=4):
        """The blow: `weapon`, a picture at most 7 by 7 pointing right from the hand, turned the way
        he faces (down from the front, up from behind, on the side he holds it), and `mark`, what it
        makes, kept upright, its middle `at` cells out. No larger than half of him, so it stays his."""
        assert len(weapon) <= 7 and all(len(r) <= 7 for r in weapon + (mark or [])), weapon
        f = self.frame(self, wide=True)
        self.braced(f, way, "cut", 2, dx=1 if way == "right" else 0, dy=1)
        s, g, h = self.arm
        x, y = {"right": (16, 9), "down": (14, 9), "up": (2, 6)}[way]
        f.draw({"right": [(11, 9, s * 2 + s.upper()), (14, 9, h * 2), (14, 8, h)], "down": [(12, 9, s * 2 + s.upper()), (13, 8, h * 2)],
                "up": [(1, 9, s * 3), (2, 8, s * 2), (2, 7, h * 2)]}[way])
        mid = len(weapon) // 2
        for j, row in enumerate(weapon):
            for i, ch in enumerate(row):
                if ch in colors:
                    f.dot(*{"right": (x + i, y + j - mid), "down": (x - j + mid, y + i), "up": (x + j - mid, y - i)}[way], colors[ch])
        if mark:
            cx, cy = {"right": (x + at, y), "down": (x, y + at), "up": (x, y - at)}[way]
            f.text(cx - len(mark[0]) // 2, max(0, min(CELL - len(mark), cy - len(mark) // 2)), mark, colors)
        return f

    def walk(self, way):
        """Standing, and the two steps."""
        body, one_, two_ = (self.body(way, i) for i in range(3))
        hold = self.weapon.hold(way)
        if way == "right":
            stand = Frame(self).cloth(self.pieces(way, "stand")).lay(body).draw(hold)
            one = self.feet(Frame(self).cloth(self.pieces(way, "one")), way, "one", body)
            one.lay(one_, dy=1, box=self.TRUNK_R).lay(one_, dy=1, box=self.HEAD).draw(moved(hold, 0, 1))
            two = self.feet(Frame(self).cloth(self.pieces(way, "two")), way, "two", body)
            return [stand, one, two.lay(two_, box=self.TRUNK_R).lay(two_, box=self.HEAD).draw(moved(hold, 0, -1))]
        out = []
        for pose, img, left in (("stand", body, 0), ("one", one_, -1 if way == "down" else 1), ("two", two_, 1 if way == "down" else -1)):
            f = Frame(self)
            if way == "down":
                f.cloth(self.pieces(way, pose), lean=left)
            f = f.lay(body, box=(0, 13, 16, 16)) if pose == "stand" else self.feet(f, way, pose, body)
            f.lay(img, dy=left, box=self.ARM_L).lay(img, dy=-left, box=self.ARM_R)
            if way == "down":
                f.lay(img, box=(4, self.head, 12, 13)).lay(img, box=self.HEAD).draw(moved(hold, 0, -left))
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
