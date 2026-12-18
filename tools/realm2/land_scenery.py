"""The lands' landmarks and their quests' lairs (tools/build_realm2.py): two solid models a land, and an
emblem painted across each lair's floor. Realm2EventPainter's lairs set them out."""
import math

from .big import C, R
from .camp_scenery import fx, magic, ring_runes, seg, starry
from .solid import (AMBER, BASALT, BLUE, BONE, CREAM, FIRE, GOLD, GREEN, GREY, ICE, IRON, LAMP, PALE, RED, SLIME, TEAL, VIOLET, WOOD, Kit, h2)

SAND = R("#4c3018", "#80582c", "#b88a4c", "#dcb878", "#f8e4b0")
CORAL = R("#5c1428", "#a82c44", "#e85c64", "#ff9c90", "#ffd8c8")
JADE = R("#08281c", "#105038", "#1c8458", "#44bc80", "#98ecb4")
CAP = R("#2c0c34", "#601c5c", "#a83484", "#e864a8", "#ffb0d0")
NIGHT = R("#080c24", "#141c48", "#283880", "#4c68c8", "#a0b8ff")
HOT = FIRE[1:]


def disc(k, x, y, z, r, uv, mat=None, n=10, squash=1.0):
    """A round face looking south."""
    ring = [(x + math.cos(2 * math.pi * q / n) * r, y, z + math.sin(2 * math.pi * q / n) * r * squash) for q in range(n)]
    k.face(ring, [(uv[0] + 16 + math.cos(2 * math.pi * q / n) * 15, uv[1] + 16 - math.sin(2 * math.pi * q / n) * 15) for q in range(n)], (x, y - 1, z), mat)


def eye_paint(k, iris, lid, slit=False):
    """A great eye as a material."""
    uv = k.mat("glow", iris)
    for y in range(32):
        for x in range(32):
            dx, dy = (x - 15.5) / 15.5, (y - 15.5) / 15.5
            d = math.hypot(dx, dy)
            edge = abs(dy) > 0.86 * (1 - dx * dx) ** 0.5 if abs(dx) < 1 else True
            c = C(lid) if edge else C("#f8ece0") if d > 0.62 else iris[0] if d > 0.54 else None
            if d <= 0.54:
                c = C("#08040c") if (abs(dx) < 0.1 and abs(dy) < 0.46 if slit else d < 0.22) else iris[min(len(iris) - 1, 1 + int((1 - d / 0.54) * (len(iris) - 1)))]
            if math.hypot(dx + 0.22, dy + 0.24) < 0.1:
                c = C("#ffffff")
            if 0.62 < d and not edge and h2(x // 2, y, 3) > 0.9:
                c = C("#e06050")
            k.img.putpixel((uv[0] + x, uv[1] + y), tuple(c[:3]) + (255,))
    return uv


# ------------------------------------------------------------------------------------------------ the Cubic Expanse


def prism_gate():
    """Cubes hung in an arch that nothing holds up, light between them."""
    k = Kit()
    blue, deep, lit = k.mat("gem", NIGHT), k.mat("stone", NIGHT[:4]), k.mat("glow", ICE[2:])
    for i in range(9):
        a = math.pi * i / 8
        x, z = -math.cos(a) * 1.05, 0.35 + math.sin(a) * 1.75
        s = 0.3 - 0.06 * math.sin(a) + (0.03 if i % 2 else 0)
        k.turned(x, 0, [(s * 1.35, z - s), (s * 1.35, z + s)], blue if i % 2 else deep, 4, turn=math.pi / 4 + i * 0.25)
        k.lid(x, 0, z + s, s * 1.35, lit if i % 2 else blue, 4, "Glow" if i % 2 else None, turn=math.pi / 4 + i * 0.25)
    k.turned(0, 0, [(0, 0.75), (0.26, 1.15), (0, 1.6)], lit, 4, "Glow")
    return k, k.img


def cube_stack():
    """Three cubes balanced corner on corner, a light caged in the topmost."""
    k = Kit()
    blue, viol, lit, top = k.mat("gem", NIGHT), k.mat("gem", VIOLET), k.mat("glow", VIOLET[2:]), k.mat("gem", ICE[1:])
    for z, s, t, m in ((0.0, 0.62, 0.2, blue), (0.82, 0.46, 0.95, viol), (1.45, 0.34, 0.5, blue)):
        k.turned(0, 0, [(s, z), (s, z + s * 1.25)], m, 4, turn=t)
        k.lid(0, 0, z + s * 1.25, s, top, 4, turn=t)
    for q in range(4):
        a = q * math.pi / 2 + 0.3
        k.turned(math.cos(a) * 0.72, math.sin(a) * 0.72, [(0, 1.0 + q * 0.16), (0.1, 1.12 + q * 0.16), (0, 1.26 + q * 0.16)], lit, 4, "Glow")
    k.turned(0, 0, [(0, 1.98), (0.2, 2.22), (0, 2.55)], lit, 4, "Glow")
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Watching Dark


def weeping_idol():
    """A pillar of black stone with an eye set in it that has wept down the front."""
    k = Kit()
    rock, flesh, tear = k.mat("rock", BASALT), k.mat("slime", R("#2c0810", "#5c1420", "#942834", "#c85850")), k.mat("glow", RED)
    eye = eye_paint(k, R("#4c0808", "#b82410", "#ff8c20", "#ffe060"), "#3c0c14", True)
    k.turned(0, 0, [(0.62, 0), (0.5, 0.2), (0.42, 1.0), (0.6, 1.4), (0.55, 2.0), (0.3, 2.45)], [rock, rock, rock, flesh, rock], 8)
    # the eye looks up a little, out of a socket of flesh
    n = 12
    for rr, y0, z0, m, g in ((0.6, 0.6, 1.62, flesh, None), (0.46, 0.68, 1.66, eye, "Glow")):
        ring = [(math.cos(2 * math.pi * q / n) * rr, y0 - math.sin(2 * math.pi * q / n) * rr * 0.4, z0 + math.sin(2 * math.pi * q / n) * rr * 0.75) for q in range(n)]
        k.face(ring, [(m[0] + 16 + math.cos(2 * math.pi * q / n) * 15, m[1] + 16 - math.sin(2 * math.pi * q / n) * 15) for q in range(n)], (0, -1, 0.5), g)
    k.quad((-0.1, 0.52, 1.35), (0.1, 0.52, 1.35), (0.06, 0.6, 0.1), (-0.06, 0.6, 0.1), tear, (0, -1, 0.7), "Glow")
    for s in (-1, 1):
        k.arc((s * 0.35, 0, 2.3), (s * 1.0, 0, 2.4), (s * 0.75, 0.1, 3.1), [0.16, 0.11, 0.02], rock, 5, 5)
    return k, k.img


def black_candles():
    """Candles burnt down into each other on a ram's skull."""
    k = Kit()
    wax, bone, fire, drip = k.mat("cloth", R("#180c14", "#341c28", "#58303c", "#80505c")), k.mat("bone", BONE), k.mat("glow", HOT), k.mat("slime", RED)
    k.turned(0, 0, [(0.6, 0), (0.45, 0.12), (0, 0.2)], drip, 9)
    k.turned(0, 0.25, [(0.16, 0.1), (0.27, 0.3), (0.2, 0.5), (0, 0.56)], bone, 7)
    k.slab([(-0.12, 0.45), (0.12, 0.45), (0.08, 0.72), (-0.08, 0.72)], 0.1, 0.3, bone)
    for s in (-1, 1):
        k.arc((s * 0.2, 0.2, 0.42), (s * 0.75, 0.2, 0.5), (s * 0.6, 0.5, 0.15), [0.09, 0.07, 0.02], bone, 5, 6)
    for x, y, h, r in ((-0.28, -0.12, 0.85, 0.1), (0.02, -0.28, 1.2, 0.12), (0.3, -0.1, 0.65, 0.1), (-0.46, 0.18, 0.4, 0.08), (0.48, 0.2, 0.45, 0.08)):
        k.turned(x, y, [(r * 1.5, 0), (r, 0.15), (r, h)], [drip, wax], 7)
        k.lid(x, y, h, r, drip, 7)
        k.turned(x, y, [(0.03, h + 0.04), (0.07, h + 0.13), (0, h + 0.34)], fire, 5, "Glow")
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Lost Lands


def fallen_colossus():
    """What's left of a giant of stone: its helm, sunk to the eyes, light still behind the slit."""
    k = Kit()
    stone, dark, glow, moss = k.mat("stone", R("#102028", "#24424c", "#3e6c74", "#64a09c", "#a0d8c8")), k.mat("rock", BASALT), k.mat("glow", TEAL[2:]), k.mat("rock", GREEN[:4])
    k.turned(0, 0, [(0.95, 0), (1.0, 0.5), (0.95, 1.1), (0.6, 1.6), (0, 1.85)], [stone, stone, stone, moss], 10, squash=0.9)
    k.box(-0.66, 0.6, 0.72, 0.66, 0.96, 0.98, dark)
    k.quad((-0.6, 0.97, 0.94), (0.6, 0.97, 0.94), (0.6, 0.97, 0.78), (-0.6, 0.97, 0.78), glow, (0, -1, 0.8), "Glow")
    k.box(-0.1, 0.7, 0, 0.1, 1.04, 1.25, stone)
    k.slab([(-0.1, 0.9), (0.1, 0.9), (0.1, -0.9), (-0.1, -0.9)], 1.45, 2.15, stone, moss)
    for s in (-1, 1):
        k.arc((s * 0.85, 0, 1.0), (s * 1.6, 0, 1.2), (s * 1.35, 0.1, 2.1), [0.22, 0.15, 0.03], stone, 6, 6)
    return k, k.img


def soul_beacon():
    """A sentry's beacon: an iron basket on a fluted post, cold fire in it, a shield hung below."""
    k = Kit()
    stone, iron, fire, shield = k.mat("stone", GREY), k.mat("iron", IRON), k.mat("glow", TEAL[1:]), k.mat("iron", TEAL[:4])
    k.box(-0.36, -0.36, 0, 0.36, 0.36, 0.2, stone)
    k.turned(0, 0, [(0.24, 0.2), (0.15, 0.4), (0.13, 1.45), (0.22, 1.55)], [stone, stone, iron], 8)
    for q in range(6):
        a = q * math.pi / 3
        k.arc((math.cos(a) * 0.15, math.sin(a) * 0.15, 1.5), (math.cos(a) * 0.5, math.sin(a) * 0.5, 1.6), (math.cos(a) * 0.3, math.sin(a) * 0.3, 2.1), [0.04, 0.04, 0.02], iron, 4, 4)
    k.turned(0, 0, [(0.12, 1.58), (0.26, 1.78), (0.16, 2.15), (0, 2.6)], fire, 7, "Glow")
    k.slab([(-0.22, 0.17), (0.22, 0.17), (0.22, 0.24), (-0.22, 0.24)], 0.75, 1.3, shield)
    k.turned(0, 0.25, [(0.0, 0.92), (0.08, 1.02), (0, 1.12)], fire, 5, "Glow")
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Tidepools


def giant_clam():
    """A clam as big as a cart, ajar, its pearl lit from inside."""
    k = Kit()
    shell, flesh, pearl = k.mat("stripes", R("#5c3048", "#a05c7c", "#e0a0b0", "#ffe0d8"), other=CREAM), k.mat("slime", CORAL), k.mat("glow", R("#a0d0e0", "#e0f4ff", "#ffffff"))
    n = 9
    rim = [(math.cos(math.pi * i / (n - 1)) * 0.95, math.sin(math.pi * i / (n - 1)) * 0.75) for i in range(n)]
    for i in range(n - 1):
        (x0, y0), (x1, y1) = rim[i], rim[i + 1]
        w0, w1 = 0.16 * (i % 2), 0.16 * ((i + 1) % 2)
        u = shell[0] + 1 + i * 3.6
        # the lower half, a bowl; the upper, raised behind
        k.face([(0, -0.35, 0.02), (x0, y0 - 0.15, 0.4 + w0), (x1, y1 - 0.15, 0.4 + w1)], [(shell[0] + 16, shell[3] - 1), (u, shell[1] + 1), (u + 3, shell[1] + 1)], (0, 0, 0.8))
        k.face([(0, -0.45, 0.35), (x0, -0.45 + y0 * 0.45, 0.55 + y0 * 1.5 + w0), (x1, -0.45 + y1 * 0.45, 0.55 + y1 * 1.5 + w1)], [(shell[0] + 16, shell[3] - 1), (u, shell[1] + 1), (u + 3, shell[1] + 1)], (0, 1.5, 0.2))
        k.face([(0, -0.44, 0.37), (x0 * 0.94, -0.42 + y0 * 0.43, 0.55 + y0 * 1.42 + w0), (x1 * 0.94, -0.42 + y1 * 0.43, 0.55 + y1 * 1.42 + w1)], [(flesh[0] + 16, flesh[3] - 1), (flesh[0] + 1 + i * 3.6, flesh[1] + 1), (flesh[0] + 4 + i * 3.6, flesh[1] + 1)], (0, -2, 1.2))
    k.turned(0, 0, [(0.8, 0.28), (0.6, 0.42), (0, 0.46)], flesh, 10, squash=0.7)
    k.turned(0, 0.08, [(0.14, 0.42), (0.27, 0.6), (0.2, 0.82), (0, 0.92)], pearl, 9, "Glow")
    return k, k.img


def coral_arch():
    """Corals grown into an arch, anemones lit along it."""
    k = Kit()
    red, gold, weed, lit = k.mat("rock", CORAL), k.mat("rock", AMBER[1:]), k.mat("rock", GREEN), k.mat("glow", TEAL[1:])
    k.turned(-0.85, 0, [(0.45, 0), (0.28, 0.3), (0, 0.5)], red, 7)
    k.turned(0.85, 0, [(0.42, 0), (0.26, 0.3), (0, 0.5)], gold, 7)
    k.arc((-0.85, 0, 0.1), (-0.8, 0, 2.6), (0.35, 0, 2.0), [0.27, 0.2, 0.12], red, 7, 8)
    k.arc((0.85, 0, 0.1), (0.9, 0, 2.2), (-0.1, 0.1, 2.15), [0.24, 0.18, 0.1], gold, 7, 8)
    for a, t, b, m in (((-0.8, 0, 1.0), (-1.2, 0, 1.2), (-1.25, 0.1, 1.9), red), ((-0.6, 0, 1.6), (-0.8, 0, 2.2), (-0.6, 0, 2.6), red), ((0.85, 0, 1.0), (1.3, 0, 1.1), (1.25, 0.1, 1.8), gold), ((0.2, 0, 2.05), (0.4, 0, 2.5), (0.3, 0, 2.8), red), ((0.6, 0, 1.7), (0.9, 0, 2.1), (0.8, 0, 2.5), gold)):
        k.arc(a, t, b, [0.12, 0.09, 0.04], m, 5, 5)
    for x, y, z in ((-1.25, 0.1, 1.95), (1.25, 0.1, 1.85), (0.3, 0, 2.82), (-0.6, 0, 2.62), (-0.45, 0.35, 0.2), (0.55, 0.35, 0.18)):
        k.turned(x, y, [(0.05, z - 0.08), (0.12, z + 0.04), (0, z + 0.14)], lit, 6, "Glow")
    for x in (-0.6, 0.35, 1.2):
        k.arc((x, 0.3, 0), (x + 0.2, 0.3, 0.4), (x - 0.05, 0.35, 0.8), [0.06, 0.05, 0.02], weed, 4, 5)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Wreck Coast


def ship_prow():
    """A ship's bow run up the beach on its side, ribs bare where it broke, two gunports still lit, a
    maid of gold under its sprit. Three tiles wide, its side to the south."""
    k = Kit()
    hull, trim, gold, lamp, dark = k.mat("wood", WOOD), k.mat("wood", PALE), k.mat("glow", GOLD[1:4]), k.mat("glow", TEAL[1:]), k.mat("wood", WOOD[:3])
    keel = [(-1.2, 0.5, 1.0), (-0.5, 0.55, 1.1), (0.3, 0.5, 1.3), (0.95, 0.25, 1.65), (1.35, 0.0, 2.1)]      # x, half width, gunwale
    for (x0, w0, z0), (x1, w1, z1) in zip(keel, keel[1:]):
        for s in (-1, 1):
            k.quad((x0, s * w0, z0), (x1, s * w1, z1), (x1 - 0.12 * (x1 > 0.5), s * w1 * 0.45, 0.02 + max(0, x1 - 0.9) * 0.9), (x0 - 0.12 * (x0 > 0.5), s * w0 * 0.45, 0.02 + max(0, x0 - 0.9) * 0.9), hull, (x0, 0, 0.5))
            k.beam((x0, s * w0, z0), (x1, s * w1, z1), 0.12, trim)
        k.quad((x0, -w0, z0 - 0.15), (x1, -w1, z1 - 0.15), (x1, w1, z1 - 0.15), (x0, w0, z0 - 0.15), dark, (x0, 0, 0))
    for x, z in ((-0.75, 0.62), (0.0, 0.72)):
        k.quad((x - 0.14, 0.5, z + 0.14), (x + 0.14, 0.5, z + 0.14), (x + 0.14, 0.44, z - 0.12), (x - 0.14, 0.44, z - 0.12), lamp, (x, -1, z), "Glow")
    for i, x in enumerate((-1.25, -1.5)):
        for s in (-1, 1):
            k.arc((x, 0, 0.05), (x, s * 0.75, 0.1), (x, s * 0.5, 1.25 - i * 0.35), [0.08, 0.07, 0.04], trim, 5, 5)
    k.beam((1.1, 0, 1.75), (2.0, 0, 2.6), 0.13, trim)
    k.turned(1.5, 0.12, [(0.05, 1.1), (0.16, 1.35), (0.1, 1.55), (0.15, 1.72), (0, 1.9)], gold, 7)
    k.turned(-0.2, 0, [(0.14, 0.95), (0.1, 2.1), (0.02, 2.4)], trim, 7)
    k.beam((-0.65, 0.05, 1.75), (0.25, 0.05, 1.95), 0.08, trim)
    cloth = k.mat("cloth", TEAL[:4])
    k.face([(-0.6, 0.1, 1.72), (0.2, 0.1, 1.9), (0.1, 0.2, 1.2), (-0.15, 0.2, 1.45), (-0.4, 0.2, 1.1)], [(cloth[0] + u, cloth[1] + v) for u, v in ((1, 1), (31, 1), (27, 28), (17, 20), (8, 30))], (0, -1, 1.5))
    return k, k.img


def deck_cannon():
    """A ship's gun on its carriage with shot stacked by it, a green light down the barrel."""
    k = Kit()
    iron, wood, gold, glow = k.mat("iron", IRON), k.mat("wood", WOOD), k.mat("glow", GOLD[1:4]), k.mat("glow", TEAL[1:])
    k.box(-0.34, -0.6, 0.14, 0.34, 0.35, 0.4, wood)
    for s in (-1, 1):
        k.box(s * 0.36 - 0.06, -0.6, 0.14, s * 0.36 + 0.06, 0.3, 0.66, wood)
        for y in (-0.45, 0.2):
            k.tube([(s * 0.36, y, 0.16), (s * 0.5, y, 0.16)], [0.16, 0.16], iron, 8)
            k.lid(s * 0.5, y, 0.16, 0.01, gold, 4)
    k.tube([(0, -0.75, 0.62), (0, -0.55, 0.66), (0, 0.2, 0.78), (0, 0.8, 0.88), (0, 0.95, 0.9)], [0.2, 0.28, 0.24, 0.18, 0.24], iron, 9)
    for y, z, r in ((-0.35, 0.69, 0.29), (0.35, 0.81, 0.24)):
        k.tube([(0, y - 0.04, z), (0, y + 0.04, z)], [r, r], gold, 9)
    disc(k, 0, 0.98, 0.9, 0.16, glow, "Glow", 9)
    for x, y, z in ((0.62, 0.45, 0), (0.86, 0.45, 0), (0.74, 0.65, 0), (0.74, 0.52, 0.18)):
        k.turned(x, y, [(0.06, z), (0.12, z + 0.1), (0.08, z + 0.2), (0, z + 0.23)], iron, 7)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Sunken Tombs


def sarcophagus():
    """A gilded sarcophagus stood on end, its lid slid aside: somebody is up."""
    k = Kit()
    gold, sand, dark = k.mat("stripes", GOLD[1:], other=BLUE), k.mat("stone", SAND), k.mat("glow", R("#02060c", "#06202c", "#0c5060", "#28a0a0"))
    g, d, b, l, t, w = C("#f6c640"), C("#945410"), C("#1c3c8c"), C("#58a0e8"), C("#28a888"), C("#fff2a0")
    lid = k.paint(["..bggggggb..", ".bgbggggbgb.", "bgbggwwggbgb", "bbgwddddwgbb", "bggdggggdggb", "bgwlbggblwgb", "bbgggddgggbb", "bgbgggggggbb", "bbbggddggbbb", "gbbbggggbbbg", "ggtttddtttgg", "gttbbttbbttg",
                   "ggbttbbttbgg", "gwwgttttgwwg", "gddwwggwwddg", "gggddwwddggg", "bbbbgddgbbbb", "gwgwgbbgwgwg", "bbbbgbbgbbbb", "gwgwgbbgwgwg", "bbbbgbbgbbbb", ".gwwgbbgwwg.", ".bbbgbbgbbb.", "..ggggggggg."],
                  {"g": g, "d": d, "b": b, "l": l, "t": t, "w": w}, d)
    k.box(-0.75, -0.5, 0, 0.75, 0.5, 0.22, sand, lid=False)
    k.quad((-0.75, 0.12, 0.22), (0.95, 0.12, 0.22), (0.95, 0.5, 0.22), (-0.75, 0.5, 0.22), sand, (0, 0, 0))
    k.slab([(-0.5, 0.1), (0.5, 0.1), (0.5, -0.4), (-0.5, -0.4)], 0.22, 2.15, gold)
    k.quad((-0.4, 0.12, 2.05), (0.4, 0.12, 2.05), (0.34, 0.12, 0.3), (-0.34, 0.12, 0.3), dark, (0, -1, 1), "Glow")
    k.slab([(0.0, 0.26), (0.9, 0.46), (0.86, 0.3), (0.02, 0.12)], 0.22, 2.2, gold)
    k.quad((-0.02, 0.28, 2.2), (0.9, 0.48, 2.2), (0.9, 0.48, 0.22), (-0.02, 0.28, 0.22), lid, (0.5, -1, 1))
    return k, k.img


def sun_disc():
    """A disc of beaten gold between two cobras of stone; noon burns in it at any hour."""
    k = Kit()
    sand, gold, sun, blue = k.mat("stone", SAND), k.mat("coins", GOLD), k.mat("glow", LAMP), k.mat("stripes", BLUE, other=GOLD[1:])
    k.box(-0.7, -0.35, 0, 0.7, 0.35, 0.25, sand)
    k.box(-0.5, -0.25, 0.25, 0.5, 0.25, 0.45, sand)
    k.tube([(0, -0.1, 1.45), (0, 0.1, 1.45)], [0.72, 0.72], gold, 14)
    disc(k, 0, 0.11, 1.45, 0.72, gold, None, 14)
    disc(k, 0, 0.13, 1.45, 0.5, sun, "Glow", 14)
    for q in range(10):
        a = math.pi * 2 * q / 10
        k.tube([(math.cos(a) * 0.7, 0, 1.45 + math.sin(a) * 0.7), (math.cos(a) * 1.0, 0, 1.45 + math.sin(a) * 1.0)], [0.08, 0.02], gold, 4)
    for s in (-1, 1):
        k.arc((s * 0.6, 0.15, 0.25), (s * 1.15, 0.2, 0.6), (s * 0.75, 0.25, 1.05), [0.14, 0.13, 0.1], blue, 6, 6)
        k.turned(s * 0.75, 0.28, [(0.08, 0.95), (0.2, 1.15), (0.1, 1.35), (0, 1.4)], blue, 6, squash=0.5)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Bonefields


def giant_skull():
    """A giant's skull, jaw in the dirt, coals where its thoughts were."""
    k = Kit()
    bone, dark, fire = k.mat("bone", BONE), k.mat("rock", R("#100408", "#240a10", "#3c141a")), k.mat("glow", HOT)
    k.turned(0, -0.15, [(0.55, 0.35), (0.85, 0.7), (0.95, 1.2), (0.7, 1.65), (0, 1.85)], bone, 11, squash=0.95)
    k.slab([(-0.5, 0.3), (0.5, 0.3), (0.42, 0.82), (-0.42, 0.82)], 0.4, 0.8, bone)
    k.slab([(-0.5, 0.2), (0.5, 0.2), (0.4, 0.95), (-0.4, 0.95)], 0, 0.2, bone)
    for i in range(6):
        x = -0.35 + i * 0.14
        k.box(x - 0.05, 0.78, 0.2, x + 0.05, 0.86, 0.36, bone)
        k.box(x - 0.05, 0.84, 0.18, x + 0.05, 0.93, 0.3, bone)
    for s in (-1, 1):
        disc(k, s * 0.36, 0.72, 1.12, 0.25, dark, None, 9)
        disc(k, s * 0.36, 0.74, 1.1, 0.13, fire, "Glow", 7)
        k.arc((s * 0.8, 0.1, 0.9), (s * 0.95, 0.5, 0.75), (s * 0.5, 0.75, 0.75), [0.1, 0.08, 0.06], bone, 5, 4)
    k.face([(0, 0.8, 1.0), (-0.1, 0.84, 0.78), (0.1, 0.84, 0.78)], [(dark[0] + 16, dark[1] + 4), (dark[0] + 8, dark[1] + 28), (dark[0] + 24, dark[1] + 28)], (0, -1, 0.9))
    for x, y in ((-0.5, -0.1), (0.1, -0.3), (0.45, 0.05)):
        k.turned(x, y, [(0.05, 1.7), (0.1, 1.82), (0, 2.1)], fire, 5, "Glow")
    return k, k.img


def bone_arch():
    """Two tusks crossed over a hanging cage of ribs, a brazier of blood in it."""
    k = Kit()
    bone, iron, blood, dark = k.mat("bone", BONE), k.mat("iron", IRON), k.mat("glow", RED[1:] + R("#ff9070")), k.mat("rock", RED[:3])
    for s in (-1, 1):
        k.turned(s * 1.0, 0, [(0.4, 0), (0.28, 0.25), (0, 0.4)], dark, 7)
        k.arc((s * 1.0, 0, 0.1), (s * 1.3, 0, 2.6), (-s * 0.25, 0, 2.7), [0.25, 0.2, 0.04], bone, 7, 9)
        for z in (0.6, 1.1, 1.6):
            k.arc((s * 1.08, 0, z), (s * 1.5, 0.1, z + 0.1), (s * 1.45, 0.15, z + 0.45), [0.08, 0.06, 0.01], bone, 4, 4)
    for z in (1.9, 2.15):
        k.box(-0.025, -0.025, z - 0.25, 0.025, 0.025, z, iron)
    k.turned(0, 0, [(0.1, 0.85), (0.3, 1.05), (0.34, 1.25)], iron, 7)
    k.turned(0, 0, [(0.28, 1.22), (0.2, 1.4), (0, 1.7)], blood, 7, "Glow")
    for q in range(3):
        a = q * 2.1 + 0.5
        k.beam((math.cos(a) * 0.3, math.sin(a) * 0.3, 1.25), (0, 0, 1.85), 0.03, iron)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Jade Garden


def torii():
    """A red gate to nowhere, a braided rope and paper charms across it."""
    k = Kit()
    red, black, rope, paper, jade = k.mat("wood", R("#4c0c0c", "#8c1c14", "#c83420", "#f06840")), k.mat("wood", BASALT), k.mat("cloth", PALE), k.mat("cloth", CREAM), k.mat("glow", JADE[2:])
    for s in (-1, 1):
        k.turned(s * 0.95, 0, [(0.24, 0), (0.2, 0.2), (0.16, 0.22), (0.13, 2.2)], [black, black, red], 8)
    k.box(-1.3, -0.09, 1.65, 1.3, 0.09, 1.83, red)
    n = 8
    for i in range(n):
        x0, x1 = -1.55 + 3.1 * i / n, -1.55 + 3.1 * (i + 1) / n
        z = lambda x: 2.2 + 0.16 * (x / 1.55) ** 2
        for lo, hi, w, m in ((0, 0.18, 0.12, red), (0.18, 0.3, 0.18, black)):
            k.quad((x0, w, z(x0) + hi), (x1, w, z(x1) + hi), (x1, w, z(x1) + lo), (x0, w, z(x0) + lo), m, (0, -1, 2))
            k.quad((x0, -w, z(x0) + hi), (x1, -w, z(x1) + hi), (x1, -w, z(x1) + lo), (x0, -w, z(x0) + lo), m, (0, 1, 2))
            if m is black:
                k.quad((x0, -w, z(x0) + hi), (x1, -w, z(x1) + hi), (x1, w, z(x1) + hi), (x0, w, z(x0) + hi), m, (0, 0, 0))
    k.box(-0.13, -0.11, 1.83, 0.13, 0.11, 2.2, jade, mat="Glow")
    k.arc((-0.85, 0.1, 1.6), (0, 0.1, 1.15), (0.85, 0.1, 1.6), [0.05, 0.09, 0.05], rope, 6, 8)
    for x, z in ((-0.5, 1.35), (0, 1.25), (0.5, 1.35)):
        k.flag(x - 0.07, 0.16, z - 0.35, z - 0.02, 0.14, paper)
    return k, k.img


def temple_bell():
    """A jade-bronze bell in a frame under a little curved roof."""
    k = Kit()
    wood, bell, gold, tile = k.mat("wood", R("#4c0c0c", "#8c1c14", "#c83420", "#f06840")), k.mat("scales", JADE), k.mat("glow", GOLD[1:4]), k.mat("scales", BASALT)
    k.box(-0.7, -0.5, 0, 0.7, 0.5, 0.15, k.mat("stone", GREY))
    for x in (-0.55, 0.55):
        for y in (-0.35, 0.35):
            k.beam((x, y, 0.15), (x * 0.9, y * 0.9, 2.1), 0.1, wood)
    k.turned(0, 0, [(0.85, 2.05), (0.5, 2.25), (0.12, 2.6)], tile, 4, turn=math.pi / 4)
    k.turned(0, 0, [(0.12, 2.57), (0.14, 2.7), (0, 2.9)], gold, 6)
    k.turned(0, 0, [(0.46, 0.35), (0.42, 0.5), (0.38, 1.1), (0.26, 1.4), (0, 1.48)], [gold, bell, bell, gold], 10)
    k.turned(0, 0, [(0.41, 0.75), (0.41, 0.85)], gold, 10)
    k.box(-0.03, -0.03, 1.45, 0.03, 0.03, 2.1, gold)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Dragon's Roost


def dragon_ribs():
    """The ribs of something that was bigger than the Matriarch, standing over the ash."""
    k = Kit()
    bone, ash = k.mat("bone", BONE), k.mat("rock", BASALT)
    k.turned(0, 0, [(1.1, 0), (0.7, 0.15), (0, 0.25)], ash, 9, squash=0.8)
    for i, y in enumerate((-0.75, -0.35, 0.05, 0.45)):
        h = 2.5 - abs(i - 1.2) * 0.35
        k.turned(0, y, [(0.14, 0.12), (0.2, 0.3), (0.1, 0.5), (0, 0.72)], bone, 6)
        for s in (-1, 1):
            k.arc((s * 0.1, y, 0.25), (s * 1.75, y, 0.55 + h * 0.3), (s * 0.3, y + 0.15, h), [0.14, 0.12, 0.03], bone, 5, 8)
    return k, k.img


def fire_geyser():
    """A cone of slag with the mountain's fire standing up out of it."""
    k = Kit()
    rock, lava, fire = k.mat("rock", BASALT), k.mat("lava", FIRE), k.mat("glow", HOT)
    k.turned(0, 0, [(0.85, 0), (0.7, 0.25), (0.4, 0.8), (0.3, 0.95)], [rock, rock, rock], 9)
    for q in range(4):
        a = q * 1.6 + 0.8
        c, s = math.cos(a), math.sin(a)
        k.quad((c * 0.32 - s * 0.07, s * 0.32 + c * 0.07, 0.95), (c * 0.32 + s * 0.07, s * 0.32 - c * 0.07, 0.95), (c * 0.88 + s * 0.12, s * 0.88 - c * 0.12, 0.02), (c * 0.88 - s * 0.12, s * 0.88 + c * 0.12, 0.02), lava, (0, 0, 0.1), "Glow")
    k.lid(0, 0, 0.94, 0.3, lava, 9, "Glow")
    k.turned(0, 0, [(0.2, 0.95), (0.26, 1.3, 0.04, 0), (0.15, 1.8, -0.05, 0), (0, 2.5, 0.08, 0)], fire, 7, "Glow")
    for x, y, h in ((-0.6, 0.45, 0.5), (0.65, 0.35, 0.6), (0.3, -0.7, 0.8)):
        k.crystal(x, y, h, 0.14, rock, (x * 0.3, y * 0.3))
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Forgotten Kingdom


def broken_throne():
    """A throne split down its back, the crown still on the seat."""
    k = Kit()
    stone, gold, cloth, glow = k.mat("stone", R("#14142c", "#2a2c50", "#484c7c", "#7078ac", "#a8b0dc")), k.mat("glow", GOLD[1:4]), k.mat("cloth", RED), k.mat("glow", NIGHT[2:])
    k.box(-0.95, -0.75, 0, 0.95, 0.95, 0.16, stone)
    k.box(-0.75, -0.65, 0.16, 0.75, 0.7, 0.32, stone)
    k.box(-0.5, -0.5, 0.32, 0.5, 0.35, 0.78, stone, top=cloth)
    k.quad((-0.28, 0.36, 0.79), (0.28, 0.36, 0.79), (0.28, 0.97, 0.17), (-0.28, 0.97, 0.17), cloth, (0, 0, 0))
    for s in (-1, 1):
        k.box(s * 0.55 - 0.1, -0.5, 0.32, s * 0.55 + 0.1, 0.4, 1.08, stone, top=gold)
        k.turned(s * 0.55, 0.36, [(0.1, 1.08), (0.15, 1.2), (0, 1.34)], gold, 6)
    k.slab([(-0.62, -0.5), (-0.06, -0.5), (-0.06, -0.72), (-0.62, -0.72)], 0.32, 2.5, stone)
    k.slab([(0.08, -0.5), (0.62, -0.5), (0.62, -0.72), (0.08, -0.72)], 0.32, 1.75, stone)
    k.turned(-0.36, -0.6, [(0.2, 2.5), (0.12, 2.8), (0, 3.15)], gold, 5)
    k.quad((-0.5, -0.49, 2.3), (-0.14, -0.49, 2.3), (-0.14, -0.49, 0.85), (-0.5, -0.49, 0.85), cloth, (0, -2, 1))
    k.quad((-0.05, -0.6, 2.3), (0.07, -0.6, 1.8), (0.07, -0.6, 0.8), (-0.05, -0.6, 0.8), glow, (0, -2, 1), "Glow")
    k.turned(0, 0.05, [(0.15, 0.8), (0.15, 0.9), (0.18, 1.02)], gold, 8)
    for q in range(5):
        a = q * 2 * math.pi / 5 + 0.3
        k.turned(math.cos(a) * 0.17, 0.05 + math.sin(a) * 0.17, [(0.04, 1.0), (0, 1.16)], gold, 4)
    return k, k.img


def kings_banner():
    """The kingdom's colours on a lance in a heap of shields, torn, and lit from nowhere."""
    k = Kit()
    iron, gold, wood = k.mat("iron", IRON[1:]), k.mat("glow", GOLD[1:4]), k.mat("wood", WOOD)
    v, d, g, w = C("#343c90"), C("#1c2058"), C("#f6c640"), C("#fff2a0")
    cloth = k.paint(["gggggggggggggggg", "vvvvvvvvvvvvvvvv", "vdvvvvvvvvvvvvdv", "vvvvvgvwwvgvvvvv", "vvvvvggwwggvvvvv", "vvvvvggggggvvvvv", "vvvvvggggggvvvvv", "vdvvvvvvvvvvvvdv", "vvvvvvvwwvvvvvvv", "vvvvvvvwwvvvvvvv", "vvvvvwwwwwwvvvvv",
                     "vvvvvvvwwvvvvvvv", "vvvvvvvwwvvvvvvv", "vdvvvvvwwvvvvvdv", "vvvvvvvwwvvvvvvv", "vvvvvvvvvvvvvvvv", "vvvvvvvvvvvvvvvv", "vvdvvvvvvvvvvdvv", "v.vvvdvvvvvvvvvv", "..vvv.vvvvdvvv.v", "..vv..vvvv.vvv..", "...v...vv...v..."],
                    {"v": v, "d": d, "g": g, "w": w})
    k.turned(0, 0, [(0.5, 0), (0.3, 0.2), (0, 0.3)], k.mat("rock", GREY), 8)
    k.turned(0, 0, [(0.07, 0.1), (0.05, 2.9)], wood, 6)
    k.turned(0, 0, [(0.02, 2.88), (0.13, 3.02), (0, 3.45)], gold, 4)
    k.beam((-0.62, 0, 2.65), (0.62, 0, 2.65), 0.07, gold)
    k.flag(-0.55, 0.07, 0.75, 2.62, 1.1, cloth)
    for x, y, t in ((-0.42, 0.3, 0.1), (0.4, 0.35, -0.1), (0.0, 0.5, 0)):
        k.slab([(x - 0.2, y), (x + 0.2, y + t), (x + 0.2, y + 0.07 + t), (x - 0.2, y + 0.07)], 0.05, 0.55, iron)
        disc(k, x, y + 0.12, 0.32, 0.08, gold)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Honey Meadow


def royal_hive():
    """A skep as tall as a house, its door lit, honey running down it, a gilt crown for a cap."""
    k = Kit()
    straw, dark, honey, gold = k.mat("scales", AMBER[1:] + R("#fff0b0")), k.mat("scales", AMBER[:4]), k.mat("glow", AMBER[2:] + R("#fff8c8")), k.mat("glow", GOLD[1:4])
    rings = [(0.95, 0), (1.05, 0.3), (0.92, 0.34), (1.0, 0.72), (0.86, 0.76), (0.88, 1.14), (0.68, 1.18), (0.66, 1.5), (0.42, 1.55), (0.36, 1.8), (0, 2.0)]
    k.turned(0, 0, rings, [straw, dark] * 5, 12)
    disc(k, 0, 1.06, 0.46, 0.3, honey, "Glow", 9)
    for q in range(5):
        a = math.pi * (0.12 + q * 0.19)
        c, s = math.cos(a), math.sin(a)
        l = 0.5 + 0.35 * (q % 2)
        k.tube([(c * 0.72, s * 0.72, 1.5), (c * 0.95, s * 0.95, 1.1), (c * 1.04, s * 1.04, 1.1 - l)], [0.1, 0.09, 0.05], honey, 5, "Glow")
    k.turned(0, 0, [(0.3, 1.88), (0.36, 2.15)], gold, 8)
    for q in range(6):
        a = q * math.pi / 3
        k.turned(math.cos(a) * 0.34, math.sin(a) * 0.34, [(0.08, 2.1), (0, 2.4)], gold, 4)
    return k, k.img


def honey_vat():
    """A cut comb of six great cells, some full and shining, some sealed."""
    k = Kit()
    wax, honey, cap = k.mat("scales", AMBER[1:]), k.mat("glow", AMBER[2:] + R("#fff8c8")), k.mat("cloth", R("#b06414", "#eca42c", "#ffd870", "#fff0b0"))
    for i, (x, y, h) in enumerate(((0, 0, 0.75), (0.62, 0.36, 0.5), (0.62, -0.36, 0.95), (0, -0.72, 1.25), (-0.62, -0.36, 1.0), (-0.62, 0.36, 0.4))):
        k.turned(x, y, [(0.4, 0), (0.4, h)], wax, 6)
        k.lid(x, y, h, 0.4, wax, 6)
        k.lid(x, y, h + 0.01, 0.31, cap if i in (3, 5) else honey, 6, None if i in (3, 5) else "Glow")
    k.tube([(-0.1, 0.36, 0.72), (-0.1, 0.42, 0.5), (-0.1, 0.46, 0.1)], [0.08, 0.07, 0.04], honey, 5, "Glow")
    k.tube([(0.68, 0.72, 0.48), (0.68, 0.78, 0.15)], [0.07, 0.04], honey, 5, "Glow")
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Thieves' Bazaar


def treasure_cart():
    """A barrow of somebody's treasury, overloaded, one wheel already gone."""
    k = Kit()
    wood, coins, gold, iron, gem, cloth = k.mat("wood", WOOD), k.mat("coins", GOLD), k.mat("glow", GOLD[1:4]), k.mat("iron", IRON), k.mat("glow", RED[1:] + R("#ffb0a0")), k.mat("cloth", VIOLET[:4])
    k.slab([(-0.85, 0.5), (0.75, 0.5), (0.85, -0.5), (-0.75, -0.5)], 0.35, 0.75, wood)
    k.turned(0, 0, [(0.78, 0.72), (0.55, 1.0), (0.2, 1.25), (0, 1.32)], coins, 10, squash=0.65, plan=0.9)
    k.tube([(-0.6, 0.52, 0.36), (-0.6, 0.64, 0.36)], [0.36, 0.36], wood, 10)
    disc(k, -0.6, 0.65, 0.36, 0.34, iron)
    k.tube([(0.5, 0.75, 0.06), (0.5, 0.75, 0.14)], [0.36, 0.36], iron, 10)
    k.beam((0.7, 0.3, 0.45), (1.5, 0.45, 0.06), 0.09, wood)
    k.beam((0.7, -0.3, 0.45), (1.5, -0.2, 0.06), 0.09, wood)
    k.turned(0.15, 0.1, [(0.05, 1.12), (0.12, 1.2), (0.03, 1.3), (0.15, 1.5), (0.16, 1.62)], gold, 7)
    k.turned(-0.35, 0.2, [(0, 0.95), (0.13, 1.1), (0, 1.3)], gem, 5, "Glow")
    k.quad((-0.8, 0.52, 0.72), (-0.1, 0.52, 0.8), (-0.2, 0.58, 0.3), (-0.75, 0.58, 0.45), cloth, (0, -1, 0.5))
    k.turned(0.15, 0.85, [(0.34, 0), (0.2, 0.12), (0, 0.2)], coins, 8, plan=0.5)
    return k, k.img


def golden_idol():
    """A golden idol on a plinth worn by greedy hands, emeralds for eyes."""
    k = Kit()
    stone, gold, green, shade = k.mat("stone", SAND), k.mat("coins", GOLD), k.mat("glow", R("#0c6c38", "#28d070", "#c0ffd8")), k.mat("glow", GOLD[:3])
    k.box(-0.55, -0.45, 0, 0.55, 0.45, 0.2, stone)
    k.box(-0.42, -0.34, 0.2, 0.42, 0.34, 0.75, stone)
    k.turned(0, 0, [(0.45, 0.75), (0.4, 0.95), (0.3, 1.1), (0.36, 1.45), (0.14, 1.62)], gold, 8, squash=0.8)
    k.turned(0, 0.03, [(0.2, 1.58), (0.32, 1.78), (0.3, 2.05), (0.12, 2.3), (0, 2.42)], gold, 8, squash=0.85)
    for s in (-1, 1):
        k.arc((s * 0.34, 0, 1.4), (s * 0.75, 0.1, 1.1), (s * 0.2, 0.36, 1.15), [0.1, 0.09, 0.08], gold, 5, 5)
        disc(k, s * 0.13, 0.31, 1.9, 0.075, green, "Glow", 6)
        k.turned(s * 0.3, 0.2, [(0.14, 0.75), (0.17, 0.88), (0, 1.0)], gold, 6)
        k.turned(s * 0.36, 0, [(0.05, 1.7), (0.1, 1.85), (0, 2.0)], shade, 5)
    k.box(-0.12, 0.27, 1.68, 0.12, 0.33, 1.74, shade)
    k.turned(0, 0.4, [(0, 1.1), (0.12, 1.25), (0, 1.42)], green, 6, "Glow")
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Starfall Crater


def fallen_star():
    """A star with its points in the ground and its light not out."""
    k = Kit()
    rock, star, core = k.mat("rock", NIGHT), k.mat("glow", R("#d08020", "#ffc840", "#fff0a0", "#ffffff")), k.mat("gem", NIGHT[1:])
    for q in range(9):
        a = q * 2 * math.pi / 9
        k.crystal(math.cos(a) * 0.95, math.sin(a) * 0.85, 0.35 + 0.3 * (q % 3 == 0), 0.22, rock if q % 2 else core, (math.cos(a) * 0.35, math.sin(a) * 0.35))
    for q in range(5):
        a = math.pi / 2 + 0.3 + q * 2 * math.pi / 5
        c, s = math.cos(a), math.sin(a)
        k.tube([(0, 0, 0.95), (c * 0.45, 0.05, 0.95 + s * 0.45), (c * 1.15, 0.1, 0.95 + s * 1.15)], [0.3, 0.28, 0.02], star, 5, "Glow")
    k.turned(0, 0, [(0.2, 0.6), (0.4, 0.95), (0.2, 1.3), (0, 1.38)], star, 8, "Glow")
    return k, k.img


def orrery():
    """Rings of brass that still turn about a little sun, planets on them."""
    k = Kit()
    gold, sun, stone = k.mat("glow", GOLD[1:4]), k.mat("glow", LAMP), k.mat("stone", NIGHT)
    blue, red = k.mat("gem", NIGHT[1:]), k.mat("gem", RED)
    k.turned(0, 0, [(0.5, 0), (0.45, 0.15), (0.2, 0.3), (0.1, 0.7), (0.12, 0.8)], [stone, stone, gold, gold], 8)
    k.turned(0, 0, [(0.06, 1.15), (0.22, 1.35), (0.18, 1.55), (0, 1.65)], sun, 8, "Glow")
    n = 16
    for r, tx, ty in ((0.85, 0.25, 0.0), (0.66, -0.5, 0.3), (0.95, 0.9, 0.4)):
        pts = []
        for q in range(n + 1):
            a = 2 * math.pi * q / n
            x, y = math.cos(a) * r, math.sin(a) * r
            pts.append((x, y * math.cos(tx), 1.4 + y * math.sin(tx) + x * math.sin(ty) * 0.6))
        k.tube(pts, [0.035] * (n + 1), gold, 4)
        p = pts[(int(r * 20)) % n]
        k.turned(p[0], p[1], [(0.05, p[2] - 0.13), (0.14, p[2]), (0.05, p[2] + 0.12), (0, p[2] + 0.14)], blue if r > 0.8 else red, 7)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Blightwood


def weeping_toadstool():
    """A toadstool as tall as a tree, spores dripping in strings of light from its gills."""
    k = Kit()
    cap, gill, stem, glow, moss = k.mat("slime", CAP), k.mat("stripes", BONE, other=PALE), k.mat("bone", BONE), k.mat("glow", SLIME[1:]), k.mat("rock", GREEN[:4])
    k.turned(0, 0, [(0.5, 0), (0.28, 0.3), (0.2, 1.1, 0.06, 0), (0.28, 1.7, 0, 0)], [moss, stem, stem], 8)
    k.turned(0, 0, [(0.25, 1.75), (1.25, 1.6)], gill, 12)
    k.turned(0, 0, [(1.28, 1.58), (1.2, 1.9), (0.85, 2.35), (0.4, 2.6), (0, 2.68)], cap, 12)
    for q in range(8):
        a = q * math.pi / 4 + 0.2
        l = 0.3 + 0.35 * (q * 3 % 4) / 3
        x, y = math.cos(a) * 1.08, math.sin(a) * 1.08
        k.box(x - 0.015, y - 0.015, 1.62 - l, x + 0.015, y + 0.015, 1.62, stem)
        k.turned(x, y, [(0, 1.5 - l), (0.07, 1.57 - l), (0, 1.68 - l)], glow, 5, "Glow")
    for a, z, r in ((1.3, 2.12, 0.2), (2.4, 2.3, 0.14), (0.4, 2.25, 0.16), (1.9, 1.85, 0.13), (0.8, 1.88, 0.12)):
        rr = 1.18 if z < 2 else 1.0
        k.turned(math.cos(a) * rr, math.sin(a) * rr, [(r, z - 0.06), (r * 0.8, z + 0.06), (0, z + 0.1)], glow, 6, "Glow")
    for x, y, h in ((-0.55, 0.4, 0.35), (0.6, 0.35, 0.5)):
        k.turned(x, y, [(0.07, 0), (0.06, h)], stem, 5)
        k.turned(x, y, [(0.22, h - 0.03), (0.15, h + 0.12), (0, h + 0.18)], cap, 7)
    return k, k.img


def root_maw():
    """Roots grown into a mouth, with teeth, round a pit of something that glows."""
    k = Kit()
    root, glow, tooth, dark = k.mat("wood", R("#140c14", "#2c1c2c", "#503448", "#7c5468")), k.mat("slime", SLIME[1:]), k.mat("bone", BONE), k.mat("rock", BASALT[:3])
    k.turned(0, 0, [(0.95, 0), (0.85, 0.32), (0.6, 0.42)], root, 11)
    k.lid(0, 0, 0.3, 0.7, glow, 11, "Glow")
    for q in range(11):
        a = q * 2 * math.pi / 11
        k.turned(math.cos(a) * 0.68, math.sin(a) * 0.68, [(0.09, 0.38), (0, 0.75 + 0.15 * (q % 2), -math.cos(a) * 0.18, -math.sin(a) * 0.18)], tooth, 5)
    for q in range(6):
        a = q * math.pi / 3 + 0.4
        c, s = math.cos(a), math.sin(a)
        h = 1.4 + 0.6 * (q % 2)
        k.arc((c * 0.85, s * 0.85, 0.1), (c * 1.35, s * 1.35, h * 0.7), (c * 0.55, s * 0.55, h), [0.16, 0.12, 0.02], root, 5, 6)
        k.arc((c * 0.85, s * 0.85, 0.2), (c * 1.2, s * 1.2, 0.35), (c * 1.35, s * 1.35, 0), [0.12, 0.08, 0.02], root, 5, 4)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Frozen Barrow


def frozen_warrior():
    """A warrior the barrow kept, upright in a block of ice with his axe up."""
    k = Kit()
    iron, skin, ice, fur, gold = k.mat("iron", IRON), k.mat("bone", R("#3c5c7c", "#6c94b0", "#a0c4d8", "#d0ecf4")), k.mat("gem", ICE[1:]), k.mat("fur", WOOD), k.mat("glow", GOLD[1:4])
    for s in (-1, 1):
        k.turned(s * 0.16, 0, [(0.13, 0.15), (0.12, 0.75)], iron, 6)
    k.turned(0, 0, [(0.26, 0.7), (0.34, 1.05), (0.36, 1.35), (0.14, 1.5)], [fur, iron, fur], 8, squash=0.75)
    k.turned(0, 0.02, [(0.14, 1.46), (0.18, 1.62), (0.14, 1.78), (0, 1.9)], [skin, iron, iron], 7)
    for s in (-1, 1):
        k.arc((s * 0.15, 0, 1.75), (s * 0.45, 0, 1.75), (s * 0.4, 0, 2.1), [0.07, 0.05, 0.01], skin, 5, 4)
        k.box(s * 0.07 - 0.03, 0.18, 1.62, s * 0.07 + 0.03, 0.21, 1.67, gold, mat="Glow")
    k.arc((0.34, 0, 1.3), (0.7, 0.1, 1.35), (0.62, 0.1, 1.85), [0.11, 0.1, 0.08], skin, 5, 4)
    k.arc((-0.34, 0, 1.3), (-0.6, 0.1, 1.1), (-0.5, 0.3, 0.8), [0.11, 0.1, 0.08], skin, 5, 4)
    k.beam((0.62, 0.1, 1.2), (0.62, 0.1, 2.6), 0.06, fur)
    k.slab([(0.62, 0.06), (1.0, 0.06), (1.0, 0.14), (0.62, 0.14)], 2.15, 2.6, iron)
    # the ice, broken away from the front of him
    for x, y, h, r, lx in ((-0.62, -0.1, 1.9, 0.3, 0.12), (0.2, -0.5, 2.4, 0.36, -0.1), (-0.35, -0.5, 2.1, 0.32, 0.0), (0.75, -0.35, 1.5, 0.28, 0.1), (-0.5, 0.42, 0.75, 0.22, -0.1), (0.5, 0.45, 0.6, 0.24, 0.1), (0.0, 0.5, 0.45, 0.2, 0.0)):
        k.crystal(x, y, h, r, ice, (lx, 0))
    return k, k.img


def rune_menhir():
    """A standing stone under snow, the dead king's runes lit down it, a wolf's skull before it."""
    k = Kit()
    stone, snow, bone = k.mat("rock", GREY), k.mat("cloth", R("#88b0d0", "#c8e4f4", "#ffffff")), k.mat("bone", BONE)
    s, l, v, w = C("#333745"), C("#525868"), C("#58c8ff"), C("#e0faff")
    runes = k.paint(["slssssls", "ssvssvss", "ssvvvvss", "ssvssvss", "ssssssss", "ssswvsss", "ssvwvvss", "ssswvsss", "ssswvsss", "lsssssls", "ssvsssss", "ssvwvsss", "ssvsvwss", "ssvwvsss", "ssssssss", "ssvssvss", "sssvwsss", "ssvssvss", "ssssssss", "lsssssls"], {"s": s, "l": l, "v": v, "w": w})
    k.slab([(-0.5, 0.2), (0.48, 0.24), (0.42, -0.24), (-0.42, -0.26)], 0, 2.1, stone, snow)
    k.turned(0, 0, [(0.52, 2.08), (0.4, 2.32), (0, 2.5)], snow, 7, squash=0.55)
    k.quad((-0.34, 0.24, 2.0), (0.34, 0.26, 2.0), (0.34, 0.26, 0.3), (-0.34, 0.24, 0.3), runes, (0, -1, 1), "Glow")
    for x, y, r in ((-0.6, 0.2, 0.35), (0.6, 0.15, 0.4), (0.1, 0.45, 0.4)):
        k.turned(x, y, [(r, 0), (r * 0.7, 0.14), (0, 0.24)], snow, 8)
    k.turned(0.1, 0.55, [(0.09, 0.15), (0.15, 0.3), (0, 0.45)], bone, 6)
    k.slab([(0.03, 0.62), (0.17, 0.62), (0.14, 0.86), (0.06, 0.86)], 0.17, 0.3, bone)
    return k, k.img


ONE = (0, 0, 0, 0)
MODELS = {
    "R2 Prism Gate": (prism_gate, (-1, 0, 1, 0), 0.3, fx("0xA4DCF4", "0x4C68C8", 6, 4, 0.5, 2.0, 0.8, 0.2, 0.9)),
    "R2 Cube Stack": (cube_stack, ONE, 0.3, fx("0xB070FF", "0x5A28B0", 5, 4, 0.6, 1.8, 1.4, 0.2, 0.6)),
    "R2 Weeping Idol": (weeping_idol, ONE, 0.3, fx("0xFF6030", "0x5C1420", 5, 4, 0.4, 2.0, 1.6, 0.2, 0.6)),
    "R2 Black Candles": (black_candles, ONE, 0.25, fx("0xFFA826", "0xB42C06", 8, 3, 0.9, 1.0, 0.9, 0.05, 0.4)),
    "R2 Fallen Colossus": (fallen_colossus, (-1, -1, 1, 0), 0.3, fx("0x58DCC0", "0x1C9088", 4, 4, 0.4, 2.2, 1.0, 0.3, 0.9)),
    "R2 Soul Beacon": (soul_beacon, ONE, 0.25, fx("0x58DCC0", "0xD8FFF0", 11, 4, 1.1, 1.0, 2.0, 0.05, 0.25)),
    "R2 Giant Clam": (giant_clam, (-1, 0, 1, 0), 0.3, fx("0xE0F4FF", "0x90F0DC", 5, 4, 0.6, 1.8, 0.8, 0.1, 0.5)),
    "R2 Coral Arch": (coral_arch, (-1, 0, 1, 0), 0.3, fx("0x58DCC0", "0x1C9088", 4, 4, 0.5, 2.2, 1.2, 0.3, 1.1)),
    "R2 Ship Prow": (ship_prow, (-1, 0, 1, 0), 0.3, None),
    "R2 Deck Cannon": (deck_cannon, ONE, 0.3, fx("0x58DCC0", "0x0E5458", 4, 4, 0.5, 1.8, 0.8, 0.1, 0.4)),
    "R2 Open Sarcophagus": (sarcophagus, ONE, 0.3, fx("0x28A0A0", "0x0C5060", 5, 5, 0.4, 2.0, 0.6, 0.2, 0.6)),
    "R2 Sun Disc": (sun_disc, ONE, 0.3, fx("0xFFC850", "0xF09024", 6, 4, 0.5, 1.8, 1.4, 0.3, 0.8)),
    "R2 Giant Skull": (giant_skull, (-1, -1, 1, 0), 0.3, fx("0xFFA826", "0xB42C06", 10, 5, 1.0, 1.2, 1.7, 0.1, 0.6)),
    "R2 Tusk Arch": (bone_arch, (-1, 0, 1, 0), 0.3, fx("0xD8503C", "0x701620", 6, 4, 0.8, 1.4, 1.4, 0.05, 0.3)),
    "R2 Spirit Gate": (torii, (-1, 0, 1, 0), 0.3, None),
    "R2 Temple Bell": (temple_bell, ONE, 0.3, None),
    "R2 Dragon Ribs": (dragon_ribs, (-1, -1, 1, 0), 0.3, None),
    "R2 Fire Geyser": (fire_geyser, ONE, 0.3, fx("0xFFA826", "0xB42C06", 14, 5, 1.5, 1.2, 1.3, 0.05, 0.4)),
    "R2 Broken Throne": (broken_throne, (-1, -1, 1, 0), 0.3, None),
    "R2 King's Banner": (kings_banner, ONE, 0.25, None),
    "R2 Royal Hive": (royal_hive, (-1, -1, 1, 0), 0.3, fx("0xFFE080", "0xECA42C", 6, 4, 0.4, 2.2, 1.0, 0.6, 1.3)),
    "R2 Honey Comb": (honey_vat, ONE, 0.3, fx("0xFFE080", "0xECA42C", 4, 4, 0.4, 2.0, 0.9, 0.2, 0.7)),
    "R2 Treasure Cart": (treasure_cart, (-1, 0, 1, 0), 0.3, fx("0xFFF2A0", "0xF6C640", 4, 3, 0.3, 1.4, 1.1, 0.2, 0.7)),
    "R2 Golden Idol": (golden_idol, ONE, 0.3, fx("0xFFF2A0", "0x28D070", 4, 3, 0.3, 1.6, 1.4, 0.2, 0.6)),
    "R2 Fallen Star": (fallen_star, (-1, 0, 1, 0), 0.3, fx("0xFFF0A0", "0xFFC840", 10, 4, 0.8, 1.6, 1.0, 0.2, 1.0)),
    "R2 Star Orrery": (orrery, ONE, 0.3, fx("0xFFC850", "0xF09024", 5, 3, 0.3, 1.6, 1.4, 0.2, 0.9)),
    "R2 Weeping Toadstool": (weeping_toadstool, ONE, 0.35, fx("0xC8E848", "0x8CAC24", 8, 4, -0.5, 1.8, 1.6, 0.4, 1.2)),
    "R2 Root Maw": (root_maw, ONE, 0.3, fx("0xC8E848", "0x546C14", 7, 5, 0.7, 1.8, 0.4, 0.1, 0.5)),
    "R2 Frozen Warrior": (frozen_warrior, ONE, 0.3, fx("0xF0FCFF", "0xA4DCF4", 4, 3, -0.2, 2.2, 1.8, 0.3, 0.9)),
    "R2 Rune Menhir": (rune_menhir, ONE, 0.3, fx("0x58C8FF", "0x2C5C8C", 5, 4, 0.5, 2.0, 1.0, 0.2, 0.7)),
}

# ------------------------------------------------------------------------------------------------ the floors


def rim(r, g, deep, at=7.6, width=0.4):
    """The worn edge every lair's floor ends in."""
    return (deep, 0.75 - 0.4 * (g > 0.7)) if at - width < r < at else None


def spot(x, y, pts):
    return next((r - math.hypot(x - px, y - py) for px, py, r in pts if math.hypot(x - px, y - py) < r), None)


def f_cube(x, y, r, a, f, g):
    """Nested squares, each turned on the last, drawn in light."""
    for k in range(6):
        t = k * math.pi / 12
        u, v = x * math.cos(t) - y * math.sin(t), x * math.sin(t) + y * math.cos(t)
        s = 5.4 * 0.78 ** k
        m = max(abs(u), abs(v))
        if abs(m - s) < 0.1:
            return (C("#ffffff") if (k + f) % 2 == 0 and g > 0.5 else C("#80c8ff") if k % 2 == 0 else C("#b070ff")), 1
        if abs(m - s) < 0.24:
            return C("#101848"), 0.9
    s = max(abs(x), abs(y))
    if r < 7.4 and s >= 5.4:
        return ((C("#5c98f4") if (int(x * 2 + 40) + int(y * 2 + 40)) % 2 else C("#1c2a78")), 0.75 * (1 - (r - 5.4) / 2.4)) if g > (r - 5.4) / 2.4 else None
    return (C("#141c50"), 0.6) if s < 5.4 else None


def f_penta(x, y, r, a, f, g):
    """A lidless eye inside the pentagram it was called with."""
    wob = 0.12 * math.sin(a * 13) + 0.08 * math.sin(a * 29)
    for k in range(5):
        p0, p1 = 2 * math.pi * k / 5 - math.pi / 2, 2 * math.pi * (k + 2) / 5 - math.pi / 2
        d = seg(x, y, math.cos(p0) * 6.7, math.sin(p0) * 6.7, math.cos(p1) * 6.7, math.sin(p1) * 6.7) + wob * 0.5
        if d < 0.17 and r > 2.2:
            return (C("#ff6040") if f == 0 and g > 0.5 else C("#c02818")), 0.95
        if d < 0.34 and r > 2.2:
            return C("#2c0408"), 0.8
    lid = abs(y) < 1.9 * max(0, 1 - (x / 3.4) ** 2)
    if lid:
        if abs(x) < 0.22 and abs(y) < 1.2:
            return C("#08040c"), 1
        if r < 1.4:
            return (C("#ffd050") if r > 1.1 or g > 0.75 else C("#f07818")), 1
        return (C("#f0dcc8") if g < 0.85 else C("#c84838")), 0.95
    if abs(y) < 2.15 * max(0, 1 - (x / 3.8) ** 2):
        return C("#5c0c14"), 1
    if abs(r - 6.8 - wob) < 0.16:
        return C("#c02818"), 0.95
    if 7.0 < r < 7.5 and ring_runes(a, r, 6.95, 7.6, 20):
        return C("#e04828"), 0.8
    return (C("#180408"), 0.55) if r < 6.8 else None


def f_lost(x, y, r, a, f, g):
    """A parade ground's great shield in verdigris and slate, cracked across."""
    crack = abs(y - 0.5 * x - 0.5 * math.sin(x * 1.8) - 0.8)
    if crack < 0.1 and r < 7.2:
        return C("#081418"), 1
    for q, w, c in ((7.2, 0.22, "#5ca49c"), (6.0, 0.14, "#9cdcc8"), (2.2, 0.16, "#9cdcc8")):
        if abs(r - q) < w:
            return C(c), 0.9 - 0.5 * (g > 0.85)
    if r < 2.2:
        return (C("#c8fff0") if r < starry(a, 4, 1.8, 0.55) else C("#20404c")), 0.95
    if 6.1 < r < 7.0:
        t = ((a + math.pi) / (2 * math.pi) * 24) % 1
        return (C("#386c74") if t > 0.14 else C("#10202c")), 0.9
    if r < 6.0:
        for k in range(8):                 # spears pointing out
            ca = k * math.pi / 4
            u, v = x * math.cos(ca) + y * math.sin(ca), -x * math.sin(ca) + y * math.cos(ca)
            if 2.3 < u < 5.7 and abs(v) < (0.09 if u < 4.5 else 0.45 * (5.7 - u) / 1.2):
                return (C("#9cdcc8") if v < 0 else C("#386c74")), 0.95
        return C("#1c3440"), 0.6 - 0.3 * (g > 0.8)
    return None


def f_hermit(x, y, r, a, f, g):
    """A spiral shell laid in shell and pearl, tide round it."""
    if r < 5.6:
        s = (r * 0.95 - a / (2 * math.pi) * 1.9) % 1.9
        if s < 0.2:
            return C("#74406c"), 1
        ridge = math.sin((r * 0.95 * 5 + a * 9)) > 0.75
        return (C("#ffffff") if g > 0.93 else C("#e8a4ac") if ridge else C("#ffdcc8") if s > 0.9 else C("#d88c9c")), 0.95
    wave = 6.4 + 0.28 * math.sin(a * 14 + f * 1.5)
    if abs(r - wave) < 0.13:
        return C("#e0fff8"), 0.95
    if 5.6 <= r < wave:
        return (C("#38b8b4") if g > 0.25 else C("#90f0dc")), 0.85
    d = spot(x, y, [(math.cos(q * 0.785 + 0.2) * 7.1, math.sin(q * 0.785 + 0.2) * 7.1, 0.3) for q in range(8)])
    if d:
        return (C("#ffffff") if d > 0.15 else C("#b8c8d8")), 1
    return (C("#1c7c8c"), 0.5) if r < 7.0 else None


def f_ship(x, y, r, a, f, g):
    """A chart's compass rose inked on planks, skull and bones at its heart."""
    if r < 1.8:
        hd = math.hypot(x, (y + 0.3) * 1.05)
        if hd < 1.0 or (abs(x) < 0.55 and 0.4 < y < 1.1):
            hole = math.hypot(abs(x) - 0.42, y + 0.25) < 0.27 or (abs(x) < 0.1 and 0.1 < y < 0.35) or (y > 0.75 and int(x * 6 + 20) % 2 == 0)
            return (C("#14201c") if hole else C("#e4f4e4")), 1
        return C("#103c34"), 0.95
    if r < starry(a, 4, 6.0, 1.5):
        side = (a % (math.pi / 2)) < math.pi / 4
        return (C("#50d8ac") if side else C("#105c50")), 0.92
    if r < starry(a, 4, 4.3, 1.5, math.pi / 4):
        side = (a % (math.pi / 2)) < math.pi / 4
        return (C("#d8b478") if not side else C("#6a4424")), 0.92
    if 6.3 < r < 7.0:
        t = ((a + math.pi) / (2 * math.pi) * 32) % 1
        return (C("#d8b478") if t < 0.5 else C("#1c2c28")), 0.9
    if r < 6.3:
        return (C("#3c2814") if int(y * 2.4 + 30) % 1 == 0 and (y * 2.4) % 1 < 0.15 else C("#5c4024")), 0.6
    return rim(r, g, C("#105c50"))


def f_sphinx(x, y, r, a, f, g):
    """The winged sun in gold and lapis."""
    if r < 1.5:
        return (C("#fff4a8") if r < 1.0 and (f == 0 or g > 0.5) else C("#f8b030")), 1
    if r < 1.75:
        return C("#7c3808"), 1
    for s in (-1, 1):                     # wings, three rows of feathers
        u, v = x * s, y + 0.35 * (x * s) ** 1.2 * 0.28 if x * s > 0 else 0
        if u > 1.5 and u < 6.2:
            row = int((v + 1.6) / 1.05)
            top, bot = -1.6, 1.6 - (u - 1.5) * 0.18
            if top < v < bot and 0 <= row < 3:
                q = (u * 2.2 + row * 0.5) % 1
                return (C("#4c2804") if q < 0.14 or (v + 1.6) % 1.05 < 0.12 else (C("#2c50b8"), C("#28a888"), C("#d8981c"))[row]), 0.95
    if abs(r - 6.9) < 0.22:
        return C("#f8d048"), 0.95
    if abs(r - 6.9) < 0.38:
        return C("#4c2804"), 0.9
    ray = abs(((a + math.pi) / (2 * math.pi) * 24) % 1 - 0.5)
    if 2.2 < r < 6.5 and ray < 0.1:
        return C("#e8c060"), 0.7
    return (C("#b88a4c"), 0.45) if r < 6.9 else None


def f_skull(x, y, r, a, f, g):
    """A horned skull daubed in blood on ash."""
    yy = y + 0.6
    head = math.hypot(x / 2.5, yy / 2.1) < 1 or (abs(x) < 1.5 and 1 < yy < 3.3 - (int(x * 2.5 + 30) % 2) * 0.35)
    eyes = math.hypot((abs(x) - 1.1) / 0.75, (yy - 0.25) / 0.62) < 1 or (abs(x) < 0.3 * (yy - 0.9) / 0.6 and 0.9 < yy < 1.5)
    if head:
        if eyes:
            return (C("#ff8030") if f == 0 and math.hypot(abs(x) - 1.1, yy - 0.3) < 0.25 else C("#180408")), 1
        return (C("#ece4c8") if g > 0.2 else C("#beb092")), 0.97
    for s in (-1, 1):                     # horns curving up
        u = x * s
        if 1.6 < u < 5.4:
            c = -1.0 - 0.06 * (u - 1.6) ** 2 - 0.75 * max(0, u - 3.6) ** 1.5
            if abs(yy - c) < 0.55 * (5.6 - u) / 4:
                return (C("#beb092") if yy < c else C("#7c705a")), 0.97
    drip = 0.3 * math.sin(a * 7) + 0.2 * math.sin(a * 17 + 2)
    if abs(r - 6.2 - drip * 0.4) < 0.32:
        return (C("#c02818") if g > 0.3 else C("#7c1018")), 0.92
    ray = abs(math.sin(a * 6 + 0.3))
    if 6.5 < r < 7.6 and ray < 0.22:
        return C("#a01c18"), 0.85
    return (C("#1c1014"), 0.6) if r < 6.2 else None


def f_garden(x, y, r, a, f, g):
    """Raked white sand round a jade blossom."""
    petal = abs(math.cos(a * 2.5 + math.pi / 4))
    edge = 3.4 * (0.62 + 0.38 * petal)
    if r < 0.8:
        return (C("#ffe488") if g > 0.3 else C("#e8a830")), 1
    if r < edge:
        return (C("#ffffff") if abs(math.sin(a * 2.5 + math.pi / 4)) < 0.05 else C("#ffb8d0") if r > edge - 0.5 else C("#f07ca4")), 0.97
    if r < edge + 0.25:
        return C("#105038"), 0.95
    if r < 6.8:
        k = (r * 2.4) % 1
        for px, py, pr in ((4.6, -2.4, 0.75), (-4.2, 3.2, 0.9), (-5.2, -1.6, 0.5)):      # stones the raking goes round
            d = math.hypot(x - px, y - py)
            if d < pr:
                return (C("#767e90") if y - py < 0 else C("#4a5264")), 1
            if d < pr + 0.9:
                k = (d * 2.4) % 1
        return (C("#b8ac90") if k < 0.3 else C("#ece4cc")), 0.9
    if r < 7.3:
        return (C("#44bc80") if int(a * 14 + 60) % 2 else C("#1c8458")), 0.95
    return None


def f_dragon(x, y, r, a, f, g):
    """A dragon biting its tail, in gold on black glass, fire in the cracks."""
    ring = 5.0 + 0.35 * math.sin(a * 6)
    t = (a + math.pi) / (2 * math.pi)                     # 0 the tail's tip, 1 the head
    w = 0.15 + 1.0 * min(1, t * 1.6) * (1 if t < 0.93 else 1.35)
    if t < 0.98 and abs(r - ring) < w:
        if t > 0.94 and math.hypot(r - ring + 0.3, (t - 0.955) * 25) < 0.22:
            return C("#fff8c0"), 1
        s = math.sin(t * 150 + abs(r - ring) * 5)
        return (C("#4c0c08") if abs(r - ring) > w - 0.14 else C("#ffd048") if s > 0.6 else C("#e06018") if r > ring else C("#b02c10")), 1
    if w <= abs(r - ring) < w + 0.5 and r > ring and int(t * 60) % 2 == 0 and t < 0.9:
        return C("#ff9030"), 0.95
    crack = abs(math.sin(a * 5 + math.sin(r * 2.3)) * r)
    if crack < 0.14 and r < 7.2:
        return (C("#ffd048") if f == 0 else C("#ff8c18")), 0.95
    if crack < 0.3 and r < 7.0:
        return C("#8c1c08"), 0.8
    return (C("#140c14"), 0.65) if r < 6.8 else None


def f_kingdom(x, y, r, a, f, g):
    """The kingdom's crown in inlaid stone, tiles missing."""
    if h2(int(x * 1.5 + 30), int(y * 1.5 + 30), 4) > 0.9 and r > 1:
        return (C("#14142c"), 0.6) if r < 7.2 else None
    if -1.2 < y < 1.9 and abs(x) < 2.9:
        points = -1.2 + 1.9 * min(1, min(abs(x - q) for q in (-2.6, -1.3, 0, 1.3, 2.6)) / 0.65)
        if y > points - (0.9 if abs(x) < 0.65 else 0):
            if 1.15 < y < 1.35 or y > 1.7:
                return C("#7a4208"), 1
            if any(math.hypot(x - q, y - 0.85) < 0.27 for q in (-2, 0, 2)):
                return C("#ff4060" if x * x < 1 else "#60c0ff"), 1
            return (C("#fff2a0") if g > 0.8 else C("#f6c640")), 1
    for q, w, c in ((7.2, 0.18, "#f6c640"), (4.4, 0.14, "#f6c640"), (7.0, 0.34, "#1c2058")):
        if abs(r - q) < w:
            return C(c), 0.95
    if 4.5 < r < 6.8:
        t = ((a + math.pi) / (2 * math.pi) * 16) % 1
        return (C("#5c6cd0") if t < 0.5 else C("#2a3278")), 0.88
    if r < 4.4:
        return C("#1c2058"), 0.85
    return None


def hexes(x, y, s):
    """The hexagon a point is in, and how far from its edge (0 the edge, 1 the middle)."""
    q, rr = (2 / 3 * x) / s, (-1 / 3 * x + math.sqrt(3) / 3 * y) / s
    cx, cz = q, rr
    cy = -cx - cz
    i, j, k = round(cx), round(cy), round(cz)
    dx, dy, dz = abs(i - cx), abs(j - cy), abs(k - cz)
    if dx > dy and dx > dz:
        i = -j - k
    elif dy <= dz:
        k = -i - j
    hx, hy = s * 1.5 * i, s * math.sqrt(3) * (k + i / 2)
    u, v = abs(x - hx), abs(y - hy)
    return i, k, 1 - max(v, u * math.sqrt(3) / 2 + v / 2) / (s * math.sqrt(3) / 2)


def f_bees(x, y, r, a, f, g):
    """Comb, its cells full toward the middle, where a queen is picked out in gold."""
    if math.hypot(x / 0.95, (y - 1.4) / 1.9) < 1:
        return (C("#2c1808") if (y * 1.4) % 1 < 0.45 else C("#ffd040")), 1
    if math.hypot(x, y + 0.9) < 0.85 or math.hypot(x, y + 2.0) < 0.6:
        return (C("#2c1808") if y > -1.5 else C("#b8741c")), 1
    if any(math.hypot((x * s - 1.9) / 1.5, (y + 1.2 + x * s * 0.25) / 0.6) < 1 for s in (-1, 1)):
        return C("#f0fcff"), 0.92
    i, k, e = hexes(x, y, 0.95)
    reach = 7.2 - 0.9 * h2(i + 50, k + 50, 2)
    if r > reach:
        return None
    if e < 0.16:
        return C("#8c500c"), 1
    if h2(i + 50, k + 50, 7) > 0.32 + r * 0.06:
        return (C("#fff4b0") if e > 0.5 and x % 0.9 < 0.3 and g > 0.5 - f * 0.2 else C("#f0a41c") if e > 0.3 else C("#c87810")), 0.97
    return (C("#5c3408") if e < 0.45 else C("#3c2004")), 0.9


def f_thief(x, y, r, a, f, g):
    """A carpet, fringed and medallioned, too big to have been stolen. It was."""
    if abs(x) < 6.6 and abs(y) < 4.7:
        bx, by = 6.6 - abs(x), 4.7 - abs(y)
        b = min(bx, by)
        if b < 0.35:
            return C("#f0d890"), 0.97
        if b < 1.2:
            t = (x if by < bx else y) * 1.6
            return (C("#f6c640") if abs((t % 1) - 0.5) + abs((b - 0.78) * 1.4) < 0.4 else C("#14403c")), 0.97
        if b < 1.4:
            return C("#f0d890"), 0.97
        d = abs(x) / 3.4 + abs(y) / 2.5
        if d < 0.28:
            return C("#fff2a0"), 0.97
        if d < 0.55:
            return C("#20786c"), 0.97
        if d < 0.64:
            return C("#f6c640"), 0.97
        if d < 1.0:
            return (C("#e8607c") if (int(x * 2 + 40) + int(y * 2 + 40)) % 2 else C("#b02840")), 0.97
        if d < 1.09:
            return C("#f6c640"), 0.97
        dot = math.hypot((x * 0.9) % 1 - 0.5, (y * 0.9) % 1 - 0.5) < 0.17
        return (C("#f0b040") if dot else C("#8c1830")), 0.97
    if abs(x) < 7.3 and abs(y) < 4.7 and int(y * 4 + 60) % 2:
        return C("#f0d890"), 0.9
    d = h2(int(x * 3 + 60), int(y * 3 + 60), 8)
    if r < 7.6 and d > 0.9 and math.hypot((x * 3) % 1 - 0.5, (y * 3) % 1 - 0.5) < 0.42:
        return (C("#fff2a0") if (y * 3) % 1 < 0.4 else C("#d8981c")), 1
    return None


def f_star(x, y, r, a, f, g):
    """A chart of the sky the star fell from, on glass."""
    if r < starry(a, 8, 2.6, 0.9, math.pi / 2 + f * 0.1):
        return (C("#ffffff") if r < 1.0 else C("#ffe890")), 1
    stars = [(math.cos(k * 2.4) * (2.4 + k * 0.36), math.sin(k * 2.4) * (2.4 + k * 0.36)) for k in range(12)]
    for k, (px, py) in enumerate(stars):
        d = math.hypot(x - px, y - py)
        if d < 0.3 or (d < 0.6 and min(abs(x - px), abs(y - py)) < 0.08):
            return (C("#ffffff") if (k + f) % 2 == 0 else C("#c8c0ff")), 1
    for k in range(11):
        if k % 4 != 3 and seg(x, y, *stars[k], *stars[k + 1]) < 0.07:
            return C("#8478f0"), 0.9
    for q in (3.4, 5.2, 7.2):
        if abs(r - q) < 0.08 + 0.05 * (q > 7):
            return C("#c8a040"), 0.95
    if 6.6 < r < 7.2 and int((a + math.pi) / (2 * math.pi) * 72) % 3 == 0:
        return C("#c8a040"), 0.8
    if r < 7.2:
        if g > 0.985:
            return C("#ffffff"), 0.9
        return (C("#24206c") if math.sin(x * 0.7 + math.sin(y)) + math.sin(y * 0.8) > 0.6 else C("#100c34")), 0.85
    return None


def f_blight(x, y, r, a, f, g):
    """A fairy ring gone wrong: threads of mycelium to a sore in the middle."""
    caps = [(math.cos(k * 2 * math.pi / 11) * (6.2 + 0.4 * math.sin(k * 5)), math.sin(k * 2 * math.pi / 11) * (6.2 + 0.4 * math.sin(k * 5)), 0.45 + 0.25 * (k % 3 == 0)) for k in range(11)]
    d = spot(x, y, caps)
    if d is not None:
        return (C("#ffd8ec") if g > 0.8 else C("#e864a8") if d > 0.2 else C("#601c5c")), 1
    core = 1.9 + 0.35 * math.sin(a * 5) + 0.2 * math.sin(a * 11)
    if r < core:
        return (C("#e0ff70") if r < core * (0.5 if f else 0.6) else C("#98d020") if r < core - 0.25 else C("#4c7010")), 0.97
    for k in range(11):
        ca = k * 2 * math.pi / 11 + 0.22 * math.sin(r * 1.7 + k)
        e = abs((a - ca + math.pi) % (2 * math.pi) - math.pi) * r
        if e < 0.1 or (e < 0.5 and abs(e - ((r * 0.9 + k * 0.3) % 1) * 0.5) < 0.06):
            return C("#ecdcf0"), 0.9 - r * 0.05
    return (C("#241424"), 0.65) if r < 6.4 + 0.5 * math.sin(a * 7) else None


def f_frost(x, y, r, a, f, g):
    """A snowflake of rime over the barrow's seal."""
    s = math.pi / 3
    t = (a + math.pi * 2) % s
    t = min(t, s - t)
    u, v = r * math.cos(t), r * math.sin(t)
    arm = v < 0.16 and u < 6.2
    for q, l in ((2.0, 1.1), (3.4, 1.5), (4.8, 1.0)):
        if 0 <= v < l * 0.87 and abs(u - q - v * 0.58) < 0.15:
            arm = True
    if arm:
        return (C("#ffffff") if (g > 0.35) ^ (f == 1 and g > 0.8) else C("#a4dcf4")), 1
    if r < 1.1:
        return C("#58c8ff"), 0.95
    if abs(r - 6.6) < 0.14 or abs(r - 7.5) < 0.1:
        return C("#c8f4ff"), 0.95
    if 6.6 < r < 7.5:
        return (C("#e0faff") if ring_runes(a, r, 6.75, 7.4, 26) else C("#1c4878")), 0.85
    return (C("#1c4878") if g > 0.2 else C("#3c88b8")), 0.5 if r < 6.6 else 0


def some(paint):
    return lambda x, y, r, a, f, g: (lambda got: got if got and got[1] > 0 else None)(paint(x, y, r, a, f, g))


FLOORS = {
    "R2 Cube Lair": (f_cube, 2), "R2 Eye Lair": (f_penta, 2), "R2 Sentry Lair": (f_lost, 1), "R2 Shell Lair": (f_hermit, 2), "R2 Wreck Lair": (f_ship, 1),
    "R2 Sun Lair": (f_sphinx, 2), "R2 Skull Lair": (f_skull, 2), "R2 Blossom Lair": (f_garden, 1), "R2 Wyrm Lair": (f_dragon, 2), "R2 Crown Lair": (f_kingdom, 1),
    "R2 Comb Lair": (f_bees, 2), "R2 Carpet Lair": (f_thief, 1), "R2 Star Lair": (f_star, 2), "R2 Spore Lair": (f_blight, 2), "R2 Rime Lair": (some(f_frost), 2),
}
