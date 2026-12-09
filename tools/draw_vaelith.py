"""Draws the Vaelith: her own 8 by 8 sprite, her skins sold at the Armoire (four 8 by 8 at 200
gold, one 16 by 16 at 800), each with the dye mask that lets cloth and dyes colour it, and her
wings' icons (the Sovereign's Descent, tier 0 to 8).

    python tools/draw_vaelith.py [--preview <png>]

Every figure is its own drawing, not a recolour of another:

  Vaelith           a flat ring of gold light over pale gold hair, white wings folded behind her
                    shoulders, white-silver mail with a gold belt over a violet tabard, a sword
  Dawn Herald       a white veil under a gold circlet and its sun-stone, a copper braid, a rose
                    robe to her feet under a white-gold sash, small peach wings
  Ravenwing         a crow knight: a crest of black feathers over a closed helm, a bone beak, one
                    red eye, a mantle of black feathers for wings, a crimson sash
  Storm Valkyrie    her wings are her helm's, swept back over white braids; a steel-blue
                    breastplate, a storm-blue cape, a belt of lightning
  Hollow Seraph     a broken violet halo over a hood with only the dark and one violet eye inside,
                    wings of the void flecked with stars, a robe trailing off into wisps
  Apex Sovereign    (16 by 16) Vaelith as the Crucible's summit knew her: great wings of gold-edged
                    white spread wide behind her, burning at their tips, a crown of three stars
                    over long gold hair, gilt plate over a violet tabard, a lance of light

The skins' effects (the Rust client's auras.rs, by their `<SkinLook>`) are kept quiet: the
Herald's warm motes rising, the Ravenwing's black feathers drifting down, the Valkyrie's few
sparks, the Seraph's motes of violet drawn in, the Sovereign's embers rising off her wingtips.

The 8 by 8 figures are painted as the King's are (tools/draw_king.py, through tools/draw_druid.py
`paint`), the 16 by 16 as the Realm Pass's skins are, through tools/draw_monk.py `big_block`.
Dyes: a figure's `mask` says which letters (8 by 8) or materials (16 by 16) are cloth: red the main
dye, green the accent.

The wings' icons: a pair of wings spread round a small halo in the colour its Descent is drawn in
(the server's `Player.DescentColors`): downy grey, dove white, barred hawk, silver, gilt, the dawn's
rose, the choir's gold, the starlit host's night blue strewn with stars, the Apex's gold burning at
the edges; longer feathers and more light with each tier.

Outputs (generated, don't edit):
- the Vaelith's block (index 31) in the client's doomed/images/players.png and playersMask.png;
- VaelithSkins8x8.png, VaelithSkins16x16.png and their masks, and VaelithWings16x16.png, in the
  client's custom/images, registered for the Rust client by tools/gen_rs_manifest.py
  ("vaelithSkins8", "vaelithSkins16", "vaelithWings16x16");
- VaelithSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML).
Type codes 0xE260 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue, the
icons large, and the Vaelith beside the other classes.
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
VAELITH_INDEX = 31
OUT_8 = os.path.join(IMAGES, "VaelithSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "VaelithSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "VaelithSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "VaelithSkinsMask16x16.png")
OUT_ICONS = os.path.join(IMAGES, "VaelithWings16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "VaelithSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "VaelithSkins.xml")]
VAELITH = 0x5719
FIRST_TYPE = 0xE260


# --- the 8 by 8 figures ---------------------------------------------------------------------------
# The classes' layout (players.png, as the King's): the halo over the head, the hair, a face five
# wide with two dark eyes, shoulders across the frame, a belt, the tabard, the feet; the sword held
# upright down column 7 (column 0 seen from behind). Her wings show behind her: their tops over the
# shoulders and their tips below, at column 0 facing right, both sides facing us, spread across her
# back from behind. Skin is the classes' own (#ffc97a), eyes black, each material two tones.

def sword(blade="b", edge="B", hilt="k", hand="s"):
    """The sword in each pose: blade up, the guard and pommel in gold, the hand on the grip. Swung
    as the Warrior swings his (players.png): drawn back over the shoulder (frame 4), then thrust
    out facing right, or cut down across her front facing us and past her side seen from behind
    (frame 5)."""
    return {
        "right": {
            "weapon": [(7, 0, blade), (7, 1, blade), (7, 2, blade), (7, 3, hilt), (7, 4, hand), (7, 5, hilt)],
            "raise": [(6, 0, edge), (6, 1, blade), (7, 2, hilt), (7, 3, hand), (7, 4, hilt)],
            "strike": [(6, 4, hand), (7, 3, hilt), (7, 4, hilt), (7, 5, hilt), (8, 4, blade), (9, 4, blade),
                       (10, 4, blade), (11, 4, blade), (12, 4, edge)],
            "hand": hand,
        },
        "down": {
            "weapon": [(7, 1, blade), (7, 2, blade), (7, 3, hilt), (7, 4, hand), (7, 5, hilt)],
            "raise": [(7, 0, blade), (7, 1, blade), (7, 2, hilt), (7, 3, hand), (7, 4, hilt)],
            "strike": [(7, 3, hilt), (7, 4, hand), (6, 5, hilt), (5, 6, blade), (4, 7, edge)],
            "hand": hand,
        },
        "up": {
            "weapon": [(0, 1, blade), (0, 2, blade), (0, 3, hilt), (0, 4, hand), (0, 5, hilt)],
            "raise": [(0, 0, blade), (0, 1, blade), (0, 2, hilt), (0, 3, hand), (0, 4, hilt)],
            "strike": [(1, 4, hilt), (1, 5, hand), (1, 6, hilt), (1, 7, blade), (0, 7, edge)],
            "hand": hand,
        },
    }


LEGS = king.LEGS


def figure(name, look, colors, mask, right, down, up, weapon=None, legs=None, wings=("w", "W")):
    """`wings`: the letters her wings are drawn in, beating as she walks and draws back her sword."""
    fig = king.figure(name, look, colors, mask, right, down, up, weapon=weapon or sword(), legs=legs or LEGS,
                      wings=wings)
    # eyes of their own colour where a figure gives them (king.figure paints them black)
    if "g" in colors:
        fig["colors"]["g"] = colors["g"]
    return fig


# The Vaelith: a flat ring of gold light over honey-gold hair, white wings folded behind her,
# blue-silver mail under a violet surcoat with a gold belt, a steel sword with a gold hilt.
VAELITH_LOOK = figure(
    "Vaelith", None,
    {"o": 0xFFF6C0, "O": 0xF0C850, "h": 0xE8A848, "H": 0xA8702A, "w": 0xFFFFFF, "W": 0x9CAAD4,
     "a": 0xB8C4E0, "A": 0x7C88AC, "t": 0xFFC830, "c": 0x7A44D8, "C": 0x4E2A9C, "l": 0x4A3C5C,
     "b": 0xEAF4FF, "B": 0x9FB8DC, "k": 0xFFC830},
    {"c": ("main", 1), "C": ("main", 2), "t": ("accent", 1)},
    [".OooO...",
     "whhhhh..",
     "whsgsg..",
     "WHhsss..",
     "Waaccaa.",
     "W.ttt...",
     ".cccCc.."],
    [".OoooO..",
     ".hhhhh..",
     "wsgsgsw.",
     "WHsssHW.",
     "aacccaa.",
     "W.ttt.W.",
     ".cCcCc.."],
    ["..OoooO.",
     "..hhhhh.",
     "..hhhhh.",
     ".wHhhhHw",
     ".wWcacWw",
     "..WwtwW.",
     "..cCcCc."],
)

# The Dawn Herald: no halo but a white veil held by a gold circlet set with a sun-stone, copper
# hair in a long braid falling out of it,
# a rose robe to the feet under a white-gold sash, small peach wings seen low at her sides and on
# her back, a sword of pale rose-gold.
DAWN = figure(
    "Dawn Herald", "herald",
    {"v": 0xFFF6EC, "V": 0xD8C4B4, "r": 0xFFD860, "R": 0xF06A30, "h": 0xF08C48, "H": 0xB45A28, "f": 0xE8506E, "F": 0xA82C4C,
     "t": 0xFFF4D8, "w": 0xFFD8C8, "W": 0xF0A0A0, "l": 0x8A5030,
     "b": 0xFFF0E0, "B": 0xF0B090, "k": 0xFFB070},
    {"f": ("main", 1), "F": ("main", 2), "t": ("accent", 0)},
    ["..vvv...",
     ".vrRrv..",
     ".vsgsg..",
     "vhssss..",
     "hfftfff.",
     "h.ftf...",
     ".fffFf.."],
    ["..vvv...",
     ".vrRrv..",
     "vsgsgsv.",
     "VhsssHV.",
     "ffftfff.",
     "w.ftf.w.",
     ".fFfFf.."],
    ["...vvv..",
     "..vrrrv.",
     "..vvvvv.",
     "..VvhvV.",
     ".wffhffw",
     "..Wfhfw.",
     "..fFhFf."],
)

# Ravenwing: a crow knight. A crest of black feathers over a closed helm with a bone beak and one
# red eye, a mantle of black feathers for wings over the shoulders, black plate, a crimson sash, a
# dark blade.
RAVEN = figure(
    "Ravenwing", "raven",
    {"m": 0x34344A, "M": 0x16161E, "v": 0x5A5E74, "e": 0xFF2A3A, "p": 0xD8D0BC, "P": 0x8A8478,
     "a": 0x44465A, "c": 0xB41E34, "C": 0x701424, "l": 0x1C1C24, "s": 0x44465A,
     "b": 0x9098B0, "B": 0x4C5268, "k": 0xC8CCD8},
    {"c": ("main", 1), "C": ("main", 2), "m": ("accent", 2), "M": ("accent", 3)},
    [".mmm....",
     "mvvvv...",
     "mvvvepp.",
     "mmvvvP..",
     "mmacca..",
     "M.aCa...",
     ".MmmmM.."],
    ["..mmm...",
     ".mvvvm..",
     ".vevev..",
     "mmvpvmm.",
     "mmaccmm.",
     "M.aCa.M.",
     ".MmMmM.."],
    ["...mmm..",
     "..mmmmm.",
     ".mmmmmmm",
     ".mMmmmMm",
     ".mMmcmMm",
     "..MmcmM.",
     "..mMmMm."],
    wings=("m", "M"),
)

# The Storm Valkyrie: her wings are her helm's, white and swept back from a steel helm over white
# braids, a breastplate of steel blue, a storm-blue cape down her back, a belt of lightning, a blade
# of lightning-white.
STORM = figure(
    "Storm Valkyrie", "valkyrie",
    {"i": 0xC8D4E8, "I": 0x7888A8, "w": 0xFFFFFF, "W": 0x9CAAD4, "h": 0xF4F8FF, "H": 0xB8C4DC,
     "a": 0x9CB4D4, "A": 0x5C7098, "c": 0x2C4CB0, "C": 0x1A2C70, "t": 0x60E0FF, "l": 0x283040,
     "b": 0xF0FCFF, "B": 0x80D8FF, "k": 0x60E0FF},
    {"c": ("main", 1), "C": ("main", 2), "t": ("accent", 0)},
    ["w.iii...",
     "wiiiiI..",
     "Wisgsg..",
     ".hssss..",
     "caaaaaa.",
     "c.ttt...",
     "C.aaAa.."],
    ["w.iii.w.",
     "wiiiiiw.",
     ".sgsgs..",
     "hHsssHh.",
     "caaAaac.",
     "c.ttt.c.",
     "CaAaAaC."],
    [".w.iii.w",
     ".wiiiiiw",
     "..iIiIi.",
     "..hhhhh.",
     ".ccchccc",
     "..cchcc.",
     "..cCcCc."],
    wings=(),
)

# The Hollow Seraph: what the Apex's last phase leaves. A broken violet halo over a deep hood with
# nothing inside but the dark and one violet eye, wings of the void flecked with stars, a robe of
# night that trails off into wisps where feet should be.
VOID = figure(
    "Hollow Seraph", "seraph",
    {"o": 0xE0B0FF, "O": 0x9A50F0, "q": 0x4A3478, "Q": 0x241840, "v": 0x0A0612, "e": 0xE0A0FF,
     "x": 0xFFFFFF, "w": 0x2C1C48, "W": 0x140C26, "c": 0x2C1E4A, "C": 0x160E28, "t": 0xB070FF,
     "s": 0x5C4880, "b": 0xD8C0FF, "B": 0x8A60D0, "k": 0xB070FF},
    {"c": ("main", 1), "C": ("main", 2), "q": ("accent", 1), "Q": ("accent", 2), "t": ("accent", 0)},
    [".O.oO...",
     "wqqqqq..",
     "wqvvve..",
     "WqQvvv..",
     "xqcccq..",
     "W.ctc...",
     ".cccCc.."],
    [".O.oO...",
     ".qqqqq..",
     "wqvevqw.",
     "WqvvvqW.",
     "qqcccqq.",
     "x.ctc.W.",
     ".cCcCc.."],
    ["..O.oO..",
     "..qqqqq.",
     "..qQqQq.",
     ".wqqqqqw",
     ".xWqtqWw",
     "..WwcwW.",
     "..cCcCc."],
    legs={"right": ["..C.C...", "...CC..."], "down": ["..C..C..", "...C....", "....C..."],
          "up": ["...C..C.", "....C...", ".....C.."]},
    wings=("w", "W", "x"),
)

SMALL = [DAWN, RAVEN, STORM, VOID]


# --- the Apex Sovereign, 16 by 16 ------------------------------------------------------------------
# Vaelith as the Crucible's summit knew her, at the classes' proportions (a head half the figure's
# width): her silhouette is the wings, spread wide behind her (where the other great skins are a
# robe, a mantle, a frame): white feathers edged in gold, burning at their tips. A crown of three
# stars over long gold hair, gilt plate over a violet tabard, a lance of light.

APEX_MATERIALS = {
    # the wings' white feathers
    "w": [(255, 255, 255), (236, 238, 250), (196, 204, 232), (132, 140, 180)],
    # their gold edges and the plate's gilt (the accent)
    "p": [(255, 240, 160), (240, 196, 72), (176, 132, 40), (110, 76, 22)],
    # the plate
    "a": [(250, 250, 255), (214, 220, 236), (160, 168, 196), (100, 106, 136)],
    # the tabard (the main dye)
    "c": [(176, 132, 255), (122, 68, 216), (78, 42, 156), (44, 22, 96)],
    # face and hands
    "s": [(255, 230, 180), (255, 201, 122), (206, 150, 86), (140, 96, 52)],
    # long gold hair
    "h": [(255, 246, 200), (255, 226, 140), (214, 176, 92), (150, 116, 52)],
    # boots, and the eyes
    "d": [(84, 70, 104), (52, 42, 70), (32, 26, 46), (14, 10, 22)],
}
APEX_GLOWS = {
    # the stars of her crown and the lance's light
    "o": (255, 244, 190),
    "x": (255, 255, 255),
    # the burning tips of her wings
    "f": (255, 150, 60),
    "y": (255, 214, 110),
}
APEX_MASK = {"c": "main", "p": "accent"}


def lance(x, top, length):
    """A lance of light standing at column x from row `top`: its bright head, a gold shaft."""
    return [(x, top, "x"), (x, top + 1, "o")] + [(x, y, "p") for y in range(top + 2, min(16, top + length))]


APEX = {
    "right": {
        "stand": [
            "......o.o.o.....",
            "......ooooo.....",
            "f....hhhhhhh....",
            "ywp.hhhhhhhh....",
            "wwwphhssssds....",
            ".wwwphhsssss....",
            "fwwwwhhssss.....",
            "ywwwwphhaaa.....",
            ".wwwwpaaaaaaa...",
            "..wwwpaapaass...",
            "..wwwppaaaaa....",
            "...wwpcccccc....",
            "....ppccccccc...",
            ".....ccccccccc..",
            ".....cccccccc...",
            "......ddd..dd...",
        ],
        "hold": lance(13, 1, 11),
        "raise": lance(13, 0, 9),
        "strike": [(11, 9, "ss"), (13, 9, "pppppp"), (19, 9, "o"), (20, 9, "x"), (21, 9, "y")],
        "steps": [
            [".....cccccccc...", ".....dd....dd..."],
            [".....cccccccc...", "......ddddd....."],
        ],
    },
    "down": {
        "stand": [
            "......o.o.o.....",
            ".....ooooooo....",
            "f...hhhhhhhh...f",
            "yw.hhhhhhhhhh.wy",
            "wwphhsssssshhpww",
            "wwphhsdssdshhpww",
            "fwwphssssssh.pwf",
            "ywwphhssssh.pwwy",
            ".wwwpaapppaapww.",
            ".wwwsaaaaaaaswww",
            "..wwpaaapaaapww.",
            "...wpcccccccpw..",
            "....pccccccccp..",
            ".....ccccccc....",
            ".....ccc.ccc....",
            ".....ddd.ddd....",
        ],
        "hold": lance(14, 1, 9),
        "raise": lance(14, 0, 9),
        "strike": [(14, 10, "p"), (14, 11, "p"), (14, 12, "p"), (14, 13, "o"), (14, 14, "x"), (14, 15, "y")],
        "steps": [
            [".....ccc.ccc....", ".....dd...dd...."],
            [".....ccc.ccc....", "......dd.dd....."],
        ],
    },
    "up": {
        "stand": [
            ".....o.o.o......",
            "....ooooooo.....",
            "f...hhhhhhhh...f",
            "yw.hhhhhhhhhh.wy",
            "wwphhhhhhhhhhpww",
            "wwwphhhhhhhhpwww",
            "fwwwphhhhhhpwwwf",
            "ywwwwphhhhpwwwwy",
            ".wwwwwphhpwwwww.",
            ".swwwwwpwwwwwws.",
            "..wwwwwpwwwwww..",
            "...wwwpcppwww...",
            "....wpccccpw....",
            ".....ccccccc....",
            ".....ccc.ccc....",
            ".....ddd.ddd....",
        ],
        "hold": lance(1, 1, 9),
        "raise": lance(1, 0, 9),
        # swung down past her side, as the classes' blows are seen from behind (over her wing it
        # was lost in its gold)
        "strike": [(1, 10, "p"), (1, 11, "p"), (1, 12, "p"), (1, 13, "o"), (1, 14, "x"), (1, 15, "y")],
        "steps": [
            [".....ccc.ccc....", ".....dd...dd...."],
            [".....ccc.ccc....", "......dd.dd....."],
        ],
    },
}

for _way, _d in APEX.items():
    assert len(_d["stand"]) == 16 and all(len(r) == 16 for r in _d["stand"]), (_way, [len(r) for r in _d["stand"]])
    assert all(len(r) == 16 for s in _d["steps"] for r in s), _way

BIG = [(APEX, APEX_MATERIALS, APEX_GLOWS, APEX_MASK)]


def big_sheet(mask=False):
    out = Image.new("RGBA", (passkins.CELL * 7, passkins.CELL * 3 * len(BIG)), (0, 0, 0, 0))
    for i, (look, materials, glows, dyes) in enumerate(BIG):
        out.paste(monk.big_block(look, materials, glows, dyes, mask), (0, i * passkins.CELL * 3))
    return out


# --- the wings' icons ------------------------------------------------------------------------------

ICON = 16
# the Descent's colour by tier (the server's Player.DescentColors)
DESCENT_COLORS = [0xD8CCB8, 0xF4F6FF, 0xE0A870, 0xDCE8FF, 0xFFD050, 0xFF9A70, 0xFFE890, 0xA890FF, 0xFF8A3C]
# the feathers by tier: (lit, base, shadow)
FEATHERS = [
    ((214, 206, 192), (168, 158, 144), (112, 104, 94)),     # Fledgling: downy grey
    ((255, 255, 255), (226, 230, 242), (170, 178, 204)),    # Dovewing: white
    ((238, 196, 136), (176, 120, 66), (110, 70, 36)),       # Hawkwing: barred brown
    ((250, 252, 255), (196, 206, 224), (126, 136, 162)),    # Silver
    ((255, 240, 160), (232, 186, 64), (150, 104, 30)),      # Gilded
    ((255, 214, 190), (244, 146, 132), (176, 84, 96)),      # the Dawn: rose
    ((255, 250, 220), (255, 226, 130), (214, 164, 56)),     # the Sunlit Choir: gold and white
    ((120, 120, 220), (64, 58, 150), (34, 28, 90)),         # the Starlit Host: night blue
    ((255, 250, 230), (255, 214, 110), (230, 140, 40)),     # the Apex: gold, burning
]
# one wing (the left; the right is its mirror), 7 wide: 'l' lit, 'm' the feather, 'd' shadow,
# 'b' the bars across the hawk's
WING = [
    "ll.....",
    "lml....",
    "lmml...",
    "mmmml..",
    "mmmmml.",
    "dmmmmml",
    "dmdmmmm",
    "d.dmdmm",
    "..d.dmm",
    "....d.m",
]
WING_AT = (0, 4)


def icon(tier):
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    glow = monk.hexc(DESCENT_COLORS[tier])
    lit, base, shadow = FEATHERS[tier]
    # light round the halo from tier 5, wider from tier 7
    if tier >= 5:
        reach = 4.0 if tier < 7 else 6.0
        for y in range(ICON):
            for x in range(ICON):
                d = math.hypot(x - 7.5, y - 5.0)
                if d < reach:
                    img.putpixel((x, y), glow + (int(100 * (1 - d / reach)),))
    shades = {"l": lit, "m": base, "d": shadow}
    wx, wy = WING_AT
    # the longest feathers grow from tier 3
    rows = (["l......"] if tier >= 3 else []) + WING
    if tier >= 3:
        wy -= 1
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            c = shades[ch]
            # the hawk's bars
            if tier == 2 and (x + y) % 3 == 0 and ch == "m":
                c = shadow
            # the Apex's feathers burn at their tips
            if tier == 8 and (x <= 1 or y >= len(rows) - 3):
                c = (255, 130, 50) if (x + y) % 2 else (255, 186, 80)
            for px in (wx + x, ICON - 1 - (wx + x)):
                if 0 <= wy + y < ICON:
                    img.putpixel((px, wy + y), c + (255,))
    # the halo between them: a flat ring of the Descent's colour, brighter with the tier
    ring = monk.mixc(glow, (255, 255, 255), 0.35)
    deep = monk.mixc(glow, (60, 40, 20), 0.35)
    for x, y, c in ((6, 1, ring), (7, 1, ring), (8, 1, ring), (9, 1, ring), (5, 2, deep), (10, 2, deep),
                    (6, 3, deep), (7, 3, deep), (8, 3, deep), (9, 3, deep)):
        img.putpixel((x, y), c + (255,))
    # the dull halo of the first tiers
    if tier < 2:
        for x, y in ((6, 1), (7, 1), (8, 1), (9, 1)):
            img.putpixel((x, y), monk.mixc(ring, (140, 140, 140), 0.4) + (255,))
    # the wings' roots meeting under the halo: a gem of the colour
    for x, y in ((7, 5), (8, 5), (7, 6), (8, 6)):
        img.putpixel((x, y), (glow if tier >= 2 else base) + (255,))
    img.putpixel((7, 5), (255, 255, 255, 255))
    # the Starlit Host's stars
    if tier == 7:
        for x, y in ((2, 7), (13, 9), (4, 10), (11, 6)):
            img.putpixel((x, y), (255, 255, 255, 255))
    # sparkles at tier 8
    if tier >= 8:
        for x, y in ((3, 1), (12, 13)):
            img.putpixel((x, y), (255, 255, 255, 255))
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= x + dx < ICON and 0 <= y + dy < ICON and img.getpixel((x + dx, y + dy))[3] < 200:
                    img.putpixel((x + dx, y + dy), (255, 220, 140, 200))
    return img


# --- the sheets ------------------------------------------------------------------------------------

# name, gold, sheet, index, size, look
SKINS = [(s["name"], 200, "vaelithSkins8", i, None, s["look"]) for i, s in enumerate(SMALL)] + [
    ("Apex Sovereign", 800, "vaelithSkins16", 0, passkins.SIZE, "sovereign")]


def put_block(path, block):
    """The Vaelith's block in a player sheet, replacing what was there (the sheet grown to hold it)."""
    sheet = Image.open(path).convert("RGBA")
    y = VAELITH_INDEX * 24
    if sheet.height < y + 24:
        grown = Image.new("RGBA", (sheet.width, y + 24), (0, 0, 0, 0))
        grown.paste(sheet, (0, 0))
        sheet = grown
    sheet.paste(Image.new("RGBA", (56, 24), (0, 0, 0, 0)), (0, y))
    sheet.paste(block, (0, y))
    sheet.save(path)


def main():
    me, me_mask = druid.paint(VAELITH_LOOK), druid.paint(VAELITH_LOOK, mask=True)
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
        druid.sub(o, "PlayerClassType", "0x%04x" % VAELITH)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        druid.sub(o, "SkinLook", look)
        if size:
            druid.sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Vaelith's skins sold at the Armoire: generated by tools/draw_vaelith.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Vaelith, {len(SKINS)} skins and 9 wings")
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
        # the Vaelith standing among the newer classes, as she'll be seen beside them
        players = Image.open(PLAYERS).convert("RGBA")
        row = Image.new("RGBA", (8 * 9, 24), (0, 0, 0, 0))
        for i, idx in enumerate((14, 20, 24, 30, VAELITH_INDEX, 18, 26, 28, 13)):
            row.paste(players.crop((0, idx * 24, 8, idx * 24 + 24)), (i * 8, 0))
        passkins.preview(row, root_ + "-beside" + ext, scale=8)


if __name__ == "__main__":
    main()
