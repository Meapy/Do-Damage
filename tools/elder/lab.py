#!/usr/bin/env python3
"""What the Elder Mad Lab has that's no redrawn sprite: the textures of its 3D models (Tesla Coils, gas
emitters, turrets), its work lamps, its portal and key, and the gas that floods Dr Terrible's room. Draws ElderLab8x8.png and ElderLab16x16.png and
points the models in ElderObjects.xml at them, in both copies.

    python tools/elder/lab.py

tools/make_elder.py calls `apply()` when it has written its files. The portal, the key, the lamp
(CustomObjects.xml) and the gas (CustomGrounds.xml) name their cells themselves. A model's texture keeps the places its model takes its faces
from: the stock texture's own, in the Elder lab's colours."""
import math
import os
import random
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder import looks  # noqa: E402
from elder.monsters import own  # noqa: E402

SMALL, BIG = "elderLab8x8", "elderLab16x16"
# {the object: (its sheet, its cell)}
MODELS = {
    "Elder Tesla Coil": (BIG, 0),
    **{"Elder Red Gas Spawner " + k: (BIG, 1) for k in ("UL", "UR", "LL", "LR")},
    "Elder Turret Attack": (SMALL, 3),
    "Elder West Automated Defense Turret": (SMALL, 4),
    "Elder East Automated Defense Turret": (SMALL, 4),
}
STEEL = ("0d1014", "171b21", "242a32", "343c46", "4a545f", "66727d")


def rgb(h, a=255):
    return tuple(int(h[k:k + 2], 16) for k in (0, 2, 4)) + (a,)


def shade(ramp, k):
    """A colour along a ramp, k from 0 to 1."""
    k = max(0.0, min(1.0, k)) * (len(ramp) - 1)
    a, b = rgb(ramp[int(k)]), rgb(ramp[min(len(ramp) - 1, int(k) + 1)])
    return tuple(round(x + (y - x) * (k - int(k))) for x, y in zip(a, b))


def light(p):
    return (0.299 * p[0] + 0.587 * p[1] + 0.114 * p[2]) / 255


def picture(rows, key):
    """Rows of letters as a picture; a dot is empty."""
    im = Image.new("RGBA", (len(rows[0]), len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c != ".":
                im.putpixel((x, y), rgb(key[c]))
    return im


def coil():
    """Blackened steel with a worn copper band, and its bulb's current white hot at the heart."""
    im = own("lofiObjBig", 0x32)
    arc = ("1c3f7a", "2f7fd6", "7fd4ff", "e9fbff")
    for y in range(16):
        for x in range(16):
            p = im.getpixel((x, y))
            if y >= 8:
                c = shade(STEEL, .35)
            elif x < 8:
                c = rgb(("8a5a2c", "a8743a")[x % 2]) if y == 5 else shade(STEEL, light(p) * 1.5)
            else:
                # the stock bulb is darkest at its heart: the other way round here
                c = shade(arc, 1.15 - (light(p) - .62) * 2.6)
            im.putpixel((x, y), c)
    return im


def emitter():
    """The same vent in dark steel, the gas glowing red behind its slats."""
    im = own("lofiObjBig", 0x3e)
    for y in range(16):
        for x in range(16):
            p = im.getpixel((x, y))
            if not p[3]:
                continue
            c = shade(STEEL, light(p) * 1.45)
            if light(p) < .2:
                c = rgb("d8361f" if 11 <= x <= 13 else "8e1a14")
            elif x < 8 and 11 <= y <= 12 and 3 <= x <= 4:
                c = rgb("b32a1b")       # the hole on top
            im.putpixel((x, y), c)
    return im


def turret(index, swap):
    im = own("lofiObj3", index)
    for y in range(8):
        for x in range(8):
            p = im.getpixel((x, y))
            h = "%02x%02x%02x" % p[:3]
            im.putpixel((x, y), rgb(swap[h]))
    return im


LAMP = {"o": STEEL[0], "s": STEEL[2], "l": STEEL[4], "h": STEEL[5], "y": "7a4a12"}


def lamp(glow):
    """A caged work light on a tripod."""
    return picture([
        "................",
        ".....oooooo.....",
        "....ohllllso....",
        "....osssssso....",
        "....oaobboao....",
        "....obocwobo....",
        "....obowcobo....",
        "....oaobboao....",
        "....osssssso....",
        ".....ooooos.....",
        ".......lo.......",
        ".......lo.......",
        "......slso......",
        ".....sololo.....",
        "....so.lo.so....",
        "...oo..oo..oo...",
    ], {**LAMP, **glow})


def lamps():
    dim, mid, full = ("a85a12", "e08a1e", "ffc04a", "fff0c0"), ("b8661a", "f0a02c", "ffd060", "fff6d8"), ("c87420", "ffb23c", "ffde80", "ffffff")
    return [lamp(dict(zip("abcw", g))) for g in (mid, full, dim)]


PORTAL = {"p": STEEL[4], "q": STEEL[2], "r": STEEL[1], "g": "2fd63a", "d": "17812a", "e": "0f4a1c", "k": "050805", "f": "0a1c0c",
          "z": "d8ff5a"}


def portals():
    """The Mad Lab's own arch, its current gone green."""
    still = ["........", "p..gg..p", "q.gddg.q", "qgdkkdgq", "qdkkfkdq", "rdkfkkdr", "rekkfker", "rekfkker"]
    sparks = ["z.zz.z.z", "pz.gz.zp", "q.gddg.q", "qgdkkdgq", "qdkfkkdq", "rdkkfkdr", "rekfkker", "rekkfker"]
    return [picture(still, PORTAL), picture(sparks, PORTAL)]


def key():
    """The Lab Key, of black steel with a green lamp in it."""
    return picture(["...slh..", "..slllh.", "..gfels.", "...oo2..", "....b...", "..bbb...", "....c...", "..ccc..."],
                   {**LAMP, "2": STEEL[1], "g": "8cff5a", "f": "2fd63a", "e": "17812a", "b": "8b97a3", "c": "66727d"})


def warned(seed):
    """The lab's floor under red warning lights, striped."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (16, 16))
    for y in range(16):
        for x in range(16):
            c = "7a2220" if (x + y) % 8 < 4 else "42161a"
            if x == 15 or y == 15:
                c = "2a0f13"
            elif rnd.random() < .05:
                c = "a03428"
            im.putpixel((x, y), rgb(c))
    return im


def gas(seed):
    """Gas rolling over it in soft banks: every one's edges are the same, so they run into one another."""
    im = Image.new("RGBA", (16, 16))
    ramp = ("7a1a32", "982640", "b2344c", "ca4c5e")
    for y in range(16):
        for x in range(16):
            a, b = 2 * math.pi * x / 16, 2 * math.pi * y / 16
            inner = math.sin(math.pi * (x + .5) / 16) * math.sin(math.pi * (y + .5) / 16)
            k = .45 + .22 * math.sin(a + 1.3 * math.sin(b)) + .13 * math.cos(b) + .3 * inner * math.sin(a - b + seed)
            im.putpixel((x, y), rgb(ramp[max(0, min(3, int(k * 4)))]))
    return im


# the Terrible Coil's turret (Turret.cs; the client turns its head, whose barrel points right)
TURRET = {"k": "10141c", "d": "242c3a", "m": "46546a", "l": "7c8ea6", "b": "1c4f8c", "c": "3f9fe0", "e": "9fe4ff", "w": "ffffff", "r": "d8402c"}
TURRET_BODY = """
................
................
................
................
................
.....kkkkkk.....
....kllllllk....
....kmmmmmmk....
.....kbccbk.....
.....kddddk.....
.....kbccbk.....
....kddddddk....
...kmkkddkkmk...
..kmk.kmmk.kmk..
.kmk..kddk..kmk.
.kk...kkkk...kk.
""".split()
TURRET_HEAD = """
................
................
................
....kkkkk.......
...kmmmmmk......
..kmlcbclmkkk...
..klceeecdcdck..
.krmbewebdcdcek.
.krmbewebdcdcek.
..klceeecdcdck..
..kmlcbclmkkk...
...kmmmmmk......
....kkkkk.......
................
................
................
""".split()


def coil_turret(rows):
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        assert len(row) == 16, (y, row)
        for x, ch in enumerate(row):
            if ch != ".":
                im.putpixel((x, y), rgb(TURRET[ch]))
    return im


def draw():
    small = [*portals(), key(),
             turret(0x1a9, {"182029": STEEL[0], "1e2833": STEEL[1], "273342": STEEL[2], "fa6e00": "ffb03a", "f03700": "ff4a10"}),
             turret(0x1aa, {"506884": STEEL[3], "38495e": STEEL[1], "1c0e0a": "0a0605", "2b1513": "1c0b09", "d1860a": "c06a10",
                            "a36909": "7a4a12", "d11a00": "ff3a1a"})]
    big = [coil(), emitter(), *lamps(), warned(1), warned(2), gas(0), gas(2.1), gas(4.2),
           coil_turret(TURRET_BODY), coil_turret(TURRET_HEAD)]
    for name, cells, side in ((SMALL, small, 8), (BIG, big, 16)):
        im = Image.new("RGBA", (128, side * -(-len(cells) * side // 128)), (0, 0, 0, 0))
        for k, c in enumerate(cells):
            im.paste(c, (k * side % 128, k * side // 128 * side))
        im.save(os.path.join(looks.IMAGES, name[0].upper() + name[1:] + ".png"))


def apply():
    """Points the lab's models at their textures, in both copies of ElderObjects.xml."""
    for d in looks.XML_DIRS:
        path = os.path.join(d, "ElderObjects.xml")
        with open(path, encoding="utf-8", newline="") as f:
            text = f.read()
        for name, (sheet, cell) in MODELS.items():
            text, n = re.subn(r'(<Object type="\w+" id="%s">.*?<Texture>\s*<File>)\w+(</File>\s*<Index>)\w+' % re.escape(name),
                              r"\g<1>%s\g<2>0x%02x" % (sheet, cell), text, count=1, flags=re.S)
            if not n:
                raise SystemExit("no such model: " + name)
        with open(path, "w", encoding="utf-8", newline="") as f:
            f.write(text)


if __name__ == "__main__":
    draw()
    apply()
