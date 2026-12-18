"""More of the lands' quest bosses at 32 by 32 (lands32.py has the first): the Jade Garden, the
Dragon's Roost, the Forgotten Kingdom, the Honey Meadow, the Thieves' Bazaar, the Starfall Crater,
the Blightwood and the Frozen Barrow."""
import math

from .big import STAND, WALK1, WALK2, WIND, STRIKE, R, Fig, capsule, curve, ell, joints, poly
from .camps32 import BLACK, P_GOLD, step
from .lands32 import BONE, FIRE, STEEL, arm, burst, posed, slash, wide

# ------------------------------------------------------------------------------------------------
# the Jade Garden

ONI = R("#30060c", "#6c1014", "#b0241c", "#e84c30", "#ff9060", "#ffd0a8")
TIGER = R("#4c2808", "#a8640c", "#eca828", "#ffdc70")


def oni(p):
    """An oni in a tiger's skin, a studded iron club on his shoulder."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for x, s in ((11.5, sw), (20.5, -sw)):
        f.limb([(x, 20 + y), (x + s / 2, 25), (x + s / 2, 30)], [3.6, 3, 2.4], ONI, seam=BLACK)
        f.limb([(x + s / 2, 30.2), (x + 3.4 + s / 2, 30.6)], [1.9, 1.5], ONI[1:])
        for q in (2, 4):
            f.dots(BONE[3], (x + q + s / 2, 31))
        f.vol(ell(x + s / 2, 27.4, 2.8, 1.1), P_GOLD, round_=1)
    f.vol(joints([(16, 12 + y), (16, 19 + y)], [8, 6.8]), ONI, round_=6, seam=BLACK)
    f.line((12, 14 + y), (15, 15 + y), ONI[1]).line((17, 15 + y), (20, 14 + y), ONI[1]).line((16, 16 + y), (16, 20 + y), ONI[1]).line((13, 18 + y), (19, 18 + y), ONI[1])
    f.plate([(9, 19.6 + y), (23, 19.6 + y), (25, 26 + y), (20, 25 + y), (16, 28 + y), (12, 25 + y), (7, 26 + y)], TIGER, round_=2.4, seam=BLACK)
    for a, b in (((10, 22), (12, 23)), ((14, 21), (15, 24)), ((19, 21), (18, 24)), ((22, 22), (21, 24)), ((16, 25), (17, 26))):
        f.line((a[0], a[1] + y), (b[0], b[1] + y), BLACK)
    for k in range(7):                          # great prayer beads
        a = math.pi * (k + 0.5) / 7
        f.ball(16 + math.cos(a) * 6.4, 10.6 + y + math.sin(a) * 4.4, 1.4, 1.4, R("#143c28", "#2c8c58", "#8cf0b0"), lift=0.1)
    # head: wild white hair, tusks, two horns
    for k in range(9):
        a = math.pi + math.pi * k / 8
        f.vol(capsule((16 + math.cos(a) * 4.4, 5 + y + math.sin(a) * 3), (16 + math.cos(a) * 9, 6 + y + math.sin(a) * 5 + (2 if k in (0, 8) else 0)), 1.8, 0.4), BONE[1:], round_=1.6)
    f.ball(16, 6.4 + y, 5, 4.8, ONI, seam=BLACK)
    for s in (-1, 1):
        f.limb(curve((16 + s * 2.6, 2.4 + y), (16 + s * 5, 0 + y), (16 + s * 4, -4 + y), 6), [1.4, 1.1, 0.4], P_GOLD, lift=0.1, seam=BLACK)
        f.line((16 + s * 1.4, 5.4 + y), (16 + s * 4, 4 + y), "#ffffff")
        f.dots("#ffe040" if p < WIND else "#ffffff", (16 + s * 2 - (s < 0), 6 + y), (16 + s * 3 - (s < 0), 6 + y))
    f.vol(ell(16, 9.2 + y, 3.4, 1.5 if p < STRIKE else 2.3), R("#1c0408", "#3c0c10"))
    for x in (13, 18):
        f.vol(poly([(x - 0.4, 10.6 + y), (x + 1.6, 10.6 + y), (x + 0.6, 6.6 + y)]), BONE[2:], round_=1)
    for x in (14, 15, 16, 17):
        f.dots("#ffffff", (x, 8 + y))
    # far fist
    far = posed(p, (26.5, 20 + y), (27, 11 + y), (12, 21 + y))
    arm(f, [(23, 12 + y), (27.4, 15.4 + y), far], [3.2, 2.8, 2.3], ONI, ONI[1:5], -0.04)
    # the kanabo
    hand = posed(p, (6, 18 + y), (7, 5 + y), (29, 15 + y))
    a, b = posed(p, ((6.6, 22 + y), (3.6, 3 + y)), ((4, 8 + y), (19, -1 + y)), ((26, 13 + y), (55, 19 + y)))
    f.limb([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), b], [1, 2, 3.4], STEEL[:5], round_=2.6, seam=BLACK)
    n = math.hypot(b[0] - a[0], b[1] - a[1])
    ux, uy = (b[0] - a[0]) / n, (b[1] - a[1]) / n
    for k in range(5):
        t = 0.42 + k * 0.14
        for s in (-1, 0, 1):
            o = s * (1.2 + t * 2)
            f.dots(STEEL[5], (a[0] + (b[0] - a[0]) * t - uy * o, a[1] + (b[1] - a[1]) * t + ux * o))
    f.limb([a, (a[0] + ux * 5, a[1] + uy * 5)], [1.1, 1.1], R("#5c1420", "#a83038"), round_=1)
    if p == STRIKE:
        slash(f, (32, 0 + y), (56, -3 + y), (61, 17 + y), ("#ffe0b0", "#ff8040", "#b02818"))
    arm(f, [(9, 12 + y), ((9 + hand[0]) / 2 - (2.5 if p < STRIKE else 0), (13 + hand[1]) / 2 + 1.5), hand], [3.4, 3, 2.4], ONI, ONI[1:5])
    return f


JADE = R("#08281c", "#105038", "#1c8458", "#44bc80", "#98ecb4", "#f0fff0")
MOSS = R("#1c3010", "#3c5c1c", "#6c9430", "#a8cc58")


def jade_golem(p):
    """A temple guard carved from one piece of jade: a lion's mane, gold seams where it was mended, moss
    in every join and a little tree on its shoulder."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for x, s in ((10.5, sw), (21.5, -sw)):
        f.plate([(x - 4 + s / 2, 22 + y), (x + 4 + s / 2, 22 + y), (x + 4.6 + s / 2, 31), (x - 4.6 + s / 2, 31)], JADE, round_=3, seam=BLACK)
        f.line((x - 4 + s / 2, 27), (x + 4 + s / 2, 27), P_GOLD[2])
    f.plate([(5, 11 + y), (27, 11 + y), (25, 23 + y), (16, 26 + y), (7, 23 + y)], JADE, round_=6, seam=BLACK)
    for a, b in (((9, 13), (13, 18)), ((13, 18), (11, 23)), ((22, 12), (19, 17)), ((19, 17), (23, 21))):
        f.line((a[0], a[1] + y), (b[0], b[1] + y), P_GOLD[3]).line((a[0], a[1] + 1 + y), (b[0], b[1] + 1 + y), P_GOLD[1])
    f.ball(16, 18 + y, 3, 3, P_GOLD, seam=BLACK).ball(16, 18 + y, 1.8, 1.8, R("#e83040", "#ff90a0") if p >= WIND else R("#20b8a0", "#b0fff0"))
    # head with a curled mane
    for k in range(9):
        a = math.pi * 0.9 + math.pi * 1.2 * k / 8
        f.ball(16 + math.cos(a) * 6.4, 8 + y + math.sin(a) * 5.8, 2.1, 2, JADE[1:], seam=JADE[0])
    f.vol(poly([(11, 4 + y), (21, 4 + y), (22, 9 + y), (19.6, 13.4 + y), (12.4, 13.4 + y), (10, 9 + y)]), JADE[1:], round_=3, lift=0.1, seam=BLACK)
    e = "#ffe060" if p < WIND else "#ffffff"
    f.line((11, 6 + y), (14, 7 + y), JADE[0]).line((17, 7 + y), (20, 6 + y), JADE[0]).dots(e, (12, 8 + y), (13, 8 + y), (18, 8 + y), (19, 8 + y))
    f.vol(ell(16, 9.4 + y, 1.8, 1.2), JADE[3:]).line((12, 11 + y), (19, 11 + y), JADE[0]).dots("#ffffff", (12, 12 + y), (19, 12 + y), (14, 12 + y), (17, 12 + y))
    # moss and a little pine
    for x, yy, r in ((7, 11, 2.6), (25, 11.4, 2.2), (9, 22.6, 1.6)):
        f.vol(ell(x, yy + y, r, 1.5), MOSS, round_=1)
    f.limb([(25, 10 + y), (26, 6 + y), (24.6, 4 + y)], [0.8, 0.6], R("#301808", "#704420"))
    for x, yy, r in ((24, 3, 3), (27.6, 5, 2.2), (22, 5, 1.8)):
        f.vol(ell(x, yy + y, r, 1.4), MOSS, round_=1.2, seam=MOSS[0])
    # arms of stacked stone, a great square fist
    def stone_arm(sx, pts, big):
        for k, q in enumerate(pts[:-1]):
            f.ball(q[0], q[1], 3.4, 3, JADE, lift=-0.05 if sx > 16 else 0.06, seam=BLACK)
        q = pts[-1]
        f.vol(poly([(q[0] - big, q[1] - big * 0.8), (q[0] + big, q[1] - big * 0.8), (q[0] + big, q[1] + big * 0.8), (q[0] - big, q[1] + big * 0.8)]), JADE, round_=2.6, lift=0.1, seam=BLACK)
        for s in (-0.4, 0.2):
            f.line((q[0] + big * s, q[1] - big * 0.1), (q[0] + big * s, q[1] + big * 0.7), JADE[0])
        f.line((q[0] - big, q[1] - big * 0.7), (q[0] + big - 1, q[1] - big * 0.7), P_GOLD[2])
    stone_arm(27, posed(p, ((27, 15 + y), (28, 24 + y)), ((27, 12 + y), (28, 6 + y)), ((26, 16 + y), (27, 23 + y))), 3.4)
    if p == STRIKE:
        stone_arm(5, ((9, 15 + y), (19, 17 + y), (29, 20 + y), (41, 23 + y)), 6.4)
        burst(f, 48, 25, 3, 10, 13, ("#98ecb4", "#f0fff0", "#44bc80"), 0.15)
        for x, yy in ((53, 18), (57, 25), (50, 14)):
            f.ball(x, yy, 1.4, 1.2, JADE[1:])
    else:
        stone_arm(5, posed(p, ((5, 15 + y), (4.4, 24 + y)), ((5, 10 + y), (7, 3 + y)), None), 4.2)
    return f


# ------------------------------------------------------------------------------------------------
# the Dragon's Roost

WYRM = R("#28040c", "#5c0c14", "#a01c18", "#dc4420", "#ff8840", "#ffd090")
WING = R("#3c0818", "#70101c", "#a82c20", "#d85c30")
BELLY = R("#8c4818", "#d08c38", "#ffd070", "#fff4c0")


def matriarch(p):
    """The matriarch of the roost on the wing: crowned with horns, her belly lit from inside."""
    f = wide(p)
    up = {STAND: -4, WALK1: 3, WALK2: -1, WIND: -8, STRIKE: 4}[p]
    y = {WALK1: -1, WIND: -1}.get(p, 0)
    for s in (1, -1):
        root = (16 + s * 4, 14 + y)
        elbow, tip = (16 + s * 10, 8 + y + up * 0.5), (16 + s * 15.4, 8 + y + up)
        hems = [(16 + s * 15, 15 + y + up * 0.5), (16 + s * 11.5, 17 + y + up * 0.3), (16 + s * 10, 21 + y), (16 + s * 6, 19 + y)]
        f.vol(poly([root, elbow, tip] + hems), WING, round_=4, lift=-0.1, seam=BLACK)
        for h in (hems[0], hems[1], hems[2]):
            f.line(elbow, h, WYRM[1])
        f.limb([root, elbow, tip], [1.7, 1.4, 0.6], WYRM[1:], round_=1.6, seam=BLACK).vol(capsule(elbow, (elbow[0], elbow[1] - 3), 0.9, 0.3), BONE[2:])
    f.limb(curve((16, 21 + y), (14, 31 + y), (23, 29 + y + up * 0.2), 10), [3.4, 2.4, 1.5, 0.6], WYRM, seam=BLACK)
    f.vol(poly([(22, 26.4 + y + up * 0.2), (27.6, 29 + y + up * 0.2), (22.4, 31.6 + y + up * 0.2)]), WYRM[2:], round_=1.4, seam=BLACK)
    f.ball(16, 16.5 + y, 5.4, 7, WYRM, seam=BLACK)
    f.vol(ell(16.6, 17 + y, 3, 5.6), BELLY if p < WIND else R("#ff8010", "#ffc840", "#fff8b0", "#ffffff"), round_=2)
    for k in range(4):
        f.line((14, 14 + k * 2 + y), (19, 14 + k * 2 + y), BELLY[0])
    for s in (-1, 1):
        f.limb([(16 + s * 3.4, 21 + y), (16 + s * 4.6, 25 + y)], [1.8, 1.2], WYRM, seam=BLACK)
        for q in (-1, 0, 1):
            f.dots(BONE[4], (16 + s * 4.6 + q, 27 + y))
    hx, hy = posed(p, (19, 6 + y), (15, 4.6 + y), (24, 8 + y))
    f.limb([(16, 13 + y), ((16 + hx) / 2 - 1, (12 + hy) / 2 + y * 0), (hx, hy)], [3.2, 2.8, 2.8], WYRM, seam=BLACK)
    for k, (dx, l) in enumerate(((-2, 6), (0, 8), (2, 6))):
        f.limb(curve((hx - 1 + dx * 0.4, hy - 1.4), (hx - 5 + dx, hy - 3 - k), (hx - 7 + dx * 1.6, hy - l), 6), [1.2, 0.9, 0.3], BONE[:4], seam=BLACK)
    gape = posed(p, 0.4, 1.4, 3)
    f.vol(joints([(hx, hy + 1.4), (hx + 5.4, hy + 2 + gape)], [1.7, 0.9]), WYRM[1:], round_=1.4, lift=-0.06, seam=BLACK)
    f.vol(poly([(hx - 2.6, hy - 2.6), (hx + 2, hy - 2.6), (hx + 7, hy - 0.4), (hx + 7, hy + 1.6), (hx - 2, hy + 2.2)]), WYRM, round_=2.4, lift=0.08, seam=BLACK)
    f.dots("#ffe050", (hx + 1, hy - 1), (hx + 2, hy - 1)).dots(BLACK, (hx + 2, hy - 1), (hx + 6, hy)).dots("#ffffff", (hx + 3, hy + 2), (hx + 5, hy + 2))
    if p == STRIKE:
        f.vol(poly([(hx + 7, hy + 1.6), (44, hy - 4), (58, hy - 5), (62, hy + 2), (58, hy + 11), (44, hy + 8), (hx + 7, hy + 3.6)]), FIRE, round_=7)
        f.vol(poly([(hx + 8, hy + 2), (46, hy + 0), (54, hy + 2), (46, hy + 5)]), FIRE[3:], round_=2)
        for x, yy in ((48, -7), (56, -8), (52, 13), (42, 11)):
            f.dots(FIRE[2], (x, hy + yy), (x + 1, hy + yy))
    return f


DRAKE = R("#0c0a14", "#201c2c", "#383248", "#585068", "#887c98", "#c8bcd0")


def elder_drake(p):
    """The oldest drake, gone to obsidian: fire shows in every crack of him, and his back smokes."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    hot = ("#ff9020", "#ffd060") if p < WIND else ("#ffd060", "#ffffff")
    f.limb(curve((6, 20 + y), (-2, 22 + y), (1, 11 + y + sw / 2), 10), [3.6, 2.6, 1.4, 0.4], DRAKE, seam=BLACK)
    for x, s in ((23, -sw), (10.6, sw)):
        f.limb([(x, 21 + y), (x - 1 + s / 2, 26), (x + s / 2, 30)], [3.6, 2.8, 2.6], DRAKE, lift=-0.08 if x > 20 else 0, seam=BLACK)
        for q in (-1, 1, 3):
            f.dots(BONE[3], (x + q + s / 2, 31))
    f.ball(13, 17.4 + y, 10.4, 7.8, DRAKE, seam=BLACK)
    f.vol({q for q in ell(14, 18.6 + y, 9, 6.8) if q[1] > 21 + y}, WYRM[1:4], round_=2)
    for pts in (((6, 14), (9, 17), (7, 21)), ((12, 11), (14, 16), (12, 20)), ((18, 12), (18, 17), (21, 20)), ((9, 17), (14, 16))):
        for a, b in zip(pts, pts[1:]):
            f.line((a[0], a[1] + y), (b[0], b[1] + y), hot[0])
        f.dots(hot[1], (pts[0][0], pts[0][1] + y), (pts[1][0], pts[1][1] + y))
    for k, (x, yy, h) in enumerate(((4, 13, 5), (8, 10.6, 7), (12.6, 9.6, 8), (17, 10.4, 6))):
        f.vol(poly([(x - 2, yy + 2 + y), (x + 2.4, yy + 2 + y), (x - 1.6, yy - h + y)]), DRAKE[1:], round_=1.5, seam=BLACK).line((x, yy + 1 + y), (x - 1, yy - h * 0.4 + y), hot[0])
    hx, hy, gape = posed(p, (24, 13 + y, 0.6), (21, 8 + y, 2), (32, 15 + y, 4))
    f.limb([(18, 16 + y), ((18 + hx) / 2, (15 + hy) / 2), (hx, hy)], [4.6, 4, 3.8], DRAKE, seam=BLACK)
    f.vol(joints([(hx, hy + 2), (hx + 6.4, hy + 2.6 + gape)], [2.4, 1.4]), DRAKE, round_=2, lift=-0.08, seam=BLACK)
    if gape > 1:
        f.vol(ell(hx + 4, hy + 2, 2.6, gape * 0.5 + 0.4), FIRE[2:])
    f.vol(poly([(hx - 3.6, hy - 3.6), (hx + 2, hy - 4), (hx + 8, hy - 1.4), (hx + 8.4, hy + 1.6), (hx - 2, hy + 2.6)]), DRAKE, round_=2.8, lift=0.08, seam=BLACK)
    f.dots(hot[1], (hx + 1, hy - 2), (hx + 2, hy - 2), (hx + 2, hy - 1)).dots(hot[0], (hx + 7, hy - 1))
    for k in range(3):
        f.dots("#ffffff", (hx + 2 + k * 2, hy + 2)).dots("#ffffff", (hx + 2 + k * 2, hy + 1 + gape))
    f.limb(curve((hx - 2, hy - 3), (hx - 6, hy - 6), (hx - 3, hy - 10), 7), [1.6, 1.3, 0.4], DRAKE[2:], lift=0.06, seam=BLACK)
    f.limb(curve((hx + 1, hy - 3.6), (hx - 1, hy - 7), (hx + 3, hy - 10), 7), [1.4, 1.1, 0.4], DRAKE[2:], seam=BLACK)
    if p == STRIKE:
        for k, (x, r) in enumerate(((44, 2.6), (49, 3.6), (55, 4.6))):
            f.ball(x, hy + 2 + k * 0.6, r, r, FIRE, seam="#5c0c04").vol(ell(x - 0.6, hy + 1.4 + k * 0.6, r * 0.5, r * 0.5), FIRE[3:])
        burst(f, 55, hy + 3, 5.4, 8, 10, ("#ffd060", "#ff6010"))
    return f


# ------------------------------------------------------------------------------------------------
# the Forgotten Kingdom

INK = R("#0c0c30", "#1c2058", "#343c90", "#5c6cd0", "#a0b0ff", "#e8ecff")
ARC = R("#146478", "#28c0d8", "#90f8ff", "#ffffff")


def book(f, x, y, c, open_):
    if open_:
        f.vol(poly([(x - 3.4, y - 1.4), (x, y), (x, y + 2.6), (x - 3.4, y + 1.2)]), BONE[1:], round_=1, seam=c[0]).vol(poly([(x, y), (x + 3.4, y - 1.4), (x + 3.4, y + 1.2), (x, y + 2.6)]), BONE[1:], round_=1, seam=c[0])
        f.line((x - 3, y + 2), (x, y + 3), c[1]).line((x, y + 3), (x + 3, y + 2), c[1])
    else:
        f.vol(poly([(x - 2, y - 2.6), (x + 2, y - 2.6), (x + 2, y + 2.6), (x - 2, y + 2.6)]), c, round_=1, seam=BLACK).dots(P_GOLD[3], (x, y))


def archmage(p):
    """The court's last archmage, reading still: a robe with the night sky in it, four books that
    turn round him, an eye of cold light where his face was."""
    f = wide(p)
    bob, _ = step(p)
    y = bob
    t = {STAND: 0, WALK1: 0.5, WALK2: 1, WIND: 1.6, STRIKE: 2.2}[p]
    orbit = [(16 + math.cos(t + k * math.pi / 2) * 12.6, 14 + y + math.sin(t + k * math.pi / 2) * 5, math.sin(t + k * math.pi / 2)) for k in range(4)]
    cols = (R("#5c1018", "#b02830"), R("#14481c", "#2c9040"), R("#5c3808", "#c08020"), R("#3c1458", "#8c38b8"))
    for k, (bx, by, d) in enumerate(orbit):
        if d <= 0:
            book(f, bx, by, cols[k], p >= WIND)
    f.plate([(11, 12 + y), (21, 12 + y), (24, 24 + y), (26, 29), (21, 28), (19, 31.6), (16, 29), (13, 31.6), (11, 28), (6, 29), (8, 24 + y)], INK, round_=5, seam=BLACK)
    for x, yy in ((12, 18), (19, 17), (10, 24), (21, 23), (17, 25), (14, 21), (22, 27)):
        f.dots("#ffffff", (x, yy + y * 0.5))
    for a, b in (((12, 18), (14, 21)), ((14, 21), (19, 17)), ((14, 21), (17, 25)), ((17, 25), (21, 23))):
        f.line((a[0], a[1] + y * 0.5), (b[0], b[1] + y * 0.5), INK[4], 150)
    f.limb([(16, 13 + y), (16, 29)], [0.9, 0.9], P_GOLD, round_=1)
    # collar like wings, hood, light
    for s in (-1, 1):
        f.vol(poly([(16 + s * 3, 14 + y), (16 + s * 8.6, 12 + y), (16 + s * 8, 3 + y), (16 + s * 4.4, 8 + y)]), INK[1:], round_=2, seam=BLACK).line((16 + s * 8, 4 + y), (16 + s * 8, 11 + y), P_GOLD[2])
    f.vol(poly([(16, -2 + y), (20, 1 + y), (21.4, 8 + y), (19, 13 + y), (13, 13 + y), (10.6, 8 + y), (12, 1 + y)]), INK, round_=3.4, lift=0.06, seam=BLACK)
    f.vol(ell(16, 7.8 + y, 3.4, 4), R("#04040c", "#080818"))
    r = 2 if p < WIND else 2.8
    f.ball(16, 7.4 + y, r, r * 0.8, ARC).dots(BLACK, (16, 7 + y)).glow(16, 7.4 + y, 6, "#60e8ff", 90)
    f.line((13, 3 + y), (18, 3 + y), P_GOLD[2]).dots(ARC[2], (15, 2 + y), (16, 2 + y))
    # hands, staffless: he writes on the air
    h1 = posed(p, (7, 19 + y), (7, 7 + y), (6, 18 + y))
    h2 = posed(p, (25, 19 + y), (25, 7 + y), (28, 15 + y))
    arm(f, [(12, 14 + y), ((12 + h1[0]) / 2 - 2, 17 + y), h1], [2.6, 2.8, 1.6], INK, BONE[1:4])
    arm(f, [(20, 14 + y), ((20 + h2[0]) / 2 + 1, 17 + y), h2], [2.6, 2.8, 1.6], INK, BONE[1:4], -0.02)
    if p == WIND:
        for k in range(20):
            a = k * math.pi / 10
            f.dots(ARC[2] if k % 2 else ARC[1], (16 + math.cos(a) * 13, 3 + y + math.sin(a) * 4))
    if p == STRIKE:
        for rr, c in ((8, ARC[1]), (5.4, ARC[2])):
            for k in range(44):
                a = k * math.pi / 22
                f.dots(c, (46 + math.cos(a) * rr * 0.62, 15 + y + math.sin(a) * rr))
        for k in range(3):
            a0, a1 = k * 2.094 + 0.4, (k + 1) * 2.094 + 0.4
            f.line((46 + math.cos(a0) * 5, 15 + y + math.sin(a0) * 8), (46 + math.cos(a1) * 5, 15 + y + math.sin(a1) * 8), "#ffffff")
        f.limb([(30, 15 + y), (44, 15 + y), (62, 15 + y)], [0.7, 1.4, 1.6], ARC, round_=1.4)
    for k, (bx, by, d) in enumerate(orbit):
        if d > 0:
            book(f, bx, by + 3, cols[k], p >= WIND)
    return f


REGAL = R("#2c2438", "#584c6c", "#9088a4", "#ccc8d8", "#f4f4fc", "#ffffff")
CRIM = R("#2c0410", "#5c0c20", "#9c1c30", "#d84048")


def champion(p):
    """The king's champion in white plate gone grey, a crown he took off the king, a sword with the
    kingdom's light still in it."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.plate([(9, 10 + y), (23, 10 + y), (26 + sw / 2, 28), (21, 26), (17 + sw / 2, 31), (12, 27), (5 + sw / 2, 30)], CRIM, round_=4, lift=-0.12)
    for x, s in ((12, sw), (20, -sw)):
        f.limb([(x, 20 + y), (x + s / 2, 25), (x + s / 2, 30)], [3.2, 2.7, 2.4], REGAL, seam=BLACK)
        f.ball(x + s / 2, 25, 2, 1.7, P_GOLD).limb([(x + s / 2, 30.4), (x + 3.2 + s / 2, 30.6)], [1.8, 1.2], REGAL[:4], seam=BLACK)
    f.vol(joints([(16, 13 + y), (16, 19 + y)], [7, 5.2]), REGAL, round_=5, seam=BLACK)
    f.vol(poly([(16, 10 + y), (19.4, 14 + y), (16, 20 + y), (12.6, 14 + y)]), CRIM, round_=2, seam=P_GOLD[1])
    f.line((16, 11 + y), (16, 18 + y), P_GOLD[3]).line((14, 13 + y), (18, 13 + y), P_GOLD[3])
    f.plate([(10.6, 19 + y), (21.4, 19 + y), (22.4, 24.6 + y), (18, 24 + y), (16, 27 + y), (14, 24 + y), (9.6, 24.6 + y)], REGAL[1:], round_=2, seam=BLACK)
    f.limb([(10.6, 19.4 + y), (21.4, 19.4 + y)], [1, 1], P_GOLD, round_=1)
    # helm and crown
    f.ball(16.4, 6.6 + y, 4.6, 5, REGAL, seam=BLACK)
    f.plate([(12.6, 6 + y), (21, 6 + y), (19.6, 12 + y), (16.6, 13 + y), (13.6, 12 + y)], REGAL[1:], round_=2, lift=0.06)
    f.line((13, 8 + y), (20, 8 + y), BLACK).dots("#ffb030" if p < WIND else "#ffffff", (14, 8 + y), (15, 8 + y), (18, 8 + y), (19, 8 + y)).line((16, 9 + y), (16, 12 + y), REGAL[0]).line((17, 9 + y), (17, 12 + y), REGAL[0])
    f.vol(poly([(11.4, 4.6 + y), (11, -0.6 + y), (13.6, 2 + y), (16.4, -2 + y), (19.2, 2 + y), (21.8, -0.6 + y), (21.4, 4.6 + y)]), P_GOLD, round_=1.6, lift=0.1, seam=BLACK)
    f.dots("#ff4060", (16, 2 + y), (16, 3 + y)).dots("#60c0ff", (13, 3 + y), (20, 3 + y))
    for s in (-1, 1):
        f.ball(16 + s * 7, 11 + y, 3.7, 3, REGAL, lift=0.08, seam=BLACK).line((16 + s * 7 - 3, 12 + y), (16 + s * 7 + 2, 12 + y), P_GOLD[2])
    # both hands on the greatsword
    a, b = posed(p, ((7, 20 + y), (3, -2 + y)), ((7, 8 + y), (31, -2 + y)), ((26, 17 + y), (62, 15 + y)))
    n = math.hypot(b[0] - a[0], b[1] - a[1])
    ux, uy = (b[0] - a[0]) / n, (b[1] - a[1]) / n
    if p == STRIKE:
        slash(f, (28, -2 + y), (60, -6 + y), (62, 24 + y), ("#ffffff", "#ffe080", "#d07030"))
    f.limb([(a[0] + ux * 3, a[1] + uy * 3), b], [1.9, 1.5], R("#b07820", "#ffd060", "#fff8d0", "#ffffff"), round_=1.4, lift=0.12, seam=BLACK)
    f.limb([(a[0] + ux * 3 - uy * 3.6, a[1] + uy * 3 + ux * 3.6), (a[0] + ux * 3 + uy * 3.6, a[1] + uy * 3 - ux * 3.6)], [1, 1], P_GOLD, round_=1, seam=BLACK)
    f.limb([(a[0] - ux * 3, a[1] - uy * 3), (a[0] + ux * 2, a[1] + uy * 2)], [0.8, 0.8], CRIM, round_=1)
    arm(f, [(23, 13 + y), posed(p, (20, 18 + y), (21, 10 + y), (25, 17 + y)), (a[0] - ux * 1.6 + 1, a[1] - uy * 1.6)], [2.6, 2.3, 1.9], REGAL, lift=0.0)
    arm(f, [(9, 13 + y), posed(p, (5.6, 17 + y), (4.6, 12 + y), (17, 19 + y)), (a[0], a[1])], [2.8, 2.4, 2], REGAL, lift=0.1)
    return f


# ------------------------------------------------------------------------------------------------
# the Honey Meadow

BEE = R("#3c1c04", "#94540c", "#e89c18", "#ffd040", "#fff090", "#ffffff")
CHIT = R("#0c080c", "#201418", "#3c2828", "#645048")
WINGS = R("#78a8c8", "#b4dcf0", "#e8f8ff", "#ffffff")


def wings(f, x, y, p, big=1.0):
    beat = {STAND: 0, WALK1: 1, WALK2: 0, WIND: 1, STRIKE: 0}[p]
    for s in (-1, 1):
        for k, (dx, dy, rx, ry) in enumerate(((9, -5, 6.4, 3), (8, 0, 4.6, 2.2))):
            q = {(a, b) for a, b in ell(0, 0, rx * big, ry * big)}
            an = -0.5 * s + (0.5 * s if beat else 0) + 0.5 * k * s
            pix = {(int(x + s * dx * big + a * math.cos(an) - b * math.sin(an)), int(y + dy * big + (2 if beat else -1) + a * math.sin(an) + b * math.cos(an))) for a, b in q}
            f.vol(pix, WINGS, round_=2, lift=-0.1, seam="#4c7890")
            f.line((x + s * 3, y), (x + s * dx * big * 1.4, y + dy * big + (2 if beat else -1)), "#6898b4", 180)


def guard_bee(p):
    """A bee of the royal guard: gilt helm and breastplate, a glaive as long as he is."""
    f = wide(p)
    y = {WALK1: -1, WIND: -1}.get(p, 0)
    wings(f, 15, 12 + y, p)
    f.vol(poly([(11, 18 + y), (20, 18 + y), (20.6, 24 + y), (16, 31 + y), (11, 24 + y)]), BEE, round_=4, seam=BLACK)
    for yy, w in ((21, 5), (24.4, 4), (27.4, 2.4)):
        f.limb([(15.8 - w, yy + y), (15.8 + w, yy + y)], [0.9, 0.9], CHIT, round_=1)
    f.limb([(16, 29.6 + y), (17, 32 + y)], [0.9, 0.3], STEEL[3:])
    for s in (-1, 1):
        f.limb([(16 + s * 3, 18 + y), (16 + s * 6, 22 + y), (16 + s * 5, 26 + y)], [1.1, 0.9, 0.6], CHIT, seam=BLACK)
    f.ball(16, 15 + y, 6, 5, P_GOLD, seam=BLACK)
    f.vol(poly([(16, 11 + y), (19, 14 + y), (16, 19 + y), (13, 14 + y)]), BEE[1:], round_=1.6, seam=BEE[0]).dots("#ff4848", (15, 14 + y), (16, 14 + y), (15, 15 + y), (16, 15 + y))
    for k in range(9):
        f.vol(ell(11.4 + k * 1.2, 10.8 + y + (k % 2), 1.2, 1.3), BEE[3:], round_=1)
    f.ball(16.4, 6.6 + y, 4.8, 4.2, BEE, seam=BLACK)
    for x in (13.6, 19.6):
        f.ball(x, 7.4 + y, 1.7, 2.2, R("#140c1c", "#3c2c54", "#ffffff"))
    f.vol(poly([(11.6, 5.4 + y), (16.4, 0.6 + y), (21.2, 5.4 + y), (19, 5 + y), (16.4, 7 + y), (13.8, 5 + y)]), P_GOLD, round_=2, lift=0.08, seam=BLACK)
    f.limb(curve((16, 1 + y), (11, -3 + y), (8, 3 + y), 7), [1.2, 1.6, 0.6], R("#701420", "#c83038", "#ff7868"), seam=BLACK)
    for s in (-1, 1):
        f.limb([(16.4 + s * 2, 2 + y), (16.4 + s * 5, -1 + y)], [0.6, 0.8], CHIT)
    a, b = posed(p, ((25, 30), (24.4, 1 + y)), ((3, 17 + y), (30, 6 + y)), ((16, 17 + y), (54, 16 + y)))
    n = math.hypot(b[0] - a[0], b[1] - a[1])
    ux, uy = (b[0] - a[0]) / n, (b[1] - a[1]) / n
    f.limb([a, b], [0.8, 0.8], R("#341808", "#7c4418", "#b87838"), round_=1, seam=BLACK)
    f.vol(poly([(b[0] + ux * 5, b[1] + uy * 5), (b[0] + uy * 3.4 + ux * 1, b[1] - ux * 3.4 + uy * 1), (b[0] - ux * 4, b[1] - uy * 4), (b[0] - uy * 1.2, b[1] + ux * 1.2)]), BEE[2:], round_=1.4, lift=0.1, seam=BLACK)
    if p == STRIKE:
        slash(f, (34, 3 + y), (58, 0 + y), (60, 20 + y), ("#fff8c0", "#ffc830", "#c07010"), 200)
    h = posed(p, (24.6, 17 + y), (21, 10 + y), (27, 17 + y))
    arm(f, [(20, 14 + y), (23.4, 16 + y), h], [1.7, 1.4, 1.2], CHIT, BEE[1:4])
    arm(f, [(12, 14 + y), posed(p, (8, 17 + y), (8, 15 + y), (15, 18 + y)), posed(p, (9, 20 + y), (9, 14 + y), (20, 17 + y))], [1.7, 1.4, 1.2], CHIT, BEE[1:4], 0.1)
    return f


HORN = R("#2c0808", "#6c1810", "#b83c14", "#f07820", "#ffb850", "#ffeca8")


def hornet_queen(p):
    """The hornets' queen: a waist like thread, a striped belly coiled under her to the sting, a crown
    of her own comb."""
    f = wide(p)
    y = {WALK1: 1, WIND: 1}.get(p, 2)
    wings(f, 15, 11 + y, p, 1.12)
    # belly
    path = {WIND: ((14, 17 + y), (4, 19 + y), (6, 30 + y)), STRIKE: ((14, 17 + y), (10, 30 + y), (34, 25 + y))}.get(p, ((14, 17 + y), (5, 24 + y), (16, 29 + y)))
    pts = curve(*path, n=9)
    for k, q in enumerate(pts):
        r = 1.4 + 3.6 * math.sin(math.pi * min(1, (k + 0.6) / 8.6)) ** 0.8
        f.ball(q[0], q[1], r, r, HORN[1:] if k % 2 else CHIT, seam=BLACK if k % 2 else None)
    e, d = pts[-1], pts[-2]
    n = math.hypot(e[0] - d[0], e[1] - d[1]) or 1
    ux, uy = (e[0] - d[0]) / n, (e[1] - d[1]) / n
    l = 7 if p < STRIKE else 22
    f.limb([e, (e[0] + ux * l, e[1] + uy * l - (2 if p == STRIKE else 0))], [1.3, 0.3], R("#8cff50", "#e0ffb0", "#ffffff") if p >= WIND else STEEL[2:], lift=0.1, seam=BLACK)
    if p == STRIKE:
        burst(f, e[0] + ux * l, e[1] + uy * l - 2, 1, 5, 9, ("#c0ff60", "#ffffff"))
    f.limb([(14, 17 + y), (16, 14 + y)], [1.3, 1.6], CHIT, seam=BLACK)
    f.ball(17, 12.6 + y, 5, 4.2, HORN, seam=BLACK)
    for k in range(8):
        f.vol(ell(13 + k * 1.1, 10 + y + (k % 2) * 0.8, 1.2, 1.3), HORN[4:], round_=1)
    for k, (x1, y1, x2, y2) in enumerate(((21, 18, 24, 23), (19, 19, 20, 25), (22, 15, 27, 19))):
        t = -3 if p == WIND else 0
        f.limb([(18, 14 + y), (x1 + 1, y1 + y + t / 2), (x2, y2 + y + t)], [1.1, 0.9, 0.4], CHIT, seam=BLACK)
    f.ball(19, 6.6 + y, 4.8, 4.2, HORN, seam=BLACK)
    for x in (17, 22):
        f.vol(ell(x, 6.6 + y, 1.7, 2.3), R("#180408", "#58101c", "#ff5060"), round_=1.6).dots("#ffffff", (x - 1, 5 + y))
    g = 1.4 if p >= WIND else 0
    for s in (-1, 1):
        f.limb(curve((19.6 + s * 1.4, 10 + y), (19.6 + s * (3 + g), 12 + y), (19.6 + s * 0.6, 13.6 + y), 5), [0.9, 0.8, 0.3], BONE[1:], seam=BLACK)
        f.limb(curve((19 + s * 2, 3.4 + y), (19 + s * 5, 0 + y), (19 + s * 8, 2 + y), 6), [0.6, 0.6, 0.9], CHIT)
    f.vol(poly([(14.6, 4 + y), (14, -1 + y), (16.6, 1 + y), (19, -2.4 + y), (21.4, 1 + y), (24, -1 + y), (23.4, 4 + y)]), P_GOLD, round_=1.5, lift=0.12, seam=BLACK).dots("#ff5068", (18, 1 + y), (19, 1 + y), (18, 2 + y), (19, 2 + y))
    return f


# ------------------------------------------------------------------------------------------------
# the Thieves' Bazaar

SILK = R("#0c2c30", "#145458", "#208c84", "#48ccb0", "#a8f4d8")
SKIN = R("#4c2414", "#8c4c28", "#c88048", "#f0b478", "#ffdcac")


def scimitar(f, a, b, bow, hot=False):
    pts = curve(a, ((a[0] + b[0]) / 2 + bow[0], (a[1] + b[1]) / 2 + bow[1]), b, 14)
    f.limb(pts, [0.9, 1.3, 1.7, 1.8, 1.4, 0.4], R("#b0781c", "#ffd050", "#fff4b0", "#ffffff") if hot else STEEL[2:], round_=1.4, lift=0.12, seam=BLACK)
    f.ball(a[0], a[1], 1.7, 1.3, P_GOLD, seam=BLACK)


def bandit_king(p):
    """The king of the bazaar's thieves: a turban with somebody else's ruby, a sash of keys, a
    scimitar for each hand."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.plate([(9, 11 + y), (22, 11 + y), (19, 25 + y), (14 - sw, 30), (9 - sw, 27), (4 - sw, 29)], CRIM, round_=3, lift=-0.14)
    for x, s in ((12, sw), (20, -sw)):
        f.vol(poly([(x - 3, 20 + y), (x + 3, 20 + y), (x + 4 + s / 2, 26), (x + 1.6 + s / 2, 29), (x - 1.6 + s / 2, 29), (x - 4 + s / 2, 26)]), SILK, round_=3, seam=BLACK)
        f.limb([(x + s / 2, 30), (x + 3 + s / 2, 30), (x + 4.4 + s / 2, 28)], [1.4, 1.2, 0.5], P_GOLD, seam=BLACK)
    f.vol(joints([(16, 13 + y), (16, 18 + y)], [6.4, 5]), SKIN, round_=5, seam=BLACK)
    for s in (-1, 1):
        f.plate([(16 + s * 2.4, 9 + y), (16 + s * 6.4, 10 + y), (16 + s * 5.4, 20 + y), (16 + s * 2.8, 19 + y)], R("#3c1448", "#6c2478", "#a848a8"), round_=2, lift=0.08, seam=BLACK).line((16 + s * 2.6, 10 + y), (16 + s * 3, 18 + y), P_GOLD[3])
    f.ball(16, 14 + y, 1.4, 1.4, P_GOLD).line((13, 10 + y), (15, 13 + y), P_GOLD[2]).line((18, 10 + y), (17, 13 + y), P_GOLD[2])
    f.limb([(10.4, 19.6 + y), (21.6, 19.6 + y)], [1.8, 1.8], CRIM, round_=1.6, seam=BLACK)
    for k, x in enumerate((11, 13, 19, 21)):
        f.line((x, 21 + y), (x, 23 + y + k % 2), P_GOLD[3]).dots(P_GOLD[3], (x + 1, 23 + y + k % 2))
    f.ball(16, 20 + y, 1.7, 1.5, P_GOLD, lift=0.1)
    # head
    f.ball(16.6, 7.4 + y, 4, 4, SKIN, seam=BLACK)
    f.vol(poly([(12.4, 8 + y), (20.8, 8 + y), (20, 11.4 + y), (17, 14 + y), (14, 11.4 + y)]), R("#100808", "#28181c", "#483038"), round_=1.6)
    f.line((15, 9 + y), (18, 9 + y), SKIN[3]).dots("#ffffff", (15, 7 + y), (19, 7 + y)).dots(BLACK, (16, 7 + y), (20, 7 + y), (14, 6 + y), (15, 6 + y), (18, 6 + y), (19, 6 + y))
    if p == STRIKE:
        f.line((15, 10 + y), (18, 10 + y), "#ffffff")
    f.ball(16.4, 3 + y, 5.8, 3.4, BONE[1:], seam=BLACK)
    f.line((11, 4 + y), (19, 1 + y), BONE[1]).line((13, 5 + y), (21, 2 + y), BONE[1]).line((11, 2 + y), (16, 0 + y), BONE[1])
    f.ball(17, 2.6 + y, 1.6, 1.8, R("#8c0c20", "#f03048", "#ffc0c8"), lift=0.2, seam=P_GOLD[2])
    f.limb(curve((17, 1 + y), (19, -4 + y), (24, -2 + y), 6), [0.8, 1.6, 0.8], SILK[2:], seam=BLACK)
    # arms and blades
    if p == STRIKE:
        arm(f, [(22, 13 + y), (27, 12 + y), (31, 11 + y)], [2.5, 2.1, 1.7], SKIN, SKIN[1:], -0.03)
        scimitar(f, (32, 11 + y), (50, 3 + y), (2, 4), True)
        arm(f, [(10, 14 + y), (18, 19 + y), (28, 19 + y)], [2.5, 2.1, 1.7], SKIN, SKIN[1:], 0.06)
        scimitar(f, (30, 19 + y), (52, 24 + y), (2, 4), True)
        slash(f, (40, -1 + y), (64, 6 + y), (56, 28 + y), ("#fff4b0", "#ffc030", "#c07818"))
    elif p == WIND:
        arm(f, [(22, 13 + y), (27, 12 + y), (26, 7 + y)], [2.5, 2.1, 1.7], SKIN, SKIN[1:], -0.03)
        scimitar(f, (26, 6 + y), (14, -2 + y), (3, -4), True)
        arm(f, [(10, 13 + y), (4, 14 + y), (5, 9 + y)], [2.5, 2.1, 1.7], SKIN, SKIN[1:], 0.06)
        scimitar(f, (5, 8 + y), (14, -3 + y), (-5, -2), True)
    else:
        arm(f, [(22, 13 + y), (26, 17 + y), (26, 20 + y)], [2.5, 2.1, 1.7], SKIN, SKIN[1:], -0.03)
        scimitar(f, (26, 20 + y), (30, 7 + y), (4, 2))
        arm(f, [(10, 13 + y), (6, 17 + y), (6, 21 + y)], [2.5, 2.1, 1.7], SKIN, SKIN[1:], 0.06)
        scimitar(f, (6, 21 + y), (1.6, 8 + y), (-4, 2))
    return f


IDOL = R("#3c1c04", "#804408", "#c88010", "#f8c030", "#ffec80", "#fffce0")


def effigy(p):
    """A golden idol nobody could steal, because it walks: four arms, a face on each cheek, an emerald
    in its brow and a flame in every palm."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for k in range(16):
        a = math.pi + math.pi * k / 15
        f.vol(capsule((16 + math.cos(a) * 8, 8 + y + math.sin(a) * 7), (16 + math.cos(a) * (12.6 if k % 2 else 11), 8 + y + math.sin(a) * (11.6 if k % 2 else 10)), 1.1, 0.4), IDOL[1:5], round_=1, lift=-0.1)
    for k in range(34):
        a = math.pi * 0.96 + math.pi * 1.08 * k / 33
        f.dots(IDOL[4], (16 + math.cos(a) * 9, 8 + y + math.sin(a) * 8))
    for x, s in ((12, sw), (20, -sw)):
        f.limb([(x, 22 + y), (x + s / 2, 26), (x + s / 2, 30)], [3.4, 2.6, 2.6], IDOL, seam=BLACK).limb([(x - 1 + s / 2, 30.4), (x + 3 + s / 2, 30.6)], [1.6, 1.4], IDOL)
        f.line((x - 2 + s / 2, 27), (x + 2 + s / 2, 27), "#28a888")
    # far arms
    raised = {WIND: -6, STRIKE: -2}.get(p, 0)
    ends = {0: (29, 10 + y + raised), 1: (28, 21 + y + raised / 2), 2: (3, 10 + y + raised), 3: (4, 21 + y + raised / 2)}
    if p == STRIKE:
        ends[0], ends[1] = (30, 9 + y), (30, 20 + y)
    for k, e in ends.items():
        s = 1 if k < 2 else -1
        root = (16 + s * 5.4, 13 + y + (k % 2) * 3)
        f.limb([root, (16 + s * 10.4, 15 + y + (k % 2) * 4), e], [2.2, 1.8, 1.6], IDOL, seam=BLACK)
        f.dots("#28a888", (16 + s * 10, 15 + y + (k % 2) * 4), (16 + s * 10, 14 + y + (k % 2) * 4))
        r = 2.2 if p < WIND else 3
        f.vol(poly([(e[0] - r * 0.7, e[1] - 1.6), (e[0] + r * 0.7, e[1] - 1.6), (e[0] + 0.4, e[1] - 2.6 - r * 1.6)]), FIRE, round_=1.4)
    f.vol(joints([(16, 13.6 + y), (16, 20 + y)], [6, 5.4]), IDOL, round_=5, seam=BLACK)
    for k, r in enumerate((6, 4.4)):
        f.vol({q for q in ell(16, 11.6 + y, r, r * 0.7) if q[1] >= 12 + y}, (R("#105c4c", "#28a888", "#80f0d0"), IDOL[1:])[k], round_=1, lift=0.1)
    f.ball(16, 18.6 + y, 2, 2, R("#8c0c20", "#f03048", "#ffc0c8"), lift=0.1, seam=IDOL[0])
    f.plate([(10.6, 21.4 + y), (21.4, 21.4 + y), (22, 25 + y), (16, 27.4 + y), (10, 25 + y)], IDOL, round_=2, seam=BLACK)
    for x in (12, 16, 20):
        f.line((x, 22 + y), (x, 25 + y), IDOL[1])
    # face
    f.vol(poly([(11.4, 4 + y), (20.6, 4 + y), (20.6, 9 + y), (16, 13 + y), (11.4, 9 + y)]), IDOL, round_=3, lift=0.08, seam=BLACK)
    f.vol(poly([(10.6, 4.6 + y), (11.4, 0.6 + y), (16, -2 + y), (20.6, 0.6 + y), (21.4, 4.6 + y)]), IDOL[1:], round_=2.4, lift=0.12, seam=BLACK)
    f.vol(poly([(16, 0 + y), (17.8, 2 + y), (16, 4.4 + y), (14.2, 2 + y)]), R("#0c6c38", "#28d070", "#c0ffd8"), round_=1.2, seam=IDOL[0])
    e = "#fff8c0" if p < WIND else "#ffffff"
    f.line((12, 6 + y), (14, 7 + y), IDOL[0]).line((17, 7 + y), (19, 6 + y), IDOL[0]).dots("#ff4020" if p >= WIND else "#20b888", (13, 7 + y), (14, 7 + y), (18, 7 + y), (17, 7 + y)).line((14, 10 + y), (17, 10 + y), IDOL[0]).dots(e, (16, 8 + y))
    if p == STRIKE:
        for (x, yy) in ((46, 7), (54, 14), (46, 21)):
            f.vol(poly([(x - 12, yy + y), (x, yy - 3 + y), (x + 5, yy + y), (x, yy + 3 + y)]), FIRE, round_=2.4)
            f.ball(x + 1, yy + y, 2.2, 2, FIRE[2:])
    return f


# ------------------------------------------------------------------------------------------------
# the Starfall Crater

NOVA = R("#100c34", "#24206c", "#4840b0", "#8478f0", "#c8c0ff", "#ffffff")


def star_prism(p):
    """A prism that fell with the star: white light goes in, and what comes out has edges."""
    f = wide(p)
    y = {WALK1: -1, WALK2: 0.6, WIND: -1}.get(p, 0)
    t = p * 0.22
    for k in range(6):
        a = t + k * math.pi / 3
        x, yy = 16 + math.cos(a) * 12.4, 16 + y + math.sin(a) * 10.6
        c = (R("#7c1430", "#f04060", "#ffc0c8"), R("#804008", "#f89828", "#ffe8b0"), R("#686010", "#e8d830", "#ffffc8"), R("#106030", "#30d070", "#c8ffd8"), R("#104c80", "#30a8f0", "#c8ecff"), R("#501c80", "#a850f0", "#e8c8ff"))[k]
        dx, dy = math.cos(a), math.sin(a)
        f.vol(poly([(x + dx * 3.4, yy + dy * 3.4), (x - dy * 1.9, yy + dx * 1.9), (x - dx * 3, yy - dy * 3), (x + dy * 1.9, yy - dx * 1.9)]), c, round_=1.4, seam=BLACK)
        f.line((16 + dx * 5, 16 + y + dy * 5), (x - dx * 3, yy - dy * 3), c[1], 130)
    top, bot = (16, 1 + y), (16, 31 + y)
    f.vol(poly([top, (23.4, 12 + y), (16, 17 + y), (8.6, 12 + y)]), NOVA[2:], round_=3, lift=0.1, seam=BLACK)
    f.vol(poly([(8.6, 12 + y), (16, 17 + y), bot]), NOVA[1:5], round_=2, seam=NOVA[0])
    f.vol(poly([(23.4, 12 + y), bot, (16, 17 + y)]), NOVA[0:4], round_=2, seam=NOVA[0])
    f.line(top, (16, 17 + y), NOVA[5]).line((8, 12 + y), (16, 17 + y), NOVA[5]).line((16, 17 + y), (23, 12 + y), NOVA[4])
    r = 3 if p < WIND else 4.4
    for k in range(8):
        a = k * math.pi / 4 + t
        f.vol(capsule((16, 13.4 + y), (16 + math.cos(a) * (r + (3 if k % 2 else 1)), 13.4 + y + math.sin(a) * (r + (3 if k % 2 else 1))), 1.2, 0.3), R("#ffe890", "#ffffff"), round_=1)
    f.ball(16, 13.4 + y, r * 0.7, r * 0.7, R("#fff0a0", "#ffffff"))
    if p == STRIKE:
        for k, c in enumerate(("#ff5068", "#ffa030", "#f8e838", "#40e080", "#40b0ff", "#b060ff")):
            for w in (0, 1):
                f.line((22, 14 + y), (62, 2 + k * 5 + w + y), c, 235)
        f.limb([(20, 14 + y), (30, 14 + y)], [2, 2.4], R("#c8c0ff", "#ffffff"), round_=2)
    return f


COMET = R("#081c44", "#103c84", "#2078d0", "#58c0ff", "#b8f0ff", "#ffffff")


def comet_wraith(p):
    """A wraith with a comet for a heart: hooded in burning ice, its robe the tail it fell with."""
    f = wide(p)
    y = {WALK1: -1, WIND: -1}.get(p, 0)
    sway = {STAND: 0, WALK1: 1, WALK2: -1, WIND: -1, STRIKE: -2}[p]
    for k, (x0, l, c) in enumerate(((10, 31, 0), (13, 29, 1), (16, 32, 0), (19, 28, 1), (22, 30, 0))):
        f.limb(curve((16 + (x0 - 16) * 0.6, 15 + y), (x0 - 1 + sway, 22), (x0 - 5 + sway * 2.4 + (k % 2) * 2, l), 10), [4, 3.2, 2, 0.5], COMET[c:c + 5], lift=-0.04 * k, seam=BLACK if k in (0, 4) else None)
    for x, yy in ((6, 21), (3, 27), (12, 28), (25, 24), (9, 25), (20, 30)):
        f.dots("#ffffff", (x + sway, yy)).dots(COMET[3], (x + 1 + sway, yy))
    f.ball(16, 16 + y, 6, 5, COMET, seam=BLACK)
    r = 2.7 if p < WIND else 3.8
    f.ball(16.4, 16.4 + y, r, r, R("#68d0ff", "#e0faff", "#ffffff"), lift=0.1).glow(16.4, 16.4 + y, 8, "#80e0ff", 110)
    f.vol(poly([(13, 1 + y), (19, 0 + y), (23, 5 + y), (22.4, 11 + y), (19, 14 + y), (12, 14 + y), (9.6, 8 + y)]), COMET, round_=4, lift=0.06, seam=BLACK)
    for k, (x, yy, ex, ey) in enumerate(((12, 3, 5, -1), (10.4, 7, 2, 6), (15, 1.4, 10, -4), (10.4, 11, 4, 13))):
        f.vol(capsule((x, yy + y), (ex, ey + y + sway * 0.4), 1.8, 0.3), COMET[2:], round_=1.4)
    f.vol(ell(18, 8 + y, 3.6, 4), R("#020814", "#061430"))
    f.vol(poly([(15.4, 7 + y), (17.4, 8 + y), (15.8, 8.8 + y)]), R("#a0f4ff", "#ffffff")).vol(poly([(21, 7 + y), (19, 8 + y), (20.8, 8.8 + y)]), R("#a0f4ff", "#ffffff"))
    h = posed(p, ((27, 19 + y), (6, 20 + y)), ((26, 6 + y), (5, 7 + y)), ((29, 14 + y), (24, 18 + y)))
    for k, (sx, (ex, ey)) in enumerate(zip((21, 11), h)):
        f.limb([(sx, 13 + y), ((sx + ex) / 2 + (1 if k == 0 else -1), (15 + ey) / 2 + 1), (ex, ey)], [2.3, 2, 1.3], COMET[1:], lift=0.04 * k, seam=BLACK)
        for q in (-1, 0, 1):
            f.line((ex, ey), (ex + (2.6 if p != WIND else q), ey + (q * 1.6 if p != WIND else -3)), COMET[5])
    if p == STRIKE:
        f.vol(poly([(30, 15 + y), (42, 10 + y), (54, 11 + y), (60, 16 + y), (54, 21 + y), (42, 21 + y)]), COMET[1:], round_=5)
        f.ball(54, 16 + y, 5.4, 5, R("#58c0ff", "#b8f0ff", "#ffffff"), seam=COMET[1])
        burst(f, 54, 16 + y, 6, 9.4, 12, ("#b8f0ff", "#ffffff"))
    if p == WIND:
        f.ball(15.6, -0.6 + y, 4.4, 3, R("#58c0ff", "#b8f0ff", "#ffffff"))
    return f


# ------------------------------------------------------------------------------------------------
# the Blightwood

ROT = R("#140c14", "#2c1c2c", "#503448", "#7c5468", "#ac8090")
CAP = R("#2c0c34", "#601c5c", "#a83484", "#e864a8", "#ffb0d0", "#ffffff")
GILL = R("#6c5840", "#b09c74", "#e8dcb4", "#ffffff")
SPORE = R("#4c7010", "#98d020", "#e0ff70", "#ffffff")


def toadstool(f, x, y, w, h, lean=0, ramp=CAP, stalk=True):
    if stalk:
        f.limb([(x - lean, y + h), (x, y)], [w * 0.36, w * 0.28], GILL, seam=BLACK)
    f.vol({q for q in ell(x, y, w, w * 0.4) if q[1] >= y - 0.5}, GILL[:3], round_=1)
    f.vol({q for q in ell(x, y, w, w * 0.78) if q[1] < y + 0.8}, ramp, round_=w * 0.7, lift=0.06, seam=BLACK)
    for k, (dx, dy) in enumerate(((-0.5, -0.35), (0.1, -0.5), (0.55, -0.2))):
        f.vol(ell(x + dx * w, y + dy * w, max(0.9, w * 0.16), max(0.8, w * 0.13)), ramp[4:], round_=1)


def mycelial_horror(p):
    """What the wood grows from: a heap of rot with a mouth down its middle, caps all over its back,
    roots for hands."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for k, (x, e, l) in enumerate(((7, 1, 30), (11, 8, 31.6), (16, 16, 31), (21, 24, 31.6), (25, 31, 30))):
        f.limb(curve((x, 22 + y), (e, 24), (e + (sw if k % 2 else -sw) * 0.5, l), 7), [2.6, 2, 0.8], ROT, seam=BLACK)
    for x, yy, w, h in ((5, 10, 4, 7), (25.6, 9, 4.4, 8), (10, 4.6, 4.8, 8), (21, 3.4, 4, 9)):
        toadstool(f, x, yy + y, w, h, (x - 16) * -0.3)
    f.vol(poly([(5, 14 + y), (11, 8.6 + y), (21, 8.6 + y), (27.4, 14 + y), (28, 23 + y), (22, 28.6 + y), (10, 28.6 + y), (4, 23 + y)]), ROT, round_=8, seam=BLACK)
    for pts in (((6, 18), (9, 15), (12, 12)), ((26, 18), (23, 14), (20, 11)), ((7, 24), (10, 25))):
        for a, b in zip(pts, pts[1:]):
            f.line((a[0], a[1] + y), (b[0], b[1] + y), SPORE[1])
    toadstool(f, 15.6, 7 + y, 5.6, 4, 0)
    # eyes in a scatter, the mouth
    for k, (x, yy, r) in enumerate(((10, 14, 1.9), (21.4, 13.4, 2.1), (14, 12.4, 1.2), (18, 12.6, 1), (24.6, 17.6, 1.2), (7.6, 18.4, 1.3))):
        f.ball(x, yy + y, r, r, SPORE[1:], seam=BLACK)
        if r > 1.5:
            f.dots(BLACK, (x, yy + y), (x, yy - 1 + y))
    w = posed(p, 3, 2, 5)
    f.vol(poly([(16, 15 + y), (16 + w, 20 + y), (16, 28 + y), (16 - w, 20 + y)]), R("#1c040c", "#580c24", "#a82040"), round_=2, seam=BLACK)
    for k in range(5):
        yy = 16.6 + k * 2.1
        ww = w * (1 - abs(yy - 20.4) / 8)
        f.vol(poly([(16 - ww - 0.8, yy - 0.8 + y), (16 - ww - 0.8, yy + 0.8 + y), (16 - ww * 0.2, yy + y)]), GILL[1:], round_=1).vol(poly([(16 + ww + 0.8, yy - 0.8 + y), (16 + ww + 0.8, yy + 0.8 + y), (16 + ww * 0.2, yy + y)]), GILL[1:], round_=1)
    # arms of root
    if p == STRIKE:
        pts = curve((26, 19 + y), (38, 10 + y), (48, 22 + y), 12)
        f.limb(pts, [3.4, 2.8, 2.6], ROT, seam=BLACK)
        for q in (-5, -1.6, 1.6, 5):
            f.limb([pts[-1], (56, 21 + q * 0.7 + y), (61, 23 + q * 1.5 + y)], [1.6, 1.1, 0.4], ROT[1:], seam=BLACK)
        for k in range(12):
            f.dots(SPORE[1 + k % 3], (44 + (k * 7) % 18, 6 + (k * 5) % 11 + y))
    else:
        for s in (-1, 1):
            e = (16 + s * (14 if p != WIND else 11), (26 if p != WIND else 4) + y)
            f.limb([(16 + s * 10, 18 + y), (16 + s * 14.6, (20 if p != WIND else 12) + y), e], [2.8, 2.2, 1.9], ROT, lift=0.05, seam=BLACK)
            for q in (-2, 0, 2):
                f.limb([e, (e[0] + q + s * 0.6, e[1] + (4 if p != WIND else -4))], [0.9, 0.4], ROT[1:])
    return f


BARK = R("#1c140c", "#3c2c18", "#645028", "#94783c", "#c8b068")
OLD = R("#3c0c08", "#801c10", "#c83c1c", "#f07838", "#ffc080", "#ffffff")


def rotcap(p):
    """The eldest rotcap: a bent old man of a mushroom, moss for a beard, a staff with a lantern of
    glowing spores."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for x, s in ((12, sw), (20, -sw)):
        f.limb([(x, 24 + y), (x + s / 2, 29.6)], [3, 2.8], BARK, seam=BLACK)
        for q in (-3, 0, 3):
            f.limb([(x + s / 2, 30), (x + q + s / 2, 31.4)], [1.2, 0.5], BARK)
    f.vol(poly([(10, 13 + y), (22, 13 + y), (24, 22 + y), (21, 27.4 + y), (11, 27.4 + y), (8, 22 + y)]), GILL, round_=5, seam=BLACK)
    for x in (11, 14, 18, 21):
        f.line((x, 16 + y), (x + (x - 16) * 0.2, 26 + y), GILL[0])
    for x, yy in ((8, 20), (24.4, 22)):
        toadstool(f, x, yy + y, 2.4, 1, 0, OLD, False)
    # face: heavy brows, a root of a nose, a beard of moss
    f.vol(poly([(11, 18 + y), (21.6, 18 + y), (20.6, 25 + y), (17.6, 29 + y), (15.4, 26 + y), (13.6, 29 + y), (11.6, 25 + y)]), R("#24340c", "#4c6c18", "#84a830", "#c0dc68"), round_=2.4, lift=0.08, seam=BLACK)
    f.limb([(16.4, 15 + y), (17.4, 19 + y)], [1.2, 1.5], GILL[1:], lift=0.14)
    e = SPORE[1] if p < WIND else SPORE[3]
    f.vol(ell(13.4, 15.8 + y, 1.6, 1.3), R("#180c08", "#2c1810")).vol(ell(19.6, 15.8 + y, 1.6, 1.3), R("#180c08", "#2c1810")).dots(e, (13, 15 + y), (14, 15 + y), (19, 15 + y), (20, 15 + y))
    f.line((11, 14 + y), (15, 15 + y), BARK[1]).line((18, 15 + y), (22, 14 + y), BARK[1])
    # the cap: three tiers, torn at the rim
    f.vol({q for q in ell(16, 9.4 + y, 13.6, 3.4) if q[1] >= 8.6 + y}, GILL, round_=1.6, seam=BLACK)
    for x in range(4, 29, 3):
        f.line((16 + (x - 16) * 0.5, 10 + y), (16 + (x - 16) * 0.8, 11 + y), GILL[0])
    f.vol({q for q in ell(16, 9 + y, 14.6, 9.6) if q[1] < 9.6 + y - (1.4 if (q[0] % 7) in (2, 3) else 0)}, OLD, round_=8, lift=0.04, seam=BLACK)
    for x, yy, r in ((7, 6, 2), (13, 2.6, 2.4), (20.6, 3.4, 1.6), (25, 7, 1.6), (17, 7, 1.3)):
        f.vol(ell(x, yy + y, r, r * 0.7), OLD[4:], round_=1.4, seam=OLD[1])
    # staff
    hand = posed(p, (27, 20 + y), (26, 14 + y), (28, 19 + y))
    top = posed(p, (28.4, 9 + y), (25, 3 + y), (44, 13 + y))
    f.limb([posed(p, (27, 31), (27, 25 + y), (14, 24 + y)), hand, top], [1, 1, 1.2], BARK, round_=1.4, seam=BLACK)
    arm(f, [(22, 19 + y), (25, 21 + y), hand], [2, 1.8, 1.6], GILL, BARK[1:])
    arm(f, [(10, 19 + y), (6, 22 + y), posed(p, (6, 25 + y), (4, 15 + y), (7, 24 + y))], [2, 1.8, 1.6], GILL, BARK[1:])
    f.ball(top[0], top[1], 2.4 if p < WIND else 3.2, 2.6 if p < WIND else 3.4, SPORE, lift=0.1, seam=BLACK).glow(top[0], top[1], 7, "#b0f040", 110)
    if p == STRIKE:
        for k, r in enumerate((4.6, 3.8, 2.8, 1.8)):
            f.vol(ell(49 + k * 4, 13 + y + math.sin(k * 1.7) * 3, r, r * 0.9), SPORE[:3], round_=2.4)
        burst(f, 46, 13 + y, 5, 9, 11, ("#e0ff70", "#98d020"))
    return f


# ------------------------------------------------------------------------------------------------
# the Frozen Barrow

RIME = R("#0c2040", "#1c4878", "#3c88b8", "#78c8e8", "#c8f4ff", "#ffffff")


def barrow_colossus(p):
    """The barrow's giant, buried in irons and walked out in them: ice for flesh, a coffin's lid for a
    shield, a fist of frozen grave."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for x, s in ((10.6, sw), (21.4, -sw)):
        f.limb([(x, 21 + y), (x + s / 2, 30)], [4, 3.6], RIME, seam=BLACK)
        f.vol(poly([(x - 4 + s / 2, 25), (x + 4 + s / 2, 25), (x + 4.4 + s / 2, 28.6), (x - 4.4 + s / 2, 28.6)]), STEEL, round_=2, seam=BLACK).dots(STEEL[5], (x - 2 + s / 2, 26), (x + 2 + s / 2, 26))
    f.vol(poly([(6, 11 + y), (12, 7.6 + y), (20, 7.6 + y), (26, 11 + y), (23, 22 + y), (16, 25 + y), (9, 22 + y)]), RIME, round_=7, seam=BLACK)
    f.vol(ell(16, 16 + y, 3.4, 3.6), R("#0c3c8c", "#2c90f0", "#a0f0ff", "#ffffff"), round_=2.4)
    for a, b in (((8, 12), (24, 21)), ((24, 12), (8, 21))):       # chains crossed on its chest
        for k in range(10):
            q = (a[0] + (b[0] - a[0]) * k / 9, a[1] + (b[1] - a[1]) * k / 9 + y)
            f.dots(STEEL[4 if k % 2 else 2], q, (q[0] + 1, q[1])).dots(STEEL[0], (q[0], q[1] + 1))
    f.vol(poly([(9, 20 + y), (23, 20 + y), (23.6, 24 + y), (16, 26.6 + y), (8.4, 24 + y)]), STEEL, round_=2, seam=BLACK)
    # spikes of ice off its shoulders, the head set low in an iron helm
    for x, yy, ex, ey in ((8, 10, 4, 1), (11, 8, 9, -1), (21, 8, 23, -1), (24, 10, 28, 1), (6, 12, 0.6, 6), (26, 12, 31.4, 6)):
        f.vol(capsule((x, yy + y), (ex, ey + y), 2.2, 0.3), RIME[2:], round_=1.6, seam=BLACK)
    f.ball(16.4, 8 + y, 4.8, 4.6, RIME, lift=0.08, seam=BLACK)
    f.vol(poly([(11.4, 8 + y), (12, 3.4 + y), (16.4, 1.4 + y), (20.8, 3.4 + y), (21.4, 8 + y), (17.6, 7.4 + y), (17.6, 10.6 + y), (15.2, 10.6 + y), (15.2, 7.4 + y)]), STEEL, round_=2.4, lift=0.1, seam=BLACK)
    f.dots("#70f0ff" if p < WIND else "#ffffff", (13, 9 + y), (14, 9 + y), (19, 9 + y), (18, 9 + y))
    for k in range(5):
        f.line((13 + k * 1.6, 12 + y), (13 + k * 1.6, 13.6 + (k * 2) % 3 + y), RIME[4])
    # the coffin lid (far) and the fist
    s = posed(p, 0, -1, 2)
    f.limb([(24, 13 + y), (27, 17 + y)], [3, 2.6], RIME, lift=-0.05, seam=BLACK)
    if p != STRIKE:
        f.vol(poly([(24 + s, 13 + y), (27.6 + s, 11 + y), (31.4 + s, 13 + y), (31.4 + s, 24 + y), (29.6 + s, 30 + y), (25.6 + s, 30 + y), (23.6 + s, 24 + y)]), STEEL[:5], round_=2.4, lift=0.12, seam=BLACK)
        f.line((27.6 + s, 14 + y), (27.6 + s, 26 + y), STEEL[5]).line((25.6 + s, 18 + y), (29.6 + s, 18 + y), STEEL[5])
        pts = posed(p, [(8, 13 + y), (4, 18 + y), (5, 24 + y)], [(8, 13 + y), (3, 9 + y), (6, 3 + y)], None)
        q, r = pts[-1], 4.2
    else:
        pts = [(9, 14 + y), (20, 18 + y), (32, 17 + y), (43, 19 + y)]
        q, r = pts[-1], 6.6
    f.limb(pts, [3.4, 3, 3.2], RIME, lift=0.08, seam=BLACK)
    f.vol(poly([(q[0] - r, q[1] - r * 0.6), (q[0] - r * 0.2, q[1] - r), (q[0] + r, q[1] - r * 0.6), (q[0] + r, q[1] + r * 0.6), (q[0], q[1] + r), (q[0] - r, q[1] + r * 0.5)]), RIME, round_=3, lift=0.16, seam=BLACK)
    f.line((q[0] - r * 0.5, q[1] - r * 0.4), (q[0] + r * 0.3, q[1] + r * 0.6), RIME[5]).line((q[0] + r * 0.4, q[1] - r * 0.5), (q[0], q[1]), RIME[1])
    if p == STRIKE:
        for k in range(8):
            a = -1.4 + k * 0.4
            f.vol(capsule((q[0] + math.cos(a) * 7, q[1] + math.sin(a) * 7), (q[0] + math.cos(a) * (12 + k % 2 * 4), q[1] + math.sin(a) * (11 + k % 2 * 3)), 1.7, 0.3), RIME[3:], round_=1.2)
    return f


WOLF = R("#34445c", "#6880a0", "#a4bcd4", "#d8e8f4", "#ffffff")


def packmother(p):
    """The packmother: white as the snow she comes out of, ice along her spine, breath that bites."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    run = sw * 1.2
    low = 3 if p == WIND else 0
    dx = 6 if p == STRIKE else 0
    f.limb(curve((6 + dx, 17 + y), (-1 + dx, 14 + y), (0.6 + dx, 6 + y + sw / 2), 9), [2.2, 3.2, 2.8, 0.8], WOLF, seam=BLACK)
    for x, s, far in ((21, -run, 1), (9, run, 1), (19, run, 0), (6.6, -run, 0)):
        back = x < 12
        if p == STRIKE:
            e = (x + dx + (-7 if back else 9), 27 if back else 23)
        else:
            e = (x + s, 30.6)
        k = (x + dx + (-2 if back else 1.4), 25)
        f.limb([(x + dx, 20 + y + low / 2), k, e], [3 if back else 2.6, 1.8, 1.4], WOLF[0:4] if far else WOLF, lift=-0.12 if far else 0.02, seam=BLACK)
        f.limb([e, (e[0] + 2, e[1])], [1.4, 1.1], WOLF[1:])
    f.vol(joints([(7 + dx, 18 + y + low), (14 + dx, 17.6 + y + low), (21 + dx, 16 + y + low)], [5, 4.6, 5.8]), WOLF, round_=5, seam=BLACK)
    for k in range(7):                           # ruff
        f.vol(capsule((20 + dx + (k % 3), 12 + k * 1.4 + y + low), (16 + dx, 13.6 + k * 1.7 + y + low), 1.8, 0.4), WOLF[1:], round_=1.4)
    for k, (x, h) in enumerate(((6, 4), (9, 6), (12.4, 7), (16, 6))):
        f.vol(poly([(x - 1.6 + dx, 14.6 + y + low), (x + 1.8 + dx, 14.4 + y + low), (x - 1.4 + dx, 14 - h + y + low)]), RIME[2:], round_=1.2, lift=0.1, seam=BLACK)
    hx, hy, gape = posed(p, (24, 11 + y, 0.4), (23, 14 + y, 1.6), (33, 14 + y, 4))
    f.limb([(21 + dx, 15 + y + low / 2), (hx, hy)], [5, 4.4], WOLF, seam=BLACK)
    f.vol(joints([(hx + 1, hy + 2), (hx + 7, hy + 2.4 + gape)], [1.8, 1.1]), WOLF[:4], round_=1.4, lift=-0.08, seam=BLACK)
    if gape > 1:
        f.vol(ell(hx + 4.4, hy + 2, 2.6, gape * 0.5), R("#5c1428", "#c04058"))
    for s in (-3.4, 0.4):
        f.vol(poly([(hx + s - 1.6, hy - 2.4), (hx + s + 1.8, hy - 3), (hx + s - 1.4, hy - 8)]), WOLF, round_=1.4, seam=BLACK)
    f.vol(poly([(hx - 3.6, hy - 2.6), (hx, hy - 4), (hx + 3.4, hy - 2.6), (hx + 8.4, hy - 0.6), (hx + 8.4, hy + 1.4), (hx + 2, hy + 2.6), (hx - 2.6, hy + 3)]), WOLF, round_=2.8, lift=0.08, seam=BLACK)
    f.dots("#30d8ff" if p < WIND else "#ffffff", (hx + 2, hy - 1), (hx + 3, hy - 1)).line((hx + 1, hy - 2), (hx + 4, hy - 1.6), WOLF[0]).dots(BLACK, (hx + 8, hy - 0.4), (hx + 7, hy - 0.4))
    for k in range(3):
        f.dots("#ffffff", (hx + 3 + k * 2, hy + 2)).dots("#ffffff", (hx + 3 + k * 2, hy + 1 + gape))
    if p == STRIKE:
        for k in range(9):
            a = -0.5 + k * 0.125
            f.vol(capsule((hx + 10, hy + 2), (hx + 10 + math.cos(a) * (12 + k % 3 * 3), hy + 2 + math.sin(a) * 18), 1.4, 0.4), RIME[2 + k % 2:], round_=1.2)
    return f


SPRITES = {
    "R2 Oni Warlord": ("garden", oni), "R2 Jade Golem": ("garden", jade_golem),
    "R2 Wyrm Matriarch": ("dragon", matriarch), "R2 Elder Drake": ("dragon", elder_drake),
    "R2 Forgotten Archmage": ("kingdom", archmage), "R2 King's Champion": ("kingdom", champion),
    "R2 Royal Guard Bee": ("bees", guard_bee), "R2 Hornet Queen": ("bees", hornet_queen),
    "R2 Bandit King": ("thief", bandit_king), "R2 Gilded Effigy": ("thief", effigy),
    "R2 Star Prism": ("star", star_prism), "R2 Comet Wraith": ("star", comet_wraith),
    "R2 Mycelial Horror": ("blight", mycelial_horror), "R2 Rotcap Elder": ("blight", rotcap),
    "R2 Barrow Colossus": ("frost", barrow_colossus), "R2 Frostfang Packmother": ("frost", packmother),
}
