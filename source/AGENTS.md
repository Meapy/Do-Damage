# Server development

C# on .NET 8, based on TK-Reborn. Read [../AGENTS.md](../AGENTS.md) first, above all: **ask before
restarting the live servers**. To try a change in the game: [../docs/testing.md](../docs/testing.md).

| Project | What it is | Config |
|---|---|---|
| `App` | Account server (ASP.NET): login, characters, server list, web endpoints in `Controllers/` | `App/server.json` |
| `WorldServer` | The game: worlds, players, monsters, commands, networking | `WorldServer/wServer.json` |
| `Shared` | Game data (`resources/`), the Redis layer (`database/`), rules with no game code (`quests/`, `pass/`, `crucible/`) | |
| `Tests` | xUnit tests, mostly a file a feature (`<Feature>Tests.cs`); not in `betterSkillys.sln` | |
| `Redis` | Bundled Redis 3.2 for Windows, `redis.local.conf` | |

## Build and test

```
dotnet build source\betterSkillys.sln -c Debug
dotnet build source\WorldServer\WorldServer.csproj -c Debug -o build\wscheck   # just to check it compiles
dotnet test source\Tests                                                       # -m:1 if MSBuild's node crashes
```

- **A test that needs the game's files** takes `GameFiles.Resources`, read once for all of them; one that
  changes them reads its own.
- **A dozen failures together** with builds running beside them are often a test's own Redis not starting in
  time: run it again alone before believing them.
- **Several `dotnet test` at once** (parts by `--filter`) can cost a whole class its test Redis (each picks a free
  port, and two may pick the same): `ConnectionReset`, then timeouts. Run that part again on its own.
- **`dotnet test --no-build` that prints nothing** and exits 0 ran no tests: build `Tests` first.
- **Tests in parts at once** (`--filter`): keep every class that uses `MarketRedis` in one process, or two may
  end up on one Redis. Many blocking Redis calls at once need `TaskCreationOptions.LongRunning`.
- **Fire-and-forget writes** (`DbLegend.Insert`): a `Ping` overtakes them. Wait for the data itself
  (`SpinWait.SpinUntil`).
- **Slow tests:** an `Assert.True(cond, $"...")` message is built even when it passes. For a costly one, `if
  (!cond) Assert.Fail(...)`.
- **The private part** (`Directory.Build.targets`): C# compiled in from `do-damage-private` beside the main
  checkout, `private/`, or where `BSK_PRIVATE` says; `BSK_PRIVATE=none` builds without it, as pull requests
  do. Changing a hook in `Player.Watch.cs` or `Watching.cs` needs both to build. Don't describe what it does
  in this public repository.
- **Logs:** `build/live/<slot>/logs/wServer/<date>/info.txt` and `error.txt`, `App/bin/Debug/net8.0/logs/app/`;
  on the VPS see docs/deploying.md, "On the VPS".

### Generators and their checks

- **Content generators** (`tools/build_*.py`, named in the first line of what they write) take no arguments:
  even `--help` runs them. Before changing one, rerun it as it is, check `git diff --ignore-cr-at-eol` shows
  nothing, and restore the files.
- **`Resurrection.xml` has moved on** from `build_resurrection.py` (hand edits, community sprites): patch it in
  place. Only `--new` is safe: it adds bosses, shots and items that aren't there yet.
- **Loot:** when drops change, `LootTablesTests` fails until `tools/loot_tables.json` is written again:
  `BSK_WRITE_LOOT=1 dotnet test source/Tests --filter LootTables`, and commit it. When the rules of
  `Loot.Handle` change, change `website/wiki/loot.js` too and compare them (`tools/check_loot.js` says how).
- **The Arena's stages:** `BSK_STAGE_DUMP=<folder> dotnet test source/Tests --filter ArenaSeason3` writes
  three draws of each as text and `summary.txt` (standable floor, and how much monsters reach off the lava).
  A failure names the `<stage>:<seed>` to dump.
- **Random layouts:** `BSK_LAYOUT_DUMP=<folder>` with a dungeon's layout test (`IceTombTests`,
  `ElderDungeonsTests`, `TombTests`...) writes the first six as JSON; `tools/layout_jm.py` turns one into
  the fixed `.jm` the wiki reads; `python tools/ice_tomb/draw_layout.py <out.png> <folder>/seed0.json` draws
  one with the real tiles. Many have a generator of their own (`Shared/terrain/<Name>Layout.cs`), called by
  their world class, or for the Manor, the Locker and the Jungle by
  `<RandomLayout generator=... elder="1">`; those three's Elder grounds and walls come from `make_elder.py`
  (`ROOM_SOURCES`). It can move sprites on the Elder sheet: the breakable shelves in `ManorVault.xml` name
  theirs by hand, so check them after.
- **The layout generator counts any wall-class object as wall:** a room sealed by breakable ones is cut out
  unless they're in the world's `<RandomLayout keep=>`. Leave floor between them and the room's edge.

## Rolling deploys (world proxy)

What it does for players is in SETUP-LOCAL.md, "Updating the world server without kicking anyone".

- `tools/world_proxy.py` owns port 2051 and forwards each connection to slot a (12051) or b (22051);
  `tools/rolling_restart.py` builds the slots into `build/live/<slot>` and keeps `state.json`, which the
  proxy rereads. Never leave a world server running that the state doesn't list.
- **Routing** is by the game id in the Hello: each slot has its own world id range
  (`serverSettings.worldIdBase`, 1000000 for a, 2000000 for b); the Nexus, negative and unknown ids and new
  logins go to the active slot. Don't hand out fixed positive world ids.
- **Hand-over:** the tool writes `drain.request` into the old slot's folder; `GameServer.DrainTick` moves its
  Nexus players at once, and `Client.Reconnect` turns trips to the Nexus or a realm into a keyless Reconnect
  that reaches the new server (`HandsOver`). At the deadline the rest move, and empty, it stops.
- **Account locks:** `ConnectionManager` asks other world servers to sign the account out (Redis channel
  `Kick`) and waits up to 5 s for the save.
- **Scheduled restarts:** behind the proxy, `restartTime` writes `restart.request` and the proxy runs
  `deploy --reuse`. Without it, everyone is kicked 5 minutes after a warning.
- **Crashes:** if the active server's process is gone, the proxy starts it again after 5 s (at most once in 5
  minutes). Code on socket threads (`NetworkHandler` callbacks, `Client.Disconnect`) must never let an
  exception out: on a pool thread it ends the process without saving anyone. Touch a player's world state
  there only through `World.Post`.
- **Stuck worlds:** `core/WorldWatchdog.cs` notices a world thread that hasn't come round for 60 s
  (`BSK_WATCHDOG_SECONDS`), logs "World watchdog", asks for a restart and saves a heap dump to
  `build/live/dumps/` (Linux; read it with `dotnet-dump analyze`, `clrstack -all`, `syncblk`).
  `BSK_TEST_HANG_NEXUS=<seconds>` tries it on an isolated rolling stack; never on the VPS.
- **Realms carry over** in the Redis hash `realms` (SETUP-LOCAL.md, "Realm state across restarts"). New realm
  state worth keeping goes in the snapshot; what it can't redo leaves the realm as it was.
- **Tracking** (`/track`, the Track window): `RealmFinder` lists what's in a realm from its own tables and the
  behaviours' portals, `RealmManager.Track.cs` says where it is. A monster the realm brings from code of its own needs
  a `Put` in `RealmFinder`, and the wiki's `tools/wiki_lands.py` the same.
- **Client addresses:** the proxy and the gateway send message 250 (`PROXY_INFO`) before the Hello, taken only
  as a connection's first message.
- **Testing:** `iso_stack.py --slot N start --rolling`, then `rolling_restart.py --iso N deploy` (front 2052+N,
  slots 12052+N and 22052+N). Test world servers run as `dotnet WorldServer.dll`, never `WorldServer.exe`.

## How the world server works

- **Threads:** each world runs on a world thread (`core/worlds/RootWorldThread.cs`) at 100 ms ticks. A world
  made from inside another (a dungeon, a vault) is a branch (`WorldBranch`) on its root's thread.
  `World.Post` runs code on a world's thread.
- **New worlds:** `WorldManager.CreateNewWorldAsync` from a world thread builds the map on a pool thread, then
  attaches it. Never build a world inline: it freezes the realm and its dungeons. A world's `Init` runs before
  the map's objects join (they wait in `PendingEntities` until the first tick).
- **Sending:** messages from one pass of a thread's loop go out together (`BeginBatch` / `FlushBatch`).
- **Incoming messages:** ids in `networking/packets/MessageIds.cs`; handlers derive from `IMessageHandler` in
  `core/net/handlers/` and are found by reflection. An unknown id counts as spam (32 disconnect).
- **Text players read** goes out in English. For new features send ids and numbers and let the client word
  them, keeping English as a fallback for older clients.
- **Players:** partial classes in `core/objects/player/`. Sight is `Player.SightRadius`, 15 tiles, up to 40
  when the client asks (message 88); enemies tick only in active chunks near players. Where walls block sight
  (`VisibilityType` 1 or 2, nearly every dungeon) an object comes into sight only on a visible tile, then stays
  while within the radius (`StaysInSight`).
- **Worlds:** `WorldManager.cs` creates them, asking `impl/doomed/DoomedWorlds.Create` first for the
  minigames. Definitions are in `../assets/xml` (`Worlds.xml`, `Dungeons.xml`,
  `custom/DoomedRealmsWorlds.xml`), maps are `.jm` files in `Shared/resources/worlds/`.
- **Entities:** `World.RemoveFromWorld` goes by `entity is Enemy`, not `ObjectDesc.Enemy`. A monster reaches
  `World.LeaveWorld` already `Dead`, and one that left keeps its `World`: a check that something is gone must
  read `Dead` too.
- **Merchants** return to any `IMerchantWorld` (the Nexus or `/shop`).
- **Shooting** (`PlayerShootHandler.cs`): admins skip the rate and projectile-count checks. The client rolls
  each shot's damage from the sequence it shares with `Client.Random`, so anything that refuses a shot must
  still use up its roll (`Player.SkipShotRoll`), and the server's own rolls never come from it.
- **Damage:** a player's shot takes health in `Player.EnemyHit`; abilities, pets and the rest go through
  `Enemy.Damage`. Anything that passes damage on or blocks it handles both.

## Content

- **Items, objects, grounds:** XML in `../assets/xml`, which the build copies beside the servers and the client
  reads too; a new file is also listed in `../assets/manifest.json`. Characters store items by type code, so
  **never renumber an object**. Ids must not repeat in any XML (no test catches that); a shared type code fails
  `TypeCodeTests`. Some tools keep codes stable in `tools/<name>/types.json`.
- **A floor object protects from ground damage** only when its XML is `Static`.
- **An item's text:** the client lays out every tooltip and works out the numbers (the top comment of
  `client-rs/app/src/itemtip.rs`). `<Description>` is flavour alone. What the item does beyond its numbers goes
  in `<ExtraTooltipData>`:
  - a power: `<EffectInfo name="On Hit" when="Its Name · 10% chance · 6s cooldown" description="What it
    does."/>`, its name one of `itemtip.rs` `TRIGGERS` or "Every 2nd Shot";
  - a row: any other name, then `description`; no name goes on in the row above;
  - `name="Details"` for a line under Details, `<Keyword>Ignores Defense</Keyword>` for a keyword, `<SpriteBy>`
    for who drew it.

  Write times as "3s" or "15 min", distances in tiles, and conditions as the game names them (Slowed, Armor
  Broken). `BSK_TIPS=<file> cargo test -p bsk-client --release dumps_item_tooltips -- --ignored` writes every
  tooltip as text (`BSK_TIPS_ONLY="id;id"`). The wiki reads the same rows.
- **Never spawn hostile monsters in the Nexus:** they kill low-level characters there.
- **Loot** that builds its own bag must call `ShinyDrops.Roll` too.
- "Failed to add behavior ... Xml data not found" at start-up is long-standing upstream noise.

### Behaviours

`logic/db/BehaviorDb.<Area>.cs`, partial classes built from `logic/behaviors/` and `logic/transitions/`.

- **A monster's states share one list of names,** the last of a name winning. A helper used twice needs a
  prefix (`ReaverCycle(turn, ...)`). `BehaviorStatesTests` finds clashes and orders to states that aren't there.
- **Write a repeated fight once:** a helper returning `State` or `State[]`, used as `.. Helper(n)`. The wiki
  reads the C#, so compare the boss's page before and after (docs/website.md, "Wiki").
- **Dying is no state change:** `OnStateExit` doesn't run, so what paints the floor must override `OnDeath` too.
- **`BehaviorDb.InitGameData`** is there only while the behaviours load: in a tick, use
  `host.GameServer.Resources.GameData`.
- **The Arena's rounds** (`ArenaRounds.cs`) use many monsters: `ArenaRoundsTests` fails if one loses its
  behaviour. When you rewrite a dungeon, keep those in a file of their own (`BehaviorDb.IceTombArena.cs`). One
  that needs something of its dungeon's to be hurt can't be beaten there: probe it (docs/testing.md).
- **An invisible monster is still drawn:** the client fades only players. Give its object an `AltTexture` and
  set `AltTextureIndex`.
- **The second behaviour engine** (`logic/doomed/DoomedRuntime.cs` and the files beside it) runs the monsters in
  `DoomedMonsters.cs`, registered with `InitDoomed`, which steps aside for an `Init` of the same monster: write
  a regular behaviour to replace one. Elder monsters without a behaviour share their regular one's
  (`DoomedAliases`).
- **Porting Exalted Sanctum's behaviours:** it moves 5.55 x + 0.74 tiles a second for every movement; our
  `Follow`, `Wander`, `StayBack` and `Protect` move 5 x, `Charge` and `Orbit` x (`EsWalk`, `EsTps` in
  `BehaviorDb.EsSpeeds.cs`). Their `Reproduce` spawns with players near, ours doesn't (use `Spawn`). A boss
  whose Empowered form gains projectiles needs them in `Resurrection.xml` too.

### Where the newer classes, minigames and economy live

- **Items, pets, classes:** `custom/DoomedRealms.xml` and `DoomedRealmsGrounds.xml` in `../assets/xml`, type
  codes 0xD000 to 0xDFFF, sprites in `../assets/doomed` (`dr` names in the manifest). They stay out of the
  random tier drops but for the newer classes' slots (`TierLoot.DoomedClassSlots`, `DoomedPoolItems`).
- **Classes:** Mechanic, Ascendant, Summoner, Druid, Sharklord, Blademaster, King, Palemaster, Father, Adept,
  Monk, Pirate, Snowman (ids "Pirate (Doomed)", "Snowman (Doomed)") and the Vaelith (`Players.xml`). Abilities
  are in `Player.UseItem.Doomed.cs`, but for `Player.Judgement.cs` (Vaelith), `Player.Glyph.cs` (Adept),
  `Player.Ballad.cs` (Bard), `Player.Ward.cs` (Father), `Player.Flow.cs` (Monk), `Player.Turrets.cs` and
  `Turret.cs` (Mechanic), `Forcefield.cs`. Summons are in `BehaviorDb.DoomedAllies.cs`, sprites in
  `tools/draw_<class>.py`. Slot types 126 and 128 are 26 and 28 elsewhere (pet eggs and lutes here).
- **Pets:** `BehaviorDb.DoomedPets.cs`. A pet's size sets its healing (`Player.PetPen.cs`) and its `<Size>`; the
  generator's `PermaPet` carries what the tooltip and the wiki show (`petSize`, `petDps`, `petHp`...): change
  them with its attacks.
- **Elder dungeons:** `tools/make_elder.py` builds the Elder grounds, walls and monsters from the regular
  dungeon (`DUNGEONS`; `ElderGrounds.xml`, `ElderObjects.xml`, codes in `tools/elder/types.json`), and
  `tools/elder/` their looks. Twice the health, defense + 10, 1.3 times the damage, twice the experience
  (`rebalance_elders`). `make_elder.py map <WorldClass> ["<file>.jm"]` writes the map and prints the
  `<RandomLayout>` for `DoomedRealmsWorlds.xml`. Each behaviour file builds both versions
  (`PirateCaveBehaviours(db, elder)`, helpers in `BehaviorDb.Elder.cs`).
- **Minigames:** `core/worlds/impl/doomed/`: the Arena (`DoomedBattleArena`), Zombies, Sheep Herding, `/shop`;
  their maps are in `worlds/Doomed/`.
- **The Realmforge:** `Shared/resources/RealmLines.cs`, `tools/build_realm_lines.py`, `Player.Realmforged.cs`,
  `commands/doomed/Realmforge.cs`.
- **Economy:** `core/commands/doomed/`: `DoomedEconomyData.cs` (recipes, sell prices, `/shop`),
  `ForgeRecipes.cs`, `DoomedEconomyCommands.cs` and `ForgeHandlers.cs`.

## Quests, the Realm Pass, commands

- **Quests and achievements:** rules in `Shared/quests/` (`QuestBookTests`), numbers in
  `Shared/resources/data/quests.json`, the game side `core/quests/QuestTracker.cs`, fed through
  `Player.Quests.Event`. State is the `progress` field of `account.<id>` (JSON), saved on leaving; claims save
  before paying. First Steps are `newcomer` there and the client's words in `newcomer.rs` (a test compares).
- **The Realm Pass:** rules in `Shared/pass/` (`PassBookTests`), everything tunable in
  `Shared/resources/data/pass.json`, the game side `core/pass/PassTracker.cs`. State is the `pass` field, saved
  after every claim and purchase (before paying), every 30 s while it changes, and on leaving.
- **Gilded perks:** rallying a community goal (`CommunityGoals.Rally`, one a week) and the dungeon guide
  (`Player.Guide.cs`, `core/guide/GuidePath.cs`).
- **The Lantern Company** (`core/adventurers/`): numbers and rules in `CompanyRules` and `GuideRules`
  (`CompanyTests`), nothing tunable elsewhere; `Party` (shared moves), `RealmCompany`, `Band` (dungeons). The
  Nexus and the realm tick on different threads: only `Company` is shared, under its lock. A kill no player had
  a hand in (`GivesNoXp`) counts for no quest, so `Guides.Fight` counts Limon's itself.
- **Commands** are in `core/commands/` (`admin/`, `player/`, `supporter/`, `doomed/`): nested classes of
  `Command`, found by reflection, each overriding `RankRequirement`; the `admin` flag passes every check. A
  name or alias used twice stops the server starting.
- **`/resetcrucible`** gives every account in the Redis its Crucible climbs back for the UTC day: on the live
  servers that's everyone.

## Redis data

- **Accounts:** `account.<id>` hashes; `names` maps upper-case names to ids; characters are
  `char.<accountId>.<charId>`, the living ones in the set `alive.<accountId>`. Numbers are strings, item lists
  little-endian ushort arrays, set members 4-byte little-endian ids, `admin` a single byte 0x01.
- **Saves** (`RedisObject`) write only the fields that changed, but items and their data always.
- **Meapy (account 2) is the owner's:** don't change it or its characters without asking. Tester (account 1) is
  the throwaway one, on the isolated copy.
- **Keep these key names**, they hold live data: `doomed.arenaLeaderboard`, `doomed.gearClaimed`.
- **Signing in:** `logins` maps upper-case emails to the account id and password hash (PBKDF2);
  `loginFails.<EMAIL>` counts wrong passwords (15 minutes); "Remember me" tokens are
  `loginTokens.<account>` (`LoginTokens.cs`: each one's SHA-256 to its last use, 90 days; a password change
  deletes them). `helloKey` is the private key Hellos are sealed with: never in git, and don't delete it while
  servers run.
- **Sprite Editor** (`SpriteSubmissions.cs`, `SpritesController.cs`): `sprites.<id>` (finished ones expire after
  30 days), `sprites.pending`, `sprites.approved`, `sprites.by.<account>`. What shipped is
  `resources/data/community_sprites.json`, written by `tools/community_sprites.py` only.
- **Death replays** (`DeathReplays.cs`, `core/replay/ReplayRecorder.cs`): `replay.<account>.<char>`, gzipped, 30
  days (no expiry for an all-time legend). A new kind of record goes in as a new kind number, not a new
  `Version`: older clients pass unknown kinds over.
- **Others:** the gold store and the dashboard (docs/website.md), Discord links (docs/discord.md),
  `poll.foundUs` (`FoundUsPoll.cs`).

```
source\Redis\redis-cli.exe -p 6380 hget names TESTER     # the isolated test copy
source\Redis\redis-cli.exe -p 6380 hgetall account.1
```

Writing binary values there: docs/testing.md, "Test characters and data".
