"""The Elder Undead Lair and the Elder Abyss: everything in them but their bosses."""
import math

from .mob import *  # noqa: F401,F403
from .mob import along, Looks, Man, S, W

LOOKS = Looks()

# ---- the Undead Lair: a king's dead, and what moved in after

CRYPT = ramp("#0c1018", "#262e3c", "#454f62", "#6c788c", "#9ca8b8", "#dce4ec")
GRAVEV = ramp("#0c0618", "#261440", "#46286c", "#6c449c", "#a078cc", "#e0c8f8")
MIST = ramp("#142440", "#34587c", "#5c8cb4", "#98c4e0", "#d8f2ff", "#ffffff")
SMOKEG = ramp("#0e1014", "#2c3038", "#505660", "#7c848e", "#b0b8c0", "#eef2f4")
MUD = ramp("#100804", "#34200e", "#5c3c1a", "#88602c", "#b88c4c", "#ecc88c")
TAR = ramp("#020206", "#0a0a14", "#161624", "#282840", "#50507c", "#a8a8e0")
TOMBGOLD = ramp("#241604", "#644410", "#a47c20", "#d8b444", "#f8e08c", "#ffffe0")


def crown(g, x, y, k=1.0, mat=TOMBGOLD, gem="#5cf0b8"):
    g.part(g.poly([(x - 6 * k, y), (x - 7 * k, y - 7 * k), (x - 3.4 * k, y - 3.6 * k), (x + .4 * k, y - 9 * k), (x + 4 * k, y - 3.6 * k), (x + 7.6 * k, y - 7 * k), (x + 6.8 * k, y)]), mat, "bevel", bevel=1.4, bias=.3)
    g.dots([(x, y - 2 * k), (x + 1, y - 2 * k)], gem); g.dots([(x - 4 * k, y - 1.6 * k), (x + 5 * k, y - 1.6 * k)], "#e83c50")


def helm(g, x, y, mat, crest=None):
    g.part(g.poly([(x - 7, y - 1), (x - 6, y - 6), (x, y - 9), (x + 6, y - 6), (x + 7.6, y - 1), (x + 3, y - 2), (x + 2, y + 3), (x + .6, y - 2), (x - 3, y - 2), (x - 4, y + 4), (x - 7, y + 3)]), mat, "bevel", bevel=1.8, bias=.3)
    if crest:
        g.part(g.poly([(x - 9, y - 4), (x - 6, y - 11), (x, y - 13), (x + 5, y - 10), (x + 1, y - 9), (x - 4, y - 7), (x - 6, y)]), crest, "bevel", bevel=1.6, bias=.1)


def lair_skeleton(p, kind="plain"):
    g = fig(p == 3); hit = p == 3
    if kind == "king":
        b = Man(g, p, 22, 1.1); b.cape(GRAVEV, 13, 43, -.2)
    b = bones(g, p, OLDBONE, 22, 1.1 if kind in ("king", "veteran") else 1.0, rag={"plain": None, "sword": SHROUD, "veteran": CRIMSON, "mage": None, "king": GRAVEV}[kind], glow=kind in ("mage", "king"))
    if kind == "mage":
        b.robe(GRAVEV, 7.4, 11, 45, 0, ragged=True); g.part(g.poly([(b.cx - 1 + b.lean, b.sy - 1), (b.cx + 4 + b.lean, b.sy - 1), (b.cx + 5, 42), (b.cx, 42)]), TOMBGOLD, "bevel", bevel=1, bias=-.2)
        for y in (24, 30, 36):
            g.dots([(b.cx + 2, y), (b.cx + 2, y + 1)], "#5cf0b8")
    left = b.at(-1, -3, 11)
    if kind in ("veteran",):
        bony(g, b, -1, left); g.part(g.ell(left[0] + 1, left[1], 7.6, 8.4), IRON, "round", bias=0); g.part(g.ring(left[0] + 1, left[1], 6.4, 1.6, ry=7.2), TOMBGOLD, "round"); g.part(g.ell(left[0] + 1, left[1], 2.2), TOMBGOLD, "round", bias=.6)
    elif kind == "mage":
        b.arm(-1, GRAVEV, left, OLDBONE, 5.4)
    else:
        bony(g, b, -1, left)
    x, y = b.hx, b.hy
    skullhead(g, x, y, 6.6, OLDBONE, open=3 if hit else 0)
    if kind == "sword":
        g.part(g.poly([(x - 7, y - 1), (x - 6, y - 6), (x, y - 8), (x + 6, y - 5), (x + 6, y - 3), (x - 1, y - 4)]), SHROUD, "bevel", bevel=1.4, bias=.4); g.part(g.poly([(x - 6, y - 2), (x - 11, y + 3), (x - 6, y + 4)]), SHROUD, "bevel", bevel=1.2)
    if kind == "veteran":
        helm(g, x, y, IRON, CRIMSON); epaul(g, b, IRON)
    if kind == "mage":
        g.part(g.poly([(x - 9, y + 6), (x - 9, y - 4), (x - 3, y - 11), (x + 5, y - 10), (x + 9, y - 3), (x + 5, y - 5), (x - 2, y - 5), (x - 5, y + 1), (x - 4, y + 8)]), GRAVEV, "bevel", bevel=2.2, bias=.4)
    if kind == "king":
        crown(g, x + .6, y - 4); epaul(g, b, TOMBGOLD)
    if kind == "plain":     # a thigh bone, someone else's
        def tool(x, y, a):
            P = along(x, y, a); g.part(g.limb([P(-4, 0), P(16, 0)], 3, smooth=False), OLDBONE, "round"); g.part(g.ell(*P(17, -2), 2.8), OLDBONE, "round", bias=.3); g.part(g.ell(*P(17, 2.4), 2.8), OLDBONE, "round", bias=.2)
    elif kind == "mage":
        def tool(x, y, a):
            e = staff(g, x, y, a, 20, 16, 2.4, SHROUD); g.halo(*e, 9, "#5cf0b8", 140); soulfire(g, e[0], e[1] + 1, 10, 7, p); skullhead(g, e[0], e[1] + 2, 3.6, teeth=0)
    else:
        def tool(x, y, a):
            blade(g, x, y, a, {"sword": 20, "veteran": 22, "king": 27}[kind], {"king": 6.4}.get(kind, 4.6), VERD, TOMBGOLD if kind != "sword" else IRON)
    if hit:
        if kind == "mage":
            tool(46, 28, 70); b.arm(1, GRAVEV, (46, 28), OLDBONE, 5.4)
            for q, y2, r in ((75, 14, 3.6), (83, 22, 4.4), (75, 32, 3.6)):
                skullhead(g, q, y2, r, SOUL, "#064032", teeth=0)
        else:
            tool(45, 23, 84)
            if kind != "plain":
                swipe(g, 46 + (kind == "king") * 5, 25, 25 + (kind == "king") * 3, SOUL if kind == "king" else VERD, -70, 26, 6)
            bony(g, b, 1, (45, 23))
    else:
        h = b.at(1, 5, 9); tool(h[0], h[1], 16)
        if kind == "mage":
            b.arm(1, GRAVEV, h, OLDBONE, 5.4)
        else:
            bony(g, b, 1, h)
    return g.image()


def epaul(g, b, mat):
    for d in (-1, 1):
        x, y = b.at(d, 0, -1); g.part(g.poly([(x - 4.4, y + 2), (x - 3, y - 3), (x + 3, y - 3), (x + 4.6, y + 2)]), mat, "bevel", bevel=1.4, bias=.3 - .3 * (d < 0))


def wrapped(p, kind="plain"):
    """The lair's mummies: servant, king, pharaoh."""
    from realm2.drawn.lands2 import bandaged
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 22, 1.0 if kind == "plain" else 1.08)
    if kind == "pharaoh":
        b.cape(BLUE, 12, 42, -.6)
    for d in (-1, 1):
        fx = b.cx + d * 4.6 + (b.s if d < 0 else -b.s * .8); bandaged(g, (b.cx + d * 3.4, b.hip - 1), (fx, 44.4), 7, 5.6, 4, -.3 * (d < 0)); g.part(g.poly([(fx - 2.8, 43), (fx + 2, 43), (fx + 5, 45.6), (fx - 2.8, 45.6)]), LINEN, "bevel", bevel=1.2)
    l = b.at(-1, -2, 11 - hit * 8); bandaged(g, b.at(-1, 0, 0), l, 5.6, 4.8, 3, -.4); g.part(g.ell(*l, 2.6), MUMMY, "round")
    c = b.cx + b.lean * .6
    bandaged(g, (c + b.lean * .4, b.sy - 3), (b.cx, b.hip), 15, 12, 5)
    g.part(g.limb([(l[0], l[1] + 1), (l[0] - 2, l[1] + 7), (l[0] + b.s, l[1] + 11)], [2.4, 2, 1.2]), LINEN, "round", bias=-.2)
    if kind != "plain":
        g.part(g.poly([(c - 8 + b.lean * .4, b.sy - 3), (c + 8 + b.lean * .4, b.sy - 3), (c + 6, b.sy + 3), (c, b.sy + 6), (c - 6, b.sy + 3)]), TOMBGOLD, "bevel", bevel=1.6, bias=.2)
        for q in (-4, 0, 4):
            g.dots([(c + q, b.sy + 1 + (q == 0) * 2)], "#4080e8" if q else "#e83c50")
        g.part(g.poly([(b.cx - 7, 30), (b.cx + 7, 30), (b.cx + 7, 33), (b.cx + 3, 33), (b.cx + 2.4, 42), (b.cx - 2, 42), (b.cx - 3, 33), (b.cx - 7, 33)]), TOMBGOLD, "bevel", bevel=1.2)
    x, y = b.hx, b.hy
    if kind == "pharaoh":
        g.part(g.poly([(x - 9, y + 11), (x - 9.4, y - 3), (x - 5, y - 9), (x + 6, y - 9), (x + 10, y - 3), (x + 9.6, y + 10), (x + 5, y + 7), (x - 5, y + 7)]), BLUE, "bevel", bevel=2.6, bias=-.1)
        for q in (-1, 3, 7):
            g.stroke([(x - 9, y + q), (x - 6, y + q)], "#f8e08c", smooth=False); g.stroke([(x + 7, y + q), (x + 9, y + q)], "#f8e08c", smooth=False)
    bandaged(g, (x, y - 7), (x + .4, y + 6.4), 12.4, 11, 4, .3)
    g.part(g.poly([(x - 3, y - 2), (x + 7, y - 2), (x + 6.6, y + 1.6), (x - 2.6, y + 1.6)]), DARK, "flat"); lit(g, x - 1, y - 1, "#5cf0b8", 2, 2); lit(g, x + 4, y - 1, "#5cf0b8", 2, 2)
    if hit:
        g.part(g.ell(x + 2, y + 4.4, 3, 2), DARK, "flat")
    if kind == "king":
        crown(g, x + .4, y - 4.6)
    if kind == "pharaoh":
        g.part(g.poly([(x - 7, y - 4), (x - 5, y - 8), (x + 6, y - 8), (x + 8, y - 4)]), TOMBGOLD, "bevel", bevel=1.2, bias=.3); g.part(g.limb([(x + 1, y - 7), (x + 2, y - 12), (x + 5, y - 13)], [2.6, 2.2, 1.8]), TOMBGOLD, "round", bias=.4)

    def tool(x, y, a):
        if kind == "king":
            P = along(x, y, a); staff(g, x, y, a, 16, 12, 2.4, TOMBGOLD); g.part(g.limb([P(15, 0), P(22, 0), P(24, 4), P(20, 6)], [2.6, 2.6, 2.6, 1.4]), TOMBGOLD, "round", bias=.4)
            for q in (-9, -3, 6, 12):
                g.dots([P(q, 0)], "#4080e8")
        if kind == "pharaoh":
            P = along(x, y, a); staff(g, x, y, a, 15, 14, 2.6, TOMBGOLD); g.part(g.ring(*P(22, 0), 4.6, 2.4), TOMBGOLD, "round", bias=.4); g.part(g.limb([P(15, -6), P(15, 6)], 2.6, smooth=False), TOMBGOLD, "round", bias=.4); g.halo(*P(22, 0), 7, "#5cf0b8", 130); g.dots([P(22, 0), P(23, 0), P(22, 1)], "#c0ffe4")
    if hit:
        if kind == "plain":
            bandaged(g, b.at(1, 0, 0), (45, 21), 5.8, 5, 4, .2); g.part(g.ell(46, 21, 3), MUMMY, "round")
            for y2, e in ((16, 66), (22, 78), (28, 64)):
                g.part(g.limb([(47, 21), (56, y2 - 2), (e, y2)], [2, 3, 1.6]), LINEN, "bevel", bevel=1, bias=.2)
        else:
            tool(46, 24, 80); bandaged(g, b.at(1, 0, 0), (46, 24), 5.8, 5, 4, .2); g.part(g.ell(46, 24, 2.8), MUMMY, "round")
            star(g, 80, 21, 8, SOUL if kind == "pharaoh" else TOMBGOLD, 0, .8); star(g, 80, 21, 4, WHITE, 45, 1)
    else:
        h = b.at(1, 5, 8 if kind != "plain" else 5); tool(h[0], h[1], 8); bandaged(g, b.at(1, 0, 0), h, 5.8, 5, 3, .2); g.part(g.ell(*h, 2.8), MUMMY, "round", bias=.3)
    return g.image()


def reaper(p):
    """The one all the rest of them are waiting for."""
    g = fig(p == 3); b = Man(g, p, 21, 1.04); hit = p == 3; t = (0, -1, 1, 0)[p]
    for x, h in ((12, 5), (22, 7), (31, 5)):
        soulfire(g, x, 46, h, 9, p + x, 2)
    b.robe(CAPER, 8, 13, 44, 0, ragged=True)
    b.arm(-1, CAPER, b.at(-1, -2, 9), OLDBONE, 7)
    for i in range(3):
        g.part(g.ell(b.cx - 4 + i * 4 + b.lean * .3, 30 + (i == 1), 1.8), OLDBONE, "round", bias=.2)
    x, y = b.hood(CAPER, DARK, 6)
    skullhead(g, x + 1.6, y + 1, 5.6, OLDBONE, "#ff3c3c", open=3 if hit else 0)
    g.part(g.poly([(x - 8, y + 2), (x - 7, y - 5), (x, y - 9), (x + 7, y - 5), (x + 7, y - 3), (x, y - 5), (x - 5, y - 1), (x - 5, y + 5)]), CAPER, "bevel", bevel=1.8, bias=.5)

    def scythe(x, y, a, d=1):
        P = along(x, y, a); g.part(g.limb([P(-18, 0), P(24, 0)], 2.4, smooth=False), WOOD_D, "round")
        g.part(g.poly([P(23, -1), P(26, d * 6), P(23, d * 12), P(15, d * 17), P(19, d * 11), P(20, d * 5), P(19, 0)]), STEEL, "bevel", bevel=1.8, bias=.4)
        g.stroke([P(25, d * 6), P(22, d * 11), P(16, d * 16)], "#ffffff", smooth=False)
    if hit:
        swipe(g, 54, 24, 32, SOUL, -60, 40, 8, .2); scythe(46, 25, 74, 1); b.arm(1, CAPER, (46, 25), OLDBONE, 7)
    else:
        h = b.at(1, 5, 9); scythe(h[0] + 1, h[1] + 1, -3, 1); b.arm(1, CAPER, h, OLDBONE, 7)
    return g.image()


CAPER = ramp("#020206", "#0a0a12", "#181822", "#2a2a38", "#484860", "#9090a8")
WOOD_D = ramp("#0c0806", "#241812", "#40301f", "#604a30", "#8c7048", "#c8a878")


def lair_vampire(p, king=False):
    """Crypt nobility: older than Ruthven's house, and not on speaking terms with it."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 22, 1.0 + .08 * king)
    m, lining = (SHROUD, GRAVEV) if not king else (CAPER, CRIMSON)
    g.part(g.poly([(b.cx - 9 + b.lean, b.sy - 4), (b.cx + 9 + b.lean, b.sy - 4), (b.cx + 13 + b.s, 43), (b.cx + 7, 41), (b.cx, 44), (b.cx - 8, 41), (b.cx - 14 + b.s, 44)]), lining, "bevel", bevel=3, bias=-.4)
    b.legs(DARK, DARK, 5.6)
    b.torso(lining, 7.6, 5.6, .2)
    g.part(g.poly([(b.cx - 1.4 + b.lean, b.sy - 3), (b.cx + 4 + b.lean, b.sy - 3), (b.cx + 2.6, 28), (b.cx + .6, 28)]), CLOTH, "bevel", bevel=1.2, bias=.4)
    g.dots([(b.cx + 1 + b.lean, b.sy), (b.cx + 2 + b.lean, b.sy), (b.cx + 1 + b.lean, b.sy + 1)], "#e83c50" if not king else "#f8e08c")
    b.belt(DARK, TOMBGOLD, 30, 6.4)
    for d in (-1, 1):
        g.part(g.poly([(b.cx + d * 6 + b.lean, b.sy - 5), (b.cx + d * 10 + b.lean, b.sy - 1), (b.cx + d * 13 + b.s, 30), (b.cx + d * 14 + b.s, 43), (b.cx + d * 9 + b.s * .5, 41), (b.cx + d * 7, 28)]), m, "bevel", bevel=2.2, bias=.1 - .4 * (d < 0))
    b.arm(-1, m, b.at(-1, 0, 10), VAMP, 5.4)
    x, y = b.hx, b.hy
    for d in (-1, 1):
        g.part(g.poly([(x + d * 3, y + 9), (x + d * 12, y - 6), (x + d * 8, y + 9)]), m, "bevel", bevel=1.6, bias=.2 - .3 * (d < 0))
    if king:
        g.part(g.poly([(x - 7, y - 5), (x - 10, y + 6), (x - 8, y + 13), (x - 4, y + 8), (x - 4, y - 2)], smooth=True), WHITE, "round", bias=-.3)
    b.head(VAMP, 5.8, 6.6)
    hair = DARK if not king else WHITE
    g.part(g.poly([(x - 7, y + 2), (x - 7, y - 5), (x - 2, y - 9), (x + 4, y - 8), (x + 7, y - 4), (x + 2, y - 5), (x + .4, y - 2), (x - 2, y - 5), (x - 4, y - 3), (x - 5, y + 3)]), hair, "bevel", bevel=1.6, bias=.3)
    g.dots([(x, y - 1), (x + 1, y - 1), (x + 4, y - 1), (x + 5, y - 1)], "#ff3c3c"); g.stroke([(x - 1, y - 3), (x + 1, y - 2)], INK, smooth=False); g.stroke([(x + 4, y - 2), (x + 6, y - 3)], INK, smooth=False)
    if hit:
        mouth(g, x + 2, y + 4, 6, 4, 2)
    else:
        g.stroke([(x, y + 3), (x + 5, y + 3)], "#584058", smooth=False); g.dots([(x + 1, y + 4), (x + 4, y + 4)], "#ffffff")
    if king:
        crown(g, x, y - 5, .9, gem="#e83c50")
    if hit:
        b.arm(1, m, (43, 20), VAMP, 5.6)
        for a, ln in ((68, 5), (90, 6), (112, 5)):
            spike(g, 44, 20, a, ln, 2, VAMP, .4)
        for q, y2, r in ((58, 13, .5), (70, 21, .62), (57, 30, .46)):
            bat(g, (int(q) // 3) % 3, CRIMSON if king else GRAVEV, lining, m, r, ears=7, x=q, y=y2, fangs=False)
    else:
        h = b.at(1, 5, 5); b.arm(1, m, h, VAMP, 5.6, elbow=b.at(1, 5, 9))
        g.part(g.poly([(h[0] - 3, h[1] - 10), (h[0] + 4, h[1] - 10), (h[0] + 3, h[1] - 4), (h[0] + 1.4, h[1] - 3), (h[0] - .6, h[1] - 3), (h[0] - 2, h[1] - 4)]), TOMBGOLD if king else IRON, "bevel", bevel=1.2, bias=.3); g.stroke([(h[0] - 2, h[1] - 10), (h[0] + 3, h[1] - 10)], "#dc3c34", smooth=False); g.part(g.limb([(h[0] + .4, h[1] - 4), (h[0] + .4, h[1] + 1)], 1.6, smooth=False), TOMBGOLD if king else IRON, "round")
    return g.image()


def spectre(p, kind="grey"):
    """What's left when even the bones are gone."""
    g = fig(); m = {"grey": SMOKEG, "blue": MIST, "white": GHOST}[kind]; hit = p == 3
    if kind == "white":
        g.halo(24, 20, 19, "#d8f2ff", 90)
    x, y = spook(g, p, m, 24, 18, 12 if kind != "blue" else 11, 26, {"grey": 4, "blue": 3, "white": 5}[kind], .2)
    t = (0, -1.6, 1, 0)[p]
    if kind == "grey":      # a gaoler's: chains across him, a lock
        hollow(g, x, y, "#ff5c4c", 2.4 * hit)
        chain(g, [(12, 24 + t), (24, 32 + t), (37, 25 + t)], IRON); chain(g, [(36, 24 + t), (24, 33 + t), (13, 36 + t)], IRON)
        g.part(g.poly([(20.6, 30 + t), (28, 30 + t), (28, 37 + t), (20.6, 37 + t)]), TOMBGOLD, "bevel", bevel=1.4); g.dots([(24, 33 + t), (24, 34 + t)], INK)
    if kind == "blue":      # weeping: long hair, hands to her face
        g.part(g.poly([(x - 12, y + 14), (x - 13, y - 2), (x - 8, y - 11), (x + 2, y - 13), (x + 9, y - 9), (x + 11, y + 2), (x + 10, y + 12), (x + 7, y - 2), (x + 2, y - 6), (x - 5, y - 4), (x - 7, y + 6)]), BLUE, "bevel", bevel=2.4, bias=.2)
        hollow(g, x + 1, y, None, 3 * hit)
        for d in (-1, 1):
            g.stroke([(x + 1 + d * 3, y + 1), (x + 1 + d * 3, y + 5 + p), (x + 1 + d * 3.4, y + 8)], "#ffffff", smooth=False)
            if not hit:
                g.part(g.limb([(24 + d * 11, 30 + t), (24 + d * 8, 34 + t), (x + 1 + d * 4.4, y + 11)], [5, 4.6, 3.4]), m, "round", bias=.4)
    if kind == "white":     # a shroud with a wreath, arms wide
        for d in (-1, 1):
            g.part(g.poly([(24 + d * 10, 19 + t), (24 + d * 21, 15 + t - hit * 5), (24 + d * 22, 20 + t - hit * 4), (24 + d * 18, 24 + t), (24 + d * 20, 30 + t), (24 + d * 14, 28 + t), (24 + d * 11, 33 + t)]), m, "bevel", bevel=2, bias=.2 - .3 * (d < 0))
        hollow(g, x, y, "#64c8ff", 3 * hit)
        for i in range(7):
            a = -84 + i * 28; Q = along(24, 13 + t, a); g.part(g.ell(*Q(8.4, 0), 2.4), (LEAF, CRIMSON)[i % 2], "round", bias=.1)
    if hit:
        for i, r in enumerate((13, 18, 23)):
            g.stroke([along(24, y + 5, a)(r, 0) for a in range(60, 121, 10)], "#ffffff", 230 - i * 50, smooth=False)
    return g.image()


def ghostly(p, kind):
    """The king's own household, still in their places: mist from the belt down."""
    g = fig(p == 3); hit = p == 3; t = (0, -1.4, 1, 0)[p]; s = (0, 1.6, -1.6, 3)[p]
    big_ = kind in ("knight", "paladin", "warrior")
    b = Man(g, p, 22, 1.08 if big_ else .98); b.t = 0
    low = [(b.cx + 9 - s, 41), (b.cx + 5 - s * 1.4, 45.4), (b.cx + 2 - s, 41), (b.cx - 2 - s * 1.6, 46), (b.cx - 6 - s, 41), (b.cx - 9 - s * 1.4, 44)]
    g.part(g.poly([(b.cx - 8 + b.lean, b.sy + 5), (b.cx + 8 + b.lean, b.sy + 5), (b.cx + 9, 33)] + low + [(b.cx - 9, 33)]), MIST, "round", bias=-.1)
    trim = {"archer": LEAF, "warrior": CRIMSON, "mage": GRAVEV, "rogue": SHROUD, "paladin": TOMBGOLD, "knight": NAVY}[kind]
    if kind in ("paladin", "knight"):
        b.cape(trim, 12, 41, -.3)
    b.arm(-1, MIST, b.at(-1, -2, 10), MIST, 5)
    b.torso(MIST, 8, 6, .2)
    g.part(g.poly([(b.cx - 5 + b.lean, b.sy - 3), (b.cx + 5 + b.lean, b.sy - 3), (b.cx + 4 + b.lean * .6, 34), (b.cx, 37), (b.cx - 4 + b.lean * .6, 34)]), trim, "bevel", bevel=1.6, bias=.1)
    if kind == "paladin":
        g.dots([(b.cx + b.lean, y) for y in range(20, 30)] + [(b.cx + b.lean + q, 23) for q in (-2, -1, 1, 2)], "#ffffff")
    b.belt(SHROUD, TOMBGOLD, 32, 7)
    x, y = b.hx, b.hy
    b.head(MIST, 6, 6.4, .5)
    g.dots([(x, y - 1), (x + 1, y - 1), (x, y), (x + 1, y), (x + 4, y - 1), (x + 5, y - 1), (x + 4, y), (x + 5, y)], "#102040"); g.dots([(x + 1, y - 1), (x + 5, y - 1)], "#5cf0b8")
    if hit:
        g.part(g.ell(x + 2.6, y + 4, 2, 2.4), DARK, "flat", bias=0, line=False, shadow=False)
    if kind == "archer":
        g.part(g.poly([(x - 8, y + 5), (x - 8, y - 3), (x - 3, y - 9), (x + 4, y - 9), (x + 8, y - 3), (x + 4, y - 5), (x - 2, y - 5), (x - 4, y), (x - 4, y + 7)]), LEAF, "bevel", bevel=2, bias=.1)
        g.part(g.limb([(x + 2, y - 8), (x - 5, y - 14), (x - 11, y - 13)], [2.4, 2.6, 1]), RED, "round", bias=.3)
    if kind == "warrior":
        helm(g, x, y, STEEL)
        for d in (-1, 1):
            g.part(g.limb([(x + d * 6, y - 5), (x + d * 10, y - 7), (x + d * 10, y - 13)], [3.6, 3, .8]), BONE, "round", bias=.3)
    if kind == "mage":
        g.part(g.poly([(x - 12, y - 3), (x + 12, y - 4), (x + 10, y - 1), (x - 10, y)]), GRAVEV, "bevel", bevel=1.2, bias=.3); g.part(g.poly([(x - 7, y - 3), (x - 4, y - 11), (x - 7, y - 16), (x + 2, y - 13), (x + 7, y - 4)]), GRAVEV, "bevel", bevel=2, bias=.3); star(g, x + 1, y - 7, 2.6, TOMBGOLD, 0, 1)
    if kind == "rogue":
        g.part(g.poly([(x - 8, y + 7), (x - 8, y - 3), (x - 3, y - 9), (x + 4, y - 9), (x + 8, y - 3), (x + 7, y - 2), (x - 3, y - 3), (x - 4, y + 8)]), SHROUD, "bevel", bevel=2, bias=.4); g.part(g.poly([(x - 5, y + 2), (x + 7, y + 2), (x + 5, y + 8), (x - 3, y + 8)]), CRIMSON, "bevel", bevel=1.2, bias=0)
    if kind in ("paladin", "knight"):
        m = STEEL if kind == "knight" else WHITE
        g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 8, y + 5), (x + 3, y + 8), (x - 5, y + 7), (x - 7, y + 3)]), m, "round", bias=.4, gain=1.1)
        if kind == "knight":
            g.part(g.poly([(x - 1, y - 2), (x + 8, y - 2), (x + 8, y + 1), (x - 1, y + 1)]), DARK, "flat"); lit(g, x + 1, y - 1, "#5cf0b8", 2, 2, None); lit(g, x + 5, y - 1, "#5cf0b8", 2, 2, None)
            g.part(g.limb([(x, y - 7), (x - 5, y - 10), (x - 11, y - 6)], [3, 4.4, 1.6]), NAVY, "round", bias=.3)
        else:
            g.part(g.poly([(x - .6, y - 1), (x + 8, y - 1), (x + 8, y + 1), (x + 4, y + 1), (x + 4, y + 6), (x + 2, y + 6), (x + 2, y + 1), (x - .6, y + 1)]), DARK, "flat"); g.dots([(x + 1, y), (x + 6, y)], "#5cf0b8")
            for d in (-1, 1):
                g.part(g.poly([(x + d * 7, y - 4), (x + d * 14, y - 12), (x + d * 12, y - 5), (x + d * 13, y - 3), (x + d * 7, y)]), TOMBGOLD, "bevel", bevel=1.4, bias=.2)
        epaul(g, b, m)
    # what each still holds
    if kind == "archer":
        if hit:
            P = along(44, 21, 90); g.part(g.limb([P(-3, -15), P(3, -10), P(5, 0), P(3, 10), P(-3, 15)], [1.6, 2.8, 3, 2.8, 1.6]), WOOD, "round", bias=.2); g.stroke([P(-3, -15), P(-3, 15)], "#d8f2ff", smooth=False)
            b.arm(1, MIST, (47, 21), MIST, 5); g.part(g.limb([(58, 21), (78, 21)], 1.8, smooth=False), SOUL, "round", bias=.4); g.part(g.poly([(76, 17), (86, 21), (76, 25)]), SOUL, "bevel", bevel=1.4, bias=.7)
        else:
            h = b.at(1, 5, 7); P = along(h[0], h[1], 80); g.part(g.limb([P(-4, -15), P(2, -10), P(4, 0), P(2, 10), P(-4, 15)], [1.6, 2.8, 3, 2.8, 1.6]), WOOD, "round", bias=.2); g.stroke([P(-4, -15), P(-4, 15)], "#d8f2ff", smooth=False); b.arm(1, MIST, h, MIST, 5)
    elif kind == "mage":
        if hit:
            b.arm(1, MIST, (43, 20), MIST, 5); g.halo(64, 20, 14, "#a078cc", 110); g.part(g.ell(64, 20, 9), GRAVEV, "round", bias=.5); g.part(g.ell(64, 20, 5), SOUL, "round", bias=.8, line=False); star(g, 82, 20, 6, SOUL, 0, .8)
        else:
            h = b.at(1, 5, 6); b.arm(1, MIST, h, MIST, 5); g.halo(h[0] + 1, h[1] - 7, 7, "#a078cc", 130); g.part(g.ell(h[0] + 1, h[1] - 7, 4.4 + .6 * (p == 1)), GRAVEV, "round", bias=.7); g.part(g.ell(h[0] + 1, h[1] - 7, 2), SOUL, "round", bias=1, line=False)
    elif kind == "rogue":
        l = b.at(-1, -2, 10); blade(g, *l, 205, 11, 3.6, VERD, IRON, guard=2.6)
        if hit:
            for y2 in (15, 26):
                blade(g, 54, y2, 90, 18, 3.8, VERD, IRON, guard=2.8)
            b.arm(1, MIST, (44, 20), MIST, 5)
        else:
            h = b.at(1, 5, 9); blade(g, *h, 40, 13, 3.8, VERD, IRON, guard=2.8); b.arm(1, MIST, h, MIST, 5)
    else:
        if kind in ("paladin", "knight"):
            l = b.at(-1, -3, 9); g.part(g.poly([(l[0] - 5, l[1] - 7), (l[0] + 6, l[1] - 7), (l[0] + 6, l[1] + 2), (l[0] + .6, l[1] + 9), (l[0] - 5, l[1] + 2)]), trim, "bevel", bevel=2, bias=.1); g.dots([(l[0], l[1] + q) for q in range(-5, 6)] + [(l[0] + q, l[1] - 2) for q in (-3, -2, -1, 1, 2, 3)], "#ffffff")
        ln, w = {"warrior": (0, 0), "paladin": (0, 0), "knight": (25, 5)}[kind]

        def tool(x, y, a):
            P = along(x, y, a)
            if kind == "warrior":
                staff(g, x, y, a, 19, 9, 2.4); g.part(g.poly([P(12, 1), P(18, 1), P(22, 8), P(15, 11), P(9, 9)]), STEEL, "bevel", bevel=2, bias=.4); g.part(g.poly([P(12, -1), P(18, -1), P(22, -8), P(15, -11), P(9, -9)]), STEEL, "bevel", bevel=2, bias=.1)
            elif kind == "paladin":
                staff(g, x, y, a, 17, 8, 2.4); g.part(g.poly([P(13, -7), P(23, -7), P(23, 7), P(13, 7)]), WHITE, "bevel", bevel=2, bias=.1); g.part(g.poly([P(16, -7.4), P(20, -7.4), P(20, 7.4), P(16, 7.4)]), TOMBGOLD, "bevel", bevel=1)
            else:
                blade(g, x, y, a, ln, w, STEEL, TOMBGOLD)
        if hit:
            swipe(g, 49, 24, 29, SOUL, -66, 34, 7, .2); tool(46, 23, 82); b.arm(1, MIST, (46, 23), MIST, 5.6)
        else:
            h = b.at(1, 5, 9); tool(h[0], h[1], 14); b.arm(1, MIST, h, MIST, 5.6)
    return g.image()


def ghost_bat(p):
    g = fig(); bat(g, p, MIST, MIST, GHOST, 1.06, "#5cf0b8", 8, y=23); return g.image()


def brown_bat(p):
    g = fig(); bat(g, p, MUD, LEATHER, CLOAKB, 1.06, "#fcd040", 9, y=23); return g.image()


CLOAKB = ramp("#0c0604", "#2c180c", "#4c2c16", "#744824", "#a47440", "#dcb47c")


def black_slime(p):
    """Tar out of the lowest crypt. It keeps what it dissolves last: the skulls."""
    g = fig(); w, h = ((17, 25), (19, 22), (16, 28), (15, 33))[p]; floor(g, 24, 19); top = 45.4 - h
    slime(g, 24, 45.4, w, h, TAR, drips=((-15, 3), (14, 3.6), (3, 3)))
    skullhead(g, 24, top + h * .45, 6, OLDBONE, "#ff3c3c", open=2 * (p == 3))
    g.part(g.limb([(11, 40), (18, 42)], 2.2, smooth=False), OLDBONE, "round", bias=-.3); g.part(g.limb([(33, 37), (36, 42)], 2.2, smooth=False), OLDBONE, "round", bias=-.3)
    for x, y, r in ((14, top + h * .5, 1.6), (33, top + h * .42, 2.2), (30, top + h * .72, 1.4)):
        g.part(g.ell(x, y, r), TAR, "round", bias=1, line=False, shadow=False)
    return g.image()


def brown_slime(p):
    """Grave mud, with the roots still in and one great eye."""
    g = fig(); w, h = ((18, 24), (19.6, 21), (16.6, 27), (15, 32))[p]; floor(g, 24, 19); top = 45.4 - h
    slime(g, 24, 45.4, w, h, MUD, drips=((-16, 3), (14, 4), (5, 3)))
    for x, a in ((15, -30), (24, 4), (32, 28)):
        P = along(x, top + 5, a); g.part(g.limb([P(0, 0), P(4, 1), P(8, -1)], [2.4, 1.8, .8]), CLOAKB, "round", bias=-.1)
    eyeball(g, 24, top + h * .48, 6.8, YELLOW, 1.6, .05 * (p == 3), "#a05838")
    for d in (-1, 1):
        g.part(g.poly([(24 - 8, top + h * .48 - d * 2), (24, top + h * .48 - d * (8 - 2 * (p == 2))), (32, top + h * .48 - d * 2), (24, top + h * .48 - d * 5)]), MUD, "bevel", bevel=1.2, bias=.4 * d)
    for x, y in ((12, 40), (34, 39), (38, 43)):
        g.part(g.ell(x, y, 2.4, 1.6), STONE, "round", bias=0)
    return g.image()


def construct(p, titan=False):
    """The crypt's masons made these to carry the lids. The Titan is the one that carried the king's."""
    m, hot, fl = (BRONZE, "#ffbc34", FIRE) if titan else (CRYPT, "#64ecf0", CYAN)
    g = fig(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 0)[p]; t = (0, 1, 0, 0)[p]; ln = 3 * hit
    floor(g, 23, 17)
    for d in (-1, 1):
        x = 23 + d * 7 + s * d
        g.part(g.poly([(23 + d * 4 - 4, 30), (23 + d * 6 + 4, 30), (x + 4.6, 41), (x - 4.6, 41)]), m, "bevel", bevel=2.4, bias=-.2 - .3 * (d < 0)); g.part(g.poly([(x - 5, 39.6), (x + 5, 39.6), (x + 6.6, 45.6), (x - 5.4, 45.6)]), m, "bevel", bevel=1.8, bias=.1 - .3 * (d < 0))

    def fist(x, y, r=6.0):
        g.part(g.poly([(x - r, y - r * .8), (x + r * .8, y - r), (x + r, y + r * .7), (x + r * .4, y + r), (x - r * .8, y + r * .9)]), m, "bevel", bevel=2.2, bias=.2)
        for q in (-.4, .1, .6):
            g.stroke([(x + q * r, y + r * .2), (x + q * r, y + r * .8)], INK, 180, smooth=False)
    g.part(g.limb([(9, 17 + t), (5, 27 + t)], [8, 7], smooth=False), m, "round", bias=-.4); fist(5.6, 33 + t, 5.6)
    g.part(g.poly([(8 + ln, 12 + t), (38 + ln, 12 + t), (41 + ln, 19 + t), (34 + ln * .5, 32), (12 + ln * .5, 32), (5 + ln, 19 + t)]), m, "bevel", bevel=4, bias=.1)
    g.halo(23 + ln, 22 + t, 9, hot, 120)
    if titan:
        g.part(g.ell(23 + ln, 22 + t, 6.6), DARK, "flat"); flame(g, 23 + ln, 28 + t, 11, 10, p, FIRE, 3)
        for q in (-4, 0, 4):
            g.stroke([(23 + ln + q, 16 + t), (23 + ln + q, 28 + t)], "#56300f", smooth=False)
        g.part(g.ring(23 + ln, 22 + t, 7, 2.2), TOMBGOLD, "round", bias=.3)
    else:
        g.stroke([(23 + ln, 15 + t), (17 + ln, 22 + t), (23 + ln, 29 + t), (29 + ln, 22 + t), (23 + ln, 15 + t)], hot, smooth=False); g.stroke([(23 + ln, 18 + t), (23 + ln, 26 + t)], "#ffffff", smooth=False); g.stroke([(20 + ln, 22 + t), (26 + ln, 22 + t)], "#ffffff", smooth=False)
        for a in ([(10, 16), (13, 20)], [(36, 15), (33, 21)], [(14, 28), (17, 30)]):
            g.stroke([(x + ln, y + t) for x, y in a], hot, 210, smooth=False)
    for d in (-1, 1):
        x = 23 + d * 15 + ln
        g.part(g.poly([(x - 6, 15 + t), (x - 4, 7 + t), (x + 4, 7 + t), (x + 6, 15 + t), (x + 4, 19 + t), (x - 4, 19 + t)]), m, "bevel", bevel=2.4, bias=.4 - .4 * (d < 0))
        if titan:
            spike(g, x, 8 + t, d * 16, 7, 4, IRON, .2)
    x, y = 24 + ln, 8 + t
    g.part(g.poly([(x - 6, y + 5), (x - 6, y - 4), (x - 3, y - 7), (x + 4, y - 7), (x + 7, y - 4), (x + 7, y + 5)]), m, "bevel", bevel=2, bias=.4); g.part(g.poly([(x - 3, y - 2), (x + 7, y - 2), (x + 7, y + 1.4), (x - 3, y + 1.4)]), DARK, "flat"); g.dots([(x - 1 + i, y - 1 + j) for i in (0, 1, 4, 5) for j in (0, 1)], hot)
    if titan:
        g.part(g.poly([(x - 1, y - 6), (x + 2, y - 6), (x + 3, y - 12), (x - 2, y - 12)]), TOMBGOLD, "bevel", bevel=1.2)
    if hit:
        g.part(g.limb([(40, 16), (48, 22), (56, 23)], [9, 8, 8], smooth=False), m, "round", bias=.2); fist(62, 23, 8.4)
        for a in (-50, -20, 20, 50):
            P = along(72, 23, 90 + a); g.part(g.poly([P(2, -1.8), P(12, 0), P(2, 1.8)]), fl, "bevel", bevel=1, bias=.7)
    else:
        g.part(g.limb([(38, 17 + t), (42, 27 + t)], [8.4, 7.4], smooth=False), m, "round", bias=.1); fist(42, 34 + t, 6)
    return g.image()


def living_armor(p, state=0):
    """A suit that kept its oath. States: 1 standing guard, 2 down on a knee, 3 getting up."""
    wide = p == 3 and not state
    g = fig(wide)
    if state:
        p = 0
    drop = {0: 0, 1: 0, 2: 8, 3: 4}[state]
    b = Man(g, p, 22, 1.1, drop)
    b.cape(PURPLE, 12, 43, -.4)
    if state in (2, 3):
        g.part(g.poly([(12, 38), (20, 34), (22, 41), (15, 45.6), (9, 45.6)]), CRYPT, "bevel", bevel=2, bias=-.3); g.part(g.poly([(23, 34), (32, 35), (33, 41), (31, 45.6), (36, 45.6), (26, 45.6), (27, 39)]), CRYPT, "bevel", bevel=2, bias=.1)
        b.hip = 37
    else:
        b.legs(CRYPT, CRYPT, 6.6)
    b.arm(-1, CRYPT, b.at(-1, -1 + (state > 0) * 5, 10), CRYPT, 5.8)
    b.torso(CRYPT, 8.4, 6.4, .2)
    c = b.cx + b.lean
    g.stroke([(c, b.sy - 2), (c, b.hip - 3)], "#262e3c", smooth=False); g.halo(c, b.sy + 5, 5, "#a078cc", 130 if not state else 60); g.dots([(c - 1, b.sy + 5), (c, b.sy + 4), (c, b.sy + 5), (c, b.sy + 6), (c + 1, b.sy + 5)], "#e0c8f8" if state != 2 else "#46286c")
    epaul(g, b, CRYPT)
    b.belt(PURPLE, TOMBGOLD, b.hip - 2, 7)
    x, y = b.hx, b.hy + (state == 2) * 2
    g.part(g.poly([(x - 7, y - 3), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 3), (x + 9, y + 2), (x + 5, y + 7), (x - 4, y + 7), (x - 7, y + 3)]), CRYPT, "round", bias=.5, gain=1.2)
    g.part(g.poly([(x, y - 2), (x + 8.4, y - 1), (x + 8.4, y + 1.6), (x, y + .8)]), DARK, "flat")
    if state != 2:
        lit(g, x + 2, y - 1, "#a078cc", 2, 2); lit(g, x + 6, y - 1, "#a078cc", 2, 2)
    g.part(g.limb([(x, y - 7), (x - 5, y - 13), (x - 12, y - 9), (x - 13, y - 3)], [3, 5, 4, 1.4]), PURPLE, "round", bias=.3)
    if state:
        hx, hy = b.cx + 13, 28 + (state == 2) * 4
        blade(g, hx, hy, 180, 17 - (state == 2) * 4, 6, STEEL, TOMBGOLD); b.arm(1, CRYPT, (hx, hy), CRYPT, 5.8)
    elif wide:
        swipe(g, 48, 24, 31, STEEL, -70, 40, 9, .3); blade(g, 46, 23, 84, 28, 6.4, STEEL, TOMBGOLD); b.arm(1, CRYPT, (46, 23), CRYPT, 6)
    else:
        h = b.at(1, 5, 10); blade(g, *h, 14, 26, 6.4, STEEL, TOMBGOLD); b.arm(1, CRYPT, h, CRYPT, 6)
    return g.image()


PURPLE = ramp("#10062c", "#321468", "#5828a8", "#8848dc", "#bc8cff", "#ecdcff")


def heap(p, mat, eye, stir):
    """Fallen bones, minding their own business."""
    g = fig(); floor(g, 23, 16); j = (0, 1, -1, 0)[p] * (stir > 0) + (p == 3) * 2
    for a, b, w in (((7, 43), (19, 41), 2.8), ((28, 44), (41, 42), 2.8), ((12, 39), (24, 43), 2.6), ((36, 45), (30, 38), 2.6)):
        g.part(g.limb([a, b], w, smooth=False), mat, "round", bias=-.2); g.part(g.ell(*a, 1.9), mat, "round"); g.part(g.ell(*b, 1.9), mat, "round")
    for i in range(3):
        g.part(g.limb([(16 + i * 5, 44), (15 + i * 5, 37 - j * .5), (21 + i * 5, 35 - j * .5)], [2.2, 2, 1.2]), mat, "round", bias=.1)
    skullhead(g, 31, 36 - j * stir, 6.2, mat, eye if stir else "#1a1e1a")
    return g.image()


def living_skeleton(p, state=0):
    """Bones that keep getting up: a femur for a club, and no manners."""
    if state:
        return heap(p, BONE, "#ff5c3c", state - 1)
    g = fig(p == 3); hit = p == 3; b = bones(g, p, BONE, 21, 1.0); b.hx += 2; b.hy += 2
    bony(g, b, -1, b.at(-1, -3, 10), BONE)
    skullhead(g, b.hx, b.hy, 6.8, BONE, "#ff5c3c", open=3 if hit else 1)
    g.crease([(b.hx - 4, b.hy - 5), (b.hx - 2, b.hy - 2), (b.hx - 4, b.hy)], -2, smooth=False)

    def club(x, y, a):
        P = along(x, y, a); g.part(g.limb([P(-5, 0), P(17, 0)], 3.4, smooth=False), BONE, "round", bias=.1); g.part(g.ell(*P(18, -2.4), 3.2), BONE, "round", bias=.3); g.part(g.ell(*P(18, 2.6), 3.2), BONE, "round", bias=.2)
    if hit:
        swipe(g, 42, 24, 27, BONE, -76, 30, 6, 0); club(45, 22, 84); bony(g, b, 1, (45, 22), BONE)
    else:
        h = b.at(1, 5, 9); club(h[0], h[1], 28); bony(g, b, 1, h, BONE)
    return g.image()


@large
def spectral_skeleton(p, state=0):
    """No legs: it never needed them back. Its hands go where they like."""
    m = MIST
    if state:
        g = big(); j = (0, 1, -1, 2)[p] * (state == 1)
        g.halo(24, 38, 14, "#5cf0b8", 80)
        for a, b in (((6, 43), (18, 41)), ((28, 44.6), (42, 43)), ((13, 38), (24, 43))):
            g.part(g.limb([a, b], 2.6, smooth=False), m, "round", bias=-.1); g.part(g.ell(*a, 1.8), m, "round"); g.part(g.ell(*b, 1.8), m, "round")
        for i in range(3):
            g.part(g.limb([(15 + i * 5, 44), (14 + i * 5, 36 - j), (20 + i * 5, 34 - j)], [2, 1.8, 1]), m, "round", bias=.1)
        skullhead(g, 31, 36 - j, 6.4, m, "#5cf0b8" if state == 1 else "#142440")
        return g.image()
    g = big(p == 3); hit = p == 3; t = (0, -1.4, 1, 0)[p]; s = (0, 1.4, -1.4, 0)[p]; ln = 2 * hit
    g.halo(23, 22 + t, 18, "#5cf0b8", 70)
    soulfire(g, 23 - s, 45, 16, 12, p, 3, -s)
    for i in range(5):       # the end of its spine
        g.part(g.ell(23 - s * i * .24, 27 + t + i * 3.2, 2.6 - i * .36, 1.8), m, "round", bias=.1)
    ribs(g, 23 + ln * .5, 22 + t, 15, 14, 4, m); g.part(g.limb([(14 + ln, 15.6 + t), (33 + ln, 15.6 + t)], 2.6, smooth=False), m, "round", bias=.3)
    skullhead(g, 24 + ln, 9 + t, 8, m, "#5cf0b8", open=3.4 if hit else 0)

    def hand(x, y, a, k=1.0):
        P = along(x, y, a); g.part(g.ell(x, y, 3.2 * k, 2.8 * k), m, "round", bias=.2)
        for i, q in enumerate((-46, -20, 4, 30)):
            Q = along(x, y, a + q); g.part(g.limb([Q(2, 0), Q(6 * k, (i - 1.5) * .6), Q(8.4 * k, 0)], [2, 1.8, .9]), m, "round", bias=.4)
    hand(7 - s, 24 + t * 2, 200 - s * 6)
    if hit:
        hand(56, 20, 90, 1.7); soulfire(g, 44, 26, 9, 12, 1, 3, 6)
        for y2 in (13, 20, 27):
            g.stroke([(74, y2), (84, y2 - (20 - y2) * .4)], "#c0ffe4", smooth=False)
    else:
        hand(41 + s, 22 - t * 2, 160 + s * 6)
    return g.image()


SEALC = {"blast": ("#ff7c2c", "burst"), "burst": ("#ff4c4c", "ring"), "boomerang": ("#fc9c34", "vee"), "silence": ("#64b4ff", "lips"), "spiral": ("#c070ff", "spiral"), "split": ("#64f064", "fork")}


def trap(kind, on=False):
    """A flagstone with a skull at each corner and a sign cut in it: dull until it's sprung."""
    g = fig(); c, sign = SEALC[kind]
    g.part(g.poly([(2, 2), (46, 2), (46, 46), (2, 46)]), CRYPT, "bevel", bevel=2.6, bias=-.8)
    g.part(g.poly([(7, 7), (41, 7), (41, 41), (7, 41)]), CRYPT, "bevel", bevel=2.2, bias=-.2 if on else -.6)
    for x, y in ((6, 6), (42, 6), (6, 42), (42, 42)):
        g.part(g.ell(x, y, 3.4, 3.2), OLDBONE, "round", bias=0); g.dots([(x - 1.4, y), (x + 1, y)], c if on else INK)
    if on:
        g.halo(24, 24, 17, c, 130)
    a = 255 if on else 150
    L = []
    if sign == "burst":
        for i in range(8):
            P = along(24, 24, i * 45); L.append([P(4, 0), P(13 - 3 * (i % 2), 0)])
        L.append([along(24, 24, q)(4, 0) for q in range(0, 361, 45)])
    if sign == "ring":
        L += [[along(24, 24, q)(r, 0) for q in range(0, 361, 30)] for r in (12, 6)] + [[along(24, 24, q)(6, 0), along(24, 24, q)(12, 0)] for q in (0, 90, 180, 270)]
    if sign == "vee":
        L += [[(12, 16), (24, 33), (36, 16)], [(14, 14), (24, 28), (34, 14)], [(12, 16), (14, 14)], [(36, 16), (34, 14)]]
    if sign == "lips":
        L += [[(11, 24), (17, 19), (24, 21), (31, 19), (37, 24), (31, 29), (24, 31), (17, 29), (11, 24)], [(11, 24), (37, 24)], [(24, 13), (24, 36)], [(18, 15), (18, 34)], [(30, 15), (30, 34)]]
    if sign == "spiral":
        L.append([(24 + math.cos(i * .6) * i * .86, 24 + math.sin(i * .6) * i * .86) for i in range(17)])
    if sign == "fork":
        L += [[(24, 37), (24, 25), (13, 13)], [(24, 25), (35, 13)], [(13, 18), (13, 13), (18, 13)], [(30, 13), (35, 13), (35, 18)]]
    for l in L:
        g.stroke([(x + 1, y) for x, y in l], c, a, smooth=False); g.stroke(l, "#ffffff" if on else c, a, smooth=False)
    return g.image()


for _n, _k in (("Skeleton", "plain"), ("Skeleton Swordsman", "sword"), ("Skeleton Veteran", "veteran"), ("Skeleton Mage", "mage"), ("Skeleton King", "king")):
    LOOKS.put("Lair " + _n, W(lair_skeleton, kind=_k), tall=1.5 if _k == "king" else None)
for _n, _k in (("Mummy", "plain"), ("Mummy King", "king"), ("Mummy Pharaoh", "pharaoh")):
    LOOKS.put("Lair " + _n, W(wrapped, kind=_k), tall=1.35 if _k == "plain" else 1.5)
LOOKS.put("Lair Reaper", W(reaper), tall=1.5)
LOOKS.put("Lair Vampire", W(lair_vampire)); LOOKS.put("Lair Vampire King", W(lair_vampire, king=True), tall=1.5)
for _k in ("grey", "blue", "white"):
    LOOKS.put("Lair %s Spectre" % _k.title(), W(spectre, kind=_k), restless=True)
for _k in ("archer", "warrior", "mage", "rogue", "paladin", "knight"):
    LOOKS.put("Lair Ghost " + _k.title(), W(ghostly, kind=_k), restless=True)
for _k in ("warrior", "mage", "rogue"):
    LOOKS.put("Ghost %s of Septavius" % _k.title(), W(ghostly, kind=_k), restless=True)
LOOKS.put("Lair Ghost Bat", W(ghost_bat), tall=1.8, restless=True); LOOKS.put("Lair Brown Bat", W(brown_bat), tall=1.8, restless=True)
LOOKS.put(["Lair %s Black Slime" % _k for _k in ("Big", "Medium", "Little")], W(black_slime), tall=1.2)
LOOKS.put(["Lair %s Brown Slime" % _k for _k in ("Big", "Little")], W(brown_slime), tall=1.2)
LOOKS.put("Lair Construct Giant", W(construct), old=16, tall=1.05); LOOKS.put("Lair Construct Titan", W(construct, titan=True), old=16, tall=1.1)
LOOKS.put("Living Armor", W(living_armor), {k: W(living_armor, state=k) for k in (1, 2, 3)}, old=16, tall=1.1)
LOOKS.put("Living Skeleton", W(living_skeleton), {k: W(living_skeleton, state=k) for k in (1, 2, 3)}, old=16, tall=1.05)
LOOKS.put("Spectral Skeleton", W(spectral_skeleton), {k: W(spectral_skeleton, state=k) for k in (1, 2)}, old=16, tall=1.15, restless=True)
for _k in ("blast", "burst"):
    LOOKS.put("Lair %s Trap" % _k.title(), S(trap, kind=_k), tall=1)
for _k in ("boomerang", "silence", "spiral", "split"):
    LOOKS.put("Lair %s Trap" % _k.title(), S(trap, kind=_k), {1: S(trap, kind=_k, on=True)}, tall=1)

# ---- the Abyss: Malphas's host

HIDE = ramp("#1c0406", "#54100c", "#942014", "#d44424", "#fc8450", "#ffd8a8")
SCORCH = ramp("#080404", "#20100e", "#402420", "#684038", "#a06c5c", "#e4b8a0")
BRIM = ramp("#2c1004", "#803408", "#d06c0c", "#fcac24", "#ffe478", "#ffffff")
PALEFLAME = ramp("#0c3040", "#207898", "#50c4dc", "#a8f0f8", "#f0ffff", "#ffffff")


def horns(g, x, y, k=1.0, mat=HORN, up=True, spread=6.0):
    for d in (-1, 1):
        g.part(g.limb([(x + d * spread * k * .7, y - 3 * k), (x + d * (spread + 4) * k, y - 5 * k), (x + d * (spread + 4.4) * k, y - (12 if up else 0) * k)], [3.8 * k, 3.2 * k, .8]), mat, "round", bias=.4 - .3 * (d < 0))


def fiendface(g, x, y, eye="#ffe478", hit=False, w=8.0, fangs=2):
    for d in (-1, 1):
        g.part(g.poly([(x + 1 + d * 1, y - .6), (x + 1 + d * 5, y - 3), (x + 1 + d * 5, y + .6), (x + 1 + d * 2, y + 1.2)]), DARK, "flat", bias=0, line=False, shadow=False); g.dots([(x + 1 + d * 3 - 1, y - 1), (x + 1 + d * 3, y - 1), (x + 1 + d * 3, y)], eye)
    if hit:
        mouth(g, x + 1.4, y + 4.4, w, 5, 4, inside=BRIM)
    else:
        g.stroke([(x - 2, y + 4), (x + 1, y + 3), (x + 5, y + 4)], INK, smooth=False)
        for q in ((-1, 4) if fangs > 1 else (4,)):
            g.dots([(x + q, y + 3), (x + q, y + 2)], "#ffffff")


def hoof(g, b, mat, k=1.0):
    """A goat's legs."""
    for d in (-1, 1):
        fx = b.cx + d * 5 * k + (b.s if d < 0 else -b.s * .8); hip = (b.cx + d * 3.4 * k, b.hip - 1)
        g.part(g.limb([hip, (fx + 2, 36), (fx - 1.4, 40), (fx, 44)], [7.4 * k, 5.6 * k, 3.8 * k, 3.4 * k]), mat, "round", bias=.1 - .4 * (d < 0)); g.part(g.poly([(fx - 2.4, 42), (fx + 2.4, 42), (fx + 3.6, 45.6), (fx - 2.6, 45.6)]), HORN, "bevel", bevel=1.2)


def imp(p):
    """All wings and bad ideas."""
    g = fig(p == 3); hit = p == 3; t = (0, -2, 1, -2)[p]; up = (9, 13, -1, 12)[p]
    for d in (-1, 1):
        batwing(g, 23 + d * 4, 25 + t, d, 18, up, CRIMSON, SCORCH, 3, 13, -.1 - .3 * (d < 0))
    g.part(g.limb([(21, 34 + t), (14, 41 + t), (7, 38 + t), (8, 33 + t)], [3, 2.6, 2.2, 1.6]), HIDE, "round", bias=-.2); g.part(g.poly([(5, 33 + t), (9, 27 + t), (12, 34 + t)]), HIDE, "bevel", bevel=1.2, bias=.3)
    b = Man(g, 0 if p < 3 else 3, 23, .8, 6); b.sy += t; b.hy += t
    for d in (-1, 1):
        g.part(g.limb([(23 + d * 3, 33 + t), (23 + d * 6, 38 + t), (23 + d * 4, 42 + t)], [5, 4, 2.6]), HIDE, "round", bias=.1 - .4 * (d < 0)); spike(g, 23 + d * 4, 41 + t, 160, 4, 2.4, HORN, .3)
    g.part(g.ell(b.cx + b.lean * .5, 29 + t, 6.6, 7.6), HIDE, "round"); g.part(g.ell(b.cx + 1 + b.lean * .5, 31 + t, 4, 5), BRIM, "round", bias=-.2, line=False)
    b.arm(-1, HIDE, b.at(-1, -4, 7), HIDE, 4.4)
    x, y = b.hx, b.hy
    for d in (-1, 1):
        g.part(g.poly([(x + d * 6, y - 2), (x + d * 13, y - 6), (x + d * 7, y + 3)]), HIDE, "bevel", bevel=1.2, bias=.1)
    b.head(HIDE, 7, 6.6); horns(g, x, y - 1, .8); fiendface(g, x, y, "#ffe478", hit)
    if hit:
        b.arm(1, HIDE, (42, 24), HIDE, 4.6)
        for q, y2, r in ((58, 15, 4), (69, 24, 5), (57, 32, 3.6)):
            g.part(g.poly([(q - r * 3, y2), (q - r, y2 - r * .8), (q, y2 + r * .8)], smooth=True), BRIM, "round", bias=0, line=False); g.part(g.ell(q, y2, r), FIRE, "round", bias=.5)
    else:
        h = b.at(1, 5, 4); b.arm(1, HIDE, h, HIDE, 4.6, elbow=b.at(1, 4, 8)); flame(g, h[0] + 1, h[1] - 1, 9, 7, p, FIRE, 2, .3)
    return g.image()


def demon(p, kind="plain"):
    """The rank and file, and those who earned a shield or a spell."""
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 22, 1.02)
    g.part(g.limb([(b.cx - 3, 33), (b.cx - 12, 39), (b.cx - 16, 33), (b.cx - 13, 29)], [4, 3, 2.4, 1]), HIDE, "round", bias=-.4)
    if kind == "mage":
        b.robe(EMBER, 7.6, 11.4, 45, .1, ragged=True); g.part(g.poly([(b.cx - 2 + b.lean, b.sy), (b.cx + 5 + b.lean, b.sy), (b.cx + 6, 43), (b.cx - 1, 43)]), BRIM, "bevel", bevel=1.4, bias=-.1)
        for q in (22, 28, 34, 40):
            g.dots([(b.cx + 1, q), (b.cx + 2, q + 1), (b.cx + 3, q)], "#803408")
    else:
        hoof(g, b, SCORCH)
    l = b.at(-1, -3, 11)
    b.arm(-1, HIDE if kind != "mage" else EMBER, l, HIDE, 5.6)
    if kind != "mage":
        b.torso(HIDE, 8.4, 5.6, .1); c = b.cx + b.lean * .8
        g.stroke([(c - 5, b.sy + 3), (c, b.sy + 5), (c + 5, b.sy + 3)], "#54100c", smooth=False); g.stroke([(c, b.sy + 5), (c, b.sy + 11)], "#54100c", smooth=False); g.halo(c, b.sy + 1, 4, "#fcac24", 130); g.dots([(c, b.sy), (c, b.sy + 1), (c - 1, b.sy + 1), (c + 1, b.sy + 1), (c, b.sy + 2)], "#ffe478")
        g.part(g.poly([(b.cx - 7, 30), (b.cx + 7, 30), (b.cx + 5, 38), (b.cx, 41), (b.cx - 5, 38)]), IRON if kind == "warrior" else SCORCH, "bevel", bevel=1.6, bias=.1)
    if kind == "warrior":
        g.part(g.poly([(c - 8, b.sy - 3), (c + 8, b.sy - 3), (c + 6, b.sy + 6), (c, b.sy + 9), (c - 6, b.sy + 6)]), IRON, "bevel", bevel=1.8, bias=.1); skullhead(g, c, b.sy + 1, 3, BONE, "#ffbc34", teeth=0); epaul(g, b, IRON)
        g.part(g.poly([(l[0] - 6, l[1] - 9), (l[0] + 6, l[1] - 9), (l[0] + 7, l[1] + 2), (l[0], l[1] + 11), (l[0] - 7, l[1] + 2)]), IRON, "bevel", bevel=2.4, bias=0); g.part(g.poly([(l[0] - 3, l[1] - 5), (l[0] + 3, l[1] - 5), (l[0], l[1] + 6)]), BRIM, "bevel", bevel=1.4, bias=.2)
    x, y = b.hx, b.hy
    b.head(HIDE, 6.4, 6.6); horns(g, x, y - 1, 1); fiendface(g, x, y, "#ffe478", hit)
    if kind == "mage":
        g.part(g.poly([(x - 8, y + 7), (x - 8, y - 2), (x - 3, y - 7), (x + 5, y - 7), (x + 8, y - 2), (x + 3, y - 4), (x - 3, y - 3), (x - 4, y + 8)]), EMBER, "bevel", bevel=2, bias=.3)
    if kind == "mage":
        if hit:
            b.arm(1, EMBER, (43, 20), HIDE, 6); g.halo(62, 20, 13, "#fc7c14", 130); star(g, 64, 20, 14, FIRE, 12, .2, 8, .56); g.part(g.ell(64, 20, 7), FIRE, "round", bias=.9); skullhead(g, 65, 20, 4.6, DARK, "#ffffff", teeth=0)
        else:
            h = b.at(1, 5, 5); b.arm(1, EMBER, h, HIDE, 6, elbow=b.at(1, 5, 10)); g.halo(h[0] + 1, h[1] - 6, 8, "#fc7c14", 130); flame(g, h[0] + 1, h[1] - 1, 13, 10, p, FIRE, 3, .2)
    elif hit:
        if kind == "warrior":
            swipe(g, 48, 24, 30, FIRE, -66, 36, 8, .1); blade(g, 46, 23, 84, 27, 6, IRON, BRIM); b.arm(1, HIDE, (46, 23), HIDE, 6)
        else:
            b.arm(1, HIDE, (45, 21), HIDE, 6)
            for a, y2 in ((74, 14), (90, 21), (106, 28)):
                spike(g, 46, 21, a, 7, 2.4, HORN, .4); g.part(g.poly([(56, y2 - 2), (76 + (y2 == 21) * 6, y2), (56, y2 + 1.4)]), FIRE, "bevel", bevel=1, bias=.5)
    else:
        h = b.at(1, 5, 9)
        if kind == "warrior":
            blade(g, *h, 14, 25, 6, IRON, BRIM)
        else:
            for a in (150, 172, 196):
                spike(g, h[0], h[1], a, 6, 2.2, HORN, .4)
        b.arm(1, HIDE, h, HIDE, 6)
    return g.image()


def brute(p, armed=False):
    """A wall of muscle with a very small head."""
    g = fig(p == 3); hit = p == 3; s = (0, 1.6, -1.6, 0)[p]; t = (0, 1, 0, 0)[p]; ln = 3 * hit
    floor(g, 23, 17)
    for d in (-1, 1):
        x = 23 + d * 7 + s * d; g.part(g.limb([(23 + d * 5, 32), (x, 42)], [10, 8], smooth=False), HIDE, "round", bias=-.2 - .3 * (d < 0)); g.part(g.poly([(x - 4.6, 41), (x + 4, 41), (x + 6.6, 45.6), (x - 4.8, 45.6)]), HIDE, "bevel", bevel=1.6)
        for q in (0, 3, 6):
            g.px(x + q, 45, "#1c0406")
    g.part(g.limb([(8 + ln, 18 + t), (4, 26 + t), (6, 34 + t)], [9.4, 8.6, 7.4]), HIDE, "round", bias=-.4); g.part(g.ell(6.4, 36 + t, 4.8), HIDE, "round", bias=-.2)
    g.part(g.poly([(7 + ln, 13 + t), (39 + ln, 13 + t), (41 + ln, 21 + t), (35 + ln * .4, 34), (11 + ln * .4, 34), (5 + ln, 21 + t)], smooth=True), HIDE, "round", bias=.1)
    g.part(g.ell(24 + ln * .6, 28 + t * .5, 9.6, 6.6), BRIM, "round", bias=-.4, line=False, shadow=False)
    g.stroke([(13 + ln, 21 + t), (23 + ln, 24 + t), (33 + ln, 21 + t)], "#54100c", smooth=False)
    for q in ((14, 16), (12, 19), (34, 17), (32, 28), (15, 29)):
        g.dots([(q[0] + ln, q[1] + t), (q[0] + 1 + ln, q[1] + t)], "#54100c")
    g.part(g.poly([(12, 32), (35, 32), (33, 38), (24, 41), (14, 38)]), SCORCH, "bevel", bevel=1.8, bias=-.1); g.part(g.ell(24, 34, 3, 2.6), BONE, "round", bias=.3)
    if armed:
        for d in (-1, 1):
            x = 23 + d * 14 + ln; g.part(g.ell(x, 15 + t, 6.4, 5), IRON, "round", bias=.2 - .3 * (d < 0))
            for a in (-24, 6, 36):
                spike(g, x, 13 + t, a * d, 7, 3, IRON, .4)
        g.part(g.limb([(11 + ln, 15 + t), (33, 31)], 3, smooth=False), IRON, "round")
    x, y = 25 + ln, 10 + t
    g.part(g.poly([(x - 6, y - 3), (x - 3, y - 6), (x + 4, y - 6), (x + 7, y - 2), (x + 7, y + 4), (x + 3, y + 7), (x - 4, y + 6)], smooth=True), HIDE, "round", bias=.5); horns(g, x, y, .8, up=False, spread=6); fiendface(g, x, y, "#ffe478", hit)
    for q in (-2, 4):
        spike(g, x + q, y + 5, 0, 4, 2, BONE, .5)

    def maul(x, y, a):
        P = along(x, y, a); staff(g, x, y, a, 18, 9, 3); g.part(g.poly([P(14, -8), P(25, -8), P(25, 8), P(14, 8)]), IRON, "bevel", bevel=2.4, bias=.1)
        for q in (-5, 0, 5):
            g.part(g.poly([P(25, q - 2), P(30, q), P(25, q + 2)]), IRON, "bevel", bevel=1, bias=.4)
        g.stroke([P(16, -7), P(16, 7)], "#fcac24", smooth=False)
    if hit:
        if armed:
            swipe(g, 50, 24, 33, FIRE, -60, 30, 8, .1); maul(48, 25, 78); g.part(g.limb([(40, 18), (46, 24)], [10, 8.4], smooth=False), HIDE, "round", bias=.2); g.part(g.ell(48, 25, 4.6), HIDE, "round", bias=.4)
        else:
            g.part(g.limb([(40, 18), (50, 22), (58, 23)], [10, 9, 8.6]), HIDE, "round", bias=.2); g.part(g.ell(64, 23, 7.4, 7), HIDE, "round", bias=.4)
            for q in (18.6, 22, 25.6):
                g.stroke([(66, q), (70, q)], "#54100c", smooth=False)
            star(g, 80, 23, 11, FIRE, 0, .6, 8, .46); star(g, 80, 23, 5, WHITE, 20, 1)
    else:
        if armed:
            maul(42, 34 + t, 10)
        g.part(g.limb([(38, 18 + t), (43, 26 + t), (41, 33 + t)], [9.6, 8.8, 7.6]), HIDE, "round", bias=.2); g.part(g.ell(41, 35.4 + t, 5), HIDE, "round", bias=.4)
    return g.image()


def winged(p, white=False):
    """The Abyss's captains: the white one fell furthest."""
    m, w1, e = (WHITE, PALEFLAME, "#0c7490") if white else (HIDE, CRIMSON, "#ffe478")
    g = fig(p == 3); hit = p == 3; up = (11, 15, 3, 14)[p]
    b = Man(g, p, 23, 1.02, 2)
    for d in (-1, 1):
        batwing(g, b.cx + d * 5 + b.lean, b.sy + 2, d, 18, up, w1, m, 4, 20, -.2 - .3 * (d < 0))
    g.part(g.limb([(b.cx - 2, 33), (b.cx - 11, 41), (b.cx - 17, 37)], [4, 3, 1]), m, "round", bias=-.4)
    hoof(g, b, m)
    b.arm(-1, m, b.at(-1, -3, 11), m, 5.2)
    b.torso(m, 8, 5, .1); c = b.cx + b.lean * .8
    for q in (4, 7, 10):
        g.stroke([(c - 4, b.sy + q - 1), (c, b.sy + q), (c + 4, b.sy + q - 1)], "#7888a4" if white else "#54100c", smooth=False)
    g.part(g.poly([(b.cx - 6, 30), (b.cx + 6, 30), (b.cx + 4, 37), (b.cx, 40), (b.cx - 4, 37)]), CYAN if white else IRON, "bevel", bevel=1.4)
    x, y = b.hx, b.hy
    b.head(m, 6.2, 6.6); horns(g, x, y - 1, 1.06, CYAN if white else HORN); fiendface(g, x, y, "#64ecf0" if white else e, hit)
    if white:       # a broken halo
        g.part(g.ring(x, y - 11, 6.4, 1.8, ry=2.4, a0=20, a1=300), YELLOW, "round", bias=.6)
    f = PALEFLAME if white else FIRE
    if hit:
        b.arm(1, m, (43, 21), m, 5.4)
        for i, y2 in enumerate((12, 21, 30)):
            q = 58 + (i == 1) * 10; g.part(g.poly([(q - 13, y2 + 1), (q - 2, y2 - 4), (q + 9, y2), (q - 2, y2 + 4)]), f, "bevel", bevel=2, bias=.4)
    else:
        h = b.at(1, 5, 7); b.arm(1, m, h, m, 5.4, elbow=b.at(1, 5, 10)); flame(g, h[0] + 1, h[1], 10, 8, p, f, 2, .3)
    return g.image()


def magus(p, lady=False):
    """The Abyss's scholars: he keeps the furnace, she reads the names."""
    cloth = EMBER if not lady else BRIM; trim = BRIM if not lady else CRIMSON
    g = fig(p == 3); hit = p == 3; b = Man(g, p, 22, .96 if lady else 1.02)
    if lady:
        b.robe(cloth, 6.4, 12, 45, 0); b.torso(CRIMSON, 7, 4.6, .1)
        g.part(g.poly([(b.cx - 1, 29), (b.cx + 5, 29), (b.cx + 8 + b.s * .5, 44), (b.cx + 1, 44)]), CRIMSON, "bevel", bevel=1.4)
    else:
        b.robe(cloth, 8, 12, 45, 0); g.part(g.poly([(b.cx - 3 + b.lean, b.sy - 2), (b.cx + 5 + b.lean, b.sy - 2), (b.cx + 6, 44), (b.cx - 2, 44)]), trim, "bevel", bevel=1.4, bias=-.1)
        for q in (23, 30, 37):
            star(g, b.cx + 1.6, q, 2.6, CRIMSON, 45, .4)
    b.belt(IRON, BRIM, 30, 6.6 if not lady else 5.4)
    b.arm(-1, cloth if not lady else HIDE, b.at(-1, -3, 10), HIDE, 5.8 if not lady else 4.4)
    x, y = b.hx, b.hy
    if lady:
        g.part(g.poly([(x - 7, y - 4), (x - 11, y + 6), (x - 9, y + 16), (x - 3, y + 11), (x - 2, y)], smooth=True), DARK, "round", bias=.6)
    b.head(HIDE, 6, 6.4); fiendface(g, x, y, "#ffe478", hit and not lady, fangs=1)
    horns(g, x, y - 2, 1.1 if not lady else .9, HORN, up=lady)
    if lady:
        g.part(g.poly([(x - 7, y + 2), (x - 7, y - 5), (x - 1, y - 9), (x + 6, y - 6), (x + 7, y - 2), (x + 1, y - 4), (x - 3, y - 2)]), DARK, "bevel", bevel=1.6, bias=.7); g.part(g.poly([(x - 6, y - 4), (x + 1, y - 7), (x + 7, y - 4), (x + 7, y - 2.6), (x + 1, y - 5), (x - 6, y - 2.4)]), GOLD, "bevel", bevel=1, bias=.3)
    else:
        g.part(g.poly([(x - 7, y - 3), (x - 6, y - 9), (x + 6, y - 9), (x + 8, y - 3), (x + 1, y - 5)]), IRON, "bevel", bevel=1.6, bias=.2); g.part(g.ell(x + 1, y - 7, 1.8), FIRE, "round", bias=.8); beard(g, x + 1, y + 5)

    def tool(x, y, a):
        if lady:
            e = staff(g, x, y, a, 18, 14, 2.4, GOLD); P = along(*e, a); g.part(g.ring(*P(5, 0), 6, 2.4), GOLD, "round", bias=.3); g.halo(*P(5, 0), 8, "#fcac24", 130); g.part(g.ell(*P(5, 0), 3), FIRE, "round", bias=.8)
        else:
            e = staff(g, x, y, a, 17, 14, 2.6, IRON); P = along(*e, a); g.part(g.poly([P(0, -5), P(3, -6), P(8, -5), P(8, 5), P(3, 6), P(0, 5)]), IRON, "bevel", bevel=1.4); flame(g, P(8, 0)[0], P(6, 0)[1], 12, 9, p, FIRE, 3, .2)
    if hit:
        tool(46, 26, 66); b.arm(1, cloth if not lady else HIDE, (46, 26), HIDE, 5.8 if not lady else 4.6)
        if lady:
            for i in range(5):
                Q = along(72, 20, -60 + i * 30); g.part(g.poly([Q(8, -2), Q(17, 0), Q(8, 2)]), BRIM, "bevel", bevel=1.2, bias=.5)
        else:
            for q, y2, r in ((74, 24, 5), (84, 16, 4), (84, 31, 3.4)):
                g.part(g.ell(q, y2, r), FIRE, "round", bias=.4)
    else:
        h = b.at(1, 5, 9); tool(h[0], h[1], 8); b.arm(1, cloth if not lady else HIDE, h, HIDE, 5.8 if not lady else 4.6)
    return g.image()


def beard(g, x, y):
    g.part(g.poly([(x - 5, y - 2), (x, y), (x + 5, y - 2), (x + 4, y + 4), (x + 1, y + 9), (x - 3, y + 4)]), DARK, "bevel", bevel=1.6, bias=.8)


def hound(p):
    """Two heads, neither of them fed."""
    g = fig(p == 3); hit = p == 3

    def tail(g, x, y, s):
        g.part(g.limb([(x + 2, y + 2), (x - 5, y - 2), (x - 6, y - 9)], [5, 4, 2.4]), SCORCH, "round", bias=-.2); flame(g, x - 6, y - 7 + s * .3, 9, 6, p, FIRE, 2, .1, -2)
    x, y = beast(g, p, SCORCH, EMBER, 1, 1, 24, 26, 6.4, tail=tail, claws=HORN)
    for q in (11, 16, 21, 26):
        flame(g, q, 27, 9 + (q % 3), 6, p + q, FIRE, 1, -.1, -2)
    for (hx, hy, b_) in ((x - 5, y - 7, -.4), (x + 3, y + 1, .3)):
        g.part(g.limb([(x - 6, y + 7), (hx - 3, hy + 2)], [10, 8]), SCORCH, "round", bias=b_ - .1)
        for d in (-3, 1):
            g.part(g.poly([(hx + d - 2, hy - 3), (hx + d - 1, hy - 10), (hx + d + 2.4, hy - 4)]), SCORCH, "bevel", bevel=1.2, bias=b_)
        j = 4 if hit else 1
        g.part(g.poly([(hx, hy + 2), (hx + 9, hy + 2), (hx + 7, hy + 3.4 + j), (hx, hy + 3.4 + j)]), FIRE, "flat", bias=.4); g.part(g.poly([(hx - 3, hy + 2), (hx + 1, hy + 3 + j), (hx + 8, hy + 2.6 + j), (hx + 7, hy + 5 + j), (hx - 2, hy + 5.4 + j * .6)]), SCORCH, "bevel", bevel=1.2, bias=b_ - .2)
        g.part(g.poly([(hx - 5, hy), (hx - 2, hy - 5), (hx + 3, hy - 5), (hx + 6, hy - 2), (hx + 11, hy - 1), (hx + 11, hy + 2), (hx + 3, hy + 3), (hx - 4, hy + 3)]), SCORCH, "round", bias=b_ + .2); lit(g, hx + 2, hy - 3, "#ffbc34", 2, 2); g.px(hx + 10, hy - 1, INK)
        for q in (5, 8):
            g.part(g.poly([(hx + q - 1, hy + 2.4), (hx + q + 1, hy + 2.4), (hx + q, hy + 5)]), BONE, "flat", bias=1.4, line=False, shadow=False)
    if hit:
        for q, y2, h in ((56, 17, 6), (66, 20, 8), (78, 21, 6)):
            g.part(g.poly([(q - 8, y2 + 2), (q, y2 - h * .6), (q + 9, y2 + 1), (q, y2 + h * .7)], smooth=True), FIRE, "round", bias=.4)
    return g.image()


def flamer(p):
    """Molten rock that learned to stand, for Malphas's sake."""
    g, s = fig(p == 3), (0, 1.6, -1.6, 0)[p]; hit = p == 3; t = (0, -1, 0, -2)[p]
    floor(g, 23, 15); flame(g, 22, 20 + t, 20, 18, p, FIRE, 4, -.2, -2)
    for d in (-1, 1):
        x = 23 + d * 6 + s * d; g.part(g.poly([(x - 4, 36), (x + 4, 36), (x + 6, 45.6), (x - 5, 45.6)]), SCORCH, "bevel", bevel=2, bias=-.3 * (d < 0))
    g.part(g.limb([(11, 24 + t), (6, 30 + t), (8, 36 + t)], [7, 6.4, 6]), SCORCH, "round", bias=-.3); g.part(g.ell(8, 38 + t, 4), FIRE, "round", bias=0)
    g.part(g.poly([(9, 22 + t), (15, 15 + t), (31, 15 + t), (37, 22 + t), (34, 38 + t * .5), (24, 41), (12, 38 + t * .5)]), SCORCH, "bevel", bevel=4, bias=0)
    for pts in ([(13, 21), (18, 26), (16, 33), (21, 38)], [(33, 22), (28, 30), (31, 36)], [(18, 26), (24, 31), (28, 30)]):
        g.stroke([(x, y + t) for x, y in pts], "#fcac24", smooth=False); g.stroke([(x + 1, y + t) for x, y in pts], "#d03c08", smooth=False)
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 2, 21 + t), (24 + d * 8, 18.6 + t), (24 + d * 7, 24 + t), (24 + d * 3, 24 + t)]), FIRE, "flat", bias=1)
    mouth(g, 24, 29 + t, 12, 4 + 3 * hit, 4, inside=FIRE)
    if hit:
        g.part(g.limb([(36, 24), (44, 22)], [7, 6.4]), SCORCH, "round", bias=.3); flame(g, 46, 27, 12, 9, 1, FIRE, 2, .2)
        for q, y2, r in ((56, 22, 4), (66, 20, 5.4), (79, 21, 7)):
            g.part(g.ell(q, y2, r * 1.3, r), FIRE, "round", bias=.1 + (q > 60) * .3)
    else:
        g.part(g.limb([(36, 24 + t), (41, 29 + t), (40, 34 + t)], [7, 6.4, 6]), SCORCH, "round", bias=.2); g.part(g.ell(40, 36 + t, 4.2), FIRE, "round", bias=.3)
    return g.image()


def missile(p):
    """A skull with a fuse, looking for you."""
    g, t = fig(), (0, -1, 1, 0)[p]
    g.halo(24, 25 + t, 20, "#fc7c14", 90); flame(g, 20, 34 + t, 30, 25, p, FIRE, 5, -.1, -6)
    skullhead(g, 25, 25 + t, 11, SCORCH, "#ffe478", open=2 + 3 * (p == 3)); horns(g, 24, 19 + t, 1.4)
    for pts in ([(16, 20), (20, 24), (18, 29)], [(29, 15), (27, 19)]):
        g.stroke([(x, y + t) for x, y in pts], "#fcac24", smooth=False)
    return g.image()


def idol(p):
    """Gold over something that was alive when they poured it."""
    g, t = fig(), (0, 0, 0, -1)[p]; hit = p == 3
    floor(g, 24, 16); g.part(g.poly([(8, 45.6), (10, 39), (38, 39), (40, 45.6)]), SCORCH, "bevel", bevel=2, bias=0)
    for q in (14, 24, 34):
        g.dots([(q, 42), (q, 43)], "#fcac24")
    for d in (-1, 1):
        g.part(g.poly([(24 + d * 7, 18), (24 + d * 20, 9), (24 + d * 19, 18), (24 + d * 21, 26), (24 + d * 15, 27), (24 + d * 9, 32)]), GOLD, "bevel", bevel=2.2, bias=-.5 - .2 * (d < 0)); g.part(g.limb([(24 + d * 8, 37), (24 + d * 15, 36), (24 + d * 12, 41)], [8, 7, 5]), GOLD, "round", bias=-.1)
    g.part(g.poly([(14, 19), (34, 19), (33, 34), (30, 40), (18, 40), (15, 34)]), GOLD, "round", bias=0); g.part(g.ell(24, 31, 6, 6.6), DARK, "flat"); flame(g, 24, 37, 11 + 4 * hit, 9, p, FIRE, 3, .2)
    for q in (-3, 0, 3):
        g.stroke([(24 + q, 26), (24 + q, 36)], "#744610", smooth=False)
    for d in (-1, 1):
        g.part(g.limb([(24 + d * 11, 21), (24 + d * 14, 28), (24 + d * 9, 35)], [6, 5, 4.4]), GOLD, "round", bias=.2 - .4 * (d < 0))
    x, y = 24, 12 + t
    g.part(g.poly([(x - 8, y - 4), (x - 4, y - 8), (x + 4, y - 8), (x + 8, y - 4), (x + 7, y + 6), (x, y + 10), (x - 7, y + 6)]), GOLD, "round", bias=.4); horns(g, x, y - 1, 1.2, GOLD)
    for d in (-1, 1):
        g.part(g.poly([(x + d * 1.4, y), (x + d * 6, y - 3), (x + d * 6, y + 1), (x + d * 2, y + 2)]), DARK, "flat"); g.dots([(x + d * 4 - (d < 0), y - 1), (x + d * 4 - (d < 0) + 1, y - 1)], "#ff3c3c" if not hit else "#ffffff")
    g.part(g.poly([(x - 4, y + 4), (x + 4, y + 4), (x + 3, y + 7), (x - 3, y + 7)]), DARK, "flat"); g.dots([(x - 2, y + 5), (x, y + 5), (x + 2, y + 5)], "#ffe898")
    return g.image()


LOOKS.put("Imp of the Abyss", W(imp), tall=1.3, restless=True)
for _n, _k in (("Demon", "plain"), ("Demon Warrior", "warrior"), ("Demon Mage", "mage")):
    LOOKS.put(_n + " of the Abyss", W(demon, kind=_k), tall=1.45)
LOOKS.put("Brute of the Abyss", W(brute), tall=1.55); LOOKS.put("Brute Warrior of the Abyss", W(brute, armed=True), tall=1.6)
LOOKS.put("Native White Demon", W(winged, white=True), old=16); LOOKS.put("Red Demon of the Abyss", W(winged), old=16)
LOOKS.put("Magus of the Abyss", W(magus), old=16); LOOKS.put("Sorceress of the Abyss", W(magus, lady=True), old=16)
LOOKS.put("Malphas Hound", W(hound), tall=1.45)
LOOKS.put(["Malphas Flamer", "Malphas Protector"], W(flamer), old=16, tall=1.0, restless=True)
LOOKS.put("Malphas Missile", W(missile), tall=1.1, restless=True)
LOOKS.put("Abyss Idol", W(idol), old=16, tall=1.15)
