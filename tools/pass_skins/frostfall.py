"""Frostfall's skins (the Realm Pass, December 2026), drawn by tools/draw_pass_skins.py and posed by
rig.py, at the First White Star's proportions: the Frostcrown Archmage, the Winterguard and the
Aurora Ranger. Each is its class at a glance (the Wizard's blue hood, belt and staff; the
Warrior's steel, open face and raised sword; the Archer's green hood and bow) with an outline no
other has (a crown of shards, horns of ice, a fox's ears and tail) and a blow of its own."""
import math

from pass_skins.rig import CELL, SOLID, Frame, Skin, cloth, moved

GOLD = [(255, 246, 170), (255, 206, 74), (204, 138, 40), (132, 82, 24)]
SILVER = [(255, 255, 255), (208, 218, 238), (142, 156, 192), (90, 100, 140)]
ICE = [(240, 253, 255), (146, 224, 255), (66, 158, 228), (30, 86, 166)]
FROST = [(255, 255, 255), (214, 242, 255), (146, 200, 244), (84, 134, 200)]
SKIN = [(255, 226, 196), (240, 190, 152), (198, 140, 110), (142, 94, 78)]
FUR = [(255, 255, 255), (232, 238, 250), (178, 190, 218), (120, 132, 168)]
LEATHER = [(176, 124, 82), (126, 82, 54), (88, 56, 42), (54, 34, 28)]
BOOTS = [(110, 110, 150), (70, 72, 110), (46, 48, 80), (28, 30, 52)]


def snowflake(f, cx, cy, r, colors, thick=0.75):
    """Six arms of ice with their barbs, white along their middles."""
    segs = []
    for i in range(6):
        a = math.radians(90 + 60 * i)
        at = lambda d, off=0.0: (cx + d * math.cos(a + off), cy + d * math.sin(a + off))
        segs.append((cx, cy) + at(r) + (1.0,))
        if r > 5:
            for off in (0.55, -0.55):
                segs.append(at(0.45 * r) + at(0.8 * r, off) + (0.8,))
    for y in range(CELL):
        for x in range(f.img.width):
            best = 9.0
            for x0, y0, x1, y1, k in segs:
                dx, dy = x1 - x0, y1 - y0
                t = max(0.0, min(1.0, ((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy)))
                best = min(best, math.hypot(x - x0 - t * dx, y - y0 - t * dy) / k)
            if best <= thick:
                f.dot(x, y, colors[0 if best < 0.45 * thick else 1 if best < 0.8 * thick else 2])
    return f


class Snowstaff:
    """The Archmage's: one great snowflake on a staff of silver. It grows over his head, and goes
    out as wide as he is tall."""
    flake = ["x.c.x", ".cxc.", "cxxxC", ".cxC.", "x.C.x"]

    def hold(self, way):
        x = {"right": 13, "down": 13, "up": 2}[way]
        return [(x - 2, i, row) for i, row in enumerate(self.flake)] + [(x, y, "l") for y in range(5, 15)] + \
            [(x, 5, "g"), (x - (-1 if way == "up" else 1), 10, "k")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=2)
        x = 2 if way == "up" else 14
        f.draw([(x, y, "l") for y in range(8, 14)] + [(x - 1, 9, "kk"), (x - 1, 10, "rR"), (x - 1, 11, "rR")])
        return snowflake(f, x, 3, 3.6, skin.light, 0.7)

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        snowflake(f, 24, 8, 8, skin.light, 1.15)
        f.draw([(22, 7, "cxxxc"), (22, 8, "xxxxx"), (22, 9, "cxxxc")])
        # the air it leaves, streaked with frost
        f.draw([(15, 4, "zz"), (14, 6, "zzz"), (14, 11, "zz"), (16, 13, "z"), (17, 2, "z"), (31, 1, "x"), (30, 14, "x")])
        skin.braced(f, way, "cut", 2, dx=1, dy=1)
        return f.draw([(11, 8, "rR"), (11, 9, "rrlL"), (15, 9, "kk"), (8, 11, "ll"), (10, 11, "ll"), (12, 10, "lll"), (15, 8, "lll"), (18, 8, "g")])


class Icebrand:
    """The Winterguard's: a sword hewn out of a glacier, its edges left rough. Dragged behind him, then up through everything, and the cut it leaves freezes into
    spikes."""

    def hold(self, way):
        x = {"right": 13, "down": 14, "up": 0}[way]
        blade = [(x, 0, "x")] + [(x, y, "xC") for y in range(1, 8)] + ([(x - 1, 3, "c"), (x - 1, 6, "c")] if x else [(2, 3, "C"), (2, 6, "C")])
        return blade + [(x - 1, 8, "gggG") if x else (0, 8, "ggG"), (x, 9, "u"), (x, 10, "kK"), (x, 11, "u"), (x, 12, "g")]

    def edge(self, f, x0, y0, x1, y1, wide):
        ln = math.hypot(x1 - x0, y1 - y0)
        ux, uy = (x1 - x0) / ln, (y1 - y0) / ln
        c = f.skin.materials["c"]
        for y in range(CELL):
            for x in range(f.img.width):
                u, v = (x - x0) * ux + (y - y0) * uy, (y - y0) * ux - (x - x0) * uy
                # hacked, not ground: its edges step in and out
                half = wide * min(1, (ln - u) / 2.5 + 0.2) + (0.45 if int(u) % 4 == 1 else 0)
                if 0 <= u <= ln and abs(v) <= half:
                    f.dot(x, y, (255, 255, 255) if abs(v) < 0.5 else c[0 if v < 0 else 1 if v < 0.75 * half else 2])
        return f

    def wind(self, skin, way):
        f = Frame(skin)
        if way == "up":
            skin.braced(f, way, "up", 1, dx=-3, dy=2)
            self.edge(f, 9, 12, 17, 13, 1.6)
            return f.draw([(6, 11, "ssS"), (7, 12, "kK"), (9, 10, "g"), (9, 11, "g"), (9, 12, "g"), (9, 13, "g"), (9, 14, "G")])
        skin.braced(f, way, "up", 1, dx=3, dy=2)
        self.edge(f, 6, 12, -2, 13, 1.6)
        return f.draw([(9, 11, "ssS"), (7, 12, "kkK"), (6, 10, "g"), (6, 11, "g"), (6, 12, "g"), (6, 13, "g"), (6, 14, "G")])

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        # the spikes standing out from the cut's edge, longest at its middle
        c = skin.materials["c"]
        for deg, long in ((-62, 3), (-44, 5), (-27, 7), (-9, 6.5), (9, 5), (25, 3.5)):
            a = math.radians(deg)
            ux, uy = math.cos(a), math.sin(a)
            x0, y0 = 11 + 13.5 * ux, 10 + 9.5 * uy
            for y in range(CELL):
                for x in range(CELL * 2):
                    u, v = (x - x0) * ux + (y - y0) * uy, (y - y0) * ux - (x - x0) * uy
                    if -1 <= u <= long and abs(v) <= 1.5 * (1 - u / long) + 0.2:
                        f.dot(x, y, c[0 if v < 0 else 1 if v < 0.8 else 2])
        f.cut(11, 10, 14.5, 10.5, 40, -74, thick=0.42)
        skin.braced(f, way, "cut", 2, dx=1, dy=1)
        f.draw([(11, 8, "sS"), (12, 7, "ssS")])
        self.edge(f, 16, 5, 19, -2, 1.5)
        return f.draw([(14, 6, "kK"), (13, 7, "u"), (12, 8, "g"), (14, 4, "gg"), (16, 5, "gg"), (18, 6, "G")])


class Aurorabow:
    """The Ranger's: a silver bow with a double bend, its string a thread of light. The arrow takes
    the northern lights with it."""
    limb = ["ll..", "..l.", "...l", "...L", "..gg", "...L", "...l", "..l.", "ll.."]

    def stave(self, x, y, pull=0):
        parts = [(x, y + i, row) for i, row in enumerate(self.limb)]
        return parts + [(x + 1 - round(pull * (1 - abs(i - 4) / 4)), y + i, "z") for i in range(1, 8) if i != 4 or not pull]

    def hold(self, way):
        if way == "up":
            return [(3 - (px + len(t) - 1), py, t[::-1]) for px, py, t in self.stave(0, 5)] + [(1, 9, "k")]
        return self.stave(12, 5) + [(14, 9, "k")]

    def wind(self, skin, way):
        f = Frame(skin)
        skin.braced(f, way, "up", 1, dy=1)
        f.draw(self.stave(12, 4, pull=5)).draw([(8, 9, "qqQ"), (8, 8, "kjzzzzzx"), (15, 8, "x")])
        # the lights gathering along the arrow
        return f.draw([(9, 6, "j"), (11, 7, "j"), (10, 10, "v"), (12, 9, "v"), (13, 2, "j"), (10, 3, "v")])

    # what she looses: the fox itself, running on the lights
    fox = ["...........a..a.", ".www.......aabaa", "wwwww.....aaaa4a", "wwaaa....eaaaaax", "waaaeeeeeeaaaa..", ".aaeeeeeeeeea...",
           "..eefffffffee...", "...ffii..iiff...", "..fji......iff..", ".jj..........ji.", "jk............kk"]

    def blow(self, skin, way):
        f = Frame(skin, wide=True)
        for j, row in enumerate(self.fox):
            for i, ch in enumerate(row):
                if ch != ".":
                    f.dot(16 + i, 3 + j, skin.glows[ch] if ch in "x4" else skin.colors[ch])
        f.draw([(x, y, t) for x, y, t in ((17, 1, "j"), (21, 2, "z"), (26, 1, "v"), (19, 14, "v"), (24, 14, "j"), (30, 12, "z"))])
        skin.braced(f, way, "cut", 2, dy=1)
        return f.draw(self.stave(13, 4)).draw([(9, 8, "qqqQ"), (9, 9, "qQ"), (13, 8, "k"), (15, 8, "k")])


# --- The Frostcrown Archmage (Wizard) ------------------------------------------------------------
# The Wizard in midnight blue, gone up in the world: a peaked hood standing through a crown of ice
# shards, a white beard turning to icicles at its end, robes hemmed in frost with a snowflake across
# the back, and the great snowflake on his staff.
ROBE = [(92, 112, 220), (50, 62, 160), (32, 40, 112), (18, 22, 68)]
FLAKE = dict(SOLID, back=(2, 8, [".pppqqqqqrr.", ".pqaqxxqarr.", ".pqraxxarrs.", "ppqxxxxxxqrs", "pqqqaxxarqrs", "pqqaqxxqarrs", "YGGOYGGOrGOB"]))
ARCHMAGE = Skin(0x030e, {
    "right": [
        "......rR........",
        "...x.rrrR.x.....",
        "...ccrrrRcC.....",
        "...lllllgxL.....",
        "...rrrR2222.....",
        "...rrrR24522....",
        "...rrrwww2w.....",
        "....rrwwwwwW....",
        "....rrrrwwwW....",
        "....rrrrwwcW....",
        "....rrrrRwcC....",
        "....RrrrrRc.....",
        "....uuuulgU.....",
        "....rrrrmrR.....",
        "...rrrrrmrRR....",
        "...iiiiiiiiI....",
    ],
    "down": [
        ".......rR.......",
        "...x..rrrR.x....",
        "...cc.rrrR.cC...",
        "...lllgxxgLLL...",
        "...rr222222RR...",
        "...r24522542R...",
        "...rwwwwwwwWR...",
        "..lLwwwwwwwWlL..",
        ".lrrwwwwwwWRrRl.",
        ".rrrrwwcwWRRrRR.",
        ".kK.rrwccRRR.kK.",
        "....rrrcCrRR....",
        "....uulggLUU....",
        "....rrrrmrRR....",
        "...rrrrmmrrRR...",
        "...iiiiiiiiII...",
    ],
    "up": [
        ".......rR.......",
        "...x..rrrR.x....",
        "...cc.rrrR.cC...",
        "...llllllllLL...",
        "...rrrrrrrrRR...",
        "...rrRrrrRrRR...",
        "....rrRrrRRR....",
        "..llrrrRrrRRlL..",
        ".lrrlrrrrrlrrRl.",
        ".rrrrrrrrRrrRRR.",
        ".kK.rrrrrrRR.kK.",
        "....rrrrrrRR....",
        "....uuuuuuUU....",
        "....rrrrrrRR....",
        "...rrrrrrrrRR...",
        "...iiiiiiiiII...",
    ],
}, Snowstaff(), ("r", "l", "k"), {
    "c": ICE, "i": FROST, "l": SILVER, "g": GOLD, "r": ROBE, "b": BOOTS,
    "k": SKIN, "w": FUR, "u": LEATHER,
    "m": [(172, 206, 255), (118, 156, 240), (78, 110, 200), (48, 70, 146)],
}, {"x": (255, 255, 255), "z": (190, 240, 255), "2": (248, 204, 168), "4": (18, 26, 82), "5": (84, 226, 255)},
    [(255, 255, 255), (150, 224, 255), (58, 144, 232)],
    cloths=FLAKE, colors=cloth([(80, 98, 204), (46, 58, 148), (30, 38, 104), (18, 22, 64)], FROST, x=(236, 250, 255), a=(140, 196, 246)),
    crowns={
        # the light running from shard to shard
        "right": [["......rR........", "...c.rrrR.x.....", "...xcrrrRcC....."], ["......rR........", "...x.rrrR.c.....", "...ccrrrRxC....."]],
        "down": [[".......rR.......", "...c..rrrR.x....", "...xc.rrrR.cC..."], [".......rR.......", "...x..rrrR.c....", "...cc.rrrR.xC..."]],
        "up": [[".......rR.......", "...c..rrrR.x....", "...xc.rrrR.cC..."], [".......rR.......", "...x..rrrR.c....", "...cc.rrrR.xC..."]],
    })

# --- The Winterguard (Warrior) -------------------------------------------------------------------
# The Warrior of the far north: the steel helm grown horns of ice, a white beard under it, a wolf's
# pelt over his plate with ice set in it, a navy cape, and a sword hewn out of a glacier.
PELT = dict(SOLID, back=(2, 7, ["ffffffffffFF", "ffFffFffFfFF", ".FfFfffFfFF.", ".pqFpfqFqrs.", "ppqrppqrqqrs", "pqqspqqrsqrs", "pqqOpqqsOqrO",
                                 "YGGOYGGOrGOB"]))
WINTERGUARD = Skin(0x031d, {
    "right": [
        "..x.............",
        "..cc.hhH........",
        "...cchhhhH......",
        "....chhhhhH.....",
        "....hhhhhihH....",
        "....hhh24522....",
        "....hhhH2ww.....",
        "...fffffwwwF....",
        "...ffFffFwwF....",
        "....FsssicS.....",
        "....sssscsS.....",
        "....SsssicS.....",
        "....uuuuggU.....",
        "....nssssnN.....",
        "....sssSssSS....",
        ".....bbB..bbB...",
    ],
    "down": [
        ".x...........x..",
        ".cc...hhH...cC..",
        "..cchhhihHHcC...",
        "...chhhihHHC....",
        "...hhhhiihHHH...",
        "...h24522542H...",
        "...hH2wwww2HH...",
        ".fffffwwwWfffFF.",
        "ffFfFfwwWfFfFfFF",
        ".ssSssicisSSssS.",
        ".kK.ssicisSS.kK.",
        "....sssisSSS....",
        "....uuuggUUU....",
        "....nssnnsSN....",
        "....ssS..sSS....",
        "...bbB....bbB...",
    ],
    "up": [
        ".x...........x..",
        ".cc...hhH...cC..",
        "..cchhhihHHcC...",
        "...chhhihHHC....",
        "...hhhhiihHHH...",
        "...hhhhhhhHHH...",
        "...hHhhhhhHHH...",
        ".ffffffffffffFF.",
        "ffFfFffFffFfFfFF",
        ".ssSssssssSSssS.",
        ".kK.ssssssSS.kK.",
        "....ssssssSS....",
        "....uuuuuuUU....",
        "....nssnnsSN....",
        "....ssS..sSS....",
        "...bbB....bbB...",
    ],
}, Icebrand(), ("s", "f", "k"), {
    "c": ICE, "i": FROST, "g": GOLD, "f": FUR, "b": BOOTS,
    "h": [(226, 236, 252), (154, 170, 206), (102, 118, 162), (58, 70, 110)],
    "s": [(206, 220, 244), (134, 152, 192), (90, 106, 150), (54, 66, 106)],
    "n": [(84, 114, 206), (48, 70, 150), (30, 44, 106), (16, 24, 64)],
    "k": SKIN, "w": FUR, "u": LEATHER,
}, {"x": (255, 255, 255), "z": (190, 240, 255), "2": (248, 204, 168), "4": (16, 24, 66), "5": (84, 226, 255)},
    [(255, 255, 255), (156, 228, 255), (66, 150, 232)], legs=("s", "b"),
    cloths=PELT, colors=cloth([(76, 104, 194), (44, 62, 140), (28, 40, 98), (16, 24, 62)], FROST, f=(250, 252, 255), F=(178, 190, 218)))

# --- The Aurora Ranger (Archer) ------------------------------------------------------------------
# The Archer in her green hood, after revontulet: in Finland the northern lights are a fox running
# over the snow, its tail throwing sparks into the sky. The hood has a fox's ears and is trimmed in
# its fur, and the tail behind her is the lights themselves, white at its tip, then green, blue and
# violet, up as she stands and streaming as she runs.
TAIL = {
    "hang": (0, 2, [".ww.....", "wwww....", "waaaw...", "aaabb...", "aabbf...", "eabffg..", "eeffgg..", ".effggk.", ".iffgjk.", "..ijjkkl", "...ijkl.",
                    "....kl.."]),
    "swing": (0, 4, [".ww.....", "wwww....", "waaab...", "aaabbf..", "eaabffg.", ".eeffgg.", ".iefggk.", "..ijjkkl", "...ijkl.", "....kl.."]),
    "stream": (0, 6, [".ww.....", "wwwaa...", "waaabbe.", "aaabeeffi", ".abbeffij", "..beffijk", "...effjjk", ".....jkk."]),
    "right-up": (0, 1, ["ww......", "wwww....", "waaww...", "aaaab...", "aabbbf..", "eabbffg.", "eeffggg.", "eeffggk.", ".iifgjk.", ".iijjkkl", "..ijjkl.",
                         "...kkl.."]),
    "front": (0, 1, ["ww......", "wwww....", "waaw....", "aaab....", "aabb....", "eabb....", "eeffb...", ".effgg..", ".effgg..", ".iefggk.", "..ijjkk.",
                     "...ijk.."]),
    "down-one": (0, 2, [".ww.....", "wwww....", "waaw....", "aaab....", "aabb....", "eeffb...", "eeffgg..", ".effgg..", ".iefggk.", "..ijjkk.", "...ijk.."]),
    "down-two": (0, 0, ["ww......", "www.....", "wwaw....", "aaab....", "aabb....", "eabb....", "eabb....", "eeffb...", ".effgg..", ".effgg..", ".iefggk.",
                        "..ijjkk.", "...ijk.."]),
    "back": (3, 8, ["...ijkl...", "..iijjkl..", ".eeffggkk.", "eeffffggh.", "eaabbbfgh.", ".aaabbbc..", "..waaww...", "...www...."]),
}
AURORA = Skin(0x0307, {
    "right": [
        "....f...f.......",
        "....qfF.qfF.....",
        "...qqqqqqqqQ....",
        "...qqqqf222.....",
        "...qqqf22452....",
        "...qqqf2622.....",
        "....qqqffFF.....",
        "....nnnnnNN.....",
        "....qqqqquQ.....",
        "....qqqquqQ.....",
        "....Qqquqqq.....",
        "....qquqqqQ.....",
        "....uuuuulU.....",
        "....qqqqqQQ.....",
        "....qqQ.qqQ.....",
        "....uuU.uuU.....",
    ],
    "down": [
        "...f........F...",
        "...qff....ffQ...",
        "...qqqqqqqqQQ...",
        "...qff2222fFQ...",
        "...qf452254FQ...",
        "...qf622226FQ...",
        "....Qff33fFQ....",
        "..qqqnnnnNQQqQ..",
        ".qqqqqnuqQQqqqQ.",
        ".qqqqquuqQQQqqQ.",
        ".kK.qqquuqQQ.kK.",
        "....qqqquQQQ....",
        "....uuullUUU....",
        "....qqqqqQQQ....",
        "....qqQ..qqQ....",
        "....uuU..uuU....",
    ],
    "up": [
        "...f........F...",
        "...qff....ffQ...",
        "...qqqqqqqqQQ...",
        "...qqqqqqqqQQ...",
        "...qqQqqqQqQQ...",
        "...qqqqqqqqQQ...",
        "....QqqQqqQQ....",
        "..qqqnnnnNQQqQ..",
        ".qqqqqqqqQQqqqQ.",
        ".qqqqqqqqQQQqqQ.",
        ".kK.qqqqqqQQ.kK.",
        "....qqqqqqQQ....",
        "....uuuuuuUU....",
        "....qqqqqQQQ....",
        "....qqQ..qqQ....",
        "....uuU..uuU....",
    ],
}, Aurorabow(), ("q", "q", "k"), {
    "f": FUR, "l": SILVER, "g": GOLD, "k": SKIN,
    "n": [(214, 176, 255), (160, 116, 240), (112, 76, 190), (70, 46, 132)], "u": LEATHER,
    "q": [(132, 204, 86), (70, 146, 54), (44, 102, 48), (24, 64, 38)],
}, {"x": (255, 255, 255), "z": (120, 255, 200), "j": (90, 236, 172), "v": (190, 140, 255), "2": (250, 208, 176), "3": (208, 146, 126),
    "4": (16, 62, 70), "5": (60, 240, 160), "6": (250, 172, 156)},
    [(255, 255, 255), (150, 255, 210), (150, 120, 240)], legs=("q", "u"),
    cloths=TAIL, colors={**dict(zip("abcd", [(190, 255, 232), (104, 246, 204), (54, 196, 178), (28, 128, 134)])),
                         **dict(zip("efgh", [(112, 214, 250), (62, 158, 238), (48, 112, 200), (32, 74, 150)])),
                         **dict(zip("ijkl", [(210, 164, 255), (164, 116, 244), (118, 78, 204), (74, 46, 146)])), "w": (255, 255, 255)})

SKINS = [
    ("Frostcrown Archmage", ARCHMAGE, "archmage"),
    ("Winterguard", WINTERGUARD, "winterguard"),
    ("Aurora Ranger", AURORA, "aurora"),
]
