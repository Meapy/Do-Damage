"""Draws the Mechanic's skins sold at the Armoire: four 8 by 8 (200 gold) and one 16 by 16 (800 gold).

    python tools/draw_mechanic_skins.py [--preview <png>]

Every skin is painted pixel by pixel, a letter a colour, the 8 by 8 in the classes' own layout
(players.png: five-wide faces with black eyes, the classes' skin, two tones a material; `figure`,
which the Druid's skins use too). An 8 by 8 skin paints, for each way it
faces, its figure (`body`, rows 0 to 6), its feet (`legs`: standing, then a step, then the other
step facing down or up; row 7) and its weapon apart (`weapon`, (x, y, letter) pixels), so its
frames are put together as the classes' are: standing, two steps (one facing right), the weapon
raised a pixel (`raise`, or the weapon one row up) and the strike (`strike`; facing right the
frame is 16 wide and the weapon thrusts out ahead). Its colours are its own (`colors`).

The 16 by 16 skin, the Titan Artificer, is in tools/great_skins/dark.py: a walking engine, all brass
helm with one porthole blazing cyan, a boiler smoking on its back, a wrench as tall as a man.

Outputs (generated, don't edit):
- MechanicSkins8x8.png and MechanicSkins16x16.png in the client's custom/images, the classes'
  layout (per skin 7 frames by 3 rows: right, down, up), registered for the Rust client by
  tools/gen_rs_manifest.py (RS_ONLY_CHARS, "mechanicSkins8" and "mechanicSkins16");
- MechanicSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML): the skins, with their price in gold (`Cost`, which the Armoire
  sells them for: ReskinHandler, Database.PurchaseSkin).
Type codes 0xE200 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them (black outline, bigger).
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_pass_skins as passkins  # noqa: E402
from great_skins import pose  # noqa: E402
from great_skins.dark import TITAN  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
OUT_8 = os.path.join(ASSETS, "custom", "images", "MechanicSkins8x8.png")
OUT_16 = os.path.join(ASSETS, "custom", "images", "MechanicSkins16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "MechanicSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "MechanicSkins.xml")]
MECHANIC = 0xD248
WAYS = ("right", "down", "up")


def hexc(v):
    return ((v >> 16) & 255, (v >> 8) & 255, v & 255)


# --- the 8 by 8 skins, painted one by one -------------------------------------------------------

# Laid out as the classes' own sprites are (players.png, and the King's and Monk's skins): the hat
# or helm on top, a face five wide with two black eyes, shoulders across the frame with a hand at
# the back end, a belt, the body, the feet; the weapon held upright down the frame's edge (column 7,
# column 0 seen from behind). Skin is the classes' own (#ffc97a), each material two tones.

SKIN = 0xFFC97A
LEGS = {"right": [".l...l..", "..lll..."], "down": [".l...l..", "..l.....", "....l..."],
        "up": ["..l...l.", ".....l..", "...l...."]}


def figure(name, look, colors, mask, right, down, up, weapon, legs=None):
    """A skin from its three bodies (rows 0 to 6, eight wide), its colours ('g' is always the black
    of the eyes, 's' the classes' skin unless given), its dye mask and its weapon in each pose."""
    lg = legs or LEGS
    out = {"name": name, "look": look, "colors": dict(colors, s=colors.get("s", SKIN), g=0x000000),
           "mask": mask}
    for way, body in (("right", right), ("down", down), ("up", up)):
        assert len(body) == 7 and all(len(r) == 8 for r in body), (name, way, body)
        out[way] = dict(weapon[way], body=body, legs=lg[way])
    return out


# The Steamwright: a tall black top hat banded in brass with amber goggles on the band, a curled
# moustache, an oxblood frock coat over a cream shirt with brass buttons, a wrench.
STEAMWRIGHT = figure(
    "Steamwright", None,
    {"K": 0x1C1620, "k": 0x52445A, "B": 0xC0862C, "G": 0xFFB030, "m": 0x6A3A1C, "c": 0xB0442E,
     "C": 0x6E2218, "v": 0xF0E4C8, "b": 0xFFD060, "w": 0xD0D6E0, "W": 0x7A808C, "l": 0x2B1D18,
     "n": 0x6A4A30},
    {},
    ["..KKK...",
     ".KBGBG..",
     ".ssgsg..",
     ".sssmm..",
     "ccvbvcc.",
     "s.vbv...",
     ".CccCc.."],
    ["..KKK...",
     ".KGBGK..",
     ".sgsgs..",
     ".smmms..",
     "ccvbvcc.",
     "s.vbv...",
     ".CcCcC.."],
    ["...KKK..",
     "..KBBBK.",
     "..nnnnn.",
     "..snnns.",
     ".ccccccc",
     "...cCc..",
     "..CcCcC."],
    {"right": {"weapon": [(6, 1, "w"), (7, 0, "w"), (7, 1, "w"), (7, 2, "w"), (7, 3, "W"), (7, 4, "s")],
               "strike": [(6, 4, "s"), (7, 4, "W"), (8, 4, "W"), (9, 4, "w"), (10, 3, "w"), (10, 4, "w"),
                          (10, 5, "w"), (11, 3, "w"), (11, 5, "w")]},
     "down": {"weapon": [(6, 1, "w"), (7, 0, "w"), (7, 1, "w"), (7, 2, "w"), (7, 3, "W"), (7, 4, "s")],
              "strike": [(7, 4, "s"), (7, 5, "W"), (7, 6, "w"), (6, 7, "w"), (7, 7, "w")]},
     "up": {"weapon": [(1, 1, "w"), (0, 0, "w"), (0, 1, "w"), (0, 2, "w"), (0, 3, "W"), (0, 4, "s")],
            "strike": [(0, 3, "s"), (0, 2, "W"), (0, 1, "w"), (1, 1, "w"), (0, 0, "w"), (1, 0, "w")]}},
)

# The Scrapper: a dented welding helmet with a white-hot slit, rust-orange overalls with a hazard
# stripe at the belt, a green oxygen tank on the back and a jagged blade of rusty scrap.
SCRAPPER = figure(
    "Scrapper", None,
    {"h": 0xA8B0BA, "H": 0x646A74, "S": 0xFF8A1A, "x": 0xFFF0B0, "o": 0xE8782A, "O": 0xA24818,
     "y": 0xFFD23A, "k": 0x1E1E22, "w": 0xD6DBE2, "r": 0xB8582A, "l": 0x2A2420, "t": 0x9AD0A0,
     "T": 0x4E8A5A, "s": 0x3A3430},
    {},
    ["..hhh...",
     ".hhhhH..",
     ".HSxxS..",
     "THhhhH..",
     "Toooooo.",
     "s.yky...",
     ".oOoOo.."],
    ["..hhh...",
     ".hhhhh..",
     ".SxxxS..",
     ".HhhhH..",
     "ooooooo.",
     "s.yky...",
     ".oOoOo.."],
    ["...hhh..",
     "..hhhhh.",
     "..hhhhh.",
     "..HhhhH.",
     ".ooTtToo",
     "...TtT..",
     "..oOoOo."],
    {"right": {"weapon": [(7, 0, "w"), (7, 1, "w"), (7, 2, "r"), (7, 3, "w"), (7, 4, "k")],
               "strike": [(6, 4, "k"), (7, 4, "k"), (8, 4, "w"), (9, 4, "r"), (10, 4, "w"), (11, 4, "w"),
                          (9, 3, "w")]},
     "down": {"weapon": [(7, 0, "w"), (7, 1, "w"), (7, 2, "r"), (7, 3, "w"), (7, 4, "k")],
              "strike": [(7, 4, "k"), (7, 5, "w"), (7, 6, "r"), (7, 7, "w")]},
     "up": {"weapon": [(0, 0, "w"), (0, 1, "w"), (0, 2, "r"), (0, 3, "w"), (0, 4, "k")],
            "strike": [(0, 3, "k"), (0, 2, "w"), (0, 1, "r"), (0, 0, "w")]}},
)

# The Arcwright: a storm-blue hard hat with a white lamp and cyan goggles on its brim, a navy suit
# with a yellow lightning bolt, a copper coil humming on the back and a blade of crackling arc.
ARCWRIGHT = figure(
    "Arcwright", None,
    {"n": 0x4A62B8, "N": 0x1E2A5A, "x": 0xFFFFFF, "c": 0x7AF8FF, "C": 0x2AB8E8, "B": 0x3A64C8,
     "b": 0x24408C, "y": 0xFFE23A, "k": 0xD07A3A, "K": 0x8A4A20, "d": 0x3A2A20, "l": 0x141830},
    {},
    [".nnnnx..",
     ".NcNcN..",
     ".ssgsg..",
     ".sssss..",
     "kBByBBB.",
     "s.yBb...",
     ".bBbBb.."],
    [".nnxnn..",
     ".cNNNc..",
     ".sgsgs..",
     ".sssss..",
     "BBBByBB.",
     "s.byb...",
     ".BbBbB.."],
    ["..nnnnn.",
     "..NNNNN.",
     "..ddddd.",
     "..sddds.",
     ".BBkKkBB",
     "...kKk..",
     "..bBbBb."],
    {"right": {"weapon": [(7, 0, "x"), (7, 1, "c"), (7, 2, "c"), (7, 3, "C"), (7, 4, "k")],
               "strike": [(6, 4, "k"), (7, 4, "k"), (8, 4, "C"), (9, 4, "c"), (10, 4, "c"), (11, 4, "x"),
                          (11, 3, "c"), (10, 5, "c")]},
     "down": {"weapon": [(7, 0, "x"), (7, 1, "c"), (7, 2, "c"), (7, 3, "C"), (7, 4, "k")],
              "strike": [(7, 4, "k"), (7, 5, "C"), (7, 6, "c"), (7, 7, "x"), (6, 6, "c")]},
     "up": {"weapon": [(0, 0, "x"), (0, 1, "c"), (0, 2, "c"), (0, 3, "C"), (0, 4, "k")],
            "strike": [(0, 3, "k"), (0, 2, "C"), (0, 1, "c"), (0, 0, "x"), (1, 0, "c")]}},
)

# The Clockwork Mechanic: an automaton of brass and gold, one red eye over a black grille, steel
# hands, a gear on its chest, a winding key in its back and a blade of polished steel.
CLOCKWORK = figure(
    "Clockwork Mechanic", None,
    {"A": 0xFFE07A, "a": 0xE0A63A, "D": 0x9A6A1E, "d": 0x5A3A10, "r": 0xFF2A2A, "s": 0xDDE4EC,
     "S": 0x7A8290, "w": 0xFFF6C8},
    {},
    ["..AAA...",
     ".AaaaA..",
     "waaarD..",
     ".DgggD..",
     "SaAwAaS.",
     "s.DaD...",
     ".aDaDa.."],
    ["..AAA...",
     ".AaaaA..",
     ".aaraD..",
     ".DgggD..",
     "SaAwAaS.",
     "s.DaD...",
     ".aDaDa.."],
    ["...AAA..",
     "..AaaaA.",
     "..aaaaa.",
     "..DawaD.",
     ".SaDwDaS",
     "...DaD..",
     "..aDaDa."],
    {"right": {"weapon": [(7, 0, "w"), (7, 1, "s"), (7, 2, "s"), (7, 3, "S"), (7, 4, "D")],
               "strike": [(6, 4, "D"), (7, 4, "D"), (8, 4, "S"), (9, 4, "s"), (10, 4, "s"), (11, 4, "w")]},
     "down": {"weapon": [(7, 0, "w"), (7, 1, "s"), (7, 2, "s"), (7, 3, "S"), (7, 4, "D")],
              "strike": [(7, 4, "D"), (7, 5, "S"), (7, 6, "s"), (7, 7, "w")]},
     "up": {"weapon": [(0, 0, "w"), (0, 1, "s"), (0, 2, "s"), (0, 3, "S"), (0, 4, "D")],
            "strike": [(0, 3, "D"), (0, 2, "S"), (0, 1, "s"), (0, 0, "w")]}},
    legs={"right": [".d...d..", "..ddd..."], "down": [".d...d..", "..d.....", "....d..."],
          "up": ["..d...d.", ".....d..", "...d...."]},
)

SMALL = [STEAMWRIGHT, SCRAPPER, ARCWRIGHT, CLOCKWORK]


def small_frame(skin, way, legs, weapon, width=8):
    """One frame of an 8 by 8 skin: its figure facing `way`, these feet, the weapon where given."""
    rows = skin[way]["body"]
    assert len(rows) == 7 and all(len(r) == 8 for r in rows) and len(legs) == 8, (skin["name"], way)
    g = [list(r) + ["."] * (width - 8) for r in rows] + [list(legs) + ["."] * (width - 8)]
    for x, y, ch in weapon:
        if 0 <= y < 8 and 0 <= x < width:
            g[y][x] = ch
    return g


def paint_small(skin):
    """A skin's 56 by 24 block: its frames facing right, down and up."""
    out = Image.new("RGBA", (56, 24), (0, 0, 0, 0))
    for r, way in enumerate(WAYS):
        d = skin[way]
        legs = d["legs"]
        frames = {0: small_frame(skin, way, legs[0], d["weapon"]),
                  1: small_frame(skin, way, legs[1], d["weapon"])}
        # facing right the classes walk with the standing frame and one step
        if way != "right":
            frames[2] = small_frame(skin, way, legs[2], d["weapon"])
        raised = d.get("raise") or [(x, y - 1, ch) for x, y, ch in d["weapon"]]
        frames[4] = small_frame(skin, way, legs[0], raised)
        frames[5] = small_frame(skin, way, legs[0], d["strike"], 16 if way == "right" else 8)
        # a figure may pose its whole body in a frame, not only its weapon (tools/draw_king.py
        # `animate`): {frame: {"body", "legs", "weapon"}}, what it leaves out as it stands
        for f, pose in d.get("poses", {}).items():
            posed = dict(skin, **{way: dict(d, body=pose.get("body", d["body"]))})
            frames[f] = small_frame(posed, way, pose.get("legs", legs[0]), pose["weapon"],
                                    16 if (f == 5 and way == "right") else 8)
        for f, g in frames.items():
            for y, row in enumerate(g):
                for x, ch in enumerate(row):
                    if ch != ".":
                        out.putpixel((f * 8 + x, r * 8 + y), hexc(skin["colors"][ch]) + (255,))
    return out


# name, gold, sheet, index, size
SKINS = [(s["name"], 200, "mechanicSkins8", i, None) for i, s in enumerate(SMALL)] + [
    ("Titan Artificer", 800, "mechanicSkins16", 0, passkins.SIZE)]
FIRST_TYPE = 0xE200


def sub(parent, tag, text=None):
    e = ET.SubElement(parent, tag)
    if text is not None:
        e.text = str(text)
    return e


def main():
    small = Image.new("RGBA", (56, 24 * len(SMALL)), (0, 0, 0, 0))
    for i, skin in enumerate(SMALL):
        small.paste(paint_small(skin), (0, i * 24))
    small.save(OUT_8)
    big = pose.sheet([TITAN])
    big.save(OUT_16)
    root = ET.Element("Objects")
    for i, (name, gold, sheet, index, size) in enumerate(SKINS):
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % (FIRST_TYPE + i), "id": name})
        sub(o, "DisplayId", name)
        sub(o, "Skin")
        sub(o, "Class", "Skin")
        at = sub(o, "AnimatedTexture")
        sub(at, "File", sheet)
        sub(at, "Index", index)
        sub(o, "PlayerClassType", "0x%04x" % MECHANIC)
        sub(o, "UnlockLevel", 0)
        sub(o, "Cost", gold)
        if size:
            sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Mechanic's skins sold at the Armoire: generated by tools/draw_mechanic_skins.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Mechanic skins: {len(SKINS)}")
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        root_, ext = os.path.splitext(path)
        passkins.preview(small, root_ + "-8" + ext, scale=12)
        passkins.preview(big, root_ + "-16" + ext, scale=8)


if __name__ == "__main__":
    main()
