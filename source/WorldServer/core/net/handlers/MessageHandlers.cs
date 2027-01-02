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

        // Whether the player may take items out of this entity's slots: their own inventory, or a
        // bag or chest within a tile of them that is theirs or everyone's (as InvSwap allows).
        // Other players, enemies and bags out of reach or soulbound to someone else are not.
        public static bool CanTakeFrom(Player player, Entity entity)
        {
            if (entity == player)
                return true;
            if (!(entity is Container container))
                return false;
            if (TakeRefusal(player, container) != null)
                return false;
            // Hard Mode: its own bags only, and a bag tied to one is its alone (HardModeRules)
            if (!HardModeRules.MayOpen(player, container, out _))
                return false;
            var dx = entity.X - player.X;
            var dy = entity.Y - player.Y;
            return dx * dx + dy * dy <= 1;
        }

        // Why what's in this bag or chest isn't the player's to take or use, wherever they stand (Hard
        // Mode's rules aside): "" for no words, null when it is.
        public static string TakeRefusal(Player player, Container container)
        {
            if (container.BagOwners.Length > 0 && !container.BagOwners.Contains(player.AccountId))
                return "";
            // the guild vault: members and up
            if (GuildHallWorld.IsVaultChest(container))
                return ((GuildHallWorld)container.World).Refusal(player, takes: true);
            // the Nexus's shared vault chests: registered accounts only
            if (NexusWorld.IsVaultChest(container) && !NexusWorld.MayTakeFromVault(player))
                return NexusWorld.GUEST_VAULT_REFUSAL;
            return null;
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
