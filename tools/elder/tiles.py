#!/usr/bin/env python3
"""The Elder dungeons' floors and walls: draws tools/elder/drawn/floors.py and walls.py into ElderTiles16x16.png
and points ElderGrounds.xml and ElderObjects.xml at it, in both copies of each.

    python tools/elder/tiles.py

tools/make_elder.py calls `build()` when it has written those files, which start from the regular dungeons'
tiles, darkened: a ground or a wall not named there keeps that look. A floor's picture is many squares wide, cut
up and laid by position (`<Mosaic run>`: the squares follow each other in the sheet); water, lava and the void
flow under theirs, and most have a second picture moving over it (`<Top>`, `<TopAnimate>`). The floor round a
brazier ("... Lit 1" to "Lit 6") is the same picture under a lamp (`<Light>`), brighter and warmer by the measure
make_elder.py has for it. Only the looks change: what a ground does (its speed, what it burns) is as it was."""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder.looks import IMAGES, XML_DIRS  # noqa: E402

SHEET, COLS = "elderTiles16x16", 64
LIT = re.compile(r"^(.*) Lit (\d)$")


def light(level):
    """What a brazier so near makes of a floor's colours."""
    from make_elder import FLOOR_TINT, LIGHT_GAIN, LIGHT_LEVELS, LIGHT_TINT
    f = level / LIGHT_LEVELS
    return "<Light>%s</Light>" % ",".join("%.3f" % ((1 + LIGHT_GAIN * f) * (1 + (b / a - 1) * f)) for a, b in zip(FLOOR_TINT, LIGHT_TINT))


class Sheet:
    def __init__(self):
        self.cells, self.at, self.runs = [], {}, {}

    def run(self, picture):
        """A wide picture's squares, one after another: the first one's place, and how many across and down."""
        h, w = picture.shape[0] // 16, picture.shape[1] // 16
        key = picture.tobytes()
        if key not in self.runs:
            self.runs[key] = len(self.cells)
            self.cells += [Image.fromarray(picture[y * 16:y * 16 + 16, x * 16:x * 16 + 16]) for y in range(h) for x in range(w)]
        return self.runs[key], w, h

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


PAINTED = {}


def painted(fn):
    """A floor's picture, calmed, drawn once however many grounds show it; what moves over one is thinner instead."""
    from elder.drawn.ground import calm, dimmed
    if fn not in PAINTED:
        p = fn().copy()
        if (p[..., 3] < 255).any():
            p[..., 3] = (p[..., 3] * .6).round()
        else:
            p[..., :3] = dimmed(calm(p[..., :3])).round().clip(0, 255)
        PAINTED[fn] = p
    return PAINTED[fn]


def laid(sheet, picture):
    at, w, h = sheet.run(picture)
    return (pictures([at]) + ('<Mosaic w="%d" h="%d" run="true"/>' % (w, h) if w * h > 1 else ""))


def average(picture):
    q = picture[..., :3].reshape(-1, 3).mean(0)
    return "<Color>0x%02X%02X%02X</Color>" % tuple(int(round(v)) for v in q)


MADE = re.compile(r"<(Mosaic)\b[^>]*/>|<Light>[^<]*</Light>|<TopOnGround/>|<Made/>")


def ground(sheet, name, body):
    from elder.drawn import edges, floors
    m = LIT.match(name)
    base, level = (m.group(1), int(m.group(2))) if m else (name, 0)
    spec = floors.FLOORS.get(base)
    if not spec:
        return body
    # as it was before this was last run over it
    body = MADE.sub("", body)
    paint, over, moves = spec if isinstance(spec, tuple) else (spec, floors.TOPS.get(base), None)
    parts = edges.EDGES.get(base, {})
    if over:
        body = re.sub(r"\s*<TopAnimate\b.*?</TopAnimate>", "", re.sub(r"\s*<Top>.*?</Top>", "", body, flags=re.S), flags=re.S)
    # its parts are put aside, so that the first picture left is its own
    kept = {}

    def aside(q):
        tag = q.group(1)
        kept[tag] = swap(q.group(0), tag, pictures([sheet.add(parts[tag](5))])) if tag in parts else q.group(0)
        return "\0%s\0" % tag
    body = re.sub(r"<(Edge|Corner|InnerCorner|Top)>.*?</\1>", aside, body, flags=re.S)
    picture = painted(paint)
    own = laid(sheet, picture)
    if level:
        own += light(level)
    if over:
        own += "<Top>%s</Top><TopOnGround/>%s" % (laid(sheet, painted(over)), moves or "")
    body = OWN.sub(lambda q: own, body, count=1)
    # what the minimap shows: the whole picture's colour, not one square's
    body = re.sub(r"\s*<Color>[^<]*</Color>", "", body)
    body = body.replace(own, own + average(picture), 1)
    return re.sub("\0(\\w+)\0", lambda q: kept[q.group(1)], body)


STIRS = re.compile(r'\s*<Animation prob="1" period="[\d.]+" sync="true">.*?</Animation>', re.S)


def side(sheet, name, body):
    from elder.drawn import walls
    spec = walls.WALLS.get(name)
    if not spec:
        return body
    paint, n, frames, time = spec
    looks = [[paint(5 + 7 * k, f) for f in range(frames)] for k in range(n)]
    tops = [sheet.add(paint(5 + 7 * k, 0)[1]) for k in range(walls.CAPS)]
    top = pictures(tops[:1])
    shown = lambda f: pictures([sheet.add(looks[k][f][0]) for k in range(n)])
    kept = {}
    if time or frames == 1:
        body = STIRS.sub("", body)

    def aside(q):
        tag = q.group(1)
        if tag == "Animation":
            seen = iter(range(99))
            # the frames it had, burning; a window's flash is its second
            kept[tag] = re.sub(r"<Texture>.*?</Texture>", lambda t: pictures([sheet.add(looks[0][next(seen) % frames][0])]), q.group(0), flags=re.S) if frames > 1 else ""
        else:
            kept[tag] = swap(q.group(0), tag, pictures(tops))
        return "\0%s\0" % tag
    body = re.sub(r"<(Top|Animation)\b.*?</\1>", aside, body, flags=re.S)
    stir = ""
    if time and frames > 1:
        # all of one kind together, over and over: a wall breathes as one
        stir = '<Animation prob="1" period="%g" sync="true">%s</Animation>' % (round(time * frames, 3), "".join('<Frame time="%g">%s</Frame>' % (time, shown(f)) for f in range(frames)))
    body = OWN.sub(lambda q: shown(0) + stir, body, count=1)
    # a wall that joins its neighbours has a top for every way it can lie: one plain course does for all
    body = re.sub(r"(<(Dot|ShortLine|L|Line|T|Cross)Texture>).*?(</\2Texture>)", lambda q: q.group(1) + top[len("<Texture>"):-len("</Texture>")] + q.group(3), body, flags=re.S)
    return re.sub("\0(\\w+)\0", lambda q: kept[q.group(1)], body)


def way(sheet, name, body):
    """A way laid over what burns, an object flat on its square: its looks, one picked for each square."""
    from elder.drawn import floors
    paint = floors.PATHS.get(name)
    if not paint:
        return body
    return OWN.sub(lambda q: pictures([sheet.add(Image.fromarray(p)) for p in paint()]), body, count=1)


def build():
    sheet = Sheet()
    seen, grounds = set(), 0
    for d in XML_DIRS:
        for name, what, pattern in (("ElderGrounds.xml", ground, r'(<Ground type="\w+" id="Elder ([^"]+)">)(.*?)(</Ground>)'),
                                    ("ElderObjects.xml", side, r'(<Object type="\w+" id="Elder ([^"]+)">)((?:(?!</Object>).)*?<Class>(?:Wall|ConnectedWall|CaveWall)</Class>.*?)(</Object>)'),
                                    ("ElderObjects.xml", way, r'(<Object type="\w+" id="Elder ([^"]+)">)((?:(?!</Object>).)*?<DrawOnGround ?/>.*?)(</Object>)')):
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
    from elder.drawn import edges, floors, walls
    unknown = (set(floors.FLOORS) | set(floors.TOPS) | set(walls.WALLS) | set(edges.EDGES) | set(floors.PATHS)) - seen
    if unknown:
        raise SystemExit("no such floor or wall: %s" % sorted(unknown))
    sheet.write()
    return len(sheet.cells)


if __name__ == "__main__":
    print("  %d floors and walls drawn" % build())
