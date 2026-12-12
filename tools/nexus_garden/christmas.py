"""The Nexus islands at Christmas (tools/build_nexus_christmas.py): the art the snowed-in copy of
the islands needs beside theirs.

- Grounds: snow (with a blade of grass poking through here and there), deeper snow in the woods
  with blue shadows, the spawn's pond frozen into ice, and every other ground of the islands
  frosted (`frosted`: snow lodged in its joints and dusted over it, `snowcapped_face` a cap of
  snow along the top of its side).
- Firs, plain or hung with baubles and lights that twinkle (three frames), from a sapling to a
  grand one; and the Great Christmas Tree where the elder cherry stands, a 3D model as the
  garden's buildings are (`great_tree_model`: seven tiers of snowy boughs eleven tiles tall,
  baubles, tinsel, twinkling lights, a shining star and presents round its foot).
- Snowmen, presents, candy canes, holly and drifts of snow.
- `snowcap`: any of the garden's sprites with snow settled on whatever faces up.

Palette and pixel rules as the garden's (nexus_garden.px): ramps dark to light, lit from the upper
left, dithered, no pure black."""
import math

from .px import canvas, dither, get, hash2, hexc as C, mix, picture, put, sphere_light, tile
from .sprites import BARK, edge

# --- palettes ------------------------------------------------------------------------------------

SNOW = [C("#5a6894"), C("#7686b4"), C("#98a8d0"), C("#bccae6"), C("#dce6f6"), C("#f4f8ff"), C("#ffffff")]
ICE = [C("#3a6c9a"), C("#5a90bc"), C("#80b4d8"), C("#a8d4ee"), C("#cceaf8"), C("#eef9ff")]
FIR = [C("#0c2420"), C("#13332a"), C("#1b4434"), C("#25583e"), C("#336e4a"), C("#4a8a5a")]
GRASS = [C("#2c4a2a"), C("#3e6436"), C("#56804a")]
RED = [C("#5a0e14"), C("#8a1620"), C("#bc2630"), C("#e04a48"), C("#ff8a80")]
GREEN = [C("#0e3a20"), C("#16562c"), C("#22763c"), C("#3c9a52"), C("#7cd08a")]
GOLD = [C("#6a4210"), C("#9a6a18"), C("#cc9a26"), C("#f2c84a"), C("#fff0a0")]
BLUE = [C("#14205a"), C("#22348a"), C("#3454bc"), C("#5a82e4"), C("#a8c4ff")]
SILVER = [C("#4e5466"), C("#727a8e"), C("#9aa2b4"), C("#c8ceda"), C("#f4f6fa")]
PURPLE = [C("#3a1452"), C("#5a2278"), C("#7e38a4"), C("#a65cd0"), C("#d6a2f4")]
COAL = [C("#1a1620"), C("#2c2834"), C("#46404e")]
CARROT = [C("#8a3a10"), C("#d46420"), C("#ff9a40")]
WOOL = [C("#5a0e14"), C("#a81e28"), C("#e04040")]
# the lights' colours, each cycling to the next frame to frame
BULBS = [C("#ff4a4a"), C("#ffd84a"), C("#4aff8a"), C("#5ab8ff"), C("#ff7ae0")]
BAUBLES = [RED, GOLD, BLUE, SILVER, PURPLE]


def _n(x, y, seed, k=0):
    return hash2(x + k * 17, y + k * 31, seed)


def lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


# --- grounds (8 by 8) ----------------------------------------------------------------------------

def snow(grass=0.0, deep=False):
    """Fresh snow: soft drifts in two shades, lit from the upper left, a sparkle here and there;
    `grass` of its pixels a blade poking through; deeper snow (the woods) bluer, in shadow."""
    def painter(seed):
        def px(x, y):
            # soft drifts: blotches at two scales, no pattern the eye can follow across tiles
            v = 0.66 + 0.14 * (_n(x // 4, y // 3, seed, 1) - 0.5) + 0.12 * (_n(x // 2, y // 2, seed, 2) - 0.5)
            if deep:
                v -= 0.16
            if _n(x, y, seed, 3) > 0.965:
                return SNOW[6]
            if grass and _n(x, y, seed, 4) < grass:
                return GRASS[2] if _n(x, y - 1, seed, 4) < grass else GRASS[1]
            if grass and _n(x, y + 1, seed, 4) < grass:
                return GRASS[0]        # the blade's root, in a dimple of snow
            return dither(SNOW, v, x, y)
        return tile(px)
    return painter


def ice(seed):
    """The pond frozen: clear blue ice with pale streaks, white cracks across it and glints."""
    def px(x, y):
        v = 0.55 + 0.12 * math.sin((x * 0.5 - y * 0.35) * 0.9 + seed * 2.3) + 0.2 * (_n(x // 3, y // 2, seed, 1) - 0.5)
        # a crack: a jagged line across one tile in three
        if seed % 3 == 0 and abs((x + seed) % 8 - (y * 0.8 + _n(y, 0, seed, 2) * 2.0)) < 0.5:
            return ICE[5]
        if _n(x, y, seed, 3) > 0.95:
            return SNOW[6]
        return dither(ICE, v, x, y)
    return tile(px)


def frosted(painter, amount=0.12):
    """Another ground's picture under a dusting of snow: its darkest pixels (the joints between
    stones and planks, the shadows) filled with snow, and `amount` of the rest dusted white."""
    def out(seed):
        img = painter(seed).convert("RGBA")
        lums = sorted(lum(img.getpixel((x, y))) for y in range(img.height) for x in range(img.width))
        dark = lums[len(lums) // 5]
        for y in range(img.height):
            for x in range(img.width):
                c = img.getpixel((x, y))
                if lum(c) <= dark and _n(x, y, seed, 7) < 0.5:
                    img.putpixel((x, y), SNOW[4] + (255,))
                elif _n(x, y, seed, 8) < amount:
                    img.putpixel((x, y), (SNOW[5] if _n(x, y, seed, 9) < 0.6 else SNOW[3]) + (255,))
        return img
    return out


def snowcapped_face(painter):
    """A ground's side under the snow on top of it: two rows of snow, drips hanging below."""
    def out(seed):
        img = painter(seed).convert("RGBA")
        for x in range(img.width):
            img.putpixel((x, 0), SNOW[6] + (255,))
            img.putpixel((x, 1), (SNOW[4] if _n(x, 1, seed) < 0.8 else SNOW[2]) + (255,))
            if _n(x, 2, seed, 1) < 0.35:
                img.putpixel((x, 2), SNOW[3] + (255,))
        return img
    return out


# --- snow on things ------------------------------------------------------------------------------

def snowcap(img, seed=5, depth=2):
    """`img` with snow settled on it: on every pixel with open sky above it, and down to `depth`
    pixels below that where the shape is wide enough to hold it; lit on its left, blue in shade."""
    out = img.copy()
    w, h = img.size
    for x in range(w):
        for y in range(h):
            if not img.getpixel((x, y))[3] or (y > 0 and img.getpixel((x, y - 1))[3]):
                continue
            # a surface facing up: how flat it is (its neighbours' tops near the same row)
            flat = sum(1 for dx in (-1, 1) if get(img, x + dx, y)[3] or get(img, x + dx, y + 1)[3])
            d = 1 + (1 if flat == 2 and depth > 1 and _n(x, y, seed) < 0.7 else 0)
            for k in range(d):
                if y + k < h and img.getpixel((x, y + k))[3]:
                    shade = 6 if x < w * 0.45 else 5 if x < w * 0.7 else 4
                    put(out, x, y + k, SNOW[shade - 2 * k])
    return out


# --- firs ----------------------------------------------------------------------------------------

def fir(size, seed, deco=0, frame=0, tiers=None, foot_pad=0):
    """A fir in snow: a trunk, `tiers` of drooping boughs each wider than the one over it, lit
    from the left, snow on each tier's shoulders and the tips. `deco` 1 hangs baubles on it and a
    string of lights whose colours step on with `frame`, 2 a star on top as well."""
    img = canvas(size)
    s = size / 32.0
    cx = size / 2 - 0.5
    foot = size - 1 - foot_pad
    trunk_h = max(2, int(round(3 * s)))
    body = foot - trunk_h + 1
    top = max(1, int(round((3 if deco >= 2 else 1) * s)))
    n = tiers or (3 if size <= 16 else 4 if size <= 32 else 5 if size <= 48 else 8)
    base = size * 0.42
    owner = {}
    # the trunk
    tw = max(1.0, 1.6 * s)
    for y in range(body - 2, foot + 1):
        for x in range(size):
            dx = x - cx
            if abs(dx) <= tw:
                put(img, x, y, dither(BARK, 0.65 - 0.5 * (dx + tw) / (2 * tw), x, y))
    # the tiers from the bottom up, so each covers the top of the one under it
    spans = []
    for i in range(n):
        t0 = top + (body - top) * (i / n) * 0.92
        t1 = top + (body - top) * ((i + 1) / n)
        w1 = base * (0.28 + 0.72 * ((i + 1) / n))
        w0 = w1 * 0.18 if i == 0 else base * (0.28 + 0.72 * (i / n)) * 0.55
        spans.append((t0, t1, w0, w1))
    for i in reversed(range(n)):
        t0, t1, w0, w1 = spans[i]
        for y in range(int(t0), int(t1 + 3 * s) + 1):
            for x in range(size):
                dx = x - cx
                f = (y - t0) / max(1.0, t1 - t0)
                hw = w0 + (w1 - w0) * min(1.0, f)
                if s > 1:
                    # a big tree's sides are ragged with sprigs, not ruled lines
                    hw *= 1 + 0.06 * math.sin(y * 0.8 + i) + 0.05 * (_n(y // 2, i, seed, 5) - 0.5)
                if abs(dx) > hw:
                    continue
                # the boughs' lower edge droops toward their tips and is ragged; on a big tree,
                # scalloped into the boughs' ends
                edge_y = t1 + 1.6 * s * (abs(dx) / max(1.0, w1)) ** 2 - (1 if _n(int(x / max(1, s)), i, seed, 1) > 0.55 else 0)
                if s > 1:
                    bough = 2.4 * s
                    edge_y -= 0.9 * s * abs(math.sin((dx + i * 3.1) / bough * math.pi)) + s * 0.6 * _n(int(x // s), i, seed, 6)
                if y > edge_y:
                    continue
                v = 0.25 + 0.55 * min(1.0, f) - 0.32 * dx / max(1.0, hw) + 0.08 * (_n(x, y, seed, 2) - 0.5)
                put(img, x, y, dither(FIR, v, x, y))
                owner[(x, y)] = i
    edge(img, FIR)
    # snow on each tier's shoulders: wherever the sky, or the tier above, is over a bough
    snowy = canvas(size)
    for (x, y), i in owner.items():
        above = owner.get((x, y - 1))
        if above is None or above < i:
            d = (max(1, int(round(1.5 * s))) if s <= 1.5 else 2 + int(_n(x // 2, y, seed, 3) * 3)) + (1 if _n(x, y, seed, 3) < 0.4 else 0)
            for k in range(d):
                if owner.get((x, y + k)) == i:
                    dx = x - cx
                    shade = 6 if dx < -size * 0.08 else 5 if dx < size * 0.12 else 4
                    put(snowy, x, y + k, SNOW[max(2, shade - (1 if k == d - 1 else 0))])
    img.alpha_composite(snowy)
    if deco:
        decorate_fir(img, owner, spans, cx, size, seed, frame, deco)
    return img


def bauble(img, x, y, r, ramp):
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            light = sphere_light(dx, dy, r + 0.4)
            if light is not None:
                put(img, x + dx, y + dy, ramp[min(len(ramp) - 1, int(light * (len(ramp) - 0.01)))])
    if r >= 2:
        put(img, x - r // 2, y - r // 2, ramp[-1])
        put(img, x, y - r - 1, GOLD[2])          # its cap


def bulb(img, x, y, colour, big):
    put(img, x, y, colour)
    if big:
        # a lit bulb two pixels across, its heart white-hot, the boughs round it in its glow
        for dx, dy in ((-1, -1), (2, -1), (-1, 2), (2, 2), (0, -1), (1, -1), (-1, 0), (-1, 1), (2, 0), (2, 1), (0, 2), (1, 2)):
            c = get(img, x + dx, y + dy)
            if c[3]:
                put(img, x + dx, y + dy, mix(c, colour, 0.35 if abs(dx - 0.5) + abs(dy - 0.5) > 2 else 0.55))
        for dx, dy in ((1, 0), (0, 1), (1, 1)):
            put(img, x + dx, y + dy, colour)
        put(img, x, y, mix(colour, (255, 255, 255), 0.6))


def star(img, cx, cy, r, frame):
    """A five-pointed star, gold, brighter and with rays on its shining frame."""
    pts = []
    for k in range(10):
        a = -math.pi / 2 + k * math.pi / 5
        rr = r if k % 2 == 0 else r * 0.45
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            if _inside(pts, x + 0.5, y + 0.5):
                v = 0.85 - 0.4 * (x - cx + y - cy) / max(1.0, r) * 0.5
                if frame == 1:
                    v += 0.15
                put(img, x, y, dither(GOLD, v, x, y))
    if frame == 1 and r >= 3:
        for k in range(1, int(r * 0.9) + 2):
            for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
                if not get(img, int(cx) + dx * (int(r) + k), int(cy) + dy * (int(r) + k))[3]:
                    put(img, int(cx) + dx * (int(r) + k), int(cy) + dy * (int(r) + k), GOLD[4] if k < r * 0.5 else GOLD[3])


def _inside(poly, px, py):
    hit = False
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        if (y0 > py) != (y1 > py) and px < x0 + (py - y0) * (x1 - x0) / (y1 - y0):
            hit = not hit
    return hit


def decorate_fir(img, owner, spans, cx, size, seed, frame, deco):
    s = size / 32.0
    big = size >= 48
    # garlands of tinsel swagged across the bigger trees' tiers
    if size >= 48:
        for i, (t0, t1, w0, w1) in enumerate(spans):
            if i == 0:
                continue
            for x in range(size):
                dx = x - cx
                hw = (w0 + w1) / 2
                if abs(dx) > hw * 0.95:
                    continue
                y = int(t0 + (t1 - t0) * 0.45 + (t1 - t0) * 0.3 * (1 - (dx / hw) ** 2) + 0.5)
                for k in range(max(1, int(s * 0.5))):
                    if owner.get((x, y + k)) == i:
                        put(img, x, y + k, GOLD[4] if (x + frame) % 3 == 0 else GOLD[3] if dx < 0 else GOLD[2])
    # baubles near the tips, lights strung between
    r = 1 if size <= 32 else 2 if size <= 48 else 3
    k = 0
    for i, (t0, t1, w0, w1) in enumerate(spans):
        count = max(2, int((w1 * 2) / (7 * max(1.0, s * 0.8))))
        for j in range(count):
            fx = (j + 0.5 + 0.3 * (_n(i, j, seed, 4) - 0.5)) / count
            x = int(cx - w1 * 0.85 + fx * w1 * 1.7)
            y = int(t1 - (1 + r) - _n(j, i, seed, 5) * (t1 - t0) * 0.35)
            if owner.get((x, y)) == i:
                bauble(img, x, y, r, BAUBLES[(i * 3 + j * 7 + seed) % len(BAUBLES)])
        lights = max(3, int(count * 1.6))
        for j in range(lights):
            fx = (j + 0.5) / lights
            hw = w0 + (w1 - w0) * 0.6
            x = int(cx - hw + fx * hw * 2)
            y = int(t0 + (t1 - t0) * (0.25 + 0.5 * fx) + _n(j, i, seed, 6) * 2)
            if owner.get((x, y)) is not None:
                bulb(img, x, y, BULBS[(k + frame) % len(BULBS)], big)
            k += 1
    if deco >= 2:
        star(img, int(cx + 0.5), int(spans[0][0] - 0.5 * s), max(2, int(3.2 * s)), frame % 2)


# --- the other things in the snow ----------------------------------------------------------------

def present_box(img, x0, y0, w, h, box, ribbon):
    """A wrapped box: lit top, darker front, a ribbon round it both ways and a bow on top."""
    lid = max(2, h // 3)
    mid = x0 + w // 2
    for y in range(y0, y0 + h):
        for x in range(x0, x0 + w):
            on_top = y < y0 + lid
            v = (0.8 if on_top else 0.5) - 0.3 * (x - x0) / max(1, w - 1)
            ramp = ribbon if x == mid or (on_top and y == y0 + lid // 2) or (not on_top and w > 8 and x == mid + 1) else box
            put(img, x, y, dither(ramp, v, x, y))
    for x in range(x0, x0 + w):
        put(img, x, y0 + lid, box[0])
    # the bow: two loops either side of a knot
    by = y0 - 1
    for dx, dy in ((-2, 0), (-1, -1), (-2, -1), (1, -1), (2, 0), (2, -1)):
        put(img, mid + dx, by + dy, ribbon[3] if dx < 0 else ribbon[2])
    put(img, mid, by, ribbon[4])
    edge(img, box)


def present(colours, seed):
    img = canvas(16)
    box, ribbon = colours
    w = 9 + int(_n(seed, 0, 3) * 3)
    h = 7 + int(_n(seed, 1, 3) * 3)
    present_box(img, 8 - w // 2, 15 - h, w, h, box, ribbon)
    return img


def present_pile(seed):
    img = canvas(16)
    present_box(img, 1, 8, 8, 7, RED, GOLD)
    present_box(img, 8, 9, 7, 6, BLUE, SILVER)
    present_box(img, 4, 3, 7, 5, GREEN, RED)
    return img


def snowman(seed):
    """A snowman, 16 by 16: three balls of snow, coal eyes and buttons, a carrot nose, a scarf,
    stick arms and a hat (a top hat or a red bobble hat)."""
    img = canvas(16)
    for cy, r in ((12.0, 3.6), (7.6, 2.8), (4.0, 2.2)):
        for y in range(16):
            for x in range(16):
                light = sphere_light(x + 0.5 - 8, y + 0.5 - cy, r)
                if light is not None:
                    put(img, x, y, dither(SNOW, 0.25 + 0.75 * light, x, y))
    # stick arms
    for x, y in ((4, 7), (3, 6), (2, 5), (2, 4), (11, 7), (12, 6), (13, 5), (14, 5)):
        put(img, x, y, BARK[2])
    edge(img, SNOW)
    for x, y in ((7, 3), (9, 3), (8, 7), (8, 9), (8, 11), (8, 13)):
        put(img, x, y, COAL[1])
    put(img, 9, 4, CARROT[1])
    put(img, 10, 4, CARROT[2])
    # the scarf
    for x in range(6, 11):
        put(img, x, 6, WOOL[2] if x < 9 else WOOL[1])
    put(img, 10, 7, WOOL[1])
    put(img, 10, 8, WOOL[0])
    if seed % 2:
        # a top hat
        for x in range(5, 12):
            put(img, x, 2, COAL[1])
        for y in (0, 1):
            for x in range(6, 11):
                put(img, x, y, COAL[2] if x < 8 else COAL[1])
        for x in range(6, 11):
            put(img, x, 1, RED[2])
    else:
        # a bobble hat
        for y, x0, x1 in ((2, 6, 10), (1, 7, 9)):
            for x in range(x0, x1 + 1):
                put(img, x, y, RED[3] if x < 8 else RED[2])
        put(img, 8, 0, SNOW[6])
    return img


def candy_cane(seed):
    """A candy cane stuck in the snow: red and white stripes, its hook to the right."""
    img = canvas(16)
    path = [(7, y) for y in range(15, 4, -1)] + [(7, 4), (8, 3), (9, 3), (10, 3), (11, 4), (11, 5), (11, 6)]
    for i, (x, y) in enumerate(path):
        red = (i // 2) % 2 == 0
        for dx in (0, 1):
            if path[min(i, len(path) - 1)][0] == 7 or y >= 4:
                c = (RED[2] if dx == 0 else RED[1]) if red else (SNOW[6] if dx == 0 else SNOW[4])
                put(img, x + dx, y, c)
    edge(img, RED)
    # snow round its foot
    for x in range(5, 11):
        put(img, x, 15, SNOW[5] if x < 8 else SNOW[4])
    return img


def holly(seed):
    """A holly bush: dark spiky leaves, clusters of red berries, snow on top."""
    img = canvas(16)
    for y in range(16):
        for x in range(16):
            light = sphere_light(x + 0.5 - 8, (y + 0.5 - 10) * 1.3, 6.2)
            if light is not None and _n(x, y, seed) > 0.08:
                put(img, x, y, dither(GREEN[:4], 0.15 + 0.8 * light + 0.15 * (_n(x // 2, y // 2, seed, 1) - 0.5), x, y))
    edge(img, GREEN)
    for k in range(5):
        x = 4 + int(_n(k, 0, seed, 2) * 8)
        y = 7 + int(_n(k, 1, seed, 2) * 6)
        for dx, dy in ((0, 0), (1, 0), (0, 1)):
            if get(img, x + dx, y + dy)[3]:
                put(img, x + dx, y + dy, RED[3] if (dx, dy) == (0, 0) else RED[2])
    return snowcap(img, seed)


def xp_duck(frame):
    """The XP duck at Christmas, 8 by 8: the garden's mallard (extras.duck) in a Santa hat and a red
    scarf, waddling on the frozen pond, its orange feet showing on the ice. Frame 0 stands, 1 steps
    (the other foot, the hat's bobble swung), 2 pecks at the ice."""
    pal = {"g": C("#1e6a3a"), "w": SNOW[5], "b": C("#8a6a4a"), "B": C("#b48a5e"),
           "y": C("#f2b030"), "k": C("#1a1418"), "W": C("#d8d0c4"),
           "r": RED[2], "R": RED[1], "s": SNOW[4], "o": CARROT[1]}
    rows = [
        "...wrr..",
        "....ss..",
        "....gkyy",
        "...Rrg..",
        ".BbbbB..",
        "bBBbbWb.",
        ".bbbbb..",
        "..o..o..",
    ]
    if frame == 1:
        rows = ["....rrw.", "....ss..", "....gkyy", "...Rrg..", ".BbbbB..", "bBBbbWb.", ".bbbbb..", "...o.o.."]
    if frame == 2:
        rows = ["........", "...wrr..", "....ss..", "....gk..", ".BbbRryy", "bBBbbWb.", ".bbbbb..", "..o..o.."]
    return picture(rows, pal, 8, 8)


def snow_drift(seed):
    """A small drift of snow on the ground, 8 by 8, walked through."""
    img = canvas(8)
    for y in range(8):
        for x in range(8):
            light = sphere_light(x + 0.5 - 4, (y + 0.5 - 6) * 1.8, 3.4 + _n(seed, 0, 1) * 0.5)
            if light is not None:
                put(img, x, y, dither(SNOW[2:], 0.3 + 0.7 * light, x, y))
    return img


# --- the Great Christmas Tree, in 3D -------------------------------------------------------------
# A model as the garden's buildings are (nexus_garden.models: units are tiles, z up, its texture
# 128 by 128). The client draws a model's faces lowest first (by their lowest corner), skipping
# those facing away, with no depth buffer. So the tree is built bottom up as whorls of separate
# boughs round the trunk, each whorl drawn over the one below: every bough a ridged branch
# reaching out from the trunk and drooping to its tip, its two sides lit differently, snow heaped
# along its top. A dark core inside each whorl fills the gaps between its boughs (its foot just
# below their tips, so it's drawn first). A bough's sides fall steeply from its ridge so that
# their lowest corner, which places them in the draw order, stays under the next whorl's tips.
# What hangs on the tree is flat decals just off a bough
# (lights) or hanging from its tip (baubles, tinsel).

T_BOUGH = [(32 * k, 0, 32 * k + 32, 40) for k in range(4)]   # a bough's side: edge to ridge, root to tip
T_BARK = (0, 40, 16, 56)
T_CORE = (16, 40, 80, 56)          # the shadowed needles inside a whorl
T_BAUBLES = [(16 * k, 56, 16 * k + 16, 72) for k in range(5)]     # round, on clear ground
T_LIGHTS = [(80 + 8 * k, 56, 88 + 8 * k, 64) for k in range(5)]    # a bulb with its glow
T_TINSEL = (0, 72, 64, 76)
T_STAR = (64, 72, 80, 80)
T_PRESENT_SIDE = [(16 * k, 80, 16 * k + 16, 96) for k in range(4)]
T_PRESENT_TOP = [(64 + 16 * k, 80, 80 + 16 * k, 96) for k in range(4)]
PRESENT_COLOURS = [(RED, GOLD), (GREEN, RED), (BLUE, SILVER), (PURPLE, GOLD)]

# the whorls, bottom up: how many, the lowest's tips, the rise between whorls, how far a whorl's
# boughs fall from the trunk to their tips, and the lowest's reach (tiles)
WHORLS, WHORL_FOOT, WHORL_RISE, WHORL_FALL, REACH = 10, 0.75, 0.86, 1.45, 5.0
MID = 0.5                          # where along a bough it's widest (the rest of it tapers to its tip)


def tree_texture():
    from PIL import Image
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))

    def region(rect, fn):
        u0, v0, u1, v1 = rect
        for y in range(v0, v1):
            for x in range(u0, u1):
                c = fn(x - u0, y - v0, u1 - u0, v1 - v0)
                if c is not None:
                    put(img, x, y, c)

    def bough(k):
        def px(x, y, w, h):
            # u: the bough's edge (0) to its ridge (w); v: its root (0) to its tip (h)
            u, v = (x + 0.5) / w, (y + 0.5) / h
            # snow heaped along the ridge, deepest a little past the middle and over the tip
            lump = 0.12 * math.sin(v * 9 + k * 1.3) + 0.1 * (_n(y // 3, k, 61) - 0.5)
            cover = 0.85 * max(0.0, math.sin(math.pi * min(1.0, max(0.0, (v - 0.08) / 0.84)))) ** 0.55 + lump - 0.04
            edge_at = 1 - cover
            if u > edge_at:
                depth = (u - edge_at) / max(0.05, cover)
                if depth < 0.12:
                    return SNOW[3]        # its soft edge, in the shadow of the heap
                if _n(x, y, 62 + k) > 0.93:
                    return SNOW[4]
                return SNOW[6] if depth > 0.55 and (x + y) % 7 else SNOW[5]
            # needles: streaks slanting out to the edge, darker toward it
            streak = (x * 2 + y + k * 5) % 6 < 3
            t = 0.2 + 0.55 * (u / max(0.05, edge_at)) + (0.12 if streak else -0.05) + 0.1 * (_n(x, y, 63) - 0.5)
            if u < 0.1:
                t -= 0.2
            if _n(x, y, 64 + k) > 0.985:
                return SNOW[3]            # a fleck caught in the needles
            return dither(FIR, max(0.0, min(1.0, t)), x, y)
        return px
    for k, rect in enumerate(T_BOUGH):
        region(rect, bough(k))
    region(T_BARK, lambda x, y, w, h: dither(BARK, 0.35 + 0.4 * (x % 4 < 2) + 0.1 * (_n(x, y, 45) - 0.5), x, y))
    region(T_CORE, lambda x, y, w, h: SNOW[3] if _n(x, y, 65) > 0.95 else dither(FIR, 0.25 + 0.3 * _n(x, y, 66) + 0.12 * ((x * 2 + y) % 5 < 2), x, y))

    def ball(ramp):
        def px(x, y, w, h):
            light = sphere_light(x + 0.5 - w / 2, y + 0.5 - h / 2 - 0.5, w / 2 - 1.5)
            if light is None:
                if y < 2 and abs(x + 0.5 - w / 2) < 1.5:
                    return GOLD[3]    # its cap
                return None
            return ramp[min(len(ramp) - 1, int((0.15 + 0.85 * light) * (len(ramp) - 0.01)))]
        return px
    for rect, ramp in zip(T_BAUBLES, BAUBLES):
        region(rect, ball(ramp))

    def bulb(colour):
        def px(x, y, w, h):
            d = math.hypot(x + 0.5 - w / 2, y + 0.5 - h / 2)
            if d < 1.6:
                return mix(colour, (255, 255, 255), 0.55)
            if d < 2.6:
                return colour
            if d < 3.6:
                return mix(colour, (0, 0, 0), 0.35)
            return None
        return px
    for rect, colour in zip(T_LIGHTS, BULBS):
        region(rect, bulb(colour))
    region(T_TINSEL, lambda x, y, w, h: GOLD[4] if (x + y * 2) % 5 == 0 else GOLD[3] if y < 2 else GOLD[2])
    region(T_STAR, lambda x, y, w, h: GOLD[4] if _n(x, y, 46) < 0.35 else GOLD[3])
    for k, (box, ribbon) in enumerate(PRESENT_COLOURS):
        def side(x, y, w, h, box=box, ribbon=ribbon):
            if abs(x - w // 2) < 2:
                return ribbon[3] if x < w // 2 else ribbon[2]
            return dither(box, 0.6 - 0.25 * y / h, x, y)

        def top(x, y, w, h, box=box, ribbon=ribbon):
            if abs(x - w // 2) < 2 or abs(y - h // 2) < 2:
                return ribbon[4] if abs(x - w // 2) < 2 and abs(y - h // 2) < 2 else ribbon[3]
            return dither(box, 0.8, x, y)
        region(T_PRESENT_SIDE[k], side)
        region(T_PRESENT_TOP[k], top)
    return img


def _sub(a, b):
    return tuple(a[k] - b[k] for k in range(3))


def _add(a, b, s=1.0):
    return tuple(a[k] + b[k] * s for k in range(3))


def _unit(v):
    ln = math.sqrt(sum(c * c for c in v)) or 1.0
    return tuple(c / ln for c in v)


def _cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def great_tree_model():
    """The Great Christmas Tree: ten whorls of snow-laden boughs round a trunk, eleven tiles tall
    and ten across, each bough a ridged branch drooping to its tip with snow heaped along its
    top; baubles hanging from the tips, tinsel swagged between them, lights along the boughs that
    twinkle (`GlowTwinkle0` to `3`: the Rust client's model.rs), a gold star on top that shines,
    and presents round its foot. (mesh, texture)."""
    from .models import Mesh
    m = Mesh(128)
    img = tree_texture()
    m.box(-0.32, -0.32, 0, 0.32, 0.32, WHORL_FOOT + 0.9, T_BARK)
    # presents round its foot, under the lowest boughs and peeping out past them
    for k in range(9):
        a = k / 9 * math.tau + 0.3
        r = 3.0 + 2.3 * _n(k, 0, 51)
        s = 0.35 + 0.25 * _n(k, 1, 51)
        h = 0.3 + 0.22 * _n(k, 2, 51)
        x, y = math.cos(a) * r, math.sin(a) * r
        c = k % 4
        m.box(x - s, y - s, 0, x + s, y + s, h, T_PRESENT_SIDE[c], top=T_PRESENT_TOP[c])

    def decal(centre, across, down, half, uv, mat=None):
        corner = lambda sa, sd: tuple(centre[k] + across[k] * half * sa + down[k] * half * sd for k in range(3))
        normal = _cross(down, across)
        m.quad(corner(-1, -1), corner(1, -1), corner(1, 1), corner(-1, 1), uv, _add(centre, normal, -1.0), mat)

    light = 0
    bauble = 0
    for i in range(WHORLS):
        top_share = i / (WHORLS - 1)
        zt = WHORL_FOOT + i * WHORL_RISE                    # where its tips droop to
        fall = WHORL_FALL * (1 - 0.35 * top_share)
        zr = zt + fall                                      # where it leaves the trunk
        reach = REACH * (1 - 0.86 * top_share ** 0.9)
        count = max(6, int(round(reach * 3.3)))
        turn = i * 0.61
        # the dark core, its foot just under the tips so it's drawn before the boughs
        core_r, core_z = reach * 0.86, zt - 0.12
        sides = max(8, count)
        sides *= 2
        ring = [(math.cos(j / sides * math.tau + turn) * core_r * (1.0 if j % 2 else 0.84),
                 math.sin(j / sides * math.tau + turn) * core_r * (1.0 if j % 2 else 0.84), core_z + (0.0 if j % 2 else 0.12))
                for j in range(sides)]
        apex = (0.0, 0.0, zr + 0.15)
        for j in range(sides):
            p, q = ring[j], ring[(j + 1) % sides]
            u0 = 16 + (j % 4) * 16
            m.face([apex, q, p], [(u0 + 8, 41), (u0 + 15, 55), (u0 + 1, 55)], (0.0, 0.0, core_z - 2))
        tips = []
        for j in range(count):
            a = (j + 0.35 * (_n(j, i, 71) - 0.5)) / count * math.tau + turn
            length = reach * (0.86 + 0.16 * _n(j, i, 72))
            droop = 0.18 * (_n(j, i, 73) - 0.5)
            ca, sa = math.cos(a), math.sin(a)
            out = (ca, sa, 0.0)
            side = (-sa, ca, 0.0)
            # half its width where it's widest: wide enough to overlap its neighbours
            width = max(0.4, math.tau * length * MID / count * 0.95)
            at = lambda r, z, s=0.0: (ca * r + side[0] * s, sa * r + side[1] * s, z)
            root_z = zr - 0.05
            # it falls slowly near the trunk and steeply toward its tip, as snow weighs it down
            mid_z = zr - fall * 0.45 + droop * 0.3
            tip_z = zt + droop
            ridge = 0.1 + 0.05 * reach / REACH
            root = at(0.18, root_z + 0.08)
            root_l, root_r = at(0.3, root_z - 0.12, -0.14), at(0.3, root_z - 0.12, 0.14)
            mid = at(length * MID, mid_z + ridge)
            mid_l, mid_r = at(length * MID, mid_z - 0.2, -width), at(length * MID, mid_z - 0.2, width)
            tip = at(length, tip_z)
            # its tip round and blunt, a spray of twigs rather than a point
            tip_l, tip_r = at(length * 0.9, tip_z + 0.03, -width * 0.6), at(length * 0.9, tip_z + 0.03, width * 0.6)
            tips.append((tip, a))
            k = (j + i) % len(T_BOUGH)
            u0, v0, u1, v1 = T_BOUGH[k]
            vm = v0 + (v1 - v0) * 0.62
            below = at(length * 0.5, mid_z - 2.0)
            # each side: edge (u0) to ridge (u1), root (v0) to tip (v1)
            m.face([root_l, root, mid, mid_l], [(u0 + 0.5, v0 + 0.5), (u1 - 0.5, v0 + 0.5), (u1 - 0.5, vm), (u0 + 0.5, vm)], below)
            m.face([root, root_r, mid_r, mid], [(u1 - 0.5, v0 + 0.5), (u0 + 0.5, v0 + 0.5), (u0 + 0.5, vm), (u1 - 0.5, vm)], below)
            uh = (u0 + u1) / 2
            m.face([mid_l, mid, tip, tip_l], [(u0 + 0.5, vm), (u1 - 0.5, vm), (u1 - 0.5, v1 - 0.5), (uh, v1 - 0.5)], below)
            m.face([mid, mid_r, tip_r, tip], [(u1 - 0.5, vm), (u0 + 0.5, vm), (uh, v1 - 0.5), (u1 - 0.5, v1 - 0.5)], below)
            # lights along its outer half, by the snow (further in, the next whorl covers it)
            if _n(j, i, 74) < 0.7:
                down_dir = _unit(_sub(tip, at(length * MID, mid_z)))
                for f, s in ((0.7 + 0.15 * _n(j, i, 75), 0.45 * (1 if j % 2 else -1)),):
                    g = (f - MID) / (1 - MID)
                    z_ridge = mid_z + ridge + (tip_z - mid_z - ridge) * g
                    z_edge = mid_z - 0.2 + (tip_z - mid_z + 0.2) * g
                    w = width * (1 - g)
                    c = at(length * f, z_ridge + (z_edge - z_ridge) * abs(s) + 0.06, s * w)
                    decal(c, side, down_dir, 0.1, T_LIGHTS[light % len(T_LIGHTS)], "GlowTwinkle%d" % (light % 4))
                    light += 1
            # a bauble hanging from about every other tip
            if (j + i) % 2 == 0 and reach > 1.2:
                size = 0.16 + 0.1 * reach / REACH
                facing = _unit((ca, sa, 1.1))
                down_dir = _unit(_cross(side, facing))
                if down_dir[2] > 0:
                    down_dir = tuple(-c for c in down_dir)
                centre = _add(at(length - 0.05, tip_z - size * 0.9), facing, 0.05)
                decal(centre, side, down_dir, size, T_BAUBLES[bauble % len(T_BAUBLES)])
                bauble += 1
        # tinsel swagged between the tips of every other whorl
        if i % 2 == 1 and i < WHORLS - 1:
            tips.sort(key=lambda t: t[1])
            for j in range(len(tips)):
                (p, a), (q, b) = tips[j], tips[(j + 1) % len(tips)]
                prev = None
                for s in range(7):
                    t = s / 6
                    c = tuple(p[k] + (q[k] - p[k]) * t for k in range(3))
                    ang = a + ((b - a) % math.tau) * t
                    c = (c[0] + math.cos(ang) * 0.12, c[1] + math.sin(ang) * 0.12, c[2] - 0.1 - 0.32 * math.sin(math.pi * t))
                    if prev:
                        w = 0.045
                        trunk = (0.0, 0.0, c[2])
                        m.quad((prev[0], prev[1], prev[2] + w), (c[0], c[1], c[2] + w), (c[0], c[1], c[2] - w),
                               (prev[0], prev[1], prev[2] - w), T_TINSEL, trunk)
                    prev = c
    # the leader: a spire of upturned twigs above the top whorl
    zs = WHORL_FOOT + (WHORLS - 1) * WHORL_RISE + WHORL_FALL * 0.65
    spire_top = zs + 1.1
    for j in range(6):
        a, b = j / 6 * math.tau, (j + 1) / 6 * math.tau
        r = 0.42
        p = (math.cos(a) * r, math.sin(a) * r, zs - 0.25)
        q = (math.cos(b) * r, math.sin(b) * r, zs - 0.25)
        u0 = T_BOUGH[j % 4][0]
        m.face([(0.0, 0.0, spire_top), p, q], [(u0 + 30, 2), (u0 + 2, 30), (u0 + 30, 30)], (0.0, 0.0, zs - 1))
    # the star: a five-pointed star of gold, two-sided, in four planes about the top
    sz = spire_top + 0.5
    for plane in range(4):
        a = plane * math.pi / 4
        ax, ay = math.cos(a), math.sin(a)
        pts = []
        for k in range(10):
            t = math.pi / 2 + k * math.pi / 5
            rr = 0.66 if k % 2 == 0 else 0.27
            pts.append((ax * math.cos(t) * rr, ay * math.cos(t) * rr, sz + math.sin(t) * rr))
        centre = (0.0, 0.0, sz)
        for k in range(10):
            p0, p1 = pts[k], pts[(k + 1) % 10]
            for side in (1, -1):
                away = (-ay * side, ax * side, sz)
                m.face([centre, p0, p1], [(72, 74), (65, 79), (79, 79)], away, "GlowTwinkle%d" % (plane % 2) if plane < 2 else "Glow")
    return m, img
