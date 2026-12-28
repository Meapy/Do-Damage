using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Shared.database;
using Shared.database.account;
using Shared.isc;
using Shared.isc.data;
using Shared.resources;
using WorldServer.core.miscfile;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core
{
    public sealed class ConnectionManager
    {
        private const int CONNECTING_TTL = 15;
        private const int RECON_TTL = 15;

        private readonly GameServer GameServer;

        public ConcurrentDictionary<Client, PlayerInfo> Clients { get; } = new ConcurrentDictionary<Client, PlayerInfo>();
        private ConcurrentDictionary<Client, DateTime> Connecting { get; } = new ConcurrentDictionary<Client, DateTime>();
        private ConcurrentDictionary<int, ReconnectInfo> ReconnectInfo { get; } = new ConcurrentDictionary<int, ReconnectInfo>();

        private long LastTickTime { get; set; }
        private long LastSessionRenewal { get; set; }
        public int MaxPlayerCount { get; set; }

        public ConnectionManager(GameServer gameServer)
        {
            GameServer = gameServer;
            MaxPlayerCount = GameServer.Configuration.serverSettings.maxPlayers;
        }

        // the account's client: the one in a world, when an older connection hasn't gone yet
        public Client FindClient(int accountId) => Best(_ => _.Account?.AccountId == accountId);
        public Client FindClient(string name) => Best(_ => string.Equals(_.Account?.Name, name, StringComparison.InvariantCultureIgnoreCase));
        private Client Best(Func<Client, bool> which) => Clients.Keys.Where(which).MaxBy(_ => _.Player?.World != null);

        public void AddConnection(ConnectionInfo connectionInfo)
        {
            if (connectionInfo == null)
                return;

            if (connectionInfo.Account == null)
            {
                connectionInfo.Client.Disconnect("Account is null in Add()");
                return;
            }

            if (!connectionInfo.Account.NameChosen)
            {
                connectionInfo.Client.SendFailure("Choose a name first!.");
                return;
            }

            if (connectionInfo.Reconnecting || GetPlayerCount() < MaxPlayerCount)
            {
                HandleConnect(connectionInfo);
                return;
            }

            connectionInfo.Client.SendFailure("Server is at max capacity.");
        }

        public void AddReconnect(int accountId, Reconnect rcp)
        {
            if (rcp == null)
                return;

            var rInfo = new ReconnectInfo(rcp.GameId, rcp.Key, DateTime.Now.AddSeconds(RECON_TTL));
            ReconnectInfo[accountId] = rInfo; // the last one is where they were sent
        }

        // A ticket for a player coming from another world server (RemoteVisits): their client
        // reconnects here into world `gameId` with the key returned, as for a hop between worlds.
        public byte[] AddTicket(int accountId, int gameId)
        {
            var key = Guid.NewGuid().ToByteArray();
            ReconnectInfo[accountId] = new ReconnectInfo(gameId, key, DateTime.Now.AddSeconds(RECON_TTL));
            return key;
        }

        public void ClientConnected(Client client)
        {
            Connecting.TryRemove(client, out _); // _ is a discard
            // update PlayerInfo with world data
            var plrInfo = Clients[client];
            plrInfo.WorldInstance = client.Player.World.Id;
            plrInfo.WorldName = client.Player.World.IdName;
            plrInfo.WorldDisplay = client.Player.World.GetDisplayName();
            plrInfo.Class = client.Character.ObjectType;
            plrInfo.Level = client.Player.Level;
        }

        public void HandleConnect(ConnectionInfo connectionInfo)
        {
            var client = connectionInfo.Client;
            var acc = connectionInfo.Account;
            var gameId = connectionInfo.GameId;

            if (connectionInfo.Reconnecting)
            {
                if (acc == null || connectionInfo == null || client == null)
                    return;

                if (!ReconnectInfo.TryRemove(acc.AccountId, out var rInfo))
                {
                    client.SendFailure("Invalid reconnect.", FailureMessage.MessageWithDisconnect);
                    return;
                }

                if (!gameId.Equals(rInfo.Destination))
                {
                    client.SendFailure("Invalid reconnect destination.", FailureMessage.MessageWithDisconnect);
                    return;
                }

                if (!connectionInfo.Key.SequenceEqual(rInfo.Key))
                {
                    client.SendFailure("Invalid reconnect key.", FailureMessage.MessageWithDisconnect);
                    return;
                }
            }
            else
            {
                if (gameId != World.TEST_ID)
                    gameId = World.NEXUS_ID;
            }

            if (!client.GameServer.Database.AcquireLock(acc))
            {
                // disconnect current connected client (if any)
                var otherClients = Clients.Keys.Where(_ => _ == client || _.Account != null && _.Account.AccountId == acc.AccountId);
                foreach (var otherClient in otherClients)
                    otherClient.Disconnect("!client.Manager.Database.AcquireLock(acc)");

                // try again...
                if (!client.GameServer.Database.AcquireLock(acc) && !AwaitOtherServer(acc))
                {
                    client.SendFailure("Account in Use (" + client.GameServer.Database.GetLockTime(acc)?.ToString("%s") + " seconds until timeout)");
                    return;
                }
            }

            acc.Reload(); // make sure we have the latest data
            client.Account = acc;
            client.Rank = acc.Rank;

            // connect client to realm manager
            if (!client.GameServer.ConnectionManager.TryConnect(client))
            {
                client.SendFailure("Failed to connect");
                return;
            }

            var world = client.GameServer.WorldManager.GetWorld(gameId);
            if (connectionInfo.GameId == World.TEST_ID) { // Create new test world
                if (!client.Account.Admin) {
                    client.SendFailure("Only players with admin permissions can make test maps.", FailureMessage.MessageWithDisconnect);
                    return;
                }

                world = client.GameServer.WorldManager.CreateNewWorld("Testing", null, client.GameServer.WorldManager.Nexus);

                var mapFolder = $"{GameServer.Configuration.serverSettings.logFolder}/maps"; // Save map in directory

                if (!Directory.Exists(mapFolder))
                    Directory.CreateDirectory(mapFolder);

                System.IO.File.WriteAllText($"{mapFolder}/{acc.Name}_{DateTime.Now.Ticks}.jm", connectionInfo.MapInfo);

                try {
                    (world as TestWorld).LoadJson(connectionInfo.MapInfo); // Load test map from json
                }
                catch (Exception e) {
                    Console.WriteLine(e);
                }
            }
            else if (world == null || world.Deleted){
                client.SendPacket(new Text() {
                    BubbleTime = 0,
                    NumStars = -1,
                    Name = "*Error*",
                    Txt = "World does not exist."
                });
                world = client.GameServer.WorldManager.GetWorld(World.NEXUS_ID);
            }

            if (!world.CanEnter(client))
            {
                // Client.Reconnect turns most away before they leave; it closed to them on the way (a
                // realm closing, a game starting), or they came from another world server
                client.SendPacket(new Text() {
                    BubbleTime = 0,
                    NumStars = -1,
                    Name = "*Error*",
                    Txt = world.WhyNoEntry()
                });
                world = client.GameServer.WorldManager.GetWorld(World.NEXUS_ID);
            }

            if (world.InstanceType == WorldResourceInstanceType.Vault)
                (world as VaultWorld).SetClient(client);

            var seed = (uint)((long)Environment.TickCount * connectionInfo.GUID.GetHashCode()) % uint.MaxValue;

            client.Random = new ClientRandom(seed);
            client.TargetWorld = world.Id;

            if (!acc.Hidden)
            {
                acc.RefreshLastSeen();
                acc.FlushAsync();
            }

            // send out map info
            var mapSize = (short)Math.Max(world.Map.Width, world.Map.Height);

            client.SendPackets(new OutgoingMessage[]
            {
                new MapInfoMessage()
                {
                    Width = mapSize,
                    Height = mapSize,
                    Music = world.Music,
                    Name = world.IdName,
                    DisplayName = world.DisplayName,
                    Seed = seed,
                    Background = world.Background,
                    Difficulty = world.Difficulty,
                    AllowPlayerTeleport = world.AllowTeleport,
                    ShowDisplays = world.ShowDisplays,
                    DisableShooting = world.DisableShooting,
                    DisableAbilities = world.DisableAbilities
                },
                new AccountListMessage(0, client.Account.LockList.Select(i => i.ToString()).ToArray()),
                new AccountListMessage(1, client.Account.IgnoreList.Select(i => i.ToString()).ToArray())
            });
            client.State = ProtocolState.Handshaked;

            _ = Connecting.TryAdd(client, DateTime.Now.AddSeconds(CONNECTING_TTL));
        }

        // The account is held by another world server: behind the world proxy, the one being
        // replaced, which saves the character and lets go once the client has left it (a
        // hand-over), or an older session there. Ask it to sign the account out and wait.
        private bool AwaitOtherServer(DbAccount acc)
        {
            GameServer.InterServerManager.Publish(Channel.Kick, new KickMsg() { AccountId = acc.AccountId });
            for (var i = 0; i < 50; i++)
            {
                Thread.Sleep(100);
                if (GameServer.Database.AcquireLock(acc))
                    return true;
            }
            return false;
        }

        // Another world server asks: sign this account out here, it is signing in there.
        public void OnKick(object sender, InterServerEventArgs<KickMsg> e)
        {
            if (e.InstanceId == GameServer.InstanceId)
                return;
            foreach (var client in Clients.Keys.Where(_ => _.Account?.AccountId == e.Content.AccountId).ToArray())
                Task.Run(() => client.Disconnect("Signed in on another world server"));
        }

        public int GetPlayerCount() => Clients.Count + ReconnectInfo.Count;

        public void Tick(long time)
        {
            if (time - LastTickTime > 5000)
            {
                LastTickTime = time;

                var dateTime = DateTime.Now;

                // process reconnect timeouts
                foreach (var r in ReconnectInfo.Where(r => DateTime.Compare(r.Value.Timeout, dateTime) < 0))
                    ReconnectInfo.TryRemove(r.Key, out var ignored);

                // process connecting timeouts
                // for those that go through the connection process but never send a Create or Load packet
                foreach (var c in Connecting.Where(c => DateTime.Compare(c.Value, dateTime) < 0))
                    Connecting.TryRemove(c.Key, out var ignored);

                // what the staff dashboard shows of who's online
                foreach (var (client, info) in Clients)
                    if (client.Player is { } player)
                        info.Level = player.Level;
                if (time - LastSessionRenewal > PlaySession.RenewEvery.TotalMilliseconds)
                {
                    LastSessionRenewal = time;
                    PlaySession.Renew(GameServer.Database.Conn, Clients.Values.Select(info => info.AccountId));
                }
            }
        }


        public bool TryConnect(Client client)
        {
            if (client?.Account == null)
                return false;

            var playerInfo = new PlayerInfo()
            {
                AccountId = client.Account.AccountId,
                GuildId = client.Account.GuildId,
                Name = client.Account.Name,
                WorldInstance = -1,
                Since = PlaySession.Begin(GameServer.Database.Conn, client.Account.AccountId, DateTime.UtcNow)
            };

            Clients[client] = playerInfo;

            // recalculate usage statistics
            var serverInfo = GameServer.Configuration.serverInfo;
            serverInfo.players = GetPlayerCount();
            serverInfo.maxPlayers = MaxPlayerCount;
            serverInfo.playerList.Add(playerInfo);
            return true;
        }

        public void Disconnect(Client client)
        {
            var player = client.Player;
            player?.World?.LeaveWorld(player);

            Clients.TryRemove(client, out var playerInfo);

            // recalculate usage statistics
            var serverInfo = GameServer.Configuration.serverInfo;
            serverInfo.players = GetPlayerCount();
            serverInfo.maxPlayers = MaxPlayerCount;
            serverInfo.playerList.Remove(playerInfo);
        }
    }
}
