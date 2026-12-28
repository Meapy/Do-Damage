"""The wiki's gear pages, which tools/build_wiki.py builds with the rest: every weapon, ability, armor
and ring in the game's XML, with its sprite, its numbers and where it comes from.

- wiki/gear/<kind>.html: one page per kind of item (sword, spell, robe...; the rings are
  gear/rings.html), its items grouped as the client colours their slots: tiered (by tier),
  untiered (UT), future additions (untiered items with no source yet), unobtainable (taken out of
  the game's drops), set pieces (ST), Legendary,
  Ascended, Ethereal, rewards, admin and test items. Tabs on top lead to the four categories and the
  kinds in the one shown.
- wiki/gear/weapons.html, abilities.html and armor.html: a category's kinds.
- wiki/classes/<class>.html: one page per class, a tab each for the weapons, abilities, armor and
  rings it can use (#weapon, #ability, #armor, #ring).
- wiki/icons.css and wiki/sheets/: the client's own sprite sheets (client/src, through the Rust
  client's manifest) and a class per sheet, so each icon is a crop of its sheet.
- The landing page is the guide website/wiki/gear.md, whose {{gen:gear}} is `overview()`.
- The Pets guide (website/wiki/pets.md) takes its lists from here too, for the sprites:
  `pet_generators()` and `pet_summons()`.

A category is where the classes wear the slot type (a class's slots are weapon, ability, armor,
ring), so a Wakizashi is an ability, as it is for the Samurai.
"""
import hashlib
import math
import os
import re
import shutil
import struct

import wiki_data as wd

CATEGORIES = [("weapons", "Weapons", "Weapon", "weapon"), ("abilities", "Abilities", "Ability", "ability"),
              ("armor", "Armor", "Armor", "armor"), ("rings", "Rings", "Ring", "ring")]
GROUPS = [
    ("tiered", "Tiered", "T", "Drop from monsters all over the game, by tier: the higher the tier, the better."),
    ("untiered", "Untiered (UT)", "UT", "Each comes from particular bosses, with numbers or an effect of its own."),
    ("future", "Future additions", "UT", "Untiered items that nothing drops, sells or forges yet: they'll get a source in a later update."),
    ("unobtainable", "Unobtainable", "Unobtainable",
     "Nothing drops, sells or forges these any more. Ones players already have still work."),
    ("set", "Set pieces (ST)", "ST",
     "One piece of a set of four for one class: weapon, ability, armor and ring."),
    ("future-set", "Set pieces (ST): future additions", "ST",
     "One piece of a set of four for one class: weapon, ability, armor and ring. None of these can be found for now."),
    ("legendary", "Legendary", "Legendary", "Rare untiered items with the gold slot edge."),
    ("ascended", "Untiered (UT): Enthroned", "Enthroned",
     "Oryx the Ascended God's own gear, with the red slot edge: nothing drops it, the Divine Forge makes it from his top tier and an Ascended shard."),
    ("ethereal", "Ethereal", "Ethereal", "Rare untiered items with the gold slot edge."),
    ("reward", "Reward items", "Reward", "Given by the staff as rewards: nothing drops or sells them."),
    ("admin", "Admin items", "Admin", "Made for staff and testing."),
    ("test", "Test items", "Test", "Left in the game's data from testing."),
]
GROUP_NAMES = {g: (title, tag) for g, title, tag, _ in GROUPS}
# groups a kind's page shows even with no items in them: the kinds whose untiered items have been
# reworked, whose special items are plain untiered ones for now
REWORKED = {"legendary", "ascended", "ethereal"}
ALWAYS_SHOWN = {"Ring": REWORKED, "Dagger": REWORKED, "Bow": REWORKED, "Staff": REWORKED, "Wand": REWORKED,
                "Katana": REWORKED, "Sword": REWORKED, "abilities": REWORKED}  # a kind, or a whole category
PLURAL = {"Staff": "Staves", "Dual Blades": "Dual Blades", "Shuriken": "Shuriken", "Wakizashi": "Wakizashi",
          "Leather armor": "Leather armor", "Heavy armor": "Heavy armor", "Wings": "Wings"}
STAT = {0: "HP", 3: "MP", 20: "Att", 21: "Def", 22: "Spd", 26: "Vit", 27: "Wis", 28: "Dex"}
# the words an item's power starts with (client-rs itemtip.rs TRIGGERS), and "Every 2nd Shot"
TRIGGERS = ("On Use", "On Shoot", "On Hit", "When Hit", "On Kill", "On Ability Use", "While Held", "When Released",
            "Passive")
EVERY_NTH_SHOT = re.compile(r"^Every \d+(st|nd|rd|th) Shot$")


def is_trigger(name):
    return name in TRIGGERS or bool(EVERY_NTH_SHOT.match(name))


def tooltip_rows(el):
    """An item's own tooltip rows (its <ExtraTooltipData>), read as the client reads them:
    {"rows": [(label, [values])], "keywords": [...], "powers": [(trigger, when, text)],
    "details": [...]}. A row with no label is a sentence; one with no values a heading."""
    out = {"rows": [], "keywords": [], "powers": [], "details": []}
    extra = el.find("ExtraTooltipData")
    if extra is None:
        return out
    last_was_row = False
    for info in extra:
        if info.tag == "Keyword":
            k = (info.text or "").strip()
            if k and k not in out["keywords"]:
                out["keywords"].append(k)
            continue
        if info.tag != "EffectInfo":
            continue
        name = (info.get("name") or "").strip()
        text = (info.get("description") or "").strip()
        when = (info.get("when") or "").strip()
        if is_trigger(name):
            out["powers"].append((name, when, text))
        elif name == "Details":
            if text:
                out["details"].append(text)
        elif name and text:
            out["rows"].append((name, [text]))
            last_was_row = True
        elif text and last_was_row:
            out["rows"][-1][1].append(text)
        elif text:
            out["rows"].append(("", [text]))
        elif name:
            out["rows"].append((name, []))
            last_was_row = False
    return out


def power_head(trigger, when):
    """A power's lead: "On Hit · Dawn Blade · 10% chance"."""
    return " \u00b7 ".join(x for x in (trigger, when) if x)
STAT_ORDER = list(STAT.values())
ICON = 48  # px: 8px tiles at 6x, 16px tiles at 3x
SPECIAL_EDGE = "#FFC800"


def plural(kind):
    return PLURAL.get(kind, kind + "s")


def num(v, default=None):
    try:
        f = float(v)
    except (TypeError, ValueError):
        return default
    return "%g" % round(f, 2)


def png_size(path):
    with open(path, "rb") as f:
        head = f.read(24)
    return struct.unpack(">II", head[16:24])



# Pet levels (Shared.pets.PetLevels): a sized pet grows from level 1 to its size's last as the Pen
# Keeper feeds it, its damage from 60% of its stone's petDps to 100% (Huge pets 120%), its healing
# from its stone's petHp and petMp to 140% (Huge 160%). A Huge stone's kit counts as at least
# PetLevels.HugeFloor a second; any other pet grown to Huge does its kit times 2,000 / its size's
# (PetLevels.SizeDps), times GrownHugeShare, at level 30 (and 120%).
PET_MAX_LEVEL = {"Tiny": 10, "Small": 15, "Medium": 20, "Large": 25, "Huge": 30}
PET_SIZE_DPS = {"Tiny": 50, "Small": 125, "Medium": 250, "Large": 500, "Huge": 2000}


def _pet_top(size):
    """Its damage and healing at its last level, times level 1's kit (PetLevels.Power: only Huge
    pets go past 100% damage)."""
    return (1.2, 1.6) if size == "Huge" else (1.0, 1.4)


def _pet_effective_percent():
    """PetLevels.EffectivePercent: the share of all that every pet really does (90)."""
    try:
        with open(os.path.join(wd.SRC, "Shared", "pets", "PetLevels.cs"), encoding="utf-8-sig") as f:
            m = re.search(r"EffectivePercent\s*=\s*(\d+)", f.read())
        return int(m.group(1)) if m else 100
    except OSError:
        return 100


PET_EFFECTIVE_PERCENT = _pet_effective_percent()
PET_EFFECTIVENESS = PET_EFFECTIVE_PERCENT / 100


def _pet_levels_number(name, default):
    """A number PetLevels.cs sets (`HugeFloor = 1500`, `GrownHugeShare = 0.6f`)."""
    try:
        with open(os.path.join(wd.SRC, "Shared", "pets", "PetLevels.cs"), encoding="utf-8-sig") as f:
            m = re.search(r"\b%s\s*=\s*([\d.]+)" % name, f.read())
        return float(m.group(1)) if m else default
    except OSError:
        return default


PET_HUGE_FLOOR = _pet_levels_number("HugeFloor", 0)
PET_GROWN_HUGE_SHARE = _pet_levels_number("GrownHugeShare", 0)


def _pet_kit(size, dps):
    """Its kit's damage a second as its level counts it: a Huge stone's at least the floor."""
    return max(dps, PET_HUGE_FLOOR) if size == "Huge" and dps > 0 else dps


def _pet_grown_huge(size, dps):
    """What a pet of this size does at level 30 grown to Huge (PetLevels.DamageScale), really."""
    if size not in PET_SIZE_DPS or size == "Huge" or not dps:
        return 0
    return _pet_round(dps * 1.2 * PET_SIZE_DPS["Huge"] / PET_SIZE_DPS[size] * PET_GROWN_HUGE_SHARE * PET_EFFECTIVENESS)


def _pet_effective(n):
    """A heal or a bleed as the pet really does it (PetLevels.Effective: halves up, in whole numbers)."""
    return (n * PET_EFFECTIVE_PERCENT + 50) // 100


def _pet_round(x):
    """C#'s Math.Round: halves to even, as Python's round."""
    return int(round(x))


def _heal_row(amount, what, ms, grown=None):
    """A pet's heal as a row of its card's healing block: ('HP', '<b>10-60</b> every 3s
    &middot; <b>12</b> a second') for "10-60" (or "76") each time, every `ms`; None when it
    doesn't heal that. `grown`: what one heal comes to at its last level (shown after an arrow)."""
    nums = [int(x) for x in re.findall(r"\d+", amount or "")][:2]
    if not nums or not any(nums):
        return None
    value = "<b>%s</b>" % "&ndash;".join(str(n) for n in nums)
    if grown:
        value += " &rarr; <b>%d</b>" % grown
    if ms > 0:
        per_second = sum(nums) / len(nums) / (ms / 1000)
        value += ' every %gs <span class="sep">&middot;</span> <b>%s</b> a second' % (
            ms / 1000, "%.0f" % per_second if per_second >= 1 else "%.1f" % per_second)
    return what, value

class Gear:
    """`h` is build_wiki itself, for its helpers (slugify, esc, pct, who, unique, HIDDEN_MONSTER)."""

    def __init__(self, gen, h):
        self.gen, self.h, self.d = gen, h, gen.d
        self.items = self.d.gear()
        self.set_boxes = wd.mystery_sets()
        self.classes = self.d.classes()
        self.shop = {}
        for shop, item, price, currency in wd.shop_items():
            self.shop.setdefault(item, []).append((shop, price, currency))
        self._edges = self._edge_colours()
        # the kinds of each category, in the order the classes wear them
        self.kinds = {c[0]: [] for c in CATEGORIES}
        cat_of = {}
        for it in self.items:
            cat_of.setdefault(it["slot"], it["category"])
        for c in self.classes:
            for t in c["slots"]:
                if t in cat_of and t not in self.kinds[cat_of[t]]:
                    self.kinds[cat_of[t]].append(t)
        for t in sorted(cat_of):
            if t not in self.kinds[cat_of[t]]:
                self.kinds[cat_of[t]].append(t)
        self.wearers = {}
        for c in self.classes:
            for t in c["slots"]:
                self.wearers.setdefault(t, []).append(c)
        self.tier_loot = self._tier_loot()
        self.starts = {}
        self.gear_gives = {}
        for c in self.classes:
            for s in c["start"]:
                if s:
                    self.starts.setdefault(s, []).append(c["name"])
            for t in c["slots"]:
                g = self.d.gear_items(t)
                if g:
                    self.gear_gives.setdefault(g["id"], []).append(c["name"])
        # the forge's own recipes for untiered items (not the two-of-the-tier-below chains)
        self.forged = {}
        for r in self.gen.forge:
            if not r["chain"]:
                self.forged.setdefault(r["result"], []).append(r)
        # untiered items and set pieces with no source yet are future additions
        for it in self.items:
            if it["group"] in ("untiered", "set") and not self.sources(it):
                it["group"] = "future" if it["group"] == "untiered" else "future-set"
        self.by_slot = {}
        for it in self.items:
            self.by_slot.setdefault(it["slot"], []).append(it)
        order = [g for g, _, _, _ in GROUPS]
        for lst in self.by_slot.values():
            lst.sort(key=lambda it: (order.index(it["group"]), it["tier"] if it["group"] == "tiered" else 0,
                                     it["doomed"], it["name"].lower()))
        self.sheets = {}  # sheet name -> (css class, file, tile w, tile h, sheet w, sheet h)
        self.href = {}    # item id -> its place on its kind's page, from the wiki's root
        for slot, lst in self.by_slot.items():
            used = set()
            for it in lst:
                it["anchor"] = self._anchor(it["id"], used)
                self.href[it["id"]] = "gear/%s#%s" % (self.kind_file(slot), it["anchor"])

    # --- names and places ---------------------------------------------------------------------
    def _anchor(self, oid, used):
        a = base = "i-" + self.h.slugify(oid)
        n = 2
        while a in used:
            a, n = "%s-%d" % (base, n), n + 1
        used.add(a)
        return a

    def kind_name(self, slot):
        return wd.SLOT_NAMES[slot]

    def kind_file(self, slot):
        cat = self.by_slot[slot][0]["category"]
        if len(self.kinds[cat]) == 1:
            return cat + ".html"
        return self.h.slugify(self.kind_name(slot)) + ".html"

    def category_file(self, cat):
        kinds = self.kinds[cat]
        return self.kind_file(kinds[0]) if len(kinds) == 1 else cat + ".html"

    def class_file(self, c):
        return self.h.slugify(c["name"]) + ".html"

    def _edge_colours(self):
        """The slot edge colours from the client (wiki_data.tier_colours)."""
        tiers, out = [], {}
        for label, colour in wd.tier_colours():
            m = re.match(r"Tier (\d+) to (\d+)", label)
            if m:
                tiers.append((int(m.group(1)), int(m.group(2)), colour))
            elif re.match(r"Tier (\d+) and up", label):
                out["top"] = colour
            elif "(ST)" in label:
                out["set"] = colour
            elif "(UT)" in label:
                out["untiered"] = colour
            elif label == "Ascended items":
                out["ascended"] = colour
            else:
                out["special"] = colour
        out["tiers"] = tiers
        return out

    def edge(self, it):
        e = self._edges
        if it["group"] == "tiered" or (it["group"] == "unobtainable" and it["tier"] >= 0):
            for lo, hi, c in e["tiers"]:
                if lo <= it["tier"] <= hi:
                    return c
            return e.get("top", SPECIAL_EDGE)
        if it["group"] in ("set", "untiered", "ascended"):
            return e.get(it["group"], SPECIAL_EDGE)
        if it["group"] == "future-set":
            return e.get("set", SPECIAL_EDGE)
        if it["group"] in ("test", "future", "reward"):
            return e.get("untiered", SPECIAL_EDGE)
        return e.get("special", SPECIAL_EDGE)

    def tag(self, it):
        if it["group"] == "tiered":
            return "T%d" % it["tier"]
        return GROUP_NAMES[it["group"]][1]

    # --- where items come from ----------------------------------------------------------------
    def _tier_loot(self):
        """{(item type, tier): [monster, ...]}: who drops which tier, weakest first."""
        out = {}
        for m in self.d.monsters():
            if self.h.HIDDEN_MONSTER.search(m):
                continue
            for kind, what, _ in self.d.drops(m):
                if kind == "tier":
                    lst = out.setdefault(what, [])
                    if m not in lst:
                        lst.append(m)
        for lst in out.values():
            lst.sort(key=lambda m: (self.d.objects.get(m, {}).get("hp", 0), m))
        return out

    def sources(self, it):
        """What says where the item comes from: [(label, html)]."""
        h, d, oid = self.h, self.d, it["id"]
        rows = []
        drops = h.unique([(m, c) for m, c in self.gen.idx.get(oid, []) if not h.HIDDEN_MONSTER.search(m) and c], d)
        if drops:
            names = ["%s (%s)" % (h.esc(h.who(d, m)), h.pct(c)) for m, c in drops[:4]]
            if len(drops) > 4:
                names.append("%d more" % (len(drops) - 4))
            rows.append(("Drops from", ", ".join(names)))
        for box, pieces in self.set_boxes.items():
            if oid in pieces:
                rows.append(("Out of", "%s, which gives one of %d pieces" % (h.esc(d.name(box)), len(pieces))))
        if it["tier_loot"]:
            ms = self.tier_loot.get((it["tier_loot"], it["pool_tier"]), [])
            names = []
            for m in ms:
                n = h.who(d, m)
                if n not in names:
                    names.append(n)
            if len(names) == 1:
                rows.append(("Tier loot", h.esc(names[0])))
            elif names:
                rows.append(("Tier loot", "%d monsters, such as %s" % (len(names), h.esc(", ".join(names[:3])))))
        for shop, price, currency in self.shop.get(oid, []):
            rows.append(("Shop", "<code>/shop %s</code>, %d %s" % (h.esc(shop), price, h.esc(currency))))
        if oid in self.gen.bazaar:
            price, shop = self.gen.bazaar[oid]
            rows.append(("Shop", "Nexus Bazaar (%s), %d fame" % (h.esc(shop), price)))
        if oid in self.gen.elder_keys:
            rows.append(("Shop", "Nexus Bazaar (Elder Keys) or <code>/shop elderkeys</code>, %d gold" % self.gen.elder_keys[oid]))
        any_done = False
        for r in self.forged.get(oid, []):
            # an Ascended item from any item of a tier and kind: one line for all its recipes
            if r.get("ascended") and r["ascended"]["any"]:
                if not any_done:
                    kind, tier = r["ascended"]["any"]
                    shards = len(r["items"]) - 1
                    rows.append(("Divine Forge", "any %s%s + %s%s, %s fame" % (
                        "" if tier is None else "tier %d " % tier, h.esc(kind.lower()),
                        "%d &times; " % shards if shards > 1 else "", h.esc(d.name(r["items"][1])),
                        "{:,}".format(r["fame"]))))
                    any_done = True
                continue
            counts = {}
            for i in r["items"]:
                counts[i] = counts.get(i, 0) + 1
            items = " + ".join(("%d &times; " % n if n > 1 else "") + h.esc(d.name(i)) for i, n in counts.items())
            rows.append(("Divine Forge", "%s, %s fame%s" % (items, "{:,}".format(r["fame"]),
                                                             " (needs a Forge Amulet)" if r["advanced"] else "")))
        # a realm event's signature line (tools/build_realm_lines.py): the Realmforge makes its UT
        # from the event's core and its Realmforged item from the UT, in one of two forms
        line = it["el"].find("RealmLine")
        if line is not None:
            prices = self.gen.realm_prices()
            if it["el"].find("Realmforged") is None:
                cores, stone, fame = prices["ut"]
                rows.append(("Realmforge", "%d &times; %s + %d &times; Realmstone, %s fame" % (
                    cores, h.esc(d.name(line.get("core"))), stone, "{:,}".format(fame))))
            else:
                cores, stone, fame = prices["forged"]
                rows.append(("Realmforge", "%s + %d &times; %s + %d &times; Realmstone, %s fame" % (
                    h.esc(d.name(line.get("ut"))), cores, h.esc(d.name(line.get("core"))), stone, "{:,}".format(fame))))
                for f in it["el"].findall("RealmForm"):
                    rows.append(("Form", "<b>%s</b>: %s <i>At rank III: %s</i>" % (
                        h.esc(f.get("name", "")), h.esc((f.text or "").strip()), h.esc(f.get("awakened", "")))))
        if oid in self.starts:
            rows.append(("Starting gear", h.esc(", ".join(self.starts[oid]))))
        if oid in self.gear_gives:
            rows.append(("<code>/gear</code>", "Gives it to the " + h.esc(", ".join(self.gear_gives[oid]))))
        return rows

    # --- what items do ------------------------------------------------------------------------
    def numbers(self, it):
        """The item's main numbers: [html]."""
        el = it["el"]
        out = []
        proj = el.find("Projectile")
        acts = [(a.text or "").strip() for a in el.findall("Activate")]
        weapon = it["category"] == "weapons"
        if proj is not None and (weapon or any(a in ("Shoot", "BulletNova", "BulletCreate") for a in acts)):
            lo = wd._int(wd._text(proj, "MinDamage") or wd._text(proj, "Damage"), 0)
            hi = wd._int(wd._text(proj, "MaxDamage") or wd._text(proj, "Damage"), lo)
            shots = wd._int(wd._text(el, "NumProjectiles"), 1)
            # a volley that gives each shot its own projectile (<VolleyProjectiles>1,0,1</...>, the
            # Platinum Sword's slash between two shards): each kind's damage, and what it inflicts
            # when that isn't the same for all of them
            volley = [wd._int(v.strip(), 0) for v in (wd._text(el, "VolleyProjectiles") or "").split(",") if v.strip()]
            kinds = {(p.get("id") or "0").strip(): p for p in el.findall("Projectile")}
            look = lambda p: (wd._text(p, "MinDamage"), wd._text(p, "MaxDamage"), wd._text(p, "Damage"),
                              [(c.text, c.get("duration")) for c in p.findall("ConditionEffect")])
            used = [kinds.get(str(v), kinds.get("0")) for v in volley]
            if hi and len(volley) > 1 and any(look(p) != look(used[0]) for p in used if p is not None):
                order, counts = [], {}
                for n in range(shots):
                    k = str(volley[min(n, len(volley) - 1)])
                    k = k if k in kinds else "0"
                    if k not in counts:
                        order.append(k)
                    counts[k] = counts.get(k, 0) + 1
                order.sort(key=lambda k: (k != "0", k))
                segs = []
                for k in order:
                    p = kinds[k]
                    plo = wd._int(wd._text(p, "MinDamage") or wd._text(p, "Damage"), 0)
                    phi = wd._int(wd._text(p, "MaxDamage") or wd._text(p, "Damage"), plo)
                    d = "%d&ndash;%d" % (plo, phi) if plo != phi else "%d" % plo
                    inflicts = ", ".join("%s %ss" % ((c.text or "").strip(), num(c.get("duration"), "?"))
                                         for c in p.findall("ConditionEffect"))
                    if k != "0" and inflicts:
                        d += ' <span class="dim">(%s)</span>' % self.h.esc(inflicts)
                    segs.append(("%d &times; " % counts[k] if counts[k] > 1 else "") + d)
                out.append("Damage <b>%s</b>" % " + ".join(segs))
            elif hi:
                dmg = "%d&ndash;%d" % (lo, hi) if lo != hi else "%d" % lo
                out.append("Damage <b>%s</b>%s" % (dmg, " &times; %d" % shots if shots > 1 else ""))
            speed = float(wd._text(proj, "Speed") or 0)
            life = float(wd._text(proj, "LifetimeMS") or 0)
            if speed and life:
                out.append("Range <b>%g</b>" % round(speed * life / 10000, 1))
            rof = float(wd._text(el, "RateOfFire") or 1)
            if weapon and abs(rof - 1) > 1e-6:
                out.append("Rate of fire <b>%d%%</b>" % round(rof * 100))
            flags = [w for tag, w in (("MultiHit", "hits several"), ("PassesCover", "past obstacles"),
                                      ("ArmorPiercing", "ignores defense")) if proj.find(tag) is not None]
            for c in proj.findall("ConditionEffect"):
                flags.append("%s %ss" % ((c.text or "").strip(), num(c.get("duration"), "?")))
            bleed = proj.find("Bleed")
            if bleed is not None:
                flags.append("bleeds %s over %ss" % ((bleed.text or "").strip(), num(bleed.get("duration"), "?")))
            if flags:
                out.append('<span class="dim">%s</span>' % self.h.esc(", ".join(flags)))
        mp = wd._text(el, "MpCost")
        if mp:
            out.append("MP <b>%s</b>" % self.h.esc(mp))
        cd = num(wd._text(el, "Cooldown"))
        if cd and el.find("Usable") is not None:
            out.append("Cooldown <b>%ss</b>" % cd)
        return out

    def on_equip(self, it):
        stats = {}
        for a in it["el"].findall("ActivateOnEquip"):
            if (a.text or "").strip() == "IncrementStat":
                s = STAT.get(wd._int(a.get("stat"), -1))
                if s:
                    stats[s] = stats.get(s, 0) + wd._int(a.get("amount"), 0)
        return ", ".join("%+d %s" % (stats[s], s) for s in STAT_ORDER if stats.get(s))

    # a tome's own buffs reach the players around the priest too, as far as its heal reaches
    # (Player.UseItem.cs, ShareTomeCondition); its drawbacks stay on the priest
    NEGATIVE = {"Slowed", "Paralyzed", "Weak", "Stunned", "Confused", "Blind", "Quiet", "ArmorBroken",
                "Bleeding", "Dazed", "Sick", "Drunk", "Hallucinating", "Hexed", "Curse", "Unstable"}

    def tome_share_range(self, it):
        if wd._text(it["el"], "SlotType") != "4":
            return 0
        return max([float(a.get("range") or 0) for a in it["el"].findall("Activate")
                    if (a.text or "").strip() in ("HealNova", "ConditionEffectAura",
                                                 "ClearConditionEffectAura", "RemoveNegativeConditions")]
                   or [0])

    def effects(self, it):
        out = []
        share = self.tome_share_range(it)
        for a in it["el"].findall("Activate"):
            t = self.effect(a, share)
            if t and t not in out:
                out.append(t)
        # a plane walk (a teleport that makes you invisible) waits until you've been seen for half a
        # second (Player.UseItem.cs, PlaneWalks); not an Empowered boss's item (the Planar Rift)
        acts = it["el"].findall("Activate")
        if (it["el"].find("RelicPower") is None
                and any((a.text or "").strip() == "Teleport" for a in acts)
                and any((a.text or "").strip() == "ConditionEffectSelf" and a.get("effect") == "Invisible" for a in acts)):
            out.append("only usable once you've been visible for 0.5s")
        return "; ".join(out)

    def effect(self, a, share=0):
        e = (a.text or "").strip()
        g = a.get
        if g("ignoreOnTooltip") in ("true", "True"):
            return None

        def n(k, default="?"):
            return num(g(k), default)

        def within(k="range"):
            return " within %s tiles" % n(k) if g(k) else ""
        cond = " and %s for %ss" % (g("condEffect"), n("condDuration")) if g("condEffect") else ""
        name = self.d.name(g("objectId")) if g("objectId") else ""
        stat = STAT.get(wd._int(g("stat"), -1), "stat")
        if e == "HealNova":
            return "heals %s HP%s" % (n("amount"), within())
        shared = " to you and allies within %s tiles" % num(share) if share else ""
        if e == "ConditionEffectSelf":
            if g("effect") in self.NEGATIVE:
                shared = ""
            effect = g("effect") or "an effect"
            # a tome's Speedy is Swift, half Speedy's speed boost (the server's SelfCondition)
            if share and effect == "Speedy":
                effect = "Swift (half Speedy's speed boost)"
            return "%s for %ss%s" % (effect, n("duration"), shared)
        if e == "ConditionEffectAura":
            return "%s for %ss to allies%s" % (g("effect") or "an effect", n("duration"), within())
        if e == "GenericActivate":
            who = "enemies" if (g("target") or "").lower().startswith("enem") else "allies"
            return "%s for %ss to %s%s" % (g("effect") or "an effect", n("duration"), who, within())
        if e == "StatBoostSelf":
            amount = wd._int(g("amount"))
            return "%+d %s for %ss%s" % (amount, stat, n("duration"), shared if amount > 0 else "")
        if e == "StatBoostAura":
            return "%+d %s for %ss to allies%s" % (wd._int(g("amount")), stat, n("duration"), within())
        if e == "VampireBlast":
            heal = ", heals %s HP" % n("heal") if g("heal") else ""
            return "%s damage%s%s%s" % (n("totalDamage"), within("radius"), cond, heal)
        if e == "Trap":
            return "a trap: %s damage%s%s" % (n("totalDamage"), within("radius"), cond)
        if e == "PoisonGrenade":
            # its splash where it lands (impactDamage), then its poison
            parts = []
            if wd._int(g("impactDamage")):
                parts.append("%s on impact" % n("impactDamage"))
            if wd._int(g("totalDamage")):
                parts.append("%s damage over %ss" % (n("totalDamage"), n("duration", "3")))
            return "poison: %s%s%s" % (" and ".join(parts) or "no damage", within("radius"), cond)
        if e == "StasisBlast":
            return "stasis for %ss" % n("duration")
        if e == "ArmorShred":
            return "-%s%% defense for %ss to enemies%s" % (n("amount"), n("duration"), within("radius"))
        if e == "OvercapStat":
            return "%+d %s past your class's highest, once maxed (up to 5 of these)" % (wd._int(g("amount")), stat)
        if e == "Decoy":
            return "a decoy for %ss" % n("duration")
        if e == "MultiDecoy":
            return "%s decoys for %ss" % (n("amount"), n("duration"))
        if e == "Teleport":
            return "teleports you" + (" up to %s tiles" % n("maxDistance") if g("maxDistance") else "")
        if e == "Lightning":
            return "lightning: %s damage to up to %s enemies%s" % (n("totalDamage"), n("maxTargets"), cond)
        if e == "BulletNova":
            return "a ring of %s shots" % n("numShots", "20")
        if e == "BulletCreate":
            return "%s shots" % n("numShots", "1")
        if e == "Shoot":
            return "fires its shot"
        if e == "Ward":
            burst = (", and when it breaks, %s damage to enemies within %s tiles" % (n("totalDamage"), n("radius"))
                     if g("totalDamage") else "")
            return "a ward of %s HP over you and allies%s for %ss (wisdom adds to it)%s" % (
                n("amount"), within(), n("duration"), burst)
        if e == "Forcefield":
            return "a forcefield: %s%% less damage taken%s for %ss" % (n("amount"), within(), n("duration"))
        if e == "TomeDamage":
            return "%s damage%s" % (n("totalDamage"), within())
        if e == "SamuraiAbility":
            return "%s damage%s" % (n("totalDamage"), within("radius"))
        if e == "DazeBlast":
            return "dazes enemies" + within("radius")
        if e == "ShurikenAbility":
            # a held ability (the ninja stars): its effect while the key is held, thrown on release
            return "hold for %s (draining mana); let go to throw it" % (g("effect") or "Speedy")
        if e == "RemoveNegativeConditions":
            return "removes bad effects" + within()
        if e == "ClearConditionEffectAura":
            return "clears %s%s" % (g("effect") or "effects", within())
        def ally_shots():
            # a summon's or turret's shots, which the port writes on the activate (allyDamage,
            # allyShots, allyMs)
            dmg, ms = g("allyDamage"), float(g("allyMs") or 0)
            if not dmg or ms <= 0:
                return ""
            lo, _, hi = dmg.partition("-")
            count = int(float(g("allyShots") or 1))
            mean = (float(lo) + float(hi or lo)) / 2
            return ", %s%s every %ss (%d a second)" % (dmg, " x%d" % count if count > 1 else "", "%g" % (ms / 1000),
                                                     round(mean * count * 1000 / ms))

        if e == "BuildTower":
            if not g("allyMs"):
                return "builds a turret" + (" for %ss" % n("duration") if g("duration") else "") + ally_shots()
            # a Mechanic's turret (Turret.cs): built where you aim, up to `amount` at once, with
            # `hp` health worn down over `duration` (allies heal and buff it), faster with its
            # Mechanic within 7 tiles (LINK_RANGE, OVERCLOCK_PERCENT), its shots weaker past 3 tiles
            # (FALLOFF_NEAR, FALLOFF_FLOOR), and it blows up when its health runs out (totalDamage
            # within radius)
            return ("builds a turret with %s HP where you aim (up to %s tiles away)%s, its health wearing down "
                    "over %ss unless allies heal it; up to %s at once, firing half again as often while you're "
                    "within 7 tiles, its shots falling off past 3 tiles to half at their farthest; it blows up "
                    "when its health runs out: %s damage within %s tiles"
                    % (n("hp", "600"), n("range"), ally_shots(), n("duration"), n("amount"), n("totalDamage"), n("radius")))
        if e == "TidePearl":
            # a Druid's pearl (TidePearl.cs, Player.TidePearls.cs): thrown where you aim, a splash
            # within 2 tiles (PearlSplashRadius), a pool pulsing every half second (PULSE_MS,
            # slowing, past defense), then home along a lane 1.1 tiles either side
            # (PearlRecallWidth), healing a fifth more per enemy struck, at most double
            # (PearlStruckPercent, PearlStruckMax)
            heal = (", mending allies in it %s HP a pulse" % n("pulseHeal")) if g("pulseHeal") else ""
            return ("throws a pearl where you aim (up to %s tiles away): %s damage within 2 tiles where it lands, "
                    "then a tide pool reaching %s tiles round it for %ss, every half second %s damage to the enemies in it "
                    "(past their defense, slowing them)%s; then it rushes home, %s damage to every enemy on its "
                    "way, and heals you %s HP, a fifth more for each enemy it struck (up to double); up to %s out "
                    "at once, a new one calling the oldest home"
                    % (n("range", "8"), n("impactDamage"), n("radius"), n("duration"), n("pulseDamage"), heal,
                       n("totalDamage"), n("amount"), n("pearls", "1")))
        if e == "FlowStrike":
            # a Monk's fountain (Player.Flow.cs): a dash to where you aim, stopping short of a wall,
            # striking within 1.2 tiles of the way (FlowPathWidth), then a burst and a heal a fifth
            # more for each Chi spent (ChiPercent); all five Chi: Armor Broken and Berserk; Invulnerable
            # while flowing (FlowGuardMs), a Chi back for each enemy on the way, up to two (ChiEcho)
            return ("flows to where you aim (up to %s tiles), %s damage to every enemy on the way, then bursts where "
                    "you land: %s damage within %s tiles and %s HP to you and allies within %s tiles, a fifth more "
                    "for each Chi spent (every third punch that lands builds one, up to five); with all five, the "
                    "enemies are Armor Broken for 3s and you go Berserk for 4s; you can't be hurt while you flow, and each enemy struck on the way gives back a Chi, up to two"
                    % (n("maxDistance", "6"), n("totalDamage"), n("impactDamage"), n("radius"), n("amount"), n("range")))
        if e == "BladeArts":
            # a Blademaster's jacket (Player.BladeArts.cs): the art by the walk against the aim
            # (toward within 60 degrees, away past 120), WhirlRadius, PartingRadius, StillPercent,
            # ArtMomentMs, the chain's ChainMs and ChainLinks; the jacket's other effects wait for the third
            still = int(float(g("impactDamage") or 0) * 1.6)
            return ("cuts with both blades, past defense, the cut chosen by how you walk. Toward your aim: the Gale Cut, "
                    "crossed blades of wind flying %s tiles, %s damage to every enemy in the way. Sideways: the Whirl "
                    "Cut, %s damage within 3.2 tiles of you, and you're Armored for 1.5s. Away: the Parting Cut, %s "
                    "damage within 2.2 tiles of your aim, and you're Speedy for 1.5s. Standing still: the Still Cut, %d "
                    "damage to the enemy nearest your aim. Three different cuts, each within 4s of the last, open "
                    "Thousand Cuts where you aim: %s damage within %s tiles%s; the same cut twice starts the "
                    "chain again%s"
                    % (n("maxDistance"), n("impactDamage"), n("impactDamage"), n("impactDamage"), still,
                       n("totalDamage"), n("radius"), ", and they carry you there" if g("carry") == "true" else "",
                       ". What follows comes only with Thousand Cuts"))
        if e == "DrawGlyph":
            # an Adept's quill (Player.Glyph.cs): GlyphMax, GlyphStepPercent, GlyphKnotPercent,
            # GlyphMinLine, GlyphSlowMs and GlyphBreakMs; an untiered one's twist is its EffectInfo
            count = int(n("glyphs", "3"))
            return ("leaves a line of light where you run for %ss, its last %s tiles, and makes you Speedy. Cross your "
                    "own line, with at least 7 tiles of it in the loop, and it closes into a glyph: %s damage to every "
                    "enemy inside, Slowed for 1.5s. Up to %s glyphs in one line, each hitting %s%% harder than the "
                    "first; the %s is the Grand Glyph, which leaves its enemies Armor Broken for 3s. If you close "
                    "none in time, the line ties itself off for 60%% of the damage. Teleporting breaks it"
                    % (n("duration"), n("maxDistance"), n("impactDamage"), {3: "three", 5: "five"}.get(count, count),
                       n("step", "30"), {3: "third", 5: "fifth"}.get(count, "last")))
        if e == "Judgement":
            # a Vaelith's wings (Player.Judgement.cs): folded `duration`, Invulnerable the first
            # `invuln`, then `guardPercent` off each hit (after Frontline); every blow caught (up to
            # ReturnMax, 12, the hardest kept) thrown back at its dealer for `reflectPercent` of its
            # damage, at most ReturnCap (4) lances' worth; then a burst and the lances fanned
            # towards the cast's aim
            return ("folds your wings round you for %ss: nothing hurts you for the first %ss, then every hit takes "
                    "%s%% less; they catch every shot or touch that strikes them (up to 12, the hardest kept). Then "
                    "they fly open: %s damage within %s tiles, %s lances fly where you aimed, %s damage each to "
                    "every enemy in their way, up to %s tiles, and every blow caught is thrown back at whoever "
                    "dealt it for %s%% of its damage (at most %s)"
                    % (n("duration"), n("invuln"), n("guardPercent"), n("impactDamage"), n("radius"),
                       n("blades", "3"), n("lanceDamage"), n("maxDistance", "7.5"), n("reflectPercent"),
                       int(float(g("lanceDamage") or 0)) * 4))
        if e == "Ballad":
            # a Bard's lute (Player.Ballad.cs): a beat every BeatMs (0.75s), each Inspiring allies
            # within `range` (InspiredSpeed, 125%) and pulsing `pulseDamage` within `radius`; a note
            # played again on the beat (NoteMp, judged PerfectMs / GoodMs, a Good GoodPercent) fires
            # `noteDamage` up to `maxDistance` and raises the Crescendo (CrescendoMax, ResonanceStep
            # 5% further a step, `harmony` Attack and Dexterity a step for HarmonyMs); in time at the
            # top, the Finale (FinaleScale, `amount`, Berserk `condDuration`)
            beats = max(1, round(float(g("duration") or 0) * 1000 / 750))
            finale = ("%s damage within %g tiles, " % (n("impactDamage"), float(g("radius") or 0) * 1.6)
                      if float(g("impactDamage") or 0) > 0 else "")
            return ("strikes up a song of %d beats, one every 0.75s: on each, allies within %s tiles are Inspired "
                    "(their shots fly 25%% further) and enemies within %s tiles take %s damage. Use it again on "
                    "the beat (10 MP) to play a note: %s damage where you aim, up to %s tiles (60%% if a little "
                    "off the beat), and a step of the Crescendo, up to 4: each step sends allies' shots 5%% further "
                    "still and gives them +%s Attack and Dexterity; a note off the beat loses a step. A note in "
                    "time at the top plays the Finale: %sallies healed %s HP and Berserk for %ss, their shots at "
                    "full reach for at least 3s, and the song ends"
                    % (beats, n("range"), n("radius"), n("pulseDamage"), n("noteDamage"), n("maxDistance", "8"),
                       n("harmony"), finale, n("amount"), n("condDuration")))
        if e == "RoyalDecree":
            # a King's scepter (Player.Decree.cs): the seal falls DecreeFallMs after the cast, the
            # Condemned taking CondemnedPercent (5%) more damage; each that dies gives everyone who hurt it (and the King) a stack of
            # Tribute, TributeDamage a shot past defense, up to TributeMax, fading one a second
            # TributeHoldMs after the last; the King's mana for the first TributeMpKills a decree
            # the Ice Tomb's Edict: `condEffect`/`condDuration` on all it Condemns. Its Winter's Edict
            # (`spread`) and the Elder Shatters' scepter's Royal Guard (`guard`) are told in the items'
            # own rows (their <ExtraTooltipData>, tooltip_rows)
            slowed = (", and Slowed for %ss" % n("condDuration")) if g("condEffect") == "Slowed" and g("condDuration") else ""
            return ("calls the royal seal down where you aim (up to %s tiles): %s damage within %s tiles, and the "
                    "enemies under it are Condemned for %ss, taking 5%% more damage from everyone%s; each "
                    "Condemned enemy that falls gives everyone who hurt it, and you, a stack of Tribute: +10 "
                    "damage on every shot, past defense, up to 10 stacks, fading one a second 10s after the "
                    "last; the first three of each decree also restore %s MP to you. Others' hits on the "
                    "Condemned, and those of players carrying your Tribute, earn you assist damage"
                    % (n("maxDistance", "9"), n("impactDamage"), n("radius"), n("duration"), slowed, n("tributeMp")))
        if e == "DeepMaw":
            # a Sharklord's oceanic spell (Player.Maw.cs): FinPathWidth, BiteDamage, FeedMax,
            # BiteFrenzyMax, FrenzyMax, FrenzySpeed/FrenzyDex, MegalodonPercent, MegalodonBleedPercent
            return ("sends a fin through the ground to where you aim (up to %s tiles), %s damage to each enemy in "
                    "its way; there a shark bursts up and bites everything within %s tiles for %s damage, twice that "
                    "to the Bloodied (under half their health); you heal %s for each enemy bitten (up to 3) and gain "
                    "a stack of Frenzy for each (up to 2). Frenzy (up to 5, also from kills and every fourth shot on "
                    "the Bloodied) gives +4 Speed and Dexterity a stack; cast at full Frenzy, it is all spent on a "
                    "Megalodon: half again the reach and bite, twice the healing, and everything bitten bleeds for "
                    "half the bite more and is Slowed%s"
                    % (n("maxDistance", "8"), n("totalDamage"), n("radius"), n("impactDamage"), n("amount"),
                       # the Ice Tomb's Rimejaw (Player.Frozen): `condEffect` on all it bites, `frostbite` ms
                       # of Paralyzed on the Bloodied, on all of them from a Megalodon
                       ("; Frostbite: everything bitten is Slowed for %ss, and the Bloodied are frozen solid "
                        "(Paralyzed) for %ss, and everything a Megalodon bites too" % (n("condDuration"), "%g" % (int(g("frostbite")) / 1000)))
                       if g("frostbite") else ""))
        if e in ("Summon", "Pet", "ObjectToss", "MonsterToss") and name:
            verb = "throws" if "Toss" in e else "summons"
            many = int(g("amount") or 1) if e == "ObjectToss" else 1
            if many > 1:
                name = "%d %ss" % (many, name)
            return "%s %s" % (verb, name) + (" for %ss" % n("duration") if g("duration") else "") + ally_shots()
        if e == "SelfTransform":
            return "changes your look for %ss" % n("duration")
        return re.sub(r"(?<!^)(?=[A-Z])", " ", e).lower() if e else None

    # --- an item ------------------------------------------------------------------------------
    def icon(self, it):
        return self.sprite(it["texture"], self.edge(it))

    def sprite(self, texture, edge):
        """A sprite in a slot with the given edge colour; texture is (sheet name, index) or None."""
        edge, cls, x, y = self.sprite_parts(texture, edge)
        if not cls:
            return '<span class="ico" style="--c:%s"></span>' % edge
        return ('<span class="ico" style="--c:%s"><i class="%s" style="background-position:-%dpx -%dpx">'
                '</i></span>' % (edge, cls, x, y))

    def sprite_parts(self, texture, edge):
        """sprite() as data, [edge, sheet class, x, y] (class "" for none), for a page's script to
        draw with its text escaped (wiki/loot.js)."""
        cls, x, y = "", 0, 0
        if texture:
            sheet, index = texture
            s = self.sheets.get(sheet)
            if s is None and sheet in self._image_sets:
                path, tw, th, bw, bh = self._image_sets[sheet]
                full = os.path.join(wd.ROOT, "client", "src", path.replace("/", os.sep))
                if os.path.isfile(full):
                    sw, sh = png_size(full)
                    s = self.sheets[sheet] = ("s%d" % len(self.sheets), full, tw, th, sw, sh, bw, bh)
            if s:
                cls, _, tw, th, sw, sh, bw, bh = s
                cols = max(1, sw // bw)
                scale = max(1, ICON // max(tw, th))
                x, y = (index % cols) * bw * scale, (index // cols) * bh * scale
        return [edge, cls, x, y]

    def card(self, it):
        h = self.h
        rows = []
        nums = self.numbers(it)
        if nums:
            rows.append('<p class="it-nums">%s</p>' % " <span class=\"sep\">&middot;</span> ".join(nums))
        # its own rows, keywords, powers and details, in the tooltip's order (client-rs itemtip.rs)
        tip = tooltip_rows(it["el"])
        for label, values in tip["rows"]:
            if not values:
                rows.append('<p class="it-line it-head">%s</p>' % h.esc(label))
            elif label:
                rows.append('<p class="it-line"><span>%s</span> %s</p>' % (h.esc(label), "<br>".join(map(h.esc, values))))
            else:
                rows.append('<p class="it-line">%s</p>' % h.esc(values[0]))
        if tip["keywords"]:
            rows.append('<p class="it-kw">%s</p>' % "".join("<span>%s</span>" % h.esc(k) for k in tip["keywords"]))
        fx = self.effects(it)
        if fx:
            rows.append('<p class="it-line"><span>On use</span> %s</p>' % h.esc(fx[0].upper() + fx[1:]))
        for trigger, when, what in tip["powers"]:
            rows.append('<p class="it-line it-power"><span>%s</span>%s%s</p>' % (
                h.esc(trigger), ' <em>%s</em>' % h.esc(when) if when else "", " " + h.esc(what) if what else ""))
        eq = self.on_equip(it)
        if eq:
            rows.append('<p class="it-line it-eq"><span>On equip</span> %s</p>' % h.esc(eq))
        for what in tip["details"]:
            rows.append('<p class="it-line it-detail">%s</p>' % h.esc(what))
        desc = it["desc"].strip()
        if desc:
            rows.append('<p class="it-desc">%s</p>' % h.esc(desc))
        src = self.sources(it)
        flags = []
        if it["soulbound"]:
            flags.append("Soulbound")
        # drawn by a player in the Sprite Editor (tools/community_sprites.py), as the tooltip credits them
        by = (it["el"].findtext("SpriteBy") or "").strip()
        if by:
            flags.append(h.esc("Sprite by " + by))
        if src or flags:
            rows.append('<dl class="it-src">%s%s</dl>' % (
                "".join("<div><dt>%s</dt><dd>%s</dd></div>" % r for r in src),
                '<div class="it-flags"><dd>%s</dd></div>' % " &middot; ".join(flags) if flags else ""))
        search = " ".join([it["name"], it["id"], self.tag(it), it["kind"], GROUP_NAMES[it["group"]][0]]
                          + [re.sub(r"<[^>]+>", "", v) for _, v in src])
        return ('<article class="it" id="%s" data-search="%s">%s<div class="it-body"><h3><span>%s</span>'
                '<span class="tag" style="--c:%s">%s</span></h3>%s</div></article>' % (
                    it["anchor"], h.esc(search.lower()), self.icon(it), h.esc(it["name"]), self.edge(it),
                    h.esc(self.tag(it)), "".join(rows)))

    def item_text(self, it):
        """The item's words for the search."""
        bits = [self.tag(it), it["kind"]]
        nums = ", ".join(self.numbers(it)).replace("&ndash;", "-").replace("&times;", "x")
        if nums:
            bits.append(re.sub(r"<[^>]+>", "", nums))
        tip = tooltip_rows(it["el"])
        own = ["%s %s" % (label, " ".join(values)) for label, values in tip["rows"]] + tip["keywords"]
        own += ["%s %s" % (power_head(t, w), what) for t, w, what in tip["powers"]]
        for x in [self.effects(it)] + own + [self.on_equip(it), it["desc"]]:
            if x:
                bits.append(x.strip())
        return re.sub(r"\s+", " ", ". ".join(bits)).strip()[:220]

    # --- lists --------------------------------------------------------------------------------
    def groups(self, slot, level, prefix=""):
        """A kind's items under a heading per group."""
        h = self.h
        parts = []
        lst = self.by_slot.get(slot, [])
        shown = (ALWAYS_SHOWN.get(lst[0]["kind"]) or ALWAYS_SHOWN.get(lst[0]["category"], set())) if lst else set()
        for g, title, _, blurb in GROUPS:
            its = [it for it in lst if it["group"] == g]
            if not its and g not in shown:
                continue
            ident = prefix + g
            parts.append('<section class="its-group"><h%d id="%s"><a class="anchor" href="#%s" aria-hidden="true">#</a>'
                         '%s <span class="count">%d</span></h%d><p class="dim">%s</p><div class="its">%s</div></section>'
                         % (level, ident, ident, h.esc(title), len(its), level, h.esc(blurb),
                            "".join(self.card(it) for it in its)))
        return "\n".join(parts)

    def counts(self, slot):
        lst = self.by_slot.get(slot, [])
        bits = []
        for g, _, tag, _ in GROUPS:
            n = sum(1 for it in lst if it["group"] == g)
            if n:
                bits.append("%d %s" % (n, {"tiered": "tiered", "future": "future additions"}.get(g, tag)))
        return " &middot; ".join(bits)

    def best(self, slot):
        """The item that stands for a kind: its top tier, else its first item."""
        lst = self.by_slot.get(slot, [])
        tiered = [it for it in lst if it["group"] == "tiered" and not it["doomed"]] or \
                 [it for it in lst if it["group"] == "tiered"]
        return max(tiered, key=lambda it: it["tier"]) if tiered else (lst[0] if lst else None)

    def worn_by(self, slot, up=""):
        return ", ".join('<a href="%sclasses/%s">%s</a>' % (up, self.class_file(c), self.h.esc(c["name"]))
                         for c in self.wearers.get(slot, []))

    def tabs(self, cat=None, slot=None, by_class=False):
        """The tab rows on a gear page (all of them are in wiki/gear or wiki/classes)."""
        h = self.h
        top = ['<a href="../gear.html">Overview</a>']
        for c, title, _, _ in CATEGORIES:
            cur = ' aria-current="page"' if c == cat else ""
            top.append('<a href="../gear/%s"%s>%s</a>' % (self.category_file(c), cur, title))
        top.append('<a href="../gear.html#by-class"%s>By class</a>' % (' aria-current="page"' if by_class else ""))
        out = '<nav class="tabs" aria-label="Gear">%s</nav>' % "".join(top)
        if cat and len(self.kinds[cat]) > 1:
            sub = []
            for t in self.kinds[cat]:
                cur = ' aria-current="page"' if t == slot else ""
                sub.append('<a href="%s"%s>%s <span>%d</span></a>' % (
                    self.kind_file(t), cur, h.esc(plural(self.kind_name(t))), len(self.by_slot.get(t, []))))
            out += '<nav class="tabs tabs-sub" aria-label="%s">%s</nav>' % (
                h.esc(dict((c[0], c[1]) for c in CATEGORIES)[cat]), "".join(sub))
        return out

    def filter(self, ident, what):
        return ('<div class="filter"><label for="%s">Filter</label><input id="%s" type="search" placeholder="%s" '
                'data-filter=".it" autocomplete="off"></div>' % (ident, ident, what))

    def kind_cards(self, cat, up=""):
        h = self.h
        cards = []
        for t in self.kinds[cat]:
            b = self.best(t)
            cards.append('<a class="kind" href="%sgear/%s">%s<span class="kind-name">%s</span>'
                         '<span class="kind-n">%s</span><span class="kind-who">%s</span></a>' % (
                             up, self.kind_file(t), self.icon(b) if b else "", h.esc(plural(self.kind_name(t))),
                             self.counts(t), h.esc(", ".join(c["name"] for c in self.wearers.get(t, []))
                                                   or "No class wears these")))
        return '<div class="kinds">%s</div>' % "".join(cards)

    # --- the landing page, {{gen:gear}} in gear.md ----------------------------------------------
    def overview(self, used):
        h = self.h
        parts = []
        for cat, title, _, _ in CATEGORIES:
            used.add(cat)
            n = sum(len(self.by_slot.get(t, [])) for t in self.kinds[cat])
            parts.append('<h2 id="%s"><a class="anchor" href="#%s" aria-hidden="true">#</a>%s <span class="count">%d</span></h2>'
                         % (cat, cat, title, n))
            parts.append(self.kind_cards(cat))
        used.add("by-class")
        parts.append('<h2 id="by-class"><a class="anchor" href="#by-class" aria-hidden="true">#</a>By class</h2>'
                     '<p>Everything one class can use, on one page: a tab each for its weapons, abilities, armor and rings.</p>')
        rows = []
        for c in self.classes:
            kinds = [plural(self.kind_name(t)) for t in c["slots"][:3] if t in self.by_slot]
            b = self.best(c["slots"][0]) if c["slots"] and c["slots"][0] in self.by_slot else None
            rows.append('<a class="kind" href="classes/%s">%s<span class="kind-name">%s</span><span class="kind-n">%s</span></a>' % (
                self.class_file(c), self.icon(b) if b else "", h.esc(c["name"]), h.esc(", ".join(kinds))))
        parts.append('<div class="kinds">%s</div>' % "".join(rows))
        return "\n".join(parts)

    # --- pets, on the Pets guide (pets.md) ----------------------------------------------------
    def _item_sources(self, oid):
        """Drops and shops of a non-gear item: [(label, html)]."""
        h, d = self.h, self.d
        rows = []
        drops = h.unique([(m, c) for m, c in self.gen.idx.get(oid, []) if not h.HIDDEN_MONSTER.search(m) and c], d)
        if drops:
            names = ["%s (%s)" % (h.esc(h.who(d, m)), h.pct(c)) for m, c in drops[:4]]
            if len(drops) > 4:
                names.append("%d more" % (len(drops) - 4))
            rows.append(("Drops from", ", ".join(names)))
        for shop, price, currency in self.shop.get(oid, []):
            rows.append(("Shop", "<code>/shop %s</code>, %d %s" % (h.esc(shop), price, h.esc(currency))))
        if oid in self.gen.bazaar:
            price, shop = self.gen.bazaar[oid]
            rows.append(("Shop", "Nexus Bazaar (%s), %d fame" % (h.esc(shop), price)))
        if oid in self.gen.elder_keys:
            rows.append(("Shop", "Nexus Bazaar (Elder Keys) or <code>/shop elderkeys</code>, %d gold" % self.gen.elder_keys[oid]))
        return rows

    def _pet_card(self, ident, texture, edge, name, tag, lines, desc, src, flags, search):
        h = self.h
        rows = list(lines)
        if desc:
            rows.append('<p class="it-desc">%s</p>' % h.esc(desc))
        if src or flags:
            rows.append('<dl class="it-src">%s%s</dl>' % (
                "".join("<div><dt>%s</dt><dd>%s</dd></div>" % r for r in src),
                '<div class="it-flags"><dd>%s</dd></div>' % " &middot; ".join(flags) if flags else ""))
        return ('<article class="it" id="%s" data-search="%s">%s<div class="it-body"><h3><span>%s</span>'
                '<span class="tag" style="--c:%s">%s</span></h3>%s</div></article>' % (
                    ident, h.esc(search.lower()), self.sprite(texture, edge), h.esc(name), edge, h.esc(tag),
                    "".join(rows)))

    def _filter_box(self, ident, what, target):
        return ('<div class="filter"><label for="%s">Filter</label><input id="%s" type="search" placeholder="%s" '
                'data-filter="%s" autocomplete="off"></div>' % (ident, ident, what, target))

    def pet_generators(self, used):
        """Every PermaPet item: the pet it gives, its numbers and where to get it."""
        h, d = self.h, self.d
        sold = d.bazaar_pets()
        price = d.pet_generator_price
        edge = self._edges.get("untiered", SPECIAL_EDGE)
        ids = set()
        cards = []
        # by size, the biggest first, then the strongest
        order = {"Huge": 0, "Large": 1, "Medium": 2, "Small": 3, "Tiny": 4}
        for p in sorted(d.pets(), key=lambda p: (order.get(p["size"], 4), -_pet_kit(p["size"], p["dps"]), p["name"].lower())):
            oid = p["item"]
            last = PET_MAX_LEVEL.get(p["size"])
            kit = _pet_kit(p["size"], p["dps"])
            if last and kit:
                # level 1 to its last (PetLevels.DamageScale), times PetLevels.Effectiveness
                lines = ['<p class="it-nums">Damage a second <b>%s</b> &rarr; <b>%s</b></p>' % (
                    "{:,}".format(_pet_round(kit * 0.6 * PET_EFFECTIVENESS)),
                    "{:,}".format(_pet_round(kit * _pet_top(p["size"])[0] * PET_EFFECTIVENESS)))]
            else:
                lines = (['<p class="it-nums">Damage a second <b>%d</b></p>' % _pet_round(kit * PET_EFFECTIVENESS)]
                         if kit else [])
            if last:
                lines.append('<p class="it-line"><span>Levels</span> 1 to %d, fed by the Pen Keeper</p>' % last)
            grown_huge = _pet_grown_huge(p["size"], p["dps"])
            if grown_huge:
                lines.append('<p class="it-line"><span>Grown to Huge</span> %s damage a second at level 30</p>' % "{:,}".format(grown_huge))
            pet = d.name(p["pet"]) if p["pet"] else ""
            if pet and pet != p["name"]:
                lines.append('<p class="it-line"><span>Pet</span> %s</p>' % h.esc(pet))
            # healing, its own block: what one heal restores, how often, and about how much a second
            # (as every pet really does it: PetLevels.Effective)
            def grown(amount):
                nums = [int(x) for x in re.findall(r"\d+", amount or "")]
                return _pet_effective(_pet_round(nums[0] * _pet_top(p["size"])[1])) if last and len(nums) == 1 else None
            def effective(amount):
                return re.sub(r"\d+", lambda m: str(_pet_effective(int(m.group(0)))), amount or "")
            heals = [r for r in (_heal_row(effective(p["hp"]), "HP", p["hpms"], grown(p["hp"])),
                                 _heal_row(effective(p["mp"]), "MP", p["mpms"], grown(p["mp"]))) if r]
            if heals:
                lines.append('<dl class="it-heal"><span>Heals</span>%s</dl>' % "".join(
                    '<div class="%s"><dt>%s</dt><dd>%s</dd></div>' % (what.lower(), what, value) for what, value in heals))
            # a bleed ("Bleeds 83 over 3s") as the pet really does it
            effects = [re.sub(r"^Bleeds (\d+)", lambda m: "Bleeds %d" % _pet_effective(int(m.group(1))), e) for e in p["effects"]]
            for effect in effects:
                lines.append('<p class="it-line"><span>Also</span> %s</p>' % h.esc(effect))
            src = self._item_sources(oid)
            if oid in sold and price:
                # the Bazaar's pet stalls and /shop pets sell the same pets at the same price: one line
                src = [(k, v) for k, v in src if not (k == "Shop" and ("Nexus Bazaar" in v or "/shop pets" in v))]
                src.append(("Shop", "Nexus Bazaar or <code>/shop pets</code>, %d fame" % price))
            if not src:
                # nothing gives it (test pets, an old donation reward): not something players can get
                continue
            flags = ["Soulbound"] if d.objects[oid]["soulbound"] else []
            search = " ".join([p["name"], pet, "pet generator", p["size"]] + effects + [re.sub(r"<[^>]+>", "", v) for _, v in src])
            dps_tag = (("%s DPS at level %d" % ("{:,}".format(_pet_round(kit * _pet_top(p["size"])[0] * PET_EFFECTIVENESS)), last) if last
                        else "%d DPS" % _pet_round(kit * PET_EFFECTIVENESS)) if kit else "")
            tag = " · ".join(x for x in (p["size"], dps_tag) if x) or "Pet"
            cards.append(self._pet_card(self._anchor("pet-" + oid, ids), d.texture(p["pet"]) or d.texture(oid), edge,
                                        p["name"], tag, lines,
                                        d.objects[oid]["desc"].strip(), src, flags, search))
        return (self._filter_box("pet-filter", "Pet, monster or shop", "#pet-list .it")
                + '<div class="its" id="pet-list">%s</div>' % "".join(cards))

    def pet_summons(self, used):
        """Every item that summons a helper beside you (the Pet effect)."""
        h, d = self.h, self.d
        sold = d.bazaar_pets()
        ids = set()
        cards = []
        gear_ids = {it["id"]: it for it in self.items}
        for s in sorted(d.summons(), key=lambda s: d.name(s["item"]).lower()):
            oid = s["item"]
            o = d.objects[oid]
            if "Test" in o["file"]:
                continue
            it = gear_ids.get(oid)
            what = d.name(s["summons"])
            lines = ['<p class="it-line"><span>Summons</span> %s</p>' % h.esc(what)]
            src = self._item_sources(oid)
            if oid in sold and d.pet_generator_price and not any("Nexus Bazaar" in v for _, v in src):
                src.append(("Shop", "Nexus Bazaar (pets), %d fame" % d.pet_generator_price))
            if it:
                src.insert(0, ("Gear", '<a href="%s">%s, on the %s page</a>' % (
                    self.href[oid], h.esc(it["kind"]), h.esc(plural(it["kind"])))))
            flags = [x for x, on in (("Soulbound", o["soulbound"]), ("Used up when used", o["consumable"])) if on]
            search = " ".join([o["name"], what, "summon"] + [re.sub(r"<[^>]+>", "", v) for _, v in src])
            cards.append(self._pet_card(self._anchor("summon-" + oid, ids), d.texture(oid),
                                        self.edge(it) if it else self._edges.get("untiered", SPECIAL_EDGE),
                                        o["name"], self.tag(it) if it else "Item", lines, o["desc"].strip(), src,
                                        flags, search))
        return (self._filter_box("summon-filter", "Item or what it summons", "#summon-list .it")
                + '<div class="its" id="summon-list">%s</div>' % "".join(cards))

    # --- the pages ----------------------------------------------------------------------------
    def pages(self):
        """[(path under wiki/, nav page it belongs to, title, eyebrow, summary, body, pager,
        [search entries])]."""
        h = self.h
        out = []
        order = [t for c in CATEGORIES for t in self.kinds[c[0]]]
        for cat, title, single, _ in CATEGORIES:
            if len(self.kinds[cat]) > 1:
                body = self.tabs(cat) + self.kind_cards(cat, "../")
                n = sum(len(self.by_slot.get(t, [])) for t in self.kinds[cat])
                summary = "Every kind of %s in the game, %d items in all." % (single.lower(), n)
                out.append(("gear/" + cat + ".html", "gear", title, "Gear", summary, body, "",
                            [{"p": "Gear", "h": title, "u": "gear/" + cat + ".html", "t": summary}]))
        for i, t in enumerate(order):
            kind = self.kind_name(t)
            lst = self.by_slot[t]
            cat = lst[0]["category"]
            who = self.worn_by(t, "../")
            body = [self.tabs(cat, t),
                    '<p class="kind-head">%s%s</p>' % (self.counts(t), " &middot; Worn by " + who if who else ""),
                    self.filter("gear-filter", "Name, tier, boss or shop"),
                    self.groups(t, 2)]
            path = "gear/" + self.kind_file(t)
            title = plural(kind)
            summary = "Every %s in the game, %d in all: tiered, untiered, set pieces and the rest, with their numbers and where they drop." % (
                kind.lower(), len(lst))
            pager = self.pager(order, i, lambda s: self.kind_file(s), lambda s: plural(self.kind_name(s)))
            entries = [{"p": "Gear", "h": title, "u": path, "t": summary}]
            for it in lst:
                entries.append({"p": title, "h": it["name"], "u": path + "#" + it["anchor"], "t": self.item_text(it)})
            eyebrow = "Gear &middot; " + dict((c[0], c[1]) for c in CATEGORIES)[cat]
            out.append((path, "gear", title, eyebrow, summary, "\n".join(body), pager, entries))
        for i, c in enumerate(self.classes):
            out.append(self.class_page(c, i))
        return out

    def pager(self, seq, i, file_of, name_of):
        h = self.h
        p = ""
        if i > 0:
            p += '<a class="prev" href="%s"><span>Previous</span>%s</a>' % (file_of(seq[i - 1]), h.esc(name_of(seq[i - 1])))
        if i + 1 < len(seq):
            p += '<a class="next" href="%s"><span>Next</span>%s</a>' % (file_of(seq[i + 1]), h.esc(name_of(seq[i + 1])))
        return p

    def class_page(self, c, i):
        h = self.h
        name = c["name"]
        tabs, panels = [], []
        for n, (cat, _, single, key) in enumerate(CATEGORIES):
            t = c["slots"][n] if n < len(c["slots"]) else None
            if t not in self.by_slot:
                continue
            kind = self.kind_name(t)
            label = single if cat == "rings" else "%s: %s" % (single, kind)
            tabs.append('<a href="#%s" role="tab" aria-controls="%s">%s <span>%d</span></a>' % (
                key, key, h.esc(label), len(self.by_slot[t])))
            panels.append('<section class="tab-panel" id="%s" role="tabpanel"><h2>%s <a class="more" href="../gear/%s">'
                          'Open the %s page</a></h2>%s</section>' % (
                              key, h.esc(plural(kind)), self.kind_file(t), h.esc(plural(kind)),
                              self.groups(t, 3, key + "-")))
        start = h.nice([s for s in c["start"] if s], self.d)
        desc = c["desc"].split("\n")[0] if len(c["desc"].strip(" .")) > 2 else ""
        intro = '<p class="kind-head">%s%s <a href="../classes.html#c-%s">Stats and more on the Classes page</a>.</p>' % (
            h.esc(desc) + " " if desc else "", "Starts with %s." % h.esc(start) if start else "", h.slugify(name))
        body = "\n".join([self.tabs(by_class=True), intro,
                          '<div class="tabs tabs-in" role="tablist" aria-label="%s gear">%s</div>' % (h.esc(name), "".join(tabs)),
                          self.filter("class-filter", "Name, tier, boss or shop"),
                          '<div class="tab-panels">%s</div>' % "".join(panels)])
        kinds = [plural(self.kind_name(t)).lower() for t in c["slots"][:3] if t in self.by_slot]
        summary = "Every weapon, ability, armor and ring a %s can use: %s and rings." % (name, ", ".join(kinds))
        path = "classes/" + self.class_file(c)
        pager = self.pager(self.classes, i, self.class_file, lambda x: x["name"])
        return (path, "classes", "%s gear" % name, "Gear &middot; By class", summary, body, pager,
                [{"p": "Gear by class", "h": "%s gear" % name, "u": path, "t": summary}])

    # --- files --------------------------------------------------------------------------------
    @property
    def _image_sets(self):
        if not hasattr(self, "_sets"):
            self._sets = wd.image_sets()
        return self._sets

    def write_assets(self, out):
        """wiki/sheets/<sheet>.png and wiki/icons.css; call after the pages are built, which picks
        the sheets."""
        os.makedirs(os.path.join(out, "sheets"), exist_ok=True)
        rules = []
        for name, (cls, full, tw, th, sw, sh, _, _) in sorted(self.sheets.items(), key=lambda kv: kv[1][0]):
            shutil.copy2(full, os.path.join(out, "sheets", name + ".png"))
            scale = max(1, ICON // max(tw, th))
            # the sheet's own hash on its url, so a redrawn sheet isn't served from a browser's cache
            with open(full, "rb") as f:
                v = hashlib.sha1(f.read()).hexdigest()[:8]
            rules.append(".%s{background-image:url(sheets/%s.png?v=%s);background-size:%dpx %dpx;width:%dpx;height:%dpx}" % (
                cls, name, v, sw * scale, sh * scale, tw * scale, th * scale))
        css = "/* The item sprites on the wiki's gear pages, written by tools/wiki_gear.py */\n" + "\n".join(rules) + "\n"
        with open(os.path.join(out, "icons.css"), "w", encoding="utf-8", newline="\n") as f:
            f.write(css)
        return css
