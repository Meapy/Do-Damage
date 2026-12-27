"""The Rosen Blade (Ninja), drawn anew for tools/clear_set_skins.py: a rose in black hair, a mask of
leaves, a red robe over black, and a long blade whose cut leaves petals. How it moves is pose.py's."""
from great_skins.pose import Frame, Great, turned


class Rosethorn:
    def hold(self, way):
        parts = [(14, 1, "x")] + [(14, y, "s") for y in range(2, 10)] + [(13, 10, "ggg"), (14, 11, "6"), (14, 12, "g"), (13, 11, "6")]
        return turned(parts) if way == "up" else parts

    def wind(self, skin, way):
        f = skin.braced(Frame(skin), way, "up", dy=1)
        # both hands at the shoulder, the blade lying back over the head
        parts = [(0, 1, "x"), (1, 2, "ss"), (3, 3, "sss"), (6, 4, "ssss"), (10, 5, "sss"), (13, 5, "g"), (13, 6, "gg"), (13, 7, "66"), (12, 8, "66"), (12, 9, "rR"),
                 (11, 10, "rR")]
        return f.draw(turned(parts) if way == "up" else parts)

    def blow(self, skin, way):
        # the blade out, a red cut along it and two petals
        return skin.strike(way, ["....R..", "..R....", "gsssssx", "...rrww", ".rrrw.."],
                           {"g": (62, 164, 66), "s": (222, 230, 244), "x": (255, 255, 255), "w": (255, 226, 232), "r": (232, 52, 84), "R": (255, 122, 140)})


TAIL = {
    "right": (0, 5, ["..pq", ".ppq", ".pqr", "ppq.", "pqr.", "pq.."]), "right-one": (0, 4, [".ppq", "pppq", "pqq.", "pq.."]),
    "right-two": (0, 6, ["..pq", ".ppq", ".pqr", ".pq.", ".p.."]), "right-cut": (0, 4, ["pppq", "ppqq", "p..."]),
    "up": (6, 7, ["pqqr", "pqqr", "pqqr", ".pqr", ".pq.", ".pq."]),
}
ROSEN = Great({
    "right": [
        ".......rr.......",
        "...kkkrrrr......",
        "..kkkkrrrRk.....",
        "..kkkkkgrkk.....",
        "..kkkk666666....",
        "..kkkk656656....",
        "..kkkkgggggg....",
        "...kkkggggg.....",
        "....rrrrbr......",
        "....rrrbrr......",
        "....rrbrrr......",
        "....gggggg......",
        "....rrrrrr......",
        "....rrrrrrr.....",
        "....bbb.bbb.....",
        "...bbb...bbb....",
    ],
    "down": [
        "...rr...........",
        "..rrrrkkkkk.....",
        "..rrrRkkkkkk....",
        "...rgkkkkkkkk...",
        "...k66666666k...",
        "...k65666656k...",
        "...kggggggggk...",
        "....gggggggg....",
        "..rrrrbrrbrrrr..",
        ".rrr.rbbbbr.rrr.",
        ".rr..rrbbrr..rr.",
        ".66.gggggggg.66.",
        "....rrrrrrrr....",
        "...rrrr..rrrr...",
        "....bbb..bbb....",
        "...bbb....bbb...",
    ],
    "up": [
        "...........rr...",
        ".....kkkkkrrrr..",
        "....kkkkkkrrrR..",
        "...kkkkkkkkgr...",
        "...kkkkkkkkkk...",
        "...kkkkkkkkkk...",
        "...kkkkkkkkkk...",
        "....kkkkkkkk....",
        "..rrrrrrrrrrrr..",
        ".rrr.rrrrrr.rrr.",
        ".rr..rrrrrr..rr.",
        ".66.gggggggg.66.",
        "....rrrrrrrr....",
        "...rrrr..rrrr...",
        "....bbb..bbb....",
        "...bbb....bbb...",
    ],
}, Rosethorn(), ("r", "g", "6"), {
    "k": [(104, 92, 132), (54, 46, 74), (32, 26, 48), (16, 12, 26)], "r": [(255, 122, 122), (226, 38, 56), (154, 18, 46), (88, 8, 30)],
    "g": [(150, 232, 116), (62, 164, 66), (32, 108, 48), (14, 60, 30)], "b": [(76, 66, 92), (40, 34, 52), (26, 20, 36), (12, 10, 20)],
    "s": [(255, 255, 255), (222, 230, 244), (160, 172, 200), (104, 114, 144)],
}, {"6": (176, 100, 64), "5": (255, 250, 230), "7": (255, 176, 190), "x": (255, 255, 255)}, [(255, 255, 255), (255, 176, 196), (232, 52, 84)],
    {"r": "main", "g": "accent"}, loose=TAIL, fabric=("k", "r"), legs=("r", "b"), head=8, arms=4)
