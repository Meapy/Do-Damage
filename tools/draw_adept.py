"""Draws the Adept: its own 8 by 8 sprite, its skins sold at the Armoire (four 8 by 8 at 200 gold, a
16 by 16 at 800), each with the dye mask that lets cloth and dyes colour it, and its quills' icons
(the glyphs, tier 0 to 8).

    python tools/draw_adept.py [--preview <png>]

  Adept                  dark teal hair with a white feather tucked behind the ear, a sapphire coat
                         with a gold collar and belt, a great white quill with a nib of light
  Ink Scholar            a flat black scholar's cap with a gold tassel, a white ruff, an ink-black
                         gown over violet, a raven's quill
  Crimson Archivist      a bob of red hair under a gold band, a burgundy coat, a satchel of scrolls,
                         a phoenix quill
  Ley Wanderer           a green cap with a pheasant's feather, a moss coat and a long scarf of ley
                         light, a quill that glows green
  Moonlit Scribe         long silver hair with a crescent clip, a lavender robe with a white sash, a
                         quill of moonlight
  Star Cartographer      (16 by 16) a wide, tall midnight hat strewn with gold stars, its brim over
                         two bright eyes, a robe that is a map of the night hemmed in gold, and a
                         quill as tall as they are, starlight at its nib

They're drawn in the classes' own layout, as the Monk's are (tools/draw_monk.py, whose `figure`
and `big_block` draw these too): five-wide faces with black eyes, the classes' skin colour, two
tones a material, the weapon down column 7 (column 0 from behind).

The quills' icons: a feather lying from the upper right to its nib at the lower left, in the colour
its line is drawn in (the server's `Player.QuillColors`), plain wood and horn at first (T0-T2), a
silver ferrule (T3-T5), then gold with light at the nib (T6-T8).

Outputs (generated, don't edit):
- the Adept's block (index 29) in the client's doomed/images/players.png and playersMask.png;
- AdeptSkins8x8.png, AdeptSkins16x16.png and their masks, and AdeptQuills16x16.png, in the client's
  custom/images, registered for the Rust client by tools/gen_rs_manifest.py ("adeptSkins8",
  "adeptSkins16", "adeptQuills16x16");
- AdeptSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML).
Type codes 0xE205 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue, and the
icons large.
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_druid as druid  # noqa: E402
import draw_monk as monk  # noqa: E402
import draw_pass_skins as passkins  # noqa: E402

ROOT, ASSETS, IMAGES = monk.ROOT, monk.ASSETS, monk.IMAGES
ADEPT_INDEX = 29
OUT_8 = os.path.join(IMAGES, "AdeptSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "AdeptSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "AdeptSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "AdeptSkinsMask16x16.png")
OUT_ICONS = os.path.join(IMAGES, "AdeptQuills16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "AdeptSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "AdeptSkins.xml")]
ADEPT = 0xD251
FIRST_TYPE = 0xE205


def quill(hand="s"):
    """The quill in each pose: 'f' the feather, 'F' its shaded side, 'n' the nib's light, 'i' the
    line it has just drawn."""
    return {
        "right": {
            "weapon": [(7, 1, "f"), (7, 2, "f"), (7, 3, "F"), (7, 4, hand), (7, 5, "n")],
            "raise": [(6, 0, "f"), (7, 0, "f"), (7, 1, "F"), (7, 2, "F"), (7, 3, hand), (7, 4, "n")],
            "strike": [(6, 4, hand), (7, 4, hand), (7, 3, "F"), (7, 2, "f"), (6, 2, "f"), (8, 5, "F"), (9, 5, "n"),
                       (10, 4, "n"), (11, 3, "i"), (11, 2, "i"), (10, 1, "i")],
        },
        "down": {
            "weapon": [(7, 1, "f"), (7, 2, "f"), (7, 3, "F"), (7, 4, hand), (7, 5, "n")],
            "raise": [(7, 0, "f"), (7, 1, "F"), (7, 2, "F"), (7, 3, hand), (7, 4, "n")],
            "strike": [(7, 3, "f"), (7, 4, "F"), (6, 5, hand), (5, 6, "n"), (4, 7, "n"), (3, 7, "i"), (2, 6, "i")],
        },
        "up": {
            "weapon": [(0, 1, "f"), (0, 2, "f"), (0, 3, "F"), (0, 4, hand), (0, 5, "n")],
            "raise": [(0, 0, "f"), (0, 1, "F"), (0, 2, "F"), (0, 3, hand), (0, 4, "n")],
            "strike": [(0, 4, "f"), (0, 3, "F"), (0, 2, hand), (0, 1, "n"), (1, 0, "n"), (2, 0, "i"), (3, 0, "i")],
        },
    }


def figure(name, colors, mask, right, down, up):
    base = {"f": 0xFFFFFF, "F": 0xC4D0E4, "n": 0x7AF0FF, "i": 0x40C0FF, "l": 0x2A2430}
    return monk.figure(name, None, dict(base, **colors), mask, right, down, up, quill())


ADEPT_LOOK = figure(
    "Adept",
    {"h": 0x2E7A86, "H": 0x1C4C5A, "c": 0x2E62D0, "C": 0x1C3C8C, "y": 0xF8CC50, "Y": 0xB8842A},
    {"c": ("main", 1), "C": ("main", 2), "y": ("accent", 0), "Y": ("accent", 2)},
    ["f.hhh...",
     "fhhhhh..",
     ".hsgsg..",
     ".Hssss..",
     "cccyycc.",
     "s.YyY...",
     ".cccCc.."],
    ["f.hhh...",
     "fhhhhh..",
     ".sgsgs..",
     ".sssss..",
     "ccyyycc.",
     "s.YyY...",
     ".cCcCc.."],
    ["...hhh.f",
     "..hhhhhf",
     "..hhhhh.",
     "..HhHhH.",
     ".ccccccc",
     "...YyY.s",
     "..cCcCc."])

SCHOLAR = figure(
    "Ink Scholar",
    {"h": 0x2C2A3A, "H": 0x16141E, "y": 0xF8CC50, "r": 0xF6F6FF, "c": 0x34323F, "C": 0x1C1A26,
     "v": 0x8A4AE0, "V": 0x5A2AA0, "k": 0x7A4A28, "f": 0x4A4866, "F": 0x2A2840, "n": 0xC890FF, "i": 0x9050F0},
    {"c": ("main", 1), "C": ("main", 2), "v": ("accent", 1), "V": ("accent", 2)},
    ["hhhhhhh.",
     "yHHHHH..",
     "yksgsg..",
     ".kssss..",
     "ccrrrcc.",
     "s.vVv...",
     ".cvvCc.."],
    ["hhhhhhh.",
     "yHHHHH..",
     "ysgsgs..",
     ".sssss..",
     "ccrrrcc.",
     "s.vVv...",
     ".cCvCc.."],
    [".hhhhhhh",
     "..HHHHHy",
     "..kkkkky",
     "..kkkkk.",
     ".ccrrrcc",
     "...cCc.s",
     "..cCcCc."])

ARCHIVIST = figure(
    "Crimson Archivist",
    {"h": 0xE8502A, "H": 0xA02C18, "y": 0xFFD850, "c": 0x9A2440, "C": 0x5E1428, "w": 0xF2E4C0,
     "W": 0xB89A64, "f": 0xFFB040, "F": 0xE86020, "n": 0xFFF0A0, "i": 0xFF8A30},
    {"c": ("main", 1), "C": ("main", 2), "w": ("accent", 0), "W": ("accent", 2)},
    ["..hhh...",
     ".hyyyy..",
     "hhsgsg..",
     "hHssss..",
     "ccwcccc.",
     "s.cwW...",
     ".cccWw.."],
    ["..hhh...",
     ".yyyyy..",
     "hsgsgsh.",
     "HsssssH.",
     "cwccccc.",
     "s.wcC...",
     ".cCwWc.."],
    ["...hhh..",
     "..yyyyy.",
     ".hhhhhhh",
     ".HhhhhhH",
     ".cccccwc",
     "...cwc.s",
     "..WwcCc."])

WANDERER = figure(
    "Ley Wanderer",
    {"h": 0x4E9A48, "H": 0x2E662E, "r": 0xE05A2A, "k": 0x6A4020, "c": 0x7A8A44, "C": 0x4C5A2A,
     "t": 0x6AFFB0, "T": 0x2EC07E, "f": 0xB0FFD8, "F": 0x50D0A0, "n": 0xFFFFFF, "i": 0x6AFFB0},
    {"c": ("main", 1), "C": ("main", 2), "h": ("accent", 1), "H": ("accent", 2)},
    ["r.hhh...",
     "rhhhhhh.",
     ".ksgsg..",
     ".kssss..",
     "tttttcc.",
     "T.CcC...",
     "T.cccc.."],
    ["r.hhh...",
     "rhhhhh..",
     ".sgsgs..",
     ".sssss..",
     "cttttcc.",
     "s.tCc...",
     ".cTcCc.."],
    ["...hhh.r",
     "..hhhhhr",
     "..kkkkk.",
     "..kkkkk.",
     ".ccttttt",
     "...cCc.T",
     "..cCccT."])

MOONLIT = figure(
    "Moonlit Scribe",
    {"h": 0xEEF2FF, "H": 0xB0BCE0, "y": 0xFFE890, "c": 0xB08AF0, "C": 0x7452B4, "w": 0xFFFFFF,
     "W": 0xC8CCE8, "f": 0xE0E8FF, "F": 0x98A8E8, "n": 0xFFF8D0, "i": 0xC8D0FF},
    {"c": ("main", 0), "C": ("main", 2), "w": ("accent", 0), "W": ("accent", 2)},
    ["..hhh...",
     ".hhhyh..",
     "hhsgsg..",
     "hhssss..",
     "hHccccc.",
     "Hswww...",
     ".cccCc.."],
    ["..hhh...",
     ".hhhyh..",
     "hsgsgsh.",
     "hsssssh.",
     "HcccccH.",
     "s.wWw...",
     ".cCwCc.."],
    ["...hhh..",
     "..hhhhh.",
     ".hhhhhhh",
     ".hhhhhhh",
     ".chHhHhc",
     "...hHh.s",
     "..cCcCc."])

SMALL = [SCHOLAR, ARCHIVIST, WANDERER, MOONLIT]

# --- the Star Cartographer, 16 by 16 --------------------------------------------------------------

STAR_MATERIALS = {
    # the midnight hat and robe (the main dye)
    "n": [(104, 122, 214), (58, 70, 156), (36, 42, 104), (20, 22, 60)],
    # gold: the stars, the hems and the hat's band (the accent)
    "g": [(255, 246, 176), (250, 206, 84), (190, 138, 42), (116, 82, 22)],
    # skin
    "k": [(255, 226, 172), (255, 201, 122), (206, 150, 86), (140, 96, 52)],
    # the quill's white feather
    "f": [(255, 255, 255), (232, 238, 252), (176, 190, 224), (112, 126, 166)],
    # the boots and the quill's shaft
    "d": [(118, 92, 72), (80, 60, 48), (52, 38, 32), (28, 20, 18)],
}
STAR_GLOWS = {"e": (0, 0, 0), "x": (255, 255, 255), "c": (120, 240, 255), "q": (206, 250, 255), "o": (255, 220, 110)}
STAR_MASK = {"n": "main", "g": "accent"}


def tall_quill(x, hand):
    """The great quill standing at column x: its feather above, the hand, the nib's starlight below."""
    return [(x, 1, "f"), (x - 1, 2, "ff"), (x - 1, 3, "ff"), (x - 1, 4, "ff"), (x - 1, 5, "ff"), (x, 6, "f"), (x, 7, "f"),
            (x, 8, "d"), (x, 9, "d"), (x, hand, "k"), (x, 11, "d"), (x, 12, "d"), (x, 13, "c"), (x, 14, "x")]


CARTOGRAPHER = {
    "right": {
        "stand": [
            "...nnn..........",
            "..nnnnnn........",
            "..nn.nnnnn......",
            ".....nnongn.....",
            "....nnnnnnnn....",
            "....gggggggg....",
            "..nnnnnnnnnnnn..",
            ".....kkekkek....",
            ".....kkekkek....",
            ".....kkkkkkk....",
            "....ggggggggg...",
            "...nnnnnnnnnnn..",
            "...nnonnnnnnnk..",
            "....nnnnnonnn...",
            "...nnnonnnnnnn..",
            "...ggggggggggg..",
        ],
        "hold": tall_quill(14, 10),
        "raise": [(13, 0, "ff"), (13, 1, "ff"), (13, 2, "ff"), (13, 3, "ff"), (14, 4, "f"), (14, 5, "d"), (14, 6, "d"),
                  (14, 7, "k"), (14, 8, "k"), (14, 9, "d"), (14, 10, "c"), (14, 11, "x")],
        "strike": [(13, 11, "nnk"), (14, 6, "ff"), (14, 7, "ff"), (15, 8, "ff"), (15, 9, "ff"), (16, 10, "d"), (17, 12, "d"),
                   (18, 13, "x"), (19, 13, "c"), (20, 12, "q"), (21, 11, "c"), (22, 9, "q"), (22, 7, "c"), (21, 5, "c"),
                   (19, 4, "c")],
        "steps": [
            ["...nnnonnnnnnn..", "....dd.....dd..."],
            ["...nnnonnnnnnn..", "......dddd......"],
        ],
    },
    "down": {
        "stand": [
            "......nnn.......",
            ".....nnnnnn.....",
            ".....nnnonnn....",
            "....nnnnnnnn....",
            "....nnognnnn....",
            "....gggggggg....",
            ".nnnnnnnnnnnnnn.",
            "....kekkkkek....",
            "....kekkkkek....",
            "....kkkkkkkk....",
            "...gggggggggg...",
            "..nnnnnnnnnnnn..",
            "..knnonnnnnnnk..",
            "...nnnnnnonnn...",
            "..nnnonnnnnnnn..",
            "..gggggggggggg..",
        ],
        "hold": tall_quill(14, 10),
        "raise": [(13, 0, "ff"), (13, 1, "ff"), (13, 2, "ff"), (14, 3, "f"), (14, 4, "d"), (14, 5, "d"), (14, 7, "d"),
                  (14, 8, "k"), (14, 9, "d"), (14, 10, "c"), (14, 11, "x")],
        "strike": [(13, 6, "ff"), (13, 7, "ff"), (12, 8, "ff"), (12, 9, "ff"), (11, 10, "d"), (10, 11, "k"), (9, 12, "d"),
                   (8, 13, "c"), (7, 14, "xc"), (5, 14, "qc"), (4, 13, "c")],
        "steps": [
            ["..nnnonnnnnnnn..", "...dd......dd..."],
            ["..nnnonnnnnnnn..", "....dd....dd...."],
        ],
    },
    "up": {
        "stand": [
            ".......nnn......",
            ".....nnnnnn.....",
            "....nnnonnn.....",
            "....nnnnnnnn....",
            "....nnnngonn....",
            "....gggggggg....",
            ".nnnnnnnnnnnnnn.",
            "....dddddddd....",
            "....dddddddd....",
            ".....dddddd.....",
            "...gggggggggg...",
            "..nnnnnnnnnnnn..",
            "..knnnonnnnonk..",
            "...nnnnnnonnn...",
            "..nnonnnnnnnnn..",
            "..gggggggggggg..",
        ],
        "hold": [(1, 1, "f"), (1, 2, "ff"), (1, 3, "ff"), (1, 4, "ff"), (1, 5, "ff"), (1, 7, "f"), (1, 8, "d"), (1, 9, "d"),
                 (1, 10, "k"), (1, 11, "d"), (1, 12, "d"), (1, 13, "c"), (1, 14, "x")],
        "raise": [(1, 0, "ff"), (1, 1, "ff"), (1, 2, "ff"), (1, 3, "f"), (1, 4, "d"), (1, 5, "d"), (1, 7, "d"), (1, 8, "k"),
                  (1, 9, "d"), (1, 10, "c"), (1, 11, "x")],
        "strike": [(1, 7, "f"), (1, 8, "ff"), (1, 9, "ff"), (1, 10, "k"), (1, 5, "d"), (1, 4, "d"), (2, 3, "c"), (2, 2, "x"),
                   (3, 1, "q"), (4, 0, "c"), (11, 0, "c")],
        "steps": [
            ["..nnonnnnnnnnn..", "...dd......dd..."],
            ["..nnonnnnnnnnn..", "....dd....dd...."],
        ],
    },
}
for _way, _d in CARTOGRAPHER.items():
    assert len(_d["stand"]) == 16 and all(len(_r) == 16 for _r in _d["stand"]), _way
    assert all(len(_r) == 16 for _s in _d["steps"] for _r in _s), _way

# name, gold, sheet, index, size
SKINS = [(s["name"], 200, "adeptSkins8", i, None) for i, s in enumerate(SMALL)] + [
    ("Star Cartographer", 800, "adeptSkins16", 0, passkins.SIZE)]

# --- the quills' icons ----------------------------------------------------------------------------

ICON = 16
# the line's colour by tier (the server's Player.QuillColors)
QUILL_COLORS = [0xC8D8FF, 0x8FE0C8, 0xFFB870, 0x70C8FF, 0xC890FF, 0xFF80B0, 0x70FFD0, 0xFFD860, 0xB8A0FF]
# the feather, its spine 'r' from the tip (upper right) to the ferrule 'm' and the nib 'n'; 'a' its
# lit vane, 'b' its shaded one
FEATHER = [
    "............aaa.",
    "..........aaaar.",
    "........aaaaarb.",
    ".......aaaaarbb.",
    ".......aaaarbbb.",
    ".....aaaaarbbb..",
    ".....aaaarbbb...",
    "....aaaarbbbb...",
    "....aaarbbb.....",
    "....aarbbb......",
    "....arbb........",
    "....r...........",
    "...m............",
    "..mM............",
    ".nM.............",
    "n...............",
]
METAL = [((170, 124, 78), (104, 70, 40))] * 3 + [((232, 240, 250), (130, 146, 170))] * 3 + [((255, 232, 130), (186, 130, 36))] * 3


def icon(tier):
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    color = monk.hexc(QUILL_COLORS[tier])
    white = (255, 255, 255)
    metal, dull = METAL[tier]
    tones = {
        "a": monk.mixc(color, white, 0.35), "b": monk.mixc(color, (24, 24, 60), 0.3), "r": monk.mixc(color, white, 0.85),
        "m": metal, "M": dull, "n": (40, 36, 50) if tier < 3 else monk.mixc(color, white, 0.5),
    }
    for y, row in enumerate(FEATHER):
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), tones[ch] + (255,))
    # the vane's bars, closer with each kind; from tier 6 gold ones
    bar = (255, 226, 120) if tier >= 6 else monk.mixc(color, (24, 24, 60), 0.45)
    for x, y in ((9, 3), (8, 4), (7, 5)) if tier < 3 else ((10, 2), (9, 3), (7, 5), (6, 6)) if tier < 6 else ((11, 1), (10, 2), (8, 4), (7, 5), (6, 7), (5, 8)):
        img.putpixel((x, y), bar + (255,))
    # the glyph it has just drawn, under the feather: a curl of its own light
    curl = [(2, 15), (4, 15), (6, 14)] + ([(8, 14), (10, 13)] if tier >= 3 else []) + ([(12, 12), (13, 10), (12, 11)] if tier >= 6 else [])
    for x, y in curl:
        img.putpixel((x, y), color + (255,))
    # light at the nib, and the last one's star
    if tier >= 6:
        img.putpixel((0, 15), white + (255,))
        img.putpixel((1, 14), white + (255,))
    if tier == 8:
        for x, y in ((2, 2), (1, 3), (3, 3), (2, 4)):
            img.putpixel((x, y), (255, 226, 120, 255))
        img.putpixel((2, 3), white + (255,))
    return img


# The untiered quills, in the cells after T8's (the looks 9 to 12 of Player.QuillColors), each its own
# feather. Their letters: 'a' 'A' the lit vane by the tip and by the root, 'b' 'B' the shaded one, 'r'
# the spine, 'm' 'M' the ferrule, 'n' the nib, 'k' 'K' what it writes, 'g' a trim.
UNTIERED = [
    # the Plumed Serpent's: a long crest feather that coils as it goes, green falling to red
    (["..........aaaa..",
      "........aaaagaa.",
      ".......aaarrbba.",
      "......aagrbbb.b.",
      "......aarbgb....",
      ".....aaarbb.....",
      ".....gaarbb.....",
      "......AArBg.....",
      ".......AArBB....",
      "......AAgrBB....",
      ".....AArrBB.....",
      "....AArBBg......",
      "...mr.BB........",
      "..mM........k...",
      ".nM..k...kk..k..",
      "n..kk.kkk...k..."],
     {"a": 0x58F088, "b": 0x189850, "A": 0xFF6048, "B": 0xA81C30, "r": 0xE8FFC0, "g": 0xFFD850, "m": 0xFFE070, "M": 0xB47820,
      "n": 0xFFFFE0, "k": 0x38E070}),
    # the Devil's Signature: a tattered wing feather, black run through with embers
    (["............g...",
      "..........aaag..",
      ".........aaar.g.",
      ".......aa.arb...",
      "......aaaarbb...",
      "......aagrbb....",
      ".....aa.arbbg...",
      "....AAAArbb.....",
      "....AAgrBB......",
      "...AA.ArB.g.....",
      "....AArBB.......",
      "....ArB.........",
      "...m..g...k.....",
      "..mM.....kKk....",
      ".nM...k.kKKk.k..",
      "n..k.kKkKKKkKk.."],
     {"a": 0x6A2430, "b": 0x34101C, "A": 0x8A2C28, "B": 0x4A1418, "r": 0xFF7030, "g": 0xFFB040, "m": 0xD8A030, "M": 0x7A4A18,
      "n": 0xFFE8A0, "k": 0xFF4A28, "K": 0xFFC040}),
    # Nevermore: a raven's flight feather, black with a violet sheen, over a pool of ink
    ([".............aa.",
      "...........aaaa.",
      ".........aaaarb.",
      "........gaaarbb.",
      ".......aaaarbbb.",
      "......gaaarbbb..",
      ".....aaaarbbbb..",
      ".....gaarbbbb...",
      "....AAArBBBB....",
      "....AArBBBB.....",
      "....ArBBB.......",
      "....rBB.........",
      "...m............",
      "..mM...kkkkk....",
      ".nM..kkKKkkkkk..",
      "nkkkkkkkkkkkk..."],
     {"a": 0x4A4470, "b": 0x1E1A30, "A": 0x3A3458, "B": 0x161222, "r": 0x8A80C0, "g": 0x8068E0, "m": 0xB8C0D8, "M": 0x606880,
      "n": 0xE0D8FF, "k": 0x241C3C, "K": 0x8068E0}),
    # the Last Archivist's: a swan's, cream and gold, with a small heart of its own
    (["..............a.",
      "...........aaaa.",
      ".........aaaaar.",
      "..kk.kk.aaaaarb.",
      ".kKkkkkaaaaarbb.",
      ".kkkkkaaaaarbbg.",
      "..kkkaaaaarbbg..",
      "...kaaaaarbbg...",
      "....AAAArBBg....",
      "....AAArBBg.....",
      "....AArBg.......",
      "....Arg.........",
      "...m............",
      "..mM............",
      ".nM..g..g..g....",
      "n..gg.gg.gg.g..."],
     {"a": 0xFFFFFF, "b": 0xE0D4C0, "A": 0xFFF6DC, "B": 0xD0BE9C, "r": 0xFFE9A8, "g": 0xFFC850, "m": 0xFFE070, "M": 0xB47820,
      "n": 0xFFFFFF, "k": 0xFF7890, "K": 0xFFD0D8}),
]
for _rows, _ in UNTIERED:
    assert len(_rows) == ICON and all(len(_r) == ICON for _r in _rows), [len(_r) for _r in _rows]


def untiered_icon(rows, tones):
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), monk.hexc(tones[ch]) + (255,))
    return img


def put_block(path, block):
    """The Adept's block in a player sheet, replacing what was there."""
    sheet = Image.open(path).convert("RGBA")
    y = ADEPT_INDEX * 24
    sheet.paste(Image.new("RGBA", (56, 24), (0, 0, 0, 0)), (0, y))
    sheet.paste(block, (0, y))
    sheet.save(path)


def main():
    adept, adept_mask = druid.paint(ADEPT_LOOK), druid.paint(ADEPT_LOOK, mask=True)
    put_block(monk.PLAYERS, adept)
    put_block(monk.PLAYERS_MASK, adept_mask)
    small = Image.new("RGBA", (56, 24 * len(SMALL)), (0, 0, 0, 0))
    small_mask = small.copy()
    for i, skin in enumerate(SMALL):
        small.paste(druid.paint(skin), (0, i * 24))
        small_mask.paste(druid.paint(skin, mask=True), (0, i * 24))
    small.save(OUT_8)
    small_mask.save(OUT_8_MASK)
    big = monk.big_block(CARTOGRAPHER, STAR_MATERIALS, STAR_GLOWS, STAR_MASK)
    big_mask = monk.big_block(CARTOGRAPHER, STAR_MATERIALS, STAR_GLOWS, STAR_MASK, mask=True)
    big.save(OUT_16)
    big_mask.save(OUT_16_MASK)
    icons = Image.new("RGBA", (ICON * (9 + len(UNTIERED)), ICON), (0, 0, 0, 0))
    for t in range(9):
        icons.paste(icon(t), (t * ICON, 0))
    for i, (rows, tones) in enumerate(UNTIERED):
        icons.paste(untiered_icon(rows, tones), ((9 + i) * ICON, 0))
    icons.save(OUT_ICONS)
    root = ET.Element("Objects")
    for i, (name, gold, sheet, index, size) in enumerate(SKINS):
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % (FIRST_TYPE + i), "id": name})
        druid.sub(o, "DisplayId", name)
        druid.sub(o, "Skin")
        druid.sub(o, "Class", "Skin")
        at = druid.sub(o, "AnimatedTexture")
        druid.sub(at, "File", sheet)
        druid.sub(at, "Index", index)
        druid.sub(o, "PlayerClassType", "0x%04x" % ADEPT)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        if size:
            druid.sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Adept's skins sold at the Armoire: generated by tools/draw_adept.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Adept, {len(SKINS)} skins and {9 + len(UNTIERED)} quills")
    if "--preview" in sys.argv:
        root_, ext = os.path.splitext(sys.argv[sys.argv.index("--preview") + 1])
        for name, sheet, mask, scale in (
                ("-8", monk_stack(adept, small), monk_stack(adept_mask, small_mask), 8), ("-16", big, big_mask, 6)):
            wide = Image.new("RGBA", (sheet.width * 2 + 8, sheet.height), (0, 0, 0, 0))
            wide.paste(sheet, (0, 0))
            wide.paste(druid.dyed(sheet, mask, (200, 40, 40), (240, 200, 60)), (sheet.width + 8, 0))
            passkins.preview(wide, root_ + name + ext, scale=scale)
        passkins.preview(icons, root_ + "-icons" + ext, scale=8)


def monk_stack(top, rest):
    out = Image.new("RGBA", (56, top.height + rest.height), (0, 0, 0, 0))
    out.paste(top, (0, 0))
    out.paste(rest, (0, top.height))
    return out


if __name__ == "__main__":
    main()
