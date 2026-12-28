"""Oryx the Ascended God, painted at four times the detail he had: silver plate bound with gold, a violet shield with the
sun on it, a staff whose crystal burns; and, as he transcends, the same all in gold with the light coming off him. His
cell is 80 pixels, he 64."""
import math

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.ground import cloud
from elder.drawn.lift import finer, rgb

from . import infernal
from .infernal import CELL, OX, OY, SC

NIGHT = ["#100c30", "#1e1850", "#332a78", "#5044a4", "#7c70d0"]
SILVER = ["#2a2c60", "#4c5494", "#7c8cc4", "#a8b8e4", "#d4e0fa", "#ffffff"]
GOLD = ["#50280c", "#8c4c10", "#cc8420", "#f4bc40", "#ffe88c", "#ffffff"]
SUN = ["#6c3408", "#a8641a", "#dc9c30", "#f8cc58", "#fff0a8", "#ffffff"]
IVORY = ["#a88448", "#d8b878", "#f4e0a8", "#fff4d4", "#ffffff", "#ffffff"]
AZURE = ["#ffffff", "#d8fbff", "#84e4ff", "#38a4f0", "#1c58b8", "#10306c"]
ROSE = ["#ffffff", "#f8e0ff", "#dca8ff", "#a468f0", "#6034b8", "#2c1468"]
VIOLET = ["#1c0a40", "#3c1c78", "#6434b0", "#9058dc", "#c89cff"]
SKY = ["#0c2060", "#1c48a4", "#2c7cd8", "#60b8f8", "#c0ecff"]
# what each colour of either form is: (material, how light)
PARTS = {
    "98aad8": ("plate", 1), "6870aa": ("plate", 0), "eef2fc": ("plate", 2), "281e56": ("dark", 0), "a8701a": ("gold", 0), "f0c040": ("gold", 1),
    "7c40c4": ("shield", 1), "401e70": ("shield", 0), "c4f0ff": ("gem", 1), "ffee96": ("gold", 2), "ffffff": ("gem", 2), "78e4ff": ("eye", 0), "6ec8f5": ("gem", 0),
    "e8b034": ("plate", 1), "aa701e": ("plate", 0), "ffe88c": ("plate", 2), "ffd66e": ("gold", 0), "fffae6": ("gold", 1),
    "78d2ff": ("shield", 1), "286ec8": ("shield", 0), "d6aaff": ("gem", 1), "96e2ff": ("light", 0),
}
SHADE = {"plate": 0, "gold": 1, "dark": 2}


def paint(risen):
    plate, trim, gem = (SUN, IVORY, ROSE) if risen else (SILVER, GOLD, AZURE)

    def one(src, p):
        src = src.crop((0, 0, 16, 16))
        s = src.load()
        parts = {}
        for y in range(16):
            for x in range(16):
                if s[x, y][3]:
                    k = PARTS["%02x%02x%02x" % s[x, y][:3]]
                    if k[0] != "light":
                        parts[x, y] = k
        # (white is his eyes in the one form, his staff's crystal in the other, and the tips of his horns)
        eyes = [q for q, k in parts.items() if k[0] == "eye"] or [q for q, k in parts.items() if k == ("gem", 2) and 5 <= q[0] <= 10 and 3 <= q[1] <= 6]
        ex, ey = sum(x for x, _ in eyes) / len(eyes), sum(y for _, y in eyes) / len(eyes)
        flat = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
        for (x, y), (m, r) in parts.items():
            if (x, y) in eyes:
                m, r = "plate", 0
            if m in ("gem", "shield") or x < 2 or m == "gold" and y < ey + 1 or x == 2 and m == "gold" or x > ex + 4 and m != "plate" and y < ey + 9:
                continue
            c = [0, 0, 0]
            c[SHADE[m]] = 80 + 80 * r
            flat.putpixel((x, y), tuple(c) + (255,))
        big = np.array(finer(finer(flat)))
        a = np.zeros((CELL, CELL, 4), np.uint8)
        a[OY:OY + 64, OX:OX + 64] = big
        out = np.zeros((CELL, CELL, 4), np.uint8)
        body = a[..., 3] > 0
        n = cloud(CELL, CELL, 61, 5)
        for m, ramp in (("plate", plate), ("gold", trim), ("dark", NIGHT)):
            v = a[..., SHADE[m]].astype(int)
            on = body & (v > 0)
            rank = (v - 80) // 80
            h = np.zeros((CELL, CELL))
            for r in range(3):
                h += (np.sqrt(np.minimum(ndimage.distance_transform_edt(on & (rank == r)), 5)) + r * .5) * (on & (rank == r))
            h = ndimage.gaussian_filter(h, .7)
            gy, gx = np.gradient(h)
            t = .3 + .19 * rank + .36 * np.clip(gx * .55 + gy * .85, -.75, 1) + (n - .5) * .07
            t += .22 * (on & ~np.roll(body, 1, 0)) - .16 * (on & ~np.roll(body, -1, 0)) - .1 * (on & ~np.roll(body, -1, 1))
            if m == "plate":                        # a line under each plate, and polish on it
                t -= .17 * (on & np.roll(on, -1, 0) & (np.roll(rank, -1, 0) < rank))
                yy, xx = np.mgrid[0:CELL, 0:CELL]
                t += .2 * ((xx - yy + 6 * p) % 34 < 2) * (rank > 0)
            if m == "gold":                         # beaded
                yy, xx = np.mgrid[0:CELL, 0:CELL]
                t += .16 * ((xx + yy) % 4 == 0) - .05
            ink = np.array([rgb(c) for c in ramp], float)
            i = np.clip((t * (len(ramp) - 1)).round(), 0, len(ramp) - 1).astype(int)
            out[on, :3] = ink[i][on]
            out[on, 3] = 255
        visor(out, ex, ey, plate, trim)
        jewel(out, ex, ey, gem)
        infernal.shield(out, ex, ey, CELL, p, iron=[(SKY if risen else VIOLET)[i] for i in (0, 0, 1)] + trim[2:5], fire=[trim[5], trim[5], trim[4], trim[3], trim[2]], art=SIGN)
        infernal.eyes_(out, eyes, ex, p, ["#ffffff", *gem[1:5], gem[5]] if not risen else ["#ffffff", "#ffffff", "#c0f4ff", "#58c0ff", "#2c70d0", "#8c5010"])
        infernal.horns(out, ex, ey, [trim[1], trim[2], trim[3], trim[4], trim[5], "#ffffff"])
        front = Image.fromarray(out)
        staff(front, src, parts, p, trim, gem)
        im = behind(front, ex, ey, p, trim, gem, risen)
        return im
    return one


SIGN = (".....o.....", ".o...o...o.", "..o.....o..", "....ooo....", "...ooooo...", "oo.ooooo.oo", "...ooooo...", "....ooo....", "..o.....o..", ".o...o...o.", ".....o.....", ".....o.....")


def visor(out, ex, ey, plate, trim):
    """The face of his helm: dark behind the slits, a gold ridge down the middle of it and a band over the brow."""
    cx, cy = OX + (ex + .5) * SC, OY + ey * SC
    for y in range(int(cy) - 3, int(cy) + 11):
        for x in range(int(cx) - 11, int(cx) + 11):
            u, v = (x + .5 - cx) / 10.4, (y - cy + 3) / 14
            if abs(u) > 1 - max(0, v - .45) * 1.1 or not out[y, x, 3]:
                continue
            c = NIGHT[0 if abs(u) < .8 else 1]
            if v < .1:
                c = trim[4 if u < .3 else 3]
            elif v < .2:
                c = trim[1]
            elif abs(x + .5 - cx) < 1.6:
                c = trim[4 if x + .5 < cx else 2] if v < .8 else trim[1]
            elif v > .62 and int(x - cx) % 3 == 0:
                c = plate[2]
            out[y, x, :3] = rgb(c)


def jewel(out, ex, ey, gem):
    """A stone at his breast, in a setting."""
    cx, cy = int(OX + (ex + .5) * SC), int(OY + (ey + 4.6) * SC)
    for j in range(-4, 5):
        for i in range(-4, 5):
            d = abs(i) + abs(j)
            if d <= 4 and out[cy + j, cx + i, 3]:
                out[cy + j, cx + i, :3] = rgb(GOLD[4 if i + j < 0 else 2] if d == 4 else gem[min(4, max(0, 2 + (i + j) // 2))] if d > 0 else "#ffffff")


def staff(im, src, parts, p, trim, gem):
    """Straight as a column, banded, a crystal burning in a claw of gold at its head."""
    top = min(y for (x, y), k in parts.items() if x < 3)
    X = OX + SC + 1
    y0, y1 = OY + top * SC, CELL - 1
    for y in range(y0 + 12, y1):
        band = (y - y0) % 14
        for i in range(-1, 3):
            t = (1, 4, 3, 1)[i + 1] if band not in (0, 1) else (2, 5, 4, 2)[i + 1]
            if i in (-1, 2) and band > 2:
                continue
            im.putpixel((X + i, y), rgb(trim[t]) + (255,))
    # the claw
    for i, j, t in ((-3, 11, 2), (-4, 9, 3), (-5, 7, 4), (-5, 6, 5), (-2, 12, 3), (3, 12, 2), (4, 11, 2), (5, 9, 2), (6, 7, 3), (6, 6, 4), (-1, 13, 4), (0, 13, 4), (1, 13, 3), (2, 13, 2),
                    (-2, 11, 4), (-1, 12, 5), (0, 12, 4), (1, 12, 3), (2, 12, 3), (-4, 8, 4), (5, 8, 3), (-3, 10, 3), (4, 10, 2), (-6, 14, 3), (7, 14, 2), (-5, 14, 4), (6, 14, 2), (-4, 14, 3), (5, 14, 2), (-3, 14, 2), (4, 14, 1), (-2, 14, 3), (3, 14, 2)):
        if 0 <= X + i < CELL and y0 + j < CELL:
            im.putpixel((X + i, y0 + j), rgb(trim[t]) + (255,))
    for j in range(-6, 12):                         # the crystal, four faces of it
        half = 3.9 * min(1, (j + 7) / 8, (12 - j) / 6)
        for i in range(-4, 6):
            u = i - .5
            if abs(u) <= half:
                k = (0 if u < -1 else 1 if u < 0 else 2 if u < 2 else 3) + (1 if j > 4 else 0)
                im.putpixel((X + i, y0 + j), rgb(gem[k]) + (255,))
    if p == 4:                                      # it goes off
        for n in range(1, 9):
            for i, j in ((n, 0), (-n, 0), (0, n), (0, -n), (n // 2, n // 2), (-(n // 2), n // 2), (n // 2, -(n // 2)), (-(n // 2), -(n // 2))):
                q = X + i, y0 + 2 + j
                if 0 <= q[0] < CELL and 0 <= q[1] < CELL:
                    im.putpixel(q, rgb("#ffffff" if n < 5 else gem[1] if n < 7 else gem[2]) + (255,))
    # his fist about it
    fist = [q for q, k in parts.items() if q[0] < 2 and k[0] == "plate"]
    if fist:
        ink = SILVER if parts[fist[0]] and "98aad8" in {"%02x%02x%02x" % src.getpixel(q)[:3] for q in parts} else SUN
        fy = OY + sum(y for _, y in fist) / len(fist) * SC + 2
        for j in range(-4, 5):
            for i in range(-5, 6):
                if (i / 5.2) ** 2 + (j / 4.4) ** 2 <= 1:
                    t = 4 - (i + j + 4) // 4 - (1 if j in (-1, 2) and i > -3 else 0)
                    im.putpixel((X + i, int(fy) + j), rgb(ink[max(0, min(5, t + 1))]) + (255,))


def behind(front, ex, ey, p, trim, gem, risen):
    """His halo, and the light he sheds."""
    out = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    cx, cy = OX + (ex + .5) * SC, OY + (ey - .3) * SC
    for y in range(CELL):
        for x in range(CELL):
            u, v = x + .5 - cx, y + .5 - cy
            r, a = math.hypot(u, v), math.atan2(v, u)
            n = 16
            ray = abs(((a + math.pi / 2) / (2 * math.pi) * n + .5) % 1 - .5) * 2       # 0 on a ray, 1 between two
            which = int(round((a + math.pi / 2) / (2 * math.pi) * n)) % 2
            reach = (24.5 if which else 28.5) + (2 if risen else 0) + math.sin(p * 1.6 + which * 3) * .7
            if v > -5:
                continue
            c = None
            if 18.2 <= r <= 20.6:
                c = trim[4 if u + v < 0 else 3] if r < 19.8 else trim[2]
            elif 20.6 < r <= reach and ray < .42 * (1 - (r - 20.6) / (reach - 20.4)) + .08:
                c = trim[5] if r < 22.5 else trim[4] if r < 25 else trim[3]
            elif 15.6 <= r < 16.6 and risen:
                c = gem[2]
            if c:
                out.putpixel((x, y), rgb(c) + (255,))
    if risen:                                       # light coming off the edge of him
        a = np.array(front)[..., 3] > 0
        near = ndimage.distance_transform_edt(~a)
        n = np.roll(cloud(CELL, CELL, 71, 8), -6 * p, 0)
        yy, xx = np.nonzero((near > 0) & (near < 1.5 + 5.5 * np.clip(n - .42, 0, 1)))
        for y, x in zip(yy, xx):
            if not out.getpixel((int(x), int(y)))[3]:
                k = near[y, x]
                out.putpixel((int(x), int(y)), rgb("#ffffff" if k < 1.2 else "#c8f4ff" if k < 2.2 else "#7cd4ff") + (255,))
    out.alpha_composite(front)
    rnd = __import__("random").Random(23)
    for k in range(10 if risen else 7):
        x, y, v = rnd.uniform(3, 77), rnd.uniform(4, 72), rnd.uniform(4, 8)
        X, Y = int(x + 2 * math.sin(p * 1.4 + k)), int((y - p * v) % 74)
        if not out.getpixel((X, Y))[3]:
            out.putpixel((X, Y), rgb(trim[4] if k % 3 else gem[1]) + (255,))
    return out
