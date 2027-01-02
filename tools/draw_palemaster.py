"""Draws the Palemaster: their own 8 by 8 sprite, their skins sold at the Armoire (four 8 by 8 at 200
gold, one 16 by 16 at 800), each with the dye mask that lets cloth and dyes colour it, and the
grafts' icons (the pale hand sewn on in place of their own: tier 0 to 8, then the three untiered).

    python tools/draw_palemaster.py [--preview <png>]

Every figure is its own drawing, not a recolour:

  Palemaster        a crimson hood and robe to the ground, a corpse's face with a thin white beard, one
                    hand far too large and far too pale, a staff that ends in a small one
  Plague Physician  a black hat and a long beak of a mask with green glass eyes, a dusk-grey robe with a
                    red sash, a cane with a vial of something green
  The Pale Bride    a crown of roses on a lilac veil down to the ground, violet hair, a white gown, a
                    long-stemmed rose
  Old Gravedigger   a mossy cap, a grey beard, a brown robe, a lantern, the great pale hand, a shovel
  Moonmoth Priest   feathered antennae, tall black eyes, a ruff of fur, a hood and a robe of moon-green
                    wings with an eye on each, a staff with a moon on it
  The Soulreaver    (16 by 16) a dead tyrant in black and crimson: two burning eyes over a jaw of bone, a
                    great dead hand clutching the hood, its fingers for a crown, a fire of souls where
                    the robe opens, a staff that is a claw closed on a soul

The skins' effects (the Rust client's auras.rs, by their `<SkinLook>`): the Physician's green fumes,
the Bride's falling petals, the Gravedigger's pool of lantern light, the Moonmoth's silver dust, and
the Soulreaver's souls, circling it and rising out of the ground.

The 8 by 8 figures are painted and move as the King's and the Sharklord's do (tools/draw_king.py,
tools/draw_sharklord.py); the 16 by 16 is in tools/great_skins/pale.py.
Dyes: a figure's `mask` says which letters (8 by 8) or materials (16 by 16) are cloth: red the
main dye, green the accent.

Outputs (generated, don't edit):
- the Palemaster's block (index 25) in the client's doomed/images/players.png and playersMask.png;
- PalemasterSkins8x8.png, PalemasterSkins16x16.png and their masks, and PalemasterGrafts16x16.png, in
  the client's custom/images, listed in assets/manifest.json
  ("palemasterSkins8", "palemasterSkins16", "palemasterGrafts16x16");
- PalemasterSkins.xml in assets/xml/custom (listed in assets/manifest.json).
Type codes 0xE2B0 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue, and the
icons large.
"""
import math
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_druid as druid  # noqa: E402
import draw_monk as monk  # noqa: E402
import draw_pass_skins as passkins  # noqa: E402
import draw_sharklord as shark  # noqa: E402
from great_skins import pose  # noqa: E402
from great_skins.pale import SOULREAVER  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "assets")
IMAGES = os.path.join(ASSETS, "custom", "images")
PLAYERS = os.path.join(ASSETS, "doomed", "images", "players.png")
PLAYERS_MASK = os.path.join(ASSETS, "doomed", "images", "playersMask.png")
PALEMASTER_INDEX = 25
OUT_8 = os.path.join(IMAGES, "PalemasterSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "PalemasterSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "PalemasterSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "PalemasterSkinsMask16x16.png")
OUT_ICONS = os.path.join(IMAGES, "PalemasterGrafts16x16.png")
OUT_XML = os.path.join(ROOT, "assets", "xml", "custom", "PalemasterSkins.xml")
PALEMASTER = 0xD24C
FIRST_TYPE = 0xE2B0


# --- the 8 by 8 figures ---------------------------------------------------------------------------
# Laid out as the classes' own sprites are (players.png). `p` is the grafted hand, which holds the
# staff too; a great hand is a block of `p` and `q`, two by two, at the free side.

GOWN = {"right": ["........", "........"], "down": ["........"] * 3, "up": ["........"] * 3}


def staff(tip, rod, wide=None):
    """A staff with `tip` (its top two pixels, from the top) held in the grafted hand; thrust out it
    shows `wide`, the crown's own shape: (along, across, letter)."""
    out = shark.staff(head=tip[1], rod=rod, hand="p", top=tip[0])
    if wide:
        out["right"]["strike"] = [(6, 4, "p"), (7, 4, rod), (8, 4, rod)] + [(9 + a, 4 + b, c) for a, b, c in wide]
        out["down"]["strike"] = [(6, 4, "p")] + [(6 - b, 5 + a, c) for a, b, c in wide]
        out["up"]["strike"] = [(1, 4, "p"), (1, 3, rod)] + [(1 + b, 2 - a, c) for a, b, c in wide if 2 - a >= 0 and 1 + b >= 0]
    return out


def figure(*args, **kw):
    """A robed figure: striking to the right its whole hem leans into the blow, where the others put a
    foot forward."""
    fig = shark.figure(*args, **kw)
    hem = fig["right"]["legs"][0]
    fig["right"]["poses"][4]["legs"] = hem
    fig["right"]["poses"][5]["legs"] = "." + hem[:7]
    return fig


def great_hand(fig):
    """The great hand swinging as he walks and lifted as he strikes, a row at a time."""
    for way in ("right", "down", "up"):
        for frame, dy in ((1, -1), (2, 1), (4, 1), (5, -1)):
            p = fig[way].get("poses", {}).get(frame)
            if not p:
                continue
            rows = [list(r) for r in p["body"]]
            cells = [(x, y, rows[y][x]) for y in range(3, 7) for x in ((6, 7) if way == "up" else (0, 1)) if rows[y][x] in "pq"]
            for x, y, _ in cells:
                rows[y][x] = "."
            for x, y, c in cells:
                if 0 <= y + dy < 7:
                    rows[y + dy][x] = c
            p["body"] = ["".join(r) for r in rows]
    return fig


HAND = {"p": 0xD8FFE8, "q": 0x8CD8B4}

# robes to the ground, for all of them: the hem sways where the others' feet step
HEM = {"right": [".RrrRr..", "..RrrRr."], "down": [".RrRrR..", ".rRrRr..", "..RrRrR."], "up": ["..RrRrR.", "..rRrRr.", ".RrRrR.."]}
FOLDS = {"right": [".rRrRr..", "..RrRrr."], "down": [".rRrRr..", ".rRrRrr.", "rrRrRr.."], "up": ["..rRrRr.", ".rrRrRr.", "..rRrRrr"]}

PALEMASTER_LOOK = great_hand(figure(
    "Palemaster", None,
    dict(HAND, h=0xFFFFFF, H=0xC8C4CC, a=0xD4DCCC, A=0x98A898, r=0xA81830, R=0x6C0C20, k=0x2C2030, d=0x7C5C4C, c=0xF4F0E6),
    {"r": ("main", 1), "R": ("main", 2), "k": ("accent", 2)},
    ["..rrrr..",
     ".Rrrrrr.",
     "RRragag.",
     "RrrAaaa.",
     "pprrhh..",
     "pqrkhk..",
     ".RrRhr.."],
    ["..rrr...",
     ".rrrrr..",
     "RrgagrR.",
     "RrAaArR.",
     "pprhrrr.",
     "pqkhkr..",
     ".RrhrR.."],
    ["...rrr..",
     "..rrrrr.",
     ".RrrrrrR",
     ".RrrRrrR",
     ".rrrRrpp",
     "..krRkqp",
     "..RrrrR."],
    weapon=staff("pc", "d", [(0, 0, "c"), (1, -1, "p"), (1, 0, "p"), (1, 1, "p"), (2, -1, "p"), (2, 1, "p")]),
    legs=HEM,
))

PHYSICIAN = figure(
    "Plague Physician", "plague",
    dict(HAND, k=0x3A3448, K=0x242030, m=0xB02840, b=0xF4E8CC, B=0xC8A46C, e=0x30E070, r=0x5A5470, R=0x3A3450, d=0x8C6440, c=0x70FF8C, C=0x30B050),
    {"r": ("main", 1), "R": ("main", 2), "m": ("accent", 1)},
    ["..kkkk..",
     "..mmmm..",
     "kkkkkkk.",
     ".Rbebbb.",
     "rrbbBBB.",
     "p.mmm.B.",
     ".rRrRr.."],
    ["..kkk...",
     "..mmm...",
     "kkkkkkk.",
     ".bebeb..",
     "rrbBbrr.",
     "p.mBm...",
     ".rRrRr.."],
    ["...kkk..",
     "...mmm..",
     ".kkkkkkk",
     "..RRRRR.",
     ".rrrrrrr",
     "...mmm.p",
     "..rRrRr."],
    weapon=staff("cC", "d", [(0, 0, "d"), (1, -1, "C"), (1, 0, "c"), (1, 1, "C"), (2, 0, "c")]),
    legs=FOLDS,
)

BRIDE = figure(
    "The Pale Bride", "bride",
    dict(HAND, o=0xD02048, O=0x8C1034, v=0xBCC8F8, V=0x8494D8, a=0xF6DCD8, w=0xFFFFFF, W=0xCCD0E4, k=0x7C4CA4, l=0xACB8DC, d=0x4C6044),
    {"v": ("main", 1), "V": ("main", 2), "o": ("accent", 1), "O": ("accent", 2)},
    [".o.O.o..",
     ".vvvvvv.",
     "vvkkgag.",
     "vVkkaaa.",
     "vVkwow..",
     "vVpwww..",
     "vVwWwWw."],
    [".o.O.o..",
     ".vvvvv..",
     "vkgagkv.",
     "vkaaakv.",
     "vVwowVv.",
     "pVwwwV..",
     "VwWwWwV."],
    ["..o.O.o.",
     "..vvvvv.",
     ".vvvvvvv",
     ".vVvvvVv",
     ".vVvVvVv",
     "..VvVvVp",
     ".vVvVvVv"],
    weapon=staff("oO", "d", [(0, 0, "d"), (1, -1, "o"), (1, 0, "O"), (1, 1, "o"), (2, 0, "o")]),
    legs={"right": ["vVwWwWw.", ".vVWwWw."], "down": ["vwWwWwv.", ".vWwWwv.", "vwWwWv.."], "up": [".vVvVvVv", "..VvVvVv", ".vVvVvV."]},
)

GRAVEDIGGER = great_hand(figure(
    "Old Gravedigger", "gravedigger",
    dict(HAND, t=0x7C9048, T=0x54642C, s=0xFFC97A, n=0xDCD8D0, N=0xA4A09C, r=0x9C6840, R=0x6C4428, o=0xFFE070, O=0xE89828, d=0x7C5430, c=0xE4ECF4, C=0x98A4B4),
    {"r": ("main", 1), "R": ("main", 2), "t": ("accent", 1), "T": ("accent", 2)},
    ["..tttt..",
     ".tttttt.",
     "TTssgsg.",
     ".TnnsnN.",
     "pprnnn..",
     "pqrrnoO.",
     ".rRrRr.."],
    ["..ttt...",
     ".ttttt..",
     "TsgsgsT.",
     ".nnsnn..",
     "ppnnnrr.",
     "pqrnroO.",
     ".rRrRr.."],
    ["...ttt..",
     "..ttttt.",
     ".TtttttT",
     "..TtTtT.",
     ".rrrrrpp",
     ".OorrRqp",
     "..rRrRr."],
    weapon=staff("cC", "d", [(0, -1, "C"), (0, 0, "C"), (0, 1, "C"), (1, -1, "c"), (1, 0, "c"), (1, 1, "c"), (2, 0, "c")]),
    legs=FOLDS,
))

MOONMOTH = figure(
    "Moonmoth Priest", "moonmoth",
    dict(HAND, f=0xFFD470, w=0xF0DCC0, m=0x8CE0A8, M=0x4CA880, o=0xF05C94, c=0xFFFFFF, v=0x745C9C, V=0x503C74, l=0x3C2C50, d=0xA88048,
         y=0xFFF8C8, Y=0xF0D870),
    {"m": ("main", 0), "M": ("main", 1), "v": ("accent", 1), "V": ("accent", 2)},
    ["..f..f..",
     ".mmfmmf.",
     "mmmwgwg.",
     "mMmwgwg.",
     "mMcccc..",
     "mmpvvv..",
     "moMvVv.."],
    ["ff...ff.",
     ".mfmfm..",
     "mwgwgwm.",
     "mwgwgwm.",
     "mcccccm.",
     "pmvVvm..",
     "moMVMom."],
    [".ff...ff",
     "..mfmfm.",
     ".mmmmmmm",
     ".mmmMmmm",
     ".mcccccm",
     "..mmMmmp",
     ".moMMMom"],
    weapon=staff("yY", "d", [(0, 0, "d"), (1, -1, "y"), (1, 0, "Y"), (1, 1, "y"), (2, -1, "y"), (2, 1, "y")]),
    legs={"right": ["mmMvVv..", ".mMMvVv."], "down": ["mmMVMmm.", ".mMVMmm.", "mmMVMm.."], "up": [".mmMMMmm", "..mMMMmm", ".mmMMMm."]},
)

SMALL = [PHYSICIAN, BRIDE, GRAVEDIGGER, MOONMOTH]


# --- the grafts' icons -------------------------------------------------------------------------------
# A hand cut at the wrist, each in a pose of its own. Letters: 1 lit, 2 its flesh, 3 its shade, 4 its
# creases and joints; K and k the band sewn round the wrist; s, S and x a soul (its colour, deeper,
# and its light); the rest are a graft's own (`more`). The soul's colour is the one its cord and ghost
# are drawn in (the server's `Player.GraftColors`, the untiered ones' `color`).

ICON = 16
SOULS = [0xA8B89A, 0xE0D8B8, 0xFFF4DC, 0x9CC8F0, 0xFFD878, 0xFF9CB8, 0x5CE0D0, 0xB898FF, 0xE8F4FF, 0x7CFFB0, 0x3CC8E0, 0xB04CFF]

# Withered: a dry claw reaching up, tied off with rope
WITHERED = [
    "................",
    "....12..........",
    "...12..12.......",
    "...14.12..12....",
    "...12.14.12.12..",
    "...13.12.14..13.",
    "...14.13.12..14.",
    "....12.12.1212..",
    ".1..124124123...",
    ".12.122222223...",
    "..1212242223....",
    "...12222423.....",
    "....122223......",
    "....KkKkKk......",
    "....kKkKkK......",
    ".....14.13......",
]
# Bone: every joint of it, wired together
BONES = [
    "......12........",
    "...12.12.12.....",
    "...12.44.12.....",
    "...44.12.44.12..",
    "...12.12.12.12..",
    "...12.44.12.44..",
    "...44.12.44.12..",
    "12.12.12.12.13..",
    "13.12.12.12.12..",
    ".44.12.12.1213..",
    ".12.13.13.1313..",
    "..12.44KK4413...",
    "...1KKKKKKK3....",
    "....12222233....",
    ".....44.44......",
    ".....12.13......",
]
# Ivory: carved, whole and smooth, lines of gold let into it
IVORY = [
    "......12........",
    "...12.12.12.....",
    "...12.12.12.....",
    "...12.GG.12.12..",
    "...13.Gg.13.12..",
    "...12.12.12.13..",
    "...12.12.12.12..",
    "...124124124123.",
    "12.12222G222223.",
    "12.1222GgG2223..",
    ".12122222G2223..",
    "..12222222233...",
    "...122222233....",
    "....GGGGGG......",
    "....gKgKgK......",
    ".....KKKK.......",
]
# Grave-cold: the claw frozen through, its nails and its wrist all ice
COLD = [
    ".......x........",
    "...x...x...x....",
    "...x..12..12....",
    "..12..12..12..x.",
    "..12..13.12..12.",
    "..13..12.12..12.",
    "..12.112.13.12..",
    "x..122122123....",
    "12.12x2222223...",
    ".121222222223...",
    "..12222x2223....",
    "...12222233.....",
    "...KxKKKxKK.....",
    "...x.kKk.xk.....",
    "...x..x...x.....",
    "......x.........",
]
# a claw held up, closing on what floats over its palm
CUP = [
    ".......s........",
    "..1...sss...1...",
    ".12...sxs...12..",
    ".12..sxxxs..12..",
    ".14..sxxxs..14..",
    ".12.1.sxS.1.13..",
    ".1212.sSs.1212..",
    "..12412.12413...",
    "..12224142223...",
    "...122222223....",
    "...122222233....",
    "....1222233.....",
    ".....12233......",
    "....KKKKKKK.....",
    ".....kkkkk......",
    "......1.3.......",
]
# the Hollow Saint: two fingers raised in blessing, the wound through the palm open and bleeding
SAINT = [
    "....GGGGGGGG....",
    "..GG.12.12..GG..",
    ".G...12.12....G.",
    "..GG.13.13..GG..",
    "....G12.12GG....",
    ".....12.12......",
    ".....12.1212....",
    ".12..12412412...",
    "..12.12214214...",
    "..121222133133..",
    "...1222RR22223..",
    "...122RrrR223...",
    "....122Rr2233...",
    "....KKKRKKKK....",
    ".....kkRkkk.....",
    ".......R........",
]
# the Drowned Choir: webbed, barnacled, still dripping
DROWNED = [
    "...1............",
    "...12..12...1...",
    "...12..12..12...",
    "...14w.12.w14.1.",
    "...12ww12ww12.12",
    "...13ww14ww13.14",
    "...12ww12ww12w12",
    "1..12ww12ww1ww13",
    "12.124W124W12W3.",
    ".1212222222223..",
    "..122C2222c23...",
    "...12Cc222233...",
    "....12222233....",
    "...CcCcCcCcC....",
    "....w.kkk.w.....",
    "....w...w.......",
]
# the Ghost God's: nothing behind it but the shape of an arm, streaming away
GRASP = [
    "...1.....1......",
    "...12...12..1...",
    "....12..12.12...",
    "....12.12..12.1.",
    ".....1212.12.12.",
    "1....1214.12.12.",
    "12...124122412..",
    ".12.122222223...",
    ".12222222223....",
    "..122222223.....",
    "...12222233.s...",
    "....122233.ss...",
    ".s...1223..s....",
    "..s...1233......",
    "..ss....123..s..",
    "..........13....",
]
# a Dead Man's Handshake: held out to you from a captain's cuff
SHAKE = [
    "................",
    "................",
    "nNNN............",
    "NNNNK..112......",
    "NNGNKK1222112...",
    "NNNNKK222222212.",
    "NNNNKK2222233BB.",
    "NNGNKK22244444..",
    "NNNNKK2221111112",
    "nNNNKK222333333B",
    "nNGNKK222111112B",
    "nNNNKK22233333B.",
    "nnnNKK22211112B.",
    ".nnnnK.223333B..",
    "..nnn...33......",
    "................",
]
# the Unborn: six fingers, and what it holds is looking at you
UNBORN = [
    "..x....x....x...",
    ".x.....1....x...",
    ".1x...x1x..x1...",
    "x12..eeeee.12.x.",
    "112.eeppPee12.12",
    "12..epPkkpe.1212",
    "12..epPkkpe.1213",
    ".12.eeppPee1212.",
    ".1241eeeee1412..",
    "..122411122223..",
    "...1222222233...",
    "....12222233....",
    ".....KpKpK......",
    ".....kKkKk......",
    "......p.p.......",
    ".......p........",
]


def ramp(lit, base, shade, dark):
    return {"1": lit, "2": base, "3": shade, "4": dark}


def band(lit, dark):
    return {"K": lit, "k": dark}


GOLD = {"G": (255, 214, 84), "g": (188, 130, 34)}
# picture, flesh, the wrist's band, its own colours, and what's set over it: (x, y, picture)
GRAFTS = [
    (WITHERED, ramp((206, 190, 146), (156, 136, 98), (110, 90, 64), (62, 46, 36)), band((196, 152, 88), (118, 82, 46)), {}, []),
    (BONES, ramp((255, 252, 236), (226, 214, 184), (172, 154, 124), (104, 84, 74)), band((196, 60, 56), (120, 30, 36)), {}, []),
    (IVORY, ramp((255, 255, 250), (250, 236, 208), (212, 186, 148), (158, 124, 92)), band((112, 56, 44), (72, 34, 30)), GOLD, []),
    (COLD, ramp((222, 244, 255), (136, 186, 236), (82, 124, 196), (44, 66, 132)), band((176, 222, 255), (92, 140, 212)), {"x": (255, 255, 255)}, []),
    (CUP, ramp((255, 246, 168), (244, 190, 60), (184, 122, 30), (110, 62, 18)), band((190, 36, 52), (112, 14, 34)), {},
     [(6, 9, ["RPR"]), (6, 10, [".R."])]),
    (SAINT, ramp((255, 250, 244), (250, 218, 206), (220, 164, 160), (158, 98, 104)), band((255, 250, 240), (204, 188, 196)),
     dict(GOLD, R=(206, 26, 54), r=(104, 6, 30)), []),
    (DROWNED, ramp((196, 255, 240), (76, 196, 186), (38, 134, 142), (16, 76, 94)), band((40, 104, 118), (20, 62, 80)),
     {"w": (44, 120, 140), "W": (30, 88, 110), "C": (255, 142, 116), "c": (196, 74, 74)}, []),
    (CUP, ramp((250, 242, 255), (208, 184, 248), (150, 118, 210), (86, 58, 142)), band((52, 38, 76), (28, 18, 46)), GOLD,
     [(1, 1, [".n..........n", "n...........n"]), (5, 5, ["n"]), (9, 5, ["n"]), (5, 0, [".....", "G.G.G", "GPGPG", "GGGGG", "ggggg", ".xsx.", "..x.."]),
      (4, 13, ["s.s.s.s"])]),
    (CUP, ramp((255, 255, 255), (226, 242, 255), (160, 200, 240), (98, 138, 200)), band((255, 226, 130), (206, 156, 60)), {"s": (52, 156, 250)},
     [(4, 0, ["...s....", "..sss...", "..sxss..", ".ssxxs..", ".sxxxs..", ".ssxss..", "..sss..."])]),
    (GRASP, ramp((232, 255, 240), (118, 250, 170), (46, 178, 112), (12, 92, 64)), {}, {}, []),
    (SHAKE, ramp((224, 252, 244), (152, 212, 206), (86, 146, 156), (40, 80, 98)), band((255, 250, 236), (196, 188, 170)),
     {"B": (255, 252, 232), "N": (56, 88, 150), "n": (30, 48, 92), "G": (255, 214, 84)}, []),
    (UNBORN, ramp((206, 146, 255), (104, 54, 172), (58, 26, 108), (28, 10, 56)), band((44, 20, 80), (22, 8, 44)),
     {"x": (246, 226, 255), "e": (252, 240, 255), "p": (255, 92, 208), "P": (188, 36, 160), "k": (18, 4, 34)}, []),
]


def glow(img, color, strength, r=7.8):
    """The soul's light behind the hand."""
    for y in range(ICON):
        for x in range(ICON):
            d = math.hypot(x - 7.5, y - 6)
            if d < r and img.getpixel((x, y))[3] == 0:
                img.putpixel((x, y), color + (int(strength * (1 - d / r)),))


def icon(n):
    rows, flesh, wrist, more, over = GRAFTS[n]
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    soul = monk.hexc(SOULS[n])
    colors = {"s": soul, "S": monk.mixc(soul, (20, 20, 60), 0.3), "x": (255, 255, 255), "R": (214, 30, 58), "P": (255, 130, 150), "n": (34, 20, 54)}
    colors.update(flesh)
    colors.update(wrist)
    colors.update(more)
    for ox, oy, picture in [(0, 0, rows)] + over:
        for y, row in enumerate(picture):
            assert ox or len(row) == ICON, (n, y, len(row), row)
            for x, c in enumerate(row):
                if c in colors:
                    img.putpixel((ox + x, oy + y), tuple(colors[c][:3]) + (255,))
    if n >= 3:
        glow(img, soul, 60 + 12 * min(n, 9))
    return img


# --- the sheets ----------------------------------------------------------------------------------

# name, gold, sheet, index, size, look
SKINS = [(s["name"], 200, "palemasterSkins8", i, None, s["look"]) for i, s in enumerate(SMALL)] + [
    ("The Soulreaver", 800, "palemasterSkins16", 0, passkins.SIZE, "soulreaver")]


def put_block(path, block):
    """The Palemaster's block in a player sheet, replacing what was there."""
    sheet = Image.open(path).convert("RGBA")
    y = PALEMASTER_INDEX * 24
    sheet.paste(Image.new("RGBA", (56, 24), (0, 0, 0, 0)), (0, y))
    sheet.paste(block, (0, y))
    sheet.save(path)


def main():
    me, me_mask = druid.paint(PALEMASTER_LOOK), druid.paint(PALEMASTER_LOOK, mask=True)
    put_block(PLAYERS, me)
    put_block(PLAYERS_MASK, me_mask)
    small = Image.new("RGBA", (56, 24 * len(SMALL)), (0, 0, 0, 0))
    small_mask = small.copy()
    for i, skin in enumerate(SMALL):
        small.paste(druid.paint(skin), (0, i * 24))
        small_mask.paste(druid.paint(skin, mask=True), (0, i * 24))
    small.save(OUT_8)
    small_mask.save(OUT_8_MASK)
    big, big_mask = pose.sheet([SOULREAVER]), pose.sheet([SOULREAVER], druid.mask_color)
    big.save(OUT_16)
    big_mask.save(OUT_16_MASK)
    icons = Image.new("RGBA", (ICON * len(GRAFTS), ICON), (0, 0, 0, 0))
    for n in range(len(GRAFTS)):
        icons.paste(icon(n), (n * ICON, 0))
    icons.save(OUT_ICONS)
    root = ET.Element("Objects")
    for i, (name, gold, sheet, index, size, look) in enumerate(SKINS):
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % (FIRST_TYPE + i), "id": name})
        druid.sub(o, "DisplayId", name)
        druid.sub(o, "Skin")
        druid.sub(o, "Class", "Skin")
        at = druid.sub(o, "AnimatedTexture")
        druid.sub(at, "File", sheet)
        druid.sub(at, "Index", index)
        druid.sub(o, "PlayerClassType", "0x%04x" % PALEMASTER)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        druid.sub(o, "SkinLook", look)
        if size:
            druid.sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Palemaster's skins sold at the Armoire: generated by tools/draw_palemaster.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    with open(OUT_XML, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print(f"Palemaster, {len(SKINS)} skins and {len(GRAFTS)} grafts")
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        root_, ext = os.path.splitext(path)
        sheet = Image.new("RGBA", (56, 24 * (len(SMALL) + 1)), (0, 0, 0, 0))
        sheet.paste(me, (0, 0))
        sheet.paste(small, (0, 24))
        sheet_mask = Image.new("RGBA", sheet.size, (0, 0, 0, 0))
        sheet_mask.paste(me_mask, (0, 0))
        sheet_mask.paste(small_mask, (0, 24))
        wide = Image.new("RGBA", (56 * 3 + 16, sheet.height), (0, 0, 0, 0))
        wide.paste(sheet, (0, 0))
        wide.paste(druid.dyed(sheet, sheet_mask, (200, 40, 40), (240, 200, 60)), (64, 0))
        wide.paste(druid.dyed(sheet, sheet_mask, (50, 90, 220), (240, 240, 250)), (128, 0))
        passkins.preview(wide, root_ + "-8" + ext, scale=8)
        wide16 = Image.new("RGBA", (big.width * 3 + 32, big.height), (0, 0, 0, 0))
        wide16.paste(big, (0, 0))
        wide16.paste(druid.dyed(big, big_mask, (200, 40, 40), (240, 200, 60)), (big.width + 16, 0))
        wide16.paste(druid.dyed(big, big_mask, (50, 90, 220), (240, 240, 250)), (2 * big.width + 32, 0))
        passkins.preview(wide16, root_ + "-16" + ext, scale=5)
        passkins.preview(icons, root_ + "-icons" + ext, scale=10)


if __name__ == "__main__":
    main()
