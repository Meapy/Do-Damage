"""The champions' music and sounds, each made by its own module (sound_<name>.py) with the
instruments in synth.py:

    python tools/crucible/boss_sound.py [name ...]

writes source/Shared/resources/web/music/crucible_<name>.mp3 and web/sfx/crucible/<name>_<sound>.mp3,
which the account server serves. They're committed: run it only to change them. The client's list of what
plays when is client-rs/app/src/bosssound.rs. The random parts are seeded."""
import importlib
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import synth  # noqa: E402
from boss_voice import voices_of  # noqa: E402

WEB = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "source", "Shared", "resources", "web")
NAMES = ["ferrogrim", "nerissa", "pyrrhax", "chronarch", "vaelith", "tavrex", "nocthul", "ouroveth", "mirabel", "caedryn"]


def make(name):
    m = importlib.import_module("sound_" + name)
    t = time.time()
    x = m.music()
    synth.write(os.path.join(WEB, "music", f"crucible_{name}.mp3"), x, 160)
    print(f"{name}: music {x.shape[1] / synth.SR:.1f} s, rms {float((x ** 2).mean()) ** .5:.3f}, peak {abs(x).max():.2f} ({time.time() - t:.0f} s)")
    for sound, y in {**m.sounds(), **voices_of(name)}.items():
        synth.write(os.path.join(WEB, "sfx", "crucible", f"{name}_{sound}.mp3"), synth.loudness(y, .8), 112)
        print(f"  {sound} {y.shape[-1] / synth.SR:.2f} s")


if __name__ == "__main__":
    for n in sys.argv[1:] or NAMES:
        make(n)
