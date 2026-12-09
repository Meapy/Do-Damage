Release 2.7.3: buy orders sold to from the vault, an Equipable filter and the Bard's songs heard. Deploys the world and account servers, client and website; nobody is disconnected.

## For players

### Classes
- **The Bard's songs make music:** the Ballad was silent. Now the lute is heard, played on a real recorded concert harp: a sweep of the strings as the song strikes up; under your own Bard a beat to play along to (a hand drum and the harp's bass, then a tambourine, the chord, shakes, and a cymbal rolling into the next beat when the Finale is ready, as the Crescendo climbs); each note the moment you press it, climbing the chord with the Crescendo, ringing for a Perfect, damped for a Good, slipping flat for a Miss. Perfect notes in a row, kept from song to song, fill the notes out (a harmony, a glockenspiel, flourishes and an echo, a bell tree), and the Finale sweeps the harp from bottom to top over a bass drum and cymbal, grander after a flawless song. Other Bards are heard more quietly; it follows the sound effects setting.

### Marketplace
- **Sell to buy orders from your vault:** the Wanted tab used to offer **Sell one** only for an item in your inventory, so filling a buy order for something in your vault meant leaving the Marketplace, fetching it and coming back. Now the tab looks in your vault too: an order you can fill from there shows **Sell one** with "yours is in your vault", and **Ones I can sell to** counts it. One in your inventory is still sold first. Like listing from the vault, it can't be done while you're in your vault.
- **An Equipable filter:** the Browse tab has an **Equipable** chip beside the tiers: lit, it shows only weapons, abilities, armor and rings the character you're playing can wear (a Wizard sees staves and spells, not swords); click it again for everything. It follows the character you're on.

## Details

### Buy orders sold to from the vault
- **What and why:** a player asked to fill buy orders straight from their vault rather than fetching the item first. The world server already lists items out of a vault chest in Redis (`SellFromVault`); filling an order now takes the same path.
- **Server:** `MarketStore.Deals.cs` splits the fill script into a shared check and settle, with `FillOrderFromVault` writing the chest (only if it's still as it was read, else `VaultChanged`) instead of the inventory. `Marketplace.cs` moves the vault read out of `SellFromVault` into `FromVault`, which both use; `Marketplace.Deals.cs` adds `FillFromVault` and shares the sale's end (`Sold`). `MarketHandlers.cs` takes deal action 10: sell vault chest `qty`'s `slot` to order `id`. An older server answers action 10 with "Unknown action." and sells nothing.
- **Client:** `market.rs` asks for the vault's contents on the Wanted tab (as the Sell tab does when selling from the vault), and picks an inventory slot first, else a vault slot (`fill_from`); `game.rs` sends action 10 for a vault slot. New line "yours is in your vault" in every language.
- **Deploying:** world server and client. Nobody is disconnected; no Redis data changes.

### The Bard's songs heard
- **What and why:** the Ballad had no sound; the owner asked for its notes to be heard, sounding better the more perfect the streak.
- **How:** the instruments are recordings from VSCO 2: Community Edition (Versilian Studios, CC0 1.0, credited in `sfx/lute/CREDITS.txt` and the wiki): the concert harp from D2 to D6 (15 notes), a glockenspiel (5), a tumba, conga tap, log drum, bass drum, tambourine hit and shake, suspended cymbal hit and roll, and a bell tree. `tools/lute_samples.py` downloads them at a pinned commit (cached in `build/vsco/`), makes them mono, cuts the silence before each, evens their loudness, cuts them to length with a fade and writes 96 kbps MP3s to `source/Shared/resources/web/sfx/lute/` (29 files, 845 KB), served as `/sfx/lute/<name>.mp3` like every sound. The client (`client-rs/app/src/lute.rs`) fetches them once we're a Bard or hear a song (`Game::bard_near`, `Audio::want_lute`), builds a `Bank` (mono, 44.1 kHz, the MP3's leading near-silence cut so notes land on the beat), and puts each sound together from them: harp notes pitched from the nearest recording (at most two semitones), in D over I V vi IV, a chord every two beats, so any note in time is in tune, in a small room (Schroeder) with gentle peak rounding. Until they're in, or on a server without them, songs are silent. `particles/ballad.rs` turns the song's looks into `Cue`s: the strum (77), the Finale (80), and notes (79): our own note is judged and heard as the key goes down (`ballad_press`, the server's `Judge` and nearest-beat rule) and only put right (a sour note) if the server disagrees; everyone else's on the server's look, quieter. Our own beat is made from the song's clock 40 ms ahead and waits in the sound, so it lands on the beat rather than a trip late. The streak of Perfect notes (`Band`) is kept per Bard. `audio.rs` gains `want_lute` and `play_lute` (limited as effects are); `main.rs` plays the cues, `game.rs` calls `ballad_press` on a note. (A first version synthesized the strings, Karplus-Strong; it sounded cheap and harsh and was replaced.)
- **Deploying:** the account server (it serves the new `sfx/lute/` files) and the client; no message changes. Nobody is disconnected; no Redis data.
- **Not done:** every lute sounds the same but that T6 and up ring a bell over their strum.

### Equipable filter on the Browse tab
- **What and why:** the owner asked for an "equipable" filter in the Marketplace, to find gear for the character being played without paging through every class's.
- **How:** `market.rs` keeps the played class's first four `SlotTypes` (its equipment slots, `hud::class_slot_types`) and, with the new **Equipable** chip lit, lets through only listings whose item's `SlotType` is one of them (`equip_shown`); untyped items (potions, consumables) are hidden by it. The slot types are read each frame from the character, so changing character re-filters. New line "Equipable" in every language.
- **Deploying:** client only, no message changes. Nobody is disconnected; no Redis data.

## Checks

- `dotnet test source/Tests --filter Market`: 31 passed, with a new test that a vault chest changed since it was read refuses the sale and leaves the chest and order alone, and an unchanged one sells (chest emptied, seller paid less tax, item in the buyer's box).
- `cargo test -p bsk-client`: passed, with the Wanted tab picking the inventory before the vault and sending a vault fill.
- `dotnet build` of the world server.
- `cargo test -p bsk-client` (lute and ballad), on the committed MP3s: every recording is there and starts within 2 ms; the harp pitched between its recordings (A4, B4, F#4, D3) is within 15 cents (autocorrelation); every cue renders, finite and under full scale; notes climb the chord and a streak makes them fuller; the beat waits for its lead; a note is judged against the nearest beat after the strum; only Perfect notes keep the streak. `cargo check --target wasm32-unknown-unknown` for the browser.
- Measured the recordings' pitches (the glockenspiel sounds an octave over its file names) and the demo's loudness over time (`lute::tests::demo`): strum, beats and finales where expected. The owner listens to the demo. Not played in game: the press timing against a live server's judgement is untested by ear.
- `cargo test -p bsk-client market i18n`: the Equipable chip toggles, shows only the class's slot types when lit and everything when not; every language has its line.
