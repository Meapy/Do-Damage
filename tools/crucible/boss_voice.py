"""How the upper champions sound speaking: no words, only a voice, short to long, heard as a line of
theirs is said (client-rs/app/src/bosssound.rs `voice` picks one by the line's length). Written by
boss_sound.py as web/sfx/crucible/<name>_voice<1-4>.mp3."""
from synth import *  # noqa: F401,F403

LINES = {
    "tavrex": ("tah-rohk_dah", "dah-rehk_oh_tah-rahk", "kah-reh-toh_dah-ruh_bohk-tah", "dah-koh_reh-tah-ruh_oh_bah-duh_koh-rahk-tah"),
    "nocthul": ("shuh-eeh_sah", "sah-shoo_eh_hih-sah", "hah-sih-shuh_oo_seh-shah_tih", "shee-sah_hoo-sih-teh_ah_shuh-soo_heh-sah-shih"),
    "ouroveth": ("hoh-rah", "bah-roh_hah", "hoo-rah_boh-uh_rah", "boh-rah-hoo_ah_buh-roh-hah"),
    "mirabel": ("dah-tih_dee", "tih-dah-leh_doo-tee", "deh-lah-tih-doo_kah-tee_dah-leh", "tah-dih_leh-doo-tih-dah_soh-tee_dah-lih-doo-dee"),
    "caedryn": ("eh-doh_sah", "soh-reh-dah_eh-toh", "deh-soh_ah-reh-tih_doh-sah", "eh-tih-soh_dah-reh_oh-seh-dah_tih-doh-sah"),
}


def clean(words):
    # (r and l are only the tongue's: a softer way into the same vowel)
    out = "_".join("-".join(s.replace("r", "").replace("l", "") for s in w.split("-")) for w in words.split("_"))
    return out.replace("ohk", "oh").replace("ehk", "eh").replace("ahk", "ah").replace("eeh", "ee")


def voice(name, words):
    w = clean(words)
    if name == "tavrex":
        x = speak(w, 41, 4.6, .92, 0, 2.5, 5, .5)
        n = len(x)
        # said through a storm: the air breaking up round it
        return tail(over((0, 1, drive(x, 1.6)), (0, .16, crackle(n / SR, 60, .003)), (0, .3, low(thunder(n / SR, 0), 300))), 1.2, .28)
    if name == "nocthul":
        a, b = speak(w, 50, 4.4, 1.1, 1, 1, 2), speak(w, 50, 4.0, .85, .92, 1, 3)
        n = max(len(a), len(b)) + int(.09 * SR)
        out = np.zeros((2, n))
        out += pan(np.pad(a, (0, n - len(a))), -.7) * .9
        out += pan(np.pad(b, (int(.09 * SR), n - len(b) - int(.09 * SR))), .7) * .8
        return tail(out, 1.8, .4)
    if name == "ouroveth":
        x = speak(w, 25, 2.3, .62, 0, 3, 6, 1.0)
        return tail(over((0, 1.1, drive(x, 2.6)), (0, .4, growl(26, len(x) / SR))), 2.2, .35)
    if name == "mirabel":
        x = speak(w, 62, 7.0, 1.16, .06, 4.5, 1)
        parts = [(0, 1, x)]
        if len(words) > 30 or len(words) < 12:   # and she finds it funny
            parts += [(len(x) / SR + .02 + .13 * i, .7 - .1 * i, speak("hah", 68 - 2 * i, 7.5, 1.16, .2, .5, 1)) for i in range(4)]
        return tail(over(*parts), .7, .16)
    x = speak(w, 45, 4.4, .97, .05, 2, 4)
    return tail(over((0, 1, x), (0, .28, speak(w, 57, 4.4, 1.05, .5, 1, 3))), 2.0, .34)


def voices_of(name):
    seed(1100 + len(name))
    return {f"voice{i + 1}": voice(name, w) for i, w in enumerate(LINES[name])}
