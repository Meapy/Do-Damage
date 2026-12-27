"""The Elder Ice Tomb's colours, and what the Elder Court, its keepers and its dead wear on top
(tools/build_elder_ice_tomb.py). Importing this changes what the regular tomb's art (court.py, dead.py,
props.py, shots.py, art.py) draws with, in this run only: its materials and every colour it names are
taken through `body` (or `tile` for floors and walls, `bright` for shots), so the poses, shapes and
cells are the regular tomb's to the pixel. Never import it from build_ice_tomb.py."""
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


# =================================================================================================
# what the Court and its keepers wear on top: drawn behind them (crowns and spines of older ice)
# and over them (their eyes alight, stars, winter showing through the cracks)
# raised by a Necromantic Relic, all of that light is soul-fire instead (raised())
RAISED = [False]
SOUL = ("#2fd29a", "#7dffcf", "#148c5e")     # the light, its wisps, the glow behind them
DEEP = ramp("#02061a", "#0a1c48", "#163a80", "#2c66b8", "#6cace8", "#d8f2ff")


def _layers(fn, under=None, over=None):
    def drawn(f=0, strike=False, form=False):
        img = fn(f, strike, form) if form else fn(f, strike)
        out = Image.new("RGBA", img.size, (0, 0, 0, 0))
        for layer, draw in ((0, under), (1, None), (2, over)):
            if layer == 1:
                out.alpha_composite(img)
            elif draw:
                g = Figure(*img.size)
                draw(g, 40 + (2 if strike else 0), f % 3, strike, form)
                out.alpha_composite(g.image())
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
    t = (0, 1, 0)[f]
    g.halo(cx, 26, 36, SOUL[2] if RAISED[0] else "#2c7ce0", 90)
    for x, a, ln, w in ((-5, -13, 22, 7), (6, 14, 21, 7), (0, 1, 27, 8)):       # the crown of ice behind his helm
        _spire(g, cx + x, 25 + t, a, ln, w, DEEP, .2)
    for x, a, ln, w in ((-16, -44, 34, 8), (16, 45, 33, 8), (-19, -64, 26, 7), (19, 66, 25, 7)):
        _spire(g, cx + x, 40 + t, a, ln + (f == 1), w, DEEP, -.2)


def kaldrun_over(g, cx, f, strike, form):
    t = (0, 1, 0)[f] if not strike else 2
    eyes(g, [(cx - 5, 20 + t, -1), (cx + 4, 20 + t, 1)], "#7ce4fa", "#9cecff", f)
    crack(g, [(cx + 9, 53), (cx + 12, 56), (cx + 11, 59), (cx + 14, 61)])
    crack(g, [(cx + 5, 33 + t), (cx + 8, 36 + t), (cx + 7, 39 + t), (cx + 10, 42 + t)])


def ysolde_over(g, cx, f, strike, form):
    c = SOUL[1] if RAISED[0] else "#e8ccff" if form else "#c8ffe4"
    for x in (cx - 4, cx + 2):
        g.halo(x, 18, 3, c, 150)
        g.px(x, 18, "#ffffff")
    for k in range(9):     # a halo of stars about her crown, turning
        a = math.radians(-168 + k * 21 + f * 7)
        court.glint(g, cx + math.cos(a) * 21, 23 + math.sin(a) * 20, 1 + (k + f) % 3 // 2, "#ffffff", c)
    for k in range(3):     # and stars shed from her hem
        court.glint(g, cx - 16 + k * 15 + (f * 3 + k) % 4, 71 - (f * 2 + k * 3) % 6, 1, "#ffffff", c)


def hrimgar_under(g, cx, f, strike, form):
    t = (0, 1, 0)[f]
    g.halo(cx, 28, 34, SOUL[2] if RAISED[0] else "#c01840", 60)
    for x, a, ln, w in ((-8, -24, 34, 8), (8, 25, 33, 8), (-15, -46, 32, 8), (15, 47, 31, 8), (-18, -68, 25, 7), (18, 69, 24, 7)):
        _spire(g, cx + x, 36 + t, a, ln + (f == 1), w, DEEP, -.1)


def hrimgar_over(g, cx, f, strike, form):
    t = (0, 1, 0)[f] if not strike else 1
    eyes(g, [(cx - 6, 11 + t, -1), (cx + 5, 11 + t, 1)], "#ff5070", "#ff7a90", f)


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


for _name, (_fn, _fr) in list(court.SPRITES.items()):
    _who = _name.split(",")[0].lower()
    court.SPRITES[_name] = (_layers(_fn, globals().get(_who + "_under"), globals()[_who + "_over"]), _fr)
dead.KEEPERS = {"Rime Colossus": _layers(dead.colossus, colossus_under, colossus_over),
                "Aurora Matron": _layers(dead.matron, matron_under),
                "Frostfang Alpha": _layers(dead.alpha, alpha_under)}


def raised(chars):
    """The Court raised: a row for each of its looks onto `chars`, in the order of the Elder Court's
    own sheet (COURT's rows: each one, its last stand, encased). Soul-fire in their eyes and their
    cracks, and wisps of it coming off them."""
    RAISED[0] = True
    try:
        sprites = court.all_sprites()
    finally:
        RAISED[0] = False
    for k, (fn, _) in enumerate(court.SPRITES.items()):
        fr = [_wisps(img, f, k) for f, img in enumerate(sprites[fn])]
        chars.add(fr[:3], fr[3])
        if k % 2:
            still = sprites[fn.split(",")[0] + " Encased"]
            chars.add(still[:3], still[3])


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


def preview(out, sheets):
    os.makedirs(out, exist_ok=True)
    for path in sheets:
        sheet = Image.open(path)
        k = 6 if "8x8" in path else 3
        bg = Image.new("RGBA", sheet.size, (40, 44, 60, 255))
        bg.alpha_composite(sheet)
        bg.resize((sheet.size[0] * k, sheet.size[1] * k), Image.NEAREST).save(os.path.join(out, os.path.basename(path)))
