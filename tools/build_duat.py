"""Builds the Duat, the Black Between: Part II: Kheperu, the Many-Formed (the Mysterious One of
Part I) in his own universe, a web of floating platforms in the starry dark, all on one floor.

    python tools/build_duat.py [--preview <folder>]

The plan is in ..Context-Txts/21112026/ (the artifact "The Black Between II"). The map, 200 by 200:

- his dais in the middle: where he shows his force and is fought (his boss phases, one before
  each keeper);
- the Antechamber, a small platform far to the south: where players arrive (the Spawn region) and
  watch the opening crawl; the way in winds north from it to the Threshold and on to the dais;
- three landings round the dais, north, east and west, each joined to it by a way, where the ways
  out to the keepers branch;
- five keepers' arenas well out, each reached from its landing: the Broken Wall (north, the
  Warden of the Seal, in Oryx's Elysium marble), the Hall of Weighing (north-east, the Weigher of
  Stars), the Nebula Shoals (south-east, the Mirror of the Ka), the Orrery (south-west, the Hour
  Keeper) and the Forge of Stars (north-west, the Starwright). Each keeper is one of his trials,
  on its own platform (DuatKeepers.cs).

The ways are causeways about three squares wide that wind a little between the platforms
(`WAYS`); DuatLayout.cs gives the server each way's squares and how far along it each is.

The map holds the whole web, but a run shows none of it at first but the Antechamber: the server
takes everything else away as the Duat opens and builds it as the run gets there (DuatMap.cs):
the way in ahead of whoever walks it, the dais once they're climbing to it, each keeper's way
and arena (with its trial's shape inlaid) when he calls it.

Between the platforms there is no ground at all: the client draws the Duat's sky there
(`<Background>12</Background>`, voidsky.rs SKY_DUAT) and hangs rock under every platform and way
(islands.rs, with the `Duat Underside` grounds); platforms are railed at their rims (`<Rail>`).

Outputs (generated, don't edit):
- the map, source/Shared/resources/worlds/Dungeons/The Duat/The Duat.jm;
- DuatGrounds.xml and DuatObjects.xml, in source/Shared/resources/xml/custom and the client's
  custom/xmls;
- the sheets Duat8x8.png, Duat16x16.png, Duat32x32.png, DuatChars16x16.png and DuatChars32x32.png
  in the client's custom/images (registered for the Rust client by tools/gen_rs_manifest.py).
The art is drawn by tools/duat/tiles.py (the floors and the temple under them) and
tools/duat/figures.py (everyone in it, the trials' things and the shots). Type codes are kept
stable in tools/duat/types.json.
Needs Pillow.
"""
import json
import math
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from duat import figures, items16, tiles  # noqa: E402
from build_black_between import Grid, Chars, sub, texture, write_xml  # noqa: E402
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
OBJECT_TYPES = (0x8F00, 0x9000)
SHEET8 = ("duat8x8", "Duat8x8.png")
SHEET16 = ("duat16x16", "Duat16x16.png")
SHEET32 = ("duat32x32", "Duat32x32.png")
CHARS16 = ("duatChars16x16", "DuatChars16x16.png")
CHARS32 = ("duatChars32x32", "DuatChars32x32.png")

FLOOR = 3           # tiles between floors (Dungeons.xml <Levels height="3"/>): one floor only, but
                    # a world of floors still, so the client hangs the islands' undersides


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

GOLD_RAIL = "0xC8962C"
PLATFORM = {"BlendPriority": "10"}
# laid in shapes on the platforms (bands, rays): level with the stone round them, so neither
# blends over the other and the shapes stay crisp, as inlaid
TRIM = {"BlendPriority": "10"}
RIM = {"BlendPriority": "12", "Rail": GOLD_RAIL}
# the ways: a causeway of sandstone between gilded rails
WAY = {"BlendPriority": "14", "Rail": GOLD_RAIL, "RailHeight": "0.45"}

GROUNDS = {
    # the dais: its old blue-grey slabs, the sun he rolls at its middle polished smooth, two rings
    # of darker stone round it and the night's twelve hours between them, every other one a shade
    # deeper, then an outer ring of darker slabs
    "Duat Dais": ("0x3A4657", PLATFORM, True),
    "Duat Sun": ("0x46526A", TRIM, True),
    "Duat Dais Ring": ("0x202836", TRIM, True),
    "Duat Hour": ("0x323D52", TRIM, True),
    "Duat Night Band": ("0x2A3342", TRIM, True),
    # a band of gold inside the rim of the landings and the keepers' arenas; the Hall of Weighing's
    # is lapis
    "Duat Gold Band": ("0x8E7238", TRIM, True),
    "Duat Lapis Band": ("0x203572", TRIM, True),
    "Duat Rim": ("0x1B2030", RIM, True),
    # the landings
    "Duat Starstone": ("0x131722", PLATFORM, True),
    # the ways quicken whoever walks them (as the Nexus's roads do)
    "Duat Path": ("0xA18A62", dict(WAY, Speed="1.5"), True),
    # the keepers' arenas
    "Duat Marble": ("0xD8D9E4", PLATFORM, True),
    "Duat Ember Ash": ("0x191C24", PLATFORM, True),
    # the Starwright's castings (its trial, DuatKeepers.cs): pools of molten star-metal, cyan, gold
    # and white (harmless: it's the forge round the one he keeps that bursts)
    "Duat Forge Cyan": ("0x3EC8F0", TRIM, True),
    "Duat Forge Gold": ("0xF2C14E", TRIM, True),
    "Duat Forge White": ("0xDCE6F4", TRIM, True),
    # the Hall of Weighing glowing where the fire is coming, and the Lake of Fire it turns to, all
    # but its paths (the Weigher's trial)
    "Duat Lake Warning": ("0xE08A40", PLATFORM, True),
    # the Forge red-hot: the Starwright's hammer's cone before it comes down, and round his pool
    # before a casting bursts (harmless)
    "Duat Forge Hot": ("0xB4321E", TRIM, True),
    # the Hour Keeper's warnings: orange, red, and black (whoever is on it then is held a second)
    "Duat Hour Warn": ("0xE08A22", TRIM, True),
    "Duat Hour Red": ("0xCC2A20", TRIM, True),
    "Duat Hour Dark": ("0x0A0A0E", TRIM, True),
    # Kheperu's Two Lights: the pools of his lime and cyan, and the dais red-hot round them
    "Duat Light Lime": ("0x97DE26", TRIM, True),
    "Duat Light Cyan": ("0x27C6E4", TRIM, True),
    "Duat Dais Danger": ("0xA8402A", TRIM, True),
    "Duat Lake of Fire": ("0xD24A10", dict(PLATFORM, MinDamage="120", MaxDamage="150", Animate=("Wave", {"dx": "0.25", "dy": "0.25"})), True),
    # the dais burning down to the Narrow Way (Kheperu's third boss phase, Duat.cs NarrowWay): the
    # lake's fire, hotter, so no one stands in it beside the walls rather than keep to the way
    # the Many Forms: the dais gone to void but for a ring and four petals (DuatForms.cs); it burns
    "Duat Void": ("0x050508", dict(PLATFORM, MinDamage="140", MaxDamage="170"), True),
    "Duat Dais Fire": ("0xD24A10", dict(PLATFORM, MinDamage="200", MaxDamage="240", Animate=("Wave", {"dx": "0.25", "dy": "0.25"})), True),
    "Duat Nebula Stone": ("0x0A2D36", PLATFORM, True),
    # the Orrery: the night sky's blue, so the Hour Keeper's gold shots stand out on it
    "Duat Orrery Night": ("0x151D38", PLATFORM, True),
    "Duat Weighing Floor": ("0xA8A396", PLATFORM, True),
    # Kheperu's show of force: the dais's slabs turning through his dark tones while he multiplies
    # (DuatMap.Swirl); never on the map
    "Duat Shade Violet": ("0x1C1034", PLATFORM, True),
    "Duat Shade Teal": ("0x07252C", PLATFORM, True),
    "Duat Shade Moss": ("0x121C0A", PLATFORM, True),
    "Duat Shade Void": ("0x050508", PLATFORM, True),
    # each keeper's arena, laid as players come to it (DuatMap.Motif): its trial's shape inlaid
    "Duat Chain Inlay": ("0x232733", PLATFORM, True),
    "Duat Scale Inlay": ("0x2C4690", PLATFORM, True),
    "Duat Mirror Inlay": ("0x7890A8", PLATFORM, True),
    "Duat Hour Inlay": ("0x33476E", PLATFORM, True),
    # a keeper's arena once its trial is over: grey passed, red failed (DuatMap.Settle)
    "Duat Spent Stone": ("0x46484E", PLATFORM, True),
    "Duat Spent Inlay": ("0x5E6066", PLATFORM, True),
    "Duat Failed Stone": ("0x3A0E12", PLATFORM, True),
    "Duat Failed Inlay": ("0x5A1C20", PLATFORM, True),
    # the ending: where everything was, one flat black floor (not on the map yet)
    "Duat Black Floor": ("0x050507", {"BlendPriority": "1", "NoUnderside": None}, False),
}
# never on the map: the temple the client hangs under the platforms and ways (islands.rs,
# `Temple`): its masonry, the frieze under the rim, a tier's gilded foot, the glowing glyphs, the
# keel's faces, the lamps under the ways (tools/duat/tiles.py)
UNDERSIDE = list(tiles.UNDERSIDES)


def grounds(types, sheet):
    out = []

    def ground(name, colour, tags, pictures, face):
        e = ET.Element("Ground", {"type": types.get(name, GROUND_TYPES), "id": name})
        rt = sub(e, "RandomTexture")
        for img in pictures:
            texture(rt, SHEET8[0], sheet.add(img))
        if face:
            f = sub(e, "Face")
            frt = sub(f, "RandomTexture")
            for s in (1, 6):
                texture(frt, SHEET8[0], sheet.add(tiles.rim_face(s)))
        for k, v in tags.items():
            if k == "Animate":
                sub(e, "Animate", v[0], **v[1])
            else:
                sub(e, k, v)
        sub(e, "Color", colour)
        out.append(e)

    for name, (colour, tags, face) in GROUNDS.items():
        ground(name, colour, tags, tiles.floor_tiles(name), face)
    for name in UNDERSIDE:
        ground(name, tiles.UNDERSIDES[name][0], {"NoWalk": None}, tiles.underside_tiles(name), False)
    return out


# ------------------------------------------------------------------------------------------------
# objects

def foe(pid, obj, damage, speed, life, size=100, trail=None, turn=None, boomerang=False, harmless=False, **kw):
    """An enemy's shot (the Black Between's), with sparks left behind it if `trail` is given:
    (colour, how thick, ms each spark lasts); `turn` degrees a second it turns as it flies
    (<TurnRate>, positive clockwise: Rust clients from this release draw it going round a circle,
    older ones straight); `boomerang`, it comes back from halfway; `harmless`, it hits no one
    (<Harmless/>: a shot hanging still, shown before it moves)."""
    p = bbb.foe(pid, obj, damage, speed, life, size, **kw)
    if turn:
        sub(p, "TurnRate", turn)
    if boomerang:
        sub(p, "Boomerang")
    if harmless:
        sub(p, "Harmless")
    if trail:
        colour, intensity, ms = trail
        sub(p, "ParticleTrail", colour, intensity=intensity, lifetimeMS=ms)
    return p


DJET, NEHEH = "Djet Shard", "Neheh Flame"
# the sparks his moving shots leave behind them (<ParticleTrail>)
T_DJET, T_NEHEH, T_BOTH, T_WISP = "0x5AE0FF", "0xB4F040", "0xD8FFF4", "0xA46AE0"


def objects(types, s8, s16, s32, c16, c32):
    out = []
    shots = [(DJET, figures.djet_shard()), (NEHEH, figures.neheh_flame()), ("Twinflame Orb", figures.kheperu_spiral())]
    shots += [(k, figures.shot(k)) for k in ("Wardlight", "Star Ember", "Hour Spark", "Unbound Flame")]
    shots += [("Gold Ray", figures.ray(figures.GOLD)), ("Turquoise Ray", figures.ray(figures.TURQ)), ("Mirror Shard", figures.mirror_shard())]
    shots += [("Seal Slam", figures.seal_slam()), ("Ammit Fang", figures.ammit_fang())]
    shots += [("Djet Waiting", figures.djet_waiting()), ("Minute Hand", figures.minute_hand()), ("Hour Orb", figures.hour_orb())]
    shots += [("Lapis Bead", figures.lapis_bead()), ("Twilight Wisp", figures.twilight_wisp())]
    for name, img in shots:
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Projectile")
        texture(e, SHEET16[0], s16.add(img))
        out.append(e)

    def character(name, row, size, enemy=True, hp=None, defense=0, flags=(), shots=(), display=None, sound=None, alts=()):
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        if display:
            sub(e, "DisplayId", display)
        sub(e, "Class", "Character")
        if enemy:
            sub(e, "Enemy")
        texture(e, CHARS32[0] if row[0] == 32 else CHARS16[0], row[1], "AnimatedTexture")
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
    # (refreshed while it hangs; harmless, an arrow showing the way it will go); 4 a shard's first
    # leg, five tiles before it stops; 5 a lime flame, fast (spirals, and their way back); 6 the
    # Unbound flame (the Veil and the finale); 7 a great aimed shard; the Narrow Way (NarrowWay,
    # Duat.cs): 8 a bead of its walls, falling in rows (through armour, and breaking it: everyone
    # is Silenced there), 9 a wisp of twilight weaving down it, slowing
    # whoever it hits (11 and 12 weave tighter and slower, wider and faster), 10 the slow orbs of his rings while
    # it's laid; the Many Forms (ManyForms, DuatForms.cs): 13 and 14 the streams between his forms,
    # cyan and lime, 15 the slow orbs they fire in at the void (none of the Many Forms' shots
    # pierce armour: everyone is Silenced); the Rebirth (Rebirth, DuatRebirth.cs): 16 a flare going
    # on at a player (after its first leg, 4, and hanging, 3), 17 his slow rings, 18 and 19 the
    # rings he lands in, 20 the shots falling in at the sun, 21 its burst. His third look (alt texture 3) is the Mysterious
    # One's, the shape he wore in the Black Between: his first boss phase.
    k_frames = [figures.kheperu(f) for f in range(3)]
    # his second look (alt texture 1) cracking, his third (2) his last form, undone into the void
    k_alts = [c32.add([figures.cracking(0), figures.cracking(1)], figures.cracking(1)),
              c32.add([figures.void_form(f) for f in range(3)], figures.void_form(1, cast=True))]
    character("Kheperu, the Many-Formed", row32(k_frames, figures.kheperu(1, cast=True)), 110, hp=720000, defense=120,
              flags=boss_flags + ("God", "NoArticle"), sound="mysterious", alts=k_alts, shots=[
        foe(0, "Twinflame Orb", 190, 55, 3200, 110),
        foe(1, DJET, 210, 60, 3000, 110, effects=[("Slowed", 1.5)], trail=(T_DJET, 0.5, 350), piercing=True),
        foe(2, NEHEH, 200, 70, 3000, 110, effects=[("Sick", 1.5)], trail=(T_NEHEH, 0.5, 350)),
        foe(3, "Djet Waiting", 0, 0, 700, 110, harmless=True),
        foe(4, DJET, 210, 60, 830, 110, effects=[("Slowed", 1.5)]),
        foe(5, NEHEH, 180, 95, 2400, 110, effects=[("Sick", 1)]),
        foe(6, "Unbound Flame", 240, 50, 4200, 130, effects=[("Slowed", 1), ("Sick", 1)], trail=(T_BOTH, 0.8, 500), piercing=True),
        foe(7, DJET, 260, 75, 2600, 150, effects=[("Slowed", 2)], trail=(T_DJET, 0.8, 500), piercing=True),
        foe(8, "Lapis Bead", 100, 45, 7600, 120, effects=[("Armor Broken", 1.5)], piercing=True),
        foe(9, "Twilight Wisp", 180, 55, 6400, 120, amplitude=2.2, frequency=4, effects=[("Slowed", 1.2)], trail=(T_WISP, 0.6, 400), piercing=True),
        foe(10, "Twinflame Orb", 170, 40, 4600, 110),
        foe(11, "Twilight Wisp", 180, 48, 7300, 120, amplitude=1.3, frequency=8, effects=[("Slowed", 1.2)], trail=(T_WISP, 0.6, 400), piercing=True),
        foe(12, "Twilight Wisp", 180, 62, 5700, 120, amplitude=3.0, frequency=3, effects=[("Slowed", 1.2)], trail=(T_WISP, 0.6, 400), piercing=True),
        foe(13, DJET, 150, 100, 2600, 110),
        foe(14, NEHEH, 150, 100, 2600, 110),
        foe(15, "Twinflame Orb", 160, 35, 4000, 110),
        foe(16, DJET, 200, 85, 2400, 120, trail=(T_DJET, 0.5, 300), piercing=True),
        foe(17, "Twinflame Orb", 180, 38, 5000, 110),
        foe(18, NEHEH, 220, 70, 2600, 120, piercing=True),
        foe(19, DJET, 220, 50, 3400, 120, piercing=True),
        foe(20, "Unbound Flame", 200, 45, 2900, 120),
        foe(21, "Unbound Flame", 240, 60, 3200, 130, trail=(T_BOTH, 0.8, 400), piercing=True),
    ])
    sub(out[-1], "Level", 20)
    veil = sub(out[-1], "AltTexture", id=3)
    texture(veil, "blackBetweenChars32x32", 0, "AnimatedTexture")
    # his fifth look (alt texture 4): only the sun he rolls, while his forms fight (the Many Forms)
    lone = sub(out[-1], "AltTexture", id=4)
    suns = [figures.lone_sun(f) for f in range(3)]
    texture(lone, CHARS32[0], c32.add(suns, suns[0]), "AnimatedTexture")

    # his forms in the Many Forms: himself four times over, circling the dais; what hurts one hurts
    # him (the server's Enemy.PartOf), so they're as hard to hurt as he is
    character("Form of the Many-Formed", row32(k_frames, figures.kheperu(1, cast=True)), 105, hp=720000, defense=120,
              flags=helper_flags + ("StunImmune", "ParalyzeImmune", "PetrifyImmune", "SlowedImmune", "DazedImmune"),
              display="Kheperu, the Many-Formed", sound="mysterious")
    # the sun he rolls in the Rebirth: rolling across the dais on its own, untouchable
    suns = [figures.sun_orb(f) for f in range(3)]
    e = character("Sun of Khepri", row32(suns, suns[0]), 150, enemy=False, flags=helper_flags)
    sub(e, "ShadowSize", 0)
    # the copies that walk out of him in the show of force: harmless, untouchable scenery
    for name, tint in (("Copy of the Many-Formed", (70, 200, 240)), ("Copy of the Many-Formed (Lime)", (150, 225, 50))):
        frames = [figures.copy_of(f, tint) for f in range(3)]
        e = character(name, row32(frames, frames[1]), 90, enemy=False, flags=helper_flags, display="Copy of the Many-Formed")
        sub(e, "ShadowSize", 0)
    # his shadows (All My Shadows): cyan copies that shoot
    frames = [figures.copy_of(f, (70, 200, 240)) for f in range(3)]
    character("Shadow of the Many-Formed", row32(frames, frames[1]), 100, flags=helper_flags, display="Kheperu, the Many-Formed",
              shots=[foe(0, DJET, 180, 70, 2400, effects=[("Quiet", 1.5)], piercing=True)])
    # his two flames, let loose (the Two Flames): Djet's hangs its shards, Neheh's spins
    character("Flame of Djet", row32([figures.flame_spirit(figures.CYAN, f, 1) for f in range(3)]), 95, flags=helper_flags, shots=[
        foe(0, DJET, 190, 35, 4500, effects=[("Slowed", 1)]),
        foe(1, "Djet Waiting", 0, 0, 700, harmless=True),
    ])
    character("Flame of Neheh", row32([figures.flame_spirit(figures.LIME, f, 4) for f in range(3)]), 95, flags=helper_flags, shots=[
        foe(0, NEHEH, 180, 90, 2000, effects=[("Sick", 1)], piercing=True),
        foe(1, NEHEH, 180, 90, 1500),
    ])

    # the five keepers, each one a trial (DuatKeepers.cs); their shots in the trials' order
    # the Warden: 0 and 1 its two hands, gold and turquoise (fired close, they make a beam); 2 its
    # walls of light, with gaps; 3 its volleys at everyone; 4 its chains' links, swaying; 5 and 6
    # its slam's wave, three side by side, as far as a wardstone (eight tiles) or to the edge
    character("The Warden of the Seal", row32([figures.warden(f) for f in range(3)], figures.warden(3)), 130, hp=160000, defense=70,
              flags=boss_flags, shots=[
        foe(0, "Gold Ray", 150, 100, 1100, 120),
        foe(1, "Turquoise Ray", 150, 100, 1100, 120),
        foe(2, "Wardlight", 160, 40, 3000, effects=[("Slowed", 1)]),
        foe(3, "Wardlight", 170, 80, 1800, 110, piercing=True),
        foe(4, "Wardlight", 150, 55, 2600, 100, amplitude=0.6, frequency=2),
        foe(5, "Seal Slam", 450, 110, 727, 300, piercing=True),
        foe(6, "Seal Slam", 450, 110, 1327, 300, piercing=True),
    ])
    # the Weigher: 0 its stars' spirals (while the others come); 2 its stars' aimed shots at the
    # carrier; 3 its rings; 4 its stars' crossfire; 5 Ammit's fangs
    character("The Weigher of Stars", row32([figures.weigher(f) for f in range(3)], figures.weigher(3)), 130, hp=170000, defense=70,
              flags=boss_flags, shots=[
        foe(0, DJET, 170, 45, 4000, effects=[("Slowed", 1)]),
        foe(1, DJET, 160, 0, 1300),
        foe(2, NEHEH, 190, 80, 2600, piercing=True),
        foe(3, DJET, 160, 40, 4200),
        foe(4, NEHEH, 170, 85, 3000),
        foe(5, "Ammit Fang", 220, 70, 1000, 110, piercing=True),
    ])
    # the Mirror of the Ka: 0 its rings of shards, 1 its volleys at the reflections, 2 its
    # kaleidoscope's shards, 3 its glass that comes back (its trial follows them all to see which
    # reflections they hit)
    character("The Mirror of the Ka", row32([figures.mirror_ka(f) for f in range(3)], figures.mirror_ka(3, flash=True)), 130, hp=150000,
              defense=70, flags=boss_flags, shots=[
        foe(0, "Mirror Shard", 170, 50, 2800),
        foe(1, "Mirror Shard", 190, 85, 1700, 120, piercing=True),
        foe(2, "Mirror Shard", 115, 60, 2600, 90),
        foe(3, "Mirror Shard", 170, 70, 1800, 110, boomerang=True, piercing=True),
    ])
    # the Hour Keeper: 0 and 1 its loops, each shot turning a whole circle in its life (4.5 s at 80
    # degrees a second, five tiles round) and coming back into it, clockwise and back, through
    # armour; 2 its aimed
    # volleys, reaching thirteen tiles, so played back they start on its platform; 3 and 4 its
    # small loops (half the size, the other way round, and back); 5 its arms to the corners; 6 the
    # minute hand's needles; 7 the hour hand; 8 the ticks; 9 the pendulum; 10 the rings closing in
    # from the rim as an hour runs back (13.5 tiles in, to just short of it)
    character("The Hour Keeper", row32([figures.hour_keeper(f) for f in range(3)], figures.hour_keeper(3)), 140, hp=110000, defense=50,
              flags=boss_flags, shots=[
        foe(0, "Hour Spark", 150, 70, 4500, turn=80, piercing=True),
        foe(1, "Hour Spark", 150, 70, 4500, turn=-80, piercing=True),
        foe(2, "Hour Orb", 180, 100, 1300, piercing=True),
        foe(3, "Hour Spark", 140, 70, 2250, 85, turn=-160),
        foe(4, "Hour Spark", 140, 70, 2250, 85, turn=160),
        foe(5, "Hour Spark", 160, 60, 2600, 110),
        foe(6, "Minute Hand", 150, 75, 2100, 110),
        foe(7, "Hour Orb", 190, 55, 2800, 140, piercing=True),
        foe(8, "Hour Spark", 130, 40, 3800, 80),
        foe(9, "Hour Spark", 160, 85, 1700, 105),
        foe(10, "Hour Orb", 150, 60, 2150, 110),
    ])
    # the Starwright: 0 its embers' spiral (they curve), 1 the sparks its blooms burst into, 2 a
    # bloom's first four tiles, 3 the bellows' fire, 4 its hammer's waves (warned by a cone of hot
    # floor, so they hit hard, through armour)
    character("The Starwright", row32([figures.starwright(f) for f in range(3)], figures.starwright(1, strike=True)), 140, hp=170000, defense=80,
              flags=boss_flags, shots=[
        foe(0, "Star Ember", 160, 45, 4000, turn=30),
        foe(1, "Star Ember", 170, 70, 1500, effects=[("Sick", 1)]),
        foe(2, "Star Ember", 180, 60, 660),
        foe(3, "Star Ember", 150, 95, 1500, 90),
        foe(4, "Star Ember", 270, 70, 2100, 120, piercing=True),
    ])

    # Ember of Neheh: a minion of the bridges and the keepers
    frames = [figures.ember_of_neheh(f) for f in range(3)]
    character("Ember of Neheh", (16, c16.add(frames, figures.ember_of_neheh(3))), 85, hp=9000, defense=40, shots=[foe(0, NEHEH, 160, 60, 2000)])

    # the trials' things, none of them hit by anything:
    # Oryx's wardstones, the Warden's anchors (alt: lit, a player by it)
    stones = [c32.add([figures.wardstone(lit)], figures.wardstone(lit)) for lit in (False, True)]
    character("Oryx's Wardstone", (32, stones[0]), 120, enemy=False, flags=helper_flags, alts=stones[1:])
    # the Weigher's four stars, and what is carried to it
    character("Star of the Weighing", row32([figures.star_of_weighing(f) for f in range(3)]), 90, enemy=False, flags=helper_flags)
    for name, img in (("Feather of Ma'at", figures.feather_of_maat()), ("Heart of the Weighed", figures.heart_of_weighed())):
        character(name, (32, c32.add([img], img)), 80, enemy=False, flags=helper_flags)
    # a player's reflection (the Mirror's trial): new clients draw the player's own look on it
    frames = [figures.reflection(f) for f in range(3)]
    e = character("Reflection of the Ka", row32(frames, frames[1]), 100, enemy=False, flags=("StasisImmune", "Reflection"))
    sub(e, "ShadowSize", 0)
    # the Scroll of the Ka's clones (Player.DuatPowers.cs, DuatGear.cs KaClone): a player's look,
    # drawn pale and see-through by new clients (<KaClone/>)
    e = character("Ka of the Mirror", row32(frames, frames[1]), 100, enemy=False, flags=("StasisImmune", "Reflection", "KaClone"))
    sub(e, "ShadowSize", 0)

    # the bridges he hasn't opened: a shimmer across the way (scenery, BehaviorDb.Duat.cs puts them)
    e = ET.Element("Object", {"type": types.get("Duat Seal", OBJECT_TYPES), "id": "Duat Seal"})
    sub(e, "Class", "GameObject")
    first = s8.add(figures.seal(0))
    texture(e, SHEET8[0], first)
    anim = sub(e, "Animation", prob="1.0")
    for idx in [first] + [s8.add(figures.seal(f)) for f in (1, 2, 3)]:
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

    # the Rift to Part III, sealed (Part III is coming soon): not placed for now, as the Duat ends
    # with a Nexus portal and the Cosmic Anvil (DuatConductor)
    e = ET.Element("Object", {"type": types.get("Rift of the Duat: Part III", OBJECT_TYPES), "id": "Rift of the Duat: Part III"})
    sub(e, "Class", "Portal")
    sub(e, "LockedPortal")
    cells = [s32.add(figures.rift3(f)) for f in range(4)]
    texture(e, SHEET32[0], cells[0])
    anim = sub(e, "Animation", prob="1.0")
    for c in cells + cells[2:0:-1]:
        texture(sub(anim, "Frame", time="0.18"), SHEET32[0], c)
    sub(e, "Size", 160)
    sub(e, "ShadowSize", 0)
    out.append(e)

    # the way in: the Mysterious One leaves it on the Black Between's north rim when he fades
    # (BehaviorDb.BlackBetween.cs), and admins can put it down anywhere (`/spawn the duat
    # portal`): the same gateway, open, no seal across it
    e = ET.Element("Object", {"type": types.get("The Duat Portal", OBJECT_TYPES), "id": "The Duat Portal"})
    sub(e, "DisplayId", "The Duat")
    sub(e, "Class", "Portal")
    sub(e, "IntergamePortal")
    sub(e, "DungeonName", "The Duat")
    cells = [s32.add(figures.rift3(f, sealed=False)) for f in range(4)]
    texture(e, SHEET32[0], cells[0])
    anim = sub(e, "Animation", prob="1.0")
    for c in cells + cells[2:0:-1]:
        texture(sub(anim, "Frame", time="0.18"), SHEET32[0], c)
    sub(e, "Size", 160)
    sub(e, "ShadowSize", 0)
    out.append(e)
    return out


# ------------------------------------------------------------------------------------------------
# the Duat's whites: each 1 in 50 for whoever helped beat what drops it (Duat.cs DuatLoot), in a
# white bag; their icons and shots 16x16 (duat/items16.py)

def weapon(types, s16, name, slot, text, rof, shots, num=1, arc=0, stats=(), sound=None, extra=()):
    e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
    sub(e, "Class", "Equipment")
    sub(e, "Item")
    texture(e, SHEET16[0], s16.add(items16.ICONS[name]()))
    sub(e, "SlotType", slot)
    sub(e, "Description", text)
    sub(e, "RateOfFire", rof)
    if sound:
        sub(e, "Sound", sound)
    for p in shots:
        e.append(p)
    if num > 1:
        sub(e, "NumProjectiles", num)
        sub(e, "ArcGap", arc)
    for tag, value in extra:
        sub(e, tag, value)
    for stat, amount in stats:
        sub(e, "ActivateOnEquip", "IncrementStat", stat=bbb.STAT[stat], amount=amount)
    sub(e, "BagType", 6)
    sub(e, "FameBonus", 6)
    return e


def mine(pid, obj, damage, speed, life, multi=False, cover=False, amplitude=None, frequency=None, zigzag=False, turn=None,
         piercing=False):
    """A player's shot: `damage` a number or (least, most); `turn` degrees a second it turns as it
    flies (<TurnRate>, positive clockwise)."""
    p = ET.Element("Projectile", {"id": str(pid)})
    sub(p, "ObjectId", obj)
    lo, hi = damage if isinstance(damage, tuple) else (damage, damage)
    sub(p, "MinDamage", lo)
    sub(p, "MaxDamage", hi)
    sub(p, "Speed", speed)
    sub(p, "LifetimeMS", life)
    if amplitude is not None:
        sub(p, "Amplitude", amplitude)
        sub(p, "Frequency", frequency)
    if zigzag:
        sub(p, "ZigZag")
    if turn:
        sub(p, "TurnRate", turn)
    if piercing:
        sub(p, "ArmorPiercing")
    if multi:
        sub(p, "MultiHit")
    if cover:
        sub(p, "PassesCover")
    return p


def whites(types, s16):
    out = []
    for name, fn in items16.SHOTS.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Projectile")
        texture(e, SHEET16[0], s16.add(fn()))
        out.append(e)
    # Kheperu's own. The bow shoots as the Admin Bow does, six arrows weaving through everything
    # in their way, 100 each: about 9,000 a second on a maxed Archer standing on the target (the
    # Enthroned Bow about 5,000); the best dagger, two fangs crossing in hard zig-zags (<ZigZag>),
    # at a tiered dagger's range
    out.append(weapon(types, s16, "Bow of the Rolling Sun", 3,
                      "Kheperu's own bow, strung across the sky. Its six arrows weave as the sun rolls, "
                      "pass through trees and go on through every enemy in their way.",
                      1.04, [mine(0, "Rolling Sun Arrow", 100, 180, 600, multi=True, cover=True, amplitude=0.27, frequency=1)],
                      num=6, arc=6, stats=[("ATT", 8), ("DEX", 10)], sound="weapon/golden_bow"))
    out.append(weapon(types, s16, "Dagger of the Two Eternities", 2,
                      "Kheperu's knife. It throws his two eternities at once, a fang of Djet and a fang of "
                      "Neheh, that cross and cross again in sharp zig-zags as they fly.",
                      1.15, [mine(0, "Fang of Djet", (165, 195), 140, 400, amplitude=0.55, frequency=2.5, zigzag=True),
                             mine(1, "Fang of Neheh", (165, 195), 140, 400, amplitude=0.55, frequency=2.5, zigzag=True)],
                      num=2, arc=0, stats=[("ATT", 8), ("DEX", 10)], sound="weapon/fire_dagger",
                      extra=[("VolleyProjectiles", "0,1")]))
    for name, spec in ABILITIES.items():
        out.append(ability(types, s16, name, *spec))
    out.append(stabilizer(types, s16))
    # a square of the Shield of the Broken Wall's wall: shots stop on it, theirs and ours
    # (<Static/> puts it on its square, <EnemyOccupySquare/> stops shots); players walk through
    e = ET.Element("Object", {"type": types.get("Warden's Wall", OBJECT_TYPES), "id": "Warden's Wall"})
    sub(e, "Class", "GameObject")
    texture(e, SHEET16[0], s16.add(items16.OBJECTS["Warden's Wall"]()))
    sub(e, "Static")
    sub(e, "EnemyOccupySquare")
    sub(e, "Size", 70)
    sub(e, "ShadowSize", 0)
    sub(e, "NoMiniMap")
    out.append(e)
    return out


# the keepers' whites (Player.DuatPowers.cs, by their <RelicPower>): name -> (slot, MP, cooldown s,
# [(stat, amount)], power, description, [activates], [shots], [(tooltip label, text)])
_SEAL_AURA = {"duration": 4.5, "range": 6.5, "target": "player", "center": "player", "useWisMod": "true"}
ABILITIES = {
    "Star of the Turning Hours": (25, 100, 3, [("VIT", 12), ("HP", 60), ("MP", 60)], "TurningHours",
        "The Hour Keeper's star. Thrown, it pours out the keeper's flower where you stand: thirty sparks of "
        "the hour in six streams, each looping out and back as the flower turns, 200 each through any "
        "armour. The flower stays where it was cast.",
        [], [mine(0, "Golden Hour", 200, 110, 1400, turn=257, piercing=True)],
        [("Sparks", "30, in six streams"), ("Flower", "5 sqrs across, where it was cast")]),
    "Cannon of the Star-Forge": (5005, 110, 0, [("VIT", 5), ("WIS", 5), ("DEX", 9), ("HP", 60), ("MP", 60)], "StarForge",
        "The Starwright's hammer, cast as a cannon. You brace for half a second as its cone glows red-hot "
        "on the ground ahead, then four waves of forge sparks roll out along it, each between the last "
        "one's, 90 each through any armour: about 7,200 on a boss you stand on.",
        [], [mine(0, "Forge Spark", 90, 90, 1100, piercing=True)],
        [("Brace", "paralysed for 0.5 secs"), ("Waves", "4, of 11 and 10 sparks, 80\u00b0 wide")]),
    "Seal of the Weighing": (12, 100, 0, [("DEX", 10), ("HP", 60), ("MP", 60)], "Weighing",
        "The Weigher's seal. Its Feather lifts everyone near you: Damaging, Speedy, more Wisdom and a heal, "
        "as the finest seals give. Used when you're under 30% of your health, its Heart weighs in as well: "
        "you're healed to full, with more Vitality and health, Damaging and Armored for 6 s. Then the "
        "heart rests for 30 s.",
        [("GenericActivate", dict(_SEAL_AURA, effect="Damaging", color="0xf2c14e", visualEffect=0)),
         ("GenericActivate", dict(_SEAL_AURA, effect="Speedy", color="0xeaeef6", visualEffect=0)),
         ("StatBoostAura", {"stat": 27, "amount": 10, "duration": 4.5, "range": 6.5, "noStack": "true", "useWisMod": "true"}),
         ("HealNova", {"range": 6.5, "amount": 165, "useWisMod": "true"})],
        [], [("The heart", "under 30% health: healed to full, +20 VIT, +200 HP, Damaging and Armored for 6 secs; rests 30 secs")]),
    # broken, each square of its wall fires three of its shots down a line at the enemy with the
    # most health near it (Player.DuatPowers.cs WallShatters)
    "Shield of the Broken Wall": (5, 100, 0, [("DEF", 4), ("DEX", 4), ("HP", 80)], "BrokenWall",
        "The Warden's wall, raised on a shield. A wall of Oryx's marble three squares across rises a square "
        "in front of you, across your aim, and nothing shoots through it, theirs or yours. It holds back "
        "800 damage, with 40 defense against every shot, and stands 8 s. If it breaks, each of its squares "
        "hurls three slams of the seal down a straight line at the strongest enemy near it, 500 each "
        "through any armour. The shield is ready again 3 s after the wall falls.",
        [], [mine(0, "Seal Slam", 500, 140, 1100, piercing=True)],
        [("Wall", "3 sqrs across, holds back 800 damage, 40 defense"),
         ("Broken", "each square fires 3 slams at the enemy with the most health"),
         ("Stands", "8 secs; ready 3 secs after it falls")]),
    "Scroll of the Ka": (128, 0, 0, [("HP", 30), ("MP", 90), ("WIS", 15)], "Ka",
        "Having given up all hope of summons, he cloned himself. Two of your ka step out beside you and keep "
        "close, walking where you walk and firing what you fire, at half the damage. They drink 10 mana a "
        "second, and while they're out nothing gives you mana back, not your pet nor a potion; use the "
        "scroll again to send them back. When "
        "your mana runs dry they fade, and the scroll rests for 8 s.",
        [], [], [("Clones", "2, at half your damage"), ("Mana", "10 a second while they're out, none regained"),
                 ("Rest", "8 secs when your mana runs dry")]),
}


def ability(types, s16, name, slot, mp, cooldown, stats, power, text, activates, shots, tooltip):
    e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
    sub(e, "Class", "Equipment")
    sub(e, "Item")
    texture(e, SHEET16[0], s16.add(items16.ICONS[name]()))
    sub(e, "SlotType", slot)
    sub(e, "Description", text)
    for stat, amount in stats:
        sub(e, "ActivateOnEquip", "IncrementStat", stat=bbb.STAT[stat], amount=amount)
    sub(e, "Usable")
    sub(e, "MpCost", mp)
    if cooldown:
        sub(e, "Cooldown", cooldown)
    for effect, attrs in activates:
        sub(e, "Activate", effect, **attrs)
    if tooltip:
        extra = sub(e, "ExtraTooltipData")
        for label, value in tooltip:
            sub(extra, "EffectInfo", name=label, description=value)
    for p in shots:
        e.append(p)
    sub(e, "RelicPower", power)
    sub(e, "BagType", 6)
    sub(e, "FameBonus", 6)
    return e


def stabilizer(types, s16):
    """The Essence Stabilizer: Kheperu's once to each account (Duat.cs DuatLoot); used, the account's
    Cosmic Anvil is stable for good (Player.DuatPowers.cs DuatConsumed)."""
    name = "Essence Stabilizer"
    e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
    sub(e, "Class", "Equipment")
    sub(e, "Item")
    texture(e, SHEET16[0], s16.add(items16.ICONS[name]()))
    sub(e, "SlotType", 10)
    sub(e, "Description", "Kheperu's essence, held still at last. Use it and your account's Cosmic Anvil is stable for "
                          "good: each value a corruption moves goes up two times in three (one in two before; three in "
                          "four from below nothing). Kheperu leaves one for each account.")
    sub(e, "Usable")
    sub(e, "Consumable")
    sub(e, "Soulbound")
    sub(e, "BagType", 6)
    return e


# ------------------------------------------------------------------------------------------------
# the map

W, H = 200, 200
CX, CY = 100, 100                   # the dais's centre
HUB_R = 17.0                        # the dais: where he is fought, 35 squares across
KEEP_R = 15.0                       # the keepers' arenas
SPAWN_R = 2.6
WAY_R = 1.75                        # a way is about 3.5 squares wide


class Level:
    def __init__(self, k):
        self.k = k
        self.ground = [[None] * W for _ in range(H)]
        self.obj = [[None] * W for _ in range(H)]
        self.region = [[None] * W for _ in range(H)]
        self.way = set()            # squares of a way between platforms


# All on one floor, spread wide: the dais in the middle; three landings round it, the east and west
# ones each branching to two keepers' arenas, the north one to one; and the way in from the south,
# from the Antechamber by the Threshold to the dais. The ways between them wind a little.
PLATFORMS = [
    # name, centre, radius, floor, ground
    ("Dais", (CX, CY), HUB_R, 0, "Duat Dais"),
    ("The North Landing", (CX - 8, CY - 42), 5.0, 0, "Duat Starstone"),
    ("The East Landing", (CX + 52, CY - 4), 6.0, 0, "Duat Starstone"),
    ("The West Landing", (CX - 52, CY + 4), 6.0, 0, "Duat Starstone"),
    ("The Threshold", (CX + 8, CY + 46), 5.0, 0, "Duat Starstone"),
    ("The Broken Wall", (CX + 4, CY - 76), KEEP_R, 0, "Duat Marble"),
    ("The Hall of Weighing", (CX + 60, CY - 52), KEEP_R, 0, "Duat Weighing Floor"),
    ("The Nebula Shoals", (CX + 50, CY + 54), KEEP_R, 0, "Duat Nebula Stone"),
    ("The Orrery", (CX - 48, CY + 58), KEEP_R, 0, "Duat Orrery Night"),
    ("The Forge of Stars", (CX - 58, CY - 50), KEEP_R, 0, "Duat Ember Ash"),
    # where players arrive: held here, safe, while the opening crawl plays, then on up the way in
    # (or, once the fight has begun, sent on to wherever the others are: DuatConductor)
    ("Antechamber", (CX - 4, CY + 82), 6.0, 0, "Duat Dais"),
]
# the ways: (from, to, bend): a curve from the one's middle to the other's, bowed sideways by
# `bend` of its length (+ to the left going from one to the other), squares only between them
WAYS = [
    ("Antechamber", "The Threshold", 0.22),
    ("The Threshold", "Dais", -0.18),
    ("Dais", "The North Landing", 0.16),
    ("Dais", "The East Landing", -0.14),
    ("Dais", "The West Landing", -0.14),
    ("The North Landing", "The Broken Wall", -0.2),
    ("The East Landing", "The Hall of Weighing", 0.16),
    ("The East Landing", "The Nebula Shoals", -0.16),
    ("The West Landing", "The Forge of Stars", -0.16),
    ("The West Landing", "The Orrery", 0.16),
]


def dist(x, y, c):
    return math.hypot(x + 0.5 - c[0], y + 0.5 - c[1])


def pattern(name, dx, dy, r):
    """What's laid into a platform at (dx, dy) from its middle, else its own stone (None):
    - the dais: the sun he rolls at its middle, a ring round it and twelve wedges out to a second
      ring, every other one a shade deeper (the twelve hours of the night), then a ring of darker
      slabs; all of it in the dais's own blue-grey stone, a shade apart, so it stays calm;
    - the Antechamber: a small sun and a ring;
    - the landings and the Threshold: a gold band near their edge;
    - each keeper's arena: a gold band inside its rim (the Hall of Weighing's lapis; none in the
      Forge of Stars)."""
    d = math.hypot(dx, dy)
    if name == "Dais":
        if d < 3.0:
            return "Duat Sun"
        if 4.1 <= d < 5.1 or 11.9 <= d < 12.9:
            return "Duat Dais Ring"
        if 5.1 <= d < 11.9:
            # twelve wedges, the night's hours, every other one a deeper lapis
            return "Duat Hour" if int(math.atan2(dy, dx) / (2 * math.pi) * 12 + 12.5) % 2 else None
        if d >= 12.9:
            return "Duat Night Band"
        return None
    if name == "Antechamber":
        return "Duat Sun" if d < 1.6 else "Duat Dais Ring" if 3.2 <= d < 4.2 else None
    if r <= 6:
        return "Duat Gold Band" if r - 2.3 <= d < r - 1.3 else None
    if name == "The Forge of Stars":
        # the Forge all one iron, so the Starwright's pools stand out on it
        return None
    band = "Duat Lapis Band" if name == "The Hall of Weighing" else "Duat Gold Band"
    return band if r - 2.6 <= d < r - 1.6 else None


def build_map():
    levels = [Level(0)]
    lv = levels[0]
    plat, squares, owner = {}, {}, {}
    routes = {}                     # each way's squares and how far along it each is, for the server
    for name, c, r, k, g in PLATFORMS:
        plat[name] = (c, r, k, g)
        squares[name] = set()
        for y in range(H):
            for x in range(W):
                # a little raggedness to the outline, as the islands have
                wob = 0.35 * math.sin(x * 1.7 + y * 0.9) * math.cos(y * 1.3 - x * 0.4)
                if dist(x, y, c) <= r + wob:
                    assert lv.ground[y][x] is None, (name, x, y)
                    lv.ground[y][x] = g
                    squares[name].add((x, y))
                    owner[(x, y)] = name

    for a, b, bend in WAYS:
        (ca, _, _, _), (cb, _, _, _) = plat[a], plat[b]
        dx, dy = cb[0] - ca[0], cb[1] - ca[1]
        length = math.hypot(dx, dy)
        ctrl = ((ca[0] + cb[0]) / 2 - dy * bend, (ca[1] + cb[1]) / 2 + dx * bend)
        # the curve, finely, with how far along it each point is
        pts, s, last = [], 0.0, None
        n = int(length * 6)
        for i in range(n + 1):
            t = i / n
            p = ((1 - t) ** 2 * ca[0] + 2 * (1 - t) * t * ctrl[0] + t * t * cb[0],
                 (1 - t) ** 2 * ca[1] + 2 * (1 - t) * t * ctrl[1] + t * t * cb[1])
            if last:
                s += math.hypot(p[0] - last[0], p[1] - last[1])
            pts.append((p, s))
            last = p
        near = {}
        for (px, py), ps in pts:
            for y in range(int(py - WAY_R) - 1, int(py + WAY_R) + 2):
                for x in range(int(px - WAY_R) - 1, int(px + WAY_R) + 2):
                    d = math.hypot(x + 0.5 - px, y + 0.5 - py)
                    if d <= WAY_R and (x, y) not in squares[a] and (x, y) not in squares[b]:
                        if (x, y) not in near or d < near[(x, y)][0]:
                            near[(x, y)] = (d, ps)
        start = min(ps for _, ps in near.values())
        name = "Way %s|%s" % (a, b)
        routes[name] = set()
        for (x, y), (_, ps) in near.items():
            assert (x, y) not in owner or owner[(x, y)] == name, (name, x, y, owner.get((x, y)))
            lv.ground[y][x] = "Duat Path"
            lv.way.add((x, y))
            owner[(x, y)] = name
            routes[name].add((x, y, 0, int(ps - start)))

    build_map.routes = routes
    # rims: a platform's edge squares, railed, except where a way meets it
    near = {(x + ddx, y + ddy) for (x, y) in lv.way for ddx in (-1, 0, 1) for ddy in (-1, 0, 1)}
    edge = []
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            g = lv.ground[y][x]
            if g is None or (x, y) in lv.way:
                continue
            if any(lv.ground[y + b][x + a] is None for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))) and (x, y) not in near:
                edge.append((x, y))
    for x, y in edge:
        lv.ground[y][x] = "Duat Rim"

    # what's laid in each platform (not its rim)
    for name, (c, r, k, g) in plat.items():
        for (x, y) in squares[name]:
            if lv.ground[y][x] == "Duat Rim":
                continue
            laid = pattern(name, x + 0.5 - c[0], y + 0.5 - c[1], r)
            if laid:
                lv.ground[y][x] = laid

    # the Duat's heart (DuatConductor), on the dais
    lv.obj[CY - 5][CX] = "Duat Heart"
    # where players arrive: the middle of the Antechamber
    ante = plat["Antechamber"][0]
    for y in range(H):
        for x in range(W):
            if dist(x, y, ante) <= SPAWN_R:
                lv.region[y][x] = "Spawn"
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
    """The map from above at 4 pixels a square, for checking by eye."""
    os.makedirs(out, exist_ok=True)
    s = 4
    img = Image.new("RGB", (W * s, H * s), (4, 8, 12))
    for lv in levels:
        for y in range(H):
            for x in range(W):
                g = lv.ground[y][x]
                if g is None:
                    continue
                c = int(GROUNDS[g][0], 16)
                rgb = [(c >> sh) & 255 for sh in (16, 8, 0)]
                if lv.region[y][x]:
                    rgb = [200, 255, 120]
                for yy in range(s):
                    for xx in range(s):
                        img.putpixel((x * s + xx, y * s + yy), tuple(rgb))
    img.save(os.path.join(out, "duat_map.png"))


LAYOUT_CS = os.path.join(ROOT, "source", "WorldServer", "logic", "behaviors", "DuatLayout.cs")


def write_layout(routes):
    """The map as the server needs it (BehaviorDb.Duat.cs, behaviors/Duat.cs): each platform's
    centre, radius and floor, and each way's squares (x, y, floor, how far along it), so it can
    tell which ways are open and who is on one that isn't, and build each as it's walked."""
    lines = [
        "// Generated by tools/build_duat.py: the Duat's platforms and the squares of the ways between them.",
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
    lines += ["        };", "", "        // a way (\"Way <from>|<to>\"): its squares as x,y,floor,step;... (step: how far along it from <from>)",
              "        public static readonly (string Name, string Squares)[] Routes =", "        {"]
    for name in sorted(routes):
        sq = ";".join("%d,%d,%d,%d" % t for t in sorted(routes[name]))
        lines.append('            ("%s", "%s"),' % (name, sq))
    lines += ["        };", "    }", "}", ""]
    with open(LAYOUT_CS, "w", newline="\n") as f:
        f.write("\n".join(lines))


def main():
    types = Types()
    s8, s16, s32 = Grid(8, 16), Grid(16, 16), Grid(32, 8)
    c16, c32 = Chars(16), Chars(32)
    levels = build_map()
    g = grounds(types, s8)
    o = objects(types, s8, s16, s32, c16, c32)
    o += whites(types, s16)
    os.makedirs(IMAGES, exist_ok=True)
    s8.write(os.path.join(IMAGES, SHEET8[1]))
    s16.write(os.path.join(IMAGES, SHEET16[1]))
    s32.write(os.path.join(IMAGES, SHEET32[1]))
    c16.write(os.path.join(IMAGES, CHARS16[1]))
    c32.write(os.path.join(IMAGES, CHARS32[1]))
    write_xml(OUT_XML["grounds"], "GroundTypes", g,
              "Generated by tools/build_duat.py: the Duat's floors and ways. Do not edit.")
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
