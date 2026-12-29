"""What makes each boss an Elder's: the lights, fires and flashes put on its own pictures (lift.py).
A painter takes a `Frame`; `f.alt` is the AltTexture it's drawn for (0: the boss as it stands)."""
import math

from .lift import BLOOD, FIRE, FROST, GHOST, GOLD, LEAF, SAND, SMOKE, STAR, SOUL, STEEL, VENOM, VIOLET, VOID, WATER

LEG = ("#8cff70", "#3fe033", "#00b831", "#057023", "#033c18")
FEATHER = ("#ffd0c0", "#ff7a5c", "#e03030", "#960c24", "#4a0818")
HEXES = ("#fff0ff", "#e0a0ff", "#a050ff", "#5a1cc8", "#280a6c")
STONE = ("#fff8ec", "#d8d0d4", "#b5adb2", "#93888f", "#5a5058")
CONFETTI = ("#ff5c8c", "#ffe040", "#50e0ff", "#80f060", "#c070ff")
MIST = ("#ffffff", "#e4f4ff", "#b8dcf4", "#86b0d8", "#5a7cb0")
ARC = ("#ffffff", "#dff6ff", "#7fd4ff", "#2f7fd6", "#1c3f7a")


# the Elder dungeons' own
def dreadstump(f):
    f.eyes("#c63838", ramp=FIRE)
    hat = f.mid("#4949d4")
    if hat:
        x, y = hat
        sway = f.p % 3 - 1
        f.limb([(x - 5, y + 1), (x - 11, y - 5), (x - 17 + sway, y - 4), (x - 19 + sway, y + 1)], [3, 6, 5, 2], FEATHER)
        f.skull(x, y + 1)
    f.glow("#ffd60c", "#ffd20c", ramp=GOLD)
    if f.p == 3:
        f.spark(OXY(15), OXY(3, 1), 3, FIRE)
    if f.strike:
        f.flash(*f.tip(), FIRE)


def OXY(v, axis=0):
    """A place in the boss's own picture as the cell's."""
    return 2 * v + (16 if axis else 8)


def arachna(f):
    sway = (0, 1, -1, -2, 2)[f.p]
    for side in (-1, 1):
        for k, (out, up) in enumerate(((20, 30), (15, 34))):
            x = 24 + side
            f.limb([(x + side * 6, 32), (x + side * (out - 4), up - 13 + sway * (k * 2 - 1)), (x + side * out, up - 3), (x + side * (out + 1), up + 11 - k * 4)], [4, 4, 3, 1.6], ("#3fe033", "#1cc432", "#0a9a2c", "#04661f", "#033c18"))
    f.eyes("#980002", ramp=BLOOD)
    f.glow("#ffffff", ramp=("#ffffff", "#ffffff", "#f0ffe0", "#c0e0a0", "#80a060"), light=0)
    f.motes(5, VENOM, seed=3, box=(10, 38, 38, 47), rise=-1, on="front")
    if f.strike:
        f.flash(24, 44, VENOM)


def mixcoatl(f):
    f.eyes("#de1d1d", ramp=BLOOD, trail=3, light=.2)
    f.motes(7, FIRE, seed=2)
    gold = f.mid("#b8ae00", "#b8ab00")
    if f.p < 3:
        f.spark(OXY(2) + 1, OXY(5, 1), 3, STEEL)
        f.pool(*gold, 5, "#ffe060", .3)
    if f.p == 3:
        f.spark(OXY(1), OXY(1, 1), 4, STEEL)
    if f.strike:
        f.flash(OXY(10), OXY(11, 1), STEEL)


def stheno(f):
    f.eyes("#000000", ramp=VENOM, tol=3, trail=2)
    f.flames(SMOKE, h=9, seed=4, sides=1, foot=30, lean=.2, gaps=.15)
    f.flames(VENOM, h=5, seed=6, sides=0, top=26, gaps=.35)
    f.glow("#ea1d2e", "#d11a2a", "#d1192c", ramp=BLOOD)
    f.motes(7, VENOM, seed=4, box=(6, 4, 42, 28))
    if f.strike:
        f.flash(*f.tip(), VENOM)


def septavius(f):
    f.flames(GHOST, h=8, seed=3, sides=1, top=10, lean=-.4, x1=30, gaps=.25)
    f.eyes("#ee0000", ramp=BLOOD, trail=2, light=.15)
    if f.strike:
        for x in (7, 9):
            for i, j, c in ((0, 0, 0), (1, 0, 1), (0, 1, 1), (1, 1, 2)):
                f.px(OXY(x) + i, OXY(2, 1) + j, f.ramp(FIRE)[c])
    f.motes(7, GHOST, seed=2, box=(2, 24, 40, 46))
    if f.strike:
        f.flash(*f.tip(), GHOST)


def limon(f):
    """A little fire on the red one's shoulder and frost on the blue one's, clear of the crown and the faces.
    The two gems under them swell and go off as the shots leave, then cool."""
    for x, h, w, ramp, beat in ((13, 14, 3.4, FIRE, 0), (17, 9, 2.2, FIRE, 2), (11, 6, 1.6, FIRE, 4),
                                (35, 14, 3.4, FROST, 1), (31, 9, 2.2, FROST, 3), (37, 6, 1.6, FROST, 5)):
        lick(f, x, 25, h, w, ramp, beat)
    limon_faces(f)
    f.motes(3, FIRE, seed=3, box=(5, 6, 16, 26), big=.2)
    f.motes(3, FROST, seed=4, box=(33, 6, 43, 26), big=.2)
    if f.p > 2:
        for x, ramp in ((15, FIRE), (33, FROST)):
            gem(f, x, 41, VIOLET if f.dead else ramp, f.p == 3)


def limon_fallen(f):
    """Its remains: the fire's out."""
    limon_faces(f)


def limon_faces(f):
    """Four white eyes on plain red and plain blue; raised, a split or two in each, well off the eyes."""
    if f.dead:
        for line in (((13, 26), (14, 27), (14, 28), (15, 28)), ((18, 34), (17, 35), (17, 36)),
                     ((36, 26), (35, 27), (35, 28)), ((30, 25), (30, 26), (29, 27), (30, 28))):
            for k, (x, y) in enumerate(line):
                f.tint(x, y, SOUL[1] if k == 1 else SOUL[4], .75)
    for x, y in ((2, 7), (4, 7), (11, 7), (13, 7)):
        cx, cy = f.at(x, y)
        for i, j in ((0, 0), (1, 0), (0, 1), (1, 1)):
            f.px(cx + i, cy + j, "#ffffff" if not f.dead else SOUL[1 if i and j else 0])


def lick(f, x, y, h, w, ramp, beat=0):
    """A tongue of fire behind it, `h` high and `w` to a side from its foot at (x, y), its tip swaying."""
    q = f.ramp(ramp)
    beat += (0, 2, 4, 1, 3)[f.p] * 1.3
    h += 2 * math.sin(beat)
    for k in range(int(h) + 1):
        t = k / h
        mid = x + 2.2 * t * math.sin(beat + t * 3)
        half = w * (1 - t) ** .7
        for i in range(int(mid - half), int(mid + half) + 1):
            edge = abs(i - mid) / max(.8, half)
            f.px(i, y - k, q[min(4, int(1 + edge * 1.3 + t * 1.9))], "back")


def gem(f, x, y, ramp, off):
    """A gem at (x, y), going `off` with four short points of light, or still hot from it."""
    r = 5 if off else 3
    if off:
        f.pool(x, y, 8, ramp[2], .35)
        for k in range(6, 8):
            for i, j in ((k, 0), (-k, 0), (0, -k)):
                f.px(x + i, y + j, ramp[k - 5])
    y += 0 if off else 2
    for j in range(-r, r + 1):
        for i in range(-r, r + 1):
            d = abs(i) + abs(j)
            if d <= r:
                f.px(x + i, y + j, ramp[min(4, d * 5 // (r + 1) + (0 if off else 1))])


def malphas(f):
    f.flames(FIRE, h=9, seed=7, sides=1, gaps=.15)
    x, y = f.mid("#211111") or (30, 21)
    for dx in (-3, 2):
        f.px(x + dx, y - 1, "#ffffff")
        f.px(x + dx + 1, y - 1, "#fff6a0")
        f.px(x + dx, y, "#ffd040")
    f.pool(26, 36, 7, "#fff6a0", .55)
    f.motes(10, FIRE, seed=2, box=(1, 4, 46, 44))
    if f.strike:
        f.flash(*f.tip(), FIRE)


def ruthven(f):
    f.eyes("#d30017", ramp=BLOOD, trail=3)
    f.flames(BLOOD, h=5, seed=4, sides=1, top=26, gaps=.4)
    for k, (x, y) in enumerate(((8, 13), (39, 10), (43, 25))):
        bat(f, x + (f.p * (k + 1)) % 3 - 1, y + (f.p + k) % 3 - 1, f.p + k)
    if f.strike:
        f.flash(OXY(8) + 1, OXY(9, 1), BLOOD)


def bat(f, x, y, beat=0):
    c = {"k": "#1e1428", "r": "#d8182c", "h": "#4c2a50", "e": "#ffe070"}
    up = ("k.....k", "kr.k.rk", "krkhkrk", ".kkekk.", "...k...")
    down = ("...k...", ".kkhkk.", "krkekrk", "kr.k.rk", "k.....k")
    rows = down if beat % 2 else up
    if f.dead:
        c.update(r="#109c78", e="#f0fff4")
    f.stamp(rows, c, int(x) - 3, int(y) - 2)


def party_god(f):
    f.eyes("#fff962", "#d1ff49", ramp=GOLD, tol=4)
    f.glow("#ff0000", ramp=BLOOD, light=.2)
    r = f.rng(5, False)
    for k in range(13):
        x, y = r.uniform(2, 45), r.uniform(4, 44)
        y = 4 + (y - 4 + (f.p % 3) * 5) % 40
        c = CONFETTI[k % 5] if not f.dead else ("#a4ffd0", "#3ce8a4", "#c0d0ae", "#109c78", "#7c927c")[k % 5]
        f.px(x, y, c, "back")
        f.px(x + 1, y + k % 2, c, "back")
    if f.p < 3:
        f.spark(OXY(15) + 1, OXY(4, 1), 3, GOLD)
    if f.strike:
        f.flash(*f.tip(), GOLD)


def davy(f):
    if f.alt == 3:      # his head alone
        f.eyes("#c40000", ramp=BLOOD, trail=3)
        f.flames(WATER, h=7, seed=3, gaps=.25)
        f.motes(8, WATER, seed=4)
        return
    f.glow("#00b82e", ramp=VENOM, light=.5, r=4)
    f.flames(WATER, h=5, seed=5, sides=1, top=22, gaps=.35)
    f.motes(7, WATER, seed=6, box=(1, 14, 46, 46))
    f.glow("#946f00", ramp=GOLD, light=.1)
    if f.p < 3:
        f.spark(OXY(14), OXY(5, 1), 3, STEEL)
    if f.strike:
        f.flash(OXY(14), OXY(11, 1), WATER)


def thessal(f):
    """Sea about her feet and a coral crown; as she strikes her hair whirls round her, the sea with it."""
    f.true("#e6feaa", "#cbe096", "#b0c483")
    f.eyes("#323825", "#2d3813", ramp=WATER, tol=4, light=.15, r=2)
    if f.p < 3:
        swell(f, 18, 17, 3)
        spots = ((3, 33, 1), (34, 36, 1), (39, 27, 0), (5, 15, 0), (33, 17, 1))
    else:
        swell(f, 21, 12, 2)
        spots = ((4, 36, 1), (40, 33, 1), (36, 41, 0), (6, 26, 0), (44, 20, 1))
    for k, (x, y, big) in enumerate(spots):
        bubble(f, x, y - (f.p + k) % 3, big)
    crown(f, (f.mid("#63b275", "#63b274") or (20, 17))[0], 21)
    if f.strike:
        f.flash(23, 35, WATER, 4, light=0)


def thessal_fallen(f):
    """Her remains: lying on their side, so with no sea or bubbles."""
    f.true("#e6feaa", "#cbe096", "#b0c483")
    crown(f, (f.mid("#63b275", "#63b274") or (20, 17))[0], 21)


def swell(f, cx, half, high):
    """Low water round its feet: waves behind, a line of foam in front, lapping from step to step."""
    q = f.ramp(WATER)
    for x in range(cx - half, cx + half + 1):
        t = 1 - ((x - cx) / (half + 1)) ** 2
        lap = math.sin(x * .55 + f.p * 1.4)
        top = 47 - int(round(high * t ** .5 + 1.5 * t * lap))
        for y in range(top, 48):
            f.px(x, y, q[min(3, y - top + (0 if lap > .3 else 1))], "back")
        if t > .25 and math.sin(x * .6 - f.p * 1.4) > .2:
            f.px(x, 47, q[1])


def bubble(f, x, y, big):
    """A round bubble, clear in its middle, its shine at the upper left."""
    q = f.ramp(WATER)
    rows = (".bb.", "a..c", "b..c", ".cc.") if big else ("ab", "bc")
    f.stamp(rows, {"a": q[0], "b": q[1], "c": q[3]}, x, y, "back")


def crown(f, x, y):
    """A small crown of coral, standing on its head."""
    c = {"p": "#ff8a70", "q": "#ffe0c8", "g": "#ffd040", "d": "#a86a14"} if not f.dead else {"p": "#3ce8a4", "q": "#a4ffd0", "g": "#c0d0ae", "d": "#40564e"}
    f.stamp(("q..q..q", "p..p..p", "pp.p.pp", "ggggggg", ".ddddd."), c, int(x) - 3, int(y) - 6)


def tomb_defender(f):
    for x, y in ((20, 21), (25, 21)):
        for i, c in ((0, 0), (1, 1)):
            f.px(x + i, y, f.ramp(FIRE)[c])
        f.pool(x, y, 4, "#ff9a1c", .5)
    f.cracks(4, seed=6, ramp=GOLD) if not f.dead else None
    f.motes(9, SAND, seed=3, box=(1, 26, 46, 47), big=.5)
    f.flames(SAND, h=4, seed=5, sides=0, top=34, gaps=.3)
    if f.strike:
        for x in (13, 35):
            f.flash(x, 45, SAND)


def tomb_support(f):
    f.eyes("#61ffea", "#61ffe9", ramp=STAR, trail=2)
    halo(f, 21, 21, 11, GOLD)
    f.motes(8, STAR, seed=3, box=(1, 4, 46, 46))
    f.spark(5, 12 + f.p % 3, 2 + f.p % 2, STAR, "back")
    f.spark(42, 9 + (f.p + 1) % 3, 3 - f.p % 2, STAR, "back")
    if f.strike:
        f.flash(24, 33, STAR)


def halo(f, x, y, r, ramp):
    """A disc of rays behind the head."""
    q = f.ramp(ramp)
    for a in range(0, 360, 3):
        for d in (r, r - 1):
            f.px(x + d * math.cos(math.radians(a)), y + d * math.sin(math.radians(a)), q[2 if d == r else 3], "back")
    for k in range(12):
        a = math.radians(k * 30 + f.p * 5)
        for d in range(r + 1, r + (5 if k % 2 else 3)):
            f.px(x + d * math.cos(a), y + d * math.sin(a), q[1 if d < r + 3 else 2], "back")


def tomb_attacker(f):
    f.eyes("#000000", ramp=GOLD, tol=2)
    f.glow("#62ffec", ramp=FROST, light=.5, r=4)
    f.glow("#fff761", ramp=GOLD, light=.2)
    f.motes(8, LEAF, seed=3, box=(1, 8, 46, 46), rise=-1, big=.6)
    if f.p < 3:
        f.spark(OXY(12) + 1, OXY(1, 1), 3, LEAF)
    for k, x in enumerate((9, 13, 35, 40)):
        f.limb([(x, 47), (x + k % 2 * 2 - 1, 43), (x + (f.p % 3) - 1, 39 - k % 3)], [2, 2, 1], LEAF)
    if f.p == 3:
        f.spark(OXY(10) + 1, OXY(2, 1), 4, LEAF)
    if f.strike:
        f.flash(*f.tip(), LEAF)


# the Nest's and the Draconis hall's dragons
def dragon(ramp, eyes, tol=10, heat=5, mouth=(40, 37)):
    def paint(f):
        lying = f.alt == 1
        f.eyes(*eyes, ramp=ramp, tol=tol, trail=0 if lying else 2)
        f.flames(ramp, h=heat, seed=3, sides=1, foot=34, gaps=.35)
        f.motes(9, ramp, seed=4, box=(1, 4, 46, 45))
        if f.p == 3:
            f.pool(mouth[0] - 4, mouth[1], 6, ramp[1], .5)
        if f.strike:
            f.flash(*mouth, ramp)
    return paint


limoz = dragon(VENOM, ("#6eb8aa",), heat=4)
limoz_hall = dragon(VENOM, ("#73ff2f",), heat=4, mouth=(43, 37))
nikao = dragon(FROST, ("#b3faf2", "#b4faf3"), mouth=(28, 33))
nikao_hall = dragon(FROST, (), mouth=(34, 32))
pyyr = dragon(FIRE, ("#d0eb50",), heat=6, mouth=(40, 28))
pyyr_hall = dragon(FIRE, ("#f98d1b",), heat=6, mouth=(47, 27))
feargus = dragon(HEXES, ("#9f2a61",), heat=5, mouth=(42, 39))
feargus_hall = dragon(HEXES, (), heat=5, mouth=(40, 37))
serpent = dragon(VENOM, (), heat=4, mouth=(41, 26))


def statue(f):
    """An ivory dragon: only a glimmer about it, and its breath."""
    f.motes(5, GOLD, seed=4, box=(2, 6, 45, 44))
    if f.strike:
        f.flash(*f.tip(), GOLD)


def wyvern(f):
    """The four dragons' powers and its own, held over its back: each keeps its place, bobbing a little,
    as three poses going back and forth can't carry a circle round."""
    f.eyes("#ff780f", ramp=FIRE, light=.2, r=2)
    f.flames(GOLD, h=5, seed=3, sides=1, foot=24, gaps=.3, open_=True)
    for k, ramp in enumerate((FIRE, VENOM, GOLD, FROST, HEXES)):
        a = math.radians(200 + k * 29)
        f.ball(24 + 21 * math.cos(a), 25 + 21 * math.sin(a) + round(math.sin(k * 2.2 + f.p * 1.5)), 2.3, ramp, "back")
    if f.strike:
        f.flash(44, 31, GOLD, 4, light=.15)     # in its open jaws


def mirror(f):
    f.glow("#deb609", "#deba09", "#deb309", ramp=GOLD, light=.3)
    f.motes(9, FROST, seed=4)
    f.flames(FROST, h=4, seed=3, sides=0, gaps=.3)
    if f.strike:
        f.flash(24, 41, FROST)


# the Shatters'
def sentinel(f):
    for x in (21, 26):
        y = OXY(4, 1) + (4 if f.strike or f.alt == 1 else 0)
        f.px(x, y, f.ramp(FROST)[0])
        f.px(x + (1 if x < 24 else -1), y, f.ramp(FROST)[1])
        f.px(x, y + 1, f.ramp(FROST)[2])
        f.pool(x, y, 4, f.ramp(FROST)[2], .5)
    q = f.ramp(FROST)
    for k in range(4):      # runes down the blade
        y = OXY(8 if f.strike or f.alt == 1 else 10, 1) + k * 3
        if f.solid(23, y):
            f.px(23, y, q[2 if k % 2 else 3])
            f.px(24, y + 1, q[2])
    f.flames(FROST, h=5, seed=4, sides=1, gaps=.35)
    f.motes(6, FROST, seed=3)
    if f.strike:
        f.flash(24, 44, FROST)


def archmage(f):
    if f.alt == 0:
        return
    ramp = HEXES if f.alt == 1 else FROST
    f.flames(ramp, h=8, seed=3, sides=1, lean=-.3, gaps=.2)
    ex, ey = {0: (36, 23), 1: (36, 23), 2: (35, 25), 3: (36, 23), 4: (37, 23)}[f.p]
    for dx in (0, 3):
        f.px(ex + dx, ey, f.ramp(ramp)[0])
        f.px(ex + dx + 1, ey, f.ramp(ramp)[1])
        f.px(ex + dx, ey + 1, f.ramp(ramp)[2])
    hands = f.pts("#e6e6e6", "#b7d6e8")
    for k, (x, y) in enumerate(hands[:: max(1, len(hands) - 1)] if len(hands) > 1 else hands):
        f.ball(OXY(x) + 1, OXY(y, 1), 2.6 + (f.p >= 3) + (f.p == 4), FIRE if k else FROST)
    f.motes(8, ramp, seed=5)


def king(f):
    ramp = BLOOD
    if f.pts("#ff2020") or f.p == 3:
        f.eyes("#ff2020", ramp=ramp, tol=4)
    else:
        for x in (OXY(7), OXY(9)):
            for i, j, c in ((0, 0, 0), (1, 0, 1), (0, 1, 1), (1, 1, 2)):
                f.px(x + i, OXY(5, 1) + j, f.ramp(ramp)[c])
    f.glow("#5e0909", "#5f0909", "#c90000", ramp=ramp, light=.1)
    halo_fire = GOLD if f.alt == 0 else ramp
    f.flames(halo_fire, h=8, seed=5, sides=1, foot=26, gaps=.25)
    f.flames(LEAF, h=4, seed=8, sides=0, top=28, gaps=.4)
    f.motes(8, GOLD, seed=3)
    if f.strike:
        for side in (-1, 1):
            f.flash(*f.tip(side), BLOOD)


# the Lost Halls'
def colossus(f):
    """Each of his pillars down takes the gold out of a part of him; the last ones leave him cold."""
    f.glow("#ffdf3f", "#f2c43c", "#e2aa38", "#af6d2b", ramp=GOLD, light=.22, r=3, tol=12)
    cold = f.pts("#19006d", "#0d0049", "#1a0070", "#0e007f", "#0a004c", tol=30)
    for x, y in cold:
        f.pool(OXY(x), OXY(y, 1), 3, f.ramp(HEXES)[3], .4)
    for x, y in cold:
        f.lamp(OXY(x), OXY(y, 1), x, y, cold, f.ramp(HEXES)[1:], 1)
    for k in range(6):      # stones held up around him
        a = k * 1.047 + f.p * .35
        f.ball(24 + 19.5 * math.cos(a), 24 + 16 * math.sin(a), 1.3 + k % 3 * .6, STONE, "back")
    ramp = HEXES if len(cold) > 4 else GOLD
    f.motes(7, ramp, seed=4)
    if f.strike:
        for side in (-1, 1):
            f.flash(*f.tip(side), ramp)


def malus(f):
    ramp = {2: HEXES, 3: MIST, 4: GOLD, 5: FROST}.get(f.alt, FIRE)
    f.eyes(*{3: ("#66ffff", "#b2ffff"), 4: ("#fff699",) if f.strike else (), 5: ("#a0aab2",)}.get(f.alt, ()), ramp=ramp, tol=6)
    if f.alt in (0, 2, 4) and not f.strike:
        for x in (OXY(6), OXY(8)):
            for i, j, c in ((0, 0, 0), (1, 0, 1), (0, 1, 1), (1, 1, 2)):
                f.px(x + i, OXY(5, 1) + j, f.ramp(ramp)[c])
            f.pool(x, OXY(5, 1), 4, f.ramp(ramp)[2], .4)
    elif f.strike and f.alt in (0, 2):
        for x in (OXY(6), OXY(8)):
            for i, j, c in ((0, 0, 0), (1, 0, 1), (0, 1, 2)):
                f.px(x + i, OXY(6, 1) + j, f.ramp(ramp)[c])
    hand = {0: (36, 27), 1: (36, 27), 2: (36, 27), 3: (36, 24)}.get(f.p)
    if hand and f.alt in (0, 2, 5):
        x, y = hand
        f.pool(x - 4, y + 4, 9, f.ramp(ramp)[2], .35)
        for k in range(12):         # the fire in his hand, standing higher
            w = 4.2 * math.sin((k + 2) / 14 * math.pi) ** .8
            sway = math.sin(k * .6 + f.p * 2) * k * .16
            for i in range(-int(w), int(w) + 1):
                f.px(x + i + sway, y + 3 - k, f.ramp(ramp)[min(4, int(abs(i) / max(1, w) * 2 + k / 5))])
    f.flames(ramp if f.alt != 3 else MIST, h=5, seed=4, sides=0, gaps=.3)
    f.motes(9, ramp, seed=5)
    if f.strike:
        f.flash(36, 32, ramp)


def void_entity(f):
    f.flames(VOID, h=8, seed=6, sides=1, gaps=.2)
    f.eyes("#930049", "#d8006c", ramp=VOID, tol=6, trail=5)
    f.pool(25, 34, 6, f.ramp(VOID)[2], .6)
    f.motes(12, VOID, seed=4)
    if f.strike:
        f.flash(25, 34, VOID)


def void_still(f):
    """What it becomes: its light where the picture has any."""
    many = len(f.pts("#d8006c", "#9f004f", tol=6)) > 5
    (f.glow if many else f.eyes)("#d8006c", "#9f004f", ramp=VOID, tol=6, light=.3)
    f.flames(VOID, h=4, seed=6, sides=0, gaps=.3)
    f.motes(6, VOID, seed=4)


# the Arena's and Halloween's
def bride(f):
    ramp = GHOST
    if f.strike:
        f.eyes("#f90000", ramp=BLOOD, trail=0)
    f.flames(ramp, h=6, seed=3, sides=1, top=18, gaps=.3)
    f.motes(8, ("#ffe0e8", "#ff90a8", "#e03858", "#a01838", "#500c20"), seed=5, box=(1, 6, 46, 46), rise=-1, big=.6)
    if f.p < 3:
        veil(f)
    if f.strike:
        f.flash(OXY(7) + 1, OXY(5, 1), BLOOD)


def veil(f):
    """A band of white flowers in her hair."""
    for k, (x, y) in enumerate(((14, 0), (18, -1), (22, -1), (26, 0))):
        y += 16 + (2 if f.p == 1 else 0)
        c = "#ffffff" if k % 2 else "#ff90a8"
        if f.dead:
            c = "#c0d0ae" if k % 2 else "#3ce8a4"
        f.stamp((".c.", "cyc", ".c."), {"c": c, "y": "#ffd040"}, x, y - 1)


def caretaker(f):
    f.eyes("#ded60a", ramp=FIRE, tol=12)
    lamp = f.mid("#de4209", "#de4109")
    if lamp:
        x, y = lamp
        f.pool(x - 7, y, 13, f.ramp(FIRE)[2], .4)
        f.ball(x, y - 2, 2.6, FIRE)
        f.spark(x, y - 2, 4, FIRE)
    f.motes(8, FIRE, seed=4, box=(20, 10, 46, 46))
    f.flames(GHOST, h=4, seed=3, sides=0, foot=40, gaps=.4)
    if f.strike:
        f.flash(*(lamp or f.tip()), FIRE)


WISP = ("#4b894b", "#4f874e", "#6ab869", "#6fc16e", "#71c470", "#75d475", "#7ed87a", "#88ea85", "#8aea87",
        "#a2c4a2", "#afd3af", "#bce3bc", "#cdf7cd")


def skuld(f):
    """Ghost fire round his hem, clear of the head. What he shoots goes off over his open hand, or in the dark
    of the cloak when that's spread, as it leaves (looks.py has the hand out by then), then cools."""
    skuld_fire(f, 1)
    skuld_body(f)
    if f.p < 3:
        return
    if f.pts("#3b0000"):
        orb(f, 36, 28, LEAF, f.p == 3)
    else:
        orb(f, *f.mid("#35001d"), LEAF, f.p == 3)


def skuld_fading(f):
    """Coming apart, his fire going down with him."""
    skuld_fire(f, (9 - f.alt) / 5)
    skuld_body(f)


def skuld_fallen(f):
    """His remains: the fire's out, and nothing looks back."""
    skuld_body(f, False)


def skuld_fire(f, k):
    foot = [x for x in range(f.w) for y in range(38, 48) if f.solid(x, y)]
    if not foot or k <= 0:
        return
    left, right = min(foot), max(foot)
    for x, h, w, beat in ((left + 1, 12, 3, 0), (left - 2, 7, 2, 2), (left + 5, 15, 2.6, 4),
                          (right - 1, 12, 3, 1), (right + 2, 7, 2, 3), (right - 5, 15, 2.6, 5)):
        lick(f, x, 47, h * k, w, LEAF, beat)
    f.motes(round(4 * k), LEAF, seed=4, box=(max(2, left - 4), 20, min(45, right + 4), 40), big=.2)


def skuld_body(f, awake=True):
    """His own pale greens and a robe that stays wine-red, not neon, where the light falls; dark sockets with
    an ember in them, all red when he's angry. Raised, two thin splits in the robe."""
    f.true(*WISP)
    for x in range(0 if f.dead else f.w):
        for y in range(48):
            r, g, b, _ = f.body.getpixel((x, y))
            if r > 160 and g < 90 and b > 70:
                f.tint(x, y, "#b02a60", .85)
    if f.dead:
        for line in (((14, 39), (15, 40), (15, 41), (16, 42)), ((32, 37), (31, 38), (32, 39), (32, 40))):
            for k, (x, y) in enumerate(line):
                f.tint(x, y, SOUL[1] if k == 1 else SOUL[4], .75)
    angry = f.pts("#ed002b", "#ff0004", tol=4)
    if f.dead:
        dark = "#0a1a1e"
        eye = (dark, dark, SOUL[3], SOUL[2]) if angry else (dark, dark, dark, SOUL[2])
    else:
        dark = "#4a0010" if angry else "#26020a"
        eye = ("#ff2a1c", "#ffd8a8", "#e00c14", "#ff2a1c") if angry else (dark, dark, dark, "#ff2a1c")
    for x, y in angry or f.pts("#3b0000", tol=4):
        cx, cy = f.at(x, y)
        for k in range(4):
            f.px(cx + k % 2, cy + k // 2, eye[k] if awake else dark)


def orb(f, x, y, ramp, off):
    """A round of ghost fire where he strikes from: going `off` with four short points of light, or cooling."""
    if f.dead:
        ramp = VIOLET
    x, y = int(x), int(y) + (0 if off else 2)
    r = 4 if off else 2
    if off:
        for k in range(5, 8):
            for i, j in ((k, 0), (-k, 0), (0, -k), (0, k)):
                if k < 7 or j < 0 or i:
                    f.px(x + i, y + j, ramp[k - 4])
    for j in range(-r, r + 1):
        for i in range(-r, r + 1):
            d = math.hypot(i, j)
            if d <= r + .3:
                f.px(x + i, y + j, ramp[min(4, int(d * (3.4 if off else 1.6) / r) + (0 if off else 1))])


def esben(f):
    if f.alt == 2:      # the man he was
        f.motes(6, FROST, seed=4, box=(10, 18, 38, 46))
        return
    f.eyes("#88ff34", ramp=VENOM, tol=6, trail=3, light=.3)
    f.eyes("#9d011b", ramp=BLOOD, tol=6, trail=3, light=.3)
    f.flames(FROST, h=7, seed=3, sides=1, foot=36, gaps=.3)
    f.motes(10, FROST, seed=5, rise=-1)
    for k, (x, h) in enumerate(((12, 5), (17, 8), (30, 8), (35, 5))):      # ice standing on his shoulders
        y = 24 if f.p != 1 else 25
        for j in range(h):
            for i in range(-1 if j > 2 else 0, 2 if j > 2 else 1):
                f.px(x + i + (j - h) * (-.3 if x > 24 else .3), y - h + j, f.ramp(FROST)[1 if i < 0 else 2 if i == 0 else 3], "back")
    if f.strike:
        f.flash(*f.tip(), FROST)


def terrible(f):
    """His glasses lit green by what he's holding, and his own fumes about his feet."""
    lens = [(x, y) for x, y in f.pts("#210505", tol=4) if y < 7]       # his open mouth is the same black
    for x, y in lens:
        f.pool(OXY(x), OXY(y, 1), 3, f.ramp(VENOM)[2], .2)
    for x, y in lens:
        f.lamp(OXY(x), OXY(y, 1), x, y, lens, f.ramp(VENOM)[1:], 0)
    f.motes(6, VENOM, seed=4, box=(6, 26, 42, 46))
    flask = f.mid("#37c42d", "#00b82e", tol=6)
    if flask:
        x, y = flask
        f.pool(x - 5, y, 8, f.ramp(VENOM)[2], .35)
        f.flash(x, y, VENOM)


def creation(f, charged=False):
    """One green eye awake in all that flesh, and the stuff of the vats running off it. `charged`, with a
    coil's current in it: it climbs from spike to spike."""
    f.eyes("#00b82e", "#548920", ramp=ARC if charged else VENOM, tol=6, trail=0 if f.strike else 2, light=.3)
    f.motes(7, ARC if charged else VENOM, seed=5, box=(5, 18, 43, 46), rise=1 if charged else -1)
    if charged:
        current(f, ARC)
    if f.strike:
        f.flash(*f.tip(), ARC if charged else VENOM)


def creation_charged(f):
    creation(f, True)


def current(f, ramp):
    """Short sparks jumping between the ends of it."""
    ramp = f.ramp(ramp)
    ends = [f.at(x, y) for x, y in f.pts("#916a76", tol=6)][::3]
    rnd = f.rng(17)
    for x, y in rnd.sample(ends, min(4, len(ends))):
        for k in range(4):
            f.px(x, y, ramp[k // 2], "front")
            x, y = x + rnd.choice((-1, 1)), y - rnd.choice((0, 1, 1))
    for x, y in ends[f.p % 2::4]:
        f.spark(x, y, 1, ramp)


def plain(f):
    """Only the picture, finer."""


def dark(f):
    """A shadow it stands as: kept black (`Frame`'s `dark`)."""


def smoke(f):
    f.motes(8, HEXES, seed=4)


def light(f):
    f.motes(5, FROST, seed=4 + f.alt, box=(10, 18, 38, 46))


def gilded(f):
    f.eyes("#ff780f", ramp=FIRE)
    f.motes(7, GOLD, seed=4 + f.alt)
    f.spark(14 + f.alt * 3, 20 + f.alt * 2, 3, GOLD)


def cursed_crown(f):
    """The Forgotten King's crown before he's in it: the angrier it is, the more it burns."""
    anger = {3: 5, 4: 7, 5: 9}.get(f.alt, 0)
    if anger:
        f.flames(BLOOD, h=anger, seed=5, sides=1, gaps=.25)
    f.motes(5 + anger, BLOOD if anger else GOLD, seed=4, box=(6, 10, 42, 46))
    hole = f.mid("#000000", tol=2)
    if hole and f.alt < 5:
        x, y = hole
        for dx in (-2, 1):
            f.px(x + dx, y - 1, f.ramp(BLOOD)[1])
            f.px(x + dx, y, f.ramp(BLOOD)[2])


def idol(f):
    """A tomb god's statue: the gem in it lit, sand running off it."""
    f.glow("#62ffec", ramp=FROST, light=.4, tol=16)
    f.motes(5, SAND, seed=4, box=(4, 20, 44, 47), rise=-1)
