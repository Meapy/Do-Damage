"""The colours the Crucible's smaller art shares (small.py), a set for each of its first five
floors, and a few helpers for drawing on the Black Between's canvas (the Ice Tomb's and the Duat's
art use them too). The champions themselves are drawn by first.py and upper.py."""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from black_between.bosses import R, poly_mask, ell_mask  # noqa: E402


def rect_mask(x0, y0, x1, y1):
    return {(x, y) for y in range(int(y0), int(y1) + 1) for x in range(int(x0), int(x1) + 1)}


def line(cv, x0, y0, x1, y1, c, a=255):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for i in range(n + 1):
        t = i / max(1, n)
        cv.px(round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t), c, a)


def thick(cv, x0, y0, x1, y1, w, ramp):
    """A shaded bar from (x0, y0) to (x1, y1), w pixels across."""
    a = math.atan2(y1 - y0, x1 - x0)
    nx, ny = -math.sin(a) * w / 2, math.cos(a) * w / 2
    cv.shade(poly_mask([(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)]), ramp)


def glow_ring(cv, x, y, r, c, a=90):
    for (gx, gy) in ell_mask(x, y, r + 1.2, r + 1.2) - ell_mask(x, y, r, r):
        cv.px(gx, gy, c, a)


# =================================================================================================
# Ferrogrim, the Iron Warden

IRON = R("#1c2029", "#3a414f", "#646e80", "#a4afc0")
IRON_DARK = R("#121419", "#242831", "#3c4250", "#5c6476")
EMBER = R("#8a2a06", "#d8600e", "#ff9a2a", "#ffe29a")


# =================================================================================================
# Nerissa, the Tidecaller

SCALE = R("#0a2a36", "#11505e", "#1a8288", "#46c2b4")
CORAL = R("#6a1430", "#b02a48", "#ec5a6a", "#ffa8a0")
GOLD = R("#5a3a0a", "#9a6a14", "#d8a428", "#ffe68a")
WAVE = R("#0a3a4a", "#12627a", "#2a9ab0", "#7ad8e0")


# =================================================================================================
# Pyrrhax, the Forge Tyrant

OBSIDIAN = R("#120c0e", "#261a1c", "#3e2a28", "#5e403a")
LAVA = R("#7a1606", "#e0400c", "#ff9a24", "#fff2a6")
ROCK = R("#1e1212", "#3e2622", "#62403a", "#8e6454")


# =================================================================================================
# Chronarch, the Hour Thief

BRASS = R("#3a220a", "#7a4e18", "#c08a30", "#f2d282")
STEEL = R("#1e2230", "#3c4458", "#6a7894", "#aab8d0")
DIAL = R("#8a8270", "#c8c0a8", "#ece6d2", "#ffffff")


def cog(cv, x, y, r, ramp, teeth=6, turn=0.0):
    m = ell_mask(x, y, r, r)
    for k in range(teeth):
        a = turn + k * 2 * math.pi / teeth
        m |= ell_mask(x + math.cos(a) * (r + 0.8), y + math.sin(a) * (r + 0.8), 0.9, 0.9)
    m -= ell_mask(x, y, max(0.6, r * 0.35), max(0.6, r * 0.35))
    cv.shade(m, ramp)


# =================================================================================================
# Vaelith, the Crucible Sovereign

PLATE = R("#4a4660", "#8e8aa6", "#d0ccdf", "#ffffff")
FLAME = R("#7a1a06", "#d8500e", "#ffa024", "#fff0a0")
VOID_FLAME = R("#24062e", "#5a0e7a", "#a828d8", "#f0a0ff")
SIGILS = ("#a4afc0", "#46c2b4", "#ff9a24", "#4af0ff")
