Release 2.7.4: a new Sharklord starts with the tier 0 Reef Tooth. Deploys the world and account servers, client, website and Discord bot; nobody is disconnected.

## For players

### Classes
- **The Sharklord starts at the bottom:** a new Sharklord now starts with the Reef Tooth (tier 0) instead of the Jaws of the Abyss (tier 7). Sharklords you already have keep what they hold.

## Details

### The Sharklord's starting spell
A new Sharklord's ability is now `Ripple` (0x581c, the Reef Tooth, T0) instead of `Tidal Wave` (0xD115, T7), which was left from before the class had a spell at every tier.

- **Files:** both `DoomedRealms.xml` copies; `SETUP-LOCAL.md`, `client-rs/CHANGELOG.md`.
- **Deploys:** world and account servers, and a client release (the XML is in it). Nobody is disconnected.
- **Redis:** no change. Only characters made after the deploy start with it; existing Sharklords keep their items.

## Checks

- `dotnet test source/Tests`: 783 passed; `tools/build_wiki.py` builds. Not tried in game: a new Sharklord's starting gear.
