"""Where pets drop, for the wiki's dungeon pages and its Pets page (tools/wiki_site.py).

Every pet is an item, its generator, in its monster's loot (wiki_data.drops_index, at the chance it
really drops at). What this file adds is where that monster is, and whether it leaves loot there: one
that a Spawn brings in on its cooldown, or that KeepMinions or KeepChildren makes, leaves none
(SpawnedByBehavior, Loot.Handle), while one there as the state begins does.
"""
import os
import re

import build_wiki as bw
import wiki_behave as wb
import wiki_data as wd

# dungeons whose own code brings in monsters with a pet: the file that names them (the Elder version
# of a dungeon has the Elder version of each)
CODE_PLACES = {"Candyland Hunting Grounds": "core/worlds/impl/CandylandWorld.cs", "Mad Lab": "core/worlds/impl/MadLabWorld.cs",
               "Tomb of the Ancients": "core/worlds/impl/TombWorld.cs", "Ice Tomb": "logic/behaviors/IceTomb.cs"}
# behaviours that bring in a monster, by what their names are made of
BRINGS = re.compile(r"\b(\w*(?:Spawn|Toss|Transform|Transmute|Reproduce|Keep|Minion)\w*)(?:\.Instance)?\(")
NAMED = re.compile(r'(N\(\s*)?"([^"\n]+)"')
SPAWN_ARGS = ["children", "maxChildren", "initialSpawn", "coolDown", "givesNoXp", "spawnedByBehav"]


def call_args(text, start):
    """The arguments of the call whose bracket opens just before `start`, split at its commas."""
    depth, quoted, args, last = 0, False, [], start
    for i in range(start, len(text)):
        c = text[i]
        if c == '"' and text[i - 1] != "\\":
            quoted = not quoted
        elif quoted:
            continue
        elif c in "([{":
            depth += 1
        elif c in ")]}":
            if depth == 0:
                return [a.strip() for a in args + [text[last:i]]]
            depth -= 1
        elif c == "," and depth == 0:
            args.append(text[last:i])
            last = i + 1
    return []


def leaves_loot(name, args):
    """Whether what this behaviour brings in leaves loot."""
    if name.startswith("Keep"):
        return False
    if name != "Spawn":
        return True
    given = {}
    for n, a in enumerate(args):
        m = re.match(r"(\w+)\s*:\s*(.*)", a, re.S)
        if m:
            given[m.group(1)] = m.group(2)
        elif n < len(SPAWN_ARGS):
            given[SPAWN_ARGS[n]] = a
    if given.get("spawnedByBehav") == "false":
        return True
    try:  # how many are there from the start (Spawn's constructor)
        return int(int(given.get("maxChildren", 5)) * float(given.get("initialSpawn", 0.5))) > 0
    except ValueError:
        return True  # a number worked out in the code


class Pets:
    def __init__(self, wiki):
        self.w, self.d, self.gen = wiki, wiki.d, wiki.gen
        self.pets = {p["item"]: p for p in self.d.pets() if p["size"] and p["pet"] in self.d.objects}
        self._brings, self._dungeons, self._arena = {}, None, None

    def brings(self, m):
        """{monster: whether it leaves loot} for each that this one's behaviour brings in."""
        if m not in self._brings:
            out = self._brings[m] = {}
            for block in self.d.inits.get(m, []) + [self.d.doomed.get(m) or ""]:
                text = block + "\n" + wb.helpers_of(block)
                for call in BRINGS.finditer(text):
                    args = call_args(text, call.end())
                    if call.group(1) == "SpawnGroup":  # any of the monsters of a <Group>
                        for x in self.group(args):
                            out[x] = True
                        continue
                    for shared, x in NAMED.findall(", ".join(args)):
                        # N("x") in a shared builder is "Elder x" in the Elder version
                        if shared and m.startswith("Elder ") and "Elder " + x in self.d.objects:
                            x = "Elder " + x
                        if x != m and x in self.d.objects:
                            out[x] = out.get(x, False) or leaves_loot(call.group(1), args)
        return self._brings[m]

    def group(self, args):
        name = NAMED.search(", ".join(args))
        return [x for x, el in self.d.elements.items() if name and el.findtext("Group") == name.group(2)]

    def looted(self, seeds):
        """The monsters that leave loot among these and all they bring in."""
        loot, seen, todo = set(seeds), set(seeds), list(seeds)
        while todo:
            for x, leaves in self.brings(todo.pop()).items():
                if leaves:
                    loot.add(x)
                if x not in seen:
                    seen.add(x)
                    todo.append(x)
        return loot

    def dungeons(self):
        """[(dungeon, the monsters in it that leave loot)]."""
        if self._dungeons is None:
            self._dungeons = []
            for x in self.w.dungeon_list():
                d, wid = self.d, x["id"]
                seeds = set(self.gen.bosses_of(wid) + [x["boss"]])
                for other in d.worlds:  # its map and its other rooms' (Haunted Cemetery Gates)
                    if other == wid or other.startswith(wid + " "):
                        seeds.update(d.map_objects(d.worlds[other]))
                elder = wid.startswith("Elder ")
                code = CODE_PLACES.get(wid[len("Elder "):] if elder else wid)
                if code:
                    names = re.findall(r'"([^"\n]+)"', wd._read(os.path.join(wd.SRC, "WorldServer", *code.split("/"))))
                    seeds.update("Elder " + n if elder else n for n in names)
                self._dungeons.append((x, self.looted({s for s in seeds if s in d.objects})))
        return self._dungeons

    def drops(self, item):
        return [(m, c) for m, c in self.gen.idx.get(item, []) if c and not bw.HIDDEN_MONSTER.search(m)]

    def rows(self, found):
        """[(chance, [monsters' names], place, page)] from (monster, chance, place, page)s, likeliest
        first: the monsters of a place that drop it as often together, each name players see once."""
        out = {}
        for m, c, place, page in sorted(found, key=lambda f: -f[1]):
            names = out.setdefault((c, place, page), [])
            if bw.who(self.d, m) not in names:
                names.append(bw.who(self.d, m))
        return [(c, names, place, page) for (c, place, page), names in out.items()]

    def of_dungeon(self, wid):
        """[(pet, its rows)] of the pets that drop in a dungeon, likeliest first."""
        leave = next((loot for x, loot in self.dungeons() if x["id"] == wid), ())
        out = []
        for item, p in self.pets.items():
            found = [(m, c, "", "") for m, c in self.drops(item) if m in leave]
            if found:
                out.append((p, self.rows(found)))
        return sorted(out, key=lambda r: (-r[1][0][0], r[0]["name"].lower()))

    def arena_rate(self, m):
        """The share of a monster's own chance of a pet that's left in the Arena (Loot.PetRate and
        Loot.Chance), or 0 for one that isn't there or a boss, which drops fewer items instead."""
        if self._arena is None:
            path = os.path.join(wd.SRC, "WorldServer", "core", "worlds", "impl", "ArenaRounds.cs")
            self._arena = set(re.findall(r'"([^"\n]+)"', wd._read(path))) - set(self.w.loot.tables["arena"])
        rules = self.w.loot.tables["rules"]
        return rules["arenaShare"] * rules["arenaPets"] if m in self._arena else 0

    def sources(self, item):
        """Where a pet drops, as rows(): each dungeon, and the part of the realm, the Crucible or (for
        what's nowhere else) the Arena. Nothing for a pet whose monsters nobody meets, or leave no
        loot where they are."""
        found, arena = [], []
        places = self.w.loot.places()
        raised = {b["empowered"] for b in self.d.resurrection()["bosses"]}
        for m, c in self.drops(item):
            if m in raised:
                continue  # the Elder boss's own, at a relic's better chances
            here = [(m, c, x["name"], self.w.dungeon_pages[x["id"]]) for x, loot in self.dungeons() if m in loot]
            place, page = places.get(m) or next((places[h] for h in places if self.brings(h).get(m)), ("", ""))
            if place and not (page or "").startswith("dungeons/"):
                here.append((m, c, place, page))
            found += here
            if not here and self.arena_rate(m):
                arena.append((m, c * self.arena_rate(m), "The Arena", "arena.html"))
        return self.rows(found or arena)

    def otherwise(self, item):
        """How to get a pet that drops nowhere, as its card's HTML, or nothing when there's no way."""
        esc, core = self.w.equip.h.esc, os.path.join(wd.SRC, "WorldServer", "core")
        if item in self.gen.bazaar:
            return "Nexus Bazaar, %d fame" % self.gen.bazaar[item][0]
        season = self.gen.realm_pass.pet_source(item)
        if season:
            return esc(season)
        ways = []
        shop = re.search(r'\("pets", "%s", (\d+), CurrencyType\.Fame\)' % re.escape(item),
                         wd._read(os.path.join(core, "commands", "doomed", "DoomedEconomyData.cs")))
        if shop:
            ways.append("<code>/shop pets</code>, {:,} fame".format(int(shop.group(1))))
        if '"%s"' % item in wd._read(os.path.join(core, "objects", "player", "Player.DeathSpin.cs")):
            ways.append('<a href="how-to-play.html#the-death-spin">The death spin</a>')
        return " &middot; ".join(ways)

    def lines(self, rows, up=""):
        """The rows as a pet's card shows them: "0.75% (1 in 133) Dreadstump · Pirate Cave"."""
        esc, out = self.w.equip.h.esc, []
        for c, names, place, page in rows:
            who = bw.joined(names) if len(names) <= 3 else "%s and %d more" % (", ".join(names[:2]), len(names) - 2)
            where = '<a href="%s%s">%s</a>' % (up, page, esc(place)) if page else esc(place)
            out.append('<small class="pet-src"><b>%s</b> (1 in %s) %s%s</small>' % (
                bw.pct(c), "{:,}".format(round(1 / c)), esc(who), " &middot; " + where if where else ""))
        return "".join(out)
