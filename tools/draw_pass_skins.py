"""Draws the Realm Pass's skins: hand-drawn 16 by 16 characters, twice the detail of the classes'
own 8 by 8 sprites, each for one class.

    python tools/draw_pass_skins.py [--preview <png>]

Each skin is drawn as text, a character a pixel (tools/pass_skins/: frostfall.py, emberwake.py and
starfall.py, a file a season), standing, and posed for every other frame by rig.py, as the First
White Star is (tools/draw_white_star_skin.py). A lower-case letter is a material (MATERIALS, or the
skin's own: its light, base, shade and deep colours), shaded as it's drawn: lit where it meets
something else above or to its left, in shadow below and to its right, so every part of the figure
has volume. The same letter in upper case is that material in shadow (folds, the far side), and a
few characters are lights that are never shaded (GLOWS: eyes, ice crystals, a bowstring).

Outputs (generated, don't edit):
- PassSkins16x16.png in the client's custom/images: per skin 7 frames of 16 by 3 rows (right,
  down, up), the classes' own layout (stand, walk, walk, -, attack, attack and its weapon's
  reach); registered for the Rust client by tools/gen_rs_manifest.py (RS_ONLY_CHARS, "passSkins16");
- PassSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML): the skin objects, which resources/data/pass.json gives by id
  ({"skin": "Frostcrown Archmage"}).
Type codes are kept stable in tools/pass_skins/types.json (0xE100 on). Needs Pillow.
`--preview` also saves the sheet as the game draws it (black outline, 8 times bigger).
"""
import json
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pass_skins import emberwake, frostfall, rig, starfall  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
OUT_PNG = os.path.join(ASSETS, "custom", "images", "PassSkins16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "PassSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "PassSkins.xml")]
TYPES = os.path.join(ROOT, "tools", "pass_skins", "types.json")
FIRST_TYPE, LAST_TYPE = 0xE100, 0xE1FF
SHEET_NAME = "passSkins16"
CELL = 16
# a 16-pixel skin at size 50 stands as tall as the 8-pixel characters; these stand a third
# taller, so their detail shows and they stand out as the season's prize
SIZE = 65

# material: light, base, shade, deep
MATERIALS = {
    # ice: crowns, horns, blades, frost
    "c": [(236, 252, 255), (140, 222, 255), (64, 156, 226), (30, 86, 166)],
    "i": [(244, 253, 255), (184, 236, 255), (110, 190, 244), (64, 128, 206)],
    # silver trim, a staff's shaft, a bow
    "l": [(255, 255, 255), (208, 218, 238), (142, 156, 192), (90, 100, 140)],
    "t": [(214, 222, 244), (154, 166, 202), (104, 114, 156), (62, 68, 104)],
    # gold
    "g": [(255, 246, 170), (255, 206, 74), (204, 138, 40), (132, 82, 24)],
    # beard, hair, fur
    "w": [(255, 255, 255), (230, 236, 250), (180, 192, 220), (122, 134, 168)],
    "f": [(255, 255, 255), (236, 238, 246), (190, 196, 216), (134, 140, 168)],
    # skin
    "k": [(255, 226, 196), (240, 190, 152), (198, 140, 110), (142, 94, 78)],
    # robes: midnight blue, and the lighter panel
    "r": [(96, 130, 226), (54, 80, 172), (34, 50, 122), (20, 26, 74)],
    "m": [(156, 186, 255), (100, 132, 228), (64, 92, 188), (38, 54, 130)],
    # plate, the helm's darker steel, the visor's dark
    "s": [(238, 246, 255), (170, 188, 218), (112, 130, 172), (66, 78, 118)],
    "h": [(204, 218, 244), (132, 148, 188), (86, 100, 142), (50, 60, 96)],
    "v": [(70, 70, 96), (34, 34, 52), (22, 22, 34), (12, 12, 20)],
    # a cape: navy
    "n": [(76, 102, 188), (42, 60, 134), (26, 36, 92), (14, 18, 54)],
    # boots and leather
    "b": [(104, 106, 138), (66, 68, 98), (44, 46, 70), (26, 28, 46)],
    "e": [(206, 156, 104), (164, 112, 72), (118, 78, 50), (78, 50, 34)],
    "u": [(130, 92, 76), (92, 62, 52), (64, 42, 38), (40, 26, 26)],
    # the aurora: green, teal, violet
    "a": [(176, 255, 216), (104, 238, 182), (52, 182, 152), (30, 122, 112)],
    "q": [(126, 234, 234), (62, 184, 194), (38, 132, 164), (24, 88, 124)],
    "p": [(218, 176, 255), (166, 120, 242), (112, 76, 192), (72, 46, 132)],
}
# lights, never shaded: an ice crystal's heart, cold eyes, the aurora's eyes, a glowing string
GLOWS = {
    "x": (255, 255, 255),
    "o": (128, 248, 255),
    "y": (150, 255, 214),
    "z": (220, 255, 246),
}


# name, drawing, and the look the Rust client gives it (auras.rs: its particles): Frostfall's, then
# the later seasons' (tools/pass_skins/). New ones go at the end: a skin's place is its sheet index
SKINS = frostfall.SKINS + emberwake.SKINS + starfall.SKINS


def grid(rows, width=CELL):
    assert len(rows) == CELL, len(rows)
    out = []
    for y, row in enumerate(rows):
        assert len(row) == CELL, (y, row, len(row))
        out.append(list(row) + ["."] * (width - CELL))
    return out


def put(g, parts):
    for x, y, text in parts:
        for i, ch in enumerate(text):
            px = x + i
            if ch != "." and 0 <= y < len(g) and 0 <= px < len(g[0]):
                g[y][px] = ch


def shade(g, materials=None, glows=None):
    """The text drawn: each material lit from above and the left, shadowed below and right. A skin
    may bring its own `materials` (over the shared ones) and `glows` (instead of them)."""
    materials = {**MATERIALS, **(materials or {})}
    glows = GLOWS if glows is None else glows
    h, w = len(g), len(g[0])
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    def at(x, y):
        return g[y][x] if 0 <= x < w and 0 <= y < h else "."

    for y in range(h):
        for x in range(w):
            ch = g[y][x]
            if ch == ".":
                continue
            if ch in glows:
                img.putpixel((x, y), glows[ch] + (255,))
                continue
            m = ch.lower()
            ramp = materials[m]

            def out(dx, dy):
                return at(x + dx, y + dy).lower() != m

            if ch.isupper():
                idx = 3 if out(0, 1) and out(1, 0) else 2
            else:
                score = 1.0 * out(0, -1) + 0.6 * out(-1, 0) - 1.0 * out(0, 1) - 0.6 * out(1, 0)
                idx = 0 if score >= 0.9 else 2 if score <= -0.9 else 1
                # the figure's own edge against the dark, at its foot and far side, goes deep
                if at(x, y + 1) == "." and at(x + 1, y) == "." and idx == 2:
                    idx = 3
            img.putpixel((x, y), ramp[idx] + (255,))
    return img


def stepped(rows, legs):
    return rows[:CELL - len(legs)] + legs


def block(skin):
    """A skin's 112 by 48 block: its three rows of seven frames."""
    if isinstance(skin, rig.Skin):
        return skin.block()
    out = Image.new("RGBA", (CELL * 7, CELL * 3), (0, 0, 0, 0))
    for r, way in enumerate(("right", "down", "up")):
        d = skin[way]
        stand = d["stand"]
        y = r * CELL

        def draw(rows, parts, wide=False):
            g = grid(rows, CELL * 2 if wide else CELL)
            put(g, parts)
            return shade(g, skin.get("materials"), skin.get("glows"))

        # a skin may hold its weapon differently on each step (`step_holds`, one parts list a
        # step: the Megalodon's trident bobbing, tools/draw_sharklord.py); else as it stands
        holds = d.get("step_holds") or [d["hold"]] * len(d["steps"])
        frames = [draw(stand, d["hold"])] + [draw(stepped(stand, legs), hold)
                                             for legs, hold in zip(d["steps"], holds)]
        # facing right the classes walk with the standing frame and the first step
        if way == "right":
            frames[2] = None
        for i, f in enumerate(frames):
            if f is not None:
                out.paste(f, (i * CELL, y))
        out.paste(draw(stand, d["raise"]), (4 * CELL, y))
        out.paste(draw(stand, d["strike"], wide=way == "right"), (5 * CELL, y))
    return out


class Types:
    def __init__(self):
        self.data = json.load(open(TYPES)) if os.path.exists(TYPES) else {}

    def get(self, name):
        if name not in self.data:
            used = {int(v, 16) for v in self.data.values()}
            self.data[name] = "0x%04X" % next(t for t in range(FIRST_TYPE, LAST_TYPE + 1) if t not in used)
        return self.data[name]

    def save(self):
        os.makedirs(os.path.dirname(TYPES), exist_ok=True)
        with open(TYPES, "w", newline="\n") as f:
            json.dump(self.data, f, indent=1, sort_keys=True)
            f.write("\n")


def sub(parent, tag, text=None):
    e = ET.SubElement(parent, tag)
    if text is not None:
        e.text = str(text)
    return e


def preview(sheet, path, scale=8):
    """The sheet as the game draws it: bigger, with a black outline round every figure."""
    big = sheet.resize((sheet.width * scale, sheet.height * scale), Image.NEAREST)
    alpha = big.getchannel("A").filter(ImageFilter.MaxFilter(scale // 2 * 2 + 1))
    out = Image.new("RGBA", big.size, (58, 62, 82, 255))
    out.paste((0, 0, 0, 255), (0, 0), alpha)
    out.alpha_composite(big)
    out.save(path)


def main():
    types = Types()
    sheet = Image.new("RGBA", (CELL * 7, CELL * 3 * len(SKINS)), (0, 0, 0, 0))
    root = ET.Element("Objects")
    for i, (name, skin, look) in enumerate(SKINS):
        sheet.paste(block(skin), (0, i * CELL * 3))
        o = ET.SubElement(root, "Object", {"type": types.get(name), "id": name})
        sub(o, "DisplayId", name)
        sub(o, "Skin")
        sub(o, "Class", "Skin")
        at = sub(o, "AnimatedTexture")
        sub(at, "File", SHEET_NAME)
        sub(at, "Index", i)
        sub(o, "PlayerClassType", "0x%04x" % (skin.cls if isinstance(skin, rig.Skin) else skin["class"]))
        sub(o, "UnlockLevel", 0)
        sub(o, "Size", SIZE)
        # only the Realm Pass gives it, never sold (the account server checks); the Rust client
        # gives it its particles by this look
        sub(o, "PassSkin", look)
    sheet.save(OUT_PNG)
    ET.indent(root, "\t")
    text = ("<!-- The Realm Pass's skins: generated by tools/draw_pass_skins.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    types.save()
    print(f"Realm Pass skins: {len(SKINS)}")
    if "--preview" in sys.argv:
        preview(sheet, sys.argv[sys.argv.index("--preview") + 1])


if __name__ == "__main__":
    main()
