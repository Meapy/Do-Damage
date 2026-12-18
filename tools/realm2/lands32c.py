"""The three newest lands' monsters at 32 by 32 (big.py), their events' bosses too: the Plaguebound
Church, the Haunted Hollow and the Primeval Jungle."""
import math

from .big import STAND, WALK1, WALK2, WIND, STRIKE, R, Fig, capsule, curve, ell, joints, poly
from .camps32 import BLACK, P_GOLD, step
from .lands32 import BONE, FIRE, STEEL, arm, burst, posed, slash, wide

# ------------------------------------------------------------------------------------------------
# the Plaguebound Church

COAT = R("#0c0a10", "#1c1a24", "#32303e", "#4e4c5e", "#747288")
LEATHER = R("#24120a", "#4c2a16", "#7c4c28", "#b07c48")
PLAGUE = R("#1c3408", "#3c6c10", "#74b420", "#b8f048", "#f0ffb0")
LINEN = R("#4c4438", "#847860", "#beb090", "#e8dcc0", "#fffaf0")
WINE = R("#1c0410", "#48101f", "#841c34", "#c03c50", "#f08c8c")
SICK = R("#3c4424", "#6c7840", "#a0ac68", "#ccd498", "#f0f4cc")


def vial(f, x, y, r=2.2, lit=True):
    """A round flask of something that glows."""
    f.ball(x, y, r, r, PLAGUE if lit else COAT[1:], lift=0.15, seam=BLACK)
    f.vol(ell(x, y - r - 0.6, r * 0.45, 1), LINEN[1:4], round_=1)
    f.dots("#ffffff", (x - r * 0.4, y - r * 0.4))


def plague_doctor(p):
    """The Plague Doctor: a wide hat, a long beak, red glass eyes, a coat hung with cures."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 2
    # coat, swinging
    f.vol(poly([(10, 13 + y), (22, 13 + y), (24, 22 + y), (27 + sw * 0.6, 31), (20, 30), (16 + sw * 0.4, 31.6), (11, 30), (5 + sw * 0.6, 31), (8, 22 + y)]), COAT, round_=5, seam=BLACK)
    for a, b in (((13, 19), (11, 30)), ((19, 19), (21, 30)), ((16, 24), (16, 30))):
        f.line((a[0], a[1] + y), (b[0] + sw * 0.3, b[1]), COAT[0])
    for k in range(5):
        f.dots(P_GOLD[3], (16, 15 + k * 2 + y))
    # belt of flasks
    f.vol(poly([(8.6, 20 + y), (23.4, 20 + y), (23.8, 22.4 + y), (8.2, 22.4 + y)]), LEATHER, round_=1.2, seam=BLACK)
    for x, c in ((10.6, PLAGUE), (13.8, WINE[1:]), (18.6, PLAGUE), (21.6, R("#103c5c", "#2c90c8", "#a0f0ff"))):
        f.ball(x, 23.6 + y, 1.5, 1.9, c, lift=0.15, seam=BLACK).dots("#ffffff", (x - 0.6, 22.8 + y))
    # shoulder cape
    f.vol(poly([(6, 17 + y), (9, 11 + y), (16, 9 + y), (23, 11 + y), (26, 17 + y), (21, 16 + y), (16, 18.6 + y), (11, 16 + y)]), COAT[1:], round_=3, seam=BLACK)
    # hat and mask
    f.ball(16, 8 + y, 4.8, 4.8, LINEN, lift=-0.06, seam=BLACK)
    eye = R("#5c0408", "#e02020", "#ff9080") if p < WIND else R("#9cf020", "#f0ffb0", "#ffffff")
    for x in (14, 19):
        f.ball(x, 7.6 + y, 1.9, 1.9, eye, lift=0.2, seam=LEATHER[0]).dots("#ffffff", (x - 1, 6.6 + y))
    f.vol(ell(16.4, 4 + y, 10.4, 2), COAT, round_=1.8, lift=0.1, seam=BLACK)
    f.vol(poly([(10.6, 3.6 + y), (11.8, -1.4 + y), (20.8, -1.4 + y), (22, 3.6 + y)]), COAT, round_=3, lift=0.04, seam=BLACK)
    f.vol(poly([(10.8, 1.6 + y), (21.8, 1.6 + y), (22, 3.6 + y), (10.6, 3.6 + y)]), WINE[1:], round_=1.2).dots(P_GOLD[3], (16, 2 + y), (17, 2 + y))
    # lantern staff, far hand
    far = posed(p, (27, 18 + y), (28, 14 + y), (24, 20 + y))
    top = (far[0] + 0.6, far[1] - 13)
    f.limb([(far[0], min(31, far[1] + 12)), top], [0.9, 0.9], LEATHER, round_=1, seam=BLACK)
    f.limb(curve(top, (top[0] + 1, top[1] - 4), (top[0] + 3.4, top[1]), 6), [0.8, 0.6], LEATHER[1:], round_=1)
    f.ball(top[0] + 2.6, top[1] + 3, 2.2, 2.6, PLAGUE[1:], lift=0.2, seam=BLACK).dots("#ffffff", (top[0] + 2, top[1] + 2))
    arm(f, [(22.6, 13 + y), (26, 16 + y), far], [2.6, 2.3, 1.8], COAT, LEATHER, -0.04)
    # near hand: a flask held up, then thrown
    hand = posed(p, (5.6, 21 + y), (6, 6 + y), (27, 14 + y))
    if p == STRIKE:
        for k, (x, yy, r) in enumerate(((36, 10, 2.2), (44, 8.6, 2.6), (53, 12, 3.4))):
            vial(f, x, yy + y, r)
        burst(f, 53, 12 + y, 4.4, 9, 12, ("#b8f048", "#f0ffb0", "#74b420"), 0.2)
        for k in range(12):
            f.dots(PLAGUE[3 - k % 2], (29 + k * 1.8, 13 + y - 3.4 * math.sin(k / 11 * math.pi) + k % 2))
    else:
        vial(f, hand[0] - 1.4, hand[1] - 3.4, 2.4)
    arm(f, [(9, 13 + y), ((9 + hand[0]) / 2 - (1.6 if p < STRIKE else 0), (13 + hand[1]) / 2 + 1), hand], [2.8, 2.4, 1.8], COAT[1:], LEATHER)
    f.vol(joints(curve((15, 8.6 + y), (9, 8.4 + y), (5.6, 15 + y), 8), [3.4, 2.4, 0.7]), LINEN, round_=2.4, lift=0.06, seam=BLACK)
    for q in ((11, 10.4), (9, 11.6), (13, 10)):
        f.dots(LEATHER[1], (q[0], q[1] + y))
    return f


def plague_cure(p):
    """A cure the Doctor sets down: a still on iron legs, its flask boiling over."""
    f = Fig()
    b = {STAND: 0, WALK1: 1, WALK2: 2, WIND: 2, STRIKE: 3}[p]
    for x, d in ((9, -2), (23, 2), (16, 0)):
        f.limb([(16 + (x - 16) * 0.5, 21), (x + d, 30.6)], [1.1, 0.9], STEEL, round_=1, seam=BLACK)
    f.vol(ell(16, 27, 5, 1.6), FIRE[1:], round_=1.4)
    for k in range(5):
        f.vol(poly([(12 + k * 2, 27), (14 + k * 2, 27), (13 + k * 2 + (k + b) % 2, 23.4 - (k * 3 + b) % 3)]), FIRE[2:], round_=1)
    f.ball(16, 16.6, 8, 7, R("#20302c", "#3c5c54", "#74a498", "#c0e8dc"), seam=BLACK)
    f.vol({q for q in ell(16, 16.6, 6.8, 5.8) if q[1] > 13 + math.sin(q[0] * 0.9 + b * 1.6)}, PLAGUE, round_=4, lift=0.1)
    for k in range(6):
        f.ball(11.4 + k * 1.9, 20 - (k * 5 + b * 2) % 8, 0.9, 0.9, PLAGUE[3:], lift=0.2)
    f.line((11, 13), (11, 17), "#ffffff").dots("#ffffff", (12, 12))
    f.vol(poly([(13.6, 10.6), (18.4, 10.6), (17.8, 5), (14.2, 5)]), R("#3c5c54", "#74a498", "#c0e8dc"), round_=2, seam=BLACK)
    f.vol(ell(16, 5, 3.4, 1.2), STEEL, round_=1.2, seam=BLACK)
    f.limb(curve((18, 6), (27, 2), (27.4, 13), 9), [1, 0.8], STEEL[1:], round_=1, seam=BLACK)
    for k in range(4 if p < WIND else 8):
        f.ball(15 + math.sin(k * 2 + b) * (1.5 + k * 0.6), 3.4 - k * 0.9, 1.2 + k * 0.2, 1, PLAGUE[2:], lift=0.1)
    return f


def spilt_cure(p):
    """A cure out of the Doctor's hands, which turns out to work: a warm pool with little crosses rising."""
    f = Fig()
    b = {STAND: 0, WALK1: 1, WALK2: 2, WIND: 3, STRIKE: 4}[p]
    good = R("#8c1c50", "#e04880", "#ff90b0", "#ffd8e0", "#ffffff")
    f.vol(ell(16, 25, 14, 5.6), good[:4], round_=4)
    f.vol(ell(14, 24, 8, 2.6), good[2:], round_=2)
    for x, yy, r in ((7, 22, 1.5), (24, 26, 1.8), (19, 21.6, 1.2)):
        f.ball(x, yy - (b % 2), r, r, good[2:], lift=0.2)
    for x, d in ((10, 0), (17, 2), (23, 4)):
        y = 19 - (b * 3 + d * 2.5) % 14
        f.dots(good[4], *[(x + i, y) for i in (-1, 0, 1)], (x, y - 1), (x, y + 1))
    for x, yy in ((4, 27), (28, 24), (12, 29)):
        f.line((x, yy), (x + 2, yy - 1), R("#c0e8dc")[0])
    return f


def bellringer(p):
    """A hunchback of the belfry who tore his bell down and swings it on its chain."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 1
    for x, s in ((12, sw), (20, -sw)):
        f.limb([(x, 22 + y), (x + s / 2, 30)], [3, 2.4], LEATHER, seam=BLACK).limb([(x + s / 2, 30.4), (x + s / 2 - 3, 30.6)], [1.7, 1.2], SICK[:4])
    f.vol(joints([(14, 20 + y), (18, 13 + y), (22, 10 + y)], [7, 7.6, 5]), SICK, round_=6, seam=BLACK)       # the hump
    f.vol(poly([(8, 13 + y), (21, 10 + y), (25, 20 + y), (23, 26 + y), (16, 24 + y), (9, 26 + y)]), LINEN[:4], round_=5, seam=BLACK)
    for a, b in (((12, 15), (11, 24)), ((17, 13), (17, 23)), ((21, 13), (23, 23))):
        f.line((a[0], a[1] + y), (b[0], b[1] + y), LINEN[0])
    f.limb([(8, 20 + y), (24, 21 + y)], [0.9, 0.9], LEATHER[1:], round_=1, seam=BLACK)
    for q, r in (((23, 8), 1.3), ((25, 12), 1.5), ((20, 6), 1)):
        f.ball(q[0], q[1] + y, r, r, WINE[2:], lift=0.15)
    # head, low and forward
    f.ball(9.4, 10.4 + y, 4.4, 4.2, SICK, lift=0.08, seam=BLACK)
    f.vol(ell(6.8, 11 + y, 2, 1.6), SICK[2:], round_=1.4).vol(ell(8, 14 + y, 2.6, 1.2 if p < STRIKE else 2), WINE[:2])
    f.dots("#ffffff", (7, 13 + y), (9, 13 + y)).ball(10, 9 + y, 1.5, 1.6, R("#f8f0d0", "#ffffff")).dots("#c02010", (9, 9 + y), (10, 9 + y)).line((6, 8.6 + y), (7, 9 + y), SICK[0])
    for k in range(6):
        f.line((9 + k, 6 + y), (8.6 + k * 1.3, 4 + (k % 2) + y), LEATHER[1])

    def bell(x, yy, s, tilt=0.0):
        pts = [(-3, -5), (3, -5), (4.2, 1), (6.4, 5), (-6.4, 5), (-4.2, 1)]
        c, d = math.cos(tilt), math.sin(tilt)
        t = [(x + (a * c - b * d) * s, yy + (a * d + b * c) * s) for a, b in pts]
        f.vol(poly(t), P_GOLD, round_=3.4 * s, lift=0.06, seam=BLACK)
        for q in (1.2, 3.4):
            f.line((x + (-4.4 * c - q * d) * s, yy + (-4.4 * d + q * c) * s), (x + (4.4 * c - q * d) * s, yy + (4.4 * d + q * c) * s), P_GOLD[1])
        f.ball(x - 5.6 * d * s, yy + 5.6 * c * s, 1.5 * s, 1.5 * s, STEEL, seam=BLACK)

    hand = posed(p, (5, 21 + y), (9, 2 + y), (27, 14 + y))
    if p == STRIKE:
        for k in range(8):
            f.ball(28 + k * 2.6, 14 + y + math.sin(k * 0.6), 1, 0.8, STEEL[2:], seam=BLACK)
        bell(52, 16 + y, 1.55, -0.5)
        for r in (13, 17):
            for q in range(40):
                a = -0.9 + q * 0.045
                f.px(44 + math.cos(a) * r, 16 + y + math.sin(a) * r * 0.9, P_GOLD[3], 220 if r < 15 else 130)
    elif p == WIND:
        bell(22, -0.5 + 5 + y, 1.05, 2.4)
    else:
        bell(5, 26 + y, 0.86, 0.14 * sw)
    arm(f, [(11, 14 + y), ((11 + hand[0]) / 2 - (1.4 if p < STRIKE else 0), (14 + hand[1]) / 2 + 1), hand], [3.2, 2.8, 2.2], SICK, SICK[1:], 0.04)
    arm(f, [(23, 14 + y), (26.6, 18 + y), posed(p, (26, 24 + y), (20, 5 + y), (24, 20 + y))], [3, 2.6, 2.1], SICK, SICK[1:], -0.05)
    return f


def abbess(p):
    """The Plague Abbess: a veil over nothing well, a censer smoking green, candles burning on her crown."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 4
    f.vol(poly([(11, 13 + y), (21, 13 + y), (24, 24 + y), (28 + sw * 0.5, 31.4), (16, 30.4), (4 + sw * 0.5, 31.4), (8, 24 + y)]), COAT, round_=6, seam=BLACK)
    f.vol(poly([(13, 15 + y), (19, 15 + y), (20.6, 30.8), (11.4, 30.8)]), LINEN, round_=3, seam=COAT[0])
    for k in range(4):
        f.line((13, 18 + k * 3.4 + y), (19, 18 + k * 3.4 + y), WINE[2 + k % 2])
    f.vol(poly([(14.4, 17 + y), (17.6, 17 + y), (17, 24 + y), (16, 26 + y), (15, 24 + y)]), PLAGUE[1:], round_=1.4, seam=PLAGUE[0])
    # veil
    f.vol(poly([(8, 18 + y), (9, 7 + y), (13, 2 + y), (19, 2 + y), (23, 7 + y), (24, 18 + y), (20, 15 + y), (12, 15 + y)]), COAT, round_=3.4, lift=0.04, seam=BLACK)
    f.vol(ell(16, 8.6 + y, 4.2, 5), LINEN, round_=2.6, seam=COAT[0])
    f.vol(ell(16, 9 + y, 3.1, 3.8), SICK, round_=2.6)
    for x in (14, 18):
        f.vol(ell(x, 8.4 + y, 1.2, 1.4), R("#08040c")).dots("#b8f048" if p < WIND else "#ffffff", (x - 0.5, 8.4 + y))
        f.line((x - 0.4, 10 + y), (x - 0.4, 12 + y), PLAGUE[2])
    f.line((15, 12 + y), (17, 12 + y), WINE[1])
    # crown of candles
    for k in range(5):
        x, yy = 10.4 + k * 2.8, 3.4 - 2 * math.sin(math.pi * k / 4) + y
        f.vol(poly([(x - 0.9, yy), (x + 0.9, yy), (x + 0.9, yy - 3), (x - 0.9, yy - 3)]), LINEN[1:], round_=1, seam=BLACK)
        f.vol(poly([(x - 0.9, yy - 3), (x + 0.9, yy - 3), (x + (0.5 if (k + p) % 2 else -0.3), yy - 6.4)]), PLAGUE[2:] if p >= WIND else FIRE[2:], round_=1)
    f.vol(poly([(9, 3.6 + y), (23, 3.6 + y), (22, 5.6 + y), (16, 4.2 + y), (10, 5.6 + y)]), P_GOLD, round_=1.2, seam=BLACK)
    # far hand, a book of hours
    far = posed(p, (25, 20 + y), (27, 11 + y), (22, 20 + y))
    f.vol(poly([(far[0] - 1, far[1] - 4), (far[0] + 5, far[1] - 5), (far[0] + 5, far[1] + 2), (far[0] - 1, far[1] + 3)]), WINE, round_=1.4, seam=BLACK).line((far[0], far[1] + 2.4), (far[0] + 5, far[1] + 1.4), LINEN[3]).dots(P_GOLD[3], (far[0] + 2, far[1] - 1), (far[0] + 2, far[1] - 2), (far[0] + 1, far[1] - 1), (far[0] + 3, far[1] - 2))
    arm(f, [(21, 14 + y), (25, 17 + y), far], [2.6, 2.4, 1.6], COAT[1:], LINEN[1:], -0.02)
    # the censer
    hand = posed(p, (6, 18 + y), (7, 5 + y), (26, 13 + y))
    c = posed(p, (4 + sw * 0.5, 27 + y), (17, -0 + y), (50, 15 + y))
    n = int(math.dist(hand, c) / 1.6)
    for k in range(1, n):
        t = k / n
        f.dots(P_GOLD[3 - k % 2], (hand[0] + (c[0] - hand[0]) * t, hand[1] + (c[1] - hand[1]) * t))
    r = 4.6 if p == STRIKE else 2.8
    f.ball(c[0], c[1], r, r, P_GOLD, seam=BLACK).vol(ell(c[0], c[1], r * 0.55, r * 0.5), PLAGUE[2:], round_=1.2)
    f.dots(P_GOLD[3], (c[0] - r * 0.5, c[1] - r * 0.6))
    for k in range(5 if p < STRIKE else 11):
        a = k * 2.4
        d = r + 0.8 + k * (0.5 if p < STRIKE else 0.75)
        f.ball(c[0] + math.cos(a) * d * 0.7, c[1] - (d * 0.5 if p < STRIKE else math.sin(a) * d * 0.8), 1.1 + (k % 3) * 0.5, 1 + (k % 2) * 0.4, PLAGUE[1 + k % 2:], lift=0.1)
    arm(f, [(11, 14 + y), ((11 + hand[0]) / 2 - (1 if p < STRIKE else 0), (14 + hand[1]) / 2 + 1), hand], [2.8, 2.4, 1.6], COAT[1:], LINEN[1:])
    return f


RATFUR = R("#1c1410", "#3c2c24", "#645044", "#94806c", "#c8b8a0")


def plague_rat(p):
    """A rat the size of a dog, sores glowing along its back."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + (2 if p == WIND else 0)
    dx = 8 if p == STRIKE else 0
    f.limb(curve((7 + dx, 23 + y), (-2 + dx, 25), (1 + dx, 14 + y + sw), 10), [1.3, 1, 0.5], WINE[2:], round_=1, seam=BLACK)
    for x, s in ((10, sw), (20, -sw), (13, -sw), (23, sw)):
        e = (x + dx + s * 0.8 + (4 if p == STRIKE and x > 16 else 0), 30.4 if p != STRIKE or x < 16 else 26)
        f.limb([(x + dx, 24 + y), e, (e[0] + 1.6, e[1])], [2, 1.2, 0.9], RATFUR, seam=BLACK)
    f.vol(joints([(10 + dx, 22 + y), (17 + dx, 20 + y), (22 + dx, 21 + y)], [5.6, 5.6, 4]), RATFUR, round_=5, seam=BLACK)
    for q, r in (((9, 18), 1.6), ((13, 16), 1.9), ((17.4, 16), 1.5), ((11, 22), 1.2)):
        f.ball(q[0] + dx, q[1] + y, r, r, PLAGUE[1:], lift=0.2, seam=RATFUR[0])
    hx, hy = 25 + dx, 19 + y
    f.ball(hx, hy, 4, 3.6, RATFUR, lift=0.06, seam=BLACK)
    f.vol(joints([(hx + 2, hy + 1), (hx + 5.6, hy + 2)], [2.2, 1]), RATFUR[1:], round_=1.8, seam=BLACK)
    for q in (-2.4, 1):
        f.ball(hx + q, hy - 4, 2, 2, WINE[2:], lift=0.1, seam=BLACK)
    f.dots("#ff3020" if p < WIND else "#ffffff", (hx + 1, hy - 1), (hx + 2, hy - 1)).dots(WINE[3], (hx + 6, hy + 1)).dots("#ffffff", (hx + 4, hy + 3), (hx + 4, hy + 4))
    if p == STRIKE:
        f.vol(poly([(hx + 1, hy + 3), (hx + 6, hy + 4), (hx + 3, hy + 7)]), WINE, round_=1.2, seam=BLACK)
        slash(f, (hx + 8, hy - 8), (hx + 18, hy - 2), (hx + 10, hy + 9), ("#f0ffb0", "#b8f048", "#74b420"))
    return f


def penitent(p):
    """A hooded penitent with a handbell."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    f.vol(poly([(11, 12 + y), (21, 12 + y), (25 + sw * 0.4, 31), (16, 30), (7 + sw * 0.4, 31)]), LINEN[:4], round_=5, seam=BLACK)
    f.line((14, 18 + y), (12, 30), LINEN[0]).line((19, 18 + y), (20, 30), LINEN[0]).limb([(9.6, 20 + y), (22.4, 20 + y)], [0.8, 0.8], LEATHER[1:], round_=1)
    f.vol(poly([(10, 15 + y), (11, 6 + y), (16, -0.6 + y), (21, 6 + y), (22, 15 + y), (16, 17 + y)]), LINEN, round_=4, seam=BLACK)
    for x in (13.6, 18.4):
        f.vol(ell(x, 9.4 + y, 1.5, 1.9), R("#08040c"), round_=1).dots("#b8f048" if p < WIND else "#ffffff", (x - 0.4, 9.6 + y))
    f.line((15, 13 + y), (17, 13 + y), LINEN[0])
    f.limb([(12, 17 + y), (16, 22 + y), (20, 17 + y)], [0.6, 0.6], P_GOLD[2:], round_=1)
    hand = posed(p, (7, 20 + y), (8, 5 + y), (27, 15 + y))
    c, s = (hand[0] - 0.4, hand[1] + 4.4), 1.0
    if p == WIND:
        c = (hand[0] - 1, hand[1] - 4)
    if p == STRIKE:
        c, s = (34, 16 + y), 1.3
        for r, al in ((8, 255), (13, 190), (19, 120)):
            for q in range(46):
                a = -0.9 + q * 0.04
                f.px(c[0] + 2 + math.cos(a) * r, c[1] + math.sin(a) * r, P_GOLD[3], al)
    f.vol(poly([(c[0] - 1.6 * s, c[1] - 3 * s), (c[0] + 1.6 * s, c[1] - 3 * s), (c[0] + 3.6 * s, c[1] + 2.6 * s), (c[0] - 3.6 * s, c[1] + 2.6 * s)]), P_GOLD, round_=2, lift=0.08, seam=BLACK).dots(STEEL[3], (c[0], c[1] + 3 * s))
    arm(f, [(11, 14 + y), ((11 + hand[0]) / 2 - 1, (14 + hand[1]) / 2 + 1), hand], [2.6, 2.2, 1.5], LINEN, SICK[1:])
    arm(f, [(21, 14 + y), (24.6, 18 + y), (22, 21 + y)], [2.6, 2.2, 1.5], LINEN, SICK[1:], -0.06)
    return f


def leech_bearer(p):
    """A barrel of leeches on two legs: glass belly, brass lid, the leeches reaching out."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for x, s in ((11.6, sw), (20.4, -sw)):
        f.limb([(x, 23 + y), (x + s / 2, 30)], [2.4, 1.9], STEEL, seam=BLACK).vol(ell(x + s / 2 - 0.6, 30.4, 2.8, 1.3), STEEL[1:], round_=1.2, seam=BLACK)
    f.vol(joints([(16, 11 + y), (16, 20 + y)], [8, 8.4]), R("#28343c", "#4c646c", "#84a4a4", "#c8e4dc"), round_=5, seam=BLACK)
    f.vol(joints([(16, 13 + y), (16, 20 + y)], [6.4, 6.8]), R("#300c14", "#5c1824", "#8c2c34"), round_=5)
    for k in range(5):
        a = k * 1.3 + p * 0.5
        f.limb(curve((11.6 + k * 2.2, 22 + y), (11 + k * 2.6 + math.sin(a) * 4, 17 + y), (12 + k * 2 + math.cos(a) * 2, 11.6 + y), 7), [1.2, 1.1, 0.6], COAT[1:], round_=1)
    f.line((10, 9 + y), (10, 18 + y), "#ffffff").dots("#ffffff", (11, 8 + y))
    for yy in (7, 22.6):
        f.vol(poly([(7.6, yy - 1.2 + y), (24.4, yy - 1.2 + y), (24.8, yy + 1.4 + y), (7.2, yy + 1.4 + y)]), P_GOLD, round_=1.4, seam=BLACK)
    f.vol(ell(16, 5 + y, 7.4, 2.4), P_GOLD, round_=2, seam=BLACK).ball(16, 2.6 + y, 1.6, 1.4, P_GOLD, seam=BLACK)
    for x in (13, 18):
        f.ball(x + 0.4, 14 + y, 1.7, 1.7, PLAGUE[2:] if p < WIND else R("#ffffff"), lift=0.1, seam=BLACK).dots(BLACK, (x + 0.2, 14 + y))
    for sx, pts in ((1, posed(p, ((24, 13), (29, 16), (28, 23)), ((24, 12), (29, 8), (27, 2)), ((24, 12), (32, 8), (42, 9)))), (0, posed(p, ((8, 13), (3, 16), (4, 23)), ((8, 12), (3, 8), (5, 2)), ((10, 17), (30, 21), (56, 17))))):
        q = [(a, b + y) for a, b in pts]
        f.limb(curve(q[0], q[1], q[2], 9), [2, 1.8, 1.5], COAT[1:], round_=1.6, lift=0.06, seam=BLACK)
        f.ball(q[2][0], q[2][1], 2.2, 1.9, WINE[1:], seam=BLACK).dots("#ffffff", (q[2][0] - 1, q[2][1] + 1), (q[2][0] + 1, q[2][1] + 1), (q[2][0], q[2][1] - 1.4))
    return f


# ------------------------------------------------------------------------------------------------
# the Haunted Hollow

PUMP = R("#4c1404", "#983408", "#dc6410", "#ff9828", "#ffd070")
VINE = R("#10240c", "#24481a", "#48782c", "#80b048", "#c0e080")
CANDLE = R("#ff9010", "#ffd030", "#fff8a0", "#ffffff")
NIGHTC = R("#0c0818", "#20143c", "#3c2864", "#644498", "#9c78d0")
STRAW = R("#5c3c10", "#946820", "#d0a040", "#f4d478", "#fff4c0")
GHOST = R("#4c5c94", "#849cd0", "#bcd4f4", "#e8f4ff", "#ffffff")


def gourd(f, cx, cy, rx, ry, ramp=PUMP):
    """A ribbed pumpkin: its lobes from the sides in."""
    for k in (-1, 1):
        f.ball(cx + k * rx * 0.62, cy, rx * 0.42, ry * 0.86, ramp, lift=-0.08 * (k + 1), seam=ramp[0])
    for k in (-1, 1):
        f.ball(cx + k * rx * 0.34, cy, rx * 0.42, ry * 0.96, ramp, lift=-0.03 * (k + 1), seam=ramp[0])
    f.ball(cx, cy, rx * 0.36, ry, ramp, lift=0.05, seam=ramp[0])


def carve(f, pts, lit=CANDLE):
    f.vol(poly(pts), lit, round_=2, seam=PUMP[0])


def possessed_pumpkin(p):
    """The Possessed Pumpkin: a patch's king, its vines for arms, a fire laughing inside."""
    f = wide(p)
    bob, sw = step(p)
    y = {WIND: 1.5}.get(p, bob * 0.7)
    # vines out behind
    for s in (-1, 1):
        for k in range(2):
            f.limb(curve((16 + s * 8, 25), (16 + s * (14 + k * 2), 27 - k * 6 + sw * s * 0.5), (16 + s * (12 + k * 2.4), 18 - k * 9 + sw * s * 0.8), 9), [1.8, 1.3, 0.5], VINE, round_=1.4, seam=BLACK)
    squash = 1.6 if p == WIND else 0
    gourd(f, 16, 18.6 + y, 14.6 + squash * 0.3, 11.4 - squash)
    # stem and a crown of leaves
    f.limb(curve((16, 8 + y + squash), (16, 3 + y), (20.4, 1.4 + y), 7), [2.2, 1.6, 1.4], VINE, round_=1.6, seam=BLACK)
    for a, l in ((-2.8, 8), (-2.3, 6), (-0.8, 6), (-0.3, 8)):
        f.vol(capsule((16 + math.cos(a) * 2, 8.6 + y + squash), (16 + math.cos(a) * l, 9 + y + squash + math.sin(a) * 1.4 + abs(math.cos(a)) * 1.2), 2, 0.4), VINE[1:], round_=1.4, seam=BLACK)
    # the face
    lit = CANDLE if p < WIND else R("#ffd030", "#fffbc0", "#ffffff")
    yy = y + squash * 0.4
    carve(f, [(6, 12.6 + yy), (13.4, 17.4 + yy), (7.6, 18.4 + yy)], lit)
    carve(f, [(26, 12.6 + yy), (18.6, 17.4 + yy), (24.4, 18.4 + yy)], lit)
    f.vol(ell(10, 16.8 + yy, 0.9, 0.9), R("#4c0804")).vol(ell(22, 16.8 + yy, 0.9, 0.9), R("#4c0804"))
    carve(f, [(16, 18 + yy), (17.6, 20.4 + yy), (14.4, 20.4 + yy)], lit)
    o = posed(p, 0, -1.4, 2.4)
    top, low = 21.6 + yy - max(0, o) * 0.4, 27 + yy + o
    carve(f, [(4.6, 20.4 + yy), (8, 22.4 + yy), (9.6, top + 0.4), (11.6, 23.6 + yy), (14, top + 1), (16, 24.2 + yy), (18, top + 1), (20.4, 23.6 + yy), (22.4, top + 0.4), (24, 22.4 + yy), (27.4, 20.4 + yy), (24.6, low - 2), (22, low - 3.2), (20, low), (17.8, low - 2), (16, low + 0.6), (14.2, low - 2), (12, low), (10, low - 3.2), (7.4, low - 2)], lit)
    f.glow(16, 20 + yy, 13, "#ffb030", 70)
    if p == STRIKE:
        for k, r in enumerate((3.4, 4.4, 5.4, 6)):
            f.ball(31 + k * 7.4, 21 + y + math.sin(k * 1.9) * 2.4, r, r * 0.86, FIRE[min(k, 1):], lift=0.14 - k * 0.04)
        for k in range(10):
            f.dots(FIRE[3 + k % 2], (33 + k * 3, 11 + (k * 7) % 19))
        for k in range(3):
            x, q = 38 + k * 9, 20 + y + (k % 2) * 3
            f.vol(ell(x - 1.3, q - 1, 0.9, 1.2), R("#4c0804")).vol(ell(x + 1.3, q - 1, 0.9, 1.2), R("#4c0804")).vol(ell(x, q + 1.8, 1.8, 0.9), R("#4c0804"))
    return f


def pumpkinling(p):
    """A small pumpkin with feet, as cross as the big one."""
    f = wide(p)
    bob, sw = step(p)
    y = bob * 1.4 + posed(p, 0, 2, -3)
    dx = 10 if p == STRIKE else 0
    for x, s in ((11.6, sw), (20.4, -sw)):
        f.limb([(x + dx, 25 + y), (x + dx + s * 0.6, 30)], [1.4, 1.2], VINE, round_=1, seam=BLACK).vol(ell(x + dx + s * 0.6 - 0.6, 30.4, 2.4, 1.1), VINE[1:], round_=1, seam=BLACK)
    gourd(f, 16 + dx, 18 + y, 10.6, 8.6)
    f.limb(curve((16 + dx, 10 + y), (16 + dx, 6 + y), (13 + dx, 4.6 + y), 6), [1.5, 1], VINE, round_=1.2, seam=BLACK)
    f.vol(capsule((17 + dx, 10 + y), (23 + dx, 8 + y), 1.9, 0.4), VINE[1:], round_=1.2, seam=BLACK)
    carve(f, [(9 + dx, 13.4 + y), (14.4 + dx, 17 + y), (10 + dx, 18 + y)])
    carve(f, [(23 + dx, 13.4 + y), (17.6 + dx, 17 + y), (22 + dx, 18 + y)])
    o = posed(p, 0, -1, 2)
    carve(f, [(8 + dx, 19.6 + y), (12 + dx, 21 + y), (14 + dx, 20 + y), (16 + dx, 21.4 + y), (18 + dx, 20 + y), (20 + dx, 21 + y), (24 + dx, 19.6 + y), (20.6 + dx, 24 + o + y), (16 + dx, 22.8 + o + y), (11.4 + dx, 24 + o + y)])
    if p == STRIKE:
        slash(f, (dx + 28, 6), (dx + 42, 14), (dx + 30, 28), ("#fff8a0", "#ff9828", "#983408"))
    return f


HORSE = R("#08060e", "#18141f", "#2c2638", "#484058", "#706884")


def headless_rider(p):
    """The Headless Rider on a horse as black as he is, his head a pumpkin he carries, and throws."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 2
    rear = posed(p, 0, 1, 0.4)
    dx = posed(p, 0, 0, 5)
    # tail and mane of green fire, legs
    f.limb(curve((4 + dx, 19 + y), (-2 + dx, 18 + y), (0 + dx, 27 + y + sw), 8), [1.8, 1.6, 0.5], R("#205c1c", "#58b82c", "#b8f060", "#f4ffc0"), round_=1.4)
    for x, s, front in ((7, sw, 0), (10, -sw, 0), (20, -sw, 1), (23, sw, 1)):
        if front and rear:
            e = (x + dx + 5 + 2 * rear, 22 + y - 2 * rear)
            k = (x + dx + 5, 18 + y)
        else:
            k, e = (x + dx + (-1 if not front else 1), 25), (x + dx + s * 0.9, 30.4)
        f.limb([(x + dx, 21 + y), k, e], [2.4, 1.5, 1.2], HORSE, seam=BLACK).ball(e[0], e[1], 1.5, 1.1, R("#58b82c", "#b8f060"), lift=0.1)
    f.vol(joints([(6 + dx, 19 + y), (14 + dx, 20 + y - rear), (22 + dx, 18 + y - rear * 2)], [4.6, 4.4, 4.4]), HORSE, round_=4.4, seam=BLACK)
    hx, hy = 28 + dx - rear, 9 + y - rear * 3
    f.limb([(22 + dx, 17 + y - rear * 2), (hx - 2, hy + 2)], [4, 2.8], HORSE, seam=BLACK)
    for k in range(6):
        t = k / 5
        f.vol(capsule((21 + dx + (hx - 24 - dx) * t, 13 + y - rear * 2 + (hy - 15) * t * 0.9), (17 + dx + (hx - 24 - dx) * t, 10 + y - rear * 2 + (hy - 15) * t * 0.9 + sw * 0.3), 1.5, 0.3), R("#205c1c", "#58b82c", "#b8f060", "#f4ffc0"), round_=1.2)
    f.vol(joints([(hx - 1, hy), (hx + 4, hy + 3)], [2.8, 1.7]), HORSE, round_=2.2, lift=0.1, seam=BLACK)
    f.vol(poly([(hx - 2.6, hy - 2), (hx - 0.4, hy - 2.4), (hx - 1.8, hy - 6)]), HORSE, round_=1, seam=BLACK).dots("#b8f060" if p < WIND else "#ffffff", (hx, hy - 1), (hx + 1, hy - 1)).dots("#b8f060", (hx + 5, hy + 2))
    # the rider: cloak, coat, an empty collar with a wisp in it
    ry = y - rear
    f.vol(poly([(14 + dx, 5 + ry), (18 + dx, 5 + ry), (17 + dx, 18 + ry), (8 + dx, 22 + ry), (0 + dx + sw * 0.4, 20 + ry), (4 + dx, 13 + ry), (9 + dx, 6 + ry)]), NIGHTC, round_=4, seam=BLACK)
    f.vol(poly([(11 + dx, 5.6 + ry), (19 + dx, 5.6 + ry), (18.6 + dx, 17 + ry), (11.6 + dx, 17 + ry)]), WINE, round_=3, seam=BLACK)
    for k in range(4):
        f.dots(P_GOLD[3], (15.6 + dx, 7.6 + k * 2.2 + ry))
    f.limb([(15 + dx, 16 + ry), (18 + dx, 20 + ry), (17 + dx, 25 + ry)], [2.4, 2, 1.6], COAT[1:], seam=BLACK).limb([(17 + dx, 26 + ry), (19.6 + dx, 26.4 + ry)], [1.5, 1.1], LEATHER, round_=1, seam=BLACK)
    f.vol(poly([(10.6 + dx, 6 + ry), (11.4 + dx, 2.4 + ry), (15.2 + dx, 4.4 + ry), (19 + dx, 2.4 + ry), (19.6 + dx, 6 + ry)]), NIGHTC[1:], round_=1.4, lift=0.1, seam=BLACK)
    for k in range(3):
        f.ball(15.2 + dx + math.sin(k * 2 + p) * 0.9, 3 - k * 1.8 + ry, 1.5 - k * 0.35, 1.5, R("#58b82c", "#b8f060", "#f4ffc0"), lift=0.15)
    # the head in his hand
    hand = posed(p, (22.6 + dx, 11 + ry), (17, -0 + ry), (24 + dx, 8 + ry))
    arm(f, [(18 + dx, 7.6 + ry), ((18 + dx + hand[0]) / 2 + 0.6, (7.6 + ry + hand[1]) / 2 + 1), hand], [2.2, 1.9, 1.5], WINE[1:], COAT[2:])
    q, r = ((hand[0] + 1.4, hand[1] - 3), 3.6) if p != STRIKE else ((52, 11 + y), 6)
    gourd(f, q[0], q[1], r, r * 0.88)
    s = r / 3.6
    for k in (-1, 1):
        f.vol(poly([(q[0] + k * 2.2 * s, q[1] - 1.4 * s), (q[0] + k * 0.5 * s, q[1] + 0.2 * s), (q[0] + k * 1.9 * s, q[1] + 0.5 * s)]), CANDLE[1:], round_=1)
    f.vol(poly([(q[0] - 2 * s, q[1] + 1.1 * s), (q[0], q[1] + 1.7 * s), (q[0] + 2 * s, q[1] + 1.1 * s), (q[0], q[1] + 2.9 * s)]), CANDLE[1:], round_=1)
    if p == STRIKE:
        for k in range(7):
            f.ball(45 - k * 2.6, 11 + y + math.sin(k * 1.3) * 1.6, 3 - k * 0.34, 2.6 - k * 0.3, R("#58b82c", "#b8f060", "#f4ffc0"), lift=0.1 - k * 0.05)
    return f


WITCHSKIN = R("#1c3c14", "#3c6c24", "#6ca43c", "#a8d868", "#e0f8a8")


def hollow_witch(p):
    """The Hollow Witch, stooped over her broom, a hat that has seen better centuries."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 3
    f.vol(poly([(10, 14 + y), (21, 13 + y), (25, 24 + y), (28 + sw * 0.5, 31), (22, 29.6), (18, 31.4), (13, 29.8), (8, 31.4), (5 + sw * 0.5, 30), (8, 22 + y)]), NIGHTC, round_=5, seam=BLACK)
    for a, b in (((13, 19), (11, 29)), ((18, 18), (19, 30)), ((22, 20), (25, 29))):
        f.line((a[0], a[1] + y), (b[0], b[1]), NIGHTC[0])
    for q in ((9, 27), (21, 26), (15, 23)):
        f.vol(poly([(q[0] - 1.4, q[1] - 1.4), (q[0] + 1.6, q[1] - 1), (q[0] + 1.2, q[1] + 1.6), (q[0] - 1.6, q[1] + 1.2)]), PUMP[1:4], round_=1).dots(STRAW[3], (q[0] - 2, q[1]), (q[0] + 1.6, q[1]))
    f.limb([(9, 20.4 + y), (23.4, 19.6 + y)], [1, 1], LEATHER[1:], round_=1, seam=BLACK)
    vial(f, 12, 22.6 + y, 1.5)
    f.ball(20, 22 + y, 1.6, 1.7, BONE[1:], seam=BLACK).dots(BLACK, (19, 22 + y), (20, 22 + y))
    # hair, face, nose
    for s, l in ((-1, 9), (1, 8)):
        f.limb(curve((15 + s * 3, 7 + y), (15 + s * 7, 10 + y), (15 + s * 6, 7 + l + y + sw * 0.3), 7), [2, 1.6, 0.5], GHOST[:4], round_=1.4, seam=BLACK)
    f.ball(14.6, 9.4 + y, 4, 4.2, WITCHSKIN, lift=0.04, seam=BLACK)
    f.limb(curve((13.4, 9.6 + y), (9.6, 10 + y), (9, 13 + y), 5), [1.4, 0.9, 0.5], WITCHSKIN[1:], round_=1, lift=0.1, seam=WITCHSKIN[0]).dots(PUMP[1], (10, 11 + y))
    f.vol(ell(13.4, 13 + y, 1.9, 0.8 if p < STRIKE else 1.6), WINE[:2]).dots("#ffffff", (13, 12.6 + y))
    for x in (12, 17):
        f.dots("#ffd030" if p < WIND else "#ffffff", (x, 8 + y), (x + 1, 8 + y)).dots(BLACK, (x, 7 + y), (x + 1, 7 + y))
    f.vol(ell(15.4, 5.6 + y, 9.6, 2.1), NIGHTC, round_=1.8, lift=0.08, seam=BLACK)
    f.vol(joints([(15.4, 4 + y), (17, 0.6 + y), (20.4, -1.6 + y), (25, 0.6 + y)], [4.8, 3.6, 2.2, 0.7]), NIGHTC, round_=3, seam=BLACK)
    f.vol(poly([(10.8, 2.6 + y), (20.4, 2.6 + y), (20.6, 4.8 + y), (10.4, 4.8 + y)]), PUMP[1:], round_=1.2).vol(poly([(13.6, 2.2 + y), (17, 2.2 + y), (17, 5 + y), (13.6, 5 + y)]), P_GOLD[2:], round_=1, seam=BLACK)
    # broom, far hand
    far = posed(p, (26, 19 + y), (27, 14 + y), (24, 20 + y))
    f.limb([(far[0] - 0.6, far[1] - 14), (far[0] + 1, min(26, far[1] + 5))], [0.9, 0.9], LEATHER[1:], round_=1, seam=BLACK)
    b = (far[0] + 1.2, min(25, far[1] + 5))
    for k in range(5):
        f.vol(capsule(b, (b[0] - 3.4 + k * 1.7, b[1] + 6), 1.6, 0.6), STRAW[k % 2:], round_=1.2)
    f.vol(poly([(b[0] - 1.8, b[1] - 0.6), (b[0] + 1.8, b[1] - 0.6), (b[0] + 2, b[1] + 1.2), (b[0] - 2, b[1] + 1.2)]), WINE[2:], round_=1)
    arm(f, [(21, 14.6 + y), (24.6, 17 + y), far], [2.5, 2.1, 1.4], NIGHTC[1:], WITCHSKIN[1:], -0.03)
    # near hand: a hex
    hand = posed(p, (6, 19 + y), (6, 7 + y), (27, 14 + y))
    hexr = R("#5c1c9c", "#a850f0", "#e8b0ff", "#ffffff")
    if p == STRIKE:
        f.ball(48, 13 + y, 6.4, 6.2, hexr, lift=0.1)
        f.vol(ell(45.8, 12 + y, 1.5, 1.8), NIGHTC[:1]).vol(ell(50.2, 12 + y, 1.5, 1.8), NIGHTC[:1]).vol(ell(48, 16.4 + y, 2.6, 1.3), NIGHTC[:1])
        for k in range(8):
            f.ball(41 - k * 1.7, 13 + y + math.sin(k * 1.4) * 2.4, 2.4 - k * 0.22, 2, hexr, lift=0.04)
        burst(f, 48, 13 + y, 8, 12, 10, ("#e8b0ff", "#a850f0"), 0.3)
    else:
        f.ball(hand[0] - 1.4, hand[1] - 3.6, 2.2 if p < WIND else 3.6, 2.2 if p < WIND else 3.6, hexr, lift=0.15).spark(int(hand[0] - 2), int(hand[1] - 5), "#ffffff")
    arm(f, [(11, 14.6 + y), ((11 + hand[0]) / 2 - (1.4 if p < STRIKE else 0), (14.6 + hand[1]) / 2 + 1), hand], [2.6, 2.2, 1.4], NIGHTC[1:], WITCHSKIN[1:])
    return f


def scarecrow(p):
    """A scarecrow off its pole, a sickle in each sleeve."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + 2
    for x, s in ((13, sw), (19, -sw)):
        f.limb([(x, 21 + y), (x + s / 2, 29)], [2.2, 1.9], R("#1c2844", "#344c74", "#5878a4"), seam=BLACK)
        for k in range(3):
            f.line((x + s / 2 - 1 + k, 29), (x + s / 2 - 2 + k * 2, 31), STRAW[2 + k % 2])
    f.vol(poly([(9, 12 + y), (23, 12 + y), (22, 23 + y), (16, 24 + y), (10, 23 + y)]), WINE[1:], round_=4, seam=BLACK)
    for k in range(3):
        f.line((10, 14.6 + k * 3 + y), (22, 14.6 + k * 3 + y), WINE[1]).line((12 + k * 4, 12 + y), (12 + k * 4, 23 + y), STRAW[1], 130)
    f.vol(poly([(17, 17 + y), (20.4, 17 + y), (20.4, 20.6 + y), (17, 20.6 + y)]), PUMP[2:], round_=1)
    for k in range(7):
        a = math.pi * k / 6
        f.line((16 + math.cos(a) * 3, 11.6 + y), (16 + math.cos(a) * 6, 12 + math.sin(a) * 3 + y), STRAW[2 + k % 2])
    f.ball(16, 8 + y, 4.6, 4.8, STRAW[:4], lift=0.04, seam=BLACK)
    for x in (13.4, 18.6):
        f.line((x - 1, 7 + y), (x + 1, 9 + y), BLACK).line((x + 1, 7 + y), (x - 1, 9 + y), BLACK)
        if p >= WIND:
            f.dots("#ff5020", (x, 8 + y))
    for k in range(6):
        f.line((12.6 + k * 1.4, 10.6 + y + (k % 2)), (12.6 + k * 1.4, 11.6 + y + (k % 2)), BLACK)
    f.vol(ell(16, 4.6 + y, 8, 1.8), LEATHER[1:], round_=1.6, lift=0.06, seam=BLACK).vol(joints([(16, 3 + y), (17, 0 + y), (20, -1.4 + y)], [3.8, 2.8, 1]), LEATHER[1:], round_=2.4, seam=BLACK)

    def sickle(hand, d, big=1.0):
        pts = [(hand[0] + math.cos(d + t) * 5.4 * big + math.cos(d) * 3, hand[1] + math.sin(d + t) * 5.4 * big + math.sin(d) * 3) for t in [k * 0.4 - 1.5 for k in range(9)]]
        f.limb(pts, [1.5 * big, 1.2 * big, 0.3], STEEL[2:], round_=1.2, seam=BLACK)
    near, far = posed(p, (4, 20 + y), (6, 10 + y), (26, 12 + y)), posed(p, (28, 20 + y), (26, 10 + y), (25, 20 + y))
    sickle(far, posed(p, 1.2, -1.2, 0.3))
    arm(f, [(22, 13.6 + y), ((22 + far[0]) / 2 + 1, (13.6 + far[1]) / 2 + 1), far], [2.4, 2.2, 1.6], WINE[1:], STRAW[1:], -0.05)
    sickle(near, posed(p, 1.9, -1.9, 0), 1.0 if p < STRIKE else 1.5)
    if p == STRIKE:
        slash(f, (30, -1 + y), (54, 1 + y), (46, 25 + y), ("#ffffff", "#f4d478", "#946820"))
    arm(f, [(10, 13.6 + y), ((10 + near[0]) / 2 - (1 if p < STRIKE else 0), (13.6 + near[1]) / 2 + 1), near], [2.4, 2.2, 1.6], WINE[1:], STRAW[1:])
    return f


def hollow_bat(p):
    """A great orange-bellied bat."""
    f = wide(p)
    up = {STAND: -5, WALK1: 3, WALK2: -2, WIND: -8, STRIKE: 5}[p]
    dx = 14 if p == STRIKE else 0
    y = {WALK1: -1, WIND: 1}.get(p, 0)
    for s in (-1, 1):
        tip = (16 + dx + s * 15, 13 + up + y)
        elb = (16 + dx + s * 9, 8 + up * 0.7 + y)
        f.vol(poly([(16 + dx + s * 2, 12 + y), elb, tip, (16 + dx + s * 13, 18 + up * 0.7 + y), (16 + dx + s * 10.6, 16.4 + up * 0.4 + y), (16 + dx + s * 8, 21 + up * 0.4 + y), (16 + dx + s * 5.6, 18 + y), (16 + dx + s * 3, 21 + y)]), NIGHTC, round_=2.4, lift=0.04, seam=BLACK)
        for e in (tip, (16 + dx + s * 13, 18 + up * 0.7 + y), (16 + dx + s * 8, 21 + up * 0.4 + y)):
            f.line(elb, e, NIGHTC[3])
        f.dots(BONE[3], elb)
    f.ball(16 + dx, 17 + y, 4, 5.4, NIGHTC[1:], seam=BLACK).vol(ell(16 + dx, 18.6 + y, 2.6, 3.4), PUMP[1:], round_=2)
    f.ball(16 + dx, 11.4 + y, 4, 3.6, NIGHTC[1:], lift=0.05, seam=BLACK)
    for s in (-1, 1):
        f.vol(poly([(16 + dx + s * 1, 9 + y), (16 + dx + s * 4, 9.6 + y), (16 + dx + s * 4.4, 3.6 + y)]), NIGHTC[1:], round_=1.2, seam=BLACK)
        f.dots("#ffd030" if p < WIND else "#ffffff", (16 + dx + s * 2 - (s < 0), 11 + y), (16 + dx + s * 2 - (s < 0), 10 + y))
    f.vol(ell(16 + dx, 14 + y, 2, 0.9 if p < STRIKE else 2), WINE[:2]).dots("#ffffff", (14 + dx, 14 + y), (17 + dx, 14 + y), (14 + dx, 15 + y), (17 + dx, 15 + y))
    if p == STRIKE:
        for k, r in enumerate((8, 12, 16)):
            for q in range(30):
                a = -0.75 + q * 0.05
                f.px(35 + math.cos(a) * r, 15 + math.sin(a) * r, PUMP[4 - k], 230 - 50 * k)
    return f


def harvest_ghost(p):
    """A ghost wearing a carved gourd for a face, a candle in its sleeve."""
    f = wide(p)
    bob, sw = step(p)
    y = bob * 1.4
    wave = [(16 + x, 28 + y + (2.4 if k % 2 else -0.6) + (sw * 0.3 if k % 2 else 0)) for k, x in enumerate((9, 6, 3, 0, -3, -6, -9))]
    f.vol(poly([(10, 11 + y), (22, 11 + y), (25.4, 20 + y)] + wave + [(6.6, 20 + y)]), GHOST, round_=5)
    for a, b in (((13, 17), (12, 27)), ((19, 17), (20, 27))):
        f.line((a[0], a[1] + y), (b[0], b[1] + y), GHOST[1])
    f.ghostly(215)
    gourd(f, 16, 8.4 + y, 7.4, 6.2)
    f.limb(curve((16, 3 + y), (16, 0 + y), (18.6, -0.6 + y), 5), [1.2, 0.8], VINE, round_=1, seam=BLACK)
    carve(f, [(11, 5.6 + y), (14.6, 8.2 + y), (11.6, 9 + y)])
    carve(f, [(21, 5.6 + y), (17.4, 8.2 + y), (20.4, 9 + y)])
    o = 0 if p < STRIKE else 1.6
    carve(f, [(11.4, 10.4 + y), (14, 11.2 + y), (16, 10.6 + y), (18, 11.2 + y), (20.6, 10.4 + y), (18, 13 + o + y), (14, 13 + o + y)])
    hand = posed(p, (5, 17 + y), (6, 6 + y), (28, 15 + y))
    f.limb([(10, 14 + y), ((10 + hand[0]) / 2 - 0.6, (14 + hand[1]) / 2 + 1.4), hand], [2.6, 2.4, 1.6], GHOST, round_=2, seam=GHOST[0])
    f.vol(poly([(hand[0] - 1.2, hand[1] - 5), (hand[0] + 1.2, hand[1] - 5), (hand[0] + 1.2, hand[1]), (hand[0] - 1.2, hand[1])]), LINEN[1:], round_=1, seam=BLACK)
    n = 1 if p < STRIKE else 5
    for k in range(n):
        s = 1 + k * 0.55
        f.vol(poly([(hand[0] - 1.3 * s + k * 6, hand[1] - 5 + k), (hand[0] + 1.3 * s + k * 6, hand[1] - 5 + k), (hand[0] + 0.4 + k * 6, hand[1] - 9 * (0.8 + s * 0.2) + k)]), FIRE[2:], round_=1.2).ball(hand[0] + k * 6, hand[1] - 5 + k, 1.4 * s, 1.1 * s, FIRE[2:], lift=0.1)
    f.limb([(22, 14 + y), (26, 17 + y), (27, 21 + y)] if p < STRIKE else [(22, 14 + y), (26, 18 + y), (28, 22 + y)], [2.6, 2.2, 1.2], GHOST, round_=2, seam=GHOST[0])
    return f


# ------------------------------------------------------------------------------------------------
# the Primeval Jungle

KAIJU = R("#081c1c", "#103c38", "#1c6858", "#389c78", "#7cd8a0", "#d0ffd0")
KBELLY = R("#4c4020", "#8c7c3c", "#ccbc70", "#f4ecb4")
PLASMA = R("#0c5cb0", "#28c0f8", "#a0fcff", "#ffffff")
RAPT = R("#2c1408", "#6c2c10", "#b4541c", "#ec8c38", "#ffcc80")
TREX = R("#1c1c0c", "#3c4018", "#687030", "#9ca854", "#d4dc90")
HORNED = R("#241830", "#443058", "#705488", "#a484b4", "#dcc4e0")


def spines(f, pts, ramp, h=4.0, lit=None):
    """Plates standing along a back: `pts` is where each is and which way up it points."""
    for k, (x, y, a) in enumerate(pts):
        s = h * (0.7 + 0.5 * math.sin(math.pi * (k + 0.6) / len(pts)))
        ux, uy = math.cos(a), math.sin(a)
        f.vol(poly([(x - uy * 2.1, y + ux * 2.1), (x + uy * 2.1, y - ux * 2.1), (x + ux * s - uy * 0.2, y + uy * s)]), ramp, round_=1.4, lift=0.08, seam=BLACK)
        if lit:
            f.line((x, y), (x + ux * s * 0.6, y + uy * s * 0.6), lit)


def kaiju(p):
    """The Ancient Kaiju: a mountain with a jaw, its back plates lighting before it breathes."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    hot = p >= WIND
    f.limb(curve((12, 25 + y), (2, 33), (-1, 20 + y + sw * 0.6), 12), [5, 3.4, 0.9], KAIJU, seam=BLACK)
    lean = posed(p, 0, -1.6, 3)
    spines(f, [(3, 25 + y, -2.4), (6.6, 22 + y, -2.6), (7, 17 + y, -2.8), (8 + lean * 0.4, 11.4 + y, -2.6), (11 + lean * 0.8, 6.4 + y, -2.2)], PLASMA if hot else R("#103c38", "#2c7c6c", "#7cd8a0"), 6.6, "#ffffff" if hot else KAIJU[4])
    for x, s, far in ((21, -sw, 1), (12.6, sw, 0)):
        f.limb([(x, 23 + y), (x + 1 + s * 0.4, 27), (x + s * 0.5, 30)], [4.8, 3.8, 3], KAIJU[:5] if far else KAIJU, lift=-0.08 if far else 0.03, seam=BLACK)
        for q in (-2.4, 0.4, 3):
            f.vol(poly([(x + s * 0.5 + q - 0.4, 29.6), (x + s * 0.5 + q + 1.8, 29.6), (x + s * 0.5 + q + 1.4, 31.8)]), BONE[2:], round_=1)
    f.vol(joints([(15, 23 + y), (15 + lean * 0.4, 16 + y), (17 + lean * 0.8, 10 + y)], [8, 7, 4.6]), KAIJU, round_=6.4, seam=BLACK)
    f.vol(joints([(18, 24 + y), (19 + lean * 0.4, 17 + y), (20 + lean * 0.8, 11.6 + y)], [4, 3.9, 2.4]), KBELLY, round_=3.4)
    for k in range(6):
        f.line((15.6 + k * 0.3 + lean * 0.12 * k, 25 - k * 2.5 + y), (22.4 - k * 0.1 + lean * 0.12 * k, 25 - k * 2.5 + y), KBELLY[0])
    for q in ((9.6, 20), (12, 14.4), (11, 25), (14, 10.4), (8.8, 24)):
        f.dots(KAIJU[4], (q[0] + lean * 0.3, q[1] + y), (q[0] + 1 + lean * 0.3, q[1] + y)).dots(KAIJU[1], (q[0] + lean * 0.3, q[1] + 1 + y))
    # arms with claws
    fa = posed(p, ((23, 14), (27.4, 16), (28, 20)), ((22, 12), (27, 8), (29, 3)), ((25, 14), (29, 18), (31, 23)))
    na = posed(p, ((11, 14), (12, 19), (17, 21)), ((10, 12), (6, 9), (9, 3)), ((14, 14), (19, 20), (26, 21)))
    for q, lf in ((fa, -0.08), (na, 0.06)):
        w = [(a, b + y) for a, b in q]
        f.limb(w, [2.8, 2.4, 1.9], KAIJU, lift=lf, seam=BLACK)
        for k in (-1, 0, 1):
            e = w[2]
            f.vol(capsule((e[0] + k * 1.2, e[1]), (e[0] + k * 1.8 + 1.4, e[1] + (2.8 if e[1] > 6 else -2.6)), 0.8, 0.2), BONE[2:], round_=1)
    # head
    hx, hy, gape = posed(p, (21, 5.4 + y, 0.8), (18, 4 + y, 1.6), (26, 6 + y, 4.2))
    f.ball(hx - 1, hy, 4.8, 4.2, KAIJU, lift=0.04, seam=BLACK)
    f.vol(joints([(hx, hy + 2.4), (hx + 6.4, hy + 2.8 + gape)], [2.3, 1.5]), KAIJU[:5], round_=1.8, lift=-0.06, seam=BLACK)
    if gape > 1:
        f.vol(poly([(hx + 1, hy + 2), (hx + 7, hy + 2), (hx + 6.6, hy + 2.4 + gape), (hx + 1, hy + 3)]), PLASMA if hot else WINE, round_=1.4)
    f.vol(joints([(hx, hy - 0.6), (hx + 7, hy + 0.4)], [3, 2]), KAIJU, round_=2.4, lift=0.1, seam=BLACK)
    for k in range(4):
        f.dots("#ffffff", (hx + 2 + k * 1.7, hy + 2.4)).dots("#ffffff", (hx + 2.8 + k * 1.4, hy + 1.8 + gape))
    f.dots("#ffd030" if not hot else "#ffffff", (hx + 2, hy - 1), (hx + 3, hy - 1)).line((hx, hy - 2.4), (hx + 4, hy - 1.8), KAIJU[0]).dots(BLACK, (hx + 8, hy - 0.4))
    for s in (-3.4, -0.6):
        f.vol(capsule((hx + s, hy - 3), (hx + s - 2.6, hy - 6.6), 1.3, 0.3), BONE[1:], round_=1.2, seam=BLACK)
    if p == STRIKE:
        for k in range(26):
            x = hx + 8 + k
            r = 2.2 + k * 0.17 + 0.5 * math.sin(k * 1.4)
            for q in range(int(-r), int(r) + 1):
                c = PLASMA[3 if abs(q) < r * 0.35 else 2 if abs(q) < r * 0.7 else 1]
                f.px(x, hy + 4 + k * 0.16 + q, c)
        burst(f, hx + 33, hy + 8, 5, 9, 9, ("#a0fcff", "#28c0f8"), 0.2)
    return f


def tyrant(p):
    """The Tyrant King: all head, scarred, a crown of feathers it grew itself."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + (1.4 if p == WIND else 0)
    dx = 5 if p == STRIKE else 0
    f.limb(curve((9 + dx, 18 + y), (2 + dx, 17 + y), (-2 + dx, 10 + y + sw * 0.6), 10), [4.4, 2.8, 0.6], TREX, seam=BLACK)
    for x, s, far in ((15, -sw, 1), (10, sw, 0)):
        f.limb([(x + dx, 20 + y), (x + 2.6 + dx + s * 0.3, 24.6), (x - 0.6 + dx + s * 0.7, 28), (x + 1 + dx + s * 0.8, 30.4)], [4.4, 3, 1.8, 1.5], TREX[:4] if far else TREX, lift=-0.1 if far else 0.03, seam=BLACK)
        for q in (0, 2, 4):
            f.vol(poly([(x + dx + s * 0.8 + q - 0.4, 29.8), (x + dx + s * 0.8 + q + 1.4, 29.8), (x + dx + s * 0.8 + q + 1.8, 31.6)]), BONE[2:], round_=1)
    f.vol(joints([(9 + dx, 18.6 + y), (15 + dx, 16 + y), (19 + dx, 11 + y)], [5.8, 5.8, 4.4]), TREX, round_=5, seam=BLACK)
    f.vol(joints([(13 + dx, 22 + y), (18 + dx, 18 + y), (20.6 + dx, 13.6 + y)], [1.8, 2.4, 2]), KBELLY, round_=2)
    for k in range(5):
        f.vol(poly([(5 + k * 2.4 + dx, 13.6 - k * 0.5 + y), (7.2 + k * 2.4 + dx, 13 - k * 0.5 + y), (6.6 + k * 2.6 + dx, 18 - k * 0.6 + y)]), RAPT[1:4], round_=1)
    f.limb([(20 + dx, 16 + y), (23 + dx, 18.4 + y), (24.6 + dx, 17.4 + y)], [1.6, 1.1, 0.8], TREX, round_=1.2, seam=BLACK).dots("#ffffff", (25.6 + dx, 18 + y), (25.6 + dx, 17 + y))
    hx, hy, gape = posed(p, (21, 7 + y, 1.2), (18, 4 + y, 3.6), (33, 9 + y, 6))
    if p == STRIKE:
        f.limb([(21 + dx, 12 + y), (hx - 1, hy + 1)], [5, 4.6], TREX, seam=BLACK)
    for k in range(5):
        a = -2.9 + k * 0.28
        f.vol(capsule((hx - 2, hy - 1), (hx - 2 + math.cos(a) * 8, hy - 1 + math.sin(a) * 8), 1.5, 0.5), (RAPT if k % 2 else WINE)[1:], round_=1.2, seam=BLACK)
    f.vol(joints([(hx - 1, hy + 3), (hx + 8, hy + 3 + gape)], [2.8, 1.9]), TREX[:4], round_=2, lift=-0.06, seam=BLACK)
    if gape > 1:
        f.vol(poly([(hx, hy + 2), (hx + 9, hy + 2.6), (hx + 8, hy + 2.6 + gape), (hx, hy + 4)]), WINE, round_=1.6).vol(joints([(hx + 2, hy + 4), (hx + 6, hy + 2.6 + gape * 0.8)], [1, 0.8]), WINE[3:], round_=1)
    f.vol(poly([(hx - 5, hy + 1), (hx - 3.6, hy - 4), (hx + 2, hy - 5), (hx + 9.4, hy - 2.4), (hx + 10.6, hy + 0.6), (hx + 9.6, hy + 2.8), (hx, hy + 3.4)]), TREX, round_=3.4, lift=0.06, seam=BLACK)
    for k in range(6):
        f.vol(poly([(hx + 1 + k * 1.6, hy + 2.4), (hx + 2.4 + k * 1.6, hy + 2.4), (hx + 1.8 + k * 1.6, hy + 5)]), BONE[3:], round_=1).dots("#ffffff", (hx + 1.6 + k * 1.2, hy + 1.6 + gape))
    f.dots("#ff4020" if p < WIND else "#ffffff", (hx + 2, hy - 2), (hx + 3, hy - 2)).line((hx, hy - 3.6), (hx + 4, hy - 3), TREX[0]).dots(BLACK, (hx + 9, hy - 1)).line((hx + 4, hy - 3), (hx + 6, hy + 1), WINE[3])
    if p == STRIKE:
        slash(f, (hx + 12, hy - 8), (hx + 24, hy + 1), (hx + 13, hy + 14), ("#ffffff", "#d4dc90", "#9ca854"))
    return f


def three_horn(p):
    """The Three-Horned Elder: a frill painted by somebody long gone, moss in every fold."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    dx = posed(p, 0, -2, 6)
    low = posed(p, 0, 3, 2)
    f.limb(curve((4 + dx, 19 + y), (-1 + dx, 20 + y), (-1 + dx, 26 + y), 7), [3.4, 2, 0.6], HORNED, seam=BLACK)
    for x, s, far in ((19, -sw, 1), (8, sw, 1), (16.4, sw, 0), (5.4, -sw, 0)):
        f.limb([(x + dx, 22 + y), (x + dx + s * 0.6, 30)], [3.2, 2.6], HORNED[:4] if far else HORNED, lift=-0.1 if far else 0.03, seam=BLACK)
        if not far:
            f.dots(BONE[3], (x + dx + s * 0.6 - 2, 31), (x + dx + s * 0.6, 31), (x + dx + s * 0.6 + 2, 31))
    f.vol(joints([(6 + dx, 18 + y), (12 + dx, 16 + y), (19 + dx, 17 + y)], [5.8, 7, 5.6]), HORNED, round_=6, seam=BLACK)
    for x, yy, r in ((6, 12.6, 2.6), (11, 9.6, 3.2), (15.4, 10.4, 2)):
        f.vol(ell(x + dx, yy + y, r, 1.4), VINE[1:], round_=1.2)
    f.dots(PUMP[4], (11 + dx, 8.6 + y)).dots(WINE[4], (6 + dx, 11.8 + y))
    hx, hy = 22 + dx, 14 + y + low
    # frill
    f.vol(poly([(hx - 2, hy + 6), (hx - 7, hy + 1), (hx - 7.4, hy - 6), (hx - 3, hy - 11), (hx + 2, hy - 10), (hx + 3, hy - 2)]), HORNED[1:], round_=2.6, lift=0.06, seam=BLACK)
    for q, r, c in (((hx - 3, hy - 5), 2.3, PUMP[1:]), ((hx - 3, hy - 5), 1.1, CANDLE[1:]), ((hx - 4.4, hy + 0.6), 1.3, PUMP[1:])):
        f.vol(ell(q[0], q[1], r, r), c, round_=1.4)
    for a in range(6):
        t = a / 5
        e = (hx - 7.6 + 8 * max(0, t - 0.4), hy + 2 - 13 * t + max(0, t - 0.6) * 4)
        f.vol(poly([(e[0] - 1, e[1] + 1), (e[0] + 1.4, e[1] + 0.6), (e[0] - 1, e[1] - 2)]), BONE[2:], round_=1)
    f.vol(joints([(hx, hy), (hx + 5, hy + 2.6), (hx + 8, hy + 5)], [4.4, 3.2, 1.7]), HORNED, round_=3.2, lift=0.08, seam=BLACK)
    f.vol(poly([(hx + 6, hy + 3), (hx + 10, hy + 5), (hx + 7.6, hy + 8)]), BONE[1:4], round_=1.4, seam=BLACK).line((hx + 2, hy + 5), (hx + 7, hy + 6), HORNED[0])
    f.dots("#ffd030" if p < WIND else "#ffffff", (hx + 2, hy), (hx + 3, hy)).line((hx + 1, hy - 1), (hx + 4, hy - 1), HORNED[0])
    for s, ln in ((0, 9), (2.4, 10)):
        f.limb(curve((hx + 0.6 + s, hy - 2.4 + s * 0.4), (hx + 4 + s, hy - 5), (hx + ln + s, hy - 7 + low), 7), [1.5, 1.1, 0.3], BONE, round_=1.2, lift=0.08, seam=BLACK)
    f.limb([(hx + 6, hy + 1), (hx + 8.6, hy - 2.6)], [1.2, 0.3], BONE[1:], round_=1, seam=BLACK)
    if p == STRIKE:
        for k in range(7):
            yy = hy - 9 + k * 3
            f.line((hx + 14 + abs(k - 3) * -1.4, yy), (hx + 30 - abs(k - 3) * 3, yy), ("#ffffff", "#f4ecb4")[k % 2], 220)
        burst(f, hx + 22, hy, 4, 10, 11, ("#ffffff", "#ffd070"), 0.2)
    return f


def raptor(p):
    """A raptor, striped and feathered, one claw up."""
    f = wide(p)
    bob, sw = step(p)
    y = bob + posed(p, 0, 2.4, -2)
    dx = posed(p, 0, -1, 12)
    f.limb(curve((10 + dx, 19 + y), (3 + dx, 18 + y), (-1 + dx, 11 + y + sw * 0.5), 9), [3, 1.8, 0.5], RAPT, seam=BLACK)
    for x, s, far in ((16, -sw, 1), (12, sw, 0)):
        if p == STRIKE:
            pts = [(x + dx, 21 + y), (x + dx + 5, 24 + y), (x + dx + 11, 22 + y + (0 if far else 3))]
        else:
            pts = [(x + dx, 21 + y), (x + dx + 2.4 + s * 0.3, 25), (x + dx - 0.4 + s * 0.8, 28), (x + dx + 1.4 + s, 30.4)]
        f.limb(pts, [2.8, 1.8, 1.2, 1], RAPT[:4] if far else RAPT, lift=-0.1 if far else 0.03, seam=BLACK)
        e = pts[-1]
        f.vol(capsule(e, (e[0] + 3, e[1] - 1.6), 0.9, 0.2), BONE[2:], round_=1)
    f.vol(joints([(10 + dx, 19 + y), (17 + dx, 17 + y), (20 + dx, 12 + y)], [4, 4.2, 2.6]), RAPT, round_=3.6, seam=BLACK)
    for k in range(4):
        f.line((8 + k * 3 + dx, 15.6 - k * 0.3 + y), (9 + k * 3 + dx, 19 + y), RAPT[0])
    f.vol(capsule((18 + dx, 17 + y), (23 + dx, 21 + y), 2.2, 0.6), R("#103c5c", "#2c80b0", "#80d0f0"), round_=1.6, seam=BLACK)
    hx, hy = 22.6 + dx, 8.4 + y
    for k in range(4):
        f.vol(capsule((hx - 2, hy - 1), (hx - 7 - k % 2, hy - 5 + k * 2), 1.1, 0.3), (R("#103c5c", "#2c80b0", "#80d0f0"), WINE[2:])[k % 2], round_=1)
    g = posed(p, 0.4, 1.4, 3)
    f.vol(joints([(hx, hy + 1.6), (hx + 6, hy + 2 + g)], [1.6, 0.9]), RAPT[:4], round_=1.2, seam=BLACK)
    f.vol(joints([(hx - 0.6, hy), (hx + 6.6, hy + 0.8)], [3, 1.4]), RAPT, round_=2.2, lift=0.1, seam=BLACK)
    f.dots("#b8f048" if p < WIND else "#ffffff", (hx + 1, hy - 1), (hx + 2, hy - 1)).dots(BLACK, (hx + 2, hy - 1))
    for k in range(3):
        f.dots("#ffffff", (hx + 3 + k * 1.7, hy + 2))
    if p == STRIKE:
        slash(f, (44, 8), (58, 16), (46, 29), ("#ffffff", "#ffcc80", "#b4541c"))
    return f


def club_tail(p):
    """An armoured old beast with a club for a tail."""
    f = wide(p)
    bob, sw = step(p)
    y = bob
    for x, s, far in ((20, -sw, 1), (10, sw, 1), (22.4, sw, 0), (8, -sw, 0)):
        f.limb([(x, 23 + y), (x + s * 0.5, 30)], [2.8, 2.3], TREX[:4] if far else TREX, lift=-0.1 if far else 0.02, seam=BLACK)
    if p == STRIKE:
        f.limb(curve((24, 20 + y), (36, 24 + y), (48, 16 + y), 10), [3, 2, 1.8], TREX, seam=BLACK)
        f.ball(51, 14.6 + y, 5.8, 5, BONE[:4], seam=BLACK)
        for k in range(5):
            a = -1.9 + k * 0.8
            f.vol(capsule((51 + math.cos(a) * 4.6, 14.6 + y + math.sin(a) * 4), (51 + math.cos(a) * 9, 14.6 + y + math.sin(a) * 8), 1.5, 0.3), BONE[2:], round_=1.2)
        burst(f, 51, 15 + y, 9, 12.6, 9, ("#f4ecb4", "#ffffff"), 0.5)
    else:
        t = posed(p, (28.6, 14 + y + sw * 0.5), (27, 5 + y), None)
        f.limb(curve((23, 20 + y), (30, 21 + y), t, 8), [3, 1.9, 1.6], TREX, seam=BLACK)
        f.ball(t[0], t[1] - 1, 3.6, 3.2, BONE[:4], seam=BLACK).dots(BONE[4], (t[0] - 1, t[1] - 2))
    f.vol(ell(15.4, 19 + y, 10.6, 6.6), TREX, round_=6, seam=BLACK)
    for j, (yy, n, x0) in enumerate(((13.4, 4, 9.6), (16.6, 5, 7.4), (20, 5, 8))):
        for k in range(n):
            x = x0 + k * 3.8
            f.ball(x, yy + y, 1.7, 1.4, BONE[:4], lift=0.12, seam=TREX[0])
    for x in (8, 12, 16, 20):
        f.vol(poly([(x - 1.4, 13.4 + y), (x + 1.4, 13.2 + y), (x - 0.4, 8.4 + y + (x % 8) / 4)]), BONE[1:], round_=1.2, seam=BLACK)
    f.ball(4.6, 20 + y, 4, 3.6, TREX, lift=0.08, seam=BLACK).vol(ell(2, 21.6 + y, 1.9, 1.6), BONE[1:4], round_=1.4, seam=BLACK)
    for q in (-1.6, 2.2):
        f.vol(capsule((4.6 + q, 17 + y), (5.6 + q * 1.8, 13.6 + y), 1, 0.3), BONE[2:], round_=1, seam=BLACK)
    f.dots("#ffd030" if p < WIND else "#ffffff", (3, 19 + y), (4, 19 + y)).line((2, 18 + y), (5, 18 + y), TREX[0])
    return f


def pterosaur(p):
    """A pterosaur: more beak than bird."""
    f = wide(p)
    up = {STAND: -6, WALK1: 4, WALK2: -1, WIND: -9, STRIKE: 4}[p]
    dx = 8 if p == STRIKE else 0
    y = {WALK1: -1.4, WIND: 1}.get(p, 0)
    skin = R("#14343c", "#286068", "#4c9c94", "#94d8bc", "#e0fce0")
    for s in (-1, 1):
        elb, tip = (14 + dx + s * 7, 12 + up * 0.5 + y), (14 + dx + s * 15, 13 + up + y)
        f.vol(poly([(14 + dx + s * 2, 14 + y), elb, tip, (14 + dx + s * 11, 19 + up * 0.5 + y), (14 + dx + s * 6, 22 + up * 0.2 + y), (14 + dx + s * 2, 22 + y)]), skin, round_=2.2, lift=0.05 if s < 0 else -0.04, seam=BLACK)
        f.limb([(14 + dx + s * 2, 14 + y), elb, tip], [1.4, 1.2, 0.5], skin[1:], round_=1)
        for q in (7, 10):
            f.line(elb, (14 + dx + s * q, 20 + up * 0.35 + y), skin[1])
    f.vol(joints([(13 + dx, 23 + y), (14 + dx, 17 + y), (17 + dx, 12 + y)], [1.6, 3.2, 2]), skin, round_=2.6, seam=BLACK)
    f.limb([(12 + dx, 23 + y), (9 + dx, 27 + y)], [1, 0.5], skin, round_=1, seam=BLACK)
    hx, hy = 18 + dx, 9.6 + y
    f.limb([(hx - 1, hy), (hx - 8, hy - 5)], [2, 0.5], PUMP[1:], round_=1.4, seam=BLACK)
    f.ball(hx, hy, 2.8, 2.5, skin, lift=0.08, seam=BLACK)
    g = posed(p, 0.2, 1, 2.4)
    f.vol(poly([(hx + 1, hy + 0.8), (hx + 11, hy + 3 + g), (hx + 1, hy + 2.8)]), STRAW[1:4], round_=1.2, seam=BLACK)
    f.vol(poly([(hx + 1, hy - 1.8), (hx + 12, hy + 2), (hx + 1, hy + 1.2)]), STRAW[2:], round_=1.4, seam=BLACK)
    f.dots("#ff4020" if p < WIND else "#ffffff", (hx, hy - 1), (hx + 1, hy - 1))
    if p == STRIKE:
        for k in range(5):
            yy = 6 + k * 4.4
            f.line((hx + 14 + (k % 2) * 3, yy), (hx + 28 + (k % 2) * 3, yy + 2), ("#e0fce0", "#94d8bc")[k % 2], 220)
            f.vol(poly([(hx + 28 + (k % 2) * 3, yy + 0.6), (hx + 32 + (k % 2) * 3, yy + 2.4), (hx + 28 + (k % 2) * 3, yy + 3.6)]), skin[3:], round_=1)
    return f


SPRITES = {
    "Plague Doctor": ("plague", plague_doctor), "Plague Cure": ("plague", plague_cure), "Spilt Cure": ("plague", spilt_cure),
    "R2 Hollow Bellringer": ("plague", bellringer), "R2 Plague Abbess": ("plague", abbess),
    "R2 Plague Rat": ("plague", plague_rat), "R2 Bell Penitent": ("plague", penitent), "R2 Leech Bearer": ("plague", leech_bearer),
    "Possessed Pumpkin": ("hollow", possessed_pumpkin), "Possessed Pumpkinling": ("hollow", pumpkinling),
    "R2 Headless Rider": ("hollow", headless_rider), "R2 Hollow Witch": ("hollow", hollow_witch),
    "R2 Sickle Scarecrow": ("hollow", scarecrow), "R2 Hollow Bat": ("hollow", hollow_bat), "R2 Harvest Ghost": ("hollow", harvest_ghost),
    "Ancient Kaiju": ("primal", kaiju),
    "R2 Tyrant King": ("primal", tyrant), "R2 Horned Elder": ("primal", three_horn),
    "R2 Raptor": ("primal", raptor), "R2 Club Tail": ("primal", club_tail), "R2 Pterosaur": ("primal", pterosaur),
}
