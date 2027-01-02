# Trying a change in the game

Only ever against an isolated stack, and only what the unit tests and builds can't show, in one run.
Search this file for the thing you're testing (a boss, a flag, a window) before you start.

- [Test stacks](#test-stacks), [the bot](#the-bot), [the client's flags](#the-clients-scripted-flags)
- [Scripting a run](#scripting-a-run), [test characters and data](#test-characters-and-data)
- [Fights and dungeons](#fights-and-dungeons), [other features](#other-features)
- [The browser and phones](#the-browser-and-phones), [timing and frame rates](#timing-and-frame-rates)

## Test stacks

```
python tools\testclient\iso_stack.py --slot 1 start --data-from <main checkout>\source\Redis\data
cargo run -p bsk-bot -- --account http://127.0.0.1:8082 --credentials <main>\test-account.local.txt --seconds 60
cargo run -p bsk-bot -- --account http://127.0.0.1:8095/api --gateway ws://127.0.0.1:8095/ws --credentials ...
python tools\testclient\iso_stack.py --slot 1 stop
```

`start` builds App and WorldServer into `build/iso<N>` and runs them on Redis 6380+N, account server
8081+N and world 2052+N. Tester (account 1) becomes an admin, and every character is level 20 with a
Lil' Oryx.

| Flag | What |
|---|---|
| `--slot N` | A stack of its own: take a free one if another session holds yours |
| `--data-from <folder>` | Where the Redis data is copied from, on the slot's first start. Needed in a worktree, or the stack starts empty |
| `--fresh-data` | Copies it again (changes made to the test copy are lost) |
| `--no-build` | Runs that slot's own last build, not what another slot, `dotnet build` or `dotnet test` built |
| `--no-max` | Leaves characters as they are, for First Steps and the early game |
| `--map-event none\|Christmas` | The everyday or the snowed-in maps, whatever the date |
| `--rolling` | Behind the world proxy; then `rolling_restart.py --iso N deploy` |
| `--paypal <url>` | The gold store against the stand-in (docs/website.md) |

- **Wait before starting a client:** until the world port listens and `/char/list` has a `<Server>`, about
  10 s after `start` returns. Before that the client stops at the server list or hangs at sign-in.
- **`no account 1 in this stack's data`:** no data was copied, or (with `bind: No such file or directory` in
  `redis.out`) Windows has reserved the port: `netsh interface ipv4 show excludedportrange protocol=tcp`,
  and take a slot past the range (the account port, 8081+N, can be hit too).
- **`SocketException (10048)` in `ws.out`:** the port is taken, perhaps by another program's outgoing
  connection. Take the next slot.
- **"The connection dropped" again and again,** with `!AcquireLock(acc)` in `ws.out`: two clients are signed
  in to one account. Run them one after another, or move to a slot far from the low ones.
- **Start stacks one at a time** when they build: two builds at once fail over the same files in `obj`.
- **Logs:** `build/iso<N>/ws/ws.out` and `build/iso<N>/ws/logs/`.
- **Git Bash:** `MSYS_NO_PATHCONV=1` before any slash command, and `C:/Users/...` paths for
  `--credentials` and `--shot`: a `/c/Users/...` one stays on the sign-in screen or saves nothing.

## The bot

`bsk-bot` logs in, joins the Nexus with the first living character, follows Reconnects, logs the ping and
the gaps between ticks every 10 s, and exits non-zero if disconnected.

| Flag | What |
|---|---|
| `--char <id>` / `--char new` | Pick a character, or make one of `--class <name or 0x type>` (names work only for the first classes, the Bard and the Vaelith), with `--skin <0x type>` the account owns, `--hard` for Hard Mode |
| `--say "/god;;/arena"` | Lines split by `;;`, 3 s apart, after each join. The first can be lost: start with a harmless one |
| `--fight` | Play like a player: circle the nearest enemy, shoot, use the ability, avoid hurting ground. `--view <tiles>` for its sight |
| `--wander <tiles>` | Walk a circle, for load tests |
| `--enter "<portal id>;;<portal id>"` | Take the first portal with each id, once each, when it comes into sight. For one that isn't near the spawn: `--say "hi;;/spawn Realm Portal"` |
| `--shots` | Log every enemy volley. Thrown bombs show only as `Aoe` in the counts at the end |
| `--vault "<moves>"` | Below |
| `--arena-vote "5;0"` | Vote at each Arena break (1-5 a combine pick, 0 Next) |
| `--visit-answer yes\|no\|wait`, `--ping "1;3"` | Answer `/visit`; ping those kinds and log every `PingShow` |
| `--death-fame`, `--linger` | Log the Records' Death fame every 3 s; stay as a ghost on dying |

- **`--vault` moves**, split by `;`: `put <inv> <chest>`, `take <chest> <inv>`, `hardput`, `hardtake`,
  `movechest <n> <1 Hard Mode, 0 garden>`, `rewardtake <chest> <inv>` and `rewardput <inv> <chest>` (the reward chest;
  `<inv>` counts the four equipment slots, so the bag starts at 4, and Tester, an admin, isn't refused a wrong slot), `swap <inv> <inv>`, `use <inv>`, `usechest <chest>` (used where it lies), `upgrade`, `buychest [gold]`,
  `goto x y`, `wait <s>`. `swap` (254 and 255 are the potion stacks) and `use` work in any world. Item moves
  log `InvResult` (0 done, 1 refused), `use` only when refused, `upgrade` and `buychest` a `BuyResult`. The
  chests are out of sight of the vault's spawn: start with `wait 5;goto 47 62;goto 47 50;goto 47 40`, or for
  the Hard Mode court `goto 47 62;goto 47 54;goto 72 54` and, for the reward chest, `goto 86 54`
  (whole tiles only).
- **Quests and community goals** through `--say`: `!quests` lists them, `!quest <n>` claims one, `!bonus <daily|weekly|monthly>`,
  `!goal <tier> [run]` (254 for all), `!vault` lists the reward chest.
- **The Marketplace** through `--say`: `!browse`, `!buy <id>`, `!takeback <id>`, `!collect`,
  `!sellvault <chest> <slot> <price>`; `/sell` lists from the inventory.
- **To fight with a given item**, write it into the character's `items` while it's offline: `/give` drops a
  bag the bot doesn't open.
- Every class gets `ServerPlayerShoot`s, so their count doesn't show a power's own shots.

## The client's scripted flags

Desktop only. `client-rs/app/src/args.rs` lists them all.

| Flag | What |
|---|---|
| `--credentials <file>` | Sign in with the file's `email:` and `password:` and play the first character; never saved |
| `--stay` | With `--credentials`: stop at the character list |
| `--screen <name>` | With both: `home`, `account`, `discord`, `discord-code`, `sprites`, `sprites-mine`, `sprites-review` (an admin), `sprites-item:<id>`, `class:0x<type>`, `replay:<account>:<char>`, `replay:s:<n>`, `legends:<tab>` (`week`, `month`, `all`, `recent`, `saved`) |
| `--replay <file>` | Play a saved death replay (`.bskreplay`), signed in or not |
| `--no-update` | Don't look for updates |
| `--bench` | No vsync or cap, and every 2 s the frame rate, slowest frame, CPU time by section and draws in the log (a release build) |
| `--shot <png> --shot-after <seconds>` | Save one frame, then quit |
| `--size WxH` | Open at this size (physical pixels) |
| `--touch`, `--safe l,t,r,b` | Play by touch (the phone layout needs a window under 560 pixels tall at 100% scaling); keep those edges clear (`52,0,16,21`: an iPhone sideways) |
| `--fingers "down@ms:id:x,y;move@ms:id:x,y;up@ms:id:x,y"` | With `--touch`, at the `--shot` picture's pixels |
| `--look off\|glow\|vivid\|all`, `--brightness <percent>`, `--lang <code>` | For this run only |
| `--walk-to x,y[;x,y...]` | Walk to world positions in turn; with `--say`, once every line has gone and a world has been changed |
| `--hold <key>:<ms>` | Hold a key; repeat the flag for more, in turn: `w a s d q e r o z 0`-`8 space hp mp`, `f` fires toward `--aim`, `i` toggles autofire, `-` waits |
| `--cast <ms>` | Use the ability that often while the `--hold` script runs |
| `--aim <degrees>` / `--aim auto` | Where `f` fires; `auto` sends `/autoaim` (an admin's) |
| `--mouse x,y` | Put the mouse there and ignore the real one |
| `--mouse-script "down@ms:x,y;up@ms:x,y;right@ms:x,y"` | Mouse steps from the first world joined (also `move`, `middle`, `mdown`, `mup`); with `--stay`, on the character list, the main menu or a class's page |
| `--say <text>` | Lines split by `;;`, each once another world is joined or 3 s after the last |
| `--track <text>` | Open the Track window with that in its search (closed again by its X; the box stays under it) |
| `--npc <class>` | Open that NPC's window in the game: `GuildBoard`, `PotionStorage`, `KeyPetStorage` and `Vault` (both in a vault), `ScryingGlass`, `CommunityGoals`, `Enchanter`, `PetPen`, `MarketNPC:<tab>` (`browse`, `wanted`, `sell`, `mine`, `offers`, `box`, `history`), `Forge:<tab>` (`shards`, `sell`, `realmforge`) |
| `--champions <board>`, `--chat <channel>[:text]` | The Champions board; the chat box on `all`, `local`, `guild` or `party` |
| `--quests <tab>` | `daily`, `weekly`, `monthly`, `login`, `achievements`, `first`, `customize` |
| `--pass <tab>` | `rewards`, `earn`, `looks`, `pets`, `perks`, `next`. A season's opening covers it the first time |
| `--options <tab>` | `controls`, `gameplay`, `graphics`, `visuals`, `crosshair`, `sound`, `touch`, `language` |
| `--effect <type>` | Show that `ShowEffect` on you again and again (40 a boss's arrival, 101 and up `relic::look`, 133-138 the ward's, 140-148 the halos', 2xx and 3xx the items' and bosses' looks in `particles/`) |
| `--type <text>` | Type into an NPC's prompt (and Enter), the guild board being edited, the search of the forge, vault or Key & Pet Storage, the Marketplace's Sell price, or the Scrying Glass's chat |
| `--display-of <text>` | Open on the display that window is on (Windows; by default Visual Studio Code's) |

`python tools/testclient/film.py <prefix> <seconds,...> <client flags>` runs the debug client (build it
first) and saves its own window at each of those seconds after it joins, for a whole fight in one run
(`--shot` saves one frame).

- **The owner's settings are shared** by every run (`%APPDATA%\betterSkillys-rs\settings.txt`), and what a
  test changes there is saved for their own game. Set `APPDATA` (`CLIENT_APPDATA` for `film.py`) to a
  scratch folder to keep off them. A run without `--credentials` signs in with the owner's saved login:
  don't share those shots.
- **Focus:** only runs with `--shot`, `--hold`, `--mouse-script` or `--fingers` open without taking it: add
  `--hold -:100` to any other, or it takes the owner's keyboard.
- **Logs:** `RUST_LOG=info,betterskillys=debug` logs every chat line, `sent: {...}` names each message
  sent, and `music:` and `sound:` what played.
- **What a language lacks:** `BSK_UNTRANSLATED=<file>` with `--lang` writes each line no table has there.
- **An unknown flag** leaves the run on the main menu, with nothing in the log.
- **An update's hand-over** without publishing one: `--resume --account <url> --no-update --shot ...` with one line
  of JSON (`update::Resume`; `game` null for the menu) on its input.
- **No server is needed** for the menus (`--account http://127.0.0.1:1 --shot ...`) or a replay (start
  `--shot-after` at 20 or later).
- **Run a worktree's client from the worktree's root:** its XML and art come from the checkout it's started
  in (the log's `assets:` line).

## Scripting a run

- **Clocks:** `--shot-after` counts from the start of the program, `--hold` and `--mouse-script` from the
  first world joined, or the end of `--walk-to`, and a debug build can load for 18 s. Keep a leading
  `--hold -:<ms>` short (3000) and `--shot-after` late. Runs drift by a second or two: time a shot from the
  chat lines in an earlier run's log.
- **Window size** differs with the display's scaling, even with `--size`: read `--mouse` positions off a
  first `--shot` of that run's size. A black shot may be 1x1 pixels: leave 5 s between runs and take it
  again.
- **`/god` is a toggle**, lost at every world change, and shots pass through you under it: leave it off to
  test being hit.
- **`/autoaim` is a toggle too, and the account keeps it** until the stack restarts: a second run with
  `--aim auto` turns it off. Look for "Auto-aim on" in the log, or start `--say` with `/autoaim` when the
  last run left it on.
- **Shooting:** the Nexus lets nobody shoot. `--hold f` fires toward `--aim`, and with `auto` sends nothing
  while auto-aim is off or no enemy is near; `--hold i:100` fires at `--mouse`. The Training Dummy: `--say
  "/vault;;/tq Training Dummy" --aim auto --hold -:6000 --hold f:40000`. Standing on it every shot hits, so
  a shot's pattern shows only cast into the open.
- **Your pet fights too** and hides you: say `/removepet` before measuring damage or mana (it heals about
  12 MP a second) or taking a picture of a skin. Clearing `petId` doesn't take it away.
- **Abilities:** `--hold space:<ms>` doesn't always send one, and it's one cast however long it's held: look
  for `UseItem` under `sent:`. The server refuses inside a halo's, ward's, wings' or turret's cooldown
  without a word, across item swaps too. Test an ability's logic in a unit test, and its look with
  `--effect` (which overlaps itself: judge how heavy it is from a real cast). One that lands at the mouse can be
  out of its own reach of you: at `--size 1280x720` 316 pixels off was past 6.5 tiles. To use an inventory item, put
  it in slot 2 and `--hold 2:100`: the owner's settings leave slot 1 unbound.
- **`/smite <radius> <damage>`** hits everything in its radius, a boss's shields and parts included, but not
  breakable objects or `Static` things. One big enough to cross two marks at once skips the phase between,
  a boss's dying words included. Bosses may come Epic or Legendary with more health: go by a share of it.
- **`/tq <object id>`** takes an id, not a shown name, goes to the nearest, finds characters, not scenery,
  and can be used every 10 s (a sooner one is refused, though it still says "Teleported"). `/tppos x y`
  takes whole numbers on ground that can be stood on, or does nothing: follow it with `/pos`.
- **`/spawn <id>`** takes an object id or part of one. `/spawn
  {"spawns":[{"name":"..","hp":5000000,"x":[..], "y":[..]}]}` places several, or gives health; the server
  drops a line past 512 characters. `/killall <part of an id>` says how many it killed; outside your vault
  it's for admins. Pad `--say` with `/nothing` to wait 3 s.
- **`/empower <name> [health %]`** raises a boss as a relic does. Spawned Empowered bosses have no soul
  attacks. Raise one in a vault: with its helpers still standing its fight begins as if new.
- **Health and mana:** `/hp <n>` (10000 at most) raises your most health without healing, so
  a big one leaves you at low health; `/mp <n>` lowers your most mana,
  applied at the next recalculation.
- **Attack pictures** are up for 150 ms: take frames 0.09 s apart. For a sprite's look alone, render the
  sheet with an outline (`outlined` in `tools/crucible/forge.py`).
- **A monster that isn't drawn** shows only its shadow and health bar, with nothing in the log: its picture is
  past the end of its sheet, or the sheet isn't in the manifest.
- **The camera's angle is saved** (`cameraAngle` in `settings.txt`; players start at 315 degrees). Models show
  their backs from the other side; sprites never do.

## Test characters and data

`test-account.local.txt` in the main checkout is Tester (account 1), an admin with two characters, both
slots full. Never change Meapy's (account 2) or its characters.

- **Binary values** go in whole, through `redis-cli -x` (the last argument from stdin) or a socket from
  Python. A quoted `"\x01"` argument doesn't match, and reading with `--raw` and writing back shifts every
  slot, as Windows turns each 0x0A byte into CR LF. `-x` stops at a 0x1A byte, an end of file there: a
  bow's 0xA1A left `items` empty, so use the socket for those. The old Redis takes one field per `hset`.
  Edit a character only while it's offline, or its next save puts it back.
- **Items:** `items` is 28 little-endian ushorts (0xFFFF empty), slots 0-3 weapon, ability, armour, ring:
  `python -c "import sys,struct; sys.stdout.buffer.write(b''.join(struct.pack('<H', i & 0xffff) for i in
  [0x5810, 0x581b] + [-1] * 26))" | redis-cli -p <port> -x hset char.1.<id> items`.
- **Item data** (imprints, corruption): `datas`, a JSON list, one `ItemData` or `null` a slot, such as
  `{"Imprints":[1,0,21,0],"Corruption":[2,0,0,0]}`. The Enchanter picks only Enthroned gear.
- **Another character:** take the others out of the living set, and put them back after:
  `printf '\x01\x00\x00\x00' | redis-cli -p <port> -x srem alive.1` (`sadd`). Check the class in the first
  shot: `--credentials` has played Tester's character 2.
- **Another class:** `hset char.1.<id> charType <decimal>` and that class's gear, or raise
  `maxCharSlot` on the account and use `bsk-bot --char new --class`. An item in a slot its class can't hold
  moves to the inventory as the character loads.
- **A skin** must be in the account's `skins` (2-byte little-endian types), or it's reset at sign-in:
  `printf '\x14\xe2' | redis-cli -p <port> -x hset account.1 skins`, then `hset char.1.<id> skin 57876`.
  `/passadmin look <aura> [skin]` shows a pass's.
- **An ordinary account:** admins skip the rate, slot and bullet checks, their climbs and kills don't count on
  boards. Register one with `/account/register` (`guid`, `newGuid`, `newPassword`, `name`). Only 5 an hour
  from one address, until the account server restarts; from 127.0.0.1, another `X-Forwarded-For` counts
  apart. To make one an admin: `admin` 0x01 and `rank` 6.
- **First Steps:** `start --no-max` and a guest. For the Sprite World of their own: `bsk-bot --char new`,
  `/level 20` (which does the first steps), `/questadmin step` three times, `/guide go`. `step` finishes the
  current one, `reset` starts them again.

## Fights and dungeons

**In a vault:** `/vault`, `/god`, `/spawn <boss>` and its helpers a step away, then `/smite` lines through its
phases. A spawned monster stays there across runs. The bot may fight the Training Dummy instead (it has the
most health of anything), and Tester's Mechanic turrets and pet kill what you spawn within seconds. Say
`/god` after `/vault`: a spawned god kills a character in seconds, for good, and the next run plays another
one, of another class. Septavius comes in invulnerable, so try what needs a hit on a Cube God.

**Commands that jump ahead** can hide a phase that never ends: let phases end by themselves once.

| Place | How |
|---|---|
| Realm 2 | `/realm` or `/godlands`. `/realm2 next <land> [empowered]`, then `/realm2 last` to stand by its arena; hold `d` 2.5 s, `w` 1.3 s to walk in. It closes after 11 lands: test at most 10 a run. `/realm2 camp <name>` stops at the camp's edge. `/realmevent ... here` does nothing there. `/killall <id>` is a real death from any distance, so it opens portals and sealed waystones (`/killall R2 Iron Marshal`): good for trying `/track` |
| Classic realms | `/realm classic` (admins only) |
| The Arena | Its portal is north-west of the spawn: `--walk-to "62.5,56;62.5,40;52,40;36,40;34.5,31.5"`, or `/arena`. Monsters come 60 s in. `/arenatest wave <n>;;GO` for a wave, `stage <name>` before the game starts (the shift takes 6.5 s), `probe 70 <names, by commas>` for fights (then read `ArenaProbe:` in the logs, about 25 s a boss). Players arrive outside the walls: `--walk-to 62.5,66.5` sees the middle, which the bot (and its `--shots`) doesn't |
| The Crucible | `/crucible;;/god;;/crucible floor 6;;/nothing;;/nothing;;/smite 40 140000`: the champion comes about 8 s after `floor` and can't be hurt for 3 s. A whole climb: `/crucible;;/god;;GO;;/crucible up` and a `/smite 60 9999999` every line. An admin's climb never counts: for the leaderboard, build with `CrucibleWorld.Begin` leaving `_staff` alone |
| The Duat | Below |
| Lair of Draconis | `/dungeon Lair of Draconis`, `/god`, `/lod` twice while the Altar speaks, `/lod pyyr` (counts it slain), `/lod fight limoz`, `/lod go`, `/lod hp 0.9` wakes the dragon. Smite shards and shields with a few thousand: a second big one takes the dragon too |
| Ice Tomb | In the tomb, `/spawn` the (Elder) Court Heart, which turns the floor, and any of the three. The real way in: `/tq` each seal, `/smite 40 300000` twice 6 s apart, then `/tq Court Gate`; the hall rises only with somebody at the Sealed Door, and `/tq Court Heart` works some 15 s later |
| Tomb | `/tq Inactive Sarcophagus`, `/smite 15 99999` (its priests), `/smite 6 99999` once it opens, three times. Logs `[Tomb <id>]` |
| Elder Tomb | `/killall Elder` kills all three gods and their sarcophagi; the anchor goes with them (`/tq Elder Tomb Boss Anchor` finds none). Then `/empower Elder Tomb Attacker`: the hall is up in 8 s, the god there in about 20 |
| Lost Halls | `/killall LH Pot 3` (and 4, 5) breaks flame pots; `/tq LH Agonized Titan`, who fights 50 s after the third. `/tq LH Marble Defender`, and only once he is dead `/tq LH Marble Colossus`. Logs `[Halls <id>]`, each phase named |
| Cultist Hideout | `/tq LH Malus` starts it (in the Elder one each id starts with `Elder `, or nothing happens); each smite stops at the round's mark. Logs `[Hideout <id>]` |
| The Void | `/dungeon The Void`: the Entity rises 33 s in. `/smite 40 30000` every 3 s takes it to its death in about 5 minutes. Logs `[Void <id>]` |
| The Nest | `/nest` gives its spots, `/nest lab` opens the laboratory, `/nest seals` breaks the seals. Logs `[Nest <id>]` |
| Candyland | `/killall Unicorn` and the other kin call bosses quickly. Logs `[Candyland <id>]` |
| Cursed Library | `/tq Library Corruption Trigger` again and again presses every switch in turn; `/tq Library Avalon the Archivist`. Logs `[Cursed Library <id>]` |
| Docks, Theatre | Log `[Docks <id>]` and `[Theatre <id>]`. Not every Theatre has an Oryx Puppet: `/spawn` one in a vault |
| Parasite Chambers | `/spawn pD Boss` then `/spawn pD Barrel` on the bot, which touches the barrel; it wakes the boss and breaks each new shield. For the real room, pin `seed` in `ParasiteWorld` to one from a log (`[Parasite <id>] seed`) while testing: its barrels stand 3 tiles to each side of the boss and 6 below, and `/tppos` a tile below one rolls it into the wall beside the boss |
| Son of Arachna | Smiting it also breaks her egg sacs, which moves her fight on; `/tppos 27 45` stands by her |
| Horrific Creation | Hurt only as a pet, by its leap into a green vat: a smite "hits" it for nothing |
| Black Between | `/spawn the black between portal` |
| Monsters that turn into others (`BecomeSome`) | `/spawn 10 <monster>` in a vault, then `/killall <new monster>` 3 s later says how many did |
| Any other dungeon | `/dungeon <name>`. Random layouts differ each run: reach a room with `/tq <an object in it>`, which says "There is no ..." when the run didn't pick it |

**The Duat** (`/dungeon The Duat`, or `/spawn the duat portal` anywhere):

- The opening crawl can't be skipped the first time in: pad `--say` with `/duat` lines for about 21 s.
- `/duat` shows the run; `dais` and `keeper` move you there (building the way at once), `show` builds the
  whole map, `next <part of a keeper's name>` picks the next keeper, `skip` ends Kheperu's phase (it works
  from about 22 s after his show of force begins, and not during it), `phase <part of a state's name>` puts
  him in one, `pass` and `fail` end a trial. After `skip`, two `/duat` lines before `/duat keeper`.
- The map builds as someone walks it, and there's no ground beside its winding ways: give `--walk-to` a point
  every few squares from `DuatLayout.cs`, once the `--say` lines are over.
- Without `/god` a test character dies before a keeper. To take a trial's hits, say it again after
  `/duat keeper`.
- **One keeper alone is quicker:** after the crawl, `/duat show`, `/tppos` to its platform (Forge 42 50,
  Hall of Weighing 160 48, Nebula Shoals 150 154, Orrery 52 158, Broken Wall 104 24) and `/spawn <keeper>`.
  The Weigher's and Hour Keeper's marks are shares of a small health: `/smite 12 15000` crosses one at a
  time. While the Weigher can't be hurt, `/tq` onto a feather or heart, then onto the Weigher.
- His finale: `/duat phase rebirth`, after "You know this face..." (some 24 s into his show of force; sooner it
  does nothing or leaves the show's floor behind), then `skip` twice (15%, then his end); the run's end follows
  some 24 s later. Judge the
  looks with `--effect 309` and `310`.
- A client here answers a teleport before the server's next tick, so a check that reads where the server just
  sent someone passes here and fails across the internet (`DuatConductor.Send`).

**Dying on a test stack:** a `/spawn`ed monster's kill leaves only a gravestone, with no death record or
replay. For a real one, `start --no-max` (else entering a world heals the
character), set `hp` 1 on it in Redis, with no healing pet or ring, and `--fight --say "/godlands"`; or
`/kill <name> <killer>` from a second admin. For a saved death, put an amulet that resurrects in slot 3 (such
as 0xD0ED) and say `/vault;;/position;;/position;;/position;;/kill Tester Oryx`: a `/kill` straight after
joining leaves an empty replay. The amulet is used up each time.

## Other features

- **The Lantern Company:** `/company here` brings the realm's party to you for 20 s, `/company status` says
  where each is. They shoot only what a player has hit, so use `--fight`. `/help` in the realm has a
  minute's cooldown for the whole party. In the guides' Elder Sprite World,
  `/tq Elder Limon the Sprite God Remains` finds the remains (to get there: `start --no-max`,
  `bsk-bot --char new` without `--fight`, `/gear`, `/level 20`, `/questadmin step` four times, `/guide go`);
  `/smite` does nothing to him while he rises (about 20 s). Try such a fight with a player who never shoots
  too: a kill nobody had a hand in counts for no quest.
- **Quests and the pass:** `/questadmin time <hours>`, `add <event> [n] [flags]`, `done`, `reset`, `step`;
  on a Hard Mode character `done` and `step` count as its own doing, with `others` as another character's;
  `/passadmin xp <n>`, `tier <n>`, `gilded`, `reset [all]`, `time <hours>`, `look <aura> [skin]`,
  `petfx <id>`. `time` moves the clock for the whole server until it restarts.
- **Shiny items:** `/shiny weapon` (or `ability`, `armor`, `ring`, a slot 1-16) rolls the one there,
  `/shiny off` undoes it. For drops, set `shinyChance` to 1 in `build/iso<N>/ws/wServer.json`, start with
  `--no-build`, and kill `/spawn 8 Arachna the Spider Queen` in a vault.
- **The Divine Forge** forges only for someone at it: add `--say "/forge"` to `--npc Forge`. Tester has nothing
  to forge with: set `fame` and `forgeShards` (24 little-endian int32s: 8 shards, Realmstone, 15 cores).
- **The Marketplace:** the copied data has no listings: put some into `market`, `market.offer`,
  `market.order`, `market.prices` (`MarketStore.Deals.cs`), then `incr market.version`. The window takes no
  scripted mouse: check its clicks in `market.rs`'s tests.
- **The "how did you find us" card** comes once an account: `HDEL poll.foundUs <account>`,
  `DEL poll.foundUs.asked.<account>`, then enter the Nexus.
- **Bots logging in at the same moment:** now and then one joins but never gets a tick (its log says
  `0 ticks`): run it again.
- **Two players** (a card, the Scrying Glass): register a second account for the bot. The glass's big view
  takes clicks about 5 s after joining.
- **The XP ducks:** `/smite 13 999999` from the spawn kills the nearer ones, `/smite 60 1` counts those alive.
- **Filming skins:** guest accounts with a character in each (`--skin`) and a bot apiece, shooting at a
  spawned Pirate with millions of health (a Sheep isn't an enemy).
- **The Bard's lute** without a client: `LUTE_DEMO=<absolute .wav> cargo test -p bsk-client lute::tests::demo
  -- --ignored`. `--effect 277` plays over itself. Measure a sample's pitch: file names can be wrong.
- **A replay's hits against their shots:** `BSK_REPLAY=<file> cargo test -p bsk-client
  lines_up_a_saved_replay -- --ignored --nocapture`.
- **Website screenshots:** on the test account `GuildBoard` is empty, and `ChampionsBoard` shows real players'
  names from the copied data: leave it out or rename them first. Take them at `--size 1600x900 --shot-after 14`.

## The browser and phones

- **Serve a web build with the gateway**, not `http.server`, which drops some of the hundreds of downloads:
  `cargo run -p bsk-gateway -- --web build/client-rs/web --account http://127.0.0.1:8082 --allow
  127.0.0.1:2053`. `.claude/launch.json` has `client-rs-web`, one on 8095 for slot 1.
- **The staff dashboard** (`build_site.py`'s site with the stack's account server) signs in and says at once that the
  session ended: its cookie is `Secure`, and the built-in browser pane doesn't keep it over http. Serve the site
  through a small proxy that passes `/api/` on and takes `secure` off `Set-Cookie`.
- **Caching** can't be tried in the built-in browser pane on a local address: it keeps nothing there, so a refresh
  fetches every file again. Use a headless Edge or Chrome with a `--user-data-dir` of its own, or the live site.
- **The built-in browser pane** draws about two frames a second in the background: wait a second between
  steps. It leaves `code` empty for some keys and can't go fullscreen. Dispatch `KeyboardEvent`s (with
  `code`, Control first) and `ClipboardEvent`s on the canvas.
- **Touch there:** the mobile preset's clicks still arrive as the mouse. Dispatch `PointerEvent`s with
  `pointerType: "touch"` and a `pointerId`; a `pointermove` needs `button: -1` and `coalescedEvents:
  [itself]`, or the finger never moves. On the desktop, `--touch --fingers` does it in a world, not on the
  menus. A phone held sideways is about 844x390 CSS pixels: `--size 1319x610` on a 125% display. A minimap
  drag saves the turned view in the owner's settings.
- **A whole phone, emulated:** a headless Edge over the DevTools protocol (`--user-data-dir` a full path):
  `Emulation.setDeviceMetricsOverride` (844x390, scale 3, mobile), `setTouchEmulationEnabled`,
  `Input.dispatchTouchEvent` (`touchEnd` lifts the points it lists). Before the page loads, delete
  `ResizeObserverEntry.prototype.devicePixelContentBoxSize`, and for an iPhone `navigator.vibrate` and the
  fullscreen API. Wait for `window.bskReady` and for `#loader` to go before the first tap. No keyboard opens:
  once `document.activeElement` is the page's `input`, make the metrics about 210 pixels less tall, as
  Android's does, and check it keeps the focus (type with `Input.insertText`).
- **An exception thrown in a frame stops the game** with the picture still up: count animation frames after
  each step rather than trust a screenshot.

## Timing and frame rates

- **Two builds:** run old and new in turn with nothing compiling, and give the old client the old assets
  (`git archive HEAD assets client-rs/Cargo.toml` unpacked somewhere, started from there). Compare the
  section you changed and `tri verts`, not only fps, which swings by a third. After `pointer shown` in the
  log, drop the rest: a mouse came into the window.
- **A hitch in the Arena:** its rounds are random, so in throwaway copies seed `DoomedBattleArena._planner`
  and set `count` in `SpawnWave`, then read the "slowest frame" with
  `--bench --say "/arena;;/arenatest wave 11;;/god;;GO"`.
- **The browser:** a headless Edge (`--disable-frame-rate-limit --disable-gpu-vsync`), wrapping
  `requestAnimationFrame` before the page loads. `window.bskLogin` stops at the character list: click a card.
  For a small change, switch it on and off every 128 frames in a throwaway build and compare neighbouring
  stretches. What costs there is the bytes sent each frame, not draw calls. Try WebGL2 too, with
  `navigator.gpu` hidden.
- **The server:** slow ticks (over 200 ms) and message passes (over 100 ms) are logged, busy worlds log "Tick
  stats" every 30 s (`TickProfile.cs`), and GC pauses over 50 ms log "GC pause" (`GcPauseLog.cs`).
