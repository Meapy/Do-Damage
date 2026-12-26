"""The gods the camps call down, at 80x80, and Fenrir's pup."""
import math

from ice_tomb.dead import wolf

from .kit import *  # noqa: F401,F403
from .kit import along, Man, big
from .camps import pack_wolf

GREEN = ramp("#02140a", "#0a3c1c", "#187034", "#34a84c", "#80e474", "#e0ffc0")
LOKIHAIR = ramp("#06060a", "#14141c", "#262632", "#40404e", "#686878", "#a0a0b0")
FEL = ramp("#0c5020", "#28b03c", "#6cf04c", "#c4ff80", "#f4ffd8", "#ffffff")
TIME = ramp("#0c0a1c", "#24204a", "#403a78", "#6860a8", "#a098d8", "#e4e0ff")
STORM = ramp("#040c30", "#102c78", "#2058c0", "#4890f0", "#98ccff", "#f0fcff")
SUNLIT = ramp("#4c1c04", "#a85410", "#e89428", "#ffcc58", "#fff0a8", "#ffffff")
TOGA = ramp("#5c3c24", "#b88c5c", "#e8cc98", "#fff4d4", "#ffffff", "#ffffff")
MOON = ramp("#1c2450", "#5870b0", "#98b4e8", "#d4e8ff", "#ffffff", "#ffffff")
DUSKB = ramp("#060820", "#161c50", "#2a3888", "#4860c0", "#8ca4f0", "#e0ecff")
VOLT = ramp("#a85c04", "#f0a810", "#ffdc3c", "#fff490", "#ffffff", "#ffffff")
FENRIR = ramp("#050408", "#141118", "#28242e", "#444050", "#706c80", "#b4b0c4")
FENRIR_IN = ramp("#040306", "#0c0a10", "#1a1820", "#302c38", "#4c4858", "#7c788c")


def zigzag(g, pts, w=2.4, mat=VOLT):
    g.part(g.limb(pts, [w] * (len(pts) - 1) + [.6], smooth=False), mat, "round", bias=.2)


def loki(p):
    """Horns of gold, a cloak of green and a smile that means he already isn't there."""
    g = big(); b = Man(g, p, 24, .98, 2.5)
    s = b.s
    b.cape(GREEN, 17, 44, -.6)
    g.part(g.poly([(b.cx + 3, b.sy - 2), (b.cx + 9, b.sy - 2), (b.cx + 16 + s, 41), (b.cx + 11 + s, 45), (b.cx + 7, 41)]), GREEN, "bevel", bevel=2.6, bias=-.8)
    b.legs(DARK, GOLD, 5)
    b.torso(DARK, 7.6, 5.4, 1)
    g.part(g.poly([(b.cx - 6 + b.lean, b.sy - 3), (b.cx + 6 + b.lean, b.sy - 3), (b.cx + 2.4, 32), (b.cx + 5, 41), (b.cx, 44), (b.cx - 5, 41), (b.cx - 2.4, 32)]), GREEN, "bevel", bevel=2.2, bias=.1)
    for d in (-1, 1):
        g.stroke([(b.cx + d * 5.6 + b.lean, b.sy - 2), (b.cx + d * 2, 31), (b.cx + d * 4.6, 41), (b.cx, 43.4)], "#f0bc44", smooth=False)
    for y in (24, 27):
        g.part(g.poly([(b.cx - 3, y), (b.cx, y + 1.6), (b.cx + 3, y), (b.cx, y + 3)]), GOLD, "bevel", bevel=.7)
    b.belt(GOLD, GREEN, w=5.6)
    for d in (-1, 1):
        g.part(g.poly([(b.cx + d * 4 + b.lean, b.sy - 4.4), (b.cx + d * 12 + b.lean, b.sy - 6), (b.cx + d * 10 + b.lean, b.sy + 1), (b.cx + d * 6 + b.lean, b.sy + 1)]), GOLD, "bevel", bevel=1.4, bias=.1 - .4 * (d < 0))
    x, y = b.hx, b.hy + .6
    g.part(g.poly([(x - 6, y - 2), (x + 6, y - 2), (x + 7, y + 7), (x + 3, y + 6), (x - 3, y + 6), (x - 7.4, y + 8)]), LOKIHAIR, "bevel", bevel=1.6)
    b.head(SKIN, 4.8, 5.8)
    for d in (-1, 1):     # the horns
        g.part(g.limb([(x + d * 4, y - 4), (x + d * 10, y - 5.6), (x + d * 13.4, y - 10), (x + d * 10.6, y - 13)], [4.2, 3.6, 2.6, .7]), GOLD, "round", bias=.4 - .4 * (d > 0))
        for q in ((6, -5.2), (8.6, -5.6), (11, -7.4)):
            g.px(x + d * q[0], y + q[1], "#744610")
    g.part(g.poly([(x - 5.6, y - .6), (x - 5.4, y - 5), (x, y - 7.4), (x + 5.4, y - 5), (x + 5.6, y - .6), (x + 3.6, y - 2.2), (x + .6, y + 1.2), (x - 2.4, y - 2.2)]), GOLD, "bevel", bevel=1.4, bias=.3)
    g.part(g.ell(x + .4, y - 4, 1.3, 1.6), FEL, "round", bias=.3)
    lit(g, x - 2.6, y - .4, "#6cf04c", 2, 2); lit(g, x + 2.4, y - .4, "#6cf04c", 2, 2)
    g.stroke([(x - 1.8, y + 2.8), (x + .4, y + 4), (x + 3.4, y + 2)], "#38180e", smooth=False); g.px(x + 1.2, y + 3.2, "#ffffff")
    if p == 3:
        for d in (-1, 1):
            h = (b.cx + d * 15 + 2, b.sy - 3); b.arm(d, GREEN, h, SKIN, 4.6)
            g.halo(h[0], h[1] - 5, 7, "#6cf04c", 120); flame(g, h[0], h[1] - 1.6, 13, 8, d + 1, FEL, 3)
    else:
        h = b.at(-1, -5, 9); b.arm(-1, GREEN, h, SKIN, 4.6); flame(g, h[0] - .6, h[1] - 1, 8, 5, p, FEL, 2)
        h = b.at(1, 5, 8); blade(g, *h, 24, 13, 3, STEEL, GOLD, guard=2.6); b.arm(1, GREEN, h, SKIN, 4.6)
    return g.image()


def chronos(p):
    """The old one, a clock for a halo and the scythe that ends the count."""
    g = big(); b = Man(g, p, 21.5, 1.06, 4)
    x, y = b.hx, b.hy
    g.part(g.ring(x, y, 12.6, 2.4), GOLD, "round", bias=0)
    for k in range(12):
        P = along(x, y, k * 30); g.stroke([P(8.6, 0), P(10.4, 0)], "#ffe898" if k % 3 == 0 else "#bc8420", smooth=False)
    for a, ln in ((p * 40 - 30, 12), (p * 90 + 60, 10)):
        P = along(x, y, a); g.part(g.poly([P(0, -.8), P(ln * .8, -1), P(ln, 0), P(ln * .8, 1), P(0, .8)]), GOLD, "flat", bias=1)
    b.robe(TIME, 7.6, 14, bias=0, ragged=True)
    g.part(g.poly([(b.cx - 3 + b.lean, b.sy), (b.cx + 4 + b.lean, b.sy), (b.cx + 5, 43.4), (b.cx + .6, 45), (b.cx - 4, 43.4)]), TIME, "bevel", bevel=1.4, bias=1)
    for d, yy in ((-1, 41), (1, 41)):
        g.stroke([(b.cx - 13 * (d < 0) + 6 * (d > 0), yy + 1), (b.cx - 5 * (d < 0) + 13 * (d > 0), yy + 1)], "#f0bc44", smooth=False)
    h = b.at(-1, -3, 11); b.arm(-1, TIME, h, BONE, 6)
    hx, hy = h[0] - 1, h[1] - 2 - (p == 3) * 1
    for q in (-5, 5):     # his hourglass
        g.part(g.poly([(hx - 3.6, hy + q - .8), (hx + 3.6, hy + q - .8), (hx + 3.6, hy + q + .8), (hx - 3.6, hy + q + .8)]), GOLD, "bevel", bevel=.6)
    g.part(g.poly([(hx - 2.8, hy - 4), (hx + 2.8, hy - 4), (hx + .5, hy), (hx + 2.8, hy + 4), (hx - 2.8, hy + 4), (hx - .5, hy)]), GHOST, "bevel", bevel=.8, bias=.2)
    g.part(g.poly([(hx - 2, hy - 2.6 + p * .3), (hx + 2, hy - 2.6 + p * .3), (hx, hy)]), GOLD, "flat", bias=.8, line=False, shadow=False); g.part(g.poly([(hx - 2, hy + 3.6), (hx, hy + 2 - p * .3), (hx + 2, hy + 3.6)]), GOLD, "flat", bias=.8, line=False, shadow=False)
    g.part(g.poly([(x - 7, y + 7), (x - 7.4, y - 2), (x - 3, y - 7), (x + 1, y - 9), (x + 5, y - 7), (x + 8, y - 1), (x + 7.6, y + 7), (x, y + 10)]), TIME, "bevel", bevel=2.4, bias=.3)
    g.part(g.ell(x + .8, y + .6, 5, 5.6), DARK, "flat", bias=-1)
    eyes(g, x - 2.4, y - 1.6, "#ffc83c", 4.6, 3, 2)
    g.part(g.poly([(x - 4, y + 2), (x + .6, y + 1), (x + 5.4, y + 2), (x + 5, y + 10), (x + 2.6, y + 15), (x + .8, y + 19), (x - 1.6, y + 14), (x - 3.8, y + 9)]), WHITE, "bevel", bevel=2, bias=0)
    for q in (-1.6, 1, 3):
        g.crease([(x + q, y + 4), (x + q * .5 + .4, y + 14)], -1)
    tilt = 28 if p == 3 else 4
    sx, sy = b.cx + 16 + (p == 3), 25
    P = along(sx, sy, tilt)
    g.part(g.limb([P(-20, 0), P(0, .6), P(20, 0)], 1.9), WOOD, "round", bias=0)
    g.part(g.poly([P(17.6, 1.4), P(21, 1), P(23, -6), P(21, -14), P(15, -21), P(16.6, -13), P(16.6, -5)]), STEEL, "bevel", bevel=1.6, bias=.5)
    g.stroke([P(17, -3), P(17, -12), P(15.4, -19)], "#b88cff" if p != 3 else "#ffe898", smooth=False)
    g.part(g.ell(*P(19, .6), 2.4), GOLD, "round", bias=.2)
    b.arm(1, TIME, P(1, 0), BONE, 6)
    return g.image()


def raijin(p):
    """The thunder itself: a blue demon in a ring of drums."""
    g = big(); b = Man(g, p, 24, 1.16, 3.4)
    for k in range(7):     # the drums, joined in a ring
        a = -108 + k * 36
        P = along(24, 22 + b.t, a)
        Q = along(24, 22 + b.t, a + 36)
        if k < 6:
            g.part(g.limb([P(18.4, 0), Q(18.4, 0)], 1.6, smooth=False), GOLD, "round", bias=-.4)
    for k in range(7):
        P = along(24, 22 + b.t, -108 + k * 36); cx, cy = P(18.6, 0)
        g.part(g.ell(cx, cy, 4.6), RED, "round", bias=-.1); g.part(g.ell(cx, cy, 3.3), SAND, "round", bias=.4 + (p == 3 and k % 2) * .8, shadow=False)
        for q in range(3):
            T = along(cx, cy, q * 120 + p * 40); g.dots([T(1.4, 0)], "#142468")
    s = b.s
    b.legs(STORM, None, 6.6)
    for d in (-1, 1):
        x = b.cx + d * 5 + (s if d < 0 else -s * .8); g.part(g.poly([(x - 3, 40), (x + 3, 40), (x + 3, 42.4), (x - 3, 42.4)]), GOLD, "bevel", bevel=.8)
    b.torso(STORM, 8.4, 5.6, .1, 4)
    l = b.lean
    g.crease([(b.cx - 6 + l, b.sy + 5), (b.cx - 2 + l, b.sy + 6), (b.cx + l, b.sy + 4), (b.cx + 3 + l, b.sy + 6), (b.cx + 7 + l, b.sy + 5)], -1, smooth=False); g.crease([(b.cx + l, b.sy), (b.cx, b.hip - 3)], -1, smooth=False)
    for y in (27, 29.6):
        g.crease([(b.cx - 4, y + 2), (b.cx + 4, y + 2)], -1, smooth=False)
    g.part(g.poly([(b.cx - 7, 31), (b.cx + 7, 31), (b.cx + 9, 39), (b.cx + 4, 37.4), (b.cx + 1, 41), (b.cx - 3, 37.4), (b.cx - 9, 39)]), ORANGE, "bevel", bevel=1.6)
    for q in ((-6, 34), (-2, 35), (4, 34), (6, 36), (0, 38)):
        g.stroke([(b.cx + q[0], q[1]), (b.cx + q[0] + 1.4, q[1] + 1.2)], "#241408", smooth=False)
    b.belt(GOLD, BONE, y=31.4, w=6.4)
    g.part(g.limb([(b.cx - 9 + l, b.sy - 2), (b.cx - 14, b.sy + 6), (b.cx - 11, 34), (b.cx - 17 + s, 41)], [2, 2.4, 2, .8]), YELLOW, "round", bias=.1)
    x, y = b.hx, b.hy
    for a, ln in ((-96, 12), (-68, 13), (-40, 13), (-14, 12), (14, 12), (40, 13), (68, 13), (96, 12)):
        P = along(x, y - 1, a + p * 3); g.part(g.poly([P(3, -3.6), P(ln * .7, -2), P(ln, 1), P(3, 3.6)]), WHITE, "bevel", bevel=1.3, bias=.1 - .4 * (a > 0))
    b.head(STORM, 6, 6)
    for d in (-1, 1):
        spike(g, x + d * 3.6, y - 4, d * 22, 8, 3, GOLD, .3, -d * 1.6)
        g.part(g.poly([(x + d * 1.4, y - 1.6), (x + d * 6, y - 4), (x + d * 5, y - 1)]), WHITE, "flat", bias=.4)
    eyes(g, x - 3, y - 1, "#ffdc3c", 4.6, 3, 2)
    mouth(g, x + .4, y + 3.4, 7.4, 3.4 + 1.6 * (p == 3), 4)
    for d in (-1, 1):
        up = p == 3
        h = (b.cx + d * 15.4 + l * .4, b.sy - 7) if up else b.at(d, d * 5, 9)
        P = along(*h, d * (18 if up else 34)); g.part(g.limb([P(-3, 0), P(9, 0)], 1.8, smooth=False), WOOD, "round", bias=.3); g.part(g.ell(*P(9.6, 0), 2), RED, "round", bias=.4)
        b.arm(d, STORM, h, STORM, 6); cx, cy = (h[0] * .7 + (b.cx + d * 9) * .3, h[1] * .7 + b.sy * .3); g.part(g.ell(cx, cy, 2.8, 2.4), GOLD, "round", bias=.1)
        if up:
            zigzag(g, [P(11, 0), (h[0] + d * 6, h[1] + 4), (h[0] + d * 1, h[1] + 8), (h[0] + d * 6, h[1] + 16), (h[0] + d * 2, h[1] + 20), (h[0] + d * 5, h[1] + 28)])
    return g.image()


def apollo(p):
    """The sun, being polite about it."""
    g = big(); b = Man(g, p, 23, 1, 4.4)
    x, y = b.hx, b.hy
    n = 16
    for k in range(n):
        P = along(x, y + 1, k * 360 / n + p * 6); ln = (17 if k % 2 == 0 else 13.4) + (p == 3) * 1.4
        g.part(g.poly([P(9, -2), P(ln, 0), P(9, 2)]), FIRE if k % 2 else SUNLIT, "bevel", bevel=.9, bias=.3)
    g.part(g.ring(x, y + 1, 11.4, 2.6), SUNLIT, "round", bias=.4)
    g.part(g.ell(x, y + 1, 9), FIRE, "round", bias=1.2, shadow=False)
    b.cape(ORANGE, 15, 44, -.2)
    b.legs(SUNLIT, GOLD, 4.6)
    b.robe(TOGA, 7, 9.4, 41, bias=-.1)
    l = b.lean
    g.part(g.poly([(b.cx - 8 + l, b.sy - 4), (b.cx - 2 + l, b.sy - 4), (b.cx + 7, b.hip - 3), (b.cx + 9, 41), (b.cx + 5, 41), (b.cx + 2, b.hip)]), ORANGE, "bevel", bevel=1.8, bias=.3)
    g.stroke([(b.cx - 9, 40), (b.cx + 9, 40)], "#e89428", smooth=False)
    b.belt(GOLD, FIRE, w=5.8)
    g.part(g.limb([(x - 4.6, y - 1), (x - 6.4, y + 4), (x - 5, y + 8)], [4, 3.8, 1.4]), SUNLIT, "round", bias=.1); g.part(g.limb([(x + 4.6, y - 1), (x + 6.6, y + 4), (x + 5.6, y + 7)], [3.6, 3.2, 1.2]), SUNLIT, "round", bias=-.2)
    b.head(SKIN, 4.9, 5.6, .5)
    g.part(g.poly([(x - 5.4, y + .6), (x - 5.6, y - 4), (x - 2, y - 7), (x + 3, y - 6.8), (x + 6, y - 3.4), (x + 5.6, y + .4), (x + 3, y - 2.6), (x - 1, y - 2)]), SUNLIT, "bevel", bevel=1.6, bias=.2)
    for d in (-1, 1):
        for k in range(3):
            g.part(g.ell(x + d * (2.4 + k * 1.7), y - 4.6 + k * 1.3, 1.7, 1, d * (30 + k * 20)), LEAF, "round", bias=.6)
    lit(g, x - 1.8, y, "#e8701c", 2, 2); lit(g, x + 2.6, y, "#e8701c", 2, 2); g.stroke([(x - .2, y + 3.4), (x + 2, y + 3.2)], "#8c4c30", smooth=False)
    # the lyre
    h = b.at(-1, -3, 9)
    b.arm(-1, SKIN, h, None, 4.2)
    L = along(h[0] - 2, h[1] + 1, -12)
    for d in (-1, 1):
        g.part(g.limb([L(-4, d * 1), L(1, d * 4.6), L(7, d * 3), L(9.4, d * 4.6)], [2.4, 2, 1.8, 1]), GOLD, "round", bias=.2)
    g.part(g.limb([L(6.4, -4), L(6.4, 4)], 1.4, smooth=False), GOLD, "round", bias=.3)
    for q in (-1.4, 0, 1.4):
        g.stroke([L(-2, q), L(6, q)], "#ffffff", smooth=False)
    g.part(g.ell(*h, 1.9), SKIN, "round", bias=.4)
    h = (b.cx + 15, b.sy - 5) if p == 3 else b.at(1, 6, 3)
    r = 6 if p == 3 else 4
    g.halo(h[0] + .6, h[1] - r - 1, r * 2, "#ffc83c", 130)
    for k in range(8):
        P = along(h[0] + .6, h[1] - r - 1, k * 45 + p * 20); g.part(g.poly([P(r - 1, -1.4), P(r + 2.6, 0), P(r - 1, 1.4)]), FIRE, "flat", bias=.4)
    g.part(g.ell(h[0] + .6, h[1] - r - 1, r), FIRE, "round", bias=.6)
    b.arm(1, SKIN, h, SKIN, 4.2)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 7.4 + l, b.sy - 2.4, 3.4, 2.8), GOLD, "round", bias=.3 - .3 * (d < 0))
    return g.image()


def artemis(p):
    """The huntress: a crescent for a bow, and the moon at her back."""
    g = big(); b = Man(g, p, 21, .92, 2.4)
    x, y = b.hx, b.hy
    g.part(g.ring(x - 1, y + 2, 13, 5, a0=80, a1=290), MOON, "round", bias=-.2)
    g.part(g.limb([(x - 3, y - 1), (x - 9, y + 5), (x - 11 - b.s * .5, y + 14), (x - 8 - b.s, y + 22)], [6, 6.4, 5, .8]), MOON, "round", bias=-.1); g.crease([(x - 6, y + 2), (x - 9, y + 13)], -1)
    b.cape(DUSKB, 13, 43, -.5)
    b.legs(SKIN, DUSKB, 4.6)
    b.torso(DUSKB, 6.8, 4.4, .1)
    g.part(g.poly([(b.cx - 5.4, 29.6), (b.cx + 5.4, 29.6), (b.cx + 8.6 - b.s * .4, 38), (b.cx + 4, 36.6), (b.cx + 1, 39), (b.cx - 3, 36.6), (b.cx - 8 - b.s * .4, 38.4)]), DUSKB, "bevel", bevel=1.6, bias=.4)
    g.stroke([(b.cx - 5 + b.lean, b.sy - 2), (b.cx + b.lean, b.sy + 3), (b.cx + 5 + b.lean, b.sy - 2)], "#d4e8ff", smooth=False)
    b.belt(STEEL, MOON, y=29.6, w=5)
    for k in range(3):
        g.part(g.limb([(b.cx - 7 - k * 1.7, b.sy + 5), (b.cx - 10 - k * 1.8, b.sy - 6 + k)], 1.1, smooth=False), WOOD, "flat"); g.part(g.ell(b.cx - 10.4 - k * 1.8, b.sy - 6.6 + k, 1.2, 2), MOON, "round", bias=.2)
    b.head(SKIN, 4.7, 5.4, .5)
    g.part(g.poly([(x - 5.4, y + 2), (x - 5.6, y - 4), (x - 2, y - 6.8), (x + 3, y - 6.4), (x + 5.4, y - 3), (x + 5.2, y + 1.6), (x + 3.4, y - 2), (x - .6, y - 3), (x - 3, y + 1)]), MOON, "bevel", bevel=1.6, bias=.1)
    g.part(g.limb([(x - 1.6, y - 6.4), (x - .6, y - 4), (x + 2.6, y - 4), (x + 3.6, y - 6.6)], [.8, 1.6, 1.6, .8]), SKY, "round", bias=.6)
    lit(g, x - 1.2, y - .4, "#2a50d0", 2, 2); lit(g, x + 2.8, y - .4, "#2a50d0", 2, 2); g.stroke([(x + .8, y + 3), (x + 2.2, y + 3)], "#a04850", smooth=False)
    bx, cy = 37 + (p == 3), 22
    g.part(g.limb([(bx - 7, 1.4), (bx, 5), (bx + 4, 13), (bx + 3, 22), (bx + 4, 31), (bx, 39), (bx - 7, 42.6)], [.9, 2.4, 2.8, 2.2, 2.8, 2.4, .9]), MOON, "round", bias=.2)
    g.part(g.ell(bx + 3, cy, 2.2, 3), GOLD, "round", bias=.2)
    pull = 16 if p == 3 else bx - 6.4
    g.stroke([(bx - 6.6, 2), (pull, cy), (bx - 6.6, 42)], "#ffffff", smooth=False)
    if p == 3:
        g.halo(bx + 6, cy, 6, "#8cbcff", 160)
        g.part(g.limb([(15, cy), (bx + 5, cy)], 1.4, smooth=False), MOON, "round", bias=.6); g.part(g.poly([(bx + 3, cy - 3), (47.6, cy), (bx + 3, cy + 3), (bx + 5, cy)]), SKY, "bevel", bevel=1, bias=.6)
    b.arm(1, SKIN, (bx + 2.4, cy), SKIN, 3.8); g.part(g.limb([((b.cx + bx) / 2 + 6, cy - .4), (bx, cy)], 4.2, smooth=False), DUSKB, "round", bias=.4)
    b.arm(-1, SKIN, (pull + .6, cy) if p == 3 else b.at(-1, 5, 10), SKIN, 3.8, bias=.7)
    return g.image()


def fenrir(p):
    """The wolf that ate the sun, the gods' chain still round its neck."""
    g = big(); r = g.raw
    hit = p == 3
    x = 32 if hit else 37
    r.shadow_on_floor(x + 1, 76, 29, 3, 110)
    wolf(r, x, 47, 1.36, p if p < 3 else 0, FENRIR, FENRIR_IN, "#ff2c24", hit)
    s = (0, 1, -1, 3)[p]
    for k in range(5):     # the gods' chain, snapped off at the chest
        r.part(r.ell(x + 11 + k * 2.6, 40 + k * 4.4, 2.8, 2.2, 60), STEEL if k % 2 else GOLD, "round", bias=.2)
    for k in range(4):
        r.part(r.ell(x + 22 + s * k * .5, 62 + k * 3.6, 2, 2.5), GOLD if k % 2 else STEEL, "round", bias=.2)
    for q in ([(x - 19, 43), (x - 15, 49), (x - 17, 54)], [(x - 7, 39), (x - 5, 46)]):
        r.stroke(q, "#ff5c34", smooth=False); r.stroke([(u + 1, v) for u, v in q], "#640e18", smooth=False)
    return g.image()


def fenrir_pup(p):
    return pack_wolf(p, FENRIR, FENRIR_IN, "#ff2c24", .74)


SPRITES = {
    "Trickster Loki": loki, "Loki Illusion": loki, "Chronos": chronos, "Raijin": raijin, "Apollo": apollo, "Huntress Artemis": artemis,
    "Fenrir": fenrir, "Fenrir Pup": fenrir_pup,
}
