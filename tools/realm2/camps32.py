"""The camps' bosses at 32 by 32 (tools/build_realm2.py): the Haunted Piano and the drowned captain who
plays it, the Pack Alpha, the Slumbering Dragon and its hoard, the False Sword in its stone, the
Beast Merchant, the Infernal Ironsmith at his anvil, the Critter Brood and her Goliath, and the Rebel
Commander. Each is a function of its pose (big.py), so it walks, winds up and strikes."""
import math

from .big import STAND, WALK1, WALK2, WIND, STRIKE, C, R, Fig, capsule, curve, ell, joints, poly

BLACK = "#0a0810"


def step(p):
    """A walk's bob and stride: (how far the body lifts, how far the legs swing)."""
    return {WALK1: (-1, 2), WALK2: (0, -2)}.get(p, (0, 0))


# ------------------------------------------------------------------------------------------------
# the Pirate's Tavern

P_WOOD = R("#1a0c10", "#34161a", "#55261f", "#7c3e28", "#a65c34", "#cf8848")
P_GOLD = R("#5a3408", "#a06a14", "#dca62c", "#ffe27a")
P_KEY = R("#8a7c6a", "#c8bca0", "#f0e8d0", "#ffffff")
P_GHOST = R("#0e4a50", "#1c7c7c", "#38b8a8", "#78ecd0", "#d0fff0")
P_COAT = R("#16283c", "#244460", "#386a86", "#5c9cb0")


def piano(p):
    f = Fig()
    play = {WALK1: -1, WALK2: 1, WIND: -3, STRIKE: 1}.get(p, 0)
    up = -1 if p in (WALK2, WIND) else 0
    # the captain, behind it: hat, beard, coat and two long arms to the keys
    g = Fig()
    g.vol(poly([(9, 9), (23, 9), (25, 18), (7, 18)]), P_COAT, round_=3)
    g.ball(16, 9 + up, 4.8, 4.6, P_GHOST)
    g.plate([(11.5, 9 + up), (20.5, 9 + up), (18.5, 15 + up), (16, 17 + up), (13.5, 15 + up)], P_GHOST, lift=0.14)
    g.plate([(6, 5 + up), (10, 3 + up), (13, 0.6 + up), (19, 0.6 + up), (22, 3 + up), (26, 5 + up), (20, 5.9 + up), (12, 5.9 + up)], R("#101420", "#1e2638", "#34405c", "#54688c"), seam="#0a1014")
    g.dots("#ffe27a", (15, 4 + up), (16, 4 + up), (17, 4 + up)).dots("#f0f8e8", (15, 3 + up), (17, 3 + up), (16, 2 + up))
    eye = "#ffffff" if p != STRIKE else "#ffef70"
    g.dots("#062a30", (13, 8 + up), (14, 8 + up), (18, 8 + up), (19, 8 + up), (13, 9 + up), (14, 9 + up), (18, 9 + up), (19, 9 + up), (16, 10 + up)).dots(eye, (14, 9 + up), (18, 9 + up))
    g.dots(P_GHOST[4], (13, 7 + up), (14, 7 + up), (18, 7 + up), (12, 8 + up), (16, 8 + up)).dots(P_GHOST[1], (14, 12 + up), (18, 12 + up), (16, 12 + up))
    if p == STRIKE:
        g.dots("#062a30", (15, 11 + up), (16, 11 + up), (17, 11 + up), (15, 12 + up), (16, 12 + up), (17, 12 + up))
    f.over(g)
    # the piano: a carved top with a scroll each side, its lamps, and a mouthful of keys
    f.plate([(3, 14), (29, 14), (30, 16), (30, 22), (2, 22), (2, 16)], P_WOOD, round_=2.2, seam=BLACK)
    f.vol(poly([(1, 12.6), (31, 12.6), (31, 15), (1, 15)]), P_WOOD, round_=1.2, lift=0.22)
    f.dots(P_GOLD[2], (4, 17), (27, 17), (5, 18), (26, 18), (4, 19), (27, 19)).dots(P_GOLD[3], (5, 17), (26, 17))
    # grille lit from inside, like eyes
    hot = "#b8ffe8" if p in (WIND, STRIKE) else "#48c8a0"
    for x in (9, 10, 11, 20, 21, 22):
        f.dots("#0c2a2a", (x, 17), (x, 18), (x, 19))
    f.dots(hot, (10, 17), (10, 18), (21, 17), (21, 18), (11, 18), (20, 18))
    f.dots(P_GOLD[2], (15, 17), (16, 17), (14, 18), (17, 18), (15, 19), (16, 19)).dots("#e03c3c", (15, 18), (16, 18))
    # the keyboard, its keys rippling
    f.vol(poly([(0, 21), (32, 21), (32, 26), (0, 26)]), P_WOOD, round_=1, lift=-0.05)
    for x in range(1, 31):
        wave = (x + play * 2) % 7 == 0 or (p == STRIKE and x % 4 == 1)
        top = 23 if wave else 22
        f.px(x, 21, BLACK)
        for y in range(top, 25):
            f.px(x, y, P_KEY[3 if y == top else 2] if x % 3 else P_KEY[1])
    for x in (2, 5, 8, 12, 15, 18, 21, 25, 28):
        f.dots("#181018", (x, 22), (x, 23)).px(x + 0, 21, "#3a2c38")
    f.vol(poly([(0, 25), (32, 25), (32, 27), (0, 27)]), P_WOOD, round_=1, lift=0.15)
    # legs like a beast's, gold-shod, and the pedals
    for x in (2, 26):
        f.limb([(x + 2, 27), (x + 2, 31)], [2, 1.5], P_WOOD)
        f.dots(P_GOLD[2], (x + 1, 31), (x + 2, 31), (x + 3, 31))
    f.vol(poly([(11, 27), (21, 27), (20, 30), (12, 30)]), P_WOOD, round_=1.5, lift=-0.15)
    f.dots(P_GOLD[3], (14, 30), (18, 30)).dots(P_GOLD[2], (14, 31), (18, 31), (16, 30))
    # candles on the lid
    for x, k in ((3, 0), (28, 1)):
        f.dots("#e8e0c8", (x, 11), (x, 10)).dots("#b0a488", (x, 12))
        f.dots("#ffb040", (x, 9)).dots("#fff6c0", (x, 8 - ((p + k) % 2)))
        f.glow(x, 12, 5, "#ffb040", 90)
    # the hands over the keys
    for side, x in ((-1, 8), (1, 24)):
        lift = -4 if p == WIND else (1 if p == STRIKE else (play * side if p in (WALK1, WALK2) else 0))
        hx = x - side * (2 if p == STRIKE else 0)
        f.limb([(16 + side * 6, 12), (x + side * 2, 15 + lift / 2), (hx, 20 + lift)], [2.2, 1.8, 1.6], P_COAT, seam="#0a1420")
        f.dots(P_GOLD[2], (hx - 1, 18 + lift), (hx, 18 + lift), (hx + 1, 18 + lift))
        f.ball(hx + 0.5, 20.5 + lift, 2, 1.7, P_GHOST, lift=0.2)
        f.dots(P_GHOST[3], (hx - 1, 22 + lift), (hx + 1, 22 + lift))
    return f


# ------------------------------------------------------------------------------------------------
# the Werewolf Pack


def curve_slash(k):
    """One claw's mark on the air, the three side by side."""
    return joints(curve((25 + k * 4, 3 + k), (38 + k * 4, 11 + k), (31 + k * 5, 30 - k), 14), [0.4, 0.6, 0.8, 1, 1.1, 1.2, 1.2, 1.2, 1.1, 1, 0.8, 0.6, 0.4, 0.3])

W_FUR = R("#14151f", "#262a3c", "#3e465e", "#606c88", "#8c9ab4", "#c4d0e2")
W_MANE = R("#4a5268", "#7c88a2", "#b4c0d4", "#e8f0fa", "#ffffff")
W_CLAW = R("#8a8070", "#d8d0b8", "#ffffff")
W_RAG = R("#24101a", "#48202a", "#74343a", "#a05048")


def alpha(p):
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    crouch = 2 if p == WIND else 0
    lean = 2 if p == STRIKE else (-1 if p == WIND else 0)
    y = bob + crouch
    # tail
    f.limb(curve((8, 23 + y), (2, 24 + y), (1, 16 + y)), [1.2, 1.8, 2.3, 2.5, 2.5, 2.4, 2.1, 1.7, 1.2, 0.7], W_FUR)
    f.dots(W_MANE[3], (0, 16 + y), (1, 15 + y), (1, 16 + y))
    # legs: the far one, then the near, bent back at the hock
    f.limb([(19, 21 + y), (22 - sw, 25 + y / 2), (19 - sw, 28), (21 - sw, 30.5)], [3, 2.2, 1.4, 1.5], W_FUR, lift=-0.15)
    f.limb([(12, 21 + y), (9 + sw, 25 + y / 2), (12 + sw, 28), (10 + sw, 30.5)], [3.6, 2.6, 1.6, 1.6], W_FUR, seam=W_FUR[0])
    for x in (20 - sw, 10 + sw):
        f.limb([(x, 30.6), (x + 3, 30.8)], [1.3, 1.1], W_FUR)
        f.dots(W_CLAW[2], (x + 3, 31), (x + 1, 31))
    # the far arm
    if p == STRIKE:
        far = [(20, 13 + y), (25, 11 + y), (29, 13 + y)]
    elif p == WIND:
        far = [(20, 13 + y), (25, 10 + y), (26, 5 + y)]
    else:
        far = [(20, 13 + y), (25, 17 + y), (25 + sw / 2, 22 + y)]
    f.limb(far, [2.8, 2.2, 1.8], W_FUR, lift=-0.15)
    # trunk: a barrel of a chest, a narrow waist, the rags of someone's trousers
    f.vol(joints([(15 + lean, 13 + y), (14, 21 + y)], [6.8, 4.2]), W_FUR, round_=5, seam=W_FUR[0])
    f.vol(ell(17 + lean, 15 + y, 3.6, 4.4), W_FUR, round_=3, lift=0.2)
    f.plate([(9, 20 + y), (19, 20 + y), (21, 25 + y), (18, 24 + y), (16, 26 + y), (13, 24 + y), (10, 27 + y), (8, 24 + y)], W_RAG, round_=2)
    f.dots("#e8c840", (14, 20 + y), (15, 20 + y))
    # the mane, shaggy over the shoulders
    for k in range(9):
        a = math.radians(200 - k * 27)
        x0, y0 = 15 + lean + math.cos(a) * 3.5, 9 + y - math.sin(a) * 1.5
        x1, y1 = 15 + lean + math.cos(a) * (9.5 if k % 2 else 8), 12 + y - math.sin(a) * (6 if k % 2 else 5) + 2.5
        f.vol(capsule((x0, y0), (x1, y1), 2.7, 0.6), W_MANE, round_=2.2, lift=-0.1 + 0.05 * (k % 2), seam=W_FUR[2])
    # head: ears back, a long muzzle, teeth
    hx, hy = 18 + lean, 7 + y
    f.plate([(hx - 5, hy - 2), (hx - 7, hy - 7), (hx - 1, hy - 4)], W_FUR)
    f.plate([(hx - 1, hy - 3), (hx, hy - 7.5), (hx + 3, hy - 3)], W_FUR)
    f.dots("#8a5060", (int(hx - 5), int(hy - 4)), (int(hx), int(hy - 5)))
    f.ball(hx - 0.5, hy, 5, 4.3, W_FUR, lift=0.06, seam=W_FUR[0])
    jaw = 3 if p == STRIKE else (1 if p == WIND else 0)
    f.limb([(hx + 1, hy + 2 + jaw), (hx + 6, hy + 3 + jaw)], [1.6, 1], W_FUR, lift=-0.1)
    if jaw:
        for i in range(2, 7):
            for j in range(1, jaw + 2):
                f.px(hx + i, hy + 1 + j, "#6a1020")
        f.dots("#e05060", (hx + 4, hy + 1 + jaw), (hx + 5, hy + 1 + jaw))
    f.limb([(hx + 1, hy + 0.8), (hx + 7, hy + 0.8)], [2.2, 1.5], W_FUR, lift=0.16)
    f.dots(BLACK, (hx + 8, hy), (hx + 8, hy + 1), (hx + 7, hy))
    f.dots("#ffffff", (hx + 3, hy + 2 + (jaw > 0)), (hx + 5, hy + 2 + (jaw > 0)), (hx + 7, hy + 2 + (jaw > 0)))
    if jaw:
        f.dots("#ffffff", (hx + 4, hy + 2 + jaw), (hx + 6, hy + 2 + jaw))
    f.dots("#ffd830", (hx + 1, hy - 1), (hx + 2, hy - 1)).dots("#ffffff" if p >= WIND else "#fff6a0", (hx + 2, hy - 1)).dots(BLACK, (hx, hy - 2), (hx + 1, hy - 2), (hx + 2, hy - 2), (hx + 3, hy - 1))
    f.dots("#c07080", (hx - 2, hy), (hx - 2, hy + 1), (hx - 1, hy + 2))      # an old scar
    # the near arm and its claws
    if p == STRIKE:
        near, hand = [(9 + lean, 13 + y), (16, 19 + y), (24, 19 + y)], (26, 19 + y)
    elif p == WIND:
        near, hand = [(9 + lean, 13 + y), (4, 9 + y), (5, 4 + y)], (5, 2 + y)
    else:
        near, hand = [(9, 13 + y), (5, 18 + y), (7 - sw / 2, 23 + y)], (7 - sw / 2, 25 + y)
    f.limb(near, [3.4, 2.8, 2.3], W_FUR, seam=W_FUR[0])
    hx, hy = hand
    if p == STRIKE:
        f.ball(hx, hy, 2.6, 2.4, W_FUR)
        for k in (-2, 0, 2):
            f.line((hx + 2, hy + k), (hx + 4, hy + k + 1), W_CLAW[2])
        for k, a in ((0, 255), (1, 200), (2, 120)):       # the rake of the claws
            f.vol(curve_slash(k), R('#7fa8d0', '#d8ecff', '#ffffff'), round_=1)
    else:
        f.ball(hx, hy, 2.3, 2.2, W_FUR)
        d = -1 if p == WIND else 1
        for k in (-2, 0, 2):
            f.line((hx + k, hy + 2 * d), (hx + k, hy + 4 * d), W_CLAW[2 if k else 1])
    return f


# ------------------------------------------------------------------------------------------------
# the Slumbering Dragon

D_GOLD = R("#3a1804", "#6e3408", "#a85c10", "#d88c1c", "#f8c03c", "#ffe888", "#fffbd8")
D_BELLY = R("#7a3a14", "#b4682c", "#e8a858", "#ffdca0")
D_WING = R("#4a0c14", "#7c1a1c", "#b43424", "#e05c30")
I_FIRE = R("#8c1c04", "#dc4808", "#ff8c18", "#ffcc48", "#fff8c8")
D_HORN = R("#3c2c28", "#78645a", "#b8a898", "#f4ecdc")


def dragon(p):
    f = Fig(64 if p == STRIKE else 32)
    awake = p != STAND
    bob, sw = step(p)
    # tail, curled round in front when it sleeps
    if not awake:
        f.limb(curve((7, 22), (-1, 30), (14, 30)) + curve((14, 30), (22, 31), (25, 28.5)), [3.4, 3.4, 3.3, 3.2, 3.1, 3, 2.9, 2.8, 2.7, 2.6, 2.5, 2.4, 2.3, 2.1, 1.9, 1.7, 1.5, 1.2, 0.9, 0.5], D_GOLD, lift=-0.04)
    else:
        f.limb(curve((8, 23), (-1, 29), (2, 16 - sw)), [3.2, 3, 2.7, 2.4, 2.1, 1.8, 1.5, 1.2, 0.9, 0.5], D_GOLD, lift=-0.06)
        f.plate([(0, 17 - sw), (2, 12 - sw), (5, 16 - sw)], D_WING)
    # the far wing
    if awake:
        top = {WIND: 0, STRIKE: 5}.get(p, 2 + bob)
        f.plate([(14, 16), (14, max(0, top - 1)), (5, top + 1), (8, 6 + top / 2), (5, 11), (9, 13)], D_WING, round_=1.5, lift=-0.22)
        f.line((14, max(0, top - 1)), (5, top + 1), D_GOLD[1]).line((14, max(0, top)), (8, 7 + top / 2), D_GOLD[1])
    # the body, heavy in the haunch
    by = 0 if awake else 2
    f.vol(joints([(9, 21 + by), (19, 20 + by)], [7, 5.4]), D_GOLD, round_=6, seam=D_GOLD[0])
    for k, (x, y) in enumerate([(5, 18), (8, 17), (11, 17), (14, 18), (6, 21), (9, 20), (12, 21), (15, 21), (8, 24), (11, 24)]):
        f.dots(D_GOLD[5 if y < 20 else 4], (x, y + by)).dots(D_GOLD[1], (x + 1, y + by + 1))
    # spines down its back
    for x, y in ((4, 14), (7, 12.5), (10, 12.5)) if awake else ((3, 16.5), (6, 14.5), (9.5, 14.5), (13, 15)):
        f.plate([(x, y + 4 + by / 2), (x + 0.5, y - 1), (x + 3.5, y + 4 + by / 2)], D_WING, round_=1.2)
    if awake:
        # legs planted
        f.limb([(8, 23), (6 + sw / 2, 27), (8 + sw / 2, 30.4)], [4, 2.6, 1.9], D_GOLD, seam=D_GOLD[0])
        f.limb([(20, 22), (21 - sw / 2, 27), (20 - sw / 2, 30.4)], [3, 2.2, 1.8], D_GOLD, seam=D_GOLD[0])
        for x in (8 + sw / 2, 20 - sw / 2):
            f.limb([(x, 30.5), (x + 4, 30.8)], [1.5, 1], D_GOLD)
            f.dots("#fffbe8", (x + 4, 31), (x + 2, 31))
        # neck and head: reared back, then out over you
        if p == STRIKE:
            neck, head = curve((18, 18), (17, 9), (21, 9)), (22, 9)
        elif p == WIND:
            neck, head = curve((18, 18), (21, 12), (17, 8)), (18, 8)
        else:
            neck, head = curve((18, 18), (23, 14), (19, 8 + bob)), (20, 8 + bob)
        f.limb(neck, [4.4, 4.2, 4, 3.7, 3.5, 3.3, 3.1, 3, 2.9, 2.9], D_GOLD, seam=D_GOLD[0])
        for k in range(1, 9, 2):
            x, y = neck[k]
            f.dots(D_BELLY[3], (x + 2, y), (x + 1, y + 1)).dots(D_BELLY[1], (x + 2, y + 1))
    else:
        # head down on its forepaws, the near one under its chin
        f.limb([(17, 24), (22, 28)], [3, 2], D_GOLD, seam=D_GOLD[0])
        head = (22, 22)
        f.limb([(13, 18), (18, 18), (21, 21)], [4.6, 4, 3.4], D_GOLD, seam=D_GOLD[0])
        f.limb([(24, 29), (28, 29.6)], [1.8, 1.3], D_GOLD)
        f.dots("#fffbe8", (28, 31), (30, 30), (26, 31))
    hx, hy = head
    # horns swept back
    f.limb(curve((hx - 2, hy - 3), (hx - 6, hy - 6), (hx - 9, hy - 4)), [1.7, 1.6, 1.5, 1.4, 1.2, 1.1, 1, 0.8, 0.6, 0.4], D_HORN)
    f.limb(curve((hx, hy - 3), (hx - 3, hy - 8), (hx - 7, hy - 8)), [1.5, 1.4, 1.3, 1.2, 1.1, 1, 0.9, 0.7, 0.6, 0.4], D_HORN, lift=0.1)
    mouth = {STRIKE: 4, WIND: 1}.get(p, 0)
    f.limb([(hx, hy + 2 + mouth * 0.6), (hx + 6, hy + 2.6 + mouth)], [1.9, 1.2], D_GOLD, lift=-0.14)
    if mouth > 1:
        for i in range(2, 8):
            for j in range(0, mouth + 1):
                f.px(hx + i, hy + 1 + j, "#fff6c0" if j == 2 else "#ff9020" if i > 3 else "#c03010")
    if p == STRIKE:      # its breath
        for k, (a, b, ra, rb, ramp) in enumerate([(9, 40, 1.5, 7.5, I_FIRE[:3]), (9, 37, 1.1, 5, I_FIRE[1:4]), (8, 33, 0.8, 2.6, I_FIRE[3:])]):
            f.vol(capsule((hx + a, hy + 3), (hx + b - 4, hy + 9), ra, rb), ramp, round_=3)
        for x, y in ((41, 8), (47, 12), (52, 10), (55, 19), (50, 26), (44, 24), (56, 14), (38, 10)):
            f.dots(I_FIRE[3], (x, y)).px(x + 1, y, I_FIRE[2])
    f.ball(hx, hy, 4.2, 3.6, D_GOLD, lift=0.1, seam=D_GOLD[0])
    f.limb([(hx + 2, hy + 0.4), (hx + 7, hy + 0.9)], [2.5, 1.8], D_GOLD, lift=0.16)
    f.dots(D_GOLD[0], (hx + 7, hy), (hx + 5, hy + 2), (hx + 7, hy + 2))
    f.dots("#ffffff", (hx + 4, hy + 3), (hx + 6, hy + 3), (hx + 8, hy + 2))
    f.dots(D_GOLD[6], (hx, hy - 3), (hx + 1, hy - 3), (hx + 2, hy - 2))
    if awake:
        f.dots(BLACK, (hx + 1, hy - 1), (hx + 2, hy - 1), (hx + 3, hy - 1)).dots("#ff3818", (hx + 2, hy)).dots("#fff0a0", (hx + 3, hy))
    else:
        f.dots(D_GOLD[0], (hx + 1, hy), (hx + 2, hy + 1), (hx + 3, hy))
        f.dots("#e8e8f0", (hx + 9, hy - 1)).px(hx + 9, hy - 3, "#c8c8d8", 150)
    # the near wing: folded over it like a blanket, or spread
    if awake:
        top = {WIND: 0, STRIKE: 7}.get(p, 3 + bob)
        pts = [(13, 18), (10, top + 2), (1, top + 5), (4, 11), (0, 15), (5, 15), (4, 21), (10, 19)]
        f.plate(pts, D_WING, round_=1.8, lift=0.06, seam="#2a0608")
        for q in ((1, top + 5), (1, 15), (5, 20), (10, 18)):
            f.line((10, top + 3), q, D_GOLD[3])
        f.limb([(13, 17), (10, top + 3)], [1.5, 1], D_GOLD, lift=0.1)
        f.dots("#fffbe8", (10, top + 1))
    else:
        f.plate([(15, 17), (9, 14.5), (3, 18), (1, 26), (5, 24), (7, 28), (10, 24), (13, 26), (15, 21)], D_WING, round_=2, lift=0.06, seam="#2a0608")
        for q in ((2, 25), (7, 27), (13, 25)):
            f.line((10, 16), q, D_GOLD[3])
        f.limb([(16, 17), (10, 15)], [1.5, 1.1], D_GOLD, lift=0.1)
    return f


def treasure(p):
    """The hoard: a hill of coin with a chest burst open on it, a crown, a goblet, gems, a sword."""
    f = Fig()
    spill = p in (WIND, STRIKE)
    coin = R("#6a3a06", "#a86410", "#dc9a20", "#ffd048", "#fff4a8")
    f.vol(poly([(0, 31.9), (1, 28), (5, 24), (9, 19), (13, 16), (19, 15), (23, 19), (27, 23), (31, 28), (32, 31.9)]), coin, round_=6)
    for k in range(95):          # coins catching the light
        x = (k * 37 + 11) % 32
        y = 17 + (k * 53 + 7) % 15
        if f.get(x, y)[3]:
            f.px(x, y, coin[4 if (k * 7 + p) % 5 == 0 else 3 if k % 3 else 1])
            if f.get(x, y + 1)[3]:
                f.px(x, y + 1, coin[1])
    # the sword stood in it
    f.line((25, 8), (25, 20), "#c8d4e4").line((26, 8), (26, 21), "#8494ac").dots("#ffffff", (25, 9), (25, 12))
    f.vol(poly([(22, 8), (30, 8), (30, 9.9), (22, 9.9)]), P_GOLD, round_=1).dots("#7a2a3a", (25, 6), (26, 6), (25, 7), (26, 7)).dots("#40c8ff", (25, 4), (26, 4), (25, 5), (26, 5))
    # the chest
    wood = R("#2c1408", "#54280e", "#80441a", "#a8642a")
    f.plate([(7, 14), (19, 14), (19, 22), (7, 22)], wood, seam="#2a1404")
    for x in (7, 13, 18):
        f.line((x, 14), (x, 21), P_GOLD[2])
    f.plate([(6, 5), (18, 3), (20, 9), (8, 12)], wood, lift=0.06, seam="#2a1404")
    f.line((6, 5), (18, 3), P_GOLD[3]).line((8, 11), (19, 9), P_GOLD[2])
    f.vol(poly([(8, 10.5), (20, 9), (20, 15), (7, 15)]), coin, round_=2, lift=0.25)
    f.dots("#ff4060", (10, 12), (11, 12), (10, 13)).dots("#ffa0b0", (10, 11)).dots("#40d070", (15, 12), (16, 12), (15, 13)).dots("#b0ffc8", (15, 11)).dots("#ffffff", (18, 11), (13, 11))
    f.dots(P_GOLD[3], (12, 17), (13, 17), (14, 17), (12, 18), (14, 18)).dots(BLACK, (13, 18))
    # a crown and a goblet, gems
    f.map(20, 20, ["G.G.G", "gGgGg", "grgbg", "ggggg"], {"G": P_GOLD[3], "g": P_GOLD[2], "r": C("#ff4060"), "b": C("#40a0ff")})
    f.map(2, 22, ["GGGG", "gwgg", ".gg.", "..g.", ".gG."], {"G": P_GOLD[3], "g": P_GOLD[1], "w": C("#fffbe0")})
    for x, y, a, b in ((9, 26, "#ff4060", "#ffb0c0"), (17, 27, "#40a0ff", "#c0e4ff"), (27, 27, "#40d070", "#c0ffd0"), (13, 29, "#b060ff", "#e4c8ff"), (5, 29, "#ff4060", "#ffb0c0"), (23, 29, "#ff9030", "#ffe0a0")):
        f.dots(a, (x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1)).px(x, y, b)
    shine = {STAND: (18, 6), WALK1: (3, 21), WALK2: (28, 25), WIND: (12, 4), STRIKE: (22, 12)}[p]
    f.spark(shine[0], shine[1], "#fff0a0", True)
    if spill:
        for k, (x, y) in enumerate([(4, 9), (9, 2), (16, 1), (23, 3), (29, 12), (2, 15), (30, 5)]):
            f.dots(coin[4], (x, y)).dots(coin[2], (x + 1, y), (x, y + 1))
    return f


# ------------------------------------------------------------------------------------------------
# the False Sword in the Stone

S_ROCK = R("#15161f", "#262a36", "#3c4252", "#586070", "#7c8696", "#a8b2c0")
S_STEEL = R("#2c2846", "#4c4a74", "#7c80ac", "#b0bcdc", "#e8f0ff", "#ffffff")
S_HILT = R("#3c1c08", "#74400c", "#b87c1c", "#f0bc40", "#fff0a0")


def false_sword(p):
    f = Fig()
    hot = p in (WIND, STRIKE)
    rise = {WALK1: 0, WALK2: -1, WIND: -2, STRIKE: -1}.get(p, 0)
    # its light, behind
    for r, a in ((12, 34), (8, 52)) if hot else ((9, 26),):
        for x, y in ell(16, 14 + rise, r * 0.72, r):
            f.px(x, y, "#a060ff", a)
    # the blade: broad, fullered, a rune burning down it
    f.vol(poly([(12.5, 9 + rise), (19.5, 9 + rise), (19.5, 27), (12.5, 27)]), S_STEEL, round_=2.6)
    for y in range(10 + rise, 27):
        f.px(15, y, S_STEEL[1]); f.px(16, y, S_STEEL[0])
    run = "#ff60c0" if hot else "#b070ff"
    for k, y in enumerate(range(11 + rise, 25, 3)):
        c = "#ffe0ff" if (k + p) % 3 == 0 else run
        f.dots(c, (15, y), (16, y + 1), (15 if k % 2 else 16, y + 2))
    f.dots("#ffffff", (12, 12 + rise), (12, 16 + rise))
    # the guard: two grasping wings of gold, and an eye that's anything but holy
    y = rise
    f.limb(curve((14, 7.5 + y), (6, 9 + y), (3, 4 + y)), [2.2, 2.2, 2.1, 2, 1.8, 1.6, 1.4, 1.1, 0.8, 0.5], S_HILT, seam=BLACK)
    f.limb(curve((18, 7.5 + y), (26, 9 + y), (29, 4 + y)), [2.2, 2.2, 2.1, 2, 1.8, 1.6, 1.4, 1.1, 0.8, 0.5], S_HILT, lift=-0.08, seam=BLACK)
    for x, s in ((8, -1), (24, 1)):
        f.limb([(x, 8.5 + y), (x + s * 2, 12 + y)], [1.2, 0.4], S_HILT)
    f.ball(16, 7.5 + y, 4.2, 3.4, S_HILT, seam=BLACK)
    open_ = p != STAND
    if open_:
        f.vol(ell(16, 7.5 + y, 2.8, 1.9), R("#e8c0d0", "#fff0f0", "#ffffff"))
        look = {WALK1: -1, WALK2: 1}.get(p, 0)
        f.dots("#e01850", (15 + look, 6 + y), (16 + look, 6 + y), (15 + look, 8 + y), (16 + look, 8 + y)).dots(BLACK, (15 + look, 7 + y), (16 + look, 7 + y))
    else:
        f.dots(S_HILT[0], (13, 8 + y), (14, 8 + y), (15, 8 + y), (16, 8 + y), (17, 8 + y), (18, 8 + y))
    # grip and pommel
    for k in range(4):
        f.dots("#6a1c3c" if k % 2 else "#a03c5c", (15, 3 - k + 1 + y), (16, 3 - k + 1 + y)).dots("#3c0c20", (17, 3 - k + 1 + y))
    f.dots("#ff80d0", (15, 0 + max(0, y)), (16, 0 + max(0, y)))
    # the stone, cracked round it and glowing in the cracks; old moss, a votive skull
    f.vol(poly([(2, 32), (1, 28), (4, 25), (9, 24), (12, 21.5), (20, 21.5), (23, 24), (28, 25), (31, 28), (30, 32)]), S_ROCK, round_=4, seam=BLACK)
    f.vol(poly([(11, 23.5), (16, 22), (21, 23.5), (16, 26)]), S_ROCK, round_=2, lift=-0.3)
    f.vol(poly([(12.5, 21), (19.5, 21), (19.5, 24.5), (12.5, 24.5)]), S_STEEL, round_=2.6, lift=-0.12)
    crack = "#ff80e0" if hot else "#8a50e0"
    for a, b, c in (((12, 25), (9, 27), (10, 30)), ((20, 25), (23, 27), (22, 30)), ((16, 26), (15, 28), (17, 31))):
        f.line(a, b, crack).line(b, c, crack)
        f.dots("#ffffff" if hot else "#d8b0ff", b)
    f.dots("#4c7040", (4, 26), (5, 25), (6, 26), (26, 26), (27, 27), (5, 27)).dots("#7ca858", (5, 26), (27, 26))
    f.map(25, 28, ["www", "kwk", ".w."], {"w": C("#d8d0b8"), "k": C("#241c20")})
    if hot:          # splinters lifted off it
        for x, y in ((5, 20), (8, 17), (26, 19), (23, 16), (3, 15), (28, 14)):
            f.dots(S_ROCK[4], (x, y)).dots(S_ROCK[2], (x + 1, y), (x, y + 1))
    return f


# ------------------------------------------------------------------------------------------------
# the Illegal Animal Merchant

M_COAT = R("#14220f", "#25401a", "#3c6428", "#5c8c38", "#88b850")
M_SHIRT = R("#7a4a1c", "#b4762c", "#e4ac50", "#ffdc90")
M_HAT = R("#2c1408", "#50260e", "#7c4218", "#a86428", "#d08c40")
M_SKIN = R("#8a4a2c", "#c47a48", "#f0aa70", "#ffd0a0")
M_IRON = R("#24242e", "#484a58", "#7c8090", "#c0c6d4")


def merchant(p):
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    y = bob
    # a sack of feed and birdcage on his back
    f.ball(6, 17 + y, 5, 6, R("#3c2814", "#6a4a24", "#9c743c", "#c8a060"))
    f.vol(ell(5, 7 + y, 3.6, 4.4), R("#3c3010", "#6c5818", "#a88a28"), round_=2)
    for x in (2, 4, 6, 8):
        f.line((x, 5 + y), (x, 10 + y), P_GOLD[2])
    f.dots("#ff4040", (4, 8 + y), (5, 8 + y), (5, 7 + y)).dots("#ffd040", (6, 8 + y)).dots("#40a0ff", (4, 9 + y)).dots(P_GOLD[3], (5, 2 + y), (5, 3 + y), (3, 5 + y))
    # boots
    for x, s in ((12, sw), (20, -sw)):
        f.limb([(x, 25 + y), (x + s / 2, 29)], [2.8, 2.2], R("#20180f", "#3c2c1a", "#5c4428"))
        f.limb([(x + s / 2, 30), (x + 3 + s / 2, 30.4)], [1.8, 1.4], R("#140c08", "#2c1c10", "#50341c", "#7c5430"))
    # the coat, round as a barrel, with its gold buttons straining
    f.vol(joints([(16, 14 + y), (16, 22 + y)], [6, 7.6]), M_COAT, round_=7, seam=BLACK)
    f.plate([(16, 11 + y), (20, 12 + y), (22, 20 + y), (20, 27 + y), (16, 28 + y), (15, 20 + y)], M_SHIRT, round_=3)
    f.line((16, 12 + y), (15, 27 + y), M_COAT[0]).line((21, 13 + y), (22, 24 + y), M_COAT[1])
    f.dots(P_GOLD[3], (18, 15 + y), (18, 18 + y), (19, 24 + y)).dots(P_GOLD[1], (18, 16 + y), (18, 19 + y))
    f.vol(poly([(8, 20.6 + y), (24, 20.6 + y), (24, 22.8 + y), (8, 22.8 + y)]), M_HAT, round_=1)
    f.vol(poly([(18, 20 + y), (21.5, 20 + y), (21.5, 23.5 + y), (18, 23.5 + y)]), P_GOLD, round_=1).dots(BLACK, (19, 21 + y), (19, 22 + y))
    f.dots(M_IRON[3], (11, 23 + y), (11, 24 + y), (12, 25 + y), (10, 25 + y), (11, 26 + y))     # his keys
    f.ball(24, 24 + y, 2, 2.4, M_SHIRT).dots(P_GOLD[3], (24, 22 + y))                              # his purse
    # the far hand: a lantern
    fy = -3 if p == WIND else 0
    f.limb([(21, 14 + y), (26, 16 + y + fy), (28, 14 + y + fy)], [2.6, 2, 1.6], M_COAT, lift=-0.1, seam=BLACK)
    f.ball(28.5, 13.5 + y + fy, 1.5, 1.4, M_SKIN)
    f.dots(P_GOLD[2], (28, 15 + y + fy)).map(27, 16 + int(y + fy), ["ggg", "lwl", "lll", "ggg"], {"g": P_GOLD[1], "l": C("#ffb030"), "w": C("#fff8d0")})
    f.glow(28, 18 + y + fy, 6, "#ffb030", 110)
    # head: jowls, a great moustache, a gold tooth, a wide hat with a feather
    f.ball(17, 9 + y, 4.6, 4, M_SKIN, seam=BLACK)
    f.dots(M_SKIN[0], (12, 10 + y)).dots("#e06848", (15, 10 + y), (20, 10 + y), (18, 9 + y)).dots(M_SKIN[3], (18, 8 + y))
    f.dots(BLACK, (16, 8 + y), (20, 8 + y)).dots("#ffffff", (15, 8 + y), (19, 8 + y))
    stache = R("#1c0e08", "#3c2010", "#6a3c1c")
    f.vol(capsule((17, 11 + y), (12, 12.5 + y), 1.5, 0.6) | capsule((18, 11 + y), (23, 12.5 + y), 1.5, 0.6), stache, round_=1)
    if p >= WIND:
        f.dots("#4a1010", (17, 12 + y), (18, 12 + y), (17, 13 + y), (18, 13 + y)).dots("#ffd848", (17, 12 + y))
    f.vol(ell(17, 5.6 + y, 9.2, 2), M_HAT, round_=1.4, seam=BLACK)
    f.vol(poly([(12, 5.5 + y), (13, 0.6 + y), (17, 1.6 + y), (21, 0.6 + y), (22, 5.5 + y)]), M_HAT, round_=2, lift=0.05)
    f.line((12, 4 + y), (22, 4 + y), "#c83030")
    f.limb(curve((20, 4 + y), (27, 2 + y), (26, 0)), [1.2, 1.4, 1.5, 1.5, 1.4, 1.2, 1, 0.8, 0.6, 0.4], R("#1c5cae", "#38a0e8", "#90e0ff"))
    # the near hand: his chain, hanging, then swung
    if p == STRIKE:
        arm, links = [(11, 14 + y), (14, 18 + y), (20, 17 + y)], curve((21, 17 + y), (38, 6 + y), (48, 21 + y), 22)
    elif p == WIND:
        arm, links = [(11, 14 + y), (6, 11 + y), (7, 6 + y)], curve((7, 4 + y), (0, 0 + y), (2, 13 + y), 12)
    else:
        arm, links = [(11, 14 + y), (7, 18 + y), (9, 21 + y)], curve((9, 22 + y), (3, 31), (10 + sw, 30), 12)
    for k, q in enumerate(links):
        f.px(q[0], q[1], M_IRON[3 if k % 2 else 1])
        f.px(q[0], q[1] + 1, M_IRON[0])
    f.ball(links[-1][0], links[-1][1], 2, 2, M_IRON).dots("#ffffff", (links[-1][0] - 1, links[-1][1] - 1))
    f.limb(arm, [3, 2.5, 2], M_COAT, seam=BLACK)
    f.ball(arm[-1][0] + 0.5, arm[-1][1] + 0.8, 1.9, 1.7, M_SKIN)
    f.dots(P_GOLD[3], (arm[-1][0], arm[-1][1] - 1))
    return f


# ------------------------------------------------------------------------------------------------
# the Infernal Ironsmith

I_HIDE = R("#220608", "#4a0e0e", "#7c1c14", "#b03420", "#dc5c34", "#ff9a64")
I_IRON = R("#0e0e14", "#20222c", "#383c4a", "#5c6274", "#8c94a8", "#c8d0e0")
I_APRON = R("#1c100a", "#382014", "#5a3820", "#80562f")


def ironsmith(p):
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    y = bob
    # the hammer: at his side, over his shoulder, then down
    if p == STRIKE:
        grip, hand, head = [(10, 13), (17, 19), (21, 20)], (21, 20), (27, 26)
    elif p == WIND:
        grip, hand, head = [(10, 13), (5, 9), (8, 5)], (8, 5), (14, 2)
    else:
        grip, hand, head = [(10, 13 + y), (4, 17 + y), (5, 21 + y)], (5, 21 + y), (4, 28)
    # legs like a bull's, hooves of iron
    for x, s in ((11, sw), (21, -sw)):
        f.limb([(x, 22 + y), (x + s / 2, 26), (x + s / 2, 29)], [3.6, 2.6, 2.2], I_HIDE)
        f.vol(poly([(x - 3 + s / 2, 29), (x + 3 + s / 2, 29), (x + 4 + s / 2, 32), (x - 3 + s / 2, 32)]), I_IRON, round_=1.4)
    # the far arm: tongs with a glowing billet
    f.limb([(22, 13 + y), (27, 17 + y), (26, 21 + y)], [3.6, 2.8, 2.4], I_HIDE, lift=-0.1, seam=BLACK)
    f.line((26, 22 + y), (29, 26 + y), I_IRON[4]).line((27, 21 + y), (30, 25 + y), I_IRON[2])
    f.vol(poly([(28, 25 + y), (32, 25 + y), (32, 28 + y), (28, 28 + y)]), I_FIRE, round_=1.4, lift=0.2)
    f.glow(29, 25 + y, 6, "#ff9020", 130)
    # a body like a furnace
    f.vol(joints([(16, 13 + y), (16, 20 + y)], [8.4, 6.2]), I_HIDE, round_=7, seam=BLACK)
    f.vol(ell(12, 12 + y, 3.4, 2.6), I_HIDE, round_=2.4, lift=0.14)
    f.vol(ell(20, 12 + y, 3.4, 2.6), I_HIDE, round_=2.4, lift=0.04)
    f.plate([(11, 15 + y), (21, 15 + y), (22, 25 + y), (18, 28 + y), (14, 28 + y), (10, 25 + y)], I_APRON, round_=2, seam=I_HIDE[0])
    f.line((11, 14 + y), (9, 9 + y), I_APRON[2]).line((21, 14 + y), (23, 9 + y), I_APRON[1])
    f.dots(I_FIRE[2], (15, 18 + y), (16, 18 + y), (17, 18 + y), (16, 19 + y), (16, 20 + y), (15, 21 + y), (17, 21 + y)).dots(I_FIRE[4], (16, 18 + y))
    f.vol(poly([(9, 21.8 + y), (23, 21.8 + y), (23, 23.6 + y), (9, 23.6 + y)]), I_IRON, round_=1)
    f.dots(I_FIRE[3], (16, 22 + y), (16, 23 + y))
    # pauldrons of black iron with a horn each, coals under them
    for x, s in ((8, -1), (24, 1)):
        f.limb([(x, 10 + y), (x + s * 4, 5 + y)], [1.5, 0.4], I_IRON, lift=0.15)
        f.ball(x, 11 + y, 3.8, 2.9, I_IRON, seam=BLACK)
        f.dots(I_FIRE[2], (x - 2, 13 + y), (x, 14 + y), (x + 2, 13 + y))
    # head: ram's horns, a beard of living flame
    f.limb(curve((12, 5 + y), (5, 2 + y), (6, 8 + y)), [1.9, 1.9, 1.8, 1.8, 1.7, 1.6, 1.4, 1.2, 0.9, 0.5], I_IRON, lift=0.1, seam=BLACK)
    f.limb(curve((20, 5 + y), (27, 2 + y), (26, 8 + y)), [1.9, 1.9, 1.8, 1.8, 1.7, 1.6, 1.4, 1.2, 0.9, 0.5], I_IRON, seam=BLACK)
    f.ball(16, 6.5 + y, 4.8, 4.4, I_HIDE, lift=0.08, seam=BLACK)
    flick = (p * 2) % 3
    f.vol(poly([(11, 8 + y), (21, 8 + y), (22, 12 + y), (20, 14 + y + flick % 2), (18, 13 + y), (16, 17 + y - flick % 2), (14, 13 + y), (12, 15 + y - flick % 2), (10, 12 + y)]), I_FIRE, round_=2.6, lift=0.08)
    f.dots(I_FIRE[4], (14, 10 + y), (15, 11 + y), (17, 11 + y), (18, 10 + y), (16, 13 + y))
    f.dots(BLACK, (13, 5 + y), (14, 5 + y), (18, 5 + y), (19, 5 + y), (13, 4 + y), (19, 4 + y)).dots("#fff6b0", (14, 6 + y), (18, 6 + y), (13, 6 + y), (19, 6 + y))
    f.dots(I_HIDE[1], (16, 7 + y)).dots("#3a0808", (15, 9 + y), (16, 9 + y), (17, 9 + y))
    f.vol(poly([(12, 3 + y), (20, 3 + y), (19, 0.5 + y), (13, 0.5 + y)]), I_IRON, round_=1.5, lift=-0.05).dots(I_FIRE[3], (16, 1 + y), (16, 2 + y))
    # the near arm, its bracer, and the hammer
    f.line((hand[0], hand[1]), head, "#6a4424")
    f.line((hand[0] + 1, hand[1]), (head[0] + 1, head[1]), "#3c2410")
    hx, hy = head
    f.vol(poly([(hx - 4.4, hy - 2.8), (hx + 4.6, hy - 2.8), (hx + 4.6, hy + 3.2), (hx - 4.4, hy + 3.2)]), I_IRON, round_=1.8, lift=0.08, seam=BLACK)
    for q in ((hx - 4, hy - 2), (hx - 4, hy), (hx + 3, hy - 2), (hx + 3, hy)):
        f.dots(I_FIRE[2], (q[0], q[1] + 1))
    f.dots(I_FIRE[4] if p >= WIND else I_FIRE[3], (hx - 1, hy), (hx, hy), (hx, hy - 1), (hx, hy + 1), (hx + 1, hy))
    f.limb(grip, [4, 3.2, 2.6], I_HIDE, seam=BLACK)
    a, b = grip[1], grip[2]
    f.vol(capsule(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), b, 2.8, 2.6), I_IRON, round_=2)
    f.ball(hand[0] + 0.5, hand[1] + 0.5, 2.2, 2, I_HIDE, lift=0.15)
    if p == STRIKE:      # sparks off the blow, and the ground split by it
        for a, b in (((31, 29), (38, 27)), ((38, 27), (44, 30)), ((31, 30), (37, 31)), ((44, 30), (50, 28))):
            f.line(a, b, I_FIRE[2]).line((a[0], a[1] - 1), (b[0], b[1] - 1), I_FIRE[4])
        for x, y0 in ((36, 20), (41, 23), (46, 19), (39, 15), (50, 24), (33, 14)):
            f.dots(I_FIRE[4], (x, y0)).px(x - 1, y0 + 1, I_FIRE[2])
        for x, y0 in ((20, 29), (31, 21), (29, 18), (23, 31), (31, 30), (25, 21), (18, 26)):
            f.dots(I_FIRE[4], (x, y0)).px(x, y0 + 1, I_FIRE[2])
    return f


def anvil(p):
    f = Fig()
    heat = {STAND: 0, WALK1: 1, WALK2: 2, WIND: 3, STRIKE: 3}[p]
    # a stump of basalt bound in iron
    f.vol(poly([(7, 21), (25, 21), (27, 31.9), (5, 31.9)]), S_ROCK, round_=3, lift=-0.16)
    for y in (23, 28):
        f.vol(poly([(6, y), (26, y), (26.4, y + 1.9), (5.6, y + 1.9)]), I_IRON, round_=1, lift=0.1)
    for x, y in ((9, 26), (14, 27), (21, 26), (17, 30), (10, 31), (24, 30)):
        f.dots(I_FIRE[min(3, 1 + heat)], (x, y), (x, y + 1))
    # the anvil: waist, horn, face
    f.vol(poly([(10, 22), (22, 22), (20, 18), (12, 18)]), I_IRON, round_=2, seam=BLACK)
    f.vol(poly([(0, 11.5), (8, 10), (8, 17), (4, 15)]), I_IRON, round_=2.4, lift=0.1)
    f.vol(poly([(6, 10), (29, 10), (30, 12), (28, 17), (21, 18.5), (11, 18.5), (6, 16)]), I_IRON, round_=2.6, seam=BLACK)
    f.vol(poly([(6, 9), (29, 9), (29, 11.8), (6, 11.8)]), I_IRON, round_=1.2, lift=0.28)
    f.dots(I_FIRE[2], (12, 14), (13, 15), (14, 14), (15, 15), (16, 14), (17, 15), (18, 14), (19, 15), (20, 14)).dots(I_FIRE[4], (16, 14), (14, 14))
    # the blade on it, white-hot
    f.vol(poly([(8, 7.4), (24, 7.4), (28, 8.6), (24, 10), (8, 10)]), I_FIRE, round_=1.2, lift=0.12 + heat * 0.06)
    f.dots(I_IRON[2], (5, 8), (6, 8), (7, 8), (5, 9), (6, 9)).dots(I_IRON[4], (7, 6), (7, 7), (7, 10))
    f.glow(17, 9, 10, "#ff9020", 70 + heat * 25)
    for k in range(3 + heat * 2):
        x = 8 + (k * 11 + p * 7) % 18
        y = 1 + (k * 5 + p * 3) % 6
        f.px(x, y, I_FIRE[4 if k % 2 else 2])
    return f


# ------------------------------------------------------------------------------------------------
# the Giant Critter Brood

B_SHELL = R("#1c0a0c", "#3c1410", "#6c2a10", "#a85416", "#e08c28", "#ffc860", "#fff2b8")
B_FLESH = R("#28240c", "#4c4a14", "#7c8422", "#b4c440", "#e8f488")
B_LEG = R("#180a0c", "#34161a", "#5c2c20", "#8c4c2c", "#c07c44")


def leg(f, hip, knee, foot, r, far=False):
    """A jointed leg, thin as a blade at the foot."""
    f.limb([hip, knee], [r * 1.15, r], B_LEG, lift=-0.2 if far else 0.05, seam=B_SHELL[0])
    f.limb([knee, foot], [r, 0.4], B_LEG, lift=-0.15 if far else 0.14, seam=B_SHELL[0])
    if not far:
        f.px(knee[0], knee[1] - 1, B_LEG[4])


def brood(p):
    f = Fig(64 if p == STRIKE else 32)
    _, sw = step(p)
    pulse = 0.5 if p in (WALK1, WIND) else 0
    rear = -2 if p == WIND else 0
    # the far legs, reaching up over her before they come down
    for k, (hip, knee, foot) in enumerate([((12, 18), (6, 22), (2, 30)), ((20, 19), (27, 24), (28, 31))]):
        s = sw / 2 if k else -sw / 2
        leg(f, hip, (knee[0] + s, knee[1]), (foot[0] + s, foot[1]), 1.2, True)
    # the egg sac, lit from within, its young curled in it
    f.ball(8, 11 - pulse, 7.8 + pulse, 8.4 + pulse, B_FLESH)
    for x, y, r in ((5, 7, 2.2), (10, 6, 2.4), (3.6, 13, 2.2), (8.4, 12, 2.7), (13, 11, 2)):
        f.ball(x, y - pulse, r, r, R("#5c6a18", "#a8bc34", "#e4f47c", "#fffed0"), lift=0.08, seam=B_FLESH[1])
        f.dots("#7a3018", (x, y - pulse), (x - 1, y + 1 - pulse))
    # the shell: amber plates, each over the next
    for k, (cx, cy, rx, ry) in enumerate([(13, 17, 7.6, 7), (17, 16.6, 7, 6.6), (20.6, 17, 5.6, 5.6)]):
        f.vol(ell(cx, cy, rx, ry), B_SHELL, round_=5, lift=0.02 + k * 0.03, seam=B_SHELL[0])
    f.vol(poly([(6, 20), (25, 20), (23, 24), (9, 24)]), B_FLESH, round_=2.4, lift=-0.08)
    for x, y in ((9, 11.5), (13.5, 10), (18, 10), (22, 12)):     # thorns
        f.plate([(x - 1.6, y + 2), (x - 1.4, y - 5), (x + 2, y + 1.5)], B_SHELL, round_=1.2, lift=0.14, seam=B_SHELL[1])
    for x, y in ((10, 15), (15, 14), (20, 15)):     # a red eyespot on each plate
        f.ball(x + 0.5, y + 0.5, 1.6, 1.6, R("#6a1010", "#c82c18", "#ff7040"), seam=B_SHELL[1]).px(x, y, "#ffd0a0")
    # head: a crown of eyes, mandibles that close on you
    hx = 25 if p != STRIKE else 27
    hy = 19 + rear
    for s in (-1, 1):
        gap = {WIND: 5, STRIKE: 1.2}.get(p, 3.2)
        f.limb(curve((hx + 1, hy + 2 + s), (hx + 6, hy + 2 + s * (gap + 1.6)), (hx + (9 if p == STRIKE else 6), hy + 3 + s * gap * 0.35)), [1.7, 1.7, 1.6, 1.6, 1.5, 1.3, 1.1, 0.9, 0.6, 0.4], R("#4a2010", "#a8682c", "#f0c878", "#fff8d8"), seam=B_SHELL[0])
    f.ball(hx, hy, 4.6, 4.2, B_SHELL, lift=0.03, seam=B_SHELL[0])
    glow = "#fff0a0" if p >= WIND else "#ff5030"
    for x, y in ((hx - 1, hy - 2), (hx + 2, hy - 2), (hx + 1, hy), (hx + 3, hy), (hx - 2, hy + 1)):
        f.dots(BLACK, (x, y + 1), (x - 1, y)).px(x, y, glow)
    if p == STRIKE:      # a gout of slime
        for k, (a, r) in enumerate([(37, 2.4), (43, 3.2), (50, 2.6), (56, 1.6)]):
            f.ball(a, hy + 3 + k * 1.4, r, r, B_FLESH[1:], lift=0.15)
        f.dots(B_FLESH[4], (40, hy - 1), (47, hy), (53, hy + 1), (59, hy + 7), (46, hy + 10))
    # the near legs, out in front of it all but clear of the shell
    for k, (hip, knee, foot) in enumerate([((11, 22), (6, 24), (6, 31)), ((15, 23), (13, 26), (13, 31.4)), ((20, 23), (22, 25), (21, 31.4))]):
        s = sw / 2 if k % 2 else -sw / 2
        leg(f, hip, (knee[0] + s, knee[1]), (foot[0] + s, foot[1]), 1.5)
    return f


def goliath(p):
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    y = bob
    blade = R("#6a5a3c", "#b8a878", "#f0e8c0", "#ffffff")
    if p == STRIKE:
        arms = [([(21, 12 + y), (27, 8 + y), (31, 11 + y)], (46, 22), (44, 8)), ([(10, 13 + y), (17, 15 + y), (25, 16 + y)], (42, 30), (39, 15))]
    elif p == WIND:
        arms = [([(21, 13 + y), (27, 13 + y), (28, 8 + y)], (20, 0), (28, 0)), ([(10, 13 + y), (4, 13 + y), (3, 8 + y)], (11, 0), (3, 0))]
    else:
        arms = [([(21, 13 + y), (27, 15 + y), (27, 10 + y)], (30, 22 + y), (32, 9 + y)), ([(10, 13 + y), (4, 15 + y), (4, 10 + y)], (2, 23 + y), (-1, 9 + y))]

    def scythe(pts, tip, mid):
        f.limb(curve(pts[-1], mid, tip, 14), [1.8, 2, 2.1, 2.1, 2, 1.9, 1.8, 1.6, 1.4, 1.2, 1, 0.8, 0.5, 0.3], blade, seam=B_SHELL[0])
        f.limb(pts, [2.6, 2.1, 1.9], B_SHELL, seam=B_SHELL[0])

    scythe(*arms[0])
    # four legs under a belly banded green
    leg(f, (13, 22 + y), (7 - sw / 2, 22 + y), (3 - sw / 2, 30), 1.3, True)
    leg(f, (18, 22 + y), (25 + sw / 2, 22 + y), (28 + sw / 2, 30), 1.3, True)
    f.vol(joints([(16, 17 + y), (15, 25 + y)], [6, 4]), B_FLESH, round_=5, seam=B_SHELL[0])
    for k in range(4):
        w = 5.6 - k * 0.7
        f.vol(poly([(15.6 - w, 16.5 + k * 2.6 + y), (15.6 + w, 16.5 + k * 2.6 + y), (15.2 + w, 18.3 + k * 2.6 + y), (15.2 - w, 18.3 + k * 2.6 + y)]), B_SHELL, round_=1.2, lift=0.06)
    leg(f, (13, 25 + y), (10 + sw / 2, 26), (9 + sw / 2, 31.6), 1.7)
    leg(f, (18, 25 + y), (21 - sw / 2, 26), (22 - sw / 2, 31.6), 1.7)
    # a hood of shell, horned
    f.vol(poly([(7, 13 + y), (10, 8 + y), (16, 6.5 + y), (22, 8 + y), (25, 13 + y), (20, 17 + y), (16, 18.5 + y), (11, 17 + y)]), B_SHELL, round_=4, lift=0.05, seam=B_SHELL[0])
    f.line((16, 9 + y), (16, 17 + y), B_SHELL[1])
    for x in (11, 20):
        f.ball(x + 0.5, 13 + y, 1.6, 1.6, R("#6a1010", "#c82c18", "#ff7040"), seam=B_SHELL[1])
    f.limb(curve((14, 5 + y), (9, 3 + y), (8, -1 + y)), [1.5, 1.5, 1.4, 1.3, 1.2, 1.1, 0.9, 0.7, 0.5, 0.4], B_SHELL, lift=0.1, seam=B_SHELL[0])
    f.limb(curve((19, 5 + y), (24, 3 + y), (25, -1 + y)), [1.5, 1.5, 1.4, 1.3, 1.2, 1.1, 0.9, 0.7, 0.5, 0.4], B_SHELL, seam=B_SHELL[0])
    f.ball(16.6, 6.5 + y, 4.4, 4, B_SHELL, lift=0.08, seam=B_SHELL[0])
    hot = "#ff5030" if p < WIND else "#fff0a0"
    f.dots(BLACK, (14, 6 + y), (18, 6 + y), (13, 5 + y), (20, 5 + y), (16, 4 + y)).dots(hot, (15, 6 + y), (19, 6 + y), (14, 7 + y), (19, 7 + y), (16, 5 + y), (17, 5 + y))
    f.dots("#fff8d8", (15, 10 + y), (18, 10 + y), (15, 11 + y), (18, 11 + y)).dots(BLACK, (16, 9 + y), (17, 9 + y), (16, 10 + y), (17, 10 + y))
    scythe(*arms[1])
    return f


# ------------------------------------------------------------------------------------------------
# the Rebel Outpost

C_STEEL = R("#161c2a", "#2c3850", "#4c5e7e", "#7890b0", "#b0c6dc", "#f0f8ff")
C_BLUE = R("#0c1a3c", "#163468", "#245ca4", "#3c8cdc", "#84c8ff")
C_CLOTH = R("#5c1420", "#942430", "#cc4040", "#f07860")
C_WOOD = R("#2c1c10", "#5c3c20", "#8c6434")


def commander(p):
    f = Fig(64 if p == STRIKE else 32)
    bob, sw = step(p)
    y = bob
    wave = {WALK1: 1, WALK2: -1, WIND: 1, STRIKE: -1}.get(p, 0)
    # the rebels' torn standard on his back
    f.line((6, 0), (9, 22 + y), C_WOOD[2]).line((7, 0), (10, 22 + y), C_WOOD[0])
    f.dots(P_GOLD[3], (6, 0), (5, 1), (7, 1))
    f.plate([(7, 1), (0, 2 + wave), (1, 6), (0, 10 - wave), (3, 12), (2, 15 + wave), (8, 13)], C_BLUE, round_=2)
    f.map(2, 5, ["w.w", ".w.", "w.w"], {"w": C("#f0f8ff")})
    # cape
    f.plate([(10, 11 + y), (22, 11 + y), (24 + wave, 28), (20, 26), (16, 29 + wave), (11, 26), (7 + wave, 28)], C_BLUE, round_=3, lift=-0.18)
    # legs in plate
    for x, s in ((12.5, sw), (19.5, -sw)):
        f.limb([(x, 21 + y), (x + s / 2, 26), (x + s / 2, 29)], [2.9, 2.2, 1.9], C_STEEL, seam=BLACK)
        f.dots(C_STEEL[5], (x + s / 2, 25))
        f.limb([(x + s / 2, 30.2), (x + 2.6 + s / 2, 30.6)], [1.7, 1.2], C_STEEL, lift=-0.08)
    # the sword arm: at rest, drawn back, thrust
    if p == STRIKE:
        arm, hand, tip = [(21, 13 + y), (26, 14 + y), (30, 15 + y)], (31, 15 + y), (50, 14 + y)
    elif p == WIND:
        arm, hand, tip = [(21, 13 + y), (26, 11 + y), (26, 7 + y)], (26, 6 + y), (20, -3)
    else:
        arm, hand, tip = [(21, 13 + y), (26, 16 + y), (26, 19 + y)], (27, 20 + y), (30, 5 + y)
    hx, hy = hand
    f.vol(capsule(hand, tip, 1.6, 0.7), C_STEEL, round_=1.2, lift=0.3, seam=BLACK)
    f.line(hand, tip, "#84e0ff")
    if p == STRIKE:
        for k in range(5):
            f.line((34 + k * 3, 11 - k % 2 * 2), (40 + k * 3, 11 - k % 2 * 2), "#c8f4ff", 190)
            f.line((33 + k * 3, 18 + k % 2 * 2), (39 + k * 3, 18 + k % 2 * 2), "#84c8ff", 150)
        f.spark(52, 14, "#84e0ff", True)
    # trunk: a breastplate with the rebels' star, a sash
    f.vol(joints([(16, 13 + y), (16, 20 + y)], [6.4, 4.8]), C_STEEL, round_=5, seam=BLACK)
    f.line((16, 9 + y), (16, 20 + y), C_STEEL[1])
    f.dots(P_GOLD[3], (16, 13 + y), (15, 14 + y), (17, 14 + y), (16, 15 + y), (14, 14 + y), (18, 14 + y), (16, 12 + y), (16, 16 + y)).dots("#ffffff", (16, 14 + y))
    f.limb([(11, 12 + y), (20, 19 + y)], [1.1, 1.1], C_CLOTH, round_=1)
    f.plate([(11, 19 + y), (21, 19 + y), (22, 25 + y), (19, 24 + y), (16, 26 + y), (13, 24 + y), (10, 25 + y)], C_BLUE, round_=2, seam=BLACK)
    f.line((11, 20 + y), (21, 20 + y), C_WOOD[1]).dots(P_GOLD[3], (15, 20 + y), (16, 20 + y), (17, 20 + y))
    f.limb(arm, [3, 2.3, 2], C_STEEL, seam=BLACK)
    f.ball(22, 12 + y, 3.4, 2.8, C_STEEL, lift=0.04, seam=BLACK)
    f.dots(P_GOLD[2], (20, 14 + y), (22, 14 + y), (24, 14 + y))
    f.ball(hx - 0.5, hy, 1.8, 1.7, R("#2c1c14", "#5c4030", "#8c6448"))
    f.dots(P_GOLD[3], (hx - 2, hy - 1), (hx + 1, hy - 2)) if p != STRIKE else f.dots(P_GOLD[3], (hx + 1, hy - 2), (hx + 1, hy + 1))
    # helm: a slit of light, a tall crest
    f.limb(curve((17, 3 + y), (12, -1 + y), (7, 6 + y + wave)), [1.8, 2.1, 2.3, 2.3, 2.2, 2, 1.7, 1.4, 1, 0.5], C_CLOTH, lift=0.06, seam="#3a0c14")
    f.ball(17, 7 + y, 4.3, 4.4, C_STEEL, lift=0.05, seam=BLACK)
    f.plate([(14, 8 + y), (21.5, 8 + y), (20.5, 12 + y), (18, 13 + y), (15, 11.5 + y)], C_STEEL, lift=-0.1)
    f.line((15, 7 + y), (21, 7 + y), BLACK).dots("#84e0ff" if p < WIND else "#ffffff", (17, 7 + y), (20, 7 + y))
    f.line((18, 3 + y), (18, 6 + y), P_GOLD[2]).dots(P_GOLD[3], (18, 2 + y)).dots(BLACK, (18, 9 + y), (18, 11 + y), (20, 10 + y))
    # the near arm: a tower shield, dented, the star on it
    sx = {WIND: -1, STRIKE: -2}.get(p, 0)
    f.limb([(11, 13 + y), (8 + sx, 17 + y)], [3, 2.4], C_STEEL, seam=BLACK)
    f.ball(10.5, 12 + y, 3.5, 2.9, C_STEEL, lift=0.1, seam=BLACK)
    f.dots(P_GOLD[2], (8, 14 + y), (10, 14 + y), (12, 14 + y))
    X, Y = 2 + sx, 14 + y
    rim = poly([(X, Y), (X + 5, Y - 1.5), (X + 10, Y), (X + 10, Y + 10), (X + 5, Y + 15), (X, Y + 10)])
    f.vol(rim, C_STEEL, round_=1.6, lift=0.12, seam=BLACK)
    f.vol(poly([(X + 1.4, Y + 1.2), (X + 5, Y), (X + 8.6, Y + 1.2), (X + 8.6, Y + 9.4), (X + 5, Y + 13), (X + 1.4, Y + 9.4)]), C_BLUE, round_=3)
    cx, cy = int(X + 5), int(Y + 6)
    f.dots(P_GOLD[3], (cx, cy - 3), (cx, cy - 2), (cx - 1, cy - 1), (cx, cy - 1), (cx + 1, cy - 1), (cx - 3, cy), (cx - 2, cy), (cx - 1, cy), (cx + 1, cy), (cx + 2, cy), (cx, cy + 1), (cx - 1, cy + 1), (cx + 1, cy + 1), (cx - 2, cy + 2), (cx + 2, cy + 2)).dots("#ffffff", (cx, cy))
    f.line((X + 7, Y + 3), (X + 8, Y + 7), C_BLUE[0])
    return f


SPRITES = {
    "R2 Haunted Piano": ("tavern", piano), "R2 Pack Alpha": ("pack", alpha), "R2 Slumbering Dragon": ("hoard", dragon),
    "R2 Dragon's Treasure": ("hoard", treasure), "R2 False Sword": ("falsword", false_sword), "R2 Beast Merchant": ("merchant", merchant),
    "R2 Infernal Ironsmith": ("forge", ironsmith), "R2 Infernal Anvil": ("forge", anvil), "R2 Critter Brood": ("brood", brood),
    "R2 Critter Goliath": ("brood", goliath), "R2 Rebel Commander": ("rebel", commander),
}
