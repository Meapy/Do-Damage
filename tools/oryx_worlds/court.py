"""Oryx's court, painted by hand on the poses they've always had: each part of a courtier is of something (cloth, fur,
plate, horn, gold ...: GROUPS in actors.py), and is shaded as that is, in that material's own five tones, with folds,
hems, rings, rivets and faces drawn on. One set of people in three worlds: only the tones (INKS) differ."""
import math

from PIL import Image

from elder.drawn.lift import CELL, CLEAR, OX, OY, Frame, along, finer, rgb

BLACK = ("#07070d", "#12121c", "#222232", "#383850", "#5a5a78")
SANCTUARY = {
    "cloth": ("#1c0716", "#480c28", "#86203a", "#b83844", "#ec705c"),
    "pale": ("#4c4878", "#8c8ab8", "#c4c4e4", "#eeeefc", "#ffffff"),
    "fur": ("#6c5a6c", "#b0a0a8", "#e2d6d0", "#faf4ec", "#ffffff"),
    "robe": ("#443a70", "#7a70a8", "#b4acd0", "#e2deee", "#ffffff"),
    "mark": ("#8890b0", "#c0c8e0", "#eef2fc", "#ffffff", "#ffffff"),
    "gold": ("#562410", "#a45814", "#dc9420", "#ffd050", "#fff6b8"),
    "horn": ("#3a1c1c", "#7a483a", "#b67e5e", "#e4bc8c", "#fff2d0"),
    "armour": ("#1a1a26", "#42445a", "#7a7e94", "#b8bac8", "#f4f2f4"),
    "dark": ("#0b0a14", "#1c1a2c", "#343250", "#56547a", "#8c8cb4"),
    "black": BLACK,
    "wood": ("#241008", "#502c1a", "#824e2a", "#b47c4a", "#e4b47c"),
    "blade": ("#606888", "#9ca8c8", "#dce6f8", "#ffffff", "#ffffff"),
    "hand": ("#2a0a10", "#601a1a", "#9c3828", "#d06a44", "#f6ac7c"),
    "staff": ("#343c58", "#6c7898", "#a8b6d0", "#dfe8f6", "#ffffff"),
    "trim": ("#562410", "#a45814", "#dc9420", "#ffd050", "#fff6b8"),
    "eye": ("#4c0410", "#c01018", "#ff3420", "#ffb050", "#fff4d0"),
    "light": ("#3a1c7c", "#7a44e0", "#b88cff", "#e8d8ff", "#ffffff"),
}
PURPLE = ("#150a26", "#36154e", "#642468", "#94388c", "#cc6cb8")
INDIGO = ("#130c38", "#2c2070", "#5042a4", "#7a6cd0", "#b0a8f4")
NIGHT = ("#08080f", "#15141f", "#262538", "#3e3c58", "#645f84")
WINE = ("#26041e", "#5c0644", "#a00c5c", "#d43478", "#ff7ca4")
RED = ("#260408", "#640610", "#b01018", "#e83424", "#ff8458")
BLUE = ("#121c38", "#2a4a76", "#5282b2", "#98c4ea", "#f2fcff")
BONE = ("#443228", "#8a6c52", "#d0a67c", "#fae2b2", "#fffcec")
WORLDS = {"O3": {
    "Aristocrat": {},
    "Noble": {"cloth": PURPLE, "pale": SANCTUARY["fur"]},
    "Deacon": {"cloth": INDIGO, "horn": SANCTUARY["fur"]},
    "Cardinal": {"cloth": NIGHT, "trim": ("#1c1c2c", "#3c3e58", "#6c7090", "#a4acc8", "#e4e8f4")},
    "Sergeant": {"cloth": WINE, "hand": ("#1e1a3c", "#3c3468", "#645a94", "#9088c0", "#c4bcec")},
    "Officer": {"cloth": RED, "armour": BLUE},
    "Major": {"cloth": RED, "armour": BLUE, "horn": BONE},
    "Cleric": {"cloth": ("#280814", "#5e1224", "#982820", "#cc4c28", "#f88c50"), "pale": SANCTUARY["fur"]},
}}
SOFT = {"cloth", "robe"}
EYE = (255, 0, 0)


class Courtier(Frame):
    """A pose, with what each of its pixels is of."""

    def __init__(self, src, p, who, inks, groups):
        self.who, self.inks = who, inks
        self.kind, self.rank = {}, {}
        table = {}
        for g, hexes in groups.items():
            q = sorted((rgb("#" + h) for h in hexes.split()), key=lambda c: .3 * c[0] + .59 * c[1] + .11 * c[2])
            for k, c in enumerate(q):
                table[c] = (g, k / (len(q) - 1) if len(q) > 1 else .6)
        flat = src.copy()
        d = flat.load()
        self.red = [(x, y) for y in range(7) for x in range(src.width) if d[x, y][3] and d[x, y][:3] == EYE]
        for x, y in self.red:                       # eyes are put in after, over the dark
            d[x, y] = (0, 0, 0, 255) if who != "Major" else rgb("#0b0b0f") + (255,)
        if who == "Cardinal":                       # (the one glint under his brim)
            for y in range(1, 5):
                for x in range(5, 12):
                    if d[x, y][:3] == (255, 255, 255) and d[x, y][3] and d[x, y + 1][:3] != (255, 255, 255):
                        self.glint = (x, y)
                        d[x, y] = (11, 11, 15, 255)
        super().__init__(flat, p, salt=len(who) * 7)
        fine = finer(flat)
        f, s = fine.load(), flat.load()
        whole = {(255, 255, 255)} if who == "Cardinal" else set()
        self.body = Image.new("RGBA", (self.w, CELL), CLEAR)
        for y in range(fine.height):
            for x in range(fine.width):
                c = f[x, y]
                own = s[x // 2, y // 2]
                if c != own and (own[:3] in whole or c[:3] in whole):
                    c = own
                if c[3]:
                    q = x + OX, y + OY
                    self.kind[q], self.rank[q] = table.get(c[:3], ("black", .5))
        self.swept()
        self.tones()

    def swept(self):
        """What its blade leaves in the air is a line along where it went, not a block of white."""
        if self.p != 4 or self.who not in ("Sergeant", "Officer", "Aristocrat"):
            return
        self.sweep = {q for q, k in self.kind.items() if k == ("pale" if self.who == "Aristocrat" else "blade") and q[0] > OX + 31 - 4 * (self.who == "Sergeant")
                      and (self.who != "Aristocrat" or q[1] < OY + 16)}
        for q in self.sweep:
            del self.kind[q]
        for x, y in self.sweep:
            k = next(n for n in range(1, 40) if (x + n, y) not in self.sweep)
            j = next(n for n in range(1, 40) if (x, y - n) not in self.sweep)
            e = min(k, j)
            air = ("#ffffff", "#ffffff", "#ccdcf8", "#8ca4d8", "#5870ac") if self.inks["light"] is not EMBERS else ("#ffffff", "#fffbd8", "#ffd860", "#ff8c20", "#c43c0c")
            if e <= 4:
                self.back.putpixel((x, y), rgb(air[e]) + ((255, 255, 235, 150, 70)[e],))

    def tones(self):
        kind = self.kind
        tops = {}
        for (x, y), g in kind.items():
            tops[x, g] = min(y, tops.get((x, g), 99))
        self.tone = {}
        for (x, y), g in kind.items():
            t = .24 + .46 * self.rank[x, y]
            up, lf, dn, rt = kind.get((x, y - 1)), kind.get((x - 1, y)), kind.get((x, y + 1)), kind.get((x + 1, y))
            t += .2 if not up else -.13 if up != g and up not in ("eye",) else 0
            t += .13 if not lf else 0
            t -= .24 if not dn else .07 if dn != g else 0
            t -= .15 if not rt else 0
            if g in SOFT:
                deep = min(1, max(0, (y - tops[x, g]) / 16))
                fold = math.sin((x - 23.5) * 1.25 + math.sin(y * .3 + self.p * 1.9) * 1.1)
                t += .15 * fold * (.35 + .65 * deep)
            elif g == "horn":
                t += .05 if (abs(x - 23.5) + y * .5) % 4 < 2.5 else -.08
            elif g in ("armour", "blade"):
                t += .1 * ((x + y) % 7 == 0) - .05
            elif g == "wood":
                t += .07 * math.sin(y * 1.7 + x)
            elif g in ("pale", "fur"):
                t += .05 * math.sin(x * 1.9 + y * 1.1)
            self.tone[x, y] = t
        self.lay()

    def ink(self, g, t):
        return along(self.inks[g], round(max(0, min(1, t)) * 8) / 8)

    def lay(self):
        for (x, y), t in self.tone.items():
            self.body.putpixel((x, y), self.ink(self.kind[x, y], t) + (255,))

    def to(self, q, g, t):
        """A pixel of the body made of something else."""
        if q in self.kind:
            self.kind[q] = g
            self.tone[q] = t
            self.body.putpixel(q, self.ink(g, t) + (255,))

    def of(self, *g):
        return [q for q, k in self.kind.items() if k in g]

    # what's drawn on

    def hem(self, g="cloth", low=OY + 22, studs=True):
        """A band along the foot of a robe."""
        edge = [(x, y) for x, y in self.of(g) if y >= low and (x, y + 1) not in self.kind]
        for x, y in edge:
            # it follows the folds: up where one goes in, and round at the ends
            fold = math.sin((x - 23.5) * 1.25 + math.sin(y * .3 + self.p * 1.9) * 1.1)
            end = (x - 1, y) not in self.kind or (x + 1, y) not in self.kind
            up = 1 + (fold < -.2)
            self.to((x, y), g, .12 if not end else .05)
            if up == 2 and self.kind.get((x, y - 1)) == g:
                self.to((x, y - 1), g, .2)
            if self.kind.get((x, y - up)) == g:
                self.to((x, y - up), "trim", (.9 if fold > .5 and studs else .7) if fold > -.2 else .42)
            if self.kind.get((x, y - up - 1)) == g:
                self.body.putpixel((x, y - up - 1), self.ink(g, .1) + (255,))

    def edge(self, g, to, t, up=True, low=0, high=CELL):
        """A line along the top (or the foot) of every plate."""
        step = -1 if up else 1
        for x, y in self.of(g):
            if low <= y < high and self.kind.get((x, y + step)) != g:
                self.to((x, y), to, t)

    def face(self, eyes=None, wide=False):
        """Two eyes in the dark, burning: a white heart to each, its light on what's about it."""
        r = self.inks["eye"]
        spots = eyes or [self.at(x, y) for x, y in self.red]
        if not spots:
            return
        mid = sum(x for x, _ in spots) / len(spots) + .5
        for x, y in spots:
            self.pool(x + .5, y + 1, 3, r[1], .2)
        for x, y in spots:
            s = -1 if x + .5 < mid else 1
            out, inn = (x, x + 1) if s < 0 else (x + 1, x)
            self.px(out, y, r[2])
            self.px(inn, y, r[1])
            self.px(out, y + 1, r[2])
            self.px(inn, y + 1, r[4])
            self.px(out + s, y, r[1])
        self.eyes_at = spots

    def gem(self, x, y, g="eye"):
        r = self.inks[g]
        for i, j, k in ((0, 0, 4), (1, 0, 2), (0, 1, 2), (1, 1, 1)):
            self.px(x + i, y + j, r[k])

    def orb(self, x, y, r=3):
        ramp = self.inks["light"][::-1]
        self.pool(x, y, 7, ramp[1], .4)
        for j in range(-r, r + 1):
            for i in range(-r, r + 1):
                if math.hypot(i, j) <= r + .25:
                    d = math.hypot(i + 1, j + 1)
                    self.px(x + i, y + j, ramp[max(0, min(3, int(d * .95)))])

    def middle(self, *g, box=None):
        q = [(x, y) for x, y in self.of(*g) if not box or box[0] <= x < box[2] and box[1] <= y < box[3]]
        return (sum(x for x, _ in q) / len(q), sum(y for _, y in q) / len(q)) if q else None

    def book(self, g="wood", box=(26, OY, 47, 44), shut=True):
        """A bound book: corners of gold, a sign burning on its cover."""
        q = {(x, y) for x, y in self.of(g) if box[0] <= x < box[2] and box[1] <= y < box[3]}
        if len(q) < 12:
            return
        x0, x1 = min(x for x, _ in q), max(x for x, _ in q)
        y0, y1 = min(y for _, y in q), max(y for _, y in q)
        for x, y in q:
            if (x - 1, y) not in q and (x, y - 1) not in q or (x - 1, y) not in q and (x, y + 1) not in q or (x + 1, y) not in q and (x, y + 1) not in q:
                self.to((x, y), "trim", .75)
        if x1 - x0 > 5 and y1 - y0 > 5:
            cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
            r = self.inks["light" if self.who != "Cardinal" else "eye"]
            for i, j, k in ((0, -2, 2), (0, -1, 3), (0, 0, 4), (0, 1, 3), (0, 2, 2), (-1, 0, 3), (1, 0, 3)):
                if (cx + i, cy + j) in q:
                    self.px(cx + i, cy + j, r[k])


# -- each of them

def aristocrat(f):
    """A coat edged with gold, epaulettes with their fringe, a ruby at his throat and one on his cane."""
    f.hem()
    for x, y in f.of("gold"):
        if f.kind.get((x, y + 1)) == "cloth" and OY + 9 < y < OY + 15 and x % 2:
            f.to((x, y + 1), "gold", .3)
    f.face()
    q = [(x, y) for x, y in f.of("pale") if OY + 10 <= y <= OY + 16 and 18 < x < 29]
    if q:
        x, y = min(q, key=lambda v: (v[1], abs(v[0] - 23)))
        f.gem(x, y + 1)
    knob = [(x, y) for x, y in f.of("black") if x > OX + 24 and y < OY + 22]
    if knob and f.p < 3:
        f.gem(min(x for x, _ in knob) + 1, min(y for _, y in knob))


def noble(f):
    """Ermine: black tails in his white fur; the head of his staff a ball of violet light."""
    for x, y in f.of("pale"):
        if y > OY + 26 and f.kind.get((x, y - 1)) == "pale" and (x * 5 + y * 3) % 11 == 0:
            f.to((x, y), "black", .3)
    f.face()
    q = [f.at(x, y) for x, y in f.pts("#ffffff", "#f4f4f4", tol=0) if x > 10]
    if q:
        x, y = sum(a for a, _ in q) / len(q) + .5, sum(b for _, b in q) / len(q) + .5
        for a, b in q:
            for i in (0, 1):
                for j in (0, 1):
                    f.kind.pop((a + i, b + j), None)
                    f.body.putpixel((a + i, b + j), CLEAR)
        f.orb(int(x), int(y))
        if f.p == 3:
            f.spark(int(x), int(y), 4, f.inks["light"][::-1])


def deacon(f):
    f.hem("robe")
    f.hem()
    x, y = brow(f)
    f.face([(x - 3, y), (x + 2, y)])
    f.book()


def cardinal(f):
    f.hem(studs=False)
    x, y = brow(f)
    f.face([(x - 3, y), (x + 2, y)])
    f.book()
    q = [(x, y) for x, y in f.of("mark") if x < OX + 6]
    if q:
        f.pool(sum(x for x, _ in q) / len(q), sum(y for _, y in q) / len(q), 6, "#c8d4ff", .3)


def brow(f):
    """The middle of the dark under a hood."""
    if hasattr(f, "glint"):
        return f.at(*f.glint)[0] - 1, f.at(*f.glint)[1] + 1
    q = [(x, y) for x, y in f.of("black") if OY + 3 < y < OY + 14 and 17 < x < 30]
    return round(sum(x for x, _ in q) / len(q)), round(sum(y for _, y in q) / len(q)) - 1


def sergeant(f):
    f.hem(low=OY + 20)
    f.edge("gold", "gold", 1)
    for x, y in f.of("armour"):                     # a breastplate chased with gold
        if OY + 10 < y < OY + 17 and f.kind.get((x, y + 1)) not in ("armour", None) and 17 < x < 31:
            f.to((x, y), "trim", .7)
    f.face()


def officer(f):
    f.hem(low=OY + 20)
    for x, y in f.of("armour"):                     # pauldrons rimmed with gold, riveted
        if OY + 7 < y < OY + 15 and f.kind.get((x, y + 1)) not in ("armour", None):
            f.to((x, y), "trim", .7)
    f.face()


def major(f):
    f.hem(low=OY + 18)
    for x, y in f.of("armour"):
        if y < OY + 18 and f.kind.get((x, y - 1)) is None:
            f.to((x, y), "armour", 1)
    f.face()
    if f.red:                                       # a ring in his nose
        x, y = [sum(v) / len(v) for v in zip(*(f.at(*q) for q in f.red))]
        for i, j, k in ((0, 4, 3), (1, 4, 3), (-1, 5, 2), (2, 5, 1), (0, 6, 2), (1, 6, 1)):
            f.px(x + .5 + i, y + j, f.inks["gold"][k])


def cleric(f):
    f.hem()
    f.face()
    page = [q for q in f.of("pale") if q[0] < 26]
    if page:                                        # lines on the page, one of them alight
        ys = min(y for _, y in page)
        for x, y in page:
            if (y - ys) % 3 == 2 and all((x + i, y) in page for i in (-1, 1)):
                f.px(x, y, f.inks["eye"][2 if (y - ys) // 3 == 1 else 0 if x % 4 else 1])
    top = [q for q in f.of("staff") if q[1] < OY + 9]
    if top:
        x = max(x for x, _ in top)
        y = max(y for a, y in top if a > x - 2)
        f.gem(x - 1, y + 1, "light")
        f.pool(x, y + 1, 5, f.inks["light"][2], .35)


# the Protectors: horned robes with nobody much in them, each with a sign burning in the iron it carries

GUARD = {"cloth": "3a3a49 505061 625c72 797587", "pale": "d9cadd ffffff", "black": "1d1e29", "armour": "333942 4d585e"}
GUARDS = {"O3": {"cloth": ("#12111c", "#2c2a40", "#4c4868", "#746e96", "#a8a2c8"), "pale": SANCTUARY["fur"],
                 "eye": ("#5c1404", "#c83c0c", "#ff7a1c", "#ffc050", "#fffbe0"), "armour": ("#0c0e14", "#1e242e", "#38424e", "#5c6a78", "#90a0ac")}}


GUARDS["O5"] = {"cloth": ("#5c300c", "#94581a", "#cc9030", "#f0c458", "#fff0b0"), "pale": ("#8890bc", "#b8c4e4", "#dce6f8", "#ffffff", "#ffffff"),
                "horn": ("#8890bc", "#b8c4e4", "#dce6f8", "#ffffff", "#ffffff"), "eye": ("#1048a0", "#2c94f0", "#78dcff", "#d0f8ff", "#ffffff"),
                "armour": ("#241450", "#482c8c", "#7450c0", "#a484e4", "#dcc8ff"), "black": ("#0c0c30", "#1c1850", "#342c80", "#5448ac", "#7c74d0")}


def protector(world):
    def paint(src, p=0):
        s = src.copy()
        d = s.load()
        sign, eyes = [], []
        for y in range(16):
            for x in range(16):
                if not d[x, y][3]:
                    continue
                if x >= 12 and y < 7:
                    if d[x, y][0] > 150:
                        sign.append((x, y, d[x, y][1] > 200))
                        d[x, y] = rgb("#333942") + (255,)
                elif d[x, y][:3] == rgb("#d6471c"):
                    d[x, y] = EYE + (255,)
        f = Courtier(s, 0, "Protector", {**SANCTUARY, **GUARDS[world]}, GUARD)
        for x, y in f.of("pale"):                   # his horns, and the fur down his robe
            if y < OY + 7 and (x < OX + 7 or x > OX + 17 or y < OY + 4):
                f.to((x, y), "horn", f.tone[x, y] + .08)
            elif y > OY + 14 and (x * 5 + y * 3) % 11 == 0 and f.kind.get((x, y - 1)) == "pale":
                f.to((x, y), "black", .3)
        f.face()
        eye = f.inks["eye"]
        box = [q for q in f.of("armour", "black") if q[0] >= OX + 24 and q[1] < OY + 14]
        for x, y in box:
            rim = any((x + i, y + j) not in f.kind for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            f.to((x, y), "armour", .75 if rim and (x + y) % 5 == 0 else .55 if rim else .1)
        for x, y, hot in sign:
            f.pool(*[v + .5 for v in f.at(x, y)], 5, eye[1], .4)
        for x, y, hot in sign:
            f.lamp(*f.at(x, y), x, y, {(a, b) for a, b, _ in sign}, (eye[4], eye[3], eye[4] if hot else eye[2]), 1)
        for x, y, _ in sign:
            if not any(b < y and a == x for a, b, _ in sign):   # a lick of fire off the top of it
                X, Y = f.at(x, y)
                f.px(X + (x % 2), Y - 1, eye[2])
                f.px(X + (x % 2), Y - 2 - x % 2, eye[1])
        return f.done()
    return paint


PEOPLE = {"Aristocrat": aristocrat, "Noble": noble, "Deacon": deacon, "Cardinal": cardinal, "Sergeant": sergeant,
          "Officer": officer, "Major": major, "Cleric": cleric}


def courtier(src, p, who, world, groups):
    f = Courtier(src, p, who, {**{"O4": INFERNAL, "O5": HEAVENLY}.get(world, SANCTUARY), **WORLDS[world][who]}, groups)
    PEOPLE[who](f)
    if world == "O4":
        burning(f, len(who))
    if world == "O5":
        hallowed(f)
    if f.strike:
        f.flash(*f.tip(), f.inks["light"][::-1], s=4, light=.25)
    return f.done()


# -- the Inferno's: charred cloth, black iron with the fire showing through it

EMBERS = ("#4a0c06", "#a82408", "#f0641c", "#ffc040", "#fff8c8")
CHAR = ("#0a0506", "#1e0f10", "#3c2220", "#6a4034", "#b07850")
INFERNAL = {**SANCTUARY,
            "cloth": ("#1c0506", "#4c0c0a", "#942010", "#dc4c1c", "#ffa050"),
            "pale": ("#3c1c14", "#8c5030", "#d49860", "#f8d8a0", "#fff8dc"),
            "mark": ("#8c2c08", "#e07018", "#ffc040", "#fff0a0", "#ffffff"),
            "gold": ("#5c1808", "#b8480c", "#f49420", "#ffdc5c", "#fffcd0"),
            "trim": ("#5c1808", "#b8480c", "#f49420", "#ffdc5c", "#fffcd0"),
            "horn": ("#1c0c0c", "#4a2420", "#8c4c34", "#d08c50", "#ffdc90"),
            "armour": CHAR, "dark": ("#0a0608", "#1c1014", "#34201f", "#5a3830", "#94604a"),
            "black": ("#060304", "#100809", "#201214", "#3a2222", "#603a34"),
            "wood": ("#180a08", "#38180f", "#64301a", "#a05828", "#e09848"),
            "blade": EMBERS, "hand": ("#14090a", "#301614", "#582c22", "#8c4c34", "#cc8454"),
            "staff": ("#2c1410", "#6c3c28", "#b0744c", "#e8b880", "#fff4d0"),
            "eye": ("#5c1404", "#d03c08", "#ff8a1c", "#ffd850", "#ffffe8"), "light": EMBERS}
WORLDS["O4"] = {
    "Cardinal": {"cloth": ("#080405", "#170b0c", "#2c1716", "#482824", "#70443a"), "trim": ("#3c0e06", "#8c2c0c", "#d45c18", "#ffa838", "#fff0a0")},
    "Officer": {}, "Major": {}, "Cleric": {},
}


def burning(f, seed):
    """The fire inside him shows in the splits of his armour and eats at the foot of his cloth."""
    rnd = f.rng(seed, False)
    ink = f.inks["light"]
    spots = sorted(f.of("armour", "dark", "black"))
    done = 0
    for _ in range(400):
        if done == 5 or not spots:
            break
        x, y = rnd.choice(spots)
        line = [(x, y)]
        for _ in range(rnd.randint(2, 3)):
            x, y = x + rnd.choice((-1, 1)), y + 1
            line.append((x, y))
        if all((x + i, y + j) in f.kind and f.kind[x + i, y + j] in ("armour", "dark", "black") for x, y in line for i, j in ((0, 0), (1, 0), (-1, 0))) and min(y for _, y in line) > OY + 11:
            for k, q in enumerate(line):
                f.pool(*q, 2, ink[1], .3)
            for k, q in enumerate(line):
                f.px(*q, ink[3 if k == 1 else 2])
            done += 1
    fire = (ink[4], ink[3], ink[2], ink[1], ink[0])
    f.flames(fire, h=5, seed=seed, sides=0, foot=OY + 20, gaps=.55, open_=True)
    f.motes(5, fire, seed=seed + 2, box=(4, 6, 44, 40), big=.2)


# -- the Elysium's: robes of cloud and sky, plate of pearl and sunlight, a halo over every head

SUNLIGHT = ("#1c58b8", "#48b0f0", "#a0ecff", "#e8fcff", "#ffffff")
GILDED = ("#6c3808", "#b06c14", "#e8ac34", "#ffdc74", "#fffbe0")
CLOUD = ("#7c84b8", "#a8b4dc", "#d4def4", "#f4f8ff", "#ffffff")
SKYBLUE = ("#142c74", "#2458b4", "#3c8ce0", "#7cc4f8", "#d0f0ff")
LILAC = ("#2c1464", "#50289c", "#7c4ccc", "#ac84ec", "#e4ccff")
HEAVENLY = {**SANCTUARY,
            "cloth": SKYBLUE, "pale": CLOUD, "fur": CLOUD, "robe": CLOUD, "mark": GILDED, "gold": GILDED, "trim": GILDED,
            "horn": ("#8c6424", "#c89c48", "#f0d088", "#fff4c8", "#ffffff"), "armour": ("#485088", "#7c88bc", "#b4c0e4", "#e8f0ff", "#ffffff"),
            "dark": ("#1c1850", "#342c80", "#5448ac", "#7c74d0", "#b4b0f0"), "black": ("#0c0c30", "#181850", "#2c2c78", "#4848a4", "#7878d0"),
            "wood": ("#64380c", "#a06a1c", "#d8a03c", "#f8d478", "#fffbe0"), "blade": ("#3c74c8", "#7cc0f4", "#c4f0ff", "#ffffff", "#ffffff"),
            "hand": ("#3c4c94", "#6478c0", "#94a8e0", "#c8d8fc", "#ffffff"), "staff": ("#8c6424", "#c89c48", "#f0d088", "#fff4c8", "#ffffff"),
            "eye": ("#1048a0", "#2c94f0", "#78dcff", "#d0f8ff", "#ffffff"), "light": SUNLIGHT}
SUNNY = ("#7c4410", "#b87420", "#e4a83c", "#fcd474", "#fff8d0")
WORLDS["O5"] = {
    "Noble": {"cloth": SUNNY, "gold": SKYBLUE}, "Aristocrat": {}, "Deacon": {"cloth": LILAC}, "Officer": {},
    "Sergeant": {"armour": SUNNY, "cloth": LILAC, "horn": CLOUD}, "Major": {"armour": ("#6c50a8", "#a08cd8", "#d0c4f4", "#f4ecff", "#ffffff"), "cloth": SUNNY},
    "Cleric": {"cloth": SUNNY, "gold": LILAC, "trim": CLOUD}, "Cardinal": {"cloth": LILAC, "trim": GILDED, "mark": GILDED},
}


def hallowed(f):
    """A ring of light over the head, tipped toward us, and a few motes of it going up."""
    eyes = getattr(f, "eyes_at", None)
    if not eyes:
        return
    x = sum(a for a, _ in eyes) / len(eyes) + .5
    ey = min(b for _, b in eyes)
    top = min((b for a, b in f.kind if abs(a - x) < 4 and b > ey - 16), default=OY)
    y = max(3, top - 3)
    far = {}
    for k in range(64):
        a = k / 64 * 2 * math.pi
        far[round(x + 6.6 * math.cos(a)), round(y + 1.9 * math.sin(a))] = math.sin(a)
    for (i, j), s in far.items():
        ink = GILDED[4 if s > .3 else 3 if s > -.4 else 2]
        if 0 <= i < 48 and 0 <= j:
            if s > -.4 or (i, j) not in f.kind:
                f.px(i, j, ink)
            if s > .5:
                f.px(i, j + 1, GILDED[2])
    f.motes(5, (GILDED[4], GILDED[3], SUNLIGHT[2], SUNLIGHT[1], SUNLIGHT[0]), seed=len(f.who) + 2, box=(4, 6, 44, 40), big=.2)
