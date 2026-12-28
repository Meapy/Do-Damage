"""The floors of Oryx's Sanctuary, Inferno and Elysium, 16 by 16 a square, drawn with what the Elder dungeons'
are (tools/elder/drawn/ground.py) and as quiet as theirs (tools/elder/tiles.py `painted`).

The three are one building: the same slabs, studded middle and rug, in navy stone and crimson, in burnt basalt
and embers, in white marble, gold and purple. FLOORS: a ground's name -> its picture, many squares wide, laid by
position. OVER: what moves over it, with its `<TopAnimate>`."""

import numpy as np
from PIL import Image

from elder.drawn.ground import (BLACK, Floor, c, calm, cloud, crust, dimmed, dunes, glints, grass, flowers, mix, molten,
                                roll, sign, water)

BIG = ((3, 2), (2, 3), (2, 2), (4, 2), (2, 1), (3, 1), (1, 2))


def tri(*q):
    return tuple(c(v) for v in q)


# a world's stone (its slabs, its studs, the line between them), its rug (cloth, border, thread) and its seed
WORLDS = {
    "O3": dict(slab=tri("#202e4a", "#0a1124", "#394d72"), stud=tri("#303a42", "#10171e", "#54626a"), line=None,
               rug=tri("#2c2850", "#a81c3a", "#d8415c"), seed=701),
    "O4": dict(slab=tri("#3a1c1a", "#120606", "#5e322a"), stud=tri("#451b17", "#170706", "#6e3026"), line=(c("#ff8a28"), c("#b82c0c")),
               rug=tri("#34090c", "#8c2210", "#e07820"), seed=731),
    "O5": dict(slab=tri("#d2d6e6", "#9298b8", "#f2f4fc"), stud=tri("#c49a4c", "#7e5a24", "#e8c880"), line=None,
               rug=tri("#46267c", "#c8963a", "#f4d878"), seed=761),
}


def slabs(w):
    """The halls' floor: old squared stones."""
    def paint():
        f = Floor(8, 8, w["slab"], w["seed"])
        f.ashlar(BIG, tone=.8)
        f.rough(.5)
        m = f.cracks(4, 2, 18)
        f.bake()
        if w["line"]:           # what's under the Inferno shows through where the stone has split
            f.shine(m, w["line"][0], w["line"][1], 3, .4)
        if w["seed"] == 761:    # a little blue in the marble's veins, and gold run into its cracks
            v = Floor(8, 8, w["slab"], 5).cracks(12, 1, 30, .1)
            f.lay(v & ~f.joint, c("#8c9cd0"), .4)
            f.lay(m, c("#c89a48"), .7)
        return f.image()
    return paint


def studs(w):
    """The arena's floor: great pyramids of cut stone standing on their corners, a boss where four of them meet.
    As it was, but low, so that shots and what stands on it are plainer than it is."""
    def paint():
        f = Floor(8, 8, w["stud"], w["seed"] + 3)
        y, x = np.mgrid[0:f.h, 0:f.w]
        n = 32
        u, v = (x + y) % n, (x - y) % n          # along the two slants
        a, b = np.minimum(u, n - 1 - u), np.minimum(v, n - 1 - v)
        q = np.full((f.h, f.w), 3.0)
        up, left = u < n / 2, v < n / 2
        ridge = np.minimum(a, b)
        face = np.where(a < b, np.where(up, 1.0, -1.0), np.where(left, .35, -.45))
        q += face * .95
        q[ridge > 11] = 3.5                     # its flat top
        q[(ridge > 10) & (ridge <= 11)] += .5
        f.joint = ridge < 1
        f.L = q
        k = ((x // n + (x + y) // n * 3 + (x - y) // n * 5) % 7) / 7
        f.L += (k - .5) * .25
        f.rough(.45)
        f.L[f.joint] = .6
        f.L[roll(f.joint, 1, 1) & ~f.joint] += .5
        for oy in range(0, f.h, n):              # the studs at the corners
            for ox in range(0, f.w, n):
                for px, py in ((0, 0), (n // 2, n // 2)):
                    dx, dy = (x - ox - px + f.w / 2) % f.w - f.w / 2, (y - oy - py + f.h / 2) % f.h - f.h / 2
                    d = np.hypot(dx, dy)
                    f.L[d < 4.3] = .6
                    m = d < 3.3
                    f.L[m] = 3.4 - (dx + dy)[m] * .42
                    f.joint[d < 4.3] = False
        f.bake()
        if w["line"]:
            g = cloud(f.w, f.h, w["seed"] + 9, 32) > .56
            f.shine(f.joint & g, w["line"][0], w["line"][1], 3, .34)
        return f.image()
    return paint


# -- the rug: cloth, a border down each side, and Oryx's mark in the middle of the hall

def cloth(w, wide, high):
    f = Floor(wide, high, w["rug"], w["seed"] + 5)
    y, x = np.mgrid[0:f.h, 0:f.w]
    base = np.array(w["rug"][0], float)
    q = np.full((f.h, f.w), 1.0) - ((x + y) % 2) * .07 - (y % 4 == 0) * .05
    q += (cloud(f.w, f.h, w["seed"] + 6, 16) - .5) * .14
    f.rgb = base * q[..., None]
    d = abs(x % 16 - 7.5) + abs(y % 16 - 7.5)
    f.lay((d > 6) & (d < 8), mix(w["rug"][0], w["rug"][1], .5), .22)     # a lattice woven in it
    return f


def base(w):
    return lambda: cloth(w, 4, 4).image()


def border(w, side):
    """One square wide: a cord, a band and Oryx's horns over and over between two threads."""
    def paint():
        f = cloth(w, 1, 2)
        _, line, thread = w["rug"]
        y, x = np.mgrid[0:32, 0:16]
        f.lay(x < 1, BLACK, .5)
        f.lay(x == 1, thread)
        f.lay(x == 2, line)
        f.lay(x == 3, mix(line, BLACK, .45))
        f.lay(x == 12, mix(line, BLACK, .2))
        mark = ("..#...#..", ".#.....#.", ".##...##.", "..#####..", "...###...", "...#.#...", "....#....")
        for oy in (0, 16):
            for j, row in enumerate(mark):
                for i, ch in enumerate(row):
                    if ch == "#":
                        f.rgb[oy + i + 3, 11 - j] = mix(line, thread, .3 if j < 3 else .05)
        for yy in range(0, 32, 16):
            f.rgb[yy, 7:9] = f.rgb[(yy + 15) % 32, 7:9] = mix(line, thread, .5)
        p = f.image()
        turn = {"L": 0, "D": 1, "R": 2, "U": 3}[side]
        return np.rot90(p, turn).copy()
    return paint


def s_horned(p):
    """Oryx's own mark, off his banner: a horned helm."""
    for s in (-1, 1):
        p.line([(s * .34, -.18), (s * .72, -.3), (s * .84, -.62), (s * .6, -.9)], .15)
    p.poly([(-.46, -.34), (.46, -.34), (.4, .3), (.16, .86), (-.16, .86), (-.4, .3)])
    for s in (-1, 1):
        p.poly([(s * .34, -.02), (s * .08, .14), (s * .34, .22)], 0)
    p.line([(0, .3), (0, .86)], .06, 0)


def emblem(w):
    """The nine squares of it in one picture."""
    f = cloth(w, 3, 3)
    _, line, thread = w["rug"]
    y, x = np.mgrid[0:48, 0:48]
    d = np.hypot(x - 23.5, y - 23.5)
    f.lay(d < 21, mix(w["rug"][0], BLACK, .4), .6)
    for r0, r1, q in ((19, 21.5, line), (20.4, 21.5, thread), (16.5, 17.4, mix(line, BLACK, .2))):
        f.lay((d > r0) & (d < r1), q)
    m = np.zeros((48, 48), bool)
    m[11:38, 11:38] = sign(27, s_horned)[:27, :27]
    f.lay(roll(m, 1, 1) & ~m, BLACK, .45)
    f.lay(m, line)
    f.lay(m & ~roll(m, 1, 1), thread)
    return f.image()


def emblem_part(w, k):
    j, i = (k - 1) // 3, (k - 1) % 3
    return lambda: emblem(w)[j * 16:j * 16 + 16, i * 16:i * 16 + 16].copy()


FLOORS = {}
for _o, _w in WORLDS.items():
    FLOORS[_o + " Normal Tile"] = slabs(_w)
    _s = studs(_w)
    for _k in range(16):
        FLOORS["%s SDF %d B" % (_o, _k)] = _s
    FLOORS[_o + " Sanctuary Rug Base"] = base(_w)
    for _k in "LRUD":
        FLOORS["%s Sanctuary Rug D Edge %s" % (_o, _k)] = border(_w, _k)
    for _k in range(1, 10):
        FLOORS["%s Sanctuary Rug D Emblem %d" % (_o, _k)] = emblem_part(_w, _k)

# -- what lies round the Inferno

ABYSS = [c(v) for v in ("#140202", "#280604", "#410c05", "#671806", "#8c2a0a", "#b04412", "#d87024")]
LAVA = [c(v) for v in ("#5c0e04", "#901c06", "#c43808", "#e85c10", "#f88420", "#ffb040", "#ffdc78")]
ROCK = [c(v) for v in ("#0a0404", "#160807", "#230d0b", "#33130f", "#4a1d16", "#8c2a10", "#d85a18")]
FLOORS["O4 Molten Abyss"] = lambda: molten(8, 8, 751, ABYSS)
FLOORS["O4 Lava"] = lambda: molten(4, 4, 757, LAVA)

# -- the island of the Elysium


def sand(colours, seed, shells=0, stars=0):
    def paint():
        f = dunes(8, 8, colours, seed, 2, 1.2)
        f.rough(.0)
        if shells:
            k = {"a": c("#fbe8e2"), "b": c("#d8a898"), "d": c("#b88878")}
            f.scatter([([".ab.", "abab", ".dd."], k), (["ab", "bd"], k), (["a.", "bb", "d."], k)], shells, 1, 26)
        if stars:
            k = {"a": c("#fff4c4"), "b": c("#ffe08c")}
            f.scatter([([".a.", "aba", ".a."], k), (["a"], k), (["b"], k)], stars, 2, 12)
        return f.image()
    return paint


def lawn():
    f = grass(8, 8, tri("#4c8c48", "#1f4c30", "#86bc60"), 791, 4, .8)
    flowers(f, [c("#f4f0ff"), c("#f0d070"), c("#b8a0f0")], 16, 3)
    return f.image()


def paving(colours, seed, gold=None):
    """The Pyramid's and the Oasis's sandstone."""
    def paint():
        f = Floor(8, 8, colours, seed)
        f.flags(16, .9)
        f.rough(.5)
        f.cracks(3, 2, 16)
        f.bake()
        return f.image()
    return paint


FLOORS.update({
    "Elysian Ocean": lambda: water(8, 8, 771, c("#0e3a74"), c("#1c62a8"), c("#5ca4dc")),
    "Elysian Reef": lambda: water(8, 8, 773, c("#1a6aa4"), c("#2e94c8"), c("#84d4ec")),
    "Elysian Shallows": lambda: water(8, 8, 775, c("#3aa0bc"), c("#66c8d8"), c("#c8f4f4")),
    "Elysian Wet Sand": sand(tri("#b89a6c", "#8e7448", "#d0b688"), 777),
    "Elysian Sand": sand(tri("#dcc698", "#b89c68", "#f0e2bc"), 779, shells=8),
    "Elysian Gilded Sand": sand(tri("#d8ae58", "#a47c30", "#f0d48c"), 781, stars=14),
    "Elysian Lava": lambda: molten(8, 8, 783, LAVA),
    "Elysian Grass": lawn,
})

SLOW = '<TopAnimate dx="%s" dy="%s">Flow</TopAnimate>'
OVER = {
    "O4 Molten Abyss": (lambda: crust(8, 8, 751, ROCK, .62), SLOW % (.11, .06)),
    "Elysian Ocean": (lambda: glints(8, 8, 785, c("#8cc8f0"), 16, .42), SLOW % (.12, .09)),
    "Elysian Reef": (lambda: glints(8, 8, 786, c("#b4ecf8"), 16, .5), SLOW % (.12, .09)),
    "Elysian Shallows": (lambda: glints(8, 8, 787, c("#f0ffff"), 16, .55), SLOW % (.12, .09)),
    "Elysian Lava": (lambda: crust(8, 8, 783, ROCK, .34), SLOW % (.14, .08)),
}


# brought down further, or up again: beyond the walls, and what must be seen at once
LEVEL = {"O4 Molten Abyss": .72, "O4 Lava": 1.42}
LEVEL.update({"O4 SDF %d B" % k: .84 for k in range(16)})


def quiet(name, p):
    """As tools/elder/tiles.py `painted`: a floor's edges and strongest colours brought down, and what moves over
    one thinner."""
    p = p.copy()
    if (p[..., 3] < 255).any():
        p[..., 3] = (p[..., 3] * .6).round()
        return p
    p[..., :3] = (dimmed(calm(p[..., :3], .3 if p.shape[0] < 64 else .4)) * LEVEL.get(name, 1)).round().clip(0, 255)
    return p


def preview(path, per=4):
    names = [n for n in FLOORS if "SDF" not in n or n.endswith("SDF 0 B")]
    names = [n for n in names if "Emblem" not in n]
    sheet = Image.new("RGB", (per * 136, -(-len(names) // per) * 136), (20, 20, 28))
    for k, n in enumerate(names):
        p = Image.fromarray(quiet(n, FLOORS[n]()))
        if n in OVER:
            p.alpha_composite(Image.fromarray(quiet(n, OVER[n][0]())))
        for x in range(0, 128, p.width):
            for y in range(0, 128, p.height):
                sheet.paste(p.convert("RGB"), (k % per * 136 + x, k // per * 136 + y))
    sheet.resize((sheet.width * 2, sheet.height * 2), 0).save(path)
