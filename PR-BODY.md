Release 2.7.2: Wisdom in every class's ability damage, Empowered realm events open Elder dungeons, Realmstone and cores used from loot bags by themselves, a share of the realm-close cache for fewer than three events, the Mysterious One's Black Between before the Platform Breaks, and admins' fame and gold left out of the admin dashboard, tidier ability tooltips, rarer Crucible pets, the Marble Colossus's cores gone with it, a weaker Drowned Cutlass, Mystery ST Shards that join, `/glass off` for the Gilded pass only,, a fix for groups disconnected by shots near the map's edge, and a Christmas Nexus all December. Deploys the account server, world server and client; nobody is disconnected.

## For players

### Classes
- **Wisdom makes abilities hit harder:** every ability that deals damage now scales with Wisdom, for every class: a wizard's spell, an assassin's poison, a necromancer's skull, a sorcerer's scepter, a huntress's trap, the samurai's blades and cuts, a trickster's bursting decoy, the monk's, king's, bard's, druid's, sharklord's, vaelith's and father's abilities, and the summoner's summons and mechanic's turrets. Wisdom counts against the class's own highest Wisdom, so every class gains the same when maxed: +15% halfway, +30% at the highest, and up to +37.5% for Wisdom past it from gear and overcap potions (a quarter past the highest, where it stops). Ability shots that Attack already multiplies (archer quivers, knight shields, ninja stars, the other `Shoot` abilities) gain half: up to +15%, or +18.75%. The damage is set when the ability is used, so a poison, trap, summon or turret keeps what your Wisdom was then. Each damaging ability's tooltip shows a new **Wisdom bonus** line, worked out from your Wisdom now.

### The realm
- **The realm's closing cache by the events you helped with:** helping with three or more of a realm's events still gives the full cache when it closes, 5 Realmstone and 3 cores of those events, into the forge storage. One or two events now give part of it, 2 Realmstone and a core or 3 Realmstone and 2 cores, rather than nothing. An event of several bosses (the statues, the bees, the Pentaract) counts once, where each of its kills used to count towards the three.
- **Empowered events open Elder dungeons:** when an Empowered realm event leaves a dungeon's portal, it opens that dungeon's Elder form instead, where one exists: the Grand Sphinx opens the Elder Tomb, the Hermit God the Elder Ocean Trench, the Ghost Ship the Elder Davy Jones' Locker, the Lord of the Lost Lands the Elder Ice Cave (when it leaves one), the Avatar the Elder Shatters and the Dragon Head the Lair of Elder Draconis. The portal stays open as long as the regular one would. Events whose dungeons have no Elder form (the Cube God's Parasite Chambers, the Rime Herald's Ice Tomb and so on) are unchanged.
- **Realmstone and cores used from loot bags by themselves:** a new switch in Options, Gameplay, "Use Realmstone and cores from loot bags", beside "Drink stat potions from loot bags", and working the same way: the Realmstone and the events' cores in a loot bag you stand on are used one after another, into your forge storage. Only loot bags, never the vault's chests; one your forge storage has no room for stays in the bag. Off unless you turn it on, and either switch works without the other.

### The Crucible
- **Rarer champion pets:** each of the five champions' pets (Lil' Ferrogrim, Lil' Nerissa, Lil' Pyrrhax, Lil' Chronarch, Lil' Vaelith) drops half as often as before: 0.5%, 1 in 200 kills, down from 1%. The Black Between's and the Frozen Court's pets stay at 1%.

### The Black Between
- **The Mysterious One's Black Between before the platform breaks:** his two survival phases swap places. At 70% the platform goes dark and only the Constellation Path is safe, over the whole platform, rim and all; when it ends the whole floor comes back. At 40% the Platform Breaks: its edge burns away and the rest of the fight (his children, the Supernova, the last 10%) is on the smaller platform with the fire round it. Before, the platform broke first and the path still went out over the burnt rim, so when the phase ended whoever followed it out there was left standing in the fire. The heal from your realm now comes before the Platform Breaks, the sickening phase now, and the Eclipse between them covers the whole platform. The path also moves 10% slower (a step every 0.36 seconds rather than 0.33).

### The Elder Lost Halls
- **The Marble Colossus's loot reachable:** its rocks, marble cores, pillars and lasers now go with it however it dies. A group that burned the Elder Colossus down during the Reckoning (13 seconds open to damage, from 40%) killed it before its death phase, which is what cleared them, so its cores and rocks kept circling and shooting over its loot bags. It now also goes straight to its death phase if it falls below 5% during the Reckoning.

### Realm Pass
- **Hiding from the Scrying Glass is a Gilded perk:** `/glass off` needs a Gilded Realm Pass now; without one it says so and changes nothing. It keeps you off the Scrying Glass only while your pass is Gilded: when the season ends, or for anyone who turned it off before, you may be shown again until you gild a pass. `/glass on` works for everyone.

### The Nexus
- **A Christmas Nexus all December:** from 1 December to the end of the month the Nexus is snowed in, built over the islands as they are, so everything stands where it always does. Snow falls everywhere, the islands are frosted white and the koi pond frozen, under a winter night sky with northern lights, a full moon and a sleigh crossing it now and then. The cherry trees are firs, many hung with lights and baubles, the flowers are drifts of snow, and presents, snowmen, holly and candy canes lie about the islands. In the forest's west the elder cherry is the **Great Christmas Tree**, a 3D tree ten tiles tall like the buildings: ten layers of snow-laden boughs hung with baubles and tinsel, lights that twinkle and a gold star that shines, with presents round its foot. Arriving in the Nexus says where to find it. On 1 January the Nexus goes back to its sunset by itself, without anyone being disconnected.

### Items
- **Tidier ability tooltips:** an ability's reach and durations show at most two decimal places; the Bard's Finale had read "4.800000000000001 sqrs".
- **Dreadstump's Drowned Cutlass nerfed:** its Broadside (every 6th weapon hit, a cannonball bursting on the target) now deals 1.5 times the hit to every enemy within 2 tiles, down from 3 times. The tooltip says so.
- **Mystery ST Shards join up:** drop a Mystery ST Shard onto another and they join into one of their sum (a x3 onto a x3 makes a x6, a x10 onto a x8 a x15 with a x3 left where the x10 was), up to x15. A x15 double-clicked becomes a Mystery ST Chest, which gives a random set (ST) piece. Before, shards from the Mystery ST Crate and the Death Spin swapped places instead of joining, so they could never reach 15. Every other token that comes as one item per count joins the same way: Hearts, Love Letters, Golden Eggs, the gem shards, the Godlands fragments, the coupons and the rest. A full stack swaps as before, and gift chests and the guild vault don't join.

### Game
- The rank star turns white only at the most stars there are (150 with 30 classes), not from 134; the eight colours below spread evenly up to it, and the rank tooltip's ranges follow.

### Fixes
- **No more group disconnects from shots near the map's edge:** a shot that hit something near the edge of the map disconnected every player who saw it at once, with "An error occurred while processing data from your client". It happened 22 times on 5 December (most to the same few players at once) and on 30 November.

## Details

### Wisdom in ability damage
Ability damage didn't scale with any stat except the `Shoot` abilities' shots (Attack). Wisdom only lengthened buffs and raised heals and wards (`useWisMod`), and no damaging ability in the XML used it.

- **The rule:** `Player.WisAbilityMult(wis, maxWis, half)` (new `Player.WisDamage.cs`) is `1 + min(wis / maxWis, 1.25) × 0.30`, or × 0.15 for `half`. `wis` is Wisdom with boosts (`Stats[7]`) and `maxWis` is the class's `<MpRegen max>`. Measuring against the class's own maximum makes a maxed Mechanic (40) and a maxed Palemaster (85) gain the same. Otherwise the high-Wisdom support classes would have gained most and low-Wisdom ones nearly nothing. The 1.25 stops gear and overcap stacking without limit. The bonus is a straight buff: no ability's base damage was lowered.
- **Where it applies (full):** `BulletNova`, `BulletCreate`, Decoy bursts, `Lightning`, `PoisonGrenade` (impact and poison; Contagion spreads the scaled poison), `Trap`, `VampireBlast` (its heal follows the damage dealt), `TomeDamage`, `SamuraiAbility`, `FlowStrike` (dash and burst), `Judgement` (lances and burst; the blows thrown back are capped by the scaled lance damage), `DeepMaw` (bite and dash), `RoyalDecree` (its condemnation hit; Tribute unchanged), `Ballad` (pulse, notes, Finale), `TidePearl` (impact, pulse, return), the Father's Last Rite burst, and summons' and turrets' `AllyDamagePercent` (shots, slam), plus a turret's blast. The old `UseWisMod` branches on these damage values are gone, along with the unused `PoisonEnemy(…, bool poisonWis)` overload.
- **Where it applies (half):** `Player.PlayerShoot` for `slot == 1` multiplies Attack's multiplier by the half-rate one. The client predicts those shots' damage, so `combat.rs` `shoot_ability` does the same (`bsk_data::wisdom`, new) in the same order (`roll × (att × wis)`), and its numbers and kill predictions stay right.
- **Not changed:** relic powers, Realmforged item powers, imprints, Crucible/Between powers and weapon shots. Abilities that only buff, heal or ward keep their `useWisMod` scaling.
- **Tooltip:** `hud.rs` adds "Wisdom bonus: +N% damage" under an ability's Cooldown when it deals damage (`wisdom::scaling`) and is your class's ability slot, with translations in every `app/lang/*.json`.
- Files: `source/WorldServer/core/objects/player/Player.WisDamage.cs` (new), `Player.UseItem.cs`, `Player.UseItem.Doomed.cs`, `Player.Projectiles.cs`, `Player.Turrets.cs`, `Player.Ward.cs`, `Player.Flow.cs`, `Player.Judgement.cs`, `Player.Maw.cs`, `Player.Decree.cs`, `Player.Ballad.cs`, `Player.TidePearls.cs`, `core/objects/Turret.cs`, `source/Tests/WisAbilityDamageTests.cs` (new), `client-rs/crates/data/src/wisdom.rs` (new), `client-rs/crates/data/src/lib.rs`, `client-rs/crates/world/src/combat.rs`, `client-rs/app/src/hud.rs`, `client-rs/app/lang/*.json`, `client-rs/CHANGELOG.md`, `website/wiki/classes.md`, `SETUP-LOCAL.md`.
- Deploys the world server and the client together; nobody is disconnected. An older client still works, but shows its own `Shoot` ability shots up to 15–19% low and may mispredict a kill (the server's damage stands). No Redis data changes.
- Not tried in game: covered by the server and client tests and the builds, not by a run on a test stack. The numbers are a first pass for the owner to tune (`WisAbilityDamage`, `WisAbilityPastMax` and the client's `ABILITY_DAMAGE`, `PAST_MAX` must stay equal).

### The realm's close cache scaled by the events helped with
The cache was all or nothing at 3 events; now the full cache stays the most anyone gets, and those who helped less get less.

- **How:** `RealmLines.CloseCache(events)` gives `CacheStone` (5) Realmstone and `CacheCores` (3) cores at `CacheEvents` (3) or more, and a rounded share of both below (1 event: 2 and 1; 2 events: 3 and 2); `Realmforge.CloseCaches` puts them in the forge storage, the cores picked from the events helped with as before (`ForgeStorage.Add`), with one chat line and a log line. `RealmLines.HelpedEvents` turns `RealmManager.EventHelped`'s list (a core per boss kill helped with) into one entry per event, an event of several kills counted once, rounded (one of the two statues counts; two of the five Pentaract towers don't). Before, those kills each counted towards the old 3-event threshold.
- Files: `source/Shared/resources/RealmLines.cs`, `source/WorldServer/core/commands/doomed/Realmforge.cs`, `source/Tests/RealmLinesTests.cs`, `client-rs/CHANGELOG.md`, `website/wiki/forge.md`, `SETUP-LOCAL.md`.
- Deploys the world server only; nobody is disconnected. No Redis data changes: the realms' snapshots keep the same `Helped` list.
- Not tried in game: covered by the tests and the build, not by closing a realm on a test stack.

### Empowered realm events open Elder dungeons
An Empowered event is the realm's hardest fight, so the dungeon it leaves is now the harder, better-dropping Elder one.

- **How:** `ElderPortals` (new, `core/worlds/ElderPortals.cs`) maps each dungeon portal to its Elder dungeon's (the 18 dungeons with an Elder form). A monster that is Empowered (`Enemy.Empowered`, set on every monster of an Empowered event) and in a realm opens the Elder form: `DropPortalOnDeath` swaps the portal it drops, keeping the regular portal's timeout and chance; `PlaceMapAtDeath` (the Ghost Ship's death set piece, which holds the Davy Jones' Locker portal) swaps the portals the set piece just placed, still waiting to join the world (`World.PendingCount`, `World.ReplacePending`). Dungeon bosses raised by a Necromantic Relic are in dungeons, so nothing changes for them; ordinary realm monsters are untouched.
- Files: `source/WorldServer/core/worlds/ElderPortals.cs`, `source/WorldServer/core/worlds/World.cs`, `source/WorldServer/logic/behaviors/DropPortalOnDeath.cs`, `source/WorldServer/logic/behaviors/ApplySetpieceAtDeath.cs`, `source/Tests/ElderDungeonsTests.cs`, `client-rs/CHANGELOG.md`, `website/wiki/progression.md`.
- Deploys the world server only; nobody is disconnected. No Redis data changes.
- Not tried in game: the swap is covered by the build and the mapping test, not by killing an Empowered event on a test stack.

### The Mysterious One's Black Between before the Platform Breaks
From 70% the platform's edge past `BrokenR` (12.5) was "Black Between" ground for the rest of the fight (`LavaRing` in the Observatory Heart's `T3 Broken`). That ground is walkable, so at 40% the Constellation Path (out to 14.5 tiles) was lit over it, and when the phase ended it went back to burning ground under whoever was following the path out there. The owner chose to swap the phases rather than mend the edge, so the fight still ends on the smaller platform.

- **The boss:** `Heritage` goes to `Black` at 70% (now `Survival(false)`: silenced, pets in stasis), `Black End` back to the `Eclipse` cycle, and at 40% `Break Heal` (the realm's heal, was `Black Heal`) then `Break` (now `Survival(true)`, sickened too), then `Children`. Every boss's first survival phase silences and its last sickens, as before.
- **The arena:** `T3 Black` and `T3 Eclipse` move out of `T3 Broken` beside it, as the platform is whole then; the Eclipse's veil floor and gathering reach `PlatformR` (were `BrokenR`) so there's no safe ground outside it. `T3 Broken` keeps `T3B Crumble`, `T3B Calm` and `T3B Rain` for the rest of the fight. `ConstellationPath`'s `stepMs` goes from 330 to 363 (10% slower).
- Files: `source/WorldServer/logic/db/BehaviorDb.BlackBetween.cs`, `client-rs/CHANGELOG.md`, `SETUP-LOCAL.md`. The wiki doesn't describe the fight's phases.
- Deploys the world server only; nobody is disconnected. No Redis data changes.
- Not tried in game: covered by the build, not by a fight on a test stack.

### Admins' fame and gold left out of the admin dashboard
Fame and gold that admin accounts (the `admin` flag or rank 6) earn or spend, through commands, test Gold Store orders, shops, skins, the Marketplace or the Realm Pass, made the dashboard's economy figures say more about testing than about players.

- **Not logged:** `AdminAnalytics.RecordCurrency` and `RecordGoldItemSpend` read the account's `admin` and `rank` fields and skip admins, so no `admin.economy.*` or `admin.economy.items.*` record is written for them. The Lua scripts that write analytics themselves check the same: the Gold Store's credit and refund (`GoldStore.Credit`, `TakeBack`), a Marketplace sale (`settle`: an admin buyer's spend and an admin seller's earnings each left out, the other side still logged) and buying a listing slot.
- **Not displayed:** the Overview finds the admin accounts (`AdminAnalytics.AdminAccounts`, one batch over `account.1..nextAccId`) and subtracts their own per-account records from the server-wide economy and item-spending totals, so what was logged before this change drops out too. The Gold Store's recent payments list skips admins' orders. Looking up an admin in Players shows no economy or item spending.
- **Also changes:** the weekly reports' fame earned and spent (`DbWeeklyStats`, the Herald) read the same records, so they leave admins out from now on.
- **Kept as they are:** the Gold Store's sales totals (`gold.sales`: orders, gold, money taken), the payment records and log, and a player's order history in Players, since those are payment records.
- Files: `source/Shared/database/AdminAnalytics.cs`, `source/Shared/database/GoldStore.cs`, `source/Shared/database/market/MarketStore.cs`, `source/App/Controllers/AdminDashboardController.cs`, `source/Tests/AdminAnalyticsTests.cs`, `source/Tests/GoldStoreTests.cs`, `source/Tests/MarketStoreTests.cs`, `SETUP-LOCAL.md`.
- Deploys the account server (dashboard, Gold Store) and world server (shops, skins, pass, Marketplace); nobody is disconnected. No Redis migration: old records stay and are left out when read.

### Ability tooltips rounded
The tooltip's `sqrs` and `secs` values (`hud.rs` `activate_rows`) are rounded to two places; a reach computed as `radius * 1.6` (the Bard's Finale) showed floating-point noise.

- Files: `client-rs/app/src/hud.rs`, `client-rs/CHANGELOG.md`.
- Deploys the client only; nobody is disconnected. No Redis data changes.

### The Marble Colossus's helpers go with it
Only the Colossus's death phase (`P-D`) removed its rocks, pillars, marble cores and lasers (`RemoveEntity` on entry). The Elder-only `Reckoning` is open to damage after 2.5 s and had no health check, just a 13 s timer, so a strong group could take it from 40% to 0 there: it died outside `P-D` and its helpers (Rocks 11-13, Cores 2-8) stayed, circling and firing over the loot.

- **Fix:** `DestroyOnDeath` for the four helper names on the Colossus's root state, so they're removed whichever phase it dies in (regular and Elder; Empowered runs the Elder behaviour). `Reckoning` also gets `HpLessTransition(0.05, "PR-D")`, so the scripted death (and its taunt and spiral) still plays.
- Files: `source/WorldServer/logic/db/BehaviorDb.LostHalls.cs`, `source/Tests/ElderDungeonsTests.cs` (the Reckoning now leads to `PR-D` as well as `C-3`), `client-rs/CHANGELOG.md`.
- Deploys the world server only; nobody is disconnected. No Redis data changes.
- Not tried in game: covered by the build.

### Crucible pets halved
The champions' pets dropped too often for how strong they are.

- Each champion's `ItemLoot("Lil' ... Generator")` goes from 0.02 to 0.01 (0.5% once `Loots.PetDropRate` halves it). The wiki's chance is hand-written (no generated page lists these generators).
- Files: `source/WorldServer/logic/db/BehaviorDb.Crucible.cs`, `client-rs/CHANGELOG.md`, `website/wiki/crucible.md`, `website/wiki/pets.md`, `SETUP-LOCAL.md`.
- Deploys the world server (and the website for the wiki); nobody is disconnected. No Redis data changes.

### `/glass off` for the Gilded pass only
Hiding from the Scrying Glass becomes a Gilded perk.

- `Command.Glass.cs`: `/glass off` is refused without `Pass.IsGilded`; `/glass on` and `/glass` work for everyone, and `/glass` names the perk to those without it. `SpectatorHub.HidesFromGlass` (new) is what `CanBeShown` checks: the account's `hideFromGlass` and a Gilded pass, so the stored choice is kept but only counts while the pass is Gilded (accounts that hid before without a pass are shown again, and hidden again if they gild).
- Files: `source/WorldServer/core/commands/player/Command.Glass.cs`, `source/WorldServer/core/spectate/SpectatorHub.cs`, `client-rs/CHANGELOG.md`, `website/wiki/realm-pass.md`, `website/wiki/getting-started.md`, `SETUP-LOCAL.md`.
- Deploys the world server (and the website for the wiki); nobody is disconnected. No Redis data changes. The pass window's Gilded perks tab doesn't list it (a client change with translations).

### Off-map shot hits no longer disconnect
- **What and why:** players reported being disconnected with "An error occurred while processing data from your client". The live world servers' `error.txt` (5 December, both slots) held 22 of them, every one a `NullReferenceException` in `Player.OtherHit` (`OtherHitHandler`), several players within 100 ms of each other. When a shot's hit isn't on an entity, `OtherHit` looks for a static object at the shot's worked-out position; past the map's edge `Wmap`'s indexer gives a `default` tile with no map behind it, and reading its `ObjId` threw. Any exception from a handler disconnects the sender (`Player.HandleIO`), so every player who reported the same shot went at once. It now checks `tile.Exists` first. 30 November had the same error; the other packet errors of 29 November (`PlayerShootHandler`, an `IndexOutOfRangeException`) haven't come back since 1 December.
- Files: `source/WorldServer/core/objects/player/Player.Projectiles.cs`, `client-rs/CHANGELOG.md`.
- Deploys the world server; nobody is disconnected. No Redis data changes.

### Realmstone and cores used from loot bags by themselves
- **What and why:** asked for alongside the stat potion auto-drink, so the realm events' materials don't have to be double-clicked out of every event's bag. A new toggle `Toggle::AutoRealm` (`Settings::auto_realm`, saved as `autoUseRealmMaterials`, off by default) in the Gameplay tab. `auto_drink` in `main.rs` now takes both switches and, with this one on, also uses any item in the loot bag with `<RealmMaterial/>` and `<Consumable/>` (Realmstone and the 15 cores), the same way and at the same pace (250 ms apart, each slot tried once a bag). The server needs nothing new: a realm material used from a bag goes into the forge storage (`Player.UseItem`, `ForgeStorage.Store`), and one whose storage is full is refused and stays.
- Files: `client-rs/app/src/main.rs`, `client-rs/app/src/options.rs`, `client-rs/app/lang/*.json` (the switch's label in every language), `client-rs/CHANGELOG.md`, `website/wiki/getting-started.md`, `website/wiki/forge.md`.
- Deploys the client only; nobody is disconnected. No Redis data changes.
- Not tried in game: covered by the client tests and build, not by standing on an event's bag on a test stack.

### Drowned Cutlass's Broadside halved
- **What and why:** the owner asked for a nerf: the Broadside's burst is now `dmg * 3 / 2` (at least 1) instead of `dmg * 3`.
- Files: `source/WorldServer/core/objects/player/Player.RelicPowers.cs`, the power's description in `tools/build_resurrection.py` and its output line in both `Resurrection.xml` copies (edited by hand: rerunning the generator now also rewrites unrelated parts, potion chances in `resurrection.json` among them, so its output has drifted from what's committed), `client-rs/CHANGELOG.md`.
- Deploys the world server (and the XML with the client for the tooltip); nobody is disconnected. No Redis data changes.

### Mystery ST Shards join up
- **What and why:** a player had shards (x3 from the Death Spin and the Mystery ST Crate) that wouldn't combine. Each count is its own item (`Mystery ST Shard x1` to `x15`, `<Quantity>` matching the id) and only x15 has `Exchange` to the Mystery ST Chest; nothing ever joined two of them, as `InvSwapHandler`'s stacking only knew the `ItemData.Stack` items (Magic Dust and the like), so a shard dropped on a shard just swapped. New `Shared/resources/TokenStacks.cs` finds every such kind from the game data (an id ending `x<n>` / `x <n>` with `<Quantity>` n, no `<SuccessorId>`, at least two counts; 27 kinds, the shards x1-x15 among them) and `InvSwapHandler.JoinTokens` joins a token dropped onto one of its kind into the item of their sum, up to the kind's biggest, leaving the rest in the dropped one's slot. It runs after every existing check (slot types, bag owners, Nexus and guest vault rules, untradeable items) and before the plain swap; a full stack, another kind, gift chests, `SpecialChest`s and the guild vault (its log and freshness checks) swap as before. The client guesses a swap and the server's slot updates put it right (`ForceUpdate`); the vault window asks for its contents after each move already. Use-down keys with `<SuccessorId>` (the Heroic Undead Lair Unlockers, Snowballs) aren't joined. The shards' text now says to drop them onto each other (both `Token` XML copies, 15 descriptions and the x15's tooltip line).
- Audited the rest of the path: every shard x1-x15 exists with its count; the Crate's and Death Spin's shards are among them; x15's `Exchange` gives the Mystery ST Chest into the first free slot (or the gift chest), and the Chest's `MysteryDyes` pool (ST set pieces) is not empty.
- Files: `source/Shared/resources/TokenStacks.cs` (new), `source/WorldServer/core/net/handlers/InvSwapHandler.cs`, `source/Tests/TokenStacksTests.cs` (new), `source/Shared/resources/xml/prod/EmbeddedData_TokenCXML.xml` and `client/src/kabam/rotmg/assets/prod/xmls/Token.xml` (descriptions), `client-rs/CHANGELOG.md`, `website/wiki/items.md`, `SETUP-LOCAL.md`.
- Deploys the world server (the descriptions ship with the client); nobody is disconnected. Older clients work: they send the same swap. No Redis data changes.

### White rank star at the top only
- **What and why:** white began at 134 of 150 stars (a ninth of the range). It now shows only at `max_stars` (150 with 30 classes); `stars::color` splits 0 to max-1 into eight steps and `step_start` and the rank tooltip's legend (`screens.rs`) match (white shows as one number).
- Files: `client-rs/app/src/stars.rs`, `client-rs/app/src/screens.rs`. Client only; the server's staff rank is unchanged. Nobody is disconnected.

### The Christmas Nexus
- **What and why:** the owner asked for a Christmas Nexus till the end of the month, built on the current one, going back by itself. `tools/build_nexus_christmas.py` (run by `build_nexus_islands.py`) writes `Exalt/Nexus Islands Christmas.jm` and its floors 1-3 from the islands' levels, and the art (`tools/nexus_garden/christmas.py`: grounds, objects, the Great Christmas Tree's model and texture). `MapEvents.Current` picks the map event: `mapEvent` in `wServer.json` when set (`none` for none), else `Christmas` in December (UTC). The Nexus loads `<map> Christmas.jm` (and its floors) when the event is on, with the winter sky (background 11) for the sunset (7). Behind the world proxy `GameServer` asks for one rolling restart when the month's event stops matching the Nexus's (checked every minute), so it switches on 1 December and back on 1 January with nobody kicked. The client draws background 11 as a winter night (aurora, moon, a sleigh), falling snow in place of petals, the islands' undersides in winter colours, and twinkling `GlowTwinkleN` model faces.
- **Files:** `source/Shared/resources/MapEvents.cs` (new), `source/Shared/ServerSettings.cs`, `source/WorldServer/core/worlds/World.cs`, `core/GameServer.cs`, `core/objects/player/Player.cs` (the greeting), `source/WorldServer/wServer.json` (`mapEvent` emptied: it said `Halloween`, which has no maps now, and would override the month), `source/Tests/MapEventsTests.cs` (new), `client-rs/app/src/aurorasky.rs`, `petals.rs`, `islands.rs`, `view.rs`, `game.rs`, `client-rs/crates/data/src/model.rs`, `tools/build_nexus_christmas.py` (new), `tools/nexus_garden/christmas.py` (new), `tools/build_nexus_islands.py`, `tools/gen_rs_manifest.py`. Generated: the four `Nexus Islands Christmas*.jm`, `NexusChristmasGrounds.xml` and `NexusChristmasObjects.xml` (server and client copies), the `NexusChristmas*` sheets, `nexusChristmasGreatTree.obj`, `tools/nexus_garden/christmas_types.json` and `client-rs/assets/manifest.json`. Also `client-rs/CHANGELOG.md`, `website/wiki/getting-started.md`, `SETUP-LOCAL.md`.
- **Deploys** the world server and the client; nobody is disconnected. Merged in December, the world server's rolling deploy brings the Christmas Nexus in straight away. A client older than this shows the Christmas Nexus with no sky behind it until it updates. No Redis data changes.
- **The owner:** nothing to do. To keep it off, set `mapEvent` to `none` in the VPS's `wServer.json`; to try it out of season, `Christmas`.

### Behaviour building blocks from Exalted Sanctum
New behaviours for bosses, ported from Exalted Sanctum (AGPL-3.0, as ours), ahead of porting its dungeons (the Heroic Undead Lair and Infernal Abyss first).

- **What:** `AimedLaser` (a warning shot, then the hit along the same line), `BombPattern` (rings of delayed bombs with a filling ground mark on each spot, turning or aimed), `ShootTurning` (a spiral or sweep per monster that restarts with its state, plus random bursts, shotgun cones and hazards that fire with nobody near), `OrbitSlots` (minions spaced evenly on one turning ring round a centre), `CornerHop` (corner to corner round an anchor) and `HpRaise` (a phase's health floor). `EnemyShot` sends a volley from any point. Their ones we already had equivalents of were left out (SETUP-LOCAL.md lists them).
- Files: `source/WorldServer/logic/behaviors/AimedLaser.cs`, `BombPattern.cs`, `ShootTurning.cs`, `OrbitSlots.cs`, `CornerHop.cs`, `HpRaise.cs`, `EnemyShot.cs` (all new), `SETUP-LOCAL.md`, `client-rs/AGENTS.md` (a testing note).
- Deploys the world server; nobody is disconnected. No monster uses them yet, so players see nothing. No Redis data changes.
- Not done: no dungeon or event uses them yet. Their movement is in our speed units (1 is 5 tiles a second), not Exalted Sanctum's, so speeds need converting when its monsters are ported.

## Checks
- Behaviour building blocks: on a test stack, with a throwaway setup (not committed) giving a vault's spawned monster every new behaviour, the bot's `--shots` log showed the laser fan (warning, then the hit a second later, along the 0, +30 and -30 degree lines), `ShootTurning` turning 20 and 12 degrees a volley for each monster separately, and 52 bomb bursts (`Aoe`) with no server errors. The orbiting and corner-hopping were not checked by eye (the one screenshot came before that phase). `dotnet test source\Tests` passes.
- `cargo test -p bsk-client stars` (3 pass), including the new colour steps.
- `dotnet test source\Tests` for `RealmLinesTests` and `RealmSnapshots` (19 pass), including a new test of the close cache's numbers and that an event of several kills counts once.
- `dotnet test source\Tests` for `ElderDungeonsTests`, `EmpoweredEvents` and `PortalSources` (107 pass), including a new test that every portal in `ElderPortals` and its Elder form exist and lead to real worlds, that every Elder dungeon's entrance is mapped, and that a dungeon with no Elder form keeps its portal.
- `dotnet test source\Tests` for `AdminAnalytics`, `GoldStore`, `MarketStore` and the weekly stats (all pass), including new tests that admins' fame and gold aren't logged (by flag or rank 6), that what admins logged before is subtracted from the totals and item spending, that an admin's Gold Store order and refund leave no analytics, and that a Marketplace sale leaves out only the admin side, as does an admin's slot purchase.
- `dotnet build source\betterSkillys.sln` builds.
- `cargo test -p bsk-client` passes with the tooltip rounding.
- The world server builds with the Mysterious One's Black Between at 70%, the Platform Breaks at 40% and the path slowed to 363 ms a step.
- The world server builds with the Colossus's helpers removed on its death and the Reckoning's 5% exit; `ElderDungeonsTests` and the Empowered tests pass (129).
- The world server builds with `/glass off` gated on the Gilded pass.
- The world server builds with the halved Crucible pet chances; the wiki built to a scratch folder shows 0.5% on the Crucible and Pets pages.
- The world server builds with `OtherHit` checking the tile exists before reading it.
- `cargo test -p bsk-client` passes (149) with the Realmstone and cores switch, the translation checks included.
- The world server builds with the Broadside at 1.5 times the hit.
- Wisdom in ability damage: `dotnet test source\Tests` passes in full (649), with the new `WisAbilityDamageTests` (the multiplier at, below and past each class's maximum, and every class having one); `cargo test -p bsk-data -p bsk-world -p bsk-client` passes (14, 48, 149) with the client's matching `wisdom` test and the tooltip's translations; the wiki built to a scratch folder shows the new Classes section.
- Mystery ST Shards: `TokenStacksTests` passes (8): joins up to x15 with the rest left over, a full stack or another kind not joining, every shard x1-x15 present with only x15 usable and turning into the Mystery ST Chest, and every token kind running from 1 to its most without gaps. In game on an isolated stack (Tester, shards x3, x3, x10, x8 in the inventory): x3 dropped on x3 made x6 and emptied its slot, x10 dropped on the x6 made x15 and left x1, and double-clicking the x15 said "You received Mystery ST Chest!" with the chest in the inventory.
- Christmas Nexus: `dotnet test source\Tests` for `MapEventsTests` and `TypeCodeTests` pass (December picks Christmas, a set `mapEvent` wins, `none` turns it off, other months none); `cargo test` in `client-rs` passes; `dotnet build` builds. On an isolated stack in December: background 11 sent, the winter sky, falling snow, the frosted islands and frozen pond, the snowcapped lanterns, the greeting, and the Great Christmas Tree seen from two sides at the camera's turned angle.
