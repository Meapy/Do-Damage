"""The wiki's DPS calculator (website/wiki/dps-calculator.md), built with the rest by tools/wiki_site.py:

- {{gen:dps-calculator}}: the form and the results; website/wiki/dps.js works them out from
  wiki/dps-data.js (data() here): every weapon players can get, the gear that changes Attack or
  Dexterity, the classes' stats and the dungeon bosses' defense and health.
- {{gen:dps-weapons}}: every weapon next to the others with the same setup, filled in by dps.js.
- {{gen:dps-best}}: each class's highest tier and its best weapon, and {{gen:dps-example}} one weapon
  worked out step by step: a page that says something before (or without) its script.

shots(), hits() and dps() are the server's rules (StatsManager, Player.ShotProjectile), as in
wiki_balance.py; dps.js has the same ones. Change them together.
"""
import json
import math

import build_wiki as bw
import wiki_balance as wb
import wiki_data as wd

DEFENSE, DISTANCE = 50, 3  # the target the page starts with, and its tables use: its defense, tiles away


def shots(el):
    """(kinds, volleys, degrees between shots) of a weapon: kinds [[min, max, ignores defense]], and each
    volley the kind of each of its shots; a weapon whose volleys take turns has a volley for each."""
    projs = el.findall("Projectile")
    kinds = []
    for p in projs:
        lo = wd._int(wd._text(p, "MinDamage") or wd._text(p, "Damage"), 0)
        hi = wd._int(wd._text(p, "MaxDamage") or wd._text(p, "Damage"), lo)
        kinds.append([lo, hi, int(p.find("ArmorPiercing") is not None)])
    n = wd._int(wd._text(el, "NumProjectiles"), 1)
    place = [wd._int(v.strip(), 0) for v in (wd._text(el, "VolleyProjectiles") or "").split(",") if v.strip()]
    if el.find("AlternateProjectiles") is not None and len(projs) > 1:
        volleys = [[i] * n for i in range(len(projs))]
    elif place:
        volleys = [[k if 0 <= k < len(projs) else 0 for k in (place[min(i, len(place) - 1)] for i in range(n))]]
    else:
        volleys, kinds = [[0] * n], kinds[:1]
    return kinds, volleys, float(wd._text(el, "ArcGap") or 11.25)


def hits(gap, worth, dist, rng):
    """What the shots of a volley that hit a monster `dist` tiles away do together, aimed as well as they
    can be: a shot hits within half a tile of the monster's middle (combat.rs, HIT_RADIUS) and starts 0.3
    tiles in front of the player, so those that hit are within one angle of each other. Shots that weave
    are taken to fly straight."""
    far = max(0, dist - 0.8)
    if rng < far:
        return 0
    if not far:
        return sum(worth)
    span = 2 * math.degrees(math.atan(0.5 / far)) + 1e-9
    at = [gap * n % 360 for n in range(len(worth))]
    return max(sum(w for a, w in zip(at, worth) if (a - start) % 360 <= span) for start in at)


def dps(weapon, att, dex, defense=DEFENSE, dist=DISTANCE):
    """Damage a second of (kinds, volleys, gap, rate of fire, range), as dps.js works it out."""
    kinds, volleys, gap, rof, rng = weapon
    mean = [wb.dps(lo, hi, 1, 1, att, 0, 0 if pierce else defense) / wb.shots_a_second(0, 1) for lo, hi, pierce in kinds]
    return sum(hits(gap, [mean[k] for k in v], dist, rng) for v in volleys) / len(volleys) * wb.shots_a_second(dex, rof)


class Calculator:
    def __init__(self, wiki):
        self.w, self.esc = wiki, wiki.equip.h.esc
        self.classes = [c for c in wiki.d.classes() if c["slots"] and self.weapons(c["slots"][0])]

    def weapons(self, slot):
        """[(item, (kinds, volleys, gap, rate of fire, range))] of a kind's weapons players can get."""
        out = []
        for it in self.w.shown(slot):
            v = wb.weapon(it)
            if v and v[1] and (it["group"] != "tiered" or self.w.equip.sources(it)):
                out.append((it, (*shots(it["el"]), v[3], v[4])))
        return out

    @staticmethod
    def top(c, stat):
        return c["stats"].get(stat, (0, 0))[1]

    def data(self):
        """wiki/dps-data.js: what dps.js works from."""
        w = self.w
        weapons, gear, kinds = {}, {}, {}
        for c in self.classes:
            for n, slot in enumerate(c["slots"][:4]):
                if slot in kinds:
                    continue
                kinds[slot] = wd.SLOT_NAMES[slot]
                if n == 0:
                    weapons[slot] = [dict(
                        id=it["anchor"], n=it["name"], t=w.equip.tag(it), g=it["group"], k=v[0], v=v[1], gap=v[2], r=v[3], d=round(v[4], 2),
                        a=wb.stats(it).get(wb.ATT, 0), x=wb.stats(it).get(wb.DEX, 0), h=w.item_href[it["id"]],
                        s=w.item_sprite(it["id"], 32)) for it, v in self.weapons(slot)]
                else:
                    gear[slot] = [[it["anchor"], it["name"], w.equip.tag(it), s.get(wb.ATT, 0), s.get(wb.DEX, 0)]
                                  for it in w.shown(slot) for s in [wb.stats(it)] if s.get(wb.ATT) or s.get(wb.DEX)]
        bosses = []
        for x in sorted(w.dungeon_list(), key=lambda x: (x["level"], x["hp"], x["name"])):
            info = w.mon(x["boss"])
            bosses.append([w.dungeon_pages[x["id"]][len("dungeons/"):-len(".html")], info["name"], x["name"], info["def"], x["hp"],
                           x["level"], w.mon_sprite(x["boss"], 40)])
        return "// The DPS calculator's numbers, written by tools/wiki_dps.py\nwindow.DPS_DATA = %s;\n" % json.dumps({
            "classes": [dict(id=w.class_pages[c["name"]][len("classes/"):-len(".html")], n=c["name"], a=self.top(c, "Attack"),
                             x=self.top(c, "Dexterity"), slots=c["slots"][:4], s=w.sp.html(w.d.texture(c["id"]), 48, ""))
                        for c in self.classes],
            "levels": bw.DIFFICULTY_WORDS, "monster": w.sp.html(w.d.texture("Medusa"), 48, ""), "weapons": weapons, "gear": gear, "kinds": kinds, "bosses": bosses}, ensure_ascii=False, separators=(",", ":"))

    def form(self, used):
        """Three choices (class, weapon, target), the rest under "More options", and the result beside them."""
        num = ('<label class="dps-f"><span>{0}</span><input type="number" id="dps-{1}" min="{2}" max="{3}" step="{4}" value="{5}" '
               'inputmode="decimal"></label>').format
        pick = '<label class="dps-f"><span>{0}</span><select id="dps-{1}"></select></label>'.format
        step = ('<div class="dps-step"><span class="dps-art" id="dps-{1}-art" aria-hidden="true"></span><label class="dps-f"><span>{0}</span>'
                '<select id="dps-{1}"></select><small id="dps-{1}-note"></small></label></div>').format
        chk = '<label class="dps-c"><input type="checkbox" id="dps-{1}"><span>{0} <small>{2}</small></span></label>'.format
        return ('<noscript><p class="note">The calculator needs JavaScript. The numbers and formulas below don\'t.</p></noscript>'
                '<div class="dps" id="dps" hidden><form class="dps-form" autocomplete="off">' +
                step("Your class", "class") + step("Your weapon", "weapon") +
                '<div id="dps-own" hidden><p>The weapon\'s own numbers, before your Attack is counted in.</p><div class="dps-two">' +
                num("Lowest damage", "min", 0, 99999, 1, 100) + num("Highest damage", "max", 0, 99999, 1, 150) +
                num("Number of shots", "shots", 1, 50, 1, 1) + num("Rate of fire (%)", "rate", 1, 1000, "any", 100) + '</div>' +
                chk("It ignores defense", "pierce", "") + '</div>' + step("What you're fighting", "boss") +
                '<div id="dps-any" hidden>' + num("Its defense", "def", 0, 9999, 1, DEFENSE) + '</div>'
                '<details class="dps-opt" id="dps-opt"><summary><b>More options</b><small id="dps-opt-now"></small></summary><div>'
                '<p class="dps-h">Your stats</p><p>Start at your class\'s highest. Lower them if you aren\'t maxed yet.</p><div class="dps-two">' +
                num("Attack", "att", 0, 500, 1, 75) + num("Dexterity", "dex", 0, 500, 1, 75) + '</div>'
                '<p class="dps-h">Your other gear</p><p>Only what adds to Attack or Dexterity changes your damage.</p>' +
                pick('<span id="dps-ability-kind">Ability</span>', "ability") + pick('<span id="dps-armor-kind">Armor</span>', "armor") +
                pick("Ring", "ring") +
                '<p class="dps-h">How far away you stand</p><label class="dps-f"><span id="dps-dist-now"></span>'
                '<input type="range" id="dps-dist" min="0" max="12" step="0.5" value="%d"></label>'
                '<p class="dps-h">Effects on you</p><div class="dps-two">' % DISTANCE +
                chk("Damaging", "damaging", "25% more damage") + chk("Berserk", "berserk", "25% faster shots") + '</div>'
                '<p class="dps-h">Effects on the monster</p><div class="dps-two">' +
                chk("Armor Broken", "broken", "no defense") + chk("Exposed", "exposed", "20 less defense") +
                chk("Cursed", "curse", "takes 25% more") + '</div></div></details></form>'
                '<div class="dps-out"><div class="dps-n" aria-live="polite"><b id="dps-n"></b><span>damage a second</span></div>'
                '<div class="dps-say" id="dps-say"></div>'
                '<details class="dps-opt"><summary><b>See the details</b></summary><dl id="dps-more"></dl></details>'
                '<p class="dps-do"><button type="button" id="dps-copy">Copy link</button><button type="button" id="dps-reset">Start over</button></p>'
                '</div></div><script src="dps-data.js?v=@INDEX@" defer></script><script src="dps.js?v={{BUILD}}" defer></script>')

    def weapons_table(self, used):
        return '<ol class="dps-list" id="dps-list"></ol><p class="dps-do"><button type="button" id="dps-all" hidden></button></p>'

    def best(self, used):
        """Each class at its highest Attack and Dexterity with only its weapon on: the highest tier, and the best."""
        link = lambda it: '<a href="%s">%s</a>' % (self.w.item_href[it["id"]], self.esc(it["name"]))
        rows = []
        for c in self.classes:
            got = []
            for it, v in self.weapons(c["slots"][0]):
                s = wb.stats(it)
                got.append((dps(v, self.top(c, "Attack") + s.get(wb.ATT, 0), self.top(c, "Dexterity") + s.get(wb.DEX, 0)), it))
            tiered = [g for g in got if g[1]["group"] == "tiered"]
            last = max(tiered, key=lambda g: g[1]["tier"]) if tiered else None
            top = max(got, key=lambda g: g[0])
            rows.append((top[0], '<tr><td><a href="%s">%s</a></td><td>%s</td><td class="n">%s</td><td>%s</td><td class="n">%s</td></tr>' % (
                self.w.class_pages[c["name"]], self.esc(c["name"]),
                "%s (T%d)" % (link(last[1]), last[1]["tier"]) if last else "&ndash;", "{:,}".format(round(last[0])) if last else "&ndash;",
                link(top[1]), "{:,}".format(round(top[0])))))
        rows.sort(key=lambda r: -r[0])
        return self.w.gen.balance.table([("Class", 0), ("Highest tier", 0), ("DPS", 1), ("Most damage", 0), ("DPS", 1)], [r for _, r in rows])

    def example(self, used):
        """The formulas with a Wizard's highest tier put in."""
        c = next(c for c in self.classes if c["name"] == "Wizard")
        it, v = max((x for x in self.weapons(c["slots"][0]) if x[0]["group"] == "tiered"), key=lambda x: x[0]["tier"])
        (lo, hi, _), n, rof = v[0][0], len(v[1][0]), v[3]
        s = wb.stats(it)
        att, dex = self.top(c, "Attack") + s.get(wb.ATT, 0), self.top(c, "Dexterity") + s.get(wb.DEX, 0)
        mean, rate = (lo + hi - 1) / 2, wb.shots_a_second(dex, rof)
        hit = mean * wb.attack_mult(att)
        return ('<p class="note">For example, a Wizard with the %s, which does %d&ndash;%d a shot, %d attack and %d dexterity, against %d '
                'defense: %s on average &times; %s = %d a shot, less %d is %d. Times %d shots and %s volleys a second, that\'s about '
                '<b>%s DPS</b>.</p>' % (
                    self.esc(it["name"]), lo, hi, att, dex, DEFENSE, wb.Balance.fmt(mean), wb.Balance.fmt(wb.attack_mult(att)), round(hit),
                    DEFENSE, round(hit) - DEFENSE, n, wb.Balance.fmt(rate), "{:,}".format(round(dps(v, att, dex)))))
