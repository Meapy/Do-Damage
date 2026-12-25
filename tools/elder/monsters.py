#!/usr/bin/env python3
"""The Elder dungeons' smaller monsters', scenery's and traps' looks: their own 8x8 and 16x16 pictures
(originals_small.json says which) at twice the detail, with tools/elder/drawn/small.py's lights and strikes on
them. Draws them into sheets, and points the objects' XML at them, in both copies of each file.

    python tools/elder/monsters.py            draw, and point the XML at them
    python tools/elder/monsters.py --xml      only point the XML at the sheets as they are

tools/make_elder.py calls `apply()` when it has written its files, which start from the stock looks. The
bosses are tools/elder/looks.py's.

In originals_small.json, by the object's id: `look`, `["walk", sheet, index]` for a row of seven, `["still",
...]` for one picture or `["random", [sheet, index], ...]` for any of several; `alts`, its AltTextures' (null: it
can't be seen); `moves`, a still one that's walked from its one picture; `frames`, the pictures the stock game
swaps it through, which are its steps here; `restless`, one that never stands still; `size`, its `Size`."""
import argparse
import json
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from zlib import crc32

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder import looks as bosses  # noqa: E402

FILES = ("DoomedRealms.xml", "ElderHeroic.xml", "ElderObjects.xml", "ManorVault.xml")
CELL = 48
# {sheet: its columns}: a walking look is a row of seven cells
WALKS = ("elderMonsters48x48", "elderMonsters2x48x48")
THINGS = "elderThings48x48"
COLS = {**{k: 6 for k in WALKS}, THINGS: 40}
FULL = 252      # looks a sheet of rows holds in 2048 pixels


def short(name):
    """An object's id as drawn/small.py names it."""
    return re.match(r"Elder (?:shtrs |LH )?(.+)$", name).group(1)


@lru_cache(None)
def originals():
    with open(os.path.join(HERE, "originals_small.json"), encoding="utf-8") as f:
        return json.load(f)


def detail(name, side, size):
    """How many times finer its pictures are than its size counts on: they're twice as fine, and most stand
    a little taller than they did, the smallest more so."""
    from elder.drawn import small
    if re.search(small.STEADY, short(name)) or size * 5 / 100 > 13:
        tall = 1
    else:
        tall = 1.25 if side == 8 and size <= 125 else 1.12
    return round(2 / tall, 3)


@lru_cache(None)
def wanted():
    """{object id: (look, alts, detail, restless)}: a look is ("walk" or "still", its pictures, whose steps in
    drawn/small.py it takes), ("random", its looks) or ("hidden",)."""
    from elder.drawn import small
    sheets, data = bosses.sheets(), originals()
    owner = {}
    for name, o in data.items():
        if short(name) in small.WHAT:
            for spec in [o["look"], *o["alts"].values()]:
                for pic in (spec[1:] if spec and spec[0] == "random" else [spec[1:]] if spec else ()):
                    owner.setdefault(tuple(pic), short(name))
    out, left = {}, []
    for name, o in data.items():
        who = short(name) if short(name) in small.WHAT else owner.get(tuple(o["look"][1:])) if o["look"] else None
        if who is None:
            left.append(name)
            continue

        def look(spec, main):
            if spec is None:
                return bosses.HIDDEN
            if spec[0] == "random":
                return ("random", tuple(("still", (tuple(p),), who) for p in spec[1:]))
            pics = (tuple(spec[1:]),)
            if main and o.get("moves"):
                fr = [tuple(f) for f in o.get("frames", ())]
                return ("walk", tuple(fr[len(fr) * k // 3] for k in range(3)) if len(set(fr)) > 1 else pics, who)
            return (spec[0], pics, who)
        side = sheets[(o["look"][1][0] if o["look"][0] == "random" else o["look"][1])][2]
        out[name] = (look(o["look"], True), {int(k): look(v, False) for k, v in o["alts"].items()},
                     detail(name, side, o["size"]), bool(o.get("restless")))
    if left:
        raise SystemExit("no steps for these (tools/elder/drawn/small.py): %s" % left)
    return out


def pictures(look):
    """The looks a look is made of: a random one has several."""
    return look[1] if look[0] == "random" else (look,)


@lru_cache(None)
def cells():
    """({look: (sheet, index)}, {sheet: its looks in order})"""
    where, order = {}, {k: [] for k in COLS}
    for look, alts, _, _ in wanted().values():
        for one in [look] + [alts[k] for k in sorted(alts)]:
            for pic in pictures(one) if one[0] != "hidden" else ():
                if pic not in where:
                    sheet = THINGS if pic[0] == "still" else WALKS[len(order[WALKS[0]]) >= FULL]
                    where[pic] = (sheet, len(order[sheet]))
                    order[sheet].append(pic)
    return where, order


def own(sheet, index):
    """A stock picture or row of them, by its sheet."""
    name, w, h = bosses.sheets()[sheet]
    with Image.open(os.path.join(bosses.ASSETS, *name.split("/"))) as im:
        im = im.convert("RGBA")
        cols = im.width // w
        return im.crop((index % cols * w, index // cols * h, index % cols * w + w, index // cols * h + h))


def seated(im, strike=False):
    """A pose standing at the middle of a 16x16 one's foot, or of two of them side by side for a strike's."""
    out = Image.new("RGBA", (32 if strike else 16, 16), (0, 0, 0, 0))
    out.paste(im, ((16 - (im.height if im.width != 16 or strike else 16)) // 2, 16 - im.height))
    return out


def poses(look):
    """[(its pose, how it's bent)], and the side of its pictures."""
    from elder.drawn import small
    kind, pics, who = look
    ims = [own(*p) for p in pics]
    n, move = ims[0].height, small.WHAT[who][0]
    if kind == "still":
        return [(seated(ims[0]), None)], n
    if ims[0].width >= 7 * n:
        im, w = ims[0], ims[0].width // 7
        rows = [im.crop((x * w, 0, (x + (2 if x == 5 else 1)) * w, n)) for x in (0, 1, 2, 4, 5)]
        if move and all(not q.getbbox() or q.tobytes() == rows[0].tobytes() for q in rows[1:]):      # one picture, said over
            return [(seated(rows[0], x == 4), move) for x in range(5)], n
        # some have no strike of their own
        return [(seated(q if q.getbbox() else rows[0], x == 4), None) for x, q in enumerate(rows)], n
    if len(ims) == 1:
        ims = ims * 3
    else:
        move = None
    return [(seated(ims[k], p == 4), move) for p, k in enumerate((0, 1, 2, 0, 0))], n


def paint(look):
    """A look's row of seven cells, or its one."""
    from elder.drawn import lift, small
    who = look[2]
    drawn, n = poses(look)
    idle = len(drawn) == 5 and not drawn[1][1] and len({src.crop((0, 0, 16, 16)).tobytes() for src, _ in drawn}) == 1     # lying or kneeling
    frames = []
    for p, (src, move) in enumerate(drawn):
        black = max((max(c[:3]) for _, c in src.getcolors(4096) if c[3]), default=0) < 14      # a shadow it hides as
        f = small.Small(src, p, move, n, dark=black, salt=crc32(who.encode()) % 9973)
        for step in () if black else small.WHAT[who][1]:
            if step[0] != "strike" or step[1] == "nova" or not idle:
                getattr(small, step[0])(f, *step[1:])
        frames.append(f.done())
    return lift.row(frames) if look[0] == "walk" else frames[0]


def draw():
    _, order = cells()
    jobs = [j for v in order.values() for j in v]
    with ProcessPoolExecutor(max(1, min(8, (os.cpu_count() or 4) - 4))) as ex:
        done = dict(zip(jobs, ex.map(paint, jobs, chunksize=4)))
    for sheet, pics in order.items():
        cols, w = COLS[sheet], CELL if sheet == THINGS else CELL * 7
        out = Image.new("RGBA", (w * cols, CELL * ((len(pics) + cols - 1) // cols)), (0, 0, 0, 0))
        assert max(out.size) <= 2048, (sheet, out.size)
        for i, pic in enumerate(pics):
            assert done[pic].size == (w, CELL), (pic, done[pic].size)
            out.paste(done[pic], (i % cols * w, i // cols * CELL))
        out.save(os.path.join(bosses.IMAGES, sheet[0].upper() + sheet[1:] + ".png"))
        print("  %-22s %3d looks, %dx%d" % (sheet, len(pics), *out.size))


def texture_xml(look, where):
    if look[0] == "hidden":
        return "<Texture><File>invisible</File><Index>0</Index></Texture>"
    one = []
    for pic in pictures(look):
        sheet, i = where[pic]
        tag = "Texture" if pic[0] == "still" else "AnimatedTexture"
        one.append("<%s><File>%s</File><Index>0x%02x</Index></%s>" % (tag, sheet, i, tag))
    return one[0] if len(one) == 1 else "<RandomTexture>%s</RandomTexture>" % "".join(one)


def patch(block, spec, where):
    """An object's XML with its pictures changed: everything else stays as it's written."""
    look, alts, fine, restless = spec
    kept = {}

    def swap(one):
        return lambda _: texture_xml(one, where)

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
    extra = nl + m.group(1) + "<Detail>%g</Detail>" % fine + ((nl + m.group(1) + "<Restless/>") if restless else "")
    block = block[:m.start()] + m.group(1) + texture_xml(look, where) + extra + block[m.end():]
    for k, v in kept.items():
        block = block.replace(k, v)
    return block


def apply(files=FILES):
    """Points the monsters in these files, in both copies, at the sheets."""
    where, _ = cells()
    left = wanted()
    for d in bosses.XML_DIRS:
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
                return patch(m.group(0), spec, where)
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
