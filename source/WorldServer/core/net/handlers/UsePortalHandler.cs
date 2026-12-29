using System.Collections.Generic;
using Shared;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;

namespace WorldServer.core.net.handlers
{
    public class UsePortalHandler : IMessageHandler
    {
        private const string PORTAL_TO_NEXUS = "Portal To Nexus";
        private const string NEXUS_PORTAL = "Nexus Portal";
        private const string TOMB_PORTAL_OF_COWARDICE = "Tomb Portal of Cowardice";
        private const string PORTAL_OF_COWARDICE = "Portal of Cowardice";
        private const string GLOWING_PORTAL_OF_COWARDICE = "Glowing Portal of Cowardice";
        private const string RANDOM_REALM_PORTAL = "Random Realm Portal";
        private const string REALM_PORTAL = "Realm Portal";
        private const string GLOWING_REALM_PORTAL = "Glowing Realm Portal";

        public override MessageId MessageId => MessageId.USEPORTAL;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var player = client.Player;
            if (player == null || player?.World == null || client?.Player?.World is TestWorld)
                return;

            var objectId = rdr.ReadInt32();

            var portal = player.World.GetEntity(objectId) as Portal;
            if (portal == null)
                return;

            World world;
            string dungeonName;

            // a second Nexus's (an admin's copy) Arena portal leads to the real Nexus's Arena, as /arena does
            if (player.World is worlds.impl.NexusWorld { IsMain: false } && portal.ObjectDesc.IdName == worlds.impl.doomed.DoomedWorlds.ArenaPortal)
            {
                worlds.impl.doomed.DoomedWorlds.JoinArena(player);
                return;
            }

            if (portal.GuildHallPortal)
            {
                GuildHallWorld.Open(player);
                return;
            }

            var sealedWhy = SealedDungeons.WhyDungeon(portal.PortalDescr?.DungeonName);
            if (sealedWhy != null && !client.Account.Admin)
            {
                player.SendError(sealedWhy);
                return;
            }

            if (portal.Locked)
            {
                player.SendError(portal.LockedHint ?? "This portal is locked. Use its incantation beside it to open it.");
                return;
            }

            if (!portal.Usable)
            {
                player.SendInfo("Portal is unusable!");
                return;
            }

            // the Crucible: round 50 of the Arena, or a Gilded Realm Pass (CrucibleAccess)
            if (portal.PortalDescr?.DungeonName == Shared.crucible.CrucibleRules.WorldName
                && !worlds.impl.crucible.CrucibleAccess.MayEnter(client, out var lockedWhy))
            {
                player.SendError(lockedWhy);
                return;
            }

            // the Lair of Draconis's teleporters: to a dragon's room and back, in the same world
            if (player.World is DraconisWorld lair && lair.Teleport(player, portal))
                return;

            WorldServer.core.worlds.impl.doomed.DoomedWorlds.RefreshPortal(portal);
            world = portal.WorldInstance;
            if (world == null)
            {
                switch (portal.ObjectDesc.IdName)
                {
                    case PORTAL_TO_NEXUS:
                    case NEXUS_PORTAL:
                        world = player.GameServer.WorldManager.Nexus;
                        player.Reconnect(world);
                        break;
                    case TOMB_PORTAL_OF_COWARDICE:
                    case PORTAL_OF_COWARDICE:
                    case GLOWING_PORTAL_OF_COWARDICE:
                        // back the way you came: to the realm a dungeon was opened in (Realm 2 once
                        // that has closed or filled up), else (opened in the Nexus, or in another
                        // dungeon) to the Nexus
                        world = player.World.ParentWorld is RealmWorld from ? (HasRoom(from) ? from : ToRealm2(player)) : null;
                        if (world == null)
                            world = player.GameServer.WorldManager.Nexus;
                        player.Reconnect(world);
                        break;
                    case RANDOM_REALM_PORTAL:
                    case REALM_PORTAL:
                    case GLOWING_REALM_PORTAL:
                        world = ToRealm2(player);
                        if (world == null)
                            world = player.GameServer.WorldManager.Nexus;
                        player.Reconnect(world);
                        break;
                }

                if (world != null)
                    return;
            }

            if (world != null)
            {
                if (world.IsPlayersMax())
                {
                    player.SendError("Dungeon is full.");
                    return;
                }

                player.Reconnect(world);
                return;
            }

            dungeonName = portal.PortalDescr.DungeonName;
            if (string.IsNullOrEmpty(dungeonName))
            {
                player.SendError($"[Bug] Portal \"{portal.ObjectDesc.IdName}\" has no destination.");
                return;
            }

            // The world is built off this thread (CreateNewWorldAsync), so opening a dungeon no
            // longer freezes everyone here. Players who use the portal meanwhile go in with the
            // first, unless everyone gets their own instance.
            var resource = player.GameServer.Resources.GameData.GetWorld(dungeonName);
            var shared = resource != null && !resource.CreateInstance && resource.Instance != WorldResourceInstanceType.Vault;
            if (shared && portal.Opening != null)
            {
                if (!portal.Opening.Contains(player))
                    portal.Opening.Add(player);
                return;
            }

            var waiting = new List<Player> { player };
            if (shared)
                portal.Opening = waiting;

            portal.GameServer.WorldManager.CreateNewWorldAsync(dungeonName, player.World, built =>
            {
                if (shared)
                    portal.Opening = null;

                if (built == null)
                {
                    foreach (var p in waiting)
                        p.SendError($"[Bug] Unable to create: {dungeonName}");
                    return;
                }

                if (shared && !built.CreateInstance)
                    portal.WorldInstance = built;

                foreach (var p in waiting)
                    Enter(p, built, portal);
            });
        }

        /// <summary>Where every Realm Portal leads: the Realm 2 the dungeon was opened in (a key's too)
        /// while that's open and has room, else the Nexus's; null while there's none to go to.</summary>
        private static World ToRealm2(Player player)
        {
            if (player.World.ParentWorld is Realm2World opened && HasRoom(opened))
                return opened;
            var open = player.GameServer.WorldManager.Nexus.PortalMonitor.Realm2();
            return open != null && HasRoom(open) ? open : null;
        }

        private static bool HasRoom(RealmWorld realm) => !realm.Closed && !realm.Deleted && !realm.IsPlayersMax();

        /// <summary>Into a world just built for this portal, if the player is still beside it.</summary>
        private static void Enter(Player player, World world, Portal portal)
        {
            if (player.Client == null || player.Dead || player.World != portal.World)
                return;

            if (world.IdName == "Trial of Souls")
            {
                if (player.Client.Character.CompletedTrialOfSouls)
                {
                    player.SendError($"You have already completed the trial of souls");
                    return;
                }

                if (player.GetMaxedStats() != 8)
                {
                    player.SendError($"You must be 8/8 to enter this dungeon");
                    return;
                }
            }

            if (world.InstanceType == WorldResourceInstanceType.Vault)
                (world as VaultWorld).SetOwner(player.AccountId);
            player.Reconnect(world);

            if (player.Pet != null)
                player.World.LeaveWorld(player.Pet);
        }
    }
}
