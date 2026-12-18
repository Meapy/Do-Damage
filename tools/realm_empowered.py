"""The realm's Empowered events: the shots each event's heart fires when it comes Empowered.

    python tools/realm_empowered.py

Now and then a realm event arrives Empowered (source/WorldServer/core/worlds/
RealmManager.Empowered.cs): its heart, the monster the event is counted by, fights as an Empowered boss
does (core/resurrection/Empowered.cs), with the souls' bolts, phases and Wailing Souls on top of
its own fight and a signature phase of its own. A monster's shots come from its own XML, on the
server and in the client, so every heart carries them all the time, unused until it is Empowered:

- projectiles 90-93, the souls' (as tools/build_resurrection.py gives an Elder boss's Empowered
  form): the soul bolt, a faster smaller one, a heavy slow orb and a quick shard; their damage
  from the heart's own shots (soul_damage);
- projectiles 100 and 101, its own two signature shots (SIGNATURE: its own look, bigger, slower or
  faster), for its signature phase.

This writes them into the hearts in the game's own XML (the server's prod XMLs and the client's
copies), between marks, replacing what's there. Realm 2's event bosses (REALM2) get theirs from tools/build_realm2.py, which calls shots().
"""
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SERVER = os.path.join(ROOT, "source", "Shared", "resources", "xml", "prod")
CLIENT = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets", "prod", "xmls")
# the realm's prod XMLs holding the hearts: the server's file and the client's copy
FILES = [
    (os.path.join(SERVER, "EmbeddedData_EncountersCXML.xml"), os.path.join(CLIENT, "Encounters.xml")),
    (os.path.join(SERVER, "EmbeddedData_mountainTempleObjectCXML.xml"), os.path.join(CLIENT, "mountainTempleObject.xml")),
    (os.path.join(SERVER, "EmbeddedData_epicHiveObjectsCXML.xml"), os.path.join(CLIENT, "epicHiveObjects.xml")),
]

SOUL_BOLT = "Necromantic Soul Bolt"   # tools/build_resurrection.py's
SOUL_ID = 90
SIGNATURE_ID = 100
QUIET = ("Quiet", 1)

# Each event's heart: the monster whose shots give the souls' damage (None: its own) and its two
# signature shots (a projectile object of its own fight's) with their size. Realm 2's are in
# build_realm2.py's MOBS and come through it.
SIGNATURE = {
    "Cube God": (None, ("Dark Blue Magic", 140), ("Blue Bolt", 110)),
    # the Pentaract's heart is the invisible eye at the middle of its five towers
    "Pentaract": ("Pentaract Tower", ("Silver Shield", 150), ("Silver Shield", 100)),
    "Lord of the Lost Lands": (None, ("White Beam", 120), ("Vortex", 160)),
    "Ghost Ship": (None, ("Cannonball", 110), ("Giant Cannonball", 170)),
    "Grand Sphinx": (None, ("Fireball", 130), ("Hellfire", 120)),
    "Hermit God": (None, ("InkBubbles", 120), ("Deep Sea Blast", 150)),
    "Skull Shrine": (None, ("Purple Magic", 130), ("Purple Magic", 90)),
    "Garnet Statue": (None, ("Temple Orange Trident", 130), ("Temple Orange Spin", 110)),
    "Dragon Head": (None, ("Fire Bust Shot", 130), ("Dragon Eye Blast", 150)),
    "shtrs Defense System": (None, ("Fire Spinner", 120), ("Fire Bullet", 110)),
    "EH Event Hive": (None, ("EH Hive Spiral Shot", 130), ("EH Red Ball", 110)),
    "Gilded Thief": (None, ("Golden Coin", 120), ("Gold Blade", 110)),
    "Starborn Colossus": (None, ("Colossal Star", 120), ("Starbound Mote", 110)),
    "Blight Mother": (None, ("GC Purple Mushroom Spore", 130), ("Poison Fireball", 110)),
    "Rime Herald": (None, ("Glacial Lance", 120), ("Hailstone", 130)),
    "Plague Doctor": (None, ("Acid Bubble Large", 120), ("Blood Proj", 110)),
    "Possessed Pumpkin": (None, ("Pumpkin", 130), ("Orange Pumpkin Blast", 110)),
    "Ancient Kaiju": (None, ("Blue Star", 130), ("Blue Power Wave", 120)),
}
REALM2 = ("Gilded Thief", "Starborn Colossus", "Blight Mother", "Rime Herald", "Plague Doctor", "Possessed Pumpkin",
          "Ancient Kaiju")

BEGIN = "<!-- Empowered realm event: the souls' and its signature shots (tools/realm_empowered.py) -->"
END = "<!-- end of the Empowered realm event's shots -->"


def soul_damage(damages):
    """The soul bolt's damage: about the heart's middling shot (as build_resurrection.py's)."""
    dmg = sorted(d for d in damages if d > 0)
    return max(20, int(dmg[len(dmg) // 2] * 0.9)) if dmg else 60


def shots(heart, damages):
    """The heart's Empowered shots: (id, object, speed, damage, size, lifetime ms, effects, multi-hit)."""
    dmg = soul_damage(damages)
    _, (sig0, size0), (sig1, size1) = SIGNATURE[heart]
    return [
        (SOUL_ID, SOUL_BOLT, 55, dmg, 80, 2600, [QUIET], True),
        (SOUL_ID + 1, SOUL_BOLT, 90, round(dmg * 0.7), 65, 1600, [("Slowed", 2), QUIET], False),
        (SOUL_ID + 2, SOUL_BOLT, 28, round(dmg * 1.3), 140, 4200, [QUIET], True),
        (SOUL_ID + 3, SOUL_BOLT, 110, round(dmg * 0.6), 60, 1200, [QUIET], False),
        # the signature shots: a big slow one to weave through, a quick one to dodge
        (SIGNATURE_ID, sig0, 60, dmg, size0, 3600, [], False),
        (SIGNATURE_ID + 1, sig1, 125, round(dmg * 0.8), size1, 1500, [], False),
    ]


def _object(text, oid):
    """The span of <Object ... id="oid"> ... </Object> in the text."""
    m = re.search(r'<Object\b[^>]*\bid="%s"[^>]*>' % re.escape(oid), text)
    if not m:
        raise SystemExit("no object %s" % oid)
    end = text.index("</Object>", m.end())
    return m.start(), end


def _damages(text, oid):
    start, end = _object(text, oid)
    body = text[start:end]
    body = re.sub(re.escape(BEGIN) + r".*?" + re.escape(END), "", body, flags=re.S)
    return [int(d) for d in re.findall(r"<Damage>(\d+)</Damage>", body)]


def _xml(heart, damages, indent, step):
    inner = indent + step
    lines = [indent + BEGIN]
    for pid, obj, speed, damage, size, life, effects, multi in shots(heart, damages):
        lines.append('%s<Projectile id="%d">' % (indent, pid))
        lines.append("%s<ObjectId>%s</ObjectId>" % (inner, obj))
        lines.append("%s<Speed>%d</Speed>" % (inner, speed))
        lines.append("%s<Damage>%d</Damage>" % (inner, damage))
        lines.append("%s<Size>%d</Size>" % (inner, size))
        lines.append("%s<LifetimeMS>%d</LifetimeMS>" % (inner, life))
        for name, secs in effects:
            lines.append('%s<ConditionEffect duration="%s">%s</ConditionEffect>' % (inner, secs, name))
        if multi:
            lines.append("%s<MultiHit/>" % inner)
        lines.append("%s</Projectile>" % indent)
    lines.append(indent + END)
    return lines


def write(text, heart, source):
    """The text with the heart's shots (again), its damage from `source`'s shots."""
    damages = _damages(text, source or heart)
    start, end = _object(text, heart)
    body = text[start:end]
    # the indent of its </Object>, and of its children
    close = re.search(r"\n([ \t]*)$", body)
    outer = close.group(1) if close else ""
    body = re.sub(r"\n[ \t]*" + re.escape(BEGIN) + r".*?" + re.escape(END), "", body, flags=re.S)
    body = body.rstrip(" \t").rstrip("\n")
    indent = re.search(r"\n([ \t]+)<", body).group(1)
    step = indent[len(outer):] if indent.startswith(outer) and len(indent) > len(outer) else "   "
    lines = _xml(heart, damages, indent, step)
    return text[:start] + body + "\n" + "\n".join(lines) + "\n" + outer + text[end:]


def main():
    done = []
    for server, client in FILES:
        for path in (server, client):
            data = open(path, "rb").read()
            try:
                enc, raw = "utf-8", data.decode("utf-8")
            except UnicodeDecodeError:
                enc, raw = "latin-1", data.decode("latin-1")
            nl = "\r\n" if "\r\n" in raw else "\n"
            text = raw.replace("\r\n", "\n")
            here = [h for h in SIGNATURE if h not in REALM2 and re.search(r'\bid="%s"' % re.escape(h), text)]
            for heart in here:
                text = write(text, heart, SIGNATURE[heart][0])
            open(path, "wb").write(text.replace("\n", nl).encode(enc))
            if path == server:
                done += here
    missing = set(SIGNATURE) - set(REALM2) - set(done)
    if missing:
        raise SystemExit("hearts not found: %s" % sorted(missing))
    print("%d hearts carry their Empowered shots (and Realm 2's %d through build_realm2.py)" % (len(done), len(REALM2)))


if __name__ == "__main__":
    main()
