using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Shared;
using Shared.database.account;
using Shared.database.guild;
using WorldServer.core.commands;
using WorldServer.core;
using WorldServer.core.net.handlers;
using WorldServer.core.net.stats;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using Xunit;

namespace Tests
{
    // Whose items a player may take or use out of a bag or chest (IMessageHandler.TakeRefusal), and
    // that a message is read no further than it goes.
    public class TakingRulesTests : IClassFixture<MarketRedis>
    {
        private readonly MarketRedis _redis;
        public TakingRulesTests(MarketRedis redis) => _redis = redis;

        // a player of this account in the world, with a client that sends nowhere
        private Player Someone(World world, int account, Action<DbAccount> with = null)
        {
            var acc = new DbAccount(_redis.Db, account);
            with?.Invoke(acc);
            var client = Bare<Client>();
            Put(client, "Account", acc);
            Put(client, "Character", Bare<Shared.database.character.DbChar>());
            var player = Bare<Player>();
            Put(player, "Client", client);
            Put(player, "World", world);
            Put(player, "_accountId", new StatTypeValue<int>(player, StatDataType.AccountId, account));
            return player;
        }

        private static Container Chest(World world, object link = null, params int[] owners)
        {
            var chest = Bare<Container>();
            Put(chest, "World", world);
            Put(chest, "DbLink", link);
            Put(chest, "BagOwners", owners);
            return chest;
        }

        [Fact]
        public void ABagIsItsOwnersOrEveryones()
        {
            var world = Bare<World>();
            var owner = Someone(world, 11);
            var other = Someone(world, 12);
            Assert.Null(IMessageHandler.TakeRefusal(owner, Chest(world, null, 11)));
            Assert.Null(IMessageHandler.TakeRefusal(owner, Chest(world, null, 10, 11)));
            Assert.Equal("", IMessageHandler.TakeRefusal(other, Chest(world, null, 11)));
            Assert.Null(IMessageHandler.TakeRefusal(other, Chest(world)));
        }

        [Fact]
        public void TheGuildVaultIsForMembersAndUp()
        {
            var hall = Bare<GuildHallWorld>();
            Put(hall, "GuildId", 5);
            var chest = Chest(hall, new DbGuildChest(_redis.Db, 5, 0));
            Player In(int guild, GuildRank rank) => Someone(hall, 20, a => (a.GuildId, a.GuildRank) = (guild, (int)rank));
            Assert.Contains("Initiates", IMessageHandler.TakeRefusal(In(5, GuildRank.Initiate), chest));
            Assert.Null(IMessageHandler.TakeRefusal(In(5, GuildRank.Member), chest));
            Assert.Null(IMessageHandler.TakeRefusal(In(5, GuildRank.Leader), chest));
            Assert.Contains("members", IMessageHandler.TakeRefusal(In(6, GuildRank.Leader), chest));
            // an Initiate still puts things in
            Assert.Null(hall.Refusal(In(5, GuildRank.Initiate), takes: false));
        }

        [Fact]
        public void GuestsTakeNothingFromTheNexusVault()
        {
            var nexus = Bare<NexusWorld>();
            var chest = Chest(nexus, Bare<Shared.database.vault.DbNexusChest>());
            Assert.Equal(NexusWorld.GUEST_VAULT_REFUSAL, IMessageHandler.TakeRefusal(Someone(nexus, 30, a => a.Guest = true), chest));
            Assert.Null(IMessageHandler.TakeRefusal(Someone(nexus, 31, a => a.Guest = false), chest));
        }

        [Fact]
        public void NoCommandMakesAGuestRegistered()
        {
            var names = typeof(Command).Assembly.GetTypes().Where(t => typeof(Command).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
                .Select(t => ((Command)Activator.CreateInstance(t)).CommandName.ToLowerInvariant()).ToList();
            Assert.Contains("ignore", names);
            Assert.DoesNotContain("imnotguest", names);
        }

        // a message that claims a longer text or list than it holds is read as far as it goes, without
        // the room it claims being set aside
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AMessageIsReadNoFurtherThanItGoes(bool bytes)
        {
            var message = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(500_000_000)).Concat(Encoding.UTF8.GetBytes("abc")).ToArray();
            var rdr = new NetworkReader(new MemoryStream(message));
            var before = GC.GetAllocatedBytesForCurrentThread();
            var read = bytes ? Encoding.UTF8.GetString(rdr.ReadBytes(rdr.ReadInt32())) : rdr.ReadUTF32();
            Assert.Equal("abc", read);
            Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < 100_000);
        }

        [Fact]
        public void AWholeMessageReadsAsItWas()
        {
            var s = new MemoryStream();
            var wtr = new NetworkWriter(s);
            wtr.WriteUTF16("Zażółć");
            wtr.Write(70_000);
            wtr.Write(Enumerable.Repeat((byte)'x', 70_000).ToArray());
            wtr.Write((short)2);
            wtr.Write(new byte[] { 7, 8 });
            wtr.Write(1.5f);
            wtr.Flush();
            var rdr = new NetworkReader(new MemoryStream(s.ToArray()));
            Assert.Equal("Zażółć", rdr.ReadUTF16());
            Assert.Equal(70_000, rdr.ReadUTF32().Length);
            Assert.Equal(new byte[] { 7, 8 }, rdr.ReadBytes(rdr.ReadInt16()));
            Assert.Equal(1.5f, rdr.ReadSingle());
            Assert.Throws<EndOfStreamException>(() => rdr.ReadInt32());
        }

        private static T Bare<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

        private static void Put(object on, string member, object value)
        {
            for (var type = on.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    ?? type.GetField($"<{member}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null)
                    continue;
                field.SetValue(on, value);
                return;
            }
            Assert.Fail($"{on.GetType().Name} has no {member}");
        }
    }
}
