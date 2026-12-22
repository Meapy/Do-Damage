Release 2.7.8: the Lantern Company, NPC adventurers who roam the Nexus and Realm 2 and guide new players through their First Steps, the Beachzone's volleyball can always be won, the Valentine's Mystery Item opens, and Realm 2's lands keep one of each boss. Deploys the world server and the client; nobody is disconnected.

## For players

### New players
- **The Lantern Company:** eight NPC adventurers, each with a look, a weapon and a way of talking of their own: Bram, Tilly, Old Fenn, Sister Oda, Pip, Dorrin, Kestrel and Morrow. In the Nexus up to three stroll about, mostly where players are, stop and chat, then walk into the realm portal. In Realm 2 the rest go about as one party: they travel together to the event a player is at, else the one nearest a player, and come by players who haven't met them for a while, shooting what's in the way, circle its boss and fight it with whoever is there, stand about where it fell, and go on to the next.
- The minimap shows each of them as a teal dot, at its edge when they're further off. Click one and choose Teleport, or type `/tp` and their name, as for a player.
- They're clearly NPCs (a teal name with "NPC" under it) and stay out of your way: they never count as players, take no loot or experience, never bring an event below half its health, never touch a monster you've hit or stand by, and say little. Five are in a quiet realm, fewer as players come, none from 20 on. Options has "NPC adventurers" to hide them.
- In a realm nobody has been in for ten minutes they beat an event every twelve, off screen and with nothing dropped, so a quiet realm moves on. One that players helped with keeps its last events, and its close, for them.
- **First Steps:** ten steps for a new account, each with a guide of the Company that only you see: gear from Tilly, level 10 and level 20 with double experience and Kestrel hunting beside you, back to the Nexus, the vault, five gods, Limon in a Sprite World of your own, Elder Limon in an Elder one with Oda mending you, then Morrow's Relic to raise him Empowered and beat him with all eight, and last the Company round the spawn to hand you your lantern. They pay 1,850 fame in all, a Loot Drop Potion, a Lucky Clover, a Potion of Life, of Attack and of Dexterity, Dorrin's Potion of Max Defense (before the Elder door), two Pet Biscuits and Your Lantern, a pet.
- A box at the top left says what to do next, with a button that takes you there; it names your own Nexus key. Twice, Oda pulls a new player out of what would have been a death. "I know my way" sends the guide off, and the quest log's First Steps tab brings it back.
- Guests do them too; what they earn is paid once they register (Dorrin's potion and the relic at once, as the steps need them). An account that ever had a character at level 20 doesn't get them.

### Realm 2
- **No more crowds of the same boss:** a land's boss, such as the Hornet Queen, could come again every minute while the last still lived, until dozens stood on one spot, all talking and shooting at once. Each land keeps one of each now, and another comes only once it's beaten. One lured out of its land isn't replaced while it lives either.

### Dungeons
- **The Beachzone's crabs stay on the court:** Captain Pinch's crew could arrive on the grass up to 9 tiles from him, where the giant beach ball never rolls. As only the ball can flip them, the match, and with it the Masked Party God, was out of reach. Pinch and his crabs now arrive and stay inside the court's lines, in the Elder Beach Zone too.

### Items
- **The Valentine's Mystery Item opens:** Belladonna has dropped it (5%) but it was refused with "This item doesn't work yet". It gives one piece of the Valentine's Day Archer Set, a quarter of the time each: the Heartstruck Bow, the Quiver of Dazing Love, Cupid's Garments or the Ring of Unbound Love. Boxes players kept work too. With the inventory full the piece goes to the Gift Chest.

## Details

### The Lantern Company
- What and why: the Nexus and Realm 2 felt empty with few players on. `core/adventurers/`: `Company` (the roster: who is where), `CompanyRules` (every number and rule, no game code), `CompanyLines`/`CompanyTalk`, `Adventurer` (a static object that walks: nothing hits it, collides with it or counts it), `NexusCompany`, `RealmCompany` (the party: roam, travel, event, after), `RealmManager.Company.cs` (what they may fight, the bar, the empty realm), `WalkPaths.cs` (the villagers' path finding, shared).
- Their shots are `AllyShoot`, harmless and drawn by any client. Damage is `Enemy.Wear`: not on the damage counter, so it costs nobody their share of the loot. On an event it stops at half its health; the party needs about four minutes to get there, and moves on 25 s later if no player has come. Ordinary monsters' kills give nothing and count for the realm's bar up to one event's worth, never the push that closes it.
- Where the players are (`RealmCompany.Join`): unseen for 8 s they set off for the event a player is at; unmet for 25 s after a realm was empty, then every 2 minutes, they walk up to somebody out of their sight. With players in the realm a trip takes 15 s at most.
- On the map: `World.Adventurers` go to every player in the world, as players do (`Player.GetNewObjects`), and `Player.Teleport` and `/tp` take them with a player's rules and cooldown. The client draws the dots and their menu (`hud.rs` `minimap_company`); the option that hides the Company hides the dots, but not a new player's own guide's. A 2.7.7 desktop client has neither their art nor the dots: players need the new client to see them at all.
- They come, go and skip ahead only where no player can see it (on the map a skip shows as a teleport does). Far from every player only their clocks run.
- `CompanyKills` and `CompanyEvents` go in the realm's snapshot, so a rolling deploy keeps them. Server setting `adventurers` (default on); `/company on | off | status | here | empty | empty all` for admins.
- Art and XML: `tools/draw_company.py` makes `LanternCompany.xml` (both copies), `Company8x8.png` and `CompanyLantern16x16.png`.

### First Steps
- The steps are data (`quests.json`, `newcomer`: the quests' events, plus `here`, `geared`, `charLevel` and `talk`). Rules in `Shared/quests/` (`QuestBook.StartNewcomer`, `CountNewcomer`, `FinishNewcomerStep`, `TakeNewcomerRewards`); a step is recorded and saved before it's paid.
- The guides: `Guides*.cs` (one per player), `Companion` (seen by its player only), `GuideRules`. They lead, wait, wear monsters to a third below level 20, and open the player's own Sprite World and Elder Sprite World. The two rescues, the relic and the remains that wait are there too. New characters standing still where they arrive stay covered until they move, for a minute at most.
- `<Untradeable/>` (`Item.cs`) for the relic, the potion and the lantern: never traded, sold, or won from a mystery box.
- Client: `newcomer.rs` (the box, the tab, the guides' lines in every language), `npc.rs`, `view.rs`, `hud.rs`, `options.rs` (`npcAdventurers`, `firstStepsFolded`).
- Messages: `GuideLine` (187) and `GuideState` (188), sent only to a client that said `GuideHello` (187); `QuestsData` (104) has more fields at its end, which older clients don't read. An older client still does the steps and gets the lines in the chat; a newer client on an older server shows none.
- World server and client redeploy; nobody is disconnected. Redis: the account's `progress` JSON gains `new`; nothing to migrate.
- The Support Bot's tips no longer say to type `/nexus`, and it leaves a player with a guide alone.
- The rewards are the owner's to tune in `quests.json`. Not done: replays and spectators may show a guide's shots.

### Realm 2's piled-up quests
- Every minute `RealmManager.Populate` brings back a land's missing quests, and looked for them on the land's own tiles. Lands may overlap, so a later one could be drawn over an earlier one's lair: the quest was still put there, on ground no longer its land's, was never seen, and came again each minute on the same spot. One lured over the border was replaced the same way.
- `Realm2Area.Quests` now keeps the quest each land last placed, wherever it goes; another comes only when that one is gone. `Realm2Layout.LairOf` gives no lair once a later land covers it, so the quest lives elsewhere in its land. `/realmstatus` lists each land's quests, any living ones no land keeps (`strays`) and how many have no lair. Files: `RealmManager.Realm2.cs`, `Realm2Generator.cs`, `Realm2LairTests.cs`.
- World server only; no data changes. A realm carried over by the deploy comes back without its piles.

### The Valentine's Mystery Item
- `Player.MysteryBoxes.cs`: `MysterySets` lists the boxes that give a piece of one set; the pools are built by `MysteryPools`, which `MysteryBoxTests` reads. The box's description lists the four (both copies of the XML; the client's tooltip says "one of the items listed").
- `tools/wiki_data.py` (`mystery_sets`) and `tools/build_collection.py` count a set box's drop as its pieces', at their share of its chance; `collection.json` regenerated. The wiki lists every set piece that has a source (`wiki_gear.py`, `wiki_site.py`, `build_wiki.py`); it hid them all before.
- World server and client (item text). No data changes. Sets give no bonus for wearing the four together: no set does in this game.

### The Beachzone's court
- `logic/behaviors/BeachzoneFights.cs`: one `Court` for the ball's bounds, where the crabs arrive (`InviteGuests.OnCourt`) and where they scuttle (they turn back at the line). Away from the Beachzone it is a square round Captain Pinch. `BehaviorDb.Beachzone.cs` asks for it, `Command.Beachzone.cs` lists crabs off the court, `BeachzoneTests` checks the ball reaches every place a crab can stand.
- World server only; no data changes. A Beachzone already open keeps its old crabs until it closes.

## Checks
- Server tests: 909 pass; client tests: 350 pass. Wiki built and the set's entries read.
- The box, on a test server: six opened with the inventory's keys gave the Garments, the Bow and the Quiver, two each; the ring didn't come up, the test has it in the pool. Icons and the tooltip looked at, the pieces not worn in a fight.
- On a test server, a match each in the regular and the Elder Beachzone, asked every 3 seconds for 24 (`/beach` now says how many crabs are off the court): never one off it, and the ball bowled crabs over in both. Not played to the end.
- Realm 2's quests, on a test server: 18 lands forced into one realm, 8 lairs covered by later lands. Every land kept exactly two quests through the minute checks, with no strays, and again after the realm was reopened from its snapshot. The pile-up itself wasn't reproduced on the old build.
- The Lantern Company and First Steps: `CompanyTests` and `QuestBookTests` (rules, numbers, every step's words, the gifts), all 928 server tests and the client's. On an isolated stack: the Nexus strolls; the party beside a player about a minute after they entered an empty realm; the dots in the Nexus and the realm, their names under the mouse, Teleport from a dot's menu and `/tp Morrow`, both landing by the party in its fight (not tried in the Nexus); the party travelling, circling and shooting at the Lucky Djinn, gathering after it fell, and beating nine events of an emptied realm; all ten steps from a new guest to registering (1,850 fame, the gifts, the pet); a rescue and a death; the guide sent off and brought back. A bot Knight reached level 20 in under four minutes at double experience. Not tried in game: the option that hides them, and a phone.
