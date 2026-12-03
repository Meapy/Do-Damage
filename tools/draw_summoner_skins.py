"""Draws the Summoner's skins sold at the Armoire: the Ashen Acolyte, 8 by 8 and free, and the
Pactbinder, 16 by 16 at 800 gold, each with the dye mask that lets cloth and dyes colour it.

    python tools/draw_summoner_skins.py [--preview <png>]

The Summoner itself (drPlayers index 17: a deep blue hood with eyes glowing in its dark, a red
sash, a tall staff tipped with light) stays as it is; both skins keep its shape, the face lost in
the hood:

  Ashen Acolyte   (free) a hood and robe of ash grey, ember eyes in the hood's dark, a soot-black
                  sash fastened with a live coal, a charred staff tipped with a smouldering ember
  The Pactbinder  (16 by 16, 800 gold) a hood crowned with two curling horns of bone, the face
                  lost in shadow but for two violet eyes, a robe of deep violet hemmed with gold
                  runes, chains crossing the chest locked by a glowing sigil, and a staff whose
                  iron cage holds a bound spirit's violet flame

The skins' effects (the Rust client's auras.rs, by their `<SkinLook>`) are kept quiet: the
Acolyte's faint ember glow underfoot and flakes of ash drifting up off it; the Pactbinder's
summoning circle of runes turning slowly under him and two bound wisps circling him.

The 8 by 8 figure is painted as the Druid's are (tools/draw_druid.py `paint`, laid out as
tools/draw_king.py `figure`), the 16 by 16 as the Realm Pass's skins are
(tools/draw_pass_skins.py `block`), through tools/draw_monk.py `big_block`. Dyes: a figure's
`mask` says which letters (8 by 8) or materials (16 by 16) are cloth: red the main dye, green the
accent.

Outputs (generated, don't edit):
- SummonerSkins8x8.png, SummonerSkins16x16.png and their masks in the client's custom/images,
  registered for the Rust client by tools/gen_rs_manifest.py ("summonerSkins8", "summonerSkins16");
- SummonerSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML).
Type codes 0xE270 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue.
"""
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
OUT_8 = os.path.join(IMAGES, "SummonerSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "SummonerSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "SummonerSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "SummonerSkinsMask16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "SummonerSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "SummonerSkins.xml")]
SUMMONER = 0xD24A
FIRST_TYPE = 0xE270


# --- the Ashen Acolyte, 8 by 8 --------------------------------------------------------------------
# Laid out as the Summoner's own sprite: the hood on top, its dark opening with two eyes, the robe
# across the frame with a hand at each end, the sash, the robe falling to a hem that walks; the
# staff held upright down the frame's edge (column 7, column 0 seen from behind). `h`/`H` the ash
# robe lit and in shadow, `v` the hood's dark, `e` the ember eyes and coal, `o` the soot sash.

ASHEN = king.figure(
    "Ashen Acolyte", "ashen",
    {"h": 0x9A96A2, "H": 0x5E5A68, "v": 0x1C1820, "e": 0xFF9A3C, "o": 0x34303A, "O": 0x1E1B22,
     "w": 0x4A382E, "c": 0x3A3034, "k": 0xFF7A2A},
    {"h": ("main", 1), "H": ("main", 2), "o": ("accent", 1), "O": ("accent", 2)},
    ["HHhhH...",
     ".HhhhH..",
     ".Hveve..",
     ".Hhhhh..",
     "HHhhhhH.",
     "s.ooeO..",
     ".HhhhH.."],
    ["..HhH...",
     ".HhhhH..",
     ".HeveH..",
     ".hhhhh..",
     "HHhhhHH.",
     "s.oeoO..",
     ".HhhhH.."],
    ["...hhh..",
     "..HhhhH.",
     "..HHhHH.",
     "..HhhhH.",
     ".HHhhhHH",
     "..oOOOo.",
     "..HhhhH."],
    weapon=druid.staff(top="k", head="c", rod="w", hand="s"),
    legs={"right": ["HhhHhhH.", ".HhhhhH."], "down": ["HhhhhhH.", "Hhhh.hH.", "Hh.hhhH."],
          "up": [".HhhhhhH", ".Hhh.hhH", ".Hhhh.hH"]},
)

SMALL = [ASHEN]


# --- the Pactbinder, 16 by 16 --------------------------------------------------------------------
# Drawn at the classes' proportions, the hood half the figure's width: two horns of bone curling
# up out of a charcoal hood, its opening dark but for violet eyes, a robe of deep violet (the main
# dye) hemmed and belted with gold runes (the accent), iron chains crossing the chest to a sigil
# that glows where they lock, and a dark staff crowned with an iron cage round a violet flame.

PACT_MATERIALS = {
    # the robe: deep violet
    "r": [(160, 120, 230), (104, 66, 176), (66, 40, 124), (38, 22, 80)],
    # gold: the runes at the hem, the belt, the cuffs
    "g": [(255, 240, 160), (238, 190, 70), (172, 124, 36), (104, 70, 20)],
    # the hood: charcoal with a violet cast
    "h": [(104, 96, 132), (64, 56, 92), (42, 36, 64), (22, 18, 38)],
    # the horns: old bone
    "n": [(250, 242, 224), (212, 198, 170), (154, 140, 116), (98, 88, 72)],
    # the dark inside the hood
    "v": [(54, 42, 76), (28, 22, 42), (18, 14, 28), (8, 6, 14)],
    # the chains and the staff's cage: iron
    "c": [(214, 218, 232), (152, 156, 174), (100, 104, 124), (60, 62, 80)],
    # the staff: dark wood
    "t": [(140, 104, 82), (96, 68, 52), (64, 44, 34), (38, 26, 20)],
    # hands
    "k": [(255, 226, 196), (240, 190, 152), (198, 140, 110), (142, 94, 78)],
    # boots
    "b": [(92, 84, 112), (58, 52, 76), (38, 34, 52), (22, 20, 32)],
}
PACT_GLOWS = {
    # the eyes, the sigil, the bound flame and its heart, a spark
    "o": (226, 190, 255),
    "s": (196, 120, 255),
    "p": (176, 100, 255),
    "f": (250, 226, 255),
    "x": (255, 255, 255),
}
PACT_MASK = {"r": "main", "g": "accent"}


def pact_staff(x, top, length=12, hand=None):
    """The staff standing at column x: its cage and flame from row `top`, the shaft below."""
    parts = [(x, top, "p"), (x - 1, top + 1, "cpc"), (x - 1, top + 2, "cfc"), (x, top + 3, "c")]
    for y in range(top + 4, min(passkins.CELL, top + 4 + length)):
        parts.append((x, y, "t"))
    if hand is not None:
        parts.append((x, hand, "k"))
    return parts


PACTBINDER = {
    "right": {
        "stand": [
            "...nn...........",
            "....n..hhh......",
            "....nhhhhhh.....",
            "....hhhhhhhh....",
            "...hhhhvvvvh....",
            "...hhhhvvovh....",
            "...hhhhvvvvh....",
            "...hhhhhvvh.....",
            "..rhhhhhhhr.....",
            "..rrrrcrrrrr....",
            "..rRrrrcrsrr....",
            ".rrRrrrrcrr.....",
            ".rrRrgggggr.....",
            "rrrRrrrgrrr.....",
            "rrrRrrrgrrrr....",
            "rgrrgrrrgrrg....",
        ],
        "hold": pact_staff(12, 0, hand=9) + [(10, 9, "gk")],
        "raise": pact_staff(11, 0, length=7, hand=6) + [(9, 7, "gr"), (10, 6, "k")],
        "strike": [(9, 9, "gkk")] + [(12 + i, 9, "t") for i in range(8)]
        + [(20, 8, "c.c"), (20, 9, "pfp"), (20, 10, "c.c"), (21, 8, "p"), (21, 10, "p"), (23, 9, "p"), (24, 9, "x")],
        "steps": [
            [".rrRrrrgrrrr....", ".rgrbbgrbbrg...."],
            ["rrrRrrrgrrr.....", "rgrrrbbbgrr....."],
        ],
    },
    "down": {
        "stand": [
            "...n........n...",
            "...nn.hhhh.nn...",
            "....nhhhhhhn....",
            ".....hhhhhh.....",
            "....hhvvvvhh....",
            "....hvovvovh....",
            "....hvvvvvvh....",
            "...rhhvvvvhhr...",
            "..rrrhhhhhhrrr..",
            "..rgcrrrrrrcgr..",
            ".rrgrcrrrrcrgrr.",
            ".krgrrcsscrrgr..",
            "..rgrgggggggrg..",
            "..rgrrrRrrrrgr..",
            ".rrgrrrRrrrrgrr.",
            ".rgrrgrrrgrrgrr.",
        ],
        "hold": pact_staff(14, 1, hand=11),
        "raise": pact_staff(14, 0, length=6, hand=7) + [(13, 8, "r"), (13, 7, "g")],
        "strike": [(13, 10, "gk"), (14, 11, "t"), (14, 12, "t"), (13, 13, "cpc"), (13, 14, "cfc"), (14, 15, "p")],
        "steps": [
            [".rrgrrrRrrrrgr..", ".bbrrgrrrgrrgrr."],
            ["..rgrrrRrrrrgrr.", ".rgrrgrrrgrrbb.."],
        ],
    },
    "up": {
        "stand": [
            "...n........n...",
            "...nn.hhhh.nn...",
            "....nhhhhhhn....",
            ".....hhhhhh.....",
            "....hhhhhhhh....",
            "....hhhhhhhh....",
            "....hhHhhHhh....",
            "...rhhhHHhhhr...",
            "..rrrhhhhhhrrr..",
            "..rrrrhhhhrrrr..",
            ".rrrrrrhhrrrrrr.",
            "..rrrrgsgrrrrrk.",
            "..rrrrgggrrrrr..",
            "..rrrrrgrrrrrr..",
            ".rrRrrrrrrrrRrr.",
            ".rgrrgrrrrgrrgr.",
        ],
        "hold": pact_staff(1, 1, hand=11),
        "raise": pact_staff(1, 0, length=6, hand=7) + [(2, 8, "r"), (2, 7, "g")],
        "strike": pact_staff(1, 0, length=5, hand=6) + [(2, 7, "r"), (2, 6, "g"), (0, 0, "x"), (2, 0, "x")],
        "steps": [
            [".rrRrrrrrrrrRr..", ".bbrgrrrrgrrgrr."],
            ["..rRrrrrrrrrRrr.", ".rgrrgrrrrgrrbb."],
        ],
    },
}

for _way, _d in PACTBINDER.items():
    assert len(_d["stand"]) == 16 and all(len(r) == 16 for r in _d["stand"]), (_way, [len(r) for r in _d["stand"]])
    assert all(len(r) == 16 for s in _d["steps"] for r in s), _way

BIG = [(PACTBINDER, PACT_MATERIALS, PACT_GLOWS, PACT_MASK)]


def big_sheet(mask=False):
    out = Image.new("RGBA", (passkins.CELL * 7, passkins.CELL * 3 * len(BIG)), (0, 0, 0, 0))
    for i, (look, materials, glows, dyes) in enumerate(BIG):
        out.paste(monk.big_block(look, materials, glows, dyes, mask), (0, i * passkins.CELL * 3))
    return out


# --- the sheets ----------------------------------------------------------------------------------

# name, gold, sheet, index, size, look: the Acolyte free (0 gold: the Armoire gives it at a click),
# the Pactbinder at the 16 by 16 skins' 800
SKINS = [(s["name"], 0, "summonerSkins8", i, None, s["look"]) for i, s in enumerate(SMALL)] + [
    ("The Pactbinder", 800, "summonerSkins16", 0, passkins.SIZE, "pactbinder")]


def main():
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
    root = ET.Element("Objects")
    for i, (name, gold, sheet, index, size, look) in enumerate(SKINS):
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % (FIRST_TYPE + i), "id": name})
        druid.sub(o, "DisplayId", name)
        druid.sub(o, "Skin")
        druid.sub(o, "Class", "Skin")
        at = druid.sub(o, "AnimatedTexture")
        druid.sub(at, "File", sheet)
        druid.sub(at, "Index", index)
        druid.sub(o, "PlayerClassType", "0x%04x" % SUMMONER)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        druid.sub(o, "SkinLook", look)
        if size:
            druid.sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Summoner's skins sold at the Armoire: generated by tools/draw_summoner_skins.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Summoner, {len(SKINS)} skins")
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        root_, ext = os.path.splitext(path)
        # the Summoner's own block beside the Acolyte, to compare
        players = Image.open(os.path.join(ASSETS, "doomed", "images", "players.png")).convert("RGBA")
        own = players.crop((0, 17 * 24, 56, 18 * 24))
        sheet = Image.new("RGBA", (56, 24 * (len(SMALL) + 1)), (0, 0, 0, 0))
        sheet.paste(own, (0, 0))
        sheet.paste(small, (0, 24))
        sheet_mask = Image.new("RGBA", sheet.size, (0, 0, 0, 0))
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


if __name__ == "__main__":
    main()
