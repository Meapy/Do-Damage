"""Builds the Crucible, the boss-only tower over the Arena: five floors floating one above another in
an ember-lit sky, each with a champion of its own, climbed in one run.

    python tools/build_crucible.py [--preview <folder>]

The map, from south to north (the tower is climbed northwards; each floor is 70 tiles from the
next, out of sight of it):

- the Threshold: a small round landing with four braziers, where players arrive (Spawn region)
  and wait for the climb to begin;
- I, the Iron Bastion: a keep of iron flagstones, square with a round bastion at
  each corner (an iron pillar in each) and a gate notched into each side, a square of
  ember-bronze inlaid round its middle (Ferrogrim);
- II, the Drowned Sanctum: an atoll of sea-glass mosaic with a ragged coast, tide pools of
  shallows across it, five coral isles that stay dry when the tide comes in (the middle one and
  four at (+-7, +-7): her Flood keeps those), coral spires along its shore (Nerissa);
- III, the Ember Foundry: a forge hall in a cross, four arms of iron plate out from a square
  crucible, slag channels down the arms and braziers at their ends; when its rim crumbles the
  arms fall away (Pyrrhax);
- IV, the Clockwork Orrery: three rings with open sky between them, joined by spokes, a hub, a
  middle ring and the dial with its twelve numerals, orrery pylons on the spokes (Chronarch);
- V, the Apex: the biggest floor (reach 23), a star of marble with eight points, inlaid with the
  tower's sigil, four obelisks banded in the floors' colours on four of its points (Vaelith, the
  Crucible Sovereign, who reshapes it through his fight: ArenaForms in logic/behaviors/CrucibleArenas.cs,
  its last form in the Unbound grounds made here).

Between each floor and the next a way up winds through the sky (WAYS), from one's northern edge
to the next one's southern edge, five squares wide, made of the floor it leads to: its ground and
edge, a line of its light down the middle, its pillars on ledges off the sides. Its squares are
marked `Crucible Way`: CrucibleWorld takes the ways and every floor above the Threshold away as the
world opens and builds them as the climb walks up, letting them fall behind it.

No floor but the Apex reaches further than 17 squares from its middle (CrucibleWorld.FloorReach, the snapshot
it puts the floor back from); the floor painters (logic/behaviors/Crucible.cs) only repaint
ground that can be walked on and leave what stands on it, so the floors' holes and pillars stay.

Between them is open sky: no ground at all, so the Rust client draws its Crucible sky there
(`<Background>9</Background>`, cruciblesky.rs) and hangs rock under the floors' edges (islands.rs,
with the `Crucible Underside` grounds). An invisible Heart stands at each floor's centre: the
champions order it to change the floor (BehaviorDb.Crucible.cs), so all of it is centred on the
floor and comes and goes with its states. The run itself (the climb, the champions' arrivals, the
ascents between floors) is CrucibleWorld.cs, which reads each floor's centre from its Heart.

Outputs (generated, don't edit):
- the map, source/Shared/resources/worlds/Dungeons/The Crucible/The Crucible.jm;
- CrucibleGrounds.xml and CrucibleObjects.xml, in source/Shared/resources/xml/custom and the
  client's custom/xmls;
- the sheets Crucible8x8.png, Crucible16x16.png, Crucible32x32.png, CrucibleChars16x16.png and
  CrucibleChars32x32.png in the client's custom/images (registered for the Rust client by
  tools/gen_rs_manifest.py).
The art is drawn by tools/crucible/bosses.py (the champions, 32x32) and small.py (everything
else). Each champion drops a little copy of itself as a pet (PETS, tools/boss_pets.py). Type
codes are kept stable in tools/crucible/types.json (0xC600-0xC7FF). Needs Pillow.
"""
import base64
import json
import functools
import math
import os
import sys
import xml.etree.ElementTree as ET
import zlib

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from crucible import bosses, small  # noqa: E402
from black_between.bosses import spectral  # noqa: E402
from black_between import small as bb_small  # noqa: E402
import boss_pets  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
XML_DIR = os.path.join(ROOT, "source", "Shared", "resources", "xml")
CLIENT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(CLIENT, "custom", "images")
OUT_MAP = os.path.join(ROOT, "source", "Shared", "resources", "worlds", "Dungeons", "The Crucible", "The Crucible.jm")
OUT_XML = {
    "grounds": [os.path.join(XML_DIR, "custom", "CrucibleGrounds.xml"),
                os.path.join(CLIENT, "custom", "xmls", "CrucibleGrounds.xml")],
    "objects": [os.path.join(XML_DIR, "custom", "CrucibleObjects.xml"),
                os.path.join(CLIENT, "custom", "xmls", "CrucibleObjects.xml")],
}
TYPES = os.path.join(ROOT, "tools", "crucible", "types.json")
GROUND_TYPES = (0xC600, 0xC640)
OBJECT_TYPES = (0xC640, 0xC800)
SHEET8 = ("crucible8x8", "Crucible8x8.png")
SHEET16 = ("crucible16x16", "Crucible16x16.png")
SHEET32 = ("crucible32x32", "Crucible32x32.png")
CHARS16 = ("crucibleChars16x16", "CrucibleChars16x16.png")
CHARS32 = ("crucibleChars32x32", "CrucibleChars32x32.png")


# ------------------------------------------------------------------------------------------------
# types and sheets (as tools/build_black_between.py)

class Types:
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


class Grid:
    def __init__(self, cell, cols):
        self.cell, self.cols, self.cells = cell, cols, []

    def add(self, img):
        assert img.size[0] <= self.cell and img.size[1] <= self.cell, img.size
        self.cells.append(img)
        return len(self.cells) - 1

    def write(self, path):
        rows = max(1, (len(self.cells) + self.cols - 1) // self.cols)
        sheet = Image.new("RGBA", (self.cols * self.cell, rows * self.cell), (0, 0, 0, 0))
        for i, img in enumerate(self.cells):
            ox = (i % self.cols) * self.cell + (self.cell - img.size[0]) // 2
            oy = (i // self.cols) * self.cell + (self.cell - img.size[1])
            sheet.paste(img, (ox, oy))
        sheet.save(path)


class Chars:
    """A character sheet: a row of seven cells each (stand, walk 1, walk 2, unused, attack 1,
    attack 2, the attack's second cell)."""

    def __init__(self, size):
        self.size, self.rows = size, []

    def add(self, frames, attack):
        f = list(frames) + [frames[0]] * (3 - len(frames))
        self.rows.append([f[0], f[1], f[2], f[0], f[1], attack])
        return len(self.rows) - 1

    def write(self, path):
        s = self.size
        sheet = Image.new("RGBA", (s * 7, s * max(1, len(self.rows))), (0, 0, 0, 0))
        for r, frames in enumerate(self.rows):
            for i, img in enumerate(frames):
                sheet.paste(img, (i * s, r * s))
        sheet.save(path)


def sub(parent, tag, text=None, **attrs):
    e = ET.SubElement(parent, tag, {k.rstrip("_"): str(v) for k, v in attrs.items()})
    if text is not None:
        e.text = str(text)
    return e


def texture(parent, file, index, tag="Texture"):
    t = sub(parent, tag)
    sub(t, "File", file)
    sub(t, "Index", index if tag == "AnimatedTexture" else "0x%02x" % index)
    return t


def foe(pid, obj, damage, speed, life, size=100, effects=(), amplitude=None, frequency=None, piercing=False,
        trail=None, boomerang=False, loop=None):
    """An enemy's shot: it goes on through whoever it hits (MultiHit), so each player has to dodge it.
    trail: (colour, how thick, ms each spark lasts), sparks left behind it (<ParticleTrail>);
    boomerang: it flies half its way out and comes back; loop: it loops a figure of eight that many
    tiles across round where it was thrown (<Parametric>), never going further."""
    p = ET.Element("Projectile", {"id": str(pid)})
    sub(p, "ObjectId", obj)
    sub(p, "Damage", damage)
    sub(p, "Speed", speed)
    sub(p, "LifetimeMS", life)
    sub(p, "Size", size)
    if amplitude is not None:
        sub(p, "Amplitude", amplitude)
        sub(p, "Frequency", frequency)
    if boomerang:
        sub(p, "Boomerang")
    if loop is not None:
        sub(p, "Parametric")
        sub(p, "Magnitude", loop)
    sub(p, "MultiHit")
    if piercing:
        sub(p, "ArmorPiercing")
    for effect, duration in effects:
        sub(p, "ConditionEffect", effect, duration=duration)
    if trail:
        colour, intensity, ms = trail
        sub(p, "ParticleTrail", colour, intensity=intensity, lifetimeMS=ms)
    return p


# ------------------------------------------------------------------------------------------------
# grounds: name -> (minimap colour, extras); the art is small.TILES

FLOW = ("Flow", {"dx": ".35"})
WAVE = ("Wave", {"dx": "0.3", "dy": "0.3"})
GROUNDS = {
    "Threshold Stone": ("0x3A3640", {}),
    "Threshold Rim": ("0x4E4858", {}),
    "Bastion Flagstone": ("0x3C414C", {}),
    "Bastion Rim": ("0x565E6E", {}),
    "Bastion Inlay": ("0x6A3A1A", {}),
    "Grinding Blade": ("0xC4482C", {"MinDamage": 55, "MaxDamage": 70}),
    "Molten Grate": ("0xD8600E", {"MinDamage": 65, "MaxDamage": 80}),
    "Sanctum Mosaic": ("0x1F5A60", {}),
    "Sanctum Rim": ("0x2C6A6A", {}),
    "Coral Isle": ("0x7A4A5A", {}),
    "Sanctum Shallows": ("0x2E96A2", {"Animate": WAVE}),
    # the flood: deep water slows you and grinds at you; the surge hits hard
    "Deep Tide": ("0x0E4466", {"Speed": 0.55, "Sink": None, "MinDamage": 20, "MaxDamage": 30, "Animate": FLOW}),
    "Surging Tide": ("0x5AC8E0", {"MinDamage": 75, "MaxDamage": 90, "Animate": FLOW}),
    "Foundry Plate": ("0x2E2624", {}),
    "Foundry Rim": ("0x4A3A30", {}),
    "Forge Lava": ("0xFF6A14", {"MinDamage": 80, "MaxDamage": 100, "Animate": WAVE}),
    "Cooling Slag": ("0x4A2418", {}),
    "Orrery Dial": ("0x3A3248", {}),
    "Orrery Rim": ("0x7A4E18", {}),
    "Dial Numeral": ("0xC08A30", {}),
    "Chime Light": ("0xF2D282", {"MinDamage": 70, "MaxDamage": 85}),
    "Hour Hand": ("0xB01818", {"MinDamage": 75, "MaxDamage": 90}),
    "Apex Marble": ("0xC8C4D4", {}),
    "Apex Rim": ("0xD8A428", {}),
    "Apex Sigil": ("0xFFE68A", {}),
    "Sovereign Flame": ("0xFFD04A", {"MinDamage": 85, "MaxDamage": 105, "Animate": WAVE}),
    # where something is about to come up through the floor, or the floor is about to fall away:
    # harmless, a warning
    "Crumbling Floor": ("0x3A3036", {}),
    "Crucible Warning": ("0x8A4A1E", {}),
    # Vaelith's last form for the Apex (ArenaForm, Unbound): marble of the void, veined in violet
    "Unbound Marble": ("0x2A1846", {}),
    "Unbound Rim": ("0x5A2A8A", {}),
    "Crucible Underside Rock": ("0x2A2230", {}),
    "Crucible Underside Rim": ("0x4A3E50", {}),
}
# the warning's art: the floor glowing ember-orange in stripes, harmless
small.TILES["Crucible Warning"] = (small.pattern(["#5a2a14", "#8a4a1e", "#c86a24"], lambda x, y, s: (x + y + s) % 3), 2)
small.TILES["Unbound Marble"] = (small.pattern(["#1c1030", "#2a1846", "#3a2260", "#2a1846"],
                                               lambda x, y, s: (x * 3 + y * 5 + s * 7) % 11 // 3, fleck="#7a3ab8"), 4)
small.TILES["Unbound Rim"] = (small.pattern(["#5a2a8a", "#d8a428", "#2a1846"], lambda x, y, s: (x + y * 2 + s) % 3, fleck="#ffe68a"), 3)


def grounds(types, sheet):
    art = small.tiles()
    out = []
    for name, (colour, extra) in GROUNDS.items():
        e = ET.Element("Ground", {"type": types.get(name, GROUND_TYPES), "id": name})
        rt = sub(e, "RandomTexture")
        for img in art[name]:
            texture(rt, SHEET8[0], sheet.add(img))
        for k, v in extra.items():
            if k == "Animate":
                sub(e, "Animate", v[0], **v[1])
            elif v is None:
                sub(e, k)
            else:
                sub(e, k, v)
        sub(e, "Color", colour)
        out.append(e)
    return out


# ------------------------------------------------------------------------------------------------
# objects

# The champions (32x32, BehaviorDb.Crucible.cs): name -> (art, size, health, defence, alt textures,
# [projectiles]). Health and defence here are the base: BossStats sets them in the fight.
# Each champion's shots carry its own afflictions, so what hit you says who and what to watch:
# Ferrogrim breaks armour, cuts (Bleeding) and rattles (Dazed, Stunned); Nerissa drags (Slowed),
# drowns your voice (Quiet), spins you (Confused) and pulls you under (Paralyzed); Pyrrhax burns
# (Sick: no healing), saps (Weak) and sets you in slag (Paralyzed); Chronarch steals time (Slowed,
# Paralyzed, Dazed) and your moment (Silenced); Vaelith exposes, curses, blinds and breaks. The big
# rings and spirals carry nothing: the afflictions ride on the shots aimed at you. Those aimed
# shots and the signatures hit hard (about Oryx 3's), so standing in them isn't an answer; the
# rings and spirals stay lighter, there to be woven through. The last of each
# list is the champion's signature (BehaviorDb.Crucible.cs: Rending Volley, Undertow, Slag Ball,
# Stolen Moment, Final Decree).
ARMOR_BROKEN = ("Armor Broken", 2)
# each champion's trails, so a shot that's coming for you leaves its colour behind it
T_IRON, T_BLOOD = "0xFF9A2A", "0xFF3A1A"
T_FOAM, T_RIPTIDE = "0xBFF4FF", "0xA070FF"
T_LAVA, T_FLAME = "0xFF6A14", "0xFFA024"
T_CHRONO = "0x4AF0FF"
T_GOLD, T_VOID = "0xFFD04A", "0xE040FF"
CHAMPIONS = {
    # Ferrogrim: hot iron shards, rings of rivets, hammer waves, and in his Tempest a hammer he
    # throws that spins out and comes back to his hand
    "Ferrogrim, the Iron Warden": ("Ferrogrim, the Iron Warden", 120, 150000, 60, ["Ferrogrim, Iron Tempest"], [
        foe(0, "Iron Shard", 210, 80, 2200, effects=[("Bleeding", 1.5)], trail=(T_IRON, 0.5, 400)),
        foe(1, "Hammer Wave", 270, 55, 3000, 160, effects=[("Armor Broken", 3), ("Dazed", 1.5)], trail=(T_IRON, 0.8, 500)),
        foe(2, "Iron Rivet", 140, 60, 2600),
        foe(3, "Forge Hammer", 240, 75, 3000, 140, effects=[ARMOR_BROKEN, ("Stunned", 1)], boomerang=True,
            trail=(T_IRON, 1.0, 600)),
        foe(4, "Rending Splinter", 130, 115, 1300, 90, effects=[("Bleeding", 3)], trail=(T_BLOOD, 0.4, 300)),
    ]),
    # Nerissa: tridents, swaying orbs, bubbles; riptide tridents that spin you round, the
    # Undertow's whirlpools, and wave crests that roll out and wash back like the tide
    "Nerissa, the Tidecaller": ("Nerissa, the Tidecaller", 115, 180000, 50, ["Nerissa, Maelstrom"], [
        foe(0, "Trident Bolt", 230, 95, 2200, effects=[("Bleeding", 2)], trail=(T_FOAM, 0.5, 400)),
        foe(1, "Tide Orb", 150, 50, 3600, 120, effects=[("Slowed", 1.5)], amplitude=1.0, frequency=0.6),
        foe(2, "Crucible Bubble", 125, 40, 4000, 110, effects=[("Slowed", 1)]),
        foe(3, "Riptide Trident", 210, 120, 1800, effects=[("Confused", 1)], trail=(T_RIPTIDE, 0.6, 400)),
        foe(4, "Crucible Undertow", 260, 42, 3800, 150, effects=[("Quiet", 2), ("Paralyzed", 0.8)], amplitude=0.6, frequency=0.4,
            trail=(T_FOAM, 1.0, 700)),
        foe(5, "Wave Crest", 170, 55, 3600, 150, effects=[("Slowed", 1)], boomerang=True, trail=(T_FOAM, 0.5, 500)),
    ]),
    # Pyrrhax: magma, cinders, rings of embers, drops of the melt, slag boulders, and the pieces of
    # his meteors, weaving as they burn
    "Pyrrhax, the Forge Tyrant": ("Pyrrhax, the Forge Tyrant", 125, 210000, 70, ["Pyrrhax, Molten Core"], [
        foe(0, "Magma Ball", 290, 60, 2800, 150, effects=[("Weak", 2.5)], trail=(T_LAVA, 0.8, 600)),
        foe(1, "Cinder", 200, 100, 1800, effects=[("Sick", 2)], trail=(T_FLAME, 0.5, 350)),
        foe(2, "Ember", 150, 70, 2400),
        foe(3, "Molten Drop", 175, 45, 3600, 120),
        foe(4, "Slag Boulder", 330, 38, 4200, 180, effects=[("Paralyzed", 1), ("Armor Broken", 2)], trail=(T_LAVA, 1.2, 800)),
        foe(5, "Meteor Fragment", 180, 80, 2400, 120, effects=[("Sick", 1)], amplitude=0.7, frequency=1.0,
            trail=(T_FLAME, 0.9, 500)),
    ]),
    # Chronarch: brass gears, steel cogs, hand-blades, chrono orbs, the Stolen Moment's pocket
    # watch, and blades that run out and back again, time rewinding
    "Chronarch, the Hour Thief": ("Chronarch, the Hour Thief", 115, 240000, 80, ["Chronarch, Reversal"], [
        foe(0, "Gear Shot", 155, 60, 3000, 110),
        foe(1, "Hand Blade", 240, 110, 2000, effects=[("Bleeding", 2)], trail=(T_BLOOD, 0.4, 300)),
        foe(2, "Chrono Orb", 220, 45, 4000, 120, effects=[("Slowed", 2), ("Dazed", 2)], trail=(T_CHRONO, 0.8, 700)),
        foe(3, "Cog", 150, 75, 2600),
        foe(4, "Stolen Moment", 210, 85, 2000, 110, effects=[("Silenced", 2.5), ("Paralyzed", 0.6)], trail=(T_CHRONO, 1.0, 600)),
        foe(5, "Rewind Blade", 190, 95, 2600, effects=[("Slowed", 1)], boomerang=True, trail=(T_CHRONO, 0.5, 400)),
    ]),
    # Vaelith: lances, flame feathers, stars, void embers, gilded quills, the Final Decree's winged
    # lance, and halo shards that loop round where he threw them
    "Vaelith, the Crucible Sovereign": ("Vaelith, the Crucible Sovereign", 125, 340000, 90,
                                        ["Vaelith, Ascendant", "Vaelith, Unbound"], [
        foe(0, "Sovereign Lance", 280, 120, 2200, effects=[("Exposed", 3)], trail=(T_GOLD, 0.5, 400)),
        foe(1, "Flame Feather", 175, 70, 3000, 110, amplitude=1.2, frequency=0.5),
        foe(2, "Sovereign Star", 165, 60, 3400),
        foe(3, "Void Ember", 250, 55, 3800, 120, effects=[("Darkness", 1.5), ARMOR_BROKEN, ("Curse", 2)], trail=(T_VOID, 0.8, 600)),
        foe(4, "Gilded Quill", 220, 130, 1600, effects=[("Quiet", 1.5)], trail=(T_GOLD, 0.4, 300)),
        foe(5, "Decree Lance", 380, 50, 4000, 200, effects=[("Stunned", 1.5), ("Armor Broken", 3)], piercing=True,
            trail=(T_GOLD, 1.4, 800)),
        foe(6, "Halo Shard", 180, 60, 3200, 120, loop=4.5, trail=(T_GOLD, 0.4, 500)),
    ]),
}
# the champions' pets (tools/boss_pets.py), each a little copy that fights as its champion does,
# taking on the champion's last form for its signature spiral (4 s in every 10), as the champion
# does for its last phase (its behaviour beside the champion's in BehaviorDb.Crucible.cs; change
# the numbers in both): name -> (champion, [forms it takes on], spec). Each drops its own, 1 in 100.
PETS = {
    # shard fans, his armour-breaking hammer wave, iron rings, Hammerfall on the enemy and round it,
    # and the Iron Tempest's spiral of hammer waves:
    # 3 x 170 / 1.2 s + 300 / 2.6 s + 150 / 3.2 s + 1,400 / 4 s + 3 x 23/360 x 200 / 0.3 s x 0.4
    "Lil' Ferrogrim": ("Ferrogrim, the Iron Warden", ["Ferrogrim, Iron Tempest"], dict(
        size=50, dps=988,
        effects=["Hammer waves and Hammerfall break armor", "Hammerfall strikes all enemies within 2.5 tiles of its target",
                 "Iron Tempest: a spiral of hammer waves every 10s", "Makes you Armored for 2s every 10s"],
        description="The Iron Warden, Bastion and all, cut down to a size that fits at your heel. It still holds the line.",
        shots=[
            boss_pets.shot(0, "Iron Shard", 170, 100, 1000, 90, multi=True),
            boss_pets.shot(1, "Hammer Wave", 300, 70, 1400, 150, effects=[ARMOR_BROKEN], multi=True),
            boss_pets.shot(2, "Iron Shard", 150, 80, 1200, 90),
            boss_pets.shot(3, "Hammer Wave", 200, 80, 1200, 130, multi=True),
        ])),
    # trident volleys, her swaying ring of tide orbs (slowing), bubbles, a tidal wave on the enemy
    # and round it, and the Maelstrom's two arms of bubbles:
    # 3 x 210 / 1.1 s + 10 x 23/360 x 300 / 2.8 s + 250 / 3.6 s + 2 x 23/360 x 220 / 0.3 s x 0.4 + 1,600 / 4.5 s
    "Lil' Nerissa": ("Nerissa, the Tidecaller", ["Nerissa, Maelstrom"], dict(
        size=50, dps=1104,
        effects=["Tide orbs, bubbles and her waves slow", "Her waves strike all enemies within 3 tiles of its target",
                 "Maelstrom: a whirl of bubbles every 10s", "Heals you over 2s every 8s"],
        description="The Tidecaller, with a sea of her own in a shell. The tide still answers to her.",
        shots=[
            boss_pets.shot(0, "Trident Bolt", 210, 140, 750, 90),
            boss_pets.shot(1, "Tide Orb", 300, 60, 1700, 110, effects=[("Slowed", 1.5)], multi=True, amplitude=1.0, frequency=0.6),
            boss_pets.shot(2, "Crucible Bubble", 250, 70, 1400, 100, effects=[("Slowed", 1)]),
            boss_pets.shot(3, "Crucible Bubble", 220, 80, 1200, 100),
        ])),
    # his magma ball, cinder fans and rings, a meteor on the enemy and round it, and Molten Core's
    # spiral of magma: 420 / 1.8 s + 3 x 180 / 1.1 s + 200 / 3 s + 3 x 23/360 x 250 / 0.4 s x 0.4 + 1,250 / 3.5 s
    "Lil' Pyrrhax": ("Pyrrhax, the Forge Tyrant", ["Pyrrhax, Molten Core"], dict(
        size=50, dps=1196,
        effects=["Meteors strike all enemies within 2.2 tiles of its target", "Molten Core: a spiral of magma every 10s",
                 "Makes you Berserk for 2s every 10s"],
        description="The Forge Tyrant, still hot from the furnace. It burns whatever stands between you and the loot.",
        shots=[
            boss_pets.shot(0, "Magma Ball", 420, 80, 1300, 150, multi=True),
            boss_pets.shot(1, "Cinder", 180, 130, 800, 90),
            boss_pets.shot(2, "Cinder", 200, 90, 1100, 90),
            boss_pets.shot(3, "Magma Ball", 250, 70, 1400, 120, multi=True),
        ])),
    # his turning gear ring, hand-blade fans, a slowing chrono orb, the midnight chime on the enemy
    # and round it, and Reversal's four arms of gears turning back:
    # 12 x 23/360 x 220 / 2.4 s + 3 x 245 / 1.3 s + 500 / 3.5 s + 4 x 23/360 x 200 / 0.5 s x 0.4 + 1,925 / 4 s
    "Lil' Chronarch": ("Chronarch, the Hour Thief", ["Chronarch, Reversal"], dict(
        size=50, dps=1301,
        effects=["Chrono orbs and the chime slow", "The chime strikes all enemies within 2.5 tiles of its target",
                 "Reversal: a spiral of gears every 10s", "Makes you Speedy for 2s every 8s"],
        description="The Hour Thief, small enough for a pocket watch. It steals a little time for you now and then.",
        shots=[
            boss_pets.shot(0, "Gear Shot", 220, 70, 1500, 100),
            boss_pets.shot(1, "Hand Blade", 245, 150, 700, 90),
            boss_pets.shot(2, "Chrono Orb", 500, 60, 1600, 120, effects=[("Slowed", 2)], multi=True),
            boss_pets.shot(3, "Gear Shot", 200, 80, 1300, 100),
        ])),
    # his lances, a swaying ring of flame feathers turning, a spiral of stars, gold striking the
    # enemy and round it, and Unbound's fans of void embers (armour-breaking):
    # 3 x 285 / 1 s + 16 x 23/360 x 300 / 2.6 s + 2 x 23/360 x 200 / 0.42 s + 5 x 180 / 0.8 s x 0.4 + 1,000 / 3 s
    "Lil' Vaelith": ("Vaelith, the Crucible Sovereign", ["Vaelith, Unbound"], dict(
        size=55, dps=1817,
        effects=["Void embers break armor for 2s", "Gold strikes all enemies within 2.5 tiles of its target",
                 "Unbound: fans of void embers every 10s", "Makes you Damaging for 2s every 10s"],
        description="The Crucible Sovereign. He built a tower to find the worthy, and it seems he found you.",
        shots=[
            boss_pets.shot(0, "Sovereign Lance", 285, 150, 750, 90, multi=True),
            boss_pets.shot(1, "Flame Feather", 300, 70, 1500, 110, multi=True, amplitude=1.2, frequency=0.5),
            boss_pets.shot(2, "Sovereign Star", 200, 70, 1400, 100),
            boss_pets.shot(3, "Void Ember", 180, 100, 1000, 110, effects=[ARMOR_BROKEN], multi=True),
        ])),
}
# copies that fight beside a champion: name -> (art, size, [projectiles])
ECHOES = {
    # Chronarch's echoes in his Time Fracture: him to the life, but untouchable
    "Hour Echo": ("Hour Echo", 115, [foe(0, "Hand Blade", 190, 100, 2000, effects=[("Bleeding", 1.5)]), foe(1, "Gear Shot", 120, 60, 2600)]),
    # the fallen champions' ghosts on the Apex
    "Echo of Ferrogrim": ("Echo of Ferrogrim", 110, [foe(0, "Hammer Wave", 210, 55, 3000, 150, effects=[ARMOR_BROKEN])]),
    "Echo of Nerissa": ("Echo of Nerissa", 110, [foe(0, "Tide Orb", 180, 50, 3600, 120, effects=[("Slowed", 1), ("Quiet", 1.5)])]),
    "Echo of Pyrrhax": ("Echo of Pyrrhax", 110, [foe(0, "Magma Ball", 210, 55, 3000, 140, effects=[("Sick", 2)])]),
    "Echo of Chronarch": ("Echo of Chronarch", 110, [foe(0, "Chrono Orb", 180, 45, 4000, 120, effects=[("Slowed", 1.5), ("Dazed", 1.5)])]),
}
# minions (16x16): name -> (health, defence, size, static, [projectiles])
MINIONS = {
    "Iron Sentinel": (9000, 40, 110, True, [foe(0, "Iron Shard", 140, 70, 2400, effects=[("Bleeding", 1)])]),
    "Bastion Banner": (6000, 30, 120, True, [foe(0, "Iron Shard", 110, 50, 2000, effects=[("Armor Broken", 1.5)])]),
    "Riptide Eel": (4000, 20, 100, False, [foe(0, "Crucible Bubble", 125, 60, 1600, effects=[("Slowed", 1), ("Quiet", 1)])]),
    "Molten Golem": (7000, 30, 110, False, [foe(0, "Cinder", 140, 80, 1400, effects=[("Sick", 1.5)])]),
    "Clockwork Sentry": (5000, 35, 100, False, [foe(0, "Gear Shot", 140, 70, 2000, effects=[("Unstable", 1.5)])]),
    # the rushers (small.py): quick and frail, they run at the nearest player and bite at close
    # range with their champion's affliction; kill them on the way in
    "Iron Hound": (3600, 15, 90, False, [foe(0, "Iron Shard", 160, 60, 450, effects=[("Bleeding", 2)])]),
    "Brine Darter": (3000, 10, 85, False, [foe(0, "Crucible Bubble", 140, 60, 450, effects=[("Slowed", 1.5)])]),
    "Cinder Imp": (3300, 10, 85, False, [foe(0, "Cinder", 150, 60, 450, effects=[("Sick", 2)])]),
    "Clockwork Mite": (3000, 20, 80, False, [foe(0, "Gear Shot", 140, 60, 450, effects=[("Dazed", 1.5)])]),
    "Gilded Wisp": (3800, 15, 85, False, [foe(0, "Flame Feather", 170, 60, 450, effects=[("Quiet", 1.5)])]),
}
# the tower's caches (16x16, small.caches()), dropped beside the climbers in every champion's fight
# (CrucibleCaches.cs): broken, each launches its charge at the champion. name -> (health, size,
# sound). Each is as tough as its payoff is big (CrucibleCache.Kinds, in the same order as here and
# the Rust client's particles/cache.rs: change all three together): the jar and the urn break in a
# few blows of a blade, the keg and the crate take a group's fire, the rare reliquary most.
CACHES = {
    "Powder Keg": (4500, 100, "wooden_walls"),
    "Stormglass Jar": (1800, 90, "cubes"),
    "Frost Cask": (2800, 100, "cubes"),
    "Rending Crate": (5500, 105, "stone_walls"),
    "Hex Urn": (2400, 95, "skull_shrine"),
    "Gilded Reliquary": (8000, 110, "golems"),
}
IMMUNE = ("StunImmune", "ParalyzeImmune", "PetrifyImmune", "SlowedImmune", "DazedImmune")
# who sounds like whom (existing sounds)
SOUNDS = {
    "Ferrogrim, the Iron Warden": "monster/golems_hit", "Nerissa, the Tidecaller": "monster/snake_queen_hit",
    "Pyrrhax, the Forge Tyrant": "monster/demons_hit", "Chronarch, the Hour Thief": "monster/golems_hit",
    "Vaelith, the Crucible Sovereign": "monster/ghost_god_hit",
}
# the floors' Hearts (invisible): the champions order them to change the floor
HEARTS = ["Bastion Heart", "Sanctum Heart", "Foundry Heart", "Orrery Heart", "Apex Heart"]
# scenery: name -> (art frames, size, blocks)
SCENERY = {
    "Bastion Pillar": ([small.pillar("iron", f) for f in range(2)], 140, True),
    "Coral Spire": ([small.pillar("coral", f) for f in range(3)], 130, True),
    "Foundry Brazier": ([small.pillar("forge", f) for f in range(4)], 130, True),
    "Orrery Pylon": ([small.pillar("orrery", f) for f in range(4)], 130, True),
    "Apex Obelisk": ([small.pillar("apex", f) for f in range(2)], 150, True),
    "Threshold Brazier": ([small.brazier(f) for f in range(3)], 120, True),
}


# the white bags (1% each from the champion of their floor): name -> what the item is. The
# numbers in the tooltips are the server's (Player.CruciblePowers.cs, and the turret's slam in
# BehaviorDb.Crucible.cs): change both together. "activate": the item's own <Activate>s (text,
# attributes); "power": its <RelicPower>; "stats": (stat, amount) on equip
WHITES = {
    # a Mechanic's turret as the blueprints are (Turret.cs: thrown where aimed, up to `amount`,
    # overclocked near its Mechanic, a blast at the end), with Ferrogrim's slam besides
    # (Player.CruciblePowers.cs, Bastion*)
    "Ferrogrim's Bastion Turret": dict(
        slot=32, sound="spell/light_heal", mp=150, cooldown=1, power="BastionTurret",
        stats=[(0, 60), (3, 60), (21, 6), (28, 4)],
        activate=[("BuildTower", dict(objectId="Bastion Turret", duration=20, range=8, amount=3, totalDamage=600,
                                      radius=4, allyDamage=100, allyShots=3, allyMs=700, hp=1100))],
        description="Ferrogrim's own sentinel, folded down for a Mechanic to throw. It fires three iron shards at a "
                    "time, and every 3 seconds it slams the ground: the enemies round it are struck and their armor "
                    "broken, and allies beside it are Armored while it holds. It wears down over time, and when its health runs out it blows apart.",
        info=[("Slam", "every 3 secs: 380 to 3.5 sqrs, armor broken for 2 secs; allies within it Armored")]),
    "Nerissa's Tidepearl": dict(
        slot=30, sound="spell/fire_spray", mp=100, cooldown=0, power="Tidepearl",
        stats=[(0, 60), (3, 60), (26, 8), (27, 4)],
        activate=[("TidePearl", dict(range=8, radius=3.5, duration=5, impactDamage=420, pulseDamage=130,
                                     pulseHeal=22, totalDamage=650, amount=260, pearls=3))],
        description="A pearl of the Drowned Sanctum's sea. Thrown, it lies in Nerissa's own tide pool, and where it "
                    "lands the sea answers: three waves roll out from it, each striking your enemies and washing "
                    "over your allies. Called home, it brings the tide with it.",
        info=[("Tide", "3 waves where it lands, 0.45 secs apart, to 5.5 sqrs: 220 to enemies, heals allies 60")]),
    "Pyrrhax's Meteor Mortar": dict(
        slot=5005, sound="weapon/cannon_shot", mp=120, cooldown=0, power="MeteorMortar",
        stats=[(0, 60), (3, 60), (20, 4), (28, 6)],
        activate=[],
        description="The Forge Tyrant's mortar. Its shell arcs to where you aim and bursts in a crater of slag, and "
                    "the sky follows it down: four meteors fall round the crater, while the slag burns on in it.",
        info=[("Shell", "to 9 sqrs: 750 to 3 sqrs, paralyzed for 1.5 secs"),
              ("Meteors", "4 round it, each 280 to 1.6 sqrs"),
              ("Slag", "90 every 0.5 secs to 2.5 sqrs, for 3 secs")]),
    "Chronarch's Coat of Stolen Hours": dict(
        slot=37, sound="spell/fire_nova", mp=110, cooldown=0, power="StolenHours",
        stats=[(0, 60), (3, 60), (26, 4), (22, 4)],
        activate=[("ConditionEffectAura", dict(effect="Armored", duration=5, range=8)),
                  ("ConditionEffectSelf", dict(effect="Damaging", duration=5)),
                  ("StatBoostSelf", dict(stat=20, amount=10, duration=6))],
        description="The Hour Thief's coat, its clock still running. Time stops round you: your enemies slow, you "
                    "quicken, and the clock's hand sweeps twice round you, cutting all it passes.",
        info=[("Stolen Hours", "enemies within 6 sqrs slowed and you Speedy for 3 secs"),
              ("Clock Hand", "2 sweeps of 0.8 secs, 320 to each enemy within 6 sqrs a sweep")]),
    "Vaelith's Final Aria": dict(
        slot=28, sound="spell/major_heal", mp=100, cooldown=0.5, power="FinalAria",
        stats=[(0, 60), (3, 60), (20, 5), (28, 5)],
        activate=[("Ballad", dict(duration=8.25, range=8, radius=3.5, pulseDamage=200, noteDamage=480,
                                  maxDistance=8, harmony=3, impactDamage=0, amount=220, condDuration=3))],
        description="The Sovereign's own lute, strung with the light of the Apex. Its song keeps time as a lute's "
                    "does, and its finale is her aria: four verses, each a wider ring of light from you, harder than "
                    "the last, and the last a great one that breaks armor and drives allies into a fury.",
        info=[("Finale", "the aria: 4 verses, every 0.6 secs, following you: 250 to 6 sqrs, 320 to 7, 400 to 8"),
              ("Last Verse", "700 to 9 sqrs, armor broken for 3 secs; allies within 9 sqrs berserk for 3 secs")]),
}

# the white bags' allies: the turret (Ferrogrim's sentinel: a Mechanic's turret, Turret.cs, its
# base and the head the Rust client turns in tools/draw_turrets.py's row 3)
ALLIES = {
    "Bastion Turret": dict(turret=(0x1E, 0x1F), shot=("Iron Shard", 100, 120, 960, False)),
}


def projectile(types, sheet, name, img):
    e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
    sub(e, "Class", "Projectile")
    texture(e, SHEET16[0], sheet.add(img))
    if name in small.SPIN:
        sub(e, "Rotation", small.SPIN[name])  # they spin as they fly
    return e


def animated(e, sheet, file, frames, time):
    first = sheet.add(frames[0])
    texture(e, file, first)
    anim = sub(e, "Animation", prob="1.0")
    for idx in [first] + [sheet.add(f) for f in frames[1:]]:
        texture(sub(anim, "Frame", time=str(time)), file, idx)


def objects(types, s8, s16, s32, c16, c32):
    out = []
    for name, img in small.shots().items():
        out.append(projectile(types, s16, name, img))

    sprites = bosses.all_sprites()
    sprites.update(bosses.echoes(sprites))
    sprites["Hour Echo"] = [spectral(f, (255, 220, 140)) for f in sprites["Chronarch, the Hour Thief"]]
    rows = {}

    def row(art):
        if art not in rows:
            fr = sprites[art]
            rows[art] = c32.add(fr[:3], fr[3])
        return rows[art]

    for name, (art, size, hp, defense, alts, shots) in CHAMPIONS.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Character")
        sub(e, "Enemy")
        texture(e, CHARS32[0], row(art), "AnimatedTexture")
        for k, alt in enumerate(alts, start=1):
            texture(sub(e, "AltTexture", id=k), CHARS32[0], row(alt), "AnimatedTexture")
        hit = SOUNDS.get(name, "monster/ghost_god_hit")
        sub(e, "HitSound", hit)
        sub(e, "DeathSound", hit.replace("_hit", "_death"))
        sub(e, "Size", size)
        sub(e, "MaxHitPoints", hp)
        sub(e, "Defense", defense)
        sub(e, "Quest")
        sub(e, "HealthBarBoss")
        sub(e, "Level", 20)
        sub(e, "God")
        sub(e, "ShowName")
        sub(e, "NoArticle")
        sub(e, "StasisImmune")
        for flag in IMMUNE:
            sub(e, flag)
        for p in shots:
            e.append(p)
        out.append(e)

    for name, (art, size, shots) in ECHOES.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Character")
        sub(e, "Enemy")
        texture(e, CHARS32[0], row(art), "AnimatedTexture")
        sub(e, "HitSound", "monster/ghost_god_hit")
        sub(e, "DeathSound", "monster/ghost_god_death")
        sub(e, "Size", size)
        sub(e, "MaxHitPoints", 100000)
        sub(e, "Defense", 0)
        sub(e, "StasisImmune")
        for flag in IMMUNE:
            sub(e, flag)
        sub(e, "XpMult", 0)
        for p in shots:
            e.append(p)
        out.append(e)

    art = small.minions()
    minion_rows = {}
    for name, (hp, defense, size, static, shots) in MINIONS.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Character")
        sub(e, "Enemy")
        frames, attack = art[name]
        minion_rows[name] = c16.add(frames, attack)
        texture(e, CHARS16[0], minion_rows[name], "AnimatedTexture")
        sub(e, "HitSound", "monster/golems_hit" if static else "monster/greater_pit_snakes_hit")
        sub(e, "DeathSound", "monster/golems_death" if static else "monster/greater_pit_snakes_death")
        sub(e, "Size", size)
        sub(e, "MaxHitPoints", hp)
        sub(e, "Defense", defense)
        sub(e, "StasisImmune")
        # a turret stays put by its behaviour, not by <Static/>: the server's area damage (World.AOE,
        # /smite, the abilities') skips a Static enemy
        if static:
            sub(e, "StunImmune")
            sub(e, "ParalyzeImmune")
        sub(e, "XpMult", 0.5)
        for p in shots:
            e.append(p)
        out.append(e)

    for name, (frames, size, blocks) in SCENERY.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "GameObject")
        animated(e, s16, SHEET16[0], frames, 0.35)
        sub(e, "Size", size)
        sub(e, "Static")
        if blocks:
            sub(e, "OccupySquare")
            sub(e, "EnemyOccupySquare")
        out.append(e)

    # the white bags: each its class's ability (WHITES), what it does beyond its numbers its
    # <RelicPower> (Player.CruciblePowers.cs)
    for name, w in WHITES.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Equipment")
        sub(e, "Item")
        texture(e, SHEET8[0], s8.add(small.item_icon(name)))
        sub(e, "SlotType", w["slot"])
        sub(e, "Description", w["description"])
        extra = sub(e, "ExtraTooltipData")
        for k, v in w["info"]:
            sub(extra, "EffectInfo", name=k, description=v)
        sub(e, "Sound", w["sound"])
        sub(e, "Usable")
        for text, attrs in w["activate"]:
            sub(e, "Activate", text, **attrs)
        for stat, amount in w["stats"]:
            sub(e, "ActivateOnEquip", "IncrementStat", stat=stat, amount=amount)
        sub(e, "MpCost", w["mp"])
        if w["cooldown"]:
            sub(e, "Cooldown", w["cooldown"])
        sub(e, "RelicPower", w["power"])
        sub(e, "BagType", 6)
        sub(e, "FameBonus", 6)
        sub(e, "Soulbound")
        out.append(e)
    for name, a in ALLIES.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Character")
        if a["turret"]:
            base, head = a["turret"]
            texture(e, "mechanicTurrets16x16", base)
            sub(e, "Size", 90)
            sub(e, "TurretHead", "0x%02x" % head)
        else:
            texture(e, "invisible", 0)
        shot, damage, speed, life, multi = a["shot"]
        pr = sub(e, "Projectile", id="0")
        sub(pr, "ObjectId", shot)
        sub(pr, "Speed", speed)
        sub(pr, "Damage", damage)
        sub(pr, "LifetimeMS", life)
        if multi:
            sub(pr, "MultiHit")
            sub(pr, "PassesCover")
        sub(e, "NoMiniMap")
        out.append(e)

    # Ferrogrim's grates, risen from the floor in his Lockdown: walls (BehaviorDb.Crucible.cs)
    e = ET.Element("Object", {"type": types.get("Bastion Grate", OBJECT_TYPES), "id": "Bastion Grate"})
    sub(e, "Class", "GameObject")
    animated(e, s16, SHEET16[0], [small.grate(f) for f in range(3)], 0.2)
    sub(e, "Size", 100)
    sub(e, "ShadowSize", 0)
    sub(e, "Static")
    sub(e, "OccupySquare")
    sub(e, "FullOccupy")
    sub(e, "EnemyOccupySquare")
    out.append(e)

    # the way up, at a cleared floor's centre (CrucibleWorld): harmless, turning
    e = ET.Element("Object", {"type": types.get("Ascension Sigil", OBJECT_TYPES), "id": "Ascension Sigil"})
    sub(e, "Class", "GameObject")
    animated(e, s16, SHEET16[0], [small.sigil(f) for f in range(4)], 0.12)
    sub(e, "Size", 320)
    sub(e, "ShadowSize", 0)
    sub(e, "DrawOnGround")
    sub(e, "NoMiniMap")
    out.append(e)

    # the portal in the Nexus, across Realm 2's vortex from the Arena's pit
    # (DoomedWorlds.AddCruciblePortal): sunk into the floor as the Nexus's other portals are, four
    # tiles across, its name under it; the Rust client adds its embers (relic.rs `champion_auras`)
    e = ET.Element("Object", {"type": types.get("Crucible Portal", OBJECT_TYPES), "id": "Crucible Portal"})
    sub(e, "DisplayId", "The Crucible")
    sub(e, "Class", "Portal")
    sub(e, "IntergamePortal")
    sub(e, "DungeonName", "The Crucible")
    sub(e, "ShowName")
    animated(e, s32, SHEET32[0], [small.portal(f) for f in range(small.PORTAL_FRAMES)], 0.11)
    sub(e, "Size", 100)
    sub(e, "DrawOnGround")
    sub(e, "GroundSize", 4)
    sub(e, "ShadowSize", 0)
    out.append(e)

    for name in HEARTS:
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "GameObject")
        texture(e, "invisible", 0)
        sub(e, "NoMiniMap")
        sub(e, "ShadowSize", 0)
        sub(e, "Size", 0)
        out.append(e)

    # the champions' pets and their generators (tools/boss_pets.py)
    for name, (champion, forms, spec) in PETS.items():
        icon = s16.add(bb_small.pet_icon(sprites[champion][0]))
        out += boss_pets.pet_objects(lambda n: types.get(n, OBJECT_TYPES), name, spec, CHARS32[0], row(champion),
                                     [row(f) for f in forms], SHEET16[0], icon)

    # the caches (last on the sheet, so nothing above moves): enemies that never move or fight
    # back (their behaviour, CacheCharge, only waits), so anything that hurts an enemy breaks them;
    # not <Static/>, which area damage skips
    cache_art = small.caches()
    for name, (hp, size, sound) in CACHES.items():
        e = ET.Element("Object", {"type": types.get(name, OBJECT_TYPES), "id": name})
        sub(e, "Class", "Character")
        sub(e, "Enemy")
        animated(e, s16, SHEET16[0], cache_art[name], 0.18)
        sub(e, "HitSound", "monster/%s_hit" % sound)
        sub(e, "DeathSound", "monster/%s_death" % sound)
        sub(e, "Size", size)
        sub(e, "MaxHitPoints", hp)
        sub(e, "Defense", 0)
        sub(e, "StasisImmune")
        sub(e, "StunImmune")
        sub(e, "ParalyzeImmune")
        sub(e, "XpMult", 0)
        out.append(e)
    return out


# ------------------------------------------------------------------------------------------------
# the map

W, H = 72, 460
CX = 36
# The floors are drawn at their design size round DCX on a sketch (everything below: shapes,
# reaches, pillars), then grown GROW times onto the map (each square takes the nearest sketch
# square's ground; a pillar or heart goes only on the square nearest its own), for room to walk
# round the champions. ArenaForms.Grow (logic/behaviors/CrucibleArenas.cs) grows their forms the
# same; change both together.
GROW = 1.4
DW, DCX = 56, 28


def grown(r):
    """A floor's reach on the map, from its design reach."""
    return math.ceil(r * GROW)


def near(v):
    """Rounded half up (as ArenaForms.Near), not to even."""
    return math.floor(v + 0.5)


# (heart, centre row, reach, shape, floor, rim): each floor's shape is `SHAPES[shape]`, true for
# the squares (dx, dy) from its middle that are floor (at design size)
THRESHOLD = (CX, 440, 8)
FLOORS = [
    ("Bastion Heart", 370, 17, "fort", "Bastion Flagstone", "Bastion Rim"),
    ("Sanctum Heart", 300, 17, "atoll", "Sanctum Mosaic", "Sanctum Rim"),
    ("Foundry Heart", 230, 17, "cross", "Foundry Plate", "Foundry Rim"),
    ("Orrery Heart", 160, 17, "orrery", "Orrery Dial", "Orrery Rim"),
    ("Apex Heart", 82, 23, "star", "Apex Marble", "Apex Rim"),
]


def _fort(dx, dy):
    # a square keep, a round bastion at each corner, a gate notched into the middle of each side
    ax, ay = abs(dx), abs(dy)
    if math.hypot(ax - 11, ay - 11) <= 4.6:
        return True
    if max(ax, ay) > 11.5:
        return False
    gate = min(ax, ay) <= 1.5 and max(ax, ay) >= 10
    return not gate


def _atoll(dx, dy):
    # a disc whose coast wanders in and out
    r, a = math.hypot(dx, dy), math.atan2(dy, dx)
    coast = 14.2 + 1.5 * math.sin(3 * a + 0.6) + 1.0 * math.sin(5 * a + 2.1) + 0.6 * math.sin(9 * a)
    return r <= min(16.6, coast)


def _cross(dx, dy):
    # a square crucible in the middle, four arms out of it, their ends rounded
    ax, ay = abs(dx), abs(dy)
    if max(ax, ay) <= 8.5:
        return True
    arm = (ax <= 4.5 and ay <= 15.5) or (ay <= 4.5 and ax <= 15.5)
    if not arm:
        return False
    far = max(ax, ay)
    return far <= 12.5 or math.hypot(min(ax, ay), far - 12.5) <= 4.6


def _orrery(dx, dy):
    # a hub, a middle ring and the dial, sky between them, joined by spokes (four inside, six out)
    r, a = math.hypot(dx, dy), math.atan2(dy, dx)
    if r > 15.5:
        return False
    gap1, gap2 = 5.6 <= r <= 7.2, 11.2 <= r <= 12.6
    if not gap1 and not gap2:
        return True
    step = math.pi / 2 if gap1 else math.pi / 3
    off = math.pi / 4 if gap1 else 0.0
    k = (a - off) / step
    return abs(k - round(k)) * step * r <= 1.6


def _star(dx, dy):
    # eight points of marble round a disc (the biggest floor: Vaelith reshapes it, ArenaForm)
    r, a = math.hypot(dx, dy), math.atan2(dy, dx)
    return r <= 15.0 + 8.0 * abs(math.cos(4 * a)) ** 3


SHAPES = {"fort": _fort, "atoll": _atoll, "cross": _cross, "orrery": _orrery, "star": _star}


# The ways up between them (CrucibleWorld builds each square by square ahead of whoever walks it,
# and lets it fall behind the last of them): each winds from the floor below's northern edge to
# the next one's southern edge, made of the floor it leads to, a line of that floor's light down
# its middle and that floor's pillars on ledges off its sides. Per way, the floor it leads to:
# (ground, edge (None: none), the light down its middle, the pillars), and its course: how it
# winds ("wave": an S of `turns` half-bends `swing` squares out; "zigzag": the same in straight
# runs), how wide (squares from its middle line).
WAYS = [
    (("Bastion Flagstone", "Bastion Rim", "Bastion Inlay", "Bastion Pillar"), ("wave", 1, 10.0), 2.5),
    (("Sanctum Mosaic", "Sanctum Rim", "Sanctum Shallows", "Coral Spire"), ("wave", 2, 12.0), 2.5),
    (("Foundry Plate", "Foundry Rim", "Cooling Slag", "Foundry Brazier"), ("zigzag", 3, 11.0), 2.5),
    (("Orrery Dial", None, "Dial Numeral", "Orrery Pylon"), ("wave", 2, 14.0), 2.5),
    (("Apex Marble", "Apex Rim", "Apex Sigil", "Apex Obelisk"), ("wave", 1, 14.0), 3.0),
]
# the ways' straight runs out of a floor and into the next: from its edge to this many squares
# past its reach, so they wind only clear of both
WAY_CLEAR = 2
WAY_LIGHT_EVERY = 3.0   # squares along the middle line between its lights
WAY_LEDGE_EVERY = 11.0  # and between the ledges with pillars, side by side in turn


class Map:
    def __init__(self, w=W):
        self.ground = [[None] * w for _ in range(H)]
        self.obj = [[None] * w for _ in range(H)]
        self.region = [[None] * w for _ in range(H)]
        self.ways = []  # each way's middle line, (x, y) from the floor below up (for scripted walks)

    def place(self, x, y, name):
        assert self.ground[y][x] is not None and self.obj[y][x] is None, (name, x, y)
        self.obj[y][x] = name


def inside(shape, dx, dy, r):
    if shape == "circle":
        return math.hypot(dx, dy) <= r + 0.3
    if shape == "octagon":
        return max(abs(dx), abs(dy)) <= r and abs(dx) + abs(dy) <= r * 1.42
    # a square with its corners rounded off
    return max(abs(dx), abs(dy)) <= r and math.hypot(dx, dy) <= r * 1.22


def disc(m, cy, r, shape, floor, rim, CX=CX):
    if shape in SHAPES:
        fn = SHAPES[shape]
        for y in range(cy - r, cy + r + 1):
            for x in range(CX - r, CX + r + 1):
                dx, dy = x - CX, y - cy
                if not fn(dx, dy):
                    continue
                assert max(abs(dx), abs(dy)) <= r, (shape, dx, dy)
                edge = any(not fn(dx + ex, dy + ey) for ex, ey in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                # the orrery's rings edged only on the outside (its rim stands up: on every ring
                # it walled the floor into a maze)
                if shape == "orrery" and math.hypot(dx, dy) < 14.5:
                    edge = False
                m.ground[y][x] = rim if edge else floor
        return
    for y in range(cy - r - 1, cy + r + 2):
        for x in range(CX - r - 1, CX + r + 2):
            dx, dy = x - CX, y - cy
            if not inside(shape, dx, dy, r):
                continue
            edge = any(not inside(shape, dx + ex, dy + ey, r) for ex, ey in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            m.ground[y][x] = rim if edge else floor


def ring_points(cy, radius, count, offset=0.0, CX=CX):
    pts = []
    for k in range(count):
        a = 2 * math.pi * k / count + offset
        pts.append((round(CX + math.cos(a) * radius), round(cy + math.sin(a) * radius)))
    return pts


def sketch(heart, cy, r, shape, floor, rim):
    """A floor at its design size round (DCX, cy) on a sketch of its own, its pillars and heart on it."""
    m, CX = Map(DW), DCX
    ring = functools.partial(ring_points, CX=DCX)
    disc(m, cy, r, shape, floor, rim, CX=DCX)
    if heart == "Bastion Heart":
        # an inlaid square of ember-bronze round the middle, the keep's corners marked with it,
        # an iron pillar in each bastion and either side of each gate
        for y in range(cy - 6, cy + 7):
            for x in range(CX - 6, CX + 7):
                if max(abs(x - CX), abs(y - cy)) == 6:
                    m.ground[y][x] = "Bastion Inlay"
        for sx in (-1, 1):
            for sy in (-1, 1):
                for k in range(3):
                    m.ground[cy + sy * (9 - k)][CX + sx * 9] = "Bastion Inlay"
                    m.ground[cy + sy * 9][CX + sx * (9 - k)] = "Bastion Inlay"
                m.place(CX + sx * 12, cy + sy * 12, "Bastion Pillar")
        for (gx, gy) in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            for side in (-1, 1):
                m.place(CX + gx * 10 + gy * 3 * side, cy + gy * 10 + gx * 3 * side, "Bastion Pillar")
    elif heart == "Sanctum Heart":
        # tide pools of shallows across the atoll, its coast washed with them too
        for y in range(cy - r, cy + r + 1):
            for x in range(CX - r, CX + r + 1):
                if m.ground[y][x] != floor:
                    continue
                dx, dy = x - CX, y - cy
                pool = (math.sin(dx * 0.7 + 1.3) + math.sin(dy * 0.8 - 0.4) + math.sin((dx + dy) * 0.45)) > 1.55
                if pool and math.hypot(dx, dy) > 4:
                    m.ground[y][x] = "Sanctum Shallows"
        # five coral isles: the middle and four at (+-7, +-7) (dry when the tide rises: her Flood)
        for (ix, iy, ir) in [(CX, cy, 2.6)] + [(CX + sx * 7, cy + sy * 7, 2.2) for sx in (-1, 1) for sy in (-1, 1)]:
            for y in range(int(iy - 3), int(iy + 4)):
                for x in range(int(ix - 3), int(ix + 4)):
                    if math.hypot(x - ix, y - iy) <= ir and m.ground[y][x] is not None:
                        m.ground[y][x] = "Coral Isle"
        # coral spires along the shore, where the coast reaches out
        for k in range(7):
            a = 2 * math.pi * k / 7 + 0.35
            for d in (13, 12, 11):
                x, y = round(CX + math.cos(a) * d), round(cy + math.sin(a) * d)
                if m.ground[y][x] in (floor, "Sanctum Shallows") and m.obj[y][x] is None:
                    m.place(x, y, "Coral Spire")
                    break
    elif heart == "Foundry Heart":
        # slag channels down the middle of each arm and the crucible's diagonals, braziers at
        # the arms' ends and the crucible's corners
        for y in range(cy - r, cy + r + 1):
            for x in range(CX - r, CX + r + 1):
                dx, dy = x - CX, y - cy
                if m.ground[y][x] != floor:
                    continue
                channel = (dx == 0 and 10 <= abs(dy) <= 14) or (dy == 0 and 10 <= abs(dx) <= 14)
                diag = abs(dx) == abs(dy) and 3 <= abs(dx) <= 7
                if channel or diag:
                    m.ground[y][x] = "Cooling Slag"
        for (x, y) in ring(cy, 14, 4, 0):
            for side in (-1, 1):
                bx, by = (x + side * 3, y) if x == CX else (x, y + side * 3)
                m.place(bx, by, "Foundry Brazier")
        for sx in (-1, 1):
            for sy in (-1, 1):
                m.place(CX + sx * 7, cy + sy * 7, "Foundry Brazier")
    elif heart == "Orrery Heart":
        # the dial's twelve numerals, a ring of them round the hub, pylons where the spokes cross the
        # sky (beside them, so the way stays open)
        for (x, y) in ring(cy, 14, 12, -math.pi / 2):
            m.ground[y][x] = "Dial Numeral"
        for y in range(cy - 5, cy + 6):
            for x in range(CX - 5, CX + 6):
                if abs(math.hypot(x - CX, y - cy) - 4) < 0.5:
                    m.ground[y][x] = "Dial Numeral"
        for (x, y) in ring(cy, 9.2, 4, math.pi / 4):
            m.place(x, y, "Orrery Pylon")
    else:
        # the tower's sigil inlaid in gold round the middle, out along each point
        for y in range(cy - r, cy + r + 1):
            for x in range(CX - r, CX + r + 1):
                dx, dy = x - CX, y - cy
                d = math.hypot(dx, dy)
                if d < 1 or d > 20 or m.ground[y][x] != floor:
                    continue
                a = math.atan2(dy, dx)
                spike = 12.6 * (0.45 + 0.55 * abs(math.cos(4 * a)) ** 6)
                point = abs(math.sin(4 * a)) * d < 0.6 and d > 13
                if abs(d - spike) < 0.7 or abs(d - 5.5) < 0.45 or point:
                    m.ground[y][x] = "Apex Sigil"
        for (x, y) in ring(cy, 19, 4, math.pi / 4):
            m.place(x, y, "Apex Obelisk")
    m.place(CX, cy, heart)
    return m


def build_map():
    m = Map()
    # the Threshold
    tx, ty, tr = THRESHOLD
    disc(m, ty, tr, "circle", "Threshold Stone", "Threshold Rim")
    for y in range(ty - 3, ty + 4):
        for x in range(tx - 3, tx + 4):
            if math.hypot(x - tx, y - ty) <= 3.2:
                m.region[y][x] = "Spawn"
    for (x, y) in ring_points(ty, 6, 4, math.pi / 4):
        m.place(x, y, "Threshold Brazier")

    for (heart, cy, r, shape, floor, rim) in FLOORS:
        if heart == "Orrery Heart":
            orrery_face(m, heart, cy, r, floor, rim)
        else:
            grow(sketch(heart, cy, r, shape, floor, rim), m, cy, r)
    platforms = [(THRESHOLD[1], THRESHOLD[2])] + [(f[1], grown(f[2])) for f in FLOORS]
    for i, look in enumerate(WAYS):
        way(m, platforms[i], platforms[i + 1], *look)
    return m


def orrery_face(m, heart, cy, r, floor, rim):
    """Chronarch's floor drawn at its full size rather than grown square by square, so it keeps
    reading as a clock: smooth rings and spokes, the rim on the outside only, a tick at each of the
    twelve hours (the quarters longer), a ring round the hub and a clock's two hands in it, set at
    ten past ten, the pylons where the spokes cross the sky."""
    fn = SHAPES["orrery"]
    R = grown(r)

    def on(dx, dy):
        return fn(dx / GROW, dy / GROW)

    for y in range(cy - R, cy + R + 1):
        for x in range(CX - R, CX + R + 1):
            dx, dy = x - CX, y - cy
            if not on(dx, dy):
                continue
            edge = math.hypot(dx, dy) >= 14.5 * GROW and any(
                not on(dx + ex, dy + ey) for ex, ey in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            m.ground[y][x] = rim if edge else floor
    dial = 14 * GROW
    for k in range(12):
        a = -math.pi / 2 + 2 * math.pi * k / 12
        long = k % 3 == 0
        for d in [dial + t * 0.5 for t in range(-3 if long else -1, 4 if long else 2)]:
            x, y = near(CX + math.cos(a) * d), near(cy + math.sin(a) * d)
            if m.ground[y][x] is not None:
                m.ground[y][x] = "Dial Numeral"
    hub = 4 * GROW
    for y in range(cy - R, cy + R + 1):
        for x in range(CX - R, CX + R + 1):
            if m.ground[y][x] is not None and abs(math.hypot(x - CX, y - cy) - hub) < 0.5:
                m.ground[y][x] = "Dial Numeral"
    # the hands: the minute hand to two (ten past), the hour hand short of ten
    for (hour, length) in ((2, hub - 1.2), (10, hub * 0.6)):
        a = -math.pi / 2 + 2 * math.pi * hour / 12
        for t in range(1, int(length * 4) + 1):
            d = t / 4
            x, y = near(CX + math.cos(a) * d), near(cy + math.sin(a) * d)
            m.ground[y][x] = "Dial Numeral"
    for k in range(4):
        a = math.pi / 4 + math.pi / 2 * k
        x, y = near(CX + math.cos(a) * 9.2 * GROW), near(cy + math.sin(a) * 9.2 * GROW)
        m.place(x, y, "Orrery Pylon")
    m.place(CX, cy, heart)


def grow(sketch, m, cy, r):
    """The floor drawn round (DCX, cy) on `sketch` at design reach `r`, grown onto `m` round (CX, cy)."""
    R = grown(r)
    for y in range(cy - R, cy + R + 1):
        for x in range(CX - R, CX + R + 1):
            sx, sy = near((x - CX) / GROW), near((y - cy) / GROW)
            if max(abs(sx), abs(sy)) > r:
                continue
            g = sketch.ground[cy + sy][DCX + sx]
            if g is None:
                continue
            assert m.ground[y][x] is None, ("floors overlap", x, y)
            m.ground[y][x] = g
            m.region[y][x] = sketch.region[cy + sy][DCX + sx]
            o = sketch.obj[cy + sy][DCX + sx]
            if o and (x - CX, y - cy) == (near(sx * GROW), near(sy * GROW)):
                m.obj[y][x] = o


def _edge_row(m, cy, reach, north):
    """The floor's last square at x = CX going north (or south) from its middle, within its reach."""
    rows = range(cy - reach, cy + 1) if north else range(cy + reach, cy - 1, -1)
    for y in rows:
        if m.ground[y][CX] is not None:
            return y
    raise AssertionError(("no floor at the middle", cy))


def way(m, low, high, look, course, width):
    """A way from the floor `low` (its middle's row, its reach) up (north) to the floor `high`."""
    (low_cy, low_r), (high_cy, high_r) = low, high
    ground, rim, light, pillar = look
    kind, turns, swing = course
    start, end = _edge_row(m, low_cy, low_r, True), _edge_row(m, high_cy, high_r, False)
    a, b = low_cy - low_r - WAY_CLEAR, high_cy + high_r + WAY_CLEAR
    assert start > a > b > end, (start, a, b, end)

    def offset(y):
        if y >= a or y <= b:
            return 0.0
        t = (a - y) / (a - b)
        wave = math.sin(math.pi * turns * t)
        if kind == "zigzag":
            # straight runs, their corners just rounded off
            return swing * math.asin(0.97 * wave) / math.asin(0.97)
        return swing * math.sin(math.pi * turns * t)

    # the middle line, finely, and its length so far at each point
    line, run = [], 0.0
    y = start - 0.5
    while y > end + 0.5:
        x = CX + 0.5 + offset(y)
        if line:
            run += math.hypot(x - line[-1][0], y - line[-1][1])
        line.append((x, y, run))
        y -= 0.05
    squares = set()
    for (x, y, _) in line:
        for sy in range(int(y - width - 1), int(y + width + 2)):
            for sx in range(int(x - width - 1), int(x + width + 2)):
                if math.hypot(sx + 0.5 - x, sy + 0.5 - y) <= width and m.ground[sy][sx] is None:
                    squares.add((sx, sy))
    # ledges off its sides for the pillars, clear of its ends
    ledges = []
    side, next_at = 1, WAY_LEDGE_EVERY * 0.7
    for i, (x, y, r) in enumerate(line):
        if r < next_at or not (b + 2 < y < a - 2):
            continue
        next_at = r + WAY_LEDGE_EVERY
        j = min(i + 10, len(line) - 1)
        dx, dy = line[j][0] - x, line[j][1] - y
        n = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / n * side, dx / n * side
        px, py = x + nx * (width + 1.4), y + ny * (width + 1.4)
        ledges.append((int(px), int(py)))
        for sy in range(int(py) - 2, int(py) + 3):
            for sx in range(int(px) - 2, int(px) + 3):
                if math.hypot(sx + 0.5 - px, sy + 0.5 - py) <= 1.5 and m.ground[sy][sx] is None:
                    squares.add((sx, sy))
        side = -side
    for (x, y) in squares:
        assert 0 < x < W - 1, ("a way off the map", x, y)
        m.ground[y][x] = ground
        m.region[y][x] = "Crucible Way"
    for (x, y) in squares:
        if rim and any((x + ex, y + ey) not in squares and m.ground[y + ey][x + ex] is None
                       for ex, ey in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            m.ground[y][x] = rim
    # its lights down the middle
    k = WAY_LIGHT_EVERY
    for (x, y, r) in line:
        if r >= k:
            k += WAY_LIGHT_EVERY
            if (int(x), int(y)) in squares:
                m.ground[int(y)][int(x)] = light
    for (x, y) in ledges:
        if (x, y) in squares and m.obj[y][x] is None:
            m.place(x, y, pillar)
    m.ways.append([(x, y) for (x, y, _) in line])
    # it touches the floors only at its ends, never beside its bends
    for (x, y) in squares:
        if b < y < a:
            for ex, ey in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                g = m.ground[y + ey][x + ex]
                assert g is None or (x + ex, y + ey) in squares or m.region[y + ey][x + ex] == "Crucible Way", ("a way beside a floor", x, y)


def save_map(m):
    entries, index, out = [], {}, bytearray()
    for y in range(H):
        for x in range(W):
            t = {"ground": m.ground[y][x]} if m.ground[y][x] else {}
            if m.obj[y][x]:
                t["objs"] = [{"id": m.obj[y][x]}]
            if m.region[y][x]:
                t["regions"] = [{"id": m.region[y][x]}]
            key = json.dumps(t, sort_keys=True)
            if key not in index:
                index[key] = len(entries)
                entries.append(t)
            i = index[key]
            out += bytes((i >> 8, i & 0xff))
    jm = {"width": W, "height": H, "dict": entries,
          "data": base64.b64encode(zlib.compress(bytes(out), 9)).decode("ascii")}
    os.makedirs(os.path.dirname(OUT_MAP), exist_ok=True)
    with open(OUT_MAP, "w", encoding="utf-8", newline="") as f:
        json.dump(jm, f, separators=(",", ":"))


def write_xml(paths, root_tag, elements, comment):
    root = ET.Element(root_tag)
    for e in elements:
        root.append(e)
    ET.indent(root, "\t")
    text = "<!-- %s -->\n%s\n" % (comment, ET.tostring(root, encoding="unicode"))
    for path in paths:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)


def preview(m, out):
    """Each floor at 8 pixels a tile in its own ground's colours, and the sheets enlarged."""
    os.makedirs(out, exist_ok=True)
    colours = {name: int(c, 16) for name, (c, _) in GROUNDS.items()}
    img = Image.new("RGB", (W * 8, H * 8), (20, 14, 24))
    for y in range(H):
        for x in range(W):
            g = m.ground[y][x]
            if g:
                c = colours[g]
                img.paste(((c >> 16) & 255, (c >> 8) & 255, c & 255), (x * 8, y * 8, x * 8 + 8, y * 8 + 8))
            if m.obj[y][x]:
                img.paste((255, 210, 74), (x * 8 + 2, y * 8 + 2, x * 8 + 6, y * 8 + 6))
    img.save(os.path.join(out, "crucible_map.png"))
    for fname in (SHEET8[1], SHEET16[1], CHARS16[1], CHARS32[1]):
        sheet = Image.open(os.path.join(IMAGES, fname))
        k = 6 if "8x8" in fname else 4
        bg = Image.new("RGBA", sheet.size, (40, 36, 56, 255))
        bg.alpha_composite(sheet)
        bg.resize((sheet.size[0] * k, sheet.size[1] * k), Image.NEAREST).save(os.path.join(out, fname))


def main():
    types = Types()
    s8, s16, s32 = Grid(8, 16), Grid(16, 8), Grid(32, 8)
    c16, c32 = Chars(16), Chars(32)
    m = build_map()
    g = grounds(types, s8)
    o = objects(types, s8, s16, s32, c16, c32)
    os.makedirs(IMAGES, exist_ok=True)
    s8.write(os.path.join(IMAGES, SHEET8[1]))
    s16.write(os.path.join(IMAGES, SHEET16[1]))
    s32.write(os.path.join(IMAGES, SHEET32[1]))
    c16.write(os.path.join(IMAGES, CHARS16[1]))
    c32.write(os.path.join(IMAGES, CHARS32[1]))
    write_xml(OUT_XML["grounds"], "GroundTypes", g,
              "Generated by tools/build_crucible.py: the Crucible's floors. Do not edit.")
    write_xml(OUT_XML["objects"], "Objects", o,
              "Generated by tools/build_crucible.py: the Crucible's champions, minions, scenery, "
              "portal, hearts, shots and pets. Do not edit.")
    save_map(m)
    types.save()
    known = {e.get("id") for e in g + o} | {None}
    used = {t for row in m.ground for t in row} | {t for row in m.obj for t in row if t}
    assert used <= known, used - known
    print("wrote %s (%dx%d), %d grounds, %d objects" % (OUT_MAP, W, H, len(g), len(o)))
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        preview(m, out)
        print("preview in", out)


if __name__ == "__main__":
    main()
