"""What the Elder dungeons' smaller monsters share: how a dungeon's module names its looks, and the bodies
several are built on (a snake, a bat, a beast on four legs, a ghost, a skeleton). A monster is a function of
its pose (0 standing, 1 and 2 its steps, 3 striking) that returns its picture, 48x48 or 80x80, twice as wide
for a strike that reaches; a thing that stands still is a function of nothing."""
import math

import numpy as np
from PIL import Image

from .colours import *  # noqa: F401,F403
from .kit import *  # noqa: F401,F403
from .kit import along, Man  # noqa: F401
from realm2.drawn.lands3 import slime, spider  # noqa: F401

HIDDEN = ("hidden",)


def flat(img, colour):
    """A picture's outline filled with one colour: a silhouette."""
    a = np.array(img)
    solid = a[..., 3] > 200
    a[solid] = tuple(int(colour[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
    a[~solid] = 0
    return Image.fromarray(a, "RGBA")


def W(fn, **kw):
    """A look that walks and strikes."""
    return ("walk", fn, tuple(sorted(kw.items())))


def S(fn, **kw):
    """A look that doesn't move."""
    return ("still", fn, tuple(sorted(kw.items())))


class Looks(dict):
    """{id without its "Elder ": (look, {AltTexture: look}, how many times finer its picture is, <Restless/>)}"""

    def put(self, names, look, alts=None, old=8, tall=None, restless=False):
        """old: the side of the picture it had. tall: how much taller than that one it stands."""
        cell = 80 if getattr(look[1], "big", False) else 48
        tall = tall or (1.35 if old == 8 else 1.15)
        for n in (names if isinstance(names, (list, tuple)) else [names]):
            self[n] = (look, alts or {}, round(cell / (old * tall), 3), restless)


def large(fn):
    """Marks a monster drawn 80x80."""
    fn.big = True
    return fn


def floor(g, x=24, w=12, y=45.4):
    g.shadow_on_floor(x, y, w, 1.8, 100)


# ---- a snake

def serpent(g, p, mat, belly=BELLY, k=1.0, eye="#ffd84c", hood=None, marks=None, mark="band", horns=None, rattle=False, crest=None, x=22.0, coils=2, fang=True):
    """A snake reared up over its coils, facing right. marks: a second material, in bands, diamonds or spots."""
    s, hit = (0, 1.6, -1.6, 0)[p], p == 3
    Y = lambda v: 45 - (45 - v) * k  # noqa: E731
    X = lambda v: x + (v - 22) * k  # noqa: E731
    floor(g, x, 16 * k)
    tail = [(X(36), Y(42)), (X(43 + s), Y(41)), (X(45 + s), Y(35)), (X(42), Y(31 + s))]
    g.part(g.limb(tail, [6 * k, 4.6 * k, 3 * k, .9]), mat, "round", bias=-.2)
    if rattle:
        for i in range(3):
            g.part(g.ell(X(42 - i * .9), Y(31 + s - i * 2.6), (2.4 - i * .4) * k, 1.8 * k), BONE, "round", bias=.3)
    for c in range(coils):     # its loops, from the floor up
        w, y = (17 - c * 4) * k, Y(40.4 - c * 6)
        g.part(g.ell(X(22 + c), y, w, 5.4 * k), mat, "round", bias=.1 + c * .15, gain=1.1)
        for j in range(-3, 4):
            bx = X(22 + c) + j * w * .27
            if marks and mark == "band" and j % 2 == 0:
                g.part(g.poly([(bx - 1.4 * k, y - 4 * k), (bx + 1.6 * k, y - 4.2 * k), (bx + 2.4 * k, y + 1 * k), (bx - 1 * k, y + 1 * k)]), marks, "bevel", bevel=1.4, bias=.2, line=False, shadow=False)
            elif marks and mark == "diamond" and j % 2 == 0:
                g.part(g.poly([(bx, y - 4.4 * k), (bx + 2.8 * k, y - 1.4 * k), (bx, y + 1.4 * k), (bx - 2.8 * k, y - 1.4 * k)]), marks, "bevel", bevel=1.2, bias=.2, line=False, shadow=False)
            elif marks and mark == "spot":
                g.part(g.ell(bx, y - 1.4 * k, 1.5 * k), marks, "round", bias=.3, line=False, shadow=False)
        g.crease([(X(22 + c) - w * .9, y + 3.6 * k), (X(22 + c), y + 5 * k), (X(22 + c) + w * .9, y + 3.6 * k)], -1)
    top = Y(43 - coils * 6.4)
    hx, hy = X(27 + s * .4 + hit * 9), Y(15 - hit * -4)
    neck = [(X(22), top), (X(14 + s * .5), Y(26)), (X(17 + s * .6 + hit * 5), Y(17 + hit * 2)), (hx - 3 * k, hy)]
    if hood:
        P = along(X(17 + s * .5 + hit * 4), Y(21), 8 + hit * 22)
        g.part(g.poly([P(-9 * k, 0), P(-4 * k, -10.6 * k), P(6 * k, -11.4 * k), P(11 * k, -2 * k), P(6 * k, 10.4 * k), P(-4 * k, 8.6 * k)], smooth=True), hood, "round", bias=0)
        g.part(g.ell(*P(3 * k, -6.6 * k), 2.4 * k), marks or belly, "round", bias=.6, line=False, shadow=False)
    if crest:
        for i in range(4):
            q = i / 3
            cx, cy = X(13 + 4 * q + s * .5 + hit * 4 * q), Y(28 - 13 * q)
            spike(g, cx, cy, -78 + 40 * q, 7 * k, 3 * k, crest, .2)
    g.part(g.limb(neck, [9 * k, 8 * k, 7 * k, 6.4 * k]), mat, "round", bias=.3, gain=1.1)
    g.part(g.limb([(a + 2 * k, b + .6 * k) for a, b in neck[:3]], [3.6 * k, 3.6 * k, 2.6 * k]), belly, "round", bias=.1, line=False, shadow=False)
    for a, b in ((16, 28), (17, 24), (18.6, 20)):
        g.crease([(X(a - 1 + s * .5 + hit * 2), Y(b)), (X(a + 2.4 + s * .5 + hit * 2), Y(b + .8))], -1, smooth=False)
    if horns:
        for d, b in ((-1.6, -.2), (1.4, .3)):
            spike(g, hx + d * k, hy - 4 * k, -24 + d * 10, 7 * k, 2.8 * k, horns, b, -1.4)
    j = 5.4 * k if hit else 0
    if hit:
        g.part(g.poly([(hx - 2 * k, hy), (hx + 8 * k, hy), (hx + 7 * k, hy + 3 * k + j), (hx, hy + 3 * k + j)]), CRIMSON, "flat", bias=-1.2)
    g.part(g.poly([(hx - 5 * k, hy + 1 * k), (hx + 1 * k, hy + 2 * k + j * .8), (hx + 8 * k, hy + 1.8 * k + j), (hx + 7 * k, hy + 4 * k + j), (hx, hy + 5 * k + j * .8), (hx - 5 * k, hy + 3.4 * k)]), belly, "bevel", bevel=1.2, bias=.1)
    g.part(g.poly([(hx - 6.4 * k, hy - .6 * k), (hx - 3.4 * k, hy - 5.4 * k), (hx + 2.6 * k, hy - 5.2 * k), (hx + 9 * k, hy - 1.4 * k), (hx + 9.4 * k, hy + 1.6 * k), (hx + 2 * k, hy + 2.4 * k), (hx - 5.4 * k, hy + 2.6 * k)], smooth=True), mat, "round", bias=.5, gain=1.1)
    if marks:
        g.part(g.poly([(hx - 5 * k, hy - 2 * k), (hx - 2 * k, hy - 4.6 * k), (hx + 1.4 * k, hy - 4.2 * k), (hx - 1 * k, hy - 2.8 * k)]), marks, "flat", bias=.3, line=False, shadow=False)
    g.part(g.ell(hx + 1.8 * k, hy - 1.8 * k, 2.1 * k, 1.7 * k), DARK, "flat", bias=-1, shadow=False)
    g.dots([(hx + 1.2 * k + i, hy - 2.2 * k) for i in range(2)] + [(hx + 1.2 * k + i, hy - 2.2 * k + 1) for i in range(2)], eye)
    g.px(hx + 1.2 * k + 1, hy - 2.2 * k, "#ffffff"); g.px(hx + 7.6 * k, hy - .8 * k, INK)
    if hit and fang:
        for fx in (3.4, 6.6):
            g.part(g.poly([(hx + (fx - 1) * k, hy + 2 * k), (hx + (fx + 1) * k, hy + 2 * k), (hx + fx * k, hy + 6.4 * k)]), BONE, "flat", bias=1.4, line=False, shadow=False)
    elif p != 2:
        g.stroke([(hx + 9 * k, hy + 2.4 * k), (hx + 13 * k, hy + 3 * k)], "#e83c50", smooth=False)
        g.dots([(hx + 13 * k + 1, hy + 2 * k), (hx + 13 * k + 1, hy + 4 * k)], "#e83c50")
    return hx, hy


# ---- a bat

def bat(g, p, fur, skin, bone, k=1.0, eye="#ff5a4c", ears=8.0, x=24.0, y=23.0, fangs=True, tail=None):
    """A bat on the wing, coming at you."""
    t = (0, -2.4, 2, 0)[p] * k
    up = (9, 13, -3, 12)[p] * k
    y += t
    for d in (-1, 1):
        batwing(g, x + d * 5 * k, y - 1, d, 19 * k, up, skin, bone, 3, 14 * k, .1 - .3 * (d < 0))
    if tail:
        g.part(g.poly([(x - 4 * k, y + 5 * k), (x + 4 * k, y + 5 * k), (x + 3 * k, y + 13 * k), (x, y + 10 * k), (x - 3 * k, y + 13 * k)]), tail, "bevel", bevel=1.6)
    g.part(g.ell(x, y + 2 * k, 6.4 * k, 7.4 * k), fur, "round", bias=0)
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1.4 * k, y - 6 * k), (x + d * 6.4 * k, y - (6 + ears) * k), (x + d * 6.6 * k, y - 3 * k)]), fur, "bevel", bevel=1.6, bias=.3)
        g.part(g.poly([(x + d * 3 * k, y - 6 * k), (x + d * 5.6 * k, y - (3 + ears) * k), (x + d * 5.4 * k, y - 4 * k)]), skin, "flat", bias=.2, line=False, shadow=False)
        spike(g, x + d * 3 * k, y + 8.4 * k, 180, 4 * k, 1.8 * k, bone, .2)
    g.part(g.ell(x, y - 3.4 * k, 6.6 * k, 5.6 * k), fur, "round", bias=.5, gain=1.1)
    w = 2 if k > .7 else 1
    lit(g, x - 3.6 * k, y - 4.6 * k, eye, w, w); lit(g, x + 1.8 * k, y - 4.6 * k, eye, w, w)
    if p == 3:
        mouth(g, x, y + .4 * k, 7.6 * k, 6 * k, 3)
    elif fangs:
        for d in (-1, 1):
            g.part(g.poly([(x + (d * 1.8 - 1) * k, y - .6 * k), (x + (d * 1.8 + 1) * k, y - .6 * k), (x + d * 1.8 * k, y + 2.4 * k)]), BONE, "flat", bias=1.4, shadow=False)
    return x, y


# ---- a beast on four legs

def beast(g, p, pelt, under, k=1.0, x=0.0, back=22.0, length=30.0, leg=7.0, paw=None, neck=None, tail=None, claws=None):
    """The body of something on four legs facing right; returns where its head goes. x: its rump."""
    s, hit = (0, 2.2, -2.2, 0)[p], p == 3
    x0, x1 = x + 8, x + 8 + length
    floor(g, (x0 + x1) / 2, length * .58)
    lift = 4 if hit else 0
    if tail:
        tail(g, x0 + 1, back + 3, s)
    for hx, d in ((x0 + 5, -1), (x1 - 5, 1)):      # the far legs
        g.part(g.limb([(hx + 2, back + 11), (hx + 3 + s * d + (hit and d > 0) * 6, 43 - (hit and d > 0) * 8)], [leg, leg * .7]), pelt, "round", bias=-.8)
    g.part(g.poly([(x0, back + 6), (x0 + 4, back + 1), (x0 + length * .45, back + 1), (x1 - 4, back - 1 - lift), (x1 + 2, back + 6 - lift), (x1 - 2, back + 14 - lift * .6), (x0 + length * .5, back + 14), (x0 + 3, back + 14)], smooth=True), pelt, "round", bias=0)
    g.part(g.poly([(x0 + 7, back + 13), (x0 + length * .6, back + 11), (x1 - 2, back + 10 - lift), (x1 - 4, back + 15 - lift), (x0 + length * .5, back + 16)]), under, "round", bias=0, line=False)
    for hx, d in ((x0 + 4, 1), (x1 - 4, -1)):
        up = hit and d < 0
        fx, fy = hx + s * d + up * 9, 42 - up * 9
        g.part(g.limb([(hx, back + 9 - lift * (d < 0)), (hx - 1 + s * d * .4 + up * 5, back + 15 - up * 2), (fx, fy)], [leg * 1.3, leg, leg * .7]), pelt, "round", bias=.2)
        g.part(g.poly([(fx - 2.8, fy - 1), (fx + 2.8, fy - 1), (fx + 5.4, fy + 3.6), (fx - 2.8, fy + 3.6)]), paw or pelt, "bevel", bevel=1.6, bias=.2)
        for q in (0, 2, 4):
            if claws:
                spike(g, fx + q, fy + 3, 120, 3, 1.6, claws, .4)
            else:
                g.px(fx + q, fy + 3, INK)
    return x1 + 1, back - 2 - lift


# ---- a ghost

def spook(g, p, mat, x=24.0, y=20.0, w=11.0, tail=22.0, tatters=4, bias=0.2, sway=1.0):
    """A ghost's body: a head and shoulders of mist, trailing off. Returns the middle of its face."""
    t, s = (0, -1.6, 1, 0)[p], (0, 1.8, -1.8, 3)[p] * sway
    y += t
    low = []
    for i in range(2 * tatters + 1):
        q = i / (2 * tatters)
        low.append((x + w - 2 * w * q - s * 1.6, y + tail - (6 if i % 2 else 0) + 2.4 * math.sin(i * 2.1 + p * 2)))
    g.part(g.poly([(x - w * .96, y + 4), (x - w * .84, y - 7), (x - w * .3, y - 12.4), (x + w * .4, y - 12.4), (x + w * .92, y - 6), (x + w * 1.02, y + 4), (x + w * 1.04 - s * .6, y + 13)] + low + [(x - w * 1.02 - s * .6, y + 13)], smooth=False), mat, "round", bias=bias, gain=1.05)
    for q in (-.5, .1, .55):
        g.crease([(x + q * w, y + 7), (x + q * w * 1.1 - s, y + tail - 7)], -1)
    return x + 1.6, y - 1


def hollow(g, x, y, eye=None, wide=0.0, gap=6.0):
    """A ghost's eyes and mouth: holes, a light in each if `eye`."""
    for d in (-1, 1):
        g.part(g.ell(x + d * gap / 2, y - 2, 2.1, 2.9), DARK, "flat", bias=-1, line=False, shadow=False)
        if eye:
            g.dots([(x + d * gap / 2 - .5, y - 2), (x + d * gap / 2 - .5, y - 1)], eye)
    g.part(g.ell(x, y + 4.4 + wide * .4, 2 + wide * .3, 1.8 + wide), DARK, "flat", bias=-1, line=False, shadow=False)


# ---- a skeleton

def bones(g, p, mat=OLDBONE, x=22.0, k=1.0, low=0.0, glow=False, rag=None):
    """A Man of bones: his legs, hips, spine and ribs. Arms, head and what he carries come after."""
    b = Man(g, p, x, k, low)
    for d in (-1, 1):
        fx = b.cx + d * 4.6 * k + (b.s if d < 0 else -b.s * .8)
        hip = (b.cx + d * 3 * k, b.hip)
        knee = ((hip[0] + fx) / 2 + 1.4, 37)
        g.part(g.limb([hip, knee], [2.8 * k, 2.4 * k], smooth=False), mat, "round", bias=.1 - .5 * (d < 0))
        g.part(g.limb([knee, (fx, 44)], [2.6 * k, 2.2 * k], smooth=False), mat, "round", bias=.1 - .5 * (d < 0))
        g.part(g.ell(*knee, 1.8 * k), mat, "round", bias=.4)
        g.part(g.poly([(fx - 2, 43), (fx + 2, 43), (fx + 5, 45.6), (fx - 2, 45.6)]), mat, "bevel", bevel=1, bias=.2)
    g.part(g.limb([(b.cx, b.hip), (b.cx + b.lean, b.sy)], 2.8 * k, smooth=False), mat, "round", bias=-.2)
    if rag:
        g.part(g.poly([(b.cx - 5.4 * k, b.hip - 2), (b.cx + 5.4 * k, b.hip - 2), (b.cx + 5.6 * k, b.hip + 6), (b.cx + 2, b.hip + 4), (b.cx, b.hip + 8), (b.cx - 2.4, b.hip + 4), (b.cx - 5 * k, b.hip + 7)]), rag, "bevel", bevel=1.6)
    else:
        g.part(g.poly([(b.cx - 5 * k, b.hip - 2), (b.cx + 5 * k, b.hip - 2), (b.cx + 2.6 * k, b.hip + 2.4), (b.cx - 2.6 * k, b.hip + 2.4)]), mat, "bevel", bevel=1.4)
    ribs(g, b.cx + b.lean, b.sy + 5, 12 * k, 12 * k, 4, mat, glow)
    return b


def bony(g, b, d, to, mat=OLDBONE, w=2.8, hand=True):
    """A skeleton's arm."""
    x0, y0 = b.cx + d * 7.4 * b.k + b.lean, b.sy - .6
    ex, ey = (x0 + to[0]) / 2 + d * 1.6 * (abs(to[0] - x0) < 7), (y0 + to[1]) / 2 + 1.8
    g.part(g.limb([(x0, y0), (ex, ey)], [w, w * .9], smooth=False), mat, "round", bias=.3 - .5 * (d < 0))
    g.part(g.limb([(ex, ey), to], [w * .9, w * .8], smooth=False), mat, "round", bias=.3 - .5 * (d < 0))
    g.part(g.ell(x0, y0, w * .8), mat, "round", bias=.5)
    g.part(g.ell(ex, ey, w * .62), mat, "round", bias=.4)
    if hand:
        g.part(g.ell(*to, w * .74), mat, "round", bias=.4)


def swipe(g, x, y, r, mat, a0=-60, a1=60, w=6.0, bias=.4):
    """The crescent a blade leaves, opening left, its middle at (x, y)."""
    out, inn = [], []
    for i in range(9):
        a = math.radians(a0 + (a1 - a0) * i / 8)
        q = math.sin(math.pi * i / 8)
        out.append((x + math.cos(a) * r, y + math.sin(a) * r))
        inn.append((x + math.cos(a) * (r - w * q), y + math.sin(a) * (r - w * q)))
    g.part(g.poly(out + inn[::-1]), mat, "bevel", bevel=2, bias=bias)
