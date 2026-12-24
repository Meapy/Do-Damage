"""Floor IX, the Gilded Table, apart from its champion (mirabel.py): her shots, the cards she deals,
the court cards that fight for her, the towers of chips and the table itself. tools/build_crucible.py
puts them on the sheets; stormspire.py says how the shots and floors work.

`FACES` is the deck, in the order the server (Wager.cs `Card`) and the Rust client (wager.rs) number
it: a dealt card's look 0 is its back, then one for each face."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from crucible.forge import Figure, mix, ramp, rgb
from crucible.gallery import _liquid
from crucible.mirabel import (BLACK, BRASS, CARD, CARD_DARK, EMERALD, FLAME, HOT, OAK, ORDER, PIP_BLACK, PIP_RED, RED, SILK,
                              SILVER, SUITS, VELVET, card, die, pip)
from crucible.stormspire import FRAMES, SPAN, TILE, _cut

SHOT = 32
VIOLET = ramp("#0c0420", "#2c1060", "#5a2cb8", "#9a6cff", "#d8c4ff", "#ffffff")
GLASS = ramp("#0c2c44", "#2a7ca8", "#6cc4e4", "#b8f0ff", "#ffffff", "#ffffff")
WATER = ramp("#04203c", "#0c5088", "#1c8cc8", "#58ccf0", "#c0f6ff", "#ffffff")


def _shot():
    return Figure(SHOT, SHOT)


# ---- her shots ----

def razor_card(f):
    """A card thrown to cut: turning over as it flies, two ribbons of light off its corners."""
    g = _shot()
    for s, c in ((-1, "#ff6a78"), (1, HOT)):
        g.stroke([(21, 15.5 + s * 5), (13, 15.5 + s * (6 + f % 2)), (1 + f * 2, 15.5 + s * (4 - f))], c, 230)
        g.stroke([(18, 15.5 + s * 3), (6 + f, 15.5 + s * 3)], "#ffffff", 130, smooth=False)
    if f == 0:
        card(g, 20, 16, 78, "heart", w=13, h=20, small=False)
    elif f == 1:
        card(g, 20, 16, 90, "spade", w=7, h=20, small=True)
    else:
        card(g, 20, 16, 102, "heart", w=13, h=20, back=True)
        g.part(g.poly([(20, 12), (24, 16), (20, 20), (16, 16)]), BRASS, "bevel", bevel=1.4)
    g.stroke([(29.4, 10), (30.4, 15), (29.4, 21)], "#ffffff")
    return g.image()


def high_chip(f):
    """A chip of the house's highest colour, spinning flat."""
    g = _shot()
    g.part(g.ell(16, 16, 12), RED, "bevel", bevel=2.4)
    for k in range(6):
        a = math.radians(k * 60 + f * 20)
        q = [(16 + math.cos(a + d) * r, 16 + math.sin(a + d) * r) for d, r in ((-.2, 8.4), (-.17, 12), (.17, 12), (.2, 8.4))]
        g.part(g.poly(q), CARD, "flat", bias=1 if math.sin(a) < 0 else 0, shadow=False)
    g.part(g.ell(16, 16, 8), BRASS, "bevel", bevel=1.4)
    g.part(g.ell(16, 16, 6.2), RED, "round", shadow=False, bias=.2)
    pip(g, 15.5, 15.5, "diamond", "#ffe48a")
    g.dots([(9, 8), (10, 7), (8, 9)], "#ffffff")
    return g.image()


def burning_heart(f):
    """A heart cut from ruby, and burning."""
    g = _shot()
    for s, ln in ((-1, 13 + f * 2), (0, 17 - f * 2), (1, 12 + (f * 3) % 5)):
        y = 15.5 + s * 6
        g.part(g.poly([(17, y - 4), (17 - ln, y + s * 1.6 + (f - 1)), (17, y + 4)], smooth=False), FLAME, "round", shadow=False, line=False, bias=-.2)
    g.halo(18, 15.5, 11, "#ff8a3c", 90)
    # pointing the way it flies
    g.part(g.poly([(30.6, 16), (24, 23), (16, 27), (9.6, 24), (8.6, 19), (12.4, 16), (8.6, 13), (9.6, 8), (16, 5), (24, 9)], smooth=True), RED, "round", gain=1.3, bias=.3)
    for q in ([(12, 8.4), (18, 7.4), (24, 11)], [(13, 10), (17, 9.4)]):
        g.stroke(q, "#ffffff", 235)
    g.crease([(13, 16), (20, 16), (27, 16)], -1)
    return g.image()


def black_spade(f):
    """A spade ground to a point: black glass with violet fire down its edges."""
    g = _shot()
    g.halo(18, 15.5, 11, "#9a6cff", 110)
    for s in (-1, 1):
        g.stroke([(12, 15.5 + s * 6), (6, 15.5 + s * (7 + f % 2)), (0 + f, 15.5 + s * (5 - f))], "#9a6cff", 235)
        g.stroke([(10, 15.5 + s * 3), (3 + f, 15.5 + s * 2)], "#d8c4ff", 200, smooth=False)
    sh = g.poly([(31.4, 16), (22, 9), (14, 5), (9, 7.4), (9.4, 12.6), (13, 15), (13, 17), (9.4, 19.4), (9, 24.6), (14, 27), (22, 23)], smooth=False)
    g.part(sh, VIOLET, "bevel", bevel=2.2, bias=.7)
    g.part(g.poly([(28, 16), (21, 11), (14.6, 8), (11.4, 9.4), (11.8, 12), (15.4, 15), (15.4, 17), (11.8, 20), (11.4, 22.6), (14.6, 24), (21, 21)]), CARD_DARK, "bevel", bevel=3, shadow=False, line=False, bias=.2)
    g.part(g.limb([(14, 16), (7, 16)], [2.6, 4.4], smooth=False), VIOLET, "round", bias=.6)
    g.stroke([(15, 9.4), (21, 12), (27, 15.5)], "#ffffff", 235, smooth=False)
    return g.image()


def loaded_die(f):
    """A die still tumbling, white-hot at the edges from being loaded."""
    g = _shot()
    t = f * 30
    pts = [(16 + math.cos(math.radians(t + k * 60)) * 12.4, 16 + math.sin(math.radians(t + k * 60)) * 12.4) for k in range(6)]
    faces = ([pts[0], pts[1], (16, 16), pts[5]], [pts[1], pts[2], pts[3], (16, 16)], [pts[3], pts[4], pts[5], (16, 16)])
    for i, q in enumerate(faces):
        mx, my = sum(p[0] for p in q) / 4, sum(p[1] for p in q) / 4
        g.part(g.poly(q), CARD, "bevel", bevel=1.6, bias=1 if my < 15 else -1 if mx > 17 else 0, shadow=False)
        for k in range((1, 3, 2)[(i + f) % 3]):
            o = (k - ((1, 3, 2)[(i + f) % 3] - 1) / 2) * 3.4
            a = math.atan2(q[0][1] - 16, q[0][0] - 16) + .8
            x, y = mx + math.cos(a) * o, my + math.sin(a) * o
            g.dots([(x - .5, y - .5), (x + .5, y - .5), (x - .5, y + .5), (x + .5, y + .5)], PIP_RED)
    return g.image()


def lucky_coin(f):
    """A coin off the top of a toss, turning, throwing sparks."""
    g = _shot()
    rx = (9.4, 6, 2)[f]
    g.part(g.ell(16, 16, rx, 9.4), BRASS, "bevel", bevel=2, bias=.4)
    if f < 2:
        g.part(g.ell(16, 16, rx - 2.6, 6.8), BRASS, "round", bias=1, shadow=False)
        pip(g, 15.5, 15.5, "club", "#8a4a0c", small=f == 1)
        g.stroke([(16 - rx * .7, 12), (16 - rx * .3, 9)], "#ffffff")
    for k in range(5):
        a = math.radians(k * 72 + f * 24)
        r = 12 + (k + f) % 3
        x, y = 15.5 + math.cos(a) * r, 15.5 + math.sin(a) * r
        g.px(x, y, "#ffffff")
        if (k + f) % 2:
            g.dots([(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)], HOT, 200)
    return g.image()


def house_ball(f):
    """The ball off her own wheel: chrome, a comet's tail of gold behind it."""
    g = _shot()
    for k, (y, ln, c) in enumerate(((0, 21, "#ffffff"), (-4, 17, HOT), (4, 17, HOT), (-7, 12, "#ffa62c"), (7, 12, "#ffa62c"), (-2, 20, HOT), (2, 20, "#ffffff"))):
        g.stroke([(20, 15.5 + y), (12, 15.5 + y * .9), (20 - ln + (k * 5 + f * 3) % 6, 15.5 + y * .35)], c, 235)
    g.halo(20, 15.5, 11, HOT, 130)
    g.part(g.ell(20.5, 16, 8.6), SILVER, "round", gain=1.5, bias=-.2)
    g.part(g.ring(20.5, 16, 8, 1.2, a0=20, a1=130), BRASS, "flat", line=False, shadow=False, bias=1)
    g.dots([(17, 11), (18, 11), (17, 12), (16, 13), (18, 12)], "#ffffff")
    g.stroke([(15, 19), (20, 21), (26, 18)], "#4c3c6c")
    return g.image()


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it)"""
    return {
        "Razor Card": ([razor_card(f) for f in range(FRAMES)], .06, 2),
        "High Chip": ([high_chip(f) for f in range(FRAMES)], .08, 0),
        "Burning Heart": ([burning_heart(f) for f in range(FRAMES)], .08, 2),
        "Black Spade": ([black_spade(f) for f in range(FRAMES)], .07, 3),
        "Loaded Die": ([loaded_die(f) for f in range(FRAMES)], .08, 0),
        "Lucky Coin": ([lucky_coin(f) for f in range(FRAMES)], .07, 0),
        "House Ball": ([house_ball(f) for f in range(FRAMES)], .06, 4),
    }


# ---- the deck ----

def _blank(f, field, back=False):
    """A card on its end, hanging just off the felt: gold-edged, its field in the card's colour."""
    g = Figure(48, 48)
    dy = (0, -1, 0)[f]
    g.shadow_on_floor(24, 46, (11, 10, 11)[f], 1.8, 90)
    q = lambda k: [(10 + k, 5 + dy + k), (12 + k, 3 + dy + k), (36 - k, 3 + dy + k), (38 - k, 5 + dy + k), (38 - k, 40 + dy - k), (36 - k, 42 + dy - k), (12 + k, 42 + dy - k), (10 + k, 40 + dy - k)]
    g.part(g.poly(q(0)), CARD, "bevel", bevel=1.4)
    g.part(g.poly(q(1.6)), BRASS, "bevel", bevel=1.2, shadow=False)
    g.part(g.poly(q(3)), field, "flat", shadow=False, grad=(-.6, -1, .9))
    for sx in (13.6, 34.4):
        for sy in (6.6, 38.4):
            g.part(g.poly([(sx, sy + dy - 2), (sx + 2, sy + dy), (sx, sy + dy + 2), (sx - 2, sy + dy)]), BRASS, "bevel", bevel=.8, shadow=False)
    # a glint crossing it
    x = 13 + f * 9
    if not back:
        g.stroke([(x + 5, 6 + dy), (x, 13 + dy)], "#ffffff", 110, smooth=False)
    return g, 22.5 + dy


def face_back(f):
    g, y = _blank(f, VELVET, back=True)
    for k in range(4):
        r = 13 - k * 3
        g.stroke([(24, y - r * 1.15), (24 + r * .72, y), (24, y + r * 1.15), (24 - r * .72, y), (24, y - r * 1.15)], HOT if k % 2 == 0 else "#f4607a", smooth=False)
    g.part(g.ell(24, y, 4.4, 3), CARD, "round")
    g.part(g.ell(24 + (0, 1, -1)[f], y, 1.9), RED, "round", shadow=False)
    return g.image()


def glass_table(f):
    g, y = _blank(f, GLASS)
    g.part(g.poly([(15.6, y - 4), (20, y - 10), (28, y - 10), (32.4, y - 4), (24, y + 12)]), GLASS, "bevel", bevel=3, bias=.8)
    for q in ([(15.6, y - 4), (32.4, y - 4)], [(20, y - 10), (21, y - 4), (24, y + 11)], [(28, y - 10), (27, y - 4), (24, y + 11)]):
        g.stroke(q, "#2a7ca8", smooth=False)
    g.stroke([(27, y - 9), (24, y - 3), (28, y + 1), (23, y + 6), (24, y + 11)], "#ffffff", smooth=False)
    g.stroke([(28, y + 1), (31, y)], "#ffffff", smooth=False)
    return g.image()


def loaded_dice(f):
    g, y = _blank(f, SILK)
    die(g, 24, y - 1, 9, 0)
    for s in (-1, 1):
        for k in range(5):
            t = k / 4
            x, yy = 24 + s * (12 - 24 * t), y - 12 + 25 * t
            g.part(g.ring(x, yy, 2, 1.3, ry=1.5), SILVER if (k + f) % 3 else BRASS, "round", shadow=True)
    return g.image()


def double_nothing(f):
    g, y = _blank(f, VELVET)
    # a chest, open, over a bomb
    g.part(g.poly([(16, y - 9), (19, y - 13), (29, y - 13), (32, y - 9), (32, y - 1), (16, y - 1)]), OAK, "bevel", bevel=1.6, bias=.4)
    g.part(g.poly([(16, y - 8), (32, y - 8), (32, y - 5.6), (16, y - 5.6)]), BRASS, "bevel", bevel=1, shadow=False)
    g.part(g.ell(24, y - 6, 2.2), BRASS, "round", bias=1)
    g.stroke([(13.6, y + 1), (34, y + 1)], HOT, smooth=False)
    g.part(g.ell(23, y + 9, 6.2), BLACK, "round", gain=1.4, bias=.2)
    g.part(g.limb([(27, y + 5), (30, y + 2.6)], [2.4, 1.4], smooth=False), OAK, "round", bias=1)
    g.halo(31, y + 3, 4, "#ffd84e", 180)
    g.dots([(31, y + 2), (31 + (f == 1), y + 3), (30, y + 1 + (f == 2))], "#ffffff")
    return g.image()


def short_stack(f):
    g, y = _blank(f, EMERALD)
    for k, (dx, m) in enumerate(((0, RED), (1.4, BLACK), (-1, RED), (.6, BLACK), (0, RED))):
        yy = y + 10 - k * 3.6
        g.part(g.ell(24 + dx, yy + 1.6, 7.4, 3), m, "round", bias=-.6)
        g.part(g.ell(24 + dx, yy, 7.4, 3), m, "round", bias=.5)
        for a in (30, 90, 150):
            g.px(24 + dx + math.cos(math.radians(a)) * 7, yy + 2 + math.sin(math.radians(a)) * 2, "#ffffff")
    for k, (x, yy) in enumerate(((15.6, y - 9), (32, y - 11), (24, y - 13))):
        g.part(g.ell(x, yy + (f == k), 3, 1.4 + k * .4), BRASS, "round", bias=.6)
    return g.image()


def high_tide(f):
    g, y = _blank(f, WATER)
    sh = g.poly([(14, y + 14), (14, y + 3), (17, y - 5), (23, y - 11), (30, y - 9.4), (33, y - 4), (30, y - 1.4), (28, y - 4.6), (24.4, y - 3.4), (24.6, y + 3), (29, y + 6), (34, y + 6), (34, y + 14)], smooth=False)
    g.part(sh, WATER, "bevel", bevel=4, bias=.8)
    g.stroke([(15, y + 2), (18, y - 5), (23, y - 10), (29, y - 9), (32, y - 5)], "#ffffff")
    for x, yy in ((28 + f, y - 13), (33, y - 1 + f), (17, y - 9 - f), (31, y + 2)):
        g.dots([(x, yy)], "#ffffff")
    g.stroke([(16, y + 9), (22, y + 7.4), (28, y + 9.6), (33, y + 8.4)], "#c0f6ff")
    return g.image()


def joker(f):
    g, y = _blank(f, VIOLET)
    for s, m in ((-1, RED), (1, EMERALD), (0, BRASS)):
        t = (f - 1) * 1.2
        pts = [(24 + s * 3, y - 2), (24 + s * 8, y - 9), (24 + s * 10.4, y - 3 + t * s)] if s else [(24, y - 3), (24 + t, y - 9), (24 + t * 2, y - 13)]
        g.part(g.limb(pts, [8, 5.4, 2]), m, "round", gain=1.2)
        g.part(g.ell(pts[-1][0], pts[-1][1] + (1 if s else -.4), 1.9), BRASS, "round", bias=1)
    g.part(g.ell(24, y + 4, 7.4, 8), CARD, "round", bias=.6)
    for s, c in ((-1, "#ffb81c"), (1, "#f02848")):
        g.dots([(23.5 + s * 3, y + 2), (23.5 + s * 3, y + 3), (23.5 + s * 4, y + 2)], c)
        g.dots([(23.5 + s * 2, y), (23.5 + s * 4, y - 1), (23.5 + s * 3, y - 1)], "#241020")
    g.stroke([(18, y + 5), (20, y + 8), (24, y + 9.4), (28, y + 8), (29.6, y + 5)], "#a0102c")
    g.stroke([(20, y + 7), (24, y + 8.2), (28, y + 7)], "#ffffff")
    return g.image()


def blackjack(f):
    g, y = _blank(f, EMERALD)
    card(g, 20, y - 1, -14, "spade", w=12, h=18, small=False)
    card(g, 28, y + 1, 12, "heart", w=12, h=18, small=False)
    for x, rows in ((19, ("###", "  #", "###", "#  ", "###")), (27, (" # ", "## ", " # ", " # ", "###"))):
        for j, row in enumerate(rows):
            for i, q in enumerate(row):
                if q == "#":
                    g.px(x + i, math.floor(y) + 11 + j, HOT)
    return g.image()


def court(f):
    g, y = _blank(f, SILK)
    g.part(g.poly([(15.6, y - 6), (24, y - 9), (32.4, y - 6), (32, y + 4), (24, y + 13), (16, y + 4)]), RED, "bevel", bevel=2.4, bias=.2)
    g.part(g.poly([(24, y - 8), (32, y - 5.4), (31.4, y + 4), (24, y + 12)]), CARD, "flat", line=False, shadow=False)
    pip(g, 19.6, y + 1, "heart", HOT)
    pip(g, 28, y + 1, "spade", PIP_BLACK)
    g.part(g.poly([(17, y - 7), (16, y - 13), (20, y - 10), (24, y - 14.6), (28, y - 10), (32, y - 13), (31, y - 7)]), BRASS, "bevel", bevel=1.4, bias=.4)
    for x in (16, 24, 32):
        g.px(x - .5, y - 13 - (x == 24) + (f == 1), "#ffffff")
    return g.image()


def quick_shuffle(f):
    g, y = _blank(f, OAK)
    for k in range(3):
        a = math.radians(k * 120 + f * 40 - 60)
        card(g, 24 + math.cos(a) * 6.4, y + math.sin(a) * 7.4, k * 120 + f * 40 + 30, ORDER[k], w=8, h=12, back=k == 2)
    for s in (0, 1):
        a0 = math.radians(s * 180 + f * 25)
        pts = [(24 + math.cos(a0 + t * .3) * 9.6, y + math.sin(a0 + t * .3) * 13.6) for t in range(8)]
        g.stroke(pts, HOT)
        g.part(g.ell(*pts[-1], 1.8), BRASS, "round", bias=1.4)
    return g.image()


def blind_bet(f):
    g, y = _blank(f, BLACK)
    g.part(g.poly([(13.6, y), (18, y - 5.4), (24, y - 7.4), (30, y - 5.4), (34.4, y), (30, y + 5.4), (24, y + 7.4), (18, y + 5.4)], smooth=True), CARD, "round", bias=.2)
    g.part(g.ell(24, y, 4.8), VIOLET, "round", bias=.6)
    g.part(g.limb([(13, y - 4), (24, y - 1), (35, y - 4.4)], [5.4, 7, 5.4]), VELVET, "round", gain=1.2)
    g.crease([(14, y - 2), (24, y + 1), (34, y - 2.4)], -1)
    for k in range(5):
        x = 16 + k * 4
        g.stroke([(x, y + 7 - abs(k - 2)), (x + (k - 2) * .8, y + 11 - abs(k - 2) + (k + f) % 2)], HOT, smooth=False)
    pip(g, 24, y - 12, "spade", "#9a6cff", small=True)
    return g.image()


FACES = [glass_table, loaded_dice, double_nothing, short_stack, high_tide, joker, blackjack, court, quick_shuffle, blind_bet]


# ---- who sits at it ----

def court_card(f, strike=False):
    """A knave out of the pack: a card with a face, a helmet and a halberd, running on thin legs."""
    g = Figure(48, 48)
    y = (0, -2, 0)[f] if not strike else 0
    st = (0, 4, -4)[f] if not strike else 5
    g.shadow_on_floor(24, 45.6, 10, 2, 100)
    for s in (-1, 1):
        k = st * s
        g.part(g.limb([(24 + s * 4, 34 + y), (24 + s * 5 + k * .4, 39 + y * .5), (24 + s * 5 + k, 44 - max(0, -k) * .5)], [3, 2.6, 2.4]), SILK, "round", bias=.4)
        g.part(g.ell(25 + s * 5 + k, 44.4 - max(0, -k) * .5, 3, 1.7), RED, "round")
    lean = 9 if strike else (0, 3, -3)[f]
    # its halberd
    hx, hy = (36, 26 + y) if not strike else (38, 25)
    a = math.radians(-78 if not strike else -18)
    x0, y0, x1, y1 = hx - math.cos(a) * 12, hy - math.sin(a) * 12, hx + math.cos(a) * 17, hy + math.sin(a) * 17
    if strike:
        (x0, y0, x1, y1) = (20, 31, 44, 23)
    g.part(g.limb([(x0, y0), (x1, y1)], 2.2, smooth=False), OAK, "round", bias=.8)
    n = (-(y1 - y0), x1 - x0)
    ll = math.hypot(*n)
    n = (n[0] / ll, n[1] / ll)
    d = ((x1 - x0) / ll, (y1 - y0) / ll)
    at = lambda u, v: (x1 + d[0] * u + n[0] * v, y1 + d[1] * u + n[1] * v)
    g.part(g.poly([at(-5, 1), at(-7, 6.6), at(-1, 7.4), at(0, 1)]), SILVER, "bevel", bevel=1.4)
    g.part(g.poly([at(-4, -1), at(-3, -4.6), at(-1, -1)]), SILVER, "bevel", bevel=1)
    g.part(g.poly([at(-1, -1.4), at(4.4 if not strike else 3, 0), at(-1, 1.4)]), SILVER, "round", bias=.6)
    card(g, 23, 23 + y, lean, "heart", w=21, h=28, small=False)
    t = math.radians(lean)
    g.part(g.poly([(23 + math.cos(t) * u - math.sin(t) * v, 23 + y + math.sin(t) * u + math.cos(t) * v) for u, v in ((-8.6, 2), (8.6, 2), (8.6, 12.2), (-8.6, 12.2))]), RED, "flat", shadow=False, line=False, bias=-.2)
    for k in range(3):
        pip(g, 23 - math.sin(t) * 7 + (k - 1) * 5, 23 + y + 7 + (k - 1) * math.sin(t) * 5, ("spade", "heart", "spade")[k], HOT, small=True)
    # its face: a visor, two lights in it
    fx, fy = 23 + math.sin(t) * 4, 17.4 + y
    g.part(g.poly([(fx - 7, fy - 5), (fx, fy - 9), (fx + 7, fy - 5), (fx + 6.4, fy + 4), (fx, fy + 7), (fx - 6.4, fy + 4)]), SILVER, "bevel", bevel=2, bias=.1)
    g.stroke([(fx - 5, fy - .5), (fx + 4, fy - .5)], "#1a1024", smooth=False)
    g.stroke([(fx - 4, fy + .5), (fx + 3, fy + .5)], "#1a1024", smooth=False)
    for s in (-1, 1):
        g.dots([(fx - .5 + s * 2.6, fy - .5), (fx - .5 + s * 2.6, fy + .5)], "#ff5a5a")
        g.halo(fx - .5 + s * 2.6, fy, 2, "#ff5a5a", 120)
    for k in range(3):
        g.part(g.limb([(fx, fy - 8), (fx - 4 - k * 2, fy - 12 - k), (fx - 9 - k, fy - 9 + k * 3 + (f == 1))], [2.4, 3.4, 1]), RED, "round", bias=.4, shadow=False)
    g.part(g.limb([(14, 24 + y), (10, 28 + y), (13, 31 + y)], [3.4, 3, 2.8]), SILK, "round", bias=.4)
    g.part(g.limb([(32, 24 + y), (35, 27 + y), (hx - 1, hy)], [3.4, 3, 3.4]), SILK, "round", bias=.4)
    return g.image()


def chip_tower(f):
    """What the last player lost: chips by the stack, a lit candle on the tallest and a die."""
    g = Figure(48, 48)
    g.shadow_on_floor(24, 44.6, 18, 2.8, 110)
    for x, y0, n, mats in ((13, 41, 4, (BLACK, EMERALD)), (34, 41.6, 6, (EMERALD, BRASS)), (23, 43, 9, (RED, CARD))):
        for k in range(n):
            m = mats[k % 2]
            y = y0 - k * 3.1
            wob = math.sin(k * 2.1 + x) * .8
            g.part(g.ell(x + wob, y + 1.4, 7.6, 3), m, "round", bias=-.9)
            g.part(g.ell(x + wob, y, 7.6, 3), m, "round", bias=.4, line=False)
            for a in (28, 72, 108, 152):
                g.px(x + wob + math.cos(math.radians(a)) * 7.4 - .5, y + 1.4 + math.sin(math.radians(a)) * 2.2, "#fff4d8" if m is not CARD else "#c41c30")
    die(g, 13, 25, 5.4, 1)
    g.part(g.limb([(23, 17), (23, 9)], 3.6, smooth=False), CARD, "round")
    g.dots([(21, 11), (21, 12), (24, 13), (24, 14)], "#ffffff")
    w = (0, .8, -.7)[f % 3]
    g.halo(22.5, 5, 9, "#ffd84e", 120)
    g.part(g.poly([(21, 8), (20.8, 5), (23 + w, 0), (25, 5), (24.6, 8.4)], smooth=True), FLAME, "round", bias=.5, shadow=False, line=False)
    g.dots([(22.5, 6), (22.5, 7)], "#ffffff")
    x, y = ((34, 20), (30, 30), (18, 27))[f % 3]
    g.dots([(x, y), (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)], "#ffffff")
    return g.image()


def deck_icon():
    """Mirabel's Marked Deck, the white bag (16x16): three cards off the top, one of them marked."""
    g = Figure(16, 16)
    card(g, 4.8, 8.6, -24, "club", w=7, h=11, back=True)
    card(g, 11.4, 8.4, 22, "spade", w=7, h=11, dark=True)
    card(g, 8, 7.6, -2, "heart", w=8, h=12, small=False)
    g.part(g.limb([(2.4, 13.4), (8, 15), (13.6, 13.4)], 2.4), BRASS, "round", bias=.4)
    g.dots([(5, 3), (13, 5)], "#ffffff")
    g.px(13, 4, "#9a6cff")
    return g.image()


# ---- the table ----

N = TILE * SPAN


def _suit_mask(x0, y0, suit, k):
    """Where a suit, `k` pixels a cell, covers the picture, wrapped."""
    m = np.zeros((N, N), bool)
    rows = SUITS[suit]
    w = len(rows[0])
    for j, row in enumerate(rows):
        for i, q in enumerate(row):
            if q == "#":
                for dy in range(k):
                    for dx in range(k):
                        m[(y0 + (j * k) - 5 * k // 2 + dy) % N, (x0 + (i * k) - w * k // 2 + dx) % N] = True
    return m


def _nap(seed, cols, by=.9):
    """Cloth: fine, combed one way."""
    rnd = np.random.default_rng(seed)
    v = ndimage.gaussian_filter(rnd.random((N, N)), (.4, 1.5), mode="wrap")
    v = (v - v.mean()) / v.std()
    big = ndimage.gaussian_filter(rnd.random((N, N)), 9, mode="wrap")
    big = (big - big.mean()) / big.std()
    c = [np.array(rgb(q), float) for q in cols]
    lev = np.clip(np.round(1.4 + v * by * .55 + big * .35), 0, len(c) - 1).astype(int)
    out = np.zeros((N, N, 3))
    for i, q in enumerate(c):
        out[lev == i] = q
    return out


def felt():
    """The table's felt: deep emerald, its damask of suits pressed into the nap."""
    out = _nap(91, ("#0c4630", "#11583c", "#176a48", "#1f7e56"))
    for (x, y, s) in ((16, 16, "spade"), (48, 16, "heart"), (16, 48, "diamond"), (48, 48, "club")):
        m = _suit_mask(x, y, s, 3)
        out[m] = out[m] * .8 + np.array(rgb("#38a878"), float) * .24
        edge = m & ~np.roll(m, (1, 1), (0, 1))
        out[edge] = out[edge] * .5 + np.array(rgb("#5cd09c"), float) * .5
        low = m & ~np.roll(m, (-1, -1), (0, 1))
        out[low] = rgb("#0a3c28")
    for y in range(N):
        for x in range(N):
            # a lattice of stitching between them
            if (x + y) % 32 == 0 or (x - y) % 32 == 0:
                if (x // 2) % 2 == 0:
                    out[y, x] = rgb("#2c9468")
    return _cut(out)


def rim():
    """The rail: polished mahogany, a line of brass studs along it."""
    rnd = np.random.default_rng(92)
    v = ndimage.gaussian_filter(rnd.random((N, N)), (1, 9), mode="wrap")
    v = (v - v.mean()) / v.std()
    c = [np.array(rgb(q), float) for q in ("#38100c", "#5a1c12", "#7c2c1a", "#a04426", "#c8683c")]
    out = np.zeros((N, N, 3))
    for y in range(N):
        for x in range(N):
            q = y % 16
            lift = 1.2 if q < 3 else -.9 if q > 12 else 0
            out[y, x] = c[int(np.clip(round(2 + v[y, x] * .8 + lift), 0, 4))]
            if q == 15:
                out[y, x] = rgb("#1c0606")
            elif q == 1:
                out[y, x] = np.minimum(255, out[y, x] * 1.25)
            dx, dy = x % 16 - 7.5, q - 7.5
            d = math.hypot(dx, dy)
            if d < 3.2:
                out[y, x] = rgb("#fff4c0" if dx + dy < -2 else "#ffd05a" if dx + dy < 1 else "#b8741c")
            elif d < 4.2:
                out[y, x] = rgb("#2a0a08")
    return _cut(out)


def inlay():
    """The lines of the game, gold thread on darker cloth."""
    out = _nap(93, ("#0a3626", "#0d4430", "#12543a"))
    for y in range(N):
        for x in range(N):
            u, v = x % 16 - 7.5, y % 16 - 7.5
            d = abs(u) + abs(v)
            if 5.4 < d < 7.6 or d < 2:
                out[y, x] = rgb("#ffe48a" if u + v < 0 else "#e8a838")
            elif 7.6 <= d < 8.6:
                out[y, x] = rgb("#8a5414")
    return _cut(out)


def _lacquer(seed, cols, line, hi):
    """A pocket of the great wheel: lacquer, deep and wet, a fine gold rule through it."""
    out, v = _liquid(seed, cols, stretch=(3, 8), k=6, base=1.6)
    for y in range(N):
        for x in range(N):
            q = (x + y) % 32
            if q == 0:
                out[y, x] = rgb(line)
            elif q in (1, 2):
                out[y, x] = out[y, x] * .7
            elif q in (12, 13) and (x - y) % 64 < 40:
                out[y, x] = out[y, x] * .55 + np.array(rgb(hi), float) * .45
    return _cut(out)


def lucky():
    """The pocket the ball is dropping into: gold, and shining."""
    out, v = _liquid(96, ("#d8901c", "#f4b83a", "#ffd860", "#fff0a0", "#ffffff"), stretch=(3, 7), k=9, base=1.8)
    for x0, y0 in ((8, 8), (40, 8), (24, 40), (56, 40)):
        for r in range(1, 6):
            for dx, dy in ((r, 0), (-r, 0), (0, r), (0, -r)):
                out[(y0 + dy) % N, (x0 + dx) % N] = rgb("#ffffff")
        out[y0, x0] = rgb("#ffffff")
    return _cut(out)


def burning():
    """A lost stake: the lacquer going up."""
    out, v = _liquid(97, ("#2a060c", "#54100f", "#8c2010", "#cc4a14", "#f88a24", "#ffd85a"), stretch=(2.4, 6), k=13, base=1.7)
    return _cut(out)


def sliding():
    """Felt running: a cell the same everywhere, so it can flow (<Animate>): chevrons the way it goes."""
    out = np.zeros((N, N, 3))
    for y in range(N):
        for x in range(N):
            u, v = x % 16, y % 16
            q = (v + abs(u - 7.5)) % 16
            c = "#c0f6ff" if q < 2 else "#58ccf0" if q < 4 else "#1c8cc8" if q < 6 else "#14607c" if q < 8 else "#115a58" if (u * 7 + v * 3) % 5 else "#167064"
            out[y, x] = rgb(c)
    return _cut(out)


def tiles():
    """ground name -> its picture's tiles, row by row"""
    return {"Table Felt": felt(), "Table Rail": rim(), "Table Inlay": inlay(),
            "Wheel Red": _lacquer(94, ("#5c0a18", "#8c1424", "#b82034", "#dc3a48"), "#ffd05a", "#ff9c94"),
            "Wheel Black": _lacquer(95, ("#0c0a14", "#16121e", "#241e30", "#383048"), "#ffd05a", "#8c80b4"),
            "Lucky Pocket": lucky(), "Burning Stake": burning(), "Sliding Felt": sliding()}


def kit_rows():
    """Everything else, for a look at it."""
    return [[face_back(0)] + [c(0) for c in FACES[:5]], [c(0) for c in FACES[5:]] + [face_back(1)], [court_card(f) for f in range(3)] + [court_card(0, True)], [chip_tower(f) for f in range(3)] + [deck_icon()]]
