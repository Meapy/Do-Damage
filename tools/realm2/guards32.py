"""The waystones and who holds them (tools/build_realm2.py): the Iron Marshal and his soldiers, the
Gilded Magistrate, the Pale Prophet and his two orbs, 32 by 32 (big.py); the waystone itself, sealed
and open; and the floors and pylons round it."""
import math

from .big import STAND, WALK1, WALK2, WIND, STRIKE, C, R, Fig, capsule, curve, ell, joints, poly
from .camp_scenery import fx, magic
from .camps32 import BLACK, P_GOLD, step
from .solid import GOLD, GREY, IRON, TEAL, Kit

BONE = R("#3c3428", "#7c705a", "#beb092", "#ece4c8", "#ffffff")
STEEL = R("#12141c", "#282e3c", "#465064", "#6f7c94", "#a6b4c8", "#e8f0fa")
CRIMSON = R("#24060c", "#4c0c14", "#7e1620", "#b42a2c", "#e05844")


def marshal(p):
    """A dead general in a crimson greatcoat, still drilling: bicorne, epaulettes, a sabre."""
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    y = bob
    wave = {WALK1: 1, WALK2: -1, STRIKE: -2}.get(p, 0)
    # the coat's tails, flying
    f.plate([(10, 18 + y), (22, 18 + y), (26 + wave, 30), (21, 28), (17, 30 + wave / 2), (11, 28), (5 + wave, 30)], CRIMSON, round_=3, lift=-0.16)
    for x, s in ((12.5, sw), (19.5, -sw)):      # white breeches, black boots to the knee
        f.limb([(x, 20 + y), (x + s / 2, 25)], [2.5, 2.2], BONE, seam=BLACK)
        f.limb([(x + s / 2, 25), (x + s / 2, 30)], [2.2, 1.9], STEEL[:4], seam=BLACK)
        f.limb([(x + s / 2, 30.4), (x + 2.8 + s / 2, 30.6)], [1.6, 1.2], STEEL[:4])
        f.dots(P_GOLD[2], (x + s / 2, 25), (x + 1 + s / 2, 25))
    # far arm: behind his back, or thrown forward pointing
    if p == WIND:
        f.limb([(21, 13 + y), (26, 14 + y), (30, 12 + y)], [2.8, 2.2, 1.6], CRIMSON, lift=-0.06, seam=BLACK)
        f.dots(BONE[3], (30, 11 + y), (31, 11 + y), (31, 12 + y), (30, 12 + y))
    else:
        f.limb([(21, 13 + y), (25, 17 + y), (21, 20 + y)], [2.8, 2.2, 1.6], CRIMSON, lift=-0.12, seam=BLACK)
    # chest: a double row of buttons, a sash, medals
    f.vol(joints([(16, 13 + y), (16, 20 + y)], [6.2, 4.6]), CRIMSON, round_=5, seam=BLACK)
    f.plate([(13, 10 + y), (19, 10 + y), (18.5, 20 + y), (13.5, 20 + y)], STEEL[:4], round_=2)
    for k in range(4):
        f.dots(P_GOLD[3], (13, 11 + k * 3 + y), (19, 11 + k * 3 + y)).line((14, 11 + k * 3 + y), (18, 11 + k * 3 + y), P_GOLD[1])
    f.limb([(11, 12 + y), (21, 19 + y)], [0.9, 0.9], P_GOLD, round_=1)
    f.dots("#ff5060", (21, 14 + y)).dots("#50b0ff", (22, 15 + y)).dots(P_GOLD[3], (21, 15 + y), (22, 16 + y))
    f.vol(poly([(10, 19.6 + y), (22, 19.6 + y), (22, 21.6 + y), (10, 21.6 + y)]), STEEL[:4], round_=1).dots(P_GOLD[3], (15, 20 + y), (16, 20 + y), (15, 21 + y), (16, 21 + y))
    # skull, high collar, bicorne with a cockade and a black plume
    f.vol(poly([(12, 9 + y), (20, 9 + y), (21, 12 + y), (11, 12 + y)]), CRIMSON, round_=1.5, lift=0.1)
    f.ball(16.5, 6.6 + y, 3.9, 3.8, BONE, seam=BLACK)
    f.plate([(14, 8 + y), (20, 8 + y), (19, 11 + y), (15, 11 + y)], BONE, lift=-0.05)
    glow = "#ff4020" if p < WIND else "#ffe060"
    f.dots(BLACK, (14, 6 + y), (15, 6 + y), (14, 7 + y), (15, 7 + y), (18, 6 + y), (19, 6 + y), (18, 7 + y), (19, 7 + y), (17, 8 + y)).dots(glow, (15, 7 + y), (19, 7 + y))
    for x in (15, 17, 19):
        f.dots(BLACK, (x, 10 + y + (p == STRIKE)))
    f.limb(curve((19, 2 + y), (27, -1 + y), (29, 6 + y + wave)), [1.2, 1.5, 1.7, 1.8, 1.8, 1.6, 1.4, 1.1, 0.8, 0.4], STEEL[:4], lift=0.1, seam=BLACK)
    f.plate([(6, 6 + y), (9, 1.6 + y), (16, 0 + y), (23, 1.6 + y), (26, 6 + y), (21, 4.4 + y), (11, 4.4 + y)], STEEL[:4], lift=0.06, seam=BLACK)
    f.line((7, 5 + y), (11, 4 + y), P_GOLD[3]).line((11, 4 + y), (21, 4 + y), P_GOLD[2]).line((21, 4 + y), (25, 5 + y), P_GOLD[1])
    f.dots("#e03030", (16, 2 + y), (15, 2 + y)).dots("#ffffff", (16, 1 + y), (15, 1 + y))
    # epaulettes, near arm, sabre
    for x in (9.5, 22.5):
        f.ball(x, 11 + y, 3.3, 1.9, P_GOLD, lift=0.04, seam=BLACK)
        for q in (-2, 0, 2):
            f.dots(P_GOLD[2], (x + q, 13 + y)).dots(P_GOLD[1], (x + q, 14 + y))
    if p == STRIKE:
        arm, tip, mid = [(10, 14 + y), (17, 17 + y), (25, 16 + y)], (50, 17 + y), (38, 10 + y)
    elif p == WIND:
        arm, tip, mid = [(10, 14 + y), (5, 10 + y), (6, 5 + y)], (18, -4), (6, -3)
    else:
        arm, tip, mid = [(10, 14 + y), (6, 18 + y), (8, 22 + y)], (2, 4 + y), (1, 14 + y)
    f.limb(curve(arm[-1], mid, tip, 18), [1.1] * 8 + [1.0] * 6 + [0.8, 0.6, 0.4, 0.2], STEEL[2:], round_=1.2, lift=0.2, seam=BLACK)
    if p == STRIKE:
        for k, a in ((0, 220), (2, 150), (4, 90)):
            f.limb(curve((30 - k, 4 + k), (48 - k, 4 + k), (51 - k, 16), 14), [0.4, 0.8, 1, 1, 1, 0.8, 0.5], R("#ffb0a0", "#fff0e0"), round_=1) if k == 0 else [f.px(q[0], q[1], "#ff7060", a) for q in curve((28 - k, 6 + k), (46 - k, 6 + k), (49 - k, 17), 40)]
    f.limb(arm, [2.9, 2.3, 1.9], CRIMSON, lift=0.04, seam=BLACK)
    hx, hy = arm[-1]
    f.ball(hx, hy, 1.9, 1.8, BONE).dots(P_GOLD[3], (hx - 2, hy + 1), (hx - 1, hy + 2), (hx + 1, hy + 2), (hx + 2, hy + 1))
    return f


def soldier(p):
    """One of his file: a shako, a musket at the shoulder, a drummer's stiff knees."""
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    y = bob
    for x, s in ((13, sw * 1.5), (19, -sw * 1.5)):
        f.limb([(x, 21 + y), (x + s / 2, 29)], [2.8, 2.4], BONE, seam=BLACK)
        f.limb([(x + s / 2, 30), (x + 3 + s / 2, 30.4)], [2, 1.6], STEEL[:4])
    f.vol(joints([(16, 14 + y), (16, 20 + y)], [6, 5]), CRIMSON, round_=5, seam=BLACK)
    f.limb([(11, 10 + y), (21, 20 + y)], [1.3, 1.3], BONE, round_=1).limb([(21, 10 + y), (11, 20 + y)], [1.3, 1.3], BONE, round_=1)
    f.dots(P_GOLD[3], (16, 15 + y), (15, 15 + y), (16, 14 + y), (15, 14 + y))
    f.ball(16, 8 + y, 4.4, 4.2, BONE, seam=BLACK)
    f.dots(BLACK, (14, 8 + y), (15, 8 + y), (14, 9 + y), (15, 9 + y), (18, 8 + y), (19, 8 + y), (18, 9 + y), (19, 9 + y)).dots("#ff6040", (15, 9 + y), (19, 9 + y))
    f.vol(poly([(11, 6 + y), (11.5, -1 + y), (21.5, -1 + y), (22, 6 + y)]), STEEL[:4], round_=2.4, lift=0.05, seam=BLACK)
    f.line((11, 5 + y), (22, 5 + y), P_GOLD[2]).dots(P_GOLD[3], (16, 2 + y), (17, 2 + y), (16, 3 + y), (17, 3 + y))
    if p in (WIND, STRIKE):      # levelled
        f.limb([(8, 17 + y), (34 if p == STRIKE else 31, 16 + y)], [1.5, 0.9], R("#3a1c0c", "#7a4420", "#b06c38"), seam=BLACK)
        f.line((18, 15 + y), (36 if p == STRIKE else 31, 15 + y), STEEL[4])
        f.limb([(11, 13 + y), (15, 17 + y), (19, 17 + y)], [2.6, 2.1, 1.8], CRIMSON, seam=BLACK).ball(20, 17 + y, 1.7, 1.6, BONE)
        if p == STRIKE:
            f.vol(poly([(36, 15 + y), (42, 10 + y), (41, 14 + y), (50, 15 + y), (41, 17 + y), (43, 21 + y)]), R("#f07010", "#ffc040", "#fffbd0"), round_=2)
            for x, r in ((46, 2.2), (51, 1.7), (55, 1.2)):
                f.ball(x, 10 + y, r, r, R("#8c8c94", "#c4c4cc", "#f0f0f4"))
    else:
        f.limb([(8, 23 + y), (9, -1 + y)], [1.5, 0.8], R("#3a1c0c", "#7a4420", "#b06c38"), seam=BLACK)
        f.line((10, 0 + y), (9, 12 + y), STEEL[4]).line((9, -4 + y), (9, 0 + y), STEEL[5])
        f.limb([(11, 13 + y), (8, 18 + y), (9, 22 + y)], [2.6, 2.1, 1.8], CRIMSON, seam=BLACK).ball(9, 22 + y, 1.7, 1.6, BONE)
        f.limb([(21, 13 + y), (24, 18 + y), (23 + sw / 2, 22 + y)], [2.4, 2, 1.7], CRIMSON, lift=-0.1, seam=BLACK)
    return f


IVORY = R("#3e2c2c", "#7c6250", "#baa07c", "#eadcb8", "#fffdf0")
VELVET = R("#14082c", "#2a1254", "#4a2488", "#7444bc", "#a878e8")


def magistrate(p):
    """A judge of nobody's court: a mask of gold under a great white wig, robes that hold no feet,
    a gavel as big as a man."""
    f = Fig(64 if p == STRIKE else 32)
    bob, _ = step(p)
    y = bob + 3
    sway = {WALK1: 1, WALK2: -1}.get(p, 0)
    # robes trailing to nothing, gilded at the hem
    f.plate([(10, 12 + y), (22, 12 + y), (26, 24 + y), (25 + sway, 31), (22, 26 + y), (19 + sway, 32), (16, 27 + y), (13 + sway, 32), (10, 26 + y), (7 + sway, 31), (6, 24 + y)], VELVET, round_=5, seam=BLACK)
    f.plate([(13.5, 13 + y), (18.5, 13 + y), (20, 28 + y), (16, 30 + y), (12, 28 + y)], IVORY, round_=2.4)
    for k in range(4):
        f.dots(P_GOLD[2], (15, 16 + k * 3 + y), (16, 16 + k * 3 + y)).dots(P_GOLD[3], (15, 15 + k * 3 + y))
    f.line((12, 14 + y), (10, 27 + y), P_GOLD[2]).line((20, 14 + y), (22, 27 + y), P_GOLD[1])
    for x, yy in ((7, 24), (9, 20), (24, 24), (23, 20), (25, 27), (6, 27)):
        f.dots(P_GOLD[2], (x, yy + y))
    # the far hand: scales that never balance
    tilt = {WIND: 3, STRIKE: -3, WALK1: 1, WALK2: -1}.get(p, 0)
    f.limb([(21, 14 + y), (26, 15 + y), (27, 11 + y)], [2.6, 2.3, 1.6], VELVET, lift=-0.1, seam=BLACK)
    f.ball(27.5, 10 + y, 1.5, 1.4, IVORY)
    f.line((27, 4 + y), (27, 9 + y), P_GOLD[2]).line((23, 5 + y + tilt / 2), (31, 5 + y - tilt / 2), P_GOLD[3])
    for x, t in ((23, tilt / 2), (31, -tilt / 2)):
        f.line((x, 6 + y + t), (x, 9 + y + t), P_GOLD[1]).line((x - 1, 10 + y + t), (x + 1, 10 + y + t), P_GOLD[3])
    # collar, wig in long curls, the mask
    f.vol(ell(16, 13.4 + y, 5.4, 2.2), IVORY, round_=1.6, lift=0.08, seam=VELVET[0])
    for s in (-1, 1):
        for k in range(3):
            f.ball(16 + s * (5.2 + k * 0.3), 5.6 + k * 2.8 + y, 2.2, 1.7, IVORY, lift=0.14 - 0.03 * k, seam=IVORY[1])
    f.ball(16, 4 + y, 6, 4.2, IVORY, lift=0.12, seam=BLACK)
    for x in (12, 16, 20):
        f.ball(x, 2 + y, 2, 1.5, IVORY, lift=0.16, seam=IVORY[2])
    f.plate([(12.4, 5 + y), (19.6, 5 + y), (19.4, 10 + y), (16, 13 + y), (12.6, 10 + y)], P_GOLD, round_=2.4, seam=BLACK)
    f.dots(BLACK, (13, 7 + y), (14, 7 + y), (18, 7 + y), (17, 7 + y), (14, 8 + y), (17, 8 + y))
    f.dots("#c890ff" if p < WIND else "#ffffff", (14, 7 + y), (18, 7 + y))
    f.dots(P_GOLD[0], (16, 8 + y), (14, 10 + y), (15, 11 + y), (16, 11 + y), (17, 10 + y)) if p != STRIKE else f.dots(BLACK, (15, 10 + y), (16, 10 + y), (15, 11 + y), (16, 11 + y))
    # the gavel
    if p == STRIKE:
        arm, head = [(11, 14 + y), (17, 17 + y), (24, 19 + y)], (40, 24)
    elif p == WIND:
        arm, head = [(11, 14 + y), (5, 12 + y), (4, 8 + y)], (6, 3)
    else:
        arm, head = [(11, 14 + y), (6, 17 + y), (7, 20 + y)], (4.5, 25 + y)
    f.limb([arm[-1], head], [1, 1], R("#2c1408", "#6a3414", "#a86028"), round_=1, seam=BLACK)
    hx, hy = head
    a, b = ((hx, hy - 5), (hx, hy + 5)) if p == STRIKE else ((hx - 4, hy), (hx + 4, hy))
    f.vol(capsule(a, b, 2.9, 2.9), R("#2c1408", "#5c2c10", "#944e1e", "#cc803c"), round_=3, seam=BLACK)
    for q in (a, b):
        f.ball(q[0], q[1], 3.6 if p != STRIKE else 3.8, 3.6 if p != STRIKE else 1.6, P_GOLD) if p == STRIKE else f.vol(poly([(q[0] - 1.2, q[1] - 3.6), (q[0] + 1.2, q[1] - 3.6), (q[0] + 1.2, q[1] + 3.6), (q[0] - 1.2, q[1] + 3.6)]), P_GOLD, round_=1.4)
    if p == STRIKE:
        for k in range(9):
            t = math.pi * (k / 8 * 1.2 - 0.1)
            f.line((40 + math.cos(t) * 8, 28 - math.sin(t) * 8), (40 + math.cos(t) * 12, 28 - math.sin(t) * 11), "#ffe890" if k % 2 else "#c890ff")
    f.limb(arm, [3.2, 2.9, 2], VELVET, lift=0.06, seam=BLACK)
    f.ball(arm[-1][0] + 0.5, arm[-1][1] + 0.5, 1.8, 1.7, IVORY)
    return f


WHITE = R("#5a5470", "#948eae", "#c8c4da", "#f0eefa", "#ffffff")
NIGHT = R("#05040c", "#100c22", "#1e183c", "#342a60", "#584a90")


def halved(f, pix, round_, lift=0.0, at=16, seam=None):
    """A solid half white and half night, split down `at`."""
    f.vol({q for q in pix if q[0] < at}, WHITE, round_, lift, seam=seam)
    f.vol({q for q in pix if q[0] >= at}, NIGHT, round_, lift + 0.12, seam=seam)


def prophet(p):
    """Two faiths in one robe: half of him white, half night, a sun over one hand and a black moon
    over the other, a broken halo."""
    f = Fig()
    bob, sw = step(p)
    y = bob
    up = {WIND: -5, STRIKE: -1, WALK1: -1, WALK2: 1}.get(p, 0)
    # the halo, its pieces adrift
    turn = {STAND: 0, WALK1: 0.15, WALK2: 0.3, WIND: 0.45, STRIKE: 0.6}[p]
    for k in range(40):
        a = k * 2 * math.pi / 40
        if k % 10 < 7:
            x, yy = 16 + math.cos(a + turn) * 8.8, 8 + y + math.sin(a + turn) * 8.2
            f.dots("#ffe890" if x < 16 else "#9a70ff", (x, yy))
    # robe
    halved(f, poly([(12, 12 + y), (20, 12 + y), (24, 24 + y), (26, 31.9), (6, 31.9), (8, 24 + y)]), 5, seam=BLACK)
    for k, (x0, x1) in enumerate(((11, 9), (14, 13), (18, 19), (21, 23))):
        f.line((x0, 18 + y), (x1, 31), WHITE[1] if x0 < 16 else NIGHT[4])
    f.line((6, 31), (15, 31), P_GOLD[2]).line((16, 31), (25, 31), "#7a50e0")
    f.plate([(14, 14 + y), (18, 14 + y), (18.5, 30), (13.5, 30)], R("#6a1424", "#a82c3c", "#e06058"), round_=1.6)
    for yy in (17, 21, 25):
        f.dots(P_GOLD[3], (15, yy + y), (16, yy + y), (15, yy + 1 + y), (16, yy + 1 + y), (14, yy + y), (17, yy + y), (15, yy - 1 + y), (16, yy - 1 + y))
    # arms held out, sleeves hanging
    for s, ramp in ((-1, WHITE), (1, NIGHT)):
        hx, hy = 16 + s * 10.5, 17 + y + up
        f.limb([(16 + s * 4, 14 + y), (16 + s * 8, 17 + y + up / 2), (hx, hy)], [2.8, 2.6, 2.2], ramp, lift=0.04 if s < 0 else 0.14, seam=BLACK)
        f.plate([(hx - 2.2, hy), (hx + 2.2, hy), (hx + s * 1.5, hy + 6), (hx - s * 2.5, hy + 4)], ramp, round_=2, lift=-0.05)
        f.ball(hx, hy - 1.2, 1.5, 1.3, R("#8a7c8c", "#d0c4cc", "#f8f0f0"))
        big = 3.4 if p in (WIND, STRIKE) else 2.7
        ox, oy = hx, hy - 6.2
        if s < 0:
            f.ball(ox, oy, big, big, R("#f08818", "#ffc040", "#fff0a0", "#ffffff"), lift=0.1)
            for k in range(8):
                a = k * math.pi / 4 + p * 0.3
                f.dots("#ffd860", (ox + math.cos(a) * (big + 1.6), oy + math.sin(a) * (big + 1.6)))
        else:
            f.ball(ox, oy, big, big, NIGHT[:4])
            f.vol(ell(ox, oy, big, big) - ell(ox - 1.4, oy - 0.8, big, big), R("#8a58f0", "#c8a0ff"), round_=1)
            for k in range(4):
                a = k * math.pi / 2 + p * 0.4
                f.dots("#9a70ff", (ox + math.cos(a) * (big + 1.6), oy + math.sin(a) * (big + 1.6)))
    # hood, and no face in it
    halved(f, poly([(16, 0 + y), (20, 2 + y), (22.4, 8 + y), (21, 14 + y), (11, 14 + y), (9.6, 8 + y), (12, 2 + y)]), 4, 0.06, seam=BLACK)
    f.vol(ell(16, 8.6 + y, 3.8, 4.2), NIGHT[:2])
    eye = ("#ffe070", "#b080ff") if p < WIND else ("#ffffff", "#ffffff")
    f.dots(eye[0], (13, 8 + y), (14, 8 + y), (14, 9 + y)).dots(eye[1], (18, 8 + y), (17, 8 + y), (17, 9 + y))
    f.dots(P_GOLD[3], (16, 2 + y), (15, 3 + y), (16, 3 + y), (15, 2 + y), (15, 4 + y), (16, 4 + y), (14, 3 + y), (17, 3 + y))
    if p == STRIKE:
        for k in range(14):
            a = k * 2 * math.pi / 14
            f.line((16 + math.cos(a) * 11, 13 + y + math.sin(a) * 10), (16 + math.cos(a) * 15, 13 + y + math.sin(a) * 14), "#fff0b0" if math.cos(a) < 0 else "#a880ff", 200)
    return f


def orb(light):
    def draw(p):
        f = Fig()
        r = 8.5 + {WALK1: 0.6, WALK2: -0.3, WIND: 1.4, STRIKE: 2}.get(p, 0)
        if light:
            for k in range(12):
                a = k * math.pi / 6 + p * 0.13
                f.vol(capsule((16 + math.cos(a) * r, 16 + math.sin(a) * r), (16 + math.cos(a) * (r + (5 if k % 2 else 3)), 16 + math.sin(a) * (r + (5 if k % 2 else 3))), 1.5, 0.3), R("#e88010", "#ffc848"), round_=1)
            f.ball(16, 16, r, r, R("#d86808", "#f8a020", "#ffd454", "#fff4b0", "#ffffff"), lift=0.1)
            for a in range(5):
                t = a * 1.26 + p * 0.5
                f.line((16 + math.cos(t) * 2, 16 + math.sin(t) * 2), (16 + math.cos(t + 0.5) * r * 0.75, 16 + math.sin(t + 0.5) * r * 0.75), "#ffb830")
            f.dots("#7a3000", (13, 14), (14, 14), (18, 14), (19, 14), (13, 15), (19, 15), (14, 19), (15, 20), (16, 20), (17, 20), (18, 19))
        else:
            for k in range(26):
                a = k * 2 * math.pi / 26 + p * 0.22
                q = r + 3 + 1.4 * math.sin(k * 1.7)
                f.dots("#8a58f0" if k % 3 else "#e0c8ff", (16 + math.cos(a) * q, 16 + math.sin(a) * q * 0.9))
            f.ball(16, 16, r, r, NIGHT, lift=-0.06)
            f.vol(ell(16, 16, r, r) - ell(13, 14.4, r, r), R("#5028b0", "#9468ff", "#e0ccff"), round_=1.6)
            f.dots("#c8a0ff", (12, 14), (13, 14), (13, 15), (18, 14), (17, 14), (17, 15), (14, 19), (15, 19), (16, 19))
        return f
    return draw


SPRITES = {
    "R2 Iron Marshal": ("guard", marshal), "R2 Marshal's Soldier": ("guard", soldier), "R2 Gilded Magistrate": ("guard", magistrate),
    "R2 Magistrate's Double": ("guard", magistrate), "R2 Pale Prophet": ("guard", prophet), "R2 Orb of Dawn": ("guard", orb(True)), "R2 Orb of Dusk": ("guard", orb(False)),
}

# ------------------------------------------------------------------------------------------------
# the waystone: 32 by 32, its frames

W_STONE = R("#15182a", "#2a3050", "#465080", "#6a78ac", "#98a8d4", "#d0dcf8")


def waystone(i, sealed):
    """A pointed stone in a split ring that turns round it; sealed, bound in chain, its light red."""
    f = Fig()
    lit = R("#5a1010", "#a02418", "#f05028", "#ffb070") if sealed else R("#0c5870", "#18a0b8", "#58ecf0", "#e8ffff")
    t = i / 4
    pulse = 0.5 + 0.5 * math.sin(2 * math.pi * t)
    # the ring's far half
    for k in range(48):
        a = math.pi + math.pi * k / 48
        if (k + i * 3) % 12 < 8:
            f.dots(P_GOLD[1], (16 + math.cos(a) * 12.5, 14 + math.sin(a) * 3.4))
    f.vol(ell(16, 28.4, 12.5, 3.4), W_STONE, round_=2, lift=-0.1, seam=BLACK)
    f.vol(ell(16, 26.6, 9.6, 2.7), W_STONE, round_=2, lift=0.06, seam=W_STONE[0])
    for k in range(12):
        a = k * math.pi / 6 + 0.2
        if math.sin(a) > -0.2:
            f.dots(lit[2 if (k + i) % 3 else 3], (16 + math.cos(a) * 10.8, 28.4 + math.sin(a) * 2.6))
    f.vol(poly([(11.6, 26), (12.4, 8), (16, 1.2), (19.6, 8), (20.4, 26)]), W_STONE, round_=3.2, seam=BLACK)
    f.line((16, 2), (16, 25), W_STONE[2])
    f.vol(poly([(11.6, 22.4), (20.4, 22.4), (20.4, 24.4), (11.6, 24.4)]), P_GOLD, round_=1).vol(poly([(12.2, 9), (19.8, 9), (19.8, 10.6), (12.2, 10.6)]), P_GOLD, round_=1)
    sign = [(15, 12), (16, 12), (14, 13), (17, 13), (14, 14), (17, 14), (15, 15), (16, 15), (15, 16), (16, 16), (13, 17), (15, 17), (16, 17), (18, 17), (14, 18), (17, 18), (15, 19), (16, 19), (15, 20), (16, 20)]
    for k, q in enumerate(sign):
        f.dots(lit[3] if (k // 4 + i) % 4 == 0 and not sealed else lit[2 if pulse > 0.3 else 1], q)
    f.glow(16, 15, 9, lit[2], int(50 + 60 * pulse))
    f.dots(lit[3], (16, 4), (16, 5), (15, 6), (16, 6)).dots(lit[2], (16, 3), (15, 7), (16, 7))
    for k in range(48):          # its near half
        a = math.pi * k / 48
        if (k + i * 3) % 12 < 8:
            x, y = 16 + math.cos(a) * 12.5, 14 + math.sin(a) * 3.4
            f.dots(P_GOLD[3], (x, y)).dots(P_GOLD[2], (x, y + 1))
            if (k + i * 3) % 12 == 3:
                f.dots(lit[3], (x, y - 1), (x, y))
    if sealed:
        for a, b in (((8, 25), (22, 7)), ((24, 25), (10, 7)), ((9, 18), (23, 18))):
            n = 11
            for k in range(n):
                x, y = a[0] + (b[0] - a[0]) * k / (n - 1), a[1] + (b[1] - a[1]) * k / (n - 1)
                f.dots(STEEL[4 if k % 2 else 2], (x, y), (x + (k % 2), y)).dots(STEEL[0], (x, y + 1))
        f.vol(poly([(13, 15), (19, 15), (19, 20.6), (13, 20.6)]), STEEL, round_=1.8, seam=BLACK).dots(lit[2], (15, 17), (16, 17), (15, 18), (16, 18), (16, 19)).dots(lit[3], (16, 17))
    else:
        for k in range(5):
            x, y = (4, 9, 24, 28, 20)[k], (20 - (i * 3 + k * 5) % 18)
            f.dots(lit[3 if k % 2 else 2], (x, y))
    return f


# ------------------------------------------------------------------------------------------------

def pylon():
    """A broken column of the road the waystones made, a splinter of their light still over it."""
    k = Kit()
    stone, gold, gem, moss = k.mat("stone", GREY), k.mat("glow", GOLD[1:4]), k.mat("glow", TEAL), k.mat("rock", GREY[:3])
    k.box(-0.42, -0.42, 0, 0.42, 0.42, 0.22, stone)
    k.turned(0, 0, [(0.34, 0.22), (0.27, 0.35), (0.25, 0.95), (0.3, 1.02), (0.3, 1.14), (0.25, 1.2), (0.22, 1.6, 0.03, 0), (0.1, 1.75, 0.06, 0)], [gold, stone, gold, gold, gold, stone, moss], 8)
    k.turned(0.03, 0, [(0, 1.95), (0.17, 2.22), (0, 2.65)], gem, 4, "Glow")
    for a in range(3):
        t = a * 2.1 + 0.5
        k.turned(0.03 + math.cos(t) * 0.34, math.sin(t) * 0.34, [(0, 2.05 + a * 0.1), (0.06, 2.15 + a * 0.1), (0, 2.28 + a * 0.1)], gem, 4, "Glow")
    return k, k.img


MODELS = {"R2 Waystone Pylon": (pylon, (0, 0, 0, 0), 0.3, fx("0x58ECF0", "0x1C9088", 5, 4, 0.7, 2.0, 0.8, 0.2, 0.7))}

FLOORS = {
    "R2 Waystone Circle": (magic(C("#58ecf0"), C("#123a5c"), 4.2, 6.0, 18, 8, 0), 2),
    "R2 Sealed Circle": (magic(C("#f05028"), C("#3a0c14"), 4.2, 6.0, 18, 8, 0), 2),
}
