"""The wiki's Realm Pass page tables (website/wiki/realm-pass.md): the seasons, their prizes and
what earns pass XP, read from
the game's own data (source/Shared/resources/data/pass.json, which the world server's PassTracker
reads), so the page stays true when the pass is tuned. build_wiki.py calls it for {{gen:pass_*}}
and {{v:pass_*}}.
"""
import json
import os

import wiki_data as wd
from wiki_quests import esc

PATH = os.path.join(wd.ROOT, "source", "Shared", "resources", "data", "pass.json")

# what earns pass XP: its key in pass.json's "xp", and how the page says it
SOURCES = [
    ("login", "The daily reward, collected"),
    ("questDaily", "A daily quest claimed"),
    ("questWeekly", "A weekly quest claimed"),
    ("questMonthly", "A monthly quest claimed"),
    ("bonusDaily", "The daily bonus (all daily quests) claimed"),
    ("bonusWeekly", "The weekly bonus claimed"),
    ("bonusMonthly", "The monthly bonus claimed"),
    ("firstDungeon", "Your first dungeon of the day (UTC), on top of the dungeon's own"),
    ("dungeon", "A dungeon cleared"),
    ("elder", "An Elder or Empowered boss defeated"),
    ("boss", "A boss (a realm event, a dungeon's) defeated"),
    ("oryx", "Oryx defeated"),
    ("realmClosed", "A realm closed with you in it"),
    ("arenaWave", "An Arena wave survived"),
]


# what each skin looks like and does (tools/draw_pass_skins.py, auras.rs's SkinLook), by its id
SKIN_TEXT = {
    "Frostcrown Archmage": "A king of winter under a great crown of ice, pale eyes in its shadow and a white beard to the belt.",
    "Winterguard": "Great horns of ice on a dark helm, blue eyes burning in it, and a sword hewn out of a glacier.",
    "Aurora Ranger": "A masked archer in a fox-eared hood. Her tail is the northern lights, and so is the sky over her head.",
    "Cinderblade Ronin": "A samurai in red lacquer, gold horns on his helm. His blade is alight, and he leaves a line of fire where he runs.",
    "Slagborn Knight": "Armour of cooling slag, the melt still glowing in his chest and in his maul. The ground cracks under his feet.",
    "Pyreheart": "Hair of flame, eyes like coals, and a burning heart as big as his chest that you can see beating.",
    "The Phoenix Reborn": "A bird of fire in white and gold, its wings spread. A small burning bird leaves its sceptre with each blow.",
    "The Stargazer": "An old astronomer with a brass telescope, gold eyes under his hat and planets circling him.",
    "Voidstep": "Two eyes in a hood, and stardust for feet. Comes apart into it to strike with two crossed daggers.",
    "Moonlit Huntress": "Silver hair, and the moon itself behind her head. Her bow is another crescent.",
    "The Living Constellation": "The night sky standing up as a reaper, crowned in stars, a galaxy turning beneath it. Its scythe has a blade of light.",
}


def and_list(parts):
    return ", ".join(parts[:-1]) + " and " + parts[-1] if len(parts) > 1 else "".join(parts)


def load():
    with open(PATH, encoding="utf-8") as f:
        return json.load(f)


class Pass:
    def __init__(self, gen):
        self.gen = gen
        self.p = load()

    def seasons(self):
        """The dated seasons, then what runs in the months after them."""
        rows = []
        for s in self.p.get("seasons", []):
            if not s.get("from"):
                continue
            rows.append('<tr><td><b style="color:%s">%s</b></td><td>%s to %s</td></tr>'
                        % (s.get("accent", "#FFC65C").replace("0x", "#"), esc(s["name"]), esc(s["from"]), esc(s["until"])))
        rot = ", ".join(esc(next((s["name"] for s in self.p["seasons"] if s["id"] == r), r)) for r in self.p.get("rotation", []))
        if rot:
            rows.append('<tr><td><b>After them</b></td><td>A season a calendar month, in turn: %s (each a new round, II, III...)</td></tr>' % rot)
        return ('<div class="table-wrap"><table><thead><tr><th>Season</th><th>Runs (UTC)</th></tr></thead>'
                "<tbody>%s</tbody></table></div>" % "".join(rows))

    def prizes(self):
        """Each dated season's skins and pet, pictured, and the tiers they're at."""
        gear, d = self.gen.equip, self.gen.d
        out = []
        for s in self.p.get("seasons", []):
            if not s.get("from"):
                continue
            edge = s.get("accent", "#FFC65C").replace("0x", "#")
            cards = []
            for t, rs in enumerate(s.get("gilded", []), 1):
                for r in rs:
                    if r.get("skin"):
                        el = d.elements[r["skin"]]
                        who = int(el.findtext("PlayerClassType"), 0)
                        kind = next(n for n, o in d.elements.items() if int(o.get("type"), 0) == who) + " skin"
                        name, text, tex = r["skin"], SKIN_TEXT.get(r["skin"], ""), d.texture(r["skin"])
                    elif r.get("item") and d.elements[r["item"]].find("SeasonPet") is not None:
                        el = d.elements[r["item"]]
                        kind, name, text, tex = "Pet", el.findtext("DisplayId"), el.findtext("Description"), d.texture(r["item"])
                    else:
                        continue
                    cards.append('<article class="it">%s<div class="it-body"><h3><span>%s</span><span class="tag" style="--c:%s">%s</span></h3>'
                                 '<p class="it-desc">%s</p><dl class="it-src"><div><dt>Gilded</dt><dd>Tier %d</dd></div></dl></div></article>'
                                 % (gear.sprite(tex, edge), esc(name), edge, esc(kind), esc(text), t))
            out.append('<h3 id="prizes-%s">%s</h3>\n<div class="its">%s</div>' % (esc(s["id"]), esc(s["name"]), "".join(cards)))
        return "\n\n".join(out)

    def pet_source(self, item):
        """Where a season's pet comes from, for the pets page; None for any other item."""
        for s in self.p.get("seasons", []):
            for t, rs in enumerate(s.get("gilded", []), 1):
                if any(r.get("item") == item for r in rs) and self.gen.d.elements[item].find("SeasonPet") is not None:
                    return "Realm Pass, %s, Gilded tier %d" % (s["name"], t)
        return None

    def tier_xp(self):
        """What a tier costs, season by season where they differ."""
        each = [(s["name"], s.get("xpPerTier") or self.p.get("xpPerTier", 1000)) for s in self.p.get("seasons", []) if s.get("from")]
        if len({n for _, n in each}) < 2:
            return "{:,} XP".format(each[0][1] if each else self.p.get("xpPerTier", 1000))
        return and_list(["{:,}{} in {}".format(n, " XP" if i == 0 else "", name) for i, (name, n) in enumerate(each)])

    def xp(self):
        x = self.p.get("xp", {})
        rows = []
        for key, what in SOURCES:
            v = x.get(key, 0)
            if not v:
                continue
            amount = "+{:,}".format(v)
            if key == "dungeon" and x.get("dungeonStep"):
                amount += ', +%d more for each step of difficulty' % x["dungeonStep"]
            rows.append("<tr><td>%s</td><td><b>%s</b></td></tr>" % (esc(what), amount))
        if x.get("famePer"):
            rows.append("<tr><td>Fame earned (by any character)</td><td><b>1 for every %d fame</b></td></tr>" % x["famePer"])
        return ('<div class="table-wrap"><table><thead><tr><th>What you do</th><th>Pass XP</th></tr></thead>'
                "<tbody>%s</tbody></table></div>" % "".join(rows))

    def values(self):
        p = self.p
        com = p.get("community", {})
        return {
            "pass_price": "{:,}".format(p.get("price", 1000)), "pass_tiers": p.get("tiers", 30),
            "pass_tier_xp": self.tier_xp(), "pass_cache_xp": "{:,}".format(p.get("bonusXp", 1500)),
            "pass_pace": round(p.get("pace", 0.75) * 100), "pass_momentum": p.get("momentum", 50),
            "pass_repeat_fame": "{:,}".format(p.get("repeatFame", 250)),
            "pass_luck": com.get("luck", 1), "pass_rolls": com.get("rolls", 1),
            "pass_rally_mult": com.get("rallyMultiplier", 2),
            "pass_auras": len(p.get("auras", [])), "pass_colors": len(p.get("colors", [])),
            "pass_pet_effects": len(p.get("petEffects", [])),
        }
