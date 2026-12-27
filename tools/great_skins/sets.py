"""Four of the stock set skins drawn anew for tools/clear_set_skins.py, as nobody could tell what the
old ones were: the Lost Golem (Trickster), the Horrific Sorcerer (Sorcerer), the Parasitic Host
(Assassin) and the Crystal Kunoichi (Ninja). Each keeps its old colours and its idea. How they move
is pose.py's."""
from great_skins.pose import Frame, Great, turned

EMBER = [(255, 246, 170), (255, 190, 60), (246, 108, 30), (176, 44, 18)]
BONE = [(255, 252, 236), (232, 216, 188), (182, 158, 130), (114, 92, 78)]


# --- the Lost Golem --------------------------------------------------------------------------------
# Fired clay, horned, its head sunk between shoulders as wide as the frame, and two great burning
# fists. It fights with those.

class Fists:
    def hold(self, way):
        return []

    def wind(self, skin, way):
        # both hands' fire in the one fist over its head
        f = skin.braced(Frame(skin), way, "up", dy=1)
        parts = [(12, 0, "eeee"), (11, 1, "eeyee"), (11, 2, "eeeee"), (12, 3, "eeee"), (13, 4, "cc"), (13, 5, "cC"), (13, 6, "cC"), (12, 7, "ccC"), (12, 8, "cC")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the fist, and the fire it trails
        return skin.strike(way, ["o.eeee.", ".eeyyee", "eeyxxye", ".eeyyee", "o.eeee."],
                           {"e": EMBER[2], "y": EMBER[1], "x": EMBER[0], "o": EMBER[3]})


GOLEM = Great({
    "right": [
        "...c......c.....",
        "...cc....cc.....",
        "....ccccccc.....",
        "....cccccccc....",
        "....ccc44444....",
        "....ccc45444....",
        "....ccc44554....",
        "...ccccc444.....",
        "..cccccccccc....",
        "..ccccccc5cc....",
        "...cccccceee....",
        "....cccceeee....",
        "....ccccceee....",
        "....cccccc......",
        "....ccc.ccc.....",
        "....mmm.mmm.....",
    ],
    "down": [
        "...c........c...",
        "...cc......cc...",
        "....cccccccc....",
        "....cccccccc....",
        "....c444444c....",
        "....45444454....",
        "....44544544....",
        "ccc..444444..ccc",
        "cccccccccccccccc",
        "ccccccc55ccccccc",
        "cc..cc5555cc..cc",
        "eee.ccc55ccc.eee",
        "eee.cccccccc.eee",
        "....ccc..ccc....",
        "...cccc..cccc...",
        "...mmm....mmm...",
    ],
    "up": [
        "...c........c...",
        "...cc......cc...",
        "....cccccccc....",
        "....cccccccc....",
        "....cccccccc....",
        "....cccccccc....",
        "....cccccccc....",
        "ccc..cccccc..ccc",
        "ccccccc5cccccccc",
        "cccccccc5ccccccc",
        "cc..ccc55ccc..cc",
        "eee.cccccccc.eee",
        "eee.cccccccc.eee",
        "....ccc..ccc....",
        "...cccc..cccc...",
        "...mmm....mmm...",
    ],
}, Fists(), ("c", "c", "e"), {
    "c": [(236, 146, 92), (182, 92, 52), (124, 56, 36), (72, 28, 22)], "m": [(120, 66, 48), (82, 42, 34), (54, 26, 24), (30, 14, 14)],
    "e": EMBER, "g": EMBER,
}, {"4": (34, 12, 12), "5": (255, 214, 72), "y": (255, 240, 150)}, EMBER, {"c": "main", "e": "accent"}, legs=("c", "m"), head=7)


# --- the Horrific Sorcerer ---------------------------------------------------------------------------
# Not a man's head on that robe: a squid's, magenta, with bone horns, two slanting green eyes and a
# beard of tentacles. Its wand is a skull, and what burns in it is green.

class Skull:
    def hold(self, way):
        parts = [(13, 2, "fff"), (12, 3, "fffff"[:4]), (12, 4, "f5f5"), (13, 5, "fff"), (13, 6, "f.f"), (14, 7, "f")] + [(14, y, "F") for y in range(8, 14)] + [(13, 10, "hh")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # lifted, and lit
        f = skin.braced(Frame(skin), way, "up", dy=1)
        parts = [(13, 0, "5x5"), (12, 1, "5fff"), (12, 2, "ffff"), (12, 3, "f5f5"), (13, 4, "fff"), (14, 5, "F"), (13, 6, "hh"), (13, 7, "rR"), (12, 8, "rrR"), (12, 9, "rR"), (11, 0, "5")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the skull put out, green fire in its jaws
        return skin.strike(way, [".fff.g.", "ff5fgxg", "fffgxxx", "ff5fgxg", ".fff.g."],
                           {"f": BONE[1], "5": (30, 90, 30), "g": (108, 236, 60), "x": (232, 255, 190)})


SORCERER = Great({
    "right": [
        "...f............",
        "...ff.hhhh......",
        "....ffhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhh....",
        "...hhhhhh5hh....",
        "...hhhhhhh55....",
        "....hhhhhhhh....",
        "....rrhhhhhhh...",
        "....rrrhrhrh....",
        "....rrrhrhrh....",
        "....rrrrhrrh....",
        "....rrrrhrr.....",
        "....rrrrrrr.....",
        "...rrrrrrrrr....",
        "...ggggggggg....",
    ],
    "down": [
        "..f..........f..",
        "..ff..hhhh..ff..",
        "...ffhhhhhhff...",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...h55hhhh55h...",
        "...hh55hh55hh...",
        "...hhhhhhhhhh...",
        ".rrrhhhhhhhhrrr.",
        ".rrrhrhhrhrhrrr.",
        ".hh.hrhrrhrh.hh.",
        "....hrhrrhrr....",
        "....rrhrrrrr....",
        "....rrrrrrrr....",
        "...rrrrrrrrrr...",
        "...gggggggggg...",
    ],
    "up": [
        "..f..........f..",
        "..ff..hhhh..ff..",
        "...ffhhhhhhff...",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        ".rrrrrrrrrrrrrr.",
        ".rrrrrrrrrrrrrr.",
        ".hh.rrrrrrrr.hh.",
        "....rrrrrrrr....",
        "....rrrrrrrr....",
        "....rrrrrrrr....",
        "...rrrrrrrrrr...",
        "...gggggggggg...",
    ],
}, Skull(), ("r", "g", "h"), {
    "h": [(255, 134, 200), (222, 60, 148), (150, 30, 104), (84, 14, 64)], "r": [(112, 70, 120), (66, 36, 78), (42, 22, 54), (22, 10, 32)],
    "g": [(214, 255, 130), (120, 226, 60), (60, 150, 40), (28, 84, 28)], "f": BONE, "d": [(66, 36, 78), (42, 22, 54), (28, 14, 38), (16, 8, 24)],
}, {"5": (150, 255, 70), "x": (240, 255, 210)}, EMBER, {"r": "main", "g": "accent"}, head=8)


# --- the Parasitic Host --------------------------------------------------------------------------------
# A red hood with one yellow eye in it, a mouth full of teeth where the chest should be, and hands
# that are all claw.

class Claw:
    def hold(self, way):
        return [(10, 9, "ooooO"), (13, 10, "mm"), (12, 11, "mmmm"), (12, 12, "w.ww")] if way == "right" else []

    def wind(self, skin, way):
        # the claw drawn up over the hood, open
        f = skin.braced(Frame(skin), way, "up", dy=1)
        parts = [(11, 0, "w.w.w"), (11, 1, "w.w.w"), (11, 2, "mmmmm"), (12, 3, "mmmm"), (12, 4, "mmM"), (13, 5, "oO"), (13, 6, "oO"), (12, 7, "ooO"), (12, 8, "oO")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # three long nails out of it
        return skin.strike(way, ["mmmww..", "mm.....", "mmmmwwx", "mm.....", "mmmww.."],
                           {"m": (146, 190, 92), "w": BONE[1], "x": (255, 255, 255)})


HOST = Great({
    "right": [
        ".....oooo.......",
        "...ooooooo......",
        "...oooooooo.....",
        "...ooovvvvvo....",
        "...ooovvyyy.....",
        "...ooovvy44.....",
        "...ooovvyyy.....",
        "...oooovvvv.....",
        "...oooooooo.....",
        "...ooooxvxv.....",
        "...oooovvvv.....",
        "...oooovxvx.....",
        "...oooooooo.....",
        "....ooooooo.....",
        "....ooo.ooo.....",
        "....mmm.mmm.....",
    ],
    "down": [
        "......oooo......",
        "....oooooooo....",
        "...oooooooooo...",
        "...oovvvvvvoo...",
        "...ovvyyyyvvo...",
        "...ovyy44yyvo...",
        "...ovvyyyyvvo...",
        "...oovvvvvvoo...",
        "oooooooooooooooo",
        "oooooxvxxvxooooo",
        ".mm.ovvvvvvo.mm.",
        "mmm.oxvxxvxo.mmm",
        "wmw.oooooooo.wmw",
        "....oooooooo....",
        "....ooo..ooo....",
        "...mmm....mmm...",
    ],
    "up": [
        "......oooo......",
        "....oooooooo....",
        "...oooooooooo...",
        "...oooommoooo...",
        "...oooommoooo...",
        "...oooooooooo...",
        "...ooommmmooo...",
        "...oooommoooo...",
        "oooooooooooooooo",
        "ooooooommooooooo",
        ".mm.oommmmoo.mm.",
        "mmm.ooommooo.mmm",
        "wmw.oooooooo.wmw",
        "....oooooooo....",
        "....ooo..ooo....",
        "...mmm....mmm...",
    ],
}, Claw(), ("o", "o", "m"), {
    "o": [(255, 132, 74), (208, 62, 26), (142, 34, 22), (80, 14, 18)], "m": [(196, 226, 128), (128, 172, 80), (82, 118, 56), (46, 70, 38)],
    "w": BONE, "g": EMBER,
}, {"v": (46, 8, 18), "y": (255, 220, 60), "x": (255, 250, 232), "4": (40, 10, 10)}, EMBER, {"o": "main", "m": "accent"}, legs=("o", "m"), head=8)


# --- the Crystal Kunoichi --------------------------------------------------------------------------------
# A masked ninja in violet with crystal growing out of her hair, blue on one side and pink on the
# other, eyes that glow, and a blade of the same.

class Shard:
    def hold(self, way):
        parts = [(14, 0, "x"), (14, 1, "p"), (13, 2, "xp")] + [(13, y, "cp") for y in range(3, 9)] + [(12, 9, "vvvv"), (13, 10, "66"), (13, 11, "v"), (13, 12, "p")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # both hands at the shoulder, the blade back over her head
        f = skin.braced(Frame(skin), way, "up", dy=1)
        parts = [(3, 0, "x"), (4, 1, "xpp"), (6, 2, "ccpp"), (9, 3, "ccpp"), (12, 4, "cv"), (13, 5, "vv"), (13, 6, "66"), (13, 7, "nN"), (12, 8, "nN"), (12, 9, "nN")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the blade out, splinters off it
        return skin.strike(way, ["...p..p", "vccccc.", "vpppppx", "..c...c"],
                           {"v": (70, 48, 124), "c": (130, 218, 255), "p": (255, 130, 216), "x": (255, 255, 255)})


SCARF = {
    "right": (0, 6, ["....p", "..ppq", ".pqq.", "pqr..", "q...."]), "right-one": (0, 5, ["...pp", ".pppq", "pqqr.", "qr..."]),
    "right-cut": (0, 5, ["ppppp", "qqqqr", "r...."]), "up": (6, 8, ["pqqr", "pqqr", ".pqr", ".pq.", "..q."]),
}
KUNOICHI = Great({
    "right": [
        "..cc............",
        "..ccc.pp........",
        "...ccppnnnn.....",
        "....cpnnnnnn....",
        "....nnnn6666....",
        "....nnnn6646....",
        "....nnnn6645....",
        "....nnnvvvvv....",
        "....nnvvnn......",
        "....nnnnvv......",
        "....nnnnnn......",
        "....nnnnnn......",
        "....cccppp......",
        "....nnnnnnn.....",
        "....vvv.vvv.....",
        "...vvv...vvv....",
    ],
    "down": [
        "..cc........pp..",
        "..ccc......ppp..",
        "...ccnnnnnnpp...",
        "...nnnnnnnnnn...",
        "...nn666666nn...",
        "...n66466466n...",
        "...n65466456n...",
        "...nvvvvvvvvn...",
        ".nnnvvnnnnvvnnn.",
        ".nnnnnvvvvnnnnn.",
        ".66.nnnnnnnn.66.",
        "....nnnnnnnn....",
        "....ccccpppp....",
        "....nnnnnnnn....",
        "....vvv..vvv....",
        "...vvv....vvv...",
    ],
    "up": [
        "..pp........cc..",
        "..ppp......ccc..",
        "...ppnnnnnncc...",
        "...nnnnnnnnnn...",
        "...nnnnnnnnnn...",
        "...nnnnnnnnnn...",
        "...nnnnnnnnnn...",
        "...nnnnnnnnnn...",
        ".nnnnnnnnnnnnnn.",
        ".nnnnnnnnnnnnnn.",
        ".66.nnnnnnnn.66.",
        "....nnnnnnnn....",
        "....ppppcccc....",
        "....nnnnnnnn....",
        "....vvv..vvv....",
        "...vvv....vvv...",
    ],
}, Shard(), ("n", "v", "6"), {
    "n": [(164, 150, 246), (104, 86, 196), (70, 54, 142), (40, 28, 90)], "v": [(92, 78, 140), (50, 38, 88), (32, 24, 60), (18, 12, 36)],
    "c": [(232, 252, 255), (130, 218, 255), (70, 150, 232), (40, 84, 170)], "p": [(255, 222, 246), (255, 130, 216), (206, 70, 176), (132, 36, 122)],
}, {"6": (252, 208, 190), "5": (255, 60, 190), "x": (255, 255, 255)}, EMBER, {"n": "main", "c": "accent"}, loose=SCARF, fabric=("p", "c"),
    legs=("v", "v"), head=8)
