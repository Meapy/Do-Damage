"""The Duat's white-bag gear at 16x16 (tools/build_duat.py puts the icons and shots on duat16x16;
the client draws a 16x16 item at half size, as big as an 8x8 one, so these have twice the detail
of the game's 8x8 items). Drawn as the Duat's figures are (figures.py): shapes rasterised and shaded
from the upper left in four-tone ramps, then hand-placed details; the client adds the outline, so
there are no faint glows, only solid pixels.

The colours are the Duat's: Kheperu's lapis and gold, his two eternities (Djet's cyan, the time
that stands, and Neheh's lime, the time that turns), each keeper's own."""
import math

from duat.figures import (Canvas, R, poly_mask, ell_mask, CYAN, LIME, GOLD, GOLD_HI, LAPIS, NIGHT,
                          SCARAB, TURQ, WHITE)

SUN = R("#8a3c08", "#d06a10", "#f6a628", "#ffe48a")


def _line(cv, x0, y0, x1, y1, c, a=255):
    n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
    for i in range(n + 1):
        t = i / n
        cv.px(round(x0 + (x1 - x0) * t - .5 + 1e-6), round(y0 + (y1 - y0) * t - .5 + 1e-6), c, a)


def _bar(x0, y0, x1, y1, w0, w1=None):
    """A tapering bar's outline, from (x0, y0) w0 across to (x1, y1) w1 across."""
    w1 = w0 if w1 is None else w1
    a = math.atan2(y1 - y0, x1 - x0)
    nx, ny = -math.sin(a), math.cos(a)
    return [(x0 + nx * w0 / 2, y0 + ny * w0 / 2), (x1 + nx * w1 / 2, y1 + ny * w1 / 2),
            (x1 - nx * w1 / 2, y1 - ny * w1 / 2), (x0 - nx * w0 / 2, y0 - ny * w0 / 2)]


def _bez(p0, p1, p2, t):
    u = 1 - t
    return (u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0], u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1])


def _stroke(points, w0, w1):
    """The pixels of a thick stroke along `points`, w0 wide at its start tapering to w1."""
    m = set()
    n = len(points) - 1
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        (x0, y0), (x1, y1) = points[i], points[i + 1]
        m |= poly_mask(_bar(x0, y0, x1, y1, w0 + (w1 - w0) * t0, w0 + (w1 - w0) * t1))
    return m


# ------------------------------------------------------------------------------------------------
# Kheperu's own: the bow and the dagger

def rolling_sun_bow():
    """The Bow of the Rolling Sun: Kheperu's bow, its limbs of lapis edged in gold curving deep
    from corner to corner, their tips burning with his two eternities (Djet's cyan above, Neheh's
    lime below). Its grip is bound in gold, and on it his scarab rolls the sun, a disc of gold
    before it. The string is drawn straight across, pale gold."""
    cv = Canvas(16, 16)
    top, bot, belly = (14.4, 1.6), (1.6, 14.4), (-1.0, -1.0)
    # the string, behind the limbs
    _line(cv, 14.0, 2.0, 2.0, 14.0, "#fff0b0")
    # the limbs: a deep curve from tip to tip, thick at the grip, thin at the tips
    pts = [_bez(top, belly, bot, i / 30) for i in range(31)]
    limbs = _stroke(pts[:16][::-1], 2.4, 1.0) | _stroke(pts[15:], 2.4, 1.0)
    cv.shade(limbs, LAPIS, grad=lambda x, y: 2 if x + y < 9 else 1)
    # gold along the outer edge
    for (x, y) in limbs:
        if (x - 1, y) not in limbs or (x, y - 1) not in limbs:
            cv.px(x, y, GOLD[3] if x + y < 9 else GOLD[2])
    # the grip, bound in gold
    for (x, y) in limbs:
        if math.hypot(x + .5 - 3.6, y + .5 - 3.6) < 1.9:
            cv.px(x, y, GOLD[2] if (x + y) % 2 else GOLD[3])
    # the sun the scarab rolls, on the grip's inner side, and the scarab's dark back below it
    cv.shade(ell_mask(5.6, 5.6, 1.7, 1.7), GOLD, grad=lambda x, y: 3 if x + y < 11 else 2)
    cv.px(5, 5, SUN[2]); cv.px(6, 5, SUN[3]); cv.px(5, 6, SUN[2]); cv.px(5, 4, GOLD_HI)
    for (x, y, c) in ((4, 6, SCARAB[2]), (5, 7, SCARAB[1]), (6, 4, SCARAB[2]), (7, 5, SCARAB[1])):
        cv.px(x, y, c)
    # the tips, curling back, his eternities burning in them
    for (x, y, c) in ((14, 1, CYAN[2]), (15, 1, CYAN[3]), (15, 0, CYAN[3]), (14, 0, CYAN[2]), (13, 1, CYAN[1]),
                      (1, 14, LIME[2]), (1, 15, LIME[3]), (0, 15, LIME[3]), (0, 14, LIME[2]), (1, 13, LIME[1])):
        cv.px(x, y, c)
    cv.px(15, 0, WHITE); cv.px(0, 15, "#f6ffd8")
    return cv.img


def two_eternities_dagger():
    """The Dagger of the Two Eternities: a curved blade of night-blue steel, broad at the base
    and its edge white, the two eternities twisting down it round each other, Djet's cyan and
    Neheh's lime, as its two shots cross; a gold guard swept up like the scarab's wings, a lapis
    grip bound in gold and a sun for a pommel."""
    cv = Canvas(16, 16)
    path = [(6.4 + 8.2 * t, 9.6 - 8.2 * t - 1.2 * math.sin(math.pi * t)) for t in (i / 12 for i in range(13))]
    blade = _stroke(path, 3.6, 0.8)
    cv.shade(blade, NIGHT, grad=lambda x, y: 2 if x + y < 15 else 1)
    for (x, y) in blade:
        if (x, y - 1) not in blade or (x + 1, y) not in blade:
            cv.px(x, y, "#e4ecff" if x + y < 16 else "#b8c6ee")
    cv.px(14, 1, WHITE); cv.px(15, 1, WHITE)
    # the two eternities twisting down it
    for i in range(13):
        t = i / 12
        x, y = 7.0 + 6.6 * t, 9.0 - 6.6 * t - 1.0 * math.sin(math.pi * t)
        s = 0.7 * math.sin(t * math.pi * 2.5)
        cv.px(x + s, y + s, CYAN[3] if i % 3 else CYAN[2])
        cv.px(x - s, y - s, LIME[3] if i % 3 else LIME[2])
    # the guard: gold, its ends swept up like wings
    guard = poly_mask([(3.4, 6.0), (5.0, 7.4), (8.4, 10.8), (10.0, 12.6), (8.0, 12.0), (4.0, 8.0)])
    cv.shade(guard, GOLD, grad=lambda x, y: 2)
    cv.px(3, 6, GOLD_HI); cv.px(4, 7, GOLD[3]); cv.px(9, 12, GOLD[1])
    # the grip, lapis bound in gold, and the sun pommel
    grip = poly_mask(_bar(6.0, 10.0, 2.8, 13.2, 2.0))
    cv.shade(grip, LAPIS, grad=lambda x, y: 2)
    cv.px(4, 11, GOLD[3]); cv.px(5, 10, GOLD[2])
    cv.shade(ell_mask(1.8, 14.2, 1.6, 1.6), GOLD, grad=lambda x, y: 3 if x + y < 15 else 2)
    cv.px(2, 14, SUN[2]); cv.px(1, 13, GOLD_HI)
    return cv.img


def rolling_sun_arrow():
    """The Bow of the Rolling Sun's arrow, flying right: a head of beaten gold, a lapis shaft, and
    fletched in his two eternities, a feather of cyan and one of lime."""
    cv = Canvas(16, 16)
    # the shaft
    for x in range(3, 12):
        cv.px(x, 7, LAPIS[3]); cv.px(x, 8, LAPIS[1])
    # the head
    head = poly_mask([(10.5, 4.6), (15.6, 7.6), (10.5, 10.6), (11.8, 7.6)])
    cv.shade(head, GOLD, grad=lambda x, y: 3 if y < 8 else 1)
    cv.px(14, 7, GOLD_HI); cv.px(13, 7, WHITE)
    # the fletching: cyan above, lime below
    for (x, y) in ((1, 5), (2, 5), (2, 6), (3, 6), (0, 4), (4, 6)):
        cv.px(x, y, CYAN[3] if y < 6 else CYAN[2])
    for (x, y) in ((1, 10), (2, 10), (2, 9), (3, 9), (0, 11), (4, 9)):
        cv.px(x, y, LIME[3] if y > 9 else LIME[2])
    cv.px(1, 7, GOLD[2]); cv.px(1, 8, GOLD[1])
    return cv.img


def _eternity(ramp, deep):
    """One of the dagger's two shots, flying right: a slim crystal of one eternity pointed at both
    ends, its upper facets catching the light, a white ridge to its point, a spark of it trailing."""
    cv = Canvas(16, 16)
    upper = poly_mask([(1.0, 8.0), (5.0, 6.2), (11.0, 6.2), (15.6, 8.0)])
    lower = poly_mask([(1.0, 8.0), (5.0, 9.8), (11.0, 9.8), (15.6, 8.0)])
    for (x, y) in lower:
        cv.px(x, y, ramp[1] if x < 6 else ramp[2])
    for (x, y) in upper:
        cv.px(x, y, ramp[2] if x < 5 else ramp[3])
    for x in range(4, 15):
        cv.px(x, 7, ramp[3])
    for x in range(10, 15):
        cv.px(x, 7, WHITE if x > 11 else ramp[3])
    cv.px(8, 8, deep); cv.px(9, 8, deep)
    return cv.img


def djet_fang():
    return _eternity(CYAN, CYAN[1])


def neheh_fang():
    return _eternity(LIME, LIME[1])


ICONS = {
    "Bow of the Rolling Sun": rolling_sun_bow,
    "Dagger of the Two Eternities": two_eternities_dagger,
}

SHOTS = {
    "Rolling Sun Arrow": rolling_sun_arrow,
    "Fang of Djet": djet_fang,
    "Fang of Neheh": neheh_fang,
}
