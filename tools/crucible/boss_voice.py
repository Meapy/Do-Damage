"""How the champions sound speaking: no words, only a voice, short to long, heard as a line of
theirs is said (client-rs/app/src/bosssound.rs `voice` picks one by the line's length). Written by
boss_sound.py as web/sfx/crucible/<name>_voice<1-4>.mp3."""
from synth import *  # noqa: F401,F403

LINES = {
    "ferrogrim": ("dah-boh_kah", "boh-dah_tah-koh-dah", "koh-dah_boh-tah_dah-koh-dah", "dah-boh-kah_toh-dah_koh_bah-dah_tah-doh-dah"),
    "nerissa": ("sah-ee_loo", "shah-leh-ee_soo-ah", "leh-sah-oh_shee-ah_soo-leh", "sah-ee-loo_shah-oh-leh_ah_see-loo-ah_shoo"),
    "pyrrhax": ("bah-doh_dah", "dah-boh-dah_kah-boh", "boh-kah_dah-duh-boh_kah-dah", "kah-boh-dah_buh-dah_oh-kah_dah-buh-doh_dah"),
    "chronarch": ("tih-toh_teh", "teh-tih-koh_teh-tah", "tih-koh-teh_tih-tah_koh-teh-tih", "teh-tih-koh-tah_tih-teh_koh-tih-teh_tah-tih-toh"),
    "vaelith": ("ah-deh_soh", "soh-lah-deh_ah-sah", "deh-ah-soh_lah-teh_soh-dah", "ah-soh-deh_lah-sah_toh-ah-deh_soh-lah-dah"),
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
    if name == "ferrogrim":
        x = speak(w, 36, 4.5, .8, 0, 1.2, 3, .7)
        n = len(x)
        # from inside a helmet as big as a gatehouse
        return tail(over((0, .9, ringing(drive(x, 1.8), (50, 57, 65, 74), 18, .9)), (0, .22, chain(n / SR, int(5 * n / SR))), (max(0, n / SR - .16), .5, anvil(294, .9))), 1.6, .3)
    if name == "nerissa":
        x = speak(w, 62, 3.6, 1.14, .14, 5, 2)
        n = len(x)
        # half sung: each word trailing a note, and the water it's said through
        sung = soprano(74, (n + 2) / SR, "oo", 66, .2, .5)[:n] * low(np.abs(x) / (np.max(np.abs(x)) + 1e-9), 6, 1) * 4
        return tail(over((0, 1, x), (0, .55, sung), (.05, .16, bubbles(n / SR, 9)), (.13, .2, pan(low(x, 1500), .6))), 2.4, .42)
    if name == "pyrrhax":
        x = speak(w, 28, 3.7, .7, 0, 2.5, 5, 1.2)
        n = len(x)
        # gravel, with the furnace going behind it
        return tail(over((0, 1, drive(x * (1 + .5 * low(noise(n / SR)[:n], 40, 1) * 8), 3)), (0, .3, fire(n / SR)), (0, .3, growl(28, n / SR))), 1.1, .22)
    if name == "chronarch":
        x = speak(w, 50, 5.4, 1.0, .04, .6, 0)
        n = len(x)
        # one pitch or another and nothing between, on the tick; and each word heard before it's said
        said = drive(x * (.7 + .3 * np.sign(sine(43, n))), 1.5)
        first = tail(low(backwards(x[:min(n, int(.5 * SR))]), 2600), .6, .8)
        clock = over(*((i * .25, 1, tick(2300 if i % 2 else 1750)) for i in range(int(n / SR / .25) + 1)))
        return tail(over((0, .35, backwards(first)), (.22, 1, said), (.22, .4, clock)), 1.5, .3)
    if name == "vaelith":
        # three of her at once, a chord of them, as high as the nave
        parts = [speak(w, m, 3.9, size, .08, 2.5, 2.5) for m, size in ((56, 1.1), (63, 1.16), (44, .9))]
        n = max(map(len, parts))
        out = np.zeros((2, n))
        for x, at, g in zip(parts, (0, .65, -.65), (1, .5, .6)):
            out[:, :len(x)] += pan(x, at) * g
        return tail(over((0, 1, out), (0, .3, organ(56, n / SR, ((1, 1), (2, .4)), release=.3))), 3.0, .45)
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
