"""Reads the game's own data for the website's wiki (tools/build_wiki.py): the server's XML (items,
monsters, portals, classes, worlds), the behaviours (who drops which portal, key and item), the
Nexus Bazaar's prices and the chat commands. Nothing here is typed in by hand except the words
for the commands (COMMAND_HELP in build_wiki.py), so the wiki follows the game as it changes.

    python tools/wiki_data.py [dungeons|classes|commands|sets|pets|gear]   # print what it found
"""
import glob
import json
import math
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "source")
XML = os.path.join(SRC, "Shared", "resources", "xml")
WORLDS = os.path.join(SRC, "Shared", "resources", "worlds")
LOGIC = os.path.join(SRC, "WorldServer", "logic")
COMMANDS = os.path.join(SRC, "WorldServer", "core", "commands")
MERCHANTS = os.path.join(SRC, "WorldServer", "core", "objects", "vendors", "MerchantLists.cs")
SEALED = os.path.join(SRC, "WorldServer", "core", "worlds", "SealedDungeons.cs")

# SlotType numbers (ItemConstants): what goes where
WEAPONS = {1: "Sword", 2: "Dagger", 3: "Bow", 8: "Wand", 17: "Staff", 24: "Katana"}
ABILITIES = {4: "Tome", 5: "Shield", 11: "Spell", 12: "Seal", 13: "Cloak", 15: "Quiver", 16: "Helm",
             18: "Poison", 19: "Skull", 20: "Trap", 21: "Orb", 22: "Prism", 23: "Scepter", 25: "Shuriken"}
ARMORS = {6: "Leather armor", 7: "Heavy armor", 14: "Robe"}
RING = 9
SLOT_NAMES = {**WEAPONS, **ABILITIES, **ARMORS}
SLOT_NAMES[RING] = "Ring"
# Items in DoomedRealms.xml (type codes 0xD000 on) that drop like the game's own: the T16
# armours, Oryx the Ascended God's.
OWN_IN_DOOMED = {"Sphinx Leather Armor", "Armor of the Pyramid", "Robe of the Nile"}
# the Doomed Realms slot types, named as the clients name them (ItemConstants)
SLOT_NAMES.update({27: "Wakizashi", 28: "Lute", 30: "Pearl", 32: "Turret", 36: "Dual Blades", 37: "Jacket",
                   126: "Halo", 128: "Summon Scroll", 130: "Fountain", 132: "Censer", 134: "Scepter", 136: "Wings", 138: "Quill", 200: "Martial Art",
                   5000: "Oceanic Spell", 5005: "Cannon"})

STATS = {0: "Max HP", 3: "Max MP", 20: "Attack", 21: "Defense", 22: "Speed", 26: "Vitality", 27: "Wisdom",
         28: "Dexterity"}


def _text(el, tag, default=None):
    child = el.find(tag)
    return child.text.strip() if child is not None and child.text else default


def _int(value, default=0):
    try:
        return int(value, 0) if isinstance(value, str) else int(value)
    except (TypeError, ValueError):
        try:
            return int(float(value))
        except (TypeError, ValueError):
            return default


def _without_calls(text, call):
    """`text` without each `call` (like "ElderLoot(") and its arguments."""
    while call in text:
        i = text.index(call)
        depth, j = 1, i + len(call)
        while depth and j < len(text):
            depth += {"(": 1, ")": -1}.get(text[j], 0)
            j += 1
        text = text[:i] + text[j:]
    return text



# what a world's own code places on its map, which its .jm doesn't hold
# (CrawlingDepthsWorld: its eggs, spiders, sacs and the Son of Arachna)
WORLD_PLACED = {
    "The Crawling Depths": ["Son of Arachna", "Yellow Son of Arachna Giant Egg Sac", "Red Son of Arachna Giant Egg Sac",
                            "Silver Son of Arachna Giant Egg Sac", "Blue Son of Arachna Giant Egg Sac",
                            "Crawling Depths Egg Sac", "Crawling Spider Hatchling", "Crawling Green Spider",
                            "Crawling Grey Spider", "Crawling Grey Spotted Spider", "Crawling Red Spotted Spider",
                            "Crawling Hunter Spider", "Crawling Weaver Spider", "Crawling Stalker Spider",
                            "Crawling Goliath Spider", "Crawling Creeper Spider", "Crawling Skitter Spider"],
    "Lair of Draconis": ["LOD Pyyr the Crimson Dragon", "LOD Nikao the Azure Dragon", "LOD Limoz the Veridian Dragon",
                         "LOD Feargus the Obsidian Dragon", "LOD Crimson Soul Shard", "LOD Azure Soul Shard",
                         "LOD Blue Egg", "LOD Veridian Soul Shard", "LOD Abundant Shield", "LOD Obsidian Soul Shard",
                         "LOD Ivory Wyvern"],
    "Belladonna's Garden": ["vlntns Botany Bella", "Bella Seed", "vlntns Bella Bud 1", "vlntns Red", "vlntns White", "vlntns Yellow"],
    "Beachzone": ["Captain Pinch", "Party Crab", "Giant Beach Ball", "Tiki Barkeep", "Sunburnt Tourist", "Coconut Monkey",
                  "Flaming Tiki", "The Big Kahuna", "Surfing Shark", "Masked Party God", "Conga Dancer", "Party Beach Ball"],
    "Hidden Interregnum": ["Black Blade Ozuchi", "Izel the Grand Shaman", "Pirate Queen Ramm", "Nefret the Pharaoh", "The Wanderer"],
    "The Machine": ["Null", "USWest", "USWest2", "USWest3", "USNorthWest", "USSouthWest", "USSouth", "USSouth2",
                    "USSouth3", "USMidWest", "USMidWest2", "EUWest", "EUWest2", "USEast", "USEast2", "USEast3",
                    "EUEast", "EUSouth", "EUSouthWest", "EUNorth", "EUNorth2", "AsiaEast", "AsiaSouthEast",
                    "Australia"],
    "The Ivory Wyvern": ["LOD Ivory Wyvern"],
    "The Elder Ivory Wyvern": ["Elder Ivory Wyvern"],
}
WORLD_PLACED["Elder Beach Zone"] = ["Elder " + m for m in WORLD_PLACED["Beachzone"]]
# (the same hall, with Elder monsters)
WORLD_PLACED["Lair of Elder Draconis"] = [
    "Elder Ivory Wyvern" if m == "LOD Ivory Wyvern" else "Elder " + m for m in WORLD_PLACED["Lair of Draconis"]]

class Data:
    def __init__(self):
        self.objects = {}       # id -> dict (every Object in the server's XML)
        self.elements = {}      # id -> the XML element
        self.worlds = {}        # world id -> dict
        self._load_xml()
        self._load_worlds()
        self.inits = self._load_behaviours()

    # --- XML ---------------------------------------------------------------------------------
    def _load_xml(self):
        for path in sorted(glob.glob(os.path.join(XML, "**", "*.xml"), recursive=True)):
            if os.path.basename(path) in ("Dungeons.xml", "Worlds.xml") or path.endswith("Worlds.xml"):
                continue
            try:
                root = ET.parse(path).getroot()
            except ET.ParseError:
                continue
            for el in root.iter("Object"):
                oid = el.get("id")
                if not oid:
                    continue
                o = {
                    "id": oid,
                    "type": _int(el.get("type")),
                    "file": os.path.relpath(path, XML).replace(os.sep, "/"),
                    "class": _text(el, "Class", ""),
                    "name": _text(el, "DisplayId") or oid,
                    "desc": (_text(el, "Description", "") or "").replace("\\n", "\n"),
                    "slot": _int(_text(el, "SlotType"), -1),
                    "tier": _int(_text(el, "Tier"), -1),
                    "bag": _int(_text(el, "BagType"), 0),
                    "item": el.find("Item") is not None,
                    "enemy": el.find("Enemy") is not None,
                    "quest": el.find("Quest") is not None,
                    "oryx": el.find("Oryx") is not None,
                    "soulbound": el.find("Soulbound") is not None,
                    "consumable": el.find("Consumable") is not None,
                    "hp": _int(_text(el, "MaxHitPoints"), 0),
                    "defense": _int(_text(el, "Defense"), 0),
                    "level": _int(_text(el, "Level"), 0),
                    "dungeon": _text(el, "DungeonName"),
                    "activates": [(a.text or "").strip() for a in el.findall("Activate")],
                    "activate_attrs": [dict(a.attrib, effect=(a.text or "").strip()) for a in el.findall("Activate")],
                    "admin_only": el.find("AdminOnly") is not None,
                    "player": el.find("Player") is not None,
                }
                self.objects[oid] = o
                self.elements[oid] = el

    def name(self, oid):
        o = self.objects.get(oid)
        if o is None:
            # the server matches ids whatever their case: a behaviour's "lod Ivory Wyvern" is the
            # XML's "LOD Ivory Wyvern"
            if not hasattr(self, "_by_lower"):
                self._by_lower = {k.lower(): v for k, v in self.objects.items()}
            o = self._by_lower.get(oid.lower())
        # (a name kept in the language file, as the cloths', is its id)
        return o["name"] if o and not o["name"].startswith("{") else oid

    # worlds laid out anew by a world class of their own rather than <RandomLayout>
    # (source/WorldServer/core/worlds/impl/CandylandWorld.cs, CursedLibraryWorld.cs, TombWorld.cs, DocksWorld.cs, TheatreWorld.cs,
    # NestWorld.cs, ForestMazeWorld.cs)
    GENERATED_WORLDS = {"Candyland Hunting Grounds", "Cursed Library", "Tomb of the Ancients", "Deadwater Docks",
                        "Puppet Master's Theatre", "The Nest", "Forest Maze"}

    def _load_worlds(self):
        for fn in ("Dungeons.xml", os.path.join("custom", "DoomedRealmsWorlds.xml")):
            root = ET.parse(os.path.join(XML, fn)).getroot()
            for el in root.iter("World"):
                wid = el.get("id")
                rl = el.find("RandomLayout")
                self.worlds[wid] = {
                    "id": wid,
                    "file": fn,
                    "map": _text(el, "MapJM") or _text(el, "Map"),
                    "random": rl is not None or wid in self.GENERATED_WORLDS,
                    "goals": [g.text for g in rl.findall("Goal")] if rl is not None else [],
                    "dungeon": el.find("Dungeon") is not None,
                    "name": _text(el, "DisplayName") or wid,
                }

    def map_objects(self, world):
        """The objects a world's map places (its .jm's tile dictionary)."""
        path = world.get("map")
        if not path:
            return []
        full = os.path.join(WORLDS, path.replace("/", os.sep))
        if not os.path.isfile(full):
            # maps are looked up without regard to case
            want = full.lower()
            for f in glob.glob(os.path.join(WORLDS, "**", "*.jm"), recursive=True):
                if f.lower() == want:
                    full = f
                    break
            else:
                return []
        with open(full, encoding="utf-8-sig") as f:
            try:
                jm = json.load(f)
            except ValueError:
                return []
        found = []
        for tile in jm.get("dict", []):
            for obj in tile.get("objs") or []:
                if obj.get("id") and obj["id"] not in found:
                    found.append(obj["id"])
        found += [o for o in WORLD_PLACED.get(world.get("id"), []) if o not in found]
        return found

    # --- behaviours --------------------------------------------------------------------------
    def _load_behaviours(self):
        """{monster id: [source text of each hand-written .Init block]}; the generated Doomed
        Realms monsters go in self.doomed ({monster id: its definition}), used only where no
        hand-written behaviour replaces it (as InitDoomed does)."""
        inits = {}
        # .Init("x", ...), or .Init(O4, ...) with the name in a constant (private const string O4 =
        # "Oryx the Mad God 4";), which may be in another file of the partial class, or in a class of
        # its own (.Init(Serpent.Champion, ...), Wyrmcoil.cs)
        start = re.compile(r'\.Init(Doomed)?\(\s*(E\(|Elder\()?\s*(?:"([^"]+)"|([A-Za-z_][\w.]*)\s*,)')
        doomed_names = {}
        paths = [p for p in glob.glob(os.path.join(LOGIC, "**", "*.cs"), recursive=True)
                 if os.path.basename(p) != "DoomedMonsters.cs"]
        texts = {}
        consts = {}
        for path in paths:
            with open(path, encoding="utf-8-sig") as f:
                texts[path] = f.read()
            consts.update(re.findall(r'\bconst string (\w+)\s*=\s*"([^"]+)"\s*;', texts[path]))
            cls = None
            for m in re.finditer(r'\bclass (\w+)|\bconst string ([^;]+);', texts[path]):
                cls = m.group(1) or cls
                for k, v in re.findall(r'(\w+)\s*=\s*"([^"]+)"', m.group(2) or ""):
                    consts["%s.%s" % (cls, k)] = v
        for path in paths:
            text = texts[path]
            # a drop's chance named by a constant of the file (private const double FamilyGear =
            # 1 / 75.0;, BehaviorDb.BlackBetween.cs): written in as its number
            chances = {k: float(a) / (float(d) if d else 1) for k, a, d in re.findall(
                r'\bconst double (\w+)\s*=\s*([0-9.]+)\s*(?:/\s*([0-9.]+))?\s*;', text)}
            if chances:
                text = re.sub(r'((?:ItemLoot|OnePlayerLoot)\(\s*(?:item:\s*)?"[^"]+"\s*,\s*(?:probability:\s*)?)([A-Za-z_]\w*)\b',
                              lambda m: m.group(1) + repr(chances[m.group(2)]) if m.group(2) in chances else m.group(0),
                              text)
            # a file's own loot lists (private static MobDrops[] CourtLoot() => new MobDrops[] {...}),
            # which its monsters call
            helpers = dict(re.findall(r'static MobDrops\[\]\s+(\w+)\(\)\s*=>\s*new MobDrops\[\]\s*\{(.*?)\};', text, re.S))
            # and a shared builder's local ones (MobDrops[] Common() => [ ... ];, BehaviorDb.Draconis.cs)
            # (IceTombTreasure(bool elder): its chances written for both versions)
            helpers.update(re.findall(r'\bMobDrops\[\]\s+(\w+)\((?:bool elder)?\)\s*=>\s*\[(.*?)\];', text, re.S))
            # and one drop a file's monsters share (static MobDrops KeeperLoot() => new Threshold(...);)
            helpers.update(re.findall(r'static MobDrops\s+(\w+)\(\)\s*=>(.*?)\n\s*\);', text, re.S))
            marks = list(start.finditer(text))
            for i, m in enumerate(marks):
                end = marks[i + 1].start() if i + 1 < len(marks) else len(text)
                block = text[m.start():end]
                # (a list may call another: each dragon's own list calls the lair's Common())
                seen, todo = set(), [block]
                while todo:
                    for h in re.findall(r'\b(\w+)\((?:elder|false)?\)', todo.pop()):
                        if h in helpers and h not in seen:
                            seen.add(h)
                            block += helpers[h]
                            todo.append(helpers[h])
                name = m.group(3) or consts.get(".".join(m.group(4).split(".")[-2:]))
                if not name:
                    continue
                if m.group(1):
                    d = re.search(r'DoomedMonsterDefs\.(M_\w+)', block)
                    if d:
                        doomed_names[name] = d.group(1)
                    continue
                # E("x") builds "x" and "Elder x" from one block when the file takes an elder flag;
                # its ElderLoot(...) is the Elder one's only
                if m.group(2) == "E(":
                    inits.setdefault("Elder " + name, []).append(block)
                    block = _without_calls(block, "ElderLoot(")
                inits.setdefault(name, []).append(block)
        self.doomed = {}
        self.elder_loot = {}  # hand-written Elder monsters' loot, from their generated definition
        defs = os.path.join(LOGIC, "doomed", "DoomedMonsters.cs")
        if os.path.isfile(defs):
            with open(defs, encoding="utf-8-sig") as f:
                text = f.read()
            heads = list(re.finditer(r'public static readonly Definition (M_\w+)\s*=', text))
            bodies = {}
            for i, m in enumerate(heads):
                end = heads[i + 1].start() if i + 1 < len(heads) else len(text)
                bodies[m.group(1)] = text[m.end():end]
            for name, mid in doomed_names.items():
                if name not in inits and mid in bodies:
                    self.doomed[name] = bodies[mid]
            # Elder("x") in a hand-written block takes the loot of the generated Elder x (ElderDrops)
            for name, blocks in inits.items():
                mid = "M_" + re.sub(r"\W", "_", name)
                if name.startswith("Elder ") and mid in bodies and any('Elder("' in b for b in blocks):
                    self.elder_loot[name] = bodies[mid]
        # loot DoomedSetup.Drops adds to the generated monsters (DoomedExtraLoot.Extra): {monster: its entry}
        self.extra_loot = {}
        extra = os.path.join(LOGIC, "doomed", "DoomedExtraLoot.cs")
        if os.path.isfile(extra):
            with open(extra, encoding="utf-8-sig") as f:
                text = f.read()
            marks = list(re.finditer(r'\["([^"]+)"\]\s*=\s*\(\)\s*=>', text))
            for i, m in enumerate(marks):
                end = marks[i + 1].start() if i + 1 < len(marks) else text.find("};", m.end())
                self.extra_loot[m.group(1)] = text[m.end():end]
        return inits

    def monsters(self):
        return set(self.inits) | set(self.doomed) | {b["empowered"] for b in self.resurrection()["bosses"]}

    def resurrection(self):
        """The bosses a Necromantic Relic raises (resources/data/resurrection.json, written by
        tools/build_resurrection.py): each Elder boss drops the relic, and its Empowered form drops
        what the Elder boss does and its own loot on top (BossResurrection.Initialize)."""
        if not hasattr(self, "_resurrection"):
            path = os.path.join(ROOT, "source", "Shared", "resources", "data", "resurrection.json")
            self._resurrection = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {"bosses": []}
            # its own loot at what it drops at: pets at Loot.PetDropRate
            pets, rate = self.pet_items(), self.pet_drop_rate()
            for b in self._resurrection["bosses"]:
                b["loot"] = [(i, c * rate if i in pets else c) for i, c in b["loot"]]
            # the Empowered form's numbers (core/resurrection/Empowered.cs): DefenseBonusMax, MaxSouls,
            # and EmpoweredHealth's Curve, (Elder health, times) points on a log scale
            emp = os.path.join(ROOT, "source", "WorldServer", "core", "resurrection", "Empowered.cs")
            text = open(emp, encoding="utf-8-sig").read() if os.path.exists(emp) else ""
            self._resurrection["empowered"] = {k: float(v.rstrip("f")) for k, v in
                                               re.findall(r"const (?:float|int) (\w+) = ([0-9.]+f?);", text)}
            # the raid bosses' and the Trench's own phases (EmpoweredSignatures.cs): boss -> [(name,
            # below this share of health, what it does: the comment over it)]
            sig = os.path.join(ROOT, "source", "WorldServer", "core", "resurrection", "EmpoweredSignatures.cs")
            self._resurrection["signature_phases"] = self._signature_phases(
                open(sig, encoding="utf-8-sig").read() if os.path.exists(sig) else "")
            curve = re.search(r"Curve = \{(.*?)\};", text)
            self._resurrection["empowered_curve"] = [(float(h), float(x)) for h, x in
                                                     re.findall(r"\(([0-9.]+), ([0-9.]+)\)", curve.group(1))] if curve else [(1, 2.5)]
        return self._resurrection

    @staticmethod
    def _signature_phases(text):
        text = text.replace("\r\n", "\n")
        m = re.search(r"const double High = ([0-9.]+), Low = ([0-9.]+);", text)
        shares = {"High": float(m.group(1)), "Low": float(m.group(2))} if m else {}
        out = {}
        for boss, method in re.findall(r'"([^"]+)" => (\w+)\(\),', text):
            body = re.search(r"private static SoulPhase\[\] %s\(\)(.*?)(?=\n        private static |\Z)" % method, text, re.S)
            if not body:
                continue
            phases = []
            for comment, name, below in re.findall(
                    r'((?:[ \t]*// [^\n]*\n)+)[ \t]*new SoulPhase\s*\{\s*Name = "([^"]+)", Below = (\w+|[0-9.]+)',
                    body.group(1)):
                what = " ".join(line.strip()[3:] for line in comment.strip().split("\n"))
                phases.append((name, shares[below] if below in shares else float(below), what))
            out[boss] = phases
        return out

    def empowered_scale(self, elder_hp):
        """How many times its Elder form's health an Empowered boss has (EmpoweredHealth.ScaleFor)."""
        curve = self.resurrection()["empowered_curve"]
        if elder_hp <= curve[0][0]:
            return curve[0][1]
        for (h0, s0), (h1, s1) in zip(curve, curve[1:]):
            if elder_hp <= h1:
                return s0 + (s1 - s0) * math.log(elder_hp / h0) / math.log(h1 / h0)
        return curve[-1][1]

    def empowered_health(self, elder_hp):
        return elder_hp + round(elder_hp * (self.empowered_scale(elder_hp) - 1))

    def empowered_defense_bonus(self, defense):
        """The defense an Empowered boss adds (Empowered.DefenseBonusFor)."""
        top = self.resurrection()["empowered"].get("DefenseBonusMax", 10)
        return max(0, int(math.floor(top * (1 - defense / 100.0) + 0.5)))

    # TierLoot(5, ItemType.Weapon ...) or TierLoot(tier: 5, type: ItemType.Weapon ...)
    # ItemLoot("x", 0.01) or ItemLoot(item: "x", probability: 0.01); OnePlayerLoot("x", 0.5, 0.01)
    # by its one player's chance
    ITEM_LOOT = re.compile(r'(?:ItemLoot|OnePlayerLoot)\(\s*(?:item:\s*)?"([^"]+)"\s*,\s*(?:probability:\s*)?([0-9.]+)')
    ITEM_LOOT_ELDER = re.compile(r'(?:ItemLoot|OnePlayerLoot)\(\s*(?:item:\s*)?"([^"]+)"\s*,\s*(?:probability:\s*)?'
                                 r'elder\s*\?\s*([0-9.]+)\s*:\s*([0-9.]+)')
    # DoomedExtraLoot.Pet("x Generator", 0.02): a pet's generator
    PET_LOOT = re.compile(r'(?<![\w.])Pet\(\s*"([^"]+)"\s*,\s*([0-9.]+)')
    ITEM_LOOT_ID = re.compile(r'(?:ItemLoot|OnePlayerLoot)\(\s*(?:item:\s*)?"([^"]+)"')  # with or without a chance
    TIER_LOOT = re.compile(r'TierLoot\(\s*(?:tier:\s*)?(\d+)\s*,\s*(?:type:\s*)?ItemType\.(\w+)')

    @classmethod
    def tier_loot(cls, block, elder):
        """[(tier, kind)] of a block's tiered loot; `elder ? <Elder's> : <regular's>` tiers read for one."""
        block = re.sub(r'(TierLoot\(\s*)elder\s*\?\s*(\d+)\s*:\s*(\d+)', r'\1\2' if elder else r'\1\3', block)
        return cls.TIER_LOOT.findall(block)

    def _loot_templates(self):
        """{name: source of its list} for the shared drop lists in MobDrops.cs (LootTemplates:
        MountainDrop, the godlands gods'; EventDrop, the realm events'; BasicDrop and StrongerDrop,
        many dungeon bosses')."""
        if not hasattr(self, "_templates"):
            with open(os.path.join(LOGIC, "loot", "MobDrops.cs"), encoding="utf-8-sig") as f:
                text = f.read()
            self._templates = dict(re.findall(r'public static MobDrops\[\] (\w+)\(\)(.*?)\];', text, re.S))
        return self._templates

    def loot_left(self, monster):
        """What a boss leaves its loot in, with loot tables of their own: the chest or balloon it turns
        into or spawns, and its chest spawners (chest_spawners)."""
        out = []
        for block in self.inits.get(monster, []):
            # N("x") in a shared builder is "Elder x" in the Elder version, where there is one
            for m in re.finditer(r'(?:TransformOnDeath|Spawn|TossObject)\(\s*(N\()?"([^"]*(?:Loot|Chest|Balloon|Treasure|Coffin)[^"]*)"', block):
                target = m.group(2)
                if m.group(1) and monster.startswith("Elder ") and "Elder " + target in self.inits:
                    target = "Elder " + target
                if self.objects.get(target, {}).get("class") != "Portal":
                    out.append(target)
        return out + self.chest_spawners().get(monster, [])

    def drops(self, monster, _seen=None):
        """[(kind, id, chance)] a monster drops: kind is 'portal', 'item' or 'tier'. Loot a boss
        leaves in a chest or balloon it turns into or spawns counts as the boss's."""
        seen = _seen or set()
        seen.add(monster)
        res = self.resurrection()
        for b in res["bosses"]:
            if monster == b["empowered"]:
                # the Elder boss's drops as a whole, then its own: both at what they really drop at
                own = [x for x in self.drops(b["boss"]) if x[0] != "portal" and x[1] != res["relic"]]
                return own + [("item", i, c) for i, c in b["loot"]]
        out = []
        for holder in self.loot_left(monster):
            if holder not in seen:
                out.extend(x for x in self.drops(holder, seen) if x[0] != "portal")
        for block in self.inits.get(monster, []):
            elder = monster.startswith("Elder ")
            for m in re.finditer(r'DropPortalOnDeath\(\s*(?:target:\s*)?(?:elder\s*\?\s*"([^"]+)"\s*:\s*)?"([^"]+)"\s*(?:,\s*(?:probability:\s*)?([^,)]+))?', block):
                portal = m.group(1) if (m.group(1) and elder) else m.group(2)
                chance = m.group(3)
                c = _chance(chance)
                if chance and re.match(r'\s*elder\s*\?', chance):
                    two = re.findall(r'[0-9.]+', chance)
                    c = float(two[0] if elder else two[1]) if len(two) >= 2 else c
                # (0 for the Elder version: only the regular boss leads on)
                if c != 0:
                    out.append(("portal", portal, c))
            # TossObject(elder ? "<Elder's>" : "<regular's>", ...) in a shared builder
            for m in re.finditer(r'(?:new Spawn|new TossObject)\(\s*(?:elder\s*\?\s*"([^"]+)"\s*:\s*)?"([^"]+)"', block):
                oid = m.group(1) if (m.group(1) and elder) else m.group(2)
                o = self.objects.get(oid)
                if o and o["class"] == "Portal":
                    out.append(("portal", oid, 1.0))
            # the portals in a set piece it places on death (the Ghost Ship's, on its island)
            for m in re.finditer(r'PlaceMapAtDeath\(\s*"([^"]+)"', block):
                out.extend(("portal", p, 1.0) for p in self.map_portals(m.group(1)))
            block += "".join(self._loot_templates().get(t, "")
                             for t in re.findall(r'LootTemplates\.(\w+)\(\)', block))
            for m in self.ITEM_LOOT.finditer(block):
                out.append(("item", m.group(1), float(m.group(2))))
            # a chance written for both versions of an E("x") block: elder ? <Elder's> : <regular's>
            for m in self.ITEM_LOOT_ELDER.finditer(block):
                out.append(("item", m.group(1), float(m.group(2) if monster.startswith("Elder ") else m.group(3))))
            for tier, kind in self.tier_loot(block, elder):
                out.append(("tier", (kind, int(tier)), None))
        block = self.doomed.get(monster) or self.elder_loot.get(monster)
        if block:
            if monster in self.doomed:
                for m in re.finditer(r'DeathPortal\(\s*T\("([^"]+)"\)\s*,\s*([0-9.]+)', block):
                    out.append(("portal", m.group(1), min(1.0, float(m.group(2)) / 100)))
            for m in re.finditer(r'Tuple\.Create\(\s*([0-9.]+)\s*,\s*\(ILoot\)\s*new ItemLoot\("([^"]+)"', block):
                out.append(("item", m.group(2), float(m.group(1))))
            for m in re.finditer(r'new TierLoot\(\s*(\d+)\s*,\s*ItemType\.(\w+)', block):
                out.append(("tier", (m.group(2), int(m.group(1))), None))
        if monster in self.doomed or monster in self.elder_loot:  # DoomedSetup.Drops, as ElderDrops is too
            extra = self.extra_loot.get(monster, "")
            for m in list(self.ITEM_LOOT.finditer(extra)) + list(self.PET_LOOT.finditer(extra)):
                out.append(("item", m.group(1), float(m.group(2))))
        if any(b["boss"] == monster for b in res["bosses"]):
            out.append(("item", res["relic"], res["relicChance"]))
        out.extend(("item", i, c) for i, c in self.duat_spoils().get(monster, []))
        if _seen is None:  # once, for the monster asked about: pets at Loot.PetDropRate
            rate = self.pet_drop_rate()
            pets = self.pet_items()
            out = [(k, i, c * rate if k == "item" and i in pets and c is not None else c) for k, i, c in out]
        return out

    def duat_spoils(self):
        """{monster: [(item id, chance)]}: what the Duat hands out from its own code rather than a
        loot table (Duat.cs DuatLoot): each keeper's white and Kheperu's two at WhiteChance, and
        Kheperu's Unstable Essence and Essence Stabilizer (an account's first time) for sure."""
        if not hasattr(self, "_duat_spoils"):
            self._duat_spoils = {}
            loot = os.path.join(SRC, "WorldServer", "logic", "behaviors", "Duat.cs")
            db = os.path.join(SRC, "WorldServer", "logic", "db", "BehaviorDb.Duat.cs")
            powers = os.path.join(SRC, "WorldServer", "core", "objects", "player", "Player.DuatPowers.cs")
            if not all(os.path.exists(p) for p in (loot, db, powers)):
                return self._duat_spoils
            text = _read(loot)
            m = re.search(r"WhiteChance\s*=\s*([0-9.]+)\s*(?:/\s*([0-9.]+))?", text)
            white = float(m.group(1)) / (float(m.group(2)) if m.group(2) else 1) if m else None
            keepers = re.search(r"KeeperWhite\s*=[^{]*\{(.*?)\};", text, re.S)
            for keeper, item in re.findall(r'\["([^"]+)"\]\s*=\s*"([^"]+)"', keepers.group(1) if keepers else ""):
                self._duat_spoils.setdefault(keeper, []).append((item, white))
            kh = re.search(r'string\s+Kh\s*=\s*"([^"]+)"', _read(db))
            if kh:
                whites = re.search(r"KheperuWhites\s*=\s*\{([^}]*)\}", text)
                lst = self._duat_spoils.setdefault(kh.group(1), [])
                lst.extend((i, white) for i in re.findall(r'"([^"]+)"', whites.group(1) if whites else ""))
                essence = re.search(r'Essence\s*=\s*"([^"]+)"', text)
                stabilizer = re.search(r'DuatStabilizer\s*=\s*"([^"]+)"', _read(powers))
                lst.extend((x.group(1), 1.0) for x in (essence, stabilizer) if x)
        return self._duat_spoils

    def pet_items(self):
        """The items that give a pet (a PermaPet activate): their generators."""
        if not hasattr(self, "_pet_items"):
            self._pet_items = {oid for oid, o in self.objects.items()
                               if any(a["effect"] == "PermaPet" for a in o["activate_attrs"])}
        return self._pet_items

    def pet_drop_rate(self):
        """Loot.PetDropRate (Loots.cs): the share of its written chance a pet drops at."""
        if not hasattr(self, "_pet_drop_rate"):
            with open(os.path.join(LOGIC, "loot", "Loots.cs"), encoding="utf-8-sig") as f:
                m = re.search(r'PetDropRate\s*=\s*([0-9.]+)', f.read())
            self._pet_drop_rate = float(m.group(1)) if m else 1.0
        return self._pet_drop_rate

    def map_portals(self, path):
        """The portals a set piece (a .jm under resources/worlds) holds."""
        try:
            with open(os.path.join(WORLDS, path), encoding="utf-8-sig") as f:
                entries = json.load(f).get("dict", [])
        except (OSError, ValueError):
            return []
        ids = [o["id"] for e in entries for o in e.get("objs") or []]
        return [i for i in ids if self.objects.get(i, {}).get("class") == "Portal"]

    def chest_spawners(self):
        """{boss: [its chest spawners]}: a "Chest Spawner" opens (its loot balloon or chest) once the
        bosses its (Entity|Entities)NotExistsTransition waits for are gone (the Shatters'), as does
        any other hidden object that waits for a boss and spawns a loot balloon or chest (Shaitan's
        md1 LeftHandSmash)."""
        if not hasattr(self, "_chest_spawners"):
            self._chest_spawners = {}
            for name, blocks in self.inits.items():
                if "Chest Spawner" not in name and (self.objects.get(name, {}).get("enemy") or not any(
                        re.search(r'(?:Spawn|TossObject)\(\s*(?:N\()?"[^"]*(?:Loot|Chest|Balloon|Treasure)[^"]*"', b) for b in blocks)):
                    continue
                for b in blocks:
                    for m in re.finditer(r'Entit(?:y|ies)NotExistsTransition\(((?:[^()]|\([^()]*\))*)\)', b):
                        # N("x") in a shared builder is "Elder x" in the Elder version
                        for n, boss in re.findall(r'(N\()?"([^"]+)"', m.group(1)):
                            if n and name.startswith("Elder ") and "Elder " + boss in self.inits:
                                boss = "Elder " + boss
                            if boss in self.inits and self.objects.get(boss, {}).get("enemy"):
                                self._chest_spawners.setdefault(boss, []).append(name)
        return self._chest_spawners

    def drops_index(self):
        """{portal or item id: [(monster, chance)]}, from every behaviour."""
        idx = {}
        spawners = {s for lst in self.chest_spawners().values() for s in lst}  # their loot is their boss's
        for monster in sorted(self.monsters()):
            if monster in spawners:
                continue
            for kind, oid, chance in self.drops(monster):
                if kind == "item" and oid in sealed_items():
                    continue  # a closed dungeon's key doesn't drop (ItemLoot)
                if kind in ("portal", "item"):
                    lst = idx.setdefault(oid, [])
                    # a monster that rolls it twice (an Empowered boss's own drops, then its second
                    # roll) shows the better chance
                    at = next((i for i, (m, _) in enumerate(lst) if m == monster), None)
                    if at is None:
                        lst.append((monster, chance))
                    elif (chance or 0) > (lst[at][1] or 0):
                        lst[at] = (monster, chance)
        # what a set's box gives comes from whoever drops the box, at its share of the chance
        for box, pieces in mystery_sets().items():
            for piece in pieces:
                idx.setdefault(piece, []).extend((m, c / len(pieces) if c else c) for m, c in idx.get(box, []))
        return idx

    # --- the Divine Forge ---------------------------------------------------------------------
    # The fame for a tiered result by tier on the weapons' 0-14 scale, and its cap (ForgeRecipes.cs)
    FORGE_TIER_FAME = [0, 1, 2, 4, 6, 10, 15, 25, 40, 60, 125, 250, 400, 750, 1000]
    FORGE_TIERED_CAP = 1000
    FORGE_UNTIERED_CAP = 1500  # ForgeRecipes.UntieredCap
    FORGE_PRICE_SCALE = 0.5    # ForgeRecipes.PriceScale: the Doomed Realms list's and ForgeOnly's prices

    def starter_items(self):
        """What /gear hands out, for any class (GearCommand.StarterItems): for each slot a class
        wears, the highest tier at or below half its unbroken chain's top (at most T8), the oldest
        of that tier. The forge never takes them."""
        out = set()
        slots = set()
        for oid, o in self.objects.items():
            if o["class"] == "Player":
                slots.update(_int(x) for x in (_text(self.elements[oid], "SlotTypes", "") or "").split(",")[:4])
        for slot in slots:
            cands = [(oid, o) for oid, o in self.objects.items()
                     if o["class"] == "Equipment" and o["slot"] == slot and o["tier"] >= 0
                     and self.elements[oid].find("Consumable") is None]
            if not cands:
                continue
            tiers = {o["tier"] for _, o in cands}
            top = min(tiers)
            while top + 1 in tiers:
                top += 1
            target = min(top // 2, 8)
            pick = sorted((c for c in cands if c[1]["tier"] <= target), key=lambda c: (-c[1]["tier"], c[1]["type"]))
            if pick:
                out.add(pick[0][0])
        return out

    @classmethod
    def _scaled(cls, fame):
        return 0 if fame <= 0 else max(1, int(round(fame * cls.FORGE_PRICE_SCALE)))

    def forge_recipes(self):
        """Every recipe the Divine Forge knows, as ForgeRecipes.Build makes them: [{result, fame,
        advanced, items, chain}]. `chain` marks the two-of-the-tier-below recipes (the Doomed Realms
        list's own included), `advanced` the ones that need a worn Forge Amulet."""
        src = _read(os.path.join(SRC, "Shared", "resources", "Item.cs"))
        m = re.search(r'OpItems\s*=\s*new HashSet<string>\s*\{(.*?)\};', src, re.S)
        op = set(re.findall(r'"([^"]+)"', m.group(1) if m else ""))
        items = {}  # the tradeable items: Equipment (and Dye) objects without <Admin/> or OpItems
        for oid, o in self.objects.items():
            if o["class"] in ("Equipment", "Dye") and oid not in op and self.elements[oid].find("Admin") is None:
                items[oid] = o

        # tiered items two of the tier below don't make (ForgeRecipes.NotChained: the T16 armours, made
        # from a T15 and a shard); they still count for their slot's price scale
        m = re.search(r'NotChained\s*=\s*new HashSet<string>\s*\{([^}]*)\}', _read(os.path.join(COMMANDS, "doomed", "ForgeRecipes.cs")))
        not_chained = set(re.findall(r'"([^"]+)"', m.group(1) if m else ""))

        # what some monster drops: its named loot and every item of the tier pools it rolls
        loot = tier_loot_types()
        kinds = {**loot["types"], 10: "Potion"}
        pools = {}
        for oid, o in items.items():
            doomed = 0xD000 <= o["type"] <= 0xDFFF
            if o["slot"] not in kinds or (doomed and (o["slot"] not in loot["doomed"] or o["tier"] < 0)
                                          and oid not in loot["doomed_items"]):
                continue
            tier = loot["extra_items"].get(oid, o["tier"])  # TierLoot.ExtraPoolItems join the pool of their tier
            pools.setdefault((kinds[o["slot"]], tier), []).append(oid)
        blocks = ([b for bs in self.inits.values() for b in bs] + list(self.doomed.values())
                  + list(self.elder_loot.values()))
        blocks.append(_read(os.path.join(LOGIC, "doomed", "DoomedExtraLoot.cs")))
        templates = self._loot_templates()
        seasonal = set()
        dropped = set()
        for b in blocks:
            b = re.sub(r"//[^\n]*", "", b)
            for t in re.findall(r'LootTemplates\.(\w+)\(\)', b):
                b += templates.get(t, "")
            # a seasonal drop's items (SeasonalThreshold): the forge never makes them
            for sm in re.finditer(r'SeasonalThreshold\(', b):
                depth, j = 1, sm.end()
                while depth and j < len(b):
                    depth += {"(": 1, ")": -1}.get(b[j], 0)
                    j += 1
                seasonal.update(self.ITEM_LOOT_ID.findall(b[sm.end():j]))
            dropped.update(self.ITEM_LOOT_ID.findall(b))
            for tier, kind in self.tier_loot(b, True) + self.tier_loot(b, False):
                dropped.update(pools.get((kind, int(tier)), []))
        dropped -= seasonal
        winter = re.search(r'WinterBossDrops\s*=\s*\{(.*?)\};', _read(os.path.join(LOGIC, "loot", "Loots.cs")), re.S)
        seasonal.update(re.findall(r'\("([^"]+)"', winter.group(1) if winter else ""))

        slots, ability_slots = set(), set()
        for oid, o in self.objects.items():
            if o["class"] == "Player":
                st = [_int(x) for x in (_text(self.elements[oid], "SlotTypes", "") or "").split(",")[:4]]
                slots.update(st)
                if len(st) > 1:
                    ability_slots.add(st[1])
        slots.discard(0)
        # each slot's items by tier, and the fame for each tier it can forge: the price scale runs to
        # the top of the unbroken chain from the lowest tier
        chains = {}
        for slot in sorted(slots):
            by_tier = {}
            for oid, o in sorted(items.items(), key=lambda kv: kv[1]["type"]):
                if o["slot"] == slot and o["tier"] >= 0:
                    by_tier.setdefault(o["tier"], []).append(oid)
            if not by_tier:
                continue
            top = min(by_tier)
            while top + 1 in by_tier:
                top += 1
            # the weapons' scale still ends at T14, as it did before their T15s: those cost the top price
            scale_top = min(top, 14) if loot["types"].get(slot) == "Weapon" else top
            fames = {}
            for tier in by_tier:
                if tier <= top and tier - 1 in by_tier:
                    scaled = round(tier * 14.0 / max(scale_top, 1))
                    fames[tier] = min(self.FORGE_TIER_FAME[max(1, min(scaled, len(self.FORGE_TIER_FAME) - 1))],
                                      self.FORGE_TIERED_CAP)
            chains[slot] = (by_tier, fames)

        def ability_chain_fame(res, ing):
            """Any two of the tier below costs its tier's price on the scale (ForgeRecipes.ChainFame)."""
            r, f = items.get(res), items.get(ing[0]) if ing else None
            if (not r or r["tier"] < 1 or len(ing) != 2 or ing[0] != ing[1]
                    or not f or f["slot"] != r["slot"] or f["tier"] != r["tier"] - 1 or r["slot"] not in chains):
                return None
            return chains[r["slot"]][1].get(r["tier"])

        econ = _read(os.path.join(COMMANDS, "doomed", "DoomedEconomyData.cs"))
        m = re.search(r'Recipes\s*=\s*\{(.*?)\};', econ, re.S)
        recipes = []
        for res, fame, adv, ing in re.findall(
                r'\("([^"]+)",\s*(\d+),\s*(true|false),\s*new\[\]\s*\{([^}]*)\}\)', m.group(1) if m else ""):
            ing = re.findall(r'"([^"]+)"', ing)
            fame = int(fame)
            if ability_chain_fame(res, ing) is not None:
                fame = ability_chain_fame(res, ing)
            elif res in items and items[res]["tier"] >= 0:
                fame = min(self._scaled(fame), self.FORGE_TIERED_CAP)
            else:
                fame = min(self._scaled(fame), self.FORGE_UNTIERED_CAP)
            recipes.append({"result": res, "fame": fame, "advanced": adv == "true", "items": ing})
        # the items only the forge makes, which no monster drops (ForgeRecipes.ForgeOnly)
        m = re.search(r'ForgeOnly\s*=\s*\{(.*?)\};', _read(os.path.join(COMMANDS, "doomed", "ForgeRecipes.cs")), re.S)
        forge_only = set()
        for res, fame, adv, ing in re.findall(
                r'\("([^"]+)",\s*(\d+),\s*(true|false),\s*new\[\]\s*\{([^}]*)\}\)', m.group(1) if m else ""):
            forge_only.add(res)
            recipes.append({"result": res, "fame": self._scaled(int(fame)), "advanced": adv == "true",
                            "items": re.findall(r'"([^"]+)"', ing)})

        # the Ascended items (ForgeRecipes.Ascended): an item of a tier, of its slot or (slot 0) of any
        # slot of its kind, and an Ascended shard; `ascended` marks them, with the kind and tier when
        # any item of them will do, for the forge page. The T16 armours come the same way (a T15
        # armour and a shard) but aren't Ascended items: they go with the other recipes.
        forge_src = _read(os.path.join(COMMANDS, "doomed", "ForgeRecipes.cs"))
        consts = dict(re.findall(r'(\w+Shard)\s*=\s*"([^"]+)"', forge_src))
        fame_m = re.search(r'AscendedFame\s*=\s*(\d+)', forge_src)
        # (AnyTier: a tradeable item of any tier but an Ascended one; the shard as many times as it says)
        m = re.search(r'\bAscended\s*=\s*\{(.*?)\};', forge_src, re.S)
        for res, kind, tier, slot, shard, shards in re.findall(
                r'\("([^"]+)",\s*ItemType\.(\w+),\s*(\d+|AnyTier),\s*(\d+),\s*(\w+)(?:,\s*(\d+))?\)',
                m.group(1) if m else ""):
            tier = None if tier == "AnyTier" else int(tier)
            slot, shards = int(slot), int(shards or 1)
            forge_only.add(res)
            for oid, o in sorted(items.items(), key=lambda kv: kv[1]["type"]):
                if tier is None and any(self.elements[oid].find(t) is not None for t in ("Ascended", "Soulbound")):
                    continue
                if (tier is None or o["tier"] == tier) and (o["slot"] == slot if slot else loot["types"].get(o["slot"]) == kind):
                    r = {"result": res, "fame": int(fame_m.group(1)), "advanced": False,
                         "items": [oid] + [consts[shard]] * shards}
                    if res in self.elements and self.elements[res].find("Ascended") is not None:
                        r["ascended"] = {"any": (kind, tier) if slot == 0 else None}
                    recipes.append(r)
        # the Infernal potions (ForgeRecipes.InfernalPotions): an Infernal shard, and the stat's
        # potions from the potion storage (`storage`: the potion and how many), not a socket each
        potions = re.findall(r'"([^"]+)"', (re.search(r'StatPotions\s*=\s*\{(.*?)\};', forge_src, re.S) or [None, ""])[1])
        cost = re.search(r'InfernalPotionCost\s*=\s*(\d+)', forge_src)
        ifame = re.search(r'InfernalPotionFame\s*=\s*(\d+)', forge_src)
        m = re.search(r'InfernalPotions\s*=\s*\{(.*?)\};', forge_src, re.S)
        for res, shard, stat in re.findall(r'\("([^"]+)",\s*"([^"]+)",\s*(\d+)\)', m.group(1) if m else ""):
            forge_only.add(res)
            recipes.append({"result": res, "fame": int(ifame.group(1)) if ifame else 0, "advanced": False,
                            "items": [shard], "storage": (potions[int(stat)], int(cost.group(1)) if cost else 100)})
        # and the ones from the items named (ForgeRecipes.AscendedFrom: the Ring of Grace from both of
        # Oryx 5's gems and three shards), a shard by its constant or an item by its id
        m = re.search(r'\bAscendedFrom\s*=.*?\{(.*?)\n\s*\};', forge_src, re.S)
        for res, ing in re.findall(r'\("([^"]+)",\s*new\[\]\s*\{([^}]*)\}\)', m.group(1) if m else ""):
            forge_only.add(res)
            names = [consts.get(t.strip(), t.strip().strip('"')) for t in ing.split(",") if t.strip()]
            recipes.append({"result": res, "fame": int(fame_m.group(1)), "advanced": False,
                            "items": names, "ascended": {"any": None}})

        def key(r):
            return r["result"] + "=" + "+".join(sorted(r["items"]))
        known = {key(r) for r in recipes}
        for slot, (by_tier, fames) in chains.items():
            for tier, results in by_tier.items():
                if tier not in fames:
                    continue
                below = by_tier[tier - 1]
                for res in results:
                    if res in not_chained:
                        continue
                    last = res.rsplit(" ", 1)[-1]
                    frm = below[0] if len(below) == 1 else next(
                        (b for b in below if b.rsplit(" ", 1)[-1] == last), below[0])
                    r = {"result": res, "fame": fames[tier], "advanced": False, "items": [frm, frm]}
                    if key(r) not in known:
                        known.add(key(r))
                        recipes.append(r)

        starter = self.starter_items()
        out = []
        for r in recipes:
            if (r["result"] in items
                    and (r["result"] in dropped or r["result"] in forge_only) and r["result"] not in seasonal
                    and all(i in items for i in r["items"]) and not any(i in starter for i in r["items"])):
                res = items[r["result"]]
                a, b = (r["items"] + [None, None])[:2]
                r["chain"] = (len(r["items"]) == 2 and a == b and res["tier"] >= 1
                              and items[a]["slot"] == res["slot"] and items[a]["tier"] == res["tier"] - 1)
                out.append(r)
        return out

    # --- the Nexus Bazaar --------------------------------------------------------------------
    def bazaar(self):
        """{item id: (price in fame, shop name)} from MerchantLists.cs, without a closed dungeon's
        key (MerchantLists leaves those out)."""
        with open(MERCHANTS, encoding="utf-8-sig") as f:
            text = f.read()
        out = {}
        for listname, shop in (("StatPotions", "Stat Potions"), ("Consumables", "Consumables"),
                               ("Specials", "Specials")):
            m = re.search(listname + r'\s*=\s*new List<ISellableItem>\s*\{(.*?)\};', text, re.S)
            # a price may be followed by more arguments (`pinned: true`, the Backpack's own stall)
            for name, price in re.findall(r'ShopItem\("([^"]+)",\s*(\d+)\s*[,)]', m.group(1) if m else ""):
                out[name] = (int(price), shop)
        # the Doomed keys share the regular keys' pavilion; the Elder keys are gold (elder_keys)
        for arr, shop in (("DungeonKeyPrices", "Dungeon Keys"), ("DoomedKeyPrices", "Dungeon Keys")):
            m = re.search(arr + r'\s*=\s*\{(.*?)\};', text, re.S)
            prices = re.findall(r'\("([^"]+)",\s*(\d+)\)', m.group(1) if m else "")
            for name, price in prices:
                if name not in sealed_items():
                    out[name] = (int(price), shop)
        m = re.search(r'petGenerators\.Add\(new ShopItem\(i\.ObjectId,\s*(\d+)\)', text)
        self.pet_generator_price = int(m.group(1)) if m else None
        return out

    def elder_keys(self):
        """{Elder key item id: price in gold}: the Elder keys, sold only for gold, in the Bazaar's
        Elder pavilion and /shop elderkeys (MerchantLists.ElderKeyPrices), without a closed
        dungeon's key."""
        with open(MERCHANTS, encoding="utf-8-sig") as f:
            text = f.read()
        m = re.search(r'ElderKeyPrices\s*=\s*\{(.*?)\};', text, re.S)
        return {name: int(price) for name, price in re.findall(r'\("([^"]+)",\s*(\d+)\)', m.group(1) if m else "")
                if name not in sealed_items()}

    def key_shop(self):
        """{key item id: price in fame} that /shop keys sells (MerchantLists.KeyShopPrices): the
        Bazaar's fame keys but NotInKeyShop, without a closed dungeon's key."""
        with open(MERCHANTS, encoding="utf-8-sig") as f:
            text = f.read()
        m = re.search(r'NotInKeyShop\s*=\s*\{(.*?)\};', text, re.S)
        left_out = set(re.findall(r'"([^"]+)"', m.group(1) if m else ""))
        out = {}
        for arr in ("DungeonKeyPrices", "DoomedKeyPrices"):
            m = re.search(arr + r'\s*=\s*\{(.*?)\};', text, re.S)
            for name, price in re.findall(r'\("([^"]+)",\s*(\d+)\)', m.group(1) if m else ""):
                if name not in left_out and name not in sealed_items():
                    out[name] = int(price)
        return out

    # --- items -------------------------------------------------------------------------------
    def keys(self):
        """{portal id: [key item ids]}: items whose CreatePortal makes that portal."""
        out = {}
        for oid, o in self.objects.items():
            if not o["item"]:
                continue
            for a in o["activate_attrs"]:
                if a["effect"] == "CreatePortal" and a.get("id"):
                    out.setdefault(a["id"], []).append(oid)
        return out

    def portals(self):
        """{world id: [portal ids]} of every portal object leading to a world."""
        out = {}
        for oid, o in self.objects.items():
            if o["class"] == "Portal" and o["dungeon"]:
                out.setdefault(o["dungeon"], []).append(oid)
        return out

    def classes(self):
        """The playable classes, in the order of their XML (regular, then Doomed Realms)."""
        out = []
        for oid, o in self.objects.items():
            el = self.elements[oid]
            if o["class"] != "Player" or o["admin_only"]:
                continue
            slots = [_int(s) for s in (_text(el, "SlotTypes", "") or "").split(",")[:4]]
            equip = [_int(s) for s in (_text(el, "Equipment", "") or "").split(",")[:4]]
            stats = {}
            for tag in ("MaxHitPoints", "MaxMagicPoints", "Attack", "Defense", "Speed", "Dexterity",
                        "HpRegen", "MpRegen"):
                s = el.find(tag)
                if s is not None:
                    stats[tag] = (_int(s.text), _int(s.get("max")))
            by_type = {v["type"]: k for k, v in self.objects.items()}
            out.append({
                "id": oid,
                "name": o["name"],
                "desc": o["desc"],
                "file": o["file"],
                "doomed": "DoomedRealms" in o["file"],
                "weapon": SLOT_NAMES.get(slots[0], "slot %d" % slots[0]) if slots else "",
                "ability": SLOT_NAMES.get(slots[1], "slot %d" % slots[1]) if len(slots) > 1 else "",
                "armor": SLOT_NAMES.get(slots[2], "slot %d" % slots[2]) if len(slots) > 2 else "",
                "slots": slots,
                "start": [by_type.get(t) for t in equip if t not in (-1, 0xFFFF)],
                "stats": stats,
            })
        out.sort(key=lambda c: c["doomed"])
        return out

    def sets(self):
        """Equipment sets: [{name, pieces: [item ids], bonus: {pieces worn: [lines]}}]."""
        by_type = {o["type"]: oid for oid, o in self.objects.items() if o["item"]}
        out = []
        for path in sorted(glob.glob(os.path.join(XML, "**", "*.xml"), recursive=True)):
            try:
                root = ET.parse(path).getroot()
            except ET.ParseError:
                continue
            for el in root.iter("EquipmentSet"):
                pieces = []
                for sp in el.findall("Setpiece"):
                    oid = by_type.get(_int(sp.get("itemtype"), -1))
                    if oid and oid not in pieces:
                        pieces.append(oid)
                bonus = {}
                for tag, worn in (("ActivateOnEquip2", 2), ("ActivateOnEquip3", 3), ("ActivateOnEquipAll", 0)):
                    for b in el.findall(tag):
                        if (b.text or "").strip() == "IncrementStat":
                            stat = STATS.get(_int(b.get("stat")), "stat " + str(b.get("stat")))
                            bonus.setdefault(worn, []).append("%+d %s" % (_int(b.get("amount")), stat))
                        elif (b.text or "").strip() == "ChangeSkin":
                            bonus.setdefault(worn, []).append("a new look")
                out.append({"id": el.get("id"), "pieces": pieces, "bonus": bonus})
        return out

    def pets(self):
        """Pet generators with their PermaPet numbers: [(item, pet, dps, hp, hpms, mp, mpms, size,
        effects)]; hp and mp are what one heal restores, as written ("10-60" or "76"), empty for
        none; size is Tiny, Small, Medium, Large or Oryx (empty for none) and effects what else it does."""
        out = []
        for oid, o in self.objects.items():
            for a in o["activate_attrs"]:
                if a["effect"] == "PermaPet":
                    out.append({
                        "item": oid, "name": o["name"], "pet": a.get("objectId"),
                        # heals are "min-max" or one number
                        "dps": _int(a.get("petDps")), "hp": (a.get("petHp") or "").strip(),
                        "hpms": _int(a.get("petHpMs")), "mp": (a.get("petMp") or "").strip(),
                        "mpms": _int(a.get("petMpMs")), "doomed": "DoomedRealms" in o["file"],
                        "size": (a.get("petSize") or "").strip(),
                        "effects": [e for e in (a.get("petEffects") or "").split("; ") if e],
                    })
        return out


    def boss_health(self, monster):
        """The health a boss really has: its BossStats when it sets one (not the one for the
        Arena, `arena: true`), else its XML."""
        for block in self.inits.get(monster, []):
            for m in re.finditer(r'new BossStats\(\s*(\d+)([^)]*)\)', block):
                if "arena: true" not in m.group(2):
                    return int(m.group(1))
        o = self.objects.get(monster)
        return o["hp"] if o else 0

    def incantations(self, dropped=None):
        """{open portal id: [(item id, [dungeons it works in])]}: items that unlock a locked
        portal (the XML ChangeObject effect on a "Locked ..." portal, such as the Locked Oryx's
        Inferno Portal). With `dropped` (drops_index()), only those whose locked portal something
        still drops: Oryx 1 and 2 leave the Wine Cellar's and the Sanctuary's open."""
        out = {}
        for oid, o in self.objects.items():
            for a in o["activate_attrs"]:
                if (a["effect"] == "ChangeObject" and (a.get("targetId") or "").startswith("Locked ")
                        and a.get("newId") and (dropped is None or dropped.get(a["targetId"]))):
                    areas = [x.strip() for x in a.get("onlyInArea", "").split(",") if x.strip()]
                    lst = out.setdefault(a["newId"], [])
                    if not any(i == oid for i, _ in lst):
                        lst.append((oid, areas))
        return out

    def gear(self):
        """Every piece of equipment (weapons, abilities, armor and rings): [{id, name, slot, kind,
        category, group, tier, texture, el, ...}]. `category` is where the classes wear its slot
        type (weapons, abilities, armor or rings) and `group` what kind of item it is, as the
        client colours it (tier_edge): admin, legendary, ascended, ethereal, tiered, set, untiered,
        reward for the staff's rewards (<Reward/>), or test for the test items."""
        cats = {RING: "rings"}
        for c in self.classes():
            for i, cat in enumerate(("weapons", "abilities", "armor")):
                if i < len(c["slots"]):
                    cats.setdefault(c["slots"][i], cat)
        loot = tier_loot_types()
        out = []
        for oid, o in self.objects.items():
            if not o["item"] or o["slot"] not in SLOT_NAMES or o["consumable"]:
                continue
            el = self.elements[oid]
            cat = cats.get(o["slot"])
            if cat is None:  # a slot no class wears: by what the item does
                cat = "weapons" if el.find("Projectile") is not None and el.find("Usable") is None else "abilities"
            if "Test" in o["file"] and el.find("Admin") is None:
                group = "test"
            else:
                group = next((t.lower() for t in ("Admin", "Reward", "Unobtainable", "Legendary", "Ascended", "Ethereal")
                              if el.find(t) is not None),
                             None) or ("tiered" if o["tier"] >= 0 else "set" if el.get("setType") else "untiered")
            doomed = 0xD000 <= o["type"] <= 0xDFFF and oid not in OWN_IN_DOOMED
            # the random tier drops (Loots.Initialize): no Doomed Realms items but the tiered gear of
            # the Doomed Realms classes' own slots
            drops_as = (loot["types"].get(o["slot"]) if o["tier"] >= 0 and group == "tiered"
                        and (not doomed or o["slot"] in loot["doomed"] or oid in loot["doomed_items"]) else None)
            pool_tier = o["tier"]
            if oid in loot["extra_items"]:  # an untiered item in a tier pool (TierLoot.ExtraPoolItems)
                drops_as, pool_tier = loot["types"].get(o["slot"]), loot["extra_items"][oid]
            out.append(dict(o, kind=SLOT_NAMES[o["slot"]], category=cat, group=group, el=el, doomed=doomed,
                            texture=self.texture(oid), tier_loot=drops_as, pool_tier=pool_tier))
        return out

    def texture(self, oid):
        """(sheet name, index) of an object's sprite, or None."""
        el = self.elements.get(oid)
        if el is None:
            return None
        tex = el.find("Texture")
        if tex is None:
            tex = el.find("AnimatedTexture")
        if tex is None or not _text(tex, "File"):
            return None
        return (_text(tex, "File"), _int(_text(tex, "Index"), 0))

    def summons(self):
        """Items that summon a helper beside you (the Pet effect, Player.AEPet): [{item, summons}]."""
        out = []
        for oid, o in self.objects.items():
            if o["item"]:
                for a in o["activate_attrs"]:
                    if a["effect"] == "Pet" and a.get("objectId"):
                        out.append({"item": oid, "summons": a["objectId"]})
                        break
        return out

    def bazaar_pets(self):
        """The pet generators the Nexus Bazaar sells (MerchantLists.InitDyes: usable items named
        "...Generator..." whose pet is Tiny)."""
        return {oid for oid, el in self.elements.items()
                if self.objects[oid]["item"] and "Generator" in oid and el.find("InvUse") is not None
                and any(a["effect"] == "PermaPet" and a.get("petSize") == "Tiny"
                        for a in self.objects[oid]["activate_attrs"])}

    def gear_items(self, slot_type):
        """What /gear equips in a slot of this type (GearCommand.StarterItem)."""
        max_tier = gear_rules()["max_tier"]
        cands = [o for o in self.objects.values() if o["item"] and o["slot"] == slot_type and o["tier"] >= 0
                 and not o["consumable"]]
        if not cands:
            return None
        tiers = {o["tier"] for o in cands}
        top = min(tiers)
        while top + 1 in tiers:
            top += 1
        target = min(top // 2, max_tier)
        pick = [o for o in cands if o["tier"] <= target]
        pick.sort(key=lambda o: (-o["tier"], o["type"]))
        return pick[0] if pick else None


def _read(path):
    with open(path, encoding="utf-8-sig") as f:
        return f.read()


def sealed_dungeons():
    """{dungeon: (portal, item, why)}: the dungeons closed for now or kept for special events
    (SealedDungeons.cs)."""
    text = re.sub(r"//[^\n]*", "", _read(SEALED))
    return {d: (p, i, w) for d, p, i, w in
            re.findall(r'\(\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)"\s*\)', text)}


def fame_bonuses():
    """The death bonuses in the death screen's order (Shared/FameStats.cs): each a dict with its
    name, what it asks, its share of the fame (0.1 for +10%) and the dungeons it asks to clear
    (None for one that asks something else)."""
    text = re.sub(r"//[^\n]*", "", _read(os.path.join(SRC, "Shared", "FameStats.cs")))
    consts = {k: v for k, v in re.findall(r"(\w+)\s*=\s*(\d+)\s*[,;]", text)}
    lists = {k: re.findall(r'"([^"]+)"', v) for k, v in
             re.findall(r"string\[\]\s+(\w+)\s*=\s*\{([^}]*)\}", text)}
    out = []
    for name, desc, share, rest in re.findall(
            r'new FameBonus\(\s*"([^"]+)",\s*\$?"([^"]+)",\s*([\d.]+),\s*([^\n]*)', text):
        desc = re.sub(r"\{(\w+)\}", lambda m: consts.get(m.group(1), m.group(0)), desc)
        first = rest.split(")")[0].split(",")[0].strip()
        out.append({"name": name, "asks": desc, "share": float(share), "dungeons": lists.get(first)})
    return out


def sealed_items():
    return {i for _, i, _ in sealed_dungeons().values()}


def name_change_fame():
    """What changing your name costs, in fame (ChooseNameHandler; the first name is free)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "net", "handlers", "ChooseNameHandler.cs"))
    m = re.search(r'NAME_CHANGE_FAME\s*=\s*([\d_]+)', src)
    return int(m.group(1).replace("_", "")) if m else 0


def nexus_afk_minutes():
    """How long standing still in the Nexus sends a player back to the character screen, in
    minutes (serverSettings.nexusAfkMinutes in wServer.json, Shared/NexusAfk.cs; 0: never)."""
    try:
        cfg = json.loads(_read(os.path.join(SRC, "WorldServer", "wServer.json")).lstrip("﻿"))
        return float(cfg["serverSettings"].get("nexusAfkMinutes", 20))
    except (OSError, ValueError, KeyError):
        return 20.0


def shiny_chance():
    """The chance an untiered drop is Shiny (serverSettings.shinyChance in wServer.json; 0: none
    drop, and the wiki says nothing of them)."""
    try:
        cfg = json.loads(_read(os.path.join(SRC, "WorldServer", "wServer.json")).lstrip("﻿"))
        return float(cfg["serverSettings"].get("shinyChance", 0))
    except (OSError, ValueError, KeyError):
        return 0.0


def shiny_rolls():
    """The ranges of a Shiny item's rolls (Shared/resources/ShinyRolls.cs): name -> (low, high), in
    percent for the rolls and in points for the bonus stats."""
    src = _read(os.path.join(SRC, "Shared", "resources", "ShinyRolls.cs"))
    out = {}
    for name, low, high in re.findall(r"(\w+(?:Range|Flaw|Points)) = \((-?\d+), (-?\d+)\)", src):
        k = 1 if name.endswith("Points") else 10.0
        out[name] = (int(low) / k, int(high) / k)
    for name in ("OwnMin", "OwnMax", "OwnFlawMin", "OwnFlawMax"):
        out[name] = float(re.search(name + r" = ([\d.]+)", src).group(1)) * 100
    out["LeastDps"] = (float(re.search(r"LeastDps = ([\d.]+)", src).group(1)) - 1) * 100
    return out


def server_events():
    """The timed events in wServer.json (serverSettings.events, Shared/resources/ServerEvents.cs):
    each a dict with its name, start and end (aware UTC datetimes) and its effects."""
    import datetime
    try:
        cfg = json.loads(_read(os.path.join(SRC, "WorldServer", "wServer.json")).lstrip("﻿"))
        events = cfg["serverSettings"].get("events") or []
    except (OSError, ValueError, KeyError):
        return []
    out = []
    for e in events:
        try:
            when = {k: datetime.datetime.strptime(e[k], "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=datetime.timezone.utc)
                    for k in ("start", "end")}
        except (KeyError, ValueError):
            continue
        out.append(dict(e, **when))
    return out


def market_rules():
    """The Marketplace's taxes (fame, gold), listing limit, how long a listing lasts, and the
    offers', bids' and buy orders' limits (Marketplace.cs)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "market", "Marketplace.cs"))

    def const(name):
        m = re.search(r'const int %s\s*=\s*([\d_]+)' % name, src)
        return int(m.group(1).replace("_", "")) if m else 0
    return {"tax": const("TaxPercent"), "gold_tax": const("GoldTaxPercent"),
            "hard_tax": const("HardModeTaxPercent"), "limit": const("MaxListings"), "max_price": const("MaxPrice"),
            "default_days": const("DefaultHours") // 24, "max_days": const("MaxHours") // 24,
            "slot_step": const("SlotPriceStep"), "max_extra": const("MaxExtraSlots"),
            "max_slots": const("MaxListings") + const("MaxExtraSlots"),
            "max_offers": const("MaxOffers"), "max_orders": const("MaxOrders"), "max_order_qty": const("MaxOrderQty"),
            "bid_step": const("BidStepPercent"), "snipe_minutes": const("SnipeSeconds") // 60}


def gear_rules():
    """/gear's limits, from GearCommand."""
    src = _read(os.path.join(COMMANDS, "doomed", "DoomedEconomyCommands.cs"))
    lvl = re.search(r'class GearCommand.*?MAX_LEVEL\s*=\s*(\d+)', src, re.S)
    tier = re.search(r'MAX_TIER\s*=\s*(\d+)', src)
    boosters = re.search(r'BOOSTERS\s*=\s*\{(.*?)\}', src)
    return {"max_level": int(lvl.group(1)) if lvl else 20, "max_tier": int(tier.group(1)) if tier else 8,
            "boosters": re.findall(r'"([^"]+)"', boosters.group(1)) if boosters else []}


def xp_boost():
    """How much an XP Booster multiplies experience by (DamageCounter)."""
    src = _read(os.path.join(LOGIC, "DamageCounter.cs"))
    m = re.search(r'XPBoostTime\s*!=\s*0\)\s*\n?\s*playerXp\s*\*=\s*([0-9.]+)f?', src)
    return float(m.group(1)) if m else None


def support_bot():
    """The Nexus Support Bot's numbers, tips and dungeon list (NexusGuide.cs)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "worlds", "impl", "NexusGuide.cs"))

    def num(name):
        return float(re.search(name + r'\s*=\s*([0-9.]+)', src).group(1))
    lines = re.search(r'string\[\] Lines\s*=\s*\{(.*?)\};', src, re.S).group(1)
    dungeons = re.search(r'string\[\] DungeonPortals\s*=\s*\{(.*?)\};', src, re.S).group(1)
    return {
        "gifts": int(num("GIFT_COUNT")),
        "gift_minutes": num("GIFT_INTERVAL") / 60,
        "talk_seconds": num("TALK_INTERVAL"),
        "greet_range": num("GREET_RANGE"),
        "cleared_seconds": num("CLEARED_WAIT"),
        "tips": [t.replace('\\"', '"') for t in re.findall(r'"((?:[^"\\]|\\.)*)"', lines)],
        "portals": re.findall(r'"([^"]+)"', dungeons),
    }


def realm():
    """The realm's Godlands gods, its events and how many events close it (RealmManager.cs)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "worlds", "RealmManager.cs"))
    zones = {}
    for m in re.finditer(r'TerrainType\.(\w+),\s*Tuple\.Create\(\s*\d+,\s*new \[\]\s*\{(.*?)\}\)', src, re.S):
        zones[m.group(1)] = re.findall(r'Tuple\.Create\("([^"]+)"', m.group(2))
    events = re.search(r'_events\s*=\s*new List<.*?>\(\)\s*\{(.*?)\};', src, re.S)
    # EventsToClose(players) => Math.Clamp(players + offset, min, max): the count scales with the
    # realm's players. Older code closed after a fixed `_EventCount == N`.
    scaled = re.search(r'EventsToClose\(int \w+\)\s*=>\s*Math\.Clamp\(\w+\s*\+\s*(\d+),\s*(\d+),\s*(\d+)\)', src)
    if scaled:
        offset, low, high = (int(g) for g in scaled.groups())
        few = low - offset  # the most players that still need only `low`
        close = ("%d events with 1 to %d players, one more for each extra player, up to %d" % (low, few, high)
                 if few > 1 else "%d to %d events, depending on the players in it" % (low, high))
    else:
        fixed = re.search(r'_EventCount\s*==\s*(\d+)', src)
        close = "%s events" % fixed.group(1) if fixed else "enough events"
    return {
        "gods": zones.get("Mountains", []),
        "events": re.findall(r'Tuple\.Create\("([^"]+)"', events.group(1)) if events else [],
        "close_after": close,
        "zones": zones,
        "empowered": empowered_phases(),
    }


def empowered_phases():
    """Each realm event's heart and the attack it unleashes when it comes Empowered
    (EmpoweredRealmPhases.cs: its switch names a builder, whose phase has a Name)."""
    path = os.path.join(SRC, "WorldServer", "core", "resurrection", "EmpoweredRealmPhases.cs")
    if not os.path.exists(path):
        return {}
    src = open(path, encoding="utf-8").read()
    names = dict(re.findall(r'private static SoulPhase (\w+)\(\) => new SoulPhase\s*\{\s*Name = "([^"]+)"', src))
    return {heart: names[fn] for heart, fn in re.findall(r'"([^"]+)" => new\[\] \{ (\w+)\(\) \}', src) if fn in names}


def account():
    """New accounts and what they can buy (init.xml, DbAccount, UnlockPrices: slots and vault
    chests for fame, doubling every few bought with fame, or for gold, always the same)."""
    root = ET.parse(os.path.join(SRC, "Shared", "resources", "data", "init.xml")).getroot()
    na = root.find("NewAccounts")
    acc = _read(os.path.join(SRC, "Shared", "database", "account", "DbAccount.cs"))
    unlocks = _read(os.path.join(SRC, "Shared", "database", "UnlockPrices.cs"))

    def const(name, src=acc):
        return int(re.search(name + r'\s*=\s*(\d+)', src).group(1))
    return {
        "char_slots": _int(_text(na, "MaxCharSlot"), 1),
        "vault_chests": _int(_text(na, "VaultCount"), 1),
        "slot_cost": _int(_text(na, "SlotCost"), 1000),
        "slot_currency": "fame" if _text(na, "SlotCurrency") == "1" else "gold",
        "classes_unlocked": na.find("ClassesUnlocked") is not None,
        "vault_chest_price": _int(_text(root, "VaultChestPrice"), 0),
        "potion_stack": _int(_text(root, "MaxStackablePotions"), 6),
        "storage_base": const("PotionStorageBase"),
        "storage_step": const("PotionStoragePerLevel"),
        "storage_cost": const("PotionStorageUpgradeCost"),
        "unlock_doubles": const("DoublesEvery", unlocks),
        "slot_gold": const("SlotGold", unlocks),
        "vault_gold": const("VaultGold", unlocks),
        "keypet_base": 1,  # DbAccount.StorageCapacity
        "keypet_fame": const("StorageFame", unlocks),
        "keypet_gold": const("StorageGold", unlocks),
    }


def imprints():
    """The imprints (Shared/resources/Imprints.cs), in its order: [{name, kind, description, fits,
    cost}], the cost in shards (Imprint.DefaultCost for its colour unless it names one)."""
    src = _read(os.path.join(SRC, "Shared", "resources", "Imprints.cs"))
    slot_names = {"SwordSlot": "Swords", "DaggerSlot": "Daggers", "BowSlot": "Bows", "WandSlot": "Wands",
                  "RingSlot": "Rings", "StaffSlot": "Staves", "KatanaSlot": "Katanas", "BladesSlot": "Dual Blades",
                  "FistsSlot": "Fists"}
    lists = {"WeaponSlots": "Weapons", "ArmorSlots": "Armor", "Rings": "Rings"}
    consts = {k: int(v) for k, v in re.findall(r'\b(\w+) = (\d+)\b', src)}
    defaults = {"Misc": 3, "Apotheosis": 5}
    out = []
    for name, kind, desc, rest in re.findall(
            r'new Imprint\(\w+, "([^"]+)", ImprintKind\.(\w+), "([^"]+)"((?:, (?:new\[\] \{[^}]*\}|\w+))*)\)', src):
        args = re.findall(r'new\[\] \{[^}]*\}|\w+', rest)
        slots = args[0] if args else "null"
        not_slots = args[1] if len(args) > 1 else "null"
        if slots == "null":
            fits = "Any gear" if not_slots == "null" else "Any gear but " + lists.get(not_slots, not_slots).lower()
        elif slots in lists:
            fits = lists[slots]
        else:
            fits = ", ".join(slot_names.get(s, s) for s in re.findall(r'\w+Slot', slots))
        cost = consts.get(args[2], int(args[2]) if args[2].isdigit() else 0) if len(args) > 2 else 0
        out.append({"name": name, "kind": kind, "description": desc, "fits": fits,
                    "cost": cost or defaults.get(kind, 1)})
    return out


def tier_loot_types():
    """Which tier drops a slot type comes in (MobDrops.cs): {"types": {slot type: "Weapon" |
    "Ability" | "Armor" | "Ring"}, "doomed": {the Doomed Realms classes' slot types}, "doomed_items":
    {the Doomed Realms items in the pools all the same}}."""
    src = _read(os.path.join(LOGIC, "loot", "MobDrops.cs"))
    types = {}
    for name, kind in (("WeaponT", "Weapon"), ("AbilityT", "Ability"), ("ArmorT", "Armor"), ("RingT", "Ring")):
        m = re.search(name + r'\s*=\s*new int\[\]\s*\{([^}]*)\}', src)
        for n in re.findall(r'\d+', m.group(1) if m else ""):
            types[int(n)] = kind
    m = re.search(r'DoomedClassSlots\s*=\s*new HashSet<int>\s*\{([^}]*)\}', src)
    items = re.search(r'DoomedPoolItems\s*=\s*new HashSet<string>\s*\{([^}]*)\}', src)
    return {"types": types, "doomed": {int(n) for n in re.findall(r'\d+', m.group(1) if m else "")},
            "doomed_items": set(re.findall(r'"([^"]+)"', items.group(1) if items else "")),
            # untiered items in a tier pool: {id: tier}
            "extra_items": {i: int(t) for i, t in re.findall(r'\["([^"]+)"\]\s*=\s*\((\d+),', src)}}


def shop_items():
    """What the /shop shops sell: [(shop, item id, price, currency)] (DoomedEconomyData.cs)."""
    src = _read(os.path.join(COMMANDS, "doomed", "DoomedEconomyData.cs"))
    m = re.search(r'ShopItems\s*=\s*\{(.*?)\};', src, re.S)
    return [(s, i, int(p), c.lower()) for s, i, p, c in
            re.findall(r'\("([^"]+)",\s*"([^"]+)",\s*(\d+),\s*CurrencyType\.(\w+)\)', m.group(1) if m else "")]


def image_sets():
    """The client's sprite sheets: {name: (path under client/src, tile width, tile height, block
    width, block height)}, from the Rust client's asset manifest. Index n is the nth block; a block
    is one tile, or an animated character's frames."""
    with open(os.path.join(ROOT, "client-rs", "assets", "manifest.json"), encoding="utf-8") as f:
        manifest = json.load(f)
    out = {s["name"]: (s["file"], s["w"], s["h"], s["w"], s["h"]) for s in manifest["image_sets"] if s.get("file")}
    # animated characters: each is a block of frames; its first frame is the block's top left tile
    for c in manifest["animated_chars"]:
        out.setdefault(c["name"], (c["file"], c["w"], c["h"], c["sheet_w"], c["sheet_h"]))
    return out


def mystery_crate():
    """What the Mystery ST Crate gives: [(item id, weight out of the total)] (Player.MysteryBoxes.cs)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "objects", "player", "Player.MysteryBoxes.cs"))
    m = re.search(r'MysteryStCrate\s*=\s*\{(.*?)\};', src, re.S)
    return [(i, int(w)) for i, w in re.findall(r'\("([^"]+)",\s*(\d+)\)', m.group(1))] if m else []


def mystery_keys():
    """What each Mystery Key opens: [(key, [portal ids])] (Player.MysteryBoxes.cs MysteryKeys)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "objects", "player", "Player.MysteryBoxes.cs"))
    m = re.search(r'MysteryKeys\s*=\s*new Dictionary<string, string\[\]>\s*\{(.*?)\n        \};', src, re.S)
    if not m:
        return []
    return [(k, re.findall(r'"([^"]+)"', body)) for k, body in re.findall(r'\["([^"]+)"\]\s*=\s*new\[\]\s*\{(.*?)\}', m.group(1), re.S)]


def mystery_sets():
    """The boxes that give a piece of one set, evenly: {box: [item ids]} (Player.MysteryBoxes.cs MysterySets)."""
    src = _read(os.path.join(SRC, "WorldServer", "core", "objects", "player", "Player.MysteryBoxes.cs"))
    m = re.search(r'MysterySets\s*=\s*new Dictionary<string, string\[\]>\s*\{(.*?)\n        \};', src, re.S)
    return {k: re.findall(r'"([^"]+)"', body)
            for k, body in re.findall(r'\["([^"]+)"\]\s*=\s*new\[\]\s*\{(.*?)\}', m.group(1), re.S)} if m else {}


def level_exp(level):
    """Experience from level 1 to a level (Player.GetLevelExp)."""
    return 0 if level == 1 else 50 * (level - 1) + (level - 2) * (level - 1) * 50


def star_fames():
    """The fame of each class quest (the Rust client's STARS)."""
    src = _read(os.path.join(ROOT, "client-rs", "app", "src", "stars.rs"))
    m = re.search(r'STARS:\s*\[i32;\s*\d+\]\s*=\s*\[([^\]]+)\]', src)
    return [int(x) for x in re.findall(r'\d+', m.group(1))]


def tier_colours():
    """The client's item slot edge colours (tier_edge in client-rs screens.rs): [(label, #rrggbb)]."""
    src = _read(os.path.join(ROOT, "client-rs", "app", "src", "screens.rs"))
    body = re.search(r'fn tier_edge\(.*?\n\}', src, re.S).group(0)
    out = []
    ranges = re.findall(r'(\d+)\.\.=(\d+)\s*=>\s*0x([0-9A-Fa-f]{6})', body)
    for lo, hi, col in ranges:
        out.append(("Tier %s to %s" % (lo, hi), "#" + col))
    m = re.search(r'_\s*=>\s*0x([0-9A-Fa-f]{6})', body)
    if m and ranges:
        out.append(("Tier %d and up" % (int(ranges[-1][1]) + 1), "#" + m.group(1)))
    m = re.search(r'setType.*?Some\(0x([0-9A-Fa-f]{6})\)', body, re.S)
    if m:
        out.append(("Set pieces (ST)", "#" + m.group(1)))
    m = re.search(r'has\("SlotType"\)\.then_some\(0x([0-9A-Fa-f]{6})\)', body)
    if m:
        out.append(("Untiered items (UT)", "#" + m.group(1)))
    m = re.search(r'has\("Ascended"\)\s*\{\s*return Some\(0x([0-9A-Fa-f]{6})\)', body)
    if m:
        out.append(("Ascended items", "#" + m.group(1)))
    m = re.search(r'\[([^\]]+)\]\.iter\(\)\.any.*?Some\(0x([0-9A-Fa-f]{6})\)', body, re.S)
    if m:
        names = [n for n in re.findall(r'"(\w+)"', m.group(1)) if n != "Admin"]
        out.append((", ".join(names) + " items", "#" + m.group(2)))
    return out


def _chance(text):
    if text is None:
        return 1.0
    text = text.strip()
    m = re.match(r'([0-9.]+)', text)
    if not m:
        return None
    v = float(m.group(1))
    return 1.0 if v > 1 else v  # some behaviours write 100 for certain


# --- commands --------------------------------------------------------------------------------
RANKS = ["Regular", "Donator", "Supporter", "Sponsor", "Sandbox", "Moderator", "Admin"]


def commands():
    """[(name, alias, rank, path, listed)] of every chat command, the rank resolved through base
    classes; `listed` False for one /commands leaves out (`ListAsCommand => false`)."""
    found = []
    bases = {}
    blocks = []
    for path in glob.glob(os.path.join(COMMANDS, "**", "*.cs"), recursive=True):
        with open(path, encoding="utf-8-sig") as f:
            text = f.read()
        heads = list(re.finditer(r'class (\w+)\s*:\s*(\w+)\b', text))
        for i, m in enumerate(heads):
            end = heads[i + 1].start() if i + 1 < len(heads) else len(text)
            body = text[m.end():end]
            rank = re.search(r'RankRequirement\s*=>\s*RankingType\.(\w+)', body)
            bases[m.group(1)] = (m.group(2), rank.group(1) if rank else None)
            blocks.append((m.group(1), m.group(2), body, path))
    for cls, base, body, path in blocks:
        name = re.search(r'CommandName\s*=>\s*"([^"]+)"', body)
        if not name:
            continue
        alias = re.search(r'Alias\s*=>\s*"([^"]+)"', body)
        rank = bases[cls][1]
        b = base
        while rank is None and b in bases:
            b, rank = bases[b][0], bases[b][1]
        listed = not re.search(r'ListAsCommand\s*=>\s*false', body)
        found.append((name.group(1), alias.group(1) if alias else None, rank or "Regular",
                      os.path.relpath(path, ROOT).replace(os.sep, "/"), listed))
    return sorted(found)


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "dungeons"
    if what == "commands":
        for c in commands():
            print(*c)
        sys.exit()
    d = Data()
    if what == "classes":
        for c in d.classes():
            print(c["name"], "|", c["weapon"], c["ability"], c["armor"], c["start"], c["doomed"])
    elif what == "sets":
        for st in d.sets():
            print(st["id"], st["pieces"])
    elif what == "gear":
        for it in sorted(d.gear(), key=lambda it: (it["category"], it["kind"], it["group"], it["tier"])):
            print(it["category"], "|", it["kind"], "|", it["group"], it["tier"], "|", it["name"], "|", it["texture"])
    elif what == "pets":
        for p in d.pets()[:10]:
            print(p)
        print(len(d.pets()))
    else:
        portals, keys, idx = d.portals(), d.keys(), d.drops_index()
        for wid, w in sorted(d.worlds.items()):
            ps = portals.get(wid, [])
            ks = [k for p in ps for k in keys.get(p, [])]
            src = [(m, c) for p in ps for m, c in idx.get(p, [])]
            print(wid, "|", ps, "|", ks, "|", src[:6])
