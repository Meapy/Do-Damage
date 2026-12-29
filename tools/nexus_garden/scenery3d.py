"""The Nexus's scenery in 3D: its trees, bushes, rocks, lanterns and garden pieces, each after the
sprite it takes the place of (sprites.py, extras.py, christmas.py): the same size, shape and
colours. Every builder takes `snow` for its Christmas self: the same model under snow.

Units are tiles, z up, from the middle of the object's tile, south toward the viewer; a sprite of
32 pixels is 3.2 tiles. `MODELS` lists them; build_nexus_garden.py, build_nexus_islands.py and
build_nexus_christmas.py write them. Look at them without the game:

    python tools/nexus_garden/scenery3d.py <picture.png> [name...]

Faces: a tree is seen forty at a time, so keep one to about 160 triangles and a small piece to
100. `Solid.thin` leaves out what a tree's clumps hide of each other: end a tree's builder with it."""
import math
import os
import sys

if __name__ == "__main__":
    sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    # as the package's own module, which pieces3d.py builds on
    from nexus_garden import scenery3d
    from nexus_garden.look import sheet
    sheet(sys.argv[1], {**scenery3d.garden(), **scenery3d.islands(), **scenery3d.christmas()}, sys.argv[2:])
    sys.exit()

from . import christmas as X  # noqa: E402
from .px import dither, hash2, hexc as C, mix  # noqa: E402
from .solid import Solid  # noqa: E402
from .sprites import BAMBOO, BARK, BLOSSOM, GLOW, LEAF, MAPLE, MOSS, PINE, STONE, WOOD  # noqa: E402

SNOW = X.SNOW


def bark(m, snow=False):
    def px(x, y, w, h):
        if snow and x in (3, 4, 5) and hash2(x, y // 2, 4) > 0.45:
            return SNOW[4]
        return dither(BARK, 0.35 + 0.35 * (x % 4 < 2) + 0.3 * (hash2(x, y // 3, 45) - 0.5), x, y)
    return m.pic(16, 16, px)


# --- trees -----------------------------------------------------------------------------------------

def sakura(seed, ramp=BLOSSOM, size=1.0, clumps=5, specks=None):
    """A cherry in full bloom, or a maple (`ramp`): a twisting trunk in three limbs, its crown in
    clumps. `size` 1 is the 32-pixel sprites' tree."""
    m = Solid(seed)
    pics = blossom(m, ramp, seed, specks, h=max(8, round(11 * size)))
    limbs(m, seed, size, size)
    r = lambda i: hash2(i, seed, 3) - 0.5
    for k in range(clumps):
        a = k / clumps * math.tau + r(5) * 3
        d = (0.84 + 0.2 * r(k + 6)) * size
        m.crown(math.cos(a) * d, math.sin(a) * d, (1.28 + 0.3 * r(k + 12)) * size, (0.62 + 0.2 * r(k + 20)) * size, 0.7 * size, pics, 6, seed + k)
    m.crown(0.2 * r(30) * size, 0.1 * r(31) * size, 1.72 * size, 0.84 * size, 0.86 * size, pics, 8, seed + 9)
    m.thin(0.0015 if size <= 1 else 0.001)
    return m, m.img


def weeping_sakura(seed):
    """A weeping cherry: a pale crown, and its long strands of blossom hanging round it in
    bunches, the trunk showing between them."""
    m = Solid(seed)
    pics = blossom(m, BLOSSOM, seed, light=0.08)
    limbs(m, seed)

    def strands(k):
        def px(x, y, w, h):
            # each strand two pixels wide, light down one side, ending where it likes
            s = x // 2
            if y > h - 1 - int(7 * hash2(s, k, 3)) or hash2(s, k, 8) > 0.9 and y > 5:
                return None
            v = 0.86 - 0.5 * y / h - 0.22 * (x % 2) + 0.2 * (hash2(s, k, 4) - 0.5) + 0.12 * (hash2(x, y // 2, k) - 0.5)
            return BLOSSOM[1] if y == h - 1 - int(7 * hash2(s, k, 3)) else dither(BLOSSOM, max(0.1, min(0.99, v)), x, y)
        return m.pic(24, 15, px)
    hang = [strands(1), strands(2)]
    n = 7
    for k in range(n):
        a = (k + 0.35 * (hash2(k, seed, 6) - 0.5)) / n * math.tau
        half = 0.3 + 0.06 * hash2(k, seed, 7)
        foot = 0.62 + 0.4 * hash2(k, seed, 8)
        for e in (-1, 1):
            # a bunch is two strips with a crease between, bowing out as it falls
            p, q = a + (0 if e > 0 else -half), a + (half if e > 0 else 0)
            at = lambda t, rr, z: (math.cos(t) * rr, math.sin(t) * rr, z)
            rr = lambda t: 1.36 - 0.12 * (abs(t - a) > 0.01)
            m.spread([at(p, 1.0, 1.95), at(q, 1.0, 1.95), at(q, rr(q), foot), at(p, rr(p), foot)], hang[(k + (e > 0)) % 2], (0, 0, 1.2))
    for k in range(4):
        a = k / 4 * math.tau + seed
        m.crown(math.cos(a) * 0.62, math.sin(a) * 0.62, 1.68 + 0.12 * hash2(k, seed, 9), 0.6, 0.55, pics, 6, seed + k)
    m.crown(0, 0, 1.95, 0.72, 0.72, pics, 7, seed + 9)
    m.thin()
    return m, m.img


def black_pine(seed, snow=False):
    """A garden pine: a leaning, crooked trunk, its needles trained in flat pads on their limbs."""
    m = Solid(seed, snow)
    b = bark(m, snow)
    pics = blossom(m, PINE, seed, ([PINE[5]], 0.05), snow=0.5 if snow else 0, light=0.1, h=8, cell=4)
    r = lambda i: hash2(i, seed, 3) - 0.5
    side = 1 if seed % 2 else -1
    spine = [(0, 0, 0), (0.12 * side, 0.05, 0.6), (-0.1 * side, 0, 1.2), (0.12 * side, 0, 1.95)]
    m.limb(spine, [0.24, 0.17, 0.14, 0.08], b)
    pads = [(1.0 * side, 0.15, 1.35, 0.68), (-0.95 * side, 0.3, 1.05, 0.7), (0.1, -0.85, 1.5, 0.66), (0.25 * side, 0.75, 0.86, 0.52), (0.1 * side, 0, 1.95, 0.8)]
    for k, (x, y, z, rad) in enumerate(pads):
        x, y = x + 0.2 * r(k), y + 0.2 * r(k + 9)
        if k < 4:
            m.limb([(0, 0, z - 0.42), (x * 0.8, y * 0.8, z + 0.05)], [0.1, 0.05], b, 4)
        m.crown(x, y, z, rad * 1.16, 0.34, pics, 7, seed + k, 0.56)
    m.thin()
    return m, m.img


def elder_sakura(seed=61):
    """The Elder Sakura, the great old cherry over the garden: roots like knuckles, a trunk three
    tiles through, limbs reaching out under a wide crown of blossom."""
    m = Solid(seed)
    b = bark(m)
    # five shades of blossom, a clump taking three: the crown is lit as one, dark at its rim and
    # bright on top
    shades = [m.leaves(BLOSSOM, 0.36 + 0.115 * k, 40, 17, 5, seed + 20 * k, 4, ([BLOSSOM[6]], 0.02 + 0.015 * k), fall=0.26) for k in range(5)]
    r = lambda i: hash2(i, seed, 3) - 0.5
    m.limb([(0, 0, 0), (0.1, 0, 1.0), (-0.1, 0, 3.4), (0.1, 0, 6.6)], [1.75, 1.2, 0.95, 0.85], b, 9)
    for k in range(8):
        a = k / 8 * math.tau + 0.3 * r(k)
        far = 2.5 + 0.9 * hash2(k, seed, 4)
        m.limb([(math.cos(a) * 0.8, math.sin(a) * 0.8, 0.95), (math.cos(a) * 1.7, math.sin(a) * 1.7, 0.4), (math.cos(a + 0.2) * far, math.sin(a + 0.2) * far, -0.05)], [0.5, 0.36, 0.12], b, 5)
    for k in range(9):
        a = k / 9 * math.tau + 0.4 * r(k + 20)
        far = 4.4 + 1.4 * hash2(k, seed, 5)
        mid = (math.cos(a) * far * 0.45, math.sin(a) * far * 0.36, 7.9 + r(k + 30))
        m.limb([(0, 0, 5.6 + 0.5 * r(k)), mid, (math.cos(a) * far, math.sin(a) * far * 0.8, 9.6 + r(k + 40))], [0.55, 0.36, 0.16], b, 5)
    # the crown: a dome of overlapping clumps, wider than it's deep, so the trunk shows under it
    # from the south; round its rim they hang lower and are smaller
    n = 34
    for k in range(n):
        up = ((k + 0.5) / n) ** 1.15
        out = math.sqrt(1 - up * up)
        a = k * 2.39996 + 0.5 * r(k + 50)
        rad = 1.75 + 0.75 * up + 0.4 * r(k + 90)
        d = 7.0 * out + 0.7 * r(k + 70)
        f = min(2, int(up * 2.2 + 0.35 + 0.5 * r(k + 30)))
        m.crown(math.cos(a) * d, math.sin(a) * d * 0.74, 8.9 + 4.4 * up + 0.9 * r(k + 130), rad, rad * 0.86, shades[f:f + 3], 7, seed + k)
    m.thin(0.0005)
    return m, m.img


def azalea(seed, snow=0.0, ramp=LEAF, specks=None):
    """A clipped azalea, or a holly bush: a dome of leaves with its flowers or berries on it."""
    m = Solid(seed, snow)
    pics = blossom(m, ramp, seed, specks or ([BLOSSOM[5], BLOSSOM[4], BLOSSOM[6]], 0.09), snow=snow, h=9, cell=4, fringe=2)
    side = 1 if seed % 2 else -1
    m.crown(-0.34 * side, 0.18, 0, 0.46, 0.5, pics, 7, seed + 3)
    m.crown(0.1 * side, -0.04, 0, 0.68, 0.84, pics, 9, seed)
    return m, m.img


def bamboo(seed, snow=False):
    """A stand of bamboo: jointed stalks close together, their leaves in tufts at the top."""
    m = Solid(seed, snow)

    def stalk(x, y, w, h):
        if (y + x // 4 * 3) % 6 == 0:
            return BAMBOO[4] if x % 4 < 2 else BAMBOO[3]
        return dither(BAMBOO, (0.72 if x % 4 in (0, 1) else 0.36) - (0.12 if (y + x // 4 * 3) % 6 == 5 else 0), x, y)
    cane = m.pic(16, 18, stalk)

    def blades(k):
        def px(x, y, w, h):
            # long leaves side by side, narrowing to their tips
            c = abs(x % 5 - 2)
            tip = h - 2 * hash2(x // 5, k, 3)
            if c > 2.4 * (1 - y / tip) + 0.3:
                return None
            if snow and y < h * 0.5 and hash2(x // 5, k, 6) > 0.35:
                return SNOW[5 if c else 6]
            return dither(BAMBOO, 0.95 - 0.2 * c - 0.35 * y / h + 0.25 * (hash2(x // 5, k, 4) - 0.5), x, y)
        return m.pic(25, 8, px)
    leaf = [blades(1), blades(2)]
    n = 13
    for k in range(n):
        # in three rows across the square, none quite in line
        x = ((k * 5) % n + 0.5) / n * 1.44 - 0.72 + 0.1 * (hash2(k, seed, 1) - 0.5)
        y = (k % 3 - 1) * 0.56 + 0.2 * (hash2(k, seed, 2) - 0.5)
        lean = 0.14 * (hash2(k, seed, 3) - 0.5)
        tall = 1.2 + 0.5 * hash2(k, seed, 4)
        m.limb([(x, y, 0), (x + lean, y, tall)], [0.12, 0.1], cane, 3)
        if k % 5 < 3:
            z = tall - 0.1 - 0.35 * hash2(k, seed, 5)
            turn = hash2(k, seed, 6) * 6
            for q in range(5):
                at = lambda j: (x + lean + math.cos(turn + j / 5 * math.tau) * 0.5, y + math.sin(turn + j / 5 * math.tau) * 0.5, z - 0.12)
                m.spread([(x + lean, y, z + 0.3), at(q), at(q + 1)], leaf[k % 2], (x + lean, y, z - 1))
    return m, m.img


def blossom(m, ramp, seed, specks=None, snow=0.0, light=0.0, h=11, cell=5, fringe=4):
    """A crown's three pictures: its lowest layer in shade, the cap in the light."""
    n = len(ramp)
    specks = specks or ([ramp[n - 1]], 0.06)
    return (m.leaves(ramp, 0.5 + light, 40, h - 1, cell, seed, fringe, fall=0.35, snow=snow * 0.4),
            m.leaves(ramp, 0.72 + light, 40, h, cell, seed + 20, fringe, specks, snow * 0.8, 0.45),
            m.leaves(ramp, 0.86 + light, 40, h, cell, seed + 40, fringe, specks, snow, 0.45))


def limbs(m, seed, tall=1.0, thick=1.0, snow=False):
    """A tree's trunk, twisting a little, parting into three limbs."""
    b = bark(m, snow)
    r = lambda i: hash2(i, seed, 3) - 0.5
    m.limb([(0, 0, 0), (0.16 * r(1), 0.04, 0.5 * tall), (0.3 * r(2), 0, 1.3 * tall)], [0.24 * thick, 0.15 * thick, 0.12 * thick], b)
    for k in range(3):
        a = k / 3 * math.tau + r(4) * 2
        m.limb([(0.05 * r(1), 0, 0.6 * tall), (math.cos(a) * 0.7 * tall, math.sin(a) * 0.7 * tall, 1.25 * tall)], [0.11 * thick, 0.06 * thick], b, 4)


def fir(seed, snow=True, deco=0, size=1.0, tiers=5):
    """A fir in snow: tiers of drooping boughs, each star-shaped and wider than the one over it.
    `deco` 1 hangs baubles on it and lights that twinkle, 2 a gold star on top as well."""
    m = Solid(seed, snow)
    b = bark(m)

    def boughs(t, k):
        def px(x, y, w, h):
            # needles from the trunk (top) to the tips (foot): snow on the shoulders and the tips
            v = (y + 0.5) / h
            tip = abs((x % 8) - 3.5) / 4                 # 0 in the middle of a spray, 1 between two
            if v > 0.8 and (v - 0.8) * 5 > 1.15 - tip * 0.9 - 0.3 * hash2(x, k, 5):
                return None
            lump = 0.1 * math.sin(x * 0.8 + k) + 0.12 * (hash2(x // 2, k, 6) - 0.5)
            if 0.34 + lump < v < 0.78 + lump - tip * 0.22:
                return SNOW[6] if v < 0.5 else SNOW[5] if hash2(x, y, k) > 0.2 else SNOW[4]
            if v >= 0.78 + lump - tip * 0.22 and hash2(x, y, k + 3) > 0.9:
                return SNOW[4]
            return dither(X.FIR, t - 0.35 * (v > 0.75) + 0.2 * ((x + y) % 4 < 2) + 0.15 * (hash2(x, y, 9) - 0.5), x, y)
        return m.pic(40, 13, px)
    pics = [boughs(0.55, 1), boughs(0.62, 2)]
    m.limb([(0, 0, 0), (0, 0, 0.6 * size)], [0.17 * size, 0.15 * size], b)
    foot, rise = 0.42 * size, 0.46 * size
    n = 8
    lights = []
    for i in range(tiers):
        f = i / (tiers - 1)
        r = (1.42 - 1.1 * f) * size
        z0 = foot + rise * i
        z1 = z0 + (0.82 - 0.2 * f) * size
        turn = i * 0.4 + seed
        ring = []
        for k in range(n * 2 if i < 2 else n):
            c = n * 2 if i < 2 else n
            out = 1.0 if k % 2 == 0 or c == n else 0.8
            a = turn + k / c * math.tau
            rr = r * out * (1 + 0.1 * (hash2(k, i, seed) - 0.5))
            ring.append((math.cos(a) * rr, math.sin(a) * rr, z0 + (0.1 if out < 1 else 0) * size))
        inner = 0.12 * size if i < tiers - 1 else 0.0
        c = len(ring)
        for k in range(c):
            p, q = ring[k], ring[(k + 1) % c]
            pic = pics[(i + k) % 2]
            away = (0, 0, z0 - 1.0)
            if inner:
                a0, a1 = turn + k / c * math.tau, turn + (k + 1) / c * math.tau
                m.spread([(math.cos(a0) * inner, math.sin(a0) * inner, z1), (math.cos(a1) * inner, math.sin(a1) * inner, z1), q, p], pic, away)
            else:
                m.spread([(0, 0, z1), q, p], pic, away)
            if deco and ((k + i) % 2 == 0 or size > 1.2):
                g = 0.55 + 0.3 * hash2(k, i, seed + 3)
                at = tuple((p[j] + q[j]) / 2 * g + (0 if j < 2 else z1 * (1 - g)) for j in range(3))
                lights.append((at, (p[0] + q[0], p[1] + q[1], r * 1.6), len(lights)))
    if deco:
        bulbs = [m.pic(5, 5, _bulb(c)) for c in X.BULBS]
        for at, out, k in lights:
            m.decal(tuple(at[j] + out[j] * 0.03 for j in range(3)), out, 0.13 * size ** 0.5, bulbs[(k * 2 + seed) % len(bulbs)], "DecalGlowTwinkle%d" % (k % 4))
    if deco >= 2:
        gold = m.flat(X.GOLD[2:], 0.8, 8, 8)
        top = foot + rise * (tiers - 1) + 0.62 * size + 0.16 * size
        for plane in range(2):
            a = plane * math.pi / 2 + 0.5
            pts = []
            for k in range(10):
                t = math.pi / 2 + k * math.pi / 5
                rr = (0.3 if k % 2 == 0 else 0.13) * size ** 0.5
                pts.append((math.cos(a) * math.cos(t) * rr, math.sin(a) * math.cos(t) * rr, top + math.sin(t) * rr))
            for s in (1, -1):
                away = (-math.sin(a) * s, math.cos(a) * s, top)
                for k in range(0, 10, 2):
                    m.face([(0, 0, top), pts[k - 1], pts[k], pts[k + 1]], [(gold[0] + 4, gold[1] + 4), (gold[0] + 1, gold[1] + 7), (gold[0] + 4, gold[1] + 1), (gold[0] + 7, gold[1] + 7)], away, "Glow")
    return m, m.img


def _bulb(colour):
    def px(x, y, w, h):
        d = math.hypot(x - 2, y - 2)
        return mix(colour, (255, 255, 255), 0.6) if d < 0.8 else colour if d < 1.5 else mix(colour, (0, 0, 0), 0.35) if d < 2.3 else None
    return px


# --- rocks and lanterns ------------------------------------------------------------------------------

def _rock(m, t, w=32, h=12, seed=1):
    return m.pic(w, h, lambda x, y, w, h: dither(STONE, t + 0.3 * (hash2(x // 3, y // 3, seed) - 0.5) + 0.15 * (hash2(x, y, seed) - 0.5), x, y))


def _moss(m, seed=1):
    return m.pic(32, 14, lambda x, y, w, h: dither(MOSS if hash2(x // 3, y // 3, seed) > 0.3 else STONE[1:], 0.5 + 0.4 * (hash2(x, y, seed + 1) - 0.5), x, y))


def _drift(m, w=32, h=14, seed=3):
    return m.pic(w, h, lambda x, y, w, h: SNOW[6] if hash2(x, y, seed) > 0.45 else SNOW[5])


def boulder(seed, snow=False):
    """A moss-topped garden rock, a smaller one leaning on it."""
    m = Solid(seed, snow)
    low, side = _rock(m, 0.38, seed=seed), _rock(m, 0.62, seed=seed + 1)
    top = _drift(m) if snow else _moss(m, seed)
    m.heap(0.06, -0.08, [(0.62, 0), (0.66, 0.26), (0.5, 0.56), (0.26, 0.72)], [low, side, top, top], 7, seed, 0.22, 0.82)
    m.heap(-0.42, 0.26, [(0.3, 0), (0.31, 0.14), (0.18, 0.32)], [low, side, top], 6, seed + 5, 0.22)
    return m, m.img


def stone_lantern(snow=False):
    """A toro: a foot, a post, a deck, the light box with its windows, a broad roof with upturned
    corners and a finial. (mesh, picture, its picture with the light low)."""
    m = Solid(7, snow)
    stone, dark = _rock(m, 0.62, 24, 12), _rock(m, 0.4, 24, 12, 2)
    roof = m.pic(16, 9, lambda x, y, w, h: (SNOW[6 if hash2(x, y, 1) > 0.3 else 5] if snow and y < 7 else
                                            MOSS[2 + (x + y) % 2] if not snow and hash2(x // 2, y // 2, 5) > 0.62 else
                                            STONE[1] if y == h - 1 else dither(STONE, 0.72 - 0.25 * y / h + 0.15 * (hash2(x, y, 6) - 0.5), x, y)))

    def window(x, y, w, h):
        if x in (0, w - 1) or y in (0, h - 1):
            return STONE[2]
        return GLOW[3] if abs(x - w / 2 + 0.5) < 1 and 2 < y < h - 1 else GLOW[2]
    pane = m.pic(6, 6, window)
    m.box(-0.36, -0.36, 0, 0.36, 0.36, 0.14, dark, top=stone)
    m.turned(0, 0, [(0.2, 0.14), (0.14, 0.24), (0.14, 0.42), (0.22, 0.5)], stone, 6)
    m.box(-0.3, -0.3, 0.5, 0.3, 0.3, 0.6, dark, top=stone)
    m.box(-0.23, -0.23, 0.6, 0.23, 0.23, 1.14, pane, lid=False, mat="Glow")
    # the roof: four slopes to a point, the corners swept up
    e, lift, z0, z1 = 0.42, 0.07, 1.14, 1.5
    corner = [(-e, e), (e, e), (e, -e), (-e, -e)]
    u0, v0, u1, v1 = roof
    for k in range(4):
        (ax, ay), (bx, by) = corner[k], corner[(k + 1) % 4]
        mx, my = (ax + bx) / 2 * 0.94, (ay + by) / 2 * 0.94
        a, b, mid = (ax, ay, z0 + lift), (bx, by, z0 + lift), (mx, my, z0)
        peak = (0, 0, z1)
        uv = [((u0 + u1) / 2, v0 + 0.5), (u0 + 0.5, v1 - 0.5), ((u0 + u1) / 2, v1 - 0.5), (u1 - 0.5, v1 - 0.5)]
        m.face([peak, a, mid], [uv[0], uv[1], uv[2]], (0, 0, 0))
        m.face([peak, mid, b], [uv[0], uv[2], uv[3]], (0, 0, 0))
        # its edge, a stone's thickness
        for p, q in ((a, mid), (mid, b)):
            low = lambda r: (r[0], r[1], r[2] - 0.08)
            m.quad(p, q, low(q), low(p), (dark[0], dark[1], dark[0] + 6, dark[1] + 2), (0, 0, z0))
    m.turned(0, 0, [(0.07, z1 - 0.08), (0.11, z1 + 0.03), (0, z1 + 0.17)], _drift(m, 8, 6) if snow else stone, 5)
    low = m.img.copy()
    u0, v0, u1, v1 = pane
    for y in range(v0 + 1, v1 - 1):
        for x in range(u0 + 1, u1 - 1):
            low.putpixel((x, y), GLOW[2 if low.getpixel((x, y))[:3] == GLOW[3] else 1] + (255,))
    return m, m.img, low


# --- Christmas ---------------------------------------------------------------------------------------

PRESENTS = [(X.RED, X.GOLD), (X.GREEN, X.RED), (X.BLUE, X.SILVER), (X.PURPLE, X.GOLD), (X.GOLD, X.RED), (X.SILVER, X.BLUE)]


def _wrap(m, box, ribbon):
    def side(x, y, w, h):
        if x in (w // 2 - 1, w // 2):
            return ribbon[3 if x < w // 2 else 2]
        return box[1] if y == 2 else dither(box, (0.8 if y < 2 else 0.6) - 0.25 * y / h, x, y)

    def top(x, y, w, h):
        if x in (w // 2 - 1, w // 2) or y in (h // 2 - 1, h // 2):
            return ribbon[3]
        return dither(box, 0.82 + 0.12 * (hash2(x, y, 2) - 0.5), x, y)
    return m.pic(10, 8, side), m.pic(10, 10, top), m.flat(ribbon, 0.75, 8, 8, 0.4)


def gift(m, x, y, z, w, d, h, wrap, turn=0.0, bow=True):
    """A wrapped box standing at (x, y, z), turned, with a bow."""
    side, top, rib = wrap
    c, s = math.cos(turn), math.sin(turn)
    at = lambda px, py, pz: (x + px * c - py * s, y + px * s + py * c, z + pz)
    ring = [(-w, d), (w, d), (w, -d), (-w, -d)]
    for k in range(4):
        a, b = ring[k], ring[(k + 1) % 4]
        m.quad(at(*a, h), at(*b, h), at(*b, 0), at(*a, 0), side, (x, y, z + h / 2))
    m.quad(*[at(*p, h) for p in (ring[3], ring[2], ring[1], ring[0])], top, (x, y, z))
    if bow:
        # two loops, each a little tent, and a knot
        for q in (-1, 1):
            p0, p1 = at(0, 0, h), at(q * 0.3, 0, h + 0.2)
            for e in (-1, 1):
                m.patch([at(q * 0.16, 0, h + 0.26), p1, at(q * 0.26, e * 0.12, h + 0.02), p0], rib, at(q * 0.15, -e * 0.3, h))


def present(k):
    """A present in one of `PRESENTS`' wrappings: the same box, its picture its own."""
    m = Solid(3)
    gift(m, 0, 0, 0, 0.5, 0.4, 0.68, _wrap(m, *PRESENTS[k]))
    return m, m.img


# name -> (its meshes, one picked for each copy: each (mesh, picture, ...), how long each picture
# shows (animated) or None (one picked for each copy), the ways it can be turned, its shadow)
class Entry:
    def __init__(self, meshes, times=None, turns=8, shadow=0.16, rotation=0, contrast=0.45):
        self.meshes, self.times, self.turns, self.shadow, self.rotation = meshes, times, turns, shadow, rotation
        self.contrast = contrast


MODELS_JSON = os.path.join(os.path.dirname(os.path.abspath(__file__)), "scenery_models.json")


def dress(objects, entries, sheet, sheet_name, folder, script):
    """Gives each of `entries` its models in its object's XML (`objects`), beside its sprite, which
    stays its picture elsewhere (the wiki): `<Model>`s, `<ModelTexture>`s on `sheet`, how it's
    turned and lit (the client's `ModelLook`). Writes the OBJ files to `folder` and lists them for
    assets/manifest.json. Whatever models an object came with (a copy of the garden's) go first."""
    import json
    import xml.etree.ElementTree as ET

    def sub(parent, tag, text=None, **attrs):
        e = ET.SubElement(parent, tag, attrs)
        if text is not None:
            e.text = str(text)
        return e
    listed = json.load(open(MODELS_JSON)) if os.path.exists(MODELS_JSON) else {}
    mine = []
    left = dict(entries)
    for o in objects:
        name = o.get("id")
        # (only scenery's: a building's are its own)
        if o.find("ModelTexture") is not None:
            for child in [c for c in o if c.tag.startswith("Model") or c.tag == "Rotation"]:
                o.remove(child)
        e = left.pop(name, None)
        if e is None:
            continue
        for k, (mesh, *_) in enumerate(e.meshes):
            model = name if len(e.meshes) == 1 else "%s %d" % (name, k + 1)
            file = "nexusScenery%s.obj" % model.replace(" ", "")
            with open(os.path.join(folder, file), "w", newline="\n") as f:
                f.write(mesh.obj(model, script))
            mine.append([model, file])
            sub(o, "Model", model)
        for k, img in enumerate(e.meshes[0][1:]):
            t = sub(o, "ModelTexture", **({"time": str(e.times[k])} if e.times else {}))
            sub(t, "File", sheet_name)
            sub(t, "Index", "0x%02x" % sheet.add(img))
        if e.turns > 1:
            sub(o, "ModelTurns", e.turns)
        if e.rotation:
            sub(o, "Rotation", e.rotation)
        sub(o, "ModelContrast", e.contrast)
        sub(o, "ModelShadow", e.shadow)
        sub(o, "ModelDepthSort")
    if left:
        raise SystemExit("no such objects to give models: %s" % ", ".join(left))
    listed[script] = mine
    with open(MODELS_JSON, "w", newline="\n") as f:
        json.dump(listed, f, indent=1, sort_keys=True)
        f.write("\n")


def pieces(name, snow=False):
    """The garden's pieces, everyday or under snow: they face south, so most aren't turned."""
    from . import pieces3d as P
    light = 0.3 if snow else 0.45
    one = lambda build, **kw: Entry([build(snow=snow)], **{"turns": 1, "contrast": light, **kw})
    return {
        name + "Paper Lantern": one(P.paper_lantern, times=(0.7, 0.15)),
        name + "Paper Lantern L": Entry([P.paper_lantern(True, snow)], times=(0.7, 0.15), turns=1, contrast=light),
        name + "Bench": one(P.bench),
        name + "Wayside Shrine": one(P.shrine),
        name + "Weapon Rack": one(P.weapon_rack),
        name + "Straw Dummy": one(P.straw_dummy),
        name + "Taiko": one(P.taiko),
        name + "Anvil": one(P.anvil),
        name + "Nobori Red": Entry([P.nobori(P.NOBORI_RED, snow)], times=(0.5, 0.5), turns=1, contrast=0.2),
        name + "Nobori Indigo": Entry([P.nobori(P.NOBORI_INDIGO, snow)], times=(0.55, 0.55), turns=1, contrast=0.2),
        name + "Samurai Statue": one(P.samurai_statue, shadow=0.2),
    }


def islands():
    """The islands' own (build_nexus_islands.py)."""
    from . import pieces3d as P
    return {
        "NI Bar Stool": Entry([P.bar_stool()], turns=8),
        "NI Telescope": Entry([P.telescope()], turns=1),
    }


def garden():
    """The everyday ones, by the object that takes them."""
    from . import pieces3d as P
    return {
        "NG Sakura Tree": Entry([sakura(11), sakura(12)], contrast=0.2),
        "NG Weeping Sakura": Entry([weeping_sakura(21), weeping_sakura(22)], contrast=0.2),
        "NG Maple": Entry([sakura(41, MAPLE, clumps=5), sakura(42, MAPLE, clumps=6)], contrast=0.25),
        "NG Great Sakura": Entry([sakura(51, size=1.5, clumps=7)], contrast=0.2),
        "NG Young Sakura": Entry([sakura(1, size=0.55, clumps=3), sakura(2, size=0.55, clumps=4)], contrast=0.2),
        "NG Elder Sakura": Entry([elder_sakura()], turns=1, contrast=0.12, shadow=0.2),
        "NG Black Pine": Entry([black_pine(31), black_pine(32)], turns=2, contrast=0.35),
        "NG Azalea": Entry([azalea(1), azalea(2)], contrast=0.3),
        "NG Bamboo": Entry([bamboo(1), bamboo(2)], turns=4, contrast=0.2),
        "NG Boulder": Entry([boulder(1), boulder(2)]),
        "NG Stone Lantern": Entry([stone_lantern()], times=(0.6, 0.2), turns=1),
        **pieces("NG "),
        "NG Garden Basin": Entry([P.basin()], times=(0.35,) * 3, turns=1),
        "NG Armoire": Entry([P.armoire()], turns=1),
        "NG Guild Register": Entry([P.guild_register()], turns=1),
        "NG Guild Board": Entry([P.guild_register()], turns=1),
    }


def christmas():
    from . import pieces3d as P
    gifts = [present(k) for k in range(len(PRESENTS))]
    return {
        "NX Fir": Entry([fir(1), fir(2)], contrast=0.28),
        "NX Snowy Black Pine": Entry([black_pine(31, True), black_pine(32, True)], turns=2, contrast=0.35),
        "NX Snowy Bamboo": Entry([bamboo(1, True), bamboo(2, True)], turns=4, contrast=0.2),
        "NX Snowy Boulder": Entry([boulder(1, True), boulder(2, True)], contrast=0.28),
        "NX Snowy Stone Lantern": Entry([stone_lantern(True)], times=(0.6, 0.2), turns=1, contrast=0.3),
        "NX Lit Fir": Entry([fir(3, deco=1), fir(4, deco=1)], contrast=0.28),
        "NX Lit Fir B": Entry([fir(5, deco=2), fir(6, deco=2)], contrast=0.28),
        "NX Grand Fir": Entry([fir(7, deco=2, size=1.5, tiers=6)], turns=1, contrast=0.28),
        "NX Young Fir": Entry([fir(8, size=0.56, tiers=4), fir(9, size=0.56, tiers=4)], contrast=0.28),
        "NX Holly": Entry([azalea(k, 0.36, X.GREEN[:4], ([X.RED[3], X.RED[2]], 0.16)) for k in (3, 4)], contrast=0.3),
        "NX Snow Drift": Entry([P.snow_drift(1), P.snow_drift(2)], shadow=0.1, contrast=0.25),
        "NX Present Pile": Entry([P.present_pile()], turns=1),
        "NX Snowman": Entry([P.snowman(1), P.snowman(2)], turns=1, contrast=0.3),
        "NX Candy Cane": Entry([P.candy_cane()], turns=1),
        **pieces("NX Snowy ", True),
        "NX Snowy Bar Stool": Entry([P.bar_stool(True)], turns=8),
        "NX Snowy Telescope": Entry([P.telescope(True)], turns=1),
        "NX Present": Entry([(gifts[0][0],) + tuple(img for _, img in gifts)], turns=16),
    }
