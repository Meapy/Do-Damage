"""Builds the Duat, the Black Between: Part II: Kheperu, the Many-Formed (the Mysterious One of
Part I) in his own universe, a web of floating platforms at three heights in the starry dark.

    python tools/build_duat.py [--preview <folder>]

The plan is in ..Context-Txts/21112026/ (the artifact "The Black Between II"). The map, on three
floors FLOOR tiles apart (`<Levels height="3"/>` in Dungeons.xml, as the Nexus islands):

- his dais in the middle, the top floor (2): where he shows his force and is fought (his boss
  phases, one before each keeper);
- the Antechamber, a small platform on floor 0: where players arrive (the Spawn region) and
  watch the opening crawl, joined by a bridge up to the southern trial platform (the way in);
- four platforms a floor down (1), north, east, south and west, each tucked partly under the
  dais's rim (it hangs over them, as the Nexus's floors hang over each other) and reached by a
  stair down from the dais: the way on to the keepers' bridges;
- five keepers' platforms round the outside, at floors 0 and 2, each joined by stone bridges on
  arches to the trial platforms beside it (the web): the Broken Wall (north, the Warden of the
  Seal, in Oryx's Elysium marble), the Hall of Weighing (north-east, the Weigher of Stars), the
  Nebula Shoals (south-east, the Mirror of the Ka), the Orrery (south-west, the Hour Keeper) and
  the Forge of Stars (north-west, the Starwright). Each keeper is one of his trials, on its own
  platform (DuatKeepers.cs).

The map holds the whole web, but a run shows none of it at first but the Antechamber: the server
takes everything else away as the Duat opens and builds it as the run gets there (DuatMap.cs):
the way in ahead of whoever walks it, the dais once they're climbing to it, each keeper's way
and arena (with its trial's shape inlaid) when he calls it.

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
    # the Starwright's marks once held: forged into ash that burns (its trial, DuatKeepers.cs)
    "Duat Forged Ash": ("0x16323A", dict(PLATFORM, MinDamage="110", MaxDamage="140"), True),
    "Duat Nebula Stone": ("0x12343E", PLATFORM, True),
    "Duat Orrery Brass": ("0x6A5020", PLATFORM, True),
    "Duat Weighing Floor": ("0x5A6476", PLATFORM, True),
    # Kheperu's show of force: the dais's slabs turning through his dark tones while he multiplies
    # (DuatMap.Swirl); never on the map
    "Duat Shade Violet": ("0x1A1030", PLATFORM, True),
    "Duat Shade Teal": ("0x08262C", PLATFORM, True),
    "Duat Shade Moss": ("0x141E0A", PLATFORM, True),
    "Duat Shade Void": ("0x060609", PLATFORM, True),
    # each keeper's arena, laid as players come to it (DuatMap.Motif): its trial's shape inlaid
    "Duat Chain Inlay": ("0x2A2E38", PLATFORM, True),
    "Duat Scale Inlay": ("0xA07C2C", PLATFORM, True),
    "Duat Mirror Inlay": ("0xBCD2E2", PLATFORM, True),
    "Duat Hour Inlay": ("0xA07C2C", PLATFORM, True),
    "Duat Forge Seam": ("0x1F8AA0", PLATFORM, True),
    # a keeper's arena once its trial is over: grey passed, red failed (DuatMap.Settle)
    "Duat Spent Stone": ("0x4A4C52", PLATFORM, True),
    "Duat Spent Inlay": ("0x76787E", PLATFORM, True),
    "Duat Failed Stone": ("0x3A1014", PLATFORM, True),
    "Duat Failed Inlay": ("0x6A181C", PLATFORM, True),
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
    shots = [(DJET, art.djet_shard()), (NEHEH, art.neheh_flame()), ("Twinflame Orb", art.kheperu_spiral())]
    shots += [(k, art.shot(k)) for k in ("Wardlight", "Star Ember", "Hour Spark", "Unbound Flame")]
    shots += [("Gold Ray", art.ray(art.GOLD)), ("Turquoise Ray", art.ray(art.TURQ)), ("Mirror Shard", art.mirror_shard())]
    for name, img in shots:
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Projectile")
        texture(e, SHEET8[0], s8.add(img))
        out.append(e)

    def character(name, row, size, enemy=True, hp=None, defense=0, flags=(), shots=(), display=None, sound=None, alts=()):
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        if display:
            sub(e, "DisplayId", display)
        sub(e, "Class", "Character")
        if enemy:
            sub(e, "Enemy")
        texture(e, CHARS32[0] if row[0] == 32 else CHARS8[0], row[1], "AnimatedTexture")
        for k, alt in enumerate(alts, start=1):
            holder = sub(e, "AltTexture", id=k)
            texture(holder, CHARS32[0], alt, "AnimatedTexture")
        if enemy:
            sub(e, "HitSound", "monster/%s_hit" % (sound or "ghost_god"))
            sub(e, "DeathSound", "monster/%s_death" % (sound or "ghost_god"))
        sub(e, "Size", size)
        # helpers that aren't enemies still need health, or the server counts them dead at once
        sub(e, "MaxHitPoints", hp or 1000)
        sub(e, "Defense", defense)
        for flag in flags:
            sub(e, flag)
        for p in shots:
            e.append(p)
        out.append(e)
        return e

    def row32(frames, attack=None):
        return (32, c32.add(frames, attack if attack is not None else frames[-1]))

    boss_flags = ("Quest", "ShowName", "StasisImmune", "StunImmune", "ParalyzeImmune", "PetrifyImmune", "SlowedImmune", "DazedImmune")
    helper_flags = ("StasisImmune", "NoMiniMap")

    # Kheperu, the Many-Formed: his second form, and (alt textures) cracking and his last form.
    # His shots, in the behaviours' order (BehaviorDb.Duat.cs):
    # 0 the Twin Spiral's orbs; 1 Djet's shard and 2 Neheh's flame, moving; 3 a shard hanging still
    # (refreshed while it hangs); 4 a shard's first leg, five tiles before it stops; 5 a lime flame,
    # fast (spirals, and their way back); 6 the Unbound flame (the finale); 7 a great aimed shard
    k_frames = [art.kheperu(f) for f in range(3)]
    k_alts = [c32.add(row, row[-1]) for row in ([art.cracking(0), art.cracking(1)], [art.final_form(0), art.final_form(1)])]
    character("Kheperu, the Many-Formed", row32(k_frames, art.kheperu(1, cast=True)), 110, hp=720000, defense=120,
              flags=boss_flags + ("God", "NoArticle"), sound="mysterious", alts=k_alts, shots=[
        foe(0, "Twinflame Orb", 190, 55, 3200, 110),
        foe(1, DJET, 210, 60, 3000, 110, effects=[("Slowed", 1.5)]),
        foe(2, NEHEH, 200, 70, 3000, 110, effects=[("Sick", 1.5)]),
        foe(3, DJET, 170, 0, 700, 110),
        foe(4, DJET, 210, 60, 830, 110, effects=[("Slowed", 1.5)]),
        foe(5, NEHEH, 180, 95, 2400, 110, effects=[("Sick", 1)]),
        foe(6, "Unbound Flame", 240, 50, 4200, 130, effects=[("Slowed", 1), ("Sick", 1)]),
        foe(7, DJET, 260, 75, 2600, 150, effects=[("Slowed", 2)]),
    ])
    sub(out[-1], "Level", 20)

    # the copies that walk out of him in the show of force: harmless, untouchable scenery
    for name, tint in (("Copy of the Many-Formed", (70, 200, 240)), ("Copy of the Many-Formed (Lime)", (150, 225, 50))):
        frames = [art.copy_of(f, tint) for f in range(3)]
        e = character(name, row32(frames, frames[1]), 90, enemy=False, flags=helper_flags, display="Copy of the Many-Formed")
        sub(e, "ShadowSize", 0)
    # his shadows (All My Shadows): cyan copies that shoot
    frames = [art.copy_of(f, (70, 200, 240)) for f in range(3)]
    character("Shadow of the Many-Formed", row32(frames, frames[1]), 100, flags=helper_flags, display="Kheperu, the Many-Formed",
              shots=[foe(0, DJET, 180, 70, 2400, effects=[("Quiet", 1.5)])])
    # his two flames, let loose (the Two Flames): Djet's hangs its shards, Neheh's spins
    character("Flame of Djet", row32([art.flame_spirit(art.CYAN, f, 1) for f in range(3)]), 95, flags=helper_flags, shots=[
        foe(0, DJET, 190, 35, 4500, effects=[("Slowed", 1)]),
        foe(1, DJET, 160, 0, 1300),
    ])
    character("Flame of Neheh", row32([art.flame_spirit(art.LIME, f, 4) for f in range(3)]), 95, flags=helper_flags, shots=[
        foe(0, NEHEH, 180, 90, 2000, effects=[("Sick", 1)]),
        foe(1, NEHEH, 180, 90, 1500),
    ])

    # the five keepers, each one a trial (DuatKeepers.cs); their shots in the trials' order
    # the Warden: 0 and 1 its two beams, gold and turquoise (fired close, they make a beam); 2 its
    # walls of light, with gaps
    character("The Warden of the Seal", row32([art.warden(f) for f in range(3)], art.warden(3)), 130, hp=160000, defense=70,
              flags=boss_flags, shots=[
        foe(0, "Gold Ray", 150, 100, 1100, 120),
        foe(1, "Turquoise Ray", 150, 100, 1100, 120),
        foe(2, "Wardlight", 160, 40, 3000, effects=[("Slowed", 1)]),
    ])
    # the Weigher: 0 its stars' spirals; 2 their aimed shots (sickening: the carrier is spared)
    character("The Weigher of Stars", row32([art.weigher(f) for f in range(3)], art.weigher(3)), 130, hp=170000, defense=70,
              flags=boss_flags, shots=[
        foe(0, DJET, 170, 45, 4000, effects=[("Slowed", 1)]),
        foe(1, DJET, 160, 0, 1300),
        foe(2, NEHEH, 190, 80, 2600, effects=[("Sick", 1.5)]),
    ])
    # the Mirror of the Ka: 0 its rings of shards
    character("The Mirror of the Ka", row32([art.mirror_ka(f) for f in range(3)], art.mirror_ka(3, flash=True)), 130, hp=170000,
              defense=70, flags=boss_flags, shots=[
        foe(0, "Mirror Shard", 170, 50, 2800),
    ])
    # the Hour Keeper: 0 its hands, 1 its rings, 2 its aimed volleys; none reaching ten tiles, so
    # played back they start on its platform
    character("The Hour Keeper", row32([art.hour_keeper(f) for f in range(3)], art.hour_keeper(3)), 140, hp=110000, defense=50,
              flags=boss_flags, shots=[
        foe(0, "Hour Spark", 150, 60, 1600),
        foe(1, "Hour Spark", 140, 45, 2200, effects=[("Slowed", 1)]),
        foe(2, "Twinflame Orb", 180, 90, 1100),
    ])
    # the Starwright: 0 its spiral, 1 the sparks its rings burst into, 2 a ring's first four tiles
    character("The Starwright", row32([art.starwright(f) for f in range(3)], art.starwright(1, strike=True)), 140, hp=170000, defense=80,
              flags=boss_flags, shots=[
        foe(0, "Star Ember", 160, 45, 4000),
        foe(1, "Star Ember", 170, 70, 1500, effects=[("Sick", 1)]),
        foe(2, "Star Ember", 180, 60, 660),
    ])

    # Ember of Neheh: a minion of the bridges and the keepers
    frames = [art.wisp(f) for f in range(3)]
    character("Ember of Neheh", (8, c8.add(frames, frames[2])), 110, hp=9000, defense=40, shots=[foe(0, NEHEH, 160, 60, 2000)])

    # the trials' things, none of them hit by anything:
    # Oryx's wardstones, the Warden's anchors (alt: lit, a player by it)
    stones = [c32.add([art.wardstone(lit)], art.wardstone(lit)) for lit in (False, True)]
    character("Oryx's Wardstone", (32, stones[0]), 120, enemy=False, flags=helper_flags, alts=stones[1:])
    # the Weigher's four stars, and what is carried to it
    character("Star of the Weighing", row32([art.star_of_weighing(f) for f in range(3)]), 90, enemy=False, flags=helper_flags)
    for name, img in (("Feather of Ma'at", art.feather_of_maat()), ("Heart of the Weighed", art.heart_of_weighed())):
        character(name, (32, c32.add([img], img)), 80, enemy=False, flags=helper_flags)
    # a player's reflection (the Mirror's trial): new clients draw the player's own look on it
    frames = [art.reflection(f) for f in range(3)]
    e = character("Reflection of the Ka", row32(frames, frames[1]), 100, enemy=False, flags=("StasisImmune", "Reflection"))
    sub(e, "ShadowSize", 0)

    # the bridges he hasn't opened: a shimmer across the way (scenery, BehaviorDb.Duat.cs puts them)
    e = ET.Element("Object", {"type": types.get("Duat Seal", OBJECT_TYPES), "id": "Duat Seal"})
    sub(e, "Class", "GameObject")
    first = s8.add(art.seal(0))
    texture(e, SHEET8[0], first)
    anim = sub(e, "Animation", prob="1.0")
    for idx in [first] + [s8.add(art.seal(f)) for f in (1, 2, 3)]:
        texture(sub(anim, "Frame", time="0.15"), SHEET8[0], idx)
    sub(e, "Size", 100)
    sub(e, "ShadowSize", 0)
    sub(e, "NoMiniMap")
    out.append(e)

    # the Duat's heart: invisible, in the middle of the dais, runs the run (DuatConductor)
    e = ET.Element("Object", {"type": types.get("Duat Heart", OBJECT_TYPES), "id": "Duat Heart"})
    sub(e, "Class", "GameObject")
    texture(e, "invisible", 0)
    sub(e, "NoMiniMap")
    sub(e, "ShadowSize", 0)
    sub(e, "Size", 0)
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

W, H = 140, 150
CX, CY = 70, 88                     # the dais's centre
HUB_R = 14.4                        # the dais: 29 squares across
TRIAL_R, TRIAL_D = 13.5, 25         # trial platforms: radius, how far their centres are from the dais's
KEEP_R = 13.0                       # the keepers' platforms
KEEP_DX, KEEP_DY = 40, 36           # where the four diagonal keepers are, east-west and north-south
SPAWN_R = 2.6
OVERLAP = 3                         # how far the dais hangs over each trial platform (at most FLOOR)
BRIDGE_HALF = 1                     # a bridge or stair is 3 squares wide
JETTY = 2                           # a bridge head: this many squares in, this many wider each side


class Level:
    def __init__(self, k):
        self.k = k
        self.ground = [[None] * W for _ in range(H)]
        self.obj = [[None] * W for _ in range(H)]
        self.region = [[None] * W for _ in range(H)]
        self.bridge = set()         # squares of bridge, stair or bridge head


PLATFORMS = [
    # name, centre, radius, floor, ground
    ("Dais", (CX, CY), HUB_R, 2, "Duat Dais"),
    ("Trial North", (CX, CY - TRIAL_D), TRIAL_R, 1, "Duat Starstone"),
    ("Trial East", (CX + TRIAL_D, CY), TRIAL_R, 1, "Duat Starstone"),
    ("Trial South", (CX, CY + TRIAL_D), TRIAL_R, 1, "Duat Starstone"),
    ("Trial West", (CX - TRIAL_D, CY), TRIAL_R, 1, "Duat Starstone"),
    ("The Broken Wall", (CX, CY - TRIAL_D - TRIAL_R - 14 - KEEP_R), KEEP_R, 2, "Duat Marble"),
    ("The Hall of Weighing", (CX + KEEP_DX, CY - KEEP_DY), KEEP_R, 2, "Duat Weighing Floor"),
    ("The Nebula Shoals", (CX + KEEP_DX, CY + KEEP_DY), KEEP_R, 0, "Duat Nebula Stone"),
    ("The Orrery", (CX - KEEP_DX, CY + KEEP_DY), KEEP_R, 2, "Duat Orrery Brass"),
    ("The Forge of Stars", (CX - KEEP_DX, CY - KEEP_DY), KEEP_R, 0, "Duat Ember Ash"),
    # where players arrive: held here, safe, while the opening crawl plays, then on up the way in
    # (or, once the fight has begun, sent on to wherever the others are: DuatConductor)
    ("Antechamber", (CX, CY + 54), 5.5, 0, "Duat Dais"),
]
# the stairs down from the dais, one to each trial platform
STAIRS = ["Trial North", "Trial East", "Trial South", "Trial West"]
# bridges: (from platform, to platform, axis they run along); each runs straight between the two,
# on the row or column through the keeper's middle (or as near as the trial platform allows), climbing or dipping a
# floor in its middle
BRIDGES = [
    # the way in: from the Antechamber, where players arrive, up to the southern trial platform
    ("Antechamber", "Trial South", "y"),
    ("Trial North", "The Broken Wall", "y"),
    ("Trial North", "The Hall of Weighing", "x"),
    ("Trial East", "The Hall of Weighing", "y"),
    ("Trial East", "The Nebula Shoals", "y"),
    ("Trial South", "The Nebula Shoals", "x"),
    ("Trial South", "The Orrery", "x"),
    ("Trial West", "The Orrery", "y"),
    ("Trial West", "The Forge of Stars", "y"),
    ("Trial North", "The Forge of Stars", "x"),
]


def dist(x, y, c):
    return math.hypot(x + 0.5 - c[0], y + 0.5 - c[1])


def deck(lift):
    return "Duat Bridge" if lift == 0 else "Duat Ramp %d" % round(lift / RISE)


def build_map():
    levels = [Level(k) for k in range(LEVELS)]
    plat, squares = {}, {}
    routes, cur = {}, [None]        # each stair's and bridge's squares, for the server (DuatLayout.cs)
    for name, c, r, k, g in PLATFORMS:
        plat[name] = (c, r, k, g)
        squares[name] = set()
        for y in range(H):
            for x in range(W):
                # a little raggedness to the outline, as the islands have
                wob = 0.35 * math.sin(x * 1.7 + y * 0.9) * math.cos(y * 1.3 - x * 0.4)
                if dist(x, y, c) <= r + wob:
                    assert levels[k].ground[y][x] is None, (name, x, y)
                    levels[k].ground[y][x] = g
                    squares[name].add((x, y))

    def put(k, x, y, ground):
        levels[k].ground[y][x] = ground
        levels[k].bridge.add((x, y))
        if cur[0]:
            routes.setdefault(cur[0], set()).add((x, y, k))

    def carve(name, x, y):
        # takes a square off a platform (where a bridge's head is cut straight, or a stair's well),
        # unless a bridge is already there
        k = plat[name][2]
        if (x, y) in squares[name] and (x, y) not in levels[k].bridge:
            levels[k].ground[y][x] = None
            squares[name].discard((x, y))

    def head(name, at, back, across):
        # a bridge head on `name`: from the square `at` where its bridge meets it, JETTY squares
        # back into the platform (`back` the step that way), JETTY squares wider than the bridge
        # each side; and the platform cut straight across beside it, flush with its end, so the
        # bridge meets a straight edge (as the Nexus islands' jetties)
        k = plat[name][2]
        for d in range(JETTY):
            for s in range(-BRIDGE_HALF - JETTY, BRIDGE_HALF + JETTY + 1):
                x, y = at[0] + back[0] * d + across[0] * s, at[1] + back[1] * d + across[1] * s
                put(k, x, y, "Duat Bridge")
                squares[name].add((x, y))
        for d in range(1, 4):
            for s in range(-BRIDGE_HALF - JETTY - 1, BRIDGE_HALF + JETTY + 2):
                carve(name, at[0] - back[0] * d + across[0] * s, at[1] - back[1] * d + across[1] * s)

    # the stairs down from the dais: out along the line between the centres, from the dais's edge
    # down half a tile a square to the trial platform's floor, standing free in a well cut into
    # that platform, with a bridge head at each end
    for name in STAIRS:
        cur[0] = "Stair " + name
        (cx, cy), _, k, _ = plat[name]
        step = (int(math.copysign(1, cx - CX)) if cx != CX else 0, int(math.copysign(1, cy - CY)) if cy != CY else 0)
        across = (step[1], step[0])
        x, y = CX, CY
        while (x, y) in squares["Dais"]:
            x, y = x + step[0], y + step[1]
        top = (x - step[0], y - step[1])
        for back in range(0, OVERLAP + 1):
            for s in range(-BRIDGE_HALF - 1, BRIDGE_HALF + 2):
                carve(name, x - step[0] * back + across[0] * s, y - step[1] * back + across[1] * s)
        for n in range(RAMPS + 1):
            h = 2 * FLOOR - RISE * (n + 1)
            lift = round(h - FLOOR, 3)
            sx, sy = x + step[0] * n, y + step[1] * n
            if lift > 0:
                for s in range(-BRIDGE_HALF - 1, BRIDGE_HALF + 2):
                    carve(name, sx + across[0] * s, sy + across[1] * s)
            for s in range(-BRIDGE_HALF, BRIDGE_HALF + 1):
                put(1, sx + across[0] * s, sy + across[1] * s, deck(lift))
        landing = (x + step[0] * (RAMPS + 1), y + step[1] * (RAMPS + 1))
        head("Dais", top, (-step[0], -step[1]), across)
        # the foot's head: on into the trial platform
        for d in range(JETTY):
            for s in range(-BRIDGE_HALF - JETTY, BRIDGE_HALF + JETTY + 1):
                px, py = landing[0] + step[0] * d + across[0] * s, landing[1] + step[1] * d + across[1] * s
                if (px, py) in squares[name] or abs(s) <= BRIDGE_HALF:
                    put(1, px, py, "Duat Bridge")
                    squares[name].add((px, py))

    # the bridges between trial platforms and keepers
    for a, b, axis in BRIDGES:
        cur[0] = "Bridge %s|%s" % (a, b)
        (ca, ra, ka, _), (cb, rb, kb, _) = plat[a], plat[b]
        i, j = (0, 1) if axis == "x" else (1, 0)         # i: along the bridge, j: across it
        # as near the middle of each as both allow: the keeper's middle, kept well inside the trial
        # platform's side
        line = int(round(min(max(cb[j], ca[j] - ra + 3), ca[j] + ra - 3) - 0.5))
        sgn = 1 if cb[i] > ca[i] else -1
        step = (sgn, 0) if axis == "x" else (0, sgn)
        across = (0, 1) if axis == "x" else (1, 0)

        def at(t, line=line, axis=axis):
            return (t, line) if axis == "x" else (line, t)
        t = int(ca[i])
        while at(t) in squares[a] or at(t + sgn) in squares[a]:
            t += sgn
        a_end = t - sgn
        t = int(cb[i])
        while at(t) in squares[b] or at(t - sgn) in squares[b]:
            t -= sgn
        b_end = t + sgn
        head(a, at(a_end), (-step[0], -step[1]), across)
        head(b, at(b_end), step, across)
        ts = list(range(a_end + sgn, b_end, sgn))
        n = len(ts)
        assert n >= RAMPS + 3, (a, b, n)
        climb = (kb - ka) * FLOOR
        ramp_from = (n - (RAMPS + 1)) // 2 if ka != kb else n
        for idx, t in enumerate(ts):
            if idx < ramp_from:
                h = ka * FLOOR
            elif idx <= ramp_from + RAMPS:
                h = ka * FLOOR + climb * (idx - ramp_from + 1) / (RAMPS + 1)
            else:
                h = kb * FLOOR
            k = int(round(h, 3) // FLOOR)
            lift = round(h - k * FLOOR, 3)
            for s in range(-BRIDGE_HALF, BRIDGE_HALF + 1):
                x, y = at(t)[0] + across[0] * s, at(t)[1] + across[1] * s
                assert levels[k].ground[y][x] is None or (x, y) in levels[k].bridge, (a, b, x, y)
                put(k, x, y, deck(lift))

    cur[0] = None
    build_map.routes = routes
    # rims: a platform's edge squares, railed, except beside a bridge, stair or bridge head
    near_bridge = {}
    for lv in levels:
        near = set()
        for (x, y) in lv.bridge:
            for ddx in (-1, 0, 1):
                for ddy in (-1, 0, 1):
                    near.add((x + ddx, y + ddy))
        near_bridge[lv.k] = near
    for lv in levels:
        edge = []
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                g = lv.ground[y][x]
                if g is None or (x, y) in lv.bridge:
                    continue
                if any(lv.ground[y + b][x + a] is None for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))) and (x, y) not in near_bridge[lv.k]:
                    edge.append((x, y))
        for x, y in edge:
            lv.ground[y][x] = "Duat Rim"

    # the Duat's heart (DuatConductor), just north of where players arrive
    levels[2].obj[CY - 5][CX] = "Duat Heart"
    # where players arrive: the middle of the Antechamber
    ante = plat["Antechamber"][0]
    for y in range(H):
        for x in range(W):
            if dist(x, y, ante) <= SPAWN_R:
                levels[0].region[y][x] = "Spawn"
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


LAYOUT_CS = os.path.join(ROOT, "source", "WorldServer", "logic", "behaviors", "DuatLayout.cs")


def write_layout(routes):
    """The map as the server needs it (BehaviorDb.Duat.cs, behaviors/Duat.cs): each platform's
    centre, radius and floor, and each stair's and bridge's squares (x, y, floor), so it can tell
    which ways are open and who is on one that isn't."""
    lines = [
        "// Generated by tools/build_duat.py: the Duat's platforms and the squares of its stairs and bridges.",
        "// Do not edit.",
        "namespace WorldServer.logic.behaviors",
        "{",
        "    internal static partial class DuatLayout",
        "    {",
        "        public const float FloorHeight = %d;" % FLOOR,
        "        public const float CentreX = %.1ff, CentreY = %.1ff;" % (CX, CY),
        "",
        "        // name, centre x, centre y, radius, floor",
        "        public static readonly (string Name, float X, float Y, float R, int Floor)[] Platforms =",
        "        {",
    ]
    for name, (cx, cy), r, k, _ in PLATFORMS:
        lines.append('            ("%s", %.1ff, %.1ff, %.1ff, %d),' % (name, cx, cy, r, k))
    lines += ["        };", "", "        // a stair (\"Stair <trial platform>\") or bridge (\"Bridge <from>|<to>\"): its squares as x,y,floor;...",
              "        public static readonly (string Name, string Squares)[] Routes =", "        {"]
    for name in sorted(routes):
        sq = ";".join("%d,%d,%d" % t for t in sorted(routes[name]))
        lines.append('            ("%s", "%s"),' % (name, sq))
    lines += ["        };", "    }", "}", ""]
    with open(LAYOUT_CS, "w", newline="\n") as f:
        f.write("\n".join(lines))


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
    write_layout(build_map.routes)
    types.save()
    print("%d grounds, %d objects" % (len(g), len(o)))
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        preview(levels, out)
        print("preview in", out)


if __name__ == "__main__":
    main()
