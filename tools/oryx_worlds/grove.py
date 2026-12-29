"""What grows, stands and floats in the Elysium, at four times the detail: its palms, its marble columns and its clouds."""
import math
import random

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.ground import cloud as noise
from elder.drawn.lift import rgb

BARK = ("#3c1c0c", "#6c381a", "#a0602c", "#cc9048", "#f0c880")
LEAF = ("#0c3420", "#17603a", "#2c9048", "#64c050", "#c4ec78")
MARBLE = ("#4c5488", "#7c86b8", "#acb8dc", "#d4def4", "#f4f8ff", "#ffffff")
GOLD = ("#6c3808", "#b06c14", "#e8ac34", "#ffdc74", "#fffbe0")
PUFF = ("#7c94cc", "#a0b8e4", "#c4d8f4", "#e0ecfc", "#f4faff", "#ffffff")


def bend(a, b, c, t):
    return tuple((1 - t) ** 2 * p + 2 * t * (1 - t) * q + t * t * r for p, q, r in zip(a, b, c))


def palm(src, k):
    """A ringed trunk leaning its own way, and a head of fronds, the far ones dark, with the fruit under them."""
    out = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    rnd = random.Random(90 + k)

    def px(x, y, c):
        if 0 <= x < 32 and 0 <= y < 32:
            out.putpixel((int(x), int(y)), rgb(c) + (255,))
    foot, top = [((12, 31), (20, 11)), ((18, 31), (15, 9)), ((21, 31), (12, 12))][k % 3]
    knee = (foot[0] + (1 if k % 3 == 2 else -1), (foot[1] + top[1]) / 2 + 1)

    def frond(a, long, drop, ramp):
        tip = top[0] + long * math.cos(a), top[1] + long * math.sin(a) * .7 + drop
        mid = top[0] + long * .55 * math.cos(a), top[1] + long * .75 * math.sin(a) - 4.5
        for i in range(25):
            t = i / 24
            x, y = bend(top, mid, tip, t)
            n = round(3.4 * math.sin(math.pi * min(1, t * .85 + .18)))
            for j in range(n + 1):                  # its leaflets hang
                px(x, y + j, ramp[1 if j == n else 2 if j else 3] if (i + j) % 3 or j == 0 else ramp[0])
            px(x, y, ramp[4 if .25 < t < .75 and math.sin(a) < .3 else 3])
    dark = (LEAF[0], LEAF[0], LEAF[1], LEAF[1], LEAF[2])
    for a in (-2.2, -.9, -1.6):
        frond(a, 9, 1, dark)
    for i in range(60):
        t = i / 59
        x, y = bend(foot, knee, top, t)
        w = 2.5 - .8 * t + (1.2 if t < .06 else 0)
        for u in range(-3, 4):
            if abs(u) <= w:
                s = 3 - round((u + w) / (2 * w) * 2.6)
                px(x + u, y, BARK[max(0, min(4, s + (1 if int(y) % 3 == 0 else 0) - (1 if int(y) % 3 == 1 else 0)))])
    for i, j in ((-2, 2), (1, 3), (2, 1)):
        px(top[0] + i, top[1] + j, "#a0602c")
        px(top[0] + i + 1, top[1] + j, "#6c381a")
        px(top[0] + i, top[1] + j + 1, "#6c381a")
        px(top[0] + i + 1, top[1] + j + 1, "#3c1c0c")
    for a, long, drop in ((math.pi - .1, 12, 7), (.1, 12, 7), (math.pi + .6, 11, 1), (-.6, 11, 1), (math.pi - .8, 9, 8), (.8, 9, 8)):
        frond(a + rnd.uniform(-.12, .12), long + rnd.uniform(-1, 1), drop, LEAF)
    return out


def pillar(src, k):
    """A fluted column with gold about its neck and its foot; the last of them is broken."""
    out = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    broken = k == 3
    n = noise(64, 64, 80 + k, 14)
    ridge = np.abs(n - .5) / (np.hypot(*np.gradient(n)) + .004)
    rnd = random.Random(k)
    lip = [24 + round(7 * math.sin(x * .33 + 1) + 3 * math.sin(x * 1.1)) for x in range(64)]

    def slab(x0, x1, y0, y1, ramp, lift=0.0):
        for y in range(y0, y1):
            for x in range(x0, x1):
                u = (x + .5 - x0) / (x1 - x0)
                t = .82 - .62 * abs(u - .3) ** 1.1 + lift + (.16 if y == y0 else -.22 if y == y1 - 1 else 0)
                out.putpixel((x, y), rgb(ramp[max(0, min(len(ramp) - 1, round(t * (len(ramp) - 1))))]) + (255,))
    slab(20, 44, 59, 64, MARBLE, -.05)
    slab(22, 42, 56, 59, MARBLE, .1)
    slab(23, 41, 53, 56, GOLD)
    for y in range(9 if not broken else 0, 53):
        half = 8 - .7 * (53 - y) / 44
        for x in range(23, 41):
            u = (x + .5 - 32) / half
            if abs(u) > 1 or broken and y < lip[x]:
                continue
            a = math.asin(max(-1, min(1, u)))
            flute = math.cos(a * 10.5)
            t = .74 - .5 * abs(u + .35) ** 1.2 + .17 * flute
            if ridge[y, x] < .5 and n[y, x] == n[y, x] and (k in (1, 3) or y > 36):
                t -= .22                            # a vein, or a crack
            if broken and y < lip[x] + 2:
                t += .3
            out.putpixel((x, y), rgb(MARBLE[max(0, min(5, round(t * 5)))]) + (255,))
    if broken:
        for x, y, r in ((14, 60, 3), (48, 61, 2), (46, 57, 1)):
            for j in range(-r, r + 1):
                for i in range(-r, r + 1):
                    if abs(i) + abs(j) <= r + 1 and y + j < 64:
                        out.putpixel((x + i, y + j), rgb(MARBLE[max(0, min(5, 3 - (i + j) // 2))]) + (255,))
        return out
    slab(24, 40, 7, 10, GOLD)
    slab(22, 42, 3, 7, MARBLE, .12)
    slab(20, 44, 0, 3, MARBLE, .05)
    for s in (-1, 1):                               # the scrolls at its head
        for i, j, t in ((0, 0, 5), (1, 0, 4), (2, 1, 3), (2, 2, 2), (1, 3, 1), (0, 3, 2), (-1, 2, 3), (-1, 1, 5), (0, 1, 1), (1, 2, 4), (0, 2, 3), (1, 1, 2)):
            out.putpixel((32 + s * 11 + (i if s > 0 else -i) - (s < 0), 4 + j), rgb(GOLD[min(4, t)] if t in (1,) else MARBLE[t]) + (255,))
    if k == 2:                                      # ivy up one of them
        for i in range(46):
            y = 55 - i
            x = 32 + 6.5 * math.sin(i * .28)
            if math.cos(i * .28) > -.35:
                out.putpixel((int(x), y), rgb(LEAF[1]) + (255,))
                if i % 3 == 0:
                    for a, b, c in ((1, 0, 3), (1, -1, 4), (2, 0, 2), (-1, 0, 2), (-1, 1, 3)):
                        out.putpixel((int(x) + a, y + b), rgb(LEAF[c]) + (255,))
    return out


def cloud(src, k):
    """Heaped up, lit from above, flat and blue underneath."""
    puffs = [(32, 25, 13), (19, 33, 10), (45, 32, 11), (10, 41, 7.5), (55, 41, 7.5), (27, 38, 11), (39, 39, 11), (24, 22, 7), (42, 21, 6.5)]
    y, x = np.mgrid[0:64, 0:64] + .5
    h = np.zeros((64, 64))
    light = np.zeros((64, 64))
    for cx, cy, r in sorted(puffs, key=lambda q: q[1]):
        d = np.hypot(x - cx, y - cy) / r
        on = d < 1
        t = .66 - .46 * ((x - cx) * .45 + (y - cy) * .9) / r
        light[on] = t[on]
        h[on] = 1
    base = (y < 49 - 1.2 * np.cos(x * .5)) & (h > 0)
    light -= np.clip((y - 34) / 26, 0, 1) * .62
    light += (noise(64, 64, 91, 7) - .5) * .16
    light -= .12 * (base & ~np.roll(base, -1, 0))
    i = np.clip((light * 5.6).round(), 0, 5).astype(int)
    ink = np.array([rgb(c) for c in PUFF], np.uint8)
    out = np.zeros((64, 64, 4), np.uint8)
    i = ndimage.median_filter(i, 3)
    out[base, :3] = ink[i][base]
    out[base, 3] = 255
    return Image.fromarray(out)
