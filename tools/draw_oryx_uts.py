"""Draws the Oryx chain's untiered items that get sprites of their own: Oryx 4's daggers with red in
their shading, Oryx 5's Ascended gems, and the Sword of Dark Enchantment's and Elysian Staff's shots
and helpers.

    python tools/draw_oryx_uts.py [--preview <png>]

Writes `OryxUts8x8.png` (assets/custom/images, `oryxUts8x8`, listed in assets/manifest.json), 8 by 8 pixels a cell in the order of CELLS:

- the Doom Dirk and the Flying Doom Daggers (DoomedRealms.xml): their old sprites, white and black kept and red put in the shades between (RED_GREYS maps
  each grey to a red; a two-colour sprite gets its red where its dark meets its white);
- the Ascended Gem of Adoration and of Tenderness (CustomItems.xml): Oryx 4's Infernal gems in Oryx 5's
  silver, purple and gold (their RECOLOUR);
- the Sword of Dark Enchantment's shot, a black blade with a red core and a purple glow, and its
  small dark orb (CustomObjects.xml), drawn here (DRAWN).

And `OryxUts16x16.png` (`oryxUts16x16`), 16 by 16 a cell in the order of CELLS16: the Elysian Staff's
shots, Oryx 5's Celestial Bolt in his silver, purple and gold (its weaving pair) and in his staff's
light blues (the one flying straight); and the six Lil' Oryx generators (DoomedRealms.xml), each Oryx's head in his
colours (LIL_ORYXES).
Needs Pillow.
"""
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "assets")
OUT = os.path.join(SRC, "custom", "images", "OryxUts8x8.png")
OUT16 = os.path.join(SRC, "custom", "images", "OryxUts16x16.png")
ELYSIUM16 = "custom/images/Elysium16x16.png"
CELL = 8

DOOMED5 = "doomed/images/lofiObj5.png"
D2 = "prod/images/d2LofiObj.png"

# Oryx 5's colours (ElysiumOryx16x16.png, as tools/draw_t15_weapons.py has them)
SILVER = [(40, 30, 86), (104, 112, 170), (152, 170, 216), (238, 242, 252), (255, 255, 255)]
PURPLE = [(64, 30, 112), (124, 64, 196), (176, 124, 240)]
GOLD = [(168, 112, 26), (240, 192, 64), (255, 238, 150)]

# reds for Oryx 4's daggers, dark to light
RED = [(96, 8, 16), (156, 18, 24), (214, 40, 36)]

# (item, sheet, index, how): "greys" puts RED_GREYS's red for each grey, "edge" makes the dark that
# touches white red and the rest a dark red, or a {colour: colour} recolour
CELLS = [
    ("Doom Dirk", DOOMED5, 0xae, "greys"),
    ("Flying Doom Daggers", DOOMED5, 0xc9, "edge"),
    ("Ascended Gem of Adoration", D2, 0x21a, {          # Infernal Gem of Adoration
        (86, 16, 41): PURPLE[0], (142, 20, 20): PURPLE[1], (189, 51, 45): PURPLE[2],
        (255, 185, 165): GOLD[2]}),
    ("Ascended Gem of Tenderness", D2, 0x219, {         # Infernal Gem of Tenderness
        (30, 22, 101): SILVER[0], (20, 61, 142): SILVER[1], (38, 106, 184): SILVER[2],
        (143, 255, 250): GOLD[2]}),
    ("Dark Enchantment Slash", None, "slash", "drawn"),
    ("Dark Enchantment Orb", None, "orb", "drawn"),
]


# Each Oryx's Lil' Oryx generator: his head, horned, in the colours it has always had. The left half; the right is the
# same turned about and a shade darker. o outline, l b d the helm (light to dark), t its trim, h H j the horns, E e the
# eyes, v the dark inside
HEAD = ["..h.....",
        ".hh.....",
        ".hH..ooo",
        "hH..ollt",
        "hH.ollbt",
        "hHHolbbt",
        "jHHjbbbt",
        ".jjotttt",
        "...ovvvt",
        "...oeEvt",
        "...oveEt",
        "...olvvt",
        "...oblvt",
        "....obvd",
        "....oobv",
        "......oo"]
DARKER = {"l": "b", "b": "d", "h": "H", "H": "j", "t": "u"}
# Christmas Oryx's, in his hat: r R s the red (mid, light, dark), f F the fur, k the dark
CHRISTMAS = ["................",
             ".....rrrrr......",
             "...rRRRRrrrs.ff.",
             "..rRRRrrrrrsffff",
             "..RRrrrrrrrsffFF",
             ".sRrrrrrrrss.FF.",
             ".ffffffffffff...",
             ".fFffFfffFfFF...",
             "..kkkkkkkkkk....",
             "..keEkkkkEek....",
             ".fkkeEkkEekkF...",
             ".ffkkkkkkkkfF...",
             ".FffkkkkkkfFF...",
             "..FffkkkkffF....",
             "...FffffffF.....",
             ".....FFFF......."]


def helm(o, l, b, d, t, u, h, H, j, E, e, v):
    return dict(zip("olbdtuhHjEev", (o, l, b, d, t, u, h, H, j, E, e, v)))


WHITE3 = (255, 255, 255)
LIL_ORYXES = [
    # Oryx 1: a grey helm with red horns
    ("Lil' Oryx Generator", HEAD, helm((20, 20, 28), (128, 128, 144), (92, 92, 106), (60, 60, 72), (188, 190, 206), (138, 140, 156),
                                       (244, 84, 72), (200, 36, 40), (120, 18, 24), WHITE3, (255, 150, 130), (6, 6, 10))),
    # Oryx 2: black, bound with gold
    ("Lil' Wine Cellar Oryx Generator", HEAD, helm((4, 4, 8), (74, 78, 92), (44, 46, 56), (26, 27, 34), (244, 190, 68), (178, 120, 30),
                                                   (240, 240, 240), (201, 201, 201), (116, 114, 122), (255, 190, 170), (214, 34, 34), (0, 0, 0))),
    # Oryx 3: near black with white horns, his purple glow in the eyes
    ("Lil' Celestial Oryx Generator", HEAD, helm((12, 6, 20), (92, 56, 132), (56, 32, 84), (34, 18, 52), (176, 124, 240), (124, 64, 196),
                                                 WHITE3, (222, 214, 240), (140, 96, 200), WHITE3, (200, 150, 255), (8, 4, 14))),
    # Oryx 4: hellfire
    ("Lil' Infernal Oryx Generator", HEAD, helm((40, 4, 8), (214, 52, 36), (156, 18, 24), (104, 10, 18), (255, 150, 40), (226, 88, 24),
                                                (255, 226, 120), (255, 170, 48), (224, 92, 24), WHITE3, (255, 232, 120), (34, 2, 6))),
    # Oryx 5: silver and gold
    ("Lil' Ascended Oryx Generator", HEAD, helm(SILVER[0], SILVER[3], SILVER[2], SILVER[1], GOLD[1], GOLD[0],
                                                GOLD[2], GOLD[1], GOLD[0], WHITE3, (176, 124, 240), (30, 20, 66))),
    ("Lil' Christmas Oryx Generator", CHRISTMAS, {
        "r": (200, 26, 28), "R": (244, 80, 64), "s": (128, 10, 18), "f": WHITE3, "F": (186, 200, 228), "k": (14, 14, 22),
        "E": (255, 220, 200), "e": (224, 36, 32)}),
]
# 16 by 16: (object, sheet, index, recolour)
CELLS16 = [
    ("Elysian Bolt", ELYSIUM16, 9, {                     # Celestial Bolt
        (238, 216, 255): SILVER[2], (123, 70, 195): GOLD[1], (70, 33, 128): PURPLE[1]}),
    # the Elysian Staff's third shot, flying straight between the two: the same bolt in the light
    # blues of the crystal his staff holds (ElysiumOryx16x16.png), with a white heart
    ("Elysian Ray", ELYSIUM16, 9, {
        (238, 216, 255): (196, 240, 255), (123, 70, 195): (255, 255, 255), (70, 33, 128): (60, 120, 200)}),
]
CELLS16 += [(item, None, rows, colours) for item, rows, colours in LIL_ORYXES]
# drawn cells: k black, R red, r dark red, v P p purples, W white
INK = {"k": (22, 12, 32), "R": (214, 40, 36), "r": RED[0], "v": PURPLE[2], "P": PURPLE[1], "p": PURPLE[0],
       "W": (255, 255, 255)}
DRAWN = {
    # pointing up and right, as projectiles are drawn
    "slash": ["......vW",
              ".....vRv",
              "....vRkv",
              "...vRkv.",
              "..vRkv..",
              ".vRkv...",
              "vRkv....",
              "Pv......"],
    "orb": ["..pPPp..",
            ".pkkkvp.",
            "pkkrkkvp",
            "PkrWRkkP",
            "PkkRkkkP",
            "pkkkkkkp",
            ".pkkkkp.",
            "..pPPp.."],
}
# the Doom Dirk's greys, dark to light, as reds
RED_GREYS = {(44, 44, 43): RED[0], (76, 77, 77): RED[1], (107, 107, 107): RED[2]}
WHITE, DARK = (252, 251, 251), (44, 44, 43)


def source(path, index, size=CELL):
    img = Image.open(os.path.join(SRC, path)).convert("RGBA")
    cols = img.width // size
    x, y = (index % cols) * size, (index // cols) * size
    return img.crop((x, y, x + size, y + size))


def recolour(cell, colours, what):
    for x in range(cell.width):
        for y in range(cell.height):
            p = cell.getpixel((x, y))
            if p[3]:
                if p[:3] not in colours:
                    sys.exit(f"{what}: no colour for {p[:3]}")
                cell.putpixel((x, y), colours[p[:3]] + (p[3],))
    return cell


def drawn16(rows, colours):
    """A 16 by 16 picture from its rows, or from its left half's."""
    cell = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        if len(row) == 8:
            row += "".join(DARKER.get(c, c) for c in reversed(row))
        for x, c in enumerate(row):
            if c != ".":
                cell.putpixel((x, y), colours[c] + (255,))
    return cell


def draw_cell(path, index, how):
    if how == "drawn":
        cell = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
        for y, row in enumerate(DRAWN[index]):
            for x, ch in enumerate(row):
                if ch != ".":
                    cell.putpixel((x, y), INK[ch] + (255,))
        return cell
    cell = source(path, index)
    px = {(x, y): cell.getpixel((x, y)) for x in range(CELL) for y in range(CELL)}
    for (x, y), p in px.items():
        if p[3] == 0:
            continue
        rgb = p[:3]
        if how == "greys":
            new = RED_GREYS.get(rgb, rgb)
        elif how == "edge":
            touches = any(px.get((x + dx, y + dy), (0, 0, 0, 0))[:3] == WHITE
                          for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            new = (RED[2] if touches else RED[0]) if rgb == DARK else rgb
        else:
            if rgb not in how:
                sys.exit(f"{path} {index:#x}: no colour for {rgb}")
            new = how[rgb]
        cell.putpixel((x, y), new + (255,))
    return cell


def main():
    img = Image.new("RGBA", (CELL * len(CELLS), CELL), (0, 0, 0, 0))
    for n, (_, path, index, how) in enumerate(CELLS):
        img.paste(draw_cell(path, index, how), (n * CELL, 0))
    img.save(OUT)
    img16 = Image.new("RGBA", (16 * len(CELLS16), 16), (0, 0, 0, 0))
    for n, (what, path, index, colours) in enumerate(CELLS16):
        img16.paste(recolour(source(path, index, 16), colours, what) if path else drawn16(index, colours), (n * 16, 0))
    img16.save(OUT16)
    if "--preview" in sys.argv:
        bg = Image.new("RGBA", (max(img.width, img16.width), CELL + 16), (30, 24, 48, 255))
        bg.alpha_composite(img)
        bg.alpha_composite(img16, (0, CELL))
        bg.resize((bg.width * 8, bg.height * 8), Image.NEAREST).save(sys.argv[sys.argv.index("--preview") + 1])
    print(f"{len(CELLS)} sprites, {len(CELLS16)} at 16 by 16")


if __name__ == "__main__":
    main()
