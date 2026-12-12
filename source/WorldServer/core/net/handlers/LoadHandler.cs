using System;
using System.Linq;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.net.handlers
{
    public class LoadHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.LOAD;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime tickTime)
        {
            var charId = rdr.ReadInt32();

            if (client.State != ProtocolState.Handshaked)
                return;

            var target = client.GameServer.WorldManager.GetWorld(client.TargetWorld);

            if (target == null)
            {
                client.SendFailure($"Unable to find world: {client.TargetWorld}", FailureMessage.MessageWithDisconnect);
                return;
            }

            client.Character = client.GameServer.Database.LoadCharacter(client.Account, charId);

            if (client.Character == null)
                client.SendFailure("Failed to load character", FailureMessage.MessageWithDisconnect);
            else if (client.Character.Dead)
                client.SendFailure("Character is dead", FailureMessage.MessageWithDisconnect);
            else if (client.GameServer.Resources.GameData.Classes.TryGetValue(client.Character.ObjectType, out var playerDesc) && playerDesc.AdminOnly && !client.Account.Admin)
                client.SendFailure("Class locked", FailureMessage.MessageWithDisconnect);
            else
            {
                // beside the Divine Forge, the Market Broker or the Warcaller if they typed /forge,
                // /market or /warcaller to come here
                var spawn = commands.doomed.ForgeCommand.ArrivalSpot(client.Account.AccountId, target)
                    ?? commands.Command.MarketCommand.ArrivalSpot(client.Account.AccountId, target)
                    ?? commands.Command.WarcallerCommand.ArrivalSpot(client.Account.AccountId, target)
                    ?? target.GetPlayerSpawnPosition();
                var player = client.Player = target.CreateNewPlayer(client, client.Character.ObjectType, spawn.X, spawn.Y);

                client.SendPacket(new CreateSuccessMessage(player.Id, client.Character.CharId));

                if(target is RealmWorld realm)
                    realm.RealmManager.OnPlayerEntered(player);

                client.State = ProtocolState.Ready;
                client.GameServer.ConnectionManager.ClientConnected(client);

                if (target is worlds.impl.VaultWorld vault)
                    vault.OnPlayerEntered(player);

                // what sold or ended on the Marketplace while they were away
                if (target is worlds.impl.NexusWorld)
                    client.GameServer.Marketplace.OnEnterNexus(player);
            }
        }
    }
}
