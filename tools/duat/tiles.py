"""The Duat's floors and the temple under them, 8x8 (tools/build_duat.py).

The look: a night temple of lapis lazuli and basalt laid with gold, its ways of pale sandstone,
each keeper's arena of its own stone. Each floor is a few pictures (a ground's RandomTexture);
floors that are laid in shapes (the gold bands, the inlays) fill their square edge to edge, so
squares side by side join into one line whichever way it runs.

Under every platform and way the client hangs a temple upside down (client-rs islands.rs,
`Temple`), drawn with the `Duat Underside` pictures: its masonry (one stone, every picture's
joints in the same places, so the courses run on from face to face), the cornice under the rim,
the old gold at each tier's foot and the glyphs of every other one (each the top rows of its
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
IRON = ("#08090c", "#101218", "#191c24", "#232733", "#30364a")
TEAL = ("#03141a", "#062026", "#0a2d36", "#103e4a", "#1a5664", "#2e7a8a")
CYAN = ("#06303e", "#0d7590", "#27c6e4", "#a6f6ff")
LIME = ("#223e06", "#4f8e10", "#97de26", "#e4ff9c")
SILVER = ("#4a586c", "#7890a8", "#bcd2e2", "#f2fbff")
NIGHT_LAPIS = ("#05091c", "#080f2a", "#0c1538", "#111c48", "#18275e", "#223478")
CARNELIAN = ("#3a0a0a", "#6e1612", "#9c2a1e", "#c4402a", "#e8704a")
OLD_GOLD = ("#2a1e0c", "#4a3818", "#6e5628", "#8e7238", "#ab8c4c", "#c8aa68")    # gold dulled with age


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


# the dais: slabs of the blue-grey stone it always was, the sun, its rings and the night's hours
# laid in them quietly, a shade apart, so the floor stays calm under the fight
DAIS = ("#222a36", "#2c3644", "#3a4657", "#3e4a5c", "#46526a", "#525e76")
DAIS_HOUR = ("#1e2534", "#283042", "#323d52", "#364156", "#3e4a62", "#4a566e")
DAIS_NIGHT = ("#181e2a", "#202836", "#2a3342", "#2e3848", "#36405a", "#424c66")
PALE_GOLD = ("#4a3e26", "#6a5a38", "#8a7a52", "#a8966a")


def flag(seed, ramp, fleck=None, odds=0.0):
    """A square slab a tile, as the dais's always were: its joint along its top and left, a lit
    line inside it, its face mottled a shade either way; now and then a fleck."""
    rnd = random.Random(seed)
    t = Tile(ramp[2])
    for y in range(8):
        for x in range(8):
            c = rnd.choice((ramp[2], ramp[3], ramp[2], mix(ramp[2], ramp[3], .5)))
            if x == 0 or y == 0:
                c = ramp[1]
            elif x == 1 or y == 1:
                c = ramp[4]
            elif fleck and rnd.random() < odds:
                c = fleck
            t.set(x, y, c)
    return t


def dais(seed):
    return flag(seed + 1, DAIS, DAIS[5], .03)


def sun(seed):
    # the sun he rolls, at the dais's middle: one disc of the stone polished smooth (no joints),
    # a shade lighter, flecked with pale gold
    rnd = random.Random(seed + 3)
    t = Tile(DAIS[4])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, DAIS[4] if r < .7 else mix(DAIS[4], DAIS[3], .5) if r < .93 else DAIS[5])
    if seed % 2 == 0:
        t.set(rnd.randint(1, 6), rnd.randint(1, 6), PALE_GOLD[3])
    return t


def dais_ring(seed):
    # the rings round the sun: a line of darker stone inlaid, unjointed so it runs on unbroken, a
    # stud of pale gold in it now and then
    rnd = random.Random(seed + 9)
    t = Tile(DAIS_NIGHT[1])
    for y in range(8):
        for x in range(8):
            t.set(x, y, DAIS_NIGHT[1] if rnd.random() < .7 else DAIS_NIGHT[2])
    if seed % 2 == 0:
        x, y = rnd.randint(2, 5), rnd.randint(2, 5)
        t.set(x, y, PALE_GOLD[3]); t.set(x + 1, y + 1, PALE_GOLD[1])
    return t


def gold_band(seed):
    # a band of old gold laid in the stone: beaten and dulled with age, so it frames the floor
    # without glaring (bright gold blooms), a glint now and then
    rnd = random.Random(seed)
    t = Tile(OLD_GOLD[3])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, OLD_GOLD[3] if r < .55 else OLD_GOLD[2] if r < .85 else OLD_GOLD[4])
    if seed % 2 == 0:
        t.set(rnd.randint(1, 6), rnd.randint(1, 6), OLD_GOLD[5])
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
    # one of the night's twelve hours, every other wedge between the rings: the slabs a shade
    # deeper and bluer, a pale star in one in six
    t = flag(seed + 21, DAIS_HOUR)
    if seed == 0:
        t.set(4, 4, PALE_GOLD[3])
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            t.set(4 + dx, 4 + dy, DAIS_HOUR[5])
    return t


def night_band(seed):
    # the dais's outer ring, past the hours: darker slabs, a faint star in some
    t = flag(seed + 11, DAIS_NIGHT)
    if seed % 2 == 0:
        rnd = random.Random(seed)
        t.set(rnd.randint(2, 6), rnd.randint(2, 6), "#8890a8")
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


# the Hall of Weighing: the Hall of the Two Truths, pale limestone (a cool white, not the ways'
# sand), its scales and the band inside its rim lapis lazuli flecked with pyrite
LIMESTONE = ("#6a665e", "#8a857a", "#a8a396", "#b6b1a3", "#c6c1b2", "#d6d2c4")


def weighing(seed):
    # limestone slabs, their joints soft (no dark grout), one in six with Ma'at's feather cut
    # into it in low relief
    t = flag(seed + 5, LIMESTONE, LIMESTONE[1], .02)
    if seed % 6 == 5:
        stamp(t, ["..a", ".ab", ".ab", "ab.", "a.."], {"a": LIMESTONE[2], "b": LIMESTONE[4]}, 3, 2)
    return t


def lapis_inlay(seed, ramp=LAPIS, lift=0):
    # lapis laid in the floor, unjointed so a shape runs on unbroken: its blue mottled, its
    # pyrite's gold flecks and a pale vein of calcite
    rnd = random.Random(seed + 13)
    t = Tile(ramp[3 + lift])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, ramp[3 + lift] if r < .55 else ramp[2 + lift] if r < .85 else ramp[4 + lift])
    if seed % 2 == 0:
        t.set(rnd.randint(1, 6), rnd.randint(1, 6), GOLD[3] if seed % 4 else GOLD[2])
    if seed % 3 == 2:
        x, y = rnd.randint(0, 5), rnd.randint(0, 7)
        t.set(x, y, ramp[5]); t.set(x + 1, y, ramp[4 + lift]); t.set(x + 2, y, ramp[5])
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


# the Orrery's floor: plates of the night sky, deep blue with a star or two in them, so the Hour
# Keeper's gold shots stand out on it (brass, as they are, they were lost on brass)
ORRERY_NIGHT = ("#05070f", "#0a0e1e", "#10162c", "#151d38", "#1d2848", "#2a385e")


def orrery(seed):
    # the Orrery: plates of the night, riveted in silver at their corners, an orbit engraved
    # across some, a star in others
    t = slab(seed + 7, ORRERY_NIGHT, soft=True)
    for (x, y) in ((1, 1), (6, 1), (1, 6), (6, 6)):
        t.set(x, y, SILVER[1])
        t.set(x + 1, y + 1, ORRERY_NIGHT[0])
    if seed % 2 == 1:
        for k in range(2, 7):
            t.set(k, int(3 + 2.2 * math.sin((k - 2) / 4 * math.pi)), ORRERY_NIGHT[5])
    else:
        rnd = random.Random(seed + 19)
        x, y = rnd.randint(2, 5), rnd.randint(2, 5)
        t.set(x, y, SILVER[3])
        t.set(x + 1, y, SILVER[1])
    return t


# the Forge of Stars' floor: dark iron, all one colour, so the Starwright's pools stand out on it
FORGE_IRON = ("#121419", "#1a1d25", "#22262f", "#282c37", "#323745", "#3c4252")
# his castings' star-metals: cyan, gold and white, molten
METAL_CYAN = ("#04222e", "#0a4c64", "#1a86a8", "#3ec8f0", "#9ae8ff", "#ffffff")
METAL_GOLD = ("#3e2606", "#7a5410", "#b88a1c", "#f2c14e", "#ffe08a", "#ffffff")
METAL_WHITE = ("#4a5468", "#8894aa", "#b8c4d8", "#dce6f4", "#f4f8ff", "#ffffff")


def forge(seed):
    # the Forge of Stars: plates of dark iron, riveted at their corners
    t = slab(seed + 3, FORGE_IRON, soft=True)
    for (x, y) in ((1, 1), (6, 1), (1, 6), (6, 6)):
        t.set(x, y, FORGE_IRON[4])
    return t


def star_metal(ramp):
    """A pool of the Starwright's star-metal (his castings): molten, its currents running in its
    colour, bright where they meet, and a star's glint in it here and there; each picture's
    currents wrap round, so squares side by side run on into one pool."""
    def draw(seed):
        rnd = random.Random(seed + 53)
        t = Tile(ramp[3])
        ph = seed * 1.9
        for y in range(8):
            for x in range(8):
                v = (math.sin(2 * math.pi * (x + y) / 8 + ph) + 0.8 * math.sin(2 * math.pi * (x - 2 * y) / 8 - ph * 1.3))
                t.set(x, y, ramp[2] if v < -1.0 else ramp[3] if v < 0.4 else ramp[4])
        x, y = rnd.randint(1, 6), rnd.randint(1, 6)
        stamp(t, [".a.", "aba", ".a."], {"a": ramp[4], "b": ramp[5]}, x - 1, y - 1)
        return t
    return draw


LAVA = ("#2a0604", "#5a0e06", "#9a2008", "#d24a10", "#f08a20", "#ffd060")


def lake_warning(seed):
    # the Hall of Weighing where the fire is coming: the limestone glowing, cracks of fire in it
    # (flashed on and off before it burns: the Weigher's trial)
    t = weighing(seed)
    for y in range(8):
        for x in range(8):
            t.set(x, y, mix(t.get(x, y), LAVA[4], .5))
    rnd = random.Random(seed + 77)
    x = rnd.randint(1, 6)
    for y in range(8):
        t.set(x, y, LAVA[5])
        x = max(0, min(7, x + rnd.choice((-1, 0, 1))))
    return t


def lake_of_fire(seed):
    # the Lake of Fire under the scales (the Weigher's trial): molten, its currents swirling (the
    # ground's Animate moves it), a dark crust here and there; each picture's swirl wraps round, so
    # squares side by side run on
    rnd = random.Random(seed + 71)
    t = Tile(LAVA[3])
    ph = seed * 2.1
    for y in range(8):
        for x in range(8):
            v = (math.sin(2 * math.pi * x / 8 + 1.4 * math.sin(2 * math.pi * y / 8 + ph))
                 + 0.7 * math.sin(2 * math.pi * 2 * y / 8 + ph * 1.7 + math.cos(2 * math.pi * x / 8)))
            c = LAVA[2] if v < -1.0 else LAVA[3] if v < 0.3 else LAVA[4] if v < 1.15 else LAVA[5]
            t.set(x, y, c)
    for _ in range(2):
        x, y = rnd.randint(0, 7), rnd.randint(0, 7)
        if t.get(x, y) in (LAVA[2], LAVA[3]):
            t.set(x, y, LAVA[1])
            t.set(x + 1, y, LAVA[0] if rnd.random() < .5 else LAVA[1])
    return t


def forge_hot(seed):
    # the Forge's iron glowing red-hot: in the hammer's cone before it comes down, and all round
    # his pool before a casting bursts (the Starwright's warnings; it doesn't burn)
    t = forge(seed)
    for y in range(8):
        for x in range(8):
            t.set(x, y, mix(t.get(x, y), CARNELIAN[3], .62))
    for (x, y) in ((1, 1), (6, 1), (1, 6), (6, 6)):
        t.set(x, y, LAVA[5])
    rnd = random.Random(seed + 13)
    for _ in range(3):
        t.set(rnd.randint(1, 6), rnd.randint(1, 6), LAVA[4])
    return t


# the Hour Keeper's floor warnings: orange, then red, then black (who stands on it then is held)
HOUR_WARN = ("#4a2006", "#7a3a0a", "#b45e12", "#e08a22", "#f8b44a", "#ffe0a0")
HOUR_RED = ("#3e0606", "#6a0c0c", "#9e1616", "#cc2a20", "#f05a44", "#ffb0a0")


def hour_glow(ramp):
    """The Orrery's plates glowing in the colour: a plate lit from within, a ring of the hour
    round its middle."""
    def draw(seed):
        t = orrery(seed)
        for y in range(8):
            for x in range(8):
                t.set(x, y, mix(t.get(x, y), ramp[3], .7))
        for (x, y) in ((2, 1), (3, 1), (4, 1), (5, 1), (6, 2), (6, 3), (6, 4), (6, 5), (5, 6), (4, 6), (3, 6), (2, 6), (1, 5), (1, 4), (1, 3), (1, 2)):
            t.set(x, y, ramp[5] if (x + y + seed) % 3 == 0 else ramp[4])
        return t
    return draw


def hour_dark(seed):
    # a warning gone black: a hole in the night, darker than the plates round it, a ring of the
    # hour's red still smouldering at its edge
    rnd = random.Random(seed + 29)
    t = Tile("#020204")
    for y in range(8):
        for x in range(8):
            t.set(x, y, rnd.choice(("#020204", "#040406", "#06050a")))
    for (x, y) in ((2, 1), (5, 1), (6, 3), (6, 4), (5, 6), (2, 6), (1, 4), (1, 3)):
        t.set(x, y, HOUR_RED[2])
    return t


# Kheperu's two lights (the Two Lights): pools of his cyan and his lime set in the dais
def light_pool(ramp):
    """A pool of his light: bright glass, white-hot at its middle, edged in its deepest tone."""
    def draw(seed):
        rnd = random.Random(seed + 61)
        t = Tile(ramp[2])
        for y in range(8):
            for x in range(8):
                r = rnd.random()
                t.set(x, y, ramp[3] if r < .35 else ramp[2] if r < .9 else ramp[1])
        for k in range(8):
            t.set(k, 0, ramp[3])
            t.set(0, k, ramp[3])
        stamp(t, [".a.", "aba", ".a."], {"a": ramp[3], "b": "#ffffff"}, 2 + seed % 3, 3 - seed % 2)
        return t
    return draw


def dais_danger(seed):
    # the dais red-hot before it bursts (the Two Lights): its slab glowing through, cracked with fire
    t = dais(seed)
    for y in range(8):
        for x in range(8):
            t.set(x, y, mix(t.get(x, y), CARNELIAN[3], .55))
    rnd = random.Random(seed + 91)
    x = rnd.randint(1, 6)
    for y in range(8):
        t.set(x, y, LAVA[4] if y % 3 else LAVA[5])
        x = max(0, min(7, x + rnd.choice((-1, 0, 1))))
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
    # the scales on the Hall's floor: lapis, a shade brighter than the band inside its rim
    return lapis_inlay(seed + 31, lift=1)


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


# the Orrery's clock face: steel-blue on the night, quiet, so the gold shots stay the brightest
# thing on it
HOUR_STEEL = ("#1e2a48", "#28385c", "#33476e", "#3e5480")


def hour_inlay(seed):
    rnd = random.Random(seed)
    t = Tile(HOUR_STEEL[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, HOUR_STEEL[2] if r < .55 else HOUR_STEEL[3] if r < .75 else HOUR_STEEL[1])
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
    "Duat Dais Ring": (dais_ring, 4),
    "Duat Gold Band": (gold_band, 3),
    "Duat Lapis Band": (lapis_inlay, 3),
    "Duat Hour": (hour, 6),
    "Duat Night Band": (night_band, 4),
    "Duat Rim": (rim, 3),
    "Duat Starstone": (starstone, 4),
    "Duat Path": (path, 4),
    "Duat Marble": (marble, 8),
    "Duat Weighing Floor": (weighing, 6),
    "Duat Nebula Stone": (nebula, 4),
    "Duat Orrery Night": (orrery, 4),
    "Duat Ember Ash": (forge, 3),
    "Duat Forge Cyan": (star_metal(METAL_CYAN), 3),
    "Duat Forge Gold": (star_metal(METAL_GOLD), 3),
    "Duat Forge White": (star_metal(METAL_WHITE), 3),
    "Duat Lake Warning": (lake_warning, 4),
    "Duat Forge Hot": (forge_hot, 3),
    "Duat Hour Warn": (hour_glow(HOUR_WARN), 3),
    "Duat Hour Red": (hour_glow(HOUR_RED), 3),
    "Duat Hour Dark": (hour_dark, 3),
    "Duat Light Lime": (light_pool(("#223e06", "#4f8e10", "#97de26", "#c8f070", "#e4ff9c", "#ffffff")), 3),
    "Duat Light Cyan": (light_pool(("#06303e", "#0d7590", "#27c6e4", "#70e0f4", "#a6f6ff", "#ffffff")), 3),
    "Duat Dais Danger": (dais_danger, 3),
    "Duat Lake of Fire": (lake_of_fire, 4),
    "Duat Dais Fire": (lake_of_fire, 4),
    "Duat Black Floor": (black, 3),
    "Duat Shade Violet": (_shade(SHADE_VIOLET, ("#7a4ad0", "#b48aff")), 3),
    "Duat Shade Teal": (_shade(SHADE_TEAL, (CYAN[2], CYAN[3])), 3),
    "Duat Shade Moss": (_shade(SHADE_MOSS, (LIME[2], LIME[3])), 3),
    "Duat Shade Void": (_shade(SHADE_VOID, ("#e8f0ff", "#a6b0ff")), 3),
    "Duat Void": (_shade(SHADE_VOID, ("#b48aff", "#5ac8e8")), 3),
    "Duat Chain Inlay": (chain_inlay, 3),
    "Duat Scale Inlay": (scale_inlay, 3),
    "Duat Mirror Inlay": (mirror_inlay, 3),
    "Duat Hour Inlay": (hour_inlay, 3),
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

# the temple's stone: one dark slate-blue, a shade lighter than the night it hangs in, its gold
# dulled with age; its light a pale turquoise, its lamps an oil lamp's warm white
STONE = ("#0b0e18", "#121726", "#1a2032", "#222a40", "#2c3550", "#3a4566")
GLYPH_LIGHT = ("#123a42", "#2a6e78", "#5aa8b0", "#a4dcdc")


def masonry(seed):
    """Ashlar, two courses a picture: every picture's joints in the same places (the first
    course's at its left edge, the second's at its middle), so the faces side by side lay one
    running bond and the courses run on round each tier unbroken; the stones differ only in their
    grain, one in six with a sign cut in it."""
    rnd = random.Random(seed)
    t = Tile(STONE[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, STONE[2] if r < .6 else STONE[3] if r < .82 else mix(STONE[2], STONE[1], .5))
    for course in (0, 1):
        y0, jx = course * 4, course * 4
        for x in range(8):
            t.set(x, y0, STONE[3] if (x + seed) % 5 else STONE[4])     # its lit top
            t.set(x, y0 + 3, STONE[0])                                  # the joint under it
        for y in range(y0, y0 + 3):
            t.set(jx, y, STONE[0])
            t.set((jx + 1) % 8, y, STONE[3])
    if seed % 6 == 5:
        stamp(t, ["a.a", "aaa"], {"a": STONE[1]}, 3, 1)
    return t


def frieze(seed):
    # under the rim (four rows show): the slab's shadow, a lit moulding, a row of dentils, a line
    # of old gold
    t = Tile(STONE[2])
    for x in range(8):
        t.set(x, 0, STONE[0])
        t.set(x, 1, STONE[4] if (x + seed) % 4 else STONE[5])
        t.set(x, 2, STONE[3] if x % 3 != 2 else STONE[0])
        t.set(x, 3, OLD_GOLD[3] if (x + seed) % 4 else OLD_GOLD[4])
        for y in range(4, 8):
            t.set(x, y, STONE[1])
    return t


def lip(seed):
    # a tier's foot (two rows show): a line of old gold, its shadow under it
    t = Tile(OLD_GOLD[1])
    for x in range(8):
        t.set(x, 0, OLD_GOLD[4] if (x + seed) % 5 else OLD_GOLD[5])
        t.set(x, 1, OLD_GOLD[2])
        for y in range(2, 8):
            t.set(x, y, OLD_GOLD[1] if y % 2 else OLD_GOLD[2])
    return t


def glyphs(seed):
    # every other tier's band of glyphs (four rows show): his signs cut through the stone, a pale
    # light behind them (the client runs it round the tier)
    t = Tile(STONE[1])
    for x in range(8):
        t.set(x, 0, STONE[0])
    sign = [
        ["a.ba", "a..b", "abba"],
        ["b.a.", "baaa", "b.a."],
        [".ab.", "a..a", ".ba."],
        ["aab.", "..b.", ".aab"],
    ][seed % 4]
    stamp(t, [r.ljust(4, ".") * 2 for r in sign], {"a": GLYPH_LIGHT[1], "b": GLYPH_LIGHT[2]}, 0, 1)
    return t


def keel(seed):
    # the keel's faces: the stone, a column of old gold signs down its middle, lit on its left
    rnd = random.Random(seed)
    t = Tile(STONE[2])
    for y in range(8):
        for x in range(8):
            r = rnd.random()
            t.set(x, y, STONE[2] if r < .6 else STONE[3] if r < .85 else STONE[1])
        t.set(0, y, STONE[4])
        t.set(7, y, STONE[0])
    for y in range(8):
        t.set(3, y, OLD_GOLD[1])
        t.set(4, y, OLD_GOLD[1])
    marks = [(1, "a"), (2, "b"), (4, "a"), (5, "a"), (6, "b")] if seed % 2 else [(0, "b"), (2, "a"), (3, "a"), (5, "b"), (7, "a")]
    for y, k in marks:
        t.set(3, y, OLD_GOLD[3] if k == "a" else OLD_GOLD[4])
        t.set(4, y, OLD_GOLD[2] if k == "a" else OLD_GOLD[3])
    return t


def lamp(seed):
    # a lamp hung under a way: a cage of old gold round an oil flame's warm white
    flame = (("#fff4d8", "#f0d088", "#c89a48"), ("#fff8e8", "#f4dca0", "#d0a858"))[seed % 2]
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
    pal = {"g": OLD_GOLD[2], "G": OLD_GOLD[4], "W": flame[0], "L": flame[1], "l": flame[2]}
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal:
                img.putpixel((x, y), hexc(pal[ch]) + (255,))
    # centred: shifted half a pixel right in the cage, so move it a pixel
    out = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    out.paste(img, (1, 0))
    return out


def rim_face(seed):
    """Where a floor's edge drops (a ground's `<Face>`, the slab's side, three rows show): a line of
    old gold over the stone."""
    t = Tile(STONE[1])
    for x in range(8):
        t.set(x, 0, OLD_GOLD[5] if (x + seed) % 5 == 0 else OLD_GOLD[4])
        t.set(x, 1, OLD_GOLD[3])
        t.set(x, 2, OLD_GOLD[1])
        for y in range(3, 8):
            t.set(x, y, STONE[1])
    return t.image()


UNDERSIDES = {
    # name: (minimap colour, picture of seed, how many)
    "Duat Underside Rock": ("0x1A2032", masonry, 6),
    "Duat Underside Rim": ("0x2C3550", frieze, 4),
    "Duat Underside Lip": ("0x8E7238", lip, 2),
    "Duat Underside Glyph": ("0x2A6E78", glyphs, 4),
    "Duat Underside Keel": ("0x1A2032", keel, 2),
    "Duat Underside Lamp": ("0xF0D088", lamp, 2),
}


def underside_tiles(name):
    _, fn, n = UNDERSIDES[name]
    out = []
    for i in range(n):
        p = fn(i)
        out.append(p if isinstance(p, Image.Image) else p.image())
    return out
