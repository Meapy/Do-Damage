#!/usr/bin/env python3
"""The Elder bosses' and their Necromantic forms' looks: the bosses' own 16x16 pictures (originals.json says
which) at twice the detail, with tools/elder/drawn/bosses.py's lights and strikes on them. Draws them into
ElderBosses48x48.png (the living), RaisedBosses48x48.png (a Necromantic Relic's) and ElderStates48x48.png
(the still pictures some change to in their fights), and points the bosses' XML at them, in both copies of
each file.

    python tools/elder/looks.py            draw, and point the XML at them
    python tools/elder/looks.py --xml      only point the XML at the sheets as they are

tools/make_elder.py and tools/build_resurrection.py call `apply()` when they've written their files, which
start from the stock looks. A boss's own `Size` is left as it was (its fight sets it, and its shots are drawn
at it): `Detail` says how many times finer than that size its pictures are (client-rs,
crates/data/src/object.rs). A boss stands a little taller than it did, a small one more so (`grown`)."""
import argparse
import json
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor
from zlib import crc32

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(HERE))
ASSETS = os.path.join(ROOT, "client", "src")
IMAGES = os.path.join(ASSETS, "kabam", "rotmg", "assets", "custom", "images")
XML_DIRS = (os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom"),
            os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "xmls"))
FILES = ("DoomedRealms.xml", "ElderObjects.xml", "Resurrection.xml")
CELL, COLS, STATE_COLS = 48, 6, 40
SHEETS = {"living": "elderBosses48x48", "raised": "raisedBosses48x48", "states": "elderStates48x48"}
HIDDEN = ("hidden",)
RAISED = 1.2      # as much bigger as tools/build_resurrection.py makes them

# who paints each (drawn/bosses.py), and who its AltTextures when it isn't the same: a still one is only
# made finer unless it's named here
LIGHTS = {**{k: "light" for k in (1, 2, 3, 4, 9)}, **{k: "gilded" for k in (5, 6, 7, 8)}}
VOID_ALTS = {**{k: "void_still" for k in (*range(1, 11), *range(18, 30))}, **{k: "dark" for k in range(11, 18)}}
SHADES = {k: "dark" for k in (1, 6, 7, 8, 9, 10, 11)}
FADING = {k: "skuld_fading" for k in range(5, 10)}
# whose remains, lying on their side, need a picture without what stands about it (water turned upright, fire)
FALLEN = {"Elder Thessal the Mermaid Goddess": "thessal_fallen", "Elder Limon the Sprite God": "limon_fallen",
          "Elder Ghost of Skuld": "skuld_fallen"}
# the arm it strikes with is out as the shot leaves, not half the attack later
QUICK = {"skuld"}
# two faces side by side: turning to each shot and back would swap them at every one
STEADY = {"Elder Limon the Sprite God"}
RAISABLE = {
    "Elder Dreadstump the Pirate King": ("dreadstump", {}),
    "Elder Arachna the Spider Queen": ("arachna", {}),
    "Elder Mixcoatl the Masked God": ("mixcoatl", {}),
    "Elder Stheno the Snake Queen": ("stheno", {}),
    "Elder Septavius the Ghost God": ("septavius", {}),
    "Elder Limon the Sprite God": ("limon", {}),
    "Elder Archdemon Malphas": ("malphas", {}),
    "Elder Lord Ruthven": ("ruthven", {}),
    "Elder Masked Party God": ("party_god", {}),
    "Elder Davy Jones": ("davy", {}),
    "Elder Thessal the Mermaid Goddess": ("thessal", {}),
    "Elder Tomb Defender": ("tomb_defender", {}),
    "Elder Tomb Support": ("tomb_support", {}),
    "Elder Tomb Attacker": ("tomb_attacker", {}),
    "Elder NM Green Dragon God": ("limoz", {}),
    "Elder NM Blue Dragon God": ("nikao", {}),
    "Elder NM Red Dragon God": ("pyyr", {}),
    "Elder NM Black Dragon God": ("feargus", {}),
    "Elder lod Ivory Wyvern": ("wyvern", LIGHTS),
    "Elder shtrs Bridge Sentinel": ("sentinel", {1: "sentinel", 2: "sentinel"}),
    "Elder shtrs Twilight Archmage": ("archmage", {}),
    "Elder shtrs The Forgotten King": ("king", {}),
    "Elder LH Marble Colossus": ("colossus", {}),
    "Elder LH Malus 2": ("malus", SHADES),
    "Elder LH Void Entity": ("void_entity", VOID_ALTS),
    "Elder Arena Ghost Bride": ("bride", {}),
    "Elder Arena Grave Caretaker": ("caretaker", {}),
    "Elder Ghost of Skuld": ("skuld", {**FADING, 12: "skuld", 13: "skuld"}),
    "Elder ic Esben the Unwilling": ("esben", {3: "light"}),
    "Elder Dr Terrible": ("terrible", {}),
    # (2 to 7 are the pets a green vat makes of it, 8 a coil's current in it)
    "Elder Horrific Creation": ("creation", {**{k: "plain" for k in range(2, 8)}, 8: "creation_charged"}),
}
# the Draconis hall's own dragons, their statues and doubles, Malus as he first shows himself, and what else
# wears a boss's pictures
OTHERS = {
    "Elder LOD Limoz the Veridian Dragon": ("limoz_hall", {}),
    "Elder LOD Nikao the Azure Dragon": ("nikao_hall", {}),
    "Elder LOD Pyyr the Crimson Dragon": ("pyyr_hall", {}),
    "Elder LOD Feargus the Obsidian Dragon": ("feargus_hall", {k: "smoke" for k in range(3, 8)}),
    "Elder Ivory Wyvern": ("wyvern", LIGHTS),
    "Elder LOD Mirror Wyvern": ("wyvern", {}),
    **{"Elder lod Mirror Wyvern%d" % k: ("mirror", {}) for k in (1, 2, 3, 4)},
    **{"Elder LOD Shade of Feargus " + k: ("feargus_hall", {}) for k in ("E", "N", "S", "W", "Ram")},
    "Elder LH Malus": ("malus", {k: "dark" for k in (1, 2, 3)}),
    **{"Elder LH Void Entity " + k: ("void_entity", VOID_ALTS) for k in "ENSW"},
    "Elder Green Dragon God": ("serpent", {}),
    **{"Elder LOD %s %s" % (n, k): ("statue", {}) for n in ("Limoz", "Nikao", "Pyyr", "Feargus") for k in ("Ivory Statue", "Ivory Support Statue", "Statue")},
    "Elder Thessal the Mermaid Goddess Wounded": ("thessal", {}),
    **{"Elder Area %d Controller" % k: ("skuld", {3: "skuld", 4: "skuld"}) for k in (1, 2, 3, 4)},
    **{"Elder Tomb %s Statue" % k: ("idol", {}) for k in ("Defender", "Support", "Attacker")},
    "Elder shtrs The Cursed Crown": ("cursed_crown", {6: "king"}),
}
# those that never stand quite still: they float, burn or beat their wings
RESTLESS = {n for n in (*RAISABLE, *OTHERS) if not re.search(
    "Dreadstump|Mixcoatl|Ruthven|Defender|Attacker|Colossus|Caretaker|Skuld|Davy|Terrible|Creation|Statue|Controller", n)}


def bosses():
    """{id: (its look, {its AltTextures})}: a look is what kind of picture it is, the sheet and the index it's
    in, its painter and the AltTexture that's drawn for."""
    with open(os.path.join(HERE, "originals.json"), encoding="utf-8") as f:
        originals = json.load(f)
    out = {}
    for name, (by, others) in {**RAISABLE, **OTHERS}.items():
        first = {}

        def look(spec, alt):
            if spec is None:
                return HIDDEN
            kind, sheet, index = spec
            who = others.get(alt, by if kind == "walk" else "plain" if alt else by)
            # (one picture for every state that has the same stock one, but for a state painted for itself)
            return first.setdefault((sheet, index, who == "creation_charged"), (kind, sheet, index, who, alt))
        out[name] = (look(originals[name]["look"], 0), {int(k): look(v, int(k)) for k, v in originals[name]["alts"].items()})
    return out


def fallen(name):
    """What a boss's remains look like: its first pose as FALLEN paints it, or the boss itself."""
    look, alts = bosses()[name]
    if name in FALLEN:
        return ("fallen", look[1], look[2], FALLEN[name], 0)
    return alts[1] if "Archmage" in name else look


def grown(own):
    """How many of the screen's pixels one of a boss's own was across, and is now."""
    return own if own > 13 else max(min(own * 1.12, 14), 6.5)


def sheets():
    """Every sheet of pictures by its name: {name: (file, width, height)} of a row or a cell."""
    with open(os.path.join(ROOT, "client-rs", "assets", "manifest.json"), encoding="utf-8") as f:
        m = json.load(f)
    return {**{s["name"]: (s["file"], s["w"], s["h"]) for s in m["image_sets"]},
            **{s["name"]: (s["file"], s["sheet_w"], s["sheet_h"]) for s in m["animated_chars"]}}


def paint(job):
    """A look's row of seven cells, or its one."""
    from elder.drawn import bosses as painters
    from elder.drawn import lift
    ((kind, sheet, index, who, alt), dead) = job
    name, w, h = sheets()[sheet]
    with Image.open(os.path.join(ASSETS, *name.split("/"))) as im:
        im = im.convert("RGBA")
        cols = im.width // w
        own = im.crop((index % cols * w, index // cols * h, index % cols * w + w, index // cols * h + h))
    frames = []
    poses = lift.poses(own) if kind == "walk" else lift.poses(own)[:1] if kind == "fallen" else [own]
    if kind == "walk" and who in QUICK:
        poses[3] = poses[4].crop((0, 0, 16, 16))
    for p, src in enumerate(poses):
        f = lift.Frame(src, p, dead, alt, who == "dark", salt=crc32(who.encode()) % 9973)
        getattr(painters, who)(f)
        if dead and who not in ("dark", "void_still", "light", "skuld", "skuld_fading", "limon"):
            f.cracks(5, seed=len(who))
        frames.append(f.done())
    return lift.row(frames) if kind == "walk" else frames[0]


def cells():
    """Each look's place: {(look, dead): (sheet, index)}, and the looks of each sheet in order."""
    where, order = {}, {k: [] for k in SHEETS}

    def place(look, dead):
        if look is HIDDEN or (look, dead) in where:
            return
        sheet = "states" if look[0] in ("still", "fallen") else "raised" if dead else "living"
        where[look, dead] = (sheet, len(order[sheet]))
        order[sheet].append((look, dead))
    for dead in (False, True):
        for name, (look, alts) in bosses().items():
            if dead and name not in RAISABLE:
                continue
            place(look, dead)
            for k in sorted(alts):
                place(alts[k], dead)
    for name in FALLEN:         # last, so no other changes its place
        place(fallen(name), False)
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


def detail(size, dead=False):
    """How many times finer than its size counts on: its pictures are twice as fine, and stand `grown`."""
    own = size * 5 / 100 / (RAISED if dead else 1)
    return "%g" % round(2 * own / grown(own), 3)


ART = r"<(?P<art>AnimatedTexture|Texture|RandomTexture)>.*?</(?P=art)>"


def patch(block, look, alts, dead, where, restless, steady=False):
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
    ours = "Detail|Restless" + ("|DontFaceAttacks" if steady else "")
    block = re.sub(r"[ \t]*<(%s)\b[^>]*(/>|>[^<]*</\1>)\r?\n?" % ours, "", block)
    # its own, not one of its shots'
    size = int(re.search(r"<Size>(\d+)</Size>", re.sub(r"<Projectile\b.*?</Projectile>", "", block, flags=re.S)).group(1))
    m = re.search(r"([ \t]*)" + ART, block, flags=re.S)
    nl = "\r\n" if "\r\n" in block else "\n"
    extra = nl + m.group(1) + "<Detail>%s</Detail>" % detail(size, dead) + ((nl + m.group(1) + "<Restless/>") if restless else "") + (
        (nl + m.group(1) + "<DontFaceAttacks/>") if steady else "")
    block = block[:m.start()] + m.group(1) + texture_xml(look, dead, where) + extra + block[m.end():]
    for k, v in kept.items():
        block = block.replace(k, v)
    return block


def wanted():
    """{object id: (look, alts, dead, restless, steady)}."""
    out = {}
    for name, (look, alts) in bosses().items():
        out[name] = (look, alts, False, name in RESTLESS, name in STEADY)
        if name in RAISABLE:
            out["Empowered " + name] = (look, alts, True, name in RESTLESS, name in STEADY)
            out[name + " Remains"] = (fallen(name), {}, False, False, False)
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
                look, alts, dead, restless, steady = spec
                return patch(m.group(0), look, alts, dead, where, restless, steady)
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
