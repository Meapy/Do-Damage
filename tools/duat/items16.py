"""The Duat's white-bag gear at 16x16 (tools/build_duat.py puts the icons and shots on duat16x16;
the client draws a 16x16 item at half size, as big as an 8x8 one, so these have twice the detail
of the game's 8x8 items). Drawn as the Duat's figures are (figures.py): shapes rasterised and shaded
from the upper left in four-tone ramps, then hand-placed details; the client adds the outline, so
there are no faint glows, only solid pixels.

The colours are the Duat's: Kheperu's lapis and gold, his two eternities (Djet's cyan, the time
that stands, and Neheh's lime, the time that turns), each keeper's own."""
import math

from duat.figures import (Canvas, R, poly_mask, ell_mask, CYAN, LIME, GOLD, GOLD_HI, LAPIS, NIGHT,
                          SCARAB, TURQ, WHITE, MARBLE, SILVER, RED, BRONZE, STARMETAL, VIOLET, MIST, PLUME)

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



# ------------------------------------------------------------------------------------------------
# the keepers' own

def _polar(cx, cy, r, deg):
    a = math.radians(deg)
    return (cx + r * math.cos(a), cy + r * math.sin(a))


def turning_hours_star():
    """The Star of the Turning Hours, the Hour Keeper's: four gold blades hooked round the way its
    flower turns, their leading edges bright, round a clock of the Orrery's night with silver
    hands."""
    cv = Canvas(16, 16)
    cx, cy = 7.5, 7.5
    # one blade, pointing up and hooking round to the right; the others it turned a quarter at a time
    blade = [(4.9, 6.6), (5.2, 3.2), (7.6, 0.4), (11.2, -0.3), (9.6, 2.2), (9.2, 4.4), (10.1, 6.6)]
    def turned(pts, k):
        for _ in range(k):
            pts = [(cx - (y - cy), cy + (x - cx)) for (x, y) in pts]
        return pts
    masks = [poly_mask(turned(blade, k)) for k in range(4)]
    for k, m in enumerate(masks):
        cv.shade(m, GOLD, grad=lambda x, y: 2 if x + y < 15 else 1)
    # the leading edges (each blade's outer side, the one it turns into), bright
    for k, m in enumerate(masks):
        for (x, y) in m:
            ox, oy = turned([(x + .5, y + .5)], (4 - k) % 4)[0]
            # in the up blade's own frame: its left edge from the hook down
            if (ox < 7.2 and oy < 5.5) or (oy < 2.2 and ox < 9.6):
                lx, ly = turned([(ox - 1, oy)], k)[0]
                if (int(lx), int(ly)) not in m:
                    cv.px(x, y, GOLD_HI if oy < 4 else GOLD[3])
    # the clock: the Orrery's night, rimmed in silver, its two hands and gold pin
    clock = ell_mask(cx, cy, 2.7, 2.7)
    for (x, y) in clock:
        rim = any((x + dx, y + dy) not in clock for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        cv.px(x, y, (SILVER[3] if x + y < 15 else SILVER[1]) if rim else NIGHT[1])
    cv.px(7, 6, SILVER[3]); cv.px(7, 5, SILVER[2])
    cv.px(8, 7, SILVER[2])
    cv.px(7, 7, GOLD_HI)
    return cv.img


def star_forge_cannon():
    """The Cannon of the Star-Forge, the Starwright's: a barrel of dark star-metal pointing up to
    the right, banded in his three castings (cyan, gold and white), a gold knob at its breech, its
    flared muzzle glowing with the forge's fire and throwing sparks, on a bronze wheel."""
    cv = Canvas(16, 16)
    wheel = ell_mask(9.6, 11.8, 3.4, 3.4)
    cv.shade(wheel, BRONZE, grad=lambda x, y: 2 if x + y < 21 else 1)
    for (x, y) in ell_mask(9.6, 11.8, 2.3, 2.3):
        cv.px(x, y, BRONZE[0])
    for (x, y) in ((9, 9), (9, 14), (7, 11), (12, 11), (8, 10), (11, 13), (8, 13), (11, 10)):
        cv.px(x, y, BRONZE[2])
    cv.px(9, 11, GOLD[3]); cv.px(10, 12, GOLD[2])
    barrel = poly_mask(_bar(2.6, 12.4, 12.6, 3.4, 4.6, 3.8))
    for (x, y) in barrel:
        side = (x - 7.5) + (y - 7.5)          # across the barrel: negative its upper side
        cv.px(x, y, STARMETAL[2] if side < -1.2 else STARMETAL[1] if side < 0.8 else STARMETAL[0])
    for (x, y) in barrel:
        if (x, y - 1) not in barrel and (x - 1, y) not in barrel:
            cv.px(x, y, STARMETAL[3])
    for t, ramp in ((0.3, CYAN), (0.5, GOLD), (0.7, None)):
        x0, y0 = 2.6 + 10 * t, 12.4 - 9 * t
        for (x, y) in poly_mask(_bar(x0 - 0.45, y0 + 0.4, x0 + 0.45, y0 - 0.4, 5.0)):
            if ramp is None:
                cv.px(x, y, WHITE if x + y < 15 else "#b8c8dc")
            else:
                cv.px(x, y, ramp[3] if x + y < 15 else ramp[1])
    muzzle = poly_mask(_bar(11.2, 4.6, 13.6, 2.4, 5.2, 5.0))
    cv.shade(muzzle, GOLD, grad=lambda x, y: 2)
    for (x, y) in ((13, 2), (14, 3), (13, 3), (12, 2)):
        cv.px(x, y, "#ff9a2a")
    cv.px(13, 2, "#fff0a0"); cv.px(14, 2, "#ffd060")
    for (x, y, c) in ((15, 0, "#ffe080"), (15, 1, "#ff9a2a"), (13, 0, "#ff9a2a")):
        cv.px(x, y, c)
    cv.shade(ell_mask(1.7, 13.6, 1.5, 1.5), GOLD, grad=lambda x, y: 3)
    cv.px(1, 13, GOLD_HI)
    return cv.img


def weighing_seal():
    """The Seal of the Weighing, the Weigher of Stars': a gold medallion of the night, the scales
    of Ma'at on it, the white feather in one pan and the red heart in the other, hung on two
    ribbons, turquoise and red."""
    cv = Canvas(16, 16)
    for (x0, y0, x1, y1, ramp) in ((6.0, 10.0, 3.8, 15.4, TURQ), (10.0, 10.0, 12.2, 15.4, RED)):
        cv.shade(poly_mask(_bar(x0, y0, x1, y1, 2.6, 2.2)), ramp, grad=lambda x, y: 2)
    cv.img.putpixel((3, 15), (0, 0, 0, 0)); cv.img.putpixel((12, 15), (0, 0, 0, 0))
    disc = ell_mask(7.5, 6.8, 7.2, 6.6)
    cv.shade(disc, GOLD, grad=lambda x, y: 3 if x + y < 12 else 2)
    field = ell_mask(7.5, 6.8, 5.8, 5.2)
    for (x, y) in field:
        edge = (x - 1, y) not in field or (x, y - 1) not in field
        cv.px(x, y, LAPIS[0] if edge else LAPIS[1] if x + y > 13 else LAPIS[2])
    # the scales: the post, the beam, two pans
    for y in range(3, 11):
        cv.px(7, y, GOLD[3])
        cv.px(8, y, GOLD[2])
    cv.px(7, 2, GOLD_HI); cv.px(8, 2, GOLD[3])
    for x in range(3, 13):
        cv.px(x, 3, GOLD[3] if x < 8 else GOLD[2])
    for (x, y) in ((3, 4), (12, 4)):
        cv.px(x, y, GOLD[1])
    for x in range(2, 6):
        cv.px(x, 9, GOLD[3])
    for x in range(10, 14):
        cv.px(x, 9, GOLD[2])
    cv.px(3, 10, GOLD[1]); cv.px(4, 10, GOLD[1]); cv.px(11, 10, GOLD[1]); cv.px(12, 10, GOLD[1])
    cv.px(6, 11, GOLD[2]); cv.px(7, 11, GOLD[3]); cv.px(8, 11, GOLD[2]); cv.px(9, 11, GOLD[1])
    # the feather, standing in its pan, white
    for (x, y, c) in ((4, 4, WHITE), (4, 5, WHITE), (3, 6, PLUME[2]), (4, 6, WHITE), (3, 7, PLUME[2]), (4, 7, PLUME[1]),
                      (5, 5, PLUME[2]), (5, 6, PLUME[1]), (4, 8, GOLD_HI)):
        cv.px(x, y, c)
    # the heart in the other, red
    for (x, y, c) in ((10, 6, RED[2]), (12, 6, RED[2]), (10, 7, RED[2]), (11, 7, RED[3]), (12, 7, RED[2]),
                      (11, 8, RED[1]), (11, 6, RED[1])):
        cv.px(x, y, c)
    cv.px(10, 6, "#ffb0a0")
    return cv.img


def broken_wall_shield():
    """The Shield of the Broken Wall, the Warden of the Seal's: a shield of Oryx's Elysium marble
    rimmed in gold, cracked through where the wall was broken, Oryx's ward glowing turquoise on it
    as on the wardstones, a violet stone at its head."""
    cv = Canvas(16, 16)
    shield = poly_mask([(1.4, 1.0), (14.6, 1.0), (14.6, 7.0), (13.2, 11.0), (8.0, 15.6), (2.8, 11.0), (1.4, 7.0)])
    cv.shade(shield, GOLD, grad=lambda x, y: 3 if x + y < 12 else 2)
    face = poly_mask([(2.8, 2.4), (13.2, 2.4), (13.2, 6.8), (12.0, 10.4), (8.0, 14.0), (4.0, 10.4), (2.8, 6.8)])
    cv.shade(face, MARBLE, grad=lambda x, y: 3 if x + y < 9 else (2 if x + y < 17 else 1), rim=False)
    for (x, y) in face:
        if (x + 1, y) not in face or (x, y + 1) not in face:
            cv.px(x, y, MARBLE[0])
    # the crack, from its head down the right side
    for (x, y) in ((11, 2), (11, 3), (12, 4), (11, 5), (11, 6), (10, 7), (11, 8), (10, 9), (10, 10), (9, 11)):
        cv.px(x, y, "#4c4e62")
    cv.px(12, 5, "#8a8ea4"); cv.px(12, 8, "#8a8ea4")
    # Oryx's ward: a ring, its four arms, a bright heart
    ring = ((6, 5), (7, 5), (5, 6), (8, 6), (5, 7), (8, 7), (6, 8), (7, 8))
    for (x, y) in ring:
        cv.px(x, y, TURQ[3] if y < 7 else TURQ[2])
    for (x, y) in ((6, 3), (7, 3), (6, 10), (7, 10), (3, 6), (3, 7), (10, 6), (10, 7)):
        cv.px(x, y, TURQ[2])
    for (x, y) in ((6, 4), (7, 4), (6, 9), (7, 9), (4, 6), (4, 7), (9, 6), (9, 7)):
        cv.px(x, y, TURQ[1])
    cv.px(6, 6, "#e0fff8"); cv.px(7, 6, TURQ[3]); cv.px(6, 7, TURQ[3]); cv.px(7, 7, TURQ[2])
    # the violet stone at its head
    for (x, y, c) in ((6, 1, VIOLET[3]), (7, 1, VIOLET[2]), (6, 2, VIOLET[2]), (7, 2, VIOLET[1])):
        cv.px(x, y, c)
    cv.px(6, 1, "#d0a0ff")
    return cv.img


def ka_scroll():
    """The Scroll of the Ka, the Mirror's: a scroll whose face is a mirror of the Nebula Shoals,
    silver clouding into violet, with you in it and your ka beside you, your pale reflection;
    its rods of linen capped in gold."""
    cv = Canvas(16, 16)
    face = poly_mask([(2.6, 3.0), (13.4, 3.0), (13.4, 12.6), (2.6, 12.6)])
    for (x, y) in face:
        t = (x + y) / 26
        cv.px(x, y, SILVER[3] if t < 0.3 else SILVER[2] if t < 0.48 else MIST[3] if t < 0.68 else MIST[2])
    for (x, y) in ((11, 4), (12, 5), (3, 10), (4, 11)):
        cv.px(x, y, MIST[2] if y > 8 else SILVER[2])
    # the mirror's seam down the middle, bright
    for y in range(3, 13):
        cv.px(8, y, WHITE if y < 8 else SILVER[3])
    # you, dark, and your ka, pale: a head, shoulders, a body, two legs
    fig = ((1, 0), (0, 1), (1, 1), (2, 1), (0, 2), (1, 2), (2, 2), (1, 3), (0, 4), (2, 4), (0, 5), (2, 5))
    for (x, y) in fig:
        cv.px(4 + x, 5 + y, NIGHT[2] if y else NIGHT[3])
        cv.px(10 + x, 5 + y, MIST[3] if y else "#f4e8ff")
    cv.px(5, 5, GOLD[3]); cv.px(11, 5, CYAN[3])
    # the rods, top and bottom, rolled linen capped in gold
    for y0 in (1, 12):
        for x in range(2, 14):
            cv.px(x, y0, "#f4ecd8"); cv.px(x, y0 + 1, "#d8c8a4"); cv.px(x, y0 + 2, "#a8946c")
        for (x, c) in ((0, GOLD[2]), (1, GOLD[3]), (14, GOLD[2]), (15, GOLD[1])):
            for y in range(y0, y0 + 3):
                cv.px(x, y, GOLD_HI if y == y0 and x in (1, 14) else c)
    return cv.img


def essence_stabilizer():
    """The Essence Stabilizer: Unstable Essence held still at last, a calm orb of the Between's
    violet, inside two gold rings crossed round it like an orrery's, capped in lapis."""
    cv = Canvas(16, 16)
    cx, cy = 7.5, 7.8

    def ring(tilt):
        """a tilted ring's pixels, each with whether it's in front of the orb"""
        a = math.radians(tilt)
        out = {}
        for y in range(16):
            for x in range(16):
                dx, dy = x + .5 - cx, y + .5 - cy
                u, v = dx * math.cos(a) + dy * math.sin(a), -dx * math.sin(a) + dy * math.cos(a)
                d = (u / 7.4) ** 2 + (v / 2.9) ** 2
                if 0.62 <= d <= 1.0:
                    out[(x, y)] = v > 0
        return out
    rings = [ring(-32), ring(32)]
    for r in rings:
        for (x, y), front in r.items():
            if not front:
                cv.px(x, y, GOLD[1])
    orb = ell_mask(cx, cy, 3.9, 3.9)
    cv.shade(orb, MIST, grad=lambda x, y: 3 if (x - 6) ** 2 + (y - 6) ** 2 < 5 else (2 if x + y < 17 else 1))
    cv.px(6, 6, "#f4e4ff"); cv.px(5, 7, "#e0c4ff")
    for (x, y) in ((7, 8), (8, 8), (8, 7)):
        cv.px(x, y, "#ffe0ff")
    for r in rings:
        for (x, y), front in r.items():
            if front:
                cv.px(x, y, GOLD[3] if x < 8 else GOLD[2])
    # where they cross, bound in lapis
    for (x, y) in ((7, 3), (8, 3), (7, 12), (8, 12)):
        cv.px(x, y, LAPIS[3] if y < 8 else LAPIS[2])
    cv.px(7, 3, "#8aa8ff")
    return cv.img


def golden_hour():
    """The Star of the Turning Hours' spark, flying right: a gold star with a white heart, its
    long points along its flight, and behind it the silver arc of the hour it has turned through."""
    cv = Canvas(16, 16)
    # the arc behind it, curving as it turns
    for (x, y, c) in ((1, 11, SILVER[1]), (2, 11, SILVER[1]), (3, 10, SILVER[2]), (4, 10, SILVER[2]),
                      (5, 9, SILVER[3]), (6, 9, SILVER[3])):
        cv.px(x, y, c)
    star = poly_mask([(10.0, 3.0), (11.2, 6.4), (15.4, 7.5), (11.2, 8.6), (10.0, 12.0), (8.8, 8.6), (4.6, 7.5), (8.8, 6.4)])
    cv.shade(star, GOLD, grad=lambda x, y: 3 if x + y < 17 else 2)
    for (x, y) in ((9, 7), (10, 7), (9, 8), (10, 8)):
        cv.px(x, y, WHITE)
    cv.px(12, 7, GOLD_HI); cv.px(10, 5, GOLD_HI)
    return cv.img


def forge_spark():
    """The Cannon of the Star-Forge's spark, flying right: a molten star chip, white-hot at its
    head, cooling to orange and red behind it."""
    cv = Canvas(16, 16)
    body = poly_mask([(1.0, 7.5), (8.0, 4.6), (15.0, 7.5), (8.0, 10.4)])
    for (x, y) in body:
        c = "#ffffff" if x > 11 else "#fff0a0" if x > 9 else "#ffc040" if x > 6 else "#f07018" if x > 3 else "#a8280c"
        cv.px(x, y, c)
    for (x, y) in ((9, 4), (10, 3), (9, 11), (10, 12)):
        cv.px(x, y, "#ffc040")
    cv.px(12, 7, WHITE); cv.px(13, 7, "#fff8d0")
    return cv.img


def warden_wall():
    """A square of the Warden's wall (the Shield of the Broken Wall's): a slab of Oryx's marble,
    rimmed in gold, the ward glowing turquoise on its face. Stands on the square, the client
    drawing it upright."""
    cv = Canvas(16, 16)
    slab = poly_mask([(2.0, 1.0), (14.0, 1.0), (14.0, 15.6), (2.0, 15.6)])
    cv.shade(slab, MARBLE, grad=lambda x, y: 3 if x < 6 else (2 if x < 11 else 1))
    for x in range(2, 14):
        cv.px(x, 1, GOLD[3]); cv.px(x, 2, GOLD[2]); cv.px(x, 14, GOLD[2]); cv.px(x, 15, GOLD[1])
    for (x, y) in ell_mask(8.0, 8.0, 3.0, 3.0) - ell_mask(8.0, 8.0, 2.0, 2.0):
        cv.px(x, y, TURQ[3] if y < 8 else TURQ[2])
    for (x, y) in ((8, 4), (8, 5), (8, 11), (8, 12), (4, 8), (5, 8), (11, 8), (12, 8), (8, 8)):
        cv.px(x, y, TURQ[2])
    cv.px(8, 8, "#c8fff4")
    for (x, y) in ((4, 4), (12, 11), (11, 4), (4, 12)):
        cv.px(x, y, MARBLE[0])
    return cv.img


ICONS = {
    "Bow of the Rolling Sun": rolling_sun_bow,
    "Dagger of the Two Eternities": two_eternities_dagger,
    "Star of the Turning Hours": turning_hours_star,
    "Cannon of the Star-Forge": star_forge_cannon,
    "Seal of the Weighing": weighing_seal,
    "Shield of the Broken Wall": broken_wall_shield,
    "Scroll of the Ka": ka_scroll,
    "Essence Stabilizer": essence_stabilizer,
}

SHOTS = {
    "Rolling Sun Arrow": rolling_sun_arrow,
    "Fang of Djet": djet_fang,
    "Fang of Neheh": neheh_fang,
    "Golden Hour": golden_hour,
    "Forge Spark": forge_spark,
}

# what stands on a square (drawn upright), not an item or a shot
OBJECTS = {
    "Warden's Wall": warden_wall,
}
