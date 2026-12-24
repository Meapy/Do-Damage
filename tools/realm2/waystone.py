"""The waystone (32 by 32: big.py), sealed and open, the pylon that marks its road and the circles
painted under it."""
import math

from .big import C, R, Fig, ell, poly
from .camp_scenery import fx, magic
from .solid import GOLD, GREY, TEAL, Kit

BLACK = "#0a0810"
STEEL = R("#12141c", "#282e3c", "#465064", "#6f7c94", "#a6b4c8", "#e8f0fa")
P_GOLD = R("#5a3408", "#a06a14", "#dca62c", "#ffe27a")
W_STONE = R("#15182a", "#2a3050", "#465080", "#6a78ac", "#98a8d4", "#d0dcf8")


def waystone(i, sealed):
    """A pointed stone in a split ring that turns round it; sealed, bound in chain, its light red."""
    f = Fig()
    lit = R("#5a1010", "#a02418", "#f05028", "#ffb070") if sealed else R("#0c5870", "#18a0b8", "#58ecf0", "#e8ffff")
    t = i / 4
    pulse = 0.5 + 0.5 * math.sin(2 * math.pi * t)
    # the ring's far half
    for k in range(48):
        a = math.pi + math.pi * k / 48
        if (k + i * 3) % 12 < 8:
            f.dots(P_GOLD[1], (16 + math.cos(a) * 12.5, 14 + math.sin(a) * 3.4))
    f.vol(ell(16, 28.4, 12.5, 3.4), W_STONE, round_=2, lift=-0.1, seam=BLACK)
    f.vol(ell(16, 26.6, 9.6, 2.7), W_STONE, round_=2, lift=0.06, seam=W_STONE[0])
    for k in range(12):
        a = k * math.pi / 6 + 0.2
        if math.sin(a) > -0.2:
            f.dots(lit[2 if (k + i) % 3 else 3], (16 + math.cos(a) * 10.8, 28.4 + math.sin(a) * 2.6))
    f.vol(poly([(11.6, 26), (12.4, 8), (16, 1.2), (19.6, 8), (20.4, 26)]), W_STONE, round_=3.2, seam=BLACK)
    f.line((16, 2), (16, 25), W_STONE[2])
    f.vol(poly([(11.6, 22.4), (20.4, 22.4), (20.4, 24.4), (11.6, 24.4)]), P_GOLD, round_=1).vol(poly([(12.2, 9), (19.8, 9), (19.8, 10.6), (12.2, 10.6)]), P_GOLD, round_=1)
    sign = [(15, 12), (16, 12), (14, 13), (17, 13), (14, 14), (17, 14), (15, 15), (16, 15), (15, 16), (16, 16), (13, 17), (15, 17), (16, 17), (18, 17), (14, 18), (17, 18), (15, 19), (16, 19), (15, 20), (16, 20)]
    for k, q in enumerate(sign):
        f.dots(lit[3] if (k // 4 + i) % 4 == 0 and not sealed else lit[2 if pulse > 0.3 else 1], q)
    f.glow(16, 15, 9, lit[2], int(50 + 60 * pulse))
    f.dots(lit[3], (16, 4), (16, 5), (15, 6), (16, 6)).dots(lit[2], (16, 3), (15, 7), (16, 7))
    for k in range(48):          # its near half
        a = math.pi * k / 48
        if (k + i * 3) % 12 < 8:
            x, y = 16 + math.cos(a) * 12.5, 14 + math.sin(a) * 3.4
            f.dots(P_GOLD[3], (x, y)).dots(P_GOLD[2], (x, y + 1))
            if (k + i * 3) % 12 == 3:
                f.dots(lit[3], (x, y - 1), (x, y))
    if sealed:
        for a, b in (((8, 25), (22, 7)), ((24, 25), (10, 7)), ((9, 18), (23, 18))):
            n = 11
            for k in range(n):
                x, y = a[0] + (b[0] - a[0]) * k / (n - 1), a[1] + (b[1] - a[1]) * k / (n - 1)
                f.dots(STEEL[4 if k % 2 else 2], (x, y), (x + (k % 2), y)).dots(STEEL[0], (x, y + 1))
        f.vol(poly([(13, 15), (19, 15), (19, 20.6), (13, 20.6)]), STEEL, round_=1.8, seam=BLACK).dots(lit[2], (15, 17), (16, 17), (15, 18), (16, 18), (16, 19)).dots(lit[3], (16, 17))
    else:
        for k in range(5):
            x, y = (4, 9, 24, 28, 20)[k], (20 - (i * 3 + k * 5) % 18)
            f.dots(lit[3 if k % 2 else 2], (x, y))
    return f


# ------------------------------------------------------------------------------------------------

def pylon():
    """A broken column of the road the waystones made, a splinter of their light still over it."""
    k = Kit()
    stone, gold, gem, moss = k.mat("stone", GREY), k.mat("glow", GOLD[1:4]), k.mat("glow", TEAL), k.mat("rock", GREY[:3])
    k.box(-0.42, -0.42, 0, 0.42, 0.42, 0.22, stone)
    k.turned(0, 0, [(0.34, 0.22), (0.27, 0.35), (0.25, 0.95), (0.3, 1.02), (0.3, 1.14), (0.25, 1.2), (0.22, 1.6, 0.03, 0), (0.1, 1.75, 0.06, 0)], [gold, stone, gold, gold, gold, stone, moss], 8)
    k.turned(0.03, 0, [(0, 1.95), (0.17, 2.22), (0, 2.65)], gem, 4, "Glow")
    for a in range(3):
        t = a * 2.1 + 0.5
        k.turned(0.03 + math.cos(t) * 0.34, math.sin(t) * 0.34, [(0, 2.05 + a * 0.1), (0.06, 2.15 + a * 0.1), (0, 2.28 + a * 0.1)], gem, 4, "Glow")
    return k, k.img


MODELS = {"R2 Waystone Pylon": (pylon, (0, 0, 0, 0), 0.3, fx("0x58ECF0", "0x1C9088", 5, 4, 0.7, 2.0, 0.8, 0.2, 0.7))}

FLOORS = {
    "R2 Waystone Circle": (magic(C("#58ecf0"), C("#123a5c"), 4.2, 6.0, 18, 8, 0), 2),
    "R2 Sealed Circle": (magic(C("#f05028"), C("#3a0c14"), 4.2, 6.0, 18, 8, 0), 2),
}
