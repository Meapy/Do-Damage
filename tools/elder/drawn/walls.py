"""The Elder dungeons' walls, 16 by 16 a side (tools/elder/tiles.py): a coping that catches the light, heavy
courses in relief, a foot in shadow; and what each dungeon has put in them. They keep still but for a few: the
Abyss's seams breathe, and what looks out of a hole blinks. What hangs on a wall (torches, shelves, pictures) is
fittings.py's.

WALLS: a wall's name -> (paint(seed, frame) -> (side, top), how many variants, its frames, and the time each
frame is up, or None where the wall's own `<Animation>` says)."""
import math

import numpy as np
from PIL import Image

from . import fittings as fit
from .ground import BLACK, WHITE, Floor, c, calm, mix, noise, roll

PULSE = (0, .5, 1, .5)      # the brightness of each of a pulse's frames
yy, xx = np.mgrid[0:16, 0:16]
SOFT = .3                   # how much of its contrast the stone gives up


def lip(f, foot=True):
    f.L[0], f.L[1] = 5.7, 4.5
    f.L[2] = .5
    f.joint[2] = True
    if foot:
        f.L[13], f.L[14], f.L[15] = 4.7, 3.3, 1.3
        f.L[12] = np.minimum(f.L[12], 1.2)


def brick(colours, seed):
    f = Floor(1, 1, colours, seed)
    rng = np.random.default_rng(seed * 7 + 1)
    for row, (y0, high) in enumerate(((2, 5), (7, 5))):
        off = int(rng.integers(0, 8)) if row == 0 else off + 4 + int(rng.integers(0, 2))
        for x0, w in ((off, 9), (off + 9, 7)):
            t = (rng.random() - .5) * 1.7
            for y in range(high):
                for x in range(w):
                    q = 3.2 + t + (1.5 if y == 1 else 0) + (.9 if x == 1 else 0) - (1.3 if y == high - 1 else 0) - (1.0 if x == w - 1 else 0) + (rng.random() - .5) * .8
                    j = x == 0 or y == 0
                    f.L[y0 + y, (x0 + x) % 16] = 0 if j else q
                    f.joint[y0 + y, (x0 + x) % 16] = j
    lip(f)
    return f


def rock(colours, seed):
    f = Floor(1, 1, colours, seed)
    f.cobbles(8, seed, 1.3, 1.3)
    f.L += (np.random.default_rng(seed).random((16, 16)) - .5) * .9 - yy * .07 + .4
    f.L[f.joint] = .1
    f.L[0] = np.where(f.joint[0], 1, 5.3)
    f.L[1] += .8
    f.L[14] -= .8
    f.L[15] = .3
    return f


def boards(colours, seed, iron=("#8a92a4", "#424858", "#d6deec")):
    f = Floor(1, 1, colours, seed)
    rng = np.random.default_rng(seed * 5 + 2)
    for k in range(4):
        t, s = (rng.random() - .5) * 1.6, rng.random() * 9
        for u in range(4):
            x = k * 4 + u
            f.L[:, x] = 0 if u == 0 else 3.1 + t + (1.3 if u == 1 else -.9 if u == 3 else 0) + .6 * np.sin(np.arange(16) * .7 + s + 1.4 * math.sin(u * 2 + s))
            f.joint[:, x] = u == 0
        if rng.random() < .4:
            y = 5 + int(rng.integers(0, 5))
            f.L[y:y + 2, k * 4 + 2] = .8
    f.L -= yy * .05
    f.L[0], f.L[15] = 5.5, .4
    f.bake()
    a, b, hi = map(c, iron)
    for y in (2, 11):
        f.rgb[y], f.rgb[y + 1] = a, mix(a, b, .55)
        f.rgb[y + 2] = f.rgb[y + 2] * .45
        for x in range(2, 16, 4):
            f.rgb[y, x], f.rgb[y + 1, x + 1] = hi, b
    return f


SCALE = ("44443333", "54443332", "54433321", "15433210", "01432100")


def hide(colours, seed, gold):
    """Scale over scale between bands of gold."""
    f = Floor(1, 1, colours, seed)
    f.L[:] = .5
    rng = np.random.default_rng(seed)
    for r, y0 in enumerate((11, 7, 3, -1)):         # the upper rows over the lower
        for col in range(2):
            t = (rng.random() - .5) * 1.5
            for y in range(5):
                for x in range(8):
                    q = int(SCALE[y][x])
                    if q and 0 <= y0 + y < 16:
                        f.L[y0 + y, (col * 8 + (4 if r % 2 else 0) + x) % 16] = q + (t if q > 1 else 0)
    f.bake()
    for y, q in ((0, mix(gold, WHITE, .55)), (1, gold), (2, mix(gold, BLACK, .6)), (13, mix(gold, WHITE, .35)), (14, gold), (15, mix(gold, BLACK, .65))):
        f.rgb[y] = q
    f.rgb[3] = f.rgb[3] * .55
    for x in (3, 11):
        f.rgb[1, x], f.rgb[14, x] = mix(gold, WHITE, .7), mix(gold, WHITE, .5)
    return f


CAPS = 4            # how many a wall's top comes in
STONES = (((0, 0, 16, 16),), ((0, 0, 16, 16),), ((0, 0, 9, 16), (9, 0, 7, 16)), ((0, 0, 16, 7), (0, 7, 16, 9)))


def cap(colours, seed=3, gold=None, over=None):
    """A wall's tops, seen from above: capstones, whole, in two or cracked, `over` whatever has got onto them.
    With `gold`, a sunk middle in a gilt frame. The plain ones are much darker than the floors, so that it's
    plain at a glance where nobody can walk."""
    return [_cap(colours, seed, k, gold, over) for k in range(CAPS)]


def _cap(colours, seed, k, gold, over):
    if not gold:
        colours = [mix(q, (10, 10, 18), .52) for q in colours]
    f = Floor(1, 1, colours, seed + k)
    rng = np.random.default_rng(seed * 11 + k)
    grain = rng.random((16, 16))
    if gold:
        d = np.minimum(np.minimum(xx, 15 - xx), np.minimum(yy, 15 - yy))
        f.L = 2.5 + (grain - .5) * .7
        f.L[d == 2] = np.where((xx + yy < 15)[d == 2], 1.2, 3.2)
        f.L[d == 0] = np.where((xx + yy < 15)[d == 0], 5.2, 2.0)
        f.bake()
        f.lay(d == 1, gold)
        f.lay((d == 1) & (xx + yy < 15), mix(gold, WHITE, .4))
    else:
        for x0, y0, w, h in STONES[k]:
            X, Y = xx - x0, yy - y0
            on = (X >= 0) & (X < w) & (Y >= 0) & (Y < h)
            q = 3.35 + (rng.random() - .5) * .7 + np.where(grain > .9, .8, np.where(grain < .1, -.8, 0)) - (X + Y) * .025
            q = np.where((X == w - 1) | (Y == h - 1), 1.5, np.where((X == w - 2) | (Y == h - 2), q - .5, q))
            q = np.where((X == 0) | (Y == 0), 4.7, q)
            q = np.where(((X == 0) | (X == w - 1)) & ((Y == 0) | (Y == h - 1)), 2.2, q)     # worn corners
            f.L = np.where(on, q, f.L)
        if k == 1:
            x = 4 + int(rng.integers(0, 7))
            for y in range(0, 10 + int(rng.integers(0, 5))):
                f.L[y, x], f.L[y, x + 1] = 1.0, 4.4
                x = min(13, max(2, x + int(rng.integers(-1, 2))))
        f.bake()
    if over:
        over(f, seed + k)
    f.rgb = calm(f.rgb, SOFT)
    return f.image()


def to_side(f):
    f.rgb = calm(f.rgb, SOFT)
    return fit.Side(Image.fromarray(f.image()))


def made(maker, colours, top, *over, soft=None):
    """A wall of a kind, with things done to it in turn: `soft` on the stone itself (a Floor), `over` by hand."""
    def paint(seed, f=0):
        w = maker(colours, seed)
        if w.rgb is None:
            w.bake()
        for fn in soft or ():
            fn(w, seed, f)
        s = to_side(w)
        for fn in over:
            fn(s, seed, f)
        return s.t.image(), Image.fromarray(top[seed // 7 % CAPS])
    return paint


# -- done to the stone

def hang(colours, long=5):
    """Moss, weed or ice hanging from the coping."""
    a, b, hi = map(c, colours)

    def fn(w, seed, f):
        rng = np.random.default_rng(seed + 4)
        n = 0
        for x in range(16):
            n = max(0, min(long, n + int(rng.integers(-2, 3)))) if x else int(rng.integers(1, long))
            if n > 0:
                for y in range(n + 1):
                    w.rgb[y, x] = hi if y == 0 else mix(a, b, y / (n + 1)) if rng.random() < .72 else mix(a, hi, .45)
                w.rgb[n + 1, x] = np.array(w.rgb[n + 1, x]) * .5
    return fn


def seams(core, halo, amount=.6):
    """Fire in the joints, breathing."""
    core, halo = c(core), c(halo)

    def fn(w, seed, f):
        p = PULSE[f % 4]
        rng = np.random.default_rng(seed + 8)
        v = rng.random((4, 4)).repeat(4, 0).repeat(4, 1)
        m = w.joint & (v > 1 - amount - .06 * p)
        w.shine(m, mix(halo, core, .3 + .35 * p), halo, 2.6 + .5 * p, .3 + .12 * p)
        w.lay(m & (v > 1 - amount * .5), mix(core, WHITE, .15 * p))
    return fn


def fissure(core, halo, chance=.6):
    """A crack down the wall, with a light behind it if there's any left."""
    core, halo = c(core), c(halo)

    def fn(w, seed, f):
        rng = np.random.default_rng(seed + 3)
        x, m = 4 + int(rng.integers(0, 8)), np.zeros((16, 16), bool)
        for y in range(1, 15):
            m[y, x % 16] = True
            if rng.random() < .25:
                m[y, (x + 1) % 16] = True
            if rng.random() < .2:
                k = 1 if rng.random() < .5 else -1
                for i in range(1, 4):
                    m[min(15, y + i // 2), (x + k * i) % 16] = True
            x += int(rng.integers(-1, 2))
        w.lay(roll(m, 1, 0) & ~m, WHITE, .16)
        w.lay(m, BLACK, .88)
        if rng.random() < chance:
            p = PULSE[f % 4]
            q = m & (yy > 3) & (yy < 12)
            w.shine(q, mix(halo, core, .35 + .3 * p), halo, 3 + .4 * p, .3 + .1 * p)
    return fn


# -- done by hand on top

def runes(cols, *signs, glow=True):
    """A sign cut in the wall and filled with colour, some of it worn off."""
    cols = [c(q) for q in cols]

    def put(s, seed, f):
        k = seed // 7
        r = signs[k % len(signs)]
        if not r:
            return
        col = cols[k % len(cols)]
        p = PULSE[f % 4] if glow else 0
        x0, y0 = 8 - (len(r[0]) + 1) // 2, 8 - (len(r) + 1) // 2
        for j, row in enumerate(r):
            for i, q in enumerate(row):
                if q != ".":
                    s.put(x0 + i + 1, y0 + j + 1, WHITE, .22)
        for j, row in enumerate(r):
            for i, q in enumerate(row):
                if q != ".":
                    up = j == 0 or i >= len(r[j - 1]) or r[j - 1][i] == "."
                    b = (18, 14, 14) if q == "k" else mix(col, BLACK, .45 if up else .12)
                    s.put(x0 + i, y0 + j, mix(b, mix(col, WHITE, .35), .28 * p if q != "k" else 0) if glow else b, .7)
    return put


def band(gold, stone, mark, *beads):
    """A course of metal and stones let into the wall; the light runs along it."""
    gold, stone, mark = c(gold), c(stone), c(mark)

    def put(s, seed, f):
        s.box(0, 5, 15, 5, mix(gold, WHITE, .45)); s.box(0, 6, 15, 6, gold)
        s.box(0, 7, 15, 9, stone); s.box(0, 7, 15, 7, mix(stone, BLACK, .5))
        s.box(0, 10, 15, 10, gold); s.box(0, 11, 15, 11, mix(gold, BLACK, .45)); s.box(0, 12, 15, 12, BLACK, .5)
        for k, x in enumerate((2, 10)):
            p = PULSE[(f + 2 * k) % 4]
            q = mix(mark, WHITE, .12 + .18 * p)
            for dx, dy in ((1, 0), (0, 1), (1, 1), (2, 1), (1, 2)):
                s.put(x + dx, 7 + dy, mix(q, BLACK, .25) if dy == 2 else q)
            s.put(x + 1, 8, mix(mark, WHITE, .5 + .2 * p)); s.put(x, 7, mark, .15 * p); s.put(x + 2, 7, mark, .15 * p)
        x = f * 4 + 1
        s.put(x, 5, WHITE); s.put(x + 1, 5, WHITE, .6); s.put(x, 6, WHITE, .5)
    return put


def eyes(col, every=3, at=None):
    """Two eyes in the dark; they shut now and then."""
    col = c(col)

    def put(s, seed, f):
        k = seed // 7
        if k % every:
            return
        x, y = at or (5 + k % 3, 8)
        for dx in range(-2, 5):
            for dy in range(-2, 3):
                if abs(dx - 1) + abs(dy) * 1.3 < 4.2:
                    s.put(x + dx, y + dy, (6, 4, 8), .94)
        if (f + k) % 4:
            for dx in (-1, 3):
                s.put(x + dx, y, mix(col, WHITE, .45)); s.put(x + dx, y + 1, col); s.put(x + dx, y - 1, col, .3)
    return put


def anemones(cols):
    """Coral on the rock, its tips alight by turns."""
    cols = [c(q) for q in cols]

    def put(s, seed, f):
        k = seed // 7
        for n, (x, y) in enumerate(fit.spots(seed, 2, 1, 11, 6)):
            q = cols[(n + k) % len(cols)]
            sway = (0, 0, 1, 0)[(f + n) % 4]
            p = PULSE[(f + n) % 4]
            for dx, dy in ((1, 4), (2, 4), (1, 3), (2, 3), (0, 2), (3, 2), (2, 2), (0, 1), (3, 1), (2, 1)):
                s.put(x + dx + (sway if dy < 3 else 0), y + dy, mix(q, BLACK, .1 * dy))
            for dx in (0, 2, 3):
                s.put(x + dx + sway, y, mix(q, WHITE, .35 + .25 * p)); s.put(x + dx + sway, y - 1, q, .18 * p)
            s.box(x, y + 5, x + 3, y + 5, BLACK, .4)
    return put


def rime(s, seed, f):
    """Ice: a glint that travels, frost in the corners."""
    for x in range(16):
        n = 1 + (x * 7 + seed) % 5
        for y in range(n):
            s.put(x, y, (240, 250, 255), .95 if y < 2 else .55)
        s.put(x, n, (40, 80, 130), .3)
    k = (f * 5 + seed) % 16
    for i in range(6):
        s.put(k + i, 11 - i, WHITE, .7); s.put(k + i + 1, 11 - i, WHITE, .3)


def soul_light(s, seed, f):
    """Between two boards, the light of something that went down with the ship."""
    k = seed // 7
    if k % 3:
        return
    x = 4 * (1 + k % 3)
    p = PULSE[f % 4]
    q = mix(c("#1c8c78"), c("#a4ffe4"), .3 + .3 * p)
    s.box(x, 5, x, 10, q); s.box(x - 1, 5, x - 1, 10, c("#24a890"), .22 + .12 * p); s.box(x + 1, 5, x + 1, 10, c("#24a890"), .22 + .12 * p)


def niche(s, seed, f):
    """A skull in its hole in the wall."""
    if seed // 7 % 8 != 1:
        return
    s.box(3, 4, 12, 12, (8, 9, 13)); s.box(4, 3, 11, 3, (8, 9, 13)); s.box(3, 12, 12, 12, WHITE, .25)
    s.art(4, 5, (".aaaaa.", "aaaaaab", "akkakkb", "aekaekb", "aaakaab", ".ababb.", ".b.b.b."), {"a": c("#cfc8b0"), "b": c("#8a826c"), "k": (14, 12, 16), "e": mix(c("#1c5c4c"), c("#8cffd0"), PULSE[f % 4] / 2)})


# ------------------------------------------------------------------------------------------------

def tri(a, b, d):
    return (c(a), c(b), c(d))


SANDS = tri("#8c6e3c", "#2c1f0e", "#d0a864")
JADE = tri("#446e59", "#10241c", "#84b898")
CRYPT = tri("#545d6b", "#161a22", "#94a2b4")
HELL = tri("#5a302c", "#150708", "#a05c48")
ALTAR = tri("#443440", "#120a10", "#806470")
MARBLE = tri("#8c8c9e", "#2c2b38", "#d4d4e4")
SEA = tri("#3b4d76", "#0f1830", "#7494c0")
CAVE = tri("#5c4f43", "#1a1410", "#96846e")
FROST = tri("#5c98c4", "#1c3c60", "#bce4fc")
WOOD = tri("#6c4930", "#1e100a", "#ac7c50")
WARD = tri("#565869", "#15151e", "#9698ae")
EARTH = tri("#574230", "#1a100a", "#8c6c4c")
SHIP = tri("#325753", "#08161a", "#6ca098")
NIGHT = tri("#413c5b", "#110e1c", "#7c749c")
DOOR = tri("#5e3a26", "#190c08", "#a06c44")
GILT = c("#d8a43c")
DRAKES = {"Black": tri("#57389a", "#140a28", "#a078e8"), "Blue": tri("#2c60ac", "#0a1a3c", "#78b4f4"), "Green": tri("#457c2e", "#102408", "#98cc54"), "Red": tri("#a83420", "#300a08", "#f07840")}

GLYPHS = fit.GLYPHS
SERPENTS = fit.SERPENTS
WARDS = ((".##.##.", "#.###.#", "#######", ".#####.", ".......", ".#####."), ("...#...", ".#.#.#.", "..###..", "#######", "..###..", ".#.#.#.", "...#..."), None, None)
CULT = (("...#...", "..#.#..", "..#.#..", ".#.#.#.", ".#.#.#.", "#######"), None, (".#####.", "#..#..#", "#.###.#", "#..#..#", ".#####."), None)


def coat(colours, amount):
    r = [mix(c(q), (10, 10, 18), .38) for q in colours]

    def fn(f, seed):
        v = noise(16, 16, 4, seed + 3) * .7 + noise(16, 16, 8, seed + 4) * .3
        m = v > np.quantile(v, 1 - amount)
        f.lay(roll(m, 1, 1) & ~m, BLACK, .4)
        f.lay(m, r[0])
        f.lay(m & (np.random.default_rng(seed).random((16, 16)) > .75), mix(r[0], r[2], .5))
        f.lay(m & ~roll(m, 1, 1), r[2])
        f.lay(m & ~roll(m, -1, -1), r[1])
    return fn


def embers(f, seed):
    """Fire in the joints round a capstone."""
    m = ((xx == 0) | (yy == 0)) & (noise(16, 16, 4, seed + 5) > .62)
    f.shine(m, c("#b04c18"), c("#7c2810"), 2, .4)


GREEN, SICK, WEED, BRIAR = ("#3f6e2e", "#183014", "#8cb850"), ("#33644e", "#122a20", "#6cac88"), ("#2c7c6c", "#0f3434", "#6cd0ac"), ("#5c3458", "#24122a", "#a4608c")
_brown, _brownm = cap(JADE), cap(JADE, 4, None, coat(GREEN, .5))
_grey, _greym = cap(CRYPT), cap(CRYPT, 4, None, coat(SICK, .45))
_ship, _night = cap(SHIP), cap(NIGHT, 3, None)
FLAT = {k: cap(v, 3, GILT) for k, v in DRAKES.items()}


def _on_ship(*over, n=1, frames=1, time=None):
    return made(boards, SHIP, _ship, *over), n, frames, time


def _on_brick(*over, n=1, frames=1, time=None, soft=None):
    return made(brick, NIGHT, _night, *over, soft=soft), n, frames, time


# -- the Mad Lab's

LABW = tri("#3c5070", "#0f1628", "#7c98bc")
_lab = cap(LABW)


def _on_lab(*over, n=1, frames=1, time=None, soft=None, colours=LABW):
    return made(brick, colours, _lab, *over, soft=soft), n, frames, time


def vent(s, seed, f):
    """In one of three, a grille with something breathing behind it."""
    if seed // 7 % 3 != 1:
        return
    s.box(3, 5, 12, 11, c("#5a7894")); s.box(3, 5, 12, 5, c("#9cb8d0")); s.box(4, 11, 12, 11, c("#1a2638")); s.box(12, 6, 12, 11, c("#2c4058"))
    for y in range(6, 11):
        s.box(4, y, 11, y, c("#0c1420") if y % 2 else c("#3c5070"))
    s.box(5, 9, 9, 9, c("#1f5a28"), .8)


def rack(s, seed, f):
    """Dials and a trace on a green screen, in a copper frame."""
    a, k = c("#8c6a50"), seed // 7
    s.box(0, 2, 15, 13, mix(a, BLACK, .45)); s.box(0, 2, 15, 2, mix(a, WHITE, .35)); s.box(0, 3, 15, 3, a); s.box(0, 13, 15, 13, mix(a, BLACK, .6))
    s.box(1, 5, 8, 10, c("#0c1c18")); s.box(1, 5, 8, 5, BLACK)
    for x in range(1, 9):
        s.put(x, 8 - (0, 0, 2, -1, 1, 0, 0, 1)[(x + 3 * k) % 8], c("#7cd8a0"), .8)
    for x, y, q in ((10, 5, "#c8483c"), (12, 5, "#d8a83c"), (14, 5, "#6cb8a8"), (10, 8, "#6cb8a8"), (13, 8, "#8cb0a8"), (10, 11, "#3c5868"), (12, 11, "#3c5868"), (14, 11, "#3c5868")):
        s.box(x, y, x + (x == 13), y + 1, c(q), .85)


def ward(s, seed, f):
    """A pane into the next room, and what's kept there."""
    s.box(2, 2, 13, 13, c("#5a7894")); s.box(3, 3, 13, 13, c("#1a2638")); s.box(3, 3, 12, 12, c("#0a1614"))
    k = seed // 7 % 3
    for x, y, w, h in ((6, 6, 4, 7), (5, 8, 6, 5)):
        s.box(x, y, x + w - 1, y + h - 1, c("#1c4028"), .8)
    if k == 1:
        s.put(7, 7, c("#c8f060")); s.put(9, 7, c("#c8f060"))
    for i in range(5):
        s.put(4 + i, 7 - i if 7 - i > 2 else 3, WHITE, .16)


def stripes(s, seed, f):
    """Amber and black: something behind it that wants room."""
    s.box(1, 3, 14, 12, c("#1c0e0a"))
    for y in range(4, 12):
        for x in range(2, 14):
            if (x + y) % 8 < 4:
                s.put(x, y, mix(c("#c8860c"), BLACK, .05 * (y - 4)))
    s.box(1, 3, 14, 3, mix(c("#7c98bc"), WHITE, .1)); s.box(1, 12, 14, 12, BLACK, .5)


def tube(col):
    """The vats' light through a pipe of glass; it swells and sinks."""
    col = c(col)

    def put(s, seed, f):
        p = (1, .55, .2, .55)[f % 4]
        s.box(0, 7, 15, 10, mix(c("#101828"), col, .3 + .35 * p)); s.box(0, 8, 15, 8, mix(col, WHITE, .1 + .35 * p)); s.box(0, 6, 15, 6, col, .1 + .16 * p); s.box(0, 11, 15, 11, col, .1 + .2 * p)
        for x in (1, 9):
            s.box(x, 6, x + 1, 11, c("#5a7894")); s.box(x + 1, 7, x + 1, 11, c("#1a2638"))
    return put


def striplight(s, seed, f):
    """A cold lamp in its panel."""
    s.box(1, 2, 14, 13, c("#4c6c88")); s.box(1, 2, 14, 2, c("#84a8c4")); s.box(1, 13, 14, 13, c("#1a2838")); s.box(14, 3, 14, 13, c("#2c4458"))
    s.box(4, 9, 11, 11, c("#1c2a36")); s.box(5, 9, 10, 10, c("#e4f4e8")); s.box(5, 10, 10, 10, c("#a4d0c4")); s.box(4, 12, 11, 12, c("#a4d0c4"), .3); s.box(4, 8, 11, 8, c("#a4d0c4"), .25)


WALLS = {
    "Tomb Wall": (made(brick, SANDS, cap(SANDS, 5, None), runes(("#2c6c8c", "#a83c24", "#3c2814", "#2c7c5c"), *GLYPHS, glow=False)), 12, 1, None),
    "Brown Wall": (made(brick, JADE, _brownm, soft=[hang(GREEN)]), 5, 1, None), "Brown Wall Drawing": (made(brick, JADE, _brown, runes(("#78d8a0", "#e0c048", "#58b48c"), *SERPENTS)), 6, 1, None), "Brown Wall Holes": (made(brick, JADE, _brown, fit.holes, eyes("#d8e048", 3)), 6, 4, .9),
    "Brown Wall Candles Light": (made(brick, JADE, _brown, fit.candles()), 1, 3, None), "Destructible Brown Wall": (made(brick, JADE, _brown, soft=[fissure("#c8f080", "#5c9c3c")]), 1, 1, None),
    "Grey Wall": (made(brick, CRYPT, _greym, niche, soft=[hang(SICK, 4)]), 8, 1, None), "Grey Wall Candle": (made(brick, CRYPT, _grey, fit.candles(fit.GLIMMER)), 1, 3, None), "Grey Wall Crack": (made(brick, CRYPT, _grey, soft=[fissure("#a4ffd8", "#2c9c80", .3)]), 6, 1, None),
    "Red Wall": (made(rock, HELL, cap(HELL, 6, None, embers), soft=[seams("#f49838", "#c8380c", .4)]), 6, 4, .5), "Red Torch Wall": (made(rock, HELL, cap(HELL, 6), fit.torch()), 1, 3, None),
    "Lab Wall": _on_lab(vent, n=6), "Lab Equipment Wall": _on_lab(rack, n=4), "Lab Window Wall": _on_lab(ward, n=3), "Lab Emergency Wall": _on_lab(stripes), "Lab Wall Blue Glow": _on_lab(tube("#2c84e8"), frames=4), "Lab Wall Green Glow": _on_lab(tube("#4cc43c"), frames=4),
    "Lab Destructible Wall": (made(rock, tri("#3a5088", "#101a3c", "#80a0d0"), cap(tri("#3a5088", "#101a3c", "#80a0d0")), soft=[fissure("#a8dcff", "#3c74d8", 1)]), 1, 1, None), "Blue Torch Wall": _on_lab(striplight),
    "LH Cult Wall": (made(brick, ALTAR, cap(ALTAR), runes(("#d0203c",), *CULT)), 4, 1, None), "LH Main Wall": (made(brick, MARBLE, cap(MARBLE, 3, GILT), band("#d8a43c", "#2c2c40", "#5cb4f0")), 3, 1, None),
    "Ocean Wall": (made(rock, SEA, cap(SEA), anemones(("#f07868", "#d890e8", "#f0c464"))), 5, 1, None), "Ocean Wall2": (made(rock, SEA, cap(SEA, 4, None, coat(WEED, .4)), soft=[hang(WEED, 5)]), 4, 1, None), "Cave Wall": (made(rock, CAVE, cap(CAVE), soft=[hang(("#5a7048", "#222e1c", "#94a86c"), 4)]), 1, 1, None),
    "Ice Destructible Wall": (made(rock, FROST, cap(tri("#a4d0ec", "#5c94c0", "#f0faff")), rime), 1, 1, None),
    "Wooden Wall": (made(boards, WOOD, cap(WOOD)), 4, 1, None), "Wooden Wall Torch Tutorial": (made(boards, WOOD, cap(WOOD), fit.torch()), 1, 3, None),
    "shtrs Shattered Walls": (made(brick, WARD, cap(WARD, 4, None, coat(GREEN, .3)), runes(("#7ca8ff",), *WARDS), soft=[hang(GREEN, 3), fissure("#b4d4ff", "#4868d0", .2)]), 6, 1, None), "shtrs Dirt Wall Destructible": (made(rock, EARTH, cap(EARTH), soft=[fissure("#ffd890", "#a06c30", 0)]), 1, 1, None),
    "GhostShip Wall": _on_ship(soul_light, n=6), "GhostShip Panel": _on_ship(fit.carved(c("#0a1c1c"), ("########", "#......#", "#......#", "#......#", "#......#", "########"))), "GhostShip Window": _on_ship(fit.window(c("#b08c40"), c("#1c7480"), None, c("#2c98a0")), frames=2, time=.9),
    "GhostShip Brig": _on_ship(fit.bars(c("#8494a0")), eyes("#6cffd8", 2, (7, 8)), n=2, frames=4, time=.7), "GhostShip Column": _on_ship(fit.pillar(c("#649490"), c("#b08c40"))),
    "GhostShip Map 1": _on_ship(fit.MAPS[0]), "GhostShip Map 2": _on_ship(fit.MAPS[1]), "GhostShip Bookshelf Lf": _on_ship(fit.shelf((c("#1a2c2c"), c("#4c746c")), fit.WAX)), "GhostShip Bookshelf Rt": _on_ship(fit.shelf((c("#1a2c2c"), c("#4c746c")), fit.WAX[::-1])),
    "Gothic Bricks": _on_brick(n=6, soft=[hang(BRIAR, 3)]), "Gothic Arch": _on_brick(fit.arch(c("#6c6494")), eyes("#d83c50", 4, (7, 9)), n=4, frames=4, time=.8), "Gothic Pillar": _on_brick(fit.pillar(c("#7c749c"), c("#b08c44")), n=2),
    "Gothic Window 1": _on_brick(fit.window(c("#7c749c"), c("#181c48"), c("#f4f0d8"), c("#b4c0ff")), frames=2), "Gothic Bookshelf": _on_brick(fit.shelf((c("#38222a"), c("#7c4c38")), fit.WAX), n=4),
    "Gothic Portrait": _on_brick(fit.PORTRAITS, n=2, frames=4, time=.8), "Gothic Landscape Lf": _on_brick(fit.LANDSCAPE[0]), "Gothic Landscape Rt": _on_brick(fit.LANDSCAPE[1]),
    "Dragon Wall Gold": (made(lambda q, s: hide(q, s, c("#f4d070")), tri("#a47424", "#3c2608", "#f0c850"), cap(tri("#8c6420", "#2c1c08", "#d8a840"), 3, c("#f0d078"))), 4, 1, None),
    "LOD White Wall": (made(lambda q, s: hide(q, s, GILT), tri("#9c9484", "#3c362c", "#ece4d0"), cap(tri("#7c7466", "#2c2820", "#bcb4a0"), 3, GILT)), 4, 1, None),
}
for _k, _p in DRAKES.items():
    _w = (made(lambda q, s: hide(q, s, GILT), _p, FLAT[_k]), 4, 1, None)
    WALLS["LOD %s Wall" % _k] = WALLS["Dragon Wall " + _k.replace("Black", "Purple")] = _w
for _k in ("", " 2", " 3", " 4", " 5"):
    WALLS["shtrs Wooden Gate" + _k] = (made(boards, DOOR, cap(DOOR), runes(("#7ca8ff",), (".####.", "#k..k#", "#....#", ".#..#.", "..##.."))), 1, 1, None)
