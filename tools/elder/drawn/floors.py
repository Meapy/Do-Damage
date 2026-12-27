"""Every Elder dungeon's floors, made with ground.py. FLOORS: a ground's name -> its picture (a function), or
(its picture, what moves over it, `<TopAnimate>`). Names that share a floor's stones share its picture too, so a
cracked slab or a line of gold lies in the same stones as those round it."""
import math

import numpy as np

from .fittings import p_stair

from .ground import (BLACK, THINGS, WHITE, Floor, away, c, cloud, crust, deep_void, drifting, dunes, flowers, glints, gold_line, grass, ice, mix, molten, once, ramp, roll,
                     s_compass, s_coil, s_crown, s_cult, s_eye, s_grave, s_knot, s_rune, s_scarab, s_skull, s_star, s_sun, sign, snow, soil, seam, stones_of, water)

BIG = ((3, 2), (2, 3), (2, 2), (4, 2), (2, 1), (3, 1), (1, 2))
SMALL = ((2, 2), (2, 1), (1, 2), (3, 1), (2, 1))

SANDS = (c("#66502f"), c("#241a10"), c("#a4834e"))
JADE = (c("#2b4a3b"), c("#0d1a16"), c("#588a70"))
CRYPT = (c("#383f4b"), c("#101319"), c("#667284"))
BASALT = (c("#36201f"), c("#0e0606"), c("#6a3f36"))
SHIP = (c("#26443f"), c("#071213"), c("#528078"))
NIGHT = (c("#2e2b45"), c("#0c0a16"), c("#565078"))
WARDS = (c("#3c3c4c"), c("#111119"), c("#6a6c82"))
ALTAR = (c("#2b212e"), c("#09060b"), c("#54424f"))
SOIL, WEBBED = (c("#3a2b21"), c("#150e0b"), c("#66503c")), (c("#332926"), c("#120c0b"), c("#5e4e46"))
GRASS, BLUEGRASS = (c("#24452b"), c("#0c1a12"), c("#548452")), (c("#1c3e43"), c("#0a181c"), c("#44807c"))
MARBLE, GILT = (c("#5e5e6e"), c("#24232f"), c("#8a8a9c")), c("#d09c38")
MOSS, SPRING, ROT = (c("#33572c"), c("#142414"), c("#6c9440")), (c("#3f7030"), c("#16280f"), c("#88bc48")), (c("#2f5a48"), c("#10241e"), c("#5c9474"))
SAND = (c("#80673c"), c("#46351e"), c("#ac8d58"))


# -- the Tomb of the Ancients: sandstone courses, a sun and a scarab worn into them

def _tomb(cracked=False, sanded=0.12, spots=False):
    f = Floor(8, 8, SANDS, 11)
    f.ashlar(BIG, [(2, 2, 4, 4), (11, 9, 3, 3), (7, 13, 1, 3), (13, 3, 1, 3)])
    f.rough(.55)
    f.carve(sign(26, s_sun), 19, 19, 1.5)
    f.carve(sign(18, s_scarab), 91, 75, 1.5)
    for k, (x, y) in enumerate(((58, 106), (58, 117), (106, 26), (106, 37))):
        f.carve(sign(6, s_rune(k)), x - 1, y, 1.6)
    if cracked:
        f.cracked()
    f.bake()
    f.drift(SAND, sanded, 1, 32, spots)
    f.scatter(stones_of(f.ramp), 10, 3, 24)
    return f.image()


def _gold():
    f = Floor(4, 4, [c("#201404"), c("#4a3008"), c("#7c5410"), c("#a87418"), c("#d09828"), c("#f0c850"), c("#fff0a8")], 5)
    f.flags(32, .3)
    f.L -= .55
    for k, (x, y) in enumerate(((0, 0), (32, 0), (0, 32), (32, 32))):
        yy, xx = np.mgrid[0:64, 0:64]
        d = np.minimum(np.minimum(xx - x, x + 32 - xx), np.minimum(yy - y, y + 32 - yy))
        f.L[(d == 4) | (d == 5)] -= 1.6
        f.L[d == 6] += .9
        s = f.carve(sign(18, (s_sun, s_scarab, s_eye, s_sun)[k]), x + 7, y + 7, 1.9)
        if k in (1, 2):
            f.gem = getattr(f, "gem", np.zeros_like(s)) | s
    f.bake()
    f.lay(f.gem, c("#1c6c9c"), .7)
    f.lay(f.gem & ~roll(f.gem, 1, 1), c("#0c3458"), .8)
    return f.image()


# -- the Pirate Cave

def _decking(colours, seed, damp=None, rot=None, high=8, lit=None, holes=0):
    f = Floor(8, 8, colours, seed)
    f.planks(high)
    f.rough(.35, 32, .006)
    f.cracks(5, 1, 16)
    if holes:
        for k in range(holes):
            rng = np.random.default_rng(seed + 50 + k)
            x, row, n = int(rng.random() * 128), int(rng.random() * 128 // high), int(7 + rng.random() * 9)
            yy, xx = np.mgrid[0:high - 1, 0:n]
            y = row * high + 1 + yy
            jag = (np.random.default_rng(seed + k).random((high - 1, 2)) * 3).astype(int)
            m = (xx >= jag[:, :1]) & (xx < n - jag[:, 1:])
            f.L[y[m] % 128, (x + xx[m]) % 128] = 0
            f.joint[y[m] % 128, (x + xx[m]) % 128] = True
    f.bake()
    for x, y in f.nails:
        f.rgb[y, x] = mix(colours[1], BLACK, .3)
        f.rgb[y, (x + 1) % f.w] = mix(colours[2], WHITE, .15)
    if lit:         # a light under the boards, coming up between them
        glow = f.joint & (cloud(f.w, f.h, seed + 4, 32) > .66)
        f.shine(glow, lit[0], lit[1], 4, .5)
    if rot:
        f.grow(rot, .2, 2, .22)
    if damp:
        f.pool(damp, .16, 3)
    return f


def _pirate():
    f = _decking((c("#4e3625"), c("#150c09"), c("#8a6442")), 21, None, None, 8)
    coin = {"a": c("#ffe880"), "b": c("#d8982c"), "k": c("#7c4c14")}
    f.scatter([(["ab", "bk"], coin), ([".ab.", "abbk", "bbk."], coin), (["ab..", "bk.a"], coin), (["b"], coin)], 7, 1, 30)
    return f.image()


def _beach_sand(colours, seed, bits=()):
    f = dunes(8, 8, colours, seed, 2, 1.4)
    f.scatter(stones_of(f.ramp), 12, 1, 14)
    if bits:
        f.scatter(bits, 12, 2, 20)
    return f.image()


_SHELL = {"a": c("#f8ecd8"), "b": c("#d8a898"), "k": c("#8c6458")}
SHELLS = [([".aa.", "abab", "bkbk", ".kk."], _SHELL), (["a.a", ".b.", "a.a"], {"a": c("#e89858"), "b": c("#c87038")}), (["ab", "bk"], _SHELL)]


# -- the Spider Den and the Forbidden Jungle

_SILK = {"a": c("#b8bcc8"), "b": c("#74788a"), "k": c("#403c48")}
SILK = [(["a...b", ".a.b.", "bbabb", ".b.a.", "b...a"], _SILK), (["..a..", ".aab.", "aabbk", ".bbk."], _SILK), (["b....", ".b...", "..aab"], _SILK)]


def _den(colours, seed, dark=False):
    f = soil(8, 8, colours, seed, .5, 6)
    if not dark:
        f.scatter(SILK + THINGS["bones"][:2], 9, 4, 28)
    return f.image()


def _cobble(colours, seed, moss, cell=10):
    f = Floor(8, 8, colours, seed)
    f.cobbles(8)
    f.rough(.4, 32)
    f.bake()
    f.grow(moss, .3, 1, .14)
    return f.image()


def _undergrowth():
    f = grass(8, 8, (c("#2a4a1e"), c("#0c1a0a"), c("#6c9c3c")), 31, 6, 1.0)
    fern = {"a": c("#8cc050"), "b": c("#4c8030"), "k": c("#1c3814")}
    f.scatter([(["a...a..", ".b.b.ab", "..bb.b.", "abkkbba", "..bkb..", ".b..b.a", "a...a.."], fern), (["..ab.", ".abbk", "abbk.", "bk..."], fern), ([".a.", "abb", "bbk", ".k."], fern)], 26, 2, 15)
    flowers(f, [c("#d84c8c"), c("#e8b840")], 9, 5)
    return f.image()


# -- the Snake Pit: jade slabs, the great coil in the middle of them

def _pit(cracked=False, moss=.12, coil=True, spots=False):
    f = Floor(8, 8, JADE, 41)
    f.ashlar(BIG, [(1, 1, 5, 5), (10, 8, 3, 3)] if coil else ())
    f.rough(.5)
    if coil:
        f.carve(sign(36, s_coil), 10, 10, 1.6)
        f.carve(sign(18, s_coil)[:, ::-1], 83, 67, 1.6)
    if cracked:
        f.cracked()
    f.bake()
    f.grow(SPRING if spots else MOSS, moss, 1, .2, spots=spots)
    f.scatter([(["ab", "bk"], {"a": c("#c8f0a8"), "b": c("#74b070"), "k": c("#28503c")})] + THINGS["bones"][3:], 8, 3, 28)
    return f.image()


def _plates(stripes=False):
    f = Floor(4, 4, (c("#54452a"), c("#1a140c"), c("#96794a")), 43)
    f.flags(32 if not stripes else 16, .9)
    f.rough(.5, 16, .02)
    y, x = np.mgrid[0:64, 0:64]
    if stripes:
        m = ((x + y) % 8 < 3) & (x % 16 > 2) & (x % 16 < 14) & (y % 16 > 2) & (y % 16 < 14)
        f.L[m] += 1.2
        f.L[roll(m, 1, 1) & ~m] -= 1.2
    n = 32 if not stripes else 16
    for a, b in ((3, 3), (n - 4, 3), (3, n - 4), (n - 4, n - 4)):
        m = np.isin((x - a) % n, (0, 1)) & np.isin((y - b) % n, (0, 1))
        f.L[m] = 5.5
        f.L[roll(m, 1, 1) & ~m] = .8
    f.bake()
    f.pool((c("#5c3018"), c("#341a10"), c("#8c5428")), .2, 1, 16)
    return f.image()


# -- the Mad Lab: steel plates bolted down, a drain or a cable's cover among them

LAB = (c("#2c3a4a"), c("#0b1119"), c("#566c84"))


def _bolts(f, rects):
    """A bolt in each corner of every plate big enough for them."""
    for x, y, w, h in rects:
        if w >= 16 and h >= 16:
            for a in (3, w - 4):
                for b in (3, h - 4):
                    f.L[(y + b) % f.h, (x + a) % f.w] = 5.2
                    f.L[(y + b + 1) % f.h, (x + a + 1) % f.w] = .7


def _lab(broken=False):
    f = Floor(8, 8, LAB, 201)
    plates = f.ashlar(((4, 4), (4, 2), (2, 4), (2, 2), (4, 3)), [(2, 2, 4, 4), (10, 9, 4, 4)])
    f.rough(.3, 32, .004)
    for x, y in ((16, 16), (80, 72)):       # a drain in the middle of two of them
        yy, xx = np.mgrid[0:128, 0:128]
        d = np.hypot(xx - x - 16, yy - y - 16)
        f.L[(d < 9) & (d >= 7.6)] += 1.1
        f.L[(d < 7.6) & (yy % 3 == 0)] = .4
    _bolts(f, plates)
    if broken:
        f.cracked()
    f.bake()
    f.pool((c("#1f3f2c"), c("#0f2418"), c("#4c8c4c")), .1, 1, 32)
    return f.image()


def _grate():
    """Slats over the pipes, something down there giving light."""
    f = Floor(4, 4, LAB, 203)
    y, x = np.mgrid[0:64, 0:64]
    slat, post = y % 8, x % 32
    f.L[:] = np.where(slat < 5, 3.2 + np.array([1.5, .3, 0, -.4, -1.3])[np.minimum(slat, 4)], .3)
    f.L[post < 3] = np.array([4.6, 3.2, 1.6])[np.minimum(post, 2)][post < 3]
    f.bake()
    v = cloud(64, 64, 204, 16)
    f.lay((slat >= 5) & (post >= 3), c("#2f7a34"), np.clip(v - .35, 0, 1) * .9)
    return f.image()


def _power():
    """What the coils draw from: boards under glass, their lamps small."""
    f = Floor(4, 4, (c("#1c2632"), c("#06090e"), c("#3c4c5c")), 205)
    f.flags(16, .5)
    f.bake()
    rng = np.random.default_rng(206)
    for k in range(26):
        x, y, n = int(rng.integers(0, 16)) * 4 + 2, int(rng.integers(0, 16)) * 4 + 2, int(rng.integers(6, 18))
        q = c("#5a4c22") if k % 3 else c("#1c5458")
        for i in range(n):
            f.rgb[y % 64, (x + i) % 64] = q
        for j in range(6 if k % 2 else 0):
            f.rgb[(y + j) % 64, (x + n) % 64] = q
        f.rgb[y % 64, x % 64] = c("#b4dc3c") if k % 3 else c("#50e0ec")
    return f.image()


# -- the Undead Lair: the dead under their own slabs

def _crypt(moss=0.1, spots=False):
    f = Floor(8, 8, CRYPT, 51)
    graves = [(1, 2, 3, 5), (9, 8, 3, 5), (10, 1, 5, 3)]
    f.ashlar(BIG, graves)
    f.rough(.5)
    yy, xx = np.mgrid[0:128, 0:128]
    for x, y, w, h in graves:       # a border cut round each grave
        d = np.minimum(np.minimum(xx - x * 8, x * 8 + w * 8 - xx), np.minimum(yy - y * 8, y * 8 + h * 8 - yy))
        f.L[d == 4] -= 1.7
        f.L[d == 5] += .7
        f.carve(sign(14, s_grave), x * 8 + w * 4 - 6, y * 8 + (6 if h > w else 5), 1.8)
        if h > w:
            for k in range(3):
                f.L[y * 8 + 24 + k * 3, x * 8 + 7 + k:x * 8 + w * 8 - 6 - k * 2] -= 1.6
    f.cracks(6, 2, 24)
    f.bake()
    f.grow(ROT, moss, 1, .2, spots=spots)
    f.scatter(THINGS["bones"], 9, 2, 28)
    return f.image()


def _skulls():
    f = Floor(4, 4, CRYPT, 53)
    f.flags(16, .8)
    f.rough(.4)
    eyes = np.zeros((64, 64), bool)
    for x in range(0, 64, 16):
        for y in range(0, 64, 16):
            f.L[y + 2:y + 15, x + 2:x + 15] -= .8
            m = sign(12, s_skull)
            yy, xx = np.nonzero(m)
            f.L[y + 3 + yy, x + 3 + xx] = 4.4
            f.L[y + 3 + yy[yy > 8], x + 3 + xx[yy > 8]] = 3.6
            for ex in (6, 7, 10, 11):
                eyes[y + 7:y + 9, x + ex] = True
    f.bake()
    f.shine(eyes, c("#a4ffd8"), c("#2ca888"), 3.4, .6)
    return f.image()


# -- the Abyss of Demons: black basalt over the fire

FIRE = (c("#ffb838"), c("#e04a10"))


def _abyss(split=False, pent=False):
    f = Floor(8, 8, (c("#341f22"), c("#0d0507"), c("#6e4038")), 61)
    f.ashlar(((2, 2), (2, 2), (3, 2), (2, 3), (1, 2), (2, 1)), [(9, 1, 5, 5), (2, 10, 3, 3)])
    f.rough(.6)
    s = f.carve(sign(36, s_star), 74, 10, 1.4)
    f.carve(sign(18, s_skull), 19, 83, 1.6)
    m = f.cracks(17 if split else 6, 4, 34 if split else 24, .12)
    f.bake()
    # it glows where the stones have drawn apart
    v = cloud(f.w, f.h, 65, 16)
    hot = (f.joint & (v > (.62 if split else .7))) | (m & (v > (.25 if split else .5)))
    f.shine(hot, FIRE[0], FIRE[1], 5, .6)
    f.lay(hot & (v > .82), c("#fff0a0"), .7)
    f.lay(s, c("#a82814"), .7)
    f.lay(s & (cloud(f.w, f.h, 66, 16) > .55), c("#f0641c"), .6)
    return f.image()


def _brimstone():
    f = Floor(4, 4, BASALT, 63)
    f.flags(16, .3)
    f.rough(.4)
    y, x = np.mgrid[0:64, 0:64]
    odd = ((x // 16 + y // 16) % 2 == 1) & ~f.joint
    f.L[odd] += 1.0
    f.bake()
    f.lay(odd, c("#8c2818"), .45)
    inlay = np.zeros((64, 64), bool)
    rows = ("...#...", "..##...", "..###.#", ".#####.", "###.###", "##...##", ".##.##.")
    for ty in range(4):
        for tx in range(4):
            if (tx + ty) % 2 == 0:
                for j, row in enumerate(rows):
                    for i, q in enumerate(row):
                        inlay[ty * 16 + 4 + j, tx * 16 + 5 + i] |= q == "#"
    f.shine(inlay, c("#ff8c28"), c("#c83410"), 3.4, .5)
    return f.image()


LAVA = [c("#480c08"), c("#741608"), c("#a42808"), c("#cc4408"), c("#ec7010"), c("#ffac2c"), c("#ffe488")]
CRUST = [c("#0c0405"), c("#1c0a0a"), c("#301312"), c("#48201c"), c("#643028"), c("#e0480c"), c("#ffa028")]


def _lava():
    return molten(8, 8, 71, LAVA)


def _skin(cover):
    return lambda: crust(8, 8, 73, CRUST, cover)


def _stepping(looks=5):
    """The way over the lava: a slab of pale ash stone to a square, cool and unlit where all round it is red and
    glowing, so it reads at a glance; the lava shows only in the thin gaps between slabs."""
    out = []
    for k in range(looks):
        r = np.random.default_rng(640 + k)
        p = np.zeros((16, 16, 4), np.uint8)
        p[1:15, 1:15, 3] = 255
        for y, x in ((1, 1), (1, 14), (14, 1), (14, 14)):
            p[y, x, 3] = 0
        L = 1.0 + (r.random((16, 16)) < .12) * .22 - (r.random((16, 16)) < .12) * .22
        L[1, :] = L[:, 1] = 2.0
        L[14, :] = L[:, 14] = 0.0
        # some are worn: a crack from one side, or a chip out of a corner
        if k == 1:
            for y, x in ((4, 13), (5, 12), (5, 11), (6, 10), (7, 9), (8, 9)):
                L[y, x], L[y + 1, x] = .2, 1.5
        if k == 2:
            p[12:15, 12:15, 3][np.add.outer(range(3), range(3)) > 1] = 0
        if k == 3:
            for y, x in ((10, 2), (10, 3), (9, 4), (9, 5), (8, 6)):
                L[y, x], L[y + 1, x] = .2, 1.5
        cols = np.array([c("#2e2a2e"), c("#746e70"), c("#a49c9a")], float)
        i = np.clip(L, 0, 1.999)
        lo = i.astype(int)
        p[..., :3] = (cols[lo] * (1 - (i - lo))[..., None] + cols[lo + 1] * (i - lo)[..., None]).round()
        out.append(p)
    return out


# what is laid over a floor, square by square: an object's name -> its looks
PATHS = {"Partial Red Floor": _stepping}


# -- the Ocean Trench

def _seabed():
    f = dunes(8, 8, (c("#28446a"), c("#0f1c36"), c("#5684a4")), 81, 2, 1.2)
    f.scatter(stones_of(f.ramp), 22, 1, 12)
    weed, coral, star = {"a": c("#74d8a0"), "b": c("#348c70"), "k": c("#143c40")}, {"a": c("#f8a490"), "b": c("#c85c64"), "k": c("#702c44")}, {"a": c("#f0c46c"), "b": c("#b87c3c")}
    f.scatter([(["a..a.", "b..b.", ".b.ba", ".bb.b", "..bk.", "..k.."], weed), (["a.a.a", "b.b.b", "bbabb", ".bbk.", "..k.."], coral), (["..a..", ".abb.", "abbbk", ".b.b.", "b...b"], star), ([".aa.", "abab", "bkbk", ".kk."], _SHELL), ([".a.", "b.b", ".b."], {"a": c("#c8f4ff"), "b": c("#74acc8")})], 24, 2, 17)
    return f.image()


# -- the Manor of the Immortals

def _manor(cracked=False, moss=0.0):
    f = Floor(8, 8, NIGHT, 91)
    f.ashlar(BIG, [(1, 9, 4, 4), (9, 2, 4, 4)])
    f.rough(.45)
    f.carve(sign(28, s_knot), 10, 74, 1.5)
    f.carve(sign(28, s_knot), 74, 18, 1.5)
    if cracked:
        f.cracked()
    f.bake()
    if moss:
        f.grow((c("#54304f"), c("#1e1020"), c("#8c5078")), moss, 1, .2)
        f.scatter([(["ab", "bk"], {"a": c("#c84058"), "b": c("#8c1c34"), "k": c("#400c1c")}), (["a.", "ba"], {"a": c("#c84058"), "b": c("#8c1c34")})], 16, 2, 18)
    return f.image()


def _parquet():
    """Diamonds of dark and light marble, a brass star where four meet."""
    f = Floor(4, 4, (c("#342f50"), c("#0f0c1a"), c("#6c6094")), 93)
    y, x = np.mgrid[0:64, 0:64]
    u, v = (x + y) % 32, (x - y) % 32
    dark = ((x + y) // 32 + (x - y) // 32) % 2 == 0
    f.joint = (u == 0) | (v == 0)
    f.L = np.where(dark, 2.2, 3.9) + np.where((u == 1) | (v == 31), 1.2, 0) - np.where((u == 31) | (v == 1), 1.0, 0)
    vein = np.sin((x * .16 + y * .3) + 4 * cloud(64, 64, 9, 32) * 2)
    f.L += np.where(np.abs(vein) < .1, 1.0, 0)
    f.L[f.joint] = .4
    f.bake()
    gem = np.zeros((64, 64), bool)
    for a, b in ((0, 0), (32, 0), (0, 32), (32, 32), (16, 16), (48, 16), (16, 48), (48, 48)):
        d = np.abs((x - a + 32) % 64 - 32) + np.abs((y - b + 32) % 64 - 32)
        f.lay(d < 5, BLACK, .6)
        f.lay(d < 4, c("#b08838"))
        f.lay((d < 4) & ((x - a + 32) % 64 - 32 + (y - b + 32) % 64 - 32 < 0), c("#f0cc70"))
        gem |= d < 2
    f.lay(gem, c("#7c1c34"))
    return f.image()


def _carpet(base, border, gold, mark, seed):
    def fn():
        f = Floor(2, 2, (base, border, mark), seed)
        y, x = np.mgrid[0:32, 0:32]
        dx, dy = np.abs((x + .5) % 32 - 16), np.abs((y + .5) % 32 - 16)
        d = dx + dy
        f.L = 2.9 + .4 * ((x + y) % 2) + .25 * (y % 4 == 0)
        f.bake()
        for lo, hi, q, a in ((14.4, 16.4, gold, .8), (12, 13.2, border, .8), (8.6, 9.8, mark, .7), (16.4, 17.6, border, .8)):
            f.lay((d >= lo) & (d < hi), q, a)
        fl = sign(15, lambda p: [p.disc(.42 * math.cos(k * math.tau / 8), .42 * math.sin(k * math.tau / 8), .3) for k in range(8)] + [p.disc(0, 0, .3, 0)])
        for a, b in ((0, 0), (16, 16)):
            m = np.zeros((32, 32), bool)
            yy, xx = np.nonzero(fl)
            m[(yy + b + 8) % 32, (xx + a + 8) % 32] = True
            f.lay(m, mark, .85)
            f.lay(m & ~roll(m, 1, 1), mix(mark, WHITE, .3), .8)
            r = np.hypot((x - a - 15.5 + 16) % 32 - 16, (y - b - 15.5 + 16) % 32 - 16)
            f.lay(r < 2, gold)
        return f.image()
    return fn


# -- the Lair of Draconis

def _scales(colours, seed, gold=c("#e8b848")):
    """A dragon's own hide, scale over scale, for its side of the hall."""
    def fn():
        w, h, sx, sy = 4, 4, 16, 8
        f = Floor(w, h, colours, seed)
        y, x = np.mgrid[0:64, 0:64]
        rng = np.random.default_rng(seed)
        f.L[:] = 0
        for row in range(-1, 64 // sy + 2):         # each row lies over the one below it
            r = 64 // sy + 1 - row
            for col in range(-1, 5):
                cx, cy = col * sx + (sx / 2 if r % 2 else 0) + 7.5, r * sy - 1
                X, Y = (x - cx + 32) % 64 - 32, y - cy
                d = np.hypot(X / 8.4, Y / 11.5)
                m = (Y >= -1) & (d <= 1)
                t = np.random.default_rng(seed + (r % (64 // sy)) * 31 + col % 4).random()
                q = 3.2 + (t - .5) * 1.3 - Y * .1 - X * .06 + np.where(d > .84, -1.4, 0) + np.where((d > .7) & (d <= .84), 1.5, 0) + np.where((np.abs(X) < 1) & (Y > 1) & (Y < 7), -.8, 0) + np.where((np.abs(X + 1.6) < .6) & (Y > 1) & (Y < 7), .7, 0)
                f.L = np.where(m, np.where(d > .95, .3, q), f.L)
        f.bake()
        for _ in range(5):
            a, b = int(rng.random() * 64), int(rng.random() * 64)
            f.rgb[b, a] = gold
        return f.image()
    return fn


def _ivory(colours, seed):
    def fn():
        f = Floor(8, 8, colours, seed)
        f.ashlar(((4, 4), (4, 2), (2, 4), (2, 2)), [(2, 2, 4, 4), (10, 10, 4, 4)])
        f.rough(.3, 32, .004)
        for x, y in ((18, 18), (82, 82)):
            f.carve(sign(28, s_compass), x, y, 1.4)
        f.bake()
        y, x = np.mgrid[0:128, 0:128]
        v = np.sin((x * 3 + y * 5) * math.tau / 128 + 7 * cloud(128, 128, seed + 2, 32))
        m = seam(v)
        f.lay(m & ~f.joint, mix(colours[0], colours[1], .6), .6)
        f.lay(roll(m, 1, 1) & ~m & ~f.joint, WHITE, .14)
        f.lay(f.joint & (cloud(128, 128, seed + 3, 32) > .45), GILT, .75)
        return f.image()
    return fn


# -- the Shatters

def _ward(broken=1, moss=.06, colours=WARDS, seed=101, spots=False):
    f = Floor(8, 8, colours, seed)
    f.ashlar(BIG, [(2, 8, 5, 5), (10, 2, 4, 4)])
    f.rough(.55)
    s = f.carve(sign(36, s_crown), 18, 66, 1.5) | f.carve(sign(28, s_compass), 82, 18, 1.5)
    f.cracks(13 * broken + 4, 2, 34, .12)
    f.bake()
    # the wards' last light
    f.shine(f.rim(s) & (cloud(128, 128, seed + 8, 32) > .45), c("#9cc4ff"), c("#4058b0"), 3, .4)
    f.grow(ROT if spots else MOSS, moss, 1, .22, spots=spots)
    f.scatter(stones_of(f.ramp), 16, 2, 18)
    return f.image()


def _signs(base, dark, mark, seed, signs):
    def fn():
        f = Floor(4, 4, (base, dark, mix(base, mark, .5)), seed)
        f.flags(32, .5)
        f.rough(.4)
        s = np.zeros((64, 64), bool)
        for k, (x, y) in enumerate(((0, 0), (32, 0), (0, 32), (32, 32))):
            if signs[k]:
                s |= f.carve(sign(20, signs[k]), x + 7, y + 7, 1.5)
        f.bake()
        f.shine(s, mark, mix(mark, base, .5), 3.4, .4)
        f.lay(s & ~roll(s, 1, 1), mix(mark, BLACK, .35), .8)
        return f.image()
    return fn


def _courtyard():
    f = grass(8, 8, (c("#26361f"), c("#0c140b"), c("#5a7440")), 105, 5, .95)
    f.scatter(stones_of(ramp(*WARDS)), 18, 1, 16)
    flowers(f, [c("#7c94d8")], 7, 3)
    return f.image()


# -- the Lost Halls

def _hall():
    f = Floor(8, 8, (c("#454450"), c("#141319"), c("#767688")), 111)
    f.ashlar(BIG, [(3, 3, 4, 4), (11, 10, 3, 3)])
    f.rough(.5)
    f.carve(sign(28, s_knot), 26, 26, 1.5)
    f.cracks(6, 2, 24)
    f.bake()
    f.lay(f.joint & (cloud(128, 128, 113, 32) > .72), GILT, .7)
    f.scatter(stones_of(f.ramp), 9, 2, 24)
    return f.image()


def _marble(sides="", gem=None):
    """White marble in great slabs, veined in grey and gold."""
    f = Floor(8, 8, MARBLE, 115)
    f.ashlar(((4, 4), (4, 4), (4, 2), (2, 4), (2, 2)), [(0, 0, 4, 4), (8, 8, 4, 4)], tone=.7)
    y, x = np.mgrid[0:128, 0:128]
    v = cloud(128, 128, 116, 32)
    k = f.L.copy()
    f.L += np.where(f.joint, 0, (v - .5) * 1.5 + np.where(np.sin((x + y) * math.tau / 32) > .95, .3, 0))
    a, b = np.sin((x * 2 + y * 3) * math.tau / 128 + 8 * v), np.sin((x * 5 - y * 2) * math.tau / 128 + 9 * cloud(128, 128, 117, 32))
    vein, fine = seam(a) & ~f.joint, seam(b) & ~f.joint & (cloud(128, 128, 119, 32) > .52)
    f.L[vein] -= 1.6
    f.L[roll(vein, 1, 1) & ~vein & ~f.joint] += .9
    f.bake()
    f.lay(fine, GILT, .7)
    f.lay(fine & (cloud(128, 128, 118, 8) > .6), c("#ffe49c"), .8)
    out = f.image()
    if sides:
        out = gold_line(out, sides, GILT)
    if gem:
        out = gold_line(out, "lrud", GILT)
        d = np.abs(x % 16 - 7.5) + np.abs(y % 16 - 7.5)
        X, Y = x % 16 - 7.5, y % 16 - 7.5
        for m, q in ((d < 5, mix(gem, BLACK, .6)), (d < 4, gem), ((d < 4) & (X + Y < -1), mix(gem, WHITE, .35)), ((d < 4) & (X + Y > 2), mix(gem, BLACK, .3)), ((np.abs(X + 1) < .6) & (np.abs(Y + 1) < .6), WHITE)):
            out[m, :3] = q
    return out


# -- the Cultist Hideout

def _altar(blood=.05, spots=False):
    f = Floor(8, 8, ALTAR, 121)
    f.ashlar(BIG, [(1, 1, 5, 5), (10, 9, 4, 4)])
    f.rough(.5)
    s = f.carve(sign(36, s_cult), 10, 10, 1.5)
    t = f.carve(sign(28, s_eye), 82, 74, 1.5)
    f.cracks(5, 2, 24)
    f.bake()
    f.lay(s | t, c("#941428"), .75)
    f.shine((s | t) & (cloud(128, 128, 123, 16) > .52), c("#ff5a50"), c("#a01024"), 3.6, .45)
    f.pool((c("#7c0c1c"), c("#38060e"), c("#d83440")), blood, 2, 32, spots)
    f.scatter([(["ab", "bk"], {"a": c("#e8dcc0"), "b": c("#a89878"), "k": c("#5c4c40")})] + THINGS["bones"][:1], 7, 2, 30)
    return f.image()


def _runner(across):
    """The altar's own floor under it; the cloth is a Top."""
    def fn():
        w, h = (4, 1) if across else (1, 4)
        W, H = w * 16, h * 16
        y, x = np.mgrid[0:H, 0:W]
        at, along = (y, x) if across else (x, y)
        cloth, gold = c("#6c0c1e"), c("#c08c30")
        out = np.zeros((H, W, 4), np.uint8)
        on = (at >= 2) & (at <= 13)
        q = np.where(((x + y) % 2 == 0)[..., None], cloth, mix(cloth, BLACK, .16)).astype(float)
        out[..., :3] = q
        for k, col in ((2, mix(cloth, BLACK, .6)), (13, mix(cloth, BLACK, .6)), (3, gold), (12, mix(gold, BLACK, .25)), (4, mix(cloth, BLACK, .4)), (11, mix(cloth, BLACK, .4))):
            out[at == k, :3] = col
        d = np.abs((along % 16) - 7.5) + np.abs(at - 7.5)
        out[(d >= 2.5) & (d < 3.6), :3] = gold
        out[d < 1.6, :3] = c("#f0d070")
        out[on, 3] = 255
        return out
    return fn


# -- the Void

def _platform():
    f = Floor(8, 8, (c("#271c54"), c("#08051a"), c("#54429a")), 131)
    f.ashlar(((2, 2), (3, 2), (2, 3), (4, 2), (2, 4)), [(2, 2, 5, 5), (10, 9, 4, 4)])
    f.rough(.4)
    s = f.carve(sign(36, s_eye), 18, 18, 1.5) | f.carve(sign(28, s_star), 82, 74, 1.5)
    m = f.cracks(12, 2, 34, .16)
    f.bake()
    f.shine(m & (cloud(128, 128, 133, 32) > .5), c("#c45cb4"), c("#702890"), 4, .35)
    # dim enough that a shot over it stands out
    f.shine(s, c("#a03c94"), c("#5c2490"), 4, .3)
    f.lay(s & (cloud(128, 128, 134, 16) > .6), c("#e47cc4"), .6)
    return f.image()


def _abyssal():
    return deep_void(8, 8, 141, c("#10062c"), c("#6c28c4"), c("#ff7cd0"))


# -- the Haunted Cemetery

def _graveyard(colours, seed):
    f = grass(8, 8, colours, seed, 5, 1.0)
    f.scatter(stones_of(ramp(*CRYPT)) + THINGS["bones"], 14, 2, 24)
    return f


def _path():
    f = Floor(8, 8, (c("#464d54"), c("#12181a"), c("#7c868e")), 153)
    f.cobbles(16, 1, 1.2, 1.6)
    f.rough(.5, 32)
    f.cracks(7, 1, 16)
    f.bake()
    f.grow(MOSS, .2, 1, .2)
    f.scatter(THINGS["bones"], 5, 2, 36)
    return f.image()


def _petals(cols, dead):
    f = _graveyard(GRASS, 151)
    flowers(f, cols, 120, 6, dead)
    return f.image()


# -- the Sprite World's belts: they carry you the way the arrows run

def _belt(col, bright, way):
    """One square, scrolling, so it runs into itself: two chevrons, the way it pushes."""
    def fn():
        y, x = np.mgrid[0:16, 0:16]
        run, side = {"up": (15 - y, x), "down": (y, x), "left": (15 - x, y), "right": (x, y)}[way]
        base = mix(col, BLACK, .3)
        out = np.zeros((16, 16, 4), np.uint8)
        out[..., 3] = 255
        out[..., :3] = base
        k = (run + np.abs(side - 7.5) - .5) % 8
        for m, q in ((k < 4, col), (k < 3, mix(col, bright, .45)), (k < 2, mix(col, bright, .9)), (k < 1, mix(bright, WHITE, .4))):
            out[m, :3] = q
        for s, q in ((0, mix(col, BLACK, .55)), (15, mix(col, BLACK, .55)), (1, mix(col, bright, .6)), (14, mix(col, bright, .35))):
            out[side == s, :3] = q
        return out
    return fn


def _prism():
    f = Floor(4, 4, (c("#545a78"), c("#1c2034"), c("#a4acd4")), 161)
    f.flags(16, 1.0)
    y, x = np.mgrid[0:64, 0:64]
    X, Y = x % 16 - 8, y % 16 - 8
    # each cut as a stone is: four faces, four lights
    f.L += np.where(f.joint, 0, np.where(np.abs(X) > np.abs(Y), np.where(X < 0, .6, -.5), np.where(Y < 0, 1.0, -1.0))) * np.where(np.maximum(np.abs(X), np.abs(Y)) > 3, 1, 0)
    f.bake()
    s = np.zeros((64, 64), bool)
    for tx, ty, q in ((0, 0, "#ff8cd8"), (2, 1, "#8cd8ff"), (1, 3, "#b48cff"), (3, 2, "#a4ffc4")):
        d = np.minimum(np.abs(x - tx * 16 - 8), np.abs(y - ty * 16 - 8)) * 2.4 + np.maximum(np.abs(x - tx * 16 - 8), np.abs(y - ty * 16 - 8))
        f.lay(d < 6, c(q), .5)
        f.lay(d < 3.6, WHITE, .85)
    return f.image()


# ------------------------------------------------------------------------------------------------

def flow(dx, dy, kind="Flow"):
    return '<TopAnimate dx="%g" dy="%g">%s</TopAnimate>' % (dx * .7, dy * .7, kind)


def _sea(deep, mid, light, seed, k=.5, cell=16):
    """Water, and the light moving on it the other way."""
    return (lambda: water(8, 8, seed, c(deep), c(mid), c(light), cell), lambda: glints(8, 8, seed + 5, c(light), cell, k), flow(-.2, .26, "Wave"))


_bad_vat, _good_vat = _sea("#17501a", "#2f9a24", "#a8f050", 207, .4), _sea("#123f86", "#2474cc", "#a0e0ff", 209, .4)
_black = (c("#141026"), c("#34305c"), c("#8c84c0"))
_lava_floor = (_lava, _skin(.6), flow(.12, .05))
_void_floor = (_abyssal, lambda: drifting(8, 8, 143, c("#ff7cd0"), c("#a070ff")), flow(-.16, .1))
_tomb0, _pit0, _crypt0 = lambda: _tomb(), lambda: _pit(), lambda: _crypt()
_cult0 = lambda: _altar()
_green = lambda: _graveyard(GRASS, 151).image()
_blue = lambda: _graveyard(BLUEGRASS, 152).image()
_road = lambda: _path()
DRAKES = {"Black": (c("#3c2660"), c("#0c0618"), c("#8458c4")), "Blue": (c("#1e457f"), c("#07122a"), c("#589ce0")), "Green": (c("#325a26"), c("#0b180a"), c("#7cb048")), "Red": (c("#7e2219"), c("#200707"), c("#e06038"))}

FLOORS = {
    # the Tomb of the Ancients
    "Sandstone Tile": _tomb0, "Cracked Sandstone Tile": lambda: _tomb(True), "Sand Covered Tile": lambda: _tomb(False, .5, True), "Missing Tile": lambda: _beach_sand((c("#75592f"), c("#38260f"), c("#a88650")), 13, THINGS["bones"]), "Gold Tile": _gold, "Nexus Shop Tile tg": _gold,
    "Golden Earth Sand": lambda: _beach_sand((c("#70552a"), c("#38260f"), c("#a88444")), 15),
    # the Pirate Cave
    "Brown Lines": _pirate, "Light Sand": lambda: _beach_sand((c("#6e5d41"), c("#382c20"), c("#a48e68")), 23, SHELLS), "Shallow Water": _sea("#123448", "#2c7484", "#a4e4e0", 25),
    # the Spider Den, the Forbidden Jungle
    "Dirt": lambda: _den(SOIL, 26), "Dirt Hole": lambda: _den((c("#221814"), c("#0a0606"), c("#443428")), 27, True), "SpiderDirt": lambda: _den(WEBBED, 28), "Spider Dirt Hole": lambda: _den((c("#1c1614"), c("#080606"), c("#3a302c")), 29, True),
    "Dark Cobblestone": lambda: _cobble((c("#3a443d"), c("#0f1512"), c("#6e8070")), 30, MOSS), "Undergrowth": _undergrowth,
    # the Snake Pit
    "Brown Closed": _pit0, "Brown Quad": _pit0, "Brown Closed Broken 1": lambda: _pit(True), "Brown Closed Broken 2": lambda: _pit(False, .52, True, True), "Metal Plates": _plates, "Metal Plate Stripes": lambda: _plates(True),
    # the Mad Lab: the vats kept as plainly green and blue as they were, since that's how they're told apart
    "Lab Floor": lambda: _lab(), "Lab Broken Floor": lambda: _lab(True), "Lab Grate Floor": _grate, "Lab Floor Power": _power, "Lab Floor Power Nowalk": _power,
    "Lab Bad Vat Rug": _bad_vat, "Lab Bad Vat No Slow": _bad_vat, "Lab Good Vat Rug": _good_vat, "Lab Good Vat No Slow": _good_vat,
    # the Undead Lair
    "Grey Closed": _crypt0, "Grey Quad": lambda: _crypt(.46, True), "Grey Circle": _skulls,
    # the Abyss of Demons
    "Red Small Checks": lambda: _abyss(), "Red Closed": lambda: _abyss(), "Red Quad": lambda: _abyss(True), "Red Checker Board": _brimstone, "Lava": _lava_floor, "Hot Lava": _lava_floor,
    # the Ocean Trench
    "OceanFloor": (_seabed, lambda: glints(8, 8, 83, c("#9ce4f8"), 16, .26), flow(.2, .2, "Wave")),
    # the Party Zone, kept bright
    "Dark Sand": lambda: _beach_sand((c("#6e5638"), c("#3c2a1a"), c("#a08458")), 171, SHELLS), "Gold Sand": lambda: _beach_sand((c("#9c7844"), c("#5c4224"), c("#cca868")), 172, SHELLS), "Bridge Light": lambda: _decking((c("#805432"), c("#2a180c"), c("#c08850")), 173).image(),
    "Yellow Grass": lambda: grass(8, 8, (c("#586a26"), c("#26320f"), c("#a8b848")), 174, 5).image(),
    "Tropical Water Deep": _sea("#0a3868", "#1c70a4", "#8cdcec", 175), "Tropical Water Mid": _sea("#12547c", "#2c94b4", "#a4ecec", 176), "Tropical Water Surf": _sea("#266c84", "#5cb4bc", "#ecffff", 177, .6),
    # the Manor of the Immortals
    "Gothic Floor Slabs": lambda: _manor(), "Gothic Floor Slabs 2": lambda: _manor(True), "Gothic Floor Slabs 3": lambda: _manor(False, .16), "Gothic Big Tile": _parquet, "Gothic Rug": _carpet(c("#600f22"), c("#2c060e"), c("#c08c34"), c("#a83848"), 95),
    "Black Water": _sea("#0a0818", "#2a264c", "#8480b0", 96, .35), "Black Water Light": _sea("#141228", "#3c3868", "#a4a0d0", 97, .4),
    # Davy Jones's Locker: a light under the boards
    "GhostGround Dark": lambda: _decking((c("#152a2b"), c("#04090b"), c("#305654")), 98, None, ROT, 8, (c("#7cffd8"), c("#1c9c88")), 3).image(), "GhostGround Mid": lambda: _decking((c("#1e393a"), c("#060e10"), c("#3e6c6a")), 98, None, ROT, 8, (c("#7cffd8"), c("#1c9c88")), 3).image(),
    "GhostGround Light": lambda: _decking(SHIP, 98, None, ROT, 8, (c("#8cffdc"), c("#24a890")), 3).image(), "GhostGround ExLight": lambda: _decking((c("#30534f"), c("#0c1a1a"), c("#649a90")), 98, None, ROT, 8, (c("#a4ffe4"), c("#2cb49c")), 3).image(),
    "Ghostship Rug": _carpet(c("#1c375c"), c("#0a1830"), c("#8ca08c"), c("#4478a8"), 99),
    # the Lair of Draconis, a dragon's hide for each side; ivory for the Wyvern
    "LOD White Tile": _ivory((c("#706858"), c("#28231c"), c("#a89c84")), 101), "LOD White Tile Dark": _ivory((c("#544e46"), c("#1c1814"), c("#847a6a")), 101), "Dragon Tile Cream": _ivory((c("#706858"), c("#28231c"), c("#a89c84")), 101), "Dragon Tile Cream 2": _ivory((c("#5e5648"), c("#221e16"), c("#948a72")), 101),
    "GhostWater Slows": _sea("#121a48", "#344c98", "#a4c4fc", 103),
    # the Shatters
    "shtrs Shattered Floor": lambda: _ward(), "shtrs Disaster Floor": lambda: _ward(1, .5, spots=True), "shtrs Bridge": lambda: _ward(0, .04, (c("#4a4558"), c("#13111b"), c("#80788f")), 107), "Castle Stone Floor Tile": lambda: _ward(0, .03),
    "Oryx Room": _signs(c("#262d50"), c("#0c1024"), c("#90a0f0"), 108, (s_crown, s_skull, None, s_compass)), "Green BigSmall Squares": _signs(c("#1e402e"), c("#08160f"), c("#60dc94"), 109, (s_crown, None, s_skull, s_compass)),
    "Arena Dirt": lambda: _den((c("#4c3b2a"), c("#1e140e"), c("#7c6244")), 110, True), "Dark Grass": _courtyard, "Tutorial Wood Floor": lambda: _decking((c("#4e3021"), c("#160b08"), c("#865638")), 112).image(), "shtrs Pure Evil": _void_floor,
    # the Lost Halls
    "LH Hall Tile": _hall, "LH Main Tile": lambda: _marble(), "LH Titan Tile": lambda: _marble("", c("#b83c54")), "LH Gem Tile": lambda: _marble("", c("#4ca4e8")), "LH Water Tile": _sea("#222e4c", "#4c6c98", "#c4dcf4", 119),
    # the Cultist Hideout
    "LH Cult Main Tile": _cult0, "LH Cult Bloody Tile": lambda: _altar(.46, True), "LH Cult Top Tile H": _cult0, "LH Cult Top Tile V": _cult0,
    # the Void
    "LH Void Platform": _platform,
    # the Haunted Cemetery
    "Cemetery Grass": _green, "Cemetery Grass No Walk": _green, "Cemetery Grass Blue": _blue, "Cemetery Grass Blue Walkable": _blue, "Cemetery Grass Flowers": lambda: _petals([c("#c8c8e0"), c("#b48cd0"), c("#e0e0f0")], False), "Cemetery Grass Yellow": lambda: _petals([c("#b08430"), c("#c07830"), c("#8c6424")], True),
    "Cemetery Stone Path": _road, "Cemetery Stone Path No Walk": _road, "Cemetery Dirt Pile": lambda: _den((c("#3e2f25"), c("#160f0b"), c("#685240")), 154, True), "Cracked Purple Stone": lambda: _ward(1, .05, (c("#42364e"), c("#130e1a"), c("#746088")), 155),
    # the Ice Cave and the Inner Sanctum
    "Ice Slide": lambda: ice(8, 8, c("#1a3f66"), c("#5a96c0"), c("#d4f0ff"), 163).image(), "Snow": lambda: snow(8, 8, (c("#6e7f9c"), c("#3e4c68"), c("#a8b8d0")), 164).image(), "Snow White": lambda: snow(8, 8, (c("#7686a4"), c("#445270"), c("#b0c0d8")), 164).image(),
    # the Sprite World
    "White Alpha Square": _prism, "Blue Alpha Square": _belt(c("#1c3880"), c("#74b0ff"), "up"), "Green Alpha Square": _belt(c("#185430"), c("#74f09c"), "down"), "Purple Alpha Square": _belt(c("#50207c"), c("#d08cff"), "left"), "Red Alpha Square": _belt(c("#78202f"), c("#ff8494"), "right"),
}
for _k, _p in DRAKES.items():
    FLOORS["LOD %s Tile" % _k] = FLOORS["Dragon Tile " + _k.replace("Black", "Purple")] = _scales(_p, 104)
for _k, _s in (("B", "d"), ("BL", "dl"), ("BR", "dr"), ("L", "l"), ("R", "r"), ("U", "u"), ("UL", "ul"), ("UR", "ur")):
    FLOORS["LH Main Tile " + _k] = (lambda s: lambda: _marble(s))(_s)
for _k in ("Pure Evil", "LH Void Pure Evil Deep", "LH Void Pure Evil Depths", "LH Void Landmark E", "LH Void Landmark N", "LH Void Landmark S", "LH Void Landmark Stop", "LH Void Landmark W"):
    FLOORS[_k] = _void_floor

# what lies on some of them (their Top), many squares long
TOPS = {"LH Cult Top Tile H": _runner(True), "LH Cult Top Tile V": _runner(False)}
for _k in range(1, 10):         # the Forgotten King's steps, their carpet in rags
    FLOORS["shtrs broken stair %d" % _k] = (lambda k: lambda: np.array(p_stair(k)(5).convert("RGBA")))(_k)
