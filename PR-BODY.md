Release 2.7.5: phone autofire aims at the nearest enemy. Deploys the client; nobody is disconnected.

## For players

### Phones and tablets
- **Autofire aims for you:** with Auto on and the aim stick let go, shots go at the nearest enemy within 13 tiles (aim assist's reach), and the dotted aim line points at it. With no enemy that near, they keep going the last way you aimed. Holding the aim stick still aims by hand, with aim assist as set in Options.

## Details

### Phone autofire aims itself
Before, touch autofire kept firing along the last aim-stick direction and only picked the nearest enemy (at any distance) when nothing had been aimed yet and aim assist was on. Now, while autofire is on and the aim stick isn't held, it targets the nearest live enemy within `touch::ASSIST_RANGE`, whatever the aim assist setting, falling back to the last aim; the aim line follows the target (`Touch::auto_aim`). Desktop autofire is unchanged (mouse, or staff's `/autoaim`).

Files: `client-rs/app/src/main.rs`, `client-rs/app/src/touch.rs`, `client-rs/CHANGELOG.md`, `website/wiki/how-to-play.md`. Client only (the web client and desktop builds); no server change, nobody disconnected, no Redis data touched.

## Checks
- Phone autofire: `cargo test -p bsk-client` passes (198). Not tried on a phone yet.
