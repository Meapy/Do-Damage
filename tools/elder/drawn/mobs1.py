"""The Elder Pirate Cave, the Elder Spider Den, the Elder Snake Pit and the Elder Jungle: everything in them
but their bosses."""
import math

from .mob import *  # noqa: F401,F403
from .mob import along, Looks, Man, S, W

LOOKS = Looks()

# ---- the Pirate Cave: Dreadstump's crew

NAVYC = ramp("#04081c", "#101c44", "#1e3470", "#3458a8", "#6c90dc", "#c8dcff")
GREYH = ramp("#14161e", "#444a58", "#747c8c", "#a4acb8", "#d4dae2", "#ffffff")
SAILC = ramp("#1c2030", "#5c6880", "#a0acc4", "#dce4f0", "#ffffff", "#ffffff")
STRAW = ramp("#38200c", "#90601c", "#d09c38", "#f8d068", "#fff0b0", "#ffffff")


def bandana(g, x, y, mat):
    g.part(g.poly([(x - 7, y - 1), (x - 6, y - 6), (x, y - 8), (x + 5.6, y - 6), (x + 7, y - 2), (x + 2, y - 2.6)]), mat, "round", bias=.4)
    g.part(g.poly([(x - 6, y - 2), (x - 11, y - 1), (x - 12, y + 4), (x - 8, y + 1), (x - 8, y + 5), (x - 5, y)]), mat, "bevel", bevel=1.2, bias=-.1)
    g.dots([(x - 2, y - 5), (x + 2, y - 5), (x, y - 4), (x + 4, y - 4)], "#ffffff")


def bicorne(g, x, y, mat, trim, k=1.0, badge="skull", plume=None):
    if plume:
        g.part(g.limb([(x - 3, y - 7 * k), (x - 8, y - 13 * k), (x - 14, y - 11 * k)], [4, 5, 1.4]), plume, "round", bias=.3)
    g.part(g.poly([(x - 11 * k, y - 1), (x - 8 * k, y - 6 * k), (x - 2, y - 11 * k), (x + 4, y - 11 * k), (x + 9 * k, y - 6 * k), (x + 12 * k, y - 1), (x + 5, y - 3), (x - 4, y - 3)]), mat, "bevel", bevel=2.4, bias=.2)
    g.stroke([(x - 11 * k, y - 2), (x - 4, y - 4), (x + 5, y - 4), (x + 12 * k, y - 2)], trim, smooth=False)
    if badge == "skull":
        g.part(g.ell(x + 1, y - 7 * k, 2.4), BONE, "round", bias=.6, line=False); g.dots([(x, y - 7 * k), (x + 2, y - 7 * k)], INK); g.dots([(x - 2, y - 4.6 * k), (x + 4, y - 4.6 * k)], "#dccfae")
    elif badge:
        g.part(g.ell(x + 1, y - 7 * k, 2), GOLD, "round", bias=.6)


def beard(g, x, y, mat, ln=8.0, w=6.0):
    g.part(g.poly([(x - w, y - 1), (x - w * .4, y + 1.6), (x + w * .9, y + 1), (x + w * 1.1, y - 1), (x + w, y + ln * .5), (x + w * .5, y + ln * .8), (x + 1, y + ln), (x - w * .5, y + ln * .8), (x - w * .9, y + ln * .5)]), mat, "bevel", bevel=2, bias=.2)
    for q in (-.4, .1, .5):
        g.crease([(x + q * w, y + 2.4), (x + q * w * .7, y + ln * .8)], -1)


def face(g, x, y, patch=False, scar=False, frown=True):
    if patch:
        g.stroke([(x - 6, y - 4), (x + 1, y - 1), (x + 7, y - 3)], INK, smooth=False)
        g.part(g.ell(x + .4, y - .4, 2, 2), DARK, "flat", bias=0)
    else:
        g.dots([(x, y - 1), (x, y)], INK)
        if frown:
            g.stroke([(x - 1, y - 3), (x + 1, y - 2)], INK, smooth=False)
    g.dots([(x + 4, y - 1), (x + 4, y)], INK)
    if frown:
        g.stroke([(x + 3, y - 2), (x + 5, y - 3)], INK, smooth=False)
    if scar:
        g.dots([(x + 5, y + 1), (x + 5, y + 2), (x + 6, y + 3)], "#8c2c20")


def coat(g, b, mat, trim, shirt=CLOTH):
    """An officer's coat, open over a shirt."""
    c, l = b.cx, b.lean
    g.part(g.poly([(c - 8 + l, b.sy - 2), (c + 8 + l, b.sy - 2), (c + 9, b.sy + 8), (c + 11 + b.s * .4, 41), (c + 4, 40), (c + 2, 34), (c - 2, 34), (c - 5, 41), (c - 12 + b.s * .4, 40), (c - 9, b.sy + 8)]), mat, "bevel", bevel=2.6, bias=.1)
    g.part(g.poly([(c - 2 + l, b.sy - 2), (c + 5 + l, b.sy - 2), (c + 4, 33), (c - .6, 33)]), shirt, "bevel", bevel=1.4, bias=.1)
    for q in (0, 4, 8):
        g.dots([(c - 3 + l * .5, b.sy + 1 + q), (c + 6 + l * .5, b.sy + 1 + q)], trim)
    g.stroke([(c + 4, 39), (c + 10 + b.s * .4, 40)], trim, smooth=False); g.stroke([(c - 5, 40), (c - 11 + b.s * .4, 39)], trim, smooth=False)
    b.belt(LEATHER, GOLD, 31, 8)


def epaulette(g, b, d, mat=GOLD):
    x, y = b.at(d, 0, -2); g.part(g.ell(x, y, 4.4, 2.4), mat, "round", bias=.4)
    for i in (-3, 0, 3):
        g.stroke([(x + i, y + 2), (x + i, y + 3)], "#bc8420", smooth=False)


def brawler(p):
    """Bare fists, rope round the knuckles, an anchor on his chest."""
    g = fig(p == 3); b = Man(g, p, k=1.14)
    b.legs(NAVYC, LEATHER, 6.4)
    b.arm(-1, SKIN, b.at(-1, -2, 7), None, 6.8, elbow=(b.at(-1, -5, 6)))
    b.torso(SKIN, 8.4, 6)
    c = b.cx + b.lean
    g.stroke([(c - 4, b.sy + 3), (c, b.sy + 4.6), (c + 4, b.sy + 3)], "#8c4c30", smooth=False)
    g.dots([(c, b.sy + 6), (c, b.sy + 7), (c, b.sy + 8), (c, b.sy + 9), (c - 1, b.sy + 7), (c + 1, b.sy + 7), (c - 2, b.sy + 9), (c + 2, b.sy + 9), (c - 1, b.sy + 10), (c + 1, b.sy + 10), (c, b.sy + 10)], "#24406c")
    b.belt(RED, None, 31, 8)
    g.part(g.poly([(b.cx - 7, 31), (b.cx - 10, 38), (b.cx - 5, 37)]), RED, "bevel", bevel=1)
    b.head(SKIN); face(g, b.hx, b.hy, scar=True); bandana(g, b.hx, b.hy, RED)
    g.stroke([(b.hx + 1, b.hy + 4), (b.hx + 5, b.hy + 4)], "#38180e", smooth=False)

    def wrap(x, y, r):
        g.part(g.ell(x, y, r, r * .92), CLOTH, "round", bias=.2)
        for q in (-.5, .1, .6):
            g.stroke([(x + q * r - 1, y - r * .7), (x + q * r + 1, y + r * .7)], "#9a9088", smooth=False)
    wrap(b.at(-1, -2, 7)[0], b.at(-1, -2, 7)[1], 4.2)
    if p == 3:
        g.part(g.limb([b.at(1, 0, 0), (46, 20), (56, 21)], [7.4, 7, 6]), SKIN, "round", bias=.3); wrap(60, 21, 6.4)
        star(g, 73, 21, 10, YELLOW, 0, .8, 8, .5); star(g, 73, 21, 5, WHITE, 22, 1)
    else:
        h = b.at(1, 5, 3 - b.t); b.arm(1, SKIN, h, None, 7.2, elbow=b.at(1, 6, 9)); wrap(h[0], h[1], 4.6)
    return g.image()


def sailor(p):
    """A striped shirt and a boarding cutlass."""
    g = fig(p == 3); b = Man(g, p)
    b.legs(SAILC, SKIN, 6)
    b.arm(-1, SAILC, b.at(-1, -3, 11), SKIN)
    b.torso(SAILC, 8, 6.2)
    for q in range(2, 13, 3):
        g.crease([(b.cx - 9 + b.lean, b.sy + q), (b.cx + b.lean, b.sy + q + 1), (b.cx + 9 + b.lean, b.sy + q)], -2)
    b.belt(LEATHER, BRONZE)
    b.head(TAN); face(g, b.hx, b.hy); bandana(g, b.hx, b.hy, NAVYC)
    beard(g, b.hx + 1, b.hy + 4, BRONZE, 4, 5)
    if p == 3:
        blade(g, 47, 24, 84, 25, 5, curve=-3); swipe(g, 50, 24, 25, SAILC, -66, 30, 7); b.arm(1, SAILC, (46, 24), TAN)
    else:
        h = b.at(1, 6, 9); blade(g, *h, 18, 21, 5, curve=3); b.arm(1, SAILC, h, TAN)
    return g.image()


def veteran(p):
    """One eye, one hook, forty years at sea."""
    g = fig(p == 3); b = Man(g, p, k=1.06)
    b.legs(MOSS, LEATHER, 6)
    b.arm(-1, CRIMSON, b.at(-1, -3, 10), None)
    hx, hy = b.at(-1, -3, 10)
    g.part(g.poly([(hx - 3, hy - 1), (hx + 3, hy - 1), (hx + 2, hy + 3), (hx - 2, hy + 3)]), BRONZE, "bevel", bevel=1)
    g.part(g.limb([(hx, hy + 3), (hx - 1, hy + 7), (hx + 3, hy + 9), (hx + 5, hy + 6)], [2, 2, 1.8, .8]), STEEL, "round", bias=.4)
    b.torso(CRIMSON, 8.2, 6.6)
    g.part(g.poly([(b.cx - 1 + b.lean, b.sy - 3), (b.cx + 5 + b.lean, b.sy - 3), (b.cx + 3, b.hip), (b.cx, b.hip)]), CLOTH, "bevel", bevel=1.2)
    g.part(g.limb([(b.cx - 7 + b.lean, b.sy - 1), (b.cx + 7, b.hip - 2)], 2.6, smooth=False), LEATHER, "round")
    b.belt(LEATHER)
    b.head(SKIN); beard(g, b.hx, b.hy + 3, GREYH, 10, 6.4); face(g, b.hx, b.hy, patch=True); bandana(g, b.hx, b.hy, CRIMSON)

    def axe(x, y, deg):
        P = along(x, y, deg)
        g.part(g.limb([P(-7, 0), P(17, 0)], 2.4, smooth=False), WOOD, "round")
        g.part(g.poly([P(11, 1), P(17, 1), P(21, 8), P(14, 10.4), P(8, 8)]), STEEL, "bevel", bevel=2, bias=.4)
        g.part(g.poly([P(12, -1), P(15.4, -1), P(14, -6)]), STEEL, "bevel", bevel=1.2)
    if p == 3:
        swipe(g, 48, 26, 27, STEEL, -80, 24, 7, .2); axe(48, 22, 70); b.arm(1, CRIMSON, (48, 22), SKIN)
    else:
        h = b.at(1, 6, 9); axe(h[0], h[1], 8); b.arm(1, CRIMSON, h, SKIN)
    return g.image()


def lieutenant(p):
    """The youngest officer, and the neatest."""
    g = fig(p == 3); b = Man(g, p)
    b.legs(SAILC, DARK, 5.6)
    b.arm(-1, NAVYC, b.at(-1, -1, 10), SKIN)
    coat(g, b, NAVYC, "#f0bc44")
    b.head(SKIN); face(g, b.hx, b.hy, frown=False)
    g.part(g.poly([(b.hx - 6, b.hy - 3), (b.hx - 7, b.hy + 5), (b.hx - 4, b.hy + 3), (b.hx - 3, b.hy - 2)]), GINGER, "bevel", bevel=1.4)
    g.stroke([(b.hx + 1, b.hy + 3), (b.hx + 5, b.hy + 3)], "#7c3408", smooth=False)
    bicorne(g, b.hx, b.hy - 2, NAVYC, "#f0bc44", .8, "gold")
    if p == 3:
        blade(g, 46, 22, 90, 34, 3.4, STEEL); star(g, 84, 22, 6, WHITE, 0, 1); b.arm(1, NAVYC, (45, 22), SKIN)
    else:
        h = b.at(1, 6, 7); blade(g, *h, 24, 22, 3.4, STEEL); b.arm(1, NAVYC, h, SKIN); epaulette(g, b, 1, GOLD)
    return g.image()


def commander(p):
    """Red coat, black beard, a pistol for conversation."""
    g = fig(p == 3); b = Man(g, p, k=1.08)
    b.legs(DARK, LEATHER, 6.2)
    b.arm(-1, CRIMSON, b.at(-1, -2, 11), SKIN); hx, hy = b.at(-1, -2, 11); blade(g, hx, hy, 200, 14, 4, curve=2)
    coat(g, b, CRIMSON, "#ffe898")
    b.head(SKIN); face(g, b.hx, b.hy, scar=True); beard(g, b.hx, b.hy + 3, DARK, 8)
    bicorne(g, b.hx, b.hy - 2, DARK, "#e4e4f0")

    def pistol(x, y, deg):
        P = along(x, y, deg)
        g.part(g.poly([P(-3, 4), P(-1, -1), P(6, -1.6), P(6, 1.4), P(1, 1.6), P(0, 5)]), WOOD, "bevel", bevel=1.2)
        g.part(g.poly([P(3, -2.4), P(14, -2.4), P(16, -3.4), P(16, 1.4), P(14, .4), P(3, .4)]), BRONZE, "bevel", bevel=1, bias=.3)
    if p == 3:
        pistol(44, 21, 90); star(g, 67, 21, 9, FIRE, 0, .5, 7, .5); star(g, 67, 21, 5, WHITE, 20, 1)
        for x, y, r in ((74, 15, 3), (78, 22, 3.6), (73, 28, 2.6)):
            g.part(g.ell(x, y, r), GREY, "round", bias=.4)
        b.arm(1, CRIMSON, (43, 22), SKIN)
    else:
        h = b.at(1, 6, 8); pistol(h[0], h[1], 40); b.arm(1, CRIMSON, h, SKIN); epaulette(g, b, 1, GOLD)
    return g.image()


def captain(p):
    """An old captain with a storm lantern, looking for a ship he sank."""
    g = fig(p == 3); b = Man(g, p, k=1.1)
    b.legs(DARK, LEATHER, 6.2)
    b.arm(-1, CLOAK_, b.at(-1, -4, 8), SKIN); hx, hy = b.at(-1, -4, 8)
    g.halo(hx - 1, hy + 8, 8, "#ffbc34", 120)
    g.part(g.poly([(hx - 4, hy + 4), (hx + 2, hy + 4), (hx + 3, hy + 12), (hx - 5, hy + 12)]), FIRE, "round", bias=.8); g.part(g.poly([(hx - 5, hy + 3), (hx - 1, hy), (hx + 3, hy + 3)]), BRONZE, "bevel", bevel=1); g.part(g.poly([(hx - 5, hy + 11), (hx + 3, hy + 11), (hx + 3, hy + 13), (hx - 5, hy + 13)]), BRONZE, "bevel", bevel=1)
    coat(g, b, CLOAK_, "#f2c878", LEATHER)
    b.head(TAN); face(g, b.hx, b.hy, frown=True); beard(g, b.hx, b.hy + 2, GREYH, 13, 7)
    bicorne(g, b.hx, b.hy - 2, CLOAK_, "#f2c878", 1.1, "skull", CRIMSON)
    if p == 3:
        swipe(g, 49, 23, 29, SAILC, -68, 30, 8); blade(g, 47, 23, 92, 27, 5.6, curve=-3); b.arm(1, CLOAK_, (46, 23), TAN)
    else:
        h = b.at(1, 6, 9); blade(g, *h, 14, 23, 5.6, curve=3); b.arm(1, CLOAK_, h, TAN); epaulette(g, b, 1, BRONZE)
    return g.image()


CLOAK_ = ramp("#140a06", "#3c2010", "#643818", "#905428", "#c08048", "#ecbc84")


def admiral(p):
    """More gold on his shoulders than most crews ever see."""
    g = fig(p == 3); b = Man(g, p, k=1.16)
    b.cape(CRIMSON, 13, 41, -.4)
    b.legs(SAILC, DARK, 6.4)
    b.arm(-1, SAILC, b.at(-1, -1, 11), SKIN)
    coat(g, b, SAILC, "#f0bc44", NAVYC)
    g.part(g.limb([(b.cx - 7 + b.lean, b.sy - 1), (b.cx + 7, b.hip - 3)], 3, smooth=False), CRIMSON, "round")
    b.head(SKIN); face(g, b.hx, b.hy); beard(g, b.hx, b.hy + 2, GINGER, 11, 7)
    bicorne(g, b.hx, b.hy - 2, NAVYC, "#f0bc44", 1.2, "gold", SAILC)
    if p == 3:
        blade(g, 47, 21, 88, 32, 4.6, STEEL, GOLD); star(g, 82, 20, 8, YELLOW, 0, .8); star(g, 82, 20, 4, WHITE, 45, 1); b.arm(1, SAILC, (46, 21), SKIN)
    else:
        h = b.at(1, 6, 8); blade(g, *h, 16, 25, 4.6, STEEL, GOLD); b.arm(1, SAILC, h, SKIN)
    epaulette(g, b, -1); epaulette(g, b, 1)
    return g.image()


def moll(p):
    """Throws a knife as well as any of them, and laughs louder."""
    g = fig(p == 3); b = Man(g, p, k=.92, low=1)
    for d in (-1, 1):
        x = b.cx + d * 3.6 + (b.s if d < 0 else -b.s) * .6
        g.part(g.poly([(x - 2, 40), (x + 2, 40), (x + 4.6, 45.6), (x - 2.4, 45.6)]), LEATHER, "bevel", bevel=1.2, bias=-.2 * (d < 0))
    b.arm(-1, CLOTH, b.at(-1, -5, 9), SKIN, elbow=b.at(-1, -7, 5))
    g.part(g.poly([(b.cx - 6, 29), (b.cx + 6, 29), (b.cx + 12 + b.s, 41), (b.cx + 5, 42.6), (b.cx - 2, 41.4), (b.cx - 12 + b.s, 42)]), CRIMSON, "bevel", bevel=3, bias=.1)
    for q in (-5, 0, 5):
        g.crease([(b.cx + q * .7, 32), (b.cx + q * 1.6 + b.s * .6, 41)], -1)
    g.stroke([(b.cx - 11 + b.s, 41), (b.cx - 2, 40), (b.cx + 11 + b.s, 40)], "#f0e8d4", smooth=False)
    b.torso(CLOTH, 7.6, 4.4, .2)
    g.part(g.poly([(b.cx - 5.6 + b.lean * .7, b.sy + 4), (b.cx + 6 + b.lean * .7, b.sy + 4), (b.cx + 5, 31), (b.cx - 5, 31)]), LEATHER, "bevel", bevel=1.6, bias=.2)
    for q in (0, 3, 6):
        g.dots([(b.cx + b.lean * .5, b.sy + 6 + q), (b.cx + 1 + b.lean * .5, b.sy + 6 + q)], "#e8c498")
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 8, y - 4), (x - 10, y + 6), (x - 9, y + 13), (x - 4, y + 11), (x - 3, y + 2)], smooth=True), STRAW, "round", bias=-.1)
    b.head(SKIN, 5.6, 6)
    g.dots([(x, y - 1), (x, y), (x + 4, y - 1), (x + 4, y)], INK); g.dots([(x + 1, y + 3), (x + 2, y + 3), (x + 3, y + 3)], "#c41c34"); g.dots([(x - 2, y + 2), (x + 5, y + 2)], "#f49070")
    g.part(g.poly([(x - 8, y + 1), (x - 8, y - 6), (x - 1, y - 9), (x + 6, y - 6), (x + 6, y - 3), (x, y - 5), (x - 4, y - 1)], smooth=True), STRAW, "round", bias=.3)
    g.part(g.poly([(x - 8, y - 4), (x - 1, y - 7), (x + 6, y - 5), (x + 6, y - 3), (x - 1, y - 5), (x - 7, y - 2)]), CRIMSON, "bevel", bevel=1)
    if p == 3:
        b.arm(1, CLOTH, (43, 19), SKIN)
        for q, y2 in ((56, 14), (66, 21), (58, 28)):
            blade(g, q, y2, 90 + (y2 - 21) * 1.4, 13, 3.4, STEEL, GOLD, guard=2.4)
    else:
        h = b.at(1, 5, 6); blade(g, *h, 30, 11, 3.4, STEEL, GOLD, guard=2.4); b.arm(1, CLOTH, h, SKIN)
    return g.image()


def hunchback(p):
    """He carries the powder. He'd rather you didn't smoke."""
    g = fig(p == 3); b = Man(g, p, 23, 1.1, 6)
    b.legs(LEATHER, SKIN, 6.2)
    g.part(g.ell(b.cx - 5 + b.lean * .5, b.sy + 2, 10, 8.6), CLOTH, "round", bias=-.3)
    P = along(b.cx - 8 + b.lean * .4, b.sy - 1, -34)     # the keg on his back
    g.part(g.poly([P(-3, -7), P(6, -8), P(15, -7), P(15, 6), P(6, 7), P(-3, 6)]), WOOD, "round", bias=.2, gain=1.1)
    for q in (0, 11):
        g.part(g.poly([P(q, -7.8), P(q + 2.4, -7.9), P(q + 2.4, 6.9), P(q, 6.8)]), IRON, "bevel", bevel=.9, bias=.2, shadow=False)
    g.part(g.limb([P(15, 0), P(19, 1), P(20, 5)], [1.4, 1.2, 1]), CLOTH, "round"); g.dots([P(21, 5), P(22, 6)], "#ffbc34"); g.halo(*P(21, 5), 3, "#fc7c14", 150)
    b.torso(CLOTH, 7.4, 6.4, 0)
    g.part(g.limb([(b.cx - 7 + b.lean, b.sy), (b.cx + 6, b.hip - 2)], 2.8, smooth=False), LEATHER, "round")
    b.arm(-1, SKIN, b.at(-1, -1, 12), SKIN, 5.4)
    x, y = b.hx + 2, b.hy + 1
    b.hx, b.hy = x, y
    b.head(SKIN, 6, 5.8)
    g.part(g.ell(x - .4, y - .8, 2.4), SCLERA, "round", bias=.6); g.dots([(x, y - 1), (x, y)], INK); g.dots([(x + 4, y)], INK)
    g.stroke([(x, y + 4), (x + 3, y + 3), (x + 5, y + 4)], "#38180e", smooth=False); g.px(x + 1, y + 4, "#fffae4")
    g.part(g.poly([(x - 6, y - 2), (x - 6, y - 5), (x - 2, y - 7), (x + 3, y - 6), (x - 1, y - 4)]), GINGER, "bevel", bevel=1.2)

    def club(x, y, deg):
        P = along(x, y, deg); g.part(g.limb([P(-4, 0), P(8, 0), P(20, 0)], [2.8, 4, 7], smooth=False), WOOD, "round", bias=.1)
        for u, v in ((13, -3), (17, 3), (18, -2)):
            g.dots([P(u, v)], "#d0d8e4")
    if p == 3:
        club(46, 26, 96); swipe(g, 47, 28, 26, SAND, -80, 14, 6, 0); b.arm(1, SKIN, (46, 26), SKIN, 5.8)
    else:
        h = b.at(1, 5, 10); club(h[0], h[1], 34); b.arm(1, SKIN, h, SKIN, 5.8)
    return g.image()


def cabin_boy(p):
    """The hat is the old captain's. So was the mop."""
    g = fig(p == 3); b = Man(g, p, 23, .8, 9)
    b.legs(NAVYC, SKIN, 5.4)
    b.arm(-1, SAILC, b.at(-1, -2, 8), SKIN, 4.8)
    b.torso(SAILC, 7.4, 6.4)
    for q in (3, 6, 9):
        g.crease([(b.cx - 7 + b.lean, b.sy + q), (b.cx + 7 + b.lean, b.sy + q)], -2)
    b.belt(LEATHER, GOLD)
    x, y = b.hx, b.hy
    b.head(SKIN, 6.4, 6.2)
    g.dots([(x, y), (x, y + 1), (x + 4, y), (x + 4, y + 1)], INK); g.dots([(x - 2, y + 2), (x + 6, y + 2), (x - 1, y + 3)], "#c67e54"); g.dots([(x + 1, y + 4), (x + 2, y + 4), (x + 3, y + 4)], "#8c4c30")
    g.part(g.poly([(x - 7, y - 1), (x - 6, y + 3), (x - 4, y), (x - 2, y - 2)]), STRAW, "bevel", bevel=1.2)
    bicorne(g, x, y - 1, DARK, "#a4acb8", 1.1)

    def mop(x, y, deg, wet):
        P = along(x, y, deg); g.part(g.limb([P(-13, 0), P(16, 0)], 2.2, smooth=False), WOOD, "round")
        for q in range(-3, 4):
            g.part(g.limb([P(15, q * .8), P(20, q * 2), P(24 - abs(q), q * 2.4 + wet)], [2.8, 2.6, 1.2]), CLOTH, "round", bias=.1 * (q % 2))
    if p == 3:
        mop(48, 26, 86, 0)
        for x2, y2 in ((78, 16), (83, 23), (80, 32), (88, 28)):
            g.part(g.ell(x2, y2, 2.4, 1.8), SKY, "round", bias=.5)
        b.arm(1, SAILC, (46, 26), SKIN, 5)
    else:
        h = b.at(1, 5, 6); mop(h[0], h[1], 12, 0); b.arm(1, SAILC, h, SKIN, 5)
    return g.image()


def parrot(p, body=BLUE, wingc=YELLOW, breast=YELLOW, hat=False):
    """It has learned every word the crew knows."""
    g, t, s = fig(), (0, -1, 1, -2)[p], (0, 1.4, -1.4, 0)[p]
    floor(g, 23, 10)
    g.part(g.poly([(17, 30 + t), (12, 37), (7, 45), (12, 45), (16, 41), (20, 35 + t)]), body, "bevel", bevel=1.6, bias=-.4)
    g.part(g.poly([(19, 31 + t), (13, 40), (13, 45.6), (18, 41), (22, 35 + t)]), wingc, "bevel", bevel=1.6, bias=-.1)
    for d in (-1, 1):
        x = 24 + d * 3 + s * d
        g.part(g.limb([(24 + d * 2.4, 37 + t), (x, 43)], [3, 2.2]), ORANGE, "round"); g.part(g.poly([(x - 3, 43), (x + 1, 42), (x + 5, 45.6), (x - 3, 45.6)]), ORANGE, "bevel", bevel=1)
    if p in (1, 3):
        g.part(g.poly([(17, 22 + t), (10, 12 + t), (2, 8 + t), (4, 14 + t), (3, 18 + t), (7, 20 + t), (8, 25 + t), (16, 29 + t)]), wingc, "bevel", bevel=2, bias=-.3)
    g.part(g.poly([(16, 20 + t), (24, 14 + t), (32, 19 + t), (33, 29 + t), (28, 38 + t), (20, 38 + t), (15, 30 + t)], smooth=True), body, "round", bias=0)
    g.part(g.poly([(25, 20 + t), (32, 21 + t), (32, 30 + t), (27, 37 + t), (24, 32 + t)], smooth=True), breast, "round", bias=.3, line=False)
    if p in (1, 3):
        g.part(g.poly([(22, 22 + t), (31, 21 + t), (43, 22 + t), (40, 26 + t), (41, 30 + t), (35, 31 + t), (33, 35 + t), (23, 32 + t)]), wingc, "bevel", bevel=2, bias=.2)
        for a, c in ((40, 23), (38, 28), (32, 32)):
            g.crease([(26, 24 + t), (a, c + t)], -1)
    else:
        g.part(g.poly([(16, 20 + t), (23, 20 + t), (25, 28 + t), (21, 37 + t), (15, 36 + t), (13, 28 + t)], smooth=True), wingc, "bevel", bevel=2.4, bias=.1)
        for q in (26, 30, 34):
            g.crease([(15, q + t), (18, q + 2 + t), (22, q + t)], -1)
    x, y = 27, 13 + t
    g.part(g.ell(x, y, 8, 7.6), body, "round", bias=.4)
    g.part(g.ell(x + 3.6, y - .4, 4, 4), WHITE, "round", bias=.3, line=False)
    g.dots([(x + 3, y - 1), (x + 4, y - 1), (x + 3, y), (x + 4, y)], INK); g.px(x + 3, y - 1, "#ffffff")
    j = 4 if p == 3 else 0
    if j:
        g.part(g.poly([(x + 7, y + 2), (x + 12, y + 3), (x + 9, y + 5 + j), (x + 6, y + 4)]), CRIMSON, "flat", bias=-1)
    g.part(g.poly([(x + 6, y + 3 + j * .6), (x + 11, y + 4 + j), (x + 7, y + 6 + j)]), GREY, "bevel", bevel=1)
    g.part(g.poly([(x + 6, y - 4), (x + 12, y - 3), (x + 15, y + 2), (x + 13, y + 6), (x + 11, y + 3), (x + 6, y + 3)]), BONE if hat else IRON, "round", bias=.4)
    if hat:
        bicorne(g, x - 1, y - 5, DARK, "#e4e4f0", .72, None)
    else:
        for a in (-46, -22, 0):
            spike(g, x - 2, y - 6, a, 7, 3, wingc, .2)
    return g.image()


def monkey(p):
    """Steals anything. Keeps everything."""
    g, s = fig(p == 3), (0, 1.8, -1.8, 0)[p]
    t = (0, -1, 0, -3)[p]
    floor(g, 22, 12)
    g.part(g.limb([(13, 35 + t), (5, 36), (3, 27), (8, 22), (11, 26)], [3.4, 3.2, 3, 2.6, 1.6]), CLOAK_, "round", bias=-.1)
    for d in (-1, 1):
        x = 21 + d * 6 + s * d
        g.part(g.limb([(21 + d * 4, 35 + t), (x + d * 2, 40), (x, 43)], [6, 5, 4]), CLOAK_, "round", bias=.1 - .4 * (d < 0)); g.part(g.poly([(x - 3, 42), (x + 2, 42), (x + 5, 45.6), (x - 3, 45.6)]), TAN, "bevel", bevel=1.4)
    g.part(g.limb([(14, 25 + t), (9, 31 + t), (12, 37 + t)], [5, 4.4, 4]), CLOAK_, "round", bias=-.4)
    g.part(g.poly([(14, 22 + t), (29, 22 + t), (30, 32 + t), (27, 38 + t), (16, 38 + t), (13, 32 + t)], smooth=True), CLOAK_, "round")
    g.part(g.poly([(12, 22 + t), (19, 21 + t), (20, 34 + t), (13, 35 + t)]), CRIMSON, "bevel", bevel=1.6); g.part(g.poly([(26, 21 + t), (31, 22 + t), (31, 34 + t), (26, 34 + t)]), CRIMSON, "bevel", bevel=1.6, bias=.2)
    x, y = 23, 14 + t
    for d in (-1, 1):
        g.part(g.ell(x + d * 9, y, 3.6, 4), CLOAK_, "round", bias=.2); g.part(g.ell(x + d * 9, y, 1.8, 2.2), TAN, "flat", line=False, shadow=False)
    g.part(g.ell(x, y, 9, 8.6), CLOAK_, "round", bias=.4)
    g.part(g.poly([(x - 5, y - 3), (x + 1, y - 4), (x + 7, y - 3), (x + 8, y + 3), (x + 4, y + 7), (x - 2, y + 7), (x - 5, y + 3)], smooth=True), TAN, "round", bias=.4, line=False)
    g.dots([(x - 2, y - 1), (x - 2, y), (x - 1, y - 1), (x - 1, y), (x + 4, y - 1), (x + 4, y), (x + 5, y - 1), (x + 5, y)], INK); g.dots([(x - 2, y - 1), (x + 4, y - 1)], "#ffffff")
    if p == 3:
        mouth(g, x + 2, y + 4, 8, 5, 3)
    else:
        g.stroke([(x - 1, y + 3), (x + 2, y + 5), (x + 5, y + 3)], "#40240f", smooth=False)
    g.part(g.poly([(x - 6, y - 5), (x - 4, y - 13), (x + 5, y - 13), (x + 6, y - 6)]), RED, "bevel", bevel=2, bias=.2); g.stroke([(x + 1, y - 13), (x + 7, y - 13), (x + 9, y - 8)], "#f0bc44", smooth=False); g.dots([(x + 9, y - 7), (x + 9, y - 6), (x + 8, y - 6)], "#ffe898")

    def coin(x, y, r=4.4):
        g.part(g.ell(x, y, r), GOLD, "round", bias=.4); g.part(g.ell(x, y, r * .56), GOLD, "flat", bias=-.8, line=False, shadow=False)
    if p == 3:
        g.part(g.limb([(29, 24 + t), (38, 20), (44, 14)], [5, 4.4, 4]), CLOAK_, "round", bias=.3)
        coin(55, 12); coin(66, 19, 5); coin(58, 26, 4)
        for q in (12, 19, 26):
            g.stroke([(46 + (q == 19) * 6, q), (50 + (q == 19) * 8, q)], "#ffe898", 200, smooth=False)
    else:
        coin(38, 26 + t); g.part(g.limb([(29, 24 + t), (36, 31 + t), (36, 28 + t)], [5, 4.4, 4]), CLOAK_, "round", bias=.3)
    return g.image()


PCAVE = dict(old=8, tall=1.12)
for _n, _f in (("Cave Pirate Brawler", brawler), ("Cave Pirate Sailor", sailor), ("Cave Pirate Veteran", veteran), ("Pirate Lieutenant", lieutenant),
               ("Pirate Commander", commander), ("Pirate Captain", captain), ("Pirate Admiral", admiral), ("Cave Pirate Moll", moll),
               ("Cave Pirate Hunchback", hunchback), ("Cave Pirate Cabin Boy", cabin_boy), ("Cave Pirate Monkey", monkey)):
    LOOKS.put(_n, W(_f), **PCAVE)
LOOKS.put("Cave Pirate Parrot", W(parrot), **PCAVE)


def macaw(p):
    return parrot(p, RED, LEAF, YELLOW, True)


LOOKS.put("Cave Pirate Macaw", W(macaw), **PCAVE)

# ---- the Spider Den: Arachna's brood

WIDOW = ramp("#020204", "#0a0a12", "#181824", "#2c2c40", "#585878", "#c0c0e0")
RECLUSE = ramp("#180c04", "#482a10", "#7c5020", "#ac7c38", "#d8b06c", "#fce8b4")


def den_spider(p, k, body, leg, eye, mark=None, spines=None, sign=None, hairy=False):
    g = fig(); floor(g, 24, 18 * k)
    y = 45 - 12 * k
    if hairy:
        for a in range(-70, 71, 20):
            P = along(24, y - 11 * k, a); spike(g, *P(8 * k, 0), a, 5 * k, 2 * k, leg, .1)
    spider(g, 24, y, k, p, body, leg, eye, mark, spines)
    top = y - 13 * k
    if sign == "hourglass":
        g.part(g.poly([(24 - 4 * k, top - 4 * k), (24 + 4 * k, top - 4 * k), (24, top), (24 + 4 * k, top + 4 * k), (24 - 4 * k, top + 4 * k), (24, top)]), RED, "bevel", bevel=1, bias=.8, line=False, shadow=False)
    if sign == "fiddle":
        g.part(g.ell(24, top - 1, 2.8 * k, 4 * k), leg, "flat", bias=-.6, line=False, shadow=False); g.stroke([(24, top + 3 * k), (24, top + 7 * k)], "#482a10", smooth=False)
    if sign == "shell":      # still wearing the egg
        g.part(g.poly([(24 - 9 * k, y - 11 * k), (24 - 8 * k, y - 18 * k), (24, y - 22 * k), (24 + 8 * k, y - 18 * k), (24 + 9 * k, y - 11 * k), (24 + 5 * k, y - 14 * k), (24 + 2 * k, y - 10 * k), (24 - 2 * k, y - 14 * k), (24 - 5 * k, y - 10 * k)]), CLOTH, "round", bias=.3)
        g.dots([(24 - 4 * k, y - 18 * k), (24 + 3 * k, y - 17 * k), (24, y - 19 * k)], "#98d868")
    return g.image()


def widow(p):
    return den_spider(p, 1.06, WIDOW, WIDOW, "#ff3c3c", sign="hourglass")


def spotted_widow(p):
    return den_spider(p, .98, WIDOW, IRON, "#ff5c4c", mark=YELLOW)


def recluse(p):
    return den_spider(p, .92, RECLUSE, RECLUSE, "#1c1004", sign="fiddle", hairy=True)


def red_spider(p):
    return den_spider(p, .9, RED, CRIMSON, "#ffe894")


def thorn_spider(p):
    return den_spider(p, 1.0, RED, CRIMSON, "#ffe894", mark=VIOLET, spines=BONE)


def hatchling(p):
    return den_spider(p, .86, VENOM, CHITIN, "#ffffff", sign="shell")


def webbing(g, x, y, r, n=8, turn=0.0, c="#e8f0e0", a=230):
    for i in range(n):
        P = along(x, y, turn + i * 360 / n); g.stroke([P(0, 0), P(r, 0)], c, a, smooth=False)
    for q in (.36, .66, .95):
        pts = [along(x, y, turn + i * 360 / n)(r * q, 0) for i in range(n + 1)]
        for u, v in zip(pts, pts[1:]):
            g.stroke([u, ((u[0] + v[0]) / 2 * .92 + x * .08, (u[1] + v[1]) / 2 * .92 + y * .08), v], c, a, smooth=False)


def egg_sac(p):
    """Bound to the floor with web, and something in it has started to move."""
    g, q = fig(), (0, 1.2, -.8, 2)[p]
    floor(g, 24, 15)
    for x in (4, 12, 37, 45):
        g.part(g.limb([(24 + (x - 24) * .4, 30), (x, 45)], [3, 1]), CLOTH, "round", bias=-.4)
    g.part(g.poly([(12 - q, 32), (15 - q, 18), (24, 9 - q), (33 + q, 18), (36 + q, 32), (32, 42), (24, 44), (16, 42)], smooth=True), CLOTH, "round", bias=.1, gain=1.1)
    g.part(g.ell(24, 28, 7.6 + q * .5, 9.6 + q * .6), VENOM, "round", bias=0, line=False, shadow=False)
    for d in (-1, 1):      # legs folded inside it
        for i in (0, 1, 2):
            g.stroke([(24 + d * 2, 28 + i), (24 + d * (5 + (p == 1)), 24 + i * 4), (24 + d * 3, 32 + i * 2)], "#0c2414", smooth=False)
    g.part(g.ell(24, 27, 3.4, 3), CHITIN, "round", bias=.2, line=False, shadow=False); g.dots([(22, 26), (25, 26)], "#ff5c4c")
    for pts in ([(14, 20), (24, 24), (35, 19)], [(12, 31), (22, 35), (36, 30)], [(20, 11), (17, 26), (20, 42)], [(30, 12), (33, 28), (29, 42)], [(15, 38), (25, 40), (33, 37)]):
        g.stroke(pts, "#ffffff", 235)
    g.part(g.limb([(24, 9 - q), (23, 4), (25, 0)], [3, 2, 1.4]), CLOTH, "round")
    return g.image()


def web_spoke():
    """Where two strands of her web cross: a knot with beads of venom."""
    g = fig(); webbing(g, 24, 24, 22, 8, 12)
    g.part(g.ell(24, 24, 7), CLOTH, "round", bias=.3)
    for pts in ([(18, 21), (24, 24), (30, 28)], [(19, 28), (25, 23), (29, 19)]):
        g.stroke(pts, "#9a9088", smooth=False)
    for a, r in ((20, 15), (110, 14), (200, 16), (290, 13), (65, 20), (245, 20)):
        P = along(24, 24, a); g.part(g.ell(*P(r, 0), 2.2), VENOM, "round", bias=.6)
    return g.image()


LOOKS.put("Black Den Spider", W(widow), tall=1.2)
LOOKS.put("Black Spotted Den Spider", W(spotted_widow), tall=1.25)
LOOKS.put("Brown Den Spider", W(recluse), tall=1.4)
LOOKS.put("Red Spotted Den Spider", W(thorn_spider), tall=1.25)
LOOKS.put("Red Spider", W(red_spider), tall=1.8)
LOOKS.put("Green Den Spider Hatchling", W(hatchling), tall=1.2)
LOOKS.put("Spider Egg Sac", W(egg_sac), tall=1.45, restless=True)
LOOKS.put(["Arachna Web Spoke %d" % _k for _k in range(1, 10)], S(web_spoke), tall=.8)

# ---- the Snake Pit: Stheno's

PYTHON = ramp("#1c1204", "#54400c", "#8c7020", "#bca444", "#e4d484", "#fffad0")
ALBINO = ramp("#4c3408", "#a88020", "#e4c048", "#fcec8c", "#fffcd4", "#ffffff")
GRASS = ramp("#0c1c04", "#2c5008", "#5c8c10", "#94c824", "#d0f45c", "#fcffc0")


def python(p, mat, marks, eye):
    g = fig(); serpent(g, p, mat, BELLY, 1.0, eye, marks=marks, mark="diamond", coils=3)
    return g.image()


WOOD_ = ramp("#0c0604", "#281408", "#482810", "#6c421e", "#986434", "#c89458")


def brown_python(p):
    return python(p, PYTHON, WOOD_, "#ff8c28")


def fire_python(p):
    g = fig()
    for x, h in ((12, 12), (24, 16), (34, 11)):
        flame(g, x, 34, h, 9, p + x, FIRE, 2, -.4)
    serpent(g, p, RED, FIRE, 1.0, "#ffffff", marks=FIRE, mark="band", coils=3)
    return g.image()


def yellow_python(p):
    return python(p, ALBINO, ORANGE, "#e83c50")


def pit_snake(p):
    g = fig(); serpent(g, p, GRASS, BELLY, .94, "#ff5c3c", marks=LEAF, mark="spot", rattle=True)
    return g.image()


def pit_viper(p):
    g = fig(); serpent(g, p, PLUM, PINK, .94, "#fcd040", marks=VIOLET, mark="diamond", horns=BONE)
    return g.image()


def greater_snake(p):
    """The old one the others make way for: a cobra with Stheno's own eye on its hood."""
    g = fig(); serpent(g, p, SCALE, BELLY, 1.08, "#ffd84c", hood=LEAF, marks=GOLD, mark="band", x=21)
    return g.image()


def greater_viper(p):
    g = fig(); serpent(g, p, ROYAL, PINK, 1.08, "#ff94dc", marks=PINK, mark="diamond", horns=BONE, crest=PLUM, x=21)
    return g.image()


def swarm(p):
    """Hair, cut off. It didn't mind."""
    g = fig(); floor(g, 24, 16)
    for i, (x, y, h, m) in enumerate(((10, 41, 17, SCALE), (37, 41, 19, LEAF), (18, 43, 25, LEAF), (31, 43, 26, SCALE), (24, 44, 18, SCALE))):
        s = math.sin(p * 2.1 + i * 1.9) * 2.6 + (p == 3) * (x - 22) * .2
        hx, hy = x + s, y - h
        g.part(g.limb([(24 + (x - 24) * .5, 44), (x - 3 + s * .4, y - h * .3), (x + 3 - s * .3, y - h * .66), (hx, hy)], [5, 4.6, 4, 3.6]), m, "round", bias=.1 * (i % 3))
        g.part(g.poly([(hx - 3.4, hy + 1), (hx - 2, hy - 3), (hx + 2, hy - 3), (hx + 6, hy), (hx + 5, hy + 2), (hx, hy + 2.6)], smooth=True), m, "round", bias=.5)
        g.dots([(hx + 1, hy - 1), (hx + 2, hy - 1)], "#ff4c3c")
        g.stroke([(hx + 6, hy + 1), (hx + 8, hy + 2)], "#e83c50", smooth=False)
    g.part(g.poly([(9, 45.4), (13, 39), (24, 36), (35, 39), (39, 45.4)], smooth=True), SCALE, "round", bias=.1)
    for x in (15, 21, 27, 33):
        g.crease([(x - 3, 43), (x, 40), (x + 3, 43)], -1)
    return g.image()


def naga(p, scale=CRIMSON, skin=TAN, armour=GOLD):
    """The Pit's guard: a man to the waist, in a cobra's helm."""
    g = fig(p == 3); s = (0, 1.4, -1.4, 0)[p]
    floor(g, 22, 15)
    g.part(g.limb([(30, 42), (39 + s, 42), (43 + s, 36), (40, 32)], [6, 5, 3.4, 1]), scale, "round", bias=-.2)
    g.part(g.ell(21, 40.4, 14, 5), scale, "round", bias=.1); g.part(g.ell(22, 35, 9.4, 5), scale, "round", bias=.3)
    for x in (10, 15, 21, 27, 32):
        g.crease([(x - 2, 40), (x, 43), (x + 2, 40)], -1)
    b = Man(g, 0 if p < 3 else 3, 21, 1.02); b.t = 0
    g.part(g.limb([(22, 36), (21 + b.lean * .4, 29)], [12, 10], smooth=False), scale, "round", bias=.2)
    b.arm(-1, skin, b.at(-1, -4, 8), skin); hx, hy = b.at(-1, -4, 8)
    g.part(g.ell(hx, hy + 1, 7, 8), armour, "round", bias=-.1); g.part(g.ell(hx, hy + 1, 3, 3.6), scale, "round", bias=.4)
    b.torso(skin, 8, 5.4); g.part(g.poly([(b.cx - 7 + b.lean, b.sy - 3), (b.cx + 7 + b.lean, b.sy - 3), (b.cx + 5 + b.lean, b.sy + 5), (b.cx + b.lean, b.sy + 8), (b.cx - 5 + b.lean, b.sy + 5)]), armour, "bevel", bevel=1.8, bias=.2)
    g.part(g.ell(b.cx + b.lean, b.sy + 2, 2), scale, "round", bias=.8)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 10, y + 4), (x - 11, y - 5), (x - 5, y - 11), (x + 5, y - 11), (x + 11, y - 5), (x + 10, y + 4), (x + 5, y + 8), (x - 5, y + 8)], smooth=True), scale, "round", bias=-.1)
    for d in (-1, 1):
        g.crease([(x + d * 7, y - 5), (x + d * 9, y), (x + d * 7, y + 5)], 1)
    b.head(skin, 5.6, 5.8); g.dots([(x, y - 1), (x + 1, y - 1), (x + 4, y - 1)], "#ffd84c"); g.stroke([(x, y + 3), (x + 4, y + 3)], INK, smooth=False)
    g.part(g.poly([(x - 6, y - 2), (x - 5, y - 8), (x, y - 11), (x + 6, y - 8), (x + 7, y - 3), (x + 1, y - 5)]), armour, "bevel", bevel=1.6, bias=.3)
    g.part(g.limb([(x + 1, y - 9), (x + 1, y - 14), (x + 5, y - 14)], [2.6, 2.4, 1.6]), armour, "round", bias=.5); g.px(x + 5, y - 15, "#ff3c3c")

    def spear(x, y, deg, up=22, dn=14):
        P = along(x, y, deg); g.part(g.limb([P(-dn, 0), P(up, 0)], 2.2, smooth=False), WOOD, "round")
        g.part(g.poly([P(up - 2, -1), P(up + 2, -4), P(up + 11, 0), P(up + 2, 4), P(up - 2, 1)]), STEEL, "bevel", bevel=1.6, bias=.5); g.part(g.ell(*P(up - 2, 0), 2), VENOM, "round", bias=.5)
    if p == 3:
        spear(45, 22, 90, 30, 18); b.arm(1, skin, (45, 22), skin)
    else:
        h = b.at(1, 6, 7); spear(h[0], h[1], 4); b.arm(1, skin, h, skin)
    return g.image()


def handmaid(p):
    """A lesser gorgon: Stheno's train-bearer."""
    g = fig(p == 3); s = (0, 1.4, -1.4, 0)[p]
    floor(g, 23, 14)
    g.part(g.limb([(29, 42), (38 + s, 42.6), (42 + s, 38), (39, 34)], [6, 5, 3.4, 1]), SCALE, "round", bias=-.2)
    g.part(g.ell(22, 41, 13, 4.6), SCALE, "round", bias=.1); g.part(g.limb([(24, 40), (19 + s * .4, 34), (22, 28)], [12, 10, 9]), SCALE, "round", bias=.2)
    g.part(g.limb([(25, 40), (21 + s * .4, 34), (24, 29)], [4.6, 4, 4]), BELLY, "round", line=False, shadow=False)
    b = Man(g, 0 if p < 3 else 3, 22, .9, 2); b.t = 0
    b.arm(-1, JADE, b.at(-1, -5, 6 - 8 * (p == 3)), JADE, 4.6, elbow=b.at(-1, -5, 8)); hx, hy = b.at(-1, -5, 6 - 8 * (p == 3)); g.halo(hx - 1, hy - 3, 5, "#94e428", 130); g.part(g.ell(hx - 1, hy - 4, 3), VENOM, "round", bias=.7)
    b.torso(JADE, 7, 4.6); g.part(g.poly([(b.cx - 6 + b.lean, b.sy), (b.cx + 6 + b.lean, b.sy), (b.cx + 5, b.sy + 5), (b.cx - 5, b.sy + 5)]), PLUM, "bevel", bevel=1.6, bias=.3)
    b.belt(GOLD, None, 30, 5.6)
    x, y = b.hx, b.hy
    for i, a in enumerate((-96, -62, -30, 0, 32, 64, 96)):
        P = along(x, y - 2, a + math.sin(p * 2 + i) * 9); g.part(g.limb([P(4, 0), P(8, 2.4 * (-1) ** i), P(12, 0)], [3.4, 3, 2.4]), SCALE, "round", bias=.2 * (i % 2)); g.dots([P(12.6, 0)], "#ff4c3c")
    b.head(JADE, 6, 6); g.dots([(x - 1, y - 1), (x, y - 1), (x, y), (x + 4, y - 1), (x + 5, y - 1), (x + 4, y)], "#ffd84c")
    if p == 3:
        mouth(g, x + 2, y + 3.4, 7, 4, 3)
    else:
        g.stroke([(x, y + 3), (x + 2, y + 4), (x + 5, y + 3)], "#3c0c28", smooth=False)
    if p == 3:
        b.arm(1, JADE, (42, 20), JADE, 4.8)
        for i, y2 in enumerate((13, 21, 29)):
            q = 62 + (i == 1) * 8
            g.part(g.limb([(46, 20 + (y2 - 20) * .3), ((46 + q) / 2, y2 - 3), (q, y2)], [1.4, 2.4, 3.4]), VENOM, "round", bias=.2); g.part(g.poly([(q - 1, y2 - 3), (q + 5, y2 - 2), (q + 9, y2 + 1), (q, y2 + 3)], smooth=True), VENOM, "round", bias=.6); g.px(q + 4, y2 - 1, INK)
    else:
        b.arm(1, JADE, b.at(1, 5, 5), JADE, 4.8, elbow=b.at(1, 4, 8))
    return g.image()


def button(down=False):
    """A pressure plate with a coiled snake cut in it."""
    g = fig()
    g.part(g.poly([(3, 3), (45, 3), (45, 45), (3, 45)]), JADE, "bevel", bevel=3, bias=-.5)
    q = 2 if down else 0
    g.part(g.poly([(9 + q, 9 + q), (39 - q, 9 + q), (39 - q, 39 - q), (9 + q, 39 - q)]), BRONZE, "bevel", bevel=2.6, bias=-.8 if down else .2)
    pts = [(24 + math.cos(i * .62) * (1.4 + i * .66), 24 + math.sin(i * .62) * (1.4 + i * .66)) for i in range(16)]
    c = "#94e428" if down else "#56300f"
    if down:
        g.halo(24, 24, 15, "#94e428", 110)
    g.stroke(pts, c); g.stroke([(x + 1, y) for x, y in pts], c)
    g.part(g.ell(pts[-1][0], pts[-1][1], 2.6, 2), VENOM if down else BRONZE, "round", bias=.6)
    return g.image()


for _n, _f, _t in (("Brown Python", brown_python, 1.3), ("Fire Python", fire_python, 1.3), ("Yellow Python", yellow_python, 1.3), ("Pit Snake", pit_snake, 1.45),
                   ("Pit Viper", pit_viper, 1.45), ("Greater Pit Snake", greater_snake, 1.6), ("Greater Pit Viper", greater_viper, 1.6), ("Stheno Swarm", swarm, 1.2)):
    LOOKS.put(_n, W(_f), tall=_t)
LOOKS.put(["Snakepit Guard", "Snakepit Guard Spawner"], W(naga), old=16)
LOOKS.put("Stheno Pet", W(handmaid), old=16, tall=1.05)
LOOKS.put("Snakepit Button", S(button), {1: S(button, down=True)}, tall=1)

# ---- the Jungle: Mixcoatl's people, his beasts and his stones

PAINT = ramp("#2c0c04", "#84300c", "#d06018", "#fc9c34", "#ffd484", "#ffffff")
VINE = ramp("#04120a", "#0e3018", "#1c5426", "#387c34", "#74b050", "#d0f090")
MSTONE = ramp("#0a100e", "#28342c", "#4a5a4c", "#748670", "#a8b89c", "#e4f0d4")


def plumes(g, x, y, mats, r=11.0, spread=66, n=5):
    for i in range(n):
        a = -spread + 2 * spread * i / (n - 1)
        P = along(x, y, a); m = mats[i % len(mats)]
        g.part(g.poly([P(1, -1.4), P(r * .6, -2.6), P(r, 0), P(r * .6, 2.6), P(1, 1.4)], smooth=True), m, "bevel", bevel=1.2, bias=.2 + .2 * (i % 2)); g.crease([P(2, 0), P(r * .8, 0)], -1, smooth=False)


def tribal(p, mask, plume, paint, tool, k=1.0, low=0.0):
    """One of the masked people: a grass skirt, war paint, a carved face twice the size of the one under it."""
    g = fig(p == 3); b = Man(g, p, 22, k, 3 + low)
    b.legs(BRONZESKIN, BRONZESKIN, 5.4)
    for d in (-1, 1):
        x = b.cx + d * 4.4 * k + (b.s if d < 0 else -b.s * .8); g.part(g.poly([(x - 3, 39), (x + 3, 39), (x + 3, 41), (x - 3, 41)]), plume[0], "bevel", bevel=.9)
    b.arm(-1, BRONZESKIN, b.at(-1, -4, 9), BRONZESKIN, 4.8)
    b.torso(BRONZESKIN, 7.4, 5.4)
    c = b.cx + b.lean
    for q in (4, 7):
        g.stroke([(c - 5, b.sy + q), (c, b.sy + q + 2), (c + 5, b.sy + q)], paint, smooth=False)
    for i in range(6):
        x = b.cx - 7 + i * 2.8; g.part(g.poly([(x - 1.6, 30), (x + 1.8, 30), (x + 2 + b.s * .5, 39 - (i % 2) * 2), (x - 1.4 + b.s * .5, 38)]), LEAF if i % 2 else VINE, "bevel", bevel=1)
    b.belt(BONE, None, 30, 7)
    x, y = b.hx, b.hy
    plumes(g, x, y - 5, plume, 12, 70, 5 if low or k < 1 else 7)
    mask(g, x, y, p == 3)
    tool(g, b, p)
    return g.image()


def mask_shaman_(g, x, y, open_):
    g.part(g.poly([(x - 9, y - 6), (x, y - 10), (x + 10, y - 6), (x + 9, y + 5), (x + 1, y + 12), (x - 7, y + 5)]), CRIMSON, "bevel", bevel=2.6, bias=.3)
    g.part(g.poly([(x - 2, y - 9), (x + 3, y - 9), (x + 3, y + 3), (x - 2, y + 3)]), BONE, "bevel", bevel=1.4, bias=.1)
    for d in (-1, 1):
        g.part(g.ell(x + .5 + d * 5, y - 2, 2.8, 2.4), DARK, "flat"); g.dots([(x + d * 5, y - 2), (x + 1 + d * 5, y - 2)], "#7cf07c"); g.stroke([(x + .5 + d * 5, y + 2), (x + .5 + d * 4.4, y + 5)], "#ffd4bc", smooth=False)
    g.part(g.ell(x + .5, y + 7, 3, 1.6 + open_ * 1.4), DARK, "flat")


def mask_warrior_(g, x, y, open_):
    g.part(g.poly([(x - 9, y - 8), (x + 10, y - 8), (x + 11, y + 2), (x + 7, y + 10), (x - 6, y + 10), (x - 10, y + 2)]), PAINT, "bevel", bevel=2.6, bias=.3)
    g.part(g.poly([(x - 9, y - 8), (x + 10, y - 8), (x + 10, y - 5), (x + .5, y - 2), (x - 9, y - 5)]), TEAL, "bevel", bevel=1.2, bias=.3)
    for d in (-1, 1):
        g.part(g.poly([(x + .5 + d * 2, y - 1), (x + .5 + d * 8, y - 3), (x + .5 + d * 7, y + 1.4), (x + .5 + d * 3, y + 2)]), DARK, "flat"); g.dots([(x + d * 5, y - 1), (x + 1 + d * 5, y - 1)], "#ff3c3c")
        spike(g, x + .5 + d * 7, y + 8, 180 - d * 30, 6, 3, BONE, .4, d * 2)
    mouth(g, x + .5, y + 6, 11, 4 + open_ * 2, 4)


def mask_hunter_(g, x, y, open_):
    g.part(g.poly([(x - 8, y - 9), (x + 2, y - 11), (x + 9, y - 6), (x + 14, y + 1), (x + 15, y + 5), (x + 9, y + 6), (x + 5, y + 11), (x - 5, y + 9), (x - 9, y)]), YELLOW, "bevel", bevel=2.6, bias=.1)
    for q in ((-5, -6), (-6, 0), (-3, 5), (0, -8), (3, 8), (-2, -2)):
        g.part(g.ell(x + q[0], y + q[1], 1.5), DARK, "flat", bias=.6, line=False, shadow=False)
    g.part(g.poly([(x + 1, y - 4), (x + 8, y - 2), (x + 6, y + 1), (x + 1, y)]), DARK, "flat"); g.dots([(x + 3, y - 2), (x + 4, y - 2)], "#7cf07c"); g.dots([(x + 14, y + 1), (x + 13, y + 1)], INK)
    for q in (6, 9, 12):
        g.part(g.poly([(x + q - 1, y + 4), (x + q + 1.4, y + 4), (x + q, y + 8)]), BONE, "flat", bias=1.2, shadow=False)


def shaman_tool(g, b, p):
    def staff_(x, y, deg):
        e = staff(g, x, y, deg, 22, 14, 2.4); g.halo(*e, 9, "#7cf07c", 130); g.part(g.ell(e[0], e[1] - 1, 5, 4.6), BONE, "round", bias=.4); g.dots([(e[0] - 2, e[1] - 1), (e[0] + 1, e[1] - 1)], "#54a842"); g.dots([(e[0] - 2, e[1] + 2), (e[0], e[1] + 2), (e[0] + 2, e[1] + 2)], INK)
        for d in (-1, 1):
            spike(g, e[0] + d * 4, e[1] - 2, d * 46, 7, 2.6, BONE, .2, -d * 2)
    if p == 3:
        staff_(46, 26, 74); b.arm(1, BRONZESKIN, (46, 26), BRONZESKIN, 4.8)
        for x, y, h in ((78, 26, 13), (88, 32, 9), (84, 18, 8)):
            flame(g, x, y, h, 7, x, LEAF, 2, .5, 3)
    else:
        h = b.at(1, 6, 8); staff_(h[0], h[1], 8); b.arm(1, BRONZESKIN, h, BRONZESKIN, 4.8)


def warrior_tool(g, b, p):
    def macana(x, y, deg):       # a club edged with obsidian
        P = along(x, y, deg); g.part(g.poly([P(-5, -1.4), P(5, -1.6), P(8, -4), P(24, -4), P(26, 0), P(24, 4), P(8, 4), P(5, 1.6), P(-5, 1.4)]), WOOD, "bevel", bevel=1.8)
        for q in (10, 14.6, 19.2):
            for d in (-1, 1):
                g.part(g.poly([P(q, d * 3.4), P(q + 3.6, d * 3.4), P(q + 1.8, d * 7)]), VIOLET, "bevel", bevel=1, bias=-.4)
    if p == 3:
        swipe(g, 52, 26, 28, PAINT, -64, 34, 7, .4); macana(47, 24, 82); b.arm(1, BRONZESKIN, (47, 24), BRONZESKIN, 5.4)
    else:
        h = b.at(1, 6, 9); macana(h[0], h[1], 14); b.arm(1, BRONZESKIN, h, BRONZESKIN, 5.4)


def hunter_tool(g, b, p):
    if p == 3:
        g.part(g.limb([(38, 23), (66, 21)], 3, smooth=False), WOOD, "round"); b.arm(1, BRONZESKIN, (44, 24), BRONZESKIN, 4.8)
        for q in (42, 50, 58):
            g.dots([(q, 21), (q, 22), (q, 23)], "#dc3c34")
        g.part(g.limb([(72, 21), (84, 20)], 1.4, smooth=False), BONE, "round"); g.part(g.poly([(84, 17), (91, 20), (84, 23)]), VENOM, "bevel", bevel=1, bias=.5); g.part(g.poly([(68, 17), (74, 20), (68, 24)]), RED, "bevel", bevel=1)
    else:
        h = b.at(1, 6, 8); g.part(g.limb([along(*h, 26)(-14, 0), along(*h, 26)(18, 0)], 3, smooth=False), WOOD, "round")
        for q in (-9, 0, 9):
            g.dots([along(*h, 26)(q, 0), along(*h, 26)(q, 1)], "#dc3c34")
        b.arm(1, BRONZESKIN, h, BRONZESKIN, 4.8)


def mask_shaman(p):
    return tribal(p, mask_shaman_, (LEAF, VIOLET, TEAL), "#7cf07c", shaman_tool)


def mask_warrior(p):
    return tribal(p, mask_warrior_, (RED, TEAL, YELLOW), "#e4dabe", warrior_tool, 1.12)


def mask_hunter(p):
    return tribal(p, mask_hunter_, (YELLOW, LEAF), "#dc3c34", hunter_tool, .94, 2)


def coil_snake(p):
    """A constrictor that has been here longer than the temple."""
    g = fig(); serpent(g, p, PAINT, SAND, 1.04, "#7cf07c", marks=DARK, mark="diamond", coils=3, x=22)
    return g.image()


def temple_snake(p):
    """A feathered serpent in the god's own colours."""
    g = fig(); hx, hy = serpent(g, p, TEAL, SAND, .98, "#ff5c3c", marks=GOLD, mark="band", crest=RED, x=21)
    plumes(g, hx - 4, hy - 4, (RED, YELLOW, LEAF), 10, 52, 5)
    g.part(g.poly([(hx - 6, hy - 1), (hx - 5, hy - 6), (hx + 2, hy - 6), (hx + 4, hy - 4), (hx - 2, hy - 3)]), GOLD, "bevel", bevel=1.2, bias=.3); g.part(g.ell(hx - 1, hy - 5, 1.6), TEAL, "round", bias=.8)
    return g.image()


def snake_egg(p):
    """An egg as big as a man, warm, and not for long."""
    g, q = fig(), (0, .8, -.6, 1.6)[p]
    floor(g, 24, 15)
    for x, a in ((9, -52), (14, -30), (34, 30), (40, 52)):
        P = along(x, 45, a); g.part(g.poly([P(0, -3), P(9, -2), P(13, 0), P(8, 2), P(0, 3)]), VINE, "bevel", bevel=1.4, bias=-.2)
    g.part(g.poly([(11 - q, 34), (14 - q, 18), (24, 6 - q), (34 + q, 18), (37 + q, 34), (32, 43), (24, 45.4), (16, 43)], smooth=True), PAINT, "round", bias=.1, gain=1.1)
    for x, y, r in ((18, 20, 2.6), (29, 15, 2), (32, 27, 3), (16, 32, 3), (25, 35, 2.4), (22, 13, 1.6)):
        g.part(g.ell(x, y, r, r * 1.1), CRIMSON, "round", bias=.2, line=False, shadow=False)
    cr = [(13, 25), (18, 23), (21, 27), (26, 22), (30, 25), (35, 22)]
    if p == 3:
        g.part(g.poly([(14, 25), (21, 27), (26, 22), (34, 24), (31, 32), (25, 30), (18, 32)]), DARK, "flat"); eyes(g, 20, 28, "#7cf07c", 5)
    g.stroke(cr, INK, smooth=False); g.stroke([(x, y + 1) for x, y in cr], "#ffd484", 210, smooth=False)
    return g.image()


def leaves(g, x, y, n=5, r=7.0, mat=VINE, a0=-70, a1=70):
    for i in range(n):
        P = along(x, y, a0 + (a1 - a0) * i / max(1, n - 1)); g.part(g.poly([P(0, -1), P(r * .5, -2.2), P(r, 0), P(r * .5, 2.2), P(0, 1)], smooth=True), mat, "bevel", bevel=1.2, bias=.2 * (i % 2)); g.crease([P(1, 0), P(r * .8, 0)], 1, smooth=False)


def totem(p, god=False):
    """Three faces one on another; the top one watches."""
    g, t = fig(), (0, 0, 0, -1)[p]
    hot = "#ff5c3c" if not god else "#7cf07c"
    floor(g, 24, 14)
    g.part(g.poly([(9, 45.4), (11, 41), (37, 41), (39, 45.4)]), MSTONE, "bevel", bevel=1.6, bias=-.3)
    for i, (y, w) in enumerate(((35, 11), (23, 12), (11 + t, 13))):
        g.part(g.poly([(24 - w, y - 5), (24 - w + 2, y - 7), (24 + w - 2, y - 7), (24 + w, y - 5), (24 + w, y + 5), (24 + w - 2, y + 6.4), (24 - w + 2, y + 6.4), (24 - w, y + 5)]), MSTONE, "bevel", bevel=2.6, bias=.1 * i)
        lit_ = p == 3 or (p + i) % 3 == 0 or i == 2
        for d in (-1, 1):
            g.part(g.poly([(24 + d * 2.4, y - 3), (24 + d * 8.4, y - 4), (24 + d * 8, y - .4), (24 + d * 3, y)]), DARK, "flat")
            if lit_:
                g.dots([(24 + d * 5 - 1, y - 2), (24 + d * 5, y - 2)], hot)
            if i == 1:
                g.part(g.poly([(24 + d * w, y - 3), (24 + d * (w + 6), y - 5), (24 + d * (w + 5), y + 3), (24 + d * w, y + 3)]), MSTONE, "bevel", bevel=1.6, bias=-.1 * (d < 0))
        g.part(g.poly([(23, y - 3), (25.4, y - 3), (26.4, y + 1.4), (22, y + 1.4)]), MSTONE, "bevel", bevel=1, bias=.6)
        g.part(g.poly([(17, y + 2.4), (31, y + 2.4), (30, y + 5), (18, y + 5)]), DARK, "flat")
        for q in (19, 22.6, 26.2, 29):
            g.dots([(q, y + 3), (q, y + 4)], "#e4f0d4")
    if god:
        plumes(g, 24, 5 + t, (GOLD, JADE, GOLD), 9, 64, 7); g.part(g.poly([(12, 5 + t), (36, 5 + t), (35, 8 + t), (13, 8 + t)]), GOLD, "bevel", bevel=1.2, bias=.2)
        g.part(g.ell(24, 6 + t, 2.6), JADE, "round", bias=.8)
    else:
        for d in (-1, 1):
            spike(g, 24 + d * 9, 5 + t, d * 24, 7, 4, MSTONE, .3)
    for x, y in ((13, 5), (36, 17), (11, 29), (34, 41)):
        leaves(g, x, y, 3, 5.4, VINE, 120, 220)
    g.part(g.limb([(36, 6), (38, 16), (34, 24), (37, 34)], [1.8, 1.8, 1.6, 1]), VINE, "round")
    if p == 3:
        g.halo(24, 11, 14, hot, 110)
    return g.image()


def jungle_totem(p):
    return totem(p)


def boss_totem(p):
    return totem(p, True)


def totem_spirit(p):
    """The face that left the stone."""
    g, t = fig(), (0, -1.6, 1.2, 0)[p]
    for i, x in enumerate((14, 20, 27, 33)):
        s = math.sin(p * 2 + i * 1.6) * 2
        g.part(g.limb([(x, 28 + t), (x + s, 36 + t), (x - s, 44 - (i % 2) * 3)], [6, 4, .8]), SPECTRE, "round", bias=-.3)
    plumes(g, 24, 12 + t, (SPECTRE, JADE), 12, 66, 7)
    g.part(g.poly([(10, 11 + t), (24, 7 + t), (38, 11 + t), (39, 22 + t), (33, 33 + t), (24, 37 + t), (15, 33 + t), (9, 22 + t)]), GHOST, "bevel", bevel=4, bias=.1)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 3, 18 + t), (24 + d * 12, 15 + t), (24 + d * 11, 22 + t), (24 + d * 4, 23 + t)]), DARK, "flat"); lit(g, 24 + d * 7 - 1, 18 + t, "#ff5c4c", 2, 2)
        g.stroke([(24 + d * 12, 25 + t), (24 + d * 8, 28 + t)], "#1ca084", smooth=False); g.stroke([(24 + d * 12, 27 + t), (24 + d * 8, 30 + t)], "#1ca084", smooth=False)
    g.part(g.poly([(22, 17 + t), (26, 17 + t), (27.4, 25 + t), (20.6, 25 + t)]), GHOST, "bevel", bevel=1.2, bias=.7)
    mouth(g, 24, 30 + t, 12, 4.6 + (p == 3) * 4, 4)
    return g.image()


BASIL = ramp("#0c0424", "#2c1058", "#54208c", "#8c3cbc", "#d078e8", "#ffd8ff")


def basilisk(p):
    """A cock's crown, a lizard's body, and don't meet its eye."""
    g = fig(p == 3)

    def tail(g, x, y, s):
        g.part(g.limb([(x + 3, y + 3), (x - 5, y + 1), (x - 7, y - 9), (x - 2 + s, y - 14)], [8, 6, 4, 1.4]), BASIL, "round", bias=-.1)
        for q in ((-7, -2, -70), (-9, -7, -80), (-6, -12, -40)):
            spike(g, x + q[0], y + q[1], q[2], 4, 2.4, ORANGE, .2)
    x, y = beast(g, p, BASIL, PINK, 1, 2, 24, 25, 6.4, tail=tail, claws=BONE)
    for q in (13, 18, 23, 28):
        spike(g, q, 25, -14, 6, 4, ORANGE, .1)
    g.part(g.limb([(x - 5, y + 8), (x - 3, y), (x + 1, y - 5)], [11, 9, 8]), BASIL, "round", bias=.2)
    hx, hy = x + 3, y - 7
    for i, a in enumerate((-40, -14, 10, 34)):
        spike(g, hx - 1 + i, hy - 4, a, 8, 4, RED, .3)
    j = 4 if p == 3 else 0
    g.part(g.poly([(hx, hy + 1), (hx + 9, hy + 2 + j), (hx + 3, hy + 6 + j)]), YELLOW, "bevel", bevel=1.2, bias=-.2)
    g.part(g.ell(hx, hy, 6.4, 5.8), BASIL, "round", bias=.5)
    g.part(g.poly([(hx + 3, hy - 4), (hx + 10, hy - 1), (hx + 11, hy + 4), (hx + 8, hy + 2), (hx + 3, hy + 2)]), YELLOW, "round", bias=.3)
    g.part(g.ell(hx + 1, hy - 1, 2.8), DARK, "flat"); g.halo(hx + 1, hy - 1, 4, "#d4ff74", 150); g.dots([(hx, hy - 2), (hx + 1, hy - 2), (hx, hy - 1), (hx + 1, hy - 1), (hx, hy), (hx + 1, hy)], "#d4ff74"); g.dots([(hx + 1, hy - 2), (hx + 1, hy - 1), (hx + 1, hy)], INK)
    g.part(g.limb([(hx + 1, hy + 5), (hx + 2, hy + 9)], [3, 4]), RED, "round", bias=.2)
    if p == 3:
        for r, a in ((13, 230), (20, 190), (27, 150)):
            g.part(g.ring(hx + 10, hy - 1, r, 2.4, a0=-34, a1=34), VENOM, "round", bias=.5)
    return g.image()


def basilisk_baby(p):
    """Its stare only gives you a headache, so far."""
    g, s, t = fig(), (0, 1.4, -1.4, 0)[p], (0, -1, 0, -3)[p]
    floor(g, 23, 11)
    g.part(g.limb([(15, 38), (6, 38), (4, 31), (8, 27 + s)], [7, 5, 3.4, 1]), BASIL, "round", bias=-.1)
    for d in (-1, 1):
        x = 22 + d * 6 + s * d; g.part(g.limb([(22 + d * 5, 37 + t), (x, 42)], [6, 4.6]), BASIL, "round", bias=-.3 * (d < 0)); g.part(g.poly([(x - 3, 41.6), (x + 2, 41.6), (x + 5, 45.6), (x - 3, 45.6)]), YELLOW, "bevel", bevel=1.2)
    g.part(g.ell(21, 34 + t, 11, 8), BASIL, "round"); g.part(g.ell(24, 37 + t, 7, 4.4), PINK, "round", bias=.2, line=False)
    x, y = 28, 21 + t
    for a in (-30, 0, 30):
        spike(g, x - 1 + a * .06, y - 8, a, 8, 5, RED, .3)
    g.part(g.ell(x, y, 11, 10), BASIL, "round", bias=.4)
    for d, r in ((-4.6, 3.6), (4.4, 3.8)):
        g.part(g.ell(x + d, y - 1, r, r + .4), VENOM, "round", bias=.8); g.dots([(x + d, y - 2), (x + d, y - 1), (x + d, y), (x + d, y + 1)], INK); g.px(x + d - 1, y - 2, "#ffffff")
    g.part(g.poly([(x - 1, y + 2), (x + 5, y + 2), (x + 3, y + 6 + (p == 3) * 3)]), YELLOW, "bevel", bevel=1.2, bias=.4)
    return g.image()


def jungle_fire(p):
    """A cooking fire. Best not to ask."""
    g = fig(); floor(g, 24, 15)
    flame(g, 24, 41, 34 + (p == 3) * 3, 27, p * 1.7, FIRE, 5, -.1)
    for a, b in (((8, 44), (38, 38)), ((40, 44), (10, 38)), ((14, 45), (34, 42))):
        g.part(g.limb([a, b], [5, 4.4], smooth=False), WOOD, "round", bias=-.2); g.part(g.ell(a[0], a[1] - .4, 2.4), SAND, "round", bias=.2)
    for x in (7, 15, 24, 33, 41):
        g.part(g.ell(x, 45, 3.6, 2.4), MSTONE, "round", bias=.1)
    return g.image()


def plant(k):
    """Leaves over leaves: something in the third one has eyes."""
    g = fig(); floor(g, 24, 17)
    for i in range(9):
        a = -86 + i * 21.5; r = 25 + 6 * math.sin(i * 2.3 + k * 2)
        P = along(24 + (i - 4) * 1.6, 45, a); bend = (i - 4) * (1.2 + k * .4)
        g.part(g.poly([P(0, -2), P(r * .4, -4.6), P(r * .8, -3 + bend * .6), P(r, bend), P(r * .7, 3 + bend * .6), P(r * .36, 4), P(0, 2)], smooth=True), (VINE, LEAF, VINE)[(i + k) % 3], "bevel", bevel=2.4, bias=-.3 + .3 * (i % 2))
        g.crease([P(4, 0), P(r * .5, bend * .2), P(r * .9, bend * .9)], 1)
    if k == 1:
        for x, y in ((13, 24), (24, 15), (35, 25)):
            for a in range(0, 360, 72):
                Q = along(x, y, a); g.part(g.ell(*Q(3, 0), 2.6, 2), PINK, "round", bias=.3)
            g.part(g.ell(x, y, 2), YELLOW, "round", bias=.6)
    if k == 2:
        g.part(g.ell(24, 33, 8, 5.4), DARK, "flat"); eyes(g, 20, 32, "#fcd040", 6)
    leaves(g, 24, 46, 7, 13, VINE, -80, 80)
    return g.image()


LOOKS.put("Mask Shaman", W(mask_shaman)); LOOKS.put("Mask Warrior", W(mask_warrior)); LOOKS.put("Mask Hunter", W(mask_hunter))
LOOKS.put("Great Coil Snake", W(coil_snake), old=16, tall=1.1)
LOOKS.put("Great Temple Snake", W(temple_snake), tall=1.5)
LOOKS.put("Great Snake Egg", W(snake_egg), tall=1.4, restless=True)
LOOKS.put("Jungle Totem", W(jungle_totem), old=16, tall=1.05); LOOKS.put("Boss Totem", W(boss_totem), old=16, tall=1.15)
LOOKS.put("Totem Spirit", W(totem_spirit), tall=1.7, restless=True)
LOOKS.put("Basilisk", W(basilisk), old=16, tall=1.2); LOOKS.put("Basilisk Baby", W(basilisk_baby), tall=1.0)
LOOKS.put("Jungle Fire", W(jungle_fire), old=16, tall=.9, restless=True)
LOOKS.put("Jungle Plant Solid", ("random", (S(plant, k=0), S(plant, k=1), S(plant, k=2)), ()), tall=1.3)
