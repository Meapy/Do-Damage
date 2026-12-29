Release 2.7.11: Log Slog and Sword Shield drop less and sell for less, the staff dashboard lists who gave each answer to "how did you find us", and more hooks for the servers' private part. Deploys the world server, the account server and the website, and publishes the client (only its version and changelog change); nobody is disconnected.

## For players

### Items
- **Log Slog and Sword Shield:** the Elder Spider Queen drops each a fifth as often, and the Divine Forge pays 100 fame for one instead of 500.

## Details

### Log Slog and Sword Shield: 10% drops, 100 fame
- These two were 96% of the fame paid at the Divine Forge since 20 November (1,555,000 of 1,615,751). A player alone got both from every Elder Spider Queen, 1,000 fame a kill.
- Each now drops at 10% instead of 50% (20% for a player alone) and sells for 100 instead of 500. The Spider Den, its Elder portal and the keys are as they were; raised with a Necromantic Relic, she still drops each at 60% besides.
- Files: `DoomedMonsters.cs`, `DoomedEconomyData.cs`, `tools/loot_tables.json` (written again).
- Redis: nothing. Ones players already hold sell for 100 too; fame already earned stays.
- Redeploys: the world server, and the website for the wiki.

### Who gave each answer to "how did you find us", on the staff dashboard
- The owner wants to see who came from where, not only how many. Clicking an answer in the Overview's "How they found us" opens `#found/<id>`: its players, with when they answered, joined and were last on, and their living fame. Each name opens the player's page.
- Admins are left out, as in the count. An account deleted since is counted but not listed. How many closed the card is still only a number.
- Files: `FoundUsPoll.cs` (`Who`), `AdminDashboardController.cs` (`admin-dashboard/found-us`, for signed-in admins only), `website/admin.html`, `admin.js`, `style.css`.
- Redis: nothing new. Answers given before this release are listed too.
- Redeploys: account server and website.

### More told to the servers' private part
- Partial methods in `Player.Watch.cs` for ticks sent and answered, shots confirmed, ground damage and held keys. Empty without the private part, and the one before still builds with them.
- **For the owner, before merging:** the private repository's branch `steering-and-silence` goes into its `main` and is pushed. It needs these hooks, so not before this release is ready to merge. Without it this release works as before.
- **It takes effect once `bsk-world` runs the new build.**
- Players notice nothing, so there's no changelog line.
- Redeploys: the world server, and the account server for the staff dashboard's Watch tab.

## Checks

- **Log Slog and Sword Shield:** all 1,163 server tests pass, with the loot table written again. The wiki, built from it, gives 10% on the Elder Spider Den's page and 1 in 5 for a player alone in the loot calculator. Not tried in the game.

- **Who gave each answer:** a new test for the list's order and that admins aren't in it; all 1,163 server tests passed when it was written, on 2.7.10 just before its merge. Clicked through in a browser against an isolated test server with made-up answers: the list, a player's page and back, an answer that doesn't exist, and a phone's width.
- **The private part's hooks:** all 1,169 server tests pass with the new private part, and both servers build with it, with the one before and with none. Tried with bots on an isolated stack; afterwards one hook was split in two, which the builds and tests cover but the bots weren't run again for. Not tried with the real client.
- **The release:** all 408 client tests and all 1,163 server tests pass (without the new private part), and the browser client, both servers and the website build. No approved sprites are waiting, and no dated event starts or changes with it.
