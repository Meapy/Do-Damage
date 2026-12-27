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
# Lacquer armour burnt black, its cracks still glowing, laced in red; a helm with a gold crescent,
# a red war mask under burning eyes, a cape burnt to rags and a katana that never cooled.
RONIN = Skin(0x0311, {
    "right": [
        ".........gg.....",
        ".....kkkkkgG....",
        "....kkkkkkgK....",
        "....ggggggggG...",
        "...kkkkK4444....",
        "...rrrrR4455....",
        "....rrrrrrrrR...",
        "....grrrr888R...",
        "....rrrrkKK.....",
        "....rRrRkoK.....",
        "....kkkkokK.....",
        "....KkkkkKK.....",
        "....ggggggG.....",
        "....wwwwwWW.....",
        "...wwwwwWWWW....",
        ".....bbB..bbB...",
    ],
    "down": [
        "...g........g...",
        "...gg.kkkk.gG...",
        "....ggkkkKGG....",
        "...gggggggGGG...",
        "...k44444444K...",
        "...r45544554R...",
        "....rrrrrrRR....",
        "..gg.r8888R.gG..",
        ".grrgkkkkkKgrRg.",
        ".rrrrkkookKKrRR.",
        ".sS.kkokkoKK.sS.",
        "....kkkkkkKK....",
        "....ggggggGG....",
        "....wwwwwWWW....",
        "...wwwW..wwWW...",
        "...bbB....bbB...",
    ],
    "up": [
        "...g........g...",
        "...gg.kkkk.gG...",
        "....kkkkkkKK....",
        "....kkkkkkKK....",
        "...kggggggGGK...",
        "...rrrrrrrRRR...",
        "....rrrrrrRR....",
        "..gg.RRRRRR.gG..",
        ".grrgkkkkkKgrRg.",
        ".rrrrkkkkKKKrRR.",
        ".sS.kkkkkkKK.sS.",
        "....kkkkkkKK....",
        "....ggggggGG....",
        "....wwwwwWWW....",
        "...wwwW..wwWW...",
        "...bbB....bbB...",
    ],
}, Katana(), ("r", "g", "s"), {
    "k": [(124, 104, 114), (76, 62, 72), (48, 38, 46), (26, 18, 24)],
    "r": [(250, 112, 78), (204, 54, 42), (140, 32, 34), (86, 18, 24)],
    "g": GOLD, "s": SKIN, "b": BOOTS, "v": DARK,
    "w": [(176, 146, 144), (128, 102, 106), (88, 68, 74), (56, 42, 48)],
    "h": [(255, 250, 206), (255, 214, 108), (250, 132, 40), (206, 66, 22)],
}, {"o": (255, 150, 48), "e": (255, 232, 130), "x": (255, 255, 236), "4": (20, 10, 16), "5": (255, 236, 140),
    "7": (255, 140, 100), "8": (255, 240, 214)}, BLAZE, legs=("w", "b"),
    cloths=RAGGED, colors=cloth([(220, 70, 54), (168, 40, 40), (116, 26, 34), (70, 16, 26)], FIRE))

# --- The Slagborn Knight (Knight) ----------------------------------------------------------------
# Plate poured rather than forged: black slag split by veins of lava, a helm crowned with the
# spikes it cooled in, a burning slit for eyes, shoulders like boulders, a shield with a molten
# heart slung on his back, and a maul.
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
        ".....p..p..p....",
        ".....pp.pp.P....",
        "....pppppqPP....",
        "....iiiiiiiI....",
        "....pppP4444....",
        "....pppP4455....",
        "....ppppPP66....",
        "....iPPPPPP.....",
        "....iippppP.....",
        "....ipqqppP.....",
        "....ppqqqpP.....",
        "....PppqppP.....",
        "....iiiiiiI.....",
        "....pppqpPP.....",
        "....pppPpqPP....",
        ".....iiI..iiI...",
    ],
    "down": [
        "....p..pp..p....",
        "...pp.pppp.pP...",
        "....pppqqpPP....",
        "....ppppppPP....",
        "....44444444....",
        "....45544554....",
        "....PP6666PP....",
        "..ii.PPPPPP.iI..",
        "pppPpppppPppppP.",
        "pqqpppqqpPpqqpP.",
        ".iI.ppqqqqPP.iI.",
        "....pppqqpPP....",
        "....iiiiiiII....",
        "....ppppqPPP....",
        "...pqpP..ppPP...",
        "...iiI....iiI...",
    ],
    "up": [
        "....p..pp..p....",
        "...pp.pppp.pP...",
        "....ppppppPP....",
        "....pppqpPPP....",
        "....iiiiiiII....",
        "....ppppppPP....",
        "....pppppPPP....",
        "..ii.PPPPPP.iI..",
        "pppPpppppPppppP.",
        "pqqpppppppPqqpP.",
        ".iI.ppppppPP.iI.",
        "....ppppppPP....",
        "....iiiiiiII....",
        "....ppppqPPP....",
        "...pqpP..ppPP...",
        "...iiI....iiI...",
    ],
}, Maul(), ("p", "i", "i"), {
    "p": SLAG, "q": FIRE, "v": DARK,
    "i": [(226, 202, 188), (168, 144, 136), (116, 96, 96), (72, 58, 62)],
    "h": [(255, 240, 160), (255, 176, 58), (222, 84, 28), (120, 44, 34)],
}, {"o": (255, 222, 110), "x": (255, 255, 224), "y": (255, 252, 210), "4": (16, 8, 14), "5": (255, 236, 140),
    "6": (248, 116, 32)}, BLAZE, legs=("p", "i"),
    cloths=SLUNG, colors=cloth(SLAG, FIRE, i=(206, 182, 170), I=(96, 78, 80), P=(48, 40, 52), F=(255, 190, 66),
                               p=(98, 86, 100), q=(244, 104, 30)))

# --- Pyreheart (Sorcerer) ------------------------------------------------------------------------
# A sorcerer who gave his heart to the fire: hair of flame to his waist that never lies still, a
# long burnt coat open on the fire in his chest, and a wand that ends in a lick of it.
# redder than the fire on his coat, so his face stands clear of it
HAIR = [(255, 214, 92), (248, 138, 38), (214, 72, 28), (142, 30, 24)]
MANE = {
    "hang": (0, 4, ["..rqp", ".rqqp", ".srqq", "..rqp", ".srqq", ".Gsrq", "..GsG", "..O.."]),
    "swing": (0, 4, ["..rqp", ".rqqp", "srqqp", ".Gsrq", "..Gsr", ".O.Gs", "....O"]),
    "stream": (0, 2, ["....rq", "O.srqq", ".Gsrqqp", "GssrqqP", "..Gssrq", "O..GGsr", "....O.G"]),
    "back": (3, 6, [".rqppqqrs.", "rqqppqqrrs", "srqqpqrrsG", ".srqqqrsG.", ".GsrqrsG..", "..GsrsG.O.", "O..GsG....", "....O....."]),
}
PYREHEART = Skin(0x0325, {
    "right": [
        "...f..ff........",
        "..ff.ffff.f.....",
        "...ffffffffF....",
        "..fffffffffF....",
        "...ffff22242....",
        "...ffff12242....",
        "....fff2223.....",
        "....ggkkkC......",
        "....cccgrrR.....",
        "....ccccroo.....",
        "....ccccrox.....",
        "....CccccrR.....",
        "....ggggggG.....",
        "....ccccccC.....",
        "...ccccccCCC....",
        "...qqCqqcQqC....",
    ],
    "down": [
        ".....f...f......",
        "...f.ff.ff.f....",
        "....ffffffFF....",
        "...fffffffFFF...",
        "...ff242242fF...",
        "...ff142241fF...",
        "....f222223F....",
        "..cc.cr33rC.cC..",
        ".cccgcrrrRgCcCC.",
        ".cccccrooRccCCC.",
        ".kK.ccrxoRCC.kK.",
        "....ccrooRCC....",
        "....ggggggGG....",
        "....ccccrCCC....",
        "...cccccrcCCC...",
        "...qqCqqCqqCQ...",
    ],
    "up": [
        ".....f...f......",
        "...f.ff.ff.f....",
        "....ffffffFF....",
        "...fffffffFFF...",
        "...fffffffFFF...",
        "...ffFfffFfFF...",
        "....ffffffFF....",
        "..cc.CCCCCC.cC..",
        ".ccccccccCCCcCC.",
        ".cccccccccCcCCC.",
        ".kK.ccccccCC.kK.",
        "....ccccccCC....",
        "....ggggggGG....",
        "....cccccCCC....",
        "...ccccccCCCC...",
        "...qqCqqCqqCQ...",
    ],
}, Flame(), ("c", "c", "k"), {
    "f": HAIR, "q": FIRE, "g": GOLD, "b": BOOTS,
    "k": [(255, 226, 202), (240, 188, 154), (200, 140, 114), (146, 94, 82)],
    "c": [(146, 98, 116), (98, 60, 78), (66, 38, 54), (38, 20, 32)],
    "r": [(246, 104, 78), (190, 46, 44), (130, 28, 36), (80, 16, 26)],
}, {"o": (255, 178, 58), "x": (255, 252, 214), "e": (120, 52, 30), "1": (255, 224, 196), "2": (244, 192, 156),
    "3": (220, 158, 126), "4": (48, 14, 18), "5": (255, 132, 28)}, BLAZE,
    cloths=MANE, colors=cloth(HAIR, [(250, 112, 60), (212, 56, 34), (152, 30, 32), (96, 16, 26)], P=(255, 246, 176)),
    crowns={
        "right": [["..f..f..f.......", "...ffffff......."], ["....f..f........", "..f.ffffff......"]],
        "down": [["....f..f........", "....fffff.ff...."], ["......f..f......", "...ff.fffff....."]],
        "up": [["....f..f........", "....fffff.ff...."], ["......f..f......", "...ff.fffff....."]],
    })

# --- The Phoenix Reborn (Priest) -----------------------------------------------------------------
# The season's last prize: white and gold vestments under wings of flame, yellow at the shoulder
# and red at the tips, folded like a mantle until a blow throws them open; a bird's helm, beaked in
# gold and crested with burning plumes, and a sun on a sceptre.
WINGS = {
    # folded behind
    "hang": (0, 6, ["...pp", "..ppqq", ".ppqqr", ".pqqrrr", "pqqrrs", "pqrrsG", "qrrsG", "rrGGO", "GG.O", "O"]),
    # beating as it walks
    "swing": (0, 6, ["...pp", ".pppqq", "ppqqqr", "pqqrrr", "qqrrss", "qrrsGG", "rrsG.O", "GG.O", "O"]),
    "stream": (0, 4, ["pp", "qppp", "rqqppp", "GrqqqppP", ".Grrqqqq", "O.Grrrqq", "..O.Grrr", "....O.GG"]),
    # thrown open
    "right-up": (0, 1, ["pp......", "qppp....", "rqqppp..", "GrqqqppP", ".GrrqqqP", "O.GrrrqR", "..O.GrrR", "....O.GR"]),
    "right-cut": (0, 1, ["pp......", "qppp....", "rqqppp..", "GrqqqppP", ".GrrqqqP", "O.GrrrqR", "..O.GrrR", "....O.GR"]),
    "front": (0, 7, ["..p..........p..", ".pq..........pq.", "pqr..........pqr", "pqr..........qrr", "qrs..........qrs",
                     "qrG..........rsG", "rsG..........rGO", ".GO..........GO."]),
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
        ".hff.f..........",
        "..hhfff.gg......",
        "...hhffgggG.....",
        "....hfgggggG....",
        "....ggg88488....",
        "...fggg884876...",
        "...hffg98896....",
        "....hhfffH......",
        "....wgggwwW.....",
        "....wwwgwwW.....",
        "....wwwwgwW.....",
        "....WwwwwwW.....",
        "....ggggggG.....",
        "....wwwwwwW.....",
        "...wwwwwwwWW....",
        "...ggggggggG....",
    ],
    "down": [
        "......f..f......",
        "....h.ffff.H....",
        "....ggfhhfgG....",
        "...gggggggGGG...",
        "...g88888888G...",
        "...g84877848G...",
        "...h84866848H...",
        "..gg.h9669H.gG..",
        ".gwwgwggggWgwWg.",
        ".wwwwwwggwWwwWW.",
        ".kK.wwwggwWW.kK.",
        "....wwwggwWW....",
        "....ggggggGG....",
        "....wwwggWWW....",
        "...wwwwggwWWW...",
        "...ggggggggGG...",
    ],
    "up": [
        "......f..f......",
        "....h.ffff.H....",
        "....ggfhhfgG....",
        "...ggggffgGGG...",
        "...gggfhhfGGG...",
        "...ggggffgGGG...",
        "....ggfhhfGG....",
        "..gg.gghhgG.gG..",
        ".gwwgwwwwWWgwWg.",
        ".wwwwwwwwwWwwWW.",
        ".kK.wwwwwwWW.kK.",
        "....wwwwwwWW....",
        "....ggggggGG....",
        "....wwwwwWWW....",
        "...wwwwwwwWWW...",
        "...ggggggggGG...",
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
        "right": [["hff.ff..........", ".hhfff..gg......"], [".hf..f..........", ".hhffff.gg......"]],
        "down": [[".....f..f.......", "....h.ffff.H...."], [".......f..f.....", "....h.ffff.H...."]],
        "up": [[".....f..f.......", "....h.ffff.H...."], [".......f..f.....", "....h.ffff.H...."]],
    })

SKINS = [
    ("Cinderblade Ronin", RONIN, "ronin"),
    ("Slagborn Knight", KNIGHT, "slagborn"),
    ("Pyreheart", PYREHEART, "pyreheart"),
    ("The Phoenix Reborn", PHOENIX, "phoenix"),
]
