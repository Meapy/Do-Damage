"""The three newest lands' solid scenery and painted floors (tools/build_realm2.py): a landmark and what
stands round each lair, as land_scenery.py's, and their ordinary scenery solid too."""
import math

from .big import C, R
from .camp_scenery import fx, ring_runes, seg, starry
from .land_scenery import ONE, disc, rim, spot
from .solid import BASALT, BONE, CREAM, FIRE, GOLD, GREEN, GREY, IRON, LAMP, PALE, RED, SLIME, WOOD, Kit, h2

SLATE = R("#12141c", "#242836", "#3c4254", "#5a6278", "#8089a0")
CHURCH = R("#20221c", "#3c4036", "#5e6454", "#868c74", "#b0b698")
ROBE = R("#141018", "#2c2434", "#483c54", "#685878")
PUMP = R("#5c1a04", "#a83c08", "#e06c14", "#ff9c30", "#ffcc70")
CANDLE = R("#ff9010", "#ffd030", "#fff8a0", "#ffffff")
DEAD = R("#140e14", "#2c2028", "#4a3840", "#6c5658")
STRAW = R("#5c3c10", "#946820", "#d0a040", "#f4d478")
CORN = R("#24340c", "#48641c", "#789838", "#b0c860")
FROND = R("#08280c", "#105020", "#1c8034", "#48b44c", "#a0e070")
BARK = R("#20140c", "#44301c", "#6c5030", "#987850")
CRAG = R("#1c1418", "#382a2c", "#584644", "#7c6860", "#a08c7c")
RESIN = R("#6c2c04", "#b4600c", "#f0a020", "#ffd460", "#fff4b8")


# ------------------------------------------------------------------------------------------------ the Plaguebound Church


def church_front():
    """What's left of a church: its gable with a rose window lit green, its bell in the arch above."""
    k = Kit()
    stone, dark, lit, brass, roof, moss = k.mat("stone", CHURCH), k.mat("rock", CHURCH[:3]), k.mat("glow", SLIME[1:]), k.mat("iron", GOLD), k.mat("wood", SLATE), k.mat("rock", GREEN[:4])
    glass = k.mat("glow", SLIME[1:])
    for yy in range(32):                       # a rose window, leaded
        for xx in range(32):
            dx, dy = xx - 15.5, yy - 15.5
            r, a = math.hypot(dx, dy), math.atan2(dy, dx)
            lead = r > 14 or abs(r - 5) < 0.9 or abs(math.sin(a * 4)) < 0.16 and r > 5 or abs(r - 10.5 - 1.4 * math.cos(a * 8)) < 0.6
            c = C("#10140c") if lead else (C("#c8f048"), C("#58b8a0"), C("#f0d050"))[int((a + math.pi) / (math.pi / 4)) % 3 if r > 5 else 2]
            k.img.putpixel((glass[0] + xx, glass[1] + yy), tuple(int(v * (0.8 + 0.4 * h2(xx, yy, 2))) if v < 210 else v for v in c[:3]) + (255,))
    for s in (-1, 1):
        k.box(s * 1.0 - 0.3, -0.3, 0, s * 1.0 + 0.3, 0.3, 1.7, stone)
        k.box(s * 1.2 - 0.22, -0.35, 0, s * 1.2 + 0.22, 0.45, 0.9, stone, top=dark)
        k.turned(s * 1.1, 0, [(0.42, 1.7), (0.3, 1.9), (0, 2.8)], [stone, roof], 6)
    k.box(-0.72, -0.22, 1.15, 0.72, 0.22, 1.5, stone)
    k.slab([(-0.75, 0.2), (0.75, 0.2), (0.75, -0.2), (-0.75, -0.2)], 1.5, 2.1, stone)
    disc(k, 0, 0.31, 1.72, 0.5, glass, "Glow", 14)
    for s in (-1, 1):                          # the bell's arch
        k.box(s * 0.42 - 0.1, -0.16, 2.1, s * 0.42 + 0.1, 0.16, 2.75, stone)
    k.arc((-0.46, 0, 2.7), (0, 0, 3.4), (0.46, 0, 2.7), [0.14, 0.14], stone, 5, 6)
    k.turned(0, 0, [(0.28, 2.28), (0.2, 2.4), (0.16, 2.66), (0, 2.76)], brass, 9)
    k.turned(0, 0, [(0, 2.16), (0.07, 2.22), (0, 2.3)], dark, 6)
    k.beam((0, 0, 3.05), (0, 0, 3.6), 0.07, brass)
    k.beam((-0.17, 0, 3.42), (0.17, 0, 3.42), 0.07, brass)
    k.box(-0.68, -0.1, 0, 0.68, 0.02, 1.02, lit, mat="Glow")     # the light inside the door
    for s in (-1, 1):
        k.slab([(s * 0.7, 0.1), (s * 0.78, 0.6), (s * 0.7, 0.62), (s * 0.6, 0.12)], 0, 1.05, roof)
    for x, y, r in ((-1.3, 0.5, 0.2), (1.35, 0.5, 0.24), (0.9, 0.55, 0.14), (-0.85, 0.5, 0.15)):
        k.turned(x, y, [(r, 0), (r * 0.7, r * 0.8), (0, r)], moss, 6)
    return k, k.img


def plague_cauldron():
    """A cauldron of something the Doctor swears is medicine, boiling over."""
    k = Kit()
    iron, brew, fire, wood, bone = k.mat("iron", SLATE), k.mat("slime", SLIME[1:]), k.mat("lava", FIRE[1:]), k.mat("wood", WOOD), k.mat("bone", BONE)
    for q in range(6):
        a = q * math.pi / 3
        k.beam((math.cos(a) * 0.6, math.sin(a) * 0.6, 0.06), (math.cos(a + 2.6) * 0.3, math.sin(a + 2.6) * 0.3, 0.2), 0.13, wood)
        k.turned(math.cos(a + 0.5) * 0.35, math.sin(a + 0.5) * 0.35, [(0.12, 0), (0.09, 0.2), (0, 0.45)], fire, 5, "Glow")
    k.turned(0, 0, [(0.25, 0.32), (0.6, 0.5), (0.7, 0.85), (0.55, 1.12), (0.64, 1.22)], iron, 12)
    k.lid(0, 0, 1.15, 0.58, brew, 12, "Glow")
    for x, y, r in ((0.2, 0.15, 0.17), (-0.22, 0.2, 0.13), (0.0, -0.25, 0.2), (-0.3, -0.12, 0.1)):
        k.turned(x, y, [(r, 1.14), (r * 0.85, 1.14 + r * 0.6), (0, 1.14 + r)], brew, 7, "Glow")
    for a, l in ((1.2, 0.55), (2.1, 0.35), (0.5, 0.4), (4.4, 0.5)):
        c, s = math.cos(a), math.sin(a)
        k.tube([(c * 0.62, s * 0.62, 1.24), (c * 0.72, s * 0.72, 1.0), (c * 0.72, s * 0.72, 1.0 - l)], [0.1, 0.09, 0.05], brew, 5, "Glow")
    k.beam((0.3, -0.1, 1.1), (0.75, -0.2, 1.95), 0.06, wood)
    k.turned(-0.72, 0.4, [(0.12, 0), (0.17, 0.12), (0.13, 0.26), (0, 0.32)], bone, 7)
    return k, k.img


def mourning_angel():
    """A stone angel with its face in its hands, moss down one wing."""
    k = Kit()
    stone, dark, moss = k.mat("rock", GREY), k.mat("stone", GREY[:4]), k.mat("rock", GREEN[:4])
    k.box(-0.36, -0.3, 0, 0.36, 0.3, 0.3, dark)
    k.turned(0, 0, [(0.3, 0.3), (0.22, 0.75), (0.2, 1.1), (0.1, 1.25)], stone, 8)
    k.turned(0, 0.03, [(0.1, 1.2), (0.15, 1.34), (0.11, 1.48), (0, 1.55)], stone, 7)
    for s in (-1, 1):
        k.arc((s * 0.2, 0, 1.1), (s * 0.28, 0.25, 0.95), (s * 0.06, 0.2, 1.32), [0.08, 0.07, 0.05], stone, 5, 5)
        m = moss if s > 0 else stone
        for q, (x, z, h) in enumerate(((0.3, 0.75, 1.0), (0.44, 0.7, 0.85), (0.56, 0.75, 0.62))):
            k.slab([(s * (x - 0.1), -0.08), (s * (x + 0.08), -0.16), (s * (x + 0.08), -0.24), (s * (x - 0.1), -0.16)], z - q * 0.04, z + h, m if q else stone)
    k.turned(0.3, 0.3, [(0.14, 0), (0.08, 0.1), (0, 0.14)], moss, 6)
    return k, k.img


def leaning_grave():
    """Two gravestones that have given up standing straight, a candle between them."""
    k = Kit()
    stone, earth, wax, lit, moss = k.mat("rock", CHURCH), k.mat("rock", R("#1c1810", "#342c1c", "#50442c")), k.mat("bone", CREAM), k.mat("glow", SLIME[1:]), k.mat("rock", GREEN[:4])
    for x, y, h, l in ((-0.22, -0.1, 0.85, -0.12), (0.26, 0.0, 0.62, 0.14)):
        for s in (1, -1):
            pts = [(x - 0.17, 0), (x + 0.17, 0), (x + 0.17 + l, h * 0.75), (x + 0.1 + l, h), (x - 0.1 + l, h), (x - 0.17 + l, h * 0.75)]
            u, v = stone[0], stone[1]
            k.face([(p[0], y + s * 0.06, p[1]) for p in pts], [(u + 1 + (p[0] - x + 0.35) * 40, v + 31 - p[1] / h * 29) for p in pts], (x, y, h / 2))
        for a, b in zip(pts, pts[1:]):
            k.quad((a[0], y - 0.06, a[1]), (a[0], y + 0.06, a[1]), (b[0], y + 0.06, b[1]), (b[0], y - 0.06, b[1]), moss, (x + l / 2, y, h * 0.4))
    k.turned(0, 0.22, [(0.46, 0), (0.3, 0.1), (0, 0.15)], earth, 9, squash=0.6)
    k.turned(0.04, 0.3, [(0.05, 0.08), (0.05, 0.26)], wax, 6)
    k.turned(0.04, 0.3, [(0.04, 0.27), (0.055, 0.33), (0, 0.46)], lit, 5, "Glow")
    return k, k.img


def gibbet_lamp():
    """An iron post with a lamp of sick light hung from it."""
    k = Kit()
    iron, lit, stone = k.mat("iron", SLATE), k.mat("glow", SLIME[1:]), k.mat("rock", CHURCH)
    k.turned(0, 0, [(0.22, 0), (0.16, 0.12), (0.06, 0.2), (0.05, 1.8)], [stone, stone, iron], 7)
    k.arc((0, 0, 1.75), (0.1, 0.1, 2.25), (0.4, 0.15, 1.85), [0.05, 0.04, 0.03], iron, 5, 6)
    k.turned(0.4, 0.15, [(0.04, 1.8), (0.16, 1.7)], iron, 6)
    k.turned(0.4, 0.15, [(0.1, 1.36), (0.13, 1.5), (0.12, 1.7)], lit, 6, "Glow")
    k.turned(0.4, 0.15, [(0.0, 1.28), (0.15, 1.36), (0.1, 1.4)], iron, 6)
    for q in range(4):
        a = q * math.pi / 2 + 0.4
        k.beam((0.4 + math.cos(a) * 0.14, 0.15 + math.sin(a) * 0.14, 1.36), (0.4 + math.cos(a) * 0.14, 0.15 + math.sin(a) * 0.14, 1.72), 0.025, iron)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Haunted Hollow


def pumpkin(k, x, y, r, skin, stem, lit=None, h=0.82, z=0.0, turn=0.0):
    """A ribbed pumpkin on a lathe, with a face to the south when `lit` is given."""
    n = 14
    rings = [(0.35, 0.02), (0.8, 0.16), (1.0, 0.48), (0.92, 0.78), (0.6, 0.96), (0.14, 0.9)]
    pts = []
    for rr, t in rings:
        ring = []
        for q in range(n):
            a = turn + 2 * math.pi * q / n
            w = r * rr * (1.0 if q % 2 == 0 else 0.88)
            ring.append((x + math.cos(a) * w, y + math.sin(a) * w, z + t * r * h * 1.9))
        pts.append(ring)
    u0, v0, u1, v1 = skin
    for b in range(len(pts) - 1):
        for q in range(n):
            j = (q + 1) % n
            ua, ub = u0 + 0.5 + 31 * q / n, u0 + 0.5 + 31 * (q + 1) / n
            va, vb = v1 - 0.5 - 31 * b / 5, v1 - 0.5 - 31 * (b + 1) / 5
            k.face([pts[b + 1][q], pts[b + 1][j], pts[b][j], pts[b][q]], [(ua, vb), (ub, vb), (ub, va), (ua, va)], (x, y, z + r * h * 0.9))
    top = z + r * h * 1.7
    k.arc((x, y, top), (x, y, top + r * 0.6), (x + r * 0.35, y + r * 0.1, top + r * 0.55), [r * 0.16, r * 0.1, r * 0.08], stem, 5, 4)
    if lit:
        def at(px, pz):
            a = math.pi / 2 - px * 0.95
            w = r * (1.03 - 0.16 * (pz - 0.5) ** 2 * 4)
            return (x + math.cos(a) * w, y + math.sin(a) * w, z + pz * r * h * 1.9)
        cu, cv = lit[0] + 16, lit[1] + 16
        for shape in ([(-0.85, 0.82), (-0.25, 0.58), (-0.75, 0.52)], [(0.85, 0.82), (0.25, 0.58), (0.75, 0.52)], [(0, 0.56), (0.1, 0.45), (-0.1, 0.45)],
                      [(-0.95, 0.46), (-0.55, 0.36), (-0.5, 0.14), (-0.75, 0.26)], [(-0.55, 0.36), (-0.2, 0.32), (-0.15, 0.08), (-0.5, 0.14)], [(-0.2, 0.32), (0.2, 0.32), (0.15, 0.08), (-0.15, 0.08)],
                      [(0.2, 0.32), (0.55, 0.36), (0.5, 0.14), (0.15, 0.08)], [(0.55, 0.36), (0.95, 0.46), (0.75, 0.26), (0.5, 0.14)]):
            k.face([at(*p) for p in shape], [(cu + p[0] * 9, cv - (p[1] - 0.4) * 18) for p in shape], (x, y, z + r * h * 0.9), "Glow")


def crooked_house():
    """A house leaning in on itself, every window lit, nobody living in it."""
    k = Kit()
    wall, roof, lit, trim, stone = k.mat("wood", R("#1c1424", "#342840", "#50405c", "#70607c")), k.mat("scales", R("#180c1c", "#341a38", "#542c50", "#784070")), k.mat("glow", CANDLE), k.mat("wood", DEAD), k.mat("stone", GREY[:4])
    skin, stem = k.mat("stripes", PUMP[1:], other=PUMP[:4]), k.mat("wood", GREEN[:4])
    k.box(-1.15, -0.95, 0, 1.15, 0.3, 0.18, stone)

    def storey(x0, x1, y0, y1, z0, z1, lean, grow):
        a = [(x0, y1), (x1, y1), (x1, y0), (x0, y0)]
        b = [(x0 - grow + lean, y1 + grow), (x1 + grow + lean, y1 + grow), (x1 + grow + lean, y0 - grow), (x0 - grow + lean, y0 - grow)]
        for q in range(4):
            j = (q + 1) % 4
            k.quad((*b[q], z1), (*b[j], z1), (*a[j], z0), (*a[q], z0), wall, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))
        return b

    storey(-0.95, 0.95, -0.85, 0.15, 0.18, 1.3, 0.1, 0.06)
    k.box(-0.95, -0.95, 1.28, 1.15, 0.3, 1.38, trim)
    storey(-0.6, 0.85, -0.75, 0.12, 1.38, 2.2, -0.12, 0.08)

    def gable(x0, x1, y0, y1, z, h, lean):
        mx = (x0 + x1) / 2 + lean
        mid = (mx, (y0 + y1) / 2, z)
        for s, x in ((-1, x0), (1, x1)):
            k.quad((mx, y1, z + h), (mx, y0, z + h), (x, y0, z), (x, y1, z), roof, mid)
        for y in (y0, y1):
            u, v = wall[0], wall[1]
            k.face([(x0 + 0.1, y, z), (mx, y, z + h), (x1 - 0.1, y, z)], [(u + 1, v + 31), (u + 16, v + 1), (u + 31, v + 31)], (mid[0], (y0 + y1) / 2, z + 0.2))

    gable(-0.95, 1.0, -0.95, 0.35, 2.15, 1.15, -0.3)
    k.box(0.45, -0.5, 2.5, 0.72, -0.22, 3.25, stone)
    for x, y, z, w, h in ((-0.6, 0.2, 0.55, 0.34, 0.42), (0.42, 0.2, 0.5, 0.36, 0.46), (-0.4, 0.22, 1.6, 0.28, 0.38), (0.3, 0.22, 1.6, 0.28, 0.38), (-0.3, 0.36, 2.45, 0.22, 0.28)):
        k.box(x - 0.04, y - 0.03, z - 0.04, x + w + 0.04, y + 0.02, z + h + 0.04, trim)
        k.box(x, y, z, x + w, y + 0.05, z + h, lit, mat="Glow")
        k.box(x + w / 2 - 0.02, y + 0.04, z, x + w / 2 + 0.02, y + 0.07, z + h, trim)
        k.box(x, y + 0.04, z + h / 2 - 0.02, x + w, y + 0.07, z + h / 2 + 0.02, trim)
    k.box(-0.16, 0.16, 0.18, 0.3, 0.26, 0.95, trim)
    k.box(0.18, 0.25, 0.5, 0.23, 0.29, 0.56, lit, mat="Glow")
    k.box(-0.3, 0.15, 0, 0.42, 0.46, 0.12, stone)
    pumpkin(k, -0.6, 0.42, 0.2, skin, stem, lit, z=0.0)
    pumpkin(k, 0.7, 0.45, 0.25, skin, stem, lit, z=0.0)
    return k, k.img


def pumpkin_pile():
    """Pumpkins heaped up, the ones in front grinning."""
    k = Kit()
    skin, pale, stem, lit = k.mat("stripes", PUMP[1:], other=PUMP[:4]), k.mat("stripes", STRAW, other=PUMP[1:4]), k.mat("wood", GREEN[:4]), k.mat("glow", CANDLE)
    pumpkin(k, -0.36, 0.18, 0.34, skin, stem, lit)
    pumpkin(k, 0.4, 0.22, 0.3, pale, stem, lit, turn=0.2)
    pumpkin(k, 0.02, -0.38, 0.36, skin, stem, None, turn=0.1)
    pumpkin(k, -0.5, -0.45, 0.24, pale, stem)
    pumpkin(k, 0.55, -0.4, 0.26, skin, stem)
    pumpkin(k, 0.03, -0.02, 0.32, skin, stem, lit, z=0.5)
    return k, k.img


def jack_lantern():
    """One great pumpkin with a candle in it, its vine still on."""
    k = Kit()
    skin, stem, lit = k.mat("stripes", PUMP[1:], other=PUMP[:4]), k.mat("wood", GREEN[1:]), k.mat("glow", CANDLE)
    pumpkin(k, 0, 0, 0.46, skin, stem, lit)
    k.arc((0.1, 0, 0.78), (0.8, -0.3, 0.8), (0.62, 0.35, 0.04), [0.05, 0.04, 0.02], stem, 5, 6)
    for x, y, z in ((0.55, -0.1, 0.5), (0.62, 0.3, 0.1)):
        k.slab([(x - 0.14, y), (x, y - 0.14), (x + 0.14, y), (x, y + 0.14)], z, z + 0.03, stem)
    return k, k.img


def haunted_tree():
    """A dead tree with a mouth, and lanterns hung where its leaves were."""
    k = Kit()
    bark, lit = k.mat("wood", DEAD), k.mat("glow", CANDLE)
    k.turned(0, 0, [(0.42, 0), (0.25, 0.3), (0.2, 0.9, 0.05, 0), (0.17, 1.35, -0.04, 0)], bark, 8)
    for q in range(5):
        a = q * 1.26 + 0.5
        k.arc((math.cos(a) * 0.2, math.sin(a) * 0.2, 0.2), (math.cos(a) * 0.45, math.sin(a) * 0.45, 0.2), (math.cos(a) * 0.62, math.sin(a) * 0.62, 0), [0.11, 0.08, 0.02], bark, 5, 4)
    tips = []
    for dx, dy, dz, mx, mz in ((-0.95, 0.1, 2.1, -0.75, 1.35), (0.95, 0.0, 2.2, 0.8, 1.5), (-0.4, -0.3, 2.75, -0.5, 1.9), (0.4, 0.2, 2.6, 0.2, 2.1), (-0.8, -0.2, 1.65, -0.6, 1.1)):
        k.arc((-0.04, 0, 1.25), (mx, dy, mz), (dx, dy, dz), [0.13, 0.08, 0.02], bark, 5, 6)
        k.arc((dx * 0.7, dy * 0.8, 0.45 * 1.25 + dz * 0.55), (dx * 0.6, dy, dz + 0.1), (dx * 0.5 + 0.12, dy, dz + 0.3), [0.06, 0.04, 0.01], bark, 4, 4)
        tips.append((dx, dy, dz))
    for s in (-1, 1):
        k.face([(s * 0.05, 0.25, 0.92), (s * 0.17, 0.2, 1.06), (s * 0.18, 0.2, 0.9)], [(lit[0] + 16, lit[1] + 16)] * 3, (0, -1, 1), "Glow")
    k.face([(-0.17, 0.25, 0.72), (0, 0.29, 0.64), (0.19, 0.25, 0.74), (0.1, 0.29, 0.48), (-0.08, 0.29, 0.46)], [(lit[0] + 12, lit[1] + 12), (lit[0] + 16, lit[1] + 14), (lit[0] + 20, lit[1] + 12), (lit[0] + 18, lit[1] + 20), (lit[0] + 14, lit[1] + 20)], (0, -1, 0.6), "Glow")
    for x, y, z in (tips[0], tips[1], tips[4]):
        k.beam((x, y, z), (x, y, z - 0.25), 0.02, bark)
        k.turned(x, y, [(0.05, z - 0.5), (0.1, z - 0.4), (0.07, z - 0.27), (0, z - 0.24)], lit, 6, "Glow")
    return k, k.img


def corn_shock():
    """A shock of corn tied with straw, crows' leavings round its feet."""
    k = Kit()
    stalk, cob, tie = k.mat("stripes", CORN, other=STRAW), k.mat("coins", STRAW), k.mat("cloth", R("#7c1c1c", "#b03024", "#e05c38"))
    for q in range(9):
        a = q * 2 * math.pi / 9
        c, s = math.cos(a), math.sin(a)
        h = 1.5 + 0.25 * h2(q, 3, 1)
        k.tube([(c * 0.42, s * 0.42, 0), (c * 0.14, s * 0.14, 0.8), (c * 0.36, s * 0.36, h)], [0.07, 0.07, 0.02], stalk, 5)
        k.arc((c * 0.18, s * 0.18, 1.0), (c * 0.5, s * 0.5, 1.5), (c * 0.7, s * 0.7, 0.95), [0.05, 0.04, 0.01], stalk, 4, 4)
        if q % 2 == 0:
            k.turned(c * 0.36, s * 0.36, [(0.04, 0.45), (0.08, 0.58), (0.06, 0.78), (0, 0.86)], cob, 6)
    k.turned(0, 0, [(0.24, 0.72), (0.23, 0.9)], tie, 9)
    return k, k.img


# ------------------------------------------------------------------------------------------------ the Primeval Jungle


def small_volcano():
    """A volcano no bigger than a house, and as cross as a big one."""
    k = Kit()
    rock, lava, fern = k.mat("rock", CRAG), k.mat("lava", FIRE), k.mat("stripes", FROND[1:], other=FROND[:3])
    k.turned(0, -0.35, [(1.5, 0), (1.15, 0.5), (0.85, 1.15), (0.55, 1.85), (0.42, 2.2)], rock, 11)
    k.lid(0, -0.35, 2.08, 0.44, lava, 11, "Glow")
    k.turned(0, -0.35, [(0.28, 2.05), (0.2, 2.35), (0, 2.6)], lava, 7, "Glow")
    for a, l, w in ((1.45, 1.0, 0.15), (0.6, 0.65, 0.11), (2.5, 0.75, 0.12), (4.6, 0.8, 0.12)):
        pts, rr = [], []
        for q in range(6):
            t = q / 5 * l
            z = 2.16 * (1 - t)
            r = 0.46 + (1.5 - 0.46) * t ** 1.15
            wob = math.sin(q * 1.7 + a) * 0.09
            pts.append((math.cos(a + wob) * r, -0.35 + math.sin(a + wob) * r, max(0.03, z)))
            rr.append(w * (0.7 + 0.4 * t))
        k.tube(pts, rr, lava, 5, "Glow")
    for x, y, h, r in ((-1.25, 0.15, 0.6, 0.22), (1.2, 0.3, 0.75, 0.24), (-0.9, 0.5, 0.35, 0.18), (1.3, -0.7, 0.9, 0.26)):
        k.crystal(x, y, h, r, rock, (x * 0.08, 0))
    for cx, cy in ((-0.5, 0.72), (0.85, 0.65)):
        for q in range(6):
            a = q * 1.05
            k.arc((cx, cy, 0.05), (cx + math.cos(a) * 0.18, cy + math.sin(a) * 0.18, 0.4), (cx + math.cos(a) * 0.4, cy + math.sin(a) * 0.35, 0.16), [0.04, 0.05, 0.01], fern, 4, 4)
    return k, k.img


def egg_nest():
    """A nest wide enough to sleep in, with eggs you shouldn't."""
    k = Kit()
    twig, shell, blue = k.mat("wood", BARK), k.mat("scales", R("#7c8050", "#b0b478", "#dcdca8", "#f8f8dc")), k.mat("scales", R("#2c5c60", "#4c9490", "#8cc8b8", "#d0f4e0"))
    k.turned(0, 0, [(0.72, 0), (0.85, 0.18), (0.78, 0.36), (0.55, 0.26), (0.5, 0.14)], twig, 13)
    k.lid(0, 0, 0.15, 0.55, twig, 13)
    for q in range(14):
        a, b = q * 0.449, q * 0.449 + 0.7 * (1 if q % 2 else -1)
        k.beam((math.cos(a) * 0.84, math.sin(a) * 0.84, 0.1 + 0.2 * (q % 3) / 2), (math.cos(b) * 0.8, math.sin(b) * 0.8, 0.38 - 0.15 * (q % 3) / 2), 0.07, twig)
    for x, y, s, m, tilt in ((-0.22, 0.12, 0.23, shell, -0.06), (0.24, 0.1, 0.2, blue, 0.05), (0.02, -0.24, 0.26, shell, 0.03)):
        k.turned(x, y, [(s * 0.5, 0.14), (s, 0.14 + s * 0.8, tilt * 0.4, 0), (s * 0.82, 0.14 + s * 1.7, tilt * 0.8, 0), (s * 0.4, 0.14 + s * 2.4, tilt, 0), (0, 0.14 + s * 2.65, tilt, 0)], m, 9)
    return k, k.img


def tree_fern():
    """A tree fern, older than trees."""
    k = Kit()
    bark, leaf, young = k.mat("scales", BARK), k.mat("stripes", FROND[1:], other=FROND[:4]), k.mat("glow", FROND[2:])
    k.tube([(0, 0, 0), (0.06, 0, 0.6), (0.02, 0, 1.2), (-0.03, 0, 1.75)], [0.24, 0.16, 0.14, 0.16], bark, 8)
    for q in range(10):
        a = q * 2 * math.pi / 10 + 0.15
        c, s = math.cos(a), math.sin(a)
        l, up = (1.15, 2.25) if q % 2 else (0.95, 2.6)
        mid = (-0.03 + c * 0.5, s * 0.5, up)
        tip = (-0.03 + c * l, s * l, 1.45 + 0.15 * (q % 3))
        prev = None
        for t in range(7):
            f = t / 6
            p = tuple((1 - f) ** 2 * v0 + 2 * f * (1 - f) * v1 + f * f * v2 for v0, v1, v2 in zip((-0.03, 0, 1.75), mid, tip))
            w = 0.25 * math.sin(math.pi * min(1, f * 0.85 + 0.12))
            now = ((p[0] - s * w, p[1] + c * w, p[2] - 0.1), p, (p[0] + s * w, p[1] - c * w, p[2] - 0.1))
            if prev:
                for e, g in ((0, 1), (1, 2)):
                    for side in (-1, 1):      # seen from above and from below
                        k.quad(now[e], now[g], prev[g], prev[e], leaf, (p[0], p[1], p[2] + 1.5 * side))
            prev = now
    for a in (0.5, 2.2, 4.0):
        k.arc((-0.03, 0, 1.75), (math.cos(a) * 0.1, math.sin(a) * 0.1, 2.5), (math.cos(a) * 0.3, math.sin(a) * 0.3, 2.25), [0.05, 0.04, 0.05], young, 5, 5)
    return k, k.img


def horned_skull():
    """A three-horned skull, half sunk in the loam."""
    k = Kit()
    bone, dark, fern = k.mat("bone", BONE), k.mat("rock", BASALT[:3]), k.mat("stripes", FROND[1:], other=FROND[:3])
    k.turned(0, -0.28, [(0.55, 0), (0.68, 0.45), (0.55, 0.95), (0.2, 1.15)], bone, 11, squash=0.3)
    for q in range(7):
        a = math.pi * (0.05 + 0.9 * q / 6)
        x, z = math.cos(a) * 0.62, 0.35 + math.sin(a) * 0.75
        k.crystal(x, -0.3, 0.2, 0.08, bone, (math.cos(a) * 0.12, 0), z=z)
    k.turned(0, 0.02, [(0.34, 0), (0.38, 0.3), (0.28, 0.58), (0, 0.72)], bone, 9)
    k.turned(0, 0.38, [(0.2, 0), (0.18, 0.24), (0, 0.38)], bone, 7)
    for s in (-1, 1):
        k.turned(s * 0.21, 0.28, [(0.0, 0.3), (0.11, 0.4), (0.0, 0.52)], dark, 7)
        k.arc((s * 0.2, 0.1, 0.6), (s * 0.4, 0.3, 1.1), (s * 0.38, 0.75, 1.3), [0.1, 0.07, 0.01], bone, 6, 6)
    k.arc((0, 0.42, 0.34), (0, 0.6, 0.5), (0, 0.68, 0.72), [0.07, 0.05, 0.01], bone, 5, 4)
    for cx, cy in ((-0.55, 0.2), (0.58, 0.15)):
        for q in range(5):
            a = q * 1.26
            k.arc((cx, cy, 0.02), (cx + math.cos(a) * 0.12, cy + math.sin(a) * 0.12, 0.3), (cx + math.cos(a) * 0.28, cy + math.sin(a) * 0.25, 0.1), [0.03, 0.04, 0.01], fern, 4, 4)
    return k, k.img


def amber_stone():
    """A lump of amber on a rock, with something in it that had a bad day long ago."""
    k = Kit()
    rock, amber, bug, moss = k.mat("rock", CRAG), k.mat("gem", RESIN[1:]), k.mat("rock", R("#1c0c04", "#3c1c08", "#5c3010")), k.mat("rock", FROND[:4])
    k.turned(0, 0, [(0.5, 0), (0.42, 0.25), (0.25, 0.36)], rock, 8)
    k.turned(0, 0, [(0.26, 0.28), (0.4, 0.6, 0.02, 0), (0.34, 0.95, 0.03, 0), (0.14, 1.22, 0.02, 0), (0, 1.28, 0.02, 0)], amber, 8, "Glow")
    k.turned(0.02, 0.36, [(0, 0.6), (0.07, 0.7), (0.05, 0.84), (0, 0.9)], bug, 6, squash=0.5)
    for s in (-1, 1):
        for z in (0.66, 0.75, 0.83):
            k.beam((0.02 + s * 0.05, 0.38, z), (0.02 + s * 0.17, 0.37, z + 0.06), 0.025, bug)
    for x, y, r in ((-0.4, 0.2, 0.15), (0.35, 0.28, 0.18)):
        k.turned(x, y, [(r, 0), (r * 0.7, r * 0.7), (0, r * 0.9)], moss, 6)
    return k, k.img


MODELS = {
    "R2 Church Front": (church_front, (-1, 0, 1, 0), 0.3, fx("0xC8E848", "0x546C14", 8, 5, 0.6, 2.0, 1.0, 0.2, 0.9)),
    "R2 Plague Cauldron": (plague_cauldron, ONE, 0.3, fx("0xC8E848", "0x546C14", 10, 5, 1.0, 1.6, 1.2, 0.1, 0.4)),
    "R2 Mourning Angel": (mourning_angel, ONE, 0.3, None),
    "R2 Leaning Graves": (leaning_grave, ONE, 0.3, None),
    "R2 Plague Lamp": (gibbet_lamp, ONE, 0.25, fx("0xC8E848", "0x8CAC24", 3, 3, 0.4, 1.6, 1.5, 0.1, 0.35)),
    "R2 Crooked House": (crooked_house, (-1, -1, 1, 0), 0.35, fx("0x9C78D0", "0x3C2864", 7, 6, 1.0, 2.2, 3.2, 0.2, 0.6)),
    "R2 Pumpkin Pile": (pumpkin_pile, ONE, 0.3, fx("0xFFC850", "0xF07010", 5, 4, 0.7, 1.5, 0.9, 0.1, 0.5)),
    "R2 Jack Lantern": (jack_lantern, ONE, 0.3, fx("0xFFC850", "0xF07010", 3, 3, 0.6, 1.2, 0.7, 0.05, 0.3)),
    "R2 Haunted Tree": (haunted_tree, ONE, 0.3, None),
    "R2 Corn Shock": (corn_shock, ONE, 0.3, None),
    "R2 Small Volcano": (small_volcano, (-1, -1, 1, 0), 0.35, fx("0xFFA826", "0x5A5460", 18, 6, 1.5, 1.8, 2.4, 0.05, 0.4)),
    "R2 Egg Nest": (egg_nest, ONE, 0.3, None),
    "R2 Tree Fern": (tree_fern, ONE, 0.35, None),
    "R2 Horned Skull": (horned_skull, ONE, 0.3, None),
    "R2 Amber Stone": (amber_stone, ONE, 0.3, fx("0xFFD460", "0xF0A020", 2, 3, 0.3, 1.8, 0.9, 0.2, 0.5)),
}

# ------------------------------------------------------------------------------------------------ the floors


def f_church(x, y, r, a, f, g):
    """A rose window fallen flat, its glass still lit, the Doctor's mask in the middle of it."""
    if r < 2.3:
        eye = math.hypot(x + 0.55, y + 0.35) < 0.36 or math.hypot(x - 0.65, y + 0.35) < 0.36
        hat = -1.75 < y < -0.95 and abs(x) < (1.9 if y > -1.2 else 1.0)
        beak = -0.1 < y < 1.75 and abs(x + 0.28 * y) < 0.62 * (1.85 - y) / 1.85
        if eye:
            return (C("#c8f048") if f == 0 or g > 0.3 else C("#74b420")), 1
        if hat:
            return (C("#841c34") if -1.35 < y < -1.1 and abs(x) < 1 else C("#18141f")), 1
        if beak or r < 1.25:
            return (C("#e8dcc0") if g > 0.2 else C("#beb090")), 1
        return C("#2c3424"), 0.95
    if abs(r - 2.4) < 0.14 or abs(r - 5.1) < 0.12 or abs(r - 7.3) < 0.16:
        return C("#14160e"), 1
    if r < 5.1:                                          # petals
        t = (a + math.pi) % (math.pi / 4) - math.pi / 8
        e = abs(t) / (math.pi / 8)
        edge = e - (1 - ((r - 2.5) / 2.6) ** 4) * 0.86
        if abs(edge) < 0.09:
            return C("#14160e"), 1
        k = int((a + math.pi) / (math.pi / 4)) % 8
        c = ("#8ac428", "#3c9c88") if edge < 0 and k % 2 else ("#d4b040", "#8ac428") if edge < 0 else ("#54203c", "#38102c")
        return C(c[0] if g > 0.35 - 0.2 * f else c[1]), 0.92
    if r < 7.3:
        n = 24
        t = ((a + math.pi) / (2 * math.pi) * n) % 1
        if t < 0.1:
            return C("#14160e"), 1
        d = math.hypot((t - 0.55) * 2 * math.pi * r / n, r - 6.2)
        if d < 0.45:
            return (C("#b8f048") if (int((a + math.pi) / (2 * math.pi) * n) + f) % 2 else C("#d04058")), 0.95
        return (C("#3c4c34") if g > 0.3 else C("#2c3828")), 0.9
    return rim(r, g, C("#14160e"), 7.8)


def f_hollow(x, y, r, a, f, g):
    """A great grinning face carved into the ground, lit from under it, leaves blown round its rim."""
    lit = (C("#fff8a0") if g > 0.72 - 0.3 * f else C("#ffd030") if g > 0.3 else C("#ffa018"))
    eye = any(0 <= (u := (s * x - 0.9)) < 2.6 and -2.9 + u * -0.15 < y < -0.8 - 0.1 * u and y > -0.9 - u * 0.8 for s in (-1, 1))
    nose = -0.3 < y < 0.7 and abs(x) < (y + 0.35) * 0.6
    ax = abs(x)
    top, low = 1.3 - 0.075 * ax * ax, 3.9 - 0.19 * ax * ax
    tooth = (1.0 < x % 2.4 < 2.0 and y < top + 0.75) or (0.0 < (x + 0.2) % 2.4 < 0.9 and y > low - 0.7)
    mouth = ax < 4.5 and top < y < low and not tooth
    if eye or nose or mouth:
        return lit, 1
    if r < 5.9:
        rib = abs(math.sin((x / max(0.4, math.sqrt(max(0.01, 1 - (y / 6.2) ** 2)))) * 1.05))
        c = "#4c1404" if rib < 0.12 else "#b84c0c" if rib > 0.8 else "#983808" if g > 0.3 else "#7c2c06"
        return C(c), 0.94
    if r < 6.25:
        return C("#240a04"), 1
    if abs(x) < 0.55 and -7.4 < y < -5.8:
        return C("#48782c"), 1
    for k in range(22):
        ca = k * 2 * math.pi / 22 + 0.1 * math.sin(k * 7)
        cr = 6.95 + 0.35 * math.sin(k * 3.7)
        dx, dy = x - math.cos(ca) * cr, y - math.sin(ca) * cr
        t = k * 1.9
        u, v = dx * math.cos(t) + dy * math.sin(t), -dx * math.sin(t) + dy * math.cos(t)
        if abs(u) < 0.62 and abs(v) < 0.36 * (1 - (u / 0.62) ** 2):
            return C(("#d83820", "#f09020", "#d8c030", "#8c2c14")[k % 4] if abs(v) > 0.06 else "#4c1404"), 1
    return (C("#241410"), 0.5) if r < 7.2 else None


def f_primal(x, y, r, a, f, g):
    """A footprint you could park a cart in, ringed with fossils and the hunters who followed it."""
    toes = False
    for t, l in ((-0.62, 4.3), (0.0, 5.0), (0.62, 4.3)):
        dx, dy = math.sin(t), -math.cos(t)
        u, v = x * dx + (y - 1.3) * dy, -x * dy + (y - 1.3) * dx
        if 0 < u < l and abs(v) < 0.95 * (1 - (u / l) ** 3) * (0.75 + 0.3 * math.sin(u / l * 3)):
            toes = True
        if l - 0.2 < u < l + 0.8 and abs(v) < 0.34 * (l + 0.8 - u):
            return C("#e4d8b4"), 1
    if toes or math.hypot(x, (y - 2.1) * 1.05) < 1.75:
        return (C("#1c120c") if g > 0.3 else C("#2c1c12")), 1
    if r < 5.6:
        crack = abs(math.sin(x * 1.1 + 1.6 * math.sin(y * 0.8)) + math.sin(y * 1.3 + x * 0.4)) < 0.05
        return (C("#3c2c1c") if crack else C("#8c7450") if g > 0.75 else C("#78603f")), 0.9
    if abs(r - 5.7) < 0.12 or abs(r - 7.5) < 0.14:
        return C("#3c2818"), 1
    if r < 7.4:
        n = 10
        i = int((a + math.pi) / (2 * math.pi) * n)
        ca = (i + 0.5) * 2 * math.pi / n - math.pi
        dx, dy = x - math.cos(ca) * 6.6, y - math.sin(ca) * 6.6
        u, v = -dx * math.sin(ca) + dy * math.cos(ca), -(dx * math.cos(ca) + dy * math.sin(ca))
        v = -v                                           # its head outward
        if i % 2:                                        # an ammonite
            d, t = math.hypot(u, v), math.atan2(v, u)
            if d < 0.78:
                s = (d * 1.6 - t / (2 * math.pi) * 0.5) % 0.5
                return (C("#f0e4c0") if s > 0.16 else C("#6c5434")), 1
        else:                                            # a hunter with a spear, in ochre
            if math.hypot(u, v - 0.5) < 0.2 or abs(u) < 0.11 and -0.15 < v < 0.4 or abs(abs(u) - (0.1 - v) * 0.55) < 0.1 and -0.7 < v < -0.05 or abs(v - 0.2 - u * 0.2) < 0.08 and abs(u) < 0.5 or abs(u - 0.5) < 0.06 and -0.5 < v < 0.8:
                return C("#b83c18"), 1
        return (C("#c8ac78") if g > 0.2 else C("#b09460")), 0.92
    return rim(r, g, C("#3c2818"), 7.95)


FLOORS = {"R2 Church Lair": (f_church, 2), "R2 Pumpkin Lair": (f_hollow, 2), "R2 Footprint Lair": (f_primal, 1)}
