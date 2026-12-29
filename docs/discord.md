# Discord

The game's server is https://discord.gg/YTYWTFDRCD. The invite is in `screens::DISCORD_INVITE`,
`DiscordCommand.Invite`, `tools/discord/dodmg.py`, `tools/build_wiki.py`, the website's pages and
`globalNews.json`. In game, `/discord` opens a window with it.

The bot (`tools/discord/`) runs on the website machine as `bsk-discord`. It asks the account server
for what it posts, and holds no player's connection, so restarting it kicks nobody.

| What | Where | Notes |
|---|---|---|
| Each release, once, pinging the **Updates** role (`/updates`) | #updates | below |
| Players online, the 24-hour peak, 7 days' uptime | #server-status | one message, edited (`/api/app/status`) |
| Marketplace listings, sales, auctions, bids and buy orders | #marketplace | every 30 s from the Redis list `market.feed` (`Marketplace.Announce`, `AnnounceSale`, `AnnounceBid`), up to 15 a message; `market_line` in `dodmg.py` words each kind |
| Hard Mode deaths of 1,500 base fame or more (`HardMode.DiscordFame`) | #hall-of-iron | from `hardmode.deaths` |
| The servers' notices for staff | `DISCORD_STAFF_CHANNEL`, a private channel made by hand | nothing goes in a channel @everyone can see |
| `/status`, `/online`, `/wiki <term>`, `/play` | anywhere | |
| `/link`, `/account`, `/resetpassword`, `/unlink` | answered privately | "Linked accounts", below |

- **Settings:** `deploy/discord.local.env` in the main checkout (git-ignored; the `DISCORD_ENV` secret):
  `DISCORD_TOKEN` and the server's ids, which `setup_server.py --apply` writes in. A deploy without the
  file keeps the settings on the VPS (`/opt/bsk/discord/discord.env`) and still updates the bot's code.
  After changing the file (the token, ids from `setup_server.py`), set the `DISCORD_ENV` secret from
  it too, then deploy: GitHub's deploys use the secret.
- **Release posts:** the bot reads the game machine's `latest.json` (`BSK_RELEASES`) every minute, which only a
  deploy changes, and posts a version newer than any in `/opt/bsk/discord/state.json` and #updates'
  recent messages. Test publishes and runs on this PC never post.
- **State:** `state.json` also keeps the last id posted of each feed. On its first start the bot only
  notes the newest, so nothing old is posted.

```
python tools\discord\setup_server.py --env deploy\discord.local.env                              # what it would do
python tools\discord\setup_server.py --env deploy\discord.local.env --apply --refresh-messages   # after editing messages/
python tools\discord\bot.py --dry-run                      # the posts and answers, without connecting (--release 2.2.0 for another)
python tools\discord\bot.py --env deploy\discord.local.env --post-release <version> --channel <id>   # a private test channel only
sudo systemctl restart bsk-discord; journalctl -u bsk-discord -n 50     # on the VPS
```

`setup_server.py` makes the server's channels, roles, permissions and the messages in
`tools/discord/messages/`. It only adds and arranges, never deletes, and reuses channels that are there
(`ALIASES`). Don't leave the bot running on this PC beside the VPS's: both would answer commands. For a
quick check, point `DISCORD_STATE` outside the repository.

## Linked accounts

A player may link their game account to their Discord account, for a Potion of Maxy the first time and a
way back in when a password is lost. One Discord account to one game account; guests register first.

- **The steps:** the client's Discord screen asks the account server for a code (`account/discordCode`: 6
  characters, 10 minutes); the player types `/link code:<code>` in the Discord server, and the bot passes
  it on (`discord/link`). Five wrong codes in 10 minutes is the limit.
- **`/resetpassword`** gives a new 12-character password and the account's email, after a confirm button,
  at most once in 10 minutes. `/unlink`, or the client's screen, unlinks.
- **The reward** (`DiscordLinks.RewardItem`) is given once a game account and once a Discord account.
- **Verified:** a linked member has the **Verified** role and their game name as nickname, taken away
  within a minute of unlinking (the set `discord.unlinked`); `/account` puts both back for somebody who
  left and came back. The bot needs Manage Roles and Manage Nicknames, with its own role above Verified
  and Gilded. Discord lets no bot rename the server's owner.
- **Gilded:** a linked member whose pass is Gilded this season has the **Gilded** role
  (`gilded_loop`, `discord/gilded`, every 5 minutes and as a season ends). The bot takes the role only
  from members it gave it to. `bot.py --env <file> --try gilded` prints who has it.
- **The secret:** the bot's requests (`source/App/Controllers/DiscordController.cs`) carry one that
  `deploy.py` makes from the bot's token (`dodmg.link_secret`; or `BSK_LINK_SECRET`) and writes into the
  account server's `server.json`. With none there's no linking, no reminder in the client and no
  #marketplace posts.
- **Redis:** `discordId`, `discordName` and `discordReward` on `account.<id>`; `discord.accounts` (Discord
  id to account id), `discord.rewarded`, `discord.unlinked`; and `discord.code.*`, `.codeFor.*`,
  `.tries.*`, `.reset.*` for 10 minutes. To unlink someone by hand:
  `hdel account.<id> discordId discordName` and `hdel discord.accounts <Discord id>`.
- **Trying it without Discord:** start an isolated stack with `BSK_DISCORD_SECRET=<anything>`, give the bot
  an env file with `BSK_ACCOUNT=http://127.0.0.1:<account port>` and `BSK_LINK_SECRET=<the same>`, and run
  `python tools\discord\bot.py --env <file> --as-member 111:alice --try "link ABC234"` (also `account`,
  `resetpassword`, `unlink`). The client's `--screen discord-code` shows a code.
