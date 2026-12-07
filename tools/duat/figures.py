"""The Duat's figures, its trials' things and its shots (tools/build_duat.py).

Kheperu, the Many-Formed, is Khepri of the old myths as the Duat's own god, wearing the hooded
shape of Part I: the sun he rolls through the night risen behind his head, the wings of the old
gods spread behind him (their long feathers Djet's cyan on his right hand, Neheh's lime on his
left), a flame of each in his hands, the broad collar, nemes and apron of the old kings. His last
form is himself undone into the void, the sun gone dark behind him. His keepers are the Duat's: the Warden of the Seal (Oryx's marble jailer),
the Weigher of Stars (the jackal who weighs the heart), the Mirror of the Ka, the Hour Keeper (a
goddess of the night's hours, a star on her head) and the Starwright (the smith of the gods).

Drawn as the Crucible's and the Black Between's are (tools/black_between/bosses.py): shapes shaded
from the upper left in four-tone ramps, hand-placed details, no outline of their own (the client
draws it). No faint glow round a figure or a thing: the client outlines every pixel that isn't
clear, so a halo comes out as a dark disc; light is drawn as solid pixels (sparks, motes, lit
edges). The shots keep the Crucible's one-pixel glow (`_halo`), which reads as a soft edge.
Shots are 16x16, pointing right, the way they fly; the client draws them the size an 8x8 would be."""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from black_between.bosses import Canvas, C, R, poly_mask, ell_mask, sparkle, orb, spectral, feather, along  # noqa: E402
from crucible.bosses import rect_mask, line, thick, glow_ring  # noqa: E402

CYAN = R("#06303e", "#0d7590", "#27c6e4", "#a6f6ff")
LIME = R("#223e06", "#4f8e10", "#97de26", "#e4ff9c")
GOLD = R("#6e4a10", "#a57818", "#d4a22c", "#f6dc78")
GOLD_HI = "#fff4c0"
LAPIS = R("#111d47", "#1c2f6b", "#2c4690", "#4a6cc0")
NIGHT = R("#0a0f24", "#141c3e", "#22305e", "#34488a")      # his skin, the night's blue
LINEN = R("#9a96a0", "#cac6cc", "#e8e4e6", "#fcfaf6")
SCARAB = R("#06141a", "#0c2e30", "#17584c", "#2e8c6a")    # the carapace, its sheen added
TURQ = R("#0c4a4a", "#138080", "#2ab8a8", "#8ae8dc")
MARBLE = R("#8c90a6", "#b4b8cc", "#d8dae6", "#f6f6fc")
BLACK = R("#06060a", "#101018", "#1c1c28", "#2e2e40")
SILVER = R("#4a586c", "#7890a8", "#bcd2e2", "#f2fbff")
BRONZE = R("#4a2c0e", "#7a4e18", "#b07a2c", "#e0aa52")
RED = R("#4a0a10", "#8a1a20", "#c8343a", "#f07a6a")
WHITE = "#ffffff"


def flame(cv, cx, base, h, w, ramp, frame, seed=0, lean=0.0, gap=None):
    """A living flame, white at its heart: a teardrop licking upward, moving with the frame. With
    `gap`, a ring of that colour round it where it's drawn over something, so it stands clear."""
    pts, mid = set(), {}
    for y in range(int(base - h), int(base) + 1):
        t = (base - y) / h
        if t < 0 or t > 1:
            continue
        half = w * .5 * min(1, t * 4 + .45) * (1 - t) ** .8
        wob = math.sin(t * 5.5 - frame * 2.1 + seed) * t * 1.2 + lean * t * h * .3
        mid[y] = cx + wob
        for x in range(int(cx - half + wob) - 1, int(cx + half + wob) + 2):
            if abs(x + .5 - (cx + wob)) <= half:
                pts.add((x, y))
    rnd = random.Random(seed * 13 + frame)
    if mid:
        tip = mid[min(mid)]
        side = rnd.choice((-1, 1))
        pts.add((int(tip + side * .5), int(base - h)))
        pts.add((int(tip - side * .5), int(base - h) - 1))
    if gap:
        for (x, y) in pts:
            for dx, dy in ((1, 0), (-1, 0), (0, -1), (0, 1)):
                q = (x + dx, y + dy)
                if q not in pts and cv.get(*q)[3]:
                    cv.px(*q, gap)
    for (x, y) in pts:
        t = (base - y) / h
        m = mid.get(y, cx)
        d = abs(x + .5 - m)
        edge = (x - 1, y) not in pts or (x + 1, y) not in pts or (x, y - 1) not in pts
        if t < .45 and d < 1.1:
            c = WHITE
        elif t < .7 and d < 1.5:
            c = ramp[3]
        elif edge:
            c = ramp[2]
        else:
            c = ramp[3] if t < .3 else ramp[2]
        cv.px(x, y, c)
    # the flame's foot: its darker root
    for (x, y) in pts:
        if (x, y + 1) not in pts and (base - y) / h < .15:
            cv.px(x, y, ramp[1])


def halo(cv, x, y, r, c, a=70):
    for (gx, gy) in ell_mask(x, y, r, r):
        if cv.get(gx, gy)[3] == 0:
            cv.px(gx, gy, c, a)


# =================================================================================================
# Kheperu, the Many-Formed

def _sun(cv, x, y, r, f, blaze=False):
    """The sun he rolls: a disc of gold, lit from the upper left; blazing, its rays round it."""
    m = ell_mask(x, y, r, r)
    cv.shade(m, GOLD, grad=lambda px, py: 3 if (px - x) + (py - y) < -r * .5 else 2 if (px - x) + (py - y) < r * .6 else 1)
    cv.px(x - r * .5, y - r * .5, GOLD_HI)
    cv.px(x - r * .5 + 1, y - r * .5, GOLD[3])
    cv.px(x - r * .5, y - r * .5 + 1, GOLD[3])
    rays = 8 if blaze else 4
    for k in range(rays):
        a = k * 2 * math.pi / rays + (math.pi / 4 if not blaze else f * .2)
        for dd in ((1.4, 2.4) if blaze else (1.2,)):
            cv.px(x + math.cos(a) * (r + dd), y + math.sin(a) * (r + dd), GOLD_HI if (k + f) % 2 else GOLD[3])


def _collar(cv, cx, y, half):
    """The broad collar of the old gods: rows of gold, lapis and turquoise, gold drops below."""
    for (x, yy) in ell_mask(cx, y, half, 3.4):
        if yy < y - .5:
            continue
        r = math.hypot((x + .5 - cx) / half, (yy + .5 - y) / 3.4)
        c = GOLD[3] if r > .86 else LAPIS[2] if r > .66 else TURQ[2] if r > .46 else GOLD[2]
        if x > cx + 1 and c == GOLD[3]:
            c = GOLD[2]
        cv.px(x, yy, c)
    for k in range(-3, 4):
        x = cx + k * half / 3.6
        cv.px(x, y + 3.1 - abs(k) * .28, GOLD[2] if k % 2 else GOLD[3])


MEMBRANE = R("#070b1c", "#0e1632", "#18234a", "#243364")
ROBE = R("#0a0718", "#161034", "#261c52", "#3a2c74")          # the night his robe is, as in Part I
VOID_FACE = R("#05030a", "#0c0816", "#16102a", "#241c40")


# the sun he rolls, behind his head: Ra's red at its heart, gold at its rim
SUN = R("#6a1806", "#b23a0e", "#e8701c", "#ffb040")
# his wings' long feathers: his two lights, a shade deeper at the root
DJET_W = R("#0a2a44", "#11608a", "#22a6d0", "#8eeaff")
NEHEH_W = R("#2a5a0c", "#5a9c16", "#96d82a", "#e6ffa0")
COVERT = R("#142256", "#203688", "#3352b4", "#6488dc")     # the lapis band


def _sun_disc(cv, cx, cy, r, f, blaze=False):
    """The sun he rolls, risen behind his head: a disc of Ra's fire, a gold rim, rays round it
    that turn with the frames (and blaze, casting)."""
    rays = 12
    for k in range(rays):
        a = k * 2 * math.pi / rays + (f % 2) * math.pi / rays
        ln = (2.0 if k % 2 == 0 else 1.0) + (0.8 if blaze else 0)
        if cy + math.sin(a) * (r + .6 + ln) < 0.5:
            continue                              # no room above him: those would show as stubs
        for dd in [i * .5 for i in range(int(ln * 2) + 1)]:
            x, y = cx + math.cos(a) * (r + .6 + dd), cy + math.sin(a) * (r + .6 + dd)
            lit = math.cos(a + 2.36) > 0
            c = (GOLD_HI if blaze else GOLD[3]) if lit and dd < 1 else GOLD[3] if lit else GOLD[2]
            cv.px(x, y, c)
    m = ell_mask(cx, cy, r, r)
    for (x, y) in m:
        d = math.hypot(x + .5 - cx, y + .5 - cy) / r
        lit = (x + .5 - cx) + (y + .5 - cy) < -r * .3
        c = SUN[3] if d > .82 and lit else GOLD[3] if d > .86 else SUN[2] if d > .55 or lit else SUN[1]
        cv.px(x, y, c)


def _feather_wing(cv, side, f, long_ramp, flap=0.0, spread=0.0):
    """One of his wings, as the old gods' are drawn: long feathers of his light hung from the arm,
    a band of lapis over their roots, tipped with gold, and the arm's edge gold. `flap` lifts it
    (frames), `spread` opens it."""
    # the arm: shoulder, up and out to the wrist, out to the hand at the canvas's edge
    sh = (16 + side * 5.0, 11.5)
    wr = (16 + side * (11.0 + spread * .5), 4.6 - spread - flap * .4)
    hd = (16 + side * (15.8 + spread * .2), 2.0 - spread - flap * .8)
    arm = [sh, wr, hd]
    # angles: near the body the feathers hang straight down; at the hand they point out
    def ang(t, extra=0.0):
        a = 68 - t * 78 + flap * 6 * t + extra
        return a if side > 0 else 180 - a
    n = 9
    rows = (  # (ramp, length near the body, at the hand, width, how far along the arm it starts)
        (long_ramp, 13.0 + spread, 9.0 + spread, 3.0, 0.0),
        (COVERT, 6.0, 4.4, 3.0, 0.02),
    )
    for ri, (ramp, l0, l1, wd, t0) in enumerate(rows):
        count = n if ri == 0 else n + 2
        order = reversed(range(count)) if ri == 0 else range(count)
        for k in order:
            t = t0 + (1 - t0) * k / (count - 1)
            root = along(arm, min(1, .04 + t * .96))
            a = ang(t, extra=(-8 if ri == 1 else 0))
            ln = l0 + (l1 - l0) * t
            m = poly_mask(feather(root, a, ln, wd))
            cv.shade(m, ramp, grad=lambda x, y, r=root, l=ln: 2 if math.dist((x + .5, y + .5), r) < l * .5 else 1)
            ar = math.radians(a)
            tx, ty = root[0] + math.cos(ar) * (ln - 1.2), root[1] + math.sin(ar) * (ln - 1.2)
            if ri == 0:
                # its tip lit with his light, pulsing along the wing with the frames
                if (k + f) % 3 == 0:
                    cv.px(tx, ty, WHITE)
            elif k % 2 == 0:
                # the lapis band's feathers tipped with gold, as the old gods' wings are
                cv.px(tx, ty, GOLD[3] if side < 0 else GOLD[2])
    # the leading edge, lit
    for i in range(24):
        x, y = along(arm, i / 23)
        cv.px(x, y - .6, GOLD_HI if i % 5 == f % 5 else GOLD[3])


def _nemes(cv, bob):
    """The hood's lappets falling either side of the face to the collar, striped gold and lapis
    like the old kings' nemes."""
    for side in (-1, 1):
        lap = poly_mask([(16 + side * 4.2, 9 + bob), (16 + side * 6.6, 9.5 + bob), (16 + side * 6.8, 15.5 + bob), (16 + side * 4.4, 15 + bob)])
        for (x, y) in lap:
            stripe = (y - bob) % 3 == 0
            lit = side < 0
            c = (GOLD[3] if lit else GOLD[2]) if stripe else (LAPIS[2] if lit else LAPIS[1])
            if (x - side, y) not in lap:          # its outer edge, a shade darker
                c = GOLD[1] if stripe else LAPIS[0]
            cv.px(x, y, c)


def kheperu(frame=0, cast=False, glow=True):
    """Kheperu, the Many-Formed: 32x32, the hooded figure of Part I grown into his second form, a
    god of the Duat. The sun he rolls risen behind his head; the wings of the old gods spread from
    his shoulders, banded lapis and gold, their long feathers Djet's cyan on his right hand (our
    left) and Neheh's lime on his left; the hood's void rimmed with gold, its lappets striped like
    a king's nemes, his two eyes in the dark and the third shut on his brow under a lapis scarab;
    the broad collar; the robe the night with its stars, constellations and his two lights'
    nebulae, the kings' apron down its front, its hem burning away into his lights; a flame of each
    in his hands. Frames 0-2 breathe and beat the wings; `cast` lifts both wings and raises the
    flames high, the sun blazing and his eyes white."""
    cv = Canvas()
    f = frame % 3
    bob = (0, 1, 0)[f]
    flap = (-1.0, 0.0, 1.0)[f] if not cast else -1.6
    for (x, y) in ell_mask(16, 30.8, 8, 1.2):
        cv.px(x, y, "#000000", 60)
    # the sun behind him
    _sun_disc(cv, 16, 7.2 + bob, 6.4, f, blaze=cast)
    # his wings
    _feather_wing(cv, -1, f, DJET_W, flap=flap)
    _feather_wing(cv, 1, f, NEHEH_W, flap=flap if cast else -flap)
    # the robe: the night, its stars and his two lights' nebulae, flaring to a hem burning away
    robe = poly_mask([(12.5, 11 + bob), (19.5, 11 + bob), (22, 16 + bob), (23, 22), (25.5, 29.4), (21, 30.8), (16, 31.2), (11, 30.8),
                      (6.5, 29.4), (9, 22), (10, 16 + bob)])
    cv.shade(robe, ROBE, grad=lambda x, y: 2 if x < 13 else 1)
    for (x, y) in robe:
        n = math.sin(x * .6 + y * .32 + f * .4) + math.sin(y * .5 - x * .22)
        if n > 1.65 and y > 19 and (x + y) % 2 and cv.get(x, y)[:3] != tuple(ROBE[0]):
            cv.px(x, y, "#12546a" if x < 16 else "#3e6414")
    for fx, top in ((11.5, 21), (20.5, 21)):          # folds
        for y in range(top, 30):
            t = (y - top) / 10
            x = fx + (fx - 16) * t * .5
            if (int(x), y) in robe and (int(x) + 1, y) in robe:
                cv.px(x, y, ROBE[2] if fx < 16 else ROBE[1])
                cv.px(x + 1, y, ROBE[0])
    for path, c in ((((10.5, 22.5), (12.5, 24.5), (11.5, 27.5), (13.2, 29)), "#6a5ab0"), (((21.5, 21.5), (19.5, 24.5), (21.5, 27.5), (19.2, 29)), "#6a5ab0")):
        for a_, b_ in zip(path, path[1:]):
            for i in range(9):
                q = i / 8
                x, y = a_[0] + (b_[0] - a_[0]) * q, a_[1] + (b_[1] - a_[1]) * q
                if (int(x), int(y)) in robe:
                    cv.px(x, y, c, 150)
        for (x, y) in path:
            if (int(x), int(y)) in robe:
                cv.px(x, y, WHITE)
    for k, (x, y) in enumerate(((13, 22), (20, 26), (10, 25), (22, 24), (12, 20), (20, 20), (9, 29), (23, 29))):
        if (x, y) in robe:
            cv.px(x, y, WHITE if (k + f) % 4 == 0 else (CYAN[3] if x < 16 else LIME[3]) if k % 3 == 0 else "#c8d0ff")
    # the apron of the old kings down his front: gold edged, banded lapis and turquoise
    apron = poly_mask([(14.6, 18.5 + bob), (17.4, 18.5 + bob), (18.0, 29.6), (14.0, 29.6)])
    for (x, y) in apron:
        edge = (x - 1, y) not in apron or (x + 1, y) not in apron
        if edge:
            c = GOLD[3] if x < 16 else GOLD[1]
        else:
            band = (y - bob) % 3
            c = LAPIS[2] if band == 0 else TURQ[2] if band == 1 else GOLD[2]
            if x >= 16 and c != GOLD[2]:
                c = LAPIS[1] if band == 0 else TURQ[1]
        cv.px(x, y, c)
    for x in range(14, 19):                       # its gold fringe
        cv.px(x, 30, GOLD[3] if x % 2 else GOLD[2])
    # a scarab of lapis for the apron's clasp
    for (x, y, c) in ((15, 17, LAPIS[3]), (16, 17, LAPIS[2]), (15, 18, LAPIS[2]), (16, 18, LAPIS[1]), (14, 17, GOLD[3]), (17, 17, GOLD[2])):
        cv.px(x, y + bob, c)
    # the hem burning away into his two lights
    for (x, y) in robe:
        if (x, y + 1) not in robe and not (13 <= x <= 18):
            cv.px(x, y, (CYAN if x < 16 else LIME)[2 if (x + y + f) % 3 else 3])
    for k, (x, y) in enumerate(((6, 30), (9, 31), (23, 31), (26, 30), (4, 29), (28, 29))):
        if (k + f) % 2 == 0:
            cv.px(x, y - f % 2, CYAN[3] if x < 16 else LIME[3])
    # his arms in their sleeves, gold cuffs, a flame in each hand
    hands = []
    for side, ramp in ((-1, CYAN), (1, LIME)):
        if cast:
            sleeve = poly_mask([(16 + side * 6.5, 14 + bob), (16 + side * 4.5, 16 + bob), (16 + side * 9.5, 12), (16 + side * 11.5, 13.5)])
            hand = (16 + side * 10.8, 12)
        else:
            sleeve = poly_mask([(16 + side * 6.5, 14.5 + bob), (16 + side * 4.8, 16.5 + bob), (16 + side * 8.5, 22 + bob),
                                (16 + side * 11.2, 21 + bob)])
            hand = (16 + side * 10, 21.4 + bob)
        cv.shade(sleeve, ROBE, grad=lambda x, y: 2 if x < 16 else 1)
        for (x, y) in sleeve:
            dd = math.hypot(x + .5 - hand[0], y + .5 - hand[1])
            if dd < 2.2:
                cv.px(x, y, (GOLD[3] if x < 16 else GOLD[2]) if dd > 1.1 else (LAPIS[2] if x < 16 else LAPIS[1]))
        hands.append((side, ramp, hand))
    # the broad collar over his shoulders: gold, lapis, turquoise, gold, its drops
    collar = ell_mask(16, 12.2 + bob, 7.2, 4.4)
    for (x, y) in collar:
        if y < 12 + bob:
            continue
        r = math.hypot((x + .5 - 16) / 7.2, (y + .5 - 12.2 - bob) / 4.4)
        if r > .84:
            c = GOLD[3] if x < 16 else GOLD[2]
        elif r > .64:
            c = LAPIS[3] if x < 16 else LAPIS[2]
        elif r > .44:
            c = TURQ[2] if x < 16 else TURQ[1]
        else:
            c = GOLD[2]
        cv.px(x, y, c)
    for k in range(-3, 4):
        x = 16 + k * 2
        cv.px(x - (1 if k < 0 else 0), 16.4 + bob - abs(k) * .45, GOLD_HI if k % 2 == 0 else GOLD[3])
    # the hood, as in Part I: the void inside it rimmed with gold, his eyes in the dark
    hood = poly_mask([(16, 1.6 + bob), (19.6, 2.8 + bob), (21.6, 6.4 + bob), (21.8, 10.4 + bob), (20.4, 12.8 + bob), (11.6, 12.8 + bob),
                      (10.2, 10.4 + bob), (10.4, 6.4 + bob), (12.4, 2.8 + bob)])
    cv.shade(hood, ROBE, grad=lambda x, y: 2 if x < 15 else 1)
    _nemes(cv, bob)
    face = ell_mask(16, 8.8 + bob, 3.2, 3.6)
    for (x, y) in face:
        cv.px(x, y, VOID_FACE[0] if x >= 16 else VOID_FACE[1])
    for (x, y) in hood - face:
        if any((x + dx, y + dy) in face for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1))):
            cv.px(x, y, GOLD[3] if y < 7 + bob else GOLD[2] if x < 16 else GOLD[1])
    for (x, y) in ((14, 11), (17, 11), (16, 12)):
        cv.px(x, y + bob, "#2a2660")                 # faint stars in the void
    e1, e2 = (CYAN[3], LIME[3]) if glow and not cast else (WHITE, WHITE) if glow else (VOID_FACE[3], VOID_FACE[3])
    cv.px(14, 8 + bob, e1); cv.px(17, 8 + bob, e2)
    if glow:
        cv.px(14, 9 + bob, CYAN[1]); cv.px(17, 9 + bob, LIME[1])
        if cast or f == 1:
            cv.px(13, 8 + bob, CYAN[2]); cv.px(18, 8 + bob, LIME[2])
    cv.px(15, 6 + bob, "#7a6a4a"); cv.px(16, 6 + bob, "#7a6a4a")      # the third eye, shut
    # a scarab of lapis and gold on the hood's brow
    for (x, y, c) in ((15, 3, GOLD[3]), (16, 3, GOLD[2]), (15, 4, LAPIS[3]), (16, 4, LAPIS[2]), (14, 4, GOLD[2]), (17, 4, GOLD[1]), (15, 5, LAPIS[2]), (16, 5, LAPIS[1])):
        cv.px(x, y + bob, c)
    # the flames, held out (or high, casting)
    for side, ramp, (hx, hy) in hands:
        h, w = (11, 5.8) if cast else (10, 5.4)
        flame(cv, hx + side * .4 + .5, hy + .5, h, w, ramp, f, seed=4 if side < 0 else 7, gap=ROBE[0])
        for k in range(3):
            sx = hx + side * (1.5 + k) + math.sin(f * 2 + k) * 1.2
            sy = hy - h - 1 + k * 2.5 - f
            if (k + f) % 2 == 0:
                cv.px(sx, sy, ramp[3] if k else WHITE)
    return cv.img


def copy_of(frame=0, tint=(70, 200, 240)):
    """A copy of him walking out of him in his show of force: his shape in one light, see-through."""
    return spectral(kheperu(frame, glow=False), tint)


def cracking(frame=0):
    """Him cracking as the Unbound comes: light breaking through his shape, pieces of it lifting
    away."""
    img = kheperu(frame).copy()
    rnd = random.Random(5)
    cracks = [((16, 8), (14, 14), (16, 19), (13, 25)), ((19, 15), (22, 18), (24, 12)), ((10, 6), (7, 10), (9, 15)),
              ((22, 5), (26, 9), (24, 16))]
    cv = Canvas()
    cv.img = img
    for path in cracks:
        for a, b in zip(path, path[1:]):
            n = int(max(abs(b[0] - a[0]), abs(b[1] - a[1]))) + 1
            for i in range(n + 1):
                t = i / max(1, n)
                x, y = round(a[0] + (b[0] - a[0]) * t), round(a[1] + (b[1] - a[1]) * t)
                if img.getpixel((x, y))[3]:
                    cv.px(x, y, WHITE if (i + frame) % 3 else GOLD_HI)
                    if img.getpixel((x + 1, y))[3] and rnd.random() < .5:
                        cv.px(x + 1, y, GOLD[3], 200)
    # shards lifting away
    for k, (x, y) in enumerate(((5, 4), (27, 7), (4, 18), (28, 20), (11, 1), (22, 0))):
        if (k + frame) % 2 == 0:
            cv.px(x, y - frame, WHITE)
            cv.px(x + 1, y - frame, CYAN[2] if x < 16 else LIME[2])
    return img


# his colours as the void has them (void_form): the night with nothing in it for his robe and
# hood, dark violet feathers, violet light for his gold, a violet and a magenta flame for his two,
# the sun gone dark
VOID_COLOURS = {
    "ROBE": R("#030108", "#08030f", "#120828", "#22103e"),
    "VOID_FACE": R("#000000", "#020006", "#06020e", "#0c0618"),
    "DJET_W": R("#0c0420", "#1e0c44", "#3a1878", "#7a44c8"),
    "NEHEH_W": R("#16041e", "#320c46", "#5c1a78", "#a84ac8"),
    "COVERT": R("#0a0418", "#170830", "#261048", "#3c1c6a"),
    "GOLD": R("#3a1468", "#6a2aa8", "#9a50e0", "#d0a0ff"),
    "GOLD_HI": "#f0d8ff",
    "LAPIS": R("#0c0420", "#160a34", "#22104c", "#341a6c"),
    "TURQ": R("#2a0830", "#4a1050", "#7a2088", "#b040c0"),
    "SUN": R("#000000", "#030108", "#0a0414", "#1a0a2c"),
    "CYAN": R("#2a0a4a", "#5a1c98", "#a050f0", "#e8c8ff"),
    "LIME": R("#4a0a3a", "#9a1878", "#f050c8", "#ffc8f0"),
}
MIST = R("#2e1058", "#5a24a0", "#9446e0", "#d4a4ff")
ECLIPSE = R("#6a0c5a", "#b0209a", "#ff5ad0", "#ffd0f4")


def void_form(frame=0, cast=False):
    """His last form: himself undone into the void he came out of. His own shape, feather by
    feather (kheperu(), drawn in the void's colours), gone to the night with nothing in it but
    stars, his gold become violet light; the sun he rolled gone dark behind his head, an eclipse
    with a burning pink rim; his third eye open at last over his two; a violet flame and a
    magenta one in his hands; a galaxy turning where the kings' apron was; and all of him coming
    apart into purple mist off his wings' tips and his hem. Frames 0-2 breathe (his own frames);
    `cast` is his casting frame, the eclipse blazing and the galaxy wide."""
    f = frame % 3
    bob = (0, 1, 0)[f]
    g = globals()
    kept = {k: g[k] for k in VOID_COLOURS}
    g.update(VOID_COLOURS)
    try:
        img = kheperu(frame, cast=cast)
    finally:
        g.update(kept)
    cv = Canvas()
    cv.img = img
    # his robe's nebulae, his two lights' colours, gone to the void's
    for y in range(32):
        for x in range(32):
            p = img.getpixel((x, y))
            if p[3] and p[:3] in (C("#12546a")[:3], C("#3e6414")[:3]):
                cv.px(x, y, "#2a0e50" if x < 16 else "#3a0c40")
    # the eclipse's burning rim and the flares off it
    for k in range(40):
        a = k * 2 * math.pi / 40
        x, y = 16 + math.cos(a) * 6.6, 7.2 + bob + math.sin(a) * 6.6
        p = cv.get(int(x), int(y))
        if p[3] and sum(p[:3]) < 90:
            cv.px(x, y, ECLIPSE[3] if (k + f) % 4 == 0 else ECLIPSE[2])
    for k in range(10):
        a = k * 2 * math.pi / 10 + f * .3
        if (k + f) % 2 == 0 or cast:
            x, y = 16 + math.cos(a) * 8.0, 7.2 + bob + math.sin(a) * 8.0
            if not cv.get(int(x), int(y))[3]:
                cv.px(x, y, ECLIPSE[3] if cast else ECLIPSE[2])
    # the third eye, open at last; his two kept, cyan and lime (white when he casts)
    for (x, y, c) in ((15, 5, ECLIPSE[2]), (16, 5, ECLIPSE[1]), (15, 6, WHITE), (16, 6, ECLIPSE[3]), (15, 7, ECLIPSE[1]), (16, 7, ECLIPSE[0])):
        cv.px(x, y + bob, c)
    e1, e2 = (WHITE, WHITE) if cast else (CYAN[3], LIME[3])
    cv.px(14, 8 + bob, e1); cv.px(17, 8 + bob, e2)
    cv.px(14, 9 + bob, CYAN[1]); cv.px(17, 9 + bob, LIME[1])
    # a galaxy turning where the apron was
    for (x, y) in poly_mask([(14.6, 18.5 + bob), (17.4, 18.5 + bob), (18.0, 30.6), (14.0, 30.6)]):
        if cv.get(x, y)[3]:
            cv.px(x, y, VOID_COLOURS["ROBE"][1] if x < 16 else VOID_COLOURS["ROBE"][0])
    cx, cy = 16, 23
    for arm in range(2):
        for i in range(14):
            t = i / 13
            a = arm * math.pi + t * 3.4 + f * .8
            r = .5 + t * (3.6 if cast else 3.1)
            c = WHITE if t < .15 else ECLIPSE[3] if t < .4 else ECLIPSE[2] if t < .65 else MIST[2]
            cv.px(cx + math.cos(a) * r * .75, cy + math.sin(a) * r, c)
    cv.px(cx, cy, WHITE)
    # coming apart: motes of mist lifting off his edges, most of all his wings' tips and his hem
    shape = {(x, y) for y in range(32) for x in range(32) if cv.get(x, y)[3]}
    rnd = random.Random(47 + f)
    for (x, y) in sorted(shape):
        if (x, y - 1) in shape and (x - 1, y) in shape and (x + 1, y) in shape and (x, y + 1) in shape:
            continue
        far = abs(x + .5 - 16) > 9 or y > 26
        if rnd.random() < (.22 if far else .05):
            dx = 1 if x > 16 else -1 if x < 15 else 0
            nx, ny = x + dx * rnd.randint(1, 2), y - rnd.randint(1, 2)
            if (nx, ny) not in shape:
                cv.px(nx, ny, MIST[2] if rnd.random() < .55 else MIST[3] if rnd.random() < .7 else ECLIPSE[3])
    return cv.img


# =================================================================================================
# his flames let loose (the Two Flames): a spirit of each in a lamp of gold

def flame_spirit(ramp, frame=0, seed=0):
    """A flame of his let loose: a living flame with eyes, rising out of a floating lamp of gold."""
    cv = Canvas()
    f = frame % 3
    bob = (0, -1, 0)[f]
    for (x, y) in ell_mask(16, 30.5, 5, 1):
        cv.px(x, y, "#000000", 50)
    flame(cv, 16, 22 + bob, 20, 14, ramp, f, seed=seed)
    # eyes in the flame
    for ex in (13.5, 17.5):
        cv.px(ex, 15 + bob, "#04080c")
        cv.px(ex + 1, 15 + bob, "#04080c")
        cv.px(ex, 16 + bob, ramp[0])
    # the lamp: a shallow bowl of gold, a lapis band, a foot
    bowl = poly_mask([(9, 21.5 + bob), (23, 21.5 + bob), (21, 25 + bob), (11, 25 + bob)])
    cv.shade(bowl, GOLD, grad=lambda x, y: 3 if y < 23 + bob and x < 16 else 2 if x < 18 else 1)
    for x in range(10, 22):
        cv.px(x, 23 + bob, LAPIS[2] if x % 3 else TURQ[2])
    cv.shade(rect_mask(14, 25 + bob, 17, 26 + bob), GOLD)
    cv.shade(rect_mask(12.5, 27 + bob, 18.5, 27 + bob), GOLD)
    return cv.img


# =================================================================================================
# the keepers

VIOLET = R("#1c0a2e", "#36145a", "#5a2490", "#8a4ac8")      # Oryx's colour, on his Warden
IRONC = R("#14161c", "#262a34", "#3e4452", "#5e6676")


def _chain(cv, pts, f, ramp=IRONC):
    """A chain along the points: links alternately face-on and edge-on, catching the light."""
    k = 0
    for a, b in zip(pts, pts[1:]):
        n = int(max(abs(b[0] - a[0]), abs(b[1] - a[1]))) + 1
        for i in range(n):
            t = i / n
            x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            on = (k + f) % 3
            cv.px(x, y, ramp[3] if on == 0 else ramp[2] if on == 1 else ramp[0])
            k += 1


def warden(frame=0):
    """The Warden of the Seal: Oryx's jailer, a colossus of his white marble trimmed with gold, a
    faceless horned helm with a slit of turquoise light, his violet on its tabard, a seal burning
    on its breast, chains hung from it, the great key of the seal in its hand. Frames 0-2 its
    chains swing and its light breathes; 3 the key raised, the slit and the seal blazing."""
    cv = Canvas()
    f = frame % 3
    raised = frame == 3
    glow = TURQ[3] if raised or f == 1 else TURQ[2]
    for (x, y) in ell_mask(16, 30.6, 10, 1.3):
        cv.px(x, y, "#000000", 70)
    # the key of the seal: a gold rod, its bow an ankh's loop, held upright on its left (our right)
    kx = 26
    ky = -4 if raised else 0
    thick(cv, kx, 6 + ky, kx, 29 + ky, 1.6, GOLD)
    for (x, y) in ell_mask(kx, 4.2 + ky, 2.6, 2.6) - ell_mask(kx, 4.2 + ky, 1.2, 1.2):
        cv.px(x, y, GOLD[3] if x < kx else GOLD[2])
    cv.shade(rect_mask(kx - 2.5, 7 + ky, kx + 2.5, 7.8 + ky), GOLD)
    for y in (22, 25):
        cv.shade(rect_mask(kx + .5, y + ky, kx + 2.5, y + 1 + ky), GOLD)
    if raised:
        for k in range(6):
            a = k * math.pi / 3
            cv.px(kx + math.cos(a) * 4.6, 4.2 + ky + math.sin(a) * 4.6, TURQ[3])
    # legs: marble greaves, gold-trimmed sabatons
    for lx in (11.5, 17.5):
        cv.shade(rect_mask(lx, 23, lx + 3, 29), MARBLE, grad=lambda x, y: 3 if x == int(lx) else 2 if x < lx + 2 else 1)
        cv.shade(rect_mask(lx - .5, 29, lx + 3.5, 30), GOLD)
        cv.px(lx + 1, 25, GOLD[2])
    # the tabard: Oryx's violet, gold at its hem
    tab = poly_mask([(13, 18), (19, 18), (19.5, 28), (16, 29.5), (12.5, 28)])
    cv.shade(tab, VIOLET, grad=lambda x, y: 2 if x < 16 else 1)
    for (x, y) in tab:
        if (x, y + 1) not in tab:
            cv.px(x, y, GOLD[2])
    cv.px(15.5, 22, GOLD[3]); cv.px(15.5, 23, GOLD[2]); cv.px(14.5, 23, GOLD[2]); cv.px(16.5, 23, GOLD[2])
    # the body: a barrel of marble plate
    body = poly_mask([(8.5, 10.5), (23.5, 10.5), (22.5, 19), (9.5, 19)])
    cv.shade(body, MARBLE, grad=lambda x, y: 3 if x < 12 and y < 14 else 2 if x < 17 else 1)
    line(cv, 9.5, 19, 22.5, 19, GOLD[2])
    # the seal on its breast: a gold ring round a turquoise sign
    for (x, y) in ell_mask(16, 14.5, 3.2, 3.2) - ell_mask(16, 14.5, 2.1, 2.1):
        cv.px(x, y, GOLD[3] if x + y < 30 else GOLD[2])
    cv.shade(ell_mask(16, 14.5, 2.1, 2.1), TURQ)
    cv.px(15.5, 13.5, glow); cv.px(15.5, 14.5, glow); cv.px(14.5, 14.5, glow); cv.px(16.5, 14.5, glow); cv.px(15.5, 15.5, glow)
    if raised:
        cv.px(15.5, 14.5, WHITE)
    # chains across the breast and hanging from the arms, swinging
    sw = (0, 1, 0, -1)[frame % 4] * .5
    _chain(cv, [(9, 11), (13, 17.5), (19, 17.5), (23, 11)], f)
    # arms: marble, the left (ours) hanging, a chain from its wrist
    thick(cv, 7.5, 12, 6.5, 20, 3, MARBLE)
    cv.shade(rect_mask(5, 19, 8, 21), GOLD)
    _chain(cv, [(6.5, 21), (6 + sw, 24), (7 + sw, 27), (6 + sw * 2, 29)], f + 1)
    thick(cv, 24.5, 12, 25.5, 19 + ky * .5, 3, MARBLE)
    cv.shade(ell_mask(25.8, 19.5 + ky * .5, 1.8, 1.6), GOLD)
    # pauldrons: marble domes, gold rims, a horn's stub each
    for px_, d in ((8.5, -1), (23.5, 1)):
        m = ell_mask(px_, 11, 4, 3.2)
        cv.shade(m, MARBLE, grad=lambda x, y: 3 if y < 10 and x < px_ + 1 else 2 if y < 12 else 1)
        for (x, y) in m:
            if (x, y + 1) not in m:
                cv.px(x, y, GOLD[2])
        cv.px(px_ + d * 2, 8, MARBLE[3]); cv.px(px_ + d * 3, 7, MARBLE[2])
    # the helm: faceless, horned, a slit of turquoise light down its face
    helm = poly_mask([(12, 1.5), (20, 1.5), (21.5, 8), (19.5, 11), (12.5, 11), (10.5, 8)])
    cv.shade(helm, MARBLE, grad=lambda x, y: 3 if x < 14 else 2 if x < 18 else 1)
    for hx, d in ((12, -1), (20, 1)):
        line(cv, hx, 3, hx + d * 2.5, 1, GOLD[2])
        line(cv, hx + d * 2.5, 1, hx + d * 3, -1, GOLD[3])
    line(cv, 12.5, 8.5, 19.5, 8.5, GOLD[2])
    for y in range(3, 9):
        cv.px(15.5, y, glow if y < 8 else TURQ[1])
        cv.px(16.5, y, TURQ[1])
    if raised:
        for y in range(2, 10):
            cv.px(15.5, y, WHITE if y % 2 else TURQ[3])
    return cv.img


JACKAL = R("#050508", "#0e0e16", "#1c1c2a", "#34344a")


JACKAL_HEAD = [          # in profile, facing right: two tall ears, the long muzzle, his nemes behind
    "..hk..........",
    "..Kgk.hk......",
    "..Kgk.Kgk.....",
    "..KgkkKgk.....",
    ".lKKKKKKk.....",
    ".lhKKKKKKk....",
    "lgKKKeKKKKkk..",
    "lgKKKKKKKKKKKk",
    "lgkKKKKkkkkkkn",
    "lgkkKKk.......",
    "lgl.kk........",
    "glg...........",
]


def weigher(frame=0):
    """The Weigher of Stars: the jackal of the old myths who weighs the heart, drawn in profile as
    the old walls draw him, black with gold in his ears and eye, a striped nemes, the broad collar,
    a linen kilt. He holds the scales out before him, Ma'at's feather in one pan and a heart in the
    other, the beam swaying as they weigh; an ankh in his other hand. Frame 3 the pans flare."""
    cv = Canvas()
    f = frame % 3
    flare = frame == 3
    tilt = (0, 1, -1)[f] if not flare else 0
    for (x, y) in ell_mask(14, 30.6, 7, 1.2):
        cv.px(x, y, "#000000", 70)
    # legs in stride, black; gold sandals
    for lx, top in ((9, 25), (14, 25)):
        cv.shade(rect_mask(lx, top, lx + 2, 29), JACKAL, grad=lambda x, y, lx=lx: 2 if x == lx else 1)
        cv.shade(rect_mask(lx, 30, lx + 3, 30), GOLD)
    # the was sceptre upright in his back hand: a forked foot, a beast's head for its top
    for y in range(4, 30):
        cv.px(3, y, GOLD[3] if y % 5 else GOLD[2])
        cv.px(4, y, GOLD[1])
    cv.px(2, 30, GOLD[2]); cv.px(5, 30, GOLD[2]); cv.px(2, 29, GOLD[2]); cv.px(5, 29, GOLD[1])
    for (x, y, c) in ((3, 3, 3), (4, 2, 3), (5, 2, 2), (6, 3, 2), (2, 2, 3), (2, 1, 2)):
        cv.px(x, y, GOLD[c])
    thick(cv, 8, 14, 5, 19, 2, JACKAL)
    cv.shade(rect_mask(3, 18.5, 5.5, 19.5), JACKAL, grad=lambda x, y: 2)
    cv.px(5.5, 17.5, GOLD[2])
    # the kilt, white linen, gold belted, its front panel
    kilt = poly_mask([(7.5, 19.5), (16.5, 19.5), (18.5, 25.5), (6.5, 25.5)])
    cv.shade(kilt, LINEN, grad=lambda x, y: 3 if x < 10 else 2 if x < 15 else 1)
    for (x, y) in kilt:
        if (x - y) % 3 == 0 and y > 20:
            cv.px(x, y, LINEN[1])      # its pleats
    line(cv, 12, 20, 15, 25, GOLD[2])
    cv.shade(rect_mask(7.5, 19.2, 16.5, 19.8), GOLD)
    # the body
    torso = poly_mask([(7, 12.5), (17, 12.5), (16.2, 19.5), (7.8, 19.5)])
    cv.shade(torso, JACKAL, grad=lambda x, y: 3 if x < 9 and y < 15 else 2 if x < 12 else 1)
    _collar(cv, 12, 12.5, 5.6)
    # his front arm reaching out and up, the scales hanging from his fist
    thick(cv, 16, 14, 20, 15, 2, JACKAL)
    thick(cv, 20, 15, 23.5, 11, 1.8, JACKAL)
    cv.shade(rect_mask(19, 14, 20.5, 15), GOLD)
    hx, hy = 24.5, 10
    cv.shade(ell_mask(hx, hy, 1.5, 1.5), JACKAL, grad=lambda x, y: 3 if x < hx else 2)
    for (x, y) in ell_mask(hx, hy - 2.4, 1.3, 1.3) - ell_mask(hx, hy - 2.4, .5, .5):
        cv.px(x, y, GOLD[3])
    line(cv, hx, hy + 1, hx, hy + 3, GOLD[2])
    by = hy + 3.5
    left, right = (19.5, by + tilt), (29.5, by - tilt)
    line(cv, left[0], left[1], right[0], right[1], GOLD[3])
    line(cv, left[0], left[1] + 1, right[0], right[1] + 1, GOLD[1])
    cv.shade(ell_mask(hx, by + .5, 1.2, 1.2), GOLD)
    cv.px(hx - .5, by, GOLD_HI)
    for (bx, bby), load in ((left, "feather"), (right, "heart")):
        line(cv, bx - 1.5, bby + 1, bx, bby + 6, GOLD[1])
        line(cv, bx + 1.5, bby + 1, bx, bby + 6, GOLD[1])
        pan = poly_mask([(bx - 2.5, bby + 6), (bx + 2.5, bby + 6), (bx + 1.5, bby + 8), (bx - 1.5, bby + 8)])
        cv.shade(pan, GOLD, grad=lambda x, y, bx=bx: 3 if x < bx else 2)
        if load == "feather":
            # Ma'at's feather, standing in its pan, its tip curled over
            for y in range(int(bby + 1), int(bby + 6)):
                cv.px(bx + .5, y, WHITE if y % 2 else LINEN[2])
                cv.px(bx - .5, y, LINEN[1] if y % 2 else LINEN[2])
            cv.px(bx - .5, bby, WHITE)
            cv.px(bx - 1.5, bby + .5, LINEN[2])
        else:
            cv.shade(ell_mask(bx, bby + 4.4, 1.9, 1.7), RED, grad=lambda x, y, bx=bx: 3 if x < bx and y < bby + 4 else 2 if x < bx + 1 else 1)
            cv.px(bx - .5, bby + 2.5, RED[1]); cv.px(bx + .5, bby + 2.5, RED[1])
        if flare:
            c = CYAN[3] if load == "feather" else LIME[3]
            for k in range(6):
                a = k * math.pi / 3 + .5
                cv.px(bx + math.cos(a) * 3.8, bby + 4 + math.sin(a) * 4, c)
            cv.px(bx, bby - 1.5, WHITE)
    # his head
    ox, oy = 6, 0
    pal = {"k": JACKAL[1], "K": JACKAL[2], "h": JACKAL[3], "n": JACKAL[0], "g": GOLD[2],
           "l": LAPIS[2], "e": GOLD_HI if f == 1 or flare else GOLD[3]}
    for y, row in enumerate(JACKAL_HEAD):
        for x, ch in enumerate(row):
            if ch != ".":
                cv.px(ox + x, oy + y, pal[ch])
    cv.px(ox + 6, oy + 6, JACKAL[0])          # the brow over his eye
    line(cv, ox + 1, oy + 4, ox + 7, oy + 4, GOLD[2])    # his headband
    return cv.img


def mirror_ka(frame=0, flash=False):
    """The Mirror of the Ka: a great hand mirror of the old kind floating upright, a disc of
    silver in a gold rim, the Ka's raised arms over it, its handle a papyrus column with a
    Hathor's face; in the silver, the night, and an eye that looks about. `flash`: the silver
    blazing."""
    cv = Canvas()
    f = frame % 3
    for (x, y) in ell_mask(16, 30.6, 5, 1):
        cv.px(x, y, "#000000", 60)
    # the handle: a papyrus column, gold, flaring at its foot
    thick(cv, 16, 21, 16, 28, 2.4, GOLD)
    for y in (23, 25, 27):
        line(cv, 14.8, y, 17.2, y, GOLD[1])
    foot = poly_mask([(13, 28), (19, 28), (18, 30), (14, 30)])
    cv.shade(foot, GOLD)
    # Hathor's face where the handle meets the disc: a gold face, cow's ears
    cv.shade(ell_mask(16, 20, 2.3, 2), GOLD, grad=lambda x, y: 3 if x < 16 else 2)
    cv.px(13, 19, GOLD[2]); cv.px(19, 19, GOLD[2])
    cv.px(15, 20, LAPIS[0]); cv.px(17, 20, LAPIS[0])
    # the disc: silver in a gold rim
    cx, cy, r = 16, 10.5, 8.2
    for (x, y) in ell_mask(cx, cy, r + 1, r + 1) - ell_mask(cx, cy, r, r):
        cv.px(x, y, GOLD[3] if (x - cx) + (y - cy) < 0 else GOLD[2])
    face = ell_mask(cx, cy, r, r)
    if flash:
        cv.shade(face, SILVER, grad=lambda x, y: 3)
        for (x, y) in face:
            if (x + y) % 5 == 0:
                cv.px(x, y, WHITE)
        sparkle(cv, cx - 3, cy - 3, SILVER[3], big=True)
        sparkle(cv, cx + 4, cy + 2, SILVER[3])
    else:
        # the night in it, a gleam across the silver's edge
        for (x, y) in face:
            d = math.hypot(x + .5 - cx, y + .5 - cy) / r
            c = "#0a1028" if d < .55 else "#141c3e" if d < .8 else SILVER[1]
            if d >= .8 and (x - cx) + (y - cy) < -3:
                c = SILVER[2]
            cv.px(x, y, c)
        for k, (x, y) in enumerate(((cx - 4, cy - 4), (cx + 3, cy - 5), (cx + 5, cy - 2), (cx - 5, cy + 2), (cx + 2, cy + 5))):
            cv.px(x, y, WHITE if (k + f) % 3 else SILVER[2])
        # the eye, looking about
        lx = (-1, 0, 1)[f]
        for (x, y) in ell_mask(cx, cy, 3.6, 1.8):
            cv.px(x, y, SILVER[3])
        cv.shade(ell_mask(cx + lx, cy, 1.5, 1.5), TURQ)
        cv.px(cx + lx - .5, cy - .5, "#020408")
        cv.px(cx + lx + .5, cy - 1, WHITE)
    # the Ka's arms raised over the disc
    for side in (-1, 1):
        line(cv, cx + side * 1.5, cy - r - .5, cx + side * 4.5, cy - r - .5, GOLD[3])
        line(cv, cx + side * 4.5, cy - r - .5, cx + side * 4.5, cy - r - 3.5, GOLD[3])
        cv.px(cx + side * 4.5, cy - r - 4, GOLD[2])
    return cv.img


STARRY = R("#060a1e", "#0e1638", "#1a2658", "#2a3a7a")
HAIR = R("#030308", "#0a0a14", "#161624", "#262638")
SKIN = R("#5a3a24", "#8a5c38", "#b8845a", "#dcae80")
FEATHER = R("#0a1030", "#16245a", "#24408a", "#3a64b8")      # her long feathers, lapis of the night


def _goddess_wing(cv, side, droop, blaze):
    """A goddess's wing as the old walls paint them, spread from her raised arm: gold coverts along
    the arm, a row of short turquoise and lapis feathers, then the long feathers of the night, each
    its own, longer towards the tip, their ends gold; her hand at the wing's end, an ankh in it
    (her right hand) or a star of the hours."""
    s = side
    sx, sy, hx, hy = 16 + s * 3.5, 13.5, 16 + s * 14.8, 6.5 + droop * .5
    arm = lambda u: sy + (hy - sy) * u ** .8          # the arm's line, u 0 at her shoulder, 1 at the hand
    xs = range(int(sx) + 1, int(hx) + 1) if s > 0 else range(int(hx), int(sx))
    for x in xs:
        u = min(1, abs(x + .5 - sx) / abs(hx - sx))
        y0 = arm(u)
        k = int(abs(x + .5 - sx)) // 3                # which long feather
        col = int(abs(x + .5 - sx)) % 3               # 0 its lit side, 1 its middle, 2 the gap to the next
        length = 6.5 + 4.5 * u + droop * u
        tip = y0 + length + (.8 if col == 1 else 0)
        for y in range(int(y0), int(tip) + 1):
            d = y - y0
            if d < 1.6:
                c = GOLD[3] if (x + y) % 2 else LAPIS[3]
            elif d < 3.6:
                c = (TURQ[2], TURQ[3], TURQ[1])[col] if k % 2 else (LAPIS[3], LAPIS[3], LAPIS[1])[col]
            else:
                c = (FEATHER[3], FEATHER[2], FEATHER[0])[col]
                if y >= int(tip) - 1:
                    c = (GOLD_HI if blaze else GOLD[3], GOLD[2], GOLD[1])[col]
            cv.px(x, y, c)
        cv.px(x, int(y0), GOLD[3] if u < .8 else GOLD[2])
    # her hand, holding an ankh (her right hand) or a star of the hours
    cv.px(hx, hy, SKIN[2]); cv.px(hx - s, hy, SKIN[1])
    if s < 0:
        for (dx, dy, c) in ((0, -4, GOLD[3]), (-1, -3, GOLD[3]), (1, -3, GOLD[2]), (0, -2, GOLD[1]), (-1, -1, GOLD[3]),
                            (0, -1, GOLD[3]), (1, -1, GOLD[2]), (0, 0, GOLD[2]), (0, 1, GOLD[2])):
            cv.px(hx + dx, hy + dy, c)
    else:
        c = GOLD_HI if blaze else GOLD[3]
        for (dx, dy) in ((0, -4), (-1, -3), (0, -3), (1, -3), (0, -2), (-2, -3), (2, -3), (-1, -2), (1, -2)):
            cv.px(hx + dx, hy + dy, c)
        cv.px(hx, hy - 3, WHITE)


def hour_keeper(frame=0):
    """The Hour Keeper: a goddess of the night's hours, as the Duat's old tellers drew them. Her
    wings spread from her arms, gold, turquoise and the night's lapis; behind her head the ring of
    the hours, twelve marks on it and the hour running round it, the star of her name on its stem
    at its top; a sheath of the night set with stars in rows, as the sky goddess is, a red sash
    knotted at her waist; an ankh in one hand, a star in the other. Frames 0-2 the hour runs round
    and her wings breathe; 3 her star blazes."""
    cv = Canvas()
    f = frame % 3
    blaze = frame == 3
    for (x, y) in ell_mask(16, 30.6, 6, 1):
        cv.px(x, y, "#000000", 60)
    # the ring of the hours behind her head: bronze, twelve marks, the hour an orb running round it
    rcx, rcy, rr = 16, 8.5, 7.4
    for k in range(64):
        a = k / 64 * 2 * math.pi
        x, y = rcx + math.cos(a) * rr, rcy + math.sin(a) * rr
        cv.px(x, y, BRONZE[3] if math.cos(a + .8) > .3 else BRONZE[2])
        cv.px(rcx + math.cos(a) * (rr - 1), rcy + math.sin(a) * (rr - 1), BRONZE[1])
    for k in range(12):
        a = k * math.pi / 6 - math.pi / 2
        cv.px(rcx + math.cos(a) * rr, rcy + math.sin(a) * rr, WHITE if blaze else GOLD_HI if k % 3 == 0 else GOLD[3])
    ha = -math.pi / 2 + (f + 1) * math.pi * 2 / 3 + .35
    orb(cv, rcx + math.cos(ha) * rr, rcy + math.sin(ha) * rr, 1.3, TURQ)
    # her wings
    droop = (0, 1, 0)[f]
    _goddess_wing(cv, -1, droop, blaze)
    _goddess_wing(cv, 1, droop, blaze)
    # the sheath: the night, set with stars in rows, flaring at its hem
    dress = poly_mask([(13, 13), (19, 13), (19, 21), (21, 30), (11, 30), (13, 21)])
    cv.shade(dress, STARRY, grad=lambda x, y: 2 if x < 15 else 1)
    for y in range(15, 30, 3):
        for x in range(11 + (y // 3) % 2, 22, 3):
            if (x, y) in dress and (x - 1, y) in dress and (x + 1, y) in dress:
                tw = (x + y + f) % 5 == 0
                cv.px(x, y, WHITE if tw or blaze else GOLD[3])
                if tw:
                    cv.px(x, y - 1, GOLD[2]); cv.px(x, y + 1, GOLD[2])
    line(cv, 11, 30, 21, 30, GOLD[2])
    for x in range(11, 22):
        if (x + f) % 3 == 0:
            cv.px(x, 30, GOLD[3])
    # her belt and the red sash knotted at it
    cv.shade(rect_mask(13, 17, 18, 17), GOLD)
    for y in range(18, 27):
        cv.px(16 if y < 22 else 16 + (y - 21) // 3, y, CARNELIAN[2] if y % 2 else CARNELIAN[1])
    cv.px(15, 18, CARNELIAN[2]); cv.px(17, 18, CARNELIAN[1]); cv.px(16, 17, CARNELIAN[3])
    # the collar
    _collar(cv, 16, 12.5, 4.6)
    # her head: face, hair black to her shoulders banded with gold, kohl round her eyes
    hair = poly_mask([(12.5, 4.6), (19.5, 4.6), (20.5, 13), (11.5, 13)])
    cv.shade(hair, HAIR, grad=lambda x, y: 2 if x < 15 else 1)
    for y in (8, 11):
        line(cv, 12, y, 13, y, GOLD[2]); line(cv, 19, y, 20, y, GOLD[2])
    face = ell_mask(16, 8.5, 2.6, 3)
    cv.shade(face, SKIN, grad=lambda x, y: 3 if x < 16 else 2)
    cv.px(15, 8, HAIR[0]); cv.px(17, 8, HAIR[0]); cv.px(14, 7, SKIN[1]); cv.px(18, 7, SKIN[1])
    cv.px(16, 10, SKIN[1]); cv.px(15, 9, SKIN[3])
    line(cv, 12.5, 4.6, 19.5, 4.6, GOLD[2])
    cv.px(13, 4.6, GOLD[3]); cv.px(16, 4.6, GOLD_HI)
    # the star of her name on its stem, at the ring's top
    line(cv, 16, 2, 16, 4, GOLD[1])
    star_c = GOLD_HI if blaze or f == 1 else GOLD[3]
    for (x, y) in ((16, -1), (15, 0), (16, 0), (17, 0), (14, 1), (15, 1), (16, 1), (17, 1), (18, 1), (15, 2), (17, 2)):
        cv.px(x, y + 1, star_c if (x, y) != (16, 0) else WHITE)
    if blaze:
        for (x, y) in ((16, -1), (12, 2), (20, 2), (13, 5), (19, 5)):
            cv.px(x, y + 1, WHITE)
    return cv.img


PTAH_SKIN = R("#0c3a34", "#16605a", "#249080", "#5ac8b0")
STARMETAL = R("#10202c", "#22445a", "#3e7890", "#8cd2e8")


def _star(cv, sx, sy, r, f, burst=False):
    """A star in the making: four long points and four short, white-hot at its heart."""
    pts = []
    for k in range(8):
        a = k * math.pi / 4 - math.pi / 2
        n = r if k % 2 == 0 else r * .45
        pts.append((sx + .5 + math.cos(a) * n, sy + .5 + math.sin(a) * n))
    m = poly_mask(pts)
    cv.shade(m, CYAN, grad=lambda x, y: 3 if (x - sx) + (y - sy) < 0 else 2, rim=False)
    for (x, y) in m:
        if abs(x - sx) + abs(y - sy) <= 1:
            cv.px(x, y, WHITE)
    if f == 1 or burst:
        for k in range(8 if burst else 4):
            a = k * math.pi / (4 if burst else 2) + .4
            d = r + 2 + (k % 2)
            cv.px(sx + math.cos(a) * d, sy + math.sin(a) * d, WHITE if k % 2 else CYAN[3])


def starwright(frame=0, strike=False):
    """The Starwright: the smith of the gods, as Ptah was drawn, his skin the green of new things,
    a cap of lapis close on his head, a straight beard of gold; a smith's broad shoulders, bronze
    bracers, a leather apron studded with bronze over white linen, the djed of Ptah glowing at its
    middle. His hammer of star-metal raised over his shoulder, a star of his making held in his
    tongs, sparks coming off it. `strike`: the hammer down on the star, sparks bursting."""
    cv = Canvas()
    f = frame % 3
    for (x, y) in ell_mask(16, 30.6, 7, 1.1):
        cv.px(x, y, "#000000", 70)
    # legs: green, bronze greaves, gold sandals
    for lx in (12, 17):
        cv.shade(rect_mask(lx, 24, lx + 2, 29), PTAH_SKIN, grad=lambda x, y, lx=lx: 2 if x == lx else 1)
        cv.shade(rect_mask(lx, 26, lx + 2, 28), BRONZE, grad=lambda x, y, lx=lx: 3 if x == lx else 2 if y == 26 else 1)
        cv.shade(rect_mask(lx - (1 if lx < 16 else 0), 30, lx + 2 + (0 if lx < 16 else 1), 30), GOLD)
    # the linen kilt, then the apron over it: leather, bronze studs, the djed glowing at its middle
    kilt = poly_mask([(11, 19.5), (21, 19.5), (22, 24.6), (10, 24.6)])
    cv.shade(kilt, LINEN, grad=lambda x, y: 3 if x < 12 else 2 if x < 18 else 1)
    for (x, y) in kilt:
        if (x, y + 1) not in kilt:
            cv.px(x, y, GOLD[2] if x % 2 else GOLD[1])
    apron = poly_mask([(12.5, 19.5), (19.5, 19.5), (20, 27.5), (12, 27.5)])
    LEATHER = R("#1e1008", "#3a2210", "#583618", "#7a4e24")
    cv.shade(apron, LEATHER, grad=lambda x, y: 2 if x < 15 else 1)
    for (x, y) in apron:
        if (x, y + 1) not in apron or (x - 1, y) not in apron or (x + 1, y) not in apron:
            cv.px(x, y, BRONZE[2] if (x + y) % 2 else BRONZE[3])
    glow = CYAN[3] if f == 1 or strike else CYAN[2]
    for (x, y) in ((15, 21), (16, 21), (15, 22), (16, 22), (14, 23), (15, 23), (16, 23), (17, 23), (15, 24), (16, 24),
                   (14, 25), (15, 25), (16, 25), (17, 25), (15, 26), (16, 26)):
        cv.px(x, y, glow if y in (23, 25) or (x == 15 and y < 23) else CYAN[1])
    cv.px(15, 21, WHITE if f == 1 or strike else CYAN[3])
    # his belt
    cv.shade(rect_mask(10.5, 19, 21.5, 19.8), GOLD)
    cv.px(16, 19, TURQ[3]); cv.px(15, 19, TURQ[2])
    # the torso: broad, green, lit from the upper left
    torso = poly_mask([(9.5, 12.5), (22.5, 12.5), (21, 19.5), (11, 19.5)])
    cv.shade(torso, PTAH_SKIN, grad=lambda x, y: 3 if x < 12 and y < 15 else 2 if x < 16 else 1)
    line(cv, 12, 16.5, 15, 17, PTAH_SKIN[1]); line(cv, 17, 17, 20, 16.5, PTAH_SKIN[0])
    cv.px(16, 18, PTAH_SKIN[1]); cv.px(16, 17, PTAH_SKIN[1])
    # the arm with the tongs (his right, our left), the star held in them
    sx, sy = (6, 22) if not strike else (7, 24)
    thick(cv, 10.5, 14, 8.5, 18.5, 2.4, PTAH_SKIN)
    cv.shade(rect_mask(7.5, 17.5, 9.5, 19), BRONZE, grad=lambda x, y: 3 if x < 8 else 2)
    thick(cv, 8.5, 19, 10, 21.5, 1.8, PTAH_SKIN)
    line(cv, 9.5, 21.5, sx + 1.5, sy - 1, IRONC[3]); line(cv, 10.5, 22, sx + 2, sy, IRONC[1])
    _star(cv, sx, sy, 3.6, f, burst=strike)
    # the arm with the hammer, raised over his shoulder (down on the star, striking)
    thick(cv, 21.5, 14, 24, 17.5, 2.6, PTAH_SKIN)
    cv.shade(rect_mask(23, 16.5, 25, 18), BRONZE, grad=lambda x, y: 3 if y == 16 else 2)
    if not strike:
        thick(cv, 24, 17.5, 25, 11.5, 2.2, PTAH_SKIN)
        haft = [(25, 13), (22, 3)]
        line(cv, 25.5, 13.5, 22.5, 3.5, IRONC[2]); line(cv, 26.2, 13, 23.2, 3.2, IRONC[1])
        cv.px(24, 8, GOLD[3]); cv.px(25, 8, GOLD[2])
        head = poly_mask([(17.5, 0.5), (27.5, 0.5), (28, 5), (17, 5)])
        cv.shade(head, STARMETAL, grad=lambda x, y: 3 if y < 2 else 2 if y < 3 else 1)
        cv.shade(rect_mask(17, 0, 18, 5), GOLD, grad=lambda x, y: 3 if y < 2 else 2)
        cv.shade(rect_mask(27, 0, 28, 5), GOLD, grad=lambda x, y: 2 if y < 2 else 1)
        for x in range(19, 27):
            cv.px(x, 3, CYAN[3] if (x + f) % 3 else WHITE)
        cv.px(25, 11.5, PTAH_SKIN[3]); cv.px(25, 12.5, PTAH_SKIN[2])
        _ = haft
    else:
        thick(cv, 24, 17.5, 18, 16, 2.2, PTAH_SKIN)
        line(cv, 18, 16, 10, 21, IRONC[2]); line(cv, 18, 17, 10.5, 21.8, IRONC[1])
        head = poly_mask([(5, 16), (12, 16), (12.5, 20.5), (4.5, 20.5)])
        cv.shade(head, STARMETAL, grad=lambda x, y: 3 if y < 17 else 2 if y < 18 else 1)
        for x in range(6, 12):
            cv.px(x, 18.5, CYAN[3] if x % 2 else WHITE)
    # the collar, gold and turquoise
    _collar(cv, 16, 12.5, 5.6)
    # his head: green, the lapis cap close on it with its gold edge, the straight gold beard
    face = ell_mask(16, 8.4, 3, 3.2)
    cv.shade(face, PTAH_SKIN, grad=lambda x, y: 3 if x < 16 and y < 9 else 2 if x < 17 else 1)
    cap = {(x, y) for (x, y) in ell_mask(16, 7.2, 3.4, 3.4) if y < 7.4}
    cv.shade(cap, LAPIS, grad=lambda x, y: 3 if x < 15 else 2)
    for (x, y) in cap:
        if (x, y + 1) not in cap:
            cv.px(x, y, GOLD[3] if x < 16 else GOLD[2])
    cv.px(14, 8.5, "#041410"); cv.px(17, 8.5, "#041410")
    cv.px(14, 8, WHITE); cv.px(17, 8, "#cfeee6")
    for y in range(11, 14):
        cv.shade(rect_mask(15, y, 16, y), GOLD, grad=lambda x, yy: 3 if x < 16 else 2)
    cv.px(15, 14, GOLD[1]); cv.px(16, 14, GOLD[1])
    return cv.img


# =================================================================================================
# the trials' things

CARNELIAN = R("#4a0c0c", "#8a1e18", "#c4402a", "#f08a5a")
PLUME = R("#7a8498", "#c0c8d8", "#eaeef6", "#ffffff")

def wardstone(lit=False):
    """One of Oryx's wardstones, the Warden's anchors: a stele of his white marble, round-topped,
    banded in gold, his violet in its socket and a turquoise rune cut in it, on a stepped plinth
    of basalt; all of it on the square's middle line (x 16). Lit (a player by it), the rune burns
    white and motes of its light rise off it."""
    cv = Canvas()
    for (x, y) in ell_mask(16, 29.6, 8, 1.6):
        cv.px(x, y, "#000000", 70)
    # its plinth: two steps of gold-trimmed basalt
    cv.shade(rect_mask(9, 27, 22, 29), BLACK, grad=lambda x, y: 2 if y == 27 else 1)
    line(cv, 9, 27, 22, 27, GOLD[2])
    cv.shade(rect_mask(10, 25, 21, 26), BLACK, grad=lambda x, y: 3 if y == 25 else 2)
    # the stele, its round top
    body = poly_mask([(11, 25), (11, 11), (12, 7.5), (14, 5.8), (18, 5.8), (20, 7.5), (21, 11), (21, 25)])
    cv.shade(body, MARBLE, grad=lambda x, y: 3 if x < 13 else 2 if x < 18 else 1)
    for (x, y) in body:
        if (x, y - 1) not in body:
            cv.px(x, y, GOLD[3] if x < 16 else GOLD[2])
    for y in (11, 23):
        line(cv, 11, y, 20, y, GOLD[2])
        cv.px(11, y, GOLD[3])
    # the socket: Oryx's violet, in a gold ring
    for (x, y) in ell_mask(16, 8.8, 2, 1.6):
        cv.px(x, y, VIOLET[2] if not lit else VIOLET[3])
    cv.px(15, 8, VIOLET[3] if not lit else WHITE)
    # the rune: an eye over a cross-staff, the Warden's sign, two pixels across its middle
    rune = [(15, 14), (16, 14), (14, 15), (17, 15), (15, 16), (16, 16),
            (15, 17), (16, 17), (15, 18), (16, 18), (13, 18), (14, 18), (17, 18), (18, 18), (15, 19), (16, 19),
            (15, 20), (16, 20), (14, 21), (17, 21)]
    for (x, y) in rune:
        cv.px(x, y, (WHITE if (x + y) % 3 else TURQ[3]) if lit else TURQ[1] if x < 16 else TURQ[0])
    if lit:
        for (x, y) in rune:
            for dx in (1, -1):
                if (x + dx, y) not in rune and (x + dx, y) in body:
                    cv.px(x + dx, y, TURQ[2])
        for (x, y) in ((9, 20), (22, 16), (8, 12), (23, 9), (12, 3), (19, 2), (16, 0)):
            cv.px(x, y, TURQ[3] if (x + y) % 2 else WHITE)
        line(cv, 10, 25, 21, 25, TURQ[3])
    return cv.img


def star_of_weighing(frame=0):
    """A star of the weighing: one of four on the Hall's rim, a gold star of eight rays that turns
    and burns, white at its heart (it fires at the one carrying)."""
    cv = Canvas()
    a0 = frame * math.pi / 12
    for k in range(8):
        a = a0 + k * math.pi / 4
        long_ = k % 2 == 0
        n = 11 if long_ else 7
        w = 2.4 if long_ else 1.6
        tip = (16 + math.cos(a) * n, 16 + math.sin(a) * n)
        side = (math.cos(a + math.pi / 2) * w, math.sin(a + math.pi / 2) * w)
        ray = poly_mask([(16 + side[0], 16 + side[1]), tip, (16 - side[0], 16 - side[1])])
        lit_side = poly_mask([(16, 16), tip, (16 + side[0], 16 + side[1])])
        cv.shade(ray, GOLD, grad=lambda x, y: 1)
        cv.shade(ray & lit_side, GOLD, grad=lambda x, y: 3 if long_ else 2)
        cv.px(tip[0] - math.cos(a), tip[1] - math.sin(a), GOLD_HI)
    cv.shade(ell_mask(16, 16, 3.4, 3.4), GOLD, grad=lambda x, y: 3)
    for (x, y) in ell_mask(16, 16, 2, 2):
        cv.px(x, y, GOLD_HI)
    cv.px(15.5, 15.5, WHITE); cv.px(16, 16, WHITE)
    return cv.img


def feather_of_maat():
    """The feather of Ma'at, carried to the Weigher: the tall ostrich plume the heart is weighed
    against, white, its tip curling over, its quill gold, bound at its foot with a gold band."""
    cv = Canvas()
    vane = poly_mask([(15.2, 25), (12, 20), (11, 14), (12, 9), (14.5, 5.5), (18, 4.5), (20.5, 6), (19.5, 7.5),
                      (17.6, 7.2), (18, 12), (18.8, 18), (17, 25)])
    cv.shade(vane, PLUME, grad=lambda x, y: 3 if x < 14 else 2 if x < 17 else 1)
    for k in range(8):        # its barbs, swept down off the quill
        y = 9 + k * 2
        line(cv, 15, y, 12.5, y + 1.5, PLUME[1])
        line(cv, 16.5, y + .5, 18, y + 2, PLUME[1])
    for y in range(6, 28):
        x = 15.6 + (0.8 if y < 10 else 0) - (0.4 if y > 24 else 0)
        cv.px(x, y, GOLD[3] if y < 25 else GOLD[2])
    cv.shade(rect_mask(14, 25, 17, 26), GOLD)
    cv.px(15, 28, GOLD[1])
    cv.px(19.5, 6, WHITE)
    return cv.img


def heart_of_weighed():
    """A heart to be weighed: the ib as the old walls draw it, a squat vessel of carnelian with
    two small handles and a gold collar, a gleam of lime light in it, the life still there."""
    cv = Canvas()
    body = ell_mask(16, 19, 6.2, 6.6) | poly_mask([(12.5, 13), (19.5, 13), (18.5, 16), (13.5, 16)])
    cv.shade(body, CARNELIAN, grad=lambda x, y: 3 if (x - 16) + (y - 18) < -5 else 2 if (x - 16) + (y - 18) < 1 else 1)
    for side in (-1, 1):
        ring = ell_mask(16 + side * 6.6, 15.2, 1.5, 1.9) - ell_mask(16 + side * 6.6, 15.2, .5, .8)
        cv.shade(ring, CARNELIAN, grad=lambda x, y: 2)
    cv.shade(poly_mask([(13.5, 10), (18.5, 10), (18, 13.4), (14, 13.4)]), CARNELIAN, grad=lambda x, y: 2 if x < 16 else 1)
    for x in range(13, 20):
        cv.px(x, 13, GOLD[3] if x < 16 else GOLD[2])
        cv.px(x, 14, GOLD[1])
    for x in range(14, 19):
        cv.px(x, 9.5, GOLD[3])
    cv.px(17, 20, LIME[3]); cv.px(18, 21, LIME[2]); cv.px(17, 21, LIME[2])
    cv.px(13, 16, "#ffd0b0"); cv.px(12.5, 17, CARNELIAN[3])
    return cv.img


def reflection(frame=0):
    """A reflection of the Ka: what old clients see of a player's reflection (new ones draw the
    player's own look): his form silvered, see-through."""
    return spectral(kheperu(frame), (200, 214, 232))


def rift3(frame=0, sealed=True):
    """The Rift to Part III, sealed, left where he leaves: a gateway of the old temples, two gold
    pylon towers and a lintel with a winged sun; in it the night torn open, an eye beyond looking
    through, and across it the seal the old tombs were shut with: a cord, here of his light, cyan
    and lime, bound to a gold cartouche. Unsealed, the way into the Duat."""
    cv = Canvas()
    f = frame % 4
    for (x, y) in ell_mask(16, 30.4, 11, 1.2):
        cv.px(x, y, "#000000", 60)
    # the tear: the deep night, stars in it, its edges lit
    tear = poly_mask([(16, 6), (19.5, 11), (20.5, 18), (19.5, 25), (16, 29.5), (12.5, 25), (11.5, 18), (12.5, 11)])
    for (x, y) in tear:
        d = abs(x + .5 - 16) / 4.5
        cv.px(x, y, "#020308" if d < .45 else "#0a0e24" if d < .8 else "#16204a")
    for (x, y) in ((14, 9), (17, 24), (15, 27), (18, 10), (14, 23)):
        if (x, y) in tear:
            cv.px(x, y, WHITE if (x + y + f) % 3 else SILVER[1])
    for (x, y) in tear:
        if any((x + dx, y) not in tear for dx in (1, -1)):
            cv.px(x, y, CYAN[3] if x < 16 else LIME[3])
    # the eye beyond, opening and closing
    open_ = (0.4, 1.0, 1.6, 1.0)[f]
    for (x, y) in ell_mask(16, 15, 3.2, open_ + .3):
        cv.px(x, y, "#f2f6ff")
    if open_ > .6:
        cv.shade(ell_mask(16, 15, 1.2, min(1.2, open_)), LIME, grad=lambda x, y: 3)
        cv.px(15.5, 15, "#05030a")
    # the two towers: gold, battered inward, a lapis band and a glyph of his light each
    for side in (-1, 1):
        x0 = 16 + side * 6.5
        tower = poly_mask([(x0, 4), (x0 + side * 5, 4), (x0 + side * 6.5, 30), (x0 - side * .5, 30)])
        cv.shade(tower, GOLD, grad=lambda x, y, side=side: 3 if side < 0 and x < 6 else 2 if side < 0 else 1)
        for y in (9, 26):
            for (x, yy) in tower:
                if yy == y:
                    cv.px(x, yy, LAPIS[2])
        gx = x0 + side * 2.8
        for (dx, dy) in ((0, 0), (-1, 1), (1, 1), (0, 1), (0, 2), (0, 3), (0, 4)):
            cv.px(gx + dx, 14 + dy, (CYAN if side < 0 else LIME)[3 if (f + dy) % 4 < 2 else 2])
    # the lintel, a winged sun on it
    cv.shade(rect_mask(8, 2.5, 24, 5), GOLD, grad=lambda x, y: 3 if y < 3.5 else 2)
    line(cv, 8, 5.5, 24, 5.5, GOLD[0])
    cv.shade(ell_mask(16, 3.6, 1.6, 1.6), RED)
    cv.px(15.5, 3, RED[3])
    for side in (-1, 1):
        for k in range(5):
            cv.px(16 + side * (2.5 + k), 3.4 + (k * .15), TURQ[3] if k % 2 else LAPIS[3])
    if not sealed:
        return cv.img
    # the seal: a cord of light from tower to tower, sagging, pulsing, bound to the cartouche
    for x in range(9, 24):
        sag = 21 + 1.6 * (1 - ((x - 16) / 7.5) ** 2)
        lit = (x + f * 2) % 6 < 3
        ramp = CYAN if x < 16 else LIME
        cv.px(x, sag, ramp[3] if lit else ramp[2])
        cv.px(x, sag + 1, ramp[1])
    cart = ell_mask(16, 22.6, 2.2, 3.2)
    cv.shade(cart, GOLD, grad=lambda x, y: 3 if x < 16 and y < 22 else 2)
    for (x, y) in cart:
        if (x, y + 1) not in cart:
            cv.px(x, y, GOLD[0])
    cv.px(15.5, 21.5, LAPIS[2]); cv.px(15.5, 22.5, LAPIS[3]); cv.px(15.5, 23.5, LAPIS[2])
    return cv.img


def seal(frame=0):
    """A way he hasn't opened, 8x8: a lattice of his light across it, its crossings running
    along it."""
    cv = Canvas(8, 8)
    for y in range(8):
        for x in range(8):
            u, v = (x + y + frame) % 4, (x - y + frame * 3) % 4
            if u == 0 and v == 0:
                cv.px(x, y, WHITE, 230)
            elif u == 0 or v == 0:
                cv.px(x, y, CYAN[3] if u == 0 else LIME[3], 150)
    return cv.img


# =================================================================================================
# the minion and the shots, 16x16: shots point right, the way they fly

def _halo(cv, m, c, a=80, r=1):
    """A soft glow `r` pixels round a shot, under nothing already drawn (the Crucible's)."""
    a = min(255, a + 40)
    ring = {(x + dx, y + dy) for (x, y) in m for dx in range(-r, r + 1) for dy in range(-r, r + 1)} - m
    for (x, y) in ring:
        if not cv.get(x, y)[3]:
            cv.px(x, y, c, a)


def ember_of_neheh(frame=0):
    """Ember of Neheh, 16x16: a little lime fire of the cycling time, three tongues and a face of
    sparks, that drifts and flickers; frame 3 it flares to shoot."""
    cv = Canvas(16, 16)
    f = frame % 3
    flare = frame == 3
    flame(cv, 4.5, 14.5, 6 + (f == 1), 3.6, LIME, f, seed=2, lean=-.3)
    flame(cv, 11.5, 14.5, 6 + (f == 2), 3.6, LIME, f, seed=5, lean=.3)
    flame(cv, 8, 15, 13.5 if flare else 11.5, 7.5, LIME, f, seed=9)
    cv.px(6.5, 10, "#0a1a02"); cv.px(9.5, 10, "#0a1a02")
    cv.px(6.5, 9, WHITE); cv.px(9.5, 9, WHITE)
    if flare:
        for (x, y) in ((1, 5), (14, 4), (8, 0)):
            cv.px(x, y, LIME[3])
    return cv.img


# his shots' lights (and the Hour Keeper's orb's), five tones each, root to heart: deeper and
# less neon than the figures' ramps, his sun's gold at the hearts of his
DJET_L = R("#0b2546", "#13508c", "#2490cc", "#5cc6f0", "#c4f0ff")
NEHEH_L = R("#1a3606", "#3e7410", "#78b424", "#b4e04c", "#eefcb8")
SUN_L = R("#6a3e08", "#b0700e", "#e8a824", "#ffd664", "#fff6d0")
LAPIS_L = R("#0a1238", "#16245e", "#22388c", "#3654b8", "#6a8ee0")
TWI_L = R("#1e0a3a", "#3c1670", "#6a2cae", "#a066e0", "#e8ccff")
SILVER_L = R("#2a3448", "#4a5a78", "#7a90b0", "#b4c8e0", "#eef6ff")
GOLD_L = R("#5a3a08", "#8e6214", "#c89428", "#ecc454", "#fff0b0")


def _mask_of(cv):
    return {(x, y) for y in range(cv.h) for x in range(cv.w) if cv.get(x, y)[3]}


def _depth(m):
    """How far in from the shape's edge each of its pixels is (0 on the edge)."""
    depth, layer, k = {}, set(m), 0
    while layer:
        edge = {(x, y) for (x, y) in layer if any((x + dx, y + dy) not in layer for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))}
        for q in edge:
            depth[q] = k
        layer -= edge
        k += 1
    return depth


def _comet(cv, ramp, hx, hr, tail, wave=0.0, fork=0.0, seed=0, heart=None):
    """A fire flying head first (right): a round head at (hx, 8), radius hr, tapering back over
    `tail` pixels, its tail weaving by `wave` and forking `fork` apart at its end into two licks.
    Shaded from its edge in: the ramp's deep tones only at the rim, brighter inward, a white (or
    `heart`) heart in its head."""
    m = set()
    for y in range(16):
        for x in range(16):
            px, py = x + .5, y + .5
            dx = px - hx
            if dx >= 0:
                if math.hypot(dx * 1.2, py - 8) <= hr:
                    m.add((x, y))
                continue
            t = -dx / tail
            if t > 1:
                continue
            w = hr * (1 - t) ** 1.1
            mid = 8 + math.sin(t * 4.4 + seed) * wave * t
            for side in ((-1, 1) if fork else (0,)):
                c = mid + side * fork * t ** 1.6
                if abs(py - c) <= max(.55, w * (1 - .35 * (fork > 0) * t)):
                    m.add((x, y))
    depth = _depth(m)
    for (x, y) in m:
        d = depth[(x, y)]
        lv = 1 if d == 0 else 2 if d == 1 else 3
        if d == 0 and x + .5 < hx - tail * .6:
            lv = 0
        cv.px(x, y, ramp[lv])
    for (x, y) in ell_mask(hx + .4, 8, hr * .5, hr * .4):
        if (x, y) in m and depth[(x, y)] >= 1:
            cv.px(x, y, ramp[4])
    for (x, y) in ell_mask(hx + .6, 8, hr * .28, hr * .22):
        cv.px(x, y, heart or WHITE)
    return m


def djet_shard():
    """Djet, the time that stands still: a long shard of ice-blue crystal, cut in four facets
    (the upper ones catching the light), a white ridge down its middle, its tip white-hot with his
    sun's gold; frost flaking off behind it."""
    cv = Canvas(16, 16)
    tip, back, y0, y1 = 15.5, 1.5, 5.2, 10.8
    upper = poly_mask([(back, 8), (back + 3, y0), (tip - 4, y0), (tip, 8)])
    lower = poly_mask([(back, 8), (back + 3, y1), (tip - 4, y1), (tip, 8)])
    for (x, y) in lower:
        cv.px(x, y, DJET_L[1] if x < 8 else DJET_L[2])
    for (x, y) in upper:
        cv.px(x, y, DJET_L[3] if x < 9 else DJET_L[4] if y < 7 else DJET_L[3])
    # the facets' edges and the ridge
    for x in range(3, 15):
        cv.px(x, 7.5, DJET_L[4])
    for x in range(5, 12):
        cv.px(x, 8.5, DJET_L[2])
    cv.px(9, 5, DJET_L[4]); cv.px(9, 10, DJET_L[1])
    # the tip: white, a fleck of gold
    for x in (13, 14):
        cv.px(x, 7.5, WHITE)
    cv.px(15, 7.5, SUN_L[4])
    # frost behind it
    for (x, y, a) in ((0, 7, 150), (1, 9, 190), (0, 10, 110)):
        cv.px(x, y, DJET_L[3], a)
    m = upper | lower
    _halo(cv, m, DJET_L[2], 30)
    return cv.img


def djet_waiting():
    """A Djet shard hanging still, harmless until it moves: the shard dim and hollow, its edges
    still lit, and ahead of its tip an arrowhead of white light pointing the way it will fly."""
    cv = Canvas(16, 16)
    m = poly_mask([(.5, 8), (3, 5.6), (7.5, 5.6), (10.5, 8), (7.5, 10.4), (3, 10.4)])
    inner = poly_mask([(2.5, 8), (3.8, 6.8), (7, 6.8), (8.6, 8), (7, 9.2), (3.8, 9.2)])
    for (x, y) in m:
        cv.px(x, y, DJET_L[0] if (x, y) in inner else DJET_L[3] if y < 8 else DJET_L[2])
    for k in range(4):
        cv.px(11 + k, 4.5 + k, DJET_L[4] if k < 2 else WHITE)
        cv.px(11 + k, 11.5 - k, DJET_L[4] if k < 2 else WHITE)
    cv.px(15, 7.5, WHITE)
    cv.px(15, 8, WHITE)
    _halo(cv, m, DJET_L[2], 30)
    return cv.img


def minute_hand():
    """The Hour Keeper's minute hand: a slim gold needle with a pointed tip and a ring at its root,
    like a clock's hand flying point first."""
    cv = Canvas(16, 16)
    blade = poly_mask([(4, 7.2), (12, 7.2), (15.5, 8), (12, 8.8), (4, 8.8)])
    cv.shade(blade, GOLD, grad=lambda x, y: 3 if y < 8 else 1)
    line(cv, 5, 8, 14, 8, GOLD_HI)
    ring = ell_mask(3, 8, 2.4, 2.4) - ell_mask(3, 8, 1.1, 1.1)
    cv.shade(ring, GOLD, grad=lambda x, y: 3 if x + y < 11 else 2)
    tail = poly_mask([(0, 7.4), (1.2, 7.4), (1.2, 8.6), (0, 8.6)])
    cv.shade(tail, GOLD, grad=lambda x, y: 2)
    _halo(cv, blade | ring, GOLD[2], 50)
    return cv.img


def hour_orb():
    """The Hour Keeper's orbs: a small world of her orrery, silver-blue lit from the upper left,
    girdled by a broad band of gold, tilted across its face."""
    cv = Canvas(16, 16)
    cx, cy, r = 8, 8, 5.6
    ball = ell_mask(cx, cy, r, r)
    for (x, y) in ball:
        d = math.hypot(x + .5 - cx + 1.8, y + .5 - cy + 1.8)
        cv.px(x, y, SILVER_L[4] if d < 1.8 else SILVER_L[3] if d < 3.8 else SILVER_L[2] if d < 6.2 else SILVER_L[1])
    # its band: a tilted great circle's near half, two pixels broad
    for k in range(60):
        a = k * math.pi / 59
        for lift in (0.0, 0.9):
            bx, by = math.cos(a) * r, math.sin(a) * r * .36 + lift
            x, y = cx + bx * .93 - by * .36, cy + bx * .36 + by * .93
            if (int(x), int(y)) in ball:
                cv.px(x, y, GOLD_L[4] if x < cx - 2 else GOLD_L[3] if x < cx + 2 else GOLD_L[2])
    cv.px(cx - 2.5, cy - 2.8, WHITE)
    _halo(cv, ball, SILVER_L[2], 30)
    return cv.img


def neheh_flame():
    """Neheh, the time that comes round again: a green-gold flame flying head first, two tongues
    streaming back and curling, its heart his sun's white gold."""
    cv = Canvas(16, 16)
    m = _comet(cv, NEHEH_L, 10.5, 4.4, 10.5, wave=1.2, fork=2.2, seed=0.6, heart=SUN_L[4])
    _halo(cv, m, NEHEH_L[2], 30)
    return cv.img


def kheperu_spiral():
    """The Twinflame Orb: his sun with his two lights round it, Djet's blue crescent over it and
    Neheh's green under, the sun's gold heart between them."""
    cv = Canvas(16, 16)
    cx, cy, r = 8, 8, 5.6
    m = ell_mask(cx, cy, r, r)
    for (x, y) in m:
        px, py = x + .5 - cx, y + .5 - cy
        d = math.hypot(px, py)
        # the two lights wind round it: the boundary between them a slanted S
        s = py - px * .55 + math.sin(math.atan2(py, px) * 2) * .6
        ramp = DJET_L if s < 0 else NEHEH_L
        lv = 2 if d > 4.6 else 3 if d > 3.6 else 4
        if (px + py) < -3:
            lv = min(4, lv + 1)
        if (px + py) > 3.5:
            lv = max(1, lv - 1)
        cv.px(x, y, ramp[lv])
    for (x, y) in ell_mask(cx, cy, 2.6, 2.6):
        d = math.hypot(x + .5 - cx, y + .5 - cy)
        cv.px(x, y, SUN_L[2] if d > 2.0 else SUN_L[3] if d > 1.2 else SUN_L[4])
    cv.px(6, 6, WHITE)
    _halo(cv, m, "#6a8a7a", 20)
    return cv.img


def _sba(cv, cx, cy, r, ramp, a0=-math.pi / 2):
    """The star as the old walls write it: five points."""
    pts = []
    for k in range(10):
        a = a0 + k * math.pi / 5
        rr = r if k % 2 == 0 else r * .42
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    m = poly_mask(pts)
    cv.shade(m, ramp, grad=lambda x, y: 3 if (x - cx) + (y - cy) < -1 else 2)
    return m


def unbound_flame():
    """The finale's: both his flames let loose and braided together, a white-gold head and two
    strands, blue and green, twisting round each other behind it."""
    cv = Canvas(16, 16)
    hx = 10.5
    pts = []
    for t100 in range(0, 101):
        t = t100 / 100
        x = hx - 1 - t * 9.8
        for k, ramp in ((0, DJET_L), (1, NEHEH_L)):
            ph = t * 6.8 + k * math.pi
            y = 8 + math.sin(ph) * 2.3 * min(1, t * 2.2)
            w = 1.9 * (1 - t) + .6
            pts.append((math.cos(ph), x, y, w, ramp))
    # the far strand first, the near over it
    for (depth, x, y, w, ramp) in sorted(pts, key=lambda q: q[0]):
        for (px, py) in ell_mask(x, y, w * .62, w * .62):
            lit = 4 if depth > .3 and w > 1.4 else 3 if depth > -.3 else 2
            cv.px(px, py, ramp[lit])
    for (x, y) in ell_mask(hx + .5, 8, 3.7, 3.4):
        d = math.hypot(x + .5 - hx - .5, y + .5 - 8)
        cv.px(x, y, SUN_L[2] if d > 2.8 else SUN_L[3] if d > 1.8 else SUN_L[4])
    for (x, y) in ell_mask(hx + 1.2, 7.4, 1.3, 1.1):
        cv.px(x, y, WHITE)
    m = _mask_of(cv)
    _halo(cv, m, SUN_L[2], 30)
    return cv.img


def shot(kind):
    cv = Canvas(16, 16)
    if kind == "Wardlight":
        # the Warden's walls: a turquoise light in a gold ward
        ward = poly_mask([(8, 2), (14, 8), (8, 14), (2, 8)])
        cv.shade(ward, GOLD, grad=lambda x, y: 3 if x + y < 15 else 1)
        inner = poly_mask([(8, 4), (12, 8), (8, 12), (4, 8)])
        cv.shade(inner, TURQ, grad=lambda x, y: 3 if x + y < 14 else 2)
        cv.px(8, 8, WHITE); cv.px(7, 7, WHITE)
        _halo(cv, ward, TURQ[2], 60)
    elif kind == "Star Ember":
        # the Starwright's: a spark of a forged star, white-hot, cyan-edged, four-pointed
        m = poly_mask([(8, 1.5), (9.3, 6.7), (14.5, 8), (9.3, 9.3), (8, 14.5), (6.7, 9.3), (1.5, 8), (6.7, 6.7)])
        cv.shade(m, CYAN, grad=lambda x, y: 3)
        for (x, y) in ell_mask(8, 8, 2, 2):
            cv.px(x, y, WHITE)
        for (x, y) in ((3, 3), (12, 3), (3, 12), (12, 12)):
            cv.px(x, y, GOLD[3])
        _halo(cv, m, CYAN[2], 50)
    elif kind == "Hour Spark":
        # the Hour Keeper's: a gold star of the hours with a short trail behind it
        for x, a in ((1, 110), (3, 160), (5, 210)):
            cv.px(x, 8, GOLD[2], a)
        m = _sba(cv, 9.5, 8.4, 5.6, GOLD, a0=0)
        cv.px(9.5, 8, WHITE); cv.px(10, 8, GOLD_HI)
        _halo(cv, m, GOLD[3], 50)
    elif kind == "Unbound Flame":
        return unbound_flame()
    return cv.img


def ray(ramp):
    """A beam's segment: a band of light, white at its core; fired close, they make a beam."""
    cv = Canvas(16, 16)
    for x in range(16):
        cv.px(x, 5, ramp[1])
        cv.px(x, 6, ramp[2])
        cv.px(x, 7, ramp[3] if x % 4 else WHITE)
        cv.px(x, 8, WHITE if x % 4 else ramp[3])
        cv.px(x, 9, ramp[2])
        cv.px(x, 10, ramp[1])
    return cv.img


def seal_slam():
    """The Warden's slam: a crescent of the seal's light, rolling head first, gold round a white-hot
    turquoise heart, its horns swept back."""
    cv = Canvas(16, 16)
    outer = ell_mask(8.5, 8, 7, 7.5)
    bite = ell_mask(3.5, 8, 6.2, 6.6)
    m = {q for q in outer if q not in bite}
    cv.shade(m, GOLD, grad=lambda x, y: 3 if x >= 12 else 2 if x >= 9 else 1)
    for (x, y) in m:
        # the heart of the wave, along its leading edge
        if math.hypot(x + .5 - 8.5, y + .5 - 8) > 5.6 and abs(y + .5 - 8) < 4.5:
            cv.px(x, y, TURQ[3] if abs(y + .5 - 8) > 2 else WHITE)
    _halo(cv, m, GOLD[3], 70)
    return cv.img


def ammit_fang():
    """A fang of Ammit, the devourer: ivory, curved, flying point first, green with the swamp at
    its root."""
    cv = Canvas(16, 16)
    m = poly_mask([(1.5, 5), (6, 5.5), (11, 6.5), (15.5, 8.5), (11, 9.8), (6, 10), (1.5, 10.5)])
    ivory = ("#8a7a5a", "#c8b88e", "#ece0be", "#fffaf0")
    cv.shade(m, ivory, grad=lambda x, y: 3 if y < 7 else 2 if y < 9 else 1)
    for (x, y) in m:
        if x <= 3:
            cv.px(x, y, "#2f7a52" if y % 2 else "#3cc8a0")
    cv.px(14, 8, WHITE)
    _halo(cv, m, "#3cc8a0", 50)
    return cv.img


def mirror_shard():
    """A shard of the Mirror: a sliver of the silver flying point first, the night caught in it,
    its two edges throwing back cyan and lime."""
    cv = Canvas(16, 16)
    m = poly_mask([(1, 6), (7, 4), (15.5, 8), (7, 12), (2, 10)])
    cv.shade(m, SILVER, grad=lambda x, y: 3 if y < 8 else 2)
    for (x, y) in poly_mask([(4, 7.5), (9, 6.5), (12, 8), (9, 9.5), (4, 9)]):
        cv.px(x, y, "#141c3e")
    for (x, y) in m:
        if (x, y - 1) not in m:
            cv.px(x, y, CYAN[3])
        elif (x, y + 1) not in m:
            cv.px(x, y, LIME[3])
    cv.px(14, 8, WHITE); cv.px(8, 7, WHITE)
    _halo(cv, m, SILVER[2], 50)
    return cv.img


def lapis_bead():
    """A bead of the Narrow Way's walls: lapis lazuli cut long, as an old collar's beads, its
    blue flecked with pyrite's gold, capped in gold at both ends, falling point first. Fired side
    by side, row after row, they make the walls of the way."""
    cv = Canvas(16, 16)
    body = ell_mask(8, 8, 6.2, 3.6)
    cv.shade(body, LAPIS_L, grad=lambda x, y: 3 if y < 7 else 2 if y < 9 else 1)
    for (x, y) in ((5, 7), (9, 9), (11, 6), (7, 10), (12, 8)):
        if (x, y) in body:
            cv.px(x, y, GOLD_L[4] if (x + y) % 2 else GOLD_L[3])
    # the gold caps
    for (x, y) in body:
        if x <= 2 or x >= 13:
            cv.px(x, y, GOLD_L[3] if y < 8 else GOLD_L[2])
    for y in range(6, 11):
        if (3, y) in body:
            cv.px(3, y, GOLD_L[1])
        if (12, y) in body:
            cv.px(12, y, GOLD_L[1])
    cv.px(6, 6, LAPIS_L[4]); cv.px(7, 6, WHITE)
    cv.px(14, 8, GOLD_L[4])
    _halo(cv, body, LAPIS_L[2], 30)
    return cv.img


def twilight_wisp():
    """A wisp of his twilight (the Narrow Way's wavy shots): violet fire flying head first, a
    rose-white heart, its tongues' last licks his blue and green."""
    cv = Canvas(16, 16)
    m = _comet(cv, TWI_L, 10.5, 4.0, 10.5, wave=1.6, fork=2.4, seed=2.4, heart="#fde8ff")
    for (x, y) in m:
        if x <= 2:
            cv.px(x, y, DJET_L[3] if y < 8 else NEHEH_L[3])
    _halo(cv, m, TWI_L[2], 30)
    return cv.img


def lone_sun(frame=0):
    """What's left of him while his forms fight (the Many Forms, alt texture 4): only the sun he
    rolls, blazing alone in the void at the dais's middle, a mote of each of his lights going
    round it."""
    cv = Canvas()
    f = frame % 3
    _sun(cv, 16, 17, 5.5, f, blaze=True)
    for k, ramp in ((0, CYAN), (1, LIME)):
        a = f * 2 * math.pi / 3 + k * math.pi
        x, y = 16 + math.cos(a) * 10, 17 + math.sin(a) * 6
        cv.px(x, y, ramp[3])
        cv.px(x + 1, y, ramp[2])
        cv.px(x, y + 1, ramp[2])
    return cv.img


def sun_orb(frame=0):
    """The sun he rolls (the Rebirth), out on its own: a great disc of gold lit from the upper left,
    its rays turning as it rolls, a ring of his two lights round its rim."""
    cv = Canvas()
    f = frame % 3
    _sun(cv, 16, 16, 9.5, f, blaze=True)
    for k in range(12):
        a = k * math.pi / 6 + f * math.pi / 18
        cv.px(16 + math.cos(a) * 13.5, 16 + math.sin(a) * 13.5, (CYAN if k % 2 else LIME)[3])
    return cv.img
