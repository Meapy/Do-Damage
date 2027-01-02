"""The wiki's loot calculator (website/wiki/loot-calculator.md), built with the rest by tools/wiki_site.py:

- {{gen:loot-calculator}}: the search, the answer and the options; website/wiki/loot.js works them out
  from wiki/loot-data.js (data() here).
- {{gen:loot-bags}} and {{gen:loot-wishes}}: the bag simulator and the wish list, filled in by loot.js.
- {{gen:loot-bosses}}: every dungeon boss's rarest drop, and {{gen:loot-example}} one drop worked out
  step by step: a page that says something before (or without) its script.

What drops, and how likely, is tools/loot_tables.json, which the game server's own code writes and
checks (source/Tests/LootTablesTests.cs). This file adds what players know things by: names, places,
pictures, and which chest or balloon is whose. loot.js has the rules of Loot.Handle;
tools/check_loot.js compares it with the server's numbers. Rolls the server makes outside the loot
tables are `flat` here: no loot boost counts (the Duat's white bags, the realm events' materials).
"""
import json
import os
import re

import build_wiki as bw
import wiki_data as wd

TABLES = os.path.join(wd.ROOT, "tools", "loot_tables.json")
CORE = os.path.join(wd.SRC, "WorldServer", "core")
BAG_NAMES = ["Brown", "Pink", "Purple", "Egg", "Blue", "Green", "White", "Gold", "Orange", "Red"]
GLOWS = {"rare": 0.25, "epic": 0.5, "legendary": 0.75}  # Loot.Handle's enemyBoost
QUOTED = re.compile(r'"([^"\n]+)"')
ARENA = "The Arena"
# dungeons whose monsters their own code brings in (WorldServer/core/worlds/impl)
CODE_PLACES = {"Deadwater Docks": ["DocksWorld.cs"], "Cursed Library": ["CursedLibraryWorld.cs"], "Mad Lab": ["MadLabWorld.cs"],
               "Secluded Thicket": ["SecludedThicketWorld.cs"]}
TRY = [("item", "Doom Bow"), ("from", "Oryx the Mad God 3"), ("item", "Potion of Life"), ("from", "shtrs The Forgotten King")]


class Calculator:
    def __init__(self, wiki):
        self.w, self.esc = wiki, wiki.equip.h.esc
        with open(TABLES, encoding="utf-8") as f:
            self.tables = json.load(f)
        self.gear = {it["id"]: it for it in wiki.equip.items}
        self.item_slug, self.monster_slug = {}, {}
        self._monsters = self._data = self._places = None

    # --- what's in it ---------------------------------------------------------------------------
    @staticmethod
    def slug(oid, taken):
        """An id for the address, the same from one build to the next."""
        if oid not in taken:
            s, n = bw.slugify(oid), 1
            while s + ("-%d" % n if n > 1 else "") in taken.values():
                n += 1
            taken[oid] = s + ("-%d" % n if n > 1 else "")
        return taken[oid]

    def reach(self, seeds):
        """The monsters these are, and all that their behaviours bring in or name."""
        d = self.w.d
        seen, todo = set(seeds), list(seeds)
        while todo:
            m = todo.pop()
            for block in d.inits.get(m, []) + [d.doomed.get(m) or ""]:
                for shared, x in re.findall(r'(N\()?"([^"\n]+)"', block):
                    # N("x") in a shared builder is "Elder x" in the Elder version, where there is one
                    if shared and m.startswith("Elder ") and "Elder " + x in d.inits:
                        x = "Elder " + x
                    if x not in seen and (x in d.inits or x in d.doomed):
                        seen.add(x)
                        todo.append(x)
        return seen

    @staticmethod
    def twin(name):
        """What a dungeon's regular and Elder versions have in common."""
        return re.sub(r"\b(Elder|The) ", "", name)

    def places(self):
        """{monster: (where it's found, its page or None)}: its dungeon, else its part of the realm, else
        the Arena. A monster that's nowhere isn't in it."""
        if self._places is None:
            self._places = self._find_places()
        return self._places

    def _find_places(self):
        w, d = self.w, self.w.d
        out = {}

        def put(monsters, place, page):
            for m in monsters:
                out.setdefault(m, (place, page))

        def enemies(path):
            return [m for m in QUOTED.findall(wd._read(os.path.join(CORE, *path.split("/")))) if d.objects.get(m, {}).get("enemy")]
        dungeons = {x["id"]: (x, w.dungeon_pages[x["id"]]) for x in w.dungeon_list()}
        raised = d.resurrection()["bosses"]
        for x, page in dungeons.values():
            put([x["boss"]] + w.gen.bosses_of(x["id"]), x["name"], page)
        for b in raised:
            put([b["boss"]], d.worlds[b["dungeon"]]["name"], w.dungeon_pages.get(b["dungeon"]))
            out[b["empowered"]] = (out[b["boss"]][0] + ", raised with a Necromantic Relic", "endgame.html#raising-an-elder-boss")
        put(["Christmas Oryx"], "Oryx's Chamber, in December", None)
        realm, sets = wd.realm(), os.listdir(os.path.join(CORE, "setpieces"))
        import wiki_lands
        import wiki_site
        for title, _, keys in wiki_site.REALM_BANDS:
            put([m for k in keys for m in realm["zones"].get(k, [])], title, "enemies.html#" + bw.slugify(title))
        put(realm["gods"], "The Godlands", "enemies.html#the-godlands")
        put(list(self.tables["realm"]) + realm["events"], "A realm event", "enemies.html")
        lands = enemies("worlds/realm2/Realm2Themes.cs") + enemies("worlds/realm2/Realm2Camps.cs")
        for land in w.lands.lands[len(wiki_lands.BASE):]:
            put([land["event"]] + land["quests"] + land["mobs"] + land["rare"], land["title"], land["href"])
        put(lands, "Realm 2", "endgame.html#realm-2")
        floors = wd._read(os.path.join(wd.SRC, "Shared", "crucible", "CrucibleRules.cs"))
        tower = re.findall(r'new CrucibleFloor\(\d+, "[^"]+", "[^"]+", "([^"]+)"', floors)
        put(tower, "The Crucible", "arena.html#the-crucible")
        # and whatever those bring with them, where they're not known from somewhere else
        for x, page in dungeons.values():
            put(self.reach(d.map_objects(d.worlds[x["id"]]) + [x["boss"]] + w.gen.bosses_of(x["id"])), x["name"], page)
        for x, page in dungeons.values():  # what a dungeon's own code brings in
            for f in CODE_PLACES.get(x["id"], []):
                put(self.reach(enemies("worlds/impl/" + f)), x["name"], page)
        for x, page in dungeons.values():  # its other rooms (Haunted Cemetery Gates)
            for wid in d.worlds:
                if wid.startswith(x["id"] + " "):
                    put(self.reach(d.map_objects(d.worlds[wid])), x["name"], page)
        heroes = [m for f in sets if f.endswith(".cs") for m in enemies("setpieces/" + f)]
        heroes += [m for f in os.listdir(os.path.join(CORE, "worlds")) if f.startswith("RealmManager") for m in enemies("worlds/" + f)]
        put(self.reach(realm["gods"] + realm["events"] + heroes + [m for z in realm["zones"].values() for m in z]), "The realm", "enemies.html")
        put(self.reach(lands), "Realm 2", "endgame.html#realm-2")
        put(self.reach(tower), "The Crucible", "arena.html#the-crucible")
        # a monster's Elder version is in the Elder version of its dungeon, and the other way round
        by_twin = {}
        for x, page in dungeons.values():
            by_twin.setdefault(self.twin(x["name"]), {})["Elder" in x["name"]] = (x["name"], page)
        for m in self.tables["monsters"]:
            elder = m.startswith("Elder ")
            other = out.get(m[len("Elder "):] if elder else "Elder " + m)
            if m not in out and other and elder in by_twin.get(self.twin(other[0]), {}):
                out[m] = by_twin[self.twin(other[0])][elder]
        put(self.tables["arena"], ARENA, "arena.html")
        return out

    def monsters(self):
        """[dict(id, name, place, page, parts)] of what players can fight that drops something: parts are
        the loot tables a kill rolls, its own and its chests', each (table, its own loot boost)."""
        if self._monsters is not None:
            return self._monsters
        d, t = self.w.d, self.tables
        tables, empowered = t["monsters"], set(t["empowered"])
        raised = {b["empowered"]: b["boss"] for b in d.resurrection()["bosses"]}
        places = self.places()
        flat = {m: [[i, c] for i, c in lst] for m, lst in d.duat_spoils().items()}
        out, known = [], {}
        for m in sorted(set(tables) | set(flat)):
            if m not in places or bw.HIDDEN_MONSTER.search(m) or not d.objects.get(m, {}).get("enemy"):
                continue
            place, page = places[m]
            holders, todo = [], [raised.get(m, m)]
            while todo:
                for h in d.loot_left(todo.pop()):
                    if h in tables and h not in holders and h != m:
                        holders.append(h)
                        todo.append(h)
            parts = [[h, t["rules"]["empoweredBoost"] if h in empowered else 0] for h in ([m] if m in tables else []) + holders]
            more = [[i, c, "duat"] for i, c in flat.get(m, [])] + [[i, c, "realm"] for i, c in t["realm"].get(m, [])]
            name = self.w.mon(m)["name"]
            # the same monster under several ids (the Lost Halls' pots) once
            same = (name, place, json.dumps([tables.get(p) for p, _ in parts]))
            if same in known:
                continue
            known[same] = m
            out.append({"id": m, "name": name, "place": place, "page": page, "parts": parts, "flat": more,
                        "hp": self.w.mon(m)["hp"], "winter": any(p in t["winter"]["bosses"] for p, _ in parts)})
        self._monsters = out
        return out

    @staticmethod
    def art(html):
        """A sprite's numbers, for loot.js to draw it: [sheet, width, height, sheet's width, left, top]."""
        m = re.search(r'class="spr sh(\d+)" style="width:([\d.]+)px;height:([\d.]+)px;background-size:([\d.]+)px auto;'
                      r'background-position:(-?[\d.]+)px (-?[\d.]+)px"', html)
        return [int(float(n)) if float(n) == int(float(n)) else float(n) for n in m.groups()] if m else 0

    def boss_of(self, dungeon):
        return next((m for m in self.monsters() if m["id"] == dungeon["boss"]), None)

    def data(self):
        """loot-data.js, worked out once: the slugs links use come with it."""
        if self._data is None:
            self._data = self._write()
        return self._data

    def _write(self):
        """wiki/loot-data.js: what loot.js works from. Items, pools and tables are referred to by number."""
        w, d, t = self.w, self.w.d, self.tables
        items, item_at, pools, pool_at, tables, table_at = [], {}, [], {}, [], {}
        boxes = {b: p for b, p in wd.mystery_sets().items() if b in t["items"]}

        def item(oid):
            if oid not in item_at:
                item_at[oid] = len(items)
                it = self.gear.get(oid)
                bag, flags = t["items"].get(oid) or [d.objects.get(oid, {}).get("bag", 0), ""]
                items.append({"i": self.slug(oid, self.item_slug), "n": d.name(oid), "t": w.equip.tag(it) if it else "",
                              "b": bag, "f": flags, "h": w.item_href.get(oid) or "", "s": self.art(w.item_sprite(oid, 32))})
                if oid in t["rules"]["maxPotions"]:
                    items[-1]["m"] = 1
            return item_at[oid]

        def what(name):
            """An item's number, or a pool's as -1 and down."""
            if not name.startswith("#"):
                return item(name)
            if name not in pool_at:
                kind, _, tier = name[1:].partition(" ")
                title = {"Weapon": "weapon", "Ability": "ability", "Armor": "armor", "Ring": "ring", "Potion": "potion"}.get(kind)
                pool_at[name] = len(pools)
                pools.append({"n": "T%s %s" % (tier, title) if title else "Any untiered item",
                              "of": [[item(i), x] for i, x in t["pools"][name[1:]]]})
            return -1 - pool_at[name]

        def table(m):
            if m not in table_at:
                table_at[m] = len(tables)
                tables.append([[what(r[0])] + r[1:] for r in t["monsters"][m]])
            return table_at[m]

        monsters = []
        for m in sorted(self.monsters(), key=lambda m: (m["name"], m["place"])):
            rec = {"i": self.slug(m["id"], self.monster_slug), "n": m["name"], "p": m["place"], "h": m["page"] or "",
                   "s": self.art(w.mon_sprite(m["id"], 40)), "l": [[table(p), b] for p, b in m["parts"]]}
            if m["flat"]:
                rec["x"] = [[item(i), c, k] for i, c, k in m["flat"]]
            if m["winter"]:
                rec["w"] = 1
            if m["id"] in t["realm"]:
                rec["r"] = 1
            if m["place"] == ARENA:
                rec["a"] = 1
            if m["id"] == "Christmas Oryx":
                rec["mo"] = [12]
            known = " ".join(x for x in re.findall(r"[a-z0-9']+", m["id"].lower()) if x not in m["name"].lower())
            if known:
                rec["k"] = known  # what else to find it by: "3", of Oryx the Mad God 3
            o = w.d.elements.get(m["id"])
            if o is not None and any(o.find(k) is not None for k in ("Quest", "Hero", "Encounter")):
                rec["q"] = 1  # one that can come Rare, Epic or Legendary (Enemy.Init)
            rec["o"] = 1 if m["id"] in {x["boss"] for x in w.dungeon_list()} else 0
            monsters.append(rec)
        winter = [[item(i), c, t["winter"]["threshold"]] for i, c in t["winter"]["loot"]]
        gives = {item(b): [item(p) for p in pieces] for b, pieces in boxes.items()}
        # what something in it gives, itself or out of a box
        got = {r[0] for table in tables for r in table} | {r[0] for r in winter} | {x[0] for m in monsters for x in m.get("x", [])}
        got |= {i for n in [n for n in got if n < 0] for i, _ in pools[-1 - n]["of"]}
        got |= {i for b, pieces in gives.items() if b in got for i in pieces}
        self.dropped = {oid for oid, n in item_at.items() if n in got}
        cfg = json.loads(wd._read(os.path.join(wd.SRC, "WorldServer", "wServer.json")).lstrip("\ufeff"))["serverSettings"]
        effects = ("potionChance", "potionAmount", "relicChance", "whiteChance", "crucibleWhiteChance")
        events = [dict({"n": e.get("name", ""), "from": int(e["start"].timestamp() * 1000), "to": int(e["end"].timestamp() * 1000)},
                       **{k: e[k] for k in effects if float(e.get(k, 1) or 1) > 1})
                  for e in wd.server_events() if any(float(e.get(k, 1) or 1) > 1 for k in effects)]
        rules = dict(t["rules"], weekend=float(cfg.get("wkndBoost", 0)), event=float(cfg.get("lootEvent", 0)), glows=GLOWS)
        rules.pop("maxPotions")
        out = {"rules": rules, "events": events, "bags": [[n, self.art(w.sp.html(d.texture("Loot Bag %d" % i), 32, ""))] for i, n in enumerate(BAG_NAMES)],
               "items": items, "pools": pools, "tables": tables, "monsters": monsters, "winter": winter,
               "winterMonths": t["winter"]["months"], "boxes": gives, "sets": self.sets(item_at)}
        return "// The loot calculator's numbers, written by tools/wiki_loot.py\n(function (d) { if (typeof module !== \"undefined\") module.exports = d; else window.LOOT_DATA = d; })(%s);\n" % (
            json.dumps(out, ensure_ascii=False, separators=(",", ":")))

    def sets(self, item_at):
        """[[name, its pieces]] of the sets with two pieces or more that drop."""
        sets = {}
        for it in self.w.equip.items:
            name = it["el"].get("setName")
            if name and it["id"] in item_at:
                sets.setdefault(name, []).append(item_at[it["id"]])
        return sorted([n, p] for n, p in sets.items() if len(p) > 1)

    # --- the page -------------------------------------------------------------------------------
    def link(self, kind, oid):
        """The calculator opened at an item ("item") or a monster ("from"), or nothing if it isn't in it."""
        self.data()
        if kind == "item" and oid not in self.dropped:
            return ""
        slug = (self.item_slug if kind == "item" else self.monster_slug).get(oid)
        return "loot-calculator.html#%s=%s" % (kind, slug) if slug else ""

    def form(self, used):
        w, esc = self.w, self.esc
        chk = '<label class="dps-c"><input type="checkbox" id="lc-{1}"><span>{0} <small>{2}</small></span></label>'.format
        pick = lambda name, ident, options: '<label class="dps-f"><span>%s</span><select id="lc-%s">%s</select></label>' % (
            name, ident, "".join('<option value="%s">%s</option>' % o for o in options))
        guild = self.tables["rules"]["guild"]
        tries = []
        for kind, oid in TRY:
            name = w.d.name(oid) if kind == "item" else w.mon(oid)["name"]
            art = w.item_sprite(oid, 24) if kind == "item" else w.mon_sprite(oid, 24)
            tries.append('<button type="button" data-go="%s">%s%s</button>' % (self.link(kind, oid).split("#")[1], art, esc(name)))
        return ('<noscript><p class="note">The calculator needs JavaScript. The table and the rules below don\'t.</p></noscript>'
                '<div class="lc" id="lc" data-start="%s" hidden><div class="lc-find"><label for="lc-q">What are you after?</label>'
                '<input id="lc-q" type="search" placeholder="Type an item or a boss" autocomplete="off" role="combobox" '
                'aria-expanded="false" aria-controls="lc-hits" aria-autocomplete="list"><ul id="lc-hits" role="listbox" '
                'aria-label="Items and bosses" hidden></ul><p class="lc-try"><span>Try</span>%s</p></div>'
                '<div class="dps lc-two"><div class="dps-out lc-out"><div class="lc-what" id="lc-what"></div>'
                '<div class="dps-n" aria-live="polite"><b id="lc-n"></b><span id="lc-of"></span></div>'
                '<div class="dps-say" id="lc-say"></div>'
                '<div class="lc-kills" id="lc-kills"><label for="lc-done">Kills so far</label><input id="lc-done" type="number" min="0" max="999999" '
                'step="1" inputmode="numeric" placeholder="0"><p id="lc-luck"></p></div>'
                '<p class="dps-do" id="lc-do"></p></div>'
                '<form class="dps-form" autocomplete="off">' % (self.link(*TRY[0]).split("=")[1], "".join(tries)) +
                pick("How much of the damage do you do?", "group", [
                    ("1", "All of it: I'm on my own"), ("0.5", "Half: there are two of us"), ("0.25", "A quarter: there are four of us"),
                    ("0.1", "A tenth: there are ten of us"), ("0.05", "A twentieth: it's a crowd"), ("own", "I'll set it myself\u2026")]) +
                '<label class="dps-f" id="lc-own" hidden><span id="lc-share-now"></span><input type="range" id="lc-share" min="0" max="100" step="1"></label>' +
                chk("Loot Drop Potion", "drop", "or a Lucky Clover: 50% more loot while it runs") +
                chk("It's the weekend", "weekend", '<span id="lc-weekend-now"></span>') +
                '<div id="lc-events"></div><details class="dps-opt" id="lc-opt"><summary><b>More options</b><small id="lc-opt-now"></small></summary><div>' +
                pick("Your guild's hall", "guild", [("0", "No guild")] + [(n, "Guild Hall %d (+%g%%)" % (n, b * 100)) for n, b in enumerate(guild, 1)]) +
                '<label class="dps-f"><span>Loot from the <a href="champions.html">Hall of Champions</a>, up to %g%%</span><input type="number" id="lc-champ" '
                'min="0" max="%g" step="0.5" value="0" inputmode="decimal"></label>' % ((self.tables["rules"]["championCap"] * 100,) * 2) +
                pick("How the monster came", "glow", [("", "As usual"), ("rare", "Rare (+25%)"), ("epic", "Epic (+50%)"), ("legendary", "Legendary (+75%)"),
                                                     ("empowered", "Empowered realm event (+100%)")]) +
                '<p id="lc-glow-note"></p>' +
                chk("I'm in the Legends", "legend", "+1%, for the top 20 by fame") +
                chk("My character is Hard Mode", "hard", "white bags twice as likely") +
                chk("My stats are all maxed", "maxed", "halves Potions of Max") +
                '</div></details><p class="dps-do"><button type="button" id="lc-copy">Copy link</button>'
                '<button type="button" id="lc-reset">Start over</button></p></form></div>'
                '<section class="lc-list"><h3 id="lc-title"></h3><p class="muted" id="lc-about"></p><ol class="dps-list" id="lc-list"></ol>'
                '<p class="dps-do"><button type="button" id="lc-all" hidden></button></p></section></div>'
                '<script src="loot-data.js?v=@INDEX@" defer></script><script src="loot.js?v={{BUILD}}" defer></script>')

    def bags(self, used):
        return ('<div class="lc-sim" id="lc-sim" hidden><p id="lc-sim-who"></p><p class="dps-do" id="lc-sim-do"></p>'
                '<div id="lc-sim-out" aria-live="polite"></div></div>')

    def wishes(self, used):
        return ('<div class="lc-wish" id="lc-wish" hidden><p id="lc-wish-none">Nothing on it yet. Find an item above and press '
                '<b>Add to wish list</b>.</p><div id="lc-wish-items" class="loots"></div><div class="lc-wish-how" id="lc-wish-how">'
                '<label class="dps-f"><span>Send me to</span><select id="lc-wish-by"><option value="best">the best boss for each item</option>'
                '<option value="few">as few bosses as possible</option></select></label></div><ol class="lc-plan" id="lc-plan"></ol>'
                '<p class="dps-do" id="lc-wish-do"><button type="button" id="lc-wish-copy">Copy link to this list</button>'
                '<button type="button" id="lc-wish-clear">Clear the list</button></p></div>')

    # --- what the page says without its script ----------------------------------------------------
    def chance(self, m, alone=2.0):
        """{item: its chance a kill} on your own with no boosts and no event, as loot.js has it."""
        t = self.tables
        none = {}

        def add(oid, c):
            none[oid] = none.get(oid, 1) * (1 - c)
        pet = lambda i: t["rules"]["petDropRate"] if "p" in t["items"][i][1] else 1
        for part, boost in m["parts"]:
            for r in t["monsters"][part]:
                more = r[3] if len(r) > 3 else {}
                if "season" in more:
                    continue
                if r[0].startswith("#"):
                    pool = t["pools"][r[0][1:]]
                    whole = sum(x for _, x in pool)
                    for i, x in pool:
                        add(i, x / whole * min(1, r[1] * (alone + boost)))
                else:
                    p = min(1, r[1] * (alone + boost)) * pet(r[0])
                    add(r[0], 1 - (1 - p) * (1 - more.get("one", 0)))
        for i, c, _ in m["flat"]:
            add(i, c)
        return {i: 1 - n for i, n in none.items()}

    @staticmethod
    def odds(p):
        return "every kill" if p >= 0.9995 else "%d%%" % round(p * 100) if p >= 0.5 else "1 in %s" % (
            "{:,}".format(round(1 / p)) if p <= 0.1 else ("%.1f" % (1 / p)).replace(".0", ""))

    @staticmethod
    def kills(p, sure):
        import math
        return 1 if p >= sure else math.ceil(math.log(1 - sure) / math.log(1 - p) - 1e-9)

    def rarest(self, m):
        """A boss's rarest gear (its rarest drop of any kind when it has none of its own)."""
        c = self.chance(m)
        own = {r[0] for p, _ in m["parts"] for r in self.tables["monsters"][p]} | {i for i, _, _ in m["flat"]}
        gear = [i for i in own if i in c and i in self.w.item_href] or [i for i in own if i in c]
        return min(gear, key=lambda i: (c[i], i)) if gear else None, c

    def bosses(self, used):
        """Every dungeon boss, its rarest drop and how many kills that takes."""
        rows = []
        for x in sorted(self.w.dungeon_list(), key=lambda x: x["name"]):
            m = self.boss_of(x)
            best, c = self.rarest(m) if m else (None, {})
            if not best:
                continue
            p = c[best]
            rows.append('<tr><td><a href="%s">%s</a></td><td><a href="%s">%s</a></td><td><a href="%s">%s</a></td>'
                        '<td class="n">%s</td><td class="n">%s</td></tr>' % (
                            self.link("from", m["id"]), self.esc(m["name"]), self.w.dungeon_pages[x["id"]], self.esc(x["name"]),
                            self.link("item", best), self.esc(self.w.d.name(best)), self.odds(p), "{:,}".format(self.kills(p, 0.5))))
        return self.w.gen.balance.table([("Boss", 0), ("Dungeon", 0), ("Rarest drop", 0), ("Chance", 1), ("Kills for an even chance", 1)], rows)

    def example(self, used):
        """The rule with one of Oryx 3's drops put in."""
        m = next(m for m in self.monsters() if m["id"] == "Oryx the Mad God 3")
        row = next(r for r in self.tables["monsters"][m["id"]] if r[0] == "Divinity")
        own, boost = row[1], 1 + 0.25 + 0.5
        p = own * boost
        return ('<p class="note">For example, %s drops the %s at %s%%, to players who did more than %g%% of the damage. Do a quarter of the '
                'damage with a Loot Drop Potion running and that\'s %s%% &times; (1 + 0.25 + 0.5) = <b>%s%%</b>, or %s. Half the '
                'players who try would have one after %d kills, and nine in ten after %d.</p>' % (
                    self.esc(m["name"]), self.esc(self.w.d.name(row[0])), "%g" % (own * 100), row[2] * 100, "%g" % (own * 100),
                    "%g" % round(p * 100, 3), self.odds(p), self.kills(p, 0.5), self.kills(p, 0.9)))
