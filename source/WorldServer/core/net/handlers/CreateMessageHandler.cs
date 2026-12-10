using Shared;
using Shared.database;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;
using Shared.database.character;
using Shared.database.leaderboard;
using System;
using WorldServer.core.worlds;

namespace WorldServer.core.net.handlers
{
    public sealed class CreateMessageHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.CREATE;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var classType = rdr.ReadUInt16();
            var skinType = rdr.ReadUInt16();
            // flags, from a newer client: bit 0, a Hard Mode character (HardModeRules); an older
            // client sends none and makes an ordinary one
            var flags = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 ? rdr.ReadByte() : 0;
            var hardMode = (flags & 1) != 0;

            if (client.State != ProtocolState.Handshaked)
                return;

            var status = client.GameServer.Database.CreateCharacter(client.Account, classType, skinType, out DbChar character, hardMode);
            if (status == DbCreateStatus.OK && !client.Account.IsAdmin)
                WorldServer.core.WeeklyStats.Count(DbWeeklyStats.CharactersCreated);

            if (status == DbCreateStatus.ReachCharLimit)
            {
                client.SendFailure("Too many characters", FailureMessage.MessageWithDisconnect);
                return;
            }

            if (status == DbCreateStatus.SkinUnavailable)
            {
                client.SendFailure("Skin unavailable", FailureMessage.MessageWithDisconnect);
                return;
            }

            if (status == DbCreateStatus.Locked)
            {
                client.SendFailure("Class locked", FailureMessage.MessageWithDisconnect);
                return;
            }

            client.Character = character;

            var target = client.GameServer.WorldManager.GetWorld(client.TargetWorld);
            if (target == null)
                target = client.GameServer.WorldManager.GetWorld(-2); // return to nexus


            var spawn = target.GetPlayerSpawnPosition();
            var player = client.Player = target.CreateNewPlayer(client, client.Character.ObjectType, spawn.X, spawn.Y);

            client.SendPacket(new CreateSuccessMessage(player.Id, client.Character.CharId));

            if (target is RealmWorld realm)
                realm.RealmManager.OnPlayerEntered(player);

            client.State = ProtocolState.Ready;
            client.GameServer.ConnectionManager.ClientConnected(client);

            //client.Player?.PlayerUpdate.SendUpdate();
        }
    }
}
