#!/usr/bin/env python3
"""The looks of Oryx's Sanctuary, Inferno and Elysium: draws floors.py, walls.py, things.py and actors.py onto the
OryxWorlds sheets and points the three worlds' XML at them, in both copies of each file.

    python tools/oryx_worlds/looks.py            draw, and point the XML at them
    python tools/oryx_worlds/looks.py --xml      only point the XML at them

tools/build_hash_cellar.py and tools/build_elysium.py call `main()` when they've written their files, which start from
the Sanctuary's stock looks, recoloured. The Sanctuary's own XML, and Oryx 4's in DoomedRealms.xml, are the game's:
stock.json keeps the looks they had, which those two scripts copy (`stock`) and these pictures are drawn from.
Only looks change. An object's `Size` stays as it was, `<Detail>` saying how much finer its pictures are, and who
fights stands a little taller than they did (GROWN)."""
import argparse
import json
import os
import re
import sys
import xml.etree.ElementTree as ET
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder.looks import ASSETS, IMAGES, ROOT, sheets as manifest  # noqa: E402

STOCK = os.path.join(HERE, "stock.json")
SERVER = os.path.join(ROOT, "source", "Shared", "resources", "xml")
CLIENT = os.path.join(ASSETS, "kabam", "rotmg", "assets")
FILES = [(os.path.join(SERVER, a), os.path.join(CLIENT, b)) for a, b in (
    ("prod/EmbeddedData_oryxSanctuaryGroundCXML.xml", "prod/xmls/oryxSanctuaryGround.xml"),
    ("prod/EmbeddedData_oryxSanctuaryObjectsCXML.xml", "prod/xmls/oryxSanctuaryObjects.xml"),
    ("prod/EmbeddedData_oryxSanctuaryUObjectsCXML.xml", "prod/xmls/oryxSanctuaryUObjects.xml"),
    ("prod/EmbeddedData_ProjectilesCXML.xml", "prod/xmls/Projectiles.xml"),
    ("custom/DoomedRealms.xml", "custom/xmls/DoomedRealms.xml"),
    ("custom/HashCellarGrounds.xml", "custom/xmls/HashCellarGrounds.xml"),
    ("custom/HashCellarObjects.xml", "custom/xmls/HashCellarObjects.xml"),
    ("custom/ElysiumGrounds.xml", "custom/xmls/ElysiumGrounds.xml"),
    ("custom/ElysiumObjects.xml", "custom/xmls/ElysiumObjects.xml"))]
OURS = "oryxWorlds"
# how many of their pixels go to one of what they were, where it isn't two
FINER = {"Oryx the Mad God 4": 4, "Knight of Doom": 4, "Tree of Doom": 4, "Oryx the Ascended God": 4}
GROWN = 1.12
# how much finer than its size counts on a picture is, where that isn't twice (a star's rays reach further than the
# stock one's, but not as far as that)
DETAIL = {"Stilling Star": 3, "Wounding Star": 3, "Swift Star": 3, "Blighting Star": 3, "Halo Orb": 2.6, "Elysian Cloud": 4, "Elysian Cloudlet": 4, "Elysian Palm": 4, "Elysian Pillar": 4}
FIGHTERS = re.compile("Protector|Warden")
# always in motion: afire, or light about them
RESTLESS = re.compile("Infernal|Brimstone|Cinder|Doom Cardinal|Oryx the|Ascended (?!Totem|Warden)")
# the Elysium's Void Entity is the Lost Halls', and wears what the Elder one does (tools/elder/looks.py)
VOID, VOID_AS = "Elysian Void Entity", "Elder LH Void Entity"

PICTURE = r"<(AnimatedTexture|RandomTexture|Texture)>.*?</\1>"
MADE = re.compile(r"[ \t]*<(Mosaic|Detail|Restless|TopOnGround|Glow)\b[^>]*(?:/>|>[^<]*</\1>)\r?\n?"
                  r"|[ \t]*<(Top|TopAnimate|ModelTexture)\b[^>]*>.*?</\2>\r?\n?", re.S)
LOOKS = ("AnimatedTexture", "RandomTexture", "Texture", "Animation", "AltTexture", "Color")


# -- the looks things had

def read_stock():
    if not os.path.exists(STOCK):
        return {}
    with open(STOCK, encoding="utf-8") as f:
        return json.load(f)


def pictures_of(xml):
    """Every picture named in a piece of XML, in its order: [(sheet, index)]."""
    return [(a.strip(), int(b, 0)) for a, b in re.findall(r"<File>([^<]*)</File>\s*<Index>([^<]*)</Index>", xml)]


def looks_in(block):
    """An object's or a ground's own looks, as they're written, spaces out."""
    e = ET.fromstring(block)
    return "".join(re.sub(r">\s+<", "><", ET.tostring(c, encoding="unicode").strip()) for c in e if c.tag in LOOKS)


def stock(table):
    """{id: element} of the game's own XML with the looks they had before this put its own on them."""
    kept = read_stock()
    for name, e in table.items():
        if name not in kept or OURS not in ET.tostring(e, encoding="unicode"):
            continue
        old = [c for c in e if c.tag in LOOKS or c.tag in ("Mosaic", "Detail", "Restless", "TopOnGround", "Top", "TopAnimate", "ModelTexture", "Glow")]
        at = list(e).index(old[0])
        for c in old:
            e.remove(c)
        for k, c in enumerate(ET.fromstring("<a>%s</a>" % kept[name])):
            e.insert(at + k, c)
    return table


_open = {}


def source(sheet, index):
    """A cell, or a character's row, of one of the game's sheets."""
    name, w, h = manifest()[sheet]
    if name not in _open:
        with Image.open(os.path.join(ASSETS, *name.split("/"))) as im:
            _open[name] = im.convert("RGBA")
    im = _open[name]
    cols = im.width // w
    return im.crop((index % cols * w, index // cols * h, index % cols * w + w, index // cols * h + h))


# -- the sheets

class Sheet:
    def __init__(self, name, w, h, cols):
        self.name, self.w, self.h, self.cols, self.cells, self.at = name, w, h, cols, [], {}

    def add(self, im):
        im = im.convert("RGBA")
        assert im.size == (self.w, self.h), (self.name, im.size)
        key = im.tobytes()
        if key not in self.at:
            self.at[key] = len(self.cells)
            self.cells.append(im)
        return self.at[key]

    def run(self, p):
        """A floor's picture cut into its squares, which follow one another: the first one's place."""
        w, h = p.shape[1] // self.w, p.shape[0] // self.h
        key = p.tobytes()
        if key not in self.at:
            self.at[key] = len(self.cells)
            self.cells += [Image.fromarray(p[y * 16:y * 16 + 16, x * 16:x * 16 + 16]) for y in range(h) for x in range(w)]
        return self.at[key], w, h

    def xml(self, index, tag="Texture"):
        return "<%s><File>%s</File><Index>0x%02x</Index></%s>" % (tag, self.name, index, tag)

    def write(self):
        out = Image.new("RGBA", (self.w * self.cols, self.h * max(1, -(-len(self.cells) // self.cols))))
        for i, im in enumerate(self.cells):
            out.paste(im, (i % self.cols * self.w, i // self.cols * self.h))
        out.save(os.path.join(IMAGES, self.name[0].upper() + self.name[1:] + ".png"), optimize=True)


def new_sheets():
    out = {n: Sheet("%s%dx%d" % (OURS, n, n), n, n, 1024 // n) for n in (16, 32, 48, 64)}
    out.update(right=Sheet(OURS + "Chars48x48", 336, 48, 2), down=Sheet(OURS + "CharsDown48x48", 336, 48, 2),
               god=Sheet(OURS + "God64x64", 448, 64, 1), gods=Sheet(OURS + "GodsDown80x80", 560, 80, 1))
    return out


# -- what each is given

def laid(name):
    """A floor's picture, and that of what moves over it."""
    from . import floors
    return name, floors.quiet(name, floors.FLOORS[name]()), floors.quiet(name, floors.OVER[name][0]()) if name in floors.OVER else None


def ground(s, body, name, pictures):
    from . import floors
    p, over = pictures[name]
    at, w, h = s[16].run(p)
    own = s[16].xml(at) + ('<Mosaic w="%d" h="%d" run="true"/>' % (w, h) if w * h > 1 else "")
    if name in floors.OVER:
        moves = floors.OVER[name][1]
        at, w, h = s[16].run(over)
        own += '<Top>%s<Mosaic w="%d" h="%d" run="true"/></Top><TopOnGround/>%s' % (s[16].xml(at), w, h, moves)
    q = p[..., :3].reshape(-1, 3).mean(0)
    body = re.sub(r"[ \t]*<Color>[^<]*</Color>\r?\n?", "", MADE.sub("", body))
    return re.sub(PICTURE, lambda _: own + "<Color>0x%02X%02X%02X</Color>" % tuple(int(round(v)) for v in q), body, count=1, flags=re.S)


def wall(s, body, name):
    from . import walls
    cells = [s[32].xml(s[32].add(Image.fromarray(c))) for c in walls.cells(name)]
    own = cells[0] + ("".join("<ModelTexture>%s</ModelTexture>" % re.sub("</?Texture>", "", c) for c in cells) if len(cells) > 1 else "")
    return re.sub(PICTURE, lambda _: own, MADE.sub("", body), count=1, flags=re.S)


def detailed(body, detail, restless=False):
    """`<Detail>` (and `<Restless/>`) before the object's first look."""
    m = re.search(r"([ \t]*)<(?:AnimatedTexture|RandomTexture|Texture)>", body)
    nl = "\r\n" if "\r\n" in body else "\n"
    return body[:m.start()] + m.group(1) + "<Detail>%g</Detail>" % round(detail, 3) + nl + (m.group(1) + "<Restless/>" + nl if restless else "") + body[m.start():]


def outside(body, fn):
    """`fn` on the part of an object that isn't its shots, which have pictures and sizes of their own (or its
    Portrait, which nothing shows)."""
    shots = []

    def keep(m):
        shots.append(m.group(0))
        return "\0%d\0" % (len(shots) - 1)
    body = fn(re.sub(r"<(Projectile|Portrait)\b.*?</\1>", keep, body, flags=re.S))
    return re.sub("\0(\\d+)\0", lambda m: shots[int(m.group(1))], body)


def thing(s, body, name, old):
    from . import things
    size, sources, paint = things.THINGS[name]
    # one drawn from a sheet that's made anew each time: whatever its look was there
    old = [q for q in old if q[0] != "invisible"]
    sources = [old[k] if sheet.startswith("elysium") else (sheet, i) for k, (sheet, i) in enumerate(sources)]
    cells = [s[size].add(paint(source(*q), max(0, k - 1) if "Flame" in name else k)) for k, q in enumerate(sources)]

    def swap(body):
        body = MADE.sub("", body)
        n = iter(cells)

        def one(m):
            if "<File>invisible</File>" in m.group(0):
                return m.group(0)
            i = next(n, None)
            return m.group(0) if i is None else re.sub(r"<File>.*?</Index>", lambda _: re.sub("</?Texture>", "", s[size].xml(i)), m.group(0), flags=re.S)
        body = re.sub(r"<Texture>.*?</Texture>", one, body, flags=re.S)
        if next(n, None) is not None:
            raise SystemExit("%s has fewer looks than were drawn" % name)
        return detailed(body, 2 / GROWN if FIGHTERS.search(name) else DETAIL.get(name, 2))
    return outside(body, swap)


def actor(s, body, name):
    from . import actors
    looks = {}
    for k, (kind, sheet, index, paint) in actors.ACTORS[name].items():
        if kind == "still":
            im = paint(source(sheet, index), 0)
            looks[k] = s[im.width].xml(s[im.width].add(im))
        else:
            im = actors.row(source, sheet, index, paint)
            looks[k] = s[kind].xml(s[kind].add(im), "AnimatedTexture")
    fine = GROWN / FINER.get(name, 2)

    def swap(body):
        body = MADE.sub("", body)
        alts = {}

        def alt(m):
            k = int(m.group(1), 0)
            alts[k] = re.sub(PICTURE, lambda _: looks[k], m.group(0), count=1, flags=re.S) if k in looks else m.group(0)
            return "\1%d\1" % k
        body = re.sub(r'<AltTexture id="(\w+)">.*?</AltTexture>', alt, body, flags=re.S)
        body = re.sub(PICTURE, lambda _: looks[0], body, count=1, flags=re.S)
        body = detailed(body, 1 / fine, bool(RESTLESS.search(name)))
        return re.sub("\1(\\d+)\1", lambda m: alts[int(m.group(1))], body)
    return outside(body, swap)


def shot(s, body, name, old):
    from . import things
    from . import shots
    body = re.sub(r"[ \t]*<Animation\b(?:(?!</Animation>).)*%s.*?</Animation>\r?\n?" % OURS, "", body, flags=re.S)
    drawn = shots.of(name)
    if drawn:
        n = 2 * source(*old[0]).width
        frames = [shots.draw(*drawn, n, k) for k in range(3 if drawn[0] in shots.MOVING else 1)]
        cells = [s[n].xml(s[n].add(im)) for im in frames]
        im, own = frames[0], cells[0]
        if len(cells) > 1:
            own += '<Animation prob="1.0">%s</Animation>' % "".join('<Frame time="0.09">%s</Frame>' % c for c in cells)
    else:
        im = things.shot(source(*old[0]))
        own = s[im.width].xml(s[im.width].add(im))
    if max(things.light_of(im)) - min(things.light_of(im)) > 40:
        own += '<Glow size="0.9" strength="0.16">0x%02X%02X%02X</Glow>' % things.light_of(im)
    return re.sub(PICTURE, lambda _: own, MADE.sub("", body), count=1, flags=re.S)


def void_entity(body):
    from elder import looks as elder, shots
    where, _ = elder.cells()
    look, alts = elder.bosses()[VOID_AS]
    body = elder.patch(body, look, alts, False, where, True)
    return shots.patch(body, VOID, shots.dungeons()[VOID_AS])


def is_shot(name, body, old):
    from . import shots
    return "<Class>Projectile</Class>" in body and (
        name in shots.NAMED or
        name.startswith("O3 ") and old and old[0][0].startswith("oryxSanctuaryObjects")
        or old and re.match("elysium|hashCellar", old[0][0]))


def build(draw=True):
    from . import actors, floors, things, walls
    s, kept, seen = new_sheets(), read_stock(), set()
    done = {}
    with ProcessPoolExecutor(min(6, os.cpu_count() or 1)) as pool:      # (they're most of the work)
        pictures = {n: (p, q) for n, p, q in pool.map(laid, floors.FLOORS, chunksize=4)}

    def one(m):
        body, name = m.group(0), m.group(2)
        if name == VOID:
            seen.add(name)
            return void_entity(body)
        known = name in floors.FLOORS or name in walls.WALLS or name in things.THINGS or name in actors.ACTORS
        if not known and "<Class>Projectile</Class>" not in body:
            return body
        if OURS not in body:                        # as the game, or its script, has it
            look = looks_in(body)
            if not known and not is_shot(name, body, pictures_of(look)):
                return body
            if kept.setdefault(name, look) != look:
                kept[name] = look
        elif name not in kept:
            raise SystemExit("nothing says how %s looked before" % name)
        seen.add(name)
        old = pictures_of(kept[name])
        key = (name, body)
        if key not in done:
            done[key] = (ground(s, body, name, pictures) if name in floors.FLOORS else wall(s, body, name) if name in walls.WALLS else
                         thing(s, body, name, old) if name in things.THINGS else actor(s, body, name) if name in actors.ACTORS else shot(s, body, name, old))
        return done[key]
    changed = []
    for pair in FILES:
        for path in pair:
            with open(path, encoding="utf-8", newline="") as f:
                text = f.read()
            new = re.sub(r'<(Object|Ground) type="\w+" id="([^"]+)"[^>]*>.*?</\1>', one, text, flags=re.S)
            if new != text:
                changed.append((path, new))
    left = (set(floors.FLOORS) | set(walls.WALLS) | set(things.THINGS) | set(actors.ACTORS) | {VOID}) - seen
    if left:
        raise SystemExit("no such thing: %s" % sorted(left))
    for path, new in changed:
        with open(path, "w", encoding="utf-8", newline="") as f:
            f.write(new)
    if draw:
        for sheet in s.values():
            sheet.write()
    with open(STOCK, "w", encoding="utf-8", newline="\n") as f:
        json.dump(kept, f, indent=1, sort_keys=True)
        f.write("\n")
    return len(seen), {k: len(v.cells) for k, v in s.items()}


def main(argv=()):
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--xml", action="store_true", help="only point the XML at the sheets as they are")
    n, cells = build(not ap.parse_args(list(argv)).xml)
    print("%d looks of Oryx's three worlds: %s" % (n, ", ".join("%s %d" % q for q in cells.items())))


if __name__ == "__main__":
    from oryx_worlds import looks
    looks.main(sys.argv[1:])
