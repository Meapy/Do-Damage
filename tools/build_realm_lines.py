"""The realm's signature lines: each realm event's UT, its Realmforged item and the event's core.

    python tools/build_realm_lines.py [--preview <png>]

Every realm event has a line (Shared/resources/RealmLines.cs, which names them; keep the two in
step): its UT drops from the event or is forged at the Realmforge (the Divine Forge's tab) from the
event's core and Realmstone, and the UT is forged into its Realmforged item, untradeable
(<Realmforged/>), in one of two forms, each a power its class plays with (Player.Realmforged.cs).
Two lines are UTs that were already there (the Dirk of Cronus and Kageboshi): only their
Realmforged items are made here.

Writes:
- the 19 materials (Realmstone and each event's core), the 16 new UTs, the 18 Realmforged items,
  the Scroll of the Blight Mother's summons and the Defense System Turret's turrets into both
  copies of CustomItems.xml, between the BEGIN and END marks (replacing what's there). Each item's
  numbers start from its class's T8 (or T14 weapon) and are set in LINES below.
- the lines' own shots (tools/realm_line_art.py, SHOTS) as projectile objects after the turrets,
  and each item's projectiles their trails.
- `RealmLines8x8.png` and `RealmLines16x16.png` (client/src/kabam/rotmg/assets/custom/images,
  `realmLines8x8` and `realmLines16x16`, which tools/gen_rs_manifest.py registers for the Rust
  client): the materials drawn here (MATERIALS), then the UTs, the Realmforged items and the shots
  drawn by hand in tools/realm_line_art.py.

Type codes 0x8E00 to 0x8E5F are kept (the materials past the sixteenth from 0x8E50): characters store
items by type code, so never renumber them, and add lines, materials and shots at the end only.
Needs Pillow.
"""

import os
import re
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import realm_line_art as art  # noqa: E402
import rework_buff_auras  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "client", "src")
SERVER_XML = os.path.join(ROOT, "source", "Shared", "resources", "xml")
IMAGES = os.path.join(SRC, "kabam", "rotmg", "assets", "custom", "images")
OUT8 = os.path.join(IMAGES, "RealmLines8x8.png")
OUT16 = os.path.join(IMAGES, "RealmLines16x16.png")
ITEM_XMLS = [
    os.path.join(SERVER_XML, "custom", "CustomItems.xml"),
    os.path.join(SRC, "kabam", "rotmg", "assets", "custom", "xmls", "CustomItems.xml"),
]
SHEET8, SHEET16 = "realmLines8x8", "realmLines16x16"
COLS = 8
BEGIN = "<!-- BEGIN the realm's signature lines (tools/build_realm_lines.py) -->"
END = "<!-- END the realm's signature lines -->"

# ---- the materials ----

# each event's colours, dark to light (four)
PALETTES = {
    "stone": [(52, 40, 92), (104, 86, 176), (164, 150, 236), (236, 230, 255)],
    "cube": [(20, 56, 120), (40, 112, 210), (96, 200, 255), (210, 246, 255)],
    "eye": [(60, 24, 96), (128, 60, 190), (200, 140, 255), (250, 230, 255)],
    "crystal": [(30, 80, 110), (60, 160, 200), (159, 232, 255), (236, 252, 255)],
    "spectre": [(24, 72, 56), (52, 150, 110), (144, 255, 200), (230, 255, 240)],
    "sand": [(110, 72, 24), (184, 132, 52), (232, 192, 104), (255, 240, 196)],
    "shell": [(30, 90, 96), (60, 170, 160), (128, 224, 208), (230, 255, 248)],
    "bone": [(80, 60, 40), (176, 150, 116), (232, 224, 200), (255, 255, 244)],
    "jade": [(16, 80, 48), (40, 160, 96), (80, 224, 144), (210, 255, 226)],
    "dragon": [(96, 20, 16), (176, 52, 32), (224, 80, 48), (255, 196, 140)],
    "sentry": [(16, 72, 96), (32, 150, 180), (96, 240, 255), (220, 255, 255)],
    "honey": [(112, 64, 8), (200, 132, 16), (255, 200, 48), (255, 244, 180)],
    "coin": [(120, 80, 10), (200, 150, 30), (255, 208, 64), (255, 248, 200)],
    "star": [(40, 44, 96), (120, 130, 210), (255, 244, 192), (255, 255, 255)],
    "spore": [(56, 72, 16), (110, 150, 40), (154, 208, 64), (232, 250, 180)],
    "rime": [(48, 88, 128), (110, 170, 220), (184, 232, 255), (250, 255, 255)],
    "plague": [(40, 40, 60), (56, 130, 60), (150, 226, 80), (240, 255, 190)],
    "pumpkin": [(120, 46, 12), (206, 96, 20), (255, 160, 48), (255, 240, 170)],
    "titan": [(26, 38, 62), (50, 110, 180), (100, 206, 255), (236, 252, 255)],
}

# 8 by 8, a character a pixel: 1-4 the palette dark to light, . nothing
SHAPES = {
    "gem": ["...44...", "..4334..", ".433322.", "43332221", ".233221.", "..2221..", "...21...", "........"],
    "cube": ["..4444..", ".443333.", "44333322", "33332222", "32332221", "32222211", ".322211.", "..2111.."],
    "eye": ["........", "..3333..", ".344443.", "34412443", "34411443", ".344443.", "..3333..", "........"],
    "crystal": ["...4....", "..434...", "..4332..", ".43332..", ".43322..", ".33221..", "..3221..", "...11..."],
    "plank": ["........", "4444443.", "33333332", "3.3333.2", "22222221", "1.1111.1", "........", "........"],
    "scarab": ["..2..2..", "...33...", "..4433..", ".443332.", ".433322.", ".433322.", "..3322..", "...11..."],
    "shell": ["........", "..4343..", ".434343.", "43434343", "33333333", ".322223.", "..1111..", "........"],
    "ember": ["...4....", "...43...", "..443...", "..4433..", ".443332.", ".433322.", "..3221..", "...11..."],
    "sliver": [".....4..", "....43..", "...432..", "..4332..", ".4332...", ".332....", ".21.....", "........"],
    "scale": ["........", "..4444..", ".443334.", ".433332.", ".333322.", "..3222..", "...21...", "........"],
    "core": ["...33...", ".3.44.3.", "..4224..", "342..243", "342..243", "..4224..", ".3.22.3.", "...11..."],
    "comb": ["..3333..", ".344443.", "34233243", "34322343", "34233243", ".322223.", "..1111..", "........"],
    "coin": ["..3333..", ".344443.", "34422443", "34233243", "34322443", "34444443", ".322223.", "..1111.."],
    "star": ["...4....", "...4....", "..444...", "4443444.", ".43332..", "..3.32..", ".3...2..", "........"],
    "spore": ["..3..3..", ".3....3.", "...44...", "3.4334.3", "..4332..", "3..33..3", ".3....3.", "..2..2.."],
    "phial": ["..1111..", "...44...", "...32...", "..4..3..", ".4.4..3.", ".433332.", ".322222.", "..2222.."],
    "seed": ["...44...", "..4333..", ".433332.", ".4.33.2.", ".332233.", ".3.44.2.", "..3222..", "...21..."],
    "scute": ["...4....", "..434.4.", ".4332343", "43322332", ".3221321", "..22121.", "..1121..", "...11..."],
    "rime": ["...4....", ".4.4.4..", "..444...", "4444444.", "..444...", ".4.4.4..", "...4....", "........"],
}

MATERIALS = [
    ("Realmstone", "stone", "gem",
     "Stone from the realm itself, warm with the Mad God's lands. Every realm event leaves some. The Realmforge works it with an event's core into that event's signature items."),
    ("Cube Fragment", "cube", "cube", "A shard of the Cube God, still humming. The Realmforge makes the Dirk of Cronus from it."),
    ("Pentaract Iris", "eye", "eye", "An eye of the Pentaract, still watching. The Realmforge makes the Halo of the Watching Eyes from it."),
    ("Lost Crystal", "crystal", "crystal", "A crystal from the Lord of the Lost Lands. The Realmforge makes the Coat of the Lost Lands from it."),
    ("Spectral Plank", "spectre", "plank", "A plank of the Ghost Ship, cold to the touch. The Realmforge makes the Vile Spirit Cannon from it."),
    ("Sphinx Scarab", "sand", "scarab", "A gold scarab from the Grand Sphinx's riddles. The Realmforge makes the Wraps of the Sand Riddle from it."),
    ("Hermit Shell", "shell", "shell", "A piece of the Hermit God's shell. The Realmforge makes the Hermit's Pearl from it."),
    ("Shrine Ember", "bone", "ember", "An ember from the Skull Shrine's fires. The Realmforge makes the Censer of the Bonefields from it."),
    ("Jade Sliver", "jade", "sliver", "A sliver of the Jade Statue. The Realmforge makes Kageboshi from it."),
    ("Dragon Scale", "dragon", "scale", "A scale from the Dragon Head. The Realmforge makes the Dragonscale Wakizashi from it."),
    ("Sentry Core", "sentry", "core", "The core of the Avatar's defense system. The Realmforge makes the Defense System Turret from it."),
    ("Royal Honeycomb", "honey", "comb", "Honeycomb from the Killer Bee Nest's guardians. The Realmforge makes the Heart of the Hive from it."),
    ("Gilded Coin", "coin", "coin", "A coin the Gilded Thief stole and lost. The Realmforge makes the Pickpocket's Twinblades from it."),
    ("Starborn Fragment", "star", "star", "A fragment of the Starborn Colossus. The Realmforge makes the Starfallen Wings from it."),
    ("Blight Spore", "spore", "spore", "A spore of the Blight Mother. The Realmforge makes the Scroll of the Blight Mother from it."),
    ("Rime Crystal", "rime", "rime", "Frost from the Rime Herald's song. The Realmforge makes the Rimesong Lute from it."),
    ("Plague Phial", "plague", "phial", "A phial out of the Plague Doctor's bag. Don't open it. The Realmforge makes the Flask of the Last Cure from it."),
    ("Grinning Seed", "pumpkin", "seed", "A seed of the Possessed Pumpkin. It grins when you look away. The Realmforge makes the Jack-o'-Lantern Trap from it."),
    ("Kaiju Scute", "titan", "scute", "A plate off the Ancient Kaiju's back, still warm with its light. The Realmforge makes the Titan's Backplate from it."),
]
MATERIAL_DESC_END = " Use it to put it in your forge storage, which the Realmforge takes it from."

# ---- the lines ----
#
# For each line: its palette, its slot's source item (the class's top tier, whose XML the
# abilities start from), the UT (None for one that's already there)
# and the Realmforged item: changes to the source's XML, as (element, attribute or None, value),
# and its two forms: name, what it does, what awakening (rank III) adds.

# (tag, attr, value): set <tag attr=value> (the first such element), or its text when attr is None;
# ("equip", stat, amount) sets an ActivateOnEquip; ("drop", tag, None) removes an element;
# ("add-shot", id, object) adds a projectile like the first, of that id and object (one the server
# fires for the item's power: Player.Realmforged.cs, RealmShoot).
# A weapon is written whole from WEAPON below.

WEAPON = {
    # id: (slot, sprite source item, projectile object, speed, lifetime ms, min, max, shots, arc gap,
    #      rate, multi-hit, armour-piercing, equips [(stat, amount)], sound)
    "Realmforged Dirk of Cronus": (2, "Dirk of Cronus", "Realm Cube Shard", 180, 300, 55, 76, 3, 8, 1.0, False, False,
                                   [(27, 8)], "weapon/fire_dagger"),
    "Wraps of the Sand Riddle": (200, "Fists of the Eternal Master", "Realm Sand Crescent", 125, 360, 150, 215, 1, 0, 1.0,
                                 True, True, [(20, 5), (22, 5)], "weapon/fire_dagger"),
    "Realmforged Wraps of the Sand Riddle": (200, "Fists of the Eternal Master", "Realm Sand Crescent", 125, 400, 155, 225,
                                             1, 0, 1.0, True, True, [(20, 6), (22, 6)], "weapon/fire_dagger"),
    "Pickpocket's Twinblades": (36, "Eclipse Blades", "Realm Gilded Knife", 200, 275, 78, 110, 2, 6, 1.0, False, False,
                                [(22, 6), (28, 4)], "weapon/fire_dagger"),
    "Realmforged Pickpocket's Twinblades": (36, "Eclipse Blades", "Realm Gilded Knife", 200, 275, 85, 118, 2, 6, 1.0,
                                            True, False, [(22, 8), (28, 5)], "weapon/fire_dagger"),
}

LINES = [
    dict(event="Cube God", palette="cube", source="Dirk of Cronus", ut=None,
         ut_desc=None,
         forged="Realmforged Dirk of Cronus",
         forged_desc="The Dirk of Cronus, reforged in the realm's stone: three shots where it had one, further and faster.",
         forms=[("Cubic Split", "An enemy its shots kill bursts into 4 cubes, each striking an enemy within 2.5 tiles of it for 150, past defense.",
                 "6 cubes, within 3 tiles."),
                ("Tesseract", "Every 10th volley whose three shots strike one enemy folds: a second later that enemy takes most of the volley again, past defense.",
                 "Its shots fly half a tile further.")]),
    dict(event="Pentaract", palette="eye", source="Halo of the Archangel", ut="Halo of the Watching Eyes",
         ut_desc="Five eyes ring this halo, and none of them blinks. Its forcefield reaches further than any other's, if it turns a little less of each blow.",
         ut_set=[("Activate", "range", "7.5"), ("Activate", "amount", "12")],
         forged="Realmforged Halo of the Watching Eyes",
         forged_set=[("Activate", "range", "7"), ("Activate", "amount", "15"), ("MpCost", None, "105")],
         forged_desc="The Watching Eyes, reforged in the realm's stone. They see whoever strikes at those you shield.",
         forms=[("Five Eyes", "The first blow its forcefield turns from a player every 2 s flies back as an eye bolt at the nearest enemy, 200 past defense.",
                 "300."),
                ("All-Seeing", "Casting it Exposes the enemies within 6 tiles for 3 s; its forcefield turns 13% of each blow.",
                 "Exposed for 4 s.")]),
    dict(event="Lord of the Lost Lands", palette="crystal", source="Jacket of Bloodrut Nature", ut="Coat of the Lost Lands",
         ut_desc="Woven through with the Lost Lands' crystals. It guards your friends as much as it drives you on.",
         ut_set=[("Activate:BladeArts", "totalDamage", "900"), ("Activate:BladeArts", "look", "11"),
                 ("Activate:ConditionEffectAura", "duration", "4.5"), ("Activate:ConditionEffectSelf", "duration", "4.5"),
                 ("Activate:StatBoostSelf", "duration", "6"), ("add-aura", "21", "8:5:8")],
         forged="Realmforged Coat of the Lost Lands",
         forged_set=[("Activate:BladeArts", "impactDamage", "285"), ("Activate:BladeArts", "totalDamage", "900"),
                     ("Activate:BladeArts", "look", "11"),
                     ("Activate:ConditionEffectAura", "duration", "5"), ("Activate:ConditionEffectSelf", "duration", "5"),
                     ("Activate:StatBoostSelf", "duration", "7"), ("add-aura", "21", "6:5:8")],
         forged_desc="The Coat of the Lost Lands, reforged in the realm's stone. Its crystals answer when you're struck.",
         forms=[("Crystal Guard", "After Thousand Cuts, your next 3 hits taken within 6 s are halved.", "The next 5."),
                ("Crystal Wall", "Thousand Cuts raises crystals round you for 4 s: everyone within 3 tiles takes 15% less from every blow. No defense aura.",
                 "They stand for 6 s.")]),
    dict(event="Ghost Ship", palette="spectre", source="Fragment Cannon", ut="Vile Spirit Cannon",
         ut_desc="Cast from the Ghost Ship's own guns. Its ball passes through everything in its way.",
         ut_set=[("Projectile/MinDamage", None, "760"), ("Projectile/MaxDamage", None, "840"),
                 ("Projectile/ObjectId", None, "Realm Spectral Cannonball")],
         forged="Realmforged Vile Spirit Cannon",
         forged_set=[("Projectile/MinDamage", None, "800"), ("Projectile/MaxDamage", None, "880"),
                     ("Projectile/ObjectId", None, "Realm Spectral Cannonball"),
                     ("add-shot", "1", "Realm Ghost Crew Cannonball")],
         forged_desc="The Vile Spirit Cannon, reforged in the realm's stone. Its dead crew still mans it.",
         forms=[("Haunted Wake", "The ball's way is haunted for 2 s: 30 every half second to the enemies in it, past defense.",
                 "For 3 s."),
                ("Ghost Crew", "Every third shot, a spectral gunner beside you fires a second ball for half as much; its own ball does 760-840.",
                 "The gunner's ball Slows for 1 s.")]),
    dict(event="Grand Sphinx", palette="sand", source="Fists of the Eternal Master", ut="Wraps of the Sand Riddle",
         ut_desc="Wrapped in the Sphinx's riddles, written in sand. Its punches find the gaps in any armour.",
         forged="Realmforged Wraps of the Sand Riddle",
         forged_desc="The Wraps of the Sand Riddle, reforged in the realm's stone. The riddle is answered with your fists.",
         forms=[("Riddle of the Sands", "Its punches pierce armour, and a Chi builds every second punch instead of every third.",
                 "A Flow of all five Chi also makes you Speedy for 3 s."),
                ("Lion's Pounce", "Its punches don't pierce armour, but do 40% more to enemies under a quarter of their health.",
                 "A kill made that way gives a Chi back.")]),
    dict(event="Hermit God", palette="shell", source="Pearl of Total Chaos", ut="Hermit's Pearl",
         ut_desc="Grown inside the Hermit God's shell. Two great pearls, each a wide pool of tide.",
         ut_set=[("Activate", "pearls", "2"), ("Activate", "impactDamage", "500"), ("Activate", "totalDamage", "800"),
                 ("Activate", "pulseDamage", "160"), ("Activate", "radius", "4"), ("Activate", "amount", "250")],
         forged="Realmforged Hermit's Pearl",
         forged_set=[("Activate", "pearls", "3"), ("Activate", "impactDamage", "400"), ("Activate", "totalDamage", "640"),
                     ("Activate", "pulseDamage", "128"), ("Activate", "radius", "3.75"), ("Activate", "amount", "260")],
         forged_desc="The Hermit's Pearl, reforged in the realm's stone. Its tide guards and gathers.",
         forms=[("Shell Ward", "Players in a pearl's pool take 10% less from every blow.", "15%."),
                ("Tide Pull", "Its pools draw the small enemies round them to their middle over a second; pulses a little weaker.",
                 "Pools 4.5 tiles wide.")]),
    dict(event="Skull Shrine", palette="bone", source="Censer of the Last Rite", ut="Censer of the Bonefields",
         ut_desc="Its smoke smells of the Skull Shrine's pyres. Its wards are thin, but burst hard when they break.",
         ut_set=[("Activate", "amount", "120"), ("Activate", "totalDamage", "500"), ("Activate", "radius", "3.5")],
         forged="Realmforged Censer of the Bonefields",
         forged_set=[("Activate", "amount", "160"), ("Activate", "totalDamage", "440")],
         forged_desc="The Censer of the Bonefields, reforged in the realm's stone. The dead pay their toll to it.",
         forms=[("Bone Toll", "Each enemy killed within its reach while its wards hold gives them 20 back, up to 100 a cast.",
                 "30, up to 150."),
                ("Skullbrand", "When a ward it raised breaks, the enemies within 3 tiles are Cursed for 3 s, once every 8 s; wards of 150.",
                 "Cursed for 4 s.")]),
    dict(event="Garnet and Jade Statues", palette="jade", source="Kageboshi", ut=None,
         forged="Realmforged Kageboshi",
         forged_set=[("Projectile/MinDamage", None, "1075"), ("Projectile/MaxDamage", None, "1175"),
                     ("Projectile/ObjectId", None, "Realm Garnet and Jade Star"), ("add-shot", "1", "Realm Jade Echo Star")],
         forged_desc="Kageboshi, reforged in the realm's stone and the statues' jade.",
         forms=[("Jade Echo", "0.4 s after each star, a jade echo flies the same way for 20% of it.", "30%."),
                ("Garnet and Jade", "Its stars take turns: garnet strikes again for a quarter more without slowing; jade Slows for 3 s and Exposes for 2 s.",
                 "Jade also holds small enemies still for 1 s.")]),
    dict(event="Dragon Head", palette="dragon", source="Paragon Wakizashi", ut="Dragonscale Wakizashi",
         ut_desc="Forged from the Dragon Head's scales. Four heavy blades where others throw five.",
         ut_set=[("Activate", "numShots", "4"), ("Projectile/MinDamage", None, "600"), ("Projectile/MaxDamage", None, "660"),
                 ("Projectile/ObjectId", None, "Realm Dragonscale Blade")],
         forged="Realmforged Dragonscale Wakizashi",
         forged_set=[("Projectile/MinDamage", None, "520"), ("Projectile/MaxDamage", None, "580"),
                     ("Projectile/ObjectId", None, "Realm Dragonscale Blade")],
         forged_desc="The Dragonscale Wakizashi, reforged in the realm's stone. The dragon's scales and breath are yours.",
         forms=[("Scales", "Each blade that hits gives you 2 defense for 4 s, up to 10.", "3, up to 15."),
                ("Dragon's Breath", "Blades that hit burn for 15% of their damage over 2 s; blades of 490-550.", "20%.")]),
    dict(event="Avatar of the Forgotten King", palette="sentry", source="Skystorm Turret", ut="Defense System Turret",
         ut_desc="A blueprint stolen from the Avatar's defense system: a sturdier turret, firing three bolts at a time.",
         ut_set=[("Activate", "objectId", "Defense System Sentry"), ("Activate", "allyShots", "3"), ("Activate", "allyMs", "700"),
                 ("Activate", "allyDamage", "110"), ("Activate", "hp", "1500"), ("Activate", "totalDamage", "900")],
         forged="Realmforged Defense System Turret",
         forged_set=[("Activate", "objectId", "Realmforged Defense System Sentry"), ("Activate", "allyShots", "3"),
                     ("Activate", "allyMs", "700"), ("Activate", "allyDamage", "120"), ("Activate", "hp", "1500"),
                     ("Activate", "totalDamage", "1100")],
         forged_desc="The Defense System Turret, reforged in the realm's stone. The Avatar's defenses now defend you.",
         forms=[("Shield Generator", "Players within 3 tiles of its turret take 10% less from every blow.", "15%."),
                ("Overclock", "Its turret stands 10 s with 1,000 health, but fires twice as fast and ends in a blast of 1,400.",
                 "It blasts a second time.")]),
    dict(event="Killer Bee Nest", palette="honey", source="Heart of the Fountains", ut="Heart of the Hive",
         ut_desc="The hive's royal jelly flows through it. Its burst heals far more than it harms.",
         ut_set=[("Activate", "impactDamage", "560"), ("Activate", "totalDamage", "400"), ("Activate", "amount", "480")],
         forged="Realmforged Heart of the Hive",
         forged_set=[("Activate", "impactDamage", "560"), ("Activate", "totalDamage", "400"), ("Activate", "amount", "420")],
         forged_desc="The Heart of the Hive, reforged in the realm's stone. The hive answers its Monk.",
         forms=[("Swarm", "The burst leaves 2 bees for 4 s, each stinging the nearest enemy for 20 a second, past defense.",
                 "3 bees."),
                ("Royal Jelly", "Its heal doubles on players under half health and clears Sick, Bleeding and Weak; heal of 380.",
                 "A Chi back for each player it doubles on, up to 2.")]),
    dict(event="Gilded Thief", palette="coin", source="Eclipse Blades", ut="Pickpocket's Twinblades",
         ut_desc="The Gilded Thief's own, quick and light. Two blades at a time, reaching a little further.",
         forged="Realmforged Pickpocket's Twinblades",
         forged_desc="The Pickpocket's Twinblades, reforged in the realm's stone. They steal more than gold.",
         forms=[("Sleight of Hand", "A hit on an enemy you haven't hit in the last 3 s does double.", "2 s."),
                ("Gilded Greed", "Every 30 hits on one enemy, its stolen coins burst for 150 past defense and you're Speedy for 2 s.",
                 "Speedy for 4 s.")]),
    dict(event="Starborn Colossus", palette="star", source="Wings of the Apex", ut="Starfallen Wings",
         ut_desc="Feathers of starlight that fell from the Colossus. More lances, each a little lighter.",
         ut_set=[("Activate", "blades", "8"), ("Activate", "lanceDamage", "220"), ("Activate", "impactDamage", "400"),
                 ("Activate", "guardPercent", "50")],
         forged="Realmforged Starfallen Wings",
         forged_set=[("Activate", "blades", "6"), ("Activate", "lanceDamage", "270"), ("Activate", "impactDamage", "520"),
                     ("Activate", "guardPercent", "55")],
         forged_desc="The Starfallen Wings, reforged in the realm's stone. The night sky folds with them.",
         forms=[("Starfall", "The first two of its lances that strike call a star down a second later, 100 within 1.5 tiles.",
                 "The first three."),
                ("Long Night", "The wings stay folded a second longer and every blow they catch counts twice; guard of 50%.",
                 "Guard of 55%.")]),
    dict(event="Blight Mother", palette="spore", source="Scroll of the Mad God", ut="Scroll of the Blight Mother",
         ut_desc="Binds the Blight Mother herself to your will, for a while. Her spores pierce armour.",
         ut_set=[("Activate", "objectId", "Blight Mother Ally"), ("Activate", "allyDamage", "80")],
         forged="Realmforged Scroll of the Blight Mother",
         forged_set=[("Activate", "objectId", "Blight Mother Ally Forged"), ("Activate", "allyDamage", "85")],
         forged_desc="The Scroll of the Blight Mother, reforged in the realm's stone. Her blight spreads.",
         forms=[("Sporelings", "An enemy her shots kill rises as a Sporeling for 4 s, biting the nearest enemy for 100 a second; 3 at most.",
                 "5 at most."),
                ("Blighted Bond", "Her shots poison for 60 over 2 s, stacking 3 times; her shots of 75.", "5 times.")]),
    dict(event="Rime Herald", palette="rime", source="Nether Lute", ut="Rimesong Lute",
         ut_desc="Strung with the Rime Herald's frost. Its song carries further than any other lute's.",
         ut_set=[("Activate", "duration", "7.5"), ("Activate", "range", "9"), ("Activate", "pulseDamage", "160"),
                 ("Activate", "noteDamage", "400"), ("Activate", "impactDamage", "950"), ("Activate", "amount", "220")],
         forged="Realmforged Rimesong Lute",
         forged_set=[("Activate", "duration", "8.25"), ("Activate", "range", "9"), ("Activate", "pulseDamage", "175"),
                     ("Activate", "noteDamage", "430"), ("Activate", "impactDamage", "1050"), ("Activate", "amount", "220")],
         forged_desc="The Rimesong Lute, reforged in the realm's stone. Its song is cold and clear.",
         forms=[("Barrow Chill", "The players its song Inspires also get 5 defense.", "8 defense."),
                ("Frozen Refrain", "Every third song frees the players in range of Slowed, Paralyzed, Stunned and Dazed and makes them Speedy for 2 s.",
                 "Every second song.")]),
    dict(event="Plague Doctor", palette="plague", source="Grimhydra Poison", ut="Flask of the Last Cure",
         ut_desc="The Plague Doctor swore by it. It bursts harder than any other poison and lingers less.",
         ut_set=[("Activate", "impactDamage", "1000"), ("Activate", "totalDamage", "2150"), ("Activate", "radius", "6.5"),
                 ("Activate", "color", "0xFF96E250")],
         forged="Realmforged Flask of the Last Cure",
         forged_set=[("Activate", "impactDamage", "800"), ("Activate", "totalDamage", "2600"), ("Activate", "radius", "7.5"),
                     ("Activate", "color", "0xFF96E250")],
         forged_desc="The Flask of the Last Cure, reforged in the realm's stone. The Doctor is in.",
         forms=[("Side Effects", "The enemies it lands on are Slowed for 2 s, then Exposed for 2 s.",
                 "Then Cursed for 2 s."),
                ("Bedside Manner", "Where it lands, a pool of cure stays for 4 s: players within 3 tiles of its middle get 40 health every half second.",
                 "It stays for 6 s.")]),
    dict(event="Possessed Pumpkin", palette="pumpkin", source="Mantlecrusher Trap", ut="Jack-o'-Lantern Trap",
         ut_desc="Carved with care and left out in the dark. It lands quickly and goes off with a bang.",
         ut_set=[("Activate", "totalDamage", "750"), ("Activate", "radius", "6.5"), ("Activate", "condDuration", "5"),
                 ("Activate", "throwTime", "0.8")],
         forged="Realmforged Jack-o'-Lantern Trap",
         forged_set=[("Activate", "totalDamage", "700"), ("Activate", "radius", "7.5"), ("Activate", "condDuration", "6"),
                     ("Activate", "throwTime", "0.8")],
         forged_desc="The Jack-o'-Lantern Trap, reforged in the realm's stone. Its grin is wider now.",
         forms=[("Trick", "A second after it springs, its face lights up where it stood and it bursts again for 300, past defense.",
                 "And a third time."),
                ("Treat", "For each enemy it catches, up to 5, a sweet flies to every player within 8 tiles: 20 health and 5 mana each.",
                 "Up to 8 enemies.")]),
    dict(event="Ancient Kaiju", palette="titan", source="Shield of Belligerence", ut="Titan's Backplate",
         ut_desc="One plate from the Ancient Kaiju's back, and it takes both arms to lift. Four heavy waves, flung further than any other shield's.",
         ut_set=[("NumProjectiles", None, "4"), ("Projectile/MinDamage", None, "470"), ("Projectile/MaxDamage", None, "540"),
                 ("Projectile/LifetimeMS", None, "260"), ("Projectile/ObjectId", None, "Realm Titan Wave")],
         forged="Realmforged Titan's Backplate",
         forged_set=[("Projectile/MinDamage", None, "335"), ("Projectile/MaxDamage", None, "390"),
                     ("Projectile/LifetimeMS", None, "240"), ("Projectile/ObjectId", None, "Realm Titan Wave"),
                     ("Activate:ConditionEffectSelf", "duration", "3")],
         forged_desc="The Titan's Backplate, reforged in the realm's stone. Light climbs its plates again.",
         forms=[("Atomic Breath", "Every third bash, light climbs its plates and looses a beam the way you bash: 900 to every enemy within 10 tiles along it, past defense.",
                 "1,300."),
                ("Aftershock", "The ground breaks round you after each bash: 150 to the enemies within 3.5 tiles, then again within 5.5, Slowing them for 2 s.",
                 "A third shock, within 7.5.")]),
]

# the summons and turrets the scroll and the blueprint bring: id, damage, armour-piercing
SUMMONS = [("Blight Mother Ally Summon", 80), ("Blight Mother Ally Forged Summon", 85),
           ("Blight Mother Ally Forged Bond Summon", 75)]
SENTRIES = [("Defense System Sentry", 110), ("Realmforged Defense System Sentry", 120)]

CODE_MATERIALS, CODE_UT, CODE_FORGED, CODE_OBJECTS, CODE_MORE = 0x8E00, 0x8E10, 0x8E20, 0x8E40, 0x8E50
FAME_UT, FAME_FORGED = 5, 6


def esc(text):
    return text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace('"', "&quot;")


def server_items():
    found = {}
    for dirpath, _, files in os.walk(SERVER_XML):
        for f in files:
            if not f.endswith(".xml"):
                continue
            try:
                tree = ET.parse(os.path.join(dirpath, f))
            except ET.ParseError:
                continue
            for o in tree.getroot().iter("Object"):
                found.setdefault(o.get("id"), o)
    return found


def material_cell(palette, shape):
    img = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    colours = {str(i + 1): c for i, c in enumerate(PALETTES[palette])}
    for y, row in enumerate(SHAPES[shape]):
        assert len(row) == 8, (shape, row)
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), colours[ch] + (255,))
    return img


def draw(items):
    """Both sheets, and each item's sheet and index in them."""
    cells8, cells16, at = [], [], {}

    def put(name, img):
        cells = cells8 if img.width == 8 else cells16
        at[name] = (SHEET8 if img.width == 8 else SHEET16, len(cells))
        cells.append(img)

    for name, palette, shape, _ in MATERIALS:
        put(name, material_cell(palette, shape))
    for line in LINES:
        if line["ut"]:
            put(line["ut"], art.item(line["ut"]))
        put(line["forged"], art.item(line["forged"]))
    for name in art.SHOTS:
        put(name, art.shot(name))

    def sheet(cells, size):
        rows = max(1, (len(cells) + COLS - 1) // COLS)
        img = Image.new("RGBA", (COLS * size, rows * size), (0, 0, 0, 0))
        for n, c in enumerate(cells):
            img.paste(c, ((n % COLS) * size, (n // COLS) * size))
        return img

    return sheet(cells8, 8), sheet(cells16, 16), at


def element_lines(el, depth):
    pad = "\t" * depth
    attrs = "".join(f' {k}="{esc(v)}"' for k, v in el.attrib.items())
    text = (el.text or "").strip()
    if len(el) == 0:
        return [f"{pad}<{el.tag}{attrs}>{esc(text)}</{el.tag}>" if text else f"{pad}<{el.tag}{attrs}/>"]
    lines = [f"{pad}<{el.tag}{attrs}>"]
    for child in el:
        lines += element_lines(child, depth + 1)
    return lines + [f"{pad}</{el.tag}>"]


KEEP = {"Sound", "Activate", "ActivateOnEquip", "Usable", "MpCost", "MpEndCost", "Cooldown", "Projectile",
        "MultiPhase", "ExtraTooltipData", "OldSound", "ConditionEffect", "NumProjectiles", "ArcGap"}


def ability(src, sets, bump):
    """The source's XML that carries over, with `sets` applied; `bump` adds 1 to every equip stat."""
    kept = [ET.fromstring(ET.tostring(c)) for c in src if c.tag in KEEP]
    seen_cooldown = False
    out = []
    for c in kept:
        if c.tag == "Cooldown":
            if seen_cooldown:
                continue
            seen_cooldown = True
        if c.tag == "ActivateOnEquip" and bump:
            c.set("amount", str(int(c.get("amount")) + 1))
        out.append(c)
    for tag, attr, value in sets:
        if tag == "add-shot":
            shot = ET.fromstring(ET.tostring(next(c for c in out if c.tag == "Projectile")))
            shot.set("id", attr)
            shot.find("ObjectId").text = value
            out.insert(max(i for i, c in enumerate(out) if c.tag == "Projectile") + 1, shot)
            continue
        if tag == "add-aura":
            amount, duration, rng = value.split(":")
            a = ET.Element("Activate", {"stat": attr, "amount": amount, "duration": duration, "range": rng})
            a.text = "StatBoostAura"
            out.append(a)
            continue
        if ":" in tag:
            name, kind = tag.split(":")
            target = next(c for c in out if c.tag == name and (c.text or "").strip() == kind)
        elif "/" in tag:
            parent, child = tag.split("/")
            target = next(c for c in out if c.tag == parent).find(child)
        else:
            target = next(c for c in out if c.tag == tag)
        if attr is None:
            target.text = value
        else:
            target.set(attr, value)
    return out


def weapon(name):
    slot, _, shot, speed, life, lo, hi, shots, gap, rate, multi, ap, equips, sound = WEAPON[name]
    out = [ET.Element("RateOfFire"), ET.Element("Sound")]
    out[0].text, out[1].text = str(rate), sound
    if shots > 1:
        n, g = ET.Element("NumProjectiles"), ET.Element("ArcGap")
        n.text, g.text = str(shots), str(gap)
        out += [n, g]
    p = ET.Element("Projectile")
    for tag, value in (("ObjectId", shot), ("Speed", speed), ("MinDamage", lo), ("MaxDamage", hi), ("LifetimeMS", life)):
        ET.SubElement(p, tag).text = str(value)
    if multi:
        ET.SubElement(p, "MultiHit")
    if ap:
        ET.SubElement(p, "ArmorPiercing")
    out.append(p)
    for stat, amount in equips:
        e = ET.Element("ActivateOnEquip", {"stat": str(stat), "amount": str(amount)})
        e.text = "IncrementStat"
        out.append(e)
    return slot, out


def trails(body):
    """Each of the lines' own shots its particle trail."""
    for el in body:
        for p in ([el] if el.tag == "Projectile" else []):
            shot = art.SHOTS.get(p.findtext("ObjectId"))
            if not shot:
                continue
            # the shot's own trail, in place of a plain one the source had
            t = p.find("ParticleTrail")
            if t is None:
                t = ET.SubElement(p, "ParticleTrail")
            colour, intensity, ms = shot[2]
            t.attrib.update({"intensity": str(intensity), "lifetimeMS": str(ms)})
            t.text = f"0x{colour:06X}"
    return body


def shot_lines(code, name, at):
    sheet, index = at[name]
    _, spin, _ = art.SHOTS[name]
    return [
        f'\t<Object type="0x{code:04x}" id="{esc(name)}">',
        "\t\t<Class>Projectile</Class>",
        "\t\t<Texture>",
        f"\t\t\t<File>{sheet}</File>",
        f"\t\t\t<Index>0x{index:02x}</Index>",
        "\t\t</Texture>",
        f"\t\t<Rotation>{spin}</Rotation>" if spin else "\t\t<AngleCorrection>1</AngleCorrection>",
        "\t</Object>",
    ]


def item_lines(code, name, at, slot, desc, body, extra):
    sheet, index = at[name]
    lines = [
        f'\t<Object type="0x{code:04x}" id="{esc(name)}">',
        "\t\t<Class>Equipment</Class>",
        "\t\t<Item/>",
        "\t\t<Texture>",
        f"\t\t\t<File>{sheet}</File>",
        f"\t\t\t<Index>0x{index:02x}</Index>",
        "\t\t</Texture>",
        f"\t\t<SlotType>{slot}</SlotType>",
        f"\t\t<Description>{esc(desc)}</Description>",
    ]
    lines += extra
    for el in trails(body):
        lines += element_lines(el, 2)
    return lines + ["\t</Object>"]


def material_code(n):
    """The sixteen first materials fill 0x8E00 to 0x8E0F; the ones after are at 0x8E50."""
    return CODE_MATERIALS + n if n < 0x10 else CODE_MORE + n - 0x10


def block(items, at):
    out = ["\t" + BEGIN]
    for n, (name, _, _, desc) in enumerate(MATERIALS):
        sheet, index = at[name]
        out += [
            f'\t<Object type="0x{material_code(n):04x}" id="{esc(name)}">',
            "\t\t<Class>Equipment</Class>",
            "\t\t<Item/>",
            "\t\t<Texture>",
            f"\t\t\t<File>{sheet}</File>",
            f"\t\t\t<Index>0x{index:02x}</Index>",
            "\t\t</Texture>",
            "\t\t<SlotType>10</SlotType>",
            f"\t\t<Description>{esc(desc + MATERIAL_DESC_END)}</Description>",
            "\t\t<Sound>use_potion</Sound>",
            "\t\t<Consumable/>",
            "\t\t<RealmMaterial/>",
            "\t\t<BagType>4</BagType>",
            "\t</Object>",
        ]
    ut_n = 0
    for n, line in enumerate(LINES):
        src = items[line["source"]]
        core = MATERIALS[1 + n][0]
        mark = f'\t\t<RealmLine event="{esc(line["event"])}" core="{esc(core)}" ut="{esc(line["ut"] or line["source"])}" forged="{esc(line["forged"])}"/>'
        if line["ut"]:
            if line["ut"] in WEAPON:
                slot, body = weapon(line["ut"])
            else:
                slot, body = int(src.findtext("SlotType")), ability(src, line.get("ut_set", []), False)
            out += item_lines(CODE_UT + ut_n, line["ut"], at, slot, line["ut_desc"], body,
                              [mark, "\t\t<BagType>6</BagType>", f"\t\t<FameBonus>{FAME_UT}</FameBonus>", "\t\t<Soulbound/>"])
            ut_n += 1
        if line["forged"] in WEAPON:
            slot, body = weapon(line["forged"])
        else:
            slot, body = int(src.findtext("SlotType")), ability(src, line.get("forged_set", []), True)
        forms = [f'\t\t<RealmForm name="{esc(f)}" awakened="{esc(a)}">{esc(d)}</RealmForm>' for f, d, a in line["forms"]]
        out += item_lines(CODE_FORGED + n, line["forged"], at, slot,
                          line["forged_desc"], body,
                          [mark, "\t\t<Realmforged/>"] + forms
                          + ["\t\t<BagType>6</BagType>", f"\t\t<FameBonus>{FAME_FORGED}</FameBonus>", "\t\t<Soulbound/>"])
    assert CODE_UT + ut_n <= CODE_FORGED, "the UTs' type codes run into the Realmforged items'"
    code = CODE_OBJECTS
    blight = items["Blight Mother"]
    for name, dmg in SUMMONS:
        out += [
            f'\t<Object type="0x{code:04x}" id="{esc(name)}">',
            "\t\t<Class>Character</Class>",
            "\t\t<AnimatedTexture>",
            f"\t\t\t<File>{blight.findtext('AnimatedTexture/File')}</File>",
            f"\t\t\t<Index>{blight.findtext('AnimatedTexture/Index')}</Index>",
            "\t\t</AnimatedTexture>",
            "\t\t<Size>90</Size>",
            '\t\t<Projectile id="0">',
            "\t\t\t<ObjectId>Realm Blight Spore</ObjectId>",
            "\t\t\t<Speed>90</Speed>",
            f"\t\t\t<Damage>{dmg}</Damage>",
            "\t\t\t<LifetimeMS>1100</LifetimeMS>",
            "\t\t\t<ArmorPiercing/>",
            '\t\t\t<ParticleTrail intensity="0.5" lifetimeMS="400">0x9AD040</ParticleTrail>',
            "\t\t</Projectile>",
            "\t\t<NoMiniMap/>",
            "\t</Object>",
        ]
        code += 1
    tower = items["Tower9"]
    for name, dmg in SENTRIES:
        out += [
            f'\t<Object type="0x{code:04x}" id="{esc(name)}">',
            "\t\t<Class>Character</Class>",
            "\t\t<Texture>",
            f"\t\t\t<File>{tower.findtext('Texture/File')}</File>",
            f"\t\t\t<Index>{tower.findtext('Texture/Index')}</Index>",
            "\t\t</Texture>",
            "\t\t<Size>80</Size>",
            f"\t\t<TurretHead>{tower.findtext('TurretHead')}</TurretHead>",
            '\t\t<Projectile id="0">',
            "\t\t\t<ObjectId>Realm Sentry Bolt</ObjectId>",
            f"\t\t\t<Speed>{tower.findtext('Projectile/Speed')}</Speed>",
            f"\t\t\t<Damage>{dmg}</Damage>",
            f"\t\t\t<LifetimeMS>{tower.findtext('Projectile/LifetimeMS')}</LifetimeMS>",
            "\t\t\t<MultiHit/>",
            '\t\t\t<ParticleTrail intensity="0.5" lifetimeMS="250">0x60F0FF</ParticleTrail>',
            "\t\t</Projectile>",
            "\t\t<NoMiniMap/>",
            "\t</Object>",
        ]
        code += 1
    for name in art.SHOTS:
        out += shot_lines(code, name, at)
        code += 1
    assert code <= CODE_OBJECTS + 0x10, "the lines' type codes run past 0x8E4F"
    return out + ["\t" + END]


def write_xml(path, lines):
    raw = open(path, "rb").read().decode("utf-8")
    nl = "\r\n" if "\r\n" in raw else "\n"
    text = raw.replace("\r\n", "\n")
    body = "\n".join(lines) + "\n"
    pattern = re.compile(r"\t" + re.escape(BEGIN) + r".*?" + re.escape(END) + r"\n", re.S)
    if pattern.search(text):
        text = pattern.sub(lambda _: body, text)
    else:
        end = text.rindex("</Objects>")
        text = text[:end] + body + text[end:]
    open(path, "wb").write(text.replace("\n", nl).encode("utf-8"))


def main():
    items = server_items()
    img8, img16, at = draw(items)
    img8.save(OUT8)
    img16.save(OUT16)
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        w = max(img8.width * 12, img16.width * 6)
        prev = Image.new("RGBA", (w, img8.height * 12 + img16.height * 6 + 12), (40, 36, 48, 255))
        prev.alpha_composite(img8.resize((img8.width * 12, img8.height * 12), Image.NEAREST), (0, 0))
        big = img16.resize((img16.width * 6, img16.height * 6), Image.NEAREST)
        prev.alpha_composite(big, (0, img8.height * 12 + 12))
        prev.save(out)
    lines = block(items, at)
    for path in ITEM_XMLS:
        write_xml(path, lines)
        rework_buff_auras.rework_file(path)
    ut = sum(1 for l in LINES if l["ut"])
    print(f"{len(MATERIALS)} materials, {ut} UTs, {len(LINES)} Realmforged items, "
          f"{len(SUMMONS) + len(SENTRIES)} summons and turrets, {len(art.SHOTS)} shots")


if __name__ == "__main__":
    main()
