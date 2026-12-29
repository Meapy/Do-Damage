"""Oryx the Mad God 3, painted at twice his old picture's detail on the poses he's always had: black plate with its
edges caught by the light, a crimson cloak hemmed with gold, runes alight down his sword and a rimmed, riveted shield.
He fills his cell of 64."""
import math

from PIL import Image

from elder.drawn.lift import CLEAR, finer, rgb

from .court import SANCTUARY, Courtier

CELL, OX, OY = 64, 0, 0
INKS = {**SANCTUARY,
        "plate": ("#05050a", "#13131c", "#272734", "#454558", "#7c7c98", "#c4c4dc"),
        "cloth": ("#180414", "#3c0a22", "#741230", "#b02038", "#e8504c"),
        "blade": ("#54586c", "#8c94ac", "#c4cce0", "#f0f4fc", "#ffffff"),
        "horn": ("#5c5464", "#9c98a8", "#d4d0d8", "#f8f6f4", "#ffffff"),
        "mark": ("#8c90a8", "#c4c8dc", "#f0f2fc", "#ffffff", "#ffffff")}
WHITES = ("ffffff", "bebebe", "9d9d9d")
WHITES = [rgb("#" + h) for h in WHITES]


class God(Courtier):
    def __init__(self, src, p):
        self.src, self.p, self.inks, self.who, self.dead, self.alt, self.salt = src, p, INKS, "Oryx", False, 0, 51
        self.w, self._blobs, self.found, self.kind, self.rank = CELL, None, {}, {}, {}
        s = src.load()
        solid = {(x, y): s[x, y][:3] for y in range(32) for x in range(32) if s[x, y][3]}
        # (his cloak has a thread of the same red)
        red = [q for q, c in solid.items() if c == rgb("#b81e1e") and 9 < q[0] < 24 and q[1] < 18]
        top = min(y for _, y in red)
        self.red = [q for q in red if q[1] <= top]
        ex, ey = sum(x for x, _ in self.red) / 2, top
        self.brow = ex, ey
        self.part = {}
        left = {q for q, c in solid.items() if c in WHITES}
        parts = []
        while left:
            todo, blob = [left.pop()], set()
            while todo:
                x, y = todo.pop()
                blob.add((x, y))
                for q in ((x + i, y + j) for i in (-1, 0, 1) for j in (-1, 0, 1)):
                    if q in left:
                        left.remove(q)
                        todo.append(q)
            parts.append(blob)
        parts.sort(key=len, reverse=True)
        for k, b in enumerate(parts):
            cx, cy = sum(x for x, _ in b) / len(b), sum(y for _, y in b) / len(b)
            g = "blade" if k == 0 else "mark" if cy > ey + 3 else "horn"
            for q in b:
                self.part[q] = g
        flat = src.copy()
        d = flat.load()
        for q in self.red:
            d[q] = (0, 0, 0, 255)
        fine = finer(flat)
        f, d = fine.load(), flat.load()
        self.body, self.back, self.front = (Image.new("RGBA", (CELL, CELL), CLEAR) for _ in range(3))
        for y in range(64):
            for x in range(64):
                own = (x // 2, y // 2)
                c = f[x, y]
                if d[own][3] and self.part.get(own) == "mark":
                    c = d[own]
                elif c[3] and c[:3] in WHITES and self.part.get(own) is None:
                    c = d[own] if d[own][3] else c
                if not c[3]:
                    continue
                q = x + OX, y + OY
                c = c[:3]
                near = self.part.get(own) or next((self.part[own[0] + i, own[1] + j] for i, j in ((0, -1), (0, 1), (-1, 0), (1, 0)) if (own[0] + i, own[1] + j) in self.part), "horn")
                g, r = ((near, {0: 1, 1: .55, 2: .15}[WHITES.index(c)]) if c in WHITES else
                        ("cloth", {"4e0e34": .3, "7a122b": .85, "b81e1e": 1}["%02x%02x%02x" % c]) if c[0] > c[1] + 30 else
                        ("plate", {0: 0, 0x1c: .55, 0x31: 1}[c[0]]))
                self.kind[q], self.rank[q] = g, r
        self.tones()

    def at(self, x, y):
        return OX + 2 * x, OY + 2 * y

    def solid(self, x, y):
        return (int(x), int(y)) in self.kind

    def px(self, x, y, c, on="front"):
        x, y = int(math.floor(x)), int(math.floor(y))
        if 0 <= x < CELL and 0 <= y < CELL:
            getattr(self, on).putpixel((x, y), rgb(c) + (255,))

    def tones(self):
        kind, rank = self.kind, self.rank
        tops = {}
        for (x, y), g in kind.items():
            tops[x, g] = min(y, tops.get((x, g), 999))
        self.tone = {}
        for (x, y), g in kind.items():
            r = rank[x, y]

            def n(i, j):
                return kind.get((x + i, y + j)), rank.get((x + i, y + j), -1)
            up, lf, dn, rt = n(0, -1), n(-1, 0), n(0, 1), n(1, 0)
            t = (.1 + .42 * r) if g == "plate" else .26 + .46 * r
            if g == "plate":
                # each plate stands up from the dark between: a bright lip above, its shadow below
                t += .34 if not up[0] else .22 if up[0] == g and up[1] < r - .3 else -.05 if up[0] != g else 0
                t += .2 if not lf[0] else .1 if lf[0] == g and lf[1] < r - .3 else 0
                t -= .12 if not dn[0] else .1 if dn[0] == g and dn[1] < r - .3 else 0
                t -= .08 if not rt[0] else 0
            else:
                t += .18 if not up[0] else -.16 if up[0] != g else 0
                t += .12 if not lf[0] else 0
                t -= .22 if not dn[0] else 0
                t -= .14 if not rt[0] else 0
            if g == "cloth":
                deep = min(1, max(0, (y - tops[x, g]) / 14))
                t += .2 * math.sin(x * .95 + math.sin(y * .22 + self.p * 1.9) * 1.3) * (.4 + .6 * deep)
            elif g == "horn":
                t += .06 if y % 4 < 2 else -.08
            self.tone[x, y] = t
        self.lay()

    def ink(self, g, t):
        t = round(max(0, min(1, t)) * 10) / 10
        r = self.inks[g]
        t *= len(r) - 1
        i = min(len(r) - 2, int(t))
        a, b = rgb(r[i]), rgb(r[i + 1])
        return tuple(int(round(p + (q - p) * (t - i))) for p, q in zip(a, b))


def oryx(src, p):
    f = God(src, p)
    gold, eye = INKS["gold"], INKS["eye"]
    f.hem(low=OY + 50)
    # where his cloak shows over the pauldrons, a gold edge to it
    bx, by = f.at(*f.brow)
    for x, y in f.of("cloth"):
        if y < by + 14 and (x, y - 1) not in f.kind:
            f.to((x, y), "trim", .72)
    # a circlet round his helm, its stone alight; the seam of the visor under it
    for k in range(-5, 6):
        q = int(bx + k + .5), int(by - 5 + (abs(k) > 2) + (abs(k) > 4))
        if f.kind.get(q) == "plate":
            f.to(q, "trim", .9 - abs(k) * .09)
    f.gem(int(bx), int(by - 6))
    # the breastplate's rim, and Oryx's horns on it in gold
    cx, cy = int(bx), int(by + 13)
    for i, j, k in ((-4, -2, 3), (-4, -1, 2), (-3, 0, 3), (-2, 1, 2), (-1, 1, 3), (5, -2, 3), (5, -1, 2), (4, 0, 2), (3, 1, 2), (2, 1, 2), (0, 2, 3), (1, 2, 2), (0, 3, 2), (1, 3, 1)):
        if f.kind.get((cx + i, cy + j)) == "plate":
            f.px(cx + i, cy + j, gold[k])
    # his belt
    belt = [(x, y) for x, y in f.of("plate") if cy + 10 <= y <= cy + 11 and abs(x - cx - .5) < 7]
    for x, y in belt:
        f.to((x, y), "trim", .62 if y == cy + 10 else .3)
    if belt:
        f.gem(cx, cy + 10)
    shield(f)
    sword(f)
    # his eyes: slanted, white hot at the inner corners, fire drawn off them
    r = eye
    for x, y in f.red:
        X, Y = f.at(x, y)
        s = -1 if x < f.brow[0] else 1
        f.pool(X + .5, Y + 1, 3, r[1], .3)
    for x, y in f.red:
        X, Y = f.at(x, y)
        s = -1 if x < f.brow[0] else 1
        o, i = (X, X + 1) if s < 0 else (X + 1, X)
        for a, b, k in ((o + s, Y - 1, 1), (o, Y, 2), (o + s, Y, 2), (i, Y, 1), (o, Y + 1, 3), (i, Y + 1, 4), (o + s, Y + 1, 1), (i, Y + 2, 2),
                        (o + 2 * s, Y - 1 - (p % 2), 1)):
            f.px(a, b, r[k])
    f.motes(5, (r[4], r[3], r[2], r[1], r[0]), seed=3, box=(2, 6, 62, 60), big=.3)
    return f.done()


def shield(f):
    """Steel round its edge with rivets in it, its cross standing out."""
    mark = f.of("mark")
    if not mark:
        return
    mx = sum(x for x, _ in mark) / len(mark)
    seen, todo = set(), [q for q in f.of("plate") if f.rank[q] > .4 and abs(q[0] - mx) < 7 and any((q[0] + i, q[1]) in mark for i in range(-3, 4))]
    while todo:
        q = todo.pop()
        if q in seen or f.kind.get(q) not in ("plate", "mark") or f.kind[q] == "plate" and f.rank[q] < .3 or abs(q[0] - mx) > 9:
            continue
        seen.add(q)
        todo += [(q[0] + 1, q[1]), (q[0] - 1, q[1]), (q[0], q[1] + 1), (q[0], q[1] - 1)]
    rim = {(x + i, y + j) for x, y in seen for i in (-1, 0, 1) for j in (-1, 0, 1)} - seen
    for x, y in rim:
        if f.kind.get((x, y)) == "plate":
            lit = (x - 1, y) not in seen and (x, y - 1) not in seen and ((x + 1, y) in seen or (x, y + 1) in seen)
            f.to((x, y), "trim", .72 if lit else .38)
    for x, y in seen:                               # it curves: lighter to its left, dark at its right
        if f.kind[x, y] == "plate":
            f.to((x, y), "plate", .46 - (x - mx) * .028 - (y - sum(b for _, b in mark) / len(mark)) * .01)
    for x, y in mark:
        q = x + 1, y + 1
        if q in seen and f.kind[q] == "plate":
            f.to(q, "plate", .05)
    f.pool(mx, sum(y for _, y in mark) / len(mark), 7, "#b8c4ff", .16)


def sword(f):
    """Its middle hollowed, runes down it alight, its edge bright."""
    blade = set(f.of("blade"))
    if len(blade) < 30:
        return
    xs, ys = [x for x, _ in blade], [y for _, y in blade]
    mx, my = sum(xs) / len(xs), sum(ys) / len(ys)
    sxx, syy = sum((x - mx) ** 2 for x in xs), sum((y - my) ** 2 for y in ys)
    sxy = sum((x - mx) * (y - my) for x, y in blade)
    a = .5 * math.atan2(2 * sxy, sxx - syy)
    ux, uy = math.cos(a), math.sin(a)
    if (uy > 0) if abs(uy) > .7 else (ux < 0):      # from his hand to its point
        ux, uy = -ux, -uy
    along_ = {q: ((q[0] - mx) * ux + (q[1] - my) * uy, -(q[0] - mx) * uy + (q[1] - my) * ux) for q in blade}
    lo, hi = min(v[0] for v in along_.values()), max(v[0] for v in along_.values())
    for q, (s, c) in along_.items():
        t = (s - lo) / (hi - lo)
        if abs(c) < .9 and .08 < t < .8:
            f.to(q, "blade", .12)
            if int(s - lo) % 5 in (1, 2):
                f.px(*q, INKS["eye"][3 if int(s - lo) % 5 == 1 else 2])
        else:
            f.to(q, "blade", (.86 if c < 0 else .5) + .14 * t)
    tip = max(blade, key=lambda q: along_[q][0])
    if f.p != 4:
        f.spark(tip[0], tip[1], 4 if f.p == 3 else 2 + (f.p == 0), ("#ffffff", "#ffffff", "#d8e0ff", "#8c98d0", "#4c5488"))
    for (x, y), g in list(f.kind.items()):          # the guard, and what's nearest it
        if g == "plate" and any((x + i, y + j) in blade and along_[x + i, y + j][0] < lo + 3 for i in (-1, 0, 1) for j in (-1, 0, 1)):
            f.to((x, y), "trim", .8 if (x, y - 1) not in f.kind else .5)
