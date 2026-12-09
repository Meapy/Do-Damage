"""The Bard's lute's samples (client-rs/app/src/lute.rs plays them, pitched to the song).

Recorded instruments from VSCO 2: Community Edition by Versilian Studios (CC0, public domain;
they ask for credit, which the wiki and source/Shared/resources/web/sfx/lute/CREDITS.txt give):
a concert harp from D2 to D6, a glockenspiel, hand drums, a tambourine, a suspended cymbal and a
bell tree. Each is downloaded at a pinned commit (cached in build/vsco/), turned mono, its silence
before the sound cut, evened out in loudness, cut to length with a fade, and written as a small MP3
to source/Shared/resources/web/sfx/lute/, which the account server serves as /sfx/lute/<name>.mp3.

    python tools/lute_samples.py

Needs ffmpeg on the PATH. Rerun it after changing the list; commit the MP3s it writes.
"""

import array
import os
import subprocess
import sys
import urllib.parse
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
COMMIT = "440300901dfe9275fd84e0b7763af1f8443ae62e"
BASE = f"https://raw.githubusercontent.com/sgossner/VSCO-2-CE/{COMMIT}/"
CACHE = os.path.join(ROOT, "build", "vsco")
OUT = os.path.join(ROOT, "source", "Shared", "resources", "web", "sfx", "lute")
RATE = 44100

# (name served, file in VSCO-2-CE, seconds kept, loudness: the peak it's scaled to)
HARP = ["D2", "F2", "A2", "C3", "E3", "G3", "B3", "D4", "F4", "A4", "C5", "E5", "G5", "B5", "D6"]
SAMPLES = [(f"harp_{n}", f"Strings/Harp/KSHarp_{n}_mf.wav", 3.2 if n[-1] in "23" else 2.6, 0.8) for n in HARP]
SAMPLES += [(f"glock_{n}", f"Percussion/Glock/glock_medium_{n}.wav", 2.2, 0.6) for n in ["G4", "C5", "G5", "C6", "G6"]]
SAMPLES += [
    ("drum_low", "Percussion/Tumba-HitN_v2_rr1_Sum.wav", 0.7, 0.8),
    ("drum_tap", "Percussion/Conga-Tap1_v1_rr1_Sum.wav", 0.4, 0.6),
    ("drum_log", "Percussion/LogDrumLo_MedM_v1_rr1_Sum.wav", 0.6, 0.7),
    ("bass_drum", "Percussion/BDrumNewhit_v3_rr1_Sum.wav", 1.8, 0.9),
    ("tamb_hit", "Percussion/Tamb1-Hit_v1_rr1_Sum.wav", 0.9, 0.5),
    ("tamb_shake", "Percussion/Tamb1-Shake_v1_rr1_Sum.wav", 0.7, 0.4),
    ("cymbal", "Percussion/susCymb1-hit_mp_rr1.wav", 3.0, 0.6),
    ("bell_tree", "Percussion/BellTree_Stroke1_v1_Sum.wav", 2.8, 0.5),
]
# the cymbal's roll: only its last stretch, swelling into the beat it ends on
RISER = ("cymbal_roll", "Percussion/susCymb1-cresc-Short_v1.wav", 1.0, 0.5)


def fetch(path):
    local = os.path.join(CACHE, path.replace("/", "_"))
    if not os.path.exists(local):
        os.makedirs(CACHE, exist_ok=True)
        print("download", path)
        with urllib.request.urlopen(BASE + urllib.parse.quote(path)) as r, open(local + ".part", "wb") as f:
            f.write(r.read())
        os.replace(local + ".part", local)
    return local


def decode(path):
    """Mono float samples at RATE."""
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                         check=True, capture_output=True).stdout
    return array.array("f", raw)


def encode(samples, out):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                    "-codec:a", "libmp3lame", "-b:a", "96k", out], input=samples.tobytes(), check=True)


def shape(s, seconds, peak, tail=False):
    if tail:
        # the last `seconds` up to where it's loudest (a roll swelling to its peak)
        top = max(range(len(s)), key=lambda i: abs(s[i]))
        s = s[max(0, top - int(seconds * RATE)):top]
    else:
        # cut the silence before it, keeping a millisecond
        loud = max(abs(v) for v in s)
        first = next(i for i, v in enumerate(s) if abs(v) > loud * 0.02)
        s = s[max(0, first - RATE // 1000):]
        s = s[:int(seconds * RATE)]
    loud = max(abs(v) for v in s) or 1.0
    out = array.array("f", (v * peak / loud for v in s))
    fade = int(0.35 * RATE) if not tail else int(0.01 * RATE)
    n = len(out)
    for k in range(min(fade, n)):
        out[n - 1 - k] *= k / fade
    # and in over a millisecond, so nothing clicks
    for k in range(min(RATE // 1000, n)):
        out[k] *= k / (RATE // 1000)
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, path, seconds, peak in SAMPLES + [RISER]:
        s = shape(decode(fetch(path)), seconds, peak, tail=(name == RISER[0]))
        encode(s, os.path.join(OUT, name + ".mp3"))
        print(f"{name}: {len(s) / RATE:.2f} s")
    with open(os.path.join(OUT, "CREDITS.txt"), "w", newline="\n") as f:
        f.write("The Bard's lute's samples are from VSCO 2: Community Edition by Versilian Studios\n"
                "(https://versilian-studios.com/vsco-community/), CC0 1.0, trimmed by tools/lute_samples.py.\n")


if __name__ == "__main__":
    sys.exit(main())
