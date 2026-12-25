"""What an Elder shot carries through the air with it (tools/elder/shots.py): its 32x32 body (shots.py) set in
a 48x48 picture, with a wake behind it, or thrown off all round if it spins, a hot rim where it's a light, and
bits of its own dungeon flying off it: embers, frost, bubbles, blood, gold.

    charge(body, f, look)       the frame, `f` of 3; the bits run on seamlessly from frame to frame
    look = look_of(draw, theme) worked out from the body's form (HOW) and its colours, and the dungeon (BITS)

The body's middle, where it hits, is BACK pixels ahead of the picture's, for a longer wake; a spinner's is its
own. Everything is solid: the client rings each picture in black, and a see-through pixel would go to mud. The
soft light round a shot is the client's (`<Glow>`)."""
import colorsys
import math

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

W, SHOT, BACK = 48, 32, 8
TAU = math.tau


def h(*k):
    n = 2166136261
    for v in k:
        n = ((n ^ (int(v) & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
        n ^= n >> 13
    return ((n * 1274126177) & 0xFFFFFFFF) / 0xFFFFFFFF


def mix(a, b, t):
    return tuple(int(round(x + (y - x) * t)) for x, y in zip(a[:3], b[:3]))


WHITE = (255, 255, 255)


class Air:
    """A layer of solid pixels."""

    def __init__(self):
        self.a = np.zeros((W, W, 4), np.uint8)

    def mask(self, m, c):
        self.a[m] = tuple(int(v) for v in c[:3]) + (255,)

    def poly(self, pts, c):
        big = Image.new("L", (W * 4, W * 4))
        ImageDraw.Draw(big).polygon([(x * 4, y * 4) for x, y in pts], fill=255)
        self.mask(np.array(big.resize((W, W), Image.BOX)) > 118, c)

    def px(self, x, y, c):
        x, y = int(math.floor(x)), int(math.floor(y))
        if 0 <= x < W and 0 <= y < W:
            self.a[y, x] = tuple(int(v) for v in c[:3]) + (255,)

    def put(self, x, y, rows, key):
        for j, row in enumerate(rows):
            for i, q in enumerate(row):
                if q in key:
                    self.px(x + i, y + j, key[q])

    def over(self, other):
        m = other.a[..., 3] > 0
        self.a[m] = other.a[m]


# ------------------------------------------------------------------------------------------------
# wakes: each draws under the body; m is the body's mask, mat its material, dark to light


def back_of(m):
    """Where the body starts, and how far it spreads from its line."""
    xs = np.nonzero(m.any(0))[0]
    ys = np.nonzero(m.any(1))[0]
    return xs[0], max(3.0, min(13.0, (ys[-1] - ys[0] + 1) / 2))


def tongue(air, f, x0, y0, ln, w, mats, phase=0.0, wag=2.2, lift=0.0):
    """One flame lying back along the flight, in as many skins as it has colours."""
    for k, c in enumerate(mats):
        q, z = ln * (1 - .27 * k), w * (1 - .3 * k)
        up, down = [], []
        for i in range(13):
            t = i / 12
            c_y = y0 + lift * t + wag * t * math.sin(t * 5.2 - (f / 3) * TAU + phase)
            half = z * (1 - t) ** .75 * (1 + .16 * math.sin(t * 9 - f / 3 * TAU * 2 + phase))
            up.append((x0 - q * t, c_y - half))
            down.append((x0 - q * t, c_y + half))
        air.poly(up + down[::-1], c)


def fire(air, f, m, mat, big=1.0):
    x, r = back_of(m)
    for k, (dy, ln) in enumerate(((-.62, .72), (.62, .72), (0, 1))):
        tongue(air, f, 32, 24 + dy * r, (31 + 1.4 * math.sin(f * TAU / 3 + k)) * ln * min(1, .78 + .22 * big), r * (.42 if dy else .74) * big, (mat[1], mix(mat[2], mat[3], .5), mat[4]), k * 2.1, 2.6, dy * 5)


def comet(air, f, m, mat, big=1.0):
    """A thin hard streak with two fainter ones beside it."""
    x, r = back_of(m)
    r = min(r, 8)
    for s in (-1, 1):
        q = 24 + 3 * ((f + (s > 0)) % 3)
        air.poly([(34, 24 + s * r * .7), (34 - q, 24 + s * (r * .95)), (34, 24 + s * r * 1.05)], mat[2])
    tongue(air, f, 34, 24, 33, r * .62 * big, (mat[1], mat[3], mat[4], WHITE), 0, 1.0)


def spray(air, f, m, mat, big=1.0):
    """Something wet, pulled out thin and breaking into beads."""
    x, r = back_of(m)
    tongue(air, f, 30, 24, 24, r * .6, (mat[1], mat[2], mat[3]), 1, 2.8)
    for k in range(4):
        u = (k * 5 + f * 5 / 3) % 20 / 20
        px, py = 17 - u * 16, 24 + (-1) ** k * (3 + 6 * u) * (r / 9)
        z = 2.4 * (1 - u) + .6
        air.poly([(px - z * 1.5, py), (px, py - z), (px + z, py), (px, py + z)], mat[2])
        air.px(px - .5, py - z * .5, mat[4])


def lines(air, f, m, mat, big=1.0):
    """The air torn by something hard and fast."""
    x, r = back_of(m)
    for k, (dy, ln, wide) in enumerate(((0, 30, 1.7), (-.55, 22, 1.2), (.55, 22, 1.2), (-.95, 15, .9), (.95, 15, .9))):
        y = 24 + dy * min(r, 9)
        q = ln + ((k * 2 + f) % 3 - 1) * 3
        x1 = 33 - abs(dy) * 7
        air.poly([(x1, y - wide), (x1, y + wide), (x1 - q, y + .1), (x1 - q, y - .1)], mat[3] if k == 0 else mat[2])
        if k < 3:
            air.poly([(x1, y - wide * .5), (x1, y + wide * .4), (x1 - q * .6, y)], WHITE if k == 0 else mat[4])


def echo(air, f, m, mat, big=1.0):
    """The same cut, a moment ago and a moment before that."""
    for d, c in ((13 + (f == 1), mat[1]), (9 + (f == 2), mix(mat[1], mat[2], .6)), (5, mat[2])):
        s = np.zeros_like(m)
        s[:, :-d] = m[:, d:]
        grown = ndimage.binary_erosion(s, np.ones((2, 1))) if d > 6 else s
        air.mask(grown, c)


def tips(m):
    """The points of a spinning thing: (angle, radius) wherever it reaches furthest."""
    yy, xx = np.nonzero(m)
    a, r = np.arctan2(yy - 23.5, xx - 23.5), np.hypot(yy - 23.5, xx - 23.5)
    far = np.zeros(72)
    np.maximum.at(far, ((a + math.pi) / TAU * 72).astype(int) % 72, r)
    out = []
    for k in range(72):
        near = [far[(k + d) % 72] for d in range(-5, 6)]
        if far[k] >= max(near) and far[k] > .72 * far.max() and not (out and k - out[-1][2] < 5):
            out.append(((k + .5) / 72 * TAU - math.pi, far[k], k))
    return [(a, r) for a, r, _ in out] or [(0, far.max())]


def whirl(air, f, m, mat, big=1.0):
    """The light a spinning thing's points draw behind them, each a sickle thinning to nothing."""
    pts = tips(m)
    # (short and thin between close points, so a star stays a star)
    many = len(pts) > 3
    sweep = min(1.25, TAU / len(pts) * (.62 if many else .82))
    for c, q, w in ((mat[1], 1.0, 4.6 if many else 7.4), (mat[2], .84, 3.3 if many else 5.4), (mat[3], .64, 2.1 if many else 3.4), (mat[4], .4, 1.1 if many else 1.5)):
        for k, (a, r) in enumerate(pts):
            r += .8
            ln = sweep * q * (1 + .12 * math.sin(f * TAU / 3 + k * 2))
            n = 12
            out = [(24 + (r - 1.6 * i / n) * math.cos(a - ln * i / n), 24 + (r - 1.6 * i / n) * math.sin(a - ln * i / n)) for i in range(n + 1)]
            inn = [(24 + (r - 1.6 * i / n - w * (1 - i / n) ** .8) * math.cos(a - ln * i / n), 24 + (r - 1.6 * i / n - w * (1 - i / n) ** .8) * math.sin(a - ln * i / n)) for i in range(n, -1, -1)]
            air.poly(out + inn, c)


def ripple(air, f, m, mat, big=1.0):
    """The rings that came before it, closing up behind."""
    for k, c in ((0, mat[2]), (1, mix(mat[1], mat[2], .5)), (2, mat[1])):
        x, r, w = 20 - k * 4.6 - f * 1.2, 6.4 - k * 1.5, 2.2 - k * .4
        out = [(x + math.cos(t) * r * .72, 24 + math.sin(t) * r) for t in np.linspace(-1.45, 1.45, 11)]
        inn = [(x - w + math.cos(t) * r * .72, 24 + math.sin(t) * r * .9) for t in np.linspace(1.3, -1.3, 11)]
        air.poly(out + inn, c)


def blaze(air, f, m, mat, big=1.0):
    """Fire standing off it on every side: what turns slowly and burns."""
    for k in range(9):
        a = k * TAU / 9 + .3 * math.sin(k * 2.2)
        ln = 21.6 - 3.2 * h(k, 3) + 1.7 * math.sin(f * TAU / 3 + k * 2.4)
        for c, q, w in ((mat[1], 1, 5), (mat[3], .9, 3.2), (mat[4], .8, 1.5)):
            b = a - .2
            air.poly([(24 + 11 * math.cos(a) - w * math.sin(a), 24 + 11 * math.sin(a) + w * math.cos(a)), (24 + ln * q * math.cos(b), 24 + ln * q * math.sin(b)),
                      (24 + 11 * math.cos(a) + w * math.sin(a), 24 + 11 * math.sin(a) - w * math.cos(a))], c)


def rays(air, f, m, mat, big=1.0):
    """A seal's light, breaking out round its rim."""
    for k in range(12):
        a = k * TAU / 12 + f * TAU / 36
        ln = (21.6, 18.8)[k % 2]
        for c, q, w in ((mat[2], 1, 1.9), (mat[4], .93, .9)):
            air.poly([(24 + 12 * math.cos(a) - w * math.sin(a), 24 + 12 * math.sin(a) + w * math.cos(a)), (24 + ln * q * math.cos(a), 24 + ln * q * math.sin(a)),
                      (24 + 12 * math.cos(a) + w * math.sin(a), 24 + 12 * math.sin(a) - w * math.cos(a))], c)


def arcs(air, f, m, mat, big=1.0):
    """Lightning's own children, running back along it."""
    for s in (-1, 1):
        for k in range(2):
            x, y = 40 - k * 13, 24 + s * 4
            for i in range(5):
                nx, ny = x - 4.4, 24 + s * (5 + 8 * h(i, k, f, s + 2) + i * .6)
                for c, w in ((mat[2], 1.3), (mat[4], .55)):
                    air.poly([(x, y - w), (x, y + w), (nx, ny + w), (nx, ny - w)], c)
                x, y = nx, ny
    tongue(air, f, 28, 24, 26, 3.4, (mat[1], mat[3], WHITE), 0, 3.4)


def dust(air, f, m, mat, big=1.0):
    """Chips and grit shaken off something heavy as it rolls."""
    for k in range(9):
        a = k * TAU / 9 + f * .13 + h(k, 9) * .5
        r = 17.4 + 4 * ((h(k, 4) + f / 3) % 1)
        x, y, z = 24 + r * math.cos(a), 24 + r * math.sin(a), 1.9 - (r - 17) * .22
        air.poly([(x - z, y - z * .4), (x + z * .3, y - z), (x + z, y + z * .5), (x - z * .4, y + z)], mat[2 + k % 3])


def none(air, f, m, mat, big=1.0):
    pass


# ------------------------------------------------------------------------------------------------
# bits: what flies off, by dungeon. A cell of a bit is one of its colours, light to dark


BIT = {
    "ember": ((("ab", "bc"), ("a",), ("ab",), ("b", "c")), ("#fff0a0", "#ff9c30", "#d83c10")),
    "flake": (((".a.", "aba", ".a."), ("a",), ("a.a", ".b.", "a.a"), ("b",)), ("#ffffff", "#a8e0ff", "#58a4e0")),
    "bubble": (((".bb.", "bacb", "b..b", ".bb."), (".b.", "b.b", ".b."), ("a",), (".b.", "bab", ".b.")), ("#ffffff", "#9cecf4", "#3c9cb4")),
    "blood": ((("a", "b", "b"), ("bb", "cb"), ("b",), ("ab", "bc", "c.")), ("#ff8c84", "#d01c30", "#780c1c")),
    "gold": (((".a.", "aba", ".a."), ("a",), ("ba",), (".b.", "bab", ".b.")), ("#fff8c8", "#ffc83c", "#b87414")),
    "leaf": ((("ab.", "bbc"), (".ab", "bc."), ("bc",), ("ab", ".c")), ("#d0f080", "#6cb834", "#2c6020")),
    "soul": (((".b.", "bab", "b.b"), ("a",), ("b", "b"), (".a", "b.")), ("#e4fff4", "#64ecbc", "#1c8c74")),
    "wisp": (((".bb", "b..", ".b."), ("a",), ("bb.", "..b"), ("b",)), ("#ffffff", "#b4d8f0", "#6890b4")),
    "drip": ((("a.", "bb", "bc"), ("b", "c"), ("b",), ("ab", "bc")), ("#f0ffb4", "#a0e434", "#488414")),
    "star": ((("..a..", "..a..", "aabaa", "..a..", "..a.."), (".a.", "aba", ".a."), ("a",), ("b",)), ("#ffffff", "#ffb0f4", "#a868ff")),
    "sand": ((("ab",), ("b",), ("ab", "bc"), ("c",)), ("#fff0c0", "#dcae60", "#94692c")),
    "smoke": (((".ab.", "abbc", ".bc."), ("ab", "bc"), ("b",), (".a.", "abc")), ("#c4ccd4", "#848c98", "#4c525e")),
    "paper": ((("aa",), ("bb", "b."), ("c", "c"), (".a", "a.")), ("#ffe454", "#ff74b8", "#58d0ff")),
    "spark": ((("a..", ".a.", "..b"), ("a",), ("ab",), ("..a", ".a.", "b..")), ("#ffffff", "#ffe070", "#e08c1c")),
    "void": ((("..a..", "..a..", "aabaa", "..a..", "..a.."), (".a.", "aba", ".a."), ("b",), ("bb", "bb")), ("#ffffff", "#ff5cb4", "#8060e8")),
    "web": ((("a.a", ".a.", "a.a"), ("a",), ("aa.", "..a"), ("a.", ".a")), ("#ffffff", "#c8d4e4", "#8c9cb4")),
    "chip": ((("ab", "bc"), ("b",), ("ab",), ("bc", "c.")), ("#d4d8e0", "#90949e", "#54565e")),
}


def rgb(s):
    return tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))


def bits(air, f, kind, salt, spin, n=6):
    shapes, cols = BIT[kind]
    key = dict(zip("abc", map(rgb, cols)))
    for k in range(n):
        rows = shapes[int(h(salt, k, 1) * len(shapes)) % len(shapes)]
        u = (h(salt, k, 2) + f / 3) % 1
        if spin:
            a = h(salt, k, 3) * TAU + k * TAU / n
            r = 17 + 5.4 * u
            x, y = 24 + r * math.cos(a), 24 + r * math.sin(a)
        else:
            lane = ((k + .5) / n - .5) * 2
            x, y = 27 - 27 * u, 24 + lane * (9 + 7.5 * u) + math.sin(u * 6 + k) * 1.2
        if u > .74 and len(rows) > 1:       # nearly gone
            rows = ("a" if k % 2 else "b",)
        air.put(x - len(rows[0]) / 2, y - len(rows) / 2, rows, key)


# ------------------------------------------------------------------------------------------------
# putting one together

# a form's wake, whether it has a hot rim, how strong its light is, whether it leaves sparks
HOW = {
    "fireball": (fire, 2, .62, True), "skullshot": (fire, 1, .5, True), "ghostly": (fire, 1, .5, True), "lantern": (blaze, 1, .6, True), "masks": (fire, 1, .5, True), "cross": (fire, 1, .42, False),
    "orb": (comet, 2, .58, True), "bolt": (comet, 1, .56, True), "drop": (spray, 1, .4, False), "tentacle": (spray, 0, .24, False), "fang": (spray, 0, .26, False), "bat": (spray, 0, .34, False),
    "shard": (comet, 0, .4, False), "arrow": (lines, 0, .22, False), "lance": (lines, 0, .3, False), "dagger": (lines, 0, .28, False), "trident": (lines, 0, .4, True), "feather": (lines, 0, .3, False),
    "coffin": (lines, 0, .16, False), "shield": (lines, 0, .3, False), "coin": (lines, 0, .4, True), "cocktail": (spray, 0, .3, False), "rose": (lines, 0, .3, False), "spade": (lines, 0, .16, False),
    "slash": (echo, 0, .42, False), "claw": (echo, 0, .3, False), "wave": (ripple, 1, .5, False), "sabre_slash": (echo, 0, .34, False), "pincer": (lines, 0, .2, False),
    "star": (whirl, 0, .44, False), "boomerang": (whirl, 0, .34, False), "glaive": (whirl, 0, .42, False), "spinner": (whirl, 0, .3, False), "spiral": (whirl, 0, .46, False), "exx": (whirl, 0, .44, False),
    "ankh": (whirl, 0, .36, False), "bone": (whirl, 0, .2, False), "ships_wheel": (whirl, 0, .3, False), "maelstrom": (whirl, 0, .44, False), "sun": (blaze, 0, .6, True), "confetti": (none, 0, .22, False),
    "boulder": (dust, 0, 0, False), "lump": (dust, 0, .3, False), "coconut": (dust, 0, 0, False), "beachball": (none, 0, .2, False), "bubble": (none, 0, .3, False), "web": (none, 0, .2, False),
    "page": (rays, 1, .56, False), "ring": (none, 1, .5, False), "orbit": (blaze, 1, .56, True), "cloud": (none, 1, .3, False), "lightning": (arcs, 1, .66, True), "beam": (none, 0, .5, False),
    "cannonball": (fire, 0, .3, True), "piano_note": (lines, 0, .3, False), "rocket": (fire, 0, .5, True), "feathered": (lines, 0, .3, False), "scarab_shot": (lines, 0, .3, False),
}
# what flies off in each dungeon, and what flies off what's made of fire, ice and the like wherever it is
BITS = {"pirate": "smoke", "spider": "drip", "jungle": "leaf", "snake": "drip", "undead": "wisp", "sprite": "star", "abyss": "ember", "manor": "blood", "beach": "paper", "locker": "soul", "trench": "bubble",
        "tomb": "sand", "dragon": "spark", "shatters": "star", "halls": "gold", "cult": "blood", "void": "void", "cemetery": "wisp", "ice": "flake"}
OWN = {"FIRE": "ember", "EMBER": "ember", "FROST": "flake", "TOXIC": "drip", "BLOOD": "blood", "RUBY": "ember", "SPECTRE": "soul", "GOLD": "gold", "VOID": "void", "HOT": "void", "MARBLE": "gold", "LEAF": "leaf",
       "_LIMOZ": "leaf", "STONE": "chip", "AZURE": "wisp", "WHITE": "wisp", "ORANGE": "ember", "MOSS": "drip", "GHOST": "wisp", "FOAM": "bubble", "CORAL": "bubble", "WOOD": "chip"}


class Look:
    def __init__(self, form, mat, kind, spin, salt):
        self.form, self.mat, self.kind, self.spin, self.salt = form, mat, kind, spin, salt
        self.wake, self.rim, self.light, self.sparks = HOW[form]


def seen(body):
    """A material read off a picture that names none: its own colours, dark to light."""
    a = np.array(body.convert("RGBA")).reshape(-1, 4)
    a = a[a[:, 3] > 0][:, :3].astype(float)
    lum = a @ (.3, .59, .11)
    sat = a.max(1) - a.min(1)
    keep = a[(sat > 50) & (lum > 45)] if ((sat > 50) & (lum > 45)).sum() > 30 else a[lum > 60]
    c = np.median(keep, 0)
    return [mix(c, (0, 0, 0), .84), mix(c, (0, 0, 0), .55), mix(c, (0, 0, 0), .28), tuple(int(v) for v in c), mix(c, WHITE, .5), WHITE]


def rim(body, m, mat, f, n):
    """The heat of it, a pixel or two round it, licking."""
    out = np.zeros((W, W, 4), np.uint8)
    grown = m
    for k in range(n):
        nxt = ndimage.binary_dilation(grown, ndimage.generate_binary_structure(2, 1))
        edge = nxt & ~grown
        if k:
            yy, xx = np.nonzero(edge)
            for y, x in zip(yy, xx):
                if h(x // 2, y // 2, f, 7) < .5:
                    edge[y, x] = False
        out[edge] = tuple(mat[3 - k]) + (255,)
        grown = m | (out[..., 3] > 0)
    return out


def hotter(img):
    """The lights of a light, lighter."""
    a = np.array(img).astype(float)
    lum = (a[..., :3] @ (.3, .59, .11)) / 255
    k = np.clip((lum - .5) * 1.1, 0, .5)[..., None]
    a[..., :3] = a[..., :3] * (1 - k) + 255 * k
    return Image.fromarray(a.astype("uint8"), "RGBA")


def charge(body, f, look):
    body = body.convert("RGBA")
    x0 = 8 if look.spin else 8 + BACK
    if look.rim:
        body = hotter(body)
    if look.form == "beam":
        # edge to edge, the row of them unbroken; its light licks off both sides
        full = Image.new("RGBA", (W, W))
        for x in (-16, 16):
            full.paste(body, (x, 8))
        air = Air()
        mat = look.mat
        # its light swelling and sinking along it, and threads of it winding round
        xs = np.arange(-2, W + 3)
        for c, q in ((mat[1], 6.4), (mat[2], 4.2), (mat[4], 1.9)):
            edge = 7 + q * (.72 + .28 * np.sin((xs + f * 5.34) * TAU / 16) * np.sin((xs - f * 16) * TAU / 48 + 1))
            air.poly([(x, 24 - e) for x, e in zip(xs, edge)] + [(x, 24 + e) for x, e in zip(xs[::-1], edge[::-1])], c)
        for w in (0, math.pi):
            y = 24 + 14.6 * np.sin((xs - f * 8) * TAU / 24 + w)
            for i in range(len(xs) - 1):
                if abs(y[i] - 24) > 7:
                    air.poly([(xs[i], y[i] - 1), (xs[i + 1], y[i + 1] - 1), (xs[i + 1], y[i + 1] + .8), (xs[i], y[i] + .8)], mat[4] if i % 5 else WHITE)
        full2 = Image.fromarray(air.a, "RGBA")
        full2.alpha_composite(full)
        return full2
    pic = Image.new("RGBA", (W, W))
    pic.paste(body, (x0, 8))
    a = np.array(pic)
    m = a[..., 3] > 0
    air = Air()
    look.wake(air, f, m, look.mat)
    if look.kind:
        bits(air, f, look.kind, look.salt, look.spin or look.wake in (rays, none, blaze, dust, whirl))
    if look.rim:
        e = rim(pic, m, look.mat, f, look.rim)
        on = e[..., 3] > 0
        air.a[on] = e[on]
    air.a[m] = a[m]
    # the point of a blade catches the light
    if look.wake in (lines, echo) and f == 1 or look.wake is whirl and f == 0:
        lum = (a[..., :3] @ (.3, .59, .11)) * m
        lum = lum + (np.arange(W)[None, :] * 1.2 if not look.spin else 0) * (lum > 0)
        y, x = np.unravel_index(int(lum.argmax()), lum.shape)
        for d in range(-3, 4):
            air.px(x + d, y, WHITE if abs(d) < 3 else look.mat[4])
            air.px(x, y + d, WHITE if abs(d) < 3 else look.mat[4])
    return Image.fromarray(air.a, "RGBA")


def light_of(img):
    """The colour a shot throws on the floor: that of its bright parts, as strong as it goes."""
    a = np.array(img).reshape(-1, 4)
    a = a[a[:, 3] > 0][:, :3].astype(float)
    sat, top = a.max(1) - a.min(1), a.max(1)
    w = np.where(top > 90, (sat / 255) ** 1.5 * (top / 255), 0) + .002
    c = (a * w[:, None]).sum(0) / w.sum()
    hh, s, v = colorsys.rgb_to_hsv(*(c / 255))
    return tuple(int(round(q * 255)) for q in colorsys.hsv_to_rgb(hh, min(1, s * 1.15), 1.0))
