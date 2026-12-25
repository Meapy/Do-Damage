#!/usr/bin/env python3
"""The Elder dungeons' shots: draws tools/elder/drawn/shots.py, each with the wake and the flying bits
drawn/charge.py gives it, into ElderShots48x48.png (three frames each), writes them as objects into ElderShots.xml, and has the Elder monsters fire them in place of the stock shots,
in both copies of each file. A Necromantic boss (Empowered ...) fires the raised version of the same shot.

    python tools/elder/shots.py            draw, write, and point the monsters at them
    python tools/elder/shots.py --xml      only point the monsters at them

tools/make_elder.py and tools/build_resurrection.py call `apply()` when they've written their files, which
start from the stock shots. dungeons.json says which dungeon a monster is of; drawn/shots.py what each stock
shot is there (one it doesn't name stops the build). What a shot does stays as it is: only its look changes,
and a size of its own where it had none, since it would be drawn at its shooter's."""
import argparse
import json
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

from PIL import Image  # noqa: E402

from elder.looks import IMAGES, XML_DIRS  # noqa: E402

FILES = ("DoomedRealms.xml", "ElderObjects.xml", "Resurrection.xml", "ElderHeroic.xml", "ManorVault.xml")
SHEET, CELL, OUT = "elderShots48x48", 48, "ElderShots.xml"
TYPES, FIRST_TYPE = os.path.join(HERE, "shot_types.json"), 0xD801
COLS = 36
# shots nobody sees, and the bolts and pools every raised boss of any dungeon has
KEEP = {"Invisible", "Necromantic Soul Bolt"}
SMALLEST, LARGEST = 80, 200


def dungeons():
    with open(os.path.join(HERE, "dungeons.json"), encoding="utf-8") as f:
        return {m: theme for theme, monsters in json.load(f).items() for m in monsters}


def theme_shot(theme, stock):
    from elder.drawn import shots
    spec = shots.THEMES[theme].get(stock)
    if not spec:
        raise SystemExit("the %s's %s has no look (tools/elder/drawn/shots.py)" % (theme, stock))
    return spec


def oid(name, dead):
    return ("Raised Shot: " if dead else "Elder Shot: ") + name


def objects_of(path):
    with open(path, encoding="utf-8", newline="") as f:
        text = f.read()
    return text, re.finditer(r'<Object type="(\w+)" id="([^"]+)"[^>]*>.*?</Object>', text, re.S)


def text_of(block, tag, default=None):
    m = re.search(r"<%s>([^<]*)</%s>" % (tag, tag), re.sub(r"<Projectile\b.*?</Projectile>", "", block, flags=re.S))
    return m.group(1) if m else default


def new_id(theme, dead, now):
    """What a monster of `theme` fires in place of `now`, a stock shot or one given it before."""
    now = now.replace("&apos;", "'")
    if now in KEEP:
        return None
    m = re.match(r"(?:Elder|Raised) Shot: (.*)", now)
    return oid(m.group(1) if m else theme_shot(theme, now)[0], dead)


def patch(block, monster, theme):
    dead = monster.startswith("Empowered ")
    size = int(text_of(block, "Size") or text_of(block, "MinSize") or 100)

    def one(m):
        shot = m.group(0)
        now = re.search(r"<ObjectId>([^<]*)</ObjectId>", shot).group(1)
        new = new_id(theme, dead, now)
        if not new:
            return shot
        first = not re.match(r"(Elder|Raised) Shot: ", now)
        shot = shot.replace("<ObjectId>%s</ObjectId>" % now, "<ObjectId>%s</ObjectId>" % new)
        own = re.search(r"<Size>(\d+)</Size>", shot)
        if not first:
            return shot
        if own:
            # these fill their picture, where most stock shots took up half of theirs
            return shot.replace(own.group(0), "<Size>%d</Size>" % max(SMALLEST, int(own.group(1))))
        return re.sub(r"(\s*)(<ObjectId>[^<]*</ObjectId>)", lambda q: "%s%s%s<Size>%d</Size>" % (q.group(1), q.group(2), q.group(1), max(SMALLEST, min(LARGEST, round(size * .85 / 5) * 5))), shot, count=1)
    return re.sub(r"<Projectile\b[^>]*>.*?</Projectile>", one, block, flags=re.S)


def apply(files=FILES):
    of = dungeons()
    n = 0
    for d in XML_DIRS:
        for name in files:
            path = os.path.join(d, name)
            text, found = objects_of(path)
            out, at = [], 0
            for m in found:
                monster = m.group(2)
                theme = of.get(re.sub("^Empowered ", "", monster))
                if theme and "<Projectile" in m.group(0):
                    out += [text[at:m.start()], patch(m.group(0), monster, theme)]
                    at = m.end()
                    n += 1
            new = soul_bolt("".join(out) + text[at:])
            if new != text:
                with open(path, "w", encoding="utf-8", newline="") as f:
                    f.write(new)
    return n // 2


def fired():
    """Every shot the dungeons' monsters fire: {(theme, stock or given name, raised)}."""
    of, out = dungeons(), set()
    for name in FILES:
        for m in objects_of(os.path.join(XML_DIRS[0], name))[1]:
            theme = of.get(re.sub("^Empowered ", "", m.group(2)))
            if theme:
                for now in re.findall(r"<Projectile\b.*?<ObjectId>([^<]*)</ObjectId>", m.group(0), re.S):
                    new = new_id(theme, m.group(2).startswith("Empowered "), now)
                    if new:
                        out.add(new)
    return out


def soul_bolt(text):
    """Every raised boss's own bolt (tools/build_resurrection.py) gets its look here with the rest."""
    return re.sub(r'(<Object type="\w+" id="Necromantic Soul Bolt">\s*<Class>Projectile</Class>).*?(\s*</Object>)',
                  lambda m: m.group(1) + "".join("\n" + a for a in art(0, .08) + extras(*soul_look())) + m.group(2), text, flags=re.S)


def draw_one(job):
    from elder.drawn import shots
    theme, stock, dead, f = job
    from elder.drawn.charge import charge
    body, look = (shots.soul_bolt, shots.soul_bolt_look()) if theme is None else (shots.THEMES[theme][stock][1], shots.look_of(theme, stock))
    img = charge(body(f), f, look)
    return (shots.raised(img) if dead else img).convert("RGBA")


def soul_look():
    from elder.drawn import shots
    return shots.soul_bolt_look(), draw_one((None, None, False, 0))


def extras(look, img):
    """What the client does with a shot besides drawing it: how much of its picture is the shot, the light it
    throws on the floor, and for what burns the sparks it leaves."""
    from elder.drawn.charge import BACK, SHOT, light_of
    colour = "0x%02X%02X%02X" % light_of(img)
    out = ['\t\t<Body w="%d" back="%d" />' % (SHOT, 0 if look.spin else BACK)]
    if look.light:
        out.append('\t\t<Glow size="1.1" strength="%.2f">%s</Glow>' % (look.light, colour))
    if look.sparks:
        out.append('\t\t<ParticleTrail intensity="0.16" lifetimeMS="380">%s</ParticleTrail>' % colour)
    return out


def build():
    from elder.drawn import shots
    want = fired()
    specs = {}
    for theme, m in shots.THEMES.items():
        for stock, spec in m.items():
            for dead in (False, True):
                name = oid(spec[0], dead)
                if name in want:
                    if name in specs and specs[name][3] is not spec[1]:
                        raise SystemExit("two shots are called %s" % name)
                    specs.setdefault(name, (theme, stock, dead, spec[1], spec[2] if len(spec) > 2 else None))
    if want - set(specs):
        raise SystemExit("nobody draws %s" % sorted(want - set(specs)))
    names = sorted(specs)
    jobs = [(None, None, False, f) for f in range(3)] + [specs[n][:3] + (f,) for n in names for f in range(3)]
    with ProcessPoolExecutor() as pool:
        imgs = list(pool.map(draw_one, jobs, chunksize=24))
    sheet = Image.new("RGBA", (COLS * CELL, (len(imgs) + COLS - 1) // COLS * CELL))
    for k, img in enumerate(imgs):
        sheet.paste(img, (k % COLS * CELL, k // COLS * CELL))
    sheet.save(os.path.join(IMAGES, "ElderShots48x48.png"), optimize=True)
    types = json.load(open(TYPES, encoding="utf-8")) if os.path.exists(TYPES) else {}
    used = {int(v, 16) for v in types.values()}
    lines = ['<!-- Generated by tools/elder/shots.py: what the Elder dungeons\' monsters and their Necromantic bosses fire. -->', "<Objects>"]
    for k, name in enumerate(names):
        if name not in types:
            code = next(c for c in range(FIRST_TYPE, 0xE000) if c not in used)
            used.add(code)
            types[name] = "0x%04X" % code
        draw, spin = specs[name][3:]
        lines += ['\t<Object type="%s" id="%s">' % (types[name], name), "\t\t<Class>Projectile</Class>"] + art(3 + 3 * k, getattr(draw, "time", .08))
        if spin:
            lines.append("\t\t<Rotation>%d</Rotation>" % spin)
        theme, stock, dead = specs[name][:3]
        lines += extras(shots.look_of(theme, stock), imgs[3 + 3 * k])
        if getattr(draw, "ghosts", 0):
            lines.append("\t\t<Afterimage>%d</Afterimage>" % draw.ghosts)
        lines.append("\t</Object>")
    with open(TYPES, "w", encoding="utf-8", newline="\n") as f:
        json.dump(types, f, indent=1, sort_keys=True)
        f.write("\n")
    for d in XML_DIRS:
        with open(os.path.join(d, OUT), "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines + ["</Objects>", ""]))
    return len(names)


def art(first, time):
    cell = "<Texture><File>%s</File><Index>%d</Index></Texture>"
    return ["\t\t" + cell % (SHEET, first), '\t\t<Animation prob="1.0">'] + \
        ['\t\t\t<Frame time="%s">%s</Frame>' % (time, cell % (SHEET, first + f)) for f in range(3)] + ["\t\t</Animation>"]


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--xml", action="store_true", help="only point the monsters at the shots as they are")
    if not ap.parse_args().xml:
        print("  %d shots drawn" % build())
    print("  %d monsters given their shots" % apply())


if __name__ == "__main__":
    main()
