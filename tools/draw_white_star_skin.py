"""Draws the First White Star: the Paladin skin given to Shoop, the first player to earn the white
star, the White Star Monument's marble knight (tools/build_white_star_monument.py) come to life.

    python tools/draw_white_star_skin.py [--preview <png>]

A 16 by 16 skin drawn the Realm Pass skins' way and by their code (tools/draw_pass_skins.py: a
character a pixel, each letter a material shaded as it's drawn, upper case in shadow): marble
plate, a helm with a T-shaped visor and a gold crest and brow band, a white star in a gold frame
on the chest, gold pauldron rims, belt and knee guards, a marble cape (a gold star on its back),
and a gilded greatsword.

Outputs (generated, don't edit):
- WhiteStarSkin16x16.png in the client's custom/images: 7 frames of 16 by 3 rows (right, down,
  up), the classes' layout; registered for the Rust client by tools/gen_rs_manifest.py
  ("whiteStarSkin16");
- WhiteStarSkin.xml in source/Shared/resources/xml/custom and the client's custom/xmls: the skin,
  type 0xE2F0 (fixed: characters keep their skin by type). `<Exclusive/>`: never sold, hidden at
  the Armoire from anyone without it; `<GivenTo>`: the accounts the account server gives it to
  as it starts (Database.GiveExclusiveSkins); `<SkinLook>whitestar</SkinLook>`: its effects in
  the Rust client (auras.rs).
Needs Pillow. `--preview` also saves the sheet as the game draws it (8 times bigger, outlined).
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_pass_skins as dps  # noqa: E402

ROOT = dps.ROOT
OUT_PNG = os.path.join(dps.ASSETS, "custom", "images", "WhiteStarSkin16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "WhiteStarSkin.xml"),
           os.path.join(dps.ASSETS, "custom", "xmls", "WhiteStarSkin.xml")]
SHEET_NAME = "whiteStarSkin16"
TYPE = 0xE2F0
NAME = "The First White Star"
PALADIN = 0x031F
# who has it: Shoop, and Pillow (the owner's gift)
GIVEN_TO = (451, 6)
# as tall as the Realm Pass's skins, a third taller than the 8-pixel characters
SIZE = 65

# material: light, base, shade, deep
MATERIALS = {
    # marble plate, the cape's warmer stone, the boots' and gauntlets' darker stone
    "m": [(255, 255, 255), (218, 223, 234), (160, 167, 188), (100, 106, 132)],
    "c": [(240, 236, 230), (200, 194, 188), (150, 144, 144), (98, 94, 102)],
    "b": [(206, 210, 222), (164, 168, 184), (120, 124, 142), (80, 84, 102)],
    # gold trim, and the gilded blade
    "g": [(255, 246, 170), (255, 206, 74), (204, 138, 40), (132, 82, 24)],
    "l": [(255, 253, 226), (252, 230, 146), (218, 176, 76), (154, 112, 42)],
    # the visor's dark, the emblem's dark field, the grip's leather
    "v": [(70, 70, 96), (34, 34, 52), (22, 22, 34), (12, 12, 20)],
    "d": [(58, 64, 96), (34, 40, 70), (24, 28, 52), (14, 16, 34)],
    "u": [(130, 92, 76), (92, 62, 52), (64, 42, 38), (40, 26, 26)],
}
# lights, never shaded: the white star, the blade's glint
GLOWS = {"x": (255, 255, 255), "z": (255, 250, 214)}


def greatsword(x, top, length=8):
    """A gilded greatsword standing point up at columns x, x+1, its guard below the blade."""
    parts = [(x, top, "z"), (x, top + 1, "l"), (x + 1, top + 1, "L")]
    for y in range(top + 2, top + length):
        parts.append((x, y, "lL"))
    g = top + length
    parts += [(x - 1, g, "gggg"), (x, g + 1, "u"), (x, g + 2, "g")]
    return parts


# Drawn at the classes' proportions, as the Eclipse King is (tools/draw_king.py): a helm half the
# figure's width, broad shoulders with a hand at each end, a belt, the legs, the sword down the
# frame's edge (column 14, column 0 from behind).
KNIGHT = {
    "class": PALADIN,
    # facing right, a profile: the visor's slit at the front, the cape behind
    "right": {
        "stand": [
            ".....ggG........",
            ".....mmmmmMM....",
            ".....mmmmmmMM...",
            ".....ggggggGG...",
            ".....mmmmmvvv...",
            ".....mmmmMMvM...",
            ".....MmmmMMvM...",
            "....cgMMMMMM....",
            "....cgmmmmMM....",
            "....cmmmmmMM....",
            "....CmmmmmMg....",
            "....CMmmmmMM....",
            "....CggggggG....",
            "...cCmmmmmMM....",
            "...cCmmmmmMMM...",
            ".....bbB..bbB...",
        ],
        "hold": greatsword(13, 1, 8) + [(12, 10, "bb")],
        "raise": [(13, 0, "z"), (13, 1, "lL"), (13, 2, "lL"), (13, 3, "lL"), (13, 4, "lL"), (12, 5, "gggg"),
                  (13, 6, "u"), (12, 7, "bb")],
        "strike": [(12, 10, "bb"), (14, 9, "g"), (14, 10, "u"), (14, 11, "g")]
        + [(15 + i, 10, "l") for i in range(11)] + [(16 + i, 11, "L") for i in range(9)] + [(26, 10, "z")],
        "steps": [
            ["...cCmmmmmMMM...", "....bB.....bB..."],
            ["...cCmmmmmMMM...", ".....bbbbB......"],
        ],
    },
    # facing down: the T-visored helm, a gold V on the breastplate
    "down": {
        "stand": [
            ".......gG.......",
            "....mmmggmMM....",
            "....mmmmmmMM....",
            "....ggggggGG....",
            "....mvvvvvvM....",
            "....mmmvvmMM....",
            "....mmmvvmMM....",
            "..gg.MMMMMM.gG..",
            ".gmmgmmmmmMgmMg.",
            ".mmmmmgmmgMMmMM.",
            ".bB.mmmggmMM.bB.",
            "....MmmmmmMM....",
            "....ggggggGG....",
            "....mmmmmMMM....",
            "...mmmM..mmMM...",
            "...bbB....bbB...",
        ],
        "hold": greatsword(14, 0, 8) + [(13, 10, "bb")],
        "raise": [(14, 0, "z"), (14, 1, "lL"), (14, 2, "lL"), (14, 3, "lL"), (14, 4, "lL"), (13, 5, "ggg"),
                  (14, 6, "u"), (13, 7, "bb")],
        "strike": [(13, 10, "bb"), (13, 11, "ggg"), (14, 12, "lL"), (14, 13, "lL"), (14, 14, "lL"), (14, 15, "z")],
        "steps": [
            ["...mmmM..mmMM...", "...bB......bB..."],
            ["...mmmM..mmMM...", "....bB....bB...."],
        ],
    },
    # facing up: the cape over his back, its gold hem
    "up": {
        "stand": [
            ".......gG.......",
            "....mmmggmMM....",
            "....mmmmmmMM....",
            "....ggggggGG....",
            "....mmmmmmMM....",
            "....mmmmmMMM....",
            ".....MMMMMM.....",
            "..gg.MMMMMM.gG..",
            ".gmmccccccCCmMg.",
            ".mmcccccccCCCMM.",
            ".bBccCccccCCCbB.",
            "...ccCccccCCC...",
            "...ccCccccCCC...",
            "...cCcccccCCC...",
            "..ggggggggggGG..",
            "...bbB....bbB...",
        ],
        "hold": greatsword(0, 0, 8) + [(1, 10, "bb")],
        "raise": [(0, 0, "z"), (0, 1, "lL"), (0, 2, "lL"), (0, 3, "lL"), (0, 4, "lL"), (0, 5, "ggg"), (1, 6, "u"),
                  (1, 7, "bb")],
        "strike": [(1, 9, "bb"), (0, 8, "ggg"), (0, 4, "lL"), (0, 5, "lL"), (0, 6, "lL"), (0, 7, "lL"), (0, 3, "z")],
        "steps": [
            ["..ggggggggggGG..", "...bB......bB..."],
            ["..ggggggggggGG..", "....bB....bB...."],
        ],
    },
}


def sub(parent, tag, text=None):
    e = ET.SubElement(parent, tag)
    if text is not None:
        e.text = str(text)
    return e


def main():
    # the pass skins' shading, with this skin's own materials
    dps.MATERIALS.clear()
    dps.MATERIALS.update(MATERIALS)
    dps.GLOWS.clear()
    dps.GLOWS.update(GLOWS)
    sheet = dps.block(KNIGHT)
    sheet.save(OUT_PNG)

    root = ET.Element("Objects")
    o = ET.SubElement(root, "Object", {"type": "0x%04X" % TYPE, "id": NAME})
    sub(o, "DisplayId", NAME)
    sub(o, "Skin")
    sub(o, "Class", "Skin")
    at = sub(o, "AnimatedTexture")
    sub(at, "File", SHEET_NAME)
    sub(at, "Index", 0)
    sub(o, "PlayerClassType", "0x%04x" % PALADIN)
    sub(o, "UnlockLevel", 0)
    sub(o, "Size", SIZE)
    sub(o, "SkinLook", "whitestar")
    sub(o, "Exclusive")
    for account in GIVEN_TO:
        sub(o, "GivenTo", account)
    ET.indent(root, "\t")
    text = ("<!-- The First White Star, the Paladin skin given to the first white star: generated by "
            "tools/draw_white_star_skin.py, don't edit -->\n" + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"{NAME}: 0x{TYPE:04X}, {sheet.width}x{sheet.height}")
    if "--preview" in sys.argv:
        dps.preview(sheet, sys.argv[sys.argv.index("--preview") + 1])


if __name__ == "__main__":
    main()
