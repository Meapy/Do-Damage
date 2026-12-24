"""The upper Crucible's champions at 80x80 (floors VI to X; tools/build_crucible.py puts them on
their sheet), drawn with forge.py. Each has three idle frames and a strike two cells wide (it
reaches out to the right; the client mirrors it to the left), and a row more for each form it takes.

- Tavrex, the Storm Warden: a horned warden in storm-dark steel and copper, thunder drums on a ring
  behind him, a cloak of thundercloud, a forked spear that calls the lightning. Overcharged, the
  steel splits with light, the drums blaze and the cloak is all storm.
- Nocthul, the Unlit: see below, each with its own section."""
import math

from PIL import Image

from crucible.forge import Figure, ramp, mix

# =================================================================================================
# VI. Tavrex, the Storm Warden

STEEL = ramp("#0b0c1c", "#1c2040", "#343c6c", "#5a68a4", "#97a8dc", "#e4ecff")
STEEL_HOT = ramp("#07060f", "#17142e", "#2b2650", "#4a4284", "#8a7cd0", "#f4eaff")
COPPER = ramp("#2a0e0c", "#6a2a18", "#a84c24", "#dc7e3a", "#ffb870", "#ffeccc")
CLOAK = ramp("#0a0718", "#1d1238", "#33205c", "#50348a", "#7a58bc", "#b094ea")
LINING = ramp("#160a1e", "#3a1438", "#641f4c", "#98325c", "#d0587a", "#ffa4a4")
CLOUD = ramp("#0d0b1e", "#231f42", "#3e3868", "#625a98", "#948cc8", "#d4ceff")
SKIN_DARK = ramp("#04040a", "#0a0a16", "#121226", "#1c1c36", "#2a2a4c", "#3c3c66")
HORN = ramp("#1a1626", "#4a4668", "#8480a8", "#bcbad8", "#ecebfa", "#ffffff")
STORM_GLASS = ramp("#3a1c6a", "#5a34b0", "#8a6cff", "#c8b4ff", "#ffffff", "#ffffff")
ORB = ramp("#6a4cff", "#a48cff", "#ffe45a", "#fff6b0", "#ffffff", "#ffffff")
BOLT, BOLT_MID, BOLT_GLOW = "#ffffff", "#fff07a", "#8a6cff"


CELL = 80


def pair(g, cx, k, y, c, a=255):
    """The same pixel on both sides of a figure whose middle is the line x = cx."""
    g.px(cx + k, y, c, a)
    g.px(cx - 1 - k, y, c, a)


def drum(g, x, y, r, lit, f):
    """One of the thunder drums on his ring: copper-bound, a storm-spiral on its skin."""
    g.part(g.ell(x, y, r), COPPER, "round")
    g.part(g.ell(x, y, r - 1.5), DRUM_LIT if lit else DRUM, "flat", shadow=False, grad=(-1, -1, 0.5))
    # the mark: two commas chasing each other round it
    c = "#ffffff" if lit else "#d8c0ff"
    for k in range(2):
        a = k * math.pi + f * 0.7
        for t, rr in ((0, 2.7), (.5, 2.6), (1.0, 2.2), (1.6, 1.4)):
            g.px(x - .5 + math.cos(a + t) * rr, y - .5 + math.sin(a + t) * rr, c)


DRUM = ramp("#150c28", "#281a4a", "#3e2a70", "#5a4098", "#7a5cc0", "#b89af0")
DRUM_LIT = ramp("#6a340c", "#b8701c", "#f0b030", "#ffdc60", "#fff2a0", "#ffffff")


def spear_head(g, x, y, deg):
    """The forked head of his spear, its base at (x, y), pointing `deg`: two curved tines round a
    long bright blade, a coil under them."""
    a = math.radians(deg)

    def at(u, v):
        return (x + math.cos(a) * u - math.sin(a) * v, y + math.sin(a) * u + math.cos(a) * v)
    for s in (-1, 1):
        g.part(g.limb([at(0, 0), at(3.5, s * 5), at(9, s * 5.8), at(14.5, s * 3.6)], [2.6, 2.8, 2.4, 1.0]), COPPER, "round")
    blade = ramp("#1c2040", "#5a68a4", "#97a8dc", "#d4def8", "#ffffff", "#ffffff")
    g.part(g.poly([at(1, -1.6), at(8, -2.5), at(18, 0), at(8, 2.5), at(1, 1.6)]), blade, "round")
    g.part(g.limb([at(-4.5, 0), at(1, 0)], 4.6, smooth=False), COPPER, "round")
    for u in (-3.5, -1.5, .5):
        for v in (-1.5, -.5, .5, 1.5):
            q = at(u, v)
            g.tone(q[0] - .5, q[1] - .5, -1)


def tavrex(frame=0, strike=False, over=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    st = STEEL_HOT if over else STEEL
    lean = 7 if strike else 0  # he throws himself into the thrust
    cx = 36 + lean
    top = ((0, -1, 0)[f] if not strike else 1) - (2 if over else 0)
    w = (0, 1, 2)[f]

    g.shadow_on_floor(cx, 77.5, 23 if not over else 15, 2.4, 90)

    # ---- the ring of thunder drums behind him
    rx, ry, rr = cx, 34 + top, 27.5
    g.part(g.ring(rx, ry, rr, 1.6, a0=-180, a1=0), COPPER, "round", shadow=False, bias=-2)
    seats = []
    for k in range(5):
        a = math.radians(-90 + (k - 2) * 38)
        seats.append((rx + math.cos(a) * rr, ry + math.sin(a) * rr))
    blazing = over or strike
    if blazing:
        for k, (p, q) in enumerate(zip(seats, seats[1:])):
            g.bolt(p[0], p[1], q[0], q[1], 70 + k + f * 11, BOLT, BOLT_MID, None, 3.0)
    for k, (dx, dy) in enumerate(seats):
        drum(g, dx, dy, 6.2 if k == 2 else 5.6, blazing or k == (f * 2) % 5, f + k)

    # ---- the cloak: torn storm-cloth blown out to the left; overcharged, two wings of thundercloud
    if over:
        for d in (-1, 1):
            puffs = [(12, 60, 6), (20, 63 - w * .6, 6), (27, 58 - w, 5.5), (31, 50 - w, 5), (15, 53, 8), (23, 53 - w * .6, 7.5), (29, 44 - w, 5.5), (13, 44, 8), (21, 44 - w * .5, 7)]
            for k, (ox, oy, r) in enumerate(puffs):
                if strike and d > 0 and ox > 20:
                    continue
                g.part(g.ell(cx + d * ox, oy + math.sin(f * 2 + k) * .6, r, r * .82), CLOUD, "round", line=k > 3, bias=-0.5 if k < 4 else 0.1)
            g.bolt(cx + d * 14, 42, cx + d * 24, 55 - w, 80 + f * 5 + d, BOLT, BOLT_MID, None, 2.6, fork=.3)
            g.bolt(cx + d * 24, 55 - w, cx + d * 20, 68, 90 + f * 5 + d, BOLT_MID, BOLT, None, 2.0)
    else:
        back = [(cx - 10, 29 + top), (cx + 10, 29 + top), (cx + 16, 44), (cx + 18 + w * .5, 60), (cx + 20 + w * .5, 72),
                (cx + 14, 68), (cx + 10, 75), (cx + 4, 70), (cx - 2, 76), (cx - 7, 70), (cx - 13, 75 - w * .5), (cx - 18, 68),
                (cx - 27 - w, 71 - w), (cx - 25 - w * .5, 62 - w), (cx - 34 - w * .5, 58 - w), (cx - 28, 51 - w * .5), (cx - 31 - w * .5, 44 - w), (cx - 19, 40)]
        g.part(g.poly(back), CLOAK, "bevel", bevel=6, grad=(-0.3, -1, 0.35))
        g.part(g.poly([(cx - 8, 42), (cx + 9, 42), (cx + 15, 64), (cx + 9, 66), (cx + 4, 63), (cx - 2, 69), (cx - 8, 63), (cx - 14, 67)]), LINING, "flat", bias=-1.7, line=False, shadow=False, grad=(0, -1, 0.5))
        for pts in ([(cx - 14, 42), (cx - 20, 54 - w * .5), (cx - 25 - w * .5, 66 - w)], [(cx - 17, 40), (cx - 23, 47), (cx - 31 - w * .5, 56 - w)],
                    [(cx + 14, 46), (cx + 17, 58), (cx + 17, 68)], [(cx - 11, 46), (cx - 15, 60), (cx - 15, 71)]):
            g.crease(pts, -1)
        g.crease([(cx - 15, 42), (cx - 21, 54 - w * .5), (cx - 26 - w * .5, 66 - w)], 1)

    # ---- legs: planted wide, plated, copper at the knee
    if not over:
        for d, kx, fx in ((-1, cx - 10, cx - 12.5), (1, cx + 9.5, cx + 12.5)):
            back_leg = d > 0
            g.part(g.limb([(cx + d * 5, 49), (kx, 59)], [9, 7]), st, "round", bias=-0.6 if back_leg else -0.3)
            g.part(g.poly([(kx - 3.8, 60), (kx + 3.8, 60), (fx + 4.4, 73), (fx - 4.4, 73)]), st, "round", bias=-0.2 if back_leg else 0)
            g.part(g.poly([(fx - 6, 77.2), (fx - 4.8, 72), (fx + 4.8, 72), (fx + 6, 77.2)]), st, "bevel", bevel=2.2)
            g.part(g.poly([(kx - 4.4, 56), (kx, 53), (kx + 4.4, 56), (kx + 3, 62), (kx, 65.5), (kx - 3, 62)]), COPPER, "bevel", bevel=1.8)
            g.px(kx - 1, 58, "#ffeccc")
            g.crease([(fx - 4, 69), (fx + 4, 69)], -1, smooth=False)
    else:
        # overcharged he stands on nothing: a funnel of thundercloud where his legs were
        for k, (yy, ww) in enumerate(((74, 4), (69, 7), (63, 9.5), (56, 11))):
            off = math.sin(f * 2.1 + (3 - k) * 1.3) * (4 - k)
            g.part(g.ell(cx + off, yy, ww, 4.2), CLOUD, "round", bias=0.1 * k - .2)
        g.bolt(cx - 7, 57, cx - 4 + f, 76, 100 + f * 7, BOLT, BOLT_MID, None, 2.6, fork=.3)
        g.bolt(cx + 7, 57, cx + 3 - f, 76, 103 + f * 7, BOLT_MID, BOLT, None, 2.6)

    # ---- the skirt: hanging plates either side of a long torn tabard
    g.part(g.poly([(cx - 5.5, 46), (cx + 5.5, 46), (cx + 6, 62 + (f == 1)), (cx + 3, 60), (cx + 0.6, 68 + (f == 2)), (cx - 2, 61), (cx - 5.5, 65)]), LINING, "bevel", bevel=2, grad=(0, -1, 0.35))
    g.stroke([(cx + 1, 50), (cx - 2, 54), (cx + 1, 54), (cx - 1, 60)], "#fff07a", smooth=False)
    g.stroke([(cx + 0, 50), (cx - 3, 54)], "#ffb84a", smooth=False)
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 4, 46), (cx + d * 11.5, 45), (cx + d * 15, 54), (cx + d * 11, 59.5), (cx + d * 5.4, 55)]), st, "bevel", bevel=2.2)
        g.crease([(cx + d * 6, 51), (cx + d * 13.5, 50)], -1, smooth=False)
        g.stroke([(cx + d * 6 - .5, 54.8), (cx + d * 11 - .5, 58), (cx + d * 14 - .5, 53.6)], "#dc7e3a", smooth=False)

    # ---- the body: a barrel of plate narrowing to the waist, the storm-glass in it
    g.part(g.poly([(cx - 13, 29 + top), (cx + 13, 29 + top), (cx + 12, 39 + top), (cx + 7.6, 47), (cx - 7.6, 47), (cx - 12, 39 + top)]), st, "bevel", bevel=5, bias=-0.3)
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 0.5, 29 + top), (cx + d * 11.5, 29 + top), (cx + d * 11, 36 + top), (cx + d * 7, 40.5 + top), (cx + d * 0.5, 39 + top)]), st, "bevel", bevel=3.4, bias=0.2)
    g.crease([(cx - 7, 43), (cx, 44.4), (cx + 6.6, 43)], -1)
    g.part(g.poly([(cx - 8.6, 45), (cx + 8.6, 45), (cx + 9, 48.6), (cx - 9, 48.6)]), COPPER, "bevel", bevel=1.5)
    g.part(g.ell(cx, 46.8, 3.1), COPPER, "round")
    pair(g, cx, 0, 46, "#fff07a")
    g.part(g.ell(cx, 35 + top, 5.6), COPPER, "round")
    g.part(g.ell(cx, 35 + top, 4.0), STORM_GLASS, "round", shadow=False, bias=(0, .5, 1)[f] + (1 if over else 0))
    g.stroke([(cx + 1, 32 + top), (cx - 2, 35 + top), (cx + 1, 35 + top), (cx - 1, 38 + top)], "#fff07a", smooth=False)
    if over:
        # light in the seams of the steel
        for d in (-1, 1):
            g.stroke([(cx + d * 6 - .5, 34 + top), (cx + d * 9 - .5, 36 + top), (cx + d * 11 - .5, 34 + top)], "#ffd84a", smooth=False)
            g.stroke([(cx + d * 3 - .5, 40 + top), (cx + d * 5 - .5, 43), (cx + d * 4 - .5, 45)], "#ffd84a", smooth=False)
            pair(g, cx, 8, 36 + top, "#ffffff")

    # ---- his right arm (the viewer's left), the palm up, a ball of lightning over it
    if strike:
        sh, el, ha = (cx - 14, 34), (cx - 22, 40), (cx - 27, 33)
    else:
        sh, el, ha = (cx - 14.5, 33 + top), (cx - 20.5, 45 + top), (cx - 27.5, 46 + top - (f == 1))
    g.part(g.limb([sh, el], [7.4, 6]), st, "round", bias=-0.1)
    g.part(g.limb([el, ha], [6.6, 5.2]), st, "round", bias=.3)
    mid = [(el[0] + (ha[0] - el[0]) * t, el[1] + (ha[1] - el[1]) * t) for t in (.35, .6)]
    g.part(g.limb(mid, 7.0), COPPER, "round")
    for d in (-1.6, 0.2, 2):
        g.part(g.limb([(ha[0] + d, ha[1] - 1), (ha[0] + d * 1.6 - .4, ha[1] - 4.6 + abs(d) * .3)], [2.0, 1.2]), st, "round", shadow=False)
    g.part(g.ell(ha[0], ha[1], 3.2), st, "round")
    bx, by = ha[0] - .5, ha[1] - 10.5
    for k in range(5):
        a = math.radians(k * 72 + f * 33 + 20)
        g.bolt(bx + math.cos(a) * 3, by + math.sin(a) * 3, bx + math.cos(a) * 8.6, by + math.sin(a) * 7.4, k + f * 5, BOLT_MID, BOLT, None, 1.8, step=2)
    g.part(g.ell(bx + .5, by + .5, 4.4 + (0, .6, .3)[f]), ORB, "round", line=False, shadow=False, bias=0.4)

    # ---- pauldrons: layered plates edged in copper, two rods on each
    for d in (-1, 1):
        px, py = cx + d * 15, 30 + top
        for k, (ox, ln) in enumerate(((0.6, 7.5), (4.6, 6))):
            bx0, by0 = px + d * ox, py - 4.6 + k * 1.4
            g.part(g.poly([(bx0 - 1.5, by0 + 2), (bx0 + 1.5, by0 + 2), (bx0 + d * (1.6 + k * 2), by0 - ln)]), COPPER, "round", shadow=False)
            g.px(bx0 + d * (1.6 + k * 2) - .5, by0 - ln + .4, "#ffffff")
        g.part(g.poly([(px - d * 4, py + 2), (px + d * 6, py + 3), (px + d * 7, py + 10.5), (px + d * 1, py + 9)]), st, "bevel", bevel=2.2, bias=-0.4)
        g.part(g.poly([(px - d * 6.5, py - 3), (px - d * 1, py - 6.6), (px + d * 5.4, py - 4.6), (px + d * 8.6, py + 1.8), (px + d * 6.4, py + 5), (px - d * 5.4, py + 4)], smooth=True), st, "round", bias=0.1)
        g.stroke([(px - d * 5 - .5, py + 2.6), (px - .5, py + 4), (px + d * 6.6 - .5, py + 3.4)], "#dc7e3a")
        g.stroke([(px - d * 5 - .5, py + 3.6), (px - .5, py + 5), (px + d * 6 - .5, py + 4.4)], "#6a2a18")
        g.px(px - d * 2 - .5, py + 3, "#ffeccc")

    # ---- the head: a closed helm under a storm-bird's crest of copper, its wings swept back
    hy = 21 + top
    for d in (-1, 1):
        g.part(g.limb([(cx + d * x, hy + y) for x, y in [(6, 1), (10.5, 1.8), (14.5, -1)]], [3.4, 2.8, .8]), HORN, "round", bias=-.4)
        g.part(g.limb([(cx + d * x, hy + y) for x, y in [(4.5, -3.5), (11, -4), (14.5, -9), (13, -14.5)]], [5.2, 4.8, 3.4, .9]), HORN, "round", bias=.2)
        for x, y in ((8.4, -4), (11.4, -5.4)):
            g.crease([(cx + d * x, hy + y - 2), (cx + d * (x + .8), hy + y + 2)], -1, smooth=False)
    g.part(g.poly([(cx - 7.4, hy - 2), (cx - 5.6, hy - 7), (cx, hy - 9), (cx + 5.6, hy - 7), (cx + 7.4, hy - 2), (cx + 6.6, hy + 5), (cx + 2.6, hy + 9.6), (cx - 2.6, hy + 9.6), (cx - 6.6, hy + 5)]), st, "bevel", bevel=3.6, bias=0.2)
    # the slot his eyes burn in, and the breath slits under it
    g.part(g.poly([(cx - 6.4, hy - 2), (cx + 6.4, hy - 2), (cx + 6, hy + 2), (cx + 2, hy + 4), (cx - 2, hy + 4), (cx - 6, hy + 2)]), SKIN_DARK, "flat", bias=-1.5, shadow=False)
    for k in (0, 2):
        for yy in (6, 7, 8 - k // 2):
            pair(g, cx, k, hy + yy, "#0a0a16")
    # the brow: copper swept up from between his eyes, a tall fin over it
    g.part(g.poly([(cx - 9, hy - 6.4), (cx - 4, hy - 4), (cx, hy - 5), (cx + 4, hy - 4), (cx + 9, hy - 6.4), (cx + 7, hy - 2), (cx + 2, hy + .2), (cx, hy + 2.6), (cx - 2, hy + .2), (cx - 7, hy - 2)]), COPPER, "bevel", bevel=1.6)
    g.part(g.poly([(cx - 1.7, hy - 4), (cx + 1.7, hy - 4), (cx + .6, hy - 10.5), (cx - .6, hy - 10.5)]), COPPER, "round")
    for k, yy, c in ((1, 2, "#fff07a"), (2, 1, "#ffffff"), (3, 1, "#ffffff"), (4, 0, "#ffffff"), (5, 0, "#fff07a"), (2, 2, "#ffb84a"), (4, 1, "#ffb84a")):
        pair(g, cx, k, hy + yy, c)
    if over:
        for d in (-1, 1):
            g.bolt(cx - .5 + d * 6, hy + 1, cx - .5 + d * 14, hy + 3 - f * 2, 40 + f + d, BOLT_MID, BOLT, None, 1.5)

    # ---- the spear and the arm that holds it
    if strike:
        # thrust out level to the right, lightning forking off its head down the second cell
        hx, hyy = cx + 31, 41
        g.part(g.limb([(cx + 15, 34), (cx + 23, 39)], [7.4, 6.2]), st, "round", bias=-0.2)
        g.part(g.limb([(cx - 4, 43.5), (cx + 52, 40)], 2.8), COPPER, "round")
        g.part(g.limb([(cx + 23, 39), (hx, hyy)], [6.6, 5.6]), st, "round")
        g.part(g.limb([(cx + 25.5, 39.6), (cx + 27.5, 40.2)], 7.2), COPPER, "round")
        g.part(g.ell(hx, hyy, 3.6), st, "round")
        tip = (cx + 70, 39)
        for k, (ex, ey) in enumerate(((158, 20), (159, 34), (157, 52), (140, 68), (134, 8))):
            g.bolt(tip[0] - 4, tip[1], ex, ey, 11 + k * 3 + (5 if over else 0), BOLT, BOLT_MID, BOLT_GLOW, 3.6, fork=0.4)
        spear_head(g, cx + 52, 40, -1)
        g.part(g.ell(tip[0] - 1, tip[1], 4), ORB, "round", line=False, shadow=False, bias=1)
        for k, yy in enumerate((27, 48, 53)):
            g.stroke([(cx + 24 + k * 4, yy), (cx + 40 + k * 5, yy - .6)], "#b094ea", smooth=False)
    else:
        sx = cx + 26.5
        hx, hyy = sx - .3, 46 + top
        g.part(g.limb([(cx + 15, 33 + top), (cx + 22.5, 43 + top)], [7.4, 6]), st, "round", bias=-0.5)
        g.part(g.limb([(sx, 77), (sx, 20 + top)], 2.7, smooth=False), COPPER, "round")
        for yy in (58, 59, 70, 71):
            g.crease([(sx - 1.4, yy), (sx + 1, yy)], -1, smooth=False)
        spear_head(g, sx, 20 + top, -90)
        g.part(g.limb([(cx + 22.5, 43 + top), (hx - 1, hyy)], [6.4, 5.4]), st, "round")
        g.part(g.ell(hx, hyy, 3.4), st, "round")
        g.crease([(hx - 2, hyy), (hx + 1.6, hyy)], -1, smooth=False)
        # the storm in the fork
        g.bolt(sx - 5, 9 + top, sx + 4.4, 8 + top, 21 + f * 3, BOLT, BOLT_MID, None, 2.4, step=2)
        g.bolt(sx + 2, 12 + top, sx + 5, 32 + top, 31 + f * 3, BOLT_MID, BOLT, None, 1.8)
    return g.image()


# =================================================================================================
# VII. Nocthul, the Unlit: ink given a mask. He leans out of a broken gilded frame that hangs behind
# him, a crown of brushes in his hair, four arms: two for a brush the size of a halberd, one for his
# palette, one that only drips. In the Negative he is his own opposite, ivory with a black mask.

INK = ramp("#030208", "#0a0814", "#161226", "#29244a", "#4c5a96", "#a8e4f0")
INK_NEG = ramp("#2c2440", "#8c84a4", "#c4bcd4", "#e8e2f0", "#ffffff", "#ffffff")
ROBE = ramp("#020206", "#08060f", "#110d1e", "#1e1836", "#3a3468", "#7a8cd0")
ROBE_NEG = ramp("#241c38", "#6c6488", "#a49cbc", "#d4cce0", "#f6f2fa", "#ffffff")
MASK = ramp("#2a2438", "#8a8098", "#c8bcc4", "#efe6e0", "#ffffff", "#ffffff")
MASK_NEG = ramp("#000000", "#0a0612", "#181024", "#2c2040", "#54408a", "#b094ff")
GILT = ramp("#2a1408", "#6e3f12", "#b0701e", "#e8ac38", "#ffe07a", "#fffbe0")
GILT_NEG = ramp("#0a1420", "#1e3c58", "#3a6c90", "#6cacc8", "#b8ecf4", "#ffffff")
WOOD = ramp("#1a0a0c", "#4a1c1c", "#7e3226", "#b0543a", "#dc8a5c", "#ffd0a0")
VOID = ramp("#000004", "#04030c", "#0a0818", "#120e26", "#1c1638", "#2a2250")
PAINTS = ("#ff3d6e", "#ffb02e", "#26d6c4", "#8a5cff", "#f4f0ff")


def brush(g, x0, y0, deg, ln, k=1.0, gilt=GILT, tip=INK, wood=WOOD, wet=None):
    """A paint brush from the end of its handle: wood, a gilt ferrule, a full pointed head."""
    a = math.radians(deg)

    def at(u, v=0.0):
        return (x0 + math.cos(a) * u - math.sin(a) * v, y0 + math.sin(a) * u + math.cos(a) * v)
    g.part(g.limb([at(0), at(ln * .5), at(ln)], [1.5 * k, 2.6 * k, 2.0 * k], smooth=False), wood, "round")
    g.part(g.poly([at(ln, -1.6 * k), at(ln + 5 * k, -2.6 * k), at(ln + 5 * k, 2.6 * k), at(ln, 1.6 * k)]), gilt, "round")
    g.part(g.poly([at(ln + 5 * k, -2.5 * k), at(ln + 9 * k, -4.0 * k), at(ln + 13 * k, -2.6 * k), at(ln + 18 * k, .4 * k), at(ln + 13 * k, 2.8 * k), at(ln + 9 * k, 3.8 * k), at(ln + 5 * k, 2.5 * k)], smooth=True), tip, "round")
    if wet:
        g.stroke([at(ln + 8 * k, -1.6 * k), at(ln + 12 * k, -1.2 * k), at(ln + 16 * k, 0)], wet, smooth=False)
    return at(ln + 18 * k)


def drip(g, x, y, ln, mat, w=2.0):
    """A run of ink with a bead at its end."""
    g.part(g.limb([(x, y), (x, y + ln)], [w, w * .55], smooth=False), mat, "round", line=False, shadow=False)
    g.part(g.ell(x, y + ln, w * .62, w * .8), mat, "round", line=False, shadow=False, bias=.6)


def nocthul(frame=0, strike=False, neg=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    ink, robe, mask, gilt = (INK_NEG, ROBE_NEG, MASK_NEG, GILT_NEG) if neg else (INK, ROBE, MASK, GILT)
    glow, eye, sheen = ("#8a5cff", "#ffffff", "#8a5cff") if neg else ("#7af0ff", "#ffffff", "#5ad8e8")
    cx = 40 + (3 if strike else 0)
    top = (0, -1, 0)[f] if not strike else 1
    w = (0, 1.2, 2.2)[f]
    g.shadow_on_floor(cx, 77, 20, 2.6, 110)

    # ---- the broken frame behind him, hung askew: gilt moulding round a hole with no picture in it
    def fr(x, y, t=math.radians(-7)):
        return (cx + 1 + math.cos(t) * x - math.sin(t) * y, 31 + top * .5 + math.sin(t) * x + math.cos(t) * y)
    o = [fr(-25, -25), fr(25, -25), fr(25, 27), fr(-25, 27)]
    n = [fr(-19.5, -19.5), fr(19.5, -19.5), fr(19.5, 21.5), fr(-19.5, 21.5)]
    # a piece of it gone at the lower right, and a crack above
    gone = g.poly([fr(14, 12), fr(30, 8), fr(30, 32), fr(6, 32), fr(10, 24), fr(17, 20)])
    hole = g.poly([fr(-20, -20), fr(20, -20), fr(20, 13), fr(12, 22), fr(-20, 22)])
    g.part(hole, VOID if not neg else ramp("#c8bcd8", "#dcd2e6", "#ece4f2", "#f6f2fa", "#ffffff", "#ffffff"), "flat", bias=-2)
    for k in range(9):
        # its depths: a few cold stars, wheeling
        a = k * 2.4 + f * .12
        r = 5 + (k * 37 % 13)
        q = fr(math.cos(a) * r, math.sin(a) * r - 1)
        g.px(q[0], q[1], glow, 150 if k % 2 else 230)
    g.part((g.poly(o) - g.poly(n)) - gone, gilt, "bevel", bevel=2.6)
    for (a, b) in ((o[0], o[1]), (o[0], o[3])):
        for t in range(1, 8):
            x, y = a[0] + (b[0] - a[0]) * t / 8, a[1] + (b[1] - a[1]) * t / 8
            ix, iy = x + (cx - x) * .1, y + (29 - y) * .1
            g.tone(ix, iy, 1)
            g.tone(ix + 1, iy + 1, -2)
    for q in (o[0], o[1], o[3]):
        g.part(g.ell(q[0] + (cx - q[0]) * .09, q[1] + (29 - q[1]) * .09, 4.4), gilt, "round")
        g.part(g.ell(q[0] + (cx - q[0]) * .09, q[1] + (29 - q[1]) * .09, 1.8), ramp("#3a0a1e", "#8a1c40", "#d83a68", "#ff7a9a", "#ffd0dc", "#ffffff"), "round")
    g.part(g.poly([fr(21, 22), fr(27, 20 + w * .4), fr(24, 28 + w * .4), fr(19, 27)]), gilt, "bevel", bevel=1.6)  # a shard adrift

    # ---- the robe: ink poured from the shoulders, running out over the floor in fingers
    hem = [(-19 - w * .5, 74), (-15, 71), (-13, 77), (-8, 72), (-5, 78), (-1, 73), (3, 78.4), (7, 72), (11, 77), (14, 71), (19 + w * .4, 75)]
    body = [(cx - 8, 28 + top), (cx + 8, 28 + top), (cx + 9.5, 40 + top), (cx + 8, 50), (cx + 13 + w * .3, 63)] + [(cx + x, y) for x, y in reversed(hem)] + [(cx - 14 - w * .4, 62), (cx - 8, 50), (cx - 9.5, 40 + top)]
    g.part(g.poly(body, smooth=False), robe, "bevel", bevel=6.5, bias=.35, gain=1.15)
    # brushed folds: long strokes of sheen down it
    for k, (x0, x1, x2) in enumerate(((-5, -6, -12), (-1.5, -2, -4), (2.5, 3, 5), (6, 6.4, 12))):
        g.crease([(cx + x0, 44 + top), (cx + x1, 55), (cx + x2 + math.sin(f * 2 + k) * .8, 71)], -1)
        g.crease([(cx + x0 - 1, 45 + top), (cx + x1 - 1, 56), (cx + x2 - 1 + math.sin(f * 2 + k) * .8, 70)], 1)
    g.stroke([(cx - 9, 53), (cx - 13, 62), (cx - 16, 71)], sheen, 150)
    g.stroke([(cx + 4, 58), (cx + 7, 66), (cx + 8, 70)], sheen, 110)
    # the paint he has wiped on it, still wet
    for (x, y, c, k) in ((-10, 66, 0, 2), (-3, 61, 2, 3), (8, 64, 1, 2), (3, 70, 3, 2), (12, 70, 0, 1)):
        g.dots([(cx + x, y + i) for i in range(k)], PAINTS[c])
        g.px(cx + x + 1, y, PAINTS[c], 170)
    for x, ln in ((-17, 2 + f), (0, 1 + (f + 1) % 3), (16, 2 + (f + 2) % 3)):
        drip(g, cx + x, 73, ln, ink)
    # a gilt cord round the waist
    g.part(g.limb([(cx - 8.6, 47), (cx, 49.6), (cx + 8.6, 47)], 2.4), gilt, "round")
    g.part(g.limb([(cx - 2, 49), (cx - 4, 56 + w * .4), (cx - 3, 62 + w * .5)], [1.8, 1.6, 2.6]), gilt, "round")

    # ---- the two lower arms: the palette, and the hand that drips
    la, lb, lc = (cx - 9, 39 + top), (cx - 17, 47 + top), (cx - 23, 42 + top + (f == 1))
    g.part(g.limb([la, lb], [5, 3.8]), robe, "round", bias=.5)
    g.part(g.limb([lb, lc], [3.8, 2.8]), ink, "round", bias=.4)
    px, py = lc[0] - 4, lc[1] - 2
    pal = g.ell(px, py, 9.2, 6.4, -14) - g.ell(px + 4.4, py + 1.6, 1.7, 1.3)
    g.part(pal, WOOD if not neg else GILT_NEG, "bevel", bevel=1.8, bias=.3)
    for k, (dx, dy) in enumerate(((-6, 1), (-4, -2.8), (0, -4), (4, -3.4), (-1.4, 1.8))):
        c = PAINTS[k]
        g.part(g.ell(px + dx, py + dy, 1.9, 1.5), ramp(mix(c, "#000000", .7), mix(c, "#000000", .4), c, mix(c, "#ffffff", .3), "#ffffff", "#ffffff"), "round", shadow=False)
    for d in (0, 1.6, 3):
        g.part(g.limb([(lc[0] - 1, lc[1] + d - 1.4), (lc[0] - 4 + d * .3, lc[1] + d - 1)], [1.6, 1.1]), ink, "round", shadow=False, bias=.6)
    if not strike:
        ra, rb, rc = (cx + 9, 39 + top), (cx + 16, 49 + top), (cx + 21, 56 + top - (f == 2))
        g.part(g.limb([ra, rb], [5, 3.6]), robe, "round", bias=.1)
        g.part(g.limb([rb, rc], [3.6, 2.6]), ink, "round", bias=.4)
        for k, (dx, dy) in enumerate(((-3, 6), (-.4, 7.4), (2.4, 6.6), (4.8, 4.2))):
            g.part(g.limb([rc, (rc[0] + dx * .7, rc[1] + dy * .55), (rc[0] + dx, rc[1] + dy)], [1.9, 1.6, .7]), ink, "round", shadow=False, bias=.5)
        g.px(rc[0], rc[1] + 9 + f * 2, sheen)
        g.px(rc[0], rc[1] + 10 + f * 2, "#29244a" if not neg else "#d4cce0")

    # ---- shoulders: strokes of a dry brush, splayed like wings
    for d in (-1, 1):
        for k, (ex, ey, r0) in enumerate(((23, 20, 4), (25, 26.5, 4.6), (21.5, 32, 4.4), (16, 36.5, 4))):
            flap = math.sin(f * 2.1 + k) * 1.1
            g.part(g.limb([(cx + d * 5, 31 + top + k), (cx + d * (12 + k * .4), 28 + top + k * 2.2), (cx + d * ex, ey + top + flap)], [6.4, r0 + 1, .8]), robe if k % 2 else ink, "round", bias=.25 - .1 * k)
    g.part(g.poly([(cx - 10, 31 + top), (cx, 27 + top), (cx + 10, 31 + top), (cx + 7, 39 + top), (cx, 43 + top), (cx - 7, 39 + top)]), robe, "bevel", bevel=4, bias=.5)
    # his medal: an eye of light, shut
    g.part(g.ell(cx, 35.4 + top, 3.6, 3.6), gilt, "round")
    g.part(g.ell(cx, 35.4 + top, 2.1), VOID if not neg else MASK, "flat", shadow=False)
    g.dots([(cx - 2, 35 + top), (cx - 1, 35.6 + top), (cx, 35.6 + top), (cx + 1, 35 + top)], glow)

    # ---- the crown of brushes in his hair
    hy = 21 + top
    for k, (deg, kk, c) in enumerate(((-158, .8, 0), (-22, .8, 2), (-128, .92, 1), (-52, .92, 3), (-90, 1.0, 4))):
        c = PAINTS[c]
        a = math.radians(deg)
        paint = ramp(mix(c, "#000000", .75), mix(c, "#000000", .45), mix(c, "#000000", .15), c, mix(c, "#ffffff", .5), "#ffffff")
        # each a small brush: handle, ferrule, a flame of a head
        sway = math.sin(f * 2 + k) * 1.2

        def at(u, v=0.0, a=a + math.radians(sway)):
            return (cx + math.cos(a) * u - math.sin(a) * v, hy - 2 + math.sin(a) * u * .92 + math.cos(a) * v)
        g.part(g.limb([at(5), at(9.4)], 2.0, smooth=False), WOOD if not neg else GILT_NEG, "round")
        g.part(g.limb([at(9.4), at(11.8)], [2.2, 3.4 * kk], smooth=False), gilt, "round")
        g.part(g.poly([at(11.6, -1.8 * kk), at(14, -2.5 * kk), at(19.4 * kk + 1.4, 0), at(14, 2.5 * kk), at(11.6, 1.8 * kk)], smooth=True), paint, "round")
    # hair: ink thrown back
    for d in (-1, 1):
        for k, (x1, y1, x2, y2) in enumerate(((9, -3, 13, 3 + w * .5), (9.6, 2, 13.5, 10 + w * .5), (8, 6, 10.5, 17))):
            g.part(g.limb([(cx + d * 4, hy - 4 + k * 2), (cx + d * x1, hy + y1), (cx + d * x2, hy + y2)], [5, 3.8, .8]), ink, "round", bias=.1)
    g.part(g.ell(cx, hy - 2, 8, 7.4), ink, "round", bias=.2)
    # ---- the mask: long blank porcelain, one eye a slit of light, ink running from the other
    g.part(g.poly([(cx - 7.4, hy - 3), (cx - 5, hy - 7.4), (cx, hy - 9), (cx + 5, hy - 7.4), (cx + 7.4, hy - 3), (cx + 7, hy + 4), (cx + 4, hy + 10.4), (cx, hy + 14.4), (cx - 4, hy + 10.4), (cx - 7, hy + 4)]), mask, "bevel", bevel=2.6, bias=1.1)
    dark = "#0a0612" if not neg else "#f4eeff"
    soft = "#8a8098" if not neg else "#54408a"
    # the open eye: a long slit tilted up and out, burning
    g.dots([(cx - 6, hy), (cx - 5, hy), (cx - 5, hy + 1), (cx - 4, hy + 1), (cx - 3, hy + 1), (cx - 4, hy + 2), (cx - 3, hy + 2), (cx - 2, hy + 2), (cx - 6, hy + 1), (cx - 5, hy + 2), (cx - 3, hy + 3)], dark)
    g.dots([(cx - 5, hy + 1), (cx - 3, hy + 2)], glow)
    g.px(cx - 4, hy + 1, eye)
    g.px(cx - 4, hy + 2, eye)
    # the other a round hole, and ink down the porcelain from it to the chin
    for yy in range(-1, 4):
        for xx in range(1, 6):
            if (xx - 3) ** 2 + (yy - 1) ** 2 <= 5:
                g.px(cx + xx, hy + yy, dark)
    for yy in range(4, 12 + f):
        g.px(cx + 3, hy + yy, dark)
        if yy < 8:
            g.px(cx + 4, hy + yy, dark)
    g.px(cx + 2, hy, sheen)
    # a nose no more than a shadow, a crack from the crown
    g.dots([(cx - 1, hy + 5), (cx, hy + 6)], soft)
    g.stroke([(cx + 1, hy - 8), (cx - 1, hy - 5), (cx + 1, hy - 3)], soft, smooth=False)
    g.dots([(cx - 2, hy + 9), (cx - 1, hy + 9), (cx, hy + 9)], soft)

    # ---- the two upper arms and the great brush
    if strike:
        # swung level: the head far out in the second cell, a wave of ink thrown off it
        tone = ("#161226", "#29244a", "#4c5a96", "#7af0ff") if not neg else ("#e8e2f0", "#ffffff", "#c4bcd4", "#8a5cff")
        for k, (r, a0, a1, c) in enumerate(((74, -40, 34, 0), (71, -34, 30, 1), (67, -26, 24, 2), (78, -30, 26, 0))):
            for t in range(a0 * 3, a1 * 3):
                q = math.radians(t / 3)
                for e in range(4 if k == 0 else 2):
                    if (t * 7 + k * 13 + e * 5) % 11 < 9 - k:
                        g.px(cx + math.cos(q) * (r + e), 42 + math.sin(q) * (r - 28 + e * .6), tone[c])
        wave = g.poly([(cx + 44, 8), (cx + 60, 14), (cx + 72, 28), (cx + 76, 42), (cx + 72, 56), (cx + 60, 68), (cx + 46, 74), (cx + 58, 62), (cx + 64, 50), (cx + 65, 40), (cx + 62, 28), (cx + 54, 16)], smooth=True)
        g.part(wave, ink, "round", bias=.5, gain=1.3)
        g.stroke([(cx + 60, 17), (cx + 69, 30), (cx + 72, 42), (cx + 69, 54), (cx + 60, 65)], tone[3])
        for k, (x, y, r) in enumerate(((52, 6, 1.8), (68, 14, 2.4), (77, 24, 1.6), (78, 60, 2.2), (66, 70, 1.8), (75, 70, 1.2), (47, 78, 1.4), (73, 8, 1.2))):
            g.part(g.ell(cx + x, y, r), ink, "round", bias=.8)
        g.part(g.limb([(cx - 9, 33), (cx + 4, 41), (cx + 14, 44)], [6.4, 5, 3.6]), robe, "round", bias=.4)
        brush(g, cx - 14, 47, -4, 58, 1.35, gilt, ink, WOOD if not neg else GILT_NEG, glow)
        g.part(g.limb([(cx + 9, 32), (cx + 20, 37), (cx + 30, 43)], [6.4, 5, 3.6]), robe, "round", bias=.5)
        for hx, hh in ((cx + 14, 44.6), (cx + 30, 43.4)):
            g.part(g.ell(hx, hh, 3.2), ink, "round", bias=.7)
            g.crease([(hx - 1.6, hh), (hx + 1.6, hh)], -1, smooth=False)
        for k, c in enumerate(PAINTS):
            g.stroke([(cx + 40 + k * 2, 26 + k * 7), (cx + 52 + k, 24 + k * 8)], c, 200, smooth=False)
    else:
        # held upright across him, its wet head over his shoulder
        bx, by = cx + 25 - w * .2, 74
        deg = -92
        a = math.radians(deg)
        h1 = (bx + math.cos(a) * 25, by + math.sin(a) * 25)
        h2 = (bx + math.cos(a) * 38, by + math.sin(a) * 38)
        g.part(g.limb([(cx + 9, 32 + top), (cx + 18, 39 + top), h2], [6, 4.6, 3.2]), robe, "round", bias=.1)
        tip = brush(g, bx, by, deg, 45, 1.25, gilt, ink, WOOD if not neg else GILT_NEG, glow)
        g.part(g.limb([(cx - 8, 34 + top), (cx + 3, 45 + top), h1], [5.6, 4.6, 3.2]), robe, "round", bias=.5)
        for q in (h1, h2):
            g.part(g.ell(q[0], q[1], 3.0), ink, "round", bias=.7)
            g.crease([(q[0] - 1.6, q[1] + 1), (q[0] + 1.6, q[1])], -1, smooth=False)
        g.px(tip[0] + 1, tip[1] + 3, glow)
        for k in range(3):
            g.px(tip[0] + 3 + (k * 3 + f) % 4, tip[1] + 14 + (k * 7 + f * 3) % 16, sheen)
    return g.image()

# ---- Ouroveth, the Sky-Eater ----
# He is seen from above and drawn pointing right: the client turns him the way he flies (<Heading/>),
# so there is no up or down side to him, only a left and a right. His body is coil.py's.

JADE = ramp("#031416", "#0a3a3c", "#126a64", "#24a68e", "#6ee4bc", "#e8fff2")
JADE_DEEP = ramp("#020e12", "#072a30", "#0c4a4c", "#167468", "#38ac90", "#a4f4d4")
PLUME = ramp("#24040f", "#640c22", "#ae1e34", "#ee4c42", "#ff9c5e", "#ffeab4")
PLUME_B = ramp("#1c0820", "#4a1444", "#7e2464", "#bc3e7c", "#f07a94", "#ffd4d0")
MAW = ramp("#12010a", "#38061c", "#700f30", "#b02c48", "#ee6c70", "#ffc8bc")
IVORY = ramp("#2a1c1a", "#7a6450", "#c0a886", "#ece0bc", "#fffdea", "#ffffff")
GOLDEN = ramp("#2c1406", "#7a4410", "#c07e1c", "#f0b83a", "#ffe888", "#fffce4")
SKYGLOW, EYE = "#7affda", "#ffe84a"


def plume(g, x, y, ang, ln, w, mat, tip=None):
    """A long feather lying back from (x, y): a blade with a quill, its end notched."""
    a = math.radians(ang)
    ux, uy = math.cos(a), math.sin(a)
    nx, ny = -uy, ux
    at = lambda t, s: (x + ux * ln * t + nx * w * s, y + uy * ln * t + ny * w * s)
    g.part(g.poly([at(0, .22), at(.35, .52), at(.78, .5), at(.86, .2), at(1, 0), at(.84, -.24), at(.78, -.5), at(.35, -.52), at(0, -.22)], smooth=False), mat, "bevel", bevel=1.8, shadow=False)
    g.stroke([at(.08, 0), at(.8, 0)], tip or "#ffd890", 200, smooth=False)


def ouroveth(frame=0, strike=False):
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    sw = (0, 1.3, -1.1)[f] if not strike else 0
    cy = 40
    # the neck behind the skull
    g.part(g.limb([(0, cy), (26, cy)], [25, 27], smooth=False), JADE_DEEP, "round")
    for k in range(3):
        x = 3 + k * 6
        g.crease([(x - 3, cy - 11), (x + 2, cy), (x - 3, cy + 11)], -1)
    # the mane: two ranks of plumes laid back round the skull, breathing
    for rank, (r0, ln, w, mat) in enumerate(((13, 27, 7.4, PLUME_B), (14.5, 21, 6.6, PLUME))):
        for k in range(5):
            for s in (-1, 1):
                a = 180 - s * (14 + k * 21 + rank * 9 + sw * (1.6 if k % 2 else -1.4) + (7 if strike else 0))
                b = math.radians(a)
                plume(g, 31 + math.cos(b) * 5 - rank, cy + math.sin(b) * r0, a, ln - k * 2.6, w, mat, "#ffb0a0" if rank == 0 else "#ffe49a")
    # the horns, swept back over it
    for s in (-1, 1):
        g.part(g.limb([(38, cy + s * 11), (28, cy + s * 20), (15, cy + s * 27), (3, cy + s * 27.5 + s * sw * .4)], [8.4, 7, 4.6, 1]), IVORY, "round", bias=.2 if s < 0 else -.4)
        for t in ((32, 16.4), (26, 21.4), (20, 24.6)):
            g.crease([(t[0] - 2, cy + s * (t[1] - 3)), (t[0] + 1, cy + s * (t[1] + 3))], -1, smooth=False)
        g.part(g.limb([(43, cy + s * 13), (37, cy + s * 19), (30, cy + s * 21)], [5, 3.6, 1]), IVORY, "round", bias=.4)
    if strike:
        # agape: the jaws thrown wide round a red gullet, fangs all the way about it
        jaw = g.poly([(40, cy - 17), (54, cy - 24), (70, cy - 19), (78, cy - 8), (79, cy), (78, cy + 8), (70, cy + 19), (54, cy + 24), (40, cy + 17)], smooth=True)
        g.part(jaw, JADE, "bevel", bevel=5)
        g.part(g.ell(60, cy, 15.5, 17.5), MAW, "flat", bias=-1.4)
        g.part(g.ell(57, cy, 11, 13), MAW, "flat", line=False, shadow=False, bias=-2.6)
        g.part(g.ell(54, cy, 6, 7.5), MAW, "flat", line=False, shadow=False, bias=-4)
        g.part(g.limb([(52, cy), (62, cy + 1.5), (70, cy - 1)], [8, 7, 3]), PLUME, "round", bias=.4)
        g.crease([(54, cy), (68, cy)], -2, smooth=False)
        for k in range(13):
            a = math.radians(-138 + k * 23)
            big = k in (4, 8)
            x, y = 60 + math.cos(a) * 16.4, cy + math.sin(a) * 18.4
            q = a + math.pi / 2
            d = 9.5 if big else 5.4
            w = 2.6 if big else 1.9
            g.part(g.poly([(x + math.cos(q) * w, y + math.sin(q) * w), (x - math.cos(a) * d, y - math.sin(a) * d), (x - math.cos(q) * w, y - math.sin(q) * w)]), IVORY, "round", bias=.8, shadow=False)
        g.halo(52, cy, 7, SKYGLOW, 110)
    else:
        g.part(g.poly([(20, cy - 10), (34, cy - 14.5), (47, cy - 15.5), (56, cy - 11), (68, cy - 8.5), (76, cy - 5), (78.4, cy), (76, cy + 5), (68, cy + 8.5), (56, cy + 11), (47, cy + 15.5), (34, cy + 14.5), (20, cy + 10)], smooth=True), JADE, "round", gain=1.15)
        for s in (-1, 1):
            # fangs over the lip, nostrils
            for x, d in ((71, 3.6), (64, 2.8), (59, 2.4)):
                yy = cy + s * (7 + (78 - x) * .16)
                g.part(g.poly([(x - 1.6, yy), (x + .6, yy + s * d), (x + 1.8, yy)]), IVORY, "flat", bias=1, shadow=False)
            g.dots([(73, cy + s * 3.4), (72, cy + s * 3.4)], "#02100f")
            g.crease([(56, cy + s * 6), (66, cy + s * 5), (74, cy + s * 4.6)], -1)
    # the crown of the skull: gold plates down the middle, scales off it
    back = -7 if strike else 0
    g.part(g.poly([(12, cy - 7), (28, cy - 10), (44 + back, cy - 8), (52 + back, cy), (44 + back, cy + 8), (28, cy + 10), (12, cy + 7)], smooth=True), JADE, "bevel", bevel=4, bias=.2)
    for k, (x, w) in enumerate(((22, 5), (29, 6.4), (37, 7.4))):
        if strike and k == 2:
            x = 36
        g.part(g.poly([(x - 5, cy), (x, cy - w), (x + 6, cy), (x, cy + w)]), GOLDEN, "bevel", bevel=2)
        g.dots([(x + .5, cy - .5)], SKYGLOW)
    if not strike:
        for x, w in ((47, 3.8), (54, 3.2), (60.5, 2.6)):
            g.part(g.poly([(x - 4, cy), (x, cy - w), (x + 4.4, cy), (x, cy + w)]), GOLDEN, "bevel", bevel=1.4, shadow=False)
        for s in (-1, 1):
            for (x, y) in ((43, 7), (47, 9), (51, 6.6), (41, 11), (57, 5.6), (30, 10)):
                g.crease([(x - 2, cy + s * (y - 1.6)), (x, cy + s * y), (x - 2, cy + s * (y + 1.6))], -1, smooth=False)
    # the brows and the eyes under them, burning
    ex = 43 if strike else 49
    for s in (-1, 1):
        y = cy + s * (12.6 if not strike else 14.5)
        g.halo(ex, y, 5.5, EYE, 120)
        g.part(g.poly([(ex - 5, y - s * .6), (ex, y + s * 2.6), (ex + 5.4, y - s * 1.8), (ex, y - s * 2.6)]), ramp("#5a2a04", "#e0901a", "#ffd23a", "#fff27a", "#ffffff", "#ffffff"), "flat", bias=.6, shadow=False)
        g.stroke([(ex - 1, y - s * 2), (ex + 1, y + s * 1.6)], "#1a0604", smooth=False)
        g.part(g.limb([(ex - 9, y - s * 1), (ex - 1, y - s * 3.4), (ex + 7, y - s * 3.8)], [2, 3.4, 1.4]), GOLDEN, "round", shadow=False)
    # whiskers, trailing in the wind
    for s in (-1, 1):
        x0 = 66 if not strike else 70
        y0 = cy + s * (9 if not strike else 19)
        pts = [(x0, y0), (x0 - 8, y0 + s * (9 + sw)), (x0 - 20, y0 + s * (12 - sw * 1.6)), (x0 - 32, min(77, max(2, y0 + s * (18 + sw * 2))))]
        g.stroke(pts, "#7a4410")
        g.stroke([(a, b - 1) for a, b in pts], "#ffe07a")
    return g.image()

def hatchling(frame=0, strike=False, proud=False):
    """Lil' Ouroveth, for a pet: him before he ate anything much, coiled on himself with his head up
    and his tail over the side. `proud` as he spits: his mane out and the light in his throat."""
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    up, sw = (0, -1, 1)[f], (0, 1.6, -1.4)[f]
    g.shadow_on_floor(37, 74, 30, 4, 110)
    # his tail out at the left, its fan up
    for k in range(-2, 3):
        plume(g, 10, 56, 250 - k * 19 + sw * 2, 17 - abs(k) * 2, 6, PLUME if k % 2 else PLUME_B, "#ffe49a")
    g.part(g.limb([(30, 68), (17, 67), (10, 57)], [12, 8, 3]), JADE, "round")
    # two rounds of him
    for (cy, rx, ry, w) in ((63, 24, 7.6, 15), (51, 17, 5.6, 13)):
        back = [(38 + math.cos(math.radians(a)) * rx, cy + math.sin(math.radians(a)) * ry) for a in range(180, 361, 20)]
        fore = [(38 + math.cos(math.radians(a)) * rx, cy + math.sin(math.radians(a)) * ry) for a in range(-6, 187, 16)]
        g.part(g.limb(back, w), JADE_DEEP, "round")
        g.part(g.limb(fore, w), JADE, "round", gain=1.15)
        for a in range(8, 180, 21):
            t = math.radians(a)
            x, y = 38 + math.cos(t) * rx, cy + math.sin(t) * ry
            g.crease([(x - 2.6, y - w * .34), (x + 1.4, y - w * .06), (x - 2.6, y + w * .24)], -1)
            g.part(g.poly([(x - 3, y + w * .3), (x, y + w * .12), (x + 3, y + w * .3), (x, y + w * .5)]), GOLDEN, "bevel", bevel=1.2, shadow=False)
    # the neck up out of them, plated down its front
    neck = [(28, 47), (22, 38 + up), (26, 27 + up), (36, 21 + up)]
    g.part(g.limb(neck, [13, 12, 11.4, 12]), JADE, "round", gain=1.15)
    for (x, y) in ((31.4, 43), (27.4, 38 + up), (28.6, 32 + up)):
        g.part(g.poly([(x - 2.6, y), (x, y - 2.6), (x + 3, y), (x, y + 2.6)]), GOLDEN, "bevel", bevel=1.2, shadow=False)
    # the mane laid back off his skull
    out = 9 if proud else 0
    for rank, (ln, w, mat, tip) in enumerate(((23, 7.4, PLUME_B, "#ffb0a0"), (17, 6.4, PLUME, "#ffe49a"))):
        for k in range(4):
            plume(g, 32 - rank, 19 + up + k * 1.5, 246 - k * (27 + out * .6) + rank * 9 + sw * (1.5 if k % 2 else -1), ln + out * .3 - k * 1.6, w, mat, tip)
    for (y0, x1, y1) in ((13, 21, 1), (16, 14, 9)):
        g.part(g.limb([(38, y0 + up), ((38 + x1) / 2, y0 - 7 + up), (x1, y1 + up)], [5.4, 4, 1]), IVORY, "round", bias=.3)
    # the head, turned a little to us, its jaw hung open when it spits
    jaw = 6 if strike or proud else 1.4
    if jaw > 3:
        g.part(g.poly([(42, 24 + up), (66, 22 + up), (62, 29 + up), (44, 30 + up)]), MAW, "flat", bias=-1)
        g.halo(56, 25 + up, 8, SKYGLOW, 190)
    g.part(g.poly([(35, 24 + up), (48, 25 + up + jaw * .6), (62, 24 + up + jaw), (61, 28 + up + jaw), (48, 31 + up + jaw * .7), (36, 30 + up)], smooth=True), JADE_DEEP, "round", bias=.3)
    g.part(g.poly([(30, 20 + up), (36, 11 + up), (47, 9 + up), (55, 14 + up), (66, 16 + up), (69, 21 + up), (64, 25 + up), (48, 25 + up), (36, 28 + up)], smooth=True), JADE, "round", gain=1.2)
    for x, d in ((64, 4.4), (57, 3), (51, 2.6)):
        g.part(g.poly([(x - 1.5, 24 + up), (x, 24 + d + up), (x + 1.6, 24 + up)]), IVORY, "flat", bias=1, shadow=False)
    for x, w in ((38, 4), (45, 3.4)):
        g.part(g.poly([(x - 4, 13.4 + up), (x, 13.4 - w + up), (x + 4, 12.6 + up), (x, 13 + w * .7 + up)]), GOLDEN, "bevel", bevel=1.4, shadow=False)
    g.dots([(65, 18 + up), (64, 18 + up)], "#02100f")
    g.crease([(55, 21 + up), (62, 21.6 + up), (67, 21 + up)], -1)
    # a big round eye: he's young
    g.halo(49, 17 + up, 6, EYE, 130)
    g.part(g.ell(49, 17.4 + up, 4.2, 3.8), ramp("#5a2a04", "#e0901a", "#ffd23a", "#fff27a", "#ffffff", "#ffffff"), "flat", bias=.6, shadow=False)
    g.stroke([(50, 15 + up), (50, 19 + up)], "#1a0604", smooth=False)
    g.dots([(48, 15 + up), (48, 16 + up)], "#ffffff")
    g.part(g.limb([(43, 14 + up), (49, 12.6 + up), (55, 15 + up)], [2, 3.2, 1.4]), GOLDEN, "round", shadow=False)
    for (a, b) in (((63, 24), (70, 34)), ((60, 26), (62, 38))):
        pts = [(a[0], a[1] + up), ((a[0] + b[0]) / 2 + 3, (a[1] + b[1]) / 2 + sw + up), (b[0] + sw, b[1] + up)]
        g.stroke(pts, "#7a4410")
        g.stroke([(x, y - 1) for x, y in pts], "#ffe07a")
    return g.image()


FLESH = ramp("#1c0410", "#54102a", "#921f3e", "#d04658", "#ff8f86", "#ffe0d0")
FLESH_B = ramp("#14031a", "#3a0c40", "#6a1c5e", "#a03878", "#dc6c94", "#ffc0c8")
VEIN = ramp("#06141c", "#0c3a4c", "#147084", "#26b4b0", "#7af4dc", "#eafff8")


def wyrm_heart(frame=0, strike=False):
    """What beats inside him: a heart the size of a house, hung on ribs and arteries, the sky he has
    eaten glowing through the splits in it. It swells as it beats (its strike)."""
    f = frame % 3
    g = Figure(CELL * 2 if strike else CELL, CELL)
    cx, k = 40, (1.0, 1.03, 1.06)[f] if not strike else 1.14
    P = lambda x, y: (cx + x * k, 44 + y * k)
    g.shadow_on_floor(cx, 77, 22, 2.8, 120)
    # ribs behind it
    for s in (-1, 1):
        for j, (y, r) in enumerate(((-26, 30), (-8, 35), (12, 32))):
            g.part(g.limb([(cx + s * 6, 44 + y - 6), (cx + s * r * .8, 44 + y - 7), (cx + s * r, 44 + y + 6), (cx + s * (r - 8), 44 + y + 17)], [4, 5.4, 4.6, 1.4]), IVORY, "round", bias=-.9 if s > 0 else -.3)
    # the great vessels: up into the dark, and down
    for (pts, w, m) in (([(-7, -14), (-13, -27), (-8, -46)], [13, 11, 10], FLESH_B), ([(9, -14), (16, -24), (25, -27), (38, -36)], [12, 11, 9, 8], VEIN),
                        ([(2, -16), (3, -30), (13, -46)], [12, 10, 9], FLESH), ([(-16, 4), (-28, 12), (-39, 9)], [8, 7, 6], VEIN), ([(6, 24), (13, 33), (28, 34)], [8, 6, 4], FLESH_B)):
        g.part(g.limb([P(*q) for q in pts], [a * k for a in w]), m, "round")
        for t in range(1, len(pts)):
            (x, y) = P(*pts[t])
            g.crease([(x - 4, y - 1), (x + 4, y + 1)], -1, smooth=False)
    # the muscle: two chambers, one lying over the other
    g.part(g.poly([P(-20, -10), P(-10, -19), P(4, -17), P(12, -6), P(8, 14), P(-2, 29), P(-14, 20), P(-22, 6)], smooth=True), FLESH, "round", gain=1.2)
    g.part(g.poly([P(-3, -16), P(12, -20), P(23, -11), P(24, 3), P(15, 18), P(1, 31), P(-4, 16), P(2, 0)], smooth=True), FLESH, "round", bias=.25, gain=1.2)
    # gold veins of what he has eaten over it, and the splits it shines through
    for pts in ([(-18, -4), (-10, 2), (-13, 12), (-6, 20)], [(17, -13), (12, -3), (17, 6), (9, 16)], [(-8, -15), (-4, -6), (-9, 1)], [(4, 27), (6, 15), (2, 6)]):
        g.stroke([P(x + .8, y + .8) for x, y in pts], "#3a0616", 200)
        g.stroke([P(*q) for q in pts], "#ff9c7a")
    glow = 200 if strike else (90, 130, 170)[f]
    for (x, y, r, tilt) in ((-10, 7, 8, 62), (11, -3, 9.5, 112), (3, 17, 6, 80)):
        (hx, hy) = P(x, y)
        g.halo(hx, hy, r + 4, SKYGLOW, glow)
        g.part(g.ell(hx, hy, r * .82, r * (.24 if not strike else .4), tilt), VEIN, "flat", bias=2.4, shadow=False)
        a = math.radians(tilt)
        g.stroke([(hx - math.cos(a) * r * .5, hy - math.sin(a) * r * .5), (hx + math.cos(a) * r * .5, hy + math.sin(a) * r * .5)], "#ffffff", smooth=False)
    if strike:
        for j in range(16):
            a = math.radians(j * 22.5)
            g.dots([(cx + math.cos(a) * (33 + j % 3), 44 + math.sin(a) * (31 + j % 2))], (SKYGLOW, "#ffffff")[j % 2])
    # wet light
    g.stroke([P(-15, -9), P(-11, -13), P(-6, -14)], "#fff4ec")
    g.stroke([P(8, -15), P(14, -15), P(18, -11)], "#fff4ec")
    return g.image()


from crucible.caedryn import caedryn  # noqa: E402  (X and IX, in files of their own)
from crucible.mirabel import mirabel  # noqa: E402

# name -> (how it's drawn, its three idle frames' and its strike's arguments)
SPRITES = {
    "Tavrex, the Storm Warden": (tavrex, [(0,), (1,), (2,), (0, True)]),
    "Tavrex, Overcharged": (tavrex, [(0, False, True), (1, False, True), (2, False, True), (1, True, True)]),
    "Nocthul, the Unlit": (nocthul, [(0,), (1,), (2,), (0, True)]),
    "Nocthul, the Negative": (nocthul, [(0, False, True), (1, False, True), (2, False, True), (0, True, True)]),
    "Ouroveth, the Sky-Eater": (ouroveth, [(0,), (1,), (2,), (0, True)]),
    "Ouroveth's Heart": (wyrm_heart, [(0,), (1,), (2,), (1, True)]),
    "Ouroveth, Hatchling": (hatchling, [(0,), (1,), (2,), (0, True)]),
    "Ouroveth, Hatchling Proud": (hatchling, [(0, False, True), (1, False, True), (2, False, True), (1, True, True)]),
    "Mirabel, the Last Wager": (mirabel, [(0,), (1,), (2,), (0, True)]),
    "Mirabel, All In": (mirabel, [(0, False, True), (1, False, True), (2, False, True), (0, True, True)]),
    "Caedryn, the First Climber": (caedryn, [(0,), (1,), (2,), (0, True)]),
    "Caedryn, Crowned": (caedryn, [(0, False, True), (1, False, True), (2, False, True), (0, True, True)]),
}


def all_sprites(only=""):
    """name -> its three idle frames and its strike (twice as wide)."""
    return {name: [fn(*a) for a in frames] for name, (fn, frames) in SPRITES.items() if only in name}


# where each champion's head is in its cell, for its pet's icon: (x, y, width)
HEADS = {"Tavrex, the Storm Warden": (20, 5, 32), "Nocthul, the Unlit": (24, 4, 32),
         "Ouroveth, Hatchling": (36, 2, 32), "Mirabel, the Last Wager": (24, 4, 32),
         "Caedryn, the First Climber": (22, 0, 32)}


def pet_icon(name, sprites, heads=HEADS):
    """The champion's head, halved to 16x16 (its generator's icon): each pixel the commonest of its
    four, so the lines stay lines."""
    x, y, w = heads[name]
    head = sprites[name][0].crop((x, y, x + w, y + w))
    k = w // 16
    out = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for j in range(16):
        for i in range(16):
            four = [head.getpixel((i * k + a, j * k + b)) for a in range(k) for b in range(k)]
            solid = [c for c in four if c[3] > 128]
            if len(solid) * 2 >= len(four):
                out.putpixel((i, j), max(solid, key=lambda c: (solid.count(c), sum(c[:3]))))
    return out
