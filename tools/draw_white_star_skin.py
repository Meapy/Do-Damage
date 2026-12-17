"""Draws the First White Star: the Paladin skin given to Shoop, the first player to earn the white
star, the White Star Monument's marble knight (tools/build_white_star_monument.py) come to life.

    python tools/draw_white_star_skin.py [--preview <png>]

A 16 by 16 skin drawn the Realm Pass skins' way and by their code (tools/draw_pass_skins.py: a
character a pixel, each letter a material shaded as it's drawn, upper case in shadow): marble
plate, a helm with a T-shaped visor and a gold crest and brow band, gold pauldron rims and belt, a
gold V on the breastplate, a stone cape with a scalloped gold hem (its light placed by hand), and
a gilded greatsword. The moving frames are posed from the standing one's parts ("how he moves").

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
import math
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
CELL = dps.CELL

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
    },
}


# --- how he moves -------------------------------------------------------------------------------
# The frames besides the standing one are posed from its own drawing, cut into parts (head, body,
# arms, legs), over a cape drawn for each, so he looks the same in all of them: his arms swing against his legs and his
# cape sways as he walks; to strike he sinks and heaves the sword level over his head, then cuts,
# leaving a crescent of light. Every way he faces strikes two frames wide.

# the crescent: white at its edge, then the blade's gilt, then gold
CUT = [(255, 255, 255), (252, 230, 146), (255, 206, 74)]


# The cape, its light placed by hand rather than shaded: stone from sunlit to deep fold, and its
# gold hem, hanging in scallops.
CLOTH = {"p": (252, 248, 240), "q": (216, 208, 198), "r": (166, 156, 152), "s": (112, 102, 112),
         "Y": (255, 246, 170), "G": (255, 206, 74), "O": (204, 138, 40), "B": (132, 82, 24)}

# from behind, from row 8, columns 2 to 13
CAPE_BACK = [
    ".pppqqqqqrr.",
    ".pqrppqrqrs.",
    ".pqrppqrqrs.",
    "ppqrppqrqqrs",
    "pqqspqqrsqrs",
    "pqqOpqqsOqrO",
    "YGGOYGGOrGOB",
]
# from the side, behind him: hanging, swinging back in, and streaming out as he strides
CAPE_HANGING = [
    "....pq",
    "...ppqr",
    "...pqrs",
    "..ppqrs",
    "..pqqrs",
    ".ppqrrs",
    ".pqqrss",
    ".YGGOOB",
]
CAPE_SWINGING = [
    "....pq",
    "...ppqr",
    "..ppqrs",
    "..pqqrs",
    ".ppqrrs",
    ".pqqrs",
    "ppqrrs",
    "YGGOB",
]
CAPE_STREAMING = [
    "....pqr",
    "..pppqrs",
    ".ppqqqrs",
    "ppqqrrss",
    "pqqrrss",
    "YGqrrs",
    "..YGOB",
]
# from the front, what shows of it behind his legs, from row 10
CAPE_FRONT = [
    "..pr........qs..",
    "..pr........qs..",
    ".pqr........qrs.",
    ".pqs........qrs.",
    ".YGO........GOB.",
]


class Frame:
    def __init__(self, wide=False):
        self.img = Image.new("RGBA", (CELL * (2 if wide else 1), CELL), (0, 0, 0, 0))

    def lay(self, img, dx=0, dy=0, box=None):
        """`img`, or its part in `box` (left, top, right, bottom), moved by (dx, dy)."""
        x0, y0, x1, y1 = box or (0, 0) + img.size
        for y in range(y0, y1):
            for x in range(x0, x1):
                c = img.getpixel((x, y))
                if c[3] and 0 <= x + dx < self.img.width and 0 <= y + dy < CELL:
                    self.img.putpixel((x + dx, y + dy), c)
        return self

    def draw(self, parts):
        """Pieces as text, (x, y, text), shaded as the rest of him."""
        g = [["."] * self.img.width for _ in range(CELL)]
        dps.put(g, parts)
        return self.lay(dps.shade(g))

    def cloth(self, rows, x, y, lean=0):
        """A piece of the cape at (x, y), its lower half leaning `lean` across."""
        for j, row in enumerate(rows):
            swing = round(lean * max(0, j - len(rows) // 2 + 1) / (len(rows) - len(rows) // 2))
            for i, ch in enumerate(row):
                px, py = x + i + swing, y + j
                if ch != "." and 0 <= px < self.img.width and 0 <= py < CELL:
                    self.img.putpixel((px, py), CLOTH[ch] + (255,))
        return self

    def cut(self, cx, cy, rx, ry, start, end=0, thick=0.36):
        """The crescent of light round (cx, cy), its outer edge `rx` by `ry`, from angle `start`
        (degrees, 0 right, 90 down), where it's thinnest, to the blade at `end`."""
        for y in range(CELL):
            for x in range(self.img.width):
                dx, dy = (x - cx) / rx, (y - cy) / ry
                k = (math.degrees(math.atan2(dy, dx)) - start) / (end - start)
                d = 1 - math.hypot(dx, dy)
                if 0 <= k <= 1:
                    t = thick * k ** 0.8
                    if 0 <= d < t:
                        self.img.putpixel((x, y), CUT[0 if d < t * 0.45 else 1 if d < t * 0.78 else 2] + (255,))
        return self


def level_sword(x, y, length, way=1):
    """The greatsword held level from the hand at (x, y), pointing right (`way` 1) or left."""
    g = x + way
    parts = [(x - way, y, "g"), (x, y, "u"), (g, y - 1, "g"), (g, y, "g"), (g, y + 1, "g"), (g, y + 2, "g")]
    for i in range(1, length):
        parts += [(g + way * i, y, "l"), (g + way * i, y + 1, "L")]
    return parts + [(g + way * length, y, "z")]


def standing(way):
    """He himself, without sword or cape, and how he holds the sword."""
    d = KNIGHT[way]
    return dps.shade(dps.grid(d["stand"])), d["hold"]


def moved(parts, dx, dy):
    return [(x + dx, y + dy, t) for x, y, t in parts]


def frames_down():
    body, hold = standing("down")
    stand = Frame().cloth(CAPE_FRONT, 0, 10).lay(body).draw(hold)
    head, trunk = (0, 0, 16, 7), (4, 7, 12, 14)
    arm_l, arm_r = (0, 7, 4, 11), (12, 7, 16, 11)

    def walk(legs, left, right):
        f = Frame().cloth(CAPE_FRONT, 0, 10, lean=left).draw(legs).lay(body, box=trunk)
        f.lay(body, dy=left, box=arm_l).lay(body, dy=right, box=arm_r).lay(body, box=head)
        return f.draw(moved(hold, 0, right))

    one = walk([(3, 13, "mmmM"), (3, 14, "bbB"), (9, 14, "mmMM"), (10, 15, "bbB")], -1, 1)
    two = walk([(3, 14, "mmmM"), (3, 15, "bbB"), (9, 13, "mmMM"), (10, 14, "bbB")], 1, -1)
    up = Frame().cloth(CAPE_FRONT, 0, 11).draw([(2, 14, "mmmM"), (2, 15, "bbB"), (10, 14, "mmMM"), (11, 15, "bbB")])
    up.lay(body, dy=2, box=(4, 7, 12, 13)).lay(body, dy=2, box=arm_l).lay(body, dy=2, box=head)
    up.draw([(12, 9, "gG"), (12, 8, "mmM"), (13, 3, "mM"), (13, 4, "mM"), (13, 5, "mM"), (13, 6, "mM"), (12, 7, "mmM"),
             (13, 2, "bb")]).draw(level_sword(13, 1, 10, -1))
    cut = Frame(wide=True).cut(8, 12, 20, 12.5, -105).cloth(CAPE_FRONT, 0, 10, lean=-1)
    cut.draw([(2, 14, "mmmM"), (1, 15, "bbB"), (10, 14, "mmMM"), (11, 15, "bbB")])
    cut.lay(body, dy=1, box=(4, 7, 12, 13)).lay(body, dy=1, box=arm_l).lay(body, dy=1, box=head)
    cut.draw([(12, 8, "gG"), (11, 9, "gmmG"), (11, 10, "mmmM"), (12, 11, "mmM"), (13, 12, "bb")])
    cut.draw(level_sword(15, 12, 11))
    return [stand, one, two, None, up, cut]


def frames_right():
    body, hold = standing("right")
    stand = Frame().cloth(CAPE_HANGING, 0, 7).lay(body, box=(5, 0, 16, 16)).draw(hold)
    head, trunk = (0, 0, 16, 7), (5, 7, 12, 14)

    # the stride, low and long, the cape flying; then the feet passing, the cape falling back
    one = Frame().cloth(CAPE_STREAMING, 0, 7).draw([(4, 14, "mmM"), (2, 15, "bbB"), (10, 14, "mMM"), (11, 15, "bbB")])
    one.lay(body, dy=1, box=(5, 7, 12, 13)).lay(body, dy=1, box=head).draw(moved(hold, 0, 1))
    two = Frame().cloth(CAPE_SWINGING, 0, 7).draw([(5, 14, "mmmmmMM"), (6, 15, "bbbbB")])
    two.lay(body, box=trunk).lay(body, box=head).draw(moved(hold, 0, -1))
    up = Frame().cloth(CAPE_SWINGING, 0, 8).draw([(4, 14, "mmmM"), (3, 15, "bbB"), (9, 14, "mMM"), (10, 15, "bbB")])
    up.lay(body, dy=2, box=(5, 7, 12, 13)).lay(body, dy=2, box=head)
    up.draw([(8, 10, "ggG"), (9, 9, "mmM"), (11, 8, "mM"), (12, 7, "mM"), (13, 3, "mM"), (13, 4, "mM"), (13, 5, "mM"),
             (13, 6, "mM"), (13, 2, "bb")]).draw(level_sword(13, 1, 10, -1))
    # the lunge
    cut = Frame(wide=True).cut(10, 12, 20.5, 12.5, -105).cloth(CAPE_STREAMING, 0, 7)
    cut.draw([(4, 14, "mmM"), (2, 15, "bbB"), (11, 14, "mMM"), (12, 15, "bbB")])
    cut.lay(body, dx=1, dy=1, box=(5, 7, 12, 13)).lay(body, dx=1, dy=1, box=head)
    cut.draw([(8, 9, "ggG"), (8, 10, "mmmM"), (10, 11, "mmMbb")]).draw(level_sword(15, 11, 12))
    return [stand, one, two, None, up, cut]


def frames_up():
    body, hold = standing("up")
    head = (0, 0, 16, 7)
    arm_l, arm_r = (0, 7, 3, 11), (13, 7, 16, 11)

    def back(f, sway=0, dy=0):
        """His shoulders, the cape with its foot swung `sway` across, and his head."""
        f.lay(body, dy=dy, box=(2, 7, 14, 8)).cloth(CAPE_BACK, 2, 8 + dy, lean=sway)
        return f.lay(body, dy=dy, box=head)

    stand = Frame().lay(body, box=(0, 15, 16, 16)).lay(body, box=arm_l).lay(body, box=arm_r)
    back(stand).draw(hold)

    def walk(foot, sway, left, right):
        f = Frame().draw([foot])
        f.lay(body, dy=left, box=arm_l).lay(body, dy=right, box=arm_r)
        return back(f, sway).draw(moved(hold, 0, left))

    one = walk((3, 15, "bbB"), 2, 1, -1)
    two = walk((10, 15, "bbB"), -2, -1, 1)
    up = Frame().lay(body, dy=2, box=arm_r)
    back(up, dy=1).draw([(1, 2, "bb"), (1, 3, "mM"), (1, 4, "mM"), (1, 5, "mM"), (1, 6, "mM"), (1, 7, "mmM"),
                         (1, 8, "mmM"), (2, 9, "gg")]).draw(level_sword(2, 1, 10))
    cut = Frame(wide=True).cut(9, 11, 20, 11.5, -110, thick=0.38)
    cut.lay(body, dy=1, box=arm_l)
    back(cut, sway=-2, dy=1).draw([(12, 8, "gG"), (12, 9, "mmM"), (12, 10, "mmMbb")]).draw(level_sword(17, 10, 10))
    return [stand, one, two, None, up, cut]


def block():
    out = Image.new("RGBA", (CELL * 7, CELL * 3), (0, 0, 0, 0))
    for r, frames in enumerate((frames_right(), frames_down(), frames_up())):
        for i, f in enumerate(frames):
            if f is not None:
                out.paste(f.img, (i * CELL, r * CELL))
    return out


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
    sheet = block()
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
