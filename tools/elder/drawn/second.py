"""The Abyss's, the Manor's, the Beachzone's, the Locker's, the Trench's and the Tomb's bosses."""
import math

from .kit import *  # noqa: F401,F403
from .kit import along, Man
from .first import CHITIN, COAT, JADE, NIGHTSKY, PALE, STRIPE, VENOM

EMBER = ramp("#140404", "#3c0c08", "#701808", "#ac3010", "#ec6c24", "#ffd484")
HORN = ramp("#0c0808", "#2c2020", "#544040", "#846860", "#bca090", "#f0dcc8")
CAPE = ramp("#020206", "#0a0a14", "#161626", "#262640", "#404068", "#8c8cbc")
LINING = ramp("#20020a", "#580814", "#94101c", "#d42430", "#ff6460", "#ffd0c0")
VAMP = ramp("#241c34", "#645878", "#a498b4", "#d8d0e0", "#f8f4fc", "#ffffff")
GINGER = ramp("#2c1004", "#7c3408", "#c05c10", "#f08c28", "#ffc46c", "#fff0c8")
SUNMASK = ramp("#2c1804", "#805010", "#c88820", "#f8c43c", "#fff08c", "#ffffff")
SEADARK = ramp("#04100e", "#0c2c28", "#164c44", "#287464", "#50ac8c", "#b4ecc4")
OCTO = ramp("#0c1c14", "#1c4830", "#34784c", "#58ac68", "#98dc8c", "#e8ffc8")
MERTAIL = ramp("#02181c", "#084444", "#107468", "#28ac8c", "#74e4b4", "#e4fff0")
AUBURN = ramp("#1c0604", "#54160c", "#8c2c18", "#c4502c", "#f08c58", "#ffd8b0")
MERSKIN = ramp("#24402c", "#648c5c", "#a0c484", "#d4e8a8", "#f4fcd4", "#ffffff")
STAR = ramp("#04061c", "#0c1444", "#182878", "#2c4cb4", "#6490ec", "#d0ecff")
LIONS = ramp("#241004", "#6c3c10", "#ac7024", "#dca440", "#fcd47c", "#fff8d4")
EARTH = ramp("#06180a", "#184c1c", "#2c8030", "#50b444", "#98e070", "#ecffc0")
LINEN = ramp("#24201c", "#7c7460", "#b4a888", "#e0d4b4", "#fcf4dc", "#ffffff")
MUMMY = ramp("#141814", "#48503c", "#7c8468", "#acb494", "#d8dcc0", "#ffffff")
BATH = ramp("#0c0408", "#34101c", "#641c30", "#983048", "#d45c70", "#ffb8b8")


def malphas(p, dead=False):
    """The Archdemon: a furnace with horns, its chest a grate over the fire, wings of cooling slag.
    Raised, the fire has gone out and something colder burns behind the grate."""
    wide = p == 3
    g = Look(wide, [(EMBER, ASH), (FIRE, SOUL), (HORN, OLDBONE), (CRIMSON, SHROUD), (DARK, DARK), (ORANGE, SOUL)] if dead else None)
    t, s, l = (0, -1.4, 1, 0)[p], (0, 1.4, -1.4, 0)[p], 2.6 if wide else 0
    cx = 23
    g.shadow_on_floor(cx, 45.6, 15, 2, 90)
    for d in (-1, 1):
        batwing(g, cx + d * 5 + l, 22 + t, d, 19, (13, 16, 6, 17)[p], CRIMSON, EMBER if not dead else OLDBONE, 4, 13, -.3 + .2 * (d > 0))
    # below, it's fire
    flame(g, cx - 2 - s, 46 + t * .3, 14, 20, p, FIRE, 5, -.2, -2)
    g.part(g.poly([(cx - 8 + l * .4, 31 + t), (cx + 8 + l * .4, 31 + t), (cx + 6 - s, 38 + t), (cx + 1 - s, 44 + t), (cx - 2 - s, 38 + t), (cx - 6 - s, 42 + t)], smooth=True), EMBER, "bevel", bevel=3, bias=.1)
    for q in (-4, 0, 4):
        g.stroke([(cx + q + l * .4, 33 + t), (cx + q * .7 - s * .6, 38 + t)], SOULEYE if dead else "#ffbc34", smooth=False)
    # the trunk
    g.part(g.poly([(cx - 12 + l, 19 + t), (cx - 5 + l, 16 + t), (cx + 5 + l, 16 + t), (cx + 12 + l, 19 + t), (cx + 10 + l * .7, 28 + t), (cx + 7 + l * .4, 34 + t), (cx - 7 + l * .4, 34 + t), (cx - 10 + l * .7, 28 + t)], smooth=True), EMBER, "round", bias=.3)
    # the grate in the chest
    g.part(g.ell(cx + l * .8, 26 + t, 7, 6), DARK, "flat", bias=-1.4)
    (soulfire(g, cx + l * .8, 31.6 + t, 10, 11, p, 3) if dead else flame(g, cx + l * .8, 31.6 + t, 10, 11, p, FIRE, 3, .3))
    for q in (-4.4, 0, 4.4):
        g.part(g.limb([(cx + l * .8 + q, 20 + t), (cx + l * .8 + q * 1.16, 26 + t), (cx + l * .8 + q * .8, 32 + t)], 1.7), HORN, "round", bias=.3)
    g.part(g.ring(cx + l * .8, 26 + t, 7, 1.8, ry=6), HORN, "round", bias=.1)
    # the head: a goat's skull of slag
    hx, hy = cx + 1 + l * 1.6, 11.6 + t
    if dead:
        soulfire(g, hx, hy - 3, 9, 11, p, 4)
    else:
        flame(g, hx, hy - 2, 10, 12, p, FIRE, 4, .1)
    for d in (-1, 1):
        g.part(g.limb([(hx + d * 4, hy - 3), (hx + d * 10, hy - 4), (hx + d * 13.4, hy - 9), (hx + d * 11, hy - 11.6)], [4.6, 4, 2.8, .8]), HORN, "round", bias=.4)
        for u, v in ((7, -4), (10.4, -5)):
            g.crease([(hx + d * u, hy + v - 2), (hx + d * (u + .6), hy + v + 2)], -1, smooth=False)
        g.part(g.poly([(hx + d * 5, hy - 1), (hx + d * 11, hy + 1.6), (hx + d * 5, hy + 3)]), EMBER, "bevel", bevel=1, bias=.1)
    if dead:
        skullhead(g, hx, hy, 6.6, OLDBONE, open=3 if wide else 0)
    else:
        g.part(g.poly([(hx - 6, hy - 5), (hx + 6, hy - 5), (hx + 6.6, hy), (hx + 4, hy + 5), (hx + 3, hy + 9), (hx - 3, hy + 9), (hx - 4, hy + 5), (hx - 6.6, hy)]), EMBER, "bevel", bevel=2.6, bias=.8)
        for d in (-1, 1):
            g.part(g.poly([(hx + d * 1.4, hy + .6), (hx + d * 5.6, hy - 2.4), (hx + d * 5, hy + 1.4)]), FIRE, "flat", bias=1.8, line=False)
        mouth(g, hx, hy + 5.6, 6, 3 + 2 * wide, 3, BONE, ORANGE)
    spike(g, hx, hy - 4, 0, 6, 3, HORN, .3)
    # arms, clawed
    for d in (-1, 1):
        if wide and d > 0:
            pts = [(cx + 12 + l, 20), (42, 20), (51, 19)]
        else:
            pts = [(cx + d * 11 + l, 20 + t), (cx + d * 17, 26 + t), (cx + d * 17 + l, 32 + t + s * d)]
        g.part(g.ell(pts[0][0], pts[0][1], 4.8), EMBER, "round", bias=.6 - .5 * (d < 0))
        spike(g, pts[0][0] + d * 1, pts[0][1] - 3, d * 30, 6, 3, HORN, .3)
        g.part(g.limb(pts, [6, 5.4, 5]), EMBER, "round", bias=.3 - .5 * (d < 0))
        if dead:
            crack(g, [pts[0], ((pts[0][0] + pts[1][0]) / 2, (pts[0][1] + pts[1][1]) / 2 + 1), pts[1]])
        for a in ((60, 90, 120) if wide and d > 0 else (150, 180, 210)):
            spike(g, *pts[2], a, 6, 2.4, HORN, .5)
    if wide:
        mat = SOUL if dead else FIRE
        g.part(g.poly([(53, 19), (62, 12), (74, 8), (90, 5), (80, 13), (94, 15), (82, 20), (94, 26), (80, 27), (88, 36), (72, 31), (61, 26)], smooth=False), mat, "bevel", bevel=6, bias=-.1)
        g.part(g.poly([(55, 19), (64, 14.6), (80, 17), (66, 23)]), mat, "flat", bias=1.9, line=False, shadow=False)
        skull(g, 78, 18.6, .8, OLDBONE if dead else BONE, SOULEYE if dead else "#ff5c14", 1.4)
    return g.image()


def ruthven(p, dead=False, state=0):
    """Lord Ruthven: a tall count in a cape like closed wings, red inside, ginger hair and a rapier. State
    2: the cape flung open, fangs out. Raised, the gentleman is gone and the bat's left."""
    wide = p == 3
    g = Look(wide, [(CAPE, SHROUD), (LINING, ROT), (VAMP, OLDBONE), (GINGER, ASH), (GOLD, VERD), (CRIMSON, SOUL), (STEEL, VERD), (CLOTH, ROT)] if dead else None)
    t, s = (0, -1, .8, 0)[p], (0, 1.6, -1.6, 0)[p]
    open_ = wide or state == 2
    cx, l = 23, 2 if wide else 0
    g.shadow_on_floor(cx, 45.6, 13, 1.8, 90)
    hx, hy = cx + 1 + l * 1.4, 11.6 + t
    # the cape
    if dead:
        for d in (-1, 1):
            batwing(g, cx + d * 4 + l, 20 + t, d, 19, (11, 14, 7, 16)[p] + 2 * (state == 2), SHROUD, OLDBONE, 4, 16, -.2)
    elif open_:
        for d in (-1, 1):
            g.part(g.poly([(cx + d * 3 + l, 16 + t), (cx + d * 14, 12 + t), (cx + d * 21.6, 6 + t), (cx + d * 20, 18 + t), (cx + d * 21.6, 28 + t), (cx + d * 17, 27 + t), (cx + d * 17, 37 + t), (cx + d * 12, 34 + t), (cx + d * 9, 43 + t), (cx + d * 3, 38 + t)]), LINING, "bevel", bevel=3, bias=-.3)
            for q in ((19, 9, 16, 26), (12, 13, 11, 33)):
                g.crease([(cx + d * q[0], q[1] + t), (cx + d * q[2], q[3] + t)], -1, smooth=False)
            g.part(g.limb([(cx + d * 4 + l, 15.4 + t), (cx + d * 14, 11.6 + t), (cx + d * 21.6, 6 + t)], [3, 3, 1.6]), CAPE, "round", bias=.3)
    else:
        g.part(g.poly([(cx - 6, 14 + t), (cx + 7, 14 + t), (cx + 12, 24 + t), (cx + 15 - s, 41 + t), (cx + 10 - s, 38 + t), (cx + 6 - s, 44 + t), (cx - s, 40 + t), (cx - 7 - s, 45 + t), (cx - 10 - s, 39 + t), (cx - 16 - s, 42 + t), (cx - 12, 24 + t)]), LINING, "bevel", bevel=3, bias=-.6)
    # legs and waistcoat
    for d in (-1, 1):
        x = cx + d * 3 + (s if d < 0 else -s) * .6
        g.part(g.limb([(cx + d * 2.6, 32 + t), (x, 42 + t)], [5.4, 4], smooth=False), CAPE, "round", bias=.3 - .3 * (d < 0))
        g.part(g.poly([(x - 2.4, 40 + t), (x + 2.4, 40 + t), (x + 5.4, 43.6 + t), (x + 5.4, 45 + t), (x - 2.6, 45 + t)]), DARK, "bevel", bevel=1.2, bias=1)
    g.part(g.poly([(cx - 7 + l, 17 + t), (cx + 7 + l, 17 + t), (cx + 6, 26 + t), (cx + 6.6, 34 + t), (cx - 6.6, 34 + t), (cx - 6, 26 + t)]), LINING if not dead else SHROUD, "bevel", bevel=2.6, bias=.1)
    if dead:
        ribs(g, cx + l * .6, 25 + t, 11, 11, 4)
    else:
        g.part(g.poly([(cx - 3 + l, 16 + t), (cx + 4 + l, 16 + t), (cx + 2.4 + l, 23 + t), (cx + .6 + l * .6, 27 + t), (cx - 1 + l, 23 + t)]), WHITE, "bevel", bevel=1.4, bias=.3)     # the cravat
        g.part(g.ell(cx + .6 + l, 19 + t, 1.5), CRIMSON, "round", bias=.9)
        for y in (27, 30):
            g.dots([(cx + .6, y + t), (cx + 1.2, y + t)], "#fff094")
    if not dead and not open_:     # the cape closed about him
        g.part(g.poly([(cx - 8, 15 + t), (cx - 3, 18 + t), (cx - 4, 28 + t), (cx - 3 - s * .5, 41 + t), (cx - 8 - s, 45 + t), (cx - 11 - s, 40 + t), (cx - 16 - s, 43 + t), (cx - 12.6, 25 + t)]), CAPE, "bevel", bevel=3.4, bias=-.1)
        g.part(g.poly([(cx + 8, 15 + t), (cx + 5, 18 + t), (cx + 7, 28 + t), (cx + 6 - s * .5, 40 + t), (cx + 10 - s, 44 + t), (cx + 15 - s, 41 + t), (cx + 12.6, 25 + t)]), CAPE, "bevel", bevel=3.4, bias=.3)
        g.stroke([(cx - 3.4, 18 + t), (cx - 4.4, 28 + t), (cx - 3.6 - s * .5, 40 + t)], "#d42430", smooth=False)
        g.stroke([(cx + 5, 18 + t), (cx + 7, 28 + t), (cx + 6 - s * .5, 39 + t)], "#d42430", smooth=False)
        g.part(g.limb([(cx - 10, 22 + t), (cx - 13, 29 + t), (cx - 7, 32 + t)], [5, 5, 4]), CAPE, "round", bias=.4)
        g.part(g.ell(cx - 5.6, 32 + t, 2.2), VAMP, "round", bias=.4)
        blade(g, cx - 5, 32 + t, 158, 15, 1.9, STEEL, GOLD, guard=2.4)
    # the collar
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 2 + l, 18 + t), (cx + d * 9 + l, 15 + t), (hx + d * 10.6, hy - 4), (hx + d * 5.6, hy + 2)]), CAPE, "bevel", bevel=1.6, bias=.2); g.part(g.poly([(cx + d * 3 + l, 17 + t), (cx + d * 7.6 + l, 14.6 + t), (hx + d * 9, hy - 1.6), (hx + d * 5.6, hy + 3)]), LINING, "flat", bias=.1, line=False, shadow=False)
    # the head
    if dead:
        for d in (-1, 1):
            g.part(g.poly([(hx + d * 4, hy - 4), (hx + d * 10, hy - 11.4), (hx + d * 7.4, hy + 1)]), ROT, "bevel", bevel=1.4, bias=.2)
        skullhead(g, hx, hy, 6.4, open=3.2 if open_ else 0)
        for dx in (0, 3.6):
            spike(g, hx + dx, hy + 4.6, 180, 4.4, 1.7, WHITE, .8)
    else:
        for x, y, a, ln in ((-3, -1, -122, 9), (-3, -3, -92, 10), (-3, -5, -64, 9), (3, -3, 100, 6)):
            P = along(hx + x, hy + y, a); g.part(g.poly([P(0, -3), P(ln * .6, -2), P(ln, 1.4), P(ln * .5, 2.4), P(0, 3)]), GINGER, "bevel", bevel=1.4, bias=-.1)
        g.part(g.poly([(hx - 5.6, hy - 4), (hx, hy - 6), (hx + 5.6, hy - 4), (hx + 5.4, hy + 2), (hx + 1.4, hy + 7.4), (hx - 1.4, hy + 7.4), (hx - 5.4, hy + 2)], smooth=True), VAMP, "round", bias=.5)
        g.part(g.poly([(hx - 6.6, hy - 2), (hx - 5, hy - 7), (hx + 1, hy - 8.4), (hx + 6, hy - 6.4), (hx + 6.6, hy - 2), (hx + 3.4, hy - 4.4), (hx + .4, hy - 2.4), (hx - 3, hy - 4.6)]), GINGER, "bevel", bevel=1.6, bias=.4)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 2.7 + .5, hy - .4, 1.5, 1.1), CRIMSON, "flat", bias=1.4, shadow=False); g.crease([(hx + d * 4.8 + .4, hy - 2.6), (hx + d * 1.4 + .4, hy - 1.4)], -3, smooth=False)
        g.part(g.ell(hx + .6, hy + 4, 2.1, .8 + 1.8 * open_), LINING, "flat", bias=-1.2, shadow=False)
        for dx in (-.6, 1.8):
            g.dots([(hx + dx, hy + 3.4), (hx + dx, hy + 4)], "#ffffff")
    if open_:     # hands at the cape's ends
        for d in (-1, 1):
            if wide and d > 0:
                continue
            P0 = (cx + d * 20, 9 + t)
            g.part(g.limb([(cx + d * 7 + l, 18 + t), (cx + d * 14, 17 + t), P0], [4.6, 4, 3.4]), CAPE, "round", bias=.6); g.part(g.ell(*P0, 2), VAMP, "round", bias=.5)
            for a in (-30, 0, 30):
                spike(g, *P0, a, 3.6, 1.2, VAMP, .6)
    if wide:
        g.part(g.limb([(cx + 8, 19), (39, 21), (46, 19)], [5, 4.6, 4]), CAPE, "round", bias=.5); g.part(g.ell(47, 18.8, 2.4), VAMP, "round", bias=.5)
        for a in (60, 90, 120):
            spike(g, 48, 18.8, a, 4, 1.3, VAMP, .6)
        for x, y, k in ((60, 14, .7), (72, 24, .86), (69, 7, .6), (85, 13, 1), (84, 32, .7), (58, 30, .56)):     # his bats
            m, n = (SOUL, OLDBONE) if dead else (CAPE, LINING)
            for d in (-1, 1):
                g.part(g.poly([(x, y), (x + d * 5 * k, y - 5 * k), (x + d * 10 * k, y - 3 * k), (x + d * 9 * k, y + 3 * k), (x + d * 6 * k, y + .6), (x + d * 4 * k, y + 4 * k)]), n if d < 0 else m, "bevel", bevel=1.2, bias=.2)
            g.part(g.ell(x, y, 2.6 * k, 3.2 * k), m, "round", bias=.6); g.dots([(x - .4, y - .8), (x + 1.4, y - .8)], "#ff4848" if not dead else "#0c1410")
    return g.image()


def party_god(p, dead=False):
    """The Masked Party God: a carved sun with a grin, garlands, a grass skirt and maracas. Raised, he's a
    painted skull with marigolds in his crown: the party goes on."""
    wide = p == 3
    g = Look(wide, [(SUNMASK, OLDBONE), (TAN, OLDBONE), (LEAF, SHROUD), (WOOD, SHROUD), (PINK, SOUL)] if dead else None)
    t, s = (0, -1.6, 1, -1)[p], (0, 2, -2, 0)[p]
    cx, l = 24, 1.6 if wide else 0
    g.shadow_on_floor(cx, 45.6, 15, 2, 110)
    x, y = cx + l, 18 + t     # the face is the man
    n = 11     # the crown: leaves and feathers
    for k in range(n):
        a = -100 + k * 200 / (n - 1) + s
        P = along(x, y, a); ln = 18.4 - abs(k - 5) * .24
        g.part(g.poly([P(8, -2.4), P(ln * .74, -3.4), P(ln, 0), P(ln * .74, 3.4), P(8, 2.4)], smooth=True), (PINK, ORANGE, TEAL, YELLOW)[k % 4] if not dead else (SHROUD, ORANGE, VERD)[k % 3], "bevel", bevel=1.6, bias=.2)
        g.crease([P(9, 0), P(ln - 1.4, 0)], -1, smooth=False)
    # short legs, dancing
    for d in (-1, 1):
        lift = 3 * (p == 1 and d > 0) + 3 * (p == 2 and d < 0) + 3.4 * (wide and d > 0)
        fx = cx + d * 6 + (3 if lift else 0) * d
        g.part(g.limb([(cx + d * 4.6, 34 + t), (fx, 42 - lift)], [5.6, 4.4], smooth=False), TAN, "round", bias=.1 - .3 * (d < 0))
        g.part(g.ell(fx, 40 - lift, 3.2, 1.3), PINK if d > 0 else YELLOW, "round", bias=.3)
        g.part(g.poly([(fx - 2.6, 41 - lift), (fx + 2.6, 41 - lift), (fx + 5.4, 44 - lift), (fx + 5.4, 45.6 - lift), (fx - 2.6, 45.6 - lift)]), TAN, "bevel", bevel=1.2, bias=.2)
    rags(g, [(cx - 8, 30 + t), (cx + 8, 30 + t), (cx + 13 - s, 40 + t), (cx - 13 - s, 40 + t)], LEAF, 3, 7, .1, 1.6)
    for k in range(7):
        g.crease([(cx - 7 + k * 2.3, 32 + t), (cx - 11 + k * 3.6 - s, 39 + t)], (-1, 1)[k % 2], smooth=False)
    # the mask
    g.part(g.ell(x, y, 13, 13.4), SUNMASK, "round", bias=.1)
    if dead:
        g.part(g.poly([(x - 8, y + 8), (x + 8, y + 8), (x + 6, y + 14.6), (x - 6, y + 14.6)]), OLDBONE, "bevel", bevel=2, bias=.1)
        for d in (-1, 1):     # sockets ringed with petals
            for k in range(8):
                P = along(x + d * 5, y - 1.6, k * 45); g.part(g.ell(*P(4.4, 0), 1.7), ORANGE if k % 2 else SOUL, "round", bias=.3, shadow=False)
            g.part(g.ell(x + d * 5, y - 1.6, 3.8), DARK, "flat", bias=-1.4); g.part(g.ell(x + d * 5 + .5, y - 1.4, 1.5), SOUL, "round", bias=1.6, line=False)
        g.part(g.poly([(x, y + 1.6), (x + 2, y + 5), (x, y + 4.2), (x - 2, y + 5)]), DARK, "flat", bias=-1.4, line=False)
        g.stroke([(x - 8, y + 7.4), (x - 3, y + 8.6), (x + 3, y + 8.6), (x + 8, y + 7.4)], "#121820", smooth=False)
        for k in range(-3, 4):
            g.stroke([(x + k * 2.2, y + 6.6), (x + k * 2.2, y + 10)], "#121820", smooth=False)
        star(g, x, y - 8.6, 3.4, SOUL, 0, .6); g.stroke([(x - 9, y + 3), (x - 7.6, y + 5), (x - 9, y + 6)], "#1cbc8c"); g.stroke([(x + 9, y + 3), (x + 7.6, y + 5), (x + 9, y + 6)], "#1cbc8c")
    else:
        g.part(g.ring(x, y, 11.6, 1.6, ry=12), ORANGE, "round", bias=.2)
        for d in (-1, 1):
            g.part(g.poly([(x + d * 2, y - 2), (x + d * 5.6, y - 6), (x + d * 9, y - 2), (x + d * 5.6, y - 1)]), DARK, "flat", bias=-1.4); g.part(g.ell(x + d * 5.4 + .5, y - 3, 1.5), YELLOW, "round", bias=1.4, line=False)
            g.part(g.limb([(x + d * 1.6, y - 5.4), (x + d * 5.6, y - 8.6), (x + d * 10, y - 5.6)], [1.8, 2.2, 1.2]), VIOLET, "round", bias=.4)
            g.part(g.ell(x + d * 8.6, y + 3, 2, 1.8), CORAL, "round", bias=.4)
        g.part(g.poly([(x - 1.8, y - 3), (x + 1.8, y - 3), (x + 2.8, y + 2.6), (x - 2.8, y + 2.6)]), SUNMASK, "bevel", bevel=1.2, bias=1)
        q = 1.4 * wide
        g.part(g.poly([(x - 8.4, y + 3.8), (x + 8.4, y + 3.8), (x + 6, y + 9 + q), (x, y + 10.6 + q), (x - 6, y + 9 + q)], smooth=True), CRIMSON, "flat", bias=-1.2)
        for k in range(5):
            g.part(g.poly([(x - 7 + k * 2.8, y + 4), (x - 4.6 + k * 2.8, y + 4), (x - 4.6 + k * 2.8, y + 6.4), (x - 7 + k * 2.8, y + 6.4)]), WHITE, "flat", bias=1, line=False, shadow=False)
        g.part(g.ell(x, y + 9.4 + q, 3.4, 1.6), PINK, "round", bias=.1, line=False)
    for k in range(9):     # the garland
        a = 100 - k * 25
        u = math.radians(a)
        g.part(g.ell(x - math.cos(u) * 11.6 if False else x + (k - 4) * 2.9, y + 14.2 - abs(k - 4) ** 1.6 * .5, 2), (PINK, YELLOW, WHITE)[k % 3] if not dead else (ORANGE, YELLOW)[k % 2], "round", bias=.4)
    # maracas
    def maraca(hx, hy, a, arm):
        g.part(g.limb(arm + [(hx, hy)], [4.6, 4, 3.6]), TAN, "round", bias=.2)
        P = along(hx, hy, a)
        g.part(g.limb([P(-2, 0), P(6, 0)], 2, smooth=False), WOOD, "round")
        g.part(g.ell(*P(9.4, 0), 4.6, 4.4), (RED if hx > cx else BLUE) if not dead else (VERD if hx > cx else SHROUD), "round", bias=.3)
        for u, v in ((8, -2.4), (11, 0), (8, 2.4)):
            g.part(g.ell(*P(u, v), 1), YELLOW, "round", bias=.6, line=False)
        g.part(g.ell(hx, hy, 2.4), TAN, "round", bias=.4)
    if wide:
        maraca(4, 24, -30, [(cx - 10, 28), (8, 28)])
        maraca(46, 22, 70, [(cx + 11, 28), (40, 27)])
        cols = (PINK, SKY, LEAF, YELLOW, VIOLET) if not dead else (SOUL, ORANGE, OLDBONE, SOUL, VERD)
        for k in range(17):     # confetti, streamers
            a = 62 + (k * 37) % 58; r = 14 + (k * 17) % 32
            Q = along(50, 21, a)(r, 0); P = along(*Q, k * 50)
            g.part(g.poly([P(-2.4, -1.4), P(2.4, -1.4), P(2.4, 1.4), P(-2.4, 1.4)]), cols[k % 5], "flat", bias=.8)
        for k, y1 in enumerate((8, 34)):
            pts = [(54 + i * 6, 20 + (y1 - 20) * i / 6 + math.sin(i * 1.9 + k) * 2.6) for i in range(7)]
            g.part(g.limb(pts, 2.4), cols[k], "round", bias=.4)
        star(g, 88, 21, 6, YELLOW if not dead else SOUL, 0, .8, n=5, inner=.5)
    else:
        maraca(6, 31 + t - s, -24 + s * 4, [(cx - 11, 26 + t), (8, 30 + t)])
        maraca(42, 27 + t + s, 14 + s * 4, [(cx + 11, 26 + t), (40, 30 + t)])
    return g.image()


def davy(p, dead=False, state=0):
    """Davy Jones: the sea in a captain's coat, a kraken for a beard, a crab's claw, a heart in a lantern.
    State 3: only the face, gone to ghost. Raised, the sea has let go of the bones."""
    wide = p == 3
    ghost = state == 3
    swap = [(COAT, SHROUD), (SEADARK, SHROUD), (OCTO, ROT), (CORAL, OLDBONE), (GOLD, VERD), (STEEL, VERD), (LINING, ROT)] if dead else []
    if ghost:
        swap = [(SEADARK, SHROUD if dead else CAPE), (OCTO, SOUL if dead else SPECTRE), (GOLD, VERD), (CORAL, SPECTRE), (LINING, SHROUD if dead else CAPE)]
    g = Look(wide, swap)
    t, s = (0, 1, 0, 0)[p], (0, 1.6, -1.6, 2)[p]
    cx, l = 22, 2 if wide else 0
    hx, hy = cx + 1.6 + l * 1.3, 14 + t
    if ghost:
        rags(g, [(13, 20 + t), (33, 20 + t), (37 - s, 38 + t), (8 - s, 40 + t)], SEADARK, 7, 5, .1)
        soulfire(g, 22 - s, 43 + t, 9, 16, p, 4) if dead else flame(g, 22 - s, 43 + t, 9, 16, p, SPECTRE, 4)
    else:
        g.shadow_on_floor(cx, 45.6, 15, 2, 110)
        rags(g, [(12 + l, 21 + t), (32 + l, 21 + t), (37 - s * .5, 43), (6 - s * .5, 43.6)], SEADARK, 3.6, 5, -.6)
        for d in (-1, 1):
            x = cx + d * 5 + (s if d < 0 else -s) * .7
            g.part(g.limb([(cx + d * 4, 33), (x, 41)], [6.6, 6], smooth=False), OLDBONE if dead else SEADARK, "round", bias=-.2)
            g.part(g.poly([(x - 3.6, 37.6), (x + 3.6, 37.6), (x + 3, 41.4), (x + 6.4, 43.6), (x + 6.4, 45.8), (x - 3.4, 45.8)]), LEATHER if not dead else SHROUD, "bevel", bevel=1.5, bias=.1 - .3 * (d < 0))
            for q in (0, 3):
                g.part(g.ell(x - 1.4 + q, 43 - q * .3, 1), BONE, "round", bias=.3)     # barnacles
        g.part(g.poly([(cx - 9 + l, 18 + t), (cx + 9 + l, 18 + t), (cx + 8, 28 + t), (cx + 7, 35), (cx - 7, 35), (cx - 8, 28 + t)]), LINING, "bevel", bevel=2.6, bias=-.2)
        if dead:
            ribs(g, cx + 1 + l * .6, 29 + t, 12, 9, 3)
        for d in (-1, 1):
            g.part(g.poly([(cx + d * 4 + l, 17 + t), (cx + d * 12 + l, 18 + t), (cx + d * 13, 28 + t), (cx + d * 13 - s * .3, 41), (cx + d * 7 - s * .3, 39), (cx + d * 7, 28 + t)]), SEADARK, "bevel", bevel=2.8, bias=.3 - .4 * (d < 0))
            g.stroke([(cx + d * 5 + l, 18 + t), (cx + d * 7.6, 28 + t), (cx + d * 7.6 - s * .3, 38)], "#f0bc44" if not dead else "#98d0bc", smooth=False)
            g.part(g.ell(cx + d * 11 + l, 19 + t, 4.4, 2.8), CORAL, "round", bias=.1)
            for q in (-2, 1):
                spike(g, cx + d * 11 + l + q, 17.6 + t, d * 16 + q * 8, 5 + q, 2, CORAL, .4)
        # the heart, in a lantern on his belt
        g.part(g.poly([(13, 33), (31, 33), (31, 36), (13, 36)]), LEATHER if not dead else SHROUD, "bevel", bevel=1)
        g.part(g.poly([(12, 35), (18, 35), (17.4, 42), (12.6, 42)]), GOLD, "bevel", bevel=1.2, bias=-.2)
        g.part(g.ell(15, 38.6, 1.9, 2.3), CRIMSON if not dead else SOUL, "round", bias=1.2, line=False)
        # the claw
        if wide:
            pts = [(cx - 10 + l, 21), (6, 23), (4, 17)]
        else:
            pts = [(cx - 10, 21 + t), (7, 26 + t), (6, 32 + t + s * .4)]
        g.part(g.limb(pts, [6.4, 6, 5]), SEADARK, "round", bias=-.1)
        a = 185 if not wide else -10
        P = along(pts[2][0], pts[2][1], a)
        o = 1.4 + 1.6 * wide
        g.part(g.poly([P(-1, -3), P(4, -5.4), P(9, -4.6 - o), P(13.4, -o), P(8, -o * .8), P(4, 0)], smooth=True), CORAL, "round", bias=.3)
        g.part(g.poly([P(-1, 3), P(4, 4.8), P(9, 4 + o * .4), P(12, o * .6), P(7, .8), P(3, 0)], smooth=True), CORAL, "round", bias=0)
    # the head, all tentacles
    if dead and not ghost:
        skullhead(g, hx, hy - 1, 6.6, open=2 if wide else 0)
    else:
        g.part(g.poly([(hx - 7.4, hy - 6), (hx + 7, hy - 6), (hx + 8, hy + 1), (hx + 5, hy + 5), (hx - 5, hy + 5), (hx - 8, hy + 1)], smooth=True), OCTO, "round", bias=.4)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 3.4 + .8, hy - 1.2, 1.9, 1.6), YELLOW if not ghost else CRIMSON, "round", bias=.7); g.dots([(hx + d * 3.4 + 1.2, hy - 1.6), (hx + d * 3.4 + 1.2, hy - .8)], "#0c1410")
            g.crease([(hx + d * 5.6 + .8, hy - 4), (hx + d * 1.6 + .8, hy - 2.8)], -3, smooth=False)
    for k, (dx, ln, w) in enumerate(((-6.6, 13, 3.4), (6.8, 13, 3.4), (-4.2, 17, 3.8), (4.6, 17, 3.8), (-1.6, 19, 3.8), (1.8, 16, 3.6))):
        q = math.sin(p * 2.1 + k * 1.6) * 2.4
        x0 = hx + dx * .8
        pts = [(x0, hy + 3), (x0 + dx * .24 + q * .6, hy + 3 + ln * .45), (x0 + dx * .3 - q * .5, hy + 3 + ln * .8), (x0 + dx * .3 + (3 if dx > 0 else -3), hy + 3 + ln * .9)]
        g.part(g.limb(pts, [w, w * .9, w * .6, .9]), OCTO, "round", bias=(-.2, .1, .1, .3, .4, .5)[k])
        for u in (.4, .7):
            i = int(u * 2); a0, b0 = pts[i], pts[i + 1]
            g.px((a0[0] + b0[0]) / 2, (a0[1] + b0[1]) / 2, "#ffe0c8" if not dead else "#c0ffe4")
    # the hat: a wreck of one
    g.part(g.poly([(hx - 6.4, hy - 5), (hx - 6, hy - 11), (hx + 1, hy - 13), (hx + 6.6, hy - 10.4), (hx + 7, hy - 5)], smooth=True), SEADARK, "round", bias=0)
    g.part(g.poly([(hx - 14, hy - 8), (hx - 8, hy - 10), (hx, hy - 7.6), (hx + 9, hy - 9.6), (hx + 13.6, hy - 6), (hx + 8, hy - 3.6), (hx + 1, hy - 2.8), (hx - 8, hy - 4)]), SEADARK, "bevel", bevel=2.2, bias=.6)
    g.stroke([(hx - 14, hy - 8), (hx - 8, hy - 10), (hx, hy - 7.6), (hx + 9, hy - 9.6), (hx + 13.6, hy - 6)], "#f0bc44" if not (dead or ghost) else "#98d0bc", smooth=False)
    for x0, y0 in ((-10, -7), (9, -6.6)):
        g.part(g.ell(hx + x0, hy + y0, 1.5, 1.2), BONE, "round", bias=.3)
    star(g, hx, hy - 6.4, 2.8, CORAL if not dead else SOUL, 0, .5, n=5, inner=.5)
    if dead:
        soulfire(g, hx + 1, hy - 11, 5, 8, p, 3)
    if ghost:
        return g.image()
    # the sword arm
    if wide:
        g.part(g.limb([(cx + 10 + l, 21), (39, 22), (46, 18)], [6.4, 6, 5]), SEADARK, "round", bias=.4); g.part(g.ell(47, 17.6, 2.6), OCTO, "round", bias=.4)
        blade(g, 47, 17.6, 74, 22, 6, STEEL, GOLD, curve=3, guard=4.4)
        mat = SOUL if dead else MERTAIL
        g.part(g.poly([(60, 4), (74, 3), (88, 12), (92, 24), (86, 38), (78, 44), (84, 32), (84, 22), (76, 12)], smooth=True), mat, "bevel", bevel=3.4, bias=.2)     # the wave it cuts
        for u, v in ((76, 5.6), (85.6, 12), (89, 22), (86, 33)):
            g.part(g.ell(u, v, 2, 1.7), mat, "round", bias=1.6, line=False)
        g.stroke([(64, 5), (76, 9), (85, 19), (85.6, 32), (81, 40)], "#ffffff", 220)
    else:
        g.part(g.limb([(cx + 10, 21 + t), (38, 26 + t), (37, 32 + t)], [6.4, 6, 5]), SEADARK, "round", bias=.4)
        blade(g, 37, 33 + t - s * .4, 14, 21, 6, STEEL, GOLD, curve=2.6, guard=4)
        g.part(g.ell(37, 33 + t - s * .4, 2.6), OCTO, "round", bias=.4)
    return g.image()


def thessal(p, dead=False):
    """The Mermaid Goddess: a crown of coral, hair like the kelp in a current, the storm in her trident.
    Raised, a siren of fishbones."""
    wide = p == 3
    g = Look(wide, [(MERTAIL, ROT), (MERSKIN, OLDBONE), (AUBURN, SHROUD), (GOLD, VERD), (CORAL, OLDBONE), (PINK, ROT), (YELLOW, SOUL)] if dead else None)
    t, s = (0, -1, .8, 0)[p], (0, 2, -2, 0)[p]
    cx, l = 21, 3 if wide else 0
    g.shadow_on_floor(23, 45.6, 17, 2, 100)
    hx, hy = cx + 1.6 + l * 1.4, 13 + t
    # hair behind
    for k, (dx, ln, w) in enumerate(((-4, 26, 7), (-7, 21, 6), (-2, 31, 6), (4, 14, 4))):
        q = math.sin(p * 2.1 + k * 1.4) * 2
        g.part(g.limb([(hx + dx * .7, hy - 3), (hx + dx * 1.7 - 2, hy + ln * .35), (hx + dx * 1.5 - 4 + q, hy + ln * .7), (hx + dx * 1.9 - 5 - q, hy + ln)], [w, w, w * .7, 1]), AUBURN, "round", bias=-.5 + k * .2)
    # the tail: down, along and up
    tail = [(cx + l * .5, 30 + t), (cx - 2, 37), (cx + 5, 42), (cx + 14, 41), (cx + 20, 35 + s * .5), (cx + 20, 28 + s)]
    if dead:
        g.part(g.limb(tail, [4, 3.6, 3, 2.6, 2, 1.4]), OLDBONE, "round", bias=.1)
        for k in range(1, 10):
            u = k / 10 * 5; i = min(4, int(u)); f = u - i
            x, y = tail[i][0] + (tail[i + 1][0] - tail[i][0]) * f, tail[i][1] + (tail[i + 1][1] - tail[i][1]) * f
            a = math.degrees(math.atan2(tail[i + 1][1] - tail[i][1], tail[i + 1][0] - tail[i][0])) + 90
            r = 7.4 - k * .44
            for d in (-1, 1):
                P = along(x, y, a + d * 62); g.part(g.limb([P(0, 0), P(r, d * .6)], [1.7, .8]), OLDBONE, "round", bias=.3)
    else:
        g.part(g.limb(tail, [12, 12, 10, 7.6, 5, 3]), MERTAIL, "round", bias=.1)
        for k, (x, y) in enumerate(((cx - 3, 33), (cx + 1, 34), (cx - 2, 37), (cx + 3, 38), (cx + 1, 41), (cx + 6, 41), (cx + 9, 43), (cx + 12, 40), (cx + 16, 40))):
            g.stroke([(x - 1.6, y - .4), (x, y + .8), (x + 1.6, y - .4)], ("#74e4b4", "#e4fff0")[k % 3 == 0])
        g.part(g.poly([(cx + 8, 37.4), (cx + 13, 32), (cx + 17, 35)]), CORAL, "bevel", bevel=1.2)
    x, y = tail[-1]
    for d in (-1, 1):
        g.part(g.poly([(x, y + 2), (x + d * 3, y - 3), (x + d * 9, y - 7), (x + d * 7.4, y + 1), (x + d * 2.4, y + 3)], smooth=True), MERTAIL if not dead else SHROUD, "bevel", bevel=1.6, bias=.5)
        g.crease([(x, y + 1), (x + d * 7, y - 4)], -1, smooth=False)
    # the body
    if dead:
        ribs(g, cx + l, 25 + t, 11, 10, 4)
    else:
        g.part(g.poly([(cx - 6 + l, 19 + t), (cx + 6 + l, 19 + t), (cx + 5 + l * .7, 25 + t), (cx + 6 + l * .4, 31 + t), (cx - 6 + l * .4, 31 + t), (cx - 5 + l * .7, 25 + t)], smooth=True), MERSKIN, "round", bias=.3)
        for d in (-1, 1):
            g.part(g.ell(cx + d * 2.9 + l + .3, 23.4 + t, 3, 2.7), PINK, "round", bias=.2)
            for a in (-30, 0, 30):
                P = along(cx + d * 2.9 + l + .3, 25.6 + t, a); g.crease([P(0, 0), P(4, 0)], -1, smooth=False)
    g.part(g.poly([(cx - 6.6 + l * .4, 29.4 + t), (cx + l * .4, 32 + t), (cx + 6.6 + l * .4, 29.4 + t), (cx + 6 + l * .4, 32.4 + t), (cx + l * .4, 35 + t), (cx - 6 + l * .4, 32.4 + t)]), GOLD, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(cx + l * .4, 32.6 + t, 1.8), SKY if not dead else SOUL, "round", bias=.7)
    # the head
    if dead:
        skullhead(g, hx, hy, 6, open=2.6 if wide else 0)
    else:
        g.part(g.limb([(cx + l, 20 + t), (hx - .6, hy + 4)], 3.4, smooth=False), MERSKIN, "round", bias=-.1)
        g.part(g.ell(hx, hy, 5.8, 6.4), MERSKIN, "round", bias=.7)
        for d in (-1, 1):
            g.part(g.ell(hx + d * 2.5 + 1, hy + .4, 1.4, 1.5), TEAL, "flat", bias=-.6, shadow=False); g.px(hx + d * 2.5 + 1.2, hy, "#ffffff"); g.crease([(hx + d * 4 + 1, hy - 2), (hx + d * 1.4 + 1, hy - 1.8)], -2, smooth=False)
        if wide:
            g.part(g.ell(hx + 1.4, hy + 3.8, 1.5, 1.7), CRIMSON, "flat", bias=-1, shadow=False)
        else:
            g.stroke([(hx + .4, hy + 3.8), (hx + 2.4, hy + 3.8)], "#c4502c", smooth=False)
        g.part(g.poly([(hx - 6.6, hy + 3), (hx - 6.8, hy - 3), (hx - 3, hy - 7), (hx + 3, hy - 7.2), (hx + 6.4, hy - 3.4), (hx + 6.4, hy), (hx + 3, hy - 3.6), (hx - 1.6, hy - 3), (hx - 4, hy + 1)]), AUBURN, "bevel", bevel=2, bias=.3)
    # crown of coral
    for k, (dx, a, ln) in enumerate(((-5, -34, 8), (-2, -12, 10), (1.6, 6, 11), (4.8, 28, 8))):
        spike(g, hx + dx, hy - 5, a, ln, 2.4, CORAL, .3); P = along(hx + dx, hy - 5, a)
        spike(g, *P(ln * .45, 0), a + 40, ln * .4, 1.6, CORAL, .4)
    g.part(g.limb([(hx - 6, hy - 4), (hx, hy - 6.6), (hx + 6.4, hy - 4)], 2.2), GOLD, "round", bias=.4)
    g.part(g.ell(hx + .4, hy - 6.4, 1.6), SKY if not dead else SOUL, "round", bias=.9)
    # the arms and the trident
    def trident(P, ln, back):
        g.part(g.limb([P(-back, 0), P(ln, 0)], 1.9, smooth=False), GOLD, "round", bias=.1)
        g.part(g.limb([P(ln + 4, -5), P(ln - .6, -4), P(ln, 0), P(ln - .6, 4), P(ln + 4, 5)], 2, smooth=False), GOLD, "round", bias=.3)
        for v, q in ((-5, 7), (0, 9.4), (5, 7)):
            g.part(g.poly([P(ln + 1, v - 1.5), P(ln + q - 2, v - 2), P(ln + q + 1.6, v), P(ln + q - 2, v + 2), P(ln + 1, v + 1.5)]), YELLOW if v == 0 else GOLD, "bevel", bevel=.9, bias=.7)
    g.part(g.limb([(cx - 6 + l, 21 + t), (cx - 11, 26 + t), (cx - 9, 31 + t - s * .4)], [4, 3.6, 3]), MERSKIN, "round", bias=-.1)
    g.part(g.ell(cx - 11, 26.6 + t, 2.4, 1.6), GOLD, "round", bias=.3)
    if wide:
        trident(along(50, 19, 92), 22, 14)
        g.part(g.limb([(cx + 6 + l, 21), (37, 22), (46, 19)], [4.2, 3.8, 3.2]), MERSKIN, "round", bias=.3); g.part(g.ell(47, 19, 2.3), MERSKIN, "round", bias=.5)
        c = ("#d8fff0", "#5cf0b8", "#1cbc8c") if dead else ("#ffffff", "#fcd040", "#d8a01c")
        for k, (y1, x1) in enumerate(((5, 92), (20, 95), (36, 91))):
            g.raw.bolt(80 * 5 / 3, (14 + k * 5) * 5 / 3, x1 * 5 / 3, y1 * 5 / 3, 7 + k, c[0], c[1], c[2], 3.4, .4, 5)
    else:
        trident(along(38, 24 + t, 6), 11, 19)
        g.part(g.limb([(cx + 6, 21 + t), (34, 25 + t), (38, 24 + t + s * .3)], [4.2, 3.8, 3.2]), MERSKIN, "round", bias=.3); g.part(g.ell(38, 24 + t + s * .3, 2.3), MERSKIN, "round", bias=.5)
        g.part(g.ell(32.6, 24.6 + t, 2.2, 1.7), GOLD, "round", bias=.3)
    return g.image()


def wraps(g, pts, w, step=3.0):
    """A mummy's bandages across a limb: dark seams."""
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        ln = math.hypot(x1 - x0, y1 - y0); n = int(ln / step)
        nx, ny = -(y1 - y0) / (ln or 1), (x1 - x0) / (ln or 1)
        for i in range(n):
            u = (i + .5) / n; x, y = x0 + (x1 - x0) * u, y0 + (y1 - y0) * u
            g.crease([(x - nx * w / 2, y - ny * w / 2 - .5), (x + nx * w / 2, y + ny * w / 2 + .5)], -2, smooth=False)


def tomb_defender(p, dead=False):
    """Bes, the Defender: the lion-maned dwarf who never shows his side, plumes on his head, a shield like
    a door. Raised, he's what the bandages hold together."""
    wide = p == 3
    g = Look(wide, [(LIONS, ROT), (TAN, MUMMY), (GOLD, VERD), (RED, SHROUD), (LINEN, MUMMY), (SAND, ASH), (TEAL, SOUL), (STEEL, VERD)] if dead else None)
    t, s = (0, 1, 0, 0)[p], (0, 1.6, -1.6, 0)[p]
    cx, l = 23, 2 if wide else 0
    g.shadow_on_floor(cx, 45.6, 17, 2.2, 110)
    hx, hy = cx + l, 18 + t
    # the plumes
    for k in range(5):
        a = -34 + k * 17
        P = along(hx, hy - 6, a + s * .6)
        g.part(g.poly([P(2, -1.8), P(9, -2.6), P(12.4, -.4), P(9, 2.6), P(2, 1.8)], smooth=True), (TEAL, RED, WHITE if not dead else MUMMY, RED, TEAL)[k], "bevel", bevel=1.3, bias=.2)
        g.crease([P(3, 0), P(11, 0)], -1, smooth=False)
    # tail, bandy legs
    g.part(g.limb([(cx - 7, 36), (5, 38), (3, 32 + s), (5, 28 + s)], [3, 2.6, 2.4, 2]), LIONS, "round", bias=-.3); g.part(g.ell(5, 27 + s, 2.8, 3.2), LIONS, "round", bias=.2)
    for d in (-1, 1):
        x = cx + d * 9 + (s if d < 0 else -s) * .5
        pts = [(cx + d * 5, 34 + t * .5), (x, 38), (x - d * 1.6, 43)]
        g.part(g.limb(pts, [9, 8, 6]), TAN, "round", bias=.2 - .3 * (d < 0))
        if dead:
            wraps(g, pts, 8)
        g.part(g.poly([(x - 5.4, 42), (x + 4.4, 42), (x + 6, 45.8), (x - 7, 45.8)], smooth=True), TAN, "round", bias=.3)
        for q in (-3, 0, 3):
            g.crease([(x + q, 44), (x + q, 45.6)], -2, smooth=False)
    # the belly
    g.part(g.poly([(cx - 11 + l, 24 + t), (cx + 11 + l, 24 + t), (cx + 13, 32 + t), (cx + 8, 38), (cx - 8, 38), (cx - 13, 32 + t)], smooth=True), TAN, "round", bias=.2)
    if dead:
        wraps(g, [(cx, 25 + t), (cx, 38)], 24, 2.8); crack(g, [(cx - 6, 28 + t), (cx - 3, 31 + t), (cx - 5, 35 + t)])
    else:
        g.crease([(cx - 5, 33 + t), (cx, 35 + t), (cx + 5, 33 + t)], -1); g.dots([(cx, 33 + t), (cx, 33.6 + t)], "#6c3a20")
    g.part(g.poly([(cx - 9, 36), (cx + 9, 36), (cx + 5, 39), (cx + 3.4, 44), (cx - 3.4, 44), (cx - 5, 39)]), LINEN, "bevel", bevel=1.4, bias=.1); g.part(g.poly([(cx - 9.6, 35), (cx + 9.6, 35), (cx + 9, 37.6), (cx - 9, 37.6)]), GOLD, "bevel", bevel=1, bias=.2)
    # the mane
    for k in range(15):
        a = k * 24 + 12
        P = along(hx, hy, a)
        if 72 < a < 288 or True:
            g.part(g.poly([P(5, -3), P(10.6, -2.6), P(13.6 + (k % 2) * 1.4, math.sin(p * 2 + k) * 1.2), P(10.6, 2.6), P(5, 3)], smooth=True), LIONS, "round", bias=-.2 + .4 * (k % 2))
    # the face
    g.part(g.ell(hx, hy, 9, 8.8), TAN if not dead else MUMMY, "round", bias=.4)
    if dead:
        wraps(g, [(hx, hy - 8), (hx, hy + 8)], 17, 2.6)
    for d in (-1, 1):
        g.part(g.ell(hx + d * 9.6, hy - 5, 2.6), LIONS, "round", bias=.3)
        g.part(g.ell(hx + d * 3.8, hy - 1.8, 2.4, 2), WHITE if not dead else DARK, "round", bias=.6 if not dead else -1.4)
        g.dots([(hx + d * 3.8, hy - 1.8), (hx + d * 3.8 + .6, hy - 1.8), (hx + d * 3.8, hy - 1.2), (hx + d * 3.8 + .6, hy - 1.2)], "#181008" if not dead else SOULEYE)
        g.part(g.limb([(hx + d * 1, hy - 3.6), (hx + d * 6.6, hy - 5.6)], [2, 2.4], smooth=False), LIONS, "round", bias=.1)
        g.part(g.ell(hx + d * 4.6, hy + 2.6, 3, 2.2), TAN if not dead else MUMMY, "round", bias=.7)
    g.part(g.poly([(hx - 2, hy - 1), (hx + 2, hy - 1), (hx + 3.4, hy + 2), (hx - 3.4, hy + 2)]), TAN if not dead else MUMMY, "bevel", bevel=1.2, bias=.9)
    mouth(g, hx, hy + 5, 9, 3.4 + 2.4 * wide, 4, BONE, CRIMSON if not dead else SOUL)
    if not dead:
        g.part(g.poly([(hx - 2, hy + 5), (hx + 2, hy + 5), (hx + 1.6, hy + 9), (hx, hy + 10.4), (hx - 1.6, hy + 9)], smooth=True), FLESH, "round", bias=.2)     # the tongue, always out
    g.part(g.poly([(hx - 6, hy - 9.6), (hx + 6, hy - 9.6), (hx + 6.6, hy - 6.6), (hx - 6.6, hy - 6.6)]), GOLD, "bevel", bevel=1.1, bias=.3); g.part(g.ell(hx, hy - 8, 1.4), TEAL, "round", bias=.7)
    # the knife and the shield
    def shield(x, y, k=1.0):
        g.part(g.poly([(x - 7 * k, y - 7 * k), (x, y - 11 * k), (x + 7 * k, y - 7 * k), (x + 7.4 * k, y + 9 * k), (x - 7.4 * k, y + 9 * k)], smooth=False), SAND, "bevel", bevel=2, bias=.3)
        g.part(g.poly([(x - 5 * k, y - 5.6 * k), (x, y - 8.4 * k), (x + 5 * k, y - 5.6 * k), (x + 5.2 * k, y + 6.8 * k), (x - 5.2 * k, y + 6.8 * k)]), GOLD, "bevel", bevel=1, bias=-.2)
        g.part(g.poly([(x - 4.4 * k, y), (x, y - 3 * k), (x + 4.4 * k, y), (x, y + 2.6 * k)]), WHITE if not dead else DARK, "flat", bias=.8 if not dead else -1); g.part(g.ell(x, y - .2, 1.9 * k), TEAL, "round", bias=.8)
        g.stroke([(x - 3.6 * k, y - 3 * k), (x, y - 5.4 * k), (x + 4 * k, y - 3 * k)], "#2a1406" if not dead else "#05070b"); g.stroke([(x + .6, y + 3 * k), (x + 2 * k, y + 6 * k), (x + 4 * k, y + 5 * k)], "#2a1406" if not dead else "#05070b")
    pts = [(cx - 11 + l, 26 + t), (6, 30 + t), (6, 34 + t + s * .4)]
    g.part(g.limb(pts, [7, 6, 5]), TAN, "round", bias=-.1)
    blade(g, 5.4, 35 + t + s * .4, -28 if not wide else -50, 12, 5, STEEL, GOLD, guard=2.6)
    g.part(g.ell(5.8, 35 + t + s * .4, 2.8), TAN, "round", bias=.2)
    if wide:
        g.part(g.limb([(cx + 11 + l, 26), (41, 27), (48, 24)], [7, 6.6, 5.4]), TAN, "round", bias=.3); g.part(g.ell(49, 24, 3), TAN, "round", bias=.4)
        for k, x in enumerate((58, 66)):
            g.part(g.ring(x, 23, 13, 2, a0=300, a1=420), GOLD if not dead else SOUL, "round", bias=.2 + .4 * k)
        shield(82, 24, 1.2)
        for y in (12, 24, 36):
            g.stroke([(56, y), (71 - abs(y - 24) * .1, y)], "#ffe898" if not dead else "#c0ffe4", smooth=False)
    else:
        g.part(g.limb([(cx + 11, 26 + t), (38, 30 + t)], [7, 6], smooth=False), TAN, "round", bias=.3)
        shield(38.6, 31 + t - s * .4, .98)
    return g.image()


def tomb_support(p, dead=False):
    """Nut, the Support: the night sky with arms, her wings the milky way, a jar of stars on her head.
    Raised, the stars have gone out but for the wrong ones."""
    wide = p == 3
    g = Look(wide, [(STAR, SHROUD), (LINEN, MUMMY), (GOLD, VERD), (SKY, SOUL), (VIOLET, ASH), (TEAL, SOUL)] if dead else None)
    t, s = (0, -1, .8, 0)[p], (0, 1.4, -1.4, 0)[p]
    cx, l = 23, 1.8 if wide else 0
    g.shadow_on_floor(cx, 45.6, 12, 1.8, 90)
    up = (0, 2.4, -1.6, 4)[p]
    stars = "#ffffff" if not dead else SOULLIGHT
    # wings: three rows of feathers from outstretched arms
    for d in (-1, 1):
        sx, sy = cx + d * 6 + l, 20 + t
        wx, wy = cx + d * 19, 15 + t - up
        for row, (m, b, ln) in enumerate(((STAR, -.3, 19), (VIOLET, .1, 14), (SKY, 0, 9))):
            for k in range(7):
                u = (k + .6) / 7
                x, y = sx + (wx - sx) * u, sy + (wy - sy) * u
                P = along(x, y, 180 - d * (8 + u * 44))
                q = ln * (.8 + .34 * u)
                g.part(g.poly([P(0, -2), P(q * .8, -2), P(q, 0), P(q * .8, 2), P(0, 2)], smooth=True), m if not dead or row else OLDBONE, "bevel", bevel=1.2, bias=b)
                if row == 0:
                    g.px(*P(q * .7, 0), stars)
        g.part(g.limb([(sx, sy), ((sx + wx) / 2, (sy + wy) / 2 - 1), (wx, wy)], [4.4, 3.8, 2.8]), STAR if not dead else OLDBONE, "round", bias=.5)
        g.part(g.ell(sx + (wx - sx) * .55, sy + (wy - sy) * .55 - .6, 2.4, 2), GOLD, "round", bias=.3)
        g.part(g.ell(wx, wy, 2.3), STAR if not dead else OLDBONE, "round", bias=.7)
        star(g, wx + d * 1, wy - 5, 3.4, SKY, p * 20, .9)
    # the dress
    g.part(g.poly([(cx - 5.6 + l * .6, 27 + t), (cx + 5.6 + l * .6, 27 + t), (cx + 7 - s * .4, 36 + t), (cx + 6.4 - s, 44 + t), (cx - 6.4 - s, 44 + t), (cx - 7 - s * .4, 36 + t)]), LINEN, "bevel", bevel=3, bias=.2)
    if dead:
        wraps(g, [(cx, 28 + t), (cx - s, 44 + t)], 14, 2.7); crack(g, [(cx + 3, 31 + t), (cx, 34 + t), (cx + 2, 38 + t)])
    else:
        for q in (-3.4, 0, 3.4):
            g.crease([(cx + q * .7 + l * .5, 30 + t), (cx + q - s, 43 + t)], -1)
        g.part(g.poly([(cx - 2.4, 29 + t), (cx + 2.4, 29 + t), (cx + 2 - s, 41 + t), (cx - 2 - s, 41 + t)]), STAR, "bevel", bevel=1.1, bias=.2)
        for y in (32, 35.4, 38.6):
            g.part(g.ell(cx - s * .6 * (y - 30) / 10, y + t, 1), GOLD, "round", bias=.6)
    for d in (-1, 1):
        g.part(g.poly([(cx + d * 3 - s - 2, 43 + t), (cx + d * 3 - s + 2, 43 + t), (cx + d * 3 - s + 3.6, 45.6), (cx + d * 3 - s - 2, 45.6)]), STAR, "bevel", bevel=1, bias=.4)
    g.part(g.poly([(cx - 7 + l, 18 + t), (cx + 7 + l, 18 + t), (cx + 5 + l * .7, 24 + t), (cx + 5.6 + l * .5, 29 + t), (cx - 5.6 + l * .5, 29 + t), (cx - 5 + l * .7, 24 + t)], smooth=True), STAR, "round", bias=.4)
    for x, y in ((-3, 23), (2, 26), (3.4, 22.6), (-2, 27.4)):
        g.px(cx + x + l * .7, y + t, stars)
    g.part(g.poly([(cx - 7.4 + l, 17.4 + t), (cx + 7.4 + l, 17.4 + t), (cx + 4 + l, 22 + t), (cx + l, 23.4 + t), (cx - 4 + l, 22 + t)]), GOLD, "bevel", bevel=1.4, bias=.2)     # a broad collar
    for q, y in ((-4, 19), (0, 20.6), (4, 19)):
        g.part(g.ell(cx + q + l, y + t, 1.2), (TEAL, CRIMSON if not dead else SOUL, TEAL)[int(q / 4) + 1], "round", bias=.6)
    # the head
    hx, hy = cx + .6 + l * 1.4, 11.6 + t
    g.part(g.poly([(hx - 7, hy - 4), (hx + 7, hy - 4), (hx + 8, hy + 8), (hx + 4, hy + 8.6), (hx - 4, hy + 8.6), (hx - 8, hy + 8)]), NIGHTSKY if not dead else SHROUD, "bevel", bevel=2, bias=.1)     # the wig
    for d in (-1, 1):
        for y in (0, 3, 6):
            g.part(g.poly([(hx + d * 5, hy + y), (hx + d * 7.8, hy + y), (hx + d * 7.8, hy + y + 1), (hx + d * 5, hy + y + 1)]), GOLD, "flat", bias=.4, line=False, shadow=False)
    if dead:
        skullhead(g, hx, hy, 5.4, open=2.4 if wide else 0)
    else:
        g.part(g.ell(hx, hy + .6, 5, 6), STAR, "round", bias=.8)
        for d in (-1, 1):
            g.stroke([(hx + d * 1.2 + .5, hy - .4), (hx + d * 3.8 + .5, hy - .8)], "#04061c", smooth=False); g.dots([(hx + d * 2.4 + .3, hy + .4), (hx + d * 2.4 + 1.3, hy + .4)], "#d0ecff"); g.stroke([(hx + d * 3.6 + .5, hy + .6), (hx + d * 5, hy + 1.6)], "#04061c", smooth=False)
        g.stroke([(hx - .6, hy + 4), (hx + 1.4, hy + 4)], "#f0bc44", smooth=False)
    g.part(g.poly([(hx - 7, hy - 5.4), (hx + 7, hy - 5.4), (hx + 7, hy - 3), (hx - 7, hy - 3)]), GOLD, "bevel", bevel=.9, bias=.3)
    g.part(g.poly([(hx - 3.6, hy - 10.4), (hx + 3.6, hy - 10.4), (hx + 4.4, hy - 7.6), (hx + 2.4, hy - 5), (hx - 2.4, hy - 5), (hx - 4.4, hy - 7.6)], smooth=True), GOLD, "round", bias=.1)     # the jar
    g.part(g.ell(hx, hy - 10.4, 3, 1), STAR if not dead else SOUL, "flat", bias=.6)
    if dead:
        soulfire(g, hx, hy - 10, 5, 5, p, 2)
    if wide:     # what's thrown: a crescent of the sky and its stars
        m = SOUL if dead else STAR
        g.part(g.poly([(58, 5), (72, 3), (85, 10), (91, 23), (86, 36), (74, 44), (79, 33), (80, 22), (73, 11)], smooth=True), m, "bevel", bevel=3.4, bias=.3)
        g.stroke([(60, 5), (74, 5.6), (85, 13), (89, 23), (84, 35)], "#ffffff" if not dead else "#d8fff0")
        for x, y, r in ((52, 21, 5), (64, 16, 3.4), (62, 29, 4), (72, 24, 3), (83, 22, 3)):
            star(g, x, y, r, SKY, x * 7, .9)
    return g.image()


def tomb_attacker(p, dead=False):
    """Geb, the Attacker: the earth stood up, green and growing, his goose on his head. Raised, what grew
    on him has rotted and the roots hold."""
    wide = p == 3
    g = Look(wide, [(EARTH, ROT), (LINEN, MUMMY), (GOLD, VERD), (LEAF, SHROUD), (WOOD, OLDBONE), (WHITE, OLDBONE), (ORANGE, SOUL), (LEATHER, ASH)] if dead else None)
    b = Man(g, p, 22, 1.16, 3)
    s, t, l = b.s, b.t, b.lean
    for d in (-1, 1):
        x = b.cx + d * 6 + (s if d < 0 else -s)
        pts = [(b.cx + d * 4, 32), (x, 37), (x, 43)]
        g.part(g.limb(pts, [8, 6.6, 5.6]), EARTH, "round", bias=.1 - .4 * (d < 0))
        if dead:
            wraps(g, pts, 7)
        g.part(g.poly([(x - 3, 42), (x + 3, 42), (x + 6, 44.4), (x + 6, 45.8), (x - 3.4, 45.8)]), EARTH, "bevel", bevel=1.2, bias=.3 - .3 * (d < 0))
        g.part(g.poly([(x - 3.6, 39.6), (x + 3.6, 39.6), (x + 3.4, 41.8), (x - 3.4, 41.8)]), GOLD, "bevel", bevel=.8, bias=.2)
        for q in (-3, 1, 4):     # the floor sprouts where he treads
            spike(g, x + q, 45.8, q * 9, 4, 1.4, LEAF, .3)
    g.part(g.poly([(12 + l, 19 + t), (33 + l, 19 + t), (34 + l * .7, 25 + t), (30, 34), (15, 34), (11 + l * .7, 25 + t)], smooth=True), EARTH, "round", bias=.3)
    if dead:
        ribs(g, 22 + l * .6, 27 + t, 13, 10, 4)
    else:
        g.crease([(22 + l, 22 + t), (22, 33)], -1); g.crease([(16 + l, 26 + t), (21 + l, 27 + t)], -1); g.crease([(24 + l, 27 + t), (29 + l, 26 + t)], -1)
        for y in (29, 31.6):
            g.crease([(18, y + t), (27, y + t)], -1, smooth=False)
    g.part(g.poly([(12.6, 32), (31.6, 32), (33, 40), (26, 39), (25, 42.6), (19, 42.6), (18, 39), (11, 40)]), LINEN, "bevel", bevel=2, bias=.1)
    for q in (-6, -3, 3, 6):
        g.crease([(22 + q * .8, 34), (22 + q, 39)], -1, smooth=False)
    g.part(g.poly([(12.6, 31), (31.4, 31), (31, 34), (13, 34)]), GOLD, "bevel", bevel=1, bias=.2)
    g.part(g.poly([(19.6, 33), (24.4, 33), (23.8, 42), (20.2, 42)]), GOLD, "bevel", bevel=1, bias=-.1)
    # vines round him
    for pts in ([(12 + l, 22 + t), (18 + l, 26 + t), (27 + l * .5, 25 + t), (32, 30)], [(33 + l, 20 + t), (26 + l, 22 + t), (18, 29 + t), (14, 31)]):
        g.part(g.limb(pts, 1.8), LEAF if not dead else OLDBONE, "round", bias=0)
        for (x, y), a in zip(pts[1:3], (-30, 40)):
            P = along(x, y, a); g.part(g.poly([P(0, 0), P(2.6, -2), P(5.4, 0), P(2.6, 2)], smooth=True), LEAF, "bevel", bevel=1, bias=.7)
    g.part(g.poly([(13 + l, 17.6 + t), (32 + l, 17.6 + t), (28 + l, 22.4 + t), (22 + l, 24 + t), (17 + l, 22.4 + t)]), GOLD, "bevel", bevel=1.4, bias=.2)
    for q in (-5, 0, 5):
        g.part(g.ell(22.4 + l + q, 20.6 + t - abs(q) * .12, 1.3), CRIMSON if not dead else SOUL, "round", bias=.6)
    # the head
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 7, y - 5), (x + 6.6, y - 5), (x + 7.6, y + 3), (x + 9, y + 9), (x + 4, y + 9), (x - 5, y + 9), (x - 10, y + 9), (x - 8, y + 3)]), STAR if not dead else SHROUD, "bevel", bevel=2, bias=.2)
    for q in (-8, -6.6, 6.4, 8):
        g.crease([(x + q * .9, y - 2), (x + q, y + 8)], 1, smooth=False)
    if dead:
        skullhead(g, x, y, 6, open=2.6 if wide else 0)
    else:
        g.part(g.poly([(x - 5, y - 4.6), (x + 5.6, y - 4.6), (x + 6, y + 1), (x + 4, y + 6), (x - 2.6, y + 6), (x - 5.4, y + 1)], smooth=True), EARTH, "round", bias=.7)
        for d in (-1, 1):
            g.stroke([(x + d * 1.2 + 1, y - 1.4), (x + d * 4 + 1, y - 2.6)], "#06180a", smooth=False); g.dots([(x + d * 2.5 + .7, y - .6), (x + d * 2.5 + 1.7, y - .6), (x + d * 2.5 + .7, y + .4), (x + d * 2.5 + 1.7, y + .4)], "#ffe894"); g.px(x + d * 2.5 + 1.2, y, "#06180a")
        g.crease([(x - 1, y + 3.4), (x + 3.4, y + 3.2)], -3, smooth=False)
        g.part(g.limb([(x + 1.6, y + 5.6), (x + 2, y + 10)], [2.6, 1.8], smooth=False), GOLD, "round", bias=.1)
    g.part(g.poly([(x - 7, y - 6.4), (x + 7, y - 6.4), (x + 7, y - 3.8), (x - 7, y - 3.8)]), GOLD, "bevel", bevel=1, bias=.3)
    # the goose
    gx, gy = x - .6, y - 8.6
    g.part(g.poly([(gx - 8, gy - 2.6), (gx - 3, gy - 2.6), (gx + 3, gy - 1), (gx + 3, gy + 1.6), (gx - 2, gy + 2.6), (gx - 5, gy + 1)], smooth=True), WHITE, "round", bias=.2)
    g.part(g.limb([(gx + 1, gy), (gx + 4, gy - 2), (gx + 4, gy - 5)], [3, 2.4, 2.4]), WHITE, "round", bias=.4); g.part(g.ell(gx + 4.6, gy - 5.4, 2, 1.7), WHITE, "round", bias=.7)
    g.part(g.poly([(gx + 6, gy - 6), (gx + 9.4, gy - 4.6), (gx + 6, gy - 4.2)]), ORANGE, "flat", bias=.6); g.px(gx + 5, gy - 5.6, "#0a0810" if not dead else SOULEYE)
    g.crease([(gx - 6, gy - .6), (gx - 1, gy + .6)], -1)
    # the staff: a living root
    if wide:
        b.arm(-1, EARTH, (10, 32), EARTH, 6)
        g.part(g.limb([(33, 21), (40, 23), (47, 20)], [7, 6.4, 5.4]), EARTH, "round", bias=.4); g.part(g.ell(48, 20, 3), EARTH, "round", bias=.5)
        P = along(48, 20, 90); g.part(g.limb([P(-10, 0), P(12, 0)], 2.8, smooth=False), WOOD, "round")
        m, n = (SOUL, OLDBONE) if dead else (EARTH, SAND)
        for k, (x0, h, w) in enumerate(((60, 15, 7), (67, 24, 8), (75, 33, 10), (84, 24, 9), (91, 15, 7))):     # the ground comes up
            g.part(g.poly([(x0 - w * .6, 45.6), (x0 - w * .3, 45 - h * .6), (x0 + (k - 2) * .8, 45 - h), (x0 + w * .3, 45 - h * .5), (x0 + w * .6, 45.6)]), n if k % 2 else m, "bevel", bevel=2.2, bias=.2)
            g.crease([(x0, 45 - h * .8), (x0 + 1, 44)], 1, smooth=False)
        for x0, y0, a in ((66, 18, -30), (76, 10, 20), (86, 19, 50)):
            Q = along(x0, y0, a); g.part(g.poly([Q(0, 0), Q(3, -2.4), Q(7, 0), Q(3, 2.4)], smooth=True), LEAF if not dead else SOUL, "bevel", bevel=1, bias=.7)
    else:
        b.arm(-1, EARTH, (8, 31 + t), EARTH, 6)
        if dead:
            wraps(g, [(12, 21 + t), (8, 31 + t)], 6)
        g.part(g.limb([(38, 45), (37, 32), (39, 20), (37.6, 10)], [2, 2.6, 2.8, 2.4]), WOOD, "round", bias=.1)
        g.part(g.limb([(37.6, 11), (34, 6), (38, 3), (41.6, 6), (40, 9)], [2.4, 2.2, 2, 1.8, 1.2]), WOOD, "round", bias=.3)
        g.part(g.ell(38, 6.4, 1.9), ORANGE if not dead else SOUL, "round", bias=1)
        for y0, a in ((14, 60), (18, -60), (26, 60)):
            Q = along(38, y0, a); g.part(g.poly([Q(0, 0), Q(2.6, -2), Q(5.6, 0), Q(2.6, 2)], smooth=True), LEAF, "bevel", bevel=1, bias=.5)
        b.arm(1, EARTH, (38, 27 + t), EARTH, 6)
    for d in (-1, 1):
        g.part(g.ell(b.cx + d * 9.6 + l, 25.6 + t, 3.4, 1.8), GOLD, "round", bias=.2)
    return g.image()


SPRITES = {
    "Elder Archdemon Malphas": malphas, "Elder Lord Ruthven": ruthven, "Elder Masked Party God": party_god,
    "Elder Davy Jones": davy, "Elder Thessal the Mermaid Goddess": thessal, "Elder Tomb Defender": tomb_defender,
    "Elder Tomb Support": tomb_support, "Elder Tomb Attacker": tomb_attacker,
}
