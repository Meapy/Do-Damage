"""Ouroveth, the Sky-Eater: seven to the bar, so that it never quite comes round when it should: drums as
wide as the floor, a throat singing one long note, a pipe crying over it, horns that slide. In the
middle he has swallowed you: nothing but his heart, his breath, and that note from the inside. G, its
second flattened, 268 eighths to the minute."""
from synth import *  # noqa: F401,F403

# a bar is seven eighths: two, two and three
ROOTS = [31, 31, 32, 31, 31, 29, 32, 31]
STACK = {31: (43, 50, 55), 32: (44, 51, 56), 29: (41, 48, 53), 34: (46, 53, 58), 27: (39, 46, 51)}
FULL = [31, 32, 29, 31, 27, 34, 32, 31]
# bar, eighth, length in eighths, note, where it slides from
CRY = [(0, 0, 4, 67, 62), (0, 4, 3, 68, None), (1, 0, 5, 67, None), (1, 5, 1, 65, None), (1, 6, 1, 63, None), (2, 0, 7, 62, 63), (3, 0, 4, 65, 62), (3, 4, 3, 63, None),
       (4, 0, 4, 70, 67), (4, 4, 3, 72, None), (5, 0, 2, 74, 72), (5, 2, 2, 72, None), (5, 4, 3, 70, None), (6, 0, 4, 68, 70), (6, 4, 2, 65, None), (6, 6, 1, 63, None), (7, 0, 6, 67, 63)]


def music():
    seed(801)
    s = Song(268, 48, beats=7, room=3.8, dark=3300)
    e = s.beat
    long = e * 7
    for bar in range(48):
        k = bar % 8
        # 0-7 he stirs, 8-19 he hunts, 20-29 inside him, 30-47 thrashing
        part = 0 if bar < 8 else 1 if bar < 20 else 2 if bar < 30 else 3
        root = FULL[(bar - 30) % 8] if part == 3 else ROOTS[k]
        if bar % 4 == 0:
            s.put(throat(31, long * 4.1, ((0, 380), (.2, 620), (.45, 900), (.6, 700), (.8, 1250), (1, 500))), bar, 0, .3 if part != 2 else .42, -.2 if bar % 8 else .25, .35)
        if part == 2:
            # his heart, twice over, and the flesh round it
            beat = 2 if bar >= 25 else 1
            for q in range(beat):
                for b, g, z in ((0, 1, 1.0), (1.3, .7, .85)):
                    s.put(low(taiko(z, .2), 210), bar, b + q * 3.5, g * 1.05, 0, .35)
            if bar % 2 == 0:
                s.put(wide(lambda: low(noise(long * 1.9), 420) * shape(len(T(long * 1.9)), long * .9, long * .9) * .8), bar, 0, .32, 0, .4)
            for m in (43, 44 if k % 4 > 1 else 50):
                s.put(tremolo(m, long * 1.05, 9, bright=600 + 120 * (bar - 20), attack=.4), bar, 0, .24, (m - 47) / 6, .5)
            if bar % 3 == 1:
                s.put(whoosh(e * 5, 120, 700), bar, 1, .28, .6 if bar % 2 else -.6, .6)
            if bar >= 26:
                for b in range(7):
                    s.put(taiko(.5), bar, b, .10 + .03 * (bar - 26), .1 * b - .3, .3)
            if bar == 29:
                s.put(swell(long, 8000, 150), bar, 0, .7, 0, .3)
            continue
        # the drums: the two, the two, the three
        for b, z, g in ((0, 1.0, 1.0), (2, .8, .7), (4, 1.0, .9), (6, .7, .5)):
            s.put(taiko(z), bar, b, g * .75, 0, .22)
        if part >= 1:
            for b, g in ((1, .35), (3, .4), (3.5, .28), (5, .45), (5.5, .3), (6.5, .3)):
                s.put(taiko(.4), bar, b, g * .75, .5 if int(b) % 2 else -.5, .22)
            for b in range(7):
                s.put(hat(.025, 5200), bar, b, .22 if b in (0, 2, 4) else .12, -.35, .1)
            for b, ln in ((0, 1.7), (2, 1.7), (4, 1.4), (5.5, 1.3)):
                s.put(low(guitar((root, root + 7), e * ln, False, 5), 900), bar, b, .62, 0, .06)
        if part == 0:
            s.put(bowed(root + 12, long * 1.05, 5, 700, attack=.3), bar, 0, .4, 0, .3)
        # men's voices on the one, and horns that bend up into it
        if part >= 1 and bar % 2 == 0:
            for m in STACK[root][:2]:
                s.put(voices(m, e * 1.8, "oh", 8, .03, .25, .3), bar, 0, .5, (m - 46) / 12, .4)
                s.put(voices(m, e * 1.5, "ah", 8, .03, .25, .3), bar, 4, .4, -(m - 46) / 12, .4)
        if part >= 1 and k in (3, 7):
            for m in STACK[root]:
                n = len(T(e * 3))
                s.put(sweep(saw(hz(m) * curve([(0, .84), (e * 1.1, 1), (e * 3, 1.0)], n), n), curve([(0, 300), (e * 1.4, 2600), (e * 3, 700)], n)) * shape(n, .05, .2) * .5, bar, 4, .36, .3, .4)
        if part == 3:
            for m in STACK[root]:
                s.put(brass(m, long * .98, 3, .7, .05, .1), bar, 0, .2, (m - 49) / 10, .3)
                s.put(voices(m + 12, long * 1.05, "ah", 6), bar, 0, .22, -(m - 49) / 9, .5)
            for b in range(14):
                s.put(bowed(STACK[root][b % 3] + 12 + (12 if b % 4 == 3 else 0), e * .47, 3, 3800, attack=.01, release=.05), bar, b / 2, .24, .5, .2)
            for b in (0, 2, 4):
                s.put(kick(), bar, b, .5, 0, .03)
            for b in (3, 6):
                s.put(snare(150, .13), bar, b, .42, .1, .35)
        if bar in (8, 30, 38, 46):
            s.put(crash(2.6), bar, 0, .5, .2, .4)
            s.put(growl(28, 2.2, bend=((0, .8), (.25, 1.2), (1, .7))), bar, 0, .3, -.2, .5)
        if bar in (7, 19, 37, 47):
            for i in range(10):
                s.put(taiko(.8 - .05 * i), bar, 2 + i / 2, .25 + .05 * i, (-1) ** i * .4, .3)
    for first, g, up in ((2 * 4, .5, 0), (30, .5, 0), (38, .55, 1)):
        for bar, b, ln, m, frm in CRY:
            s.put(reed(m + 12 * (up and 0), ln * e * 1.02, frm), first + bar, b, g, .1, .55)
            if first >= 30:
                s.put(brass(m - 12, ln * e, 4, .9, .03), first + bar, b, .36 if up else .24, -.25, .35)
            if up:
                s.put(bowed(m + 12, ln * e * 1.02, 6, 5000, attack=.05, slide=frm + 12 if frm else None), first + bar, b, .3, -.4, .4)
    for bar, b, ln, m, frm in CRY[:7]:   # the same cry, a long way off, from inside
        s.put(low(reed(m - 12, ln * e * 1.1, frm - 12 if frm else None), 900), 22 + bar, b, .34, .3, .9)
    return s.mix(.17)


def flesh(secs, pops=30, lo=90, hi=900):
    n = len(T(secs))
    out = low(noise(secs), hi) * fall(n, secs * .25) * .6
    for _ in range(pops):
        d = .015 + .05 * rng.random()
        m = len(T(d))
        i = int(rng.random() ** 2 * max(1, n - m))
        out[i:i + m] += sine(lo * (hi / lo) ** rng.random() * np.linspace(1.6, .7, m), m) * np.hanning(m) * rng.random()
    return out


def stone(secs=1.2, bits=26):
    """Masonry coming apart."""
    n = len(T(secs))
    out = low(noise(secs), 260) * fall(n, .16) * 1.6
    for _ in range(bits):
        d = .02 + .07 * rng.random()
        m = len(T(d))
        i = int(rng.random() ** 1.5 * max(1, n - m))
        out[i:i + m] += band(rng.standard_normal(m), 300, 900 + 3200 * rng.random()) * fall(m, d / 4) * (.4 + rng.random()) * np.exp(-i / n * 1.6)
    return out


def sounds():
    seed(802)
    beat = over((0, 1, low(taiko(1.0, .2), 190)), (.21, .7, low(taiko(.85, .2), 210)))
    roar = growl(29, 2.0, ((0, 350), (.25, 1100), (.6, 800), (1, 300)), bend=((0, .75), (.2, 1.25), (1, .6)))
    return {
        "hit": tail(over((0, 1, stone(.2, 5)), (0, .6, growl(40, .22, rough=.5))), .4, .1),
        "death": tail(over((0, 1, growl(31, 3.4, ((0, 400), (.15, 1400), (.6, 900), (1, 220)), bend=((0, .9), (.12, 1.5), (1, .35)))), (0, .8, taiko(1.0)), (1.5, .8, stone(2.2, 60)), (2.0, .9, taiko(1.0)), (2.5, .7, taiko(1.0)), (.6, .5, whoosh(2.6, 120, 1500))), 3.4, .35),
        "cue": tail(over((0, 1, roar), (0, .9, taiko(1.0)), (.05, .5, whoosh(1.6, 150, 2400))), 2.8, .3),
        "swallow": tail(over((0, 1, growl(26, 1.5, ((0, 1300), (.5, 700), (1, 160)), bend=((0, 1.4), (1, .5)))), (.0, .8, whoosh(.9, 200, 3200, False)), (.9, 1.2, stone(.5, 10)), (.9, 1, taiko(1.0)), (1.0, .9, flesh(1.6, 50, 60, 500)), (1.9, .8, beat)), 2.4, .3),
        "burst": tail(over((0, 1.2, flesh(.7, 40)), (0, .8, taiko(.6)), (.02, .6, high(noise(.5), 2600) * fall(len(T(.5)), .09)), (0, .5, growl(45, .6, bend=((0, 1.4), (1, .8))))), 1.4, .25),
        "bite": tail(over((0, .5, whoosh(.3, 200, 2600, False)), (.28, 1.3, stone(1.5, 46)), (.28, 1.1, taiko(1.0)), (.28, .5, growl(33, .8)), *((.28 + .018 * i, .5, high(noise(.05), 2200) * fall(len(T(.05)), .008)) for i in range(5))), 1.8, .25),
        "crash": tail(over((0, 1.4, stone(2.0, 70)), (0, 1.2, taiko(1.0)), (.05, .8, thunder(1.8, 0)), (.3, .6, growl(38, 1.3, bend=((0, 1.3), (1, .6))))), 2.4, .3),
        "beat": tail(beat, 1.0, .25),
        "crush": tail(over((0, .7, growl(24, 1.4)), (0, .8, band(noise(1.3), 200, 1100) * shape(len(T(1.3)), 1.0, .1) * (1 + .7 * np.sign(sine(23, len(T(1.3)))))), (1.15, 1.3, stone(1.2, 40)), (1.15, 1.1, taiko(1.0))), 2, .3),
        "bled": tail(over((0, 1.4, flesh(1.1, 90, 120, 1500)), (0, .9, taiko(.8, .3)), (.05, .6, growl(36, 1.2, bend=((0, 1.5), (1, .7)))), (.0, .6, band(noise(.9), 500, 3500) * fall(len(T(.9)), .2))), 1.6, .3),
        "grew": tail(over((0, .8, growl(58, .35, ((0, 900), (.5, 1900), (1, 900)), .4, ((0, .8), (.6, 1.35), (1, 1.1)))), (.12, .5, bell(79, .8, 4)), (.2, .5, bell(86, .8, 4))), .8, .2),
    }
