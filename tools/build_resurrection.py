"""Builds the boss resurrection: the Necromantic Relic, the remains Elder bosses leave, their
Empowered forms and the souls that come with them.

    python tools/build_resurrection.py [--sounds] [--preview <png>] [--shots]

When an Elder dungeon's boss dies it leaves its remains, circled by escaping souls
(core/resurrection/BossResurrection.cs). The souls call out, by name, whoever nearby carries a
Necromantic Relic (an Ethereal drop of the same bosses). Used beside the remains, the relic raises
the boss again in its Empowered form: the same fight, bigger, harder, faster, with the souls' own
attacks on top and better loot.

Writes, from the game's data:
- `Resurrection8x8.png` and `Resurrection16x16.png` (client/src/kabam/rotmg/assets/custom/images,
  `resurrection8x8` and `resurrection16x16`, which tools/gen_rs_manifest.py registers): the relic,
  the soul bolt, a wisp, the ritual's soul and the Wailing Soul.
- `Resurrection.xml`, in source/Shared/resources/xml/custom and the client's custom/xmls: the relic,
  the soul bolt, the ritual's soul, the Wailing Soul, and for each boss in BOSSES its remains (its
  own art, lying down, `<Corpse/>`, with the `Souls` effect) and its Empowered form (a copy of the
  boss, a fifth bigger, with the soul bolt as projectile SOUL_BOLT and the souls around it).
- `source/Shared/resources/data/resurrection.json`: what the server needs per boss: its remains,
  its Empowered form, its name as the souls say it, the soul bolt's damage (from the boss's own
  shots) and the Empowered form's loot (the boss's own drops, from tools/wiki_data.py, at better
  chances).
- the Necromantic weapons' own shots (SHOTS), drawn into the sheet's cells SHOT_FIRST on; with
  `--shots` only these, into the files as they are.
- with `--sounds`, the ritual's chant and blast (source/Shared/resources/web/sfx/monster/
  necromantic_chant.mp3 and necromantic_blast.mp3), synthesised here and encoded with ffmpeg.

Type codes 0x8C00 to 0x8CFF are kept stable in tools/resurrection/types.json: characters store
items by type code, so never renumber them. Needs Pillow.
"""
import argparse
import copy
import json
import math
import os
import random
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import wave
import xml.etree.ElementTree as ET

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools"))
import rework_buff_auras  # noqa: E402
import wiki_data  # noqa: E402

XML_DIR = os.path.join(ROOT, "source", "Shared", "resources", "xml")
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom")
SHEET8 = os.path.join(ASSETS, "images", "Resurrection8x8.png")
SHEET16 = os.path.join(ASSETS, "images", "Resurrection16x16.png")
OUTPUTS = [os.path.join(XML_DIR, "custom", "Resurrection.xml"), os.path.join(ASSETS, "xmls", "Resurrection.xml")]
CONFIG = os.path.join(ROOT, "source", "Shared", "resources", "data", "resurrection.json")
SFX = os.path.join(ROOT, "source", "Shared", "resources", "web", "sfx", "monster")
TYPES = os.path.join(ROOT, "tools", "resurrection", "types.json")
TYPE_RANGE = (0x8C00, 0x8D00)

# the dungeon's own boss, where it isn't the one raised: it leaves the same remains
FALLEN = {"Elder NM Green Dragon God": "Elder LOD Limoz the Veridian Dragon",
          "Elder NM Blue Dragon God": "Elder LOD Nikao the Azure Dragon",
          "Elder NM Red Dragon God": "Elder LOD Pyyr the Crimson Dragon",
          "Elder NM Black Dragon God": "Elder LOD Feargus the Obsidian Dragon",
          "Elder lod Ivory Wyvern": "Elder Ivory Wyvern"}
RELIC = "Necromantic Relic"
SOUL_BOLT = "Necromantic Soul Bolt"
RITUAL_SOUL = "Necromantic Ritual Soul"
WAILING_SOUL = "Wailing Soul"
# the projectile id the Empowered forms fire their soul bolts with (BossResurrection.SoulBolt)
SOUL_BOLT_ID = 90
# every soul shot (the bolt, the fast bolt, the orb and the shard) silences for this many seconds
SOUL_QUIET = 1
# the first id of an Empowered form's signature shots (EmpoweredSignatures.cs, SignatureShot)
SIGNATURE_SHOT_ID = 100
# the raid bosses' and the Trench's signature shots: (the shot's art, speed, damage as a share of
# the soul bolt's, size, lifetime in ms, condition effects (name, seconds)), ids from SIGNATURE_SHOT_ID
SIGNATURE_SHOTS = {
    "Elder shtrs Bridge Sentinel": [("Small White Shuriken", 100, 0.7, 90, 1500, [("Slowed", 1)]),
                                    ("White Bullet", 45, 1.1, 110, 3500, [])],
    "Elder shtrs Twilight Archmage": [("Large Blue Shuriken", 70, 0.8, 100, 2200, []),
                                      ("Ball Of Hurt", 35, 1.2, 120, 3200, [])],
    "Elder shtrs The Forgotten King": [("White Bullet", 60, 1.0, 100, 4200, []),
                                       ("Fire Bullet", 50, 0.9, 100, 3000, [])],
    "Elder LH Marble Colossus": [("Colossal Rock", 70, 0.8, 100, 1800, []),
                                 ("Colossal Wheel", 55, 1.0, 110, 3000, [])],
    "Elder LH Malus 2": [("Cultist Lightning Shot", 90, 0.8, 100, 2000, []),
                         ("Cultist Fire Shot", 45, 1.1, 120, 3500, [("Armor Broken", 2)])],
    "Elder LH Void Entity": [("Void Bullet", 70, 0.8, 100, 2600, [("Darkness", 1.5)]),
                             ("Void Ring", 40, 1.1, 120, 3500, [])],
    "Elder Tomb Defender": [("Silver Shield", 65, 0.9, 100, 2200, []),
                            ("Fire Boomerang", 55, 1.0, 110, 2600, [("Armor Broken", 2)])],
    "Elder Tomb Support": [("Ice Magic", 80, 0.7, 100, 2200, [("Slowed", 1.5)]),
                           ("Purple Boomerang", 40, 0.9, 110, 3000, [])],
    "Elder Tomb Attacker": [("Fireball", 60, 0.8, 100, 2000, []),
                            ("Fire Magic", 22, 1.4, 160, 2400, [])],
    "Elder NM Green Dragon God": [("Dragon Attack Green Spine", 70, 0.8, 100, 1800, [("Sick", 2)]),
                                  ("Dragon Attack Green Ball", 40, 1.0, 120, 2600, [])],
    "Elder NM Blue Dragon God": [("Dragon Attack Blue Bullet", 65, 0.8, 100, 3600, []),
                                 ("Water Storm", 45, 1.0, 120, 3000, [("Slowed", 1.5)])],
    "Elder NM Red Dragon God": [("Red Fire", 85, 0.7, 100, 1300, []),
                                ("Dragon Attack Red Big Fireball", 40, 1.1, 130, 2600, [])],
    "Elder NM Black Dragon God": [("Dragon Attack Black Shot", 75, 0.8, 100, 2000, []),
                                  ("Black Missile", 55, 1.0, 110, 2400, [])],
    "Elder lod Ivory Wyvern": [("LOD Green Spine", 60, 0.8, 100, 2600, []),
                               ("LOD Blue Fireball", 60, 0.8, 100, 2600, [("Slowed", 1)]),
                               ("LOD Red Orb", 60, 0.8, 100, 2600, []),
                               ("LOD Black Bullet", 60, 0.8, 100, 2600, [])],
    "Elder Thessal the Mermaid Goddess": [("Trident", 55, 0.9, 100, 4600, []),
                                          ("Thunder Swirl", 45, 0.9, 110, 2200, [])],
    "Elder Arena Ghost Bride": [("Ghost Big Blast", 70, 0.8, 100, 2400, []),
                                ("Ghost Bride Attack 1", 45, 1.0, 110, 3200, [("Bleeding", 2)])],
    "Elder Arena Grave Caretaker": [("Angry Ghost", 60, 0.8, 100, 2600, []),
                                    ("Fire Spinner", 80, 0.7, 100, 1800, [("Blind", 1.5)])],
    "Elder Ghost of Skuld": [("Ghost Cross", 55, 0.9, 100, 3200, []),
                             ("Giga Ghost X", 30, 1.3, 130, 4500, [("Paralyzed", 1)])],
    # Esben's icicles and his frost
    "Elder ic Esben the Unwilling": [("Grey Boomerang", 70, 0.8, 100, 2400, [("Slowed", 1)]),
                                     ("Ice Burst", 32, 1.2, 130, 4200, [("Slowed", 2)])],
    # the Elder Ice Tomb's Court, in the tomb's own shots
    "Elder Kaldrun, the Rime Warden": [("Elder Glacial Lance", 60, 0.9, 150, 3200, []),
                                       ("Elder Rime Shard", 45, 0.8, 130, 3000, [("Slowed", 1)])],
    "Elder Ysolde, the Aurora Oracle": [("Elder Aurora Spark", 50, 0.8, 130, 2600, []),
                                        ("Elder Frozen Soul", 34, 1.0, 150, 4200, [("Darkness", 1.5)])],
    "Elder Hrimgar, the Frost Reaver": [("Elder Frost Fang", 85, 0.7, 130, 1300, []),
                                        ("Elder Hailstone", 45, 1.0, 150, 3200, [("Bleeding", 2)])],
    # the Elder Mad Lab's two: the doctor's fumes, and what the vats left in his creation
    "Elder Dr Terrible": [("Green Gas", 32, 0.9, 90, 2800, [("Sick", 1.5)]),
                          ("Red Gas", 45, 1.0, 100, 3200, [])],
    "Elder Horrific Creation": [("H Creation Energy", 50, 0.9, 170, 2400, []),
                                ("H Creation Blast", 80, 0.8, 170, 1500, [("Slowed", 1)])],
}
RELIC_CHANCE = 0.05         # each player past RELIC_THRESHOLD of the damage, per boss
RELIC_THRESHOLD = 0.02
CORPSE_SECONDS = 75         # how long the remains wait for a relic

# Each Elder dungeon's boss (or bosses: the Tomb's three, Draconis' four dragons), by object id.
BOSSES = [
    ("Elder Dreadstump the Pirate King", "Elder Pirate Cave"),
    ("Elder Arachna the Spider Queen", "Elder Spider Den"),
    ("Elder Mixcoatl the Masked God", "Elder Jungle"),
    ("Elder Stheno the Snake Queen", "Elder Snake Pit"),
    ("Elder Septavius the Ghost God", "Elder Undead Lair"),
    ("Elder Limon the Sprite God", "Elder Sprite World"),
    ("Elder Archdemon Malphas", "Elder Abyss"),
    ("Elder Lord Ruthven", "Elder Manor"),
    ("Elder Masked Party God", "Elder Beach Zone"),
    ("Elder Davy Jones", "Elder Davy Jones' Locker"),
    ("Elder NM Green Dragon God", "Lair of Elder Draconis"),
    ("Elder NM Blue Dragon God", "Lair of Elder Draconis"),
    ("Elder NM Red Dragon God", "Lair of Elder Draconis"),
    ("Elder NM Black Dragon God", "Lair of Elder Draconis"),
    ("Elder Thessal the Mermaid Goddess", "Elder Ocean Trench"),
    ("Elder Tomb Defender", "Elder Tomb of the Ancients"),
    ("Elder Tomb Support", "Elder Tomb of the Ancients"),
    ("Elder Tomb Attacker", "Elder Tomb of the Ancients"),
    ("Elder lod Ivory Wyvern", "The Elder Ivory Wyvern"),
    ("Elder shtrs Bridge Sentinel", "The Elder Shatters"),
    ("Elder shtrs Twilight Archmage", "The Elder Shatters"),
    ("Elder shtrs The Forgotten King", "The Elder Shatters"),
    ("Elder LH Marble Colossus", "Elder Lost Halls"),
    ("Elder LH Malus 2", "Elder Cultist Hideout"),
    ("Elder LH Void Entity", "The Elder Void"),
    ("Elder Arena Ghost Bride", "Elder Cemetery"),
    ("Elder Arena Grave Caretaker", "Elder Cemetery"),
    ("Elder Ghost of Skuld", "Elder Cemetery"),
    ("Elder ic Esben the Unwilling", "The Elder Inner Sanctum"),
    ("Elder Kaldrun, the Rime Warden", "Elder Ice Tomb"),
    ("Elder Ysolde, the Aurora Oracle", "Elder Ice Tomb"),
    ("Elder Hrimgar, the Frost Reaver", "Elder Ice Tomb"),
    ("Elder Dr Terrible", "Elder Mad Lab"),
    ("Elder Horrific Creation", "Elder Mad Lab"),
]
# bosses drawn for being raised too: their sheet -> the raised one, and how many rows earlier
RAISED_SHEETS = {"elderIceTombChars80x80": ("elderIceTombRaised80x80", 3)}
# shots drawn for them too: "Elder <shot>" -> "Raised <shot>" (tools/build_elder_ice_tomb.py RAISED_SHOTS)
RAISED_SHOTS = ("Glacial Lance", "Steel Shard", "Rime Shard", "Ice Boulder", "Tomb Snowflake", "Aurora Ribbon", "Violet Ribbon",
                "Aurora Spark", "Frozen Soul", "Frost Axe", "Frost Fang", "Hailstone")
# --- art ---------------------------------------------------------------------------------------
# The relic after the design's own: a lump of dark stone, mossy on top, a soul glowing through it.
# The souls are its teal glow.
PALETTE = {
    "O": (0x34, 0x57, 0x14), "o": (0x1D, 0x32, 0x1A), "g": (0x0D, 0x42, 0x07),
    "S": (0x3D, 0x3A, 0x53), "s": (0x26, 0x24, 0x33), "P": (0x6B, 0x4F, 0x6F),
    "T": (0x14, 0x8C, 0x5E), "t": (0x2F, 0xD2, 0x9A), "W": (0x7D, 0xFF, 0xCF), "w": (0xFF, 0xFF, 0xFF),
    "d": (0x0B, 0x4A, 0x33), "K": (0x10, 0x10, 0x16),
}
SPRITES8 = [
    # 0: the Necromantic Relic
    ["..O..O..",
     ".OgOOgO.",
     ".oOSSOo.",
     "oSSPSSSo",
     "sSStTSSs",
     "sStWWtSs",
     ".sSTtSs.",
     "..ssss.."],
    # 1: the soul bolt, flying right
    ["........",
     "..d..tt.",
     ".dTttWWt",
     "dTtWWwwW",
     ".dTttWWt",
     "..d..tt.",
     "........",
     "........"],
    # 2: a wisp
    ["........",
     "...t....",
     "..tWt...",
     ".tWwWt..",
     "..tWt...",
     "...t....",
     "........",
     "........"],
]
SPRITES16 = [
    # 0: the ritual's soul, a skull of soul-fire above the remains
    ["................",
     ".....tttttt.....",
     "...ttWWWWWWtt...",
     "..tWWWWWWWWWWt..",
     "..tWWWWWWWWWWt..",
     ".tWKKKWWWWKKKWt.",
     ".tWKwKdWWdKwKWt.",
     ".tWKKKdWWdKKKWt.",
     ".tWWddWKKWddWWt.",
     "..tWWWWKKWWWWt..",
     "..tTWKWKWKWKTt..",
     "...tTKtKtKtTt...",
     "....dTtTtTtd....",
     ".....dTtTd......",
     "......dTd.......",
     ".......d........"],
    # 1: the Wailing Soul
    ["................",
     "......tttt......",
     "....ttWWWWtt....",
     "...tWWWWWWWWt...",
     "...tWKKWWKKWt...",
     "...tWKwWWKwWt...",
     "..ttWWWWWWWWtt..",
     ".tWtWWWKKWWWtWt.",
     ".tWttWWKKWWttWt.",
     "..t.tWWKKWWt.t..",
     "....tWWWWWWt....",
     "....tTWWWWTt....",
     "....tTTWWTTt....",
     "...tT.tTTt.Tt...",
     "...d..dTTd..d...",
     ".......dd......."],
]


# --- the Empowered bosses' untiered items ------------------------------------------------------
# One each, a different kind of item for each so every class finds some: built from the top tier
# of its slot (the base), its damage, healing and stats times `k` (0.9 to 1.5: the strongest give
# something up), with stats of its own on top and, for some weapons, a condition its shots put on
# what they hit. Its sprite is the base's, recoloured in the boss's colours (dark, middle, light),
# with a glint of soul-fire.
# (boss, item, base, k, extra stats {stat id: amount}, shot condition (effect, seconds) or None,
#  colours, description)
BASES = {}     # boss -> its item's base, filled from UTS below
STRENGTH = {}  # boss -> its item's k
STAT = {"hp": 0, "mp": 3, "att": 20, "def": 21, "spd": 22, "vit": 26, "wis": 27, "dex": 28}
UTS = [
    ("Elder Dreadstump the Pirate King", "Dreadstump's Drowned Cutlass", "Sword of Ascension", 1.25, {"dex": 4}, None,
     ((40, 30, 20), (150, 110, 50), (255, 220, 120)),
     "The Pirate King's blade, hauled up from the deep with him. It still drips seawater, and it still cuts."),
    ("Elder Arachna the Spider Queen", "Widowfang", "Dagger of Divine Wrath", 1.2, {"spd": 3}, ("Slowed", 1.5),
     ((30, 10, 30), (110, 40, 120), (230, 160, 255)),
     "A fang of the Spider Queen raised from the dead. Its venom slows whatever it pierces."),
    ("Elder Mixcoatl the Masked God", "Quiver of the Feathered Serpent", "Quiver of Gaia", 1.3, {"dex": 4}, None,
     ((10, 40, 20), (40, 150, 90), (200, 255, 170)),
     "Mixcoatl's own quiver, its arrows fletched with the plumes of the feathered serpent."),
    ("Elder Stheno the Snake Queen", "Gorgon's Gaze", "Bow of the Firmament", 1.35, {"spd": -4}, ("Slowed", 2),
     ((20, 40, 10), (110, 160, 40), (230, 255, 140)),
     "Strung with the hair of a gorgon twice dead. Its arrows strike like her stare: heavy, and slowing."),
    ("Elder Septavius the Ghost God", "Phylactery of the Ghost God", "Sacrilege Skull", 1.4, {"wis": 5}, None,
     ((20, 20, 40), (90, 90, 160), (210, 210, 255)),
     "Septavius kept his soul in this skull. He has no more use for it; you do."),
    ("Elder Limon the Sprite God", "Prism of the Fallen Sprite", "Prism of Mindscapes", 1.2, {"spd": 5}, None,
     ((10, 30, 40), (40, 170, 190), (200, 255, 255)),
     "The light of a sprite god, bent back from the dead through a shard of crystal."),
    ("Elder Archdemon Malphas", "Archdemon's Soulfire Staff", "Staff of Endless Energy", 1.3, {"att": 4, "hp": -40}, None,
     ((40, 0, 0), (170, 30, 20), (255, 170, 90)),
     "Malphas burned souls to light his way out of the abyss. This staff still burns them, yours a little too."),
    ("Elder Lord Ruthven", "Sanguine Wand of Ruthven", "Wand of Absolution", 1.25, {"vit": 6}, None,
     ((40, 0, 10), (150, 10, 40), (255, 120, 140)),
     "Lord Ruthven's wand, carved from a bone of his first victim. It thirsts."),
    ("Elder Masked Party God", "Masquerade Robe", "Robe of the Nile", 1.2, {"spd": 4, "dex": 3}, None,
     ((40, 10, 40), (210, 60, 160), (255, 220, 90)),
     "Worn for the last dance of a god twice dead. Nobody inside it stays still for long."),
    ("Elder Davy Jones", "Ring of the Drowned Captain", "Ring of Absolute Magic", 1.1, {"att": 4, "def": 4}, None,
     ((0, 20, 30), (20, 110, 120), (170, 255, 230)),
     "Davy Jones' signet, pulled from his finger in the locker. The sea gives back nothing for free."),
    ("Elder NM Green Dragon God", "Veridian Wyrmhide", "Sphinx Leather Armor", 1.15, {"vit": 5}, None,
     ((0, 40, 0), (30, 160, 40), (190, 255, 150)),
     "Hide of Limoz, risen and slain again. The venom in its scales keeps its wearer's wounds clean."),
    ("Elder NM Blue Dragon God", "Azure Tempest Seal", "Seal of Righteous Victory", 1.3, {"spd": 3}, None,
     ((0, 10, 50), (30, 80, 210), (170, 210, 255)),
     "Nikao's storm, sealed in sapphire. Raise it and the sky answers."),
    ("Elder NM Red Dragon God", "Wyrmfire Katana", "Ame-no-Habakiri", 1.3, {"att": 4, "def": -5}, None,
     ((50, 0, 0), (210, 50, 20), (255, 200, 80)),
     "Forged in Pyyr's own fire the second time he fell. It burns hot enough to scorch its wielder."),
    ("Elder NM Black Dragon God", "Obsidian Wyrmplate", "Armor of the Pyramid", 1.3, {"hp": 60, "spd": -3}, None,
     ((10, 10, 15), (70, 60, 90), (190, 170, 230)),
     "Plates of Feargus' obsidian scales: heavy, cold, and all but unbreakable."),
    ("Elder Thessal the Mermaid Goddess", "Orb of the Drowned Tide", "Realitylapse Orb", 1.25, {"wis": 4}, None,
     ((0, 30, 50), (30, 150, 200), (190, 250, 255)),
     "Thessal's pearl, grown dark in the depths of death. The tide inside it pulls at the world."),
    ("Elder Tomb Defender", "Bulwark of Bes", "Shield of Belligerence", 1.35, {"def": 4, "spd": -3}, None,
     ((40, 30, 0), (190, 150, 40), (255, 240, 170)),
     "Bes guarded the tomb for millennia, and then once more. His shield remembers every blow."),
    ("Elder Tomb Support", "Tome of the Night Sky", "Tome of Sacred Thought", 1.3, {"wis": 6}, None,
     ((10, 0, 40), (80, 40, 170), (220, 200, 255)),
     "Nut's book of the stars, its pages the night itself. Its light mends what the dark has broken."),
    ("Elder Tomb Attacker", "Crown of Geb", "Helm of Imperial Right", 1.25, {"vit": 5}, None,
     ((30, 20, 0), (130, 100, 40), (220, 200, 140)),
     "The earth god's crown, heavy as a mountain. Its wearer fights as if the ground itself were behind them."),
    ("Elder lod Ivory Wyvern", "Scepter of the Ivory Wyvern", "Scepter of Luminous Winds", 1.5, {"hp": 80}, None,
     ((40, 40, 40), (200, 200, 190), (255, 255, 245)),
     "Carved from the Ivory Wyvern's horn after its second death. Its lightning leaps further than any mortal's."),
    ("Elder shtrs Bridge Sentinel", "Snare of the Bridge Sentinel", "Mantlecrusher Trap", 1.25, {"def": 4}, None,
     ((30, 30, 40), (130, 130, 150), (240, 240, 255)),
     "A shard of the Sentinel's own stone, still humming with its duty. Nothing crosses where it lies."),
    ("Elder shtrs Twilight Archmage", "Twilight Cataclysm", "Spell of Galactic Creation", 1.3, {"wis": 5}, None,
     ((30, 0, 50), (120, 60, 200), (255, 170, 120)),
     "The Archmage's last spell, cast as fire and ice consumed him a second time. It has not finished burning, or freezing."),
    ("Elder shtrs The Forgotten King", "Shroud of the Forgotten King", "Cloak of Emptiness", 1.2, {"dex": 5, "att": 3}, None,
     ((20, 0, 0), (120, 20, 30), (250, 200, 90)),
     "The King's burial shroud, torn off him when he rose. Whoever wears it slips from the Realm's memory, and strikes from there."),
    ("Elder LH Marble Colossus", "Seal of the Risen Colossus", "Marble Seal", 1.25, {"def": 4, "vit": 4}, None,
     ((45, 45, 60), (150, 150, 175), (250, 250, 255)),
     "The seal that bound the Colossus to its purpose, cracked when it rose a second time. The halls still answer to it."),
    ("Elder LH Malus 2", "Skull of the Final Ritual", "Skull of Corrupted Souls", 1.25, {"att": 4}, None,
     ((35, 0, 0), (150, 20, 20), (255, 150, 60)),
     "What was left on the pentagram when Malus' last ritual failed. It remembers the shape of the star."),
    ("Elder LH Void Entity", "Bow of the Event Horizon", "Bow of the Void", 1.15, {"dex": 4}, None,
     ((10, 0, 25), (70, 20, 140), (200, 120, 255)),
     "Strung with a thread of the Void Entity itself. Where its arrows gather, nothing is allowed to stay."),
    # the Elder Cemetery's three: an Ascendant's halo, a Father's censer and an Assassin's poison
    ("Elder Arena Ghost Bride", "Halo of the Ghost Bride", "Halo of the Archangel", 1.2, {"wis": 3, "hp": 40}, None,
     ((40, 25, 60), (165, 140, 205), (255, 240, 250)),
     "She wore it to the altar, and wore it still when she rose to dance a second time. Whoever stands in its light is held to her vow: not yet, not like this."),
    ("Elder Arena Grave Caretaker", "The Gravekeeper's Censer", "Censer of the Last Rite", 1.25, {"vit": 4}, None,
     ((10, 15, 45), (40, 90, 200), (170, 225, 255)),
     "The Caretaker swung it over every grave he filled. Its smoke still wards the living, and the blue flames inside still go looking for someone to bury."),
    ("Elder Ghost of Skuld", "Pestilence of Skuld", "Grimhydra Poison", 1.3, {"att": 3, "wis": 3}, None,
     ((10, 25, 10), (80, 150, 50), (210, 255, 160)),
     "Skuld brewed it from the dead he kept. Where it kills, the plague does not stay dead: it climbs out of the fallen and goes looking for more."),
]
# The Elder Shatters' own untiered items, dropped by its three Elder bosses (their loot balloons,
# BehaviorDb.Shatters.cs): the Shatters' rings grown stronger, each with a power, built like the
# Empowered bosses' items above. Same fields.
ELDER_UTS = [
    ("Elder shtrs Bridge Sentinel", "Bracer of the Elder Guardian", "Bracer of the Guardian", 1.4, {}, None,
     ((30, 30, 40), (120, 130, 160), (235, 240, 255)),
     "The Sentinel wore this for an age on the bridge. It still braces when its wearer falters."),
    ("Elder shtrs Twilight Archmage", "The Eclipsed Gemstone", "The Twilight Gemstone", 1.4, {}, None,
     ((25, 0, 45), (110, 50, 190), (255, 180, 130)),
     "The Twilight Gemstone after the eclipse: darker, and hungrier. It drinks what its wearer kills."),
    ("Elder shtrs The Forgotten King", "The Remembered Crown", "The Forgotten Crown", 1.4, {}, None,
     ((40, 10, 0), (190, 120, 20), (255, 240, 150)),
     "The crown of a king somebody finally remembered. It lends its wearer the will of the one who lost it."),
    ("Elder LH Marble Colossus", "Lodestone of the Halls", "Magical Lodestone", 1.4, {}, None,
     ((45, 45, 60), (140, 140, 170), (245, 245, 255)),
     "A lodestone from the heart of the halls. Whoever carries it stands as the Colossus stood."),
    ("Elder LH Malus 2", "Ring of the Blood Pact", "Bloodshed Ring", 1.4, {}, None,
     ((40, 0, 0), (160, 15, 25), (255, 120, 90)),
     "Malus' cultists each wore one, and each paid for it. The closer its wearer is to death, the more it gives."),
    ("Elder LH Void Entity", "The Hollow Sourcestone", "Sourcestone", 1.4, {}, None,
     ((10, 0, 25), (60, 20, 120), (190, 120, 255)),
     "A Sourcestone the Void has eaten through. What stands near it starts to come apart."),
]
# Empowered bosses' items added after ELDER_UTS, so the older items keep their sprite cells. Same
# fields. Esben's is a Summoner's scroll, and the Elder Esben drops it too, more rarely
# (BehaviorDb.IceCave.cs).
LATE_UTS = [
    ("Elder ic Esben the Unwilling", "Scroll of the Unwilling", "Scroll of the Mad God", 1.2, {"wis": 4, "mp": 20}, None,
     ((10, 20, 50), (70, 150, 220), (220, 250, 255)),
     "Esben's last prayer, written in frost on the inside of his own skin while the cornus slept. Read aloud, it calls his shade back from the ice to fight for you, as he could never fight for himself."),
    # the Elder Ice Tomb's three: a Ninja's star, an Adept's quill and a Bard's lute
    ("Elder Kaldrun, the Rime Warden", "Star of the Rime Warden", "Circle of Unity", 1.15, {"def": 4}, None,
     ((8, 20, 60), (70, 130, 205), (225, 245, 255)),
     "The boss of Kaldrun's shield, knocked loose the second time he fell. Throw it, and the mountain he held back comes down after it."),
    ("Elder Ysolde, the Aurora Oracle", "Quill of the Stolen Dawn", "Quill of the First Word", 1.15, {"wis": 4}, None,
     ((40, 15, 85), (60, 190, 140), (225, 255, 235)),
     "Ysolde wrote the dawn out of the sky with this, one line at a time. Some of what she took is still in it."),
    ("Elder Hrimgar, the Frost Reaver", "Lute of the Great Hunt", "Nether Lute", 1.15, {"spd": 4}, None,
     ((28, 46, 96), (168, 200, 232), (255, 96, 116)),
     "Hrimgar's hounds were raised on this tune. They still come when it ends, and they still know who to go for."),
    # the Elder Mad Lab's two: a Mechanic's turret and a Monk's fists
    ("Elder Dr Terrible", "The Terrible Coil", "Skystorm Turret", 1.1, {"att": 4}, None,
     ((12, 20, 40), (60, 120, 170), (200, 240, 255)),
     "The one invention of his that ever worked twice. Build another, and the two will find each other."),
    ("Elder Horrific Creation", "Hands of the Horrific Creation", "Fists of the Eternal Master", 1.1, {"hp": 60}, None,
     ((60, 24, 44), (208, 112, 140), (190, 240, 255)),
     "Sewn on by lamplight, and never quite the same size. They remember the coil that woke them."),
]
ALSO_ELDER = {"Scroll of the Unwilling"}   # also dropped by the Elder boss
UTS_EMPOWERED = UTS + LATE_UTS
for _u in UTS_EMPOWERED:
    BASES[_u[0]], STRENGTH[_u[0]] = _u[2], _u[3]

# the colour of the trail each item's shots leave (<ParticleTrail>, drawn by the Rust client)
TRAILS = {
    "Dreadstump's Drowned Cutlass": "0x40C8B8",
    "Widowfang": "0x70E040",
    "Quiver of the Feathered Serpent": "0x40E0A0",
    "Gorgon's Gaze": "0xA8C090",
    "Archdemon's Soulfire Staff": "0xFF4020",
    "Sanguine Wand of Ruthven": "0xD01030",
    "Wyrmfire Katana": "0xFF7020",
    "Bulwark of Bes": "0xFFD050",
    "Twilight Cataclysm": "0xC070FF",
    "Bow of the Event Horizon": "0x8040FF",
    "Star of the Rime Warden": "0x9FE8FF",
    "Hands of the Horrific Creation": "0x7FD4FF",
}

# items drawn from another item's sprite than their base's: the Bride's halo is a wreath of
# flowers, as Eternal Peace's is, rather than the Archangel's blaze of light
SPRITE_FROM = {
    "Halo of the Ghost Bride": "Halo of Eternal Peace",
}

# items drawn by hand rather than recoloured from their base (8x8, PALETTE plus ART_PALETTE): the
# Scroll of the Unwilling, a scroll of frost between two rods of blue ice, a dark rune on it with a
# soul glinting through, icicles hanging off its foot
ART_PALETTE = {
    "R": (0x28, 0x46, 0x8C), "r": (0x78, 0xAA, 0xF0), "P": (0xC8, 0xEB, 0xFF), "p": (0x8C, 0xBE, 0xE6),
    "K": (0x14, 0x1E, 0x46), "I": (0xDC, 0xFA, 0xFF),
}
ITEM_ART = {
    "Scroll of the Unwilling": [
        ".rRRRRr.",
        ".PPpPPP.",
        ".PKKKKp.",
        ".PKtWKP.",
        ".pKWtKP.",
        ".PPKKPp.",
        ".rRRRRr.",
        "..I..I..",
    ],
}


def draw_art(rows):
    """An 8x8 sprite from rows of PALETTE and ART_PALETTE letters ("." clear)."""
    colours = dict(PALETTE, **ART_PALETTE)
    img = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), colours[ch] + (255,))
    return img


# attributes an item's ability takes beyond its base's: the plague's sickly green cloud
ACTIVATE_ATTRS = {
    "Pestilence of Skuld": {"color": "8fa547"},
    # the Unwilling Shade (CustomObjects.xml, BehaviorDb.DoomedAllies.cs) in place of Oryx
    "Scroll of the Unwilling": {"objectId": "Unwilling Shade", "allyDamage": "100", "allyShots": "5", "allyMs": "900"},
    # its own look (Player.QuillColors, glyph.rs), and less of the glyphs' own damage for its rays'
    "Quill of the Stolen Dawn": {"look": "13", "impactDamage": "500"},
    # its own turret (CustomObjects.xml)
    "The Terrible Coil": {"objectId": "Terrible Coil Turret"},
}

# each item's power (Player.RelicPowers.cs): its id, and its rows for the tooltip, each led by its
# trigger, with the power's name and its chance or condition as `when` (client-rs itemtip.rs)
POWERS = {
    "Dreadstump's Drowned Cutlass": ("Broadside", [("On Hit", "Broadside \u00b7 every 6th hit", "A cannonball bursts on the target for 1.5 times the hit to every enemy within 2 tiles.")]),
    "Widowfang": ("Venom", [("On Hit", "Widow's Venom \u00b7 every 5th hit", "Each hit builds venom on an enemy; the 5th bursts it for 650 damage, ignoring Defense.")]),
    "Quiver of the Feathered Serpent": ("SerpentsWind", [("On Use", "Serpent's Wind", "+10 Dexterity for 4s.")]),
    "Gorgon's Gaze": ("StoneGaze", [("On Hit", "Stone Gaze \u00b7 an enemy above 75% health", "Deals half as much again, ignoring Defense.")]),
    "Phylactery of the Ghost God": ("SoulHarvest", [("On Kill", "Soul Harvest \u00b7 5 at most", "Stores a soul."),
                                                     ("On Use", "Soul Harvest", "Bursts the stored souls at the target for 90 damage each, healing you 40 each.")]),
    "Prism of the Fallen Sprite": ("Phase", [("On Use", "Phase \u00b7 8s cooldown", "Untouchable for 1s and Speedy for 2s.")]),
    "Archdemon's Soulfire Staff": ("Hellbrand", [("On Hit", "Hellbrand \u00b7 15% chance", "Curses the enemy for 2s: it takes more damage from everyone.")]),
    "Sanguine Wand of Ruthven": ("Bloodthirst", [("On Hit", "Bloodthirst \u00b7 up to 40 health a second", "Heals you 4% of the damage your shots deal.")]),
    "Masquerade Robe": ("Masquerade", [("When Hit", "Masquerade \u00b7 20% chance \u00b7 10s cooldown", "Invisible and Speedy for 2s.")]),
    "Ring of the Drowned Captain": ("DavysBargain", [("When Hit", "Davy's Bargain \u00b7 below a quarter of your health \u00b7 once a minute", "Heals you half your health, untouchable for 1.5s.")]),
    "Veridian Wyrmhide": ("ToxicScales", [("When Hit", "Toxic Scales \u00b7 2s cooldown", "Enemies within 3 tiles burn for 240 over 3s.")]),
    "Azure Tempest Seal": ("Stormcall", [("On Use", "Stormcall", "Strikes the 4 enemies nearest the target for 400, then holds a storm over it for 4s: every half second a bolt hits an enemy in it for 160 and leaps to 2 more for 80, all ignoring Defense. It ends in a thunderclap, 450 to every enemy within 4 tiles. Used again, the storm moves.")]),
    "Wyrmfire Katana": ("Ignition", [("On Hit", "Ignition \u00b7 every 3rd hit", "Sets the enemy alight, burning for half the hit over 2s.")]),
    "Obsidian Wyrmplate": ("ObsidianShell", [("Passive", "Obsidian Shell \u00b7 back 8s after it breaks", "A shell takes the whole of the next shot.")]),
    "Orb of the Drowned Tide": ("Undertow", [("On Use", "Undertow", "Enemies within 3.5 tiles of the target are Slowed for 3s, on top of its armor shred.")]),
    "Bulwark of Bes": ("GuardiansOath", [("On Use", "Guardian's Oath", "Everyone within 5 tiles gets +10 Defense for 4s.")]),
    "Tome of the Night Sky": ("Starlight", [("On Use", "Starlight", "Everyone within 6 tiles gets +8 Attack for 4s.")]),
    "Crown of Geb": ("Earthshaker", [("On Use", "Earthshaker", "Shakes the earth: 400 damage to every enemy within 4 tiles.")]),
    "Scepter of the Ivory Wyvern": ("WyvernsFury", [("On Use", "Wyvern's Fury \u00b7 0.5s after", "A second storm strikes the 3 enemies nearest the target for 300 each.")]),
    "Snare of the Bridge Sentinel": ("Blobomb", [("On Use", "Blobomb", "Throws a Blobomb at the target as well: 2s later it bursts for 700 damage to every enemy within 3 tiles.")]),
    "Twilight Cataclysm": ("FireAndIce", [("On Use", "Fire and Ice \u00b7 each cast in turn", "Fire burns the enemies within 3.5 tiles of the target for 450 over 3s, then ice hits them for 250 and Slows them for 3s.")]),
    "Shroud of the Forgotten King": ("Forgotten", [("On Use", "Forgotten", "The Realm forgets you: for 5s your shots deal a fifth more, ignoring Defense.")]),
    "Bracer of the Elder Guardian": ("Bulwark", [("When Hit", "Bulwark \u00b7 below half your health \u00b7 20s cooldown", "+12 Defense for 5s.")]),
    "The Eclipsed Gemstone": ("Eclipse", [("On Kill", "Eclipse", "Restores 15 MP.")]),
    "The Remembered Crown": ("KingsWill", [("On Ability Use", "King's Will", "+8 Attack for 3s.")]),
    "Seal of the Risen Colossus": ("MarblePillars", [("On Use", "Marble Pillars", "Raises four marble pillars round you for 5s: each second every pillar strikes the enemies within 2.5 tiles of it for 150.")]),
    "Skull of the Final Ritual": ("Pentagram", [("On Use", "Pentagram", "Draws a pentagram on the target: its five points burst one after another for 120 each to enemies within 3 tiles, then its heart erupts for 400, ignoring Defense, and Curses them for 3s.")]),
    "Bow of the Event Horizon": ("Singularity", [("On Hit", "Singularity \u00b7 every 10th hit", "Opens a singularity on the enemy for 3s: twice a second it deals 120, ignoring Defense, to every enemy within 3 tiles and Slows them.")]),
    "Lodestone of the Halls": ("MarbleStance", [("Passive", "Marble Stance \u00b7 standing still for 1.5s", "Turns you to marble: Armored until you move.")]),
    "Ring of the Blood Pact": ("BloodPact", [("Passive", "Blood Pact \u00b7 below half your health", "Your shots deal 15% more, ignoring Defense.")]),
    "The Hollow Sourcestone": ("Entropy", [("Passive", "Entropy \u00b7 every 5s", "Breaks the armor of the enemy nearest you within 6 tiles for 2s.")]),
    "Halo of the Ghost Bride": ("Vow", [("Passive", "Eternal Vow \u00b7 each player once every 45s", "A hit that would kill a player in its forcefield leaves them at 1 health, untouchable for 1.5s.")]),
    "The Gravekeeper's Censer": ("GraveFlames", [("On Use", "Grave Flames", "Lights three blue flames round you for 9s: each rushes the nearest enemy within 5 tiles and bursts for 300, ignoring Defense.")]),
    "Pestilence of Skuld": ("Contagion", [("On Kill", "Contagion \u00b7 3 times a throw", "An enemy that dies poisoned by it bursts into a new cloud where it fell, half as strong, which spreads in turn.")]),
    "Scroll of the Unwilling": ("Unwilling", [("Passive", "The Unwilling \u00b7 3 at most", "Enemies that die within 4 tiles of your summons rise as Unwilling Thralls for 8s: frozen husks that fight for you and shatter into slowing ice when they fall apart.")]),
    "Star of the Rime Warden": ("Avalanche", [("On Use", "Avalanche", "Half a second later an avalanche rolls the way it was thrown, 8 tiles long: 350 damage, ignoring Defense, to every enemy in its path, and Slows them for 2s.")]),
    "Quill of the Stolen Dawn": ("StolenLight", [("On Hit", "Stolen Light \u00b7 10 at most", "Each enemy a glyph strikes gives up some of its light."),
                                                 ("On Use", "Stolen Light \u00b7 with the Grand Glyph", "Looses all of it at the enemies within 8 tiles: a ray of dawn for each, 160 damage, ignoring Defense.")]),
    "Lute of the Great Hunt": ("GreatHunt", [("On Use", "The Great Hunt \u00b7 with the Finale", "Marks the enemy within 9 tiles with the most health as the quarry for 5s: Exposed, and twice a second a hound of frost bites it for 110, ignoring Defense.")]),
    "The Terrible Coil": ("LiveWire", [("Passive", "Live Wire \u00b7 turrets within 9 tiles of each other", "A current runs between every two of your coils: twice a second it burns the enemies on it for 160, ignoring Defense.")]),
    "Hands of the Horrific Creation": ("Overcharged", [("On Ability Use", "Overcharged \u00b7 a strike with all five Chi", "For 5s each punch that lands leaps on to 2 more enemies within 4 tiles for 35% of its damage, ignoring Defense; with nobody else near, it strikes the same enemy again.")]),
}
# drops of one season only (a SeasonalThreshold), which the second roll leaves out
SEASONAL = {"Ice Crown"}
UT_CHANCE = 0.015           # each player past the threshold, before the boosts
# white bag items whose second roll is set by hand, not twice the Elder boss's chance (their rolls
# were halved on 2026-12-12 where they were 1% or more; the Elder boss's own, under 1%, weren't)
WHITE_CHANCES = {
    "Wand of the Bulwark": 0.005, "Coral Venom Trap": 0.005, "Coral Medallion": 0.0075,
    "Frimarra": 0.009, "Ring of the Pyramid": 0.009, "Tome of Holy Protection": 0.009, "Jade Beetle": 0.009,
    "Enchanted Ice Shard": 0.009, "Ring of the Sphinx": 0.009, "Ring of the Northern Light": 0.009,
    "Ring of the Nile": 0.009, "The Twilight Gemstone": 0.005, "Sword of the Colossus": 0.008,
    "Breastplate of New Life": 0.008, "Marble Seal": 0.008, "Staff of Unholy Sacrifice": 0.006,
    "Skull of Corrupted Souls": 0.006, "Ritual Robe": 0.006, "Bloodshed Ring": 0.006,
    "Omnipotence Ring": 0.006, "Resurrected Warrior's Armor": 0.008,
    "Bow of the Void": 0.012, "Quiver of the Shadows": 0.012, "Armor of Nil": 0.012, "Sourcestone": 0.012,
    "Soul's Guidance": 0.016, "Great Coil Snake Generator": 0.01,
}
# the second roll's Potions of Max: 10% for a stat's, shared between them where the boss drops two
MAX_POTION = 0.10
MAX_POTIONS = {"Potion of Max Mana": 0.075, "Potion of Max Life": 0.05}
KEY_MOST = 0.02             # its keys: as likely as from the Elder boss, this at most
# attributes of an ability's effects that are its strength (times k); durations grow by half as much
STRENGTH_ATTRS = ("amount", "totalDamage", "impactDamage", "heal", "damage", "healAmount", "decrDamage", "wisDamageBase")
DURATION_ATTRS = ("duration", "durationMS")
DROP_TAGS = ("Tier", "DisplayId", "Description", "Soulbound", "BagType", "FameBonus", "feedPower", "Forge", "ForgeShard")


def manifest_sets():
    m = json.load(open(os.path.join(ROOT, "client-rs", "assets", "manifest.json")))
    return {s["name"]: s for s in m["image_sets"]}


def recolour(cell, colours):
    """The base sprite in the boss's colours: each pixel's brightness mapped along dark, middle,
    light, its brightest pixel a glint of soul-fire."""
    dark, mid, light = colours
    out = cell.copy()
    px = [(x, y) for y in range(cell.height) for x in range(cell.width) if cell.getpixel((x, y))[3]]
    if not px:
        return out
    lum = {p: sum(c * w for c, w in zip(cell.getpixel(p)[:3], (0.3, 0.59, 0.11))) / 255 for p in px}
    lo, hi = min(lum.values()), max(lum.values())
    for p, l in lum.items():
        t = (l - lo) / (hi - lo) if hi > lo else 0.5
        a, b, f = (dark, mid, t * 2) if t < 0.5 else (mid, light, t * 2 - 1)
        out.putpixel(p, tuple(int(a[i] + (b[i] - a[i]) * f) for i in range(3)) + (cell.getpixel(p)[3],))
    out.putpixel(max(lum, key=lambda p: (lum[p], -p[1])), PALETTE["W"] + (255,))
    return out


def scale_item(item, k, extra, condition):
    def scaled(v, f):
        n = float(v) * f
        return str(int(round(n))) if float(v).is_integer() else str(round(n, 2))
    for p in item.iter("Projectile"):
        for tag in ("MinDamage", "MaxDamage", "Damage"):
            e = p.find(tag)
            if e is not None:
                e.text = scaled(e.text, k)
        if condition:
            el(p, "ConditionEffect", condition[0], duration=condition[1])
    for a in item.findall("Activate"):
        for attr in STRENGTH_ATTRS:
            if a.get(attr) is not None:
                a.set(attr, scaled(a.get(attr), k))
                # a poison's damage, as every poison's: to the nearest 10
                if a.text == "PoisonGrenade" and attr in ("impactDamage", "totalDamage"):
                    a.set(attr, str(int(float(a.get(attr)) / 10 + 0.5) * 10))
        for attr in DURATION_ATTRS:
            if a.get(attr) is not None:
                a.set(attr, scaled(a.get(attr), 1 + (k - 1) / 2))
    stats = {}
    for e in item.findall("ActivateOnEquip"):
        if e.text == "IncrementStat":
            stats[int(e.get("stat"))] = int(e.get("amount"))
            item.remove(e)
    stats = {s: int(round(v * k)) for s, v in stats.items()}
    for name, v in extra.items():
        stats[STAT[name]] = stats.get(STAT[name], 0) + v
    for s, v in stats.items():
        if v:
            el(item, "ActivateOnEquip", "IncrementStat", stat=s, amount=v)


def build_uts(objects, types, root, first_cell):
    """The Empowered bosses' items into root, their sprites as cells first_cell on; returns the
    sprites, the 16x16 ones (items built on a 16x16 sprite, the halos and censers: on the 16x16
    sheet after SPRITES16) and {boss: item}."""
    sets = manifest_sets()
    cells, big, by_boss = [], [], {}
    for n, (boss, name, base_id, k, extra, condition, colours, desc) in enumerate(UTS + ELDER_UTS + LATE_UTS):
        empowered = n < len(UTS) or n >= len(UTS) + len(ELDER_UTS)
        base = objects.get(base_id)
        if base is None:
            raise SystemExit("No base item %s for %s" % (base_id, name))
        assert 0.9 <= k <= 1.5, name
        tex = objects[SPRITE_FROM.get(name, base_id)].find("Texture")
        s = sets[tex.findtext("File")]
        index = int(tex.findtext("Index"), 0)
        img = Image.open(os.path.join(ROOT, "client", "src", s["file"])).convert("RGBA")
        cols = img.width // s["w"]
        x0, y0 = (index % cols) * s["w"], (index // cols) * s["h"]
        cell = img.crop((x0, y0, x0 + s["w"], y0 + s["h"]))
        large = recolour(cell, colours) if cell.size == (16, 16) else None
        if cell.size != (8, 8):
            cell = cell.resize((8, 8), Image.NEAREST)
        cells.append(draw_art(ITEM_ART[name]) if name in ITEM_ART else recolour(cell, colours))

        item = copy.deepcopy(base)
        item.set("type", types.get(name))
        item.set("id", name)
        for tag in DROP_TAGS:
            for e in item.findall(tag):
                item.remove(e)
        tex = item.find("Texture")
        tex.find("File").text = "resurrection8x8"
        tex.find("Index").text = str(first_cell + n)
        if large is not None:
            tex.find("File").text = "resurrection16x16"
            tex.find("Index").text = str(len(SPRITES16) + len(big))
            big.append(large)
        scale_item(item, k, extra, condition)
        for a in item.findall("Activate"):
            for attr, v in ACTIVATE_ATTRS.get(name, {}).items():
                a.set(attr, v)
        if name in TRAILS:
            for p in item.iter("Projectile"):
                for old in p.findall("ParticleTrail"):
                    p.remove(old)
                el(p, "ParticleTrail", TRAILS[name])
        power, rows = POWERS[name]
        el(item, "RelicPower", power)
        info = item.find("ExtraTooltipData")
        if info is None:
            info = el(item, "ExtraTooltipData")
        who = bare(name_of(objects[boss]))
        if name in ALSO_ELDER:
            drop = "the Elder %s, and more often the Empowered one" % who
        else:
            drop = ("the Empowered " if empowered else "the Elder ") + who
        el(info, "EffectInfo", name="Drop location", description=drop)
        for trigger, when, what in rows:
            el(info, "EffectInfo", name=trigger, when=when, description=what)
        el(item, "Description", desc.strip())
        el(item, "BagType", 6)
        el(item, "FameBonus", 7)
        el(item, "feedPower", 1200)
        el(item, "Soulbound")
        root.append(item)
        if empowered:
            by_boss[boss] = name
    return cells, big, by_boss


def sheet(sprites, cell, extra=()):
    img = Image.new("RGBA", (cell * (len(sprites) + len(extra)), cell), (0, 0, 0, 0))
    for k, im in enumerate(extra):
        img.paste(im, ((len(sprites) + k) * cell, 0))
    for k, rows in enumerate(sprites):
        assert len(rows) == cell and all(len(r) == cell for r in rows), (k, cell)
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != ".":
                    img.putpixel((k * cell + x, y), PALETTE[ch] + (255,))
    return img


# --- data --------------------------------------------------------------------------------------
def load_objects():
    objects = {}
    own = {os.path.abspath(p) for p in OUTPUTS}
    for dirpath, _, files in os.walk(XML_DIR):
        for f in sorted(files):
            path = os.path.join(dirpath, f)
            if not f.endswith(".xml") or os.path.abspath(path) in own:
                continue
            text = re.sub(r"<\?xml[^>]*\?>", "", open(path, encoding="utf-8-sig", errors="replace").read())
            try:
                root = ET.fromstring("<r>" + text + "</r>")
            except ET.ParseError:
                continue
            for o in root.iter("Object"):
                if o.get("id"):
                    objects[o.get("id")] = o
    return objects


class Types:
    def __init__(self):
        self.map = json.load(open(TYPES)) if os.path.exists(TYPES) else {}

    def get(self, oid):
        if oid not in self.map:
            used = {int(v, 16) for v in self.map.values()}
            free = next(t for t in range(*TYPE_RANGE) if t not in used)
            self.map[oid] = "0x%04X" % free
        return self.map[oid]

    def save(self):
        os.makedirs(os.path.dirname(TYPES), exist_ok=True)
        with open(TYPES, "w", newline="\n") as f:
            json.dump(dict(sorted(self.map.items(), key=lambda kv: int(kv[1], 16))), f, indent=1)
            f.write("\n")


def el(parent, tag, text=None, **attrs):
    e = ET.SubElement(parent, tag, {k: str(v) for k, v in attrs.items()})
    if text is not None:
        e.text = str(text)
    return e


# bosses whose own name begins with "The", which their Elder version's leaves out
NAMES = {"Elder shtrs Bridge Sentinel": "The Forgotten Sentinel", "Elder shtrs The Forgotten King": "The Forgotten King",
         "Elder LH Marble Colossus": "The Marble Colossus", "Elder LH Void Entity": "The Void Entity"}


def name_of(boss):
    """The boss's name as players read it, without "Elder"."""
    display = boss.findtext("DisplayId") or boss.get("id")
    return NAMES.get(boss.get("id"), re.sub(r"^Elder ", "", display))


def bare(name):
    """A name after "the Empowered" or "the Elder": without its own "The"."""
    return re.sub(r"^The ", "", name)


def add_shot(obj, pid, object_id, speed, damage, size, life, effects, multi):
    p = el(obj, "Projectile", id=pid)
    el(p, "ObjectId", object_id)
    el(p, "Speed", speed)
    el(p, "Damage", damage)
    el(p, "Size", size)
    el(p, "LifetimeMS", life)
    for name, secs in effects:
        el(p, "ConditionEffect", name, duration=secs)
    if multi:
        el(p, "MultiHit")


def soul_damage(boss):
    """The soul bolt's damage: about the boss's middling shot."""
    dmg = sorted(int(p.findtext("Damage") or 0) for p in boss.iter("Projectile") if int(p.findtext("Damage") or 0) > 0)
    return max(20, int(dmg[len(dmg) // 2] * 0.9)) if dmg else 60


def souls(parent, rate, min_r, max_r, speed, rise, life, size=5, z=0.15):
    el(parent, "Effect", "Souls", color="0x7DFFCF", color2="0x148C5E", rate=rate, minRadius=min_r, maxRadius=max_r,
       speed=speed, rise=rise, life=life, lifeVariance=round(life * 0.25, 2), size=size, zOffset=z)


def build(objects, types):
    root = ET.Element("Objects")
    root.text = "\n\t"

    relic = el(root, "Object", type=types.get(RELIC), id=RELIC)
    el(relic, "Class", "Equipment")
    el(relic, "Item")
    tex = el(relic, "Texture")
    el(tex, "File", "resurrection8x8")
    el(tex, "Index", 0)
    el(relic, "SlotType", 10)
    el(relic, "Ethereal")
    el(relic, "Description", "A dark, glowing artifact pulsing with unstable soul energy. Used beside the remains of a fallen "
                             "Elder boss, still circled by its escaping souls, it raises that boss again in its Empowered "
                             "form: stronger, faster and richer in loot.")
    el(relic, "ExtraTooltipData")
    info = relic.find("ExtraTooltipData")
    el(info, "EffectInfo", name="On Use", description="Raises a fallen Elder boss in its Empowered form, within 3 tiles.")
    el(relic, "Sound", "use_key")
    el(relic, "Consumable")
    el(relic, "BagType", 9)
    el(relic, "Activate", "Resurrect", radius=3)
    el(relic, "feedPower", 500)

    bolt = el(root, "Object", type=types.get(SOUL_BOLT), id=SOUL_BOLT)
    el(bolt, "Class", "Projectile")
    tex = el(bolt, "Texture")
    el(tex, "File", "resurrection8x8")
    el(tex, "Index", 1)

    ritual = el(root, "Object", type=types.get(RITUAL_SOUL), id=RITUAL_SOUL)
    el(ritual, "Class", "GameObject")
    tex = el(ritual, "Texture")
    el(tex, "File", "resurrection16x16")
    el(tex, "Index", 0)
    el(ritual, "Size", 140)
    el(ritual, "Z", 1.2)
    el(ritual, "ShadowSize", 60)
    el(ritual, "NoMiniMap")
    souls(ritual, 30, 0.2, 1.4, 0.11, 1.4, 1.4, size=6, z=0.4)

    wail = el(root, "Object", type=types.get(WAILING_SOUL), id=WAILING_SOUL)
    el(wail, "Class", "Character")
    el(wail, "Enemy")
    tex = el(wail, "Texture")
    el(tex, "File", "resurrection16x16")
    el(tex, "Index", 1)
    el(wail, "Size", 80)
    el(wail, "MaxHitPoints", 1000)
    el(wail, "Defense", 10)
    el(wail, "Flying")
    el(wail, "HitSound", "monster/ghosts_hit")
    el(wail, "DeathSound", "monster/ghosts_death")
    el(wail, "Exp", 50)
    el(wail, "StasisImmune")
    souls(wail, 8, 0.1, 0.6, 0.06, 0.6, 0.9, size=4, z=0.3)
    p = el(wail, "Projectile", id=0)
    el(p, "ObjectId", SOUL_BOLT)
    el(p, "Speed", 60)
    el(p, "Damage", 100)
    el(p, "Size", 70)
    el(p, "LifetimeMS", 1800)
    el(p, "ConditionEffect", "Slowed", duration=1.5)

    ut_cells, ut_big, uts = build_uts(objects, types, root, len(SPRITES8))
    config = []
    data = wiki_data.Data()
    for boss_id, dungeon in BOSSES:
        boss = objects.get(boss_id)
        if boss is None:
            raise SystemExit("No object data for %s" % boss_id)
        name = name_of(boss)
        size = int(boss.findtext("Size") or 100)

        corpse_id = boss_id + " Remains"
        corpse = el(root, "Object", type=types.get(corpse_id), id=corpse_id)
        el(corpse, "DisplayId", "Remains of " + name)
        el(corpse, "Class", "GameObject")
        for t in ("Texture", "AnimatedTexture", "RandomTexture"):
            if boss.find(t) is not None:
                corpse.append(copy.deepcopy(boss.find(t)))
        el(corpse, "Size", size)
        el(corpse, "Corpse")
        el(corpse, "NoMiniMap")
        el(corpse, "ShadowSize", 0)
        el(corpse, "Sound", "monster/necromantic_chant", id=0)
        el(corpse, "Sound", "monster/necromantic_blast", id=1)
        souls(corpse, 12, 0.5 * size / 100, 1.6 * size / 100 + 0.6, 0.035, 0.35, 2.6)

        emp_id = "Empowered " + boss_id
        emp = copy.deepcopy(boss)
        emp.set("type", types.get(emp_id))
        emp.set("id", emp_id)
        disp = emp.find("DisplayId")
        if disp is None:
            disp = ET.Element("DisplayId")
            emp.insert(0, disp)
        disp.text = "Empowered " + bare(name)
        for tex in list(emp.iter("AnimatedTexture")):
            if tex.findtext("File") in RAISED_SHEETS:
                sheet_name, earlier = RAISED_SHEETS[tex.findtext("File")]
                tex.find("Index").text = str(int(tex.findtext("Index"), 0) - earlier)
                tex.find("File").text = sheet_name
        se = emp.find("Size")
        if se is None:
            se = el(emp, "Size", size)
        se.text = str(round(size * 1.2))
        for e in emp.findall("Effect"):
            emp.remove(e)
        souls(emp, 10, 0.4 * size / 100, 1.2 * size / 100 + 0.5, 0.05, 0.6, 1.8, size=5, z=0.3)
        # a raised boss is a quest (the arrow, its health at the top of the screen), even the Horrific
        # Creation, whose Elder isn't one: the lab is cleared when Dr Terrible falls
        for t in ("Quest", "StasisImmune", "ParalyzeImmune", "StunImmune", "DazedImmune"):
            if emp.find(t) is None:
                el(emp, t)
        dmg = soul_damage(boss)
        p = el(emp, "Projectile", id=SOUL_BOLT_ID)
        el(p, "ObjectId", SOUL_BOLT)
        el(p, "Speed", 55)
        el(p, "Damage", dmg)
        el(p, "Size", 80)
        el(p, "LifetimeMS", 2600)
        el(p, "ConditionEffect", "Quiet", duration=SOUL_QUIET)
        el(p, "MultiHit")
        p = el(emp, "Projectile", id=SOUL_BOLT_ID + 1)
        el(p, "ObjectId", SOUL_BOLT)
        el(p, "Speed", 90)
        el(p, "Damage", round(dmg * 0.7))
        el(p, "Size", 65)
        el(p, "LifetimeMS", 1600)
        el(p, "ConditionEffect", "Slowed", duration=2)
        el(p, "ConditionEffect", "Quiet", duration=SOUL_QUIET)
        # the phases' shots (core/resurrection/EmpoweredPhases.cs): a heavy, slow soul orb, a fast
        # soul shard, and the boss's own signature shots from SIGNATURE_SHOT_ID on
        quiet = (("Quiet", SOUL_QUIET),)
        shots = [(SOUL_BOLT, 28, 1.3, 140, 4200, quiet, True), (SOUL_BOLT, 110, 0.6, 60, 1200, quiet, False)]
        for i, (obj, speed, factor, psize, life, effects, multi) in enumerate(shots):
            add_shot(emp, SOUL_BOLT_ID + 2 + i, obj, speed, round(dmg * factor), psize, life, effects, multi)
        for i, (obj, speed, factor, psize, life, effects) in enumerate(SIGNATURE_SHOTS.get(boss_id, ())):
            add_shot(emp, SIGNATURE_SHOT_ID + i, obj, speed, round(dmg * factor), psize, life, effects, False)
        for o in emp.iter("ObjectId"):
            if o.text.startswith("Elder ") and o.text[6:] in RAISED_SHOTS:
                o.text = "Raised " + o.text[6:]
        root.append(emp)

        # the boss's own item drops, rolled again by the Empowered form: twice as likely (ten points
        # more at most), its Potions of Max and keys at chances of their own (MAX_POTION, KEY_MOST)
        loot = []
        drops = data.drops(boss_id)
        stats = {i for k, i, _ in drops if k == "item" and i.startswith("Potion of Max ") and i not in MAX_POTIONS}
        for kind, item, chance in drops:
            if kind != "item" or not chance or item == RELIC or item in SEASONAL or item == uts.get(boss_id) or any(item == i for i, _ in loot):
                continue
            white = WHITE_CHANCES.get(item)
            if white is not None:
                loot.append((item, white))
            elif item.startswith("Potion of Max "):
                loot.append((item, MAX_POTIONS.get(item, round(MAX_POTION / max(1, len(stats)), 4))))
            elif item.endswith(" Key"):
                loot.append((item, min(chance, KEY_MOST)))
            else:
                loot.append((item, round(min(chance * 2, chance + 0.1, 1.0), 4)))
        loot.append((uts[boss_id], UT_CHANCE))
        config.append({"boss": boss_id, **({"fallen": FALLEN[boss_id]} if boss_id in FALLEN else {}), "dungeon": dungeon, "name": name, "corpse": corpse_id, "empowered": emp_id,
                       "soulDamage": dmg, "loot": [[i, c] for i, c in loot],
                       # for the wiki: its item, the top-tier item it's built on, and how much stronger
                       "item": uts[boss_id], "itemBase": BASES[boss_id], "itemStrength": STRENGTH[boss_id]})

    ET.indent(root, "\t")
    xml = '<?xml version="1.0" encoding="utf-8"?>\n<!-- Generated by tools/build_resurrection.py: do not edit. -->\n' + ET.tostring(root, encoding="unicode") + "\n"
    cfg = {"relic": RELIC, "relicChance": RELIC_CHANCE, "relicThreshold": RELIC_THRESHOLD, "corpseSeconds": CORPSE_SECONDS,
           "ritualSoul": RITUAL_SOUL, "wailingSoul": WAILING_SOUL, "soulBolt": SOUL_BOLT_ID, "bosses": config}
    return xml, cfg, ut_cells, ut_big


# --- sound -------------------------------------------------------------------------------------
RATE = 22050


def chant():
    """Three seconds of low voices: a few detuned, breathy "oh"s swelling under a drone."""
    n = int(RATE * 3.0)
    rnd = random.Random(7)
    voices = [(55.0, 0.0), (55.4, 1.1), (82.4, 2.3), (110.2, 0.7), (65.4, 1.9)]
    # an "oh" formant: peaks near 400 and 800 Hz, by additive harmonics weighted near them
    out = []
    noise = 0.0
    for i in range(n):
        t = i / RATE
        env = min(1.0, t / 1.6) * (1.0 if t < 2.6 else max(0.0, (3.0 - t) / 0.4))
        trem = 0.75 + 0.25 * math.sin(2 * math.pi * 3.1 * t)
        s = 0.0
        for f0, ph in voices:
            f = f0 * (1 + 0.004 * math.sin(2 * math.pi * 4.7 * t + ph))
            for h in range(1, 18):
                fh = f * h
                w = math.exp(-((fh - 420) / 160) ** 2) + 0.6 * math.exp(-((fh - 820) / 220) ** 2) + 0.25 / h
                s += w * math.sin(2 * math.pi * fh * t + ph * h)
        noise = 0.97 * noise + 0.03 * (rnd.random() * 2 - 1)
        out.append((s / 9.0 + noise * 0.6) * env * trem)
    return out


def blast():
    """A dark pulse: a falling sub boom, a crack of noise and a shimmering tail."""
    n = int(RATE * 2.2)
    rnd = random.Random(11)
    out = []
    phase = 0.0
    lp = 0.0
    for i in range(n):
        t = i / RATE
        f = 30 + 110 * math.exp(-t * 6)
        phase += 2 * math.pi * f / RATE
        boom = math.sin(phase) * math.exp(-t * 2.2)
        lp = 0.8 * lp + 0.2 * (rnd.random() * 2 - 1)
        crack = lp * math.exp(-t * 9) * 1.4
        shimmer = sum(math.sin(2 * math.pi * fr * t) for fr in (660, 990, 1320)) / 3 * 0.18 * math.exp(-t * 2.5) * min(1, t * 8)
        out.append(boom + crack + shimmer)
    return out


def write_sound(samples, path):
    peak = max(abs(s) for s in samples) or 1
    tmp = tempfile.mkdtemp()
    try:
        wav = os.path.join(tmp, "s.wav")
        with wave.open(wav, "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(RATE)
            w.writeframes(b"".join(struct.pack("<h", int(s / peak * 0.89 * 32767)) for s in samples))
        ffmpeg = shutil.which("ffmpeg")
        if not ffmpeg:
            raise SystemExit("--sounds needs ffmpeg on the PATH")
        subprocess.run([ffmpeg, "-loglevel", "error", "-y", "-i", wav, "-ac", "1", "-ar", "44100", "-b:a", "96k", path], check=True)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


# ---- the Necromantic weapons' own shots ----
#
# Each weapon (and the Quiver, the Bulwark and the Twilight Cataclysm, which shoot) fires a shot
# of its own look rather than its base's: an 8x8 sprite drawn here from shapes, pointing up and
# to the right as RotMG's shots do (<AngleCorrection>1</AngleCorrection>), in cells SHOT_FIRST on
# of Resurrection8x8.png, and a Projectile object for it. `--shots` writes only these, into the
# sheet and both copies of Resurrection.xml as they are (the items there were tuned by hand
# since a full run); a full run adds them too.

SHOT_FIRST = 64


def _rgb(c):
    return ((c >> 16) & 0xFF, (c >> 8) & 0xFF, c & 0xFF, 255)


def _crescent(front, mid, back):
    """A slash: a thick arc swept forward, bright along its edge, darker behind."""
    def f(u, v):
        d = math.hypot(u + 1.9, v)
        if not 2.6 <= d <= 4.5 or abs(math.atan2(v, u + 1.9)) > math.radians(68):
            return None
        if d > 3.85:
            return front
        return mid if d > 3.2 else back
    return f


def _cutlass(u, v):
    c = _crescent(0xE8FFFF, 0x30B8A8, 0x10706A)(u, v)
    if c is None and -3.2 < u < -2.2 and abs(abs(v) - 2.6) < 0.5:
        return 0x60D0E0          # spray thrown off its tips
    return c


def _widowfang(u, v):
    if -2.4 <= u <= 3.9:
        half = 1.35 * (3.9 - u) / 6.3
        if abs(v) <= half + 0.05:
            if u > 2.6:
                return 0xF0FFE0
            return 0xD0FF90 if abs(v) < half * 0.45 else 0x58C030
    if math.hypot(u + 3.4, v - 1.1) < 0.55 or math.hypot(u + 3.0, v + 1.3) < 0.5:
        return 0xB050FF          # venom dripping off it
    return None


def _arrow(head, head_edge, shaft, fletch, fletch2):
    def f(u, v):
        if 1.3 <= u <= 4.2 and abs(v) <= 1.7 * (4.2 - u) / 2.9:
            return head if abs(v) < 0.9 * (4.2 - u) / 2.9 else head_edge
        if -3.6 <= u < 1.3 and abs(v) < 0.5:
            return shaft
        if -4.3 <= u <= -2.0 and 0.5 <= abs(v) <= 0.5 + 0.9 * (u + 4.3) / 2.3:
            return fletch if (u * 2) % 2 < 1 else fletch2
        return None
    return f


def _orb(core, glow, rim, tail, tail2, split=None):
    """A bolt: a glowing ball and the tail it streams behind it."""
    def f(u, v):
        d = math.hypot(u - 1.6, v)
        if d < 2.1:
            if d < 0.8:
                return core
            if split and d >= 1.4:
                return split[0] if v < 0 else split[1]
            return glow if d < 1.5 else rim
        if u < 1.6 and abs(v) < 1.7 * (u + 4.0) / 5.6:
            return tail if (u + 4.0) / 5.6 > 0.5 else tail2
        return None
    return f


def _drop(u, v):
    if math.hypot(u - 1.2, v + 0.7) < 0.6:
        return 0xFF8098
    d = math.hypot(u - 0.9, v)
    if d < 2.0:
        return 0xC01030 if d < 1.5 else 0x700018
    if -3.9 <= u < 0.9 and abs(v) < 1.55 * (u + 3.9) / 4.8:
        return 0xA00820
    return None


def _event_horizon(u, v):
    if math.hypot(u - 3.0, v) < 0.7:
        return 0xFFFFFF          # light caught at its tip
    c = _arrow(0x281040, 0xA070FF, 0x180828, 0x8040FF, 0xC0A0FF)(u, v)
    if c is None and 1.0 <= u <= 2.6 and abs(v) <= 1.9 and abs(v) > 1.3:
        return 0x5020A0          # the dark it drags behind its head
    return c


def _twilight(u, v):
    c = _orb(0xFFFFFF, 0xFFF0E0, 0xC070FF, 0xFF8040, 0x60C8FF, split=(0xFF8040, 0x60C8FF))(u, v)
    if c in (0xFF8040, 0x60C8FF) and math.hypot(u - 1.6, v) >= 2.1:
        return 0xFF8040 if v < 0 else 0x60C8FF    # the tail streams fire on one side, ice on the other
    return c


# the ankh, upright (it spins as it flies: <Rotation>)
_ANKH = [
    "...GG...",
    "..G..G..",
    "..g..g..",
    "...Gg...",
    ".GGWGGG.",
    "...Wg...",
    "...Gg...",
    "...gg...",
]

# item: (its shot's id, how it's drawn, extra XML for the shot)
SHOTS = {
    "Dreadstump's Drowned Cutlass": ("Drowned Cutlass Slash", _cutlass, {}),
    "Widowfang": ("Widowfang Venom", _widowfang, {}),
    "Quiver of the Feathered Serpent": ("Feathered Serpent Arrow", _arrow(0xFFE070, 0xB08020, 0xD0A040, 0x30D080, 0xE04030), {}),
    "Gorgon's Gaze": ("Gorgon's Stone Arrow", _arrow(0xD8E0C8, 0x70786A, 0x9A9C90, 0x50A040, 0x2E6A28), {}),
    "Archdemon's Soulfire Staff": ("Soulfire Bolt", _orb(0xFFFFC0, 0xFFC040, 0xFF4020, 0xE02010, 0x701008), {}),
    "Sanguine Wand of Ruthven": ("Sanguine Bolt", _drop, {}),
    "Wyrmfire Katana": ("Wyrmfire Slash", _crescent(0xFFF0A0, 0xFF7020, 0xB02010), {}),
    "Bulwark of Bes": ("Ankh of Bes", _ANKH, {"Rotation": "150"}),
    "Twilight Cataclysm": ("Twilight Bolt", _twilight, {}),
    "Bow of the Event Horizon": ("Event Horizon Arrow", _event_horizon, {}),
    "Hands of the Horrific Creation": ("Overcharged Fist", _crescent(0xF0FCFF, 0x7FD4FF, 0xC05878), {}),
}


def shot_cell(art):
    """An 8x8 sprite: rows of text (G gold, g its shade, W white) or a shape f(u, v) -> colour,
    u forward (up and to the right on the sprite) and v across, in pixels from its middle."""
    img = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    if isinstance(art, list):
        colours = {"G": 0xFFD050, "g": 0xB08020, "W": 0xFFF8D0}
        for y, row in enumerate(art):
            for x, ch in enumerate(row):
                if ch in colours:
                    img.putpixel((x, y), _rgb(colours[ch]))
        return img
    for y in range(8):
        for x in range(8):
            dx, dy = x - 3.5, y - 3.5
            u, v = (dx - dy) / math.sqrt(2), (dx + dy) / math.sqrt(2)
            c = art(u, v)
            if c is not None:
                img.putpixel((x, y), _rgb(c))
    return img


def shot_xml(types, name, shot, n, extra):
    o = ET.Element("Object", {"type": types.get(shot), "id": shot})
    el(o, "Class", "Projectile")
    tex = el(o, "Texture")
    el(tex, "File", "resurrection8x8")
    el(tex, "Index", SHOT_FIRST + n)
    if "Rotation" not in extra:
        el(o, "AngleCorrection", 1)
    for tag, text in extra.items():
        el(o, tag, text)
    return o


def apply_shots(types):
    """Draws the shots into Resurrection8x8.png and gives the items in both Resurrection.xml their
    shots, as the files are now."""
    s8 = Image.open(SHEET8).convert("RGBA")
    width = (SHOT_FIRST + len(SHOTS)) * 8
    if s8.width < width:
        grown = Image.new("RGBA", (width, 8), (0, 0, 0, 0))
        grown.paste(s8, (0, 0))
        s8 = grown
    objects = []
    for n, (name, (shot, art, extra)) in enumerate(SHOTS.items()):
        s8.paste(shot_cell(art), ((SHOT_FIRST + n) * 8, 0))
        objects.append((name, shot, shot_xml(types, name, shot, n, extra)))
    s8.save(SHEET8)
    for path in OUTPUTS:
        raw = open(path, "rb").read()
        bom = raw.startswith(b"\xef\xbb\xbf")
        text = raw.decode("utf-8-sig")
        nl = "\r\n" if "\r\n" in text else "\n"
        for name, shot, obj in objects:
            # the shot's own object (again), just before the item's
            text = re.sub(r'[ \t]*<Object type="0x[0-9A-Fa-f]+" id="%s">.*?</Object>\r?\n' % re.escape(shot), "", text, flags=re.S)
            ET.indent(obj, space="\t", level=1)
            block = ("\t" + ET.tostring(obj, encoding="unicode")).replace("\n", nl) + nl
            m = re.search(r'[ \t]*<Object type="0x[0-9A-Fa-f]+" id="%s">(.*?)</Object>' % re.escape(name), text, re.S)
            if m is None:
                sys.exit("%s: no %s" % (path, name))
            body = re.sub(r"<ObjectId>[^<]*</ObjectId>", "<ObjectId>%s</ObjectId>" % shot, m.group(1))
            text = text[:m.start()] + block + text[m.start():m.start(1)] + body + text[m.end(1):]
        with open(path, "wb") as f:
            f.write((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    types.save()


def add_new(xml, cfg, s8, s16):
    """Puts the objects, sprites and bosses the files don't have yet into them, and leaves the rest as it is
    (items there were tuned by hand since a full run)."""
    fresh = {m.group(1): m.group(0) for m in re.finditer(r'\t<Object type="\w+" id="([^"]+)".*?\n\t</Object>\n', xml, re.S)}
    added = []
    for path in OUTPUTS:
        with open(path, encoding="utf-8", newline="") as f:
            text = f.read()
        added = [i for i in fresh if ' id="%s"' % i not in text]
        end = text.rindex("</Objects>")
        text = text[:end] + "".join(fresh[i] for i in added).replace("\n", "\r\n") + text[end:]
        with open(path, "w", encoding="utf-8", newline="") as f:
            f.write(text)
    # the cells the sheets have already stay as they are
    for path, new in ((SHEET8, s8), (SHEET16, s16)):
        old = Image.open(path).convert("RGBA")
        size = new.height
        out = Image.new("RGBA", (max(old.width, new.width), size), (0, 0, 0, 0))
        out.paste(new, (0, 0))
        for x in range(0, old.width, size):
            cell = old.crop((x, 0, x + size, size))
            if cell.getbbox():
                out.paste(cell, (x, 0))
        out.save(path)
    with open(CONFIG, encoding="utf-8") as f:
        now = json.load(f)
    had = {b["boss"] for b in now["bosses"]}
    now["bosses"] += [b for b in cfg["bosses"] if b["boss"] not in had]
    with open(CONFIG, "w", encoding="utf-8", newline="\n") as f:
        json.dump(now, f, indent=1)
        f.write("\n")
    return added


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--sounds", action="store_true", help="also write the ritual's sounds (needs ffmpeg)")
    ap.add_argument("--preview", help="write the sprites, eight times larger, here")
    ap.add_argument("--shots", action="store_true", help="only (re)write the weapons' shots (SHOTS) into the files as they are")
    ap.add_argument("--new", action="store_true", help="only add what the files don't have yet (a new boss, its remains and its item); "
                                                       "then run tools/elder/looks.py and shots.py")
    args = ap.parse_args()

    types = Types()
    if args.shots:
        apply_shots(types)
        print("resurrection: %d shots" % len(SHOTS))
        return
    xml, cfg, ut_cells, ut_big = build(load_objects(), types)
    s8, s16 = sheet(SPRITES8, 8, ut_cells), sheet(SPRITES16, 16, ut_big)
    if args.new:
        print("added: " + (", ".join(add_new(xml, cfg, s8, s16)) or "nothing"))
        types.save()
        apply_shots(types)
        return
    s8.save(SHEET8)
    s16.save(SHEET16)
    if args.preview:
        prev = Image.new("RGBA", (max(s8.width * 8, s16.width * 8), 8 * 8 + 16 * 8 + 8), (60, 60, 70, 255))
        prev.alpha_composite(s8.resize((s8.width * 8, 64), Image.NEAREST), (0, 0))
        prev.alpha_composite(s16.resize((s16.width * 8, 128), Image.NEAREST), (0, 72))
        prev.save(args.preview)

    for path in OUTPUTS:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(xml)
        # the party buffs reach further (tools/rework_buff_auras.py)
        rework_buff_auras.rework_file(path)
    # the raised bosses' own looks and shots (tools/elder)
    from elder import looks, shots
    looks.apply(("Resurrection.xml",))
    shots.apply(("Resurrection.xml",))
    with open(CONFIG, "w", encoding="utf-8", newline="\n") as f:
        json.dump(cfg, f, indent=1)
        f.write("\n")
    types.save()
    apply_shots(types)
    if args.sounds:
        write_sound(chant(), os.path.join(SFX, "necromantic_chant.mp3"))
        write_sound(blast(), os.path.join(SFX, "necromantic_blast.mp3"))
    print("resurrection: %d bosses, %d types" % (len(cfg["bosses"]), len(types.map)))


if __name__ == "__main__":
    main()
