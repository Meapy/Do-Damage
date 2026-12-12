"""Draws the Arena's pickups (Season 3, ARENA-SEASON-3-PLAN.md "Pickups"; the server's
ArenaPickups.cs, the objects "Arena Pickup <name>" in CustomObjects.xml).

    python tools/draw_arena_pickups.py [--preview <png>]

Writes `ArenaPickups8x8.png` (client/src/kabam/rotmg/assets/custom/images, `arenaPickups8x8`,
which tools/gen_rs_manifest.py registers for the Rust client), 8 by 8 pixels a cell in the order
of PICKUPS, which is the powers' order (ArenaPower 1 to 14); each object's <Index> is its cell.
Drawn without an outline: the client gives objects theirs. It needs Pillow.
"""
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images", "ArenaPickups8x8.png")
CELL = 8

PALETTE = {
    "r": (200, 40, 40),      # red
    "R": (255, 96, 70),      # red, lit
    "d": (120, 16, 30),      # red in shade
    "o": (255, 140, 40),     # ember
    "y": (255, 220, 90),     # flame, gold lit
    "g": (214, 160, 40),     # gold
    "G": (150, 100, 24),     # gold in shade
    "b": (60, 120, 230),     # blue
    "B": (150, 210, 255),    # blue, lit
    "n": (30, 50, 120),      # blue in shade
    "c": (140, 236, 255),    # ice
    "C": (230, 252, 255),    # ice, lit
    "s": (176, 186, 200),    # silver
    "S": (236, 242, 250),    # silver, lit
    "k": (96, 104, 120),     # steel in shade
    "w": (255, 255, 255),    # white
    "W": (210, 206, 196),    # bone
    "v": (150, 90, 230),     # violet
    "V": (210, 170, 255),    # violet, lit
    "p": (80, 40, 130),      # violet in shade
    "e": (40, 30, 30),       # eyes, dark
    "t": (190, 150, 90),     # wood
    "T": (120, 84, 44),      # wood in shade
}

PICKUPS = [
    # 1 Ember Heart: a burning heart
    ("Ember Heart", [
        "...y.o..",
        "..o.yo..",
        ".rR.rRr.",
        "rRRrRRrr",
        "rRrrrrrd",
        ".rrrrrd.",
        "..rrdd..",
        "...dd...",
    ]),
    # 2 Stormcaller: a bolt of lightning
    ("Stormcaller", [
        "....BBw.",
        "...BBb..",
        "..BBb...",
        ".BBBBBB.",
        "...bBB..",
        "..bBn...",
        ".bBn....",
        ".bn.....",
    ]),
    # 3 Quicksilver: a drop of quicksilver, winged
    ("Quicksilver", [
        "....S...",
        "...sS...",
        "S.sSSs.S",
        "SsSwSSsS",
        ".ssSSss.",
        "..sssk..",
        "..kssk..",
        "...kk...",
    ]),
    # 4 Vampiric Fang: a fang, blood dripping from its tip
    ("Vampiric Fang", [
        "..WWW...",
        ".WwWWW..",
        ".WwWWWW.",
        "..WWWWW.",
        "...WWWW.",
        "....WWr.",
        ".....r..",
        ".....R..",
    ]),
    # 5 Frost Crown: a crown of ice
    ("Frost Crown", [
        "........",
        "C..C..C.",
        "cC.cC.cC",
        "cCccCccC",
        "cccwcccc",
        "cCCCCCCc",
        "cccccccc",
        "........",
    ]),
    # 6 Titan's Blood: a flask of red blood
    ("Titan's Blood", [
        "...TT...",
        "...ss...",
        "..sRRs..",
        ".sRwRRs.",
        ".rRRRrr.",
        ".rrrrrd.",
        ".rrrrdd.",
        "..dddd..",
    ]),
    # 7 Phantom Veil: a ghostly veil
    ("Phantom Veil", [
        "..VVVV..",
        ".VVwVVV.",
        ".VeVVeV.",
        ".VVVVVV.",
        ".vVVVVv.",
        ".vVvVvv.",
        ".v.vv.v.",
        "p..p...p",
    ]),
    # 8 Mirror Shard: a violet shard of glass
    ("Mirror Shard", [
        ".....V..",
        "....VwV.",
        "...VwVv.",
        "..VwVvp.",
        ".VVVvp..",
        ".vVvp...",
        "..vp....",
        "...p....",
    ]),
    # 9 Overcharge: a crackling crystal of mana
    ("Overcharge", [
        "...B....",
        "..BwB.y.",
        ".BBwBB..",
        ".bBBBb..",
        ".bBBBb..",
        ".nbBbn..",
        "..nbn.y.",
        "...n....",
    ]),
    # 10 Golden Idol: a little golden idol
    ("Golden Idol", [
        "..yyyy..",
        ".ygeegg.",
        ".ggyggg.",
        "..gyGg..",
        ".yggggG.",
        "yg.gg.gG",
        "..gGGG..",
        ".GGGGGG.",
    ]),
    # 11 Gambler's Skull: a skull, its eyes burning red
    ("Gambler's Skull", [
        "..WWWW..",
        ".WwWWWW.",
        "WWWWWWWW",
        "WRrWWRrW",
        "WdeWWdeW",
        ".WWeeWW.",
        "..WWWW..",
        "..W.W.W.",
    ]),
    # 12 Aegis Altar: a golden shield, a gem in it
    ("Aegis Altar", [
        "gyyyyyyg",
        "gyggggGg",
        "gygBBgGg",
        "gygBBgGg",
        ".gyggGg.",
        ".gygGGg.",
        "..gyGg..",
        "...gg...",
    ]),
    # 13 Chrono Hourglass: an hourglass, its sand running
    ("Chrono Hourglass", [
        "TTTTTTTT",
        ".cyyyyc.",
        "..cyyc..",
        "...cy...",
        "...yc...",
        "..cyyc..",
        ".cyyyyc.",
        "TTTTTTTT",
    ]),
    # 14 Starfall: a falling star trailing fire
    ("Starfall", [
        "o.......",
        ".o..y...",
        "..o.y...",
        "..yyyyy.",
        "...ywy..",
        "...yoy..",
        "..y...y.",
        "........",
    ]),
]


def cell(rows):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    assert len(rows) == CELL, len(rows)
    for y, row in enumerate(rows):
        assert len(row) == CELL, (y, row)
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), PALETTE[ch] + (255,))
    return img


def main():
    sheet = Image.new("RGBA", (CELL * len(PICKUPS), CELL), (0, 0, 0, 0))
    for i, (_, rows) in enumerate(PICKUPS):
        sheet.paste(cell(rows), (i * CELL, 0))
    sheet.save(OUT)
    print(f"wrote {OUT}")
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        bg = Image.new("RGBA", sheet.size, (40, 30, 56, 255))
        bg.alpha_composite(sheet)
        bg.resize((sheet.width * 16, sheet.height * 16), Image.NEAREST).save(path)
        print(f"preview {path}")


if __name__ == "__main__":
    main()
