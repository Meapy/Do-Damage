"""The great skins of the wood, the sea and the temple: the Archdruid (Druid), the Megalodon
(Sharklord) and the Thousand-Palm Avatar (Monk). How they move is pose.py's."""
from great_skins.pose import Frame, Great, turned

GOLD = [(255, 248, 180), (246, 206, 80), (190, 140, 40), (116, 80, 20)]
BONE = [(255, 252, 238), (234, 222, 192), (182, 160, 124), (116, 98, 70)]
BARK = [(200, 146, 94), (142, 94, 54), (96, 62, 34), (58, 36, 18)]


# --- the Archdruid (Druid) -------------------------------------------------------------------------
# Antlers as wide as the frame on a stag's bare skull, two green lights in its sockets, over a cloak
# of leaves. The pearl on its staff of roots wakes, and comes into leaf.

class Roots:
    def hold(self, way):
        parts = [(13, 3, "rpr"), (13, 4, "pqp"), (13, 5, "rpr")] + [(14, y, "r") for y in range(6, 15)] + [(13, 11, "bb")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        f = skin.braced(Frame(skin), way, "up", dy=1)
        # lifted, the pearl swollen with light, leaves drawn up to it
        parts = [(12, 0, "rppr"), (11, 1, "rpqqpr"), (11, 2, "rpqqpr"), (12, 3, "rppr"), (13, 4, "rr"), (13, 5, "r"), (13, 6, "r"),
                 (12, 7, "bb"), (13, 8, "r"), (12, 9, "lL"), (12, 8, "l"), (13, 10, "r"), (15, 6, "g"), (15, 9, "o"), (11, 5, "o")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the staff's pearl put forth, in leaf
        return skin.strike(way, ["..l..o.", "..ll.oO", "...lLo.", "rrrrrpq", "...Lgl.", "..oo.ll", "..O...l"],
                           {"r": BARK[1], "l": (140, 220, 90), "L": (62, 150, 58), "g": (62, 150, 58), "o": (250, 176, 60), "O": (206, 118, 36), "p": (120, 214, 255), "q": (255, 255, 255)})


LEAVES = {
    "right": (0, 8, ["...pp", "..ppq", "..pqq", ".ppqr", ".pqqr", ".pyqr", "ppqrr", "p.q.r"]),
    "right-one": (0, 7, ["...pp", "..ppq", ".pypq", ".pqqr", "ppqqr", "pqyr.", "p.qr."]),
    "right-two": (0, 8, ["...pp", "..ppq", "..pyq", ".ppqr", ".pqqr", "ppqr.", ".p.r."]),
    "right-cut": (0, 7, [".pppp", "ppqqq", "pyqqr", ".ppqr", "p.qyr", "..qr."]),
    "up": (1, 10, ["..ppqppqqrqr..", ".ppqrpqqrqrrs.", ".pqppqyqqrqqr.", ".ppqrpqqrqyrs.", "ppyppqqrqqrqrs", "p.pq.pq.qr.r.s"]),
}
ARCHDRUID = Great({
    "right": [
        "b..b....b..b....",
        "b..bb..bb..b....",
        ".bbbb..b.bbb....",
        "....bb.bbb......",
        "....llbbbb......",
        "...llbbbbbb.....",
        "...llb44bbbb....",
        "...llb4ebbbbbb..",
        "...lllbbbbb44b..",
        "....lllbbb4b4...",
        "....lllllll.....",
        "....llmmmll.....",
        "....rrrrrrr.....",
        "....lmmmmml.....",
        "...llmmmmmll....",
        "...llmmmmmmll...",
    ],
    "down": [
        "b..b........b..b",
        "b..bb......bb..b",
        ".bbbb......bbbb.",
        "....bb....bb....",
        "....bbbbbbbb....",
        "...bbbbbbbbbb...",
        "...b444bb444b...",
        "...b4e4bb4e4b...",
        "...bbbbbbbbbb...",
        "....bbb44bbb....",
        "..lllbbbbbblll..",
        ".lllllbbbblllll.",
        ".bb.rrrrrrrr.bb.",
        "...llmmmmmmll...",
        "..lllmmmmmmlll..",
        "..llmmmmmmmmll..",
    ],
    "up": [
        "b..b........b..b",
        "b..bb......bb..b",
        ".bbbb......bbbb.",
        "....bb....bb....",
        "....lbbbbbbl....",
        "...llllllllll...",
        "...llllllllll...",
        "...llllllllll...",
        "...llllllllll...",
        "....llllllll....",
        "..llllllllllll..",
        ".llllllllllllll.",
        ".bb.llllllll.bb.",
        "...llllllllll...",
        "..llllllllllll..",
        "..llllllllllll..",
    ],
}, Roots(), ("l", "l", "b"), {
    "b": BONE, "l": [(166, 236, 112), (84, 176, 62), (46, 116, 42), (22, 66, 26)],
    "m": [(150, 128, 92), (108, 88, 62), (72, 58, 42), (42, 32, 24)],
    "r": BARK, "o": [(255, 226, 120), (244, 160, 44), (184, 100, 28), (108, 56, 16)], "d": BARK,
}, {"e": (120, 255, 140), "p": (120, 224, 255), "q": (236, 252, 255), "x": (255, 255, 255), "g": (166, 236, 112)}, GOLD,
    {"l": "main", "m": "accent"}, loose=LEAVES, fabric=("l", "o"), more={"y": (244, 160, 44)}, head=10, side=3)


# --- the Megalodon (Sharklord) ------------------------------------------------------------------------
# More shark than sailor: a head as wide as the frame, a fin on it, small red eyes and jaws that hang
# open on white teeth, a mantle of kelp and a coral sash, a tail behind. The sea snaps at its trident's end.

class Bite:
    def hold(self, way):
        parts = [(13, 5, "b.b"), (13, 6, "b.b"), (13, 7, "bbb")] + [(14, y, "b") for y in range(8, 15)] + [(13, 11, "hh")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        f = skin.braced(Frame(skin), way, "up", dy=1)
        # the trident hefted level over the shoulder, to throw its weight behind
        parts = [(3, 10, "b" * 9), (12, 8, "b"), (12, 9, "b"), (12, 10, "bb"), (12, 11, "b"), (12, 12, "b"), (13, 8, "bb"), (13, 12, "bb"),
                 (14, 10, "b"), (7, 10, "hh"), (7, 11, "hH")]
        return f.draw(parts)


    def blow(self, skin, way):
        # jaws of seawater, snapping at the trident's end
        return skin.strike(way, ["..aaaa.", ".aAAAAa", ".aw.w.w", "bb.....", ".a.w.ww", ".aAAAAa", "..aaaa."],
                           {"a": (150, 230, 255), "A": (40, 120, 200), "w": (255, 255, 255), "b": BONE[1]})


TAIL = {
    "right": (0, 9, ["p...", "pq..", ".pqp", ".qqr", "q..."]),
    "right-one": (0, 8, ["pq..", ".pq.", ".pqp", "pqqr", "q..."]),
    "right-two": (0, 10, ["p..p", "pqqr", ".pq.", "pq.."]),
    "right-cut": (0, 7, ["pp..", ".pq.", ".pqq", "pqqr", "p..."]),
    "up": (5, 11, [".pqr..", ".pqr..", ".pqr..", "ppqrr.", "p..r.."]),
}
SLATE = [(158, 186, 222), (92, 120, 160), (56, 76, 110), (28, 40, 62)]
MEGALODON = Great({
    "right": [
        ".....hh.........",
        "....hhhh........",
        "...hhhhhhhh.....",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhe4hhhh.",
        "..hhhhhhh44hhhhh",
        "..hhhhwwhwwhwwh.",
        "..hhhmwwmwwmww..",
        "..hhhmmmmmmmm...",
        "...hhmwmmwmmw...",
        "...hhwwwwwwww...",
        "...kkkwwwwk.....",
        "...ccccccccc....",
        "...kkkkkkkkk....",
        "...kkkk.kkkk....",
        "...ddd...ddd....",
    ],
    "down": [
        ".......hh.......",
        "......hhhh......",
        "....hhhhhhhh....",
        "..hhhhhhhhhhhh..",
        ".hhe4hhhhhh4ehh.",
        ".hh44hhhhhh44hh.",
        ".hwwhwwhhwwhwwh.",
        ".hwwmwwmmwwmwwh.",
        ".hhmmmmmmmmmmhh.",
        "..hwmwwmmwwmwh..",
        "..hhwwwwwwwwhh..",
        ".kkkkwwwwwwkkkk.",
        ".hh.cccccccc.hh.",
        "....kkkkkkkk....",
        "...kkkk..kkkk...",
        "...ddd....ddd...",
    ],
    "up": [
        ".......hh.......",
        "......hhhh......",
        "....hhhhhhhh....",
        "..hhhhhhhhhhhh..",
        ".hhhhhhHHhhhhhh.",
        ".hhhhhhHHhhhhhh.",
        ".hhhhhhHHhhhhhh.",
        ".hhhhhhHHhhhhhh.",
        ".hhhhhhhhhhhhhh.",
        "..hhhhhhhhhhhh..",
        "..kkkkkkkkkkkk..",
        ".kkkkkkkkkkkkkk.",
        ".hh.cccccccc.hh.",
        "....kkkkkkkk....",
        "...kkkk..kkkk...",
        "...ddd....ddd...",
    ],
}, Bite(), ("h", "h", "h"), {
    "h": SLATE, "w": [(255, 255, 255), (244, 246, 246), (206, 212, 218), (150, 158, 170)],
    "k": [(126, 220, 160), (48, 152, 108), (28, 98, 74), (14, 54, 42)],
    "c": [(255, 164, 132), (244, 96, 78), (174, 52, 50), (102, 26, 32)],
    "m": [(150, 34, 52), (112, 20, 38), (74, 12, 26), (40, 6, 14)], "b": BONE,
    "d": [(76, 88, 112), (44, 54, 74), (28, 34, 48), (14, 18, 26)],
}, {"e": (255, 64, 70), "x": (255, 255, 255)}, GOLD, {"k": "main", "c": "accent"}, loose=TAIL, fabric=("h", "h"),
    legs=("k", "d"), head=11, arms=4, side=3)


# --- the Thousand-Palm Avatar (Monk) ------------------------------------------------------------------
# Six arms: two of flesh at the hips, two over the head and two spread, of gold light; a third eye open
# on the brow and the other two shut. It strikes with one palm more.

class Palms:
    """No weapon: the arms move one against another as it walks (`crowns`), all lift, and one
    goes out."""

    def hold(self, way):
        return []

    def wind(self, skin, way):
        f = skin.braced(Frame(skin), way, "up", dy=1)
        # every palm lit, and more of them than there are arms
        spots = [(1, 1), (14, 1), (0, 6), (15, 6), (4, 0), (11, 0)] if way != "right" else [(1, 1), (12, 1), (0, 6), (14, 6), (4, 0), (9, 0)]
        for x, y in spots:
            f.draw([(x, y - 1, "c"), (x - 1, y, "cqc"), (x, y + 1, "c")])
        return f


    def blow(self, skin, way):
        # one more palm, of gold light
        return skin.strike(way, ["aaaaaaa", "aqqaA..", "aqqaaaa", "aaaaA..", ".aaaaaa"],
                           {"a": GOLD[1], "A": GOLD[2], "q": (255, 255, 240)})


AVATAR = Great({
    "right": [
        ".c...dddd..c....",
        "cac.gggggg.kc...",
        ".a..kkkkkktk....",
        ".aa.kkkkkktk....",
        "..a.kkkkkkkk....",
        "c.aakkk44k44.c..",
        "ac.akkkkkkkkaca.",
        ".aa.kkkkkkk.aa..",
        "..kkggggggkk....",
        "....kkkkkk......",
        "....rkkkkkkc....",
        "....rrkkk.cq....",
        "....sssssss.....",
        "...rrrrrrrrr....",
        "..rrrrr.rrrrr...",
        "..ggg.....ggg...",
    ],
    "down": [
        ".c....dddd....c.",
        "cac..gggggg..cac",
        ".a..kkkttkkk..a.",
        ".aa.kkkttkkk.aa.",
        "..a.kkkkkkkk.a..",
        "c.aak44kk44kaa.c",
        "ac.akkkkkkkka.ca",
        ".aa.kkkkkkkk.aa.",
        "..kkkggggggkkk..",
        "...kkkkkkkkkk...",
        "..kk.kkkkkk.kk..",
        ".cq.rrkkkkrr.qc.",
        "....ssssssss....",
        "...rrrrrrrrrr...",
        "..rrrrr..rrrrr..",
        "..ggg......ggg..",
    ],
    "up": [
        ".c....dddd....c.",
        "cac..gggggg..cac",
        ".a..kkkkkkkk..a.",
        ".aa.kkkkkkkk.aa.",
        "..a.kkkkkkkk.a..",
        "c.aakkkkkkkkaa.c",
        "ac.akkkkkkkka.ca",
        ".aa.kkkkkkkk.aa.",
        "..kkggggggggkk..",
        "...kkkkkkkkkk...",
        "..kk.kkkkkk.kk..",
        ".cq.rrkkkkrr.qc.",
        "....ssssssss....",
        "...rrrrrrrrrr...",
        "..rrrrr..rrrrr..",
        "..ggg......ggg..",
    ],
}, Palms(), ("k", "g", "k"), {
    "k": [(226, 150, 96), (178, 100, 56), (126, 66, 38), (78, 38, 22)],
    "r": [(255, 112, 96), (214, 48, 48), (146, 26, 36), (86, 14, 22)],
    "s": [(255, 224, 130), (252, 172, 44), (190, 108, 20), (116, 62, 12)], "g": GOLD,
    "d": [(90, 66, 56), (54, 38, 32), (36, 24, 20), (20, 12, 10)],
}, {"t": (120, 246, 255), "x": (255, 255, 255), "a": (255, 206, 74), "c": (255, 244, 176), "q": (255, 252, 226)}, GOLD, {"r": "main", "s": "accent"},
    legs=("r", "g"), head=9, arms=0, side=0, crowns={
    # the arms rise and fall by turns
    "down": {"one": ["......dddd....c.", ".c...gggggg..cac", "cac.kkkttkkk..a.", ".aa.kkkttkkk.aa.", "..a.kkkkkkkk.a.c", "..aak44kk44kaaca",
                     "c..akkkkkkkkaaa.", "aaa.kkkkkkkk.a.."],
             "two": [".c....dddd......", "cac..gggggg...c.", ".a..kkkttkkk.cac", ".aa.kkkttkkk.aa.", "c.a.kkkkkkkk.a..", "acaak44kk44kaa..",
                     ".aaakkkkkkkka..c", "..a.kkkkkkkk.aaa"]},
    "up": {"one": [".c....dddd......", "cac..gggggg...c.", ".a..kkkkkkkk.cac", ".aa.kkkkkkkk.aa.", "c.a.kkkkkkkk.a..", "acaakkkkkkkkaa..",
                   ".aaakkkkkkkka..c", "..a.kkkkkkkk.aaa"],
           "two": ["......dddd....c.", ".c...gggggg..cac", "cac.kkkkkkkk..a.", ".aa.kkkkkkkk.aa.", "..a.kkkkkkkk.a.c", "..aakkkkkkkkaaca",
                   "c..akkkkkkkkaaa.", "aaa.kkkkkkkk.a.."]},
    "right": {"one": [".....dddd..c....", ".c..gggggg.kc...", "cac.kkkkkktk....", ".aa.kkkkkktk....", "..a.kkkkkkkkac..", "..aakkk44k44aa..",
                      "c..akkkkkkkka...", "aaa.kkkkkkk....."],
              "two": [".c...dddd.......", "cac.gggggg.c....", ".a..kkkkkktkc...", ".aa.kkkkkktk....", "c.a.kkkkkkkk....", "acaakkk44k44....",
                      ".aaakkkkkkkk.c..", "..a.kkkkkkk.aaa."]}})
