using Microsoft.AspNetCore.Mvc;
using Shared;
using Shared.champions;
using Shared.database;
using Shared.isc;
using Shared.isc.data;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;

namespace App.Controllers
{
    // The Chat tab: what's said in the game, kept by ChatService.
    public sealed partial class AdminDashboardController
    {
        private const int ChatPage = 100;
        // as long as a line typed in the game (PlayerTextHandler)
        private const int ChatLength = 512;

        // Lines of the chat, oldest first: those after the id given (what an open page asks for every
        // two seconds), else the newest before the other. "last" is the id to ask after next.
        [HttpGet("chat")]
        public IActionResult Chat([FromQuery] long? after = null, [FromQuery] long before = 0, [FromQuery] string channels = null,
            [FromQuery] string q = null, [FromQuery] int a = 0, [FromQuery] int b = 0)
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            if (q?.Length > 64)
                return BadRequest(new { error = "Search for something shorter." });

            var filter = new ChatFilter
            {
                Channels = channels == null ? null : new HashSet<string>(channels.Split(',', StringSplitOptions.RemoveEmptyEntries)),
                Query = q?.Trim(),
                A = a,
                B = b
            };
            if (after is { } id)
            {
                var (next, last) = _core.Chat.Archive.After(id, filter);
                return Ok(new { lines = next.Select(ChatRow), more = false, last, me = admin.AccountId });
            }
            var page = _core.Chat.Archive.Before(before, filter, ChatPage);
            return Ok(new { lines = page.Lines.Select(ChatRow), more = page.More, last = page.Last, me = admin.AccountId });
        }

        // Every two players who wrote PMs to each other in the days kept, the latest first.
        [HttpGet("chat/conversations")]
        public IActionResult ChatConversations()
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            return Ok(new
            {
                me = admin.AccountId,
                conversations = _core.Chat.Archive.Conversations().Select(talk => new { count = talk.Count, last = ChatRow(talk.Last) })
            });
        }

        // The worlds somebody is in, to write to one of them.
        [HttpGet("chat/worlds")]
        public IActionResult ChatWorlds()
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            return Ok(new
            {
                guild = admin.GuildId > 0 ? _core.Database.GetGuild(admin.GuildId)?.Name : null,
                worlds = WorldsWithPlayers().Select(world => new { server = world.Instance, serverName = world.Server, world = world.Id, name = world.Name, players = world.Players })
            });
        }

        private sealed record ChatWorld(string Instance, string Server, int Id, string Name, int Players);

        private List<ChatWorld> WorldsWithPlayers() => _core.ISManager.GetServerList()
            .Where(server => server.type == Shared.ServerType.World && server.playerList != null)
            .SelectMany(server => ((IEnumerable<PlayerInfo>)server.playerList).Where(player => player.WorldInstance != -1)
                .GroupBy(player => player.WorldInstance)
                .Select(world => new ChatWorld(server.instanceId, server.name, world.Key, world.First().WorldDisplay ?? world.First().WorldName, world.Count())))
            .OrderByDescending(world => world.Players).ThenBy(world => world.Name, StringComparer.Ordinal).ToList();

        // Says something in the game as the admin signed in: to everyone ("all"), their guild ("guild"),
        // a player who's in the game or who wrote to them ("pm", by name), or one world ("local").
        [HttpPost("chat/send")]
        public IActionResult ChatSend([FromForm] string channel, [FromForm] string text, [FromForm] string to = null,
            [FromForm] string server = null, [FromForm] int world = 0)
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            text = string.Concat((text ?? "").Select(c => char.IsControl(c) ? ' ' : c)).Trim();
            if (text.Length == 0)
                return BadRequest(new { error = "Write something first." });
            if (text.Length > ChatLength)
                return BadRequest(new { error = $"That's too long: {ChatLength} characters at most." });

            var db = _core.Database.Conn;
            var line = new ChatLine { Channel = channel, From = admin.AccountId, Name = admin.Name, Text = text, Dashboard = true };
            var message = new ChatMsg
            {
                Instance = _core.ISManager.InstanceId,
                ObjectId = -1,
                Stars = ChampionSweep.Stars(db.HashGetAll($"classStats.{admin.AccountId}")).Stars,
                From = admin.AccountId,
                Text = text,
                // nobody's: a PM also goes to those at the sender's address
                SrcIP = ""
            };
            string target = null;
            switch (channel)
            {
                case ChatLog.All:
                    message.Type = ChatType.All;
                    break;

                case ChatLog.Guild:
                    if (admin.GuildId <= 0)
                        return Conflict(new { error = "You aren't in a guild." });
                    message.Type = ChatType.Guild;
                    message.To = line.Group = admin.GuildId;
                    line.GroupName = _core.Database.GetGuild(admin.GuildId)?.Name;
                    break;

                case ChatLog.Tell:
                    var id = string.IsNullOrWhiteSpace(to) ? 0 : _core.Database.ResolveId(to.Trim());
                    var player = id > 0 ? _core.Database.GetAccount(id) : null;
                    if (player == null || player.IsNull)
                        return NotFound(new { error = "No account has that in-game name." });
                    if (id == admin.AccountId)
                        return BadRequest(new { error = "That's you." });
                    if (!_core.Database.AccountLockExists(id))
                        return Conflict(new { error = $"{player.Name} isn't in the game now." });
                    message.Type = ChatType.Tell;
                    message.To = line.To = id;
                    line.ToName = player.Name;
                    break;

                case ChatLog.Local:
                    var place = WorldsWithPlayers().FirstOrDefault(w => w.Instance == server && w.Id == world);
                    if (place == null)
                        return Conflict(new { error = "Nobody is in that world any more." });
                    message.Type = ChatType.Local;
                    message.To = place.Id;
                    target = place.Instance;
                    line.World = place.Name;
                    line.Server = place.Server;
                    break;

                default:
                    return BadRequest(new { error = "Choose where to write." });
            }

            // one a second, so a stuck key can't flood the game
            if (!db.StringSet($"chat.wait.{admin.AccountId}", 1, TimeSpan.FromSeconds(1), When.NotExists))
                return StatusCode(429, new { error = "One line a second at most." });
            if (channel == ChatLog.Tell)
                ChatLog.LetAnswer(db, admin.AccountId, message.To);
            _core.ISManager.Publish(Shared.isc.Channel.Chat, message, target);
            ChatLog.Add(db, line);
            return Ok(new { ok = true });
        }

        // Whether a player can talk: until when they're muted ("forever" when it has no end), and why
        // they can't be when they can't.
        [HttpGet("chat/mute")]
        public IActionResult ChatMuted([FromQuery] int accountId)
        {
            NoStore();
            if (CurrentAdmin() == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            return Ok(MuteState(accountId > 0 ? _core.Database.GetAccount(accountId) : null));
        }

        // Mutes a player for so many minutes, or with 0 until it's lifted: everyone at their address
        // but admins, as /mute in the game.
        [HttpPost("chat/mute")]
        public IActionResult ChatMute([FromForm] int accountId, [FromForm] int minutes = -1)
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            if (minutes < 0 || minutes > Mutes.MaxMinutes)
                return BadRequest(new { error = "Choose for how long." });
            var account = accountId > 0 ? _core.Database.GetAccount(accountId) : null;
            if (Mutes.Refusal(account) is { } refusal)
                return Conflict(new { error = refusal });

            _core.ISManager.Publish(Shared.isc.Channel.Mute, new MuteMsg
            {
                Ip = account.IP,
                Until = Mutes.Set(_core.Database.Conn, account.IP, minutes, DateTime.UtcNow),
                By = admin.Name,
                Minutes = minutes
            });
            _core.Logger.Info($"Mute: <{admin.Name}> muted <{account.Name}> {Mutes.InWords(minutes)} on the dashboard");
            return Ok(MuteState(account));
        }

        [HttpPost("chat/unmute")]
        public IActionResult ChatUnmute([FromForm] int accountId)
        {
            NoStore();
            var admin = CurrentAdmin();
            if (admin == null)
                return Unauthorized(new { error = "Admin sign-in required." });
            var account = accountId > 0 ? _core.Database.GetAccount(accountId) : null;
            if (account == null || account.IsNull)
                return NotFound(new { error = "That account no longer exists." });
            if (Mutes.Lift(_core.Database.Conn, account.IP))
            {
                _core.ISManager.Publish(Shared.isc.Channel.Mute, new MuteMsg { Ip = account.IP, By = admin.Name });
                _core.Logger.Info($"Mute: <{admin.Name}> unmuted <{account.Name}> on the dashboard");
            }
            return Ok(MuteState(account));
        }

        private object MuteState(Shared.database.account.DbAccount account)
        {
            var refusal = Mutes.Refusal(account);
            var until = refusal == null ? Mutes.Until(_core.Database.Conn, account.IP, DateTime.UtcNow) : null;
            return new { name = account?.Name, refusal, muted = until != null, forever = until == Mutes.Forever, until = until == Mutes.Forever ? null : until };
        }

        private static object ChatRow(ChatLine line) => new
        {
            id = line.Id,
            at = line.At,
            channel = line.Channel,
            from = line.From,
            name = line.Name,
            to = line.To,
            toName = line.ToName,
            group = line.Group,
            groupName = line.GroupName,
            world = line.World,
            server = line.Server,
            text = line.Text,
            dashboard = line.Dashboard
        };
    }
}
