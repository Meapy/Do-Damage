"""The great skins of the stars and the air: the Star Cartographer (Adept), the Grand Maestro (Bard),
the Celestial Grandmaster (Monk) and the Apex Sovereign (Vaelith). How they move is pose.py's."""
from great_skins.pose import CELL, Frame, Great, turned

GOLD = [(255, 246, 176), (250, 206, 84), (190, 138, 42), (116, 82, 22)]
WHITE = [(255, 255, 255), (232, 238, 250), (178, 190, 220), (116, 128, 164)]
SHOES = [(110, 92, 96), (66, 54, 62), (42, 34, 42), (22, 18, 26)]


# --- the Star Cartographer (Adept) ----------------------------------------------------------------
# All hat and quill: a wide-brimmed midnight hat with one great gold star on it, a star chart held
# open before them, and a white plume taller than he is. A small compass star lights at its nib.

class Plume:
    """The great quill. It draws, and what it draws lights up."""

    def hold(self, way):
        parts = [(14, 0, "f"), (13, 1, "ff"), (13, 2, "fff"), (13, 3, "ffF"), (13, 4, "fff"), (13, 5, "ffF"), (13, 6, "ff"),
                 (14, 7, "d"), (14, 8, "d"), (14, 9, "d"), (14, 10, "d"), (13, 11, "22"), (14, 12, "d"), (14, 13, "c"), (14, 14, "x")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # held high at arm's length, its nib to the sky and the light already gathering there
        parts = [(14, 1, "x"), (14, 2, "c"), (14, 3, "d"), (13, 4, "22"), (13, 5, "22"), (13, 6, "fff"), (13, 7, "ffF"), (13, 8, "fff"), (13, 9, "ffF"), (13, 10, "fff"),
                 (14, 11, "fF"), (15, 12, "f"), (12, 12, "nn"), (12, 0, "q"), (15, 0, "c"), (13, 2, "q")]
        f = skin.braced(Frame(skin), way, "up", dy=1)
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the quill, and the little compass star it has just drawn
        return skin.strike(way, ["ff.....", "fff.w..", ".ffgwg.", "dddwwcc", "...gcg.", "....c.."],
                           {"f": WHITE[1], "d": (104, 70, 52), "w": (255, 255, 255), "c": (70, 176, 250), "g": GOLD[1]})


CARTOGRAPHER = Great({
    "right": [
        "................",
        "....nnnn........",
        "...nnnnnnn......",
        "..nn.nnngnn.....",
        "..n..nngxgnn....",
        ".....nnngnnn....",
        "....gggggggg....",
        ".nnnnnnnnnnnnn..",
        ".....3332332....",
        ".....2422422....",
        "......222222....",
        "....nnmmmmmmm...",
        "...nnnmssmrmm...",
        "...nn22srmmrm...",
        "...nnnnnnnnn....",
        "...gggggggggg...",
    ],
    "down": [
        "................",
        "......nnnn......",
        ".....nnnnnn.....",
        ".....nnggnn.....",
        "....nngxxgnn....",
        "....nnnggnnn....",
        "....gggggggg....",
        ".nnnnnnnnnnnnnn.",
        "....33333333....",
        "....24222242....",
        ".....222222.....",
        "..nmmmmmmmmmmn..",
        ".nnmssmmrmrmmnn.",
        ".22mssrmmmmrm22.",
        "...nnnnnnnnnn...",
        "..gggggggggggg..",
    ],
    "up": [
        "................",
        "......nnnn......",
        ".....nnnnnn.....",
        ".....nnnnnn.....",
        "....nnnnnnnn....",
        "....nnnnnnnn....",
        "....gggggggg....",
        ".nnnnnnnnnnnnnn.",
        "....dddddddd....",
        "....dddddddd....",
        ".....dddddd.....",
        "..nnnnnnnnnnnn..",
        ".nnnnnnggnnnnnn.",
        ".22nnngxxgnnn22.",
        "...nnnnggnnnn...",
        "..gggggggggggg..",
    ],
}, Plume(), ("n", "g", "2"), {
    "n": [(112, 136, 236), (56, 74, 180), (34, 44, 120), (18, 22, 66)],
    "g": GOLD, "f": WHITE, "d": [(150, 108, 78), (104, 70, 52), (68, 44, 36), (36, 24, 22)],
    # the chart: parchment
    "m": [(255, 248, 222), (240, 222, 178), (200, 174, 126), (144, 116, 78)],
}, {"x": (255, 255, 255), "s": (84, 176, 226), "r": (222, 54, 48), "c": (76, 196, 255), "q": (190, 240, 255)}, WHITE, {"n": "main", "g": "accent"},
    head=11, arms=3, crowns={
    # the point of the hat nods as he walks
    "right": {"one": ["................", "..nnnnnn........", ".nnnnnnnnn......", ".n...nnngnn....."],
              "two": ["................", "................", "...nnnnnnn......", ".nnnnnnngnn....."],
              "cut": ["................", ".nnnnn..........", "nn.nnnnnnn......", ".....nnngnn....."]},
    "down": {"one": ["................", ".......nnnn.....", ".....nnnnnn....."],
             "two": ["................", ".....nnnn.......", ".....nnnnnn....."]},
    "up": {"one": ["................", ".....nnnn.......", ".....nnnnnn....."],
           "two": ["................", ".......nnnn.....", ".....nnnnnn....."]}})


# --- the Grand Maestro (Bard) ----------------------------------------------------------------------
# A shock of white hair wider than his shoulders over a black tailcoat and a red bow tie, and a golden
# lyre-bow. He holds it out, and one gold note leaves it.

class Lyre:
    def lyre(self, x, y):
        return [(x, y, "p...p"), (x, y + 1, "pyyyp"), (x, y + 2, "pyyyp"), (x, y + 3, "pyyyp"), (x + 1, y + 4, "ppp"), (x + 2, y + 5, "p")]

    def hold(self, way):
        x = 13
        parts = [(x, 4, "p.p"), (x, 5, "pyp"), (x, 6, "pyp"), (x, 7, "pyp"), (x, 8, "ppp"), (x + 1, 9, "p"), (x, 10, "22"), (x + 1, 11, "p")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        f = skin.braced(Frame(skin), way, "up", dy=1)
        parts = self.lyre(11, 0) + [(13, 6, "22"), (13, 7, "cc"), (12, 8, "ccC"), (12, 9, "cC"), (10, 1, "o"), (9, 0, "x")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the lyre held out, and one gold note off it
        return skin.strike(way, ["pp", "yyp", "yyp", "yyp", "pp"], {"p": GOLD[1], "y": (180, 226, 255), "f": GOLD[0], "g": GOLD[1], "G": GOLD[2]},
                           [".ff", ".g.", ".g.", "gg.", "gG."], at=5)


TAILS = {
    "right": (0, 9, ["....p", "..ppq", "..pqq", ".ppqr", ".pqr.", "Opq..", "O...."]),
    "right-one": (0, 8, ["....p", "..ppq", "pppqr", "ppqr.", "Oqr..", "O...."]),
    "right-two": (0, 9, ["....p", "..ppq", "..pqq", ".ppqr", ".pqr.", ".Oq.."]),
    "right-up": (0, 9, ["....p", "..ppq", "..pqq", ".ppqr", ".pqr.", "Opq..", "O...."]),
    "right-cut": (0, 8, ["...pp", "ppppq", "Opqqr", "O.qr."]),
    "down": (0, 12, ["..p..........r..", "..pq........qr..", ".Opq........qrO."]),
    "up": (3, 9, ["pppqqqqqrr", "ppqqqqqqrr", "pqqqqqqqqr", "pqqqrrqqqr", "pqqr..qqqr", "Opq....qrO"]),
}
MAESTRO = Great({
    "right": [
        "................",
        "...hhhhhhh......",
        "..hhhhhhhhhh....",
        ".hhhhhhhhhhh....",
        ".hhhhhhh2222....",
        "hhhhhhh242242...",
        ".hhhhhh242242...",
        "..hh.h.2222.....",
        "....pccfrrr.....",
        "....cccffff.....",
        "....ccccffp.....",
        "....ccccfff.....",
        "....pcccccc.....",
        "....dddddd......",
        "....dd..dd......",
        "...ddd..ddd.....",
    ],
    "down": [
        "................",
        "....hhhhhhhh....",
        "..hhhhhhhhhhhh..",
        ".hhhhhhhhhhhhhh.",
        ".hhhh222222hhhh.",
        "hhhh24222242hhhh",
        ".hhh24222242hhh.",
        "..h..222222..h..",
        ".pppcrrffrrcppp.",
        ".ccccffffffcccc.",
        ".cc.ccffffcc.cc.",
        ".22.cccffccc.22.",
        "....pcccpccp....",
        "....dddddddd....",
        "....ddd..ddd....",
        "...ddd....ddd...",
    ],
    "up": [
        "................",
        "....hhhhhhhh....",
        "..hhhhhhhhhhhh..",
        ".hhhhhhhhhhhhhh.",
        ".hhhhhhhhhhhhhh.",
        "hhhhhhhhhhhhhhhh",
        ".hhhhhhhhhhhhhh.",
        "..hhhhhhhhhhhh..",
        ".ppphhhhhhhhppp.",
        ".cccccccccccccc.",
        ".cc.cccccccc.cc.",
        ".22.cccccccc.22.",
        "....cccccccc....",
        "....dddddddd....",
        "....ddd..ddd....",
        "...ddd....ddd...",
    ],
}, Lyre(), ("c", "p", "2"), {
    "c": [(104, 100, 146), (50, 48, 84), (32, 30, 58), (16, 14, 32)],
    "p": GOLD, "f": WHITE,
    "h": [(255, 255, 255), (232, 236, 246), (184, 192, 214), (128, 136, 164)],
    "d": SHOES,
}, {"x": (255, 255, 255), "r": (226, 44, 60), "o": (255, 236, 150), "y": (180, 226, 255)}, WHITE, {"c": "main", "p": "accent"},
    loose=TAILS, fabric=("c", "p"), legs=("d", "d"), head=8, crowns={
    # his hair flies back as he strikes
    "right": {"cut": ["................", "..hhhhhhhh......", ".hhhhhhhhhhh....", "hhhhhhhhhhhh....", "h.hhhhhh2222....", ".hhhhhh242242..."],
              "up": ["....hhhhhh......", "...hhhhhhhhh...."]}})


# --- the Celestial Grandmaster (Monk) ----------------------------------------------------------------
# A small bald old master who doesn't walk: he sits cross-legged on a cloud and it carries him, his
# white beard down to his lap. One hand comes out of its sleeve with a breath of light.

class Breath:
    """No weapon: an open hand, and a wave of breath off it."""

    def hold(self, way):
        return []

    def wind(self, skin, way):
        # both hands gathered round a light: from behind, only its glow past him
        x = 11 if way == "right" else 6
        if way == "up":
            return skin.braced(Frame(skin).draw([(1, 8, "c" + "q" * 12 + "c"), (0, 9, "c" + "q" * 14 + "c"), (0, 10, "q" * 16), (0, 11, "c" + "q" * 14 + "c")]), way, "up")
        f = skin.braced(Frame(skin), way, "up")
        return f.draw([(x - 1, 8, "cqqc"), (x - 1, 9, "qxxq"), (x - 1, 10, "qxxq"), (x - 1, 11, "cqqc"), (x - 2, 10, "2"), (x + 3, 10, "2"),
                       (x - 3, 11, "w22"), (x + 2, 11, "22w")])

    def blow(self, skin, way):
        # a wave of breath off the open hand
        return skin.strike(way, ["..wy...", "...wyc.", "....wyc", "....wyc", "....wyc", "...wyc.", "..wy..."],
                           {"w": (255, 255, 255), "y": (255, 226, 120), "c": (120, 208, 255)})


class Floating(Great):
    """The cloud under him drifts where another skin's legs step, and he rises and sinks on it."""

    def walk(self, way):
        out = []
        for pose, dy in (("stand", 0), ("one", 1), ("two", -1)):
            f = Frame(self)
            legs = Frame(self)
            self.feet(legs, way, pose, None) if pose != "stand" else legs.lay(self.body(way), box=(0, 13, CELL, CELL))
            f.lay(legs.img, dy=min(0, dy))
            out.append(self.figure(f, way, pose, dy=dy))
        return out


GRANDMASTER = Floating({
    "right": [
        "................",
        ".....112222.....",
        "....11222222....",
        "....12222222....",
        "....2222hhhhh...",
        "....22222hhh....",
        "....2222255h....",
        ".....222hhhh....",
        "....wwwhhhhh....",
        "...wwwwwhhhh....",
        "...wwwwwwhhh....",
        "...sssssswhh....",
        "..wwwwwwwwhwww..",
        "aawwwwwwwwwwwwaa",
        "aaaaaaaaaaaaaaaa",
        ".aaaaa..aaaaaa..",
    ],
    "down": [
        "................",
        ".....112222.....",
        "....11222222....",
        "....12222222....",
        "..hhhh2222hhhh..",
        "..h.hh2222hh.h..",
        "..h.25522552.h..",
        "..h.2hhhhhh2.h..",
        "...wwhhhhhhww...",
        "..wwwwhhhhwwww..",
        ".wwwwwhhhhwwwww.",
        ".ggwsssshssswgg.",
        ".22wwwwhhwwww22.",
        "aawwwwwwwwwwwwaa",
        "aaaaaaaaaaaaaaaa",
        ".aaaaa..aaaaaa..",
    ],
    "up": [
        "................",
        ".....112222.....",
        "....11222222....",
        "....12222222....",
        "....22222222....",
        "...h22222222h...",
        "...hh222222hh...",
        ".....hhhhhh.....",
        "...wwwwwwwwww...",
        "..wwwwwggwwwww..",
        ".wwwwwgxxgwwwww.",
        ".wwwsssssssswww.",
        ".wwwwwwwwwwwwww.",
        "aawwwwwwwwwwwwaa",
        "aaaaaaaaaaaaaaaa",
        ".aaaaa..aaaaaa..",
    ],
}, Breath(), ("w", "g", "2"), {
    "w": [(206, 150, 250), (146, 84, 214), (96, 50, 156), (52, 26, 92)],
    "g": GOLD, "s": [(170, 232, 255), (84, 182, 244), (40, 120, 200), (20, 70, 132)],
    "h": [(255, 255, 255), (240, 242, 250), (196, 202, 220), (136, 142, 168)],
    "a": [(255, 255, 255), (220, 240, 255), (158, 204, 246), (104, 150, 212)],
    "d": SHOES,
}, {"x": (255, 255, 255), "5": (70, 200, 255), "c": (255, 220, 120), "q": (255, 250, 220)}, WHITE, {"w": "main", "s": "accent"}, head=8, arms=0,
    steps={way: [["aawwwwwwwwwwwwaa", "aaaaaaaaaaaaaaa.", "..aaaaa...aaaa.."], ["aawwwwwwwwwwwwaa", ".aaaaaaaaaaaaaaa", "..aaaa...aaaaa.."],
                 ["aawwwwwwwwwwwwaa", "aaaaaaaaaaaaaaaa", ".aaaaaa..aaaaaa."]] for way in ("right", "down", "up")})


# --- the Apex Sovereign (Vaelith) --------------------------------------------------------------------
# Wings first: white, edged in gold, burning at the tips, as wide as the frame, and they beat as she
# walks. A star-pointed crown, long gold hair, a violet skirt. Her lance's head lights as it goes out.

class Lance:
    def hold(self, way):
        parts = [(14, 0, "x"), (14, 1, "o"), (13, 2, "ppp"), (14, 3, "p")] + [(14, y, "p") for y in range(4, 14)] + [(13, 9, "22")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # drawn back level under the chin; from behind she's in front of it
        parts = [(1, 9, "p" * 11), (12, 8, "p"), (12, 9, "po"), (12, 10, "p"), (14, 9, "xx")]
        if way == "up":
            return skin.braced(Frame(skin).draw(turned(parts)), way, "up", dy=1)
        return skin.braced(Frame(skin), way, "up", dy=1).draw(parts + [(5, 10, "aa"), (6, 9, "22")])

    def blow(self, skin, way):
        # the lance's head, alight
        return skin.strike(way, ["..p....", "..pyy..", "ppxwwww", "..pyy..", "..p...."],
                           {"p": GOLD[1], "x": GOLD[0], "y": (255, 176, 84), "w": (255, 255, 255)})


WINGS = {
    "right": (0, 2, ["f.....", "yG....", "ppG...", "ppqG..", "fpqqG.", "yppqqG", ".ppqqG", "..pqqG", "...pqG", "....pG"]),
    "right-one": (0, 0, ["f.....", "yG....", "ppG...", "pppG..", "fpqqG.", "yppqqG", "fppqqG", "yppqqG", ".ppqqG", "...pqG", "....pG"]),
    "right-two": (0, 5, ["...GG.", "..pqqG", ".ppqqG", "pppqqG", "fppqqG", "yppqG.", ".fppqG", ".yppG.", "..f..."]),
    "right-up": (0, 0, ["ff....", "ypG...", "pppG..", "pppqG.", "fppqqG", "yppqqG", "fppqqG", "yppqqG", ".ppqqG", "...pqG"]),
    "right-cut": (0, 4, [".ffpGG", "yyppqG", "ppppqG", "ffppqG", "yypqqG", "..ppqG", "....qG"]),
    "down": (0, 1, ["ff............ff", "yppG........Gqqy", "pppqG......Gqqrr", "fppqG......Gqqrf", "yppqqG....Gqqqry", "fppqqG....Gqqrrf",
                    "yppqqG....Gqqrry", ".fppqG....Gqqrf.", ".yppqG....Gqqry.", "..ppqG....Gqrr..", "...pqG....Gqr..."]),
    "down-one": (0, 0, ["f..............f", "yG............Gy", "ppG..........Gqq", "pppG........Gqqr", "fpqqG......Gqqrf", "yppqG......Gqrry",
                        "fppqG......Gqqrf", "yppqq......qqrry", ".pppG......Gqrr.", "..ppG......Gqr..", "....G......G...."]),
    "down-two": (0, 5, ["...GG......GG...", "..ppqG....Gqqr..", ".pppqG....Gqqrr.", "ppppqG....Gqqrrr", "fpppG......Gqrrf", "yfppG......Gqrfy",
                        ".yfpG......Grfy.", "..yf........fy.."]),
    "down-up": (0, 0, ["ff............ff", "ypG..........Gqy", "pppG........Gqqr", "pppqG......Gqqrr", "fppqG......Gqqrf", "yppqG......Gqqry",
                       "fppqG......Gqqrf", "yppqG......Gqqry", ".pppG......Gqrr.", "...pG......Gr..."]),
    "up": (0, 2, ["f..............f", "yG............Gy", "ppG..........Gqq", "pppG........Gqqr", "fppqG......Gqqrf", "yppqqG....Gqqrry",
                  ".pppqqG..Gqqqrr.", ".pppqqqGGqqqqrr.", "..ppqqqGGqqqrr..", "...ppqG..Gqrr...", "....pG....Gr...."]),
    "up-one": (0, 0, ["f..............f", "yG............Gy", "ppG..........Gqq", "pppG........Gqqr", "fppqG......Gqqrf", "yppqqG....Gqqrry",
                      "fppqqqG..Gqqqqrf", "ypppqqGGGGqqqrry", ".pppqqqGGqqqqrr.", "..pppqqGGqqqrr..", "....ppG..Gqr...."]),
    "up-two": (0, 5, ["....GG....GG....", "..pppqG..Gqqrr..", ".pppqqqGGqqqqrr.", "ppppqqqGGqqqqrrr", "fpppqqG..Gqqqrrf", "yfppqG....Gqqrfy",
                      ".yfpG......Grfy.", "..yf........fy.."]),
    "up-up": (0, 0, ["ff............ff", "ypG..........Gqy", "pppG........Gqqr", "pppqG......Gqqrr", "fppqqG....Gqqqrf", "yppqqG....Gqqqry",
                     "fppqqqG..Gqqqqrf", "yppqqqGGGGqqqqry", ".pppqqqGGqqqqrr.", "...pppG..Gqrr..."]),
}
SOVEREIGN = Great({
    "right": [
        "......o.oo.o....",
        "......oppppo....",
        ".....hhhhhhh....",
        "....hhh22222....",
        "....hhh242242...",
        "....hhh242242...",
        "....hhh22222....",
        "....hhhp22p.....",
        "....hhaaaaa.....",
        ".....haaaaa.....",
        "......aaaaa.....",
        "......ppppp.....",
        ".....cccccc.....",
        ".....cccccc.....",
        "....cccccccc....",
        "....ggggggggg...",
    ],
    "down": [
        "....o..oo..o....",
        "....opppppoo....",
        "....hhhhhhhh....",
        "....h222222h....",
        "....h242242h....",
        "....h242242h....",
        "....h222222h....",
        "....hhp22phh....",
        "....haaaaaah....",
        "....2aaaaaa2....",
        "....2.aaaa.2....",
        ".....pppppp.....",
        ".....cccccc.....",
        "....cccccccc....",
        "....cccccccc....",
        "...gggggggggg...",
    ],
    "up": [
        "....o..oo..o....",
        "....oppppppo....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        ".....hhhhhh.....",
        "......hhhh......",
        ".....pppppp.....",
        ".....cccccc.....",
        "....cccccccc....",
        "....cccccccc....",
        "...gggggggggg...",
    ],
}, Lance(), ("a", "p", "2"), {
    "p": [(255, 244, 168), (246, 198, 66), (184, 134, 36), (112, 76, 20)],
    "a": [(255, 255, 255), (222, 226, 240), (168, 176, 206), (106, 112, 144)],
    "c": [(186, 138, 255), (130, 72, 230), (84, 44, 168), (46, 22, 102)],
    "g": GOLD,
    "h": [(250, 178, 84), (222, 134, 50), (166, 88, 34), (108, 52, 24)],
    "w": [(255, 255, 255), (238, 242, 255), (194, 206, 238), (140, 152, 196)], "d": SHOES,
}, {"o": (255, 244, 190), "x": (255, 255, 255)}, WHITE, {"c": "main", "p": "accent"},
    loose=WINGS, fabric=("w", "p"), more={"f": (255, 140, 52), "y": (255, 206, 96)}, head=8, arms=0)
