"""Build the December copy of Oryx's Chamber from its regular map.

    python tools/build_oryx_chamber_christmas.py [--dry-run]

The seasonal map loader selects this file automatically in December. It reuses the
Christmas Nexus snow and scenery, while keeping the Chamber's layout and encounter.
"""
import argparse
import base64
import collections
import copy
import json
import math
import os
import random
import struct
import zlib

import jm_maps as cm

ROOT = cm.ROOT
BASE = os.path.join(ROOT, "source", "Shared", "resources", "worlds",
                    "Dungeons", "Oryx's Chamber.jm")
OUTPUT = os.path.join(ROOT, "source", "Shared", "resources", "worlds",
                      "Dungeons", "Oryx's Chamber Christmas.jm")
BOSS = "Oryx the Mad God 1"
SNOW_GROUNDS = {"Blue Quad": "NX Snow", "Blue Closed": "NX Deep Snow"}
GROUND_IDS = {"NX Snow", "NX Deep Snow", "NX Ice"}
DECORATION_RATES = (
    (0.0040, "NX Present"),
    (0.0012, "NX Present Pile"),
    (0.0015, "NX Snowman"),
    (0.0025, "NX Holly"),
    (0.0025, "NX Candy Cane"),
    (0.0015, "NX Young Fir"),
)


def decode_map(path):
    with open(path, encoding="utf-8") as source:
        jm = json.load(source)
    width, height = jm["width"], jm["height"]
    raw = zlib.decompress(base64.b64decode(jm["data"]))
    if len(raw) != width * height * 2:
        raise ValueError(f"{path}: unexpected tile data size")
    indices = struct.unpack(f">{width * height}H", raw)
    tiles = [copy.deepcopy(jm["dict"][index]) for index in indices]
    return jm, width, height, tiles


def encode_map(jm, width, height, tiles):
    entries, entry_indices, indices = [], {}, []
    for tile in tiles:
        key = json.dumps(tile, sort_keys=True, separators=(",", ":"))
        if key not in entry_indices:
            entry_indices[key] = len(entries)
            entries.append(tile)
        indices.append(entry_indices[key])
    raw = struct.pack(f">{len(indices)}H", *indices)
    result = dict(jm)
    result["dict"] = entries
    result["data"] = base64.b64encode(zlib.compress(raw, 9)).decode("ascii")
    return result


def object_ids(tile):
    return {obj["id"] for obj in tile.get("objs", [])}


def build():
    original, width, height, tiles = decode_map(BASE)
    original_tiles = copy.deepcopy(tiles)
    boss_positions = [
        (i % width, i // width)
        for i, tile in enumerate(tiles)
        if BOSS in object_ids(tile)
    ]
    if len(boss_positions) != 1:
        raise ValueError(f"Expected one {BOSS}, found {len(boss_positions)}")
    boss_x, boss_y = boss_positions[0]
    portal_positions = [
        (i % width, i // width)
        for i, tile in enumerate(tiles)
        if "Nexus Portal" in object_ids(tile)
    ]
    if not portal_positions:
        raise ValueError("The Chamber has no Nexus Portal exits")

    def at(x, y):
        return tiles[y * width + x]

    for y in range(height):
        for x in range(width):
            tile = at(x, y)
            ground = tile.get("ground")
            if ground in SNOW_GROUNDS:
                tile["ground"] = SNOW_GROUNDS[ground]
                radius = math.hypot(x - boss_x, y - boss_y)
                if 8.5 <= radius <= 9.5:
                    tile["ground"] = "NX Ice"

    def nearest_open(target, search, min_radius, portal_clearance, spaced, spacing):
        tx, ty = target
        candidates = []
        for y in range(max(0, ty - search), min(height, ty + search + 1)):
            for x in range(max(0, tx - search), min(width, tx + search + 1)):
                tile = at(x, y)
                if tile.get("ground") not in GROUND_IDS or tile.get("objs") or tile.get("regions"):
                    continue
                if math.hypot(x - boss_x, y - boss_y) < min_radius:
                    continue
                if any(math.hypot(x - px, y - py) < portal_clearance for px, py in portal_positions):
                    continue
                if any(math.hypot(x - px, y - py) < spacing for px, py in spaced):
                    continue
                candidates.append((math.hypot(x - tx, y - ty), y, x))
        if not candidates:
            return None
        _, y, x = min(candidates)
        return x, y

    def place(object_id, target, *, search=5, min_radius=30, portal_clearance=6,
              spaced=(), spacing=0):
        position = nearest_open(target, search, min_radius, portal_clearance, spaced, spacing)
        if position is None:
            raise ValueError(f"Could not place {object_id} near {target}")
        x, y = position
        at(x, y).setdefault("objs", []).append({"id": object_id})
        return position

    large_firs = []
    cardinal_targets = [
        (boss_x + 48, boss_y),
        (boss_x, boss_y - 48),
        (boss_x - 48, boss_y),
        (boss_x, boss_y + 48),
    ]
    for target in cardinal_targets:
        large_firs.append(place(
            "NX Grand Fir", target, search=8, min_radius=40,
            portal_clearance=7, spaced=large_firs, spacing=8))

    lit_firs = []
    diagonal_targets = [
        (boss_x + 34, boss_y - 34),
        (boss_x - 34, boss_y - 34),
        (boss_x - 34, boss_y + 34),
        (boss_x + 34, boss_y + 34),
    ]
    for index, target in enumerate(diagonal_targets):
        lit_firs.append(place(
            "NX Lit Fir" if index % 2 == 0 else "NX Lit Fir B",
            target, search=8, min_radius=40, portal_clearance=7,
            spaced=lit_firs, spacing=8))

    for index, (x, y) in enumerate(large_firs):
        place("NX Present Pile", (x + 2, y + 1), search=4, min_radius=35)
        if index % 2 == 0:
            place("NX Snowman", (x - 2, y + 2), search=4, min_radius=35)

    rng = random.Random(1225)
    thresholds = []
    total = 0.0
    for chance, object_id in DECORATION_RATES:
        total += chance
        thresholds.append((total, object_id))

    for y in range(height):
        for x in range(width):
            tile = at(x, y)
            if tile.get("ground") not in GROUND_IDS or tile.get("objs") or tile.get("regions"):
                continue
            radius = math.hypot(x - boss_x, y - boss_y)
            nearest_portal = min(
                math.hypot(x - px, y - py) for px, py in portal_positions
            )
            if radius >= 30 and nearest_portal >= 6:
                roll = rng.random()
                for threshold, object_id in thresholds:
                    if roll < threshold:
                        tile.setdefault("objs", []).append({"id": object_id})
                        break
            if (not tile.get("objs") and radius >= 18 and nearest_portal >= 5
                    and rng.random() < 0.018):
                tile.setdefault("objs", []).append({"id": "NX Snow Drift"})

    for i, (before, after) in enumerate(zip(original_tiles, tiles)):
        if before.get("regions") != after.get("regions"):
            raise ValueError(f"Changed a region at ({i % width}, {i // width})")
        if not object_ids(before).issubset(object_ids(after)):
            raise ValueError(f"Removed an original object at ({i % width}, {i // width})")
        if after.get("regions") and len(after.get("objs", [])) > len(before.get("objs", [])):
            raise ValueError(f"Placed decoration on a region at ({i % width}, {i // width})")

    used_ids = {
        identifier
        for tile in tiles
        for identifier in ([tile["ground"]] if tile.get("ground") else [])
        + [obj["id"] for obj in tile.get("objs", [])]
    }
    _, known_ids = cm.game_data()
    missing = sorted(used_ids - known_ids)
    if missing:
        raise ValueError("Missing game data for: " + ", ".join(missing))

    counts = collections.Counter(obj["id"] for tile in tiles for obj in tile.get("objs", []))
    if counts[BOSS] != 1 or len([p for p in portal_positions]) != counts["Nexus Portal"]:
        raise ValueError("The original boss or portal layout changed")
    return encode_map(original, width, height, tiles), counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dry-run", action="store_true", help="validate and report without writing")
    args = parser.parse_args()
    jm, counts = build()
    if not args.dry_run:
        with open(OUTPUT, "w", encoding="utf-8", newline="\n") as output:
            json.dump(jm, output, separators=(",", ":"))
            output.write("\n")
    decorations = {
        name: count for name, count in sorted(counts.items())
        if name.startswith("NX ")
    }
    action = "Validated" if args.dry_run else "Wrote"
    print(f"{action} {OUTPUT if not args.dry_run else 'Christmas Chamber'}")
    print("Seasonal decorations: " + ", ".join(
        f"{name}={count}" for name, count in decorations.items()))


if __name__ == "__main__":
    main()
