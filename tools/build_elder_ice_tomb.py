"""Builds the Elder Ice Tomb: the Ice Tomb's rooms, monsters and Court (tools/build_ice_tomb.py) again,
harder and in older, darker ice.

    python tools/build_elder_ice_tomb.py [--preview <folder>]

Everything is the regular tomb's own, drawn by the same code in the Elder tomb's colours
(tools/ice_tomb/elder.py: deeper ice, blackened steel, old gold, and a little more on the Court and
its keepers), so a change to the regular tomb's art, rooms or numbers comes through by running this
again after tools/build_ice_tomb.py. Each thing "X" has its "Elder X" here, with the Elder
dungeons' rules (tools/make_elder.py rebalance_elders): twice the health, 10 more defense, shots
30% harder, twice the experience. What's shared with the regular tomb: the floors that burn or warn
(so they read the same in both), the chasms' mist and the pets.

Both tombs' behaviours are one builder's (BehaviorDb.IceTomb.cs), so an id here must be "Elder " and
the regular one's.

Outputs (generated, don't edit): the map, source/Shared/resources/worlds/Doomed/Elder Ice Tomb.jm;
ElderIceTombGrounds.xml and ElderIceTombObjects.xml in source/Shared/resources/xml/custom and the
client's custom/xmls; the sheets ElderIceTomb8x8.png, 48x48, ElderIceTombShots32x32.png and
ElderIceTombChars48x48.png and 80x80, ElderIceTomb16x16.png (its floors and walls, tools/ice_tomb/elder_tiles.py)
and ElderIceTombRaised80x80.png (the Court raised) in the client's custom/images (registered for the Rust client by
tools/gen_rs_manifest.py). Type codes stay in tools/ice_tomb/elder_types.json. Needs Pillow.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ice_tomb import elder  # noqa: E402  (before anything draws)
import build_ice_tomb as tomb  # noqa: E402
from PIL import Image  # noqa: E402
from build_black_between import Grid, Chars, write_xml, texture  # noqa: E402
from ice_tomb import elder_tiles  # noqa: E402
import make_elder  # noqa: E402
import xml.etree.ElementTree as ET  # noqa: E402

ELDER = "Elder "
OUT_MAP = os.path.join(tomb.ROOT, "source", "Shared", "resources", "worlds", "Doomed", "Elder Ice Tomb.jm")
OUT_XML = {k: [os.path.join(tomb.XML_DIR, "custom", "ElderIceTomb%s.xml" % n),
               os.path.join(tomb.CLIENT, "custom", "xmls", "ElderIceTomb%s.xml" % n)]
           for k, n in (("grounds", "Grounds"), ("objects", "Objects"))}
TYPES = os.path.join(tomb.ROOT, "tools", "ice_tomb", "elder_types.json")
# the Court raised by a Necromantic Relic (their Empowered forms in Resurrection.xml, by
# tools/build_resurrection.py): rows 0 to 8, three looks each
RAISED = "ElderIceTombRaised80x80.png"
SHEET16 = ("elderIceTomb16x16", "ElderIceTomb16x16.png")
# what they fire then ("Raised <shot>", which tools/build_resurrection.py gives them), beside what the living do
RAISED_SHOTS = ("Rime Shard", "Tomb Snowflake", "Glacial Lance", "Frost Axe", "Aurora Ribbon", "Violet Ribbon", "Aurora Spark",
                "Hailstone", "Frost Fang", "Ice Boulder", "Frozen Soul", "Steel Shard")
# the soft light round a shot (the client's <Glow>), in its own colour: a faint one, as the other Elder dungeons'
GLOWS = {"Aurora Ribbon": "0x39FFB0", "Aurora Spark": "0x39FFB0", "Violet Ribbon": "0xAD71FF", "Wraith Wisp": "0xAD71FF",
         "Frozen Soul": "0x8C7CFF", "Steel Shard": "0x7C9CE0"}
GLOW, STRONG = "0x5CB6FF", .2
# what never stands quite still: it floats, beats its wings or sways (<Restless/>)
RESTLESS = ("Frost Wraith", "Aurora Wisp", "Icicle Gargoyle", "Rime Serpent", "Aurora Matron", "Rime Relic", "Aurora Relic", "Reaver Relic",
            "Ysolde, the Aurora Oracle", "Ysolde's Shade")
GROUND_TYPES = (0xCC00, 0xCC40)
OBJECT_TYPES = (0xCC40, 0xCE00)
SHEETS = {"iceTomb8x8": ("elderIceTomb8x8", "ElderIceTomb8x8.png"),
          "iceTombShots32x32": ("elderIceTombShots32x32", "ElderIceTombShots32x32.png"),
          "iceTomb48x48": ("elderIceTomb48x48", "ElderIceTomb48x48.png"),
          "iceTombChars48x48": ("elderIceTombChars48x48", "ElderIceTombChars48x48.png"),
          "iceTombChars80x80": ("elderIceTombChars80x80", "ElderIceTombChars80x80.png")}
# the tomb's own floors, darker here; the others (what burns, what warns, the floe) are the regular
# tomb's, so they read the same in both
GROUNDS = ("Ice Tomb Floor", "Ice Tomb Inlay", "Rime Runner", "Snowdrift", "Court Marble", "Court Rim",
           "Court Sigil", "Lake Ice", "Cracking Ice", "Frigid Water", "Ice Tomb Wall Floor", "Glacier Floor",
           "Tomb Mosaic", "Bone Floor", "Tomb Abyss", "Ice Bridge", "Ice Bridge Rim")
SHARED = ("Chasm Mist",)
# the floors the tomb's frost braziers light, as the braziers of the other Elder dungeons do
# (make_elder.place_braziers), but cold: "<floor> Lit 1" to 3, the last beside the brazier. How far
# each reaches, and how much brighter it is; none on the marble, pale already, nor on what the
# behaviours look for by name (the lake, the bridges, the abyss)
LIT = ("Ice Tomb Floor", "Ice Tomb Inlay", "Glacier Floor", "Tomb Mosaic", "Bone Floor", "Ice Tomb Wall Floor")
LIGHT = [(5.5, (1.14, 1.18, 1.22)), (4, (1.30, 1.40, 1.44)), (2.5, (1.48, 1.64, 1.66))]
LAMPS = ("Elder Frost Brazier",)
# what players read, where "Elder " and the regular name doesn't do
DISPLAY = {"Elder Court Gate": "The Elder Sealed Door"}


# the regular portal's and key's cells on the sheet they're on (d2LofiObj.png)
PORTAL, KEY = 0x09, 0x08


def old(cell):
    sheet = Image.open(os.path.join(tomb.CLIENT, "prod", "images", "d2LofiObj.png")).convert("RGBA")
    n = sheet.size[0] // 8
    img = sheet.crop((cell % n * 8, cell // n * 8, cell % n * 8 + 8, cell // n * 8 + 8))
    for y in range(8):
        for x in range(8):
            p = img.getpixel((x, y))
            if p[3]:
                img.putpixel((x, y), elder.body(p) + (p[3],))
    return img


def darker(colour):
    r, g, b = elder.tile((int(colour[2:4], 16), int(colour[4:6], 16), int(colour[6:8], 16)))
    return "0x%02X%02X%02X" % (r, g, b)


def elders(elements, types, span, keep):
    """The kept elements as their Elder forms: ids, shots, sheets and type codes."""
    out = []
    for e in elements:
        oid = e.get("id")
        if not keep(e):
            continue
        e.set("id", ELDER + oid)
        e.set("type", types.get(ELDER + oid, span))
        for f in e.iter("File"):
            if f.text in SHEETS:
                f.text = SHEETS[f.text][0]
        for p in e.iter("ObjectId"):
            p.text = ELDER + p.text
        d = e.find("DisplayId")
        if ELDER + oid in DISPLAY:
            d.text = DISPLAY[ELDER + oid]
        elif d is not None:
            d.text = ELDER + d.text
        out.append(e)
    return out


def glow(e, colour, strong=STRONG):
    tomb.sub(e, "Glow", colour, size="0.9", strength=str(strong))


def shot_looks(objects, shots32, types):
    """Every shot's glow, and the raised Court's shots."""
    out = []
    for e in objects:
        name = e.get("id")[len(ELDER):]
        if e.findtext("Class") != "Projectile":
            continue
        if name in RAISED_SHOTS:
            r = ET.fromstring(ET.tostring(e))
            r.set("id", "Raised " + name)
            r.set("type", types.get(r.get("id"), OBJECT_TYPES))
            cells = {}
            for t in r.iter("Index"):
                index = int(t.text, 0)
                if index not in cells:
                    cells[index] = shots32.add(elder.raised_shot(shots32.cells[index]))
                t.text = "0x%02x" % cells[index]
            glow(r, "0xAD71FF" if name == "Violet Ribbon" else "0x4CFFC4", .18)
            out.append(r)
        glow(e, GLOWS.get(name, GLOW))
    return out


def pictures(parent, cells, at=None):
    """A texture of `cells`, one of them for each place if there are more."""
    rt = parent
    if len(cells) > 1:
        rt = ET.Element("RandomTexture")
        parent.insert(at or 0, rt) if at is not None else parent.append(rt)
    for cell in cells:
        t = ET.Element("Texture")
        ET.SubElement(t, "File").text = SHEET16[0]
        ET.SubElement(t, "Index").text = "0x%02x" % cell
        rt.append(t) if rt is not parent or at is None else rt.insert(at, t)


def redraw(grounds, objects, s8, t16):
    """The tomb's floors and walls as elder_tiles.py draws them: a floor's picture cut into squares that follow
    one another on the sheet, and shown on the minimap in its own colour."""
    for e in grounds:
        name = e.get("id")[len(ELDER):]
        if name not in elder_tiles.FLOORS:
            continue
        p = elder_tiles.floor(name)
        h, w = p.shape[0] // 16, p.shape[1] // 16
        cells = [t16.add(Image.fromarray(p[y * 16:y * 16 + 16, x * 16:x * 16 + 16])) for y in range(h) for x in range(w)]
        e.remove(e.find("RandomTexture"))
        pictures(e, cells[:1], 0)
        e.insert(1, ET.Element("Mosaic", {"w": str(w), "h": str(h), "run": "true"}))
        for part in ("Edge", "Corner", "InnerCorner"):
            for t in e.findall(part + "/Texture"):
                t.find("Index").text = "0x%02x" % t16.add(elder_tiles.edge(s8.cells[int(t.findtext("Index"), 0)]))
                t.find("File").text = SHEET16[0]
        e.find("Color").text = "0x%02X%02X%02X" % tuple(int(round(v)) for v in p[..., :3].reshape(-1, 3).mean(0))
    looks = elder_tiles.walls()
    for e in objects:
        look = looks.get(e.get("id")[len(ELDER):])
        if look:
            sides, tops, base = look
            for tag in ("RandomTexture", "Texture"):
                if e.find(tag) is not None:
                    e.remove(e.find(tag))
            pictures(e, [t16.add(q) for q in sides], 1)
            for tag, looks_ in (("Top", tops), ("WallBase", [base])):
                part = e.find(tag)
                part[:] = []
                pictures(part, [t16.add(q) for q in looks_])


def lit_floors(grounds, types):
    """Each of the LIT floors under a lamp (`<Light>`), for each step of the light."""
    out = []
    for e in grounds:
        if e.get("id")[len(ELDER):] not in LIT:
            continue
        for n, (_, gain) in enumerate(LIGHT, 1):
            g = ET.fromstring(ET.tostring(e))
            g.set("id", "%s Lit %d" % (e.get("id"), n))
            g.set("type", types.get(g.get("id"), GROUND_TYPES))
            light_ = ET.Element("Light")
            light_.text = ",".join("%g" % k for k in gain)
            g.insert(2, light_)
            c = g.find("Color").text
            g.find("Color").text = "0x%02X%02X%02X" % tuple(min(255, int(int(c[i:i + 2], 16) * k)) for i, k in zip((2, 4, 6), gain))
            out.append(g)
    return out


def light(m):
    """The floor round every brazier lit, over floor and not through walls."""
    h, w = len(m.ground), len(m.ground[0])
    shut = lambda x, y: m.ground[y][x] is None or "Wall" in (m.obj[y][x] or "")
    lamps = [(x, y) for y in range(h) for x in range(w) if m.obj[y][x] in LAMPS]
    level = {}
    for bx, by in lamps:
        for y in range(max(0, by - 6), min(h, by + 7)):
            for x in range(max(0, bx - 6), min(w, bx + 7)):
                n = sum(math.hypot(x - bx, y - by) <= r for r, _ in LIGHT)
                far = max(abs(x - bx), abs(y - by))
                if n > level.get((x, y), 0) and not shut(x, y) and not any(
                        shut(round(bx + (x - bx) * k / far), round(by + (y - by) * k / far)) for k in range(1, far)):
                    level[(x, y)] = n
    for (x, y), n in level.items():
        if m.ground[y][x][len(ELDER):] in LIT:
            m.ground[y][x] += " Lit %d" % n
    return len(lamps)


def main():
    # the regular tomb's elements (their codes from its own file, which this never saves), in this one's colours
    regular_types = tomb.Types()
    s8, s16, shots32, s48, c48, c80 = Grid(8, 16), Grid(16, 8), Grid(32, 6), Grid(48, 8), Chars(48), Chars(80)
    # its portal and key, named by cell in CustomObjects.xml: first on their sheet, so they never move
    assert (s8.add(old(PORTAL)), s8.add(old(KEY))) == (0, 1)
    grounds = tomb.grounds(regular_types, s8)
    objects = tomb.objects(regular_types, s8, s16, shots32, s48, c48, c80)
    bases = {False: s8.add(tomb.art.wall_base(0)), True: s8.add(tomb.art.glacier_base(0))}
    for e, glacier in tomb.WALLS:
        base = ET.Element("WallBase")
        texture(base, "iceTomb8x8", bases[glacier])
        e.insert(list(e).index(e.find("WallHeight")) + 1, base)

    tomb.TYPES = TYPES
    types = tomb.Types()
    regular = {e.get("id"): ET.fromstring(ET.tostring(e)) for e in objects}
    pets = {n for name in tomb.PETS for n in regular if name in n}
    grounds = elders(grounds, types, GROUND_TYPES, lambda e: e.get("id") in GROUNDS)
    for e in grounds:
        e.find("Color").text = darker(e.find("Color").text)
        for tag in ("MinDamage", "MaxDamage"):
            if e.find(tag) is not None:
                e.find(tag).text = str(int(round(int(e.find(tag).text) * make_elder.ELDER_DAMAGE)))
    objects = elders(objects, types, OBJECT_TYPES, lambda e: e.get("id") not in SHARED and e.get("id") not in pets)
    make_elder.rebalance_elders({e.get("id"): e for e in objects}, regular)
    for e in objects:
        if e.get("id")[len(ELDER):] in RESTLESS:
            tomb.sub(e, "Restless")
    objects += shot_looks(objects, shots32, types)
    t16 = Grid(16, 32)
    redraw(grounds, objects, s8, t16)
    grounds += lit_floors(grounds, types)
    t16.write(os.path.join(tomb.IMAGES, SHEET16[1]))

    for grid, name in ((s8, "iceTomb8x8"), (shots32, "iceTombShots32x32"), (s48, "iceTomb48x48"),
                       (c48, "iceTombChars48x48"), (c80, "iceTombChars80x80")):
        grid.write(os.path.join(tomb.IMAGES, SHEETS[name][1]))
    risen = Chars(80)
    elder.raised(risen)
    risen.write(os.path.join(tomb.IMAGES, RAISED))
    note = "Generated by tools/build_elder_ice_tomb.py: the Elder Ice Tomb's %s. Do not edit."
    write_xml(OUT_XML["grounds"], "GroundTypes", grounds, note % "floors")
    write_xml(OUT_XML["objects"], "Objects", objects, note % "walls, monsters, keepers, seals, Frozen Court, scenery and shots")

    # the same rooms, laid in the Elder tomb's floors and filled with its dead
    m = tomb.build_map()
    ids = {e.get("id")[len(ELDER):] for e in grounds + objects if e.get("id").startswith(ELDER)}
    for rows in (m.ground, m.obj):
        for row in rows:
            row[:] = [ELDER + t if t in ids else t for t in row]
    left = {t for rows in (m.ground, m.obj) for row in rows for t in row if t and not t.startswith(ELDER)}
    assert left <= set(SHARED), left
    print("%d braziers lit" % light(m))
    tomb.OUT_MAP = OUT_MAP
    tomb.save_map(m)
    types.save()
    print("wrote %s, %d grounds, %d objects" % (OUT_MAP, len(grounds), len(objects)))
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        elder.preview(out, [os.path.join(tomb.IMAGES, f) for f in [f for _, f in SHEETS.values()] + [SHEET16[1], RAISED]])
        elder_tiles.preview(os.path.join(out, "floors.png"))


if __name__ == "__main__":
    main()
