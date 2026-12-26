Release 2.7.10: pet generators fit their slots, and the Key & Pet Storage takes the Ivory Wyvern Key. Deploys the world server, the account server and the client; nobody is disconnected.

## For players

### Items
- **Pet generators fit their slots:** eight of them (Kitsune Spirit, Jade Golem, Oni Warlord, Abyssal Krakenling, Ember Matriarch, Ember Wyrmling, Lantern Wisp and Pyramid Artifact) were drawn up to ten times too big, or twice too wide, over the items around them. They're now the size of any other item wherever items show: the vault, bags, trades, the Marketplace, the forge.

### Key & Pet Storage
- **The Ivory Wyvern Key goes in:** the storage turned it away as if it weren't a key. It now goes in like any other, and so does the Mad God Mayhem Key, which had the same trouble.

## Details

### Item icons of any size
- `Ui::item_icon_tinted` (`client-rs/app/src/hud.rs`) only shrank sprites 16 pixels tall. Seven generators use their pet's own picture, which 2.7.9 redrew at 48 or 80 pixels, and the Pyramid Artifact Generator's is 16 wide by 8 tall. `redraw::fit_item` (`client-rs/app/src/redraw.rs`) now sizes an item by its sprite's longer side; 8- and 16-pixel items are the size they were.
- Client only. No server change, no Redis data touched, nothing for the owner to do.

### Keys the storage didn't know
- The storage tells a key by its effect (`KeyPetStore.KindOf`, the client's `half_of`): `CreatePortal`. The Ivory Wyvern Key (`LairOfDraconis.xml`) and the Mad God Mayhem Key (`EquipKeys.xml`) opened their portals with the generic `Create`, which does the same thing in the game. Both are `CreatePortal` now, in the client's and the server's XML, so nothing changes when they're used. The wiki finds keys by the same effect.
- The world server and the client both need it: each decides from its own XML. No Redis data changed; keys players already have go in as they are.

## Checks

- `dotnet test` (`KeyShopTests`, `KeyPetStoreTests`), with a new test that every consumable item whose effect opens a portal goes in the storage.
- `cargo test -p bsk-client`, with a new test that 8, 16, 16x8, 48 and 80 pixel items all fill the same box. Not looked at in the game; the seven big pictures were compared at slot size outside it.
