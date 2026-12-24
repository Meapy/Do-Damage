"""Chronarch, the Hour Thief: two ticks to the second, exactly, and a harpsichord playing a fugue to
them in G minor. A second hand comes in behind the first, then a third; the great bell strikes every
quarter; then he turns it round, and what was just played is played backwards while the clock goes on;
and at the end forwards and backwards together, and the strings, and no time left."""
from synth import *  # noqa: F401,F403

# (bass, chord) a bar
CHORDS = [(43, 58, 62, 67), (38, 57, 62, 66), (48, 60, 63, 67), (43, 58, 62, 67), (39, 58, 63, 67), (41, 57, 60, 65), (46, 58, 62, 65), (38, 57, 62, 66)]
# the subject, in sixteenths, and what's played against it, through those eight bars
SUBJECT = [
    [(0, 67), (2, 70), (4, 74), (6, 73), (7, 74), (8, 75), (9, 74), (10, 72), (11, 70), (12, 72), (14, 67)],
    [(0, 66), (2, 69), (4, 74), (6, 72), (7, 70), (8, 69), (9, 70), (10, 72), (11, 69), (12, 66), (14, 62)],
    [(0, 72), (2, 75), (4, 79), (6, 78), (7, 79), (8, 80), (9, 79), (10, 77), (11, 75), (12, 74), (14, 72)],
    [(0, 74), (2, 70), (4, 67), (6, 66), (7, 67), (8, 70), (9, 69), (10, 67), (11, 65), (12, 63), (14, 62)],
    [(0, 63), (1, 67), (2, 70), (3, 75), (4, 74), (6, 70), (8, 72), (9, 70), (10, 68), (11, 67), (12, 70), (14, 63)],
    [(0, 65), (1, 69), (2, 72), (3, 77), (4, 76), (6, 72), (8, 74), (9, 72), (10, 70), (11, 69), (12, 72), (14, 65)],
    [(0, 74), (1, 70), (2, 77), (3, 74), (4, 82), (6, 81), (8, 79), (9, 77), (10, 75), (11, 74), (12, 77), (14, 70)],
    [(0, 69), (1, 72), (2, 74), (3, 78), (4, 81), (6, 78), (8, 74), (9, 72), (10, 70), (11, 69), (12, 66), (14, 62)],
]


def line(s, start, gain, at, shift=0, delay=0.0, play=harpsichord, long=1.5, send=.18):
    """The subject's eight bars from `start`."""
    for bar, notes in enumerate(SUBJECT):
        for i, (b, m) in enumerate(notes):
            end = notes[i + 1][0] if i + 1 < len(notes) else 16
            s.put(play(m + shift, (end - b) / 4 * s.beat * long), start + bar, b / 4 + delay, gain, at, send)


def turned(s, start, frm, bars, gain):
    """What was played in `bars` bars from `frm`, the other way round, from `start`."""
    w = int(round(s.beats * s.beat * SR))
    s.dry[:, start * w:(start + bars) * w] += backwards(s.dry[::-1, frm * w:(frm + bars) * w]) * gain
    s.wet[:, start * w:(start + bars) * w] += backwards(s.wet[::-1, frm * w:(frm + bars) * w]) * gain


def celesta(m, secs):
    return bell(m + 12, max(.6, secs), 4.0, .9, .5)


def music():
    seed(401)
    s = Song(120, 40, room=2.8, dark=5600)
    e = s.beat
    long = e * 4
    # first the hands on the keys alone, because he'll want them back
    line(s, 0, .62, -.25)
    line(s, 8, .55, -.35)
    line(s, 8, .42, .45, -12, .5)                    # the second, half a beat behind
    line(s, 16, .5, -.4)
    line(s, 16, .4, .4, -12, .5)
    line(s, 16, .26, 0, 12, 1.0, celesta, 1.0, .5)      # and the third
    turned(s, 24, 16, 8, 1.1)
    line(s, 32, .5, -.45)
    line(s, 32, .36, .45, 12, .5)
    turned(s, 32, 8, 8, .55)
    for bar in range(40):
        k, part = bar % 8, bar // 8      # 0 one hand, 1 two, 2 three, 3 turned back, 4 no time left
        low_, *up = CHORDS[7 - k if part == 3 else k]
        for i in range(8 if part < 2 else 16):
            b = i / 2 if part < 2 else i / 4
            on = b == int(b)
            s.put(tick(1750 if int(b * 2) % 2 == 0 else 2350), bar, b, (.34 if on else .22) if b * 2 == int(b * 2) else .1, .15 if int(b * 2) % 2 else -.15, .22)
        # the great bell, on the quarter
        if bar % 4 == 0:
            s.put(bell(43, 5.5, 1.41, 2.4, 2.2), bar, 0, .5 if part != 3 else .3, 0, .6)
            s.put(bell(55, 4.5, 2.76, 1.6, 1.4), bar, 0, .24, .2, .6)
        if bar % 8 == 7 and part < 4:
            # the works winding up
            for i in range(16):
                s.put(tick(900 + 90 * i, .006), bar, 2 + i / 8, .3, -.6 + .08 * i, .2)
        if part >= 1 and part != 3:
            for b, m in ((0, low_), (1, up[0] - 12), (2, low_), (3, up[1] - 12)):
                s.put(pluck(m, e * .9, .35, .99), bar, b, .62, -.1, .15)
        if part in (2, 4):
            for i in range(8):
                for m in up[i % 2::2]:
                    s.put(bowed(m, e * .3, 5, 2600, attack=.006, release=.05), bar, i / 2, .26, (m - 62) / 8, .22)
        if part == 3:
            # the pendulum: a held chord drawn in backwards, over and over, and the bass on the wrong beats
            for m in up:
                x = bowed(m, e * 1.96, 6, 2200, attack=.01, release=1.4 * e)
                for b in (0, 2):
                    s.put(backwards(x), bar, b, .24, (m - 62) / 7, .4)
            for b in (.5, 2.5):
                s.put(pluck(low_, e * 1.4, .3, .995), bar, b, .75, .1, .2)
            s.put(voices(up[1], long * 1.02, "oo", 6, .5, .5), bar, 0, .2, -.3, .6)
            s.put(voices(up[2] + (1 if k % 4 == 3 else 0), long * 1.02, "oo", 6, .5, .5), bar, 0, .2, .3, .6)
        if part == 4:
            s.put(timpani(low_, 1.2), bar, 0, .6, 0, .25)
            s.put(timpani(low_, .8), bar, 1.5, .34, 0, .25)
            s.put(timpani(low_ if k % 2 else low_ + 7, .8), bar, 3, .4, 0, .25)
            for m in up:
                s.put(voices(m, long * 1.02, "ah", 7, .06, .25), bar, 0, .2, (m - 62) / 7, .5)
                s.put(brass(m - 12, e * 1.4, 3, .9, .02, .1), bar, 0, .2, (m - 62) / 9, .3)
                s.put(brass(m - 12, e * .7, 3, .9, .02, .1), bar, 3, .2, (m - 62) / 9, .3)
            for i in range(16):
                s.put(bowed(up[(0, 1, 2, 1)[i % 4]] + 12, e * .23, 5, 3200, attack=.006, release=.03), bar, i / 4, .2 if i % 4 == 0 else .13, .5, .2)
            for b in (1, 3):
                s.put(snare(200, .08), bar, b, .2, .1, .3)
            # it strikes the hour, every bar of the last
            s.put(bell((67, 62, 63, 58)[k % 4], 3.2, 1.41, 1.6, 1.0), bar, 0, .22, -.3, .6)
        if bar == 23:
            s.put(backwards(crash(2.0)), bar, 0, .5, 0, .3)
        if bar == 31:
            s.put(swell(long, 9000, 300), bar, 0, .4, 0, .3)
        if bar == 32:
            s.put(crash(2.8), bar, 0, .45, .2, .4)
    return s.mix(.16)


def sounds():
    seed(402)
    great = lambda m=43, d=4.0: over((0, 1, bell(m, d, 1.41, 2.6, d * .45)), (0, .5, bell(m + 12, d * .8, 2.76, 1.8, d * .3)), (0, .5, low(taiko(.8), 300)))   # noqa: E731
    gears = lambda d, f=30, up=1.0: over(*((d * (i / (d * f)) ** up, .4 + .3 * (i % 2), tick(900 + 700 * (i % 3), .005)) for i in range(int(d * f))))   # noqa: E731
    tune = over(*((.09 * i, .7, harpsichord(m, .5)) for i, m in enumerate((67, 70, 74, 73, 74, 79))))
    return {
        "hit": tail(over((0, .9, tick(1900, .03)), (0, .6, bell(79, .5, 2.76, 2, .12)), (0, .5, anvil(900, .25))), .4, .14),
        # the spring goes; everything it held back runs out; it stops
        "death": tail(over((0, .8, anvil(700, .9)), (.05, .8, gears(2.2, 26, .7)), (.05, .6, high(sine(np.geomspace(300, 2400, len(T(1.3))), len(T(1.3))) * fall(len(T(1.3)), .5) * (1 + .6 * sine(37, len(T(1.3)))), 200) * .4), *((.4 + t, .7 - .1 * i, tick(1750 if i % 2 else 2350, .02)) for i, t in enumerate((0, .3, .68, 1.18, 1.85, 2.75))), (3.5, 1, great(38, 4.5))), 3.0, .32),
        "cue": tail(over((0, .8, tick(1750, .02)), (.25, .9, tick(2350, .02)), (.5, .9, great(55, 3.0)), (.5, .8, tune)), 2.4, .3),
        # twelve, one on the heels of another, and the last of them the great one
        "midnight": tail(over(*((.21 * i, .42 + .02 * i, bell(55 if i % 2 else 58, 2.0, 1.41, 2.2, .8)) for i in range(11)), (2.31, 1.2, great(43, 4.5)), (0, .3, gears(2.3, 18))), 3.0, .3),
        # the cue, and then the cue the other way
        "reversal": tail(over((0, .9, backwards(over((0, .9, great(55, 1.6)), (0, .9, tune)))), (1.6, .9, over((0, .9, great(54, 2.4)), (0, .8, over(*((.09 * i, .7, harpsichord(m, .5)) for i, m in enumerate((79, 74, 73, 74, 70, 66)))))))), 2.4, .32),
        # slower, slower; nothing; now
        "zero": tail(over(*((t, .9, tick(1750 if i % 2 else 2350, .02)) for i, t in enumerate((0, .12, .26, .43, .64, .91, 1.27))), (1.0, .7, backwards(bell(67, .9, 1.41, 2, .5))), (1.9, 1.3, great(36, 4.5)), (1.9, .6, crash(2.4)), *((1.9, .45, voices(m, 2.2, "ah", 8, .02, 1.2)) for m in (43, 55, 58, 61))), 3.0, .3),
        "ticking": tail(over(*((.2 * i, .7 + .05 * i, tick(1750 if i % 2 else 2350, .018)) for i in range(6)), (0, .35, gears(1.1, 14))), .7, .16),
        "bell": tail(over((0, 1, great(55, 2.6)), (0, .4, bell(67, 2.0, 1.41, 2, .7)), (0, .35, zap(.3, 2400, 500))), 1.8, .26),
        # out of one moment and into another
        "blink": tail(over((0, .9, backwards(bell(82, .35, 1.41, 2.4, .16))), (.34, .9, bell(75, .9, 1.41, 2.4, .3)), (.3, .6, whoosh(.3, 700, 6500)), (.34, .6, gears(.4, 34))), 1.0, .28),
        "hands": tail(over((0, .8, over(*((.18 * i, .6, over((0, .8, tick(620, .02)), (.02, .5, low(noise(.09), 1200) * fall(len(T(.09)), .02)))) for i in range(11)))), (0, .45, whoosh(2.2, 140, 900))), .9, .2),
    }
