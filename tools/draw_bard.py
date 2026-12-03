"""Draws the Bard: their own 8 by 8 sprite, their skins sold at the Armoire (four 8 by 8 at 200
gold, one 16 by 16 at 800), each with the dye mask that lets cloth and dyes colour it, and the
lutes' icons (the Ballad, tier 0 to 8).

    python tools/draw_bard.py [--preview <png>]

Every figure is its own drawing, not a recolour of another:

  Bard              a plumed cap with a long gold feather over chestnut hair, a doublet of the
                    song's blue slashed with gold, a lute slung on the back, a bow of yew
  Rose Minstrel     a rose-red cap with a white plume and a rose in its band, fair hair, a rose
                    doublet slashed with cream, a pale bow
  Harlequin         a jester's two-horned hood, red and black, bells at its tips, a white mask, a
                    motley of red, black and white diamonds, a black bow
  Skald             a horned iron helm, a braided red beard, a fur cloak over a blue tunic, a horn
                    at the belt, a bow of dark yew
  Phantom Virtuoso  a wide black hat, a white half-mask, a black cloak lined in crimson, a violin's
                    bow of silver strung as a weapon
  Grand Maestro     (16 by 16) the conductor of the spheres: silver hair swept back, a tailcoat of
                    starry midnight with gold epaulettes and buttons, a white cravat, a golden
                    lyre-bow, notes of light hanging round him

The skins' effects (the Rust client's auras.rs, by their `<SkinLook>`) are kept quiet: the
Minstrel's rose petals drifting down, the Harlequin's confetti, the Skald's sparks rising as off a
hearth, the Phantom's two candle flames at its shoulders, the Maestro's staff of gold under him
with a note riding it, and his lyre-bow's tip glinting on the beat.

The 8 by 8 figures are painted as the King's are (tools/draw_king.py, through tools/draw_druid.py
`paint`), the 16 by 16 as the Realm Pass's skins are, through tools/draw_monk.py `big_block`.
Dyes: a figure's `mask` says which letters (8 by 8) or materials (16 by 16) are cloth: red the main
dye, green the accent.

The lutes' icons: a lute lying on its back, neck up to the right, the pegbox bent back, a rose
in the sound hole; its wood or metal by tier (pine, oak, iron, silver, brass-bound, crimson and
gold, the sky's blue, the nebula's violet strewn with stars, the Nether's black burning), with
light round it from tier 5 in the colour its song is drawn in (the server's
`Player.SongColors`).

Outputs (generated, don't edit):
- the Bard's block (index 32) in the client's doomed/images/players.png and playersMask.png (the
  sheets grow to hold it);
- BardSkins8x8.png, BardSkins16x16.png and their masks, and BardLutes16x16.png, in the client's
  custom/images, registered for the Rust client by tools/gen_rs_manifest.py ("bardSkins8",
  "bardSkins16", "bardLutes16x16");
- BardSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML).
Type codes 0xE280 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue, the
icons large, and the Bard beside the other classes.
"""
import math
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_druid as druid  # noqa: E402
import draw_king as king  # noqa: E402
import draw_monk as monk  # noqa: E402
import draw_pass_skins as passkins  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(ASSETS, "custom", "images")
PLAYERS = os.path.join(ASSETS, "doomed", "images", "players.png")
PLAYERS_MASK = os.path.join(ASSETS, "doomed", "images", "playersMask.png")
BARD_INDEX = 32
OUT_8 = os.path.join(IMAGES, "BardSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "BardSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "BardSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "BardSkinsMask16x16.png")
OUT_ICONS = os.path.join(IMAGES, "BardLutes16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "BardSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "BardSkins.xml")]
BARD = 0x031C
FIRST_TYPE = 0xE280


# --- the 8 by 8 figures ---------------------------------------------------------------------------
# The classes' layout (players.png, as the King's): the cap and its plume on top, the hair, a face
# five wide with two dark eyes, shoulders across the frame, a strap across the chest, the doublet,
# the feet; the bow held upright down column 7 (column 0 seen from behind), its tips in shadow; the
# lute slung on the back, seen from behind. Skin is the classes' own (#ffc97a), eyes black.

def bow(wood="w", tip="W", hand="s", arrow="a", head="A"):
    """The bow in each pose: upright in the hand, raised, then drawn with an arrow loosed."""
    return {
        "right": {
            "weapon": [(7, 0, tip), (7, 1, wood), (7, 2, wood), (7, 3, hand), (7, 4, wood), (7, 5, wood), (7, 6, tip)],
            "raise": [(7, 0, wood), (7, 1, wood), (7, 2, hand), (7, 3, wood), (7, 4, wood), (7, 5, tip)],
            "strike": [(6, 4, hand), (8, 1, tip), (9, 2, wood), (9, 3, wood), (9, 5, wood), (9, 6, wood), (8, 7, tip),
                       (7, 4, arrow), (8, 4, arrow), (9, 4, arrow), (10, 4, arrow), (11, 4, arrow), (12, 4, head)],
        },
        "down": {
            "weapon": [(7, 1, tip), (7, 2, wood), (7, 3, wood), (7, 4, hand), (7, 5, wood), (7, 6, tip)],
            "raise": [(7, 0, tip), (7, 1, wood), (7, 2, wood), (7, 3, hand), (7, 4, wood), (7, 5, tip)],
            "strike": [(7, 4, hand), (5, 5, tip), (6, 5, wood), (7, 5, wood), (6, 6, arrow), (6, 7, head)],
        },
        "up": {
            "weapon": [(0, 1, tip), (0, 2, wood), (0, 3, wood), (0, 4, hand), (0, 5, wood), (0, 6, tip)],
            "raise": [(0, 0, tip), (0, 1, wood), (0, 2, wood), (0, 3, hand), (0, 4, wood), (0, 5, tip)],
            "strike": [(0, 4, hand), (0, 3, wood), (1, 3, wood), (2, 3, tip), (1, 2, arrow), (1, 1, arrow), (1, 0, head)],
        },
    }


def figure(name, look, colors, mask, right, down, up, weapon=None, legs=None):
    fig = king.figure(name, look, colors, mask, right, down, up, weapon=weapon or bow(), legs=legs or king.LEGS)
    if "g" in colors:
        fig["colors"]["g"] = colors["g"]
    return fig


# The Bard: a cap of plum velvet with a long gold feather swept back, chestnut hair, a doublet of
# the song's blue slashed with gold, a leather strap across it to the lute on the back, a bow of
# yew.
BARD_LOOK = figure(
    "Bard", None,
    {"p": 0xFFE070, "q": 0xC89A28, "k": 0x8A3CA8, "K": 0x5A2474, "h": 0xA8582C, "H": 0x6E3418,
     "d": 0x3C7CE0, "D": 0x24509C, "y": 0xFFD040, "t": 0x8A5430, "u": 0xD89A58, "U": 0x8A5A30,
     "l": 0x3A2C3C, "w": 0xC88A44, "W": 0x7A4E22, "a": 0xE8E0D0, "A": 0xD0D8E8},
    {"d": ("main", 1), "D": ("main", 2), "k": ("accent", 1), "K": ("accent", 2)},
    ["qpkkk...",
     "Kkkkkk..",
     "hhsgsg..",
     "Hhssss..",
     "dddtydd.",
     "u.dtd...",
     ".dDdDd.."],
    ["p.kkk...",
     "pKkkkkK.",
     ".sgsgs..",
     ".hsssh..",
     "ddtyddd.",
     "s.dtD...",
     ".dDdDd.."],
    ["...kkkqp",
     "..Kkkkkk",
     "..hhhhh.",
     "..hHhHh.",
     ".ddUuudd",
     "...uUu.s",
     "..dDuDd."],
)

# The Rose Minstrel: a rose-red cap with a white plume and a red rose in its band, fair hair, a rose
# doublet slashed with cream, a cream sash, a bow of pale ash.
MINSTREL = figure(
    "Rose Minstrel", "minstrel",
    {"p": 0xFFFFFF, "q": 0xD8D8E8, "k": 0xE0405C, "K": 0xA02040, "r": 0xFF2040, "h": 0xFFE090,
     "H": 0xD0A850, "d": 0xF06A8A, "D": 0xB03A5C, "c": 0xFFF0D8, "l": 0x5A3040,
     "u": 0xF0C890, "U": 0xB08850, "w": 0xF0E0C0, "W": 0xB0A080, "a": 0xFFFFFF, "A": 0xFF6080},
    {"d": ("main", 1), "D": ("main", 2), "c": ("accent", 0)},
    ["pqkrk...",
     "Kkkkkk..",
     "hhsgsg..",
     "Hhssss..",
     "dddcddd.",
     "u.dcd...",
     ".dDdDd.."],
    ["p.krk...",
     "pKkkkkK.",
     ".sgsgs..",
     "hhssshh.",
     "dddcddd.",
     "s.dcD...",
     ".dDdDd.."],
    ["...krkqp",
     "..Kkkkkk",
     "..hhhhh.",
     "..hhHhh.",
     ".ddUuudd",
     "...ucu.s",
     "..dDuDd."],
)

# The Harlequin: a jester's hood of two horns, red and black, gold bells at their tips, a white
# mask with black eyes, a white ruff, a suit of red and black halves, a black bow.
HARLEQUIN = figure(
    "Harlequin", "harlequin",
    {"b": 0xFFD040, "r": 0xE02838, "R": 0x901828, "n": 0x2A2430, "N": 0x14101A, "m": 0xFFFFFF,
     "M": 0xD0D0DC, "x": 0xF4F4F8, "l": 0x14101A,
     "u": 0xD8A060, "U": 0x8A5A30, "w": 0x2A2430, "W": 0x5A5068, "a": 0xFFFFFF, "A": 0xFFD040},
    {"r": ("main", 1), "R": ("main", 2), "n": ("accent", 2), "N": ("accent", 3)},
    ["b....b..",
     "rrrnnN..",
     "rmgmgM..",
     ".mmmmm..",
     "xxxxxxx.",
     "m.rrn...",
     ".rRnNn.."],
    ["b....b..",
     "brrrnnb.",
     ".mgmgm..",
     ".mmmmM..",
     "xxxxxxx.",
     "m.rnn...",
     ".rRnNn.."],
    ["..b....b",
     "..rrrnnb",
     "..rrnnn.",
     "..RrnNn.",
     ".xxuuuxx",
     "...uUu.m",
     "..rRuNn."],
    weapon=bow(wood="w", tip="W"),
)

# The Skald: a horned iron helm, a braided red beard, a fur cloak over the shoulders, a blue tunic,
# a horn at the belt, a bow of dark yew.
SKALD = figure(
    "Skald", "skald",
    {"o": 0xF0E8D0, "i": 0xB8C0CC, "I": 0x6C7484, "b": 0xE07030, "B": 0xA04818, "f": 0xB09070,
     "F": 0x6E5440, "d": 0x3C6CB8, "D": 0x264A84, "n": 0xF0E0B0, "l": 0x40302A,
     "u": 0xC08A50, "U": 0x7A522C, "w": 0x7A4A28, "W": 0x4A2C16, "a": 0xE0D8C8, "A": 0xB8C0CC},
    {"d": ("main", 1), "D": ("main", 2), "f": ("accent", 1), "F": ("accent", 2)},
    ["o.iii...",
     "oiiiiI..",
     "bisgsg..",
     ".bbbbb..",
     "ffdbdff.",
     "f.dnd...",
     ".dDdDd.."],
    ["o.iii.o.",
     "oiiiiiio",
     ".sgsgs..",
     ".bbbbb..",
     "ffdbdff.",
     "s.dnD...",
     ".dDdDd.."],
    ["...iii.o",
     "..Iiiiio",
     "..iiiii.",
     "..bbbbb.",
     ".ffffffF",
     "..fFuFfs",
     "..dDuDd."],
    weapon=bow(wood="w", tip="W"),
)

# The Phantom Virtuoso: a wide black hat, a white half-mask over one eye, black hair, a black cloak
# lined in crimson, a violin's bow of silver held as a weapon.
PHANTOM = figure(
    "Phantom Virtuoso", "phantom",
    {"k": 0x1C1822, "K": 0x0C0A10, "h": 0x2A2430, "m": 0xF8F8FF, "M": 0xC8C8D8, "c": 0x24202C,
     "C": 0x100E16, "r": 0xC01830, "R": 0x7A0E20, "l": 0x0C0A10, "e": 0x000000,
     "u": 0x7A3020, "U": 0x4A1A10, "w": 0xE0E4F0, "W": 0x8890A8, "a": 0xFFFFFF, "A": 0xC01830},
    {"c": ("main", 1), "C": ("main", 2), "r": ("accent", 1), "R": ("accent", 2)},
    ["..kkk...",
     "KkkkkkK.",
     "hhsgmg..",
     "hhssmM..",
     "crcccrc.",
     "r.ccc...",
     ".cCrCc.."],
    ["..kkk...",
     "KkkkkkkK",
     ".sgsmm..",
     ".hssmh..",
     "crcccrc.",
     "s.cCc...",
     ".cRcRc.."],
    ["...kkk..",
     ".KkkkkkK",
     "..hhhhh.",
     "..hhhhh.",
     ".crrrrrc",
     "..rRuRrs",
     "..cCuCc."],
    weapon=bow(wood="w", tip="W"),
)

SMALL = [MINSTREL, HARLEQUIN, SKALD, PHANTOM]


# --- the Grand Maestro, 16 by 16 -------------------------------------------------------------------
# The conductor of the spheres, at the classes' proportions (a head half the figure's width): silver
# hair swept back off a high brow, a white cravat, a tailcoat of starry midnight whose tails flare
# behind him (the main dye), gold epaulettes and buttons (the accent), and a golden lyre-bow, its
# strings of light. Its aura (auras.rs) is a ring of staff under him and notes of light circling.

MAESTRO_MATERIALS = {
    # the tailcoat, midnight flecked with stars ("x")
    "c": [(96, 96, 200), (48, 46, 130), (30, 28, 88), (16, 14, 52)],
    # gold: epaulettes, buttons, the lyre-bow (the accent)
    "p": [(255, 240, 160), (240, 196, 72), (176, 132, 40), (110, 76, 22)],
    # the white cravat and cuffs
    "f": [(255, 255, 255), (236, 238, 248), (196, 200, 220), (132, 136, 160)],
    # face and hands
    "s": [(255, 230, 180), (255, 201, 122), (206, 150, 86), (140, 96, 52)],
    # silver hair
    "h": [(255, 255, 255), (220, 226, 240), (170, 178, 200), (110, 116, 140)],
    # trousers and shoes, and the eyes
    "d": [(70, 66, 84), (40, 38, 52), (24, 22, 34), (12, 10, 18)],
}
MAESTRO_GLOWS = {
    "x": (255, 255, 255),
    "o": (255, 236, 150),
    "y": (180, 220, 255),
}
MAESTRO_MASK = {"c": "main", "p": "accent"}


def lyre(x, top):
    """The lyre-bow standing at column x from row `top`: two golden horns, strings of light between."""
    return [(x - 1, top, "p.p"), (x - 1, top + 1, "pyp"), (x - 1, top + 2, "pyp"), (x - 1, top + 3, "pyp"),
            (x - 1, top + 4, ".p."), (x, top + 5, "p"), (x, top + 6, "p"), (x, top + 7, "p")]


MAESTRO = {
    "right": {
        "stand": [
            "................",
            ".....hhhhhh.....",
            "....hhhhhhhh....",
            "...hhhhssssss...",
            "...hhhsssdsds...",
            "....hhssssss....",
            ".....hssssss....",
            "......fffff.....",
            "....ppcffcc.....",
            "...pcccfccss....",
            "...ccxcpcccs....",
            "...cccccpcc.....",
            "..cccc.ccccc....",
            ".ccxc..ddddd....",
            "cccc...dd..dd...",
            "......ddd..ddd..",
        ],
        "hold": lyre(13, 3),
        "raise": lyre(13, 2),
        "strike": [(11, 9, "sss"), (14, 8, "p"), (14, 9, "p"), (14, 10, "p"), (15, 9, "o"), (16, 9, "y"), (17, 9, "x"), (18, 9, "y")],
        "steps": [
            ["cccc...dd..dd...", "......dd....dd.."],
            ["cccc...dd..dd...", ".......ddddd...."],
        ],
    },
    "down": {
        "stand": [
            "................",
            ".....hhhhhh.....",
            "....hhhhhhhh....",
            "...hhssssssh....",
            "...hhsdssdsh....",
            "....hssssssh....",
            ".....ssssss.....",
            "......ffff......",
            "...ppcfffcpp....",
            "..sccccffccccs..",
            "...ccxcppcccc...",
            "...cccccpccxc...",
            "...cccc.cccc....",
            "..cccc.ddd.ccc..",
            ".....dd..dd.....",
            "....ddd..ddd....",
        ],
        "hold": lyre(14, 3),
        "raise": lyre(14, 2),
        "strike": [(14, 10, "p"), (14, 11, "p"), (14, 12, "o"), (14, 13, "y"), (14, 14, "x")],
        "steps": [
            [".....dd..dd.....", "....dd....dd...."],
            [".....dd..dd.....", ".....dd..dd....."],
        ],
    },
    "up": {
        "stand": [
            "................",
            ".....hhhhhh.....",
            "....hhhhhhhh....",
            "...hhhhhhhhhh...",
            "...hhhhhhhhhh...",
            "....hhhhhhhh....",
            ".....hhhhhh.....",
            "......cccc......",
            "...ppccccccpp...",
            "..scccccccccccs.",
            "...cccccxccccc..",
            "...ccccccccccc..",
            "...ccxcc.ccccc..",
            "..cccccddd.cxcc.",
            ".ccc.dd..dd.ccc.",
            "....ddd..ddd....",
        ],
        "hold": lyre(1, 3),
        "raise": lyre(1, 2),
        "strike": [(1, 7, "p"), (1, 6, "p"), (1, 5, "o"), (1, 4, "y"), (1, 3, "x")],
        "steps": [
            [".ccc.dd..dd.ccc.", "....dd....dd...."],
            [".ccc.dd..dd.ccc.", ".....dd..dd....."],
        ],
    },
}

for _way, _d in MAESTRO.items():
    assert len(_d["stand"]) == 16 and all(len(r) == 16 for r in _d["stand"]), (_way, [len(r) for r in _d["stand"]])
    assert all(len(r) == 16 for s in _d["steps"] for r in s), _way

BIG = [(MAESTRO, MAESTRO_MATERIALS, MAESTRO_GLOWS, MAESTRO_MASK)]


def big_sheet(mask=False):
    out = Image.new("RGBA", (passkins.CELL * 7, passkins.CELL * 3 * len(BIG)), (0, 0, 0, 0))
    for i, (look, materials, glows, dyes) in enumerate(BIG):
        out.paste(monk.big_block(look, materials, glows, dyes, mask), (0, i * passkins.CELL * 3))
    return out


# --- the lutes' icons ------------------------------------------------------------------------------

ICON = 16
# the song's colour by tier (the server's Player.SongColors)
SONG_COLORS = [0xE8C890, 0xD8A060, 0xC8D0DC, 0xE8F4FF, 0xFFC850, 0xFF6A7A, 0x8AD8FF, 0xB890FF, 0xFF7A30]
# the body by tier: (lit, base, shadow)
BODIES = [
    ((246, 220, 160), (222, 184, 116), (160, 120, 66)),    # Novice's: pine
    ((214, 156, 94), (164, 106, 56), (104, 64, 32)),       # Oakwood
    ((214, 220, 230), (150, 158, 172), (92, 98, 112)),     # Iron
    ((252, 252, 255), (204, 212, 228), (134, 142, 166)),   # Silver
    ((236, 170, 100), (182, 112, 58), (116, 66, 32)),      # Battle: oak bound in brass
    ((240, 90, 104), (180, 36, 56), (110, 18, 34)),        # Regal: crimson and gold
    ((200, 236, 255), (120, 190, 240), (64, 120, 190)),    # Skyward: the sky's blue
    ((150, 110, 230), (88, 56, 170), (46, 26, 106)),       # Nebular: violet strewn with stars
    ((80, 60, 70), (44, 30, 38), (22, 14, 20)),            # Nether: black, burning
]
GOLD = ((255, 240, 160), (232, 186, 64), (150, 104, 30))
# the lute lying with its neck up to the right: 'l' lit, 'm' the body, 'd' shadow, 'o' the sound
# hole, 'n' the neck, 'k' the pegbox, 'r' the bridge
LUTE = [
    "..............kk",
    ".............kk.",
    "............nk..",
    "...........n....",
    "..........n.....",
    ".........n......",
    "...lll..n.......",
    "..llmmmn........",
    ".lmmmmmmd.......",
    ".lmmoommd.......",
    "lmmoooommd......",
    "lmmmoommmd......",
    "lmmmmmmmmd......",
    ".mmmrrmmd.......",
    "..dmmmmd........",
    "....ddd.........",
]


def icon(tier):
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    glow = monk.hexc(SONG_COLORS[tier])
    lit, base, shadow = BODIES[tier]
    if tier >= 5:
        reach = 5.0 if tier < 7 else 7.0
        for y in range(ICON):
            for x in range(ICON):
                d = math.hypot(x - 5.5, y - 10.5)
                if d < reach:
                    img.putpixel((x, y), glow + (int(90 * (1 - d / reach)),))
    neck = GOLD[1] if tier >= 5 else (96, 62, 40)
    peg = GOLD[2] if tier >= 4 else (70, 44, 26)
    hole = (24, 16, 12)
    shades = {"l": lit, "m": base, "d": shadow, "o": hole, "n": neck, "k": peg, "r": shadow}
    for y, row in enumerate(LUTE):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            img.putpixel((x, y), shades[ch] + (255,))
    # the strings: light over the neck from tier 3
    if tier >= 3:
        for x, y in ((6, 11), (7, 10), (7, 9), (8, 8)):
            img.putpixel((x, y), monk.mixc(glow, (255, 255, 255), 0.5) + (255,))
    # the brass bands of the battle lute, the crimson lute's gold rim
    if tier == 4:
        for x in range(1, 9):
            img.putpixel((x, 12), GOLD[1] + (255,))
    if tier == 5:
        for x, y in ((0, 10), (0, 11), (0, 12), (1, 13), (2, 14), (4, 15), (5, 15), (6, 15)):
            img.putpixel((x, y), GOLD[1] + (255,))
    # a rose of the song's colour in the sound hole
    img.putpixel((4, 10), glow + (255,))
    # the Skyward's cloud, the Nebular's stars, the Nether's flames
    if tier == 6:
        for x, y in ((2, 11), (3, 11), (3, 12)):
            img.putpixel((x, y), (255, 255, 255, 255))
    if tier == 7:
        for x, y in ((2, 9), (7, 12), (4, 13), (8, 10)):
            img.putpixel((x, y), (255, 255, 255, 255))
    if tier == 8:
        for x, y, c in ((0, 9, (255, 130, 50)), (1, 8, (255, 186, 80)), (2, 6, (255, 130, 50)), (10, 10, (255, 186, 80)),
                        (11, 11, (255, 130, 50)), (9, 14, (255, 130, 50)), (3, 13, (255, 110, 40)), (6, 12, (255, 110, 40))):
            img.putpixel((x, y), c + (255,))
        for x, y in ((14, 6), (12, 9)):
            img.putpixel((x, y), (255, 255, 255, 255))
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= x + dx < ICON and 0 <= y + dy < ICON and img.getpixel((x + dx, y + dy))[3] < 200:
                    img.putpixel((x + dx, y + dy), (255, 200, 120, 200))
    # the lowest tiers' dull rose
    if tier < 2:
        img.putpixel((4, 10), monk.mixc(glow, (90, 60, 40), 0.5) + (255,))
    return img


# --- the sheets ------------------------------------------------------------------------------------

# name, gold, sheet, index, size, look
SKINS = [(s["name"], 200, "bardSkins8", i, None, s["look"]) for i, s in enumerate(SMALL)] + [
    ("Grand Maestro", 800, "bardSkins16", 0, passkins.SIZE, "maestro")]


def put_block(path, block):
    """The Bard's block in a player sheet, replacing what was there (the sheet grown to hold it)."""
    sheet = Image.open(path).convert("RGBA")
    y = BARD_INDEX * 24
    if sheet.height < y + 24:
        grown = Image.new("RGBA", (sheet.width, y + 24), (0, 0, 0, 0))
        grown.paste(sheet, (0, 0))
        sheet = grown
    sheet.paste(Image.new("RGBA", (56, 24), (0, 0, 0, 0)), (0, y))
    sheet.paste(block, (0, y))
    sheet.save(path)


def main():
    me, me_mask = druid.paint(BARD_LOOK), druid.paint(BARD_LOOK, mask=True)
    put_block(PLAYERS, me)
    put_block(PLAYERS_MASK, me_mask)
    small = Image.new("RGBA", (56, 24 * len(SMALL)), (0, 0, 0, 0))
    small_mask = small.copy()
    for i, skin in enumerate(SMALL):
        small.paste(druid.paint(skin), (0, i * 24))
        small_mask.paste(druid.paint(skin, mask=True), (0, i * 24))
    small.save(OUT_8)
    small_mask.save(OUT_8_MASK)
    big, big_mask = big_sheet(), big_sheet(mask=True)
    big.save(OUT_16)
    big_mask.save(OUT_16_MASK)
    icons = Image.new("RGBA", (ICON * 9, ICON), (0, 0, 0, 0))
    for t in range(9):
        icons.paste(icon(t), (t * ICON, 0))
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
        druid.sub(o, "PlayerClassType", "0x%04x" % BARD)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        druid.sub(o, "SkinLook", look)
        if size:
            druid.sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Bard's skins sold at the Armoire: generated by tools/draw_bard.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Bard, {len(SKINS)} skins and 9 lutes")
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
        # the Bard standing among the newer classes, as they'll be seen beside them
        players = Image.open(PLAYERS).convert("RGBA")
        row = Image.new("RGBA", (8 * 9, 24), (0, 0, 0, 0))
        for i, idx in enumerate((14, 20, 24, 30, BARD_INDEX, 31, 18, 26, 28)):
            row.paste(players.crop((0, idx * 24, 8, idx * 24 + 24)), (i * 8, 0))
        passkins.preview(row, root_ + "-beside" + ext, scale=8)


if __name__ == "__main__":
    main()
