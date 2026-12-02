"""The Ice Tomb's creatures and shots, placed pixel by pixel (tools/ice_tomb/art.py uses them).

Drawn as the game's own monsters are: a bold silhouette, two or three tones to a material lit from
the upper left, solid pixels only (the client draws the black outline and the shadow), eyes and
cores that glow, facing right. Each sprite is a grid of letters, one to a pixel ('.' is empty),
over a palette; a frame is the grid with some rows swapped (walking, attacking)."""
from PIL import Image

# the tomb's colours, one letter each (a sprite may give its own on top)
BASE = {
    "k": "#0b1226",   # the dark
    "n": "#1c3466",   # navy
    "b": "#2f6fd0",   # deep ice
    "i": "#5fb4f5",   # ice
    "l": "#aee6ff",   # pale ice
    "w": "#ffffff",
    "c": "#3ef0ff",   # glow
    "g": "#4c5872",   # stone, dark
    "G": "#8494b0",   # stone
    "h": "#d6e2f0",   # bone, snow, wrappings
    "H": "#f4f8fc",
    "p": "#5a24b0",   # violet
    "P": "#a878ff",
    "q": "#e0ccff",
    "a": "#14946a",   # aurora
    "A": "#46f0a6",
    "r": "#a8141e",   # blood
    "R": "#ff4248",
    "y": "#c88a1c",   # gold
    "Y": "#ffd860",
    "o": "#5a3a20",   # wood
    "O": "#8c6238",
}


def _rgba(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def paint(rows, palette=None, size=None):
    pal = dict(BASE)
    pal.update(palette or {})
    h = size or len(rows)
    w = size or max(len(r) for r in rows)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        assert len(row) <= w, ("row too wide", y, row)
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), _rgba(pal[ch]))
    return img


def grid(text, size):
    rows = [r.rstrip() for r in text.strip("\n").split("\n")]
    assert len(rows) <= size, (len(rows), text[:40])
    rows = [r.ljust(size, ".") for r in rows] + ["." * size] * (size - len(rows))
    for r in rows:
        assert len(r) == size, ("row is %d wide, not %d: %r" % (len(r), size, r))
    return rows


def frame(base, changes):
    """the grid with some rows replaced: {row: text}"""
    rows = list(base)
    for y, text in changes.items():
        rows[y] = text.ljust(len(base[0]), ".")
        assert len(rows[y]) == len(base[0]), (y, text)
    return rows


class Sprite:
    def __init__(self, size, base, walk=None, attack=None, palette=None):
        self.size = size
        self.base = grid(base, size)
        self.walk = frame(self.base, walk or {})
        self.attack = frame(self.base, attack or {})
        self.palette = palette or {}

    def frames(self, palette=None):
        """([stand, walk], attack)"""
        pal = dict(self.palette)
        pal.update(palette or {})
        return [paint(self.base, pal, self.size), paint(self.walk, pal, self.size)], paint(self.attack, pal, self.size)


# =================================================================================================
# the tomb's dead (16x16)

MUMMY = Sprite(16, """
................
......hhhhh.....
.....hHHHHh.....
....hHhkkcGh....
....hhGhhGGh....
......hGhG......
...hHHhhhhhhh...
..hHhGhhhGhhhG.
..hh.hhGhh..GG..
..G..HhhhG......
.....HhhGh......
....hHhhGh......
....hGhh.Gh.....
....Hh.hG.h.....
....hG.hhGG.....
...ggg.ggg......
""", walk={
    12: "....hHh..hG.....",
    13: "....hG...hG.....",
    14: "....hh...GG.....",
    15: "...ggg...ggg....",
}, attack={
    4: "....hHhkkcG...w.",
    5: "....hhGhhGGh..w.",
    6: "...hHHhhhhhhhhh.",
    7: "..hHhGhhhGhhh...",
}, palette={"h": "#b9d1e6", "H": "#f4f8ff", "G": "#607b9e", "g": "#263957",
            "c": "#57f4e3", "k": "#18243d"})

WRAITH = Sprite(16, """
................
......nnnn......
.....nbiibn.....
....nbikkkbn....
....nikkckcn....
....nbkkkkkn....
...nbiibkkbbn...
...nbibbbbbbbn..
..nbibbbbbbbbbn.
..nbibbbbbblllw.
..nbbibbbbbbbn..
..nbbbbbbbbbbn..
...nbbbbbbbbn...
...nbn.nbbn.nbn.
....n...nn...n..
................
""", walk={
    13: "...nbbn.nbn.nn..",
    14: "....nn...n......",
}, attack={
    8: "..nbibbbbbbbbllw",
    9: "..nbibbbbbbllwcw",
    10: "..nbbibbbbbbbllw",
}, palette={"b": "#315fba", "i": "#8bd5ff", "l": "#e0f8ff", "k": "#101a38",
            "c": "#b78cff", "n": "#192b5a"})

SCARAB = Sprite(16, """
................
................
................
................
................
.....nllln......
...nllliiiln....
..nliiinciiln...
..nliicwcinbn.kk
..nliiinciibbnkk
..nbliiniibbbnk.
...nbbbnbbbbn.k.
....nnnnnnnn....
...k.k..k.k.....
..k..k..k..k....
................
""", walk={
    13: "....k.k..k.k....",
    14: "...k..k..k..k...",
}, attack={
    7: "..nliiinciiln.kk",
    8: "..nliicwcinbnkk.",
    9: "..nliiinciibbnkk",
}, palette={"l": "#ffe69a", "i": "#dba849", "c": "#40ecff", "k": "#101a36"})

HOUND = Sprite(16, """
................
................
................
..........h..h..
.........hHhhH..
........hHHhhch.
........hHHhhhhk
.h.....hHHhhGGG.
.hH....hHhhhG...
..hHHHHHhhhhG...
...HHHHhhhhhG...
...hHhhhhhhGG...
...hG.Gh..hG....
...h..G...hG....
..hh..hh..hh....
................
""", walk={
    12: "....hGhG.hGG....",
    13: "....h.G..h.G....",
    14: "...hh.hh.hh.hh..",
}, attack={
    5: "........hHHhhchh",
    6: "........hHHhhhRR",
    7: ".h.....hHHhhGGGw",
}, palette={"h": "#b9c9de", "H": "#f5f8ff", "G": "#526985", "R": "#ff574e",
            "c": "#ffd45a"})

GOLEM = Sprite(16, """
................
.....nbbbn......
....nliibbn.....
....libcbcn.....
..nnliibbbnnn...
.nliilnbbnliibn.
nliiibnibnliibbn
nlibbnicccnbibbn
nibbnicwwcinbbbn
.nbn.nicccbn.nn.
.nln..nbbbn..ln.
.....nlbnbbn....
....nlibnibbn...
....nibn.nbbn...
...nnnn..nnnn...
................
""", walk={
    11: ".....nlbnbbn....",
    12: "...nlibn.nibbn..",
    13: "...nibn...nbbn..",
    14: "..nnnn....nnnnn.",
}, attack={
    4: "..nnliibbbnnn.ln",
    5: ".nliilnbbnliibln",
    9: ".nbn.nicccbn....",
    10: ".nln..nbbbn.....",
}, palette={"b": "#28569a", "i": "#67c8f5", "n": "#10284c", "c": "#8bfff1",
            "w": "#ffffff"})

GARGOYLE = Sprite(16, """
................
..g..........g..
.gGg........gGg.
.gGGg..gg..gGGg.
.gGhGggGGg.gGGg.
..gGGgGhGcggGg..
...ggGGhGGGgg...
....gGhGGGGg....
...gGhGGGGGGg...
...gGhGGggGGg...
...gGGg..gGGg...
...ggg....ggg...
...l.l....l.l...
...l........l...
................
................
""", walk={
    5: "..gGGgGhGwggGg..",
}, attack={
    1: "................",
    2: "g.............g.",
    3: "gGg..ggg....gGg.",
    4: "gGGgGGhGg..gGGg.",
    5: ".gGGgGhGcg.gGg..",
}, palette={"g": "#28344c", "G": "#8195b4", "h": "#d6e6f5", "l": "#82ecff",
            "c": "#ff5f63"})

WISP = Sprite(16, """
................
.......A........
......AA........
.....AAw..P.....
....aAwwA.P.....
...aAAwwAPP.....
...aAwwwwAP.....
..aAAwcwwAPp....
..aAwwwwwwAp....
..aAwwwwwwAp....
...aAwwwwAPp....
...aaAAAAPpp....
....aaAAPpp.....
.....aaPPp......
......pp........
................
""", walk={
    1: "........A.......",
    2: ".......AA.......",
    3: ".....AAwA.P.....",
}, attack={
    6: "..aaAwwwwAP..P..",
    7: ".aAAwwcwwwAPp.P.",
    8: ".aAwwwwwwwAp....",
}, palette={"a": "#13c991", "A": "#76ffd1", "P": "#d19aff", "p": "#54219b",
            "w": "#ffffff", "c": "#8affed"})

REVENANT = Sprite(16, """
................
......nnnn......
.....nGhhGn.....
.....nhkkcn.....
.....nGhhGn...w.
...nnnGGGGnn..l.
..nbinGhhGnhh.l.
..nbinGhGGnGh.l.
..nbbnGGGGnn..l.
..nbbnyyyynn.yyy
..nbn.GhGG.n..o.
...n..GG.GG.....
......Gh.Gh.....
......Gh.Gh.....
.....nnn.nnn....
................
""", walk={
    11: "......GG..GG....",
    12: ".....Gh...Gh....",
    13: ".....Gh...Gh....",
    14: "....nnn...nnn...",
}, attack={
    4: ".....nGhhGn.....",
    5: "...nnnGGGGnn....",
    6: "..nbinGhhGnhhoyl",
    7: "..nbinGhGGnGh.yl",
    8: "..nbbnGGGGnn...l",
    9: "..nbbnyyyynn...w",
    10: "..nbn.GhGG.n....",
}, palette={"G": "#4c5f7c", "h": "#d5e5f7", "b": "#244a8a", "i": "#74baff",
            "y": "#d99b36", "o": "#3a263d"})

SERPENT = Sprite(16, """
........nbbn....
.......nbiibcn..
.......nbibbbbk.
.......nbbbn.kk.
........nbbn....
........nbiin...
.......nbiibn...
......nbiibn....
.....nbiibn.....
.....nbibn......
....lnbibnl.....
..lllnbibnlll...
.lwlllnbnllllwl.
..lllllllllll...
................
................
""", walk={
    1: ".......nbiibcn..",
    2: ".......nbibbbbkk",
    3: ".......nbbbn....",
}, attack={
    1: ".......nbiibcnw.",
    2: ".......nbibbbbkw",
    3: ".......nbbbnkkkw",
}, palette={"b": "#147a88", "i": "#58e4d0", "n": "#092f42", "l": "#bafff5",
            "c": "#f5ffff"})

SERPENT_BELOW = Sprite(16, """
................
................
................
................
................
................
................
................
................
.........nb.....
........nbb.....
...lll.nbbn.ll..
..lwlllnbbnllwl.
.lllllllllllll..
..lllllllll.....
................
""", walk={
    9: "........nb......",
    10: ".......nbb......",
    11: "...lll.nbbnlll..",
}, palette={"b": "#1e8a8a", "n": "#0e4050"})

# =================================================================================================
# the Seal Keepers (16x16, drawn large)

COLOSSUS = Sprite(16, """
....nnnnnn......
...nliiibbn.....
...libcbcbn.....
..nnliibbbnn....
.nGGnbbbbnliin..
nGhhGnbbnliiibn.
nGhGGnibnliibbn.
nGhyGnbbnlibbbn.
nGyYyGbbnnbbbn..
nGhyGnibbn.lln..
.nGGnnbbbn.nn...
...nlibnbbn.....
...nibn.nbbn....
..nlibn.nbbn....
..nnnn..nnnn....
................
""", walk={
    11: "...nlibnbbn.....",
    12: "..nibn...nbbn...",
    13: ".nlibn...nbbn...",
    14: ".nnnn....nnnn...",
}, attack={
    4: ".nGGnbbbbnliin.l",
    5: "nGhhGnbbnliiibli",
    6: "nGhGGnibnliibbbi",
    8: "nGyYyGbbnnbbbn..",
    9: "nGhyGnibbn......",
    10: ".nGGnnbbbn......",
}, palette={"G": "#a17b3d", "h": "#ffe7a0", "b": "#354e78", "i": "#80b9ed", "l": "#e9f7ff",
            "n": "#172743", "y": "#d08b25", "Y": "#fff0a8"})

MATRON = Sprite(16, """
......hhh.......
.....hHhhh......
.....hkkAh......
.....hkkkh......
....hhhhhhh.....
...phhPhhhhp....
...pPPPPPPPp.y..
..pPPPPPPPPpyAy.
..pPPPpPPPPp.y..
..pPPpPPPPPPp...
..pPPpPPPPPPp...
.pPPPpPPPPPPPp..
.pPPpPPPPPpPPp..
.ppppppppppppp..
..a.A.a.A.a.A...
................
""", walk={
    13: "..pppppppppppp..",
    14: "...A.a.A.a.A.a..",
}, attack={
    5: "...phhPhhhhp.yy.",
    6: "...pPPPPPPPpyAAy",
    7: "..pPPPPPPPPpyAwy",
    8: "..pPPPpPPPPp.yy.",
}, palette={"h": "#e2d8fa", "H": "#ffffff", "P": "#a77aff", "p": "#35166e",
            "A": "#66ffd4", "a": "#13c991", "y": "#e3a73e", "Y": "#fff0a4"})

ALPHA = Sprite(16, """
................
............h.h.
...........hHhH.
.........hhHhhRh
........hHHhhhhk
..h....hHHHhhGGG
.hHh..hHHHhhG...
hHHh.hHHhhhhG...
.hhhhHHHhhhhhG..
..hhHHhhhhhhhG..
...GhhhhhhhhGG..
...Ghh.GG..hhG..
...hh..Gh..hh...
..hh..hh..hh....
................
................
""", walk={
    11: "...GhhGG.hhGG...",
    12: "....hhGh.hhh....",
    13: "...hh.hh.hh.hh..",
}, attack={
    3: ".........hhHhhRh",
    4: "........hHHhhhhR",
    5: "..h....hHHHhhRRw",
}, palette={"h": "#9cc4f0", "H": "#e8f4ff", "G": "#244b91", "R": "#ff344f"})

# =================================================================================================
# the Court's relics (16x16): shards hanging in the air, their maker's light caught in them

RELIC = Sprite(16, """
................
.......w........
......wlh.......
.....wllih......
.....llliin.....
....wllccin.....
....lliccwin....
....lliccin.....
.....lliin......
.....liin.......
......in........
.......n........
................
................
................
................
""", walk={
    1: "................",
    2: ".......w........",
    3: "......wlh.......",
    4: ".....wllih......",
    5: ".....llliin.....",
    6: "....wllccin.....",
    7: "....lliccwin....",
    8: "....lliccin.....",
    9: ".....lliin......",
    10: ".....liin.......",
    11: "......in........",
    12: ".......n........",
}, attack={
    4: "...w.llliin.w...",
    5: "....wllccin.....",
    6: "..w.lliccwin.w..",
}, palette={"h": "#ffffff"})

RELIC_LIGHT = {
    "warden": {"c": "#7a9cc8", "n": "#2c4a80"},
    "oracle": {"c": "#a060ff", "l": "#b8ffe0", "i": "#46f0a6", "n": "#14946a"},
    "reaver": {"c": "#ff3a46", "n": "#4a1830"},
}


def relic_frames(who):
    return RELIC.frames(RELIC_LIGHT[who])


CREATURES = {
    "Rimebound Mummy": MUMMY,
    "Frost Wraith": WRAITH,
    "Glacial Scarab": SCARAB,
    "Frostfang Hound": HOUND,
    "Glacier Golem": GOLEM,
    "Icicle Gargoyle": GARGOYLE,
    "Aurora Wisp": WISP,
    "Frozen Revenant": REVENANT,
    "Rime Serpent": SERPENT,
    "Rime Serpent Below": SERPENT_BELOW,
    "Rime Colossus": COLOSSUS,
    "Aurora Matron": MATRON,
    "Frostfang Alpha": ALPHA,
}

# =================================================================================================
# shots (8x8, pointing right)

SHOT_GRIDS = {
    "Rime Shard": ("""
........
..wl....
.wllii..
wllliiin
.lliinn.
..in....
""", {}),
    "Steel Shard": ("""
........
..wl....
.wllii..
wllliiin
.lliinn.
..in....
""", {"l": "#c8d8f0", "i": "#7890b8", "n": "#34466a"}),
    "Frost Bolt": ("""
........
....lw..
..ilwww.
cillwwwl
.cilwwl.
...ill..
""", {}),
    "Tomb Snowflake": ("""
...w....
.w.l.w..
..lcl...
wllwllw.
..lcl...
.w.l.w..
...w....
""", {}),
    "Glacial Lance": ("""
........
.....wl.
nbiillww
nbiillww
.....wl.
""", {}),
    "Frost Axe": ("""
..llll..
.lwwlli.
.lwllii.
..lloi..
...o.i..
..o.....
.o......
o.......
""", {}),
    "Aurora Ribbon": ("""
......AA
AA...AAa
aAA.AAa.
.aAAAa..
..aaa...
""", {}),
    "Violet Ribbon": ("""
......PP
PP...PPp
pPP.PPp.
.pPPPp..
..ppp...
""", {}),
    "Aurora Spark": ("""
...A....
...A....
.A.w.A..
AAwwwAA.
.A.w.A..
...A....
...A....
""", {}),
    "Hailstone": ("""
........
..hHH...
.hHHHh..
.hHhhG..
.hhhGG..
..GGG...
""", {"G": "#8aa4c8"}),
    "Frost Fang": ("""
........
hhh.....
.hHHHh..
..hHHhlc
...hhl..
""", {}),
    "Wraith Wisp": ("""
........
....bl..
n.bbllw.
.nbblww.
n.bbll..
""", {"b": "#3a68b8", "l": "#bfe8ff"}),
    "Ice Boulder": ("""
..nbbn..
.nbiibn.
nbillibn
nbiiibbn
nbbibbbn
.nbbbbn.
..nnnn..
""", {}),
    "Frozen Soul": ("""
..PPP...
.PwwwP..
PwkwkwP.
.PwwwP..
..PpP...
.p.p.p..
""", {"P": "#9a9af0", "p": "#5a5aa8"}),
}


def shot(name):
    text, pal = SHOT_GRIDS[name]
    return paint(grid(text, 8), pal, 8)
