"""Marks where lines may break in the Thai translations: Thai has no spaces between words, so a
zero-width space goes between them, by Windows' own dictionary (icu.dll, Windows 10 and later).

    python tools/thai_breaks.py            after changing client-rs/app/lang/th.json or client/src/lang/th.json
    python tools/thai_breaks.py --check    says what isn't marked, changes nothing

The client breaks lines there and never draws it (`BREAK` in client-rs/app/src/text.rs). Names get
none: they're searched for and compared, and break only at their spaces. Running it again changes nothing.
"""
import ctypes
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MENU = os.path.join(ROOT, "client-rs", "app", "lang", "th.json")
GAME = os.path.join(ROOT, "client", "src", "lang", "th.json")
BREAK = "\u200b"
# a run shorter than this (a button, a label) stays whole
SHORT = 14


class Words:
    def __init__(self):
        self.icu = ctypes.WinDLL("icu.dll")
        self.icu.ubrk_open.restype = ctypes.c_void_p
        self.icu.ubrk_open.argtypes = [ctypes.c_int, ctypes.c_char_p, ctypes.c_wchar_p, ctypes.c_int, ctypes.POINTER(ctypes.c_int)]
        self.icu.ubrk_next.argtypes = [ctypes.c_void_p]
        self.icu.ubrk_close.argtypes = [ctypes.c_void_p]

    def split(self, run):
        error = ctypes.c_int(0)
        text = ctypes.create_unicode_buffer(run)
        it = self.icu.ubrk_open(2, b"th", text, len(run), ctypes.byref(error))  # 2: where lines may break
        if error.value > 0:
            sys.exit(f"icu.dll: error {error.value}")
        cuts = [0]
        while (at := self.icu.ubrk_next(it)) != -1:
            cuts.append(at)
        self.icu.ubrk_close(it)
        return [run[a:b] for a, b in zip(cuts, cuts[1:])]


def marked(words, line):
    line = line.replace(BREAK, "")
    return re.sub("[\u0e01-\u0e5b]+", lambda m: m[0] if len(m[0]) < SHORT else BREAK.join(words.split(m[0])), line)


def main():
    words, check = Words(), "--check" in sys.argv
    changed = 0
    for path in (MENU, GAME):
        with open(path, "rb") as f:
            raw = f.read()
        table = json.loads(raw)
        lines = table["lines"] if "lines" in table else table
        for en, th in lines.items():
            new = marked(words, th)
            changed += new != th
            lines[en] = new
        if not check:
            text = json.dumps(table, ensure_ascii=False, indent=0) + ("\n" if raw.endswith(b"\n") else "")
            with open(path, "wb") as f:
                f.write((text.replace("\n", "\r\n") if b"\r\n" in raw else text).encode("utf-8"))
    print(changed, "lines to mark: run tools/thai_breaks.py" if check else "lines changed")
    sys.exit(1 if check and changed else 0)


if __name__ == "__main__":
    main()
