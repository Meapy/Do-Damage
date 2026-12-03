"""The Duat's art (tools/build_duat.py): Kheperu, the Many-Formed, in his second form (a flame in
each hand, cyan Djet and lime Neheh), cracking, and a glimpse of his last form; the copies of the
show of force; the keepers drawn so far; Oryx's Wardblade; the sealed Rift to Part III; shots,
minions and the floors.

Built on tools/black_between/bosses.py's helpers: light from the upper left, the client adds the
black outline (`outline` is for previews only)."""
import base64, io, json, math, os, random, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
from black_between.bosses import Canvas, R, C, poly_mask, ell_mask, sparkle, orb, outline, spectral, F_ROBE, F_MASK  # noqa: E402
from PIL import Image  # noqa: E402

CYAN = R("#06303e", "#0d7590", "#27c6e4", "#a6f6ff")
LIME = R("#223e06", "#4f8e10", "#97de26", "#e4ff9c")
SILVER = R("#3a4a5a", "#7890a8", "#bcd2e2", "#f2fbff")
VOIDC = "#05030a"


def flame(cv, cx, base, h, w, ramp, frame, seed=0, lean=0.0):
    """A tall flame: a teardrop that licks upward, its tongues moving with the frame."""
    pts, mid = set(), {}
    for y in range(int(base - h), int(base) + 1):
        t = (base - y) / h  # 0 at the base, 1 at the tip
        if t < 0 or t > 1:
            continue
        half = w * .5 * min(1, t * 5 + .35) * (1 - t) ** .85
        wob = math.sin(t * 5.5 - frame * 2.1 + seed) * t * 1.8 + lean * t * h * .3
        mid[y] = cx + wob
        for x in range(int(cx - half + wob) - 1, int(cx + half + wob) + 2):
            if abs(x + .5 - (cx + wob)) <= half:
                pts.add((x, y))
    # licks off the sides in the upper half, moving with the frame
    lk = random.Random(seed * 7 + frame * 3)
    for y in list(mid):
        t = (base - y) / h
        if .3 < t < .8 and lk.random() < .35:
            row = [x for (x, yy) in pts if yy == y]
            if row:
                pts.add((max(row) + 1, y) if lk.random() < .5 else (min(row) - 1, y))
    # a tongue breaking off the top, and an ember above it
    rnd = random.Random(seed * 13 + frame)
    tip = mid[min(mid)]
    side = rnd.choice((-1, 1))
    pts.add((int(tip + side), int(base - h)))
    pts.add((int(tip + side * 1.5), int(base - h - 1)))
    cv.px(tip - side * 1.5, base - h - 2 - frame % 2, ramp[2])
    for (x, y) in pts:
        t = (base - y) / h
        m = mid.get(y, cx)
        d = abs(x + .5 - m)
        edge = (x - 1, y) not in pts or (x + 1, y) not in pts or (x, y - 1) not in pts
        if t < .38 and d < 1.0:
            c = "#ffffff"
        elif t < .6 and d < 1.6:
            c = ramp[3]
        elif edge:
            c = ramp[1]
        else:
            c = ramp[2]
        cv.px(x, y, c)
    for (x, y) in pts:  # a soft glow round it
        for dx, dy in ((1, 0), (-1, 0), (0, -1)):
            if (x + dx, y + dy) not in pts and cv.get(x + dx, y + dy)[3] == 0:
                cv.px(x + dx, y + dy, ramp[1], 90)


def kheperu(frame=0, cast=False):
    """The Mysterious One, second form: 32x32."""
    cv = Canvas()
    # the heavens' ring, broken in two: cyan arc on his right hand side, lime on his left, gaps between
    for i in range(80):
        a = i / 80 * 6.283
        deg = math.degrees(a) % 360
        if 80 < deg < 100 or 260 < deg < 280:
            continue  # the breaks, top and bottom
        x, y = 16.5 + math.cos(a) * 7.0, 7.5 + math.sin(a) * 6.8
        ramp = CYAN if math.cos(a) < 0 else LIME
        lv = 3 if math.cos(a + 2.4) > .5 else 2
        cv.px(x, y, ramp[lv])
        if i % 10 == 3:
            cv.px(16.5 + math.cos(a) * 8.0, 7.5 + math.sin(a) * 7.8, ramp[1])
    # the robe: the same night sky, its nebulae now cyan and lime
    robe = poly_mask([(13, 9), (19, 9), (22, 14), (23.5, 21), (25.5, 29), (21.5, 30.5), (16, 31), (10.5, 30.5), (6.5, 29), (8.5, 21), (10, 14)])
    rnd = random.Random(11 + frame)
    for (x, y) in robe:
        lv = 1
        if (x - 1, y) not in robe or (x, y - 1) not in robe:
            lv = 3
        elif (x + 1, y) not in robe or (x, y + 1) not in robe:
            lv = 0
        elif x < 13:
            lv = 2
        cv.px(x, y, F_ROBE[lv])
    for (x, y) in robe:
        n1 = math.sin(x * .6 + y * .32 + frame * .4) + math.sin(y * .5 - x * .22)
        if n1 > 1.45 and y > 14 and 10 < x < 23:
            cv.px(x, y, "#126a80" if x < 16 else "#4a7a14", 120)
    stars = [p for p in robe if p[1] > 13 and 9 < p[0] < 24]
    for (x, y) in rnd.sample(stars, 14):
        cv.px(x, y, "#ffffff" if rnd.random() < .4 else ("#a6f6ff" if x < 16 else "#e4ff9c"))
    sparkle(cv, 16, 23, "#cfe8ff")
    # the hem dissolving into flame-coloured embers
    for (x, y) in robe:
        if (x, y + 1) not in robe and (x + y + frame) % 3 != 0:
            cv.px(x, y, CYAN[2] if x < 16 else LIME[2])
    for (x, y) in ((5, 30), (8, 31), (24, 31), (27, 30), (12, 31), (20, 31)):
        cv.px(x, y + (frame % 2) * -1, CYAN[3] if x < 16 else LIME[3])
    # the mantle, edged in silver now, a clasp of both flames
    mantle = poly_mask([(10.5, 11), (21.5, 11), (24, 15.5), (19, 16.5), (16.5, 15), (14, 16.5), (8.5, 15.5)])
    cv.shade(mantle, F_ROBE, grad=lambda x, y: 2 if x < 15 else 1)
    for (x, y) in mantle:
        if (x, y + 1) not in mantle:
            cv.px(x, y, SILVER[2] if (x + y) % 3 else SILVER[3])
    cv.px(16, 14, CYAN[3]); cv.px(17, 14, LIME[3]); cv.px(16, 15, CYAN[2]); cv.px(17, 15, LIME[2])
    # the hood, as in Part I, but its rim burns silver-white now, and the void inside is wider
    hood = poly_mask([(16.5, 1), (20.5, 2.8), (23, 7), (23, 11), (21, 13.5), (12, 13.5), (10, 11), (10, 7), (12.5, 2.8)])
    cv.shade(hood, F_ROBE, grad=lambda x, y: 2 if x < 16 else 1)
    face = ell_mask(16.5, 8.3, 3.3, 3.6)
    for (x, y) in face:
        cv.px(x, y, F_MASK[0] if x > 16 else F_MASK[1])
    for (x, y) in hood - face:
        if any((x + dx, y + dy) in face for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1))):
            cv.px(x, y, SILVER[3] if y < 7 else SILVER[2])
    cv.px(16, 2, SILVER[2]); cv.px(17, 2, SILVER[1])  # the seam at the hood's peak
    for (x, y) in ((14, 10), (19, 10), (16, 11)):
        cv.px(x, y, "#2a2660")  # faint stars inside the void
    # the eyes: cyan and lime; and a third, shut, on his brow (the final form, not yet)
    ce, le = (CYAN[3], LIME[3]) if not cast else ("#ffffff", "#ffffff")
    cv.px(15, 8, ce); cv.px(18, 8, le)
    cv.px(15, 9, CYAN[1]); cv.px(18, 9, LIME[1])
    if cast:
        cv.px(14, 8, CYAN[2]); cv.px(19, 8, LIME[2])
    cv.px(16, 6, "#6a6a8a"); cv.px(17, 6, "#6a6a8a")  # the shut third eye
    if cast:
        cv.px(16, 6, "#ffffff", 170); cv.px(17, 6, "#ffffff", 170)
    # arms out from the sleeves, a flame in each hand: cyan in his right (our left), lime in his left
    if cast:
        cv.shade(poly_mask([(9.5, 13.5), (12, 14.5), (7.5, 17.5), (5.5, 16.5)]), F_ROBE)
        cv.shade(poly_mask([(20, 14.5), (22.5, 13.5), (26.5, 16.5), (24.5, 17.5)]), F_ROBE)
        flame(cv, 5, 18, 16, 6.4, CYAN, frame, seed=1, lean=-.12)
        flame(cv, 27, 18, 16, 6.4, LIME, frame, seed=4, lean=.12)
    else:
        cv.shade(poly_mask([(9.5, 14), (11.5, 15), (8, 21), (5.5, 20.5)]), F_ROBE)
        cv.shade(poly_mask([(21, 15), (23, 14), (27, 20.5), (24.5, 21)]), F_ROBE)
        flame(cv, 5.5, 21, 17, 7.0, CYAN, frame, seed=1, lean=-.05)
        flame(cv, 27.5, 21, 17, 7.0, LIME, frame, seed=4, lean=.05)
    return cv.img


def wardblade(charge=0.0):
    """Oryx's Wardblade, 16x32: the sword he sealed the wall with. Elysium's gold, marble, turquoise."""
    cv = Canvas(16, 32)
    GOLD = R("#6a4410", "#b07e1c", "#e8b848", "#fff0b0")
    MARBLE = R("#8a8a94", "#c8c8d0", "#ececf2", "#ffffff")
    TURQ = R("#0c5a5a", "#16a0a0", "#4ae0d0", "#c0fff6")
    blade = poly_mask([(6.5, 1), (9.5, 1), (10, 20), (8, 23), (6, 20)])
    cv.shade(blade, MARBLE, grad=lambda x, y: 2 if x < 8 else 1)
    for y in range(3, 20):
        cv.px(8, y, TURQ[2] if (y + int(charge * 10)) % 4 else TURQ[3])  # the fuller, lit as it charges
    guard = poly_mask([(1.5, 21), (14.5, 21), (13, 23.5), (3, 23.5)])
    cv.shade(guard, GOLD)
    cv.px(1, 21, GOLD[3]); cv.px(14, 21, GOLD[2])
    orb(cv, 8, 22.2, 1.3, TURQ)
    cv.shade(poly_mask([(6.8, 24), (9.2, 24), (9.2, 29), (6.8, 29)]), R("#2a1a0c", "#4a2e16", "#6a4422", "#8a5a30"))
    for y in (25, 27):
        cv.px(7, y, GOLD[2]); cv.px(8, y, GOLD[1])
    orb(cv, 8, 30, 1.4, GOLD)
    # where it stands: cracks of light in the ground at its foot
    for (x, y) in ((4, 31), (5, 30), (11, 31), (12, 30), (3, 30)):
        cv.px(x, y, TURQ[2], 200)
    if charge > 0:
        for (x, y) in blade:
            if (x - 1, y) not in blade or (x + 1, y) not in blade:
                cv.px(x, y, TURQ[3], int(80 + 175 * charge))
    return cv.img


def weigher(frame=0):
    """Quest example: the Weigher of Stars, 32x32. A floating balance with one eye; one pan burns
    cyan, the other lime, and whichever side it leans to, that flame's attacks come."""
    cv = Canvas()
    STONE = R("#1a1f30", "#323a56", "#5a6488", "#9aa6cc")
    tilt = (-1.5, 0, 1.5, 0)[frame % 4]
    # the column
    cv.shade(poly_mask([(14.5, 9), (17.5, 9), (18, 26), (14, 26)]), STONE, grad=lambda x, y: 2 if x < 16 else 1)
    cv.shade(poly_mask([(11, 25), (21, 25), (22, 28.5), (10, 28.5)]), STONE)
    for (x, y) in ((9, 30), (12, 31), (20, 31), (23, 30)):
        cv.px(x, y, "#a6b0ff")  # it floats on stars
    # the beam, tilted
    beam = poly_mask([(3, 11 + tilt), (29, 11 - tilt), (29, 12.6 - tilt), (3, 12.6 + tilt)])
    cv.shade(beam, SILVER)
    # the eye at the top
    m = ell_mask(16, 7, 3.4, 3.4)
    cv.shade(m, STONE)
    eye = ell_mask(16, 7, 2.2, 1.4)
    for (x, y) in eye:
        cv.px(x, y, "#f2f6ff")
    cv.px(16, 7, "#05030a"); cv.px(15, 7, "#05030a")
    cv.px(16, 6, CYAN[3] if frame % 2 else LIME[3])
    # chains and pans
    for side, ramp, x0 in ((-1, CYAN, 4.5), (1, LIME, 27.5)):
        ty = 12 + (-tilt if side > 0 else tilt)
        for k in range(6):
            cv.px(x0 - 1.5, ty + 1 + k, SILVER[1] if k % 2 else SILVER[2])
            cv.px(x0 + 1.5, ty + 1 + k, SILVER[1] if k % 2 else SILVER[2])
        pan = poly_mask([(x0 - 4, ty + 7), (x0 + 4, ty + 7), (x0 + 2.5, ty + 9.5), (x0 - 2.5, ty + 9.5)])
        cv.shade(pan, SILVER)
        flame(cv, x0, ty + 7, 6, 4.4, ramp, frame, seed=2 if side < 0 else 5)
    return cv.img


def warden(frame=0):
    """Quest example: the Warden of the Seal, 16x32. An obelisk Oryx set to hold the wall, still
    standing, chained, its turquoise eye gone lime where the Between got in."""
    cv = Canvas(16, 32)
    MARBLE = R("#6a6a78", "#a8a8b8", "#dcdce6", "#ffffff")
    GOLD = R("#6a4410", "#b07e1c", "#e8b848", "#fff0b0")
    bob = (0, -1, 0, 1)[frame % 4]
    ob = poly_mask([(8, 1 + bob), (12, 6 + bob), (12, 25 + bob), (4, 25 + bob), (4, 6 + bob)])
    cv.shade(ob, MARBLE, grad=lambda x, y: 2 if x < 8 else 1)
    for x in range(4, 13):
        cv.px(x, 8 + bob, GOLD[2]); cv.px(x, 23 + bob, GOLD[1])
    # the eye, half turquoise and half the Between's lime
    for (x, y) in ell_mask(8, 13 + bob, 2.4, 2.4):
        cv.px(x, y, "#16a0a0" if x < 8 else LIME[2])
    cv.px(8, 13 + bob, "#ffffff"); cv.px(7, 12 + bob, "#c0fff6")
    # cracks through which the void shows
    for (x, y) in ((9, 16), (10, 17), (10, 18), (9, 19), (6, 20), (5, 21)):
        cv.px(x, y + bob, VOIDC)
    cv.px(10, 17 + bob, LIME[3])
    # chains slanting off it, and the stars under it
    for k in range(5):
        cv.px(3 - k * .6, 10 + k * 2 + bob, GOLD[2] if k % 2 else GOLD[1])
        cv.px(12 + k * .6, 10 + k * 2 + bob, GOLD[2] if k % 2 else GOLD[1])
    for (x, y) in ((3, 29), (8, 30), (12, 29), (6, 31)):
        cv.px(x, y, "#a6b0ff")
    return cv.img


def wisp(frame=0):
    """Minion example, 8x8: an ember of Neheh that drifts, returns, drifts."""
    cv = Canvas(8, 8)
    flame(cv, 4, 6.5, 5.5, 4.2, LIME, frame, seed=9)
    cv.px(3, 5, VOIDC); cv.px(5, 5, VOIDC)
    return cv.img


def djet_shard():
    cv = Canvas(8, 8)
    m = poly_mask([(4, 0.5), (7, 4), (4, 7.5), (1, 4)])
    cv.shade(m, CYAN)
    cv.px(4, 4, "#ffffff"); cv.px(3, 3, "#ffffff")
    return cv.img


def neheh_flame():
    cv = Canvas(8, 8)
    flame(cv, 4, 7, 6.5, 4.6, LIME, 0, seed=3)
    return cv.img


def kheperu_spiral():
    """The spiral shot of his first trial: a white-cored orb, half cyan, half lime."""
    cv = Canvas(8, 8)
    for (x, y) in ell_mask(4, 4, 3.2, 3.2):
        cv.px(x, y, CYAN[2] if x < 4 else LIME[2])
    for (x, y) in ell_mask(4, 4, 1.6, 1.6):
        cv.px(x, y, "#ffffff")
    return cv.img


def tile(kind, seed=0):
    rnd = random.Random(seed)
    img = Image.new("RGBA", (8, 8))
    for y in range(8):
        for x in range(8):
            if kind == "Duat Starstone":
                c = rnd.choice(("#12202a", "#152632", "#182a38"))
                if rnd.random() < .04:
                    c = "#24404e"
            elif kind == "The Nu (void)":
                c = rnd.choice(("#02040a", "#03060e", "#040812"))
                if rnd.random() < .05:
                    c = rnd.choice(("#a6f6ff", "#e4ff9c", "#ffffff"))
            elif kind == "Gate Dais":
                c = rnd.choice(("#3a4458", "#424c62"))
                if x in (0, 7) or y in (0, 7):
                    c = "#2a3242"
                if x == y or x == 7 - y:
                    c = "#6fb02a" if (x + y) % 2 else "#27c6e4"
            else:  # Ember Ash
                c = rnd.choice(("#1a1a14", "#20201a", "#262418"))
                if rnd.random() < .06:
                    c = "#97de26"
            img.putpixel((x, y), C(c) + (255,))
    return img


def rift3(frame=0):
    """The Rift: Part III, sealed. 32x32: a tall tear held shut by silver bands; through it, one eye."""
    cv = Canvas()
    tear = poly_mask([(16, 1), (20, 9), (21, 18), (19, 27), (16, 31), (13, 27), (11, 18), (12, 9)])
    for (x, y) in tear:
        cv.px(x, y, "#05030a" if abs(x - 16) < 3 else "#0c0820")
    for (x, y) in tear:
        if any((x + dx, y + dy) not in tear for dx, dy in ((1, 0), (-1, 0))):
            cv.px(x, y, CYAN[2] if x < 16 else LIME[2])
    # the eye beyond: white, huge, slit
    open_ = (0.6, 1.0, 1.4, 1.0)[frame % 4]
    for (x, y) in ell_mask(16, 16, 2.6, open_ + .4):
        cv.px(x, y, "#f2f6ff")
    cv.px(16, 16, "#05030a")
    for y in (7, 13, 20, 25):  # the bands that hold it shut
        for x in range(10, 23):
            if (x, y) in tear or abs(x - 16) < 6:
                cv.px(x, y, SILVER[2] if x % 2 else SILVER[1])
    for (x, y) in ((8, 4), (24, 6), (6, 22), (26, 24), (9, 29), (23, 30)):
        sparkle(cv, x, y, CYAN[2] if x < 16 else LIME[2])
    return cv.img


def copy_of(frame=0, tint=(70, 200, 240)):
    """One of the hundred-odd copies that walk out of him in the show of force: his second form
    as a see-through ghost in one of his colours."""
    img = spectral(kheperu(frame), tint)
    px = img.load()
    for y in range(img.size[1]):
        for x in range(img.size[0]):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (r, g, b, 165)
    return img


def cracking(frame=0):
    """The second form giving way: white cracks through him, the flames going out."""
    img = kheperu(1, cast=True)
    px = img.load()
    for y in range(32):
        for x in range(32):
            r, g, b, a = px[x, y]
            if a and (max(r, g, b) - min(r, g, b)) > 90:  # the flames: drained towards grey
                k = .35 + .2 * frame
                v = int((r + g + b) / 3)
                px[x, y] = (int(r + (v - r) * k), int(g + (v - g) * k), int(b + (v - b) * k), int(a * (1 - .25 * frame)))
    cracks = [[(16, 6), (15, 10), (17, 14), (14, 19), (16, 24), (13, 29)], [(17, 14), (21, 18), (22, 24)],
              [(15, 10), (11, 13)], [(14, 19), (10, 22)], [(16, 24), (19, 28)]][:3 + frame * 2]
    for path in cracks:
        for (a0, b0), (a1, b1) in zip(path, path[1:]):
            n = int(max(abs(a1 - a0), abs(b1 - b0))) + 1
            for t in range(n + 1):
                x, y = round(a0 + (a1 - a0) * t / n), round(b0 + (b1 - b0) * t / n)
                if 0 <= x < 32 and 0 <= y < 32 and px[x, y][3]:
                    px[x, y] = (255, 255, 255, 255)
    px[16, 6] = px[17, 6] = (255, 255, 255, 255)  # the third eye, opening
    return img


def final_form(frame=0):
    """A glimpse of his last form, for the teaser: no robe, no hood, no flames in his hands. A
    towering shape cut out of the void, edged in white light, arms raised, a crown of rays in his
    two colours, three eyes open."""
    cv = Canvas()
    head = ell_mask(16, 8.5, 4.2, 4.6)
    torso = poly_mask([(9, 9.5), (23, 9.5), (23, 15), (21, 22), (18.5, 28), (16, 31), (13.5, 28), (11, 22), (9, 15)])
    arm_l = poly_mask([(12, 9.5), (9.5, 15), (3.5, 6.5), (2, 1.5), (7, 2.5), (11, 6)])
    arm_r = poly_mask([(20, 9.5), (22.5, 15), (28.5, 6.5), (30, 1.5), (25, 2.5), (21, 6)])
    body = head | torso | arm_l | arm_r
    # the crown: seven rays fanning up from his head, cyan on one side, lime on the other, white at the tips
    for k, ang in enumerate((-150, -128, -109, -90, -71, -52, -30)):
        a = math.radians(ang)
        ramp = CYAN if k < 3 else (LIME if k > 3 else SILVER)
        ln = (4, 5, 6, 7, 6, 5, 4)[k] + (frame % 2)
        for t in range(ln):
            x, y = 16 + math.cos(a) * (5.2 + t), 8.5 + math.sin(a) * (5.6 + t)
            if (int(x), int(y)) not in body:
                cv.px(x, y, "#ffffff" if t >= ln - 1 else (ramp[3] if t > ln - 3 else ramp[2]))
    for (x, y) in body:
        cv.px(x, y, VOIDC if (x + 2 * y) % 7 else "#0d0b22")
    rnd = random.Random(5 + frame)
    for (x, y) in rnd.sample(sorted(torso), 12):
        cv.px(x, y, rnd.choice(("#a6f6ff", "#e4ff9c", "#ffffff", "#3a3470", "#3a3470")))
    for (x, y) in body:
        if any((x + dx, y + dy) not in body for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            cv.px(x, y, "#ffffff" if y < 14 else ("#a6f6ff" if x < 16 else "#e4ff9c"))
    # light gathering in the raised hands
    sparkle(cv, 4, 2, CYAN[3], big=frame % 2 == 0)
    sparkle(cv, 28, 2, LIME[3], big=frame % 2 == 1)
    # the vortex he trails into
    for i in range(40):
        t = i / 40
        a = t * 9 + frame * 1.3
        cv.px(16 + math.cos(a) * (1 + t * 5.5), 29 + math.sin(a) * (.6 + t * 1.6), CYAN[2] if i % 2 else LIME[2], 210)
    # three eyes, open: cyan, white (the brow's), lime
    for x in (13, 14):
        cv.px(x, 9, CYAN[3]); cv.px(x, 10, CYAN[1])
    for x in (18, 19):
        cv.px(x, 9, LIME[3]); cv.px(x, 10, LIME[1])
    cv.px(16, 6, "#ffffff"); cv.px(16, 7, "#ffffff"); cv.px(15, 6, "#dff8ff" if frame % 2 else "#ffffff", 200); cv.px(17, 6, "#dff8ff", 200)
    return cv.img


def underside(kind, seed=0):
    """The rock that hangs under the Duat's platforms (islands.rs draws it, as under the Nexus):
    dark slate veined with his two lights, under a band of dressed pale stone."""
    rnd = random.Random(seed)
    img = Image.new("RGBA", (8, 8))
    for y in range(8):
        for x in range(8):
            if kind == "Duat Underside Rock":
                c = rnd.choice(("#0e1a22", "#122028", "#16262e"))
                if (x * 2 + y) % 9 == 0:
                    c = "#1c3038"
                if (x + y * 5 + seed) % 23 == 0:
                    c = "#27c6e4" if x < 4 else "#97de26"
            else:  # Duat Underside Rim: dressed stone in courses
                c = "#5a6478" if y in (0, 4) else rnd.choice(("#7c889e", "#84909e", "#76829a"))
                if (x + (y // 4) * 4) % 8 == 0:
                    c = "#4a5468"
            img.putpixel((x, y), C(c) + (255,))
    return img




# -------------------------------------------------------------------------------------------------
# the floors, 8x8, a few variants each (tools/build_duat.py makes them RandomTextures)

def _cell(fn, seed):
    rnd = random.Random(seed)
    img = Image.new("RGBA", (8, 8))
    for y in range(8):
        for x in range(8):
            img.putpixel((x, y), C(fn(x, y, rnd)) + (255,))
    return img


def _starstone(x, y, rnd):
    c = rnd.choice(("#14232c", "#16262f", "#182a33", "#152530"))
    if rnd.random() < .03:
        c = "#1e3440"
    return c


def _dais(x, y, rnd):
    # one square slab of pale blue-grey stone a tile, its joint along two sides, lit on the others
    c = rnd.choice(("#3c485a", "#3e4a5c", "#3a4657", "#404c5e"))
    if x == 0 or y == 0:
        c = "#2c3644"
    elif x == 1 or y == 1:
        c = "#46526a"
    elif rnd.random() < .03:
        c = "#4a566c"
    return c


def _rim(x, y, rnd):
    c = rnd.choice(("#6c788e", "#74809a", "#68748a"))
    if y == 0:
        c = "#8c98ae"
    elif y == 7 or x in (0, 4) and y > 3:
        c = "#4c566a"
    return c


def _bridge(x, y, rnd):
    c = rnd.choice(("#4a5466", "#4e586a", "#465062"))
    if x == 0 or y in (0, 4) and x % 4 != 2:
        c = "#343c4c"
    elif rnd.random() < .05:
        c = "#5a6478"
    return c


def _marble(x, y, rnd):
    c = rnd.choice(("#d6d6e0", "#dcdce6", "#cfd0da"))
    if (x + y * 2) % 11 == 0:
        c = "#e8b848"               # gold veins
    if rnd.random() < .04:
        c = "#101418"               # cracks the void shows through
    return c


def _ash(x, y, rnd):
    c = rnd.choice(("#1a1a14", "#20201a", "#262418", "#1c1c16"))
    if rnd.random() < .05:
        c = rnd.choice(("#97de26", "#4f8e10"))
    return c


def _nebula(x, y, rnd):
    # dark teal stone washed with the nebula's light: soft patches, a rare glint
    c = rnd.choice(("#10303a", "#12343e", "#0e2c36", "#143844"))
    if math.sin(x * 0.9 + y * 0.5) > 0.7:
        c = "#18404c"
    if rnd.random() < .012:
        c = "#5fd6ea"
    return c


def _brass(x, y, rnd):
    c = rnd.choice(("#6a5020", "#705624", "#664c1e"))
    if x in (0, 7) or y in (0, 7):
        c = "#4a3812"
    if (x, y) in ((1, 1), (6, 1), (1, 6), (6, 6)):
        c = "#c8a040"
    return c


def _weighing(x, y, rnd):
    # pale stone slabs; now and then a slab inlaid with the two flames' colours, crossing
    c = rnd.choice(("#56606f", "#5a6476", "#525c6b"))
    if x == 0 or y == 0:
        c = "#444d5b"
    return c


def _weighing_inlay(x, y, rnd):
    c = _weighing(x, y, rnd)
    if 1 <= x <= 6 and x == y:
        c = "#1f8aa0"
    elif 1 <= x <= 6 and x == 7 - y:
        c = "#5f9a1c"
    return c


def _black(x, y, rnd):
    return rnd.choice(("#040406", "#050507", "#060609", "#050508"))


FLOORS = {
    "Duat Starstone": (_starstone, 4),
    "Duat Dais": (_dais, 3),
    "Duat Rim": (_rim, 3),
    "Duat Bridge": (_bridge, 3),
    "Duat Path": (_bridge, 3),
    "Duat Marble": (_marble, 3),
    "Duat Ember Ash": (_ash, 3),
    "Duat Nebula Stone": (_nebula, 3),
    "Duat Orrery Brass": (_brass, 3),
    "Duat Weighing Floor": (_weighing, 3),
    "Duat Black Floor": (_black, 3),
}


def floor_tiles(name):
    fn, n = FLOORS[name]
    tiles = [_cell(fn, i * 7 + 3) for i in range(n)]
    if name == "Duat Weighing Floor":
        tiles.append(_cell(_weighing_inlay, 5))    # one slab in four or so
    return tiles


def rim_face(seed):
    """Where a platform's edge drops: dressed pale stone in courses (a ground's `<Face>`)."""
    return underside("Duat Underside Rim", seed)


# -------------------------------------------------------------------------------------------------
# the run's other pieces: keepers, Oryx's echo, wardstones, the flame spirits, seals, shots

ROOT = os.path.dirname(os.path.dirname(HERE))
GOLD = R("#6a4410", "#b07e1c", "#e8b848", "#fff0b0")
TURQ = R("#0c5a5a", "#16a0a0", "#4ae0d0", "#c0fff6")


def seal(frame=0):
    """A bridge he hasn't opened: a shimmer of both his lights across the way (8x8)."""
    cv = Canvas(8, 8)
    for y in range(8):
        for x in range(8):
            v = math.sin(x * 1.3 + y * 0.7 + frame * 1.6) + math.sin(y * 1.1 - frame)
            if v > 0.6:
                cv.px(x, y, CYAN[2] if (x + y + frame) % 2 else LIME[2], 170)
            elif v > -0.2:
                cv.px(x, y, "#a6f6ff", 70)
    return cv.img


def flame_spirit(ramp, frame=0, seed=0):
    """One of his two flames let loose (the Two Flames), 32x32: a tall flame with two dark eyes."""
    cv = Canvas()
    flame(cv, 16, 29, 22, 11, ramp, frame, seed=seed)
    cv.px(14, 17, VOIDC)
    cv.px(18, 17, VOIDC)
    return cv.img


def wardstone(lit=False):
    """One of Oryx's wardstones (32x32 cell, the stone itself 11 wide): white marble banded in
    gold, a turquoise rune; lit, the rune burns."""
    cv = Canvas()
    marble = R("#6a6a78", "#a8a8b8", "#dcdce6", "#ffffff")
    body = poly_mask([(16, 8), (21, 12), (21, 29), (11, 29), (11, 12)])
    cv.shade(body, marble, grad=lambda x, y: 2 if x < 16 else 1)
    for x in range(11, 22):
        cv.px(x, 14, GOLD[2])
        cv.px(x, 27, GOLD[1])
    rune = [(16, 17), (16, 18), (16, 19), (16, 20), (16, 21), (15, 18), (17, 18), (14, 20), (18, 20), (16, 23)]
    for (x, y) in rune:
        cv.px(x, y, TURQ[3] if lit else TURQ[1])
    if lit:
        for (x, y) in rune:
            for dx in (1, -1):
                if (x + dx, y) not in rune:
                    cv.px(x + dx, y, TURQ[2], 120)
    for (x, y) in ((9, 30), (14, 31), (19, 31), (23, 30)):
        cv.px(x, y, "#a6b0ff")
    return cv.img


def oryx_echo(frame=0):
    """An echo of Oryx, the Ascended God: his own sprite (Oryx 5's, from his Elysium) at twice
    the size, see-through and all gold."""
    path = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "custom", "images", "ElysiumOryx16x16.png")
    sheet = Image.open(path).convert("RGBA")
    cell = sheet.crop((frame * 16, 0, frame * 16 + 16, 16)).resize((32, 32), Image.NEAREST)
    out = Image.new("RGBA", (32, 32))
    for y in range(32):
        for x in range(32):
            r, g, b, a = cell.getpixel((x, y))
            if a:
                lum = (r * 0.3 + g * 0.55 + b * 0.15) / 255
                k = 0.55 + lum * 0.9
                out.putpixel((x, y), (min(255, int(255 * k)), min(255, int(214 * k)), min(255, int(110 * k)), 200))
    return out


def apepheth(frame=0):
    """Apepheth, the Coil Unending (32x32): a comet serpent in a coil, cyan scales darkening to
    the void at the tail, its head raised, one lime eye."""
    cv = Canvas()
    scale = R("#05303a", "#0d6a80", "#27b6d4", "#a6f6ff")
    dark = R("#020406", "#06141a", "#0a2a34", "#127a90")
    for i in range(34, -1, -1):
        t = i / 34
        a = t * 9.5 + frame * 0.25
        rr = 2.5 + t * 8.5
        x, y = 16 + math.cos(a) * rr, 20 + math.sin(a) * rr * 0.62
        size = 1.3 + t * 2.3
        cv.shade(ell_mask(x, y, size, size * 0.85), scale if t > 0.25 else dark)
    for k in range(6):
        cv.shade(ell_mask(25 - k * 0.6, 17 - k * 1.6, 2.6, 2.2), scale)
    head = poly_mask([(20, 4), (27, 3), (29, 6), (27, 9), (21, 9), (19, 7)])
    cv.shade(head, scale, grad=lambda x, y: 2 if y < 6 else 1)
    cv.px(25, 5, LIME[3])
    cv.px(26, 5, LIME[2])
    cv.px(29, 7 + frame % 2, "#ff6a6a")
    for k in range(5):
        cv.px(14 - k * 1.5, 21 + k * 0.4, "#a6f6ff", 200 - k * 35)
    return cv.img


def hour_keeper(frame=0):
    """The Hour Keeper (32x32): a broken orrery of brass rings round a dial, its hand turning,
    planets on the rings."""
    cv = Canvas()
    brass = R("#4a3812", "#8a6820", "#d0a840", "#fff0b0")
    for rx, ry, tilt in ((13, 5, 0.3), (11, 9, -0.5), (8, 11, 1.2)):
        for i in range(90):
            a = i / 90 * 6.283
            x = math.cos(a) * rx
            y = math.sin(a) * ry
            xr = x * math.cos(tilt) - y * math.sin(tilt)
            yr = x * math.sin(tilt) + y * math.cos(tilt)
            if (i // 6) % 5 != 4:
                cv.px(16 + xr, 16 + yr, brass[2] if math.sin(a) < 0 else brass[1])
    cv.shade(ell_mask(16, 16, 4.6, 4.6), R("#1a2a30", "#2e4a52", "#5a8a90", "#c0f0f0"))
    for k in range(12):
        a = k / 12 * 6.283
        cv.px(16 + math.cos(a) * 3.6, 16 + math.sin(a) * 3.6, brass[3])
    a = frame * 1.571 - 1.571
    for t in range(4):
        cv.px(16 + math.cos(a) * t, 16 + math.sin(a) * t, LIME[3] if t > 1 else "#ffffff")
    for k, (ramp, ang) in enumerate(((CYAN, 0.6 + frame * 0.4), (LIME, 2.6 - frame * 0.3), (GOLD, 4.4 + frame * 0.2))):
        orb(cv, 16 + math.cos(ang) * (12 - k * 2), 16 + math.sin(ang) * (5 + k * 3), 1.6, ramp)
    return cv.img


def starwright(frame=0, strike=False):
    """The Starwright (32x32): a hulking smith of black ash in a leather apron, lime embers for
    eyes, a great hammer raised (or brought down, striking)."""
    cv = Canvas()
    ash = R("#101010", "#1e1e1a", "#34342c", "#4c4c40")
    leather = R("#2a1a0c", "#4a2e16", "#6a4422", "#8a5a30")
    steel = R("#4a5060", "#7c8496", "#b8c0d0", "#f0f4ff")
    cv.shade(poly_mask([(11, 12), (21, 12), (24, 18), (23, 29), (9, 29), (8, 18)]), ash)
    cv.shade(poly_mask([(12, 17), (20, 17), (21, 29), (11, 29)]), leather)
    cv.shade(ell_mask(16, 9, 4.2, 4.2), ash)
    cv.px(14, 9, LIME[3])
    cv.px(18, 9, LIME[3])
    cv.px(14, 10, LIME[1])
    cv.px(18, 10, LIME[1])
    for (x, y) in ((13, 22), (18, 25), (15, 27), (10, 20), (22, 21)):
        cv.px(x, y, LIME[2] if (x + frame) % 2 else "#e4ff9c")
    if strike:
        cv.shade(poly_mask([(22, 16), (24, 15), (27, 26), (25, 27)]), leather)
        cv.shade(poly_mask([(21, 25), (31, 25), (31, 30), (21, 30)]), steel)
        for x in range(20, 32):
            cv.px(x, 31, LIME[2], 200)
    else:
        cv.shade(poly_mask([(21, 14), (23, 13), (27, 4), (25, 3)]), leather)
        cv.shade(poly_mask([(21, 1), (31, 1), (31, 6), (21, 6)]), steel)
        cv.px(26, 0, LIME[3])
    cv.shade(poly_mask([(8, 14), (10, 13), (8, 22), (6, 21)]), ash)
    return cv.img


def shot(kind):
    cv = Canvas(8, 8)
    if kind == "Wardlight":
        orb(cv, 4, 4, 2.6, TURQ, glow=GOLD[2])
    elif kind == "Star Ember":
        for (x, y) in ((4, 1), (4, 2), (4, 5), (4, 6), (1, 4), (2, 4), (5, 4), (6, 4)):
            cv.px(x, y, LIME[2])
        for (x, y) in ((3, 3), (5, 5), (3, 5), (5, 3)):
            cv.px(x, y, "#e4ff9c")
        cv.px(4, 4, "#ffffff")
    elif kind == "Hour Spark":
        cv.shade(poly_mask([(4, 0.5), (6, 4), (4, 7.5), (2, 4)]), R("#4a3812", "#8a6820", "#d0a840", "#fff0b0"))
        cv.px(4, 4, "#ffffff")
    elif kind == "Unbound Flame":
        for (x, y) in ell_mask(4, 4, 3.4, 3.4):
            cv.px(x, y, CYAN[3] if x < 3 else (LIME[3] if x > 4 else "#ffffff"))
        cv.px(4, 4, "#ffffff")
    return cv.img


# -------------------------------------------------------------------------------------------------
# the keepers' trials (keepers1): the Mirror of the Ka and the reflections, the Weigher's feather,
# heart and stars, the Warden's beams, the Starwright's forged ash

MIRROR = R("#3a4656", "#7a8aa0", "#c4d2e2", "#f6fbff")
FAIENCE = R("#0a3a3a", "#127070", "#2aa8a0", "#8ae8dc")


def mirror_ka(frame=0, flash=False):
    """The Mirror of the Ka (32x32): a great Egyptian hand mirror standing in the dark, a polished
    disc on a papyrus handle, gold-rimmed. A bright line splits the disc: its left half throws back
    cyan, its right lime, and a faint figure stands in each, facing the other. A gleam crosses it."""
    cv = Canvas()
    bob = (0, -1, 0, 1)[frame % 4]
    # the handle: a papyrus stalk of blue-green faience, gold bands, flaring under the disc
    cv.shade(poly_mask([(14.5, 20 + bob), (17.5, 20 + bob), (17, 28 + bob), (15, 28 + bob)]), FAIENCE,
             grad=lambda x, y: 2 if x < 16 else 1)
    cv.shade(poly_mask([(11.5, 18 + bob), (20.5, 18 + bob), (17.5, 21.5 + bob), (14.5, 21.5 + bob)]), FAIENCE)
    for x in range(15, 18):
        cv.px(x, 23 + bob, GOLD[2])
        cv.px(x, 26 + bob, GOLD[1])
    cv.shade(poly_mask([(13, 28 + bob), (19, 28 + bob), (20, 30 + bob), (12, 30 + bob)]), GOLD)
    # the disc: gold rim, polished face
    cx, cy, r = 16, 10 + bob, 8.6
    cv.shade(ell_mask(cx, cy, r, r * 0.94), GOLD, grad=lambda x, y: 2 if (x - cx) + (y - cy) < 0 else 1)
    face = ell_mask(cx, cy, r - 1.4, r * 0.94 - 1.4)
    for (x, y) in face:
        left = x + 0.5 < cx
        base = CYAN if left else LIME
        # silver washed with the half's flame, lighter towards the upper left
        lv = 2 if (x - cx) + (y - cy) < -2 else 1
        mix = MIRROR[lv]
        tint = base[2]
        cv.px(x, y, tuple(int(mix[i] * 0.62 + tint[i] * 0.38) for i in range(3)))
    # the gleam, crossing the face frame by frame
    g = -6 + (frame % 4) * 4
    for (x, y) in face:
        if abs((x - cx) - (y - cy) * 0.6 - g) < 0.9:
            cv.px(x, y, "#ffffff", 150)
    # a figure in each half, facing the other: the ka and its body
    for side in (-1, 1):
        fx = cx + side * 3.2
        col = CYAN[0] if side < 0 else LIME[0]
        for (x, y) in ell_mask(fx, cy - 2.6, 1.1, 1.1) | poly_mask([(fx - 1.6, cy - 1.2), (fx + 1.6, cy - 1.2), (fx + 1.2, cy + 4), (fx - 1.2, cy + 4)]):
            if (x, y) in face:
                cv.px(x, y, col, 150)
    # the line between them
    for y in range(int(cy - r * 0.94 + 2), int(cy + r * 0.94 - 1)):
        cv.px(cx, y, "#ffffff" if flash or (y + frame) % 3 else MIRROR[3])
        if flash:
            cv.px(cx - 1, y, "#ffffff", 120)
            cv.px(cx + 1, y, "#ffffff", 120)
    # an eye of gold on the rim's crown
    cv.px(cx, cy - r * 0.94 + 0.3, "#ffffff")
    cv.px(cx - 1, cy - r * 0.94 + 0.6, GOLD[3])
    cv.px(cx + 1, cy - r * 0.94 + 0.6, GOLD[3])
    for (x, y) in ((9, 31), (13, 31), (19, 31), (23, 30)):
        cv.px(x, y, "#a6b0ff")
    return cv.img


def reflection(frame=0):
    """A reflection of the Ka: what old clients see of a player's reflection (new ones draw the
    player's own look): a silvered copy of his form, see-through."""
    return spectral(kheperu(frame), (200, 214, 232))


def feather_of_maat():
    """The feather of Ma'at (32x32 cell): the tall ostrich plume the heart is weighed against,
    white, its tip curling over, a gold quill, a faint glow round it."""
    cv = Canvas()
    WHITE = R("#8a94a8", "#c8d0de", "#eef2f8", "#ffffff")
    # the plume: wide in the middle, its top curled over to the right
    vane = poly_mask([(15.2, 25), (12, 20), (11, 14), (12, 9), (14.5, 5.5), (18, 4.5), (20.2, 6), (19, 7.2),
                      (17.4, 7), (17.6, 12), (18.4, 18), (17, 25)])
    for (gx, gy) in {(x + dx, y + dy) for (x, y) in vane for dx in (-1, 0, 1) for dy in (-1, 0, 1)} - vane:
        cv.px(gx, gy, GOLD[3], 60)
    cv.shade(vane, WHITE, grad=lambda x, y: 2 if x < 15 else 1)
    # its barbs: faint diagonal lines down each side
    for k in range(7):
        y = 9 + k * 2.2
        cv.px(13 + (k % 2) * 0.5, y, WHITE[1])
        cv.px(17, y + 0.6, WHITE[1])
    # the quill, gold, down the middle and below
    for y in range(7, 29):
        x = 15.6 + (0.6 if y < 12 else 0) - (0.4 if y > 24 else 0)
        cv.px(x, y, GOLD[2] if y < 25 else GOLD[1])
    cv.px(15, 29, GOLD[0])
    sparkle(cv, 20, 5, GOLD[3])
    return cv.img


def heart_of_weighed():
    """A heart to be weighed (32x32 cell): the ib, the heart as the Egyptians drew it, a squat
    vessel of carnelian with two small handles, a gold collar, a glint of lime light in it."""
    cv = Canvas()
    CARNELIAN = R("#4a0c0c", "#8a1e18", "#c4402a", "#f08a5a")
    body = ell_mask(16, 19, 6.2, 6.6) | poly_mask([(12.5, 13), (19.5, 13), (18.5, 16), (13.5, 16)])
    for (gx, gy) in {(x + dx, y + dy) for (x, y) in body for dx in (-1, 0, 1) for dy in (-1, 0, 1)} - body:
        cv.px(gx, gy, LIME[2], 50)
    cv.shade(body, CARNELIAN, grad=lambda x, y: 2 if (x - 16) + (y - 18) < -1 else 1)
    # the handles, one each side of the neck
    for side in (-1, 1):
        cv.shade(ell_mask(16 + side * 6.6, 15.2, 1.4, 1.8), CARNELIAN)
        cv.img.putpixel((int(16 + side * 6.6), 15), (0, 0, 0, 0))
    # the neck and its gold collar
    cv.shade(poly_mask([(13.5, 10), (18.5, 10), (18, 13.4), (14, 13.4)]), CARNELIAN)
    for x in range(13, 20):
        cv.px(x, 13, GOLD[2])
        cv.px(x, 14, GOLD[1])
    for x in range(14, 19):
        cv.px(x, 9.5, GOLD[3])
    # a lime glint inside, the life in it
    cv.px(17, 20, LIME[3])
    cv.px(18, 21, LIME[2])
    cv.px(13, 17, "#ffd0b0")
    return cv.img


def star_of_weighing(frame=0):
    """A star of the weighing (32x32 cell): one of four on the Hall's rim, a gold star that turns
    and burns, firing at the carrier."""
    cv = Canvas()
    a0 = frame * math.pi / 8
    for k in range(8):
        a = a0 + k * math.pi / 4
        length = 9 if k % 2 == 0 else 5
        for t in range(1, length):
            x, y = 16 + math.cos(a) * t, 17 + math.sin(a) * t
            cv.px(x, y, GOLD[3] if t < 3 else GOLD[2] if t < length - 2 else GOLD[1], 255 if t < length - 1 else 150)
    orb(cv, 16, 17, 3, GOLD, glow=GOLD[3])
    cv.px(16, 17, "#ffffff")
    return cv.img


def ray(ramp):
    """A beam's segment (8x8): long and narrow, bright at the core; fired close, they make a beam."""
    cv = Canvas(8, 8)
    for x in range(8):
        cv.px(x, 3, ramp[2])
        cv.px(x, 4, ramp[3] if 1 <= x <= 6 else ramp[2])
        cv.px(x, 2, ramp[1], 140)
        cv.px(x, 5, ramp[1], 140)
    return cv.img


def mirror_shard():
    """A shard of the Mirror (8x8): a sliver of silver, half cyan half lime."""
    cv = Canvas(8, 8)
    shard = poly_mask([(1, 4), (4, 1.5), (7.5, 4), (4, 6.5)])
    for (x, y) in shard:
        cv.px(x, y, CYAN[3] if x < 4 else LIME[3])
    for x in range(2, 7):
        cv.px(x, 4, "#ffffff")
    return cv.img


def _forged(x, y, rnd):
    # ash the Starwright has forged: black, cracked through with his cyan, still burning
    c = rnd.choice(("#14161a", "#181a1e", "#121418", "#16181c"))
    if (x == y or x + y == 9) and rnd.random() < .8:
        c = rnd.choice(("#0d7590", "#1f8aa0"))
    if rnd.random() < .03:
        c = "#a6f6ff"
    return c


FLOORS["Duat Forged Ash"] = (_forged, 3)


# -------------------------------------------------------------------------------------------------
# the map built as the run goes (DuatMap.cs): his dark tones in the show of force, each keeper's
# arena inlaid with its trial's shape, and an arena spent (grey) or failed (red)

def _slab(tones, joint, glints=(), chance=0.0):
    """A floor of square slabs a tile, as the dais's: `tones` the stone, `joint` along two sides,
    now and then a glint."""
    def fn(x, y, rnd):
        c = rnd.choice(tones)
        if x == 0 or y == 0:
            c = joint
        elif glints and rnd.random() < chance:
            c = rnd.choice(glints)
        return c
    return fn


_shade_violet = _slab(("#160c26", "#1a1030", "#1d1236", "#140a22"), "#0e0818", ("#6a3aa8", "#9a6ae0"), .05)
_shade_teal = _slab(("#06222a", "#08262c", "#0a2a32", "#05202a"), "#03161c", ("#27c6e4", "#a6f6ff"), .05)
_shade_moss = _slab(("#121c08", "#141e0a", "#16220c", "#101a06"), "#0a1204", ("#97de26", "#e4ff9c"), .05)
_shade_void = _slab(("#050508", "#060609", "#07070b", "#040407"), "#020203", ("#e8f0ff", "#a6b0ff"), .04)
_spent = _slab(("#46484e", "#4a4c52", "#4e5056", "#484a50"), "#3a3c42", ("#5e6066",), .04)
_failed = _slab(("#3a1014", "#36100f", "#3e1216", "#3a1214"), "#2a0a0c", ("#7a1c22",), .03)


def _bevel(face, light, dark, base):
    """An inlaid slab: `face` filling it, lit along its top and left, shadowed along its bottom and
    right, set into `base`'s joints."""
    def fn(x, y, rnd):
        if x == 0 or y == 0:
            return base(x, y, rnd)
        if x == 1 or y == 1:
            return light
        if x == 7 or y == 7:
            return dark
        return rnd.choice(face)
    return fn


def _chain_inlay(x, y, rnd):
    # dark iron let into the marble: a chain's link, end to end with the next
    c = _marble(x, y, rnd)
    e = ((x - 3.5) / 3.2) ** 2 + ((y - 3.5) / 2.2) ** 2
    if 0.45 <= e <= 1.25:
        c = "#4a5060" if y < 3.5 else "#2a2e38"
    if y in (3, 4) and x in (0, 7):
        c = "#3a3e48"
    return c


_scale_inlay = _bevel(("#a07c2c", "#a88230", "#9c782a"), "#d8aa48", "#5a4214", _weighing)
_hour_inlay = _bevel(("#9a7628", "#a07c2c", "#94722a"), "#c89a40", "#4a3812", _brass)


def _mirror_inlay(x, y, rnd):
    # silvered glass let into the nebula's stone, a gleam across it
    if x == 0 or y == 0:
        return _nebula(x, y, rnd)
    c = rnd.choice(("#bcd2e2", "#c4d2e2", "#b4c8da"))
    if x + y in (6, 7):
        c = "#f6fbff"
    if x == 7 or y == 7:
        c = "#7a8aa0"
    return c


def _forge_seam(x, y, rnd):
    # a seam in the Starwright's ash still glowing from his anvil: square by square it makes
    # unbroken lines, whichever way they run
    r = rnd.random()
    return "#a6f6ff" if r < .04 else "#27c6e4" if r < .2 else "#1f8aa0" if r < .55 else rnd.choice(("#0e2e36", "#12404c"))


_spent_inlay = _bevel(("#76787e", "#72747a", "#7a7c82"), "#9a9ca2", "#56585e", _spent)
_failed_inlay = _bevel(("#6a181c", "#66161a", "#6e1a1e"), "#963038", "#3a0a0c", _failed)

FLOORS.update({
    "Duat Shade Violet": (_shade_violet, 3),
    "Duat Shade Teal": (_shade_teal, 3),
    "Duat Shade Moss": (_shade_moss, 3),
    "Duat Shade Void": (_shade_void, 3),
    "Duat Chain Inlay": (_chain_inlay, 2),
    "Duat Scale Inlay": (_scale_inlay, 2),
    "Duat Mirror Inlay": (_mirror_inlay, 2),
    "Duat Hour Inlay": (_hour_inlay, 2),
    "Duat Forge Seam": (_forge_seam, 3),
    "Duat Spent Stone": (_spent, 3),
    "Duat Spent Inlay": (_spent_inlay, 2),
    "Duat Failed Stone": (_failed, 3),
    "Duat Failed Inlay": (_failed_inlay, 2),
})
