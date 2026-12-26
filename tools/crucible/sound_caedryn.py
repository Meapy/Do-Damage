"""Caedryn, the First Climber: the tower's own theme, as it was before anyone else had climbed. One horn
and a harp at the top of the world; the strings take it up, then every craft he ever learned at once;
and at the last the sun comes over the edge and the same tune is in the major. C, 100 to the minute."""
from synth import *  # noqa: F401,F403

# the bass, and the chord over it
DARK = [(36, 60, 63, 67), (41, 60, 65, 68), (39, 58, 63, 67), (34, 58, 62, 65), (32, 60, 63, 68), (29, 60, 65, 68), (31, 60, 63, 67), (31, 59, 62, 67)]
DAWN = [(36, 60, 64, 67), (41, 60, 65, 69), (31, 59, 62, 67), (40, 59, 64, 67), (33, 60, 64, 69), (29, 60, 65, 69), (31, 59, 62, 67), (36, 60, 64, 67)]
# the_crucible's theme (four bars), and its answer
THEME = [(0, 0, 2, 67), (0, 2, 1, 68), (0, 3, 1, 67), (1, 0, 1.5, 63), (1, 1.5, .5, 65), (1, 2, 2, 68), (2, 0, 2, 70), (2, 2, 1, 72), (2, 3, 1, 70), (3, 0, 2, 74), (3, 2, 1, 72), (3, 3, 1, 70),
         (4, 0, 2, 72), (4, 2, 1, 70), (4, 3, 1, 67), (5, 0, 1.5, 68), (5, 1.5, .5, 67), (5, 2, 2, 65), (6, 0, 1, 63), (6, 1, 1, 65), (6, 2, 2, 67), (7, 0, 2, 74), (7, 2, 2, 71)]
LIFT = {63: 64, 68: 69, 70: 71}


def dawned(bar, beat, m):
    """The tune as the sun has it: in the major, and home at the end."""
    if bar == 7:
        return 72 if beat == 0 else 76
    return LIFT.get(m, m)


def harp(m, secs=1.8):
    return pluck(m, secs, .42, .9975)


def music():
    seed(1001)
    s = Song(100, 32, room=4.4, dark=4800)
    e = s.beat
    long = e * 4
    for bar in range(32):
        k, part = bar % 8, bar // 8      # 0 the horn alone, 1 the strings, 2 every craft, 3 the sun
        low_, *up = (DAWN if part == 3 else DARK)[k]
        # the harp climbs, a step to every half beat
        steps = [low_ + 12, up[0], up[1], up[2], up[0] + 12, up[1] + 12, up[2] + 12, up[1] + 12]
        for i, m in enumerate(steps):
            s.put(harp(m), bar, i / 2, (.34, .26, .16, .3)[part], -.5 + .13 * i, .4)
        # wind over the edge
        if bar % 4 == 0 and part < 2:
            s.put(wide(lambda: band(noise(long * 3.6), 350, 1500) * shape(len(T(long * 3.6)), long * 1.6, long * 1.8) * .5), bar, 0, .07, 0, .3)
        s.put(bowed(low_, long * 1.04, 6, 650, attack=.25, release=.3), bar, 0, (.3, .42, .4, .45)[part], -.1, .3)
        if part >= 1:
            for m in up:
                s.put(bowed(m, long * 1.03, 6, 1900 + 500 * part, attack=.3, release=.3), bar, 0, .13 + .02 * part, (m - 63) / 9, .45)
            s.put(timpani(low_ if low_ > 33 else low_ + 12), bar, 0, .5, .1, .3)
            if k % 2:
                for i in range(4):
                    s.put(timpani(low_ if low_ > 33 else low_ + 12, .5), bar, 3 + i / 4, .16 + .07 * i, .1, .3)
        if part == 1:
            for i in range(8):
                s.put(bowed(up[i % 3], e * .42, 4, 2600, attack=.012, release=.06), bar, i / 2, .2, .45, .25)
        if part == 2:
            # the sword's anvil, the bow's quick strings, the spell's bells, the knife's hat, the prayer
            for i in range(16):
                s.put(bowed(up[(i * 2) % 3] + (12 if i % 4 > 1 else 0), e * .22, 4, 3600, attack=.008, release=.04), bar, i / 4, .24 if i % 4 == 0 else .16, .5, .2)
                s.put(hat(.03, 6500), bar, i / 4, .13 if i % 2 else .2, -.45, .1)
            for b in (0, 1.5, 3):
                s.put(taiko(.95), bar, b, .55, 0, .22)
            for b in (1, 3):
                s.put(snare(170, .12), bar, b, .32, .1, .3)
            s.put(anvil(640, 1.2), bar, 2, .16, .4, .4)
            for i, m in enumerate(up):
                s.put(bell(m + 24, 1.4), bar, 2.5 + i / 4, .13, -.5 + .3 * i, .6)
                s.put(voices(m, long * 1.03, "oh", 6), bar, 0, .2, (m - 63) / 8, .55)
            for m in up:
                s.put(brass(m - 12, e * .8, 3, 1.0, .02, .08), bar, 0, .24, (m - 63) / 9, .3)
                s.put(brass(m - 12, e * .4, 3, 1.0, .02, .08), bar, 1.5, .2, (m - 63) / 9, .3)
        if part == 3:
            for m in up:
                s.put(voices(m + 12, long * 1.04, "ah", 7), bar, 0, .22, (m - 63) / 7, .6)
                s.put(brass(m - 12, long * .98, 3, .75, .06, .15), bar, 0, .2, (m - 63) / 9, .35)
                s.put(tremolo(m + 24, long * 1.02, 13, players=4, bright=6000, attack=.3), bar, 0, .06, -(m - 63) / 7, .5)
            for b in (0, 2):
                s.put(taiko(1.0), bar, b, .5, 0, .25)
            for i, m in enumerate((up[2], up[1], up[0], up[1])):
                s.put(bell(m + 12, 2.6, 2.0, 1.1), bar, i, .2, .5 - .3 * i, .6)
        if bar in (7, 15, 23):
            s.put(swell(long, 9000, 250), bar, 0, .2 + .12 * part, 0, .4)
        if bar in (16, 24, 28):
            s.put(crash(3.2), bar, 0, .45 if bar == 24 else .3, .25, .5)
    for part in range(4):
        for bar, b, ln, m in THEME:
            at, t = 8 * part + bar, ln * e
            if part == 3:
                m = dawned(bar, b, m)
            s.put(brass(m - 12 if part < 2 else m, t * 1.0, 1 if part == 0 else 3, .5 if part < 2 else .95, .06, .16), at, b, (.62, .4, .4, .42)[part], -.2, .6 if part == 0 else .35)
            if part >= 1:
                s.put(bowed(m, t * 1.03, 7, 3600, .006, .07, .16), at, b, (0, .34, .3, .3)[part], .15, .4)
            if part == 3:
                s.put(bowed(m + 12, t * 1.03, 7, 5200, .006, .07, .16), at, b, .24, .3, .45)
                s.put(brass(m - 12, t, 3, .9, .05, .14), at, b, .24, -.35, .35)
    return s.mix(.165)


def steel(secs=.9, f=2100):
    """A long blade, drawn or struck: partials that don't agree."""
    n = len(T(secs))
    return sum(a * sine(f * r * (1 + .0006 * i), n) * fall(n, secs * d) for i, (r, a, d) in enumerate(((1, .5, .25), (1.47, .4, .2), (2.09, .35, .15), (2.56, .3, .12), (3.41, .2, .08)))) * .6


def sounds():
    seed(1002)
    blow = over((0, .9, high(whoosh(.22, 700, 6500), 400)), (.09, .5, steel(.6)))
    rise = over(*((.07 * i, .55, harp(m, 1.6)) for i, m in enumerate((60, 64, 67, 72, 76, 79, 84))))
    return {
        "hit": tail(over((0, .8, anvil(820, .3)), (0, .7, low(noise(.12), 900) * fall(len(T(.12)), .02))), .4, .12),
        "death": tail(over((0, .7, steel(1.4, 1500)), (0, .8, timpani(36, 2.2)), *((.3, .5, voices(m, 3.2, "ah", 7, .5, 1.6)) for m in (60, 64, 67, 72)), *((.5, .4, brass(m, 2.8, 3, .6, .4, 1.4)) for m in (48, 55, 64)), (1.2, .8, rise), (1.9, .5, bell(84, 2.6, 2.0, 1.1))), 3.6, .45),
        "cue": tail(over((0, .9, timpani(36, 2.0)), *((t, .75, over(*((0, .5, brass(m, d, 3, 1.05, .03, .12)) for m in (n, n - 5, n - 12)))) for t, d, n in ((0, .28, 67), (.3, .14, 67), (.45, 1.3, 72)))), 2.4, .35),
        "crown": tail(over((0, .8, swell(1.0, 9000, 300)), (1.0, 1, timpani(36, 2.6)), (1.0, .7, crash(3)), *((1.0, .5, brass(m, 2.6, 3, 1.0, .05, .8)) for m in (48, 55, 60, 64, 72)), *((1.0, .4, voices(m, 2.8, "ah", 7, .1, 1.0)) for m in (67, 72, 76)), (1.1, .6, rise)), 3.2, .4),
        "blade": tail(over((0, .9, steel(1.1, 1800)), (0, .5, high(whoosh(.3, 900, 7000), 600))), 1.0, .25),
        "bow": tail(over((0, .9, band(noise(.5), 260, 900) * (1 + np.sign(sine(np.linspace(18, 44, len(T(.5))), len(T(.5))))) * .5 * shape(len(T(.5)), .3, .05)), (.5, .9, pluck(43, .7, .8, .985)), (.5, .5, whoosh(.25, 900, 6000))), .8, .2),
        "arcane": tail(over(*((.05 * i, .55, bell(m, 1.5, 1.41, 2.6, .8)) for i, m in enumerate((72, 78, 81, 87, 90))), (0, .5, whoosh(.6, 300, 5200, False))), 1.4, .35),
        "shadow": tail(over((0, 1, whoosh(.6, 200, 2400, False)), (.1, .6, voices(56, .9, "oo", 6, .2, .5, .7)), (.55, .6, low(taiko(.8), 200))), 1.2, .3),
        "faith": tail(over(*((0, .5, voices(m, 1.4, "ah", 7, .15, .7)) for m in (60, 67, 72, 76)), (0, .6, bell(72, 2.2, 2.0, 1.2)), (.1, .4, bell(79, 2.0, 2.0, 1.2))), 2.0, .4),
        "slash": tail(blow, .7, .18),
        "vanish": tail(over((0, .9, whoosh(.45, 500, 6000)), (0, .7, low(noise(.6), 700) * fall(len(T(.6)), .14)), (.05, .3, bell(90, .8, 1.41, 2))), .8, .25),
        "stumble": tail(over((0, 1, anvil(420, 1.2)), (0, .9, taiko(.8)), (.12, .7, steel(1.0, 1300)), (.3, .5, anvil(560, .6)), (.42, .35, anvil(610, .5))), 1.4, .28),
        "arrows": tail(over(*((.045 * i + .01 * rng.random(), .8 - .06 * i, over((0, .6, pluck(50 + int(rng.integers(0, 5)), .25, .8, .97)), (0, .8, high(whoosh(.2, 1200, 7500), 900)))) for i in range(7))), .7, .18),
        "spell": tail(over((0, .9, zap(.5, 1500, 160)), (0, .6, bell(78, 1.2, 1.41, 3)), (.04, .5, bell(85, 1.0, 1.41, 3)), (0, .6, taiko(.55))), 1.1, .28),
        "broken": tail(over((0, .9, high(noise(.9), 2800) * fall(len(T(.9)), .14)), *((.03 * i, .5, bell(m, 1.2, 3.5, 2)) for i, m in enumerate((88, 91, 83, 79, 76))), (0, .8, taiko(.75))), 1.6, .3),
        "verse": tail(over(*((t, .6, over((0, .7, voices(m, d, "oh", 6, .06, .25)), (0, .5, voices(m - 12, d, "oh", 6, .06, .25)))) for t, d, m in ((0, .5, 67), (.5, .28, 68), (.78, .9, 67))), (0, .5, harp(48, 2))), 2.0, .4),
        "memory": tail(over((0, .6, bell(79, .8, 2.0, 1.2)[::-1].copy()), (0, .6, whoosh(.8, 250, 3200, False)), (.78, .7, harp(67, 1.4)), (.78, .5, steel(.7, 1500))), 1.4, .35),
        "light": tail(over((0, .9, rise), (0, .4, voices(76, 1.0, "ah", 5, .1, .6))), 1.6, .4),
        "noon": tail(over(*((0, .5, voices(m, 1.2, "ah", 6, .5, .5)) for m in (72, 79)), (0, .4, swell(1.0, 9000, 2000)), (.95, .8, bell(84, 2.0, 2.0, 1.4)), (.95, .5, crash(1.6))), 1.8, .35),
    }
