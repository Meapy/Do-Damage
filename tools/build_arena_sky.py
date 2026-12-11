"""The Arena's ring in the sky (Season 3, "The Shifting Ring"), built from the Admin Arena's map.

The ring stays whole and as it is: its floor, the lava moat, the tall walls and their four
gateways with the Oryx Doors, its rugs, tables and candles, and the dead forest round the walls
where players arrive (the `Spawn` regions). Only what lies further out goes: past a band of forest
round the walls (APRON tiles, its edge a little ragged) is open sky (the Rust client's `arena.rs`,
`Background` 13), so the whole of it is one island, its rocky underside hanging into the sky
(`islands.rs`). Nothing floats on its own.

The floor inside the walls changes shape and size through a game (ArenaStages,
DoomedBattleArena), the moat's lava filling what a stage leaves: this map is its first stage, the
Proving Ground.

    python tools/build_arena_sky.py      writes source/Shared/resources/worlds/Dungeons/Arena Sky.jm
"""
import base64
import json
import math
import os
import struct
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DUNGEONS = os.path.join(ROOT, "source", "Shared", "resources", "worlds", "Dungeons")
SOURCE = os.path.join(DUNGEONS, "Admin Arena.jm")
OUT = os.path.join(DUNGEONS, "Arena Sky.jm")

# what the forest is made of: flooded from the map's corner over these
FOREST_GROUNDS = ("HN ", "EH ")
FOREST_OBJECTS = ("Tree", "HN Dd", "O3C Wall Dammah", "O3 Laying Skeleton")
# how far the forest reaches out from the walls before the sky, and how ragged its edge is
APRON = 11.5
RAGGED = 1.6


def load(path):
    d = json.load(open(path, encoding="utf-8"))
    w, h = d["width"], d["height"]
    idx = struct.unpack(">%dH" % (w * h), zlib.decompress(base64.b64decode(d["data"])))
    tiles = []
    for i in idx:
        e = d["dict"][i]
        obj = e["objs"][0] if e.get("objs") else None
        tiles.append({
            "ground": e.get("ground"),
            "obj": obj["id"] if obj else None,
            "name": obj.get("name", "") if obj else "",
            "region": e["regions"][0]["id"] if e.get("regions") else None,
        })
    return w, h, tiles


def save(w, h, tiles, path):
    entries, index, out = [], {}, bytearray()
    for t in tiles:
        e = {}
        if t["ground"]:
            e["ground"] = t["ground"]
        if t["obj"]:
            e["objs"] = [{"id": t["obj"], "name": t["name"] or ""}]
        if t["region"]:
            e["regions"] = [{"id": t["region"]}]
        key = json.dumps(e, sort_keys=True)
        if key not in index:
            index[key] = len(entries)
            entries.append(e)
        out += struct.pack(">H", index[key])
    jm = {"data": base64.b64encode(zlib.compress(bytes(out), 9)).decode("ascii"),
          "dict": entries, "height": h, "width": w}
    with open(path, "w", encoding="utf-8", newline="") as f:
        json.dump(jm, f, separators=(",", ":"))


def sky():
    return {"ground": None, "obj": None, "name": "", "region": None}


def main():
    w, h, tiles = load(SOURCE)
    at = lambda x, y: tiles[y * w + x]

    def forest(t):
        if t["region"]:
            return True
        if t["obj"] and not t["obj"].startswith(FOREST_OBJECTS):
            return False
        return t["ground"] is None or t["ground"].startswith(FOREST_GROUNDS)

    # the forest, flooded in from the edges
    outside = set()
    todo = [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    while todo:
        x, y = todo.pop()
        if (x, y) in outside or not (0 <= x < w and 0 <= y < h) or not forest(at(x, y)):
            continue
        outside.add((x, y))
        todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]

    spawns = [(i % w, i // w) for i, t in enumerate(tiles) if t["region"] == "Spawn"]
    assert len(spawns) == 4, spawns

    # the walls' outer face: ring squares beside the forest, in buckets for a quick nearest
    face = [(x, y) for y in range(h) for x in range(w) if (x, y) not in outside
            and any((x + dx, y + dy) in outside for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    buckets = {}
    for fx, fy in face:
        buckets.setdefault((fx // 8, fy // 8), []).append((fx, fy))

    def to_face(x, y):
        best = 99.0
        for bx in range(x // 8 - 2, x // 8 + 3):
            for by in range(y // 8 - 2, y // 8 + 3):
                for fx, fy in buckets.get((bx, by), ()):
                    best = min(best, math.hypot(x - fx, y - fy))
        return best

    # the forest's edge, a little ragged: two slow waves round the ring
    def reach(x, y):
        a = math.atan2(y - h / 2, x - w / 2)
        return APRON + RAGGED * (math.sin(5 * a + 0.7) * 0.6 + math.sin(11 * a + 2.1) * 0.4)

    for (x, y) in outside:
        if at(x, y)["region"] is None and (at(x, y)["ground"] is None or to_face(x, y) > reach(x, y)):
            tiles[y * w + x] = sky()
    for sx, sy in spawns:
        assert at(sx, sy)["ground"] is not None, f"the spawn at {sx},{sy} fell into the sky"

    # a square of ground with sky on three sides is a crumb: let it go too
    for _ in range(3):
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                t = at(x, y)
                if t["ground"] is None or t["region"]:
                    continue
                if sum(at(x + dx, y + dy)["ground"] is None for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) >= 3:
                    tiles[y * w + x] = sky()

    save(w, h, tiles, OUT)
    counts = {}
    for t in tiles:
        k = "sky" if t["ground"] is None else "ground"
        counts[k] = counts.get(k, 0) + 1
    print(f"wrote {os.path.relpath(OUT, ROOT)}: {w}x{h}, {counts}")


if __name__ == "__main__":
    main()
