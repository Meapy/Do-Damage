"""Mirabel, the Last Wager: a house band that has been playing since before you were born. A minor
blues in C, swung, 176 to the minute, four times round: her bass and brushes and a muted trumpet; the
piano answering; the wheel, where the band stops and only the ball is heard over the bass; and all in,
the brass standing up."""
from synth import *  # noqa: F401,F403

# twelve bars: the bass's four notes, and what the piano holds
WALK = [(36, 39, 43, 45), (41, 44, 48, 47), (36, 43, 39, 38), (36, 46, 43, 40), (41, 44, 48, 44), (41, 39, 38, 37), (36, 39, 43, 46), (45, 43, 39, 36), (44, 48, 46, 45), (43, 47, 50, 44), (36, 43, 39, 38), (43, 41, 38, 35)]
HOLD = [(58, 63, 67), (56, 60, 63, 67), (58, 63, 67), (58, 64, 69), (56, 60, 63, 67), (56, 60, 63, 67), (58, 63, 67), (58, 63, 67), (58, 60, 63, 66), (59, 65, 68), (58, 63, 67), (59, 65, 68, 71)]
s_ = 2 / 3  # where the second half of a swung beat falls
# her tune: bar, beat, length, note
HEAD = [(0, 1, s_, 67), (0, 1 + s_, 1 / 3, 70), (0, 2, s_, 72), (0, 2 + s_, 1.6, 75), (1, 1, s_, 74), (1, 1 + s_, 1 / 3, 72), (1, 2, s_, 70), (1, 2 + s_, 1.3, 68),
        (2, 1, s_, 67), (2, 1 + s_, 1 / 3, 70), (2, 2, s_, 72), (2, 2 + s_, 1.3, 67), (3, 1, 1 / 3, 63), (3, 1 + s_, 1.8, 60),
        (4, 1, s_, 68), (4, 1 + s_, 1 / 3, 72), (4, 2, s_, 75), (4, 2 + s_, 1.6, 77), (5, 1, s_, 75), (5, 1 + s_, 1 / 3, 72), (5, 2, s_, 70), (5, 2 + s_, 1.3, 68),
        (6, 1, s_, 67), (6, 1 + s_, 1 / 3, 70), (6, 2, s_, 72), (6, 2 + s_, 1.3, 67), (7, 1, 1 / 3, 63), (7, 1 + s_, 1.8, 60),
        (8, 0, s_, 78), (8, s_, 1 / 3, 77), (8, 1, s_, 75), (8, 1 + s_, 1 / 3, 72), (8, 2, 1.8, 74), (9, 0, s_, 77), (9, s_, 1 / 3, 75), (9, 1, s_, 74), (9, 1 + s_, 1 / 3, 71), (9, 2, 1.8, 67),
        (10, 0, s_, 72), (10, s_, 1, 75), (10, 2 + s_, 1.2, 72), (11, 1, s_, 71), (11, 1 + s_, 1 / 3, 74), (11, 2, 1.6, 79)]
# the vibraphone in the second time round
RUN = [(0, 0, 79), (0, s_, 78), (0, 1, 77), (0, 1 + s_, 75), (0, 2, 72), (0, 2 + s_, 70), (0, 3, 72), (1, s_, 75), (1, 1, 77), (1, 1 + s_, 80), (1, 2 + s_, 79), (1, 3, 75),
       (2, 0, 72), (2, s_, 75), (2, 1, 79), (2, 1 + s_, 82), (2, 2, 84), (2, 3 + s_, 82), (3, 0, 79), (3, 1, 76), (3, 1 + s_, 73), (3, 2, 70), (3, 3, 67),
       (4, 0, 68), (4, 1 / 3, 72), (4, s_, 75), (4, 1, 79), (4, 1 + s_, 77), (4, 2 + s_, 75), (5, 0, 74), (5, 1 / 3, 75), (5, s_, 77), (5, 1, 80), (5, 2, 84), (5, 2 + s_, 82), (5, 3, 80),
       (6, 0, 79), (6, 1 + s_, 75), (6, 2, 72), (6, 2 + s_, 70), (6, 3, 67), (7, s_, 66), (7, 1, 67), (7, 1 + s_, 70), (7, 2 + s_, 72), (7, 3 + s_, 75),
       (8, 0, 78), (8, s_, 75), (8, 1, 72), (8, 1 + s_, 70), (8, 2, 68), (8, 3, 66), (9, 0, 67), (9, 1 / 3, 71), (9, s_, 74), (9, 1, 77), (9, 1 + s_, 80), (9, 2 + s_, 83), (9, 3, 86),
       (10, 0, 84), (10, 1, 79), (10, 1 + s_, 75), (10, 2, 72), (11, 0, 74), (11, s_, 71), (11, 1 + s_, 68), (11, 2, 67)]
SHOUT = [(0, 0, .5, 0), (0, 1 + s_, .3, 0), (0, 3, .5, 1), (1, 1 + s_, .9, 0), (2, 0, .5, 0), (2, 1 + s_, .3, 0), (2, 3, .5, 1), (3, 1 + s_, 1.6, 1)]


def upright(m, secs):
    """The big bass, a finger pulled off it."""
    x = low(pluck(m, secs, .22, .9965), 1100) + .35 * sine(hz(m), len(T(secs))) * fall(len(T(secs)), .35)
    return x * 1.0


def brush(secs=.22):
    return band(noise(secs), 1800, 8000) * np.sin(np.linspace(0, np.pi, len(T(secs)))) ** 2 * .3


def ticks(secs, slow=2.4, first=.05):
    """The ball round the wheel, its rattle further and further apart."""
    out, t, gap = np.zeros(len(T(secs + .2))), 0.0, first
    while t < secs:
        c = band(noise(.03), 1800, 6500) * fall(len(T(.03)), .004) + .5 * sine(2300 + 500 * rng.random(), len(T(.03))) * fall(len(T(.03)), .006)
        i = int(t * SR)
        out[i:i + len(c)] += c * (.7 + .5 * rng.random())
        t += gap
        gap *= 1 + .11 / slow
    return out


def coin(k=0):
    return sum(a * sine(q * (1 + .06 * k), len(T(.7))) * fall(len(T(.7)), d) for q, a, d in ((3150, .5, .12), (4890, .6, .16), (7420, .4, .1), (9630, .25, .06))) * .5


def music():
    seed(901)
    s = Song(176, 48, room=1.5, dark=5200)
    e = s.beat
    for bar in range(48):
        turn, k = divmod(bar, 12)
        stop = turn == 2 and k < 8
        # the bass, walking whatever happens
        for b, m in enumerate(WALK[k]):
            s.put(upright(m, e * 1.15), bar, b, 1.0 if not stop else .8, -.08, .08, .004 * (rng.random() - .5))
            if b == 3 and k % 2 and turn != 2:
                s.put(upright(WALK[(k + 1) % 12][0] + 12, e * .35), bar, 3 + s_, .5, -.08, .08)
        if turn == 3:
            for b in range(4):
                s.put(kick(.12), bar, b, .5, 0, .02)
        # brushes, the ride, the hat shut on two and four
        if not stop:
            for b in range(4):
                s.put(ride(.7), bar, b, .34 if b % 2 else .28, .35, .1)
                if b % 2:
                    s.put(ride(.5), bar, b + s_, .22, .35, .1)
                    s.put(hat(.03, 6000), bar, b, .34, -.3, .08)
                    s.put(snare(210, .09) if turn == 3 else brush(), bar, b, .42 if turn == 3 else .8, -.15, .15)
                s.put(brush(.3), bar, b + .1, .26, -.2, .1)
        else:
            for b in (1, 3):
                s.put(band(noise(.06), 900, 4200) * fall(len(T(.06)), .012), bar, b, .8, .1, .5)   # fingers, snapped
        # the piano: left out of the way, two and four, a little behind
        if turn in (0, 1, 3) or k >= 8:
            for b, g in (((1, .8), (2 + s_, .55)) if k % 2 == 0 else ((s_, .6), (3, .8))):
                for m in HOLD[k]:
                    s.put(piano(m, e * .42, .62, 6), bar, b, .32 * g, -.45, .18, .012)
        if turn == 1 or (turn == 3 and k % 4 == 3):
            for i, m in enumerate(sorted(HOLD[k])):
                s.put(piano(m + 24, e * .3, .7, 6), bar, 3 + i / 4, .2, -.5, .2)
        # the wheel
        if stop and k in (0, 4):
            s.put(ticks(e * 15, 5, .07 if k == 0 else .09) * .5, bar, 0, .5, .6 if k else -.6, .35)
        if stop and k % 2:
            for i, m in enumerate((79, 78, 77)):
                s.put(vibes(m - 12 * (k // 4 % 2), 1.4), bar, i * s_ + 1, .4, .3, .5)
        if turn == 2 and k == 7:
            s.put(coin(), bar, 3, .4, .5, .6)
        if turn == 2 and k >= 8:
            # the call to get back in
            s.put(swell(e * 4, 9000, 500), bar, 0, .10 + .1 * (k - 8), 0, .2)
            for i in range(12 if k > 9 else 6):
                s.put(snare(200, .05), bar, i / 3 if k > 9 else i * s_, .10 + .025 * i, .05, .15)
        if bar in (0, 36):
            s.put(crash(1.8), bar, 0, .42, .35, .2)
        if turn == 3:
            for b0, b, ln, hi in SHOUT:
                if b0 == k % 4:
                    for i, m in enumerate(HOLD[k]):
                        s.put(brass(m + (3 if hi and k == 11 else 0), e * ln, 2, 1.25, .015, .05), bar, b, .34, -.5 + .33 * i, .22)
                        s.put(brass(m - 12, e * ln, 2, .8, .015, .05), bar, b, .2, .4 - .2 * i, .2)
    for turn in (0, 3):
        for bar, b, ln, m in HEAD:
            s.put(brass(m, e * ln * .95, 1, 1.3, .018, .05, mute=True), 12 * turn + bar, b, .85 if turn == 0 else .7, .12, .25)
            if turn == 3:
                s.put(brass(m + 12 if m < 74 else m, e * ln * .95, 2, 1.2, .015, .05), 12 * turn + bar, b, .28, .3, .25)
                s.put(vibes(m, e * ln * 1.3), 12 * turn + bar, b, .26, -.3, .3)
    for bar, b, m in RUN:
        s.put(vibes(m, .9), 12 + bar, b, .62, .28, .3)
    return s.mix(.165)


def flick(k=1.0):
    """A card off a thumb."""
    n = len(T(.09))
    return high(noise(.09), 2600 * k) * (fall(n, .008) + .5 * np.exp(-((np.arange(n) / SR - .035) / .009) ** 2)) + .5 * band(noise(.09), 500, 1300) * fall(n, .01)


def coins(n, secs, seedling=0):
    return over(*((float(rng.random() ** 1.3 * secs), .35 + .5 * rng.random(), coin(int(rng.integers(-4, 5)))) for _ in range(n)))


def band_hit(chord, secs=.5, bite=1.2):
    return over(*((0, .5, brass(m, secs, 3, bite, .012, .08)) for m in chord), (0, .7, kick(.12)), (0, .5, snare(200, .1)))


def sounds():
    seed(902)
    C6 = (60, 63, 67, 69, 74)
    laugh = over(*((.16 * i, .9 - .08 * i, voices(m, .13, "ah", 2, .01, .07, .25)) for i, m in enumerate((72, 75, 74, 71, 69, 67))))
    return {
        "hit": tail(over((0, 1, flick()), (.01, .35, coin(3)), (0, .4, voices(74, .12, "eh", 1, .005, .06, .3))), .4, .15),
        "death": tail(over((0, 1, band_hit((48, 54, 60, 63, 66), 1.0)), (.5, .8, coins(46, 2.4)), *((.6 + .09 * i, .6, flick(1 + .1 * (i % 3))) for i in range(18)), *((1.2 + .28 * i, .8 - .1 * i, piano(m, 1.4, .7, 10)) for i, m in enumerate((75, 74, 72, 67, 60, 48)))), 2.4, .3),
        "cue": tail(over((0, 1, band_hit(C6, .22)), (.23, 1, band_hit(tuple(m + 1 for m in C6), .2)), (.46, 1.1, band_hit(tuple(m + 3 for m in C6), .9)), (.46, .6, crash(1.8)), (.62, .5, laugh)), 1.5, .25),
        "deal": tail(over(*((.11 * i, 1, flick(1 + .08 * i)) for i in range(3))), .5, .15),
        "taken": tail(over((0, .9, flick(.8)), (.03, .8, coins(16, .5)), *((.05 + .07 * i, .6, vibes(m, 1.2)) for i, m in enumerate((72, 76, 79, 84)))), 1.2, .25),
        "left": tail(over((0, .8, whoosh(.35, 500, 5000)), (.05, .5, crackle(.5, 120, .004))), .5, .15),
        "dice": tail(over(*((t, g, band(noise(.05), 700, 3600) * fall(len(T(.05)), .006) + .6 * sine(q, len(T(.05))) * fall(len(T(.05)), .008)) for t, g, q in ((0, .5, 900), (.06, .5, 1100), (.12, .6, 950), (.17, .5, 1200), (.46, 1.2, 820), (.58, .9, 1050), (.66, .7, 980), (.72, .5, 1150)))), .6, .2),
        "ball": tail(over((0, .9, ticks(4.0, 2.2, .045)), (0, .5, band(noise(4.0), 300, 1300) * np.linspace(1, .15, len(T(4.0))) * (1 + .5 * sine(np.linspace(7, 1.6, len(T(4.0))), len(T(4.0))))), (4.15, 1.0, coin(-3)), (4.27, .6, coin(-3))), .9, .2),
        "purse": tail(over((0, 1, coins(24, .6)), (0, .5, vibes(79, 1.0)), (.08, .5, vibes(84, 1.0))), .9, .2),
        "suit": tail(over((0, .8, flick()), (.03, .6, vibes(84, .8)), (.1, .5, vibes(91, .8))), .8, .25),
        "bluff": tail(over((0, 1, flick(.7)), (.02, .9, band_hit((57, 60, 63, 66, 72), .7)), (.02, .5, crash(1.4)), (.1, .4, over(*((.09 * i, 1, brass(m, .5 if i == 3 else .1, 1, 1.3, .01, .04, mute=True)) for i, m in enumerate((70, 69, 68, 67)))))), 1.1, .25),
        "flutter": tail(over(*((.028 * i, .9 - .025 * i, flick(.9 + .5 * rng.random())) for i in range(24)), (0, .6, whoosh(.7, 400, 4200))), .8, .2),
    }
