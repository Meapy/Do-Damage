"""What stands in the Ice Tomb, at 48x48 (tools/build_ice_tomb.py), drawn as its dead are (dead.py):
pillars, braziers, tombs, the seals and their lanterns, the Court's thrones, gate, walls and Heart."""
import math

from crucible.caedryn import along
from crucible.forge import Figure, ramp
from ice_tomb.court import (AURORA, DARK, DUSK, FROST, GOLD, HORN, ICE, ICE_DEEP, LEATHER, MIDNIGHT, NAVY, PELT, VIOLET, glint, spire,
                            star)
from ice_tomb.dead import GARGOYLE, STONE

GREEN = ramp(*AURORA, "#ffffff")
DUSKY = ramp(*DUSK, "#ffffff")
IRON = ramp("#04060e", "#141a2c", "#28324c", "#465474", "#7488ac", "#b4c6e0")
COLD_FIRE = ramp("#0a2c80", "#1460d0", "#2c9cf4", "#64dcff", "#c4faff", "#ffffff")
CLAY = ramp("#181c2e", "#3c4660", "#68768f", "#9aaabc", "#d0dce6", "#ffffff")
# each of the Court's: material, light
WHO = {"warden": (FROST, "#7ce4fa"), "oracle": (GREEN, AURORA[3]), "reaver": (ramp("#4a0420", "#a01038", "#ee2c50", "#ff7a80", "#ffd0c8", "#ffffff"), "#ff7a80")}


def cell():
    return Figure(48, 48)


def snow(g, x0, x1, y, h=2.4, bias=.5):
    """Snow lying along a ledge."""
    n = max(2, int((x1 - x0) / 5))
    top = [(x0 + (x1 - x0) * k / n, y - h * (.7 + .3 * math.sin(k * 2.3 + x0))) for k in range(n + 1)]
    under = [(x0 + (x1 - x0) * k / n, y + (.4 if k % 2 else 1.8)) for k in range(n, -1, -1)]
    g.part(g.poly([(x0 - .8, y + .4)] + top + [(x1 + .8, y + .4)] + under), PELT, "bevel", bevel=1.5, bias=bias, shadow=False)


def icicles(g, items, mat=FROST):
    for x, y, ln in items:
        spire(g, x, y, 180, ln, 2.8, mat, 0, split=False)


def fire(g, x, y, h, w, f, mat=COLD_FIRE, n=4):
    """Fire that gives no heat: tongues standing on (x, y)."""
    for k in range(n):
        d = (k - (n - 1) / 2) * w * 1.5 / n
        hh = h * (.62 + .38 * math.sin(f * 2.09 + k * 1.9)) * (1.15 - abs(d) / w * .6)
        lean = math.sin(f * 2.09 + k) * 1.6
        g.part(g.poly([(x + d - w * .34, y), (x + d - w * .3, y - hh * .45), (x + d + lean, y - hh), (x + d + w * .3, y - hh * .4), (x + d + w * .34, y)], smooth=True), mat, "round", bias=-.8 + (k % 2) * .6, line=False, shadow=False)
    g.part(g.poly([(x - w * .34, y), (x - w * .3, y - h * .3), (x, y - h * .56), (x + w * .3, y - h * .3), (x + w * .34, y)], smooth=True), mat, "round", bias=1, line=False, shadow=False)


def pillar(f=0):
    """A pillar of the tomb: fluted stone, a band of gold, ice climbing it."""
    g = cell()
    g.part(g.poly([(10, 41), (38, 41), (40, 47.6), (8, 47.6)]), STONE, "bevel", bevel=2, bias=.2)
    g.part(g.poly([(13, 37), (35, 37), (36, 42), (12, 42)]), STONE, "bevel", bevel=1.6, bias=.4)
    g.part(g.poly([(15, 9), (33, 9), (33, 38), (15, 38)]), STONE, "round", bias=.1, gain=1.2)
    for x in (18.5, 22.5, 26.5, 30):
        g.crease([(x, 11), (x, 37)], -1, smooth=False)
    g.part(g.poly([(14, 21), (34, 21), (34, 25), (14, 25)]), GOLD, "bevel", bevel=1.2, bias=-.1)
    for x in (18, 24, 30):
        g.part(g.poly([(x, 20.6), (x + 2, 23), (x, 25.4), (x - 2, 23)]), FROST, "bevel", bevel=.9, bias=.3, shadow=False)
    for x, a, ln, w in ((15, -8, 17, 7), (20, 4, 12, 6), (33, 9, 13, 6), (28, -4, 8, 5)):
        spire(g, x, 44, a, ln, w, ICE, .1)
    g.part(g.poly([(12, 6), (36, 6), (33, 11), (15, 11)]), STONE, "bevel", bevel=1.6, bias=.3)
    g.part(g.poly([(10, 2), (38, 2), (38, 7), (10, 7)]), STONE, "bevel", bevel=1.6, bias=.5)
    icicles(g, ((12, 7, 7), (16, 10, 9), (20, 10, 5), (27, 10, 8), (32, 10, 6), (36, 7, 9)))
    snow(g, 10, 38, 2.6, 2.4)
    return g.image()


def brazier(f=0):
    """A bowl of black iron on three clawed feet, the tomb's cold fire in it."""
    g = cell()
    fire(g, 24, 24, 24, 13, f)
    for x, x2 in ((17, 12), (31, 36), (24, 24)):
        g.part(g.limb([(x, 31), (x2, 39), (x2 + (x2 - 24) * .1, 46)], [4, 3.4, 3]), IRON, "round", bias=.2)
        g.part(g.ell(x2 + (x2 - 24) * .1, 46, 3, 1.8), IRON, "round", bias=.5)
    g.part(g.poly([(8, 24), (40, 24), (35, 33), (28, 37), (20, 37), (13, 33)]), IRON, "round", bias=.3, gain=1.2)
    g.part(g.poly([(6, 21), (42, 21), (41, 26), (7, 26)]), IRON, "bevel", bevel=1.6, bias=.5)
    for x in (12, 18, 24, 30, 36):
        g.part(g.poly([(x, 21.8), (x + 1.8, 23.6), (x, 25.4), (x - 1.8, 23.6)]), COLD_FIRE, "flat", bias=1 if (x // 6 + f) % 3 else 2, line=False, shadow=False)
    icicles(g, ((9, 26, 6), (15, 32, 5), (33, 32, 6), (39, 26, 7)))
    g.dots([(17 + f * 3, 5 + f * 2), (31 - f * 2, 8 - f * 2)], "#9cf4ff")
    return g.image()


def crystals(f=0):
    """Ice growing out of the floor (it doesn't block)."""
    g = cell()
    for x, a, ln, w, m, b in ((15, -24, 25, 9, ICE_DEEP, 0), (34, 24, 23, 9, ICE_DEEP, -.1), (28, 8, 36, 11, ICE, -.1), (21, -7, 40, 12, ICE, .2), (11, -44, 17, 8, ICE, .1),
                              (38, 46, 15, 8, ICE, 0), (17, -16, 18, 8, FROST, -.2), (32, 18, 19, 8, FROST, -.4), (25, 2, 14, 7, FROST, 0)):
        spire(g, x, 46, a, ln, w, m, b)
    snow(g, 8, 40, 46.4, 2)
    glint(g, (18, 31)[f % 2], (12, 18)[f % 2], 3)
    return g.image()


def urn(f=0):
    """A burial urn with a jackal's calm face for a lid, frozen to the floor."""
    g = cell()
    g.part(g.poly([(16, 40), (32, 40), (34, 46.6), (14, 46.6)]), STONE, "bevel", bevel=1.6, bias=.2)
    g.part(g.poly([(14, 21), (34, 21), (37, 28), (34, 37), (30, 42), (18, 42), (14, 37), (11, 28)], smooth=False), CLAY, "round", bias=.1, gain=1.2)
    for y in (24, 36):
        g.part(g.poly([(12 + abs(y - 28) * .2, y - 1.4), (36 - abs(y - 28) * .2, y - 1.4), (36 - abs(y - 28) * .2, y + 1.4), (12 + abs(y - 28) * .2, y + 1.4)]), GOLD, "bevel", bevel=1, bias=.1, shadow=False)
    for x in (17, 21, 25, 29):   # a row of glyphs
        g.stroke([(x, 28), (x + 1.4, 30), (x, 32.6)] if x % 8 == 1 else [(x, 28), (x, 32)], "#1c4488", smooth=False)
    g.part(g.poly([(17, 13), (31, 13), (32, 21.6), (16, 21.6)]), CLAY, "round", bias=.3)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 3, 7), (24 + d * 7, 1), (24 + d * 8, 10), (24 + d * 5, 13)]), NAVY, "bevel", bevel=1.4, bias=.6)
    g.part(g.poly([(17, 9), (24, 5), (31, 9), (30, 15), (24, 20), (18, 15)]), NAVY, "round", bias=.8)
    for d in (-1, 1):
        g.dots([(23.5 + d * 3, 11), (23.5 + d * 4, 11)], "#f0bc44")
    icicles(g, ((14, 34, 9), (18, 41, 5), (35, 30, 10), (30, 41, 5)))
    spire(g, 13, 46, -18, 9, 5, ICE, .1); spire(g, 36, 46, 22, 10, 5, ICE, .1)
    snow(g, 12, 17, 22, 2)
    return g.image()


def _dead_face(g, x, y, lit):
    """The face carved on a lid."""
    g.part(g.poly([(x - 8, y - 6), (x - 5, y - 10), (x + 5, y - 10), (x + 8, y - 6), (x + 9, y + 7), (x + 5, y + 8), (x - 5, y + 8), (x - 9, y + 7)]), MIDNIGHT, "bevel", bevel=1.6, bias=.2)
    for k in (-1, 1):
        for yy in (-4, -1, 2, 5):
            g.stroke([(x + k * 8 - .5, y + yy), (x + k * 6 - .5, y + yy)], "#f0bc44", smooth=False)
    g.part(g.poly([(x - 5, y - 6), (x + 5, y - 6), (x + 5, y + 2), (x, y + 7), (x - 5, y + 2)]), GOLD, "round", bias=.3)
    for d in (-1, 1):
        g.dots([(x - .5 + d * 2, y - 1), (x - .5 + d * 3, y - 1)], "#ffffff" if lit else "#050a18")
        g.dots([(x - .5 + d * 2, y - 2), (x - .5 + d * 3, y - 2)], "#3ef0ff" if lit else "#744610")
    g.dots([(x - 1, y + 3), (x, y + 3)], "#744610")


def sarcophagus(stage=0):
    """A courtier's coffin, stood on end under a skin of ice: 0 sealed, 1 cracking (someone came
    near), 2 open (its dead walked out)."""
    g = cell()
    case = [(9, 46.6), (39, 46.6), (41, 15), (36, 4), (30, .8), (18, .8), (12, 4), (7, 15)]
    g.part(g.poly(case), STONE, "bevel", bevel=2.6, bias=.3)
    lid = [(12.6, 44), (35.4, 44), (37, 16), (33, 6.6), (28.6, 4), (19.4, 4), (15, 6.6), (11, 16)]
    if stage < 2:
        g.part(g.poly(lid), MIDNIGHT, "round", bias=.1, gain=1.1)
        g.stroke(lid + lid[:1], "#bc8420", smooth=False)
        _dead_face(g, 24, 15, stage == 1)
        # arms crossed, the crook and the flail
        for d in (-1, 1):
            g.part(g.limb([(24 + d * 9, 26), (24 + d * 6, 31), (24 - d * 5, 27)], [4, 4, 3.4]), GOLD, "round", bias=-.2)
        g.part(g.limb([(18, 33), (17, 24), (19.6, 22)], 1.8), HORN, "round", bias=.1)
        g.part(g.limb([(30, 33), (31, 23.6)], 1.8), HORN, "round", bias=.1)
        for y in (35, 38.4, 41.4):
            g.stroke([(15, y), (33, y)], "#f0bc44" if y != 38.4 else "#3cb0dc", smooth=False)
        # the ice over it
        g.part(g.poly([(9, 46.6), (13, 30), (15.6, 38), (19, 34), (22, 46.6)]), ICE, "bevel", bevel=2, bias=.3)
        g.part(g.poly([(28, 46.6), (32, 38), (35, 41), (38.6, 28), (39.6, 46.6)]), ICE, "bevel", bevel=2, bias=0)
        if stage == 1:
            for pts in ([(24, 1), (20, 8), (26, 14), (21, 22), (28, 30), (22, 38), (26, 46)], [(26, 14), (34, 17)], [(21, 22), (13, 25)], [(28, 30), (36, 33)]):
                g.stroke([(x + 1, y) for x, y in pts], "#1a4488", smooth=False)
                g.stroke(pts, "#e8ffff", smooth=False)
            for x, y in ((6, 10), (43, 20), (5, 32), (43, 38)):
                g.part(g.poly([(x - 2, y), (x, y - 2.4), (x + 2, y), (x, y + 2)]), ICE, "bevel", bevel=1, bias=.6)
    else:
        g.part(g.poly(lid), DARK, "flat", bias=-1.4)
        for k, pts in enumerate(([(15, 10), (15, 42)], [(33, 10), (33, 42)])):
            g.stroke(pts, "#142242" if k else "#22365e", smooth=False)
        g.halo(24, 40, 13, "#1e5a94", 90)
        # wrappings left behind, the broken ice at its foot, the lid leaning
        g.part(g.limb([(20, 26), (18, 33), (23, 38), (20, 44)], [2.4, 2.4, 2, 1.4]), HORN, "flat", bias=-.4)
        for x, a, ln, w in ((10, -20, 15, 8), (17, -4, 8, 7), (30, 8, 9, 7), (38, 20, 17, 8), (24, 0, 6, 6)):
            spire(g, x, 47, a, ln, w, ICE, .2)
        icicles(g, ((15, 6, 8), (20, 4.6, 11), (26, 4.6, 7), (31, 5.4, 10)))
    snow(g, 15, 33, 3, 2.6)
    return g.image()


def seal(stage=0, f=0):
    """A Seal of Winter: a great crystal on its plinth, one of the Court's frost bound in it. 0 warded
    (its keeper lives: runes going round it), 1 bare, 2 cracked."""
    g = cell()
    back = [k for k in range(8) if math.sin(k * math.pi / 4 + f * .39) < 0]
    def runes(ks):
        for k in ks:
            a = k * math.pi / 4 + f * .39
            x, y = 24 + math.cos(a) * 20, 21 + math.sin(a) * 6
            g.part(g.poly([(x, y - 4), (x + 2.8, y), (x, y + 4), (x - 2.8, y)]), GREEN if k % 2 else DUSKY, "bevel", bevel=1.2, bias=.7)
            g.px(x - .5, y - .5, "#ffffff")
    if stage == 0:
        runes(back)
    g.part(g.poly([(7, 42), (41, 42), (43, 47.6), (5, 47.6)]), STONE, "bevel", bevel=1.8, bias=.2)
    g.part(g.poly([(11, 37), (37, 37), (39, 43), (9, 43)]), STONE, "bevel", bevel=1.8, bias=.5)
    g.stroke([(12, 41), (36, 41)], "#f0bc44", smooth=False)
    for d in (-1, 1):   # claws of gold holding it
        g.part(g.limb([(24 + d * 10, 40), (24 + d * 13, 32), (24 + d * 9, 26)], [4, 3.4, 1]), GOLD, "round", bias=.1)
        spire(g, 24 + d * 12, 40, d * 34, 13, 6, ICE_DEEP, .1)
    out = [(24, 0), (33, 11), (35, 24), (29, 38), (19, 38), (13, 24), (15, 11)]
    g.part(g.poly(out), ICE, "flat", bias=.3)
    for pts, b in (([(24, 0), (15, 11), (20, 14)], 1.6), ([(24, 0), (20, 14), (28, 14)], 2.4), ([(24, 0), (28, 14), (33, 11)], .4), ([(15, 11), (13, 24), (20, 28), (20, 14)], 1), ([(28, 14), (33, 11), (35, 24), (28, 28)], -1),
                   ([(13, 24), (19, 38), (20, 28)], -.2), ([(28, 28), (35, 24), (29, 38)], -1.8), ([(20, 28), (28, 28), (29, 38), (19, 38)], -.8)):
        g.part(g.poly(pts), ICE, "flat", bias=b, line=False, shadow=False)
    for pts in ([(24, 0), (20, 14), (20, 28), (19, 38)], [(24, 0), (28, 14), (28, 28)], [(20, 14), (28, 14)], [(20, 28), (28, 28)]):
        g.stroke(pts, "#e8fbff", 200, smooth=False)
    if stage < 2:
        star(g, 24, 21, 6.4 + (f % 2), FROST, f * 11, 1)
        g.dots([(23, 20), (24, 20), (23, 21), (24, 21)], "#ffffff")
    else:
        star(g, 24, 21, 4.4, ICE_DEEP, 20, .4)
        for pts in ([(22, 3), (25, 10), (20, 17), (27, 24), (22, 31), (26, 37)], [(25, 10), (32, 14)], [(20, 17), (14, 20)], [(27, 24), (34, 27)], [(22, 31), (17, 33)]):
            g.stroke([(x + 1, y) for x, y in pts], "#0a2448", smooth=False)
            g.stroke(pts, "#ffffff", smooth=False)
        g.part(g.poly([(33, 10), (36, 17), (31, 16)]), DARK, "flat", bias=-1, line=False, shadow=False)
        for x, y in ((8, 45), (40, 44), (36, 46.6)):
            g.part(g.poly([(x - 3, y + 1), (x, y - 3), (x + 3, y + 1)]), ICE, "bevel", bevel=1.2, bias=.4)
    if stage == 0:
        runes([k for k in range(8) if k not in back])
    return g.image()


def heart_of_winter(stage=0, f=0):
    """The Heart of Winter: a star of cold caged in ice, gold holding it over the floor. Each blow
    cracks it further (stages 0 to 5) and more of the star gets out; broken, the Court wakes."""
    g = cell()
    beat = (f % 2) * 1.2 + stage * .5
    for a, ln in ((-60, 21), (60, 21), (-120, 20), (120, 20), (-90, 22), (90, 22)):
        spire(g, 24, 23, a, ln + (stage > 2) * (abs(a) % 7) * .2, 8, ICE_DEEP, .2)
    out = [(24, .6), (37, 12), (39, 27), (24, 45), (9, 27), (11, 12)]
    g.part(g.poly(out), ICE, "bevel", bevel=4, bias=.1)
    c = (24, 22)
    for i, b in enumerate((.6, -.8, -1.7, -.5, 1.0, 1.9)):
        a, q = out[i], out[(i + 1) % 6]
        g.part(g.poly([a, q, ((c[0] + q[0]) / 2, (c[1] + q[1]) / 2), ((c[0] + a[0]) / 2, (c[1] + a[1]) / 2)]), ICE, "flat", bias=b, line=False, shadow=False)
    g.part(g.poly([((c[0] + x) / 2, (c[1] + y) / 2) for x, y in out]), NAVY, "flat", bias=.4, line=False, shadow=False)
    for x, y in out:
        g.stroke([((c[0] + x) / 2, (c[1] + y) / 2), (x, y)], "#e8fbff", 220, smooth=False)
    star(g, 24, 22, 8.4 + beat, COLD_FIRE, 45 + f * 8, -.2, inner=.44)
    star(g, 24, 22, 10.4 + beat, FROST, f * 8, .8)
    g.dots([(23, 21), (24, 21), (23, 22), (24, 22), (23, 20), (24, 23)], "#ffffff")
    cracks = ([(24, 22), (17, 15), (18, 9), (12, 5)], [(24, 22), (32, 26), (33, 33), (39, 35)], [(24, 22), (30, 13), (28, 7), (33, 3)], [(24, 22), (15, 28), (16, 35), (10, 39)], [(24, 22), (25, 32), (21, 37), (25, 46)])
    for k in range(stage):
        g.stroke([(x + 1, y + 1) for x, y in cracks[k]], "#0a2448", smooth=False)
        g.stroke(cracks[k], "#ffffff", smooth=False)
        x, y = cracks[k][-1]
        glint(g, x, y, 2)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 3, 46), (24 + d * 11, 41), (24 + d * 17, 31)], [4, 3.4, .8]), GOLD, "round", bias=.1)
    g.part(g.poly([(16, 44), (32, 44), (35, 47.6), (13, 47.6)]), GOLD, "bevel", bevel=1.4)
    return g.image()


def rime_gate(f=0):
    """The Court's gate: two leaves of old ice under an arch, the three seals' stones in them."""
    g = cell()
    g.part(g.poly([(1, 47.6), (1, 14), (8, 4), (18, .6), (30, .6), (40, 4), (47, 14), (47, 47.6)]), STONE, "bevel", bevel=2.6, bias=.3)
    for a, b in (((8, 4), (12, 11)), ((1, 24), (7, 24)), ((47, 24), (41, 24)), ((40, 4), (36, 11)), ((1, 36), (7, 36)), ((47, 36), (41, 36))):
        g.crease([a, b], -1, smooth=False)
    door = [(7, 47.6), (7, 17), (12, 10), (19, 6.4), (29, 6.4), (36, 10), (41, 17), (41, 47.6)]
    g.part(g.poly(door), ICE_DEEP, "bevel", bevel=2, bias=.4)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 1.4, 9), (24 + d * 6, 9.6), (24 + d * 13, 17), (24 + d * 14, 46), (24 + d * 1.4, 46)]), ICE, "bevel", bevel=2.4, bias=-.1 - .3 * (d > 0), shadow=False)
        g.stroke([(24 + d * 4 - .5, 13), (24 + d * 11 - .5, 19), (24 + d * 11 - .5, 43), (24 + d * 4 - .5, 43)], "#c8f0ff", 230, smooth=False)
        for y in (29, 37):
            g.crease([(24 + d * 4, y), (24 + d * 11, y - 2)], -1, smooth=False)
    g.stroke([(23.5, 8), (23.5, 46)], ("#3cb0dc", "#7ce4fa", "#c4faff")[f], smooth=False)
    g.part(g.ell(24, 26, 9), GOLD, "round", bias=.1)
    g.part(g.ell(24, 26, 6.6), NAVY, "flat", bias=-.2, shadow=False)
    for k, who in enumerate(("warden", "oracle", "reaver")):
        P = along(24, 26, k * 120)
        m, lit = WHO[who]
        x, y = P(3.4, 0)
        g.part(g.ell(x, y, 2.6), m, "round", bias=(.4, 1.2)[(k + f) % 3 == 0], line=False, shadow=False)
        g.px(x - 1, y - 1, "#ffffff")
    icicles(g, ((11, 11, 8), (17, 7, 10), (31, 7, 9), (37, 11, 7)))
    snow(g, 9, 39, 3.4, 2.6)
    for x, a, ln in ((4, -12, 13), (10, 6, 8), (44, 12, 14), (38, -6, 7)):
        spire(g, x, 48, a, ln, 7, ICE, .1)
    return g.image()


def throne(who):
    """One of the Court's thrones: a tall back rising into spires, its sitter's sign alight in it."""
    g = cell()
    m, lit = WHO[who]
    for x, a, ln, w in ((13, -22, 24, 8), (35, 22, 24, 8), (17, -9, 28, 9), (31, 9, 28, 9), (24, 0, 26, 10)):
        spire(g, x, 27 if x != 24 else 26, a, ln, w, ICE if x in (17, 31, 24) else ICE_DEEP, -.1)
    g.part(g.poly([(12, 34), (12, 14), (18, 7), (30, 7), (36, 14), (36, 34)]), ICE_DEEP, "bevel", bevel=2.4, bias=.6)
    g.part(g.poly([(15, 34), (15, 16), (19.6, 10.4), (28.4, 10.4), (33, 16), (33, 34)]), {"warden": MIDNIGHT, "oracle": VIOLET, "reaver": LEATHER}[who], "bevel", bevel=2, bias=.1, shadow=False)
    g.stroke([(14, 33), (14, 15), (19, 9.4), (28, 9.4), (33, 15), (33, 33)], "#f0bc44", smooth=False)
    g.halo(23.5, 19, 9, lit, 110)
    if who == "warden":
        g.part(g.poly([(18.6, 14), (24, 12), (29.4, 14), (28.6, 21), (24, 26), (19.4, 21)]), m, "bevel", bevel=2, bias=.1)
    elif who == "oracle":
        star(g, 24, 19, 8, m, 0, .5); star(g, 24, 19, 4.6, DUSKY, 45, 1)
    else:
        for d in (-1, 1):
            g.part(g.limb([(24 - d * 5, 26), (24 + d * 4, 14)], 1.8, smooth=False), HORN, "round", bias=.1)
            g.part(g.poly([(24 + d * 2, 12), (24 + d * 8, 12), (24 + d * 8.6, 19), (24 + d * 5, 18)]), m, "bevel", bevel=1.4, bias=.2)
    g.dots([(23, 18), (24, 18), (23, 19), (24, 19)], "#ffffff")
    g.part(g.poly([(12, 32), (36, 32), (38, 38), (10, 38)]), ICE, "bevel", bevel=1.8, bias=.3)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 12, 27), (24 + d * 18, 27), (24 + d * 19, 42), (24 + d * 12, 42)]), ICE, "bevel", bevel=2, bias=.2 - .5 * (d > 0))
        g.part(g.ell(24 + d * 15, 26.4, 3.6), m, "round", bias=.2)
        spire(g, 24 + d * 19, 46, d * 18, 13, 6, ICE, 0)
    g.part(g.poly([(13, 37), (35, 37), (35, 43), (13, 43)]), ICE_DEEP, "bevel", bevel=1.6, bias=.3)
    g.part(g.poly([(5, 42), (43, 42), (45, 47.6), (3, 47.6)]), STONE, "bevel", bevel=1.8, bias=.4)
    snow(g, 6, 16, 42.6, 2); snow(g, 34, 42, 42.6, 1.8)
    icicles(g, ((14, 38, 4), (19, 38, 5), (28, 38, 4), (33, 38, 5)))
    return g.image()


def statue(f=0):
    """A knight of the old court, frozen at attention on a plinth, both hands on the sword."""
    g = cell()
    g.part(g.poly([(10, 41), (38, 41), (40, 47.6), (8, 47.6)]), STONE, "bevel", bevel=1.8, bias=.2)
    g.part(g.poly([(14, 18), (34, 18), (36, 41), (12, 41)]), GARGOYLE, "bevel", bevel=2.4, bias=-1)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 4, 30), (24 + d * 4.6, 41)], [6.6, 5.4]), GARGOYLE, "round", bias=-.1)
    g.part(g.poly([(16, 17), (32, 17), (31, 27), (29, 33), (19, 33), (17, 27)]), GARGOYLE, "bevel", bevel=2.6, bias=.2)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 8, 19), (24 + d * 9, 25), (24 + d * 2, 28)], [5.6, 5, 4]), GARGOYLE, "round", bias=.3)
        g.part(g.ell(24 + d * 8.4, 17.4, 4.6, 3.8), GARGOYLE, "round", bias=.6)
    g.part(g.poly([(22.4, 28), (25.6, 28), (25.2, 40), (24, 43), (22.8, 40)]), ICE, "bevel", bevel=1.2, bias=.6)
    g.part(g.poly([(19, 26.4), (29, 26.4), (29, 28.8), (19, 28.8)]), GARGOYLE, "bevel", bevel=.9, bias=.6)
    g.part(g.poly([(18.6, 7), (21, 3), (27, 3), (29.4, 7), (29.4, 12), (26, 17), (22, 17), (18.6, 12)]), GARGOYLE, "round", bias=.5, gain=1.15)
    g.part(g.poly([(20, 9), (28, 9), (27.4, 11.4), (24.8, 12), (24.6, 15), (23.4, 15), (23.2, 12), (20.6, 11.4)]), DARK, "flat", bias=-1, line=False, shadow=False)
    g.dots([(21, 10), (26, 10)], "#3a82c0")
    g.part(g.poly([(23, -1), (25, -1), (25.4, 7), (22.6, 7)]), GARGOYLE, "bevel", bevel=.9, bias=.4)
    # the ice he stands in
    for x, a, ln, w in ((12, -7, 27, 9), (36, 7, 31, 9), (17, -2, 13, 7), (31, 4, 12, 7)):
        spire(g, x, 45, a, ln, w, ICE, .1)
    snow(g, 12, 18, 14.6, 2); snow(g, 30, 36, 14.6, 2); snow(g, 20, 28, 3.6, 2)
    icicles(g, ((14, 19, 6), (34, 19, 7), (20, 29, 5)))
    return g.image()


def bones(f=0):
    """Whoever came before, half under the frost (it doesn't block)."""
    g = cell()
    g.part(g.ell(24, 42, 20, 5), PELT, "bevel", bevel=2, bias=.2)
    for k, x in enumerate((9, 13.4, 17.8, 22)):   # the ribs, still standing out of the snow
        g.part(g.limb([(x + 1, 43), (x - 2, 35 - k % 2), (x + 1, 28.6 - k * .6), (x + 6, 28 - k * .4)], [2.8, 2.6, 2.4, 1]), HORN, "round", bias=.1)
    g.part(g.limb([(6, 42), (15, 40.4), (26, 42)], 3), HORN, "round", bias=-.2)
    g.part(g.limb([(27, 45), (40, 43)], 2.6, smooth=False), HORN, "round", bias=.1)
    for x, y in ((27, 45), (40.6, 43)):
        g.part(g.ell(x, y - 1, 1.8), HORN, "round", bias=.3); g.part(g.ell(x, y + 1, 1.8), HORN, "round", bias=.1)
    g.part(g.poly([(27, 31), (30, 26), (37, 26), (40.6, 31), (40, 36), (37, 38), (36.6, 41), (30.6, 41), (30, 38), (27.6, 36)]), HORN, "round", bias=.5)
    for x in (31, 37):
        g.part(g.ell(x, 33.4, 2.2, 2.4), DARK, "flat", bias=-1, line=False, shadow=False)
    g.dots([(34, 36), (33, 37), (34, 37)], "#1e1c28")
    for x in (31, 33, 35):
        g.px(x, 40, "#1e1c28")
    snow(g, 29, 38, 27.4, 2.2)
    spire(g, 8, 45, -20, 9, 5, ICE, .2); spire(g, 43, 45, 16, 8, 5, ICE, .1)
    return g.image()


def icefall(f=0):
    """A waterfall frozen as it fell: curtains of ice running down into a heap, light sliding in it."""
    g = cell()
    g.part(g.poly([(3, 45), (5, 6), (14, 1), (34, 1), (43, 6), (45, 45)]), ICE_DEEP, "bevel", bevel=4)
    for k, (x, w, top, ln) in enumerate(((8, 8, 5, 34), (40, 8, 5, 33), (14, 8, 2, 39), (34, 8, 2, 38), (20, 9, 1, 42), (28, 9, 1, 41), (24, 7, 2, 34))):
        m = (ICE, FROST)[k in (4, 6)]
        g.part(g.poly([(x - w / 2, top), (x + w / 2, top), (x + w * .44, top + ln * .6), (x + w * .1, top + ln), (x - w * .4, top + ln * .7)]), m, "round", bias=(-.4, -.7, .1, -.2, 0, .2, .2)[k])
        yy = top + 4 + ((f * 9 + k * 7) % 27)
        g.stroke([(x - 1, yy), (x - 1, yy + 5)], "#ffffff", smooth=False)
    for x, a, ln in ((6, -24, 11), (13, -10, 9), (22, -4, 8), (31, 8, 10), (41, 24, 12)):
        spire(g, x, 47, a, ln, 8, ICE, .3)
    snow(g, 5, 43, 46.4, 2.6)
    snow(g, 8, 40, 2.6, 2.4)
    return g.image()


def lantern(who, lit=False, f=0):
    """A Seal Lantern: a cage of black iron hung from a post, dark until its seal is broken, then
    alight in its owner's colour."""
    g = cell()
    m, c = WHO[who]
    g.part(g.poly([(14, 43), (34, 43), (36, 47.6), (12, 47.6)]), STONE, "bevel", bevel=1.6, bias=.3)
    g.part(g.limb([(24, 45), (24, 30)], 5, smooth=False), IRON, "round", bias=.2)
    for y in (33, 39):
        g.part(g.poly([(20.6, y), (27.4, y), (27.4, y + 2.4), (20.6, y + 2.4)]), GOLD, "bevel", bevel=.9)
    g.part(g.poly([(12, 28), (36, 28), (33, 33), (15, 33)]), IRON, "bevel", bevel=1.6, bias=.4)
    g.part(g.poly([(13, 11), (35, 11), (36, 28), (12, 28)]), DARK, "flat", bias=-1 if not lit else .6)
    if lit:
        g.part(g.poly([(14, 12), (34, 12), (35, 27), (13, 27)]), m, "round", bias=-1.1, line=False, shadow=False)
        fire(g, 24, 28, 16 + f, 9, f * 1.4, m)
        star(g, 24, 20.4, 5.4 + f, m, 0, 1.2)
        g.dots([(23, 20), (24, 20), (23, 19), (24, 19)], "#ffffff")
    else:
        g.part(g.poly([(24, 15), (28, 21), (24, 27), (20, 21)]), m, "bevel", bevel=1.6, bias=-1.6)
    for x in (12.6, 19.4, 28.6, 35.4):
        g.part(g.limb([(x, 11), (x, 28)], 2.2, smooth=False), IRON, "round", bias=.6, shadow=False)
    g.part(g.poly([(9, 12), (17, 5), (31, 5), (39, 12)]), IRON, "bevel", bevel=2, bias=.4)
    g.part(g.ell(24, 4, 3), GOLD, "round", bias=.1)
    icicles(g, ((11, 12, 5), (16, 12, 3), (33, 12, 4), (37.4, 12, 6), (17, 33, 5), (31, 33, 4)))
    snow(g, 15, 33, 5.6, 2.2)
    if lit:
        for x, y in ((7, 18 - f * 2), (41, 24 - f * 3), (10, 8 + f)):
            g.part(g.ell(x, y, 1.5), m, "round", bias=.9)
    return g.image()


def ice_wall(f=0):
    """The Glacial Bulwark: a rampart of ice thrown up in a fight, light running along it."""
    g = cell()
    for x, a, ln, w, m, b in ((8, -4, 41, 13, ICE_DEEP, .1), (24, 2, 46, 14, ICE_DEEP, .1), (40, 4, 42, 13, ICE_DEEP, 0), (2, -2, 32, 10, ICE, 0), (15, 0, 38, 13, ICE, .1),
                              (32, -1, 36, 13, ICE, .1), (46, 3, 31, 10, ICE, -.2), (9, -3, 22, 10, FROST, -.4), (24, 1, 25, 11, FROST, -.5), (39, 3, 21, 10, FROST, -.5)):
        spire(g, x, 48, a, ln, w, m, b + (.5 if int(x // 16) == f else 0))
    for x in range(0, 48, 1):
        g.px(x, 47 - (x * 7 % 3 == 0), "#e2ecf6")
    return g.image()


def rime_pillar(f=0):
    """A Rime Pillar: what holds the Warden's ward up. Four of them; break them."""
    g = cell()
    for x, a, ln, w in ((14, -20, 21, 9), (34, 20, 21, 9), (11, -40, 14, 7), (37, 40, 14, 7)):
        spire(g, x, 46, a, ln, w, ICE_DEEP, .1)
    out = [(24, 0), (31, 9), (33, 44), (15, 44), (17, 9)]
    g.part(g.poly(out), ICE, "bevel", bevel=3, bias=.2)
    g.part(g.poly([(24, 0), (17, 9), (15, 44), (22, 44), (22, 10)]), ICE, "flat", bias=1.3, line=False, shadow=False)
    g.part(g.poly([(24, 0), (31, 9), (33, 44), (28, 44), (27, 10)]), ICE, "flat", bias=-1.4, line=False, shadow=False)
    for y in (11, 32):
        g.part(g.poly([(15 + (y < 20), y), (33 - (y < 20), y), (33, y + 4), (15, y + 4)]), GOLD, "bevel", bevel=1.2, bias=.1)
    g.halo(23.5, 23, 9, "#7ce4fa", 130)
    star(g, 24, 23, 8, FROST, 0, .9)
    g.dots([(23, 22), (24, 22), (23, 23), (24, 23)], "#ffffff")
    for x, a, ln in ((13, -10, 10), (20, 0, 7), (28, 4, 8), (35, 12, 10)):
        spire(g, x, 47.6, a, ln, 7, ICE, .3)
    return g.image()


def all_sprites(only=""):
    """For previews."""
    return {
        "a": [pillar(), brazier(0), brazier(1), brazier(2), crystals(0), urn(), statue()],
        "b": [sarcophagus(0), sarcophagus(1), sarcophagus(2), bones(), icefall(0), icefall(1), rime_pillar()],
        "c": [seal(0, 0), seal(0, 1), seal(1), seal(2), heart_of_winter(0), heart_of_winter(2), heart_of_winter(5)],
        "d": [throne("warden"), throne("oracle"), throne("reaver"), rime_gate(0), rime_gate(1), ice_wall(0), ice_wall(1)],
        "e": [lantern("warden"), lantern("oracle"), lantern("reaver"), lantern("warden", True), lantern("oracle", True), lantern("reaver", True, 1)],
    }
