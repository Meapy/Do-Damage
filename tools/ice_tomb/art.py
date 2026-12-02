"""The Ice Tomb's art (tools/build_ice_tomb.py puts it on its sheets): the tomb's floors and walls
(8x8), what stands in its rooms (16x16), its monsters (16x16), the three Seal Keepers (16x16,
drawn large), the Frozen Court's three (32x32), and the shots (8x8, pointing right).

- Kaldrun, the Rime Warden: a hulking knight in blue steel, horned and icicled, a glacier for a
  shield and a long frost blade; in his Permafrost the ice grows over him.
- Ysolde, the Aurora Oracle: a veiled priestess in white and violet, the aurora streaming up behind
  her like a mantle, a staff of ice with a star in it; in her Polar Night her robes go dark and the
  aurora burns violet.
- Hrimgar, the Frost Reaver: a berserker under a white wolf's pelt, a beard of icicles, two axes of
  blue ice; in the Shattering the cold glows through him.

The tomb's creatures, its Court and its shots are placed pixel by pixel in pixels.py, as the
game's own monsters are drawn. The floors, walls and scenery here are drawn as the Crucible's are
(tools/crucible/bosses.py, whose helpers these use): shapes shaded from the upper left,
hand-placed details, no outline of their own (the client draws it)."""
import math
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from black_between.bosses import Canvas, R, poly_mask, ell_mask, sparkle, orb, spectral  # noqa: E402
from black_between.small import put, C  # noqa: E402
from crucible.bosses import line, rect_mask, thick  # noqa: E402
from ice_tomb import pixels  # noqa: E402

# =================================================================================================
# palettes (dark .. light)

ICE = R("#2a5a82", "#4c8ab8", "#8cc8ea", "#dcf6ff")
ICE_DEEP = R("#0e2440", "#1a3a5e", "#2c5a86", "#4a80ae")
SNOW = R("#8ea4bc", "#bccce0", "#e2ecf6", "#ffffff")
STEEL = R("#1a2434", "#34465e", "#5c7494", "#9ab4d4")
STEEL_DARK = R("#0e141e", "#1c2636", "#2e3c52", "#46587a")
FROST = R("#3a8ab0", "#5ec4e8", "#a8f0ff", "#ffffff")
AURORA = R("#0e5a44", "#1aa070", "#4ae8a4", "#c4ffe4")
VIOLET = R("#2e1258", "#5a2a9a", "#9060d8", "#dcc4ff")
ROBE = R("#7a8aa8", "#b4c2da", "#e0e8f4", "#ffffff")
ROBE_DARK = R("#0c0a1e", "#1c1638", "#30265a", "#4a3c80")
PELT = R("#8c96a4", "#bcc6d2", "#e4eaf0", "#ffffff")
SKIN_COLD = R("#4a6a86", "#7a9cb8", "#aac8de", "#d8ecf8")
WRAP = R("#3e4c5c", "#6a7c8e", "#9cb0c2", "#d0e2ee")
BONE = R("#5a5a62", "#8a8a94", "#bcbcc6", "#eeeef4")
GOLD = R("#6a4a12", "#b08420", "#e8c048", "#fff2b0")
WOOD = R("#2a1c14", "#4a3422", "#6e5034", "#94744e")
STONE = R("#1e2838", "#2c3a50", "#40546e", "#5c7290")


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
# scenery (16x16)

def pillar(frame=0):
    """A pillar of the tomb: dark stone sheathed in ice, icicles hanging off its capital."""
    cv = Canvas(16, 16)
    cv.shade(rect_mask(4, 4, 11, 15), STONE, grad=lambda x, y: 2 if x < 7 else 1)
    cv.shade(poly_mask([(3.5, 15.5), (6, 6), (7, 15.5)]), ICE, rim=False)
    cv.shade(rect_mask(3, 2, 12, 4), STEEL)
    for x in (4, 6, 9, 11):
        line(cv, x, 5, x, 5 + (x * 3 + frame) % 3, FROST[2])
    cv.px(4, 1, SNOW[3]); cv.px(7, 1, SNOW[2]); cv.px(10, 1, SNOW[3])
    return cv.img


def brazier(frame=0):
    """A brazier of black iron burning with the tomb's cold blue fire."""
    cv = Canvas(16, 16)
    cv.shade(poly_mask([(4, 9), (12, 9), (10, 13), (6, 13)]), STEEL_DARK)
    line(cv, 6, 13, 5, 15, STEEL[1]); line(cv, 10, 13, 11, 15, STEEL[1]); line(cv, 8, 13, 8, 15, STEEL[1])
    cv.shade(rect_mask(3, 8, 12, 9), STEEL)
    for k in range(5):
        h = 3 + ((k * 3 + frame) % 4)
        line(cv, 4 + k * 2, 8, 4 + k * 2 + (frame + k) % 2 - 0.5, 8 - h, FROST[(k + frame) % 3 + 1])
    cv.px(8, 2 + frame % 2, "#ffffff")
    sparkle(cv, 6 + frame * 2 % 5, 1, FROST[2])
    return cv.img


def crystals(frame=0):
    """A cluster of ice crystals growing out of the floor (it doesn't block)."""
    cv = Canvas(16, 16)
    for (x0, top, w, ramp) in ((8, 3, 2.2, ICE), (5, 8, 1.6, FROST), (11, 7, 1.6, ICE), (3, 11, 1.2, FROST), (13, 11, 1.1, ICE)):
        cv.shade(poly_mask([(x0 - w, 15), (x0 + w, 15), (x0 + 0.5, top), (x0 - 0.5, top)]), ramp)
    sparkle(cv, 8, 3 + frame % 2, FROST[2])
    return cv.img


def urn(frame=0):
    """A burial urn, frozen to the floor."""
    cv = Canvas(16, 16)
    cv.shade(ell_mask(8, 11, 4.5, 4), WRAP)
    cv.shade(rect_mask(6, 4, 10, 7), WRAP)
    cv.shade(rect_mask(5, 3, 11, 4), GOLD)
    for x in range(4, 13):
        cv.px(x, 10, GOLD[2])
    for x in (5, 9, 11):
        line(cv, x, 14, x, 15, FROST[2])
    cv.px(6, 8, SNOW[3])
    return cv.img


def sarcophagus(stage=0):
    """A sarcophagus of the frozen dead, standing on end, a face carved in its ice. Stage 0 sealed,
    1 cracking (someone came near), 2 open (its dead walked out)."""
    cv = Canvas(16, 16)
    cv.shade(poly_mask([(4, 15.5), (12, 15.5), (13, 4), (11, 1), (5, 1), (3, 4)]), STONE)
    lid = poly_mask([(5, 14.5), (11, 14.5), (12, 4.5), (10.5, 2), (5.5, 2), (4, 4.5)])
    if stage < 2:
        cv.shade(lid, ICE, grad=lambda x, y: 2 if x < 7 else 1)
        # the face in the ice
        for (x, y) in ((6, 5), (9, 5)):
            cv.px(x, y, FROST[3] if stage else ICE_DEEP[1])
        line(cv, 7, 8, 8, 8, ICE_DEEP[1])
        for y in (10, 12):
            line(cv, 6, y, 9, y, ICE[0])
        if stage == 1:
            line(cv, 8, 2, 6, 7, "#ffffff"); line(cv, 6, 7, 9, 11, "#ffffff"); line(cv, 9, 11, 7, 14, FROST[2])
    else:
        cv.shade(lid, ROBE_DARK)
        for k in range(4):
            cv.px(5 + k * 2, 14 - k % 2, ICE[3])
        line(cv, 4, 15, 2, 12, ICE[2]); line(cv, 12, 15, 14, 13, ICE[2])
    return cv.img


def seal(stage=0, frame=0):
    """A Seal of Winter: a great crystal on a plinth, the frost of one of the Court bound in it.
    Stage 0 warded (its keeper lives: a ring of runes round it), 1 bare, 2 cracked."""
    cv = Canvas(16, 16)
    cv.shade(rect_mask(3, 13, 12, 15), STONE)
    cv.shade(rect_mask(4, 12, 11, 13), STEEL)
    m = poly_mask([(8, 0), (11.5, 5), (10, 12), (6, 12), (4.5, 5)])
    cv.shade(m, FROST if stage < 2 else ICE, grad=lambda x, y: 2 if x < 8 else 1)
    cv.px(7, 3, "#ffffff"); cv.px(7, 4, FROST[3])
    if stage == 0:
        for k in range(6):
            a = frame * 0.5 + k * math.pi / 3
            cv.px(8 + math.cos(a) * 6.5, 7 + math.sin(a) * 4, AURORA[2 + k % 2])
    if stage == 2:
        line(cv, 8, 1, 7, 6, "#ffffff"); line(cv, 7, 6, 10, 9, "#ffffff"); line(cv, 7, 6, 6, 11, ICE[0])
    return cv.img


def heart_of_winter(stage=0, frame=0):
    """The Heart of Winter in the Court's middle: a frozen star in a cage of ice. Each blow cracks it
    further (stages 0 to 5); broken, the Court wakes."""
    cv = Canvas(16, 16)
    pulse = (0, 1)[frame % 2]
    cv.shade(poly_mask([(8, 0), (14, 7), (8, 15), (2, 7)]), ICE, grad=lambda x, y: 2 if x < 8 else 1)
    orb(cv, 8, 7.5, 2.6 + pulse * 0.4, FROST, glow=FROST[3])
    for k in range(stage):
        a = k * 1.3 + 0.4
        x, y = 8, 7.5
        for _ in range(5):
            x += math.cos(a) * 1.1; y += math.sin(a) * 1.1
            a += 0.5 * (1 if k % 2 else -1)
            cv.px(x, y, "#ffffff")
    return cv.img


def rime_gate(frame=0):
    """A wall of old ice sealing the Court's door, the three seals' sigils in it."""
    cv = Canvas(16, 16)
    cv.shade(rect_mask(0, 0, 15, 15), ICE_DEEP, grad=lambda x, y: 2 if (x + y) % 7 < 3 else 1)
    for x in range(16):
        cv.px(x, 0, ICE[3]); cv.px(x, 15, ICE_DEEP[0])
    for k, c in enumerate((STEEL[3], AURORA[2], FROST[2])):
        orb(cv, 3 + k * 5, 7, 1.4, R("#0e2440", c and "#2c5a86", "#8cc8ea", "#ffffff"))
        cv.px(3 + k * 5, 7, c if not isinstance(c, str) else c)
    for k in range(3):
        cv.px(2 + ((frame + k * 5) % 13), 3 + k * 4, "#ffffff")
    return cv.img


def throne(who):
    """One of the Court's thrones, carved of ice: a tall back rising into three spires of crystal,
    its sitter's sigil glowing in it (the Warden's steel, the Oracle's aurora, the Reaver's frost),
    broad arms and a step of snow-dusted ice."""
    cv = Canvas(16, 16)
    c = {"warden": STEEL, "oracle": AURORA, "reaver": FROST}[who]
    # the back and its spires
    cv.shade(poly_mask([(3, 5), (4, 2), (5, 4), (7, 0), (8, 0), (10, 4), (11, 2), (12, 5), (12, 10), (3, 10)]), ICE)
    for x, y in ((4, 2), (7, 0), (8, 0), (11, 2)):
        cv.px(x, y, ICE[3])
    # the sigil
    cv.px(7, 4, c[3]); cv.px(8, 4, c[3]); cv.px(7, 5, c[2]); cv.px(8, 5, c[2]); cv.px(6, 5, c[1]); cv.px(9, 5, c[1])
    cv.px(7, 6, c[2]); cv.px(8, 6, c[1]); cv.px(7, 3, c[1]); cv.px(8, 3, c[2])
    # the seat, the arms, the step
    cv.shade(rect_mask(4, 9, 11, 10), ICE_DEEP)
    cv.shade(rect_mask(2, 8, 3, 12), ICE); cv.shade(rect_mask(12, 8, 13, 12), ICE)
    cv.px(2, 8, ICE[3]); cv.px(13, 8, ICE[2])
    cv.shade(rect_mask(4, 11, 11, 12), ICE)
    cv.shade(rect_mask(2, 13, 13, 14), ICE_DEEP)
    for x in range(2, 14, 2):
        cv.px(x, 13, SNOW[2])
    return cv.img


def statue(frame=0):
    """A knight of the old court, frozen where he stood: a figure under a skin of clear ice."""
    cv = Canvas(16, 16)
    cv.shade(rect_mask(3, 13, 12, 15), STONE)
    cv.shade(rect_mask(5, 5, 10, 12), STEEL_DARK)
    cv.shade(ell_mask(7.5, 3.5, 2.3, 2.3), STEEL_DARK)
    line(cv, 11, 2, 11, 12, STEEL[1])
    m = poly_mask([(3, 13), (12, 13), (13, 5), (10, 0), (5, 0), (2, 5)])
    for (x, y) in m:
        r, g, b, a = cv.get(x, y)
        if a:
            cv.px(x, y, (min(255, r + 60), min(255, g + 90), min(255, b + 120)))
        else:
            cv.px(x, y, ICE[2], 110)
    line(cv, 4, 2, 6, 9, ICE[3], 200)
    return cv.img


def bones(frame=0):
    """Bones of those who came before, half under the frost (it doesn't block)."""
    cv = Canvas(16, 16)
    line(cv, 3, 12, 10, 9, BONE[2]); line(cv, 6, 14, 12, 13, BONE[1])
    cv.shade(ell_mask(11, 10, 2, 1.7), BONE)
    cv.px(10, 10, "#000000"); cv.px(12, 10, "#000000")
    for x in range(2, 14, 3):
        cv.px(x, 14, SNOW[2])
    return cv.img


def icefall(frame=0):
    """A waterfall frozen as it fell: columns of ice running down into a heap."""
    cv = Canvas(16, 16)
    for k, x0 in enumerate((3, 6, 9, 12)):
        h = 1 + (k * 3) % 4
        cv.shade(poly_mask([(x0 - 1.6, 15), (x0 + 1.6, 15), (x0 + 1, h), (x0 - 1, h)]), (ICE, FROST)[k % 2])
    cv.shade(ell_mask(8, 14.5, 7, 1.8), SNOW)
    for k in range(3):
        cv.px(4 + k * 4, 3 + (frame + k) % 6 * 2, "#ffffff")
    return cv.img


def lantern(who, lit=False, frame=0):
    """A Seal Lantern by the Sealed Door, one for each seal: a cage of black iron on a post, dark
    until its seal is broken, then burning in its Court member's colour."""
    cv = Canvas(16, 16)
    c = {"warden": STEEL, "oracle": AURORA, "reaver": FROST}[who]
    cv.shade(rect_mask(7, 9, 8, 15), STEEL_DARK)
    cv.shade(rect_mask(5, 14, 10, 15), STEEL_DARK)
    cv.shade(rect_mask(4, 2, 11, 9), R("#06080c", "#0c1018", "#141a26", "#1e2636"), rim=False)
    for x in (4, 7, 11):
        line(cv, x, 2, x, 9, STEEL[1])
    line(cv, 4, 2, 11, 2, STEEL[2]); line(cv, 4, 9, 11, 9, STEEL[1])
    if lit:
        orb(cv, 7.5, 5.5, 2 + frame % 2 * 0.4, c, glow=c[3])
        sparkle(cv, 7, 0, c[2])
    else:
        cv.px(7, 6, c[0]); cv.px(8, 5, c[0])
    return cv.img


def ice_wall(frame=0):
    """A wall of ice raised in a fight (the Glacial Bulwark): jagged, glowing faintly."""
    cv = Canvas(16, 16)
    m = poly_mask([(0, 16), (0, 5), (3, 1), (6, 4), (9, 0), (12, 3), (16, 2), (16, 16)])
    cv.shade(m, ICE, grad=lambda x, y: 2 if (x + y + frame) % 9 < 4 else 1)
    for k in range(3):
        line(cv, 3 + k * 5, 6, 4 + k * 5, 12, ICE[3])
    return cv.img


def rime_pillar(frame=0):
    """A Rime Pillar, which Kaldrun's Bulwark raises: break the four and his ward breaks."""
    cv = Canvas(16, 16)
    cv.shade(poly_mask([(4, 15.5), (12, 15.5), (10.5, 2), (8, 0), (5.5, 2)]), FROST, grad=lambda x, y: 2 if x < 8 else 1)
    orb(cv, 8, 7, 1.6, STEEL, glow=STEEL[3] if frame % 2 else None)
    return cv.img


# =================================================================================================
# monsters (16x16)

def relics():
    """name -> ([frames], attack frame) (pixels.py)"""
    return {name: pixels.relic_frames(who)
            for name, who in (("Rime Relic", "warden"), ("Aurora Relic", "oracle"), ("Reaver Relic", "reaver"))}


def minions():
    """name -> ([frames], attack frame) (pixels.py)"""
    return {name: sprite.frames() for name, sprite in pixels.CREATURES.items()}


# =================================================================================================
# the Frozen Court (32x32)

def _warden(frame=0, attack=False, permafrost=False):
    cv = Canvas()
    f = frame % 3
    bob = (0, 1, 0)[f]
    armor = R("#102247", "#294a84", "#78a9e8", "#d9efff")
    cloak = R("#08142d", "#12264a", "#213e6d", "#31598a")
    gold = R("#59400d", "#a47b20", "#e9bd50", "#fff1a5")
    glow = R("#267bb0", "#52cce8", "#a3f4ff", "#ffffff")
    if permafrost:
        armor = R("#123151", "#27638e", "#69b9df", "#e8fbff")
        cloak = R("#081c32", "#103551", "#1c5373", "#367b9b")
        gold = R("#17516d", "#347e9f", "#77d6f4", "#e8fbff")
    cape = poly_mask([(9, 9), (22, 9), (27, 16), (25, 27), (20, 31), (11, 31), (6, 26), (5, 16)])
    cv.shade(cape, cloak)
    for x in range(10, 23, 3):
        line(cv, 16, 12, x, 29, armor[1], 190)
    if attack:
        thick(cv, 21, 20, 31, 11, 3.2, armor)
        line(cv, 21, 20, 31, 11, glow[3])
    else:
        thick(cv, 21, 21, 29, 4, 3.0, armor)
        line(cv, 21, 21, 29, 4, glow[3])
    cv.shade(poly_mask([(10, 24), (15, 24), (15, 30 - bob), (9, 30 - bob), (8, 28)]), cloak)
    cv.shade(poly_mask([(17, 24), (22, 24), (24, 28), (22, 30 - bob), (17, 30 - bob)]), cloak)
    for x in (11, 19):
        cv.shade(ell_mask(x, 12, 4.2, 3.5), armor)
        line(cv, x - 2, 10, x, 7, glow[2])
    body = poly_mask([(11, 11), (21, 11), (25, 16), (23, 24), (20, 27), (12, 27), (8, 23), (7, 16)])
    cv.shade(body, armor, grad=lambda x, y: 2 if x < 16 else 1)
    cv.shade(poly_mask([(12, 13), (20, 13), (21, 20), (16, 24), (11, 20)]), cloak)
    for y in range(15, 21, 2):
        line(cv, 12, y, 20, y, armor[2])
    orb(cv, 16, 18, 2.0, glow, glow=glow[1])
    helm = poly_mask([(12, 3), (20, 3), (22, 8), (20, 13), (12, 13), (10, 8)])
    cv.shade(helm, cloak)
    cv.shade(poly_mask([(13, 5), (19, 5), (20, 9), (18, 11), (14, 11), (12, 9)]), armor)
    line(cv, 13, 8, 19, 8, glow[2])
    for x, d in ((12, -1), (20, 1)):
        line(cv, x, 6, x + d * 4, 3, gold[2])
        line(cv, x + d * 4, 3, x + d * 5, 0, gold[3])
    for x in (14, 16, 18):
        line(cv, x, 4, x, 1 if x == 16 else 2, gold[3])
    shield = poly_mask([(1, 12), (8, 10), (11, 13), (10, 25), (6, 30), (1, 25)])
    cv.shade(shield, armor)
    line(cv, 3, 14, 8, 13, glow[2])
    line(cv, 8, 13, 8, 24, glow[1])
    line(cv, 8, 24, 6, 27, glow[2])
    sparkle(cv, 6, 20, glow[3], big=True)
    for x, y in ((2, 14), (9, 15), (3, 24), (8, 25)):
        cv.px(x, y, gold[2])
    line(cv, 21, 18, 25, 20, gold[2])
    line(cv, 24, 19, 28, 4, glow[3])
    sparkle(cv, 29, 3, glow[2])
    return cv.img


def _oracle(frame=0, attack=False, polar=False):
    cv = Canvas()
    f = frame % 3
    sway = (-1, 0, 1)[f]
    robe = R("#29184b", "#523484", "#8962c0", "#d6c6f4")
    light = R("#7892b7", "#bacce5", "#e7f2ff", "#ffffff")
    aurora = R("#087c68", "#16cb94", "#70ffd6", "#d8fff2")
    violet = R("#53218c", "#8a55cf", "#c38bff", "#f0d8ff")
    if polar:
        robe = R("#130c2c", "#27174e", "#4b2d7b", "#9d7bd0")
        aurora = R("#26115c", "#5823a8", "#c18cff", "#eedcff")
        violet = R("#25103f", "#552877", "#a66bce", "#f1d8ff")
    for path, ramp in (
            ([(8, 14), (3, 8 + sway), (1, 2), (5, 6), (9, 11)], aurora),
            ([(22, 14), (28, 9 - sway), (30, 3), (27, 8), (23, 12)], violet),
            ([(8, 18), (3, 22 + sway), (2, 29), (7, 25), (11, 21)], violet),
            ([(22, 18), (28, 22 - sway), (30, 29), (25, 25), (21, 21)], aurora)):
        for a, b in zip(path, path[1:]):
            thick(cv, a[0], a[1], b[0], b[1], 2.7, ramp)
            line(cv, a[0], a[1] - 1, b[0], b[1] - 1, ramp[3], 190)
    skirt = poly_mask([(12, 14), (20, 14), (23, 20), (29, 30), (25, 31), (7, 31), (3, 29), (10, 20)])
    cv.shade(skirt, robe, grad=lambda x, y: 2 if x < 16 else 1)
    for x in range(8, 27, 3):
        line(cv, 16, 18, x + sway, 30, violet[2], 210)
    for x, y in ((8, 27), (12, 30), (20, 29), (24, 26), (16, 25)):
        cv.px(x, y, aurora[3])
    bodice = poly_mask([(13, 10), (19, 10), (21, 16), (19, 21), (13, 21), (11, 16)])
    cv.shade(bodice, light)
    cv.shade(poly_mask([(13, 14), (19, 14), (18, 18), (14, 18)]), violet)
    for y in (14, 16, 18):
        cv.px(16, y, aurora[3])
    cv.shade(ell_mask(16, 7, 3.6, 4.0), light)
    cv.shade(poly_mask([(12, 7), (13, 3), (18, 2), (21, 6), (19, 10), (16, 12), (12, 10)]), robe)
    for x in (15, 18):
        cv.px(x, 7, "#ffffff")
        cv.px(x, 8, violet[3])
    line(cv, 13, 4, 16, 1, aurora[2])
    line(cv, 16, 1, 19, 4, aurora[2])
    orb(cv, 16, 3, 1.8, violet, glow=aurora[2])
    line(cv, 18, 17, 25, 20, light[2])
    staff_y = 9 if attack else 12
    thick(cv, 26, staff_y, 27, 31, 2.0, robe)
    line(cv, 26, staff_y, 26, 30, light[3])
    orb(cv, 26, staff_y - 2, 3.0 if attack else 2.4, aurora, glow=aurora[1])
    sparkle(cv, 26, staff_y - 2, "#ffffff", big=True)
    if attack:
        for k in range(7):
            x = 16 + math.cos(k * math.pi / 3) * (8 + k % 2)
            y = 16 + math.sin(k * math.pi / 3) * 7
            sparkle(cv, x, y, (aurora if k % 2 else violet)[2])
    return cv.img


def _reaver(frame=0, attack=False, shattered=False):
    cv = Canvas()
    f = frame % 3
    bob = (0, 1, 0)[f]
    fur = R("#596b82", "#9aadc4", "#d9e8f6", "#ffffff")
    armor = R("#10243f", "#263d68", "#4a83b9", "#a5e5ff")
    ice = R("#28658f", "#4fa8d4", "#a4efff", "#ffffff")
    scar = R("#3a102c", "#9a244d", "#ff5878", "#ffd0de")
    if shattered:
        armor = R("#142444", "#244875", "#3f79b6", "#a9e9ff")
        scar = R("#54122d", "#cb294f", "#ff6d84", "#ffd4df")
    for x, direction in ((10, -1), (22, 1)):
        if attack:
            hand = (x, 15)
            head = (x + direction * 3, 5)
        else:
            hand = (x, 19)
            head = (x + direction * 3, 10)
        thick(cv, hand[0], hand[1], head[0], head[1], 2.0, armor)
        ax, ay = head
        axe = poly_mask([(ax, ay - 5), (ax + direction * 5, ay - 3), (ax + direction * 6, ay),
                         (ax + direction * 4, ay + 4), (ax, ay + 3), (ax - direction, ay)])
        cv.shade(axe, ice)
        line(cv, ax, ay - 4, ax + direction * 4, ay - 2, "#ffffff")
    pelt = poly_mask([(8, 10), (11, 7), (14, 9), (16, 6), (19, 9), (22, 7), (25, 11),
                      (27, 17), (23, 18), (20, 15), (17, 18), (14, 15), (10, 18), (5, 17)])
    cv.shade(pelt, fur)
    for x, y in ((8, 13), (12, 11), (16, 10), (20, 11), (24, 13)):
        cv.px(x, y, "#ffffff")
    cv.shade(poly_mask([(10, 15), (22, 15), (24, 24), (21, 28), (11, 28), (8, 24)]), armor)
    cv.shade(poly_mask([(12, 16), (20, 16), (21, 22), (16, 25), (11, 22)]), fur)
    line(cv, 16, 17, 16, 23, scar[2] if shattered else ice[2])
    line(cv, 13, 19, 16, 22, scar[1] if shattered else armor[3])
    line(cv, 19, 19, 16, 22, scar[1] if shattered else armor[3])
    cv.shade(poly_mask([(11, 25), (15, 25), (15, 30 - bob), (9, 30 - bob), (8, 28)]), armor)
    cv.shade(poly_mask([(17, 25), (21, 25), (24, 28), (22, 30 - bob), (17, 30 - bob)]), armor)
    for x in (11, 20):
        cv.px(x + 2, 29 - bob, ice[2])
    helm = poly_mask([(12, 4), (20, 4), (22, 8), (20, 13), (16, 16), (12, 13), (10, 8)])
    cv.shade(helm, fur)
    cv.shade(poly_mask([(13, 7), (19, 7), (19, 11), (16, 13), (13, 11)]), armor)
    for x, d in ((12, -1), (20, 1)):
        line(cv, x, 7, x + d * 4, 3, fur[3])
        line(cv, x + d * 4, 3, x + d * 5, 1, ice[2])
    for x in (14, 18):
        cv.px(x, 9, scar[3] if shattered else ice[3])
    for x in (14, 16, 18):
        line(cv, x, 13, x + (x - 16) // 2, 17, ice[2])
    line(cv, 10, 23, 22, 23, fur[3])
    for x in (12, 15, 18, 21):
        cv.px(x, 23, scar[2] if shattered else ice[2])
    if attack:
        for x in (6, 26):
            sparkle(cv, x, 5, scar[2] if shattered else ice[2])
    return cv.img


def _warden_frames(permafrost=False):
    return [_warden(f, permafrost=permafrost) for f in (0, 1, 2)] + [_warden(2, True, permafrost)]


def _oracle_frames(polar=False):
    return [_oracle(f, polar=polar) for f in (0, 1, 2)] + [_oracle(2, True, polar)]


def _reaver_frames(shattered=False):
    return [_reaver(f, shattered=shattered) for f in (0, 1, 2)] + [_reaver(2, True, shattered)]


def court_sprites():
    """name -> [stand frames x3, attack]; each boss and its last form (pixels.py)."""
    return {
        "Kaldrun, the Rime Warden": _warden_frames(),
        "Kaldrun, Permafrost": _warden_frames(True),
        "Ysolde, the Aurora Oracle": _oracle_frames(),
        "Ysolde, Polar Night": _oracle_frames(True),
        "Hrimgar, the Frost Reaver": _reaver_frames(),
        "Hrimgar, Shattered": _reaver_frames(True),
    }


def encased(frame):
    """A Court boss still frozen in its block of ice (before the Heart of Winter breaks)."""
    img = frame.copy()
    cv = Canvas()
    cv.img = img
    m = poly_mask([(5, 31), (27, 31), (29, 8), (24, 1), (8, 1), (3, 8)])
    for (x, y) in m:
        r, g, b, a = img.getpixel((x, y)) if 0 <= x < 32 and 0 <= y < 32 else (0, 0, 0, 0)
        if a:
            img.putpixel((x, y), (int(r * 0.5 + 120), int(g * 0.5 + 170), int(b * 0.5 + 220), 255))
        else:
            img.putpixel((x, y), (120, 180, 230, 120))
    for (a, b) in (((8, 3), (12, 12)), ((22, 4), (26, 20)), ((6, 20), (10, 29))):
        line(cv, a[0], a[1], b[0], b[1], "#ffffff", 200)
    return img


# =================================================================================================
# shots (8x8, pointing right)

# in this order on the sheet (types and cells stay put)
SHOTS = {name: (lambda n=name: pixels.shot(n)) for name in (
    "Rime Shard", "Frost Bolt", "Tomb Snowflake", "Glacial Lance", "Frost Axe", "Aurora Ribbon", "Violet Ribbon",
    "Aurora Spark", "Hailstone", "Frost Fang", "Wraith Wisp", "Ice Boulder", "Frozen Soul", "Steel Shard")}


# =================================================================================================
# items

def item_icon(name):
    """The white bags' icons (8x8)."""
    cv = Canvas(8, 8)
    if name == "Bulwark of the Rime Warden":
        cv.shade(poly_mask([(1, 0.5), (7, 0.5), (7, 4), (4, 7.5), (1, 4)]), ICE)
        orb(cv, 4, 3, 1, STEEL)
    elif name == "Oracle's Aurora Veil":
        for k in range(4):
            _col = (AURORA, VIOLET)[k % 2]
            for y in range(8):
                cv.px(1 + k * 2 + math.sin(y * 0.8 + k) * 0.8, y, _col[1 + y % 3])
        cv.px(4, 0, "#ffffff")
    else:  # Reaver's Twin Axes
        line(cv, 1, 7, 6, 2, WOOD[2]); line(cv, 6, 7, 1, 2, WOOD[2])
        cv.shade(poly_mask([(5, 0), (8, 1), (7, 3)]), ICE); cv.shade(poly_mask([(2, 0), (0, 1), (1, 3)]), ICE)
    return cv.img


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


def spectral_court(frames, tint):
    return [spectral(f, tint) for f in frames]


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
