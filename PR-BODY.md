Release 2.7.3: buy orders sold to from the vault and the Bard's songs heard. Deploys the world server, client and website; nobody is disconnected.

## For players

### Classes
- **The Bard's songs make music:** the Ballad was silent. Now the lute is heard: a strum as the song strikes up; under your own Bard a beat to play along to (a drum and a bass line, then a hi-hat, the chord strummed, shakers, and a swell into the next beat when the Finale is ready, as the Crescendo climbs); each note the moment you press it, climbing the chord with the Crescendo, ringing for a Perfect, muted for a Good, sour for a Miss. Perfect notes in a row, kept from song to song, fill the notes out (a harmony, bells, flourishes and an echo, a held chord), and the Finale lands on a great rolled chord and a cascade of bells, grander after a flawless song. Other Bards are heard more quietly; it follows the sound effects setting.

### Marketplace
- **Sell to buy orders from your vault:** the Wanted tab used to offer **Sell one** only for an item in your inventory, so filling a buy order for something in your vault meant leaving the Marketplace, fetching it and coming back. Now the tab looks in your vault too: an order you can fill from there shows **Sell one** with "yours is in your vault", and **Ones I can sell to** counts it. One in your inventory is still sold first. Like listing from the vault, it can't be done while you're in your vault.

## Details

### Buy orders sold to from the vault
- **What and why:** a player asked to fill buy orders straight from their vault rather than fetching the item first. The world server already lists items out of a vault chest in Redis (`SellFromVault`); filling an order now takes the same path.
- **Server:** `MarketStore.Deals.cs` splits the fill script into a shared check and settle, with `FillOrderFromVault` writing the chest (only if it's still as it was read, else `VaultChanged`) instead of the inventory. `Marketplace.cs` moves the vault read out of `SellFromVault` into `FromVault`, which both use; `Marketplace.Deals.cs` adds `FillFromVault` and shares the sale's end (`Sold`). `MarketHandlers.cs` takes deal action 10: sell vault chest `qty`'s `slot` to order `id`. An older server answers action 10 with "Unknown action." and sells nothing.
- **Client:** `market.rs` asks for the vault's contents on the Wanted tab (as the Sell tab does when selling from the vault), and picks an inventory slot first, else a vault slot (`fill_from`); `game.rs` sends action 10 for a vault slot. New line "yours is in your vault" in every language.
- **Deploying:** world server and client. Nobody is disconnected; no Redis data changes.

### The Bard's songs heard
- **What and why:** the Ballad had no sound; the owner asked for its notes to be heard, sounding better the more perfect the streak.
- **How:** every sound is made in the client (`client-rs/app/src/lute.rs`), not fetched: plucked strings (Karplus-Strong, tuned with an allpass), bells, a kick, hats and swells, in D over I V vi IV, a chord every two beats, so any note in time is in tune. No samples, so nothing to license or serve. Kept soft: the pick is smoothed noise plucked a fifth along the string, the loop's loss a three-tap filter, bells nearly pure and no higher than D6, hats a tamed band of noise, each sound in a small room (Schroeder) with its top rolled off at 5 kHz and its peaks bent gently (the first version screeched: 5% to 28% of its energy above 3.5 kHz, now under 1.5%, held by `lute::tests::nothing_shrill`). `particles/ballad.rs` turns the song's looks into `Cue`s: the strum (77), the Finale (80), and notes (79): our own note is judged and heard as the key goes down (`ballad_press`, the server's `Judge` and its nearest-beat rule) and only put right (a sour note) if the server disagrees; everyone else's on the server's look, quieter. Our own beat is made from the song's clock 40 ms ahead and waits in the sound, so it lands on the beat rather than a trip late. The streak of Perfect notes (`Band`) is kept per Bard. `audio.rs` gains `play_made`, which mixes made sounds as effects (limited like them, and only made if sound effects are on); `main.rs` plays the cues, `game.rs` calls `ballad_press` on a note.
- **Deploying:** client only (no message changes). Nobody is disconnected; no Redis data.
- **Not done:** the sounds are the same for every lute but for how bright the strings ring (better lutes ring clearer).

## Checks

- `dotnet test source/Tests --filter Market`: 31 passed, with a new test that a vault chest changed since it was read refuses the sale and leaves the chest and order alone, and an unchanged one sells (chest emptied, seller paid less tax, item in the buyer's box).
- `cargo test -p bsk-client`: passed, with the Wanted tab picking the inventory before the vault and sending a vault fill.
- `dotnet build` of the world server.
- `cargo test -p bsk-client` (lute and ballad): every cue renders, finite and under full scale; none has over 2.5% of its energy above 3.5 kHz; a plucked A4 and D3 are within 8 cents (autocorrelation); notes climb the chord and a streak makes them fuller; the beat waits for its lead; a note is judged against the nearest beat after the strum; only Perfect notes keep the streak. `cargo check --target wasm32-unknown-unknown` for the browser.
- Listened for structure in a rendered demo (`lute::tests::demo`): strum, beats, finale where expected. Not played in game: the press timing against a live server's judgement is untested by ear.
