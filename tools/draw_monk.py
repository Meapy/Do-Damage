"""Draws the Monk: its own 8 by 8 sprite, its skins sold at the Armoire (four 8 by 8 at 200 gold,
two 16 by 16 at 800), each with the dye mask that lets cloth and dyes colour it, its fountains'
icons (the Flowing Strike, tier 0 to 8) and its fists' chi strikes (their shots, tier 0 to 15).

    python tools/draw_monk.py [--preview <png>]

Every figure is its own drawing, not a recolour:

  Monk                   a shaven head with a topknot, a saffron robe with a crimson sash over one
                         shoulder, prayer beads at the throat, hands wrapped in white cloth
  Iron Lotus             black hair bound in a topknot round a pink lotus, a crimson robe crossed
                         by a saffron sash, fists ringed in gold
  Stormfist Disciple     ragged black hair, a white headband whose tails stream behind, a
                         storm-blue gi with a white collar and black belt, fists of blue light
  Ember Fist             hair standing up like flame, a black gi with a red collar and belt,
                         fists burning
  Jade Wanderer          a wide straw hat shading the eyes, a jade-green robe, a string of jade
                         beads, a gourd at the hip
  Celestial Grandmaster  (16 by 16) a small old master: a bald dome, long white brows over eyes
                         glowing sky blue, a white beard to the belt, wide sleeves, a robe of
                         twilight violet scattered with gold stars, a sky sash
  Thousand-Palm Avatar   (16 by 16) a Monk become more, broad and bare-chested: burnished bronze
                         skin, a gold diadem round the topknot, a third eye open on the brow, a
                         second pair of arms raised with palms burning gold, a golden collar, a
                         crimson shawl, gold armlets, a saffron sash over crimson trousers

The skins are drawn in the classes' own layout (players.png, as the King's are in
tools/draw_king.py): five-wide faces with black eyes, the classes' skin colour, two tones a
material; the 16 by 16 at the Eclipse King's proportions, a head half the figure's width.

The skins' effects (the Rust client's auras.rs, by their `<SkinLook>`): the Lotus's petals
drifting and a lotus under its feet, the Stormfist's sparks jumping between its hands, the Ember
Fist's flames at its fists and rising embers, the Wanderer's mist and falling bamboo leaves, the
Grandmaster's bead halo turning, its eyes' glow and golden lotuses in its steps, the Avatar's
wheel of golden palms turning behind it, its third eye's light and the chi rising off its hands.

The 8 by 8 figures are painted as the Druid's are (tools/draw_druid.py `paint`), the 16 by 16 as
the Realm Pass's skins are (tools/draw_pass_skins.py `block`). Dyes: a figure's `mask` says which
letters (8 by 8) or materials (16 by 16) are cloth: red the main dye, green the accent.

The fountains' icons: a ring of prayer beads round an open palm of water, the water in the colour
its strike is drawn in (the server's `Player.FlowColors`), the beads wood (T0-T2), jade (T3-T5)
and gold (T6-T8), more ornament with each tier.

Outputs (generated, don't edit):
- the Monk's block (index 30) in the client's doomed/images/players.png and playersMask.png;
- MonkSkins8x8.png, MonkSkins16x16.png and their masks, and MonkFountains16x16.png, in the
  client's custom/images, registered for the Rust client by tools/gen_rs_manifest.py
  ("monkSkins8", "monkSkins16", "monkFountains16x16");
- MonkSkins.xml in source/Shared/resources/xml/custom and the client's custom/xmls (the Rust
  client's RS_ONLY_OBJECT_XML);
- MonkStrikes8x8.png ("monkStrikes8x8") and MonkStrikes.xml (both places, types 0xE228-0xE237):
  the chi strikes, the projectiles the fists fire.
Type codes 0xE220 on, fixed here (characters keep their skin by type: never renumber one). Needs
Pillow. `--preview` also saves the sheets as the game draws them, each dyed red and blue, and the
icons large.
"""
import math
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import draw_druid as druid  # noqa: E402
import draw_pass_skins as passkins  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "client", "src", "kabam", "rotmg", "assets")
IMAGES = os.path.join(ASSETS, "custom", "images")
PLAYERS = os.path.join(ASSETS, "doomed", "images", "players.png")
PLAYERS_MASK = os.path.join(ASSETS, "doomed", "images", "playersMask.png")
MONK_INDEX = 30
OUT_8 = os.path.join(IMAGES, "MonkSkins8x8.png")
OUT_8_MASK = os.path.join(IMAGES, "MonkSkinsMask8x8.png")
OUT_16 = os.path.join(IMAGES, "MonkSkins16x16.png")
OUT_16_MASK = os.path.join(IMAGES, "MonkSkinsMask16x16.png")
OUT_ICONS = os.path.join(IMAGES, "MonkFountains16x16.png")
OUT_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "MonkSkins.xml"),
           os.path.join(ASSETS, "custom", "xmls", "MonkSkins.xml")]
MONK = 0xD252
FIRST_TYPE = 0xE220

# --- the 8 by 8 figures ---------------------------------------------------------------------------
# `mask`: letter -> ("main" or "accent", how lit: 0 lit, 1 its base, 2 shadow)

MONK_LOOK = {
    "name": "Monk",
    "colors": {
        "k": 0x2A1A10, "s": 0xF0BC90, "S": 0xC08660, "e": 0x1A1010, "b": 0x6A3E1C, "o": 0xF0962E,
        "O": 0xB0601A, "r": 0xD0342C, "R": 0x8A1E1C, "w": 0xF4EEE0, "l": 0x3A2818, "c": 0xFFE9A0,
    },
    "mask": {"o": ("main", 0), "O": ("main", 2), "r": ("accent", 1), "R": ("accent", 2)},
    "right": {
        "body": ["...kk...",
                 "..ssss..",
                 "..Ssse..",
                 "..bSsb..",
                 ".ooroo..",
                 ".oOoro..",
                 ".oOoOr.."],
        "legs": [".l..l...", "..ll...."],
        "weapon": [(5, 4, "w")],
        "raise": [(5, 3, "w"), (6, 2, "w")],
        "strike": [(5, 4, "o"), (6, 4, "s"), (7, 4, "w"), (8, 4, "w"), (9, 3, "c"), (10, 4, "c"), (9, 5, "c")],
    },
    "down": {
        "body": ["...kk...",
                 "..ssss..",
                 "..eSSe..",
                 "..bbbb..",
                 ".roooor.",
                 "w.rooO.w",
                 ".oOrOoO."],
        "legs": ["..l..l..", "..l.....", ".....l.."],
        "weapon": [(0, 5, "w"), (7, 5, "w")],
        "raise": [(0, 3, "w"), (7, 3, "w")],
        "strike": [(1, 5, "w"), (6, 6, "w"), (6, 7, "c"), (1, 7, "c")],
    },
    "up": {
        "body": ["...kk...",
                 "..ssss..",
                 "..SssS..",
                 "..bSSb..",
                 ".ooooro.",
                 "w.oorO.w",
                 ".oOoroO."],
        "legs": ["..l..l..", "..l.....", ".....l.."],
        "weapon": [(0, 5, "w"), (7, 5, "w")],
        "raise": [(0, 3, "w"), (7, 3, "w")],
        "strike": [(1, 3, "w"), (1, 2, "w"), (1, 1, "c"), (6, 3, "w")],
    },
}

# The skins are laid out as the classes' own sprites are (players.png, and the King's skins in
# tools/draw_king.py): the hair or headwear on top, a face five wide with two black eyes, shoulders
# across the frame with a hand at each end, a belt, the body, the feet. Skin is the classes' own
# (#ffc97a), each material two tones. The fists are the weapon: one held at the hip facing right
# (the other hand behind), both at the hips facing down or up, raised to the guard, then a punch
# with a burst of chi at the knuckles.

SKIN = 0xFFC97A
LEGS = {"right": [".l...l..", "..lll..."], "down": [".l...l..", "..l.....", "....l..."],
        "up": ["..l...l.", ".....l..", "...l...."]}


def fists(hand, glow, bright, sleeve):
    """The fists in each pose: `hand` the fist, `sleeve` the forearm, `glow` and `bright` the chi
    burst of the strike."""
    return {
        "right": {
            "weapon": [(6, 5, hand)],
            "raise": [(7, 4, sleeve), (7, 3, hand)],
            "strike": [(7, 4, sleeve), (8, 4, hand), (9, 4, bright), (9, 3, glow), (9, 5, glow), (10, 4, glow),
                       (11, 3, glow), (11, 5, glow), (12, 4, bright)],
        },
        "down": {
            "weapon": [(0, 5, hand), (6, 5, hand)],
            "raise": [(0, 3, hand), (6, 3, hand)],
            "strike": [(0, 5, hand), (5, 5, sleeve), (5, 6, hand), (5, 7, bright), (4, 7, glow), (6, 7, glow),
                       (6, 6, glow)],
        },
        "up": {
            "weapon": [(1, 5, hand), (7, 5, hand)],
            "raise": [(1, 3, hand), (7, 3, hand)],
            "strike": [(1, 5, hand), (7, 3, sleeve), (7, 2, hand), (7, 1, bright), (6, 1, glow), (7, 0, glow)],
        },
    }


def figure(name, look, colors, mask, right, down, up, weapon, legs=None):
    lg = legs or LEGS
    out = {"name": name, "look": look, "colors": dict(colors, s=colors.get("s", SKIN), g=0x000000),
           "mask": mask}
    for way, body in (("right", right), ("down", down), ("up", up)):
        assert len(body) == 7 and all(len(r) == 8 for r in body), (name, way, body)
        out[way] = dict(weapon[way], body=body, legs=lg[way])
    return out


# The Iron Lotus: black hair bound up in a topknot round a pink lotus bloom, a crimson robe
# crossed by a saffron sash from the shoulder, fists ringed in gold.
LOTUS = figure(
    "Iron Lotus", "lotus",
    {"p": 0xFF9AC8, "P": 0xD0508C, "n": 0x2A1A14, "S": 0xE0A458,
     "o": 0xC82A2A, "O": 0x801418, "y": 0xF8B030, "Y": 0xB87018, "l": 0x4A2A1A,
     "w": 0xFFD040, "c": 0xFF9AC8, "x": 0xFFFFFF},
    {"o": ("main", 1), "O": ("main", 2), "y": ("accent", 0), "Y": ("accent", 2)},
    ["..pPp...",
     ".nnnnn..",
     ".nsgsg..",
     ".nSsss..",
     "ooooyoo.",
     "s.yYy...",
     ".ooyOo.."],
    ["..pPp...",
     ".nnnnn..",
     ".sgsgs..",
     ".sssss..",
     "oyoooOo.",
     "..yYy...",
     ".oOyoO.."],
    ["...pPp..",
     "..nnnnn.",
     "..nnnnn.",
     "..nnnnn.",
     ".ooooyoo",
     "...yYy..",
     "..oOyoo."],
    fists("w", "c", "x", "o"),
)

# The Stormfist Disciple: black hair standing in spikes, a white headband whose tails stream out
# behind, a storm-blue gi with a white collar and a black belt, fists crackling with blue light.
STORM = figure(
    "Stormfist Disciple", "storm",
    {"k": 0x1E2030, "S": 0xE0A458, "h": 0xF4F6FF, "H": 0xA8B0C8, "b": 0x2E64C8, "B": 0x183A80,
     "t": 0xF4F6FF, "d": 0x14161E, "l": 0x14161E, "w": 0xC8F4FF, "c": 0x40C8FF, "x": 0xFFFFFF},
    {"b": ("main", 1), "B": ("main", 2), "h": ("accent", 0), "H": ("accent", 2)},
    [".kkk.k..",
     "Hhhhhh..",
     "Hksgsg..",
     ".ksSss..",
     "bbtbtbb.",
     "s.ddd...",
     ".bbbBb.."],
    [".kk.kk..",
     ".hhhhhH.",
     ".sgsgsH.",
     ".sssss..",
     "bbtbtbb.",
     "..ddd...",
     ".bBbbB.."],
    ["..kk.kk.",
     "..hhhhh.",
     "..kkHkk.",
     "..kHkHk.",
     ".bbbbbbb",
     "...ddd..",
     "..bBbbB."],
    fists("w", "c", "x", "b"),
)

# The Ember Fist: hair standing up like flame, a black gi with a red collar and a red belt, fists
# wrapped in burning orange.
EMBER = figure(
    "Ember Fist", "ember",
    {"F": 0xFFD840, "f": 0xFF6A1E, "S": 0xE0A458, "d": 0x2E2A34, "D": 0x16141A,
     "t": 0xE02A1E, "T": 0x881410, "l": 0x16141A, "w": 0xFF8A2A, "c": 0xFF4A10, "x": 0xFFF0A0},
    {"d": ("main", 1), "D": ("main", 2), "t": ("accent", 1), "T": ("accent", 2)},
    [".F.F.F..",
     ".fFfFf..",
     ".fsgsg..",
     ".fSsss..",
     "ddtdtdd.",
     "s.tTt...",
     ".dddDd.."],
    [".F.F.F..",
     ".fFfFf..",
     ".sgsgs..",
     ".sssss..",
     "ddtdtdd.",
     "..tTt...",
     ".dDddD.."],
    ["..F.F.F.",
     "..fFfFf.",
     "..fffff.",
     "..fFfFf.",
     ".ddddddd",
     "...tTt..",
     "..dDddD."],
    fists("w", "c", "x", "d"),
)

# The Jade Wanderer: a wide straw hat shading the eyes, a jade-green robe, a long string of jade
# beads, a brown belt with a gourd at the hip, hands wrapped in pale cloth.
JADE = figure(
    "Jade Wanderer", "jade",
    {"h": 0xE8C878, "H": 0xA88A44, "S": 0xD09A58, "n": 0x2A2018, "o": 0x2E9A6A, "O": 0x186040,
     "j": 0x9AF0C0, "J": 0x30B078, "t": 0x8A5A2A, "G": 0xE08A30, "l": 0x3A2818, "w": 0xEAE2CC,
     "c": 0x7AF0B0, "x": 0xFFFFFF},
    {"o": ("main", 1), "O": ("main", 2), "h": ("accent", 0), "H": ("accent", 2)},
    ["..hhh...",
     "hhhhhhH.",
     ".nSgSg..",
     ".nssss..",
     "ojjooOo.",
     "sGtjt...",
     ".oooOo.."],
    ["..hhh...",
     "HhhhhhH.",
     ".SgSgS..",
     ".sssss..",
     "ojoooJo.",
     "..tjtG..",
     ".oOooO.."],
    ["...hhh..",
     ".Hhhhhhh",
     "..nnnnn.",
     "..SsssS.",
     ".oooooOo",
     "...ttt..",
     "..oOooo."],
    fists("w", "c", "x", "o"),
)

SMALL = [LOTUS, STORM, EMBER, JADE]


# --- the Celestial Grandmaster, 16 by 16 ---------------------------------------------------
# Drawn at the classes' proportions, as the Eclipse King is (tools/draw_king.py): an old master,
# small and stooped where the other great skins stand tall, a bald dome of a head, long white brows
# hanging past the eyes, a white beard to the belt, wide sleeves he keeps his hands in, a robe of
# twilight violet scattered with gold stars over a sky-blue sash, a gold hem. His aura (auras.rs) is the
# ring of golden beads turning behind his head and his eyes' glow.

GRAND_MATERIALS = {
    # skin
    "k": [(255, 230, 180), (255, 201, 122), (206, 150, 86), (140, 96, 52)],
    # the twilight-violet robe (the main dye)
    "w": [(184, 128, 236), (128, 72, 192), (84, 42, 136), (46, 22, 80)],
    # gold: the stars, the hem and the cuffs
    "g": [(255, 244, 170), (244, 200, 76), (186, 136, 40), (112, 80, 22)],
    # the sky sash (the accent)
    "s": [(170, 232, 255), (84, 182, 244), (40, 120, 200), (20, 70, 132)],
    # white hair, brows and beard
    "h": [(255, 255, 255), (232, 234, 244), (184, 188, 208), (120, 124, 148)],
    # sandals
    "d": [(96, 86, 76), (64, 54, 48), (42, 36, 32), (24, 20, 18)],
}
GRAND_GLOWS = {
    "e": (150, 236, 255),
    "x": (255, 255, 255),
    "c": (255, 220, 120),
    "q": (255, 250, 220),
}
GRAND_MASK = {"w": "main", "s": "accent"}

GRANDMASTER = {
    "right": {
        "stand": [
            "................",
            "......kkkkk.....",
            ".....kkkkkkk....",
            ".....kkkkkkkk...",
            ".....kkkkhhhh...",
            ".....hkkkkehk...",
            ".....hkkkkkkk...",
            "......hhhhhhhh..",
            ".....wwhhhhhhh..",
            "....wwwwhhhhhg..",
            "....wgwwwhhhwg..",
            "....wwwwwshhww..",
            "....wwwwwwswww..",
            "....wwwgwwwsww..",
            "...wwwwwwwwwww..",
            "...ggggggggggg..",
        ],
        "hold": [(13, 10, "gk")],
        "raise": [(13, 9, "g"), (13, 8, "kc"), (14, 7, "c")],
        "strike": [(13, 10, "wwg"), (16, 10, "k"), (17, 9, "c"), (17, 10, "q"), (17, 11, "c"), (18, 10, "qx"),
                   (19, 9, "c"), (19, 11, "c"), (20, 10, "x")],
        "steps": [
            ["...wwwwwwwwwww..", "....dd.....dd..."],
            ["...wwwwwwwwwww..", "......dddd......"],
        ],
    },
    "down": {
        "stand": [
            "................",
            "......kkkk......",
            ".....kkkkkk.....",
            "....kkkkkkkk....",
            "....hhhkkhhh....",
            "...hkekkkkekh...",
            "...h.kkkkkk.h...",
            ".....hhhhhh.....",
            "...wwhhhhhhww...",
            "..wwwhhhhhhwww..",
            "..gwwwhhhhwwwg..",
            "..wkwsshhsswkw..",
            "...wwwwhhwwww...",
            "...wgwwwwwwgw...",
            "..wwwwwwwwwwww..",
            "..gggggggggggg..",
        ],
        "hold": [],
        "raise": [(2, 9, "c"), (13, 9, "c")],
        "strike": [(6, 11, "kqqk"), (7, 12, "cc"), (6, 13, "c..c"), (7, 14, "xx")],
        "steps": [
            ["..wwwwwwwwwwww..", "...dd......dd..."],
            ["..wwwwwwwwwwww..", "....dd....dd...."],
        ],
    },
    "up": {
        "stand": [
            "................",
            "......kkkk......",
            ".....kkkkkk.....",
            "....kkkkkkkk....",
            "....kkkkkkkk....",
            "...hkkkkkkkkh...",
            "...hhkkkkkkhh...",
            ".....hkkkkh.....",
            "...wwwwwwwwww...",
            "..wwwwwwwwwwww..",
            "..gwwwwgwwwwwg..",
            "..wkwsssssswkw..",
            "...wwwwwwwwww...",
            "...wwwwwgwwww...",
            "..wwwwwwwwwwww..",
            "..gggggggggggg..",
        ],
        "hold": [],
        "raise": [(2, 9, "c"), (13, 9, "c")],
        "strike": [(3, 10, "k"), (3, 9, "c"), (12, 10, "k"), (12, 9, "c"), (6, 0, "cqqc")],
        "steps": [
            ["..wwwwwwwwwwww..", "...dd......dd..."],
            ["..wwwwwwwwwwww..", "....dd....dd...."],
        ],
    },
}


# --- the Thousand-Palm Avatar, 16 by 16 ----------------------------------------------------
# A Monk become something more, broad and bare-chested: skin of burnished bronze, a gold diadem
# round a topknot, a third eye open on the brow, a second pair of arms raised over the head with
# palms open and burning gold, a golden collar, a crimson shawl over the shoulders, gold armlets,
# a saffron sash over crimson trousers and a gold hem. Its aura (auras.rs) is the wheel of a thousand palms behind it.

AVATAR_MATERIALS = {
    # bronze skin
    "k": [(240, 176, 112), (196, 124, 64), (140, 84, 40), (86, 48, 22)],
    # the crimson trousers (the main dye)
    "r": [(250, 110, 96), (204, 52, 48), (140, 28, 34), (84, 14, 22)],
    # the saffron sash (the accent)
    "s": [(255, 214, 120), (244, 156, 40), (184, 100, 20), (112, 58, 12)],
    # gold: the diadem, the collar, the armlets and the hem
    "g": [(255, 248, 180), (246, 206, 80), (190, 140, 40), (116, 80, 20)],
    # the topknot, the eyes and the sandals
    "d": [(90, 66, 56), (54, 38, 32), (36, 24, 20), (20, 12, 10)],
}
AVATAR_GLOWS = {
    "t": (130, 244, 255),
    "x": (255, 255, 255),
    "c": (255, 222, 110),
    "q": (255, 250, 220),
}
AVATAR_MASK = {"r": "main", "s": "accent"}

AVATAR = {
    "right": {
        "stand": [
            "..c....dd...c...",
            ".ckc..gggg.ckc..",
            "..k..kkkkkk.k...",
            "..k..kkkkkkkk...",
            "..k..kkkkktkk...",
            "..kk.kkkkkkdk...",
            "...k.kkkkkkkk...",
            "...kk.kkkkkk....",
            "....kggggggk....",
            "....rrrrrgkkk...",
            "....rrrrrkkkk...",
            "....grrrrkkkk...",
            "....sssssssss...",
            "....rrrrsrrrrr..",
            "...rrrrrrsrrrr..",
            "...gggggggggggg.",
        ],
        "hold": [(11, 10, "gk"), (12, 11, "k")],
        "raise": [(11, 9, "gk"), (12, 8, "c")],
        "strike": [(11, 10, "kkkk"), (15, 10, "k"), (16, 9, "c"), (16, 10, "q"), (16, 11, "c"), (17, 10, "qx"),
                   (18, 9, "c"), (18, 11, "c"), (19, 10, "x")],
        "steps": [
            ["...rrrrrrsrrrr..", "...dd......dd..."],
            ["...rrrrrrsrrrr..", ".....dddd......."],
        ],
    },
    "down": {
        "stand": [
            "..c....dd....c..",
            ".ckc..gggg..ckc.",
            "..k..kkkkkk..k..",
            "..k.kkkkkkkk.k..",
            "..k.kkkttkkk.k..",
            "..kk.dkkkkd.kk..",
            "...k.kkkkkk.k...",
            "...kk.kkkk.kk...",
            "....gggggggg....",
            "..rrrrgkkgrrrr..",
            "..grrrkkkkrrrg..",
            "..k.rrkkkkrr.k..",
            "..k.ssssssss.k..",
            "...rrrrssrrrr...",
            "..rrrrrrrrrrrr..",
            "..gggggggggggg..",
        ],
        "hold": [],
        "raise": [(2, 10, "c"), (13, 10, "c")],
        "strike": [(6, 11, "kqqk"), (7, 12, "cc"), (6, 13, "c..c"), (7, 14, "xx")],
        "steps": [
            ["..rrrrr..rrrrr..", "...dd......dd..."],
            ["..rrrrr..rrrrr..", "....dd....dd...."],
        ],
    },
    "up": {
        "stand": [
            "..c....dd....c..",
            ".ckc..dddd..ckc.",
            "..k..kkkkkk..k..",
            "..k.kkkkkkkk.k..",
            "..k.kkkkkkkk.k..",
            "..kk.gkkkkg.kk..",
            "...k.kkkkkk.k...",
            "...kk.kkkk.kk...",
            "....gggggggg....",
            "..rrrrrrrrrrrr..",
            "..grrrrrrrrrrg..",
            "..k.rrrrrrrr.k..",
            "..k.ssssssss.k..",
            "...rrrrrrrrrr...",
            "..rrrrrrrrrrrr..",
            "..gggggggggggg..",
        ],
        "hold": [],
        "raise": [(2, 10, "c"), (13, 10, "c")],
        "strike": [(2, 12, "k"), (13, 12, "k"), (6, 0, "cqqc")],
        "steps": [
            ["..rrrrr..rrrrr..", "...dd......dd..."],
            ["..rrrrr..rrrrr..", "....dd....dd...."],
        ],
    },
}

for _look in (GRANDMASTER, AVATAR):
    for _way, _d in _look.items():
        assert len(_d["stand"]) == 16 and all(len(r) == 16 for r in _d["stand"]), _way
        assert all(len(r) == 16 for s in _d["steps"] for r in s), _way


def big_block(look, materials, glows, dyes, mask=False):
    """A 16 by 16 figure's block, drawn by passkins.block; for the mask, its shading turned into
    the dyes' amounts (`dyes`: material -> "main" or "accent")."""
    passkins.MATERIALS = materials
    passkins.GLOWS = glows
    if not mask:
        return passkins.block(look)
    shade = passkins.shade

    def mask_shade(g):
        img = shade(g)
        out = Image.new("RGBA", img.size, (0, 0, 0, 0))
        for y in range(len(g)):
            for x in range(len(g[0])):
                ch = g[y][x]
                which = dyes.get(ch.lower()) if ch != "." and ch not in glows else None
                if not which:
                    continue
                idx = materials[ch.lower()].index(img.getpixel((x, y))[:3])
                out.putpixel((x, y), druid.mask_color(which, idx) + (255,))
        return out
    passkins.shade = mask_shade
    try:
        return passkins.block(look)
    finally:
        passkins.shade = shade


# the 16 by 16 figures, a row each on the sheet in this order
BIG = [
    (GRANDMASTER, GRAND_MATERIALS, GRAND_GLOWS, GRAND_MASK),
    (AVATAR, AVATAR_MATERIALS, AVATAR_GLOWS, AVATAR_MASK),
]


def big_sheet(mask=False):
    out = Image.new("RGBA", (passkins.CELL * 7, passkins.CELL * 3 * len(BIG)), (0, 0, 0, 0))
    for i, (look, materials, glows, dyes) in enumerate(BIG):
        out.paste(big_block(look, materials, glows, dyes, mask), (0, i * passkins.CELL * 3))
    return out


# --- the fountains' icons ------------------------------------------------------------------------

ICON = 16
# the strike's colour by tier (the server's Player.FlowColors)
FLOW_COLORS = [0x9AD8FF, 0x7FE6E0, 0x6EF0A8, 0x4FC3FF, 0x4A8CFF, 0xB48CFF, 0xFF7A9A, 0xFFC857, 0xFFF4D6]
# the beads by tier: wood, jade, gold (lit, base, shadow)
BEADS = [((176, 120, 70), (128, 82, 44), (78, 48, 24))] * 3 + [((150, 250, 196), (60, 186, 126), (28, 110, 72))] * 3 \
    + [((255, 240, 160), (236, 184, 64), (150, 100, 30))] * 3
# the open palm, fingers up: 'p' the water, 'P' its shadow side
PALM = [
    "................",
    "................",
    "................",
    "......p.p.......",
    ".....pp.pp.p....",
    ".....pp.pp.pp...",
    "...p.pp.pp.pp...",
    "...pppppppppp...",
    "....pppppppPp...",
    "....pppppppPP...",
    ".....pppppPP....",
    "......ppPPP.....",
    "................",
    "................",
    "................",
    "................",
]


def hexc(v):
    return ((v >> 16) & 255, (v >> 8) & 255, v & 255)


def mixc(a, b, t):
    return tuple(int(round(x + (y - x) * t)) for x, y in zip(a, b))


def icon(tier):
    img = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    color = hexc(FLOW_COLORS[tier])
    deep = mixc(color, (10, 30, 60), 0.55)
    light = mixc(color, (255, 255, 255), 0.6)
    lit, base, shadow = BEADS[tier]
    # a glow behind the palm from tier 6, a soft halo
    if tier >= 6:
        for y in range(ICON):
            for x in range(ICON):
                d = math.hypot(x - 7.5, y - 7.5)
                if d < 5.5:
                    a = int(90 * (1 - d / 5.5))
                    img.putpixel((x, y), color + (a,))
    # the palm of water: lit from the upper left, the palm's heart bright
    for y, row in enumerate(PALM):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            c = deep if ch == "P" else color
            above = PALM[y - 1][x] if y > 0 else "."
            left = row[x - 1] if x > 0 else "."
            if ch == "p" and (above == "." or left == "."):
                c = light
            img.putpixel((x, y), c + (255,))
    for x, y in ((7, 8), (8, 9)):
        img.putpixel((x, y), (255, 255, 255, 255))
    # the ring of beads: twelve round it (more, closer, from tier 3)
    n = 12 if tier < 3 else 14 if tier < 6 else 16
    for i in range(n):
        a = 2 * math.pi * i / n - math.pi / 2
        bx, by = 7.5 + 6.6 * math.cos(a), 7.5 + 6.6 * math.sin(a)
        x, y = int(round(bx)), int(round(by))
        if not (0 <= x < ICON and 0 <= y < ICON):
            continue
        # lit on the upper left of the ring, shadowed down the right
        k = -math.cos(a + math.pi / 4)
        c = lit if k > 0.35 else shadow if k < -0.35 else base
        img.putpixel((x, y), c + (255,))
    # the tassel at the foot of the ring
    for x, y, c in ((7, 15, base), (8, 15, shadow), (7, 14, lit)):
        img.putpixel((x, y), c + (255,))
    # a guru bead at the top, from tier 3 the tier's own colour
    img.putpixel((7, 0), (color if tier >= 3 else lit) + (255,))
    img.putpixel((8, 0), (light if tier >= 3 else base) + (255,))
    # sparkles from tier 5, more by tier 8
    sparks = [] if tier < 5 else [(2, 3)] if tier < 7 else [(2, 3), (13, 12)] if tier < 8 else [(2, 3), (13, 12), (13, 3), (2, 12)]
    for x, y in sparks:
        img.putpixel((x, y), (255, 255, 255, 255))
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if 0 <= x + dx < ICON and 0 <= y + dy < ICON and img.getpixel((x + dx, y + dy))[3] == 0:
                img.putpixel((x + dx, y + dy), light + (200,))
    return img


# --- the sheets ----------------------------------------------------------------------------------

# name, gold, sheet, index, size, look
SKINS = [(s["name"], 200, "monkSkins8", i, None, s["look"]) for i, s in enumerate(SMALL)] + [
    ("Celestial Grandmaster", 800, "monkSkins16", 0, passkins.SIZE, "grandmaster"),
    ("Thousand-Palm Avatar", 800, "monkSkins16", 1, passkins.SIZE, "avatar")]


# --- the fists' chi strikes ----------------------------------------------------------------------
# What the fists fire: a palm of chi flying point first (to the right, as the Rust client turns a
# shot to its heading), a bright crescent at its front and streaks of chi trailing it, in each
# tier's colour after its name. 'w' its white heart, 'c' the light, 'b' the colour, 'a' the
# trailing streaks (see-through).
STRIKE = [
    "....bb..",
    "...bccb.",
    "a.bbcwcb",
    "aabbcwwc",
    "aabbcwwc",
    "a.bbcwcb",
    "...bccb.",
    "....bb..",
]
# by tier, T0 to T15: Cloth, Leather and Studded Hand Wraps, Iron and Steel Knuckles; Tiger, Crane,
# Serpent, Mantis and Dragon Scale Gauntlets; the Fists of the Storm, the Mountain, the Heavens,
# the Void, the Eternal Master and the Ascended. The fists' <ObjectId>s in CustomItems.xml name
# them; the Enthroned Fists keep their own shots and Fists of Broken Bones its bone
STRIKE_COLORS = [
    0xE8DCC0, 0xD89A5A, 0xC8964A, 0xA8B4C4, 0xC8E0F4,
    0xFF9A2A, 0xFF5A5A, 0x4ADC7A, 0xA8F040, 0xE83A2A,
    0x5AB8FF, 0xD8A860, 0xFFE070, 0xA05AF0, 0xFFF0B0,
    0x7AF4FF,
]
STRIKE_FIRST_TYPE = 0xE228
OUT_STRIKES = os.path.join(IMAGES, "MonkStrikes8x8.png")
OUT_STRIKES_XML = [os.path.join(ROOT, "source", "Shared", "resources", "xml", "custom", "MonkStrikes.xml"),
                   os.path.join(ASSETS, "custom", "xmls", "MonkStrikes.xml")]


def strike_id(tier):
    return f"Monk Chi Strike {tier}"


def strike(tier):
    img = Image.new("RGBA", (8, 8), (0, 0, 0, 0))
    color = hexc(STRIKE_COLORS[tier])
    shades = {
        "w": (255, 255, 255, 255),
        "c": mixc(color, (255, 255, 255), 0.55) + (255,),
        "b": color + (255,),
        "a": mixc(color, (20, 20, 40), 0.25) + (150,),
    }
    for y, row in enumerate(STRIKE):
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, y), shades[ch])
    # the Void's heart is dark, the Ascended's rimmed in gold
    if tier == 13:
        for x, y in ((5, 2), (5, 3), (5, 4), (5, 5)):
            img.putpixel((x, y), (40, 10, 70, 255))
    if tier == 15:
        for x, y in ((4, 0), (5, 1), (7, 3), (7, 4), (5, 6), (4, 7)):
            img.putpixel((x, y), (255, 214, 90, 255))
    return img


def strikes_xml():
    root = ET.Element("Objects")
    for t in range(len(STRIKE_COLORS)):
        o = ET.SubElement(root, "Object", {"type": "0x%04X" % (STRIKE_FIRST_TYPE + t), "id": strike_id(t)})
        druid.sub(o, "Class", "Projectile")
        tex = druid.sub(o, "Texture")
        druid.sub(tex, "File", "monkStrikes8x8")
        druid.sub(tex, "Index", "0x%02x" % t)
    ET.indent(root, "\t")
    return ("<!-- The Monk's fists' chi strikes: generated by tools/draw_monk.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")


def put_block(path, block):
    """The Monk's block in a player sheet, replacing what was there."""
    sheet = Image.open(path).convert("RGBA")
    y = MONK_INDEX * 24
    sheet.paste(Image.new("RGBA", (56, 24), (0, 0, 0, 0)), (0, y))
    sheet.paste(block, (0, y))
    sheet.save(path)


def main():
    monk, monk_mask = druid.paint(MONK_LOOK), druid.paint(MONK_LOOK, mask=True)
    put_block(PLAYERS, monk)
    put_block(PLAYERS_MASK, monk_mask)
    small = Image.new("RGBA", (56, 24 * len(SMALL)), (0, 0, 0, 0))
    small_mask = small.copy()
    for i, skin in enumerate(SMALL):
        small.paste(druid.paint(skin), (0, i * 24))
        small_mask.paste(druid.paint(skin, mask=True), (0, i * 24))
    small.save(OUT_8)
    small_mask.save(OUT_8_MASK)
    big, big_mask = big_sheet(), big_sheet(mask=True)
    big.save(OUT_16)
    big_mask.save(OUT_16_MASK)
    icons = Image.new("RGBA", (ICON * 9, ICON), (0, 0, 0, 0))
    for t in range(9):
        icons.paste(icon(t), (t * ICON, 0))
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
        druid.sub(o, "PlayerClassType", "0x%04x" % MONK)
        druid.sub(o, "UnlockLevel", 0)
        druid.sub(o, "Cost", gold)
        druid.sub(o, "SkinLook", look)
        if size:
            druid.sub(o, "Size", size)
    ET.indent(root, "\t")
    text = ("<!-- The Monk's skins sold at the Armoire: generated by tools/draw_monk.py, don't edit -->\n"
            + ET.tostring(root, encoding="unicode") + "\n")
    for path in OUT_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    strikes = Image.new("RGBA", (8 * len(STRIKE_COLORS), 8), (0, 0, 0, 0))
    for t in range(len(STRIKE_COLORS)):
        strikes.paste(strike(t), (t * 8, 0))
    strikes.save(OUT_STRIKES)
    text = strikes_xml()
    for path in OUT_STRIKES_XML:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"Monk, {len(SKINS)} skins, 9 fountains and {len(STRIKE_COLORS)} chi strikes")
    if "--preview" in sys.argv:
        path = sys.argv[sys.argv.index("--preview") + 1]
        root_, ext = os.path.splitext(path)
        sheet = Image.new("RGBA", (56, 24 * (len(SMALL) + 1)), (0, 0, 0, 0))
        sheet.paste(monk, (0, 0))
        sheet.paste(small, (0, 24))
        sheet_mask = Image.new("RGBA", sheet.size, (0, 0, 0, 0))
        sheet_mask.paste(monk_mask, (0, 0))
        sheet_mask.paste(small_mask, (0, 24))
        wide = Image.new("RGBA", (56 * 3 + 16, sheet.height), (0, 0, 0, 0))
        wide.paste(sheet, (0, 0))
        wide.paste(druid.dyed(sheet, sheet_mask, (200, 40, 40), (240, 200, 60)), (64, 0))
        wide.paste(druid.dyed(sheet, sheet_mask, (50, 90, 220), (240, 240, 250)), (128, 0))
        passkins.preview(wide, root_ + "-8" + ext, scale=8)
        wide16 = Image.new("RGBA", (big.width * 3 + 32, big.height), (0, 0, 0, 0))
        wide16.paste(big, (0, 0))
        wide16.paste(druid.dyed(big, big_mask, (200, 40, 40), (240, 200, 60)), (big.width + 16, 0))
        wide16.paste(druid.dyed(big, big_mask, (50, 90, 220), (240, 240, 250)), (2 * big.width + 32, 0))
        passkins.preview(wide16, root_ + "-16" + ext, scale=5)
        passkins.preview(icons, root_ + "-icons" + ext, scale=10)
        passkins.preview(strikes, root_ + "-strikes" + ext, scale=10)


if __name__ == "__main__":
    main()
