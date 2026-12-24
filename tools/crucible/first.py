"""The Crucible's first five champions at 80x80 (floors I to V) and their shots at 32x32, drawn with
forge.py as the upper ones are (upper.py says how the champions are laid out; stormspire.py how the
shots are): three idle frames, a strike two cells wide reaching out to the right, and a row more for
each form.

- Ferrogrim, the Iron Warden: a fortress that walks: towers for shoulders, a furnace behind a
  portcullis for a chest, a gate for a shield and a forge hammer. In his Tempest the gate is gone, the
  plates have split and two hammers whirl on chains.
- Nerissa, the Tidecaller; Pyrrhax, the Forge Tyrant; Chronarch, the Hour Thief; Vaelith, the
  Crucible Sovereign: each with its own section below, shots after champion."""
import math
import random

from black_between.bosses import spectral
from crucible.caedryn import along
from crucible.forge import Figure, ramp
from crucible.upper import pair

CELL = 80

# =================================================================================================
# I. Ferrogrim, the Iron Warden

IRON = ramp("#090b13", "#222838", "#414a60", "#6c7892", "#a6b4cc", "#eaf2ff")
IRON_DARK = ramp("#06070d", "#141824", "#262c3c", "#3e475c", "#5e6a82", "#8a98b0")
BRONZE = ramp("#240c08", "#642a12", "#a8541c", "#ea902c", "#ffcc68", "#fff4c4")
FIRE = ramp("#6a1406", "#c83a0a", "#ff7e18", "#ffc040", "#fff0a0", "#ffffff")
SOOT = ramp("#040308", "#0a0810", "#14101a", "#201a26", "#302836", "#463c4c")


def flame(g, x, y, h, w, lean=0.0, mat=FIRE):
    """One tongue of fire standing at (x, y)."""
    g.part(g.poly([(x - w, y), (x - w * .9, y - h * .4), (x + lean * .5 - w * .2, y - h * .62), (x + lean, y - h), (x + lean * .6 + w * .5, y - h * .55), (x + w, y - h * .3), (x + w * .9, y)], smooth=True), mat, "round", bias=.6, line=False, shadow=False, grad=(0, 1, .8))


def tower(g, x, y, d, f, hot=False, iron=IRON):
    """A shoulder: a round tower, crenellated, a slit alight in it."""
    g.part(g.poly([(x - 7.6, y - 1), (x + 7.6, y - 1), (x + 9, y + 13), (x + 4, y + 16.4), (x - 4, y + 16.4), (x - 9, y + 13)]), iron, "round", bias=.1, gain=1.2)
    for yy in (4, 9):
        g.crease([(x - 8, y + yy), (x, y + yy + 1.6), (x + 8, y + yy)], -1)
    for k, yy in enumerate((2, 6.4, 11)):
        for xx in ((-4, 4) if k % 2 else (-6, 6)):
            g.crease([(x + xx, y + yy), (x + xx, y + yy + 2)], -1, smooth=False)
    # the battlements
    g.part(g.poly([(x - 9.6, y - 4), (x + 9.6, y - 4), (x + 8.4, y + 1.2), (x - 8.4, y + 1.2)]), iron, "bevel", bevel=1.6, bias=.3)
    for k in (-1, 0, 1):
        g.part(g.poly([(x + k * 6.8 - 2.2, y - 8), (x + k * 6.8 + 2.2, y - 8), (x + k * 6.8 + 2.2, y - 3.4), (x + k * 6.8 - 2.2, y - 3.4)]), iron, "bevel", bevel=1.2, bias=.5)
    g.stroke([(x - 8, y + .8), (x + 7.4, y + .8)], "#ea902c", smooth=False)
    # the slit
    lit = hot or f != 1
    g.halo(x - .5, y + 6, 4, "#ff7e18", 110 if lit else 60)
    for yy in range(4, 10):
        g.px(x - .5, y + yy, "#fff0a0" if lit and 5 <= yy <= 7 else "#ff9a2c")
    for xx in (-1.5, .5):
        g.px(x + xx, y + 6, "#ff9a2c")


def hammer(g, x, y, deg, ln, hot=0.0, k=1.0):
    """His hammer, gripped at (x, y), its head `ln` along `deg`."""
    P = along(x, y, deg)
    if ln:
        g.part(g.limb([P(-16 * k, 0), P(ln, 0)], 3, smooth=False), BRONZE, "round", bias=-.5)
        for u in range(-13, int(ln) - 8, 4):
            g.crease([P(u, -1.6), P(u + 1.4, 1.6)], -1, smooth=False)
        g.part(g.ell(*P(-17 * k, 0), 2.6), BRONZE, "round", bias=.3)
    g.part(g.poly([P(ln - 6.6 * k, -10.4 * k), P(ln + 6.6 * k, -10.4 * k), P(ln + 6.6 * k, 10.4 * k), P(ln - 6.6 * k, 10.4 * k)]), IRON, "bevel", bevel=2.6 * k, bias=.1)
    for s in (-1, 1):
        # the faces, flared and hot
        g.part(g.poly([P(ln - 8 * k, s * 8.4 * k), P(ln + 8 * k, s * 8.4 * k), P(ln + 7 * k, s * 12.4 * k), P(ln - 7 * k, s * 12.4 * k)]), FIRE if hot else BRONZE, "bevel", bevel=1.4 * k, bias=hot)
    g.part(g.poly([P(ln - 7.2 * k, -3 * k), P(ln + 7.2 * k, -3 * k), P(ln + 7.2 * k, 3 * k), P(ln - 7.2 * k, 3 * k)]), BRONZE, "bevel", bevel=1.3 * k, bias=.1)
    g.part(g.ell(*P(ln, 0), 2.1 * k), FIRE, "round", bias=.8, shadow=False)


def chain(g, pts):
    path = g._walk(pts, True)
    for i, (x, y) in enumerate(path):
        c = ("#a6b4cc", "#6c7892", "#222838")[i % 3]
        g.over[(x, y)] = (tuple(int(c[j:j + 2], 16) for j in (1, 3, 5)), 255) if 0 <= x < g.w and 0 <= y < g.h else g.over.get((x, y), ((0, 0, 0), 0))
        if i % 3 != 2 and 0 <= x < g.w and 0 <= y + 1 < g.h:
            g.over[(x, y + 1)] = ((34, 40, 56), 255)


def sparks(g, x, y, n, r, seed, cols=("#fff0a0", "#ffc040", "#ff7e18"), up=0.0):
    rnd = random.Random(seed)
    for _ in range(n):
        a, q = rnd.random() * 2 * math.pi, r * (.35 + .65 * rnd.random())
        g.px(x + math.cos(a) * q, y + math.sin(a) * q * .8 - up * rnd.random(), rnd.choice(cols))


def ferrogrim(frame=0, strike=False, tempest=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 39 + (5 if strike else 0)
    t = (0, -1, 0)[f] if not strike else 2
    g.shadow_on_floor(cx, 77.4, 27, 2.6, 100)

    # ---- the chimneys behind his head, his fire coming out of them
    for d in (-1, 1):
        x = cx + d * 10.5
        fl = (0, 1.4, -1)[(f + (d > 0)) % 3]
        if tempest:
            flame(g, x + d, 9 + t, 11 + fl, 4.6, d * 2.6 + fl)
        else:
            flame(g, x + d, 8 + t, 7 + fl, 3.4, fl + d)
        g.part(g.poly([(x - 3.4, 8 + t), (x + 3.4, 8 + t), (x + 4, 27 + t), (x - 4, 27 + t)]), IRON_DARK, "round", bias=.2)
        g.part(g.poly([(x - 4.4, 7 + t), (x + 4.4, 7 + t), (x + 4.4, 10.4 + t), (x - 4.4, 10.4 + t)]), IRON, "bevel", bevel=1.2)

    # ---- legs like gateposts
    for d in (-1, 1):
        kx, fx = cx + d * 10, cx + d * 12
        g.part(g.limb([(cx + d * 7, 52), (kx, 62)], [12, 10.5]), IRON_DARK, "round", bias=.1)
        g.part(g.poly([(kx - 6, 62), (kx + 6, 62), (fx + 6.8, 73), (fx - 6.8, 73)]), IRON, "round", gain=1.2)
        g.part(g.poly([(fx - d * 7, 77.4), (fx - d * 7, 71.4), (fx + d * 4, 71.4), (fx + d * 9.4, 74.4), (fx + d * 10.4, 77.4)]), IRON, "bevel", bevel=2.4, bias=.1)
        g.part(g.poly([(fx + d * 5, 77.4), (fx + d * 5.6, 73.4), (fx + d * 9.4, 74.6), (fx + d * 10.6, 77.4)]), BRONZE, "bevel", bevel=1.2)
        g.crease([(fx - d * 1.4, 72), (fx - d * .4, 77)], -1, smooth=False)
        g.stroke([(fx - 6, 71.6), (fx + 5, 71.6)], "#a8541c", smooth=False)
        g.part(g.poly([(kx - 5.4, 58.6), (kx, 55.4), (kx + 5.4, 58.6), (kx + 4, 64.6), (kx, 67.4), (kx - 4, 64.6)]), BRONZE, "bevel", bevel=1.7)
        g.part(g.ell(kx, 61, 1.8), IRON, "round", bias=.6, shadow=False)

    # ---- the hanging plates
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 4, 49), (cx + d * 15, 48), (cx + d * 18, 57), (cx + d * 12.4, 62), (cx + d * 4.6, 59)]), IRON, "bevel", bevel=2.2, bias=-.1)
        g.stroke([(cx + d * 5 - .5, 57.8), (cx + d * 12 - .5, 60.4), (cx + d * 17 - .5, 56)], "#ea902c", smooth=False)
        g.px(cx + d * 10 - .5, 53, "#eaf2ff")
    g.part(g.poly([(cx - 5, 49), (cx + 5, 49), (cx + 5, 61), (cx, 66), (cx - 5, 61)]), BRONZE, "bevel", bevel=1.8, bias=-.2)
    g.part(g.poly([(cx - 2.6, 52), (cx + 2.6, 52), (cx + 2.6, 59), (cx, 61.6), (cx - 2.6, 59)]), IRON_DARK, "bevel", bevel=1.2, shadow=False)

    # ---- the keep: a broad plated barrel, its gate standing on the furnace
    g.part(g.poly([(cx - 18, 28 + t), (cx + 18, 28 + t), (cx + 17, 42 + t), (cx + 12.6, 51), (cx - 12.6, 51), (cx - 17, 42 + t)]), IRON, "bevel", bevel=5.4, bias=-.1)
    g.crease([(cx - 16, 38 + t), (cx - 9, 40 + t)], -1)
    g.crease([(cx + 15, 38 + t), (cx + 8, 40 + t)], -1)
    for d in (-1, 1):
        for x, y in ((14, 32), (13.6, 43), (11, 47.6)):
            g.dots([(cx + d * x - .5, y + t)], "#eaf2ff")
            g.dots([(cx + d * x - .5, y + 1 + t)], "#090b13")
    g.part(g.poly([(cx - 13, 47.6), (cx + 13, 47.6), (cx + 12.6, 51.4), (cx - 12.6, 51.4)]), BRONZE, "bevel", bevel=1.4)
    arch = [(cx - 8.6, 47.4), (cx - 8.6, 36 + t), (cx - 6, 32 + t), (cx, 30 + t), (cx + 6, 32 + t), (cx + 8.6, 36 + t), (cx + 8.6, 47.4)]
    g.part(g.poly(arch), BRONZE, "bevel", bevel=1.6, bias=.1)
    inner = [(cx - 6.6, 47), (cx - 6.6, 37 + t), (cx - 4.4, 33.8 + t), (cx, 32.2 + t), (cx + 4.4, 33.8 + t), (cx + 6.6, 37 + t), (cx + 6.6, 47)]
    g.part(g.poly(inner), FIRE, "flat", grad=(0, 1, 1.5), bias=(1, 1.6, 1.3)[f] + (.6 if tempest or strike else 0), shadow=False)
    for k in range(3):
        flame(g, cx - 4 + k * 4, 47, 9 + (f + k) % 3 * 2, 2.2, (f - 1) * (k - 1))
    if tempest:
        # the gate has burst: its bars bent outward
        for d in (-1, 1):
            g.part(g.limb([(cx + d * 6, 34 + t), (cx + d * 9.4, 39 + t), (cx + d * 7, 47)], 1.6), IRON_DARK, "round", bias=.5, shadow=False)
            g.part(g.limb([(cx + d * 2.6, 32 + t), (cx + d * 4.6, 37 + t), (cx + d * 7.4, 40 + t)], 1.5), IRON_DARK, "round", bias=.5, shadow=False)
    else:
        for x in (-4, 0, 4):
            g.part(g.limb([(cx + x, 32.6 + t + abs(x) * .3), (cx + x, 46.4)], 1.7, smooth=False), IRON_DARK, "round", bias=.6, shadow=False, line=False)
        for y in (37.4, 42.2):
            g.part(g.limb([(cx - 6.4, y + t), (cx + 6.4, y + t)], 1.5, smooth=False), IRON_DARK, "round", bias=.4, shadow=False, line=False)
    g.halo(cx - .5, 41 + t, 12, "#ff7e18", 50 + 25 * tempest)

    # ---- the helm: a crowned great helm, a cross of fire in it
    hy = 20 + t
    g.part(g.poly([(cx - 9.6, hy - 8), (cx + 9.6, hy - 8), (cx + 9.4, hy + 4), (cx + 5.4, hy + 11), (cx, hy + 13), (cx - 5.4, hy + 11), (cx - 9.4, hy + 4)]), IRON, "round", bias=.2, gain=1.25)
    g.part(g.poly([(cx - 10.6, hy - 9), (cx + 10.6, hy - 9), (cx + 10, hy - 4.6), (cx - 10, hy - 4.6)]), BRONZE, "bevel", bevel=1.4)
    for k in (-1, 0, 1):
        h = 6 if k == 0 else 4.4
        g.part(g.poly([(cx + k * 7.2 - 2.4, hy - 8.4 - h), (cx + k * 7.2 + 2.4, hy - 8.4 - h), (cx + k * 7.2 + 2.4, hy - 8.2), (cx + k * 7.2 - 2.4, hy - 8.2)]), BRONZE, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(cx, hy - 7, 2), FIRE, "round", bias=.6, shadow=False)
    slit = [(cx - 8, hy - 1.6), (cx + 8, hy - 1.6), (cx + 7.6, hy + 1.8), (cx + 1.6, hy + 2.6), (cx + 1.6, hy + 9), (cx - 1.6, hy + 9), (cx - 1.6, hy + 2.6), (cx - 7.6, hy + 1.8)]
    g.part(g.poly(slit), SOOT, "flat", bias=-1.4, shadow=False)
    g.halo(cx - .5, hy, 9, "#ff7e18", 70)
    for k in range(2, 7):
        pair(g, cx, k, hy, "#fff0a0" if k in (3, 4) else "#ffc040")
        pair(g, cx, k, hy - 1, "#ffc040" if k in (3, 4, 5) else "#ff7e18")
        if k < 6:
            pair(g, cx, k, hy + 1, "#ff7e18")
    for yy in range(2, 8):
        pair(g, cx, 0, hy + yy, "#ff7e18" if yy % 2 else "#c83a0a")
    for yy in (4, 6, 8):
        pair(g, cx, 4, hy + yy, "#090b13")
        pair(g, cx, 6, hy + yy - 1, "#090b13")

    # ---- arms
    if strike:
        g.part(g.limb([(cx + 19, 36), (cx + 30, 44)], [10, 8.4]), IRON_DARK, "round", bias=.2)
    else:
        for d in (-1, 1):
            g.part(g.limb([(cx + d * 21, 34 + t), (cx + d * 26, 47 + t)], [9.6, 8]), IRON_DARK, "round", bias=.1)
    for d in (-1, 1):
        tower(g, cx + d * 22.4, 23 + t, d, f + (d > 0), tempest or strike)

    if tempest:
        # molten seams through what's left of the plate
        for d in (-1, 1):
            g.stroke([(cx + d * 16 - .5, 30 + t), (cx + d * 12 - .5, 34 + t), (cx + d * 14 - .5, 38 + t), (cx + d * 11 - .5, 44)], "#ff7e18", smooth=False)
            g.stroke([(cx + d * 15 - .5, 31 + t), (cx + d * 12 - .5, 35 + t)], "#fff0a0", smooth=False)
            g.stroke([(cx + d * 11 - .5, 57), (cx + d * 9 - .5, 63), (cx + d * 13 - .5, 70)], "#ff7e18", smooth=False)
            g.stroke([(cx + d * 24 - .5, 27 + t), (cx + d * 27 - .5, 32 + t), (cx + d * 24 - .5, 37 + t)], "#ffc040", smooth=False)

    if strike:
        # the hammer brought down in the next cell, the floor breaking away from it in a wave of fire
        hx, hy2 = cx + 33, 47
        ground = 70
        for k, (r, c) in enumerate(((34, "#c83a0a"), (29, "#ff7e18"), (23, "#ffc040"))):
            g.part(g.ring(118, 74, r, 5 - k, ry=r * 1.5, a0=-78, a1=2), FIRE, "round", bias=-.6 + k * .6, line=False, shadow=False)
        for k, (ex, ey) in enumerate(((158, 74), (146, 66), (134, 77.4), (92, 77.4), (150, 78))):
            g.stroke([(116, 74), ((116 + ex) / 2 + 3, (74 + ey) / 2 - (k % 2) * 4), (ex, ey)], "#ffc040" if k % 2 else "#ff7e18", smooth=False)
        g.halo(116, 70, 18, "#ff7e18", 130)
        hammer(g, hx, hy2, 108, 47, hot=.7, k=1.12)
        g.part(g.limb([(cx + 25, 40.6), (hx + 1, hy2)], [9.4, 8]), IRON, "round")
        g.part(g.limb([(cx + 27.4, 42.6), (cx + 29.6, 44.4)], 10.4), BRONZE, "round", bias=.2)
        g.part(g.ell(hx + 1, hy2, 5), IRON, "round", bias=.2)
        g.part(g.limb([(cx + 11, 45), (cx + 22, 53), (hx + 9, hy2 + 4)], [9, 8.4, 7]), IRON_DARK, "round", bias=.4)
        g.part(g.limb([(cx + 24, 53.4), (hx + 9, hy2 + 4)], [8.6, 7]), IRON, "round", bias=.1)
        g.part(g.limb([(cx + 29, 53), (cx + 31.4, 52.6)], 9.4), BRONZE, "round", bias=.2)
        g.part(g.ell(hx + 10, hy2 + 3.8, 4.6), IRON, "round", bias=.2)
        sparks(g, 122, 60, 34, 32, 5)
        for x, y, r in ((131, 58, 2.6), (142, 50, 2), (126, 46, 1.8), (150, 60, 2.2), (137, 38, 1.4)):
            g.part(g.poly([(x - r, y), (x, y - r * 1.2), (x + r, y - .4), (x + r * .4, y + r)]), IRON_DARK, "bevel", bevel=1, bias=.6)
        return g.image()

    if tempest:
        # two hammer heads on chains, whirling
        for k, d in enumerate((-1, 1)):
            hx, hy2 = cx + d * 27, 50 + t
            a = math.radians((200 if d < 0 else -20) + d * (f * 26 - 26))
            ex, ey = hx + math.cos(a) * 6 - d * 3, hy2 + 16 + math.sin(a) * 4
            chain(g, [(hx, hy2), ((hx + ex) / 2 + d * 3, hy2 + 5), (ex, ey)])
            hammer(g, ex, ey + 3, 90 + d * 30 + f * 20, 0, hot=.8, k=.66)
            g.part(g.limb([(cx + d * 25.6, 45 + t), (hx, hy2)], [8.4, 7.6]), IRON, "round", bias=.1)
            g.part(g.ell(hx, hy2, 4.4), IRON, "round", bias=.2)
        sparks(g, cx, 30, 16, 38, 11 + f, up=6)
        return g.image()

    # ---- the hammer, stood up in his left hand
    hx, hy2 = cx + 28.4, 51 + t
    hammer(g, hx, hy2, 2, 33, hot=(.2, .6, .4)[f])
    g.part(g.limb([(cx + 25.6, 45 + t), (hx, hy2)], [8.4, 7.6]), IRON, "round", bias=.1)
    g.part(g.ell(hx, hy2, 4.6), IRON, "round", bias=.2)
    for yy in (-2, 0, 2):
        g.crease([(hx - 3, hy2 + yy), (hx + 1.6, hy2 + yy)], -1, smooth=False)

    # ---- the gate he carries for a shield
    sx, sy = cx - 25.4, 54 + t
    gate = [(sx - 11, sy - 17), (sx, sy - 21), (sx + 11, sy - 17), (sx + 11.4, sy + 10), (sx + 6, sy + 18), (sx, sy + 21.4), (sx - 6, sy + 18), (sx - 11.4, sy + 10)]
    g.part(g.poly(gate), BRONZE, "bevel", bevel=2)
    face = [(sx - 8.6, sy - 15), (sx, sy - 18.4), (sx + 8.6, sy - 15), (sx + 9, sy + 9), (sx + 4.4, sy + 16), (sx, sy + 18.4), (sx - 4.4, sy + 16), (sx - 9, sy + 9)]
    g.part(g.poly(face), IRON, "bevel", bevel=3, bias=-.1, shadow=False)
    for x in (-4.4, 4.4):
        g.crease([(sx + x, sy - 15), (sx + x, sy + 14)], -1, smooth=False)
    for y in (-10, 8):
        g.part(g.limb([(sx - 9, sy + y), (sx + 9, sy + y)], 2.6, smooth=False), BRONZE, "round", bias=-.1)
        for x in (-6.5, 0, 6.5):
            g.px(sx + x - .5, sy + y - .5, "#fff4c4")
    # the anvil on it, alight
    g.halo(sx - .5, sy - 1, 8, "#ff7e18", 90)
    g.part(g.poly([(sx - 7, sy - 5), (sx + 6.4, sy - 5), (sx + 6.4, sy - 2.4), (sx + 2.4, sy - .6), (sx + 2, sy + 2), (sx + 4.8, sy + 4.4), (sx - 4.8, sy + 4.4), (sx - 2, sy + 2), (sx - 2.4, sy - .6)]), FIRE, "bevel", bevel=1.6, bias=(.2, .8, .5)[f])
    return g.image()


# ---- his shots: hot iron, flat-forged. What's aimed at you is sharp and alight; the rings are rivets

def _shot():
    return Figure(32, 32)


HOT_IRON = ramp("#3a1008", "#a83410", "#f07a1c", "#ffc850", "#fff6c0", "#ffffff")


def iron_shard(f):
    """A broken length of plate, its torn point white hot."""
    g = _shot()
    g.halo(22, 15.5, 8, "#ff7e18", 90)
    w = (0, 1.4, .6)[f]
    for s in (-1, 1):
        g.stroke([(9, 15.5 + s * 3), (4 - w, 15.5 + s * (4 + w * .4)), (0, 15.5 + s * 3)], "#ff7e18", 200)
    g.part(g.poly([(3, 12), (9, 9.6), (13, 11), (20, 8.6), (31.4, 16), (20, 21.4), (15, 20), (8, 22.6), (5.4, 18.6), (7.4, 16)]), IRON, "bevel", bevel=3, bias=.2)
    g.part(g.poly([(19, 10.4), (23, 11.6), (31.4, 16), (22, 20), (19.4, 17.4), (21.4, 15.4)]), HOT_IRON, "bevel", bevel=1.8, bias=(.2, .9, .5)[f], line=False, shadow=False)
    g.crease([(8, 15.5), (17, 14.6)], -1, smooth=False)
    g.dots([(10, 12), (15, 18)], "#eaf2ff")
    return g.image()


def rending_splinter(f):
    """A thin barbed sliver, red to the tail."""
    g = _shot()
    g.halo(20, 15.5, 6, "#ff3a1a", 100)
    blood = ramp("#30060a", "#8c1418", "#dc3424", "#ff8050", "#ffe0b0", "#ffffff")
    w = (0, 1.6, .8)[f]
    g.stroke([(8, 15.5), (0, 14.5 + w)], "#ff3a1a", 220, smooth=False)
    g.stroke([(9, 17), (3 + w, 18.5)], "#8c1418", 220, smooth=False)
    g.part(g.poly([(5, 16), (11, 13.4), (9, 10.4), (16, 13), (15, 9.6), (22, 13.2), (32, 16), (22, 18.6), (14, 21.6), (16, 18.4), (8, 20.4), (11, 17.6)]), blood, "bevel", bevel=1.9, bias=.3)
    g.stroke([(13, 15.5), (29, 15.5)], "#ffffff" if f == 1 else "#ffe0b0", smooth=False)
    return g.image()


def iron_rivet(f):
    """A rivet head, a ring of heat round it: it spins (SPIN)."""
    g = _shot()
    g.halo(15.5, 15.5, 12, "#ff7e18", 70)
    g.part(g.ell(16, 16, 9.4), HOT_IRON, "round", bias=(-.6, 0, -.3)[f])
    g.part(g.ell(16, 16, 7.6), IRON, "round", bias=.1)
    six = [(16 + math.cos(math.radians(60 * k)) * 4.6, 16 + math.sin(math.radians(60 * k)) * 4.6) for k in range(6)]
    g.part(g.poly(six), BRONZE, "bevel", bevel=1.6, bias=.2)
    g.part(g.ell(16, 16, 1.6), HOT_IRON, "round", bias=1, shadow=False)
    return g.image()


def hammer_wave(f):
    """The floor's own shock: a crescent of fire with broken plates riding it."""
    g = _shot()
    g.halo(20, 15.5, 12, "#ff7e18", 60)
    w = (0, .8, 1.6)[f]
    g.part(g.ell(13, 16, 16, 15.4) - g.ell(6.4, 16, 17, 17.4), HOT_IRON, "round", bias=.1)
    g.part(g.ell(8, 16, 14.4, 12.4) - g.ell(3.6, 16, 14.6, 14.4), FIRE, "round", bias=-.9, line=False, shadow=False)
    for k, (a, r) in enumerate(((-52, 12.6), (-20, 13.4), (14, 13), (46, 12.8))):
        q = math.radians(a)
        x, y = 9.6 + math.cos(q) * r - w * (k % 2), 16 + math.sin(q) * (r + 1)
        g.part(g.poly([(x - 2.6, y - 1), (x, y - 2.8), (x + 2.6, y - .4), (x + 1, y + 2.4), (x - 1.8, y + 2)]), IRON, "bevel", bevel=1.1, bias=.2)
    for k in range(4):
        g.px(8 - w * 2 - k, 7 + k * 5.6, ("#ffc040", "#ff7e18")[k % 2])
    return g.image()


def forge_hammer(f):
    """The hammer itself, thrown: it turns as it flies (SPIN) and comes back."""
    g = _shot()
    g.halo(20, 15.5, 11, "#ff7e18", 80)
    hammer(g, 11, 16, 90, 11.5, hot=(.3, .9, .6)[f], k=.82)
    return g.image()


# =================================================================================================
# II. Nerissa, the Tidecaller: a queen of the deep to the waist and a sea serpent below it, riding her
# own wave. Coral grown into a crown, hair that moves as if she were still under water, a gold
# trident, a pearl of the sea held over one palm. In the Maelstrom the water has her whole: her hair
# is the sea, arms of it rise round her, and her eyes are white.

DEEP_SKIN = ramp("#0a2832", "#2a686e", "#5cb0a6", "#a0e4cc", "#dcfcea", "#ffffff")
SEA_HAIR = ramp("#040a2a", "#0e2164", "#1d42a8", "#3a76de", "#78b6ff", "#d0eeff")
SEA = ramp("#031626", "#083a56", "#106884", "#20a0ae", "#66dcd4", "#e4fff8")
SCALES = ramp("#04202a", "#0b4a50", "#16827a", "#38bea0", "#94eec2", "#eafff0")
CORAL = ramp("#380616", "#8a1a38", "#d63c58", "#ff7c7e", "#ffc2b2", "#fff0e4")
SHELL = ramp("#3a1830", "#8a4a6c", "#d890a4", "#ffc8c4", "#fff0e6", "#ffffff")
TRIDENT = ramp("#2a1408", "#7a4610", "#c48626", "#f4c44c", "#fff0a4", "#ffffff")
FOAM, GLEAM = "#e8fffa", "#7af4ff"
WATER = ramp("#0a4a6a", "#1478a0", "#2cb4cc", "#7ae8ec", "#dcfffa", "#ffffff")


def scales(g, pts, w0, w1, n):
    """Rows of little crescents along a tail."""
    path = g._walk(pts, True)
    step = max(1, len(path) // n)
    for i in range(0, len(path) - 1, step):
        x, y = path[i]
        x2, y2 = path[min(len(path) - 1, i + 3)]
        a = math.atan2(y2 - y, x2 - x)
        w = (w0 + (w1 - w0) * i / len(path)) / 2 - 1.2
        for v in (-w, -w * .3, w * .4, w * .9) if i // step % 2 else (-w * .7, 0, w * .7):
            g.tone(x - math.sin(a) * v - g.ox, y + math.cos(a) * v - g.oy, -1)
            g.tone(x - math.sin(a) * v + math.cos(a) - g.ox, y + math.cos(a) * v + math.sin(a) - g.oy, 1)


def branch(g, x, y, deg, ln, w, mat=CORAL, twigs=((.45, -42, .5), (.62, 38, .45))):
    """A branch of coral."""
    P = along(x, y, deg)
    g.part(g.limb([P(0, 0), P(ln * .5, ln * .06), P(ln, 0)], [w, w * .8, w * .45]), mat, "round", bias=.2)
    for at, turn, k in twigs:
        Q = along(*P(ln * at, 0), deg + turn)
        g.part(g.limb([Q(0, 0), Q(ln * k, 0)], [w * .7, w * .4], smooth=False), mat, "round", bias=.3)


def trident(g, x, y, deg, ln, back=20, mat=TRIDENT, tip=WATER, k=1.0):
    P = along(x, y, deg)
    g.part(g.limb([P(-back, 0), P(ln, 0)], 2.6 * k, smooth=False), mat, "round")
    for u in range(int(-back) + 4, int(ln) - 3, 9):
        g.crease([P(u, -1.4), P(u, 1.4)], -1, smooth=False)
    for s in (-1, 1):
        g.part(g.limb([P(ln - 1, 0), P(ln + 2 * k, s * 6 * k), P(ln + 8 * k, s * 7 * k), P(ln + 14 * k, s * 5.6 * k)], [2.8 * k, 3 * k, 2.6 * k, 1.2 * k]), mat, "round", bias=.2)
        g.part(g.poly([P(ln + 17 * k, s * 5.2 * k), P(ln + 10 * k, s * 3.4 * k), P(ln + 11.4 * k, s * 8.8 * k)]), tip, "bevel", bevel=1.2, bias=.7)
    g.part(g.poly([P(ln, -1.8 * k), P(ln + 12 * k, -1.8 * k), P(ln + 20 * k, 0), P(ln + 12 * k, 1.8 * k), P(ln, 1.8 * k)]), mat, "bevel", bevel=1.4, bias=.3)
    g.part(g.poly([P(ln + 20.6 * k, 0), P(ln + 12 * k, -3 * k), P(ln + 13.6 * k, 0), P(ln + 12 * k, 3 * k)]), tip, "bevel", bevel=1.2, bias=.7)
    g.part(g.ell(*P(ln, 0), 2.8 * k), mat, "round", bias=.4)
    g.part(g.ell(*P(ln, 0), 1.4 * k), WATER, "round", bias=1, shadow=False)


def nerissa(frame=0, strike=False, maelstrom=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 38 + (4 if strike else 0)
    t = (0, -1, -1)[f] - (2 if maelstrom else 0)
    w = (0, 1.5, .4)[f]
    hair = WATER if maelstrom else SEA_HAIR
    g.shadow_on_floor(cx, 77.6, 32, 2.2, 80)

    # ---- arms of the sea risen behind her
    if maelstrom:
        for k, (dx, top, bend, wd) in enumerate(((-31, 24, 6, 10), (32, 27, -6, 10), (-21, 6, -9, 8), (21, 7, 9, 7.4))):
            if strike and dx > 0:
                continue
            q = math.sin(f * 2.1 + k * 1.7) * 2
            tip = (cx + dx + bend + q, top + 3)
            pts = [(cx + dx * .7, 68), (cx + dx * 1.12 + q, 50), (cx + dx + q * .6, 30), (cx + dx + bend * .2 + q, top), tip]
            g.part(g.limb(pts, [wd + 3, wd, wd * .85, wd * .62, 2]), SEA, "round", bias=.1)
            g.stroke([(x - wd * .16, y) for x, y in pts[1:]], "#66dcd4", 230)
            # it curls over, foaming
            s = 1 if bend > 0 else -1
            g.part(g.ring(tip[0] - s, tip[1] + 3, 3.6, 2.8, a0=-170 if s > 0 else 160, a1=230), SEA, "round", bias=.8)
            g.stroke([(tip[0] - s + math.cos(math.radians(a)) * 5, tip[1] + 3 + math.sin(math.radians(a)) * 5) for a in range(-170, -9, 16)], FOAM)

    # ---- her hair, drifting
    hx, hy = cx, 20 + t
    for k, (d, a, b, c) in enumerate((( -1, (9, 10), (15, 24), (12, 40)), (1, (9, 10), (14, 23), (11, 36)), (-1, (7, 4), (18, 13), (22, 27)), (1, (7, 4), (17, 12), (19, 25)), (-1, (6, -4), (17, 0), (24, 11)), (1, (6, -4), (15, 0), (21, 9)))):
        q = math.sin(f * 2.1 + k) * 1.6
        if maelstrom:
            b, c = (b[0] - 1, b[1] - 5 - k), (c[0] + (3 if k % 2 else 0), c[1] - 13 - k)
        g.part(g.limb([(hx + d * 3, hy - 4), (hx + d * a[0], hy + a[1]), (hx + d * b[0] + q, hy + b[1]), (hx + d * c[0] + q * 1.6, hy + c[1]), (hx + d * (c[0] + 4) + q, hy + c[1] - 3)], [8, 8, 7, 4, 1.2]), hair, "round", bias=-.3 + .12 * k)
        g.stroke([(hx + d * a[0], hy + a[1] - 1), (hx + d * b[0] + q - .5, hy + b[1] - 1), (hx + d * c[0] + q * 1.6, hy + c[1] - 2)], "#78b6ff" if not maelstrom else FOAM, 150)

    # ---- the wave she rides, its back
    g.part(g.poly([(cx - 34, 77.6), (cx - 36, 70), (cx - 33, 61 - w), (cx - 25, 56 - w), (cx - 17, 56), (cx - 6, 55), (cx + 12, 57), (cx + 24, 56 + w), (cx + 33, 60 + w), (cx + 37, 68), (cx + 35, 77.6)], smooth=True), SEA, "bevel", bevel=9, bias=-.9)

    # ---- the serpent's tail: down behind the wave, round, and its fan up on the right
    back = [(cx - 1, 50 + t), (cx + 9, 56), (cx + 18, 63), (cx + 28, 60), (cx + 30, 49 - w)]
    fx, fy = back[-1]
    for a, ln in ((-46, 14), (-16, 17), (14, 16), (42, 12)):
        P = along(fx, fy + 2, a + w * 3)
        g.part(g.poly([P(0, -2), P(ln * .6, -3.4), P(ln, -1), P(ln * .92, 1.6), P(ln * .5, 3), P(0, 2)], smooth=True), CORAL, "round", bias=.1, grad=(0, -1, .5))
        g.stroke([P(2, 0), P(ln * .85, 0)], "#ffc2b2", 220, smooth=False)
    g.part(g.limb(back, [13, 13, 11, 8, 4.6]), SCALES, "round")
    scales(g, back, 13, 5, 9)
    # and the coil in front
    loop = [(cx + 20, 65), (cx + 6, 71), (cx - 12, 70), (cx - 22, 64), (cx - 14, 58), (cx - 2, 58)]
    g.part(g.limb(loop, [9, 11, 11.6, 10, 8, 6]), SCALES, "round", bias=.1)
    scales(g, loop, 10, 8, 12)
    for i, (x, y) in enumerate(((-17, 55), (-23, 58), (-26, 64))):
        P = along(cx + x, y, -70 - i * 24)
        g.part(g.poly([P(-1, -2.4), P(6, -1), P(-1, 2.4)]), CORAL, "round", bias=.2)

    # ---- the body
    g.part(g.poly([(cx - 8.6, 32 + t), (cx + 8.6, 32 + t), (cx + 6, 42 + t), (cx + 8.6, 51 + t), (cx, 56 + t), (cx - 8.6, 51 + t), (cx - 6, 42 + t)], smooth=True), DEEP_SKIN, "round", bias=.1)
    g.px(cx - .5, 45 + t, "#2a686e")
    g.crease([(cx - 1, 41 + t), (cx - 1, 44 + t)], -1, smooth=False)
    # shells, laced with gold
    for d in (-1, 1):
        x, y = cx + d * 4.5, 36.4 + t
        g.part(g.poly([(x - 4.4, y - 2.8), (x, y - 4.4), (x + 4.4, y - 2.8), (x + 3.6, y + 2), (x, y + 3.8), (x - 3.6, y + 2)]), CORAL, "round", bias=.1)
        for v in (-2, 0, 2):
            g.crease([(x - .5, y + 3), (x + v - .5, y - 3)], -1, smooth=False)
        g.px(x - 1.5, y - 2.4, "#fff0e4")
    g.part(g.ell(cx, 36.6 + t, 1.7), TRIDENT, "round", bias=.4)
    # the girdle: gold and pearls over the first of the scales
    g.part(g.poly([(cx - 9, 47.6 + t), (cx, 50.6 + t), (cx + 9, 47.6 + t), (cx + 9.6, 51 + t), (cx + 4, 55 + t), (cx, 60 + t), (cx - 4, 55 + t), (cx - 9.6, 51 + t)]), TRIDENT, "bevel", bevel=1.6)
    for x, y in ((-6.6, 50.4), (-3.6, 52), (3.6, 52), (6.6, 50.4)):
        g.part(g.ell(cx + x, y + t, 1.2), SHELL, "round", bias=1, shadow=False)
    g.part(g.ell(cx, 53.4 + t, 2.6), WATER, "round", bias=.5)

    # ---- the wave's face, over the coil: foam on its lip, a curl at either end
    face = [(cx - 35, 78), (cx - 37, 71), (cx - 33, 67 - w * .5), (cx - 25, 70), (cx - 15, 74.4 - w * .4), (cx - 3, 73.4), (cx + 9, 75 - w * .5), (cx + 20, 72.4), (cx + 30, 68 + w * .4), (cx + 36, 71), (cx + 36, 78)]
    g.part(g.poly(face, smooth=True), SEA, "bevel", bevel=4, bias=.1)
    g.stroke([(x, y - .4) for x, y in face[1:-1]], FOAM)
    g.stroke([(x + 1, y + 2) for x, y in face[2:-2]], "#66dcd4", 200)
    for d in (-1, 1):
        x, y = cx + d * 31, 66 - (w if d < 0 else -w) * .5
        g.part(g.ell(x, y, 5), SEA, "round", bias=-1)
        g.part(g.ring(x, y, 5, 3.4, a0=150 if d < 0 else -60, a1=420 if d < 0 else 210), SEA, "round", bias=.8)
        g.stroke([(x + math.cos(math.radians(a)) * 6.6, y + math.sin(math.radians(a)) * 6.6) for a in range(-150 if d < 0 else -130, -20 if d < 0 else 0, 14)], FOAM)
    rnd = random.Random(5 + f)
    for _ in range(12):
        g.px(cx + rnd.uniform(-36, 34), 60 + rnd.uniform(-7, 8) + abs(rnd.random() * 2), rnd.choice((FOAM, GLEAM)), 230)

    # ---- the head
    for d in (-1, 1):   # fins for ears
        for a, ln in ((62, 9), (88, 8), (112, 6)):
            P = along(hx + d * 5.6, hy + 2, d * a)
            g.part(g.poly([P(0, -1.6), P(ln, 0), P(0, 1.6)]), CORAL, "round", bias=.2)
    g.part(g.limb([(cx, 27 + t), (cx, 33 + t)], 5, smooth=False), DEEP_SKIN, "round", bias=-.5)
    g.part(g.poly([(hx - 7, hy - 5), (hx, hy - 9), (hx + 7, hy - 5), (hx + 6.8, hy + 2.6), (hx + 3.4, hy + 7.4), (hx, hy + 9), (hx - 3.4, hy + 7.4), (hx - 6.8, hy + 2.6)], smooth=True), DEEP_SKIN, "round", bias=.9, gain=.6)
    # the parting
    for d in (-1, 1):
        g.part(g.poly([(hx - d * .6, hy - 9.6), (hx + d * 7, hy - 7), (hx + d * 8.4, hy), (hx + d * 7.4, hy + 6), (hx + d * 6.2, hy), (hx + d * 4, hy - 3.6), (hx - d * .4, hy - 5.4)]), hair, "bevel", bevel=2, bias=.3)
    for d in (-1, 1):
        ex = hx - .5 + d * 3.4
        for q in (-1, 0, 1):
            g.px(ex + q, hy - 1, "#0a2832")
        g.px(ex + d * 2, hy - 2, "#0a2832")
        g.px(ex + d * 2, hy, "#0a2832")
        g.stroke([(ex - d * 1, hy - 3.4), (ex + d * 2, hy - 4)], "#2a686e", smooth=False)
        if maelstrom:
            g.halo(ex, hy + 1, 5, GLEAM, 120)
            for yy in (0, 1, 2):
                for q in (-1, 0, 1):
                    g.px(ex + q, hy + yy, "#ffffff")
        else:
            for yy in (0, 1, 2):
                g.px(ex - d, hy + yy, "#ffffff")
                g.px(ex, hy + yy, ("#0a4a6a", "#1478a0", "#2cb4cc")[yy])
                g.px(ex + d, hy + yy, ("#0a4a6a", "#1478a0", "#7ae8ec")[yy])
            g.px(ex, hy, "#ffffff")
        g.px(ex + d, hy + 4, "#ff7c7e", 130)
    g.px(hx - .5, hy + 3, "#5cb0a6")
    for q in (-1.5, -.5, .5):
        g.px(hx + q, hy + 5.4, "#8a1a38")
    g.px(hx - .5, hy + 6.2, "#d63c58")
    # the crown: coral grown up from a gold band, a pearl at the brow
    for a, ln, x in ((-34, 12, -6), (-14, 15, -3), (14, 15, 3), (34, 12, 6), (0, 18, 0)):
        branch(g, hx + x, hy - 7 + abs(x) * .3, a, ln - (0, .6, .3)[f], 3.2)
    g.part(g.limb([(hx - 7.6, hy - 5.4), (hx, hy - 7.8), (hx + 7.6, hy - 5.4)], 2.8), TRIDENT, "round", bias=.2)
    g.part(g.ell(hx, hy - 7.2, 2.2), SHELL, "round", bias=.8)

    # ---- the arm that calls the sea, a pearl of it turning over the palm
    sh, el, ha = (cx - 10, 35 + t), (cx - 18, 42 + t), (cx - 26, 37 + t + (f == 1))
    g.part(g.limb([sh, el], [5.6, 4.4]), DEEP_SKIN, "round")
    g.part(g.limb([el, ha], [4.6, 3.4]), DEEP_SKIN, "round", bias=.3)
    g.part(g.limb([(cx - 20.6, 40.6 + t), (cx - 23.4, 38.8 + t)], 5.4, smooth=False), TRIDENT, "round")
    g.part(g.ell(ha[0], ha[1], 2.4), DEEP_SKIN, "round", bias=.4)
    ox, oy = ha[0] - .5, ha[1] - 9.4
    g.halo(ox, oy, 9, GLEAM, 70)
    g.part(g.ell(ox + .5, oy + .5, 5), WATER, "round", bias=(0, .3, .1)[f])
    g.dots([(ox - 2, oy - 2), (ox - 1, oy - 2), (ox - 2, oy - 1)], "#ffffff")
    for k in range(3):
        a = math.radians(f * 40 + k * 120)
        for q, c in ((0, FOAM), (.22, GLEAM), (.44, "#20a0ae")):
            g.px(ox + math.cos(a - q) * 7.8, oy + math.sin(a - q) * 7, c)

    # ---- pauldrons: shells
    for d in (-1, 1):
        x, y = cx + d * 11.4, 32 + t
        g.part(g.poly([(x - d * 5.4, y + .6), (x - d * 2, y - 4.6), (x + d * 3.6, y - 4.4), (x + d * 7, y + .4), (x + d * 5, y + 4), (x - d * 2.6, y + 4)], smooth=True), SHELL, "round", bias=-.1)
        for q in (-2, 1, 4):
            g.crease([(x - d * 3.6, y + 2.6), (x + d * q, y - 3.6)], -1, smooth=False)
        g.stroke([(x - d * 4 - .5, y + 3.4), (x - .5, y + 4.4), (x + d * 5 - .5, y + 3.4)], "#f4c44c")

    # ---- the trident and the arm that holds it
    if strike:
        hx2, hy2 = cx + 27, 43
        g.part(g.limb([(cx + 11, 35), (cx + 19, 41)], [5.8, 4.8]), DEEP_SKIN, "round")
        # the sea she throws: a breaking wave out of the prongs
        g.halo(132, 41, 22, "#20a0ae", 90)
        for k, (r, m, b) in enumerate(((33, SEA, -.2), (27, SEA, .7), (21, WATER, .4))):
            g.part(g.ell(121 - k * 1.5, 41, r + 4, r * 1.08) - g.ell(111 - k * 2, 42, r + 3, r * 1.12), m, "round", bias=b, line=k == 0, shadow=False)
        for a in range(-66, 70, 11):
            q = math.radians(a)
            x, y = 121 + math.cos(q) * 36.4, 41 + math.sin(q) * 35.4
            g.part(g.ell(x, y, 2.4 + (a % 3) * .3), WATER, "round", bias=1.6, line=False, shadow=False)
        rnd = random.Random(9)
        for _ in range(26):
            q = math.radians(rnd.uniform(-70, 70))
            r = rnd.uniform(10, 34)
            g.px(108 + math.cos(q) * r, 41 + math.sin(q) * r, rnd.choice((FOAM, GLEAM)))
        for k, yy in enumerate((30, 53, 58)):
            g.stroke([(cx + 30 + k * 5, yy), (cx + 48 + k * 7, yy - .6)], "#66dcd4", smooth=False)
        trident(g, hx2, hy2, 91, 34, back=24, k=1.15)
        g.part(g.limb([(cx + 19, 41), (hx2, hy2)], [5, 4]), DEEP_SKIN, "round", bias=.3)
        g.part(g.limb([(cx + 21.4, 41.8), (cx + 24, 42.4)], 5.8, smooth=False), TRIDENT, "round")
        g.part(g.ell(hx2, hy2, 2.8), DEEP_SKIN, "round", bias=.4)
    else:
        tx = cx + 23.6
        g.part(g.limb([(cx + 11, 35 + t), (cx + 18.6, 44 + t)], [5.6, 4.6]), DEEP_SKIN, "round", bias=-.1)
        trident(g, tx, 46 + t, 3, 20, back=26)
        g.part(g.limb([(cx + 18.6, 44 + t), (tx - .6, 43 + t)], [4.8, 3.8]), DEEP_SKIN, "round", bias=.2)
        g.part(g.limb([(cx + 20, 43.8 + t), (cx + 21.4, 43.5 + t)], 5.6, smooth=False), TRIDENT, "round")
        g.part(g.ell(tx, 43 + t, 2.6), DEEP_SKIN, "round", bias=.3)
    return g.image()



# ---- her shots: the sea, sharpened. The tridents are aimed; the orbs, bubbles and crests are to swim through

def _trident_shot(f, mat, tip, trail, glow):
    g = _shot()
    g.halo(21, 15.5, 9, glow, 80)
    for s in (-1, 1):
        pts = [(x, 15.5 + s * (1.6 + 2.2 * math.sin(x * .55 + f * 2.1 + (s > 0) * 1.6))) for x in range(0, 15, 2)]
        g.stroke(pts, trail, 220)
    trident(g, 9, 16, 90, 7.4, back=7, mat=mat, tip=tip, k=.76)
    return g.image()


def trident_bolt(f):
    return _trident_shot(f, TRIDENT, WATER, "#7ae8ec", "#7af4ff")


VIOLET = ramp("#160838", "#3c1c84", "#7044cc", "#a884f4", "#e0ccff", "#ffffff")


def riptide_trident(f):
    """The one that spins you round: violet, the water wound about it."""
    g = _shot()
    g.halo(18, 15.5, 11, "#a070ff", 90)
    trident(g, 9, 16, 90, 7.4, back=7, mat=VIOLET, tip=WATER, k=.76)
    for c, k in (("#a884f4", 0), ("#e0ccff", math.pi)):
        # a ribbon of water wound about the shaft: only the turns on this side of it show
        for q in range(0, 100):
            x = 1 + q * .2
            a = x * .62 + k - f * 2.1
            if math.cos(a) > -.35:
                g.px(x, 15.5 + math.sin(a) * (3.4 + x * .16), c, 240)
    return g.image()


def tide_orb(f):
    """A globe of the sea, a wave breaking inside it."""
    g = _shot()
    g.halo(15.5, 15.5, 15, "#20a0ae", 70)
    g.part(g.ell(16, 16, 11.4), SEA, "round", bias=.1)
    q = (0, 2, 4)[f]
    low = [(5, 18), (9, 15 + math.sin(q) * 1.4), (13, 17 + math.sin(q + 1) * 1.4), (18, 14.6 + math.sin(q + 2) * 1.4), (23, 16.6 + math.sin(q + 3) * 1.4), (27, 15)]
    g.part(g.poly(low + [(27, 28), (5, 28)]) & g.ell(16, 16, 9.6), WATER, "bevel", bevel=3, bias=-.2, line=False, shadow=False)
    g.stroke(low[1:-1], FOAM)
    g.part(g.ring(16, 16, 10.6, 1.6), WATER, "round", bias=.4, line=False, shadow=False)
    g.dots([(10, 9), (11, 8), (12, 8), (9, 10), (9, 11)], "#ffffff")
    for k in range(3):
        a = math.radians(k * 120 + f * 40)
        g.part(g.ell(16 + math.cos(a) * 13.4, 16 + math.sin(a) * 13.4, 1.5), WATER, "round", bias=1, line=False, shadow=False)
    return g.image()


def bubble(f):
    """Thin and bright, a colour or two sliding round it."""
    g = _shot()
    k = (0, .7, .3)[f]
    for y in range(32):
        for x in range(32):
            d = math.hypot((x - 15.5) / (1 + k * .03), (y - 15.5) * (1 + k * .03))
            if d < 10.6:   # deep in the middle, clearer to the skin (solid: the client blackens what's see-through)
                g.px(x, y, ("#0e5a78", "#14708e", "#1c88a4", "#36a6be")[min(3, int((d / 10.6) ** 2 * 4))])
    for a in range(0, 360, 4):
        q = math.radians(a)
        r = 11 + k * .6
        s = math.sin(q * 2 + f * 2.1)
        g.px(15.5 + math.cos(q) * r, 15.5 + math.sin(q) * (22 - r), "#ffc4e8" if s > .6 else "#c8b4ff" if s > .1 else "#bff4ff")
    g.dots([(9, 11), (9, 10), (10, 9), (11, 8), (12, 8), (10, 10)], "#ffffff")
    g.dots([(20, 22), (21, 21), (22, 20)], "#dffcff", 230)
    g.part(g.ell(25.5, 7 - k, 2), WATER, "round", bias=1, line=False, shadow=False)
    return g.image()


def undertow(f):
    """A whirlpool: arms of foam turning into a black eye (it spins: SPIN)."""
    g = _shot()
    g.halo(15.5, 15.5, 15.6, "#20a0ae", 80)
    g.part(g.ell(16, 16, 13), SEA, "round", bias=-.7)
    for k in range(3):
        for j, (m, b, wd) in enumerate(((WATER, -.4, 4.2), (WATER, .7, 2.2))):
            pts = []
            for q in range(0, 9):
                a = math.radians(k * 120 + q * 26 + j * 8)
                r = 14.4 - q * 1.35
                pts.append((16 + math.cos(a) * r, 16 + math.sin(a) * r))
            g.part(g.limb(pts, [.8, wd, wd, wd * .8, wd * .7, wd * .5, 1.2, .9, .8]), m, "round", bias=b + (0, .3, .15)[f], line=False, shadow=False)
    g.part(g.ell(16, 16, 3.6), SOOT, "flat", bias=-1.6, shadow=False)
    g.dots([(15, 15), (16, 16)], "#7af4ff" if f == 1 else "#1478a0")
    return g.image()


def wave_crest(f):
    """A wave with its lip curling over: it rolls out and washes back."""
    g = _shot()
    g.halo(20, 15.5, 11, "#20a0ae", 70)
    w = (0, .8, .4)[f]
    g.part(g.ell(12, 16, 16.4, 15.4) - g.ell(4, 16, 17.4, 17.6), SEA, "round", bias=.1)
    g.part(g.ell(13.4, 16, 14.6, 12.4) - g.ell(7.4 - w, 16, 15.6, 14.4), WATER, "round", bias=.4, line=False, shadow=False)
    for k, a in enumerate(range(-66, 67, 22)):
        q = math.radians(a)
        g.part(g.ell(12 + math.cos(q) * (16.2 + w * (k % 2)), 16 + math.sin(q) * 14.8, 2.1 - abs(a) * .01), WATER, "round", bias=1.7, line=False, shadow=False)
    for k in range(5):
        g.px(9 - k % 2 * 3 - w * 2, 6 + k * 4.7, FOAM if k % 2 else GLEAM)
    return g.image()


# =================================================================================================
# III. Pyrrhax, the Forge Tyrant: a mountain that learned to use a forge. Burnt rock split by the melt
# under it, ram's horns, a crater smoking on each shoulder blade, an anvil strapped to one shoulder, a
# smith's apron, one fist like a boulder and a cleaver still white from the fire. In his Molten Core
# the rock has gone: he is the melt, with a few plates of it afloat on him.

ROCK = ramp("#0e0608", "#2c161a", "#50302e", "#805246", "#b88468", "#f0caa4")
CRUST = ramp("#140406", "#38100e", "#641e12", "#983816", "#d86420", "#ffa848")
MAGMA = ramp("#8a1604", "#e0400a", "#ff8018", "#ffc038", "#fff098", "#ffffff")
RAM = ramp("#1a1010", "#4a3830", "#8a7058", "#c4a884", "#f0dcb8", "#ffffff")
HIDE = ramp("#120806", "#381a10", "#663018", "#965028", "#c88048", "#f4c088")
ANVIL = ramp("#08080e", "#1e1e2a", "#3a3c4c", "#62667c", "#9ca2b8", "#e4e8f4")


def vein(g, pts, hot=0, wide=False):
    """A crack with the melt showing in it."""
    if wide:
        g.stroke([(x + 1, y) for x, y in pts], "#e0400a", smooth=False)
        g.stroke([(x, y + 1) for x, y in pts], "#ff8018", smooth=False)
    g.stroke(pts, ("#ff8018", "#ffc038", "#fff098")[min(2, hot)], smooth=False)


def cleaver(g, x, y, deg, ln, hot=0.0, k=1.0):
    """His blade: a slab with a hooked back, dark at the tang and white at the edge."""
    P = along(x, y, deg)
    g.part(g.limb([P(-11 * k, 0), P(6, 0)], 3.6 * k, smooth=False), HIDE, "round")
    for u in (-9, -6, -3):
        g.crease([P(u * k, -2), P(u * k + 1.4, 2)], -1, smooth=False)
    g.part(g.ell(*P(-12 * k, 0), 3 * k), ANVIL, "round", bias=.3)
    slab = [P(4 * k, -3.6 * k), P(10 * k, -7 * k), P(ln * .55, -7.6 * k), P(ln * .62, -10.6 * k), P(ln * .7, -7 * k), P(ln, -5.4 * k), P(ln * .93, 1 * k), P(ln * .8, 6.6 * k), P(10 * k, 6 * k), P(4 * k, 3 * k)]
    g.part(g.poly(slab), MAGMA, "bevel", bevel=3.4 * k, bias=-.9 + hot)
    g.part(g.poly([P(ln * .4, 3.4 * k), P(ln * .6, -.6 * k), P(ln * .8, -2.4 * k), P(ln * .97, -4 * k), P(ln * .91, .8 * k), P(ln * .79, 5.4 * k), P(ln * .4, 5.2 * k)]), MAGMA, "round", bias=.5 + hot, line=False, shadow=False)
    for u, v in ((.58, -5.4), (.66, -3.6), (.74, -5), (.5, .8), (.62, 2.6), (.84, -3)):
        g.stroke([P(ln * u, v * k), P(ln * u + 3 * k, (v + 1) * k)], "#e0400a", 210, smooth=False)
    dark = [P(4.6 * k, -3 * k), P(10 * k, -6 * k), P(ln * .52, -6.4 * k), P(ln * .44, -1 * k), P(ln * .5, 1.4 * k), P(ln * .3, 1 * k), P(ln * .26, 3.4 * k), P(9 * k, 2.6 * k), P(4.6 * k, 2 * k)]
    g.part(g.poly(dark), ANVIL, "bevel", bevel=1.8 * k, bias=.1, line=False, shadow=False)
    g.stroke([P(11 * k, 5.4 * k), P(ln * .8, 5.8 * k), P(ln * .92, .8 * k)], "#ffffff", smooth=False)
    g.part(g.limb([P(5 * k, -5.6 * k), P(5 * k, 5 * k)], 3 * k, smooth=False), ANVIL, "round", bias=.3)


def boulder_fist(g, x, y, r, mat, hot):
    g.part(g.ell(x, y, r, r * .94), mat, "round", bias=.1, gain=1.2)
    for k in (-1, 0, 1):
        g.part(g.ell(x + k * r * .56, y + r * .58, r * .36, r * .42), mat, "round", bias=.3)
    vein(g, [(x - r * .6, y - r * .3), (x - 1, y - 1), (x + 1, y - r * .5), (x + r * .6, y - r * .1)], hot)


def pyrrhax(frame=0, strike=False, molten=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 38 + (5 if strike else 0)
    t = (0, -1, 0)[f] + (2 if strike else 0)
    rock = CRUST if molten else ROCK
    hot = (0, 2, 1)[f] if not molten else 2
    g.shadow_on_floor(cx, 77.4, 30, 2.6, 100)
    # the floor melting where he stands
    for k, (x, y, rx, ry, b) in enumerate(((0, 77.4, 31, 2.2, -1.6), (-12, 77.6, 13, 1.6, -.5), (12, 77.6, 14, 1.6, -.6), (1 - f, 77.8, 9, 1.1, .7))):
        g.part(g.ell(cx + x, y, rx, ry), MAGMA, "flat", bias=b, line=False, shadow=False)

    # ---- the craters on his back, alight
    for d in (-1, 1):
        x, y = cx + d * 17, 17 + t
        fl = (0, 2.4, 1)[(f + (d > 0)) % 3]
        flame(g, x - 2.6, y + 1, (15 if molten else 8) + fl, 3, d * 1.6 - fl * .5, MAGMA)
        flame(g, x + 2.4, y + 1, (12 if molten else 10) - fl, 3, d * 2 + fl * .5, MAGMA)
        g.part(g.poly([(x - 5, y), (x + 5, y), (x + 9, y + 16), (x - 9, y + 16)]), rock, "round", bias=-.2)
        g.part(g.ell(x, y, 5.4, 1.8), MAGMA, "flat", bias=1)
        vein(g, [(x + d * 1, y + 2), (x + d * 3 - 1, y + 6), (x + d * 1, y + 9)], hot)

    # ---- legs: short, bowed
    for d in (-1, 1):
        kx, fx = cx + d * 13, cx + d * 13.6
        g.part(g.limb([(cx + d * 8, 56), (kx + d * 1, 64), (fx, 73)], [14, 12.4, 11]), rock, "round", bias=-.1)
        g.part(g.poly([(fx - d * 7, 77.6), (fx - d * 6.6, 71.6), (fx + d * 6, 71), (fx + d * 10, 74), (fx + d * 10.6, 77.6)]), rock, "round", bias=.2)
        for q in (2, 5.6, 9):
            g.part(g.poly([(fx + d * q - 1.8, 77.8), (fx + d * q, 73.6), (fx + d * q + 1.8, 77.8)]), RAM, "round", bias=-.2, shadow=False)
        vein(g, [(kx - d * 2, 61), (kx + d * 1, 65), (kx - d * 1, 68), (kx + d * 2, 71)], hot)

    # ---- the trunk
    g.part(g.poly([(cx - 24, 30 + t), (cx - 12, 23 + t), (cx + 12, 23 + t), (cx + 24, 30 + t), (cx + 22, 44 + t), (cx + 17, 60), (cx, 65), (cx - 17, 60), (cx - 22, 44 + t)], smooth=True), rock, "round", bias=.1, gain=1.15)
    if molten:
        g.part(g.poly([(cx - 19, 33 + t), (cx, 28 + t), (cx + 19, 33 + t), (cx + 16, 50), (cx, 60), (cx - 16, 50)], smooth=True), MAGMA, "round", bias=(0, .5, .25)[f], line=False, shadow=False)
        # what's left of the shell, floating on it
        for pts in ([(-18, 33), (-8, 30), (-5, 36), (-12, 41), (-19, 39)], [(18, 33), (9, 30), (5, 35), (12, 40), (19, 39)], [(-15, 45), (-8, 43), (-5, 49), (-12, 53)], [(15, 45), (8, 43), (6, 50), (12, 53)], [(-3, 53), (4, 52), (3, 58), (-2, 59)]):
            q = math.sin(f * 2.1 + pts[0][0]) * .7
            g.part(g.poly([(cx + x, y + t + q) for x, y in pts]), ROCK, "bevel", bevel=1.8, bias=.1)
    else:
        # chest plates of rock, the melt between them
        for d in (-1, 1):
            g.part(g.poly([(cx + d * 1.4, 31 + t), (cx + d * 10, 28 + t), (cx + d * 19, 33 + t), (cx + d * 17, 41 + t), (cx + d * 8, 44 + t), (cx + d * 1.4, 41 + t)]), rock, "bevel", bevel=3.4, bias=.4)
            vein(g, [(cx + d * 20 - .5, 34 + t), (cx + d * 18 - .5, 42 + t), (cx + d * 9 - .5, 45 + t), (cx + d * 3 - .5, 42 + t)], hot, True)
        g.halo(cx - .5, 37 + t, 13, "#ff8018", 70)
        # his heart, in the split between them
        g.part(g.poly([(cx, 28 + t), (cx + 3, 34 + t), (cx + 5.4, 37 + t), (cx + 2.4, 40 + t), (cx + 1, 47 + t), (cx - 2, 41 + t), (cx - 5.4, 38 + t), (cx - 2.6, 34 + t)]), MAGMA, "round", bias=(.3, 1.1, .7)[f], shadow=False)
        # the apron, scorched along its hem, a row of tools in its belt
        g.part(g.poly([(cx - 13, 49), (cx + 13, 49), (cx + 12, 62), (cx + 7, 70), (cx + 2, 67), (cx - 3, 71), (cx - 8, 68), (cx - 12, 62)]), HIDE, "bevel", bevel=3)
        for x in (-7, 0, 6):
            g.crease([(cx + x, 54), (cx + x * 1.05, 66)], -1)
        for x, y in ((-12, 63), (-8, 67), (-3, 70), (2, 66), (7, 69), (11, 63)):
            g.px(cx + x, y, "#ff8018")
            g.px(cx + x, y - 1, "#ffc038" if (x + f) % 2 else "#e0400a")
        g.part(g.poly([(cx - 15, 47.4), (cx + 15, 47.4), (cx + 14.6, 52), (cx - 14.6, 52)]), ANVIL, "bevel", bevel=1.6)
        for x in (-10, 10):
            g.part(g.ell(cx + x, 49.8, 1.6), BRONZE, "round", bias=.4)
        g.part(g.poly([(cx - 5, 45.6), (cx + 5, 45.6), (cx + 6, 50), (cx, 55), (cx - 6, 50)]), BRONZE, "bevel", bevel=1.6, bias=.2)
        g.part(g.ell(cx, 49.6, 2), MAGMA, "round", bias=.8, shadow=False)

    # ---- the arm with the fist (the viewer's left)
    mat = MAGMA if molten else rock
    b = -.7 if molten else 0
    g.part(g.limb([(cx - 23, 34 + t), (cx - 30, 47 + t)], [14, 11]), mat, "round", bias=b)
    g.part(g.limb([(cx - 30, 47 + t), (cx - 27, 60 + t)], [11.4, 13]), rock, "round", bias=.2)
    g.part(g.limb([(cx - 34, 54.6 + t), (cx - 22, 56 + t)], 4.4, smooth=False), ANVIL, "round", bias=.1)
    for x in (-32, -28, -24):
        g.px(cx + x, 55 + t, "#ff8018")
    boulder_fist(g, cx - 27, 65 + t, 9, rock, hot)

    # ---- shoulders: bare rock on one, the anvil strapped to the other
    x, y = cx - 23, 30 + t
    g.part(g.ell(x, y, 10, 8.6), rock, "round", bias=.3)
    for a in (-58, -28, 2):
        P = along(x - 2, y + 1, a)
        g.part(g.poly([P(5, -2.8), P(13, 0), P(5, 2.8)]), rock, "bevel", bevel=1.6, bias=.4)
    vein(g, [(x - 6, y + 1), (x - 1, y + 3), (x + 2, y - 1), (x + 6, y + 2)], hot, True)
    x = cx + 23
    g.part(g.ell(x, y + 1, 10, 8.6), rock, "round", bias=.1)
    g.part(g.poly([(x - 11, y - 9), (x + 9, y - 9), (x + 14.6, y - 6.6), (x + 8, y - 3), (x + 4.4, y - 1), (x + 4.4, y + 2), (x + 8, y + 5), (x - 8, y + 5), (x - 4.4, y + 2), (x - 4.4, y - 1), (x - 11, y - 3.4)]), ANVIL, "bevel", bevel=2.2, bias=.2)
    g.stroke([(x - 10, y - 8.6), (x + 9, y - 8.6)], "#ffc038" if hot else "#ff8018", smooth=False)
    g.part(g.limb([(x - 8, y + 4), (cx + 12, 45 + t)], 2.6, smooth=False), HIDE, "round")

    # ---- the head, sunk between them
    hx, hy = cx, 22 + t
    fl = (0, 2, 1)[f]
    for k, (dx, h) in enumerate(((-6, 9), (6, 10), (-2.6, 13), (3, 14), (0, 17))):
        flame(g, hx + dx, hy - 5, h * (1.0 if molten else .74) + (fl if k % 2 else -fl) * .8, 3.2, (k - 2) * .6 + (f - 1), MAGMA)
    for d in (-1, 1):
        g.part(g.limb([(hx + d * x, hy + y) for x, y in ((6, -4), (13, -8), (19, -3), (18, 5), (13.4, 6.4))], [6, 6.4, 5.2, 3.4, 1]), RAM, "round", bias=.1)
        for x, y in ((9, -6), (12, -7.4), (15.4, -6.6), (18, -3.4), (18.4, .4)):
            g.crease([(hx + d * (x - 1), hy + y - 2.4), (hx + d * (x + .4), hy + y + 2.4)], -1, smooth=False)
        g.px(hx + d * 13.4 - .5, hy + 6, "#ff8018")
    g.part(g.poly([(hx - 8.4, hy - 5), (hx, hy - 8), (hx + 8.4, hy - 5), (hx + 9.4, hy + 2), (hx + 8, hy + 10), (hx + 3, hy + 13), (hx - 3, hy + 13), (hx - 8, hy + 10), (hx - 9.4, hy + 2)], smooth=False), rock, "round", bias=.4, gain=1.2)
    # brow, eyes, the furnace of a mouth
    g.part(g.poly([(hx - 9.6, hy - 3.4), (hx, hy - .6), (hx + 9.6, hy - 3.4), (hx + 8.4, hy + .4), (hx + 1.4, hy + 2.6), (hx - 1.4, hy + 2.6), (hx - 8.4, hy + .4)]), rock, "bevel", bevel=1.6, bias=.6)
    for d in (-1, 1):
        ex = hx - .5 + d * 4.6
        g.halo(ex, hy + 2.6, 4, "#ff8018", 130)
        g.dots([(ex - 1, hy + 2), (ex, hy + 2), (ex + 1, hy + 2)], "#fff098")
        g.dots([(ex, hy + 3), (ex - d, hy + 3)], "#ffffff")
        g.px(ex + d * 2, hy + 1, "#ffc038")
    jaw = 1.4 if strike or f == 1 else 0
    g.part(g.poly([(hx - 6.4, hy + 5.6), (hx + 6.4, hy + 5.6), (hx + 5.6, hy + 10 + jaw), (hx + 2, hy + 11.6 + jaw), (hx - 2, hy + 11.6 + jaw), (hx - 5.6, hy + 10 + jaw)]), CRUST, "flat", bias=-1.6, shadow=False)
    g.part(g.poly([(hx - 4.6, hy + 8.4), (hx - 2, hy + 7.4), (hx, hy + 8.2), (hx + 2, hy + 7.4), (hx + 4.6, hy + 8.4), (hx + 4, hy + 10.4 + jaw), (hx, hy + 11.4 + jaw), (hx - 4, hy + 10.4 + jaw)]), MAGMA, "round", bias=(-.2, .5, .1)[f], line=False, shadow=False)
    for x in (-5, -2.4, 0, 2.4, 5):
        g.part(g.poly([(hx + x - 1.2, hy + 5), (hx + x + 1.2, hy + 5), (hx + x, hy + 8)]), RAM, "round", bias=.4, line=False, shadow=False)
    for x in (-4, 4):
        g.part(g.poly([(hx + x - 1.4, hy + 12 + jaw), (hx + x + 1.4, hy + 12 + jaw), (hx + x * 1.1, hy + 7 + jaw)]), RAM, "round", bias=.5, line=False, shadow=False)

    # ---- the cleaver and the arm behind it
    if strike:
        hx2, hy2 = cx + 34, 52
        g.halo(120, 66, 24, "#ff8018", 120)
        # the floor split open and the melt thrown up along it
        for k, (x, h, wd, ln) in enumerate(((98, 13, 4, -2), (108, 22, 5, -1), (119, 31, 6, 2), (131, 26, 5.6, 3), (142, 18, 5, 4), (151, 10, 4, 4))):
            flame(g, x, 78, h, wd, ln, MAGMA)
        g.part(g.poly([(84, 78), (92, 74.6), (104, 76), (118, 73.4), (134, 75.6), (148, 74), (159, 78)]), ROCK, "bevel", bevel=2, bias=.2)
        g.stroke([(86, 77), (100, 76), (118, 76.4), (136, 77), (156, 77.4)], "#ffc038", smooth=False)
        for x, y, r in ((106, 48, 2.6), (128, 36, 3.2), (142, 44, 2.4), (150, 56, 2.8), (117, 34, 1.8), (155, 40, 1.6)):
            g.part(g.poly([(x - r, y + .4), (x - r * .2, y - r), (x + r, y - .6), (x + r * .5, y + r)]), ROCK, "bevel", bevel=1, bias=.5)
            g.px(x, y, "#ffc038")
        sparks(g, 126, 48, 26, 30, 4, ("#fff098", "#ffc038", "#ff8018"))
        g.part(g.limb([(cx + 23, 38), (cx + 31, 46)], [14, 11.4]), mat, "round", bias=b)
        cleaver(g, hx2 + 2, hy2 + 1, 111, 52, hot=.6, k=1.2)
        g.part(g.limb([(cx + 29, 45), (hx2 + 1, hy2)], [11.4, 11]), rock, "round", bias=.2)
        boulder_fist(g, hx2 + 2, hy2, 6.6, rock, 2)
    else:
        hx2, hy2 = cx + 29, 58 + t
        g.part(g.limb([(cx + 24, 36 + t), (cx + 30, 48 + t)], [13, 11]), mat, "round", bias=b - .1)
        cleaver(g, hx2 + 1, hy2, 9, 42, hot=(0, .5, .25)[f])
        g.part(g.limb([(cx + 30, 48 + t), (hx2, hy2 - 1)], [11, 11]), rock, "round", bias=.1)
        g.part(g.limb([(cx + 25, 52 + t), (cx + 35, 51.4 + t)], 3.8, smooth=False), ANVIL, "round", bias=.1)
        boulder_fist(g, hx2, hy2 + 1, 6.4, rock, hot)
    rnd = random.Random(30 + f)
    for _ in range(14 if molten else 7):
        g.px(cx + rnd.uniform(-37, 37), rnd.uniform(3, 60), rnd.choice(("#ffc038", "#ff8018", "#fff098")), 230)
    return g.image()



# ---- his shots: everything he throws is molten, and leaves the floor so

def magma_ball(f):
    """A clot of the melt, its crust breaking up, fire streaming off it."""
    g = _shot()
    g.halo(19, 15.5, 13, "#ff8018", 80)
    for k, (y, ln) in enumerate(((9, 12), (15.5, 17), (22, 11))):
        n = ln + (f + k) % 3 * 1.6
        g.part(g.poly([(20, y - 3.6), (20 - n * .5, y - 1.8 + (f - 1) * .7), (max(1, 19 - n), y + (f - 1)), (20 - n * .5, y + 2), (20, y + 3.6)], smooth=True), MAGMA, "round", bias=-.5, line=False, shadow=False)
    g.part(g.ell(20.4, 16, 9.8), MAGMA, "round", bias=(.2, .8, .5)[f])
    for k, (a, r, s) in enumerate(((20, 6, 3.4), (110, 6, 3), (200, 5.4, 3.4), (285, 6.4, 3), (330, 7, 2))):
        q = math.radians(a + f * 9)
        x, y = 20.4 + math.cos(q) * r, 16 + math.sin(q) * r
        g.part(g.poly([(x - s, y - s * .3), (x - s * .2, y - s * .8), (x + s * .9, y - s * .3), (x + s * .6, y + s * .7), (x - s * .5, y + s * .7)]) & g.ell(20.4, 16, 9), ROCK, "bevel", bevel=1, bias=.1, line=False, shadow=False)
    return g.image()


def cinder(f):
    """A hot coal, spitting."""
    g = _shot()
    g.halo(20, 15.5, 8, "#ff8018", 110)
    for k, y in enumerate((13, 18)):
        g.stroke([(15, y), (9 - (f + k) % 3, y + (k * 2 - 1) * .8), (3 + (f + k) % 3, y)], ("#ff8018", "#e0400a")[k], 235)
    g.part(g.poly([(12, 13), (17, 9.6), (24, 10.6), (28.6, 16), (24, 21), (17, 22), (12.6, 19)]), ROCK, "bevel", bevel=2.6, bias=.1)
    vein(g, [(13, 16), (17, 14), (19, 17), (23, 15), (27, 16)], (0, 2, 1)[f], True)
    g.dots([(18, 19), (22, 12)], "#ffc038")
    return g.image()


def ember(f):
    """A tongue of fire, white at its head."""
    g = _shot()
    g.halo(20, 15.5, 8, "#ff8018", 120)
    w = (-1.4, 1.2, 0)[f]
    g.part(g.poly([(1.6, 15.6 + w), (8, 12.6), (12, 13.4), (16, 9.6), (24, 10.4), (28.6, 16), (24, 21.6), (16, 22), (11, 18.6), (7, 19.4 - w)], smooth=True), MAGMA, "round", bias=-.5)
    g.part(g.poly([(9, 16 + w * .6), (16, 12.6), (24, 13), (26.8, 16), (24, 19), (16, 19)], smooth=True), MAGMA, "round", bias=1.2, line=False, shadow=False)
    g.dots([(4 + f, 12), (6 - f, 21)], "#ffc038")
    return g.image()


def molten_drop(f):
    """What falls off him: a drop, stretched as it flies."""
    g = _shot()
    s = (0, 1, .5)[f]
    g.halo(20, 15.5, 8, "#ff8018", 90)
    g.part(g.poly([(4 - s, 16), (12, 14), (18, 9.4 + s * .5), (25, 10.4), (28 + s, 16), (25, 21.6), (18, 22.6 - s * .5), (12, 18)], smooth=True), MAGMA, "round", bias=.1)
    g.dots([(19, 12), (20, 12), (18, 13)], "#ffffff")
    g.part(g.ell(3.4 + s, 16.4, 1.5), MAGMA, "round", bias=.3)
    return g.image()


def slag_boulder(f):
    """Half the forge's floor, thrown: it turns as it comes (SPIN)."""
    g = _shot()
    g.halo(15.5, 15.5, 15.6, "#ff8018", 90)
    pts = [(16 + math.cos(math.radians(a)) * r, 16 + math.sin(math.radians(a)) * r) for a, r in ((0, 13.4), (38, 12), (74, 13.6), (112, 12), (150, 13.4), (190, 12.2), (228, 13.6), (268, 12.4), (308, 13.6), (336, 12))]
    g.part(g.poly(pts), ROCK, "bevel", bevel=5, bias=.3)
    hot = (0, 2, 1)[f]
    vein(g, [(4, 13), (9, 15), (12, 12), (17, 16), (21, 13), (27, 17)], hot, True)
    vein(g, [(16, 16), (14, 21), (17, 24), (15, 28)], hot, True)
    vein(g, [(12, 12), (14, 7), (12, 4)], hot, True)
    g.part(g.ell(16.6, 16, 3), MAGMA, "round", bias=(.2, 1, .6)[f], shadow=False)
    for x, y in ((8, 8), (22, 8), (23, 22), (8, 21)):
        g.crease([(x, y), (x + 2, y + 1)], -1, smooth=False)
    return g.image()


def meteor(f):
    """Out of the sky: a black head in a shroud of fire."""
    g = _shot()
    g.halo(22, 15.5, 11, "#ff8018", 100)
    w = (0, 1.4, -1)[f]
    g.part(g.poly([(0, 13 + w), (7, 11.6), (5, 7.6 - w * .5), (14, 8), (20, 4.8), (28, 8.6), (31.6, 16), (28, 23.4), (20, 27), (13, 23.6), (4, 25 + w * .5), (8, 20), (1, 18.6 - w)], smooth=True), MAGMA, "round", bias=-.9)
    g.part(g.poly([(5, 16 + w), (13, 11), (22, 7.4), (29.6, 12), (30.4, 16), (29.6, 20), (22, 24.4), (13, 20.6)], smooth=True), MAGMA, "round", bias=.5, line=False, shadow=False)
    g.part(g.poly([(15.4, 14), (19, 10.4), (25, 10.6), (28.4, 15), (26.6, 20), (21, 21.8), (16.4, 19.4)]), ROCK, "bevel", bevel=2.4, bias=.1)
    vein(g, [(17, 16), (21, 17), (23, 14), (27, 15)], (1, 2, 2)[f])
    return g.image()


# =================================================================================================
# IV. Chronarch, the Hour Thief: nobody is under the hood, only a clock. A stolen hourglass for a
# chest, the hours of others sewn in the robe as stars, brass arms jointed on gears, the two hands
# torn off a tower's clock for blades, and that clock's own dial turning behind him. Reversed, it all
# goes magenta, the sand runs up and the dial has come apart.

NIGHT_ROBE = ramp("#07051c", "#181244", "#302478", "#5040b0", "#8474e0", "#c8c0ff")
ROSE_ROBE = ramp("#1a0418", "#420c42", "#7c1c72", "#b83aa0", "#f07cd0", "#ffd0f4")
LINING = ramp("#04030e", "#0c0826", "#1a1240", "#2c2060", "#443488", "#6a58b8")
CLOCK = ramp("#22100a", "#643612", "#ac6c20", "#e4a63a", "#ffdc7c", "#fffbe0")
DIAL = ramp("#5c4630", "#a88c64", "#e0c898", "#fbecc8", "#fffaea", "#ffffff")
CYAN = ramp("#06304a", "#0c6c94", "#1eb0d4", "#6ae4f4", "#c8fcff", "#ffffff")
PINK = ramp("#4a0638", "#98186c", "#e03c9c", "#ff80c4", "#ffd0ec", "#ffffff")
SAND = ramp("#6e4410", "#b87c20", "#f0b840", "#ffe07c", "#fff6c8", "#ffffff")


def gear(g, x, y, r, teeth, turn, mat=CLOCK, hub=None, bias=0.0, wide=2.4):
    """A toothed wheel: rim, spokes and hub."""
    for k in range(teeth):
        P = along(x, y, turn + k * 360 / teeth)
        g.part(g.poly([P(r - 1.6, -wide * .62), P(r + 1.5, -wide * .56), P(r + 1.5, wide * .56), P(r - 1.6, wide * .62)]), mat, "flat", bias=bias + .1, shadow=False)
    g.part(g.ell(x, y, r), mat, "round", bias=bias, gain=1.1)
    if r > 4:
        g.part(g.ell(x, y, r * .62), LINING, "flat", bias=-.4, shadow=False)
        for k in range(3):
            P = along(x, y, turn + k * 60)
            g.part(g.limb([P(-r * .66, 0), P(r * .66, 0)], max(1.3, r * .2), smooth=False), mat, "round", bias=bias, line=False, shadow=False)
    g.part(g.ell(x, y, max(1.2, r * .26)), hub or mat, "round", bias=.6, shadow=False)


def clock_hand(g, x, y, deg, ln, mat=CLOCK, edge=CYAN, k=1.0):
    """One of his blades: a clock's hand, pierced, with a spade for a point."""
    P = along(x, y, deg)
    g.part(g.limb([P(-8 * k, 0), P(ln * .6, 0)], [2.2 * k, 2.8 * k], smooth=False), mat, "round")
    g.part(g.ring(*P(-9 * k, 0), 2.4 * k, 1.8 * k), mat, "round", bias=.2)
    g.part(g.ring(*P(ln * .5, 0), 3.8 * k, 2.2 * k), mat, "round", bias=.2)
    g.part(g.poly([P(ln * .6, -1.8 * k), P(ln * .66, -5.6 * k), P(ln * .8, -3.6 * k), P(ln, 0), P(ln * .8, 3.6 * k), P(ln * .66, 5.6 * k), P(ln * .6, 1.8 * k)]), edge, "bevel", bevel=2 * k, bias=.1)
    g.part(g.poly([P(ln * .62, -1.1 * k), P(ln * .82, 0), P(ln * .62, 1.1 * k)]), mat, "round", bias=.3, line=False, shadow=False)


def chronarch(frame=0, strike=False, reversal=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 39 + (4 if strike else 0)
    t = (0, -1, -2)[f] if not strike else 0
    robe = ROSE_ROBE if reversal else NIGHT_ROBE
    glow = PINK if reversal else CYAN
    gl, gl2 = ("#ff80c4", "#ffd0ec") if reversal else ("#6ae4f4", "#c8fcff")
    way = -1 if reversal else 1
    hx, hy = cx, 21 + t
    g.shadow_on_floor(cx, 77.6, 20, 2, 80)

    # ---- the tower's dial behind him, turning a tick a frame
    dx, dy, R = cx, 31 + t * .4, 26.6
    g.halo(dx - .5, dy, 33, gl, 34)
    tick = way * f * 10
    segs = [(-180, 180)] if not reversal else [(-168, -112), (-98, -34), (-20, 30), (150, 184)]
    for k, (a0, a1) in enumerate(segs):
        push = 0 if not reversal else 1.6 + (k % 2) * 1.2
        m = math.radians((a0 + a1) / 2)
        ox, oy = dx + math.cos(m) * push, dy + math.sin(m) * push
        g.part(g.ring(ox, oy, R, 6.4, a0=a0 + tick * .3, a1=a1 + tick * .3), CLOCK, "round", bias=-.5)
        g.part(g.ring(ox, oy, R - .6, 2.6, a0=a0 + 3 + tick * .3, a1=a1 - 3 + tick * .3), LINING, "flat", bias=.4, line=False, shadow=False)
    for k in range(12):
        a = math.radians(k * 30 + tick)
        big = k % 3 == 0
        x, y = dx + math.cos(a) * (R + (1.4 if reversal else 0)), dy + math.sin(a) * (R + (1.4 if reversal else 0))
        if big:
            P = along(x, y, math.degrees(a) + 90)
            g.part(g.poly([P(-4, 0), P(0, -2.6), P(4, 0), P(0, 2.6)]), glow, "bevel", bevel=1.4, bias=.3)
        else:
            g.part(g.ell(x, y, 1.5), CLOCK, "round", bias=.9, line=False, shadow=False)
    # its works, showing at either side
    if not strike:
        gear(g, cx + 30, 57 + t, 5.8, 7, way * f * 15, hub=glow)
    gear(g, cx - 31, 58 + t, 5, 6, -way * f * 15 + 10, hub=glow)

    # ---- the robe: it comes to rags, and the rags to sand
    flow = (0, 1.2, -.8)[f]
    for d in (-1, 1):   # the back panels
        g.part(g.poly([(cx + d * 5, 44 + t), (cx + d * 17, 47 + t), (cx + d * 23 + flow, 62), (cx + d * 25 + flow, 73), (cx + d * 20 + flow, 69), (cx + d * 17, 76), (cx + d * 12, 68), (cx + d * 6, 72)]), robe, "bevel", bevel=4, bias=-.9)
    # the pendulum, between them
    sw = way * (-3, 0, 3)[f]
    g.part(g.limb([(cx, 52 + t), (cx + sw, 70)], 1.6, smooth=False), CLOCK, "round")
    g.part(g.ell(cx + sw * 1.1, 72.4, 4.4), CLOCK, "round", bias=.2)
    g.part(g.ell(cx + sw * 1.1, 72.4, 2), glow, "round", bias=.6, shadow=False)
    for d in (-1, 1):   # the front ones, hung open
        pts = [(cx + d * 2, 43 + t), (cx + d * 14, 42 + t), (cx + d * 18, 54 + t), (cx + d * 20 + flow, 68), (cx + d * 16 + flow, 66), (cx + d * 14.6 + flow, 75), (cx + d * 10.6, 69), (cx + d * 7.4, 73), (cx + d * 5, 60), (cx + d * 2.4, 52 + t)]
        g.part(g.poly(pts), robe, "bevel", bevel=4.4, bias=.1)
        g.crease([(cx + d * 9, 48 + t), (cx + d * 11, 58), (cx + d * 11.4, 67)], -1)
        g.crease([(cx + d * 13, 47 + t), (cx + d * 15.6, 58), (cx + d * 16.4, 64)], -1)
        g.stroke([(cx + d * 3 - .5, 46 + t), (cx + d * 5.6 - .5, 58), (cx + d * 8 - .5, 71)], "#e4a63a")
        for x, y in ((8, 54), (13, 60), (9, 65), (15, 52), (17, 65)):
            g.px(cx + d * x - .5, y + t * .5, gl2 if (x + y + f) % 3 else "#ffffff")
    rnd = random.Random(60 + f)
    for _ in range(16):
        x = cx + rnd.uniform(-20, 20)
        g.px(x, rnd.uniform(70, 78) if not reversal else rnd.uniform(40, 78), rnd.choice(("#ffe07c", "#f0b840", gl)))

    # ---- the chest: an hourglass caged in brass
    g.part(g.poly([(cx - 14, 31 + t), (cx + 14, 31 + t), (cx + 12, 42 + t), (cx + 9.6, 52 + t), (cx - 9.6, 52 + t), (cx - 12, 42 + t)]), robe, "bevel", bevel=4, bias=-.4)
    g.halo(cx - .5, 42 + t, 11, gl, 70)
    glass = [(cx - 6.6, 33 + t), (cx + 6.6, 33 + t), (cx + 6, 37 + t), (cx + 1.4, 42 + t), (cx + 6, 47 + t), (cx + 6.6, 51 + t), (cx - 6.6, 51 + t), (cx - 6, 47 + t), (cx - 1.4, 42 + t), (cx - 6, 37 + t)]
    g.part(g.poly(glass), LINING, "flat", bias=1)
    top = (35.4, 36.4, 37.4)[f] if not reversal else (37.4, 36.4, 35.4)[f]
    low = (49, 48, 47)[f] if not reversal else (47, 48, 49)[f]
    inside = g.poly([(x + (1 if x < cx else -1) * .9, y) for x, y in glass])
    g.part(g.poly([(cx - 8, top + t), (cx + 8, top + t), (cx + 1, 42 + t), (cx - 1, 42 + t)]) & inside, SAND, "round", bias=.1, line=False, shadow=False)
    g.part(g.poly([(cx - 8, 51.4 + t), (cx - 5, low + 1 + t), (cx, low - 2 + t), (cx + 5, low + 1 + t), (cx + 8, 51.4 + t)]) & inside, SAND, "round", bias=.2, line=False, shadow=False)
    for y in range(41, int(low)):
        g.px(cx - .5, y + t, "#fff6c8" if (y + f) % 2 else "#ffe07c")
    g.stroke([(cx - 5, 34.6 + t), (cx - 4.4, 37 + t), (cx - 2.4, 39.4 + t)], "#ffffff", 200, smooth=False)
    g.stroke([(cx - 5, 47 + t), (cx - 5.4, 49 + t)], "#ffffff", 170, smooth=False)
    for y in (32.4, 51.6):
        g.part(g.poly([(cx - 9, y - 1.7 + t), (cx + 9, y - 1.7 + t), (cx + 9, y + 1.7 + t), (cx - 9, y + 1.7 + t)]), CLOCK, "bevel", bevel=1.3, bias=.1)
    for d in (-1, 1):
        g.part(g.limb([(cx + d * 8, 33 + t), (cx + d * 8.4, 42 + t), (cx + d * 8, 51 + t)], 1.9), CLOCK, "round")
        g.part(g.ell(cx + d * 8.4, 42 + t, 1.8), CLOCK, "round", bias=.5)

    # ---- mantle and hood
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 2, 28 + t), (cx + d * 13, 26 + t), (cx + d * 21, 31 + t), (cx + d * 23, 39 + t), (cx + d * 18, 37 + t), (cx + d * 14.6, 41 + t), (cx + d * 10.6, 36 + t), (cx + d * 3, 34 + t)]), robe, "bevel", bevel=3.4, bias=.3)
        g.stroke([(cx + d * 21.6 - .5, 37 + t), (cx + d * 18 - .5, 35.4 + t), (cx + d * 14.6 - .5, 39 + t), (cx + d * 10.6 - .5, 34.6 + t), (cx + d * 4 - .5, 32.8 + t)], "#e4a63a", smooth=False)
        g.crease([(cx + d * 8, 28 + t), (cx + d * 13, 34 + t)], -1)
    g.part(g.poly([(hx - 2, hy - 19), (hx + 3, hy - 17), (hx + 11, hy - 10), (hx + 14, hy), (hx + 12.6, hy + 9), (hx + 7, hy + 14), (hx - 7, hy + 14), (hx - 12.6, hy + 9), (hx - 14, hy), (hx - 11, hy - 10)], smooth=True), robe, "round", bias=.2, gain=1.15)
    g.crease([(hx - 7, hy - 13), (hx - 11, hy - 5), (hx - 12, hy + 3)], -1)
    g.crease([(hx + 5, hy - 14), (hx + 10.6, hy - 6), (hx + 12, hy + 3)], -1)
    g.part(g.ell(hx, hy + 1.4, 10.8, 11), LINING, "flat", bias=-1)
    g.part(g.ring(hx, hy + 1, 10.4, 1.6, ry=10.6, a0=-205, a1=25), CLOCK, "round", bias=-.2, shadow=False)

    # ---- his face
    g.halo(hx - .5, hy + 1, 12, gl, 60)
    g.part(g.ell(hx, hy + 1.5, 9.6), CLOCK, "round", bias=.2)
    g.part(g.ell(hx, hy + 1.5, 7.9), DIAL, "flat", bias=1.2, shadow=False)
    g.stroke([(hx - .5 + math.cos(math.radians(a)) * 7, hy + 1 + math.sin(math.radians(a)) * 7) for a in range(-10, 101, 10)], "#e0c898")
    ink = "#7c1c72" if reversal else "#181244"
    for k in range(12):
        a = math.radians(k * 30)
        x, y = hx - .5 + math.cos(a) * 6.4, hy + 1 + math.sin(a) * 6.4
        g.px(x, y, ink if k % 3 == 0 else "#a88c64")
    # the hands: under the eyes like a long moustache, or thrown up in a scowl
    turn = (0, 6, 3)[f]
    for a, ln in (((118 + turn, 5.4), (242 - turn, 4.6)) if not reversal else ((62 - turn * 2, 6), (298 + turn * 2, 6))):
        q = math.radians(a - 90)
        x, y = hx - .5 + math.cos(q) * ln, hy + 1.4 + math.sin(q) * ln
        g.stroke([(hx - .5, hy + 1.6), (x, y)], ink, smooth=False)
        g.stroke([(hx - .5, hy + 2.4), ((hx - .5 + x) / 2, (hy + 2.4 + y) / 2)], ink, smooth=False)
    for d in (-1, 1):
        ex, ey = round(hx - .5 + d * 3), round(hy) - (2 if not reversal else -3)
        for yy in range(3):
            g.dots([(ex, ey + yy), (ex + d, ey + yy)], ink)
        g.dots([(ex, ey), (ex, ey + 1)], gl if not reversal else "#e03c9c")
    g.part(g.ell(hx, hy + 2, 1.5), CLOCK, "round", bias=.6, shadow=False)
    if reversal:
        g.stroke([(hx + 7, hy - 3), (hx + 5, hy - 2), (hx + 5, hy + 0), (hx + 3, hy + 1)], "#98186c", smooth=False)

    # ---- the arms: brass on gears, a blade in each hand
    def arm(d, el, ha, deg, ln, k=1.0):
        sh = (cx + d * 17.6, 33 + t)
        g.part(g.limb([sh, el], [5.4, 4]), CLOCK, "round", bias=-.1)
        clock_hand(g, ha[0], ha[1], deg, ln, edge=glow, k=k)
        g.part(g.limb([el, ha], [5, 3.4]), CLOCK, "round", bias=.1)
        P = along((el[0] + ha[0]) / 2, (el[1] + ha[1]) / 2, math.degrees(math.atan2(ha[0] - el[0], el[1] - ha[1])))
        g.part(g.poly([P(-4, -3.8), P(4, -3), P(4, 3), P(-4, 3.8)]), robe, "bevel", bevel=1.6, bias=.2)
        gear(g, el[0], el[1], 3.9, 6, way * f * 20, hub=glow, wide=2.2)
        g.part(g.ell(ha[0], ha[1], 2.7), CLOCK, "round", bias=.4)
        for q in (-1.4, .6):
            g.px(ha[0] + q, ha[1] + 1, "#643612")

    arm(-1, (cx - 26, 43 + t), (cx - 31, 33 + t), -4 - f * 2, 30)
    if strike:
        # the hour hand run out into the next cell, and the hour it cuts ringing off it
        g.halo(118, 42, 34, gl, 60)
        for r, wd, b in ((33, 4.4, -.5), (25, 2.2, .3)):
            g.part(g.ring(118, 42, r, wd, a0=-82, a1=82), glow, "round", bias=b, shadow=False)
        g.part(g.ring(118, 42, 33.6, 1.7, a0=-78, a1=78), glow, "flat", bias=1.6, line=False, shadow=False)
        for k in range(-3, 4):
            b = math.radians(k * 25)
            P = along(118 + math.cos(b) * 33, 42 + math.sin(b) * 33, math.degrees(b) + 90)
            s = 1 if k % 3 else 1.7
            g.part(g.poly([P(-3 * s, 0), P(0, -2 * s), P(3 * s, 0), P(0, 2 * s)]), CLOCK, "bevel", bevel=1.2, bias=.4)
        for yy, a, b in ((34, 74, 98), (50, 78, 104), (31, 88, 104)):
            g.stroke([(a, yy), (b, yy)], gl, 200, smooth=False)
        arm(1, (cx + 27, 40), (cx + 38, 42), 90, 62, k=1.35)
        gear(g, 104, 20, 5, 6, 12, hub=glow)
        gear(g, 102, 65, 4.2, 6, 5, hub=glow)
        for _ in range(16):
            g.px(rnd.uniform(90, 150), rnd.uniform(20, 66), rnd.choice((gl, gl2, "#ffe07c")))
    else:
        arm(1, (cx + 26, 43 + t), (cx + 31, 33 + t), 4 + f * 2, 30)
    return g.image()



# ---- his shots: brass and stolen light. What comes back again is cyan at the edge; the violet ones slow

def gear_shot(f):
    """A wheel out of his works, its hub alight (it spins: SPIN)."""
    g = _shot()
    g.halo(15.5, 15.5, 14, "#6ae4f4", 60)
    for k in range(8):
        P = along(16, 16, k * 45)
        g.part(g.poly([P(8.6, -2.8), P(13.6, -2), P(13.6, 2), P(8.6, 2.8)]), CLOCK, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(16, 16, 10.6), CLOCK, "round", bias=.1)
    g.part(g.ell(16, 16, 7), LINING, "flat", bias=.4, shadow=False)
    for k in range(3):
        P = along(16, 16, k * 60 + 15)
        g.part(g.limb([P(-7, 0), P(7, 0)], 2.4, smooth=False), CLOCK, "round", bias=.1, line=False, shadow=False)
    g.part(g.ell(16, 16, 3.2), CYAN, "round", bias=(.2, 1.1, .6)[f], shadow=False)
    return g.image()


def cog(f):
    """A small one, thick in the tooth."""
    g = _shot()
    g.halo(15.5, 15.5, 10, "#ffc040", 60)
    for k in range(6):
        P = along(16, 16, k * 60)
        g.part(g.poly([P(5, -2.8), P(10.6, -2.2), P(10.6, 2.2), P(5, 2.8)]), BRONZE, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(16, 16, 7.4), BRONZE, "round", bias=.1)
    g.part(g.ell(16, 16, 3), LINING, "flat", bias=-.6, shadow=False)
    g.dots([(15, 15), (16, 16)], "#c8fcff" if f == 1 else "#1eb0d4")
    return g.image()


def chrono_orb(f):
    """An hour in a ball: a dial of light, its hand going round."""
    g = _shot()
    g.halo(15.5, 15.5, 15, "#8474e0", 90)
    g.part(g.ell(16, 16, 11.4), NIGHT_ROBE, "round", bias=.2)
    g.part(g.ring(16, 16, 10.6, 2), CYAN, "round", bias=.4, line=False, shadow=False)
    for k in range(12):
        a = math.radians(k * 30)
        g.px(15.5 + math.cos(a) * 7.8, 15.5 + math.sin(a) * 7.8, "#c8fcff" if k % 3 == 0 else "#5040b0")
    for a, ln, c in ((f * 120, 6.6, "#ffffff"), (f * 40 + 200, 4.4, "#6ae4f4")):
        q = math.radians(a - 90)
        g.stroke([(15.5, 15.5), (15.5 + math.cos(q) * ln, 15.5 + math.sin(q) * ln)], c, smooth=False)
    g.dots([(15, 15), (16, 15), (15, 16), (16, 16)], "#ffdc7c")
    g.dots([(10, 8), (11, 7), (9, 9)], "#c8c0ff")
    return g.image()


def _blade_shot(f, edge, glow, light):
    g = _shot()
    g.halo(21, 15.5, 9, glow, 100)
    clock_hand(g, 9.6, 16, 90, 22, edge=edge, k=1)
    for k in range(3):   # the seconds it leaves behind
        g.px(6 - k * 2 - f % 2, 11 + (k + f) % 3 * 4.4, light, 230)
    if f == 1:
        g.stroke([(23, 14.6), (30, 15.6)], "#ffffff", smooth=False)
    return g.image()


def hand_blade(f):
    return _blade_shot(f, CYAN, "#6ae4f4", "#c8fcff")


def rewind_blade(f):
    """The one that turns back for you: magenta, two chevrons pointing home."""
    g = _shot()
    g.halo(20, 15.5, 10, "#ff80c4", 100)
    clock_hand(g, 9.6, 16, 90, 22, edge=PINK, k=1)
    for k in range(2):
        x = 5 + k * 5 - f * 1.4
        for s in (-1, 1):
            g.stroke([(x, 15.5 + s * 4.6), (x + 3, 15.5 + s * 8)], ("#ffd0ec", "#ff80c4")[k], smooth=False)
    return g.image()


def stolen_moment(f):
    """An hourglass he took, turning over and over (SPIN)."""
    g = _shot()
    g.halo(15.5, 15.5, 14, "#a070ff", 90)
    glass = [(9, 7), (23, 7), (22, 11), (17.6, 16), (22, 21), (23, 25), (9, 25), (10, 21), (14.4, 16), (10, 11)]
    g.part(g.poly(glass), VIOLET, "round", bias=.2)
    inside = g.poly([(x + (1.2 if x < 16 else -1.2), y) for x, y in glass])
    g.part(g.poly([(8, 9 + f), (24, 9 + f), (17, 16), (15, 16)]) & inside, SAND, "round", bias=.3, line=False, shadow=False)
    g.part(g.poly([(8, 25), (12, 22 - f), (16, 20 - f), (20, 22 - f), (24, 25)]) & inside, SAND, "round", bias=.4, line=False, shadow=False)
    g.stroke([(15.5, 16), (15.5, 21)], "#fff6c8", smooth=False)
    for y in (5.4, 26.6):
        g.part(g.poly([(6.6, y - 2), (25.4, y - 2), (25.4, y + 2), (6.6, y + 2)]), CLOCK, "bevel", bevel=1.4, bias=.2)
    g.stroke([(11, 9), (12, 12)], "#ffffff", 220, smooth=False)
    return g.image()


# =================================================================================================
# V. Vaelith, the Crucible Sovereign: what the furnace was all along trying to make. White enamel and
# gold, a porcelain mask with no mouth, a crown of spires, six wings of standing fire, a lance as tall
# as its bearer, and feet that don't touch the floor. Ascendant, a halo stands behind the crown and
# stars go round it. Unbound, the mask is broken and what was under it is out: the wings are void, the
# enamel black.

ENAMEL = ramp("#2a2440", "#7a7898", "#b8bcd4", "#e8ecf8", "#ffffff", "#ffffff")
VOIDPLATE = ramp("#08050f", "#262038", "#4c4468", "#7c74a0", "#bcb4dc", "#ffffff")
ROYAL = ramp("#2a0410", "#6c0c20", "#ac1c30", "#e04444", "#ff8c74", "#ffd8c0")
VOIDROBE = ramp("#0a0418", "#240a44", "#48187c", "#7c34c0", "#b878f0", "#ecd0ff")
FEATHER = ramp("#7a1804", "#d04408", "#ff8a1c", "#ffc648", "#fff2ac", "#ffffff")
VOIDFEATHER = ramp("#12042c", "#34107a", "#6428c8", "#a060ff", "#dcb8ff", "#ffffff")
SOVGOLD = ramp("#341606", "#8a500e", "#d89824", "#ffd450", "#fff4b0", "#ffffff")


def plume(g, x, y, deg, ln, w, mat, bias=0.0):
    """One feather of fire, rooted at (x, y), curling a little to its tip."""
    P = along(x, y, deg)
    s = 1 if deg > 0 else -1
    g.part(g.poly([P(-1, -w * .35), P(ln * .35, -w * .62), P(ln * .74, -w * .5), P(ln, s * w * .55), P(ln * .72, w * .5), P(ln * .3, w * .5), P(-1, w * .35)], smooth=True), mat, "bevel", bevel=w * .5, bias=bias)
    g.stroke([P(ln * .15, 0), P(ln * .7, 0)], "#fff2ac" if mat is FEATHER else "#dcb8ff", 190, smooth=False)


def wing(g, x, y, d, mat, spread=0.0, f=0):
    """Three tiers on one side, longest at the top."""
    sway = (0, 3, -2)[f]
    for (ox, oy), fan, w, b in (
        ((9, 9), ((112, 20), (130, 21), (148, 20), (164, 17)), 6.4, -1.5),
        ((13, 2), ((74, 22), (90, 24), (106, 23), (122, 19)), 7, -1.05),
        ((12, -5), ((22, 25), (36, 29), (50, 30), (64, 28), (80, 22)), 7.4, -.6),
    ):
        for a, ln in fan:
            plume(g, x + d * ox * .75, y + oy, d * (a - spread + sway), ln, w, mat, b)
    # the coverts, over their roots
    for k, (ox, oy) in enumerate(((3, -2), (7, -6), (11, -8), (6, 1), (10, 0), (8, 8))):
        plume(g, x + d * ox, y + oy, d * (58 - spread + k * 9), 10, 5.4, mat, .1)


def lance(g, x, y, deg, ln, back, metal, tip, k=1.0):
    """The lance: a long white cone, a gold vamplate, a star at the guard."""
    P = along(x, y, deg)
    g.part(g.limb([P(-back, 0), P(8, 0)], 2.6 * k, smooth=False), SOVGOLD, "round", bias=-.1)
    g.part(g.poly([P(-back - 5 * k, 0), P(-back, -2.8 * k), P(-back + 3 * k, 0), P(-back, 2.8 * k)]), tip, "bevel", bevel=1.4)
    g.part(g.poly([P(8, -4.4 * k), P(13, -4.6 * k), P(ln * .7, -2.4 * k), P(ln, 0), P(ln * .7, 2.4 * k), P(13, 4.6 * k), P(8, 4.4 * k)]), metal, "round", bias=.3)
    for u in (.34, .5, .66):
        g.part(g.limb([P(ln * u - 1, -3.4 * k * (1.1 - u * .7)), P(ln * u + 1.6, 3.4 * k * (1.1 - u * .7))], 1.5 * k, smooth=False), SOVGOLD, "round", bias=.2, line=False, shadow=False)
    g.part(g.poly([P(ln * .74, -2 * k), P(ln + 3 * k, 0), P(ln * .74, 2 * k)]), tip, "bevel", bevel=1.2, bias=1, line=False)
    g.part(g.poly([P(4, -7.6 * k), P(9.6, -5 * k), P(9.6, 5 * k), P(4, 7.6 * k), P(6, 0)]), SOVGOLD, "bevel", bevel=1.6, bias=.2)
    g.part(g.ell(*P(7.4, 0), 1.8 * k), tip, "round", bias=.9, shadow=False)


def star(g, x, y, r, mat, turn=0.0, bias=.4, n=4):
    pts = []
    for k in range(n * 2):
        P = along(x, y, turn + k * 180 / n)
        pts.append(P(r if k % 2 == 0 else r * .4, 0))
    g.part(g.poly(pts), mat, "bevel", bevel=max(1, r * .34), bias=bias)


def vaelith(frame=0, strike=False, ascended=False, unbound=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx = 39 + (3 if strike else 0)
    t = (0, -1, -2)[f]
    plate = VOIDPLATE if unbound else ENAMEL
    robe = VOIDROBE if unbound else ROYAL
    fire = VOIDFEATHER if unbound else FEATHER
    gl, gl2 = ("#a060ff", "#dcb8ff") if unbound else ("#ffc648", "#fff2ac")
    hx, hy = cx, 19 + t
    g.shadow_on_floor(cx, 77.6, 15, 1.8, 90)
    g.halo(cx - .5, 34, 38, gl, 30)

    # ---- the wings
    for d in (-1, 1):
        wing(g, cx + d * 3, 32 + t, d, fire, (0, 5, 3)[f] + (6 if ascended or unbound else 0), f)

    # ---- the halo
    if ascended or unbound:
        segs = ((0, 360),) if not unbound else ((-160, -104), (-84, -30), (-8, 40), (140, 176))
        for k, (a0, a1) in enumerate(segs):
            q = math.radians((a0 + a1) / 2)
            o = 0 if not unbound else 1.4 + (k + f) % 2
            g.part(g.ring(hx + math.cos(q) * o, hy + math.sin(q) * o, 14.4, 3.2, a0=a0, a1=a1), SOVGOLD if not unbound else fire, "round", bias=.4)
        for k in range(8):
            a = math.radians(k * 45 + f * 15 - 90)
            if unbound and k % 3 == 1:
                continue
            P = along(hx + math.cos(a) * 16.4, hy + math.sin(a) * 16.4, math.degrees(a) + 90)
            g.part(g.poly([P(-1, -1.8), P(4.4, 0), P(-1, 1.8)]), SOVGOLD if not unbound else fire, "bevel", bevel=1, bias=.5)

    # ---- the cape
    w = (0, 1.4, -1)[f]
    g.part(g.poly([(cx - 9, 31 + t), (cx + 9, 31 + t), (cx + 15, 50), (cx + 19 + w, 70), (cx + 13 + w, 67), (cx + 9, 75), (cx + 3, 69), (cx - 3, 75), (cx - 9, 68), (cx - 13 + w, 74), (cx - 18 + w, 68), (cx - 15, 50)], smooth=False), robe, "bevel", bevel=5, bias=-.6)
    for x in (-10, -4, 5, 11):
        g.crease([(cx + x * .8, 44), (cx + x * 1.15 + w * .5, 68)], -1)

    # ---- the legs, one drawn up a little, toes to the floor
    for d, up in ((1, 2), (-1, 0)):
        x = cx + d * 4.6
        g.part(g.limb([(x, 50 + t), (x + d * 1, 60 - up + t), (x + d * .6, 69 - up + t)], [8, 6.6, 5]), plate, "round")
        g.part(g.poly([(x - 2.6 + d * .6, 67 - up + t), (x + 2.8 + d * .6, 67 - up + t), (x + 2.4 + d, 72 - up + t), (x + d * 1.6, 78 - up + t), (x - 2 + d, 72 - up + t)]), plate, "bevel", bevel=1.8, bias=.1)
        g.part(g.poly([(x - 3.4 + d, 60 - up + t), (x + d, 56 - up + t), (x + 3.4 + d, 60 - up + t), (x + d, 65 - up + t)]), SOVGOLD, "bevel", bevel=1.5, bias=.1)
        g.stroke([(x - 2 + d * .6, 68 - up + t), (x + 1.6 + d * .6, 68 - up + t)], "#d89824", smooth=False)

    # ---- the skirt: long enamel petals, gold at the hem, the red under them
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 5, 45 + t), (cx + d * 10, 46 + t), (cx + d * 15.6, 57 + t), (cx + d * 15, 65 + t), (cx + d * 10.4, 60 + t), (cx + d * 6.6, 54 + t)]), plate, "bevel", bevel=2.4, bias=-.1)
        g.stroke([(cx + d * 14.6 - .5, 57 + t), (cx + d * 14.4 - .5, 63.4 + t), (cx + d * 10.4 - .5, 59 + t)], "#ffd450", smooth=False)
        g.crease([(cx + d * 8, 48 + t), (cx + d * 12.6, 58 + t)], -1, smooth=False)
    g.part(g.poly([(cx - 4.4, 46 + t), (cx + 4.4, 46 + t), (cx + 5, 58 + t), (cx + 3, 66 + t), (cx, 71 + t), (cx - 3, 66 + t), (cx - 5, 58 + t)]), robe, "bevel", bevel=2.2, bias=.4)
    g.stroke([(cx - 4.4, 58 + t), (cx - 2.8, 65 + t), (cx - .5, 69 + t), (cx + 2, 65 + t), (cx + 3.6, 58 + t)], "#ffd450", smooth=False)
    star(g, cx, 58 + t, 3.4, SOVGOLD if not unbound else fire, bias=.3)

    # ---- the cuirass: waisted, a sun at its heart
    g.part(g.poly([(cx - 10.6, 29 + t), (cx + 10.6, 29 + t), (cx + 9.6, 37 + t), (cx + 6, 43 + t), (cx + 7.4, 48 + t), (cx, 51 + t), (cx - 7.4, 48 + t), (cx - 6, 43 + t), (cx - 9.6, 37 + t)]), plate, "bevel", bevel=3.4, bias=.2)
    for d in (-1, 1):
        g.crease([(cx + d * 8.4 - .5, 37 + t), (cx + d * 4 - .5, 39.6 + t), (cx - .5, 38.6 + t)], -1)
        g.stroke([(cx + d * 9.6 - .5, 30 + t), (cx + d * 5 - .5, 33 + t), (cx - .5, 38 + t)], "#d89824", smooth=False)
        g.crease([(cx + d * 5 - .5, 43 + t), (cx + d * 2 - .5, 44 + t)], -1, smooth=False)
    g.part(g.poly([(cx - 7.6, 45.6 + t), (cx, 48 + t), (cx + 7.6, 45.6 + t), (cx + 7.6, 48.6 + t), (cx, 51.6 + t), (cx - 7.6, 48.6 + t)]), SOVGOLD, "bevel", bevel=1.3, bias=.1)
    g.halo(cx - .5, 37 + t, 8, gl, 110)
    star(g, cx, 37 + t, 5.4, SOVGOLD, 45, 0)
    star(g, cx, 37 + t, 5.4, fire, 0, (.6, 1.4, 1)[f])
    g.dots([(cx - 1, 36 + t), (cx, 36 + t), (cx - 1, 37 + t), (cx, 37 + t)], "#ffffff")

    # ---- the head: gorget, mask, the hair of light, the crown
    g.part(g.poly([(cx - 4, 25 + t), (cx + 4, 25 + t), (cx + 7, 31 + t), (cx, 33.4 + t), (cx - 7, 31 + t)]), SOVGOLD, "bevel", bevel=1.6)
    for d in (-1, 1):
        g.part(g.poly([(hx + d * 3, hy - 7), (hx + d * 8.4, hy - 4), (hx + d * 9 + w * .4, hy + 5), (hx + d * 11 + w * .6, hy + 14), (hx + d * 7, hy + 10), (hx + d * 5.4, hy + 4)], smooth=True), fire, "round", bias=.4)
    mask = [(hx - 6.6, hy - 5), (hx, hy - 7.4), (hx + 6.6, hy - 5), (hx + 6.4, hy + 2), (hx + 3.4, hy + 7.6), (hx, hy + 10), (hx - 3.4, hy + 7.6), (hx - 6.4, hy + 2)]
    g.part(g.poly(mask), ENAMEL, "round", bias=.7, gain=.8)
    if unbound:   # half of it has gone
        g.part(g.poly([(hx + 1, hy - 7), (hx + 7, hy - 5), (hx + 6.6, hy + 2), (hx + 4, hy + 7), (hx + 1, hy + 8), (hx + 2.4, hy + 4), (hx - .6, hy + 1), (hx + 1.8, hy - 3)]), SOOT, "flat", bias=-1.4, shadow=False)
        g.stroke([(hx + .5, hy - 7), (hx + 1, hy - 3), (hx - 1, hy + 1), (hx + 1.6, hy + 4), (hx + .4, hy + 8)], "#a060ff", smooth=False)
    for d in (-1, 1):
        ex = round(hx - .5 + d * 3)
        y0 = round(hy) + 1
        lit = "#a060ff" if unbound else "#ff8a1c"
        g.halo(ex, y0, 3.6, lit, 120)
        ink = "#2a2440" if not (unbound and d > 0) else "#34107a"
        g.dots([(ex - 1, y0 - 1), (ex, y0 - 1), (ex + 1, y0 - 1), (ex + d * 2, y0 - 2), (ex + d * 2, y0)], ink)
        g.dots([(ex - 1, y0), (ex, y0), (ex + 1, y0), (ex, y0 + 1), (ex + d, y0 + 1)], lit)
        g.dots([(ex, y0), (ex - d, y0)], "#ffffff")
        if not (unbound and d > 0):   # a gold tear down each cheek
            g.dots([(ex, y0 + 3), (ex, y0 + 4), (ex, y0 + 5)], "#d89824")
    g.dots([(hx - 1, hy + 3), (hx - 1, hy + 4)], "#b8bcd4")
    for k, h in ((-2, 6), (2, 6), (-1, 9), (1, 9), (0, 13)):
        x = hx + k * 3.5
        g.part(g.poly([(x - 1.8, hy - 5), (x - 1.2, hy - 6 - h * .6), (x + k * .5, hy - 6 - h), (x + 1.2, hy - 6 - h * .6), (x + 1.8, hy - 5)]), SOVGOLD, "bevel", bevel=1.1, bias=.2)
    g.part(g.poly([(hx - 8, hy - 6.6), (hx, hy - 8.6), (hx + 8, hy - 6.6), (hx + 7.4, hy - 3), (hx, hy - 4.4), (hx - 7.4, hy - 3)]), SOVGOLD, "bevel", bevel=1.4, bias=.1)
    g.part(g.ell(hx, hy - 6.4, 1.9), fire, "round", bias=.9, shadow=False)

    # ---- arms, pauldrons, lance
    if strike:
        hx2, hy2 = cx + 31, 41
        # the light ahead of it, narrowing to the point
        g.halo(122, 41, 26, gl, 90)
        for s in (-1, 1):   # wings of it, folded back along the shaft
            for x, a, ln, b in ((92, 62, 30, -1.3), (88, 74, 40, -.9), (96, 84, 46, -.4)):
                plume(g, x, 41 + s * 3, 90 - s * a + s * 38, ln, 9, fire, b)
            for x, a, ln, b in ((104, 40, 26, -.9), (112, 34, 28, -.4), (122, 28, 28, .1)):
                plume(g, x, 41 + s * 3, 90 - s * a, ln, 7.4, fire, b)
        g.part(g.poly([(86, 41), (100, 33), (124, 35.6), (158, 41), (124, 46.4), (100, 49)]), fire, "bevel", bevel=5, bias=.5, line=False, shadow=False)
        lance(g, hx2, hy2, 90, 74, 20, plate, fire, 1.25)
        for yy, a, b in ((18, 78, 102), (64, 76, 98), (13, 92, 108), (68, 94, 112)):
            g.stroke([(a, yy), (b, yy)], gl2, 220, smooth=False)
        g.part(g.limb([(cx + 13, 33 + t), (cx + 22, 38)], [6, 5]), plate, "round")
        g.part(g.limb([(cx + 22, 38), (hx2, hy2)], [5.6, 4.4]), plate, "round", bias=.2)
        g.part(g.poly([(cx + 19.6, 34), (cx + 25, 36), (cx + 24, 42), (cx + 19, 41)]), SOVGOLD, "bevel", bevel=1.4)
        g.part(g.ell(hx2, hy2, 3), plate, "round", bias=.3)
        el, ha = (cx - 19, 40), (cx - 25, 32)
    else:
        lx = cx + 22
        g.part(g.limb([(cx + 13, 34 + t), (cx + 19.6, 43 + t)], [6, 5]), plate, "round", bias=-.1)
        lance(g, lx, 45 + t, 4, 40, 25, plate, fire)
        g.part(g.limb([(cx + 19.6, 43 + t), (lx, 44 + t)], [5.4, 4.6]), plate, "round", bias=.1)
        g.part(g.poly([(cx + 15.4, 40 + t), (cx + 20.6, 38 + t), (cx + 22, 43.6 + t), (cx + 17, 45 + t)]), SOVGOLD, "bevel", bevel=1.4)
        g.part(g.ell(lx, 44.4 + t, 3), plate, "round", bias=.2)
        el, ha = (cx - 19.6, 42 + t), (cx - 26, 37 + t)
    # the open hand, a flame standing on it
    g.part(g.limb([(cx - 13, 34 + t), el], [6, 5]), plate, "round")
    g.part(g.limb([el, ha], [5.4, 4]), plate, "round", bias=.3)
    g.part(g.poly([(el[0] - 3, el[1] - 2.6), (el[0] + 2.6, el[1] - 4), (el[0] + 3, el[1] + 2), (el[0] - 2, el[1] + 3)]), SOVGOLD, "bevel", bevel=1.4)
    g.part(g.ell(*ha, 2.7), plate, "round", bias=.4)
    g.halo(ha[0] - .5, ha[1] - 7, 7, gl, 120)
    if ascended:
        star(g, ha[0], ha[1] - 7.4, 5.4, SOVGOLD, f * 15, 1)
    else:
        flame(g, ha[0], ha[1] - 2, 11 + (0, 2, 1)[f], 3.4, (0, 1, -1)[f], fire)
    for d in (-1, 1):
        x, y = cx + d * 13, 31 + t
        for k in range(3):   # layered, each edged in gold, swept up at the point
            g.part(g.poly([(x - d * 5.6, y - 3 + k * 2.6), (x + d * (4 - k), y - 4.6 + k * 2.8), (x + d * (9 - k * 1.4), y - 5.4 + k * 3.4), (x + d * (6 - k), y + 1.6 + k * 2.6), (x - d * 3, y + 3 + k * 2)]), plate, "bevel", bevel=1.9, bias=.3 - k * .1)
            g.stroke([(x + d * (8 - k * 1.4) - .5, y - 4.4 + k * 3.4), (x + d * (5.4 - k) - .5, y + 1 + k * 2.6), (x - d * 2 - .5, y + 2.4 + k * 2)], "#ffd450", smooth=False)

    # ---- what goes round it
    if ascended:
        for k in range(4):
            a = math.radians(k * 90 + f * 22 + 30)
            x, y = cx + math.cos(a) * 31, 54 + math.sin(a) * 9 + t
            star(g, x, y, 4, SOVGOLD, f * 15, .9)
    if unbound:
        for k in range(6):
            a = math.radians(k * 60 + f * 14 + 10)
            x, y = cx + math.cos(a) * 32, 56 + math.sin(a) * 13 + t
            P = along(x, y, k * 47 + f * 12)
            g.part(g.poly([P(-4, 0), P(0, -2.2), P(5, 0), P(0, 2.2)]), fire, "bevel", bevel=1.3, bias=.4)
    rnd = random.Random(80 + f)
    for _ in range(16):
        g.px(cx + rnd.uniform(-37, 37), rnd.uniform(4, 72), rnd.choice((gl, gl2, "#ffffff")), 220)
    return g.image()



# ---- his shots: gold and white for the crown's own, fire for the wings, violet for what's under them

def sovereign_lance(f):
    """His lance in small: white, gold at the guard, a point of fire."""
    g = _shot()
    g.halo(22, 15.5, 9, "#ffc648", 90)
    for s in (-1, 1):
        g.stroke([(8, 15.5 + s * 3), (2 - f % 2, 15.5 + s * (4.4 + f * .5))], "#ff8a1c", 230, smooth=False)
    lance(g, 5, 16, 90, 24, 3, ENAMEL, FEATHER, .92)
    if f == 1:
        g.stroke([(18, 14.4), (28, 15.4)], "#ffffff", smooth=False)
    return g.image()


def decree_lance(f):
    """The one the ground is marked for: gold from end to end, winged, wide awake."""
    g = _shot()
    g.halo(20, 15.5, 13, "#fff2ac", 110)
    for s in (-1, 1):
        for a, ln in ((58, 13), (36, 11)):
            plume(g, 10, 16 + s * 2, -90 - s * a, ln + (f == 1), 4.6, FEATHER, .1)
    lance(g, 5, 16, 90, 24, 3, SOVGOLD, ENAMEL, 1.15)
    star(g, 12, 16, 5, ENAMEL, 0, (.2, .9, .5)[f])
    return g.image()


def sovereign_star(f):
    """An eight-pointed star of gold with a white heart (it spins: SPIN)."""
    g = _shot()
    g.halo(15.5, 15.5, 15, "#ffd450", 90)
    star(g, 16, 16, 12, FEATHER, 45, -.4)
    star(g, 16, 16, 15.4, SOVGOLD, 0, (.1, .6, .3)[f])
    g.part(g.ell(16, 16, 3.6), ENAMEL, "round", bias=.9, shadow=False)
    return g.image()


def flame_feather(f):
    """A feather off his wing, still burning along the vane."""
    g = _shot()
    g.halo(18, 15.5, 11, "#ff8a1c", 90)
    w = (0, 1, -.7)[f]
    vane = [(3, 16.4), (8, 11.4), (12, 12.4), (13, 9 + w * .5), (19, 10), (21, 8.4 - w * .4), (28, 12), (31.6, 16), (27, 20), (21, 22.6 + w * .4), (18, 20.6), (12, 22 - w * .5), (11, 19.4), (7, 20)]
    g.part(g.poly(vane), FEATHER, "bevel", bevel=4, bias=-.2)
    g.part(g.poly([(12, 16), (18, 13.4), (26, 13.4), (30, 16), (26, 18.4), (18, 18.8)], smooth=True), FEATHER, "round", bias=1, line=False, shadow=False)
    g.stroke([(0, 16), (8, 15.6), (28, 15.6)], "#fff2ac", smooth=False)
    for x in (11, 16, 21):
        g.stroke([(x, 15), (x + 3, 11.4)], "#d04408", 220, smooth=False)
        g.stroke([(x, 17), (x + 3, 20)], "#d04408", 220, smooth=False)
    return g.image()


def gilded_quill(f):
    """A pen of gold: thin, straight and quick."""
    g = _shot()
    g.halo(23, 15.5, 7, "#ffd450", 100)
    g.part(g.poly([(1, 13.4 - f * .3), (6, 12.4), (13, 13), (19, 14.6), (19, 17.4), (13, 19), (6, 19.6), (1, 18.6 + f * .3), (4, 16)]), ENAMEL, "bevel", bevel=2.4, bias=.1)
    g.stroke([(4, 15.5), (18, 15.5)], "#d89824", smooth=False)
    for x in (6, 10, 14):
        g.crease([(x, 15), (x - 2, 13)], -1, smooth=False)
        g.crease([(x, 17), (x - 2, 19)], -1, smooth=False)
    g.part(g.poly([(17, 13.6), (22, 12.8), (32, 16), (22, 19.2), (17, 18.4)]), SOVGOLD, "bevel", bevel=1.7, bias=(.1, .8, .4)[f])
    g.stroke([(23, 15.5), (29, 15.5)], "#8a500e", smooth=False)
    return g.image()


def void_ember(f):
    """Fire with the light gone out of it: a black heart in violet."""
    g = _shot()
    g.halo(20, 15.5, 11, "#a060ff", 110)
    w = (-1.4, 1.2, 0)[f]
    g.part(g.poly([(1, 15.6 + w), (7, 11), (11, 12.6), (14, 7.4), (23, 8.4), (30, 16), (23, 23.6), (14, 24.4), (10, 19), (6, 21 - w)], smooth=True), VOIDFEATHER, "round", bias=.1)
    g.part(g.ell(20, 16, 5.4), SOOT, "round", bias=-1, shadow=False)
    g.part(g.ring(20, 16, 5.6, 1.3), VOIDFEATHER, "round", bias=1.6, line=False, shadow=False)
    g.dots([(18, 14), (19, 14), (18, 15)], "#dcb8ff")
    g.dots([(4 + f, 9), (3, 23 - f), (9 - f, 25)], "#a060ff")
    return g.image()


def halo_shard(f):
    """A broken length of his halo, its spikes still on it (it spins: SPIN)."""
    g = _shot()
    g.halo(20, 15.5, 11, "#dcb8ff", 70)
    g.part(g.ring(10, 16, 13, 5, a0=-62, a1=62), SOVGOLD, "round", bias=(.1, .6, .3)[f])
    g.part(g.ring(9.6, 16, 11.4, 1.6, a0=-54, a1=54), VOIDFEATHER, "round", bias=.9, line=False, shadow=False)
    for a in (-46, 0, 46):
        q = math.radians(a)
        P = along(10 + math.cos(q) * 14.4, 16 + math.sin(q) * 14.4, a + 90)
        g.part(g.poly([P(-1, -2.4), P(6.4, 0), P(-1, 2.4)]), SOVGOLD, "bevel", bevel=1.3, bias=.4)
    return g.image()


FRAMES = lambda *extra: [(0,) + (False,) + extra, (1,) + (False,) + extra, (2,) + (False,) + extra, (0,) + (True,) + extra]  # noqa: E731
SPRITES = {
    "Ferrogrim, the Iron Warden": (ferrogrim, FRAMES()),
    "Ferrogrim, Iron Tempest": (ferrogrim, FRAMES(True)),
    "Nerissa, the Tidecaller": (nerissa, FRAMES()),
    "Nerissa, Maelstrom": (nerissa, FRAMES(True)),
    "Pyrrhax, the Forge Tyrant": (pyrrhax, FRAMES()),
    "Pyrrhax, Molten Core": (pyrrhax, FRAMES(True)),
    "Chronarch, the Hour Thief": (chronarch, FRAMES()),
    "Chronarch, Reversal": (chronarch, FRAMES(True)),
    "Vaelith, the Crucible Sovereign": (vaelith, FRAMES()),
    "Vaelith, Ascendant": (vaelith, FRAMES(True)),
    "Vaelith, Unbound": (vaelith, FRAMES(False, True)),
}


def all_sprites(only=""):
    """name -> its three idle frames and its strike (twice as wide)."""
    return {name: [fn(*a) for a in frames] for name, (fn, frames) in SPRITES.items() if only in name}


# the champions' echoes on the Apex, in the Sovereign's last trial, each a ghost of its colour; and
# Chronarch's own in his Time Fracture
ECHO_TINT = {
    "Echo of Ferrogrim": ("Ferrogrim, the Iron Warden", (190, 200, 230)),
    "Echo of Nerissa": ("Nerissa, the Tidecaller", (120, 240, 220)),
    "Echo of Pyrrhax": ("Pyrrhax, the Forge Tyrant", (255, 170, 90)),
    "Echo of Chronarch": ("Chronarch, the Hour Thief", (120, 230, 255)),
    "Hour Echo": ("Chronarch, the Hour Thief", (255, 220, 140)),
}


def echoes(sprites):
    def solid(img):   # without its soft light, which spectral() would make as solid as the rest
        out = img.copy()
        out.putalpha(img.getchannel("A").point(lambda a: a if a > 190 else 0))
        return out

    return {name: [spectral(solid(f), rgb) for f in sprites[src]] for name, (src, rgb) in ECHO_TINT.items()}


# where each one's head is in its cell, for its pet's icon (upper.pet_icon): (x, y, width)
HEADS = {"Ferrogrim, the Iron Warden": (23, 2, 32), "Nerissa, the Tidecaller": (22, 1, 32),
         "Pyrrhax, the Forge Tyrant": (22, 6, 32), "Chronarch, the Hour Thief": (23, 3, 32),
         "Vaelith, the Crucible Sovereign": (23, 1, 32)}

# the ones that turn as they fly (ms a radian)
SPIN = {"Forge Hammer": 45, "Iron Rivet": 70, "Crucible Undertow": 70, "Slag Boulder": 90, "Gear Shot": 60, "Cog": 80, "Stolen Moment": 140,
        "Sovereign Star": 60, "Halo Shard": 50}


def shots():
    """name -> (frames, seconds a frame, copies drawn fading behind it)"""
    three = lambda fn: [fn(f) for f in range(3)]  # noqa: E731
    return {
        "Iron Shard": (three(iron_shard), .07, 2),
        "Rending Splinter": (three(rending_splinter), .06, 3),
        "Iron Rivet": (three(iron_rivet), .1, 0),
        "Hammer Wave": (three(hammer_wave), .08, 2),
        "Forge Hammer": (three(forge_hammer), .08, 2),
        "Trident Bolt": (three(trident_bolt), .07, 3),
        "Riptide Trident": (three(riptide_trident), .06, 3),
        "Tide Orb": (three(tide_orb), .12, 0),
        "Crucible Bubble": (three(bubble), .14, 0),
        "Crucible Undertow": (three(undertow), .09, 0),
        "Wave Crest": (three(wave_crest), .09, 2),
        "Magma Ball": (three(magma_ball), .08, 2),
        "Cinder": (three(cinder), .07, 1),
        "Ember": (three(ember), .06, 2),
        "Molten Drop": (three(molten_drop), .08, 1),
        "Slag Boulder": (three(slag_boulder), .1, 0),
        "Meteor Fragment": (three(meteor), .07, 3),
        "Gear Shot": (three(gear_shot), .1, 0),
        "Cog": (three(cog), .1, 0),
        "Chrono Orb": (three(chrono_orb), .12, 0),
        "Hand Blade": (three(hand_blade), .07, 3),
        "Rewind Blade": (three(rewind_blade), .07, 3),
        "Stolen Moment": (three(stolen_moment), .14, 0),
        "Sovereign Lance": (three(sovereign_lance), .06, 3),
        "Decree Lance": (three(decree_lance), .06, 3),
        "Sovereign Star": (three(sovereign_star), .1, 0),
        "Flame Feather": (three(flame_feather), .07, 2),
        "Gilded Quill": (three(gilded_quill), .06, 3),
        "Void Ember": (three(void_ember), .08, 2),
        "Halo Shard": (three(halo_shard), .1, 0),
    }
