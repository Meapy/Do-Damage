using System;
using System.Linq;
using Newtonsoft.Json;
using Shared;
using Shared.database;
using Shared.isc.data;
using Xunit;

namespace Tests
{
    public class StaffOnlineTests
    {
        // as the account server gets it: over the servers' channel
        private static ServerInfo Server(string name, bool adminOnly, params PlayerInfo[] players)
        {
            var info = new ServerInfo { name = name, type = ServerType.World, adminOnly = adminOnly };
            foreach (var player in players)
                info.playerList.Add(player);
            return JsonConvert.DeserializeObject<ServerInfo>(JsonConvert.SerializeObject(info));
        }

        private static PlayerInfo In(int id, string world, bool hidden = false) =>
            new() { AccountId = id, Name = "P" + id, WorldInstance = 5, WorldName = "id of " + world, WorldDisplay = world, Hidden = hidden };

        private static PlayerInfo ComingIn(int id) => new() { AccountId = id, Name = "P" + id, WorldInstance = -1 };

        [Fact]
        public void EveryoneIsListedWithTheirWorldAndServer()
        {
            var online = StaffOnline.Of(new[]
            {
                Server("Europe 2", false, In(1, "Nexus"), In(2, "Snake Pit", hidden: true), ComingIn(3)),
                Server("Testing", true, In(4, "Vault")),
                new ServerInfo { name = "Account", type = ServerType.Account }
            }).OrderBy(player => player.AccountId).ToArray();

            Assert.Equal(new[]
            {
                new StaffOnline(1, "Europe 2", false, "Nexus", false),
                new StaffOnline(2, "Europe 2", false, "Snake Pit", true),
                new StaffOnline(3, "Europe 2", false, null, false),
                new StaffOnline(4, "Testing", true, "Vault", false)
            }, online);
        }

        [Fact]
        public void SomebodyOnTwoServersInAHandOverIsListedOnceWhereTheyAreInAWorld()
        {
            var old = Server("Europe 2", false, In(1, "Nexus"), ComingIn(2));
            var next = Server("Europe 2", false, ComingIn(1), In(2, "Vault"));
            foreach (var servers in new[] { new[] { old, next }, new[] { next, old } })
            {
                var online = StaffOnline.Of(servers).ToDictionary(player => player.AccountId, player => player.World);
                Assert.Equal(2, online.Count);
                Assert.Equal("Nexus", online[1]);
                Assert.Equal("Vault", online[2]);
            }
        }

        [Fact]
        public void TheirCharacterAndSinceWhenTheyAreOnComeAlong()
        {
            var player = In(1, "Nexus");
            (player.Class, player.Level, player.Since) = (0x0300, 17, 1798300000);
            var online = StaffOnline.Of(new[] { Server("Europe 2", false, player, In(2, "Nexus")) }).ToDictionary(p => p.AccountId);
            Assert.Equal((0x0300, 17), (online[1].Class, online[1].Level));
            Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1798300000).UtcDateTime, online[1].Since);
            // from a server older than that
            Assert.Null(online[2].Since);
        }

        [Fact]
        public void AWorldWithoutItsShownNameFromAnOlderServerHasItsOwn()
        {
            var player = In(1, null);
            player.WorldName = "Nexus";
            Assert.Equal("Nexus", StaffOnline.Of(new[] { Server("Europe 2", false, player) }).Single().World);
        }
    }
}
