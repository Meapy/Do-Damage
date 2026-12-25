#!/usr/bin/env python3
"""The Elder dungeons' smaller monsters', scenery's and traps' looks: draws tools/elder/drawn/mobs1.py to
mobs5.py into sheets, and points the objects' XML at them, in both copies of each file.

    python tools/elder/monsters.py            draw, and point the XML at them
    python tools/elder/monsters.py --xml      only point the XML at the sheets as they are

tools/make_elder.py calls `apply()` when it has written its files, which start from the stock looks. The
bosses are tools/elder/looks.py's."""
import argparse
import importlib
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder import looks as bosses  # noqa: E402

FILES = ("DoomedRealms.xml", "ElderHeroic.xml", "ElderObjects.xml", "ManorVault.xml")
MODULES = ("mobs1", "mobs2", "mobs3", "mobs4", "mobs5")
# {sheet: (cell, columns)}: a walking look is a row of seven frames
SHEETS = {"elderMonsters48x48": (48, 6), "elderMonsters2x48x48": (48, 6), "elderGreater80x80": (80, 3), "elderThings48x48": (48, 20)}


def wanted():
    """{the object's id without its "Elder " and its dungeon's tag: (look, alts, detail, restless, module)}."""
    out = {}
    for mod in MODULES:
        for name, spec in importlib.import_module("elder.drawn." + mod).LOOKS.items():
            assert name not in out, name
            out[name] = spec + (mod,)
    return out


def pictures(look):
    """The pictures a look is made of: a random one has several."""
    return look[1] if look[0] == "random" else (look,)


def cells():
    """({look: (sheet, index)}, {sheet: its looks in order})"""
    where, order = {}, {k: [] for k in SHEETS}
    for look, alts, _, _, mod in wanted().values():
        for one in [look] + [alts[k] for k in sorted(alts)]:
            for pic in pictures(one) if one[0] in ("walk", "still", "random") else ():
                if pic in where:
                    continue
                big = getattr(pic[1], "big", False)
                assert not (big and pic[0] == "still"), pic
                sheet = "elderThings48x48" if pic[0] == "still" else "elderGreater80x80" if big else \
                    "elderMonsters48x48" if mod in ("mobs1", "mobs2", "mobs3") else "elderMonsters2x48x48"
                where[pic] = (sheet, len(order[sheet]))
                order[sheet].append(pic)
    return where, order


def paint(pic):
    from realm2.drawn import strip
    kind, fn, kw = pic
    if kind == "still":
        return fn(**dict(kw))
    return strip(lambda p: fn(p, **dict(kw)))[1]


def draw():
    _, order = cells()
    jobs = [j for v in order.values() for j in v]
    with ProcessPoolExecutor(max(1, min(8, (os.cpu_count() or 4) - 4))) as ex:
        done = dict(zip(jobs, ex.map(paint, jobs, chunksize=4)))
    for sheet, pics in order.items():
        cell, cols = SHEETS[sheet]
        w = cell if sheet == "elderThings48x48" else cell * 7
        out = Image.new("RGBA", (w * cols, cell * ((len(pics) + cols - 1) // cols)), (0, 0, 0, 0))
        assert max(out.size) <= 2048, (sheet, out.size)
        for i, pic in enumerate(pics):
            assert done[pic].size == (w, cell), (pic, done[pic].size)
            out.paste(done[pic], (i % cols * w, i // cols * cell))
        out.save(os.path.join(bosses.IMAGES, sheet[0].upper() + sheet[1:] + ".png"))
        print("  %-22s %3d looks, %dx%d" % (sheet, len(pics), *out.size))


def texture_xml(look, where, boss_cells):
    if look[0] == "hidden":
        return "<Texture><File>invisible</File><Index>0</Index></Texture>"
    if look[0] == "boss":       # one of the bosses' states: Malus's dot and slit
        return bosses.texture_xml(bosses.bosses()["Elder LH Malus 2"][1][{"dot": 1, "slit": 6}[look[1]]], False, boss_cells)
    one = []
    for pic in pictures(look):
        sheet, i = where[pic]
        tag = "Texture" if pic[0] == "still" else "AnimatedTexture"
        one.append("<%s><File>%s</File><Index>0x%02x</Index></%s>" % (tag, sheet, i, tag))
    return one[0] if len(one) == 1 else "<RandomTexture>%s</RandomTexture>" % "".join(one)


def patch(block, spec, where, boss_cells):
    """An object's XML with its pictures changed: everything else stays as it's written."""
    look, alts, detail, restless, _ = spec
    kept = {}

    def swap(one):
        return lambda _: texture_xml(one, where, boss_cells)

    def keep(m):
        k, n = "\0%d\0" % len(kept), int(m.group(1), 0)
        assert n in alts, (re.search(r'id="([^"]+)"', block).group(1), n)
        kept[k] = re.sub(bosses.ART, swap(alts[n]), m.group(0), count=1, flags=re.S)
        return k

    def portrait(m):
        kept["\0p\0"] = re.sub(bosses.ART, swap(look), m.group(0), count=1, flags=re.S)
        return "\0p\0"
    block = re.sub(r'<AltTexture id="(\w+)">.*?</AltTexture>', keep, block, flags=re.S)
    block = re.sub(r"<Portrait>.*?</Portrait>", portrait, block, count=1, flags=re.S)
    block = re.sub(r"[ \t]*<Animation\b.*?</Animation>\r?\n?", "", block, flags=re.S)      # it swaps old pictures in
    block = re.sub(r"[ \t]*<(Detail|Restless)\b[^>]*(/>|>[^<]*</\1>)\r?\n?", "", block)
    m = re.search(r"([ \t]*)" + bosses.ART, block, flags=re.S)
    nl = "\r\n" if "\r\n" in block else "\n"
    extra = nl + m.group(1) + "<Detail>%g</Detail>" % detail + ((nl + m.group(1) + "<Restless/>") if restless else "")
    block = block[:m.start()] + m.group(1) + texture_xml(look, where, boss_cells) + extra + block[m.end():]
    for k, v in kept.items():
        block = block.replace(k, v)
    return block


def short(name):
    """An object's id as the looks name it, or None."""
    m = re.match(r"Elder (?:shtrs |LH )?(.+)$", name)
    return m and m.group(1)


def apply(files=FILES):
    """Points the monsters in these files, in both copies, at the sheets."""
    where, _ = cells()
    boss_cells, _ = bosses.cells()
    left = wanted()
    for d in bosses.XML_DIRS:
        seen = set()
        for name in files:
            path = os.path.join(d, name)
            with open(path, encoding="utf-8", newline="") as f:
                text = f.read()

            def one(m):
                spec = left.get(short(m.group(2)))
                if not spec:
                    return m.group(0)
                seen.add(short(m.group(2)))
                return patch(m.group(0), spec, where, boss_cells)
            new = re.sub(r'<Object type="(\w+)" id="([^"]+)"[^>]*>.*?</Object>', one, text, flags=re.S)
            if new != text:
                with open(path, "w", encoding="utf-8", newline="") as f:
                    f.write(new)
        if set(files) == set(FILES) and set(left) - seen:
            raise SystemExit("no such monster in %s: %s" % (d, sorted(set(left) - seen)))
    return len(left)


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--xml", action="store_true", help="only point the XML at the sheets as they are")
    if not ap.parse_args().xml:
        draw()
    print("  %d looks given out" % apply())


if __name__ == "__main__":
    main()
