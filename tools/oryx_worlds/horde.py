"""The Mad God's own in the Inferno: his Minion in hell-forged plate, his Assassin wrapped in soot, the Knights of Doom
and the tree they come from."""
import math

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.ground import cloud
from elder.drawn.lift import CLEAR, OY, finer, rgb

from .court import EMBERS, EYE, INFERNAL, Courtier, burning

HELL = ("#1a0308", "#560a10", "#9e1a18", "#dc3c26", "#ff9660")
BRONZE = ("#120607", "#34120e", "#682a16", "#b45c1e", "#ffb04c")
SOOT = ("#08050a", "#1a1016", "#33202a", "#5c3a3c", "#a86c4c")


def renamed(src, fn):
    """`src` with every pixel the colour of what it's of: `fn(x in its own pose, y, colour)` -> a colour or None."""
    s = src.copy()
    d = s.load()
    for y in range(s.height):
        for x in range(s.width):
            if d[x, y][3]:
                q = fn(x, y, d[x, y][:3])
                if q:
                    d[x, y] = q + (d[x, y][3],)
    return s


# colours that stand for a material while a figure's put together
AS = {"horn": (1, 90, 1), "blade": (1, 1, 90), "mark": (90, 1, 90), "trim": (90, 90, 1), "dark": (1, 90, 90)}
OWN = {g: "%02x%02x%02x" % c for g, c in AS.items()}


def minion(src, p):
    red, hot = ("90121c", "a22123", "bd1b25", "ca2e2e", "bd1c26", "ca2f2f"), (rgb("#ca4349"), rgb("#d55a5a"))
    body = {rgb("#" + c) for c in red}
    eyes = [(x, y) for y in range(7) for x in range(src.width) if src.getpixel((x, y))[:3] in ((245, 216, 86), (245, 219, 86), (247, 219, 107), (247, 221, 107)) and src.getpixel((x, y))[3]]
    mid = sum(x for x, _ in eyes) / max(1, len(eyes))
    top = min((y for _, y in eyes), default=4)

    def what(x, y, c):
        if (x, y) in eyes:
            return EYE
        if c in hot:
            return AS["mark"] if x > mid + 2 and y > top + 1 else AS["blade"]
        if c in body and y <= top and abs(x - mid) > 3.2:
            return AS["horn"]
        q = "%02x%02x%02x" % c                      # (his blow's row is a shade lighter than his steps')
        return rgb("#90121c") if q == "a22123" else rgb("#bd1b25") if q in ("ca2e2e", "ca2f2f", "bd1c26") else rgb("#461d0d") if q in ("58240f", "58260f", "461d0e") else None
    groups = {"armour": "90121c bd1b25", "wood": "461d0d", "black": "000000", **{g: OWN[g] for g in ("horn", "blade", "mark")}}
    f = Courtier(renamed(src, what), p, "Minion", {**INFERNAL, "armour": HELL, "wood": BRONZE}, groups)
    f.edge("wood", "wood", .82)
    for x, y in f.of("armour"):                     # rivets, and gold at the joints of his plate
        under = f.kind.get((x, y + 1))
        if y > OY + 10 and under == "armour" and (x * 7 + y * 5) % 23 == 0:
            f.to((x, y), "gold", .8)
    face = f.of("mark")
    if face:                                        # the sign on his shield: horns, burning
        cx, cy = round(sum(x for x, _ in face) / len(face)), round(sum(y for _, y in face) / len(face))
        for x, y in face:
            f.to((x, y), "wood", .3)
        f.pool(cx, cy, 5, EMBERS[1], .5)
        for i, j, k in ((-2, -3, 3), (2, -3, 3), (-2, -2, 4), (2, -2, 4), (-1, -1, 3), (0, -1, 4), (1, -1, 3), (0, 0, 3), (0, 1, 3), (0, 2, 2), (0, 3, 1)):
            f.px(cx + i, cy + j, EMBERS[k])
    f.face()
    burning(f, 5)
    if f.strike:
        f.flash(*f.tip(-1), EMBERS[::-1], s=4, light=.25)
    return f.done()


def assassin(src, p):
    band = {}
    for y in range(6):
        row = [x for x in range(src.width) if src.getpixel((x, y))[3] and src.getpixel((x, y))[0] > 190]
        if len(row) >= 4 and not band:
            band = {(x, y) for x in row if x in row and (x - 1 in row or x + 1 in row)}
    red = [(x, y) for y in range(src.height) for x in range(src.width) if src.getpixel((x, y))[:3] == (152, 0, 2) and src.getpixel((x, y))[3]]

    def what(x, y, c):
        if (x, y) in red:
            return EYE
        if (x, y) in band:
            return AS["trim"]
        return AS["blade"] if c[0] > 140 else None
    f = Courtier(renamed(src, what), p, "Assassin", {**INFERNAL, "cloth": SOOT, "trim": ("#5c0c0a", "#a01c10", "#e04420", "#ff8c3c", "#ffd890")},
                 {"cloth": "000000 2b2b2b 3d3d3d", "blade": OWN["blade"], "trim": OWN["trim"]})
    if band:                                        # the ends of his band stream out behind him
        x0, y0 = min(band)
        X, Y = f.at(x0, y0)
        for j, (dy, n) in enumerate(((0, 8), (2, 6))):
            for i in range(1, n):
                y = Y + dy + round(math.sin(i * .8 + p * 1.7 + j) * 1.1 + i * .25)
                for k in (0, 1):
                    if 0 <= X - i and (X - i, y + k) not in f.kind and i + k < n:
                        f.back.putpixel((X - i, y + k), rgb(f.inks["trim"][max(0, 3 - k - i // 3)]) + (255,))
    f.edge("blade", "blade", 1)
    f.face()
    f.motes(4, EMBERS[::-1], seed=8, box=(6, 12, 42, 44), big=.1)
    if f.p == 3:
        f.spark(*f.tip(), 2, EMBERS[::-1])
    if f.strike:
        f.flash(*f.tip(), EMBERS[::-1], s=4, light=.25)
    return f.done()


DREAD = ("#07070c", "#191a26", "#323548", "#5c6078", "#a0a4bc")
BLOODY = ("#3c0206", "#a00c18", "#f42c30", "#ff8c70", "#fff0e0")


def knight(src, p):
    """Eight pixels of it once: drawn four times as fine."""
    src = src.crop((0, 0, 8, 8))
    eye = [(x, y) for y in range(8) for x in range(8) if src.getpixel((x, y))[:3] == (162, 33, 35) and src.getpixel((x, y))[3]]
    s = renamed(src, lambda x, y, c: (0, 0, 0) if (x, y) in eye else AS["blade"] if c[0] > 190 and x > 6 else AS["mark"] if c[0] > 190 and y > 2 else AS["horn"] if c[0] > 190 else None)
    for x, y in ((1, 6), (5, 6)):                   # legs, which it hadn't the room for
        if not s.getpixel((x, y))[3]:
            s.putpixel((x, y), rgb("#171717") + (255,))
    s = finer(s)
    for x, y in ((2, 0), (11, 0)):                  # its horns come to points
        s.putpixel((x, y), CLEAR)
    for x, y in eye:
        s.putpixel((2 * x + (x < 4), 2 * y), EYE + (255,))
    f = Courtier(s, p, "Knight", {**INFERNAL, "armour": DREAD, "horn": ("#241c20", "#5c4c48", "#a08c78", "#dcccae", "#fffcf0"),
                                  "blade": ("#2c3044", "#6c7490", "#aab4cc", "#e4ecfc", "#ffffff"), "mark": BLOODY, "eye": BLOODY, "light": BLOODY},
                 {"armour": "171717 23282a", "black": "000000", **{g: OWN[g] for g in ("horn", "blade", "mark")}})
    f.edge("armour", "armour", .95)
    f.face()
    f.flames(("#4c4660", "#343048", "#221f32", "#15131f", "#0c0a12"), h=4, seed=3, sides=0, foot=40, gaps=.4, open_=True)
    if f.strike:
        f.flash(*f.tip(), BLOODY[::-1], s=4)
    return f.done()


BARK = ["#0a0709", "#1a1216", "#2e2026", "#4a343a", "#725054", "#a4787a"]


def tree(src, p):
    """The Tree of Doom: twisted bark, a face in it, and what it feeds on lighting it from inside."""
    red = {(x, y): src.getpixel((x, y))[0] for y in range(16) for x in range(16) if src.getpixel((x, y))[3] and src.getpixel((x, y))[0] > src.getpixel((x, y))[1] + 30}
    big = np.zeros((64, 64), bool)
    y, x = np.mgrid[0:64, 0:64]

    def limb(points, r0, r1):
        """A branch or a root: through these points, thick to thin, never quite straight."""
        q = np.array(points, float)
        steps = 40 * (len(q) - 1)
        for k in range(steps + 1):
            u = k / 40
            i = min(len(q) - 2, int(u))
            f = u - i
            a_, b_, c_, d_ = q[max(0, i - 1)], q[i], q[i + 1], q[min(len(q) - 1, i + 2)]
            at = .5 * (2 * b_ + (c_ - a_) * f + (2 * a_ - 5 * b_ + 4 * c_ - d_) * f * f + (3 * b_ - a_ - 3 * c_ + d_) * f ** 3)
            big[np.hypot(x + .5 - at[0], y + .5 - at[1]) <= r0 + (r1 - r0) * (k / steps) ** .8] = True
    limb([(33, 63), (31, 50), (34, 38), (32, 26), (33, 16)], 9.5, 4.5)
    limb([(30, 32), (20, 25), (12, 27), (4, 20), (3, 13)], 4.2, .7)
    limb([(12, 27), (7, 30), (2, 29)], 1.8, .6)
    limb([(31, 22), (24, 15), (20, 6), (21, 1)], 3.4, .6)
    limb([(22, 11), (14, 11), (10, 6)], 1.7, .5)
    limb([(33, 20), (36, 11), (42, 6), (42, 1)], 3.2, .6)
    limb([(39, 8), (47, 10), (51, 4)], 1.6, .5)
    limb([(36, 30), (46, 25), (54, 26), (59, 18), (57, 12)], 4, .6)
    limb([(54, 26), (58, 32), (57, 41), (60, 46)], 1.8, .5)
    for q, r in (([(28, 54), (18, 58), (8, 62)], 4.5), ([(38, 54), (47, 57), (56, 62)], 4.5), ([(31, 58), (24, 62), (19, 63)], 3.5), ([(36, 57), (42, 62), (46, 63)], 3.5)):
        limb(q, r, 1)
    d = ndimage.gaussian_filter(np.minimum(ndimage.distance_transform_edt(big), 7), .7)
    gy, gx = np.gradient(d)
    grain = np.sin(x * 1.25 + 2.4 * np.sin(y * .13) + cloud(64, 64, 5, 12) * 9)
    t = .34 + .3 * np.clip(gx * .6 + gy * .8, -.8, 1) + .13 * grain * (d > 1) + .16 * (big & ~np.roll(big, 1, 0)) + .1 * (cloud(64, 64, 6, 6) - .5)
    ink = np.array([rgb(c) for c in BARK], float)
    out = np.zeros((64, 64, 4), np.uint8)
    i = np.clip((t * 5.4).round(), 0, 5).astype(int)
    out[big, :3] = ink[i][big]
    out[big, 3] = 255
    im = Image.fromarray(out)
    eyes = sorted((x, y) for (x, y), v in red.items() if v > 100)
    glow = np.zeros((64, 64))
    for x, y in eyes:
        glow[y * 4 + 6, x * 4 + 2] = 1
    glow[61, 27:41:6] = .3
    glow = ndimage.gaussian_filter(glow, 4)
    glow = glow / glow.max() * .62 * big
    a = np.array(im).astype(float)
    for ch, v in enumerate((210, 26, 24)):
        a[..., ch] = np.minimum(255, a[..., ch] + glow * v)
    im = Image.fromarray(a.astype(np.uint8))

    def px(x, y, k):
        if 0 <= x < 64 and 0 <= y < 64:
            im.putpixel((x, y), rgb(BLOODY[k]) + (255,))
    for n, (x, y) in enumerate(eyes):               # slanted eyes
        s = -1 if n == 0 else 1
        for i, j, k in ((0, -1, 1), (0, 0, 2), (1, 0, 2), (0, 1, 2), (1, 1, 4), (2, 1, 3), (3, 1, 1), (1, 2, 2), (2, 2, 4), (3, 2, 2), (2, 3, 2), (3, 3, 1)):
            px(x * 4 + (i if s < 0 else 3 - i), y * 4 + j - 1, k)
    if len(eyes) == 2:                              # a jagged mouth under them
        cx, cy = 2 * (eyes[0][0] + eyes[1][0]) + 2, eyes[0][1] * 4 + 8
        for i in range(-7, 8):
            j = cy + (2 if i % 4 in (1, 2) else 0) - abs(i) // 4
            for k in range(3):
                px(cx + i, j + k, 3 if k == 1 and abs(i) < 5 else 1)
    for x, y, k in ((3, 15, 2), (10, 9, 2), (21, 5, 1), (42, 4, 2), (51, 7, 2), (57, 15, 1), (60, 47, 2), (3, 31, 2)):   # and its fruit
        px(x, y, k)
        px(x, y + 1, max(0, k - 1))
    return im
