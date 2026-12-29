# Server development

C# on .NET 8, based on TK-Reborn. Read [../AGENTS.md](../AGENTS.md) first, above all: **ask
before restarting the live servers**. `betterSkillys.sln` holds:

| Project | What it is | Config |
|---|---|---|
| `App` | Account server (ASP.NET): login, characters, server list, web endpoints in `Controllers/` | `App/server.json` (Redis, port 8080) |
| `WorldServer` | The game: worlds, players, monsters, commands, networking | `WorldServer/wServer.json` (Redis, port 2051, public address, realm settings) |
| `Shared` | Game data (`resources/`), the Redis layer (`database/`), rules with no game code (`quests/`, `pass/`, `crucible/`) | |
| `Tests` | xUnit tests, mostly one file per feature (`<Feature>Tests.cs`) | |
| `Redis` | Bundled Redis 3.2 for Windows, `redis.local.conf` | |

## Build and test

```
dotnet build source\betterSkillys.sln -c Debug
dotnet build source\WorldServer\WorldServer.csproj -c Debug -o build\wscheck   # just to check it compiles
dotnet test source\Tests                                                         # -m:1 if MSBuild's node crashes
```

- `Optimize` is on for `WorldServer` and `Shared` in Debug too.
- **A test that needs the game's files** takes `GameFiles.Resources`, read once for all of them (one that
  changes them reads its own). Half a minute: with builds running beside it, a test's own Redis may
  not start in time and a dozen fail together; run it again alone before believing them.
- **The private part** (`Directory.Build.targets`): C# from a private repository, compiled in when
  `do-damage-private` is beside the main checkout (worktrees find it too), in `private/`, or where
  `BSK_PRIVATE` says; `BSK_PRIVATE=none` builds without it, as pull requests' checks do. Changing a
  hook in `Player.Watch.cs` or `Watching.cs`, or what they're given, needs both to build. Don't
  describe what it does in this public repository: its README does.
- **Right after a stack starts**, the account server lists no world server for some seconds, then the
  first to join can wait seconds for their first tick. Wait until `/char/list` has a `<Server>`, and
  a little longer, before timing anything. New accounts are few an hour from one address
  (`RegisterLimit`), until the account server restarts.
- **Trying a change in game:** `tools/testclient/iso_stack.py start` builds App and WorldServer
  into `build/iso`, on Redis 6380 (a copy of `source/Redis/data`), account 8081 and world 2052;
  `--slot N` adds N, and in a worktree pass `--data-from <main checkout>\source\Redis\data` or it
  starts empty. Each slot has a build of its own: `--no-build` runs that slot's last one, not what
  another slot, `dotnet build` or `dotnet test` just built. Play with the Rust client's scripted flags or the bot (client-rs/AGENTS.md,
  "Testing against the servers"); `iso_stack.py stop` when done.
- **Content generators** (`tools/build_*.py`, named in the first line of what they write) take no
  arguments: `--help` runs them. Before changing one, rerun it as it is and check
  `git diff --ignore-cr-at-eol` shows nothing, then restore the files it touched (it writes LF,
  so git lists them changed). `build_resurrection.py` doesn't reproduce `Resurrection.xml` (hand
  edits since, and it moves type codes in `resurrection.json`): patch the XML in place.
  `build_resurrection.py --new` is safe: it only adds bosses, shots and items that aren't there yet.
- **Dying is no state change:** `OnStateExit` doesn't run when a monster dies, so a behaviour that
  paints the floor (`CrucibleFloor`) leaves it painted, hurting ground and all, unless it overrides
  `OnDeath` too (`GasFlood`). No test shows it: kill the boss mid-phase in a run and look at the floor.
- **Slow tests:** an `Assert.True(cond, $"...")` message is built every time, even when the check
  passes (a map drawing in one made a 40-seed test take minutes a seed). Build such messages only
  on failure: `if (!cond) Assert.Fail(...)`.
- **`dotnet test --no-build` that prints nothing** and exits 0 ran no tests: `Tests` isn't in
  `betterSkillys.sln`, so building that doesn't build it. Run `dotnet test source\Tests` once first.
- **Running the tests in parts at once** (`dotnet test --no-build --filter`): keep every class that
  uses `MarketRedis` in one process. Each picks a free port and lets go of it before its Redis
  takes it, so two processes can end up on one Redis and fail at random. A test with many blocking
  Redis calls at once needs `TaskCreationOptions.LongRunning`, or it holds the thread pool and
  other classes' calls time out.
- **Fire-and-forget writes in a Redis test** (`DbLegend.Insert`, `DbRecentDeaths.Insert`): a `Ping`
  after them overtakes them, so it doesn't show they're in. Wait for the data itself
  (`SpinWait.SpinUntil`, as `CharacterRevivalTests.Die`).
- **Floor shapes** (the Arena's stages, `ArenaStages`): `BSK_STAGE_DUMP=<folder> dotnet test Tests
  --filter ArenaSeason3` writes three draws of each stage as text (`.` floor, `~` lava, `P`
  pillar...) and `summary.txt`, each stage's share of standable floor where monsters spawn (the
  tests hold every draw to 45%, 40% in tier 3) and how much of the floor monsters reach while
  keeping off the lava (95%: shut seams trap them, `DoomedBattleArena.Lava.cs`): read it before a run in game, which shows only what's on screen. Every draw is
  turned, sized and counted by its seed, so a shape fine in one draw can break in another: the
  tests check 24 draws of each, and a failure names the `<stage>:<seed>` to dump.
- **A real death on a test stack:** a `/spawn`ed monster's kill is a "got rekt" (a gravestone, no
  death record, no replay). Set the character's health low on the copy
  (`redis-cli -p <port> hset char.1.<id> hp 1`) and send the bot to the Godlands
  (`--fight --say "/godlands"`): it dies within 30 s, unless its pet or ring heals it (a maxed test
  character standing there outlived three tries).
- **What a player may shoot or wear needs an ordinary account:** Tester is an admin, who may fire
  from any slot and skips the rate, bullet id and slot checks. Register another on the stack's
  account server (`/account/register`: `guid`, `newGuid`, `newPassword`, `name`). Swapping while
  firing is `--fight --say "/vault" --vault "wait 14;swap 0 4;swap 0 4"` (the Training Dummy is
  the target). Write a character's whole `items` with `-x` from a file rather than patching what
  `hget` gave: the Windows `redis-cli` turns each `0a` byte it prints into `0d0a`.
- **Gear with imprints or corruption on a test stack:** no command makes it. With the character
  offline, write its `datas` (a JSON list, one `ItemData` or `null` a slot:
  `{"Imprints":[1,0,21,0],"Corruption":[2,0,0,0]}`, imprint ids by colour, Offensive, Defensive,
  Misc, Apotheosis; corruption's damage, range, rate, stats) from a file with
  `redis-cli -p <port> -x hset char.<account>.<char> datas < file`. The Enchanter picks only
  Enthroned gear: a starter weapon shows its ring there but can't be picked.
- **Shiny items on a test stack:** `/shiny weapon` (or `ability`, `armor`, `ring`, a slot 1-16)
  rolls the one there, `/shiny off` undoes it. For real drops set `shinyChance` to 1 in
  `build/iso<N>/ws/wServer.json`, then `iso_stack.py --slot N start --no-build` (a build copies the
  repository's 0 back), and `/spawn 8 Arachna the Spider Queen` in a `/vault`: she drops untiered
  items at 20%. Whether shots are refused needs an ordinary account (above), or `hdel account.1
  admin` and `rank` 0 on the copy. The Arena's, the Duat's and the realms' loot all go through
  `ShinyDrops.Roll`; loot that builds its own bag must call it too.
- **`/empower` where the boss's helpers still stand** runs its Elder fight as if it had just
  started: in the Elder Inner Sanctum the Empowered Esben takes the crosses' path, since the
  generator is there. Raise a boss in a `/vault` to see what its real revival does (Esben's Risen
  cycle).
- **Monsters that turn into others (`BecomeSome`)** do it on their first tick, so a short walk
  through the dungeon may meet none. Count them in a vault instead: `/spawn 10 <monster>`, then
  `/killall <new monster>` 3 s later reports how many came (it works only in your vault).
- **The Duat** (`/dungeon The Duat`, or `/spawn the duat portal` anywhere, a vault say, as
  `/spawn the black between portal` puts down the Black Between's; players come through the
  portal the Mysterious One leaves when he fades). Inside it, `/duat`
  shows the run; `/duat next
  <part of a keeper's name>` picks the next keeper, `skip` ends Kheperu's boss phase (from his
  first one on, about 22 s after his show of force begins; in his finale, to Dawn at 15%, then to
  his end), `phase <part of a state's name>` puts him in that boss phase now or makes it his next
  (`phase rebirth` starts his finale as after the last keeper, so the run's own end follows: the
  Nexus portal, the anvil and the spoils come some 24 s after `skip` to 3%, "Come and find it."
  17 s after it, his swell 2.5 s after that and his pop 2.6 s later; with `/dungeon The Duat`,
  `/god`, nine `/duat` lines, `/duat dais`, eight more, `phase rebirth`, three, `skip`, three and `skip`, "Come and find it."
  comes about 100 s after the client starts, a second either way, so time a `--shot` of his end
  from that run's log, and judge the looks themselves with `--effect 309`). Say it after his last
  show-of-force line ("You know this
  face...", about 24 s after his first): said during the show, the show's painted floor and
  copies stay on the dais. His attacks within a phase are picked at random, so to shoot one,
  force it in a local build for that run and put it back. `keeper` and
  `dais` move you (building what's on the way at once; `show` builds the whole map), `pass` and
  `fail` end the keeper's trial. The opening crawl can't be skipped the first time in, so a
  scripted run waits about 21 s after arriving (pad `--say` with `/duat` lines, 3 s each) before
  it can do anything. After `/duat skip` in his first boss phase he unveils for about 4 s before
  calling the keeper: two `/duat` lines before `/duat keeper`, or it says "No keeper yet". The
  map builds only as someone walks it (a keeper's way and arena build themselves 10 s after he
  calls it, and 10 s after it arrives with nobody there everyone is brought): `--walk-to` starts once every
  `--say` line has gone, so say first (`/duat dais`, `/duat skip`), then walk. The ways wind and
  there is no ground beside them, so a straight `--walk-to` stalls at the first bend: give it a
  point every few squares along the way, from its squares in `DuatLayout.cs` (the way in starts at
  the Antechamber, 96,182, by the Threshold, 108,146, to the dais, 100,100). Without `/god` the
  test character dies in Kheperu's boss phase before reaching a keeper: to take a trial's hits,
  say `/god` from the start and again after `/duat keeper` (it toggles). On this PC a client
  answers a teleport before the server's next tick, so a check that reads where the server just
  sent someone passes here and fails across the internet: leave them out of such checks until
  they've arrived (`DuatConductor.Send`). To get through a keeper's objective by command: `/tq <object>` moves you onto the Weigher's
  feather or heart (carrying it) and then onto the Weigher, and `/smite <radius> <damage>` takes
  a keeper's health down (the Weigher's Judgements, the Hour Keeper's hours; 0 while it can't be
  hurt). Health is one player's share: the Hour Keeper alone has 72,000, so `/smite 12 15000`
  takes it just past its 80% mark, and a bigger hit crosses two marks at once, cutting the hour
  run back short. `/tq` waits 10 s between uses: one sooner is refused ("Too soon to teleport again!")
  though the command still says "Teleported to...", so put three `/duat` lines between them
  (`/duat keeper` has no wait). One keeper on its own is quicker: after the crawl, say
  `/duat show`, `/tppos` to its platform (Forge 42 50, Hall of Weighing 160 48, Nebula Shoals 150
  154, Orrery 52 158, Broken Wall 104 24) and `/spawn <keeper's name>`. It starts its trial once
  someone is on the platform (`KeeperAlone`), and puts its floor back when it dies or the
  player leaves. With eight `/duat` lines before them, the spawn's first line comes some 33 s
  after the client starts and the trial 1.5 s later: the Starwright's first casting 6 s into it
  (red-hot 2.2 s after, bursting 1.6 s later), the Warden's first chosen player about 6 s in, the
  Mirror's Ka Alone 18 s in (its third 9 s pattern, only while you stand off its line). Under `/god` nothing hurts you: the Mirror's hits on your reflection show
  numbers but take no health, so test those with `/god` said again after the spawn. The camera
  keeps the player low in the middle, so a reflection to their west is under the chat box:
  stand east of the line or use `--size 1920x1200`. Its banners (`DuatBanner`) show for 3 s, the
  title card 5 s, and scripted runs drift by a second or two: time a `--shot` for one from the
  chat lines in an earlier run's log (the title comes with his first show-of-force line).
- **Changed what drops?** `LootTablesTests` fails until `tools/loot_tables.json`, which the wiki's
  loot calculator reads, is written again: `BSK_WRITE_LOOT=1 dotnet test source/Tests --filter
  LootTables`, and commit it. After a change to the rules of `Loot.Handle`, change
  `website/wiki/loot.js` too and compare them: `tools/check_loot.js` says how at its top.
- **Random layouts:** `IceTombTests` with `BSK_LAYOUT_DUMP=<folder>` writes six Ice Tomb layouts
  as JSON; `python tools/ice_tomb/draw_layout.py <out.png> <folder>/seed0.json` draws one with the
  real tiles, quicker than walking them in game. The generator counts any wall-class object as
  wall, so a room sealed by breakable ones is cut out with what's inside it unless they're in the
  world's `<RandomLayout keep=>`, and a corridor may be joined on any side of the room, so leave
  floor between the breakable walls and the room's edge. The Manor and the Locker have generators
  of their own (`<RandomLayout generator="Manor"|"Locker" elder="1">`, `terrain/ManorLayout.cs`,
  `LockerLayout.cs`, rooms in `terrain/rooms/`): `ElderDungeonsTests.GeneratedLayoutsAreWhole`
  builds 40 of each (and of the Jungle, `generator="Jungle"`, `JungleLayout.cs`) and floods from the spawn (`Unreached`, with what to walk through: breakable
  shelves, the doors of the keys already reached, barrels, which break). With
  `BSK_LAYOUT_DUMP=<folder>` it writes the first six as JSON. Their Elder copies of grounds and
  walls come from `tools/make_elder.py` (`ROOM_SOURCES`), which can move sprites on the Elder
  sheet: the Elder breakable shelves in `ManorVault.xml` name theirs by hand, so check them after
  (compare the old sheet's sprites with the new one's). The wiki reads a generated dungeon's
  monsters from its fixed `.jm`, so keep a sample layout there, and finds a behaviour by the string
  in `.Init(E("..."))`: a local constant there hides the monster's fight and loot.
- **Porting Exalted Sanctum's behaviours:** its speeds aren't ours. It moves 5.55 x + 0.74 tiles
  a second for every movement; our `Follow`, `Wander`, `StayBack` and `Protect` move 5 x, and
  `Charge` and `Orbit` x (`EsWalk` and `EsTps` in `BehaviorDb.EsSpeeds.cs`). Their `Reproduce`
  spawns with players near, ours doesn't (use `Spawn`). The wiki reads one constant per
  declaration: write a boss's projectile constants one to a line. A boss with an Empowered form
  that gains projectiles needs them in `Resurrection.xml` too; don't rerun
  `tools/build_resurrection.py` for that: its output has moved on (community sprites, new relics).
  The Candyland (`CandylandWorld`) logs `[Candyland <id>]` lines (seed, each boss it calls, the
  Cupcake, the end). `/dungeon Candyland` then `/killall Unicorn` and the other kin call bosses
  quickly. Some of its glades' spots are in the shallow ponds (Candy Water is walkable).
  The Cursed Library (`CursedLibraryWorld`) logs `[Cursed Library <id>]` lines (seed, each switch
  pressed, Avalon's and the Phantom's deaths). `/tq` takes an object's id, not its name (`/tq
  Library Avalon the Archivist`), and goes to the nearest: `/tq Library Corruption Trigger` said
  again and again presses every switch in turn, as a pressed switch loses its trigger. A world's
  `Init` runs before the map's objects join (they wait in `PendingEntities` until the first tick):
  look there for what the map placed. The Tomb (`TombWorld`) logs `[Tomb <id>]` lines (seed and
  shape, each sarcophagus broken, the gods waking, the end): `/tq Inactive Sarcophagus`, `/smite
  15 99999` (its priests), then `/smite 6 99999` once it opens, three times, wakes the gods.
  The Docks (`DocksWorld`) log `[Docks <id>]` lines, Jon's, Bartholomew's and the crab's deaths
  among them. A monster reaches `World.LeaveWorld` already marked `Dead`: don't skip dead ones
  there. `/smite` hurts monsters only, not breakable objects (the Docks' barrels).
  The Theatre (`TheatreWorld`) logs `[Theatre <id>]` lines (seed, treasure rooms, the Puppet
  Master's and Oryx Puppets' deaths). Not every visit has an Oryx Puppet (`/tq Oryx Puppet` then
  says there is none): fight one in a `/vault` with `/spawn Oryx Puppet`. A smite that takes a
  boss from above its last mark straight to nothing skips its dying state (and its last words).
  The Nest (`NestWorld`) logs `[Nest <id>]` lines (seed, the Queen's phases, the flood and drain, the laboratory, the Beekeeper's phases); `/nest` gives
  its spots, `/nest lab` opens the laboratory and goes there, `/nest seals` breaks the seals.
  The ground under its seals (`EH Secret Floor`) is NoWalk, so a reach test walks it only with
  the seals broken. A floor object only protects from ground damage when its XML is `Static`:
  the server checks the tile's object and the Rust client only counts static ones.
- **The Lair of Draconis** (`/dungeon Lair of Draconis`): `/god`, `/lod` (twice, while the Altar speaks),
  `/lod pyyr` (counts it slain, for a later room), `/lod fight limoz`, `/lod go`, `/lod hp 0.9` wakes
  the dragon, and `/lod` alone says its health and phase. `/lod hp` also jumps past what ends a phase
  otherwise (shields, shards), so it hid that Limoz's first never ended: let such phases end by
  themselves once. Smite shards and shields with a few thousand, not 99999: a second smite takes the
  dragon with it. The stack's pet kills Feargus some 10 s into his last phase: with `/lod limoz` first,
  shoot the miasma within that.
- **Boss fights in the vault:** `/vault`, `/god`, `/spawn <boss>` and its helpers (by object id, or
  part of one: a display name that isn't, such as `Mushroom Berserker` for `GC Mushroom Charger
  Leader`, says "Unknown entity!"), then
  `/smite <radius> <damage>` lines (the bot's `--say`, 3 s apart) to push it through its phases;
  `/killall <name>` (vault only) reports how many are left. A boss a barrel must wake (the
  Parasite Chambers' Nightmare Colony): `/spawn pD Boss` then `/spawn pD Barrel` on the bot, which
  touches the barrel; it rolls into the boss, and comes back to break each new shield. `/smite`
  hits everything in its radius, a boss's shields and parts too: smiting the Son of Arachna also
  breaks her giant egg sacs, which moves her fight on; `/tppos 27 45` stands by her. A boss that's a
  quest (the Fountain Spirit) in a dungeon laid out anew: `/tq` takes you to her. A dungeon's
  boss may come Epic or Legendary, with two or three times the health: smite by a share of her
  health, not a number from an earlier run. The Horrific Creation can be hurt only as a pet (its leap landing in a green vat), so a smite "hits" it for nothing; spawn it by you (`/spawn Horrific Creation`) to watch it fight. `BehaviorDb.InitGameData` is there only while the
  behaviours load: in a tick, use `host.GameServer.Resources.GameData`. A monster that has left its world
  keeps its `World`: `LeaveWorld` only marks it `Dead`, so a check that something is gone must
  read `Dead` too (`FightShots.Gone`), or a phase waiting on it never ends.
- **Logs:** `build/live/<slot>/logs/wServer/<date>/info.txt` and `error.txt` (`build/iso<N>/` on a
  test stack), `App/bin/Debug/net8.0/logs/app/`; on the VPS
  `/opt/bsk/build/live/<slot>/logs/wServer/`, `/opt/bsk/app/logs/` and `journalctl -u bsk-world` /
  `-u 'bsk-gateway@*'`. Slow ticks (>200 ms) and message passes (>100 ms) are logged; every 30 s
  each busy world logs "Tick stats" (`core/worlds/TickProfile.cs`), and GC pauses over 50 ms log
  "GC pause" with where the time went (`core/GcPauseLog.cs`): measure with those. `python deploy\deploy.py --status` shows
  the VPS services and slots; Redis there is `redis-cli -p 6379`.
- **Deploying** comes with the next release (ask the owner first; ../AGENTS.md, Git): world
  servers roll (below), the account server restart pauses sign-ins for seconds, a new gateway
  takes a free slot. A message change ships with the client.

## Rolling deploys (world proxy)

- `tools/world_proxy.py` owns port 2051 and forwards each connection to slot a (12051) or b
  (22051) on 127.0.0.1; `tools/rolling_restart.py` builds the slots into `build/live/<slot>` and
  keeps `build/live/state.json`, which the proxy rereads.
- **Routing** is by the game id in the Hello: each slot has its own world id range
  (`serverSettings.worldIdBase`, 1000000 for a, 2000000 for b); the Nexus, negative and unknown ids
  and new logins go to the active slot. Don't hand out fixed positive world ids.
- **Hand-over:** the tool writes `drain.request` (minutes allowed) into the old slot's folder;
  `GameServer.DrainTick` moves its Nexus players at once, and `Client.Reconnect` turns trips to the
  Nexus or a realm into a keyless Reconnect the proxy sends to the new server (`HandsOver`). At the
  deadline the rest move, and empty, it stops. It writes `drain.status` and stops the market
  sweeper meanwhile.
- **Account locks:** `ConnectionManager` asks other world servers to sign the account out (Redis
  channel `Kick`) and waits up to 5 s for the old server to save and release it.
- **Scheduled restarts:** behind the proxy, `restartTime` writes `restart.request` and the proxy
  runs `rolling_restart.py deploy --reuse` (asked again every 30 minutes until draining). Without
  the proxy it kicks everyone 5 minutes after a warning and starts itself again (on Linux, systemd
  does).
- **Crashes:** if the active world server's process is gone and no restart or deploy is running,
  the proxy runs `rolling_restart.py up --no-build` after 5 s (at most once per 5 minutes). Code
  on socket threads (the `NetworkHandler` callbacks, `Client.Disconnect`) must never let an
  exception out: on a pool thread it ends the process without saving anyone. Touch a player's
  world state there only through `World.Post`.
- **Stuck worlds:** `core/WorldWatchdog.cs` notices a world thread whose loop hasn't come round
  for 60 s (`BSK_WATCHDOG_SECONDS`): it logs "World watchdog", writes `restart.request` (players on
  the stuck world move at once) and saves a heap dump to `build/live/dumps/` (Linux, `createdump`,
  the newest 2 kept, ~1.5 GB each); read one with `dotnet-dump analyze <file>` in WSL (`clrstack
  -all`, `syncblk`). `BSK_TEST_HANG_NEXUS=<seconds>` hangs each new server's Nexus that long after
  start-up, to try it on an isolated rolling stack; never set it on the VPS.
- **Realms carry over:** each Nexus realm keeps a snapshot in the Redis hash `realms`
  (`core/worlds/RealmSnapshots.cs`, `RealmManager.Snapshot.cs`) that a new server reopens;
  `/uptime` reads `worlds:upSince`. New realm state worth keeping goes in the snapshot; what it
  can't redo leaves the realm as it was rather than failing.
- **Failed starts:** `start_backend` records a new server as `starting` and stops it (SIGTERM, or
  Ctrl+Break on Windows) if it doesn't listen in time; a deploy stops a `starting` server a dead
  tool left. Never leave a world server running that the state doesn't list.
- **Client addresses:** the proxy (and the gateway) sends message 250 (`PROXY_INFO`) before the
  Hello; the world server takes it only as a connection's first message, behind the proxy.
- **Testing:** `iso_stack.py --slot N start --rolling`, then `rolling_restart.py --iso N deploy`
  (front 2052+N, slots 12052+N and 22052+N). Test world servers run as `dotnet WorldServer.dll`,
  never `WorldServer.exe`.

## How the world server works

- **Threads:** each world runs on a world thread (`core/worlds/RootWorldThread.cs`) at 100 ms
  ticks, sleeping until a message or the next tick. A world made from inside another (a dungeon, a
  vault) is a branch (`WorldBranch`) on its root's thread; `World.SignalIO` wakes it and
  `World.Post` runs code on a world's thread.
- **New worlds:** `WorldManager.CreateNewWorldAsync` from a world thread: the map and entities are
  built on a pool thread, then attached, and the callback runs on the caller's thread. Never build
  a world inline: it froze the realm and its dungeons.
- **Sending:** messages from one pass of a thread's loop go out together (`BeginBatch` /
  `FlushBatch`, `core/connection/NetworkHandler.cs`), order kept.
- **Incoming messages:** ids in `networking/packets/MessageIds.cs`; handlers derive from
  `IMessageHandler` in `core/net/handlers/` and are found by reflection (no registration). An
  unknown id counts as packet spam (32 disconnect). Keep the client's ids in step.
- **Text players read:** the server's text reaches everyone in English. For new features send ids
  and numbers and let the Rust client word them (client-rs/AGENTS.md, "Languages"), keeping English
  text as a fallback for older clients.
- **Players:** partial classes in `core/objects/player/`. Sight is `Player.SightRadius`, 15 tiles
  by default, up to 40 when the client asks (message 88, `SetSightRadius`); enemies tick only in
  active chunks near players. Where walls block sight (a world's `VisibilityType` 1, lines, or 2,
  paths: nearly every dungeon), only the tiles in sight are sent and an object comes into sight
  only on one of them, but once sent it stays while within the radius (`StaysInSight`).
- **Worlds:** `core/worlds/WorldManager.cs` creates them (its default case asks
  `impl/doomed/DoomedWorlds.Create` first, for the minigames). Definitions are in
  `../assets/xml` (`Worlds.xml`, `Dungeons.xml`, `custom/DoomedRealmsWorlds.xml`); maps are
  `.jm` files in `Shared/resources/worlds/`.
- **Removing entities:** `World.RemoveFromWorld` removes any `entity is Enemy` from the enemy list,
  as `AddToWorld` adds them; don't check `ObjectDesc.Enemy` (monsters without `<Enemy/>`, like the
  herding sheep, would stay).
- **Merchants** return to any `IMerchantWorld` (the Nexus or the `/shop` world).
- **Shooting** (`PlayerShootHandler.cs`): rate-of-fire and projectile-count checks skip admins; the
  ability is timed by its `Cooldown`. The client rolls each shot's damage from the sequence it
  shares with `Client.Random`, so anything that refuses a shot must still use up its roll
  (`Player.SkipShotRoll`), and the server's own rolls never come from `Client.Random`.

## Content

- **Items, objects, grounds:** XML in `../assets/xml`, which the build copies beside the servers as
  `resources/xml` and the client reads too; a new file of objects or grounds is also listed in
  `../assets/manifest.json`. Characters store items
  by type code, so never renumber an object. New object ids must not repeat any id in any XML (a
  shot named `Snowflake` clashed with a Permapets object): no test catches that. Two objects
  sharing a type code (two branches each taking the next free one) fail `TypeCodeTests`. Some
  tools keep type codes stable for what they write (`tools/<name>/types.json`).
- **An item's text:** the Rust client lays out every tooltip in one order (the top comment of
  `client-rs/app/src/itemtip.rs`), working out the numbers itself; the XML only adds to it.
  `<Description>` is flavour alone, a sentence or two. What the item does beyond its numbers
  goes in `<ExtraTooltipData>`:
  - a power: `<EffectInfo name="On Hit" when="Its Name · 10% chance · 6s cooldown"
    description="What it does."/>`, its name one of `itemtip.rs` `TRIGGERS` or "Every 2nd Shot";
  - a row: any other name, then `description`; an `EffectInfo` with no name goes on in the row
    above it;
  - `name="Details"` for a line under Details, and `<Keyword>Ignores Defense</Keyword>` for a
    keyword;
  - `<SpriteBy>` names who drew it.

  Write times as "3s" or "15 min", distances in tiles, and conditions as the game names them
  (Slowed, Armor Broken). To see the result, `BSK_TIPS=<file> cargo test -p bsk-client --release
  dumps_item_tooltips -- --ignored` (in `client-rs`) writes every item's tooltip as text
  (`BSK_TIPS_ONLY="id;id"` for a few). The wiki's gear cards read the same rows
  (`tools/wiki_gear.py` `tooltip_rows`).
- **Behaviours:** `logic/db/BehaviorDb.<Area>.cs`, partial classes of `BehaviorDb`, built from
  `logic/behaviors/` and `logic/transitions/`. `ArenaRoundsTests` fails if a monster the Arena's
  rounds bring (`ArenaRounds.cs`) loses its behaviour, so when you rewrite a dungeon,
  keep those in a file of their own (as `BehaviorDb.IceTombArena.cs` keeps the old Ice Tomb trio).
  A monster's states share one list of names, the last of a name winning, with no warning: a
  helper that builds the same named states twice (a cycle reused in several phases) sends every
  copy's transitions into the last copy. Give such helpers a prefix (`ReaverCycle(turn, ...)`).
  A player's shot takes an enemy's health in `Player.EnemyHit`, not through `Enemy.Damage`
  (abilities, pets and the like go through `Damage`): anything that passes damage on or blocks
  it has to handle both (as `ManyForms.Share` hands its forms' lost health to Kheperu each tick).
  The Rust client fades only players under `Invisible`, so an invisible monster is still drawn
  in full: to change how one looks for a while, give its object an `AltTexture` and set
  `AltTextureIndex` (as Kheperu's lone sun does in `DuatForms.cs`).
- **The second behaviour engine:** some monsters run on `logic/doomed/DoomedRuntime.cs` and the files beside it (its own
  composites, attacks, movement, spawning, events and loot), defined in
  `logic/doomed/DoomedMonsters.cs` and registered in `BehaviorDb.DoomedMonsters.cs` with
  `InitDoomed`, which steps aside for an `Init` of the same monster: write a regular behaviour to
  replace one (as `BehaviorDb.Tomb.cs` does for the Tomb and the Elder Tomb). Elder monsters
  without a behaviour share their regular one's (`DoomedAliases`, in `BehaviorDb.Initialize`).
- **A fight that repeats itself is written once:** a phase or monster used several times is a helper
  that returns `State` or `State[]` (`BridgeObelisk`, `ShaitanSweep`), used as `.. Helper(n)` in a
  `[...]`. The wiki reads the C# (`tools/wiki_behave.py`), so build it before and after and compare the
  boss's page: a shape its reader doesn't know leaves attacks or summoned monsters out.
- **Classes, pets, minigames, the forge and the Elder dungeons:** SETUP-LOCAL.md, "Classes,
  minigames and the economy". `tools/make_elder.py` builds the Elder tiles, monsters and maps.
- **Never spawn hostile monsters in the Nexus**: they kill low-level characters there.
- "Failed to add behavior ... Xml data not found" at start-up is long-standing upstream noise.

## Quests, the Realm Pass, commands

- **Quests and achievements:** rules in `Shared/quests/` (`QuestBookTests`), numbers in
  `Shared/resources/data/quests.json`; the game side is `core/quests/QuestTracker.cs`, one per
  player, fed through `Player.Quests.Event`. State is the `progress` field of `account.<id>`
  (JSON), saved on leaving; claims save before paying. Admins test with `/questadmin time <hours>`,
  `add <event> [n] [flags]`, `done`, `reset`. A new account's First Steps (`newcomer` in
  `quests.json`, `QuestTracker.TickNewcomer`) start again with `reset`; `step` finishes the
  current one. A test stack puts every character at level 20, which ends them (nor does `/gear` give
  anything): test them with `iso_stack.py start --no-max` and a guest, made admin in the stack's
  Redis (`admin` is one byte, `rank` 6) for `/questadmin`. For the Sprite World of their own, with
  `bsk-bot --char new`: `/level 20` (which does the first steps by itself), `/questadmin step` three
  times, `/guide go`. The client has its own words for them
  (`newcomer.rs`): a test compares the two.
- **The Lantern Company** (`core/adventurers/`): numbers and rules in `CompanyRules` and
  `GuideRules` (`CompanyTests`), nothing tunable elsewhere. Shared moves (following,
  teleporting, fighting, helping) are in `Party`, the realm's in `RealmCompany`, a dungeon's in `Band`.
  `/company here` brings the realm's party to you for 20 s, `/company status` says where each is, at
  which monster and in which dungeon. With the bot: `/realm2 next` then `/realm2 last` for an event;
  `/spawn Undead Lair Portal` with `--enter`, or `/dungeon <name>`, for a dungeon; `--fight` there, as they
  shoot only what a player has hit, or its kind. Say `/god` again after every world change. `/help` in
  the realm has a minute's cooldown for the whole party, so a second run on the same stack may meet it. The Nexus and the realm tick on different threads: only `Company` is shared, under its lock.
  In the guides' Elder Sprite World, which is laid out afresh each visit, `/tq Elder Limon the Sprite
  God Remains` finds the remains; `/smite` does nothing to him while he rises (about 20 s).
  To get there with `bsk-bot --char new`: `/gear`, `/level 20`, `/questadmin step` four times, `/guide go`,
  then `/tq` as above and `--vault "wait 44;use 8"` for Morrow's Relic (behind `/gear`'s boosters and
  Dorrin's potion; without `--fight`, which walks off). Try such a fight with a player who never shoots too: a
  kill no player had a hand in (`GivesNoXp`) counts for no quest, so `Guides.Fight` counts Limon's itself.
- **The Realm Pass:** rules in `Shared/pass/` (`PassBookTests`), everything tunable in
  `Shared/resources/data/pass.json` (its `_about`); the game side is `core/pass/PassTracker.cs`,
  fed by the same hooks as the quests. State is the `pass` field of `account.<id>` (JSON), saved
  after every claim and purchase (before paying), every 30 s while it changes, and on leaving.
  Admins test with `/passadmin xp <n>`, `tier <n>`, `gilded`, `reset [all]`, `time <hours>`,
  `look <aura> [skin id]` and `petfx <id>`; the Rust client opens it with `--pass <tab>`.
- **Gilded perks beyond the track:** rallying a community goal (`CommunityGoals.Rally`, one a week: Redis sets
  `community:rallied:<week>` and `community:<run>:rallied`, and the run hash's `boostUntil`/`boostBy`) and the dungeon guide
  (`Player.Guide.cs`, `core/guide/GuidePath.cs`, `GuidePathTests`). Try them with `/passadmin
  gilded`, `/dungeon <name>` and the Rust client's `--npc CommunityGoals`.
- **Commands** are in `core/commands/` (`admin/`, `player/`, `supporter/`, `doomed/`): nested
  classes of the partial `Command` class, found by `CommandManager` by reflection. Each overrides
  `RankRequirement`; the account's `admin` flag passes every check. `/sellfame` and `/openarena`
  are named so to stay clear of `/sell` (the market) and `/arena`.
- **`/resetcrucible`** gives every account in the Redis its Crucible climbs back for the UTC day,
  on every world server sharing it: on the live servers that's everyone
  (`Shared/crucible/CrucibleReset.cs`).

## Redis data

- **Accounts:** `account.<id>` hashes (`name`, `rank`, `admin`...); the `names` hash maps upper-case
  names to ids; characters are `char.<accountId>.<charId>`, the living ones in the set
  `alive.<accountId>`. Numbers are strings, item lists little-endian ushort arrays, set members
  4-byte little-endian ids, `admin` a single byte 0x01. Ranks run 0 (regular) to 6 (admin) and
  apply from the next login.
- **Meapy (account 2) is the owner's:** don't change it or its characters without asking. Tester
  (account 1) is the throwaway test account, used on the isolated copy.
- **Keep these key names**, they hold live data: the Arena leaderboard `doomed.arenaLeaderboard`,
  `/gear` claims `doomed.gearClaimed`.
- **Signing in:** `logins` maps upper-case emails to the account id and password hash (PBKDF2);
  `loginFails.<EMAIL>` counts wrong passwords (15 minutes). "Remember me" tokens
  (`Shared/database/LoginTokens.cs`) are `loginTokens.<account>` hashes, each token's SHA-256 to
  its last use (90 days); a password change deletes the account's. `helloKey` is the private key
  Hellos are sealed with (`HelloKey.cs`, made by the first server to start): never in git, and
  don't delete it while servers run (clients hold its public half from `/char/list`).
- **Discord links** (`Shared/database/DiscordLinks.cs`): the account's `discordId`, `discordName`,
  `discordReward`, the hash `discord.accounts` and the sets `discord.rewarded` and
  `discord.unlinked`; only the account server writes them, straight to Redis.
- **Sprite Editor** (`Shared/database/SpriteSubmissions.cs`, `App/Controllers/SpritesController.cs`):
  `sprites.<id>` hashes (finished ones expire after 30 days), `sprites.nextId`, the sorted sets
  `sprites.pending` and `sprites.approved`, the lists `sprites.by.<account>`, and rate counters
  `sprites.wait.*`, `.day.*`, `.ip.*`, `.all.*`. What shipped is
  `resources/data/community_sprites.json`, written by `tools/community_sprites.py` only.
- **Death replays** (`Shared/database/DeathReplays.cs`, recorded by `core/replay/ReplayRecorder.cs`):
  `replay.<account>.<char>`, gzipped, 30 days (no expiry for an all-time legend). Read one with
  `/fame/replay` or the client's `--screen replay:<account>:<char>`. A new kind of record goes
  in as a new kind number (older clients pass unknown kinds over), not a new `Version`: the keys
  held (`KindKeys`, from the client's `REPLAY_KEYS`) are kind 4.
- **How players found us** (`Shared/database/FoundUsPoll.cs`): the hash `poll.foundUs`, account id to
  `<answer>|<unix time>` (`skip`: closed the card), and `poll.foundUs.asked.<account>`, a day long. To
  see the client's card again on a test stack, `HDEL` the one and `DEL` the other, then enter the Nexus.
- **Gold store** (`Shared/database/GoldStore.cs`, `App/Controllers/GoldController.cs`):
  `gold.order.<id>` hashes (paid ones kept for good: they're the payment records),
  `gold.orders.<acc>`, `gold.capture.<id>`, `gold.sales`, `gold.log`, `gold.session.<token>`,
  `gold.made.<acc>`. Gold is paid into `credits` and `totalCredits` only by its Lua scripts; never
  change a paid order by hand. SETUP-LOCAL.md, "Gold store".

```
source\Redis\redis-cli.exe -p 6380 hget names TESTER     # the isolated test copy
source\Redis\redis-cli.exe -p 6380 hgetall account.1
```

Editing the test copy's binary values is in client-rs/AGENTS.md, "The test copy's data".
