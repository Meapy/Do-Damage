"""The realm's lands for the wiki: which monsters live in each, and which dungeons they open.

It reads what the server's own finder does (RealmFinder.cs, behind /track and the Track window): the
monsters by terrain and the rare ones (RealmManager), the lands (Realm2Themes.cs) and the camps
(Realm2Camps.cs). So a new land or monster is on the wiki by itself, but for a land the server adds
to the three every realm has (BASE).
"""
import os
import re

import build_wiki as bw
import wiki_behave as wb
import wiki_data as wd

CORE = os.path.join(wd.SRC, "WorldServer", "core", "worlds")
# (key, name, what it is), as Realm2Generator names them
BASE = [("starter", "the shore and lowlands", "Where you arrive: the beach and the sand, plains and forest just inland."),
        ("midlands", "the midlands and highlands", "Between the shore and the Godlands. The other lands lie around it."),
        ("godlands", "the Godlands", "The grey rock at the far end, where the gods roam.")]
SHORE = ("Shore", "Low")


class Lands:
    def __init__(self, wiki):
        self.w, self.d = wiki, wiki.d
        themes, camps, rares, track = (wd._read(os.path.join(CORE, *p)) for p in (
            ("realm2", "Realm2Themes.cs"), ("realm2", "Realm2Camps.cs"), ("RealmManager.Realm2.cs",), ("RealmManager.Track.cs",)))
        manager = wd._read(os.path.join(CORE, "RealmManager.cs"))
        zones = wd.realm()["zones"]
        self.lands = [{"key": k, "name": n, "blurb": b, "event": None, "quests": [], "mobs": [], "rare": [], "camps": []} for k, n, b in BASE]
        by_key = {x["key"]: x for x in self.lands}

        def of(terrain):
            return "godlands" if terrain == "Mountains" else "starter" if terrain.startswith(SHORE) else "midlands"
        for terrain, ms in zones.items():
            by_key[of(terrain)]["mobs"] += ms

        for key, name, event, rest in re.findall(r'Key = "(\w+)", Name = "([^"]+)", Event = "([^"]+)"(.*?)(?=new Realm2Theme\b|\Z)', themes, re.S):
            mobs = re.search(r'Mobs = new\[\] \{([^}]*)\}', rest)
            afloat = re.findall(r'Afloat = \("([^"]+)"', rest)
            quests = re.search(r'Quests = new\[\] \{([^}]*)\}', rest)
            land = {"key": key, "name": name, "blurb": "", "event": event, "rare": [], "camps": [],
                    "mobs": re.findall(r'\("([^"]+)"', mobs.group(1)) + afloat, "quests": re.findall(r'"([^"]+)"', quests.group(1))}
            self.lands.append(land)
            by_key[key] = land

        # the rare ones: by terrain, the crystal of the Godlands, the two Lucky events, the Lost Sentry
        for m, on in re.findall(r'\("([^"]+)", new\[\] \{ (TerrainType[^}]*)\}, \d+, [\d.]+\)', rares):
            for key in dict.fromkeys(of(t) for t in re.findall(r"TerrainType\.(\w+)", on)):
                by_key[key]["rare"].append(m)
        for m, on in re.findall(r'Append\(\("([^"]+)", new\[\] \{ TerrainType\.(\w+)', track):
            by_key[of(on)]["rare"].append(m)
        by_key["midlands"]["rare"] += re.findall(r'"([^"]+)"', re.search(r"LuckyEvents = \{([^}]*)\}", track).group(1))
        by_key["lost"]["rare"].append(re.search(r'SentryId = "([^"]+)"', rares).group(1))

        on = {k: re.findall(r"Realm2Themes\.(\w+)", v) for k, v in re.findall(r"static readonly string\[\] (\w+) = \{([^}]*)\}", camps)}
        for guards in (False, True):
            for _, _, boss, area in wiki.camp_kinds(camps, guards):
                for base in on[area]:
                    by_key[base.lower()]["camps"].append(boss)

        parts = {k: re.findall(r'"([^"]+)"', v) for k, v in re.findall(r'\{ "([^"]+)", new\[\] \{([^}]*)\} \}', manager)}
        for event, part in re.findall(r'evt == "([^"]+)" \? EventParts\[evt\]\.Append\("([^"]+)"\)', track):
            parts[event].append(part)
        for land in self.lands:
            for kind in ("mobs", "rare", "camps", "quests"):
                land[kind] = [m for m in dict.fromkeys(land[kind]) if m in self.d.objects]
            land["title"] = land["name"][0].upper() + land["name"][1:]
            land["href"] = "lands.html#" + bw.slugify(land["title"])

        # each monster's lands, then those of what it brings and is made of; by name too, for what
        # drops a portal in another's place (the Hermit God's portal maker)
        self.of, self.by_name = {}, {}
        for land in self.lands:
            own = ([land["event"]] if land["event"] else []) + land["quests"] + land["mobs"] + land["rare"] + land["camps"]
            for m in own:
                self.of.setdefault(m, [])
                if land not in self.of[m]:
                    self.of[m].append(land)
                self.by_name.setdefault(bw.who(self.d, m), self.of[m])
        for m in list(self.of):
            for x in self.family([m] + parts.get(m, [])):
                self.of.setdefault(x, self.of[m])

    def family(self, seeds):
        """These and what they bring with them."""
        from wiki_site import SPAWNS
        seen, todo = set(seeds), list(seeds)
        while todo:
            m = todo.pop()
            for block in self.d.inits.get(m, []) + [self.d.doomed.get(m) or ""]:
                for x in SPAWNS.findall(block) + SPAWNS.findall(wb.helpers_of(block)):
                    if x not in seen and self.d.objects.get(x, {}).get("enemy"):
                        seen.add(x)
                        todo.append(x)
        return seen

    def lands_of(self, m):
        return self.of.get(m) or self.by_name.get(bw.who(self.d, m)) or []

    def dungeons_in(self, land):
        """[(dungeon, [(monster, chance)])] of the dungeons that open in a land, the likeliest first."""
        out = []
        for x in self.w.dungeon_list():
            here = [(m, c) for m, c in bw.unique(x["sources"], self.d) if land in self.lands_of(m)]
            if here:
                out.append((x, here))
        return sorted(out, key=lambda t: (-(t[1][0][1] or 0), t[0]["name"]))
