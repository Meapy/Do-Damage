"""The Elder Ice Tomb's own floors and walls, 16 by 16 a square, drawn with what the other Elder dungeons'
are (tools/elder/drawn/ground.py and walls.py) and as quiet as theirs (tools/elder/tiles.py `painted`).

FLOORS: a floor's name -> its picture, many squares wide, laid by position (`<Mosaic run>`). `walls()`: a
wall's name -> its sides, its tops and, a storey down, its base. tools/build_elder_ice_tomb.py puts them on
ElderIceTomb16x16.png. The abyss and what's shared with the regular tomb keep their 8x8 ones."""
import math

import numpy as np
from PIL import Image

from elder.drawn import walls as kit
from elder.drawn.ground import WHITE, Floor, c, calm, ice, mix, roll, sign, snow, water
from elder.tiles import painted

BIG = ((3, 2), (2, 3), (2, 2), (4, 2), (2, 1), (3, 1), (1, 2))
STONE = (c("#33486a"), c("#0e1628"), c("#57749c"))
INLAY = (c("#223456"), c("#080e20"), c("#40608e"))
SLATE = (c("#333a48"), c("#10131c"), c("#586274"))
RIM = (c("#42597e"), c("#16203a"), c("#6c88b0"))
PALE = (c("#b4c4dc"), c("#7c90b4"), c("#d8e6f4"))
RIME = (c("#4c709c"), c("#2a4468"), c("#80aacc"))
SNOW = (c("#b4c6de"), c("#7c92b4"), c("#e0ecf8"))
FROST = c("#7cb8e0")


def s_flake(p):
    for k in range(6):
        a = k * math.pi / 3
        at = lambda r, turn=0.0: (r * math.cos(a + turn), r * math.sin(a + turn))
        p.line([(0, 0), at(.94)], .1)
        for r in (.42, .68):
            for d in (-1, 1):
                x, y = at(r)
                p.line([(x, y), (x + .26 * math.cos(a + d * .9), y + .26 * math.sin(a + d * .9))], .08)
    p.disc(0, 0, .2)
    p.disc(0, 0, .09, 0)


def _halls():
    """The tomb's halls: old slabs under a skin of frost, the Court's snowflake worn into two of them."""
    f = Floor(8, 8, STONE, 601)
    f.ashlar(BIG, [(2, 2, 4, 4), (11, 10, 3, 3)])
    f.rough(.5)
    f.carve(sign(26, s_flake), 19, 19, 1.4)
    f.carve(sign(18, s_flake), 91, 83, 1.4)
    f.cracks(4, 2, 18)
    f.bake()
    f.grow(RIME, .08, 1, .22)
    return f.image()


def _inlay():
    f = Floor(8, 8, INLAY, 607)
    f.flags(16, .8)
    f.rough(.4)
    for y in range(4):
        for x in range(4):
            if (x + y) % 2:
                f.carve(sign(12, s_flake), x * 32 + 2, y * 32 + 2, 1.3)
    f.bake()
    f.grow(RIME, .05, 2, .2)
    return f.image()


def _runner():
    """A runner of deep blue, a diamond woven into it every other square."""
    f = Floor(2, 2, (c("#16225a"), c("#0a1030"), c("#2c3e88")), 611)
    y, x = np.mgrid[0:32, 0:32]
    f.L = 3 + ((x + y) % 2 - .5) * .7 + (y % 4 == 0) * -.4
    d = abs(x - 15.5) + abs(y - 15.5)
    f.L[(d > 9) & (d < 11.5)] += 1.5
    f.L[d < 3] += 1.3
    return f.bake().image()


def _marble():
    """The Court's pale marble, blue in its veins."""
    f = Floor(8, 8, PALE, 613)
    f.ashlar(((3, 3), (2, 2), (4, 3), (3, 2), (2, 3)), tone=.6)
    f.rough(.3, 32, .003)
    f.bake()
    q = Floor(8, 8, PALE, 614)
    v = q.cracks(16, 1, 34, .1)
    f.lay(v & ~f.joint, c("#7c9cc8"), .5)
    f.lay(roll(v, 1, 1) & ~v & ~f.joint, WHITE, .25)
    return f.image()


def _rim():
    f = Floor(8, 8, RIM, 617)
    f.flags(16, .9)
    f.rough(.5)
    f.bake()
    f.grow(RIME, .07, 1, .24)
    return f.image()


def _sigil():
    """The great snowflake in the Court's floor: ice with a light under it."""
    f = Floor(4, 4, (c("#5cb8e0"), c("#2c78b0"), c("#a8ecff")), 619)
    f.rough(1.0, 32, 0)
    f.bake()
    v = Floor(4, 4, STONE, 620).cracks(9, 1, 14, .15)
    f.lay(v, c("#e0faff"), .5)
    return f.image()


def _lake():
    return ice(8, 8, c("#173c66"), c("#5088b8"), c("#b4dcf4"), 623).image()


def _cracking():
    """The same ice, every square of it a star of white cracks with black water in them."""
    f = Floor(4, 4, (c("#5c96c4"), c("#1c4a78"), c("#c0e8fc")), 629)
    f.rough(.6)
    m = f.cracked()
    f.bake()
    f.lay(roll(m, 1, 1), c("#e8f8ff"), .85)
    f.lay(m, c("#06182c"), .9)
    return f.image()


def _under():
    """What the walls stand on, and the glacier's own ice."""
    return ice(8, 8, c("#0e2c54"), c("#2c64a0"), c("#74b0e0"), 631).image()


def _cave():
    """Packed blue snow, blown thin over the ice."""
    f = snow(8, 8, (c("#35598a"), c("#1a3258"), c("#5c88b8")), 637)
    f.grow(RIME, .05, 3, 0, leaf=False)
    return f.image()


def _mosaic():
    """Small tiles in rings about a star, a line of old gold round each."""
    f = Floor(4, 4, (c("#35507a"), c("#14203c"), c("#5878a6")), 641)
    f.flags(8, 1.0)
    y, x = np.mgrid[0:64, 0:64]
    d = np.maximum(abs(x % 32 - 15.5), abs(y % 32 - 15.5))
    f.L[d < 8] -= .7
    f.rough(.3)
    f.bake()
    f.lay((d > 12) & (d < 13), c("#8c7034"), .75)
    s = sign(16, s_flake)
    for oy in (8, 40):
        for ox in (8, 40):
            m = np.zeros((64, 64), bool)
            m[oy:oy + 16, ox:ox + 16] = s
            f.lay(m, c("#7ca4cc"), .5)
    return f.image()


_BONE = {"a": c("#b8b4a4"), "b": c("#7c7a74"), "k": c("#20232c")}
BONES = [(["ab..ab", "bbaabb", "ab..ab"], _BONE), ([".aa.", "akka", "abba", ".bb."], _BONE), (["a.a", "bab", ".b."], _BONE), (["aab", "k.k"], _BONE)]


def _bones():
    f = Floor(8, 8, SLATE, 643)
    f.ashlar(BIG)
    f.rough(.6)
    f.cracks(6, 2, 18)
    f.bake()
    f.grow(RIME, .05, 1, .2)
    f.scatter(BONES, 13, 3, 24)
    return f.image()


def _bridge():
    f = ice(4, 4, c("#3c74a8"), c("#84c0e8"), c("#e0f6ff"), 647)
    return f.image()


FLOORS = {
    "Ice Tomb Floor": _halls, "Ice Tomb Inlay": _inlay, "Rime Runner": _runner, "Court Marble": _marble, "Court Rim": _rim,
    "Snowdrift": lambda: snow(8, 8, SNOW, 653).image(), "Court Sigil": _sigil, "Lake Ice": _lake, "Cracking Ice": _cracking,
    "Frigid Water": lambda: water(8, 8, 659, c("#04101f"), c("#0c2a4c"), c("#3c78ac")), "Ice Tomb Wall Floor": _under,
    "Glacier Floor": _cave, "Tomb Mosaic": _mosaic, "Bone Floor": _bones, "Ice Bridge": _bridge,
    "Ice Bridge Rim": lambda: snow(4, 4, (c("#b0d4ec"), c("#7cacd0"), c("#e4f6ff")), 661).image(),
}


def floor(name):
    return painted(FLOORS[name])


# -- the walls

BLOCKS, GLACIER = kit.tri("#33507c", "#0c1630", "#6488b8"), kit.tri("#2f689c", "#0c2c54", "#7cbce8")
DRIFT = (c("#8ea6c6"), c("#6a84aa"), c("#b0c6e0"))
FLAMES = ((".c.", "cwb", "bwc", ".w."), ("..c", "bwc", "cwb", ".w."), ("c..", "bcw", "cwb", ".w."))
FLAME = {"b": c("#2c84dc"), "c": c("#64c8f8"), "w": c("#f0fcff"), "i": c("#46546c"), "I": c("#7488a4"), "k": (12, 16, 26)}


def icicles(s, seed, f):
    """The snow on the brow, and what hangs from it."""
    rng = np.random.default_rng(seed + 9)
    for x in range(16):
        s.put(x, 0, c("#dce8f4"))
        s.put(x, 1, c("#a0c0de"))
    x = int(rng.integers(0, 3))
    while x < 16:
        n = int(rng.integers(2, 7))
        for y in range(n):
            s.put(x, 2 + y, mix(c("#c4e6fa"), c("#4c88bc"), y / n))
            if y < n - 2 and x < 15:
                s.put(x + 1, 2 + y, c("#5c98c8"))
        x += int(rng.integers(3, 6))


def streaks(s, seed, f):
    """Light caught deep in the glacier's ice."""
    rng = np.random.default_rng(seed + 11)
    for _ in range(2):
        x, y = int(rng.integers(1, 14)), int(rng.integers(3, 7))
        for k in range(int(rng.integers(4, 8))):
            s.put(x + k // 3, y + k, FROST, .7 if k else .95)


def sconce(s, seed, f):
    for dx in range(-3, 4):
        for dy in range(-3, 4):
            if dx * dx + dy * dy < 13:
                s.put(7 + dx, 6 + dy, FLAME["b"], .16 if dx * dx + dy * dy > 5 else .3)
    s.art(6, 4, FLAMES[f % 3], FLAME)
    s.art(5, 8, ("IiiiI", ".iIi.", "..i..", "..k.."), FLAME)


def caps():
    """The walls' tops: snow lying on them, dimmer than the Court's marble, a soft hollow here and there."""
    big = snow(2, 2, DRIFT, 671)
    big.rgb = calm(np.minimum(big.rgb, DRIFT[2]), .55)
    p = big.image()
    return [p[y:y + 16, x:x + 16].copy() for y in (0, 16) for x in (0, 16)]


def walls():
    """name -> (its sides, one of them for each place; its tops; its base)."""
    out = {}
    for name, maker, colours, over, n in (("Ice Tomb Wall", kit.brick, BLOCKS, (icicles,), 4), ("Ice Tomb Sconce Wall", kit.brick, BLOCKS, (icicles, sconce), 1),
                                          ("Glacier Wall", kit.rock, GLACIER, (streaks, icicles), 4)):
        tops = caps()
        side = kit.made(maker, colours, tops, *over)
        base = kit.made(maker, colours, tops, *over[:1] if maker is kit.rock else ())
        out[name] = [side(5 + 7 * k)[0] for k in range(n)], [Image.fromarray(t) for t in tops], base(40)[0]
    return out


def edge(img):
    """One of the regular tomb's 8x8 edges, at this size."""
    return img.resize((16, 16), Image.NEAREST)


def preview(path):
    """All of them, to look at (tools/build_elder_ice_tomb.py --preview)."""
    sheet = Image.new("RGB", (4 * 200, 5 * 200), (20, 20, 28))
    for k, n in enumerate(FLOORS):
        p = Image.fromarray(floor(n)).convert("RGB")
        for x in range(0, 192, p.width):
            for y in range(0, 192, p.height):
                sheet.paste(p.crop((0, 0, min(p.width, 192 - x), min(p.height, 192 - y))), (k % 4 * 200 + x, k // 4 * 200 + y))
    x = 0
    for sides, tops, base in walls().values():
        for q in sides + tops[:2] + [base]:
            sheet.paste(q.convert("RGB").resize((32, 32), 0), (x % 800, 802 + x // 800 * 36))
            x += 36
    sheet.resize((1600, 2000), 0).save(path)
