"""Draws the Ringborn, the Arena's own bosses (Season 3, "The Shifting Ring"), and writes their XML.

    python tools/build_arena_bosses.py [--preview <png>]

Their fights are in BehaviorDb.Ringborn.cs, which shoots by the projectile indices here (MOBS), and
the rounds they come in are in ArenaRounds.cs.

Outputs (generated, don't edit):
- RingbornObjects.xml, in source/Shared/resources/xml/custom and the client's custom/xmls;
- the sheets RingbornChars8x8.png and RingbornChars16x16.png in the client's custom/images (seven
  frames a monster), registered for the Rust client by tools/gen_rs_manifest.py.
Type codes are in MOBS and never change. Drawn with build_realm2.py's helpers. Needs Pillow.
"""
import os
import sys
import xml.etree.ElementTree as ET

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_realm2 as r2  # noqa: E402
from build_realm2 import Sheet, char_strip, picture, shot, sub, write_xml  # noqa: E402

ROOT = r2.ROOT
OUT_XML = [os.path.join(r2.XML_DIR, "custom", "RingbornObjects.xml"),
           os.path.join(r2.CLIENT, "custom", "xmls", "RingbornObjects.xml")]
CHARS8 = ("ringbornChars8x8", "RingbornChars8x8.png")
CHARS16 = ("ringbornChars16x16", "RingbornChars16x16.png")
COLS = 4

# ------------------------------------------------------------------------------------------------
# the art: name -> (stand, attack or None, colours); '.' is clear. The client outlines characters.

GALE = {"1": "#14505a", "2": "#2a96a0", "3": "#7ce0dc", "4": "#e4fffb", "s": "#f2c9a0", "S": "#c48a64",
        "e": "#12242c", "y": "#ffd65a"}
MAGMA = {"1": "#24181a", "2": "#4a3230", "3": "#7a5448", "o": "#e85a14", "O": "#ffa62e", "y": "#fff08a",
         "w": "#f4ead8", "e": "#fff08a"}
STONE = {"1": "#2c3240", "2": "#545e72", "3": "#8a96aa", "4": "#c6d0dc", "b": "#6a4424", "B": "#a87440",
         "g": "#c88a24", "G": "#ffd25a", "c": "#48d8ff", "C": "#d8fbff"}
SUN = {"1": "#8a3a08", "2": "#e07a14", "3": "#ffc23a", "4": "#fff2b0", "s": "#f6cfa2", "S": "#c88c5c",
       "e": "#4a1c04", "w": "#ffffff"}
MOON = {"1": "#1c1440", "2": "#443090", "3": "#8468dc", "4": "#d4c8ff", "s": "#c8c4e8", "S": "#8e88bc",
        "e": "#ffffff", "w": "#ffffff"}
CROWN = {"1": "#1a1226", "2": "#3c2a5c", "3": "#6c50a0", "g": "#b87818", "G": "#ffcc44", "y": "#fff6c0",
         "c": "#30c8e8", "C": "#d0fbff", "r": "#e8443c", "e": "#d0fbff"}

ART16 = {
    # the Gale Dancer: a dancer in sea-green silk, feathered sleeves swept wide
    "Zephyrine, the Gale Dancer": ([
        ".......4........",
        "......y4y.......",
        ".....322223.....",
        "....32ssss23....",
        "....3sesess3....",
        "....32ssss2..3..",
        "4....3SssS..34..",
        "43..2y2332y234..",
        ".4332222222334..",
        "..43322332234...",
        "...4.12yy21.....",
        "....1223321.....",
        "...122333221....",
        "..12233433221...",
        "..1.23344332.1..",
        ".....s3..3s.....",
    ], [
        ".......4........",
        "4.....y4y.....4.",
        "43...322223..34.",
        ".43.32ssss23.34.",
        ".4333sesess3334.",
        "..4332ssss2334..",
        "...4.3SssS.34...",
        "....2y2332y2....",
        ".....222222.....",
        ".....223322.....",
        ".....12yy21.....",
        "...11223322.....",
        "..122333332211..",
        ".1223344433221..",
        "..1.2.3443.2.1..",
        ".....s3..s......",
    ], GALE),
    # the Moat Dweller: a squat beast of cooled lava, its back cracked and glowing, all jaw
    "Magmaw, the Moat Dweller": ([
        "................",
        "....2.o..2......",
        "...232O2232.2...",
        "..23o33o33232...",
        ".2333Oo33o3332..",
        ".23o333O333332..",
        "233Oo33333ye332.",
        "2333o3332231322.",
        "23333o332222222.",
        "1233332wowowoww1",
        "12233322oOOyOo2.",
        ".1223332wowoww1.",
        ".11223332222221.",
        "..1221..12211...",
        "..232...232.....",
        "..ww.w..ww.w....",
    ], [
        "....2.o..2......",
        "...232O2232.2...",
        "..23o33o33232...",
        ".2333Oo33o3332..",
        ".23o333O33ye332.",
        "233Oo333332.1322",
        "2333o3332222222.",
        "23333o32w.w.w.w.",
        "1233332oOOyyOOo.",
        "12233322oOyyyOOy",
        ".122333oOOyyOOo.",
        ".11223332w.w.w1.",
        "..1122333222221.",
        "..1221..12211...",
        "..232...232.....",
        "..ww.w..ww.w....",
    ], MAGMA),
    # the Ringwright: the mason who lays the ring, a golem of its own stone with his great hammer
    "The Ringwright": ([
        "....1111....333.",
        "...123321..34443",
        "...1cc3c1..32223",
        "...123321..32223",
        "..11233211..3b3.",
        ".1233223321..B..",
        "123g2GG2g321.B..",
        "1232233223321b..",
        "123122221.1323..",
        "1221GggG1..1b3..",
        ".23122221...B...",
        "132123321...b...",
        ".1.122221.......",
        "...1221221......",
        "...123.321......",
        "..1233.3321.....",
    ], [
        "....1111........",
        "...123321.......",
        "...1cc3c1.......",
        "...123321.......",
        "..11233211......",
        ".1233223321.....",
        "123g2GG2g3321...",
        "1232233223332bB.",
        "123122221.11.bB.",
        "1221GggG1...3bB3",
        ".23122221..34443",
        "132123321..32223",
        ".1.122221..32223",
        "...1221221.c333c",
        "...123.321c.c.c.",
        "..1233.3321.c.c.",
    ], STONE),
    # a standing stone of the Ringwright's, its rune lit
    "Ring Obelisk": ([
        ".......33.......",
        "......3443......",
        "......3432......",
        ".....334322.....",
        ".....34cc32.....",
        ".....3c43c2.....",
        ".....34cc32.....",
        ".....343C32.....",
        ".....34cc32.....",
        ".....3c43c2.....",
        ".....34cc32.....",
        ".....344322.....",
        "....22333221....",
        "....G3g22g2G....",
        "...2233322221...",
        "...1222222111...",
    ], None, STONE),
    # the Eclipse Twins. Solenne, the sun: a crown of rays, a robe of gold
    "Solenne, the Last Dawn": ([
        ".......3........",
        "...3...3...3....",
        "....3.232.3.....",
        "..3..24442..3...",
        "....2ssssS2.....",
        ".33.2sessS2.33..",
        "....2sssSS2.....",
        ".....2sSS2......",
        "...2233433221...",
        "..22334443321...",
        ".s.2334w43211s..",
        ".S.1233433211S..",
        "...1233433211...",
        "...12233432211..",
        "..122333332211..",
        "..1.12.22.21.1..",
    ], [
        "...4...4...4....",
        "....3..3..3.....",
        "..4..32423..4...",
        "...3.24442.3....",
        "....2ssssS2.....",
        "433.2sessS2.334.",
        "....2sssSS2.....",
        ".s...2sSS2...s..",
        ".S32233433223S..",
        "..22334443321...",
        "...2334w43211...",
        "...1233433211...",
        "...1233433211...",
        "...12233432211..",
        "..122333332211..",
        "..1.12.22.21.1..",
    ], SUN),
    # and Umbra, the moon: hooded, a crescent over her head
    "Umbra, the First Night": ([
        ".....44.........",
        "....44....4.....",
        "....44...44.....",
        ".....444444.....",
        "......4444......",
        "....1222221.....",
        "...122333221....",
        "...12.sss.21....",
        "...121eSe121....",
        "..1221SSS1221...",
        "..12233333221...",
        ".S.122343221.S..",
        ".s.122333221.s..",
        "...122333221....",
        "..12223332221...",
        "..11.22.22.11...",
    ], [
        ".....44.........",
        "....44....4.....",
        "....44...44.....",
        ".....444444.....",
        "......4444......",
        "....1222221.....",
        "...122333221....",
        ".s.12.sss.21.s..",
        ".S3121eSe1213S..",
        "..3221SSS1223...",
        "..12233333221...",
        "...122343221....",
        "...122333221....",
        "...122333221....",
        "..12223332221...",
        "..11.22.22.11...",
    ], MOON),
    # the Shifting Crown: an empty, crowned king of the ring, four stones of its stages turning in it
    "Axiom, the Shifting Crown": ([
        "..G...yG...G....",
        "..GG.GyyG.GG....",
        "..GyGGccGGyG....",
        "..GGGcCCcGGG....",
        "..ggrggggrgg....",
        "...11111111.....",
        "...1ee11ee1.....",
        "...11111111.....",
        "..G.122221.G....",
        ".GyG33cc33GyG...",
        ".gG233CC332Gg...",
        ".1223GccG3221...",
        ".12.23GG32.21...",
        ".1..233332..1...",
        "....1.22.1......",
        "...1...2..1.....",
    ], [
        "..y...yy...y....",
        "..yG.yyyy.Gy....",
        "..yyGGCCGGyy....",
        "..GGGCCCCGGG....",
        "..ggrggggrgg....",
        "...11111111.....",
        "...1CC11CC1.....",
        "G..11111111..G..",
        "yG..122221..Gy..",
        "gG2233CC3322Gg..",
        ".122cCCCCc221...",
        "..12.CCCC.21....",
        ".1..23CC32..1...",
        "....233332......",
        "....1.22.1......",
        "...1...2..1.....",
    ], CROWN),
}

ART8 = {
    # a cyclone Zephyrine lets loose
    "Stray Cyclone": ([
        ".344443.",
        "34222234",
        ".342243.",
        "..34423.",
        "...3443.",
        "...343..",
        "..34....",
        "...3....",
    ], None, GALE),
    # what lives in the moat with Magmaw
    "Moat Crawler": ([
        "........",
        "........",
        "..2o2...",
        ".23O322.",
        "2o33o3e2",
        "233o3321",
        ".2.22.2.",
        "w.w..w.w",
    ], None, MAGMA),
    # the Ringwright's hands
    "Ring Mason": ([
        "..111...",
        ".12321.4",
        ".1c2c143",
        ".12221b.",
        "1232321.",
        "12G2G1..",
        ".12221..",
        ".12.21..",
    ], None, STONE),
    # those who follow the twins
    "Dusk Acolyte": ([
        "...4....",
        "..222...",
        ".12221..",
        ".1ese1..",
        ".12321.4",
        "1233321.",
        ".12321..",
        "1122211.",
    ], None, MOON),
    # a piece of the Crown, turning round it
    "Crown Shard": ([
        "...G....",
        "..GyG...",
        "..GCG...",
        ".gcCcG..",
        ".gcCcG..",
        "..gcG...",
        "..gGg...",
        "...g....",
    ], None, CROWN),
}

# ------------------------------------------------------------------------------------------------
# name -> (type, health, defence, size, flags, sounds, shots). Flags: q a boss (a quest, with a
# boss's health bar), f flying. The shots' order is the projectile index the behaviours use. A
# boss's health here is what it has outside the Arena: in it the wave sets it (ArenaRounds).
MOBS = {
    "Zephyrine, the Gale Dancer": (0xC740, 40000, 20, 110, "qf", "medusa", [
        shot("Feather", 110, 95, 1300), shot("Cyan Magic", 100, 50, 3200),
        shot("Grey Boomerang", 130, 55, 2200, multi=True)]),
    "Magmaw, the Moat Dweller": (0xC741, 55000, 30, 150, "q", "lizard_god", [
        shot("LOD Red Big Fireball", 140, 65, 2000), shot("Fire Bolt", 110, 50, 2800),
        shot("Dragon Attack Red Firewave", 160, 70, 1700, multi=True)]),
    "The Ringwright": (0xC742, 90000, 35, 140, "q", "cube_god", [
        shot("Grey Star", 130, 42, 4200), shot("Silver Shield", 160, 80, 1500, multi=True),
        shot("Crystal Shard", 120, 60, 2400)]),
    "Ring Obelisk": (0xC743, 6000, 20, 110, "", "cube_god", [shot("Crystal Shard", 100, 45, 2600)]),
    "Solenne, the Last Dawn": (0xC744, 90000, 25, 115, "qf", "medusa", [
        shot("Sunspark", 130, 90, 1500), shot("Sun Bullet", 120, 45, 3600),
        shot("Sun Shockwave", 170, 60, 2200, multi=True)]),
    "Umbra, the First Night": (0xC745, 90000, 25, 115, "qf", "ghost_god", [
        shot("Moon Shot", 120, 45, 3600), shot("Purple Star", 130, 70, 2200, effect=("Quiet", 2)),
        shot("Violet Missile", 140, 85, 1700)]),
    "Axiom, the Shifting Crown": (0xC746, 320000, 40, 170, "qf", "cube_god", [
        shot("Crystal Shard", 150, 65, 2600), shot("Colossal Star", 170, 45, 3800),
        shot("Frost Bolt", 140, 50, 3200, effect=("Slowed", 1.5)), shot("Starbound Mote", 120, 60, 2800),
        shot("LOD Red Big Fireball", 160, 55, 3000)]),
    "Stray Cyclone": (0xC747, 2500, 5, 110, "f", "djinn", [shot("Feather", 80, 50, 1500)]),
    "Moat Crawler": (0xC748, 2200, 12, 90, "", "lizard_god", [shot("Fire Bolt", 90, 70, 1200)]),
    "Ring Mason": (0xC749, 3200, 25, 90, "", "cube_god", [
        shot("Silver Shield", 120, 75, 700, multi=True), shot("Grey Star", 90, 50, 1800)]),
    "Dusk Acolyte": (0xC74A, 3500, 12, 85, "", "ghost_god", [
        shot("Violet Missile", 110, 70, 1700), shot("Sunspark", 90, 55, 2000)]),
    "Crown Shard": (0xC74B, 5000, 15, 100, "f", "cube_god", [shot("Starbound Mote", 110, 60, 2000)]),
}


def build(preview=None):
    sheets = {8: Sheet(56, 8, COLS), 16: Sheet(112, 16, COLS)}
    files = {8: CHARS8, 16: CHARS16}
    if set(ART8) | set(ART16) != set(MOBS):
        raise SystemExit("drawn or listed alone: %s" % sorted((set(ART8) | set(ART16)) ^ set(MOBS)))
    objects = []
    for name, (code, hp, defence, size, flags, sound, shots) in MOBS.items():
        cell = 16 if name in ART16 else 8
        stand, attack, colours = (ART16 if cell == 16 else ART8)[name]
        pal = {k: r2.art.hexc(v) for k, v in colours.items()}
        strip = char_strip(picture(stand, pal, cell), picture(attack, pal, cell) if attack else None, cell)
        index = sheets[cell].add(strip)
        o = ET.Element("Object", {"type": "0x%04X" % code, "id": name})
        sub(o, "DisplayId", name)
        sub(o, "Class", "Character")
        sub(o, "Enemy")
        sub(o, "Group", "Ringborn")
        at = sub(o, "AnimatedTexture")
        sub(at, "File", files[cell][0])
        sub(at, "Index", index)
        sub(o, "HitSound", "monster/%s_hit" % sound)
        sub(o, "DeathSound", "monster/%s_death" % sound)
        sub(o, "Size", size)
        sub(o, "MaxHitPoints", hp)
        sub(o, "Defense", defence)
        if "q" in flags:
            sub(o, "Level", 20)
            sub(o, "Quest")
            sub(o, "HealthBarBoss")
        if "q" in flags or name == "Ring Obelisk":
            sub(o, "StasisImmune")
        if "f" in flags:
            sub(o, "Flying")
        for i, (obj, damage, speed, life, extra) in enumerate(shots):
            p = sub(o, "Projectile", id=str(i))
            sub(p, "ObjectId", obj)
            sub(p, "Damage", damage)
            sub(p, "Speed", speed)
            sub(p, "LifetimeMS", life)
            if extra.get("multi"):
                sub(p, "MultiHit")
            if "effect" in extra:
                cond, dur = extra["effect"]
                sub(p, "ConditionEffect", cond, duration=str(dur))
        objects.append(o)
    write_xml(OUT_XML, "Objects", objects, "The Ringborn, the Arena's own bosses: generated by tools/build_arena_bosses.py, don't edit")
    out = [sheets[cell].save(os.path.join(r2.IMAGES, files[cell][1])) for cell in (8, 16)]
    print("The Ringborn: %d monsters" % len(objects))
    if preview:
        scale = 6
        w = max(i.width for i in out)
        page = Image.new("RGBA", (w, sum(i.height for i in out) + 4), (74, 70, 84, 255))
        y = 0
        for i in out:
            page.alpha_composite(i, (0, y))
            y += i.height + 4
        page.resize((page.width * scale, page.height * scale), Image.NEAREST).save(preview)


if __name__ == "__main__":
    build(sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None)
