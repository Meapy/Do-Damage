"""Ferrogrim, the Iron Warden: a fortress marching. D minor, 92 to the minute: hammers on two anvils
are the drums, a garrison treads under them, and the low brass has one square, stubborn tune. In the
middle the gates are shut and only the tread and a horn call across the yard are left; then the hammers
double, and the whole garrison sings it."""
from synth import *  # noqa: F401,F403

# the bass, and the chord over it
CHORDS = [(38, 50, 57, 65), (38, 50, 57, 62), (34, 50, 58, 65), (33, 49, 57, 64), (29, 48, 57, 65), (34, 50, 58, 62), (31, 50, 58, 67), (38, 50, 57, 62)]
TUNE = [(0, 0, 1.5, 62), (0, 1.5, .5, 62), (0, 2, 1, 65), (0, 3, 1, 64), (1, 0, 2, 62), (1, 2, 2, 57), (2, 0, 1.5, 58), (2, 1.5, .5, 60), (2, 2, 1, 62), (2, 3, 1, 65), (3, 0, 4, 64),
        (4, 0, 1.5, 69), (4, 1.5, .5, 69), (4, 2, 1, 70), (4, 3, 1, 69), (5, 0, 2, 65), (5, 2, 2, 62), (6, 0, 1, 67), (6, 1, 1, 65), (6, 2, 1, 62), (6, 3, 1, 61), (7, 0, 4, 62)]
# across the yard, when the gates are shut
CALL = [(0, 0, 1, 57), (0, 1, 3, 62), (1, 0, 1, 64), (1, 1, 3, 65), (2, 0, 1, 65), (2, 1, 2, 70), (2, 3, 1, 69), (3, 0, 4, 64), (4, 0, 1, 57), (4, 1, 3, 65), (5, 0, 1, 67), (5, 1, 3, 70), (6, 0, 2, 69), (6, 2, 2, 67), (7, 0, 4, 69)]


def hammer(m, secs=1.3):
    """A sledge on an anvil that rings a note."""
    return over((0, 1, anvil(hz(m), secs)), (0, .5, low(noise(.08), 700) * fall(len(T(.08)), .015)))


def tread(heavy=1.0):
    """A hundred boots, not quite together."""
    return over(*((.012 * rng.random() * i, .5, low(noise(.16), 900 + 500 * rng.random()) * fall(len(T(.16)), .03)) for i in range(5)), (0, heavy, taiko(.9, .6)))


def music():
    seed(101)
    s = Song(92, 32, room=3.6, dark=3900)
    e = s.beat
    long = e * 4
    treads = [tread() for _ in range(4)]
    for bar in range(32):
        k, part = bar % 8, bar // 8      # 0 the hammers, 1 the tune, 2 the gates shut, 3 the garrison
        low_, *up = CHORDS[k]
        for b in range(4):
            s.put(treads[b], bar, b, (.34, .3, .26, .3)[part] * (1 if b % 2 == 0 else .72), -.15 if b % 2 else .15, .3)
        if part != 2:
            # the two anvils: one keeps the time, the other argues with it
            for b, g in ((1, .6), (3, .6), (3.5, .3)):
                s.put(hammer(74), bar, b, g, -.55, .35)
            for b, g in ((.75, .32), (2.25, .4), (2.75, .28)):
                s.put(hammer(81, .9), bar, b, g, .6, .4)
            if part == 3:
                for i in range(16):
                    s.put(hammer(86, .3), bar, i / 4, .2 if i % 4 else .08, .75 if i % 2 else -.75, .2)
                    s.put(taiko(.5), bar, i / 4, (.5, .16, .26, .2)[i % 4], .3 - .04 * i, .2)
            # the engine under it
            for i in range(8):
                m = low_ + (12 if i in (3, 6) else 0)
                s.put(bowed(m + 12, e * .46, 6, 1500, attack=.012, release=.05), bar, i / 2, .4, -.35, .1)
                s.put(brass(m, e * .42, 2, .55, .015, .06), bar, i / 2, .22 if i % 2 else .3, .2, .12)
        else:
            s.put(bowed(low_ + 12, long * 1.03, 6, 500, attack=.4, release=.5), bar, 0, .45, 0, .4)
            for m in up[:2]:
                s.put(voices(m - 12, long * 1.03, "oo", 7, .5, .6), bar, 0, .3, (m - 53) / 8, .5)
            if bar % 2:
                s.put(chain(e * 1.6, 20), bar, 2, .2, .7 if bar % 4 == 1 else -.7, .5)
            s.put(hammer(62, 2.6), bar, 3, .22, -.3 if bar % 2 else .3, .75)
        if part in (1, 3):
            for b, d in ((0, .8), (1.5, .35), (2, .8), (3, .35), (3.5, .35)):
                for m in up:
                    s.put(brass(m, e * d, 2, .9 + .25 * (part == 3), .02, .07), bar, b, .24, (m - 57) / 9, .3)
        if part == 3:
            for m in up:
                s.put(voices(m, long * 1.02, "oh", 8, .06, .25), bar, 0, .26, (m - 57) / 8, .5)
                s.put(voices(m - 12, long * 1.02, "oh", 8, .06, .25), bar, 0, .24, -(m - 57) / 8, .5)
            for i in range(16):
                s.put(bowed(up[(0, 1, 2, 1)[i % 4]] + 12, e * .23, 5, 3000, attack=.008, release=.03), bar, i / 4, .17, .5, .2)
        if bar % 8 == 7:
            for i in range(8):
                s.put(taiko(.8 - .05 * i), bar, 2 + i / 4, .3 + .05 * i, -.5 + .14 * i, .3)
            s.put(chain(e * 2, 26), bar, 2, .24, 0, .4)
        if bar in (0, 8, 24, 28):
            s.put(over((0, 1, taiko(1.0)), (0, .5, anvil(hz(50), 3.0))), bar, 0, .5, 0, .5)
        if bar in (8, 24):
            s.put(crash(2.6), bar, 0, .36, .2, .4)
        if bar in (15, 23):
            s.put(swell(long, 6000, 200), bar, 0, .3, 0, .3)
    for bar, b, ln, m in TUNE:
        t = ln * e
        # the first time round it's only felt; then the trombones have it, and at last everyone
        s.put(bowed(m, t, 6, 1100, .004, .06, .12), bar, b, .3, 0, .5)
        for part, lead in ((1, .5), (3, .44)):
            at = 8 * part + bar
            s.put(brass(m - 12, t * .97, 4, 1.15, .03, .1), at, b, lead + .12, -.2, .35)
            s.put(bowed(m, t * .99, 5, 2600, .005, .03, .1), at, b, .26, .35, .3)
            s.put(brass(m - 24, t * .97, 3, .8, .03, .1), at, b, .16, .2, .25)
        s.put(brass(m, t * .97, 4, 1.05, .025, .1), 24 + bar, b, .4, .15, .4)
        s.put(voices(m, t * 1.02, "ah", 9, .05, .2), 24 + bar, b, .36, -.1, .5)
    for bar, b, ln, m in CALL:
        s.put(brass(m, ln * e * 1.02, 1, .5, .07, .25), 16 + bar, b, .52, -.35 if bar < 4 else .35, .85)
    return s.mix(.165)


def sounds():
    seed(102)
    slam = over((0, 1, taiko(1.0)), (0, .8, hammer(50, 2.2)), (0, .5, hammer(57, 1.6)), (.01, .7, low(noise(.7), 500) * fall(len(T(.7)), .14)), (.05, .35, crackle(.5, 90, .006)))
    gate = over((0, .8, drive(band(noise(1.5), 90, 700) * (.6 + .4 * np.sign(sine(23, len(T(1.5))))), 2) * shape(len(T(1.5)), .1, .1)), (0, .6, chain(1.5, 40)), (1.45, 1.2, slam))
    return {
        "hit": tail(over((0, .9, anvil(410, .45)), (0, .6, anvil(613, .3)), (0, .5, taiko(.42))), .5, .14),
        "death": tail(over((0, 1, slam), (.5, .8, hammer(45, 2.6)), *((.8 + .16 * i + .05 * rng.random(), .9 - .07 * i, over((0, .8, taiko(.9 - .06 * i)), (0, .5, anvil(300 + 90 * i, .8)))) for i in range(8)), (.9, .6, chain(2.0, 44)), (2.3, 1, slam), (2.3, .5, voices(38, 2.0, "oh", 8, .1, 1.4))), 3.2, .32),
        # the garrison answers: three blows and a horn
        "cue": tail(over((0, .8, hammer(62)), (.22, .8, hammer(62)), (.44, 1, slam), *((.44, .5, brass(m, 1.5, 4, .95, .03, .4)) for m in (38, 45, 50, 53))), 2.4, .32),
        # his hammer whirling, faster, until it's thrown down
        "tempest": tail(over(*((t, .35 + .5 * t, whoosh(.42 - .13 * t, 160, 1700 + 900 * t)) for t in (0, .38, .7, .97, 1.2, 1.4, 1.58)), (1.75, 1.2, slam), (1.75, .5, crash(2.2)), *((1.75, .5, voices(m, 1.6, "ah", 9, .03, .7)) for m in (38, 50, 57, 62))), 2.8, .32),
        "slam": tail(slam, 1.8, .28),
        "charge": tail(over(*((.13 * i, .5 + .07 * i, treadful) for i, treadful in enumerate(tread() for _ in range(7))), (0, .5, chain(1.0, 24)), (.1, .5, growl(31, .9, bend=((0, .9), (1, 1.2))))), .9, .2),
        # molten iron running out over stone
        "wall": tail(over((0, .9, taiko(.8)), (0, .7, hammer(57, 1.0)), (.02, .8, whoosh(1.1, 200, 2300, False)[::-1].copy()), (0, .5, fire(1.2)* fall(len(T(1.2)), .5))), 1.2, .25),
        # stone on steel, once round
        "blades": tail(high(band(noise(2.6), 900, 5200) * (.35 + .65 * np.abs(sine(np.linspace(5, 8, len(T(2.6))), len(T(2.6))))) + .5 * peak(noise(2.6), 1870, 40) + .5 * peak(noise(2.6), 2660, 40), 400) * shape(len(T(2.6)), .9, 1.2), 1.4, .3),
        "gates": tail(gate, 2.4, .3),
    }
