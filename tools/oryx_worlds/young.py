"""Oryx as he was before his own three worlds: the Mad God of the Chamber in grey steel, the one of the Wine Cellar in
black and gold with wine-red cloth, and Christmas Oryx in his red coat. At four times the detail they had, as Oryx 4 and
5 are, for the Lil' Oryx pets and for the past selves Oryx 5 falls back through. The cell is 80 pixels, he 64."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.ground import cloud
from elder.drawn.lift import finer, rgb

from . import infernal
from .infernal import CELL, OX, OY, SC

STEEL = ["#08080e", "#1c1c28", "#343646", "#565a70", "#8c92ac", "#d4daec"]
BLACK = ["#040408", "#101018", "#20202c", "#38384a", "#66667e", "#b8b8d0"]
IRON = ["#1c1a20", "#403c48", "#706c7c", "#a4a2b4", "#dcdce8", "#ffffff"]
GOLD = ["#3c200a", "#7c4a10", "#bc801c", "#ecb83c", "#ffe690", "#ffffff"]
BONE = ["#3c3840", "#75707a", "#a8a4aa", "#d4d0d0", "#f4f0ea", "#ffffff"]
WINE = ["#1c0410", "#480c24", "#80183a", "#b82c50", "#f06c78"]
RED = ["#1c0204", "#4c0408", "#8c0a10", "#c81a1c", "#f04438", "#ff9478"]
FUR = ["#7c88b0", "#b4c0dc", "#dce6f6", "#f6faff", "#ffffff"]
SOOT = ["#020206", "#0c0c14", "#1c1c28", "#343444", "#5c5c74"]
BLADE = ["#4c5064", "#8890a8", "#c0c8dc", "#eef2fc", "#ffffff"]
EYE = ["#ffffff", "#ffd8c0", "#ff5c40", "#d81c1c", "#840c14", "#40060c"]
CROSS = (".....o.....", ".....o.....", "....ooo....", ".....o.....", ".o...o...o.", "ooooooooooo", ".o...o...o.", ".....o.....", ".....o.....", "....ooo....", ".....o.....", ".....o.....")
YY, XX = np.mgrid[0:CELL, 0:CELL]


def ink(ramp, t):
    """A tone as one of a ramp's own colours, or halfway between two."""
    c = np.array([rgb(q) for q in ramp], float)
    t = np.round(np.clip(t, 0, 1) * (len(ramp) - 1) * 2) / 2
    i = np.minimum(len(ramp) - 2, t.astype(int))
    return (c[i] + (c[i + 1] - c[i]) * (t - i)[..., None]).round()


def enlarge(parts, wide=1):
    """{pixel: (material, how light)} drawn four times finer: where each material is, and how light."""
    names = sorted({m for m, _ in parts.values()})
    flat = Image.new("RGBA", (16 * wide, 16), (0, 0, 0, 0))
    for q, (m, r) in parts.items():
        flat.putpixel(q, (40 + 30 * names.index(m), 30 + 40 * r, 0, 255))
    big = np.array(finer(finer(flat))).astype(int)
    a = np.zeros((CELL, OX + 64 * wide + 80, 4), int)
    a[OY:OY + 64, OX:OX + 64 * wide] = big
    a = a[:, :CELL * wide]
    on = a[..., 3] > 0
    return on, {m: on & (a[..., 0] == 40 + 30 * k) for k, m in enumerate(names)}, np.where(on, (a[..., 1] - 30) // 40, -1)


def domed(m, rank, body, grain, base=.3, step=.17, lift=.36, deep=5):
    """The tones of a material: each patch of one lightness rounded, lit from above and the left."""
    h = np.zeros(m.shape)
    for r in range(6):
        q = m & (rank == r)
        if q.any():
            h += (np.sqrt(np.minimum(ndimage.distance_transform_edt(q), deep)) + r * .5) * q
    h = ndimage.gaussian_filter(h, .7)
    gy, gx = np.gradient(h)
    t = base + step * rank + lift * np.clip(gx * .55 + gy * .85, -.75, 1) + (grain - .5) * .08
    return t + .24 * (m & ~np.roll(body, 1, 0)) + .1 * (m & ~np.roll(body, 1, 1)) - .16 * (m & ~np.roll(body, -1, 0)) - .1 * (m & ~np.roll(body, -1, 1))


def put(out, m, rgbs):
    out[m, :3] = rgbs[m]
    out[m, 3] = 255


def dot(out, x, y, c):
    x, y = int(math.floor(x)), int(math.floor(y))
    if 0 <= x < out.shape[1] and 0 <= y < CELL:
        out[y, x] = rgb(c) + (255,)


# -- the Mad God

def paint(second):
    plate, trim = (BLACK, GOLD) if second else (STEEL, IRON)

    def one(src, p):
        src = src.crop((0, 0, 16, 16))
        s = src.load()
        solid = {(x, y): s[x, y][:3] for y in range(16) for x in range(16) if s[x, y][3]}
        eyes = sorted(q for q, c in solid.items() if c[0] > 120 and max(c[1:]) < 70)
        ex, ey = sum(x for x, _ in eyes) / len(eyes), eyes[0][1]
        light = {q for q, c in solid.items() if min(c) > 150}
        parts = {}
        for q, c in solid.items():
            if q in light or q[0] > ex + 4 and q[1] < ey + 10 or q[0] < 2 and q[1] < ey + 2:
                continue        # his horns, blade and shield are drawn whole
            parts[q] = ("plate", 1 if q in eyes else 0 if max(c) < 8 else 1 if max(c) < 27 else 2)
        on, where, rank = enlarge(parts)
        out = np.zeros((CELL, CELL, 4), np.uint8)
        m = where["plate"]
        n = cloud(CELL, CELL, 81, 5)
        t = domed(m, rank, on, n, .16, .17, .42)
        t += .22 * (m & (rank > np.roll(rank, 1, 0)) & np.roll(on, 1, 0))      # the lip of each plate over the dark
        t += .16 * ((XX - YY + 5 * p) % 38 < 2) * (rank > 1)
        put(out, m, ink(plate, t))
        cx, cy = OX + (ex + .5) * SC, OY + ey * SC
        if second:
            skirt(out, cx, cy + 27, p, on)
        breast(out, cx, cy, trim, on)
        helm(out, cx, cy, plate, trim)
        pauldrons(out, cx, cy + 12, plate, trim, second)
        infernal.shield(out, ex, ey, CELL, p, iron=[plate[0], plate[1], plate[2]] + trim[2:5], fire=[trim[5], trim[5], trim[4], trim[4], trim[3]], art=CROSS)
        infernal.eyes_(out, eyes, ex, p, EYE)
        infernal.horns(out, ex, ey, BONE)
        back = np.zeros((CELL, CELL, 4), np.uint8)
        hand = [y for (x, y) in solid if x == 0 and y > 5]
        sword(back, out, OX + 1.5 * SC, OY + (min(hand) + 1.6) * SC, p, plate, trim, second)
        under = Image.fromarray(back)
        under.alpha_composite(Image.fromarray(out))
        motes(under, p, EYE[2:5] if not second else [GOLD[4], WINE[4], WINE[3]], 6)
        return under
    return one


def helm(out, cx, cy, plate, trim):
    """A band across the brow, a ridge down the crown, and the face behind it in the dark."""
    for y in range(int(cy) - 3, int(cy) + 12):
        for x in range(int(cx) - 11, int(cx) + 11):
            u, v = (x + .5 - cx) / 10.4, (y - cy + 3) / 15
            if abs(u) > 1 - max(0, v - .4) * 1.15 or not out[y, x, 3]:
                continue
            c = plate[0]
            if v < .1:
                c = trim[4 if u < .2 else 3]
            elif v < .2:
                c = trim[1]
            elif abs(u) < .17 and v < .78:
                c = plate[4 if u < 0 else 2]
            elif v > .66 and int(x - cx) % 3 == 0:
                c = plate[3]
            out[y, x, :3] = rgb(c)
    for y in range(int(cy) - 15, int(cy) - 3):          # the ridge
        for x, k in ((-1, 5), (0, 4), (1, 2)):
            if out[y, int(cx) + x, 3]:
                out[y, int(cx) + x, :3] = rgb(trim[k - (y % 4 == 0)])


def breast(out, cx, cy, trim, on):
    """The rim of his breastplate, a belt, and a stone in it."""
    red = EYE
    for k in range(-13, 14):
        y = cy + 17 + 5 * math.cos(k / 13 * math.pi / 2) - abs(k) * .12
        for j, c in ((0, 4 if k < 3 else 3), (1, 1)):
            if on[int(y) + j, int(cx + k)]:
                dot(out, cx + k, y + j, trim[c])
    for y, c in ((25, 3), (26, 2), (27, 1)):
        for k in range(-11, 12):
            if on[int(cy + y), int(cx + k)]:
                dot(out, cx + k, cy + y, trim[c + (k % 4 == 0)])
    for y0, r in ((22, 3), (26, 4)):
        for j in range(-r, r + 1):
            for i in range(-r, r + 1):
                d = abs(i) + abs(j)
                if d <= r:
                    dot(out, cx + i, cy + y0 + j, trim[4 if i + j < 0 else 2] if d == r else red[min(4, max(1, 2 + (i + j) // 2))] if d else red[0])


def pauldrons(out, cx, cy, plate, trim, second):
    """A plate over each shoulder, bound at its edge and studded."""
    for s in (-1, 1):
        px = cx + s * 14.5
        for y in range(int(cy) - 6, int(cy) + 8):
            for x in range(int(px) - 9, int(px) + 10):
                u, v = (x + .5 - px) / 7.6, (y + .5 - cy) / 6
                r = u * u + v * v
                if r > 1 or v > .55 + .2 * u * s:
                    continue
                k = 3.1 - u * 1.3 - v * 1.9
                c = plate[max(0, min(5, round(k)))]
                if r > .72 or v > .3 + .2 * u * s:
                    c = trim[4 if u + v < -.5 else 3 if u + v < .3 else 2]
                dot(out, x, y, c)
        dot(out, px, cy - 2, trim[5])
        dot(out, px + 1, cy - 1, trim[2])


def skirt(out, cx, cy, p, on):
    """Wine-red cloth from his belt, torn at the foot, that sways as he walks."""
    for j in range(0, 19):
        for i in range(-9, 10):
            half = 5.6 + j * .16
            x = i - math.sin(p * 1.6 + j * .16) * j * .09
            end = 14 + 2.2 * math.sin(i * 1.05 + 1) + 1.2 * math.sin(i * .45 + p)
            if abs(x) > half or j > end:
                continue
            t = 1.9 + 1.1 * math.sin(x * .95 + math.sin(j * .2 + p) * .7) - (j < 3) * 1.1 - (x > half - 1.2) * .7
            c = WINE[max(0, min(4, round(t)))]
            if j > end - 1.5:
                c = GOLD[3 if x < 1 else 2]
            dot(out, cx + i, cy + j, c)


def sword(back, out, x, y, p, plate, trim, second):
    """As broad as he always had it: a fuller down the middle alight, a wide guard. He tips it back, then it flares."""
    lean = {0: -.04, 1: -.07, 2: 0, 3: .16, 4: -.1}[p]
    ux, uy = math.sin(lean), -math.cos(lean)
    long_, half = 40, 4.1
    for Y in range(CELL):
        for X in range(CELL):
            a, b = X + .5 - x, Y + .5 - y
            s, c = a * ux + b * uy, -a * uy + b * ux
            if not 4 < s < long_:
                continue
            w = half * min(1, (long_ - s) / 9 + (0 if c > 0 else .25))
            if abs(c) > w:
                continue
            k = 3.4 if c < -w + 1.3 else 2.3 if c < -.8 else 1.6 if c > w - 1.3 else 1.9
            if abs(c) < .9 and s < long_ - 11:
                hot = int(s + p * 3) % 7 < 3 or p == 4
                col = EYE[1 if p == 4 else 2 if hot else 4]
            else:
                col = BLADE[max(0, min(4, round(k + .9 * ((s + c) % 17 < 2.2))))]
            back[Y, X] = rgb(col) + (255,)
    for k in range(-13, 14):                    # the guard
        c = k / 2
        for j in range(4):
            s = 3 + j + (abs(c) > 4.6) * 1.2
            X, Y = x + ux * s - uy * c, y + uy * s + ux * c
            dot(out, X, Y, trim[4 if c < -1 else 3 if j > 1 else 2])
    for s in range(-9, 4):                      # grip and pommel
        for c in (-1, 0, 1):
            dot(out, x + ux * s - uy * c, y + uy * s + ux * c, trim[4 - (c > 0)] if s < -6 else WINE[1 + (s % 3 == 0) - (c > 0)] if second else SOOT[2 + (s % 3 == 0) - (c > 0)])
    for j in range(-5, 5):                      # his gauntlet about it
        for i in range(-5, 6):
            if (i / 5.3) ** 2 + (j / 4.4) ** 2 <= 1:
                k = 3.4 - (i + j * 1.3) * .36 - (1.4 if j in (-2, 1) and i > -3 else 0)
                dot(out, x + i, y + j, plate[max(1, min(5, round(k)))])
    if p == 4:
        X, Y = x + ux * (long_ - 2), y + uy * (long_ - 2)
        for n in range(8, 0, -1):
            for i, j in ((n, 0), (-n, 0), (0, n), (0, -n), (n // 2, n // 2), (-(n // 2), n // 2), (n // 2, -(n // 2)), (-(n // 2), -(n // 2))):
                dot(back, X + i, Y + j, "#ffffff" if n < 4 else EYE[1] if n < 6 else EYE[2])


def motes(im, p, colours, count, seed=29):
    rnd = random.Random(seed)
    for k in range(count):
        x, y, v = rnd.uniform(3, 77), rnd.uniform(8, 70), rnd.uniform(4, 8)
        q = int(x + 2 * math.sin(p * 1.4 + k)) % CELL, int((y - p * v) % 74)
        if not im.getpixel(q)[3]:
            im.putpixel(q, rgb(colours[k % len(colours)]) + (255,))


# -- Christmas Oryx

TONES = {"3b0000": 0, "780000": 1, "980002": 2, "b50000": 3, "de1d1d": 4}
# where his cane is in each pose, in the pixels he had: its foot, its neck, and which way it hooks
CANES = ((1.5, 15.9, 1.5, 2.2, 1), (1.5, 14, 1.5, 2.2, 1), (14.5, 14, 14.5, 2.2, -1), (1.5, 14.8, 1.5, 3.2, 1), (8.4, 15, 17.4, 5.6, 1))


def christmas(src, p):
    wide = src.width // 16
    s = src.load()
    solid = {(x, y): "%02x%02x%02x" % s[x, y][:3] for y in range(16) for x in range(src.width) if s[x, y][3]}
    eyes = sorted(q for q, c in solid.items() if c == "a22123")
    ex, ey = sum(x for x, _ in eyes) / 2, eyes[0][1]
    turned = -1 if p in (2, 4) else 1                   # his hat falls to one side or the other
    parts = {}
    for q, c in solid.items():
        x, y = q
        red, white = c in TONES, c == "ffffff"
        off = (x - ex) * turned                         # to his cane's side it's below 0, in his poses at rest
        staff = (red or white) and (off < -4 and (y < 4 or y > 8 or abs(off) > 5.6) if p != 4 else
                                   x >= 13 or y > 8 and (x > 11 or white and y != 10 or y > 13))
        if staff or white and y < 3:
            continue
        if white and y == 10:
            parts[q] = ("boot", 0)                      # his buckle's drawn over it
        elif red:
            parts[q] = ("hat" if y < 4 else "coat", TONES[c])
        elif white:
            parts[q] = ("fur", 1)
        elif y < 9 and abs(x - ex) < 4:
            parts[q] = ("face", 0 if c == "000000" else 1)
        else:
            parts[q] = ("boot" if y > 9 and abs(x - ex) < 7 and not (y < 12 and abs(x - ex) > 4) else "glove", 1 if c == "000000" else 2)
    # where his cane was in front of his coat
    for x, y in ((9, 13), (10, 12), (11, 10)) if p == 4 else ():
        if (x, y) not in parts and any((x + i, y) in parts for i in (-1, 1)):
            parts[x, y] = ("coat", 1)
    on, where, rank = enlarge(parts, wide)
    w = on.shape[1]
    out = np.zeros((CELL, w, 4), np.uint8)
    n = np.tile(cloud(CELL, CELL, 83, 4), (1, wide))
    yy, xx = np.mgrid[0:CELL, 0:w]
    cx, cy = OX + (ex + .5) * SC, OY + ey * SC
    none = np.zeros_like(on)
    for m, ramp, base, step, lift in (("coat", RED, .26, .115, .3), ("hat", RED, .3, .115, .34), ("face", SOOT, .1, .12, .2), ("boot", SOOT, .24, .1, .5), ("glove", SOOT, .3, .1, .5)):
        q = where.get(m, none)
        t = domed(q, rank, on, n, base, step, lift, 7 if m in ("coat", "hat") else 5)
        if m == "coat":                                 # it falls in folds from the shoulder
            t += .1 * np.sin((xx - cx) * .52 + np.sin(yy * .2 + p * 1.5) * 1.1) * np.clip((yy - cy - 12) / 18, 0, 1)
        if m == "hat":
            t += .09 * np.sin((yy - cy) * .8 + (xx - cx) * turned * .45)
        put(out, q, ink(ramp, t))
    # fur, thick at its edge
    f = where.get("fur", none)
    near = ndimage.distance_transform_edt(~f)
    f = f | (near < .8 + 2.6 * np.clip(n - .38, 0, 1) * 1.6) & (np.abs(xx - cx) < 26) & ~(where.get("face", none) & (yy < cy + 6) & (yy > cy - 1))
    h = ndimage.gaussian_filter(np.sqrt(np.minimum(ndimage.distance_transform_edt(f), 5)), .8)
    gy, gx = np.gradient(h)
    put(out, f, ink(FUR, .6 + .42 * np.clip(gx * .5 + gy * .9, -1, 1) + (n - .5) * .55))
    # his belt's buckle
    by = cy + 29.5
    for y in range(int(by) - 4, int(by) + 4):
        for x in range(int(cx) - 6, int(cx) + 6):
            u, v = abs(x + .5 - cx), abs(y + .5 - by)
            if u < 5.5 and v < 4:
                out[y, x] = rgb(GOLD[4 if x + y < cx + by - 2 else 3 if x + y < cx + by + 3 else 2] if u > 3.3 or v > 2.2 else SOOT[1]) + (255,)
    # his hat's bobble
    tip = [q for q, c in solid.items() if c == "ffffff" and q[1] < 3 and (q[0] - ex) * turned > 2]
    if tip:
        hx, hy = OX + (sum(x for x, _ in tip) / len(tip) + .5) * SC, OY + (sum(y for _, y in tip) / len(tip) + .5) * SC
        for j in range(-6, 7):
            for i in range(-6, 7):
                r = math.hypot(i, j)
                if r < 4.6 + .8 * math.sin(math.atan2(j, i) * 7 + 1):
                    dot(out, hx + i, hy + j, FUR[max(0, min(4, round(2.6 - (i + 1.3 * j) * .3)))])
    infernal.eyes_(out, eyes, ex, p, EYE)
    front = Image.fromarray(out)
    held = np.zeros((CELL, w, 4), np.uint8)
    cane(held, p)
    im = Image.fromarray(held)
    im.alpha_composite(front)
    grip = np.zeros((CELL, w, 4), np.uint8)             # his glove closed round it
    fx, fy, tx, ty, _ = CANES[p]
    gy_ = 8.6 if p != 4 else 9.4
    g = (fy - gy_) / (fy - ty)
    X, Y = OX + (fx + (tx - fx) * g) * SC, OY + gy_ * SC
    for j in range(-5, 5):
        for i in range(-5, 6):
            if (i / 5) ** 2 + (j / 4.5) ** 2 <= 1:
                k = 2.7 - (i + j * 1.3) * .34 - (1.2 if j in (-2, 1) and i * turned > -3 else 0)
                dot(grip, X + i, Y + j, SOOT[max(0, min(4, round(k)))])
    im.alpha_composite(Image.fromarray(grip))
    snow(im, p)
    return im


def cane(out, p):
    fx, fy, tx, ty, side = CANES[p]
    a, b = np.array([OX + fx * SC, OY + fy * SC]), np.array([OX + tx * SC, OY + ty * SC])
    d = (b - a) / np.hypot(*(b - a))
    across = np.array([-d[1], d[0]]) * side
    pts = [a + (b - a) * k / 90 for k in range(91)]
    r = 5.2
    mid = b + across * r
    ang = math.atan2(*(b - mid)[::-1])
    pts += [mid + r * np.array([math.cos(ang + side * k / 40 * math.pi * 1.12), math.sin(ang + side * k / 40 * math.pi * 1.12)]) for k in range(1, 41)]
    far, best = 0, {}
    last = pts[0]
    for q in pts:
        far += float(np.hypot(*(q - last)))
        last = q
        for Y in range(int(q[1]) - 3, int(q[1]) + 4):
            for X in range(int(q[0]) - 3, int(q[0]) + 4):
                u, v = X + .5 - q[0], Y + .5 - q[1]
                f = math.hypot(u, v)
                if f <= 2.3 and ((X, Y) not in best or best[X, Y][0] > f):
                    best[X, Y] = f, far, u + v, u
    for (X, Y), (f, s, lit, u) in best.items():
        k = 2.9 - lit * .55
        red = (s + u * 1.2) % 9 < 4.5
        dot(out, X, Y, RED[max(1, min(5, round(k + .4)))] if red else FUR[max(0, min(4, round(k + .4)))])


def snow(im, p):
    rnd = random.Random(37)
    for k in range(8):
        x, y, v = rnd.uniform(3, 77), rnd.uniform(4, 74), rnd.uniform(4, 7)
        X, Y = int(x + 2.4 * math.sin(p * 1.4 + k)) % 78 + 1, int((y + p * v) % 76) + 1
        for i, j in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)) if k % 3 == 0 else ((0, 0),):
            if 0 <= Y + j < CELL and not im.getpixel((X + i, Y + j))[3]:
                im.putpixel((X + i, Y + j), rgb("#ffffff" if (i, j) == (0, 0) else "#b8d4f8") + (255,))
