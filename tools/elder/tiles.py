#!/usr/bin/env python3
"""The Elder dungeons' floors and walls: draws tools/elder/drawn/tiles.py into ElderTiles16x16.png and points
ElderGrounds.xml and ElderObjects.xml at it, in both copies of each.

    python tools/elder/tiles.py

tools/make_elder.py calls `build()` when it has written those files, which start from the regular dungeons'
tiles, darkened: a ground or a wall not named in drawn/tiles.py keeps that look. The floor round a brazier
("... Lit 1" to "Lit 6") is the same tile, brighter and warmer by the measure make_elder.py has for it. Only
the pictures change: what a ground does (its speed, what it burns, how it flows) is as it was."""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder.looks import IMAGES, XML_DIRS  # noqa: E402

SHEET, COLS = "elderTiles16x16", 64
LIT = re.compile(r"^(.*) Lit (\d)$")


def lit(img, level):
    """A floor as a brazier shows it."""
    from make_elder import FLOOR_TINT, LIGHT_GAIN, LIGHT_LEVELS, LIGHT_TINT
    f = level / LIGHT_LEVELS
    k = [(1 + LIGHT_GAIN * f) * (1 + (b / a - 1) * f) for a, b in zip(FLOOR_TINT, LIGHT_TINT)]
    bands = img.split()
    return Image.merge("RGBA", [b.point([min(255, round(v * m)) for v in range(256)]) for b, m in zip(bands, k)] + [bands[3]])


class Sheet:
    def __init__(self):
        self.cells, self.at = [], {}

    def add(self, img):
        key = img.convert("RGBA").tobytes()
        if key not in self.at:
            self.at[key] = len(self.cells)
            self.cells.append(img.convert("RGBA"))
        return self.at[key]

    def write(self):
        out = Image.new("RGBA", (COLS * 16, -(-len(self.cells) // COLS) * 16))
        for i, img in enumerate(self.cells):
            out.paste(img, (i % COLS * 16, i // COLS * 16))
        out.save(os.path.join(IMAGES, "ElderTiles16x16.png"), optimize=True)


def pictures(cells):
    one = "<Texture><File>%s</File><Index>%%d</Index></Texture>" % SHEET
    return one % cells[0] if len(cells) == 1 else "<RandomTexture>%s</RandomTexture>" % "".join(one % c for c in cells)


# a ground's or a wall's first picture, whatever parts of it have theirs further down
OWN = re.compile(r"<RandomTexture>.*?</RandomTexture>|<Texture>.*?</Texture>", re.S)


def swap(body, tag, new):
    """The picture inside <tag>, if the body has one."""
    return re.sub(r"(<%s>).*?(</%s>)" % (tag, tag), lambda m: m.group(1) + new + m.group(2), body, count=1, flags=re.S)


def ground(sheet, name, body):
    from elder.drawn import tiles
    m = LIT.match(name)
    base, level = (m.group(1), int(m.group(2))) if m else (name, 0)
    spec = tiles.FLOORS.get(base)
    if not spec:
        return body
    paint, n = spec

    def cell(fn, k):
        img = fn(5 + 7 * k)
        return sheet.add(lit(img, level) if level else img)
    parts = tiles.EDGES.get(base, {})
    # its parts are put aside, so that the first picture left is its own
    kept = {}

    def aside(q):
        tag = q.group(1)
        kept[tag] = swap(q.group(0), tag, pictures([cell(parts[tag], 0)])) if tag in parts else q.group(0)
        return "\0%s\0" % tag
    body = re.sub(r"<(Edge|Corner|InnerCorner|Top)>.*?</\1>", aside, body, flags=re.S)
    body = OWN.sub(lambda q: pictures([cell(paint, k) for k in range(n)]), body, count=1)
    return re.sub("\0(\\w+)\0", lambda q: kept[q.group(1)], body)


def side(sheet, name, body):
    from elder.drawn import tiles
    spec = tiles.WALLS.get(name)
    if not spec:
        return body
    paint, n, frames = spec
    looks = [[paint(5 + 7 * k, f) for f in range(frames)] for k in range(n)]
    top = pictures([sheet.add(looks[0][0][1])])
    kept = {}

    def aside(q):
        tag = q.group(1)
        if tag == "Animation":
            seen = iter(range(99))
            # the frames it had, burning; a window's flash is its second
            kept[tag] = re.sub(r"<Texture>.*?</Texture>", lambda t: pictures([sheet.add(looks[0][next(seen) % frames][0])]), q.group(0), flags=re.S) if frames > 1 else ""
        else:
            kept[tag] = swap(q.group(0), tag, top)
        return "\0%s\0" % tag
    body = re.sub(r"<(Top|Animation)\b.*?</\1>", aside, body, flags=re.S)
    body = OWN.sub(lambda q: pictures([sheet.add(looks[k][0][0]) for k in range(n)]), body, count=1)
    # a wall that joins its neighbours has a top for every way it can lie: one plain course does for all
    body = re.sub(r"(<(Dot|ShortLine|L|Line|T|Cross)Texture>).*?(</\2Texture>)", lambda q: q.group(1) + top[len("<Texture>"):-len("</Texture>")] + q.group(3), body, flags=re.S)
    return re.sub("\0(\\w+)\0", lambda q: kept[q.group(1)], body)


def build():
    sheet = Sheet()
    seen, grounds = set(), 0
    for d in XML_DIRS:
        for name, what, pattern in (("ElderGrounds.xml", ground, r'(<Ground type="\w+" id="Elder ([^"]+)">)(.*?)(</Ground>)'),
                                    ("ElderObjects.xml", side, r'(<Object type="\w+" id="Elder ([^"]+)">)((?:(?!</Object>).)*?<Class>(?:Wall|ConnectedWall|CaveWall)</Class>.*?)(</Object>)')):
            path = os.path.join(d, name)
            with open(path, encoding="utf-8", newline="") as f:
                text = f.read()

            def one(m):
                seen.add(m.group(2))
                return m.group(1) + what(sheet, m.group(2), m.group(3)) + m.group(4)
            new = re.sub(pattern, one, text, flags=re.S)
            if new != text:
                with open(path, "w", encoding="utf-8", newline="") as f:
                    f.write(new)
    from elder.drawn import tiles
    unknown = (set(tiles.FLOORS) | set(tiles.WALLS) | set(tiles.EDGES)) - seen
    if unknown:
        raise SystemExit("no such floor or wall: %s" % sorted(unknown))
    sheet.write()
    return len(sheet.cells)


if __name__ == "__main__":
    print("  %d floors and walls drawn" % build())
