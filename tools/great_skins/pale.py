"""The great skin of the grave: the Soulreaver (Palemaster). How it moves is pose.py's."""
from great_skins.pose import Frame, Great, turned

# A dead tyrant in a black hood and a crimson robe edged in gold, open on nothing. A great hand of
# bone clutches the hood from behind, its fingers standing up for a crown; bone on the shoulders, a
# jaw under two burning eyes, a fire of souls where the robe opens, and a staff that ends in a claw closed on a
# soul. The claw opens when it strikes.
SOUL = [(236, 255, 246), (140, 255, 206), (52, 214, 160), (20, 132, 112)]
BONE = [(255, 252, 232), (232, 220, 184), (176, 156, 122), (106, 88, 74)]
GOLD = [(255, 240, 150), (246, 196, 60), (182, 130, 34), (108, 72, 20)]


class Claw:
    def hold(self, way):
        parts = [(12, 0, "w.yw"), (11, 1, "vwyyw"), (11, 2, "vyxyv"), (11, 3, "wzyzw"), (12, 4, "www"), (13, 5, "f")] + [(13, y, "t") for y in range(6, 15)]
        parts += [(13, 11, "vv"), (13, 12, "vw")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        # held high, the claw open and the soul blazing up out of it
        parts = [(10, 0, "v...yv"), (10, 1, "v.yyxv"), (10, 2, "wyyxyw"), (11, 3, "wzyzw"), (12, 4, "www"), (13, 5, "f"), (13, 6, "vv"), (13, 7, "vv"), (12, 8, "rrR"),
                 (13, 9, "t"), (13, 10, "t"), (11, 9, "rR"), (13, 11, "t"), (13, 12, "t")]
        f = skin.braced(Frame(skin), way, "up", dy=1)
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the claw flung open round the soul
        return skin.strike(way, ["...vvv.", "..vvkkv", ".wkzyk.", "ttwyxxy", ".wkzyk.", "..vvkkv", "...vvv."],
                           {"t": (122, 84, 70), "v": BONE[0], "w": BONE[2], "y": SOUL[1], "z": SOUL[2], "k": (16, 10, 24), "x": (255, 255, 255)})


CAPE = {
    "right": (0, 10, ["...pp", "..ppq", ".ppqr", ".pqrr", "pqqrs", "p.q.s"]), "right-one": (0, 9, ["...pp", "..ppq", "pppqr", "pqqrr", "pq.rs", "..q.."]),
    "right-two": (0, 10, ["...pp", "...pq", "..pqr", ".pqqr", ".pqrs", ".q.r."]), "right-cut": (0, 9, ["..ppp", ".pppq", "ppqqr", "pqrrs", "q..r."]),
}
SOULREAVER = Great({
    "right": [
        "....b..b........",
        "..b.b..b.b......",
        "..bbbhhbbb......",
        "..hbhhhhhbh.....",
        "..hhhhhh999.....",
        "..hhhhh99999....",
        "..hhhh9o9999....",
        "..hhhh9ooo9o....",
        "..hhhhh55555....",
        "...hhhh59595....",
        ".bbbrhhhgg......",
        ".bbbrrrrrg......",
        "..b5rrrrrg9.....",
        "...rrrrrrrg9....",
        "..rrrRrrrg9z....",
        ".rrr.rRrrg9yy...",
    ],
    "down": [
        "......b..b......",
        "....b.b..b.b....",
        "....bbbhhbbb....",
        "....hbhhhhbh....",
        "...hhh9999hhh...",
        "...hh999999hh...",
        "...h9o9999o9h...",
        "...h9oo99oo9h...",
        "...hh555555hh...",
        "....h595595h....",
        ".bbrgghhhhggrbb.",
        "bbrrrrggggrrrrbb",
        ".55rrrg99grrr55.",
        "..rrrrg99grrrr..",
        ".rrRrg9zz9grRrr.",
        ".rr.rg9yy9gr.rr.",
    ],
    "up": [
        "......b..b......",
        "....b.b..b.b....",
        "....bBbBbBbb....",
        "....bBbBbBbb....",
        "...hbbbbbbbbh...",
        "...hhbbbbbBhh...",
        "...hhhbbbBhhh...",
        "...hhhgggghhh...",
        "...hhhhzzhhhh...",
        "....hhhyyhhh....",
        ".bbrgghhhhggrbb.",
        "bbrrrrggggrrrrbb",
        ".55rRrrrrrrRr55.",
        "..rrRrrRRrrRrr..",
        ".rrrRrrRRrrRrrr.",
        ".gg.ggg..ggg.gg.",
    ],
}, Claw(), ("r", "g", "5"), {
    "h": [(98, 88, 124), (54, 46, 76), (34, 28, 50), (18, 14, 30)],
    "r": [(240, 62, 78), (176, 24, 48), (116, 12, 38), (64, 6, 26)],
    "g": GOLD, "b": BONE, "d": [(54, 46, 76), (34, 28, 50), (22, 18, 34), (12, 10, 20)],
}, {"9": (16, 10, 24), "5": (244, 236, 210), "6": (190, 176, 146), "o": (90, 255, 190), "x": (255, 255, 255), "y": SOUL[1], "z": SOUL[2],
    "v": BONE[0], "w": BONE[2], "t": (122, 84, 70), "f": GOLD[1]}, SOUL, {"r": "main", "g": "accent"},
    loose=CAPE, fabric=("r", "g"), head=10)
