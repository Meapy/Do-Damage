"""The Duat's floors and the temple under them, 8x8 (tools/build_duat.py).

The look: a night temple of lapis lazuli and basalt laid with gold, its ways of pale sandstone,
each keeper's arena of its own stone. Each floor is a few pictures (a ground's RandomTexture);
floors that are laid in shapes (the gold bands, the inlays) fill their square edge to edge, so
squares side by side join into one line whichever way it runs.

Under every platform and way the client hangs a temple upside down (client-rs islands.rs,
`Temple`), drawn with the `Duat Underside` pictures: its masonry, the frieze under the rim, the
gilded foot of each tier and the glowing glyphs of every other one (each the top rows of its
picture, a row a pixel), the keel's faces, and the lamps hung under the ways."""
import math
import random

from PIL import Image

# ramps, dark to light
LAPIS = ("#0a1331", "#111d47", "#18295e", "#203572", "#2c4690", "#4462b4")
BASALT = ("#06070c", "#0c0e16", "#131722", "#1b2030", "#262d42", "#36405a")
GOLD = ("#3e2606", "#6e4a10", "#a57818", "#d4a22c", "#f0cc5a", "#fff2b0")
SAND = ("#3c2e1e", "#5c4930", "#7e6847", "#a18a62", "#c0aa7e", "#dccb9e")
# the ways' sandstone, in the night: greyer and darker than the hall's
DUSK_SAND = ("#2a2420", "#3e352c", "#564a3c", "#6c5e4a", "#84745a", "#9c8a6c")
MARBLE = ("#8e90a4", "#a8aabe", "#c2c4d4", "#d8d9e4", "#e8e8f0", "#f8f8fc")
BRONZE = ("#2a1606", "#4a2c0e", "#6c4416", "#8e5e20", "#b47e34", "#e0aa52")
IRON = ("#08090c", "#101218", "#191c24", "#232733", "#30364a")
TEAL = ("#03141a", "#062026", "#0a2d36", "#103e4a", "#1a5664", "#2e7a8a")
CYAN = ("#06303e", "#0d7590", "#27c6e4", "#a6f6ff")
LIME = ("#223e06", "#4f8e10", "#97de26", "#e4ff9c")
SILVER = ("#4a586c", "#7890a8", "#bcd2e2", "#f2fbff")
NIGHT_LAPIS = ("#05091c", "#080f2a", "#0c1538", "#111c48", "#18275e", "#223478")
CARNELIAN = ("#3a0a0a", "#6e1612", "#9c2a1e", "#c4402a", "#e8704a")


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def mix(a, b, t):
    a, b = hexc(a), hexc(b)
    return "#%02x%02x%02x" % tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


class Tile:
    def __init__(self, fill="#000000"):
        self.px = [[fill] * 8 for _ in range(8)]

    def set(self, x, y, c):
        if 0 <= x < 8 and 0 <= y < 8 and c:
            self.px[y][x] = c

    def get(self, x, y):
        return self.px[y % 8][x % 8]

    def image(self):
        img = Image.new("RGBA", (8, 8))
        for y in range(8):
            for x in range(8):
                img.putpixel((x, y), hexc(self.px[y][x]) + (255,))
        return img


def stamp(t, rows, pal, ox=0, oy=0):
    """Hand-placed pixels: each row a string, a space or '.' leaving the pixel alone."""
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch not in " .":
                t.set(ox + x, oy + y, pal[ch])


# -------------------------------------------------------------------------------------------------
# slabs

def slab(seed, ramp, flecks=(), fleck_n=0, vein=None, soft=False):
    """One square slab a tile: its face mottled in the ramp's middle tones, lit along its top and
    left, its joint along its bottom and right; now and then a fleck (lapis's pyrite) or a vein."""
    rnd = random.Random(seed)
    lo, mid, hi = ramp[1], ramp[2], ramp[3]
    t = Tile(mid)
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, mid if r < .62 else (hi if r < .8 else mix(mid, lo, .5)))
    if vein:
        x0, y0 = rnd.randint(1, 5), rnd.randint(1, 5)
        dx = rnd.choice((-1, 1))
        for k in range(rnd.randint(2, 4)):
            t.set(x0 + k * dx, y0 + k // 2 + (k % 2), vein)
    for _ in range(fleck_n):
        x, y = rnd.randint(1, 6), rnd.randint(1, 6)
        t.set(x, y, rnd.choice(flecks))
    edge_hi = mix(hi, ramp[4], .5) if soft else ramp[4]
    for k in range(8):
        t.set(k, 0, edge_hi)
        t.set(0, k, edge_hi)
        t.set(k, 7, ramp[0] if not soft else lo)
        t.set(7, k, ramp[0] if not soft else lo)
    t.set(0, 0, ramp[5] if len(ramp) > 5 else ramp[4])
    t.set(7, 0, mix(edge_hi, ramp[0], .5))
    t.set(0, 7, mix(edge_hi, ramp[0], .5))
    return t


def dais(seed):
    # lapis, flecked with pyrite as lapis is, now and then a pale vein of calcite
    return slab(seed, LAPIS, flecks=(GOLD[2], GOLD[3], GOLD[1]), fleck_n=(0, 1, 2, 1)[seed % 4],
                vein=LAPIS[4] if seed % 3 == 1 else None, soft=True)


def sun(seed):
    # the sun he rolls, red as the old walls paint Ra's disc: carnelian, polished, a fleck of
    # gold here and there (its gold ring is the band round it)
    rnd = random.Random(seed)
    t = Tile(CARNELIAN[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, CARNELIAN[2] if r < .55 else CARNELIAN[3] if r < .8 else CARNELIAN[1])
    x, y = rnd.randint(1, 6), rnd.randint(1, 6)
    t.set(x, y, GOLD[3])
    if seed % 2:
        t.set(x + 1, y, CARNELIAN[4])
    return t


def gold_band(seed):
    # a band of gold laid in the stone: beaten, not mirror-bright (bright gold blooms), a glint
    rnd = random.Random(seed)
    t = Tile(GOLD[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, GOLD[2] if r < .55 else GOLD[3] if r < .88 else mix(GOLD[2], GOLD[1], .5))
    x, y = rnd.randint(1, 6), rnd.randint(1, 6)
    t.set(x, y, GOLD[4])
    return t


def ray(seed):
    # a ray of the sun laid in the dais: a darker, quieter gold than the bands
    rnd = random.Random(seed)
    t = Tile(GOLD[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, GOLD[2] if r < .6 else GOLD[1] if r < .85 else GOLD[3])
    return t


def hour(seed):
    # one of the night's twelve hours, a wedge of the dais between his sun's rings: a deeper
    # lapis, a star of the hour in one slab in six
    rnd = random.Random(seed)
    t = slab(seed + 21, NIGHT_LAPIS, flecks=(GOLD[2],), fleck_n=seed % 2, soft=True)
    if seed == 0:
        x, y = rnd.randint(2, 5), rnd.randint(2, 5)
        t.set(x, y, GOLD[4])
        t.set(x + 1, y, GOLD[2]); t.set(x - 1, y, GOLD[2]); t.set(x, y - 1, GOLD[2]); t.set(x, y + 1, GOLD[2])
    return t


def night_band(seed):
    # the dais's outer ring: basalt set with the hours' stars
    rnd = random.Random(seed)
    t = slab(seed + 11, BASALT, soft=True)
    if seed % 2 == 0:
        x, y = rnd.randint(2, 5), rnd.randint(2, 5)
        t.set(x, y, GOLD[5])
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            t.set(x + dx, y + dy, GOLD[2])
    else:
        t.set(rnd.randint(1, 6), rnd.randint(1, 6), CYAN[2] if seed % 4 == 1 else GOLD[3])
    return t


def rim(seed):
    # the rim: blocks of basalt, a gold stud set in each, the gilded rail (`<Rail>`) along it
    t = slab(seed + 5, BASALT)
    stamp(t, ["ab", "bc"], {"a": GOLD[4], "b": GOLD[3], "c": GOLD[1]}, 3, 3)
    if seed % 3 == 1:
        t.set(3, 3, GOLD[5])
    return t


def starstone(seed):
    # the landings: polished obsidian, a star in it here and there
    rnd = random.Random(seed)
    t = Tile(BASALT[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, BASALT[2] if r < .6 else BASALT[3] if r < .85 else BASALT[1])
    for k in range(8):
        t.set(k, 7, BASALT[1])
        t.set(7, k, BASALT[1])
    if seed % 2 == 0:
        x, y = rnd.randint(1, 5), rnd.randint(1, 5)
        t.set(x, y, (GOLD[4], CYAN[2], LIME[2])[seed % 3])
        if seed % 4 == 0:
            t.set(x + 1, y, BASALT[4])
            t.set(x, y + 1, BASALT[4])
    return t


def path(seed):
    # the ways: flagstones of pale sandstone, one a square or two, worn smooth
    rnd = random.Random(seed)
    t = Tile(DUSK_SAND[3])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, DUSK_SAND[3] if r < .7 else DUSK_SAND[4] if r < .88 else mix(DUSK_SAND[3], DUSK_SAND[2], .5))
    for k in range(8):
        t.set(k, 0, mix(DUSK_SAND[3], DUSK_SAND[4], .6))
        t.set(0, k, mix(DUSK_SAND[3], DUSK_SAND[4], .6))
        t.set(k, 7, mix(DUSK_SAND[2], DUSK_SAND[3], .35))
        t.set(7, k, mix(DUSK_SAND[2], DUSK_SAND[3], .35))
    t.set(0, 0, DUSK_SAND[4])
    if seed % 3 == 1:
        # split in two
        for k in range(1, 7):
            t.set(k, 3, DUSK_SAND[2])
            t.set(k, 4, DUSK_SAND[4])
    if seed % 4 == 2:
        # a chip worn out of it
        x, y = rnd.randint(2, 5), rnd.randint(2, 5)
        t.set(x, y, DUSK_SAND[2])
        t.set(x + 1, y, mix(DUSK_SAND[3], DUSK_SAND[2], .5))
    return t


def marble(seed):
    # Oryx's Elysium marble: white, a grey vein wandering across, gold in it here and there; one
    # slab in eight with a hairline crack, the void's light just showing in it
    rnd = random.Random(seed)
    t = slab(seed + 3, MARBLE, soft=True)
    y = rnd.randint(1, 6)
    for x in range(8):
        if rnd.random() < .45:
            y = max(1, min(6, y + rnd.choice((-1, 1))))
        t.set(x, y, MARBLE[1] if (x + seed) % 5 else GOLD[3])
    if seed % 8 == 7:
        cx, cy = rnd.randint(2, 5), rnd.randint(2, 4)
        stamp(t, ["a.", ".a", "ab", ".a"], {"a": MARBLE[0], "b": "#c8d0ff"}, cx, cy)
    return t


def weighing(seed):
    # the Hall of Weighing: pale sandstone slabs set in black basalt, now and then a feather of
    # gold let into one
    t = Tile(SAND[4])
    rnd = random.Random(seed)
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, SAND[4] if r < .6 else SAND[5] if r < .8 else SAND[3])
    for k in range(8):
        t.set(k, 0, BASALT[1])
        t.set(0, k, BASALT[1])
        t.set(k, 1, SAND[5])
        t.set(1, k, SAND[5])
        t.set(k, 7, SAND[2])
        t.set(7, k, SAND[2])
    t.set(0, 0, BASALT[0])
    if seed % 3 == 2:
        stamp(t, ["..a", ".ab", ".ab", "ab.", "c.."], {"a": GOLD[3], "b": GOLD[4], "c": GOLD[2]}, 3, 2)
    return t


def nebula(seed):
    # the Nebula Shoals: dark sea-glass, a nebula's light drifting in it, a silver glint
    rnd = random.Random(seed)
    t = Tile(TEAL[2])
    ph = seed * 1.7
    for y in range(8):
        for x in range(8):
            v = math.sin(x * .8 + y * .45 + ph) + math.sin(y * .9 - x * .3 + ph * 2) * .6
            c = TEAL[1] if v < -.6 else TEAL[2] if v < .3 else TEAL[3] if v < 1.0 else TEAL[4]
            t.set(x, y, c)
    if seed % 2 == 0:
        x, y = rnd.randint(1, 6), rnd.randint(1, 6)
        t.set(x, y, SILVER[3])
        t.set(x + 1, y, SILVER[1])
    return t


def orrery(seed):
    # the Orrery: plates of bronze, riveted at their corners, an arc engraved across some
    t = slab(seed + 7, BRONZE, soft=True)
    for (x, y) in ((1, 1), (6, 1), (1, 6), (6, 6)):
        t.set(x, y, BRONZE[5])
        t.set(x + 1, y + 1, BRONZE[1])
    if seed % 2 == 1:
        for k in range(2, 7):
            t.set(k, int(3 + 2.2 * math.sin((k - 2) / 4 * math.pi)), BRONZE[1])
    return t


def forge(seed):
    # the Forge of Stars: an iron grate over star-fire, the fire breathing up between its bars
    rnd = random.Random(seed)
    t = Tile(IRON[2])
    for y in range(8):
        for x in range(8):
            bar = y % 4 in (0, 1, 2)
            if bar:
                c = IRON[3] if y % 4 == 0 else IRON[2] if y % 4 == 1 else IRON[1]
                if x == 7:
                    c = IRON[0]
            else:
                r = rnd.random()
                c = CYAN[1] if r < .55 else CYAN[0] if r < .85 else CYAN[2]
            t.set(x, y, c)
    if seed % 3 == 0:
        t.set(rnd.randint(0, 6), rnd.choice((3, 7)), CYAN[3])
    return t


def forged(seed):
    # the Starwright's marks once held: the grate white-hot (it burns)
    t = forge(seed)
    for y in range(8):
        for x in range(8):
            c = t.get(x, y)
            if c in CYAN[:2]:
                t.set(x, y, CYAN[3] if (x + y + seed) % 3 else "#ffffff")
            elif c in IRON:
                t.set(x, y, mix(c, CYAN[1], .45))
    return t


def black(seed):
    # the ending: one flat black floor, the faintest stars in it
    rnd = random.Random(seed)
    t = Tile("#040406")
    for y in range(8):
        for x in range(8):
            t.set(x, y, rnd.choice(("#040406", "#050507", "#060609")))
    if seed % 2:
        t.set(rnd.randint(0, 7), rnd.randint(0, 7), "#3a4060")
    return t


# his dark tones, turning through the dais while he shows his force (DuatMap.Swirl): the dais's
# slabs in his colours, a glint of his light in some
def _shade(ramp, glints):
    def fn(seed):
        t = slab(seed + 17, ramp, flecks=glints, fleck_n=seed % 2, soft=True)
        return t
    return fn


SHADE_VIOLET = ("#0c0618", "#140a26", "#1c1034", "#261646", "#34205e", "#4a3080")
SHADE_TEAL = ("#021014", "#041a20", "#07252c", "#0b323a", "#11444e", "#1c5c68")
SHADE_MOSS = ("#060a02", "#0c1406", "#121c0a", "#1a280e", "#243614", "#34481c")
SHADE_VOID = ("#010102", "#030305", "#050508", "#08080c", "#0c0c12", "#14141c")


# a keeper's arena laid with its trial's shape (DuatMap.Motif): squares filled edge to edge
def chain_inlay(seed):
    # a chain of iron laid into the marble, a link a slab, lying one way or the other
    t = marble(seed + 11)
    link = (["..aaaa..", ".abbbba.", "ab....ca", "ab....ca", ".acccca.", "..aaaa.."] if seed % 2 == 0 else
            ["..aa..", ".abca.", "ab..ca", "ab..ca", "ab..ca", "ab..ca", ".abca.", "..aa.."])
    stamp(t, link, {"a": IRON[1], "b": IRON[4], "c": IRON[2]}, 0 if seed % 2 == 0 else 1, 1 if seed % 2 == 0 else 0)
    if seed == 2:
        t.set(2, 1, MARBLE[5])
    return t


def scale_inlay(seed):
    # gold, darker than the hall's own bands
    t = ray(seed + 31)
    return t


def mirror_inlay(seed):
    # silvered glass, a gleam across it
    rnd = random.Random(seed)
    t = Tile(SILVER[1])
    for y in range(8):
        for x in range(8):
            t.set(x, y, SILVER[1] if rnd.random() < .7 else SILVER[0])
            if (x + y + seed) % 7 == 0:
                t.set(x, y, SILVER[2])
    return t


def hour_inlay(seed):
    # gold on the bronze: quieter than the sun's
    rnd = random.Random(seed)
    t = Tile(GOLD[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, GOLD[2] if r < .55 else GOLD[3] if r < .75 else GOLD[1])
    return t


def forge_seam(seed):
    # a seam of the forge's star-fire: glowing, even, so the seams run unbroken
    rnd = random.Random(seed)
    t = Tile(CYAN[1])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, CYAN[2] if r < .5 else CYAN[1] if r < .9 else CYAN[3])
    return t


SPENT = ("#2a2c32", "#3a3c42", "#46484e", "#505258", "#5e6066", "#6e7076")
FAILED = ("#1a0406", "#2a080a", "#3a0e12", "#481418", "#5a1c20", "#702228")


def spent_inlay(seed):
    rnd = random.Random(seed)
    t = Tile(SPENT[4])
    for y in range(8):
        for x in range(8):
            t.set(x, y, SPENT[4] if rnd.random() < .7 else SPENT[5])
    return t


def failed_inlay(seed):
    rnd = random.Random(seed)
    t = Tile(FAILED[4])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, FAILED[4] if r < .6 else FAILED[5] if r < .8 else FAILED[3])
    return t


FLOORS = {
    # name: (picture of seed, how many)
    "Duat Dais": (dais, 4),
    "Duat Sun": (sun, 3),
    "Duat Gold Band": (gold_band, 3),
    "Duat Hour": (hour, 6),
    "Duat Night Band": (night_band, 4),
    "Duat Rim": (rim, 3),
    "Duat Starstone": (starstone, 4),
    "Duat Path": (path, 4),
    "Duat Marble": (marble, 8),
    "Duat Weighing Floor": (weighing, 4),
    "Duat Nebula Stone": (nebula, 4),
    "Duat Orrery Brass": (orrery, 4),
    "Duat Ember Ash": (forge, 3),
    "Duat Forged Ash": (forged, 3),
    "Duat Black Floor": (black, 3),
    "Duat Shade Violet": (_shade(SHADE_VIOLET, ("#7a4ad0", "#b48aff")), 3),
    "Duat Shade Teal": (_shade(SHADE_TEAL, (CYAN[2], CYAN[3])), 3),
    "Duat Shade Moss": (_shade(SHADE_MOSS, (LIME[2], LIME[3])), 3),
    "Duat Shade Void": (_shade(SHADE_VOID, ("#e8f0ff", "#a6b0ff")), 3),
    "Duat Chain Inlay": (chain_inlay, 3),
    "Duat Scale Inlay": (scale_inlay, 3),
    "Duat Mirror Inlay": (mirror_inlay, 3),
    "Duat Hour Inlay": (hour_inlay, 3),
    "Duat Forge Seam": (forge_seam, 3),
    "Duat Spent Stone": (lambda s: slab(s + 41, SPENT, soft=True), 3),
    "Duat Spent Inlay": (spent_inlay, 2),
    "Duat Failed Stone": (lambda s: slab(s + 43, FAILED, soft=True), 3),
    "Duat Failed Inlay": (failed_inlay, 2),
}


def floor_tiles(name):
    fn, n = FLOORS[name]
    return [fn(i).image() for i in range(n)]


# -------------------------------------------------------------------------------------------------
# the temple under the platforms (client-rs islands.rs)

def masonry(seed):
    # ashlar of basalt and lapis: two courses a picture, their joints staggered
    rnd = random.Random(seed)
    t = Tile(BASALT[3])
    off = (0, 3, 5)[seed % 3]
    for y in range(8):
        course = y // 4
        ramp = LAPIS if (course + seed) % 3 == 0 else BASALT
        for x in range(8):
            r = rnd.random()
            t.set(x, y, ramp[2] if r < .6 else ramp[3] if r < .85 else ramp[1])
        if y % 4 == 0:
            for x in range(8):
                t.set(x, y, ramp[4])
        if y % 4 == 3:
            for x in range(8):
                t.set(x, y, BASALT[0])
    for course in (0, 1):
        jx = (off + course * 4) % 8
        for y in range(course * 4, course * 4 + 4):
            t.set(jx, y, BASALT[0])
            t.set((jx + 1) % 8, y, BASALT[4] if y % 4 != 3 else BASALT[0])
    if seed % 4 == 3:
        t.set(rnd.randint(1, 6), rnd.choice((1, 2, 5, 6)), GOLD[2])
    return t


def frieze(seed):
    # under the rim: a band of lapis set with gold signs (a star, an ankh, an eye, a scarab), a
    # gold line under it (six rows show)
    t = Tile(LAPIS[2])
    rnd = random.Random(seed)
    for y in range(8):
        for x in range(8):
            t.set(x, y, LAPIS[2] if rnd.random() < .75 else LAPIS[3])
    for x in range(8):
        t.set(x, 0, BASALT[0])
        t.set(x, 5, GOLD[3])
        t.set(x, 6, GOLD[1])
        t.set(x, 7, BASALT[1])
    sign = [
        ["..a..", ".aba.", "..a.."],          # a star
        [".aa.", "a..a", ".aa.", "aaaa"],     # an ankh, squashed into the band
        ["aaaa.", "abba.", ".aaa."],          # an eye
        [".a.a.", "aaaaa", ".a.a."],          # a scarab
    ][seed % 4]
    pal = {"a": GOLD[3], "b": GOLD[5]}
    stamp(t, sign, pal, 2 if len(sign[0]) < 5 else 1, 1)
    return t


def lip(seed):
    # a tier's gilded foot (two rows show); below them the gold goes on darker
    t = Tile(GOLD[2])
    for x in range(8):
        t.set(x, 0, GOLD[4] if (x + seed) % 4 else GOLD[5])
        t.set(x, 1, GOLD[2] if (x + seed) % 3 else GOLD[1])
        for y in range(2, 8):
            t.set(x, y, GOLD[1] if y % 2 else GOLD[2])
    return t


def glyphs(seed):
    # every other tier's band of glyphs (four rows show): his signs cut through the basalt, his
    # light behind them (the client runs it round the tier)
    t = Tile(BASALT[1])
    ramp = CYAN if seed < 2 else LIME
    for x in range(8):
        t.set(x, 0, BASALT[0])
        t.set(x, 3, BASALT[0])
    sign = [
        ["a.ba", "a..b", "abba"][::1],
        ["b.a.", "baaa", "b.a."],
        [".ab.", "a..a", ".ba."],
        ["aab.", "..b.", ".aab"],
    ][seed % 4]
    stamp(t, [r.ljust(4, ".") * 2 for r in sign], {"a": ramp[2], "b": ramp[3]}, 0, 1)
    for x in range(8):
        for y in range(4, 8):
            t.set(x, y, BASALT[1])
    return t


def keel(seed):
    # the keel's faces: basalt, a column of gold signs down its middle, lit on its left
    rnd = random.Random(seed)
    t = Tile(BASALT[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, BASALT[2] if r < .6 else BASALT[3] if r < .85 else BASALT[1])
        t.set(0, y, BASALT[4])
        t.set(7, y, BASALT[0])
    for y in range(8):
        t.set(3, y, GOLD[1])
        t.set(4, y, GOLD[1])
    marks = [(1, "a"), (2, "b"), (4, "a"), (5, "a"), (6, "b")] if seed % 2 else [(0, "b"), (2, "a"), (3, "a"), (5, "b"), (7, "a")]
    for y, k in marks:
        t.set(3, y, GOLD[3] if k == "a" else GOLD[4])
        t.set(4, y, GOLD[2] if k == "a" else GOLD[3])
    return t


def lamp(seed):
    # a lamp hung under a way: a gold cage round Djet's cyan (or Neheh's lime) light
    ramp = (CYAN, LIME)[seed % 2]
    img = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    rows = [
        "...g....",
        "..gGg...",
        ".gLWLg..",
        ".GWWLG..",
        ".gLLlg..",
        "..gGg...",
        "...g....",
        "........",
    ]
    pal = {"g": GOLD[2], "G": GOLD[4], "W": "#ffffff", "L": ramp[3], "l": ramp[2]}
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal:
                img.putpixel((x, y), hexc(pal[ch]) + (255,))
    # centred: shifted half a pixel right in the cage, so move it a pixel
    out = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    out.paste(img, (1, 0))
    return out


def rim_face(seed):
    """Where a floor's edge drops (a ground's `<Face>`, the slab's side, three rows show): gold."""
    t = Tile(GOLD[2])
    for x in range(8):
        t.set(x, 0, GOLD[5] if (x + seed) % 5 == 0 else GOLD[4])
        t.set(x, 1, GOLD[3])
        t.set(x, 2, GOLD[1])
        for y in range(3, 8):
            t.set(x, y, LAPIS[1])
    return t.image()


UNDERSIDES = {
    # name: (minimap colour, picture of seed, how many)
    "Duat Underside Rock": ("0x131722", masonry, 6),
    "Duat Underside Rim": ("0x18295E", frieze, 4),
    "Duat Underside Lip": ("0xD4A22C", lip, 2),
    "Duat Underside Glyph": ("0x27C6E4", glyphs, 4),
    "Duat Underside Keel": ("0x131722", keel, 2),
    "Duat Underside Lamp": ("0xD4A22C", lamp, 2),
}


def underside_tiles(name):
    _, fn, n = UNDERSIDES[name]
    out = []
    for i in range(n):
        p = fn(i)
        out.append(p if isinstance(p, Image.Image) else p.image())
    return out
