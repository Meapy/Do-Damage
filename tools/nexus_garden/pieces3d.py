"""The Nexus's lanterns, garden pieces and one-offs in 3D, for scenery3d.py: built like its trees,
each after its sprite, and carrying the sprite's own picture where that's the point of it (the
Guild Register's board, a banner's cloth, the Armoire's doors). `snow` is a piece's Christmas self.

The view looks down as steeply as it looks across: a roof's eave hides as much of the wall under it
as it stands out, so roofs here overhang little to the south and stand a little high."""
import math

from . import extras, islands, sprites
from .models import cross, norm
from .px import dither, hash2, hexc as C, mix
from .scenery3d import SNOW, _drift, _rock
from .solid import Solid
from .sprites import BAMBOO, CERAMIC, GLOW, LACQUER, PAPER, STONE, STRAW, WATER, WOOD

IRON = [C("#141218"), C("#24222a"), C("#3a3842"), C("#565464"), C("#7a7888")]
STEEL = [C("#5a5868"), C("#9a98a8"), C("#d8d6e4"), C("#f4f2fa")]
BRASS = [C("#5a3e14"), C("#8a6420"), C("#c09030"), C("#f0c860"), C("#fff0b0")]
BRONZE = [C("#1e3a34"), C("#2a5048"), C("#3a6a5e"), C("#5a8a78"), C("#86b0a0")]
ROSE = [C("#2e1018"), C("#4a1a26"), C("#682634"), C("#863444"), C("#a44a5a")]
RED = C("#a8242a")


# --- helpers -----------------------------------------------------------------------------------------

def timber(m, w=16, h=12, t=0.6, ramp=WOOD, seed=1):
    return m.pic(w, h, lambda x, y, w, h: dither(ramp, t + 0.3 * (hash2(x // 5, y, seed) - 0.5) - 0.15 * (y % 4 == 3), x, y))


def crop(m, img, box):
    """Part of a sprite as a picture."""
    return m.pic(box[2] - box[0], box[3] - box[1], lambda x, y, w, h: (lambda c: c[:3] if c[3] else None)(img.getpixel((box[0] + x, box[1] + y))))


def repaint(m, rect, fn):
    """The model's texture again with one picture painted over: another frame of it."""
    out = m.img.copy()
    u0, v0, u1, v1 = rect
    for y in range(v1 - v0):
        for x in range(u1 - u0):
            c = fn(x, y, u1 - u0, v1 - v0)
            out.putpixel((u0 + x, v0 + y), tuple(c[:3]) + (255,) if c else (0, 0, 0, 0))
    return out


def disc(m, at, out, r, pic, n=8, mat=None):
    """A flat round face at `at` facing `out`, the picture laid across it."""
    out = norm(out)
    side = norm(cross((0, 0, 1), out)) if abs(out[2]) < 0.99 else (1, 0, 0)
    up = norm(cross(out, side))
    u0, v0, u1, v1 = pic
    cu, cv, ru, rv = (u0 + u1) / 2, (v0 + v1) / 2, (u1 - u0) / 2 - 0.5, (v1 - v0) / 2 - 0.5
    ring = [(math.cos((k + 0.5) / n * math.tau), math.sin((k + 0.5) / n * math.tau)) for k in range(n)]
    m.face([tuple(at[i] + (side[i] * a + up[i] * b) * r for i in range(3)) for a, b in ring],
           [(cu + a * ru, cv - b * rv) for a, b in ring], tuple(at[i] - out[i] for i in range(3)), mat)


def hip(m, ex, ey, ridge, z0, z1, pic, edge, lift=0.06, thick=0.07):
    """A hipped roof reaching (ex, ey) from the middle, its ridge `ridge` either way along x (0 a
    point), its corners swept up by `lift`; `edge` the eaves' picture."""
    a, b, c, d = (-ex, ey, z0 + lift), (ex, ey, z0 + lift), (ex, -ey, z0 + lift), (-ex, -ey, z0 + lift)
    l, r = (-ridge, 0, z1), (ridge, 0, z1)
    under = (0, 0, z0 - 1)
    if ridge:
        m.quad(l, r, b, a, pic, under)
        m.quad(r, l, d, c, pic, under)
    else:
        m.spread([l, b, a], pic, under)
        m.spread([l, d, c], pic, under)
    m.spread([r, c, b], pic, under)
    m.spread([l, a, d], pic, under)
    low = lambda p: (p[0], p[1], p[2] - thick)
    for p, q in ((a, b), (b, c), (c, d), (d, a)):
        m.quad(p, q, low(q), low(p), edge, (0, 0, z0))


# --- lanterns and garden pieces ------------------------------------------------------------------------

def paper_lantern(left=False, snow=False):
    """A red paper lantern hung from a post's arm, to its right or with `left` to its left."""
    m = Solid(5, snow)
    s = -1 if left else 1
    wood, stone = timber(m), _rock(m, 0.55, 12, 6)
    top = _drift(m, 12, 6) if snow else None

    def paper(lit):
        def px(x, y, w, h):
            t = 0.62 - 0.2 * abs(y / h - 0.45) - (0.18 if y % 2 else 0) + (0.2 if lit else -0.08)
            if lit and 2 < y < 7:
                t += 0.14
            return dither(PAPER, t + 0.1 * (x % 4 == 0), x, y)
        return px
    lamp = m.pic(24, 10, paper(True))
    black = m.pic(4, 4, lambda *_: C("#1e1414"))
    m.box(-0.52 * s - 0.2, -0.2, 0, -0.52 * s + 0.2, 0.2, 0.16, stone, top=top or stone)
    m.beam((-0.52 * s, 0, 0.1), (-0.52 * s, 0, 1.6), 0.15, wood)
    m.beam((-0.68 * s, 0, 1.52), (0.5 * s, 0, 1.52), 0.12, wood)
    if snow:
        m.box(min(-0.7 * s, 0.5 * s), -0.08, 1.57, max(-0.7 * s, 0.5 * s), 0.08, 1.64, top)
    x = 0.2 * s
    m.turned(x, 0, [(0.17, 0.3), (0.34, 0.45), (0.4, 0.72), (0.34, 1.02), (0.17, 1.18)], [(lamp[0], lamp[1] + v, lamp[2], lamp[1] + v + 3) for v in (7, 4, 2, 0)], 8, "Glow")
    m.turned(x, 0, [(0.17, 1.18), (0.15, 1.28), (0, 1.46)], black, 6)
    return m, m.img, repaint(m, lamp, paper(False))


def basin(snow=False):
    """A tsukubai: a stone bowl of water fed by a bamboo spout, a ladle across it, its water moving
    (three frames)."""
    m = Solid(8, snow)
    low, side = _rock(m, 0.42, 24, 6), _rock(m, 0.66, 24, 8, 2)
    rim = _drift(m, 14, 14) if snow else _rock(m, 0.8, 14, 14, 3)
    cane = m.pic(12, 12, lambda x, y, w, h: BAMBOO[1] if y % 6 == 0 else dither(BAMBOO, 0.8 - 0.4 * (x % 4 > 1), x, y))
    wood = timber(m, 12, 4)

    def water(f):
        def px(x, y, w, h):
            # glints that slide across it, and a ring where the spout falls
            glint = (x, y) in ((3 + f, 3), (4 + f, 3), (6 - f, 8), (7 - f, 8), (2 + 2 * f, 6)) or (x, y) == (7 + f % 2, 5 - f % 2)
            return WATER[4 if hash2(x, y, f) > 0.3 else 3] if glint else dither(WATER, 0.42 + 0.14 * math.sin(x * 0.9 + y * 0.5 + f * 2.1), x, y)
        return px
    pool = m.pic(12, 12, water(0))
    m.turned(0, 0, [(0.5, 0), (0.68, 0.2), (0.66, 0.46)], [low, side], 9)
    m.lid(0, 0, 0.46, 0.66, rim, 9)
    disc(m, (0, 0, 0.461), (0, 0, 1), 0.47, pool, 9, "Decal")
    m.limb([(0.62, -0.42, 0), (0.62, -0.42, 1.0)], [0.09, 0.08], cane, 5)
    m.limb([(0.66, -0.46, 0.9), (0.12, -0.04, 0.78)], [0.07, 0.06], cane, 5)
    m.limb([(0.12, -0.04, 0.78), (0.1, 0, 0.47)], [0.035, 0.045], (pool[0], pool[1], pool[0] + 3, pool[1] + 6), 3, )
    m.beam((-0.72, 0.18, 0.52), (0.1, 0.34, 0.52), 0.06, wood)
    return m, m.img, repaint(m, pool, water(1)), repaint(m, pool, water(2))


def bench(snow=False):
    m = Solid(2, snow)
    top = _drift(m, 16, 6) if snow else timber(m, 16, 6, 0.78)
    side = timber(m, 16, 3, 0.5, seed=2)
    dark = timber(m, 6, 6, 0.3, seed=3)
    for x in (-0.6, 0.6):
        m.box(x - 0.09, -0.2, 0, x + 0.09, 0.2, 0.42, dark, lid=False)
    m.box(-0.8, -0.27, 0.42, 0.8, 0.27, 0.56, side, top=top)
    return m, m.img


def shrine(snow=False):
    """A hokora: a little wooden shrine on a stone foot, a light in its open front, a rope with
    paper streamers across it and a blue roof edged in vermilion."""
    m = Solid(4, snow)
    stone, wood = _rock(m, 0.6, 16, 6), timber(m, 10, 8, 0.5)

    def front(x, y, w, h):
        if y == 0:
            return STRAW[4] if x % 2 else STRAW[3]
        if x in (2, 7) and y in (1, 2):
            return C("#f4f4f6")
        if 2 <= x < w - 2 and 2 <= y < h - 1:
            return GLOW[2] if y >= h - 4 and x in (4, 5) else C("#1a1014")
        return dither(WOOD, 0.62, x, y)
    face = m.pic(10, 9, front)
    roof = m.pic(16, 9, lambda x, y, w, h: (SNOW[6 if hash2(x, y, 1) > 0.3 else 5] if snow and y < 6 + 2 * hash2(x // 2, 1, 2) else
                                            dither(CERAMIC, 0.8 - 0.4 * y / h + (0.12 if x % 3 == 0 else 0), x, y)))
    red = m.pic(16, 2, lambda x, y, w, h: LACQUER[3 if y == 0 else 2])
    m.box(-0.62, -0.42, 0, 0.62, 0.42, 0.3, stone, top=_drift(m, 12, 8) if snow else stone)
    m.box(-0.46, -0.3, 0.3, 0.46, 0.3, 1.12, wood, front=face, back=wood, lid=False)
    hip(m, 0.76, 0.44, 0.26, 1.16, 1.6, roof, red, 0.08)
    return m, m.img


def weapon_rack(snow=False):
    """Katana standing in a wooden rack, a spear at its end."""
    m = Solid(6, snow)
    wood = timber(m)
    steel = m.pic(4, 10, lambda x, y, w, h: STEEL[3 if x == 0 else 2 if x < 3 else 1])
    grip = m.pic(4, 5, lambda x, y, w, h: RED if (x + y) % 3 == 0 else C("#2a1a22"))
    gold = m.pic(4, 4, lambda x, y, w, h: BRASS[3 if y < 2 else 2])
    for x in (-0.64, 0.6):
        m.box(x - 0.08, -0.16, 0, x + 0.08, 0.16, 1.2, wood, top=_drift(m, 4, 4) if snow else wood)
    for z in (0.34, 0.86):
        m.box(-0.62, -0.05, z, 0.58, 0.05, z + 0.12, wood, top=_drift(m, 12, 3) if snow else wood)
    for x in (-0.34, 0, 0.32):
        m.box(x - 0.045, 0.1, 0.62, x + 0.045, 0.15, 1.42, steel)
        m.box(x - 0.1, 0.06, 0.56, x + 0.1, 0.2, 0.62, gold)
        m.box(x - 0.045, 0.09, 0.16, x + 0.045, 0.16, 0.56, grip)
    m.beam((0.78, 0.02, 0), (0.78, 0.02, 1.35), 0.07, wood)
    m.turned(0.78, 0.02, [(0.05, 1.35), (0.08, 1.45), (0, 1.74)], steel, 4)
    return m, m.img


def straw_dummy(snow=False):
    """A straw training dummy on its post, a red cord round it and a bar for its arms."""
    m = Solid(9, snow)
    straw = lambda t, s: m.pic(24, 9, lambda x, y, w, h: dither(STRAW, t - 0.25 * y / h + 0.4 * (hash2(x, y // 4, s) - 0.5), x, y))
    wood, body, dark = timber(m, 12, 8), straw(0.8, 1), straw(0.55, 2)
    cord = m.pic(12, 2, lambda x, y, w, h: RED if y == 0 else mix(RED, (0, 0, 0), 0.3))
    m.limb([(0, 0, 0), (0, 0, 0.4)], [0.1, 0.09], wood, 5)
    m.beam((-0.66, 0, 1.02), (0.66, 0, 1.02), 0.11, wood)
    for s in (-1, 1):
        m.limb([(0.36 * s, 0, 1.02), (0.6 * s, 0, 1.02)], [0.13, 0.17], body, 6)
        disc(m, (0.6 * s, 0, 1.02), (s, 0, 0), 0.17, (dark[0], dark[1], dark[0] + 6, dark[1] + 6), 6)
    m.turned(0, 0, [(0.12, 0.3), (0.32, 0.5), (0.35, 0.74), (0.35, 0.8), (0.26, 1.12)], [dark, body, cord, body], 8)
    cap = _drift(m, 16, 5) if snow else body
    m.turned(0, 0, [(0.12, 1.1), (0.25, 1.26), (0.23, 1.46), (0, 1.62)], [dark, body, cap], 8)
    return m, m.img


def taiko(snow=False):
    """A great drum lying on its stand, its skin toward the garden."""
    m = Solid(10, snow)

    def lacquer(x, y, w, h):
        if y in (1, h - 2):
            return BRASS[3] if x % 3 == 0 else LACQUER[1]
        if snow and 2 <= x < 10 and hash2(x // 2, y // 2, 3) > 0.2:
            return SNOW[5 + (x + y) % 2]
        return dither(LACQUER, 0.62 + 0.25 * (hash2(x, y // 3, 2) - 0.5), x, y)
    drum = m.pic(24, 10, lacquer)
    wood = timber(m, 12, 8, 0.5)

    def hide(x, y, w, h):
        d = math.hypot(x - w / 2 + 0.5, y - h / 2 + 0.5) / (w / 2)
        if d > 0.86:
            return BRASS[2] if (x + y) % 2 else LACQUER[1]
        return dither([C("#c8b490"), C("#e0d0b0"), C("#f4ead4")], 0.95 - 0.35 * x / w - 0.2 * (0.3 < d < 0.45), x, y)
    skin = m.pic(12, 12, hide)
    for x in (-0.44, 0.44):
        m.box(x - 0.09, -0.36, 0, x + 0.09, 0.36, 0.42, wood)
    m.box(-0.44, 0.24, 0.12, 0.44, 0.32, 0.22, wood)
    z = 0.74
    m.limb([(0, -0.44, z), (0, -0.15, z), (0, 0.15, z), (0, 0.44, z)], [0.46, 0.55, 0.55, 0.46], drum, 10)
    for s in (1, -1):
        disc(m, (0, 0.44 * s, z), (0, s, 0), 0.47, skin, 10)
    return m, m.img


def anvil(snow=False):
    """A black iron anvil on a stump, a billet glowing on its face."""
    m = Solid(12, snow)
    stump = m.pic(20, 6, lambda x, y, w, h: dither(WOOD, 0.5 + 0.35 * (hash2(x, y // 4, 3) - 0.5), x, y))
    rings = m.pic(12, 12, lambda x, y, w, h: _snowy(x, y) if snow else dither(WOOD, 0.75 - 0.3 * (int(math.hypot(x - 5.5, y - 5.5)) % 2), x, y))
    iron = m.pic(14, 6, lambda x, y, w, h: IRON[4] if y == 0 else dither(IRON, 0.55 - 0.35 * y / h, x, y))
    face = m.pic(14, 5, lambda x, y, w, h: dither(IRON, 0.9 + 0.15 * (hash2(x, y, 1) - 0.5), x, y))
    hot = m.pic(4, 3, lambda x, y, w, h: C("#ffe070") if x in (1, 2) else C("#ffa826"))
    m.turned(0, 0, [(0.44, 0), (0.38, 0.12), (0.38, 0.42)], stump, 9)
    m.lid(0, 0, 0.42, 0.38, rings, 9)
    m.box(-0.2, -0.14, 0.42, 0.2, 0.14, 0.66, iron)
    m.box(-0.5, -0.19, 0.66, 0.56, 0.19, 0.88, iron, top=face)
    # its horn
    m.limb([(-0.5, 0, 0.78), (-0.82, 0, 0.84)], [0.15, 0.03], iron, 6)
    m.box(-0.14, -0.06, 0.88, 0.2, 0.08, 0.97, hot, mat="Glow")
    return m, m.img


def _snowy(x, y):
    return SNOW[6] if hash2(x, y, 3) > 0.45 else SNOW[5]


def nobori(colour, snow=False):
    """A tall banner on its pole, stirring in the wind: its cloth the sprite's, in two frames."""
    m = Solid(13, snow)
    pole = timber(m, 8, 16, 0.5, [C("#2a1a12"), C("#4a3020"), C("#6a4a30"), C("#7c5838")])
    frames = [extras.nobori(f, colour) for f in range(2)]
    box = (14, 4, 21, 24)

    def cloth(f):
        def px(x, y, w, h):
            c = frames[f].getpixel((box[0] + x, box[1] + y))
            return c[:3] if c[3] else None
        return px
    pic = m.pic(7, 20, cloth(0))
    x = -0.4
    m.limb([(x, 0, 0), (x, 0, 3.05)], [0.075, 0.06], pole, 5)
    m.beam((x - 0.06, 0, 2.92), (x + 0.84, 0, 2.92), 0.07, pole)
    if snow:
        m.box(x - 0.08, -0.05, 2.95, x + 0.86, 0.05, 3.01, _drift(m, 9, 2))
    # the cloth in two folds, seen from both sides
    u0, v0, u1, v1 = pic
    xs, ys, us = (x + 0.08, x + 0.44, x + 0.8), (0, 0.1, -0.02), (u0, (u0 + u1) / 2, u1)
    for k in range(2):
        for s in (1, -1):
            top = lambda i: (xs[i], ys[i] + 0.004 * s, 2.88)
            low = lambda i: (xs[i], ys[i] + 0.004 * s, 0.88)
            m.face([top(k), top(k + 1), low(k + 1), low(k)], [(us[k], v0 + 0.5), (us[k + 1] - 0.01, v0 + 0.5), (us[k + 1] - 0.01, v1 - 0.5), (us[k], v1 - 0.5)], (xs[k], -s, 1.8))
    return m, m.img, repaint(m, pic, cloth(1))


NOBORI_RED = [C("#5a1014"), C("#8a1c1e"), C("#c03028"), C("#e4523a")]
NOBORI_INDIGO = [C("#101a34"), C("#1c2c56"), C("#2c447a"), C("#4a66a4")]


# --- one-offs ------------------------------------------------------------------------------------------

def samurai_statue(snow=False):
    """A samurai in bronze gone green, his sword raised, on a granite plinth."""
    m = Solid(14, snow)
    granite = m.pic(18, 7, lambda x, y, w, h: STONE[4] if y == 0 else STONE[0] if y == h - 1 else dither([C("#3a3848"), C("#56546a"), C("#74728a"), C("#9896aa")], 0.55 + 0.25 * (hash2(x // 2, y, 4) - 0.5), x, y))
    bronze = lambda t, s, w=16, h=6: m.pic(w, h, lambda x, y, w, h: dither(BRONZE, t - 0.2 * y / h + 0.25 * (hash2(x // 2, y, s) - 0.5), x, y))
    dark, mid, lit = bronze(0.4, 1), bronze(0.62, 2), bronze(0.86, 3)
    lames = m.pic(8, 6, lambda x, y, w, h: BRONZE[0] if y % 2 else BRONZE[3 if x < 5 else 2])
    skirt = m.pic(20, 8, lambda x, y, w, h: BRONZE[0] if x % 4 == 3 else dither(BRONZE, 0.7 - 0.25 * y / h, x, y))
    cap = _drift(m, 16, 12) if snow else None
    m.box(-0.88, -0.5, 0, 0.88, 0.5, 0.46, granite, top=cap or granite)
    m.box(-0.64, -0.36, 0.46, 0.64, 0.36, 0.72, granite, top=cap or granite)
    z = 0.72
    # wide-legged in his hakama, armoured to the hips
    m.turned(-0.17, 0.04, [(0.2, z), (0.16, z + 0.5)], skirt, 7)
    m.turned(0.17, 0.0, [(0.2, z), (0.16, z + 0.5)], skirt, 7)
    m.turned(0, 0, [(0.36, z + 0.36), (0.25, z + 0.66)], lames, 8, squash=0.75)
    m.turned(0, 0, [(0.25, z + 0.66), (0.3, z + 0.95), (0.2, z + 1.1), (0, z + 1.14)], [mid, mid, dark], 8, squash=0.75)
    # shoulder guards, the left arm at his hip and the right one raised
    for s in (-1, 1):
        x0, x1 = sorted((0.25 * s, 0.46 * s))
        m.box(x0, -0.15, z + 0.72, x1, 0.15, z + 1.04, lames, top=cap or lit)
    m.limb([(-0.38, 0.02, z + 0.8), (-0.46, 0.08, z + 0.58), (-0.24, 0.24, z + 0.5)], [0.09, 0.08, 0.07], mid, 5)
    m.limb([(0.36, 0, z + 0.95), (0.58, 0.05, z + 1.12), (0.52, 0.08, z + 1.42)], [0.09, 0.08, 0.07], mid, 5)
    # the head under its kabuto: a masked face, the brim over it, two horns for a crest
    face = m.pic(14, 6, lambda x, y, w, h: BRONZE[0] if y in (1, 4) and x % 7 in (2, 4) else BRONZE[3] if y < 3 else BRONZE[2])
    m.turned(0, 0.03, [(0.15, z + 1.02), (0.17, z + 1.2), (0.15, z + 1.4)], face, 8, turn=math.pi / 8)
    m.turned(0, -0.02, [(0.27, z + 1.34), (0.2, z + 1.46), (0.12, z + 1.6), (0, z + 1.64)], [lames, lit, cap or lit], 8)
    horn = m.pic(4, 4, lambda *_: BRONZE[4])
    for s in (-1, 1):
        m.beam((0.03 * s, 0.17, z + 1.42), (0.2 * s, 0.19, z + 1.56), 0.06, horn)
        m.beam((0.2 * s, 0.19, z + 1.55), (0.24 * s, 0.17, z + 1.78), 0.05, horn)
    blade = m.pic(4, 12, lambda x, y, w, h: BRONZE[4] if x < 2 else BRONZE[3])
    m.beam((0.5, 0.08, z + 1.32), (0.56, 0.08, z + 1.52), 0.07, dark)
    m.beam((0.44, 0.08, z + 1.53), (0.68, 0.08, z + 1.49), 0.07, m.flat(GLOW, 0.5, 4, 4))
    m.beam((0.56, 0.08, z + 1.52), (0.86, 0.02, z + 2.4), 0.065, blade)
    return m, m.img


def bar_stool(snow=False):
    """A round red seat on dark legs."""
    m = Solid(15, snow)
    L = [C(c) for c in islands.LACQ_HEX]
    dark = m.pic(4, 5, lambda x, y, w, h: C("#432024") if x < 2 else C("#2e1618"))
    side = m.pic(12, 3, lambda x, y, w, h: L[1] if y == 2 else L[2])
    seat = m.pic(9, 9, lambda x, y, w, h: _snowy(x, y) if snow else dither(L, 0.86 - 0.05 * (x + y) / 4, x, y))
    for k in range(4):
        a = (k + 0.5) / 4 * math.tau
        m.beam((math.cos(a) * 0.3, math.sin(a) * 0.3, 0), (math.cos(a) * 0.19, math.sin(a) * 0.19, 0.36), 0.08, dark)
    m.turned(0, 0, [(0.26, 0.34), (0.33, 0.4), (0.31, 0.5)], side, 9)
    m.lid(0, 0, 0.5, 0.31, seat, 9)
    return m, m.img


def telescope(snow=False):
    """A brass telescope on its tripod, pointed out over the islands."""
    m = Solid(16, snow)
    wood = timber(m, 6, 8, 0.45)
    brass = m.pic(16, 12, lambda x, y, w, h: _snowy(x, y) if snow and 3 < x < 8 and y > 1 else
                  BRASS[1] if y in (3, 8) else dither(BRASS, 0.55 + 0.35 * math.cos((x - 5) / 16 * math.tau) * 0.8, x, y))
    glass = m.pic(6, 6, lambda x, y, w, h: BRASS[4] if math.hypot(x - 2.5, y - 2.5) > 2.2 else C("#a8e2ee") if x < 3 else C("#5ab0c8"))
    for k in range(3):
        a = k / 3 * math.tau + math.pi / 6
        m.beam((math.cos(a) * 0.46, math.sin(a) * 0.46, 0), (0, 0, 0.72), 0.08, wood)
    m.turned(0, 0, [(0.1, 0.66), (0.1, 0.78), (0, 0.84)], brass, 6)
    a, b, c = (-0.6, 0.1, 0.56), (0.1, 0, 0.9), (0.62, -0.07, 1.15)
    m.limb([a, b], [0.09, 0.12], brass, 8)
    m.limb([b, c], [0.14, 0.17], brass, 8)
    d = tuple(c[i] - a[i] for i in range(3))
    disc(m, c, d, 0.17, glass, 8)
    disc(m, a, tuple(-q for q in d), 0.09, (glass[0], glass[1], glass[0] + 2, glass[1] + 2), 6)
    return m, m.img


def armoire():
    """The Armoire: a tall chest of dark rose wood, its doors and drawers the sprite's, on
    both sides: it stands in the open, and the camera turns."""
    m = Solid(17)
    front = crop(m, extras.armoire(), (3, 1, 13, 16))
    side = m.pic(6, 15, lambda x, y, w, h: ROSE[0] if x in (0, w - 1) or y in (0, h - 1) else dither(ROSE, 0.5 + 0.2 * (hash2(x, y // 5, 1) - 0.5), x, y))
    top = m.pic(12, 7, lambda x, y, w, h: ROSE[4] if y == h - 1 else dither(ROSE, 0.75, x, y))
    m.box(-0.52, -0.3, 0, 0.52, 0.3, 1.5, side, front=front, lid=False)
    m.box(-0.6, -0.36, 1.5, 0.6, 0.36, 1.62, (top[0], top[1] + 4, top[2], top[3]), top=top)
    return m, m.img


def guild_register():
    """The Guild Register: a notice board under its own teal roof on two posts, GUILD across its head
    and its notices below, the sprite's own, to be read from either side."""
    from .models import TEAL
    m = Solid(18)
    board = crop(m, extras.guild_register(), (5, 10, 27, 26))
    wood = timber(m, 6, 16, 0.5)
    tiles = m.pic(30, 8, lambda x, y, w, h: TEAL[6] if y == 0 else TEAL[1] if y == h - 1 else dither(TEAL, 0.72 - 0.3 * y / h + (0.16 if x % 3 == 0 else 0), x, y))
    edge = m.pic(30, 2, lambda x, y, w, h: TEAL[4 if y == 0 else 1])
    for x in (-0.98, 0.98):
        m.box(x - 0.1, -0.1, 0, x + 0.1, 0.1, 2.5, wood, lid=False)
    m.box(-1.1, -0.1, 0.56, 1.1, 0.1, 2.16, wood, top=wood, front=board)
    hip(m, 1.6, 0.46, 1.0, 2.62, 3.05, tiles, edge, 0.1)
    return m, m.img


# --- Christmas -------------------------------------------------------------------------------------------

def _ball(m, x, y, z, r, pics, n=9, turn=0.0):
    """A ball of snow sitting at `z`: its foot tucked under, lit at its top."""
    m.turned(x, y, [(r * 0.62, z), (r * 0.98, z + r * 0.5), (r * 0.9, z + r * 1.1), (r * 0.5, z + r * 1.6), (0, z + r * 1.74)], [pics[0], pics[1], pics[2], pics[2]], n, turn=turn)


def _snowball(m):
    band = lambda t, s: m.pic(24, 5, lambda x, y, w, h: dither(SNOW, t + 0.12 * (hash2(x // 2, y, s) - 0.5), x, y))
    return band(0.5, 1), band(0.72, 2), band(0.95, 3)


def snowman(k):
    """A snowman: three balls of snow, coal eyes and buttons, a carrot, a scarf, sticks for arms, and
    a top hat or (every other one) a red bobble hat."""
    from . import christmas as X
    m = Solid(20 + k, True)
    snow = _snowball(m)
    coal = m.pic(2, 2, lambda *_: X.COAL[0])
    carrot = m.pic(4, 4, lambda x, y, w, h: X.CARROT[2] if x < 2 else X.CARROT[1])
    twig = m.pic(4, 6, lambda x, y, w, h: C("#56382a") if x < 2 else C("#3e2820"))
    wool = m.pic(16, 3, lambda x, y, w, h: X.WOOL[2] if x % 4 < 2 else X.WOOL[1])
    _ball(m, 0, 0, 0, 0.46, snow)
    _ball(m, 0, 0, 0.6, 0.35, snow, 8)
    _ball(m, 0, 0, 1.08, 0.27, snow, 8)
    for s in (-1, 1):
        m.beam((0.28 * s, 0, 0.92), (0.62 * s, 0.05, 1.2), 0.06, twig)
        m.beam((0.52 * s, 0.03, 1.12), (0.68 * s, 0.06, 1.12), 0.05, twig)
    m.turned(0, 0, [(0.24, 1.04), (0.27, 1.1), (0.22, 1.17)], wool, 8)
    m.box(0.08, 0.22, 0.84, 0.18, 0.3, 1.08, (wool[0], wool[1], wool[0] + 3, wool[3]))
    dot = lambda x, y, z, out: m.decal((x, y, z), out, 0.045, coal)
    for s in (-1, 1):
        dot(0.1 * s, 0.255, 1.36, (0.3 * s, 1, 0.2))
    for y, z in ((0.32, 0.98), (0.35, 0.8), (0.46, 0.36)):
        dot(0, y, z, (0, 1, 0.1))
    m.limb([(0, 0.24, 1.29), (0.05, 0.46, 1.27)], [0.05, 0.012], carrot, 4)
    if k % 2:
        hat = m.pic(16, 5, lambda x, y, w, h: X.RED[2] if y == h - 1 else X.COAL[2 if x < 9 else 1])
        lid = m.pic(8, 8, lambda x, y, w, h: X.COAL[2])
        m.turned(0, 0, [(0.33, 1.47), (0.33, 1.51)], lid, 8)
        m.lid(0, 0, 1.51, 0.33, lid, 8)
        m.turned(0, 0, [(0.21, 1.51), (0.22, 1.8)], hat, 8)
        m.lid(0, 0, 1.8, 0.22, lid, 8)
    else:
        hat = m.pic(16, 6, lambda x, y, w, h: SNOW[5 + x % 2] if y >= h - 2 else X.RED[3 if x % 3 else 2])
        m.turned(0, 0, [(0.25, 1.42), (0.23, 1.54), (0.07, 1.74)], hat, 8)
        _ball(m, 0, 0, 1.7, 0.09, snow, 6)
    return m, m.img


def candy_cane():
    """A candy cane stuck in the snow."""
    from . import christmas as X
    m = Solid(24, True)
    # its stripes slant round it
    pic = m.pic(12, 30, lambda x, y, w, h: (X.RED[3 if x < 5 else 2] if (y + x // 2) % 6 < 3 else SNOW[6 if x < 7 else 4]))
    path = [(-0.12, 0, 0.0), (-0.12, 0, 0.55), (-0.12, 0, 1.05), (-0.03, 0, 1.24), (0.14, 0, 1.31), (0.31, 0, 1.22), (0.36, 0, 1.04)]
    u0, v0, u1, v1 = pic
    # each length of it its own stretch of the picture, so the stripes stay even
    at = 0.0
    for a, b in zip(path, path[1:]):
        ln = math.dist(a, b) * 14
        lo = v0 + at % 6
        m.limb([a, b], [0.095, 0.095], (u0, int(lo), u1, int(lo + max(2, ln))), 6)
        at += ln
    disc(m, path[-1], (0.1, 0.4, -1), 0.09, (u0, v0, u0 + 3, v0 + 3), 6)
    m.heap(-0.1, 0, [(0.34, 0), (0.24, 0.1), (0.1, 0.17)], [_drift(m, 12, 4), _drift(m, 12, 4), _drift(m, 6, 4)], 7, 3)
    return m, m.img


def snow_drift(k):
    """A little drift: low enough to walk over."""
    m = Solid(30 + k, True)
    lo = m.pic(16, 4, lambda x, y, w, h: SNOW[4 if y < 2 else 3])
    hi = _drift(m, 16, 6)
    m.heap(0, 0, [(0.44, 0), (0.36, 0.1), (0.18, 0.18)], [lo, hi, hi], 8, 30 + k, 0.25, 0.7)
    return m, m.img


def present_pile():
    """Four presents in a heap."""
    from .scenery3d import PRESENTS, _wrap, gift
    m = Solid(40, True)
    a, b, c, d = (_wrap(m, *PRESENTS[k]) for k in (0, 2, 1, 4))
    gift(m, -0.36, -0.08, 0, 0.36, 0.32, 0.56, a, 0.12, bow=False)
    gift(m, 0.38, -0.02, 0, 0.32, 0.34, 0.46, b, -0.2)
    gift(m, -0.26, -0.06, 0.56, 0.27, 0.25, 0.4, c, 0.5)
    gift(m, 0.02, 0.44, 0, 0.22, 0.2, 0.3, d, 0.3)
    return m, m.img
