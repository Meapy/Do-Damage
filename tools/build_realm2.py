"""Draws Realm 2's art and writes its game data: the grounds, scenery, walls and monsters of its
eleven event areas (one for each realm event boss), its portal and its key.

    python tools/build_realm2.py [--preview <png>]

The map itself is made by the world server each time a Realm 2 opens
(source/WorldServer/core/worlds/realm2): this script only makes what it is built from. The
monsters' behaviours are in BehaviorDb.Realm2.cs; their projectiles (the index order the
behaviours shoot by) are here, in MOBS.

Outputs (generated, don't edit):
- Realm 2's versions of the realm bosses' own set pieces (realm2/setpieces.py), under
  source/Shared/resources/worlds/Realm2;
- the Pentaract Tower's sprite (realm2/art16.py), in its XML in the server's and the client's
  Encounters;
- the number of the picture of each pet and ally that looks like a land's small monster (LOOKALIKES),
  in the Permapets and CustomItems XML;
- Realm2Grounds.xml and Realm2Objects.xml, in source/Shared/resources/xml/custom and the client's
  custom/xmls (the realm event bosses with their Empowered shots, tools/realm_empowered.py);
- Realm2Chars32x32.png (the camps' bosses and the rest drawn big: realm2/big.py), Realm2Floors128x128.png
  (the pictures painted across floors), Realm2Models128x128.png and custom/objects/realm2*.obj (solid
  scenery, realm2/solid.py);
- the sheets Realm2Env8x8.png (grounds, scenery, walls, the key), Realm2Env16x16.png (the portal), Realm2Env32x32.png (the waystones),
  Realm2Chars8x8.png and Realm2Chars16x16.png (monsters and quest monsters, seven frames each) in
  the client's custom/images, registered for the Rust client by tools/gen_rs_manifest.py.
Type codes are kept stable in tools/realm2/types.json. Needs Pillow.
"""
import glob
import json
import math
import os
import re
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from realm2 import adapt, adapted, art, art16, big, camp_scenery, camps32, camps_art, guards32, land_scenery, land_scenery2, lands32, lands32b, lands32c, setpieces  # noqa: E402
import realm_empowered  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
XML_DIR = os.path.join(ROOT, "source", "Shared", "resources", "xml")
CLIENT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(CLIENT, "custom", "images")
OUT_XML = {
    "grounds": [os.path.join(XML_DIR, "custom", "Realm2Grounds.xml"),
                os.path.join(CLIENT, "custom", "xmls", "Realm2Grounds.xml")],
    "objects": [os.path.join(XML_DIR, "custom", "Realm2Objects.xml"),
                os.path.join(CLIENT, "custom", "xmls", "Realm2Objects.xml")],
}
TYPES = os.path.join(ROOT, "tools", "realm2", "types.json")
GROUND_TYPES = (0x7800, 0x7900)
OBJECT_TYPES = (0x7900, 0x7B00)
ENV8 = ("realm2Env8x8", "Realm2Env8x8.png")
ENV16 = ("realm2Env16x16", "Realm2Env16x16.png")
ENV32 = ("realm2Env32x32", "Realm2Env32x32.png")
CHARS8 = ("realm2Chars8x8", "Realm2Chars8x8.png")
CHARS16 = ("realm2Chars16x16", "Realm2Chars16x16.png")
CHARS32 = ("realm2Chars32x32", "Realm2Chars32x32.png")
FLOORS = ("realm2Floors128x128", "Realm2Floors128x128.png")
MODELS = ("realm2Models128x128", "Realm2Models128x128.png")
MODELS_DIR = os.path.join(CLIENT, "custom", "objects")
BLOCKER = "R2 Blocker"      # invisible: fills the tiles round a model that takes up more than one
COLS = 16           # cells across the environment sheets
CHAR_COLS = 4       # characters across the character sheets (seven frames each)

# ------------------------------------------------------------------------------------------------
# pixels


def picture(rows, pal, size):
    """A pixel map (art.py) as an RGBA image `size` square."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    if len(rows) > size:
        raise ValueError("%d rows, at most %d" % (len(rows), size))
    for y, row in enumerate(rows):
        if len(row) > size:
            raise ValueError("row %d is %d wide, at most %d: %r" % (y, len(row), size, row))
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            if ch not in pal:
                raise ValueError("no colour %r" % ch)
            img.putpixel((x, y), pal[ch] + (255,))
    return img


def shifted(img, dx, dy):
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img, (dx, dy))
    return out


def char_strip(stand, attack, size):
    """The seven frames of a character: stand, walk 1 and 2 (a step's bob), unused, attack 1 and 2,
    and the attack's second cell (blank)."""
    attack = attack or shifted(stand, 1, 0)
    strip = Image.new("RGBA", (size * 7, size), (0, 0, 0, 0))
    for i, frame in enumerate([stand, stand, shifted(stand, 0, -1), stand, stand, attack]):
        strip.paste(frame, (i * size, 0))
    return strip


def _hash(x, y, seed):
    h = (x * 374761393 + y * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return (h ^ (h >> 16)) / 0xFFFFFFFF


def _mix(a, b, f):
    return tuple(int(x + (y - x) * f) for x, y in zip(a, b))


def tile(fn):
    img = Image.new("RGBA", (8, 8))
    for y in range(8):
        for x in range(8):
            img.putpixel((x, y), tuple(fn(x, y)) + (255,))
    return img


# ------------------------------------------------------------------------------------------------
# grounds: each painter makes one 8x8 variant from a seed

def p_speckle(base, dark, light, density=0.14):
    # soft: the flecks are halfway to the base, the rest only a shade off it
    dark, light = _mix(base, dark, 0.55), _mix(base, light, 0.5)

    def paint(seed):
        def px(x, y):
            v = _hash(x, y, seed)
            if v < density / 2:
                return dark
            if v > 1 - density / 2:
                return light
            return _mix(base, dark if _hash(x + 9, y, seed) < 0.5 else light, 0.2 * _hash(x, y + 7, seed))
        return tile(px)
    return paint


def p_grid(base, line, glow=None):
    line = _mix(base, line, 0.55)

    def paint(seed):
        def px(x, y):
            if x == 0 or y == 0:
                return line
            if glow and (x, y) == (1 + seed % 6, 1 + (seed * 3) % 6):
                return glow
            v = _hash(x, y, seed)
            return _mix(base, line, 0.15 * v)
        return tile(px)
    return paint


def p_flagstones(stone, mortar, light):
    # two stones a tile, the seam moving with the seed
    def paint(seed):
        cut = 3 + seed % 3
        def px(x, y):
            if y == 0 or (x == 0 and y < cut) or (x == 4 and y >= cut) or y == cut:
                return mortar
            v = _hash(x, y, seed)
            return _mix(stone, light, 0.45) if v > 0.96 else _mix(stone, mortar, 0.2 * v)
        return tile(px)
    return paint


def p_cracks(base, crack, glow=None, density=0.2):
    def paint(seed):
        pts = set()
        x, y = seed % 8, 0
        for _ in range(10):
            pts.add((x % 8, y % 8))
            x += (1 if _hash(x, y, seed) > 0.5 else -1)
            y += 1
        def px(x, y):
            if (x, y) in pts:
                return glow if glow and _hash(x, y, seed + 1) > 0.4 else crack
            v = _hash(x, y, seed)
            return _mix(base, crack, density * v)
        return tile(px)
    return paint


def p_petals(base, dark, petals):
    def paint(seed):
        def px(x, y):
            v = _hash(x, y, seed)
            if v > 0.9:
                return petals[int(_hash(y, x, seed) * len(petals)) % len(petals)]
            return _mix(base, dark, 0.35 * _hash(x + 3, y + 5, seed))
        return tile(px)
    return paint


def p_comb(base, line, light):
    # a honeycomb: hexagons four pixels across, offset each row of cells
    line, light = _mix(base, line, 0.5), _mix(base, light, 0.5)

    def paint(seed):
        def px(x, y):
            row = y // 4
            cx = (x + (2 if row % 2 else 0)) % 4
            cy = y % 4
            if cy == 0 or cx == 0:
                return line
            return light if (cx, cy) == (1, 1) and _hash(x, y, seed) > 0.4 else base
        return tile(px)
    return paint


def p_water(dark, light, crest):
    def paint(seed):
        def px(x, y):
            v = math.sin((x + y * 0.5 + seed * 1.7) * 0.9) * 0.5 + 0.5
            c = _mix(dark, light, v * 0.6)
            return _mix(c, crest, 0.6) if v > 0.96 and _hash(x, y, seed) > 0.6 else c
        return tile(px)
    return paint


def p_planks(wood, gap, light):
    def paint(seed):
        def px(x, y):
            if y in (0, 4) or (x == (seed * 3) % 8 and y < 4) or (x == (seed * 5 + 4) % 8 and y > 4):
                return gap
            v = _hash(x, y, seed)
            return light if v > 0.88 else _mix(wood, gap, 0.2 * v)
        return tile(px)
    return paint


def p_runes(base, dark, rune):
    shapes = [((2, 2), (3, 2), (4, 2), (3, 3), (3, 4)), ((2, 3), (3, 2), (4, 3), (3, 4)),
              ((2, 2), (2, 3), (2, 4), (3, 4), (4, 4))]
    def paint(seed):
        mark = set(shapes[seed % len(shapes)]) if seed % 2 == 0 else set()
        def px(x, y):
            if (x, y) in mark:
                return rune
            return _mix(base, dark, 0.5 * _hash(x, y, seed))
        return tile(px)
    return paint


def p_quicksand(base, dark, light):
    # rings sinking in round a hollow
    def paint(seed):
        def px(x, y):
            r = math.hypot(x - 3.5 + (seed % 3) - 1, y - 3.5 + (seed % 2)) + _hash(x, y, seed) * 0.8
            v = math.sin(r * 1.3 - seed)
            if v > 0.9 and _hash(x + 3, y, seed) > 0.35:
                return _mix(base, light, 0.6)
            if v < -0.85:
                return _mix(base, dark, 0.55)
            return _mix(base, dark, 0.3 * _hash(x, y, seed))
        return tile(px)
    return paint


def p_stars(base, star, dim):
    def paint(seed):
        def px(x, y):
            v = _hash(x, y, seed)
            if v > 0.985:
                return star
            if v > 0.95:
                return dim
            return _mix(base, (0, 0, 0), 0.4 * _hash(x + 1, y + 2, seed))
        return tile(px)
    return paint


def p_dunes(base, light, dark):
    def paint(seed):
        def px(x, y):
            v = math.sin((x * 0.8 + y * 1.6 + seed) * 0.8)
            if v > 0.85:
                return light
            if v < -0.9:
                return dark
            return _mix(base, light, 0.15 * _hash(x, y, seed))
        return tile(px)
    return paint


def p_hoard(stone, dark, gold, shine):
    # flagstones strewn with coins: a few to a tile, some catching the light
    def paint(seed):
        def px(x, y):
            v = _hash(x, y, seed)
            if v > 0.8:
                return shine if _hash(y, x, seed) > 0.75 else gold
            if v > 0.72:
                return _mix(gold, dark, 0.45)
            if y in (0, 4) or (x == (seed % 4) * 2 and y < 4) or (x == (seed % 3) * 2 + 1 and y > 4):
                return _mix(stone, dark, 0.55)
            return _mix(stone, dark, 0.25 * _hash(x + 5, y, seed))
        return tile(px)
    return paint


def p_carpet(base, border, pattern):
    # a woven rug: a border band round the tile's edge, a diamond in the middle
    def paint(seed):
        def px(x, y):
            if x in (0, 7) or y in (0, 7):
                return border
            d = abs(x - 3.5) + abs(y - 3.5)
            if 1.5 < d < 2.6:
                return pattern
            v = _hash(x, y, seed)
            return _mix(base, border, 0.18 * v)
        return tile(px)
    return paint


C = art.hexc
P = art.PALETTES

# name -> (area, painter, variants, extra XML, minimap colour)
GROUNDS = {
    # shared: the void between the areas, the bridges and the pools that join them
    "R2 Abyss": (None, p_stars(C("#06040e"), C("#c8c0ff"), C("#4a4070")), 4,
                 {"NoWalk": None, "BlendPriority": "-1"}, "0x08060E"),
    "R2 Bridge": (None, p_planks(C("#7a5432"), C("#3a2414"), C("#a8784a")), 3, {"BlendPriority": "20"}, "0x7A5432"),
    "R2 Bridge Rail": (None, p_planks(C("#4e321c"), C("#2a180c"), C("#6e4a2a")), 2,
                       {"NoWalk": None, "BlendPriority": "21"}, "0x4E321C"),
    "R2 Pool Water": (None, p_water(C("#1a5c8a"), C("#48a6d8"), C("#c8f0ff")), 3,
                      {"Sink": None, "Speed": "0.75", "Animate": ("Wave", {"dx": "0.25", "dy": "0.25"}),
                       "BlendPriority": "15"}, "0x2A78AA"),
    # the waystones' circles (RealmManager.TryBeacon): pale flagstones, a ring of glowing runes
    "R2 Waystone Floor": (None, p_flagstones(C("#7c7898"), C("#3a3650"), C("#c8c4e0")), 4,
                          {"BlendPriority": "22"}, "0x7C7898"),
    "R2 Waystone Rune": (None, p_runes(C("#6a6490"), C("#46405e"), C("#7ae8ff")), 4,
                         {"BlendPriority": "23"}, "0x7AE8FF"),
    # the Cubic Expanse
    "R2 Cube Grid": ("cube", p_grid(P["cube"]["1"], P["cube"]["2"]), 4, {"BlendPriority": "5"}, "0x1B2A6B"),
    "R2 Cube Grid Bright": ("cube", p_grid(P["cube"]["2"], P["cube"]["3"], P["cube"]["5"]), 4,
                            {"BlendPriority": "6"}, "0x2F49B5"),
    "R2 Prism Floor": ("cube", p_grid(P["cube"]["4"], P["cube"]["5"], P["cube"]["6"]), 4,
                       {"BlendPriority": "7"}, "0x1F7F9E"),
    # the Watching Dark
    "R2 Dark Soil": ("penta", p_speckle(P["penta"]["2"], P["penta"]["1"], P["penta"]["3"]), 4,
                     {"BlendPriority": "5"}, "0x2A1A36"),
    "R2 Ashen Soil": ("penta", p_speckle(P["penta"]["4"], P["penta"]["1"], P["penta"]["5"]), 4,
                      {"BlendPriority": "6"}, "0x3A3A30"),
    "R2 Ritual Floor": ("penta", p_runes(P["penta"]["1"], P["penta"]["2"], P["penta"]["7"]), 4,
                        {"BlendPriority": "7"}, "0x140C1C"),
    # the Lost Lands
    "R2 Lost Dust": ("lost", p_speckle(P["lost"]["2"], P["lost"]["1"], P["lost"]["3"], 0.2), 4,
                     {"BlendPriority": "5"}, "0x4A5468"),
    "R2 Lost Cracked Earth": ("lost", p_cracks(P["lost"]["2"], P["lost"]["1"], P["lost"]["7"]), 4,
                              {"BlendPriority": "6"}, "0x3A4458"),
    "R2 Lost Flagstones": ("lost", p_flagstones(P["lost"]["3"], P["lost"]["1"], P["lost"]["6"]), 4,
                           {"BlendPriority": "7"}, "0x7A8498"),
    # the Tidepools
    "R2 Tide Sand": ("hermit", p_speckle(C("#c8b480"), C("#9a8658"), C("#ece0b0")), 4,
                     {"BlendPriority": "5"}, "0xC8B480"),
    "R2 Kelp Bed": ("hermit", p_speckle(P["hermit"]["1"], C("#06201e"), P["hermit"]["2"]), 4,
                    {"BlendPriority": "6"}, "0x0E3A3A"),
    "R2 Tide Pool": ("hermit", p_water(C("#0e4458"), C("#3a9cb4"), C("#d8f8ff")), 3,
                     {"Sink": None, "Speed": "0.8", "Animate": ("Wave", {"dx": "0.2", "dy": "0.2"}),
                      "BlendPriority": "4"}, "0x1E6A80"),
    # the Hermit God's lagoon: its deep middle, and the seagrass round his island
    "R2 Deep Tide": ("hermit", p_water(C("#06263a"), C("#16547a"), C("#7ac4e4")), 3,
                     {"Sink": None, "Speed": "0.7", "Animate": ("Wave", {"dx": "0.15", "dy": "0.15"}),
                      "BlendPriority": "3"}, "0x0C3450"),
    "R2 Seagrass": ("hermit", p_speckle(C("#2a7a5a"), C("#0e3a2a"), C("#62c08a"), 0.2), 4,
                    {"BlendPriority": "6"}, "0x2A7A5A"),
    # the Wreck Coast
    "R2 Wet Shingle": ("ship", p_speckle(P["ship"]["2"], P["ship"]["1"], P["ship"]["3"]), 4,
                       {"BlendPriority": "5"}, "0x34443A"),
    "R2 Fog Shallows": ("ship", p_water(C("#22302c"), C("#4a6058"), C("#a8c8b8")), 3,
                        {"Sink": None, "Speed": "0.8", "Animate": ("Wave", {"dx": "0.15", "dy": "0.15"}),
                         "BlendPriority": "4"}, "0x2E3E38"),
    "R2 Wreck Planks": ("ship", p_planks(P["ship"]["5"], P["ship"]["4"], P["ship"]["6"]), 4,
                        {"BlendPriority": "7"}, "0x6C5038"),
    # the Sunken Tombs
    "R2 Tomb Sand": ("sphinx", p_dunes(P["sphinx"]["3"], C("#fff0c0"), P["sphinx"]["2"]), 4,
                     {"BlendPriority": "5"}, "0xE8CC80"),
    "R2 Dune Sand": ("sphinx", p_dunes(P["sphinx"]["2"], P["sphinx"]["3"], P["sphinx"]["1"]), 4,
                     {"BlendPriority": "6"}, "0xB08A40"),
    "R2 Sandstone Tiles": ("sphinx", p_flagstones(C("#d0b070"), P["sphinx"]["1"], P["sphinx"]["8"]), 4,
                           {"BlendPriority": "7"}, "0xD0B070"),
    # sinking sand, as the Tomb's: slow going, and it pulls you under
    "R2 Sinking Sand": ("sphinx", p_quicksand(C("#b08c48"), C("#6e5020"), C("#dcc07a")), 3,
                        {"Sink": None, "Speed": "0.45", "Animate": ("Flow", {"dx": "0.04", "dy": "0.04"}),
                         "BlendPriority": "4"}, "0xA08040"),
    # the Bonefields
    "R2 Blood Soil": ("skull", p_speckle(P["skull"]["2"], P["skull"]["1"], P["skull"]["3"], 0.18), 4,
                      {"BlendPriority": "5"}, "0x701818"),
    "R2 Bone Dust": ("skull", p_speckle(P["skull"]["4"], C("#5a4c38"), P["skull"]["5"], 0.18), 4,
                     {"BlendPriority": "6"}, "0x8A7A60"),
    "R2 Charred Stone": ("skull", p_flagstones(C("#3a2a26"), P["skull"]["1"], P["skull"]["7"]), 4,
                         {"BlendPriority": "7"}, "0x3A2A26"),
    # the Jade Garden
    "R2 Moss Grass": ("garden", p_speckle(P["garden"]["2"], P["garden"]["1"], P["garden"]["3"], 0.18), 4,
                      {"BlendPriority": "5"}, "0x3C6C34"),
    "R2 Petal Grass": ("garden", p_petals(P["garden"]["2"], P["garden"]["1"],
                                          [P["garden"]["5"], P["garden"]["6"], P["garden"]["4"]]), 4,
                       {"BlendPriority": "6"}, "0x4C6C44"),
    "R2 Garden Stones": ("garden", p_flagstones(C("#8a8a84"), C("#4a4a44"), C("#c8c8c0")), 4,
                         {"BlendPriority": "7"}, "0x8A8A84"),
    # the Dragon's Roost: crag rock, scorched earth, the hoard's gold-strewn floor (the ids are the
    # Ashen Caldera's it was before)
    "R2 Obsidian Ground": ("dragon", p_speckle(P["dragon"]["2"], P["dragon"]["1"], P["dragon"]["3"], 0.18), 4,
                           {"BlendPriority": "5"}, "0x4E3A30"),
    "R2 Ash Ground": ("dragon", p_speckle(C("#3a2a22"), C("#22160f"), C("#5a4232"), 0.2), 4,
                      {"BlendPriority": "6"}, "0x3A2A22"),
    "R2 Hoard Floor": ("dragon", p_hoard(C("#3a2c24"), C("#24180f"), P["dragon"]["7"], P["dragon"]["8"]), 4,
                       {"BlendPriority": "8"}, "0x8A6A20"),
    "R2 Magma Cracks": ("dragon", p_cracks(P["dragon"]["1"], P["dragon"]["4"], P["dragon"]["6"], 0.18), 4,
                        {"BlendPriority": "7"}, "0x3A1810"),
    "R2 Lava": ("dragon", p_water(P["dragon"]["4"], P["dragon"]["5"], P["dragon"]["8"]), 3,
                {"Sink": None, "Speed": "0.6", "MinDamage": "50", "MaxDamage": "50",
                 "Animate": ("Flow", {"dx": "0.3", "dy": "0.3"}), "BlendPriority": "3"}, "0xE05010"),
    # the Forgotten Kingdom
    "R2 Kingdom Slate": ("kingdom", p_flagstones(P["kingdom"]["2"], P["kingdom"]["1"], P["kingdom"]["3"]), 4,
                         {"BlendPriority": "5"}, "0x2C3038"),
    "R2 Kingdom Rubble Floor": ("kingdom", p_cracks(P["kingdom"]["3"], P["kingdom"]["1"], None, 0.18), 4,
                                {"BlendPriority": "6"}, "0x4E5462"),
    "R2 Kingdom Mosaic": ("kingdom", p_grid(P["kingdom"]["4"], P["kingdom"]["1"], P["kingdom"]["7"]), 4,
                          {"BlendPriority": "7"}, "0x3A2460"),
    # the Honey Meadow
    "R2 Meadow Grass": ("bees", p_petals(P["bees"]["5"], P["bees"]["4"],
                                         [P["bees"]["3"], C("#f8f8f0"), C("#e070c0")]), 4,
                        {"BlendPriority": "5"}, "0x58A830"),
    "R2 Honeycomb Floor": ("bees", p_comb(P["bees"]["3"], P["bees"]["1"], P["bees"]["8"]), 4,
                           {"BlendPriority": "7"}, "0xF8C030"),
    "R2 Honey Pool": ("bees", p_water(P["bees"]["2"], P["bees"]["3"], P["bees"]["8"]), 3,
                      {"Sink": None, "Speed": "0.55", "Animate": ("Flow", {"dx": "0.05", "dy": "0.05"}),
                       "BlendPriority": "4"}, "0xC07810"),
    # the Thieves' Bazaar: trodden sand, stolen coin strewn about, rugs and gilded tiles where the
    # Gilded Thief keeps its hoard
    "R2 Bazaar Sand": ("thief", p_speckle(C("#b8925a"), C("#7a5a30"), C("#e0c28a"), 0.18), 4,
                       {"BlendPriority": "5"}, "0xB8925A"),
    "R2 Coin Strewn": ("thief", p_hoard(C("#a07a48"), C("#6a4a24"), P["thief"]["5"], P["thief"]["6"]), 4,
                       {"BlendPriority": "6"}, "0xC09040"),
    "R2 Bazaar Carpet": ("thief", p_carpet(P["thief"]["3"], P["thief"]["2"], P["thief"]["5"]), 4,
                         {"BlendPriority": "8"}, "0x8A3478"),
    "R2 Gilded Tiles": ("thief", p_flagstones(C("#c8a050"), P["thief"]["4"], P["thief"]["6"]), 4,
                        {"BlendPriority": "7"}, "0xC8A050"),
    # the Starfall Crater: night-dark rock, ground glittering with stardust, the crater's fused glass
    # and pools of fallen starlight
    "R2 Starlit Rock": ("star", p_speckle(P["star"]["2"], P["star"]["1"], P["star"]["3"], 0.16), 4,
                        {"BlendPriority": "5"}, "0x1C2458"),
    "R2 Stardust Ground": ("star", p_stars(P["star"]["4"], P["star"]["8"], P["star"]["6"]), 4,
                           {"BlendPriority": "6"}, "0x2E2A3C"),
    "R2 Crater Glass": ("star", p_cracks(C("#24203a"), C("#141022"), P["star"]["7"], 0.18), 4,
                        {"BlendPriority": "7"}, "0x24203A"),
    "R2 Starlight Pool": ("star", p_water(C("#1a3a8a"), P["star"]["7"], P["star"]["8"]), 3,
                          {"Sink": None, "Speed": "0.7", "Animate": ("Wave", {"dx": "0.2", "dy": "0.2"}),
                           "BlendPriority": "4"}, "0x3A7AD0"),
    # the Blightwood: rotting moss, white threads of mycelium, the Blight Mother's spoiled soil and
    # its bogs, which sting whoever wades in
    "R2 Blight Moss": ("blight", p_speckle(P["blight"]["3"], P["blight"]["2"], P["blight"]["5"], 0.2), 4,
                       {"BlendPriority": "5"}, "0x5A3A5A"),
    "R2 Mycelium": ("blight", p_cracks(P["blight"]["2"], C("#9a8a9a"), None, 0.16), 4,
                    {"BlendPriority": "6"}, "0x4A3048"),
    "R2 Rot Soil": ("blight", p_speckle(C("#2c2418"), C("#16120c"), P["blight"]["5"], 0.2), 4,
                    {"BlendPriority": "7"}, "0x2C2418"),
    "R2 Blight Bog": ("blight", p_water(P["blight"]["4"], P["blight"]["5"], P["blight"]["8"]), 3,
                      {"Sink": None, "Speed": "0.6", "MinDamage": "20", "MaxDamage": "20",
                       "Animate": ("Flow", {"dx": "0.05", "dy": "0.05"}), "BlendPriority": "4"}, "0x4A6A1A"),
    # the Frozen Barrow: snowfields, rimed ice, the barrow's old flagstones where the Rime Herald
    # waits, and black pools of meltwater that numb whoever wades in
    "R2 Snowfield": ("frost", p_speckle(C("#dce8f4"), C("#b2c6de"), C("#ffffff"), 0.18), 4,
                     {"BlendPriority": "5"}, "0xDCE8F4"),
    "R2 Rime Ice": ("frost", p_cracks(C("#7ab8e0"), C("#d4f2ff"), None, 0.16), 4,
                    {"BlendPriority": "6"}, "0x7AB8E0"),
    "R2 Barrow Flagstones": ("frost", p_flagstones(C("#3e5a7c"), C("#22344c"), C("#6a8cb0")), 4,
                             {"BlendPriority": "7"}, "0x3E5A7C"),
    "R2 Frigid Pool": ("frost", p_water(C("#0c2846"), C("#1e4a74"), C("#9fd2f0")), 3,
                       {"Sink": None, "Speed": "0.6", "MinDamage": "30", "MaxDamage": "30",
                        "Animate": ("Flow", {"dx": "0.05", "dy": "0.05"}), "BlendPriority": "4"}, "0x163A60"),
    # the Plaguebound Church: wet earth and grave moss, the nave's tiles where the Plague Doctor works,
    # and gutters of what he has poured away
    "R2 Church Earth": ("plague", p_speckle(C("#3c4434"), C("#262c20"), C("#5a6448"), 0.2), 4,
                        {"BlendPriority": "5"}, "0x3C4434"),
    "R2 Grave Moss": ("plague", p_speckle(C("#50602c"), C("#34441c"), C("#7c9040"), 0.24), 4,
                      {"BlendPriority": "6"}, "0x50602C"),
    "R2 Nave Tiles": ("plague", p_flagstones(C("#6c7060"), C("#34382c"), C("#8c907c")), 4,
                      {"BlendPriority": "7"}, "0x6C7060"),
    "R2 Plague Water": ("plague", p_water(C("#3c6010"), C("#68981c"), C("#c8f048")), 3,
                        {"Sink": None, "Speed": "0.6", "MinDamage": "25", "MaxDamage": "25",
                         "Animate": ("Flow", {"dx": "0.05", "dy": "0.05"}), "BlendPriority": "4"}, "0x5A8418"),
    # the Haunted Hollow: dusk-dark grass, leaves by the armful, the patch's turned earth, witch's brew
    "R2 Dusk Grass": ("hollow", p_speckle(C("#5c4424"), C("#403018"), C("#86642c"), 0.2), 4,
                      {"BlendPriority": "5"}, "0x5C4424"),
    "R2 Leaf Litter": ("hollow", p_petals(C("#7c4418"), C("#5c300f"), (C("#d83820"), C("#f09020"), C("#d8b030"))), 4,
                       {"BlendPriority": "6"}, "0x9A5418"),
    "R2 Patch Soil": ("hollow", p_dunes(C("#4a2c1c"), C("#60402a"), C("#341c12")), 4,
                      {"BlendPriority": "7"}, "0x4A2C1C"),
    "R2 Witch's Brew": ("hollow", p_water(C("#3c1c6c"), C("#6434a8"), C("#d0a0ff")), 3,
                        {"Sink": None, "Speed": "0.6", "MinDamage": "25", "MaxDamage": "25",
                         "Animate": ("Flow", {"dx": "0.05", "dy": "0.05"}), "BlendPriority": "4"}, "0x5830A0"),
    # the Primeval Jungle: ferny floor and loam, cracked rock with fossils in it, tar that holds on to you
    "R2 Jungle Floor": ("primal", p_speckle(C("#2c6428"), C("#1c481c"), C("#4c8c3c"), 0.24), 4,
                        {"BlendPriority": "5"}, "0x2C6428"),
    "R2 Fern Loam": ("primal", p_speckle(C("#5c4628"), C("#40301a"), C("#48803a"), 0.26), 4,
                     {"BlendPriority": "6"}, "0x5C4628"),
    "R2 Fossil Rock": ("primal", p_cracks(C("#8c7850"), C("#5c4c30"), None, 0.16), 4,
                       {"BlendPriority": "7"}, "0x8C7850"),
    "R2 Tar Pit": ("primal", p_water(C("#14100e"), C("#241c1a"), C("#5c4c48")), 3,
                   {"Sink": None, "Speed": "0.35",
                    "Animate": ("Flow", {"dx": "0.02", "dy": "0.02"}), "BlendPriority": "4"}, "0x1C1614"),
    # the camps' (camps_art.py, Realm2Camps.cs): a tavern's boards, a pack's trampled earth, a hoard
    # spilled over rock, old weathered stone, a smith's cinders, a brood's mulch, a parade ground
    "R2 Tavern Boards": ("tavern", p_planks(P["tavern"]["3"], P["tavern"]["1"], C("#b07c4c")), 4,
                         {"BlendPriority": "8"}, "0x8E5C34"),
    "R2 Trampled Earth": ("pack", p_speckle(C("#5c4838"), C("#3a2c22"), C("#80684e"), 0.2), 4,
                          {"BlendPriority": "6"}, "0x5C4838"),
    "R2 Dragon Gold": ("hoard", p_hoard(C("#4a3a30"), C("#2c201a"), P["hoard"]["3"], P["hoard"]["8"]), 4,
                       {"BlendPriority": "7"}, "0x9A7428"),
    "R2 Old Stones": ("falsword", p_flagstones(P["falsword"]["3"], P["falsword"]["1"], C("#b0b6c4")), 4,
                      {"BlendPriority": "7"}, "0x848A98"),
    "R2 Forge Cinders": ("forge", p_cracks(P["forge"]["2"], C("#1c1a20"), None, 0.1), 4,
                         {"BlendPriority": "7"}, "0x38343E"),
    "R2 Nest Mulch": ("brood", p_speckle(C("#4a3418"), P["brood"]["1"], P["brood"]["5"], 0.2), 4,
                      {"BlendPriority": "7"}, "0x4A3418"),
}

# ------------------------------------------------------------------------------------------------
# scenery: name -> kind ("block": stands in the way, "plain": walk through, "flat": on the ground)
# and size range

DECOR = {
    "R2 Cube Crystal": ("block", 100, 130), "R2 Floating Cube": ("plain", 80, 100),
    "R2 Cube Monolith": ("block", 120, 150), "R2 Cube Shards": ("flat", 100, 100),
    "R2 Dead Tree": ("block", 130, 160), "R2 Dead Sapling": ("plain", 90, 110),
    "R2 Eye Stalk": ("block", 90, 120), "R2 Bone Pile": ("flat", 100, 100),
    "R2 Broken Pillar": ("block", 110, 140), "R2 Lost Crystal": ("block", 90, 120),
    "R2 Gravestone": ("block", 90, 110), "R2 Withered Shrub": ("plain", 90, 110),
    "R2 Coral": ("block", 100, 130), "R2 Giant Shell": ("block", 100, 120),
    "R2 Seaweed": ("plain", 90, 120), "R2 Barnacle Rock": ("block", 100, 130),
    "R2 Broken Mast": ("block", 120, 150), "R2 Wreck Hull": ("block", 110, 130),
    "R2 Anchor": ("block", 90, 110), "R2 Barrel": ("block", 80, 100),
    "R2 Obelisk": ("block", 120, 150), "R2 Broken Statue": ("block", 100, 120),
    "R2 Sandstone Block": ("block", 100, 110), "R2 Tomb Urn": ("plain", 80, 100),
    "R2 Skull Totem": ("block", 100, 120), "R2 Rib Cage": ("flat", 100, 100),
    "R2 Bone Brazier": ("block", 90, 110), "R2 Blood Spike": ("block", 100, 130),
    "R2 Blossom Tree": ("block", 130, 160), "R2 Stone Lantern": ("block", 90, 110),
    "R2 Bamboo": ("block", 110, 140), "R2 Garden Shrub": ("plain", 100, 120),
    "R2 Dragon Bones": ("flat", 100, 120), "R2 Obsidian Spire": ("block", 110, 140),
    "R2 Ember Vent": ("plain", 90, 110), "R2 Charred Tree": ("block", 120, 150),
    "R2 Fallen Column": ("block", 100, 120), "R2 Forgotten Statue": ("block", 110, 130),
    "R2 Soul Brazier": ("block", 90, 110), "R2 Kingdom Rubble": ("flat", 100, 100),
    "R2 Giant Flower": ("plain", 100, 140), "R2 Sunflower": ("plain", 110, 140),
    "R2 Small Hive": ("block", 90, 110), "R2 Clover Bush": ("plain", 100, 120),
    "R2 Bridge Fence": ("block", 100, 100),
    "R2 Mossy Pillar": ("block", 100, 120), "R2 Toppled Lantern": ("block", 100, 110),
    "R2 Dragon Egg": ("block", 80, 100), "R2 Gold Hoard": ("flat", 100, 100), "R2 Dragon Nest": ("flat", 100, 110),
    "R2 Bazaar Tent": ("block", 130, 160), "R2 Coin Pile": ("flat", 90, 110),
    "R2 Loot Chest": ("block", 90, 100), "R2 Gilded Urn": ("block", 80, 100),
    "R2 Star Shard": ("block", 100, 130), "R2 Meteor Rock": ("block", 100, 130),
    "R2 Stardust": ("flat", 100, 100), "R2 Astral Spire": ("block", 120, 150),
    "R2 Giant Toadstool": ("block", 130, 170), "R2 Blight Puffball": ("plain", 90, 120),
    "R2 Rot Stump": ("block", 100, 120), "R2 Spore Patch": ("flat", 100, 100), "R2 Glowcap": ("plain", 90, 110),
    "R2 Ice Spire": ("block", 110, 150), "R2 Frozen Grave": ("block", 90, 110), "R2 Snow Drift": ("flat", 100, 110),
    "R2 Icicle Cluster": ("plain", 90, 110), "R2 Frost Brazier": ("block", 90, 110),
    "R2 Torn Prayers": ("flat", 100, 100), "R2 Plague Weed": ("plain", 90, 110),
    "R2 Blown Leaves": ("flat", 100, 100), "R2 Spilt Candy": ("flat", 90, 100),
    "R2 Fern Patch": ("plain", 110, 150), "R2 Old Footprint": ("flat", 130, 160),
    **camps_art.DECOR,
}

# braziers, vents and lanterns flicker: their glow letters swap for a second frame
FLICKER = {"R2 Bone Brazier", "R2 Soul Brazier", "R2 Ember Vent", "R2 Stone Lantern", "R2 Glowcap", "R2 Star Shard",
           "R2 Frost Brazier"} | camps_art.FLICKER

# ------------------------------------------------------------------------------------------------
# monsters: name -> (shown as, health, defence, size, flags, projectiles)
# a projectile: (object id, damage, speed, lifetime ms, {extras})
# flags: q quest (with its level), f flying, s stationary (doesn't move), g counts as a god, e one of
# the realm events' own (in both realms: not a Realm 2 land's group), o one of the Godlands' gods (in
# both realms, the group Gods)

def shot(obj, damage, speed, life, **extra):
    return (obj, damage, speed, life, extra)


MOBS = {
    # --- the Cubic Expanse
    "R2 Cubelet": ("Cubelet", 900, 8, 80, "g", [shot("Blue Bolt", 70, 70, 1100)]),
    "R2 Prism Sentinel": ("Prism Sentinel", 2000, 15, 100, "gf", [
        shot("Crystal Shard", 90, 55, 2000), shot("Blue Star", 60, 80, 1200, effect=("Slowed", 2))]),
    "R2 Shard Walker": ("Shard Walker", 1800, 12, 75, "g", [shot("Crystal Bolt", 110, 80, 1000)]),
    "R2 Cube Overseer": ("Cube Overseer", 2400, 18, 110, "gf", [shot("Blue Magic", 100, 60, 2000)]),
    "R2 Tesseract": ("Tesseract", 14000, 22, 120, "f", [
        shot("Crystal Shard", 120, 60, 2500), shot("Blue Star", 90, 45, 3000, effect=("Slowed", 2)),
        shot("Purple Magic", 140, 80, 1500)], 19),
    "R2 Hypercube Warden": ("Hypercube Warden", 12000, 25, 120, "", [
        shot("Silver Shield", 150, 60, 1500, multi=True), shot("Blue Bolt", 100, 90, 1300),
        shot("Crystal Shard", 110, 40, 3200)], 18),
    # --- the Watching Dark
    "R2 Floating Eye": ("Floating Eye", 1800, 10, 100, "gf", [shot("Red Star", 90, 60, 1800)]),
    "R2 Eye Swarmer": ("Eye Swarmer", 700, 5, 70, "gf", [shot("Red Fire", 60, 90, 900)]),
    "R2 Gazer": ("Gazer", 2200, 15, 110, "gf", [
        shot("White Bolt", 120, 50, 2700, size=120), shot("Purple Star", 0, 70, 3000, effect=("Blind", 3))]),
    "R2 Watcher Stalk": ("Watcher Stalk", 1600, 20, 110, "gs", [
        shot("Red Fire", 100, 70, 2000), shot("Darkness Bolt", 80, 50, 3000, effect=("Darkness", 2))]),
    "R2 Eye of the Pentagram": ("Eye of the Pentagram", 15000, 20, 120, "f", [
        shot("Red Star", 120, 60, 2500), shot("Darkness Bolt", 100, 40, 4000, effect=("Blind", 2)),
        shot("Red Shard Bolt", 150, 100, 1000)], 19),
    "R2 Elder Watcher": ("Elder Watcher", 12000, 18, 120, "f", [
        shot("White Bolt", 140, 50, 3000, size=130), shot("Purple Star", 0, 70, 3000, effect=("Blind", 3)),
        shot("Red Star", 110, 70, 1800)], 18),
    # --- the Lost Lands
    "R2 Lost Sentry": ("Lost Sentry", 2000, 16, 75, "g", [
        shot("Blade", 110, 90, 600), shot("White Shard Bolt", 90, 70, 1500)]),
    "R2 Forsaken Archer": ("Forsaken Archer", 1700, 8, 75, "g", [shot("Blue Arrow", 110, 120, 1200)]),
    "R2 Wailing Wraith": ("Wailing Wraith", 1600, 5, 75, "gf", [
        shot("White Flame", 80, 50, 2000, effect=("Slowed", 2))]),
    "R2 Ruin Golem": ("Ruin Golem", 2800, 25, 85, "g", [shot("Grey Star", 130, 40, 2500)]),
    "R2 Sentry Captain": ("Sentry Captain", 12000, 22, 120, "", [
        shot("Blade", 140, 90, 700), shot("White Shard Bolt", 110, 70, 1800), shot("Blue Arrow", 120, 120, 1300)], 18),
    "R2 Forgotten Warlord": ("Forgotten Warlord", 15000, 25, 130, "", [
        shot("Dark Gray Spinner", 140, 50, 2500), shot("Silver Shield", 160, 70, 1200, multi=True),
        shot("White Shard Bolt", 120, 80, 1600)], 19),
    # --- the Tidepools
    "R2 Hermit Brute": ("Hermit Brute", 2400, 22, 110, "g", [shot("Aqua Missile", 110, 60, 1500)]),
    "R2 Tide Snapper": ("Tide Snapper", 1600, 10, 90, "g", [
        shot("Blue Boomerang", 90, 70, 1400, multi=True)]),
    "R2 Barnacle Turret": ("Barnacle Turret", 1500, 18, 100, "gs", [shot("Aqua Missile", 90, 55, 2000)]),
    "R2 Kelp Lurker": ("Kelp Lurker", 1800, 8, 100, "g", [
        shot("Green Spinner", 90, 40, 2600, effect=("Slowed", 2))]),
    "R2 Shellback Champion": ("Shellback Champion", 14000, 30, 130, "", [
        shot("Aqua Missile", 140, 60, 2000), shot("Blue Bolt", 110, 90, 1300),
        shot("Blue Boomerang", 130, 70, 1800, multi=True)], 18),
    "R2 Ancient Snapper": ("Ancient Snapper", 12000, 20, 130, "", [
        shot("Blue Boomerang", 150, 80, 1600, multi=True), shot("Aqua Missile", 110, 55, 2200),
        shot("Deep Sea Blast", 130, 45, 2600)], 19),
    # --- the Wreck Coast
    "R2 Drowned Buccaneer": ("Drowned Buccaneer", 1900, 12, 75, "g", [
        shot("Blade", 120, 100, 500), shot("Grey Boomerang", 90, 70, 1200)]),
    "R2 Spectral Gull": ("Spectral Gull", 800, 4, 80, "gf", [shot("Feather", 60, 90, 900)]),
    "R2 Bone Gunner": ("Bone Gunner", 1700, 15, 75, "g", [shot("Black Ball", 140, 50, 2200, size=130)]),
    "R2 Wreck Wraith": ("Wreck Wraith", 1700, 6, 70, "gf", [
        shot("Green Magic", 90, 60, 1800, effect=("Slowed", 2))]),
    "R2 Phantom Sloop": ("Phantom Sloop", 2600, 15, 85, "g", [
        shot("Black Ball", 120, 55, 2000, size=110), shot("Green Magic", 80, 70, 1400)]),
    "R2 Phantom Quartermaster": ("Phantom Quartermaster", 13000, 20, 120, "", [
        shot("Green Star", 130, 60, 2400), shot("Black Ball", 160, 45, 2500, size=140),
        shot("Black Missile", 110, 70, 1800)], 18),
    "R2 Abyssal Kraken": ("Abyssal Kraken", 15000, 18, 140, "", [
        shot("Deep Sea Blast", 150, 50, 2600), shot("Black Missile", 110, 70, 2000),
        shot("Aqua Missile", 110, 50, 2600)], 19),
    # --- the Sunken Tombs
    "R2 Scarab": ("Scarab", 700, 15, 70, "g", [shot("Yellow Shard Bolt", 70, 80, 800)]),
    "R2 Tomb Mummy": ("Tomb Mummy", 2000, 12, 75, "g", [
        shot("White Bullet", 100, 60, 1600, effect=("Slowed", 2))]),
    "R2 Jackal Guard": ("Jackal Guard", 1800, 16, 75, "g", [shot("Yellow Missile", 120, 90, 1200)]),
    "R2 Sun Obelisk": ("Sun Idol", 2200, 30, 80, "gs", [shot("Yellow Energy Shot", 110, 55, 2500)]),
    "R2 Tomb Sentinel": ("Tomb Pharaoh", 14000, 24, 130, "", [
        shot("Yellow Energy Shot", 130, 55, 2600), shot("Yellow Missile", 140, 90, 1400),
        shot("Blue Bolt", 100, 55, 2400)], 18),
    "R2 Sand Scourge": ("Sand Scourge", 12000, 18, 130, "", [
        shot("Yellow Shard Bolt", 110, 80, 1200), shot("Brown Magic", 100, 50, 2400, effect=("Slowed", 3)),
        shot("Green Bolt", 120, 70, 1700, effect=("Bleeding", 2))], 19),
    # --- the Bonefields
    "R2 Bone Flayer": ("Bone Flayer", 1900, 12, 100, "g", [shot("White Shard Bolt", 110, 90, 900)]),
    "R2 Skull Wisp": ("Skull Wisp", 900, 5, 90, "gf", [shot("Fire Bolt", 90, 70, 1400)]),
    "R2 Blood Imp": ("Blood Imp", 1500, 8, 90, "g", [shot("Red Fire", 90, 80, 1200)]),
    "R2 Shrine Cultist": ("Shrine Cultist", 1800, 10, 75, "g", [shot("Cultist Fire Shot", 110, 60, 2000)]),
    "R2 Shrine Keeper": ("Shrine Keeper", 14000, 20, 120, "", [
        shot("Cultist Fire Shot", 140, 60, 2400), shot("Red Star", 110, 70, 1800),
        shot("White Shard Bolt", 110, 55, 2200)], 19),
    "R2 Marrow Fiend": ("Marrow Fiend", 12000, 22, 130, "", [
        shot("White Shard Bolt", 120, 80, 1600), shot("Red Shard Bolt", 150, 100, 1000),
        shot("White Bolt", 130, 45, 2600)], 18),
    # --- the Jade Garden
    "R2 Komainu": ("Komainu", 2000, 20, 75, "g", [shot("Grey Star", 110, 60, 1400)]),
    "R2 Oni Mask": ("Oni Mask", 1800, 10, 65, "gf", [shot("Red Fire", 100, 70, 1500)]),
    "R2 Kitsune Spirit": ("Kitsune Spirit", 1700, 8, 70, "g", [
        shot("Cyan Magic", 90, 80, 1500), shot("Pink Bolt", 80, 60, 2000)]),
    "R2 Lantern Wisp": ("Blossom Wisp", 900, 5, 60, "gf", [shot("Fire Bullet", 80, 60, 1600)]),
    "R2 Oni Warlord": ("Oni Warlord", 14000, 24, 130, "", [
        shot("Red Fire", 130, 75, 1700), shot("Silver Shield", 160, 65, 1200, multi=True),
        shot("Red Star", 110, 60, 2000)], 19),
    "R2 Jade Golem": ("Jade Golem", 15000, 30, 130, "", [
        shot("Crystal Green Shard", 140, 50, 2400), shot("Green Bolt", 110, 80, 1400),
        shot("Grey Star", 120, 42, 3000)], 18),
    # --- the Dragon's Roost
    "R2 Drakeling": ("Drakeling", 1700, 10, 70, "gf", [shot("Fire Bolt", 100, 80, 1200)]),
    "R2 Magma Salamander": ("Kobold Hoarder", 1800, 14, 75, "g", [shot("Fire Missile", 110, 60, 1600)]),
    "R2 Ember Wyrm": ("Ember Wyvern", 1600, 10, 80, "gf", [
        shot("Dragon Attack Red Spinning Fireball", 100, 50, 2400, amplitude=0.5, frequency=2)]),
    "R2 Obsidian Golem": ("Hoard Mimic", 3000, 30, 80, "g", [
        shot("LOD Red Big Fireball", 150, 40, 2500)]),
    "R2 Wyrm Matriarch": ("Wyrm Matriarch", 15000, 22, 140, "f", [
        shot("Dragon Attack Red Firewave", 160, 60, 1600, multi=True), shot("Fire Bolt", 110, 70, 2000),
        shot("Fire Missile", 120, 45, 2800)], 19),
    "R2 Elder Drake": ("Elder Drake", 13000, 24, 130, "", [
        shot("LOD Red Spinning Fireball", 140, 55, 2200), shot("Fire Missile", 120, 70, 1800),
        shot("Cultist Fire Shot", 130, 50, 2400)], 18),
    # --- the Forgotten Kingdom
    "R2 Shattered Knight": ("Shattered Knight", 2000, 22, 80, "g", [
        shot("Silver Shield", 120, 70, 800, multi=True), shot("Blade", 110, 90, 600)]),
    "R2 Forgotten Mage": ("Forgotten Mage", 1700, 8, 75, "g", [
        shot("Violet Missile", 100, 80, 1600), shot("Purple Magic", 90, 60, 2000)]),
    "R2 Stone Gargoyle": ("Stone Gargoyle", 1800, 25, 80, "gf", [shot("Grey Star", 100, 70, 1300)]),
    "R2 Soul Lantern": ("Soul Lantern", 1100, 10, 90, "gf", [shot("Cyan Magic", 80, 50, 2400)]),
    "R2 Forgotten Archmage": ("Forgotten Archmage", 13000, 18, 120, "", [
        shot("Violet Missile", 130, 70, 2200), shot("Purple Star", 90, 60, 2000, effect=("Quiet", 2)),
        shot("Blue Magic", 110, 45, 2800)], 19),
    "R2 King's Champion": ("King's Champion", 15000, 28, 130, "", [
        shot("Silver Shield", 160, 70, 1400, multi=True), shot("Blade", 130, 100, 700),
        shot("Yellow Energy Shot", 130, 55, 2400)], 18),
    # --- the Honey Meadow
    "R2 Worker Bee": ("Worker Bee", 700, 4, 55, "gf", [shot("EH Yellow Stinger Small", 70, 90, 800)]),
    "R2 Hornet Drone": ("Hornet Drone", 1600, 10, 65, "gf", [shot("EH Red Stinger Small", 100, 100, 900)]),
    "R2 Honey Slime": ("Honey Slime", 1900, 12, 100, "g", [
        shot("Yellow Energy Shot", 90, 40, 2000, effect=("Slowed", 3))]),
    "R2 Pollen Sprite": ("Pollen Sprite", 900, 4, 90, "gf", [
        shot("Green Spinner", 60, 50, 2000, effect=("Slowed", 1))]),
    "R2 Royal Guard Bee": ("Royal Guard Bee", 13000, 20, 130, "f", [
        shot("EH Yellow Glaive", 140, 70, 1800, multi=True), shot("EH Yellow Stinger Small", 100, 90, 1100),
        shot("EH Red Stinger Small", 90, 55, 2200)], 18),
    "R2 Hornet Queen": ("Hornet Queen", 15000, 18, 140, "f", [
        shot("EH Red Glaive", 150, 70, 1800, multi=True), shot("EH Red Stinger Small", 110, 100, 1100),
        shot("EH Yellow Stinger Small", 90, 50, 2400)], 19),
    # --- the Thieves' Bazaar
    "R2 Hoard Rat": ("Hoard Rat", 700, 4, 70, "g", [shot("Golden Coin", 60, 90, 700)]),
    "R2 Cutpurse": ("Cutpurse", 1700, 8, 90, "g", [shot("Gold Blade", 100, 110, 700)]),
    "R2 Bazaar Bruiser": ("Bazaar Bruiser", 2600, 22, 110, "g", [shot("Golden Blast", 130, 45, 2000, size=120)]),
    "R2 Gold Gremlin": ("Gold Gremlin", 1500, 6, 85, "g", [shot("Golden Coin", 80, 80, 1400)]),
    "R2 Bandit King": ("Bandit King", 14000, 22, 130, "", [
        shot("Gold Blade", 150, 110, 900, multi=True), shot("Golden Coin", 110, 70, 1800),
        shot("Blade", 130, 80, 1100)], 19),
    "R2 Gilded Effigy": ("Gilded Effigy", 15000, 30, 130, "", [
        shot("Gold Fireball", 140, 55, 2400), shot("Treasurer Star Y", 110, 80, 1600),
        shot("Golden Coin", 100, 50, 2600)], 18),
    # --- the Starfall Crater
    "R2 Star Mote": ("Star Mote", 800, 5, 70, "gf", [shot("Starbound Mote", 60, 80, 1000)]),
    "R2 Astral Sentinel": ("Astral Sentinel", 2600, 25, 100, "g", [
        shot("Blue Star", 110, 60, 1800), shot("White Shard Bolt", 90, 90, 1100)]),
    "R2 Meteorling": ("Meteorling", 1500, 8, 85, "gf", [shot("Fire Bolt", 100, 90, 1000)]),
    "R2 Void Watcher": ("Void Watcher", 2000, 12, 100, "gf", [
        shot("Purple Star", 100, 60, 2200), shot("Blue Star", 70, 40, 3000, effect=("Slowed", 2))]),
    "R2 Star Prism": ("Star Prism", 14000, 25, 130, "f", [
        shot("White Prism", 140, 60, 2200), shot("Starbound Mote", 100, 90, 1400),
        shot("Red Star", 110, 60, 2200), shot("Yellow Missile", 110, 60, 2200), shot("Green Star", 110, 60, 2200), shot("Purple Magic", 110, 60, 2200)], 19),
    "R2 Comet Wraith": ("Comet Wraith", 13000, 18, 120, "f", [
        shot("LOD Blue Fireball", 140, 70, 1800), shot("Blue Star", 100, 60, 2000),
        shot("White Bolt", 120, 50, 2400)], 18),
    # --- the Blightwood
    "R2 Spore Puff": ("Spore Puff", 800, 4, 75, "g", [
        shot("GC Purple Mushroom Spore", 60, 50, 1500)]),
    "R2 Rot Shambler": ("Rot Shambler", 2600, 18, 110, "g", [
        shot("Green Gas", 110, 35, 3000, effect=("Slowed", 2))]),
    "R2 Shroom Brute": ("Shroom Brute", 2000, 15, 95, "g", [shot("GC Purple Mushroom Spear", 110, 90, 900)]),
    "R2 Blight Webspinner": ("Blight Webspinner", 1600, 8, 90, "g", [
        shot("Purple Spit", 100, 70, 1500, effect=("Slowed", 2))]),
    "R2 Mycelial Horror": ("Mycelial Horror", 15000, 24, 140, "", [
        shot("GC Green Mushroom Blast", 140, 50, 2400),
        shot("GC Purple Mushroom Spore", 100, 40, 3000, effect=("Sick", 3)),
        shot("Crystal Green Shard", 120, 55, 2200)], 19),
    "R2 Rotcap Elder": ("Rotcap Elder", 14000, 28, 140, "", [
        shot("GC Green Mushroom Wave", 150, 55, 1800, multi=True), shot("Green Gas", 90, 30, 3200, effect=("Slowed", 2)),
        shot("GC Purple Mushroom Spore", 100, 42, 2800)], 18),
    # --- the Frozen Barrow: the Ice Tomb's dead (its shots), out in the realm
    "R2 Ice Mite": ("Ice Mite", 800, 10, 75, "g", [shot("Frost Fang", 60, 90, 500)]),
    "R2 Barrow Mummy": ("Barrow Mummy", 2400, 18, 100, "g", [
        shot("Rime Shard", 100, 70, 1600, effect=("Slowed", 1.5)), shot("Tomb Snowflake", 70, 45, 2300)]),
    "R2 Rime Wraith": ("Rime Wraith", 1700, 8, 100, "gf", [
        shot("Wraith Wisp", 100, 70, 1900, effect=("Darkness", 1), amplitude=0.7, frequency=1.4)]),
    "R2 Frostfang Wolf": ("Frostfang Wolf", 1800, 12, 100, "g", [
        shot("Frost Fang", 110, 110, 600, effect=("Bleeding", 1.5))]),
    "R2 Barrow Colossus": ("Barrow Colossus", 15000, 28, 140, "", [
        shot("Ice Boulder", 150, 45, 2400, size=140), shot("Steel Shard", 120, 70, 1600, effect=("Armor Broken", 2)),
        shot("Rime Shard", 110, 50, 2600)], 19),
    "R2 Frostfang Packmother": ("Frostfang Packmother", 13000, 20, 130, "", [
        shot("Frost Fang", 140, 120, 700, effect=("Bleeding", 2)), shot("Rime Shard", 110, 80, 1500, effect=("Slowed", 1.5)),
        shot("White Shard Bolt", 100, 55, 2200)], 18),
    # --- the Plaguebound Church: what the Plague Doctor's patients turned into
    "R2 Plague Rat": ("Plague Rat", 1700, 10, 62, "g", [
        shot("Green Spider Bite", 100, 100, 700, effect=("Bleeding", 1.5)), shot("Acid Bubble", 80, 50, 1800)]),
    "R2 Bell Penitent": ("Bell Penitent", 2000, 14, 70, "g", [
        shot("Sound Wave", 95, 60, 1900, multi=True), shot("Gold Fireball", 100, 70, 1500)]),
    "R2 Leech Bearer": ("Leech Bearer", 2400, 18, 72, "g", [
        shot("Blood Proj", 90, 65, 1700, effect=("Bleeding", 2)), shot("Acid Bubble Large", 110, 45, 2200)]),
    "R2 Hollow Bellringer": ("The Hollow Bellringer", 15000, 28, 130, "", [
        shot("Sun Shockwave", 130, 50, 2400, multi=True), shot("Sound Wave", 110, 75, 1900, effect=("Dazed", 1)),
        shot("Gold Fireball", 120, 45, 3000)], 19),
    "R2 Plague Abbess": ("The Plague Abbess", 13000, 20, 125, "", [
        shot("Green Gas", 100, 35, 3200, effect=("Sick", 2)), shot("Poison Fireball", 130, 75, 1700),
        shot("Candle Fireball", 110, 55, 2500)], 18),
    # --- the Haunted Hollow
    "R2 Sickle Scarecrow": ("Sickle Scarecrow", 2200, 14, 72, "g", [
        shot("Scythe Dagger", 110, 90, 900), shot("Scythe Dagger Large", 95, 55, 2000)]),
    "R2 Hollow Bat": ("Hollow Bat", 1700, 6, 62, "gf", [
        shot("Orange Sonic Bat Wave", 90, 65, 1800, effect=("Confused", 0.8)), shot("Purple Batshot", 80, 90, 1300)]),
    "R2 Harvest Ghost": ("Harvest Ghost", 1900, 10, 68, "gf", [
        shot("Candle Fireball", 100, 65, 1800), shot("Ghostly Blast", 85, 45, 2400)]),
    "R2 Headless Rider": ("The Headless Rider", 14000, 24, 135, "", [
        shot("Pumpkin", 140, 70, 2000, size=110), shot("Green Magic", 110, 50, 2600), shot("Scythe Dagger Large", 120, 90, 1100)], 19),
    "R2 Hollow Witch": ("The Hollow Witch", 12500, 18, 125, "", [
        shot("Purple Magic", 120, 50, 2700), shot("Spooky Sparkle 9000", 100, 80, 1700, effect=("Hallucinating", 3)),
        shot("Orange Pumpkin Blast", 130, 60, 2100)], 18),
    # --- the Primeval Jungle
    "R2 Raptor": ("Raptor", 1800, 10, 68, "g", [
        shot("Brown Claw", 115, 110, 600, effect=("Bleeding", 1.5)), shot("Feather", 75, 70, 1500)]),
    "R2 Club Tail": ("Club Tail", 2600, 28, 78, "g", [
        shot("Small Mossy V", 100, 55, 2000), shot("Bone Proj", 90, 70, 1600)]),
    "R2 Pterosaur": ("Pterosaur", 1600, 6, 72, "gf", [
        shot("Deadwater Macaw Feather", 85, 85, 1500), shot("Feather", 100, 60, 1900)]),
    "R2 Tyrant King": ("The Tyrant King", 15000, 24, 145, "", [
        shot("Brown Claw", 160, 110, 800, size=140, effect=("Bleeding", 2)), shot("Sound Wave", 115, 60, 2300, multi=True),
        shot("Bone Proj", 110, 70, 2000)], 19),
    "R2 Horned Elder": ("The Horned Elder", 15000, 30, 140, "", [
        shot("Slag Boulder", 140, 50, 2500, size=120), shot("Bone Proj", 120, 80, 1600, effect=("Armor Broken", 2)),
        shot("Leaf Twirl", 100, 45, 2900)], 18),
    # --- the camps (BehaviorDb.Realm2Camps.cs): a boss each, a quest, and those round it
    "R2 Haunted Piano": ("Haunted Piano", 7000, 10, 100, "s", [
        shot("Harp Notes Small", 45, 50, 2400), shot("Harp Notes Large", 70, 75, 1600),
        shot("Beer Shockwave", 60, 55, 1500, multi=True)], 10),
    "R2 Tavern Brawler": ("Tavern Brawler", 900, 6, 90, "", [shot("Beer Bottle", 45, 70, 900)]),
    "R2 Tavern Cutlass": ("Tavern Cutlass", 1100, 10, 90, "", [shot("Blade", 60, 90, 450)]),
    "R2 Pack Alpha": ("Pack Alpha", 9000, 14, 100, "", [
        shot("Blade", 80, 120, 450, multi=True), shot("Grey Star", 65, 60, 1800),
        shot("Sound Wave", 50, 70, 1500, effect=("Slowed", 1.5))], 12),
    "R2 Pack Wolf": ("Pack Wolf", 1300, 6, 90, "", [shot("Blade", 60, 100, 400)]),
    "R2 Beast Merchant": ("Beast Merchant", 9000, 12, 90, "", [
        shot("ChainScytheProj", 65, 70, 1300), shot("Golden Coin", 55, 60, 1800)], 12),
    "R2 Smuggled Tiger": ("Smuggled Tiger", 2600, 8, 110, "", [shot("Blade", 75, 110, 450)]),
    "R2 Smuggled Basilisk": ("Smuggled Basilisk", 2600, 12, 100, "", [
        shot("Basilisk Acid", 60, 55, 1800, effect=("Slowed", 1.5))]),
    "R2 Smuggled Unicorn": ("Smuggled Unicorn", 2600, 8, 100, "", [shot("White Shard Bolt", 60, 80, 1300)]),
    "R2 Smuggled Parrot": ("Smuggled Parrot", 900, 2, 70, "f", [shot("Deadwater Parrot Feather", 45, 80, 900)]),
    "R2 False Sword": ("False Sword in the Stone", 13000, 20, 115, "s", [
        shot("Gold Blade", 75, 70, 1700), shot("Purple Star", 70, 50, 2400), shot("Blade", 95, 110, 900, multi=True)], 14),
    "R2 Rebel Commander": ("Rebel Commander", 15000, 20, 95, "", [
        shot("Silver Shield", 100, 65, 1300, multi=True), shot("Grey Missile", 80, 80, 1500), shot("Blue Bolt", 75, 60, 2000)], 15),
    "R2 Rebel Engineer": ("Rebel Engineer", 2600, 12, 110, "", [shot("Iron Rivet", 65, 70, 1500)]),
    "R2 Rebel Sharpshooter": ("Rebel Sharpshooter", 2200, 6, 110, "", [shot("Blue Arrow", 110, 130, 1300)]),
    "R2 Rebel Brawler": ("Rebel Bruiser", 2600, 18, 110, "", [shot("Blade", 85, 100, 500)]),
    "R2 Critter Brood": ("Giant Critter Brood", 20000, 18, 130, "s", [
        shot("Insectile Spike", 100, 60, 2200), shot("Insectile Goo", 80, 45, 2600, effect=("Slowed", 2)),
        shot("Larva Spit", 110, 75, 1500)], 17),
    "R2 Critter Egg": ("Critter Egg", 700, 4, 100, "s", []),
    "R2 Critter Hatchling": ("Critter Hatchling", 500, 2, 70, "", [shot("Insectile Spike", 55, 80, 700)]),
    "R2 Critter Skitterer": ("Critter Skitterer", 3500, 14, 110, "", [shot("Green Spider Venom", 85, 65, 1500)]),
    "R2 Critter Goliath": ("Critter Goliath", 9000, 20, 95, "", [
        shot("Larva Spit", 100, 60, 2000), shot("Insectile Goo", 80, 50, 2200, effect=("Slowed", 1.5))]),
    "R2 Infernal Ironsmith": ("Infernal Ironsmith", 22000, 24, 115, "", [
        shot("Forge Hammer", 130, 80, 1400), shot("Forge Spark", 90, 60, 1800), shot("Fire Bolt", 100, 70, 1700)], 18),
    "R2 Infernal Anvil": ("Infernal Anvil", 1000, 0, 75, "s", [shot("Forge Spark", 80, 50, 1900)]),
    "R2 Forged Sword": ("Forged Sword", 3500, 18, 130, "f", [shot("Blade", 115, 110, 500), shot("Fire Bolt", 90, 60, 1400)]),
    "R2 Forged Axe": ("Forged Axe", 4500, 24, 130, "f", [shot("Fire Missile", 110, 60, 1300)]),
    "R2 Forged Spear": ("Forged Spear", 3500, 14, 130, "f", [shot("Fire Bolt", 100, 100, 1300)]),
    "R2 Slumbering Dragon": ("Slumbering Dragon", 26000, 26, 135, "", [
        shot("Dragon Attack Red Small Fireball", 120, 70, 1900), shot("Gold Fireball", 95, 50, 2600),
        shot("Dragon Attack Red Firewave", 140, 60, 1500, multi=True)], 19),
    "R2 Dragon's Treasure": ("Dragon's Treasure", 9000, 10, 95, "s", [shot("Golden Coin", 70, 50, 2000)]),
    # the sealed waystones' guardians
    "R2 Iron Marshal": ("Iron Marshal", 30000, 26, 130, "", [
        shot("Blade", 130, 110, 700, multi=True), shot("Red BigBullet", 110, 60, 2000), shot("Gold Bullet", 95, 85, 1600)], 19),
    "R2 Marshal's Soldier": ("Marshal's Soldier", 4200, 14, 100, "", [shot("Gold Bullet", 95, 95, 1300)]),
    "R2 Gilded Magistrate": ("Gilded Magistrate", 28000, 20, 130, "f", [
        shot("Gold Shot", 110, 45, 3200), shot("Purple Magic", 100, 65, 1900), shot("Golden Blast", 130, 50, 1800, size=120)], 19),
    "R2 Magistrate's Double": ("Gilded Magistrate", 2500, 0, 130, "f", [shot("Purple Magic", 70, 60, 1700)]),
    "R2 Pale Prophet": ("Pale Prophet", 28000, 18, 125, "f", [
        shot("Sunspark", 100, 55, 2400), shot("Darkness Bolt", 100, 45, 2900), shot("White Star Stunner", 120, 70, 1500)], 19),
    "R2 Orb of Dawn": ("Orb of Dawn", 6000, 10, 90, "f", [shot("Sun Bullet", 95, 60, 1800)]),
    "R2 Orb of Dusk": ("Orb of Dusk", 6000, 10, 90, "f", [shot("Darkness Star", 85, 45, 2400, effect=("Slowed", 1.2))]),
    # --- the realm events' own monsters (both realms: RealmManager's events, BehaviorDb.RealmEvents.cs)
    # the Gilded Thief, its decoys (named as it is) and the coffers it drops, some of them mimics
    "Gilded Thief": ("Gilded Thief", 30000, 20, 130, "e", [
        shot("Golden Coin", 60, 70, 1200), shot("Gold Blade", 110, 100, 800),
        shot("Golden Blast", 90, 50, 2000, size=120)], 20),
    "Gilded Decoy": ("Gilded Thief", 3000, 0, 130, "e", [shot("Golden Coin", 40, 70, 1000)]),
    "Gilded Coffer": ("Gilded Coffer", 4000, 0, 110, "es", []),
    "Gilded Mimic": ("Gilded Mimic", 6000, 10, 110, "e", [
        shot("Gold Fireball", 100, 60, 1600), shot("Golden Coin", 70, 80, 1200)]),
    # the Starborn Colossus, its satellites and the star fragments it sheds
    "Starborn Colossus": ("Starborn Colossus", 60000, 30, 170, "e", [
        shot("Colossal Star", 150, 45, 3000), shot("Blue Star", 90, 70, 2400), shot("White Planet Blast", 120, 55, 2600),
        shot("Starbound Mote", 80, 90, 1500), shot("Purple Star", 110, 40, 3500)], 20),
    "Star Satellite": ("Star Satellite", 6000, 15, 90, "ef", [shot("Blue Star", 80, 60, 1800)]),
    "Star Fragment": ("Star Fragment", 1500, 5, 80, "ef", [shot("Fire Bolt", 70, 80, 900)]),
    # the Blight Mother, the spore pods she spreads and the sporelings they burst into
    "Blight Mother": ("Blight Mother", 55000, 25, 200, "e", [
        shot("GC Purple Mushroom Spore", 100, 40, 3000, effect=("Sick", 3)), shot("GC Green Mushroom Wave", 130, 60, 1800),
        shot("Green Gas", 80, 30, 3500, effect=("Slowed", 2)), shot("Poison Fireball", 140, 70, 1500)], 20),
    "Blight Spore Pod": ("Spore Pod", 2500, 0, 100, "es", [
        shot("GC Purple Mushroom Spore", 70, 50, 1800, effect=("Sick", 2))]),
    "Sporeling": ("Sporeling", 1200, 5, 80, "e", [shot("GC Green Mushroom Spear", 70, 80, 900)]),
    # the Rime Herald, who opens the way to the Ice Tomb, the sarcophagi it raises and the dead in them
    "Rime Herald": ("Rime Herald", 55000, 30, 200, "e", [
        shot("Glacial Lance", 150, 100, 1400, effect=("Slowed", 1.5)), shot("Tomb Snowflake", 110, 45, 3200),
        shot("Hailstone", 140, 50, 2600, size=120), shot("Frost Bolt", 120, 70, 1800, effect=("Slowed", 2))], 20),
    "Herald's Sarcophagus": ("Frozen Sarcophagus", 6000, 0, 130, "es", [shot("Tomb Snowflake", 80, 45, 1800)]),
    "Herald's Dead": ("Barrow Dead", 3000, 15, 100, "e", [
        shot("Rime Shard", 90, 70, 1500, effect=("Slowed", 1.5))]),
    # the Plague Doctor, his cures (worse than what they're for) and the rats that come for what's spilt
    "Plague Doctor": ("The Plague Doctor", 60000, 28, 150, "e", [
        shot("Poison Fireball", 140, 80, 1700), shot("Green Gas", 100, 32, 3600, effect=("Sick", 2)),
        shot("Acid Bubble Large", 120, 55, 2600), shot("Blood Proj", 110, 70, 2000, effect=("Bleeding", 2))], 20),
    "Plague Cure": ("The Doctor's Cure", 4500, 10, 85, "es", [shot("Acid Bubble", 85, 45, 2100)]),
    "Spilt Cure": ("Spilt Cure", 1000, 0, 80, "es", []),
    # the Possessed Pumpkin and the small ones round it, which wake when it does
    "Possessed Pumpkin": ("The Possessed Pumpkin", 60000, 32, 155, "e", [
        shot("Pumpkin", 150, 60, 2400, size=130), shot("Flame Breath", 110, 75, 1500), shot("Orange Pumpkin Blast", 120, 48, 3200),
        shot("Orange Pumpkin Wave", 130, 55, 2400, multi=True)], 20),
    "Possessed Pumpkinling": ("Pumpkinling", 3000, 12, 75, "e", [shot("Orange Pumpkin Blast", 85, 70, 1400)]),
    # the Ancient Kaiju: claws, a leap, and the light down its back that comes out of its mouth
    "Ancient Kaiju": ("The Ancient Kaiju", 65000, 34, 180, "e", [
        shot("Brown Claw", 150, 90, 1300, size=150), shot("Blue Power Wave", 130, 110, 1500),
        shot("Colossal Rock", 130, 48, 3000), shot("Blue Star", 100, 60, 2800)], 20),
    # --- the newer gods of the Godlands, from the old myths (both realms: RealmManager's Mountains,
    # BehaviorDb.Godlands.cs)
    # Loki: plays a trick at random, and now and then it backfires
    "Trickster Loki": ("Loki", 8000, 15, 110, "go", [
        shot("Gold Blade", 100, 100, 900), shot("Green Star", 85, 60, 2000),
        shot("Green Magic", 120, 55, 2400, size=130), shot("Green Bolt", 95, 90, 1300)]),
    "Loki Illusion": ("Loki", 1200, 0, 110, "o", [shot("Gold Blade", 60, 100, 900)]),
    # Chronos: the hands of time sweep round him, and on the hour he strikes
    "Chronos": ("Chronos", 9000, 22, 120, "go", [
        shot("Rewind Blade", 85, 55, 2600), shot("Grey Star", 120, 40, 3200, size=120),
        shot("Silver Shield", 110, 70, 1800, multi=True)]),
    # Raijin: his lightning finds whoever stands still
    "Raijin": ("Raijin", 7000, 10, 120, "gfo", [
        shot("Water Shot", 75, 90, 1100), shot("Lightning Bolt", 110, 120, 900, effect=("Slowed", 1)),
        shot("Static Star", 90, 45, 2500, amplitude=0.6, frequency=1.5)]),
    # the twins, Apollo and Artemis: each grieves when the other falls
    "Apollo": ("Apollo", 6000, 15, 110, "go", [
        shot("Sunspark", 85, 90, 1100), shot("Sun Bullet", 110, 60, 1800), shot("Sun Shockwave", 130, 50, 2000, multi=True)]),
    "Huntress Artemis": ("Artemis", 6000, 15, 110, "go", [
        shot("Blue Arrow", 110, 120, 1100), shot("Moon Shot", 90, 50, 2600, amplitude=0.8, frequency=1),
        shot("Static Star", 0, 40, 2600, effect=("Darkness", 2))]),
    # Fenrir: leaps on his prey, bites, howls, and brings his pups
    "Fenrir": ("Fenrir", 10000, 20, 130, "go", [
        shot("Blade", 120, 130, 420, multi=True), shot("White Shard Bolt", 85, 70, 1500),
        shot("Grey Star", 90, 60, 1600), shot("Sound Wave", 110, 60, 1600, multi=True)]),
    "Fenrir Pup": ("Wolf Pup", 400, 0, 80, "o", [shot("Blade", 45, 90, 600)]),
}

# a Godlands god's sounds (where its land's would be)
OWN_SOUNDS = {
    "Trickster Loki": ("monster/djinn_hit", "monster/djinn_death"),
    "Chronos": ("monster/ghost_god_hit", "monster/ghost_god_death"),
    "Raijin": ("monster/cube_god_hit", "monster/cube_god_death"),
    "Loki Illusion": ("monster/djinn_hit", "monster/djinn_death"),
    "Apollo": ("monster/medusa_hit", "monster/medusa_death"),
    "Huntress Artemis": ("monster/medusa_hit", "monster/medusa_death"),
    "Fenrir": ("monster/lizard_god_hit", "monster/lizard_god_death"),
    "Fenrir Pup": ("monster/lizard_god_hit", "monster/lizard_god_death"),
}

# each monster's land
AREAS = {n: e[0] for d in (art.MOBS8, art.MOBS16, art.QUESTS16, adapted.ADAPTED) for n, e in d.items()}

SOUNDS = {
    "cube": ("monster/cube_god_hit", "monster/cube_god_death"),
    "penta": ("monster/beholder_hit", "monster/beholder_death"),
    "lost": ("monster/ghost_god_hit", "monster/ghost_god_death"),
    "hermit": ("monster/crab_hit", "monster/crab_death"),
    "ship": ("monster/pirates_hit", "monster/pirates_death"),
    "sphinx": ("monster/mummy_hit", "monster/mummy_death"),
    "skull": ("monster/skeletons_hit", "monster/skeletons_death"),
    "garden": ("monster/stone_walls_hit", "monster/stone_walls_death"),
    "dragon": ("monster/lizard_god_hit", "monster/lizard_god_death"),
    "kingdom": ("monster/knights_hit", "monster/knights_death"),
    "bees": ("monster/flies_hit", "monster/flies_death"),
    "thief": ("monster/goblins_hit", "monster/goblins_death"),
    "star": ("monster/golems_hit", "monster/golems_death"),
    "blight": ("monster/slimes_hit", "monster/slimes_death"),
    "frost": ("monster/mummies_hit", "monster/mummies_death"),
    "plague": ("monster/zombies_hit", "monster/zombies_death"),
    "hollow": ("monster/ghosts_hit", "monster/ghosts_death"),
    "primal": ("monster/lizard_god_hit", "monster/lizard_god_death"),
    # the camps
    "guard": ("monster/stone_walls_hit", "monster/stone_walls_death"),
    "tavern": ("monster/pirates_hit", "monster/pirates_death"),
    "pack": ("monster/lizard_god_hit", "monster/lizard_god_death"),
    "merchant": ("monster/goblins_hit", "monster/goblins_death"),
    "falsword": ("monster/stone_walls_hit", "monster/stone_walls_death"),
    "rebel": ("monster/knights_hit", "monster/knights_death"),
    "brood": ("monster/spiders_hit", "monster/spiders_death"),
    "forge": ("monster/golems_hit", "monster/golems_death"),
    "hoard": ("monster/lizard_god_hit", "monster/lizard_god_death"),
}

PORTAL_ID = "Realm2"            # /spawn realm2 finds it by name
BEACON_ID = "R2 Waystone Beacon"
TOWER_XML = [os.path.join(XML_DIR, "prod", "EmbeddedData_EncountersCXML.xml"),
             os.path.join(CLIENT, "prod", "xmls", "Encounters.xml")]
# pets and an ally drawn as a land's small monster, in XML of their own: each points at that monster's
# 16x16 picture, which is kept on the sheet for it even where the monster itself is drawn at 32x32 now
PERMAPETS_XML = [os.path.join(XML_DIR, "prod", "EmbeddedData_PermapetsCXML.xml"),
                 os.path.join(CLIENT, "prod", "xmls", "Permapets.xml")]
ITEMS_XML = [os.path.join(XML_DIR, "custom", "CustomItems.xml"),
             os.path.join(CLIENT, "custom", "xmls", "CustomItems.xml")]
LOOKALIKES = [(PERMAPETS_XML, oid + suffix, like) for oid, like in (
                  ("Abyssal Krakenling", "R2 Abyssal Kraken"), ("Ember Matriarch", "R2 Wyrm Matriarch"),
                  ("Kitsune Spirit", "R2 Kitsune Spirit"), ("Jade Golem", "R2 Jade Golem"),
                  ("Ember Wyrmling", "R2 Ember Wyrm"), ("Oni Warlord", "R2 Oni Warlord"),
                  ("Lantern Wisp", "R2 Lantern Wisp")) for suffix in ("", " Generator")] + \
             [(ITEMS_XML, "Blight Mother Ally%s Summon" % kind, "Blight Mother") for kind in ("", " Forged", " Forged Bond")]
# the eleven lands, in the order their gems go round the portal's arch
LANDS = ["cube", "penta", "lost", "hermit", "ship", "sphinx", "skull", "garden", "dragon", "kingdom", "bees"]
PORTAL_NAME = "Realm 2"
KEY_ID = "Realm 2 Key"

# ------------------------------------------------------------------------------------------------
# types


class Types:
    def __init__(self):
        self.data = json.load(open(TYPES)) if os.path.exists(TYPES) else {"grounds": {}, "objects": {}}

    def get(self, kind, name):
        table = self.data[kind]
        if name not in table:
            lo, hi = GROUND_TYPES if kind == "grounds" else OBJECT_TYPES
            used = set(int(v, 16) for v in table.values())
            free = next(t for t in range(lo, hi) if t not in used)
            table[name] = "0x%04X" % free
        return table[name]

    def save(self):
        os.makedirs(os.path.dirname(TYPES), exist_ok=True)
        with open(TYPES, "w", newline="\n") as f:
            json.dump(self.data, f, indent=1, sort_keys=True)
            f.write("\n")


# ------------------------------------------------------------------------------------------------
# sheets


class Sheet:
    """Cells `w` by `h` (a character's seven frames are one cell), `cols` to a row."""

    def __init__(self, w, h=None, cols=COLS):
        self.w, self.h, self.cols, self.cells = w, h or w, cols, []

    def add(self, img):
        self.cells.append(img)
        return len(self.cells) - 1

    def save(self, path):
        rows = max(1, (len(self.cells) + self.cols - 1) // self.cols)
        out = Image.new("RGBA", (self.cols * self.w, rows * self.h), (0, 0, 0, 0))
        for i, img in enumerate(self.cells):
            out.paste(img, ((i % self.cols) * self.w, (i // self.cols) * self.h))
        out.save(path)
        return out


def sub(parent, tag, text=None, **attrs):
    e = ET.SubElement(parent, tag, attrs)
    if text is not None:
        e.text = str(text)
    return e


def texture(parent, file, index, tag="Texture"):
    t = sub(parent, tag)
    sub(t, "File", file)
    sub(t, "Index", "0x%02x" % index)
    return t


def flicker(rows):
    swap = {"7": "8", "8": "7", "y": "8"}
    return ["".join(swap.get(c, c) for c in row) for row in rows]


def paint_wall(area, face, top, style):
    pal = art.PALETTES[area]
    f, t = pal[face], pal[top]
    dark = _mix(f, (0, 0, 0), 0.45)
    light = _mix(t, (255, 255, 255), 0.25)

    def face_px(x, y):
        if style == "brick":
            if y % 4 == 3 or (x == (0 if (y // 4) % 2 == 0 else 4) and y % 4 != 3):
                return dark
        elif style == "grid":
            if x in (0, 7) or y in (0, 7):
                return dark
            if (x, y) in ((3, 3), (4, 4)):
                return pal["5"]
        elif style == "planks":
            if x % 3 == 0:
                return dark
        elif style == "comb":
            row = y // 4
            cx = (x + (2 if row % 2 else 0)) % 4
            if y % 4 == 0 or cx == 0:
                return dark
        v = _hash(x, y, len(area) * 31)
        return _mix(f, dark, 0.35 * v) if style == "rough" or v < 0.8 else _mix(f, light, 0.3)

    def top_px(x, y):
        v = _hash(x, y, len(area) * 17)
        if x in (0, 7) or y in (0, 7):
            return _mix(t, dark, 0.4)
        return _mix(t, light, 0.4 * v)

    return tile(face_px), tile(top_px)


def model_file(name):
    """The OBJ file a model is written to (tools/gen_rs_manifest.py lists them)."""
    return "realm2" + re.sub(r"\W", "", name[3:]) + ".obj"


def solid_scenery(types, sheets, models, floors):
    """The models and the painted floors (camp_scenery.py), as objects."""
    out = []
    for name, (builder, fills, shadow, effect) in models.items():
        mesh, img = builder()
        cell = sheets[0].add(img)
        with open(os.path.join(MODELS_DIR, model_file(name)), "w", newline="\n") as f:
            f.write(mesh.obj(name).replace("build_nexus_garden.py", "build_realm2.py"))
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "Class", "GameObject")
        sub(o, "Model", name)
        texture(o, MODELS[0], cell)
        for tag in ("Static", "OccupySquare", "EnemyOccupySquare"):
            sub(o, tag)
        sub(o, "ShadowSize", 0)
        sub(o, "ModelContrast", 0.5)
        sub(o, "ModelShadow", shadow)
        if effect:
            sub(o, "Effect", effect[0], **effect[1])
        out.append(o)
    for name, (paint, frames) in floors.items():
        cells = [sheets[1].add(img) for img in camp_scenery.floor(paint, frames)]
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "Class", "GameObject")
        texture(o, FLOORS[0], cells[0])
        if frames > 1:
            anim = sub(o, "Animation", prob="1.0")
            for c in cells:
                texture(sub(anim, "Frame", time="0.6"), FLOORS[0], c)
        sub(o, "Size", 100)
        sub(o, "DrawOnGround")
        sub(o, "GroundSize", camp_scenery.SPAN)
        sub(o, "ShadowSize", 0)
        sub(o, "Static")
        sub(o, "NoMiniMap")
        out.append(o)
    return out


def build(preview=None):
    types = Types()
    env8, env16 = Sheet(8), Sheet(16)
    chars8, chars16 = Sheet(56, 8, CHAR_COLS), Sheet(112, 16, CHAR_COLS)
    chars32 = Sheet(224, 32, CHAR_COLS)
    env32 = Sheet(32)
    models128, floors128 = Sheet(128, cols=8), Sheet(128, cols=8)
    grounds, objects = [], []

    # grounds
    for name, (area, painter, variants, extra, colour) in GROUNDS.items():
        g = ET.Element("Ground", {"type": types.get("grounds", name), "id": name})
        cells = [env8.add(painter(i * 7 + 3)) for i in range(variants)]
        if len(cells) == 1:
            texture(g, ENV8[0], cells[0])
        else:
            rt = sub(g, "RandomTexture")
            for c in cells:
                texture(rt, ENV8[0], c)
        for tag, val in extra.items():
            if isinstance(val, tuple):
                sub(g, tag, val[0], **val[1])
            else:
                sub(g, tag, val)
        sub(g, "Color", colour)
        grounds.append(g)

    # scenery
    for name, (area, rows) in art.DECOR8.items():
        kind, lo, hi = DECOR[name]
        pal = art.PALETTES[area]
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "Class", "GameObject")
        index = env8.add(picture(rows, pal, 8))
        texture(o, ENV8[0], index)
        if name in FLICKER:
            second = env8.add(picture(flicker(rows), pal, 8))
            anim = sub(o, "Animation", prob="1.0")
            for i in (index, second):
                fr = sub(anim, "Frame", time="0.25")
                texture(fr, ENV8[0], i)
        if lo != hi:
            sub(o, "MinSize", lo)
            sub(o, "MaxSize", hi)
            sub(o, "SizeStep", 5)
        else:
            sub(o, "Size", lo)
        if kind == "flat":
            sub(o, "DrawOnGround")
        sub(o, "Static")
        if kind == "block":
            sub(o, "OccupySquare")
            sub(o, "EnemyOccupySquare")
        objects.append(o)

    # walls
    for name, (area, face, top, style) in art.WALLS.items():
        face_img, top_img = paint_wall(area, face, top, style)
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "Class", "Wall")
        texture(o, ENV8[0], env8.add(face_img))
        t = sub(o, "Top")
        texture(t, ENV8[0], env8.add(top_img))
        sub(o, "HitSound", "monster/stone_walls_hit")
        sub(o, "DeathSound", "monster/stone_walls_death")
        for tag in ("Static", "FullOccupy", "OccupySquare", "EnemyOccupySquare", "BlocksSight"):
            sub(o, tag)
        objects.append(o)

    # solid scenery, painted floors, and what fills the tiles round a big model
    parts = (camp_scenery, guards32, land_scenery, land_scenery2)
    for part in parts:
        objects += solid_scenery(types, (models128, floors128), part.MODELS, part.FLOORS)
    # an OBJ no model writes any more would still be listed and loaded (gen_rs_manifest.py)
    files = [model_file(name) for part in parts for name in part.MODELS]
    assert len(set(files)) == len(files), "two models write the same OBJ file"
    for old in glob.glob(os.path.join(MODELS_DIR, "realm2*.obj")):
        if os.path.basename(old) not in files:
            os.remove(old)
    o = ET.Element("Object", {"type": types.get("objects", BLOCKER), "id": BLOCKER})
    sub(o, "Class", "GameObject")
    texture(o, ENV8[0], env8.add(Image.new("RGBA", (8, 8), (0, 0, 0, 0))))
    for tag in ("Static", "NoMiniMap", "OccupySquare", "EnemyOccupySquare"):
        sub(o, tag)
    sub(o, "ShadowSize", 0)
    objects.append(o)

    # monsters
    # each a strip of seven frames: drawn here (art.py) or adapted from the game's art (adapted.py)
    pictures = {}
    drawn = [(n, e, 8) for n, e in art.MOBS8.items()] + [(n, e, 16) for n, e in list(art.MOBS16.items()) + list(art.QUESTS16.items())]
    for name, (area, stand, attack, *own), size in drawn:
        pal = dict(art.PALETTES[area])
        pal.update({k: art.hexc(v) for k, v in (own[0] if own else {}).items()})
        s = picture(stand, pal, size)
        a = picture(attack, pal, size) if attack else None
        pictures[name] = (size, char_strip(s, a, size))
    for name, (area, spec) in adapted.ADAPTED.items():
        if name in pictures:
            raise SystemExit("%s is both drawn and adapted" % name)
        img = adapt.adapt(spec, art.PALETTES[area])
        # 16 by 16, or 8 by 8 (the first row only of a monster with a row for each way it faces)
        cell = img.width // 7
        if img.height > cell:
            img = img.crop((0, 0, img.width, cell))
        pictures[name] = (cell, img)

    small = dict(pictures)          # before the big ones take their names (LOOKALIKES)
    for part in (camps32, guards32, lands32, lands32b, lands32c):
        for name, (area, draw) in part.SPRITES.items():
            pictures[name] = (32, big.strip(draw))
            AREAS[name] = area

    for name, entry in MOBS.items():
        shown, hp, defence, size, flags, shots = entry[:6]
        level = entry[6] if len(entry) > 6 else None
        area = AREAS[name]
        cell, strip = pictures[name]
        sheet, sheet_name = {32: (chars32, CHARS32[0]), 16: (chars16, CHARS16[0]), 8: (chars8, CHARS8[0])}[cell]
        index = sheet.add(strip)
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "DisplayId", shown)
        sub(o, "Class", "Character")
        sub(o, "Enemy")
        # an area's monsters heal each other (HealGroup); the events' own and the gods are apart
        sub(o, "Group", "Gods" if "o" in flags else "Realm events" if "e" in flags else "Realm 2 " + area)
        at = sub(o, "AnimatedTexture")
        sub(at, "File", sheet_name)
        sub(at, "Index", index)
        hit, death = OWN_SOUNDS.get(name) or SOUNDS[area]
        sub(o, "HitSound", hit)
        sub(o, "DeathSound", death)
        sub(o, "Size", size)
        sub(o, "MaxHitPoints", hp)
        sub(o, "Defense", defence)
        if level:
            sub(o, "Level", level)
            sub(o, "Quest")
            sub(o, "StasisImmune")
        elif "e" in flags:
            sub(o, "StasisImmune")
        if "g" in flags:
            sub(o, "God")
        if "f" in flags:
            sub(o, "Flying")
        for i, (obj, damage, speed, life, extra) in enumerate(shots):
            p = sub(o, "Projectile", id=str(i))
            sub(p, "ObjectId", obj)
            sub(p, "Damage", damage)
            sub(p, "Speed", speed)
            sub(p, "LifetimeMS", life)
            if "size" in extra:
                sub(p, "Size", extra["size"])
            if "amplitude" in extra:
                sub(p, "Amplitude", extra["amplitude"])
                sub(p, "Frequency", extra["frequency"])
            if extra.get("multi"):
                sub(p, "MultiHit")
            if "effect" in extra:
                cond, dur = extra["effect"]
                sub(p, "ConditionEffect", cond, duration=str(dur))
        # an event boss's shots for when its event comes Empowered (tools/realm_empowered.py)
        if name in realm_empowered.REALM2:
            for pid, obj, speed, damage, psize, life, effects, multi in realm_empowered.shots(name, [s[1] for s in shots]):
                p = sub(o, "Projectile", id=str(pid))
                sub(p, "ObjectId", obj)
                sub(p, "Speed", speed)
                sub(p, "Damage", damage)
                sub(p, "Size", psize)
                sub(p, "LifetimeMS", life)
                for cond, dur in effects:
                    sub(p, "ConditionEffect", cond, duration=str(dur))
                if multi:
                    sub(p, "MultiHit")
        objects.append(o)
    missing = set(pictures) - set(MOBS)
    if missing:
        raise SystemExit("drawn but not in MOBS: %s" % sorted(missing))

    # the portal: a gateway like the realm's, a gem for each land round its arch and a vortex
    # turning inside (realm2/art16.py), four frames
    frames = [env16.add(f) for f in art16.portal_frames([art.PALETTES[k]["8"] for k in LANDS])]
    o = ET.Element("Object", {"type": types.get("objects", PORTAL_ID), "id": PORTAL_ID})
    sub(o, "DisplayId", PORTAL_NAME)
    sub(o, "Class", "Portal")
    sub(o, "IntergamePortal")
    # the client draws a NexusPortal's name under it, as the realms' ("Realm 2: Zenith (3/85)")
    sub(o, "NexusPortal")
    sub(o, "DungeonName", PORTAL_NAME)
    texture(o, ENV16[0], frames[0])
    sub(o, "Size", 140)
    anim = sub(o, "Animation", prob="1.0")
    for i in frames:
        fr = sub(anim, "Frame", time="0.15")
        texture(fr, ENV16[0], i)
    objects.append(o)

    # the waystone beacon: where players arrive once the realm has one, and teleport to; and one still
    # sealed, held by its guardian
    for name, shown, sealed in ((BEACON_ID, "Waystone", False), ("R2 Sealed Waystone", "Sealed Waystone", True)):
        frames = [env32.add(guards32.waystone(i, sealed).img) for i in range(4)]
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "DisplayId", shown)
        sub(o, "Class", "GameObject")
        texture(o, ENV32[0], frames[0])
        sub(o, "Size", 130)
        anim = sub(o, "Animation", prob="1.0")
        for i in frames:
            fr = sub(anim, "Frame", time="0.25")
            texture(fr, ENV32[0], i)
        for tag in ("Static", "OccupySquare", "EnemyOccupySquare"):
            sub(o, tag)
        objects.append(o)

    # the Pentaract Tower's frames (dim, lit, blazing, veins) and its corpse, written into its XML
    tower = [env16.add(f) for f in art16.tower_frames()]
    corpse = env16.add(art16.tower_corpse())
    retexture_tower(tower, corpse)

    # the pets and the ally that look like a small monster
    cells = {}
    for paths, oid, like in LOOKALIKES:
        if like not in cells:
            cells[like] = chars16.add(small[like][1])
        point_at(paths, oid, cells[like])

    # the key
    o = ET.Element("Object", {"type": types.get("objects", KEY_ID), "id": KEY_ID})
    sub(o, "Class", "Equipment")
    sub(o, "Item")
    texture(o, ENV8[0], env8.add(picture(art.KEY8, art.PORTAL_PALETTE, 8)))
    sub(o, "SlotType", 10)
    sub(o, "Description", "A key woven from the eleven lands of Realm 2: opens a portal to a realm "
                          "made afresh each time, with an area for every realm event and Oryx waiting "
                          "for the last of them to fall.")
    sub(o, "Sound", "use_key")
    sub(o, "Consumable")
    sub(o, "Activate", "CreatePortal", id=PORTAL_ID)
    sub(o, "BagType", 4)
    sub(o, "Soulbound")
    objects.append(o)

    for path in OUT_XML["grounds"]:
        os.makedirs(os.path.dirname(path), exist_ok=True)
    write_xml(OUT_XML["grounds"], "GroundTypes", grounds, "Realm 2's grounds: generated by tools/build_realm2.py, don't edit")
    write_xml(OUT_XML["objects"], "Objects", objects, "Realm 2's scenery, walls, monsters, portal and key: generated by tools/build_realm2.py, don't edit")

    out = {}
    for sheet, (_, fname) in ((env8, ENV8), (env16, ENV16), (env32, ENV32), (chars8, CHARS8), (chars16, CHARS16), (chars32, CHARS32), (floors128, FLOORS), (models128, MODELS)):
        out[fname] = sheet.save(os.path.join(IMAGES, fname))
    types.save()
    maps = setpieces.build(ROOT)
    print("Realm 2: %d grounds, %d objects (%d monsters), %d set pieces" % (len(grounds), len(objects), len(MOBS), len(maps)))
    if preview:
        save_preview(out, preview)


def retexture_tower(frames, corpse):
    """The Pentaract Tower's texture and animation, and its corpse's texture, in the realm's
    Encounters XML (server and client), pointed at these cells of the 16x16 sheet. The frames play as
    the old tower's did: dim, lit, dim, a blaze, the veins, lit, the veins, a blaze."""
    dim, lit, blaze, veins = frames
    order = [(dim, 0.2), (lit, 0.4), (dim, 0.2), (blaze, 0.1), (veins, 0.2), (lit, 0.4), (veins, 0.2), (blaze, 0.1)]

    def tex(indent, index):
        pad = " " * indent
        return [pad + "<Texture>", pad + "   <File>%s</File>" % ENV16[0], pad + "   <Index>0x%02x</Index>" % index,
                pad + "</Texture>"]

    tower = tex(6, dim) + ['      <Animation prob="1.0" period="0.0">']
    for index, time in order:
        tower += ['         <Frame time="%s">' % time] + tex(12, index) + ["         </Frame>"]
    tower += ["      </Animation>"]
    for path in TOWER_XML:
        with open(path, encoding="iso-8859-1", newline="") as f:
            text = f.read()
        nl = "\r\n" if "\r\n" in text else "\n"
        for oid, lines in (("Pentaract Tower", tower), ("Pentaract Tower Corpse", tex(6, corpse))):
            m = re.search(r'(<Object type="[^"]+" id="%s">)(.*?)(\s*</Object>)' % re.escape(oid), text, re.S)
            if not m:
                raise SystemExit("%s: no %s" % (path, oid))
            body = re.sub(r'\s*<Animation\b.*?</Animation>', "", m.group(2), flags=re.S)
            t = re.search(r'\s*<Texture>.*?</Texture>', body, re.S)
            body = body[:t.start()] + nl + nl.join(lines) + body[t.end():]
            text = text[:m.start(2)] + body + text[m.end(2):]
        with open(path, "w", encoding="iso-8859-1", newline="") as f:
            f.write(text)


def point_at(paths, oid, index):
    """An object's animated picture in another XML (server's and client's), pointed at this cell of
    the 16x16 monsters' sheet."""
    for path in paths:
        with open(path, encoding="iso-8859-1", newline="") as f:
            text = f.read()
        text, n = re.subn(r'(<Object type="[^"]+" id="%s">(?:(?!</Object>).)*?<File>%s</File>\s*<Index>)[^<]*' % (
            re.escape(oid), CHARS16[0]), lambda m: m.group(1) + str(index), text, flags=re.S)
        if n != 1:
            raise SystemExit("%s: no %s drawn from %s" % (path, oid, CHARS16[0]))
        with open(path, "w", encoding="iso-8859-1", newline="") as f:
            f.write(text)


def write_xml(paths, root_tag, elements, comment):
    root = ET.Element(root_tag)
    for e in elements:
        root.append(e)
    ET.indent(root, "\t")
    text = "<!-- %s -->\n%s\n" % (comment, ET.tostring(root, encoding="unicode"))
    for p in paths:
        with open(p, "w", encoding="utf-8", newline="\r\n") as f:
            f.write(text)


def save_preview(sheets, path):
    """Every sheet stacked, six times bigger, on grey: to look the art over."""
    scale = 6
    imgs = [img.resize((img.width * scale, img.height * scale), Image.NEAREST) for img in sheets.values()]
    w = max(i.width for i in imgs)
    h = sum(i.height + 12 for i in imgs)
    out = Image.new("RGBA", (w, h), (90, 90, 96, 255))
    y = 0
    for img in imgs:
        out.alpha_composite(img, (0, y))
        y += img.height + 12
    out.save(path)


if __name__ == "__main__":
    args = sys.argv[1:]
    build(args[args.index("--preview") + 1] if "--preview" in args else None)
