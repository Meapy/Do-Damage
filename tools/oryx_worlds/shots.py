"""What's thrown in the three worlds: each kind of shot drawn afresh at twice the detail, the size and shape it was, in
its family's colours: hot in the middle, a deep edge round it that shows on any floor. The Sanctuary's kinds (Spear,
Bash, Wave, Big Ball ...) serve the Inferno and the Elysium too."""
import math

import numpy as np
from PIL import Image
from scipy import ndimage

from elder.drawn.lift import CLEAR, rgb

# heart, bright, body, deep, edge
RAMPS = {
    "White": ("#ffffff", "#ffffff", "#d8d4ff", "#8c80e8", "#3c3490"),
    "Exalted": ("#ffffff", "#fffbd0", "#ffe860", "#f0a020", "#8c4408"),
    "Black": ("#e4f4ff", "#8ca8bc", "#4c6070", "#222c3a", "#07090f"),
    "Red": ("#ffffff", "#fff0a8", "#ffb040", "#f04c14", "#840c08"),
    "Blue": ("#ffffff", "#c0f0ff", "#58b8ff", "#2060f0", "#0c1c88"),
    "Green": ("#ffffff", "#ecffa0", "#a4f030", "#3cac18", "#0c4c10"),
    "Purple": ("#ffffff", "#f4b0ff", "#d040f0", "#7c14c0", "#300860"),
    # the Inferno's fire, and the Elysium's: sun, sky, pearl and amethyst
    "Hell": ("#fffbe0", "#ffe070", "#ff9a20", "#e03c08", "#5c0808"),
    "Sun": ("#ffffff", "#fff8c0", "#ffd848", "#d88c10", "#5c3004"),
    "Azure": ("#ffffff", "#d8fbff", "#6cd8ff", "#1c74e0", "#0a2070"),
    "Pearl": ("#ffffff", "#ffffff", "#c8d4ff", "#6c74d0", "#282460"),
    "Amethyst": ("#ffffff", "#f8dcff", "#d08cff", "#7c30d0", "#2c0c68"),
    "Blood": ("#ffffff", "#ffd8c0", "#ff6450", "#c01830", "#480414"),
    "Blaze": ("#ffffff", "#fffde0", "#ffe88c", "#f0842c", "#6c1408"),
    "Ash": ("#ffffff", "#fff2e0", "#e4bca0", "#985c4c", "#341416"),
    "Cinder": ("#fff0a0", "#ff9430", "#8c3018", "#3c1614", "#100607"),
    "Dread": ("#ffd0c0", "#ff3838", "#7c0c18", "#241420", "#08060a"),
}
# the shots with names of their own -> (kind, ramp)
NAMED = {
    "Infernal Flame": ("Flame", "Hell"), "Hellfire Bolt": ("Spear", "Hell"), "Hellfire Star": ("Mote", "Hell"),
    "Inferno Bolt": ("Bolt", "Hell"), "Inferno Cinder Spinner": ("Cross", "Cinder"), "Inferno Ash Spinner": ("Cross", "Ash"),
    "Inferno Shield": ("Bash", "Ash"), "Inferno Ball": ("Ball", "Blaze"), "Inferno Ball Blast": ("Flame", "Blaze"),
    "Inferno Bubble": ("Bubble", "Blaze"), "Inferno Bullet": ("Bullet", "Blaze"), "Inferno White Flame": ("Flame", "Ash"),
    "Inferno Stunner": ("Stunner", "Blaze"), "Inferno Superblast": ("Superblast", "Blaze"), "Inferno Slash": ("Crescent", "Blaze"),
    "Inferno Swipe": ("Stab", "Blaze"), "Inferno Brand": ("Slash", "Hell"), "Inferno Shuriken": ("Shuriken", "Hell"),
    "Inferno Brimstone": ("Dart", "Hell"), "Knight DoomB": ("Spear", "Dread"),
    "Sunfire Missile": ("Missile", "Sun"), "Azure Lance": ("Bolt", "Pearl"), "Halo Wheel": ("Wheel", "Amethyst"),
    "Gilded Stake": ("Stake", "Sun"), "Radiant Stake": ("Stake", "Pearl"), "Radiant Beam": ("Beam", "Azure"),
    "Holy Orb": ("Magic", "Pearl"), "Holy Wave": ("Wave", "Azure"), "Sun Shockwave": ("Shockwave", "Sun"),
    "Divine Spear": ("Spear", "Sun"), "Stilling Mote": ("Mote", "Azure"), "Wounding Mote": ("Mote", "Sun"),
    "Swift Mote": ("Mote", "Pearl"), "Blighting Mote": ("Mote", "Amethyst"), "Bleeding Ray": ("Bolt", "Sun"),
    "Blighting Ray": ("Bolt", "Amethyst"), "Breaking Ray": ("Bolt", "Azure"), "Seraph Shockwave": ("Big Shockwave", "Azure"),
    "Divine Spike": ("Dart", "Sun"), "Celestial Bolt": ("Big Bolt", "Amethyst"),
}
ANGLED = {"Spear", "Missile", "Blast", "Bash", "Bolt", "Slash", "Stab", "Beam", "Stake", "Glaive", "Shockwave", "Big Bolt",
          "Big Shockwave", "Flame", "Superblast", "Crescent"}
S = 6                       # points across a pixel


def grid(n, turn):
    """Where each point is in the shot's own terms: x along the way it flies, y across it, 1 half its picture."""
    a = (np.arange(n * S) + .5) / (n * S) * 2 - 1
    x, y = np.meshgrid(a, a)
    if turn:                # its picture lies up to the right
        c = math.sqrt(.5)
        x, y = (x - y) * c, (x + y) * c
    return x, y


def poly(x, y, pts):
    """Inside a shape given by its upper half, from nose to tail (its lower half is the same)."""
    pts = pts + [(a, -b) for a, b in pts[::-1]]
    inside = np.zeros(x.shape, bool)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:] + pts[:1]):
        if y0 == y1:
            continue
        hit = ((y0 > y) != (y1 > y)) & (x < (x1 - x0) * (y - y0) / (y1 - y0) + x0)
        inside ^= hit
    return inside


def crescent(x, y, cx, r, thick, reach):
    """A bow of light flying right: `thick` at its middle, to nothing at its horns."""
    d, a = np.hypot(x - cx, y), np.abs(np.arctan2(y, x - cx))
    t = np.clip(1 - (a / reach) ** 2, 0, 1)
    return (d <= r) & (d >= r - thick * t) & (a < reach)


def comet(x, y, k, half, nose=.9, tail=-1.0, tongues=3):
    """A round head and a tail that comes apart into tongues of fire."""
    c = nose - half
    m = (np.hypot(x - c, y) <= half) & (x >= c) | poly(x, y, [(nose, 0), (c, half), (c - half * .9, half * .72), (c - half * 1.5, 0)])
    for j in range(tongues):
        at = (j - (tongues - 1) / 2) / max(1, tongues / 2)
        long = (c - tail) * (1 - .3 * abs(at)) * (.9 + .1 * math.sin(k * 2.1 + j * 2.6))
        t = np.clip((c - x) / long, 0, 1)
        mid = at * half * (1 - .25 * t) + .07 * np.sin(t * 5 + k * 2.1 + j)
        m |= (x <= c) & (np.abs(y - mid) <= half * 1.45 / tongues * (1 - t) ** .65) & (t < 1)
    return m


def swirl(x, y, arms, r0, r1, wide, bend):
    """Arms bent round the middle."""
    r, a = np.hypot(x, y), np.arctan2(y, x)
    w = np.cos(arms * (a - bend * r))
    return (r <= r1) & ((r <= r0) | (w > 1 - wide * (1.25 - r / r1)))


def ring(x, y, r0, r1):
    r = np.hypot(x, y)
    return (r <= r1) & (r >= r0)


def teeth(x, y, r0, r1, n, wide=.5, slant=0.0):
    r, a = np.hypot(x, y), np.arctan2(y, x)
    return (r >= r0) & (r <= r1) & (np.cos(n * (a - slant * (r - r0))) > 1 - 2 * wide)


def shape(kind, x, y, k):
    """(what's there, what of it is dark)."""
    r = np.hypot(x, y)
    if kind == "Spear":
        return poly(x, y, [(1.2, 0), (.62, .3), (.2, .4), (.32, .16), (-.5, .13), (-.9, .3), (-.78, .08), (-1.15, 0)]), poly(x, y, [(.62, 0), (.36, .08), (-.4, .0)])
    if kind == "Missile":
        return poly(x, y, [(1.15, 0), (.7, .2), (.1, .24), (-.35, .72), (-.72, .8), (-.42, .26), (-.8, .2), (-1.0, 0)]), poly(x, y, [(-.35, 0), (-.5, .1), (-.75, 0)])
    if kind == "Blast":
        return crescent(x, y, -.1, 1.0, .5, 1.25) | (np.hypot(x + .08, y) < .32) | ((np.abs(y) < .12) & (x > -1.0) & (x < -.3)) | (np.hypot(x + .62, np.abs(y) - .5) < .15), None
    if kind == "Bash":
        out = poly(x, y, [(1.1, 0), (.5, .72), (-.35, .62), (-.75, .28), (-.75, 0)])
        return out & ~poly(x, y, [(.55, 0), (.22, .34), (-.2, .3), (-.38, 0)]) | ((np.abs(y) < .1) & (x < -.7) & (x > -1.1)), None
    if kind == "Bolt":
        return poly(x, y, [(1.15, 0), (.85, .3), (-.6, .3), (-.8, .16), (-1.15, .0)]), (np.abs(((x - np.abs(y) * .7) * 2.2 + 9.2) % 1 - .5) < .17) & (x < .6) & (x > -.8) & (np.abs(y) < .22)
    if kind == "Slash":
        a = poly(x, y, [(1.15, 0), (.6, .14), (-.7, .12), (-1.1, 0)])
        return a | poly(x + .12, np.abs(y) - .46, [(.95, 0), (.4, .12), (-.5, .1), (-.85, 0)]), None
    if kind == "Stab":
        return poly(x, y, [(1.0, 0), (.6, .26), (-.45, .26), (-.6, .12), (-.95, .06), (-1.0, 0)]), (np.abs(y) < .07) & (x < .45) & (x > -.4)
    if kind == "Beam":
        return poly(x, y, [(.95, 0), (.75, .22), (.5, .3), (-.5, .3), (-.75, .2), (-.95, 0)]), None
    if kind == "Stake":
        return poly(x, y, [(1.15, 0), (.72, .22), (.05, .66), (-.2, .64), (.3, .14), (-.6, .1), (-1.0, 0)]), None
    if kind == "Glaive":
        return poly(x, y, [(1.1, 0), (.62, .34), (-.1, .92), (-.45, .95), (-.05, .5), (.18, 0)]) | (np.hypot(x + .12, y) < .13) | (np.hypot(x + .5, y) < .11), None
    if kind == "Shockwave":
        return np.logical_or.reduce([crescent(x, y, -1.25 + .55 * j, 1.05 + .1 * j, .2, .82) for j in range(3)]), None
    if kind == "Wave":
        return crescent(x, y, -.12, 1.1, .56, 1.75), None
    if kind == "Wheel":
        return ring(x, y, .42, .8) | teeth(x, y, .7, 1.0, 4, .26, 1.6), teeth(x, y, .5, .72, 4, .3, 1.2)
    if kind == "Spinner":
        return ring(x, y, .66, 1.0) & ~teeth(x, y, .8, 1.1, 4, .06) | swirl(x, y, 4, .2, .8, .55, 2.0), None
    if kind == "Star":
        return swirl(x, y, 5, .3, 1.0, .85, 1.9), r < .14
    if kind == "Magic":
        return (r <= .72) | swirl(x, y, 2, 0, 1.0, .5, 2.4) & (r > .5), swirl(x, y, 1, 0, .6, .35, 5) & (r > .2)
    if kind == "Mote":
        return (np.abs(x) ** .62 + np.abs(y) ** .62 < .74) | (r < .27), None
    if kind == "Ball":
        return r <= .92, None
    if kind == "Bubble":
        return r <= .68, (r > .3) & (r < .46)
    if kind == "Bullet":
        return r <= .92, (r > .5) & (r < .68)
    if kind == "Crescent":
        return crescent(x, y, -.25, 1.05, .42, 1.25), None
    if kind == "Cross":                             # four blades, each hooked the way it turns
        return swirl(x, y, 4, .26, 1.12, .52, .75), r < .1
    if kind == "Stunner":
        u, v = (x - y) * .7071, (x + y) * .7071
        return (np.abs(u) ** .55 + np.abs(v) ** .55 < 1.12) | (r < .42), ring(x, y, .3, .4)
    if kind == "Shuriken":
        return teeth(x, y, .3, 1.15, 4, .16, .9) | ring(x, y, .26, .5), None
    # the big ones
    if kind == "Big Bolt":
        return poly(x, y, [(1.12, 0), (.62, .42), (-.05, .98), (-.24, .96), (.12, .4), (-.2, .24), (-.7, .1), (-1.1, 0)]), poly(x, y, [(.62, 0), (.3, .16), (-.3, .05), (-.6, 0)])
    if kind == "Big Shockwave":
        return np.logical_or.reduce([crescent(x, y, -1.35 + .52 * j, 1.1 + .12 * j, .17, .84) for j in range(4)]), None
    if kind in COMETS:
        return comet(x, y, k, *COMETS[kind]), None
    if kind == "Big Wave":
        return crescent(x, y, -.1, 1.0, .3, 2.05) | crescent(x, y, -.28, .84, .08, 1.5), None
    if kind == "Big Bash":
        return ((x > .3) & (np.hypot(x - .3, y) <= .6) & (np.hypot(x - .12, y) >= .42)) | ((x <= .3) & (np.abs(y) <= .6) & (np.abs(y) >= .42 + (.3 - x) * .1) & (x > -.75 + .1 * np.sin(k * 2 + y * 6))) | ((np.abs(y) < .07) & (x < .3) & (x > -.45)), None
    if kind == "Big Spear":
        return ((x > .3) & (np.hypot((x - .3) / 1.7, y) <= .34) & (np.hypot((x - .16) / 1.7, y) >= .2)) | ((x <= .3) & (np.abs(y) <= .34) & (np.abs(y) >= .2 + (.3 - x) * .1) & (x > -.6)), None
    if kind == "Big Ball":
        return ring(x, y, .72, .9) | teeth(x, y, .85, 1.0, 12, .4) | ring(x, y, .36, .52) | teeth(x, y, .48, .75, 6, .12, 2.0) | (r < .2), None
    if kind == "Big Wheel":
        return ring(x, y, .5, .78) | teeth(x, y, .7, 1.0, 8, .3, 1.4), teeth(x, y, .56, .72, 4, .4)
    if kind == "Big Spinner":
        return ring(x, y, .84, 1.0) | swirl(x, y, 6, .24, .9, .5, 2.2), r < .12
    if kind == "Big Star":
        return swirl(x, y, 4, .24, 1.0, .62, 1.5), r < .11
    if kind == "Big Disk":
        return ring(x, y, .82, 1.0) | ((np.abs(x) ** .6 + np.abs(y) ** .6) < .92) | ring(x, y, .3, .38), r < .1
    raise KeyError(kind)


# a comet's half width, where its nose is, how far back its tail goes, into how many tongues
COMETS = {"Big Missile": (.4, .82, -1.0, 3), "Big Blast": (.62, .92, -1.0, 5), "Big Spike": (.25, .9, -.9, 2),
          "Flame": (.46, 1.0, -1.25, 3), "Dart": (.24, .7, -.8, 2), "Superblast": (.44, .95, -1.2, 3)}
MOVING = {"Big Bash", *COMETS}


def draw(kind, ramp, n, k=0):
    """One of them, `n` pixels square."""
    ramp = [rgb(c) for c in (RAMPS[ramp] if isinstance(ramp, str) else ramp)]
    x, y = grid(n, kind in ANGLED)
    m, dark = shape(kind, x, y, k)

    def down(a):
        return a.reshape(n, S, n, S).mean((1, 3))
    full = down(m)
    on = full >= .46
    dk = down(dark & m) > .5 if dark is not None else np.zeros_like(on)
    far = ndimage.distance_transform_edt(np.pad(on, 1))[1:-1, 1:-1]
    # thickness about each pixel: a thin line is bright too
    big = ndimage.maximum_filter(far, size=5)
    lead = down(x)                                  # hotter toward its nose
    spins = not (kind in ANGLED or kind in MOVING or kind in ("Wave", "Big Wave", "Big Spear"))
    out = Image.new("RGBA", (n, n), CLEAR)
    for j in range(n):
        for i in range(n):
            if not on[j, i]:
                continue
            q = far[j, i] / max(1.0, big[j, i])
            if big[j, i] < 1.5:                     # a line one or two wide: all light
                t = 1.6
            else:
                t = 3.6 - 3.5 * max(0, (far[j, i] - 1) / max(1.0, big[j, i] - 1)) if far[j, i] > 1 else 3.4
                t -= .5 * (q >= 1)
            t -= ((-(i + j) / n + 1) if spins else lead[j, i]) * .8
            if dk[j, i]:
                t = 3.6
            c = ramp[max(0, min(4, int(round(t))))]
            out.putpixel((i, j), c + (255,))
    edge = ndimage.binary_dilation(on, structure=np.ones((3, 3)) if n > 16 else None) & ~on
    for j, i in zip(*np.nonzero(edge)):
        out.putpixel((int(i), int(j)), ramp[4] + (255,))
    return out


def of(name):
    """An "O3 Exalted Big Ball MRot" as (kind, ramp), or None if it isn't one drawn here (the lasers and battleaxes)."""
    if name in NAMED:
        return NAMED[name]
    words = [w for w in name.split() if w not in ("O3", "FRot", "MRot", "NRot", "SRot")]
    if len(words) < 2 or words[0] not in RAMPS:
        return None
    kind = " ".join(words[1:])
    try:
        shape(kind, np.zeros((1, 1)), np.zeros((1, 1)), 0)
    except KeyError:
        return None
    return kind, words[0]
