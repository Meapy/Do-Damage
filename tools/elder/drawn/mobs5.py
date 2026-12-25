"""The Elder Shatters, the Elder Lost Halls, the Elder Cultist Hideout and the Elder Void:
everything in them but their bosses."""
import math

from .fourth import CORE, VOID
from .mob import *  # noqa: F401,F403
from .mob import along, Looks, Man, S, W
from .mobs2 import CAPER, MIST, SCORCH, crown, epaul, fiendface, helm, horns
from .mobs4 import RIME, WOLF
from .third import CULT, CULTRED, DUSK, INLAY, KINGROBE, MARBLE, SENT, STATUE

LOOKS = Looks()

# ---- the Shatters: the Forgotten King's castle

VINE = ramp("#06140c", "#123420", "#205a34", "#38884c", "#6cbc6c", "#c4f0a8")
PALADIN = ramp("#0c1020", "#2c3854", "#50648c", "#7c94bc", "#b4c8e4", "#f4f8ff")


def moss(g, pts):
    for x, y, r in pts:
        g.part(g.ell(x, y, r, r * .66), VINE, "round", bias=.1, line=False)


def switch(p):
    """Nobody has thrown it in an age. It would rather you didn't."""
    g, t = fig(), 0; hit = p == 3; floor(g, 24, 15)
    g.part(g.poly([(8, 45.6), (11, 36), (37, 36), (40, 45.6)]), SENT, "bevel", bevel=2.4, bias=0); g.part(g.poly([(13, 37), (15, 8), (24, 3), (33, 8), (35, 37)]), SENT, "bevel", bevel=3, bias=0)
    g.halo(24, 20, 12, "#34b890", 110 + 50 * hit); g.part(g.ell(24, 20, 8.6), INLAY, "round", bias=-.3); g.part(g.ell(24, 20, 6.4), DARK, "flat"); g.part(g.ell(24, 20, 4.4 + .5 * (p % 2)), KINGROBE, "round", bias=1.1, line=False); g.part(g.ell(24, 20, 1.2, 3.4), DARK, "flat", line=False, shadow=False)
    for y in (31, 34):
        g.stroke([(17, y), (31, y)], "#34b890", smooth=False)
    moss(g, [(12, 38, 4), (16, 9, 3.4), (34, 31, 3), (37, 43, 3.4)]); g.crease([(29, 9), (31, 14), (28, 17)], -2, smooth=False)
    return g.image()


def obelisk(p, eye="#34b890", vine=True):
    """The bridge's own guards, stood so long the ivy has them."""
    g = fig(); hit = p == 3; floor(g, 24, 13); g.part(g.poly([(9, 45.6), (12, 39), (36, 39), (39, 45.6)]), SENT, "bevel", bevel=2, bias=-.1)
    g.part(g.poly([(14, 40), (17, 9), (24, 1), (31, 9), (34, 40)]), SENT, "bevel", bevel=3.4, bias=.1); g.stroke([(24, 2), (24.6, 10), (24, 39)], "#ece4d0", 120, smooth=False)
    g.halo(24, 17, 9 + 3 * hit, eye, 120); g.part(g.poly([(19, 17), (24, 12), (29, 17), (24, 22)]), DARK, "flat"); lit(g, 23, 15 - hit, eye, 2, 4 + 2 * hit)
    for i, y in enumerate((26, 30, 34)):
        on = (p + i) % 3 != 0 or hit; g.stroke([(20, y), (23, y - 1), (28, y)], eye, 255 if on else 90, smooth=False)
    if vine:
        g.part(g.limb([(12, 44), (17, 36), (27, 32), (32, 25), (24, 21), (18, 14), (20, 7)], [3, 2.8, 2.6, 2.4, 2.2, 2, .8]), VINE, "round", bias=0)
        for x, y, a in ((18, 34, -40), (28, 30, 50), (31, 23, 60), (21, 18, -50), (17, 11, -30)):
            P = along(x, y, a); g.part(g.poly([P(0, -2.4), P(5, -2), P(7, 0), P(5, 2), P(0, 2.4)], smooth=True), VINE, "bevel", bevel=1, bias=.4)
    return g.image()


def royal_obelisk(p):
    """The three by the throne still have their gold on."""
    g = fig(); hit = p == 3; floor(g, 24, 13); g.halo(24, 20, 21, "#7cb0ff", 90 + 40 * hit); g.part(g.poly([(9, 45.6), (12, 38), (36, 38), (39, 45.6)]), GOLD, "bevel", bevel=2, bias=-.1)
    g.part(g.poly([(14, 39), (17, 10), (24, 2), (31, 10), (34, 39)]), PALADIN, "bevel", bevel=3.4, bias=.1); g.part(g.poly([(17, 10), (24, 1), (31, 10), (24, 14)]), GOLD, "bevel", bevel=1.8, bias=.3)
    g.part(g.poly([(18, 21), (24, 16), (30, 21), (28, 30), (24, 34), (20, 30)]), GOLD, "bevel", bevel=1.6, bias=.1); g.part(g.poly([(20.6, 22), (24, 19), (27.4, 22), (24, 30)]), SKY, "bevel", bevel=1.4, bias=.4 + .3 * (p % 2) + .5 * hit)
    return g.image()


def blobomb(p):
    """The king's kitchens, some centuries on. It's about to go off."""
    g = fig(); w, h = ((18, 26), (19.6, 23), (17, 29), (18, 34))[p]; floor(g, 24, 19); top = 45.4 - h; slime(g, 24, 45.4, w, h, KINGROBE, drips=((-16, 3), (14, 3.6), (4, 3)))
    g.halo(24, top + h * .55, 12, "#fcac24", 130); g.part(g.ell(24, top + h * .56, 7 + (p == 3) * 2), FIRE, "round", bias=.3); eyes(g, 20, top + h * .5, INK, 6, 2, 3)
    for x, y, r in ((13, .6, 1.8), (34, .5, 2.2), (17, .32, 1.6), (31, .78, 1.5)):
        g.part(g.ell(x, top + h * y, r), KINGROBE, "round", bias=1.2, line=False, shadow=False)
    P = along(25, top + 3, 16); g.part(g.limb([P(0, 0), P(5, 1), P(9, -1)], 2), CLOAK_ROPE, "round"); star(g, *P(11, -1), 4.4, FIRE, p * 20, .7)
    return g.image()


CLOAK_ROPE = ramp("#1c1004", "#543410", "#94682c", "#c89c54", "#ecd08c", "#fff4cc")


@large
def firebird(p, ice=False):
    """The Forgotten King's two birds. Neither of them sings."""
    m, w, tip, c = (SKY, RIME, WHITE, "#6cc0ec") if ice else (FIRE, CRIMSON, YELLOW, "#fc7c14"); beak = STEEL if ice else GOLD
    g = big(p == 3); hit = p == 3; t = (0, -1.6, 1.6, -1)[p]; up = (0, 16, -26, 12)[p]; sw = (0, 1.4, -1.4, -3)[p]; g.halo(22, 22 + t, 22, c, 90)
    for i, q in enumerate((-9, 9, -4.6, 4.6, 0)):       # the train, eyed like a peacock's
        ln = (12, 12, 15, 15, 17)[i]; e = (22 + q + sw, 29 + t + ln); g.part(g.limb([(22, 29 + t), (22 + q * .7 + sw * .4, 30 + t + ln * .5), e], [4, 4.4, 2]), (w, m)[i % 2] if i < 4 else m, "round", bias=-.2 + .08 * i)
        g.part(g.poly([(e[0], e[1] - 4), (e[0] + 2.6, e[1]), (e[0], e[1] + 3), (e[0] - 2.6, e[1])]), tip, "bevel", bevel=1, bias=.2); g.px(e[0], e[1], INK)
    for d in (-1, 1):
        sh = (22 + d * 5, 18 + t); a0 = d * (62 - up); E_ = along(*sh, a0)(9, 0)       # the arm, then its feathers fanned off it
        for i in range(7):
            Q = along(sh[0] + (E_[0] - sh[0]) * min(1, i / 3), sh[1] + (E_[1] - sh[1]) * min(1, i / 3), d * (150 - up * .8 - i * 15)); ln = 8 + i * 1.5 + (i > 4) * 1
            g.part(g.poly([Q(0, -2.2), Q(ln * .6, -2.8), Q(ln, 0), Q(ln * .6, 2.6), Q(0, 2.2)]), w if i % 2 else m, "bevel", bevel=1.2, bias=-.2 + i * .06 - .25 * (d < 0)); g.stroke([Q(ln - 3, 0), Q(ln - 1, 0)], "#ffffff" if ice else "#ffe478", smooth=False)
        g.part(g.limb([sh, E_], [6.4, 4]), m, "round", bias=.3 - .3 * (d < 0))
    for d in (-1, 1):
        x = 22 + d * 3; g.part(g.limb([(x, 30 + t), (x + d, 35 + t)], 2, smooth=False), beak, "round")
        for q in (-1, 1):
            spike(g, x + d, 35 + t, 180 + q * 32, 4, 1.8, beak, .3)
    g.part(g.poly([(15, 19 + t), (19, 14 + t), (26, 14 + t), (29, 20 + t), (27, 28 + t), (22, 33 + t), (17, 28 + t)], smooth=True), m, "round", bias=.1)
    for y, n in ((21, 3), (25, 2)):
        for i in range(n):
            q = 22 + (i - (n - 1) / 2) * 4.4; g.stroke([(q - 2, y + t), (q, y + 2 + t), (q + 2, y + t)], "#ffffff" if ice else "#ffe478", 220, smooth=False)
    x, y = 25 + 2 * hit, 8 + t
    g.part(g.limb([(22, 17 + t), (22.6, 12 + t), (x - 1, y + 1)], [9, 7, 6.6]), m, "round", bias=.2)
    for i, a in enumerate((-96, -72, -48, -24)):
        P = along(x - 2, y - 1, a + sw * 2); g.part(g.limb([P(0, 0), P(6, 1.4), P(10 + i % 2, -1)], [3.4, 2.6, .8]), tip if i % 2 else w, "round", bias=.2)
    g.part(g.ell(x, y, 5, 4.6), m, "round", bias=.3)
    g.part(g.poly([(x + 3, y - 3), (x + 8, y - 2), (x + 10, y + 1), (x + 9, y + 4), (x + 7, y + 1.4), (x + 3, y + 1.6)]), beak, "bevel", bevel=1.2, bias=.4)
    if hit:
        g.part(g.poly([(x + 3, y + 3), (x + 8, y + 5.4), (x + 3, y + 5.6)]), beak, "bevel", bevel=1)
    g.part(g.poly([(x - 2, y - 2), (x + 4, y - 1.4), (x + 2, y + 1), (x - 1, y + .6)]), DARK, "flat", bias=0, line=False, shadow=False); g.dots([(x + .6, y - 1), (x + 1.4, y - 1)], "#ffffff" if ice else "#ffe478")
    if hit:
        for y2, q in ((7, 60), (15, 76), (24, 60), (31, 82)):
            if ice:
                g.part(g.poly([(q - 8, y2), (q, y2 - 3), (q + 10, y2), (q, y2 + 3)]), RIME, "bevel", bevel=1.4, bias=.4)
            else:
                P = along(q, y2, 90); g.part(g.poly([P(-11, 1), P(0, -3.4), P(9, 0), P(0, 3.4), P(-8, 2)]), FIRE, "bevel", bevel=1.4, bias=.4)
    return g.image()


def castle_man(p, kind):
    """The castle's garrison. Royal, stone, frost and flame, all under the one crown."""
    C = {
        "royal_j": (GOLD, KINGROBE, KINGROBE, "helm", "halberd", FIRE, "#34b890"), "royal_l": (STEEL, KINGROBE, NAVY, "helm", "sword", SKY, "#34b890"),
        "stone_paladin": (SENT, INLAY, SENT, "helm", "hammer", YELLOW, "#fcd040"), "stone_mage": (SENT, KINGROBE, SENT, "hood", "staff", LEAF, "#34b890"), "stone_knight": (SENT, CRIMSON, SENT, "helm", "sword", STONE, "#ff5c3c"),
        "ice_mage": (NAVY, RIME, MIST, "hood", "staff", CYAN, "#ffffff"), "ice_adept": (RIME, WHITE, MIST, "hood", "orb", CYAN, "#ffffff"), "ice_arch": (NAVY, WHITE, MIST, "crown", "staff", CYAN, "#c4fffc"), "ghost_arch": (TEAL, GHOST, GHOST, "crown", "staff", SOUL, "#ffffff"),
        "fire_mage": (CRIMSON, FIRE, EMBER, "hood", "staff", FIRE, "#ffe478"), "fire_adept": (EMBER, YELLOW, EMBER, "hood", "orb", FIRE, "#ffe478"), "fire_arch": (SCORCH, FIRE, EMBER, "crown", "staff", FIRE, "#ffe478"),
    }
    m, trim, skin_, hat, arm, f, eye = C[kind]; robed = arm in ("staff", "orb"); arch = hat == "crown"
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.1 if arch or kind.startswith("royal") or kind == "stone_paladin" else 1.0)
    if arch or kind.startswith("royal"):
        b.cape(trim if kind != "ghost_arch" else TEAL, 12.6, 43, -.3)
    if robed:
        b.robe(m, 7.6, 11.4, 45, 0, ragged=kind == "ghost_arch"); g.part(g.poly([(b.cx - 2 + b.lean, b.sy - 1), (b.cx + 5 + b.lean, b.sy - 1), (b.cx + 6, 44), (b.cx - 1, 44)]), trim, "bevel", bevel=1.4, bias=-.1)
        for q in (24, 31, 38):
            g.dots([(b.cx + 2, q), (b.cx + 1, q + 1), (b.cx + 2, q + 1), (b.cx + 3, q + 1), (b.cx + 2, q + 2)], eye if eye != "#ffffff" else "#3484b8")
    else:
        b.legs(m, m, 6.6)
    l = b.at(-1, -3, 10); b.arm(-1, m, l, skin_, 5.8)
    if not robed:
        b.torso(m, 8.6, 6.2, .1); c = b.cx + b.lean
        g.part(g.poly([(c - 5, b.sy - 1), (c + 5, b.sy - 1), (b.cx + 4, 34), (b.cx, 38), (b.cx - 4, 34)]), trim, "bevel", bevel=1.6, bias=0); g.dots([(c + q, b.sy + 4) for q in (-2, -1, 0, 1, 2)] + [(c, b.sy + q) for q in (2, 3, 5, 6, 7)], eye)
        b.belt(LEATHER, GOLD, 31, 7.6)
        if kind in ("royal_l", "stone_knight", "stone_paladin"):
            g.part(g.poly([(l[0] - 7, l[1] - 10), (l[0] + 6, l[1] - 10), (l[0] + 7, l[1] + 2), (l[0], l[1] + 11), (l[0] - 7, l[1] + 2)]), m, "bevel", bevel=2.4, bias=.1); g.part(g.poly([(l[0] - 3, l[1] - 5), (l[0] + 3, l[1] - 5), (l[0], l[1] + 5)]), trim, "bevel", bevel=1.4, bias=.2)
    else:
        b.belt(SHROUD, trim, 30, 6.8)
    if not robed or arch:
        epaul(g, b, m if not arch else trim)
    x, y = b.hx, b.hy
    if hat == "helm":
        g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 8, y + 4), (x + 3, y + 8), (x - 5, y + 7), (x - 7, y + 3)]), m, "round", bias=.4, gain=1.1); g.part(g.poly([(x - 2, y - 2), (x + 8, y - 2), (x + 8, y + 1), (x + 4, y + 1), (x + 4, y + 6), (x + 2, y + 6), (x + 2, y + 1), (x - 2, y + 1)]), DARK, "flat"); g.dots([(x, y - 1), (x + 1, y - 1), (x + 5, y - 1), (x + 6, y - 1)], eye)
        if kind.startswith("royal"):
            crown(g, x, y - 5, .8, gem=eye)
        elif kind == "stone_paladin":
            for d in (-1, 1):
                g.part(g.poly([(x + d * 7, y - 4), (x + d * 13, y - 11), (x + d * 12, y - 4), (x + d * 7, y)]), INLAY, "bevel", bevel=1.4, bias=.2)
        else:
            g.part(g.limb([(x, y - 7), (x - 5, y - 11), (x - 11, y - 6)], [3, 4.4, 1.6]), CRIMSON, "round", bias=.3)
    else:
        b.head(skin_, 6, 6.4); lit(g, x - 1, y - 2, eye, 2, 2); lit(g, x + 4, y - 2, eye, 2, 2)
        if hit:
            g.part(g.ell(x + 2.4, y + 4, 2.6, 2), DARK, "flat")
        if arch:
            g.part(g.poly([(x - 5, y + 2), (x - 2, y + 4), (x + 2, y + 5), (x + 6, y + 3), (x + 6, y + 9), (x + 2, y + 15), (x - 2, y + 10)]), WHITE if f is not FIRE else FIRE, "bevel", bevel=1.6, bias=.1); g.part(g.poly([(x - 8, y + 5), (x - 8, y - 4), (x - 3, y - 8), (x + 5, y - 8), (x + 9, y - 3), (x + 3, y - 4), (x - 3, y - 3), (x - 5, y + 6)]), m, "bevel", bevel=2, bias=.2); crown(g, x, y - 5, .9, gem=eye)
        else:
            g.part(g.poly([(x - 9, y + 7), (x - 9, y - 3), (x - 4, y - 10), (x + 4, y - 10), (x + 9, y - 3), (x + 4, y - 5), (x - 3, y - 4), (x - 5, y + 2), (x - 4, y + 8)]), m, "bevel", bevel=2.2, bias=.3)
            if f is FIRE:
                flame(g, x - 1, y - 7, 9, 8, p, FIRE, 2)
            elif f is CYAN:
                for a in (-24, 2, 28):
                    spike(g, x - 1, y - 7, a, 7, 3.4, CYAN, .3)

    def tool(x, y, a):
        P = along(x, y, a)
        if arm == "sword":
            blade(g, x, y, a, 23, 6, STEEL if kind != "stone_knight" else SENT, GOLD)
        elif arm == "halberd":
            g.part(g.limb([P(-16, 0), P(20, 0)], 2.4, smooth=False), WOOD, "round"); g.part(g.poly([P(18, -1.6), P(30, 0), P(18, 1.6)]), GOLD, "bevel", bevel=1, bias=.4); g.part(g.poly([P(12, 1), P(18, 1), P(22, 8), P(15, 10), P(9, 8)]), GOLD, "bevel", bevel=1.8, bias=.3); g.part(g.poly([P(13, -1), P(18, -1), P(14, -7)]), GOLD, "bevel", bevel=1)
        elif arm == "hammer":
            staff(g, x, y, a, 17, 8, 2.6); g.part(g.poly([P(13, -8), P(24, -8), P(24, 8), P(13, 8)]), SENT, "bevel", bevel=2.2, bias=.2); g.part(g.poly([P(16.6, -8.4), P(20.4, -8.4), P(20.4, 8.4), P(16.6, 8.4)]), INLAY, "bevel", bevel=1)
        elif arm == "staff":
            e = staff(g, x, y, a, 18, 14, 2.4, WOOD if f is not CYAN else STEEL); g.halo(*e, 9, {"CYAN": "#64ecf0"}.get("CYAN" if f is CYAN else "", "#fc7c14" if f is FIRE else "#34b890"), 140)
            if f is FIRE:
                flame(g, e[0], e[1] + 4, 12, 9, p, FIRE, 3, .2)
            elif f is CYAN:
                star(g, *e, 7.4, CYAN, a, .2, 6, .4)
            else:
                g.part(g.ell(*e, 4.6), KINGROBE if f is LEAF else SOUL, "round", bias=1)
    if hit:
        if arm == "orb":
            b.arm(1, m, (43, 21), skin_, 5.8)
            for i, (q, y2, r) in enumerate(((58, 21, 5), (72, 14, 6), (74, 29, 6), (87, 21, 7))):
                if f is FIRE:
                    g.part(g.ell(q, y2, r), FIRE, "round", bias=.4)
                else:
                    star(g, q, y2, r + 1, CYAN, i * 20, .3, 6, .42)
        else:
            tool(47, 24, 84 if arm != "staff" else 74); b.arm(1, m, (46, 24), skin_, 6)
            if arm == "staff":
                if f is CYAN:
                    for y2, q in ((13, 78), (22, 88), (31, 80)):
                        g.part(g.poly([(q - 8, y2), (q, y2 - 3), (q + 8, y2), (q, y2 + 3)]), CYAN, "bevel", bevel=1.4, bias=.4)
                else:
                    for q, y2, r in ((76, 14, 4), (86, 22, 5.4), (76, 31, 4)):
                        g.part(g.ell(q, y2, r), f if f is not LEAF else KINGROBE, "round", bias=.7)
            else:
                swipe(g, 49, 24, 29, f, -64, 36, 7, .1)
    elif arm == "orb":
        h = b.at(1, 5, 5); b.arm(1, m, h, skin_, 5.8, elbow=b.at(1, 5, 10))
        if f is FIRE:
            flame(g, h[0] + 1, h[1] - 1, 13, 10, p, FIRE, 3, .2)
        else:
            star(g, h[0] + 1, h[1] - 8, 7, CYAN, p * 12, .3, 6, .42)
    else:
        h = b.at(1, 5, 9); tool(h[0], h[1], {"staff": 6, "halberd": 4}.get(arm, 14)); b.arm(1, m, h, skin_, 6)
    return g.image()


def ice_shield(p):
    g, t = fig(), (0, -1, 1, 0)[p]; g.halo(24, 24 + t, 22, "#6cc0ec", 100 + 50 * (p == 3))
    g.part(g.poly([(24, 1 + t), (41, 9 + t), (43, 25 + t), (34, 39 + t), (24, 47 + t), (14, 39 + t), (5, 25 + t), (7, 9 + t)]), RIME, "bevel", bevel=4, bias=.1)
    for a in range(0, 360, 60):
        P = along(24, 23 + t, a); g.stroke([P(0, 0), P(14, 0)], "#ffffff", smooth=False); g.stroke([P(9, -3), P(6, 0), P(9, 3)], "#ffffff", smooth=False)
    return g.image()


def royal_crystal(p, kind):
    m, c = {"green": (LEAF, "#98e070"), "yellow": (YELLOW, "#ffd84c"), "red": (RED, "#ff9078"), "blue": (BLUE, "#84bcff")}[kind]; g, t = fig(), (0, -1.6, 1, 0)[p]; g.halo(24, 23 + t, 22, c, 120 + 40 * (p == 3))
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 4, 38 + t), (24 + d * 12, 36 + t), (24 + d * 17, 26 + t), (24 + d * 16, 39 + t), (24 + d * 7, 45 + t)]), GOLD, "bevel", bevel=1.4, bias=-.1 - .2 * (d < 0))
    g.part(g.poly([(24, 1 + t), (36, 14 + t), (34, 31 + t), (24, 43 + t), (14, 31 + t), (12, 14 + t)]), m, "bevel", bevel=5, bias=.2)
    g.stroke([(24, 2 + t), (20, 15 + t), (24, 42 + t)], c, smooth=False); g.stroke([(12, 15 + t), (20, 15 + t), (36, 15 + t)], c, smooth=False); g.stroke([(24, 2 + t), (30, 15 + t), (24, 42 + t)], c, 150, smooth=False)
    g.dots([(17, 10 + t), (18, 9 + t), (19, 8 + t), (17, 11 + t), (18, 10 + t)], "#ffffff"); g.part(g.poly([(16, 39 + t), (32, 39 + t), (28, 46 + t), (20, 46 + t)]), GOLD, "bevel", bevel=1.6, bias=.2)
    return g.image()


def lava_soul(p):
    g, t = fig(), (0, -1.6, 1, 0)[p]; g.halo(24, 26 + t, 21, "#fc7c14", 120); flame(g, 24, 41 + t, 39, 24, p, FIRE, 5, -.1); g.part(g.ell(24, 30 + t, 12, 11), SCORCH, "bevel", bevel=4, bias=.1)
    g.stroke([(14, 26 + t), (18, 31 + t), (15, 36 + t)], "#fcac24", smooth=False); g.stroke([(33, 24 + t), (30, 28 + t), (34, 33 + t)], "#fcac24", smooth=False)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 2, 29 + t), (24 + d * 8, 25.6 + t), (24 + d * 7, 31 + t)]), FIRE, "flat", bias=1.4, line=False, shadow=False)
    mouth(g, 24, 36 + t, 9, 3 + 3 * (p == 3), 3, inside=FIRE)
    return g.image()


def firebomb(p):
    g = fig(); floor(g, 24, 13); k = (0, 1, 2, 4)[p]; g.halo(24, 28, 21, "#fc7c14", 80 + 30 * k); g.part(g.ell(24, 29, 15.6), SCORCH, "round", bias=.1)
    for pts in ([(12, 24), (18, 28), (16, 35), (21, 40)], [(34, 20), (29, 26), (34, 32), (30, 38)], [(18, 28), (25, 26), (29, 26)], [(22, 16), (25, 26)]):
        g.stroke(pts, "#ffe478" if p % 2 or p == 3 else "#fc7c14", smooth=False); g.stroke([(x + 1, y) for x, y in pts], "#d03c08", smooth=False)
    g.part(g.poly([(19, 15), (29, 15), (28, 10), (20, 10)]), IRON, "bevel", bevel=1.4, bias=.2); g.part(g.limb([(24, 10), (27, 5), (32, 5)], 2), CLOAK_ROPE, "round"); star(g, 34, 5, 5 + k * .4, FIRE, p * 24, .7)
    return g.image()


def portal(p, ice=True):
    m, c, inner = (RIME, "#6cc0ec", CYAN) if ice else (SCORCH, "#fc7c14", FIRE); g = fig(); floor(g, 24, 15); g.halo(24, 23, 23, c, 120)
    g.part(g.ell(24, 24, 15, 19), inner, "round", bias=.2, line=False)
    for i in range(3):
        a = i * 2.1 + p * .8; g.stroke([(24 + math.cos(a + q * .5) * (13 - q * 2), 24 + math.sin(a + q * .5) * (17 - q * 2.6)) for q in range(6)], "#ffffff", 210)
    g.part(g.ell(24, 24, 4, 5), WHITE, "round", bias=1, line=False)
    for i in range(14):
        a = i * 360 / 14 + 6; x = 24 + math.sin(math.radians(a)) * 17.4; y = 24 - math.cos(math.radians(a)) * 21; Q = along(x, y, a)
        if ice:
            g.part(g.poly([Q(-3, -4), Q(3, -3), Q(6 + 2 * (i % 2), 0), Q(3, 3), Q(-3, 4)]), RIME, "bevel", bevel=1.6, bias=.1 + .2 * (i % 2))
        else:
            g.part(g.poly([Q(-4, -4), Q(3, -4), Q(4, 0), Q(3, 4), Q(-4, 4)]), SCORCH, "bevel", bevel=1.6, bias=.1 + .2 * (i % 2)); g.dots([Q(0, 0)], "#fcac24")
    return g.image()


def generator(p, low=False):
    """It keeps the king's wards up. Most of them."""
    g = fig(); hit = p == 3; floor(g, 24, 15); g.part(g.poly([(8, 45.6), (11, 37), (37, 37), (40, 45.6)]), SENT, "bevel", bevel=2.2, bias=0); g.part(g.poly([(12, 37), (14, 32), (34, 32), (36, 37)]), INLAY, "bevel", bevel=1.6, bias=0)
    if low:
        g.part(g.ell(24, 29, 6, 5), KINGROBE, "round", bias=-.3); g.crease([(21, 26), (25, 29), (23, 33)], -2, smooth=False); return g.image()
    g.halo(24, 18, 17, "#34b890", 130)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 9, 33), (24 + d * 15, 22), (24 + d * 11, 8), (24 + d * 5, 4)], [5, 4.4, 3.6, 1]), INLAY, "round", bias=.1 - .4 * (d < 0))
    t = (0, -1.4, 1, 0)[p]; g.part(g.poly([(24, 5 + t), (31, 15 + t), (24, 31 + t), (17, 15 + t)]), KINGROBE, "bevel", bevel=3, bias=.7 + .4 * hit); g.stroke([(24, 6 + t), (22, 16 + t), (24, 30 + t)], "#ffffff", smooth=False)
    for i in range(2):
        a = p * 1.6 + i * 3.14; g.part(g.ell(24 + math.cos(a) * 11, 18 + math.sin(a) * 4, 1.8), KINGROBE, "round", bias=1.4, line=False)
    return g.image()


LOOKS.put(["Abandoned Switch %d" % _i for _i in (1, 2, 3)], W(switch), old=16, tall=1.05, restless=True)
LOOKS.put(["Bridge Obelisk " + _k for _k in "ABDE"], W(obelisk), old=16, tall=1.1, restless=True); LOOKS.put("Titanum", W(obelisk, eye="#ff5c3c", vine=False), old=16, tall=1.1, restless=True)
LOOKS.put(["Bridge Obelisk C", "Bridge Obelisk F", "Paladin Obelisk"], W(royal_obelisk), old=16, tall=1.1, restless=True)
LOOKS.put("Blobomb", W(blobomb), old=16, tall=.95, restless=True); LOOKS.put("Inferno", W(firebird), old=16, tall=1.2, restless=True); LOOKS.put("Blizzard", W(firebird, ice=True), old=16, tall=1.2, restless=True)
LOOKS.put("Royal Guardian J", W(castle_man, kind="royal_j"), old=16, tall=1.15); LOOKS.put("Royal Guardian L", W(castle_man, kind="royal_l"), old=16, tall=1.15)
for _n, _k in (("Stone Paladin", "stone_paladin"), ("Stone Mage", "stone_mage"), ("Stone Knight", "stone_knight"), ("Ice Mage", "ice_mage"), ("Ice Adept", "ice_adept"), ("Fire Mage", "fire_mage"), ("Fire Adept", "fire_adept"), ("Archmage of Flame", "fire_arch")):
    LOOKS.put(_n, W(castle_man, kind=_k), tall=1.35 if "Arch" not in _n else 1.5)
LOOKS.put(["Glassier Archmage", "S Glassier Archmage"], W(castle_man, kind="ice_arch"), {1: W(castle_man, kind="ghost_arch")}, tall=1.5)
LOOKS.put(["Ice Shield", "Ice Shield 2"], W(ice_shield), tall=1.1, restless=True); LOOKS.put("Lava Souls", W(lava_soul), tall=1.25, restless=True); LOOKS.put("Firebomb", W(firebomb), tall=1.1, restless=True)
for _k in ("green", "yellow", "red", "blue"):
    LOOKS.put(_k.title() + " Crystal", W(royal_crystal, kind=_k), tall=1.2, restless=True)
LOOKS.put("Ice Portal", W(portal), old=16, tall=1.1, restless=True); LOOKS.put("Fire Portal", W(portal, ice=False), old=16, tall=1.1, restless=True)
LOOKS.put("MagiGenerators", W(generator), {1: W(generator, low=True)}, old=16, tall=1.05, restless=True)

# ---- the Lost Halls: Oryx's crusade, and what the stone made of it

RUNES = {"violet": "#b46cf8", "green": "#64f064", "white": "#ffffff", "blue": "#54a4fc", "orange": "#fc9c34", "black": "#3c3450", "red": "#ff4c4c", "pink": "#ff94dc", "yellow": "#fcd040", "dark blue": "#3c54e8"}
CRUSADE = ramp("#1c0408", "#540c14", "#941c20", "#cc3830", "#f4745c", "#ffd4b8")


def tint(c):
    """A material of one rune colour."""
    a = [int(c[i:i + 2], 16) for i in (1, 3, 5)]
    return ramp(*("#%02x%02x%02x" % tuple(int(v * f + 255 * w) for v in a) for f, w in ((.2, 0), (.42, 0), (.68, 0), (1, 0), (.55, .45), (.15, .85))))


def rune(g, x, y, c, k=1.0, n=0, on=False):
    if on:
        g.halo(x, y, 8 * k, c, 150)
    L = (((0, -5), (4, 0), (0, 5), (-4, 0), (0, -5)), ((-3, -5), (3, -1), (-3, 2), (3, 5)), ((0, -5), (0, 5), (-4, 0), (4, 0)), ((-4, 4), (0, -5), (4, 4), (-2, 1)))[n % 4]
    pts = [(x + a * k, y + b * k) for a, b in L]; g.stroke([(a + 1, b) for a, b in pts], c, smooth=False); g.stroke(pts, "#ffffff" if on else c, smooth=False)


def hall_golem(p, kind):
    """The Halls' own stone, given one thought each: to stand, to hurt, to fall."""
    m, c = {"tormented": (SENT, "#ff5c3c"), "titan": (STATUE, "#b46cf8"), "marble": (MARBLE, "#fcd040"), "anger": (CRUSADE, "#ffe478"), "fear": (DUSK, "#d4c0ff"), "sorrow": (PALADIN, "#84bcff")}[kind]
    small_ = kind in ("anger", "fear", "sorrow"); g = fig(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 0)[p]; t = (0, 1, 0, 0)[p] + 2 * small_; ln = 3 * hit; floor(g, 23, 17)
    for d in (-1, 1):
        x = 23 + d * 7 + s * d; g.part(g.poly([(23 + d * 4 - 4, 31), (23 + d * 6 + 4, 31), (x + 4.6, 41), (x - 4.6, 41)]), m, "bevel", bevel=2.4, bias=-.2 - .3 * (d < 0)); g.part(g.poly([(x - 5, 39.6), (x + 5, 39.6), (x + 6.6, 45.6), (x - 5.4, 45.6)]), m, "bevel", bevel=1.8, bias=.1 - .3 * (d < 0))

    def fist(x, y, r=6.0):
        g.part(g.poly([(x - r, y - r * .8), (x + r * .8, y - r), (x + r, y + r * .7), (x + r * .4, y + r), (x - r * .8, y + r * .9)]), m, "bevel", bevel=2.2, bias=.2); g.stroke([(x - r * .5, y), (x + r * .5, y)], c, smooth=False)
    if kind == "sorrow":        # it carries its own head low, hands to its face
        pass
    g.part(g.limb([(9, 18 + t), (5, 28 + t)], [8, 7], smooth=False), m, "round", bias=-.4); fist(5.6, 34 + t, 5.4)
    g.part(g.poly([(8 + ln, 13 + t), (38 + ln, 13 + t), (40 + ln, 20 + t), (33 + ln * .5, 33), (13 + ln * .5, 33), (6 + ln, 20 + t)]), m, "bevel", bevel=4, bias=.1)
    if kind == "marble":
        g.part(g.poly([(12 + ln, 14 + t), (34 + ln, 14 + t), (30 + ln, 22 + t), (23 + ln, 28 + t), (16 + ln, 22 + t)]), INLAY, "bevel", bevel=2, bias=.1); g.part(g.ell(23 + ln, 19 + t, 3), CRUSADE, "round", bias=.5)
    else:
        rune(g, 23 + ln, 22 + t, c, 1.1, {"tormented": 1, "titan": 2, "anger": 3, "fear": 1, "sorrow": 0}[kind], True)
        for a in ([(10, 17), (13, 22), (11, 26)], [(36, 16), (33, 21)], [(15, 29), (18, 31)]):
            g.stroke([(x + ln, y + t) for x, y in a], c, 210, smooth=False)
    for d in (-1, 1):
        x = 23 + d * 15 + ln; g.part(g.poly([(x - 6, 16 + t), (x - 4, 8 + t), (x + 4, 8 + t), (x + 6, 16 + t), (x + 4, 20 + t), (x - 4, 20 + t)]), m, "bevel", bevel=2.4, bias=.4 - .4 * (d < 0))
        if kind == "tormented":
            chain(g, [(x, 9 + t), (x + d * 3, 20 + t), (x + d * 1, 30 + t)], IRON, 2.6, 1.3)
        if kind == "titan":
            for a in (-14, 16):
                spike(g, x, 9 + t, a * d + d * 6, 8, 4, m, .3)
        if kind == "anger":
            flame(g, x, 11 + t, 9, 8, p + d, FIRE, 2)
    x, y = 24 + ln + (kind == "sorrow") * 2, 9 + t + (kind == "sorrow") * 3
    g.part(g.poly([(x - 6, y + 5), (x - 7, y - 3), (x - 3, y - 7), (x + 4, y - 7), (x + 8, y - 3), (x + 7, y + 5), (x, y + 8)]), m, "bevel", bevel=2, bias=.4)
    if kind == "sorrow":
        for d in (-1, 1):
            g.stroke([(x + 1 + d * 5, y + 1), (x + 1 + d * 2, y)], INK, smooth=False); g.stroke([(x + 1 + d * 3, y + 2), (x + 1 + d * 3, y + 9 + p)], c, smooth=False)
        g.stroke([(x - 2, y + 6), (x + 1, y + 5), (x + 4, y + 6)], INK, smooth=False)
    elif kind == "fear":
        for d in (-1, 1):
            g.part(g.ell(x + 1 + d * 3.4, y - 1, 2.4, 3), DARK, "flat", line=False, shadow=False); g.dots([(x + 1 + d * 3.4 - .4, y - 1)], "#ffffff")
        g.part(g.ell(x + 1, y + 5, 2.4, 2), DARK, "flat", line=False, shadow=False)
    else:
        for d in (-1, 1):
            g.part(g.poly([(x + 1 + d * 1, y), (x + 1 + d * 6, y - 3), (x + 1 + d * 5.6, y + 1.4)]), DARK, "flat", line=False, shadow=False); g.dots([(x + d * 4 + 1, y - 1), (x + d * 4, y - 1), (x + d * 3 + 1, y)], c)
        if kind in ("anger", "tormented"):
            mouth(g, x + 1, y + 5, 7, 2 + 2 * hit, 3)
    if kind == "marble":
        g.part(g.poly([(x - 7, y - 3), (x + 8, y - 3), (x + 7, y - 6), (x + 1, y - 10), (x - 6, y - 6)]), INLAY, "bevel", bevel=1.4, bias=.3)
    if kind == "fear":
        for d in (-1, 1):
            spike(g, x + d * 5, y - 5, d * 20, 8, 4, m, .3)
    if hit:
        g.part(g.limb([(38, 18), (48, 22), (56, 23)], [9, 8, 8], smooth=False), m, "round", bias=.2); fist(62, 23, 8.4)
        for a in (-50, -20, 20, 50):
            P = along(72, 23, 90 + a); g.part(g.poly([P(2, -1.8), P(13, 0), P(2, 1.8)]), {"tormented": FIRE, "titan": VIOLET, "marble": INLAY, "anger": FIRE, "fear": VIOLET, "sorrow": SKY}[kind], "bevel", bevel=1, bias=.7)
    else:
        g.part(g.limb([(38, 18 + t), (42, 28 + t)], [8.4, 7.4], smooth=False), m, "round", bias=.1); fist(42, 35 + t, 5.8)
    return g.image()


def spectral_sentry(p):
    """Still on the post it died on. The post is gone."""
    g = fig(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 3)[p]; b = Man(g, p, 21, 1.1); b.t = 0; m = GHOST; g.halo(22, 24, 20, "#b46cf8", 70)
    low = [(b.cx + 9 - s, 40), (b.cx + 5 - s * 1.4, 45.4), (b.cx + 1 - s, 40), (b.cx - 3 - s * 1.6, 46), (b.cx - 9 - s, 41)]
    g.part(g.poly([(b.cx - 8 + b.lean, b.sy + 4), (b.cx + 8 + b.lean, b.sy + 4), (b.cx + 8, 33)] + low + [(b.cx - 9, 33)]), DUSK, "round", bias=.3)
    l = b.at(-1, -3, 9); b.arm(-1, m, l, m, 5.6); b.torso(m, 8.4, 6.2, .1); rune(g, b.cx + b.lean, b.sy + 6, "#8864d8", .8, 2); epaul(g, b, m)
    g.part(g.poly([(l[0] - 7, l[1] - 11), (l[0] + 6, l[1] - 11), (l[0] + 6, l[1] + 9), (l[0], l[1] + 13), (l[0] - 7, l[1] + 9)]), m, "bevel", bevel=2.4, bias=0); rune(g, l[0] - .4, l[1], "#8864d8", 1, 0)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 8, y + 5), (x + 2, y + 8), (x - 5, y + 7)]), m, "round", bias=.4); g.part(g.poly([(x - 1, y - 2), (x + 8, y - 2), (x + 8, y + 1), (x - 1, y + 1)]), DARK, "flat"); g.dots([(x + 1, y - 1), (x + 2, y - 1), (x + 5, y - 1), (x + 6, y - 1)], "#e4bcff"); g.part(g.limb([(x, y - 7), (x - 5, y - 11), (x - 11, y - 6)], [3, 4.6, 1.4]), DUSK, "round", bias=.6)

    def spear(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-15, 0), P(19, 0)], 2.2, smooth=False), DUSK, "round", bias=.4); g.part(g.poly([P(18, -1), P(20, -4.4), P(30, 0), P(20, 4.4), P(18, 1)]), m, "bevel", bevel=1.4, bias=.4)
    if hit:
        spear(48, 23, 90); b.arm(1, m, (46, 23), m, 5.8); star(g, 83, 23, 10, VIOLET, 0, .6)
    else:
        h = b.at(1, 5, 9); spear(*h, 4); b.arm(1, m, h, m, 5.8)
    return g.image()


def grotto(p, great=False):
    """What drips off the grotto's ceiling, once enough of it has."""
    m = VERD if not great else TEAL; g = fig(); w, h = ((17, 25), (19, 22), (16, 29), (16, 33))[p]; floor(g, 24, 19); top = 45.4 - h; slime(g, 24, 45.4, w, h, m, drips=((-15, 3), (14, 3.6), (3, 3)))
    for x, y, a in ((14, .3, -26), (32, .24, 22), (24, .1, 0), (36, .6, 60)) if great else ((17, .24, -20), (31, .3, 26)):
        spike(g, x, top + h * y, a, 9, 5, AMETHY, .3)
    eyes(g, 19, top + h * .45, INK, 7, 3, 3); g.dots([(19, top + h * .45), (26, top + h * .45)], "#ffffff"); g.part(g.ell(24, top + h * .7, 4, 1.6 + 2 * (p == 3)), DARK, "flat")
    if great:
        g.part(g.limb([(10, 40), (17, 42)], 2.4, smooth=False), OLDBONE, "round", bias=-.3); skullhead(g, 35, 40, 3.6, OLDBONE, teeth=0)
    return g.image()


AMETHY = ramp("#1c0838", "#481c80", "#8038cc", "#b46cf8", "#e4bcff", "#ffffff")


def grotto_bat(p):
    g = fig(); bat(g, p, DUSK, TEAL, STATUE, 1.1, "#64ecf0", 9, y=23); return g.image()


def grotto_rat(p):
    g = fig(); hit = p == 3
    x, y = beast(g, p, STATUE, TEAL, 1, 3, 29, 22, 4.4, tail=lambda g, x, y, s: g.part(g.limb([(x + 2, y + 5), (x - 5, y + 9), (x - 9, y + 3 + s), (x - 8, y - 4)], [3, 2.6, 2, 1]), TEAL, "round", bias=-.1), claws=TEAL)
    for q, a in ((13, -20), (19, -6), (25, 8)):
        spike(g, q, 29, a, 9, 4.4, AMETHY, .3)
    hx, hy = x + 2, y - 1
    for d in (-5, 1):
        g.part(g.ell(hx + d, hy - 7, 4, 4.4), STATUE, "round", bias=.1); g.part(g.ell(hx + d, hy - 7, 2.2, 2.6), TEAL, "flat", bias=-.4, line=False, shadow=False)
    g.part(g.poly([(hx - 8, hy + 3), (hx - 6, hy - 4), (hx, hy - 5), (hx + 6, hy - 1), (hx + 11, hy + 2), (hx + 10, hy + 5), (hx, hy + 7), (hx - 6, hy + 7)], smooth=True), STATUE, "round", bias=.4); lit(g, hx + 1, hy - 1, "#64ecf0", 3, 2); g.part(g.ell(hx + 11, hy + 2, 1.8), TEAL, "round", bias=.6); g.part(g.poly([(hx + 6, hy + 5), (hx + 9, hy + 5), (hx + 8, hy + 8 + 2 * hit)]), BONE, "flat", bias=1.2, shadow=False)
    return g.image()


def crusader(p, kind):
    """Oryx sent an army to find the Halls. It found them."""
    C = {"soldier": (STEEL, "helm", "sword"), "shipwright": (LEATHER, "scarf", "hammer"), "explorer": (EARTH, "hat", "torch"), "commander": (GOLD, "crest", "flag"),
         "swordsman": (IRON, "horns", "sword"), "armorbearer": (IRON, "horns", "shield"), "admiral": (NAVY, "bicorne", "sabre"), "champion": (CAPER, "great", "great")}
    m, hat, arm = C[kind]; oryx = kind in ("swordsman", "armorbearer", "admiral", "champion"); skin_ = MIST if not oryx else HUM; k = {"commander": 1.08, "champion": 1.14, "armorbearer": 1.08}.get(kind, 1.0)
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, k); eye = "#84bcff" if not oryx else "#ff3c3c"
    if kind in ("commander", "admiral", "champion"):
        b.cape(CRUSADE, 12, 43, -.3)
    b.legs(SHROUD if m in (LEATHER, EARTH) else m, LEATHER, 6.2); l = b.at(-1, -3, 10); b.arm(-1, m, l, skin_ if m in (LEATHER, EARTH, NAVY) else m, 5.6); b.torso(m, 8.4, 6.2, .1); c = b.cx + b.lean
    if kind != "admiral":
        g.part(g.poly([(c - 5, b.sy - 2), (c + 5, b.sy - 2), (b.cx + 5, 36), (b.cx + 2, 39), (b.cx, 35), (b.cx - 2, 39), (b.cx - 5, 36)]), CRUSADE, "bevel", bevel=1.6, bias=0); g.dots([(c + q, b.sy + 4) for q in (-2, -1, 0, 1, 2)] + [(c, b.sy + q) for q in (1, 2, 3, 5, 6, 7, 8)], "#ffe898")
    else:
        for q in (2, 5, 8):
            g.stroke([(c - 3, b.sy + q), (c + 4, b.sy + q)], "#f0bc44", smooth=False)
    b.belt(LEATHER, GOLD, 31, 7.4)
    if m not in (LEATHER, EARTH):
        epaul(g, b, GOLD if kind in ("admiral", "commander", "champion") else m)
    if arm == "shield" or kind == "soldier":
        w = 1.24 if arm == "shield" else 1; g.part(g.poly([(l[0] - 7 * w, l[1] - 10 * w), (l[0] + 6 * w, l[1] - 10 * w), (l[0] + 7 * w, l[1] + 2 * w), (l[0], l[1] + 11 * w), (l[0] - 7 * w, l[1] + 2 * w)]), m, "bevel", bevel=2.2, bias=.1); g.part(g.poly([(l[0] - 4 * w, l[1] - 7 * w), (l[0] + 3 * w, l[1] - 7 * w), (l[0] + 4 * w, l[1] + 1 * w), (l[0], l[1] + 7 * w), (l[0] - 4 * w, l[1] + 1 * w)]), CRUSADE, "bevel", bevel=1.6, bias=.1); g.dots([(l[0] - 1, l[1] + q) for q in range(-4, 4)] + [(l[0] - 1 + q, l[1] - 2) for q in (-2, -1, 1, 2)], "#ffe898")
    x, y = b.hx, b.hy
    b.head(skin_, 6.2, 6.4); lit(g, x - 1, y - 2, eye, 2, 2); lit(g, x + 4, y - 2, eye, 2, 2); g.part(g.ell(x + 2.6, y + 3.6, 2, .8 + 1.6 * hit), DARK, "flat", line=False, shadow=False)
    if hat == "helm":
        helm(g, x, y, STEEL)
    if hat == "crest":
        helm(g, x, y, GOLD, CRUSADE)
    if hat == "scarf":
        g.part(g.poly([(x - 7, y - 2), (x - 5, y - 8), (x + 4, y - 8), (x + 7, y - 3), (x, y - 5)]), CRUSADE, "bevel", bevel=1.6, bias=.2); beardy(g, x, y, EARTH)
    if hat == "hat":
        g.part(g.poly([(x - 11, y - 3), (x + 12, y - 4), (x + 10, y - 1.6), (x - 9, y - 1)]), EARTH, "bevel", bevel=1.2, bias=.3); g.part(g.poly([(x - 6, y - 4), (x - 5, y - 10), (x, y - 9), (x + 5, y - 11), (x + 7, y - 4)]), EARTH, "bevel", bevel=1.8, bias=.2)
    if hat == "horns":
        helm(g, x, y, m); horns(g, x, y - 1, .9, HORN)
    if hat == "bicorne":
        from .mobs1 import bicorne
        bicorne(g, x, y - 2, NAVY, "#f0bc44", 1, None); g.part(g.ell(x + 1, y - 7, 2), CRUSADE, "round", bias=.4); beardy(g, x, y, SHROUD)
    if hat == "great":
        g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 8, y + 4), (x + 3, y + 9), (x - 5, y + 7), (x - 7, y + 3)]), CAPER, "round", bias=.7, gain=1.2); g.part(g.poly([(x - 1, y - 2), (x + 8, y - 3), (x + 8, y), (x - 1, y + 1)]), DARK, "flat"); lit(g, x + 1, y - 2, "#ff3c3c", 2, 2, None); lit(g, x + 5, y - 2, "#ff3c3c", 2, 2, None); horns(g, x, y - 1, 1.1, GOLD)

    def tool(x, y, a):
        P = along(x, y, a)
        if arm in ("sword", "sabre", "shield"):
            blade(g, x, y, a, 20 if arm == "shield" else 23, 5.4, STEEL, GOLD, curve=(-3 if hit else 3) * (arm == "sabre"))
        elif arm == "great":
            blade(g, x, y, a, 30, 8, CRUSADE, GOLD); g.stroke([P(5, 0), P(25, 0)], "#ffd4b8", smooth=False)
        elif arm == "hammer":
            staff(g, x, y, a, 15, 7, 2.6); g.part(g.poly([P(12, -6), P(20, -6), P(20, 5), P(12, 5)]), IRON, "bevel", bevel=1.8, bias=.2)
        elif arm == "torch":
            staff(g, x, y, a, 13, 7, 3, WOOD); g.halo(*P(18, 0), 10, "#fc7c14", 130); q = P(12, 0); flame(g, q[0], q[1] + (3 if abs(a) > 45 else 0), 14, 11, p, FIRE, 3, .2)
        else:
            g.part(g.limb([P(-14, 0), P(26, 0)], 2.2, smooth=False), WOOD, "round"); g.part(g.poly([P(26, 0), P(24, -14 - b.s), P(17, -10), P(10, -14 + b.s), P(8, 0)]), CRUSADE, "bevel", bevel=1.8, bias=.2); g.part(g.poly([P(25, -2), P(31, 0), P(25, 2)]), GOLD, "bevel", bevel=1, bias=.4); g.dots([P(17, -4), P(17, -5), P(17, -6), P(16, -5), P(18, -5)], "#ffe898")
    if hit:
        tool(46, 24, 84); b.arm(1, m, (46, 24), skin_ if m in (LEATHER, EARTH, NAVY) else m, 5.8)
        if arm == "torch":
            for q, r in ((72, 5), (85, 6)):
                g.part(g.ell(q, 21, r), FIRE, "round", bias=.4)
        elif arm == "flag":
            star(g, 86, 24, 8, SKY, 0, .7)
        else:
            swipe(g, 48 + 4 * (arm == "great"), 24, 28 + 3 * (arm == "great") - 5 * (arm == "hammer"), SKY if not oryx else CRUSADE, -64, 34, 7, .2)
    else:
        h = b.at(1, 5, 9); tool(*h, 4 if arm == "flag" else 15); b.arm(1, m, h, skin_ if m in (LEATHER, EARTH, NAVY) else m, 5.8)
    return g.image()


HUM = ramp("#180808", "#4c1c1c", "#843430", "#b85848", "#e08c70", "#fcd0b0")


def beardy(g, x, y, mat):
    g.part(g.poly([(x - 5, y + 2), (x - 1, y + 4), (x + 2, y + 5), (x + 6, y + 3), (x + 6, y + 8), (x + 2, y + 13), (x - 3, y + 9)]), mat, "bevel", bevel=1.6, bias=.1)


def evil_spirit(p):
    g = fig(); hit = p == 3; x, y = spook(g, p, DUSK, 24, 19, 12, 26, 5, .2, 1.4); t = (0, -1.6, 1, 0)[p]
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 7, 12 + t), (24 + d * 13, 7 + t), (24 + d * 12, 1 + t)], [5, 4, .9]), DUSK, "round", bias=.5 - .3 * (d < 0)); g.part(g.poly([(x + d * 1.6, y), (x + d * 8, y - 5), (x + d * 7, y + 1), (x + d * 3, y + 2)]), VIOLET, "flat", bias=1.4, line=False, shadow=False)
        g.part(g.limb([(24 + d * 11, 26 + t), (24 + d * 18, 28 + t - hit * 8), (24 + d * 20, 22 + t - hit * 10)], [6, 5, 3]), DUSK, "round", bias=.3 - .4 * (d < 0))
    mouth(g, x, y + 6, 12, 4 + 5 * hit, 5, inside=VIOLET); rune(g, 24, 34 + t, "#b46cf8", .8, 1)
    return g.image()


def pillar(p, colour="violet"):
    """One of the ring the Colossus stands in. Watch the colour."""
    c = RUNES[colour]; g = fig(); hit = p == 3; floor(g, 24, 13); g.part(g.poly([(9, 45.6), (11, 39), (37, 39), (39, 45.6)]), MARBLE, "bevel", bevel=2, bias=-.2); g.part(g.poly([(14, 40), (14, 11), (34, 11), (34, 40)]), MARBLE, "round", bias=-.1)
    for x in (18, 30):
        g.crease([(x, 13), (x, 38)], -1)
    g.part(g.poly([(10, 11), (12, 4), (24, 1), (36, 4), (38, 11)]), INLAY, "bevel", bevel=2, bias=.1); g.part(g.poly([(13, 38), (13, 35), (35, 35), (35, 38)]), INLAY, "bevel", bevel=1, bias=0)
    g.halo(24, 23, 10 + 7 * hit, c, 130 + 50 * hit); g.part(g.poly([(15.4, 23), (24, 12), (32.6, 23), (24, 34)]), INLAY, "bevel", bevel=1.4, bias=-.2); g.part(g.poly([(17.6, 23), (24, 14.6), (30.4, 23), (24, 31.4)]), tint(c), "bevel", bevel=2.4, bias=.1 + .5 * hit); rune(g, 24, 23, "#ffffff" if colour != "white" else "#5c6078", .8, 2, hit and colour != "white")
    return g.image()


def rock(p, colour="violet"):
    """A piece of him, still taking orders."""
    c = RUNES[colour]; g, t = fig(), (0, -1.4, 1, 0)[p]; hit = p == 3; g.halo(24, 24 + t, 21, c, 90 + 60 * hit)
    g.part(g.poly([(8, 20 + t), (15, 9 + t), (28, 6 + t), (39, 14 + t), (42, 27 + t), (34, 39 + t), (20, 42 + t), (9, 33 + t)]), MARBLE, "bevel", bevel=5, bias=-.1); g.stroke([(15, 10 + t), (20, 16 + t), (12, 26 + t)], "#5c6078", smooth=False); g.stroke([(35, 17 + t), (31, 34 + t)], "#5c6078", smooth=False)
    g.part(g.poly([(16, 25 + t), (25, 14 + t), (34, 25 + t), (25, 36 + t)]), tint(c), "bevel", bevel=3, bias=.2 + .5 * hit); rune(g, 25, 25 + t, "#ffffff" if colour != "white" else "#5c6078", .8, 2)
    for i in range(3):
        P = along(24, 24 + t, i * 120 + p * 18); g.part(g.poly([P(19, -2), P(23, 0), P(19, 2.4), P(17, 0)]), MARBLE, "bevel", bevel=1, bias=.2)
    return g.image()


def plain_rock(cracked=False):
    g = fig(); floor(g, 24, 16); g.part(g.poly([(6, 42), (8, 24), (16, 12), (30, 9), (40, 19), (43, 36), (40, 45.4), (9, 45.4)]), MARBLE, "bevel", bevel=5, bias=-.2); g.part(g.poly([(13, 22), (22, 15), (32, 18), (29, 27), (17, 29)]), MARBLE, "bevel", bevel=1.8, bias=.3); g.stroke([(10, 36), (24, 33), (39, 37)], "#f0a81c", smooth=False)
    if cracked:
        for pts in ([(27, 9), (22, 19), (28, 26), (20, 36), (24, 45)], [(28, 26), (37, 30)], [(20, 36), (11, 31)]):
            g.stroke([(x + 1, y) for x, y in pts], "#1c1e2c", smooth=False); g.stroke(pts, "#ec1c94", smooth=False)
    return g.image()


def marble_core(p):
    g, t = fig(), (0, -1.6, 1, 0)[p]; g.halo(24, 24 + t, 22, "#fcd040", 130 + 40 * (p == 3)); g.part(g.ring(24, 24 + t, 19, 3, ry=7), INLAY, "round", bias=-.2); g.part(g.ell(24, 24 + t, 13), INLAY, "round", bias=.2)
    for i in range(6):
        P = along(24, 24 + t, i * 60 + p * 10); g.part(g.poly([P(8, -4), P(15, -3), P(17, 0), P(15, 3), P(8, 4)]), MARBLE, "bevel", bevel=1.4, bias=.1)
    g.part(g.ell(24, 24 + t, 7), INLAY, "round", bias=1); rune(g, 24, 24 + t, "#a06010", .7, 2); g.part(g.ring(24, 24 + t, 19, 3, ry=7, a0=95, a1=265), INLAY, "round", bias=.3)
    return g.image()


def pot(n):
    """The Halls' crockery: seven sorts, all of them breakable."""
    m = (SENT, CRUSADE, NAVY, VERD, MARBLE, LEATHER, DUSK)[n]; band = (CRUSADE, INLAY, WHITE, INLAY, INLAY, BONE, VIOLET)[n]; g = fig(); floor(g, 24, 13); w = (15, 13, 16, 12, 14, 17, 13)[n]; h = (28, 34, 25, 36, 31, 24, 33)[n]; top = 45.4 - h
    if n in (1, 3, 6):
        for d in (-1, 1):
            g.part(g.limb([(24 + d * 5, top + 3), (24 + d * (w + 4), top + 7), (24 + d * (w - 1), top + h * .5)], 3), m, "round", bias=.1 - .4 * (d < 0))
    g.part(g.poly([(24 - 6, 45.4), (24 - w, 45.4 - h * .42), (24 - w * .7, 45.4 - h * .74), (24 - 5, top + 4), (24 + 5, top + 4), (24 + w * .7, 45.4 - h * .74), (24 + w, 45.4 - h * .42), (24 + 6, 45.4)], smooth=False), m, "round", bias=.1, gain=1.1); g.part(g.ell(24, top + 3, 8, 3), m, "round", bias=.4); g.part(g.ell(24, top + 3, 5, 1.6), DARK, "flat", line=False, shadow=False)
    y = 45.4 - h * .44; g.part(g.poly([(24 - w + .6, y - 3), (24 + w - .6, y - 3), (24 + w - .4, y + 3), (24 - w + .4, y + 3)]), band, "bevel", bevel=1, bias=.1)
    for i in range(-2, 3):
        x = 24 + i * w * .38; g.stroke([(x - 2, y + 1), (x, y - 1), (x + 2, y + 1)], INK, 200, smooth=False)
    return g.image()


def grenade_trap():
    g = fig(); g.part(g.poly([(2, 2), (46, 2), (46, 46), (2, 46)]), STATUE, "bevel", bevel=2.6, bias=-.8); g.part(g.ell(24, 24, 18), STATUE, "round", bias=-.4); g.part(g.ell(24, 24, 13), DARK, "flat")
    g.halo(24, 24, 12, "#fc7c14", 130); g.part(g.ell(24, 24, 8), SCORCH, "round", bias=.2); g.stroke([(18, 22), (23, 25), (21, 30)], "#fcac24", smooth=False); g.stroke([(23, 25), (30, 21)], "#fcac24", smooth=False)
    for a in range(45, 360, 90):
        P = along(24, 24, a); g.part(g.poly([P(13, -3), P(18, -3), P(18, 3), P(13, 3)]), IRON, "bevel", bevel=1.2, bias=.3); g.part(g.ell(*P(24, 0), 2.4), IRON, "round", bias=.3)
    return g.image()


LOOKS.put("Tormented Golem", W(hall_golem, kind="tormented"), old=16, tall=1.1); LOOKS.put("Agonized Titan", W(hall_golem, kind="titan"), old=16, tall=1.1); LOOKS.put("Marble Defender", W(hall_golem, kind="marble"), old=16, tall=1.1)
for _k in ("anger", "fear", "sorrow"):
    LOOKS.put("Golem of " + _k.title(), W(hall_golem, kind=_k), tall=1.4)
LOOKS.put(["Spectral Sentry E", "Spectral Sentry S"], W(spectral_sentry), old=16, tall=1.1, restless=True)
LOOKS.put("Grotto Blob", W(grotto, great=True), old=16, tall=.95, restless=True); LOOKS.put("Grotto Slime", W(grotto), tall=1.15); LOOKS.put("Grotto Bat", W(grotto_bat), tall=1.5, restless=True); LOOKS.put("Grotto Rat", W(grotto_rat), tall=1.3)
for _k in ("soldier", "shipwright", "explorer"):
    LOOKS.put("Crusade " + _k.title(), W(crusader, kind=_k), tall=1.4)
LOOKS.put("Commander of the Crusade", W(crusader, kind="commander"), tall=1.5)
for _n, _k in (("Oryx Swordsman", "swordsman"), ("Oryx Armorbearer", "armorbearer"), ("Oryx Admiral", "admiral"), ("Champion of Oryx", "champion")):
    LOOKS.put(_n, W(crusader, kind=_k), tall=1.5 if _k == "champion" else 1.4)
LOOKS.put("Evil Spirit 1", W(evil_spirit), tall=1.35, restless=True)
LOOKS.put("Colossus Pillar", W(pillar), {i + 1: W(pillar, colour=c) for i, c in enumerate(("green", "white", "blue", "orange", "black", "red", "pink", "yellow", "dark blue"))}, old=16, tall=1.1)
LOOKS.put(["Colossus Rock %d" % _i for _i in range(10, 15)], W(rock), {i + 1: W(rock, colour=c) for i, c in enumerate(("green", "white", "blue", "orange", "black", "red", "pink"))}, tall=1.15, restless=True)
LOOKS.put(["Colossus Rock %d" % _i for _i in range(1, 10)], S(plain_rock), {1: S(plain_rock, cracked=True)}, tall=1.1); LOOKS.put(["Marble Core %d" % _i for _i in range(1, 9)], W(marble_core), tall=1.1, restless=True)
LOOKS.put("Grenade Trap", S(grenade_trap), tall=1.0)
for _i in range(7):
    LOOKS.put("Pot %d" % (_i + 1), S(pot, n=_i), tall=1.1)

# ---- the Cultist Hideout: Malus's four, and those they preach to

LEADERS = {"argus": (CULTRED, FIRE, "#ffbc34", "blade"), "basaran": (NAVY, SKY, "#84bcff", "orb"), "gaius": (VINE, LEAF, "#98e070", "staff"), "dirge": (CULT, VIOLET, "#c070ff", "scythe")}


@large
def leader(p, kind):
    """One of Malus's four: a mask, a robe, and what they kill with."""
    m, f, c, arm = LEADERS[kind]; g = big(p == 3); hit = p == 3; b = Man(g, p, 21, 1.1); g.halo(21, 23, 20, c, 60)
    b.cape(CULT, 12, 43, -.5); b.robe(m, 7.8, 11.6, 45, 0, ragged=True); g.part(g.poly([(b.cx - 3 + b.lean, b.sy - 2), (b.cx + 4 + b.lean, b.sy - 2), (b.cx + 5, 43), (b.cx - 2, 43)]), CULT, "bevel", bevel=1.4, bias=.1)
    for q in (23, 29, 35):
        g.part(g.ell(b.cx + 1, q, 2, 1.3), f, "round", bias=.4, line=False); g.px(b.cx + 1, q, INK)
    b.belt(CULT, GOLD, 31, 7); l = b.at(-1, -4, 9); b.arm(-1, m, l, None, 6); g.part(g.ell(*l, 2.8), IRON, "round", bias=.3)
    for a in (150, 176, 202):
        spike(g, *l, a, 5, 2, IRON, .3)
    epaul(g, b, IRON)
    x, y = b.hood(m, DARK, 6)
    g.part(g.poly([(x - 4, y - 5), (x + 6, y - 5), (x + 7, y + 2), (x + 2, y + 9), (x - 3, y + 3)]), BONE if kind != "argus" else GOLD, "round", bias=.3)
    for d in (-1, 1):
        g.part(g.poly([(x + 1.4 + d * .8, y - .6), (x + 1.4 + d * 4, y - 2.6), (x + 1.4 + d * 3.6, y + .6)]), DARK, "flat", line=False, shadow=False); g.dots([(x + 1.4 + d * 2.4, y - 1)], c)
    if kind == "argus":
        g.part(g.ell(x + 1.6, y - 4, 1.8), RED, "round", bias=.8)
        for d in (-1, 1):
            g.part(g.limb([(x + d * 6, y - 5), (x + d * 10, y - 9), (x + d * 8, y - 14)], [4, 3.2, .8]), GOLD, "round", bias=.2)
    if kind == "basaran":
        g.stroke([(x, y + 2), (x, y + 6)], c, smooth=False); g.stroke([(x + 4, y + 2), (x + 4, y + 5)], c, smooth=False); g.part(g.ring(x + 1, y - 10, 5.4, 1.8, ry=2.2), STEEL, "round", bias=.4)
    if kind == "gaius":
        for a in (-40, -14, 14, 40):
            P = along(x + 1, y - 5, a); g.part(g.limb([P(0, 0), P(6, 1), P(11, -1)], [2.6, 2, .8]), VINE, "round", bias=.5)
    if kind == "dirge":
        g.stroke([(x - 1, y + 4), (x + 4, y + 4)], INK, smooth=False)
        for q in (0, 2, 4):
            g.stroke([(x + q - .6, y + 3), (x + q - .6, y + 5)], INK, smooth=False)

    def tool(x, y, a):
        P = along(x, y, a)
        if arm == "blade":
            blade(g, x, y, a, 27, 6, CULTRED, GOLD, curve=-3 if hit else 3); g.stroke([P(5, 0), P(20, 0)], "#ffbc34", smooth=False)
        if arm == "staff":
            e = staff(g, x, y, a, 20, 15, 2.6, WOOD); g.part(g.limb([e, along(*e, a)(5, -5), along(*e, a)(11, 0), along(*e, a)(6, 5)], [3, 2.8, 2.4, .9]), VINE, "round", bias=.3); g.part(g.ell(*along(*e, a)(5, 0), 3), LEAF, "round", bias=.9)
        if arm == "scythe":
            g.part(g.limb([P(-17, 0), P(24, 0)], 2.4, smooth=False), SHROUD, "round"); g.part(g.poly([P(23, -1), P(26, 6), P(23, 13), P(15, 18), P(19, 11), P(20, 5), P(19, 0)]), VIOLET, "bevel", bevel=1.8, bias=.4)
    if hit:
        if arm == "orb":
            b.arm(1, m, (43, 21), None, 6.2); g.part(g.ell(45, 21, 2.8), IRON, "round", bias=.4); g.halo(68, 21, 15, c, 130); g.part(g.ell(68, 21, 10), BLUE, "round", bias=.3); g.part(g.ring(68, 21, 14, 2.6, ry=5), SKY, "round", bias=.3); star(g, 88, 21, 6, WHITE, 0, .8)
        else:
            tool(47, 24, 78 if arm != "scythe" else 70); b.arm(1, m, (47, 24), None, 6.2); g.part(g.ell(47, 24, 2.8), IRON, "round", bias=.4)
            if arm == "staff":
                for y2, q in ((12, 80), (22, 88), (32, 78)):
                    P = along(q - 6, y2, 90); g.part(g.poly([P(-4, 0), P(2, -4), P(11, 0), P(2, 4)], smooth=True), LEAF, "bevel", bevel=1.4, bias=.3)
            else:
                swipe(g, 52, 24, 32, f, -60, 38, 8, .2)
    else:
        h = b.at(1, 5, 8 - 3 * (arm == "orb"))
        if arm == "orb":
            g.halo(h[0] + 1, h[1] - 8, 9, c, 140); g.part(g.ell(h[0] + 1, h[1] - 8, 5), BLUE, "round", bias=.5); g.part(g.ring(h[0] + 1, h[1] - 8, 8, 2, ry=2.6), SKY, "round", bias=.4)
        else:
            tool(*h, 8 if arm != "scythe" else -3)
        b.arm(1, m, h, None, 6.2); g.part(g.ell(*h, 2.8), IRON, "round", bias=.4)
    return g.image()


@large
def leader_shade(p, kind):
    from .third import flat
    return flat(leader(p, kind), "#020206")


def cultist(p, colour):
    """A hood, a candle, and a colour to say whose they are."""
    m, c = {"red": (CULTRED, "#ff7484"), "purple": (DUSK, "#d4c0ff"), "blue": (NAVY, "#84bcff"), "white": (WHITE, "#8048dc"), "yellow": (INLAY, "#ffffff"), "black": (CAPER, "#ff3c3c"), "green": (VINE, "#c4f0a8")}[colour]
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 21, 1.0); b.robe(m, 7.4, 11, 45, 0); g.part(g.limb([(b.cx - 5, 31), (b.cx + 5, 31), (b.cx + 7, 36), (b.cx + 6, 41)], [2.4, 2.4, 2, 1.4]), CLOAK_ROPE, "round"); g.part(g.poly([(b.cx - 3 + b.lean, b.sy + 1), (b.cx + b.lean, b.sy + 6), (b.cx + 4 + b.lean, b.sy + 1)]), CULT, "bevel", bevel=1, bias=.2)
    g.part(g.ell(b.cx + .5 + b.lean * .5, b.sy + 8, 3, 2), INLAY, "round", bias=.4); g.px(b.cx + .5 + b.lean * .5, b.sy + 8, INK); b.arm(-1, m, b.at(-1, -2, 9), VAMP, 6)
    x, y = b.hx, b.hy
    g.part(g.poly([(x - 8, y + 8), (x - 8, y - 2), (x - 5, y - 8), (x - 3, y - 14), (x + 3, y - 9), (x + 8, y - 2), (x + 7, y + 8)]), m, "bevel", bevel=2.6, bias=.3); g.part(g.ell(x + 2, y + 1, 5, 6), DARK, "flat"); lit(g, x, y - 1, c, 2, 2, None); lit(g, x + 4, y - 1, c, 2, 2, None)
    f = {"red": FIRE, "purple": VIOLET, "blue": SKY, "white": WHITE, "yellow": YELLOW, "black": CULTRED, "green": LEAF}[colour]
    if hit:
        b.arm(1, m, (43, 21), VAMP, 6); blade(g, 45, 21, 90, 15, 4, STEEL, GOLD, guard=3)
        for q, y2, r in ((72, 21, 6), (84, 14, 4), (84, 29, 4)):
            g.part(g.ell(q, y2, r), f, "round", bias=.4); g.px(q, y2, INK)
    else:
        h = b.at(1, 5, 6); b.arm(1, m, h, VAMP, 6, elbow=b.at(1, 5, 10)); g.halo(h[0], h[1] - 11, 9, c if c != "#ffffff" else "#fcd040", 140); g.part(g.limb([(h[0], h[1] + 1), (h[0], h[1] - 6)], 4, smooth=False), BONE, "round", bias=.3); flame(g, h[0], h[1] - 6, 9, 5, p, f if colour != "white" else VIOLET, 1, .4)
    return g.image()


def cult_demon(p, kind):
    """What answers when they call."""
    m, f, c = {"fire": (EMBER, FIRE, "#ffe478"), "ice": (RIME, CYAN, "#ffffff"), "lightning": (DUSK, YELLOW, "#ffffff")}[kind]; g = fig(p == 3); hit = p == 3; t = (0, -1.6, 1, -1)[p]; b = Man(g, 0 if not hit else 3, 21, 1.06); b.sy += t; b.hy += t; b.t = 0
    g.halo(21, 24 + t, 20, {"fire": "#fc7c14", "ice": "#6cc0ec", "lightning": "#ffd84c"}[kind], 80); s = (0, 2, -2, 4)[p]
    if kind == "ice":
        for x, h in ((15, 12), (21, 17), (27, 12)):
            g.part(g.poly([(x - 4, 30), (x + 4, 30), (x - s * .4, 30 + h)]), CYAN, "bevel", bevel=1.6, bias=0)
    else:
        for q in (-1, 0, 1):
            g.part(g.limb([(b.cx + q * 4, 31 + t), (b.cx + q * 6 - s, 38 + t), (b.cx + q * 3 - s * 1.5, 45)], [7, 5, .9]), f if kind == "fire" else m, "round", bias=-.1 + .1 * q)
    b.arm(-1, m, b.at(-1, -4, 9), f, 5.8); b.torso(m, 8.6, 5, .1); c_ = b.cx + b.lean
    for q in (3, 7, 11):
        g.stroke([(c_ - 5, b.sy + q), (c_, b.sy + q + 2), (c_ + 5, b.sy + q)], c, 210, smooth=False)
    x, y = b.hx, b.hy
    b.head(m, 6.4, 6.6); horns(g, x, y - 1, 1.06, {"fire": SCORCH, "ice": CYAN, "lightning": YELLOW}[kind]); fiendface(g, x, y, c, hit)
    if kind == "fire":
        flame(g, x, y - 4, 10, 9, p, FIRE, 3)
    if hit:
        b.arm(1, m, (43, 21), f, 6)
        if kind == "lightning":
            for y2 in (13, 22, 30):
                pts = [(48, 21), (58, y2 - 3), (64, y2 + 3), (74, y2 - 3), (80, y2 + 2), (91, y2)]; g.part(g.limb(pts, [3.4, 3, 3, 2.6, 2.2, .9], smooth=False), YELLOW, "round", bias=.6)
        elif kind == "ice":
            for y2, q in ((13, 62), (22, 74), (31, 62)):
                g.part(g.poly([(q - 9, y2), (q, y2 - 4), (q + 14, y2), (q, y2 + 4)]), CYAN, "bevel", bevel=1.6, bias=.3)
        else:
            for q, r in ((56, 4), (67, 6), (82, 8)):
                g.part(g.poly([(q - r * 1.8, 21), (q, 21 - r), (q + r, 21), (q, 21 + r)], smooth=True), FIRE, "round", bias=.4)
    else:
        h = b.at(1, 5, 5); b.arm(1, m, h, f, 6, elbow=b.at(1, 5, 10))
        if kind == "fire":
            flame(g, h[0], h[1] - 1, 12, 9, p, FIRE, 3, .2)
        elif kind == "ice":
            star(g, h[0], h[1] - 8, 6.6, CYAN, p * 14, .3, 6, .42)
        else:
            star(g, h[0], h[1] - 7, 7.4, YELLOW, p * 24, .4, 5, .34)
    return g.image()


@large
def molek(p):
    """The bull they feed. It has a door in its chest."""
    g = big(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 0)[p]; t = (0, 1, 0, 0)[p]; ln = 3 * hit; floor(g, 23, 17)
    for d in (-1, 1):
        x = 23 + d * 7 + s * d; g.part(g.limb([(23 + d * 5, 33), (x + 1, 39), (x, 43)], [10, 7.4, 6]), BRONZE, "round", bias=-.1 - .3 * (d < 0)); g.part(g.poly([(x - 5, 41.6), (x + 5, 41.6), (x + 6, 45.6), (x - 5, 45.6)]), DARK, "bevel", bevel=1.4, bias=.6)
    g.part(g.limb([(8 + ln, 18 + t), (4, 27 + t), (6, 35 + t)], [9.6, 8.6, 7]), BRONZE, "round", bias=-.4); g.part(g.ell(6, 37 + t, 4.8), BRONZE, "round", bias=-.1)
    g.part(g.poly([(6 + ln, 14 + t), (40 + ln, 14 + t), (42 + ln, 22 + t), (35, 36), (11, 36), (4 + ln, 22 + t)], smooth=True), BRONZE, "round", bias=.1)
    g.halo(23 + ln * .6, 26 + t * .6, 12, "#fc7c14", 150); g.part(g.poly([(15 + ln * .6, 34), (15 + ln * .6, 24 + t), (23 + ln * .6, 18 + t), (31 + ln * .6, 24 + t), (31 + ln * .6, 34)]), DARK, "flat"); flame(g, 23 + ln * .6, 34, 14 + 3 * hit, 14, p, FIRE, 4, .2)
    for q in (19, 23, 27):
        g.stroke([(q + ln * .6, 21 + t), (q + ln * .6, 34)], "#4c2c08", smooth=False)
    g.part(g.poly([(10, 35), (36, 35), (34, 41), (24, 38), (13, 41)]), CULTRED, "bevel", bevel=1.8)
    x, y = 25 + ln, 11 + t
    for d in (-1, 1):
        g.part(g.limb([(x + d * 6, y - 3), (x + d * 15, y - 4), (x + d * 17, y - 10)], [5.6, 4.6, .9]), BONE, "round", bias=.4 - .4 * (d < 0)); g.part(g.poly([(x + d * 7, y), (x + d * 13, y + 2), (x + d * 7, y + 4)]), BRONZE, "bevel", bevel=1.2, bias=-.1)
    g.part(g.poly([(x - 7, y - 3), (x - 3, y - 7), (x + 4, y - 7), (x + 8, y - 3), (x + 6, y + 5), (x + 5, y + 10), (x - 3, y + 10), (x - 5, y + 5)], smooth=True), BRONZE, "round", bias=.4)
    for d in (-1, 1):
        g.dots([(x + d * 3 + (d > 0), y - 1), (x + d * 4 + (d > 0), y - 1), (x + d * 4 + (d > 0), y - 2)], "#ff3c3c"); g.px(x + 1 + d * 2, y + 6, INK)
    g.part(g.ring(x + 1, y + 8.6, 2.8, 1.6), GOLD, "round", bias=.6)
    if hit:
        g.part(g.limb([(39, 19), (49, 21), (58, 23)], [10, 9, 8.6]), BRONZE, "round", bias=.2); g.part(g.ell(63, 23, 7), BRONZE, "round", bias=.4); star(g, 80, 23, 13, FIRE, 0, .4, 8, .46); star(g, 80, 23, 6, WHITE, 20, 1)
    else:
        g.part(g.limb([(38, 18 + t), (43, 27 + t), (41, 34 + t)], [9.6, 8.6, 7]), BRONZE, "round", bias=.2); g.part(g.ell(41, 36 + t, 4.8), BRONZE, "round", bias=.4)
    return g.image()


def balaam(p):
    """A goat's skull on a pole of shadow; it speaks, and they write it down."""
    g = fig(p == 3); hit = p == 3; t = (0, -1.6, 1, 0)[p]; g.halo(22, 22 + t, 21, "#8048dc", 90)
    g.part(g.poly([(13, 22 + t), (31, 22 + t), (35, 33 + t), (33, 41), (28, 37), (24, 45.6), (19, 38), (13, 43), (10, 33 + t)]), CULT, "bevel", bevel=2.6, bias=.2)
    for d in (-1, 1):
        h = (22 + d * 16, 29 + t) if not (hit and d > 0) else (43, 23); g.part(g.limb([(22 + d * 8, 25 + t), (22 + d * 14, 32 + t if not (hit and d > 0) else 26), h], [6, 5, 3.6]), CULT, "round", bias=.3 - .3 * (d < 0)); g.part(g.ell(*h, 2.2), BONE, "round", bias=.3)
        for a in (-30, 0, 30):
            spike(g, *h, (d * 30 if not (hit and d > 0) else 90) + a, 6, 1.8, BONE, .3)
        g.part(g.limb([(23 + d * 4, 9 + t), (23 + d * 12, 6 + t), (23 + d * 17, 11 + t), (23 + d * 13, 15 + t)], [4.4, 4, 3, .9]), HORN, "round", bias=.3 - .3 * (d < 0))
    x, y = 23, 15 + t; g.part(g.poly([(x - 7, y - 5), (x - 3, y - 9), (x + 4, y - 9), (x + 8, y - 5), (x + 5, y + 4), (x + 4, y + 11), (x - 2, y + 11), (x - 4, y + 4)]), BONE, "round", bias=.3)
    for d in (-1, 1):
        g.part(g.ell(x + .6 + d * 4, y - 2, 2.2, 2.6), DARK, "flat", line=False, shadow=False); g.dots([(x + d * 4, y - 2), (x + d * 4, y - 1)], "#c070ff" if not hit else "#ffffff"); g.px(x + .6 + d * 1.4, y + 6, INK)
    star(g, x + .6, y - 6, 2.6, VIOLET, 0, .8)
    for i in range(3):
        g.stroke([(17 + i * 5, 29 + t), (17 + i * 5, 33 + t)], "#c070ff", smooth=False)
    if hit:
        for i, r in enumerate((12, 20, 28)):
            g.stroke([along(48, 23, a)(r, 0) for a in range(60, 121, 10)], "#c070ff", smooth=False); g.stroke([along(49, 23, a)(r, 0) for a in range(60, 121, 10)], "#ffd0f0", 200, smooth=False)
    return g.image()


def altar_fire(p):
    g = fig(); floor(g, 24, 13); g.halo(24, 24, 22, "#fc7c14", 120); flame(g, 24, 38, 36, 25, p, FIRE, 5, 0); flame(g, 24, 38, 18, 12, p + 1, WHITE, 3, -.1); g.part(g.poly([(8, 34), (40, 34), (35, 41), (28, 43), (30, 45.6), (18, 45.6), (20, 43), (13, 41)]), BRONZE, "bevel", bevel=2, bias=0)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 15, 35), (24 + d * 21, 31), (24 + d * 20, 26)], [4, 3, .8]), BONE, "round", bias=.1)
    return g.image()


for _k in LEADERS:
    LOOKS.put(_k.title(), W(leader, kind=_k), {1: ("boss", "dot"), 2: ("boss", "slit"), 3: W(leader_shade, kind=_k), 4: HIDDEN}, old=16, tall=1.1)
LOOKS.put("Molek", W(molek), old=16, tall=1.2); LOOKS.put(["Balaam", "Balaam 1", "Balaam 2", "Balaam 3"], W(balaam), old=16, tall=1.1, restless=True)
for _k in ("red", "purple", "blue", "white", "yellow", "black", "green"):
    LOOKS.put("%s Cultist" % _k.title(), W(cultist, colour=_k), tall=1.4)
for _k in ("fire", "ice", "lightning"):
    LOOKS.put(_k.title() + " Demon", W(cult_demon, kind=_k), tall=1.4, restless=True)
LOOKS.put("Molek Flame", W(altar_fire), old=16, tall=1.0, restless=True)

# ---- the Void


def void_shade(p, great=False):
    """What was somebody, before the Void got round to them."""
    g = fig(); hit = p == 3; x, y = spook(g, p, VOID, 24, 19 if great else 21, 12.6 if great else 11, 27 if great else 24, 5, .2, 1.4); t = (0, -1.6, 1, 0)[p]; g.halo(24, 22 + t, 14, "#d01474", 50)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 11, 26 + t), (24 + d * 18, 30 + t - hit * 9), (24 + d * 21, 24 + t - hit * 11)], [6, 5, 1.4]), VOID, "round", bias=.4 - .4 * (d < 0))
        if great:
            for q, a in ((6, 16), (11, 44)):
                spike(g, 24 + d * q, 10 + t + q * .3, d * a, 11, 5, VOID, .4)
    g.part(g.ell(x, y, 7.4 + great, 5.4 + hit), DARK, "flat", bias=0); g.part(g.ell(x + 1, y, 4 + .6 * great), CORE, "round", bias=.5); g.part(g.ell(x + 1.4, y, 1.3, 3.2), DARK, "flat", line=False, shadow=False); g.dots([(x - 1, y - 2)], "#ffffff")
    if great:
        for q, yy in ((-7, 10), (6, 11), (-1, 14)):
            g.part(g.ell(24 + q, y + yy, 2.2, 1.6), CORE, "round", bias=.4); g.px(24 + q, y + yy, INK)
    for i in range(4):
        P = along(24, 24 + t, i * 90 + p * 20 + 30); g.part(g.poly([P(20, -1.4), P(23, 0), P(20, 1.4)]), VOID, "flat", bias=1, line=False, shadow=False)
    return g.image()


def void_fragment(p):
    g, t = fig(), (0, -1.6, 1, 0)[p]; g.halo(24, 24 + t, 21, "#5c3ccc", 110)
    for i in range(5):
        P = along(24, 24 + t, i * 72 + p * 14); g.part(g.poly([P(13, -3), P(19, -4), P(23, 0), P(18, 3)]), VOID, "bevel", bevel=1.4, bias=.3)
    g.part(g.poly([(24, 5 + t), (35, 14 + t), (37, 27 + t), (28, 41 + t), (15, 37 + t), (10, 22 + t), (14, 11 + t)]), VOID, "bevel", bevel=5, bias=.1); g.part(g.ell(24, 24 + t, 8, 6.4 + (p == 3) * 1.4), DARK, "flat"); g.part(g.ell(24.4, 24 + t, 5), CORE, "round", bias=.5); g.part(g.ell(25, 24 + t, 1.4, 4), DARK, "flat", line=False, shadow=False); g.dots([(22, 22 + t)], "#ffffff")
    return g.image()


LOOKS.put("Greater Void Shade", W(void_shade, great=True), old=16, tall=1.1, restless=True); LOOKS.put("Void Shade", W(void_shade), tall=1.35, restless=True); LOOKS.put("Void Fragment", W(void_fragment), tall=1.2, restless=True)
