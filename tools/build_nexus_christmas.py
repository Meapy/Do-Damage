"""Builds the Nexus islands at Christmas: the islands (tools/build_nexus_islands.py) snowed in, and
the art for it (nexus_garden.christmas).

    python tools/build_nexus_christmas.py [--preview <folder>] [--dry-run]

build_nexus_islands.py runs this too, so the Christmas copy follows every change to the islands.
Writes `Exalt/Nexus Islands Christmas.jm` and `Nexus Islands Christmas 1.jm` to `3.jm` (the
floors above it), which the world server plays instead of the islands while the "Christmas" map
event is on (World.LoadMapFromData, MapEvents: all December, UTC), and the art:
NexusChristmasGrounds.xml and NexusChristmasObjects.xml (server and client copies), the sheets
NexusChristmas8x8.png to NexusChristmas48x48.png and NexusChristmasModels128x128.png, and the
Great Christmas Tree's model (custom/objects/nexusChristmasGreatTree.obj), registered for the
Rust client by tools/gen_rs_manifest.py. Type codes are kept stable in tools/nexus_garden/christmas_types.json
(grounds from 0xD400, objects from 0xD500).

Everything the islands have stays where it is, the people, portals, shops and regions with it;
only what it looks like changes:
- the grass under snow (`SNOW`), the woods under deeper snow, the spawn's pond frozen over
  (`ICE`), and every other ground frosted: the same picture with snow in its joints and a dusting
  over it, its sides capped with snow (`christmas.frosted`, `snowcapped_face`);
- the cherries, weeping cherries and maples now firs in the snow, some of them hung with baubles
  and twinkling lights (`TREES`), the elder cherry the Great Christmas Tree (`GREAT_TREE`, a 3D
  model as the garden's buildings are, `GREAT_TREE_BLOCKS` round its trunk), the azaleas holly; the summer's flowers, petals, lilies and frogs gone, drifts of snow instead;
- snow settled on the rest of the garden's scenery (`snowy`: lanterns, pines, bamboo, boulders,
  benches, banners, the Arena's dummies and racks, the bar's stools and the telescope);
- the XP ducks in Santa hats and scarves, waddling on the frozen pond (`DUCK`);
- presents, snowmen, holly and candy canes about the islands (`scatter`), candy canes along the
  paths, and two grand lit firs either side of the spawn's south path (`GRAND_FIRS`).
The Rust client draws a winter night over it (MapInfo's background `SKY_WINTER` while the
Christmas map plays, NexusWorld) and lets snow fall on the islands (snow.rs).
"""
import copy
import json
import os
import random
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import jm_maps as cm  # noqa: E402
import build_nexus as bn  # noqa: E402
import build_nexus_garden as garden  # noqa: E402
import build_nexus_islands as bi  # noqa: E402
from nexus_garden import christmas as X  # noqa: E402
from nexus_garden import grounds as garden_grounds  # noqa: E402
from nexus_garden import islands as island_art  # noqa: E402
from nexus_garden import models as model_art  # noqa: E402
from nexus_garden import scenery3d  # noqa: E402

ROOT = cm.ROOT
EVENT = "Christmas"
ART_XML = {
    "grounds": [os.path.join(garden.XML_DIR, "NexusChristmasGrounds.xml"), os.path.join(garden.CLIENT, "xmls", "NexusChristmasGrounds.xml")],
    "objects": [os.path.join(garden.XML_DIR, "NexusChristmasObjects.xml"), os.path.join(garden.CLIENT, "xmls", "NexusChristmasObjects.xml")],
}
ART_TYPES = os.path.join(ROOT, "tools", "nexus_garden", "christmas_types.json")
SHEETS = {size: ("nexusChristmas%dx%d" % (size, size), "NexusChristmas%dx%d.png" % (size, size)) for size in (8, 16, 32, 48)}
MODEL_SHEET = ("nexusChristmasModels128x128", "NexusChristmasModels128x128.png")

# --- what becomes what -----------------------------------------------------------------------------

SNOW, DEEP_SNOW, ICE = "NX Snow", "NX Deep Snow", "NX Ice"
# grounds that turn into others; every other ground of the islands is frosted ("NX <its name>")
GROUNDS = {
    bi.MEADOW: SNOW, bi.GRASS: SNOW, bi.MOSS: DEEP_SNOW, bi.PETALS: DEEP_SNOW,
    bi.POND: ICE, bi.SHALLOWS: ICE,
}
# how thickly each frosted ground is dusted (`christmas.frosted`), 0.1 if not here
FROST = {"NG Raked Gravel": 0.35, "NG Petal Gravel": 0.45, "NG Shore Sand": 0.3, "NG Packed Earth": 0.3,
         "NG Dojo Sand": 0.2, "NG Tatami": 0.04, "NI Tower Wall": 0.05, "NI Tower Base": 0.05}
# tags a frosted ground loses: no blossom falls in winter (snow falls everywhere, snow.rs)
DROP_TAGS = {"Petals"}

FIR, LIT_FIR, LIT_FIR_2 = "NX Fir", "NX Lit Fir", "NX Lit Fir B"
YOUNG_FIR, GRAND_FIR, GREAT_TREE = "NX Young Fir", "NX Grand Fir", "NX Great Christmas Tree"
# the models: name -> (builder, its model file, shadow)
MODELS = {GREAT_TREE: (X.great_tree_model, "nexusChristmasGreatTree.obj", 0.16)}
# the squares round the Great Christmas Tree's trunk nobody walks into (its lowest boughs reach
# 4.8 tiles): within this many of it
GREAT_TREE_BLOCKS = 3.4
PRESENT, PRESENTS, SNOWMAN, CANDY_CANE, HOLLY, DRIFT = (
    "NX Present", "NX Present Pile", "NX Snowman", "NX Candy Cane", "NX Holly", "NX Snow Drift")
# the XP ducks at Christmas (NexusGuide puts them on the frozen pond while this map plays): the
# garden's duck (`NG XP Duck`) in a Santa hat and scarf, with its numbers
DUCK = "NX XP Duck"
# objects that turn into others: a list to pick from, None for nothing
TREES = {
    bi.SAKURA: [FIR, FIR, LIT_FIR, LIT_FIR_2],
    bi.WEEPING: [FIR, LIT_FIR, LIT_FIR_2],
    bi.MAPLE: [FIR, FIR, LIT_FIR],
    bi.YOUNG: [YOUNG_FIR],
    bn.GREAT: [GRAND_FIR],
    "NG Elder Sakura": [GREAT_TREE],
    bi.AZALEA: [HOLLY],
}
GONE = {"NG Lily Pad": None, "NG Lotus": None, "NI Frog": None, "NG Koi": None,
        "NG Pink Flowers": (DRIFT, 0.35), "NG Blue Flowers": (DRIFT, 0.35), "NG Fallen Petals": (DRIFT, 0.5),
        "NG Grass Tuft": ("NX Snowy Grass Tuft", 0.3)}
# scenery that stays, with snow settled on it (`christmas.snowcap`): "NX Snowy <its name>"
SNOWY = ["NG Black Pine", "NG Bamboo", "NG Boulder", "NG Bench", "NG Stone Lantern", "NG Paper Lantern",
         "NG Paper Lantern L", "NG Wayside Shrine", "NG Weapon Rack", "NG Straw Dummy", "NG Taiko", "NG Anvil",
         "NG Nobori Red", "NG Nobori Indigo", "NG Samurai Statue", "NG Grass Tuft", "NI Bar Stool", "NI Telescope"]
# what's scattered on the open snow: (object, chance a square), and along the paths
SCATTER = [(PRESENT, 0.012), (PRESENTS, 0.004), (SNOWMAN, 0.005), (HOLLY, 0.006), (DRIFT, 0.03)]
PATH_CANES = 0.07
# the grand lit firs either side of the spawn's south path (the floor's squares; the nearest open
# square to each with room round it)
GRAND_FIRS = [(104, 100), (120, 100)]


def snowy_name(name):
    return "NX Snowy " + name[3:]


def frosted_name(name):
    return GROUNDS.get(name) or "NX " + name[3:]


# --- the art ------------------------------------------------------------------------------------

class Types(garden.Types):
    def __init__(self):
        self.data = json.load(open(ART_TYPES)) if os.path.exists(ART_TYPES) else {"grounds": {}, "objects": {}}

    def get(self, kind, name):
        table = self.data[kind]
        if name not in table:
            lo, hi = (0xD400, 0xD500) if kind == "grounds" else (0xD500, 0xD600)
            used = set(int(v, 16) for v in table.values())
            table[name] = "0x%04X" % next(t for t in range(lo, hi) if t not in used)
        return table[name]

    def save(self):
        with open(ART_TYPES, "w", newline="\n") as f:
            json.dump(self.data, f, indent=1, sort_keys=True)
            f.write("\n")


def source_grounds():
    """name -> (painter, variants, tags, colour, face, face variants) of every ground the islands
    can use: the garden's and the islands' own."""
    out = {}
    for name, (painter, variants, extra, colour) in garden_grounds.GROUNDS.items():
        out[name] = (painter, variants, extra, colour, None, 2)
    for name, entry in island_art.grounds().items():
        painter, variants, tags, colour, face = entry[:5]
        out[name] = (painter, variants, tags, colour, face, entry[5] if len(entry) > 5 else 2)
    return out


def source_sheets():
    """A sheet's name in the XML -> (its picture, its cell size), for the garden's and islands'."""
    out = {}
    for size, (sheet, fname) in list(garden.SHEETS.items()) + [(8, bi.SHEET8), (16, bi.SHEET16)]:
        if isinstance(fname, tuple):
            sheet, fname = fname
        path = os.path.join(garden.IMAGES, fname)
        if os.path.exists(path):
            out[sheet] = (Image.open(path).convert("RGBA"), size)
    return out


def source_objects():
    out = {}
    for f in ("NexusGardenObjects.xml", "NexusIslandsObjects.xml"):
        for o in ET.parse(os.path.join(garden.XML_DIR, f)).getroot().iter("Object"):
            out[o.get("id")] = o
    return out


def colour_mix(hexs, f):
    c = int(hexs, 16)
    rgb = X.mix(((c >> 16) & 255, (c >> 8) & 255, c & 255), X.SNOW[5], f)
    return "0x%02X%02X%02X" % rgb


def build_art(used_grounds):
    sub, texture = garden.sub, garden.texture
    types = Types()
    sheets = {size: garden.Sheet(size) for size in SHEETS}
    ground_xml, object_xml = [], []

    def ground(name, painter, variants, tags, colour, face=None, face_variants=2):
        g = ET.Element("Ground", {"type": types.get("grounds", name), "id": name})
        rt = sub(g, "RandomTexture")
        for i in range(variants):
            texture(rt, SHEETS[8][0], sheets[8].add(painter(i * 7 + 3)))
        if face:
            f = sub(g, "Face")
            rt = sub(f, "RandomTexture")
            for i in range(face_variants):
                texture(rt, SHEETS[8][0], sheets[8].add(face(i * 5 + 1)))
        for tag, val in tags.items():
            if isinstance(val, tuple):
                sub(g, tag, val[0], **val[1])
            else:
                sub(g, tag, val)
        sub(g, "Color", colour)
        ground_xml.append(g)

    ground(SNOW, X.snow(0.015), 4, {"BlendPriority": "6"}, "0xE6EEFA")
    ground(DEEP_SNOW, X.snow(deep=True), 4, {"BlendPriority": "8"}, "0xC4D0EA")
    ground(ICE, X.ice, 4, {"BlendPriority": "3"}, "0xA8D4EE")
    src = source_grounds()
    for name in sorted(used_grounds):
        if name in GROUNDS:
            continue
        painter, variants, tags, colour, face, face_variants = src[name]
        tags = {k: v for k, v in tags.items() if k not in DROP_TAGS}
        if name == bi.RIM:
            # an island's edge: snow to its lip, its side capped with snow over the soil and rock
            ground(frosted_name(name), X.snow(0.03), variants, tags, "0xDCE6F6", X.snowcapped_face(face), face_variants)
            continue
        ground(frosted_name(name), X.frosted(painter, FROST.get(name, 0.1)), variants, tags, colour_mix(colour, 0.4),
               X.snowcapped_face(face) if face else None, face_variants)

    def scenery(name, size, imgs, shown, block=True, flat=False, anim=None, shadow=None, plain=False):
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "DisplayId", shown)
        sub(o, "Class", "GameObject")
        file = SHEETS[size][0]
        cells = [sheets[size].add(i) for i in imgs]
        if anim:
            texture(o, file, cells[0])
            a = sub(o, "Animation", prob="1.0")
            for c, t in zip(cells, anim):
                texture(sub(a, "Frame", time=str(t)), file, c)
        elif len(cells) == 1:
            texture(o, file, cells[0])
        else:
            rt = sub(o, "RandomTexture")
            for c in cells:
                texture(rt, file, c)
        sub(o, "Size", 100)
        if flat:
            sub(o, "DrawOnGround")
        if flat or plain:
            sub(o, "NoMiniMap")
            sub(o, "ShadowSize", 0)
        elif shadow is not None:
            sub(o, "ShadowSize", shadow)
        sub(o, "Static")
        if block:
            sub(o, "OccupySquare")
            sub(o, "EnemyOccupySquare")
        object_xml.append(o)

    scenery(FIR, 32, [X.fir(32, k) for k in (11, 12, 13)], "Fir", shadow=130)
    scenery(LIT_FIR, 32, [X.fir(32, 21, deco=1, frame=f) for f in range(3)], "Christmas Fir", anim=(0.45,) * 3, shadow=130)
    scenery(LIT_FIR_2, 32, [X.fir(32, 22, deco=2, frame=f) for f in range(3)], "Christmas Fir", anim=(0.6,) * 3, shadow=130)
    scenery(YOUNG_FIR, 16, [X.fir(16, k) for k in (1, 2, 3)], "Young Fir")
    scenery(GRAND_FIR, 48, [X.fir(48, 31, deco=2, frame=f) for f in range(3)], "Christmas Tree", anim=(0.5,) * 3, shadow=180)
    scenery(PRESENT, 16, [X.present(c, k) for k, c in enumerate(
        [(X.RED, X.GOLD), (X.GREEN, X.RED), (X.BLUE, X.SILVER), (X.PURPLE, X.GOLD), (X.GOLD, X.RED), (X.SILVER, X.BLUE)])],
        "Present", shadow=60)
    scenery(PRESENTS, 16, [X.present_pile(1)], "Presents", shadow=80)
    scenery(SNOWMAN, 16, [X.snowman(k) for k in (1, 2)], "Snowman", shadow=70)
    scenery(CANDY_CANE, 16, [X.candy_cane(1)], "Candy Cane", shadow=30)
    scenery(HOLLY, 16, [X.holly(k) for k in (1, 2, 3)], "Holly")
    scenery(DRIFT, 8, [X.snow_drift(k) for k in (1, 2, 3)], "Snow", block=False, plain=True)

    # the XP duck: the garden's (its numbers, sounds and animation), its pictures the Christmas one's
    o = copy.deepcopy(source_objects()[garden.DUCK])
    o.set("id", DUCK)
    o.set("type", types.get("objects", DUCK))
    cells = [sheets[8].add(X.xp_duck(f)) for f in range(3)]
    for tex, cell in zip(o.iter("Texture"), cells[:1] + cells + cells[:1]):
        tex.find("File").text = SHEETS[8][0]
        tex.find("Index").text = "0x%02x" % cell
    object_xml.append(o)

    # the garden's scenery with snow on it: the same object, its pictures snowcapped
    pictures = source_sheets()
    objects = source_objects()
    for name in SNOWY:
        o = copy.deepcopy(objects[name])
        o.set("id", snowy_name(name))
        o.set("type", types.get("objects", snowy_name(name)))
        for tex in list(o.iter("Texture")):
            sheet, index = tex.find("File").text, int(tex.find("Index").text, 16)
            img, size = pictures[sheet]
            cols = img.width // size
            cell = img.crop(((index % cols) * size, (index // cols) * size, (index % cols + 1) * size, (index // cols + 1) * size))
            tex.find("File").text = SHEETS[size][0]
            tex.find("Index").text = "0x%02x" % sheets[size].add(X.snowcap(cell, index + 3))
        object_xml.append(o)

    # the 3D models, as the garden's buildings
    models = garden.Sheet(128, 8)
    for name, (builder, file, shadow) in MODELS.items():
        mesh, img = builder()
        cell = models.add(img)
        with open(os.path.join(garden.MODELS_DIR, file), "w", newline="\n") as f:
            f.write(mesh.obj(name).replace("build_nexus_garden.py", "build_nexus_christmas.py"))
        o = ET.Element("Object", {"type": types.get("objects", name), "id": name})
        sub(o, "DisplayId", "The Great Christmas Tree")
        sub(o, "Class", "GameObject")
        sub(o, "Model", name)
        texture(o, MODEL_SHEET[0], cell)
        sub(o, "Static")
        sub(o, "ShadowSize", 0)
        sub(o, "ModelContrast", 0.45)
        sub(o, "ModelShadow", shadow)
        sub(o, "OccupySquare")
        sub(o, "EnemyOccupySquare")
        object_xml.append(o)
    scenery3d.dress(object_xml, scenery3d.christmas(), models, MODEL_SHEET[0], garden.MODELS_DIR, "build_nexus_christmas.py")
    models.save(os.path.join(garden.IMAGES, MODEL_SHEET[1]))

    garden.write_xml(ART_XML["grounds"], "GroundTypes", ground_xml,
                     "The Nexus islands at Christmas: grounds generated by tools/build_nexus_christmas.py, don't edit")
    garden.write_xml(ART_XML["objects"], "Objects", object_xml,
                     "The Nexus islands at Christmas: scenery generated by tools/build_nexus_christmas.py, don't edit")
    for size, (_, fname) in SHEETS.items():
        sheets[size].save(os.path.join(garden.IMAGES, fname))
    types.save()
    print("Nexus Christmas art: %d grounds, %d objects" % (len(ground_xml), len(object_xml)))


# --- the map ------------------------------------------------------------------------------------

def nearest_free(g, at, margin):
    x0, y0 = at
    for r in range(0, 8):
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                if max(abs(dx), abs(dy)) == r and g.free(x0 + dx, y0 + dy, margin, bi.GREEN):
                    return x0 + dx, y0 + dy
    return None


def decorate(levels, seed=1225):
    """The islands' floors snowed in: their objects swapped, festive things scattered, then their
    grounds swapped."""
    rng = random.Random(seed)
    out = []
    for n, src in enumerate(levels):
        g = bi.Level(n)
        g.t = [[dict(t) for t in row] for row in src.t]
        g.kept, g.models = set(src.kept), list(src.models)
        g.name = "%s %s" % (bi.MAP_NAME, EVENT) + (" %d" % n if n else "")
        for row in g.t:
            for t in row:
                obj = t["obj"]
                if obj in TREES:
                    t["obj"] = rng.choice(TREES[obj])
                    if t["obj"] in MODELS:
                        g.models.append((t["obj"], 0, 0))
                elif obj in GONE:
                    turn = GONE[obj]
                    t["obj"] = turn[0] if turn and rng.random() < turn[1] else None
                    if t["obj"] is None:
                        t["name"] = None
                elif obj in SNOWY:
                    t["obj"] = snowy_name(obj)
        for y in range(g.h):
            for x in range(g.w):
                if g[x, y]["obj"] == GREAT_TREE:
                    g.models = [mo for mo in g.models if mo[0] != GREAT_TREE] + [(GREAT_TREE, x, y)]
                    r = int(GREAT_TREE_BLOCKS)
                    for dy in range(-r, r + 1):
                        for dx in range(-r, r + 1):
                            if (dx or dy) and dx * dx + dy * dy <= GREAT_TREE_BLOCKS ** 2 and g.empty(x + dx, y + dy):
                                g.put(x + dx, y + dy, obj=bi.BLOCKER)
        if n == bi.SPAWN[0]:
            for at in GRAND_FIRS:
                spot = nearest_free(g, at, 1)
                if spot:
                    g.put(*spot, obj=GRAND_FIR)
        for y in range(g.h):
            for x in range(g.w):
                if not g.free(x, y, 1, bi.GREEN):
                    continue
                by_path = any(g.ok(x + dx, y + dy) and g[x + dx, y + dy]["ground"] in (bi.PATH, bi.COBBLE, bi.MOSSY)
                              for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)))
                r = rng.random()
                if by_path:
                    if r < PATH_CANES:
                        g.put(x, y, obj=CANDY_CANE)
                    continue
                for obj, chance in SCATTER:
                    if r < chance:
                        g.put(x, y, obj=obj)
                        break
                    r -= chance
        for row in g.t:
            for t in row:
                if t["ground"]:
                    t["ground"] = frosted_name(t["ground"])
        out.append(g)
    return out


def main(levels=None):
    folder = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    dry = "--dry-run" in sys.argv
    if levels is None:
        for name, model in island_art.MODELS.items():
            model_art.MODELS.setdefault(name, model)
        model_art.MODELS.setdefault("NI Smithy", model_art.MODELS["NG Smithy"])
        levels = bi.build()
        bi.check(levels)
    used = {t["ground"] for g in levels for row in g.t for t in row if t["ground"]}
    if not dry:
        build_art(used)
    snowed = decorate(levels)
    for g in snowed:
        counts = cm.check(g)
        print(f"{g.name}: " + ", ".join(f"{k} {v}" for k, v in sorted(counts.items())))
        if not dry:
            cm.save(g, os.path.join(cm.WORLDS, g.name + ".jm"))
    if folder:
        for name, (builder, _, _) in MODELS.items():
            model_art.MODELS.setdefault(name, (builder, (5, 5), True, 0.3))
        saved = bi.MAP_NAME
        bi.MAP_NAME = "%s %s" % (bi.MAP_NAME, EVENT)
        try:
            bi.preview(snowed, folder)
        finally:
            bi.MAP_NAME = saved


if __name__ == "__main__":
    main()
