"""The lands' quest bosses at 32 by 32 (tools/build_realm2.py), two a land, drawn as the camps' are
(big.py): the Cubic Expanse, the Watching Dark, the Lost Lands, the Tidepools, the Wreck Coast, the
Sunken Tombs and the Bonefields. The other lands' are in lands32b.py."""
import math

from .big import STAND, WALK1, WALK2, WIND, STRIKE, C, R, Fig, capsule, curve, ell, joints, poly
from .camps32 import BLACK, P_GOLD, step

BONE = R("#3c3428", "#7c705a", "#beb092", "#ece4c8", "#ffffff")
STEEL = R("#12141c", "#282e3c", "#465064", "#6f7c94", "#a6b4c8", "#e8f0fa")
FIRE = R("#7c1404", "#d84008", "#ff8c18", "#ffd048", "#fffbd0")


def wide(p):
    return Fig(64 if p == STRIKE else 32)


def posed(p, rest, wind, strike):
    return wind if p == WIND else strike if p == STRIKE else rest


def arm(f, pts, radii, ramp, hand=None, lift=0.05):
    """An arm through its joints, with a hand at its end."""
    f.limb(pts, radii, ramp, lift=lift, seam=BLACK)
    if hand:
        f.ball(pts[-1][0], pts[-1][1], radii[-1] + 0.2, radii[-1], hand, lift=lift + 0.05)


def slash(f, a, ctrl, b, cols, alpha=230):
    """A blade's trail: three arcs, the outer one brightest."""
    for k, c in enumerate(cols):
        for q in curve((a[0] - k, a[1] + k * 1.6), (ctrl[0] - k * 2, ctrl[1] + k * 1.6), (b[0] - k * 2, b[1]), 70):
            f.px(q[0], q[1], c, alpha - 50 * k)
            if k == 0:
                f.px(q[0] - 1, q[1] + 1, c, alpha)


def burst(f, x, y, r0, r1, n, cols, turn=0.0):
    for k in range(n):
        a = turn + 2 * math.pi * k / n
        f.line((x + math.cos(a) * r0, y + math.sin(a) * r0), (x + math.cos(a) * r1, y + math.sin(a) * r1), cols[k % len(cols)])


# ------------------------------------------------------------------------------------------------
# the Cubic Expanse

CUBE = R("#0c1038", "#1c2a78", "#3454c8", "#5c98f4", "#a8e0ff", "#f0fcff")
PURP = R("#1c0c40", "#3c1c84", "#6c38cc", "#a470ff", "#dcb8ff")


def block(f, x, y, s, ramp, h=None):
    """A cube seen from above its corner: top, left face, right face."""
    h = h or s
    f.vol(poly([(x, y - s / 2), (x + s, y), (x, y + s / 2), (x - s, y)]), ramp[3:], round_=1.2, lift=0.2, seam=ramp[0])
    f.vol(poly([(x - s, y), (x, y + s / 2), (x, y + s / 2 + h), (x - s, y + h)]), ramp[1:4], round_=1.4, seam=ramp[0])
    f.vol(poly([(x, y + s / 2), (x + s, y), (x + s, y + h), (x, y + s / 2 + h)]), ramp[0:3], round_=1.4, seam=ramp[0])


def tesseract(p):
    """A cube turning inside a cage of itself, an eye where no side is."""
    f = Fig()
    t = {STAND: 0, WALK1: 1, WALK2: 2, WIND: 3, STRIKE: 4}[p]
    o = 13.5 if p < WIND else 14.6
    y0 = 15.5 + (-1 if p == WALK1 else 0)
    ring = [(16 + math.cos(math.pi / 6 + k * math.pi / 3) * o, y0 + math.sin(math.pi / 6 + k * math.pi / 3) * o) for k in range(6)]
    inner = [(16 + math.cos(math.pi / 6 + k * math.pi / 3 + t * 0.16) * 6.4, y0 + math.sin(math.pi / 6 + k * math.pi / 3 + t * 0.16) * 6.4) for k in range(6)]
    f.vol(poly(ring), CUBE[:3], round_=7, lift=-0.1)
    for k in range(6):
        f.line(inner[k], ring[k], CUBE[3]).line((16, y0), ring[(k * 2 + 1) % 6], PURP[2], 160)
    for k in range(6):
        f.limb([ring[k], ring[(k + 1) % 6]], [0.9, 0.9], CUBE[3:], round_=1)
    f.limb([(16, y0), ring[1]], [0.5, 0.8], PURP[2:], round_=1).limb([(16, y0), ring[3]], [0.5, 0.8], PURP[2:], round_=1).limb([(16, y0), ring[5]], [0.5, 0.8], PURP[2:], round_=1)
    f.vol(poly(inner), PURP, round_=4, lift=0.16, seam=PURP[0])
    f.vol(ell(16, y0, 4.2, 3 if p != STRIKE else 4), R("#f8f0ff", "#ffffff"), round_=2).vol(ell(16, y0, 2, 2.4), R("#0c6cc8", "#30c8ff"), round_=1.5).dots(BLACK, (15, y0), (16, y0), (15, y0 - 1), (16, y0 - 1)).dots("#ffffff", (14, y0 - 2))
    for k in range(6):
        f.ball(ring[k][0], ring[k][1], 1.9, 1.9, CUBE[2:], lift=0.2, seam=CUBE[0])
        if p >= WIND:
            f.dots("#ffffff", ring[k])
    if p == STRIKE:
        burst(f, 16, y0, 6.5, 12, 12, ("#f0fcff", "#dcb8ff"), 0.2)
    return f


def hypercube_warden(p):
    """A guard of stacked cubes, each a step off the next, a wall of crystal on its arm."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    block(f, 11 + sw * 0.6, 25, 4, CUBE, 4)
    block(f, 20 - sw * 0.6, 25, 4, CUBE, 4)
    if p == STRIKE:      # its fist leaves it
        for k, x in enumerate((30, 40, 51)):
            block(f, x, 15 + y, 3 + k * 1.1, PURP if k == 2 else CUBE, 4 + k)
        burst(f, 52, 19 + y, 8, 12, 9, ("#dcb8ff", "#ffffff"))
    else:
        block(f, 27, (16 if p != WIND else 8) + y, 3.6, PURP, 5)
    block(f, 15.5, 15 + y, 8.4, CUBE, 7)
    f.vol(poly([(15.5, 16 + y), (19.5, 18 + y), (15.5, 25 + y), (11.5, 18 + y)]), PURP[1:], round_=2, seam=PURP[0]).dots("#ffffff", (14, 18 + y), (15, 17 + y))
    block(f, 15.5, 5 + y, 5.4, CUBE, 5)
    glow = "#80f4ff" if p < WIND else "#ffffff"
    f.dots(BLACK, (12, 9 + y), (13, 9 + y), (18, 9 + y), (19, 9 + y), (12, 8 + y), (18, 10 + y), (17, 10 + y), (13, 10 + y)).dots(glow, (12, 9 + y), (13, 10 + y), (18, 10 + y), (19, 9 + y))
    for x, yy in ((15.5, -1), (10, 1), (21, 1)):
        f.vol(poly([(x, yy - 1.6 + y), (x + 1.6, yy + y), (x, yy + 2 + y), (x - 1.6, yy + y)]), PURP[2:], round_=1)
    # the shield
    s = {WIND: -2}.get(p, 0)
    f.plate([(1 + s, 10 + y), (9 + s, 13 + y), (9 + s, 27 + y), (5 + s, 30 + y), (1 + s, 25 + y)], CUBE[1:], round_=2.5, lift=0.12, seam=BLACK)
    f.line((2 + s, 12 + y), (2 + s, 25 + y), CUBE[5]).line((5 + s, 13 + y), (5 + s, 28 + y), CUBE[4]).dots("#ffffff", (3 + s, 14 + y), (3 + s, 15 + y), (4 + s, 14 + y))
    f.vol(poly([(5 + s, 17 + y), (7.4 + s, 20.5 + y), (5 + s, 24 + y), (2.8 + s, 20 + y)]), PURP[2:], round_=1.5, seam=PURP[0])
    return f


# ------------------------------------------------------------------------------------------------
# the Watching Dark

GORE = R("#1a040a", "#440a14", "#80141c", "#c03024", "#f0704c")
SCLERA = R("#8c6c60", "#d0b8a4", "#f8ece0", "#ffffff")


def eyeball(f, x, y, r, iris, p=STAND, look=(0.15, 0), slit=False, lids=None):
    f.ball(x, y, r, r, SCLERA, seam=BLACK)
    ix, iy, ir = x + look[0] * r, y + look[1] * r, r * (0.56 if p < WIND else 0.66)
    f.ball(ix, iy, ir, ir, iris)
    f.vol(ell(ix, iy, ir * (0.28 if slit else 0.52), ir * (0.9 if slit else 0.52)), R("#040208", "#0c0410"))
    f.dots("#ffffff", (ix - ir * 0.5, iy - ir * 0.5), (ix - ir * 0.5 + 1, iy - ir * 0.5)) if r > 4 else f.dots("#ffffff", (ix - 1, iy - 1))
    if lids:
        f.vol({q for q in ell(x, y, r + 1, r + 1) if q[1] < y - r * 0.5 or q[1] > y + r * 0.66}, lids, round_=2, lift=0.14, seam=BLACK)


def pentagram_eye(p):
    """One great eye in a burning pentagram, hooks of flesh holding it there."""
    f = Fig()
    bob, _ = step(p)
    y = 16 + bob * 0.5
    turn = {STAND: 0, WALK1: 0.1, WALK2: 0.2, WIND: 0.3, STRIKE: 0.45}[p] - math.pi / 2
    pts = [(16 + math.cos(turn + k * 2 * math.pi / 5) * 14.5, y + math.sin(turn + k * 2 * math.pi / 5) * 14.5) for k in range(5)]
    for k in range(60):
        a = k * math.pi / 30
        f.dots("#ff5030" if (k + p) % 5 else "#ffd080", (16 + math.cos(a) * 14, y + math.sin(a) * 14))
    for k in range(5):
        f.limb([pts[k], pts[(k + 2) % 5]], [0.9, 0.9], GORE[2:], round_=1)
    for k in range(10):
        a = turn + k * math.pi / 5 + 0.3
        bx, by = 16 + math.cos(a) * 7, y + math.sin(a) * 7
        f.limb(curve((bx, by), (16 + math.cos(a + 0.3) * 11, y + math.sin(a + 0.3) * 11), (16 + math.cos(a + 0.75) * 13, y + math.sin(a + 0.75) * 13), 7), [1.7, 1.3, 0.8, 0.3], GORE, seam=BLACK)
    f.ball(16, y, 9, 8.8, GORE, seam=BLACK)
    eyeball(f, 16, y, 7.2, R("#5c0c08", "#c82810", "#ff8c20", "#ffe060"), p, (0.1, 0.05), True)
    for a in (0.5, 1.7, 2.8, 3.9, 5.2):
        f.line((16 + math.cos(a) * 6.6, y + math.sin(a) * 6.6), (16 + math.cos(a + 0.12) * 4.6, y + math.sin(a + 0.12) * 4.6), "#d03028")
    for q in pts:
        f.ball(q[0], q[1], 1.7, 1.7, FIRE[1:], lift=0.2)
    if p == STRIKE:
        burst(f, 16, y, 9.5, 14.5, 15, ("#ffe070", "#ff6030", "#ffb040"))
    return f


WATCH = R("#100c24", "#261e4c", "#443680", "#6c5cb4", "#a498e0")


def elder_watcher(p):
    """A watcher so old that its eyes have eyes: a floating bulk, one great eye over a wall of teeth,
    stalks above, a beard of feelers below."""
    f = Fig()
    bob, sw = step(p)
    y = bob
    for k, (x, l) in enumerate(((8, 5), (12, 7), (16, 6), (20, 8), (24, 5))):
        f.limb(curve((x, 23 + y), (x + sw * 0.4, 27 + y), (x + math.sin(k * 2 + p) * 2.4, min(31, 24 + l + y)), 6), [1.6, 1.2, 0.5], WATCH, seam=BLACK)
    for k, (x, hx, hy) in enumerate(((7, 2.5, 6), (12, 8.5, 1.6), (19.5, 17.5, 1), (25, 26.5, 2), (27, 29, 9))):
        s = (sw if k % 2 else -sw) * 0.4
        f.limb(curve((x, 12 + y), ((x + hx) / 2 - 1, (12 + hy) / 2 + y), (hx + s, hy + 1.5 + y), 7), [1.5, 1.2], WATCH, seam=BLACK)
        eyeball(f, hx + s, hy + y + 1, 2.3, R("#a01818", "#ff5030") if k % 2 else R("#186c20", "#70e050"), p, (0.2, 0.1))
    f.ball(16, 16.5 + y, 12, 10, WATCH, seam=BLACK)
    for x, yy in ((6, 14), (8, 20), (25, 20), (26, 15), (22, 9), (10, 10)):
        f.dots(WATCH[4], (x, yy + y)).dots(WATCH[1], (x + 1, yy + 1 + y))
    eyeball(f, 17, 13.5 + y, 5.6, R("#4c0c5c", "#a824b8", "#ff70e8", "#ffd0ff"), p, (0.16, 0.05), lids=WATCH[2:] if p != WIND else None)
    gap = {WIND: 1, STRIKE: 3.4}.get(p, 1.8)
    f.vol(ell(16.5, 22 + y, 8, gap + 1), R("#14040c", "#3c0c1c"))
    for x in range(9, 25, 2):
        f.vol(poly([(x, 21.6 - gap + y), (x + 2, 21.6 - gap + y), (x + 1, 23 + y)]), BONE[2:], round_=1).vol(poly([(x + 1, 23.6 + gap + y), (x + 2.6, 23.4 + gap + y), (x + 1.8, 21.6 + y)]), BONE[2:], round_=1)
    if p == STRIKE:
        burst(f, 17, 13.5 + y, 6.5, 12, 12, ("#ffd0ff", "#ff70e8"), 0.1)
    return f


# ------------------------------------------------------------------------------------------------
# the Lost Lands

LOST = R("#10202c", "#20404c", "#386c74", "#5ca49c", "#9cdcc8", "#e8fff4")
TATTER = R("#141c34", "#24345c", "#3c5888", "#6088b4")


def sentry_captain(p):
    """A captain of a garrison nobody relieved: verdigris plate with nothing in it but light, a tower
    shield, a spear longer than he is."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.plate([(9, 10 + y), (16, 9 + y), (14, 26 + y), (9 - sw / 2, 30), (3 - sw / 2, 27), (5, 18 + y)], TATTER, round_=3, lift=-0.2)
    for x, s in ((12.5, sw), (19.5, -sw)):
        f.limb([(x, 19 + y), (x + s / 2, 25), (x + s / 2, 30)], [3, 2.5, 2.2], LOST, seam=BLACK)
        f.ball(x + s / 2, 25, 1.9, 1.6, LOST[2:]).limb([(x + s / 2, 30.4), (x + 3 + s / 2, 30.6)], [1.7, 1.2], LOST[:4], seam=BLACK)
    # the spear
    if p == STRIKE:
        a, b = (14, 17 + y), (60, 16 + y)
    elif p == WIND:
        a, b = (4, 17 + y), (31, 13 + y)
    else:
        a, b = (26.5, 31), (25, -3)
    f.limb([a, b], [0.9, 0.9], R("#2c1c10", "#6a4828", "#a47c48"), round_=1, seam=BLACK)
    dx, dy = (b[0] - a[0]), (b[1] - a[1])
    n = math.hypot(dx, dy)
    ux, uy = dx / n, dy / n
    tip = b if p == STRIKE else (b[0], b[1] + 4) if p < WIND else b
    f.vol(poly([(tip[0] + ux * 2, tip[1] + uy * 2), (tip[0] - ux * 5 + uy * 2.2, tip[1] - uy * 5 - ux * 2.2), (tip[0] - ux * 7, tip[1] - uy * 7), (tip[0] - ux * 5 - uy * 2.2, tip[1] - uy * 5 + ux * 2.2)]), R("#58d8d8", "#b0fff0", "#ffffff"), round_=1.4, seam=BLACK)
    if p == STRIKE:
        for yy, x0 in ((11, 34), (13, 40), (19, 40), (21, 34)):
            f.line((x0, yy + y), (56, yy + y), "#70e8e0", 170)
    f.vol(joints([(16, 13 + y), (16, 19 + y)], [6.6, 5]), LOST, round_=5, seam=BLACK)
    f.line((16, 9 + y), (16, 18 + y), LOST[4]).dots("#a0fff0", (15, 13 + y), (16, 13 + y), (15, 14 + y), (16, 14 + y), (14, 13 + y), (17, 13 + y), (15, 12 + y), (16, 15 + y))
    f.plate([(11, 19 + y), (21, 19 + y), (22, 24 + y), (16, 25 + y), (10, 24 + y)], TATTER, round_=2, seam=BLACK)
    f.ball(22, 11.5 + y, 3.4, 2.8, LOST, lift=0.1, seam=BLACK)
    hand = posed(p, (25.5, 17 + y), (20, 15 + y), (27, 17 + y))
    arm(f, [(22, 13 + y), ((22 + hand[0]) / 2 + 1, 16 + y), hand], [2.3, 2, 1.9], LOST)
    # helm: a slit of light, a torn crest
    f.limb(curve((14, 2 + y), (8, -1 + y), (5, 7 + y + sw / 2), 8), [1.6, 2, 1.8, 1], R("#401818", "#8c3028", "#cc5c44"), seam=BLACK)
    f.ball(16.5, 6 + y, 4.8, 5, LOST, seam=BLACK)
    f.plate([(12, 5 + y), (21.4, 5 + y), (20, 11.5 + y), (16.5, 12.5 + y), (13, 11.5 + y)], LOST[1:], round_=2, lift=0.06)
    f.vol(poly([(13, 6 + y), (21, 6 + y), (20.6, 8 + y), (13, 8 + y)]), R("#040c10", "#081820")).dots("#c0fff0" if p < WIND else "#ffffff", (15, 7 + y), (16, 7 + y), (19, 7 + y), (18, 7 + y)).line((17, 8 + y), (17, 11 + y), "#081820")
    # tower shield
    s = posed(p, 0, 1, -1)
    f.plate([(1 + s, 12 + y), (5 + s, 10 + y), (11 + s, 12 + y), (11 + s, 25 + y), (6 + s, 29 + y), (1 + s, 25 + y)], LOST[1:], round_=3, lift=0.15, seam=BLACK)
    f.line((6 + s, 12 + y), (6 + s, 27 + y), LOST[5]).line((2 + s, 18 + y), (10 + s, 18 + y), LOST[5])
    f.ball(6 + s, 18 + y, 2.2, 2.2, R("#2ca8a0", "#8cfff0", "#ffffff"), seam=LOST[0])
    f.line((3 + s, 22 + y), (5 + s, 25 + y), LOST[0]).line((8 + s, 13 + y), (10 + s, 15 + y), LOST[0])
    return f


WARP = R("#0c0810", "#221826", "#3e2e42", "#645068", "#94809a", "#d0c0d4")


def forgotten_warlord(p):
    """The warlord nobody remembers the name of, himself included: horned, huge, black plate with a
    violet fire under it, a flail whose head is a cage."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.plate([(8, 9 + y), (24, 9 + y), (28 - sw / 2, 29), (22, 27), (16, 31), (9, 27), (3 - sw / 2, 30)], R("#1c0820", "#3c1440", "#642468"), round_=4, lift=-0.2)
    for x, s in ((11.5, sw), (20.5, -sw)):
        f.limb([(x, 20 + y), (x + s / 2, 25), (x + s / 2, 30)], [3.8, 3.2, 2.8], WARP, seam=BLACK)
        f.vol(poly([(x - 2 + s / 2, 24), (x + 2 + s / 2, 24), (x + s / 2, 28)]), WARP[2:], round_=1.5).limb([(x + s / 2, 30.4), (x + 3.4 + s / 2, 30.6)], [2, 1.4], WARP[:4])
    f.vol(joints([(16, 13 + y), (16, 20 + y)], [8.6, 6.4]), WARP, round_=6, seam=BLACK)
    for a, b in (((13, 11), (16, 15)), ((16, 15), (14, 19)), ((16, 15), (20, 17)), ((20, 11), (19, 13))):
        f.line((a[0], a[1] + y), (b[0], b[1] + y), "#c060ff").line((a[0] + 1, a[1] + y), (b[0] + 1, b[1] + y), "#7030b0")
    f.plate([(10, 20 + y), (22, 20 + y), (21, 25 + y), (16, 27 + y), (11, 25 + y)], WARP[1:], round_=2, seam=BLACK).dots("#e8b0ff", (15, 21 + y), (16, 21 + y), (15, 22 + y), (16, 22 + y))
    # the flail: haft in hand, chain, caged head
    hand = posed(p, (6, 20 + y), (6, 6 + y), (28, 14 + y))
    head = posed(p, (4.5, 28), (17, -0 + y), (52, 20 + y))
    for k in range(9):
        t = k / 8
        sag = math.sin(t * math.pi) * (4 if p == STRIKE else -3 if p == WIND else 1.5)
        f.dots(STEEL[4 if k % 2 else 2], (hand[0] + (head[0] - hand[0]) * t, hand[1] + (head[1] - hand[1]) * t - sag), (hand[0] + (head[0] - hand[0]) * t + 1, hand[1] + (head[1] - hand[1]) * t - sag))
    r = 4.6 if p == STRIKE else 3.8
    for k in range(8):
        a = k * math.pi / 4 + p * 0.3
        f.vol(capsule((head[0] + math.cos(a) * r, head[1] + math.sin(a) * r), (head[0] + math.cos(a) * (r + 2.2), head[1] + math.sin(a) * (r + 2.2)), 0.9, 0.3), STEEL[3:], round_=1)
    f.ball(head[0], head[1], r, r, R("#4c1c90", "#a050f0", "#e8b8ff", "#ffffff"), seam=BLACK)
    for k in (-1, 0, 1):
        f.line((head[0] + k * r * 0.6, head[1] - r * 0.8), (head[0] + k * r * 0.6, head[1] + r * 0.8), STEEL[1])
    f.line((head[0] - r, head[1]), (head[0] + r - 1, head[1]), STEEL[1])
    if p == STRIKE:
        slash(f, (30, 3 + y), (54, 1 + y), (60, 22 + y), ("#e8b8ff", "#a050f0", "#6028b0"))
    # helm with great horns
    for s in (-1, 1):
        f.limb(curve((16 + s * 4, 4 + y), (16 + s * 11, 4 + y), (16 + s * 11, -4 + y), 8), [2, 1.8, 1.2, 0.5], BONE[:4], seam=BLACK)
    f.ball(16, 6 + y, 5, 5.4, WARP, seam=BLACK)
    f.plate([(11.6, 5 + y), (20.4, 5 + y), (19, 12 + y), (16, 13.6 + y), (13, 12 + y)], WARP[1:], round_=2, lift=0.08)
    e = "#e090ff" if p < WIND else "#ffffff"
    f.dots(BLACK, (13, 7 + y), (14, 7 + y), (14, 8 + y), (18, 7 + y), (19, 7 + y), (18, 8 + y)).dots(e, (14, 8 + y), (13, 7 + y), (18, 8 + y), (19, 7 + y))
    for x in (14, 16, 18):
        f.dots(BLACK, (x, 10 + y), (x, 11 + y))
    # pauldrons spiked; arms
    for s in (-1, 1):
        f.ball(16 + s * 8.4, 11 + y, 4, 3.3, WARP, lift=0.1, seam=BLACK)
        for q in (-1.5, 1.2):
            f.vol(capsule((16 + s * (8.8 + q), 9 + y), (16 + s * (10 + q * 1.4), 5 + y), 1, 0.3), BONE[1:4], round_=1)
    arm(f, [(8, 13 + y), ((8 + hand[0]) / 2 - (2 if p < STRIKE else -2), (14 + hand[1]) / 2 + 1), hand], [3, 2.7, 2.3], WARP)
    far = posed(p, (26, 20 + y), (27, 17 + y), (23, 19 + y))
    arm(f, [(24, 13 + y), (27, 16 + y), far], [2.8, 2.6, 2.4], WARP, lift=-0.05)
    return f


# ------------------------------------------------------------------------------------------------
# the Tidepools

CRAB = R("#3c0c14", "#7c1c1c", "#c04028", "#f07840", "#ffb878", "#fff0cc")
SHELL = R("#3c2444", "#74406c", "#b46c90", "#e8a4ac", "#ffdcc8", "#ffffff")
SEA = R("#082430", "#10485c", "#1c7c8c", "#38b8b4", "#90f0dc")


def claw(f, x, y, r, gape, ramp, turn=0.0):
    """A crab's claw open by `gape`, pointing along `turn`."""
    ca, sa = math.cos(turn), math.sin(turn)
    at = lambda u, v: (x + u * ca - v * sa, y + u * sa + v * ca)
    f.vol(ell(x, y, r, r * 0.85), ramp, round_=r * 0.8, seam=BLACK)
    f.vol(joints([at(r * 0.4, -r * 0.4), at(r * 1.3, -r * 0.9 - gape), at(r * 2.1, -r * 0.2 - gape * 0.8)], [r * 0.55, r * 0.5, 0.4]), ramp, round_=2, lift=0.08, seam=BLACK)
    f.vol(joints([at(r * 0.4, r * 0.45), at(r * 1.2, r * 0.7 + gape * 0.5), at(r * 1.9, r * 0.2 + gape * 0.5)], [r * 0.45, r * 0.4, 0.4]), ramp, round_=2, lift=-0.04, seam=BLACK)
    for u in (1.0, 1.4):
        q = at(r * u, -r * 0.35 - gape * 0.8)
        f.dots(ramp[5], q)


def shellback(p):
    """A hermit that outgrew every shell until it found a temple's: a spiral tower on its back, one
    claw bigger than the rest of it."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for k, x in enumerate((7, 11, 18, 22)):
        s = sw if k % 2 else -sw
        f.limb([(x, 23 + y), (x + (-3 if k < 2 else 3), 25), (x + (-4 if k < 2 else 4) + s * 0.6, 31)], [1.8, 1.5, 0.6], CRAB, seam=BLACK)
    # the shell: whorls getting smaller to a spire, barnacles and weed
    for x, yy, rx, ry in ((11.5, 17, 11, 8.6), (9.6, 11, 8.6, 6), (8, 6.4, 6, 4.4), (6.8, 2.8, 3.8, 3), (6, 0.2, 2, 1.8)):
        f.ball(x, yy + y, rx, ry, SHELL, seam=SHELL[0])
    for a, b in (((2, 15), (20, 22)), ((2, 10), (16, 14)), ((3, 6), (12, 9))):
        f.limb(curve((a[0], a[1] + y), ((a[0] + b[0]) / 2, b[1] + 1 + y), (b[0], b[1] - 3 + y), 14), [0.6, 0.9, 0.6], SHELL[3:], round_=1)
    for x, yy in ((5, 18), (14, 12), (10, 7), (8, 22)):
        f.ball(x, yy + y, 1.6, 1.4, BONE[1:]).dots(BLACK, (x, yy + y))
    for x, yy, l in ((3, 12, 5), (16, 15, 4), (1.5, 19, 5)):
        f.line((x, yy + y), (x - 1, yy + l + y), "#4c9c3c").line((x + 1, yy + y), (x + 1, yy + l - 1 + y), "#2c6c34")
    # face under the rim: stalk eyes, feelers
    f.ball(21, 20.5 + y, 5.4, 4.6, CRAB, seam=BLACK)
    for x, hy in ((20, 12), (25, 13)):
        f.limb([(x, 18 + y), (x + 0.5, hy + y)], [1, 0.9], CRAB, seam=BLACK).ball(x + 0.8, hy - 0.6 + y, 1.9, 1.9, R("#d8f8ff", "#ffffff")).dots(BLACK, (x + 1, hy - 1 + y), (x + 1, hy + y))
    f.dots(BLACK, (21, 22 + y), (22, 23 + y), (23, 23 + y), (24, 22 + y)).dots(CRAB[5], (22, 22 + y), (23, 22 + y))
    f.limb([(17, 24 + y), (21, 27 + y)], [1.7, 1.5], CRAB, seam=BLACK)
    claw(f, 22, 27 + y, 2.1, 0.8, CRAB, 0.1)
    if p == STRIKE:
        f.limb([(23, 23 + y), (31, 22 + y), (40, 20 + y)], [2.4, 2.2, 2.4], CRAB, seam=BLACK)
        claw(f, 43, 19.5 + y, 5.4, 0.2, CRAB, 0)
        burst(f, 57, 18 + y, 2, 6, 9, ("#c0fff4", "#58d8dc"), 0.2)
    elif p == WIND:
        f.limb([(23, 22 + y), (27, 16 + y), (24, 10 + y)], [2.4, 2.2, 2.4], CRAB, seam=BLACK)
        claw(f, 23, 6 + y, 4.6, 1.6, CRAB, -0.6)
    else:
        f.limb([(23, 23 + y), (27, 26 + y)], [2.2, 2.4], CRAB, seam=BLACK)
        claw(f, 26, 25 + y + (1 if p == WALK1 else 0), 3.6, 0.9, CRAB, -0.15)
    return f


TURT = R("#101c14", "#243c24", "#44683c", "#74985c", "#b0c88c", "#f0f4c8")


def snapper(p):
    """A snapping turtle as old as the bay: a reef grown on its shell, a beak that has had ships."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.limb(curve((4, 25), (0, 26), (-1 + 1, 29 + sw / 2), 6), [2, 1.4, 0.5], TURT, seam=BLACK)
    for x, s in ((8, sw), (20, -sw)):
        f.limb([(x, 22 + y), (x + s, 29)], [3.6, 3.2], TURT, seam=BLACK)
        for q in (-2, 0, 2):
            f.dots(BONE[3], (x + s + q + 1, 31))
    # shell: domed plates, ridge spikes, coral
    f.ball(12.5, 16.5 + y, 12, 10, R("#1c1410", "#3c2c1c", "#64492c", "#947044", "#c8a468"), seam=BLACK)
    for x in (4, 9, 14, 19):
        f.line((x + 1, 9 + y + abs(x - 12) * 0.4), (x, 25 + y), "#1c1410")
    f.line((2, 16 + y), (23, 16 + y), "#1c1410").line((4, 21 + y), (23, 21 + y), "#1c1410")
    for x, yy in ((5, 10), (10, 7), (15, 7), (20, 10)):
        f.vol(poly([(x - 2, yy + 2 + y), (x + 2, yy + 2 + y), (x - 0.5, yy - 4 + y)]), BONE[:4], round_=1.5, seam=BLACK)
    for (x, yy), c in (((8, 13), "#ff7088"), ((17, 12), "#ffb050"), ((3, 18), "#60e0d0")):
        for dx, h in ((-1, 3), (0, 5), (1, 2), (2, 4)):
            f.line((x + dx, yy + y), (x + dx, yy - h + y), c)
        f.dots("#ffffff", (x, yy - 5 + y))
    f.limb([(2, 24 + y), (23, 24.6 + y)], [1.6, 1.8], TURT[2:], round_=2, seam=BLACK)
    # head on its neck
    hx, hy, gape = posed(p, (25, 18 + y, 1), (21, 14 + y, 1), (44, 18 + y, 4.4))
    f.limb([(20, 20 + y), ((20 + hx) / 2, (21 + hy) / 2 + 1), (hx, hy)], [3.8, 3.4, 3.6], TURT, seam=BLACK)
    f.vol(joints([(hx, hy + 1), (hx + 5, hy + 2 + gape)], [3, 1.3]), TURT[:5], round_=2, lift=-0.08, seam=BLACK)
    f.ball(hx + 1, hy - 1 - gape * 0.3, 4.8, 4, TURT, seam=BLACK)
    f.vol(poly([(hx + 3, hy - 4 - gape * 0.4), (hx + 8, hy - 2 - gape * 0.5), (hx + 8, hy + 2 - gape * 0.4), (hx + 6.6, hy + 0.6 - gape * 0.3), (hx + 2, hy + 0.6 - gape * 0.2)]), BONE[:4], round_=2, lift=0.08, seam=BLACK)
    f.dots(FIRE[2], (hx + 2, hy - 3 - gape * 0.3), (hx + 3, hy - 3 - gape * 0.3)).dots(BLACK, (hx + 3, hy - 2.9 - gape * 0.3)).line((hx, hy - 5 - gape * 0.3), (hx + 3, hy - 4 - gape * 0.3), TURT[0])
    if p == STRIKE:
        f.vol(ell(hx + 4, hy + 1.6, 2.6, 1.8), R("#5c1420", "#b83848"))
        for yy in (-7, 8):
            f.line((hx - 8, hy + yy), (hx + 8, hy + yy * 0.6), "#c0f8ff", 190).line((hx - 14, hy + yy * 0.8), (hx - 2, hy + yy * 0.7), "#78d0e0", 150)
    return f


# ------------------------------------------------------------------------------------------------
# the Wreck Coast

GHOST = R("#083430", "#105c50", "#209880", "#50d8ac", "#b0ffdc", "#f4fff8")
COAT = R("#1c1420", "#38243c", "#5c3c58", "#8c6080")


def quartermaster(p):
    """The quartermaster still counting a hold that sank: a ghost in a long coat, his lantern held out,
    the keg of shot he throws from under his arm."""
    f = wide(p)
    bob, _ = step(p)
    y = bob
    sway = {WALK1: 1.5, WALK2: -1.5}.get(p, 0)
    f.vol(poly([(10, 18 + y), (22, 18 + y), (23, 25 + y), (19 + sway, 31), (17, 28), (14 + sway, 31.6), (11, 28), (7 + sway, 31)]), GHOST, round_=4, lift=-0.06)
    f.plate([(9, 11 + y), (23, 11 + y), (25, 26 + y), (20, 27 + y), (17.5, 19 + y), (14.5, 19 + y), (12, 27 + y), (6, 26 + y)], COAT, round_=3, seam=BLACK)
    f.line((14, 13 + y), (12, 25 + y), P_GOLD[2]).line((18, 13 + y), (20, 25 + y), P_GOLD[1])
    for k in range(3):
        f.dots(P_GOLD[3], (12, 14 + k * 3 + y), (20, 14 + k * 3 + y))
    f.plate([(14, 12 + y), (18, 12 + y), (18, 20 + y), (14, 20 + y)], GHOST[2:], round_=2).limb([(10, 19 + y), (22, 19 + y)], [1, 1], R("#2c1408", "#744018"), round_=1).dots(P_GOLD[3], (15, 19 + y), (16, 19 + y), (16, 18 + y), (15, 18 + y))
    # head: a drowned face, a beard of weed, tricorne
    f.ball(16.5, 8 + y, 4.2, 4.2, GHOST[1:], seam=BLACK)
    f.dots(BLACK, (14, 7 + y), (15, 7 + y), (18, 7 + y), (19, 7 + y), (14, 8 + y), (19, 8 + y)).dots("#ffffff" if p >= WIND else "#ffe060", (15, 8 + y), (18, 8 + y))
    for k, x in enumerate((13, 14, 15, 16, 17, 18, 19)):
        f.line((x, 10 + y), (x + (k % 3 - 1) * 0.5, 13 + (k * 2) % 4 + y), ("#2c7c44", "#54b05c", "#1c5c38")[k % 3])
    if p == STRIKE:
        f.dots(BLACK, (16, 10 + y), (17, 10 + y), (16, 11 + y), (17, 11 + y))
    f.plate([(8, 5 + y), (12, 0.5 + y), (16.5, 2 + y), (21, 0.5 + y), (25, 5 + y), (20, 4.8 + y), (16.5, 6.4 + y), (13, 4.8 + y)], COAT[:3], round_=2.4, lift=0.06, seam=BLACK)
    f.line((9, 4 + y), (13, 4 + y), P_GOLD[2]).line((20, 4 + y), (24, 4 + y), P_GOLD[2]).dots(BONE[4], (16, 3 + y), (17, 3 + y), (16, 4 + y)).dots(BLACK, (17, 4 + y))
    # lantern arm
    hx, hy = posed(p, (27, 13 + y), (27, 10 + y), (24, 12 + y))
    arm(f, [(22, 13 + y), (25, 15 + y), (hx, hy)], [2.6, 2.2, 1.6], COAT, GHOST[2:], -0.02)
    f.line((hx, hy + 1), (hx, hy + 3), STEEL[3])
    f.vol(poly([(hx - 2, hy + 3), (hx + 2, hy + 3), (hx + 2.6, hy + 9), (hx - 2.6, hy + 9)]), R("#58f0a0", "#c8ffd8", "#ffffff"), round_=2, seam=BLACK).line((hx - 2, hy + 3), (hx + 2, hy + 3), P_GOLD[2]).line((hx - 2, hy + 9), (hx + 2, hy + 9), P_GOLD[1])
    f.glow(hx, hy + 6, 7, "#70ffb0", 90)
    # the keg, thrown
    kx, ky = posed(p, (6, 21 + y), (8, 3 + y), (50, 15 + y))
    hand = posed(p, (6, 18 + y), (7, 7 + y), (30, 13 + y))
    f.vol(capsule((kx - 2, ky), (kx + 2, ky), 4, 4), R("#24120a", "#4c2814", "#7c4824", "#a86c3c"), round_=4, seam=BLACK)
    f.line((kx - 3, ky - 3), (kx - 3, ky + 3), STEEL[3]).line((kx + 2, ky - 3), (kx + 2, ky + 3), STEEL[3]).dots("#fff0a0", (kx, ky - 5), (kx + 1, ky - 6)).dots("#ff9030", (kx + 1, ky - 5), (kx, ky - 6))
    if p == STRIKE:
        for k in range(5):
            f.ball(44 - k * 3.2, 14 + y - k * 0.2, 2 - k * 0.3, 1.8 - k * 0.3, GHOST[2:5])
    arm(f, [(10, 13 + y), ((10 + hand[0]) / 2 - (2 if p < STRIKE else 0), (14 + hand[1]) / 2 + 1), hand], [2.8, 2.5, 1.8], COAT, GHOST[2:], 0.1)
    return f


KRAK = R("#140824", "#301448", "#5c2470", "#984090", "#d87cb0", "#ffd0dc")


def kraken(p):
    """What took the ships: a mantle like a bell, a wheel of arms with a beak in it."""
    f = wide(p)
    t = {STAND: 0, WALK1: 1, WALK2: -1, WIND: 2, STRIKE: 0}[p]
    roots = ((7, 20), (10, 22), (13, 23), (19, 23), (22, 22), (25, 20))
    ends = ((1, 27 + t), (5 - t, 30), (12 + t, 31), (20 - t, 31), (27 + t, 30), (31, 27 - t)) if p != WIND else ((1, 8), (3, 18), (9, 30), (23, 30), (29, 18), (31, 8))
    for k, (a, b) in enumerate(zip(roots, ends)):
        if p == STRIKE and k in (4, 5):
            continue
        out = -4 if k < 3 else 4
        pts = curve(a, (a[0] + out, a[1] + (6 if p != WIND else 0)), b, 10)
        f.limb(pts, [2.4, 2, 1.5, 0.7], KRAK, lift=-0.04 * (k % 2), seam=BLACK)
        for q in pts[2:9:2]:
            f.dots(KRAK[5], (q[0], q[1] + 1))
    if p == STRIKE:
        for y0, y1, x1 in ((20, 8, 52), (23, 24, 60)):
            pts = curve((24, y0), (40, y1 - 7), (x1, y1), 16)
            f.limb(pts, [2.6, 2.4, 2, 1.4, 0.6], KRAK, seam=BLACK)
            for q in pts[3:15:2]:
                f.dots(KRAK[5], (q[0], q[1] + 1.4))
        burst(f, 60, 24, 2, 5, 7, ("#a0f0ff", "#ffffff"))
    b = {WALK1: -1, WIND: 1}.get(p, 0)
    f.vol(poly([(16, -1 + b), (21, 1 + b), (25.5, 9 + b), (25, 19), (21, 23), (11, 23), (7, 19), (6.5, 9 + b), (11, 1 + b)]), KRAK, round_=8, seam=BLACK)
    for s in (-1, 1):
        f.plate([(16 + s * 7, 4 + b), (16 + s * 13, 6 + b), (16 + s * 9, 12 + b)], KRAK[1:5], round_=2, lift=-0.05, seam=BLACK)
    for x, yy, r in ((12, 5, 1.6), (19, 4, 1.1), (15, 9, 1.1), (21, 9, 1.4), (10, 10, 1)):
        f.ball(x, yy + b, r, r, KRAK[3:])
    for x, s in ((11.5, -1), (20.5, 1)):
        f.ball(x, 15.5, 3.2, 2.8, R("#e8a010", "#ffe050", "#ffffff"), seam=BLACK).vol(ell(x, 15.5, 2.2, 0.8), R("#040208", "#100818"))
        f.line((x - 3 * s, 11), (x + 3 * s, 13), KRAK[0]).line((x - 3 * s, 12), (x + 2 * s, 13), KRAK[0])
    f.vol(poly([(13.4, 19), (18.6, 19), (16, 23.6 if p != STRIKE else 25)]), BONE[:4], round_=1.6, seam=BLACK)
    if p >= WIND:
        f.dots("#ffffff", (11, 15), (21, 15))
    return f


# ------------------------------------------------------------------------------------------------
# the Sunken Tombs

LAPIS = R("#0c1440", "#1c2c7c", "#2c50b8", "#5c90e8", "#a8d0ff")
LINEN = R("#4c3c28", "#8c744c", "#c8ac78", "#ecdcac", "#fffae0")
GOLD6 = R("#4c2804", "#94580c", "#d8981c", "#f8d048", "#fff4a8", "#ffffff")


def pharaoh(p):
    """The Tomb Pharaoh: gold and lapis over linen, crook in one hand, flail in the other, a sun
    risen behind his head."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 3
    f.ball(16, 5 + y, 8.6 if p < WIND else 9.4, 8 if p < WIND else 8.6, R("#6c1c08", "#a83008", "#d85410"), lift=-0.1)
    for k in range(12):
        a = k * math.pi / 6 + p * 0.1
        f.line((16 + math.cos(a) * 10, 5 + y + math.sin(a) * 8.8), (16 + math.cos(a) * 12.4, 5 + y + math.sin(a) * 11), "#e87018")
    for x, s in ((13, sw), (19, -sw)):
        f.limb([(x, 22 + y), (x + s / 2, 29.6)], [2.5, 2], LINEN, seam=BLACK).limb([(x + s / 2, 30.4), (x + 3 + s / 2, 30.6)], [1.4, 1], GOLD6[1:4])
        for yy in (25, 27, 29):
            f.line((x - 2 + s / 2, yy), (x + 1 + s / 2, yy - 1), LINEN[1])
    f.vol(joints([(16, 14 + y), (16, 20 + y)], [6, 4.4]), LINEN, round_=5, seam=BLACK)
    f.plate([(10.6, 20 + y), (21.4, 20 + y), (23, 26.6 + y), (9, 26.6 + y)], LINEN[1:], round_=3, seam=BLACK)
    f.plate([(14, 20 + y), (18, 20 + y), (18.6, 28 + y), (13.4, 28 + y)], LAPIS[1:], round_=1.6, seam=GOLD6[1])
    for k in range(3):
        f.line((14, 22 + k * 2 + y), (17, 22 + k * 2 + y), GOLD6[3])
    f.limb([(10.6, 20 + y), (21.4, 20 + y)], [1.1, 1.1], GOLD6, round_=1)
    for k, r in enumerate((6.6, 5, 3.6)):             # the broad collar
        f.vol({q for q in ell(16, 11.4 + y, r, r * 0.72) if q[1] >= 11 + y}, (GOLD6, LAPIS, GOLD6)[k], round_=1, lift=0.1)
    # nemes: striped cloth to the shoulder; the mask; a rearing cobra
    f.vol(poly([(11, 3 + y), (13, -0.6 + y), (19, -0.6 + y), (21, 3 + y), (23.4, 13.4 + y), (19.6, 13.4 + y), (19.6, 6 + y), (12.4, 6 + y), (12.4, 13.4 + y), (8.6, 13.4 + y)]), GOLD6, round_=2.4, seam=BLACK)
    for k in range(5):
        f.line((10 - k * 0.2, 4 + k * 2 + y), (11.6, 4 + k * 2 + y), LAPIS[2]).line((20.4, 4 + k * 2 + y), (22 + k * 0.2, 4 + k * 2 + y), LAPIS[2])
    f.plate([(12.6, 3.4 + y), (19.4, 3.4 + y), (18.8, 9.4 + y), (16, 11.4 + y), (13.2, 9.4 + y)], GOLD6[1:], round_=2.4, lift=0.1)
    f.line((13, 6 + y), (14, 6 + y), LAPIS[0]).line((17, 6 + y), (18, 6 + y), LAPIS[0]).dots("#60f0ff" if p < WIND else "#ffffff", (14, 6 + y), (17, 6 + y)).line((15, 9 + y), (16, 9 + y), GOLD6[0])
    f.vol(poly([(15, 11 + y), (17, 11 + y), (16.4, 14.6 + y), (15.6, 14.6 + y)]), LAPIS[1:4], round_=1).limb([(16, 3 + y), (16, -0.6 + y), (17.4, -1 + y)], [0.9, 0.8, 0.6], GOLD6[1:], lift=0.2)
    # crook (far) and flail (near)
    far = posed(p, (25, 18 + y), (26, 12 + y), (22, 18 + y))
    arm(f, [(21, 13 + y), (24.6, 16 + y), far], [2.2, 1.9, 1.6], LINEN, GOLD6[1:4], -0.05)
    f.limb([(far[0], far[1] + 6), (far[0] + 0.6, far[1] - 8)], [0.8, 0.8], GOLD6, round_=1, seam=BLACK).limb(curve((far[0] + 0.6, far[1] - 8), (far[0] + 1, far[1] - 12), (far[0] + 3.6, far[1] - 9), 8), [0.8, 0.8], GOLD6, round_=1, seam=BLACK)
    hand = posed(p, (8, 19 + y), (4, 9 + y), (25, 15 + y))
    arm(f, [(11, 13 + y), ((11 + hand[0]) / 2 - (2 if p < STRIKE else 0), (14 + hand[1]) / 2 + 1), hand], [2.4, 2, 1.7], LINEN, GOLD6[1:4], 0.06)
    if p == STRIKE:
        f.limb([hand, (34, 12 + y)], [0.9, 0.9], LAPIS[1:], round_=1, seam=BLACK)
        for k, (ex, ey) in enumerate(((54, 7), (58, 14), (54, 21))):
            for q in curve((34, 12 + y), (44, 6 + k * 5 + y), (ex, ey + y), 12)[1:]:
                f.ball(q[0], q[1], 1, 1, GOLD6[2:] if int(q[0]) % 2 else LAPIS[2:])
            burst(f, ex, ey + y, 1, 3.4, 6, ("#fff4a8", "#ffc030"))
    else:
        tip = (hand[0] - 2, hand[1] - 8) if p < WIND else (hand[0] - 1, hand[1] - 8)
        f.limb([hand, tip], [0.9, 0.9], LAPIS[1:], round_=1, seam=BLACK)
        for k in (-1, 0, 1):
            f.limb([tip, (tip[0] - 2 + k * 1.8, tip[1] + 7)], [0.5, 0.9], GOLD6[1:], round_=1)
    return f


SCORP = R("#28120c", "#54280e", "#8c4c14", "#c87c24", "#f4b848", "#fff0a4")


def scourge(p):
    """A scorpion the size of a chapel, its sting a lamp over its back."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for k, x in enumerate((8, 12, 16, 20)):
        s = sw if k % 2 else -sw
        f.limb([(x, 22 + y), (x - 3 + k * 1.4, 19 + y), (x - 4 + k * 2.2 + s * 0.6, 30.6)], [1.5, 1.4, 0.5], SCORP[:5], lift=-0.06, seam=BLACK)
    # tail, arched over, bead by bead
    tail = {WIND: ((4, 21), (-3, 7), (10, 1)), STRIKE: ((5, 21), (2, 1), (30, 4))}.get(p, ((4, 21), (-4, 5), (14, 3)))
    pts = curve(*[(a, b + y) for a, b in tail], n=8)
    for k, q in enumerate(pts[:-1]):
        f.ball(q[0] + 1, q[1], 3 - k * 0.15, 2.8 - k * 0.15, SCORP, seam=SCORP[0])
    tx, ty = pts[-1]
    f.ball(tx + 1, ty + 0.5, 3, 2.8, SCORP[1:], seam=BLACK).ball(tx + 1, ty + 0.5, 1.6, 1.6, R("#a0ff40", "#f0ffb0"))
    sting = [(tx + 3, ty + 1), (tx + 6, ty + 3), (tx + 5, ty + 7)] if p != STRIKE else [(tx + 3, ty + 1), (tx + 14, ty + 4), (tx + 23, ty + 13)]
    f.limb(sting, [1.4, 1.2, 0.4], BONE[1:] if p != STRIKE else SCORP[2:], seam=BLACK)
    if p == STRIKE:
        burst(f, sting[-1][0], sting[-1][1], 1.5, 6, 10, ("#d0ff60", "#fff0a4"))
    # body in plates
    for x, rx in ((7, 5), (11, 6), (15.5, 6.6), (20, 5.6)):
        f.ball(x, 21 + y, rx * 0.9, 5, SCORP, seam=SCORP[0])
    for x in (7, 11, 15):
        f.line((x - 1, 17.5 + y), (x + 2, 17 + y), SCORP[5])
    # head, eyes, two pairs of pincers
    f.ball(23, 21.5 + y, 3.8, 3.4, SCORP, seam=BLACK).dots("#ff3820" if p < WIND else "#ffffff", (23, 20 + y), (25, 20 + y), (24, 19 + y), (26, 21 + y))
    f.limb([(25, 23.6 + y), (26.6, 25 + y)], [1, 0.4], BONE[1:]).limb([(23, 24.4 + y), (24, 26 + y)], [1, 0.4], BONE[1:])
    up = {WIND: -4, STRIKE: -1}.get(p, 0)
    f.limb([(20, 18 + y), (24, 14 + y + up), (26, 13.6 + y + up)], [1.9, 1.7], SCORP, lift=-0.08, seam=BLACK)
    claw(f, 26, 13 + y + up, 2.4, 1.2, SCORP, -0.3)
    if p == STRIKE:
        f.limb([(20, 25 + y), (26, 27 + y)], [2.1, 2], SCORP, seam=BLACK)
        claw(f, 29, 27 + y, 3.2, 0.2, SCORP, 0)
    else:
        f.limb([(18, 25 + y), (22, 27.6 + y + up / 2)], [2.1, 2], SCORP, seam=BLACK)
        claw(f, 24, 27 + y + up / 2, 2.9, 1.3 if p == WIND else 0.8, SCORP, 0)
    return f


# ------------------------------------------------------------------------------------------------
# the Bonefields

ROBE = R("#180408", "#3c0a10", "#701418", "#a82820", "#dc5438")


def shrine_keeper(p):
    """The keeper of the Skull Shrine: an ox's skull for a head, red robes hung with charms, a staff
    with a burning skull of its own."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    sway = sw * 0.5
    f.plate([(11, 11 + y), (21, 11 + y), (24, 22 + y), (27, 31), (5, 31), (8, 22 + y)], ROBE, round_=5, seam=BLACK)
    for x0, x1 in ((12, 9), (20, 23)):
        f.line((x0, 18 + y), (x1 + sway, 30), ROBE[0])
    f.plate([(14, 13 + y), (18, 13 + y), (19, 30), (13, 30)], R("#1c1414", "#3c2c28", "#5c4838"), round_=2)
    for k, yy in enumerate((16, 20, 24, 28)):
        f.ball(16, yy + y * 0.5, 1.4, 1.2, BONE[1:]).dots(BLACK, (15, yy + y * 0.5), (16, yy + y * 0.5))
    f.line((6, 30), (26, 30), P_GOLD[1])
    # mantle of ribs
    for s in (-1, 1):
        for k in range(3):
            f.limb(curve((16 + s * 1.5, 12 + k * 1.8 + y), (16 + s * 7, 11 + k * 1.8 + y), (16 + s * (8.6 - k), 15.4 + k * 1.4 + y), 6), [1, 0.9, 0.5], BONE[1:], round_=1, seam=BLACK)
    # the skull
    for s in (-1, 1):
        f.limb(curve((16 + s * 3, 3 + y), (16 + s * 10, 4 + y), (16 + s * 11, -4 + y), 8), [1.8, 1.6, 1, 0.4], BONE, seam=BLACK)
    f.vol(poly([(11.4, 1 + y), (20.6, 1 + y), (21, 5.4 + y), (18.6, 9 + y), (18, 13 + y), (14, 13 + y), (13.4, 9 + y), (11, 5.4 + y)]), BONE, round_=3, seam=BLACK)
    f.vol(ell(13.6, 6 + y, 1.7, 1.5), R("#140408", "#240810")).vol(ell(18.4, 6 + y, 1.7, 1.5), R("#140408", "#240810"))
    f.dots("#ff5020" if p < WIND else "#ffe890", (13, 6 + y), (18, 6 + y), (14, 6 + y) if p >= WIND else (13, 6 + y)).dots(BLACK, (15, 11 + y), (17, 11 + y), (15, 12 + y))
    f.line((16, 1 + y), (16, 4 + y), BONE[1]).dots("#c02818", (15, 3 + y), (17, 3 + y), (14, 2 + y), (18, 2 + y))
    # staff
    hand = posed(p, (26, 17 + y), (25, 11 + y), (27, 16 + y))
    top = posed(p, (27, 3 + y), (24, -2 + y), (41, 9 + y))
    foot = posed(p, (25.4, 31), (26, 25 + y), (16, 22 + y))
    f.limb([foot, top], [0.9, 0.9], R("#24140c", "#583418", "#8c5c30"), round_=1, seam=BLACK)
    arm(f, [(21, 13 + y), (25, 16 + y), hand], [2.8, 2.5, 1.7], ROBE, BONE[1:4])
    arm(f, [(11, 13 + y), (7, 17 + y), posed(p, (8, 21 + y), (4, 13 + y), (9, 20 + y))], [2.8, 2.6, 1.7], ROBE, BONE[1:4])
    r = 3.4
    for k in range(9):
        a = -math.pi * (k + 0.5) / 9
        l = 3 + (k * 5 + p * 3) % 4
        f.vol(capsule((top[0] + math.cos(a) * 2.4, top[1] + math.sin(a) * 2.4), (top[0] + math.cos(a) * 3, top[1] - 1 + math.sin(a) * (2.4 + l)), 1.4, 0.3), FIRE[1:4], round_=1)
    f.ball(top[0], top[1], r, r * 0.92, BONE, lift=0.1, seam=BLACK).dots(BLACK, (top[0] - 2, top[1]), (top[0] - 1, top[1]), (top[0] + 1, top[1]), (top[0] + 2, top[1]), (top[0], top[1] + 2)).dots("#ffb030", (top[0] - 1, top[1]), (top[0] + 1, top[1]))
    if p == STRIKE:
        for k in range(5):
            f.vol(ell(47 + k * 3.4, 9 + y + math.sin(k * 1.4) * 2, 3.8 - k * 0.6, 3.2 - k * 0.5), FIRE, round_=2)
    if p == WIND:
        for k in range(6):
            a = k * math.pi / 3
            f.dots("#ff9030", (4 + math.cos(a) * 4, 10 + y + math.sin(a) * 4))
        f.ball(4, 10 + y, 2, 2, FIRE[2:])
    return f


def marrow_fiend(p):
    """A hound of other things' bones: ribs with a red heart in them, scythes for forelegs."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.limb(curve((5, 17 + y), (0, 12 + y), (2, 4 + y + sw / 2), 9), [1.5, 1.2, 0.5], BONE, seam=BLACK)
    for k in range(4):
        q = curve((5, 17 + y), (0, 12 + y), (2, 4 + y + sw / 2), 9)[k * 2 + 1]
        f.dots(BONE[4], (q[0] - 1, q[1]), (q[0] - 2, q[1]))
    for x, s in ((6, sw), (10, -sw)):           # hind legs
        f.limb([(x, 19 + y), (x - 2, 24), (x + 1 + s / 2, 27), (x - 1 + s / 2, 30.6)], [2.2, 1.6, 1.4, 0.9], BONE, lift=-0.06 if x > 8 else 0, seam=BLACK)
    # red meat within a cage of ribs
    f.ball(13, 18 + y, 7.6, 5.4, R("#240408", "#580c14", "#981c20", "#e04030"), seam=BLACK)
    f.ball(14, 18.4 + y, 2.6 + (0.8 if p == WIND else 0), 2.4 + (0.8 if p == WIND else 0), FIRE[1:], lift=0.1)
    f.limb([(5, 14.4 + y), (12, 12.6 + y), (20, 13.4 + y)], [1.7, 1.7, 1.9], BONE, seam=BLACK)
    for k, x in enumerate((7, 10, 13, 16, 19)):
        f.limb(curve((x, 13 + y), (x - 3, 19 + y), (x + 0.5, 23.4 + y), 8), [1, 0.9, 0.5], BONE[1:], round_=1)
        f.vol(poly([(x - 1, 13 + y), (x + 1.4, 13 + y), (x - 1, 8.6 + y)]), BONE[1:], round_=1, seam=BLACK)
    # head: a long skull, jaw hung open
    hx, hy, gape = posed(p, (23, 12 + y, 1.4), (20, 8 + y, 3), (31, 13 + y, 3.6))
    f.limb([(19, 14 + y), (hx, hy)], [2, 2], BONE, seam=BLACK)
    f.vol(joints([(hx, hy + 2), (hx + 7, hy + 3 + gape)], [1.6, 1]), BONE, round_=1.6, lift=-0.1, seam=BLACK)
    f.vol(poly([(hx - 3, hy - 3), (hx + 2, hy - 3.6), (hx + 8.6, hy - 0.6), (hx + 8.6, hy + 1.8), (hx - 1, hy + 2.6)]), BONE, round_=2.6, lift=0.06, seam=BLACK)
    f.vol(ell(hx + 1.4, hy - 0.8, 1.6, 1.3), R("#140408", "#240810")).dots("#ff4020" if p < WIND else "#ffe070", (hx + 1, hy - 1), (hx + 2, hy - 1))
    for k in range(4):
        f.dots("#ffffff", (hx + 2 + k * 1.8, hy + 3)).dots("#ffffff", (hx + 2 + k * 1.8, hy + 1.4 + gape + k * 0.2))
    for s in (0, 2):
        f.limb(curve((hx - 2 + s, hy - 3), (hx - 5 + s, hy - 7), (hx - 1 + s, hy - 10), 6), [1.2, 1, 0.4], BONE[:4], seam=BLACK)
    # scythe forelegs
    if p == STRIKE:
        arms = (((18, 18 + y), (26, 24 + y), (38, 26 + y), (52, 20 + y)), ((18, 16 + y), (30, 22 + y), (42, 22 + y), (56, 12 + y)))
        slash(f, (34, 3 + y), (58, 2 + y), (58, 24 + y), ("#fff0e0", "#ff8060", "#c03028"))
    elif p == WIND:
        arms = (((18, 18 + y), (22, 22 + y), (26, 16 + y), (30, 3 + y)), ((17, 17 + y), (13, 10 + y), (12, 4 + y), (19, -3 + y)))
    else:
        arms = (((19, 18 + y), (24, 18 + y), (26 + sw / 2, 23), (24 + sw / 2, 31)), ((17, 18 + y), (20, 22 + y), (20 - sw / 2, 25), (18 - sw / 2, 31)))
    for k, (a, b, c, d) in enumerate(arms):
        f.limb([a, b, c], [2, 1.6, 1.4], BONE, lift=0.06 * k, seam=BLACK)
        f.limb(curve(c, ((c[0] + d[0]) / 2 + 2, (c[1] + d[1]) / 2), d, 8), [1.8, 1.6, 1, 0.3], STEEL[2:], lift=0.1, seam=BLACK)
    return f


SPRITES = {
    "R2 Tesseract": ("cube", tesseract), "R2 Hypercube Warden": ("cube", hypercube_warden),
    "R2 Eye of the Pentagram": ("penta", pentagram_eye), "R2 Elder Watcher": ("penta", elder_watcher),
    "R2 Sentry Captain": ("lost", sentry_captain), "R2 Forgotten Warlord": ("lost", forgotten_warlord),
    "R2 Shellback Champion": ("hermit", shellback), "R2 Ancient Snapper": ("hermit", snapper),
    "R2 Phantom Quartermaster": ("ship", quartermaster), "R2 Abyssal Kraken": ("ship", kraken),
    "R2 Tomb Sentinel": ("sphinx", pharaoh), "R2 Sand Scourge": ("sphinx", scourge),
    "R2 Shrine Keeper": ("skull", shrine_keeper), "R2 Marrow Fiend": ("skull", marrow_fiend),
}
