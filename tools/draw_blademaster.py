"""Draws the Blademaster: its own 8 by 8 sprite, its skins sold at the Armoire (four 8 by 8 at 200
gold, one 16 by 16 at 800), each with the dye mask that lets cloth and dyes colour it, and its
jackets' icons (the Blade Arts, tier 0 to 8, and the Jacket of Balance).

    python tools/draw_blademaster.py [--preview <png>]

Every figure carries two blades, and none is a recolour of another:

  Blademaster            black hair tied up in a crimson band whose ends fly behind, a violet coat
                         over a white collar, a gold sash, two steel blades
  Straw Hat Wanderer     a wide straw hat low over the eyes, a wind-worn teal cloak, plain blades
                         with a pale edge
  Oni Duelist            a horned crimson mask under wild white hair, a black coat, a rope belt,
                         blades lit red
  Snow Fox               white fox ears and a fox's white face with red markings, a pale blue
                         haori, blades of ice
  Viper                  a green hood with a cobra's flared neck and gold eyes, scaled mail, two
                         curved fangs of venom
  Asura of a Thousand Cuts  (16 by 16) a warlord in black lacquer laced with crimson, a great gold
                         crescent on his helm and a fanged half mask, a katana in each hand; the
                         blades that follow him float behind him (auras.rs)

The 8 by 8 figures are drawn in the classes' own layout (tools/draw_monk.py `LEGS`,
tools/draw_druid.py `paint`): five-wide faces with black eyes, the classes' skin colour, two tones a
material, the right hand's blade up column 7 (column 0 from behind) and the left hand's across from
it. The 16 by 16 is posed from its own parts in every frame, as the First White Star is
(tools/draw_white_star_skin.py `Frame`). Dyes: a figure's `mask` says which letters (8 by 8) or
materials (16 by 16) are cloth: red the main dye, green the accent.

The jackets' icons: a swordsman's coat, open at the collar over a sash, each cut and coloured for
its name: plain leather, a coat of shadow, riveted iron, a light one with a feather, one stained red,
one laced with gold, one wept on, one lit like the sky, one grown over with bloodrut; and half black
and half white for the Jacket of Balance.

Outputs (generated, don't edit):
- the Blademaster's block (index 19) in the client's doomed/images/players.png and playersMask.png;
- BlademasterSkins8x8.png, BlademasterSkins16x16.png and their masks, and
  BlademasterCoats16x16.png, in the client's custom/images, registered for the Rust client by
  tools/gen_rs_manifest.py ("blademasterSkins8", "blademasterSkins16", "blademasterCoats16x16");
- BlademasterSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML).
Type codes 0xE290 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue, and the
icons large.
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_druid as druid  # noqa: E402
import draw_monk as monk  # noqa: E402
import draw_pass_skins as passkins  # noqa: E402
import draw_white_star_skin as star  # noqa: E402

ROOT, ASSETS, IMAGES = monk.ROOT, monk.ASSETS, monk.IMAGES
BLADEMASTER_INDEX = 19
OUT_8 = os.path.join(IMAGES, "BlademasterSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "BlademasterSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "BlademasterSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "BlademasterSkinsMask16x16.png")
OUT_ICONS = os.path.join(IMAGES, "BlademasterCoats16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "BlademasterSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "BlademasterSkins.xml")]
BLADEMASTER = 0xD246
FIRST_TYPE = 0xE290


def shifted(parts, dx, dy):
    return [(x + dx, y + dy, ch) for x, y, ch in parts]


def blades(hand="s"):
    """The two blades in each pose: 'b' the steel, 'B' by the guard, 'x' its gleam, 'i' the light a
    cut leaves. Facing right the left hand's trails low behind."""
    right, left = [(7, 1, "b"), (7, 2, "b"), (7, 3, "B"), (7, 4, hand)], [(0, 1, "b"), (0, 2, "b"), (0, 3, "B"), (0, 4, hand)]
    low = [(0, 5, hand), (0, 6, "B"), (0, 7, "b")]
    cut = [(8, 4, "B"), (9, 4, "b"), (10, 4, "b"), (11, 4, "x"), (11, 3, "i"), (11, 2, "i"), (10, 1, "i"), (9, 0, "i"), (8, 0, "i"),
           (7, 4, hand), (6, 5, hand), (7, 6, "B"), (8, 6, "b"), (9, 7, "b"), (10, 7, "i")]
    return {
        "right": {
            "weapon": right + low,
            # walking, the arms swing: one down as the other comes up
            "steps": [shifted(right, 0, 1) + shifted(low, 1, -1)],
            # drawn back over the shoulder, both gleaming
            "raise": [(5, 0, "x"), (6, 0, "b"), (7, 1, "b"), (7, 2, "B"), (7, 3, hand), (0, 4, hand), (0, 3, "B"), (0, 2, "b"), (0, 1, "x")],
            "strike": cut,
        },
        "down": {
            "weapon": right + left,
            "steps": [shifted(right, 0, 1) + left, right + shifted(left, 0, 1)],
            "raise": [(7, 0, "x"), (7, 1, "b"), (7, 2, "B"), (7, 3, hand), (0, 0, "x"), (0, 1, "b"), (0, 2, "B"), (0, 3, hand)],
            # both brought down across each other
            "strike": [(0, 5, hand), (1, 6, "B"), (2, 7, "b"), (3, 7, "x"), (6, 5, hand), (5, 6, "B"), (4, 7, "b"), (0, 7, "i"),
                       (6, 7, "i"), (7, 6, "i"), (7, 5, "i")],
        },
        "up": {
            "weapon": right + left,
            "steps": [shifted(left, 0, 1) + right, left + shifted(right, 0, 1)],
            "raise": [(7, 0, "x"), (7, 1, "b"), (7, 2, "B"), (7, 3, hand), (0, 0, "x"), (0, 1, "b"), (0, 2, "B"), (0, 3, hand)],
            "strike": [(0, 3, hand), (0, 2, "B"), (1, 1, "b"), (2, 0, "x"), (7, 3, hand), (7, 2, "B"), (6, 1, "b"), (5, 0, "x"),
                       (3, 0, "i"), (4, 0, "i")],
        },
    }


def figure(name, look, colors, mask, right, down, up, hand="s"):
    """A figure with its two blades, posed in every frame: the arms swinging as it walks, the body
    leaning back and then into the cut."""
    base = {"b": 0xF2F6FF, "B": 0x9AA6BE, "x": 0xFFFFFF, "i": 0xA8E4FF, "l": 0x2A2028}
    held = blades(hand)
    fig = monk.figure(name, look, dict(base, **colors), mask, right, down, up, held)
    for way in ("right", "down", "up"):
        d = fig[way]
        body, legs = d["body"], d["legs"]
        poses = {i + 1: {"legs": legs[i + 1], "weapon": w} for i, w in enumerate(held[way]["steps"])}
        if way == "right":
            # back on the heel, then a long step in with the head over it
            poses[4] = {"legs": "l....l..", "weapon": d["raise"]}
            lean = ["." + r[:7] if r[7] == "." else r for r in body[:4]] + body[4:]
            poses[5] = {"body": lean, "legs": "l.....l.", "weapon": d["strike"]}
        else:
            wide = ".l...l.." if way == "down" else "..l...l."
            poses[4] = {"legs": wide, "weapon": d["raise"]}
            # sinking into it: the head a row lower
            low = ["........"] + body[:3] + body[4:]
            poses[5] = {"body": low if way == "down" else body, "legs": wide, "weapon": d["strike"]}
        d["poses"] = poses
    return fig


BLADEMASTER_LOOK = figure(
    "Blademaster", None,
    {"h": 0x3A3048, "H": 0x221A2E, "r": 0xE8304A, "R": 0xA01C34, "c": 0x7A3CC8, "C": 0x4C2086, "w": 0xF6F2FF,
     "y": 0xFFC840, "Y": 0xC08428},
    {"c": ("main", 1), "C": ("main", 2), "r": ("accent", 1), "R": ("accent", 2)},
    [".hhhh...",
     "rrrrrr..",
     "R.sgsg..",
     ".Hssss..",
     "ccwwccc.",
     ".CyyC...",
     ".cccCc.."],
    ["..hhhh..",
     ".rrrrr..",
     ".sgsgs..",
     ".sssss..",
     "ccwwwcc.",
     "..yyC...",
     ".cCcCc.."],
    ["..hhhh..",
     "..rrrrr.",
     "..hrRhh.",
     "..Hr.RH.",
     ".ccccccc",
     "...CyyC.",
     "..cCcCc."])

WANDERER = figure(
    "Straw Hat Wanderer", "breeze",
    {"h": 0xF0CC78, "H": 0xB88A40, "k": 0x5A4634, "c": 0x3E9C98, "C": 0x246460, "w": 0xE8DCC0, "W": 0xB8A480,
     "b": 0xE4FFF4, "i": 0xA0FFD8, "l": 0x4A3826},
    {"c": ("main", 1), "C": ("main", 2), "w": ("accent", 0), "W": ("accent", 2)},
    ["..hhh...",
     "hhhhhhh.",
     "HHHHHHH.",
     ".ksgsg..",
     "cccwwcc.",
     "Cc.wW...",
     "C.cccC.."],
    ["..hhh...",
     "hhhhhhh.",
     "HHHHHHH.",
     ".sgsgs..",
     "cwwwwcc.",
     "..cWc...",
     ".cCccC.."],
    ["...hhh..",
     ".hhhhhhh",
     ".HHHHHHH",
     "..kkkkk.",
     ".ccccwwc",
     "..cccCc.",
     "..cCccC."])

ONI = figure(
    "Oni Duelist", "oni",
    {"w": 0xF4F0F8, "W": 0xB8B0C8, "r": 0xD8283A, "R": 0x901828, "y": 0xFFD860, "f": 0xFFF6DC, "c": 0x3C3444, "C": 0x221C2A,
     "n": 0xE0B870, "b": 0xFF7A78, "B": 0xA82838, "x": 0xFFE8E0, "i": 0xFF4048},
    {"c": ("main", 1), "C": ("main", 2), "n": ("accent", 0)},
    [".ywwwy..",
     "wwwwww..",
     "wwrgrg..",
     "WwRrRf..",
     "cccrccc.",
     ".CnnC...",
     ".cccCc.."],
    [".y.w.y..",
     ".wwwww..",
     "wrgrgrw.",
     "WfRrRfW.",
     "ccrrrcc.",
     "..nnC...",
     ".cCcCc.."],
    ["..y.w.y.",
     "..wwwww.",
     ".wwwwwww",
     ".WwWwWwW",
     ".ccwWccc",
     "...CnnC.",
     "..cCcCc."])

FOX = figure(
    "Snow Fox", "kitsune",
    {"w": 0xFFFFFF, "W": 0xC4D0E8, "r": 0xE83A54, "p": 0xFFB0C0, "c": 0x8CC4F0, "C": 0x5488C0, "y": 0xE83A54, "Y": 0xA02038,
     "b": 0xB8F0FF, "B": 0x58B0E0, "i": 0xD8FAFF, "l": 0x44506C},
    {"c": ("main", 0), "C": ("main", 2), "y": ("accent", 1), "Y": ("accent", 2)},
    [".w..w...",
     ".wwwpw..",
     "Wwwgwg..",
     ".Wrwwg..",
     "cccwwcc.",
     "W.yYc...",
     "wWccCc.."],
    [".w...w..",
     ".wpwpw..",
     ".wgwgw..",
     ".rwgwr..",
     "ccwwwcc.",
     "..yYc...",
     ".cCcCc.."],
    ["..w...w.",
     "..wwwww.",
     "..wwwww.",
     "..WwWwW.",
     ".ccccccc",
     "...wWy..",
     "..cwWwc."], hand="w")

VIPER = figure(
    "Viper", "viper",
    {"h": 0x4CB04A, "H": 0x2C7038, "m": 0xD8E878, "c": 0x2E6E5C, "C": 0x1A4440, "y": 0xF0D048, "Y": 0xA88A28,
     "e": 0xFFD830, "b": 0xC8FF70, "B": 0x58A030, "x": 0xF8FFD0, "i": 0x98F040, "l": 0x1C3028},
    {"h": ("main", 1), "H": ("main", 2), "c": ("accent", 1), "C": ("accent", 2)},
    ["..hhhh..",
     ".hehhe..",
     "hhsgsg..",
     "hHssss..",
     "HhmmmHc.",
     ".CyYC...",
     ".cCcCc.."],
    ["..hhh...",
     ".heheh..",
     "hsgsgsh.",
     "hsssssh.",
     "chmmmhc.",
     "..CyC...",
     ".cCcCc.."],
    ["...hhh..",
     "..hhhhh.",
     ".hhyhyhh",
     ".hHhyhHh",
     ".cHhhhHc",
     "...CyC..",
     "..cCcCc."])

SMALL = [WANDERER, ONI, FOX, VIPER]

# --- the Asura of a Thousand Cuts, 16 by 16 -------------------------------------------------------

ASURA_MATERIALS = {
    # black lacquer plate
    "m": [(116, 112, 150), (66, 62, 92), (42, 38, 62), (22, 20, 34)],
    # crimson lacing, the half mask and the war skirt (the main dye)
    "r": [(255, 116, 104), (218, 44, 58), (150, 24, 46), (90, 14, 32)],
    # gold: the crescent, the rims, the belt (the accent)
    "g": [(255, 246, 176), (252, 206, 78), (196, 134, 40), (122, 78, 22)],
    # steel
    "s": [(255, 255, 255), (222, 232, 248), (158, 174, 206), (98, 112, 148)],
    # the grips, and the boots
    "d": [(96, 78, 92), (62, 48, 62), (40, 30, 42), (24, 18, 26)],
}
# lights and the face, never shaded: skin, its shade and eyes, the fangs, the blades' gleam
ASURA_GLOWS = {"k": (255, 201, 122), "j": (214, 152, 88), "e": (0, 0, 0), "w": (255, 250, 236), "x": (255, 255, 255), "z": (206, 226, 255)}
ASURA_MASK = {"r": "main", "g": "accent"}


def katana(x, top, length=8, bend=0):
    """A blade standing point up in column x, its tip leaning `bend` across, its guard and grip below."""
    parts = [(x + bend, top, "x")] + [(x, y, "s") for y in range(top + 1, top + length)]
    return parts + [(x, top + length, "g"), (x, top + length + 1, "d")]


ASURA = {
    "right": {
        "stand": [
            "..........gg....",
            "........g..gg...",
            ".....mm.gg..g...",
            "....mmmmmgggg...",
            "...mmmmmmmgGM...",
            "..mmmmmmmmmmMM..",
            "..mMmkkekkek....",
            "..MM.kkekkek....",
            "....mrrrrwrw....",
            "...ggmrrrrRM....",
            "..mmmmggmmgM....",
            "..mrrrmmmmmM....",
            "..mmmmggggGG....",
            "...rrrrrrrrR....",
            "...rrrrrrrrrR...",
            "....ddD..ddD....",
        ],
        "hold": katana(13, 2, 8) + [(12, 11, "mM"), (13, 10, "g"), (14, 11, "k")],
    },
    "down": {
        "stand": [
            "...g........g...",
            "...gg......gG...",
            "....gg.mm.gG....",
            "....mgggggGM....",
            "...mmmmggmmMM...",
            "..mmmmmmmmmmMM..",
            "..mmkekkkkekMM..",
            "...mkekkkkekM...",
            "....rwrrrrwR....",
            ".ggg.rrrrrR.gGG.",
            ".mmmmmgmmgmmmMM.",
            ".mrr.mmggmmM.rM.",
            ".kk.ggggrrgGG.kj",
            "....rrrrrrrrR...",
            "...rrrrR.rrrrR..",
            "...ddD....ddD...",
        ],
        "hold": katana(15, 2, 9) + katana(0, 2, 9),
    },
    "up": {
        "stand": [
            "...g........g...",
            "...gg......gG...",
            "....g..mm..G....",
            "....mmmmmmmM....",
            "...mmmmmmmmMM...",
            "..mmmmmmmmmmMM..",
            "..mgmmgmmgmmgM..",
            "..mmmmmmmmmmMM..",
            "...MMMMMMMMMM...",
            ".ggg.mmmmmM.gGG.",
            ".mmmmrrrrrrmmMM.",
            ".mrr.mrmmrmM.rM.",
            ".kk.ggggggGGG.kj",
            "....rrrrrrrrR...",
            "...rrrrrrrrrrR..",
            "...ddD....ddD...",
        ],
        "hold": katana(15, 2, 9) + katana(0, 2, 9),
    },
}
for _way, _d in ASURA.items():
    assert len(_d["stand"]) == 16 and all(len(_r) == 16 for _r in _d["stand"]), [(_way, i, len(r)) for i, r in enumerate(_d["stand"]) if len(r) != 16]


class Frame(star.Frame):
    """The White Star's frame, whose crescents of light can be cut in any colours, and which leaves
    the mask without them (`mask`)."""
    mask = False

    def arc(self, *args, colors=((255, 255, 255), (206, 226, 255), (255, 92, 96)), **kw):
        if Frame.mask:
            return self
        was, star.CUT = star.CUT, list(colors)
        try:
            return self.cut(*args, **kw)
        finally:
            star.CUT = was


def level(x, y, length, way=1):
    """A katana held level from the hand at (x, y), pointing right (`way` 1) or left."""
    parts = [(x, y, "k"), (x + way, y, "g")]
    return parts + [(x + way * i, y, "s") for i in range(2, length)] + [(x + way * length, y, "x")]


def slant(x, y, length, dx, dy):
    """A katana at a slant from the hand at (x, y)."""
    parts = [(x, y, "k"), (x + dx, y + dy, "g")]
    return parts + [(x + dx * i, y + dy * i, "s") for i in range(2, length)] + [(x + dx * length, y + dy * length, "x")]


def asura_right():
    d = ASURA["right"]
    body = passkins.shade(passkins.grid(d["stand"]))
    head, trunk = (0, 0, 16, 9), (0, 9, 12, 13)
    # the other blade, trailing low behind him
    behind = slant(2, 12, 4, -1, 1)[:4]
    stand = Frame().draw(behind).lay(body).draw(d["hold"])
    skirt = [(3, 13, "rrrrrrrrR")]

    one = Frame().draw(slant(3, 12, 4, -1, 1)[:4]).draw([(3, 14, "rrrR"), (2, 15, "ddD"), (9, 14, "rrR"), (10, 15, "ddD")])
    one.draw(skirt).lay(body, box=trunk).lay(body, box=head).draw(shifted(d["hold"], 0, 1))
    two = Frame().draw(slant(1, 12, 4, -1, 1)[:3]).draw([(3, 12, "rrrrrrrrR"), (4, 13, "rrrrrrR"), (5, 14, "rrrrrR"), (6, 15, "dddD")])
    two.lay(body, dy=-1, box=trunk).lay(body, dy=-1, box=head).draw(shifted(d["hold"], 0, -1))
    # both blades swept back over the shoulder, sunk low
    up = Frame().draw([(2, 14, "rrrR"), (1, 15, "ddD"), (9, 14, "rrrR"), (11, 15, "ddD")]).draw(shifted(skirt, -1, 0))
    up.lay(body, dx=-1, dy=1, box=(0, 9, 12, 13)).lay(body, dx=-1, dy=1, box=head)
    up.draw([(11, 10, "mM"), (12, 9, "mM"), (13, 7, "m"), (13, 8, "m")]).draw(level(13, 6, 11, -1)).draw([(11, 11, "mM")]).draw(slant(13, 11, 5, -1, -1)[:2])
    # through, two cells wide: the high blade across and the low one rising after it
    cut = Frame(wide=True).arc(9, 10, 20, 11, -100).arc(10, 8, 15, 8, 100, 8, thick=0.3)
    cut.draw([(3, 14, "rrrR"), (1, 15, "ddD"), (11, 14, "rrrR"), (13, 15, "ddD")]).draw(shifted(skirt, 1, 0))
    cut.lay(body, dx=2, dy=1, box=(0, 9, 12, 13)).lay(body, dx=2, dy=1, box=head)
    cut.draw([(12, 10, "mmM")]).draw(level(15, 10, 13)).draw([(11, 12, "mM")]).draw(level(13, 13, 10))
    return [stand, one, two, None, up, cut]


def asura_front(way):
    d = ASURA[way]
    body = passkins.shade(passkins.grid(d["stand"]))
    head, trunk = (2, 0, 14, 9), (4, 9, 12, 13)
    arm_l, arm_r = (0, 9, 4, 13), (12, 9, 16, 13)
    hand_r, hand_l = katana(15, 2, 9), katana(0, 2, 9)
    stand = Frame().lay(body).draw(hand_r + hand_l)

    def walk(legs, left, right, bob=0):
        f = Frame().draw(legs).draw([(4, 13, "rrrrrrrrR")])
        f.lay(body, box=trunk).lay(body, dy=left, box=arm_l).lay(body, dy=right, box=arm_r).lay(body, dy=bob, box=head)
        return f.draw(shifted(hand_r, 0, right) + shifted(hand_l, 0, left))

    one = walk([(3, 13, "rrrrR"), (3, 14, "ddD"), (9, 14, "rrrrR"), (10, 15, "ddD")], -1, 1)
    two = walk([(3, 14, "rrrrR"), (3, 15, "ddD"), (9, 13, "rrrrR"), (10, 14, "ddD")], 1, -1)
    wide = [(2, 14, "rrrR"), (1, 15, "ddD"), (10, 14, "rrrR"), (12, 15, "ddD"), (4, 13, "rrrrrrrrR")]
    # arms flung up, the blades crossed over the crescent
    up = Frame().draw(wide).lay(body, dy=1, box=(4, 9, 12, 13))
    up.draw([(1, 10, "ggm"), (1, 9, "mm"), (1, 8, "mm"), (12, 10, "gGM"), (13, 9, "mM"), (13, 8, "mM")]).lay(body, dy=1, box=head)
    up.draw(slant(1, 7, 7, 1, -1)).draw(slant(14, 7, 7, -1, -1))
    # and out to both sides, the light of both cuts under him (over him from behind)
    cut = Frame(wide=True)
    if way == "down":
        cut.arc(8, 6, 15, 9.5, 175, 20, thick=0.34)
    else:
        cut.arc(8, 11, 15, 10.5, -175, -12, thick=0.34)
    cut.draw(wide).lay(body, dy=1, box=(4, 9, 12, 13)).lay(body, dy=1, box=head)
    cut.draw([(1, 10, "ggm"), (1, 11, "mmm"), (12, 10, "gGM"), (12, 11, "mmM")])
    cut.draw(level(15, 12, 9)).draw(slant(1, 12, 3, 1, 1))
    return [stand, one, two, None, up, cut]


def asura_block(mask=False):
    """The Asura's 112 by 48 block; for the mask, its shading turned into the dyes' amounts and
    everything else left out."""
    passkins.MATERIALS = ASURA_MATERIALS
    passkins.GLOWS = ASURA_GLOWS
    shade = passkins.shade

    def mask_shade(g, *args):
        img = shade(g, *args)
        for y in range(img.height):
            for x in range(img.width):
                c = img.getpixel((x, y))
                if not c[3]:
                    continue
                which = ASURA_MASK.get(g[y][x].lower())
                # (what isn't cloth is kept black till the end, to cover the cloth behind it)
                to = druid.mask_color(which, ASURA_MATERIALS[g[y][x].lower()].index(c[:3])) if which else (0, 0, 0)
                img.putpixel((x, y), tuple(to) + (255,))
        return img

    Frame.mask = mask
    if mask:
        passkins.shade = mask_shade
    try:
        out = Image.new("RGBA", (passkins.CELL * 7, passkins.CELL * 3), (0, 0, 0, 0))
        for r, frames in enumerate((asura_right(), asura_front("down"), asura_front("up"))):
            for i, f in enumerate(frames):
                if f is not None:
                    out.paste(f.img, (i * passkins.CELL, r * passkins.CELL))
    finally:
        passkins.shade = shade
        Frame.mask = False
    if mask:
        for y in range(out.height):
            for x in range(out.width):
                if out.getpixel((x, y))[:3] == (0, 0, 0):
                    out.putpixel((x, y), (0, 0, 0, 0))
    return out


# name, gold, sheet, index, size, look
SKINS = [(s["name"], 200, "blademasterSkins8", i, None, s["look"]) for i, s in enumerate(SMALL)] + [
    ("Asura of a Thousand Cuts", 800, "blademasterSkins16", 0, passkins.SIZE, "asura")]

# --- the jackets' icons ---------------------------------------------------------------------------

ICON = 16
# the coat: 'a' its lit cloth, 'm' its cloth, 'd' its shaded side, 't' the trim, 'i' what's worn under
# it, 's' the sash and 'k' its knot, 'c' the cuffs
COAT = [
    "................",
    ".....tt..tt.....",
    "....ttt..ttt....",
    "..aamatiitammm..",
    ".aammmmtitmmmdd.",
    ".ammmmmmtmmmmmd.",
    ".ammdmmmtmmmdmd.",
    ".amd.ammtmmd.md.",
    ".amd.ammtmmd.md.",
    ".cc..skssssS.cc.",
    ".....akmtmmd....",
    "....aakmtmmmd...",
    "....ammmtmmmd...",
    "...aammm.tmmdd..",
    "...ttttt.ttttt..",
    "................",
]
# cloth (lit, base, shaded), trim, under, sash, cuffs, then what's its own: (x, y, colour)
COATS = [
    # Leather
    ((0xC08A58, 0x96643C, 0x684226), 0x7A4E2E, 0xE8DCC0, 0x4A3020, 0x5A3A24,
     [(6, 5, 0x684226), (6, 7, 0x684226), (10, 6, 0x4A3020)]),
    # Darkness: shadow curling off its hem
    ((0x5A4A80, 0x3A2E58, 0x221A38), 0x16101F, 0x8A70C8, 0x7A58C0, 0x16101F,
     [(2, 13, 0x3A2E58), (1, 14, 0x221A38), (13, 14, 0x221A38), (14, 13, 0x3A2E58), (8, 15, 0x221A38), (5, 15, 0x3A2E58)]),
    # Iron: riveted plates
    ((0xC8D0DC, 0x929CAE, 0x606A7E), 0x4A5264, 0x3A4050, 0x7A4E2E, 0xD8E0EC,
     [(3, 4, 0xF0F4FC), (12, 4, 0xD8E0EC), (6, 6, 0xF0F4FC), (10, 6, 0xF0F4FC), (6, 12, 0xF0F4FC), (10, 12, 0xF0F4FC), (3, 6, 0x606A7E)]),
    # Lightweight: a feather at the breast
    ((0xF4FCFF, 0xC0E4F4, 0x88B8D4), 0x5AA0D0, 0xFFFFFF, 0x58C8FF, 0xFFFFFF,
     [(11, 4, 0xFFFFFF), (12, 3, 0x58C8FF), (13, 2, 0xFFFFFF), (13, 3, 0xFFFFFF), (12, 4, 0xFFFFFF)]),
    # Murderous: splashed with it
    ((0x8A3A44, 0x5C2430, 0x3A141E), 0x24101A, 0xC8B8B0, 0xE02840, 0x24101A,
     [(5, 5, 0xE02840), (6, 6, 0xE02840), (6, 5, 0xE02840), (10, 11, 0xE02840), (11, 12, 0xE02840), (10, 12, 0xE02840), (3, 7, 0xE02840), (5, 15, 0xE02840)]),
    # Invincibility: laced with gold, a shield at the breast
    ((0x78A8FF, 0x3C6CDC, 0x24449C), 0xFFD860, 0xF4F0FF, 0xFFD860, 0xFFD860,
     [(5, 5, 0xFFF0B0), (6, 5, 0xFFD860), (5, 6, 0xFFD860), (6, 6, 0xC08A28), (10, 5, 0xFFD860), (2, 4, 0xFFD860), (13, 4, 0xFFD860)]),
    # Sorrows: tears along its collar and down its front
    ((0x98A0D8, 0x6068AC, 0x3C4278), 0xDCE4FF, 0x282C54, 0x9CE8FF, 0xDCE4FF,
     [(4, 3, 0x9CE8FF), (5, 4, 0xFFFFFF), (6, 7, 0x9CE8FF), (11, 5, 0x9CE8FF), (11, 6, 0xFFFFFF), (6, 12, 0x9CE8FF), (10, 11, 0x9CE8FF), (4, 15, 0x9CE8FF), (11, 15, 0x9CE8FF)]),
    # Skyfall: the sun on its breast, its light down to the hem
    ((0xFFE078, 0xFFA838, 0xE06A20), 0xFFF6C0, 0x3858B0, 0x3858B0, 0xFFF6C0,
     [(5, 5, 0xFFFFFF), (6, 5, 0xFFFFFF), (5, 6, 0xFFFFFF), (6, 6, 0xFFF6C0), (4, 5, 0xFFF6C0), (7, 5, 0xFFF6C0), (5, 4, 0xFFF6C0), (6, 7, 0xFFF6C0),
      (1, 1, 0xFFF6C0), (14, 1, 0xFFF6C0), (14, 12, 0xFFE078), (1, 12, 0xFFE078)]),
    # Bloodrut Nature: roots and red blooms over deep green
    ((0x6AC05A, 0x2E7A44, 0x18482E), 0x8A5A30, 0x1C1418, 0xD81E3C, 0x8A5A30,
     [(5, 4, 0xFF4860), (6, 4, 0xD81E3C), (5, 5, 0xD81E3C), (6, 6, 0x8A5A30), (7, 7, 0x8A5A30), (11, 10, 0xFF4860), (12, 11, 0xD81E3C), (10, 11, 0x8A5A30),
      (3, 5, 0x8A5A30), (2, 6, 0x8A5A30), (13, 5, 0xFF4860), (4, 1, 0x6AC05A), (11, 1, 0x6AC05A), (4, 15, 0x8A5A30), (12, 15, 0x8A5A30), (0, 10, 0xFF4860), (15, 10, 0xFF4860)]),
]


def hexc(c):
    return (c >> 16, c >> 8 & 255, c & 255, 255)


def coat(cloth, trim, under, sash, cuffs, own):
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    dark = darker(sash)
    tones = {"a": cloth[0], "m": cloth[1], "d": cloth[2], "t": trim, "i": under, "s": sash, "S": dark, "k": dark, "c": cuffs}
    for y, row in enumerate(COAT):
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), hexc(tones[ch]))
    for x, y, c in own:
        img.putpixel((x, y), hexc(c))
    return img


def darker(c):
    r, g, b, _ = hexc(c)
    return (r * 2 // 3) << 16 | (g * 2 // 3) << 8 | b * 2 // 3


def balance():
    """The Jacket of Balance: its left half black on white, its right white on black."""
    black = ((0x5C5C70, 0x343444, 0x1C1C28), 0xF4F4FC, 0x9090A8, 0xF4F4FC, 0xF4F4FC, [(6, 6, 0xF4F4FC)])
    white = ((0xFFFFFF, 0xDCDCE8, 0xA0A0B8), 0x1C1C28, 0x9090A8, 0x1C1C28, 0x1C1C28, [(10, 6, 0x1C1C28)])
    out = coat(*black)
    out.paste(coat(*white).crop((8, 0, 16, 16)), (8, 0))
    return out


def put_block(path, block):
    """The Blademaster's block in a player sheet, replacing what was there."""
    sheet = Image.open(path).convert("RGBA")
    sheet.paste(block, (0, BLADEMASTER_INDEX * 24))
    sheet.save(path)


def main():
    own, own_mask = druid.paint(BLADEMASTER_LOOK), druid.paint(BLADEMASTER_LOOK, mask=True)
    put_block(monk.PLAYERS, own)
    put_block(monk.PLAYERS_MASK, own_mask)
    small = Image.new("RGBA", (56, 24 * len(SMALL)), (0, 0, 0, 0))
    small_mask = small.copy()
    for i, skin in enumerate(SMALL):
        small.paste(druid.paint(skin), (0, i * 24))
        small_mask.paste(druid.paint(skin, mask=True), (0, i * 24))
    small.save(OUT_8)
    small_mask.save(OUT_8_MASK)
    big, big_mask = asura_block(), asura_block(mask=True)
    big.save(OUT_16)
    big_mask.save(OUT_16_MASK)
    icons = Image.new("RGBA", (ICON * (len(COATS) + 1), ICON), (0, 0, 0, 0))
    for t, c in enumerate(COATS):
        icons.paste(coat(*c), (t * ICON, 0))
    icons.paste(balance(), (len(COATS) * ICON, 0))
    icons.save(OUT_ICONS)
    root = ET.Element("Objects")
    for i, (name, gold, sheet, index, size, look) in enumerate(SKINS):
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % (FIRST_TYPE + i), "id": name})
        druid.sub(o, "DisplayId", name)
        druid.sub(o, "Skin")
        druid.sub(o, "Class", "Skin")
        at = druid.sub(o, "AnimatedTexture")
        druid.sub(at, "File", sheet)
        druid.sub(at, "Index", index)
        druid.sub(o, "PlayerClassType", "0x%04x" % BLADEMASTER)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        if size:
            druid.sub(o, "Size", size)
        druid.sub(o, "SkinLook", look)
    ET.indent(root, "\t")
    text = ("<!-- The Blademaster's skins sold at the Armoire: generated by tools/draw_blademaster.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Blademaster, {len(SKINS)} skins and {len(COATS) + 1} jackets")
    if "--preview" in sys.argv:
        root_, ext = os.path.splitext(sys.argv[sys.argv.index("--preview") + 1])
        stack = Image.new("RGBA", (56, own.height + small.height), (0, 0, 0, 0))
        stack_mask = stack.copy()
        for img, a, b in ((stack, own, small), (stack_mask, own_mask, small_mask)):
            img.paste(a, (0, 0))
            img.paste(b, (0, a.height))
        for name, sheet, mask, scale in (("-8", stack, stack_mask, 8), ("-16", big, big_mask, 6)):
            wide = Image.new("RGBA", (sheet.width * 2 + 8, sheet.height), (0, 0, 0, 0))
            wide.paste(sheet, (0, 0))
            wide.paste(druid.dyed(sheet, mask, (200, 40, 40), (60, 120, 240)), (sheet.width + 8, 0))
            passkins.preview(wide, root_ + name + ext, scale=scale)
        passkins.preview(icons, root_ + "-icons" + ext, scale=6)


if __name__ == "__main__":
    main()
