Release 2.7.11: the staff dashboard lists who gave each answer to "how did you find us", and more hooks for the servers' private part. Deploys the world server, the account server and the website; nobody is disconnected.

## For players

## Details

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

- **Who gave each answer:** a new test for the list's order and that admins aren't in it; all 1,163 server tests passed when it was written, on 2.7.10 just before its merge. Clicked through in a browser against an isolated test server with made-up answers: the list, a player's page and back, an answer that doesn't exist, and a phone's width.
- **The private part's hooks:** all 1,169 server tests pass with the new private part, and both servers build with it, with the one before and with none. Tried with bots on an isolated stack; afterwards one hook was split in two, which the builds and tests cover but the bots weren't run again for. Not tried with the real client.
