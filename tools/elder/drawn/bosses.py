"""What makes each boss an Elder's: the lights, fires and bigger strikes put on its own pictures (lift.py).
A painter takes a `Frame`; `f.alt` is the AltTexture it's drawn for (0: the boss as it stands)."""
import math

from .lift import BLOOD, FIRE, FROST, GHOST, GOLD, LEAF, SAND, SMOKE, STAR, STEEL, VENOM, VOID, WATER

LEG = ("#8cff70", "#3fe033", "#00b831", "#057023", "#033c18")
FEATHER = ("#ffd0c0", "#ff7a5c", "#e03030", "#960c24", "#4a0818")
HEXES = ("#fff0ff", "#e0a0ff", "#a050ff", "#5a1cc8", "#280a6c")
STONE = ("#fff8ec", "#d8d0d4", "#b5adb2", "#93888f", "#5a5058")
CONFETTI = ("#ff5c8c", "#ffe040", "#50e0ff", "#80f060", "#c070ff")
MIST = ("#ffffff", "#e4f4ff", "#b8dcf4", "#86b0d8", "#5a7cb0")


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
        f.blast(55, 38, 9, FIRE, n=9, seed=4)
        f.breath(56, 38, 13, 6, 9, FIRE, seed=3)
        f.ball(76, 38, 6, ("#c8ccd8", "#7c8296", "#484c60", "#282a3c", "#14141f"))
        for dx, dy, r in ((-9, -8, 2), (-5, 7, 2), (-14, 9, 1.5), (-17, -9, 1.5)):
            f.ball(76 + dx, 38 + dy, r, SMOKE, "back")
        f.motes(9, FIRE, seed=5, box=(56, 26, 80, 47), on="front")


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
        for k, (y, r) in enumerate(((27, 3), (37, 5), (45, 3))):
            f.trailed(66 + (k == 1) * 16, y, r, VENOM, 14 + 6 * (k == 1), seed=k)
        web(f, 45, 36, 34)
        f.motes(8, VENOM, seed=8, box=(46, 24, 90, 47), on="front")


def web(f, x, y, r):
    """A fan of web thrown to the right."""
    for a in (-34, -17, 0, 17, 34):
        for d in range(4, r):
            f.px(x + d * math.cos(math.radians(a)), y + d * math.sin(math.radians(a)) * .8, "#dcf0e0" if d % 5 else "#ffffff", "back")
    for d in (d for d in (12, 20, 28) if d < r):
        for a in range(-34, 35, 2):
            s = d - 2.2 * math.cos(math.radians((a % 17 - 8.5) * 10))
            f.px(x + s * math.cos(math.radians(a)), y + s * math.sin(math.radians(a)) * .8, "#b4d4bc", "back")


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
        f.arc(34, 30, 48, 13, -52, 46, STEEL, squash=.62)
        f.arc(30, 30, 42, 5, -40, 36, FIRE, squash=.62)
        f.motes(9, FIRE, seed=6, box=(60, 12, 92, 46), on="front")


def stheno(f):
    f.eyes("#000000", ramp=VENOM, tol=3, trail=2)
    f.flames(SMOKE, h=9, seed=4, sides=1, foot=30, lean=.2, gaps=.15)
    f.flames(VENOM, h=5, seed=6, sides=0, top=26, gaps=.35)
    f.glow("#ea1d2e", "#d11a2a", "#d1192c", ramp=BLOOD)
    f.motes(7, VENOM, seed=4, box=(6, 4, 42, 28))
    if f.strike:
        for k, (y, bend) in enumerate(((24, -9), (32, 0), (40, 8))):
            f.limb([(40, 30), (52, 30 + bend * .3), (64, y - 4 + 2 * k), (76 + 6 * (k == 1), y)], [2, 4, 4, 5], VENOM, "front")
            hx = 78 + 6 * (k == 1)
            f.ball(hx, y, 3.4, VENOM)
            f.px(hx + 1, y - 1, "#b01020")
            f.px(hx + 4, y + 1, "#ffffff")
            f.px(hx + 4, y + 2, "#ffffff")
        f.motes(8, VENOM, seed=9, box=(48, 16, 92, 46), on="front")


def septavius(f):
    f.flames(GHOST, h=8, seed=3, sides=1, top=10, lean=-.4, x1=30, gaps=.25)
    f.eyes("#ee0000", ramp=BLOOD, trail=2, light=.15)
    if f.strike:
        for x in (7, 9):
            for i, j, c in ((0, 0, 0), (1, 0, 1), (0, 1, 1), (1, 1, 2)):
                f.px(OXY(x) + i, OXY(2, 1) + j, f.ramp(FIRE)[c])
    f.motes(7, GHOST, seed=2, box=(2, 24, 40, 46))
    if f.strike:
        for x, y, r, s in ((84, 31, 5, 1), (68, 22, 4, 2), (67, 41, 4, 3), (54, 32, 3, 4)):
            f.trailed(x, y, r, GHOST, 15, seed=s, skull=r > 3)


def limon(f):
    f.flames(FIRE, h=8, seed=2, sides=1, x1=24, gaps=.25)
    f.flames(FROST, h=8, seed=5, sides=1, x0=24, gaps=.25)
    f.eyes("#ffffff", ramp=("#ffffff", "#ffffff", "#ffffd0", "#ffe0a0", "#ffc060"), tol=1)
    f.motes(6, FIRE, seed=3, box=(1, 8, 20, 44))
    f.motes(6, FROST, seed=4, box=(28, 8, 47, 44))
    if f.strike:
        for i in range(44):
            a = i / 44 * 2.6 * math.pi
            for s, ramp in ((1, FIRE), (-1, FROST)):
                y = 30 + s * 9 * math.sin(a) * (1 - i / 60)
                r = 2.6 - i * .02
                f.ball(42 + i, y, r, ramp, "back" if math.cos(a) * s < 0 else "front")
        f.blast(86, 30, 9, FIRE, n=8, seed=2, on="back")
        f.blast(87, 31, 6, FROST, n=6, seed=3)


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
        f.breath(40, 30, 40, 6, 20, FIRE, seed=8, on="back")
        f.ball(80, 30, 9, FIRE, soft=1.2)
        f.skull(81, 30, eye="#8a1a0a")
        f.motes(9, FIRE, seed=9, box=(50, 12, 94, 46), on="front")


def ruthven(f):
    f.eyes("#d30017", ramp=BLOOD, trail=3)
    f.flames(BLOOD, h=5, seed=4, sides=1, top=26, gaps=.4)
    for k, (x, y) in enumerate(((8, 13), (39, 10), (43, 25)) if not f.strike else ()):
        bat(f, x + (f.p * (k + 1)) % 3 - 1, y + (f.p + k) % 3 - 1, f.p + k)
    if f.strike:
        f.arc(36, 30, 40, 7, -44, 44, BLOOD, squash=.6, on="back")
        for k, (x, y) in enumerate(((56, 20), (66, 34), (76, 18), (84, 29), (74, 43), (56, 44))):
            bat(f, x, y, k, big=k % 2 == 1)


def bat(f, x, y, beat=0, big=False):
    c = {"k": "#1e1428", "r": "#d8182c", "h": "#4c2a50", "e": "#ffe070"}
    up = ("k.....k", "kr.k.rk", "krkhkrk", ".kkekk.", "...k...")
    down = ("...k...", ".kkhkk.", "krkekrk", "kr.k.rk", "k.....k")
    rows = down if beat % 2 else up
    if big:
        rows = ("k........k", "kk.k..k.kk", "krkkhhkkrk", "krrkekerrk", ".krkhhkrk.", "..k.kk.k..") if not beat % 2 else \
            ("...k..k...", ".kkkhhkkk.", "krrkekerrk", "krkkhhkkrk", "kk..kk..kk", "k........k")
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
        f.pool(38, 26, 6, "#ffe680", .4)
        for k, a in enumerate(range(-40, 41, 16)):
            c = CONFETTI[k % 5]
            for d in range(6, 38):
                yy = 28 + d * math.sin(math.radians(a)) * .7 + 1.8 * math.sin(d * .55 + k)
                f.px(48 + d * math.cos(math.radians(a)), yy, ("#a4ffd0" if d % 4 else "#3ce8a4") if f.dead else c if d % 6 < 4 else "#ffffff")
        f.blast(49, 28, 9, GOLD, n=10, seed=2)
        for k in range(14):
            x, y = r.uniform(58, 92), r.uniform(8, 46)
            f.stamp(("cc", "cc"), {"c": CONFETTI[k % 5] if not f.dead else "#3ce8a4"}, int(x), int(y))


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
        f.arc(34, 30, 52, 14, -48, 48, WATER, squash=.6)
        f.arc(30, 30, 44, 4, -38, 38, STEEL, squash=.6)
        f.motes(12, WATER, seed=8, box=(50, 10, 94, 46), on="front")


def thessal(f):
    f.eyes("#323825", ramp=WATER, tol=4)
    f.motes(9, WATER, seed=3, box=(1, 6, 46, 46), big=.5)
    if f.p < 3:
        s = f.p % 3
        f.limb([(4, 45), (13, 47), (28, 46), (42, 44), (45, 37 + s), (41, 34 + s)], [3, 4, 4, 4, 3, 2], WATER)
        f.limb([(43, 20 + s), (46, 27), (44, 34)], [1.5, 2.4, 1.5], WATER)
        crown(f, *(f.mid("#63b275", "#63b274") or (20, 17)))
    else:
        for k, y in enumerate((20, 28, 36, 43)):
            q = math.sin(f.p * 2 + k * 1.4) * 4
            f.limb([(24 - 15 + k * 2 + q, y), (24 + q, y + 4), (24 + 15 - k * 2 + q, y - 1)], [2, 3, 2], WATER, "front" if k % 2 else "back")
    if f.strike:
        for k, (y0, amp) in enumerate(((22, 5), (32, -6), (41, 4))):
            f.limb([(41, 24 + k * 8), (53, y0 + amp), (67, y0 - amp), (82 + 5 * (k == 1), y0)], [3, 5, 5, 3], WATER)
            f.ball(84 + 5 * (k == 1), y0, 3.4, WATER)
        f.motes(12, WATER, seed=8, box=(48, 8, 94, 47), on="front", big=.5)


def crown(f, x, y):
    """A small crown of coral."""
    c = {"p": "#ff8a70", "q": "#ffc8a8", "g": "#ffd040"} if not f.dead else {"p": "#3ce8a4", "q": "#a4ffd0", "g": "#c0d0ae"}
    f.stamp(("q..q..q", "p..p..p", "pp.p.pp", ".ggggg."), c, int(x) - 4, int(y) - 5)


def tomb_defender(f):
    for x, y in ((20, 21), (25, 21)):
        for i, c in ((0, 0), (1, 1)):
            f.px(x + i, y, f.ramp(FIRE)[c])
        f.pool(x, y, 4, "#ff9a1c", .5)
    f.cracks(4, seed=6, ramp=GOLD) if not f.dead else None
    f.motes(9, SAND, seed=3, box=(1, 26, 46, 47), big=.5)
    f.flames(SAND, h=4, seed=5, sides=0, top=34, gaps=.3)
    if f.strike:
        for k in range(5):
            x, h = 48 + k * 9, (13, 20, 26, 17, 10)[k]
            for i in range(-4, 5):
                top = 47 - h * (1 - abs(i) / 4.6)
                for y in range(int(top), 48):
                    f.px(x + i, y, f.ramp(SAND)[1 if i < -1 else 2 if i < 1 else 3 if i < 3 else 4])
        f.motes(14, SAND, seed=9, box=(46, 16, 92, 44), on="front", big=.5)


def tomb_support(f):
    f.eyes("#61ffea", "#61ffe9", ramp=STAR, trail=2)
    halo(f, 21, 21, 11, GOLD)
    f.motes(8, STAR, seed=3, box=(1, 4, 46, 46))
    f.spark(5, 12 + f.p % 3, 2 + f.p % 2, STAR, "back")
    f.spark(42, 9 + (f.p + 1) % 3, 3 - f.p % 2, STAR, "back")
    if f.strike:
        f.arc(58, 29, 26, 11, -78, 78, STAR, squash=.72)
        for x, y, s in ((54, 17, 3), (62, 30, 4), (54, 42, 3), (91, 14, 2), (91, 44, 2)):
            f.spark(x, y, s, STAR)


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
        f.breath(50, 29, 24, 3, 10, LEAF, seed=5)
        f.ball(80, 29, 7, LEAF, soft=.6)
        f.spark(80, 28, 5, GOLD)
        for k in range(4):
            f.limb([(54 + k * 10, 47), (55 + k * 10, 42), (53 + k * 10 + k % 2 * 4, 37 - k % 2 * 3)], [4, 3, 1], LEAF)
        f.motes(8, LEAF, seed=9, box=(50, 12, 94, 46), on="front", big=.6)


# the Nest's and the Draconis hall's dragons
def dragon(ramp, eyes, tol=10, heat=5, mouth=(40, 37), wide=20, shape="breath"):
    def paint(f):
        lying = f.alt == 1
        f.eyes(*eyes, ramp=ramp, tol=tol, trail=0 if lying else 2)
        f.flames(ramp, h=heat, seed=3, sides=1, foot=34, gaps=.35)
        f.motes(9, ramp, seed=4, box=(1, 4, 46, 45))
        if f.p == 3:
            f.pool(mouth[0] - 4, mouth[1], 6, ramp[1], .5)
        if f.strike:
            x, y = mouth
            f.breath(x, y, 92 - x, 4, wide, ramp, seed=6)
            if shape == "shards":
                for dx, dy, n in ((16, -11, 10), (30, -13, 12), (24, 9, 10), (44, -10, 9), (42, 8, 10)):
                    f.dart(x + dx, min(45, y + dy), n, ramp, half=1)
            else:
                f.blast(x + 3, y, 6, ramp, n=8, seed=3)
            f.motes(12, ramp, seed=8, box=(50, 14, 94, 47), on="front")
    return paint


limoz = dragon(VENOM, ("#6eb8aa",), heat=4)
limoz_hall = dragon(VENOM, ("#73ff2f",), heat=4, mouth=(43, 37))
nikao = dragon(FROST, ("#b3faf2", "#b4faf3"), mouth=(28, 33), wide=22, shape="shards")
nikao_hall = dragon(FROST, (), mouth=(34, 32), wide=22, shape="shards")
pyyr = dragon(FIRE, ("#d0eb50",), heat=6, mouth=(40, 28), wide=24)
pyyr_hall = dragon(FIRE, ("#f98d1b",), heat=6, mouth=(47, 27), wide=22)
feargus = dragon(HEXES, ("#9f2a61",), heat=5, mouth=(42, 39), shape="shards")
feargus_hall = dragon(HEXES, (), heat=5, mouth=(40, 37), shape="shards")
serpent = dragon(VENOM, (), heat=4, mouth=(41, 26))


def statue(f):
    """An ivory dragon: only a glimmer about it, and its breath."""
    f.motes(5, GOLD, seed=4, box=(2, 6, 45, 44))
    if f.strike:
        f.breath(43, 33, 48, 4, 18, GOLD, seed=6)


def wyvern(f):
    f.eyes("#ff780f", ramp=FIRE, trail=4)
    f.flames(GOLD, h=4, seed=3, sides=0, foot=32, gaps=.4)
    five = (FIRE, VENOM, FROST, HEXES, GOLD)
    for k, ramp in enumerate(five):
        a = k * 1.257 + f.p * .5
        f.ball(24 + 21 * math.cos(a), 25 + 15 * math.sin(a), 1.7, ramp, "back")
    if f.strike:
        for k, ramp in enumerate((FROST, VENOM, GOLD, FIRE, HEXES)):
            y = 12 + k * 8
            f.limb([(46, 29), (56, 29 + (y - 29) * .5), (70, y), (84, y)], [2, 3, 3.4, 2.6], ramp, "front")
            f.ball(87, y, 3.6, ramp)


def mirror(f):
    f.glow("#deb609", "#deba09", "#deb309", ramp=GOLD, light=.3)
    f.motes(9, FROST, seed=4)
    f.flames(FROST, h=4, seed=3, sides=0, gaps=.3)
    if f.strike:
        f.breath(40, 38, 50, 5, 20, FROST, seed=6)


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
        f.arc(30, 34, 50, 15, -44, 34, FROST, squash=.7)
        for k, (x, y) in enumerate(((50, 44), (58, 46), (67, 43), (75, 45))):
            f.ball(x, y, 2 - k % 2 * .6, STONE)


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
        f.ball(OXY(x) + 1, OXY(y, 1), 2.6 + (f.p >= 3), FIRE if k else FROST)
    f.motes(8, ramp, seed=5)
    if f.strike:
        f.trailed(80, 22, 6, FIRE, 26, seed=2)
        f.trailed(80, 38, 6, FROST, 26, seed=5)
        f.arc(54, 30, 22, 3, -80, 80, HEXES, on="back")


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
        for k, y in enumerate((14, 30, 45)):
            sword(f, 54 + 9 * (k == 1), y - (k == 2), 30)
        f.arc(38, 30, 28, 5, -60, 60, BLOOD, on="back")


def sword(f, x, y, n):
    """A blade flying right."""
    q, g = f.ramp(STEEL), f.ramp(GOLD)
    for i in range(5):
        f.px(x + i, y, "#6a3418" if i % 2 else "#8a4a20")
    for j in range(-3, 4):
        f.px(x + 5, y + j, g[1 if j < 0 else 2])
        f.px(x + 6, y + j, g[3])
    for i in range(7, n):
        half = 2 if i < n - 5 else 1 if i < n - 2 else 0
        for j in range(-half, half + 1):
            f.px(x + i, y + j, q[0 if j == -half else 1 if j < 0 else 2 if j == 0 else 3])
    f.spark(x + n - 6, y - 2, 2, STEEL)


# the Lost Halls'
def colossus(f):
    """Each of his pillars down takes the gold out of a part of him; the last ones leave him cold."""
    f.glow("#ffdf3f", "#f2c43c", "#e2aa38", "#af6d2b", ramp=GOLD, light=.22, r=3, tol=12)
    cold = f.pts("#19006d", "#0d0049", "#1a0070", "#0e007f", "#0a004c", tol=30)
    for x, y in cold:
        f.pool(OXY(x), OXY(y, 1), 3, f.ramp(HEXES)[3], .4)
    for x, y in cold:
        for i, j, c in ((0, 0, 1), (1, 0, 2), (0, 1, 2), (1, 1, 3)):
            f.px(OXY(x) + i, OXY(y, 1) + j, f.ramp(HEXES)[c])
    for k in range(6):      # stones held up around him
        a = k * 1.047 + f.p * .35
        f.ball(24 + 19.5 * math.cos(a), 24 + 16 * math.sin(a), 1.3 + k % 3 * .6, STONE, "back")
    ramp = HEXES if len(cold) > 4 else GOLD
    f.motes(7, ramp, seed=4)
    if f.strike:
        f.arc(38, 33, 48, 8, -40, 40, ramp, squash=.62)
        f.arc(34, 33, 36, 5, -36, 36, ramp, squash=.62)
        for k, (x, y, r) in enumerate(((60, 17, 3), (72, 26, 4), (66, 42, 4), (82, 38, 3), (54, 45, 2), (84, 18, 2))):
            f.ball(x, y, r, STONE)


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
        ring(f, 68, 30, 17, ramp)
        f.motes(9, ramp, seed=8, box=(48, 10, 92, 46), on="front")


def ring(f, x, y, r, ramp):
    """His sign: a ring in a ring, a light breaking in it."""
    q = f.ramp(ramp)
    for a in range(0, 720):
        a = math.radians(a / 2)
        f.px(x + r * math.cos(a), y + r * math.sin(a), q[1])
        f.px(x + (r - 1) * math.cos(a), y + (r - 1) * math.sin(a), q[2])
        f.px(x + (r + 1) * math.cos(a), y + (r + 1) * math.sin(a), q[3])
    for k in range(48):
        a = math.radians(k * 7.5)
        if k % 6 < 3:
            f.px(x + (r - 4) * math.cos(a), y + (r - 4) * math.sin(a), q[2])
        if k % 6 == 4:
            f.px(x + (r + 3) * math.cos(a), y + (r + 3) * math.sin(a), q[1])
    f.blast(x, y, 12, ramp, n=8, seed=2)


def void_entity(f):
    f.flames(VOID, h=8, seed=6, sides=1, gaps=.2)
    f.eyes("#930049", "#d8006c", ramp=VOID, tol=6, trail=5)
    f.pool(25, 34, 6, f.ramp(VOID)[2], .6)
    f.motes(12, VOID, seed=4)
    if f.strike:
        for k, (y, b) in enumerate(((14, -8), (30, 5), (45, 7))):
            f.limb([(34, 32), (50, 30 + b), (64, y + (4 if k % 2 else -3)), (82, y)], [4, 5, 4, 1.4], VOID, "back")
        f.ball(70, 30, 10, VOID, soft=1.5)
        for j in range(-6, 7):
            for i in range(-2, 3):
                if abs(i) * 3 + abs(j) < 8:
                    f.px(70 + i, 30 + j, "#ffffff" if abs(i) * 3 + abs(j) < 4 else "#1a0436")
        f.motes(10, VOID, seed=9, box=(48, 8, 94, 46), on="front")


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
        for k, r in enumerate((16, 27, 38)):
            f.arc(40, 26, r, 5, -42, 42, ramp if k % 2 else BLOOD, squash=.8)
        f.motes(8, BLOOD, seed=8, box=(52, 8, 88, 46), on="front", big=.7)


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
        f.breath(48, 33, 44, 5, 26, FIRE, seed=7)
        for x, y in ((66, 27), (74, 38), (82, 29)):
            f.skull(x, y, eye="#8a1a0a")


def skuld(f):
    f.flames(LEAF, h=9, seed=5, sides=1, foot=24, gaps=.15)
    f.eyes("#3b0000", "#ed002b", "#ff0004", ramp=("#ffb060", "#ff4030", "#d00820", "#7a0418", "#3b0000"), tol=4, light=.12)
    f.glow("#deaa0e", "#dead0e", "#dea60e", "#dea30e", ramp=GOLD, light=.1, tol=3)
    f.motes(8, LEAF, seed=4)
    f.flames(BLOOD, h=3, seed=8, sides=0, top=30, gaps=.4)
    if f.strike and f.alt in (0, 1):
        for x, y, r, s in ((84, 29, 5, 1), (68, 17, 4, 2), (69, 41, 4, 3), (54, 29, 3, 4)):
            f.trailed(x, y, r, LEAF, 16, seed=s, skull=r > 3)


def skuld_fading(f):
    f.motes(6, LEAF, seed=4)
    f.eyes("#ff0004", ramp=BLOOD, tol=4)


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
        for k, (x, y, n) in enumerate(((58, 15, 16), (70, 26, 20), (56, 34, 18), (74, 41, 16), (50, 44, 12))):
            f.dart(x, y, n, FROST, half=1 + (k == 1))
        f.breath(40, 28, 46, 3, 24, ("#e8fbff", "#b0e4fa", "#74bce8", "#4a88c8", "#30609c"), seed=5, on="back")
        f.motes(10, FROST, seed=9, box=(48, 8, 94, 46), on="front")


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
