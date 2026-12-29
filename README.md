# Do Damage

A Realm of the Mad God private server (C#, .NET 8) with a client written in Rust that runs on the
desktop and in the browser, for a small group of players. Play at [dodmg.com](https://dodmg.com); its
[wiki](https://dodmg.com/wiki/) says what's in the game. The code keeps its old name, betterSkillys.

It started from [runes02/betterSkillys](https://github.com/runes02/betterSkillys), built on TK-Reborn
with the XMLs of RotMG 1.0.4.0, and has [Aurusenth/betterSkillys](https://github.com/Aurusenth/betterSkillys)
merged in. On top of that it has:

- **Realms and bosses:** Realm 2, always open and refilled with lands to clear; the Oryx chain up to
  Oryx 5; the Lost Halls, the Cultist Hideout and the Void; the Duat; the Arena and the Crucible.
- **Dungeons** remade with full fights and laid out anew each visit, with harder Elder versions.
- **Thirteen more classes** and the Vaelith, hundreds of items, pets, and minigames.
- **Things to work towards:** quests and achievements, First Steps for new players, the Realm Pass, Hard
  Mode, leaderboards, guild halls, a marketplace, and the Divine Forge.
- **A Rust client** in place of the original Adobe AIR one, in 18 languages, for phones too.
- **Updates that kick nobody:** players move to a new version at their next portal.

[docs/changes/](docs/changes/) has every change in detail, [client-rs/CHANGELOG.md](client-rs/CHANGELOG.md)
what players were told in each version.

## Developing locally

You need the .NET 8 SDK (the servers), Rust stable (the client; the browser build also needs the
`wasm32-unknown-unknown` target and `wasm-bindgen-cli`) and Python 3 (`tools/`). Redis is included in
`source/Redis`.

`Dev Test.bat` (Windows) runs everything on your own PC, away from the live game. Double-click it for a
menu, or give one from a terminal:

```
"Dev Test.bat" all       # build and start the test servers, then build and open the client
"Dev Test.bat" server    # rebuild and restart the servers only (sign in again in your client)
"Dev Test.bat" client    # build and open the client only
"Dev Test.bat" site      # build the website and wiki and open http://127.0.0.1:8000/wiki/
```

- **Servers:** an isolated stack (`tools\testclient\iso_stack.py`, slot 1): Redis on 6381, the account
  server on 8082 and the world server on 2053, built into `build\iso1`. The first start copies
  `source\Redis\data` if you have it; on a fresh clone register an account in the client. Its data is kept
  between runs. Close the client before restarting them.
- **Admin commands** on your test account: set `admin` on its `account.<id>` in the stack's Redis
  (`source\Redis\redis-cli.exe -p 6381`; [SETUP-LOCAL.md](SETUP-LOCAL.md), "Admin").
- **In containers:** `docker compose up -d --build` ([SETUP-LOCAL.md](SETUP-LOCAL.md), "Docker").

## Repository

| Path | What |
|---|---|
| `source/` | The servers: `App` (account server), `WorldServer`, `Shared` (game data, maps in `resources/worlds`), `Tests`, `Redis` |
| `assets/` | The game's art, fonts, translations and XML, read by the servers, the client and the wiki; `manifest.json` lists what the client loads |
| `client-rs/` | The Rust client: `app` (the game), `crates/` (renderer, protocol, session, data, world, net, assets), `gateway`, `bot` |
| `website/` | dodmg.com and the wiki's guides |
| `tools/` | Build scripts, generators for content and the wiki, the Discord bot, and `testclient/` (isolated test servers) |
| `deploy/` | Installs everything on the VPSes; merging a release into `main` deploys it |
| `docs/` | How it's tested, deployed and run, the plans of larger features, and every change |

Start with [AGENTS.md](AGENTS.md): it says which guide covers what.

## Credits

- **Runes:** made betterSkillys.
- **Javorious:** the wiki: its guides and look, the page for every dungeon, and the fights and ways
  through read from the game's behaviours and maps (`tools/wiki_site.py`, `tools/wiki_behave.py`).
- **Slendergo:** created TK-Reborn, which betterSkillys is based on, and helped update the XMLs to
  RotMG 1.0.4.0, among other things.
- **Zolmex:** animated emotes, wis-mod, and many GitHub repositories that went into betterSkillys.
- **Aurusenth:** item tiers and glow, the admin class, the Admin Arena and Shaitan dungeons,
  Battle for the Nexus, the new nexus and vault.
- **Doomed Realms:** the items, pets, classes, dungeons, minigames, commands and client rendering
  optimisations ported here.
- **MIKEEEEEEEEEE:** maps for Mountain Temple, Toxic Sewers, The Nest and Hive.
- **Evil:** behaviours for the Garnet/Jade statues, and pointers to other sources of behaviours.
- **MoonMan:** behaviours for Magic Woods and other entities.
- **animus:** the proxy tool used to rip maps from RotMG Exalt.
- **Boftheb:** helped rip the Fungal Cavern, Secluded Thicket, Lost Halls, Cultist Hideout and
  other maps.
- **Gummy:** the Lair of Draconis map.
- **nekoT:** betterAssets in the client.
- **Google (Noto Emoji):** the chat's emoji pictures, under the Apache License 2.0
  (<https://github.com/googlefonts/noto-emoji>); the flags are from its region-flags set (public
  domain); the codes are from GitHub's gemoji list.
- **Orb, GlassBBQ:** credited on TK-Reborn.
- **rusjaell, Aaron, TKROfficial, kevin, Comfrog, Dante Tyler:** work on TK-Reborn and
  betterSkillys; the condensed history names them as co-authors of each milestone.

## License

Do Damage is free software under the [GNU Affero General Public License, version 3](LICENSE) or
any later version. Anyone who runs a changed copy of it for players to connect to must offer those
players its source code, as the website does for this one.

All of Do Damage's own code is under this license, whenever it was written: that includes the code
of every release before 2.3.7, which shipped with the MIT License only. (Copies of those releases
that someone already received under the MIT License stay usable under it; a license already given
can't be taken back.)

It started from betterSkillys, under the MIT License ([LICENSE-MIT](LICENSE-MIT), "Copyright (c)
2024 Kevin Budz"); the code taken from it keeps that notice, and the project as a whole, that code
included, is distributed under the AGPL.

The license covers this repository's code. Realm of the Mad God's art, sounds, names and game data
belong to their owners and aren't licensed by it.
