"""The fonts for the letters Myriad Pro lacks (Korean, Japanese, Chinese, Vietnamese, Thai), cut down
from Google's Noto Sans to the characters people type.

    python tools/build_fonts.py <folder with the originals>

Writes client/src/com/company/ui/fonts/noto/*.otf|ttf, which tools/gen_rs_manifest.py lists for
the Rust client (`fonts.others`; app/src/text.rs loads one when it's first needed). Korean,
Japanese and Chinese are Regular alone, as their size is in their thousands of letters: the client
thickens those for bold (`THICKEN` in text.rs). The originals, Regular of each and NotoSans' and
the names' letters' Bold, under the SIL Open Font License (kept beside the results as OFL.txt):
github.com/notofonts/noto-cjk, Sans/SubsetOTF/{KR,JP,SC,TC}/NotoSans*.otf, and
github.com/notofonts/notofonts.github.io, fonts/{NotoSans,NotoSansThai}/hinted/ttf/*.ttf, with its fonts/LICENSE as LICENSE-noto.

Needs fontTools (pip install fonttools). The client's tests check that every line of its
translations can be drawn (`cargo test -p bsk-client i18n`).
"""
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "client", "src", "com", "company", "ui", "fonts", "noto")


def encodable(codec, rows, cells):
    """The characters of a two-byte encoding whose lead byte is in `rows`."""
    out = set()
    for a in rows:
        for b in cells:
            try:
                c = bytes([a, b]).decode(codec)
            except UnicodeDecodeError:
                continue
            if len(c) == 1 and not 0xE000 <= ord(c) <= 0xF8FF:
                out.add(ord(c))
    return out


EVERY = range(0x40, 0xFF)
# Latin (so a line isn't half in another font), punctuation, arrows and shapes, full-width forms
COMMON = (set(range(0x20, 0x7F)) | set(range(0xA0, 0x100)) | set(range(0x2010, 0x2028)) | set(range(0x2030, 0x203C))
          | set(range(0x2190, 0x219A)) | {0x20AC, 0x20A9, 0x2122, 0x2212} | set(range(0x25A0, 0x2606))
          | set(range(0x3000, 0x3020)) | set(range(0xFF01, 0xFFEF)))
KANA = set(range(0x3040, 0x3100))
CHARS = {
    # every modern syllable, and the letters by themselves (ㅋㅋㅋ)
    "KR": COMMON | set(range(0xAC00, 0xD7A4)) | set(range(0x3130, 0x3190)),
    # JIS X 0208
    "JP": COMMON | KANA | encodable("shift_jis", [*range(0x81, 0xA0), *range(0xE0, 0xF0)], EVERY),
    # GB 2312
    "SC": COMMON | encodable("gb2312", range(0xA1, 0xF8), range(0xA1, 0xFF)),
    # Big5's first level, the 5,401 common ones (its second, 7,652 rare ones, doubles the file)
    "TC": COMMON | encodable("big5", range(0xA1, 0xC7), EVERY),
    # Latin with every accent, Vietnamese's among them
    "": set(range(0x20, 0x7F)) | set(range(0xA0, 0x250)) | set(range(0x300, 0x370)) | set(range(0x1E00, 0x1F00))
        | set(range(0x2010, 0x2040)) | {0x20AB, 0x20AC, 0x2122, 0x2212},
}


# The languages' own names, for the list in Options (client-rs/app/src/i18n.rs, `native`): a font
# of these letters alone, so that the list shows before the others are loaded.
NAMES = {"KR": "한국어", "SC": "简体中文", "TC": "繁體", "JP": "日本語", "": "ếệ", "Thai": "ไทย"}


def names(src, weight):
    from fontTools.fontBuilder import FontBuilder
    from fontTools.pens.cu2quPen import Cu2QuPen
    from fontTools.pens.ttGlyphPen import TTGlyphPen
    from fontTools.ttLib import TTFont
    glyphs, widths, cmap = {".notdef": TTGlyphPen(None).glyph()}, {".notdef": (500, 0)}, {}
    for script, letters in NAMES.items():
        font = TTFont(os.path.join(src, f"NotoSans{script}-{weight}.{'otf' if script in CHARS and script else 'ttf'}"))
        shapes = font.getGlyphSet()
        for ch in letters:
            shape = shapes[font.getBestCmap()[ord(ch)]]
            pen = TTGlyphPen(None)
            if script in CHARS and script:
                shape.draw(Cu2QuPen(pen, 1.0, reverse_direction=True))
            else:
                from fontTools.pens.recordingPen import DecomposingRecordingPen
                flat = DecomposingRecordingPen(shapes)
                shape.draw(flat)
                flat.replay(pen)
            name = f"uni{ord(ch):04X}"
            glyphs[name], widths[name], cmap[ord(ch)] = pen.glyph(), (shape.width, 0), name
    fb = FontBuilder(1000, isTTF=True)
    fb.setupGlyphOrder(list(glyphs))
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics({n: (w, fb.font["glyf"][n].xMin if hasattr(fb.font["glyf"][n], "xMin") else 0)
                               for n, (w, _) in widths.items()})
    fb.setupHorizontalHeader(ascent=1069, descent=-293)
    fb.setupNameTable({"familyName": "Noto Sans Names", "styleName": weight,
                       "licenseDescription": "SIL Open Font License, Version 1.1"})
    fb.setupOS2()
    fb.setupPost()
    out = os.path.join(OUT, f"NotoSansNames-{weight}.ttf")
    fb.save(out)
    return os.path.basename(out), len(cmap), os.path.getsize(out)


# Thai marks stack over and under letters. The font has them drawn raised (over a vowel sign) and
# moved left (beside a tall letter's stem), as glyphs its layout tables pick; the client places
# letters one by one, so they get characters of their own here, which it picks (`shaped` in
# app/src/text.rs, the same numbers).
THAI = 0xF700
THAI_TONES = [0x0E48, 0x0E49, 0x0E4A, 0x0E4B, 0x0E4C]
THAI_LEFT = [0x0E31, 0x0E34, 0x0E35, 0x0E36, 0x0E37, 0x0E47, 0x0E4D] + THAI_TONES
THAI_CUT = {0x0E0D: "less", 0x0E10: "less", 0x0E0E: "short", 0x0E0F: "short"}


def thai(src, weight):
    """Noto Sans Thai, with the marks' other places as characters."""
    from copy import deepcopy
    from fontTools import subset
    name = f"NotoSansThai-{weight}.ttf"
    options = subset.Options()
    options.layout_features = []
    options.hinting = False
    options.notdef_outline = True
    options.glyph_names = True
    options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]
    options.drop_tables += ["GSUB", "GPOS", "GDEF", "DSIG", "STAT"]
    font = subset.load_font(os.path.join(src, name), options)
    glyph = "uni{:04X}".format
    extra = {THAI + i: glyph(c) + ".small" for i, c in enumerate(THAI_TONES)}
    extra |= {THAI + 0x10 + i: glyph(c) + ".narrow" for i, c in enumerate(THAI_LEFT)}
    extra |= {THAI + 0x30 + i: f"{glyph(c)}.{kind}" for i, (c, kind) in enumerate(THAI_CUT.items())}
    cutter = subset.Subsetter(options)
    cutter.populate(unicodes=range(0x0E01, 0x0E5C), glyphs=extra.values())
    cutter.subset(font)
    # raised and moved left: beside the stem as far as the vowel sign under it is
    glyf, hmtx = font["glyf"], font["hmtx"]
    for at, under in ((0x20, 0x0E35), (0x28, 0x0E31)):
        left = hmtx[glyph(under) + ".narrow"][1] - hmtx[glyph(under)][1]
        for i, c in enumerate(THAI_TONES):
            to = f"{glyph(c)}.left{at:X}"
            g = deepcopy(glyf[glyph(c) + ".small"])
            if g.isComposite():
                for part in g.components:
                    part.x += left
            else:
                g.coordinates.translate((left, 0))
            glyf[to] = g
            g.recalcBounds(glyf)
            hmtx[to] = (0, g.xMin)
            extra[THAI + at + i] = to
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap.update(extra)
    font["post"].formatType = 3
    out = os.path.join(OUT, name)
    font.save(out)
    return name, len(font.getBestCmap()), os.path.getsize(out)


# the translations' own characters, whatever set they're in
LANG = {"KR": "ko", "JP": "ja", "SC": "zh", "TC": "zh-tw", "": "vi"}


def cut(job):
    from fontTools import subset
    src, script, name, weight = job
    options = subset.Options()
    options.layout_features = []  # the client places letters one by one
    options.hinting = False
    options.notdef_outline = True
    options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]
    options.drop_tables += ["GSUB", "GPOS", "GDEF", "BASE", "VORG", "vhea", "vmtx", "DSIG", "STAT"]
    font = subset.load_font(os.path.join(src, name), options)
    cutter = subset.Subsetter(options)
    code = LANG[script] + ".json"
    with open(os.path.join(ROOT, "client-rs", "app", "lang", code), encoding="utf-8") as f:
        said = {ord(c) for line in json.load(f).values() for c in line}
    with open(os.path.join(ROOT, "client", "src", "lang", code), encoding="utf-8") as f:
        said |= {ord(c) for part in json.load(f).values() for line in part.values() for c in line}
    cutter.populate(unicodes=CHARS[script] | said)
    cutter.subset(font)
    out = os.path.join(OUT, name)
    subset.save_font(font, out, options)
    return name, len(font.getBestCmap()), os.path.getsize(out)


def main():
    src = sys.argv[1]
    os.makedirs(OUT, exist_ok=True)
    jobs = [(src, s, f"NotoSans{s}-{w}.{'otf' if s else 'ttf'}", w)
            for s in CHARS for w in (("Regular",) if s else ("Regular", "Bold"))]
    for name, chars, size in (names(src, w) for w in ("Regular", "Bold")):
        print(f"{name:26} {chars:6} characters {size / 1e6:6.2f} MB")
    for name, chars, size in (thai(src, w) for w in ("Regular", "Bold")):
        print(f"{name:26} {chars:6} characters {size / 1e6:6.2f} MB")
    with open(os.path.join(OUT, "OFL.txt"), "w", encoding="utf-8", newline="\n") as out:
        # who made which, then the licence they share
        out.write("NotoSansKR, NotoSansJP, NotoSansSC, NotoSansTC: Copyright 2014-2021 Adobe (http://www.adobe.com/).\n"
                  "NotoSansNames: letters from all of these.\nNotoSans, NotoSansThai: ")
        with open(os.path.join(src, "LICENSE-noto"), encoding="utf-8") as f:
            out.write(f.read())
    with ProcessPoolExecutor(4) as pool:
        for name, chars, size in pool.map(cut, jobs):
            print(f"{name:26} {chars:6} characters {size / 1e6:6.2f} MB")


if __name__ == "__main__":
    main()
