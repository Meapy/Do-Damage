using System;
using System.Linq;
using Shared;
using Shared.database;
using Shared.isc;
using Shared.isc.data;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.miscfile
{
    public sealed class ChatManager
    {
        private readonly GameServer GameServer;

        public ChatManager(GameServer gameServer) => GameServer = gameServer;

        /// <summary>Records a line for the staff dashboard's Chat tab.</summary>
        public void Log(string channel, Player src, string text, int to = 0, string toName = null, int group = 0, string groupName = null) =>
            ChatLog.Add(GameServer.Database.Conn, new ChatLine
            {
                Channel = channel,
                From = src.AccountId,
                Name = src.Name,
                To = to,
                ToName = toName,
                Group = group,
                GroupName = groupName,
                World = src.World?.GetDisplayName(),
                Server = GameServer.Configuration.serverInfo.name,
                Text = text
            });

        private static string NameTag(string title)
        {
            title = title?.Trim();
            return string.IsNullOrEmpty(title) ? "" : $"[{title}] ";
        }

        public void ServerAnnounce(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            foreach (var client in GameServer.ConnectionManager.Clients.Keys)
                if (client.Player != null)
                    client.Player.AnnouncementReceived(text);
        }

        public void Announce(Player player, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            foreach (var client in GameServer.ConnectionManager.Clients.Keys)
                if (client.Player != null)
                    client.Player.AnnouncementReceived(text, player.Name);
        }

        /// <summary>A Realm line to every player on this server, but those in <paramref name="except"/>.</summary>
        public void Realm(string text, World except = null)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            foreach (var client in GameServer.ConnectionManager.Clients.Keys)
                if (client.Player is { } player && (except == null || player.World != except))
                    player.RealmRecieved(text);
        }

        public void Arena(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            foreach (var client in GameServer.ConnectionManager.Clients.Keys)
                if (client.Player != null)
                    client.Player.ArenaRecieved(text);
        }

        public void AnnounceLoot(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            foreach (var client in GameServer.ConnectionManager.Clients.Keys)
                if (client.Player != null)
                    client.Player.SendLootNotif(text);
        }

        public bool Guild(Player src, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            Log(ChatLog.Guild, src, text, group: src.Client.Account.GuildId, groupName: src.Guild);
            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.Guild,
                Instance = GameServer.InstanceId,
                ObjectId = src.Id,
                Stars = src.Stars,
                Hard = src.HardModeStat,
                From = src.Client.Account.AccountId,
                To = src.Client.Account.GuildId,
                Text = text
            });

            return true;
        }

        /// <summary>/all: a line to every player on every world server (the local one included).</summary>
        public bool All(Player src, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            Log(ChatLog.All, src, text);
            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.All,
                Instance = GameServer.InstanceId,
                ObjectId = src.Id,
                Stars = src.Stars,
                Hard = src.HardModeStat,
                From = src.Client.Account.AccountId,
                Text = text
            });

            return true;
        }

        /// <summary>A new Marketplace listing (Marketplace.Announce), to every player on every world server.</summary>
        public void MarketListed(int sellerId, string text)
        {
            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.Market,
                Instance = GameServer.InstanceId,
                From = sellerId,
                Text = text
            });
        }

        public void HelpCall(Player src)
        {
            Log(ChatLog.Help, src, src.World.GetDisplayName());
            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.HelpCall,
                Instance = GameServer.InstanceId,
                ObjectId = src.Id,
                Stars = src.Stars,
                Hard = src.HardModeStat,
                From = src.Client.Account.AccountId,
                Text = src.World.GetDisplayName()
            });
        }

        public void Initialize()
        {
            GameServer.InterServerManager.AddHandler<ChatMsg>(Channel.Chat, HandleChat);
            GameServer.InterServerManager.AddHandler<AnnounceMsg>(Channel.Announce, HandleAnnounce);
            GameServer.InterServerManager.NewServer += AnnounceNewServer;
            GameServer.InterServerManager.ServerQuit += AnnounceServerQuit;
        }

        public void Oryx(World world, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            world.Broadcast(new Text()
            {
                BubbleTime = 0,
                NumStars = -1,
                Name = "#Oryx the Mad God",
                Txt = text
            });
        }

        public bool Party(Player src, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            Log(ChatLog.Party, src, text, group: src.Client.Account.PartyId);
            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.Party,
                Instance = GameServer.InstanceId,
                ObjectId = src.Id,
                Stars = src.Stars,
                Hard = src.HardModeStat,
                From = src.Client.Account.AccountId,
                To = src.Client.Account.PartyId,
                Text = text,
                SrcIP = src.Client.IpAddress
            });

            return true;
        }

        public void Say(Player player, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            if (player == null)
            {
                Console.WriteLine("[Say] player is null");
                return;
            }

            var nameTag = NameTag(player.Client.Account.Title);
            // Definiujemy domyślne kolory
            var nameColor = player.ColorNameChat != 0 ? player.ColorNameChat : 0x123456;
            var textColor = player.ColorChat != 0 ? player.ColorChat : 0xFFFFFF;

            // Specjalne kolory dla Admina
            if (player.Client.Account.Admin)
            {
                nameColor = 0xF52476; // różowy
                textColor = 0xDF63FD; // różowy
            }
            // Opcjonalnie: Specjalne kolory dla Moderatora
            else if (player.Client.Account.Rank == (int)RankingType.Moderator)
            {
                if (string.IsNullOrEmpty(NameTag(player.Client.Account.Title)))
                    nameTag = "[!] ";
                nameColor = 0x00FF00; // Zielony nick
                textColor = 0xFFFFFF; // Biały tekst
            }

            // a ghost's words come pale, from beyond (Player.Grave.cs)
            if (player.Ghost && !player.Client.Account.Admin)
            {
                nameColor = 0x8FA3E8;
                textColor = 0xC4D0F5;
            }

            var tp = new Text()
            {
                Name = $"{nameTag}{player.Name}",
                ObjectId = player.Id,
                NumStars = player.Stars,
                HardMarks = player.HardModeStat,
                BubbleTime = 5,
                Recipient = "",
                Txt = text,
                NameColor = nameColor,
                TextColor = textColor,
                Title = player.Pass != null && player.Pass.ShowsTitle ? Text.TitleGilded : (byte)0
            };

            Log(ChatLog.Local, player, text);
            // a player who is leaving has no account any more: skip them
            SendTextPacket(player, tp, p => p.Client.Account is { } account && !account.IgnoreList.Contains(player.AccountId));
        }

        public bool SendInfo(int target, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.Info,
                Instance = GameServer.InstanceId,
                To = target,
                Text = text
            });

            return true;
        }

        public void Dispose()
        {
            GameServer.InterServerManager.NewServer -= AnnounceNewServer;
            GameServer.InterServerManager.ServerQuit -= AnnounceServerQuit;
        }

        public bool Tell(Player src, string target, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            var id = GameServer.Database.ResolveId(target);

            if (id == 0)
                return false;

            // staff who wrote to them on the dashboard read the answer there, in the game or not
            var answer = ChatLog.MayAnswer(GameServer.Database.Conn, id, src.AccountId);
            if (!answer && !GameServer.Database.AccountLockExists(id))
                return false;

            var acc = GameServer.Database.GetAccount(id);
            if (acc == null)
                return false;

            if (acc.Hidden && !answer)
                return false;

            GameServer.InterServerManager.Publish(Channel.Chat, new ChatMsg()
            {
                Type = ChatType.Tell,
                Instance = GameServer.InstanceId,
                ObjectId = src.Id,
                Stars = src.Stars,
                Hard = src.HardModeStat,
                From = src.Client.Account.AccountId,
                To = id,
                Text = text,
                SrcIP = src.Client.IpAddress
            });

            // not in the server's log file, which is never cleared
            Log(ChatLog.Tell, src, text, id, acc.Name);
            return true;
        }

        // Another world server came or went. Not the account server (restarted by every deploy),
        // nor a world server of this one's name: the other half of a hand-over (an update or the
        // scheduled restart), which players don't need to hear about; nor an admin-only one (Testing).
        private bool WorthAnnouncing(ServerInfo info) =>
            info != null && info.type == ServerType.World && !info.adminOnly && info.name != GameServer.Configuration.serverInfo.name;

        private void AnnounceNewServer(object sender, EventArgs e)
        {
            var networkMsg = (InterServerEventArgs<NetworkMsg>)e;

            if (!WorthAnnouncing(networkMsg.Content.Info))
                return;

            ServerAnnounce($"A new server has come online: {networkMsg.Content.Info.name}");
        }

        private void AnnounceServerQuit(object sender, EventArgs e)
        {
            var networkMsg = (InterServerEventArgs<NetworkMsg>)e;

            if (!WorthAnnouncing(networkMsg.Content.Info))
                return;

            ServerAnnounce($"Server, {networkMsg.Content.Info.name}, is no longer online.");
        }

        private void HandleAnnounce(object sender, InterServerEventArgs<AnnounceMsg> e)
        {
            var user = e.Content.User;
            var message = e.Content.Message;
            var messageTemplate = $"({DateTime.UtcNow:hh:mm:ss}) Staff {user} says: {message}";
            var clients = GameServer.ConnectionManager.Clients
                .Keys.Where(_ => _.Player != null);
            foreach (var client in clients)
                client.SendPacket(new Text()
                {
                    ObjectId = -1,
                    BubbleTime = 10,
                    NumStars = 70,
                    Name = "Announcer",
                    Recipient = client.Player.Name,
                    Txt = messageTemplate
                });
        }

        private void HandleChat(object sender, InterServerEventArgs<ChatMsg> e)
        {
            switch (e.Content.Type)
            {
                case ChatType.Tell:
                    {
                        var from = GameServer.Database.ResolveIgn(e.Content.From);
                        var fromAccount = GameServer.Database.GetAccount(e.Content.From);
                        if (fromAccount != null)
                            from = NameTag(fromAccount.Title) + from;
                        var to = GameServer.Database.ResolveIgn(e.Content.To);
                        var dummies = GameServer.ConnectionManager.Clients
                            .Keys.Where(_ => _.Player != null && _.Account != null
                                && !_.Account.IgnoreList.Contains(e.Content.From)
                                && (_.Account.AccountId == e.Content.From || _.Account.AccountId == e.Content.To || _.Account.IP == e.Content.SrcIP));
                        foreach (var dummy in dummies)
                            dummy.Player.TellReceived(
                                e.Content.Instance == GameServer.InstanceId
                                    ? e.Content.ObjectId
                                    : -1,
                                e.Content.Stars,
                                e.Content.Admin,
                                from,
                                to,
                                e.Content.Text,
                                e.Content.Hard
                            );
                    }
                    break;

                case ChatType.Info:
                    {
                        var to = GameServer.Database.GetAccount(e.Content.To);
                        var dummies = GameServer.ConnectionManager.Clients
                            .Keys.Where(_ => _.Player != null && _.Account.AccountId == to.AccountId);
                        foreach (var dummy in dummies)
                            dummy.Player.SendInfo(e.Content.Text);
                    }
                    break;

                case ChatType.HelpCall:
                    {
                        var from = GameServer.Database.ResolveIgn(e.Content.From);
                        var fromAccount = GameServer.Database.GetAccount(e.Content.From);
                        if (fromAccount != null)
                            from = NameTag(fromAccount.Title) + from;
                        var clients = GameServer.ConnectionManager.Clients.Keys
                            .Where(client => client.Player != null
                                && client.Account != null
                                && !client.Account.IgnoreList.Contains(e.Content.From));
                        foreach (var client in clients)
                            client.Player.HelpCallReceived(from, e.Content.Stars, e.Content.Text, e.Content.Hard);
                    }
                    break;

                case ChatType.All:
                    {
                        var from = GameServer.Database.ResolveIgn(e.Content.From);
                        var fromAccount = GameServer.Database.GetAccount(e.Content.From);
                        if (fromAccount != null)
                            from = NameTag(fromAccount.Title) + from;
                        var clients = GameServer.ConnectionManager.Clients.Keys
                            .Where(client => client.Player != null
                                && client.Account != null
                                && !client.Account.IgnoreList.Contains(e.Content.From));
                        foreach (var client in clients)
                            client.Player.AllReceived(e.Content.Stars, from, e.Content.Text, e.Content.Hard);
                    }
                    break;

                case ChatType.Local:
                    {
                        var account = GameServer.Database.GetAccount(e.Content.From);
                        var world = GameServer.WorldManager.GetWorld(e.Content.To);
                        if (account == null || world == null)
                            return;
                        var line = new Text()
                        {
                            Name = NameTag(account.Title) + account.Name,
                            ObjectId = -1,
                            NumStars = e.Content.Stars,
                            Recipient = "",
                            Txt = e.Content.Text,
                            // staff's pink, as Say has it
                            NameColor = 0xF52476,
                            TextColor = 0xDF63FD
                        };
                        world.Post(() => world.ForeachPlayer(player =>
                        {
                            if (player?.Client?.Account is { } to && !to.IgnoreList.Contains(account.AccountId))
                                player.Client.SendPacket(line);
                        }));
                    }
                    break;

                case ChatType.Market:
                    {
                        var clients = GameServer.ConnectionManager.Clients.Keys
                            .Where(client => client.Player != null
                                && client.Account != null
                                && !client.Account.IgnoreList.Contains(e.Content.From));
                        foreach (var client in clients)
                            client.Player.SendMarketNotif(e.Content.Text);
                    }
                    break;

                case ChatType.Guild:
                    {
                        var from = GameServer.Database.ResolveIgn(e.Content.From);
                        var fromAccount = GameServer.Database.GetAccount(e.Content.From);
                        if (fromAccount != null)
                            from = NameTag(fromAccount.Title) + from;
                        var dummies = GameServer.ConnectionManager.Clients
                            .Keys.Where(_ => _.Player != null && _.Account != null
                                && !_.Account.IgnoreList.Contains(e.Content.From)
                                && _.Account.GuildId > 0
                                && _.Account.GuildId == e.Content.To);
                        foreach (var dummy in dummies)
                            dummy.Player.GuildReceived(
                                e.Content.Instance == GameServer.InstanceId
                                    ? e.Content.ObjectId
                                    : -1,
                                e.Content.Stars,
                                from,
                                e.Content.Text,
                                e.Content.Hard
                            );
                    }
                    break;

                case ChatType.Party:
                    {
                        var from = GameServer.Database.ResolveIgn(e.Content.From);
                        var fromAccount = GameServer.Database.GetAccount(e.Content.From);
                        if (fromAccount != null)
                            from = NameTag(fromAccount.Title) + from;
                        var dummies = GameServer.ConnectionManager.Clients
                            .Keys.Where(_ => _.Player != null && _.Account != null
                                && !_.Account.IgnoreList.Contains(e.Content.From)
                                && _.Account.PartyId > 0
                                && _.Account.PartyId == e.Content.To);
                        foreach (var dummy in dummies)
                            dummy.Player.PartyReceived(
                                e.Content.Instance == GameServer.InstanceId
                                    ? e.Content.ObjectId
                                    : -1,
                                e.Content.Stars,
                                from,
                                e.Content.Text,
                                e.Content.Hard
                            );
                    }
                    break;
            }
        }

        private void SendTextPacket(Player src, Text tp, Predicate<Player> predicate)
        {
            src.World.ForeachPlayer(_ =>
            {
                if (_ == null || _.Client == null)
                    return;

                if (predicate(_))
                    _.Client.SendPacket(tp);
            });
            StaticLogger.Instance.Info($"[{src.World.IdName}({src.World.Id})] <{src.Name}> {tp.Txt}");
        }
    }
}
