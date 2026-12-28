"""Damage by tier for the wiki, from the game's data: {{gen:class-dps}} on the Classes page (each
class's damage a second with each tier of its weapon and the same tier of its armor, at its highest
Attack and Dexterity, against a target with 50 defense) and the DPS calculator (tools/wiki_dps.py).

The formulas are the world server's (StatsManager): a shot's damage is its roll (MinDamage up to
MaxDamage - 1, ClientRandom.NextIntRange) times 0.5 + 1.5 * Attack / 75; shots a second are
(0.0015 + 0.0065 * Dexterity / 75) * 1000 * RateOfFire; a monster takes the damage less its defense
but at least a tenth (DamageWithDefense), a player at least 15% (GetDefenseDamage).
"""
import wiki_data as wd

ATT, DEF, SPD, DEX, HP = 20, 21, 22, 28, 0
TARGET_DEF = 50
TIERS = range(0, 15)        # weapons: T0-T14


def stats(it):
    out = {}
    for a in it["el"].findall("ActivateOnEquip"):
        if (a.text or "").strip() == "IncrementStat":
            s = wd._int(a.get("stat"), -1)
            out[s] = out.get(s, 0) + wd._int(a.get("amount"), 0)
    return out


def weapon(it):
    """(min, max, shots, rate of fire, range, ignores defense) of an item that shoots, or None."""
    el = it["el"]
    p = el.find("Projectile")
    if p is None:
        return None
    lo = wd._int(wd._text(p, "MinDamage") or wd._text(p, "Damage"), 0)
    hi = wd._int(wd._text(p, "MaxDamage") or wd._text(p, "Damage"), lo)
    speed, life = float(wd._text(p, "Speed") or 0), float(wd._text(p, "LifetimeMS") or 0)
    return (lo, hi, wd._int(wd._text(el, "NumProjectiles"), 1), float(wd._text(el, "RateOfFire") or 1), speed * life / 10000,
            p.find("ArmorPiercing") is not None)


def attack_mult(att):
    return 0.5 + att / 75 * 1.5


def shots_a_second(dex, rof):
    return (0.0015 + dex / 75 * 0.0065) * 1000 * rof


def dps(lo, hi, shots, rof, att, dex, defense=TARGET_DEF):
    """Damage a second against `defense`, every shot hitting: the mean over the server's rolls."""
    mult = attack_mult(att)
    rolls = [lo] if hi <= lo else range(lo, hi)
    per = sum(int(max(int(r * mult) * 0.1, int(r * mult) - defense)) for r in rolls) / len(rolls)
    return per * shots * shots_a_second(dex, rof)


class Balance:
    def __init__(self, gen):
        self.g, self.h = gen, gen.equip.h
        self.d = gen.d
        self.tiered = [it for it in gen.equip.items if it["group"] == "tiered" and it["tier"] >= 0]
        self.classes = [c for c in self.d.classes() if c["slots"] and c["slots"][0]]

    # --- helpers ---------------------------------------------------------------------------------
    def esc(self, s):
        return self.h.esc(s)

    def by_tier(self, slot):
        """The tiered item of each tier for a slot type: the one that drops with the tier drops, else
        the first (a joke or boss item can share a tier with the real one)."""
        out = {}
        for it in sorted(self.tiered, key=lambda i: (i["tier_loot"] is None, i["type"])):
            if it["slot"] == slot:
                out.setdefault(it["tier"], it)
        return out

    @staticmethod
    def fmt(v):
        return ("%.2f" % v).rstrip("0").rstrip(".") if isinstance(v, float) else str(v)

    def table(self, head, rows, cls="balance"):
        th = "".join('<th%s>%s</th>' % (' class="n"' if n else "", t) for t, n in head)
        return ('<div class="table-wrap wide"><table class="%s"><thead><tr>%s</tr></thead><tbody>%s</tbody></table></div>'
                % (cls, th, "".join(rows)))

    # --- tier tables -----------------------------------------------------------------------------

    # --- classes ---------------------------------------------------------------------------------
    def tier_dps(self, c):
        """{tier: (weapon, armor or None, damage a second)} for a class at its highest Attack and Dexterity,
        with each tier of its weapon and the armor of the same tier (whose Attack and Dexterity count too)."""
        att, dex = c["stats"].get("Attack", (0, 0))[1], c["stats"].get("Dexterity", (0, 0))[1]
        items = self.by_tier(c["slots"][0])
        armors = self.by_tier(c["slots"][2]) if len(c["slots"]) > 2 else {}
        out = {}
        for t in TIERS:
            it = items.get(t)
            w = weapon(it) if it else None
            if not w or not w[1]:
                continue
            s, arm = stats(it), armors.get(t)
            a = stats(arm) if arm else {}
            out[t] = (it, arm, dps(w[0], w[1], w[2], w[3], att + s.get(ATT, 0) + a.get(ATT, 0),
                                   dex + s.get(DEX, 0) + a.get(DEX, 0), 0 if w[5] else TARGET_DEF))
        return out

    def class_dps(self, used):
        head = [("Class", 0), ("Weapon", 0), ("Att", 1), ("Dex", 1)] + [("T%d" % t, 1) for t in TIERS]
        body = []
        for c in self.classes:
            slot = c["slots"][0]
            att, dex = c["stats"].get("Attack", (0, 0))[1], c["stats"].get("Dexterity", (0, 0))[1]
            by_tier, cells = self.tier_dps(c), []
            for t in TIERS:
                if t not in by_tier:
                    cells.append('<td class="n dim">&ndash;</td>')
                    continue
                it, arm, v = by_tier[t]
                cells.append('<td class="n" title="%s%s">%d</td>' % (
                    self.esc(it["name"]), " + " + self.esc(arm["name"]) if arm else "", round(v)))
            body.append('<tr><td>%s</td><td>%s</td><td class="n">%d</td><td class="n">%d</td>%s</tr>' % (
                self.esc(c["name"]), self.esc(wd.SLOT_NAMES.get(slot, "")), att, dex, "".join(cells)))
        return self.table(head, body, "balance grid")
