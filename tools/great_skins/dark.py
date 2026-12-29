"""The great skins of iron and shadow: the Eclipse King (King), the Titan Artificer (Mechanic) and
the Pactbinder (Summoner). How they move is pose.py's."""
from great_skins.pose import Frame, Great, turned

GOLD = [(255, 240, 150), (246, 196, 60), (182, 130, 34), (108, 72, 20)]


# --- the Eclipse King (King) ----------------------------------------------------------------------------
# Broad, in white ermine to the elbows over black plate, a great gold crown on a dark beard, a crimson
# cape. His mace's head is the black sun, its fire waking as he strikes.

class BlackSun:
    small = [".pp.", "p99p", "p99p", ".pp."]

    def sun(self, x, y):
        return [(x, y + i, row) for i, row in enumerate(self.small)]

    def hold(self, way):
        parts = self.sun(12, 1) + [(13, y, "a") for y in range(5, 14)] + [(13, 11, "22")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # held high beside the crown, the black sun wider and its fire waking
        parts = [(12, 0, "xpp"), (11, 1, "pp99p"), (11, 2, "p9999"), (11, 3, "p9999"), (11, 4, "pp99p"), (12, 5, ".pp."), (13, 6, "aa"), (13, 7, "a"),
                 (13, 8, "22"), (13, 9, "22"), (13, 10, "ff"), (12, 11, "ffF"), (12, 12, "fF"), (13, 13, "a")]
        f = skin.braced(Frame(skin), way, "up", dy=1)
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the mace's black sun, its fire showing
        return skin.strike(way, ["...f.f.", "..fgggf", "..gkkkg", "aagkkkg", "..gkkkg", "..fgggf", "...f.f."],
                           {"a": (104, 98, 124), "g": (255, 206, 84), "f": (255, 140, 48), "k": (14, 10, 22)})


CAPE = {
    "right": (0, 9, ["...pp", "...pq", "..ppq", "..pqr", ".ppqr", ".pqrs", "YYGOB"]),
    "right-one": (0, 9, ["...pp", "..ppq", ".ppqr", ".pqrr", "ppqrs", "YGqrs", "..YOB"]),
    "right-two": (0, 9, ["...pp", "...pq", "..ppq", ".ppqr", ".pqrs", "YGOB."]),
    "right-cut": (0, 8, ["..ppp", ".ppqq", "ppqqr", "pqqrs", "YGqrs", "..YOB"]),
    "down": (0, 11, ["..p..........r..", "..pq........qr..", ".ppq........qrs.", ".pqr........qrs.", ".YGO........GOB."]),
    "up": (2, 10, ["..ppqqqqqr..", ".ppqqrqqrqr.", ".pqqrqqqrqs.", "ppqqrqqqrqrs", "pqqrrqqrrqrs", "YYGGGGGGGOOB"]),
}
ECLIPSE_KING = Great({
    "right": [
        "....p..p..p.....",
        "....pp.p.pp.....",
        "....ppppjpp.....",
        "....bb22222.....",
        "....bb444544....",
        "....bb444455....",
        "....bbbbbbbb....",
        "....bbbbbbbb....",
        "...fffbbbbb.....",
        "...ffffbbbf.....",
        "...ffffaaaa.....",
        "....aaaappa.....",
        "....ppppppp.....",
        "....cccccccc....",
        "....cccccccc....",
        "....ddd..ddd....",
    ],
    "down": [
        "....p..pp..p....",
        "....pp.pp.pp....",
        "....pppjjppp....",
        "....b222222b....",
        "....b544445b....",
        "....b454454b....",
        "....bbbbbbbb....",
        "....bbbbbbbb....",
        ".ffffbbbbbbffff.",
        ".fffffbbbbfffff.",
        ".fff.aappaa.fff.",
        ".22.aap99paa.22.",
        "....pppppppp....",
        "....cccccccc....",
        "...cccc..cccc...",
        "...ddd....ddd...",
    ],
    "up": [
        "....p..pp..p....",
        "....pp.pp.pp....",
        "....pppppppp....",
        "....bbbbbbbb....",
        "....bbbbbbbb....",
        "....bbbbbbbb....",
        "....bbbbbbbb....",
        ".....bbbbbb.....",
        ".ffffffffffffff.",
        ".ffffffffffffff.",
        ".fff.ffffff.fff.",
        ".22.aaaaaaaa.22.",
        "....pppppppp....",
        "....cccccccc....",
        "...cccc..cccc...",
        "...ddd....ddd...",
    ],
}, BlackSun(), ("f", "p", "2"), {
    "a": [(150, 146, 184), (84, 80, 116), (50, 46, 76), (24, 22, 40)],
    "f": [(255, 255, 255), (238, 236, 244), (196, 192, 210), (132, 128, 150)],
    "c": [(246, 92, 92), (190, 34, 52), (124, 18, 40), (68, 8, 24)],
    "p": GOLD, "b": [(120, 82, 62), (78, 50, 38), (50, 30, 24), (28, 16, 14)],
    "d": [(70, 62, 78), (40, 34, 48), (24, 20, 30), (12, 10, 16)],
}, {"j": (240, 44, 70), "5": (255, 150, 40), "x": (255, 255, 255), "9": (14, 10, 22)}, GOLD, {"c": "main", "p": "accent"},
    loose=CAPE, fabric=("c", "p"), legs=("c", "d"), head=8)


# --- the Titan Artificer (Mechanic) ----------------------------------------------------------------------
# A walking engine: a brass dome of a helm nearly the frame's width, one porthole blazing cyan, brass
# shoulders, a boiler smoking on the back and a wrench as tall as a man, sparking at its jaws.

class Wrench:
    def hold(self, way):
        parts = [(12, 0, "tt.t"), (12, 1, "t..t"), (12, 2, "tttt"), (13, 3, "tt"), (13, 4, "tT"), (13, 5, "tT"), (13, 6, "tT"),
                 (13, 7, "tT"), (13, 8, "tT"), (13, 9, "tT"), (13, 10, "tT"), (13, 11, "eE"), (13, 12, "eE"), (13, 13, "tT")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # hefted over the shoulder, behind the helmet: sparks at its jaws
        parts = [(0, 0, "ttt"), (0, 1, "tt"), (0, 2, "to"), (0, 3, "tt"), (0, 4, "ttt"), (2, 1, "ttt"), (2, 2, "tttttttttttt"), (2, 3, "tTTTTTTTTTTT"), (3, 0, "y"),
                 (1, 6, "o"), (4, 4, "y")]
        hands = [(14, 3, "e"), (14, 4, "ee"), (14, 5, "ee"), (14, 6, "cC"), (14, 7, "cC"), (13, 8, "ccC"), (12, 9, "ggG")]
        f = Frame(skin).draw(turned(parts) if way == "up" else parts)
        return skin.braced(f, way, "up", dy=1).draw(turned(hands) if way == "up" else hands)

    def blow(self, skin, way):
        # the wrench's jaws, sparking
        return skin.strike(way, ["..tt..c", ".tt.cc.", "ttt.wwc", ".tt.cc.", "..tt..c"],
                           {"t": (214, 222, 236), "c": (40, 186, 255), "w": (235, 252, 255)})


SCARF = {
    "right": (0, 6, [".pp.", "pqqq", "q.r."]), "right-one": (0, 5, ["pp..", ".pqq", "qq.r"]), "right-two": (0, 7, [".ppq", "pqq.", "r..."]),
    "right-cut": (0, 5, ["ppp.", ".qqq", "qqr."]),
}
TITAN = Great({
    "right": [
        ".....ggggg......",
        "....ggggggg.....",
        "...gggggggvv....",
        "...ggggvvvooo...",
        "...gggvooxxxo...",
        "...gggvooxxxo...",
        "...ggggvvvooo...",
        "....GGGGGGvv....",
        ".ccrrrrrrrr.....",
        "cooccgggss......",
        "coxccggggs......",
        "cooccggggss.....",
        ".cc.eeeeeee.....",
        "....sssssss.....",
        "....sss.sss.....",
        "...bbbb.bbbb....",
    ],
    "down": [
        ".....gggggg.....",
        "...gggggggggg...",
        "..gggvvvvvvggg..",
        "..ggvoooooovgg..",
        "..ggvoxxxxovgg..",
        "..ggvoxxxxovgg..",
        "..ggvoooooovgg..",
        "...gGvvvvvvGg...",
        "gggg.rrrrrr.gggg",
        "gggggsrrrrsggggg",
        "gGG.ssoxxoss.GGg",
        "cc..ssoxxoss..cc",
        "ee..eeeeeeee..ee",
        "....ssssssss....",
        "...ssss..ssss...",
        "...bbbb..bbbb...",
    ],
    "up": [
        ".....gggggg.....",
        "...gggggggggg...",
        "..gggggggggggg..",
        "..gggggGGggggg..",
        "..gggggGGggggg..",
        "..gggggGGggggg..",
        "..gggggggggggg..",
        "...gGGGGGGGGg...",
        "gggg.rrrrrr.gggg",
        "gggggccccccggggg",
        "gGG.ccoooocc.GGg",
        "cc..ccoxxocc..cc",
        "ee..ccoooocc..ee",
        "....cccccccc....",
        "...ssss..ssss...",
        "...bbbb..bbbb...",
    ],
}, Wrench(), ("c", "g", "e"), {
    "s": [(166, 188, 208), (98, 116, 138), (60, 72, 92), (32, 40, 54)],
    "g": [(255, 236, 140), (236, 178, 58), (172, 112, 32), (102, 62, 20)],
    "c": [(255, 176, 116), (212, 106, 52), (146, 62, 32), (88, 34, 20)],
    "v": [(54, 70, 100), (28, 36, 58), (18, 22, 38), (10, 12, 22)],
    "r": [(255, 120, 98), (228, 46, 42), (156, 24, 32), (92, 14, 22)],
    "e": [(190, 140, 94), (134, 90, 60), (92, 60, 42), (54, 34, 26)],
    "b": [(100, 110, 138), (60, 68, 92), (38, 42, 62), (20, 22, 36)],
    "t": [(255, 255, 255), (204, 214, 232), (138, 150, 180), (84, 92, 120)],
}, {"x": (255, 255, 255), "o": (64, 220, 255), "y": (170, 248, 255)}, GOLD, {}, loose=SCARF, fabric=("r", "r"),
    legs=("s", "b"), head=8, arms=4, side=0)


# --- the Pactbinder (Summoner) ------------------------------------------------------------------------------
# Two great horns sweeping out past the shoulders from a hood with nothing in it but two violet lights,
# an iron chain across the robe to the sigil, and a cage on a staff. What's in the cage gets out.

class Cage:
    def hold(self, way):
        parts = [(14, 4, "c"), (13, 5, "ccc"), (13, 6, "sfs"), (13, 7, "sfs"), (13, 8, "ccc")] + [(14, y, "t") for y in range(9, 15)] + [(13, 11, "kk")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        f = skin.braced(Frame(skin), way, "up", dy=1)
        # the cage held high and open, the flame standing up out of it
        parts = [(13, 0, "s"), (12, 1, "sfs"), (12, 2, "sffs"), (12, 3, "sxfs"), (11, 4, "c.ff."), (11, 5, "ccccc"), (13, 6, "t"), (13, 7, "t"), (12, 8, "kk"),
                 (13, 9, "t"), (13, 10, "t"), (12, 9, "r"), (11, 10, "rR"), (15, 1, "s"), (10, 2, "s")]
        return f.draw(turned(parts) if way == "up" else parts)


    def blow(self, skin, way):
        # the fiend let out on a short chain
        return skin.strike(way, ["mM"], {"m": (200, 206, 222), "M": (120, 126, 148), "v": (186, 96, 255), "w": (255, 240, 255)},
                           ["v...v", "vvvvv", "vwvwv", "vvvvv", ".w.w."], at=4)


ROBE = {
    "right": (0, 11, ["...pq", "..ppq", ".ppqr", ".pqrr", "YGGOB"]), "right-one": (0, 10, ["...pq", ".pppq", "ppqqr", "pqrr.", "YOB.."]),
    "right-two": (0, 11, ["...pq", "..ppq", "..pqr", ".pqr.", ".YOB."]), "right-cut": (0, 10, ["..ppq", "pppqr", "pqqrr", "YGOrr"]),
}
PACTBINDER = Great({
    "right": [
        "n...............",
        "nn...hhhh.......",
        ".nn.hhhhhh..nn..",
        ".nnnnhhhhhnnn...",
        "..nnhhhvvvvh....",
        "....hhvvvvvvh...",
        "....hhvoovoov...",
        "....hhvoovoov...",
        "....hhhvvvvh....",
        "....hhhhhhh.....",
        "....crrrrrr.....",
        "....rccrrcc.....",
        "....rrrcsrr.....",
        "....gggggggg....",
        "....rrrrrrrr....",
        "...ggggggggggg..",
    ],
    "down": [
        "n..............n",
        "nn...hhhhhh...nn",
        ".nn.hhhhhhhh.nn.",
        ".nnnhhhhhhhhnnn.",
        "..nhhvvvvvvhhn..",
        "...hvvvvvvvvh...",
        "...hvoovvoovh...",
        "...hvoovvoovh...",
        "...hhvvvvvvhh...",
        "....hhhhhhhh....",
        "..rrcrrrrrrcrr..",
        ".rrrrccrrccrrrr.",
        ".kk.rrrssrrr.kk.",
        "...rggggggggr...",
        "..rrrrrrrrrrrr..",
        "..gggggggggggg..",
    ],
    "up": [
        "n..............n",
        "nn...hhhhhh...nn",
        ".nn.hhhhhhhh.nn.",
        ".nnnhhhhhhhhnnn.",
        "..nhhhhhhhhhhn..",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
        "..rrrhhhhhhrrr..",
        ".rrrrrhhhhrrrrr.",
        ".kk.rrrhhrrr.kk.",
        "...rggggggggr...",
        "..rrrrrrrrrrrr..",
        "..gggggggggggg..",
    ],
}, Cage(), ("r", "g", "k"), {
    "r": [(168, 96, 214), (112, 48, 158), (72, 28, 108), (40, 14, 64)],
    "g": GOLD, "h": [(98, 88, 128), (58, 50, 84), (36, 30, 56), (18, 14, 30)],
    "n": [(255, 250, 230), (232, 212, 172), (176, 150, 112), (110, 90, 66)],
    "v": [(30, 22, 44), (18, 12, 28), (12, 8, 20), (6, 4, 12)],
    "c": [(236, 240, 250), (170, 176, 196), (112, 116, 140), (66, 68, 90)],
    "t": [(150, 108, 84), (100, 70, 54), (66, 46, 36), (38, 26, 20)],
    "k": [(255, 226, 196), (240, 190, 152), (198, 140, 110), (142, 94, 78)],
    "d": [(92, 84, 112), (58, 52, 76), (38, 34, 52), (22, 20, 32)],
}, {"o": (232, 150, 255), "s": (190, 84, 255), "f": (250, 220, 255), "x": (255, 255, 255)}, GOLD, {"r": "main", "g": "accent"},
    loose=ROBE, fabric=("r", "g"), head=10)
