"""The Elder Tomb, the Elder Manor, the Elder Beach Zone, Elder Davy Jones' Locker and the Elder Ocean Trench:
everything in them but their bosses."""
import math

import numpy as np
from PIL import Image

from realm2.drawn.lands1 import claw
from realm2.drawn.lands2 import bandaged, chest

from .mob import *  # noqa: F401,F403
from .mob import along, Looks, Man, S, W
from .mobs1 import NAVYC, bandana, bicorne

LOOKS = Looks()


def turned(img, mat):
    """A picture cut in another stuff: its shades in one material's."""
    a = np.array(img).astype(float); on = a[..., 3] > 0
    v = (a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11) / 255
    r = np.array(mat, float); q = np.clip(v ** .8 * 5.4, 0, 5).round().astype(int)
    out = a.copy(); out[..., :3] = np.where(on[..., None], r[q], a[..., :3])
    return Image.fromarray(out.astype("uint8"), "RGBA")


# ---- the Tomb: the three gods' temple

BLACKFUR = ramp("#04040a", "#101020", "#20203a", "#383860", "#6464a0", "#b8b8e8")
TOMBST = ramp("#2c1c0c", "#745428", "#ac8444", "#d8b470", "#f4dca8", "#ffffff")
LAPIS = ramp("#040a30", "#0c2070", "#1c40b4", "#3c6cec", "#88b0ff", "#e0ecff")
TURQ = ramp("#02242c", "#0c5c64", "#1c9c98", "#48d4bc", "#a4f8dc", "#ffffff")


def collar(g, b, w=8.0):
    c, l = b.cx, b.lean
    for k, m in ((0, GOLD), (2.4, LAPIS)):
        g.part(g.poly([(c - w + k + l, b.sy - 3), (c + w - k + l, b.sy - 3), (c + w - 2 - k + l, b.sy + 4 - k * .5), (c + l, b.sy + 6.6 - k * .7), (c - w + 2 + k + l, b.sy + 4 - k * .5)]), m, "bevel", bevel=1.2, bias=.2)


def kilt(g, b, mat=CLOTH, apron=GOLD, y=40.0):
    c, s = b.cx, b.s
    g.part(g.poly([(c - 6.4, 29), (c + 6.4, 29), (c + 9 + s * .5, y), (c - 9 + s * .5, y)]), mat, "bevel", bevel=2, bias=.1)
    for q in (-5, 5):
        g.crease([(c + q * .7, 31), (c + q * 1.4 + s * .5, y - 1)], -1)
    g.part(g.poly([(c - 2.4, 30), (c + 3, 30), (c + 4 + s * .4, y + 2), (c - 2.6 + s * .4, y + 2)]), apron, "bevel", bevel=1.2, bias=.1)
    b.belt(LAPIS, GOLD, 30, 6.8)


def nemes(g, x, y, mat=LAPIS, k=1.0):
    g.part(g.poly([(x - 8 * k, y + 11 * k), (x - 9.4 * k, y - 2 * k), (x - 5 * k, y - 8 * k), (x + 6 * k, y - 8 * k), (x + 10 * k, y - 2 * k), (x + 9 * k, y + 10 * k), (x + 5 * k, y + 6 * k), (x - 4 * k, y + 6 * k)]), mat, "bevel", bevel=2.4, bias=.1)
    for q in (-3, 1, 5, 9):
        g.stroke([(x - 9 * k, y + q * k), (x - 6 * k, y + q * k)], "#ffe898", smooth=False); g.stroke([(x + 7 * k, y + q * k), (x + 9 * k, y + q * k)], "#ffe898", smooth=False)


def jackalhead(g, x, y, mat, hit=False, k=1.0, eye="#fcd040"):
    for d, b_ in ((-3.6, -.3), (1.4, .3)):
        g.part(g.poly([(x + (d - 2.4) * k, y - 3 * k), (x + (d - 1) * k, y - 15 * k), (x + (d + 3) * k, y - 4 * k)]), mat, "bevel", bevel=1.4, bias=b_); g.part(g.poly([(x + (d - 1) * k, y - 4 * k), (x + (d - .6) * k, y - 11 * k), (x + (d + 1.6) * k, y - 4 * k)]), CRIMSON, "flat", bias=-.4, line=False, shadow=False)
    j = 3 * k if hit else 0
    if j:
        g.part(g.poly([(x + 2 * k, y + 2 * k), (x + 11 * k, y + 2 * k), (x + 9 * k, y + 4 * k + j), (x + 2 * k, y + 4 * k + j)]), CRIMSON, "flat", bias=-1.2)
    g.part(g.poly([(x - 3 * k, y + 1 * k), (x + 3 * k, y + 3 * k + j * .6), (x + 10 * k, y + 2.6 * k + j), (x + 8 * k, y + 4.8 * k + j), (x + 1 * k, y + 6 * k + j * .5), (x - 4 * k, y + 5 * k)]), mat, "bevel", bevel=1.2, bias=0)
    g.part(g.poly([(x - 6 * k, y), (x - 4 * k, y - 5 * k), (x + 2 * k, y - 5.6 * k), (x + 6 * k, y - 2.4 * k), (x + 13 * k, y - .4 * k), (x + 13 * k, y + 2 * k), (x + 4 * k, y + 3 * k), (x - 4 * k, y + 4 * k)]), mat, "round", bias=.4)
    g.stroke([(x, y - 2 * k), (x + 5 * k, y - 1 * k), (x - 2 * k, y)], "#f0bc44", smooth=False); lit(g, x + 1 * k, y - 2 * k, eye, 2, 2); g.dots([(x + 12.6 * k, y - .4 * k), (x + 12.6 * k, y + .6 * k)], INK)
    if hit:
        for q in (6, 9):
            g.part(g.poly([(x + (q - 1) * k, y + 2.4 * k), (x + (q + 1) * k, y + 2.4 * k), (x + q * k, y + 5 * k)]), BONE, "flat", bias=1.4, line=False, shadow=False)


def khopesh(g, x, y, a, ln=22.0, mat=BRONZE):
    P = along(x, y, a); g.part(g.limb([P(-4, 0), P(8, 0)], 2.4, smooth=False), LAPIS, "round")
    g.part(g.poly([P(7, -1.4), P(11, -1.6), P(15, -5), P(ln, -4.4), P(ln + 3, 1), P(ln - 1, 3), P(ln - 3, -.6), P(16, -1), P(12, 1.8), P(7, 1.4)]), mat, "bevel", bevel=1.4, bias=.5)


def jackal(p, kind="warrior"):
    """Anubis's sons, by rank: the spear, the shield and khopesh, the two knives."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, {"warrior": 1, "veteran": 1.08, "assassin": .94}[kind], 2)
    m = {"warrior": BLACKFUR, "veteran": BLACKFUR, "assassin": GREY}[kind]
    if kind == "assassin":
        b.cape(CRIMSON, 11, 41, -.5)
    b.legs(m, GOLD, 5.6)
    l = b.at(-1, -3, 10)
    b.arm(-1, m, l, m, 5)
    if kind == "assassin":
        khopesh(g, l[0], l[1], 210, 16)
    b.torso(m, 7.8, 5.2)
    kilt(g, b, {"warrior": CLOTH, "veteran": LAPIS, "assassin": CRIMSON}[kind]); collar(g, b)
    if kind == "veteran":
        g.part(g.poly([(l[0] - 7, l[1] + 9), (l[0] - 7, l[1] - 6), (l[0] - 3, l[1] - 11), (l[0] + 3, l[1] - 11), (l[0] + 6, l[1] - 6), (l[0] + 6, l[1] + 9)]), TOMBST, "bevel", bevel=2, bias=0); g.part(g.ell(l[0] - .5, l[1] - 1, 4.4, 2.6), LAPIS, "round", bias=.3); g.px(l[0] - 1, l[1] - 1, "#ffffff")
    jackalhead(g, b.hx - 1, b.hy + 2, m, hit)
    if kind == "warrior":
        def tool(x, y, a):
            P = along(x, y, a); g.part(g.limb([P(-15, 0), P(20, 0)], 2, smooth=False), WOOD, "round"); g.part(g.poly([P(18, -1), P(21, -4), P(30, 0), P(21, 4), P(18, 1)]), BRONZE, "bevel", bevel=1.4, bias=.5); g.part(g.limb([P(17, 1), P(14, 5), P(9, 6)], [2.4, 2, .8]), RED, "round")
    else:
        def tool(x, y, a):
            khopesh(g, x, y, a, 24 if kind == "veteran" else 17)
    if hit:
        if kind == "warrior":
            tool(48, 23, 90)
        else:
            tool(45, 23, 86); swipe(g, 48 - 4 * (kind == "assassin"), 24, 27, YELLOW, -66, 34, 6, .2)
        b.arm(1, m, (45, 23), m, 5.2)
    else:
        h = b.at(1, 5, 8); tool(h[0], h[1], 6 if kind == "warrior" else 26); b.arm(1, m, h, m, 5.2)
        for q in (-1, 1):
            g.dots([(h[0] - 2, h[1] - 3), (h[0] - 1, h[1] - 3), (h[0], h[1] - 4)], "#f0bc44")
    return g.image()


@large
def jackal_lord(p):
    """The one the others kneel to: scales in one hand, judgement in the other."""
    g = big(p == 3); hit = p == 3; b = Man(g, p, 21, 1.1, 2)
    b.cape(LAPIS, 13, 43, -.2); b.legs(BLACKFUR, GOLD, 5.8)
    l = b.at(-1, -5, 6); b.arm(-1, BLACKFUR, l, BLACKFUR, 5.2, elbow=b.at(-1, -5, 10))
    b.torso(BLACKFUR, 8, 5.4); kilt(g, b, CLOTH, GOLD, 41); collar(g, b, 9)
    for d in (-1, 1):
        q = b.at(d, 0, -1); g.part(g.poly([(q[0] - 5, q[1] + 2), (q[0] - 3, q[1] - 4), (q[0] + 4, q[1] - 4), (q[0] + 5, q[1] + 2)]), GOLD, "bevel", bevel=1.4, bias=.3); g.part(g.ell(q[0], q[1] - 1, 1.6), TURQ, "round", bias=.6)
    g.part(g.limb([l, (l[0], l[1] - 5)], 1.4, smooth=False), GOLD, "round"); g.part(g.limb([(l[0] - 6, l[1] - 5 - b.s * .5), (l[0] + 6, l[1] - 5 + b.s * .5)], 1.4, smooth=False), GOLD, "round")     # the scales
    for d in (-1, 1):
        x, y = l[0] + d * 6, l[1] - 5 + d * b.s * .5; g.stroke([(x, y), (x - 2.4, y + 7)], "#ffe898", smooth=False); g.stroke([(x, y), (x + 2.4, y + 7)], "#ffe898", smooth=False); g.part(g.poly([(x - 3.4, y + 7), (x + 3.4, y + 7), (x + 1.6, y + 9.4), (x - 1.6, y + 9.4)]), GOLD, "bevel", bevel=1, bias=.3)
        if d < 0:
            g.part(g.ell(x, y + 5.6, 2, 1.8), RED, "round", bias=.4)
        else:
            g.part(g.poly([(x, y + 1), (x + 1.6, y + 4), (x, y + 7), (x - 1.4, y + 4)]), WHITE, "bevel", bevel=.9)
    x, y = b.hx - 1, b.hy + 2
    nemes(g, x - 1, y - 1, LAPIS, .92); jackalhead(g, x, y, BLACKFUR, hit, .96, "#ff5c3c")
    g.part(g.poly([(x - 6, y - 4), (x - 1, y - 6), (x + 4, y - 4.4), (x + 4, y - 2.8), (x - 1, y - 4), (x - 6, y - 2)]), GOLD, "bevel", bevel=1, bias=.4)

    def tool(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-15, 0), P(20, 0)], 2.2, smooth=False), GOLD, "round")
        g.part(g.poly([P(18, -3), P(22, -5), P(27, -2), P(29, 4), P(25, 3), P(22, 6), P(20, 2), P(17, 2)]), BLACKFUR, "bevel", bevel=1.4, bias=.8); g.dots([P(23, 0)], "#ff5c3c")
        for q in (-9, 0, 9, 15):
            g.part(g.ell(*P(q, 0), 1.7), LAPIS, "round", bias=.3)
    if hit:
        tool(46, 25, 78); b.arm(1, BLACKFUR, (46, 25), BLACKFUR, 5.4); g.halo(80, 20, 12, "#48d4bc", 120)
        g.part(g.ring(80, 20, 9, 1.8), TURQ, "round", bias=.4); g.part(g.poly([(71, 20), (80, 15), (89, 20), (80, 25)]), GOLD, "bevel", bevel=1.4, bias=.4); g.part(g.ell(80, 20, 3), LAPIS, "round", bias=.5); g.px(79, 19, "#ffffff")
    else:
        h = b.at(1, 6, 8); tool(h[0], h[1], 3); b.arm(1, BLACKFUR, h, BLACKFUR, 5.4)
    return g.image()


def bloated_mummy(p):
    """Badly embalmed. Full of scarabs."""
    g, s, q = fig(), (0, 1.6, -1.6, 0)[p], (0, .8, 0, 2)[p]; hit = p == 3
    floor(g, 24, 16)
    for d in (-1, 1):
        x = 24 + d * 7 + s * d; bandaged(g, (24 + d * 6, 36), (x, 44.6), 9, 7, 3, -.3 * (d < 0)); g.part(g.poly([(x - 3, 43), (x + 3, 43), (x + 5, 45.6), (x - 3, 45.6)]), LINEN, "bevel", bevel=1.2)
    bandaged(g, (12, 20), (5, 30), 7, 6, 3, -.4); g.part(g.ell(5, 31, 3), MUMMY, "round")
    g.part(g.ell(24, 28, 15.4 + q, 13.6 + q * .6), LINEN, "round", bias=0)
    for y in (18, 22, 27, 32, 37):
        w = 15.4 * math.sqrt(max(0, 1 - ((y - 28) / 13.6) ** 2)) + q; g.crease([(24 - w, y + 1), (24, y + 3), (24 + w, y)], -2)
    g.part(g.poly([(17, 25), (24, 23 - q), (32, 26), (31, 33), (25, 36 + q), (18, 33)]), DARK, "flat", bias=0)
    for x, y in ((20, 28), (25, 31), (29, 28), (24, 26)):
        g.part(g.ell(x, y + (p % 2), 2.2, 1.8), TURQ, "round", bias=.1); g.stroke([(x, y - 1), (x, y + 1)], "#02242c", smooth=False)
    bandaged(g, (24.6, 4), (25, 16), 12, 12, 4, .3)
    g.part(g.poly([(21, 8), (31, 8), (31, 12), (21, 12)]), DARK, "flat"); lit(g, 23, 9, "#ff5c3c", 2, 2); lit(g, 28, 9, "#ff5c3c", 2, 2)
    g.part(g.limb([(19, 5), (13, 3), (9, 8)], [2.4, 2, 1]), LINEN, "round", bias=-.1)
    bandaged(g, (37, 20), (43, 29 - hit * 12), 7, 6, 3, .1); g.part(g.ell(43, 30 - hit * 14, 3), MUMMY, "round", bias=.3)
    return g.image()


def scarab(p):
    """Lapis and gold, and it bites."""
    g, s = fig(), (0, 1.8, -1.8, 0)[p]; hit = p == 3; floor(g, 23, 16)
    for d in (-1, 1):
        for i in range(3):
            q = math.sin(p * 2 + i * 2 + d) * 2; x = 14 + i * 8; g.part(g.limb([(x, 36), (x - 2 + q + d * 3, 31 if d < 0 else 40), (x - 4 + q * 1.4 + d * 4, 45 if d > 0 else 42)], [2.6, 2.4, 1], smooth=False), BLACKFUR, "round", bias=.1 - .4 * (d < 0))
    if hit:
        for d in (-1, 1):
            wing(g, 22, 24, -50 + d * 26, 26, 10, SKY, "#1c9c98")
    g.part(g.ell(20, 32, 15, 11.4), LAPIS, "round", bias=.1, gain=1.2)
    g.crease([(7, 30), (18, 25), (31, 23)], -2); g.stroke([(8, 38), (20, 41), (31, 38)], "#f0bc44", smooth=False)
    for x, y in ((14, 30), (22, 33), (17, 36)):
        g.part(g.ell(x, y, 1.6), GOLD, "round", bias=.4, line=False)
    g.part(g.ell(32, 32, 7, 8.4), TURQ, "round", bias=.2); g.crease([(29, 26), (28, 32), (30, 39)], -1)
    g.part(g.ell(38.6, 34, 5, 5), BLACKFUR, "round", bias=.4); lit(g, 39, 32, "#ff5c3c", 2, 2)
    for d in (-1, 1):
        g.part(g.limb([(41, 35 + d * 1), (46, 33 + d * (4 + hit * 2)), (47, 36 + d * 1.6)], [2.6, 2.2, .8]), GOLD, "round", bias=.4)
    g.part(g.limb([(38, 29), (41, 23), (46, 22)], [2, 1.8, 1.4]), GOLD, "round", bias=.4)
    return g.image()


def priest(p, lady=False):
    """He keeps the sun's hours, she keeps the moon's; both of them burn."""
    disc, f, robe_ = (YELLOW, FIRE, CLOTH) if not lady else (GHOST, CYAN, CLOTH)
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.02 if not lady else .92)
    if lady:
        b.robe(robe_, 6, 10.4, 45, .1); g.part(g.poly([(b.cx - 1, 28), (b.cx + 4, 28), (b.cx + 5, 44), (b.cx - 1, 44)]), LAPIS, "bevel", bevel=1.2)
    else:
        b.legs(BRONZESKIN, GOLD, 5.6)
    b.arm(-1, BRONZESKIN, b.at(-1, -3, 10), BRONZESKIN, 4.8)
    if not lady:
        b.torso(BRONZESKIN, 7.8, 5.4); g.part(g.poly([(b.cx - 7, 29), (b.cx + 7, 29), (b.cx + 9 + b.s * .4, 42), (b.cx - 9 + b.s * .4, 42)]), CLOTH, "bevel", bevel=2); b.belt(RED, GOLD, 30, 7)
        g.part(g.limb([(b.cx - 6 + b.lean, b.sy), (b.cx + 6, 29)], 5, smooth=False), YELLOW, "round", bias=-.1)       # a leopard skin
        for q in (0, 4, 8):
            g.dots([(b.cx - 4 + q + b.lean * .6, b.sy + 2 + q), (b.cx - 3 + q + b.lean * .6, b.sy + 3 + q)], "#40240f")
    else:
        b.belt(GOLD, None, 29, 5)
    collar(g, b, 7.4)
    x, y = b.hx, b.hy + 1
    if lady:
        g.part(g.poly([(x - 8, y + 12), (x - 8, y - 5), (x - 3, y - 9), (x + 5, y - 9), (x + 8, y - 4), (x + 8, y + 10), (x + 4, y + 8), (x + 3, y - 3), (x - 3, y - 3), (x - 4, y + 10)]), BLACKFUR, "bevel", bevel=2, bias=.3)
    b.head(BRONZESKIN, 5.6, 6.2)
    g.stroke([(x - 1, y - 2), (x + 2, y - 2), (x + 3, y - 1)], INK, smooth=False); g.dots([(x + 1, y - 1), (x + 5, y - 1), (x + 5, y - 2)], INK); g.stroke([(x + 1, y + 3), (x + 4, y + 3)], "#54340c", smooth=False)
    if lady:
        g.part(g.poly([(x - 7, y - 4), (x + 1, y - 7), (x + 8, y - 4), (x + 8, y - 2), (x + 1, y - 5), (x - 7, y - 2)]), GOLD, "bevel", bevel=1, bias=.3)
        for d in (-1, 1):
            g.part(g.limb([(x + .6 + d * 3, y - 8), (x + .6 + d * 6, y - 11), (x + .6 + d * 5, y - 16)], [2, 1.8, .8]), GOLD, "round", bias=.3)
        g.part(g.ell(x + .6, y - 11, 3.4), GHOST, "round", bias=.6)
    else:
        g.part(g.poly([(x - 6, y - 3), (x - 5, y - 10), (x + 1, y - 14), (x + 6, y - 9), (x + 7, y - 3), (x + 1, y - 5)]), CLOTH, "bevel", bevel=2, bias=.3); g.part(g.poly([(x - 6, y - 5), (x + 7, y - 5), (x + 7, y - 2.6), (x - 6, y - 2.6)]), GOLD, "bevel", bevel=1, bias=.2)

    def tool(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-16, 0), P(16, 0)], 2.2, smooth=False), GOLD, "round"); g.halo(*P(21, 0), 8, "#ffd84c" if not lady else "#c4fffc", 140)
        if lady:
            g.part(g.ell(*P(21, 0), 5.4), disc, "round", bias=.4); g.part(g.ell(*P(22, 2.6), 4.2), DARK, "flat", bias=1.4, line=False, shadow=False)
        else:
            star(g, *P(21, 0), 7.6, GOLD, 0, .1, 8, .6); g.part(g.ell(*P(21, 0), 4.2), disc, "round", bias=.7)
    if hit:
        tool(45, 24, 90); b.arm(1, BRONZESKIN, (45, 24), BRONZESKIN, 4.8)
        g.part(g.poly([(72, 21), (95, 17), (95, 31), (72, 27)]), f, "bevel", bevel=2.4, bias=.2); g.part(g.poly([(72, 23), (95, 21.6), (95, 26.4), (72, 25)]), WHITE, "flat", bias=1, line=False, shadow=False)
    else:
        h = b.at(1, 5, 8); tool(h[0], h[1], 4); b.arm(1, BRONZESKIN, h, BRONZESKIN, 4.8)
    return g.image()


def lion_archer(p):
    """Bes's own bowman."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.06, 2)
    g.part(g.limb([(b.cx - 5, 34), (b.cx - 13, 38), (b.cx - 15, 30)], [3, 2.4, 2]), LIONS, "round", bias=-.2); g.part(g.ell(b.cx - 15, 28, 3), GINGER, "round")
    b.legs(LIONS, LIONS, 6); b.arm(-1, LIONS, b.at(-1, -3, 9), LIONS, 5.2)
    b.torso(LIONS, 8.2, 5.6); kilt(g, b, RED); collar(g, b)
    x, y = b.hx, b.hy + 1
    for i in range(11):
        Q = along(x, y, i * 32.7 + 8); g.part(g.poly([Q(4, -4), Q(12.4, -1), Q(12, 2), Q(4, 4)]), GINGER, "bevel", bevel=1.6, bias=-.2 + .3 * (i % 2))
    for d in (-1, 1):
        g.part(g.ell(x + d * 6, y - 6.4, 2.6), LIONS, "round", bias=.2)
    g.part(g.ell(x + 1, y, 7, 6.8), LIONS, "round", bias=.4); g.part(g.ell(x + 3, y + 3, 4.6, 3.2), CLOTH, "round", bias=.4, line=False)
    g.part(g.poly([(x + 1, y), (x + 6, y), (x + 3.6, y + 2.4)]), BLACKFUR, "flat", bias=.4, shadow=False)
    lit(g, x - 2, y - 2, "#7cf07c", 2, 2); lit(g, x + 4, y - 2, "#7cf07c", 2, 2)
    if hit:
        g.part(g.ell(x + 3.6, y + 5, 2.6, 2.2), CRIMSON, "flat", bias=-1)
    else:
        g.stroke([(x + 1, y + 4), (x + 3, y + 5), (x + 6, y + 4)], INK, smooth=False)

    def bow(x, y, a, pull=0):
        P = along(x, y, a); g.part(g.limb([P(-5, -16), P(2, -10), P(3, 0), P(2, 10), P(-5, 16)], [1.6, 2.8, 3.2, 2.8, 1.6]), GOLD, "round", bias=.1)
        for q in (-9, 9):
            g.part(g.ell(*P(2, q), 2), LAPIS, "round", bias=.2)
        g.stroke([P(-5, -16), P(-5 - pull, 0), P(-5, 16)], "#fffae4", smooth=False)
    if hit:
        bow(45, 22, 90); b.arm(1, LIONS, (47, 22), LIONS, 5.4)
        for y2, q in ((22, 60), (15, 55), (29, 55)):
            g.part(g.limb([(q, y2), (q + 17, y2)], 1.6, smooth=False), WOOD, "round"); g.part(g.poly([(q + 16, y2 - 3), (q + 24, y2), (q + 16, y2 + 3)]), GOLD, "bevel", bevel=1, bias=.4); g.part(g.poly([(q - 2, y2 - 2.4), (q + 3, y2), (q - 2, y2 + 2.4)]), RED, "bevel", bevel=1)
    else:
        h = b.at(1, 5, 7); bow(h[0], h[1], 82); b.arm(1, LIONS, h, LIONS, 5.4)
    return g.image()


def eagle_sentry(p):
    """A Horus falcon in a temple guard's harness."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.02, 2); up = 8 * hit
    for d in (-1, 1):
        for i in range(4):
            Q = along(b.cx + d * 5 + b.lean, b.sy, d * (118 - i * 14 + (p == 1) * 8 - up * 5)); g.part(g.poly([Q(0, -2.6), Q(16 + i * 1.6, -2), Q(19 + i * 1.6, 0), Q(16, 2.4), Q(0, 2.6)]), (LAPIS, SAND, LAPIS, CLOAKW)[i], "bevel", bevel=1.4, bias=-.4 - .2 * (d < 0) + i * .1)
    b.legs(YELLOW, YELLOW, 3.6, foot=6.4); b.torso(CLOAKW, 7.8, 5.6)
    for y in (24, 27):
        g.crease([(b.cx - 5, y), (b.cx, y + 2), (b.cx + 5, y)], 1)
    kilt(g, b, CLOTH, LAPIS, 38); collar(g, b); b.arm(-1, CLOAKW, b.at(-1, -2, 10), YELLOW, 4.8)
    x, y = b.hx, b.hy + 1
    g.part(g.poly([(x - 7, y + 6), (x - 7, y - 4), (x - 2, y - 8), (x + 4, y - 7), (x + 7, y - 2), (x + 6, y + 4), (x, y + 8)], smooth=True), CLOAKW, "round", bias=.4)
    g.part(g.poly([(x, y - 3), (x + 6, y - 3), (x + 6, y + 4), (x + 1, y + 6), (x - 2, y + 2)], smooth=True), CLOTH, "round", bias=.3, line=False)
    g.stroke([(x + 1, y), (x + 1, y + 4), (x + 3, y + 5)], "#40240f", smooth=False); lit(g, x + 2, y - 2, "#fcd040", 3, 2); g.dots([(x + 3, y - 2), (x + 3, y - 1)], INK)
    g.part(g.poly([(x + 5, y - 3), (x + 11, y - 1), (x + 12, y + 4), (x + 9, y + 2), (x + 5, y + 2)]), YELLOW, "round", bias=.2)
    if hit:
        g.part(g.poly([(x + 5, y + 3), (x + 10, y + 6), (x + 5, y + 6)]), YELLOW, "bevel", bevel=1)
    for d, m in ((-1, RED), (1, CLOTH)):       # the double crown
        g.part(g.poly([(x - 5 + d, y - 6), (x - 4 + d, y - 9 - d * 1.2), (x + 1 + d, y - 10 - d * 1.2), (x + 4, y - 6)]), m, "bevel", bevel=1.6, bias=.1)

    def tool(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-14, 0), P(18, 0)], 2.2, smooth=False), WOOD, "round"); g.part(g.poly([P(17, -6), P(26, -8), P(27, 0), P(26, 8), P(17, 6), P(20, 0)]), BRONZE, "bevel", bevel=1.8, bias=.4); g.part(g.ell(*P(19, 0), 2.2), LAPIS, "round", bias=.5)
    if hit:
        tool(46, 24, 88); swipe(g, 54, 24, 30, YELLOW, -44, 44, 5, .3); b.arm(1, CLOAKW, (46, 24), YELLOW, 5)
    else:
        h = b.at(1, 5, 8); tool(h[0], h[1], 6); b.arm(1, CLOAKW, h, YELLOW, 5)
    return g.image()


CLOAKW = ramp("#180c04", "#4c2c10", "#80501c", "#b07c34", "#dcb064", "#fce8b0")


def artifact(p, kind):
    """What each god left the tomb to guard them with: a pyramid, an eye in a wreath, a star of the Nile."""
    g, t = fig(), (0, -1.6, 1, 0)[p]; hit = p == 3
    if kind == "pyramid":
        floor(g, 24, 15); g.halo(24, 20 + t, 20, "#ffd84c", 80 + 60 * hit)
        g.part(g.poly([(24, 10 + t), (6, 36 + t), (28, 42 + t)]), TOMBST, "flat", bias=.8); g.part(g.poly([(24, 10 + t), (28, 42 + t), (43, 33 + t)]), TOMBST, "flat", bias=-.8)
        for q in (18, 24, 30, 36):
            f = (q - 10) / 30; g.stroke([(24 - 18 * f, 10 + 26 * f + t), (24 + 4 * f, 10 + 32 * f + t)], "#ac8444", smooth=False); g.stroke([(24 + 4 * f, 10 + 32 * f + t), (24 + 19 * f, 10 + 23 * f + t)], "#745428", smooth=False)
        g.part(g.poly([(24, 2 + t - 2 * hit), (16, 14 + t - 2 * hit), (25, 17 + t - 2 * hit), (32, 13 + t - 2 * hit)]), GOLD, "flat", bias=.8); g.part(g.poly([(24, 2 + t - 2 * hit), (25, 17 + t - 2 * hit), (32, 13 + t - 2 * hit)]), GOLD, "flat", bias=-.4, line=False)
        g.part(g.poly([(11, 29 + t), (19, 24 + t), (24, 31 + t), (17, 34 + t)]), LAPIS, "bevel", bevel=1.2); lit(g, 17, 28 + t, "#ffe898", 2, 3)
    if kind == "sphinx":
        g.part(g.ring(24, 24 + t, 17, 6), EARTH, "round", bias=0)
        for i in range(12):
            Q = along(24, 24 + t, i * 30 + p * 8); g.part(g.poly([Q(15, -3.4), Q(22 + (i % 2), 0), Q(15, 3.4), Q(12, 0)]), (EARTH, LEAF)[i % 2], "bevel", bevel=1.4, bias=.2)
        g.halo(24, 24 + t, 12, "#98e070", 110 + 60 * hit)
        g.part(g.poly([(13, 24 + t), (24, 17 + t - hit), (35, 24 + t), (24, 31 + t + hit)]), SCLERA, "flat", bias=.6); g.part(g.ell(24, 24 + t, 5.4), EARTH, "round", bias=.4); g.part(g.ell(24, 24 + t, 1.6 + hit, 4), DARK, "flat", line=False, shadow=False); g.dots([(22, 21 + t), (23, 21 + t)], "#ffffff")
        g.stroke([(15, 18 + t), (24, 13 + t), (34, 18 + t)], "#f0bc44", smooth=False); g.stroke([(24, 31 + t), (22, 37 + t), (18, 38 + t)], "#f0bc44", smooth=False)
    if kind == "nile":
        g.halo(24, 24 + t, 21, "#3c6cec", 110); star(g, 24, 24 + t, 14 + 2 * hit, LAPIS, 45, -.2, 4, .5); star(g, 24, 24 + t, 21 + 2 * hit, LAPIS, p * 12, .3, 4, .34)
        g.part(g.ell(24, 24 + t, 7), GOLD, "round", bias=.2); g.part(g.ell(24, 24 + t, 5), NIGHTSKY, "flat", bias=0)
        for y in (22, 24, 26):
            g.stroke([(20, y + t), (22, y - 1 + t), (24, y + t), (26, y - 1 + t), (28, y + t)], "#88b0ff", smooth=False)
        for i in range(4):
            Q = along(24, 24 + t, i * 90 + p * 12); g.dots([Q(14, 0), Q(17, 0)], "#ffffff")
    return g.image()


@large
def statue(p, who):
    from . import second
    return turned(getattr(second, who)(0), TOMBST)


def sarcophagus(p, on=False):
    """Gold and lapis over someone who mattered; the awake one has a light round its lid."""
    g = fig(); hit = p == 3; floor(g, 24, 13)
    if on:
        g.halo(24, 24, 22, "#ff7c2c", 100 + 20 * (p % 2) + 50 * hit)
    g.part(g.poly([(14, 45.4), (10, 22), (12, 8), (19, 2), (29, 2), (36, 8), (38, 22), (34, 45.4)]), GOLD if on else BRONZE, "bevel", bevel=2.6, bias=-.2)
    g.part(g.poly([(16.4, 43), (13, 22), (15, 10), (20, 4.6), (28, 4.6), (33, 10), (35, 22), (31.6, 43)]), LAPIS, "bevel", bevel=2.4, bias=-.1 if on else -.7)
    m = GOLD if on else BRONZE
    nemes(g, 23.6, 13, LAPIS, .9); g.part(g.ell(24, 13, 5.4, 6), m, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 1, 12), (24 + d * 4.4, 11), (24 + d * 4, 13.4)]), DARK, "flat", line=False, shadow=False)
        if on:
            g.dots([(24 + d * 3 - (d < 0), 12), (24 + d * 3 - (d < 0) + 1, 12)], "#ff7c2c" if not hit else "#ffffff")
        g.part(g.limb([(24 + d * 9, 24), (24 - d * 4, 30)], 3.4, smooth=False), m, "round", bias=.2)
    g.stroke([(23, 17), (25, 17)], "#744610", smooth=False); g.part(g.limb([(24, 19), (24, 23)], 2.4, smooth=False), LAPIS, "round", bias=.3)
    for i, y in enumerate((34, 38, 42)):
        w = 8 - i * .8; g.part(g.poly([(24 - w, y - 1.2), (24 + w, y - 1.2), (24 + w, y + 1.2), (24 - w, y + 1.2)]), (RED, m, TURQ)[i], "bevel", bevel=1, bias=.1 if on else -.6)
    return g.image()


for _k in ("warrior", "veteran", "assassin"):
    LOOKS.put("Jackal " + _k.title(), W(jackal, kind=_k), tall=1.45)
LOOKS.put("Jackal Lord", W(jackal_lord), old=16)
LOOKS.put("Bloated Mummy", W(bloated_mummy), tall=1.7); LOOKS.put("Scarab", W(scarab), tall=1.6)
LOOKS.put("Beam Priest", W(priest), tall=1.5); LOOKS.put("Beam Priestess", W(priest, lady=True), tall=1.5)
LOOKS.put("Lion Archer", W(lion_archer)); LOOKS.put("Eagle Sentry", W(eagle_sentry))
for _k in ("Pyramid", "Sphinx", "Nile"):
    LOOKS.put(["%s Artifact %d" % (_k, _i) for _i in (1, 2, 3)], W(artifact, kind=_k.lower()), tall=1.35, restless=True)
for _n, _f in (("Defender", "tomb_defender"), ("Support", "tomb_support"), ("Attacker", "tomb_attacker")):
    LOOKS.put("Tomb %s Statue" % _n, W(statue, who=_f), old=8, tall=1.05)
LOOKS.put("Active Sarcophagus", W(sarcophagus, on=True), old=16, tall=1.05, restless=True); LOOKS.put("Inactive Sarcophagus", W(sarcophagus), old=16, tall=1.0)

# ---- the Manor: Ruthven's house

CAPE = ramp("#020206", "#0a0a14", "#161626", "#262640", "#404068", "#8c8cbc")
LINING = ramp("#20020a", "#580814", "#94101c", "#d42430", "#ff6460", "#ffd0c0")
WINE = ramp("#14020a", "#400818", "#741428", "#ac283c", "#e4586c", "#ffc0c4")
COFFINW = ramp("#0c0608", "#2c1618", "#4c2824", "#744034", "#a46850", "#dcac8c")
PLATE = ramp("#06060e", "#1a1a2c", "#343450", "#58587c", "#8c8cb0", "#d8d8f0")


def vampire_bat(p):
    g = fig(); bat(g, p, CAPE, LINING, PLATE, 1.1, "#ff3c3c", 9, y=23); return g.image()


def baldface(g, x, y, hit, long_=False):
    """A strigoi's head: bald, bat-eared, all teeth."""
    for d in (-1, 1):
        g.part(g.poly([(x + d * 5, y - 2), (x + d * 13, y - 9), (x + d * 7, y + 4)]), VAMP, "bevel", bevel=1.4, bias=.2 - .4 * (d < 0)); g.part(g.poly([(x + d * 7, y - 2), (x + d * 11, y - 6), (x + d * 7, y + 2)]), WINE, "flat", bias=.2, line=False, shadow=False)
    q = 2 if long_ else 0
    g.part(g.poly([(x - 6.4, y - 1), (x - 5, y - 7 - q), (x + 1, y - 9 - q), (x + 6, y - 6 - q), (x + 7.6, y), (x + 5, y + 6), (x + 1, y + 8), (x - 4, y + 5)], smooth=True), VAMP, "round", bias=.4)
    for d in (-1, 1):
        g.part(g.ell(x + 1.4 + d * 3.2, y - .6, 2.4, 2), PLUM, "flat", bias=-.6, line=False, shadow=False); g.dots([(x + 1 + d * 3, y - 1), (x + 2 + d * 3, y - 1)], "#ff3c3c")
    if hit:
        mouth(g, x + 1.6, y + 4, 8, 5, 3)
    else:
        g.stroke([(x - 2, y + 3), (x + 2, y + 4), (x + 6, y + 3)], INK, smooth=False); g.dots([(x, y + 4), (x, y + 5), (x + 4, y + 4), (x + 4, y + 5)], "#ffffff")


def bald_vampire(p):
    """A footman, by his coat. He was hired for his silence."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.02)
    b.legs(DARK, DARK, 5.6); b.arm(-1, WINE, b.at(-1, -3, 10), VAMP, 5)
    b.torso(WINE, 8, 5.8)
    g.part(g.poly([(b.cx - 8 + b.lean, b.sy + 6), (b.cx - 4, 30), (b.cx - 6, 42), (b.cx - 12 + b.s * .5, 40)]), WINE, "bevel", bevel=1.6, bias=-.3); g.part(g.poly([(b.cx + 8 + b.lean, b.sy + 6), (b.cx + 5, 30), (b.cx + 7, 42), (b.cx + 11 + b.s * .5, 40)]), WINE, "bevel", bevel=1.6)
    g.part(g.poly([(b.cx - 3 + b.lean, b.sy - 3), (b.cx + 4 + b.lean, b.sy - 3), (b.cx + 3, 31), (b.cx - 2, 31)]), DARK, "bevel", bevel=1.2, bias=.6); g.part(g.poly([(b.cx - 2 + b.lean, b.sy - 3), (b.cx + 3 + b.lean, b.sy - 3), (b.cx + 1 + b.lean, b.sy + 5)]), WHITE, "flat", bias=.2)
    for q in (3, 6, 9):
        g.px(b.cx + .5, b.sy + 3 + q, "#f0bc44")
    baldface(g, b.hx, b.hy, hit)
    if hit:
        b.arm(1, WINE, (43, 21), VAMP, 5.2)
        for a in (72, 90, 108):
            spike(g, 45, 21, a, 6, 2, VAMP, .4); Q = along(45, 21, a); g.part(g.poly([Q(12, -1.4), Q(30, 0), Q(12, 1.4)]), WINE, "bevel", bevel=1, bias=.5)
    else:       # a tray, and what's on it
        h = b.at(1, 5, 5); b.arm(1, WINE, h, VAMP, 5.2, elbow=b.at(1, 4, 9)); g.part(g.ell(h[0] + 1, h[1] - 3, 8, 1.8), STEEL, "round", bias=.2); g.part(g.poly([(h[0] - 2, h[1] - 12), (h[0] + 4, h[1] - 12), (h[0] + 2.4, h[1] - 7), (h[0] + 2, h[1] - 4), (h[0], h[1] - 4), (h[0] - .4, h[1] - 7)]), WINE, "bevel", bevel=1.2, bias=.5)
    return g.image()


def feratu(p, great=False):
    """The bent one, and the one he takes after."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.02 if great else .94, 1 if great else 6)
    b.robe(CAPE, 7.4 if great else 7, 9 if great else 10, 45, .2, ragged=True)
    if great:
        for q in (22, 27, 32, 37):
            g.dots([(b.cx + 1 + b.lean * .4, q), (b.cx + 2 + b.lean * .4, q)], "#8c8cbc")
        g.part(g.poly([(b.cx - 7 + b.lean, b.sy - 3), (b.cx + b.lean, b.sy + 3), (b.cx + 8 + b.lean, b.sy - 3), (b.cx + 5 + b.lean, b.sy - 6), (b.cx - 5 + b.lean, b.sy - 6)]), CAPE, "bevel", bevel=1.4, bias=.9)
    else:
        g.part(g.ell(b.cx - 5 + b.lean * .5, b.sy + 1, 9, 7), CAPE, "round", bias=.1)

    def hand(x, y, a):
        g.part(g.ell(x, y, 2.6), VAMP, "round", bias=.3)
        for q in (-30, -8, 14, 36):
            Q = along(x, y, a + q); g.part(g.limb([Q(1, 0), Q(5, q * .02), Q(9, 0)], [1.8, 1.6, .7]), VAMP, "round", bias=.4)
    l = b.at(-1, -4, 7); b.arm(-1, CAPE, l, None, 5, elbow=b.at(-1, -5, 9)); hand(l[0], l[1], 160 + b.s * 5)
    baldface(g, b.hx + (0 if great else 2), b.hy, hit, great)
    if hit:
        b.arm(1, CAPE, (44, 19), None, 5.2); hand(45, 19, 90)
        for a, r in ((-18, 20), (0, 28), (18, 20)):      # his shadow's hand, on the wall
            Q = along(58, 20, 90 + a); g.part(g.limb([Q(0, 0), Q(r * .5, a * .1), Q(r, 0)], [5, 3.4, .8]), CAPE, "round", bias=-.4)
        g.part(g.ell(58, 20, 5), CAPE, "round", bias=-.4)
    else:
        h = b.at(1, 5, 5); b.arm(1, CAPE, h, None, 5.2, elbow=b.at(1, 6, 9)); hand(h[0], h[1], 20 + b.s * 5)
    return g.image()


def armor_guard(p):
    """The suit in the hall. Everyone says it's the wind."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.12)
    b.legs(PLATE, PLATE, 6.6); b.arm(-1, PLATE, b.at(-1, -1, 11), PLATE, 5.8); b.torso(PLATE, 8.6, 6.4, .1)
    c = b.cx + b.lean
    g.part(g.poly([(c - 5, b.sy - 1), (c + 5, b.sy - 1), (c + 5, b.sy + 6), (c, b.sy + 11), (c - 5, b.sy + 6)]), WINE, "bevel", bevel=1.4); g.part(g.poly([(c - 3, b.sy + 1), (c, b.sy + 3), (c + 3, b.sy + 1), (c + 2, b.sy + 5), (c, b.sy + 7), (c - 2, b.sy + 5)]), GOLD, "flat", bias=.4, line=False, shadow=False)
    g.part(g.poly([(b.cx - 8, 30), (b.cx + 8, 30), (b.cx + 9, 37), (b.cx + 3, 39), (b.cx, 35), (b.cx - 3, 39), (b.cx - 9, 37)]), PLATE, "bevel", bevel=1.8, bias=-.1)
    for d in (-1, 1):
        q = b.at(d, 0, -1); g.part(g.ell(*q, 5, 4), PLATE, "round", bias=.4 - .4 * (d < 0))
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 7, y - 3), (x - 4, y - 9), (x + 3, y - 9), (x + 7, y - 4), (x + 11, y + 1), (x + 7, y + 7), (x - 4, y + 7), (x - 7, y + 3)]), PLATE, "round", bias=.5, gain=1.2)
    g.part(g.poly([(x, y - 3), (x + 7, y - 2), (x + 9, y), (x, y - .6)]), DARK, "flat"); g.dots([(x + 2, y - 2), (x + 3, y - 2), (x + 6, y - 1), (x + 7, y - 1)], "#ff3c3c")
    for q in (2, 4, 6):
        g.px(x + q, y + 3, INK)
    g.part(g.limb([(x - 1, y - 8), (x - 6, y - 12), (x - 12, y - 7), (x - 12, y + 1)], [3, 5, 4, 1.4]), WINE, "round", bias=.3)

    def halberd(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-17, 0), P(20, 0)], 2.4, smooth=False), WOOD, "round"); g.part(g.poly([P(18, -1.6), P(29, 0), P(18, 1.6)]), STEEL, "bevel", bevel=1, bias=.4); g.part(g.poly([P(12, 1), P(18, 1), P(22, 8), P(15, 10), P(9, 8)]), STEEL, "bevel", bevel=1.8, bias=.3); g.part(g.poly([P(14, -1), P(18, -1), P(14, -7)]), STEEL, "bevel", bevel=1)
    if hit:
        halberd(47, 24, 84); swipe(g, 52, 25, 33, STEEL, -56, 30, 7, 0); b.arm(1, PLATE, (47, 24), PLATE, 6)
    else:
        h = b.at(1, 5, 9); halberd(h[0], h[1], 2); b.arm(1, PLATE, h, PLATE, 6)
    return g.image()


def hellhound(p):
    """The lord's hunting dog. It has seen the fox. The fox has seen it."""
    g = fig(p == 3); hit = p == 3
    x, y = beast(g, p, CAPE, WINE, 1, 1, 24, 26, 5.6, tail=lambda g, x, y, s: g.part(g.limb([(x + 2, y + 2), (x - 6, y + 2), (x - 9, y - 6 + s)], [4, 3, .8]), CAPE, "round", bias=-.1), claws=BONE)
    for q in (14, 19, 24):
        g.stroke([(q, 27), (q + 1, 33)], "#404068", smooth=False)
    g.part(g.limb([(x - 6, y + 7), (x + 1, y - 2)], [11, 8.4]), CAPE, "round", bias=.1); g.part(g.limb([(x - 7, y + 1), (x + 2, y + 6)], 3.4, smooth=False), WINE, "round", bias=.3)
    for q in ((x - 5, y + 1, -20), (x - 1, y + 4, 130), (x - 3, y + 1, 10)):
        spike(g, *q[:2], q[2], 4, 2, STEEL, .3)
    dhead_ = (x + 3, y - 5)
    hx, hy = dhead_
    for d in (-3, 2):
        g.part(g.poly([(hx + d - 2, hy - 3), (hx + d - 3, hy - 12), (hx + d + 3, hy - 4)]), CAPE, "bevel", bevel=1.2, bias=.3)
    j = 5 if hit else 1.4
    g.part(g.poly([(hx, hy + 2), (hx + 10, hy + 2), (hx + 8, hy + 3 + j), (hx, hy + 3 + j)]), WINE, "flat", bias=0); g.part(g.poly([(hx - 3, hy + 2), (hx + 1, hy + 3 + j), (hx + 9, hy + 2.6 + j), (hx + 8, hy + 5 + j), (hx - 2, hy + 5.4 + j * .6)]), CAPE, "bevel", bevel=1.2, bias=.1)
    g.part(g.poly([(hx - 5, hy), (hx - 2, hy - 5), (hx + 3, hy - 5), (hx + 6, hy - 2), (hx + 12, hy - 1), (hx + 12, hy + 2), (hx + 3, hy + 3), (hx - 4, hy + 3)]), CAPE, "round", bias=.5); lit(g, hx + 2, hy - 3, "#ff3c3c", 3, 2); g.dots([(hx + 11, hy - 1), (hx + 11, hy)], "#8c8cbc")
    for q in (4, 7, 10):
        g.part(g.poly([(hx + q - 1, hy + 2.4), (hx + q + 1, hy + 2.4), (hx + q, hy + 5.4)]), BONE, "flat", bias=1.4, line=False, shadow=False)
    if hit:
        swipe(g, 52, 21, 22, WINE, -46, 40, 6, .4); swipe(g, 60, 21, 22, WINE, -40, 34, 5, .2)
    return g.image()


def rock_bomb(p):
    """A gargoyle's head off the roof, with something burning in it."""
    g, t = fig(), (0, -1, 1, 0)[p]; g.halo(24, 25 + t, 19, "#8048dc", 90)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 9, 20 + t), (24 + d * 19, 8 + t), (24 + d * 16, 22 + t), (24 + d * 12, 27 + t)]), PLATE, "bevel", bevel=2, bias=.1 - .4 * (d < 0)); spike(g, 24 + d * 6, 13 + t, d * 16, 9, 4.4, PLATE, .2, d * -2)
    g.part(g.poly([(9, 23 + t), (14, 13 + t), (24, 10 + t), (34, 13 + t), (39, 23 + t), (35, 36 + t), (24, 42 + t), (13, 36 + t)]), PLATE, "bevel", bevel=5, bias=.1)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 3, 23 + t), (24 + d * 11, 18 + t), (24 + d * 10, 25 + t), (24 + d * 5, 27 + t)]), DARK, "flat"); lit(g, 24 + d * 7 - 1, 22 + t, "#b88cff", 2, 3)
    mouth(g, 24, 32 + t, 14, 6 + 3 * (p == 3), 4, inside=VIOLET)
    g.stroke([(14, 16 + t), (18, 20 + t), (16, 24 + t)], "#b88cff", smooth=False); g.stroke([(33, 29 + t), (36, 33 + t)], "#b88cff", smooth=False)
    return g.image()


def coffin(p, open_=False):
    """Velvet-lined. Somebody's in, or just out."""
    g = fig(); q = (0, 1, 0, 3)[p]; floor(g, 24, 14)
    pts = [(17, 45), (10, 17), (17, 3), (31, 3), (38, 17), (31, 45)]
    g.part(g.poly(pts), COFFINW, "bevel", bevel=2.6, bias=-.1); inner = [(19, 42), (13.4, 17.4), (18.6, 6), (29.4, 6), (34.6, 17.4), (29, 42)]
    if open_:
        g.part(g.poly(inner), WINE, "bevel", bevel=2, bias=-.4)
        for y in (12, 20, 28, 36):
            g.crease([(16, y), (24, y + 2), (32, y)], -1)
        g.part(g.poly([(17, 24), (31, 24), (30, 41), (19, 41)]), DARK, "flat", bias=.4); baldface(g, 23.6, 14, p == 3)
        for d in (-1, 1):
            g.part(g.limb([(24 + d * 7, 24), (24 - d * 3, 30)], 3.6, smooth=False), CAPE, "round", bias=.7); g.part(g.ell(24 - d * 4, 30.4, 2), VAMP, "round", bias=.4)
    else:
        g.part(g.poly([(x + q, y) for x, y in inner]), COFFINW, "bevel", bevel=2, bias=.4)
        if q:
            g.part(g.poly([(12, 18), (18, 5), (18 + q, 5), (13.4 + q, 17.4), (19 + q, 42), (18, 42)]), DARK, "flat"); g.dots([(14 + q * .3, 17), (14 + q * .3, 19)], "#ff3c3c")
        g.part(g.poly([(22.6 + q, 10), (25.6 + q, 10), (25.6 + q, 33), (22.6 + q, 33)]), GOLD, "bevel", bevel=1, bias=.2); g.part(g.poly([(18 + q, 15), (30 + q, 15), (30 + q, 18), (18 + q, 18)]), GOLD, "bevel", bevel=1, bias=.2); g.part(g.ell(24 + q, 16.6, 2.4), WINE, "round", bias=.7)
    for x, y in ((14, 18), (34, 18), (18, 5), (30, 5), (18.6, 42), (29.4, 42)):
        g.dots([(x, y)], "#f0bc44")
    return g.image()


def helmet_head(p):
    """It fell off a suit upstairs and has been looking for it since."""
    g, t = fig(), (0, -2, 1, 0)[p]; a = p * 8 - 8; g.halo(24, 24 + t, 20, "#8048dc", 80)
    g.part(g.limb([(23, 10 + t), (14, 4 + t), (5, 10 + t), (4, 20 + t)], [5, 8, 6, 2]), WINE, "round", bias=.3)
    g.part(g.poly([(11, 20 + t), (15, 11 + t), (25, 8 + t), (34, 12 + t), (38, 20 + t), (43, 26 + t), (37, 36 + t), (20, 37 + t), (12, 32 + t)]), PLATE, "round", bias=.4, gain=1.2)
    g.part(g.poly([(23, 19 + t), (37, 20 + t), (40, 24 + t), (23, 23.6 + t)]), DARK, "flat"); lit(g, 27, 20 + t, "#ff3c3c", 3, 2); lit(g, 34, 21 + t, "#ff3c3c", 3, 2)
    for q in (26, 30, 34):
        g.dots([(q, 28 + t), (q, 29 + t), (q, 31 + t)], INK)
    g.part(g.ell(19, 22 + t, 2.6), GOLD, "round", bias=.4)
    for i, x in enumerate((16, 22, 29)):
        s = math.sin(p * 2 + i * 2) * 2; g.part(g.limb([(x, 37 + t), (x + s, 42 + t), (x - s, 46)], [5, 3.4, .8]), VIOLET, "round", bias=0)
    return g.image()


LOOKS.put(["Vampire Bat", "Vampire Bat Swarmer", "Vampire Bat Swarmer 1"], W(vampire_bat), tall=1.5, restless=True)
LOOKS.put("Lesser Bald Vampire", W(bald_vampire)); LOOKS.put("Lil Feratu", W(feratu)); LOOKS.put("Nosferatu", W(feratu, great=True), old=16)
LOOKS.put("Armor Guard", W(armor_guard), old=16, tall=1.2); LOOKS.put("Hellhound", W(hellhound), old=16, tall=1.2)
LOOKS.put("RockBomb", W(rock_bomb), old=16, tall=.9, restless=True)
LOOKS.put(["Coffin", "Coffin Deux"], W(coffin), old=16, tall=1.05); LOOKS.put("Coffin Creature", W(coffin, open_=True), old=16, tall=1.05)
LOOKS.put("Helmet Head", W(helmet_head), old=16, tall=.9, restless=True)

# ---- the Beach Zone: Kahuna's party

SHARK = ramp("#0c1828", "#24405c", "#44708c", "#74a0b8", "#b4d4e0", "#ffffff")
LEI = (PINK, YELLOW, WHITE, ORANGE)
COCO = ramp("#140a06", "#3c2210", "#643c1c", "#94602c", "#cc9450", "#f8d090")
SHELLB = ramp("#060e34", "#143078", "#2458c0", "#4c8cf4", "#98c4ff", "#f0f8ff")


def lei(g, x, y, w, n=6):
    for i in range(n):
        a = math.pi * (i + .5) / n; g.part(g.ell(x - math.cos(a) * w, y + math.sin(a) * w * .5, 2.3), LEI[i % 4], "round", bias=.4)


def crab(p, shell, dark, k=1.0, flip=False, hat=None, glasses=False):
    """A crab, square on. Turned over, it's all legs and regret."""
    wide = p == 3 and not flip and hat == "captain"
    g = fig(wide); s = (0, 1.6, -1.6, 0)[p]; hit = p == 3; y = 32; t = (0, -1, 0, 0)[p]; floor(g, 24, 17 * k)
    f = -1 if flip else 1; Y = lambda v: v if not flip else 62 - v  # noqa: E731
    for d in (-1, 1):
        for i in range(3):
            q = math.sin(p * 2 + i * 2 + d) * 1.6; x = 24 + d * (10 + i * 2) * k
            g.part(g.limb([(24 + d * 9 * k, 35 if not flip else 30), (x + d * 5 * k, (33 + i * 2) if not flip else 22 + q), (x + d * (6 - i * 2.4) * k + q, 45 if not flip else 12 + i * 3)], [3.4, 3, 1], smooth=False), dark, "round", bias=.1 - .4 * (d < 0))
    for d in (-1, 1):
        if wide and d > 0:
            g.part(g.limb([(34, 27), (48, 24), (58, 24)], [5, 5.6, 5]), shell, "round", bias=.1); claw(g, 60, 24, 1.7, 5, shell, 90)
            star(g, 85, 24, 8, YELLOW, 0, .8)
            continue
        ax, ay = 24 + d * 17 * k, Y(24 + t - 6 * hit)
        g.part(g.limb([(24 + d * 11 * k, Y(30)), (ax + d * 2, Y(29)), (ax, ay)], [4.6 * k, 4.4 * k, 4 * k]), shell, "round", bias=.1 - .3 * (d < 0)); claw(g, ax, ay, (1.5 if hat == "captain" else 1.05) * k, 3 + 3 * hit, shell, (d * 8) if not flip else 180 - d * 8)
    g.part(g.poly([(24 - 15 * k, Y(31 + t)), (24 - 11 * k, Y(24 + t)), (24, Y(21.6 + t)), (24 + 11 * k, Y(24 + t)), (24 + 15 * k, Y(31 + t)), (24 + 10 * k, Y(39 + t)), (24, Y(41 + t)), (24 - 10 * k, Y(39 + t))], smooth=True), shell, "round", bias=.1)
    g.part(g.poly([(24 - 9 * k, Y(35 + t)), (24, Y(33 + t)), (24 + 9 * k, Y(35 + t)), (24 + 6 * k, Y(39.6 + t)), (24 - 6 * k, Y(39.6 + t))], smooth=True), SAND, "round", bias=.2, line=False)
    for d in (-1, 1):
        ex = 24 + d * 4.6; g.part(g.limb([(ex, Y(25 + t)), (ex, Y(19 + t))], 2.6, smooth=False), shell, "round"); g.part(g.ell(ex, Y(18 + t), 3.2), SCLERA, "round", bias=.5)
        if flip:
            g.stroke([(ex - 1, Y(18) - 1), (ex + 1, Y(18) + 1)], INK, smooth=False); g.stroke([(ex + 1, Y(18) - 1), (ex - 1, Y(18) + 1)], INK, smooth=False)
        else:
            g.dots([(ex, 17 + t), (ex, 18 + t), (ex + 1, 17 + t), (ex + 1, 18 + t)], INK); g.px(ex, 17 + t, "#ffffff")
    if flip:
        g.part(g.ell(24, Y(30), 3, 2.4), CRIMSON, "flat", bias=-.6)
    elif hit:
        g.part(g.ell(24, 30 + t, 5, 3.4), CRIMSON, "flat", bias=-.8); g.stroke([(21, 28 + t), (27, 28 + t)], "#ffffff", smooth=False)
    else:
        g.stroke([(20, 29 + t), (24, 31 + t), (29, 29 + t)], INK, smooth=False)
    if hat == "captain":
        hx, hy = (24, 14 + t) if not flip else (24, 42)
        if flip:
            g.part(g.poly([(14, 45.4), (34, 45.4), (32, 40), (16, 40)]), WHITE, "bevel", bevel=1.6)
        else:
            g.part(g.poly([(hx - 11, hy), (hx - 10, hy - 6), (hx - 13, hy - 9), (hx, hy - 12), (hx + 13, hy - 9), (hx + 10, hy - 6), (hx + 11, hy)]), WHITE, "bevel", bevel=2, bias=.1); g.part(g.poly([(hx - 10, hy - 4), (hx + 10, hy - 4), (hx + 10, hy), (hx - 10, hy)]), NAVYC, "bevel", bevel=1); g.part(g.poly([(hx - 7, hy), (hx + 12, hy), (hx + 13, hy + 2.6), (hx - 5, hy + 2)]), DARK, "bevel", bevel=1, bias=.4)
            g.part(g.ell(hx + 1, hy - 6, 2.4), GOLD, "round", bias=.6); g.stroke([(hx - 9, hy - 2), (hx + 9, hy - 2)], "#f0bc44", smooth=False)
    if hat == "party" and not flip:
        g.part(g.poly([(19, 15 + t), (24, 2 + t), (30, 15 + t)]), PINK, "bevel", bevel=2, bias=.2); g.stroke([(21, 11 + t), (28, 13 + t)], "#fcd040", smooth=False); g.stroke([(23, 7 + t), (26, 8 + t)], "#64ecf0", smooth=False); g.part(g.ell(24, 2.6 + t, 2.4), YELLOW, "round", bias=.6)
    return g.image()


def captain_pinch(p, flip=False):
    return crab(p, SHELLB, NAVYC, 1.06, flip, "captain")


def party_crab(p, flip=False):
    return crab(p, RED, CRIMSON, .94, flip, "party")


@large
def kahuna(p):
    """Biggest shark, smallest shades. It's his beach."""
    g = big(p == 3); hit = p == 3; s = (0, 1.4, -1.4, 0)[p]; t = (0, -1, 0, 0)[p]; ln = 3 * hit; floor(g, 23, 17)
    g.part(g.poly([(10, 34), (2, 30), (-1, 38), (4, 41), (12, 40)]), SHARK, "bevel", bevel=2, bias=-.4)
    for d in (-1, 1):
        x = 23 + d * 6.6 + s * d; g.part(g.poly([(x - 5, 38), (x + 4, 38), (x + 8, 45.6), (x - 5, 45.6)]), SHARK, "round", bias=.1 - .3 * (d < 0))
    g.part(g.poly([(9 + ln, 14 + t), (12 + ln, 5 + t), (23 + ln, 1 + t), (34 + ln, 6 + t), (39 + ln, 16 + t), (38, 34), (30, 41), (16, 41), (8, 34)], smooth=True), SHARK, "round", bias=0)
    g.part(g.poly([(17 + ln, 22 + t), (36 + ln, 20 + t), (36, 33), (28, 40), (18, 39)], smooth=True), WHITE, "round", bias=-.1, line=False)
    g.part(g.poly([(9 + ln, 12 + t), (2 + ln, 2 + t), (15 + ln, 5 + t)]), SHARK, "bevel", bevel=1.8, bias=.1)
    g.part(g.poly([(10, 33), (37, 33), (36, 40), (24, 43), (12, 40)]), ORANGE, "bevel", bevel=1.8, bias=0)
    for x, y in ((15, 37), (22, 39), (29, 37), (34, 38)):
        for a in range(0, 360, 90):
            Q = along(x, y, a); g.dots([Q(1.6, 0)], "#ffffff")
    lei(g, 24 + ln, 24 + t, 13, 8)
    x, y = 25 + ln, 13 + t
    g.part(g.poly([(x - 9, y - 4), (x + 14, y - 4), (x + 13, y + 1), (x + 5, y + 2), (x + 3, y - 1), (x, y + 2), (x - 8, y + 1)]), DARK, "bevel", bevel=1.4, bias=.4); g.stroke([(x - 6, y - 3), (x - 3, y - 1)], "#84bcff", smooth=False); g.stroke([(x + 7, y - 3), (x + 10, y - 1)], "#84bcff", smooth=False)
    mouth(g, x + 2, y + 6.6, 19, 6 + 3 * hit, 7)
    g.part(g.limb([(10 + ln, 23 + t), (4, 29 + t), (6, 34)], [8, 7, 5]), SHARK, "round", bias=-.3)
    if hit:
        g.part(g.limb([(37, 22), (46, 21)], [8, 6.4]), SHARK, "round", bias=.2); g.part(g.poly([(52, 30), (56, 18), (66, 10), (80, 10), (92, 18), (82, 16), (78, 20), (86, 27), (95, 34), (52, 34)], smooth=True), SKY, "round", bias=.1)
        for q in ((80, 10), (88, 14), (74, 9), (92, 20)):
            g.part(g.ell(*q, 3), WHITE, "round", bias=.4)
        g.stroke([(58, 28), (64, 18), (74, 14)], "#ffffff", 200)
    else:
        g.part(g.limb([(37, 23 + t), (43, 27 + t), (41, 21 + t)], [8, 6.6, 5]), SHARK, "round", bias=.2); g.part(g.ell(42, 14 + t, 5.6, 5.2), COCO, "round", bias=0); g.part(g.ell(42, 10.4 + t, 4.4, 1.6), WHITE, "round", bias=.3); g.part(g.limb([(43, 10 + t), (46, 3 + t)], 1.4, smooth=False), PINK, "round")
        g.part(g.poly([(37, 9 + t), (42, 3 + t), (45, 8 + t)]), YELLOW, "bevel", bevel=1)
    return g.image()


def tikiface(g, x, y, w, mat, hit, glow=None):
    for d in (-1, 1):
        g.part(g.ell(x + d * w * .44, y - 1, w * .34, w * .28), SAND if not glow else FIRE, "round", bias=.5); g.part(g.ell(x + d * w * .44, y - .6, w * .15), DARK, "flat", line=False, shadow=False)
        g.part(g.limb([(x + d * w * .14, y - w * .28), (x + d * w * .82, y - w * .52)], 2.6, smooth=False), mat, "round", bias=.7)
    g.part(g.poly([(x - 1.6, y - 1), (x + 1.8, y - 1), (x + 3, y + w * .34), (x - 2.8, y + w * .34)]), mat, "bevel", bevel=1.2, bias=.6)
    g.part(g.poly([(x - w * .7, y + w * .5), (x + w * .7, y + w * .5), (x + w * .6, y + w * (.82 + .2 * hit)), (x - w * .6, y + w * (.82 + .2 * hit))]), FIRE if glow else DARK, "flat", bias=0)
    n = 5
    for i in range(n):
        g.part(g.poly([(x - w * .6 + i * w * 1.2 / n, y + w * .5), (x - w * .6 + (i + .7) * w * 1.2 / n, y + w * .5), (x - w * .6 + (i + .7) * w * 1.2 / n, y + w * .66), (x - w * .6 + i * w * 1.2 / n, y + w * .66)]), WHITE, "flat", bias=0, line=False, shadow=False)


def tiki_barkeep(p):
    """Carved from one palm, and he pours a heavy hand."""
    g = fig(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 0)[p]; t = (0, -1, 0, 0)[p]; floor(g, 22, 14)
    for d in (-1, 1):
        x = 22 + d * 5 + s * d; g.part(g.poly([(x - 3, 40), (x + 3, 40), (x + 5, 45.6), (x - 3.4, 45.6)]), COCO, "bevel", bevel=1.4)
    g.part(g.limb([(12, 32), (7, 37), (11, 41)], [5, 4.4, 4]), COCO, "round", bias=-.3)
    g.part(g.poly([(12, 29), (32, 29), (31, 42), (13, 42)]), WHITE, "bevel", bevel=2, bias=-.2); g.part(g.poly([(14, 29), (22, 34), (31, 29), (31, 40), (14, 40)]), DARK, "bevel", bevel=1.6, bias=.7); g.part(g.poly([(17, 29), (22, 31), (27, 29), (27, 33), (22, 31.6), (17, 33)]), RED, "bevel", bevel=1, bias=.4)
    g.part(g.poly([(9, 8 + t), (35, 8 + t), (36, 28 + t), (31, 31 + t), (13, 31 + t), (8, 28 + t)]), COCO, "bevel", bevel=2.6, bias=.2)
    tikiface(g, 22.4, 17 + t, 12, COCO, hit)
    for i in range(7):
        P = along(22, 9 + t, -84 + i * 28); g.part(g.poly([P(0, -2), P(7, -2.4), P(12 - abs(i - 3), 0), P(7, 2.4), P(0, 2)], smooth=True), LEAF, "bevel", bevel=1.2, bias=.3 * (i % 2))

    def glass(x, y):
        g.part(g.poly([(x - 5, y - 8), (x + 5, y - 8), (x + 3, y), (x - 3, y)]), ORANGE, "bevel", bevel=1.2, bias=.5); g.part(g.ell(x, y - 8, 5, 1.6), YELLOW, "round", bias=.8); g.part(g.limb([(x + 2, y - 8), (x + 5, y - 14)], 1.4, smooth=False), RED, "round"); g.part(g.poly([(x - 8, y - 11), (x - 3, y - 15), (x + 2, y - 11)]), PINK, "bevel", bevel=1)
    if hit:
        g.part(g.limb([(34, 31), (44, 24)], [5, 4.6]), COCO, "round", bias=.3)
        for q, y2, m in ((58, 16, CYAN), (68, 24, ORANGE), (59, 31, PINK)):
            g.part(g.poly([(q - 4, y2 - 5), (q + 5, y2 - 3), (q + 3, y2 + 5), (q - 4, y2 + 3)]), m, "bevel", bevel=1.4, bias=.4); g.part(g.ell(q + 8, y2 - 1, 1.8), m, "round", bias=.7)
    else:
        g.part(g.limb([(33, 32), (39, 35), (41, 30)], [5, 4.6, 4.2]), COCO, "round", bias=.3); glass(42, 29)
    return g.image()


def flaming_tiki(p):
    """A torch with opinions."""
    g = fig(); hit = p == 3; floor(g, 24, 11); g.halo(24, 12, 18, "#fc7c14", 110)
    flame(g, 24, 15, 15 + 3 * hit, 19, p, FIRE, 4, .1)
    for i, (y, w) in enumerate(((36, 10), (21, 11.4))):
        g.part(g.poly([(24 - w, y - 8), (24 + w, y - 8), (24 + w - 1, y + 8), (24 - w + 1, y + 8)]), COCO, "bevel", bevel=2.6, bias=.1 + .1 * i); tikiface(g, 24, y - 1, w - 1, COCO, hit and i == 1, glow=(p + i) % 2 or hit)
    g.part(g.poly([(11, 12), (37, 12), (35, 16), (13, 16)]), COCO, "bevel", bevel=1.4, bias=.5)
    return g.image()


def beach_ball(p):
    g, t = fig(), (0, -1, 1, 0)[p]; a = p * 30; R = 20
    floor(g, 24, 15); g.part(g.ell(24, 24 + t, R), WHITE, "round", bias=.1)
    for i in range(3):
        P = along(20, 18 + t, a + i * 120); m = (RED, SHELLB, YELLOW)[i]; pts = [P(0, 0)] + [along(24, 24 + t, a + i * 120 + q)(R - .6, 0) for q in range(-28, 34, 10)]
        g.part(g.poly(pts), m, "round", bias=.2, line=False, shadow=False)
    g.part(g.ell(20, 18 + t, 4), WHITE, "round", bias=.6); g.dots([(12, 12 + t), (13, 11 + t), (14, 10 + t), (12, 13 + t), (13, 12 + t)], "#ffffff")
    return g.image()


def tourist(p):
    """Day four. Still hasn't found the sun cream."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.06, 2); burnt = CORAL
    b.legs(burnt, WHITE, 4.8); b.arm(-1, burnt, b.at(-1, -3, 9), burnt, 5)
    g.part(g.poly([(b.cx - 8 + b.lean, b.sy - 3), (b.cx + 8 + b.lean, b.sy - 3), (b.cx + 11, 27), (b.cx + 9, 33), (b.cx - 9, 33), (b.cx - 11, 27)], smooth=True), SKY, "round", bias=0)
    for x, y in ((-6, 21), (4, 19), (-3, 27), (7, 26), (1, 31), (-8, 29)):
        for a in range(0, 360, 72):
            Q = along(b.cx + x, y, a); g.dots([Q(1.7, 0)], "#f898bc")
        g.px(b.cx + x, y, "#fff094")
    g.part(g.poly([(b.cx - 8, 32), (b.cx + 8, 32), (b.cx + 9, 38), (b.cx + 1, 39), (b.cx, 36), (b.cx - 1, 39), (b.cx - 9, 38)]), SAND, "bevel", bevel=1.6)
    x, y = b.hx, b.hy
    b.head(burnt, 6.4, 6.4); g.part(g.poly([(x - 1, y + 1), (x + 5, y + 1), (x + 3, y - 2)]), WHITE, "bevel", bevel=1, bias=.4)
    for d in (0, 5):
        g.part(g.ell(x - 1 + d, y - 1.6, 2.2, 2), DARK, "round", bias=.5); g.px(x - 1 + d, y - 2, "#ffffff")
    g.stroke([(x, y + 4), (x + 4, y + 4)], "#8c3024", smooth=False); g.dots([(x - 3, y + 4), (x - 2, y + 5), (x + 6, y + 4)], "#8c3024")
    g.part(g.ell(x, y - 5, 13, 3), SAND, "round", bias=.3); g.part(g.poly([(x - 6, y - 5), (x - 5, y - 11), (x + 5, y - 11), (x + 7, y - 5)], smooth=True), SAND, "round", bias=.4); g.part(g.poly([(x - 6, y - 7), (x + 7, y - 7), (x + 7, y - 5), (x - 6, y - 5)]), RED, "bevel", bevel=1)

    def cam(x, y):
        g.part(g.poly([(x - 5, y - 4), (x + 5, y - 4), (x + 5, y + 4), (x - 5, y + 4)]), DARK, "bevel", bevel=1.4, bias=.6); g.part(g.ell(x + 1, y, 2.8), CYAN, "round", bias=.3); g.part(g.poly([(x - 4, y - 7), (x, y - 7), (x, y - 4), (x - 4, y - 4)]), GREY, "bevel", bevel=1, bias=.5)
    if hit:
        b.arm(1, burnt, (39, 20), burnt, 5); cam(43, 19); star(g, 60, 18, 15, WHITE, 0, .8, 8, .4); star(g, 60, 18, 8, YELLOW, 22, .9, 8, .5)
    else:
        h = b.at(1, 3, 9); b.arm(1, burnt, h, burnt, 5); cam(h[0] + 1, h[1] - 2)
    return g.image()


def coconut_monkey(p):
    """He has a hundred of them and nothing but time."""
    from .mobs1 import CLOAK_
    g = fig(p == 3); hit = p == 3; s = (0, 1.8, -1.8, 0)[p]; t = (0, -1, 0, -2)[p]; floor(g, 22, 12)
    g.part(g.limb([(13, 36 + t), (5, 35), (4, 26), (9, 24)], [3.4, 3, 2.8, 1.6]), CLOAK_, "round", bias=-.1)
    for d in (-1, 1):
        x = 22 + d * 6 + s * d; g.part(g.limb([(22 + d * 4, 36 + t), (x + d, 40), (x, 43)], [6, 5, 4]), CLOAK_, "round", bias=-.3 * (d < 0)); g.part(g.poly([(x - 3, 42), (x + 2, 42), (x + 5, 45.6), (x - 3, 45.6)]), TAN, "bevel", bevel=1.4)
    g.part(g.ell(22, 31 + t, 9, 8.6), CLOAK_, "round"); g.part(g.ell(24, 32 + t, 5.4, 6), TAN, "round", bias=.1, line=False)
    for i in range(7):
        g.part(g.poly([(13 + i * 2.8, 35 + t), (16 + i * 2.8, 35 + t), (15 + i * 3 + s * .4, 41 + t + (i % 2))]), LEAF, "bevel", bevel=1, bias=.2 * (i % 2))
    x, y = 23, 15 + t
    for d in (-1, 1):
        g.part(g.ell(x + d * 9, y, 3.6, 4), CLOAK_, "round", bias=.2); g.part(g.ell(x + d * 9, y, 1.8, 2.2), TAN, "flat", line=False, shadow=False)
    g.part(g.ell(x, y, 9, 8.6), CLOAK_, "round", bias=.4); g.part(g.poly([(x - 5, y - 3), (x + 1, y - 4), (x + 7, y - 3), (x + 8, y + 3), (x + 4, y + 7), (x - 2, y + 7), (x - 5, y + 3)], smooth=True), TAN, "round", bias=.4, line=False)
    for q in (-2, 4):
        g.dots([(x + q, y - 1), (x + q, y), (x + q + 1, y - 1), (x + q + 1, y)], INK); g.px(x + q, y - 1, "#ffffff")
    g.stroke([(x - 1, y + 3), (x + 2, y + 5), (x + 5, y + 3)], "#40240f", smooth=False)
    g.part(g.poly([(x - 10, y - 5), (x - 7, y - 12), (x + 1, y - 14), (x + 8, y - 11), (x + 10, y - 5), (x + 5, y - 6), (x + 2, y - 4), (x - 2, y - 6), (x - 5, y - 4)]), COCO, "round", bias=0); g.dots([(x - 3, y - 11), (x - 2, y - 11), (x - 4, y - 10)], "#f8d090")

    def nut(x, y, r=5.4):
        g.part(g.ell(x, y, r, r * .94), COCO, "round", bias=.1); g.dots([(x - 1, y - 2), (x + 1, y - 2), (x, y)], INK)
    if hit:
        g.part(g.limb([(29, 26 + t), (38, 20), (43, 13)], [5, 4.4, 4]), CLOAK_, "round", bias=.3)
        nut(56, 13); nut(70, 21, 6)
        for y2 in (18, 21, 24):
            g.stroke([(50, y2 - 4), (62, y2)], "#ffffff", 150, smooth=False)
        g.part(g.poly([(83, 14), (89, 18), (86, 21)]), WHITE, "bevel", bevel=1); g.part(g.poly([(82, 28), (90, 27), (86, 23)]), COCO, "bevel", bevel=1)
    else:
        g.part(g.limb([(14, 27 + t), (9, 32 + t), (12, 36 + t)], [5, 4.4, 4]), CLOAK_, "round", bias=-.3); nut(39, 26 + t); g.part(g.limb([(29, 26 + t), (36, 33 + t), (38, 31 + t)], [5, 4.4, 4]), CLOAK_, "round", bias=.3)
    return g.image()


def surfing_shark(p):
    """Never been thrown off. Ate the board that tried."""
    g, t = fig(p == 3), (0, -1.6, 1, -4)[p]; hit = p == 3; r = (0, 1, -1, -2)[p]; floor(g, 24, 18)
    for i in range(6):
        g.part(g.ell(5 + i * 7.6, 44 + math.sin(i * 1.7 + p * 2), 4.6, 2.6), SKY if i % 2 else WHITE, "round", bias=.2)
    g.part(g.poly([(2, 38 + t + r), (8, 35.6 + t + r), (38, 35.6 + t - r), (46, 33 + t - r), (42, 40 + t - r), (8, 41 + t + r)], smooth=True), YELLOW, "round", bias=.2); g.stroke([(5, 38 + t + r), (24, 38 + t), (43, 36 + t - r)], "#dc3c34", smooth=False)
    g.part(g.poly([(12, 27 + t), (4, 22 + t), (2, 31 + t), (11, 34 + t)]), SHARK, "bevel", bevel=1.6, bias=-.2)
    for d in (-1, 1):
        g.part(g.limb([(22 + d * 5, 33 + t), (22 + d * 9, 37 + t)], [6, 5]), SHARK, "round", bias=-.3 * (d < 0))
    g.part(g.poly([(12, 22 + t), (15, 10 + t), (24, 5 + t), (33, 9 + t), (38, 18 + t), (34, 32 + t), (24, 36 + t), (15, 33 + t)], smooth=True), SHARK, "round", bias=.1); g.part(g.poly([(20, 22 + t), (35, 20 + t), (33, 31 + t), (24, 35 + t), (18, 31 + t)], smooth=True), WHITE, "round", line=False)
    g.part(g.poly([(14, 15 + t), (5, 8 + t), (17, 8 + t)]), SHARK, "bevel", bevel=1.6, bias=.1)
    for q in (22, 30):
        lit(g, q, 13 + t, "#ffffff", 3, 3); g.dots([(q + 1, 14 + t), (q + 2, 14 + t), (q + 2, 13 + t)], INK)
    mouth(g, 28, 21 + t, 13, 4 + 3 * hit, 5); g.part(g.limb([(13, 24 + t), (6, 21 + t)], [6, 3]), SHARK, "round", bias=-.2); g.part(g.limb([(34, 25 + t), (43, 21 + t)], [6, 3]), SHARK, "round", bias=.3)
    lei(g, 26, 27 + t, 8, 5)
    if hit:
        g.part(g.poly([(48, 34), (52, 20), (62, 11), (76, 11), (88, 18), (78, 17), (74, 22), (82, 28), (92, 36), (48, 38)], smooth=True), SKY, "round", bias=.1)
        for q in ((76, 11), (84, 15), (70, 10), (88, 20)):
            g.part(g.ell(*q, 3), WHITE, "round", bias=.4)
    return g.image()


def conga(p, a=0):
    """The line never stops. Join it or be joined."""
    shirt, hat, sleeve = ((SHELLB, ORANGE, RED), (PINK, YELLOW, LEAF), (LEAF, PINK, YELLOW), (ORANGE, CYAN, CRIMSON))[a]
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, .98, 3); s = b.s
    b.legs(WHITE, DARK, 5.4)
    for d in (-1, 1):
        x = b.cx + d * 4.4 + (b.s if d < 0 else -b.s * .8)
        for i in range(3):
            g.part(g.poly([(x - 4, 36 + i * 2.6), (x + 4, 36 + i * 2.6), (x + 5, 39 + i * 2.6), (x - 5, 39 + i * 2.6)]), (sleeve, YELLOW, shirt)[i], "bevel", bevel=.9, bias=.1)

    def ruffle(x, y, a_):
        P = along(x, y, a_)
        for i, m in enumerate((shirt, YELLOW, sleeve)):
            g.part(g.poly([P(i * 3, -3.4 - i), P(i * 3 + 3.6, -4 - i), P(i * 3 + 3.6, 4 + i), P(i * 3, 3.4 + i)]), m, "bevel", bevel=1, bias=.2)
        g.part(g.ell(*P(11, 0), 2.6), TAN, "round", bias=.3); return P(12, 0)

    def maraca(x, y, a_):
        P = along(x, y, a_); g.part(g.limb([P(-3, 0), P(5, 0)], 2, smooth=False), WOOD, "round"); g.part(g.ell(*P(9, 0), 4.6), sleeve, "round", bias=.4); g.stroke([P(9, -4), P(9, 4)], "#ffffff", smooth=False)
    q = ruffle(*b.at(-1, 0, 1), 236 + s * 14); maraca(*q, 300 + s * 10)
    b.torso(shirt, 8, 5.8, .1); g.part(g.poly([(b.cx - 2 + b.lean, b.sy - 3), (b.cx + 4 + b.lean, b.sy - 3), (b.cx + 2, 31), (b.cx, 31)]), TAN, "flat", bias=.4); b.belt(sleeve, GOLD, 31, 7)
    x, y = b.hx, b.hy
    b.head(TAN, 6.2, 6.2); g.dots([(x, y - 1), (x, y), (x + 4, y - 1), (x + 4, y)], INK); g.part(g.poly([(x, y + 3), (x + 6, y + 2.6), (x + 4, y + 5.6), (x + 1, y + 5.6)]), WHITE, "flat", bias=.6)
    g.part(g.limb([(x, y + 2), (x + 3, y + 1.4), (x + 6, y + 2)], 1.6), DARK, "round")
    g.part(g.ell(x, y - 5, 11, 2.8), hat, "round", bias=.2); g.part(g.poly([(x - 6, y - 5), (x - 5, y - 10), (x + 6, y - 10), (x + 6, y - 5)]), hat, "bevel", bevel=1.6, bias=.3)
    for i, m in enumerate((RED, YELLOW, LEAF)):
        g.part(g.ell(x - 4 + i * 4.4, y - 11 - (i == 1) * 1.6, 2.8), m, "round", bias=.4)
    if hit:
        g.part(g.limb([b.at(1, 0, 0), (41, 20)], [6, 6]), shirt, "round", bias=.2); q = ruffle(36, 20, 90); maraca(q[0] + 2, q[1], 80)
        for i in range(8):
            Q = along(62, 19, 40 + i * 14); r = 8 + (i * 7) % 16; g.part(g.poly([Q(r, -1.4), Q(r + 3, -1), Q(r + 3, 1.6), Q(r, 1.2)]), (RED, YELLOW, CYAN, PINK)[i % 4], "flat", bias=.6)
        swipe(g, 52, 19, 20, YELLOW, -34, 34, 4, .5)
    else:
        q = ruffle(*b.at(1, 0, 1), 118 - s * 14); maraca(*q, 24 - s * 14)
    return g.image()


LOOKS.put("Captain Pinch", W(captain_pinch), {1: W(captain_pinch, flip=True)}, old=16, tall=1.1)
LOOKS.put("The Big Kahuna", W(kahuna), old=16, tall=1.15); LOOKS.put("Tiki Barkeep", W(tiki_barkeep), old=16, tall=1.05); LOOKS.put("Flaming Tiki", W(flaming_tiki), old=16, tall=1.1, restless=True)
LOOKS.put(["Giant Beach Ball", "Party Beach Ball"], W(beach_ball), old=16, tall=1.05)
LOOKS.put("Party Crab", W(party_crab), {1: W(party_crab, flip=True)}, tall=1.3)
LOOKS.put("Sunburnt Tourist", W(tourist)); LOOKS.put("Coconut Monkey", W(coconut_monkey)); LOOKS.put("Surfing Shark", W(surfing_shark), tall=1.4, restless=True)
LOOKS.put("Conga Dancer", W(conga), {k: W(conga, a=k) for k in (1, 2, 3)}, restless=True)

# ---- Davy Jones' Locker: the drowned crew

DROWN = ramp("#04120e", "#12342c", "#245c4c", "#40907c", "#7cc8a8", "#d4fce4")
WET = ramp("#050a10", "#101f2c", "#1f3a4c", "#345c70", "#5c8c9c", "#a8d0d8")
RUST = ramp("#140604", "#401408", "#702c10", "#a04c20", "#d07c40", "#f4bc84")
PLANK = ramp("#0a0808", "#241e20", "#403638", "#625454", "#8c7c78", "#c4b4a8")


def barnacles(g, pts):
    for x, y in pts:
        g.part(g.ell(x, y, 1.9, 1.6), BONE, "round", bias=-.1); g.px(x, y, INK)


def zombie_pirate(p, senior=False, rage=False):
    """The Locker gives them back their boots, and nothing else."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.08 if senior else .98)
    b.legs(WET, None if senior else DROWN, 6)
    if senior:
        g.part(g.poly([(b.cx - 8 + b.lean, b.sy - 2), (b.cx + 8 + b.lean, b.sy - 2), (b.cx + 11 + b.s * .4, 41), (b.cx + 7, 38), (b.cx + 4, 42), (b.cx, 36), (b.cx - 4, 41), (b.cx - 8, 38), (b.cx - 12 + b.s * .4, 42)]), RUST, "bevel", bevel=2.4)
    b.arm(-1, RUST if senior else WET, b.at(-1, -3, 10 - 8 * rage), DROWN, 5.2)
    if not senior:
        b.torso(WET, 7.8, 5.8)
        for q in (2, 6, 10):
            g.crease([(b.cx - 7 + b.lean, b.sy + q), (b.cx + 7 + b.lean, b.sy + q)], 1)
    ribs(g, b.cx + 2 + b.lean, b.sy + 6, 8, 9, 3, OLDBONE, False)
    b.belt(LEATHER, BRONZE, 31, 7.4)
    x, y = b.hx, b.hy
    b.head(DROWN, 6.2, 6.4); lit(g, x - 1, y - 2, "#ff5c3c" if rage else "#d4ff74", 2, 2); g.part(g.ell(x + 4.6, y - 1, 1.8), DARK, "flat", line=False, shadow=False)
    g.part(g.poly([(x - 2, y + 3), (x + 6, y + 3), (x + 5, y + 5 + 2 * hit), (x - 1, y + 5 + 2 * hit)]), DARK, "flat"); g.dots([(x, y + 3), (x + 2, y + 3), (x + 4, y + 3)], "#faf4de")
    if senior:
        bicorne(g, x, y - 2, RUST, "#d07c40", 1, "skull")
        for i in range(4):
            g.part(g.limb([(x - 4 + i * 2.6, y + 6), (x - 5 + i * 3, y + 10), (x - 4 + i * 2.8, y + 13)], [2, 1.8, .8]), LEAF, "round", bias=-.4)     # weed for a beard
    else:
        bandana(g, x, y, RUST)
    barnacles(g, [(b.cx - 5 + b.lean, b.sy + 2), (b.cx - 6, 28), (x - 4, y + 4), (b.cx + 7, 34)])

    def tool(x, y, a):
        blade(g, x, y, a, 24 if senior else 19, 5.4, RUST, BRONZE, curve=-3 if hit else 3)
        P = along(x, y, a); g.dots([P(12, 1), P(17, 2)], "#7cc8a8")
    if hit:
        swipe(g, 45 + 4 * senior, 24, 25 + 3 * senior, DROWN, -68, 34, 7); tool(46, 24, 86); b.arm(1, RUST if senior else WET, (45, 24), DROWN, 5.4)
    else:
        h = b.at(1, 5, 9 - 8 * rage); tool(h[0], h[1], 18); b.arm(1, RUST if senior else WET, h, DROWN, 5.4)
    return g.image()


def ghost_pirate(p, senior=False, rage=False):
    """The ones who drowned below decks. They still pull the oars."""
    g = fig(p == 3); hit = p == 3; s = b_s = (0, 1.6, -1.6, 3)[p]; b = Man(g, p, 21, 1.1 if senior else .92, 0 if senior else 4); b.t = 0
    m = MISTG; low = [(b.cx + 9 - s, 40), (b.cx + 5 - s * 1.4, 45.4), (b.cx + 1 - s, 40), (b.cx - 3 - s * 1.6, 46), (b.cx - 9 - s, 41)]
    g.part(g.poly([(b.cx - 8 + b.lean, b.sy + 4), (b.cx + 8 + b.lean, b.sy + 4), (b.cx + 8, 33)] + low + [(b.cx - 9, 33)]), m, "round", bias=-.2)
    l = b.at(-1, -4, 8 - 14 * rage); b.arm(-1, m, l, m, 5.4)
    b.torso(m, 8, 6, .1); g.part(g.poly([(b.cx - 8 + b.lean, b.sy - 2), (b.cx - 2 + b.lean, b.sy - 2), (b.cx - 3, 36), (b.cx - 10, 37)]), WET, "bevel", bevel=1.6); g.part(g.poly([(b.cx + 4 + b.lean, b.sy - 2), (b.cx + 8 + b.lean, b.sy - 2), (b.cx + 9, 36), (b.cx + 3, 37)]), WET, "bevel", bevel=1.6, bias=.1); b.belt(LEATHER, BRONZE, 31, 7)
    x, y = b.hx, b.hy
    b.head(m, 6.2, 6.6); lit(g, x - 1, y - 2, "#ff5c4c", 2, 2); lit(g, x + 4, y - 2, "#ff5c4c", 2, 2); g.part(g.ell(x + 2, y + 3.6, 2 + rage, 1.4 + 1.6 * (hit or rage)), DARK, "flat", bias=0)
    if senior:
        g.part(g.poly([(x - 6, y + 1), (x - 3, y + 4), (x + 1, y + 6), (x + 6, y + 4), (x + 6, y + 8), (x + 2, y + 14), (x - 2, y + 11), (x - 5, y + 8)]), GHOST, "bevel", bevel=1.8, bias=.1); bicorne(g, x, y - 2, NAVYC, "#c4dcf0", 1.06, "skull")
        P = along(l[0], l[1], 176 if not rage else 200)
        chain(g, [l, (l[0] - 2, l[1] + 6), (l[0] - 1, l[1] + 12)], IRON, 2.4, 1.2); g.part(g.ell(l[0] - 1, l[1] + 14, 3.4), IRON, "round", bias=.2)
    else:
        bandana(g, x, y, SHELLB)
    if hit:
        b.arm(1, m, (44, 21), m, 5.4)
        if senior:
            chain(g, [(45, 21), (56, 14), (68, 20), (76, 21)], IRON, 2.8, 1.5); g.part(g.ell(82, 21, 7), IRON, "round", bias=.2); g.dots([(80, 17), (81, 17)], "#ffffff")
        else:
            blade(g, 46, 21, 90, 19, 4.4, GHOST, BRONZE, curve=-3); swipe(g, 46, 22, 24, SOUL, -60, 30, 5)
    else:
        h = b.at(1, 5, 8 - 14 * rage); b.arm(1, m, h, m, 5.4)
        if not senior:
            pass
    return g.image()


MISTG = ramp("#0c2030", "#285068", "#4c8098", "#80b4c0", "#c0e4e4", "#ffffff")


def roger(p):
    """The flag's own face, off its flag."""
    g, t = fig(), (0, -1.6, 1, 0)[p]; hit = p == 3
    for i, x in enumerate((13, 19, 26, 33)):
        s = math.sin(p * 2 + i * 1.7) * 2.4; g.part(g.poly([(x - 4, 28 + t), (x + 4, 28 + t), (x + 2 + s, 37 + t), (x - s, 45 - (i % 2) * 3), (x - 3 + s, 37 + t)]), DARK, "bevel", bevel=1.6, bias=.5)
    for d in (-1, 1):
        a, c = (24 - d * 19, 31 + t), (24 + d * 19, 41 + t); g.part(g.limb([a, c], 4, smooth=False), BONE, "round", bias=-.1)
        for q in (a, c):
            for k in (-2, 2):
                g.part(g.ell(q[0] + (k if q is a else k) * .9, q[1] + k * d * -.9, 2.8), BONE, "round", bias=.1)
    skullhead(g, 24, 18 + t, 13, BONE, "#5cf0b8", open=2 + 5 * hit, teeth=5)
    bicorne(g, 23, 10 + t, DARK, "#dccfae", 1.24, None); g.part(g.ell(24, 3 + t, 2.4), RUST, "round", bias=.7)
    g.crease([(14, 12 + t), (17, 16 + t), (15, 20 + t)], -2, smooth=False)
    return g.image()


def ghostfish(p):
    """A shoal of nothing but bones and light."""
    g = fig()
    for i, (x, y, k) in enumerate(((13, 13, .9), (33, 10, .7), (25, 24, 1.15), (9, 33, .75), (38, 35, .95), (22, 40, .7))):
        x += (p % 3) * 1.6 * (1 if i % 2 else -1) + 4 * (p == 3); y += math.sin(p * 2 + i) * 1.4
        g.part(g.poly([(x - 4 * k, y), (x - 9 * k, y - 4 * k), (x - 8 * k, y), (x - 9 * k, y + 4 * k)]), SOUL, "bevel", bevel=1, bias=-.2); g.part(g.limb([(x - 6 * k, y), (x + 3 * k, y)], 1.6, smooth=False), GHOST, "round")
        for q in (-3, 0):
            g.part(g.limb([(x + q * k, y - 3.4 * k), (x + (q + 1) * k, y), (x + q * k, y + 3.4 * k)], 1.3, smooth=False), GHOST, "round", bias=.1)
        g.part(g.poly([(x + 1 * k, y - 4 * k), (x + 6 * k, y - 3 * k), (x + 10 * k, y + (.6 if p != 3 else -1) * k), (x + 6 * k, y + 3.6 * k), (x + 1 * k, y + 3.6 * k)], smooth=True), GHOST, "round", bias=.4); g.dots([(x + 5 * k, y - 1), (x + 5 * k + 1, y - 1)], "#ff5c4c")
    return g.image()


def ship_rat(p):
    """It didn't leave. It was the captain's."""
    g = fig(); hit = p == 3
    x, y = beast(g, p, GREY, PINK, 1, 3, 29, 22, 4.4, tail=lambda g, x, y, s: g.part(g.limb([(x + 2, y + 5), (x - 5, y + 9), (x - 9, y + 3 + s), (x - 8, y - 4)], [3, 2.6, 2, 1]), PINK, "round", bias=-.1), claws=PINK)
    ribs(g, 18, 35, 9, 7, 3, OLDBONE, False)
    hx, hy = x + 2, y - 1
    for d in (-5, 1):
        g.part(g.ell(hx + d, hy - 7, 4, 4.4), GREY, "round", bias=.1); g.part(g.ell(hx + d, hy - 7, 2.2, 2.6), PINK, "flat", bias=-.4, line=False, shadow=False)
    g.part(g.poly([(hx - 8, hy + 3), (hx - 6, hy - 4), (hx, hy - 5), (hx + 6, hy - 1), (hx + 11, hy + 2), (hx + 10, hy + 5), (hx, hy + 7), (hx - 6, hy + 7)], smooth=True), GREY, "round", bias=.4); lit(g, hx + 1, hy - 1, "#5cf0b8", 2, 2); g.part(g.ell(hx + 11, hy + 2, 1.8), PINK, "round", bias=.3)
    g.part(g.poly([(hx + 6, hy + 5), (hx + 9, hy + 5), (hx + 8, hy + 8 + 2 * hit)]), BONE, "flat", bias=1.2, shadow=False)
    if hit:
        g.part(g.poly([(hx, hy + 6), (hx + 7, hy + 6), (hx + 4, hy + 10)]), CRIMSON, "flat", bias=0)
    g.part(g.poly([(hx - 6, hy - 3), (hx - 3, hy - 7), (hx + 3, hy - 6), (hx + 5, hy - 3), (hx - 1, hy - 4)]), RUST, "bevel", bevel=1.2, bias=.2)
    return g.image()


def violent_spirit(p):
    """Drowned angry."""
    g = fig(); hit = p == 3; x, y = spook(g, p, MISTG, 24, 19, 11.4, 26, 5, .1, 1.6); t = (0, -1.6, 1, 0)[p]
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1.4, y - 1), (x + d * 8, y - 6), (x + d * 7, y + 1), (x + d * 3, y + 2)]), DARK, "flat", bias=0); g.dots([(x + d * 4 - 1, y - 2), (x + d * 4, y - 2), (x + d * 4, y - 1)], "#ff3c3c")
        a = (24 + d * 11, 25 + t); h = (24 + d * (17 + hit * 3), (15 if hit else 24) + t); g.part(g.limb([a, (24 + d * 18, 29 + t - hit * 5), h], [6, 5, 4]), MISTG, "round", bias=.2 - .4 * (d < 0))
        for q in (-34, 0, 34):
            spike(g, h[0], h[1], d * 20 + q, 6, 2, GHOST, .4)
    mouth(g, x, y + 7, 13, 6 + 5 * hit, 5, inside=WET)
    for i, a in enumerate((-50, -20, 12, 44)):
        P = along(23, 9 + t, a + math.sin(p * 2 + i) * 8); g.part(g.limb([P(0, 0), P(5, 1.6), P(10, -1)], [4, 3, .8]), MISTG, "round", bias=.3)
    return g.image()


def treasure():
    g = fig(); floor(g, 24, 19); chest(g, 24, 45, 36, 24, 9, PLANK, BRONZE, tongue=False); barnacles(g, [(9, 38), (14, 42), (38, 34), (40, 40), (35, 43)])
    for x, a in ((7, -20), (42, 24)):
        P = along(x, 45, a); g.part(g.limb([P(0, 0), P(8, 2), P(15, -1), P(21, 1)], [3.4, 3, 2.4, .8]), LEAF, "round", bias=-.4)
    return g.image()


def lost_soul(p):
    """Somebody's last breath, still going round."""
    g, t = fig(), (0, -2, 1, 0)[p]; g.halo(24, 26 + t, 19, "#8048dc", 110)
    flame(g, 24, 39 + t, 35, 21, p, VIOLET, 4, -.1, (0, 2, -2, 0)[p]); g.part(g.ell(24, 30 + t, 11, 11), VIOLET, "round", bias=.3)
    hollow(g, 25, 29 + t, "#d4fce4", 3 * (p == 3), 8)
    return g.image()


def lanturn(p, on=True):
    """A lamp fish in a ship's lamp."""
    g = fig(); floor(g, 24, 11)
    if on:
        g.halo(24, 25, 22, "#ffbc34", 120)
    g.part(g.limb([(18, 6), (24, 1), (30, 6)], 2), BRONZE, "round"); g.part(g.poly([(15, 12), (19, 6), (29, 6), (33, 12)]), BRONZE, "bevel", bevel=1.8, bias=.2); g.part(g.poly([(12, 39), (36, 39), (34, 45.4), (14, 45.4)]), BRONZE, "bevel", bevel=1.8)
    g.part(g.poly([(14, 12), (34, 12), (37, 25), (35, 39), (13, 39), (11, 25)], smooth=False), FIRE if on else WET, "round", bias=.1)
    if on:
        q = (0, 2, -2, 0)[p]; g.part(g.poly([(17 + q, 26), (22 + q, 21), (29 + q, 23), (33 + q, 26), (29 + q, 30), (22 + q, 31)], smooth=True), RUST, "round", bias=.3); g.part(g.poly([(18 + q, 26), (13 + q, 22), (14 + q, 30)]), RUST, "bevel", bevel=1); g.dots([(29 + q, 25), (30 + q, 25)], "#ffffff"); g.part(g.limb([(27 + q, 22), (30 + q, 17), (33 + q, 20)], [1.4, 1.2, 1]), RUST, "round"); g.part(g.ell(33 + q, 20, 2), WHITE, "round", bias=1)
    else:
        g.stroke([(17, 17), (16, 24), (17, 30)], "#a8d0d8", 180, smooth=False); g.part(g.limb([(21, 34), (24, 36), (29, 35)], 2.2), OLDBONE, "round", bias=-.4)
    for x in (18, 30):
        g.part(g.limb([(x, 12), (x + (x - 24) * .3, 25), (x, 39)], 1.6), BRONZE, "round", bias=.1)
    barnacles(g, [(15, 41), (32, 43), (31, 9)])
    return g.image()


def barrel(k):
    g = fig(); floor(g, 24, 13); g.part(g.poly([(14, 5), (34, 5), (39, 25), (34, 45.4), (14, 45.4), (9, 25)], smooth=False), PLANK, "round", bias=.1, gain=1.1)
    for x in (16, 21, 27, 32):
        g.crease([(x, 6), (24 + (x - 24) * 1.4, 25), (x, 45)], -1)
    for y, w in ((11, 11.6), (38, 12.4)):
        g.part(g.poly([(24 - w, y), (24 + w, y), (24 + w + .4, y + 3.4), (24 - w - .4, y + 3.4)]), RUST, "bevel", bevel=1, bias=.1)
    g.part(g.ell(24, 5.4, 10, 2.8), PLANK, "round", bias=-.5)
    if k:
        g.part(g.poly([(17, 19), (24, 21), (30, 18), (33, 27), (28, 33), (20, 31)]), DARK, "flat"); eyes(g, 21, 25, "#5cf0b8", 5); barnacles(g, [(14, 29), (12, 24), (34, 31)])
    else:
        g.stroke([(19, 21), (29, 29)], "#c4b4a8", smooth=False); g.stroke([(29, 21), (19, 29)], "#c4b4a8", smooth=False); g.part(g.limb([(12, 45), (10, 34), (14, 27), (11, 20)], [3, 2.6, 2.2, .8]), LEAF, "round", bias=-.5)
    return g.image()


LOOKS.put("Ghost Pirate Sr", W(ghost_pirate, senior=True), {1: W(ghost_pirate, senior=True, rage=True)}, old=16, tall=1.1, restless=True)
LOOKS.put("Lil' Ghost Pirate", W(ghost_pirate), {1: W(ghost_pirate)}, restless=True)
LOOKS.put("Zombie Pirate Sr", W(zombie_pirate, senior=True), {1: W(zombie_pirate, senior=True, rage=True)}, old=16, tall=1.1); LOOKS.put("Zombie Pirate Jr", W(zombie_pirate), tall=1.35)
LOOKS.put("Ghost of Roger", W(roger), old=16, tall=1.05, restless=True); LOOKS.put("School of Ghostfish", W(ghostfish), tall=1.4, restless=True); LOOKS.put("GhostShip Rat", W(ship_rat), tall=1.3)
LOOKS.put("Violent Spirit", W(violent_spirit), tall=1.4, restless=True); LOOKS.put("Sunken Treasure", S(treasure), old=16, tall=1.05); LOOKS.put("Lost Soul", W(lost_soul), tall=1.3, restless=True)
LOOKS.put("Ghost Lanturn On", W(lanturn), tall=1.2, restless=True); LOOKS.put("Ghost Lanturn Off", W(lanturn, on=False), tall=1.2)
LOOKS.put("GhostShip Barrel", ("random", (S(barrel, k=0), S(barrel, k=1)), ()), tall=1.1)

# ---- the Ocean Trench: Thessal's court

MERTAIL = ramp("#02241c", "#0c5444", "#189078", "#38c8a0", "#94f4c8", "#f0fff4")
SLURP = ramp("#0c1c1c", "#30504c", "#587c70", "#88aca0", "#c0d8c8", "#f8fff4")
SQUID = ramp("#1c0428", "#4c1458", "#842c88", "#bc58b4", "#f0a0dc", "#fff0fc")
SEAM = ramp("#081c44", "#1c4c94", "#4084d0", "#80bcf4", "#c8e8ff", "#ffffff")


def fishhead(g, x, y, mat, hit, eye="#fcd040", k=1.0):
    for a in (-46, -18, 10):
        P = along(x - 2 * k, y - 4 * k, a); g.part(g.poly([P(0, -3 * k), P(9 * k, -1), P(0, 3 * k)]), CORAL, "bevel", bevel=1.2, bias=.1)
    g.part(g.poly([(x - 7 * k, y - 1 * k), (x - 4 * k, y - 7 * k), (x + 3 * k, y - 7 * k), (x + 9 * k, y - 1 * k), (x + 8 * k, y + 4 * k), (x + 2 * k, y + 7 * k), (x - 5 * k, y + 5 * k)], smooth=True), mat, "round", bias=.4)
    g.part(g.poly([(x - 5 * k, y + 1 * k), (x - 12 * k, y - 2 * k), (x - 10 * k, y + 3 * k), (x - 12 * k, y + 7 * k), (x - 4 * k, y + 5 * k)]), CORAL, "bevel", bevel=1.4, bias=-.1)
    g.part(g.ell(x + 2 * k, y - 2 * k, 3 * k), SCLERA, "round", bias=.4); g.dots([(x + 2 * k, y - 2 * k), (x + 3 * k, y - 2 * k), (x + 2 * k, y - 1 * k), (x + 3 * k, y - 1 * k)], INK); g.px(x + 1 * k, y - 3 * k, eye)
    if hit:
        g.part(g.ell(x + 6 * k, y + 3 * k, 3 * k, 2.6 * k), CRIMSON, "flat", bias=-.8)
    else:
        g.stroke([(x + 3 * k, y + 4 * k), (x + 6 * k, y + 2.6 * k), (x + 9 * k, y + 3 * k)], INK, smooth=False)
    for q in (0, 2):
        g.crease([(x - 3 * k + q * k, y + 1 * k), (x - 4 * k + q * k, y + 4 * k)], -1, smooth=False)


def fishman(p, warrior=False):
    """Thessal's levy, and the ones who have served a tide or two."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.1 if warrior else .98, 1); m = BLUE if not warrior else MERTAIL
    b.legs(m, CORAL, 5.6); g.part(g.poly([(b.cx - 5, 31), (b.cx - 13, 34), (b.cx - 15, 28), (b.cx - 17, 38), (b.cx - 6, 37)]), m, "bevel", bevel=1.4, bias=-.3)
    l = b.at(-1, -3, 10); b.arm(-1, m, l, m, 5.2); b.torso(m, 8.2, 6)
    g.part(g.poly([(b.cx - 1 + b.lean, b.sy - 1), (b.cx + 6 + b.lean, b.sy - 1), (b.cx + 5, 32), (b.cx, 32)]), SAND, "round", bias=.2, line=False)
    for q in (22, 25, 28):
        g.crease([(b.cx, q), (b.cx + 5, q)], -1)
    if warrior:
        g.part(g.poly([(b.cx - 8 + b.lean, b.sy - 3), (b.cx + 8 + b.lean, b.sy - 3), (b.cx + 7, b.sy + 4), (b.cx + b.lean, b.sy + 7), (b.cx - 7, b.sy + 4)]), GOLD, "bevel", bevel=1.6, bias=.1); g.part(g.ell(b.cx + b.lean, b.sy + 1, 2.6), PINK, "round", bias=.5)
        g.part(g.ell(l[0], l[1], 7.4, 8), CORAL, "round", bias=0)
        for a in range(-60, 61, 30):
            P = along(l[0], l[1] + 7, a); g.crease([P(2, 0), P(13, 0)], -1, smooth=False)
        for d in (-1, 1):
            q = b.at(d, 0, -2); spike(g, q[0], q[1], d * 30, 8, 5, CORAL, .2)
    g.part(g.poly([(b.cx - 7, 30), (b.cx + 7, 30), (b.cx + 6, 37), (b.cx + 1, 35), (b.cx - 2, 39), (b.cx - 7, 36)]), LEAF, "bevel", bevel=1.6, bias=-.3)
    fishhead(g, b.hx, b.hy + 1, m, hit)

    def tool(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-15, 0), P(17, 0)], 2.2, smooth=False), CORAL if not warrior else GOLD, "round", bias=-.1)
        m2 = BONE if not warrior else GOLD
        if warrior:
            g.part(g.limb([P(17, -6), P(17, 6)], 2.4, smooth=False), m2, "round")
            for q in (-6, 0, 6):
                g.part(g.poly([P(17, q - 1.4), P(25, q - 1.8), P(29 - (q != 0) * 2, q), P(25, q + 1.8), P(17, q + 1.4)]), m2, "bevel", bevel=1, bias=.4)
        else:
            g.part(g.poly([P(16, -1), P(19, -4), P(28, 0), P(19, 4), P(16, 1)]), m2, "bevel", bevel=1.4, bias=.3)
    if hit:
        tool(49, 24, 90); b.arm(1, m, (46, 24), m, 5.4)
        for y2 in (17, 31):
            g.part(g.ell(82, y2, 2.6), SKY, "round", bias=.6); g.part(g.ell(88, y2 + 3, 1.6), SKY, "round", bias=.6)
    else:
        h = b.at(1, 5, 8); tool(h[0], h[1], 5); b.arm(1, m, h, m, 5.4)
    return g.image()


def sea_beast(p):
    """It has never seen the light. It has a lamp of its own for you."""
    g = fig(p == 3); hit = p == 3; t = (0, -1, 1, 0)[p]; s = (0, 1.6, -1.6, 0)[p]; floor(g, 24, 17)
    for d in (-1, 1):
        for i in range(3):
            q = math.sin(p * 2 + i * 2 + d) * 1.6; g.part(g.limb([(24 + d * (6 + i * 3), 36), (24 + d * (13 + i * 3), 35 + i * 2), (24 + d * (12 + i * 3.4) + q, 45)], [4.6, 3.6, 1]), CRIMSON, "round", bias=-.2 - .3 * (d < 0))
    g.part(g.poly([(5, 28 + t), (9, 15 + t), (24, 9 + t), (39, 15 + t), (43, 28 + t), (37, 41), (24, 43), (11, 41)], smooth=True), CORAL, "round", bias=-.1)
    for x, y, a in ((12, 14, -38), (19, 10, -14), (29, 10, 14), (36, 14, 38)):
        spike(g, x, y + t, a, 8, 5, CRIMSON, .1)
    mouth(g, 24.6, 32 + t, 32, 12 + 5 * hit, 8, inside=CRIMSON)
    for q in (14, 33):
        g.part(g.ell(q, 20 + t, 4), YELLOW, "round", bias=.4); g.dots([(q + 1, 19 + t), (q + 1, 20 + t), (q + 1, 21 + t)], INK)
    lx, ly = (42, 6 + t) if not hit else (60, 14); g.part(g.limb([(24, 11 + t), (31, 1 + t), ((lx + 33) / 2, 2 + t), (lx, ly - 3)], [3, 2.6, 2.2, 1.6]), CORAL, "round"); g.halo(lx, ly, 9 + 5 * hit, "#c4fffc", 150); g.part(g.ell(lx, ly, 3.4 + hit * 2), CYAN, "round", bias=1)
    if hit:
        for a in (50, 78, 106, 134):
            Q = along(60, 14, a); g.part(g.poly([Q(10, -1.6), Q(24, 0), Q(10, 1.6)]), CYAN, "bevel", bevel=1, bias=.7)
    return g.image()


def giant_squid(p):
    """An eye, and a great many arms to bring you nearer to it."""
    g = fig(p == 3); hit = p == 3; t = (0, -1.4, 1, 0)[p]
    for i in range(7):
        a = 118 + i * 20.6; w = math.sin(p * 2.1 + i * 1.3) * 10; P = along(23, 26 + t, a + w); Q = along(23, 26 + t, a - w)
        g.part(g.limb([P(6, 0), Q(14, 3 * (-1) ** i), P(22, -2 * (-1) ** i)], [6, 4.4, 1]), SQUID, "round", bias=-.3 + .3 * (i % 2))
        g.dots([Q(12, 2), Q(15, 2)], "#fff0fc")
    g.part(g.poly([(12, 24 + t), (11, 13 + t), (17, 5 + t), (24, 0 + t), (31, 5 + t), (36, 13 + t), (35, 25 + t), (24, 31 + t)], smooth=True), SQUID, "round", bias=.1)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 6, 4 + t), (24 + d * 18, 7 + t), (24 + d * 13, 14 + t), (24 + d * 10, 12 + t)]), SQUID, "bevel", bevel=1.6, bias=.1 - .4 * (d < 0))
    for x, y, r in ((18, 10, 1.8), (28, 8, 2.2), (31, 14, 1.6), (22, 5, 1.4)):
        g.part(g.ell(x, y + t, r), PINK, "round", bias=0, line=False, shadow=False)
    eyeball(g, 24, 21 + t, 7, YELLOW, 1.8, .06 * hit, None, slit=True)
    if hit:
        for y2, q in ((14, 74), (26, 86), (36, 72)):
            g.part(g.limb([(32, 26), (46, y2 + 4), (60, y2 - 4), (q, y2)], [6, 6, 5, 4]), SQUID, "round", bias=.2); g.part(g.poly([(q - 3, y2 - 3), (q + 5, y2 - 4), (q + 9, y2), (q + 5, y2 + 4), (q - 3, y2 + 3)], smooth=True), PINK, "round", bias=.2)
            for k in (46, 53, 60):
                g.dots([(k, y2 + 2 - (k - 46) * .3)], "#fff0fc")
    return g.image()


def sea_mare(p):
    """A horse to the shoulder, foam after that."""
    g = fig(p == 3); hit = p == 3; s = (0, 1.4, -1.4, 0)[p]; t = (0, -1, 0, -2)[p]; floor(g, 22, 17)
    g.part(g.limb([(16, 32 + t), (8, 38), (3, 32 + s), (6, 25 + s)], [11, 8, 5, 3]), MERTAIL, "round", bias=0); g.part(g.poly([(6, 27 + s), (0, 17 + s), (7, 20 + s), (12, 15 + s), (9, 26 + s)]), TEAL, "bevel", bevel=1.6, bias=.2)
    for d, hx in ((-1, 27), (1, 32)):
        up = 8 if hit else 0; fx = hx + s * d + up; g.part(g.limb([(hx, 32 + t), (fx + 1, 38 - up), (fx, 43 - up * 1.2)], [6, 4.4, 3.4]), SEAM, "round", bias=-.4 * (d < 0)); g.part(g.poly([(fx - 3, 42 - up * 1.2), (fx + 2, 42 - up * 1.2), (fx + 5, 45.6 - up * 1.2), (fx - 4, 45.6 - up * 1.2)]), TEAL, "bevel", bevel=1.2, bias=.2)
    g.part(g.poly([(11, 30 + t), (17, 23 + t), (30, 21 + t), (37, 27 + t), (34, 36 + t), (22, 38 + t), (12, 38 + t)], smooth=True), SEAM, "round", bias=0)
    g.part(g.limb([(31, 28 + t), (34, 19 + t), (36, 12 + t)], [12, 9, 7.6]), SEAM, "round", bias=.2)
    for i, (x, y) in enumerate(((31, 7), (28, 12), (26, 18), (25, 24))):
        P = along(x + 2, y + t, -108 + i * 10 + p * 5); g.part(g.poly([P(-3, -3), P(8, -3), P(13, 1), P(7, 3), P(-2, 4)], smooth=True), TEAL, "bevel", bevel=1.6, bias=.1 + .2 * (i % 2))
    hx, hy = 37, 10 + t
    for d in (-2, 2):
        g.part(g.poly([(hx + d - 2, hy - 3), (hx + d - 1, hy - 10), (hx + d + 2, hy - 4)]), SEAM, "bevel", bevel=1, bias=.2)
    g.part(g.poly([(hx - 5, hy), (hx - 3, hy - 5), (hx + 2, hy - 5), (hx + 9, hy + 3), (hx + 9, hy + 7), (hx + 4, hy + 8), (hx - 2, hy + 5)], smooth=True), SEAM, "round", bias=.5); g.dots([(hx + 1, hy - 1), (hx + 2, hy - 1), (hx + 1, hy), (hx + 2, hy)], INK); g.px(hx + 1, hy - 1, "#ffffff"); g.px(hx + 8, hy + 4, INK)
    if hit:
        for y2, q in ((16, 60), (26, 70), (34, 58)):
            swipe(g, q, y2, 12, SKY, -50, 50, 5, .3)
    return g.image()


def coral_bomb(p, small=False):
    """A reef in a fist. It's about to open."""
    g, q = fig(), (0, 1, -.6, 2.4)[p]; g.halo(24, 25, 21, "#ff94dc", 90 + 30 * (p == 3)); m = PINK if not small else SQUID
    n = 10 if not small else 7
    for i in range(n):
        P = along(24, 25, i * 360 / n + 9); r = 19 + q + 2 * (i % 2)
        g.part(g.limb([P(9, 0), P(r - 5, 0)], [6, 4.4], smooth=False), m, "round", bias=-.2 + .4 * (i % 2)); g.part(g.ell(*P(r - 4, 0), 3.2), m, "round", bias=.4)
    g.part(g.ell(24, 25, 13 + q * .6), m, "round", bias=.1); g.part(g.ell(25, 26, 6 + q), FIRE if not small else CYAN, "round", bias=.5)
    for x, y in ((17, 18), (31, 17), (15, 29), (22, 14)):
        g.part(g.ell(x, y, 1.8), WHITE, "round", bias=.2, line=False)
    return g.image()


def ink_bubble(p):
    """Something swims in it. Don't."""
    g, t = fig(), (0, -1.4, 1, 0)[p]; r = 18 + (p == 3) * 2
    g.part(g.ell(24, 24 + t, r), TAR_, "round", bias=0, gain=1.2)
    for i in range(3):
        a = i * 2.1 + p * .8; pts = [(24 + math.cos(a + q * .5) * (12 - q * 2), 24 + t + math.sin(a + q * .5) * (12 - q * 2)) for q in range(5)]; g.stroke(pts, "#5c3ccc", 200)
    eyes(g, 20, 24 + t, "#ff94dc", 6)
    g.dots([(14 + i, 13 + t - i) for i in range(4)] + [(13, 15 + t), (13, 14 + t), (14, 14 + t), (15, 13 + t), (16, 12 + t)], "#ffffff"); g.part(g.ell(40, 39 + t, 3), TAR_, "round", bias=.5); g.part(g.ell(9, 40 + t, 2.2), TAR_, "round", bias=.5)
    return g.image()


TAR_ = ramp("#04020c", "#0c0820", "#1a1440", "#302870", "#5c54b4", "#d0ccff")


def sea_slurp(p):
    """Slow, sorry-looking, and holding a grudge."""
    g = fig(); w, h = ((16, 27), (18, 24), (15, 30), (15, 34))[p]; floor(g, 24, 18); top = 45.4 - h; slime(g, 24, 45.4, w, h, SLURP, drips=((-15, 3), (13, 4), (2, 3)))
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 5, top + 5), (24 + d * 8, top - 1), (24 + d * 9, top - 5)], [4, 3, 2.6]), SLURP, "round", bias=.3); g.part(g.ell(24 + d * 9, top - 6, 3), YELLOW, "round", bias=.4); g.dots([(24 + d * 9, top - 7), (24 + d * 9, top - 6)], INK)
    g.part(g.ell(25, top + h * .52, 6, 3 + 3 * (p == 3)), DARK, "flat"); g.dots([(21, top + h * .46), (25, top + h * .46), (28, top + h * .46)], "#ffffff")
    for x, y in ((13, 38), (34, 34), (32, 41), (18, 42)):
        g.part(g.ell(x, y, 2), TEAL, "round", bias=0, line=False, shadow=False)
    return g.image()


def slurp_home(small=False):
    """A sponge with more doors than it needs."""
    g = fig(); floor(g, 24, 18); m = SQUID
    towers = ((24, 41, 13),) if small else ((11, 33, 8), (37, 30, 8.6), (24, 42, 11))
    for x, h, w in towers:
        h = h * (.72 if small else 1)
        g.part(g.poly([(x - w * .7, 45.4), (x - w, 45.4 - h * .5), (x - w * .8, 45.4 - h), (x + w * .8, 45.4 - h), (x + w, 45.4 - h * .5), (x + w * .7, 45.4)], smooth=False), m, "round", bias=.1); g.part(g.ell(x, 45.4 - h, w * .84, w * .36), m, "round", bias=.4); g.part(g.ell(x, 45.4 - h, w * .54, w * .2), DARK, "flat", line=False, shadow=False)
        for dx, dy, r in ((-.4, .3, .22), (.4, .5, .26), (-.1, .72, .18), (.5, .22, .14)):
            g.part(g.ell(x + dx * w, 45.4 - h * (1 - dy), r * w, r * w * .9), DARK, "flat", bias=0, line=False, shadow=False)
    if not small:
        g.part(g.ell(28, 23, 3, 2.8), DARK, "flat"); g.dots([(27, 22), (30, 22)], "#fcd040")
        for x, y, r in ((14, 5, 2), (18, 1.6, 1.4), (38, 7, 2)):
            g.part(g.ell(x, y, r), SKY, "round", bias=.6)
    return g.image()


@large
def sea_horse(p):
    """Tall as a mast, plated like a ship, and in a mood."""
    g = big(p == 3); hit = p == 3; t = (0, -1.4, 1, 0)[p]; m = ORANGE
    g.part(g.limb([(24, 32 + t), (22, 39 + t), (28, 43 + t), (32, 39 + t), (28, 37 + t)], [9, 6.6, 4.6, 3, 1.4]), m, "round", bias=-.1)
    g.part(g.poly([(15, 18 + t), (6, 14 + t + p % 2), (4, 22 + t), (7, 28 + t - p % 2), (15, 27 + t)]), CORAL, "bevel", bevel=1.8, bias=.1)
    for y in (17, 21, 25):
        g.crease([(5, y + t), (14, 22 + t)], -1, smooth=False)
    g.part(g.poly([(14, 17 + t), (24, 11 + t), (32, 18 + t), (33, 28 + t), (26, 36 + t), (18, 34 + t), (13, 26 + t)], smooth=True), m, "round", bias=0)
    g.part(g.poly([(25, 16 + t), (32, 19 + t), (32, 28 + t), (26, 34 + t), (23, 26 + t)], smooth=True), SAND, "round", bias=.1, line=False)
    for y in (19, 23, 27, 31):
        g.crease([(24, y + t), (32, y + 1 + t)], -1)
    for x, y, a in ((14, 16, -60), (12, 22, -86), (13, 28, -110), (18, 11, -40)):
        spike(g, x, y + t, a, 5, 3.4, CRIMSON, .1)
    x, y = 25, 8 + t
    for a in (-60, -34, -8, 18):
        spike(g, x - 1, y - 3, a, 9, 4, CORAL, .2)
    g.part(g.poly([(x - 8, y + 4), (x - 5, y - 4), (x + 3, y - 5), (x + 8, y), (x + 5, y + 7), (x - 4, y + 9)], smooth=True), m, "round", bias=.4)
    g.part(g.limb([(x + 5, y + 2), (x + 16, y + 4)], [6, 4.4], smooth=False), m, "round", bias=.4); g.part(g.ell(x + 17, y + 4, 2.4, 3.4), CORAL, "round", bias=.2); g.part(g.ell(x + 18, y + 4, 1.2, 1.8), DARK, "flat", line=False, shadow=False)
    lit(g, x + 1, y - 1, "#fcd040", 4, 3); g.dots([(x + 2.4, y - 1), (x + 2.4, y - .4), (x + 2.4, y + .2)], INK); g.stroke([(x - 1, y - 2.4), (x + 4, y - 1.4)], "#80300a", smooth=False)
    if hit:
        for q, r in ((54, 4), (65, 5.4), (79, 7)):
            g.part(g.ell(q, 12 + (q - 54) * .1, r), SKY, "round", bias=.3); g.dots([(q - r * .5, 12 - r * .5), (q - r * .5 + 1, 12 - r * .5)], "#ffffff")
    return g.image()


@large
def wounded(p):
    from .second import thessal
    a = np.array(thessal(p)).astype(float); on = a[..., 3] > 0; g_ = a[..., :3].mean(-1, keepdims=True); c = a[..., :3] * .55 + g_ * .3 + np.array([38, 6, 10])
    a[..., :3] = np.where(on[..., None], np.clip(c, 0, 255), a[..., :3]); return Image.fromarray(a.astype("uint8"), "RGBA")


def coral_gift(n):
    """What the reef gives those who spare it: a pearl in fire coral, and less of it each time."""
    g = fig(); k = (1, .78, .5)[n]; floor(g, 24, 15 * k); y = 45 - 17 * k; g.halo(24, y, 21 * k, "#ffbc34", 110)
    for i in range(7):
        P = along(24, 45 - 8 * k, -84 + i * 28); g.part(g.limb([P(4 * k, 0), P(14 * k, 2 * (-1) ** i), P(22 * k, 0)], [5 * k, 4 * k, 2.4 * k]), CORAL, "round", bias=-.1 + .3 * (i % 2)); g.part(g.ell(*P(22 * k, 0), 2.6 * k), CORAL, "round", bias=.4)
    g.part(g.ell(24, y, 11 * k), YELLOW, "round", bias=.4); g.dots([(24 - 5 * k, y - 5 * k), (25 - 5 * k, y - 5 * k), (24 - 5 * k, y - 4 * k)], "#ffffff")
    g.part(g.poly([(24 - 15 * k, 45.4), (24 - 11 * k, 45 - 8 * k), (24, 45 - 5 * k), (24 + 11 * k, 45 - 8 * k), (24 + 15 * k, 45.4)]), CORAL, "round", bias=.1)
    return g.image()


LOOKS.put("Fishman", W(fishman), tall=1.25); LOOKS.put("Fishman Warrior", W(fishman, warrior=True), old=16, tall=1.05)
LOOKS.put("Deep Sea Beast", W(sea_beast), old=16, tall=1.2); LOOKS.put("Giant Squid", W(giant_squid), old=16, tall=.95, restless=True)
LOOKS.put("Sea Mare", W(sea_mare), old=16, tall=1.1); LOOKS.put("Coral Bomb Big", W(coral_bomb), tall=1.1, restless=True); LOOKS.put("Coral Bomb Small", W(coral_bomb, small=True), tall=1.3, restless=True)
LOOKS.put("Ink Bubble", W(ink_bubble), tall=1.0, restless=True); LOOKS.put("Grey Sea Slurp", W(sea_slurp), tall=1.25); LOOKS.put("Sea Slurp Home", S(slurp_home), {1: S(slurp_home, small=True)}, old=16, tall=1.0)
LOOKS.put("Sea Horse", W(sea_horse), old=16, tall=1.3, restless=True); LOOKS.put("Coral Gift", S(coral_gift, n=0), {1: S(coral_gift, n=1), 2: S(coral_gift, n=2)}, tall=1.25)
LOOKS.put("Thessal the Mermaid Goddess Wounded", W(wounded), {1: W(wounded)}, old=8, tall=1.15, restless=True)
