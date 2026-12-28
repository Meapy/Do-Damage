using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.utils;

namespace WorldServer.core.net.handlers
{
    public abstract class IMessageHandler
    {
        public abstract MessageId MessageId { get; }
        public abstract void Handle(Client client, NetworkReader rdr, ref TickTime time);

        public static bool IsAvailable(Client client) => client.GameServer.WorldManager.Nexus.MarketEnabled;

        public static bool IsEnabledOrAdminOnly(Client client)
        {
            var player = client.Player;
            if (player.Client.Account.IsAdmin)
                return true;

            if (player.GameServer.Configuration.serverInfo.adminOnly)
            {
                if (!player.GameServer.IsWhitelisted(player.AccountId))
                {
                    player.SendError("This feature (as of right now) is Admin only!");
                    return false;
                }
            }
            return true;
        }

        // Whether the player may take items out of this entity's slots: their own inventory, or a
        // bag or chest within a tile of them that is theirs or everyone's (as InvSwap allows).
        // Other players, enemies and bags out of reach or soulbound to someone else are not.
        public static bool CanTakeFrom(Player player, Entity entity)
        {
            if (entity == player)
                return true;
            if (!(entity is Container container))
                return false;
            if (container.BagOwners.Length > 0 && !container.BagOwners.Contains(player.AccountId))
                return false;
            // Hard Mode: its own bags only, and a bag tied to one is its alone (HardModeRules)
            if (!HardModeRules.MayOpen(player, container, out _))
                return false;
            // the guild vault: members and up (GuildHallWorld.MayTake)
            if (GuildHallWorld.IsVaultChest(container) && !((GuildHallWorld)container.World).MayTake(player))
                return false;
            // the Nexus's shared vault chests: registered accounts only (NexusWorld.MayTakeFromVault)
            if (NexusWorld.IsVaultChest(container) && !NexusWorld.MayTakeFromVault(player))
                return false;
            var dx = entity.X - player.X;
            var dy = entity.Y - player.Y;
            return dx * dx + dy * dy <= 1;
        }
    }

    public static class MessageHandlers
    {
        private static Dictionary<MessageId, IMessageHandler> Handlers;

        static MessageHandlers()
        {
            Handlers = new Dictionary<MessageId, IMessageHandler>();

            foreach (var type in Assembly.GetAssembly(typeof(IMessageHandler)).GetTypes().Where(_ => _.IsClass && !_.IsAbstract && _.IsSubclassOf(typeof(IMessageHandler))))
            {
                var handler = (IMessageHandler)Activator.CreateInstance(type);
                if (!Handlers.TryAdd(handler.MessageId, handler))
                    StaticLogger.Instance.Error($"Two handlers for {handler.MessageId}: {type.Name} is left out");
            }
        }

        public static IMessageHandler GetHandler(MessageId messageId) => Handlers.TryGetValue(messageId, out var ret) ? ret : null;
    }
}
