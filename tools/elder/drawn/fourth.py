"""The Void Entity and all it wears, the Cemetery's three, and Esben."""
import math

import numpy as np
from PIL import Image

from .kit import *  # noqa: F401,F403
from .kit import along, Man
from . import dragons, third
from .third import flat, slit

VOID = ramp("#04021a", "#0e0838", "#1e1262", "#362094", "#5c3ccc", "#a08cff")
CORE = ramp("#30001c", "#7c0848", "#d01474", "#ff3c9c", "#ff9cd0", "#ffffff")
BRIDE = ramp("#2c3450", "#7480a4", "#b4bcd8", "#e4e8f8", "#ffffff", "#ffffff")
BLOND = ramp("#3c1c04", "#94580c", "#dc9c20", "#fcd050", "#fff0a4", "#ffffff")
PALEFACE = ramp("#3c4464", "#8c94b4", "#ccd0e4", "#f4f0f8", "#ffffff", "#ffffff")
CARE = ramp("#0c1424", "#2c4464", "#4c7098", "#74a0c8", "#acd4ec", "#ecfcff")
COATB = ramp("#08080e", "#1c1e2a", "#303444", "#4a5064", "#707890", "#aab4c4")
SKULDS = ramp("#0c2014", "#40704c", "#78b080", "#b4e4b0", "#e4fcd8", "#ffffff")
SKULDH = ramp("#08240c", "#1c5c24", "#389040", "#64c864", "#a8f49c", "#ecffe0")
MAROON = ramp("#18020c", "#4c0820", "#841036", "#bc2050", "#ec5480", "#ffb4c8")
FROST = ramp("#081830", "#184874", "#3484b8", "#6cc0ec", "#b8ecff", "#ffffff")
GAUNT = ramp("#1c1c18", "#605c4c", "#9c947c", "#d0c8ac", "#f0ecd8", "#ffffff")
BLACKC = ramp("#060508", "#161318", "#28242c", "#403a44", "#645c68", "#a098a4")


def void_entity(p, dead=False):
    """The Void Entity: a hole in the shape of something. A split of light for a middle, a crown of arms, and
    the floor it stands on going with it."""
    wide = p == 3
    g = Look(wide, [(CORE, SOUL), (VOID, SHROUD)] if dead else None)
    t = (0, -1.4, .8, 0)[p]
    cx, l = 23, 2.4 if wide else 0
    g.shadow_on_floor(cx, 45.6, 17, 2.4, 160)
    w = lambda k, a=1.8: math.sin(p * 2.1 + k * 1.9) * a
    # roots
    for k, (x1, y1) in enumerate(((3, 44), (9, 46), (17, 46), (29, 46), (37, 46), (44, 43.6))):
        g.part(g.limb([(cx + (x1 - cx) * .16, 35), (cx + (x1 - cx) * .5 + w(k), 40), (x1, y1)], [6, 4.6, 1]), VOID, "round", bias=-.4 + .1 * k)
    # the arms behind: long, jointed wrong, ending in hooks
    for k, (pts) in enumerate(([(18, 20), (8, 12), (3, 18), (5, 28)], [(28, 20), (38, 11), (44, 18), (42, 28)], [(17, 23), (9, 23), (6, 32), (10, 38)], [(30, 23), (38, 23), (41, 33), (37, 39)])):
        q = [(x + l * (1 - i / 4) + w(k + i, .5 * i), y + t + w(k * 2 + i, .4 * i)) for i, (x, y) in enumerate(pts)]
        g.part(g.limb(q, [5.4, 4.6, 3.4, .8]), VOID, "round", bias=(-.3, .2, 0, .5)[k])
        g.part(g.ell(*q[1], 2), CORE, "round", bias=.1, line=False)
    # the body: torn open down the middle
    g.part(g.poly([(cx - 7 + l, 13 + t), (cx + 7 + l, 13 + t), (cx + 11 + l * .8, 20 + t), (cx + 7, 29 + t * .5), (cx + 9, 38), (cx + 4, 43), (cx - 4, 43), (cx - 9, 38), (cx - 7, 29 + t * .5), (cx - 11 + l * .8, 20 + t)], smooth=True), VOID, "round", bias=0)
    g.part(g.poly([(cx + l, 15 + t), (cx + 4.6 + l * .7, 22 + t), (cx + 1.6, 30), (cx + 3, 36), (cx, 42), (cx - 3, 36), (cx - 1.8, 30), (cx - 4.6 + l * .7, 22 + t)]), CORE, "bevel", bevel=2.4, bias=-.2)
    g.part(g.poly([(cx + l, 18.6 + t), (cx + 2 + l * .7, 22.4 + t), (cx + .4, 29), (cx + 1, 36), (cx, 38.6), (cx - 1, 36), (cx - .6, 29), (cx - 2 + l * .7, 22.4 + t)]), CORE, "flat", bias=1.8, line=False, shadow=False)
    for d in (-1, 1):     # teeth down the split
        for y, r in ((18.6, 3.4), (22, 4.4), (25.6, 3.4), (34, 2.6), (37, 2.4)):
            g.part(g.poly([(cx + d * r + l * .7 + d, y - 1.4 + t * .6), (cx + d * r * .3 + l * .7, y + t * .6), (cx + d * r + l * .7 + d, y + 1.4 + t * .6)]), VOID, "bevel", bevel=.8, bias=.9, shadow=False)
    # the crown of arms
    hx, hy = cx + l * 1.5, 12 + t
    for k, (a, ln) in enumerate(((-66, 14), (-40, 13), (-16, 12), (16, 12), (40, 13), (66, 14))):
        P = along(hx, hy, a + w(k, 3)); g.part(g.limb([P(0, 0), P(ln * .5, 1.4 * (1 if a > 0 else -1)), P(ln, -1.6 * (1 if a > 0 else -1))], [5, 3.6, .8]), VOID, "round", bias=.1 + .1 * k)
    g.part(g.poly([(hx - 6, hy - 3), (hx, hy - 6), (hx + 6, hy - 3), (hx + 5, hy + 3), (hx, hy + 6), (hx - 5, hy + 3)], smooth=True), VOID, "round", bias=.5)
    if dead:
        skullhead(g, hx - .4, hy, 5.4, eye="#ff3c9c", open=2 * wide)
    else:
        for dx, dy, r in ((-3, 0, 1.6), (3, 0, 1.6), (0, -2.8, 1.3)):
            g.part(g.ell(hx + dx, hy + dy, r, r * .8), CORE, "flat", bias=1.4, shadow=False); g.px(hx + dx, hy + dy, "#ffffff")
    for k, (x, y) in enumerate(((6, 8), (40, 6), (45, 34), (2, 36), (33, 4), (12, 3))):     # what's coming loose
        q = 1.1 + (k % 3) * .4
        g.part(g.poly([(x + w(k) - q, y), (x + w(k), y - q * 1.3), (x + w(k) + q, y), (x + w(k), y + q * 1.3)]), VOID if k % 2 else CORE, "bevel", bevel=.7, bias=.4)
    if wide:
        g.part(g.ell(71, 23, 16, 17), VOID, "round", bias=-.2)
        for k in range(12):
            P = along(71, 23, k * 30 + 8); q = 19 + 4 * (k % 3); g.part(g.poly([P(14, -3), P(q, 1.6), P(14, 3)]), VOID, "bevel", bevel=1.4, bias=.3)
        g.part(g.poly([(71, 8), (79, 23), (71, 38), (63, 23)], smooth=True), CORE, "round", bias=0); g.part(g.poly([(71, 12), (74, 23), (71, 34), (68, 23)], smooth=True), CORE, "flat", bias=2, line=False, shadow=False)
        g.part(g.limb([(33, 21), (44, 26), (55, 22)], [5, 3.4, 1]), VOID, "round", bias=.4); g.part(g.limb([(33, 25), (46, 34), (57, 31)], [4.4, 3, 1]), VOID, "round", bias=.1)
    return g.image()


def ebb(k, dead=False):
    """The Entity going back to a flame: k from 1 to 5."""
    g = Look(False, [(CORE, SOUL), (VOID, SHROUD)] if dead else None)
    h = (40, 32, 25, 17, 11)[k - 1]; w = (15, 11, 8.4, 6, 4.4)[k - 1]
    g.shadow_on_floor(24, 45.6, w, 1.8, 130)
    if k <= 3:
        for d in (-1, 1):
            g.part(g.limb([(24 + d * w * .3, 45 - h * .6), (24 + d * w * 1.1, 45 - h * .9), (24 + d * w * 1.3, 45 - h * .6)], [5 - k, 4 - k * .6, .8]), VOID, "round", bias=.1 + .2 * d)
    for i in range(3 if k > 2 else 5):
        d = (i - (1 if k > 2 else 2)) * w * .5
        hh = h * (1.05 - abs(d) / w * .7)
        g.part(g.poly([(24 + d - w * .4, 45), (24 + d - w * .5, 45 - hh * .4), (24 + d * .8 + (-1) ** i * 1.4, 45 - hh), (24 + d + w * .5, 45 - hh * .34), (24 + d + w * .4, 45)], smooth=True), VOID, "round", bias=-.3 + .15 * i)
    g.part(g.poly([(24 - w * .34, 44), (24 - w * .3, 45 - h * .3), (24.6, 45 - h * .68), (24 + w * .32, 45 - h * .26), (24 + w * .3, 44)], smooth=True), CORE, "round", bias=.1)
    g.part(g.poly([(24 - w * .12, 43.6), (24.2, 45 - h * .42), (24 + w * .14, 43.6)], smooth=True), CORE, "flat", bias=1.8, line=False, shadow=False)
    return g.image()


def worn(img, dead=False):
    """Someone else's shape, cut out of the void: dark by its shades, what was brightest and warm its light."""
    a = np.array(img).astype(float); solid = a[..., 3] > 200
    lum = (a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11) / 255
    sat = (a[..., :3].max(-1) - a[..., :3].min(-1)) / 255
    dark, hot = (SHROUD, SOUL) if dead else (VOID, CORE)
    d = np.array(dark, float)[np.clip((lum * 5.4).astype(int), 0, 4)]
    h = np.array(hot, float)[np.clip((lum * 5 + .6).astype(int), 1, 5)]
    glow = (sat > .5) & (lum > .5)
    a[..., :3] = np.where(glow[..., None], h, d); a[~solid] = 0
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8"), "RGBA")


def eaten(img, f, seed=0):
    """A picture with a share f of it gone, in pieces that hold together."""
    a = np.array(img); h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    xx, yy = xx // 2 * 2, yy // 2 * 2
    n = np.sin(xx * .31 + seed) + np.sin(yy * .27 + 1.7 * seed) + np.sin(xx * .17 + yy * .23 + 2) + .9 * np.sin(xx * 12.9898 + yy * 78.233)
    r = n.argsort(axis=None).argsort().reshape(n.shape) / n.size
    a[r < f] = 0
    return Image.fromarray(a, "RGBA")


def risen(img, f):
    """The top share f of a picture, standing on the floor."""
    w, h = img.size; top = int(h * (1 - f))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0)); out.paste(img.crop((0, 0, w, h - top)), (0, top)); return out


def bride(p, dead=False):
    """The Ghost Bride: a veil, a train of mist and a bouquet still red. Raised, only the dress kept."""
    wide = p == 3
    g = Look(wide, [(BLOND, SHROUD), (PALEFACE, OLDBONE), (CRIMSON, SOUL), (BRIDE, ROT), (LEAF, SHROUD), (GOLD, VERD)] if dead else None)
    t, s = (0, -1.4, .8, 0)[p], (0, 1.6, -1.6, 0)[p]
    cx, l = 22, 2 if wide else 0
    q = lambda k: math.sin(p * 2.1 + k * 1.5) * 2
    # the veil
    g.part(g.poly([(cx - 3 + l, 5 + t), (cx + 6 + l, 5 + t), (cx + 10 + l, 14 + t), (cx + 13, 26 + t), (cx + 10 + q(0), 34), (cx - 6, 32), (cx - 12 + q(1), 40), (cx - 19 + q(2), 37), (cx - 13, 24 + t), (cx - 8 + l, 12 + t)], smooth=True), BRIDE, "bevel", bevel=3, bias=-.9)
    for a in ((-6, 14, -14, 34), (-3, 16, -9, 34)):
        g.crease([(cx + a[0] + l, a[1] + t), (cx + a[2] + q(1), a[3])], 1)
    # the dress, going to mist
    hem = [(cx + 14 - s, 38), (cx + 9 - s + q(0), 42), (cx + 6 - s, 39), (cx + 2 - s * 1.4 + q(1), 45.6), (cx - 3 - s, 40), (cx - 8 - s * 1.4 + q(2), 45), (cx - 10 - s, 40), (cx - 17 - s * 1.4 + q(3), 43), (cx - 13 - s, 36)]
    g.part(g.poly([(cx - 4 + l * .5, 25 + t), (cx + 4.6 + l * .5, 25 + t), (cx + 10, 32)] + hem + [(cx - 9, 31)]), BRIDE, "bevel", bevel=4, bias=.1)
    for d in (-7, -2, 3, 8):
        g.crease([(cx + d * .5 + l * .4, 27 + t), (cx + d * 1.2 - s, 39)], -1); g.crease([(cx + d * .5 + 1.4 + l * .4, 28 + t), (cx + d * 1.2 + 1.4 - s, 38)], 1)
    for k in range(7):
        g.part(g.ell(cx - 8.6 + k * 3 - s * .3, 34 - abs(k - 3) * .5 + (k % 2) * 1.2, 1.7), BRIDE, "round", bias=.5, line=False)
    # bodice
    if dead:
        ribs(g, cx + l * .8, 21 + t, 9, 8, 3)
    else:
        g.part(g.poly([(cx - 5.4 + l, 17 + t), (cx + 5.8 + l, 17 + t), (cx + 4.2 + l * .6, 26 + t), (cx + .4 + l * .6, 28 + t), (cx - 3.6 + l * .6, 26 + t)]), BRIDE, "bevel", bevel=2, bias=.5)
        g.stroke([(cx - 3 + l, 19 + t), (cx + .4 + l * .8, 21 + t), (cx + 3.6 + l, 19 + t)], "#7480a4", 220, smooth=False)
    # a thorn sash and its blood
    g.part(g.poly([(cx - 4.4 + l * .6, 24.6 + t), (cx + 4.8 + l * .6, 24.6 + t), (cx + 4.8 + l * .6, 26.6 + t), (cx - 4.4 + l * .6, 26.6 + t)]), CRIMSON, "bevel", bevel=.8, bias=.2)
    g.part(g.limb([(cx - 3 + l * .5, 26 + t), (cx - 5, 31), (cx - 4 - s * .5, 36)], [2.4, 2, .8]), CRIMSON, "round", bias=0)
    # head
    hx, hy = cx + 1 + l * 1.4, 12 + t
    for d, ln in ((-1, 17), (1, 12)):
        g.part(g.limb([(hx + d * 4.4, hy - 3), (hx + d * 7, hy + 4), (hx + d * 5.6 + q(d) * .3, hy + ln * .7), (hx + d * 8 + q(d) * .5, hy + ln)], [5.4, 5.4, 4.4, 1]), BLOND, "round", bias=-.1 + .2 * (d > 0))
    if dead:
        skullhead(g, hx, hy, 5.8, open=3 if wide else 0)
    else:
        g.part(g.ell(hx, hy + .4, 5.2, 6), PALEFACE, "round", bias=.6)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 2.3 + .6, hy + .4, 1.4, 1.7), DARK, "flat", bias=-1, shadow=False); g.px(hx + d * 2.3 + .8, hy + .2, "#84bcff")
            g.stroke([(hx + d * 2.3 + .6, hy + 2.6), (hx + d * 2.4 + .6, hy + 4.8)], "#8caac8", smooth=False)     # she has been crying
        if wide:
            g.part(g.ell(hx + .8, hy + 4.4, 1.6, 2.2), DARK, "flat", bias=-1.2, shadow=False)
        else:
            g.stroke([(hx - .2, hy + 4.4), (hx + 1.6, hy + 4.4)], "#b82c4c", smooth=False)
    g.part(g.poly([(hx - 6, hy + 1), (hx - 6, hy - 4), (hx - 2, hy - 7), (hx + 3, hy - 7), (hx + 6.4, hy - 3.4), (hx + 6, hy + 1), (hx + 3, hy - 3), (hx - 2, hy - 3.4)]), BLOND, "bevel", bevel=1.6, bias=.4)
    g.part(g.limb([(hx - 5.6, hy - 5), (hx, hy - 7.6), (hx + 5.6, hy - 5)], 1.8), GOLD, "round", bias=.3)
    for dx, dy in ((-4.6, -6), (-1.6, -7.8), (1.8, -7.8), (4.8, -6)):
        g.part(g.ell(hx + dx, hy + dy, 1.7), CRIMSON if dx in (-1.6, 4.8) else BRIDE, "round", bias=.5)
    # arms, the bouquet
    def bouquet(x, y):
        for a in (150, 172, 196):
            P = along(x, y, a); g.part(g.limb([P(0, 0), P(7, 0)], 1.4, smooth=False), LEAF, "round", bias=-.1)
        for dx, dy in ((-3.6, 0), (3.6, .4), (0, -3), (-2, 2.6), (2.2, 2.6), (0, .2)):
            g.part(g.ell(x + dx, y + dy, 2.4), CRIMSON, "round", bias=.3); g.px(x + dx - .4, y + dy - .6, "#ffc4cc" if not dead else "#ffffff"); g.crease([(x + dx - 1, y + dy + .6), (x + dx + .8, y + dy + .8)], -1, smooth=False)
        for a in (-60, 60):
            P = along(x, y + 1, a); g.part(g.poly([P(4, 0), P(6, -1.6), P(8.4, 0), P(6, 1.6)], smooth=True), LEAF, "bevel", bevel=.8, bias=.3)
    if wide:
        g.part(g.limb([(cx - 5 + l, 18), (cx - 12, 20), (cx - 17, 15)], [3.6, 3.2, 2.6]), PALEFACE, "round", bias=0); g.part(g.ell(cx - 17.4, 14.4, 2), PALEFACE, "round", bias=.2)
        g.part(g.limb([(cx + 6 + l, 18), (36, 21), (46, 18)], [3.8, 3.4, 2.8]), PALEFACE, "round", bias=.4); g.part(g.ell(47, 18, 2.1), PALEFACE, "round", bias=.5)
        for k, x in enumerate((57, 67, 78)):     # the wail
            g.part(g.ring(x, 18 + k * 1.4, 8 + k * 4.4, 2, a0=-58, a1=58), SOUL if dead else GHOST, "round", bias=.3 + .2 * k)
        for k, (x, y, a) in enumerate(((60, 9, 60), (66, 29, 100), (76, 7, 75), (82, 34, 110), (90, 19, 90), (72, 19, 90))):     # and the roses with it
            P = along(x, y, a); g.part(g.poly([P(-2.4, 0), P(0, -2.2), P(3.4, 0), P(0, 2.2)], smooth=True), CRIMSON, "round", bias=.4)
    else:
        g.part(g.limb([(cx + 6 + l, 18 + t), (cx + 10, 24 + t), (cx + 7, 28 + t)], [3.8, 3.4, 2.8]), PALEFACE, "round", bias=.3)
        g.part(g.limb([(cx - 5, 18 + t), (cx - 8, 25 + t), (cx + 3, 28.6 + t)], [3.8, 3.4, 2.8]), PALEFACE, "round", bias=.1)
        bouquet(cx + 7, 27 + t)
    return g.image()


def caretaker(p, dead=False):
    """The Grave Caretaker: bent double under his own coat, a lantern held out and the spade behind."""
    wide = p == 3
    g = Look(wide, [(CARE, ROT), (COATB, SHROUD), (FIRE, SOUL), (BRONZE, VERD), (LEATHER, SHROUD), (WOOD, OLDBONE), (STEEL, VERD), (ORANGE, SOUL)] if dead else None)
    t, s = (0, 1, 0, 0)[p], (0, 1.6, -1.6, 2)[p]
    cx = 19
    g.shadow_on_floor(cx + 1, 45.6, 15, 2, 110)
    # the spade on his back
    P = along(17, 26 + t, -34 if not wide else -58)
    g.part(g.limb([P(-14, 0), P(17, 0)], 2.2, smooth=False), WOOD, "round", bias=-.1)
    g.part(g.poly([P(15, -4), P(23, -4.4), P(27, 0), P(23, 4.4), P(15, 4)]), STEEL, "bevel", bevel=1.4, bias=0); g.crease([P(16, 0), P(24, 0)], -1, smooth=False)
    # legs in boots
    for d in (-1, 1):
        x = cx + d * 5 + (s if d < 0 else -s) * .8
        g.part(g.limb([(cx + d * 4, 33), (x, 41)], [7.6, 6.4], smooth=False), COATB, "round", bias=-.2 - .3 * (d < 0))
        g.part(g.poly([(x - 3.6, 38), (x + 3.4, 38), (x + 3.6, 41.6), (x + 7, 43.4), (x + 7, 45.8), (x - 3.6, 45.8)]), LEATHER, "bevel", bevel=1.6, bias=.2 - .3 * (d < 0))
        g.part(g.limb([(x - 3, 43.8), (x + 6, 44.4)], 1, smooth=False), MOSS, "flat", bias=-.4, line=False)
    # the hump
    g.part(g.poly([(cx - 13, 30 + t), (cx - 14, 20 + t), (cx - 8, 11 + t), (cx + 3, 9 + t), (cx + 11, 14 + t), (cx + 12, 24 + t), (cx + 9, 36), (cx - 11, 37)], smooth=True), COATB, "round", bias=.2)
    rags(g, [(cx - 11, 32), (cx + 9, 32), (cx + 12 - s * .5, 40), (cx - 14 - s * .5, 41)], COATB, 3.4, 5, .1, 2)
    for a in ([(-10, 16), (-4, 21), (-3, 30)], [(-13, 24), (-8, 28)]):
        g.crease([(cx + x, y + t) for x, y in a], -1)
    if dead:
        for k in range(4):     # his spine came through the coat
            spike(g, cx - 12 + k * 4.4, 18 - k * 3 + t, -56 + k * 16, 5.4, 2.6, OLDBONE, .3)
        crack(g, [(cx - 8, 22 + t), (cx - 4, 25 + t), (cx - 6, 31 + t)])
    else:
        for x, y in ((-8, 18), (-3, 13)):
            g.part(g.poly([(cx + x - 2, y - 2 + t), (cx + x + 2.6, y - 1.6 + t), (cx + x + 2, y + 2.4 + t), (cx + x - 2.4, y + 2 + t)]), LEATHER, "bevel", bevel=.8, bias=.1)     # patches
    g.part(g.limb([(cx - 11, 32 + t * .5), (cx, 34), (cx + 10, 31 + t * .5)], 2.6), LEATHER, "round", bias=.1)
    g.part(g.ring(cx + 2, 36.6, 2.4, 1), BRONZE, "round", bias=.4)
    for a in (150, 180, 208):
        P = along(cx + 2, 38, a); g.part(g.limb([P(0, 0), P(4, 0)], 1.3, smooth=False), BRONZE, "round", bias=.3)     # keys to every gate
    # the head, low and forward
    hx, hy = cx + 13 + (1.6 if wide else 0), 18 + t
    g.part(g.limb([(cx + 8, 17 + t), (hx - 2, hy)], [9, 7], smooth=False), CARE, "round", bias=-.3)
    if dead:
        skullhead(g, hx, hy, 6, open=2.6 if wide else 0)
    else:
        g.part(g.poly([(hx - 6, hy - 2), (hx - 3, hy - 6), (hx + 3, hy - 6), (hx + 6, hy - 2), (hx + 5.6, hy + 2), (hx + 3, hy + 6.4), (hx - 1, hy + 6.8), (hx - 5.6, hy + 3)], smooth=True), CARE, "round", bias=.5)
        g.part(g.poly([(hx + 1.6, hy - 1.6), (hx + 8.6, hy + 2.4), (hx + 6.4, hy + 4), (hx + 1.4, hy + 2.6)], smooth=True), CARE, "round", bias=.9)     # a hook of a nose
        for d, x in ((-1, -1.6), (1, 4.6)):
            g.part(g.ell(hx + x, hy - 1.6, 1.7, 1.5), DARK, "flat", bias=-1, shadow=False); g.dots([(hx + x, hy - 1.8), (hx + x + 1, hy - 1.8)], "#fcd040")
        if wide:
            mouth(g, hx + 1.6, hy + 5.6, 5, 3, 2, BONE)
        else:
            g.crease([(hx - 1, hy + 4.8), (hx + 4, hy + 5.2)], -3, smooth=False)
        g.part(g.poly([(hx - 5, hy), (hx - 9, hy - 3), (hx - 6, hy + 3)]), CARE, "bevel", bevel=1, bias=.1)
    # a wide hat gone soft
    g.part(g.poly([(hx - 5, hy - 5), (hx - 4, hy - 10), (hx + 2, hy - 12), (hx + 5.4, hy - 9), (hx + 5, hy - 5)], smooth=True), COATB, "round", bias=.3)
    g.part(g.poly([(hx - 10, hy - 2.6), (hx - 5, hy - 5.8), (hx + 5, hy - 6.4), (hx + 11, hy - 4.2), (hx + 5, hy - 3.4), (hx - 4, hy - 2.8)], smooth=True), COATB, "bevel", bevel=1.4, bias=.6); g.part(g.poly([(hx - 5, hy - 7.6), (hx + 5.2, hy - 7.8), (hx + 5.2, hy - 6), (hx - 5.2, hy - 5.8)]), LEATHER, "flat", bias=.2)
    # the lantern
    def lantern(x, y, k=1.0):
        g.part(g.ring(x, y - 6 * k, 2.4 * k, 1.1), BRONZE, "round", bias=.3)
        g.part(g.poly([(x - 2.4 * k, y - 5 * k), (x + 2.4 * k, y - 5 * k), (x + 4 * k, y - 2.4 * k), (x - 4 * k, y - 2.4 * k)]), BRONZE, "bevel", bevel=.9, bias=.3)
        g.part(g.poly([(x - 3.6 * k, y - 2.4 * k), (x + 3.6 * k, y - 2.4 * k), (x + 3.2 * k, y + 5 * k), (x - 3.2 * k, y + 5 * k)]), ORANGE, "flat", bias=.4)
        (soulfire(g, x, y + 4.6 * k, 6.6 * k, 5 * k, p, 2) if dead else flame(g, x, y + 4.6 * k, 6.6 * k, 5 * k, p, FIRE, 2, .6))
        for dx in (-3.4, 0, 3.4):
            g.part(g.limb([(x + dx * k, y - 2.4 * k), (x + dx * k * .92, y + 5 * k)], 1, smooth=False), BRONZE, "flat", bias=0, line=False)
        g.part(g.poly([(x - 4.2 * k, y + 4.8 * k), (x + 4.2 * k, y + 4.8 * k), (x + 3.4 * k, y + 7 * k), (x - 3.4 * k, y + 7 * k)]), BRONZE, "bevel", bevel=.9, bias=.1)
    g.part(g.limb([(cx - 5, 21 + t), (cx - 8, 28 + t), (cx - 2, 32 + t)], [6, 5.4, 4.6]), COATB, "round", bias=.4); g.part(g.ell(cx - 1, 32.6 + t, 2.7), CARE, "round", bias=.3)
    if wide:
        g.part(g.limb([(cx + 7, 23), (38, 27), (47, 21)], [6.4, 6, 5]), COATB, "round", bias=.5); g.part(g.ell(48, 20.6, 2.8), CARE, "round", bias=.5)
        m = SOUL if dead else FIRE
        g.part(g.poly([(56, 24), (70, 5), (92, 6), (95, 24), (92, 42), (70, 43)], smooth=False), m, "bevel", bevel=7, bias=-.4)     # the light thrown wide
        g.part(g.poly([(58, 24), (72, 14), (88, 16), (89, 33), (72, 34)]), m, "flat", bias=1.2, line=False, shadow=False)
        for x, y in ((76, 20), (84, 30), (72, 29)):
            skull(g, x, y, .56, OLDBONE if dead else BONE, SOULEYE if dead else "#d03c08", 1)
        lantern(54, 25, 1.2)
    else:
        g.part(g.limb([(cx + 7, 23 + t), (cx + 14, 29 + t), (39, 27 + t)], [6.4, 6, 4.6]), COATB, "round", bias=.5); lantern(40.6, 34 + t + s * .3); g.part(g.ell(40, 27 + t, 2.7), CARE, "round", bias=.5)
    return g.image()


def skuld(p, dead=False, state=0):
    """The Ghost of Skuld: green hair, a gold-edged cloak and nothing in it. States: 2 and 3 the cloak
    opening, 10 crouched, 12 and 13 casting."""
    wide = p == 3
    if wide:
        state = 12
    g = Look(wide, [(MAROON, SHROUD), (SKULDS, OLDBONE), (SKULDH, SOUL), (GOLD, VERD), (PLUM, ASH)] if dead else None)
    low = 8 if state == 10 else 0
    t, s = (0, -1.2, .8, 0)[p] + low, (0, 1.6, -1.6, 0)[p]
    cx, l = 24, 1.6 if wide else 0
    q = lambda k: math.sin(p * 2.1 + k * 1.7) * 1.8
    g.shadow_on_floor(cx, 45.6, 13 + 6 * (state in (2, 3, 10)), 1.8, 100)
    span = {0: 11, 2: 18, 3: 23, 10: 19, 12: 13, 13: 15}[state]
    top = {0: 24, 2: 24, 3: 21, 10: 32, 12: 24, 13: 24}[state]
    # the cloak
    for d in (-1, 1):
        pts = [(cx + l, 16 + t), (cx + d * 8 + l, 17 + t), (cx + d * span, top + 4 + (t - low)), (cx + d * (span + 1) - s, 38), (cx + d * (span - 3) - s + q(d), 45), (cx + d * (span * .6) - s, 41.6), (cx + d * (span * .36) - s + q(d + 1), 45.6), (cx - s * .6, 42)]
        g.part(g.poly(pts), MAROON, "bevel", bevel=3.4, bias=-.1 + .3 * (d > 0))
        g.part(g.limb([(cx + d * 8 + l, 17 + t), (cx + d * span, top + 4 + (t - low)), (cx + d * (span + 1) - s, 38), (cx + d * (span - 3) - s + q(d), 44.6)], [1.8, 2, 2, 1.4]), GOLD, "round", bias=.2) if state in (2, 3, 10) else None
        for u in (.4, .7):
            g.crease([(cx + d * 6 * u + l, 21 + t), (cx + d * span * u - s, 41)], -1)
    inside = state in (2, 3, 10, 12, 13)
    w = {0: 0, 2: 10, 3: 14, 10: 12, 12: 7, 13: 8}[state]
    if inside:     # what's in it: nothing, with a few lights
        g.part(g.poly([(cx + l, 18 + t), (cx + w * .8 + l * .5, 24 + t), (cx + w - s, 40), (cx + w * .5 - s, 43), (cx - s, 40.6), (cx - w * .5 - s, 43), (cx - w - s, 40), (cx - w * .8 + l * .5, 24 + t)]), PLUM, "bevel", bevel=2, bias=-1.1)
        if dead:
            ribs(g, cx + l * .5, (28 if state != 10 else 34) + t * .4, 11, 10, 4)
        else:
            for u, v in ((-3, 30), (4, 33), (-1, 37), (2, 27), (-6, 36)):
                g.px(cx + u - s * .5, v, "#64c864")
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 1 + l, 17 + t), (cx + d * 4 + l, 17 + t), (cx + d * (w * .8 + 1.4 if inside else 2.6), 26 + t * .7), (cx + d * (w + 1.4 if inside else 3) - s, 41), (cx + d * (w - .6 if inside else .4) - s, 41.4), (cx + d * (w * .8 - .8 if inside else .6), 26 + t * .7)]), GOLD, "bevel", bevel=1, bias=.1 + .3 * (d > 0))
    # collar
    hx, hy = cx + .6 + l * 1.4, 12.4 + t
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 1 + l, 19 + t), (cx + d * 9 + l, 17.6 + t), (hx + d * 13, hy - 6), (hx + d * 8.4, hy - 3), (hx + d * 5, hy + 5)]), MAROON, "bevel", bevel=1.6, bias=.3); g.stroke([(cx + d * 9 + l, 17.6 + t), (hx + d * 13, hy - 6), (hx + d * 8.4, hy - 3)], "#f0bc44" if not dead else "#98d0bc", smooth=False)
    g.part(g.ell(cx + l, 19 + t, 2.4), GOLD, "round", bias=.4); g.part(g.ell(cx + l, 19 + t, 1.2), SKULDH, "round", bias=1, line=False)
    # hair, head
    for k, (a, ln) in enumerate(((-86, 9), (-64, 11), (-40, 11), (-14, 10), (14, 9), (40, 9), (64, 8))):
        P = along(hx - .6, hy - 1, a + q(k) * 2); g.part(g.poly([P(1, -3.2), P(ln * .7, -2), P(ln, 1), P(ln * .6, 2.6), P(1, 3.2)]), SKULDH, "bevel", bevel=1.3, bias=-.2 + .1 * k)
    if dead:
        skullhead(g, hx, hy + .6, 5.8, open=2.4 if state in (3, 12, 13) else 0)
    else:
        g.part(g.poly([(hx - 5.6, hy - 3), (hx, hy - 5.6), (hx + 5.6, hy - 3), (hx + 5.6, hy + 2), (hx + 2, hy + 7), (hx - 1.6, hy + 7), (hx - 5.6, hy + 2)], smooth=True), SKULDS, "round", bias=.5)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 2.5 + .6, hy + .6, 1.9, 1.7), DARK, "flat", bias=-1.2, shadow=False)
            c = "#ff3030" if state else "#a41c24"
            g.dots([(hx + d * 2.5 + .2, hy + .4), (hx + d * 2.5 + 1.2, hy + .4), (hx + d * 2.5 + .2, hy + 1.2)], c)
        g.part(g.poly([(hx - 5.4, hy - 1), (hx - 4, hy - 5), (hx + 1, hy - 6.4), (hx + 5.6, hy - 4), (hx + 5.4, hy - 1), (hx + 3, hy - 3), (hx + 1.6, hy - .4), (hx - .6, hy - 3.2), (hx - 3, hy - 1)]), SKULDH, "bevel", bevel=1.2, bias=.6)
        if state in (3, 12, 13):
            g.part(g.ell(hx + .8, hy + 4.6, 2, 1.7), DARK, "flat", bias=-1.4, shadow=False)
        else:
            g.stroke([(hx - 1, hy + 4.6), (hx + 2.4, hy + 4.2)], "#1c5c24", smooth=False)
    # hands
    def hand(x0, y0, x1, y1, d):
        g.part(g.limb([(x0, y0), ((x0 + x1) / 2, (y0 + y1) / 2 + 1), (x1, y1)], [4.4, 4, 3]), SKULDS, "round", bias=.2 + .2 * (d > 0))
        for a in (-34, -8, 18, 44):
            spike(g, x1, y1, a * d if d > 0 else -a, 4.6, 1.5, SKULDS, .5)
    if wide:
        hand(cx - 7, 22, cx - 13, 16, -1)
        g.part(g.limb([(cx + 7 + l, 21), (38, 23), (47, 20)], [5, 4.4, 3.4]), SKULDS, "round", bias=.4)
        for a in (56, 78, 100, 122):
            spike(g, 48, 20, a, 5, 1.6, SKULDS, .6)
        m = SOUL if dead else SKULDH
        for k, (x, y, r) in enumerate(((64, 23, 1.2), (78, 12, .9), (80, 34, .9), (91, 23, .8))):     # the dead come when they're called
            g.part(g.poly([(x - 13 * r, y + 2 * r), (x - 4 * r, y - 7 * r), (x + 5 * r, y - 6 * r), (x + 6 * r, y + 5 * r), (x - 3 * r, y + 7 * r)], smooth=True), m, "bevel", bevel=2.4, bias=.1)
            skull(g, x + 1, y - .4, .72 * r, OLDBONE if dead else BONE, SOULEYE if dead else "#1c5c24", 1.4)
    elif state in (12, 13):
        hand(cx + 7, 22 + t, cx + 15, 17 + t, 1)
        star(g, cx + 17, 11 + t, 4, SKULDH, 0, .9)
        if state == 13:
            hand(cx - 7, 22 + t, cx - 15, 17 + t, -1); star(g, cx - 17, 11 + t, 4, SKULDH, 0, .9)
    return g.image()


def esben(p, dead=False, state=0):
    """Esben the Unwilling: the man whose staff speaks for him, frozen where he touches it. State 2: only the
    old man; 3: a ball of ice."""
    wide = p == 3
    g = Look(wide, [(FROST, SOUL), (GAUNT, OLDBONE), (BLACKC, SHROUD), (WHITE, ROT), (SKY, SOUL), (TAN, OLDBONE)] if dead else None)
    if state == 3:
        g.part(g.ell(24, 26, 15), FROST, "round", bias=.1)
        for k, a in enumerate((-70, -38, -8, 24, 58, 96, 140, 190, 235)):
            P = along(24, 26, a); crystal(g, *P(11, 0), a, 8 + (k % 3) * 2, 5, FROST, .1 + .1 * (k % 2))
        for a in ([(16, 20), (22, 25), (20, 32)], [(22, 25), (30, 23), (34, 28)]):
            g.crease(a, 1, smooth=False)
        g.part(g.ell(20, 20, 3.6, 2.4), WHITE, "flat", bias=1, line=False, shadow=False)
        return g.image()
    if state == 2:     # small, in his shirt, on the floor of his own cave
        t = (0, .5, 0, 0)[p]
        g.shadow_on_floor(24, 45.6, 8, 1.6, 100)
        g.part(g.poly([(19, 32 + t), (29, 32 + t), (32, 45.4), (16, 45.4)]), BLACKC, "bevel", bevel=2, bias=.3)
        for d in (-1, 1):
            g.part(g.limb([(24 + d * 4.4, 34 + t), (24 + d * 6.4, 38 + t), (24 + d * 2, 40.6 + t)], [4, 3.6, 2.6]), BLACKC, "round", bias=.4)
        if dead:
            skullhead(g, 24, 27 + t, 4.6)
        else:
            g.part(g.ell(24, 27 + t, 4.6, 4.8), GAUNT, "round", bias=.4); g.dots([(22.6, 27 + t), (26, 27 + t)], "#3484b8")
        for dx, ln in ((-3, 6), (3, 6), (0, 9)):
            g.part(g.limb([(24 + dx, 29.6 + t), (24 + dx * .6, 29.6 + ln + t)], [3.8, 1]), WHITE, "round", bias=.3)
        g.part(g.poly([(19, 27 + t), (19.4, 23 + t), (24, 21 + t), (28.6, 23 + t), (29, 27 + t), (26, 24.4 + t), (22, 24.4 + t)]), WHITE, "bevel", bevel=1.1, bias=.4)
        return g.image()
    b = Man(g, p, 21, 1.16, 2.6, 1)
    t, l, s = b.t, b.lean, b.s
    b.cape(BLACKC, 16, 45, -.6)
    for d in (-1, 1):     # frost to the knee
        x = b.cx + d * 5.4 + (s if d < 0 else -s)
        g.part(g.limb([(b.cx + d * 4, 32), (x, 42)], [6.4, 5], smooth=False), BLACKC, "round", bias=.1 - .4 * (d < 0))
        g.part(g.poly([(x - 3, 38), (x + 3, 37), (x + 3.4, 42), (x + 6.4, 44), (x + 6.4, 45.8), (x - 3.4, 45.8)]), FROST, "bevel", bevel=1.5, bias=.1 - .3 * (d < 0))
    b.torso(BLACKC, 9, 6.4, .3)
    if dead:
        ribs(g, b.cx + l * .7, 25 + t, 11, 11, 4)
    else:
        g.part(g.poly([(b.cx - 3.4 + l, 17 + t), (b.cx + 4 + l, 17 + t), (b.cx + 3, 32), (b.cx - 3, 32)]), GAUNT, "bevel", bevel=1.4, bias=-.5)
        for y in (21, 24, 27, 30):
            g.crease([(b.cx - 2.6 + l * .6, y + t), (b.cx + l * .6 + .4, y + 1 + t), (b.cx + 3.2 + l * .6, y + t)], -2)
    rags(g, [(b.cx - 8, 31), (b.cx + 8, 31), (b.cx + 11 - s * .4, 41), (b.cx - 11 - s * .4, 42)], BLACKC, 5, 4, .2, 2)
    # ice grown over one shoulder, going up
    px, py = b.cx + 9 + l, b.sy - 1
    # the head
    x, y = b.hx, b.hy
    for d in (-1, 1):
        g.part(g.poly([(x + d * 3, y + 7), (x + d * 9, y + 5), (x + d * 10.6, y - 4), (x + d * 6, y)]), BLACKC, "bevel", bevel=1.4, bias=.3)
    if dead:
        skullhead(g, x, y, 6.2, open=3 if wide else 0)
    else:
        g.part(g.poly([(x - 5, y - 4), (x, y - 6.4), (x + 5.4, y - 4), (x + 5.6, y + 1), (x + 3.4, y + 6), (x - 2.6, y + 6), (x - 5, y + 1)], smooth=True), GAUNT, "round", bias=.4)
        for d in (-1, 1):
            g.part(g.ell(x + d * 2.4 + .8, y - .2, 1.9, 1.6), DARK, "flat", bias=-1.3, shadow=False); g.dots([(x + d * 2.4 + .4, y - .4), (x + d * 2.4 + 1.4, y - .4)], "#7cff54"); g.px(x + d * 2.4 + .8, y - .4, "#ffffff")
        if wide:
            g.part(g.ell(x + 1, y + 4.4, 2, 2), DARK, "flat", bias=-1.3, shadow=False)
    for k, (dx, ln) in enumerate(((-3.4, 9), (4, 9), (-1.2, 13), (2.2, 12))):
        g.part(g.limb([(x + dx, y + 4), (x + dx * 1.1, y + 4 + ln * .5), (x + dx * .7 + math.sin(p * 2 + k) * .8, y + 4 + ln)], [3.4, 2.8, .8]), WHITE, "round", bias=.1 * k)
    g.part(g.poly([(x - 6.6, y + 6), (x - 6.6, y - 3), (x - 3, y - 7.6), (x + 3, y - 7.8), (x + 6.4, y - 4), (x + 6.4, y - 1), (x + 2.6, y - 4.6), (x - 2, y - 4), (x - 4, y + 1)]), WHITE, "bevel", bevel=1.6, bias=.2)
    for a, ln, w in ((-40, 8, 3), (-14, 11, 3.6), (12, 9, 3), (38, 7, 2.6)):     # a crown he didn't ask for
        P = along(x, y - 3, a); crystal(g, *P(3.4, 0), a, ln * .8, w, FROST, .3)
    def icepad():
        for a, ln, w in ((60, 9, 4), (32, 11, 4.4), (4, 9, 4), (84, 7, 3.4)):
            crystal(g, px, py + 1, a, ln, w, FROST, .1)
        g.part(g.ell(px, py + 1.4, 4.6, 3.8), FROST, "round", bias=.3)
    def spire(P, up, down):
        g.part(g.limb([P(-down, 0), P(up, 0)], 2.6, smooth=False), BLACKC, "round", bias=.6)
        for u in (-down * .5, up * .3):
            g.part(g.limb([P(u, -1.6), P(u + 2.4, 1.6)], 1.2, smooth=False), FROST, "flat", bias=.6)
        Q = P(up, 0)
        return Q
    if wide:
        b.arm(-1, BLACKC, (6, 28), None, 5); g.part(g.ell(5, 29, 2.3), GAUNT, "round")
        P = along(46, 21, 84); Q = spire(P, 12, 14)
        for a, ln, w in ((40, 9, 4), (128, 9, 4), (62, 13, 4.6), (106, 13, 4.6), (84, 17, 5.6)):
            crystal(g, *Q, a, ln, w, FROST, .2)
        b.arm(1, BLACKC, (45, 21), None, 5.4); icepad(); g.part(g.ell(46, 21, 2.8), FROST, "round", bias=.4)
        for x0, y0, a, ln in ((74, 8, 70, 12), (72, 34, 110, 12), (82, 20, 88, 11), (84, 12, 76, 8), (84, 31, 104, 8)):
            crystal(g, x0, y0, a, ln, 4.4, FROST, .3)
        for x0, y0 in ((68, 15), (78, 27), (90, 6), (91, 38)):
            star(g, x0, y0, 2.6, WHITE if not dead else SOUL, 0, .8, n=6, inner=.3)
    else:
        P = along(38, 27 + t, 2); Q = spire(P, 12, 18)
        for a, ln, w in ((-48, 8, 3.6), (52, 8, 3.6), (-24, 10, 4), (28, 10, 4), (2, 13, 5)):
            crystal(g, *Q, a, ln, w, FROST, .2)
        b.arm(-1, BLACKC, (6.6, 32 + t), None, 5, elbow=(8.6, 26 + t)); g.part(g.ell(6.4, 33 + t, 2.2), GAUNT, "round")
        for a in (160, 184, 206):
            spike(g, 6.4, 34 + t, a, 5, 1.5, GAUNT, .3)     # the hand that's still his
        b.arm(1, BLACKC, (37, 27 + t), None, 5.4); icepad(); g.part(g.ell(38, 27 + t, 2.9), FROST, "round", bias=.4)
    return g.image()


SPRITES = {"Void Entity": void_entity, "Ghost Bride": bride, "Grave Caretaker": caretaker, "Ghost of Skuld": skuld, "Esben": esben}
