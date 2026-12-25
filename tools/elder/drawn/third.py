"""The Shatters' three, the Lost Halls' Colossus and the cult's Malus."""
import math

import numpy as np
from PIL import Image

from .kit import *  # noqa: F401,F403
from .kit import along, Man

SENT = ramp("#0e0c0c", "#34302c", "#5e5850", "#8c8478", "#bcb4a0", "#ece4d0")
CLOAK = ramp("#140a06", "#3c2010", "#643818", "#905428", "#c08048", "#ecbc84")
STATUE = ramp("#101218", "#343a46", "#5c6472", "#8a929e", "#bcc4cc", "#f0f4f8")
DUSK = ramp("#08041c", "#1a0e40", "#321c6c", "#5434a0", "#8864d8", "#d4c0ff")
KINGROBE = ramp("#02120e", "#06302a", "#0c5444", "#1c7c60", "#4cb08c", "#b0f0d0")
MARBLE = ramp("#1c1e2c", "#5c6078", "#9498b0", "#c8ccdc", "#f0f2fa", "#ffffff")
INLAY = ramp("#402004", "#a06010", "#f0a81c", "#ffdc50", "#fff4a8", "#ffffff")
INLAYOFF = ramp("#100c14", "#282430", "#403a48", "#5c5464", "#7c7484", "#a8a0b0")
VOIDING = ramp("#0c0024", "#3c0868", "#8c10a0", "#ec1c94", "#ff84c4", "#ffffff")
CULT = ramp("#08060c", "#1a1420", "#2e2236", "#46344e", "#6c5474", "#a890b0")
CULTRED = ramp("#24020c", "#64081c", "#a41030", "#e42444", "#ff7484", "#ffd4d8")


def sentinel(p, dead=False, state=0):
    """The Bridge Sentinel: the bridge's own stone under a rotted cloak, a bull's horns, a sword as long as
    he is. States 1 and 2: standing guard, then waking."""
    wide = p == 3
    g = Look(wide, [(SENT, ASH), (CLOAK, SHROUD), (GOLD, VERD), (STEEL, OLDBONE), (MOSS, ROT), (BONE, OLDBONE), (SKY, SOUL)] if dead else None)
    b = Man(g, p, 21, 1.3, 2 + (2 if state == 1 else 0))
    t, l, s = b.t, b.lean, b.s
    b.cape(CLOAK, 17, 44)
    for d in (-1, 1):
        x = b.cx + d * 6.6 + (s if d < 0 else -s)
        g.part(g.limb([(b.cx + d * 4.6, 32), (x, 41)], [8.4, 7.4], smooth=False), SENT, "bevel", bevel=2.4, bias=.1 - .4 * (d < 0))
        g.part(g.poly([(x - 4, 36), (x + 4, 36), (x + 4.4, 41), (x + 7, 43), (x + 7, 45.8), (x - 4.4, 45.8)]), SENT, "bevel", bevel=1.8, bias=.4 - .4 * (d < 0))
    g.part(g.poly([(b.cx - 11 + l, b.sy - 2), (b.cx + 11 + l, b.sy - 2), (b.cx + 11 + l * .6, 28 + t), (b.cx + 8, 35), (b.cx - 8, 35), (b.cx - 11 + l * .6, 28 + t)]), SENT, "bevel", bevel=3, bias=.2)
    for a in ([(-8, 6), (-2, 8), (-1, 13)], [(3, 5), (7, 9), (6, 14)], [(-1, 8), (4, 10)]):     # its courses
        g.crease([(b.cx + x + l * .7, b.sy + y) for x, y in a], -2, smooth=False)
    if dead:
        crack(g, [(b.cx - 4 + l, b.sy + 3), (b.cx - 1 + l, b.sy + 8), (b.cx - 3, b.sy + 14)])
    rags(g, [(b.cx - 8, 32), (b.cx + 8, 32), (b.cx + 9 - s * .4, 41), (b.cx - 9 - s * .4, 41)], CLOAK, 3.4, 4, .1, 2)
    g.part(g.poly([(b.cx - 9, 31), (b.cx + 9, 31), (b.cx + 9, 34), (b.cx - 9, 34)]), LEATHER if not dead else SHROUD, "bevel", bevel=1)
    g.part(g.ell(b.cx, 32.6, 2.6), GOLD, "round", bias=.3)
    # the hood, and nobody's face
    x, y = b.hx, b.hy + 1
    for d in (-1, 1):
        g.part(g.limb([(x + d * 5, y - 3), (x + d * 11, y - 3.6), (x + d * 14, y - 8), (x + d * 12.4, y - 12.4)], [5, 4.4, 3, .8]), BONE, "round", bias=.3)
        g.part(g.ell(x + d * 7.6, y - 3.4, 2, 3), GOLD, "round", bias=.1)
    b.hood(CLOAK, DARK, 4.4, .3)
    lit_ = state != 1
    for d in (-1, 1):
        if lit_:
            g.dots([(x + d * 2.4 + 1, y + .2), (x + d * 2.4 + 2, y + .2), (x + d * 2.4 + 1, y + 1)], SOULEYE if dead else "#7ecbf4"); g.px(x + d * 2.4 + 1.2, y + .2, "#ffffff")
    if dead:
        soulfire(g, x, y - 5, 6, 8, p, 3)
    # pauldrons: broken battlements, mossed
    def pauldron(d):
        px, py = b.cx + d * 12 + l, b.sy - .6
        g.part(g.poly([(px - 6, py - 3), (px - 3, py - 3), (px - 3, py - 5.4), (px + .6, py - 5.4), (px + .6, py - 3), (px + 3, py - 3), (px + 3, py - 4.6), (px + 6, py - 4.6), (px + 6, py + 4), (px - 6, py + 4)]), SENT, "bevel", bevel=1.8, bias=.5 - .4 * (d < 0))
        g.part(g.ell(px - d * 1, py - 2.6, 3.4, 1.6), MOSS, "round", bias=.4)
        g.part(g.limb([(px + d * 3, py - 2), (px + d * 3.6, py + 3), (px + d * 2.6, py + 6)], [1.6, 1.3, .8]), MOSS, "round", bias=.1)
    if wide:
        b.arm(-1, SENT, (30, 26), SENT, 6.4); pauldron(-1)
        blade(g, 44, 22, 78, 34, 8.4, STEEL, GOLD, guard=6.4)
        b.arm(1, SENT, (42, 23), SENT, 6.6); pauldron(1)
        g.stroke([(52, 21), (76, 16)], "#7ecbf4" if not dead else SOULEYE)
        m = SOUL if dead else SKY
        g.part(g.poly([(54, 2), (72, 2), (88, 11), (94, 25), (88, 42), (84, 30), (78, 18), (68, 9)], smooth=True), m, "bevel", bevel=3, bias=.3)
        g.stroke([(58, 2.6), (74, 4.6), (87, 14), (91, 27)], "#ffffff", 220)
        for u, v, r in ((62, 36, 3), (72, 40, 3.8), (80, 36, 2.4), (68, 31, 2)):
            g.part(g.poly([(u - r, v), (u - r * .2, v - r), (u + r, v - r * .3), (u + r * .5, v + r)]), SENT, "bevel", bevel=1, bias=.3)
    else:     # both hands on the pommel, the point in the floor
        y0 = 24 + t + (1.6 if state == 1 else 0)
        blade(g, 33, y0 + 1, 180, 20, 8.4, STEEL, GOLD, guard=6.4)
        g.crease([(33, y0 + 5), (33, 43)], 1, smooth=False)
        if dead or state != 1:
            for q in (27, 31, 35, 38.6):
                g.px(33, q, SOULEYE if dead else "#7ecbf4")
        b.arm(-1, SENT, (31, y0 - .6), SENT, 6.4); pauldron(-1)
        b.arm(1, SENT, (35, y0 - 1), SENT, 6.4); pauldron(1)
    return g.image()


def archmage(p, dead=False, state=0):
    """The Twilight Archmage: a star chart for a robe, day in one hand and night in the other. State 0: still
    a statue; 1: awake; 2: only the ghost of him."""
    wide = p == 3 and state != 0
    p = 0 if state == 0 else p
    swap = []
    if state == 0:
        swap = [(m, STATUE if not dead else ASH) for m in (DUSK, GOLD, FIRE, SKY, ORANGE, SKIN, WHITE, WOOD, NAVY, VIOLET)]
    elif state == 2:
        swap = [(DUSK, SPECTRE), (NAVY, SPECTRE), (GOLD, GHOST), (WHITE, GHOST), (WOOD, SPECTRE), (SKIN, GHOST), (VIOLET, SPECTRE)] if not dead else [(DUSK, SOUL), (NAVY, SOUL), (GOLD, OLDBONE), (WHITE, OLDBONE), (WOOD, SOUL), (SKIN, OLDBONE), (FIRE, SOUL), (VIOLET, SOUL)]
    elif dead:
        swap = [(DUSK, SHROUD), (NAVY, ASH), (GOLD, VERD), (WHITE, OLDBONE), (SKIN, OLDBONE), (WOOD, OLDBONE), (FIRE, SOUL), (VIOLET, SHROUD)]
    g = Look(wide, swap)
    b = Man(g, p, 23, 1.04, 2)
    t, l, s = b.t, b.lean, b.s
    float_ = state != 0
    if state == 2:
        soulfire(g, b.cx - s, 45, 8, 16, p, 5) if dead else flame(g, b.cx - s, 45, 8, 16, p, SPECTRE, 5)
    # the robe: dusk above, night below
    b.robe(DUSK, 8.6, 14.4, 44.6 if not float_ else 42.6, .1, ragged=state == 2 or dead)
    g.part(g.poly([(b.cx - 3 + l * .5, 24 + t), (b.cx + 3.4 + l * .5, 24 + t), (b.cx + 5 - s * .4, 43), (b.cx - 5 - s * .4, 43)]), NAVY, "bevel", bevel=1.4, bias=.1)
    for y0, r in ((29, 1.6), (34, 2.2), (39, 1.5)):
        star(g, b.cx + .4 - s * (y0 - 28) * .03, y0 + t * .4, r + .8, GOLD, 0, .7)
    for u, v in ((-9, 30), (-11, 37), (9, 32), (11, 39), (-7, 34), (8, 26)):
        if state:
            g.px(b.cx + u, v, "#ffffff" if state == 1 else "#b8ffe0")
    g.part(g.poly([(b.cx - 15, 40.6 + .4 * t), (b.cx + 15, 40.6 + .4 * t), (b.cx + 15.4, 43), (b.cx - 15.4, 43)]), GOLD, "bevel", bevel=.9, bias=.1) if state != 2 and not dead else None
    g.part(g.poly([(b.cx - 7, 28), (b.cx + 7, 28), (b.cx + 7, 30.6), (b.cx - 7, 30.6)]), GOLD, "bevel", bevel=.9, bias=.3)
    # a mantle with the sun on one side, the moon on the other
    g.part(g.poly([(b.cx - 11 + l, b.sy - 1), (b.cx + l, b.sy - 4), (b.cx + 11 + l, b.sy - 1), (b.cx + 10 + l, b.sy + 5), (b.cx + l, b.sy + 8), (b.cx - 10 + l, b.sy + 5)], smooth=True), VIOLET, "bevel", bevel=2, bias=.2)
    star(g, b.cx - 7 + l, b.sy + 2.4, 3, ORANGE if state == 1 and not dead else GOLD, 0, .7, n=8, inner=.6)
    g.part(g.ring(b.cx + 7 + l, b.sy + 2.4, 2.6, 1.3, a0=40, a1=300), SKY if state == 1 else GOLD, "round", bias=.6)
    x, y = b.hx, b.hy
    # the head, bearded
    if dead and state:
        skullhead(g, x, y, 5.8, open=2.4 if wide else 0)
    else:
        b.head(SKIN, 5.4, 5.8)
    for k, (dx, ln) in enumerate(((-3.6, 8), (4.4, 8), (-1.6, 12), (2.6, 12), (.6, 15)) if not (dead and state) else ((-3, 10), (3.6, 9), (.4, 13))):
        g.part(g.limb([(x + dx, y + (3 if not (dead and state) else 6)), (x + dx * 1.1, y + 3 + ln * .5), (x + dx * .6 + math.sin(p * 2 + k) * .8, y + 3 + ln)], [4, 3.4, 1]), WHITE, "round", bias=-.1 + .1 * k)
    # the hat: a tall one, bent, stars round it
    y -= 1.8
    g.part(g.poly([(x - 6.4, y - 3), (x - 4, y - 10), (x - 1, y - 12.6 + t * .3), (x + 5.6, y - 13), (x + 2.6, y - 9.6), (x + 6.6, y - 3)], smooth=False), DUSK, "bevel", bevel=2.4, bias=.2)
    g.part(g.ell(x, y - 3, 11.4, 3), DUSK, "round", bias=.5); g.part(g.poly([(x - 6.4, y - 5.6), (x + 6.4, y - 5.6), (x + 6.8, y - 3.6), (x - 6.8, y - 3.6)]), GOLD, "bevel", bevel=.8, bias=.3)
    star(g, x + .6, y - 7.4, 2.4, GOLD, 0, .8)
    y += 1.8
    if not (dead and state):
        g.part(g.poly([(x - 4.4, y - 2), (x + 5.6, y - 2), (x + 5, y + 2.4), (x + 1.6, y + 1.4), (x - .4, y + 1.4), (x - 4, y + 2.4)]), SKIN, "flat", bias=-.6, shadow=False)
        for d in (-1, 1):
            if state == 0:
                g.stroke([(x + d * 2.4, y + .4), (x + d * 2.4 + 1.6, y + .4)], "#101218", smooth=False)
            else:
                c = ("#fc7c14" if d < 0 else "#3f94d0") if state == 1 else "#ffffff"
                g.dots([(x + d * 2.4 + i, y + j) for i in (0, 1) for j in (-.4, .4)], c); g.px(x + d * 2.4 + 1, y - .4, "#ffffff")
    # hands: day and night
    if wide:
        b.arm(-1, DUSK, (8, 20), SKIN, 5.8)
        b.arm(1, DUSK, (46, 21), SKIN, 5.8)
        hot, cold = (SOUL, OLDBONE) if dead or state == 2 else (FIRE, SKY)
        if state == 2 and not dead:
            hot, cold = SPECTRE, GHOST
        flame(g, 8, 19, 10, 9, p, hot, 3) if hot is not SOUL else soulfire(g, 8, 19, 10, 9, p, 3)
        g.part(g.poly([(50, 21), (62, 12), (76, 7), (92, 10), (84, 15), (94, 20), (78, 21)], smooth=False), hot, "bevel", bevel=4, bias=.3)
        g.part(g.poly([(50, 23), (62, 31), (74, 37), (91, 36), (82, 31), (94, 25), (78, 22)], smooth=False), cold, "bevel", bevel=4, bias=.3)
        g.stroke([(52, 22), (66, 21), (80, 22), (92, 22.4)], "#ffffff", smooth=False)
        star(g, 71, 22, 5.6, GOLD if not dead else SOUL, 20, 1.2)
    else:
        if state == 0:     # folded over a staff
            staff(g, 23, 44, 0, 27, 0, 2.6, GOLD)
            b.arm(-1, DUSK, (22, 26), SKIN, 5.8); b.arm(1, DUSK, (24, 29), SKIN, 5.8)
        else:
            up = (0, -1.4, .8)[p]
            b.arm(-1, DUSK, (7, 25 + up), SKIN, 5.8); b.arm(1, DUSK, (39, 25 - up), SKIN, 5.8)
            if state == 2 or dead:
                m = SOUL if dead else SPECTRE
                (soulfire(g, 7, 24 + up, 10, 8, p, 3), soulfire(g, 39, 24 - up, 10, 8, p + 1, 3)) if dead else (flame(g, 7, 24 + up, 10, 8, p, m), flame(g, 39, 24 - up, 10, 8, p + 1, m))
            else:
                flame(g, 7, 24 + up, 11, 9, p, FIRE, 3)
                for a in (-34, 0, 34):
                    crystal(g, 39, 22.4 - up, a, 9 - abs(a) * .06, 3.4, SKY, .3)
    return g.image()


def king(p, dead=False, state=0):
    """The Forgotten King: a robe of state with nobody left in it but the crown and two red lights. State 1:
    not even those."""
    wide = p == 3
    g = Look(wide, [(KINGROBE, SHROUD), (GOLD, VERD), (YELLOW, VERD), (CRIMSON, SOUL), (STEEL, OLDBONE), (NAVY, ASH)] if dead else None)
    t, s = (0, -1, .6, 0)[p], (0, 1.4, -1.4, 0)[p]
    cx, l = 24, 1.6 if wide else 0
    g.shadow_on_floor(cx, 45.6, 19, 2.2, 130)
    # a train like a hill
    g.part(g.poly([(cx - 12 + l, 17 + t), (cx + 12 + l, 17 + t), (cx + 17, 30 + t), (cx + 21 - s, 44.6), (cx + 13 - s, 42.6), (cx + 6 - s, 45.4), (cx - 1 - s, 43), (cx - 8 - s, 45.4), (cx - 14 - s, 42.4), (cx - 21 - s, 44.6), (cx - 17, 30 + t)]), KINGROBE, "bevel", bevel=4.6, bias=-.1)
    for q in (-13, -8.6, 9.4, 14):
        g.crease([(cx + q * .6 + l, 24 + t), (cx + q * 1.24 - s, 42)], -1); g.crease([(cx + q * .6 + 1.4 + l, 25 + t), (cx + q * 1.24 + 1.4 - s, 41)], 1)
    # the dark in the middle of it, between two bands of gold
    g.part(g.poly([(cx - 5 + l, 18 + t), (cx + 5 + l, 18 + t), (cx + 7 - s * .6, 43), (cx - s * .6, 44.4), (cx - 7 - s * .6, 43)]), DARK, "flat", bias=-1)
    if dead:
        ribs(g, cx + l * .8, 28 + t, 10, 13, 5)
    else:
        for q in ((-2, 24), (1.6, 29), (-1, 34), (2, 38)):
            g.px(cx + q[0], q[1] + t, "#1c7c60")
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 4 + l, 17 + t), (cx + d * 8 + l, 17 + t), (cx + d * 10.4 - s * .6, 43.4), (cx + d * 6.4 - s * .6, 43.8)]), GOLD, "bevel", bevel=1.3, bias=.2 - .3 * (d < 0))
        for y in (22, 27, 32, 37):
            g.part(g.ell(cx + d * (6.2 + (y - 18) * .1) + l * .6, y + t, 1.3), CRIMSON, "round", bias=.7)
    # great shoulders
    for d in (-1, 1):
        px, py = cx + d * 13 + l, 18 + t
        for k, (dx, w) in enumerate(((0, 9), (d * 2, 7), (d * 3.4, 5))):
            g.part(g.poly([(px + dx - w, py - 1 - k * 2.6), (px + dx, py - 4.4 - k * 2.6), (px + dx + w, py - 1 - k * 2.6), (px + dx + w * .7, py + 5 - k * 2.6), (px + dx - w * .7, py + 5 - k * 2.6)], smooth=True), KINGROBE if k == 1 else GOLD, "bevel", bevel=1.6, bias=.2 + .1 * k - .3 * (d < 0))
        spike(g, px + d * 5, py - 6, d * 38, 9, 3, YELLOW, .3)
    # a collar and the head that isn't there
    x, y = cx + l * 1.4, 13 + t
    g.part(g.poly([(x - 9, y + 5), (x - 8, y - 3), (x - 4, y + 5), (x + 4, y + 5), (x + 8, y - 3), (x + 9, y + 5), (x + 5, y + 9), (x - 5, y + 9)]), GOLD, "bevel", bevel=1.4, bias=.2)
    if dead:
        skullhead(g, x, y, 6.6, open=2.8 if wide else 0, eye=SOULEYE if state != 1 else "#181824")
    else:
        g.part(g.poly([(x - 6, y - 5), (x + 6, y - 5), (x + 6.4, y + 1), (x + 3, y + 7.4), (x - 3, y + 7.4), (x - 6.4, y + 1)]), DARK, "bevel", bevel=2, bias=-.4)
        g.part(g.poly([(x - 6.6, y - 4), (x - 4.4, y - 4), (x - 4.6, y + 1), (x - 2.4, y + 6), (x - 4, y + 7), (x - 7, y + 1)]), GOLD, "bevel", bevel=1, bias=0); g.part(g.poly([(x + 6.6, y - 4), (x + 4.4, y - 4), (x + 4.6, y + 1), (x + 2.4, y + 6), (x + 4, y + 7), (x + 7, y + 1)]), GOLD, "bevel", bevel=1, bias=.3)
        if state != 1:
            for d in (-1, 1):
                g.part(g.poly([(x + d * 1, y + .8), (x + d * 4.2, y - 1.6), (x + d * 3.6, y + 1.2)]), CRIMSON, "flat", bias=1, line=False, shadow=False); g.dots([(x + d * 2.4, y), (x + d * 2.4 + 1, y)], "#ff4040"); g.px(x + d * 2.4, y, "#ffd0c0")
    # the crown: five towers
    g.part(g.poly([(x - 9, y - 4), (x + 9, y - 4), (x + 9.6, y - 7.4), (x - 9.6, y - 7.4)]), YELLOW, "bevel", bevel=1.1, bias=.1)
    for k, dx in enumerate((-8.4, -4.2, 0, 4.2, 8.4)):
        h = (5, 4, 6.6, 4, 5)[k]
        g.part(g.poly([(x + dx * 1.04 - 1.9, y - 7), (x + dx * 1.14 - 1.5, y - 7 - h), (x + dx * 1.2, y - 8.4 - h), (x + dx * 1.14 + 1.5, y - 7 - h), (x + dx * 1.04 + 1.9, y - 7)]), YELLOW, "bevel", bevel=1.1, bias=.4)
        g.part(g.ell(x + dx * 1.04, y - 5.8, 1.2), CRIMSON, "round", bias=.8)
    if dead:
        soulfire(g, x, y - 7, 6, 10, p, 3)
    # sleeves with hands of iron
    if wide:
        g.part(g.poly([(cx + 13, 18), (cx + 20, 18), (47, 19), (47, 28), (38, 31), (cx + 14, 27)]), KINGROBE, "bevel", bevel=2.6, bias=.3); g.part(g.poly([(44, 18), (48, 18), (48, 29), (44, 30)]), GOLD, "bevel", bevel=1.1, bias=.2)
        g.part(g.ell(50, 23.4, 3), STEEL, "round", bias=.3)
        for a in (62, 90, 118):
            spike(g, 51, 23.4, a, 5.6, 2, STEEL, .5)
        m, n = (SOUL, OLDBONE) if dead else (CRIMSON, YELLOW)
        for k, (u, v, a, ln) in enumerate(((62, 23, 90, 26), (60, 12, 74, 24), (60, 35, 106, 24))):     # the court's swords
            blade(g, u, v, a, ln, 4.4, STEEL, YELLOW if not dead else VERD, guard=3.4)
        g.part(g.ring(56, 23.4, 15, 1.8, a0=-60, a1=60), m, "round", bias=.6)
    else:
        for d in (-1, 1):
            q = s * d * .6
            g.part(g.poly([(cx + d * 13, 20 + t), (cx + d * 18.4, 21 + t), (cx + d * 20.6, 31 + t + q), (cx + d * 12.4, 33 + t + q)]), KINGROBE, "bevel", bevel=2.4, bias=.3 - .4 * (d < 0)); g.part(g.poly([(cx + d * 21, 29.6 + t + q), (cx + d * 12, 31.6 + t + q), (cx + d * 12, 34.4 + t + q), (cx + d * 21.4, 32.4 + t + q)]), GOLD, "bevel", bevel=1, bias=.2)
            g.part(g.ell(cx + d * 16.6, 35 + t + q, 2.8), STEEL, "round", bias=.2)
            for a in (150, 180, 210):
                spike(g, cx + d * 16.6, 36 + t + q, a, 5, 1.8, STEEL, .5)
    if wide:
        g.part(g.poly([(cx - 13, 20), (cx - 19, 20), (cx - 22, 29), (cx - 14, 32)]), KINGROBE, "bevel", bevel=2.4, bias=-.1)
        g.part(g.poly([(cx - 22.6, 28), (cx - 13, 31), (cx - 13, 33.6), (cx - 22.6, 31)]), GOLD, "bevel", bevel=1); g.part(g.ell(cx - 18, 34, 2.8), STEEL, "round", bias=.1)
    return g.image()


def colossus(p, dead=False, state=0):
    """The Marble Colossus: a temple's worth of marble that walks, inlaid with gold. States 1 to 4: the
    inlay going from dark to lit; 5 to 8: the void taking it a seam at a time."""
    wide = p == 3
    voided = max(0, state - 4)
    # inlays by part: chest, arms, legs, face
    def inl(k):
        if dead:
            return VOIDING if voided > k else SOUL
        if voided > k:
            return VOIDING
        if 1 <= state <= 4:
            return INLAY if k < state - 1 or state == 4 else INLAYOFF
        return INLAY
    g = Look(wide, [(MARBLE, OLDBONE)] if dead else None)
    if voided >= 4:
        g = Look(wide, [(MARBLE, ASH if dead else DUSK)])
    t, s = (0, .8, 0, 0)[p], (0, 1.8, -1.8, 0)[p]
    cx, l = 23, 2 if wide else 0
    g.shadow_on_floor(cx, 45.8, 20, 2.2, 140)
    hot = "#ffffff"
    for d in (-1, 1):     # legs like column drums
        x = cx + d * 8 + (s if d < 0 else -s) * .6
        lift = 1.6 * ((p == 1 and d > 0) or (p == 2 and d < 0))
        g.part(g.poly([(x - 5, 31), (x + 5, 31), (x + 6, 40 - lift), (x - 6, 40 - lift)]), MARBLE, "round", bias=.1 - .4 * (d < 0))
        for q in (-2.4, 0, 2.4):
            g.crease([(x + q, 32), (x + q * 1.2, 39 - lift)], -1, smooth=False)
        g.part(g.poly([(x - 7, 38.6 - lift), (x + 7, 38.6 - lift), (x + 8.4, 45.8 - lift), (x - 8.4, 45.8 - lift)]), MARBLE, "bevel", bevel=2, bias=.4 - .4 * (d < 0))
        g.part(g.poly([(x - 7, 39.4 - lift), (x + 7, 39.4 - lift), (x + 7.2, 41.4 - lift), (x - 7.2, 41.4 - lift)]), inl(2), "bevel", bevel=.8, bias=.3)
    g.part(g.poly([(cx - 9, 28 + t), (cx + 9, 28 + t), (cx + 8, 35), (cx, 38.6), (cx - 8, 35)]), MARBLE, "bevel", bevel=2, bias=-.1)
    g.part(g.poly([(cx - 9.6, 28 + t), (cx + 9.6, 28 + t), (cx + 9, 31 + t), (cx - 9, 31 + t)]), inl(0), "bevel", bevel=1, bias=.1)
    # the chest: a pediment
    g.part(g.poly([(cx - 15 + l, 14 + t), (cx + 15 + l, 14 + t), (cx + 14 + l * .7, 22 + t), (cx + 9, 29 + t), (cx - 9, 29 + t), (cx - 14 + l * .7, 22 + t)]), MARBLE, "bevel", bevel=3.4, bias=.3)
    m = inl(0)
    g.part(g.poly([(cx - 9 + l, 17 + t), (cx - 6 + l, 17 + t), (cx + l, 23 + t), (cx + 6 + l, 17 + t), (cx + 9 + l, 17 + t), (cx + 1.6 + l * .6, 27 + t), (cx - 1.6 + l * .6, 27 + t)]), m, "bevel", bevel=1.2, bias=.4)
    g.part(g.poly([(cx + l, 14.6 + t), (cx + 3.6 + l, 18 + t), (cx + l, 21.6 + t), (cx - 3.6 + l, 18 + t)]), m, "bevel", bevel=1.2, bias=1)
    for a in ([(-12, 17), (-10, 21), (-11, 25)], [(12, 16), (10, 20)], [(8, 24), (6, 27)]):     # grey veins
        g.stroke([(cx + x + l * .7, y + t) for x, y in a], "#9498b0" if not dead else "#929a80", 200, smooth=False)
    if dead:
        crack(g, [(cx - 11 + l, 16 + t), (cx - 8 + l, 20 + t), (cx - 9, 25 + t)]); crack(g, [(cx + 12 + l, 19 + t), (cx + 9 + l, 23 + t)])
    # the head, sunk between the shoulders, laurelled
    x, y = cx + 1 + l * 1.4, 10.6 + t
    g.part(g.poly([(x - 6, y - 5), (x - 2, y - 7), (x + 3.4, y - 7), (x + 6.6, y - 4), (x + 6.4, y + 3), (x + 2.6, y + 7), (x - 2, y + 7), (x - 6, y + 3)]), MARBLE, "bevel", bevel=2.2, bias=.7)
    g.part(g.poly([(x - 5, y - .8), (x + 6, y - .8), (x + 5.4, y + 1.6), (x - 4.6, y + 1.6)]), DARK, "flat", bias=-1)
    f = inl(3)
    if not (1 <= state <= 3) or dead:
        for d in (-1, 1):
            c = {id(INLAY): "#ffdc50", id(VOIDING): "#ff84c4", id(SOUL): SOULEYE, id(INLAYOFF): "#5c5464"}[id(f)]
            g.dots([(x + d * 2.6 + .4, y + .3), (x + d * 2.6 + 1.4, y + .3)], c); g.px(x + d * 2.6 + .8, y + .3, hot)
    g.part(g.poly([(x - .4, y - 1.4), (x + 1.8, y - 1.4), (x + 2.4, y + 3), (x - .6, y + 3)]), MARBLE, "bevel", bevel=.9, bias=.9)
    g.crease([(x - 2, y + 4.8), (x + 3, y + 4.8)], -2, smooth=False)
    for d in (-1, 1):
        for k in range(4):
            P = along(x + d * (6.6 - k * 1.1), y - 3 - k * 1.5, d * (20 + k * 10)); g.part(g.poly([P(0, -1.2), P(3.2, -1), P(4.6, 0), P(3.2, 1), P(0, 1.2)], smooth=True), f, "bevel", bevel=.8, bias=.4)
    # the arms: blocks, and fists like capitals
    def arm(d, pts, big=1.0):
        px, py = pts[0]
        g.part(g.limb(pts, [10, 9.4, 9]), MARBLE, "round", bias=.1 - .4 * (d < 0))
        a = inl(1)
        g.part(g.poly([(px - 8, py - 3), (px - 5, py - 7.4), (px + 5, py - 7.4), (px + 8, py - 3), (px + 7, py + 4), (px - 7, py + 4)]), MARBLE, "bevel", bevel=2.4, bias=.6 - .5 * (d < 0))
        g.part(g.ring(px, py - 1.6, 4, 1.4), a, "round", bias=.4); g.part(g.ell(px, py - 1.6, 1.6), a, "round", bias=1)
        fx, fy = pts[-1]
        mx, my = (pts[1][0] * .5 + fx * .5), (pts[1][1] * .5 + fy * .5)
        ang = math.degrees(math.atan2(fy - pts[1][1], fx - pts[1][0])) + 90
        P = along(mx, my, ang); g.part(g.poly([P(-1.4, -6), P(1.6, -6), P(1.6, 6), P(-1.4, 6)]), a, "bevel", bevel=1, bias=.3)
        P = along(fx, fy, ang); q = big
        g.part(g.poly([P(-3.4 * q, -5.6 * q), P(4 * q, -6 * q), P(6 * q, -3 * q), P(6 * q, 4 * q), P(3.4 * q, 6 * q), P(-3.4 * q, 5.6 * q)]), MARBLE, "bevel", bevel=2, bias=.5 - .4 * (d < 0))
        for v in (-2.6, .6, 3.4):
            g.crease([P(2 * q, v * q), P(5.6 * q, v * q)], -2, smooth=False)
        if dead:
            crack(g, [P(-3, -2), P(0, 1), P(3, -1)])
    if wide:
        arm(-1, [(cx - 15, 17), (cx - 18, 25), (cx - 15, 32)])
        m = SOUL if dead else (VOIDING if voided else INLAY)
        for k, xx in enumerate((58, 68, 78)):
            g.part(g.ring(xx, 22, 8 + k * 5, 2.4, a0=-62, a1=62), m, "round", bias=.2 + .3 * k)
        for u, v, r in ((66, 8, 3.4), (76, 38, 4), (88, 14, 3), (90, 32, 3.4), (64, 37, 2.6), (82, 5, 2.4)):
            g.part(g.poly([(u - r, v + r * .4), (u - r * .5, v - r), (u + r * .8, v - r * .6), (u + r, v + r * .6), (u, v + r)]), MARBLE, "bevel", bevel=1.1, bias=.5)
        arm(1, [(cx + 16, 17), (45, 21), (55, 22)], 1.3)
        star(g, 66, 22, 7, m, 0, 1.1)
    else:
        arm(-1, [(cx - 15.6, 17 + t), (cx - 18.4, 26 + t), (cx - 16, 34 + t + s * .5)])
        arm(1, [(cx + 15.6, 17 + t), (cx + 18.4, 26 + t), (cx + 17, 34 + t - s * .5)])
    return g.image()


def malus(p, dead=False, state=0):
    """Malus: the hood the other four pray under. Between his own, he wears each of theirs: 2 Argus, 3
    Basaran, 4 Gaius, 5 Dirge."""
    wide = p == 3
    trim, robe, light = {0: (CULTRED, CULT, FIRE), 2: (VIOLET, CULT, VIOLET), 3: (SKY, NAVY, CYAN), 4: (YELLOW, CULT, YELLOW), 5: (GREY, WHITE, WHITE)}[state]
    g = Look(wide, [(CULT, SHROUD), (NAVY, SHROUD), (GOLD, VERD), (CULTRED, SOUL), (FIRE, SOUL), (BONE, OLDBONE)] if dead else None)
    b = Man(g, p, 23, 1.06, 2)
    t, l, s = b.t, b.lean, b.s
    c = SOULEYE if dead else {0: "#ff4058", 2: "#b88cff", 3: "#64ecf0", 4: "#fcd040", 5: "#ffffff"}[state]
    for d in (-1, 1):     # sashes on no wind of ours
        q = math.sin(p * 2.1 + d) * 2
        g.part(g.limb([(b.cx + d * 7, 20 + t), (b.cx + d * 15, 26 + t + q), (b.cx + d * 15, 34 + t - q), (b.cx + d * 21, 40 + q)], [5, 4.6, 3.8, 1]), trim, "round", bias=-.7)
    b.robe(robe, 8.4, 13.6, 45, 0, ragged=dead)
    g.part(g.poly([(b.cx - 2.6 + l * .6, 21 + t), (b.cx + 3.4 + l * .6, 21 + t), (b.cx + 5 - s * .4, 44.6), (b.cx - 4.4 - s * .4, 44.6)]), trim, "bevel", bevel=1.3, bias=.1)
    for y0 in (27, 32.4, 37.8):     # the cult's sign, thrice
        g.part(g.poly([(b.cx + .4, y0 - 2.2), (b.cx + 2.6, y0), (b.cx + .4, y0 + 2.2), (b.cx - 1.8, y0)]), GOLD, "bevel", bevel=.8, bias=.4); g.px(b.cx + .4, y0, c)
    g.part(g.poly([(b.cx - 7, 29.6), (b.cx - 2.4, 30), (b.cx - 2.4, 32), (b.cx - 7.4, 31.8)]), GOLD, "bevel", bevel=.7); g.part(g.poly([(b.cx + 7.4, 29.6), (b.cx + 3, 30), (b.cx + 3, 32), (b.cx + 7.8, 31.8)]), GOLD, "bevel", bevel=.7, bias=.3)
    # a mantle of points
    for k in range(5):
        dx = (k - 2) * 5
        g.part(g.poly([(b.cx + dx * .8 + l - 3.4, b.sy - 2), (b.cx + dx * .8 + l + 3.4, b.sy - 2), (b.cx + dx * 1.2 + l, b.sy + 6.4 + (2 - abs(k - 2)) * .8)]), trim if k % 2 else robe, "bevel", bevel=1.4, bias=.2)
    x, y = b.hx, b.hy + .6
    # a tall split hood
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1, y - 7), (x + d * 7, y - 4), (x + d * 9.4, y - 13), (x + d * 5, y - 10)]), robe, "bevel", bevel=1.6, bias=.2 + .2 * (d > 0))
    g.part(g.poly([(x - 8, y + 6), (x - 8.4, y - 2), (x - 5, y - 8), (x, y - 10), (x + 5, y - 8), (x + 8.4, y - 2), (x + 8, y + 6), (x + 4, y + 9), (x - 4, y + 9)], smooth=True), robe, "bevel", bevel=2.6, bias=.3)
    g.part(g.poly([(x - 5.4, y + 5), (x - 5.6, y - 1), (x + .6, y - 6.4), (x + 6.4, y - 1), (x + 6, y + 5), (x + .4, y + 8)]), trim, "bevel", bevel=1, bias=.3)
    g.part(g.poly([(x - 3.8, y + 4.4), (x - 4, y - .6), (x + .6, y - 4.6), (x + 5, y - .6), (x + 4.6, y + 4.4), (x + .4, y + 6.6)]), DARK, "flat", bias=-1.4)
    if dead:
        skullhead(g, x + .4, y + .8, 4.4, teeth=3)
    elif state == 0:     # one long eye
        g.part(g.poly([(x + .4, y - 3), (x + 2.4, y + .6), (x + .4, y + 4.4), (x - 1.6, y + .6)]), CULTRED, "round", bias=1); g.dots([(x + .4, y), (x + .4, y + .6), (x + .4, y + 1.2)], "#ffffff")
    else:
        for d in (-1, 1):
            g.dots([(x + d * 2 + .4, y), (x + d * 2 + 1.2, y), (x + d * 2 + .4, y + .7)], c); g.px(x + d * 2 + .4, y, "#ffffff")
    star(g, x + .4, y - 7.6, 2.4, GOLD, 0, .6)
    # hands, and what each of them holds
    def orb(u, v, r):
        if dead:
            soulfire(g, u, v + r, r * 3, r * 2.4, p, 3)
        elif state in (0, 2):
            flame(g, u, v + r, r * 3, r * 2.6, p, light, 3)
        elif state == 3:
            g.part(g.ell(u, v, r), light, "round", bias=.7); g.part(g.ring(u, v, r * 1.7, 1, ry=r * .6), SKY, "round", bias=.6)
        elif state == 4:
            star(g, u, v, r * 1.7, light, p * 20, .8)
        else:
            g.part(g.ell(u, v, r), light, "round", bias=.5); star(g, u, v, r * 1.8, WHITE, p * 15, .8)
    mat = robe
    if wide:
        b.arm(-1, mat, (9, 22), None, 6.4); g.part(g.ell(8, 21.6, 2.4), BONE, "round", bias=.2); orb(8, 16, 3)
        b.arm(1, mat, (45, 21), None, 6.4); g.part(g.ell(46.4, 21, 2.4), BONE, "round", bias=.4)
        m = SOUL if dead else (CULTRED if state == 0 else light)
        g.part(g.ring(70, 22, 18, 2.4), m, "round", bias=.3)     # the circle opens
        g.part(g.ring(70, 22, 11, 1.8), GOLD, "round", bias=.4)
        star(g, 70, 22, 12, m, 22.5, .6, n=8, inner=.4); star(g, 70, 22, 5, WHITE if not dead else SOUL, 0, 1.4)
        for a in range(0, 360, 60):
            P = along(70, 22, a + 15); g.part(g.ell(*P(18, 0), 2.2), GOLD if a % 120 else m, "round", bias=.7)
    else:
        up = (0, -1.2, .8)[p]
        if state == 5:
            staff(g, 40, 45, 0, 34, 0, 2.4, GOLD); orb(40, 9 + t, 3.4)
            b.arm(-1, mat, (10, 28 + t), None, 6.4); g.part(g.ell(10, 29.4 + t, 2.3), BONE, "round", bias=.2)
            b.arm(1, mat, (39, 26 + t), None, 6.4); g.part(g.ell(40, 26 + t, 2.3), BONE, "round", bias=.4)
        else:
            for d in (-1, 1):
                q = up * d
                b.arm(d, mat, (b.cx + d * 14, 25 + q), None, 6.4); g.part(g.ell(b.cx + d * 15, 24 + q, 2.3), BONE, "round", bias=.3)
                orb(b.cx + d * 15.4, 17.6 + q, 2.8)
    return g.image()


def flat(img, colour):
    """A picture's outline filled with one colour: a silhouette."""
    a = np.array(img); solid = a[..., 3] > 200
    c = tuple(int(colour[i:i + 2], 16) for i in (1, 3, 5))
    a[solid] = c + (255,); a[~solid] = 0
    return Image.fromarray(a, "RGBA")


def slit(colour, h=17):
    g = Look()
    g.part(g.poly([(24, 24 - h), (26.6, 24 - h * .5), (27, 24), (26.6, 24 + h * .5), (24, 24 + h), (21.4, 24 + h * .5), (21, 24), (21.4, 24 - h * .5)]), DARK, "flat", bias=-1)
    return flat(g.image(), colour)


def awake(p, dead=False):
    return archmage(p, dead, 1)


SPRITES = {"Bridge Sentinel": sentinel, "Twilight Archmage": awake, "Forgotten King": king, "Marble Colossus": colossus, "Malus": malus}
