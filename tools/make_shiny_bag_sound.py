"""Makes the sound of a bag with a Shiny item in it landing near you (the Rust client's
whitebag.rs, `SHINY_SOUND`, instead of the white bag's): source/Shared/resources/web/sfx/
shiny_bag.mp3, the white bag's crystal bell climbing a bright chord, its top note struck twice
and ringing out in a shimmer. Synthesised here, so it's ours; needs ffmpeg (on the PATH, or
pip install imageio-ffmpeg).

    python tools/make_shiny_bag_sound.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_ping_sounds import OUT, RATE, mix, note, write  # noqa: E402
from make_white_bag_sound import BELL  # noqa: E402


def main():
    if not os.path.isdir(OUT):
        sys.exit(f"no {OUT}")
    at = lambda s: int(s * RATE)  # noqa: E731
    write("shiny_bag", mix([
        note(1174.66, 0, 0.7, 0.45, BELL, attack=0.002),                # D6
        note(1479.98, at(0.08), 0.8, 0.5, BELL, attack=0.002),          # F#6
        note(1760.00, at(0.16), 0.9, 0.55, BELL, attack=0.002),         # A6
        note(2349.32, at(0.26), 1.5, 0.75, BELL, attack=0.002),         # D7, ringing longest
        note(2349.32, at(0.44), 1.2, 0.35, BELL, attack=0.002),         # and again, softer
        note(4698.63, at(0.26), 0.6, 0.18, (), attack=0.002),           # its sparkle
        note(3520.00, at(0.50), 1.2, 0.16, ((2.0, 0.2),), attack=0.02),  # a shimmer under it
    ], 1.9))


if __name__ == "__main__":
    main()
