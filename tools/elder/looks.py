#!/usr/bin/env python3
"""The Elder bosses' and their Necromantic forms' looks: draws tools/elder/drawn's painters into
ElderBosses80x80.png (the living), RaisedBosses80x80.png (a Necromantic Relic's) and ElderStates80x80.png
(the still pictures some change to in their fights), and points the bosses' XML at them, in both copies of
each file.

    python tools/elder/looks.py            draw, and point the XML at them
    python tools/elder/looks.py --xml      only point the XML at the sheets as they are

tools/make_elder.py and tools/build_resurrection.py call `apply()` when they've written their files, which
start from the stock looks. A boss's own `Size` is left as it was (its fight sets it, and its shots are drawn
at it): `Detail` says how many times finer than that size its pictures are, so it stands `Size` / `Detail`
percent of an 80-pixel picture tall (client-rs, crates/data/src/object.rs)."""
import argparse
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(HERE))
IMAGES = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images")
XML_DIRS = (os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom"),
            os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "xmls"))
FILES = ("DoomedRealms.xml", "ElderObjects.xml", "Resurrection.xml")
CELL, COLS, STATE_COLS = 80, 3, 20
SHEETS = {"living": "elderBosses80x80", "raised": "raisedBosses80x80", "states": "elderStates80x80"}

HIDDEN = ("hidden",)


def walk(mod, fn, *args, **kw):
    """A look that walks and strikes: a row of seven frames."""
    return ("walk", mod, fn, args, tuple(sorted(kw.items())))


def still(mod, fn, *args, **kw):
    """A look that doesn't move: one cell, painted by tools/elder/looks.py's `draw_still`."""
    return ("still", mod, fn, args, tuple(sorted(kw.items())))


MALUS_FACES = {k: walk("third", "malus", state=k) for k in (2, 3, 4, 5)}
WORN = (("third", "king"), ("third", "colossus"), ("third", "malus"), ("fourth", "esben"), ("dragons", "feargus"))
VOID_ALTS = {**{k: still("fourth", "ebb", k) for k in range(1, 6)},
             **{6 + k: still("worn", m, f) for k, (m, f) in enumerate(WORN)},
             11: still("slit", "#04021a"), **{12 + k: still("shade", m, f, "#04021a") for k, (m, f) in enumerate(WORN)},
             17: still("void", "shade", .45),
             **{18 + k: still("void", "rise", (.2, .36, .5, .68, .84, 1)[k], (.1, .1, .08, .08, .05, .03)[k]) for k in range(6)},
             **{24 + k: still("void", "rise", (1, .96, .84, .66, .46, .28)[k], (.12, .24, .36, .46, .52, .56)[k]) for k in range(6)},
             30: HIDDEN}
WYVERN_ALTS = {9: still("dragons", "light", 0), **{1 + k: still("dragons", "light", k) for k in range(4)},
               **{5 + k: still("dragons", "gild", (.28, .55, .8, 1.0)[k]) for k in range(4)}}
SMOKE = {3 + k: still("dragons", "smoke", k) for k in range(5)}
SLEEP, WAKE = {"lying": "sleep"}, {"lying": "wake"}


def dragon(name):
    return walk("dragons", name)


# id: (its look, its AltTextures, how many screen pixels one of its own is at 50 to the tile, the `Size` its
# fight holds it at when that isn't its own). The raised are the same with `dead`.
GREAT, MAN = 3.0, 2.5
BOSSES = {
    "Elder Dreadstump the Pirate King": (walk("first", "dreadstump"), {}, GREAT),
    "Elder Arachna the Spider Queen": (walk("first", "arachna"), {}, GREAT),
    "Elder Mixcoatl the Masked God": (walk("first", "mixcoatl"), {k: walk("first", "mixcoatl", state=2 - k % 2) for k in range(1, 7)}, GREAT),
    "Elder Stheno the Snake Queen": (walk("first", "stheno"), {}, MAN),
    "Elder Septavius the Ghost God": (walk("first", "septavius"), {}, MAN),
    "Elder Limon the Sprite God": (walk("first", "limon"), {}, GREAT),
    "Elder Archdemon Malphas": (walk("second", "malphas"), {}, GREAT),
    "Elder Lord Ruthven": (walk("second", "ruthven"), {1: HIDDEN, 2: walk("second", "ruthven", state=2)}, MAN),
    "Elder Masked Party God": (walk("second", "party_god"), {k: still("second", "party_god", k % 3) for k in (1, 2, 3)}, MAN),
    "Elder Davy Jones": (walk("second", "davy"), {**{k: walk("second", "davy") for k in (1, 2, 4, 5, 6)}, 3: walk("second", "davy", state=3)}, MAN),
    "Elder Thessal the Mermaid Goddess": (walk("second", "thessal"), {}, MAN),
    "Elder Tomb Defender": (walk("second", "tomb_defender"), {}, MAN),
    "Elder Tomb Support": (walk("second", "tomb_support"), {}, MAN),
    "Elder Tomb Attacker": (walk("second", "tomb_attacker"), {}, MAN),
    "Elder NM Green Dragon God": (dragon("limoz"), {1: still("dragons", "limoz", 0, **SLEEP)}, GREAT),
    "Elder NM Blue Dragon God": (dragon("nikao"), {1: still("dragons", "nikao", 0, **SLEEP)}, GREAT),
    "Elder NM Red Dragon God": (dragon("pyyr"), {1: still("dragons", "pyyr", 0, **SLEEP)}, GREAT),
    "Elder NM Black Dragon God": (dragon("feargus"), {1: still("dragons", "feargus", 0, **SLEEP), 2: HIDDEN}, GREAT),
    "Elder lod Ivory Wyvern": (dragon("wyvern"), WYVERN_ALTS, GREAT),
    "Elder shtrs Bridge Sentinel": (walk("third", "sentinel"), {1: still("third", "sentinel", 0, state=1), 2: still("third", "sentinel", 0, state=2)}, MAN),
    "Elder shtrs Twilight Archmage": (still("third", "archmage", 0, state=0), {1: walk("third", "archmage", state=1), 2: walk("third", "archmage", state=2)}, MAN),
    "Elder shtrs The Forgotten King": (walk("third", "king"), {1: walk("third", "king", state=1)}, MAN),
    "Elder LH Marble Colossus": (walk("third", "colossus"), {k: walk("third", "colossus", state=k) for k in range(1, 9)}, GREAT),
    "Elder LH Malus 2": (walk("third", "malus"), {1: still("dot", "#020206"), **MALUS_FACES, 6: still("slit", "#020206"),
                         **{7 + k: still("shade", "third", "malus", "#020206", state=s) for k, s in enumerate((0, 2, 3, 4, 5))}, 12: HIDDEN}, MAN),
    "Elder LH Void Entity": (walk("fourth", "void_entity"), VOID_ALTS, GREAT),
    "Elder Arena Ghost Bride": (walk("fourth", "bride"), {1: HIDDEN}, MAN),
    "Elder Arena Grave Caretaker": (walk("fourth", "caretaker"), {}, MAN),
    "Elder Ghost of Skuld": (walk("fourth", "skuld"), {1: walk("fourth", "skuld"), 2: walk("fourth", "skuld", state=2), 3: walk("fourth", "skuld", state=3),
                             4: walk("fourth", "skuld", state=3), **{5 + k: still("fade", "fourth", "skuld", f) for k, f in enumerate((.06, .2, .4, .62, .84))},
                             10: walk("fourth", "skuld", state=10), 11: HIDDEN, 12: still("fourth", "skuld", 0, state=12), 13: still("fourth", "skuld", 0, state=13)}, MAN),
    "Elder ic Esben the Unwilling": (walk("fourth", "esben"), {1: HIDDEN, 2: walk("fourth", "esben", state=2), 3: still("fourth", "esben", 0, state=3)}, MAN),
}
# the Draconis hall's own dragons, their statues and doubles, and Malus as he first shows himself
_LYING = {n: (still("dragons", n, 0, **SLEEP), still("dragons", n, 0, **WAKE)) for n in ("limoz", "nikao", "pyyr", "feargus")}
OTHERS = {
    "Elder LOD Limoz the Veridian Dragon": (dragon("limoz"), {1: _LYING["limoz"][0], 2: _LYING["limoz"][1]}, GREAT),
    "Elder LOD Nikao the Azure Dragon": (dragon("nikao"), {1: _LYING["nikao"][0], 2: _LYING["nikao"][1], 3: HIDDEN,
                                         **{4 + k: still("sunk", "dragons", "nikao", f) for k, f in enumerate((.2, .45, .7))}}, GREAT),
    "Elder LOD Pyyr the Crimson Dragon": (dragon("pyyr"), {1: _LYING["pyyr"][0], 2: _LYING["pyyr"][1]}, GREAT),
    "Elder LOD Feargus the Obsidian Dragon": (dragon("feargus"), {1: _LYING["feargus"][0], 2: HIDDEN, **SMOKE, 8: _LYING["feargus"][1]}, GREAT),
    "Elder Ivory Wyvern": (dragon("wyvern"), WYVERN_ALTS, GREAT),
    "Elder LOD Mirror Wyvern": (dragon("wyvern"), {}, GREAT),
    **{"Elder lod Mirror Wyvern%d" % k: (dragon("wyvern"), {}, GREAT) for k in (1, 2, 3, 4)},
    **{"Elder LOD Shade of Feargus " + k: (dragon("feargus"), {}, GREAT) for k in ("E", "N", "S", "W", "Ram")},
    "Elder LH Malus": (walk("third", "malus"), {1: still("dot", "#020206"), 2: still("slit", "#020206"), 3: still("shade", "third", "malus", "#020206", state=0), 4: HIDDEN}, MAN),
    **{"Elder LH Void Entity " + k: (walk("fourth", "void_entity"), VOID_ALTS, GREAT) for k in "ENSW"},
    "Elder Green Dragon God": (dragon("limoz"), {1: still("dragons", "limoz", 0, **SLEEP), 3: dragon("limoz")}, GREAT),
}
for _n, _p in (("Limoz", "limoz"), ("Nikao", "nikao"), ("Pyyr", "pyyr"), ("Feargus", "feargus")):
    _asleep, _awake = still("dragons", _p, 0, ivory=True, **SLEEP), still("dragons", _p, 0, ivory=True, **WAKE)
    _up = walk("dragons", _p, ivory=True)
    OTHERS["Elder LOD %s Ivory Statue" % _n] = (_asleep, {1: _up}, GREAT)
    OTHERS["Elder LOD %s Ivory Support Statue" % _n] = (_up, {1: _asleep}, GREAT)
    OTHERS["Elder LOD %s Statue" % _n] = (_asleep, {1: _awake, 2: _awake}, GREAT)

RAISED = 1.2      # as much bigger as tools/build_resurrection.py makes them


def painter(mod, fn):
    import importlib
    return getattr(importlib.import_module("elder.drawn." + mod), fn)


def draw_walk(mod, fn, args, kw, dead):
    from realm2.drawn import strip
    f = painter(mod, fn)
    size, img = strip(lambda p: f(p, dead, *args, **kw))
    assert size == CELL, fn
    return img


def draw_still(mod, fn, args, kw, dead):
    from elder.drawn import dragons, fourth, third
    black = "#05070b" if dead else None
    if mod == "slit":
        return third.slit(black or fn)
    if mod == "dot":
        return third.slit(black or fn, 3)
    if mod == "worn":
        return fourth.worn(painter(fn, args[0])(0, dead), dead)
    if mod == "shade":
        return third.flat(painter(fn, args[0])(0, dead, **kw), black or args[1])
    if mod == "sunk":
        return dragons.sunk(painter(fn, args[0])(0, dead), args[1])
    if mod == "fade":
        return fourth.eaten(painter(fn, args[0])(0, dead), args[1])
    if mod == "void":
        body = fourth.void_entity(0, dead)
        if fn == "shade":
            return third.flat(fourth.eaten(body, args[0], 1), black or "#04021a")
        return fourth.eaten(fourth.risen(body, args[0]), args[1], 2)
    if fn == "gild":
        return dragons.wyvern(0, dead, args[0])
    if fn in ("light", "smoke"):
        return painter(mod, fn)(args[0], dead)
    if fn == "ebb":
        return fourth.ebb(args[0], dead)
    return painter(mod, fn)(args[0], dead, **kw)


def paint(job):
    (kind, mod, fn, args, kw), dead = job
    return (draw_walk if kind == "walk" else draw_still)(mod, fn, args, dict(kw), dead)


def cells():
    """Each look's place: {(look, dead): (sheet, index)}, and the looks of each sheet in order."""
    where, order = {}, {k: [] for k in SHEETS}

    def place(look, dead):
        if look is HIDDEN or (look, dead) in where:
            return
        sheet = "states" if look[0] == "still" else "raised" if dead else "living"
        where[look, dead] = (sheet, len(order[sheet]))
        order[sheet].append((look, dead))
    for dead in (False, True):
        for boss in list(BOSSES.values()) + ([] if dead else list(OTHERS.values())):
            place(boss[0], dead)
            for k in sorted(boss[1]):
                place(boss[1][k], dead)
    return where, order


def draw():
    _, order = cells()
    jobs = [j for v in order.values() for j in v]
    with ProcessPoolExecutor(max(1, min(8, (os.cpu_count() or 4) - 4))) as ex:
        done = dict(zip(jobs, ex.map(paint, jobs, chunksize=2)))
    for sheet, looks in order.items():
        w, cols = (CELL, STATE_COLS) if sheet == "states" else (CELL * 7, COLS)
        out = Image.new("RGBA", (w * cols, CELL * ((len(looks) + cols - 1) // cols)), (0, 0, 0, 0))
        for i, look in enumerate(looks):
            out.paste(done[look], (i % cols * w, i // cols * CELL))
        out.save(os.path.join(IMAGES, SHEETS[sheet][0].upper() + SHEETS[sheet][1:] + ".png"))
        print("  %-18s %3d looks, %dx%d" % (SHEETS[sheet], len(looks), *out.size))


def texture_xml(look, dead, where):
    if look is HIDDEN:
        return "<Texture><File>invisible</File><Index>0</Index></Texture>"
    sheet, i = where[look, dead]
    tag = "Texture" if sheet == "states" else "AnimatedTexture"
    return "<%s><File>%s</File><Index>0x%02x</Index></%s>" % (tag, SHEETS[sheet], i, tag)


def detail(size, px):
    """How many times finer, for a picture's pixel to be `px` of the screen's at that size (5 to one of a
    size of 100's)."""
    return "%g" % round(size * 5 / 100 / px, 3)


ART = r"<(?P<art>AnimatedTexture|Texture|RandomTexture)>.*?</(?P=art)>"
RESTLESS = {"Elder Mixcoatl the Masked God", "Elder Septavius the Ghost God", "Elder Limon the Sprite God", "Elder Archdemon Malphas",
            "Elder Davy Jones", "Elder Thessal the Mermaid Goddess", "Elder shtrs Twilight Archmage", "Elder LH Malus 2", "Elder LH Malus",
            "Elder LH Void Entity", *("Elder LH Void Entity " + k for k in "ENSW"), "Elder Arena Ghost Bride", "Elder Ghost of Skuld", "Elder Masked Party God", "Elder Tomb Support",
            "Elder shtrs The Forgotten King", "Elder ic Esben the Unwilling"}


def patch(block, look, alts, dead, px, where, restless):
    """An object's XML with its pictures changed: everything else stays as it's written."""
    kept = {}

    def keep(m):
        k = "\0%d\0" % len(kept)
        n = int(m.group(1), 0)
        kept[k] = re.sub(ART, lambda _: texture_xml(alts[n], dead, where), m.group(0), count=1, flags=re.S) if n in alts else m.group(0)
        return k

    def portrait(m):
        kept["\0p\0"] = re.sub(ART, lambda _: texture_xml(look, dead, where), m.group(0), count=1, flags=re.S)
        return "\0p\0"
    block = re.sub(r'<AltTexture id="(\w+)">.*?</AltTexture>', keep, block, flags=re.S)
    block = re.sub(r"<Portrait>.*?</Portrait>", portrait, block, count=1, flags=re.S)
    block = re.sub(r"[ \t]*<(Detail|Restless)\b[^>]*(/>|>[^<]*</\1>)\r?\n?", "", block)
    # its own, not one of its shots'
    size = int(re.search(r"<Size>(\d+)</Size>", re.sub(r"<Projectile\b.*?</Projectile>", "", block, flags=re.S)).group(1))
    m = re.search(r"([ \t]*)" + ART, block, flags=re.S)
    nl = "\r\n" if "\r\n" in block else "\n"
    extra = nl + m.group(1) + "<Detail>%s</Detail>" % detail(size, px) + ((nl + m.group(1) + "<Restless/>") if restless else "")
    block = block[:m.start()] + m.group(1) + texture_xml(look, dead, where) + extra + block[m.end():]
    for k, v in kept.items():
        block = block.replace(k, v)
    return block


def wanted():
    """{object id: (look, alts, dead, px, restless)}."""
    out = {}
    for boss, (look, alts, px) in BOSSES.items():
        out[boss] = (look, alts, False, px, boss in RESTLESS)
        out["Empowered " + boss] = (look, alts, True, px * RAISED, boss in RESTLESS)
        out[boss + " Remains"] = (walk("third", "archmage", state=1) if "Archmage" in boss else look, {}, False, px, False)
    for boss, (look, alts, px) in OTHERS.items():
        out[boss] = (look, alts, False, px, boss in RESTLESS)
    return out


def apply(files=FILES):
    """Points the bosses in these files, in both copies, at the sheets."""
    where, _ = cells()
    left = wanted()
    for d in XML_DIRS:
        seen = set()
        for name in files:
            path = os.path.join(d, name)
            with open(path, encoding="utf-8", newline="") as f:
                text = f.read()

            def one(m):
                spec = left.get(m.group(2))
                if not spec:
                    return m.group(0)
                seen.add(m.group(2))
                look, alts, dead, px, restless = spec
                return patch(m.group(0), look, alts, dead, px, where, restless)
            new = re.sub(r'<Object type="(\w+)" id="([^"]+)"[^>]*>.*?</Object>', one, text, flags=re.S)
            if new != text:
                with open(path, "w", encoding="utf-8", newline="") as f:
                    f.write(new)
        if set(files) == set(FILES) and set(left) - seen:
            raise SystemExit("no such boss in %s: %s" % (d, sorted(set(left) - seen)))
    return len(left)


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--xml", action="store_true", help="only point the XML at the sheets as they are")
    if not ap.parse_args().xml:
        draw()
    print("  %d objects given their looks" % apply())


if __name__ == "__main__":
    main()
