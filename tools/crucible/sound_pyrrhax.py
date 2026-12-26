"""Pyrrhax, the Forge Tyrant: five to the bar, and every one of them a blow. A, with its second
flattened, 150 to the minute: a bellows breathing under a riff in the bottom of the brass, his tune over
it like something being dragged; then nothing but drums and shouting while the sky falls; then all of it
molten, with the strings of it turned up until they burn."""
from synth import *  # noqa: F401,F403

CHORDS = [(33, 45, 52, 57), (34, 46, 53, 58), (33, 45, 52, 57), (29, 45, 53, 57), (33, 45, 52, 57), (38, 45, 53, 57), (33, 45, 52, 61), (34, 46, 53, 58)]
TUNE = [(0, 0, 3, 57), (0, 3, 2, 58), (1, 0, 3, 61), (1, 3, 2, 58), (2, 0, 5, 57), (3, 0, 2, 52), (3, 2, 1, 53), (3, 3, 2, 57),
        (4, 0, 3, 57), (4, 3, 2, 62), (5, 0, 3, 64), (5, 3, 2, 65), (6, 0, 2, 64), (6, 2, 1, 62), (6, 3, 2, 61), (7, 0, 3, 58), (7, 3, 2, 62)]
RIFF = [(0, 0), (.5, 0), (1, 12), (1.5, 0), (2, 1), (2.5, 0), (3, 7), (3.5, 6), (4, 1), (4.5, 0)]
BLOWS = ((0, 1.0), (1.5, .6), (2, .75), (3, 1.0), (4, .7), (4.5, .5))


def shout(m, secs=.3):
    """The whole smithy: hoh!"""
    x = voices(m, secs, "oh", 9, .012, .14, .3)
    return over((0, 1, drive(x * 2.0, 1.5) * .6), (0, .3, band(noise(.09), 500, 2200) * fall(len(T(.09)), .02)))


def bellows(secs):
    n = len(T(secs))
    k = np.arange(n) / n
    e = np.where(k < .55, np.sin(np.pi * k / .55), .6 * np.sin(np.pi * (k - .55) / .45))
    return band(noise(secs), 220, 1100) * e * .8 + low(noise(secs), 200) * e


def music():
    seed(301)
    s = Song(150, 40, beats=5, room=2.4, dark=4200)
    e = s.beat
    long = e * 5
    for bar in range(40):
        # 0 the riff, 1 his tune, 2 the sky falling, 3 molten
        part = 0 if bar < 8 else 1 if bar < 16 else 2 if bar < 24 else 3
        k = bar % 8
        root, *up = CHORDS[k]
        s.put(wide(lambda: bellows(long)), bar, 0, (.24, .18, .14, .14)[part], 0, .15)
        if bar % 2 == 0:
            s.put(wide(lambda: crackle(long * 1.6, 16, .004)), bar, 0, .3, 0, .2)
        for b, g in BLOWS:
            s.put(taiko(1.0 if g > .7 else .72), bar, b, g * (.34, .3, .36, .3)[part], -.1, .2)
        for b in (0, 3):
            s.put(anvil(440, .8), bar, b, .36, .35, .3)
        for b in (1, 2.5, 4):
            s.put(anvil(659, .4), bar, b, .26, -.5, .25)
        if part != 2:
            for b, up_ in RIFF:
                m = root + up_
                on = b in (0, 3)
                s.put(brass(m + 12, e * (.8 if on else .4), 3, 1.0, .012, .05), bar, b, .42 if on else .3, -.25, .12)
                if part == 3:
                    for side in (-.8, .8):
                        s.put(guitar((m + 12, m + 19) if on else (m + 12,), e * (.95 if on else .46), not on, 14), bar, b, .44, side, .06, .004 if side > 0 else 0)
                else:
                    s.put(guitar((m + 12,), e * .46, not on, 7), bar, b, .5, .3, .05)
        else:
            # the drums run, the smithy shouts, and what they threw up comes down
            for i in range(20):
                s.put(taiko(.55 - .1 * (i % 4 == 2)), bar, i / 4, (.36, .16, .27, .2)[i % 4], .65 * (-1) ** i, .2)
            for b in (0, 1.5, 3) if bar % 2 == 0 else (0, 3, 3.5, 4, 4.5):
                for m in (45, 52, 57):
                    s.put(shout(m + (1 if bar % 4 == 3 else 0)), bar, b, .7, (m - 51) / 9, .35)
            fall_ = sine(np.geomspace(2600, 240, len(T(e * 3))), len(T(e * 3))) * np.linspace(0, 1, len(T(e * 3))) ** 2
            s.put(fall_, bar, 0, .1, -.7 + .2 * (bar % 8), .5)
            s.put(over((0, 1, low(noise(1.4), 260) * fall(len(T(1.4)), .3)), (0, .8, taiko(1.0)), (0, .4, crackle(1.2, 60, .006))), bar, 3, .42, -.7 + .2 * (bar % 8), .5)
            for m in (45, 46, 52) if bar % 4 > 1 else (45, 51, 57):
                s.put(tremolo(m, long * 1.02, 15, players=5, bright=1800 + 300 * (bar - 16), attack=.2), bar, 0, .42, (m - 50) / 8, .3)
        if part in (1, 3):
            for b in (0, 3):
                for m in up:
                    s.put(brass(m, e * (2.6 if b == 0 else 1.7), 2, .7, .03, .12), bar, b, .15, (m - 53) / 10, .3)
        if part == 3:
            for b in (0, 1.5, 3, 4):
                s.put(kick(), bar, b, .5, 0, .02)
            for b in (2, 4.5):
                s.put(snare(170, .13), bar, b, .42, .05, .25)
            for i in range(10):
                s.put(hat(.04, 6500), bar, i / 2, .2 if i % 2 == 0 else .12, .4, .08)
            for m in up:
                s.put(voices(m + (12 if m < 57 else 0), long * 1.02, "ah", 8, .06, .25), bar, 0, .22, (m - 53) / 8, .45)
            for i in range(20):
                s.put(bowed(up[(0, 1, 2, 1)[i % 4]] + 24, e * .23, 4, 4200, attack=.006, release=.03), bar, i / 4, .12, .6, .2)
            if bar % 2:
                s.put(shout(45), bar, 4, .4, -.3, .3)
                s.put(shout(57), bar, 4, .4, .3, .3)
        if bar in (8, 24, 32):
            s.put(crash(2.4), bar, 0, .5, .25, .3)
        if bar in (7, 15, 23):
            s.put(swell(long, 7000, 180), bar, 0, .42, 0, .25)
            for i in range(8):
                s.put(taiko(.9 - .05 * i), bar, 3 + i / 4, .3 + .05 * i, -.5 + .14 * i, .25)
    for bar, b, ln, m in TUNE:
        t = ln * e
        for start, g in ((8, .5), (24, .42), (32, .46)):
            s.put(brass(m, t * .98, 4, 1.15, .03, .1), start + bar, b, g + .08, -.15, .3)
            s.put(brass(m - 12, t * .98, 4, 1.0, .03, .1), start + bar, b, g, .2, .25)
            s.put(reed(m, t, None, .04, .1, .35), start + bar, b, .3, .4, .4)
        for start in (24, 32):
            s.put(bowed(m + 12, t * 1.02, 8, 4600, .006, .04, .1), start + bar, b, .34, -.45, .35)
        s.put(brass(m + 12, t * .98, 3, 1.2, .02, .1), 32 + bar, b, .34, .3, .35)
    return s.mix(.165)


def sounds():
    seed(302)
    boom = over((0, 1.2, taiko(1.0)), (0, 1, low(noise(1.4), 320) * fall(len(T(1.4)), .24)), (0, .6, high(noise(.3), 900) * fall(len(T(.3)), .04)), (.03, .5, crackle(1.1, 90, .006) * fall(len(T(1.1)), .4)))
    rock = lambda d: over(*((d * rng.random() ** 1.5, .2 + .6 * rng.random(), low(noise(.12), 500 + 1700 * rng.random()) * fall(len(T(.12)), .018)) for _ in range(int(30 * d))))   # noqa: E731
    lava = over((0, 1, fire(2.4) * shape(len(T(2.4)), .1, 1.0)), (.1, .8, bubbles(2.0, 12, 90, 320)), (0, .7, low(noise(2.4), 160) * shape(len(T(2.4)), .3, 1.4) * 2))
    roar = lambda m, d: over((0, 1, growl(m, d, ((0, 420), (.3, 1300), (1, 380)), .9, ((0, .85), (.25, 1.15), (1, .7)))), (0, .5, fire(d)))   # noqa: E731
    return {
        "hit": tail(over((0, .9, low(noise(.2), 1100) * fall(len(T(.2)), .03)), (0, .7, taiko(.42)), (.01, .4, crackle(.25, 120, .004))), .4, .1),
        "death": tail(over((0, .9, roar(31, 2.6)), (0, .8, boom), (1.0, .7, rock(2.4)), (1.5, .8, boom), (2.5, 1.1, boom), (2.5, .8, lava), (3.6, .6, high(noise(2.0), 2600) * shape(len(T(2.0)), .5, 1.4) * .3)), 2.8, .28),
        "cue": tail(over((0, .9, roar(33, 1.5)), (0, 1, boom), *((.5, .5, brass(m, 1.2, 4, 1.15, .02, .3)) for m in (33, 45, 46, 52)), (.5, .8, taiko(1.0))), 1.8, .25),
        "molten": tail(over((0, .8, swell(1.1, 5000, 120)), (0, .6, roar(28, 1.4)), (1.1, 1.3, boom), (1.1, 1, lava), *((1.1, .45, voices(m, 1.8, "ah", 9, .04, .8)) for m in (45, 46, 52, 57)), (1.15, .5, crash(2.2))), 2.4, .28),
        "meteor": tail(over((0, 1, boom[:int(.9 * SR)] * shape(int(.9 * SR), 0, .4)), (.05, .5, rock(.7))), 1.0, .2),
        # the ground letting go
        "crack": tail(over((0, 1, crackle(.8, 50, .012) * 1.4), (0, .8, rock(.8)), (0, .7, low(taiko(.8), 220)), (.15, .6, fire(1.3) * shape(len(T(1.3)), .2, .7))), .9, .18),
        "quake": tail(over((0, 1.2, boom), (.02, .8, rock(1.2)), (0, .5, anvil(140, 1.4)), (.08, .4, roar(30, .6))), 1.7, .25),
        "pour": tail(over((0, 1, lava), (0, .4, high(noise(1.6), 3000) * shape(len(T(1.6)), .05, 1.3) * .4)), 1.2, .2),
    }
