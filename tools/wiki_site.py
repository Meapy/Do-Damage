"""Builds the website's wiki (website/wiki/) into <site>/wiki, sprites and all.

    python tools/wiki_site.py [--out build/site/wiki-preview]   # tools/build_site.py runs it too

- The guides are Markdown, website/wiki/<page>.md, with a front matter block: title, nav (order),
  section, icon (an object id from the game's XML, drawn as its sprite in the page list), summary
  (for search engines), head (its <title> there, 47 letters at most; the title without one), shot (a
  picture in website/screenshots for links shared to it) and blurb (one line under the title). The Markdown is build_wiki.markdown's
  plain subset; `{{gen:<name>}}` on a line of its own is a section built from the game's data
  (Wiki.GEN below) and `{{v:<name>}}` a number read from the code (build_wiki.Gen.values).
- Every dungeon gets a page of its own (wiki/dungeons/<slug>.html): its boss, the enemies in it,
  how to get in and what drops, from the same data the old dungeon list used (build_wiki.Gen).
- Every class gets a page (wiki/classes/<slug>.html): its stats, its ability by tier, its damage a
  second by tier and the special gear it can use.
- Every kind of equipment gets a page (wiki/equipment/<kind>.html): the items players can get,
  tiered first, then the untiered ones, each opening to its numbers and where it comes from
  (wiki_gear.Gear).
- The DPS calculator (dps-calculator.md): its form, tables and dps-data.js are tools/wiki_dps.py's.
- The loot calculator (loot-calculator.md): its form, tables and loot-data.js are tools/wiki_loot.py's.
- Where pets drop and how often, on the dungeon pages and the Pets page: tools/wiki_pets.py.
- Sprites are cut from the client's sheets (assets) by CSS: the sheets are copied to
  wiki/sheets/ and wiki/sprites.css names them; each sprite is drawn at a whole multiple of its
  pixels, so it stays sharp.
- wiki.css and wiki.js in website/wiki/ are the wiki's look and its live parts (search, filters,
  "On this page"); they are copied as they are, as is any other file there.
"""
import argparse
import hashlib
import html
import json
import os
import re
import shutil
import sys
import xml.etree.ElementTree as ET

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_wiki as bw  # noqa: E402
import wiki_data as wd  # noqa: E402
import wiki_dps  # noqa: E402
import wiki_lands  # noqa: E402
import wiki_loot  # noqa: E402
import wiki_pets  # noqa: E402
import wiki_gear  # noqa: E402
import wiki_behave as wb  # noqa: E402

ROOT = wd.ROOT
SRC = os.path.join(ROOT, "website", "wiki")
esc, slugify = bw.esc, bw.slugify

# things a dungeon's map or its boss's script brings in that aren't enemies to show
NOT_ENEMY = re.compile(r"Trap|Bubble|Lanturn|Whirlpool|Obstacle|Statue$|HomingFire|Explosion|Egg Sac|Maggot Egg|"
                       r"Mini Hive|Sea Slurp Home|Seal of the Warden|CC Crystal|Abyss Idol|Ruins Cactus|Ruins Monolith")
# map objects that aren't monsters to fight, and names only the code uses ("shtrs Abandoned Switch 2")
PROP = re.compile(r"(?i)switch|generator|spawner|lever|pressure plate|chest spawn")
CODE_NAME = re.compile(r"^[a-z][a-z0-9]* ")
SPAWNS = re.compile(r'(?:Spawn|SpawnMinionImmediate\.Instance|TossObject|Reproduce|Transform)\(\s*(?:T\()?"([^"]+)"')
# the dungeon groups, in the order of the Dungeons page
GROUPS = [("realm", "From the realm", "Their portals drop from realm monsters, or they open with a key."),
          ("oryx", "The Oryx chain", "Close a realm and follow Oryx down, one stage after the other."),
          ("elder", "Elder dungeons", "Harder versions of the regular dungeons, with twice the experience and better loot."),
          ("doomed", "Minigames and more", "Most open with a key from the Nexus Bazaar.")]
DIFFICULTY = bw.DIFFICULTY_WORDS
# the equipment groups players can get, in the order a kind's page shows them
EQUIP_GROUPS = [("tiered", "Tiered", "Drop all over the game. The higher the tier, the better."),
                ("untiered", "Untiered", "Each drops from particular bosses, with an effect or numbers of its own."),
                ("set", "Sets", "One piece of a set of four for one class."),
                ("legendary", "Legendary", "Rare untiered items."),
                ("ethereal", "Ethereal", "Rare untiered items."),
                ("ascended", "Ascended", "Oryx the Ascended God's gear, made at the Divine Forge.")]
SHOWN = {g for g, _, _ in EQUIP_GROUPS}
STAT_POTIONS = ["Potion of Life", "Potion of Mana", "Potion of Attack", "Potion of Defense", "Potion of Speed",
                "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"]
POTION_WORDS = {"Potion of Life": "+5 max HP", "Potion of Mana": "+5 max MP", "Potion of Attack": "+1 Attack",
                "Potion of Defense": "+1 Defense", "Potion of Speed": "+1 Speed", "Potion of Dexterity": "+1 Dexterity",
                "Potion of Vitality": "+1 Vitality", "Potion of Wisdom": "+1 Wisdom"}
# loot bags from the most common to the rarest (Loots.LOOT_BAG_WEIGHTS)
BAG_ORDER = [0, 1, 2, 3, 4, 5, 7, 8, 9, 6]
# the realm's lands, shore to mountains (RealmManager.RegionMobs), as the Enemies page groups them
REALM_BANDS = [("The shore", "Where you arrive. Nothing here is a threat.", ["ShoreSand", "ShorePlains"]),
               ("The lowlands", "Sand, plains and forest just inland.", ["LowPlains", "LowForest", "LowSand"]),
               ("The midlands", "Tougher monsters, and the first dungeon portals worth taking.", ["MidPlains", "MidForest", "MidSand"]),
               ("The highlands", "Quest monsters that hit hard, and drop the better portals.", ["HighPlains", "HighForest", "HighSand"]),
               ("The Godlands", "The gods: stat potions, the best realm loot, and a fight every time.", ["Mountains"])]
CONDITION_WORDS = {"ArmorBroken": "Armor Broken", "Paralyzed": "Paralyzed", "Quiet": "Silenced", "Unstable": "Unstable",
                   "Stunned": "Stunned", "Bleeding": "Bleeding", "Petrify": "Petrified", "Darkness": "Darkness"}
# the Nexus's places, for its page: (object id for the sprite, name, what it's for, the wiki page)
# (object, name, what it's for, page[, the object whose picture the card shows: a 3D model has none])
NEXUS_PLACES = [
    ("Support Bot", "Support Bot", "Tips, XP gifts every few minutes, and now and then a free dungeon portal.", "getting-started.html"),
    ("Vault Portal", "Vault portal", "Your vault: chests that keep your items safe, your potion storage and your gifts.", "vault.html"),
    ("NG Armoire", "Armoire", "Skins for your class, bought with gold.", "vault.html#skins-and-looks"),
    ("Name Changer", "Name Changer", "Change your name. The first time is free.", "vault.html#skins-and-looks"),
    # the glass's own texture is only its plinth (the client draws the glass): the Fortune Teller's crystal ball
    ("ft big orb", "Scrying Glass", "Watch a player out in the realm, live, and the latest deaths' replays.", "champions.html#the-scrying-glass"),
    ("Divine Forge", "Divine Forge", "Forge two items into a better one, sell items for fame, and the Realmforge.", "crafting.html"),
    ("Enchanter", "Enchanter", "Put imprints on Enthroned gear.", "crafting.html#the-enchanter"),
    ("Market Broker", "Market Broker", "Buy from and sell to other players, even while they're offline.", "marketplace.html"),
    ("The Tinkerer", "The Tinkerer", "Your daily, weekly and monthly quests.", "quests.html"),
    ("The Chronicler", "The Chronicler", "The daily login reward and your achievements.", "quests.html#the-daily-reward"),
    ("NG Guild Register", "Guild Register", "Make a guild or leave yours. The Guild Hall beside it leads to your guild's hall.", "guilds.html"),
    ("Battle Arena Portal", "Arena", "Waves of bosses that get harder until everyone has fallen.", "arena.html"),
    ("Crucible Portal", "The Crucible", "A tower of champions, one on each floor. One climb a day.", "arena.html#the-crucible"),
    ("The Warcaller", "The Warcaller", "The whole server's weekly community goals.", "quests.html#community-goals"),
    ("The Wayfarer", "The Wayfarer", "The Realm Pass: a new season of rewards every month.", "realm-pass.html"),
    ("The Pen Keeper", "The Pen Keeper", "Feed your pet to level it up, and grow it.", "pets.html"),
    ("Champions Monument", "Hall of Champions", "The server's leaderboards, with rewards for the top ten.", "champions.html"),
    ("The Herald", "The Herald", "The server's week in numbers.", "champions.html#the-herald"),
    ("White Star Monument", "The First White Star", "Shoop's statue in the Arena court: the first to earn the white star.",
     "nexus.html#the-first-white-star", "Paladin"),
]
# links in the old wiki's generated sections (build_wiki.Gen), to the pages that took their place
OLD_PAGES = {"progression.html": "how-to-play.html", "forge.html": "crafting.html", "imprints.html": "crafting.html#the-enchanter",
             "items.html": "vault.html", "realm-2.html": "endgame.html#realm-2", "crucible.html": "arena.html#the-crucible",
             "community-goals.html": "quests.html#community-goals", "gear.html": "equipment.html",
             "faq.html": "index.html", "necromantic-relic.html": "endgame.html#raising-an-elder-boss",
             "gear-statistics.html": "classes.html"}
# for search engines: a page's <title> ends with SITE_TAIL, and is cut in results after about 60 letters;
# its description after about 160. "RotMG" is what players search for.
SITE_TAIL = " | {{NAME}} wiki"
HOME_TILES = [("getting-started", "New here?", "Make a character, get free gear and find your feet."),
              ("how-to-play", "How to play", "Stats, levels, loot, potions and what happens when you die."),
              ("dungeons", "Dungeons", "Every dungeon: how to get in, the boss, and what drops."),
              ("bosses", "Bosses", "Every boss in one place, from the easiest to Oryx."),
              ("enemies", "Enemies", "What lives in the realm, land by land, and its events."),
              ("equipment", "Equipment", "Every weapon, ability, armor and ring you can find."),
              ("dps-calculator", "DPS calculator", "Your damage a second with any class, weapon and target."),
              ("loot-calculator", "Loot calculator", "Your chance of any drop, and how many kills it takes."),
              ("endgame", "Endgame", "The Godlands, realm events, the Oryx chain and raising Elder bosses."),
              ("nexus", "The Nexus", "Crafting, the Marketplace, quests, the Arena, pets, guilds and the rest.")]


def head_title(*options):
    """The first of a page's titles, best first, that fits a search result (else the last)."""
    return next((t for t in options if len(t) <= 47), options[-1])


def clip(text, most=158):
    """The sentences of a description that fit a search result; at least the first, cut at a word."""
    out = ""
    for s in re.split(r"(?<=[.!?]) ", text):
        if out and len(out) + 1 + len(s) > most:
            break
        out = (out + " " + s).strip()
    return out if len(out) <= most else out[:most - 1].rsplit(" ", 1)[0].rstrip(",;:") + "\u2026"


def listed(names):
    names = list(names)
    return names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1] if names else ""


def meter(level):
    """Six bars, the first `level` of them lit."""
    return '<span class="meter" aria-hidden="true">%s</span>' % "".join(
        '<i class="on"></i>' if i < level else "<i></i>" for i in range(6))


class Sprites:
    """Sprites cut from the client's sheets with CSS: html() for one, css() and copy() for the files."""

    def __init__(self):
        self.sets = wd.image_sets()
        self.sheets = {}  # sheet name -> (css class, file, sheet width)

    def tile(self, texture):
        """(css class, tile w, tile h, x, y) of the texture's first frame, or None."""
        if not texture or texture[0] not in self.sets:
            return None
        name, index = texture
        path, tw, th, bw_, bh = self.sets[name]
        s = self.sheets.get(name)
        if s is None:
            full = os.path.join(ROOT, "assets", path.replace("/", os.sep))
            if not os.path.isfile(full):
                return None
            sw, _ = wiki_gear.png_size(full)
            s = self.sheets[name] = ("sh%d" % len(self.sheets), full, sw)
        cols = max(1, s[2] // bw_)
        return s[0], tw, th, (index % cols) * bw_, (index // cols) * bh

    def html(self, texture, px, label=""):
        """The sprite drawn about px pixels on its longest side, at a whole scale."""
        t = self.tile(texture)
        if not t:
            return '<i class="spr none"%s></i>' % (' title="%s"' % esc(label) if label else "")
        cls, tw, th, x, y = t
        # a whole scale, or a half one for a big sprite drawn small (a nav icon)
        k = max(1, int(round(px / float(max(tw, th))))) if px >= max(tw, th) * .75 else px / float(max(tw, th))
        sw = self.sheets_w(cls)
        return ('<i class="spr %s" style="width:%gpx;height:%gpx;background-size:%gpx auto;'
                'background-position:-%gpx -%gpx"%s></i>' % (
                    cls, tw * k, th * k, sw * k, x * k, y * k, ' role="img" aria-label="%s"' % esc(label) if label else ""))

    def sheets_w(self, cls):
        for c, _, sw in self.sheets.values():
            if c == cls:
                return sw
        return 0

    def write(self, out):
        """wiki/sheets/<name>.png and wiki/sprites.css; returns the css, for the search index's stamp."""
        os.makedirs(os.path.join(out, "sheets"), exist_ok=True)
        rules = []
        for name, (cls, full, _) in sorted(self.sheets.items(), key=lambda kv: int(kv[1][0][2:])):
            shutil.copy2(full, os.path.join(out, "sheets", name + ".png"))
            with open(full, "rb") as f:
                v = hashlib.sha1(f.read()).hexdigest()[:8]
            rules.append(".%s{background-image:url(sheets/%s.png?v=%s)}" % (cls, name, v))
        css = "/* The sprite sheets, written by tools/wiki_site.py */\n" + "\n".join(rules) + "\n"
        with open(os.path.join(out, "sprites.css"), "w", encoding="utf-8", newline="\n") as f:
            f.write(css)
        return css


class Wiki:
    def __init__(self):
        self.gen = bw.Gen()
        self.d = self.gen.d
        self.sp = Sprites()
        self.equip = self.gen.equip
        self._mon = {}
        self.beh = wb.Describer(self.d, lambda m: bw.who(self.d, m))  # what monsters do, from their behaviours
        self.dungeon_pages = {}  # dungeon id -> its page, from the wiki's root
        for x in self.gen.dungeons():
            if x["boss"]:
                self.dungeon_pages[x["id"]] = "dungeons/%s.html" % slugify(x["id"])
        self.class_pages = {c["name"]: "classes/%s.html" % slugify(c["name"]) for c in self.d.classes()}
        # equipment players can get, and where each one is shown (from the wiki's root)
        self.item_href = {}
        for slot, lst in self.equip.by_slot.items():
            for it in lst:
                if it["group"] in SHOWN:
                    self.item_href[it["id"]] = "equipment/%s#%s" % (self.kind_file(slot), it["anchor"])
        self.index = []
        self._enemy_page = None
        self.lands = wiki_lands.Lands(self)
        self.dps = wiki_dps.Calculator(self)
        self.loot = wiki_loot.Calculator(self)
        self.pets = wiki_pets.Pets(self)

    # --- monsters -----------------------------------------------------------------------------
    def mon(self, m):
        """A monster's numbers: name, health, defense, experience, its hits, what they inflict."""
        if m in self._mon:
            return self._mon[m]
        d = self.d
        o = d.objects.get(m) or {}
        el = d.elements.get(m)
        hits, effects, pierce = [], {}, False
        xp = 0
        if el is not None:
            for p in el.findall("Projectile"):
                dmg = wd._int(p.findtext("Damage"), 0) or wd._int(p.findtext("MaxDamage"), 0)
                if dmg:
                    hits.append(dmg)
                if p.find("ArmorPiercing") is not None:
                    pierce = True
                for c in p.findall("ConditionEffect"):
                    name = (c.text or "").strip()
                    if name:
                        effects[name] = max(effects.get(name, 0), float(c.get("duration") or 0))
            mult = float(el.findtext("XpMult") or 1)
            xp = int(o.get("hp", 0) / 10.0 * mult)
        info = {"id": m, "name": bw.who(d, m), "hp": d.boss_health(m) or o.get("hp", 0), "def": o.get("defense", 0),
                "xp": xp, "hits": hits, "effects": effects, "pierce": pierce, "texture": d.texture(m),
                "god": el is not None and el.find("God") is not None}
        self._mon[m] = info
        return info

    def mon_sprite(self, m, px):
        return self.sp.html(self.d.texture(m), px, bw.who(self.d, m))

    def enemies(self, wid, boss):
        """The enemies a dungeon holds: on its map, and what its monsters bring in (two steps deep)."""
        d = self.d
        seeds = d.map_objects(d.worlds[wid]) + self.gen.bosses_of(wid) + ([boss] if boss else [])
        depth = {s: 0 for s in seeds}
        todo, seen, out = list(seeds), set(), []
        while todo:
            m = todo.pop(0)
            if m in seen:
                continue
            seen.add(m)
            o = d.objects.get(m)
            if not o or not o["enemy"]:
                continue
            if depth[m] < 2:
                for b in d.inits.get(m, []) + [d.doomed.get(m) or ""]:
                    for s in SPAWNS.findall(b) + SPAWNS.findall(wb.helpers_of(b)):
                        if s not in depth:
                            depth[s] = depth[m] + 1
                            todo.append(s)
            if (m == boss or bw.HIDDEN_MONSTER.search(m) or bw.BOSS_PROPS.search(m) or NOT_ENEMY.search(m)
                    or not 0 < o["hp"] < 500000 or not self.sp.tile(d.texture(m))):
                continue
            if bw.who(d, m) not in [bw.who(d, x) for x in out]:
                out.append(m)
        # the toughest first
        return sorted(out, key=lambda x: -self.mon(x)["hp"])

    def hit_words(self, info):
        if not info["hits"]:
            return ""
        lo, hi = min(info["hits"]), max(info["hits"])
        return "{:,}".format(hi) if lo == hi else "%s&ndash;%s" % ("{:,}".format(lo), "{:,}".format(hi))

    def effect_chips(self, info):
        chips = []
        for name, dur in sorted(info["effects"].items(), key=lambda kv: -kv[1]):
            word = CONDITION_WORDS.get(name, re.sub(r"(?<=[a-z])(?=[A-Z])", " ", name))
            chips.append('<span class="chip-fx">%s%s</span>' % (esc(word), " %gs" % dur if dur else ""))
        if info["pierce"]:
            chips.append('<span class="chip-fx pierce">Armor piercing</span>')
        return "".join(chips)

    @staticmethod
    def track_button(name, long=False):
        """Copies the command that tracks a dungeon, monster or land in the realm (wiki.js, "Copy")."""
        return '<button type="button" class="track" data-copy="/track %s" title="Copy /track %s, to paste in the game\'s chat">%s</button>' % (
            esc(name), esc(name), "Copy <code>/track %s</code>" % esc(name) if long else "Track")

    def land_links(self, m, up=""):
        """The lands a monster lives in, each linked to its place on the Lands page; "" for one that isn't the realm's."""
        return bw.joined(['<a href="%s%s">%s</a>' % (up, land["href"], esc(land["name"])) for land in self.lands.lands_of(m)])

    @property
    def enemy_page(self):
        """{monster of the realm: its card}: on the Enemies page, or among its land's on the Lands page."""
        if self._enemy_page is None:
            zones = [m for ms in wd.realm()["zones"].values() for m in ms]
            self._enemy_page = out = {}
            for land in self.lands.lands:
                event = [land["event"]] if land["event"] else []
                for m in event + land["quests"] + land["camps"] + land["mobs"] + land["rare"]:
                    page = "enemies" if m in event + land["quests"] + land["camps"] or m in zones else "lands"
                    href = "%s.html#e-%s" % (page, slugify(self.mon(m)["name"]))
                    # (two are called Lost Sentry)
                    out.setdefault(m, href if m in out or href not in out.values() else href + "-2")
        return self._enemy_page

    def source_chip(self, m, chance, up=""):
        """Who drops a dungeon's portal: the monster, its chance and the land it lives in."""
        name, href, lands = esc(bw.who(self.d, m)), self.enemy_page.get(m), self.land_links(m, up)
        return '<span class="who">%s%s%s%s</span>' % (
            self.mon_sprite(m, 24), '<a href="%s%s">%s</a>' % (up, href, name) if href and lands else name,
            "<small> %s</small>" % bw.pct(chance) if chance and chance < 1 else "",
            '<small class="who-land">%s</small>' % lands if lands else "")

    def enemy_card(self, m, anchor=True, note="", track=False):
        info = self.mon(m)
        ident = self.enemy_page[m].split("#")[1] if m in self.enemy_page else "e-" + slugify(info["name"])
        stats = ['<span><b>%s</b> HP</span>' % "{:,}".format(info["hp"]), '<span><b>%d</b> DEF</span>' % info["def"]]
        if info["xp"]:
            stats.append('<span><b>%s</b> XP</span>' % "{:,}".format(info["xp"]))
        hit = self.hit_words(info)
        fx = self.effect_chips(info)
        does = self.beh.describe(m)["line"]
        return ('<article class="foe"%s data-search="%s"><div class="foe-art">%s</div><div class="foe-text">'
                '<h3>%s%s</h3><p class="nums">%s</p>%s%s%s%s</div></article>' % (
                    ' id="%s"' % ident if anchor else "", esc(info["name"].lower()), self.mon_sprite(m, 48),
                    esc(info["name"]), self.track_button(info["name"]) if track else "", "".join(stats), '<p class="does">%s</p>' % esc(does) if does else "",
                    '<p class="hits">Hits for <b>%s</b></p>' % hit if hit else "",
                    '<p class="fx">%s</p>' % fx if fx else "", '<p class="foe-note">%s</p>' % note if note else ""))

    # --- items --------------------------------------------------------------------------------
    def item_sprite(self, oid, px=40):
        return self.sp.html(self.d.texture(oid), px, self.d.name(oid))

    def item_chip(self, oid, up="", chance=None):
        """An item as a small tile: its sprite and name, linked to its equipment page when it has one."""
        name = self.d.name(oid)
        inner = '%s<span class="loot-name">%s</span>%s' % (
            self.item_sprite(oid), esc(name), '<span class="loot-c">%s</span>' % bw.pct(chance) if chance else "")
        href = self.item_href.get(oid)
        edge = self.edge(oid)
        if href:
            return '<a class="loot" style="--edge:%s" href="%s%s">%s</a>' % (edge, up, href, inner)
        return '<span class="loot" style="--edge:%s">%s</span>' % (edge, inner)

    def edge(self, oid):
        for it in self.equip.by_slot.get(self.d.objects.get(oid, {}).get("slot"), []):
            if it["id"] == oid:
                return self.equip.edge(it)
        return "var(--line-hi)"

    # --- the equipment pages ------------------------------------------------------------------
    def kind_title(self, slot):
        """A kind's name; two slot types with one name (the Sorcerer's and the King's Scepters) are told
        apart by who uses them."""
        name = wiki_gear.plural(wd.SLOT_NAMES[slot])
        if list(wd.SLOT_NAMES.values()).count(wd.SLOT_NAMES[slot]) > 1:
            who = [c["name"] for c in self.equip.wearers.get(slot, [])]
            name += " (%s)" % (", ".join(who) or "type %d" % slot)
        return name

    def kind_file(self, slot):
        return slugify(self.kind_title(slot)) + ".html"

    def kinds(self):
        """[(category key, title, [slot])] of the kinds with items players can get."""
        out = []
        for cat, title, _, _ in wiki_gear.CATEGORIES:
            slots = [t for t in self.equip.kinds[cat] if any(it["group"] in SHOWN for it in self.equip.by_slot.get(t, []))]
            if slots:
                out.append((cat, title, slots))
        return out

    def shown(self, slot):
        order = [g for g, _, _ in EQUIP_GROUPS]
        lst = [it for it in self.equip.by_slot.get(slot, []) if it["group"] in SHOWN]
        return sorted(lst, key=lambda it: (order.index(it["group"]), it["tier"] if it["group"] == "tiered" else 0,
                                           it["doomed"], it["name"].lower()))

    def tiered(self, slot):
        """A kind's tiered items, lowest first, without the few that nothing gives (the Rain Bow, T18)."""
        return [it for it in self.shown(slot) if it["group"] == "tiered" and self.equip.sources(it)]

    def best(self, slot):
        tiered = self.tiered(slot)
        return max(tiered, key=lambda it: it["tier"]) if tiered else (self.shown(slot) or [None])[0]

    def item_row(self, it):
        g = self.equip
        tag = g.tag(it)
        nums = " <span class=\"sep\">/</span> ".join(g.numbers(it))
        src = g.sources(it)
        first = src[0][1] if src else ""
        first = re.sub(r"<[^>]+>", "", first)
        more = []
        fx = g.effects(it)
        if fx:
            more.append('<p><span class="lab">On use</span>%s</p>' % esc(fx[0].upper() + fx[1:]))
        # its powers, as the tooltip leads them: "On Use · Stormcall" and what it does
        tip = wiki_gear.tooltip_rows(it["el"])
        for trigger, when, what in tip["powers"]:
            more.append('<p><span class="lab">%s</span>%s</p>' % (esc(wiki_gear.power_head(trigger, when)), esc(what)))
        for line in tip["details"]:
            more.append('<p><span class="lab">Details</span>%s</p>' % esc(line))
        eq = g.on_equip(it)
        if eq:
            more.append('<p class="good"><span class="lab">On equip</span>%s</p>' % esc(eq))
        if it["desc"].strip():
            more.append('<p class="desc">%s</p>' % esc(it["desc"].strip()))
        if src:
            more.append('<dl>%s</dl>' % "".join("<div><dt>%s</dt><dd>%s</dd></div>" % r for r in src))
        calc = self.loot.link("item", it["id"])
        if calc:
            more.append('<p><a href="../%s">Your odds, and how many kills it takes</a></p>' % esc(calc))
        search = " ".join([it["name"], tag, re.sub(r"<[^>]+>", " ", " ".join(v for _, v in src))]).lower()
        return ('<details class="eq" id="%s" data-search="%s" style="--edge:%s"><summary>%s<span class="eq-name">%s</span>'
                '<span class="eq-tag">%s</span><span class="eq-nums">%s</span><span class="eq-from">%s</span></summary>'
                '<div class="eq-more">%s</div></details>' % (
                    it["anchor"], esc(search), g.edge(it), self.item_sprite(it["id"], 40), esc(it["name"]), esc(tag),
                    nums, esc(first[:90]), "".join(more) or '<p class="desc">Nothing more to say about this one.</p>'))

    def kind_page(self, slot, seq, i):
        kind = wd.SLOT_NAMES[slot]
        title = self.kind_title(slot)
        lst = self.shown(slot)
        wearers = [c["name"] for c in self.equip.wearers.get(slot, [])]
        who = "every class" if len(wearers) == len(self.class_pages) else listed(
            '<a href="../%s">%s</a>' % (self.class_pages[n], esc(n)) for n in wearers)
        parts = ['<p class="lede">%d %s you can get.%s Open one for its numbers and where it comes from.</p>' % (
            len(lst), esc(title.lower()), " Used by %s." % who if who else ""),
            '<div class="find"><input type="search" placeholder="Find a %s" data-filter=".eq" aria-label="Find an item">'
            '</div>' % esc(kind.lower())]
        used = set()
        for g, gtitle, blurb in EQUIP_GROUPS:
            its = [it for it in lst if it["group"] == g]
            if not its:
                continue
            ident = slugify(gtitle)
            used.add(ident)
            parts.append('<section class="eq-group"><h2 id="%s">%s <span class="count">%d</span></h2><p class="muted">%s</p>'
                         '<div class="eqs">%s</div></section>' % (ident, esc(gtitle), len(its), esc(blurb),
                                                                 "".join(self.item_row(it) for it in its)))
        path = "equipment/" + self.kind_file(slot)
        entries = [{"p": "Equipment", "h": title, "u": path, "t": "Every %s you can get." % kind.lower()}]
        for it in lst:
            entries.append({"p": title, "h": it["name"], "u": path + "#" + it["anchor"], "t": self.equip.item_text(it)})
        pager = []
        if i > 0:
            pager.append(("prev", self.kind_file(seq[i - 1]), self.kind_title(seq[i - 1])))
        if i + 1 < len(seq):
            pager.append(("next", self.kind_file(seq[i + 1]), self.kind_title(seq[i + 1])))
        best = self.best(slot)
        return {"url": path, "current": "equipment", "title": title, "blurb": "Every %s in the game you can find." % kind.lower(),
                "head": head_title("RotMG %s: stats and where they drop" % title.lower(), "RotMG %s and where they drop" % title.lower()),
                "summary": self.kind_summary(slot, title, lst, wearers),
                "body": "\n".join(parts), "pager": pager, "entries": entries,
                "art": self.item_sprite(best["id"], 64) if best else "", "crumb": ("Equipment", "../equipment.html")}

    def kind_summary(self, slot, title, lst, wearers):
        """A kind's description for search engines: how many, who uses them, some by name."""
        tiered = [it for it in lst if it["group"] == "tiered"]
        rare = [it["name"] for it in lst if it["group"] in ("legendary", "untiered")][:3]
        bits = ["All %d %s in Do Damage, a RotMG private server, with stats and where each drops." % (
            len(lst), title.split(" (")[0].lower())]
        if 0 < len(wearers) <= 4:
            bits.append("For the %s." % listed(wearers))
        if tiered:
            bits.append("Tiers %d to %d." % (tiered[0]["tier"], tiered[-1]["tier"]))
        for n in (3, 2, 1):
            if len(rare) >= n and len(" ".join(bits)) + len(", ".join(rare[:n])) < 140:
                bits.append("Also %s." % listed(rare[:n]))
                break
        return clip(" ".join(bits))

    # --- the class pages ----------------------------------------------------------------------
    CLASS_STATS = (("MaxHitPoints", "HP"), ("MaxMagicPoints", "MP"), ("Attack", "Attack"), ("Defense", "Defense"),
                   ("Speed", "Speed"), ("Dexterity", "Dexterity"), ("HpRegen", "Vitality"), ("MpRegen", "Wisdom"))

    def class_page(self, c, classes, i):
        """A class: its stats, what it wears, its ability by tier, its damage by tier, and the special gear for it."""
        name, up = c["name"], "../"
        kinds = [t for t in c["slots"][:4] if t in self.equip.by_slot and self.shown(t)]
        kind_link = lambda t: '<a href="%sequipment/%s">%s</a>' % (up, self.kind_file(t), esc(self.kind_title(t).split(" (")[0]))
        item_link = lambda it: '<a href="%s%s">%s</a>' % (up, self.item_href[it["id"]], esc(it["name"])) \
            if it["id"] in self.item_href else esc(it["name"])
        parts, desc = [], c["desc"].replace("\\n", "\n").split("\n")[0].strip()
        if len(desc) > 2:
            parts.append('<p class="lede">%s</p>' % esc(desc))
        parts.append('<h2 id="stats">Stats</h2><p>What a new %s has at level 1, and the most stat potions can take it to.</p>' % esc(name))
        parts.append(self.gen.balance.table([("Stat", 0), ("Start", 1), ("Highest", 1)], [
            '<tr><td>%s</td><td class="n">%d</td><td class="n">%d</td></tr>' % (words, *c["stats"][tag])
            for tag, words in self.CLASS_STATS if tag in c["stats"]]))
        rows = []
        for t in kinds:
            tiered = self.tiered(t)
            start = next((it for it in self.equip.by_slot[t] if it["id"] in c["start"]), None)
            rows.append('<tr><td>%s</td><td class="n">%d</td><td>%s</td><td>%s</td></tr>' % (
                kind_link(t), len(self.shown(t)), item_link(start) if start else "&ndash;",
                "%s (T%d)" % (item_link(tiered[-1]), tiered[-1]["tier"]) if tiered else "&ndash;"))
        parts.append('<h2 id="gear">What it wears</h2>' + self.gen.balance.table(
            [("Kind", 0), ("Items", 1), ("Starts with", 0), ("Highest tier", 0)], rows))
        ability = self.tiered(c["slots"][1]) if len(c["slots"]) > 1 else []
        rows = []
        for it in ability:
            fx, powers = self.equip.effects(it), wiki_gear.tooltip_rows(it["el"])["powers"]
            what = fx[:1].upper() + fx[1:] if fx else " ".join(p[2] for p in powers)
            rows.append('<tr><td class="t">T%d</td><td>%s</td><td class="wide">%s</td></tr>' % (it["tier"], item_link(it), esc(what)))
        if rows:
            parts.append('<h2 id="ability">Its ability, tier by tier</h2>' + self.gen.balance.table(
                [("Tier", 0), (esc(c["ability"]), 0), ("On use", 0)], rows))
        by_tier = self.gen.balance.tier_dps(c)
        if by_tier:
            parts.append('<h2 id="damage">Damage a second (DPS)</h2><p>At its highest Attack and Dexterity, wearing armor of the '
                         'same tier, against a monster with 50 defense and with every shot hitting. Abilities, rings and pets '
                         'aren\'t counted. <a href="%sclasses.html#damage-a-second">Every class side by side</a>, or '
                         '<a href="%sdps-calculator.html#class=%s">try your own gear in the DPS calculator</a>.</p>' % (up, up, slugify(name)))
            parts.append(self.gen.balance.table([("Tier", 0), ("Weapon", 0), ("Armor", 0), ("DPS", 1)], [
                '<tr><td class="t">T%d</td><td>%s</td><td>%s</td><td class="n">%d</td></tr>' % (
                    t, item_link(it), item_link(arm) if arm else "&ndash;", round(v)) for t, (it, arm, v) in by_tier.items()]))
        special = []
        for t in kinds[:3]:
            its = [it for it in self.shown(t) if it["group"] != "tiered"]
            if its:
                special.append('<h3>%s</h3><div class="loots">%s</div>' % (
                    kind_link(t), "".join(self.item_chip(it["id"], up) for it in its)))
        if special:
            parts.append('<h2 id="special-gear">Special gear for the %s</h2><p>Untiered items, set pieces and the rest it can '
                         'use, besides rings. Click one for its numbers and where it comes from.</p>%s' % (esc(name), "".join(special)))
        parts.append('<h2 id="other-classes">Other classes</h2><div class="picks">%s</div>' % "".join(
            '<a class="pick" href="%s">%s<span>%s</span></a>' % (
                up + self.class_pages[o["name"]], self.sp.html(self.d.texture(o["id"]), 48, ""), esc(o["name"]))
            for o in classes if o is not c))
        path = self.class_pages[name]
        gear = [wiki_gear.plural(k).lower() for k in (c["weapon"], c["ability"], c["armor"]) if k]
        pager = []
        if i > 0:
            pager.append(("prev", up + self.class_pages[classes[i - 1]["name"]], classes[i - 1]["name"]))
        if i + 1 < len(classes):
            pager.append(("next", up + self.class_pages[classes[i + 1]["name"]], classes[i + 1]["name"]))
        best = max(by_tier.items())[1][2] if by_tier else 0
        return {"url": path, "current": "classes", "title": name, "blurb": "Uses %s." % listed(gear),
                "head": head_title("RotMG %s class: stats, gear and DPS" % name, "RotMG %s: stats, gear and DPS" % name),
                "summary": "The %s in Do Damage, a RotMG private server: highest stats, ability tiers, DPS%s and gear, with %s." % (
                    name, " (up to {:,})".format(round(best)) if best else "", listed(gear)),
                "body": "\n".join(parts), "pager": pager, "art": self.sp.html(self.d.texture(c["id"]), 64, name),
                "crumb": ("Classes", "../classes.html"),
                "entries": [{"p": "Classes", "h": name, "u": path, "t": "Uses %s. %s" % (listed(gear), desc)}]}

    # --- the dungeon pages --------------------------------------------------------------------
    def tier_line(self, drops):
        tiers = {}
        for kind, what, _ in drops:
            if kind == "tier":
                tiers.setdefault(what[0], []).append(what[1])
        words = {"Weapon": "weapons", "Ability": "abilities", "Armor": "armor", "Ring": "rings"}
        bits = []
        for k in ("Weapon", "Ability", "Armor", "Ring"):
            if k in tiers:
                lo, hi = min(tiers[k]), max(tiers[k])
                bits.append("%s T%d%s" % (words[k], lo, "" if lo == hi else "&ndash;%d" % hi))
        return ", ".join(bits)

    def fight(self, m, most=8):
        """A monster's fight, phase by phase: an ordered list, or "" when its behaviour says nothing."""
        r = self.beh.describe(m)
        if not r["phases"]:
            return ""
        items = []
        for ph in r["phases"][:most]:
            pats = []
            for name, atks in ph["patterns"][:8]:
                words = "; ".join(self.beh.attack_words(atks, 4))
                pats.append('<li>%s%s</li>' % ('<b>%s</b>' % esc(name) if name else "", esc(words[:1].upper() + words[1:])))
            items.append('<li class="ph"><p class="ph-when">%s%s</p>%s%s</li>' % (
                esc(ph["title"]), ' <span class="ph-cue">%s</span>' % esc(ph["cue"]) if ph["cue"] else "",
                '<p>%s</p>' % esc(ph["text"]) if ph["text"] else "",
                '<ul class="pats">%s</ul>' % "".join(pats) if pats else ""))
        return '<ol class="phases">%s</ol>' % "".join(items)

    def route(self, x, boss, shown):
        """The way through a dungeon's map: what stands where, from the entrance to the boss and past him."""
        w = self.d.worlds.get(x["id"])
        r = wb.walk(self.d, w) if w else None
        if not r:
            return ""
        # what players fight: not a switch, a generator or something known only by its code name
        spots = {m: v for m, v in r["spots"].items() if m == boss or (
            m in shown and self.beh.shown(m) and not CODE_NAME.match(self.mon(m)["name"]) and not PROP.search(m))}
        if not spots:
            return ""
        bd = min(spots[boss]) if boss in spots else None
        if bd and bd >= 24:
            marks = [("Near the entrance", 0, bd / 3.0), ("Halfway in", bd / 3.0, bd * 2 / 3.0),
                     ("Before the boss", bd * 2 / 3.0, bd - 2), ("Off the way to the boss", bd + 6, 1e9)]
        else:
            far = max(max(v) for v in spots.values()) or 1
            marks = [("Near the entrance", 0, far / 3.0), ("Halfway in", far / 3.0, far * 2 / 3.0),
                     ("Deep inside", far * 2 / 3.0, 1e9)]
        steps, used = [], set()
        for title, lo, hi in marks:
            here = []
            for m, v in sorted(spots.items(), key=lambda kv: min(kv[1])):
                if m == boss:
                    continue
                n = sum(1 for s in v if lo <= s < hi)
                name = self.mon(m)["name"]
                # each kind where you first meet it, with how many there are in all
                if n and name not in used:
                    used.add(name)
                    here.append((sum(1 for s in v if s >= lo), m))
            if not here:
                continue
            here.sort(key=lambda t: (-t[0], self.mon(t[1])["name"]))
            chips = "".join('<span class="who%s">%s%s<small>%s</small></span>' % (
                " mini" if self.d.objects.get(m, {}).get("quest") else "", self.mon_sprite(m, 24),
                esc(self.mon(m)["name"]), " &times;%d" % n if n > 1 else "") for n, m in here[:8])
            more = len(here) - 8
            steps.append('<li><p class="route-when">%s</p><div class="whos">%s</div>%s</li>' % (
                esc(title), chips, '<p class="muted">and %d more kinds.</p>' % more if more > 0 else ""))
        if bd is not None:
            first = self.beh.describe(boss)["phases"]
            wake = first[0]["title"] if first and first[0]["title"].startswith("It wakes") else ""
            steps.insert(len([1 for t, lo, hi in marks[:3] if any(lo <= s < hi for v in spots.values() for s in v)]) if bd >= 24 else len(steps),
                         '<li class="route-boss"><p class="route-when">The boss</p><div class="whos"><span class="who">%s%s</span></div>'
                         '<p class="muted">About %d steps from the entrance.%s</p></li>' % (
                             self.mon_sprite(boss, 32), esc(self.mon(boss)["name"]), bd, " " + esc(wake) + "." if wake else ""))
        if len(steps) < 2:
            return ""
        return ('<ol class="route">%s</ol><p class="muted">Each kind is listed where you first meet it, with how many '
                'the map holds from there on.</p>' % "".join(steps))

    def dungeon_page(self, x, by_id):
        d, gen = self.d, self.gen
        boss = x["boss"]
        info = self.mon(boss)
        lvl = x["level"]
        diff = DIFFICULTY[lvl - 1] if lvl else ""
        up = "../"
        # the head: the boss large, the numbers that matter
        stats = [("Boss HP", "{:,}".format(x["hp"])), ("Defense", str(info["def"]))]
        if info["xp"]:
            stats.append(("Boss XP", "{:,}".format(info["xp"])))
        hit = self.hit_words(info)
        if hit:
            stats.append(("Hits for", hit))
        head = ('<div class="dg-hero"><div class="stage">%s</div><div class="dg-facts"><p class="diff" style="--d:%d">'
                '%s%s</p><dl class="stats">%s</dl>'
                '<p class="boss-name">The boss: <b>%s</b></p></div></div>' % (
                    self.mon_sprite(boss, 160), lvl, meter(lvl), esc(diff),
                    "".join('<div><dt>%s</dt><dd>%s</dd></div>' % (a, b) for a, b in stats), esc(info["name"])))
        parts = [head]
        # how to get in
        rows = []
        srcs = bw.unique(x["sources"], d)
        if srcs:
            # those of the realm first: they're who you can go and look for
            srcs.sort(key=lambda s: not self.lands.lands_of(s[0]))
            chips = [self.source_chip(m, c, up) for m, c in srcs]
            rows.append(("Dropped by", '<div class="whos">%s</div>%s' % (
                "".join(chips[:8]), '<details class="more"><summary>and %d more</summary><div class="whos">%s</div></details>' % (
                    len(chips) - 8, "".join(chips[8:])) if len(chips) > 8 else "")))
        for k, kd, price, shop, gold in x["keys"]:
            bits = []
            if gold:
                bits.append("Nexus Bazaar, %d gold" % gold)
            if price:
                bits.append("Nexus Bazaar, %d fame" % price[0])
            elif shop:
                bits.append("<code>/shop keys</code>, %d fame" % shop)
            if kd:
                bits.append("drops from " + ", ".join(esc(bw.who(d, m)) for m, _ in bw.unique(kd, d)[:3]))
            rows.append(("Key", '<span class="who">%s%s</span> <span class="muted">%s</span>' % (
                self.item_sprite(k, 24), esc(d.name(k)), "; ".join(bits))))
        for s in x["special"]:
            rows.append(("Opens", esc(s)))
        for item, areas, bosses in x["unlock"]:
            rows.append(("Opens", "Beat %s, then use %s beside the locked portal it leaves." % (
                " or ".join(esc(bw.who(d, b)) for b in bosses) or "the boss before it",
                '<span class="who">%s%s</span>' % (self.item_sprite(item, 24), esc(d.name(item))))))
        if x["bot"]:
            rows.append(("Nexus", "The Support Bot opens one now and then."))
        if any(self.lands.lands_of(m) for m, _ in srcs) or x["id"] == "The Machine":
            rows.append(("Find it", "%s <p class=\"muted\">In the realm, the Track button by the map (or <kbd>T</kbd>) shows you the way to "
                         "whoever drops it. Or paste this in the chat.</p>" % self.track_button(x["name"], long=True)))
        if rows:
            parts.append('<h2 id="getting-in">Getting in</h2><dl class="rows">%s</dl>' % "".join(
                '<div><dt>%s</dt><dd>%s</dd></div>' % r for r in rows))
        others = [b for b in gen.bosses_of(x["id"]) if b != boss and d.objects.get(b, {}).get("enemy")
                  and 0 < d.boss_health(b) < 500000 and self.sp.tile(d.texture(b)) and not bw.BOSS_PROPS.search(b)]
        foes = [m for m in self.enemies(x["id"], boss) if m not in others]
        # the way through
        way = self.route(x, boss, set(foes) | set(others))
        if way:
            parts.append('<h2 id="how-it-goes">How it goes</h2><p class="muted">What you meet on the way, measured '
                         'along the floor from where you arrive.</p>%s' % way)
        # the boss
        beh = self.beh.describe(boss)
        boss_bits = []
        if beh["taunt"]:
            boss_bits.append('<blockquote class="taunt">&ldquo;%s&rdquo;</blockquote>' % esc(beh["taunt"]))
        fight = self.fight(boss)
        if fight:
            boss_bits.append(fight)
        if x["id"] in bw.DUNGEON_FIGHT_NOTES:
            boss_bits.append('<p class="note">%s</p>' % esc(bw.DUNGEON_FIGHT_NOTES[x["id"]]))
        fx = self.effect_chips(info)
        if fx:
            boss_bits.append('<p class="fx"><span class="muted">Its shots can leave you:</span> %s</p>' % fx)
        if boss_bits:
            parts.append('<h2 id="the-boss">%s</h2>' % esc(info["name"]))
            parts.extend(boss_bits)
        if others:
            minis = []
            for b in others[:6]:
                minis.append('<section class="mb">%s%s</section>' % (self.enemy_card(b), self.fight(b, 5)))
            parts.append('<h2 id="other-bosses">Other bosses here</h2>%s' % "".join(minis))
        if foes:
            parts.append('<h2 id="enemies">Enemies <span class="count">%d</span></h2><div class="foes">%s</div>' % (
                len(foes), "".join(self.enemy_card(m) for m in foes)))
        # the loot
        drops = d.drops(boss)
        items, seen = [], set()
        for kind, oid, c in sorted([r for r in drops if r[0] == "item"], key=lambda r: -(r[2] or 0)):
            if oid not in seen and oid in d.objects:
                seen.add(oid)
                items.append((oid, c))
        loot = []
        if items:
            loot.append('<div class="loots">%s</div>' % "".join(self.item_chip(i, up, c) for i, c in items))
        tl = self.tier_line(drops)
        if tl:
            loot.append('<p class="muted">Plus tiered gear: %s.</p>' % tl)
        portals = [(p, c) for k, p, c in drops if k == "portal" and p != "Realm Portal"]
        for p, c in portals:
            target = next((w for w, ps in gen.portals.items() if p in ps), None)
            name = d.name(p).replace(" Portal", "")
            link = by_id.get(target)
            if link:
                name = '<a href="%s">%s</a>' % (link.split("/")[-1], esc(name))
            else:
                name = esc(name)
            loot.append('<p class="next-portal">Leaves a portal to %s%s.</p>' % (name, " (%s)" % bw.pct(c) if c and c < 1 else ""))
        if loot:
            calc = self.loot.link("from", boss)
            parts.append('<h2 id="loot">Loot</h2><p class="muted">What %s drops. The chances are for each player who did enough damage%s</p>%s'
                         % (esc(info["name"]), ', before boosts: <a href="%s%s">work out your own</a>.' % (up, esc(calc)) if calc else ".", "".join(loot)))
        raised = self.raised_loot(x, up)
        if raised:
            parts.append(raised)
        pets = self.pets.of_dungeon(x["id"])
        if pets:
            parts.append('<h2 id="pets">Pets <span class="count">%d</span></h2><p class="muted">The <a href="%spets.html">pets</a> '
                         'that drop here, and how often: for each player who did enough damage, before boosts.</p>'
                         '<div class="pets">%s</div>' % (len(pets), up, "".join(
                             '<div class="pet">%s<span><b><a href="%spets.html#%s">%s</a></b>%s</span></div>' % (
                                 self.pet_sprite(p), up, self.pet_anchor(p), esc(p["name"]), self.pets.lines(rows)) for p, rows in pets)))
        # the regular and Elder versions
        twin = ("Elder " + x["id"]) if ("Elder " + x["id"]) in by_id else x["id"][len("Elder "):] if x["id"].startswith("Elder ") else None
        if twin and twin in by_id:
            parts.append('<p class="twin">%s <a href="%s">%s</a></p>' % (
                "There's a harder version:" if not x["id"].startswith("Elder") else "The regular version:",
                by_id[twin].split("/")[-1], esc(d.worlds[twin]["name"])))
        path = by_id[x["id"]]
        entries = [{"p": "Dungeons", "h": x["name"], "u": path,
                    "t": "Boss: %s, %s health. %s" % (info["name"], "{:,}".format(x["hp"]), diff)}]
        entries.append({"p": x["name"], "h": info["name"], "u": path + "#the-boss",
                        "t": "The boss of %s. %s" % (x["name"], beh["line"])})
        for m in foes:
            entries.append({"p": x["name"], "h": self.mon(m)["name"], "u": path + "#e-" + slugify(self.mon(m)["name"]),
                            "t": "An enemy in %s: %s health." % (x["name"], "{:,}".format(self.mon(m)["hp"]))})
        return {"url": path, "current": "dungeons", "title": x["name"],
                "blurb": "%s dungeon. Boss: %s." % (diff or "A", info["name"]),
                "head": head_title("%s RotMG guide: %s and loot" % (x["name"], info["name"]),
                                   "%s RotMG guide: boss and loot" % x["name"], "%s: RotMG guide" % x["name"]),
                "summary": self.dungeon_summary(x, info, [d.name(oid) for oid, _ in reversed(items)]),
                "body": "\n".join(parts), "pager": [], "entries": entries, "art": "", "crumb": ("Dungeons", "../dungeons.html")}

    def raised_bosses(self, x):
        """The bosses of this dungeon's page a Necromantic Relic raises: resurrection.json names the
        dungeon as players see it, and its page's own boss may fight in a room of another name (Esben)."""
        return [b for b in self.d.resurrection()["bosses"]
                if b.get("item") in self.d.objects and (b["dungeon"] in (x["id"], x["name"]) or b["boss"] == x["boss"])]

    def raised_loot(self, x, up):
        """What each boss of an Elder dungeon drops of its own once it's raised."""
        bosses = self.raised_bosses(x)
        if not bosses:
            return ""
        tiles = [self.item_chip(b["item"], up, dict(map(tuple, b["loot"])).get(b["item"])).replace(
            '<span class="loot-name">', '<span class="loot-name"><small>%s</small>' % esc(b["name"])) for b in bosses]
        return ('<h3 id="raised">Raised with a Necromantic Relic</h3><p class="muted">Use a relic beside a boss\'s remains '
                'to <a href="%sendgame.html#raising-an-elder-boss">raise it again, Empowered</a>: a much harder fight, with '
                'its loot at better chances and an item of its own.</p><div class="loots ri">%s</div>' % (up, "".join(tiles)))

    @staticmethod
    def dungeon_summary(x, info, rare):
        """A dungeon's description for search engines, with as many of its rarest drops as fit."""
        text = "%s in Do Damage, a RotMG private server: how to get in and beat %s (%s HP)" % (
            x["name"], info["name"], "{:,}".format(x["hp"]))
        options = ["%s, and its loot: %s." % (text, listed(rare[:n])) for n in (3, 2, 1) if len(rare) >= n]
        return next((t for t in options + [text + ", its enemies and its loot."] if len(t) <= 158), clip(text + "."))

    def dungeon_list(self):
        return [x for x in self.gen.dungeons() if x["id"] in self.dungeon_pages]

    # --- generated sections ({{gen:name}}) ------------------------------------------------------
    def gen_home_tiles(self, used):
        art = {"getting-started": ("player", "Wizard"), "how-to-play": ("item", "Potion of Attack"),
               "dungeons": ("mon", "Dreadstump the Pirate King"), "bosses": ("mon", "Oryx the Mad God 1"),
               "enemies": ("mon", "Medusa"), "equipment": ("item", self.best(1)["id"] if self.best(1) else ""),
               "dps-calculator": ("item", "Dirk of Cronus"), "loot-calculator": ("item", "Loot Bag 6"),
               "nexus": ("npc", "Divine Forge"), "endgame": ("mon", "Oryx the Ascended God")}
        tiles = []
        for slug, title, why in HOME_TILES:
            kind, oid = art[slug]
            tiles.append('<a class="tile" href="%s.html"><span class="tile-art">%s</span><span class="tile-text"><b>%s</b>'
                         '<span>%s</span></span></a>' % (slug, self.sp.html(self.d.texture(oid), 64, ""), esc(title), esc(why)))
        return '<div class="tiles">%s</div>' % "".join(tiles)

    def gen_classes(self, used):
        cards = []
        for c in self.d.classes():
            ident = "c-" + slugify(c["name"])
            used.add(ident)
            gear = []
            for t in c["slots"][:4]:
                b = self.best(t) if t in self.equip.by_slot else None
                if b:
                    gear.append('<a href="equipment/%s" title="%s">%s</a>' % (
                        self.kind_file(t), esc(self.kind_title(t)), self.item_sprite(b["id"], 32)))
            maxes = []
            for tag, short in (("MaxHitPoints", "HP"), ("MaxMagicPoints", "MP"), ("Attack", "ATT"), ("Defense", "DEF"),
                               ("Speed", "SPD"), ("Dexterity", "DEX"), ("HpRegen", "VIT"), ("MpRegen", "WIS")):
                if tag in c["stats"]:
                    maxes.append('<span><small>%s</small>%d</span>' % (short, c["stats"][tag][1]))
            desc = c["desc"].split("\n")[0].strip()
            cards.append('<article class="cls" id="%s" data-search="%s"><div class="cls-art">%s</div><div class="cls-text">'
                         '<h3><a href="%s">%s</a></h3><p class="cls-kit">%s</p><p class="muted">%s</p></div><div class="cls-gear">%s</div>'
                         '<div class="cls-max">%s</div></article>' % (
                             ident, esc(c["name"].lower()), self.sp.html(self.d.texture(c["id"]), 64, c["name"]),
                             self.class_pages[c["name"]], esc(c["name"]), esc(" / ".join(x for x in (c["weapon"], c["ability"], c["armor"]) if x)),
                             esc(desc if len(desc) > 2 else ""), "".join(gear), "".join(maxes)))
        return '<div class="clss">%s</div>' % "".join(cards)

    def gen_class_picker(self, used):
        picks = ["Wizard", "Priest", "Knight", "Warrior", "Archer", "Huntress"]
        by = {c["name"]: c for c in self.d.classes()}
        out = []
        for n in picks:
            if n in by:
                out.append('<a class="pick" href="%s">%s<span>%s</span></a>' % (
                    self.class_pages[n], self.sp.html(self.d.texture(by[n]["id"]), 48, n), esc(n)))
        return '<div class="picks">%s</div>' % "".join(out)

    def gen_potions(self, used):
        out = []
        for p in STAT_POTIONS:
            if p in self.d.objects:
                out.append('<div class="pot">%s<span><b>%s</b><small>%s</small></span></div>' % (
                    self.item_sprite(p, 40), esc(self.d.name(p).replace("Potion of ", "")), esc(POTION_WORDS[p])))
        return '<div class="pots">%s</div>' % "".join(out)

    def gen_bags(self, used):
        out = []
        for i, b in enumerate(BAG_ORDER):
            oid = "Loot Bag %d" % b
            if oid in self.d.objects:
                out.append('<span class="bag">%s</span>' % self.sp.html(self.d.texture(oid), 40, ""))
        return ('<div class="bags"><span class="bags-end">Common</span>%s<span class="bags-end">Rare</span></div>'
                % "".join(out))

    def gen_tiers(self, used):
        """One weapon's tiers side by side: how gear climbs."""
        swords = [it for it in self.shown(1) if it["group"] == "tiered"]
        out = []
        for it in swords:
            out.append('<a class="tier" href="%s" title="%s">%s<small>T%d</small></a>' % (
                self.item_href[it["id"]], esc(it["name"]), self.item_sprite(it["id"], 32), it["tier"]))
        return '<div class="tier-strip">%s</div>' % "".join(out)

    def gen_dungeons(self, used):
        parts = ['<div class="find"><input type="search" placeholder="Find a dungeon, boss or key" data-filter=".dgt" '
                 'aria-label="Find a dungeon"></div>']
        ds = self.dungeon_list()
        for key, title, blurb in GROUPS:
            group = [x for x in ds if x["group"] == key]
            if key == "oryx":
                group.sort(key=lambda x: bw.ORYX_CHAIN.index(x["id"]))
            if not group:
                continue
            ident = slugify(title)
            used.add(ident)
            cards = []
            for x in group:
                info = self.mon(x["boss"])
                search = " ".join([x["name"], info["name"]] + [self.d.name(k) for k, *_ in x["keys"]]).lower()
                cards.append('<a class="dgt" href="%s" data-search="%s"><span class="dgt-art">%s</span><span class="dgt-text">'
                              '<b>%s</b><span>%s</span></span><span class="diff small" style="--d:%d" title="%s">%s</span></a>' % (
                                  self.dungeon_pages[x["id"]], esc(search), self.mon_sprite(x["boss"], 48), esc(x["name"]),
                                  esc(info["name"]), x["level"], esc(DIFFICULTY[x["level"] - 1] if x["level"] else ""),
                                  meter(x["level"])))
            parts.append('<section class="dg-group"><h2 id="%s">%s <span class="count">%d</span></h2><p class="muted">%s</p>'
                         '<div class="dgts">%s</div></section>' % (ident, esc(title), len(group), esc(blurb), "".join(cards)))
        return "\n".join(parts)

    def gen_bosses(self, used):
        ds = sorted(self.dungeon_list(), key=lambda x: (x["hp"], x["name"]))
        parts = ['<div class="find"><input type="search" placeholder="Find a boss" data-filter=".bs" aria-label="Find a boss"></div>']
        for lvl, word in enumerate(DIFFICULTY, 1):
            group = [x for x in ds if x["level"] == lvl]
            if not group:
                continue
            ident = slugify(word)
            used.add(ident)
            cards = []
            for x in group:
                info = self.mon(x["boss"])
                cards.append('<a class="bs" href="%s" data-search="%s"><span class="bs-art">%s</span><b>%s</b>'
                             '<span class="bs-where">%s</span><span class="bs-nums"><span>%s HP</span><span>%d DEF</span></span></a>' % (
                                 self.dungeon_pages[x["id"]], esc((info["name"] + " " + x["name"]).lower()),
                                 self.mon_sprite(x["boss"], 80), esc(info["name"]), esc(x["name"]),
                                 "{:,}".format(x["hp"]), info["def"]))
            parts.append('<section><h2 id="%s">%s <span class="count">%d</span></h2><div class="bss">%s</div></section>' % (
                ident, esc(word), len(group), "".join(cards)))
        return "\n".join(parts)

    def gen_realm(self, used):
        zones = wd.realm()["zones"]
        parts = []
        for title, blurb, keys in REALM_BANDS:
            ms = []
            for k in keys:
                for m in zones.get(k, []):
                    if m in self.d.objects and m not in ms and self.sp.tile(self.d.texture(m)):
                        ms.append(m)
            if not ms:
                continue
            ident = slugify(title)
            used.add(ident)
            notes = {}
            for m in ms:
                portals = [self.d.name(p).replace(" Portal", "") for k2, p, c in self.d.drops(m) if k2 == "portal"]
                if portals:
                    notes[m] = "Drops a portal to " + bw.joined(sorted(set(portals))[:3])
            parts.append('<section class="band"><h2 id="%s">%s</h2><p class="muted">%s</p><div class="foes">%s</div></section>' % (
                ident, esc(title), esc(blurb), "".join(self.enemy_card(m, note=esc(notes.get(m, "")), track=True) for m in ms)))
            for m in ms:
                info = self.mon(m)
                self.index.append({"p": "Enemies", "h": info["name"], "u": "enemies.html#e-" + slugify(info["name"]),
                                   "t": "%s: %s health. %s" % (title, "{:,}".format(info["hp"]), notes.get(m, ""))})
        return "\n".join(parts)

    def gen_events(self, used):
        """The realm events, from Realm 2's lands (Realm2Themes.cs): the event, its land, its monsters."""
        src = wd._read(os.path.join(wd.SRC, "WorldServer", "core", "worlds", "realm2", "Realm2Themes.cs"))
        cards = []
        for m in re.finditer(r'Key = "(\w+)", Name = "([^"]+)", Event = "([^"]+)"(.*?)Quests = new\[\] \{([^}]*)\}', src, re.S):
            name, event, rest, quests = m.group(2), m.group(3), m.group(4), m.group(5)
            if event not in self.d.objects:
                continue
            mobs = re.findall(r'\("([^"]+)",', re.search(r'Mobs = new\[\] \{([^}]*)\}', rest).group(1)) if "Mobs" in rest else []
            crew = [x for x in re.findall(r'"([^"]+)"', quests) + mobs if x in self.d.objects]
            info = self.mon(event)
            ident = "e-" + slugify(info["name"])
            used.add(ident)
            crew_html = "".join('<span title="%s">%s</span>' % (esc(bw.who(self.d, c)), self.mon_sprite(c, 32)) for c in crew[:7])
            cards.append('<article class="ev" id="%s" data-search="%s"><div class="ev-art">%s</div><div class="ev-text"><h3>%s</h3>'
                         '<p class="muted">Comes to %s. %s</p>%s<div class="crew">%s</div></div></article>' % (
                             ident, esc((info["name"] + " " + name).lower()), self.mon_sprite(event, 72), esc(info["name"]),
                             self.land_links(event), self.track_button(info["name"]),
                             # an event whose health is in its parts (the Pentaract's towers) shows none
                             '<p class="nums"><span><b>%s</b> HP</span><span><b>%d</b> DEF</span></p>' % (
                                 "{:,}".format(info["hp"]), info["def"]) if info["hp"] > 1 else "", crew_html))
            self.index.append({"p": "Enemies", "h": info["name"], "u": "enemies.html#" + ident,
                               "t": "A realm event. It comes to %s." % name})
        return '<div class="evs">%s</div>' % "".join(cards)

    def gen_lands(self, used):
        """The realm's lands (wiki_lands.py): each with its event, who lives in it and the dungeons that open there."""
        parts = ['<div class="find"><input type="search" placeholder="Find a land, monster or dungeon" data-filter=".land" '
                 'aria-label="Find a land"></div>']
        for land in self.lands.lands:
            ident = slugify(land["title"])
            used.add(ident)
            chip = lambda m: self.who_link(m)
            rows, names = [], [land["title"]]
            if land["event"]:
                rows.append(("Its event", '<div class="whos">%s</div>' % chip(land["event"])))
            if land["quests"]:
                rows.append(("Its quests", '<div class="whos">%s</div>' % "".join(map(chip, land["quests"]))))
            # those with a card on the Enemies page, then cards for the rest
            there = [m for m in land["mobs"] + land["camps"] if self.enemy_page[m].startswith("enemies")]
            for title, kind in (("Lives here", "mobs"), ("Camps", "camps")):
                ms = [m for m in land[kind] if m in there]
                if ms:
                    rows.append((title, '<div class="whos">%s</div>' % "".join(map(chip, ms))))
            opens = self.lands.dungeons_in(land)
            if opens:
                rows.append(("Dungeons", '<div class="whos">%s</div>' % "".join(
                    '<span class="who">%s<a href="%s">%s</a><small> %s</small></span>' % (
                        self.mon_sprite(x["boss"], 24), self.dungeon_pages[x["id"]], esc(x["name"]),
                        esc(bw.joined(["%s%s" % (bw.who(self.d, m), " " + bw.pct(c) if c and c < 1 else "") for m, c in here[:3]]
                                      + (["%d more" % (len(here) - 3)] if len(here) > 3 else []))))
                    for x, here in opens)))
            rows.append(("Find it", self.track_button(land["title"], long=True)))
            cards = [m for m in dict.fromkeys(land["mobs"] + land["rare"]) if m not in there]
            for m in dict.fromkeys(([land["event"]] if land["event"] else []) + land["quests"] + there + cards):
                names.append(self.mon(m)["name"])
            names += [x["name"] for x, _ in opens]
            blurb = land["blurb"] or "One of the realm's lands, there from the start. Its event comes to the middle of it."
            parts.append('<section class="band land" data-search="%s"><h2 id="%s">%s</h2><p class="muted">%s</p><dl class="rows">%s</dl>%s</section>' % (
                esc(" ".join(names).lower()), ident, esc(land["title"]), esc(blurb),
                "".join("<div><dt>%s</dt><dd>%s</dd></div>" % r for r in rows),
                '<div class="foes">%s</div>' % "".join(
                    self.enemy_card(m, note="Comes now and then." if m in land["rare"] else "", track=True) for m in cards) if cards else ""))
            for m in cards:
                info = self.mon(m)
                self.index.append({"p": "Lands", "h": info["name"], "u": self.enemy_page[m], "t": "Lives in %s: %s health." % (
                    land["name"], "{:,}".format(info["hp"]))})
        return "\n".join(parts)

    def who_link(self, m):
        return '<a class="who" href="%s">%s%s</a>' % (self.enemy_page[m], self.mon_sprite(m, 24), esc(bw.who(self.d, m)))

    # each camp's fight in a line: the one thing to work out
    CAMP_NOTES = {
        "marshal": "His soldiers march round him and take the shots meant for him, then level their muskets and fire on his word. At half health a second file comes and he draws his sabre to charge.",
        "magistrate": "Hops about behind walls of shots: find the gap in each. His gavel falls on whoever stands still, and from half health he leaves doubles of himself behind.",
        "prophet": "Rings of light and dark, one after the other. The Orb of Dawn mends him, so kill it first; the Orb of Dusk blinds those near it. He calls both back at half health and the stars start to fall.",
        "tavern": "The piano plays untouched until its drinkers are down, then faster as it goes.",
        "wolves": "The alpha circles and pounces, and howls for four more wolves at 60% health.",
        "merchant": "He's shielded while his tiger, basilisk and unicorn live. He lets them out one at a time.",
        "sword": "It never moves. Keep off the marked ground: swords fall there, more of them as it weakens.",
        "rebels": "The commander is armored until half health or until his crew is down. His engineer mends him.",
        "brood": "Break its eggs first: it can't be hurt while one is left. A goliath hatches at 45% health.",
        "smith": "He forges a sword, an axe and a spear, and is shielded while each still flies.",
        "dragon": "It sleeps until you come close. Breaking its treasure pays well, and drives it mad.",
    }

    # each land's quests, the same way
    LAIR_NOTES = {
        "R2 Tesseract": "Its marks fall on the corners of a square, and the square turns: stand between them. At half health it folds in and can't be hurt for five seconds.",
        "R2 Hypercube Warden": "Sends out walls with a gap, the gap changing sides, then charges after them.",
        "R2 Eye of the Pentagram": "Draws its star on the ground: stand between the points. While it's shut it can't be hurt.",
        "R2 Elder Watcher": "Its gaze sweeps one way, then back. Move against the sweep.",
        "R2 Sentry Captain": "At half health he calls four sentries and is shielded until they fall.",
        "R2 Forgotten Warlord": "He swings his flail in a circle, then brings it down where you stand, three times.",
        "R2 Shellback Champion": "The tide comes in as rings of marks, from the outside to the middle. Its shell cracks at 40% health.",
        "R2 Ancient Snapper": "Armored while it sits like a rock. It snaps straight at you after.",
        "R2 Phantom Quartermaster": "Kegs land on the marks; his cannons fire walls of shots along the shore and across it.",
        "R2 Abyssal Kraken": "Lays six arms along the ground and turns them. Its ink darkens your sight close by.",
        "R2 Tomb Sentinel": "At noon he's armored and the sun strikes where you stand. Keep walking.",
        "R2 Sand Scourge": "Digs in, follows you untouchable, and bursts up in the great circle it marks.",
        "R2 Shrine Keeper": "His fires spread in three rings, one after another: step in behind each.",
        "R2 Marrow Fiend": "At half health it stops to feed and heal, with its armor broken. Hit it hard then.",
        "R2 Oni Warlord": "He counts: two swings, and the third shakes the ground where you stand.",
        "R2 Jade Golem": "Slow, but the ground jumps in three rings, and stone flies in pairs of lanes.",
        "R2 Wyrm Matriarch": "Lands to breathe fire across you, left then right, and calls her drakelings.",
        "R2 Elder Drake": "Four cracks of fire run out from him. Stand between them; they turn each time.",
        "R2 Forgotten Archmage": "Reads from three books in turn and blinks away between them. Below 40% he reads them all.",
        "R2 King's Champion": "At 45% health he raises three knights and is shielded until they fall.",
        "R2 Royal Guard Bee": "Lances straight through you, leaving a hedge of stings on both sides of his path. Step aside, not back.",
        "R2 Hornet Queen": "Her marks build a honeycomb, cell by cell. Stand in the gaps.",
        "R2 Bandit King": "Vanishes in smoke and comes out where the ground is marked.",
        "R2 Gilded Effigy": "Coins rain on marked ground while it's armored, and fire comes from its four hands.",
        "R2 Star Prism": "Sweeps a rainbow across you, then back. At 45% health it shatters into every colour at once.",
        "R2 Comet Wraith": "Streaks across you three times, then strikes the ground round it.",
        "R2 Mycelial Horror": "Its roots come up in curling lines, from the middle out. Its pink spores make you Sick.",
        "R2 Rotcap Elder": "Grows fairy rings. Stand inside one or outside it, never on it.",
        "R2 Barrow Colossus": "Boulders three abreast, then a fist where you stand and a ring of ice round it.",
        "R2 Frostfang Packmother": "Circles, pounces and breathes ice. At half health she's shielded while her howl brings three wolves.",
        "R2 Hollow Bellringer": "Each toll goes out over the floor in three rings. At 45% health it's midnight: he's armored and the bell never stops.",
        "R2 Plague Abbess": "Her candles burn in a cross that turns an eighth each time. At half health three penitents shield her until they fall.",
        "R2 Headless Rider": "Gallops straight across, leaving green fire on both sides, and throws his head where you stand.",
        "R2 Hollow Witch": "Three brews in turn: spirals, a broom ride dropping hexes, and marks in six lines. At 45% health she tips them all out.",
        "R2 Tyrant King": "Its roar is a wall of sound with a gap that changes sides. Then it charges, jaws first.",
        "R2 Horned Elder": "Paws the ground, thunders across the lair and shakes it in three rings where it stops.",
    }

    def gen_lairs(self, used):
        """Realm 2's lands' quests (Realm2Themes.cs), each in its lair: the land and how it fights."""
        src = wd._read(os.path.join(wd.SRC, "WorldServer", "core", "worlds", "realm2", "Realm2Themes.cs"))
        cards = []
        for land, quests in re.findall(r'Key = "\w+", Name = "([^"]+)", Event = "[^"]+".*?Quests = new\[\] \{([^}]*)\}', src, re.S):
            for boss in re.findall(r'"([^"]+)"', quests):
                info = self.mon(boss)
                ident = "e-" + slugify(info["name"])
                used.add(ident)
                note = self.LAIR_NOTES[boss]
                cards.append('<article class="ev" id="%s" data-search="%s"><div class="ev-art">%s</div><div class="ev-text"><h3>%s</h3>'
                             '<p class="muted">In %s. %s</p><p class="nums"><span><b>%s</b> HP</span><span><b>%d</b> DEF</span></p><p>%s</p></div></article>' % (
                                 ident, esc((info["name"] + " " + land).lower()), self.mon_sprite(boss, 72), esc(info["name"]), self.land_links(boss), self.track_button(info["name"]),
                                 "{:,}".format(info["hp"]), info["def"], esc(note)))
                self.index.append({"p": "Enemies", "h": info["name"], "u": "enemies.html#" + ident, "t": "A quest of %s. %s" % (land, note)})
        return '<div class="evs">%s</div>' % "".join(cards)

    @staticmethod
    def camp_kinds(src, guards):
        """(key, name, boss, area) of each camp in Realm2Camps.cs, or of each sealed waystone's guardian."""
        if guards:
            return [(k, n, b, "Gods") for k, n, b in re.findall(r'Sealed\("(\w+)", "([^"]+)", "[^"]+", "([^"]+)"', src)]
        return re.findall(r'Key = "(\w+)", Name = "([^"]+)", Boss = "([^"]+)", Radius = \d+, On = (\w+)', src)

    def gen_guardians(self, used):
        return self.gen_camps(used, guards=True)

    def gen_camps(self, used, guards=False):
        """Realm 2's camps (Realm2Camps.cs): the boss, where it's found and how it fights."""
        src = wd._read(os.path.join(wd.SRC, "WorldServer", "core", "worlds", "realm2", "Realm2Camps.cs"))
        where = {"Low": "The lowlands and midlands", "Mid": "The midlands", "High": "The midlands and Godlands", "Gods": "The Godlands"}
        cards = []
        for key, name, boss, on in self.camp_kinds(src, guards):
            info = self.mon(boss)
            ident = "e-" + slugify(info["name"])
            used.add(ident)
            title = name[4:] if name.startswith("the ") else name
            cards.append('<article class="ev" id="%s" data-search="%s"><div class="ev-art">%s</div><div class="ev-text"><h3>%s</h3>'
                         '<p class="muted">%s. %s</p><p class="nums"><span><b>%s</b> HP</span><span><b>%d</b> DEF</span></p><p>%s</p></div></article>' % (
                             ident, esc((title + " " + info["name"]).lower()), self.mon_sprite(boss, 72), esc(title), where[on], self.track_button(info["name"]),
                             "{:,}".format(info["hp"]), info["def"], esc(self.CAMP_NOTES[key])))
            self.index.append({"p": "Enemies", "h": title, "u": "enemies.html#" + ident, "t": ("A sealed waystone's guardian. " if guards else "A Realm 2 camp. ") + self.CAMP_NOTES[key]})
        return '<div class="evs">%s</div>' % "".join(cards)

    def gen_empowered_items(self, used):
        """Every Empowered boss's own item, a tile each, with the boss it comes from."""
        tiles = []
        for b in self.d.resurrection()["bosses"]:
            if b.get("item") in self.d.objects:
                tiles.append(self.item_chip(b["item"]).replace('<span class="loot-name">', '<span class="loot-name"><small>%s</small>' % esc(b["name"])))
        return '<div class="loots ri">%s</div>' % "".join(tiles)

    def gen_equipment(self, used):
        parts = []
        for cat, title, slots in self.kinds():
            used.add(cat)
            tiles = []
            for t in slots:
                b = self.best(t)
                who = ", ".join(c["name"] for c in self.equip.wearers.get(t, []))
                tiles.append('<a class="kind" href="equipment/%s">%s<span><b>%s</b><small>%s</small></span></a>' % (
                    self.kind_file(t), self.item_sprite(b["id"], 40) if b else "", esc(self.kind_title(t)),
                    esc(who or "%d items" % len(self.shown(t)))))
            parts.append('<h2 id="%s">%s</h2><div class="kinds">%s</div>' % (cat, esc(title), "".join(tiles)))
        return "\n".join(parts)

    def gen_nexus(self, used):
        cards = []
        for oid, name, what, page, *art in NEXUS_PLACES:
            for o in [oid] + art:
                if o not in self.d.objects:
                    raise SystemExit("wiki: no object %s for the Nexus page" % o)
            pic = self.d.texture(art[0] if art else oid)
            cards.append('<a class="place" href="%s"><span class="place-art">%s</span><span class="place-text"><b>%s</b>'
                         '<span>%s</span></span></a>' % (page, self.sp.html(pic, 56, name), esc(name), esc(what)))
        return '<div class="places">%s</div>' % "".join(cards)

    def pet_sprite(self, p):
        return self.sp.html(self.d.texture(p["pet"]) or self.d.texture(p["item"]), 40, p["name"])

    @staticmethod
    def pet_anchor(p):
        return "pet-" + slugify(p["item"].replace(" Generator", ""))

    def pet_tip(self, p):
        """A pet's numbers, shown when the pointer is on its card: its damage from level 1 to its last,
        its healing and what else it does, worked out as the game does (wiki_gear's pet math)."""
        g = wiki_gear
        last = g.PET_MAX_LEVEL.get(p["size"])
        kit = g._pet_kit(p["size"], p["dps"])
        rows = []
        if kit:
            lo = g._pet_round(kit * 0.6 * g.PET_EFFECTIVENESS)
            hi = g._pet_round(kit * g._pet_top(p["size"])[0] * g.PET_EFFECTIVENESS)
            rows.append(("Damage", "<b>{:,}</b> &rarr; <b>{:,}</b> a second".format(lo, hi) if last else "<b>{:,}</b> a second".format(hi)))
        if last:
            rows.append(("Levels", "1 to %d" % last))

        def grown(amount):
            nums = [int(x) for x in re.findall(r"\d+", amount or "")]
            return g._pet_effective(g._pet_round(nums[0] * g._pet_top(p["size"])[1])) if last and len(nums) == 1 else None

        def effective(amount):
            return re.sub(r"\d+", lambda m: str(g._pet_effective(int(m.group(0)))), amount or "")
        for what, ms_, amount in (("HP", p["hpms"], p["hp"]), ("MP", p["mpms"], p["mp"])):
            row = g._heal_row(effective(amount), what, ms_, grown(amount))
            if row:
                rows.append(("Heals " + what, row[1]))
        grown_huge = g._pet_grown_huge(p["size"], p["dps"])
        if grown_huge:
            rows.append(("Grown to Huge", "<b>{:,}</b> a second at level 30".format(grown_huge)))
        for e in p["effects"]:
            rows.append(("Also", esc(re.sub(r"^Bleeds (\d+)", lambda m: "Bleeds %d" % g._pet_effective(int(m.group(1))), e))))
        if not rows:
            return ""
        return '<span class="pet-tip" role="tooltip"><b class="pet-tip-h">%s pet</b>%s</span>' % (esc(p["size"]), "".join(
            '<span class="pt-row"><span class="pt-k">%s</span><span class="pt-v">%s</span></span>' % (k, v) for k, v in rows))

    def gen_pet_gallery(self, used):
        """Every pet, by size: its sprite, its name, and where its generator comes from and how often."""
        parts = ['<div class="find"><input type="search" placeholder="Find a pet, or where it drops" '
                 'data-filter=".pet" aria-label="Find a pet"></div>']
        pets = list(self.pets.pets.values())
        for size in ("Huge", "Large", "Medium", "Small", "Tiny"):
            group = sorted([p for p in pets if p["size"] == size], key=lambda p: p["name"].lower())
            if not group:
                continue
            cards = []
            for p in group:
                rows = self.pets.sources(p["item"])
                if rows:
                    where = self.pets.lines(rows)
                    words = " ".join(" ".join(names) + " " + place for _, names, place, _ in rows)
                else:
                    words = self.pets.otherwise(p["item"])
                    where = '<small class="pet-src">%s</small>' % words
                    words = re.sub(r"<[^>]+>|&middot;", "", words)
                if not words:
                    continue  # nothing gives it now
                cards.append('<div class="pet" id="%s" tabindex="0" data-search="%s">%s<span><b>%s</b>%s</span>%s</div>' % (
                    self.pet_anchor(p), esc((p["name"] + " " + words).lower()), self.pet_sprite(p), esc(p["name"]), where, self.pet_tip(p)))
            ident = slugify(size + " pets")
            used.add(ident)
            parts.append('<section><h3 id="%s">%s <span class="count">%d</span></h3><div class="pets">%s</div></section>' % (
                ident, esc(size), len(cards), "".join(cards)))
        return "\n".join(parts)

    def old_links(self, out):
        """build_wiki's sections link the old wiki's pages: point them at the new ones."""
        for oid, href in self.equip.href.items():
            new = self.item_href.get(oid)
            out = out.replace('href="%s"' % href, 'href="%s"' % new if new else 'data-old="%s"' % href)
        def page(m):
            path, frag = m.group(1), m.group(2) or ""
            if path.startswith("gear/") or path.startswith("classes/"):
                for slot in self.equip.by_slot:
                    if path == "gear/" + self.equip.kind_file(slot):
                        return 'href="equipment/%s%s"' % (self.kind_file(slot), frag)
                return 'href="equipment.html"' if path.startswith("gear/") else 'href="classes.html"'
            if path in OLD_PAGES:
                return 'href="%s"' % (OLD_PAGES[path] if "#" in OLD_PAGES[path] else OLD_PAGES[path] + frag)
            if path == "dungeons.html" and frag.startswith("#d-"):  # the old list's anchors: a page each now
                for wid, page_ in self.dungeon_pages.items():
                    if frag == "#d-" + slugify(wid):
                        return 'href="%s"' % page_
            return m.group(0)
        out = re.sub(r'href="([\w./-]+\.html)(#[^"]*)?"', page, out)
        return re.sub(r' data-old="[^"]*"', "", out)

    GEN = {"home-tiles": gen_home_tiles, "nexus": gen_nexus, "pet-gallery": gen_pet_gallery, "classes": gen_classes, "class-picker": gen_class_picker,
           "potions": gen_potions, "bags": gen_bags, "tiers": gen_tiers, "dungeons": gen_dungeons,
           "bosses": gen_bosses, "realm": gen_realm, "lands": gen_lands, "events": gen_events, "camps": gen_camps, "guardians": gen_guardians, "lairs": gen_lairs, "equipment": gen_equipment,
           "empowered-items": gen_empowered_items,
           "dps-calculator": lambda self, used: self.dps.form(used), "dps-weapons": lambda self, used: self.dps.weapons_table(used),
           "dps-best": lambda self, used: self.dps.best(used), "dps-example": lambda self, used: self.dps.example(used),
           "loot-calculator": lambda self, used: self.loot.form(used), "loot-bags": lambda self, used: self.loot.bags(used),
           "loot-wishes": lambda self, used: self.loot.wishes(used), "loot-bosses": lambda self, used: self.loot.bosses(used),
           "loot-example": lambda self, used: self.loot.example(used)}

    def generate(self, name, used):
        if name in self.GEN:
            return self.GEN[name](self, used)
        # build_wiki's own (commands, quests, the forge's tables and the rest), drawn with wiki_gear's icons
        return self.old_links(self.gen(name, used))


# --- the page ---------------------------------------------------------------------------------
TEMPLATE = """<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>{head_title}</title>
  <meta name="description" content="{summary}">
  <meta property="og:type" content="article">
  <meta property="og:image" content="{image}">
  <script type="application/ld+json">{trail}</script>
  <meta name="theme-color" content="#0c0915">
  <link rel="icon" href="{site}favicon.svg" type="image/svg+xml">
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Silkscreen:wght@400;700&family=Inter:wght@400;500;600;700&display=swap">
  <link rel="stylesheet" href="{site}style.css?v={{{{BUILD}}}}">
  <link rel="stylesheet" href="{wiki}wiki.css?v={{{{BUILD}}}}">
  <link rel="stylesheet" href="{wiki}sprites.css?v=@INDEX@">
  <link rel="stylesheet" href="{wiki}icons.css?v=@INDEX@">
</head>
<body class="sub-page dw{page_cls}" data-wiki="{wiki}">
  <header class="bar">
    <a class="logo" href="{site}"><i class="sprite" data-sprite="crown" data-px="2"></i><span>{{{{NAME}}}}</span></a>
    <nav class="links">
      <a href="{site}#descent">The descent</a>
      <a href="{site}#get">Get the game</a>
      <a href="{wiki}" aria-current="page">Wiki</a>
      <a href="{site}gold.html">Gold</a>
      <a href="{site}changelog.html">Changelog</a>
      <a href="https://discord.gg/YTYWTFDRCD">Discord</a>
    </nav>
    <a class="bar-link" href="{wiki}" aria-current="page">Wiki</a>
    <a class="pill-play" href="{site}play/">Play now</a>
  </header>

  <div class="dw-layout">
    <aside class="dw-side">
      <div class="dw-search" role="search">
        <label class="sr-only" for="wiki-q">Search the wiki</label>
        <input id="wiki-q" type="search" placeholder="Search" autocomplete="off" spellcheck="false">
        <kbd aria-hidden="true">/</kbd>
        <ol class="dw-results" id="wiki-results" hidden></ol>
      </div>
      <details class="dw-nav" open>
        <summary>Pages</summary>
        <nav aria-label="Wiki pages">{nav}</nav>
      </details>
    </aside>

    <main class="dw-main">
      {crumb}
      <header class="dw-head">{art}
        <div>
          <h1>{title}</h1>
          <p class="dw-blurb">{blurb}</p>
        </div>
      </header>
      <div class="dw-body">
        <article class="dw-prose">
{body}
        </article>
        {toc}
      </div>
      <nav class="dw-pager" aria-label="Previous and next">{pager}</nav>
    </main>
  </div>

  <footer class="foot">
    <p><span class="mono">{{{{NAME}}}} {{{{VERSION}}}}</span> · <a href="{site}play/">Play</a> · <a href="{wiki}">Wiki</a> · <a href="{site}changelog.html">Changelog</a></p>
    <p class="dim">Read from the game's own data on every update. Found a mistake? <a href="https://github.com/Meapy/Do-Damage/issues">Tell us on GitHub</a>.</p>
    <p class="dim">A fan-made private server, not affiliated with DECA Games or Kabam. Realm of the Mad God is a trademark of its owners.</p>
  </footer>

  <script src="{site}site.js?v={{{{BUILD}}}}"></script>
  <script src="{site}palette.js?v={{{{BUILD}}}}" data-index="{wiki}search-index.js?v=@INDEX@"></script>
  <script src="{wiki}wiki.js?v={{{{BUILD}}}}"></script>
</body>
</html>
"""


def build(out_root, values=None):
    """Writes <out_root>/wiki and returns the counts the site's home page shows (as build_wiki.build did)."""
    values = values or {}
    out = os.path.join(out_root, "wiki")
    if os.path.isdir(out):
        shutil.rmtree(out)
    os.makedirs(out)
    w = Wiki()
    v = {k: str(x) for k, x in w.gen.values().items()}

    def fill(text):
        def val(m):
            if m.group(1) not in v:
                raise SystemExit("wiki: no value for {{v:%s}}" % m.group(1))
            return v[m.group(1)]
        return re.sub(r"\{\{v:(\w+)\}\}", val, text)

    pages = []
    for name in sorted(os.listdir(SRC)):
        path = os.path.join(SRC, name)
        if name.endswith(".md"):
            with open(path, encoding="utf-8") as f:
                meta, text = bw.front_matter(f.read())
            if not meta.get("section"):
                raise SystemExit("wiki: %s names no section: in its front matter" % name)
            pages.append((int(meta.get("nav", 99)), name[:-3], meta, text))
        elif os.path.isfile(path) and not name.endswith(".py"):
            shutil.copy2(path, os.path.join(out, name))
    pages.sort()
    by_slug = {s: m for _, s, m, _ in pages}
    sections = []
    for _, s, m, _ in pages:
        if m["section"] not in sections:
            sections.append(m["section"])

    def href(slug, up):
        return up + ("./" if slug == "index" else slug + ".html")

    def nav(current, up):
        out_ = []
        for sec in sections:
            items = []
            for _, s, m, _ in pages:
                if m["section"] != sec:
                    continue
                cur = ' aria-current="page"' if s == current else ""
                icon = w.sp.html(w.d.texture(m.get("icon", "")), 16, "") if m.get("icon") else '<i class="spr none"></i>'
                items.append('<li><a href="%s"%s>%s<span>%s</span></a></li>' % (href(s, up), cur, icon, esc(fill(m.get("title", s)))))
            out_.append('<p class="dw-sec">%s</p><ul>%s</ul>' % (esc(sec), "".join(items)))
        return "".join(out_)

    home_head = "{{NAME}} wiki: RotMG classes, dungeons and gear"
    root = html.unescape(values.get("URL", "https://dodmg.com/"))

    def trail(url, title, crumb):
        """Where a page is, as search engines read it: the wiki, the list it's in, the page."""
        steps = [("{{NAME}} wiki", "")]
        if crumb:
            steps.append((crumb[0], os.path.basename(crumb[1])))
        if url != "index.html":
            steps.append((title, url))
        return json.dumps({"@context": "https://schema.org", "@type": "BreadcrumbList", "itemListElement": [
            {"@type": "ListItem", "position": n, "name": t, "item": root + "wiki/" + u}
            for n, (t, u) in enumerate(steps, 1)]}, ensure_ascii=False).replace("</", "<\\/")

    def render(url, current, title, blurb, summary, body, pager, art="", crumb=None, cls="", head="", shot=""):
        up = "../" * url.count("/")
        heads = re.findall(r'<h2 id="([^"]+)">(?:<a[^>]*>#</a>)?(.*?)</h2>', body)
        toc = ""
        if len(heads) >= 3:
            toc = '<nav class="dw-toc" aria-label="On this page"><p>On this page</p><ul>%s</ul></nav>' % "".join(
                '<li><a href="#%s">%s</a></li>' % (h, re.sub(r'<span class="count">.*?</span>|<[^>]+>', "", t).strip())
                for h, t in heads)
        pg = "".join('<a class="%s" href="%s"><small>%s</small>%s</a>' % (c, h, "Previous" if c == "prev" else "Next", esc(t))
                     for c, h, t in pager)
        page = TEMPLATE.format(
            head_title=home_head if url == "index.html" else esc(head or title) + SITE_TAIL, trail=trail(url, title, crumb),
            image=esc("%sscreenshots/%s.webp" % (root, shot or "oryx")),
            summary=esc(summary), site=up + "../", wiki=up or "./", page_cls=cls, nav=nav(current, up),
            crumb='<a class="dw-crumb" href="%s">&larr; %s</a>' % (crumb[1], esc(crumb[0])) if crumb else "",
            art='<div class="dw-art">%s</div>' % art if art else "", title=esc(title), blurb=blurb, body=body, toc=toc, pager=pg)
        page = page.replace("@SITE@", up + "../")
        return re.sub(r"\{\{(\w+)\}\}", lambda m: values.get(m.group(1), m.group(0)), page)

    written = []
    for n, (_, slug, meta, text) in enumerate(pages):
        url = "index.html" if slug == "index" else slug + ".html"
        body = bw.markdown(fill(text), w.generate)
        title = fill(meta.get("title", slug))
        pager = []
        for c, k in (("prev", n - 1), ("next", n + 1)):
            if 0 <= k < len(pages) and pages[k][1] != "index":
                pager.append((c, href(pages[k][1], ""), fill(pages[k][2].get("title", ""))))
        art = w.sp.html(w.d.texture(meta["icon"]), 64, "") if meta.get("icon") and slug != "index" else ""
        written.append((url, render(url, slug, title, esc(fill(meta.get("blurb", ""))), fill(meta.get("summary", "")), body,
                                    pager, art, cls=" dw-home" if slug == "index" else "", head=meta.get("head", ""),
                                    shot=meta.get("shot", ""))))
        # the enemy, event and class cards have entries of their own (gen_realm, gen_events, class_page)
        w.index.extend(bw.sections(title, url, re.sub(r'<article class="(?:foe|ev|cls)".*?</article>', " ", body, flags=re.S)))

    # a page for every dungeon, every class and every kind of equipment
    sub = [w.dungeon_page(x, w.dungeon_pages) for x in w.dungeon_list()]
    shown = {b["boss"] for x in w.dungeon_list() for b in w.raised_bosses(x)}
    for b in w.d.resurrection()["bosses"]:
        if b["boss"] not in shown:
            print("wiki: no dungeon page lists what %s drops when raised (%s)" % (b["boss"], b["dungeon"]))
    classes = w.d.classes()
    sub += [w.class_page(c, classes, i) for i, c in enumerate(classes)]
    seq = [t for _, _, slots in w.kinds() for t in slots]
    sub += [w.kind_page(t, seq, i) for i, t in enumerate(seq)]
    for p in sub:
        os.makedirs(os.path.dirname(os.path.join(out, p["url"])), exist_ok=True)
        written.append((p["url"], render(p["url"], p["current"], p["title"], esc(p["blurb"]), p["summary"], p["body"],
                                         p["pager"], p["art"], p["crumb"], head=p["head"])))
        w.index.extend(p["entries"])

    calc = w.dps.data()  # first: its weapons' sprites go in sprites.css too
    drops = w.loot.data()
    css = w.sp.write(out) + w.equip.write_assets(out)
    data = json.dumps(w.index, ensure_ascii=False, separators=(",", ":"))
    stamp = hashlib.sha1((data + css + calc + drops).encode("utf-8")).hexdigest()[:10]
    with open(os.path.join(out, "search-index.js"), "w", encoding="utf-8", newline="\n") as f:
        f.write("// The wiki's search index, written by tools/wiki_site.py\nwindow.WIKI_INDEX = %s;\n" % data)
    with open(os.path.join(out, "dps-data.js"), "w", encoding="utf-8", newline="\n") as f:
        f.write(calc)
    with open(os.path.join(out, "loot-data.js"), "w", encoding="utf-8", newline="\n") as f:
        f.write(drops)
    for url, page in written:
        with open(os.path.join(out, url.replace("/", os.sep)), "w", encoding="utf-8", newline="\n") as f:
            f.write(page.replace("@INDEX@", stamp))
    items = sum(len(w.shown(t)) for t in seq)
    print("wiki: %d guides, %d dungeon pages, %d class pages, %d equipment pages (%d items), %d sprite sheets, %d search entries" % (
        len(pages), len(w.dungeon_pages), len(classes), len(seq), items, len(w.sp.sheets), len(w.index)))
    return {"DUNGEONS": str(len(w.dungeon_pages)), "CLASSES": str(len(w.d.classes())), "INDEX": stamp,
            "GEAR": "{:,}".format(items), **bw.stage_bosses(w.d, out_root)}


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=os.path.join(ROOT, "build", "site"))
    args = ap.parse_args()
    build(os.path.abspath(args.out), {"NAME": "Do Damage", "BUILD": "dev", "VERSION": ""})


if __name__ == "__main__":
    main()
