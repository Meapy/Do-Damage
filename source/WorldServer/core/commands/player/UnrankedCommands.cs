using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NLog;
using Shared;
using Shared.champions;
using Shared.database;
using Shared.database.account;
using Shared.database.party;
using Shared.isc.data;
using Shared.resources;
using Shared.utils;
using WorldServer.core.net.stats;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.impl.doomed;
using WorldServer.logic.loot;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;
using WorldServer.networking.packets.outgoing.party;
using WorldServer.utils;

namespace WorldServer.core.commands.player
{

    internal class RemovePetcommand : Command
    {
        public override string CommandName => "removepet";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.PetId != 0 && !player.RoomForPetStone(player.PetId))
                // its food rides in the stone's slot: the gift chest would lose it
                player.SendError("Make room in your inventory for your pet's stone first.");
            else if (player.PetId != 0)
                // the generator was used up: it comes back (with the food it has eaten), so the pet isn't lost
                player.RemovePet();
            else
                player.SendError("You do not have a pet");
            return true;
        }
    }

    internal class FixPotscommand : Command
    {
        public override string CommandName => "fixpots";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.Client.Account.StoredPotions == null)
            {
                player.Client.Account.StoredPotions = new int[8];
                player.Client.Account.FlushAsync();
            }
            return true;
        }
    }

    #region Party

    internal class PartyChatCommand : Command
    {
        public override string CommandName => "party";
        public override string Alias => "p";

        protected override bool Process(Player player, TickTime time, string args)
        {
            player.Client.Account.Reload("partyId");

            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }

            if (player.Muted)
            {
                player.SendError("Muted. You can not use Party Chat at this time.");
                return false;
            }

            if (player.Client.Account.PartyId == 0)
            {
                player.SendError("You need to be in a Party to use this chat.");
                return false;
            }

            return player.GameServer.ChatManager.Party(player, args);
        }
    }

    internal class AcceptParty : Command
    {
        public override string CommandName => "paccept";

        protected override bool Process(Player player, TickTime time, string args)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(args))
                {
                    player.SendInfo("Usage: /paccept <party id>");
                    return false;
                }

                //player.Client.ProcessPacket(new JoinPartyHandler()
                //{
                //    PartyId = args.ToInt32()
                //}, ref time);
                return true;
            }
            catch (Exception)
            {
                //SLogger.Instance.Warn(e);
                return false;
            }
        }
    }

    internal class CloseParty : Command
    {
        public override string CommandName => "pclose";

        protected override bool Process(Player player, TickTime time, string args)
        {
            try
            {
                var db = player.Client.Account.Database;

                player.Client.Account.Reload("partyId");

                if (player.Client.Account.PartyId == 0)
                {
                    player.SendError("You're not in a Party!");
                    return false;
                }

                var party = DbPartySystem.Get(db, player.Client.Account.PartyId);

                if (party == null)
                {
                    player.SendError("You're not in a Party!");
                    return false;
                }

                if (player.Client.Account.Name != party.PartyLeader.Item1)
                {
                    player.SendError("You're not the leader of this Party, use /pleave instead.");
                    return false;
                }

                Database DB = player.GameServer.Database;

                HashSet<DbAccount> members = new HashSet<DbAccount>();
                foreach (var member in party.PartyMembers)
                {
                    members.Add(DB.GetAccount(member.accid));
                }

                DB.RemoveParty(player.Client.Account, members, player.Client.Account.PartyId);
            }
            catch (Exception)
            {
                //SLogger.Instance.Warn(e);
                return false;
            }

            player.SendInfo("Party closed successfully!");

            return true;
        }
    }

    internal class LeaveParty : Command
    {
        public override string CommandName => "pleave";


        protected override bool Process(Player player, TickTime time, string args)
        {
            var db = player.Client.Account.Database;

            player.Client.Account.Reload("partyId");

            try
            {
                var party = DbPartySystem.Get(db, player.Client.Account.PartyId);

                if (party != null)
                {
                    if (player.Name == party.PartyLeader.Item1)
                    {
                        player.SendError("You're the leader of this Party. Use /pclose to close this Party.");
                        return false;
                    }
                    else
                    {
                        player.GameServer.Database.LeaveFromParty(db, player.Name, player.Client.Account.PartyId, player.GameServer.Database);
                        player.GameServer.ChatManager.Party(player, player.Name + " has left the Party!");
                    }
                }
                else
                {
                    player.SendError("You're not in a party!");
                    return false;
                }
            }
            catch (Exception)
            {
                //SLogger.Instance.Warn(e);
                return false;
            }

            player.SendInfo("You have left the party.");
            player.InvokeStatChange(StatDataType.PartyId, player.Client.Account.PartyId, true);
            return true;
        }
    }

    internal class InviteParty : Command
    {
        public override string CommandName => "pinvite";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var db = player.Client.Account.Database;

            player.Client.Account.Reload("partyId");

            var party = DbPartySystem.Get(db, player.Client.Account.PartyId);

            if (party == null)
            {
                var nextId = DbPartySystem.NextId(db);

                party = new DbPartySystem(db, nextId)
                {
                    PartyId = nextId,
                    PartyLeader = (player.Client.Account.Name, player.Client.Account.AccountId),
                    PartyMembers = new List<DbPartyMemberData>(DbPartySystem.ReturnSize((RankingType)player.Client.Account.Rank))
                };
                party.Flush();

                player.Client.Account.PartyId = party.PartyId;

                player.Client.Account.FlushAsync();
                player.Client.Account.Reload("partyId");

                player.SendInfo("Party created Successfully!");
            }

            if (party == null)
            {
                player.SendError("You're not in a party!");
                return false;
            }

            if (party.PartyLeader.Item1 != player.Client.Account.Name)
            {
                player.SendError("Only the party leader can do this!");
                return false;
            }

            if (string.IsNullOrEmpty(args))
            {
                player.SendInfo("Usage: /pinvite <playername>");
                return false;
            }

            foreach (var client in player.GameServer.ConnectionManager.Clients.Keys)
            {
                if (!client.Account.Name.EqualsIgnoreCase(args) || client.Player == null || client.Account == null)
                    continue;

                if (client == null)
                {
                    player.SendError("Player not found.");
                    return false;
                }

                client.Account.Reload("partyId");

                if (client.Account.PartyId != 0)
                {
                    player.SendError("They are already in a party!");
                    client.Account.Reload("partyId");
                    return false;
                }

                client.SendPacket(new InvitedToParty()
                {
                    Name = player.Client.Account.Name,
                    PartyId = player.Client.Account.PartyId
                });

                player.SendInfo($"Invited {client.Account.Name} to your party!");
                return true;
            }

            return false;
        }
    }

    internal class RemoveFromParty : Command
    {
        public override string CommandName => "premove";

        protected override bool Process(Player player, TickTime time, string args)
        {
            player.Client.Account.Reload("partyId");

            var party = DbPartySystem.Get(player.Client.Account.Database, player.Client.Account.PartyId);

            if (party == null)
            {
                player.SendError("You're not in a Party!");
                return false;
            }

            if (party.PartyLeader.Item1 != player.Name || party.PartyLeader.Item2 != player.AccountId)
            {
                player.SendError("Only the party leader can do this!");
                return false;
            }

            if (args == player.Name)
            {
                player.SendError("You can't remove yourself!");
                return false;
            }

            if (string.IsNullOrEmpty(args))
            {
                player.SendInfo("Usage: /premove <playername>");
                return false;
            }

            foreach (var member in party.PartyMembers)
            {
                if (member.name.EqualsIgnoreCase(args))
                {
                    var db = player.GameServer.Database;
                    var acc = db.GetAccount(member.accid);

                    acc.PartyId = 0;
                    acc.FlushAsync();
                    acc.Reload("partyId");

                    party.PartyMembers.Remove(member);
                    db.FlushParty(party.PartyId, party);

                    var playerDemoted = player.GameServer.ConnectionManager.Clients.Keys.Where(c => c.Player != null && c.Player.Name == member.name && c.Player.AccountId == member.accid).Select(c => c.Player).ToArray();

                    if (playerDemoted != null)
                    {
                        playerDemoted[0].SendError($"You have been removed from {party.PartyLeader.Item1}'s party!");
                        playerDemoted[0].InvokeStatChange(StatDataType.PartyId, playerDemoted[0].Client.Account.PartyId, true);
                    }

                    player.GameServer.ChatManager.Party(player, player.Name + " has been removed from the party.");
                    player.SendInfo($"{acc.Name} removed from the Party.");
                    return true;
                }
                else
                {
                    player.SendError("Player not found.");
                    return false;
                }
            }

            player.SendError("Player not found.");
            return false;
        }
    }

    internal class JoinWorldParty : Command
    {
        public override string CommandName => "pjoin";

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        protected override bool Process(Player player, TickTime time, string args)
        {
            try
            {
                var party = DbPartySystem.Get(player.Client.Account.Database, player.Client.Account.PartyId);
                if (party == null)
                {
                    player.SendError("You're not in a party.");
                    return false;
                }

                var leader = player.GameServer.ConnectionManager.Clients.Keys.Where(c => c.Player != null && c.Player.Name == party.PartyLeader.Item1 && c.Player.AccountId == party.PartyLeader.Item2 && c.Account.PartyId == party.PartyId).Select(c => c.Player).ToArray();

                if (leader == null)
                {
                    player.SendError("The party leader is disconnected.");
                    return false;
                }

                if (leader.Length == 0)
                {
                    player.SendError("You're the Leader...");
                    return false;
                }

                if (leader[0].Name == player.Name)
                {
                    player.SendError("You're the Leader...");
                    return false;
                }

                var world = player.GameServer.WorldManager.GetWorld(leader[0].World.Id);

                if (world == null)
                {
                    player.GameServer.Database.FlushParty(party.PartyId, party);
                    player.SendError("World doesn't exists.");
                    return false;
                }

                if (world.Id != party.ReturnWorldId() || party.ReturnWorldId() == -1 && world != null)
                {
                    player.GameServer.Database.FlushParty(party.PartyId, party);
                    player.SendError("You need an invitation to join to the world!");
                    return false;
                }

                if (world is RealmWorld && (world as RealmWorld).Closed)
                {
                    player.SendError("You can't invite players to this World.");
                    return false;
                }

                if (party.ReturnWorldId() != -1 && (world.InstanceType == WorldResourceInstanceType.Guild || world is VaultWorld || world is NexusWorld))
                {
                    party.WorldId = -1;
                    player.GameServer.Database.FlushParty(party.PartyId, party);
                    player.SendError("You can't connect to that world.");
                    return false;
                }

                player.SendInfo("Connecting!");
                player.Reconnect(world);
            }
            catch (Exception ex)
            {
                player.SendError("Error when trying to join instance.");
                Log.Warn($"An error was thrown when {player.Name} tried to use: '/pjoin'. {ex}");
                Console.WriteLine($"Error trying to use pjoin: {ex}");
            }
            return true;
        }
    }

    internal class InviteWorldParty : Command
    {
        public override string CommandName => "pinviteworld";

        protected override bool Process(Player player, TickTime time, string args)
        {
            try
            {
                var party = DbPartySystem.Get(player.Client.Account.Database, player.Client.Account.PartyId);

                if (party == null)
                {
                    player.SendError("You're not in a party!");
                    return false;
                }

                if (party.PartyLeader.Item1 != player.Client.Account.Name && party.PartyLeader.Item2 != player.Client.Account.PartyId)
                {
                    player.SendError("You're not the party leader!");
                    return false;
                }

                var world = player.World;

                if (world == null) return false;

                if (world is RealmWorld && (world as RealmWorld).Closed)
                {
                    player.SendError("You can't invite players to this world.");
                    return false;
                }

                if (world is VaultWorld || world.InstanceType == WorldResourceInstanceType.Guild)
                {
                    player.SendError("You can't invite players to this world.");
                    return false;
                }

                // a new player's own dungeon (First Steps)
                if (world.OwnedBy != 0)
                {
                    player.SendError(Shared.VisitRules.OwnDungeon(world.GetDisplayName()));
                    return false;
                }

                if (party.WorldId == player.World.Id)
                {
                    player.SendError("Your party members are in the world already!");
                    return false;
                }

                party.WorldId = player.World.Id;

                try
                {
                    player.GameServer.Database.FlushParty(party.PartyId, party);
                }
                catch (Exception)
                {
                    //SLogger.Instance.Warn(e);
                    return false;
                }

                foreach (var member in party.PartyMembers)
                {
                    var clientMember = player.GameServer.ConnectionManager.Clients.Keys.Where(c => c.Player != null && c.Account.Name == member.name && c.Account.AccountId == member.accid).Select(c => c.Player).ToArray();
                    clientMember[0].SendInfo($"You have been invited to a '{world.IdName ?? world.DisplayName}'! use /pjoin to connect!");
                    return true;
                }
            }
            catch (Exception)
            {
                //SLogger.Instance.Warn(e);
                return false;
            }

            return true;
        }
    }

    internal class PartyInfo : Command
    {
        public override string CommandName => "pinfo";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var db = player.Client.Account.Database;
            var party = DbPartySystem.Get(db, player.Client.Account.PartyId);
            if (party == null)
            {
                player.SendInfo("You're not apart a party.");
                return false;
            }

            player.SendInfo("Party Information: ");
            player.SendInfo($"Party ID: {party.PartyId}");
            player.SendInfo($"Owner: {party.PartyLeader.Item1}");
            player.SendInfo($"Max Size: {DbPartySystem.ReturnSize((RankingType)player.Client.Account.Rank)} Members");
            player.SendInfo("Members: ");
            foreach (var member in party.PartyMembers)
            {
                player.SendInfo($"Member: {member.name}");
            }
            return true;
        }
    }

    #endregion Party

    internal class CheckAccId : Command
    {
        public override string CommandName => "checkid";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (!player.NameChosen)
            {
                player.SendError("Need to choose a name before!");
                return false;
            }

            player.SendInfo($"Your Acc id is: {player.Client.Account.AccountId}");
            player.SendInfo($"Your Player Id is: {player.Id}");
            return true;
        }
    }

    internal class CheckBoostsCommand : Command
    {
        public override string CommandName => "boosts";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var settings = player.Client.GameServer.Configuration.serverSettings;

            var wkndBoost = player.World.isWeekend ? settings.wkndBoost : 0;
            var lootEvent = settings.lootEvent;
            var champLoot = player.Champion.Loot(!(player.World is RealmWorld));
            var totalLootBoost = LootBoosts.Total(player.LDBoostTime > 0, player.IsLegend, wkndBoost, lootEvent, champLoot, player.GuildBuffs.Loot);

            player.SendInfo($"You have a {Math.Round(totalLootBoost * 100, 0)}% loot boost.");
            if (totalLootBoost > 0)
            {
                if (player.LDBoostTime > 0)
                    player.SendSubtext($"   Your loot drop potion gives: {Math.Round(LootBoosts.LootDrop * 100, 0)}% ({TimeLeft(player.LDBoostTime)})");
                if (player.IsLegend)
                    player.SendSubtext($"   Being in the Legends gives: {Math.Round(LootBoosts.Legend * 100, 0)}%");
                if (player.InGuild)
                    player.SendSubtext($"   Your guild ({player.Guild}, Guild Hall {player.GuildHall}) gives: {Math.Round(player.GuildBuffs.Loot * 100, 1)}%");
                if (champLoot > 0)
                {
                    // the Weekly Dungeons board's counts everywhere but the realms
                    var (realm, dungeon) = (player.Champion.Loot(false), player.Champion.Loot(true));
                    var where = realm == dungeon ? "" : $" in dungeons, {ChampionBoardDef.Percent(realm)} in the realms";
                    player.SendSubtext($"   The Hall of Champions gives: {ChampionBoardDef.Percent(dungeon)}{where} (at most {ChampionBoardDef.Percent(ChampionBoards.LootCap)})");
                }
                if (player.World.isWeekend)
                    player.SendSubtext($"   It being a weekend gives: {Math.Round(settings.wkndBoost * 100.0, 0)}%");
                if (settings.lootEvent > 0)
                    player.SendSubtext($"   A server-wide event gives: {Math.Round(settings.lootEvent * 100.0, 0)}%");
            }

            // timed events (ServerEvents): on the potions themselves, before the boosts above
            foreach (var e in ServerEvents.Active(settings.events, DateTime.UtcNow))
                player.SendInfo(e.Message());

            // exp boost: a booster's time is -1 when it lasts until level 20 (DamageCounter applies it while it isn't 0)
            var boosterActive = player.XPBoostTime != 0 && player.Level < 20;
            var expBoost = boosterActive ? 0.5 : 0;
            var expEvent = settings.expEvent;
            var champXp = player.Champion.Experience;
            var guildXp = player.GuildBuffs.Experience;
            var totalExpBoost = expEvent + expBoost + champXp + guildXp;

            if (totalExpBoost > 0)
            {
                player.SendInfo($"You have a {Math.Round(totalExpBoost * 100, 1)}% XP boost.");
                if (boosterActive)
                    player.SendSubtext($"   Your XP booster gives: 50% ({(player.XPBoostTime < 0 ? "until level 20" : TimeLeft(player.XPBoostTime))})");
                if (settings.expEvent > 0)
                    player.SendSubtext($"   A server-wide event gives: {Math.Round(expEvent * 100, 1)}%");
                if (champXp > 0)
                    player.SendSubtext($"   The Hall of Champions gives: {ChampionBoardDef.Percent(champXp)}");
                if (guildXp > 0)
                    player.SendSubtext($"   Your guild hall gives: {Math.Round(guildXp * 100, 1)}%");
            }

            // the guild hall's stats
            var buffs = player.GuildBuffs;
            if (buffs.HasStats)
                player.SendInfo($"Your guild hall (Guild Hall {player.GuildHall}) gives you {buffs.StatsText()}.");

            // the Hall of Champions' other rewards
            if (player.Champion.ArenaFame > 0)
                player.SendInfo($"You get {ChampionBoardDef.Percent(player.Champion.ArenaFame)} more fame from Arena waves (the Hall of Champions).");
            if (player.Champion.CrucibleLoot > 0)
                player.SendInfo($"You get {ChampionBoardDef.Percent(player.Champion.CrucibleLoot)} more loot in the Crucible (the Hall of Champions).");
            foreach (var line in player.Champion.Describe())
                player.SendSubtext($"   {line}");
            return true;
        }

        private static string TimeLeft(int ms) => ms >= 60000 ? $"{ms / 60000} min left" : $"{Math.Max(1, ms / 1000)} s left";
    }

    internal class GCommand : Command
    {
        public override string CommandName => "guild";
        public override string Alias => "g";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }

            //if (player.Stars < 10 && player.Rank < 10)
            //{
            //    player.SendHelp("To use this feature you need 10 stars or D-1 rank.");
            //    return false;
            //}

            if (player.Muted)
            {
                player.SendError("Muted. You can not guild chat at this time.");
                return false;
            }

            if (string.IsNullOrEmpty(player.Guild))
            {
                player.SendError("You need to be in a guild to guild chat.");
                return false;
            }

            return player.GameServer.ChatManager.Guild(player, args);
        }
    }

    internal class GhallCommand : Command
    {
        public override string CommandName => "guildhall";
        public override string Alias => "ghall";

        protected override bool Process(Player player, TickTime time, string args)
        {
            // to the guild's hall from anywhere, as /nexus goes to the Nexus
            GuildHallWorld.Open(player);
            return true;
        }
    }

    // The Discord server's invite in chat. The Rust client answers /discord itself (a window
    // that opens the link), so this reaches only older clients and scripts.
    internal class DiscordCommand : Command
    {
        public const string Invite = "https://discord.gg/YTYWTFDRCD";

        public override string CommandName => "discord";

        protected override bool Process(Player player, TickTime time, string args)
        {
            player.SendInfo("Join the Do Damage Discord: " + Invite);
            return true;
        }
    }

    // into the Arena game the Nexus's portal leads to (DoomedWorlds.JoinArena)
    internal class ArenaCommand : Command
    {
        public override string CommandName => "arena";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.World is DoomedBattleArena)
            {
                player.SendError("You are already in the Arena.");
                return false;
            }
            DoomedWorlds.JoinArena(player);
            return true;
        }
    }

    // In a realm, a jump to a random spot in its godlands. Anywhere else (the Nexus, a dungeon), a
    // trip to the Nexus's Realm 2, landing in its godlands (RealmWorld picks up PendingArrivals).
    internal class GodlandsCommand : Command
    {
        public override string CommandName => "godlands";
        public override string Alias => "glands";

        // accounts on their way to a realm's godlands, and until when the trip counts
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> PendingArrivals = new System.Collections.Concurrent.ConcurrentDictionary<int, DateTime>();

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (!(player.World is RealmWorld))
            {
                PendingArrivals[player.AccountId] = DateTime.UtcNow.AddMinutes(1);
                if (Command.Realm2.EnterNexusRealm2(player))
                    return true;
                PendingArrivals.TryRemove(player.AccountId, out _);
                return false;
            }

            if (!player.CanTeleport())
            {
                player.SendError("Too soon to teleport again!");
                return false;
            }

            ToGodlands(player, time, false);
            return true;
        }

        // a player who asked for the godlands from outside the realm has just arrived in it
        public static void Arrived(Player player, TickTime time)
        {
            if (PendingArrivals.IsEmpty || !PendingArrivals.TryRemove(player.AccountId, out var until) || until < DateTime.UtcNow)
                return;
            ToGodlands(player, time, true);
        }

        private static void ToGodlands(Player player, TickTime time, bool ignoreRestrictions)
        {
            player.ApplyConditionEffect(ConditionEffectIndex.Invulnerable, 3000);
            player.ApplyConditionEffect(ConditionEffectIndex.Invisible, 3000);
            player.ApplyConditionEffect(ConditionEffectIndex.Stunned, 3000);

            var world = player.World;

            var pt = new IntPoint();
            do
            {
                pt.X = Random.Shared.Next(0, world.Map.Width);
                pt.Y = Random.Shared.Next(0, world.Map.Height);
            }
            while (world.Map[pt.X, pt.Y].Terrain != TerrainType.Mountains || !world.IsPassable(pt.X, pt.Y, true) || world.AnyPlayerNearby(pt.X, pt.Y, 5));

            player.TeleportPosition(time, pt.X, pt.Y, ignoreRestrictions);
        }
    }

    internal class GuildInviteCommand : Command
    {
        public override string CommandName => "invite";
        public override string Alias => "ginvite";


        protected override bool Process(Player player, TickTime time, string playerName)
        {
            if (player.Client.Account.GuildRank < 20)
            {
                player.SendError("Insufficient privileges.");
                return false;
            }

            var targetAccId = player.Client.GameServer.Database.ResolveId(playerName);
            if (targetAccId == 0)
            {
                player.SendError("Player not found");
                return false;
            }

            var targetClient = player.Client.GameServer.ConnectionManager.Clients
                .Keys.Where(_ => _.Account != null && _.Account.AccountId == targetAccId)
                .FirstOrDefault();

            var servers = player.GameServer.InterServerManager.GetServerList();
            foreach (var server in servers)
            {
                foreach (PlayerInfo plr in server.playerList)
                {
                    if (plr.Hidden)
                    {
                        player.SendError("Could not find the player to invite.");
                        return false;
                    }
                }
            }
            if (targetClient != null)
            {
                if (targetClient.Player == null ||
                    targetClient.Account == null ||
                    !targetClient.Account.Name.Equals(playerName))
                {
                    player.SendError("Could not find the player to invite.");
                    return false;
                }

                if (!targetClient.Account.NameChosen)
                {
                    player.SendError("Player needs to choose a name first.");
                    return false;
                }

                if (targetClient.Account.GuildId > 0)
                {
                    player.SendError("Player is already in a guild.");
                    return false;
                }

                targetClient.Player.GuildInvite = player.Client.Account.GuildId;

                targetClient.SendPacket(new InvitedToGuild()
                {
                    Name = player.Name,
                    GuildName = player.Guild
                });
                return true;
            }

            player.SendError("Could not find the player to invite.");
            return false;
        }
    }

    internal class GuildKickCommand : Command
    {
        public override string CommandName => "guildkick";
        public override string Alias => "gkick";

        protected override bool Process(Player player, TickTime time, string name)
        {
            var manager = player.Client.GameServer;

            // if resigning
            if (player.Name.Equals(name))
            {
                // chat needs to be done before removal so we can use
                // srcPlayer as a source for guild info
                manager.ChatManager.Guild(player, player.Name + " has left the guild.");

                if (!manager.Database.RemoveFromGuild(player.Client.Account))
                {
                    player.SendError("Guild not found.");
                    return false;
                }

                player.Guild = "";
                player.GuildRank = 0;
                player.SetGuildHall(0);

                return true;
            }

            // get target account id
            var targetAccId = manager.Database.ResolveId(name);
            if (targetAccId == 0)
            {
                player.SendError("Player not found");
                return false;
            }

            // find target player (if connected)
            var targetClient = player.Client.GameServer.ConnectionManager.Clients
                .Keys.Where(_ => _.Account != null && _.Account.AccountId == targetAccId)
                .FirstOrDefault();

            // try to remove connected member
            if (targetClient != null)
            {
                if (player.Client.Account.GuildRank >= 20 &&
                    player.Client.Account.GuildId == targetClient.Account.GuildId &&
                    player.Client.Account.GuildRank > targetClient.Account.GuildRank)
                {
                    var targetPlayer = targetClient.Player;

                    if (!manager.Database.RemoveFromGuild(targetClient.Account))
                    {
                        player.SendError("Guild not found.");
                        return false;
                    }

                    targetPlayer.Guild = "";
                    targetPlayer.GuildRank = 0;
                    targetPlayer.SetGuildHall(0);

                    manager.ChatManager.Guild(player, targetPlayer.Name + " has been kicked from the guild by " + player.Name);
                    targetPlayer.SendInfo("You have been kicked from the guild.");
                    return true;
                }

                player.SendError("Can't remove member. Insufficient privileges.");
                return false;
            }

            // try to remove member via database
            var targetAccount = manager.Database.GetAccount(targetAccId);

            if (player.Client.Account.GuildRank >= 20 &&
                player.Client.Account.GuildId == targetAccount.GuildId &&
                player.Client.Account.GuildRank > targetAccount.GuildRank)
            {
                if (!manager.Database.RemoveFromGuild(targetAccount))
                {
                    player.SendError("Guild not found.");
                    return false;
                }

                manager.ChatManager.Guild(player, targetAccount.Name + " has been kicked from the guild by " + player.Name);
                return true;
            }

            player.SendError("Can't remove member. Insufficient privileges.");
            return false;
        }
    }

    internal class GuildWhoCommand : Command
    {
        public override string CommandName => "guildwho";
        public override string Alias => "gwho";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.Client.Account.GuildId == 0)
            {
                player.SendError("You are not in a guild!");
                return false;
            }

            var pServer = player.GameServer.Configuration.serverInfo.name;
            var pGuild = player.Client.Account.GuildId;
            var servers = player.GameServer.InterServerManager.GetServerList();
            var result =
                from server in servers
                from plr in server.playerList
                where plr.GuildId == pGuild
                group plr by server;

            player.SendInfo("Guild members online:");

            foreach (var group in result)
            {
                var server = pServer == group.Key.name ? $"[{group.Key.name}]" : group.Key.name;
                var players = group.ToArray();
                var sb = new StringBuilder($"{server}: ");
                for (var i = 0; i < players.Length; i++)
                {
                    if (players[i].Hidden)
                        continue;
                    else
                        sb.Append(players[i].Name + ", ");
                }
                player.SendInfo(sb.ToString());
            }
            return true;
        }
    }

    internal class HelpCommand : Command
    {
        public override string CommandName => "commands";

        // What the player can use, in groups: everyone's commands, then those of the ranks above
        // (supporters, moderators), then for an admin the admin-only ones (RankRequirement Admin,
        // which no other list shows). A command that isn't ListAsCommand (a test or upkeep tool) is
        // left out of the first two.
        protected override bool Process(Player player, TickTime time, string args)
        {
            var usable = player.GameServer.CommandManager.Commands.Values.Distinct().Where(x => x.HasPermission(player)).ToArray();
            void List(string heading, IEnumerable<Command> cmds)
            {
                var names = cmds.Select(c => c.CommandName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
                if (names.Length > 0)
                    player.SendInfo($"{heading}: {string.Join(", ", names)}");
            }
            List("Commands", usable.Where(c => c.RankRequirement == RankingType.Regular && c.ListAsCommand));
            List("Supporter commands", usable.Where(c => c.RankRequirement != RankingType.Regular && c.RankRequirement != RankingType.Admin && c.ListAsCommand));
            if (player.Client.Account.IsAdmin)
                List("Admin commands", usable.Where(c => c.RankRequirement == RankingType.Admin));
            return true;
        }
    }

    internal class IgnoreCommand : Command
    {
        public override string CommandName => "ignore";

        protected override bool Process(Player player, TickTime time, string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
            {
                player.SendError("Usage: /ignore <player name>");
                return false;
            }

            if (player.Name.ToLower() == playerName.ToLower())
            {
                player.SendInfo("Can't ignore yourself!");
                return false;
            }

            var target = player.GameServer.Database.ResolveId(playerName);
            var targetAccount = player.GameServer.Database.GetAccount(target);
            var srcAccount = player.Client.Account;

            if (target == 0 || targetAccount == null || targetAccount.Hidden)
            {
                player.SendError("Player not found.");
                return false;
            }

            player.GameServer.Database.IgnoreAccount(srcAccount, targetAccount, true);

            player.Client.SendPacket(new AccountListMessage(1, srcAccount.IgnoreList.Select(i => i.ToString()).ToArray()));

            player.SendInfo(playerName + " has been added to your ignore list.");
            return true;
        }
    }

    internal class imNotGuest : Command
    {
        public override string CommandName => "imnotguest";
        public override bool ListAsCommand => false;

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (!player.NameChosen)
            {
                player.SendError("Need to choose a name before!");
                return false;
            }

            player.Client.Account.Guest = false;
            player.SendInfo("You're no longer a guest!");
            return true;
        }
    }

    internal class JoinGuildCommand : Command
    {
        public override string CommandName => "join";

        protected override bool Process(Player player, TickTime time, string args)
        {
            //player.Client.ProcessPacket(new JoinGuildHandler()
            //{
            //    GuildName = args
            //}, ref time);
            return true;
        }
    }

    internal class LockCommand : Command
    {
        public override string CommandName => "lock";

        protected override bool Process(Player player, TickTime time, string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
            {
                player.SendError("Usage: /lock <player name>");
                return false;
            }

            if (player.Name.ToLower() == playerName.ToLower())
            {
                player.SendInfo("Can't lock yourself!");
                return false;
            }

            var target = player.GameServer.Database.ResolveId(playerName);
            var targetAccount = player.GameServer.Database.GetAccount(target);
            var srcAccount = player.Client.Account;

            if (target == 0 || targetAccount == null || targetAccount.Hidden)
            {
                player.SendError("Player not found.");
                return false;
            }

            player.GameServer.Database.LockAccount(srcAccount, targetAccount, true);

            player.Client.SendPacket(new AccountListMessage(0, srcAccount.LockList.Select(i => i.ToString()).ToArray()));

            player.SendInfo(playerName + " has been locked.");
            return true;
        }
    }

    internal class NexusCommand : Command
    {
        public override string CommandName => "nexus";

        protected override bool Process(Player player, TickTime time, string args)
        {
            player.Reconnect(player.GameServer.WorldManager.Nexus);
            return true;
        }
    }

    internal class PositionCommand : Command
    {
        public override string CommandName => "position";
        public override string Alias => "pos";

        protected override bool Process(Player player, TickTime time, string args)
        {
            player.SendInfo("Current Position: " + (int)player.X + ", " + (int)player.Y);
            return true;
        }
    }

    // /realm: into the Nexus's Realm 2, as /realm2 from outside one. No portal leads to the classic
    // realms any more, so /realm classic takes admins into one, to test there.
    internal class RealmCommand : Command
    {
        public override string CommandName => "realm";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (!player.Client.Account.Admin || !args.Trim().Equals("classic", StringComparison.OrdinalIgnoreCase))
                return Command.Realm2.EnterNexusRealm2(player);

            var realm = player.GameServer.WorldManager.GetRandomRealm();
            if (realm == null)
            {
                player.SendError("No classic realm is open: try again in a moment.");
                return false;
            }
            player.Reconnect(realm);
            return true;
        }
    }

    internal class RestartWhen : Command
    {
        public override string CommandName => "restartwhen";
        public override string Alias => "rwhen";

        protected override bool Process(Player player, TickTime time, string color)
        {
            var end = player.World.GameServer.RestartCloseTime;
            var timeLeft = end.Subtract(DateTime.UtcNow);

            player.SendInfo(string.Format(
                "The server will be restarted at {0} (on {5}) UTC (countdown: {1}d {2}h {3}m {4}s).",
                end.ToString("dd MMM yyyy"),
                timeLeft.Days.ToString("D2"),
                timeLeft.Hours.ToString("D2"),
                timeLeft.Minutes.ToString("D2"),
                timeLeft.Seconds.ToString("D2"),
                end.ToString("dddd")
            ));
            return true;
        }
    }

    internal class ServerCommand : Command
    {
        public override string CommandName => "world";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var servers = player.GameServer.InterServerManager.GetServerList();
            int hidden = 0;
            foreach (var server in servers)
                foreach (PlayerInfo plr in server.playerList)
                {
                    if (plr.Hidden)
                    {
                        hidden++;
                    }
                }
            var currentPlayersNotIncludingHide = player.World.Players.Count - hidden;
            player.SendInfo($"[{player.World.Id}] {player.World.GetDisplayName()} ({currentPlayersNotIncludingHide} players)");
            return true;
        }
    }

    internal class ServersCommand : Command
    {
        public override string CommandName => "servers";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var playerSvr = player.GameServer.Configuration.serverInfo.name;
            var servers = player.GameServer.InterServerManager.GetServerList();
            var countClients = 0;
            var maxClients = 0;
            var countClientsTxt = "{CLIENTS}";
            var prefixClientsTxt = "{CLIENTS_PREFIX}";
            var maxClientsTxt = "{MAX_CLIENTS}";
            var countServers = servers.Length - 1;
            var sb = new StringBuilder($"There {(countServers > 1 ? "are" : "is")} {countServers} server{(countServers > 1 ? "s" : "")} with {countClientsTxt}/{maxClientsTxt} player{prefixClientsTxt} online:\n");

            foreach (var server in servers)
            {
                if (server.type != ServerType.World) continue;

                countClients += server.players;
                maxClients += server.maxPlayers;

                sb.Append($"-> {server.name} ({server.players}/{server.maxPlayers})");

                if (server.name.Equals(playerSvr))
                    sb.Append(" << current server >>");

                if (server.adminOnly)
                    sb.Append(" [Admin]");

                sb.Append("\n");
            }

            var result = sb.ToString();
            result = result.Replace(countClientsTxt, countClients.ToString());
            result = result.Replace(maxClientsTxt, maxClients.ToString());
            result = result.Replace(prefixClientsTxt, countClients > 1 ? "s" : "");

            player.SendInfo(result);
            return true;
        }
    }

    internal class TeleportCommand : Command
    {
        public override string CommandName => "teleport";
        public override string Alias => "tp";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var servers = player.GameServer.InterServerManager.GetServerList();
            string playerName = args.ToLower();
            foreach (var server in servers)
            {
                foreach (PlayerInfo plr in server.playerList)
                {
                    if (plr.Hidden)
                    {
                        player.SendError($"Unable to find player: {args}");
                        return false;
                    }

                    if (player.Name.ToLower() == playerName.ToLower())
                    {
                        player.SendError("You cannot teleport to yourself.");
                        return false;
                    }
                }
            }

            var targets = player.World.GetPlayers();
            foreach (var target in targets)
            {
                if (!target.Name.EqualsIgnoreCase(args))
                    continue;
                player.Teleport(time, target.Id, player.Client.Account.Admin);
                return true;
            }

            // one of the Lantern Company
            var npc = player.World.Adventurers.FirstOrDefault(a => a.CanBeSeenBy(player) && a.ObjectDesc.DisplayName.EqualsIgnoreCase(args));
            if (npc != null)
            {
                player.Teleport(time, npc.Id, player.Client.Account.Admin);
                return true;
            }

            player.SendError($"Unable to find player: {args}");
            return false;
        }
    }

    internal class TellCommand : Command
    {
        public override string CommandName => "tell";
        public override string Alias => "t";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }

            if (player.Muted)
            {
                player.SendError("Muted. You can not tell at this time.");
                return false;
            }

            //if (player.Stars < 2 && player.Rank < 10)
            //{
            //    player.SendHelp("To use this feature you need 2 stars or D-1 rank.");
            //    return false;
            //}

            int index = args.IndexOf(' ');
            if (index == -1)
            {
                player.SendError("Usage: /tell <player name> <text>");
                return false;
            }

            string playername = args.Substring(0, index);
            string msg = args.Substring(index + 1);

            if (player.Name.ToLower() == playername.ToLower())
            {
                player.SendInfo("Quit telling yourself!");
                return false;
            }

            if (!player.GameServer.ChatManager.Tell(player, playername, msg))
            {
                player.SendError(string.Format("{0} not found.", playername));
                return false;
            }

            return true;
        }
    }

    internal class TradeCommand : Command
    {
        public override string CommandName => "trade";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (string.IsNullOrWhiteSpace(args))
            {
                player.SendError("Usage: /trade <player name>");
                return false;
            }

            if (player.Stars < 2)
            {
                player.SendHelp("To use this feature you need 2.");
                return false;
            }

            if (player.Client.Account.Rank >= (int)RankingType.Sandbox)
            {
                player.SendError("You cannot trade.");
                return false;
            }

            var servers = player.GameServer.InterServerManager.GetServerList();

            foreach (var server in servers)
            {
                foreach (PlayerInfo plr in server.playerList)
                {
                    if (plr.Hidden)
                    {
                        player.SendError("Usage: /trade <player name>");
                        return false;
                    }
                }
            }

            player.RequestTrade(args);
            return true;
        }
    }

    internal class UnignoreCommand : Command
    {
        public override string CommandName => "unignore";

        protected override bool Process(Player player, TickTime time, string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
            {
                player.SendError("Usage: /unignore <player name>");
                return false;
            }

            if (player.Name.ToLower() == playerName.ToLower())
            {
                player.SendInfo("You are no longer ignoring yourself. Good job.");
                return false;
            }

            var target = player.GameServer.Database.ResolveId(playerName);
            var targetAccount = player.GameServer.Database.GetAccount(target);
            var srcAccount = player.Client.Account;

            if (target == 0 || targetAccount == null || targetAccount.Hidden)
            {
                player.SendError("Player not found.");
                return false;
            }

            player.GameServer.Database.IgnoreAccount(srcAccount, targetAccount, false);

            player.Client.SendPacket(new AccountListMessage(1, srcAccount.IgnoreList.Select(i => i.ToString()).ToArray()));

            player.SendInfo(playerName + " no longer ignored.");
            return true;
        }
    }

    internal class UnlockCommand : Command
    {
        public override string CommandName => "unlock";

        protected override bool Process(Player player, TickTime time, string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
            {
                player.SendError("Usage: /unlock <player name>");
                return false;
            }

            if (player.Name.ToLower() == playerName.ToLower())
            {
                player.SendInfo("You are no longer locking yourself. Nice!");
                return false;
            }

            var target = player.GameServer.Database.ResolveId(playerName);
            var targetAccount = player.GameServer.Database.GetAccount(target);
            var srcAccount = player.Client.Account;

            if (target == 0 || targetAccount == null || targetAccount.Hidden)
            {
                player.SendError("Player not found.");
                return false;
            }

            player.GameServer.Database.LockAccount(srcAccount, targetAccount, false);

            player.Client.SendPacket(new AccountListMessage(0, srcAccount.LockList.Select(i => i.ToString()).ToArray()));

            player.SendInfo(playerName + " no longer locked.");
            return true;
        }
    }

    internal class UptimeCommand : Command
    {
        public override string CommandName => "uptime";

        // The game's uptime, which rolling deploys and scheduled restarts don't break (GameUptime),
        // then this world server's own.
        protected override bool Process(Player player, TickTime time, string args)
        {
            var uptime = player.GameServer.Uptime;
            var now = DateTime.UtcNow;
            player.SendInfo($"Do Damage has been up for {GameUptime.Format(now - uptime.Since)}.");
            var every = player.GameServer.Configuration.serverSettings.restartTime;
            player.SendInfo($"This world server took over {GameUptime.Format(now - uptime.ServerStarted)} ago" +
                (every > 0 ? $" (a fresh one takes over every {every} hours, and with each update, without kicking anyone)." : "."));
            return true;
        }
    }

    internal class VaultCommand : Command
    {
        public override string CommandName => "vault";

        protected override bool Process(Player player, TickTime time, string args)
        {
            if (player.World is DailyQuestWorld)
            {
                player.SendInfo("You cannot go to your vault while in the Marketplace!");
                return true;
            }

            // built off the world thread: the Nexus doesn't stop while a vault loads
            var from = player.World;
            player.GameServer.WorldManager.CreateNewWorldAsync("Vault", from, world =>
            {
                if (world == null)
                {
                    player.SendInfo("Unable to enter vault.");
                    return;
                }
                (world as VaultWorld).SetOwner(player.AccountId);
                if (player.World == from && player.Client != null)
                    player.Reconnect(world);
            });
            return true;
        }
    }

    internal class WhereCommand : Command
    {
        public override string CommandName => "where";

        protected override bool Process(Player player, TickTime time, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                player.SendInfo("Usage: /where <player name>");
                return true;
            }

            var servers = player.GameServer.InterServerManager.GetServerList();

            foreach (var server in servers)
                foreach (PlayerInfo plr in server.playerList)
                {
                    if (plr.Hidden)
                        continue;

                    if (!plr.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                        continue;

                    player.SendInfo($"{plr.Name} is playing on {server.name} at [{plr.WorldInstance}]{plr.WorldName}.");
                    return true;
                }

            var pId = player.GameServer.Database.ResolveId(name);
            if (pId == 0)
            {
                player.SendInfo($"No player with the name {name}.");
                return true;
            }

            var acc = player.GameServer.Database.GetAccount(pId, "lastSeen");
            foreach (var server in servers)
                foreach (PlayerInfo plr in server.playerList)
                    if (acc.LastSeen == 0 || plr.Hidden)
                    {
                        player.SendInfo($"{name} not online. Has not been seen since the dawn of time.");
                        return true;
                    }

            var dt = Utils.FromUnixTimestamp(acc.LastSeen);
            player.SendInfo($"{name} not online. Player last seen {Utils.TimeAgo(dt)}.");
            return true;
        }
    }

    internal class WhoCommand : Command
    {
        public override string CommandName => "who";

        protected override bool Process(Player player, TickTime time, string args)
        {
            var sb = new StringBuilder();
            var count = player.World.Players.Count;
            if (count != 0)
            {
                sb.Append($"There {(count > 1 ? "are" : "is")} {count}");
                sb.Append($"{(player.World.IsRealm || player.World.InstanceType == WorldResourceInstanceType.Dungeon ? $"/{player.World.MaxPlayers} " : "")} ");
                sb.Append($"player{(count > 1 ? "s" : "")} connected on this area:\n");

                var i = 0;
                foreach (var plr in player.World.Players.Values)
                {
                    sb.Append($"{plr.Name}{(i + 1 >= count ? "" : ", ")}");
                    i++;
                }
            }
            else
                sb.Append("There is no player connected on this area.");

            player.SendInfo(sb.ToString());
            return true;
        }
    }
}
