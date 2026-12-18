"""Draws the Beachzone's party: its guests, the games' things, the dance floor and the shots.

    python tools/draw_beachzone.py [--preview <png>]

Everything is drawn here by hand but Captain Pinch, who is the Giant Crab (chars16x16dEncounters,
row 7) with a blue shell and a captain's hat.

Writes, in client/src/kabam/rotmg/assets/custom/images: BeachzoneChars8x8.png (a row of 56x8 each),
BeachzoneChars16x16.png (a row of 112x16 each), BeachzoneObjects8x8.png (16 a row) and
BeachzoneObjects16x16.png (8 a row). Their objects are in xml/custom/Beachzone.xml. It needs Pillow.
"""
import argparse
import colorsys
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(ASSETS, "custom", "images")

C = {k: tuple(int(v[i:i + 2], 16) for i in (0, 2, 4)) + (255,) for k, v in {
    "k": "0d0d12", "K": "33333d", "w": "ffffff", "W": "cfd8e6",
    "r": "e8402c", "R": "a8241c", "o": "ffa53a", "O": "d8741c", "y": "ffe45a", "Y": "d8ae2a",
    "p": "ff5fb0", "P": "c22f80", "b": "3a8cf0", "B": "1f56b8", "g": "4ed04a", "G": "2a8a34",
    "s": "f0765a", "S": "c4503e", "f": "ffc97a", "F": "d89a52", "n": "8a5632", "N": "5c3620",
    "c": "62d8e8", "C": "2c9cc0", "a": "7f9bb4", "A": "566f8c", "e": "b9cbdb", "v": "9a5cf0", "V": "5f32b4",
    "t": "c88a4a", "T": "96602e", "d": "f2d492", "D": "d8b066",
}.items()}


def art(rows, w=None):
    rows = [r for r in rows.strip("\n").split("\n")]
    w = w or max(len(r) for r in rows)
    im = Image.new("RGBA", (w, len(rows)), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c not in ". ":
                im.putpixel((x, y), C[c])
    return im


def recolour(im, swap):
    out = im.copy()
    table = {C[a]: C[b] for a, b in swap.items()}
    out.putdata([table.get(p, p) for p in out.getdata()])
    return out


def walk(stand, feet):
    """Two steps from a standing figure: one foot up, then the other; the body bobs a pixel."""
    w, h = stand.size
    body, legs = stand.crop((0, 0, w, h - feet)), stand.crop((0, h - feet, w, h))
    steps = []
    for side in (0, 1):
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        im.paste(body, (0, 0))
        for x in range(w):
            up = (x < w // 2) == (side == 0)
            for y in range(feet):
                p = legs.getpixel((x, y))
                if p[3]:
                    im.putpixel((x, max(0, h - feet + y - (1 if up and y == feet - 1 else 0))), p)
        steps.append(im)
    return steps


def row(size, stand, steps, wind, strike):
    """stand, two steps, a space, the wind-up and the strike (two cells wide)."""
    im = Image.new("RGBA", (size * 7, size), (0, 0, 0, 0))
    for i, f in ((0, stand), (1, steps[0]), (2, steps[1]), (4, wind), (5, strike)):
        im.paste(f, (i * size, 0))
    return im


# ---- 8x8 figures -------------------------------------------------------------------------------

CRAB = art("""
r..py..r
rr.yp.rr
.rkrrkr.
.rrrrrr.
rrooooRr
r.rRRr.r
R.R..R.R
........""")
CRAB_UP = art("""
r..py..r
rr.yp.rr
.rkrrkr.
.rrrrrr.
rrooooRr
r.rRRr.r
.R.RR.R.
........""")
CRAB_SNIP = art("""
...py..r.r......
...yp..rrr......
rrkrrkr.r.......
.rrrrrrrr.......
rrooooRr........
r.rRRr.r........
R.R..R.R........
................""")
CRAB_OVER = art("""
........
........
R.R..R.R
r.rRRr.r
rrooooRr
.rrrrrr.
rrkrrkrr
r..yp..r""")
CRAB_OVER2 = art("""
........
........
.R.RR.R.
r.rRRr.r
rrooooRr
.rrrrrr.
rrkrrkrr
r..yp..r""")
TOURIST = art("""
..dddd..
dddddddd
..kkkk..
..ssss..
sbwbbwbs
S.bwbb.S
..yyyy..
..S..S..""")
TOURIST_WIND = art("""
..dddd..
dddddddd
..kkkk..
..ssss.w
sbwbbwsw
S.bwbb..
..yyyy..
..S..S..""")
TOURIST_SPRAY = art("""
..dddd..........
dddddddd........
..kkkk..........
..ssss..........
sbwbbwssww.w.W..
S.bwbb...w..w...
..yyyy..........
..S..S..........""")
MONKEY = art("""
.nnnn...
nkffkn.n
nffffn.n
.nNNn..n
nnnnnnn.
f.nnn.f.
..nnn...
..N.N...""")
MONKEY_WIND = art("""
.nnnn.NN
nkffkn.f
nffffnn.
.nNNn..n
nnnnnnn.
f.nnn...
..nnn...
..N.N...""")
MONKEY_THROW = art("""
.nnnn...........
nkffkn..........
nffffn.n........
.nNNn..nnf..NN..
nnnnnnn.....NT..
f.nnn...........
..nnn...........
..N.N...........""")
SHARK = art("""
...A....
..Aaa...
.aaaaaa.
.akaakaa
.aweewa.
A.eeea.A
yyyyyyyy
.oppppo.""")
SHARK_BITE = art("""
...A............
..Aaa...........
.aaaaaaa........
.akaakaaa.......
.aaeRRRw........
A.eewrrw........
yyyyyyyyy.......
.oppppo.........""")
DANCER = art("""
..oOOo..
.bbbbbb.
kkkkkkkk
.bBrrBb.
.brwwrb.
k.BBBB.k
p..kk..p
..k..k..""")
DANCER_UP = art("""
p.oOOo.p
kbbbbbbk
kkkkkkkk
.bBrrBb.
.brwwrb.
..BBBB..
...kk...
..k..k..""")
DANCER_SHAKE = art("""
..oOOo..........
.bbbbbb.........
kkkkkkkk........
.bBrrBb..pp.....
.brwwrbkkpp.....
k.BBBB..........
p..kk...........
..k..k..........""")


def chars8():
    rows = [
        row(8, CRAB, (CRAB_UP, CRAB), CRAB_UP, CRAB_SNIP),
        row(8, CRAB_OVER, (CRAB_OVER2, CRAB_OVER), CRAB_OVER2, CRAB_OVER),
        row(8, TOURIST, walk(TOURIST, 1), TOURIST_WIND, TOURIST_SPRAY),
        row(8, MONKEY, walk(MONKEY, 1), MONKEY_WIND, MONKEY_THROW),
        row(8, SHARK, (SHARK, SHARK), SHARK, SHARK_BITE),
    ]
    masks = [{}, {"b": "p", "B": "P", "o": "y", "O": "Y", "r": "v", "p": "g"}, {"b": "g", "B": "G", "o": "p", "O": "P", "p": "y"},
             {"b": "o", "B": "O", "o": "c", "O": "C", "r": "b", "p": "r"}]
    for m in masks:
        a, u, s = (recolour(x, m) for x in (DANCER, DANCER_UP, DANCER_SHAKE))
        rows.append(row(8, a, (u, a), u, s))
    return stack(rows)


# ---- 16x16 figures -----------------------------------------------------------------------------

KAHUNA = art("""
.......AA.......
......AAa.......
.....Aaaaaa.....
...Aaaaaaaaaa...
..Aaaaaaaaaaaa..
..akkkkaakkkka..
..akwkkkkwkkka..
..aakkeeeekkaa..
..aeeeeeeeeeea..
..aRwRwRwRwRea..
A..eRRrrrRRee..A
AA.ppyyppyypp.AA
.Aapyeeeeeypaa..
..a.eeeeeeee.a..
...aaeeeeeaa....
....AA...AA.....""")
KAHUNA_STEP = art("""
................
.......AA.......
......AAa.......
.....Aaaaaa.....
...Aaaaaaaaaa...
..Aaaaaaaaaaaa..
..akkkkaakkkka..
..akwkkkkwkkka..
..aakkeeeekkaa..
..aeeeeeeeeeea..
A.aRwRwRwRwRea.A
AA.eRRrrrRRee.AA
.Aappyyppyyppaa.
..apyeeeeeyp.a..
...aaeeeeeaa....
...AA.....AA....""")
KAHUNA_BITE = art("""
.......AA.......................
......AAa.......................
.....Aaaaaaaa...................
...Aaaaaaaaaaaaa................
..Aaaaaaaaaaaaaaaa..............
..aaakkkkaakkkkaaaa.............
..aaakwkkkkwkkkaaww.............
..aaaakkeewwRwwRwwRw............
..aaeeeeeeRRRRRRRRR.............
A.aeeeeeeeRRrrrrrRR.............
AA.eeeeeeewwRwwRww..............
.Aappyyppyyppeeeee..............
..apyeeeeeypaaa.................
..a.eeeeeeee.a..................
...aaeeeeeaa....................
....AA...AA.....................""")
BARKEEP = art("""
....g..GG..g....
.g.GGggggggGG.g.
..GggggggggggG..
...TTTTTTTTTT...
..TttttttttttT..
..twwwttttwwwt..
..twrkttttkrwt..
..ttwtTttTtwtt..
..tttttTTttttt..
..tRwwRwwRwwRt..
..tRRwRRwRRwRt..
...TTTTTTTTTT...
.T.wwwkrrkwww.T.
.t.wwwwkkwwww.t.
..twwwwkkwwwwt..
....NN....NN....""")
BARKEEP_WIND = art("""
....g..GG..g.WW.
.g.GGggggggGGee.
..GggggggggggGee
...TTTTTTTTTT.t.
..TttttttttttTt.
..twwwttttwwwtT.
..twrkttttkrwt..
..ttwtTttTtwtt..
..tttttTTttttt..
..tRwwRwwRwwRt..
..tRRwRRwRRwRt..
...TTTTTTTTTT...
.T.wwwkrrkwww...
.t.wwwwkkwwww...
..twwwwkkwwww...
....NN....NN....""")
BARKEEP_POUR = art("""
....g..GG..g....................
.g.GGggggggGG.g.................
..GggggggggggG..................
...TTTTTTTTTT...................
..TttttttttttT..................
..twwwttttwwwt........p.........
..twrkttttkrwt...WWee..p.y......
..ttwtTttTtwttTttWeee.pp........
..tttttTTttttt...WWee..y.p......
..tRwwRwwRwwRt........p.........
..tRRwRRwRRwRt..................
...TTTTTTTTTT...................
.T.wwwkrrkwww...................
.t.wwwwkkwwww...................
..twwwwkkwwww...................
....NN....NN....................""")
TOTEM = art("""
...y..oy..o.....
....oyrroy......
...oyrwwryo.....
...TTTTTTTT.....
..TttttttttT....
..twkttttwkt....
..ttwtTTtwtt....
..tRRwRRwRRt....
...TTTTTTTT.....
..GggGggGggG....
..TttttttttT....
..tyyttttyyt....
..tyktttTyktt...
..tttRRRRttt....
...TRwRRwRT.....
...NNNNNNNN.....""")
TOTEM_FLARE = art("""
....o.yy.o......
...oyorroyo.....
..oyrrwwrryo....
...TTTTTTTT.....
..TttttttttT....
..twrttttwrt....
..ttwtTTtwtt....
..tRRwRRwRRt....
...TTTTTTTT.....
..GggGggGggG....
..TttttttttT....
..tyyttttyyt....
..tyrtttTyrtt...
..tttRRRRttt....
...TRwRRwRT.....
...NNNNNNNN.....""")


def beach_ball(turn):
    """A ball of six coloured gores round a white cap, turned by `turn` sixths of a gore pair."""
    import math
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    cx = cy = 7.5
    cap = (cx - 2.4 * math.cos(turn), cy - 2.4 * math.sin(turn))
    for y in range(16):
        for x in range(16):
            d = math.hypot(x - cx, y - cy)
            if d > 7.6:
                continue
            if math.hypot(x - cap[0], y - cap[1]) < 1.7:
                c = C["w"]
            else:
                a = (math.atan2(y - cap[1], x - cap[0]) - turn) % (2 * math.pi)
                c = C["rwbwyw"[int(a / (math.pi / 3)) % 6]]
            shade = 0.72 if d > 6.4 and (x - cx) + (y - cy) > 1 else 0.87 if (x - cx) + (y - cy) > 5 else 1
            im.putpixel((x, y), tuple(int(v * shade) for v in c[:3]) + (255,))
    return im


def captain():
    sheet = Image.open(os.path.join(ASSETS, "prod", "images", "chars16x16dEncounters.png")).convert("RGBA")
    im = sheet.crop((0, 7 * 16, 112, 8 * 16))
    px = im.load()
    for y in range(16):
        for x in range(112):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s > 0.35 and (h < 0.07 or h > 0.93):
                px[x, y] = tuple(int(c * 255) for c in colorsys.hsv_to_rgb(0.60, min(1, s * 0.85), min(1, v * 1.12))) + (a,)
            elif s > 0.3 and h < 0.17:
                px[x, y] = tuple(int(c * 255) for c in colorsys.hsv_to_rgb(0.12, 0.45, min(1, v * 1.2))) + (a,)
    hat = art("""
.wwwww.
wwwywww
.BBBBB.
kkkkkkk""")
    for cell, (x, y) in {0: (2, 3), 1: (2, 4), 2: (2, 3), 4: (2, 3), 5: (2, 4)}.items():
        im.alpha_composite(hat, (cell * 16 + x, y))
    return im


def chars16():
    cap = captain()
    over = Image.new("RGBA", (112, 16), (0, 0, 0, 0))
    for c in range(7):
        # (on its back: legs in the air)
        over.paste(cap.crop((0, 0, 16, 16)).transpose(Image.FLIP_TOP_BOTTOM), (c * 16, 0)) if c in (0, 1, 2, 4, 5) else None
    import math
    balls = [beach_ball(i * math.pi / 2) for i in range(4)]
    return stack([
        cap, over,
        row(16, KAHUNA, (KAHUNA_STEP, KAHUNA), KAHUNA_STEP, KAHUNA_BITE),
        row(16, BARKEEP, walk(BARKEEP, 1), BARKEEP_WIND, BARKEEP_POUR),
        row(16, TOTEM, (TOTEM_FLARE, TOTEM), TOTEM_FLARE, TOTEM_FLARE),
        row(16, balls[0], (balls[1], balls[2]), balls[3], balls[0]),
    ])


# ---- things ------------------------------------------------------------------------------------

def tile(base, light, dark, spark=False):
    """A dance floor square: a bevelled pane, lit ones with a glint."""
    im = Image.new("RGBA", (8, 8))
    for y in range(8):
        for x in range(8):
            c = dark if x == 7 or y == 7 else light if x == 0 or y == 0 else base
            if spark and (x, y) in ((2, 2), (3, 2), (2, 3), (5, 5)):
                c = (255, 255, 255)
            im.putpixel((x, y), c + (255,))
    return im


def scale(c, f):
    return tuple(min(255, int(v * f)) for v in c)


FLOOR = [(255, 95, 176), (58, 140, 240), (78, 208, 74), (255, 214, 70)]


def confetti(c):
    a, b = scale(c, 1), scale(c, 0.72)
    im = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    for y, r in enumerate(("........", "...ab...", "..aawb..", ".aawwab.", ".baaaab.", "..baab..", "...bb...", "........")):
        for x, ch in enumerate(r):
            if ch != ".":
                im.putpixel((x, y), ({"a": a, "b": b, "w": (255, 255, 255)}[ch]) + (255,))
    return im


SAND, RAKED, LINE = (247, 205, 112), (238, 192, 96), (250, 250, 244)


def court(lines):
    im = Image.new("RGBA", (8, 8))
    for y in range(8):
        for x in range(8):
            c = SAND if (x + y) % 4 else RAKED
            if ("h" in lines and y in (3, 4)) or ("v" in lines and x in (3, 4)):
                c = LINE
            im.putpixel((x, y), c + (255,))
    return im


COCONUT = art("""
........
..NNNN..
.NnnnnN.
.NnknkN.
.NnnnnN.
.NNnkNN.
..NNNN..
........""")
CLAW = art("""
........
..rrr...
.rrRrrr.
rrR.....
rrR.....
.rrRrrr.
..rrr...
........""")
LOTION = art("""
........
...ww...
..wwwW..
.wwwwwW.
.wwwwWW.
..wWWW..
........
........""")
ICE = art("""
........
.wwwwwc.
.wccccC.
.wcwccC.
.wccccC.
.wccccC.
.cCCCCC.
........""")
NOTE = art("""
...kkkk.
...kvvk.
...k..k.
...k..k.
.kkk.kk.
kvvkkvvk
kvvkkvvk
.kk..kk.""")
WAVE = art("""
.ccw....
CCccww..
.CCccwww
..CCccww
..CCccww
.CCccwww
CCccww..
.ccw....""")
TOOTH = art("""
........
www.....
wwwwww..
Wwwwwwww
Wwwwwwww
wwwwww..
WWW.....
........""")


def glass(a, b):
    return recolour(art("""
....gy..
wo...gg.
wooooow.
wooooow.
.wOOOw..
..wOw...
...w....
..www..."""), {"o": a, "O": b})


COUNTER = art("""
tttttttt
TTTTTTTT
NtNttNtN
NtNttNtN
NtNttNtN
NtNttNtN
NtNttNtN
NNNNNNNN""")
COUNTER_DRINKS = art("""
.p.wby..
.ppwbyy.
tttttttt
TTTTTTTT
NtNttNtN
NtNttNtN
NtNttNtN
NNNNNNNN""")
STOOL = art("""
........
.rrrrrr.
.RRRRRR.
..T..T..
..T..T..
.TTTTTT.
.T....T.
.T....T.""")
TORCH = """
................
................
................
................
......TTTT......
.....TttttT.....
......TTTT......
.......tT.......
.......tT.......
......GgGG......
.......tT.......
.......tT.......
.......tT.......
.......tT.......
......ttTT......
.....NNNNNN....."""
TORCH_LIT = ["""
.......y........
......yoy.......
.....yorroy.....
.....oywwyo.....""", """
........y.......
.....y.oy.......
.....oyrroy.....
....yoywwyo.....""", """
......y.........
.......yoy......
....yoryroy.....
.....oywwyoy...."""]
SPEAKER = art("""
................
.KKKKKKKKKKKKK..
.KkkkkkkkkkkkK..
.KkkkaAAakkkkK..
.KkkaAkkAakkkK..
.KkkaAkkAakkkK..
.KkkkaAAakkkkK..
.KkkkkkkkkkkkK..
.KkkaaAAAAakkK..
.KkaAAkkkAAakK..
.KkaAkkwkkAakK..
.KkaAkkkkkAakK..
.KkaAAkkkAAakK..
.KkkaaAAAaakkK..
.KKKKKKKKKKKKK..
................""")


def board(a, b):
    return recolour(art("""
.......oo.......
......oooo......
.....oowwoo.....
.....oowwoo.....
....ooowwooo....
....ooowwooo....
....OOOwwOOO....
....ooowwooo....
....OOOwwOOO....
....ooowwooo....
....ooowwooo....
.....oowwoo.....
.....oowwoo.....
......oooo......
...DDddooddDD...
....DDDDDDDD...."""), {"o": a, "O": b})


def stack(rows):
    im = Image.new("RGBA", (rows[0].width, sum(r.height for r in rows)), (0, 0, 0, 0))
    y = 0
    for r in rows:
        im.paste(r, (0, y))
        y += r.height
    return im


def grid(cells, size, across):
    im = Image.new("RGBA", (size * across, size * -(-len(cells) // across)), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        if c is not None:
            im.paste(c, (i % across * size, i // across * size))
    return im


def objects8():
    dim = [tile(scale(c, 0.5), scale(c, 0.62), scale(c, 0.36)) for c in FLOOR]
    lit = [tile(c, scale(c, 1.25), scale(c, 0.8), True) for c in FLOOR]
    off = tile((44, 42, 60), (58, 56, 78), (30, 28, 42))
    hot = tile((255, 244, 214), (255, 255, 255), (255, 196, 120), True)
    rim = tile((176, 118, 62), (206, 148, 84), (126, 80, 40))
    return grid(dim + lit + [off, hot, rim, court(""), court("h"), court("v"), court("hv"), None,
                             # 0x10: the shots
                             *(confetti(c) for c in FLOOR), COCONUT, CLAW, LOTION, ICE, NOTE, WAVE, TOOTH, None, None, None, None, None,
                             # 0x20: the cocktails, the bar
                             glass("p", "P"), glass("c", "C"), glass("g", "G"), glass("o", "O"), COUNTER, COUNTER_DRINKS, STOOL], 8, 16)


def objects16():
    pole = TORCH.strip("\n").split("\n")
    lit = [art("\n".join(f.strip("\n").split("\n") + pole[4:])) for f in TORCH_LIT]
    return grid([art(TORCH), *lit, SPEAKER, board("p", "P"), board("c", "C"), board("y", "Y")], 16, 8)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview", help="also write the sheets enlarged on one picture")
    a = ap.parse_args()
    sheets = {"BeachzoneChars8x8.png": chars8(), "BeachzoneChars16x16.png": chars16(),
              "BeachzoneObjects8x8.png": objects8(), "BeachzoneObjects16x16.png": objects16()}
    for name, im in sheets.items():
        im.save(os.path.join(IMAGES, name))
        print("wrote", name, im.size)
    if a.preview:
        k = 6
        out = Image.new("RGBA", (max(i.width for i in sheets.values()) * k, sum(i.height * k + 10 for i in sheets.values())), (214, 176, 96, 255))
        y = 0
        for im in sheets.values():
            b = im.resize((im.width * k, im.height * k), Image.NEAREST)
            out.paste(b, (0, y), b)
            y += b.height + 10
        out.save(a.preview)


if __name__ == "__main__":
    main()
