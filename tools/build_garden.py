"""Builds Belladonna's Garden: a gate in the south, a hedged walk, and the round grove she fights in.

    python tools/build_garden.py [--png <out.png>]

The grove's numbers (its middle, its radius, the four beds her buds take root in) are the fight's too
(Garden in source/WorldServer/logic/behaviors/BelladonnaFights.cs); BelladonnaTests holds them
together. Trees, bushes, statues and fences are Belladonna.xml's, the beds BelladonnaGrounds.xml's.
The same every run. Writes source/Shared/resources/worlds/Dungeons/Belladonna's Garden.jm.
"""
import argparse
import base64
import json
import math
import os
import random
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "source", "Shared", "resources", "worlds", "Dungeons", "Belladonna's Garden.jm")
CX, CY = 32, 32                 # her square
RADIUS = 16.6                   # the clearing
BED = 10.5                      # the buds' beds, this far across and down from her
WALK = 2                        # the walk's half width
GATE = (32, 66)                 # the middle of the plaza one arrives in
PLAZA = 5.6
MARGIN = 13                     # how deep the wood is
W, H = 65, 66 + 6 + MARGIN
GRASS, STONE, SOIL = "Cemetery Grass", "R2 Garden Stones", "Garden Soil"
BUSHES = ["Bella Bush A", "Bella Bush B", "Bella Bush C"]
TREES = ["Bella Tree A", "Bella Tree A", "Bella Tree B", "Bella Tree C"]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--png", help="also draw it (needs Pillow)")
    a = ap.parse_args()
    rng = random.Random(1402)
    g, o, r = {}, {}, {}

    def dist(x, y, cx=CX, cy=CY):
        return math.hypot(x - cx, y - cy)

    def on_walk(x, y):
        return abs(x - CX) <= WALK and CY + RADIUS - 2 < y < GATE[1]

    def open_at(x, y):
        return dist(x, y) < RADIUS or on_walk(x, y) or dist(x, y, *GATE) < PLAZA

    beds = [(CX + sx * BED, CY + sy * BED) for sx in (-1, 1) for sy in (-1, 1)]
    for y in range(H):
        for x in range(W):
            p = (x, y)
            if not open_at(x, y):
                # a hedge all round, then the wood, thinner where nobody can see between the trunks
                near = min((math.hypot(x - i, y - j) for i in range(x - 3, x + 4) for j in range(y - 3, y + 4) if open_at(i, j)), default=9)
                g[p] = GRASS
                if near < 1.5:
                    o[p] = rng.choice(BUSHES)
                elif near < 3 or rng.random() < 0.5:
                    o[p] = rng.choice(TREES)
                continue
            d = dist(x, y)
            bed = min(math.hypot(x - bx, y - by) for bx, by in beds)
            g[p] = GRASS
            if d < 2.4:
                g[p] = SOIL
            elif d < 3.7:
                g[p] = "Garden Pink Flowers"
            elif bed < 1.6:
                g[p] = SOIL
            elif bed < 2.7:
                g[p] = rng.choice(["Garden Red Flowers", "Garden Pink Flowers"])
            elif 6.4 < d < 7.9:
                # the ring her seeds go round on
                g[p] = STONE
            elif d >= 7.9 and (abs(x - CX) <= 1 or abs(y - CY) <= 1) and d < RADIUS:
                g[p] = STONE
            elif on_walk(x, y) and abs(x - CX) <= 1:
                g[p] = STONE
            elif dist(x, y, *GATE) < 2.5:
                g[p] = STONE
            elif d > RADIUS - 1.6 or on_walk(x, y) or (d > RADIUS and dist(x, y, *GATE) > PLAZA - 1.3):
                # a border of flowers along every hedge, and the odd clump in the grass
                if rng.random() < 0.45:
                    g[p] = rng.choice(["Garden White Flowers", "Garden Yellow Flowers", "Garden Blue Flowers", "Garden Pink Flowers"])
            elif rng.random() < 0.11:
                g[p] = rng.choice(["Garden White Flowers", "Garden White Flowers", "Garden Yellow Flowers", "Garden Blue Flowers"])

    def stand(x, y, thing):
        assert not (x == CX and y == CY)
        o[x, y] = thing
        g[x, y] = GRASS

    # statues in the hedge at the ends of the cross paths and between them, so nobody trips over one
    for (dx, dy), thing in {(0, -1): "Bella Oryx Statue", (-1, 0): "Bella Book Statue", (1, 0): "Bella Koala Statue"}.items():
        k = math.ceil(RADIUS)
        stand(CX + dx * k, CY + dy * k, thing)
        for side in (-1, 1):
            stand(CX + dx * k + dy * side, CY + dy * k + dx * side, "Bella Plant A")
    # the walk: fences inside the hedge, potted plants where it opens, a stone beast by the gate
    for y in range(CY + math.ceil(RADIUS) + 1, GATE[1] - 5):
        for side in (-1, 1):
            stand(CX + side * (WALK + 1), y, "Bella Fence")
    for side in (-1, 1):
        stand(CX + side * (WALK + 1), CY + math.ceil(RADIUS) - 1, "Bella Plant B")
        stand(CX + side * 4, GATE[1] - 2, "Bella Feral Statue" if side < 0 else "Bella Book Statue")
        stand(CX + side * 4, GATE[1] + 2, "Bella Plant A")
    for x in range(GATE[0] - 1, GATE[0] + 2):
        for y in range(GATE[1] - 1, GATE[1] + 2):
            r[x, y] = "Spawn"
            o.pop((x, y), None)
    o[CX, CY] = "vlntns Botany Bella"

    entries, index, out = [], {}, bytearray()
    for y in range(H):
        for x in range(W):
            e = {"ground": g[x, y]}
            if (x, y) in o:
                e["objs"] = [{"id": o[x, y]}]
            if (x, y) in r:
                e["regions"] = [{"id": r[x, y]}]
            key = json.dumps(e, sort_keys=True)
            if key not in index:
                index[key] = len(entries)
                entries.append(e)
            out += index[key].to_bytes(2, "big")
    with open(OUT, "w", encoding="utf-8", newline="") as f:
        json.dump({"data": base64.b64encode(zlib.compress(bytes(out), 9)).decode("ascii"), "dict": entries, "height": H, "width": W}, f,
                  separators=(",", ":"))
    print("wrote", OUT, "%dx%d" % (W, H), len(entries), "kinds of square,", len(o), "things")
    if a.png:
        from PIL import Image
        pal = {GRASS: (24, 112, 48), STONE: (140, 140, 140), SOIL: (110, 75, 25), "Garden Pink Flowers": (240, 130, 180),
               "Garden Red Flowers": (230, 80, 80), "Garden White Flowers": (190, 240, 160), "Garden Yellow Flowers": (220, 200, 70),
               "Garden Blue Flowers": (150, 180, 220)}
        im = Image.new("RGB", (W, H))
        for p, n in g.items():
            t = o.get(p, "")
            im.putpixel(p, (12, 50, 24) if "Tree" in t else (60, 160, 60) if "Bush" in t else (80, 70, 110) if "Statue" in t else
                        (255, 0, 0) if t.startswith("vlntns") else (200, 150, 90) if t else (255, 255, 255) if p in r else pal[n])
        im.resize((W * 10, H * 10), Image.NEAREST).save(a.png)


if __name__ == "__main__":
    main()
