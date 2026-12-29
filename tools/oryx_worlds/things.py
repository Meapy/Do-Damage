"""What stands about in Oryx's Sanctuary, Inferno and Elysium, and what flies there: banners, torches, treasure, the
stars and orbs of the last fight, clouds and palms; and the shots. All from their own pictures at twice the detail.

THINGS: an object's name -> (cell size, [(source sheet, index), ...], painter): one picture for each look it has, in
the order its XML has them (its own or its RandomTexture's, its Animation's frames, its AltTextures)."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.lift import CLEAR, along, finer, lit, lum, mix, rgb, shade

from . import court, grove

AZURE = ("#ffffff", "#c8f8ff", "#78e4ff", "#3a9ce8", "#1c4c9c")
SUN = ("#ffffff", "#fff6c8", "#ffe07c", "#e8a830", "#9c6414")
EMBER = ("#fff8c0", "#ffe040", "#ff9a1c", "#e84a10", "#8a1a0a")
VIOLET = ("#ffffff", "#ecd8ff", "#b48cff", "#7044e0", "#34187c")
FLAMES = {"O3": VIOLET, "O4": EMBER, "O5": AZURE, "violet": VIOLET}


def solid(im):
    return np.array(im)[..., 3] > 0


IRON = ("#0c0c14", "#24242f", "#444454", "#74748a", "#b0b0c8")
BRACKET = ("  .sdhhhhds.    ", "  .dssssssd.    ", "   .sdssds.     ", "     .ds.       ", "      ..        ")


def flame(ramp, metal=IRON):
    """A torch: an iron cup, and its fire in four frames, a tongue that bends, a spark or two let go."""
    def paint(src, k):
        out = Image.new("RGBA", (16, 16), CLEAR)
        rnd = random.Random(3)
        for y in range(5):
            for x in range(16):
                ch = BRACKET[y][min(15, x)]
                if ch != " ":
                    out.putpixel((x + 1 if x < 15 else 15, y + 11), rgb(metal[".sdh".index(ch) + (ch == "h")]) + (255,))
        for y in range(12):
            t = (11 - y) / (9.6 + 1.6 * math.sin(k * math.pi / 2))
            if t > 1:
                continue
            mid = 7.5 + 1.7 * t * math.sin(t * 3.2 + k * math.pi / 2)
            half = 3.6 * (1 - t) ** .62 * min(1, .55 + t * 2.6)
            for x in range(16):
                d = abs(x - mid) / max(.7, half)
                if d <= 1:
                    v = d * 1.7 + t * 2.1
                    out.putpixel((x, y), rgb(ramp[max(0, min(4, int(v + .35)))]) + (255,))
        for j in range(3):
            y = int(6 - ((j * 4 + k * 2) % 7))
            x = int(7.5 + 3.6 * math.sin(j * 2.4 + k * .8) + rnd.random())
            if out.getpixel((x, y))[3] == 0:
                out.putpixel((x, y), rgb(ramp[1 + j % 3]) + (255,))
        return out
    return paint


def shiny(src, k):
    """Treasure: gold that shows its coins, a glint on the top of the heap."""
    im = lit(finer(src))
    d = im.load()
    rnd = random.Random(k * 7 + 1)
    ys, xs = np.nonzero(solid(im))
    for x, y in zip(xs, ys):
        p = d[int(x), int(y)]
        if p[0] > 150 and p[2] < 90 and rnd.random() < .16:
            d[int(x), int(y)] = mix(p, "#fff6c0" if rnd.random() < .55 else "#8a5208", .55) + (255,)
    top = sorted(zip(ys, xs))[len(ys) // 12]
    out = Image.new("RGBA", im.size, CLEAR)
    out.paste(im)
    star(out, int(top[1]), int(top[0]), 2, SUN)
    return out


def star(im, x, y, n, ramp):
    for k in range(n, 0, -1):
        for i, j in ((k, 0), (-k, 0), (0, k), (0, -k)):
            if 0 <= x + i < im.width and 0 <= y + j < im.height:
                im.putpixel((x + i, y + j), rgb(ramp[min(3, k)]) + (255,))
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), rgb(ramp[0]) + (255,))


def plain(src, k):
    return lit(finer(src))


HOUSES = {"G": 0, "D": 1, "L": 2, "B": 3, "O": 4}


# the five houses' arms, a letter a pixel: o the figure, . its shadow
ARMS = {
    "G": ("   oooooo   ", " oooooooooo ", " ooo.   .oo ", "ooo.        ", "ooo.  ooooo ", "ooo.  ooooo.", "ooo.    ooo.", " ooo.   ooo.", " oooooooooo.", "   oooooo.. "),
    "D": (" oo      oo ", "ooo.    .ooo", "ooo.     ooo", "oo.  oo   oo", "oo. oooo. oo", "oo. oooo. oo", "oo.  oo.  oo", "ooo.     ooo", "ooo.    .ooo", " oo.     oo."),
    "O": ("   oooooo   ", " ooo....ooo ", " oo.     oo.", "oo.      .oo", "oo.       oo", " oo.     oo.", " ooo.   ooo.", "   oo. oo.. ", "oooo.. oooo ", "oooo.  oooo."),
    "L": ("  ooo       ", "  ooo.      ", "  ooo.      ", "  ooo.      ", "  ooo.      ", "  ooo.      ", " .ooo.      ", "oooooooooo  ", "ooooooooooo.", " .......... "),
    "B": (" oooooooo   ", " ooo...ooo  ", " oo.    oo. ", " oo.   ooo. ", " oooooooo.  ", " ooo...oooo ", " oo.    ooo.", " oo.    ooo.", " oooooooooo.", " ........   "),
}
SILVER = ("#2c3048", "#646c90", "#a4aece", "#e4ecfc", "#ffffff")
GILT = ("#50220c", "#9c5210", "#dc9424", "#ffd458", "#fff8c4")
# each house's cloth, its figure and its fringe
CLOTHS = {
    "G": (("#4c2c08", "#8c5c10", "#c8941c", "#ecc440", "#fff090"), SILVER, SILVER),
    "D": (("#2c0410", "#640a18", "#a01420", "#d43428", "#ff8058"), GILT, GILT),
    "O": (("#08060e", "#16121f", "#282236", "#403854", "#6c6088"), ("#4c0408", "#8c0c10", "#d02418", "#ff5c30", "#ffc080"), GILT),
    "L": (("#080c38", "#101c6c", "#1c38ac", "#3c6ce0", "#90b8ff"), SILVER, SILVER),
    "B": (("#04200c", "#0c4418", "#187028", "#34a43c", "#90e478"), GILT, GILT),
}

MELT = ("#4a0c06", "#b02c08", "#f4741c", "#ffc848", "#fff8c8")
# the same five after years over the lava: the arms branded on, the foot burnt away and still alight
BURNT = {
    "G": ("#1c0c06", "#4c280c", "#8c5414", "#c88828", "#f4c860"), "D": ("#180406", "#440a0c", "#7c1410", "#b8301c", "#f07840"),
    "O": ("#060406", "#120b0e", "#22151a", "#3a262c", "#6c4a4c"), "L": ("#0c0818", "#231640", "#402868", "#684494", "#a884cc"),
    "B": ("#0c0e06", "#26300c", "#465414", "#747c20", "#b4b450"),
}



def hanging(house, burnt=False):
    """A house's banner: heavy cloth in folds from a rail with finials, bordered, its arms on it, a tasselled fringe and
    the weight that keeps it straight."""
    cloth, figure, fringe = CLOTHS[house] if not burnt else (BURNT[house], MELT, MELT)
    rail = GILT if not burnt else ("#0c0808", "#2a1a1a", "#583430", "#9c5c3c", "#f0a860")
    arms = ARMS[house]

    def paint(src, k):
        out = Image.new("RGBA", (64, 64), CLEAR)

        def put(x, y, ramp, t):
            out.putpixel((x, y), along(ramp, round(max(0, min(1, t)) * 8) / 8) + (255,))
        x0, y0, w = 20, 27, 25
        mid = x0 + w // 2
        for x in range(x0 - 3, x0 + w + 3):         # the rail
            for y in range(3):
                put(x, 24 + y, rail, (.78, .5, .16)[y] + .1 * (x % 6 == 0))
        for s in (-1, 1):
            e = mid + s * (w // 2 + 4)
            for i, j, t in ((0, 0, .9), (0, 1, .6), (0, -1, .95), (s, 0, .7), (0, 2, .25), (s, 1, .35)):
                put(e + i, 24 + j, rail, t)

        def fold(x, y):
            return math.sin((x - x0) * .78 + .5 + math.sin(y * .16) * .5)
        for x in range(x0, x0 + w):
            foot = 52 - round(abs(x - mid) * .34)
            if burnt:                               # what's left of it hangs in tatters
                ragged = foot + 1 - round(5.5 * abs(math.sin((x - x0) * .52 + ord(house)))) + round(2 * math.sin((x - x0) * 1.9))
                for y in range(y0, ragged):
                    up = ragged - 1 - y
                    side = min(x - x0, x0 + w - 1 - x)
                    t = .5 + .17 * fold(x, y) - .2 * (y < y0 + 2) + .07 * (y0 + 10 - y) / 12 - .26 * (side == 0)
                    if up < 2:
                        put(x, y, MELT, (.72 if up == 0 else .3) + .2 * fold(x, y))
                    else:
                        put(x, y, cloth, t - max(0, 7 - up) * .09 - .22 * (up == 2))
                        if side == 1:
                            put(x, y, rail, t + .1 - max(0, 7 - up) * .1)
                continue
            for y in range(y0, foot):
                t = .5 + .17 * fold(x, y) - .2 * (y < y0 + 2) + .07 * (y0 + 10 - y) / 12
                side = min(x - x0, x0 + w - 1 - x)
                if side == 1 or y == foot - 2:
                    put(x, y, fringe, t + .12)
                elif side in (0, 2) or y == foot - 3 or y == foot - 1:
                    put(x, y, cloth, t - .28)
                else:
                    put(x, y, cloth, t)
            n = 3 + (x - x0) % 3                    # threads
            for y in range(foot, foot + n):
                put(x, y, fringe, (.85 if (x - x0) % 3 == 1 else .5 if (x - x0) % 3 else .22) - (y - foot) * .08)
        for j, line in enumerate(arms):
            for i, ch in enumerate(line):
                x, y = mid - 6 + i, 31 + j
                if ch == "o":
                    top = j == 0 or arms[j - 1][i] != "o"
                    put(x, y, figure, (.95 if top else .7) + .1 * fold(x, y) - .02 * j)
                elif ch == ".":
                    put(x, y, cloth, .06)
        if burnt:
            rnd = random.Random(ord(house))
            for _ in range(7):                      # flakes of it still falling
                x, y = rnd.randint(x0, x0 + w), rnd.randint(51, 62)
                if not out.getpixel((x, y))[3]:
                    put(x, y, MELT, rnd.choice((.3, .55, .8)))
            return out
        for y in range(55, 63):                     # the cord and its weight
            for x in (-1, 0, 1):
                if y > 58 or x == 0:
                    if y < 62 or x == 0:
                        put(mid + x, y, fringe, .8 - .3 * (x + 1) - (.2 if y == 61 else 0))
        return out
    return paint


def bomb(src, k):
    """The Mad God's bomb: a red ball with an eye in it, looking, and a crown of iron spikes."""
    out = Image.new("RGBA", (16, 16), CLEAR)
    red = ("#ffd0b0", "#ff6c50", "#d82430", "#8c0c20", "#3c0412")
    for y in range(16):
        for x in range(16):
            u, v = x - 7.5, y - 9
            r = math.hypot(u, v)
            if r <= 6.4:
                t = math.hypot(u + 2.4, v + 2.8) / 9.5 * 4.6
                out.putpixel((x, y), rgb(red[max(0, min(4, int(t)))]) + (255,))
            if (u / 4.4) ** 2 + (v / 2.6) ** 2 <= 1:
                out.putpixel((x, y), rgb("#ffffff" if v < 1 else "#c8c4dc") + (255,))
            if math.hypot(u, v) <= 2.2:
                out.putpixel((x, y), rgb("#38c0ff" if v < 0 else "#1470d8") + (255,))
    for x, y in ((7, 8), (8, 8), (7, 9), (8, 9)):
        out.putpixel((x, y), rgb("#0c1020" if (x, y) != (7, 8) else "#ffffff") + (255,))
    for x, h in ((3, 3), (6, 1), (9, 1), (12, 3)):
        for y in range(h, h + 3):
            out.putpixel((x, y), rgb(IRON[4 if y == h else 3 if y == h + 1 else 2]) + (255,))
            if x + 1 < 16:
                out.putpixel((x + 1, y), rgb(IRON[2 if y == h else 1]) + (255,))
    return out


def glimmer(ramp, own=None):
    """One of the Firmament's stars: four long points and four short, lit from inside."""
    def paint(src, k):
        out = Image.new("RGBA", (32, 32), CLEAR)
        for y in range(32):
            for x in range(32):
                u, v = x - 15.5, y - 15.5
                r, a = math.hypot(u, v), math.atan2(v, u)
                reach = 5.4 + 7.6 * abs(math.cos(2 * a)) ** 9 + 3.0 * abs(math.sin(2 * a)) ** 7
                if r <= reach:
                    q = r / reach * 2.7 + r * .085 - (.35 if u + v < 0 else 0)
                    out.putpixel((x, y), rgb(ramp[max(0, min(4, int(q)))]) + (255,))
        return out
    return paint


def orb(src, k):
    out = Image.new("RGBA", (32, 32), CLEAR)
    for y in range(32):
        for x in range(32):
            u, v = x - 15.5, y - 15.5
            r = math.hypot(u, v)
            if r <= 8.5:
                d = math.hypot(u + 2.6, v + 2.8) / 11
                out.putpixel((x, y), rgb(AZURE[max(0, min(4, int(d * 4.4)))]) + (255,))
            elif abs(math.hypot(u, v * 2.5) - 12.8) < 1.15 and not (v < 0 and abs(u) < 8.5):
                out.putpixel((x, y), rgb(SUN[1 if u < 0 else 2]) + (255,))
    return out


def element(src, k):
    """The Inferno's fires that circle: a ball of it with a dark heart."""
    out = Image.new("RGBA", (16, 16), CLEAR)
    for y in range(16):
        for x in range(16):
            u, v = x - 7.5, y - 8.5
            r, a = math.hypot(u, v), math.atan2(v, u)
            reach = 5.6 + 1.1 * math.sin(a * 5 + 1) + (1.6 if v < 0 else 0) * abs(math.cos(a * 2))
            if r <= reach:
                q = r / reach * 3.9 - (.5 if u + v < -2 else 0)
                out.putpixel((x, y), rgb(EMBER[max(0, min(4, int(q)))]) + (255,))
    return out


def ichor(src, k):
    im = lit(finer(src))
    ys, xs = np.nonzero(solid(im))
    m = len(xs) // 3
    star(im, int(xs[m]), int(ys[m]), 2, SUN)
    return im


def totem(src, k):
    """Oryx's staff on its plinth, the crystal alight."""
    im = lit(finer(src))
    d = im.load()
    for y in range(24):
        for x in range(64):
            p = d[x, y]
            if p[3] and p[2] > 180 and p[2] > p[0] + 12:
                d[x, y] = mix(p, "#e8fcff", .3) + (255,)
    star(im, 28, 7, 4, AZURE)
    star(im, 36, 16, 2, AZURE)
    return im


def still(paint):
    return lambda src, k: paint(src)


OBJ8, OBJ16, OBJ32 = ("oryxSanctuaryObjects%dx%d" % (n, n) for n in (8, 16, 32))
TORCH = [(OBJ8, 0x235)] + [(OBJ8, 0x235 + k) for k in range(4)]
THINGS = {
    "O3 Treasure Pile": (32, [(OBJ16, k) for k in range(0x11, 0x1e)], shiny),
    "O3 Wine Glass": (16, [(OBJ8, 0x5f)], plain),
    "O3C Torch Wall Flame": (16, TORCH, flame(FLAMES["O3"])),
    "O4C Torch Wall Flame": (16, TORCH, flame(FLAMES["O4"])),
    "O5C Torch Wall Flame": (16, TORCH, flame(FLAMES["O5"], GILT)),
    "O5C Violet Flame": (16, TORCH, flame(FLAMES["violet"], GILT)),
    "Infernal Element": (16, [(OBJ8, 0)], element),
    "Infernal Outer Element": (16, [(OBJ8, 0)], element),
    "Ascended Warden": (48, [(OBJ16, 0x160), (OBJ16, 0x163)], still(court.protector("O5"))),
    "Stilling Star": (32, [(OBJ8, 0)], glimmer(AZURE)),
    "Wounding Star": (32, [(OBJ8, 0)], glimmer(SUN)),
    "Swift Star": (32, [(OBJ8, 0)], glimmer(("#ffffff", "#ffffff", "#eef2fc", "#aab4dc", "#5c68a4"))),
    "Blighting Star": (32, [(OBJ8, 0)], glimmer(VIOLET)),
    "Halo Orb": (32, [(OBJ8, 0)], orb),
    "Elysian Cloud": (64, [(OBJ8, 0)], grove.cloud),
    "Elysian Cloudlet": (64, [(OBJ8, 0)], grove.cloud),
    "Divine Ichor": (32, [("elysium16x16", 0x0c)], ichor),
    "Ichor Sprite": (32, [("elysium16x16", 0x0d)], ichor),
    "Ascended Totem": (64, [("elysium32x32", 0)], totem),
    "Elysian Palm": (32, [("lofiObj4", k) for k in (0x10, 0x11, 0x12)], grove.palm),
    "Elysian Pillar": (64, [("ancientRuinsObjects16x16", k) for k in (4, 5, 6, 7)], grove.pillar),
}
for _k in (1, 2, 3):
    THINGS["O3 Protector %d" % _k] = (48, [(OBJ16, 0x15f + _k), (OBJ16, 0x163)], still(court.protector("O3")))
for _k in ("", " H"):
    THINGS["O3 Bomb Artifact" + _k] = (16, [("lofiChar8x8", 0xb4)], bomb)
for _h, _k in HOUSES.items():
    THINGS["O3 %s Banner" % _h] = (64, [(OBJ32, 0x10 + _k)], hanging(_h))
    THINGS["O4 %s Banner" % _h] = (64, [(OBJ32, 0x10 + _k)], hanging(_h, True))


# ------------------------------------------------------------------------------------------------
# shots: as they were, twice as fine, a dark edge and a bright heart to them

def shot(src):
    im = finer(src)
    a = np.array(im)
    m = a[..., 3] > 0
    pad = np.pad(m, 1)
    d = ndimage.distance_transform_edt(pad)[1:-1, 1:-1]
    top = [lum(p) for p in a[m]]
    bright = np.percentile(top, 80)
    out = a.copy()
    for y, x in zip(*np.nonzero(m)):
        p = tuple(int(v) for v in a[y, x])
        if d[y, x] <= 1.01:
            q = shade(p, -.2 if lum(p) > 60 else .12)
        elif d[y, x] >= 2.2 and lum(p) >= bright - 8:
            q = mix(p, "#ffffff", .5 if bright > 110 else .18)
        else:
            q = p[:3]
        out[y, x] = q + (255,)
    return Image.fromarray(out)


def light_of(im):
    """The colour it throws on the floor: its strongest one."""
    a = np.array(im).astype(float)
    p = a[a[..., 3] > 0][:, :3]
    w = (p.max(1) - p.min(1)) + 12
    c = (p * w[:, None]).sum(0) / w.sum()
    return tuple(int(v) for v in np.clip(c * (235 / max(1, c.max())), 0, 255))
