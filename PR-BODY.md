Release 2.7.10: pet generators fit their slots. Deploys the client; nobody is disconnected.

## For players

### Items
- **Pet generators fit their slots:** eight of them (Kitsune Spirit, Jade Golem, Oni Warlord, Abyssal Krakenling, Ember Matriarch, Ember Wyrmling, Lantern Wisp and Pyramid Artifact) were drawn up to ten times too big, or twice too wide, over the items around them. They're now the size of any other item wherever items show: the vault, bags, trades, the Marketplace, the forge.

## Details

### Item icons of any size
- `Ui::item_icon_tinted` (`client-rs/app/src/hud.rs`) only shrank sprites 16 pixels tall. Seven generators use their pet's own picture, which 2.7.9 redrew at 48 or 80 pixels, and the Pyramid Artifact Generator's is 16 wide by 8 tall. `redraw::fit_item` (`client-rs/app/src/redraw.rs`) now sizes an item by its sprite's longer side; 8- and 16-pixel items are the size they were.
- Client only. No server change, no Redis data touched, nothing for the owner to do.

## Checks

- `cargo test -p bsk-client`, with a new test that 8, 16, 16x8, 48 and 80 pixel items all fill the same box. Not looked at in the game; the seven big pictures were compared at slot size outside it.
