"""The wiki's Community Goals page tables (website/wiki/community-goals.md): the goals that can come
up, their tiers and Overdrive levels, read from the game's own data
(source/Shared/resources/data/community.json, which the world server's CommunityGoals reads), so
the page stays true when the goals are tuned. build_wiki.py calls it for {{gen:community_*}} and
{{v:community_*}}.
"""
import json
import os

import wiki_data as wd
from wiki_quests import esc

PATH = os.path.join(wd.ROOT, "source", "Shared", "resources", "data", "community.json")
# the tiers' colours in the game's window: Spark, Flame, Blaze, Inferno
TIER_COLORS = ["#FFC65C", "#FFA36B", "#FF7A3D", "#FF3D5A"]
OVERDRIVE_COLOR = "#FFC65C"


def load():
    with open(PATH, encoding="utf-8") as f:
        return json.load(f)


def roman(n):
    out = ""
    for v, r in ((10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")):
        while n >= v:
            out += r
            n -= v
    return out


class Community:
    def __init__(self, gen):
        self.gen = gen
        self.c = load()

    def tier_names(self):
        return self.c.get("tierNames", ["Spark", "Flame", "Blaze", "Inferno"])

    def bonus_name(self):
        return self.c.get("bonusName", "Overdrive")

    def bonus_tiers(self):
        return self.c.get("bonusTiers", 8)

    def bonus_step(self):
        return self.c.get("bonusStep", 0.25)

    def tier_label(self, t):
        names = self.tier_names()
        name = names[t] if t < len(names) else "Tier %d" % (t + 1)
        return '<b style="color:%s">%s</b>' % (TIER_COLORS[min(t, len(TIER_COLORS) - 1)], esc(name))

    def overdrive_label(self, text=None):
        return '<b style="color:%s">%s</b>' % (OVERDRIVE_COLOR, esc(text or self.bonus_name()))

    def tiers(self):
        """The tiers (where each is reached), the Overdrive levels past the goal, and the top's
        prize."""
        shares = self.c.get("tierShares", [0.25, 0.5, 0.75, 1])
        rows = []
        for t, share in enumerate(shares):
            rows.append("<tr><td>%s</td><td>%d%% of the goal</td><td>Its own rewards, for everyone who helped</td></tr>" % (self.tier_label(t), round(share * 100)))
        step = round(self.bonus_step() * 100)
        last = round((1 + self.bonus_step() * self.bonus_tiers()) * 100)
        rows.append("<tr><td>%s</td><td>Every %d%% more past the goal, %s to %s (%d%%)</td><td>The goal's bonus again, each level, for everyone who helped</td></tr>"
                    % (self.overdrive_label("%s I to %s" % (self.bonus_name(), roman(self.bonus_tiers()))), step,
                       roman(1), roman(self.bonus_tiers()), last))
        rows.append("<tr><td><b>Top %d</b></td><td>The goal's top contributors, once it ends</td><td>The goal's top prize</td></tr>"
                    % self.c.get("topCount", 3))
        return ('<div class="table-wrap"><table><thead><tr><th>Tier</th><th>Reached at</th><th>Gives</th></tr></thead>'
                "<tbody>%s</tbody></table></div>" % "".join(rows))

    def values(self):
        c = self.c
        adapt = c.get("adapt", {})
        return {
            "community_slots": c.get("slots", 3), "community_top": c.get("topCount", 3),
            "community_claim_weeks": c.get("claimWeeks", 1),
            "community_early_hours": "{:g}".format(c.get("early", {}).get("minHours", 6)),
            "community_early_step": "{:g}".format(c.get("early", {}).get("maxStep", 2)), "community_goals": len(c["goals"]),
            "community_bonus_name": self.bonus_name(), "community_bonus_levels": self.bonus_tiers(),
            "community_bonus_step": round(self.bonus_step() * 100),
            "community_bonus_max": round((1 + self.bonus_step() * self.bonus_tiers()) * 100),
            "community_bonus_last": roman(self.bonus_tiers()),
            "community_adapt_target": round(adapt.get("target", 1.2) * 100),
            "community_adapt_up": round((adapt.get("maxStep", 1.35) - 1) * 100),
            "community_adapt_down": round((1 - adapt.get("minStep", 0.75)) * 100),
            "community_announce": c.get("announceFrom", "legendary").capitalize(),
        }
