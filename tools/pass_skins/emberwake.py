"""Emberwake's skins (the Realm Pass, January 2027), drawn by tools/draw_pass_skins.py and posed by
rig.py, at the First White Star's proportions: the Cinderblade Ronin, the Slagborn Knight,
Pyreheart and the Phoenix Reborn."""
from pass_skins.rig import RAGGED, Flame, Katana, Maul, Skin, Sunbird, cloth

GOLD = [(255, 246, 170), (255, 206, 74), (204, 138, 40), (132, 82, 24)]
SKIN = [(255, 226, 196), (240, 190, 152), (198, 140, 110), (142, 94, 78)]
BOOTS = [(122, 102, 104), (80, 64, 70), (52, 40, 46), (30, 22, 28)]
DARK = [(62, 44, 50), (34, 22, 28), (22, 14, 18), (12, 8, 10)]
FIRE = [(255, 246, 176), (255, 186, 62), (244, 104, 30), (178, 46, 20)]
# the crescent a blow leaves: white at its edge, then flame
BLAZE = [(255, 255, 236), (255, 206, 84), (248, 112, 34)]

# --- The Cinderblade Ronin (Samurai) -------------------------------------------------------------
# A samurai: gold horns wide on a dark helm, slanting eyes over a red war mask, red lacquer laced in
# gold, a cape burnt to rags and a katana that never cooled.
RONIN = Skin(0x0311, {
    "right": [
        "..........g.....",
        "..........gg....",
        "....kkkkkkgg....",
        "...kkkkkkgggg...",
        "..kkkkkkkkkkk...",
        "..kkkkk44544....",
        "..kkkkk44455....",
        "...kkkkrrrrr....",
        "....rrrrr888....",
        "....gggrkkk.....",
        "....rrrrkkk.....",
        "....kkkkkkk.....",
        "....ggggggg.....",
        "....rrrkrrr.....",
        "...wwww.wwww....",
        "...bbb...bbb....",
    ],
    "down": [
        "..g..........g..",
        "..gg........gg..",
        "...ggg.gg.ggg...",
        "...kkggggggkk...",
        "..kkkkkkkkkkkk..",
        "..kk54444445kk..",
        "..kk45544554kk..",
        "...krrrrrrrrk...",
        ".rrrrr8888rrrrr.",
        ".gggrrkkkkrrggg.",
        ".ss.rrrrrrrr.ss.",
        "....kkkkkkkk....",
        "....gggggggg....",
        "....rrrkkrrr....",
        "...www....www...",
        "...bbb....bbb...",
    ],
    "up": [
        "..g..........g..",
        "..gg........gg..",
        "...ggg....ggg...",
        "...kkkkkkkkkk...",
        "..kkkkkkkkkkkk..",
        "..kkkkkkkkkkkk..",
        "..kkkkkkkkkkkk..",
        "...rrrrrrrrrr...",
        ".rrrrrrrrrrrrrr.",
        ".gggrrkkkkrrggg.",
        ".ss.rrrrrrrr.ss.",
        "....kkkkkkkk....",
        "....gggggggg....",
        "....rrrkkrrr....",
        "...www....www...",
        "...bbb....bbb...",
    ],
}, Katana(), ("r", "g", "s"), {
    "k": [(120, 104, 138), (68, 56, 86), (44, 36, 58), (24, 18, 32)],
    "r": [(250, 112, 78), (204, 54, 42), (140, 32, 34), (86, 18, 24)],
    "g": GOLD, "s": SKIN, "b": BOOTS, "v": DARK,
    "w": [(176, 146, 144), (128, 102, 106), (88, 68, 74), (56, 42, 48)],
    "h": [(255, 250, 206), (255, 214, 108), (250, 132, 40), (206, 66, 22)],
}, {"o": (255, 150, 48), "e": (255, 232, 130), "x": (255, 255, 236), "4": (20, 10, 16), "5": (255, 236, 140),
    "7": (255, 140, 100), "8": (255, 240, 214)}, BLAZE, legs=("w", "b"), head=8,
    cloths=RAGGED, colors=cloth([(220, 70, 54), (168, 40, 40), (116, 26, 34), (70, 16, 26)], FIRE))

# --- The Slagborn Knight (Knight) ----------------------------------------------------------------
# Plate poured rather than forged: grey slag, the spikes on his helm still hot at their tips, a burning
# slit for eyes, the melt glowing through his chest, a shield with a molten heart on his back, a maul.
SLUNG = {
    "hang": (1, 6, [".iI", "ipP", "ipP", "qpP", "qqP", "qpP", "ipP", ".iI"]),
    "swing": (1, 6, [".iI", "ipP", "ipP", "qpP", "qqP", "qpP", "ipP", ".iI"]),
    "stream": (1, 7, [".iI", "ipP", "ipP", "qpP", "qqP", "qpP", "ipP", ".iI"]),
    "back": (3, 6, [".iiiiiiiI.", "ippppppppI", "ipppqqpppI", "ippqFFqppI", "ipqFFFFqpI", "ippqFFqppI", ".ippqqppI.", "..ipppPI..",
                    "...iiII..."]),
}
SLAG = [(172, 158, 168), (112, 100, 114), (72, 62, 76), (40, 32, 44)]
KNIGHT = Skin(0x031e, {
    "right": [
        "...6...6...6....",
        "...pp..pp..pp...",
        "....pppppppp....",
        "....pppppppp....",
        "....iiiiiiii....",
        "....ppp44544....",
        "....ppp44455....",
        "....ppp44466....",
        "...ppppppppp....",
        "....pppp655.....",
        "....ppp6555.....",
        "....pppp655.....",
        "....iiiiiii.....",
        "....ppppppp.....",
        "...pppp.pppp....",
        "....iii..iii....",
    ],
    "down": [
        "..6....66....6..",
        "..pp..pppp..pp..",
        "..pppppppppppp..",
        "...pppppppppp...",
        "...iiiiiiiiii...",
        "...p54444445p...",
        "...p45544554p...",
        "...p44666644p...",
        "pp6pppppppppp6pp",
        "ppp6pp6556pp6ppp",
        ".ii.p655556p.ii.",
        "....pp6556pp....",
        "....iiiiiiii....",
        "....pppppppp....",
        "...ppp....ppp...",
        "...iii....iii...",
    ],
    "up": [
        "..6....66....6..",
        "..pp..pppp..pp..",
        "..pppppppppppp..",
        "...pppppppppp...",
        "...iiiiiiiiii...",
        "...pppppppppp...",
        "...pppppppppp...",
        "...pppppppppp...",
        "pppppppppppppppp",
        "pppppppppppppppp",
        ".ii.pppppppp.ii.",
        "....pppppppp....",
        "....iiiiiiii....",
        "....pppppppp....",
        "...ppp....ppp...",
        "...iii....iii...",
    ],
}, Maul(), ("p", "i", "i"), {
    "p": SLAG, "q": FIRE, "v": DARK,
    "i": [(226, 202, 188), (168, 144, 136), (116, 96, 96), (72, 58, 62)],
    "h": [(255, 240, 160), (255, 176, 58), (222, 84, 28), (120, 44, 34)],
}, {"o": (255, 222, 110), "x": (255, 255, 224), "y": (255, 252, 210), "4": (16, 8, 14), "5": (255, 236, 140),
    "6": (248, 116, 32)}, BLAZE, legs=("p", "i"), head=8,
    cloths=SLUNG, colors=cloth(SLAG, FIRE, i=(206, 182, 170), I=(96, 78, 80), P=(48, 40, 52), F=(255, 190, 66),
                               p=(98, 86, 100), q=(244, 104, 30)))

# --- Pyreheart (Sorcerer) ------------------------------------------------------------------------
# A sorcerer who gave his heart to the fire: it glows on the front of a dark coat, as big as his chest,
# under hair of flame that never lies still and eyes like coals.
HAIR = [(255, 214, 92), (248, 138, 38), (214, 72, 28), (142, 30, 24)]
MANE = {
    "hang": (0, 4, ["..rqp", ".rqqp", ".srqq", "..rqp", ".srqq", ".Gsrq", "..GsG", "..O.."]),
    "swing": (0, 4, ["..rqp", ".rqqp", "srqqp", ".Gsrq", "..Gsr", ".O.Gs", "....O"]),
    "stream": (0, 2, ["....rq", "O.srqq", ".Gsrqqp", "GssrqqP", "..Gssrq", "O..GGsr", "....O.G"]),
    "back": (3, 6, [".rqppqqrs.", "rqqppqqrrs", "srqqpqrrsG", ".srqqqrsG.", ".GsrqrsG..", "..GsrsG.O.", "O..GsG....", "....O....."]),
}
PYREHEART = Skin(0x0325, {
    "right": [
        "....f..f........",
        "..f.ff.ff.f.....",
        "..fffffffff.....",
        ".fffffffffff....",
        ".ffffff33333....",
        ".ffffff44544....",
        "..fffff22455....",
        "..fffff2222.....",
        "....cccccoc.....",
        "....ccccooo.....",
        "....ccccooo.....",
        "....cccccoc.....",
        "....ggggggg.....",
        "....ccccccc.....",
        "...ccccccccc....",
        "...qqqqqqqqq....",
    ],
    "down": [
        ".....f....f.....",
        "..f.ff.ff.ff.f..",
        "..ffffffffffff..",
        "..ffffffffffff..",
        "..fff222222fff..",
        "..ff54444445ff..",
        "..ff25544552ff..",
        "...ff222222ff...",
        ".ccccooccoocccc.",
        ".ccccoxoooocccc.",
        ".kk.ccoooocc.kk.",
        "....cccooccc....",
        "....gggggggg....",
        "....cccccccc....",
        "...cccccccccc...",
        "...qqqqqqqqqq...",
    ],
    "up": [
        ".....f....f.....",
        "..f.ff.ff.ff.f..",
        "..ffffffffffff..",
        "..ffffffffffff..",
        "..ffffffffffff..",
        "..ffffffffffff..",
        "..ffffffffffff..",
        "...ffffffffff...",
        ".cccccccccccccc.",
        ".cccccccccccccc.",
        ".kk.cccccccc.kk.",
        "....cccccccc....",
        "....gggggggg....",
        "....cccccccc....",
        "...cccccccccc...",
        "...qqqqqqqqqq...",
    ],
}, Flame(), ("c", "c", "k"), {
    "f": HAIR, "q": FIRE, "g": GOLD, "b": BOOTS,
    "k": [(255, 226, 202), (240, 188, 154), (200, 140, 114), (146, 94, 82)],
    "c": [(146, 98, 116), (98, 60, 78), (66, 38, 54), (38, 20, 32)],
    "r": [(246, 104, 78), (190, 46, 44), (130, 28, 36), (80, 16, 26)],
}, {"o": (255, 84, 72), "x": (255, 252, 214), "e": (120, 52, 30), "1": (255, 224, 196), "2": (244, 192, 156),
    "3": (220, 158, 126), "4": (48, 14, 18), "5": (255, 236, 90)}, BLAZE,
    cloths=MANE, colors=cloth(HAIR, [(250, 112, 60), (212, 56, 34), (152, 30, 32), (96, 16, 26)], P=(255, 246, 176)),
    crowns={
        "right": [["...f..f.........", "..f.ff.fff......"], [".....f..f.......", "..ff.ff.f.f....."]],
        "down": [["....f....f......", "..f.ff.f.ff..f.."], ["......f....f....", "..f..ff.f.ff.f.."]],
        "up": [["....f....f......", "..f.ff.f.ff..f.."], ["......f....f....", "..f..ff.f.ff.f.."]],
    }, head=8)

# --- The Phoenix Reborn (Priest) -----------------------------------------------------------------
# A bird of fire in white and gold vestments: a red head with a gold beak and a hunter's brow, plumes
# burning on it, wings of flame spread from the front and folded from behind, a sun on a sceptre.
WINGS = {
    # folded behind
    "hang": (0, 6, ["...pp", "..ppqq", ".ppqqr", ".pqqrrr", "pqqrrs", "pqrrsG", "qrrsG", "rrGGO", "GG.O", "O"]),
    # beating as it walks
    "swing": (0, 6, ["...pp", ".pppqq", "ppqqqr", "pqqrrr", "qqrrss", "qrrsGG", "rrsG.O", "GG.O", "O"]),
    "stream": (0, 4, ["pp", "qppp", "rqqppp", "GrqqqppP", ".Grrqqqq", "O.Grrrqq", "..O.Grrr", "....O.GG"]),
    # thrown open
    "right-up": (0, 1, ["pp......", "qppp....", "rqqppp..", "GrqqqppP", ".GrrqqqP", "O.GrrrqR", "..O.GrrR", "....O.GR"]),
    "right-cut": (0, 1, ["pp......", "qppp....", "rqqppp..", "GrqqqppP", ".GrrqqqP", "O.GrrrqR", "..O.GrrR", "....O.GR"]),
    # spread, from the front
    "front": (0, 1, ["p..............p", "pp............pp", "qpp..........ppq", "qqp..........pqq", "rqq..........qqr", "Grq..........qrG",
                     ".rr..........rr.", "..G..........G.."]),
    "down-up": (0, 2, ["pp............pp", "qpp..........ppq", "rqpp........ppqr", "Grqp........pqrG", ".Grq........qrG.",
                       "O.Gr........rG.O", "..O..........O.."]),
    "down-cut": (0, 2, ["pp..............", "qpp.............", "rqpp............", "Grqp............", ".Grq............",
                        "O.Gr............", "..O............."]),
    "back": (1, 7, [".ppp......ppq.", "pppqq....ppqqr", "ppqqqr..pqqqrr", "pqqqrrppqqqrrs", "qqrrrsqqqrrrss", "qrrrsGqqrrsssG",
                    "rrssG.rrrsGGO.", "GGG.O.GGG.O.O.", ".O....O......."]),
    "up-up": (0, 2, ["pp............pp", "qppp........pppq", "rqqppp....pppqqr", "GrqqqpppppppqqrG", ".GrrqqqppqqqqrG.",
                     "O.GrrrqqqqrrrG.O", "..O.GGrrrrGG.O..", "....O.GGGG.O...."]),
    "up-cut": (0, 2, ["pp............pp", "qppp........pppq", "rqqppp....pppqqr", "GrqqqpppppppqqrG", ".GrrqqqppqqqqrG.",
                      "O.GrrrqqqqrrrG.O", "..O.GGrrrrGG.O..", "....O.GGGG.O...."]),
}
PHOENIX = Skin(0x0310, {
    "right": [
        ".f..ff..........",
        "..ffff.ff.......",
        "...fffhhhh......",
        "....hhhhhhh.....",
        "....hhhh8hh.....",
        "....hhhh888gg...",
        "....hhhhh84gg...",
        "....hhhhhhhg....",
        "....hhhhhhw.....",
        "....wwhhhww.....",
        "....wwwwwgw.....",
        "....wwwwwgw.....",
        "....ggggggg.....",
        "....wwwwwgw.....",
        "...wwwwwwwww....",
        "...ggggggggg....",
    ],
    "down": [
        "......f..f......",
        "....f.ffff.f....",
        "....ffhhhhff....",
        "...hhhhhhhhhh...",
        "...h8hhhhhh8h...",
        "...h888gg888h...",
        "...hh48gg84hh...",
        "...hhhhgghhhh...",
        ".wwwhhhhhhhhwww.",
        ".wwwwhhhhhhwwww.",
        ".kk.wwwggwww.kk.",
        "....wwwggwww....",
        "....gggggggg....",
        "....wwwggwww....",
        "...wwwwggwwww...",
        "...gggggggggg...",
    ],
    "up": [
        "......f..f......",
        "....f.ffff.f....",
        "....ffffffff....",
        "...hhffffffhh...",
        "...hhhffffhhh...",
        "...hhhhffhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        ".wwwhhhhhhhhwww.",
        ".wwwwwwwwwwwwww.",
        ".kk.wwwwwwww.kk.",
        "....wwwwwwww....",
        "....gggggggg....",
        "....wwwwwwww....",
        "...wwwwwwwwww...",
        "...gggggggggg...",
    ],
}, Sunbird(), ("w", "g", "k"), {
    "f": FIRE, "g": GOLD, "k": SKIN, "b": GOLD,
    "h": [(250, 112, 60), (212, 56, 34), (152, 30, 32), (96, 16, 26)],
    "w": [(255, 255, 255), (250, 238, 222), (218, 192, 174), (164, 130, 120)],
}, {"x": (255, 255, 240), "e": (110, 40, 10), "4": (74, 24, 20), "5": (255, 120, 36), "6": (206, 104, 24),
    "7": (255, 176, 40), "8": (255, 252, 240), "9": (226, 200, 178)}, BLAZE,
    cloths=WINGS, colors=cloth([(255, 248, 184), (255, 212, 92), (252, 152, 42), (228, 92, 30)],
                               [(250, 112, 60), (212, 56, 34), (152, 30, 32), (96, 16, 26)],
                               P=(255, 226, 128), R=(228, 92, 30), w=(255, 255, 236), f=(255, 186, 62), g=(255, 206, 74)),
    crowns={
        "right": [["f..ff...........", ".fffff.ff......."], ["..f..ff.........", "..ffff.ff......."]],
        "down": [[".....f..f.......", "....f.ffff.f...."], [".......f..f.....", "....f.ffff.f...."]],
        "up": [[".....f..f.......", "....f.ffff.f...."], [".......f..f.....", "....f.ffff.f...."]],
    }, head=8)

SKINS = [
    ("Cinderblade Ronin", RONIN, "ronin"),
    ("Slagborn Knight", KNIGHT, "slagborn"),
    ("Pyreheart", PYREHEART, "pyreheart"),
    ("The Phoenix Reborn", PHOENIX, "phoenix"),
]
