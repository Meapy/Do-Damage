"""The game's own English that the client translates as it shows it: item, monster and place names,
descriptions, quests, and the lines the servers send. (The client's own lines are in
client-rs/app/lang/<code>.json instead, with `tr`.)

    python tools/lang_content.py            # what there is, by kind
    python tools/lang_content.py --missing  # what each language still lacks
    python tools/lang_content.py --prune    # drop lines the game no longer has

The tables are assets/lang/<code>.json, {"names": {...}, "lines": {...}}: English to
the language's own. A line the servers put together has its holes numbered: `$"{name} joined."` is
"{0} joined.", and the client finds which line a finished one was made from (content.rs, `said`). A line a
table lacks is shown in English, so add content first and its translations in the same commit.
"""
import glob
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wiki_data as wd  # noqa: E402

ROOT = wd.ROOT
MENUS = os.path.join(ROOT, "client-rs", "app", "lang")
OUT = os.path.join(ROOT, "assets", "lang")
DATA = os.path.join(ROOT, "source", "Shared", "resources", "data")

# --- C# -------------------------------------------------------------------------------------------
# Code whose text players never see: staff commands, logs, tools.
SKIP_FILES = re.compile(r"[/\\](obj|bin|Tests?|admin|tools)[/\\]|[/\\](redis|database)[/\\]|Migrat|Staff|Dashboard|RSA|F\.E\.R\.A\.L", re.I)
SKIP_CALL = re.compile(r"(Log(ger)?\.\w+|\.(Info|Warn|Error|Debug|Fatal|Trace)|Console\.\w+|new \w*Exception|nameof|Regex(\.\w+)?|Debug\.\w+|Assert|LogError|LogWarning)\s*$")


def tokens(src):
    """(kind, value, start) of C# source: 's' a string as [text, hole, text...], 'p' anything else."""
    out, i, n = [], 0, len(src)
    while i < n:
        c = src[i]
        if src.startswith("//", i):
            j = src.find("\n", i)
            i = n if j < 0 else j
        elif src.startswith("/*", i):
            j = src.find("*/", i)
            i = n if j < 0 else j + 2
        elif c == "'":
            j = i + 1
            while j < n and src[j] != "'":
                j += 2 if src[j] == "\\" else 1
            out.append(("c", src[i + 1:j], i))
            i = j + 1
        elif c == '"' or (c in "$@" and re.match(r'[$@]{1,2}"', src[i:i + 3])):
            m = re.match(r'[$@]*"', src[i:i + 3])
            interp, verb = "$" in m.group(), "@" in m.group()
            j, buf, parts = i + m.end(), "", []
            while j < n:
                d = src[j]
                if d == '"':
                    if verb and src.startswith('""', j):
                        buf += '"'
                        j += 2
                        continue
                    break
                if d == "\\" and not verb:
                    e = src[j + 1]
                    if e == "u":
                        buf += chr(int(src[j + 2:j + 6], 16))
                        j += 6
                    else:
                        buf += {"n": "\n", "t": "\t", "r": ""}.get(e, e)
                        j += 2
                    continue
                if interp and d == "{":
                    if src.startswith("{{", j):
                        buf += "{"
                        j += 2
                        continue
                    depth, k = 1, j + 1
                    while k < n and depth:
                        if src[k] == '"':
                            k += 1
                            while src[k] != '"':
                                k += 2 if src[k] == "\\" else 1
                        elif src[k] in "{(":
                            depth += 1
                        elif src[k] in "})":
                            depth -= 1
                        k += 1
                    parts += [buf, src[j + 1:k - 1]]
                    buf, j = "", k
                    continue
                if interp and src.startswith("}}", j):
                    j += 1
                buf += d
                j += 1
            out.append(("s", parts + [buf], i))
            i = j + 1
        else:
            if not c.isspace():
                m = re.match(r"[A-Za-z_][\w.]*", src[i:i + 200])
                out.append(("p", m.group() if m else c, i))
                i += len(m.group()) if m else 1
            else:
                i += 1
    return out


def choice(hole):
    """What a hole asks and the two strings it chooses between ("n == 1 ? "" : "s""), each as its parts, else None."""
    hole = hole.strip()
    toks = tokens(hole)
    if toks and toks[0][:2] == ("p", "(") and toks[-1][:2] == ("p", ")"):
        toks = toks[1:-1]
    if len(toks) < 5 or [k for k, _, _ in toks[-4:]] != ["p", "s", "p", "s"] or toks[-4][1] != "?" or toks[-2][1] != ":":
        return None
    return "".join(str(v) for _, v, _ in toks[:-4]), [toks[-3][1], toks[-1][1]]


def variants(parts):
    """A line once for each way its choices go: "{0} players online" and "{0} player online"."""
    out = [([parts[0]], {})]  # (so far, what each question was answered: the same one gets the same answer)
    for hole, text in zip(parts[1::2], parts[2::2]):
        asked = choice(hole)
        if asked is None or len(out) > 4:
            out = [(o + [hole, text], said) for o, said in out]
            continue
        ask, ways = asked
        out = [(o[:-1] + [o[-1] + v[0]] + v[1:-1] + [v[-1] + text] if len(v) > 1 else o[:-1] + [o[-1] + v[0] + text], {**said, ask: n})
               for o, said in out for n, w in enumerate(ways) if said.get(ask, n) == n for v in variants(w)]
    return [o for o, _ in out]


def lines_of(src):
    """The player-facing lines of a C# file: each string with what's added to it with +."""
    toks = tokens(src)
    out, done = [], set()
    for at, (kind, val, pos) in enumerate(toks):
        if kind != "s" or at in done:
            continue
        # back over what's added before it
        parts, i = list(val), at
        depth = 0
        lead = False
        j = at - 1
        if j >= 0 and toks[j][:2] == ("p", "+") and (j == 0 or toks[j - 1][:2] != ("p", "+")):
            lead = True
        # forward
        j = at + 1
        done.add(at)
        while j < len(toks) and toks[j][:2] == ("p", "+") and toks[j + 1][:2] != ("p", "="):
            j += 1
            if toks[j][0] == "s":
                parts[-1] += toks[j][1][0]
                parts += toks[j][1][1:]
                done.add(j)
                j += 1
                continue
            depth, first = 0, j
            while j < len(toks):
                k, v, _ = toks[j]
                if k == "p" and v in "([{":
                    depth += 1
                elif k == "p" and v in ")]}":
                    if depth == 0:
                        break
                    depth -= 1
                elif depth == 0 and k == "p" and v in ("+", ",", ";", "?", ":"):
                    break
                j += 1
            hole = src[toks[first][2]:toks[j][2]] if j < len(toks) else ""
            if choice(hole):
                done.update(range(first, j))
            parts += [hole, ""]
        if lead:
            parts = ["", "lead"] + parts
        out.append((pos, parts))
        for h in val[1::2]:  # the words chosen between inside a hole
            if '"' in h and not choice(h):
                out += [(pos, q[1]) for q in lines_of(h)]
    # what it's an argument of, to leave out logs
    kept = []
    for pos, parts in out:
        before = src[max(0, pos - 300):pos]
        depth = 0
        call = ""
        for k in range(len(before) - 1, -1, -1):
            ch = before[k]
            if ch == ")":
                depth += 1
            elif ch == "(":
                if depth == 0:
                    call = before[:k]
                    break
                depth -= 1
            elif ch in ";{}" and depth == 0:
                break
        if SKIP_CALL.search(call.rstrip()):
            continue
        kept.append((pos, parts, call.rstrip()[-40:]))
    return kept


def template(parts):
    text = ""
    for i, p in enumerate(parts):
        text += p if i % 2 == 0 else "{%d}" % (i // 2)
    return text


def server_lines():
    found = {}
    for path in sorted(glob.glob(os.path.join(ROOT, "source", "**", "*.cs"), recursive=True)):
        if SKIP_FILES.search(os.path.relpath(path, ROOT)):
            continue
        with open(path, encoding="utf-8-sig") as f:
            src = f.read()
        for pos, parts, call in lines_of(src):
            for t in map(template, variants(parts)):
                found.setdefault(t, []).append((os.path.relpath(path, ROOT).replace(os.sep, "/"), src.count("\n", 0, pos) + 1, call))
    return found



# Arguments that are never shown: states, objects and tiles to find, logs' halves.
NOT_SHOWN = re.compile(r"(State|\w*Transition|Log|LogTickError|problems\.Add|EntityNotExists\w*|\w+\.(StartsWith|Contains|EndsWith|Split|IndexOf|Equals)|PlaceMap\w*|"
                       r"Spawn|HealGroup|Order|Ground|GroundTransform|Shield|Pause|Cultist|Tribesman|_tile|Tile|RealmEventGrounds|Client\.Disconnect|client\.Disconnect|E|Elder|"
                       r"Look|_c\.\w+|Wander|Follow|Protect|Reproduce|Swarm|Orbit|ItemLoot|DropPortalOnDeath|TransformOnDeath|ChangeMusic|PlaySound|"
                       r"SweepingArms|GuardianAttacks|\w*Cyclone|LavaRing|LavaVeins|TossObject|SafeIsland|GuestsGone|MwClearTiles|Summit\.Paint|NestFire\.Make|Check|Rewards|"
                       r"\.GetBytes|DebuggerDisplay|IdTo\w+\.TryGetValue|DoomedWorlds\.GiveFame|GenericSpawn|Param|Env\w*)$")
# Files whose strings are tiles, numbers for the staff or the servers' own plumbing.
NOT_PLAYERS = re.compile(r"/rooms/|Layout\.cs|/setpieces/|EventPainter|Realm2Themes|TimedProfiler|Realm2Generator|Realm2Canvas|GcPauseLog|TickProfile|NetworkHandler|PayPal|"
                         r"CourtPlan|VoidArena|SkuldArena|ColossusArena|Program\.cs|CoreService|ExceptionMiddleware|ResponseHelper|XmlModels|SpritesController|DiscordController|"
                         r"Realmforge\.cs|Command\.(Machine|Duat|PassAdmin|Shiny|Gift)|/isc/|Collection\.cs|DuatMap\.cs|Limoz\.cs|/wmap/|ServerConfig|AppSettings")
ID_LIKE = re.compile(r"\.(jm|png|mp3|json|xml)\b|redis\.call|max-age|charset=|^[a-z0-9{}-]+([.:][a-z0-9{}-]+)+$|^[a-z]+\.[a-z]+|_[a-z]|^\W*$|^(R2|LH|LOD|EH|pD|AN|HN|Duat|Lab|shtrs|DR) |^SELECT|^redis", re.S)


def words_of(line):
    return re.sub(r"\{\d+\}", " ", line)


def names_of(d):
    """{English name: what it is} for everything a player can meet, and {description: whose}."""
    said = set()
    for path in glob.glob(os.path.join(ROOT, "source", "**", "*.cs"), recursive=True):
        if re.search(r"[/\\](obj|bin|Tests)[/\\]", path):
            continue
        with open(path, encoding="utf-8-sig") as f:
            for kind, val, _ in tokens(f.read()):
                if kind == "s":
                    said.update(v.lower() for v in val[::2])

    def walk(x):
        if isinstance(x, str):
            said.add(x.lower())
        else:
            for v in x.values() if isinstance(x, dict) else x if isinstance(x, list) else ():
                walk(v)
    for path in glob.glob(os.path.join(DATA, "*.json")):
        with open(path, encoding="utf-8-sig") as f:
            walk(json.load(f))
    for w in d.worlds.values():
        said.update(o.lower() for o in d.map_objects(w))
    gear = {g["id"] for g in d.gear() if g["group"] not in ("test", "admin", "unobtainable")}
    drops, monsters = set(d.drops_index()), set(d.monsters())
    # what those give or summon
    names, texts = {}, {}
    seen = []
    for o in d.objects.values():
        met = o["id"].lower() in said or o["id"] in drops
        cls = o["class"]
        if o["admin_only"] or "Test" in o["file"]:
            continue
        if o["item"]:
            if not (o["id"] in gear or met):
                continue
            kind = "item"
        elif o["player"]:
            kind = "class"
        elif cls in ("Skin", "Portal"):
            kind = cls.lower()
        elif cls in ("Pet", "PetSkin"):
            kind = "pet"
        elif o["enemy"] and (met or o["id"] in monsters):
            kind = "monster"
        elif o["id"] in monsters and met or cls not in ("Projectile", "Wall", "ConnectedWall", "CaveWall", "GameObject", "Character", "DoubleWall") and met:
            kind = "thing"
        elif cls in ("GameObject", "Character") and met and d.elements[o["id"]].find("DisplayId") is not None:
            kind = "thing"
        else:
            continue
        name = o["name"]
        seen.append(o["id"])
        if name.startswith("{") or not re.search(r"[A-Za-z]{2}", name):
            continue
        # the insides of a fight, never named on screen
        if kind in ("monster", "thing") and (re.search(r"^(Elder )?(shtrs|EUNorth|EUSouth|FR|LH|LOD|EH|pD|AN|HN|DS|RSM|ic|md|vlntns|TP|R2|Way|DR|MW|GC|LX|XN|XP|SB|DUAT|Duat|drac|abyss|tomb) |\d|[a-z][A-Z]|_|"
                                                     r"\b(Spawner|Dropper|Controller|Manager|Effect|Marker|Anchor|Helper|Checker|Trigger|Target|Test|Invis\w*|Dummy|Placeholder|"
                                                     r"Shooter|Spiral|Tele|Blocker|Quad|Setpiece|Telegraph|Loot Balloon)\b", name) or name.islower()):
            continue
        if re.search(r"^(FR|LOD|LH) ", name):
            continue
        names.setdefault(name, kind)
        if kind in ("item", "class") and o["desc"]:
            texts.setdefault(o["desc"].replace("\r", ""), kind + ": " + name)
    for w in d.worlds.values():
        if w["name"] and not w["name"].startswith("{"):
            names.setdefault(w["name"], "place")
    # the realm's lands, "The Tidepools" by itself and "the Tidepools" in a line
    for file in ("Realm2Themes.cs", "Realm2Generator.cs"):
        with open(os.path.join(ROOT, "source", "WorldServer", "core", "worlds", "realm2", file), encoding="utf-8-sig") as f:
            for land in re.findall(r'(?:\bName = |=> )"(the [A-Za-z\' ]+)"', f.read()):
                names[land] = names["T" + land[1:]] = "place"
    # the new players' guides, who say their names over their heads
    for oid, x in d.elements.items():
        if x.find("Company") is not None:
            names.setdefault(d.name(oid), "thing")
    # the words in the items' other tags
    texts.setdefault("Swift", "condition")
    for oid in seen:
        for e in d.elements[oid].iter():
            # conditions, their words apart as the tooltip has them (itemtip.rs, `spaced`)
            for v in (e.get("effect"), e.text if e.tag == "ConditionEffect" else None):
                if v and re.fullmatch(r"[A-Z][A-Za-z ]+", v.strip()) and v.strip() != "Nothing":
                    texts.setdefault(re.sub(r"(?<=[^ ])(?=[A-Z])", " ", v.strip()), "condition")
            for key in ("description", "when", "awakened", "petEffects", "setName", "ut", "forged", "event"):
                v = (e.get(key) or "").strip()
                if v and re.search("[A-Za-z]{3}", v):
                    for part in v.split("; ") if key == "petEffects" else [v]:
                        # a pet's bleed is said as it does it at its level
                        part = re.sub(r"^Bleeds \d+ over ([\d.]+)s", "Bleeds {0} over {1}s", part)
                        texts.setdefault(part.replace("\\n", "\n"), "item: " + d.name(oid))
            if e.tag in ("EffectInfo", "RealmForm") and e.get("name"):
                texts.setdefault(e.get("name").strip(), "power of " + d.name(oid))
            if e.tag in ("UnlockSpecial", "RealmForm", "Keyword") and (e.text or "").strip():
                texts.setdefault(e.text.strip().replace("\\n", "\n"), "item: " + d.name(oid))
    return names, texts


# Lines put together from pieces where the code above can't follow, as players get them.
JOINED = ["+{0} Fame", "Achievement earned! {0} ({1}): {2}", "{0}, and {1}", "{0}, {1}", "{0} and {1}", "{0}: {1}",
          "Commands: {0}", "Supporter commands: {0}", "{0}. {1} - {2} Fame",
          "Last week", "Join the Do Damage Discord", "Current Position", "Guild Creation Error", "Earlier seasons",
          "{0}: {1}, until the end of {2} (UTC)!", "{0}: {1}, until {2} UTC!", "{0} is on until the end of {1} (UTC)!",
          "There is {0} player connected on this area:", "There are {0} players connected on this area:",
          "twice", "three times", "{0} times", "{0} days", "{0} hours", "{0} minutes"] + [
          "{0} " + m for m in ("January February March April May June July August September October November December").split()]

SHOWN_KEYS = ("title", "text", "name", "category", "bonusName", "question", "blurb", "description", "label")


def data_lines():
    """The quests', pass's and goals' texts, their {n}, {s} and {es} as numbered holes."""
    out = {}

    def put(v, where):
        # a count of one drops the {s}: both are lines of their own
        for one in ((True, False) if re.search(r"\{e?s\}", v) else (False,)):
            line = v.replace("{es}", "" if one else "es").replace("{s}", "" if one else "s")
            holes = {}
            line = re.sub(r"\{(\w+)\}", lambda m: "1" if one and m.group(1) == "n" else "{%d}" % holes.setdefault(m.group(1), len(holes)), line)
            out.setdefault(line, where)

    def walk(x, where, key=""):
        if isinstance(x, dict):
            for k, v in x.items():
                if not k.startswith("_"):
                    walk(v, where, k)
        elif isinstance(x, list):
            for v in x:
                walk(v, where, key)
        elif isinstance(x, str) and re.search(r"[A-Za-z]{2}", x) and (key in SHOWN_KEYS or key.endswith("Names")):
            put(x, where)
    for name in ("quests", "pass", "community"):
        with open(os.path.join(DATA, name + ".json"), encoding="utf-8-sig") as f:
            walk(json.load(f), name)
    # the server-wide events' names
    with open(os.path.join(ROOT, "source", "WorldServer", "wServer.json"), encoding="utf-8-sig") as f:
        for name in re.findall(r'"name": *"([A-Z][^"]*)"(?=[^{}]*"start")', f.read()):
            out.setdefault(name, "event")
    # the arena's rounds, by name
    with open(os.path.join(ROOT, "source", "WorldServer", "core", "worlds", "impl", "ArenaRounds.cs"), encoding="utf-8-sig") as f:
        for name in re.findall(r'\b[A-Z]\("([A-Z][^"]+)", *\d', f.read()):
            out.setdefault(name, "arena round")
    for line in JOINED:
        out.setdefault(line, "joined")
    return out


def numbered(line):
    """A line's named holes by number."""
    holes = {}
    return re.sub(r"\{(\w+)\}", lambda m: "{%d}" % holes.setdefault(m.group(1), len(holes)), line)


def content():
    d = wd.Data()
    names, texts = names_of(d)
    with open(os.path.join(MENUS, "de.json"), encoding="utf-8") as f:
        # what the client has in its own tables, each count's form, its holes numbered
        own = {numbered(form) for k in json.load(f) for form in [k] + k.split("::")[-1].split("|")}
    ids = {k.lower() for k in d.objects} | {k.lower() for k in d.worlds}
    for path in glob.glob(os.path.join(wd.XML, "**", "*.xml"), recursive=True):
        with open(path, encoding="utf-8", errors="replace") as f:
            ids.update(g.lower() for g in re.findall(r'<Ground\b[^>]*\bid="([^"]+)"', f.read()))
    lines = {t: "description, " + w for t, w in texts.items() if t not in names}
    for t, w in data_lines().items():
        if t not in names:
            lines.setdefault(t, w)
    for t, where in server_lines().items():
        where = [w for w in where if not NOT_PLAYERS.search(w[0])
                 and not (re.search(r"[A-Za-z_.]+$", w[2]) and NOT_SHOWN.search(re.search(r"[A-Za-z_.]+$", w[2]).group()))]
        plain = words_of(t).strip()
        if not where or t.lower() in ids or t in names or ID_LIKE.search(t):
            continue
        speaks = re.search(r"Taunt|Say|Quip|Send|Notif", where[0][2])
        if not speaks and (" " not in plain or not re.search(r"[A-Za-z]{2,}[^A-Za-z]+[A-Za-z]", plain)):
            continue
        if not re.search(r"[A-Za-z]{2}", plain) or re.search(r"[{};=]$|=>|^<(?![A-Z][\w ]*> )|</|\|", t) or len(re.findall("[A-Za-z]", plain)) < 3:
            continue
        # the names of a fight's phases, not its words
        if not speaks and re.match("BehaviorDb|Lab|Party|Machine|Nest|Duat", where[0][0].split("/")[-1]) and not re.search(r"[.!?*]$", t) and len(t.split()) < 5:
            continue
        t = numbered(t)
        lines.setdefault(t.replace("\r", ""), "%s, %s" % (where[0][0].split("/")[-1][:-3], re.sub(r"\W", " ", where[0][2]).split()[-1] if re.sub(r"\W", " ", where[0][2]).split() else ""))
    # (a line with holes stays, though the client words it too: only the tables find one by its pattern)
    return names, {t: w for t, w in lines.items() if t not in own or "{" in t}


def tables():
    for path in sorted(glob.glob(os.path.join(MENUS, "*.json"))):
        code = os.path.basename(path)[:-5]
        out = os.path.join(OUT, code + ".json")
        table = {"names": {}, "lines": {}}
        if os.path.exists(out):
            with open(out, encoding="utf-8") as f:
                table = json.load(f)
        yield code, out, table


def write(path, table):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump({k: dict(sorted(table[k].items())) for k in ("names", "lines")}, f, ensure_ascii=False, indent=0)
        f.write("\n")


if __name__ == "__main__":
    args = sys.argv[1:]
    if "-h" in args or "--help" in args:
        sys.exit(__doc__)
    names, lines = content()
    have = {"names": names, "lines": lines}
    if "--missing" in args:
        for code, _, table in tables():
            lacks = [t for k in have for t in have[k] if t not in table[k]]
            print("%s: %d missing" % (code, len(lacks)))
            for t in lacks if code == "de" else []:
                print("   ", json.dumps(t, ensure_ascii=False))
    elif "--prune" in args:
        for code, path, table in tables():
            kept = {k: {t: v for t, v in table[k].items() if t in have[k]} for k in have}
            print("%s: %d dropped" % (code, sum(len(table[k]) - len(kept[k]) for k in have)))
            write(path, kept)
    elif args:
        with open(args[0], "w", encoding="utf-8") as f:
            json.dump(have, f, ensure_ascii=False, indent=0)
    print("%d names, %d lines (%d letters)" % (len(names), len(lines), sum(map(len, names)) + sum(map(len, lines))))
