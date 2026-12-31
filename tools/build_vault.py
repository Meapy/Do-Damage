"""Builds the vault: a private garden on an island, in the look of the Nexus and the guild halls.

    python tools/build_vault.py [--preview <folder>] [--dry-run]

Writes `Exalt/Vault Garden.jm` (Worlds.xml's Vault). Built from the Nexus garden's parts
(tools/build_nexus.py's grid and preview, build_guild_halls.py's fenced yards and planting).
`VaultWorld` places the chests on the region tiles nearest the spawn first, so only their number
matters: 120 `Vault` tiles (as many chests as any account can have; 60 until 2026-11-19, when the
garden grew 12 rows north), 28 `Hard Vault` ones (the Hard Mode section's chests: HardVault.cs), one
`Hard Reward` (the reward chest of the Hard Mode character visiting) and 42 `Gifting Chest` ones (26 until 2026-11-22, when the
gift yards took a third row).
In the Rust client blossom falls all over the vault (`petals::map_strength`).

From the south up:
- the spawn on a deck of pink-stained planks, the Glowing Portal of Cowardice back to the Nexus,
  the Training Dummy east of the spawn (`DpsMeter`: in reach of every weapon from the spawn);
- a stone court with the Potion Storage, the Key & Pet Storage, the Armoire, the Guild Chronicle and the Guild Hall
  Portal;
- the gift chests in two bamboo-fenced yards of tatami either side of the path;
- under a torii, the chest garden: raked gravel, the chests in eight rows on stone pads either side
  of the path, lanterns down it and storehouses at its head.
- east of the garden, through a gate in its fence: the Hard Mode court, its chests on iron-dark
  pads round a path (2026-12-12), and at the path's end the character's reward chest.
All round it, SEA_MARGIN squares of open sea (from 2026-12-07; it had two, and the void showed
past them from the island's edges).
"""
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_guild_halls as gh  # noqa: E402
import build_nexus as nx  # noqa: E402
import jm_maps as cm  # noqa: E402
from build_nexus import SEA, SAND, GRASS, PATH, SLAB, GRAVEL, COBBLE, TATAMI, DECK, BEAM, LANTERN, PAPER, PAPER_L, YOUNG, GREAT  # noqa: E402

# how far everything below the chest garden sits further south than when it had four rows
D = 12
SIZE = (46 + 25, 46 + D)
# the island, clockwise: a broad garden of chests and a narrow court below it
OUTLINE = [(5, 2), (41, 2), (44, 5), (44, 17), (69, 17), (69, 38), (44, 38), (44, 28 + D), (38, 34 + D), (32, 34 + D), (32, 44 + D), (14, 44 + D),
           (14, 34 + D), (8, 34 + D), (2, 28 + D), (2, 5)]
SPAWN = (23, 39 + D)
VAULT_CHESTS = 120
GIFT_CHESTS = 42
CHEST_ROWS = tuple(range(6, 28, 3))
CHEST_XS = list(range(7, 20, 2)) + list(range(27, 40, 2))
# the Hard Mode court: its fence (x0, y0, x1, y1), the row of the path to it, and its chests
HARD_COURT = (46, 19, 66, 36)
HARD_PATH = 30
HARD_ROWS = (21, 24, 27, 33)
HARD_XS = list(range(50, 63, 2))
HARD_REWARD = (64, HARD_PATH)
GIFT_ROWS = (23 + D, 25 + D, 27 + D)
GIFT_XS = list(range(5, 18, 2)) + list(range(29, 42, 2))
PATH_X = (22, 24)                       # the path up the middle, from the deck to the storehouses
# sea beyond the island's two squares, every side: more than half a wide screen at the furthest
# zoom (1920 pixels, 50 a square at zoom 1, 0.9 the furthest), so from its shore only sea shows
SEA_MARGIN = 24
HARD_FLOOR = COBBLE


def build():
    g = nx.Grid(*SIZE)
    g.name = "Vault"
    rng = random.Random(20261031)
    sx, sy = SPAWN
    for y in range(g.h):
        for x in range(g.w):
            if cm.inside(OUTLINE, x + 0.5, y + 0.5):
                g.ground(x, y, GRASS)
    for y in range(g.h):
        for x in range(g.w):
            if g[x, y]["ground"] == GRASS and any(not g.ok(x + dx, y + dy) or g[x + dx, y + dy]["ground"] == SEA
                                                  for dx in (-1, 0, 1) for dy in (-1, 0, 1)):
                g.ground(x, y, SAND)

    # the spawn deck, the portals, the Training Dummy
    for y in range(sy - 3, sy + 4):
        for x in range(sx - 6, sx + 7):
            edge = y in (sy - 3, sy + 3) or x in (sx - 6, sx + 6)
            g.ground(x, y, BEAM if edge else DECK, keep=True)
    g.put(sx, sy, region="Spawn")
    g.place(sx, sy + 3, "Glowing Portal of Cowardice")     # back up to the Nexus
    g.place(sx + 5, sy, "Training Dummy")
    for x in (sx - 6, sx + 6):
        g.place(x, sy - 3, LANTERN, slot=nx.ACCENT)
        g.place(x, sy + 3, LANTERN, slot=nx.ACCENT)

    # the court: the storage, the wardrobe, the guild's chronicle and its hall's portal
    g.rect(8, 30 + D, 38, 34 + D, SLAB)
    for x in range(g.w):
        for y in range(30 + D, 35 + D):
            if g[x, y]["ground"] == SLAB and not cm.inside(OUTLINE, x + 0.5, y + 0.5):
                g.ground(x, y, SEA)
    g.place(sx - 8, 32 + D, "Potion Storage")
    g.place(sx - 5, 32 + D, "Key and Pet Storage")
    g.place(sx + 8, 32 + D, "NG Armoire")
    g.place(sx - 12, 32 + D, "Guild Chronicle")
    g.place(sx + 12, 32 + D, "Guild Hall Portal")
    for x, lamp in ((sx - 3, PAPER), (sx + 3, PAPER_L)):
        g.place(x, 31 + D, lamp, slot=nx.FLAME)

    # the path up the middle
    g.rect(PATH_X[0], 3, PATH_X[1], sy - 4, PATH)

    # the gift chests: two yards of tatami either side of the path, their gates on it
    for x0, x1, gate in ((3, 19, 19), (27, 43, 27)):
        gh.yard(g, x0, 22 + D, x1, 29 + D, TATAMI, door=(gate, 25 + D))
    n = 0
    for y in GIFT_ROWS:
        for x in GIFT_XS:
            if n < GIFT_CHESTS:
                g.put(x, y, TATAMI, region="Gifting Chest", keep=True)
                n += 1
    assert n == GIFT_CHESTS, n

    # the chest garden: raked gravel, a stone pad under each chest, the torii at its foot
    for y in range(3, 21 + D):
        for x in range(3, 44):
            if g[x, y]["ground"] == GRASS and not (PATH_X[0] <= x <= PATH_X[1]):
                g.ground(x, y, GRAVEL, keep=True)
    n = 0
    for y in CHEST_ROWS:
        for x in CHEST_XS + [sx]:
            if n < VAULT_CHESTS:
                g.put(x, y, SLAB if x != sx else PATH, region="Vault", keep=True)
                n += 1
    assert n == VAULT_CHESTS, n
    g.model("NG Torii", sx, 20 + D, blockers=nx.TORII_POSTS)
    for y in range(5, 20 + D, 6):
        g.place(sx - 2, y, PAPER, slot=nx.FLAME)
        g.place(sx + 2, y, PAPER_L, slot=nx.FLAME)
    for x in (4, 42):
        for y in range(7, 20 + D, 6):
            if (x, y) != (42, HARD_PATH + 1):      # on the path to the Hard Mode court
                g.place(x, y, LANTERN, slot=nx.ACCENT)
    for x in (4, 42):
        for y in range(10, 20 + D, 6):
            g.place(x, y, YOUNG)
    g.model("NG Storehouse", 12, 4, ground=SLAB)
    g.model("NG Storehouse", 34, 4, ground=SLAB)
    g.place(8, 20 + D, GREAT)

    # the Hard Mode court, its gate at the end of a path across the garden's foot
    x0, y0, x1, y1 = HARD_COURT
    gh.yard(g, x0, y0, x1, y1, HARD_FLOOR, door=(x0, HARD_PATH))
    g.rect(PATH_X[1], HARD_PATH - 1, x0, HARD_PATH + 1, PATH)
    g.rect(x0 + 1, HARD_PATH - 1, x1 - 1, HARD_PATH + 1, PATH)
    for y in HARD_ROWS:
        for x in HARD_XS:
            g.put(x, y, SLAB, region="Hard Vault", keep=True)
    g.put(*HARD_REWARD, SLAB, region="Hard Reward", keep=True)
    for dy, lamp in ((-2, PAPER), (2, PAPER)):
        g.place(x0 + 1, HARD_PATH + dy, lamp, slot=nx.FLAME)
    for x, y in ((x0 + 1, y0 + 1), (x1 - 1, y0 + 1), (x0 + 1, y1 - 1), (x1 - 1, y1 - 1)):
        g.place(x, y, LANTERN, slot=nx.ACCENT)

    gh.plant(g, rng, [(4, 4), (42, 4), (4, 27 + D), (42, 27 + D), (15, 42 + D), (31, 42 + D)])
    g.mark_open()
    return pad(g, SEA_MARGIN)


def pad(g, m):
    """The same map with `m` squares more sea all round."""
    out = nx.Grid(g.w + 2 * m, g.h + 2 * m)
    out.name = g.name
    for y in range(g.h):
        for x in range(g.w):
            out.t[y + m][x + m] = g.t[y][x]
    out.kept = {(x + m, y + m) for x, y in g.kept}
    out.paths = out.kept
    out.models = [(name, x + m, y + m) for name, x, y in g.models]
    return out


def check(g):
    regions = {}
    for row in g.t:
        for t in row:
            if t["region"]:
                regions[t["region"]] = regions.get(t["region"], 0) + 1
    assert regions == {"Spawn": 1, "Vault": VAULT_CHESTS, "Hard Vault": len(HARD_ROWS) * len(HARD_XS),
                       "Hard Reward": 1, "Gifting Chest": GIFT_CHESTS}, regions
    spawn = (SPAWN[0] + SEA_MARGIN, SPAWN[1] + SEA_MARGIN)
    tiles = [(x, y) for y in range(g.h) for x in range(g.w) if g[x, y]["region"] in ("Vault", "Hard Vault", "Hard Reward", "Gifting Chest")]
    npcs = gh.all_of(g, {"Potion Storage", "NG Armoire", "Guild Chronicle", "Guild Hall Portal", "Glowing Portal of Cowardice",
                         "Daily Quest Portal", "Training Dummy", "Key and Pet Storage"})
    assert len(npcs) == 7, npcs
    gh.reach(g, spawn, tiles + npcs)


def main():
    folder = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    g = build()
    check(g)
    counts = cm.check(g)
    print(f"{g.name}: {g.w}x{g.h}, " + ", ".join(f"{k} {v}" for k, v in sorted(counts.items())))
    path = os.path.join(cm.WORLDS, "Vault Garden.jm")
    if folder:
        nx.preview(g, os.path.join(folder, "Vault Garden.png"), floor_portals=False)
    if "--dry-run" not in sys.argv:
        cm.save(g, path)
        print("  written", os.path.relpath(path, cm.ROOT))


if __name__ == "__main__":
    main()
