"""The rest of Realm 2's shots, land by land (shots.py has the forms they share), and SHOTS: every one
of them by its object's name."""
import math

from crucible.caedryn import along
from . import shots as S
from .kit import (BLUE, BONE, BRONZE, CORAL, CRIMSON, CYAN, DARK, FIRE, FLESH, GHOST, GOLD, GREY, IRON, LEAF, LEATHER, MOSS, MUSH, NAVY,
                  ORANGE, PINK, PLUM, RED, SAND, SCLERA, SKY, SPECTRE, STEEL, STONE, TEAL, VIOLET, WHITE, WOOD, YELLOW, CLOTH)
from .shots import (AMETHYST, AZURE, FOAM, INKY, JADE, MAGENTA, RUBY, TOXIC, arrow, bolt, boulder, cell, claw, cloud, drop, feather,
                    fireball, glaive, glint, lance, orb, shard, shield, skull, slash, star, streaks, tail, wave)
from .shots import (blinding_eye, blood_thorn, cube_bolt, cube_orb, cube_star, cutlass_slash, ghost_feather, hypercube, kelp_twist, lattice_bolt, maelstrom, pearl, pentagram, pincer, prism_shard, relic_shard, ruin_stone, sentry_slash, ship_hook, ships_wheel, spectral_arrow, tide_orb, warlord_flail)

# ------------------------------------------------------------------------------------------------
# the Sunken Tombs


def scarab_shot(f):
    """A gold scarab on the wing."""
    g = cell()
    b = (0, 4, 8)[f]
    for s in (-1, 1):
        g.part(g.poly([(19, 16 + s * 3), (13, 16 + s * (14 - b * .5)), (4, 16 + s * (13 - b * .6)), (3, 16 + s * (8 - b * .4)), (12, 16 + s * 3)], smooth=True), GHOST, "bevel", bevel=1.2, bias=.3)
    g.part(g.ell(14.6, 16, 9.4, 6.4), BLUE, "round", bias=.3)
    g.crease([(6, 16), (20, 16)], -2, smooth=False)
    for x in (9, 13):
        g.crease([(x, 11), (x, 21)], 1, smooth=False)
    g.part(g.poly([(19, 10.4), (24, 11), (25, 16), (24, 21), (19, 21.6)]), GOLD, "bevel", bevel=1.6, bias=.3)
    g.part(g.ell(26, 16, 3.4), GOLD, "round", bias=.5)
    for s in (-1, 1):
        g.part(g.limb([(27, 16 + s * 2), (30, 16 + s * 5), (31.6, 16 + s * 2.4)], [2, 1.8, .8]), GOLD, "round", bias=.3)
    g.dots([(10, 12), (11, 12)], "#ffffff")
    return g.image()


def mummy_wrap(f):
    """A length of bandage, whipping."""
    g = cell()
    pts = [(x, 16 + math.sin(x * .36 - f * 2.09) * 4.2 * (1 - x / 44)) for x in range(0, 27, 3)]
    g.part(g.limb([(x - 1, y + 3.4) for x, y in pts], [2] + [4.6] * 8), CLOTH, "round", bias=-1)
    g.part(g.limb(pts, [2, 4, 5.4, 6, 6, 6, 6.6, 7, 7]), CLOTH, "round", bias=.2)
    for x, y in pts[1::2]:
        g.crease([(x - 1, y - 3), (x + 1.6, y + 3)], -1, smooth=False)
    g.part(g.poly([(20, 9.6), (28, 10), (31.6, 16), (28, 22), (20, 22.4)], smooth=True), CLOTH, "round", bias=.6)
    g.dots([(27, 14), (28, 14), (27, 15)], "#28d8c8")
    return g.image()


def sun_spear(f):
    return lance(f, GOLD, BLUE, 5.8, True, ("#fff0a0", "#f0bc44"))


def sun_wheel(f):
    """The sun between two wings' worth of rays (SPIN)."""
    g = cell()
    for k in range(12):
        P = along(16, 16, k * 30)
        g.part(g.poly([P(8, -2.2), P(15.6 - (k + f) % 3 * 1.4, 0), P(8, 2.2)]), (GOLD, FIRE)[k % 2], "bevel", bevel=1, bias=.4)
    g.part(g.ell(16, 16, 10), GOLD, "round", bias=0)
    g.part(g.ell(16, 16, 6.8), FIRE, "round", bias=.5)
    g.part(g.ell(15, 15, 3.4), FIRE, "round", bias=2, line=False, shadow=False)
    return g.image()


def lapis_ankh(f):
    g = cell()
    streaks(g, f, ("#7cc8ff", "#f0bc44"), 2, 5, 5, 4)
    g.part(g.limb([(3, 16), (20, 16)], 5, smooth=False), GOLD, "round", bias=.2)
    g.part(g.limb([(15, 6), (15, 26)], 5, smooth=False), GOLD, "round", bias=.3)
    g.part(g.ring(24, 16, 5.6, 4), GOLD, "round", bias=.5)
    for x, y in ((6, 16), (11, 16), (15, 9), (15, 23)):
        g.part(g.ell(x, y, 1.6), BLUE, "round", bias=.8, shadow=False)
    g.part(g.ell(24, 16, 3.2), AZURE, "round", bias=(.2, .9, .4)[f])
    return g.image()


def sand_swirl(f):
    g = cell()
    for k in range(5):
        x = 5 + k * 5.4
        h = 3 + k * 2.7
        o = math.sin(f * 2.09 + k * 1.3) * 1.2
        g.part(g.ell(x, 16 + o, 2.8 + k * .5, h), SAND, "round", bias=-.5 + k * .24)
        g.crease([(x - 1, 16 + o - h * .7), (x + 1.4, 16 + o), (x - 1, 16 + o + h * .7)], -1)
    for x, y in ((4, 6 + f), (10, 27 - f), (17, 3 + f), (24, 30 - f)):
        g.dots([(x, y), (x + 1, y)], "#fce8b8")
    return g.image()


def scorpion_sting(f):
    """The end of a tail, a bead of venom on it."""
    g = cell()
    for k, (x, y, r) in enumerate(((3.4, 21, 3), (8.4, 18, 3.8), (14, 15.6, 4.6))):
        g.part(g.ell(x, y + (f == 1) * (.6 - k * .3), r), BRONZE, "round", bias=-.2 + k * .2)
    g.part(g.ell(21, 14.4, 6.4, 5.6), BRONZE, "round", bias=.5)
    g.part(g.limb([(23, 11), (28, 12), (31, 18)], [5.4, 3.6, .8]), DARK, "round", bias=1.2)
    g.part(g.ell(30, 21 + (0, 1, 2)[f], 1.9, 2.4), TOXIC, "round", bias=.8)
    g.dots([(18, 12), (19, 11)], "#fff4d0")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Bonefields


def bone_shard(f):
    g = cell()
    streaks(g, f, ("#e82848", "#ffd0cc"), 3, 7, 4)
    g.part(g.poly([(3, 12), (7, 9), (10, 11.6), (20, 10), (31.6, 15), (22, 19.4), (11, 20.4), (8, 24), (4, 22), (5, 17)]), BONE, "bevel", bevel=3, bias=.4)
    g.part(g.poly([(4, 13), (7, 10), (9, 16), (7, 22), (4, 21), (5.4, 17)]), RED, "bevel", bevel=1.4, bias=.1, line=False, shadow=False)
    g.crease([(11, 17), (24, 15.4)], -1, smooth=False)
    g.stroke([(13, 12.6), (22, 11.8)], "#ffffff", smooth=False)
    return g.image()


def skullfire(f):
    """A skull wreathed in its own fire."""
    g = cell()
    tail(g, f, RED, 19, 16, 19, 11, 4, -.4)
    tail(g, f + 1, FIRE, 19, 15, 16, 9, 3, .2)
    for k in range(3):
        h = 5 + (k + f) % 3 * 1.6
        g.part(g.poly([(13 + k * 4, 10), (13 + k * 4 - 1, 9 - h), (18 + k * 4, 9)]), FIRE, "flat", bias=(0, .8, 0)[k], line=False, shadow=False)
    skull(g, 21, 17, 1.12, BONE, "#ffbc34", (0, 1.4, .6)[f])
    return g.image()


def blood_flame(f):
    return fireball(f, RUBY, CRIMSON, 7.6, 22)


def cult_fire(f):
    """Fire with a dark heart."""
    def heart(g, x, y, f):
        g.part(g.ell(x, y, 5, 5), DARK, "round", bias=-.6)
        g.part(g.poly([along(x, y, 90 + k * 144)(4, 0) for k in range(5)]), RUBY, "flat", bias=1, line=False, shadow=False)
    return fireball(f, FIRE, RED, 9.2, 21, heart, 4)


def shrine_sigil(f):
    """The Shrine's mark burnt on the air: horns and a circle (SPIN)."""
    g = cell()
    g.part(g.ring(16, 16, 9, 4), RED, "round", bias=(.1, .6, .3)[f])
    for k in range(3):
        P = along(16, 16, k * 120)
        for s in (-1, 1):
            g.part(g.limb([P(8, s * 2), P(12, s * 4.4), P(15.4, s * 2.6)], [3.4, 2.6, .8]), BONE, "round", bias=.4)
    g.part(g.ell(16, 16, 4.6), FIRE, "round", bias=.6)
    g.part(g.ell(16, 16, 1.6, 3.4), DARK, "flat", bias=-1, line=False, shadow=False)
    return g.image()


def marrow_spike(f):
    g = cell()
    streaks(g, f, ("#e82848", "#980a28"), 2, 6, 6, 4)
    for k, x in enumerate((4, 10, 16)):
        for s in (-1, 1):
            g.part(g.poly([(x + 5, 16), (x - 2, 16 + s * (8 - k)), (x + 8, 16 + s * 2)]), BONE, "bevel", bevel=1.2, bias=.2 - .6 * (s > 0))
    g.part(g.poly([(3, 16), (8, 12.4), (20, 11.6), (31.8, 16), (20, 20.4), (8, 19.6)]), RED, "round", bias=.5)
    g.stroke([(12, 14), (25, 14.6)], "#ffd4bc", smooth=False)
    return g.image()


def _bone(g, x, y, deg, ln, w, mat=BONE):
    P = along(x, y, deg)
    for u in (-ln / 2, ln / 2):
        for v in (-1, 1):
            g.part(g.ell(*P(u * 1.04, v * w * .66), w * .74), mat, "round", bias=.2)
    g.part(g.limb([P(-ln / 2, 0), P(ln / 2, 0)], w, smooth=False), mat, "round", bias=.4)


def thrown_bone(f):
    g = cell()
    _bone(g, 16, 16, 50, 21, 6)
    g.crease([(12, 19), (20, 13)], (-1, 1, -1)[f], smooth=False)
    g.dots([(10, 16), (11, 15), (23, 5), (24, 5)], "#ffffff")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Jade Garden


def stone_lotus(f):
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45)
        g.part(g.poly([P(3, -4), P(10, -4.4), P(15.4, 0), P(10, 4.4), P(3, 4)], smooth=True), STONE, "bevel", bevel=2, bias=-.3 + (k % 2) * .4)
    for k in range(8):
        P = along(16, 16, k * 45 + 22)
        g.part(g.poly([P(1, -2.6), P(6, -3), P(10, 0), P(6, 3), P(1, 2.6)], smooth=True), JADE, "bevel", bevel=1.4, bias=.1)
    g.part(g.ell(16, 16, 3.6), GOLD, "round", bias=(.2, .8, .4)[f])
    return g.image()


def oni_fire(f):
    """Fire with an oni's grin in it."""
    def face(g, x, y, f):
        for dx in (-3, 3):
            g.part(g.poly([(x + dx - 2, y - 3.6), (x + dx + 2, y - 2), (x + dx + 1, y)]), DARK, "flat", bias=-1, line=False, shadow=False)
        g.part(g.poly([(x - 5, y + 2), (x + 5, y + 2), (x + 3, y + 6), (x - 3, y + 6)]), DARK, "flat", bias=-1, line=False, shadow=False)
        g.dots([(x - 3, y + 3), (x, y + 3), (x + 3, y + 3), (x - 2, y + 5), (x + 2, y + 5)], "#ffffff")
    return fireball(f, RUBY, RED, 9.4, 20, face, 4)


def foxfire(f):
    """A will-o'-the-wisp with a fox's ears."""
    g = cell()
    tail(g, f, TEAL, 20, 16, 20, 10, 3, .2)
    for s in (-1, 1):
        g.part(g.poly([(17, 16 + s * 5), (13, 16 + s * 13), (23, 16 + s * 9)]), CYAN, "bevel", bevel=1.4, bias=.2)
    g.part(g.ell(21, 16, 8.6), CYAN, "round", bias=.2)
    g.part(g.ell(23, 16, 5.2), CYAN, "round", bias=1.6, line=False, shadow=False)
    for y in (12.6, 18.6):
        g.part(g.ell(24, y + .6, 1.9, 1.1), DARK, "flat", bias=-1, line=False, shadow=False)
    g.px(29, 16, "#0c7490"); g.px(28, 16, "#0c7490")
    return g.image()


def petal_dart(f):
    g = cell()
    for x, y, a in ((5, 8 + f, 40), (8, 25 - f, 130), (2.6, 17, 80)):
        P = along(x, y, a + f * 20)
        g.part(g.poly([P(-3, 0), P(0, -2), P(3.4, 0), P(0, 2)], smooth=True), PINK, "bevel", bevel=.8, bias=.1)
    for s in (-1, 1):
        g.part(g.poly([(8, 16), (13, 16 + s * 8.6), (24, 16 + s * 7), (30, 16)], smooth=True), PINK, "bevel", bevel=2.4, bias=.1 - .4 * (s > 0))
    g.part(g.poly([(7, 16), (16, 11.4), (26, 12.4), (31.8, 16), (26, 19.6), (16, 20.6)], smooth=True), PINK, "round", bias=1)
    g.stroke([(10, 16), (26, 16)], "#d05a90", smooth=False)
    g.dots([(27, 14), (28, 15)], "#ffffff")
    return g.image()


def lantern_flame(f):
    """A paper lantern let go (SPIN)."""
    g = cell()
    g.part(g.poly([(10, 5), (22, 5), (27, 11), (27, 21), (22, 27), (10, 27), (5, 21), (5, 11)], smooth=True), ORANGE, "round", bias=.4)
    for y in (10, 16, 22):
        g.crease([(5, y), (16, y + 1.6), (27, y)], -1)
    g.part(g.ell(16, 16, 5, 6), FIRE, "round", bias=(1.2, 1.8, 1.4)[f], line=False, shadow=False)
    for y in (3.6, 28.4):
        g.part(g.poly([(10, y - 2), (22, y - 2), (22, y + 2), (10, y + 2)]), DARK, "bevel", bevel=1, bias=1.2)
    g.dots([(9, 9), (10, 8)], "#ffffff")
    return g.image()


def war_fan(f):
    """An iron fan, open, the sun painted across it."""
    g = cell()
    c = (3, 16)
    edge = lambda r, a: along(*c, a)(r, 0)
    n = 6
    g.part(g.poly([c] + [edge(28.4 if k % 2 == 0 else 26.4, 34 + k * 112 / (2 * n)) for k in range(2 * n + 1)]), CLOTH, "flat", bias=.8)
    g.part(g.ell(19, 16, 7) & g.poly([c, edge(30, 34), (32, 16), edge(30, 146)]), RED, "flat", bias=.8, line=False, shadow=False)
    for k in range(n):
        m = 34 + (k + .5) * 112 / n
        g.crease([edge(12, m), edge(27, m)], -1, smooth=False)
        g.crease([edge(12, m + 2), edge(27, m + 2)], -1, smooth=False)
    for k in (0, n):
        g.part(g.limb([c, edge(28.6, 34 + k * 112 / n)], [2.4, 2], smooth=False), IRON, "round", bias=.7, shadow=False)
    rim = [edge(27.4, 34 + k * 112 / 14) for k in range(15)]
    g.stroke(rim, ("#bc8420", "#f0bc44", "#ffe898")[f], smooth=False)
    g.part(g.ell(4, 16, 3), GOLD, "round", bias=.4)
    return g.image()


def shuriken(f):
    g = cell()
    for k in range(4):
        P = along(16, 16, k * 90)
        g.part(g.poly([P(2, -5), P(9, -4), P(15.8, 2.4), P(7, 3), P(2, 5)]), STEEL, "bevel", bevel=2.4, bias=.2)
        g.stroke([P(4, -4.4), P(9, -3.2), P(14, 1)], "#ffffff", smooth=False)
    g.part(g.ell(16, 16, 5), RED, "round", bias=.4)
    g.part(g.ell(16, 16, 2), DARK, "flat", bias=-1, line=False, shadow=False)
    glint(g, *along(16, 16, f * 90)(10, 0), 2)
    return g.image()


def jade_shard(f):
    return shard(f, JADE, TEAL, 6.4, 3, True, "#ffffff", ("#58d894", "#b8ffd0"))


def bamboo_leaf(f):
    g = cell()
    for (x, y, a, q, b) in ((9, 20, 120, 13, -.6), (9, 12, 60, 13, -.2), (3, 16, 90, 28, .6)):
        P = along(x, y, a + (f - 1) * 4 * (q < 20))
        g.part(g.poly([P(0, 0), P(q * .36, -q * .17), P(q, 0), P(q * .36, q * .17)], smooth=True), LEAF, "bevel", bevel=2, bias=b)
        g.crease([P(2, 0), P(q * .85, 0)], 1 if b > 0 else -1, smooth=False)
    g.stroke([(12, 13.4), (20, 13.6)], "#ffffff", smooth=False)
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Dragon's Roost, and what sleeps on the hoard


def drakefire(f):
    return fireball(f, FIRE, RED, 8, 22)


def magma_lance(f):
    g = cell()
    tail(g, f, FIRE, 16, 16, 15, 9, 3, 0)
    g.part(g.poly([(8, 9), (17, 7), (24, 10), (31.8, 16), (24, 22), (17, 25), (8, 23), (12, 16)]), STONE, "bevel", bevel=2.6, bias=-1)
    for pts in ([(11, 13), (18, 14), (27, 16)], [(17, 9), (18, 14), (16, 20), (18, 23)]):
        g.stroke(pts, ("#ffbc34", "#fff08c", "#ffbc34")[f], smooth=False)
        g.stroke([(x, y + 1) for x, y in pts], "#fc7c14", smooth=False)
    return g.image()


def ember_wheel(f):
    """Fire chasing its own tail (SPIN)."""
    g = cell()
    for k in range(5):
        P = along(16, 16, k * 72 + f * 10)
        g.part(g.limb([P(5, 0), P(10, -4), P(13, -9), P(10, -13)], [8, 6.4, 4, .8]), FIRE if k % 2 else ORANGE, "round", bias=-.2, line=False, shadow=False)
    g.part(g.ell(16, 16, 7.4), FIRE, "round", bias=.4, line=False)
    g.part(g.ell(16, 16, 4), FIRE, "round", bias=1.8, line=False, shadow=False)
    return g.image()


def obsidian_meteor(f):
    def rock(g, x, y, f):
        g.part(g.poly([(x - 7, y - 4), (x - 2, y - 9), (x + 5, y - 8), (x + 9, y - 2), (x + 8, y + 5), (x + 2, y + 9), (x - 5, y + 7)]), INKY, "bevel", bevel=4, bias=.1)
        g.stroke([(x - 5, y - 2), (x, y - 1), (x + 3, y + 5)], ("#ffbc34", "#fff08c", "#fc7c14")[f], smooth=False)
        g.stroke([(x, y - 1), (x + 4, y - 5)], "#fc7c14", smooth=False)
        g.dots([(x + 1, y - 7), (x + 2, y - 7)], "#ffffff")
    return fireball(f, FIRE, RED, 9.6, 20, rock, 4)


def dragon_wave(f):
    """A wall of flame, licking forward."""
    g = cell()
    for k in range(5):
        y = 4 + k * 6
        q = 9 + (k * 2 + f) % 3 * 3
        g.part(g.poly([(18, y - 3.6), (18 - q, y + (k - 2) * .7), (18, y + 3.6)]), RED, "round", bias=-.1, line=False, shadow=False)
    out = [(16 + math.cos(math.radians(a)) * 14 + ((i + f) % 3 - 1) * 1.2, 16 + math.sin(math.radians(a)) * 15.4) for i, a in enumerate(range(-86, 87, 14))]
    g.part(g.poly(out + [(13, 26), (17, 16), (13, 6)], smooth=False), ORANGE, "round", bias=.4, line=False)
    inn = [(15 + math.cos(math.radians(a)) * 12, 16 + math.sin(math.radians(a)) * 12) for a in range(-70, 71, 14)]
    g.part(g.poly(inn + [(20, 20), (21, 16), (20, 12)]), FIRE, "round", bias=1.3, line=False, shadow=False)
    return g.image()


def dragon_fang(f):
    g = cell()
    tail(g, f, FIRE, 13, 16, 13, 10, 3, .1)
    g.part(g.poly([(6, 9), (15, 7), (25, 10), (31.8, 18), (22, 17.6), (13, 22), (7, 24), (9, 16)], smooth=False), BONE, "round", bias=.5)
    g.part(g.poly([(5, 9), (10, 8), (12, 15), (9, 23.4), (6, 24.4), (8, 16)]), CRIMSON, "bevel", bevel=1.4, bias=.2)
    g.stroke([(14, 9), (22, 10.6), (27, 14)], "#ffffff")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Shattered Kingdom


def _crown(g, x, y, s=1.0, mat=GOLD):
    g.part(g.poly([(x - 6 * s, y + 4 * s), (x - 7 * s, y - 3 * s), (x - 3 * s, y), (x, y - 5.4 * s), (x + 3 * s, y), (x + 7 * s, y - 3 * s), (x + 6 * s, y + 4 * s)]), mat, "bevel", bevel=1.4, bias=.5)


def kings_shield(f):
    return shield(f, VIOLET, GOLD, lambda g, x, y, f: _crown(g, x, y, .9))


def royal_slash(f):
    return slash(f, AMETHYST, "#ffffff", GOLD)


def arcane_lance(f):
    return lance(f, AMETHYST, INKY, 5.6, True, ("#cc94ff", "#f0dcff"))


def _runes_round(c):
    def go(g, x, y, r, f):
        for k in range(6):
            P = along(x, y, k * 60 + f * 20)
            g.dots([P(r - 2, 0), P(r - 3, 1)], c)
    return go


def arcane_orb(f):
    return orb(f, AMETHYST, VIOLET, 9.4, 20, "#ffffff", 18, 3, _runes_round("#f0dcff"))


def gargoyle_stone(f):
    return boulder(f, GREY, None, STONE)


def soul_flame(f):
    return fireball(f, CYAN, TEAL, 8, 22)


def silencing_seal(f):
    """A wax seal over a shut mouth (SPIN)."""
    g = cell()
    for k in range(9):
        g.part(g.ell(*along(16, 16, k * 40 + f * 6)(10.6, 0), 4.4), PLUM, "round", bias=.1, line=False, shadow=False)
    g.part(g.ell(16, 16, 11), PLUM, "round", bias=.2, line=False)
    g.part(g.ring(16, 16, 8.4, 2), AMETHYST, "round", bias=.3)
    for a in (45, 135):
        P = along(16, 16, a)
        g.part(g.limb([P(-6, 0), P(6, 0)], 2.8, smooth=False), GOLD, "round", bias=(.3, .8, .4)[f])
    g.dots([(9, 8), (10, 7)], "#ffffff")
    return g.image()


def spell_page(f):
    """A leaf out of a spell book, the words still lit."""
    g = cell()
    w = (0, 1.4, -1.2)[f]
    streaks(g, f, ("#84bcff", "#e0f4ff"), 3, 7, 6)
    g.part(g.poly([(5, 8 + w), (12, 6), (20, 8 - w), (29, 6), (31, 13), (29, 24), (20, 26 - w), (12, 24), (4, 26 + w), (7, 16)]), CLOTH, "bevel", bevel=2, bias=.4)
    for k, y in enumerate((11, 15, 19)):
        g.stroke([(11, y), (17, y + 1), (25 - k * 2, y)], ("#2448ac", "#4080e8", "#2448ac")[(k + f) % 3], smooth=False)
    g.part(g.ell(25, 19, 2.8), AZURE, "round", bias=.9)
    return g.image()


def crown_light(f):
    """The king's crown, seen from above (SPIN)."""
    g = cell()
    for k in range(6):
        P = along(16, 16, k * 60)
        g.part(g.poly([P(8, -3.4), P(15.4, 0), P(8, 3.4)]), GOLD, "bevel", bevel=1.4, bias=.4)
    g.part(g.ring(16, 16, 8, 4.4), GOLD, "round", bias=.3)
    for k in range(6):
        g.part(g.ell(*along(16, 16, k * 60)(9, 0), 1.9), (RUBY, AZURE)[k % 2], "round", bias=.9 if (k + f) % 3 == 0 else .3, shadow=False)
    g.part(g.ell(16, 16, 3), YELLOW, "round", bias=1.6)
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Golden Hive


def _stinger(f, mat, tip):
    g = cell()
    streaks(g, f, (tuple(mat[4]), "#ffffff"), 2, 6, 7, 4)
    g.part(g.poly([(3, 16), (6, 9.6), (13, 8), (20, 11), (31.8, 16), (20, 21), (13, 24), (6, 22.4)], smooth=False), mat, "round", bias=.3)
    for x in (7, 12, 17):
        h = 8 - abs(x - 11) * .5
        g.part(g.poly([(x, 16 - h), (x + 2.6, 16 - h), (x + 3.4, 16), (x + 2.6, 16 + h), (x, 16 + h), (x + .8, 16)]) & g.poly([(3, 16), (6, 9.6), (13, 8), (20, 11), (31.8, 16), (20, 21), (13, 24), (6, 22.4)]), DARK, "round", bias=.6, line=False, shadow=False)
    g.part(g.poly([(22, 12.4), (31.8, 16), (22, 19.6)]), tip, "bevel", bevel=1.4, bias=.4)
    g.dots([(9, 11), (10, 11), (15, 11)], "#ffffff")
    return g.image()


def gold_stinger(f):
    return _stinger(f, YELLOW, BRONZE)


def red_stinger(f):
    return _stinger(f, ORANGE, RED)


def honey_glob(f):
    return drop(f, S.ramp("#4a2002", "#a4560a", "#e8960c", "#ffc830", "#fff090", "#ffffff"), 9)


def pollen_star(f):
    """A flower gone to pollen (SPIN)."""
    g = cell()
    for k in range(6):
        P = along(16, 16, k * 60)
        g.part(g.ell(*P(9.6, 0), 5.2), (PINK, WHITE)[k % 2], "round", bias=.1)
    g.part(g.ell(16, 16, 6.4), YELLOW, "round", bias=.4)
    for k in range(5):
        g.px(*along(16, 16, k * 72 + f * 24)(3.4, 0), "#92600e")
    for k in range(3):
        g.part(g.ell(*along(16, 16, k * 120 + f * 40 + 30)(14, 0), 1.6), YELLOW, "round", bias=.8)
    return g.image()


def gold_glaive(f):
    return glaive(f, YELLOW, IRON, 3)


def red_glaive(f):
    return glaive(f, RUBY, GOLD, 3)


# ------------------------------------------------------------------------------------------------
# the Thieves' Bazaar


def gold_coin(f):
    """A coin turning over as it flies."""
    g = cell()
    rx = (11.6, 7.6, 3)[f]
    g.part(g.ell(17.4 if f else 16, 16, rx + (1.4 if f else 0), 12.4), BRONZE, "round", bias=-.2)
    g.part(g.ell(16, 16, rx, 12.4), GOLD, "bevel", bevel=2.6, bias=.3)
    if f < 2:
        g.part(g.ell(16, 16, rx * .66, 8), GOLD, "bevel", bevel=1.4, bias=-.4, shadow=False)
        g.part(g.poly([(16, 10), (16 + rx * .4, 16), (16, 22), (16 - rx * .4, 16)]), YELLOW, "bevel", bevel=1.2, bias=.8)
    glint(g, 16 - rx * .6, 8, 2)
    return g.image()


def thiefs_dagger(f):
    g = cell()
    streaks(g, f, ("#ffe898", "#ffffff"), 2, 5, 6, 3)
    g.part(g.limb([(3, 16), (10, 16)], 4.4, smooth=False), PLUM, "round", bias=.4)
    g.part(g.ell(3, 16, 2.6), RUBY, "round", bias=.6)
    g.part(g.poly([(9.4, 8), (12.6, 9), (12.6, 23), (9.4, 24), (11, 16)]), GOLD, "bevel", bevel=1.2, bias=.4)
    g.part(g.poly([(12.4, 11.6), (22, 11), (31.8, 16), (22, 21), (12.4, 20.4)]), GOLD, "flat", bias=.9)
    g.part(g.poly([(12.4, 16.2), (31.8, 16), (22, 21), (12.4, 20.4)]), GOLD, "flat", bias=-.8, line=False, shadow=False)
    g.stroke([(13, 15.5), (28, 15.5)], "#ffffff", smooth=False)
    if f == 1:
        glint(g, 24, 13, 2)
    return g.image()


def gold_burst(f):
    """A fistful of gold, thrown hard."""
    g = cell()
    tail(g, f, FIRE, 18, 16, 18, 11, 4, -.2)
    for x, y, r in ((13, 9, 4.6), (13, 23, 4.6), (18, 16, 7.4), (24, 9.6, 4.8), (25, 21.6, 5), (28, 15.4, 3.6)):
        g.part(g.ell(x, y, r, r * .92), GOLD, "bevel", bevel=1.6, bias=.3)
        g.stroke([(x - r * .4, y - r * .3), (x - r * .4, y + r * .3)], "#ffe898", smooth=False)
    g.part(g.ell(20, 15, 2.6), RUBY, "round", bias=.6)
    glint(g, *((24, 9), (14, 9), (26, 21))[f], 2)
    return g.image()


def bandit_slash(f):
    return slash(f, GOLD, "#ffffff", PLUM)


def molten_gold(f):
    return fireball(f, S.ramp("#5c2c04", "#b8720c", "#f0b01c", "#ffdc50", "#fff8b0", "#ffffff"), ORANGE, 8.4, 21)


def jewel_star(f):
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45)
        g.part(g.poly([P(6, -3), P(15.6 - (k % 2) * 4, 0), P(6, 3)]), GOLD, "bevel", bevel=1.4, bias=.4 - (k % 2) * .5)
    g.part(g.poly([along(16, 16, k * 60)(8, 0) for k in range(6)]), RUBY, "bevel", bevel=3, bias=.4)
    g.part(g.poly([along(16, 16, k * 60)(4, 0) for k in range(6)]), RUBY, "flat", bias=(.6, 1.2, .8)[f], line=False, shadow=False)
    g.dots([(12, 12), (13, 11), (13, 12)], "#ffffff")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Starfall Crater


def astral_mote(f):
    return star(f, AZURE, AMETHYST, 4, 13.6, .32)


def blue_nova(f):
    return star(f, SKY, BLUE, 5, 15, .44, AZURE)


def starlight_shard(f):
    return shard(f, WHITE, AZURE, 5.6, 3, True, "#ffffff", ("#d0f0ff", "#cc94ff"))


def meteor(f):
    def rock(g, x, y, f):
        g.part(g.poly([(x - 6, y - 4), (x - 1, y - 8), (x + 5, y - 7), (x + 8, y - 1), (x + 7, y + 5), (x + 1, y + 8), (x - 5, y + 6)]), STONE, "bevel", bevel=3.6, bias=-.5)
        for dx, dy, r in ((2, -3, 2), (4, 3, 1.6), (-2, 3, 1.4)):
            g.part(g.ell(x + dx, y + dy, r), STONE, "flat", bias=-1.8, line=False, shadow=False)
    return fireball(f, AZURE, VIOLET, 9, 21, rock, 4)


def void_star(f):
    """A hole where a star was (SPIN)."""
    g = cell()
    for k in range(6):
        P = along(16, 16, k * 60)
        g.part(g.poly([P(6, -3.4), P(15.6 - (f == k % 3) * 2, 0), P(6, 3.4)]), AMETHYST, "bevel", bevel=1.6, bias=.3)
    g.part(g.ell(16, 16, 9), VIOLET, "round", bias=.4)
    g.part(g.ell(16, 16, 6.4), DARK, "round", bias=-1)
    for k in range(4):
        g.px(*along(16, 16, k * 90 + f * 30)(4, 0), "#f0dcff")
    g.px(16, 16, "#cc94ff")
    return g.image()


def _ray(f, mat):
    """One colour of the light a prism splits."""
    g = cell()
    for s in (-1, 1):
        g.part(g.poly([(0, 16 + s * (3 + (f + (s > 0)) % 2)), (18, 16 + s * 6), (26, 16 + s * 3), (14, 16)]), mat, "flat", bias=-1.4, line=False, shadow=False)
    g.part(g.poly([(3, 16), (17, 9.4), (31.8, 16), (17, 22.6)]), mat, "flat", bias=.8)
    g.part(g.poly([(3, 16), (31.8, 16), (17, 22.6)]), mat, "flat", bias=-.7, line=False, shadow=False)
    g.part(g.poly([(12, 16), (18, 13), (26, 16), (18, 19)]), mat, "flat", bias=2.4, line=False, shadow=False)
    g.stroke([(8 + f * 3, 13.6), (12 + f * 3, 12)], "#ffffff", smooth=False)
    return g.image()


def white_ray(f):
    return _ray(f, WHITE)


def red_ray(f):
    return _ray(f, RUBY)


def gold_ray(f):
    return _ray(f, YELLOW)


def green_ray(f):
    return _ray(f, JADE)


def violet_ray(f):
    return _ray(f, AMETHYST)


def comet(f):
    return fireball(f, SKY, BLUE, 8.6, 22, None, 4)


def comet_tail(f):
    return bolt(f, SKY, WHITE, 5, 23)


def colossus_star(f):
    """A star out of the Colossus' own chest (SPIN)."""
    g = cell()
    for k in range(4):
        P = along(16, 16, k * 90 + 45)
        g.part(g.poly([P(4, -4), P(13.4, 0), P(4, 4)]), AMETHYST, "bevel", bevel=1.8, bias=.2)
    for k in range(4):
        P = along(16, 16, k * 90)
        g.part(g.poly([P(3, -4.6), P(15.8, 0), P(3, 4.6)]), GOLD, "bevel", bevel=2, bias=.4)
    g.part(g.ell(16, 16, 6.4), NAVY, "round", bias=.4)
    for k in range(4):
        g.px(*along(16, 16, k * 90 + f * 30)(4, 0), "#e0f4ff")
    g.part(g.ell(16, 16, 2.4), WHITE, "round", bias=1)
    return g.image()


def ringed_world(f):
    g = cell()
    g.part(g.ring(16, 16, 15, 3, ry=5.4, a0=180, a1=360), GOLD, "round", bias=-.4)
    g.part(g.ell(16, 16, 10), AZURE, "round", bias=0)
    for y, o in ((11, 0), (16, 2), (21, 1)):
        q = (f * 3 + o * 2) % 8
        g.part(g.ell(10 + q, y, 4, 1.6) & g.ell(16, 16, 9.4), AMETHYST, "flat", bias=.8, line=False, shadow=False)
        g.part(g.ell(20 + q * .5, y + 2, 3, 1.2) & g.ell(16, 16, 9.4), SKY, "flat", bias=.8, line=False, shadow=False)
    g.part(g.ring(16, 16, 15, 3, ry=5.4, a0=0, a1=180), GOLD, "round", bias=.5)
    g.dots([(11, 9), (12, 8), (11, 8)], "#ffffff")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Blightwood

ROT = S.ramp("#1a0a24", "#4c1c5c", "#8c3a9c", "#c46cd0", "#f0b4f4", "#ffffff")


def purple_spore(f):
    """A spore the size of a fist, prickling (SPIN)."""
    g = cell()
    for k in range(9):
        P = along(16, 16, k * 40 + f * 5)
        g.part(g.limb([P(8, 0), P(13.4, 0)], [2.6, 1.8], smooth=False), ROT, "round", bias=-.2)
        g.part(g.ell(*P(13.8, 0), 1.9), TOXIC, "round", bias=.6 if (k + f) % 3 else 1.4)
    g.part(g.ell(16, 16, 9.6), ROT, "round", bias=.2)
    for x, y, r in ((13, 12, 2.4), (20, 15, 2), (14, 20, 1.8)):
        g.part(g.ell(x, y, r), TOXIC, "round", bias=.4)
    return g.image()


def rot_cloud(f):
    return cloud(f, MOSS, None, (TOXIC, ROT, TOXIC, ROT))


def toadstool_spear(f):
    g = cell()
    streaks(g, f, ("#c46cd0", "#f0b4f4"), 2, 5, 8, 3)
    g.part(g.limb([(1, 16), (20, 16)], [2.6, 4]), MUSH, "round", bias=.3)
    g.part(g.poly([(16, 4.6), (20, 5), (26, 10), (31.8, 16), (26, 22), (20, 27), (16, 27.4), (18.6, 16)], smooth=False), ROT, "round", bias=.4)
    for x, y, r in ((21, 10, 2), (25, 16, 2.2), (21, 22, 1.8)):
        g.part(g.ell(x, y, r), MUSH, "round", bias=1, shadow=False)
    g.dots([(19, 7), (20, 7)], "#ffffff")
    return g.image()


def web_spit(f):
    """A net of web, flung (SPIN)."""
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45 + f * 6)
        g.part(g.limb([P(0, 0), P(15 - (k % 2) * 2, 0)], [2.4, 1.4], smooth=False), CLOTH, "round", bias=.6, shadow=False)
    for r in (5.4, 9.6, 13):
        q = [along(16, 16, k * 45 + f * 6)(r - (k % 2) * r * .12, 0) for k in range(8)]
        for k in range(8):
            g.part(g.limb([q[k], q[(k + 1) % 8]], 1.5, smooth=False), CLOTH, "round", bias=.4, shadow=False)
    g.part(g.ell(16, 16, 4), ROT, "round", bias=.6)
    g.px(15, 14, "#ffffff")
    return g.image()


def mushroom_cap(f):
    """A cap flung like a plate (SPIN)."""
    g = cell()
    g.part(g.ell(16, 16, 14.4), TOXIC, "round", bias=-.4)
    for x, y, r in ((10, 9, 3), (20, 8, 2.2), (24, 17, 2.8), (16, 17, 3.4), (9, 20, 2.4), (18, 26, 2.4)):
        g.part(g.ell(x, y, r), MUSH, "round", bias=.8)
    g.dots([(11, 5), (12, 4), (13, 4)], "#ffffff")
    if f == 1:
        glint(g, 16, 16, 2)
    return g.image()


def thorn(f):
    g = cell()
    for x, s in ((8, -1), (13, 1), (18, -1)):
        g.part(g.poly([(x - 2, 16), (x - 5, 16 + s * 9), (x + 5, 16 + s * 2)]), MOSS, "bevel", bevel=1.4, bias=.3 - .4 * (s > 0))
    g.part(g.limb([(1, 17), (9, 15 + f * .5), (18, 16.4), (31.6, 16)], [4, 6.6, 6.4, .8]), LEAF, "round", bias=.3)
    g.stroke([(8, 13.6), (16, 14.4), (24, 15)], "#e0ffb0")
    g.dots([(29, 16), (30, 16)], "#e8ff9c")
    return g.image()


def blight_wave(f):
    """Rot rolling along the ground."""
    g = cell()
    for k in range(5):
        y = 4.4 + k * 5.8
        x = 14 + math.cos((k - 2) * .62) * 11 + ((k + f) % 3 - 1) * .8
        g.part(g.limb([(x - 13, 16 + (y - 16) * .7), (x, y)], [1, 8]), MOSS, "round", bias=-.3)
        g.part(g.ell(x, y, 5, 4.6), TOXIC, "round", bias=.1)
        g.part(g.ell(x - 1, y - 1, 1.6), ROT, "round", bias=.7, shadow=False)
    return g.image()


def blightfire(f):
    return fireball(f, TOXIC, ROT, 8.2, 21)


def sprout_spear(f):
    return lance(f, TOXIC, LEAF, 5.2, True, ("#a8ec3c", "#e8ff9c"))


# ------------------------------------------------------------------------------------------------
# the Frozen Barrow: the Ice Tomb's shots (tools/ice_tomb/shots.py), and the pack's own


def frost_howl(f):
    return wave(f, SKY, 3, [BLUE, SKY, WHITE])


# ------------------------------------------------------------------------------------------------
# the Plaguebound Church


def plague_bite(f):
    """Two rows of teeth, shutting."""
    g = cell()
    o = (4, 2, 0)[f]
    for s in (-1, 1):
        g.part(g.poly([(3, 16 + s * (6 + o)), (12, 16 + s * (10 + o * .8)), (24, 16 + s * (8 + o * .8)), (30, 16 + s * (3 + o)), (22, 16 + s * (3.6 + o)), (12, 16 + s * (4 + o))], smooth=True), TOXIC, "round", bias=-.3)
        for k in range(5):
            x = 7 + k * 5
            g.part(g.poly([(x - 2.4, 16 + s * (5.4 + o)), (x + 2.4, 16 + s * (5 + o)), (x + .8, 16 + s * (o - .4))]), BONE, "bevel", bevel=1, bias=.6 - .4 * (s > 0))
    return g.image()


def acid_drop(f):
    return drop(f, TOXIC, 7.4)


def _flask(g, f, x=16, y=17, r=9.6):
    """A flask, its cork in."""
    g.part(g.poly([(x - 3, 2), (x + 3, 2), (x + 3, 6), (x - 3, 6)]), WOOD, "bevel", bevel=1, bias=.4)
    g.part(g.poly([(x - 3, 5), (x + 3, 5), (x + 3, 11), (x - 3, 11)]), GHOST, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(x, y + 3, r), GHOST, "round", bias=.1)
    g.part(g.ell(x, y + 3, r - 1.8) & g.poly([(0, y + 1 + (f - 1) * 1.4), (32, y + 1 - (f - 1) * 1.4), (32, 32), (0, 32)]), TOXIC, "round", bias=.1, shadow=False)
    for k in range(3):
        g.part(g.ell(x - 4 + k * 4, y + 6 - (k + f) % 3 * 1.6, 1.4), TOXIC, "round", bias=1.4, line=False, shadow=False)
    g.stroke([(x - 6, y - 1), (x - 7, y + 3)], "#ffffff", smooth=False)


def vile_flask(f):
    g = cell()
    _flask(g, f)
    return g.image()


def bell_toll(f):
    return wave(f, GOLD, 3, [BRONZE, GOLD, YELLOW])


def bell_flame(f):
    """A church bell, falling through its own fire."""
    g = cell()
    tail(g, f, FIRE, 14, 16, 14, 10, 3, 0)
    g.part(g.ell(28.4, 16 + (0, 1.6, -1.6)[f], 2.8), IRON, "round", bias=.4)
    g.part(g.poly([(7, 13), (12, 10), (19, 9), (26, 4.6), (28.6, 4.4), (28.6, 27.6), (26, 27.4), (19, 23), (12, 22), (7, 19)]), GOLD, "round", bias=.2)
    g.crease([(24, 6), (24, 26)], -2, smooth=False); g.crease([(18, 10), (18, 22)], -1, smooth=False)
    g.dots([(14, 11), (15, 11), (21, 9)], "#ffffff")
    return g.image()


def leech(f):
    """A leech, thrown, already hungry."""
    g = cell()
    w = (0, 2, -2)[f]
    g.part(g.limb([(1.6, 18 - w), (9, 13 + w), (17, 18 - w * .5), (25, 15.6)], [2, 6, 9, 9]), CRIMSON, "round", bias=.2)
    for x, y in ((8, 13 + w), (12, 15 + w * .4), (17, 18 - w * .5), (21, 16.6)):
        g.crease([(x, y - 4), (x + 1, y + 4)], -1, smooth=False)
    g.part(g.ell(26.4, 15.6, 5, 5.4), FLESH, "round", bias=.3)
    g.part(g.ell(27.6, 15.6, 3, 3.6), DARK, "flat", bias=-1, shadow=False)
    for a in (0, 72, 144, 216, 288):
        g.px(*along(27.4, 15.4, a)(3, 0), "#ffffff")
    g.stroke([(8, 11 + w), (15, 14 - w * .3)], "#ffc4cc")
    return g.image()


def great_toll(f):
    return wave(f, YELLOW, 3, [ORANGE, YELLOW, WHITE], 5.6)


def miasma(f):
    def face(g, x, y, f):
        skull(g, x - .5, y, .82, TOXIC, None, (0, 1, .4)[f])
    return cloud(f, MOSS, face)


def plaguefire(f):
    def beak(g, x, y, f):
        g.part(g.ell(x - 1, y, 5.4), LEATHER, "round", bias=.4)
        g.part(g.poly([(x + 2, y - 3), (x + 9, y + 2.6), (x + 1, y + 4)]), LEATHER, "bevel", bevel=1.4, bias=.6)
        g.part(g.ell(x, y - 1, 2), TOXIC, "round", bias=1.2)
    return fireball(f, TOXIC, LEAF, 9, 20, beak, 4)


def candle_flame(f):
    """A candle's flame that left the candle."""
    g = cell()
    w = (0, 1.4, -1.4)[f]
    g.part(g.poly([(0, 16 + w), (8, 12), (16, 7), (25, 7.4), (30.6, 13), (30.6, 19), (25, 24.6), (16, 25), (8, 20)], smooth=True), ORANGE, "round", bias=.1)
    g.part(g.poly([(7, 16 + w * .5), (14, 12), (21, 10), (28, 13), (28, 19), (21, 22), (14, 20)], smooth=True), FIRE, "round", bias=.9, line=False, shadow=False)
    g.part(g.ell(24, 16, 3.6, 4), AZURE, "round", bias=1, line=False, shadow=False)
    g.dots([(17, 13), (18, 13), (18, 14)], "#ffffff")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Haunted Hollow

PUMPKIN = S.ramp("#4c1604", "#a83c08", "#e87014", "#ffa438", "#ffd88c", "#ffffff")


def _sickle(g, f, big):
    """A curved blade on a haft (SPIN)."""
    r = 14.6 if big else 12
    g.part(g.limb([(7, 30), (13, 20), (18, 9)] if big else [(8, 27), (13, 18)], 3.4 if big else 4, smooth=False), WOOD, "round", bias=.3)
    g.part(g.poly([(15, 12), (11, 5), (17, 1.4), (26, 4), (31, 13), (30, 24), (26.4, 14.6), (20, 9.4)] if big else [(11, 19), (9, 9), (16, 2), (25, 4), (30, 12), (29, 21), (24.6, 13), (18, 10), (15, 14)], smooth=False), STEEL, "bevel", bevel=2.8, bias=.4)
    g.stroke([(13, 6), (18, 3), (26, 6), (30, 15)] if big else [(11, 9), (17, 4), (24, 6), (28, 12)], "#ffffff")
    if big:
        g.part(g.ell(16, 10, 2.8), PLUM, "round", bias=.6)
        g.px(15, 9, "#ffb020")
    glint(g, *((26, 6), (18, 4), (29, 16))[f], 1)


def sickle(f):
    g = cell()
    _sickle(g, f, False)
    return g.image()


def reaper_scythe(f):
    g = cell()
    _sickle(g, f, True)
    return g.image()


def bat_screech(f):
    return wave(f, ORANGE, 3, [VIOLET, PUMPKIN, YELLOW])


def bat_shot(f):
    """A little bat, flapping."""
    g = cell()
    b = (-5, 0, 5)[f]
    for s in (-1, 1):
        y = lambda v: 16 + s * v
        g.part(g.poly([(20, y(2)), (17, y(9)), (22 - b * .4, y(15)), (12 - b, y(13)), (11 - b * .5, y(9.4)), (5 - b * .3, y(9)), (9, y(5)), (8, y(2))]), VIOLET, "bevel", bevel=1.4, bias=.2 - .4 * (s > 0))
    g.part(g.ell(17, 16, 7.4, 5), INKY, "round", bias=.9)
    for s in (-1, 1):
        g.part(g.poly([(21, 16 + s * 2), (20, 16 + s * 7), (26, 16 + s * 4)]), INKY, "bevel", bevel=1, bias=1)
    g.part(g.ell(24, 16, 5), INKY, "round", bias=1.2)
    g.dots([(25, 14), (26, 14), (25, 17), (26, 17)], "#ffb020")
    g.dots([(29, 15), (29, 17)], "#ffffff")
    return g.image()


def boo(f):
    """A sheet of a ghost, arms out."""
    g = cell()
    w = (0, 1.6, -1.4)[f]
    g.part(g.poly([(1, 8 + w), (8, 10), (14, 6), (22, 4.6), (30, 9), (31.4, 16), (30, 23), (22, 27.4), (14, 26), (8, 22), (1, 24 - w), (5, 20), (0, 16 + w), (5, 12)], smooth=True), WHITE, "round", bias=-.2)
    for s in (-1, 1):
        g.part(g.limb([(20, 16 + s * 9), (26, 16 + s * 13)], [4.6, 2.6]), WHITE, "round", bias=.2 - .5 * (s > 0))
    g.part(g.ell(22, 12.6, 2, 3), DARK, "flat", bias=-1, line=False, shadow=False)
    g.part(g.ell(22, 19.4, 2, 3), DARK, "flat", bias=-1, line=False, shadow=False)
    g.part(g.ell(27.4, 16, 2 + (f == 1) * .6, 2.6), PLUM, "flat", bias=-1, line=False, shadow=False)
    return g.image()


def _jack(g, x, y, r, f):
    """A carved pumpkin's face, the light inside it flickering."""
    for dx, b in ((-r * .62, -.5), (r * .62, -.4), (0, .1)):
        g.part(g.ell(x + dx, y, r * .56, r * .86), PUMPKIN, "round", bias=b, shadow=False)
    hot = ("#ffd84c", "#fff8a0", "#ffb020")[f]
    q = max(1, round(r / 9))
    ink = "#3a0c04"
    for s in (-1, 1):
        ex, ey = x + s * r * .42, y - r * .22
        for k in range(q + 4):      # eyes: triangles, lit from under
            g.stroke([(ex - k, ey - q - 1 + k), (ex + k, ey - q - 1 + k)], ink, smooth=False)
        for k in range(1, q + 2):
            g.stroke([(ex - k, ey - q + k), (ex + k, ey - q + k)], hot, smooth=False)
    n = 7 if r > 11 else 5
    for k in range(n):
        u = (k - (n - 1) / 2) / ((n - 1) / 2)
        mx, my = x + u * r * .66, y + r * .42 - abs(u) * r * .16
        w = max(1, int(r * .66 * 2 / n))
        for i in range(w):
            g.px(mx - w / 2 + i, my - 1, ink)
            g.px(mx - w / 2 + i, my, hot)
            g.px(mx - w / 2 + i, my + 1, hot if k % 2 == 0 else ink)
            g.px(mx - w / 2 + i, my + 2, ink)


def jack_shot(f):
    """A jack-o'-lantern, thrown (SPIN)."""
    g = cell()
    g.part(g.limb([(16, 8), (19, 2)], [4.4, 3]), MOSS, "round", bias=.4)
    _jack(g, 16, 18, 13.6, f)
    return g.image()


def witchlight(f):
    return fireball(f, TOXIC, VIOLET, 8.4, 21)


def witch_orb(f):
    return orb(f, MAGENTA, VIOLET, 9.6, 20, "#ffffff", 18, 3, _runes_round("#ffd0f0"))


def candy(f):
    """A sweet in its wrapper: don't (SPIN)."""
    g = cell()
    for s in (-1, 1):
        P = along(16, 16, 90 * s + 0)
        g.part(g.poly([P(6, -2.4), P(15, -7.4), P(13, 0), P(15.4, 6.8), P(6, 2.4)]), (MAGENTA, ORANGE)[f == 1], "bevel", bevel=1.6, bias=.4 - .3 * (s > 0))
    g.part(g.ell(16, 16, 8.4), MAGENTA, "round", bias=.2)
    for k in range(3):
        P = along(16, 16, k * 120 + f * 20)
        g.part(g.poly([P(0, 0), P(4, 3), P(8.2, 2), P(8, -3), P(4, -1)], smooth=True) & g.ell(16, 16, 8), WHITE, "round", bias=.3, line=False, shadow=False)
    g.dots([(12, 11), (13, 11)], "#ffffff")
    return g.image()


def pumpkin_blast(f):
    def face(g, x, y, f):
        _jack(g, x - 1, y, 10, f)
    return fireball(f, FIRE, PUMPKIN, 10, 20, face, 4)


def lantern_breath(f):
    """What comes out when it opens its mouth (SPIN)."""
    g = cell()
    for k in range(4):
        P = along(16, 16, k * 90 + f * 10)
        g.part(g.limb([P(2, 2), P(8, 4), P(12, 1), P(14.4, -6)], [9, 7.4, 5, .8]), PUMPKIN, "round", bias=-.2, line=False, shadow=False)
    for k in range(4):
        P = along(16, 16, k * 90 + 30 + f * 10)
        g.part(g.limb([P(1, 0), P(6, 2), P(10, -2)], [7, 5, .8]), FIRE, "round", bias=.7, line=False, shadow=False)
    g.part(g.ell(16, 16, 3.6), FIRE, "round", bias=2.2, line=False, shadow=False)
    return g.image()


def pumpkin_wave(f):
    """Its grin, on its way to you."""
    g = cell()
    out = [(14 + math.cos(math.radians(a)) * 16, 16 + math.sin(math.radians(a)) * 15.2) for a in range(-88, 89, 11)]
    inn = [(5 + math.cos(math.radians(a)) * 15, 16 + math.sin(math.radians(a)) * 12.6) for a in range(77, -78, -11)]
    for y in (6, 16, 26):
        q = 7 + (int(y) + f) % 3 * 3
        g.part(g.poly([(19, y - 3), (19 - q, y), (19, y + 3)]), VIOLET, "flat", bias=0, line=False, shadow=False)
    g.part(g.poly(out + inn), PUMPKIN, "bevel", bevel=4, bias=.2)
    for a in (-58, -29, 0, 29, 58):
        x, y = 11 + math.cos(math.radians(a)) * 15.4, 16 + math.sin(math.radians(a)) * 13.6
        g.part(g.poly([(x - 3, y - 2.4), (x + 2.6, y), (x - 3, y + 2.4)]), YELLOW, "flat", bias=(.8, 1.8, 1)[f], line=False, shadow=False)
    return g.image()


# ------------------------------------------------------------------------------------------------
# the Primeval Jungle


def raptor_claw(f):
    return claw(f, BONE)


def raptor_quill(f):
    return feather(f, LEAF, BONE, YELLOW)


def tail_spike(f):
    """A tail's bony club, swung."""
    g = cell()
    streaks(g, f, ("#a8ba5c", "#e0e8a0"), 3, 7, 7)
    for a in (20, 62, 118, 160):
        P = along(18, 16, a)
        g.part(g.poly([P(5, -3.6), P(14.6, 0), P(5, 3.6)]), BONE, "bevel", bevel=1.2, bias=.7 - .6 * (a > 90))
    g.part(g.limb([(3, 16), (12, 16)], [4, 8]), MOSS, "round", bias=-.1)
    g.part(g.ell(18.6, 16, 6.6, 8), MOSS, "round", bias=.3)
    g.dots([(16, 11), (17, 10), (18, 10)], "#ffffff")
    return g.image()


def old_bone(f):
    g = cell()
    _bone(g, 16, 16, 50, 21, 6.4, SAND)
    g.part(g.ell(12, 19, 2.6, 1.8, -40), LEAF, "round", bias=(.1, .5, .2)[f])
    g.crease([(14, 18), (17, 17), (20, 13)], -2, smooth=False)
    g.dots([(10, 16), (23, 5)], "#ffffff")
    return g.image()


def ptero_feather(f):
    return feather(f, CORAL, BONE, CYAN)


def tyrant_roar(f):
    return wave(f, RED, 3, [CRIMSON, RED, ORANGE], 5.2)


def moss_boulder(f):
    g = cell()
    out = [(9, 3), (20, 1.4), (29, 7), (31, 17), (26, 27), (15, 31), (5, 26), (1.4, 14)]
    g.part(g.poly(out), STONE, "bevel", bevel=6, bias=-.2)
    g.part(g.poly([(8, 4), (20, 2), (27, 6), (23, 11), (19, 9), (15, 14), (10, 11), (5, 14), (3, 12)]), MOSS, "bevel", bevel=2, bias=.6, shadow=False)
    g.part(g.ell(20, 22, 4, 3), MOSS, "round", bias=.3)
    g.crease([(15, 14), (17, 19), (13, 26)], -2, smooth=False); g.crease([(23, 11), (28, 18)], -2, smooth=False)
    g.dots([(11, 6), (12, 6)], ("#e0e8a0", "#ffffff", "#e0e8a0")[f])
    return g.image()


def fern_blade(f):
    """A fern's frond, edged like a saw (SPIN)."""
    g = cell()
    for k in range(6):
        x = 6 + k * 4
        ln = 10 - abs(k - 1.6) * 1.9
        for s in (-1, 1):
            g.part(g.poly([(x, 16), (x - 4 + (f == 1) * .6, 16 + s * ln), (x + 4, 16 + s * 1)]), LEAF, "bevel", bevel=1.4, bias=.4 - .7 * (s > 0), shadow=False)
    g.part(g.limb([(1, 16), (18, 16), (31.4, 16)], [3, 2.6, .8]), LEAF, "round", bias=1, shadow=False)
    return g.image()


KAIJU = S.ramp("#041c3c", "#0a50a0", "#149cec", "#54dcff", "#c8fbff", "#ffffff")


def atomic_wave(f):
    """The Kaiju's breath: a wall of blue light with lightning running down it."""
    g = cell()
    img = [(12 + math.cos(math.radians(a)) * 18, 16 + math.sin(math.radians(a)) * 15.4) for a in range(-86, 87, 11)]
    back = [(3 + math.cos(math.radians(a)) * 15, 16 + math.sin(math.radians(a)) * 13) for a in range(77, -78, -11)]
    for k in range(4):
        y = 5 + k * 7.2
        q = 9 + (k + f) % 3 * 3
        g.part(g.poly([(17, y - 3), (17 - q, y), (17, y + 3)]), KAIJU, "flat", bias=-1.6, line=False, shadow=False)
    g.part(g.poly(img + back), KAIJU, "bevel", bevel=5, bias=.3)
    pts = [(22, 3), (25, 8), (22, 12), (27, 16), (23, 20), (26, 24), (21, 29)]
    g.stroke([(x + (f - 1) * ((i % 2) * 2 - 1), y) for i, (x, y) in enumerate(pts)], "#ffffff", smooth=False)
    return g.image()


def kaiju_rock(f):
    return boulder(f, STONE, ("#149cec", "#c8fbff"), NAVY)


def atomic_star(f):
    return star(f, KAIJU, BLUE, 6, 15, .5, WHITE)


# ------------------------------------------------------------------------------------------------
# the camps


def _note(g, x, y, s, mat, flag=True):
    g.part(g.ell(x, y, 4.6 * s, 3.6 * s, -20), mat, "round", bias=.3)
    g.part(g.limb([(x + 3.6 * s, y), (x + 3.6 * s, y - 15 * s)], 2.4 * s, smooth=False), mat, "round", bias=.6)
    if flag:
        g.part(g.poly([(x + 3 * s, y - 16 * s), (x + 10 * s, y - 11 * s), (x + 9 * s, y - 5 * s), (x + 4 * s, y - 10 * s)]), mat, "bevel", bevel=1.2, bias=.3)


def piano_note(f):
    g = cell()
    streaks(g, f, ("#b88cff", "#ecdcff"), 2, 7, 7, 4)
    _note(g, 14, 24 - (f == 1), 1.3, INKY)
    g.stroke([(12, 21), (15, 20)], "#ecdcff", smooth=False)
    g.stroke([(19, 9), (19, 18)], "#b88cff", smooth=False)
    return g.image()


def piano_chord(f):
    g = cell()
    b = (0, -1, 1)[f]
    _note(g, 8, 25 + b, 1.2, CRIMSON, False)
    _note(g, 23, 22 + b, 1.2, CRIMSON, False)
    g.part(g.poly([(11, 5 + b), (28.6, 2 + b), (28.6, 7 + b), (11, 10 + b)]), CRIMSON, "bevel", bevel=1.4, bias=.6)
    g.part(g.poly([(11, 12 + b), (28.6, 9 + b), (28.6, 11.6 + b), (11, 14.6 + b)]), CRIMSON, "bevel", bevel=1, bias=.4)
    g.stroke([(12, 6 + b), (27, 3.6 + b)], "#ffffff", smooth=False)
    return g.image()


ALE = S.ramp("#3c1c04", "#8c4c0c", "#d08a1c", "#f4bc48", "#ffe8a0", "#ffffff")


def ale_wave(f):
    """A tide of ale with its head on."""
    g = cell()
    out = [(13 + math.cos(math.radians(a)) * 14, 16 + math.sin(math.radians(a)) * 14.6) for a in range(-86, 87, 11)]
    g.part(g.poly(out + [(8, 27), (14, 16), (8, 5)]), ALE, "round", bias=.1)
    for k in range(7):
        a = math.radians(-78 + k * 26)
        g.part(g.ell(14.6 + math.cos(a) * 14, 16 + math.sin(a) * 13, 3.4 + (k + f) % 3 * .6), WHITE, "round", bias=.5, shadow=False)
    for x, y in ((16, 10 + f), (19, 18 - f), (15, 22 + f)):
        g.part(g.ell(x, y, 1.3), ALE, "round", bias=1.6, shadow=False)
    return g.image()


def ale_bottle(f):
    """A bottle, end over end (SPIN)."""
    g = cell()
    P = along(16, 17, 45)
    g.part(g.poly([P(-14, -5.6), P(2, -5.6), P(6, -2.6), P(13, -2.4), P(13, 2.4), P(6, 2.6), P(2, 5.6), P(-14, 5.6)]), LEAF, "round", bias=.1)
    g.part(g.poly([P(-10, -5.6), P(-1, -5.6), P(-1, 5.6), P(-10, 5.6)]), CLOTH, "bevel", bevel=1, bias=.3)
    g.part(g.ell(*P(-5.4, 0), 3), RED, "round", bias=.4)
    g.part(g.poly([P(12, -3), P(15.4, -3), P(15.4, 3), P(12, 3)]), WOOD, "bevel", bevel=1, bias=.4)
    g.stroke([P(-13, -3.8), P(1, -3.8)], "#e0ffb0", smooth=False)
    if f == 1:
        glint(g, *P(4, -2), 2)
    return g.image()


def steel_slash(f):
    return slash(f, STEEL, "#ffffff", GREY)


def wolf_claw(f):
    return claw(f, STEEL)


def wolf_fang(f):
    """A great fang, tumbling (SPIN)."""
    g = cell()
    g.part(g.poly([(6, 6), (14, 3), (22, 7), (28, 16), (29.6, 29), (20, 24), (11, 18), (5, 13)], smooth=False), BONE, "round", bias=.4)
    g.part(g.poly([(5, 6), (10, 2.6), (16, 3), (13, 10), (7, 14.6), (3.6, 11)]), FLESH, "round", bias=.1)
    g.stroke([(17, 7), (23, 12), (26, 19)], "#ffffff")
    if f == 1:
        glint(g, 22, 12, 2)
    return g.image()


def howl(f):
    return wave(f, GREY, 3, [GREY, STONE, WHITE])


def chain_scythe(f):
    g = cell()
    for k in range(4):
        g.part(g.ring(3 + k * 4, 16 + math.sin(f * 2 + k) * 1.2, 2.2, 1.7), IRON, "round", bias=.6)
    g.part(g.poly([(15, 12), (17, 4), (25, 2.6), (30.6, 9), (31.4, 20), (27, 13), (21, 11), (19, 18), (21, 23), (15, 20)]), STEEL, "bevel", bevel=2.6, bias=.4)
    g.stroke([(18, 5), (25, 4), (29.6, 11)], "#ffffff")
    g.dots([(29, 15), (30, 17)], "#e82848")
    return g.image()


def tiger_claw(f):
    return claw(f, ORANGE, "#fff0c0")


def basilisk_spit(f):
    return drop(f, LEAF, 8.2, ((24, 17), (15, 19)))


def rainbow_shard(f):
    """A length of a unicorn's horn, every colour in it."""
    g = cell()
    for k, m in enumerate((RUBY, ORANGE, YELLOW, JADE, AZURE, AMETHYST)):
        y = 9 + k * 2.5
        g.part(g.limb([(12, 16 + (y - 15.3) * .8), (1 + (k + f) % 3 * 2, y)], [3, 1.6], smooth=False), m, "round", bias=.5, line=False, shadow=False)
    g.part(g.poly([(8, 10), (31.8, 16), (8, 22)]), WHITE, "round", bias=.2)
    for x in (11, 16, 21):
        h = 6.4 - (x - 8) * .27
        g.crease([(x, 16 - h), (x + 3, 16 + h)], -2, smooth=False)
    g.stroke([(10, 12), (24, 14.6)], "#ffffff", smooth=False)
    return g.image()


def parrot_feather(f):
    return feather(f, RED, BONE, AZURE)


def false_blade(f):
    """A golden sword with an eye where no sword should have one."""
    g = cell()
    streaks(g, f, ("#ffe898", "#b88cff"), 2, 4, 7, 3)
    g.part(g.limb([(1, 16), (8, 16)], 4, smooth=False), VIOLET, "round", bias=.4)
    g.part(g.poly([(12, 11), (24, 10.4), (31.8, 16), (24, 21.6), (12, 21)]), GOLD, "flat", bias=.8)
    g.part(g.poly([(12, 16.2), (31.8, 16), (24, 21.6), (12, 21)]), GOLD, "flat", bias=-.8, line=False, shadow=False)
    g.part(g.poly([(8, 5), (13, 9), (13, 23), (8, 27), (10, 16)]), GOLD, "bevel", bevel=1.4, bias=.2)
    g.part(g.ell(12, 16, 4), SCLERA, "round", bias=.3)
    g.part(g.ell(13, 16, 1.3, 2.8), DARK, "flat", bias=-1, line=False, shadow=False)
    g.stroke([(18, 15.5), (29, 15.5)], "#ffffff", smooth=False)
    return g.image()


def false_star(f):
    return star(f, AMETHYST, GOLD, 4, 14.8, .36, RUBY)


def gold_slash(f):
    return slash(f, GOLD, "#ffffff", VIOLET)


def rebel_shield(f):
    def fist(g, x, y, f):
        g.part(g.poly([(x - 4, y - 5), (x + 4, y - 5), (x + 5, y + 1), (x + 2, y + 7), (x - 3, y + 7), (x - 5, y + 1)]), CLOTH, "bevel", bevel=1.4, bias=.2)
        for k in range(3):
            g.crease([(x - 2 + k * 2, y - 5), (x - 2 + k * 2, y - 1)], -2, smooth=False)
    return shield(f, RED, IRON, fist)


def rocket(f):
    g = cell()
    tail(g, f, FIRE, 10, 16, 10, 8, 3, .4)
    for s in (-1, 1):
        g.part(g.poly([(13, 16 + s * 3), (6, 16 + s * 11), (11, 16 + s * 10.6), (18, 16 + s * 4)]), RED, "bevel", bevel=1.4, bias=.3 - .7 * (s > 0))
    g.part(g.poly([(8, 11), (22, 11), (22, 21), (8, 21)]), STEEL, "round", bias=0)
    g.part(g.poly([(21, 10.6), (27, 12), (31.8, 16), (27, 20), (21, 21.4)], smooth=False), RED, "round", bias=.4)
    g.crease([(12, 11), (12, 21)], -2, smooth=False)
    g.part(g.ell(17, 16, 2.2), DARK, "round", bias=1.2)
    g.stroke([(10, 12.6), (20, 12.6)], "#ffffff", smooth=False)
    return g.image()


def blue_tracer(f):
    return bolt(f, AZURE, SKY, 4.8, 23)


def barbed_arrow(f):
    return arrow(f, IRON, WOOD, RED, ("#c8d4e2",), 7)


def brood_spike(f):
    g = cell()
    g.part(g.limb([(2, 21), (8, 17), (14, 16)], [2, 5, 8]), MOSS, "round", bias=0)
    g.part(g.limb([(10, 16), (20, 14.6), (31.4, 18)], [10, 7, .8]), PLUM, "round", bias=.4)
    for x, s in ((12, -1), (17, -1), (14, 1)):
        g.part(g.poly([(x - 1, 16 + s * 3), (x - 5, 16 + s * 10), (x + 4, 16 + s * 3)]), PLUM, "bevel", bevel=1, bias=.4 - .6 * (s > 0))
    g.dots([(27, 16), (28, 17)], "#e8ff9c" if f == 1 else "#f0c8f0")
    g.stroke([(12, 12.6), (20, 12.4)], "#f0c8f0", smooth=False)
    return g.image()


def brood_goo(f):
    return drop(f, MOSS, 8.8, ((17, 19), (24, 16), (13, 14)))


def larva(f):
    """A fat grub, spat."""
    g = cell()
    w = (0, 1.4, -1.4)[f]
    for k, (x, r) in enumerate(((5, 4), (10.4, 5.6), (16.4, 6.8), (22.4, 6.8))):
        g.part(g.ell(x, 17 + w * (1 if k % 2 else -1), r), MUSH, "round", bias=.1)
    g.part(g.ell(27, 16.4, 4.6), BRONZE, "round", bias=.3)
    g.dots([(28, 14), (29, 14)], "#ffffff")
    for s in (-1, 1):
        g.part(g.poly([(29, 16.4 + s * 2), (32, 16.4 + s * 3.6), (31, 16.4 + s * .6)]), DARK, "flat", bias=1, shadow=False)
    return g.image()


def venom_drop(f):
    return drop(f, JADE, 6.8)


def forge_bolt(f):
    """A bar straight out of the fire."""
    g = cell()
    tail(g, f, FIRE, 13, 16, 13, 8, 3, -.2)
    g.part(g.poly([(5, 10.4), (23, 10.4), (31.8, 16), (23, 21.6), (5, 21.6)]), IRON, "bevel", bevel=3, bias=-.2)
    g.part(g.poly([(14, 11), (23, 11), (31.8, 16), (23, 21), (14, 21), (17, 16)]), FIRE, "bevel", bevel=3, bias=.6, line=False, shadow=False)
    g.stroke([(20, 15.5), (28, 15.5)], "#ffffff", smooth=False)
    for x, y in ((12 + f * 2, 6), (7 + f * 3, 26 - f)):
        g.dots([(x, y), (x + 1, y)], "#ffbc34")
    return g.image()


def molten_slash(f):
    return slash(f, FIRE, "#ffffff", IRON)


def thrown_ember(f):
    return fireball(f, ORANGE, IRON, 8.2, 21)


def sabre_slash(f):
    return slash(f, WHITE, "#ffffff", RED)


def red_shell(f):
    """A shell from the Marshal's guns, painted red."""
    g = cell()
    tail(g, f, FIRE, 9, 16, 9, 10, 3, .3)
    g.part(g.poly([(7, 8), (20, 8), (28, 11), (31.8, 16), (28, 21), (20, 24), (7, 24)]), RED, "round", bias=.2)
    g.part(g.poly([(6, 7.4), (10, 7.4), (10, 24.6), (6, 24.6)]), GOLD, "bevel", bevel=1.2, bias=.2)
    g.part(g.poly([(17, 8), (20, 8), (20, 24), (17, 24)]), GOLD, "bevel", bevel=1, bias=.2, shadow=False)
    g.stroke([(12, 10.6), (16, 10.6)], "#ffffff", smooth=False); g.stroke([(22, 11), (27, 13)], "#ffffff", smooth=False)
    return g.image()


def musket_ball(f):
    return bolt(f, FIRE, GOLD, 5, 21)


def gilded_dart(f):
    return arrow(f, GOLD, VIOLET, GOLD, ("#ffe898",), 6.4)


def magistrates_seal(f):
    """A stamp of office (SPIN)."""
    g = cell()
    q = [along(16, 16, 45 + k * 90)(15.4, 0) for k in range(4)]
    g.part(g.poly(q), GOLD, "bevel", bevel=2.4, bias=.2)
    g.part(g.poly([along(16, 16, 45 + k * 90)(10.6, 0) for k in range(4)]), VIOLET, "bevel", bevel=2, bias=.2)
    g.part(g.limb([(16, 11), (16, 21)], 2, smooth=False), GOLD, "round", bias=.6)
    g.part(g.limb([(11.4, 12.4), (20.6, 12.4)], 2, smooth=False), GOLD, "round", bias=.6)
    for x in (12, 20):
        g.part(g.poly([(x - 2.6, 16), (x + 2.6, 16), (x, 19)]), GOLD, "flat", bias=(1, 1.8, 1.2)[f], shadow=False)
    return g.image()


def dawn_spark(f):
    return star(f, YELLOW, ORANGE, 4, 14.6, .34)


def dusk_bolt(f):
    return shard(f, INKY, VIOLET, 6, 3, True, "#cc94ff", ("#8048dc", "#ecdcff"))


def prophets_star(f):
    return star(f, WHITE, SKY, 6, 15.2, .4, GOLD)


def dawn_orb(f):
    """The sun, whole."""
    def rays(g, x, y, r, f):
        g.stroke([(x - 5, y - 6), (x, y - 8), (x + 5, y - 6)], "#ffffff")
    return orb(f, S.ramp("#7c2c04", "#e87c10", "#ffb828", "#ffe464", "#fffcd0", "#ffffff"), FIRE, 10, 20, "#ffffff", 18, 3, rays)


def dusk_star(f):
    return star(f, INKY, VIOLET, 4, 15, .4, AMETHYST)


# ------------------------------------------------------------------------------------------------
# the gods


def trickster_dagger(f):
    g = cell()
    streaks(g, f, ("#58d894", "#b8ffd0"), 2, 5, 6, 3)
    g.part(g.limb([(2, 16), (10, 16)], 4, smooth=False), JADE, "round", bias=.1)
    g.part(g.limb([(10, 6), (13, 11), (12, 16), (13, 21), (10, 26)], [1.6, 3, 4, 3, 1.6]), GOLD, "round", bias=.4)
    w = [(13, 12), (18, 10.4), (22, 13), (26, 12), (31.8, 16), (26, 19), (22, 21), (18, 19), (13, 20.4)]
    g.part(g.poly(w, smooth=False), GOLD, "bevel", bevel=2.4, bias=.7)
    g.stroke([(14, 15.5), (27, 15.5)], "#ffffff", smooth=False)
    g.part(g.ell(12, 16, 2), JADE, "round", bias=(.6, 1.4, .8)[f])
    return g.image()


def trickster_star(f):
    return star(f, JADE, GOLD, 4, 14.8, .36)


def loki_mask(f):
    """A laughing mask, horned, in green fire."""
    g = cell()
    tail(g, f, JADE, 18, 16, 18, 11, 4, -.2)
    for s in (-1, 1):
        g.part(g.limb([(20, 16 + s * 7), (14, 16 + s * 13), (20, 16 + s * 15.4)], [4.4, 3, .8]), GOLD, "round", bias=.4 - .5 * (s > 0))
    g.part(g.poly([(13, 8), (24, 6), (30, 12), (31, 16), (30, 20), (24, 26), (13, 24), (11, 16)], smooth=True), GOLD, "round", bias=.4)
    for y in (12, 20):
        g.part(g.ell(20, y, 1.6, 2.4), DARK, "flat", bias=-1, line=False, shadow=False)
        g.px(20, y, "#b8ffd0" if f == 1 else "#58d894")
    g.part(g.limb([(24, 10.6), (28, 16), (24, 21.4)], [1.4, 3, 1.4]), DARK, "flat", bias=-1, line=False, shadow=False)
    return g.image()


def serpent_bolt(f):
    g = cell()
    pts = [(x, 16 + math.sin(x * .5 - f * 2.09) * 4 * (1 - x / 40)) for x in range(1, 25, 3)]
    g.part(g.limb(pts, [1.4, 3, 4, 5, 5.4, 5.6, 6, 6]), JADE, "round", bias=.1)
    for x, y in pts[1:7:2]:
        g.dots([(x, y - 1), (x + 1, y - 1)], "#b8ffd0")
    g.part(g.poly([(20, 10.4), (27, 11), (31.8, 16), (27, 21), (20, 21.6), (18, 16)], smooth=True), JADE, "round", bias=.6)
    g.dots([(26, 13), (26, 18)], "#ffd84c"); g.dots([(27, 13), (27, 18)], "#081008")
    return g.image()


def clock_hand(f):
    """The hand of a great clock."""
    g = cell()
    streaks(g, f, ("#7ecbf4", "#ffe898"), 2, 6, 8, 4)
    g.part(g.limb([(8, 16), (24, 16)], 3, smooth=False), GOLD, "round", bias=.2)
    g.part(g.ring(6, 16, 4, 3), GOLD, "round", bias=.4)
    g.part(g.ring(16, 16, 5.4, 3), GOLD, "round", bias=.4)
    g.part(g.ell(16, 16, 3), CYAN, "round", bias=(.4, 1.2, .7)[f])
    g.part(g.poly([(21, 9), (31.8, 16), (21, 23), (24, 16)]), GOLD, "bevel", bevel=2, bias=.6)
    return g.image()


def gear(f):
    g = cell()
    for k in range(8):
        P = along(16, 16, k * 45)
        g.part(g.poly([P(9, -3.2), P(15.2, -2.4), P(15.2, 2.4), P(9, 3.2)]), BRONZE, "bevel", bevel=1.2, bias=.2)
    g.part(g.ell(16, 16, 11), BRONZE, "bevel", bevel=3, bias=.3)
    g.part(g.ring(16, 16, 6.8, 1.6), GOLD, "round", bias=.4)
    g.part(g.ell(16, 16, 4), CYAN, "round", bias=(.2, .9, .5)[f])
    g.dots([(9, 9), (10, 8)], "#ffffff")
    return g.image()


def clock_face(f):
    """A clock, thrown flat; its hands haven't stopped."""
    g = cell()
    g.part(g.ell(16, 16, 15), GOLD, "bevel", bevel=2.4, bias=.2)
    g.part(g.ell(16, 16, 11.4), CLOTH, "bevel", bevel=1.4, bias=.4)
    for k in range(12):
        g.px(*along(15.5, 15.5, k * 30)(9.4, 0), "#744610" if k % 3 else "#2a1406")
    a = f * 120
    g.part(g.limb([(16, 16), along(16, 16, a)(8.6, 0)], [2, 1], smooth=False), DARK, "round", bias=1, shadow=False)
    g.part(g.limb([(16, 16), along(16, 16, 60 + f * 10)(5.6, 0)], [2.4, 1.4], smooth=False), DARK, "round", bias=1, shadow=False)
    g.part(g.ell(16, 16, 1.8), RUBY, "round", bias=.8, shadow=False)
    return g.image()


def storm_drop(f):
    return drop(f, AZURE, 7.4)


def lightning_shot(f):
    """A bolt, forged flat enough to throw."""
    g = cell()
    j = (0, 1.6, -1.4)[f]
    q = [(0, 12 + j), (11, 8), (10, 13), (20, 9 + j), (19, 13.6), (31.8, 16), (18, 23), (20, 18.6), (9, 23 - j), (11, 18)]
    g.part(g.poly(q), YELLOW, "bevel", bevel=2.4, bias=.5)
    g.stroke([(5, 13 + j), (14, 14), (22, 14), (29, 16)], "#ffffff", smooth=False)
    for x, y in ((6, 25 + j), (24, 6 - j), (14, 28)):
        g.stroke([(x, y), (x + 3, y - 1)], "#84bcff", smooth=False)
    return g.image()


def static_burst(f):
    """A knot of static (SPIN)."""
    g = cell()
    for k in range(6):
        P = along(16, 16, k * 60 + f * 14)
        g.part(g.poly([P(2, -2), P(8, -3.4), P(7, 0), P(15.4, -1.4 + (k + f) % 2 * 3), P(8, 3.4), P(6, 1.4), P(2, 2)]), (YELLOW, SKY)[k % 2], "flat", bias=.8)
    g.part(g.ell(16, 16, 5), SKY, "round", bias=1.2)
    g.dots([(15, 15), (16, 15), (15, 16), (16, 16)], "#ffffff")
    return g.image()


def night_star(f):
    return star(f, NAVY, SKY, 5, 15, .44, WHITE)


def sun_wave(f):
    """Sunrise, coming at you."""
    g = cell()
    for k in range(5):
        a = -60 + k * 30
        P = along(6, 16, 90 + a)
        g.part(g.poly([P(14, -3), P(25.6 - (k + f) % 2 * 2, 0), P(14, 3)]), ORANGE, "bevel", bevel=1.4, bias=.4)
    g.part(g.poly([(6 + math.cos(math.radians(a)) * 18, 16 + math.sin(math.radians(a)) * 15) for a in range(-88, 89, 11)] + [(9, 27), (13, 16), (9, 5)]), YELLOW, "round", bias=.5)
    g.stroke([(6 + math.cos(math.radians(a)) * 15.4, 16 + math.sin(math.radians(a)) * 12.6) for a in range(-66, 67, 11)], "#ffffff")
    for y in (8, 16, 24):
        q = 5 + (y // 8 + f) % 3 * 2
        g.stroke([(9, y), (9 - q, y)], "#ffc060", smooth=False)
    return g.image()


def moon_arrow(f):
    return arrow(f, SKY, STEEL, NAVY, ("#c8f0ff", "#ffffff"), 6.6)


def crescent(f):
    """A slip of the moon (it sails on its curve)."""
    g = cell()
    g.part(g.ell(16, 16, 14.4) - g.ell(9, 16, 12.4), SKY, "round", bias=.6)
    for x, y in ((25, 11), (27, 18), (23, 23)):
        g.part(g.ell(x, y, 1.6), SKY, "flat", bias=-.6, line=False, shadow=False)
    for k, (x, y) in enumerate(((8, 10), (4, 17), (9, 22))):
        glint(g, x, y, 2 if (k + f) % 3 == 0 else 1, "#ffffff" if (k + f) % 3 == 0 else "#7ecbf4")
    g.stroke([(24, 5), (28.6, 11), (29, 16)], "#ffffff")
    return g.image()


def broken_chain(f):
    """A link of what once held the wolf."""
    g = cell()
    w = (0, 1.4, -1.4)[f]
    g.part(g.ring(6, 16 + w, 4.4, 3.2, ry=3.4), IRON, "round", bias=.2)
    g.part(g.limb([(9, 16 + w * .5), (17, 16 - w * .5)], 3.6, smooth=False), STEEL, "round", bias=.2)
    g.part(g.ring(23, 16, 7.4, 4.4, ry=5.8, a0=30, a1=330), STEEL, "round", bias=.4)
    g.part(g.poly([(27, 8.4), (31.8, 13.6), (26, 13)]), FIRE, "flat", bias=1.2, shadow=False)
    g.part(g.poly([(27, 23.6), (31.8, 18.4), (26, 19)]), FIRE, "flat", bias=.6, shadow=False)
    g.dots([(18, 11), (19, 10), (20, 10)], "#ffffff")
    return g.image()


# ------------------------------------------------------------------------------------------------
# the list

# the ones that turn as they fly (ms a radian), and those with copies of themselves fading behind
SPIN = {
    cube_star: 180, cube_orb: 200, hypercube: 160, pentagram: 160, blinding_eye: 260, ruin_stone: 150, warlord_flail: 90, pincer: 60,
    kelp_twist: 110, tide_orb: 140, ship_hook: 60, ships_wheel: 130, maelstrom: 130, sun_wheel: 160, shrine_sigil: 140, thrown_bone: 80,
    stone_lotus: 180, lantern_flame: 260, shuriken: 50, ember_wheel: 90, gargoyle_stone: 150, silencing_seal: 220, crown_light: 150,
    pollen_star: 200, gold_glaive: 70, red_glaive: 70, jewel_star: 130, astral_mote: 180, blue_nova: 140, void_star: 170, colossus_star: 130,
    purple_spore: 200, rot_cloud: 340, web_spit: 200, mushroom_cap: 120, vile_flask: 130, miasma: 400, sickle: 60, reaper_scythe: 70,
    jack_shot: 150, candy: 130, lantern_breath: 80, old_bone: 80, moss_boulder: 150, fern_blade: 90, kaiju_rock: 150, atomic_star: 130,
    ale_bottle: 80, wolf_fang: 90, false_star: 130, magistrates_seal: 160, dawn_spark: 150, prophets_star: 130, dusk_star: 160,
    trickster_star: 130, gear: 140, clock_face: 300, static_burst: 110, night_star: 170, raptor_quill: 185, ghost_feather: 185,
    ptero_feather: 120, parrot_feather: 120,
}
GHOSTS = {
    1: (cube_bolt, lattice_bolt, prism_shard, blood_thorn, relic_shard, scarab_shot, bone_shard, marrow_spike, petal_dart, jade_shard,
        bamboo_leaf, dragon_fang, gold_stinger, red_stinger, starlight_shard, thorn, toadstool_spear, sprout_spear, bat_shot, brood_spike,
        rainbow_shard, dusk_bolt, serpent_bolt, forge_bolt, white_ray, red_ray, gold_ray, green_ray, violet_ray, reaper_scythe, pincer,
        shuriken, sickle, gold_glaive, red_glaive, lightning_shot, chain_scythe),
    2: (sentry_slash, cutlass_slash, royal_slash, bandit_slash, steel_slash, gold_slash, molten_slash, sabre_slash, spectral_arrow,
        barbed_arrow, gilded_dart, moon_arrow, sun_spear, arcane_lance, thiefs_dagger, false_blade, trickster_dagger, blue_tracer,
        musket_ball, comet_tail, raptor_claw, wolf_claw, tiger_claw, clock_hand),
}
# seconds a frame: .08 but for these
SLOW = {.12: (hypercube, blinding_eye, ruin_stone, gargoyle_stone, moss_boulder, kaiju_rock, warlord_flail, stone_lotus, silencing_seal,
              rot_cloud, miasma, mushroom_cap, purple_spore, vile_flask, clock_face, gear, ringed_world, jack_shot, pearl, crown_light,
              sun_wheel, magistrates_seal, web_spit, thrown_bone, old_bone, wolf_fang, ale_bottle, lantern_flame)}


def _named():
    import inspect
    seen, out = set(), {}
    for mod in (S.__dict__, globals()):
        fns = [v for v in mod.values() if inspect.isfunction(v) and list(inspect.signature(v).parameters) == ["f"] and v not in seen]
        for fn in sorted(fns, key=lambda v: (v.__module__, v.__code__.co_firstlineno)):
            seen.add(fn)
            out["R2 " + fn.__name__.replace("_", " ").title().replace("Kings ", "King's ").replace("Thiefs ", "Thief's ")
                .replace("Magistrates ", "Magistrate's ").replace("Prophets ", "Prophet's ").replace("Ships ", "Ship's ")] = fn
    return out


# an object's name -> (what draws a frame of it, seconds a frame, copies behind it, its spin or None)
SHOTS = {name: (fn, next((t for t, fns in SLOW.items() if fn in fns), .08), next((n for n, fns in GHOSTS.items() if fn in fns), 0), SPIN.get(fn))
         for name, fn in _named().items()}
