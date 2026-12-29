"""Oryx the Mad God 4, painted at four times the detail he had: crust over melt, each plate of it rounded and lit from
above, the fire showing where two meet, and what were blocks of orange about him burning. His cell is 80 pixels, he 64."""
import math

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.ground import cloud
from elder.drawn.lift import finer, rgb

CELL, OX, OY, SC = 80, 8, 16, 4
CRUST = ["#0b0204", "#220807", "#43130e", "#6e2618", "#a34826", "#e08a40", "#ffd08c"]
FIRE = ["#fffdf0", "#fff29c", "#ffcb3c", "#ff8a1e", "#e8440f", "#a01a0c", "#52090a"]
HORN = ["#3c0c08", "#8c2c10", "#d8641c", "#ffa834", "#ffe890", "#ffffff"]
IRON = ["#160808", "#3a1612", "#6c3020", "#a85a2c", "#f0a03c", "#ffe080"]
PLATES = {(0x1e, 0, 0): 0, (0x3a, 0x0c, 0x0b): 1, (0x49, 0x16, 0x15): 2}
HORNS = {rgb("#ff9628"), rgb("#ffd66e")}
EYES = rgb("#ff6737")


def paint(src, p):
    w = CELL * (src.width // 16)
    s = src.load()
    kind = {}
    for y in range(16):
        for x in range(src.width):
            c = s[x, y]
            if not c[3]:
                continue
            c = c[:3]
            kind[x, y] = ("p%d" % PLATES[c] if c in PLATES else "horn" if c in HORNS and y < 6 else "eye" if c == EYES and 2 <= y <= 6 else
                          "ember" if c == rgb("#d64616") else "fire")
    eyes = [q for q, k in kind.items() if k == "eye"]
    ex, ey = sum(x for x, _ in eyes) / max(1, len(eyes)), sum(y for _, y in eyes) / max(1, len(eyes))
    # the sign on his shield is fire set in it, not beside it
    sign = {q for q, k in kind.items() if k in ("fire", "ember") and abs(q[0] - ex - 5.6) < 1.8 and ey + 2.5 < q[1] < ey + 9 and
            sum(kind.get((q[0] + i, q[1] + j), "").startswith("p") or kind.get((q[0] + i, q[1] + j)) in ("fire", "ember") for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))) == 4}
    kind = {q: k for q, k in kind.items() if k != "horn"}     # his horns are drawn whole, over the fire
    code = {"p0": (30, 0, 0), "p1": (110, 0, 0), "p2": (190, 0, 0), "fire": (0, 0, 200)}
    flat = Image.new("RGBA", src.size, (0, 0, 0, 0))
    for q, k in kind.items():
        flat.putpixel(q, code[k if k in code and q not in sign else "p2" if q in sign else "p1" if k == "ember" else "p0"] + (255,))
    big = np.array(finer(finer(flat)))
    a = np.zeros((CELL, w, 4), np.uint8)
    h_, w_ = min(big.shape[0], CELL - OY), min(big.shape[1], w - OX)
    a[OY:OY + h_, OX:OX + w_] = big[:h_, :w_]
    on = a[..., 3] > 0
    fire = on & (a[..., 2] > 100)
    body = on & ~fire
    rank = np.where(body, (a[..., 0] > 60).astype(int) + (a[..., 0] > 150), -1)
    n1 = np.tile(cloud(CELL, CELL, 41, 10), (1, w // CELL))
    n2 = np.tile(cloud(CELL, CELL, 42, 5), (1, w // CELL))
    out = np.zeros((CELL, w, 4), np.uint8)

    def ink(ramp, t):
        c = np.array([rgb(v) for v in ramp], float)
        t = np.round(np.clip(t, 0, 1) * (len(ramp) - 1) * 2) / 2
        i = np.minimum(len(ramp) - 2, t.astype(int))
        return (c[i] + (c[i + 1] - c[i]) * (t - i)[..., None]).round()

    def lay(m, rgbs):
        out[m] = np.dstack([rgbs, np.full(m.shape, 255.0)])[m].astype(np.uint8)
    # crust: every plate domed
    h = np.zeros((CELL, w))
    for r in (1, 2):
        m = rank == r
        h += np.sqrt(np.minimum(ndimage.distance_transform_edt(m), 5)) * m
    deep = rank == 0
    h += .35 * deep
    h = ndimage.gaussian_filter(h, .7)
    gy, gx = np.gradient(h)
    t = .25 + .115 * rank + .42 * np.clip(gx * .55 + gy * .85, -.7, 1) + (n2 - .5) * .2
    full = ndimage.distance_transform_edt(on)
    up = body & ~np.roll(on, 1, 0)
    t += .2 * up - .1 * (body & ~np.roll(on, -1, 0))
    lay(body, ink(CRUST, t))
    # melt in the cracks of him, never on his face
    n3 = np.tile(cloud(CELL, CELL, 47, 9), (1, w // CELL))
    heat = .5 + .5 * np.sin(n2 * 9 + p * 1.3)
    yy, xx = np.mgrid[0:CELL, 0:w]
    face = np.hypot((xx - OX - (ex + .5) * SC) / 12, (yy - OY - (ey + .5) * SC) / 13) < 1
    far = np.abs(n3 - .5) / (np.hypot(*np.gradient(n3)) + .004)      # pixels to the nearest crack
    hot = body & ~face & (far < .62) & (full > 3) & (n1 > .36)
    near = ndimage.gaussian_filter(hot.astype(float), 1.6)
    glowed = body & ~hot
    for c, k in ((0, 1.0), (1, .34), (2, .06)):
        out[..., c][glowed] = np.minimum(255, out[..., c][glowed] + (near * 330 * k)[glowed]).astype(np.uint8)
    lay(hot, ink(FIRE, .78 - .55 * heat))
    shield(out, ex, ey, w, p)
    eyes_(out, eyes, ex, p)
    horns(out, ex, ey)
    im = Image.fromarray(out)
    back = burn(fire, w, p, n1, on)
    if p == 4:                                      # what he throws is in front of him
        belly = fire.copy()
        belly[:OY + 30] = False
        belly[:, :OX + 14] = False
        belly[:, OX + 50:] = False
        im.alpha_composite(Image.fromarray(burn(belly, w, p, n1, on)))
        fire &= ~belly
        back = burn(fire, w, p, n1, on)
    under = Image.fromarray(back)
    under.alpha_composite(im)
    sparks(under, p, w)
    return under


def burn(m, w, p, noise, on):
    """Fire where `m` is, but shaped as fire: each patch a clump of tongues, round at the foot and drawn to points,
    that lean and stretch from pose to pose."""
    out = np.zeros((CELL, w, 4), np.uint8)
    lab, n = ndimage.label(ndimage.binary_dilation(m))
    y, x = np.mgrid[0:CELL, 0:w].astype(float)
    x, y = x + .5, y + .5
    ink = np.array([rgb(q) for q in FIRE], float)
    for k in range(1, n + 1):
        blob = m & (lab == k)
        if blob.sum() < 12:
            continue
        ys, xs = np.nonzero(blob)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        half, tall = (x1 - x0) / 2, y1 - y0
        # the heart of it: a drop in the lower part of the patch
        mid, low = (x0 + x1) / 2, y1 - min(half, tall * .5)
        far = np.hypot((x - mid) / max(half * .92, 1), (y - low) / np.where(y > low, min(half, tall * .5), tall * .46))
        v = np.clip(1 - far, 0, 1) ** .8 * .86
        count = max(2, round(half / 3.2))
        for j in range(count):
            u = (j + .5) / count * 2 - 1
            cx = (x0 + x1) / 2 + u * half * .74
            col = blob[:, max(0, min(w - 1, int(cx)))]
            foot = (np.nonzero(col)[0].max() + 1) if col.any() else y1
            beat = math.sin(p * 1.9 + j * 2.3 + k)
            high = (tall * .78 + 10 + 5 * beat) * (1 - .38 * abs(u) ** 1.5)
            r = 2.6 + half * .2
            s = (foot - y) / high                   # 0 at its foot, 1 at its point
            lean = cx + u * 2.2 * s + np.sin(s * 5.2 + p * 1.6 + j * 1.7) * 2.1 * s
            wide = r * np.where(s < .22, np.sqrt(np.clip(1 - ((s - .22) / .36) ** 2, 0, 1)), np.clip(1 - (s - .22) / .78, 0, 1) ** .8)
            one = np.clip(1 - np.abs(x - lean) / np.maximum(wide, .01), 0, 1) * np.clip(1.25 - s, 0, 1) * (wide > .35)
            v = np.maximum(v, one * .8 + .11 * (one > 0))
        rise = np.roll(noise, (-7 * p, 3 * k), (0, 1))
        shown = v > .1
        up = np.clip((y1 - y) / (tall + 6), 0, 1.2)      # it cools as it rises
        t = np.clip(v * 1.12 + (rise - .5) * .55 - .34 * up ** 1.5, 0, 1)
        i = np.clip(((1 - t) * 6.4).round(), 0, 6).astype(int)
        i = np.where((i == 6) & (rise > .5), 5, i)
        out[shown, :3] = ink[i][shown]
        out[shown, 3] = 255
    return out


HORNED = ("o.........o", "oo.......oo", "ooo.....ooo", ".ooo...ooo.", "..ooooooo..", "..oo...oo..", "..o.....o..", "..o.....o..", "..oo...oo..", "...ooooo...", "....ooo....", ".....o.....")


def shield(out, ex, ey, w, p, iron=IRON, fire=FIRE, art=HORNED):
    """Black iron bound with bronze, Oryx's horned sign burning on it."""
    cx, cy = OX + (ex + 6.0) * SC, OY + (ey + 5.4) * SC
    y, x = np.mgrid[0:CELL, 0:w]
    u, v = (x + .5 - cx) / 10.5, (y + .5 - cy) / 16.5
    if cx + 12 > w:
        return
    r = (np.abs(u) ** 3 + np.where(v < 0, np.abs(v) ** 6, np.abs(v) ** 2.2))
    m = r <= 1
    edge = m & ~(ndimage.binary_erosion(m, iterations=2))
    inner = m & ~edge
    c = np.array([rgb(q) for q in iron], float)
    for (yy, xx) in zip(*np.nonzero(m)):
        a, b = u[yy, xx], v[yy, xx]
        if edge[yy, xx]:
            out_ = not (m[yy - 1, xx] and m[yy, xx - 1]) if yy and xx else True
            k = 4 if out_ and (a < 0 or b < -.5) else 3 if a < .3 else 2
            if (xx * 3 + yy * 5) % 17 == 0:
                k = 5
        else:
            t = 1.5 - a * .8 - b * .35
            k = max(0, min(2, round(t)))
        out[yy, xx] = tuple(c[k]) + (255,)
    # inside its rim a dark line, then the sign: horns over a ring
    line = inner & ~ndimage.binary_erosion(inner)
    out[line, :3] = rgb(iron[0])
    glow = np.zeros((CELL, w))
    on = []
    for j, row in enumerate(art):
        for i, ch in enumerate(row):
            if ch == "o":
                X, Y = int(cx) - 5 + i, int(cy) - 6 + j
                on.append((X, Y, j))
                glow[Y, X] = 1
    glow = ndimage.gaussian_filter(glow, 2) * m
    for ch, k in enumerate(v * .9 for v in rgb(fire[3])) if fire is not FIRE else ((0, 230), (1, 80), (2, 14)):
        out[..., ch] = np.minimum(255, out[..., ch] + glow * k).astype(np.uint8)
    for X, Y, j in on:
        k = 1 if (X + Y + p) % 5 == 0 else 2 if j < 6 else 3
        out[Y, X, :3] = rgb(fire[k])


def horns(out, ex, ey, ramp=HORN):
    """A bull's: out from the temples, round and up to a white-hot point, ringed all the way."""
    cx, cy = OX + (ex + .5) * SC, OY + (ey - 1.7) * SC
    for s in (-1, 1):
        a, b, c, d = (10, 1.5), (19.5, 3), (23, -6), (17, -16)
        dots = {}
        for k in range(61):
            t = k / 60
            q = [(1 - t) ** 3 * a[i] + 3 * t * (1 - t) ** 2 * b[i] + 3 * t * t * (1 - t) * c[i] + t ** 3 * d[i] for i in (0, 1)]
            r = 3.5 * (1 - t) ** .75 + .45
            for y in range(int(q[1] - r) - 1, int(q[1] + r) + 2):
                for x in range(int(q[0] - r) - 1, int(q[0] + r) + 2):
                    f = math.hypot(x + .5 - q[0], y + .5 - q[1]) / r
                    if f <= 1 and ((x, y) not in dots or dots[x, y][0] > f):
                        dots[x, y] = (f, t, (x + .5 - q[0]) / r, (y + .5 - q[1]) / r)
        for (x, y), (f, t, u, v) in dots.items():
            X, Y = int(cx + s * x - (s < 0)), int(cy + y)
            if not (0 <= X < out.shape[1] and 0 <= Y < CELL):
                continue
            lit = .5 - .34 * (u * s * .5 + v * .85) - .15 * (f > .75)
            ring = (t * 9 + u * s * .1) % 1 < .2
            hot = max(0, t - .58) / .42
            k = lit * .62 + hot * .75 - .16 * ring * (1 - hot)
            edge = any((x + i, y + j) not in dots for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge and v > 0 and t < .8:
                k -= .2
            out[Y, X] = rgb(ramp[max(0, min(5, round(k * 5)))]) + (255,)


def eyes_(out, eyes, ex, p, fire=FIRE):
    """Slanted, white hot, fire drawn up off their corners."""
    for x, y in eyes:
        X, Y = OX + x * SC, OY + y * SC
        s = -1 if x < ex else 1
        for i, j, k in ((0, 0, 4), (1, 0, 4), (2, 1, 4), (3, 1, 5), (0, 1, 2), (1, 1, 1), (0, 2, 3), (1, 2, 1), (2, 2, 0), (3, 2, 2), (1, 3, 3), (2, 3, 2), (3, 3, 4), (-1, -1, 4), (-1, 0, 5), (-2, -2 - p % 2, 5)):
            a = X + (i if s < 0 else 3 - i)
            if 0 <= a < out.shape[1] and 0 <= Y + j < CELL:
                out[Y + j, a] = rgb(fire[k]) + (255,)


def sparks(im, p, w):
    rnd = __import__("random").Random(11)
    for k in range(9):
        x, y, v = rnd.uniform(4, 76), rnd.uniform(6, 60), rnd.uniform(5, 9)
        X, Y = int(x + 2 * math.sin(p * 1.4 + k)), int((y - p * v) % 62)
        if im.getpixel((X, Y))[3] == 0:
            im.putpixel((X, Y), rgb(FIRE[2 + k % 3]) + (255,))
            if k % 3 == 0 and X + 1 < w:
                im.putpixel((X + 1, Y), rgb(FIRE[4]) + (255,))
