"""Draws the Summoner's skins sold at the Armoire: the Ashen Acolyte, 8 by 8 and free, and the
Pactbinder, 16 by 16 at 800 gold, each with the dye mask that lets cloth and dyes colour it.

    python tools/draw_summoner_skins.py [--preview <png>]

The Summoner itself (drPlayers index 17: a deep blue hood with eyes glowing in its dark, a red
sash, a tall staff tipped with light) stays as it is; both skins keep its shape, the face lost in
the hood:

  Ashen Acolyte   (free) a hood and robe of ash grey, ember eyes in the hood's dark, a soot-black
                  sash fastened with a live coal, a charred staff tipped with a smouldering ember
  The Pactbinder  (16 by 16, 800 gold) two great horns sweeping out past the shoulders from a hood
                  with nothing in it but two violet lights, a violet robe hemmed with gold, an iron
                  chain across it to a sigil, and a spirit's violet flame caged on a staff

The skins' effects (the Rust client's auras.rs, by their `<SkinLook>`) are kept quiet: the
Acolyte's faint ember glow underfoot and flakes of ash drifting up off it; the Pactbinder's
summoning circle of runes turning slowly under him and two bound wisps circling him.

The 8 by 8 figure is painted as the Druid's are (tools/draw_druid.py `paint`, laid out as
tools/draw_king.py `figure`), the 16 by 16 is in
tools/great_skins/dark.py. Dyes: a figure's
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
import draw_pass_skins as passkins  # noqa: E402
from great_skins import pose  # noqa: E402
from great_skins.dark import PACTBINDER  # noqa: E402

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
    big, big_mask = pose.sheet([PACTBINDER]), pose.sheet([PACTBINDER], druid.mask_color)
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
