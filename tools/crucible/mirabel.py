"""IX. Mirabel, the Last Wager (upper.py says how the champions are laid out): the house itself. A
gown of playing cards, a roulette wheel turning behind her for a halo, and four gloved arms, two with
fans of razor cards, one with a die that hangs over the palm, one tossing a coin. All in, she has
burnt her hat: her hair stands up as gold flame, the wheel is alight and the gown is dealt in black."""
import math

from crucible.forge import Figure, ramp

VELVET = ramp("#1c0410", "#4c0a24", "#8c1434", "#c8284a", "#f4607a", "#ffc4c8")
SILK = ramp("#06040e", "#120c1e", "#221836", "#3a2c58", "#6a5a94", "#c4b4ec")
BRASS = ramp("#2a1206", "#74400e", "#bc781c", "#f0b43a", "#ffe48a", "#fffce6")
CARD = ramp("#3a2a34", "#a08c94", "#d8c8c4", "#f8f0e4", "#ffffff", "#ffffff")
CARD_DARK = ramp("#000004", "#0c0814", "#1c1428", "#30243e", "#5a4870", "#c4a8e4")
FACE = ramp("#5a2838", "#c08c84", "#eac0ac", "#fce4d4", "#ffffff", "#ffffff")
SILVER = ramp("#2a2440", "#746c98", "#aca8cc", "#dcdcf0", "#ffffff", "#ffffff")
FLAME = ramp("#8a2a08", "#d8641c", "#ffa62c", "#ffd84e", "#fff6a8", "#ffffff")
OAK = ramp("#160606", "#3c1410", "#6c2a1a", "#a44c2a", "#d88850", "#ffd4a0")
RED = ramp("#24020c", "#7c0c20", "#c41c30", "#ec4048", "#ff8c80", "#ffd8d0")
BLACK = ramp("#020206", "#0c0a14", "#1a1624", "#2c263a", "#504864", "#9c90bc")
EMERALD = ramp("#02140c", "#0a4a2c", "#168452", "#34c47c", "#90f4b8", "#eafff0")
HOT, PIP_RED, PIP_BLACK = "#ffe48a", "#d81c34", "#1a1424"

# the four suits, small and smaller (rows, '#' a pixel)
SUITS = {
    "heart": ("## ##", "#####", "#####", " ### ", "  #  "),
    "spade": ("  #  ", " ### ", "#####", "## ##", "  #  "),
    "diamond": ("  #  ", " ### ", "#####", " ### ", "  #  "),
    "club": (" ### ", " ### ", "#####", "#####", "  #  "),
}
SUITS_S = {"heart": ("# #", "###", " # "), "spade": (" # ", "###", " # "), "diamond": (" # ", "###", " # "), "club": (" # ", "###", "###")}
ORDER = ("heart", "spade", "diamond", "club")


def pip(g, x, y, suit, c, small=False):
    rows = (SUITS_S if small else SUITS)[suit]
    h, w = len(rows), len(rows[0])
    x, y = math.floor(x), math.floor(y)  # on whole pixels, or halves would round it out of shape
    for j, row in enumerate(rows):
        for i, q in enumerate(row):
            if q == "#":
                g.px(x - w // 2 + i, y - h // 2 + j, c)


def card(g, x, y, deg, suit, w=8, h=12, dark=False, back=False, small=True, shadow=True):
    """A playing card, its middle at (x, y), its top pointing `deg` (0 up, clockwise)."""
    a = math.radians(deg)
    ux, uy = math.sin(a), -math.cos(a)
    rx, ry = math.cos(a), math.sin(a)
    at = lambda u, v: (x + rx * u + ux * v, y + ry * u + uy * v)
    cut = .9
    q = [at(-w / 2 + cut, h / 2), at(w / 2 - cut, h / 2), at(w / 2, h / 2 - cut), at(w / 2, -h / 2 + cut), at(w / 2 - cut, -h / 2), at(-w / 2 + cut, -h / 2), at(-w / 2, -h / 2 + cut), at(-w / 2, h / 2 - cut)]
    if back:
        g.part(g.poly(q), CARD, "flat", shadow=shadow)
        g.part(g.poly([at(-w / 2 + 1.4, h / 2 - 1.4), at(w / 2 - 1.4, h / 2 - 1.4), at(w / 2 - 1.4, -h / 2 + 1.4), at(-w / 2 + 1.4, -h / 2 + 1.4)]), VELVET, "flat", line=False, shadow=False, bias=.4)
        g.dots([at(0, 0), at(0, 2), at(0, -2), at(1.4, 0), at(-1.4, 0)], HOT)
        return
    g.part(g.poly(q), CARD_DARK if dark else CARD, "flat", shadow=shadow, grad=(ux, uy, .5), bias=.35)
    red = suit in ("heart", "diamond")
    c = ("#ffb43a" if red else "#ffe48a") if dark else (PIP_RED if red else PIP_BLACK)
    pip(g, x, y, suit, c, small)
    for s in (-1, 1):
        (cx, cy) = at(-s * (w / 2 - 1.6), s * (h / 2 - 1.7))
        g.px(cx, cy, c)


def fan(g, x, y, deg, n=5, spread=17, ln=11, dark=False, start=0, w=8, h=12):
    """A hand of cards held at (x, y), fanned about `deg`."""
    for k in range(n):
        a = deg + (k - (n - 1) / 2) * spread
        t = math.radians(a)
        card(g, x + math.sin(t) * ln, y - math.cos(t) * ln, a, ORDER[(start + k) % 4], dark=dark, w=w, h=h)


def wheel(g, x, y, r, turn, lit=False, n=16, a=1.0):
    """The wheel behind her: an oak rim bound in brass, red and black pockets, a number's dot in
    each, and the ball in its track."""
    if lit:
        for k in range(18):
            t = math.radians(k * 20 + turn * 1.7)
            ln = r + 5 + 3.4 * math.sin(k * 2.4 + turn * .3)
            q = t + math.pi / 2
            g.part(g.poly([(x + math.cos(t - .12) * (r - 1), y + math.sin(t - .12) * (r - 1)), (x + math.cos(t + .1) * ln, y + math.sin(t + .1) * ln), (x + math.cos(t + .16) * (r - 1), y + math.sin(t + .16) * (r - 1))]), FLAME, "round", line=False, shadow=False, bias=.2)
    g.part(g.ell(x, y, r), OAK, "bevel", bevel=2.4)
    g.part(g.ring(x, y, r - .7, 1.5), BRASS, "round", shadow=False, line=False)
    g.part(g.ell(x, y, r - 3.4), BRASS, "flat", shadow=False)
    for k in range(n):
        a0, a1 = (math.radians(360 / n * (k + d) + turn) for d in (.09, .91))
        am = (a0 + a1) / 2
        ri, ro = r * .52, r - 4.4
        g.part(g.poly([(x + math.cos(a0) * ri, y + math.sin(a0) * ri), (x + math.cos(a0) * ro, y + math.sin(a0) * ro), (x + math.cos(am) * ro, y + math.sin(am) * ro), (x + math.cos(a1) * ro, y + math.sin(a1) * ro), (x + math.cos(a1) * ri, y + math.sin(a1) * ri)]), EMERALD if k == 0 else RED if k % 2 else BLACK, "flat", line=False, shadow=False, bias=.2 if math.sin(am) < 0 else -.5)
        g.px(x + math.cos(am) * (ro - 2.4), y + math.sin(am) * (ro - 2.4), "#fff4d8")
    g.part(g.ell(x, y, r * .5), OAK, "round", shadow=False)


def glove(g, pts, w=(5, 4.2, 3.6), mat=SILK):
    g.part(g.limb(pts, list(w)), mat, "round", gain=1.2, bias=.2)


def hand(g, x, y, deg, mat=SILK, curl=False):
    """A gloved hand, fingers spread, pointing `deg` (0 right)."""
    for k, d in enumerate((-34, -11, 12, 36)):
        a = math.radians(deg + d * (.5 if curl else 1))
        ln = (4.4, 5.6, 5.2, 4)[k] * (.7 if curl else 1)
        g.part(g.limb([(x, y), (x + math.cos(a) * ln, y + math.sin(a) * ln)], [2, 1.2], smooth=False), mat, "round", bias=.6, shadow=False)
    g.part(g.ell(x, y, 2.6), mat, "round", bias=.4)


def die(g, x, y, r, f, mat=None, hot=False):
    """A die seen by a corner: three faces."""
    mat = mat or CARD
    c, s = r * .87, r * .5
    top = [(x, y - r), (x + c, y - s), (x, y), (x - c, y - s)]
    left = [(x - c, y - s), (x, y), (x, y + r), (x - c, y + s)]
    right = [(x + c, y - s), (x, y), (x, y + r), (x + c, y + s)]
    g.part(g.poly(top), mat, "flat", bias=1.6)
    g.part(g.poly(left), mat, "flat", bias=0, shadow=False)
    g.part(g.poly(right), mat, "flat", bias=-1.4, shadow=False)
    p = PIP_RED if not hot else "#ffffff"
    g.dots([(x, y - s)], p)
    sets = (((-.45, .12), (-.45, .62)), ((-.62, .0), (-.3, .72)), ((-.45, .36),))[f % 3]
    g.dots([(x + u * r, y + v * r) for u, v in sets], p)
    g.dots([(x - u * r, y + v * r) for u, v in ((-.62, .02), (-.3, .7), (-.45, .36))], p)


def coin(g, x, y, f, r=3.4):
    rx = (r, r * .55, r * .2)[f % 3]
    g.halo(x, y, r + 3, HOT, 90)
    g.part(g.ell(x, y, max(1, rx), r), BRASS, "round", bias=.5)
    if f % 3 == 0:
        g.dots([(x - .5, y - 1), (x - .5, y), (x - .5, y + 1)], "#bc781c")
        g.px(x - 1.6, y - 1.8, "#ffffff")


def gown(g, cx, top, foot, sw, dark, f):
    """Her skirt: black silk under three tiers of cards, longer and wider each."""
    half = 24
    g.part(g.poly([(cx - 5, top), (cx + 5, top), (cx + 15 + sw * .4, top + 11), (cx + half + sw, foot - 3), (cx + half - 4 + sw, foot), (cx + 8 + sw, foot + 1.6), (cx - 8 + sw, foot + 1.6), (cx - half + 4 + sw, foot), (cx - half + sw, foot - 3), (cx - 15 + sw * .4, top + 11)], smooth=True), SILK, "round", bias=-.5)
    tiers = ((6, 26, 15, 8.4, 13), (5, 17.4, 16, 8, 12), (3, 10, 14, 7.4, 11))
    for ti, (n, ln, spread, w, h) in enumerate(tiers):
        # from the outside in, so the middle ones lie on top
        for k in sorted(range(n), key=lambda k: -abs(k - (n - 1) / 2)):
            u = k - (n - 1) / 2
            a = 180 - u * spread - sw * (1.4 - ti * .3)
            t = math.radians(a)
            x = cx + math.sin(t) * ln * 1.06 + u * (1.5 if ti == 0 else 1)
            y = top - 1.5 - math.cos(t) * ln * (1.0 if ti else .96)
            card(g, x, y, a + 180, ORDER[(k + ti * 3) % 4], w=w, h=h, dark=dark, small=False)


def head(g, x, y, f, allin, grin=False):
    """Her face, white hair in finger-waves, one eye of gold and one of red; a hat with the ace in
    its band, or fire."""
    if allin:
        for k, (dx, dy, ln, w) in enumerate(((-9, -2, 9, 6), (-6, -6, 12, 7), (-1, -7, 15, 8), (5, -7, 13, 7), (9, -3, 10, 6))):
            lean = math.sin(f * 2.1 + k * 1.7) * 3
            g.part(g.limb([(x + dx * .7, y + dy * .4), (x + dx + lean * .4, y + dy - ln * .5), (x + dx * 1.2 + lean, y + dy - ln)], [w, w * .7, .8]), FLAME, "round", bias=.1, gain=1.2)
        g.halo(x, y - 8, 16, "#ffd84e", 70)
    hair = FLAME if allin else SILVER
    g.part(g.poly([(x - 8, y - 5), (x, y - 9), (x + 8, y - 5), (x + 9.4, y + 3), (x + 7, y + 9), (x + 4, y + 7), (x - 4, y + 7), (x - 7, y + 9), (x - 9.4, y + 3)], smooth=True), hair, "round")
    g.part(g.limb([(x, y + 6), (x, y + 12)], 4.4, smooth=False), FACE, "round", bias=-.7)
    g.part(g.poly([(x - 5.6, y - 4), (x + 5.6, y - 4), (x + 5.8, y + 2), (x + 3, y + 7.4), (x, y + 8.8), (x - 3, y + 7.4), (x - 5.8, y + 2)], smooth=True), FACE, "round", bias=-.1, shadow=False, gain=.8)
    for s in (-1, 1):
        g.part(g.limb([(x + s * 3, y - 7), (x + s * 7.6, y - 3), (x + s * 7, y + 3), (x + s * 8.4, y + 7)], [3.6, 4, 3.4, 1.6]), hair, "round", bias=.4 if s < 0 else -.1)
    # eyes: heavy lashes with a wing, a light in each
    for s, c, d in ((-1, "#ffb81c", "#8a4a08"), (1, "#f02848", "#6a0820")):
        ex = (x - 3) if s < 0 else (x + 2)
        o = -1 if s < 0 else 1
        g.dots([(ex - 1, y - 2), (ex, y - 2), (ex + 1, y - 2), (ex + o * 2, y - 3), (ex + o * 2, y - 2), (ex + o, y - 1), (ex + o, y), (ex, y + 1)], "#241020")
        g.dots([(ex, y - 1), (ex - o, y - 1), (ex, y), (ex - o, y)], "#ffffff" if allin else c)
        g.px(ex - (0 if s < 0 else 1), y - 1, "#ffffff")
        if allin:
            g.dots([(ex, y), (ex - o, y)], c)
            g.stroke([(ex + o, y + 1), (ex + o * 2, y + 4)], c, 200, smooth=False)
        else:
            g.px(ex, y, d)
    g.px(x + 3.4, y + 3, "#1a1424")  # a beauty spot
    # the smile
    g.stroke([(x - 3.6, y + 3.6), (x - 1.6, y + 5.4), (x + 1, y + 5.4), (x + 3, y + 3.4)], "#a0102c")
    if grin or allin:
        g.dots([(x - 2, y + 4.4), (x - 1, y + 4.6), (x, y + 4.6), (x + 1, y + 4.4), (x + 2, y + 4)], "#ffffff")
    if not allin:
        # the hat, worn on a tilt
        g.part(g.poly([(x - 14, y - 3.4), (x - 8, y - 8.4), (x + 6, y - 10.8), (x + 14.6, y - 10), (x + 9, y - 5.4), (x - 4, y - 3.2)], smooth=True), SILK, "round", bias=.3, gain=1.2)
        g.part(g.poly([(x - 7, y - 7.4), (x - 9.2, y - 18.4), (x - 2, y - 21.2), (x + 6.6, y - 20.8), (x + 7.4, y - 9.8), (x, y - 7.4)]), SILK, "bevel", bevel=3, bias=.4)
        g.part(g.poly([(x - 7, y - 7.4), (x - 7.9, y - 11.6), (x - 1, y - 12.6), (x + 7.2, y - 14.2), (x + 7.4, y - 9.8), (x, y - 7.4)]), VELVET, "round", shadow=False, bias=.4)
        card(g, x + 6.8, y - 16, 22, "spade", w=7, h=10)
        for k, (a, ln) in enumerate(((-150, 13), (-128, 11), (-168, 10))):
            t = math.radians(a + math.sin(f * 2 + k) * 4)
            g.part(g.limb([(x - 7, y - 11), (x - 7 + math.cos(t) * ln * .6, y - 13 + math.sin(t) * ln * .7), (x - 7 + math.cos(t) * ln * 1.2, y - 11 + math.sin(t) * ln * .7)], [2.4, 4, 1]), VELVET, "round", bias=.3)


def mirabel(frame=0, strike=False, allin=False):
    f = frame
    g = Figure(160 if strike else 80, 80)
    cx = 40
    bob = (0, 1, 0)[f] if not strike else 0
    sw = (0, 1.4, -1.4)[f] if not strike else -3
    lean = 5 if strike else 0
    y0 = bob
    g.shadow_on_floor(cx, 77.5, 27, 2.4, 100)
    wheel(g, cx, 32 + y0, 27, f * 7.5 + (5 if strike else 0), lit=allin)
    # the ball, running round its track
    b = math.radians((200, 226, 252)[f] if not strike else 300)
    g.halo(cx + math.cos(b) * 24.6, 32 + y0 + math.sin(b) * 24.6, 4, "#ffffff", 120)
    g.part(g.ell(cx + math.cos(b) * 24.6, 32 + y0 + math.sin(b) * 24.6, 2), SILVER, "round", bias=1)
    hx, sy = cx + lean, 35 + y0
    # the arms behind: high, a fan of cards in each
    fa = (0, 5, -4)[f]
    if not strike:
        for s in (-1, 1):
            ex, ey, wx, wy = hx + s * 17, sy + 5, hx + s * 25, sy - 8
            fan(g, wx + s * 1, wy + 1, s * (20 + fa * s * .6), n=5, spread=19, ln=9.6, dark=allin, start=1 if s < 0 else 0)
            glove(g, [(hx + s * 6, sy + 1), (ex, ey), (wx, wy)])
            g.part(g.limb([(wx - s * 1.8, wy + 4), (wx + s * 1.8, wy + 3)], 4.6, smooth=False), BRASS, "round")
            hand(g, wx, wy, -90 + s * 20, curl=True)
    else:
        ex, ey, wx, wy = hx - 17, sy + 3, hx - 24, sy - 9
        fan(g, wx, wy + 1, -30, n=5, spread=20, ln=9.6, dark=allin, start=1)
        glove(g, [(hx - 6, sy + 1), (ex, ey), (wx, wy)])
        g.part(g.limb([(wx + 2, wy + 4), (wx - 1.8, wy + 3)], 4.6, smooth=False), BRASS, "round")
        hand(g, wx, wy, -110, curl=True)
    # a standing collar behind her head, points of crimson lined in brass
    for a, ln in ((-62, 15), (-38, 18), (38, 18), (62, 15)):
        t = math.radians(a)
        x1, y1 = hx + math.sin(t) * ln, sy + 1 - math.cos(t) * ln
        g.part(g.poly([(hx + math.sin(t) * 2 - math.cos(t) * 5, sy + 2 - math.sin(t) * 5), (x1, y1), (hx + math.sin(t) * 2 + math.cos(t) * 5, sy + 2 + math.sin(t) * 5)]), VELVET, "bevel", bevel=2)
        g.stroke([(hx + math.sin(t) * 5, sy + 1 - math.cos(t) * 5), (x1, y1)], HOT, 255, smooth=False)
    gown(g, cx + lean * .3, 48.4 + y0, 74.4, sw, allin, f)
    # the bodice, laced in brass
    g.part(g.poly([(hx - 7.6, sy + 1), (hx - 3, sy - .4), (hx + 3, sy - .4), (hx + 7.6, sy + 1), (hx + 7, sy + 8), (hx + 4.2 - lean * .4, sy + 15), (hx - 4.2 - lean * .4, sy + 15), (hx - 7, sy + 8)], smooth=True), VELVET if not allin else SILK, "round", gain=1.25, bias=.2)
    g.part(g.poly([(hx - 3.6, sy - .6), (hx + 3.6, sy - .6), (hx, sy + 5.4)]), FACE, "flat", bias=.4, shadow=False)
    for k in range(4):
        y = sy + 6.6 + k * 2.2
        g.dots([(hx - 2, y), (hx - .5, y + 1), (hx + 1, y)], HOT)
    g.part(g.limb([(hx - 5 - lean * .4, sy + 14.6), (hx - lean * .4, sy + 16), (hx + 5 - lean * .4, sy + 14.6)], 2.8), BRASS, "round")
    for s in (-1, 1):
        g.part(g.ell(hx + s * 8, sy + 2, 4.6, 4.2), VELVET, "round", gain=1.2, bias=.2)
        g.stroke([(hx + s * 5, sy + 4), (hx + s * 8, sy + 5.4), (hx + s * 11, sy + 3.4)], HOT)
    # the arms in front: a die over one palm, a coin tossed from the other
    if not strike:
        ly = sy + 14
        glove(g, [(hx - 8, sy + 4), (hx - 16, sy + 12), (hx - 21, ly + 1)], (4.4, 4, 3.4))
        g.part(g.limb([(hx - 18.4, ly - 2.6), (hx - 17.2, ly + 1.6)], 3.4, smooth=False), BRASS, "round")
        hand(g, hx - 22, ly + 1, 196)
        dy = (0, -1.6, .8)[f]
        g.halo(hx - 25, ly - 7 + dy, 8, "#ff6a78" if not allin else "#ffd84e", 90)
        die(g, hx - 25, ly - 7 + dy, 5.4, f, mat=CARD_DARK if allin else None, hot=allin)
        glove(g, [(hx + 8, sy + 4), (hx + 15, sy + 12), (hx + 21, ly)], (4.4, 4, 3.4))
        g.part(g.limb([(hx + 18.4, ly - 3), (hx + 17.2, ly + 1.2)], 3.4, smooth=False), BRASS, "round")
        hand(g, hx + 22, ly, -20)
        cy = (ly - 7, ly - 13, ly - 10)[f]
        coin(g, hx + 25, cy, (0, 1, 2)[f])
    else:
        # the throw: both right arms swept out, a river of cards off them
        glove(g, [(hx - 8, sy + 4), (hx - 15, sy + 12), (hx - 13, sy + 17)], (4.4, 4, 3.4))
        hand(g, hx - 12, sy + 17, 20, curl=True)
        for k, (r, c, a) in enumerate(((40, HOT, 230), (52, "#ff6a78", 190), (64, HOT, 150))):
            pts = [(hx + 8 + math.cos(math.radians(t)) * r * 1.32, sy + 6 + math.sin(math.radians(t)) * r * .56) for t in range(-52, 54, 6)]
            g.stroke(pts, c, a)
            g.stroke([(x - 1, y) for x, y in pts[3:-3]], "#ffffff", a - 60)
        for wy, ey in ((-6, 0), (11, 9)):
            glove(g, [(hx + 7, sy + 3), (hx + 18, sy + ey), (hx + 30, sy + wy)], (4.8, 4.2, 3.6))
            g.part(g.limb([(hx + 26, sy + wy * .86 - 2.4), (hx + 26.6, sy + wy * .86 + 2.6)], 3.8, smooth=False), BRASS, "round")
            hand(g, hx + 31, sy + wy, -12 if wy < 0 else 14)
        for k, (x, y, d) in enumerate(((44, -13, 60), (57, -20, 72), (52, -2, 86), (71, -11, 80), (50, 11, 104), (66, 6, 96), (85, -3, 88), (64, 20, 116), (82, 13, 102), (97, 5, 92), (76, 27, 122))):
            card(g, hx + x, sy + 4 + y, d + (k % 3) * 7, ORDER[k % 4], dark=allin, w=8, h=12)
    head(g, hx + (2 if strike else 0), 23.4 + y0 + (1 if strike else 0), f, allin, grin=strike)
    if allin:
        for k in range(16):
            a = k * 2.4 + f * .5
            r = 30 + (k * 7) % 9
            g.px(cx + math.cos(a) * r, 34 + math.sin(a) * r * .95 - f, ("#ffffff", "#ffd84e", "#ffa62c")[k % 3])
    return g.image()
