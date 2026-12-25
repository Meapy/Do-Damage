"""The Elder Sprite World, the Elder Lair of Draconis, the Elder Haunted Cemetery and the Elder Ice Cave:
everything in them but their bosses."""
import math

from .colours import AMETH, AZURE, BARK, CRIM, FIN, GOLDEN, OBSID, PALESTONE, SLATE, VENOMG, VERID
from .mob import *  # noqa: F401,F403
from .mob import along, Looks, Man, S, W
from .mobs2 import CLOAKB, CRYPT, GRAVEV, MIST, MUD, SCORCH, crown, epaul, fiendface, helm

LOOKS = Looks()


def claw_foot(g, x, y, mat, r=4.0, bias=0.2, horn=BONE):
    g.part(g.ell(x + 1, y - 1.6, r, 2.6), mat, "round", bias=bias)
    for q in (-.4, .3, 1):
        spike(g, x + 1 + q * r, y - 1.4, 118, 2.8, 1.8, horn, .4)


def dhead(g, x, y, k, mat, under, eye, jaw=0.0, horns=(), horn=BONE, shut=False, dead=False, ivory=False, brow=True):
    """A dragon's head looking right: its middle at (x, y), the snout reaching 11k past it."""
    for a, ln, w, bend in horns:
        spike(g, x - 2 * k, y - 3 * k, a, ln * k, w * k, horn, .3, bend * k)
    if jaw:
        g.part(g.poly([(x, y + 1 * k), (x + 10 * k, y + 2 * k), (x + 9 * k, y + 3.4 * k + jaw), (x + 1 * k, y + 4 * k + jaw * .6)]), CRIMSON if not dead else SOUL, "flat", bias=-1.2)
    g.part(g.poly([(x - 4 * k, y + 1.6 * k), (x + 3 * k, y + 2.6 * k + jaw * .6), (x + 10 * k, y + 2.8 * k + jaw), (x + 9 * k, y + 4.8 * k + jaw), (x + 1 * k, y + 5.8 * k + jaw * .7), (x - 4 * k, y + 4 * k)]), under, "bevel", bevel=1.2 * k, bias=.1)
    g.part(g.poly([(x - 5.6 * k, y - 1 * k), (x - 3 * k, y - 5 * k), (x + 2 * k, y - 5 * k), (x + 5 * k, y - 2.2 * k), (x + 10 * k, y - 1.8 * k), (x + 11.6 * k, y + .6 * k), (x + 10.4 * k, y + 2.8 * k), (x + 3 * k, y + 2.6 * k), (x - 2 * k, y + 4 * k), (x - 5.4 * k, y + 2.4 * k)]), mat, "round", bias=.6)
    for q in (4.4, 6.8, 9.2):     # teeth
        g.part(g.poly([(x + (q - .8) * k, y + 2.4 * k), (x + (q + .8) * k, y + 2.4 * k), (x + q * k, y + 4.8 * k)]), BONE if not dead else OLDBONE, "flat", bias=1.4, line=False, shadow=False)
    g.px(x + 9.6 * k, y - .6 * k, "#08060c")
    if brow:
        g.part(g.limb([(x - 2 * k, y - 4.8 * k), (x + 2 * k, y - 4.2 * k), (x + 5 * k, y - 2.6 * k)], [2 * k, 2 * k, 1 * k]), mat, "round", bias=1.1)
    if shut:
        g.stroke([(x - .4 * k, y - 1.4 * k), (x + 3.6 * k, y - .8 * k)], "#08060c", smooth=False)
        g.stroke([(x - .4 * k, y - .8 * k), (x + 3.2 * k, y - .2 * k)], "#08060c", smooth=False)
    else:
        g.part(g.poly([(x - 1.2 * k, y - 3 * k), (x + 4.6 * k, y - 1.6 * k), (x + 3 * k, y + .2 * k), (x - .2 * k, y - .2 * k)]), DARK, "flat", bias=-1, shadow=False)
        g.dots([(x + .6 * k + i, y - 1.9 * k + j) for i in range(4) for j in range(2) if (i, j) != (3, 0)], eye); g.dots([(x + 1.4 * k, y - 1.9 * k), (x + 1.4 * k + 1, y - 1.9 * k)], "#ffffff")

# ---- the Sprite World: five colours and the god they came out of

GLIM = {
    "fire": (FIRE, EMBER, "#ffe478"), "ice": (CYAN, SKY, "#ffffff"), "magic": (VIOLET, PINK, "#ffd0f0"),
    "nature": (LEAF, EARTH, "#e0ffa0"), "darkness": (NIGHTSKY, VIOLET, "#ff5cc8"), "god": (WHITE, YELLOW, "#ffd84c"),
    "earth": (EARTH, LEAF, "#e0ffa0"), "air": (GHOST, SKY, "#ffffff"), "water": (BLUE, CYAN, "#ffffff"),
}


def motes(g, p, mat, n=5, r=20, x=24, y=24):
    for i in range(n):
        a = i * 360 / n + p * 22; P = along(x, y, a); g.part(g.ell(*P(r - (i % 2) * 2, 0), 1.6 + (i % 2) * .5), mat, "round", bias=.6, line=False, shadow=False)


def sprite(p, kind, wild=False):
    """A sprite: a small body, big wings, and its element standing up off its head. The wild ones wear leaves."""
    m, w, eye = GLIM[kind]; g = fig(p == 3); hit = p == 3; t = (0, -2, 1, -1)[p]; f = (0, 10, -14, 12)[p]
    lightc = {"fire": "#fc7c14", "ice": "#64ecf0", "magic": "#c070ff", "nature": "#98e070", "darkness": "#8048dc"}[kind]
    g.halo(23, 24 + t, 21, lightc, 80)
    for d in (-1, 1):
        for a, ln, wd in ((58 - f, 21, 10), (112 - f * .6, 15, 8)):
            Q = along(23 + d * 3, 24 + t, d * a); g.part(g.poly([Q(0, -1), Q(ln * .5, -wd * .5), Q(ln, -wd * .1), Q(ln * .8, wd * .5), Q(0, 2)], smooth=True), w, "round", bias=.2 - .4 * (d < 0)); g.stroke([Q(2, 0), Q(ln - 3, 0)], "#ffffff", 150, smooth=False)
    if kind in ("ice", "darkness"):
        g.part(g.poly([(17, 28 + t), (29, 28 + t), (27, 36 + t), (23, 45 + t), (20, 36 + t)]), m, "bevel", bevel=2, bias=0)
    else:
        g.part(g.poly([(16, 27 + t), (30, 27 + t), (28, 35 + t), (24 + (p - 1), 45 + t), (19, 36 + t)], smooth=True), m, "round", bias=-.1)
    for d in (-1, 1):
        if hit and d > 0:
            continue
        g.part(g.limb([(23 + d * 6, 27 + t), (23 + d * 10, 32 + t), (23 + d * 8, 36 + t)], [4, 3.4, 2.6]), m, "round", bias=.2 - .4 * (d < 0))
    g.part(g.ell(23, 29 + t, 6.6, 6), m, "round", bias=.1)
    if wild:
        for i in range(5):
            g.part(g.poly([(16 + i * 3, 32 + t), (19 + i * 3, 32 + t), (17.4 + i * 3.2, 39 + t + i % 2)]), LEAF if kind != "nature" else EARTH, "bevel", bevel=1, bias=.3 * (i % 2))
    x, y = 24, 17 + t
    if kind == "fire":
        flame(g, x, y + 2, 18, 17, p, FIRE, 4)
    if kind == "ice":
        for a, ln in ((-52, 12), (-24, 16), (4, 19), (32, 15), (58, 11)):
            spike(g, x, y, a, ln, 5, CYAN, .2)
    if kind == "magic":
        for a in (-50, 50):
            P = along(x, y, a); g.part(g.limb([P(3, 0), P(11, -3 * (a > 0) + 3 * (a < 0)), P(15, 0)], [5, 3.4, 1]), VIOLET, "round", bias=.2)
        star(g, x, y - 10, 6.4, YELLOW, p * 15, .6)
    if kind == "nature":
        for i, a in enumerate((-60, -30, 0, 30, 60)):
            P = along(x, y, a); g.part(g.poly([P(4, -3), P(11, -4), P(17, 0), P(11, 4), P(4, 3)], smooth=True), LEAF, "bevel", bevel=1.4, bias=.3 * (i % 2))
        g.part(g.ell(x + 6, y - 7, 2.4), RED, "round", bias=.4)
    if kind == "darkness":
        for d in (-1, 1):
            g.part(g.limb([(x + d * 5, y - 4), (x + d * 10, y - 8), (x + d * 6, y - 16)], [5, 4, .8]), NIGHTSKY, "round", bias=.5)
        for q in ((x - 1, y - 12), (x + 1, y - 9), (x - 3, y - 15)):
            star(g, *q, 1.8, YELLOW, 0, 1)
    g.part(g.ell(x, y, 8, 7.4), m, "round", bias=.4)
    for d in (-1, 1):
        ex = x + 1 + d * 3.4; g.part(g.ell(ex, y, 2.2, 3), DARK if kind != "darkness" else VIOLET, "flat", bias=0 if kind != "darkness" else 1, line=False, shadow=False); g.dots([(ex - .4, y - 1), (ex - .4, y - 2)], "#ffffff")
    if hit:
        g.part(g.ell(x + 1.4, y + 4.6, 2, 1.6), CRIMSON, "flat", bias=0, line=False, shadow=False)
    else:
        g.stroke([(x, y + 4), (x + 1, y + 5), (x + 3, y + 4)], INK, smooth=False)
    if hit:
        g.part(g.limb([(29, 27 + t), (38, 24), (43, 23)], [4, 3.6, 2.8]), m, "round", bias=.3)
        if kind == "fire":
            for q, r in ((54, 4), (66, 6), (81, 8)):
                g.part(g.poly([(q - r * 1.8, 22), (q, 22 - r), (q + r, 22), (q, 22 + r)], smooth=True), FIRE, "round", bias=.4)
        elif kind == "ice":
            for y2, q in ((14, 60), (23, 72), (32, 60)):
                g.part(g.poly([(q - 9, y2), (q, y2 - 3.4), (q + 14, y2), (q, y2 + 3.4)]), CYAN, "bevel", bevel=1.6, bias=.3)
        elif kind == "magic":
            for q, y2, r in ((56, 16, 6), (69, 27, 7), (84, 18, 8)):
                star(g, q, y2, r, (PINK, VIOLET, YELLOW)[(q // 10) % 3], 20, .5, 5, .46)
        elif kind == "nature":
            for i, (q, y2) in enumerate(((54, 16), (63, 27), (74, 17), (85, 25))):
                P = along(q, y2, 70 + i * 24); g.part(g.poly([P(-6, 0), P(0, -4), P(8, 0), P(0, 4)], smooth=True), LEAF, "bevel", bevel=1.4, bias=.3)
        else:
            g.halo(70, 22, 14, "#8048dc", 130); g.part(g.ell(70, 22, 10), NIGHTSKY, "round", bias=.2); g.part(g.ell(74, 20, 8), VIOLET, "round", bias=-.2, line=False); g.part(g.ell(75, 19, 6), DARK, "flat", line=False, shadow=False)
    else:
        motes(g, p, m, 4, 21, 23, 24 + t)
    return g.image()


def sprite_god(p):
    """What the Native sprites pray to: all five elements round one still face."""
    g = fig(p == 3); hit = p == 3; t = (0, -1.4, 1, -1)[p]; f = (0, 8, -10, 14)[p]; g.halo(23, 22 + t, 22, "#fff094", 100)
    for d in (-1, 1):
        for i, (a, ln, m) in enumerate(((46, 24, PINK), (74, 25, YELLOW), (102, 22, LEAF), (128, 18, SKY))):
            Q = along(23 + d * 3, 23 + t, d * (a - f)); g.part(g.poly([Q(0, -2), Q(ln * .5, -4.6), Q(ln, 0), Q(ln * .6, 4), Q(0, 2)], smooth=True), m, "round", bias=.2 - .4 * (d < 0))
    g.part(g.poly([(16, 26 + t), (30, 26 + t), (32, 36 + t), (28, 43 + t), (24, 39 + t), (20, 45 + t), (16, 37 + t)]), WHITE, "bevel", bevel=2.4, bias=0)
    g.part(g.ell(23, 27 + t, 8, 6.4), WHITE, "round", bias=.1); star(g, 23, 30 + t, 5, YELLOW, 0, .5, 5, .5)
    x, y = 23.6, 15 + t
    for i, (a, m) in enumerate(((-62, FIRE), (-31, YELLOW), (0, LEAF), (31, CYAN), (62, VIOLET))):
        spike(g, x, y, a, 15 - (i % 2) * 2, 5.4, m, .3)
    g.part(g.ell(x, y, 8, 8), WHITE, "round", bias=.5)
    for d in (-1, 1):
        g.stroke([(x + 1 + d * 5, y), (x + 1 + d * 3, y + 1), (x + 1 + d * 1.6, y)], "#7888a4" if not hit else "#ffd84c", smooth=False)
    if hit:
        for d in (-1, 1):
            lit(g, x + 1 + d * 3, y - 1, "#ffd84c", 2, 3)
    g.part(g.ell(x + 1, y - 4, 1.8), YELLOW, "round", bias=.6); g.stroke([(x, y + 4), (x + 3, y + 4)], "#7888a4", smooth=False)
    l = (12, 32 + t); g.part(g.limb([(17, 26 + t), (11, 30 + t), l], [5, 4.4, 3.4]), WHITE, "round", bias=-.2)
    if hit:
        g.part(g.limb([(29, 26 + t), (42, 22)], [5, 3.6]), WHITE, "round", bias=.3)
        for i, m in enumerate((FIRE, YELLOW, LEAF, CYAN, VIOLET)):
            Q = along(46, 22, 66 + i * 12); g.part(g.poly([Q(8, -1), Q(26, -2.4), Q(38 - abs(i - 2) * 2, 0), Q(26, 2.4), Q(8, 1)]), m, "bevel", bevel=1.2, bias=.4)
    else:
        g.part(g.limb([(29, 26 + t), (35, 30 + t), (36, 25 + t)], [5, 4.4, 3.4]), WHITE, "round", bias=.2)
        for i, m in enumerate((FIRE, YELLOW, LEAF, CYAN, VIOLET)):
            P = along(24, 24 + t, i * 72 + p * 24); g.part(g.ell(*P(21, 0), 2.6), m, "round", bias=.5)
    return g.image()


def element(p, n):
    """One of Limon's four: a living core in a cage of its own stuff."""
    kind = ("fire", "ice", "nature", "magic")[n]; m, w, eye = GLIM[kind]; g, t = fig(), (0, -1.4, 1, 0)[p]; hit = p == 3
    g.halo(24, 24 + t, 22, {"fire": "#fc7c14", "ice": "#64ecf0", "nature": "#98e070", "magic": "#c070ff"}[kind], 110 + 40 * hit)
    if kind == "fire":
        for i in range(8):
            P = along(24, 24 + t, i * 45 + p * 15); g.part(g.poly([P(9, -5), P(17, -3), P(22 + 2 * (i % 2), 3), P(14, 4), P(9, 4)], smooth=True), FIRE, "round", bias=-.2 + .3 * (i % 2))
    if kind == "ice":
        for i in range(6):
            P = along(24, 24 + t, i * 60 + p * 10); g.part(g.poly([P(6, -4), P(16, -5), P(23, 0), P(16, 5), P(6, 4)]), CYAN, "bevel", bevel=2, bias=-.1 + .3 * (i % 2))
    if kind == "nature":
        for i in range(9):
            P = along(24, 24 + t, i * 40 + p * 13); g.part(g.poly([P(8, -4), P(16, -5), P(23, 0), P(16, 5), P(8, 4)], smooth=True), (LEAF, EARTH)[i % 2], "bevel", bevel=1.6, bias=.2)
    if kind == "magic":
        star(g, 24, 24 + t, 23, VIOLET, p * 14, -.1, 5, .5); star(g, 24, 24 + t, 19, PINK, 36 + p * 14, .1, 5, .5)
    g.part(g.ell(24, 24 + t, 11), m, "round", bias=.4); g.part(g.ell(24, 24 + t, 7.6), DARK, "flat", bias=0)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 1, 24 + t), (24 + d * 6, 20.6 + t), (24 + d * 5.4, 25 + t)]), m, "flat", bias=1.6, line=False, shadow=False)
    if hit:
        g.part(g.poly([(20, 27 + t), (28, 27 + t), (24, 31 + t)]), m, "flat", bias=1.6, line=False, shadow=False)
    return g.image()


SPT = {"white": (WHITE, VIOLET), "purple": (VIOLET, PINK), "red": (RED, ORANGE), "blue": (BLUE, CYAN), "green": (LEAF, YELLOW), "yellow": (YELLOW, ORANGE)}


def sprite_tree(p, kind="white"):
    """The trees here grow light, not leaves."""
    m, fr = SPT[kind]; g = fig(); s = (0, .8, -.8, 0)[p]; floor(g, 24, 15); bark = GHOST if kind == "white" else CLOAKB
    for d, ln in ((-1, 12), (1, 13), (-1, 6)):
        g.part(g.limb([(24, 40), (24 + d * ln * .6, 43), (24 + d * ln, 45.4)], [5, 3.4, 1]), bark, "round", bias=-.2)
    g.part(g.limb([(24, 45), (22, 34), (26, 26), (24, 18)], [9, 6.4, 5.4, 4]), bark, "round", bias=.1)
    for d in (-1, 1):
        g.part(g.limb([(24, 29), (24 + d * 9, 22)], [4, 2.4]), bark, "round", bias=0)
    for x, y, r in ((11, 20, 8), (37, 19, 8.4), (17, 11, 9), (32, 10, 9), (24, 17, 9)):
        g.part(g.ell(x + s, y, r, r * .86), m, "round", bias=.05)
        g.stroke([(x + s - r * .4, y - r * .3), (x + s, y - r * .5)], "#ffffff", 180, smooth=False)
    for x, y in ((9, 23), (19, 19), (28, 13), (39, 23), (16, 8), (34, 6)):
        g.part(g.ell(x + s, y, 2.2), fr, "round", bias=.6)
    if kind == "white":
        eyes(g, 21 + s, 17, "#8048dc", 6)
    return g.image()


def tree_roots(n):
    """It comes up through the floor: first the tips, then the grip."""
    g = fig(); floor(g, 24, 9 + n * 3)
    for i in range(3 + n * 2):
        a = (i - (2 + n * 2) / 2) * (56 / (1 + n)) ; P = along(24, 46, a); ln = 11 + n * 9 - abs(a) * .1; w = (-1) ** i
        g.part(g.limb([P(0, 0), P(ln * .4, 3 * w), P(ln * .75, -2 * w), P(ln, 2 * w)], [5 + n, 4 + n * .6, 3, .8]), GHOST, "round", bias=-.2 + .3 * (i % 2)); g.part(g.ell(*P(ln, 2 * w), 1.4), VIOLET, "round", bias=.7, line=False)
    for d in (-1, 1):
        g.part(g.ell(24 + d * (8 + n * 3), 45, 4, 2), STONE, "round", bias=-.2)
    return g.image()


for _k in ("ice", "magic"):
    LOOKS.put(_k.title() + " Sprite", W(sprite, kind=_k), restless=True)
for _k in ("fire", "ice", "magic", "nature", "darkness"):
    LOOKS.put("Native %s Sprite" % _k.title(), W(sprite, kind=_k, wild=True), restless=True)
LOOKS.put("Native Sprite God", W(sprite_god), old=16, tall=1.15, restless=True)
for _i in range(4):
    LOOKS.put("Limon Element %d" % (_i + 1), W(element, n=_i), tall=1.2, restless=True)
LOOKS.put("Tree", W(sprite_tree), old=16, tall=1.05, restless=True)
LOOKS.put("Tree Roots", S(tree_roots, n=0), {k: S(tree_roots, n=k) for k in (1, 2, 3)}, tall=1.1)
for _k in ("purple", "red", "blue", "green", "yellow"):
    LOOKS.put("%s Sprite Tree" % _k.title(), S(sprite_tree, p=0, kind=_k), tall=1.15)

# ---- the Lair of Draconis

BROOD = {"green": (VERID, BARK, "#ffe040", LEAF), "blue": (AZURE, FIN, "#ffffff", FIN), "red": (CRIM, GOLDEN, "#fcd428", EMBER), "black": (OBSID, AMETH, "#e4bcff", AMETH), "white": (WHITE, SKY, "#64c8ff", SKY)}


def drake(p, kind, still=False):
    """A yearling: all neck and appetite."""
    m, u, eye, fin = BROOD[kind]; g = fig(p == 3); hit = p == 3; s = (0, 1.8, -1.8, 0)[p]; t = (0, -1, 0, -1)[p]; up = (6, 13, -2, 12)[p]; floor(g, 22, 16)
    g.part(g.limb([(15, 36 + t), (7, 40), (1, 36 + s), (3, 30 + s)], [9, 6, 3.6, 1]), m, "round", bias=-.1)
    batwing(g, 17, 27 + t, -1, 17, up, fin, m, 3, 15, -.4)
    for x, d in ((17, 1), (28, -1)):
        fx = x + s * d; g.part(g.limb([(x, 36 + t), (fx + 1, 40), (fx, 43)], [8, 6, 5]), m, "round", bias=-.3 * (d < 0)); claw_foot(g, fx + 1, 43.4, m, 3.4)
    g.part(g.ell(22, 33 + t, 11, 8.4), m, "round"); g.part(g.ell(24, 36 + t, 8, 5), u, "round", bias=0, line=False)
    batwing(g, 21, 26 + t, 1, 15, up + 2, fin, m, 3, 14, .1)
    nx, ny = (35, 17 + t) if not hit else (37, 21 + t)
    g.part(g.limb([(28, 31 + t), (33, 25 + t), (nx - 2, ny + 1)], [10, 7.4, 6.6]), m, "round", bias=.2)
    for q, w in ((.2, 0), (.5, 0), (.8, 0)):
        spike(g, 26 + (nx - 28) * q, 25 + t + (ny - 27 - t) * q, -40, 5, 3, fin, .2)
    dhead(g, nx, ny, .62, m, u, eye, jaw=.5 if hit else 0)
    if hit:
        f = {"green": VENOMG, "blue": CYAN, "red": FIRE, "black": VIOLET, "white": SKY}[kind]
        for q, r in ((58, 3.4), (68, 5), (81, 7)):
            g.part(g.poly([(q - r * 1.8, 24), (q, 24 - r), (q + r * 1.2, 24), (q, 24 + r)], smooth=True), f, "round", bias=.4)
    return g.image()


def shard(p, kind):
    """A dragon's soul, split off and gone hard."""
    m, u, eye, fin = BROOD[kind]; g, t = fig(), (0, -1.6, 1, 0)[p]; hit = p == 3; c = {"green": "#8cc85c", "blue": "#68b4fc", "red": "#f8684c", "black": "#b46cf8"}[kind]
    g.halo(24, 24 + t, 21, c, 110 + 50 * hit)
    for x, y, a, ln, w in ((13, 34, -26, 18, 8), (36, 33, 28, 16, 8)):
        P = along(x, y + t, a); g.part(g.poly([P(-5, 0), P(3, -w * .5), P(ln, 0), P(3, w * .5)]), m, "bevel", bevel=2, bias=-.1)
    g.part(g.poly([(24, 1 + t), (33, 13 + t), (31, 34 + t), (24, 46 + t), (16, 34 + t), (15, 14 + t)]), m, "bevel", bevel=4, bias=.2)
    g.stroke([(24, 2 + t), (25, 16 + t), (22, 30 + t), (24, 45 + t)], c, smooth=False); g.stroke([(16, 15 + t), (25, 16 + t), (32, 14 + t)], c, 160, smooth=False)
    g.part(g.poly([(17.6, 22 + t), (24, 17 + t), (30.4, 22 + t), (24, 27 + t)]), DARK, "flat", bias=0); lit(g, 23, 20 + t - hit, eye, 2, 4 + 2 * hit); g.dots([(21, 22 + t), (27, 22 + t)], eye)
    motes(g, p, fin, 4, 21, 24, 24 + t)
    return g.image()


def egg(kind, state=0):
    """A clutch: whole, and as it was left."""
    m, u, eye, fin = BROOD[kind]; g = fig(); floor(g, 24, 13)
    for i in range(7):
        a = -80 + i * 27; P = along(24, 46, a); g.part(g.limb([P(4, 0), P(19, 2 * (-1) ** i)], [4, 1.4], smooth=False), BARK, "round", bias=-.2 + .3 * (i % 2))
    if not state:
        g.part(g.poly([(24, 5), (33, 13), (37, 27), (33, 39), (24, 43), (15, 39), (11, 27), (15, 13)], smooth=True), m, "round", bias=.1, gain=1.1)
        for x, y, r in ((18, 18, 3), (29, 14, 2.4), (31, 27, 3.4), (20, 31, 2.8), (25, 22, 2)):
            g.part(g.ell(x, y, r), fin, "round", bias=.1, line=False, shadow=False)
    else:
        h = (0, 26, 31, 36)[state]
        g.part(g.poly([(11, 30), (14, h - 5), (18, h + 1), (22, h - 6), (27, h + 1), (31, h - 5), (36, h + 1), (37, 31), (33, 40), (24, 43), (15, 40)]), m, "round", bias=0); g.part(g.poly([(14, h), (18, h + 3), (22, h - 2), (27, h + 4), (31, h - 1), (34, h + 3), (24, h + 6)]), DARK, "flat", bias=.4, line=False, shadow=False)
        for x, y, a in ((6, 43, 20), (41, 43, -30), (40, 36, 60))[:state]:
            P = along(x, y, a); g.part(g.poly([P(-3, -3), P(4, -1), P(1, 4)]), m, "bevel", bevel=1, bias=.3)
    return g.image()


def dragon_shield():
    """One scale of the green god's, and big enough."""
    g = fig(); g.halo(24, 24, 22, "#8cc85c", 80); g.part(g.poly([(24, 1), (40, 7), (43, 23), (35, 38), (24, 47), (13, 38), (5, 23), (8, 7)]), VERID, "bevel", bevel=4, bias=0)
    for y, w in ((9, 10), (17, 13), (25, 12), (33, 8)):
        n = max(2, int(w / 3.4))
        for i in range(n):
            x = 24 + (i - (n - 1) / 2) * 2 * w / n; g.part(g.poly([(x - 3.6, y - 3), (x + 3.6, y - 3), (x + 3, y + 2), (x, y + 6), (x - 3, y + 2)]), VERID, "bevel", bevel=1.4, bias=.4 - y * .01)
    g.part(g.poly([(17, 24), (24, 18), (31, 24), (24, 30)]), GOLDEN, "bevel", bevel=1.6, bias=.2); g.stroke([(24, 20), (24, 28)], INK, smooth=False)
    return g.image()


def tornado(p):
    """Feargus's shadow, wound up tight."""
    g = fig(); hit = p == 3; floor(g, 24, 8); g.halo(24, 20, 21, "#7048ac", 90)
    for i in range(7):
        k = 6 - i; y = 6 + i * 6; w = 21 - i * 2.8 + hit * 2; x = 24 + math.sin(p * 2.1 + i * 1.1) * 2.6
        g.part(g.ell(x, y, w, 5 - i * .4), OBSID if i % 2 else AMETH, "round", bias=.1 - .1 * (i % 2)); g.part(g.ell(x + 2, y - 1.4, w * .66, 2 - i * .1), OBSID, "flat", bias=-1.2, line=False, shadow=False)
        a = p * 2 + i; g.stroke([(x + math.cos(a) * w * .8, y + 1), (x + math.cos(a + .6) * w * .8, y + 3), (x + math.cos(a + 1.2) * w * .7, y + 3.4)], "#e4bcff", smooth=False)
    eyes(g, 20, 19, "#ffffff" if hit else "#e4bcff", 7)
    return g.image()


def orb(p, kind):
    """What each dragon breathes, kept in glass."""
    m, u, eye, fin = BROOD[kind]; g, t = fig(), (0, -1.6, 1, 0)[p]; c = {"green": "#8cc85c", "blue": "#68b4fc", "red": "#f8684c", "black": "#b46cf8", "white": "#c4ecff"}[kind]
    g.halo(24, 23 + t, 22, c, 120)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 3, 45 + t), (24 + d * 15, 40 + t), (24 + d * 18, 28 + t), (24 + d * 13, 21 + t)], [6, 5, 4, 1]), m, "round", bias=-.2 - .2 * (d < 0))
    g.part(g.ell(24, 22 + t, 14.6), m, "round", bias=.4, gain=1.2)
    for i in range(3):
        a = i * 2.1 + p * .9; g.stroke([(24 + math.cos(a + q * .5) * (11 - q * 1.8), 22 + t + math.sin(a + q * .5) * (11 - q * 1.8)) for q in range(5)], c, 220)
    g.part(g.ell(24, 22 + t, 4.4), fin, "round", bias=.8, line=False); g.dots([(15, 15 + t), (16, 14 + t), (17, 13 + t), (18, 12 + t), (15, 14 + t), (16, 13 + t)], "#ffffff")
    return g.image()


def clod(p, crack=0):
    """A piece of the Lair's floor that Limoz keeps in the air."""
    g, t = fig(), (0, -1.4, 1, 0)[p]; g.halo(24, 25 + t, 21, "#8cc85c", 70)
    g.part(g.poly([(4, 18 + t), (12, 12 + t), (24, 10 + t), (38, 13 + t), (44, 19 + t), (38, 30 + t), (29, 36 + t), (25, 46 + t), (17, 37 + t), (8, 29 + t)]), BARK, "bevel", bevel=4, bias=-.1)
    g.part(g.poly([(4, 18 + t), (12, 11 + t), (24, 8 + t), (38, 12 + t), (44, 19 + t), (38, 21 + t), (33, 25 + t), (28, 21 + t), (20, 24 + t), (14, 21 + t), (9, 24 + t)]), VERID, "round", bias=.4)
    for x, a in ((12, -16), (18, 6), (31, 12), (36, -8)):
        P = along(x, 14 + t, a); g.part(g.poly([P(0, -1.6), P(8, 0), P(0, 1.6)]), LEAF, "bevel", bevel=1, bias=.2)
    for x in (15, 32):
        g.part(g.limb([(x, 31 + t), (x + 1, 38 + t), (x - 1 + p, 43 + t)], [2.2, 1.8, .7]), BARK, "round", bias=.3)
    paths = ([(23, 25), (20, 30), (24, 35)], [(34, 20), (31, 26), (35, 30)], [(11, 21), (15, 27), (13, 32), (19, 36)])
    for pts in paths[:crack]:
        g.stroke([(x, y + t) for x, y in pts], "#dcffa0", smooth=False); g.stroke([(x + 1, y + t) for x, y in pts], "#140c08", smooth=False)
    return g.image()


def dragon_soul(p, kind):
    """A dragon's head in fire, leaving."""
    m, u, eye, fin = BROOD[kind]; g = fig(); t = (0, -1.6, 1, 0)[p]; f = {"green": VENOMG, "blue": CYAN, "red": FIRE, "black": VIOLET}[kind]
    g.halo(24, 24 + t, 22, {"green": "#94e428", "blue": "#64ecf0", "red": "#fc7c14", "black": "#8048dc"}[kind], 120)
    flame(g, 17, 44 + t, 40, 27, p, f, 5, -.2, -6); g.part(g.limb([(12, 45 + t), (15, 35 + t), (21, 28 + t)], [14, 13, 11]), m, "round", bias=0); dhead(g, 24, 24 + t, 1.25, m, u, eye, jaw=.5 * (p == 3)); flame(g, 19, 47, 14, 25, p + 1, f, 4, -.1)
    return g.image()


def soul_flame(p, kind, low=0):
    f = {"green": VENOMG, "blue": CYAN, "red": FIRE, "black": VIOLET}[kind]; m = BROOD[kind][0]; g = fig(); floor(g, 24, 13)
    g.halo(24, 25, 21, {"green": "#94e428", "blue": "#64ecf0", "red": "#fc7c14", "black": "#8048dc"}[kind], 120)
    flame(g, 24, 40, 37 - low * 3, 23, p + low, f, 5, 0); flame(g, 24, 40, 17, 11, p + low + 1, WHITE, 3, -.1)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 4, 45), (24 + d * 13, 43), (24 + d * 17, 34), (24 + d * 14, 28)], [6, 5, 4, .9]), m, "round", bias=-.1 - .3 * (d < 0))
    g.part(g.ell(24, 43, 11, 3), m, "round", bias=.1)
    return g.image()


def altar_light(p):
    g, t = fig(), (0, -1.4, 1, 0)[p]; g.halo(24, 24 + t, 22, "#fff094", 130); star(g, 24, 24 + t, 21, GOLDEN, p * 11, .2, 4, .24); star(g, 24, 24 + t, 13, WHITE, 45 + p * 11, .4, 4, .3); g.part(g.ell(24, 24 + t, 6), GOLDEN, "round", bias=1.2)
    return g.image()


for _k in ("blue", "red", "green"):
    LOOKS.put("NM %s Dragon Minion" % _k.title(), W(drake, kind=_k), tall=1.35)
LOOKS.put("NM Black Dragon Minion", W(drake, kind="black"), {1: W(drake, kind="black")}, tall=1.35)
for _n, _k in (("Obsidian", "black"), ("Azure", "blue"), ("Veridian", "green"), ("Crimson", "red")):
    LOOKS.put("LOD %s Soul Shard" % _n, W(shard, kind=_k), {"black": {1: S(egg, kind="black")}, "blue": {1: HIDDEN}}.get(_k), tall=1.3, restless=True)
LOOKS.put("NM Green Dragon Shield", S(dragon_shield), tall=1.0)
LOOKS.put("LOD Shade Tornado", W(tornado), old=16, tall=1.05, restless=True)
for _k in ("white", "black", "blue", "green", "red"):
    LOOKS.put(["LOD %s Dragon Orb" % _k.title()] + ["lod White Dragon Orb"] * (_k == "white"), W(orb, kind=_k), old=16, tall=.9, restless=True)
LOOKS.put(["LOD Abundant Shield", "LOD Abundant Shield 2", "LOD Abundant Shield Projectile"], W(clod), {**{k: W(clod, crack=k) for k in (1, 2, 3)}, 4: HIDDEN}, old=16, tall=.95, restless=True)
LOOKS.put("LOD Blue Egg", S(egg, kind="blue"), {k: S(egg, kind="blue", state=k) for k in (1, 2, 3)}, tall=1.1)
for _k in ("blue", "red", "green", "black"):
    LOOKS.put("NM %s Dragon Soul" % _k.title(), W(dragon_soul, kind=_k), {1: HIDDEN}, old=16, tall=.95, restless=True)
    LOOKS.put("lod %s Soul Flame" % _k.title(), W(soul_flame, kind=_k), {k: W(soul_flame, kind=_k, low=k) for k in (1, 2, 3)}, old=16, tall=1.05, restless=True)
LOOKS.put("NM Altar of Draconis", W(altar_light), old=16, tall=.8, restless=True)

# ---- the Haunted Cemetery

ROTB = ramp("#0a141c", "#1e3c50", "#386880", "#5c98a8", "#98ccd0", "#e4fcf8")
WOLF = ramp("#0a0a10", "#22222e", "#3e3e50", "#5e6074", "#8c90a4", "#d0d4e0")
TROLLG = ramp("#0c1808", "#28401c", "#486830", "#709448", "#a4c470", "#e4f4b0")
TROLLB = ramp("#081420", "#1c3850", "#34607c", "#548ca4", "#8cbccc", "#dcf4f8")
TROLLR = ramp("#1c0c08", "#4c2418", "#80442c", "#b06c44", "#dca070", "#fce0b4")
GRAVEST = ramp("#0e1016", "#30343e", "#545a66", "#7c848e", "#acb4ba", "#e8ecec")


def ragged(g, b, mat, w=8.0, y=38):
    """A torn shirt over a body."""
    c, l = b.cx, b.lean
    g.part(g.poly([(c - w + l, b.sy - 2), (c + w + l, b.sy - 2), (c + w, y - 4), (c + w * .5, y - 1), (c + 1, y - 6), (c - 3, y), (c - w * .6, y - 4), (c - w - 1, y - 1)]), mat, "bevel", bevel=2)


def blue_zombie(p, hulk=False, second=0):
    """Buried in a hurry, both of them. The big one took two graves."""
    g = fig(p == 3); hit = p == 3
    if hulk:
        s = (0, 1.6, -1.6, 0)[p]; t = (0, 1, 0, 0)[p] + second; floor(g, 23, 17); ln = 3 * hit
        for d in (-1, 1):
            x = 23 + d * 7 + s * d; g.part(g.limb([(23 + d * 5, 33), (x, 42)], [10, 8], smooth=False), GRAVEV if d < 0 else GRAVEV, "round", bias=-.1 - .3 * (d < 0)); g.part(g.poly([(x - 4.6, 41), (x + 4, 41), (x + 6.6, 45.6), (x - 4.8, 45.6)]), ROTB, "bevel", bevel=1.6)
        g.part(g.limb([(8 + ln, 18 + t), (4, 27 + t), (6, 35 + t)], [10, 8.6, 7]), ROTB, "round", bias=-.4); g.part(g.ell(6, 37 + t, 5), ROTB, "round", bias=-.2)
        g.part(g.poly([(6 + ln, 13 + t), (40 + ln, 12 + t), (42 + ln, 22 + t), (35, 35), (12, 35), (4 + ln, 22 + t)], smooth=True), ROTB, "round", bias=.1)
        g.part(g.poly([(9 + ln, 13 + t), (19 + ln, 12 + t), (24, 27), (30 + ln, 12 + t), (38 + ln, 13 + t), (36, 34), (30, 37), (24, 33), (18, 38), (11, 34)]), CLOAKB, "bevel", bevel=2, bias=.1)
        ribs(g, 25 + ln, 23 + t, 9, 8, 3, OLDBONE, False)
        g.stroke([(12 + ln, 17 + t), (17 + ln, 22 + t)], "#0a141c", smooth=False)
        for q in (0, 2, 4):
            g.stroke([(12 + q + ln, 19 + q + t), (14 + q + ln, 17 + q + t)], "#e4fcf8", smooth=False)
        x, y = 26 + ln, 10 + t
        g.part(g.poly([(x - 6, y - 3), (x - 3, y - 7), (x + 4, y - 7), (x + 7, y - 2), (x + 6, y + 6), (x - 3, y + 6)], smooth=True), ROTB, "round", bias=.4); g.part(g.poly([(x - 5, y - 6), (x - 1, y - 9), (x + 3, y - 7), (x, y - 4)]), CORAL, "round", bias=0); lit(g, x, y - 2, "#fcd040", 2, 2); lit(g, x + 4, y - 1, "#fcd040", 2, 2)
        mouth(g, x + 2, y + 4, 8, 3 + 2 * hit, 3)
        if hit:
            g.part(g.limb([(39, 19), (49, 20), (58, 23)], [11, 10, 9]), ROTB, "round", bias=.2); g.part(g.ell(63, 24, 7.6, 7), ROTB, "round", bias=.4)
            for y2, q in ((13, 84), (24, 92), (35, 84)):
                P = along(72, 24, math.degrees(math.atan2(q - 72, 24 - y2))); g.part(g.poly([P(4, -2.4), P(math.hypot(q - 72, y2 - 24), 0), P(4, 2.4)]), GRAVEST, "bevel", bevel=1.2, bias=.4)
        else:       # its own headstone, for a club
            P = along(41, 34 + t, 10); g.part(g.limb([P(-3, 0), P(14, 0)], 3, smooth=False), WOOD, "round"); g.part(g.poly([P(9, -7), P(22, -7), P(27, 0), P(22, 7), P(9, 7)]), GRAVEST, "bevel", bevel=2, bias=.1); g.stroke([P(20, -3), P(20, 3)], "#30343e", smooth=False); g.stroke([P(16, -4), P(16, 4)], "#30343e", smooth=False)
            g.part(g.limb([(39, 18 + t), (43, 27 + t), (41, 33 + t)], [10, 8.8, 7.4]), ROTB, "round", bias=.2); g.part(g.ell(41, 35 + t, 5), ROTB, "round", bias=.4)
        return g.image()
    b = Man(g, p, 21, 1.0, 1); b.legs(GRAVEV, ROTB, 6); b.torso(ROTB, 8, 6); ragged(g, b, CLOAKB, 8.4, 36); ribs(g, b.cx + 2 + b.lean, b.sy + 6, 7, 7, 2, OLDBONE, False)
    arm = b.at(-1, 8, 0); b.arm(-1, CLOAKB, (arm[0] + 8, arm[1] + 3), ROTB, 5.4)
    x, y = b.hx, b.hy
    b.head(ROTB, 6.6, 6.8); g.part(g.poly([(x - 6, y - 4), (x - 2, y - 9), (x + 3, y - 8), (x + 1, y - 4), (x - 3, y - 3)]), CORAL, "round", bias=0); g.crease([(x - 4, y - 6), (x - 1, y - 6), (x + 1, y - 7)], -1)
    lit(g, x, y - 2, "#fcd040", 2, 2); g.part(g.ell(x + 5, y - 1, 1.8, 2), DARK, "flat", line=False, shadow=False); mouth(g, x + 2, y + 4, 7, 2.4 + 2.4 * hit, 3)
    if hit:
        b.arm(1, CLOAKB, (45, 21), ROTB, 5.6)
        for a in (74, 90, 106):
            spike(g, 46, 21, a, 6, 2, OLDBONE, .4); Q = along(46, 21, a); g.part(g.poly([Q(14, -2), Q(31, 0), Q(14, 2)]), VERD, "bevel", bevel=1, bias=.4)
    else:
        b.arm(1, CLOAKB, (41, 21 + p % 2), ROTB, 5.6, elbow=(34, 24))
    return g.image()


def werewolf(p, pup=False):
    """The gravedigger, most nights."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.1 if not pup else .92, 0 if not pup else 4)
    g.part(g.limb([(b.cx - 5, 33), (b.cx - 13, 37), (b.cx - 17, 31 + b.s)], [6, 6, 1.4]), WOLF, "round", bias=-.2)
    for d in (-1, 1):
        fx = b.cx + d * 5 + (b.s if d < 0 else -b.s * .8); g.part(g.limb([(b.cx + d * 4, b.hip - 1), (fx + 2.4, 37), (fx - 1.6, 41), (fx, 44)], [8, 6, 4, 4]), WOLF, "round", bias=.1 - .4 * (d < 0)); claw_foot(g, fx + 1, 43.6, WOLF, 3.6)
    l = b.at(-1, -4, 11); b.arm(-1, WOLF, l, None, 6.4)
    for a in (160, 184, 208):
        spike(g, *l, a, 6, 2, BONE, .3)
    b.torso(WOLF, 9, 6, .1); g.part(g.poly([(b.cx - 3 + b.lean, b.sy + 1), (b.cx + 6 + b.lean, b.sy + 1), (b.cx + 5, 29), (b.cx, 31)], smooth=True), GRAVEST, "round", bias=.1, line=False)
    ragged_ = CLOAKB if not pup else CRIMSON
    g.part(g.poly([(b.cx - 7, 29), (b.cx + 7, 29), (b.cx + 8, 36), (b.cx + 4, 34), (b.cx + 1, 38), (b.cx - 2, 34), (b.cx - 7, 38)]), ragged_, "bevel", bevel=1.8)
    x, y = b.hx + 1, b.hy + 1
    for a in (-120, -95, -70, -140):
        P = along(x - 2, y + 3, a); g.part(g.poly([P(2, -4), P(12, 0), P(2, 4)]), WOLF, "bevel", bevel=1.4, bias=-.1)
    for d in (-4, 1):
        g.part(g.poly([(x + d - 2.4, y - 3), (x + d - 1.4, y - 12), (x + d + 3, y - 4)]), WOLF, "bevel", bevel=1.4, bias=.1 + .3 * (d > 0)); g.dots([(x + d - .6, y - 7), (x + d - .4, y - 6)], "#a05058")
    j = 4.4 if hit else .6
    g.part(g.poly([(x + 1, y + 2), (x + 11, y + 2), (x + 9, y + 3 + j), (x + 1, y + 4 + j)]), CRIMSON, "flat", bias=-.6); g.part(g.poly([(x - 3, y + 2), (x + 2, y + 3 + j), (x + 9, y + 2.4 + j), (x + 8, y + 5 + j), (x - 1, y + 6 + j * .6)]), WOLF, "bevel", bevel=1.2, bias=0)
    g.part(g.poly([(x - 6, y), (x - 4, y - 5), (x + 2, y - 6), (x + 6, y - 2), (x + 12, y - 1), (x + 12, y + 2), (x + 4, y + 3), (x - 4, y + 4)]), WOLF, "round", bias=.5); lit(g, x + 2, y - 3, "#fcd040", 3, 2); g.dots([(x + 11, y - 1), (x + 12, y - 1), (x + 11, y)], INK)
    for q in (5, 8, 10):
        g.part(g.poly([(x + q - 1, y + 2.4), (x + q + 1, y + 2.4), (x + q, y + 5)]), BONE, "flat", bias=1.4, line=False, shadow=False)
    h = (44, 20) if hit else b.at(1, 5, 9 - 5 * (not pup)); b.arm(1, WOLF, h, None, 6.6)
    for a in ((66, 90, 114) if hit else (10, 34, 58)):
        spike(g, *h, a, 7, 2.2, BONE, .4)
    if hit:
        for q in (56, 65, 74):
            swipe(g, q, 21, 22 if not pup else 17, WHITE, -46, 40, 5, .1)
    return g.image()


def troll(p, n):
    """Under-bridge, under-hill and under-ground."""
    m = (TROLLG, TROLLB, TROLLR)[n]; g = fig(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 0)[p]; t = (0, 1, 0, 0)[p]; ln = 3 * hit; floor(g, 23, 17)
    for d in (-1, 1):
        x = 23 + d * 7 + s * d; g.part(g.limb([(23 + d * 5, 34), (x, 42)], [9, 7.6], smooth=False), m, "round", bias=-.1 - .3 * (d < 0)); g.part(g.poly([(x - 4.4, 41), (x + 4, 41), (x + 7, 45.6), (x - 4.6, 45.6)]), m, "bevel", bevel=1.6)
        g.dots([(x + 1, 45), (x + 4, 45)], INK)
    g.part(g.limb([(10 + ln, 20 + t), (5, 29 + t), (8, 38 + t)], [9, 8, 7]), m, "round", bias=-.4); g.part(g.ell(8, 40 + t, 4.8, 4.4), m, "round", bias=-.2)
    g.part(g.poly([(9 + ln, 15 + t), (24 + ln, 12 + t), (38 + ln, 16 + t), (41, 28), (34, 38), (13, 38), (6, 28)], smooth=True), m, "round", bias=0); g.part(g.ell(26, 30 + t * .4, 9.6, 7), m, "round", bias=.6, line=False, shadow=False)
    wear = (CLOAKB, SCORCH, WOOD)[n]; g.part(g.poly([(10, 34), (37, 34), (35, 41), (28, 39), (24, 43), (18, 39), (12, 41)]), wear, "bevel", bevel=1.8, bias=.1)
    if n == 0:
        for x, y in ((12, 19), (36, 20), (15, 30)):
            g.part(g.ell(x + ln, y + t, 3, 2), LEAF, "round", bias=-.3, line=False)
    if n == 1:
        g.part(g.limb([(11 + ln, 17 + t), (34, 34)], 3.6, smooth=False), SCORCH, "round"); skullhead(g, 22 + ln * .5, 25 + t, 3.4, teeth=0)
    if n == 2:
        for d in (-1, 1):
            g.part(g.ell(23 + d * 13 + ln, 17 + t, 6, 5), GRAVEST, "round", bias=.1); spike(g, 23 + d * 14 + ln, 14 + t, d * 24, 7, 4, GRAVEST, .3)
    x, y = 27 + ln, 13 + t
    for d in (-1, 1):
        g.part(g.poly([(x + d * 6, y - 2), (x + d * 15, y - 5), (x + d * 7, y + 4)]), m, "bevel", bevel=1.4, bias=.2 - .4 * (d < 0))
    g.part(g.poly([(x - 7, y - 2), (x - 4, y - 7), (x + 4, y - 7), (x + 8, y - 1), (x + 8, y + 6), (x + 2, y + 9), (x - 6, y + 6)], smooth=True), m, "round", bias=.4)
    if n == 0:
        for a in (-24, 0, 24):
            P = along(x, y - 5, a); g.part(g.poly([P(0, -2), P(8, 0), P(0, 2)]), LEAF, "bevel", bevel=1.2)
    if n == 1:
        spike(g, x + 2, y - 5, 10, 8, 4, BONE, .4)
    if n == 2:
        g.part(g.poly([(x - 7, y - 3), (x - 4, y - 9), (x + 4, y - 9), (x + 8, y - 3)]), GRAVEST, "bevel", bevel=1.6, bias=.2)
    lit(g, x - 1, y - 2, "#fcd040", 2, 2); lit(g, x + 5, y - 2, "#fcd040", 2, 2); g.stroke([(x - 2, y - 4), (x + 1, y - 3)], INK, smooth=False); g.stroke([(x + 5, y - 3), (x + 7, y - 4)], INK, smooth=False)
    g.part(g.ell(x + 3, y + 1.4, 2.8, 2.4), m, "round", bias=.7)
    if hit:
        g.part(g.ell(x + 2, y + 5.6, 5, 3), DARK, "flat")
    else:
        g.stroke([(x - 3, y + 5), (x + 2, y + 6), (x + 7, y + 5)], INK, smooth=False)
    for q in (-2, 6):
        spike(g, x + q, y + 6, 0, 5, 2.4, BONE, .5)

    def tool(x, y, a):
        P = along(x, y, a)
        if n == 0:      # half a tree
            g.part(g.poly([P(-5, -1.6), P(10, -3), P(22, -6), P(27, 0), P(22, 6), P(10, 3), P(-5, 1.6)], smooth=True), WOOD, "round", bias=.1)
            for q, w in ((14, -5), (18, 5), (23, -4)):
                Q = along(*P(q, w), a + (90 if w > 0 else -90)); g.part(g.poly([Q(-1, -2), Q(5, 0), Q(-1, 2)]), LEAF, "bevel", bevel=1, bias=.1)
        elif n == 1:
            g.part(g.limb([P(-6, 0), P(18, 0)], 3.4, smooth=False), BONE, "round", bias=-.1); g.part(g.poly([P(11, 1), P(18, 1), P(24, 9), P(16, 12), P(8, 9)]), GRAVEST, "bevel", bevel=2, bias=.2); g.part(g.limb([P(12, -3), P(12, 3), P(16, -3), P(16, 3)], 1.6, smooth=False), SCORCH, "round")
        else:
            staff(g, x, y, a, 17, 8, 3); g.part(g.poly([P(13, -8), P(25, -8), P(25, 8), P(13, 8)]), GRAVEST, "bevel", bevel=2.6, bias=.1); g.crease([P(16, -4), P(20, 1), P(18, 6)], -2, smooth=False)
    if hit:
        tool(49, 25, 82); swipe(g, 54, 25, 32, GRAVEST, -58, 34, 7, .2); g.part(g.limb([(39, 20), (48, 25)], [9.6, 8], smooth=False), m, "round", bias=.2); g.part(g.ell(50, 25, 4.8), m, "round", bias=.4)
    else:
        tool(42, 36 + t, 12); g.part(g.limb([(38, 20 + t), (43, 28 + t), (42, 35 + t)], [9.4, 8.4, 7]), m, "round", bias=.2); g.part(g.ell(42, 37 + t, 4.8), m, "round", bias=.4)
    return g.image()


def possessed(p):
    """She only wanted to see the graves. Something wanted to see out."""
    g = fig(p == 3); hit = p == 3; t = (0, -2, 1, -1)[p]; b = Man(g, 0 if not hit else 3, 21, .96, 1); b.sy += t; b.hy += t; b.t = 0
    g.halo(21, 24 + t, 20, "#64f064", 70)
    for d in (-1, 1):
        g.part(g.limb([(b.cx + d * 3, 36 + t), (b.cx + d * 3.4, 43 + t)], [4, 3], smooth=False), VAMP, "round", bias=-.3 * (d < 0)); g.part(g.ell(b.cx + d * 3.4 + 1, 44 + t, 3, 1.8), DARK, "round", bias=.6)
    g.part(g.poly([(b.cx - 5 + b.lean, b.sy - 2), (b.cx + 5 + b.lean, b.sy - 2), (b.cx + 7, 30 + t), (b.cx + 11 + p, 38 + t), (b.cx + 5, 41 + t), (b.cx, 38 + t), (b.cx - 5, 41 + t), (b.cx - 11, 38 + t), (b.cx - 6, 29 + t)]), CLOTH, "bevel", bevel=2.2, bias=.1)
    g.part(g.poly([(b.cx - 6 + b.lean * .5, 27 + t), (b.cx + 6 + b.lean * .5, 27 + t), (b.cx + 6, 30 + t), (b.cx - 6, 30 + t)]), BLUE, "bevel", bevel=1)
    l = b.at(-1, -6, 3); b.arm(-1, CLOTH, l, VAMP, 4.6, elbow=b.at(-1, -5, 8))
    x, y = b.hx, b.hy + 1; w = math.sin(p * 2.1) * 2
    g.part(g.poly([(x - 8, y - 4), (x - 3, y - 9), (x + 4, y - 9), (x + 8, y - 4), (x + 11 + w, y + 6), (x + 8, y + 14), (x + 5, y + 8), (x - 4, y + 8), (x - 9 + w, y + 16), (x - 12 + w, y + 6)], smooth=True), DARK, "round", bias=.6)
    b.head(VAMP, 5.8, 6.2, 1); g.part(g.poly([(x - 6, y - 1), (x - 5, y - 6), (x + 1, y - 8), (x + 7, y - 5), (x + 7, y - 1), (x + 4, y - 4), (x + 2, y + 5), (x, y - 4), (x - 3, y - 3), (x - 4, y + 5)]), DARK, "bevel", bevel=1.4, bias=.8)
    for q in (-1, 5):
        g.halo(x + q, y + 1, 3, "#64f064", 160); g.dots([(x + q, y), (x + q, y + 1), (x + q + 1, y), (x + q + 1, y + 1)], "#d4ff74")
    if hit:
        g.part(g.ell(x + 2.6, y + 5, 2.4, 3), DARK, "flat", bias=0, line=False, shadow=False)
    else:
        g.stroke([(x, y + 5), (x + 2, y + 6), (x + 5, y + 5)], "#641c30", smooth=False)
    if hit:
        b.arm(1, CLOTH, (42, 20), VAMP, 4.8)
        for q, k in ((58, .7), (76, 1)):
            for i in range(4):
                P = along(q, 20, i * 90 + 45); g.part(g.limb([P(0, 0), P(8 * k, 2), P(12 * k, -1)], [4 * k, 3 * k, .7]), VERD, "round", bias=.2)
            hollow(g, q, 19, "#d4ff74", 2)
    else:
        h = b.at(1, 6, 3); b.arm(1, CLOTH, h, VAMP, 4.8, elbow=b.at(1, 5, 8))
    return g.image()


def angel(p, side=1, stone=False):
    """A grave's angel: marble, until the arena wants it."""
    g = fig(p == 3 and not stone); hit = p == 3 and not stone; m = GRAVEST if stone else WHITE; t = 0 if stone else (0, -1.4, 1, 0)[p]; c = 22 if hit else 24; q_ = 0 if stone else (0, 4, -6, 8)[p]
    g.part(g.poly([(c - 12, 45.6), (c - 10, 40), (c + 10, 40), (c + 12, 45.6)]), m, "bevel", bevel=1.8, bias=-.3)
    if not stone:
        g.halo(c, 20 + t, 21, "#5cf0b8", 80)
    for d in (-1, 1):
        for i in range(4):
            Q = along(c + d * 4, 19 + t, d * (28 + i * 26 - q_)); ln = 21 - i * 2.4; g.part(g.poly([Q(0, -3), Q(ln * .7, -3.4), Q(ln, 0), Q(ln * .7, 3), Q(0, 3)], smooth=True), m, "bevel", bevel=1.6, bias=-.1 - .1 * i - .2 * (d != side))
    g.part(g.poly([(c - 6, 17 + t), (c + 6, 17 + t), (c + 8, 30 + t), (c + 10, 41), (c - 10, 41), (c - 8, 30 + t)]), m, "bevel", bevel=2.4, bias=.1)
    for q in (-5, -1, 4):
        g.crease([(c + q * .6, 25 + t), (c + q, 40)], -1)
    g.part(g.poly([(c - 7, 27 + t), (c + 7, 27 + t), (c + 7, 29.6 + t), (c - 7, 29.6 + t)]), m, "bevel", bevel=1, bias=.4)
    x, y = c + side * .6, 11 + t
    g.part(g.poly([(x - 7, y + 6), (x - 7, y - 3), (x - 2, y - 8), (x + 3, y - 8), (x + 7, y - 3), (x + 7, y + 6)], smooth=True), m, "round", bias=-.1); g.part(g.ell(x + side, y, 4.8, 5.8), m, "round", bias=.5)
    for d in (-1, 1):
        ex = x + side + d * 2.2
        if stone:
            g.dots([(ex, y), (ex, y + 1)], "#30343e")
        else:
            g.dots([(ex, y - 1), (ex, y), (ex, y + 1)], "#5cf0b8")
    g.stroke([(x + side - 1, y + 3), (x + side + 1, y + 3)], "#30343e", smooth=False)
    if hit:
        blade(g, 45, 22, 86, 28, 6, STEEL, GOLD); swipe(g, 50, 23, 31, SOUL, -56, 34, 7, .2); g.part(g.limb([(c + 6, 20), (45, 22)], [5.4, 4.4]), m, "round", bias=.2)
    else:
        blade(g, c, 26 + t, 180, 15, 5, m if stone else STEEL, m if stone else GOLD)
        for d in (-1, 1):
            g.part(g.limb([(c + d * 6, 20 + t), (c + d * 8, 26 + t), (c + d * 1, 27 + t)], [5, 4.4, 3.6]), m, "round", bias=.2 - .3 * (d < 0))
    if stone:
        for x2, y2 in ((c - 8, 39), (c + 6, 33), (c - 4, 21)):
            g.part(g.ell(x2, y2, 2.4, 1.6), LEAF, "round", bias=-.7, line=False)
        g.crease([(c + 2, 30), (c + 5, 34), (c + 3, 38)], -2, smooth=False)
    return g.image()


def flame_skull(p):
    g, t = fig(), (0, -1.6, 1, 0)[p]; g.halo(24, 25 + t, 22, "#fc7c14", 120); flame(g, 22, 38 + t, 36, 31, p, FIRE, 6, -.1, -5)
    skullhead(g, 24, 26 + t, 12, BONE, "#ff5c1c", open=2 + 4 * (p == 3), teeth=5); g.crease([(16, 20 + t), (19, 24 + t), (17, 28 + t)], -2, smooth=False)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 7, 16 + t), (24 + d * 14, 8 + t), (24 + d * 11, 18 + t)]), FIRE, "bevel", bevel=1.4, bias=.2)
    return g.image()


def sheet_ghost(p, kind="classic"):
    """The one everybody dresses up as; the ones who dress up as nothing."""
    g = fig(); m = {"classic": WHITE, "lady": GHOST, "gent": MIST}[kind]; hit = p == 3; x, y = spook(g, p, m, 24, 18, 12, 27, 4, .2); t = (0, -1.6, 1, 0)[p]
    if kind == "classic":
        for q in ((13, 31), (34, 27), (19, 38)):
            g.part(g.poly([(q[0] - 2.4, q[1] - 2.4 + t), (q[0] + 2.4, q[1] - 2 + t), (q[0] + 2, q[1] + 2.4 + t), (q[0] - 2, q[1] + 2 + t)]), (BLUE, CRIMSON, LEAF)[q[0] % 3], "bevel", bevel=1, bias=.2)
    hollow(g, x, y, "#ffbc34" if kind == "classic" else "#64c8ff", 3 * hit + (kind == "classic") * 2)
    if kind == "lady":
        g.part(g.poly([(x - 13, y + 1), (x - 10, y - 9), (x, y - 13), (x + 10, y - 9), (x + 13, y + 1), (x + 9, y + 12), (x + 7, y - 3), (x, y - 7), (x - 7, y - 3), (x - 9, y + 12)], smooth=True), GRAVEV, "round", bias=.2)
        g.part(g.ell(x + 9, y - 6, 2.8), RED, "round", bias=.3)
    if kind == "gent":
        g.part(g.poly([(x - 11, y - 6), (x + 12, y - 6), (x + 11, y - 3.6), (x - 10, y - 3.6)]), DARK, "bevel", bevel=1.2, bias=.7); g.part(g.poly([(x - 7, y - 6), (x - 7.6, y - 15), (x + 8, y - 15), (x + 7.4, y - 6)]), DARK, "bevel", bevel=1.8, bias=.7); g.part(g.poly([(x - 7, y - 9), (x + 7.6, y - 9), (x + 7.4, y - 6.6), (x - 7, y - 6.6)]), GRAVEV, "bevel", bevel=1, bias=.3)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 11, 26 + t), (24 + d * 17, (26 if not hit else 19) + t), (24 + d * 20, (30 if not hit else 14) + t)], [6, 5, 3]), m, "round", bias=.2 - .4 * (d < 0))
    return g.image()


def sparkle(n):
    g = fig(); r = (9, 6)[n - 1]; g.halo(24, 26, 14, "#64c8ff", 80); star(g, 24, 26, r + 4, GHOST, 0, .4, 4, .24); star(g, 34, 15, r * .5, GHOST, 0, .4); star(g, 14, 34, r * .5, GHOST, 0, .4)
    return g.image()


def risen(p, kind):
    """The arena's fallen, one more bout: rotten, but still in their colours."""
    trim = {"warrior": CRIMSON, "mage": GRAVEV, "archer": EARTH, "brawler": SCORCH}[kind]
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, {"brawler": 1.1, "mage": .98}.get(kind, 1.02)); m = ROTB
    if kind == "mage":
        b.robe(trim, 7.4, 11, 45, 0, ragged=True); b.arm(-1, trim, b.at(-1, -3, 10), m, 5.8)
    else:
        b.legs(trim, SHROUD, 6); b.arm(-1, m, b.at(-1, -3, 10), m, 5.4 + (kind == "brawler") * 1.4); b.torso(m, 8.2 + (kind == "brawler"), 5.8)
        if kind != "brawler":
            ragged(g, b, trim, 8.6, 36)
        else:
            g.part(g.limb([(b.cx - 7 + b.lean, b.sy), (b.cx + 6, 29)], 3.6, smooth=False), SCORCH, "round")
        b.belt(LEATHER, BRONZE, 31, 7.4)
    ribs(g, b.cx - 1 + b.lean, b.sy + 7, 7, 7, 2, OLDBONE, False)
    x, y = b.hx, b.hy
    b.head(m, 6.4, 6.6); lit(g, x - 1, y - 2, "#ff5c3c", 2, 2); lit(g, x + 4, y - 2, "#ff5c3c", 2, 2); mouth(g, x + 2, y + 4, 7, 2 + 2.6 * hit, 3)
    if kind == "warrior":
        helm(g, x, y, BRONZE, CRIMSON); epaul(g, b, BRONZE); l = b.at(-1, -3, 10); g.part(g.ell(l[0], l[1], 7.4, 8), BRONZE, "round", bias=-.1); g.part(g.ell(l[0], l[1], 3), CRIMSON, "round", bias=.2)
    if kind == "mage":
        g.part(g.poly([(x - 9, y + 7), (x - 9, y - 3), (x - 3, y - 11), (x + 5, y - 10), (x + 9, y - 3), (x + 4, y - 5), (x - 3, y - 4), (x - 5, y + 2), (x - 4, y + 8)]), trim, "bevel", bevel=2.2, bias=.4)
    if kind == "archer":
        g.part(g.poly([(x - 8, y + 5), (x - 8, y - 3), (x - 3, y - 9), (x + 5, y - 9), (x + 11, y - 4), (x + 4, y - 4), (x - 3, y - 4), (x - 4, y + 6)]), EARTH, "bevel", bevel=2, bias=.2); g.part(g.limb([(x, y - 8), (x - 7, y - 13), (x - 12, y - 11)], [2.4, 2.4, .9]), RED, "round", bias=.3)
    if kind == "brawler":
        g.part(g.poly([(x - 5, y - 6), (x - 2, y - 13), (x + 1, y - 7), (x + 3, y - 13), (x + 5, y - 6)]), CORAL, "bevel", bevel=1.4, bias=.2)
    if kind == "archer":
        def bow(x, y, a):
            P = along(x, y, a); g.part(g.limb([P(-5, -15), P(2, -9), P(3, 0), P(2, 9), P(-5, 15)], [1.6, 2.8, 3, 2.8, 1.6]), BONE, "round", bias=0); g.stroke([P(-5, -15), P(-5, 15)], "#d8f4f8", smooth=False)
        if hit:
            bow(45, 21, 90); b.arm(1, m, (47, 21), m, 5.4)
            for y2 in (18, 25):
                g.part(g.limb([(58, y2), (76, y2)], 1.6, smooth=False), WOOD, "round"); g.part(g.poly([(75, y2 - 3), (85, y2), (75, y2 + 3)]), VERD, "bevel", bevel=1, bias=.4)
        else:
            h = b.at(1, 5, 7); bow(*h, 82); b.arm(1, m, h, m, 5.4)
        return g.image()
    if kind == "brawler":
        def fist(x, y):
            g.part(g.ell(x, y, 5.4, 5), SCORCH, "round", bias=.3)
            for a in (40, 80, 120):
                spike(g, x, y, a, 8, 2.6, IRON, .4)
        if hit:
            b.arm(1, m, (45, 21), None, 7); fist(48, 21); star(g, 68, 21, 13, FIRE, 0, .4, 8, .44); star(g, 68, 21, 6, WHITE, 20, 1)
        else:
            h = b.at(1, 5, 4); b.arm(1, m, h, None, 7, elbow=b.at(1, 5, 9)); fist(*h)
        return g.image()

    def tool(x, y, a):
        if kind == "warrior":
            blade(g, x, y, a, 22, 5.4, VERD, BRONZE)
        else:
            e = staff(g, x, y, a, 18, 15, 2.4, SCORCH); g.halo(*e, 8, "#64f064", 140); skullhead(g, e[0], e[1], 4.4, OLDBONE, "#64f064", teeth=0)
    if hit:
        tool(46, 23, 84 if kind == "warrior" else 72); b.arm(1, trim if kind == "mage" else m, (46, 23), m, 5.6)
        if kind == "warrior":
            swipe(g, 47, 24, 27, VERD, -66, 34, 6, .1)
        else:
            for q, y2, r in ((74, 16, 4), (84, 24, 5), (74, 31, 3.4)):
                g.part(g.ell(q, y2, r), VERD, "round", bias=.5); g.dots([(q - 1, y2 - 1), (q + 1, y2 - 1)], INK)
    else:
        h = b.at(1, 5, 9); tool(*h, 14 if kind == "warrior" else 6); b.arm(1, trim if kind == "mage" else m, h, m, 5.6)
    return g.image()


def arena_skeleton(p):
    """A gladiator, by the netting."""
    g = fig(p == 3); hit = p == 3; b = bones(g, p, OLDBONE, 21, 1.02, rag=CRIMSON, glow=True); l = b.at(-1, -3, 10); bony(g, b, -1, l)
    for i in range(3):
        g.stroke([(l[0] - 4 + i * 4, l[1]), (l[0] - 6 + i * 5, l[1] + 12)], "#b89868", smooth=False); g.stroke([(l[0] - 6, l[1] + 3 + i * 4), (l[0] + 6, l[1] + 3 + i * 4)], "#b89868", smooth=False)
    skullhead(g, b.hx, b.hy, 6.8, OLDBONE, open=3 * hit); helm(g, b.hx, b.hy, BRONZE, BLUE)

    def tri(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-14, 0), P(17, 0)], 2, smooth=False), WOOD, "round"); g.part(g.limb([P(17, -5), P(17, 5)], 2.2, smooth=False), BRONZE, "round")
        for q in (-5, 0, 5):
            g.part(g.poly([P(17, q - 1.4), P(28 - (q != 0) * 2, q), P(17, q + 1.4)]), BRONZE, "bevel", bevel=1, bias=.4)
    if hit:
        tri(49, 23, 90); bony(g, b, 1, (46, 23)); star(g, 82, 23, 8, SOUL, 0, .8)
    else:
        h = b.at(1, 5, 8); tri(*h, 5); bony(g, b, 1, h)
    return g.image()


def blue_flame(p):
    g = fig(); floor(g, 24, 11); g.halo(24, 25, 22, "#3c6cec", 120); flame(g, 24, 45, 41, 27, p, SKY, 5, 0); flame(g, 24, 45, 23, 14, p + 1, WHITE, 3, 0)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 2, 28), (24 + d * 8, 24), (24 + d * 7, 30), (24 + d * 3, 31)]), DARK, "flat", bias=0, line=False, shadow=False)
    if p == 3:
        g.part(g.ell(24, 36, 4, 4), DARK, "flat", bias=0, line=False, shadow=False)
    return g.image()


def mushroom(n):
    """It feeds on what's underneath. It's growing."""
    g = fig(); k = (.62, .8, 1)[n]; floor(g, 24, 13 * k)
    g.part(g.poly([(24 - 5 * k, 45.4), (24 - 4 * k, 45 - 20 * k), (24 + 4 * k, 45 - 20 * k), (24 + 7 * k, 45.4)], smooth=False), OLDBONE, "round", bias=.1)
    y = 45 - 22 * k
    g.part(g.poly([(24 - 20 * k, y + 4 * k), (24 - 16 * k, y - 9 * k), (24, y - 20 * k), (24 + 16 * k, y - 9 * k), (24 + 20 * k, y + 4 * k), (24, y + 8 * k)], smooth=True), GRAVEV, "round", bias=.1); g.part(g.ell(24, y + 5 * k, 15 * k, 3 * k), OLDBONE, "round", bias=-.7, line=False)
    for dx, dy, r in ((-9, -6, 3), (2, -13, 3.6), (10, -4, 2.8), (-1, -2, 2)):
        g.part(g.ell(24 + dx * k, y + dy * k, r * k), VERD, "round", bias=.4, line=False)
    skullhead(g, 24, 45 - 9 * k, 4.4 * k, OLDBONE, "#64f064", teeth=0) if n else None
    return g.image()


LOOKS.put("Flying Flame Skull", W(flame_skull), {1: W(flame_skull)}, old=16, tall=.95, restless=True)
LOOKS.put("Zombie Hulk", W(blue_zombie, hulk=True), {1: W(blue_zombie, hulk=True, second=1)}, old=16, tall=1.15); LOOKS.put("Blue Zombie", W(blue_zombie))
LOOKS.put("Werewolf", W(werewolf), old=16, tall=1.15); LOOKS.put("Mini Werewolf", W(werewolf, pup=True), tall=1.35)
for _i in range(3):
    LOOKS.put("Troll %d" % (_i + 1), W(troll, n=_i), old=16, tall=1.15)
LOOKS.put("Arena Possessed Girl", W(possessed), old=16, tall=1.1, restless=True)
LOOKS.put("Arena Statue Left", W(angel, side=-1), {1: W(angel, side=-1, stone=True)}, old=16, tall=1.15); LOOKS.put("Arena Statue Right", W(angel), {1: W(angel, stone=True)}, old=16, tall=1.15)
LOOKS.put("Classic Ghost", W(sheet_ghost), {1: W(flame_skull)}, tall=1.35, restless=True)
LOOKS.put("Arena Ghost 1", W(sheet_ghost, kind="lady"), restless=True); LOOKS.put("Arena Ghost 2", W(sheet_ghost, kind="gent"), {k: S(sparkle, n=k) for k in (1, 2)}, restless=True)
for _k in ("warrior", "mage", "archer", "brawler"):
    LOOKS.put("Arena Risen " + _k.title(), W(risen, kind=_k), tall=1.4)
LOOKS.put("Arena Skeleton", W(arena_skeleton), tall=1.4); LOOKS.put("Arena Blue Flame", W(blue_flame), tall=1.2, restless=True)
LOOKS.put("Arena Mushroom", S(mushroom, n=0), {k: S(mushroom, n=k) for k in (1, 2)}, tall=1.25)

# ---- the Ice Cave: Esben's friends, or what's left of them

RIME = ramp("#081830", "#184874", "#3484b8", "#6cc0ec", "#b8ecff", "#ffffff")
YETI = ramp("#34405c", "#7888a8", "#b0bcd4", "#dce4f0", "#ffffff", "#ffffff")


@large
def shielded_king(p):
    """The cave's first king, still behind the ice he hid in."""
    g = big(p == 3); hit = p == 3; b = Man(g, p, 21, 1.12); g.halo(21, 22, 20, "#6cc0ec", 80)
    b.cape(NAVY, 13, 43, -.1); b.legs(RIME, SLATE, 6.4); b.arm(-1, SLATE, b.at(-1, -2, 9), RIME, 6); b.torso(SLATE, 8.8, 6.4, .1)
    g.part(g.poly([(b.cx - 5 + b.lean, b.sy), (b.cx + 5 + b.lean, b.sy), (b.cx + b.lean, b.sy + 9)]), RIME, "bevel", bevel=1.6, bias=.3); b.belt(NAVY, STEEL, 31, 7.4); g.part(g.poly([(b.cx - 7, 32), (b.cx + 7, 32), (b.cx + 5, 40), (b.cx, 37), (b.cx - 5, 40)]), NAVY, "bevel", bevel=1.6)
    for d in (-1, 1):
        q = b.at(d, 0, -1)
        for a in (-20, 14, 46):
            spike(g, *q, a * d, 9, 4, RIME, .2)
        g.part(g.ell(*q, 5, 3.8), SLATE, "round", bias=.4 - .4 * (d < 0))
    x, y = b.hx, b.hy
    b.head(MIST, 6.4, 6.8); g.part(g.poly([(x - 6, y + 1), (x - 3, y + 4), (x + 1, y + 6), (x + 6, y + 4), (x + 7, y + 9), (x + 3, y + 16), (x, y + 12), (x - 3, y + 15), (x - 6, y + 8)]), WHITE, "bevel", bevel=1.8, bias=0); lit(g, x - 1, y - 2, "#ffffff", 2, 2, "#64ecf0"); lit(g, x + 4, y - 2, "#ffffff", 2, 2, "#64ecf0")
    if hit:
        g.part(g.ell(x + 2.6, y + 4.6, 2.6, 2), DARK, "flat")
    for a, ln in ((-44, 9), (-20, 12), (4, 15), (28, 12), (50, 9)):
        spike(g, x + .4, y - 4, a, ln, 4, RIME, .3)
    g.part(g.poly([(x - 7, y - 3), (x + 8, y - 3), (x + 8, y - 6), (x - 7, y - 6)]), STEEL, "bevel", bevel=1, bias=.3)
    l = b.at(-1, -3, 9)
    if not hit:
        g.part(g.poly([(l[0] - 8, l[1] - 12), (l[0], l[1] - 16), (l[0] + 8, l[1] - 12), (l[0] + 9, l[1] + 3), (l[0], l[1] + 14), (l[0] - 9, l[1] + 3)]), RIME, "bevel", bevel=3, bias=.1); g.stroke([(l[0], l[1] - 14), (l[0] - 2, l[1]), (l[0], l[1] + 12)], "#ffffff", smooth=False); g.stroke([(l[0] - 7, l[1] - 3), (l[0] - 2, l[1]), (l[0] + 7, l[1] - 4)], "#ffffff", 170, smooth=False)
        h = b.at(1, 6, 9); blade(g, *h, 12, 26, 6.6, RIME, STEEL); b.arm(1, SLATE, h, RIME, 6)
    else:
        swipe(g, 50, 24, 32, RIME, -66, 36, 9, .3); blade(g, 47, 23, 86, 28, 6.8, RIME, STEEL); b.arm(1, SLATE, (47, 23), RIME, 6)
    return g.image()


def yeti(p, great=False):
    """Mostly fur. The rest is teeth."""
    g = fig(p == 3); hit = p == 3; s = (0, 1.8, -1.8, 0)[p]; t = (0, 1, 0, -1)[p]; ln = 2 * hit; floor(g, 23, 17)
    for d in (-1, 1):
        x = 23 + d * 7 + s * d; g.part(g.poly([(x - 5, 37), (x + 5, 37), (x + 6, 43), (x - 5, 43)]), YETI, "round", bias=-.2 - .3 * (d < 0)); g.part(g.poly([(x - 5, 42), (x + 4, 42), (x + 7.4, 45.6), (x - 5, 45.6)]), RIME, "bevel", bevel=1.4)
    arm = [(9 + ln, 19 + t), (4, 29 + t), (6, 36 + t)] if not (hit and not great) else [(9, 18), (4, 11), (7, 5)]
    g.part(g.limb(arm, [10, 9, 7]), YETI, "round", bias=-.3); g.part(g.ell(*arm[-1], 4.4), RIME, "round", bias=0)
    pts = []
    for i in range(20):
        P = along(23 + ln * .5, 24 + t, i * 18); r = 19 + (i % 2) * 2.4 - 3 * abs(math.sin(math.radians(i * 18))) * .7; pts.append(P(r, 0))
    g.part(g.poly(pts), YETI, "round", bias=.1)
    for x, y in ((12, 28), (18, 33), (26, 35), (33, 31), (15, 37), (36, 24)):
        g.crease([(x, y + t), (x + 1, y + 4 + t)], -1)
    x, y = 25 + ln, 17 + t
    g.part(g.poly([(x - 9, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 9, y - 3), (x + 9, y + 5), (x + 4, y + 9), (x - 4, y + 9), (x - 9, y + 5)], smooth=True), RIME, "round", bias=.1)
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1.4, y - 1), (x + d * 7, y - 4), (x + d * 6.4, y), (x + d * 3, y + 1)]), WHITE, "flat", bias=0, line=False, shadow=False); g.dots([(x + d * 4, y - 2), (x + d * 4, y - 1)], INK)
        if great:
            g.part(g.limb([(x + d * 8, y - 7), (x + d * 14, y - 10), (x + d * 13, y - 17)], [5, 4, 1]), HORN, "round", bias=.3 - .3 * (d < 0))
    mouth(g, x, y + 5, 13, 4 + 3 * hit, 5); g.part(g.poly([(x - 2, y), (x + 2, y), (x, y + 2.4)]), NAVY, "flat", bias=0, line=False, shadow=False)
    if hit:
        if great:
            g.part(g.limb([(38, 20), (48, 18), (54, 19)], [10, 9, 7]), YETI, "round", bias=.2); g.part(g.ell(56, 19, 5), RIME, "round", bias=.2)
            for a, y2 in ((62, 9), (84, 18), (106, 28)):
                P = along(58, 19, a); g.part(g.poly([P(8, -4), P(20, -3), P(33, 0), P(20, 3), P(8, 4)]), RIME, "bevel", bevel=2, bias=.3)
        else:
            g.part(g.limb([(38, 20), (45, 15)], [9, 7]), YETI, "round", bias=.2); g.part(g.ell(46, 14, 4), RIME, "round", bias=.2); g.part(g.ell(70, 19, 9), WHITE, "round", bias=.1)
            for y2 in (13, 19, 25):
                g.stroke([(51, y2), (59, y2)], "#ffffff", 180, smooth=False)
    else:
        g.part(g.limb([(38, 20 + t), (43, 29 + t), (41, 36 + t)], [10, 9, 7]), YETI, "round", bias=.1); g.part(g.ell(41, 37 + t, 4.4), RIME, "round", bias=.3)
    return g.image()


def snow_bat(p, mama=False):
    g = fig(); m = YETI if not mama else RIME; bat(g, p, m, RIME if not mama else NAVY, SKY, 1.1, "#ff5c8c", 9, y=23)
    if mama:
        t = (0, -2, 2, 0)[p]
        for a in (-34, 0, 34):
            spike(g, 24, 16 + t, a, 9, 4, CYAN, .4)
    return g.image()


def whirlwind(p):
    g = fig(); hit = p == 3; floor(g, 24, 8); g.halo(24, 20, 21, "#b8ecff", 90)
    for i in range(7):
        y = 6 + i * 6; w = 21 - i * 2.8 + hit * 2; x = 24 + math.sin(p * 2.1 + i * 1.1) * 2.6
        g.part(g.ell(x, y, w, 5 - i * .4), WHITE if i % 2 else SKY, "round", bias=.1); g.part(g.ell(x + 2, y - 1.4, w * .66, 2 - i * .1), RIME, "flat", bias=-.4, line=False, shadow=False)
        a = p * 2 + i; g.part(g.poly([(x + math.cos(a) * w * .9 - 2, y), (x + math.cos(a) * w * .9, y - 3), (x + math.cos(a) * w * .9 + 2, y), (x + math.cos(a) * w * .9, y + 3)]), CYAN, "bevel", bevel=1, bias=.5)
    return g.image()


def ice_crystal(p):
    g, t = fig(), (0, -1, .6, 0)[p]; hit = p == 3; floor(g, 24, 15); g.halo(24, 24, 22, "#6cc0ec", 110 + 50 * hit)
    for x, y, a, ln, w in ((13, 42, -30, 24, 9), (36, 42, 30, 22, 9), (18, 44, -12, 31, 10), (31, 44, 13, 29, 10)):
        P = along(x, y, a); g.part(g.poly([P(-3, -w * .4), P(ln * .7, -w * .5), P(ln, 0), P(ln * .7, w * .5), P(-3, w * .4)]), RIME, "bevel", bevel=2.4, bias=-.1)
    g.part(g.poly([(18, 45), (16, 15 + t), (24, 1 + t), (32, 15 + t), (30, 45)]), RIME, "bevel", bevel=3.4, bias=.2); g.stroke([(24, 2 + t), (25, 17 + t), (23, 44)], "#ffffff", smooth=False)
    g.part(g.ell(24, 25 + t, 5 + hit), WHITE, "round", bias=.6, line=False)
    for a in (0, 60, 120):
        P = along(24, 25 + t, a); g.stroke([P(-8, 0), P(8, 0)], "#ffffff", 220, smooth=False)
    return g.image()


LOOKS.put(["ic CreepyTime", "ic shielded king"], W(shielded_king), old=16, tall=1.15)
LOOKS.put("Big Yeti", W(yeti, great=True), old=16, tall=1.15); LOOKS.put("Mini Yeti", W(yeti), tall=1.25)
LOOKS.put("Snow Bat Mama", W(snow_bat, mama=True), old=16, tall=1.1, restless=True); LOOKS.put("Snow Bat", W(snow_bat), tall=1.5, restless=True)
LOOKS.put("ic Whirlwind", W(whirlwind), tall=1.3, restless=True); LOOKS.put("CC", W(ice_crystal), old=16, tall=1.0, restless=True)
