"""The Ice Tomb's floors and walls (8x8) and the icons of the Court's treasures (tools/build_ice_tomb.py
puts them on its sheets). The rest of it is drawn with the Crucible's forge: the Frozen Court in
court.py, the Seal Keepers, monsters and relics in dead.py, the scenery in props.py, the shots in
shots.py."""
import math
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from black_between.bosses import R, sparkle  # noqa: E402
from black_between.small import put, C  # noqa: E402
from crucible.bosses import line, rect_mask, thick  # noqa: E402

# =================================================================================================
# palettes (dark .. light)

FROST = R("#3a8ab0", "#5ec4e8", "#a8f0ff", "#ffffff")


def _blank(c="#000000"):
    img = Image.new("RGBA", (8, 8), C(c) + (255,))
    return img


def _clear():
    return Image.new("RGBA", (8, 8), (0, 0, 0, 0))


def _blob(img, rnd, colour, n, size=(1, 2), avoid=()):
    """A few soft specks: n patches of 1 or 2 pixels, kept off the squares in avoid."""
    for _ in range(n):
        x, y = rnd.randrange(8), rnd.randrange(8)
        if (x, y) in avoid:
            continue
        put(img, x, y, colour)
        if rnd.randint(*size) == 2:
            nx, ny = (x + 1, y) if rnd.random() < 0.5 else (x, y + 1)
            if (nx, ny) not in avoid:
                put(img, nx, ny, colour)


def _crack(img, rnd, colour, length, start=None, glow=None):
    """A hairline crack wandering across the square; with glow, a fainter halo beside it."""
    x, y = start if start else (rnd.randrange(8), rnd.randrange(8))
    dx, dy = rnd.choice(((1, 0), (0, 1), (1, 1), (1, -1)))
    for _ in range(length):
        if glow:
            put(img, x + dy, y - dx, glow)
        put(img, x, y, colour)
        if rnd.random() < 0.45:
            x += dx
            y += dy
        else:
            x += rnd.choice((dx, dy, 0)) or 1
            y += rnd.choice((dy, 0))
        if not (0 <= x < 8 and 0 <= y < 8):
            break


def slab(base, seam, light, dark, frost=None, cracked=None, vein=None):
    """One flagstone to a square: a darker seam along its right and lower edges, a lit upper-left
    corner, a face kept quiet (a few specks); frost creeping in from a corner on some, a crack in
    one."""
    def make(seed):
        rnd = random.Random(seed * 131 + 5)
        img = _blank(base)
        for i in range(8):
            put(img, 7, i, seam)
            put(img, i, 7, seam)
        put(img, 0, 0, light)
        put(img, 1, 0, light)
        put(img, 0, 1, light)
        put(img, 6, 6, dark)
        face = {(x, y) for x in range(7) for y in range(7)}
        _blob(img, rnd, light, 2, avoid={(x, y) for x in range(8) for y in range(8)} - face)
        _blob(img, rnd, dark, 2, avoid={(x, y) for x in range(8) for y in range(8)} - face)
        if frost and seed % 3 == 1:
            cx, cy = rnd.choice(((0, 0), (6, 0), (0, 6), (6, 6)))
            for x, y in ((cx, cy), (cx + (1 if cx == 0 else -1), cy), (cx, cy + (1 if cy == 0 else -1))):
                put(img, x, y, frost[0])
            put(img, cx, cy, frost[1])
        if cracked and seed == 3:
            _crack(img, rnd, cracked, 5, start=(1, rnd.randrange(2, 5)))
        if vein and seed % 2 == 1:
            # a vein through the stone, from one side to another
            x, y = 0, rnd.randrange(1, 6)
            while x < 7 and 0 <= y < 7:
                put(img, x, y, vein)
                x += 1
                y += rnd.choice((-1, 0, 0, 1))
        return img
    return make


def smooth(base, shades, specks=3, sparkle=None, cracks=None, deep=None):
    """Even ground (packed snow, clear ice, still water): a base with a few close shades in soft
    patches, a glint now and then, a fine crack in some, a darker hollow in others."""
    def make(seed):
        rnd = random.Random(seed * 977 + 13)
        img = _blank(base)
        if deep and seed % 2 == 0:
            cx, cy = rnd.randrange(2, 6), rnd.randrange(2, 6)
            for x in range(8):
                for y in range(8):
                    if (x - cx) ** 2 + (y - cy) ** 2 * 1.4 < 5:
                        put(img, x, y, deep)
        for c in shades:
            _blob(img, rnd, c, specks)
        if cracks and seed % 3 == 2:
            _crack(img, rnd, cracks, 6)
        if sparkle and seed % 3 == 1:
            x, y = rnd.randrange(1, 7), rnd.randrange(1, 7)
            put(img, x, y, sparkle[0])
            put(img, x - 1, y, sparkle[1])
            put(img, x, y + 1, sparkle[1])
        return img
    return make


def drift(base, shadow, light, sparkle="#ffffff"):
    """Snow: soft, its shadows pooled low in the square, a sparkle or two."""
    def make(seed):
        rnd = random.Random(seed * 211 + 3)
        img = _blank(base)
        sx = rnd.randrange(8)
        for x in range(8):
            h = 6 + round(math.sin((x - sx) * 0.7) * 1.2)
            for y in range(h, 8):
                put(img, x, y, shadow)
        _blob(img, rnd, light, 3)
        if seed % 2 == 0:
            put(img, rnd.randrange(8), rnd.randrange(6), sparkle)
        return img
    return make


def mosaic(a, b, grout, gold):
    """The old tomb's floor: small square tiles in two blues, a gold stud where four meet in some."""
    def make(seed):
        rnd = random.Random(seed * 7 + 1)
        img = _blank(a)
        for y in range(8):
            for x in range(8):
                if x % 4 == 3 or y % 4 == 3:
                    put(img, x, y, grout)
                elif (x // 4 + y // 4 + seed) % 2:
                    put(img, x, y, b)
        if seed % 2 == 0:
            put(img, 3, 3, gold)
        put(img, rnd.choice((0, 4)), rnd.choice((0, 4)), "#5a7aa4")
        return img
    return make


def runner(base, weave):
    """The deep blue runner: a quiet weave of rows; its gold border is its edge (RUNNER_EDGE)."""
    def make(seed):
        img = _blank(base)
        for y in range(8):
            for x in range(8):
                if (y + seed) % 4 == 0 and (x + y // 4) % 2 == 0:
                    put(img, x, y, weave)
        return img
    return make


def luminous(base, core, hem=None, streaks=2):
    """A floor that glows (the aurora's light, the Court's sigil): an even light with brighter
    streaks running up it, and a hem of another colour at its foot."""
    def make(seed):
        rnd = random.Random(seed * 53 + 9)
        img = _blank(base)
        for _ in range(streaks):
            x = rnd.randrange(8)
            top = rnd.randrange(0, 3)
            for y in range(top, top + rnd.randrange(3, 6)):
                put(img, x, y, core)
        if hem:
            for x in range(8):
                if rnd.random() < 0.6:
                    put(img, x, 7, hem)
        return img
    return make


def fissure(base, glow, core, halo):
    """A crack splitting the floor from side to side, light welling up out of it."""
    def make(seed):
        rnd = random.Random(seed * 17 + 4)
        img = _blank(base)
        horizontal = seed % 2 == 0
        p = rnd.randrange(2, 6)
        for i in range(8):
            q = max(1, min(6, p))
            x, y = (i, q) if horizontal else (q, i)
            hx, hy = (i, q - 1) if horizontal else (q - 1, i)
            put(img, hx, hy, halo)
            put(img, x, y, glow)
            if rnd.random() < 0.5:
                put(img, x, y, core)
            p += rnd.choice((-1, 0, 0, 1))
        return img
    return make


def open_drop(mist, glint):
    """A drop into the open: see-through, so the sky the tomb hangs in shows through it (and the
    glacier's cliffs, the client's islands.rs), a wisp of mist drifting across it."""
    def make(seed):
        rnd = random.Random(seed * 19 + 5)
        img = _clear()
        y = rnd.randrange(8)
        for x in range(rnd.randrange(0, 3), rnd.randrange(5, 8)):
            put(img, x, y, mist, 70)
            if rnd.random() < 0.5:
                put(img, x, y + 1, mist, 40)
        if seed % 3 == 0:
            put(img, rnd.randrange(8), rnd.randrange(8), glint, 90)
        return img
    return make


def starry(base, faint, bright):
    def make(seed):
        rnd = random.Random(seed * 3 + 77)
        img = _blank(base)
        _blob(img, rnd, faint, 3, size=(1, 1))
        if seed % 2 == 0:
            put(img, rnd.randrange(8), rnd.randrange(8), bright)
        return img
    return make


def facets(base, light, line, white):
    """Thick old ice in facets: lit planes, darker seams between them, a white glint."""
    def make(seed):
        rnd = random.Random(seed * 59 + 2)
        img = _blank(base)
        a = rnd.randrange(2, 6)
        for i in range(8):
            put(img, i, max(0, min(7, a + (i - 4) // 2)), line)
        for y in range(8):
            for x in range(8):
                if y < a + (x - 4) // 2 - 1 and (x + y) % 5 == 0:
                    put(img, x, y, light)
        put(img, rnd.randrange(8), rnd.randrange(8), white)
        return img
    return make


def outline(base, ring, inner=None):
    """A marked square: a bright frame round a calm middle (where something is about to fall)."""
    def make(seed):
        img = _blank(base)
        for i in range(8):
            for x, y in ((i, 0), (i, 7), (0, i), (7, i)):
                put(img, x, y, ring)
        if inner:
            for x, y in ((3, 3), (4, 4), (3 + seed % 2, 4 - seed % 2)):
                put(img, x, y, inner)
        return img
    return make


def boulders(base, shadow, light):
    """Snow tumbling: rounded clumps, each lit on top and shadowed below."""
    def make(seed):
        rnd = random.Random(seed * 41 + 8)
        img = _blank(base)
        for _ in range(2):
            cx, cy = rnd.randrange(1, 7), rnd.randrange(1, 7)
            for x in range(cx - 1, cx + 2):
                put(img, x, cy + 1, shadow)
            put(img, cx, cy - 1, light)
            put(img, cx - 1, cy, light)
        return img
    return make


def gale(base, streak, shadow):
    """Wind-driven snow: short streaks racing across (the tile flows, Animate)."""
    def make(seed):
        rnd = random.Random(seed * 23 + 6)
        img = _blank(base)
        for _ in range(3):
            x, y = rnd.randrange(8), rnd.randrange(8)
            for i in range(3):
                put(img, x + i, y, streak)
            put(img, x + 3, y, shadow)
        return img
    return make


def ripple(base, ripples, glint):
    """Black water: short ripples lying across it, a glint (the tile flows, Animate)."""
    def make(seed):
        rnd = random.Random(seed * 13 + 1)
        img = _blank(base)
        for c in ripples:
            for _ in range(2):
                x, y = rnd.randrange(7), rnd.randrange(8)
                put(img, x, y, c)
                put(img, x + 1, y, c)
        if seed % 2 == 0:
            put(img, rnd.randrange(8), rnd.randrange(8), glint)
        return img
    return make


def crazed(base, deep, crack, shadow):
    """Ice breaking: two or three bold cracks running across it from edge to edge, white where
    they open, the dark water showing along them."""
    def make(seed):
        rnd = random.Random(seed * 71 + 3)
        img = _blank(base)
        for k in range(2 + seed % 2):
            horizontal = (k + seed) % 2 == 0
            p = rnd.randrange(1, 7)
            for i in range(8):
                x, y = (i, p) if horizontal else (p, i)
                sx, sy = (i, p + 1) if horizontal else (p + 1, i)
                put(img, sx, sy, deep)
                put(img, x, y, crack)
                if rnd.random() < 0.35:
                    p = max(1, min(6, p + rnd.choice((-1, 1))))
        put(img, rnd.randrange(8), rnd.randrange(8), shadow)
        return img
    return make


# name -> (art, variants)
TILES = {
    # the tomb's halls: blue flagstones, rime creeping in at their corners; a darker inlaid stone;
    # a runner of deep blue (trimmed in gold by its edge)
    "Ice Tomb Floor": (slab("#3e5a7c", "#2a3e5a", "#4e6c90", "#34506e", frost=("#9cc8e6", "#e2f4ff"), cracked="#2a3e5a"), 4),
    "Ice Tomb Inlay": (slab("#2c405e", "#1e2c44", "#3a5276", "#24364e", frost=("#6a9cc8", "#a8d4f0")), 3),
    "Rime Runner": (runner("#24327a", "#2c3c8a"), 2),
    "Snowdrift": (drift("#dce8f4", "#c2d4e8", "#eef4fb"), 4),
    # the Frozen Court: polished white marble, a darker rim at its walls, the snowflake laid in it
    # glowing (outlined by its edge)
    "Court Marble": (slab("#c8d6e8", "#a8bad2", "#e2ecf8", "#bccbe0", vein="#a2b8d6"), 6),
    "Court Rim": (slab("#3c5478", "#283c5a", "#4e6a92", "#344a6a", frost=("#8cb8dc", "#d8b860")), 3),
    "Court Sigil": (luminous("#7ad8f0", "#d4f8ff", streaks=2), 3),
    # the frozen lake: clear thin ice over black water, dark where it's deep, a hairline crack
    # here and there. It cracks under whoever stands on it (ThinIce in BehaviorDb.IceTomb.cs),
    # and breaks; it is slippery (SlideAmount)
    "Lake Ice": (smooth("#5e9ccc", ["#66a4d2", "#5896c6"], specks=1, sparkle=("#ffffff", "#9fd2f0"), cracks="#90c8ec", deep="#4c88ba"), 6),
    "Cracking Ice": (crazed("#6aa8d6", "#123a60", "#f2fbff", "#4a84b6"), 3),
    # freezing water: walkable, slow, and it burns with cold (a rim of ice round it: its edge)
    "Frigid Water": (ripple("#0c2846", ["#163a60", "#1e4a74"], "#6ab4e0"), 4),
    # where something is coming (any of the fights): a frame of frost round each square, harmless
    "Rime Warning": (outline("#4e80ae", "#bfe8ff", inner="#8cc8ea"), 2),
    # the Court's phases: each walkable, each burning with cold. All deep or saturated, so none
    # fades into the hall's pale marble or its cyan sigil
    "Avalanche": (boulders("#4a38a8", "#22185c", "#ffffff"), 3),
    "Aurora Light": (luminous("#3cd8a2", "#b4fce0", hem="#8a6ae8", streaks=3), 3),
    "Blizzard": (gale("#1c52c0", "#ffffff", "#0c2a6e"), 3),
    "Frost Fissure": (fissure("#0e2038", "#5ad4ff", "#e0faff", "#1e4a72"), 4),
    "Frozen Scar": (fissure("#34567c", "#5a86b0", "#7aa6cc", "#3c5f86"), 2),
    "Polar Dark": (starry("#120e28", "#2e2458", "#9c86f0"), 3),
    "Permafrost": (facets("#0a7488", "#38d0e0", "#043c50", "#ffffff"), 3),
    # the floe the Shattered Lake leaves, and its rim
    "Ice Floe": (smooth("#cfe6f6", ["#bcdcf0", "#ddf0fb"], specks=3, sparkle=("#ffffff", "#e8f6ff")), 3),
    "Ice Floe Rim": (smooth("#f2faff", ["#dceefa"], specks=2), 2),
    # under the walls: the glacier's ice, which shows where a wall stands at the edge of the drop
    "Ice Tomb Wall Floor": (facets("#2c5e8c", "#4a86b8", "#1e4670", "#9cd4f4"), 2),
    # the glacier caves: packed blue snow and ice; the old tomb's mosaic in its finer rooms; the
    # ossuary's slate strewn with bone
    "Glacier Floor": (smooth("#4a78a2", ["#5486ae", "#42709a"], specks=3, sparkle=("#cfeaff", "#7aaad2"), deep="#44709a"), 6),
    "Tomb Mosaic": (mosaic("#2e4870", "#38557e", "#1e3050", "#d4ac4c"), 4),
    "Bone Floor": (slab("#4c505c", "#363a46", "#5c606c", "#42464f", frost=("#d8d4c8", "#f0ece0")), 4),
    # the chasms: a drop into the dark, mist far below; and the bridges of ice that freeze across
    # them as someone comes near (IceBridge in BehaviorDb.IceTomb.cs), rimmed by their edge
    "Tomb Abyss": (open_drop("#9cc4e6", "#ffffff"), 4),
    "Ice Bridge": (facets("#86c2e8", "#b4e0f8", "#6aa8d6", "#ffffff"), 3),
    "Ice Bridge Rim": (smooth("#d6eefb", ["#b8dcf2", "#eaf8ff"], specks=2), 2),
    # never laid: what the client hangs under the tomb's edges into the polar night round it
    # (islands::ICE): the glacier's blue ice streaked with light, under a band of snow
    "Ice Tomb Underside Rock": (facets("#2c5e8c", "#4a86b8", "#1e4670", "#9cd4f4"), 4),
    "Ice Tomb Underside Rim": (drift("#cddcec", "#9cb6d2", "#e6eff8"), 3),
}

# edges (ground.rs `edged`): name -> (edge facing west, corner at the upper left, inner corner or
# None, same-type mode). Drawn where the ground meets another (same-type mode) or nothing.


def _edge(cols, corner_cols=None):
    e = _clear()
    for i, c in enumerate(cols):
        for y in range(8):
            put(e, i, y, c)
    k = _clear()
    for i, c in enumerate(corner_cols or cols[:1]):
        put(k, i, 0, c)
        put(k, 0, i, c)
    return e, k


EDGES = {
    # gold trim along the runner
    "Rime Runner": _edge(["#1a2250", "#d8b050"]) + (None, True),
    # the snowflake's frost-blue outline and inner glow
    "Court Sigil": _edge(["#2a78b8", "#4aaedc"]) + (None, True),
    # a lip of ice round open water
    "Frigid Water": _edge(["#dcf4ff", "#7ab8e0"]) + (None, True),
}


def tiles():
    return {name: [fn(i) for i in range(n)] for name, (fn, n) in TILES.items()}


# =================================================================================================
# walls (8x8): blocks of old stone under ice, icicles hanging off their brows; the glacier's own
# walls of clear blue ice; snow on top

def wall_face(seed, sconce=False, frame=0):
    rnd = random.Random(seed * 101 + 3)
    img = _blank("#24395a")
    for y in range(8):
        for x in range(8):
            row = (y - 2) // 3
            off = 2 if row % 2 else 0
            if y >= 2 and ((y - 2) % 3 == 2 or (x + off) % 4 == 3):
                put(img, x, y, "#172840")
            elif y >= 2 and ((x + off) % 4 == 0 or (y - 2) % 3 == 0):
                put(img, x, y, "#2e4870")
    # the brow: snow on the lip, icicles below it
    for x in range(8):
        put(img, x, 0, "#e2f0fa")
        put(img, x, 1, "#8cbede" if x % 3 else "#bfe4f8")
    for x in (rnd.randrange(0, 3), rnd.randrange(4, 8)):
        put(img, x, 2, "#9cd0f0")
        if rnd.random() < 0.6:
            put(img, x, 3, "#6aaad6")
    if sconce:
        # a sconce of blue flame
        put(img, 3, 7, "#5c7494"); put(img, 4, 7, "#5c7494"); put(img, 3, 6, "#34465e"); put(img, 4, 6, "#34465e")
        f = frame % 2
        put(img, 3, 5, FROST[1 + f]); put(img, 4, 5, FROST[2 - f]); put(img, 3 + f, 4, FROST[3]); put(img, 4 - f, 3, FROST[2])
    return img


def glacier_face(seed):
    """A wall of the glacier caves: clear blue ice, deepening downwards, light caught in it in
    tall streaks, snow along its brow."""
    rnd = random.Random(seed * 53 + 17)
    img = _blank("#2e6696")
    for y in range(8):
        for x in range(8):
            put(img, x, y, "#3a78aa" if y < 3 else ("#2e6696" if y < 6 else "#245682"))
    for _ in range(2):
        x = rnd.randrange(8)
        top = rnd.randrange(1, 3)
        for y in range(top, top + rnd.randrange(3, 6)):
            put(img, x, y, "#7ab8e2")
        put(img, x, top, "#c8ecff")
    put(img, rnd.randrange(8), rnd.randrange(4, 8), "#1c4670")
    for x in range(8):
        put(img, x, 0, "#e6f2fb")
    return img


def wall_top(seed):
    rnd = random.Random(seed * 37 + 11)
    img = _blank("#d2e0ee")
    _blob(img, rnd, "#c0d2e6", 4)
    _blob(img, rnd, "#e6f0f9", 3)
    if seed % 2 == 0:
        put(img, rnd.randrange(8), rnd.randrange(8), "#ffffff")
    return img


# =================================================================================================
# items

# The Platinum Sword (the Court's treasure; its XML is DoomedRealms.xml's): laid out as the tiered
# swords are (lofiObj5new's Sword of Acclaim: the point at the lower left, a crossguard across the
# blade and the grip up to the right), in the tomb's colours. A platinum blade lit along its upper
# edge, rime over the point, a guard of the Court's teal with a frost gem at its heart, a grip of
# its dark steel and a frost pommel.
PLATINUM_SWORD = [
    "......gp",
    "..tl.gbg",
    "....lbg.",
    "...wcl..",
    "..wsd.l.",
    ".wsd..t.",
    "fsd.....",
    "ft......",
]
PLATINUM_SWORD_COLOURS = {
    "w": "#ffffff", "s": "#c4d2e6", "d": "#6e84aa",    # the blade: edge, flat, back
    "f": "#a8f0ff",                                      # rime on the point
    "t": "#0f7699", "l": "#5ec4e8", "c": "#00e5e5",     # the guard: ends, arms, gem
    "g": "#1c2636", "b": "#5c7494", "p": "#aaffff",     # the grip, its wrap, the pommel
}


def platinum_sword():
    img = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    for y, row in enumerate(PLATINUM_SWORD):
        for x, ch in enumerate(row):
            if ch != ".":
                h = PLATINUM_SWORD_COLOURS[ch]
                img.putpixel((x, y), (int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16), 255))
    return img


# =================================================================================================
# the tall walls' lower faces (<WallBase>, 8x8): under the frosted brow (wall_face, glacier_face),
# the same blocks and ice going down, darker towards the floor, with no snow on them

def wall_base(seed):
    rnd = random.Random(seed * 211 + 5)
    img = _blank("#1f3352")
    for y in range(8):
        for x in range(8):
            off = 2 if (y // 3) % 2 else 0
            if y % 3 == 2 or (x + off) % 4 == 3:
                put(img, x, y, "#132238")
            elif (x + off) % 4 == 0 or y % 3 == 0:
                put(img, x, y, "#2a4268")
    # frost caught in a seam now and then
    if rnd.random() < 0.6:
        put(img, rnd.randrange(8), rnd.choice((2, 5)), "#5c8cb8")
    return img


def glacier_base(seed):
    rnd = random.Random(seed * 59 + 23)
    img = _blank("#25557f")
    for y in range(8):
        for x in range(8):
            put(img, x, y, "#2a5f8e" if y < 4 else "#214c74")
    x = rnd.randrange(8)
    for y in range(0, 8):
        if rnd.random() < 0.75:
            put(img, x, y, "#5a98c8")
    put(img, rnd.randrange(8), rnd.randrange(8), "#183c60")
    return img


# =================================================================================================
# the Court's white-bag treasures (16x16, as the King's scepters and the Sharklord's spells are)

def _hex(img, x, y, h, a=255):
    put(img, x, y, h, a)


def edict_scepter():
    """The Edict of the Frozen Court, the King's: laid out as his scepters (the head up to the
    right, the shaft down to the left), a shaft of pale rime, a teal collar, an orb of the Court's
    ice crowned with three icicle points and a frost gem burning in it."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    # the shaft, lit along its upper edge
    for i in range(8):
        x, y = 9 - i, 8 + i
        _hex(img, x, y, "#9ab4d4")
        _hex(img, x + 1, y, "#dcf6ff" if i % 3 else "#ffffff")
        _hex(img, x, y + 1, "#34465e")
    _hex(img, 1, 15, "#5ec4e8"); _hex(img, 1, 14, "#a8f0ff")   # a frost ferrule
    # the collar
    for (x, y) in ((9, 7), (10, 7), (10, 8), (8, 8)):
        _hex(img, x, y, "#0f7699")
    _hex(img, 9, 8, "#5ec4e8")
    # the orb
    cx, cy, r = 11.5, 4.6, 3.0
    for y in range(1, 9):
        for x in range(7, 16):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if d <= r:
                _hex(img, x, y, "#5ec4e8" if d < r - 0.9 else "#2c6a9a")
    _hex(img, 10, 3, "#ffffff"); _hex(img, 11, 3, "#dcf6ff")    # its shine
    _hex(img, 12, 5, "#00e5e5"); _hex(img, 11, 5, "#aaffff"); _hex(img, 12, 4, "#aaffff")  # the gem
    # three icicle points crowning it
    for (x, y) in ((11, 0), (11, 1), (8, 1), (14, 1)):
        _hex(img, x, y, "#ffffff")
    _hex(img, 9, 2, "#dcf6ff"); _hex(img, 13, 2, "#dcf6ff")
    # frost sparkling off it
    for (x, y, h) in ((3, 4, "#a8f0ff"), (2, 4, "#5ec4e8"), (4, 4, "#5ec4e8"), (3, 3, "#5ec4e8"), (3, 5, "#5ec4e8"),
                      (15, 9, "#a8f0ff"), (6, 1, "#5ec4e8")):
        _hex(img, x, y, h)
    return img


def rimejaw():
    """Rimejaw, the Sharklord's: a shark's jaws as his spells show them, gaping out of a hole in
    the ice: a rim of frosted ice round them, white teeth top and bottom, the black water of the
    deep inside with a frost glint, icicles hanging from the rim."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    cx, cy = 7.5, 7.5
    for y in range(16):
        for x in range(16):
            dx, dy = (x + 0.5 - cx) / 7.2, (y + 0.5 - cy) / 6.2
            d = math.hypot(dx, dy)
            if d > 1.0:
                continue
            if d > 0.78:
                h = "#e2f0fa" if dy < 0 else ("#8cbede" if d > 0.9 else "#bfe4f8")
            elif d > 0.66:
                h = "#4a80ae"
            else:
                h = "#0e2440" if abs(dy) > 0.25 else "#1a3a5e"
            _hex(img, x, y, h)
    # the teeth: a row along the top of the mouth, one along the bottom
    for x in range(3, 13, 2):
        _hex(img, x, 4, "#ffffff"); _hex(img, x + 1, 4, "#c8ecff"); _hex(img, x, 5, "#ffffff")
        _hex(img, x + 1, 11, "#ffffff"); _hex(img, x, 11, "#c8ecff"); _hex(img, x + 1, 10, "#ffffff")
    # the glint of the deep
    _hex(img, 7, 7, "#40e0ff"); _hex(img, 8, 8, "#40e0ff"); _hex(img, 8, 7, "#aaffff")
    # icicles off the rim
    for (x, n) in ((4, 2), (8, 3), (11, 2)):
        for k in range(n):
            if 14 + k < 16:
                _hex(img, x, 14 + k, "#a8f0ff" if k else "#dcf6ff")
    _hex(img, 1, 2, "#a8f0ff"); _hex(img, 14, 1, "#ffffff")
    return img
