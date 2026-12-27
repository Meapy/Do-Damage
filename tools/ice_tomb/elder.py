"""The Elder Ice Tomb's colours, and what the Elder Court, its keepers and its dead wear on top
(tools/build_elder_ice_tomb.py). Importing this changes what the regular tomb's art (court.py, dead.py,
props.py, shots.py, art.py) draws with, in this run only: its materials and every colour it names are
taken through `body` (or `tile` for floors and walls, `bright` for shots), so the poses, shapes and
cells are the regular tomb's; its figures get their own pose before a strike and a second step
(court.POSE). Never import it from build_ice_tomb.py."""
import colorsys
import math
import os

from PIL import Image

import black_between.small as small
import crucible.forge as forge
from crucible.forge import Figure, ramp
from ice_tomb import art, court, dead, props, shots

_rgb, _c = forge.rgb, small.C


def _curve(c, dark, sat, blue=0.0, gold=1.0):
    r, g, b = c[:3]
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    deg = h * 360
    if s < .06 and v > .85:             # white: the coldest there is
        return int(r * .95), int(g * .98), b
    v2 = v * (1 - dark * (1 - v ** 1.6))  # the darks deepen, the glints stay
    if 165 <= deg <= 250:               # ice: from sky blue towards midnight
        deg += (232 - deg) * blue * (1 - v * .6)
        s = min(1, s * sat + .03)
    elif 18 <= deg <= 60:               # gold, gone old
        deg, s, v2 = deg - 5, min(1, s * 1.05), v2 * gold
    else:                               # the aurora, dusk, the Reaver's red
        s = min(1, s * sat)
    r, g, b = colorsys.hsv_to_rgb((deg % 360) / 360, s, v2)
    return int(round(r * 255)), int(round(g * 255)), int(round(b * 255))


def body(c):
    return _curve(c, .52, 1.16, .45, .92)


def tile(c):
    return _curve(c, .5, 1.12, .35, .85)


def bright(c):
    return _curve(c, .22, 1.2, .3)


COLOUR = [body]   # what the colours named while drawing go through


# -- the materials: lists made once by ramp(), changed where they stand
_seen = {}
for _mod, _by in ((court, body), (dead, body), (props, body), (shots, bright), (art, tile)):
    for _name, _mat in list(vars(_mod).items()):
        if _name.isupper() and isinstance(_mat, list) and _mat and isinstance(_mat[0], tuple) and id(_mat) not in _seen:
            _seen[id(_mat)] = _mat
            _mat[:] = [tuple(_by(c)) for c in _mat]

# -- and every colour named in the drawing itself
forge.rgb = lambda h: COLOUR[0](_rgb(h)) if isinstance(h, str) else tuple(h)
small.C = art.C = lambda c: tile(_c(c)) if isinstance(c, str) else _c(c)


def _with(colour, fn):
    def drawn(*a, **k):
        was, COLOUR[0] = COLOUR[0], colour
        try:
            return fn(*a, **k)
        finally:
            COLOUR[0] = was
    return drawn


shots.shots = _with(bright, shots.shots)
court.POSE["lively"] = True


# =================================================================================================
# what the Court and its keepers wear on top: drawn behind them (crowns and spines of older ice)
# and over them (their eyes alight, stars, winter showing through the cracks)
# raised by a Necromantic Relic, all of that light is soul-fire instead (raised())
RAISED = [False]
SOUL = ("#2fd29a", "#7dffcf", "#148c5e")     # the light, its wisps, the glow behind them
DEEP = ramp("#02061a", "#0a1c48", "#163a80", "#2c66b8", "#6cace8", "#d8f2ff")
# what a body that's been dead a while comes in, dark to light, and what its lights burn as now
GRAVE = ("#080c10", "#1a2428", "#36443f", "#6c7c6c", "#aeb89c", "#eef4dc")
SPIRIT = ("#04241e", "#0a5a48", "#16a07c", "#4ce4b0", "#a8ffd8", "#f4fff8")


def _along(ramp_, k):
    k = max(0, min(.9999, k)) * (len(ramp_) - 1)
    a, b = _rgb(ramp_[int(k)]), _rgb(ramp_[int(k) + 1])
    return tuple(int(round(p + (q - p) * (k - int(k)))) for p, q in zip(a, b))


def grave(img, keep=.3):
    """A body dug up: its steel, fur and gold gone to old bone and mould, `keep` of their own colour
    left; the aurora and what else shone in it are soul-fire."""
    out = img.copy()
    px = out.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            lum = (.3 * r + .59 * g + .11 * b) / 255
            if s > .42 and v > .4 and (105 <= h * 360 <= 180 or 252 <= h * 360 <= 345):
                px[x, y] = _along(SPIRIT, lum * .8 + .12) + (a,)
            else:
                px[x, y] = tuple(int(round(p + (q - p) * keep)) for p, q in zip(_along(GRAVE, lum ** .82), (r, g, b))) + (a,)
    return out


def _layers(fn, under=None, over=None, middle=40):
    def drawn(f=0, strike=False, form=False):
        img = fn(f, strike, form) if form else fn(f, strike)

        def layer(draw):
            g = Figure(*img.size)
            draw(g, middle + (2 if strike and middle == 40 else 0), f % 3, strike, form)
            return g.image()
        out = Image.new("RGBA", img.size, (0, 0, 0, 0))
        if under:
            out.alpha_composite(layer(under))
        out.alpha_composite(img)
        if RAISED[0]:
            out = grave(out)
        if over:
            out.alpha_composite(layer(over))
        return out
    return drawn


def crack(g, pts, core="#ffffff", glow="#4cc8ff"):
    """A split with winter's light in it."""
    glow = SOUL[0] if RAISED[0] else glow
    g.stroke([(x + 1, y) for x, y in pts], glow, 190, smooth=False)
    g.stroke(pts, core, 235, smooth=False)


def eyes(g, pts, c, trail, f):
    """Eyes alight, a wisp of it drawn back from each."""
    c, trail = SOUL[:2] if RAISED[0] else (c, trail)
    for x, y, d in pts:
        g.halo(x, y, 4, c, 120)
        g.stroke([(x + d, y - 1), (x + d * 3, y - 2), (x + d * (4.4 + f % 2), y - 4)], trail, 200, smooth=False)
        g.px(x, y, "#ffffff")
        g.px(x + d, y, "#ffffff")


def _spire(g, *a, **k):
    court.spire(g, *a, **k)


def kaldrun_under(g, cx, f, strike, form):
    t = (0, 1, 1)[f]
    g.halo(cx, 26, 36, SOUL[2] if RAISED[0] else "#2c7ce0", 90)
    for x, a, ln, w in ((-5, -13, 22, 7), (6, 14, 21, 7), (0, 1, 27, 8)):       # the crown of ice behind his helm
        _spire(g, cx + x, 25 + t, a, ln, w, DEEP, .2)
    for x, a, ln, w in ((-16, -44, 34, 8), (16, 45, 33, 8), (-19, -64, 26, 7), (19, 66, 25, 7)):
        _spire(g, cx + x, 40 + t, a, ln + (f == 1), w, DEEP, -.2)


def kaldrun_over(g, cx, f, strike, form):
    t = (0, 1, 1)[f] if not strike else 2
    eyes(g, [(cx - 5, 20 + t, -1), (cx + 4, 20 + t, 1)], "#7ce4fa", "#9cecff", f)
    crack(g, [(cx + 9, 53), (cx + 12, 56), (cx + 11, 59), (cx + 14, 61)])
    crack(g, [(cx + 5, 33 + t), (cx + 8, 36 + t), (cx + 7, 39 + t), (cx + 10, 42 + t)])
    if RAISED[0]:       # split from helm to shield
        crack(g, [(cx - 1, 9 + t), (cx + 2, 12 + t), (cx, 15 + t), (cx + 2, 17 + t)])
        crack(g, [(cx - 12, 34 + t), (cx - 9, 38 + t), (cx - 11, 42 + t), (cx - 7, 46)])
        crack(g, [(cx - 31, 44 + t), (cx - 27, 49 + t), (cx - 30, 54 + t), (cx - 25, 60 + t), (cx - 27, 66 + t)])


def ysolde_over(g, cx, f, strike, form):
    c = SOUL[1] if RAISED[0] else "#e8ccff" if form else "#c8ffe4"
    for x in (cx - 4, cx + 2):
        g.halo(x, 18, 3, c, 150)
        g.px(x, 18, "#ffffff")
    for k in range(9):     # a halo of stars about her crown, turning
        a = math.radians(-168 + k * 21 + f * 7)
        court.glint(g, cx + math.cos(a) * 21, 23 + math.sin(a) * 20, 1 + (k + f) % 3 // 2, "#ffffff", c)
    if RAISED[0]:
        t = (0, -1, -2)[f]
        crack(g, [(cx + 2, 10 + t), (cx + 4, 14 + t), (cx + 2, 17 + t), (cx + 4, 21 + t), (cx + 2, 25 + t)])
        crack(g, [(cx - 6, 30 + t), (cx - 3, 34 + t), (cx - 5, 38 + t)])
        crack(g, [(cx + 8, 50), (cx + 11, 55), (cx + 9, 59), (cx + 13, 64)])
    for k in range(3):     # and stars shed from her hem
        court.glint(g, cx - 16 + k * 15 + (f * 3 + k) % 4, 71 - (f * 2 + k * 3) % 6, 1, "#ffffff", c)


def hrimgar_under(g, cx, f, strike, form):
    t = (0, 1, 1)[f]
    g.halo(cx, 28, 34, SOUL[2] if RAISED[0] else "#c01840", 60)
    for x, a, ln, w in ((-8, -24, 34, 8), (8, 25, 33, 8), (-15, -46, 32, 8), (15, 47, 31, 8), (-18, -68, 25, 7), (18, 69, 24, 7)):
        _spire(g, cx + x, 36 + t, a, ln + (f == 1), w, DEEP, -.1)


def hrimgar_over(g, cx, f, strike, form):
    t = (0, 1, 1)[f] if not strike else 2
    eyes(g, [(cx - 6, 11 + t, -1), (cx + 5, 11 + t, 1)], "#ff5070", "#ff7a90", f)
    if RAISED[0]:
        crack(g, [(cx - 14, 32 + t), (cx - 10, 36 + t), (cx - 12, 41 + t), (cx - 7, 45 + t)])
        crack(g, [(cx + 6, 38 + t), (cx + 10, 41 + t), (cx + 8, 45 + t), (cx + 12, 48 + t)])
        crack(g, [(cx + 21, 27 + t), (cx + 18, 30 + t), (cx + 21, 33 + t)])


def colossus_under(g, cx, f, strike, form):
    g.halo(cx, 30, 36, "#2c7ce0", 80)
    for x, a, ln, w in ((-7, -14, 26, 8), (7, 15, 25, 8), (0, 0, 24, 8), (-20, -52, 27, 8), (20, 53, 26, 8)):
        _spire(g, cx + x, 26, a, ln, w, DEEP, -.1)


def colossus_over(g, cx, f, strike, form):
    crack(g, [(cx - 13, 47), (cx - 9, 50), (cx - 10, 53), (cx - 5, 56)])
    crack(g, [(cx + 12, 60), (cx + 9, 64), (cx + 11, 67), (cx + 8, 71)])


def matron_under(g, cx, f, strike, form):
    g.halo(cx, 26, 34, "#a05cff", 110)
    for k in range(9):
        a = math.radians(-180 + k * 22.5 + f * 4)
        court.glint(g, cx + math.cos(a) * 29, 27 + math.sin(a) * 24, 2, "#ffffff", "#8effc4" if k % 2 else "#d49cff")


def alpha_under(g, cx, f, strike, form):
    for x, y, a, ln in ((-14, 44, -34, 25), (-7, 40, -26, 27), (0, 38, -18, 28), (7, 37, -8, 26)):
        _spire(g, cx + x, y, a, ln + (f == 1), 7, DEEP, -.1)


# -- the tomb's dead, a little each: older ice grown through them, their eyes alight, cold coming off them

def _eyes(g, pts, f, c="#4cd4ff", back=-1):
    for x, y in pts:
        g.halo(x, y, 3, c, 110)
        g.stroke([(x + back, y), (x + back * (2.4 + f % 2), y - 1.6)], c, 170, smooth=False)
        g.px(x, y, "#ffffff")


def _cold(g, f, seed, x0, x1, y0, y1, c="#9ce0ff", n=4):
    """Motes of it, rising."""
    for k in range(n):
        x = x0 + (k * 37 + seed * 13) % 100 / 100 * (x1 - x0)
        y = y1 - ((k * 61 + seed * 29) % 100 / 100 + f / 3) % 1 * (y1 - y0)
        g.px(x, y, "#ffffff" if (k + f) % 3 == 0 else c)
        if k % 2:
            g.px(x, y + 1, c, 150)


def _ridge(g, *spires):
    for x, y, a, ln in spires:
        _spire(g, x, y, a, ln, 5.4, DEEP, .1)


def mummy_under(g, cx, f, strike, form):
    t = (0, 1, 0)[f]
    _ridge(g, (18, 17 + t, -36, 14), (17, 20 + t, -58, 15), (16, 25 + t, -84, 12))


def mummy_over(g, cx, f, strike, form):
    t = (0, 1, 0)[f]
    _eyes(g, [(27, 9 + t), (31, 9 + t)], f)
    _cold(g, f, 1, 6, 34, 4, 40)


def wraith_under(g, cx, f, strike, form):
    t = (0, -1, -2)[f]
    g.halo(cx, 22 + t, 17, "#6c3cff", 70)
    _ridge(g, (cx - 7, 17 + t, -52, 15), (cx + 7, 17 + t, 52, 15), (cx - 8, 20 + t, -78, 13), (cx + 8, 20 + t, 78, 13))


def wraith_over(g, cx, f, strike, form):
    t = (0, -1, -2)[f]
    _eyes(g, [(22, 13 + t)], f, "#d49cff", -1)
    _eyes(g, [(28, 13 + t)], f, "#d49cff", 1)
    _cold(g, f, 2, 8, 40, 22, 46, "#c08cff", 5)


def scarab_under(g, cx, f, strike, form):
    y = 29 + (0, -1, 0)[f] - 3 * strike
    _ridge(g, (10, y - 5, -50, 13), (15, y - 9, -24, 14), (22, y - 11, -4, 15), (28, y - 9, 22, 12))


def scarab_over(g, cx, f, strike, form):
    y = 29 + (0, -1, 0)[f] + court.POSE["ready"]
    _eyes(g, [(36, y - 2)], f)
    crack(g, [(9, y - 3), (12, y - 6), (11, y - 9)] if not strike else [(6, y - 8), (9, y - 11)])
    _cold(g, f, 3, 6, 34, 8, 30)


def hound_under(g, cx, f, strike, form):
    x, y = (21.6, 28.6 + (0, .8, 0)[f]) if not strike else (25, 28.6)
    _ridge(g, (x - 8, y - 3, -46, 11), (x - 3, y - 3, -36, 13), (x + 2, y - 5, -28, 14), (x + 7, y - 8, -20, 13))


def hound_over(g, cx, f, strike, form):
    if court.POSE["ready"]:
        at = (38, 26)
    else:
        at = (39, 22 + (0, 1, 0)[f]) if not strike else (48, 25)
    _eyes(g, [at], f)
    _cold(g, f, 4, 4, 32, 14, 40)


def golem_under(g, cx, f, strike, form):
    t = (0, 1, 1)[f]
    _ridge(g, (cx - 9, 15 + t, -20, 14), (cx + 9, 15 + t, 20, 14), (cx - 13, 18 + t, -52, 13), (cx + 13, 18 + t, 52, 13))


def golem_over(g, cx, f, strike, form):
    t = (0, 1, 1)[f]
    _eyes(g, [(cx - 3, 14 + t)], f, back=-1)
    _eyes(g, [(cx + 2, 14 + t)], f, back=1)
    crack(g, [(cx - 11, 24 + t), (cx - 8, 28 + t), (cx - 9, 31 + t)])
    crack(g, [(cx + 8, 19 + t), (cx + 11, 22 + t), (cx + 9, 26 + t)])
    _cold(g, f, 5, 4, 44, 4, 40)


def gargoyle_under(g, cx, f, strike, form):
    for d in (-1, 1):
        for x, y, ln in ((20, 20, 15), (15, 24, 16), (11, 24, 12)):
            _spire(g, cx + d * x, y, 180 - d * 6, ln, 4, DEEP, .2, split=False)


def gargoyle_over(g, cx, f, strike, form):
    y = 14 - strike
    _eyes(g, [(cx - 4, y)], f, back=-1)
    _eyes(g, [(cx + 3, y)], f, back=1)
    crack(g, [(cx - 3, 24), (cx, 27), (cx - 2, 30), (cx + 1, 33)])
    _cold(g, f, 6, 4, 44, 26, 44)


def wisp_under(g, cx, f, strike, form):
    y = 25 + (0, -1.4, -2.6)[f]
    g.halo(cx, y, 21, "#7c4cff", 90)


def wisp_over(g, cx, f, strike, form):
    y = 25 + (0, -1.4, -2.6)[f]
    for k in range(0 if strike else 5):       # small stars going round it
        a = math.radians(k * 72 + f * 24)
        r = 12 if court.POSE["ready"] else 18
        court.glint(g, cx + math.cos(a) * r, y + math.sin(a) * r * .9, 1, "#ffffff", "#8effc4" if k % 2 else "#d49cff")


def revenant_under(g, cx, f, strike, form):
    t = (0, 1, 0)[f]
    _ridge(g, (17, 17 + t, -44, 14), (15, 20 + t, -68, 14), (14, 25 + t, -92, 11), (30, 16 + t, 36, 10))


def revenant_over(g, cx, f, strike, form):
    t = (0, 1, 0)[f]
    _eyes(g, [(25, 10 + t)], f, back=-1)
    _eyes(g, [(28, 10 + t)], f, back=1)
    crack(g, [(17, 21 + t), (19, 24 + t), (17, 27 + t), (19, 31 + t)])
    _cold(g, f, 7, 6, 40, 6, 42)


def serpent_under(g, cx, f, strike, form):
    s, ax = (0, 1.2, -1)[f], 7 * strike - 4 * court.POSE["ready"]
    _ridge(g, (12 + s, 35, -98, 11), (13 + s, 29, -76, 13), (17 + s, 23, -48, 13), (21 + s, 17, -86, 13), (22 + ax * .4, 11, -52, 12))


def serpent_over(g, cx, f, strike, form):
    ax = 7 * strike - 4 * court.POSE["ready"]
    _eyes(g, [(32 + ax, 7 + ax * .5)], f, "#ffd860")
    _cold(g, f, 8, 6, 40, 8, 38)


for _name, (_fn, _fr) in list(court.SPRITES.items()):
    _who = _name.split(",")[0].lower()
    court.SPRITES[_name] = (_layers(_fn, globals().get(_who + "_under"), globals()[_who + "_over"]), _fr)
dead.KEEPERS = {"Rime Colossus": _layers(dead.colossus, colossus_under, colossus_over),
                "Aurora Matron": _layers(dead.matron, matron_under),
                "Frostfang Alpha": _layers(dead.alpha, alpha_under)}
for _name, _fn in list(dead.MINIONS.items()):
    _who = _name.split()[-1].lower()
    if _who != "below":
        dead.MINIONS[_name] = _layers(_fn, globals()[_who + "_under"], globals()[_who + "_over"], 24)


def raised(chars):
    """The Court raised: a row for each of its looks onto `chars`, in the order of the Elder Court's
    own sheet (COURT's rows: each one, its last stand, encased). Soul-fire in their eyes and their
    cracks, and wisps of it coming off them, and the rest of them long dead (grave())."""
    RAISED[0] = True
    try:
        sprites = court.all_sprites()
    finally:
        RAISED[0] = False
    for k, (fn, _) in enumerate(court.SPRITES.items()):
        fr = [_wisps(img, f, k) for f, img in enumerate(sprites[fn])]
        chars.add(fr[:3], *fr[3:])
        if k % 2:
            still = sprites[fn.split(",")[0] + " Encased"]
            chars.add(still[:3], *still[3:])


def _wisps(img, f, k):
    g = Figure(*img.size)
    wide = img.size[0]
    for n in range(7):
        x = wide * .5 + math.sin(n * 2.4 + k) * 27
        y = 66 - (n * 9 + f * 3) % 58
        g.stroke([(x, y), (x + (-1) ** n * 1.5, y - 2), (x, y - 4)], SOUL[n % 2], 170, smooth=False)
        g.px(x, y, SOUL[1])
    out = img.copy()
    out.alpha_composite(g.image())
    return out


def raised_shot(img):
    """A shot of the Court raised: what was ice, steel or green light in soul-fire, what was violet in
    the violet of a grave, so that its patterns are told apart as they were."""
    out = img.copy()
    px = out.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a:
                h = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                lum = (.3 * r + .59 * g + .11 * b) / 255
                violet = 238 <= h[0] * 360 <= 330 and h[1] > .3
                px[x, y] = _along(("#0c0618", "#2c1a4c", "#5c3c94", "#9c74d8", "#d4b8ff", "#ffffff") if violet else SPIRIT, lum ** .9) + (a,)
    return out


def preview(out, sheets):
    os.makedirs(out, exist_ok=True)
    for path in sheets:
        sheet = Image.open(path)
        k = 6 if "8x8" in path else 3
        bg = Image.new("RGBA", sheet.size, (40, 44, 60, 255))
        bg.alpha_composite(sheet)
        bg.resize((sheet.size[0] * k, sheet.size[1] * k), Image.NEAREST).save(os.path.join(out, os.path.basename(path)))
