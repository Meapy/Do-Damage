"""The Mysterious One's family's gear at 16x16 (tools/build_black_between.py puts them on
blackBetween16x16; the client draws a 16x16 item at half size, as big as an 8x8 one, so these
have twice the detail of the game's 8x8 items). Drawn as the bosses are (bosses.py): shapes
rasterised and shaded from the upper left in four-tone ramps, then hand-placed details; the
client adds the outline.

Their colours are the family's: Aurel's gold, ivory and sky; Vesper's violets and magenta;
their father's night, stars and the rift between, violet and gold."""
import math

from black_between.bosses import Canvas, R, poly_mask, ell_mask

# Aurel: gold, ivory, the sky in his gems
GOLD = R("#6a4410", "#b07a1c", "#e8b034", "#ffe27a")
GOLD_HI = "#fff6c8"
IVORY = R("#8c8270", "#c8bca2", "#ece4d0", "#fffaf0")
SKY = R("#1c5c8a", "#3aa0d8", "#8ee8ff", "#e8fcff")
# Vesper: dusk violets, her magenta
VIOLET = R("#2a0e50", "#5a2a9a", "#9a50e0", "#d8a8ff")
MAGENTA = R("#6a0c6a", "#b4209a", "#ff5ad0", "#ffc8f0")
# their father: the night and the rift
NIGHT = R("#0a0716", "#18122e", "#2c2452", "#4a3e82")
RIFT = R("#140626", "#4a1680", "#a040e0", "#f0b0ff")
WHITE = "#ffffff"


def _px_line(cv, x0, y0, x1, y1, c, a=255):
    n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
    for i in range(n + 1):
        t = i / n
        cv.px(round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t), c, a)


def _bar(x0, y0, x1, y1, w0, w1=None):
    """A tapering bar's outline, from (x0, y0) w0 across to (x1, y1) w1 across."""
    w1 = w0 if w1 is None else w1
    a = math.atan2(y1 - y0, x1 - x0)
    nx, ny = -math.sin(a), math.cos(a)
    return [(x0 + nx * w0 / 2, y0 + ny * w0 / 2), (x1 + nx * w1 / 2, y1 + ny * w1 / 2),
            (x1 - nx * w1 / 2, y1 - ny * w1 / 2), (x0 - nx * w0 / 2, y0 - ny * w0 / 2)]


def _star(cv, x, y, c=WHITE, arm=None):
    cv.px(x, y, c)
    if arm:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            cv.px(x + dx, y + dy, arm)


# ------------------------------------------------------------------------------------------------

def quiver():
    """The Quiver of the Solar Cyclone: a quiver of ivory bound in gold, slung corner to corner on
    a violet strap, Aurel's cyclone a spiral of gold and white on its side; three arrows stand out
    of its mouth, fletched in gold, a curl of wind round them and a spark flung off it."""
    cv = Canvas(16, 16)
    # the arrows: shafts and gold fletchings out of the mouth
    for (fx, fy) in ((10, 1), (12, 2), (13, 4)):
        _px_line(cv, fx - 0.5, fy + 1.5, fx - 2.5, fy + 3.5, IVORY[1])
        for (dx, dy, col) in ((0, 0, GOLD_HI), (1, 0, GOLD[3]), (0, 1, GOLD[3]), (1, -1, GOLD[2]), (-1, 1, GOLD[2]), (1, 1, GOLD[1])):
            cv.px(fx + dx, fy + dy, col)
        cv.px(fx, fy, WHITE)
    # the body: from its foot (lower left) to its mouth
    body = poly_mask(_bar(2.0, 14.0, 9.4, 6.6, 5.0, 5.4))
    cv.shade(body, IVORY, grad=lambda x, y: 2 if (x + y) < 15 else 1)
    for (cx, cy, w) in ((2.8, 13.2, 0.8), (8.0, 8.0, 0.8)):
        band = {(x, y) for (x, y) in body if abs((x + .5 - cx) - (y + .5 - cy)) / 1.414 < w}
        cv.shade(band, GOLD)
    # the cyclone on its side: a spiral, gold and white
    sx, sy = 5.4, 10.6
    for i in range(22):
        tt = i / 21
        a = 4.4 * math.pi * tt
        r = 0.2 + 2.0 * tt
        cv.px(sx + math.cos(a) * r, sy + math.sin(a) * r, GOLD[3] if tt > 0.3 else GOLD[2])
    cv.px(sx - 0.4, sy - 0.4, WHITE)
    # the mouth: a gold rim, dark inside
    cv.shade(ell_mask(9.8, 6.2, 2.5, 2.0), GOLD)
    for (x, y) in ((9, 6), (10, 6), (9, 7), (10, 5)):
        cv.px(x, y, NIGHT[1])
    # the strap
    for (x, y) in ((0, 8), (1, 9), (2, 10), (3, 11), (7, 15)):
        cv.px(x, y, VIOLET[2])
    for (x, y) in ((4, 12), (5, 13), (6, 14)):
        cv.px(x, y, VIOLET[1])
    cv.px(1, 9, VIOLET[3])
    # a curl of wind round the arrows, and a spark
    for (x, y, col) in ((14, 1, IVORY[3]), (15, 2, WHITE), (15, 3, IVORY[3]), (14, 6, IVORY[2]), (13, 7, IVORY[3]), (8, 1, GOLD_HI)):
        cv.px(x, y, col)
    return cv.img


def trinity_trap():
    """The Trinity Trap: a round trap of the night, its gold jaws ringed round it, and in it the
    three of them as a triple spiral turning round a white star: Aurel's gold, Vesper's violet and
    their father's rift, magenta in the dark."""
    cv = Canvas(16, 16)
    c = 7.5
    plate = ell_mask(c, c, 7.2, 7.2)
    cv.shade(plate, NIGHT, grad=lambda x, y: 2 if x + y < 14 else 1)
    # the jaws: a gold ring with teeth pointing in
    ring = ell_mask(c, c, 7.2, 7.2) - ell_mask(c, c, 5.6, 5.6)
    cv.shade(ring, GOLD, grad=lambda x, y: 2 if x + y < 14 else 1)
    for k in range(12):
        a = k * math.pi / 6
        cv.px(c + math.cos(a) * 5.0, c + math.sin(a) * 5.0, IVORY[3] if math.cos(a - 3.9) > 0 else IVORY[1])
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        cv.px(c + math.cos(a) * 6.5, c + math.sin(a) * 6.5, GOLD_HI)
    # the triple spiral: three arms curling out from the middle
    arms = [(GOLD, -math.pi / 2), (VIOLET, math.pi / 6), (MAGENTA, 5 * math.pi / 6)]
    for ramp, a0 in arms:
        for i in range(22):
            t = i / 21
            a = a0 + t * 2.0
            r = 1.0 + t * 3.7
            x, y = c + math.cos(a) * r, c + math.sin(a) * r
            col = ramp[3] if t < 0.35 else (ramp[2] if t < 0.75 else ramp[1])
            cv.px(x, y, col)
            if t < 0.45:
                cv.px(x + math.cos(a + math.pi / 2) * 0.8, y + math.sin(a + math.pi / 2) * 0.8, ramp[2])
    # the star where they meet
    _star(cv, 7, 7, WHITE, GOLD_HI)
    cv.px(8, 8, WHITE)
    return cv.img


def dawn_helm():
    """The Helm of the Dawn Blade: Aurel's gold helm, white wings swept up from its sides, a sky
    gem on its brow, the dark of its visor, and his three swords rising from its crest."""
    cv = Canvas(16, 16)
    # the wings, either side, three feathers each, swept up and back
    for side in (-1, 1):
        for k, (ln, ang) in enumerate(((5.6, 52), (5.0, 28), (4.0, 6))):
            root = (7.5 + side * 3.4, 8.0 + k * 1.1)
            a = math.radians(180 + ang if side < 0 else -ang)
            tip = (root[0] + math.cos(a) * ln, root[1] + math.sin(a) * ln)
            m = poly_mask(_bar(root[0], root[1], tip[0], tip[1], 2.4, 0.5))
            cv.shade(m, IVORY)
    # the swords on the crest: a tall one in the middle, two shorter either side
    for x0, top in ((7.5, 0.2), (5.4, 2.2), (9.6, 2.2)):
        for y in range(int(top), 6):
            cv.px(x0 - 0.5, y, IVORY[3] if y > top + 0.5 else WHITE)
            cv.px(x0 + 0.5, y, SKY[2] if y > top + 0.5 else IVORY[3])
        cv.px(x0 - 0.5, 5, GOLD[3]); cv.px(x0 + 0.5, 5, GOLD[2])
    # the helm: a dome down to the cheek guards
    helm = ell_mask(7.5, 8.8, 4.6, 3.6) | poly_mask([(3.0, 8.8), (12.0, 8.8), (11.2, 13.4), (9.0, 15.4), (6.0, 15.4), (3.8, 13.4)])
    cv.shade(helm, GOLD, grad=lambda x, y: 2 if (x - 7.5) + (y - 9) < -2 else 1)
    # the brow band and its gem
    for x in range(3, 12):
        cv.px(x, 9, GOLD[1])
    for x in range(4, 11):
        cv.px(x, 8, GOLD[3] if x < 7 else GOLD[2])
    for (x, y, col) in ((7, 7, SKY[3]), (8, 7, SKY[2]), (7, 8, SKY[2]), (8, 8, SKY[1]), (7, 6, GOLD[3]), (8, 6, GOLD[2])):
        cv.px(x, y, col)
    # the visor: a T of shadow, the cheek guards either side
    for x in range(4, 11):
        cv.px(x, 11, NIGHT[0] if 5 <= x <= 9 else NIGHT[1])
    for y in range(12, 15):
        cv.px(7, y, NIGHT[1]); cv.px(8, y, NIGHT[0])
    # the light on the dome
    cv.px(5, 6, GOLD_HI); cv.px(6, 6, GOLD_HI); cv.px(4, 7, GOLD[3])
    return cv.img


def dusk_prism():
    """The Prism of the Dusk Veil: Vesper's veil cut into a crystal, a long diamond of dusk with
    three facets showing, lit from the left, held at its waist in gold claws with a magenta gem;
    sparks of her light about it."""
    cv = Canvas(16, 16)
    top, bot, l, r, w = (7.5, 0.4), (7.5, 15.6), 3.6, 11.4, 7.2
    left = poly_mask([top, (l, w), bot, (6.6, w)])
    mid = poly_mask([top, (6.6, w), bot, (9.0, w)])
    right = poly_mask([top, (9.0, w), bot, (r, w)])
    for (x, y) in left:
        cv.px(x, y, VIOLET[3] if y < w else VIOLET[2])
    for (x, y) in mid:
        cv.px(x, y, VIOLET[2] if y < w else VIOLET[1])
    for (x, y) in right:
        cv.px(x, y, VIOLET[1] if y < w else VIOLET[0])
    # its upper-left edge catches the light; a glint
    for (x, y) in ((6, 2), (5, 4), (5, 5), (4, 6)):
        cv.px(x, y, MAGENTA[3])
    cv.px(7, 1, WHITE); cv.px(6, 3, WHITE)
    for (x, y) in ((7, 4), (7, 5)):
        cv.px(x, y, MAGENTA[3])
    # the gold claws round its waist, a magenta gem in front
    for x in range(3, 13):
        if (x, 7) in left | mid | right or x in (3, 12):
            cv.px(x, 7, GOLD[3] if x < 7 else GOLD[2])
    for (x, y) in ((3, 8), (12, 8), (4, 8), (11, 8)):
        cv.px(x, y, GOLD[1])
    for (x, y) in ((3, 6), (12, 6)):
        cv.px(x, y, GOLD[3])
    for (x, y, col) in ((7, 7, MAGENTA[2]), (8, 7, MAGENTA[1]), (7, 8, GOLD[2]), (8, 8, GOLD[1]), (7, 6, GOLD[3]), (8, 6, GOLD[2])):
        cv.px(x, y, col)
    cv.px(7, 7, MAGENTA[3])
    # sparks of her light
    for (x, y, col) in ((13, 2, MAGENTA[3]), (1, 11, VIOLET[3]), (14, 12, WHITE), (2, 3, WHITE)):
        cv.px(x, y, col)
    return cv.img


def rift_cloak():
    """The Cloak of the Planar Rift: a hooded cloak of the night, gold-edged, open at the front on
    the Between itself: a rift, its edge violet and magenta, the dark inside it full of stars, a
    gold clasp at the throat."""
    cv = Canvas(16, 16)
    cloak = poly_mask([(5.2, 4.0), (7.5, 0.6), (9.8, 4.0), (13.6, 15.4), (1.4, 15.4)])
    cloak |= ell_mask(7.5, 4.0, 3.3, 3.5)
    cv.shade(cloak, NIGHT, grad=lambda x, y: 2 if x < 6 or (x < 8 and y < 6) else 1)
    # the folds
    for (x0, y0, x1, y1) in ((4.6, 8, 3.4, 15), (10.4, 8, 11.6, 15)):
        _px_line(cv, x0, y0, x1, y1, NIGHT[1])
    for (x0, y0, x1, y1) in ((3.6, 9, 2.4, 15),):
        _px_line(cv, x0, y0, x1, y1, NIGHT[3])
    # the hood's dark
    for (x, y) in ell_mask(7.5, 3.8, 1.8, 1.7):
        cv.px(x, y, NIGHT[0])
    # the rift: an almond down the front
    rift = set()
    for y in range(6, 16):
        t = (y - 5.5) / 10.0
        half = 2.6 * math.sin(math.pi * min(1.0, t * 1.15)) if t < 0.87 else 2.6 * (1.0 - (t - 0.87) * 2)
        half = max(0.6, half)
        for x in range(16):
            if abs(x + .5 - 7.5) <= half:
                rift.add((x, y))
    edge = {(x, y) for (x, y) in rift if (x - 1, y) not in rift or (x + 1, y) not in rift}
    for (x, y) in rift - edge:
        cv.px(x, y, RIFT[0])
    for (x, y) in edge:
        cv.px(x, y, MAGENTA[2] if x < 7.5 else RIFT[2])
    for (x, y) in ((7, 9), (8, 12), (6, 11), (8, 8)):
        cv.px(x, y, WHITE if (x + y) % 2 else RIFT[3])
    # the gold edges of the cloak's front, outside the rift
    for (x, y) in rift:
        for dx in (-1, 1):
            if (x + dx, y) not in rift and (x + dx, y) in cloak and y > 6:
                cv.px(x + dx, y, GOLD[3] if dx < 0 else GOLD[2])
    # the clasp
    cv.px(7, 5, GOLD_HI); cv.px(8, 5, GOLD[3]); cv.px(7, 6, GOLD[2]); cv.px(8, 6, GOLD[1])
    # stars on the cloak
    for (x, y) in ((3, 12), (12, 13), (4, 4)):
        cv.px(x, y, VIOLET[3])
    return cv.img


def dusk_vial():
    """The Vial of Cascading Dusk: a round flask under a gold stopper and collar, its glass
    catching the light; in it the dusk, pink at the top darkening to night, stars in it; a drop of
    it run over the lip and down the side."""
    cv = Canvas(16, 16)
    # the stopper and the collar
    for (x, y) in poly_mask([(6.0, 0.2), (10.0, 0.2), (9.6, 2.4), (6.4, 2.4)]):
        cv.px(x, y, GOLD[3] if x < 7 else (GOLD[2] if x < 9 else GOLD[1]))
    cv.px(6, 0, GOLD_HI)
    for x in range(5, 11):
        cv.px(x, 3, GOLD[3] if x < 7 else GOLD[2])
    cv.px(5, 3, GOLD[2]); cv.px(10, 3, GOLD[1])
    # the neck, glass
    for y in (4, 5, 6):
        for x in range(6, 10):
            cv.px(x, y, IVORY[3] if x == 6 else (NIGHT[3] if x < 9 else NIGHT[2]))
    # the bowl
    cx, cy, rx, ry = 7.8, 10.8, 6.2, 5.0
    bowl = ell_mask(cx, cy, rx, ry)
    surface = 8
    for (x, y) in bowl:
        if y < surface:
            col = NIGHT[3] if x < 7 else NIGHT[2]
        else:
            d = (y - surface) / 7.5
            col = MAGENTA[2] if d < 0.2 else (MAGENTA[1] if d < 0.45 else (VIOLET[1] if d < 0.75 else VIOLET[0]))
        cv.px(x, y, col)
    for x in range(16):
        if (x, surface) in bowl:
            cv.px(x, surface, MAGENTA[3])
    # the glass's edge: lit upper left, dark lower right
    for (x, y) in bowl:
        out_l = (x - 1, y) not in bowl or (x, y - 1) not in bowl
        out_r = (x + 1, y) not in bowl or (x, y + 1) not in bowl
        if out_r:
            cv.px(x, y, NIGHT[1])
        elif out_l:
            cv.px(x, y, IVORY[2] if y < surface + 2 else VIOLET[2])
    # the shine
    for (x, y) in ((4, 9), (3, 10), (3, 11)):
        cv.px(x, y, WHITE)
    cv.px(5, 8, IVORY[3])
    # stars in the dusk
    for (x, y) in ((9, 12), (11, 10), (7, 14), (5, 13)):
        cv.px(x, y, WHITE if (x + y) % 2 else MAGENTA[3])
    # the drop, over the lip and down the glass
    for (x, y, col) in ((10, 4, MAGENTA[2]), (10, 5, MAGENTA[2]), (11, 6, MAGENTA[1]), (12, 7, MAGENTA[2])):
        cv.px(x, y, col)
    return cv.img


ICONS = {
    "Quiver of the Solar Cyclone": quiver,
    "Trinity Trap": trinity_trap,
    "Helm of the Dawn Blade": dawn_helm,
    "Prism of the Dusk Veil": dusk_prism,
    "Cloak of the Planar Rift": rift_cloak,
    "Vial of Cascading Dusk": dusk_vial,
}


# ------------------------------------------------------------------------------------------------
# the gear's shots at 16x16, pointing right (the client draws a 16x16 shot as big as an 8x8 one at
# the same <Size>, so these too have twice the detail)

def cyclone_arrow():
    """The Cyclone Arrow: Aurel's tornado seen from above (it spins, <Rotation>), three arms of
    gold wind curling into a white-hot heart, sparks flung off their ends."""
    cv = Canvas(16, 16)
    c = 7.5
    for (gx, gy) in ell_mask(c, c, 7.0, 7.0):
        cv.px(gx, gy, GOLD[1], 60)
    for k in range(3):
        a0 = k * 2 * math.pi / 3
        for i in range(30):
            t = i / 29
            a = a0 + t * 3.0
            r = 0.8 + t * 6.0
            x, y = c + math.cos(a) * r, c + math.sin(a) * r
            col = WHITE if t < 0.2 else (GOLD_HI if t < 0.45 else (GOLD[3] if t < 0.75 else GOLD[2]))
            cv.px(x, y, col, 255 if t < 0.85 else 170)
            if t < 0.6:
                ox, oy = math.cos(a - math.pi / 2) * 0.9, math.sin(a - math.pi / 2) * 0.9
                cv.px(x + ox, y + oy, GOLD[3] if t > 0.2 else GOLD_HI, 220)
    for (x, y) in ell_mask(c, c, 1.6, 1.6):
        cv.px(x, y, WHITE)
    for (x, y) in ((1, 4), (14, 3), (12, 14)):
        cv.px(x, y, GOLD_HI)
    return cv.img


def sunspark():
    """A sunspark: a four-pointed star of the dawn, long rays across, short ones up and down, a
    white heart in a gold glow, glints between its rays."""
    cv = Canvas(16, 16)
    c = 7.5
    for (gx, gy) in ell_mask(c, c, 4.2, 4.2):
        cv.px(gx, gy, GOLD[2], 90)
    for (gx, gy) in ell_mask(c, c, 2.6, 2.6):
        cv.px(gx, gy, GOLD[3], 200)
    star = poly_mask([(0.2, c), (c - 1.2, c - 1.2), (c, 2.0), (c + 1.2, c - 1.2), (15.8, c), (c + 1.2, c + 1.2), (c, 13.0), (c - 1.2, c + 1.2)])
    for (x, y) in star:
        d = abs(x + .5 - c) + abs(y + .5 - c)
        cv.px(x, y, WHITE if d < 2.2 else (GOLD_HI if d < 4.2 else (GOLD[3] if d < 6 else GOLD[2])))
    for (x, y) in ((5, 5), (10, 5), (5, 10), (10, 10)):
        cv.px(x, y, GOLD_HI, 200)
    return cv.img


def dawn_sword():
    """One of Aurel's three swords, flying point first: a long ivory blade with a sky fuller and
    a white edge, a gold crossguard swept like wings, its grip and a sky gem in the pommel, a
    streak of dawn light behind it."""
    cv = Canvas(16, 16)
    y = 7
    # the streak behind
    for x in range(0, 4):
        cv.px(x, y, GOLD_HI, 60 + x * 40)
        cv.px(x, y + 1, GOLD[3], 40 + x * 30)
    # pommel and grip
    cv.px(3, y, SKY[2]); cv.px(3, y + 1, SKY[1]); cv.px(2, y, GOLD[3]); cv.px(2, y + 1, GOLD[1])
    for x in (4, 5):
        cv.px(x, y, GOLD[1]); cv.px(x, y + 1, GOLD[0])
    # the crossguard, swept forward like wings
    for (x, yy, col) in ((6, y - 2, GOLD[3]), (6, y - 1, GOLD[3]), (6, y, GOLD_HI), (6, y + 1, GOLD[2]), (6, y + 2, GOLD[2]), (6, y + 3, GOLD[1]),
                         (7, y - 3, GOLD[3]), (7, y + 4, GOLD[1]), (7, y, GOLD[3]), (7, y + 1, GOLD[2])):
        cv.px(x, yy, col)
    # the blade
    for x in range(8, 15):
        cv.px(x, y, WHITE if x < 13 else IVORY[3])
        cv.px(x, y + 1, SKY[2] if x < 13 else IVORY[2])
    for x in range(8, 13):
        cv.px(x, y - 1, IVORY[3], 200)
        cv.px(x, y + 2, IVORY[1], 200)
    cv.px(15, y, WHITE); cv.px(15, y + 1, IVORY[2])
    return cv.img


def dusk_bolt():
    """A dusk bolt: one of Vesper's, a comet of the dusk, its head white-hot in magenta, its tail
    of violet thinning behind it, motes of her light shed from it."""
    cv = Canvas(16, 16)
    cy = 7.5
    tail = poly_mask([(0.4, cy), (9.0, cy - 2.6), (11.0, cy), (9.0, cy + 2.6)])
    for (x, y) in tail:
        d = abs(y + .5 - cy)
        col = VIOLET[1] if x < 3 else (VIOLET[2] if x < 6 else VIOLET[3])
        if d > 1.4:
            col = VIOLET[0] if x < 6 else VIOLET[1]
        cv.px(x, y, col, 140 + x * 12 if x < 8 else 255)
    for (x, y) in ell_mask(11.0, cy, 3.4, 3.4):
        cv.px(x, y, MAGENTA[2])
    for (x, y) in ell_mask(11.4, cy, 2.2, 2.2):
        cv.px(x, y, MAGENTA[3])
    for (x, y) in ell_mask(11.6, cy, 1.1, 1.1):
        cv.px(x, y, WHITE)
    for (x, y, col) in ((4, 4, MAGENTA[3]), (2, 10, VIOLET[3]), (7, 12, MAGENTA[2])):
        cv.px(x, y, col)
    return cv.img


SHOTS = {
    "Cyclone Arrow": cyclone_arrow,
    "Sunspark": sunspark,
    "Dawn Sword": dawn_sword,
    "Dusk Bolt": dusk_bolt,
}
