"""The camps' solid scenery (solid.py) and the pictures painted across their floors, 16 tiles wide, two
frames each where they glow (tools/build_realm2.py)."""
import math

from PIL import Image

from .big import C
from .solid import (AMBER, BASALT, BLUE, BONE, CREAM, FIRE, GOLD, GREEN, GREY, IRON, LAMP, PALE, RED, SLIME, VIOLET, WOOD, Kit, h2, pick)

# ------------------------------------------------------------------------------------------------
# the Pirate's Tavern


def tavern_bar():
    """The bar: a ship's stern turned counter, shelves of lit bottles behind it, kegs at its ends and
    a torn sail for an awning. Five tiles wide, facing south."""
    k = Kit()
    wood, dark, top, gold = k.mat("wood", WOOD), k.mat("wood", WOOD[:4]), k.mat("wood", PALE), k.mat("glow", GOLD[1:4])
    sail, lamp, iron = k.mat("stripes", RED, other=CREAM), k.mat("glow", LAMP), k.mat("iron", IRON)
    g, r, b, y = C("#58e08c"), C("#ff5a5a"), C("#58b8ff"), C("#ffd858")
    s, p, w = C("#5e351c"), C("#aa703e"), C("#ffffff")
    bottles = k.paint(["................................"[:32].replace(".", "s")] + [
        "sg.sr.sbbsy.sg.srrsb.syysg.sr.ss", "sg.sr.sb.sy.sg.sr.sb.sy.sg.sr.ss", "sggsrrsbbsyysggsrrsbbsyysggsrrss",
        "swgswrswbswyswgswrswbswyswgswrss", "sggsrrsbbsyysggsrrsbbsyysggsrrss", "pppppppppppppppppppppppppppppppp"] * 2,
        {"g": g, "r": r, "b": b, "y": y, "s": s, "p": p, "w": w}, C("#1e0f0a"))
    # back wall and its shelves, lit
    k.box(-2.4, -1.15, 0, 2.4, -0.95, 1.9, dark)
    k.quad((-2.25, -0.94, 1.75), (2.25, -0.94, 1.75), (2.25, -0.94, 0.8), (-2.25, -0.94, 0.8), bottles, (0, -2, 1.2), "Glow")
    for x in (-2.4, 2.4):
        k.box(x - 0.12, -1.2, 0, x + 0.12, -0.9, 3.3, wood)
        k.turned(x, -1.05, [(0.16, 3.3), (0.2, 3.45), (0, 3.65)], gold, 6)
    # the counter, bowed like a hull, brass rail along its foot
    k.slab([(-2.5, -0.1), (2.5, -0.1), (2.2, 0.35), (0.9, 0.55), (-0.9, 0.55), (-2.2, 0.35)], 0, 0.8, wood)
    k.slab([(-2.6, -0.16), (2.6, -0.16), (2.3, 0.42), (0.95, 0.63), (-0.95, 0.63), (-2.3, 0.42)], 0.8, 0.9, gold, top)
    # tankards, a lamp and a keg on it
    for x, y0 in ((-1.6, 0.1), (-0.5, 0.25), (1.2, 0.2)):
        k.turned(x, y0, [(0.1, 0.9), (0.1, 1.12)], iron, 6)
        k.lid(x, y0, 1.13, 0.1, lamp, 6, "Glow")
    k.turned(1.85, 0.05, [(0.2, 0.9), (0.27, 1.12), (0.2, 1.36)], wood, 8)
    k.lid(1.85, 0.05, 1.36, 0.2, top)
    # the sail overhead
    for i in range(6):
        x0, x1 = -2.6 + i * 0.87, -2.6 + (i + 1) * 0.87
        z = 2.95 - 0.12 * (i % 2)
        k.face([(x0, -1.1, 3.25), (x1, -1.1, 3.25), (x1, 0.1, z), ((x0 + x1) / 2, 0.22, z - 0.15), (x0, 0.1, z)],
               [(sail[0] + 0.5 + i * 5, sail[1] + 1), (sail[0] + 5 + i * 5, sail[1] + 1), (sail[0] + 5 + i * 5, sail[3] - 4), (sail[0] + 3 + i * 5, sail[3] - 1), (sail[0] + 0.5 + i * 5, sail[3] - 4)], (0, -0.5, 0))
    return k, k.img


def tavern_table():
    """A round table with a candle, a chart and somebody's hand of cards, stools round it."""
    k = Kit()
    wood, top, lamp, cream, iron = k.mat("wood", WOOD), k.mat("cloth", RED), k.mat("glow", LAMP), k.mat("cloth", CREAM), k.mat("iron", IRON)
    for x, y in ((-0.72, 0.25), (0.7, 0.35), (0.1, -0.75)):
        k.turned(x, y, [(0.16, 0), (0.13, 0.3), (0.2, 0.34), (0.2, 0.4)], wood, 6)
        k.lid(x, y, 0.4, 0.2, top, 6)
    k.turned(0, 0, [(0.3, 0), (0.13, 0.12), (0.13, 0.4), (0.52, 0.42), (0.5, 0.64)], [wood, wood, top, top], 10)
    k.lid(0, 0, 0.64, 0.52, top, 10)
    k.quad((-0.34, -0.12, 0.66), (0.05, -0.24, 0.66), (0.14, 0.12, 0.66), (-0.25, 0.22, 0.66), cream)
    k.turned(0.26, 0.14, [(0.08, 0.65), (0.08, 0.84)], iron, 6)
    k.lid(0.26, 0.14, 0.85, 0.08, lamp, 6, "Glow")
    k.turned(0.1, -0.22, [(0.05, 0.65), (0.05, 0.92)], cream, 5)
    k.turned(0.1, -0.22, [(0.05, 0.93), (0.07, 1.0), (0, 1.16)], lamp, 5, "Glow")
    return k, k.img


def ship_mast():
    """The mast the roof hung from: a crow's nest, a lantern each side, and what's left of the colours."""
    k = Kit()
    wood, rope, lamp, iron = k.mat("wood", WOOD), k.mat("wood", PALE), k.mat("glow", LAMP), k.mat("iron", IRON)
    W, B, o = C("#ece2c4"), C("#14141c"), C("#262832")
    skull = k.paint(["BBBBBBBBBBBBBBBB", "BBoBBBBBBBBBBoBB", "BBBBWWWWWWBBBBBB", "BoBWWWWWWWWBBBoB", "BBBWBBWWBBWBBBBB", "BBBWBBWWBBWBBBBB", "BBBBWWBBWWBBBBoB",
                     "BBBBBWWWWBBBBBBB", "BWBBBWBWBBBBWBBB", "BBWWBBBBBBWWBBBB", "BBBBWWBBWWBBBBoB", "BBBBBBWWBBBBBBBB", "BBBBWWBBWWBBBBB.", "BBWWBBBBBBWWBB.B", "BWBBBBoBBBBBWB..", "BB.BBBBB.BBB.B.."],
                    {"W": W, "B": B, "o": o})
    k.turned(0, 0, [(0.34, 0), (0.26, 0.25), (0.17, 0.4), (0.12, 3.4)], [rope, wood, wood], 8)
    k.turned(0, 0, [(0.14, 2.3), (0.42, 2.45), (0.46, 2.8)], wood, 8)
    k.lid(0, 0, 2.62, 0.4, rope)
    k.beam((-1.1, 0, 1.95), (1.1, 0, 1.95), 0.12, wood)
    for x in (-0.95, 0.95):
        k.box(x - 0.02, -0.02, 1.6, x + 0.02, 0.02, 1.95, iron)
        k.box(x - 0.12, -0.12, 1.3, x + 0.12, 0.12, 1.6, lamp, mat="Glow")
        k.turned(x, 0, [(0.2, 1.6), (0, 1.75)], iron, 4, turn=math.pi / 4)
    k.flag(0.12, 0, 2.75, 3.4, 1.0, skull)
    return k, k.img


def keg_stack():
    """Three kegs on their sides in a cradle, one tapped."""
    k = Kit()
    wood, head, iron, lamp = k.mat("wood", WOOD), k.mat("wood", PALE), k.mat("iron", IRON), k.mat("glow", LAMP)
    for x, z in ((-0.3, 0.28), (0.3, 0.28), (0, 0.78)):
        k.tube([(x, -0.42, z), (x, -0.2, z), (x, 0.15, z), (x, 0.38, z)], [0.23, 0.29, 0.29, 0.23], wood, 9)
        for y in (-0.24, 0.2):
            k.tube([(x, y - 0.03, z), (x, y + 0.03, z)], [0.3, 0.3], iron, 9)
        ring = [(x + math.cos(a) * 0.23, 0.385, z + math.sin(a) * 0.23) for a in (2 * math.pi * q / 9 for q in range(9))]
        k.face(ring, [(head[0] + 16 + math.cos(2 * math.pi * q / 9) * 14, head[1] + 16 - math.sin(2 * math.pi * q / 9) * 14) for q in range(9)], (x, 0, z))
        k.box(x - 0.03, 0.385, z - 0.06, x + 0.03, 0.48, z, lamp if z < 0.5 and x > 0 else iron)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the Werewolf Pack


def wolf_den():
    """A den of heaped boulders under a dead tree's roots, eyes in the dark of it."""
    k = Kit()
    rock, moss, root = k.mat("rock", GREY), k.mat("rock", GREEN[:4]), k.mat("wood", WOOD)
    d, e, f = C("#07060c"), C("#ffd830"), C("#15131f")
    mouth = k.paint(["ffddddddddddddff", "fddddddddddddddf", "dddddddddddddddd", "dddddddddddddddd", "dddeddeddddddddd", "dddeeddeddddddd.".replace(".", "d"), "dddddddddddddddd",
                     "ddddddddddeddedd", "dddddddddddddddd", "dddddddddddddddd", "dddddddddddddddd", "dddddddddddddddd"], {"d": d, "e": e, "f": f})
    k.turned(-0.95, -0.1, [(0.55, 0), (0.6, 0.5), (0.4, 1.0), (0, 1.2)], [rock, rock, moss], 7, turn=0.4)
    k.turned(0.95, -0.15, [(0.6, 0), (0.62, 0.45), (0.45, 1.05), (0, 1.3)], [rock, rock, moss], 7, turn=1.1)
    k.box(-0.62, -0.7, 0, 0.62, 0.05, 0.95, rock, front=mouth, front_mat="Glow")
    k.slab([(-1.1, 0.25), (1.1, 0.2), (1.25, -0.6), (0.4, -1.0), (-0.7, -0.95), (-1.3, -0.5)], 0.95, 1.25, rock, moss)
    k.turned(0.1, -0.45, [(0.65, 1.2), (0.5, 1.5), (0, 1.75)], [rock, moss], 7)
    # the tree: a leaning trunk, its roots over the stones, bare arms
    k.tube([(0.1, -0.45, 1.5), (0.0, -0.45, 2.1), (-0.15, -0.5, 2.7), (-0.5, -0.5, 3.3)], [0.22, 0.17, 0.13, 0.04], root)
    for a, t, b in (((0, -0.45, 2.1), (0.5, -0.4, 2.3), (0.85, -0.4, 2.95)), ((-0.1, -0.5, 2.5), (-0.8, -0.4, 2.4), (-1.15, -0.4, 2.8)), ((0.6, -0.4, 2.5), (0.9, -0.3, 2.4), (1.2, -0.3, 2.6)),
                    ((0.1, -0.35, 1.7), (-0.7, 0.15, 1.6), (-0.85, 0.45, 0.1)), ((0.1, -0.35, 1.7), (0.8, 0.2, 1.6), (0.8, 0.45, 0.1)), ((0, -0.3, 1.6), (0.1, 0.25, 1.5), (0.28, 0.22, 0.9))):
        k.arc(a, t, b, [0.11, 0.08, 0.03], root, 5, 5)
    return k, k.img


def moon_stone():
    """A standing stone the pack howls at: a crescent cut in it that shines, claw marks, skulls at its foot."""
    k = Kit()
    rock, bone = k.mat("rock", GREY), k.mat("bone", BONE)
    s, l, c, w = C("#525868"), C("#767e90"), C("#333745"), C("#e8f4ff")
    face = k.paint(["ssllssssssssllss", "slssswwwwsssssls", "lssswwwsssssssss", "ssswwwssssssssls", "sswwwsssssscssss", "sswwwssssscsscss", "sswwwwssscsscsss", "ssswwwwwwsscssss",
                     "sssswwwwssssssls", "lsssssssssscssss", "ssscsscssscsssss", "sscsscssssssslss", "scsscsssssssssss", "ssssssssslssssls", "sslsssssssssssss", "ssssslssssssllss"],
                    {"s": s, "l": l, "c": c, "w": w})
    k.slab([(-0.42, 0.18), (0.4, 0.2), (0.34, -0.22), (-0.36, -0.24)], 0, 1.75, rock)
    k.quad((-0.41, 0.21, 1.72), (0.39, 0.23, 1.72), (0.39, 0.23, 0.35), (-0.41, 0.21, 0.35), face, (0, -1, 1), "Glow")
    k.turned(0, 0, [(0.5, 1.7), (0.38, 2.0), (0, 2.3)], rock, 5, squash=0.5)
    for x, y in ((-0.42, 0.45), (0.4, 0.42), (0.02, 0.55)):
        k.turned(x, y, [(0.09, 0), (0.16, 0.12), (0.13, 0.26), (0, 0.33)], bone, 6)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the Illegal Animal Merchant


def _wheel(k, x, y, r, uv, hub):
    ring = [(x + math.cos(a) * r, y, r + math.sin(a) * r) for a in (2 * math.pi * q / 10 for q in range(10))]
    for s in (1, -1):
        k.face([(p[0], p[1] + 0.05 * s, p[2]) for p in ring], [(uv[0] + 16 + math.cos(2 * math.pi * q / 10) * 15, uv[1] + 16 + math.sin(2 * math.pi * q / 10) * 15) for q in range(10)], (x, y - s, r))
    k.turned(x, y, [(0.06, r - 0.06), (0.06, r + 0.06)], hub, 4)


def beast_wagon():
    """The merchant's wagon: painted boards, a striped round top with lamps, hung with cages and wares.
    Three tiles long, its side to the south."""
    k = Kit()
    wood, gold, stripes, lamp, iron = k.mat("wood", WOOD), k.mat("glow", GOLD[1:4]), k.mat("stripes", RED, other=CREAM), k.mat("glow", LAMP), k.mat("iron", IRON)
    G, g, y, d, r, w = C("#28441a"), C("#467030"), C("#f6c640"), C("#14240e"), C("#d8503c"), C("#fff2a0")
    side = k.paint(["yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy", "GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG", "GgyyyyyyggGGddddddddGGggyyyyyygG", "GyggrrggygGddwwddddddGgyggrrggyG", "GygrrrrgygGdwwddyyddGGgygrrrrgyG",
                    "GygrwrrgygGddddyddydGGgygrrwrgyG", "GygrrrrgygGddddyyyydGGgygrrrrgyG", "GyggrrggygGddddddddddGgyggrrggyG", "GgyyyyyyggGGddddddddGGggyyyyyygG", "GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG", "yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy", "dddddddddddddddddddddddddddddddd"],
                   {"G": G, "g": g, "y": y, "d": d, "r": r, "w": w})
    t, p = C("#5e351c"), C("#aa703e")
    spokes = k.paint([("................................"[:32])] * 32, {}, t)
    for yy in range(32):
        for xx in range(32):
            a, q = math.atan2(yy - 15.5, xx - 15.5), math.hypot(yy - 15.5, xx - 15.5)
            on = q > 12 or q < 4 or abs(math.sin(a * 4)) < 2.2 / max(q, 1)
            k.img.putpixel((spokes[0] + xx, spokes[1] + yy), ((y if q < 4 or 12 < q < 13 else p) if on else C("#140a06"))[:3] + (255,))
    k.box(-1.3, -0.5, 0.45, 1.3, 0.5, 1.35, side, top=wood)
    k.box(-1.4, -0.56, 0.36, 1.4, 0.56, 0.47, gold, lid=False)
    # the round top, striped, with a fringe
    n = 7
    for i in range(n):
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        p0, p1 = (-math.cos(a0) * 0.62, 1.35 + math.sin(a0) * 0.75), (-math.cos(a1) * 0.62, 1.35 + math.sin(a1) * 0.75)
        k.quad((-1.45, p0[0], p0[1]), (1.45, p0[0], p0[1]), (1.45, p1[0], p1[1]), (-1.45, p1[0], p1[1]), stripes, (0, 0, 1.2))
        for x in (-1.38, 1.38):
            k.face([(x, 0, 1.35), (x, p0[0], p0[1]), (x, p1[0], p1[1])], [(stripes[0] + 2, stripes[1] + 2), (stripes[0] + 2 + i * 4, stripes[1] + 20), (stripes[0] + 6 + i * 4, stripes[1] + 20)], (0, 0, 1.3))
    for x in (-0.95, 0.95):
        _wheel(k, x, 0.6, 0.42, spokes, gold)
        _wheel(k, x, -0.6, 0.42, spokes, gold)
    for x in (-1.5, 1.5):                                # lamps at its corners
        k.box(x - 0.1, 0.5, 1.05, x + 0.1, 0.7, 1.35, lamp, mat="Glow")
        k.turned(x, 0.6, [(0.16, 1.35), (0, 1.5)], iron, 4, turn=math.pi / 4)
    k.beam((1.35, 0.15, 0.45), (2.1, 0.15, 0.12), 0.08, wood)
    k.beam((1.35, -0.15, 0.45), (2.1, -0.15, 0.12), 0.08, wood)
    return k, k.img


def beast_cage():
    """A cage on a gilded base, its bars bent outward, straw and bones in it."""
    k = Kit()
    gold, iron, wood, straw = k.mat("glow", GOLD[:4]), k.mat("iron", IRON[1:]), k.mat("wood", WOOD), k.mat("fur", GOLD[1:])
    k.box(-0.5, -0.5, 0, 0.5, 0.5, 0.2, wood, top=straw)
    k.box(-0.53, -0.53, 0.14, 0.53, 0.53, 0.2, gold, lid=False)
    for i in range(6):
        t = -0.45 + i * 0.18
        for a, b in (((t, -0.45), (t, -0.45)), ((-0.45, t), (-0.45, t)), ((0.45, t), (0.45, t)), ((t, 0.45), (t, 0.45))):
            bend = 0.1 if i in (2, 3) and a[1] == 0.45 else 0
            k.beam((a[0] + (bend if i == 3 else -bend), a[1] + bend, 0.2), (b[0], b[1], 1.1), 0.05, iron)
    k.box(-0.52, -0.52, 1.1, 0.52, 0.52, 1.2, gold, top=iron)
    k.turned(0, 0, [(0.5, 1.2), (0.28, 1.42), (0.06, 1.5), (0.1, 1.6), (0, 1.7)], [iron, iron, gold, gold], 8)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the False Sword in the Stone


def rune_stone():
    """A leaning standing stone, a column of runes burning in it and a floating shard over it."""
    k = Kit()
    rock, moss, gem = k.mat("rock", GREY), k.mat("rock", GREEN[:4]), k.mat("glow", VIOLET)
    s, l, v, w = C("#525868"), C("#767e90"), C("#b070ff"), C("#ecd0ff")
    runes = k.paint(["slssssls", "ssvwvsss", "ssvssvss", "ssvvwsss", "lssssssl", "ssvssvss", "sssvwsss", "ssvssvss", "sslsssss", "ssvvwvss", "ssssvsss", "ssvwvsss", "sssssssl", "ssvssvss", "ssvwvvss", "ssssssss"], {"s": s, "l": l, "v": v, "w": w})
    k.turned(0, 0, [(0.5, 0), (0.42, 0.2), (0.36, 1.5, 0.12, 0), (0.22, 1.95, 0.18, 0), (0, 2.05, 0.2, 0)], [moss, rock, rock, rock], 6, turn=math.pi / 6)
    k.quad((-0.04, 0.35, 1.5), (0.28, 0.35, 1.5), (0.16, 0.45, 0.25), (-0.2, 0.45, 0.25), runes, (0, -1, 0.9), "Glow")
    k.turned(0.18, 0, [(0, 2.3), (0.14, 2.52), (0, 2.8)], gem, 4, "Glow")
    return k, k.img


def fallen_knight():
    """A knight who pulled at it once: kneeling armour, empty, his sword planted before him."""
    k = Kit()
    iron, dark, cape, gold, steel = k.mat("iron", IRON[1:]), k.mat("iron", IRON[:4]), k.mat("cloth", VIOLET[:3]), k.mat("glow", GOLD[1:4]), k.mat("bone", GREY)
    k.box(-0.24, -0.2, 0, -0.04, 0.25, 0.22, dark)
    k.box(0.06, -0.05, 0, 0.26, 0.15, 0.4, dark)
    k.turned(0, -0.05, [(0.22, 0.2), (0.3, 0.55), (0.32, 0.8), (0.12, 0.92)], [iron, iron, dark], 8)
    k.quad((-0.3, -0.24, 0.8), (0.3, -0.24, 0.8), (0.5, -0.5, 0), (-0.5, -0.5, 0), cape, (0, -2, 0.4))
    k.quad((-0.3, -0.26, 0.8), (0.3, -0.26, 0.8), (0.5, -0.52, 0), (-0.5, -0.52, 0), cape, (0, 2, 0.4))
    for x in (-0.36, 0.36):
        k.turned(x, -0.02, [(0.12, 0.62), (0.17, 0.75), (0, 0.92)], gold, 6)
        k.beam((x, 0.02, 0.7), (x * 0.25, 0.42, 0.72), 0.13, iron)
    k.turned(0, 0.06, [(0.13, 0.88), (0.17, 1.0), (0.13, 1.16), (0, 1.24)], iron, 7)
    k.box(-0.12, 0.2, 0.99, 0.12, 0.24, 1.05, dark)
    k.box(-0.045, 0.44, 0, 0.045, 0.5, 0.75, steel)
    k.box(-0.2, 0.43, 0.75, 0.2, 0.51, 0.82, gold)
    k.box(-0.03, 0.45, 0.82, 0.03, 0.49, 1.0, cape)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the Rebel Outpost


def war_tent():
    """The commander's tent: blue and white canvas on four posts, its flap drawn back on a lit table."""
    k = Kit()
    canvas, wood, gold, lamp = k.mat("stripes", BLUE, other=CREAM), k.mat("wood", WOOD), k.mat("glow", GOLD[1:4]), k.mat("glow", LAMP)
    d, o, y, b, w = C("#120c10"), C("#3a1c10"), C("#ffc850"), C("#2e64ae"), C("#fff6c4")
    inside = k.paint(["bdddddddddddddb.", "bddddddyddddddbb", "bdddddywyddddddb", "bddddooyooddddbb", "bdddoooyoooddddb", "bddoooooooooddbb", "bdoooowyywoooodb", "booooyyyyyyooobb"], {"d": d, "o": o, "y": y, "b": b, "w": w}, b)
    k.box(-1.25, -1.0, 0, 1.25, 0.8, 1.0, canvas, front=canvas)
    k.quad((-0.6, 0.82, 1.0), (0.6, 0.82, 1.0), (0.6, 0.82, 0), (-0.6, 0.82, 0), inside, (0, 0, 0.5), "Glow")
    for s in (-1, 1):                                # the flaps, tied back
        k.face([(s * 0.6, 0.84, 1.0), (s * 0.1, 0.9, 1.0), (s * 0.5, 0.94, 0.45), (s * 0.66, 0.9, 0)], [(canvas[0] + 2, canvas[1] + 1), (canvas[0] + 14, canvas[1] + 1), (canvas[0] + 8, canvas[1] + 18), (canvas[0] + 3, canvas[3] - 2)], (0, 0, 0.5))
    k.roof((-1.45, -1.2, 1.45, 1.0), (-0.1, -0.15, 0.1, -0.05), 0.95, 2.3, canvas, canvas, 0, 0, 4)
    k.box(-0.04, -0.14, 2.3, 0.04, -0.06, 2.95, wood)
    k.turned(0, -0.1, [(0.08, 2.95), (0, 3.1)], gold, 5)
    k.flag(0.04, -0.1, 2.5, 2.9, 0.7, canvas)
    for x in (-1.4, 1.4):
        k.beam((x, 0.95, 0.95), (x * 1.25, 1.35, 0), 0.04, wood)
    k.box(0.95, 0.85, 0.6, 1.1, 1.0, 0.85, lamp, mat="Glow")
    return k, k.img


def watchtower():
    """A lookout's platform on crossed legs, a ladder, a brazier burning on it and the rebels' star."""
    k = Kit()
    wood, plank, iron, fire = k.mat("wood", WOOD), k.mat("wood", PALE), k.mat("iron", IRON), k.mat("glow", FIRE[1:])
    b, B, w, y = C("#1c3c74"), C("#2e64ae"), C("#f0f8ff"), C("#f6c640")
    star = k.paint(["yyyyyyyyyyyy", "bBBBBBBBBBBb", "bBBBBwwBBBBb", "bBBBBwwBBBBb", "bBwwwwwwwwBb", "bBBwwwwwwBBb", "bBBBwwwwBBBb", "bBBwwwwwwBBb", "bBBwwBBwwBBb", "bBwwBBBBwwBb", "bBBBBBBBBBBb", "bBBBBBBBBBBb", "bbBBbBBbBBbb", ".bb.bbb.bbb."], {"b": b, "B": B, "w": w, "y": y})
    for x in (-0.55, 0.55):
        for y0 in (-0.5, 0.5):
            k.beam((x * 1.25, y0 * 1.25, 0), (x, y0, 1.7), 0.13, wood)
            k.box(x - 0.05, y0 - 0.05, 1.8, x + 0.05, y0 + 0.05, 2.25, wood)
    for y0 in (-0.55, 0.55):
        k.beam((-0.62, y0, 0.3), (0.58, y0, 1.5), 0.08, wood)
        k.beam((0.62, y0, 0.3), (-0.58, y0, 1.5), 0.08, wood)
    k.box(-0.75, -0.7, 1.68, 0.75, 0.7, 1.8, wood, top=plank)
    for y0 in (-0.5, 0.5):
        k.beam((-0.6, y0, 2.2), (0.6, y0, 2.2), 0.07, wood)
    for x in (-0.55, 0.55):
        k.beam((x, -0.55, 2.2), (x, 0.55, 2.2), 0.07, wood)
    k.turned(0, 0, [(0.08, 1.8), (0.1, 2.0), (0.26, 2.2)], iron, 7)
    k.turned(0, 0, [(0.22, 2.2), (0.24, 2.35), (0.1, 2.6), (0, 2.8)], fire, 6, "Glow")
    k.quad((-0.42, 0.72, 1.78), (0.42, 0.72, 1.78), (0.42, 0.74, 0.85), (-0.42, 0.74, 0.85), star, (0, 0, 1.2))
    return k, k.img


def sandbags():
    """A low wall of sandbags, two deep, a shield leant on it."""
    k = Kit()
    bag, blue, gold = k.mat("cloth", PALE), k.mat("cloth", BLUE), k.mat("glow", GOLD[1:4])
    for row, (z, xs) in enumerate(((0, (-0.36, 0, 0.36)), (0.22, (-0.18, 0.18)))):
        for x in xs:
            k.turned(x, 0, [(0.15, z), (0.23, z + 0.06), (0.22, z + 0.18), (0, z + 0.25)], bag, 7, squash=1.15)
    k.turned(0.22, 0.34, [(0.02, 0.02), (0.18, 0.12), (0.2, 0.42), (0, 0.5)], [blue, blue, gold], 6, squash=0.3)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the Giant Critter Brood


def hive_spire():
    """A spire of chewed earth and shell, ribbed, holes glowing up it, eggs budding from its foot."""
    k = Kit()
    shell, dark, slime, glow = k.mat("scales", AMBER), k.mat("rock", AMBER[:3]), k.mat("slime", SLIME), k.mat("glow", SLIME[2:])
    k.turned(0, 0, [(0.8, 0), (0.62, 0.35), (0.66, 0.6, 0.04, 0), (0.46, 0.95, 0.1, 0), (0.5, 1.2, 0.12, 0), (0.3, 1.65, 0.1, 0), (0.33, 1.85, 0.06, 0), (0.12, 2.5, -0.1, 0), (0, 2.9, -0.28, 0)], [dark, shell, dark, shell, dark, shell, dark, shell], 8)
    for x, y, z, r in ((-0.2, 0.6, 0.35, 0.13), (0.28, 0.5, 0.8, 0.12), (-0.05, 0.46, 1.25, 0.1), (0.2, 0.3, 1.7, 0.08)):
        ring = [(x + math.cos(a) * r, y, z + math.sin(a) * r * 1.3) for a in (2 * math.pi * q / 7 for q in range(7))]
        k.face(ring, [(glow[0] + 16 + math.cos(2 * math.pi * q / 7) * 15, glow[1] + 16 + math.sin(2 * math.pi * q / 7) * 15) for q in range(7)], (x, y - 1, z), "Glow")
    for x, y, r in ((-0.75, 0.35, 0.26), (0.8, 0.3, 0.22), (0.45, 0.72, 0.18), (-0.4, 0.8, 0.16)):
        k.turned(x, y, [(r * 0.7, 0), (r, r * 0.8), (r * 0.75, r * 1.8), (0, r * 2.4)], slime, 7)
    return k, k.img


def egg_pod():
    """A clutch of great eggs in a cradle of webbing, light in them."""
    k = Kit()
    slime, glow, web = k.mat("slime", SLIME), k.mat("glow", SLIME[1:]), k.mat("bone", BONE)
    for x, y, r, lit in ((-0.28, -0.12, 0.3, 0), (0.28, -0.05, 0.34, 1), (0, 0.28, 0.26, 0)):
        k.turned(x, y, [(r * 0.6, 0), (r, r * 0.8), (r * 0.8, r * 1.9), (0, r * 2.6)], glow if lit else slime, 8, "Glow" if lit else None)
    for a in range(6):
        t = a * math.pi / 3 + 0.3
        k.arc((math.cos(t) * 0.75, math.sin(t) * 0.75, 0), (math.cos(t) * 0.6, math.sin(t) * 0.6, 0.45), (math.cos(t) * 0.1, math.sin(t) * 0.1, 0.62), [0.05, 0.04, 0.02], web, 4, 4)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the Infernal Ironsmith


def great_furnace():
    """A furnace shaped like a horned skull, fire in its jaws and eyes, a stack behind. Three wide."""
    k = Kit()
    iron, stone, fire, coal, gold = k.mat("iron", IRON), k.mat("stone", BASALT), k.mat("glow", FIRE), k.mat("lava", FIRE), k.mat("glow", GOLD[1:4])
    k.slab([(-1.3, 0.75), (1.3, 0.75), (1.45, -0.6), (0.9, -1.0), (-0.9, -1.0), (-1.45, -0.6)], 0, 0.35, stone)
    k.turned(0, -0.1, [(1.15, 0.35), (1.22, 1.0), (1.05, 1.6), (0.6, 2.05)], [iron, iron, stone], 10, squash=0.75)
    k.lid(0, -0.1, 2.02, 0.6, coal, 10, "Glow")
    # jaws, teeth, eyes
    k.quad((-0.62, 0.86, 1.05), (0.62, 0.86, 1.05), (0.62, 0.86, 0.36), (-0.62, 0.86, 0.36), fire, (0, -1, 0.7), "Glow")
    k.box(-0.78, 0.7, 1.02, 0.78, 0.98, 1.16, iron)
    for i in range(5):
        x = -0.52 + i * 0.26
        k.turned(x, 0.92, [(0.0, 0.76), (0.09, 1.03)], gold, 4)
        k.turned(x, 0.92, [(0.09, 0.36), (0, 0.6)], gold, 4)
    for s in (-1, 1):
        k.face([(s * 0.2, 0.85, 1.3), (s * 0.62, 0.8, 1.52), (s * 0.58, 0.82, 1.26)], [(fire[0] + 16, fire[1] + 16), (fire[0] + 20, fire[1] + 12), (fire[0] + 20, fire[1] + 20)], (0, -1, 1.3), "Glow")
        k.arc((s * 0.95, 0, 1.4), (s * 1.9, 0.2, 1.5), (s * 1.7, 0.2, 2.5), [0.24, 0.16, 0.03], stone, 6, 6)
    k.box(-0.3, -0.95, 1.4, 0.3, -0.45, 3.1, stone, lid=False)
    k.box(-0.38, -1.03, 3.1, 0.38, -0.37, 3.25, iron, top=coal)
    return k, k.img


def forge_rack():
    """A rack of his work: swords, an axe and a spear, their edges still red."""
    k = Kit()
    iron, wood, steel, hot = k.mat("iron", IRON), k.mat("wood", WOOD), k.mat("bone", GREY), k.mat("glow", FIRE[2:])
    for x in (-0.6, 0.6):
        k.beam((x, -0.12, 0), (x, -0.12, 1.2), 0.12, iron)
        k.turned(x, -0.12, [(0.1, 1.2), (0, 1.42)], iron, 4)
    k.beam((-0.65, -0.1, 0.95), (0.65, -0.1, 0.95), 0.09, wood)
    k.beam((-0.65, -0.1, 0.3), (0.65, -0.1, 0.3), 0.09, wood)
    for x, kind in ((-0.4, 0), (-0.12, 1), (0.16, 2), (0.42, 0)):
        if kind == 0:
            k.box(x - 0.05, -0.02, 0.15, x + 0.05, 0.03, 1.05, steel)
            k.box(x - 0.015, 0.03, 0.2, x + 0.015, 0.04, 1.0, hot, mat="Glow")
            k.box(x - 0.13, -0.03, 1.05, x + 0.13, 0.05, 1.12, wood)
            k.box(x - 0.03, -0.02, 1.12, x + 0.03, 0.03, 1.32, iron)
        else:
            k.box(x - 0.025, -0.02, 0.1, x + 0.025, 0.03, 1.4, wood)
            if kind == 1:
                k.slab([(x - 0.2, -0.03), (x + 0.2, -0.03), (x + 0.2, 0.05), (x - 0.2, 0.05)], 1.08, 1.4, steel)
                k.box(x - 0.23, -0.02, 1.1, x - 0.2, 0.05, 1.38, hot, mat="Glow")
                k.box(x + 0.2, -0.02, 1.1, x + 0.23, 0.05, 1.38, hot, mat="Glow")
            else:
                k.turned(x, 0, [(0.02, 1.35), (0.1, 1.48), (0, 1.8)], hot, 4, "Glow")
    return k, k.img


def lava_trough():
    """A quenching trough of molten metal, ingots stacked by it."""
    k = Kit()
    iron, lava, hot = k.mat("iron", IRON), k.mat("lava", FIRE), k.mat("glow", FIRE[2:])
    k.box(-0.5, -0.32, 0, 0.5, 0.32, 0.4, iron, top=lava)
    k.quad((-0.42, -0.24, 0.41), (0.42, -0.24, 0.41), (0.42, 0.24, 0.41), (-0.42, 0.24, 0.41), lava, None, "Glow")
    for x, y, z in ((-0.3, 0.48, 0), (0.0, 0.48, 0), (0.3, 0.48, 0), (-0.15, 0.48, 0.12), (0.15, 0.48, 0.12)):
        k.box(x - 0.13, y - 0.07, z, x + 0.13, y + 0.07, z + 0.11, hot if z else iron, mat="Glow" if z else None)
    return k, k.img


# ------------------------------------------------------------------------------------------------
# the Slumbering Dragon


def obsidian_fang():
    """Obsidian in great fangs, fire deep in their cracks."""
    k = Kit()
    rock, gem, hot = k.mat("gem", BASALT), k.mat("rock", BASALT), k.mat("glow", FIRE[:4])
    k.turned(0, 0, [(0.75, 0), (0.6, 0.18), (0, 0.3)], gem, 7)
    k.crystal(-0.28, -0.2, 2.5, 0.34, rock, (-0.35, -0.1))
    k.crystal(0.32, -0.1, 1.8, 0.28, rock, (0.4, 0))
    k.crystal(0.0, 0.26, 1.15, 0.22, rock, (0.05, 0.25))
    k.crystal(-0.5, 0.2, 0.8, 0.16, rock, (-0.3, 0.2))
    k.crystal(0.1, 0.05, 1.35, 0.15, hot, (0.02, 0.05), mat="Glow")
    return k, k.img


def dragon_skull():
    """The skull of the last dragon that wanted this hoard, half sunk in gold. Three tiles wide."""
    k = Kit()
    bone, dark, gold, eye = k.mat("bone", BONE), k.mat("rock", BASALT[:3]), k.mat("coins", GOLD), k.mat("glow", FIRE[1:5])
    k.turned(0, 0, [(1.45, 0), (1.1, 0.2), (0, 0.42)], gold, 10, squash=0.85, plan=1.5)
    k.turned(0, -0.35, [(0.62, 0.15), (0.78, 0.7), (0.66, 1.15), (0.25, 1.4), (0, 1.42)], bone, 9, squash=0.85)
    k.slab([(-0.5, 0.2), (0.5, 0.2), (0.34, 1.0), (0.2, 1.12), (-0.2, 1.12), (-0.34, 1.0)], 0.45, 0.82, bone)
    k.slab([(-0.42, 0.3), (0.42, 0.3), (0.26, 0.95), (-0.26, 0.95)], 0.16, 0.3, bone)
    for s in (-1, 1):
        for i in range(4):
            y = 0.42 + i * 0.2
            x = s * (0.46 - i * 0.055)
            k.turned(x, y, [(0, 0.16), (0.07, 0.48)], bone, 4)
        ring = [(s * 0.36 + math.cos(a) * 0.19, 0.24, 0.96 + math.sin(a) * 0.16) for a in (2 * math.pi * q / 7 for q in range(7))]
        k.face(ring, [(dark[0] + 16 + math.cos(2 * math.pi * q / 7) * 14, dark[1] + 16 + math.sin(2 * math.pi * q / 7) * 14) for q in range(7)], (s * 0.36, -1, 0.9))
        k.turned(s * 0.36, 0.28, [(0, 0.9), (0.06, 0.96), (0, 1.02)], eye, 4, "Glow")
        k.box(s * 0.13 - 0.05, 1.1, 0.66, s * 0.13 + 0.05, 1.14, 0.76, dark)
        k.arc((s * 0.5, -0.45, 1.1), (s * 1.5, -0.7, 1.2), (s * 1.45, -0.6, 2.3), [0.2, 0.14, 0.03], bone, 6, 7)
        k.arc((s * 0.3, -0.6, 1.3), (s * 0.7, -1.0, 1.7), (s * 0.6, -1.0, 2.3), [0.14, 0.09, 0.02], bone, 5, 5)
    return k, k.img


def gold_pillar():
    """A pillar of the hall this was, snapped off, with coin banked against it."""
    k = Kit()
    stone, gold, coins = k.mat("stone", BASALT), k.mat("glow", GOLD[1:4]), k.mat("coins", GOLD)
    k.box(-0.42, -0.42, 0, 0.42, 0.42, 0.25, stone)
    k.turned(0, 0, [(0.36, 0.25), (0.3, 0.4), (0.28, 1.35), (0.3, 1.5), (0.2, 1.8, 0.06, 0), (0, 1.95, 0.12, 0)], [gold, stone, gold, stone, stone], 8)
    k.turned(0.35, 0.42, [(0.42, 0), (0.3, 0.16), (0, 0.36)], coins, 8, plan=0.6)
    k.turned(-0.42, 0.35, [(0.3, 0), (0.2, 0.12), (0, 0.25)], coins, 7, plan=0.6)
    return k, k.img


# name -> (builder, tiles round its own it fills: (x0, y0, x1, y1), shadow, effect)
def fx(color, color2=None, rate=8, size=5, rise=0.6, life=1.6, z=0.6, lo=0.1, hi=0.5, speed=0.05):
    return ("Souls", {"color": color, "color2": color2 or color, "rate": str(rate), "minRadius": str(lo), "maxRadius": str(hi), "speed": str(speed),
                      "rise": str(rise), "life": str(life), "lifeVariance": str(round(life / 4, 2)), "size": str(size), "zOffset": str(z)})


MODELS = {
    "R2 Tavern Bar": (tavern_bar, (-2, -1, 2, 0), 0.3, None),
    "R2 Tavern Table": (tavern_table, (0, 0, 0, 0), 0.3, None),
    "R2 Ship Mast": (ship_mast, (0, 0, 0, 0), 0.3, None),
    "R2 Keg Stack": (keg_stack, (0, 0, 0, 0), 0.3, None),
    "R2 Wolf Den": (wolf_den, (-1, -1, 1, 0), 0.3, None),
    "R2 Moon Stone": (moon_stone, (0, 0, 0, 0), 0.3, fx("0xD8ECFF", "0x6A8CC0", 5, 4, 0.5, 2.2, 0.9, 0.3, 0.9)),
    "R2 Merchant Wagon": (beast_wagon, (-1, 0, 1, 0), 0.3, None),
    "R2 Beast Cage": (beast_cage, (0, 0, 0, 0), 0.3, None),
    "R2 Rune Stone": (rune_stone, (0, 0, 0, 0), 0.3, fx("0xB070FF", "0x5A28B0", 7, 5, 0.8, 1.8, 0.5, 0.2, 0.7)),
    "R2 Fallen Knight": (fallen_knight, (0, 0, 0, 0), 0.3, None),
    "R2 War Tent": (war_tent, (-1, -1, 1, 0), 0.3, None),
    "R2 Watchtower": (watchtower, (0, 0, 0, 0), 0.3, fx("0xFFB030", "0xD04010", 12, 5, 1.2, 0.9, 2.4, 0.05, 0.25)),
    "R2 Sandbags": (sandbags, (0, 0, 0, 0), 0.25, None),
    "R2 Hive Spire": (hive_spire, (0, 0, 0, 0), 0.3, fx("0xD8F060", "0x6C8C18", 5, 5, 0.5, 2.4, 1.0, 0.3, 1.0)),
    "R2 Egg Pod": (egg_pod, (0, 0, 0, 0), 0.25, None),
    "R2 Great Furnace": (great_furnace, (-1, -1, 1, 0), 0.3, fx("0xFFA830", "0x5A5460", 26, 8, 1.6, 2.2, 3.0, 0.05, 0.5)),
    "R2 Forge Rack": (forge_rack, (0, 0, 0, 0), 0.3, None),
    "R2 Lava Trough": (lava_trough, (0, 0, 0, 0), 0.25, fx("0xFFD060", "0xF06010", 8, 4, 1.0, 0.9, 0.4, 0.1, 0.4)),
    "R2 Obsidian Fang": (obsidian_fang, (0, 0, 0, 0), 0.3, fx("0xFF8020", "0x902008", 5, 4, 0.9, 1.6, 0.3, 0.2, 0.7)),
    "R2 Dragon Skull": (dragon_skull, (-1, -1, 1, 0), 0.3, fx("0xFFE070", "0xE09020", 6, 4, 0.4, 1.4, 0.3, 0.4, 1.4)),
    "R2 Gold Pillar": (gold_pillar, (0, 0, 0, 0), 0.3, None),
}

# ------------------------------------------------------------------------------------------------
# floors: a picture 16 tiles across laid under each camp; `paint(x, y, r, a, f)` in tiles from its
# middle, a the angle, f the frame, gives a colour and how much of it

SPAN = 16
SIZE = SPAN * 8


def floor(paint, frames=1):
    out = []
    for f in range(frames):
        img = Image.new("RGBA", (SIZE, SIZE))
        for j in range(SIZE):
            for i in range(SIZE):
                x, y = (i + 0.5) / 8 - SPAN / 2, (j + 0.5) / 8 - SPAN / 2
                got = paint(x, y, math.hypot(x, y), math.atan2(y, x), f, h2(i, j, 5))
                if got:
                    img.putpixel((i, j), tuple(got[0][:3]) + (int(255 * max(0, min(1, got[1]))),))
        out.append(img)
    return out


def seg(x, y, x0, y0, x1, y1):
    """How far (x, y) is from a line."""
    dx, dy = x1 - x0, y1 - y0
    t = max(0, min(1, ((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy)))
    return math.hypot(x - x0 - dx * t, y - y0 - dy * t)


def starry(a, n, r0, r1, turn=0.0):
    """The radius of an n-pointed star's edge at angle a."""
    p = math.pi / n
    t = (a + turn) % (2 * p)
    t = abs(t - p) / p
    return 1 / ((1 - (1 - t)) / r0 + (1 - t) / r1) if t < 1 else r0


def f_tavern(x, y, r, a, f, g):
    worn = 0.8 - 0.5 * (g > 0.8)
    if 4.55 < r < 5.2:                                   # a rope round it
        return (C("#d8b478") if int(a * 22 + r * 3) % 3 else C("#8a6436")), 0.95
    if 4.3 < r < 5.45:
        return C("#2a140c"), 0.75
    big, small = starry(a, 4, 4.0, 0.9), starry(a, 4, 2.7, 0.9, math.pi / 4)
    side = (a % (math.pi / 2)) < math.pi / 4
    if r < 0.55:
        return (C("#f6c640") if r < 0.35 else C("#5a3006")), 1
    if r < big:
        return (C("#b03030") if side else C("#6a1620")), worn
    if r < small:
        return (C("#e8d4a0") if not side else C("#a08454")), worn
    if 2.9 < r < 3.15:
        return C("#e8d4a0"), worn
    if r < 4.3:
        return C("#1c3c50"), 0.6 - 0.25 * (g > 0.7)
    for px, py, pr in ((5.9, -2.2, 0.8), (-5.8, 3.0, 1.0), (2.6, 6.2, 0.7), (-6.4, -4.6, 0.55)):      # spilt ale
        d = math.hypot(x - px, (y - py) * 1.3) + 0.15 * math.sin(a * 9)
        if d < pr:
            return (C("#e8b44c") if d < pr * 0.7 else C("#f8e0a0")), 0.6
    return None


def f_wolves(x, y, r, a, f, g):
    edge = 6.8 + 0.5 * math.sin(a * 5) + 0.3 * math.sin(a * 11 + 1)
    for k in (-1, 0, 1):                                  # three great claw marks across the ring
        t = x * 0.75 + y * 0.66
        o = -x * 0.66 + y * 0.75 - k * 1.15 - 0.25 * math.sin(t * 0.5)
        w = 0.27 * max(0, 1 - (t / 5.8) ** 2) ** 0.5 if abs(t) < 5.8 else 0
        if abs(o) < w:
            return (C("#8a1420") if abs(o) < w * 0.5 else C("#2a1210")), 0.95
    crescent = r < 4.5 and math.hypot(x - 1.5, y + 0.7) > 3.7
    if crescent:
        return (C("#e4ecf8") if g > 0.25 else C("#a8b4c8")), 0.82
    if 5.3 < r < 5.65 and g > 0.12:
        return C("#e4ecf8"), 0.75
    n = int((a + math.pi) / (2 * math.pi) * 12)               # paw marks round it
    ca = (n + 0.5) / 12 * 2 * math.pi - math.pi
    px, py = x - math.cos(ca) * 6.2, y - math.sin(ca) * 6.2
    u, v = px * math.cos(ca) + py * math.sin(ca), -px * math.sin(ca) + py * math.cos(ca)
    if math.hypot(u + 0.1, v) < 0.28 or any(math.hypot(u - 0.3, v - q) < 0.13 for q in (-0.28, 0, 0.28)):
        return C("#e4ecf8"), 0.7
    if r < edge:
        return C("#241a16"), 0.35 + 0.15 * g
    return None


def f_merchant(x, y, r, a, f, g):
    if 6.6 < r < 7.6:                                      # a show ring, its kerb striped
        red = int((a + math.pi) / (2 * math.pi) * 32) % 2
        shade = 0.95
        if r < 6.75 or r > 7.45:
            return C("#5a3006"), shade
        return (C("#b83430") if red else C("#f0e0b8")) if g > 0.06 else C("#8a7458"), shade
    if r < 1.9:                                            # a drum's star in the middle
        return (C("#f6c640") if r < starry(a, 5, 1.6, 0.65, math.pi / 2) else C("#7c1c24") if r < 1.7 else C("#f0e0b8")), 0.92
    if r < 6.6:
        straw = h2(int(x * 8 + y * 3), int(y * 2.5 - x), 3)
        return (C("#e0b860") if straw > 0.72 else C("#b88a44") if straw > 0.4 else C("#94682e")), 0.75
    return None


def rune(i, u, v):
    """One of eight signs, 5 by 7, as a test of a cell."""
    signs = ["1000110001101011000110001", "0010001010100010010000100", "1111000010001000100011110", "1010101110001000010000100",
             "1000101010001000101010001", "0111010000011100000101110", "1110010100111001000010000", "0010001110101010010000100"]
    c, w = int(u * 5), int(v * 5)
    return 0 <= c < 5 and 0 <= w < 5 and signs[i % 8][w * 5 + c] == "1"


def ring_runes(a, r, r0, r1, n, turn=0.0):
    """Whether a point is on a sign in a band of `n` written round a circle."""
    t = ((a + turn) / (2 * math.pi) * n) % n
    u, v = (t % 1 - 0.2) / 0.6, 1 - (r - r0) / (r1 - r0)
    return 0 <= u < 1 and 0 <= v < 1 and rune(int(t) * 3 + int(t) // 3, u, v)


def magic(lit, deep, r_in, r_out, n, points, f=0):
    """A circle of power: two rings of writing between, a star of lines inside."""
    def paint(x, y, r, a, f, g):
        pulse = 1.0 if f == 0 else 0.72
        if any(abs(r - q) < w for q, w in ((r_out, 0.14), (r_in, 0.1), (r_in * 0.34, 0.08))):
            return lit, 0.95 * pulse
        if any(abs(r - q) < w for q, w in ((r_out, 0.3), (r_in, 0.24))):
            return deep, 0.8
        if r_in < r < r_out and ring_runes(a, r, r_in + 0.28, r_out - 0.28, n, 0.0):
            return (C("#ffffff") if g > 0.75 and f == 0 else lit), 0.95 * pulse
        if r < r_in:
            for k in range(points):
                p0 = 2 * math.pi * k / points - math.pi / 2
                p1 = 2 * math.pi * (k + max(2, points // 3)) / points - math.pi / 2
                d = seg(x, y, math.cos(p0) * r_in, math.sin(p0) * r_in, math.cos(p1) * r_in, math.sin(p1) * r_in)
                if d < 0.085:
                    return lit, 0.9 * pulse
                if d < 0.2:
                    return deep, 0.7
        if r < r_out:
            return deep, 0.28 + 0.1 * g
        return None
    return paint


def f_sword(x, y, r, a, f, g):
    # cracks out from the stone, light in them
    for k in range(7):
        ca = k * 2 * math.pi / 7 + 0.3 + 0.16 * math.sin(r * 2.2 + k * 2)
        d = abs((a - ca + math.pi) % (2 * math.pi) - math.pi) * r
        w = 0.17 * (1 - r / 7.6)
        if r > 1.2 and d < w:
            return (C("#ff9cf0") if f == 0 else C("#d060e0")), 1
        if r > 1.2 and d < w + 0.12 and r < 7.2:
            return C("#1b1030"), 0.85
    return magic(C("#b888ff"), C("#32186a"), 4.9, 6.5, 22, 7, f)(x, y, r, a, f, g)


def f_rebels(x, y, r, a, f, g):
    worn = 0.85 - 0.6 * (g > 0.82)
    if r < starry(a, 5, 4.4, 1.75, math.pi / 2) and r > 0:
        edge = r > starry(a, 5, 4.0, 1.55, math.pi / 2)
        half = ((a + math.pi / 2) % (2 * math.pi / 5)) < math.pi / 5
        return (C("#f0f8ff") if edge else C("#3c8cdc") if half else C("#1c4c94")), worn
    if abs(r - 5.0) < 0.2 or abs(r - 5.7) < 0.1:
        return C("#f0f8ff"), worn * 0.9
    if 6.1 < r < 7.0:                                     # chevrons pointing in
        t = ((a + math.pi) / (2 * math.pi) * 16) % 1
        if abs((r - 6.1) - abs(t - 0.5) * 1.4) < 0.18:
            return C("#58a0e8"), worn * 0.9
    if r < 5:
        return C("#2a2a30"), 0.4
    return None


def f_brood(x, y, r, a, f, g):
    n = 13
    t = ((a + math.pi) / (2 * math.pi) * n) % 1
    sag = 1 - 0.1 * (1 - (2 * t - 1) ** 2)
    if r < 7.5 and min(t, 1 - t) * 2 * math.pi / n * r < 0.07 and r > 0.8:
        return C("#f4f0dc"), 1 - r / 22
    if 1.2 < r < 7.2 and abs((r / sag) % 1.15 - 0.55) < 0.07:
        return C("#f4f0dc"), 0.95 - r / 22
    blob = 3.1 + 0.7 * math.sin(a * 3 + 1) + 0.5 * math.sin(a * 7)
    if r < blob:
        vein = abs(math.sin(a * 5 + math.sin(r * 2) * 0.7)) < 0.13
        c = C("#f4ffa0") if vein and f == 0 else C("#c8e848") if vein else C("#8cac24") if r > blob - 0.35 else C("#546c14")
        return c, 0.85
    for px, py, pr in ((4.6, 2.8, 0.8), (-5.2, -1.5, 0.95), (-2.4, 5.6, 0.7), (3.4, -5.0, 0.9), (6.2, -0.8, 0.5)):
        d = math.hypot(x - px, y - py)
        if d < pr:
            return (C("#e8f890") if d < pr * 0.3 else C("#8cac24") if d > pr * 0.75 else C("#68881c")), 0.85
    if r < 6.6:
        return C("#1c1006"), 0.4 * (1 - r / 7)
    return None


def f_forge(x, y, r, a, f, g):
    # molten iron run in channels cut to a seal, in plates of black iron
    hot = [C("#ffe070"), C("#ffa826"), C("#f0640e")] if f == 0 else [C("#ffc040"), C("#f88418"), C("#d8480a")]
    d = 9.0
    for q in (2.4, 5.9):
        d = min(d, abs(r - q))
    for k in range(6):
        c0, s0 = math.cos(k * math.pi / 3), math.sin(k * math.pi / 3)
        c1, s1 = math.cos((k + 2) * math.pi / 3), math.sin((k + 2) * math.pi / 3)
        d = min(d, seg(x, y, c0 * 5.9, s0 * 5.9, c1 * 5.9, s1 * 5.9))
        d = min(d, seg(x, y, c0 * 5.9, s0 * 5.9, c0 * 7.6, s0 * 7.6))
    if d < 0.14:
        return hot[0 if g > 0.35 else 1], 1
    if d < 0.26:
        return hot[2], 1
    if d < 0.42:
        return C("#141018"), 1
    if r < 7.2:
        rivet = (abs(d - 0.75) < 0.1) and int(a * 12) % 3 == 0
        return (C("#8c94a8") if rivet else C("#3a3642") if g > 0.3 else C("#2c2834")), 0.92
    if r < 7.45:
        return C("#646b7e"), 0.9
    return None


def f_dragon(x, y, r, a, f, g):
    # gold lies thick in the middle and thins out; the rock burnt in a sunburst round it
    drift = 5.2 + 0.8 * math.sin(a * 4 + 0.6) + 0.5 * math.sin(a * 9)
    j = int((y + 20) * 3.4)
    u = (x + 20) * 2.5 + h2(j, 1, 3) * 3
    i = int(u)
    ox, oy = u % 1 - 0.5 + (h2(i, j, 1) - 0.5) * 0.45, ((y + 20) * 3.4) % 1 - 0.5 + (h2(i, j, 2) - 0.5) * 0.5
    there = h2(i, j, 8) < (1.0 if r < drift - 1.6 else 0.62 if r < drift else 0.28 if r < drift + 1.3 else 0.07 if r < 7.6 else 0)
    if there and math.hypot(ox, oy) < 0.47:
        kind = h2(i, j, 4)
        if kind > 0.965:
            return (C("#ff5070") if kind > 0.985 else C("#50d0ff")), 1
        shine = h2(i, j, 6 + f) > 0.9
        return (C("#fffbd0") if shine and math.hypot(ox + 0.15, oy + 0.15) < 0.2 else C("#f6c640") if oy < -0.05 else C("#c8841a") if math.hypot(ox, oy) < 0.36 else C("#7a4208")), 1
    if r < drift:
        return C("#5a3006"), 0.95
    ray = abs(math.sin(a * 8 + math.sin(r) * 0.2))
    if r < 7.8 and ray > 0.35 + (r - drift) * 0.28:
        return C("#0c080a"), 0.65
    return None


FLOORS = {
    "R2 Tavern Compass": (f_tavern, 1), "R2 Moon Circle": (f_wolves, 1), "R2 Show Ring": (f_merchant, 1), "R2 Sword Circle": (f_sword, 2),
    "R2 Rebel Star": (f_rebels, 1), "R2 Brood Web": (f_brood, 2), "R2 Forge Seal": (f_forge, 2), "R2 Hoard Floor": (f_dragon, 2),
}
