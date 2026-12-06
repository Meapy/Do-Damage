"""Draws the Elder Undead Lair's and Elder Abyss's heroic monsters in the game's own look.

    python tools/draw_elder_heroic.py --from <exalted-sanctum>/client/Assets/StreamingAssets/Sheets [--preview <png>]

The monsters come from Exalted Sanctum's Heroic Undead Lair and Infernal Abyss (AGPL-3.0, as this
repository), whose sprites follow Exalt's: muted, finely shaded, dithered. This takes their frames
and redraws them as ours are: each material (steel, bone, plume, flame...) in at most three flat
tones, brighter and more saturated, without dithering or stray pixels, in our colours. The Red
Demon has no sprite there; it is our own Red Demon (lofiChar 16x16 0x41) in the abyss's colours.

Writes, in client/src/kabam/rotmg/assets/custom/images:
- ElderHeroicChars16x16.png: animated characters, a row each, facing right (stand, walk, walk,
  -, attack, attack): `ROWS_16` gives the order. The statues, bone heaps and their rising frames are
  rows of their own, used as alt textures.
- ElderHeroicChars8x8.png: the Malphas Hound, the same way.
- ElderHeroicTraps8x8.png: the new traps, two cells each (dark, then lit), `TRAPS` gives the order.
Their objects are in xml/custom/ElderHeroic.xml. It needs Pillow.
"""
import argparse
import colorsys
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMAGES = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images")
OUR_CHARS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "prod", "images", "lofiChar.png")

# (name, source sheet, kind, where, palette) - kind "char" takes a row of a character sheet
# (frames 0, 1, 2, 4, 5), "cell" one 16x16 object cell put in frame 0
ROWS_16 = [
    ("Living Armor", "undeadLairChars16x16Embed_.png", "char", 13, "armor"),
    ("Living Armor still", "undeadLairObjects16x16Embed_.png", "cell", 65, "armor"),
    ("Living Armor stirring", "undeadLairObjects16x16Embed_.png", "cell", 111, "armor"),
    ("Living Armor standing", "undeadLairObjects16x16Embed_.png", "cell", 112, "armor"),
    ("Living Skeleton", "undeadLairChars16x16Embed_.png", "char", 0, "bone"),
    ("Living Skeleton still", "undeadLairObjects16x16Embed_.png", "cell", 0x20, "bone"),
    ("Living Skeleton stirring", "undeadLairObjects16x16Embed_.png", "cell", 0x21, "bone"),
    ("Living Skeleton standing", "undeadLairObjects16x16Embed_.png", "cell", 0x22, "bone"),
    ("Spectral Skeleton", "undeadLairChars16x16Embed_.png", "char", 3, "spectral"),
    ("Spectral Skeleton still", "undeadLairObjects16x16Embed_.png", "cell", 0x20, "spectral"),
    ("Spectral Skeleton rising", "undeadLairObjects16x16Embed_.png", "cell", 0x22, "spectral"),
    ("Red Demon", None, "ours", 0x41, "demon"),
    ("Magus", "abyssOfDemonsChars16x16Embed_.png", "char", 4, "abyss"),
    ("Sorceress", "abyssOfDemonsChars16x16Embed_.png", "char", 5, "abyss"),
]
ROWS_8 = [
    ("Malphas Hound", "abyssOfDemonsChars8x8Embed_.png", "char", 8, "hound"),
]
# (name, first of its three cells in undeadLairObjects8x8: dark, lit, spent)
TRAPS = [
    ("Boomerang", 250),
    ("Silence", 253),
    ("Spiral", 247),
    ("Split", 238),
]

BLACK = (20, 18, 28)
WHITE = (250, 250, 255)
# our traps' plate (lofiEnvironment 0x51): three flat greys
PLATE = [(67, 67, 67), (85, 85, 85), (107, 107, 107)]

# Each palette: a material's three tones (dark, mid, light) by its hue family; greys by "grey".
# Families: red 345-15, orange 15-45, yellow 45-75, green 75-165, cyan 165-200, blue 200-250,
# violet 250-300, pink 300-345 (degrees).
PALETTES = {
    "armor": {"grey": [(84, 92, 124), (152, 164, 196), (226, 234, 250)],
              "blue": [(84, 92, 124), (152, 164, 196), (226, 234, 250)],
              "violet": [(92, 36, 160), (150, 74, 226), (204, 150, 255)],
              "pink": [(92, 36, 160), (150, 74, 226), (204, 150, 255)],
              "orange": [(150, 96, 30), (220, 160, 52), (255, 216, 120)],
              "yellow": [(150, 96, 30), (220, 160, 52), (255, 216, 120)]},
    "bone": {"grey": [(196, 184, 156), (240, 234, 214), (255, 255, 255)],
             "orange": [(196, 184, 156), (240, 234, 214), (255, 255, 255)],
             "yellow": [(196, 184, 156), (240, 234, 214), (255, 255, 255)],
             "red": [(196, 184, 156), (240, 234, 214), (255, 255, 255)],
             "blue": [(70, 76, 96), (150, 160, 184), (220, 228, 244)]},
    "spectral": {"cyan": [(40, 150, 196), (110, 214, 246), (200, 246, 255)],
                 "blue": [(40, 150, 196), (110, 214, 246), (200, 246, 255)],
                 "grey": [(40, 150, 196), (110, 214, 246), (200, 246, 255)],
                 "green": [(40, 150, 196), (110, 214, 246), (200, 246, 255)]},
    "demon": {"red": [(132, 16, 24), (214, 40, 36), (255, 110, 70)],
              "pink": [(132, 16, 24), (214, 40, 36), (255, 110, 70)],
              "orange": [(200, 90, 20), (255, 160, 40), (255, 226, 110)],
              "yellow": [(200, 90, 20), (255, 200, 40), (255, 240, 140)],
              "grey": [(60, 50, 64), (120, 106, 120), (200, 190, 200)]},
    "abyss": {"red": [(150, 20, 28), (226, 48, 40), (255, 120, 80)],
              "pink": [(150, 20, 28), (226, 48, 40), (255, 120, 80)],
              "orange": [(210, 100, 20), (255, 164, 40), (255, 228, 120)],
              "yellow": [(196, 140, 40), (250, 206, 80), (255, 240, 160)],
              "blue": [(34, 30, 60), (62, 56, 104), (104, 96, 160)],
              "violet": [(34, 30, 60), (62, 56, 104), (104, 96, 160)],
              "grey": [(52, 48, 66), (110, 104, 124), (200, 196, 210)]},
    "hound": {"grey": [(26, 24, 36), (52, 50, 70), (110, 110, 140)],
              "blue": [(26, 24, 36), (52, 50, 70), (150, 156, 196)],
              "violet": [(26, 24, 36), (52, 50, 70), (150, 156, 196)],
              "red": [(170, 10, 20), (240, 30, 30), (255, 120, 100)],
              "pink": [(170, 10, 20), (240, 30, 30), (255, 120, 100)]},
}
# the new traps' glyphs, by trap
TRAP_GLYPHS = {
    "Boomerang": [(150, 70, 10), (255, 150, 40), (255, 220, 150)],
    "Silence": [(30, 80, 170), (80, 150, 255), (190, 220, 255)],
    "Spiral": [(110, 30, 150), (190, 70, 230), (240, 170, 255)],
    "Split": [(30, 120, 40), (80, 210, 80), (190, 255, 170)],
}


def family(r, g, b):
    h, l, s = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
    if s < 0.16 or l < 0.06:
        return "grey"
    d = h * 360
    for name, lo, hi in (("orange", 15, 45), ("yellow", 45, 75), ("green", 75, 165), ("cyan", 165, 200),
                         ("blue", 200, 250), ("violet", 250, 300), ("pink", 300, 345)):
        if lo <= d < hi:
            return name
    return "red"


def lightness(c):
    return colorsys.rgb_to_hls(c[0] / 255, c[1] / 255, c[2] / 255)[1]


def restyle(frames, palette, keep_black=True):
    """Redraws frames (RGBA images) together: each hue family's lightnesses split in three bands
    (over all the frames, so they agree) and painted in the palette's tones; near-black stays
    black, near-white white; then lone pixels take their neighbours' tone (no dithering)."""
    by_family = {}
    for im in frames:
        for c in im.getdata():
            if c[3] < 128:
                continue
            l = lightness(c)
            if keep_black and l < 0.09:
                continue
            by_family.setdefault(family(*c[:3]), []).append(l)
    # the bands split each family's range of lightness in three (by its distinct values, so a
    # tone most of the sprite is painted in doesn't swallow the others)
    cuts = {}
    for fam, ls in by_family.items():
        lo, hi = min(ls), max(ls)
        cuts[fam] = (lo + (hi - lo) / 3, lo + 2 * (hi - lo) / 3)
    out = []
    for im in frames:
        o = Image.new("RGBA", im.size, (0, 0, 0, 0))
        src, dst = im.load(), o.load()
        w, h = im.size
        tone = {}
        for y in range(h):
            for x in range(w):
                c = src[x, y]
                if c[3] < 128:
                    continue
                l = lightness(c)
                if keep_black and l < 0.09:
                    tone[x, y] = ("black", 0)
                    continue
                fam = family(*c[:3])
                pal = palette.get(fam) or palette.get("grey")
                if pal is None:
                    tone[x, y] = ("white" if l > 0.85 else "black", 0)
                    continue
                if l > 0.93 and fam == "grey" and "grey" not in palette:
                    tone[x, y] = ("white", 0)
                    continue
                lo, hi = cuts[fam]
                tone[x, y] = (fam if fam in palette else "grey", 0 if l <= lo else 1 if l <= hi else 2)
        # lone pixels: one whose four neighbours all share another tone of its family takes it
        fixed = dict(tone)
        for (x, y), (fam, t) in tone.items():
            n = [tone.get((x + dx, y + dy)) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            if all(v is not None and v[0] == fam for v in n):
                ts = {v[1] for v in n}
                if len(ts) == 1 and t not in ts:
                    fixed[x, y] = (fam, ts.pop())
        for (x, y), (fam, t) in fixed.items():
            if fam == "black":
                dst[x, y] = BLACK + (255,)
            elif fam == "white":
                dst[x, y] = WHITE + (255,)
            else:
                dst[x, y] = tuple(palette[fam][t]) + (255,)
        out.append(o)
    return out


def cells(path, size):
    im = Image.open(path).convert("RGBA")
    return im, im.width // size


def char_frames(sheet, size, row):
    im, _ = cells(sheet, size)
    return [im.crop((c * size, row * size, c * size + size, row * size + size)) for c in (0, 1, 2, 4, 5)]


def cell(sheet, size, index):
    im, per_row = cells(sheet, size)
    x, y = (index % per_row) * size, (index // per_row) * size
    return im.crop((x, y, x + size, y + size))


def blank(im):
    return im.getbbox() is None


def build_rows(rows, size, src):
    sheet = Image.new("RGBA", (size * 7, size * len(rows)), (0, 0, 0, 0))
    for r, (name, file, kind, where, pal) in enumerate(rows):
        if kind == "char":
            frames = char_frames(os.path.join(src, file), size, where)
        elif kind == "cell":
            frames = [cell(os.path.join(src, file), size, where)]
        else:
            frames = [cell(OUR_CHARS, size, where)]
        drawn = restyle(frames, PALETTES[pal])
        if kind != "cell":
            # walking needs both walk frames (a blank one shows nothing): stand in with the stance
            for i in (1, 2):
                if i >= len(drawn) or blank(drawn[i]):
                    if i < len(drawn):
                        drawn[i] = drawn[0]
                    else:
                        drawn.append(drawn[0])
        for i, f in enumerate(drawn):
            col = (0, 1, 2, 4, 5)[i]
            sheet.alpha_composite(f, (col * size, r * size))
    return sheet


def build_traps(src):
    sheet = Image.new("RGBA", (8 * 2 * len(TRAPS), 8), (0, 0, 0, 0))
    for i, (name, first) in enumerate(TRAPS):
        frames = [cell(os.path.join(src, "undeadLairObjects8x8Embed_.png"), 8, first + k) for k in (0, 1)]
        # the plate in our traps' greys, the glyph (any coloured pixel) in the trap's colours;
        # the dark trap's glyph is the lit one's, dimmed
        glyph = TRAP_GLYPHS[name]
        lit = frames[1]
        for k in (0, 1):
            o = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
            for y in range(8):
                for x in range(8):
                    c = lit.getpixel((x, y))
                    if c[3] < 128:
                        continue
                    _, l, s = colorsys.rgb_to_hls(c[0] / 255, c[1] / 255, c[2] / 255)
                    if s > 0.1 and l > 0.15:
                        tone = glyph[2] if l > 0.7 else glyph[1]
                        if k == 0:
                            tone = glyph[0]
                        o.putpixel((x, y), tone + (255,))
                    else:
                        o.putpixel((x, y), PLATE[0 if l < 0.12 else 1 if l < 0.2 else 2] + (255,))
            sheet.alpha_composite(o, ((2 * i + k) * 8, 0))
    return sheet


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--from", dest="src", required=True, help="Exalted Sanctum's client Sheets folder")
    ap.add_argument("--preview")
    a = ap.parse_args()
    chars16 = build_rows(ROWS_16, 16, a.src)
    chars8 = build_rows(ROWS_8, 8, a.src)
    traps = build_traps(a.src)
    chars16.save(os.path.join(IMAGES, "ElderHeroicChars16x16.png"))
    chars8.save(os.path.join(IMAGES, "ElderHeroicChars8x8.png"))
    traps.save(os.path.join(IMAGES, "ElderHeroicTraps8x8.png"))
    if a.preview:
        z = 6
        w = max(chars16.width, chars8.width * 2, traps.width * 2) * z
        h = (chars16.height + chars8.height * 2 + traps.height * 2) * z + 20
        out = Image.new("RGBA", (w, h), (64, 64, 76, 255))
        y = 0
        for im, s in ((chars16, z), (chars8, 2 * z), (traps, 2 * z)):
            out.alpha_composite(im.resize((im.width * s, im.height * s), Image.NEAREST), (0, y))
            y += im.height * s + 10
        out.save(a.preview)


if __name__ == "__main__":
    main()
