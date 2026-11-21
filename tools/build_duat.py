"""Builds the Duat, the Black Between: Part II: Kheperu, the Many-Formed (the Mysterious One of
Part I) in his own universe, a web of floating platforms at three heights in the starry dark.

    python tools/build_duat.py [--preview <folder>]

The plan is in ..Context-Txts/21112026/ (the artifact "The Black Between II"). The map, on three
floors FLOOR tiles apart (`<Levels height="3"/>` in Dungeons.xml, as the Nexus islands):

- his dais in the middle, the top floor (2): where players arrive (the Spawn region at its
  centre), where he shows his force and fights his trials;
- four trial platforms a floor down (1), north, east, south and west, each tucked partly under
  the dais's rim (it hangs over them, as the Nexus's floors hang over each other) and reached by a
  stair down from the dais: where he sends players for each survival;
- five keepers' platforms round the outside, at floors 0 and 2, each joined by stone bridges on
  arches to the trial platforms beside it (the web): the Broken Wall (north, the Warden of the
  Seal, in Oryx's Elysium marble), the Hall of Weighing (north-east, the Weigher of Stars), the
  Nebula Shoals (south-east, Apepheth), the Orrery (south-west, the Hour Keeper) and the Forge of
  Stars (north-west, the Starwright).

Between the platforms there is no ground at all: the client draws the Duat's sky there
(`<Background>11</Background>`, voidsky.rs SKY_DUAT) and hangs rock under every platform
(islands.rs DUAT, with the `Duat Underside` grounds). Bridges climb and dip between floors half a
tile a square (`<Lift>`, `<Slope/>`) on stone arches (`<Piers>stone</Piers>`), walled
(`<Parapet/>`); platforms are railed at their rims (`<Rail>`).

Outputs (generated, don't edit):
- the floors, source/Shared/resources/worlds/Dungeons/The Duat/The Duat.jm (floor 0), The Duat 1.jm
  and The Duat 2.jm;
- DuatGrounds.xml and DuatObjects.xml, in source/Shared/resources/xml/custom and the client's
  custom/xmls;
- the sheets Duat8x8.png, Duat32x32.png, DuatChars8x8.png and DuatChars32x32.png in the client's
  custom/images (registered for the Rust client by tools/gen_rs_manifest.py).
The art is drawn by tools/duat/art.py. Type codes are kept stable in tools/duat/types.json.
Needs Pillow.
"""
import json
import math
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from duat import art  # noqa: E402
from build_black_between import Grid, Chars, sub, texture, foe, write_xml  # noqa: E402
import build_black_between as bbb  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
XML_DIR = os.path.join(ROOT, "source", "Shared", "resources", "xml")
CLIENT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(CLIENT, "custom", "images")
MAP_DIR = os.path.join(ROOT, "source", "Shared", "resources", "worlds", "Dungeons", "The Duat")
MAP_NAME = "The Duat"
OUT_XML = {
    "grounds": [os.path.join(XML_DIR, "custom", "DuatGrounds.xml"),
                os.path.join(CLIENT, "custom", "xmls", "DuatGrounds.xml")],
    "objects": [os.path.join(XML_DIR, "custom", "DuatObjects.xml"),
                os.path.join(CLIENT, "custom", "xmls", "DuatObjects.xml")],
}
TYPES = os.path.join(ROOT, "tools", "duat", "types.json")
GROUND_TYPES = (0x8E00, 0x8E40)
OBJECT_TYPES = (0x8E40, 0x9000)
SHEET8 = ("duat8x8", "Duat8x8.png")
SHEET32 = ("duat32x32", "Duat32x32.png")
CHARS8 = ("duatChars8x8", "DuatChars8x8.png")
CHARS32 = ("duatChars32x32", "DuatChars32x32.png")

FLOOR = 3           # tiles between floors (Dungeons.xml <Levels height="3"/>)
LEVELS = 3
RISE = 0.5          # a bridge or stair climbs this much a square (never more than half a tile)


class Types:
    """Type codes kept stable between runs."""

    def __init__(self):
        self.types = json.load(open(TYPES)) if os.path.exists(TYPES) else {}

    def get(self, key, span):
        if key not in self.types:
            used = {int(v, 16) for v in self.types.values()}
            self.types[key] = "0x%04X" % next(t for t in range(*span) if t not in used)
        return self.types[key]

    def save(self):
        with open(TYPES, "w", newline="\n") as f:
            json.dump(self.types, f, indent=1, sort_keys=True)
            f.write("\n")


# ------------------------------------------------------------------------------------------------
# grounds: name -> (minimap colour, tags, has a face where its edge drops)

SILVER_RAIL = "0x8C98AE"
PLATFORM = {"BlendPriority": "10"}
RIM = {"BlendPriority": "12", "Rail": SILVER_RAIL}
# a bridge's deck: slopes from square to square, stays solid, on stone arches, walled
BRIDGE = {"BlendPriority": "14", "StaySolid": None, "Piers": "stone", "Slope": None, "Parapet": None,
          "RailHeight": "0.6", "Rail": SILVER_RAIL}

GROUNDS = {
    "Duat Starstone": ("0x16262F", PLATFORM, True),
    "Duat Dais": ("0x3A4658", PLATFORM, True),
    "Duat Rim": ("0x6C788E", RIM, True),
    "Duat Bridge": ("0x4A5466", BRIDGE, True),
    "Duat Marble": ("0xD6D6E0", PLATFORM, True),
    "Duat Ember Ash": ("0x1E1E18", PLATFORM, True),
    "Duat Nebula Stone": ("0x12343E", PLATFORM, True),
    "Duat Orrery Brass": ("0x6A5020", PLATFORM, True),
    "Duat Weighing Floor": ("0x5A6476", PLATFORM, True),
    # the ending: where everything was, one flat black floor (not on the map yet)
    "Duat Black Floor": ("0x050507", {"BlendPriority": "1", "NoUnderside": None}, False),
}
# the stairs and the bridges' ramps: half a tile a square (`Duat Ramp k` lifts k * RISE)
RAMPS = int(FLOOR / RISE) - 1
# never on the map: the rock the client hangs under the platforms, and its band under the floor
UNDERSIDE = {"Duat Underside Rock": "0x16262E", "Duat Underside Rim": "0x7C889E"}


def grounds(types, sheet):
    out = []

    def ground(name, colour, tags, tiles, face):
        e = ET.Element("Ground", {"type": types.get(name, GROUND_TYPES), "id": name})
        rt = sub(e, "RandomTexture")
        for img in tiles:
            texture(rt, SHEET8[0], sheet.add(img))
        if face:
            f = sub(e, "Face")
            frt = sub(f, "RandomTexture")
            for s in (1, 6):
                texture(frt, SHEET8[0], sheet.add(art.rim_face(s)))
        for k, v in tags.items():
            sub(e, k, v)
        sub(e, "Color", colour)
        out.append(e)

    for name, (colour, tags, face) in GROUNDS.items():
        ground(name, colour, tags, art.floor_tiles(name), face)
    for k in range(1, RAMPS + 1):
        ground("Duat Ramp %d" % k, "0x4A5466", dict(BRIDGE, Lift=str(k * RISE)), art.floor_tiles("Duat Bridge"), True)
    for name, colour in UNDERSIDE.items():
        ground(name, colour, {"NoWalk": None}, [art.underside(name, s) for s in (0, 3, 7)], False)
    return out


# ------------------------------------------------------------------------------------------------
# objects

DJET, NEHEH = "Djet Shard", "Neheh Flame"


def objects(types, s8, s32, c8, c32):
    out = []
    for name, img in ((DJET, art.djet_shard()), (NEHEH, art.neheh_flame()), ("Twinflame Orb", art.kheperu_spiral())):
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Projectile")
        texture(e, SHEET8[0], s8.add(img))
        out.append(e)

    # Kheperu, the Many-Formed: his second form, and (alt textures) cracking and his last form
    e = ET.Element("Object", {"type": types.get("Kheperu, the Many-Formed", OBJECT_TYPES), "id": "Kheperu, the Many-Formed"})
    sub(e, "Class", "Character")
    sub(e, "Enemy")
    frames = [art.kheperu(f) for f in range(3)]
    texture(e, CHARS32[0], c32.add(frames, art.kheperu(1, cast=True)), "AnimatedTexture")
    for k, row in enumerate(([art.cracking(0), art.cracking(1)], [art.final_form(0), art.final_form(1)]), start=1):
        holder = sub(e, "AltTexture", id=k)
        texture(holder, CHARS32[0], c32.add(row, row[-1]), "AnimatedTexture")
    sub(e, "HitSound", "monster/mysterious_hit")
    sub(e, "DeathSound", "monster/mysterious_death")
    sub(e, "Size", 110)
    sub(e, "MaxHitPoints", 720000)
    sub(e, "Defense", 120)
    for flag in ("Quest", "God", "ShowName", "NoArticle", "StasisImmune", "StunImmune", "ParalyzeImmune",
                 "PetrifyImmune", "SlowedImmune", "DazedImmune"):
        sub(e, flag)
    sub(e, "Level", 20)
    e.append(foe(0, "Twinflame Orb", 190, 55, 3200, 110))
    e.append(foe(1, DJET, 210, 60, 3600, 110, effects=[("Slowed", 1.5)]))
    e.append(foe(2, NEHEH, 200, 70, 3000, 110, effects=[("Sick", 1.5)]))
    out.append(e)

    # the copies that walk out of him in the show of force: harmless, untouchable scenery
    for name, tint in (("Copy of the Many-Formed", (70, 200, 240)), ("Copy of the Many-Formed (Lime)", (150, 225, 50))):
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "DisplayId", "Copy of the Many-Formed")
        sub(e, "Class", "Character")
        frames = [art.copy_of(f, tint) for f in range(3)]
        texture(e, CHARS32[0], c32.add(frames, frames[1]), "AnimatedTexture")
        sub(e, "Size", 90)
        sub(e, "ShadowSize", 0)
        sub(e, "NoMiniMap")
        out.append(e)

    # the keepers drawn so far (placeholders until their fights: no shots yet)
    for name, fn, hp in (("The Warden of the Seal", art.warden, 140000), ("The Weigher of Stars", art.weigher, 140000)):
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Character")
        sub(e, "Enemy")
        frames = [fn(f) for f in range(4)]
        texture(e, CHARS32[0], c32.add(frames[:3], frames[3]), "AnimatedTexture")
        sub(e, "HitSound", "monster/ghost_god_hit")
        sub(e, "DeathSound", "monster/ghost_god_death")
        sub(e, "Size", 120)
        sub(e, "MaxHitPoints", hp)
        sub(e, "Defense", 80)
        for flag in ("Quest", "ShowName", "StasisImmune", "StunImmune", "ParalyzeImmune", "PetrifyImmune", "SlowedImmune", "DazedImmune"):
            sub(e, flag)
        sub(e, "Level", 20)
        out.append(e)

    # Ember of Neheh: a minion of the bridges
    e = ET.Element("Object", {"type": types.get("Ember of Neheh", OBJECT_TYPES), "id": "Ember of Neheh"})
    sub(e, "Class", "Character")
    sub(e, "Enemy")
    frames = [art.wisp(f) for f in range(3)]
    texture(e, CHARS8[0], c8.add(frames, frames[2]), "AnimatedTexture")
    sub(e, "HitSound", "monster/ghost_god_hit")
    sub(e, "DeathSound", "monster/ghost_god_death")
    sub(e, "Size", 110)
    sub(e, "MaxHitPoints", 9000)
    sub(e, "Defense", 40)
    e.append(foe(0, NEHEH, 160, 60, 2000))
    out.append(e)

    # Oryx's Wardblade, standing in a trial platform for the first survival: its charge as frames
    e = ET.Element("Object", {"type": types.get("Oryx's Wardblade", OBJECT_TYPES), "id": "Oryx's Wardblade"})
    sub(e, "Class", "GameObject")
    cells = [s32.add(art.wardblade(c)) for c in (0, 0.5, 1)]
    texture(e, SHEET32[0], cells[0])
    for k, c in enumerate(cells[1:], start=1):
        holder = sub(e, "AltTexture", id=k)
        texture(holder, SHEET32[0], c)
    sub(e, "Size", 120)
    sub(e, "ShadowSize", 40)
    sub(e, "Static")
    out.append(e)

    # the Rift to Part III, sealed: left where he leaves (Part III is coming soon)
    e = ET.Element("Object", {"type": types.get("Rift of the Duat: Part III", OBJECT_TYPES), "id": "Rift of the Duat: Part III"})
    sub(e, "Class", "Portal")
    sub(e, "LockedPortal")
    cells = [s32.add(art.rift3(f)) for f in range(4)]
    texture(e, SHEET32[0], cells[0])
    anim = sub(e, "Animation", prob="1.0")
    for c in cells + cells[2:0:-1]:
        texture(sub(anim, "Frame", time="0.18"), SHEET32[0], c)
    sub(e, "Size", 160)
    sub(e, "ShadowSize", 0)
    out.append(e)
    return out


# ------------------------------------------------------------------------------------------------
# the map

W, H = 120, 118
CX, CY = 60, 68                     # the dais's centre
HUB_R = 14.4                        # the dais: 29 squares across
TRIAL_R, TRIAL_D = 10.5, 22         # trial platforms: radius, how far their centres are from the dais's
KEEP_R = 10.2                       # the keepers' platforms
SPAWN_R = 2.6


class Level:
    def __init__(self, k):
        self.k = k
        self.ground = [[None] * W for _ in range(H)]
        self.obj = [[None] * W for _ in range(H)]
        self.region = [[None] * W for _ in range(H)]
        self.bridge = set()         # squares of bridge or stair


PLATFORMS = [
    # name, centre, radius, floor, ground
    ("Dais", (CX, CY), HUB_R, 2, "Duat Dais"),
    ("Trial North", (CX, CY - TRIAL_D), TRIAL_R, 1, "Duat Starstone"),
    ("Trial East", (CX + TRIAL_D, CY), TRIAL_R, 1, "Duat Starstone"),
    ("Trial South", (CX, CY + TRIAL_D), TRIAL_R, 1, "Duat Starstone"),
    ("Trial West", (CX - TRIAL_D, CY), TRIAL_R, 1, "Duat Starstone"),
    ("The Broken Wall", (CX, CY - 55), KEEP_R, 2, "Duat Marble"),
    ("The Hall of Weighing", (CX + 31, CY - 31), KEEP_R, 2, "Duat Weighing Floor"),
    ("The Nebula Shoals", (CX + 31, CY + 31), KEEP_R, 0, "Duat Nebula Stone"),
    ("The Orrery", (CX - 31, CY + 31), KEEP_R, 2, "Duat Orrery Brass"),
    ("The Forge of Stars", (CX - 31, CY - 31), KEEP_R, 0, "Duat Ember Ash"),
]
# bridges: (from platform, to platform, axis, the column or row they run along); each runs
# straight from the one's edge to the other's, climbing or dipping a floor in its middle
BRIDGES = [
    ("Trial North", "The Broken Wall", "y", CX),
    ("Trial North", "The Hall of Weighing", "x", CY - 30),
    ("Trial East", "The Hall of Weighing", "y", CX + 30),
    ("Trial East", "The Nebula Shoals", "y", CX + 30),
    ("Trial South", "The Nebula Shoals", "x", CY + 30),
    ("Trial South", "The Orrery", "x", CY + 30),
    ("Trial West", "The Orrery", "y", CX - 30),
    ("Trial West", "The Forge of Stars", "y", CX - 30),
    ("Trial North", "The Forge of Stars", "x", CY - 30),
]
BRIDGE_HALF = 1     # a bridge is 3 squares wide


def dist(x, y, c):
    return math.hypot(x + 0.5 - c[0], y + 0.5 - c[1])


def build_map():
    levels = [Level(k) for k in range(LEVELS)]
    plat = {}
    for name, c, r, k, g in PLATFORMS:
        plat[name] = (c, r, k)
        lv = levels[k]
        for y in range(H):
            for x in range(W):
                # a little raggedness to the outline, as the islands have
                wob = 0.35 * math.sin(x * 1.7 + y * 0.9) * math.cos(y * 1.3 - x * 0.4)
                if dist(x, y, c) <= r + wob:
                    lv.ground[y][x] = g

    # the stairs down from the dais to each trial platform: straight out along its axis, half a
    # tile a square, from the dais's edge to the platform's floor
    for name, (dx, dy) in (("Trial North", (0, -1)), ("Trial East", (1, 0)), ("Trial South", (0, 1)), ("Trial West", (-1, 0))):
        x, y = CX, CY
        while levels[2].ground[y][x]:
            x, y = x + dx, y + dy
        for step in range(RAMPS + 1):
            h = 2 * FLOOR - RISE * (step + 1)
            k = int(h // FLOOR)
            lift = round(h - k * FLOOR, 3)
            for s in range(-BRIDGE_HALF, BRIDGE_HALF + 1):
                sx, sy = (x + s, y) if dx == 0 else (x, y + s)
                g = "Duat Bridge" if lift == 0 else "Duat Ramp %d" % round(lift / RISE)
                levels[k].ground[sy][sx] = g
                levels[k].bridge.add((sx, sy))
            x, y = x + dx, y + dy

    # the bridges between trial platforms and keepers
    for a, b, axis, line in BRIDGES:
        (ca, ra, ka), (cb, rb, kb) = plat[a], plat[b]
        if axis == "x":
            span = sorted((ca[0], cb[0]))
            along = range(int(span[0]), int(span[1]) + 1)
            sq = lambda t, s: (t, line + s)
            pos = lambda t: (t, line)
        else:
            span = sorted((ca[1], cb[1]))
            along = range(int(span[0]), int(span[1]) + 1)
            sq = lambda t, s: (line + s, t)
            pos = lambda t: (line, t)
        # the squares between the two platforms' edges, from a's side to b's
        ts = [t for t in along if levels[ka].ground[pos(t)[1]][pos(t)[0]] is None and levels[kb].ground[pos(t)[1]][pos(t)[0]] is None]
        if (ca[0] if axis == "x" else ca[1]) > (cb[0] if axis == "x" else cb[1]):
            ts.reverse()
        assert len(ts) >= RAMPS + 2 * (ka != kb), (a, b, len(ts))
        n = len(ts)
        climb = (kb - ka) * FLOOR
        ramp_from = (n - (RAMPS + 1)) // 2 if ka != kb else n
        for i, t in enumerate(ts):
            if i < ramp_from:
                h = ka * FLOOR
            elif i <= ramp_from + RAMPS:
                h = ka * FLOOR + climb * (i - ramp_from + 1) / (RAMPS + 1)
            else:
                h = kb * FLOOR
            k = int(round(h, 3) // FLOOR)
            lift = round(h - k * FLOOR, 3)
            for s in range(-BRIDGE_HALF, BRIDGE_HALF + 1):
                x, y = sq(t, s)
                if levels[k].ground[y][x] is not None and (x, y) not in levels[k].bridge:
                    continue        # a platform's round edge, beside the bridge's middle
                levels[k].ground[y][x] = "Duat Bridge" if lift == 0 else "Duat Ramp %d" % round(lift / RISE)
                levels[k].bridge.add((x, y))

    # rims: a platform's edge squares, railed, except where a bridge or stair meets it
    near_bridge = set()
    for lv in levels:
        for (x, y) in lv.bridge:
            for ddx in (-1, 0, 1):
                for ddy in (-1, 0, 1):
                    near_bridge.add((x + ddx, y + ddy))
    for lv in levels:
        edge = []
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                g = lv.ground[y][x]
                if g is None or (x, y) in lv.bridge:
                    continue
                if any(lv.ground[y + b][x + a] is None for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))) and (x, y) not in near_bridge:
                    edge.append((x, y))
        for x, y in edge:
            lv.ground[y][x] = "Duat Rim"

    # where players arrive: the middle of the dais
    for y in range(H):
        for x in range(W):
            if dist(x, y, (CX + 0.5, CY + 0.5)) <= SPAWN_R:
                levels[2].region[y][x] = "Spawn"
    return levels


def save_level(lv):
    name = MAP_NAME + (" %d" % lv.k if lv.k else "")
    bbb.W, bbb.H = W, H
    m = bbb.Map()
    m.ground, m.obj, m.region = lv.ground, lv.obj, lv.region
    bbb.OUT_MAP = os.path.join(MAP_DIR, name + ".jm")
    bbb.save_map(m)
    return bbb.OUT_MAP


def preview(levels, out):
    """The floors from above at 4 pixels a square, the higher drawn over the lower and shifted up
    by their height, for checking by eye."""
    os.makedirs(out, exist_ok=True)
    s = 4
    img = Image.new("RGB", (W * s, H * s), (4, 8, 12))
    shade = {0: 0.55, 1: 0.78, 2: 1.0}
    for lv in levels:
        for y in range(H):
            for x in range(W):
                g = lv.ground[y][x]
                if g is None:
                    continue
                key = "Duat Bridge" if g.startswith("Duat Ramp") else g
                c = int(GROUNDS[key][0], 16)
                rgb = [int(((c >> sh) & 255) * shade[lv.k]) for sh in (16, 8, 0)]
                if lv.region[y][x]:
                    rgb = [200, 255, 120]
                oy = y * s - lv.k * FLOOR * s
                for yy in range(s):
                    for xx in range(s):
                        if 0 <= oy + yy < H * s:
                            img.putpixel((x * s + xx, oy + yy), tuple(rgb))
    img.save(os.path.join(out, "duat_map.png"))


def main():
    types = Types()
    s8, s32 = Grid(8, 16), Grid(32, 8)
    c8, c32 = Chars(8), Chars(32)
    levels = build_map()
    g = grounds(types, s8)
    o = objects(types, s8, s32, c8, c32)
    os.makedirs(IMAGES, exist_ok=True)
    s8.write(os.path.join(IMAGES, SHEET8[1]))
    s32.write(os.path.join(IMAGES, SHEET32[1]))
    c8.write(os.path.join(IMAGES, CHARS8[1]))
    c32.write(os.path.join(IMAGES, CHARS32[1]))
    write_xml(OUT_XML["grounds"], "GroundTypes", g,
              "Generated by tools/build_duat.py: the Duat's floors, stairs and bridges. Do not edit.")
    write_xml(OUT_XML["objects"], "Objects", o,
              "Generated by tools/build_duat.py: Kheperu, the Many-Formed, his copies, keepers, shots and "
              "the Rift to Part III. Do not edit.")
    os.makedirs(MAP_DIR, exist_ok=True)
    known = {e.get("id") for e in g + o} | {None}
    for lv in levels:
        used = {t for row in lv.ground for t in row} | {t for row in lv.obj for t in row if t}
        assert used <= known, used - known
        print("wrote", save_level(lv))
    types.save()
    print("%d grounds, %d objects" % (len(g), len(o)))
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        preview(levels, out)
        print("preview in", out)


if __name__ == "__main__":
    main()
