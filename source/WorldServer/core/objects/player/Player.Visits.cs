using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.resources;
using StackExchange.Redis;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    public partial class Player
    {
        // A player's /visit (Command.Visit) or /summon (SummonCommand): the player asked gets a
        // Yes/No in a corner of their screen (VISIT_REQUEST) for VisitBook.TimeoutMs, or a chat line
        // on a client that can't show it, and answers with it or /yes and /no. A Yes to a visit
        // sends the visitor into the instance the player asked is in; a Yes to a summon sends the
        // player asked into the summoner's, if VisitRules still allow it. The book
        // (GameServer.Visits) keeps the cooldowns; each world remembers who has been in it
        // (World.HasBeenIn).

        // Who is on their way through a visit, a summon or a help call, and until when: they arrive
        // invulnerable for ArrivalShieldMs (Init), so a shot already flying or a boss's blast where
        // they land can't kill them before they can see it.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> Arriving = new System.Collections.Concurrent.ConcurrentDictionary<int, DateTime>();
        public const int ArrivalShieldMs = 3000;

        public static void ShieldArrival(int accountId) => Arriving[accountId] = DateTime.UtcNow.AddMinutes(1);

        // Just arrived in a world: invulnerable a moment, if we came by a visit, summon or help call.
        private void TakeArrivalShield()
        {
            if (Arriving.IsEmpty || !Arriving.TryRemove(AccountId, out var until) || until < DateTime.UtcNow)
                return;
            ApplyConditionEffect(ConditionEffectIndex.Invulnerable, ArrivalShieldMs);
        }

        // The client can show visit requests (VISIT_ANSWER 255): the Rust client from 2.3.7.
        public bool WantsVisitRequests { get; set; }
        // ... and summons, marked by VISIT_REQUEST's last byte (VISIT_ANSWER 254): from 2.3.8.
        public bool WantsSummonRequests { get; set; }

        private static long VisitClock => Environment.TickCount64;

        // Where /visit or /summon would take `mover` into `world`.
        public static VisitRules.Place VisitPlace(World world, Player mover)
        {
            var p = VisitPlace(world, mover.Client.Account.AccountId);
            p.Same = mover.World == world;
            return p;
        }

        // does this account hold the Gilded pass? Asked of the player on this world server, wherever
        // they are on it; an account on another server is read from its saved pass
        private static bool GildedTripsFor(World world, int accountId)
        {
            foreach (var w in world.GameServer.WorldManager.GetWorlds())
                foreach (var pl in w.Players.Values)
                    if (pl.AccountId == accountId)
                        return pl.Pass != null && pl.Pass.IsGilded;
            try
            {
                var acc = world.GameServer.Database.GetAccount(accountId);
                return acc != null && !string.IsNullOrEmpty(acc.Pass) && Shared.pass.PassState.FromJson(acc.Pass).Gilded;
            }
            catch { return false; }
        }

        // What kind of place a world is, for /visit, /summon and /back.
        public static VisitRules.Kind KindOf(World world)
        {
            if (world == null || world.Deleted)
                return VisitRules.Kind.Gone;
            if (world is NexusWorld || world.InstanceType == WorldResourceInstanceType.Nexus)
                return VisitRules.Kind.Nexus;
            if (world.IsRealm || world is RealmWorld || world.InstanceType == WorldResourceInstanceType.Realm2)
                return VisitRules.Kind.Realm;
            if (world is VaultWorld || world.InstanceType == WorldResourceInstanceType.Vault)
                return VisitRules.Kind.Vault;
            if (world is GuildHallWorld || world.InstanceType == WorldResourceInstanceType.Guild)
                return VisitRules.Kind.GuildHall;
            if (world is TestWorld || world.InstanceType == WorldResourceInstanceType.Test)
                return VisitRules.Kind.Test;
            return world.Persist ? VisitRules.Kind.Shared : VisitRules.Kind.Instance;
        }

        // ... or the player with this account, wherever they are (on another world server: RemoteVisits).
        public static VisitRules.Place VisitPlace(World world, int moverAccountId)
        {
            var p = new VisitRules.Place { Name = world?.GetDisplayName() ?? "", Kind = KindOf(world) };
            if (world != null)
            {
                p.Trips = world.TripsUsed(moverAccountId);
                p.Allowed = GildedTripsFor(world, moverAccountId) ? VisitRules.GildedTrips : VisitRules.Trips;
            }
            p.SinglePlayer = world != null && world.MaxPlayers <= 1;
            p.Private = world != null && world.OwnedBy != 0 && world.OwnedBy != moverAccountId;
            p.Full = world != null && world.IsPlayersMax();
            p.Closed = world is RealmWorld realm && realm.Closed;
            p.Begun = world != null && world.Begun;
            return p;
        }

        // /back (Command.Back): the last dungeon (any instance /visit reaches) each account left on
        // this world server, by world id. Kept in memory: a restart or a hand-over forgets it.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> LastDungeon = new System.Collections.Concurrent.ConcurrentDictionary<int, int>();

        // a player left `world` (World.RemoveFromWorld): remember it if it's a dungeon, and with
        // the Gilded pass and their /back into it unused, keep it open a while for them
        internal static void NoteLeft(Player player, World world)
        {
            // (the client's account is gone by now when they left by a reconnect or disconnect)
            var id = player.AccountId;
            if (id <= 0 || KindOf(world) != VisitRules.Kind.Instance)
                return;
            LastDungeon[id] = world.Id;
            if (player.Pass?.HeldGilded == true && !world.BackUsed(id))
                world.HoldForBack();
        }

        // /back: with the Gilded pass, into the last dungeon this player left, once a dungeon,
        // whatever /visit's and /summon's trips say (and without using one)
        public bool GoBack()
        {
            var accountId = Client.Account.AccountId;
            var world = LastDungeon.TryGetValue(accountId, out var worldId) ? GameServer.WorldManager.GetWorld(worldId) : null;
            var place = new VisitRules.Place
            {
                Kind = KindOf(world),
                Name = world?.GetDisplayName() ?? "",
                Same = world != null && World == world,
                Begun = world != null && world.Begun,
                Full = world != null && world.IsPlayersMax(),
            };
            var refusal = VisitRules.BackRefusal(place, Pass?.IsGilded == true, world != null && world.BackUsed(accountId));
            if (refusal != null)
            {
                SendError(refusal);
                return false;
            }
            world.UseBack(accountId);
            world.Invite(accountId); // even into an Arena game that has started
            SendInfo($"Going back to {place.Name}.");
            ShieldArrival(accountId);
            Reconnect(world);
            return true;
        }

        // Runs `action` with the client's player on its world's thread, if it's still in a world.
        internal static void OnPlayersThread(Client client, Action<Player> action)
        {
            var world = client?.Player?.World;
            world?.Post(() =>
            {
                if (client.Player != null)
                    action(client.Player);
            });
        }

        private static string Asking(bool summon) => summon ? "summon" : "visit";

        // Show this player the request, or take it off their screen (seconds 0). A client that
        // can show visits but not summons (2.3.7) gets summons in chat.
        internal void ShowVisitRequest(VisitBook.Request r, string place, byte seconds)
        {
            if (WantsVisitRequests && (!r.Summon || WantsSummonRequests))
                Client.SendPacket(new VisitRequest { Id = r.Id, Name = r.VisitorName, World = place, Seconds = seconds, Summon = WantsSummonRequests ? r.Summon : null });
            else if (seconds > 0)
                SendInfo(r.Summon
                    ? $"{r.VisitorName} wants to summon you to their {place}: type /yes or /no ({seconds} s)."
                    : $"{r.VisitorName} wants to visit you: type /yes or /no ({seconds} s).");
        }

        // This player asks `target` to let them in where they are (a visit), or to come to them
        // (a summon); false (with the reason told) when they can't. `glass`: asked from the
        // Scrying Glass's Ask to join (SpectatorHub), which reaches realms too.
        public bool AskToVisit(Client target, bool summon = false, bool glass = false)
        {
            var me = Client.Account;
            var them = target.Player;
            var world = summon ? World : them.World;
            var refusal = VisitRules.Refusal(VisitPlace(world, summon ? them : this), them.Name, summon, realm: glass && !summon);
            // a dungeon still being tested takes in admins only (SealedDungeons.WhyAdminsOnly)
            if (refusal == null && !(summon ? target.Account : me).IsAdmin)
                refusal = SealedDungeons.WhyAdminsOnly(world.IdName);
            if (refusal == null && target.Account.IgnoreList.Contains(me.AccountId))
                refusal = "Player not found!";
            VisitBook.Request request = null;
            if (refusal == null)
                refusal = GameServer.Visits.Ask(me.AccountId, Name, target.Account.AccountId, them.Name, world.Id, VisitClock, out request, summon);
            if (refusal != null)
            {
                SendError(refusal);
                return false;
            }
            request.Glass = glass && !summon;

            var place = world.GetDisplayName();
            var secs = VisitBook.TimeoutMs / 1000;
            OnPlayersThread(target, p => p.ShowVisitRequest(request, place, (byte)secs));
            SendInfo(summon
                ? $"Asked {them.Name} to come to your {place}: they have {secs} s to answer. (/summon cancel to take it back)"
                : $"Asked {them.Name} to let you into their {place}: they have {secs} s to answer. (/visit cancel to take it back)");
            return true;
        }

        // A help call is a batch of ordinary summon requests to eligible players.
        public List<VisitBook.Request> AskForHelp(IEnumerable<Client> targets, bool global = false)
        {
            var world = World;
            if (VisitPlace(world, this).Kind != VisitRules.Kind.Instance)
            {
                SendError("You can only call for help from a dungeon or instance.");
                return new List<VisitBook.Request>();
            }
            if (SealedDungeons.WhyAdminsOnly(world.IdName) is { } adminsOnly)
            {
                SendError(adminsOnly);
                return new List<VisitBook.Request>();
            }
            if (world.OwnedBy != 0)
            {
                SendError(VisitRules.OwnDungeon(world.GetDisplayName()));
                return new List<VisitBook.Request>();
            }
            if (world.Begun)
            {
                SendError($"Your climb of {world.GetDisplayName()} has begun: nobody can join it now.");
                return new List<VisitBook.Request>();
            }

            var accountId = Client.Account.AccountId;
            var placeName = world.GetDisplayName();
            var now = VisitClock;
            if (global)
            {
                var cooldownKey = $"helpCallCooldown:{accountId}";
                if (!GameServer.Database.Conn.StringSet(cooldownKey, 1, TimeSpan.FromMilliseconds(VisitBook.HelpCooldownMs), When.NotExists))
                {
                    var remaining = GameServer.Database.Conn.KeyTimeToLive(cooldownKey);
                    var seconds = (int)Math.Ceiling((remaining ?? TimeSpan.FromMilliseconds(VisitBook.HelpCooldownMs)).TotalSeconds);
                    SendError($"Wait {seconds} s before calling for help again.");
                    return new List<VisitBook.Request>();
                }
            }

            var candidates = targets
                .Where(target => target?.Player?.World != null && target.Account != null && target.Account.AccountId != accountId)
                .Where(target =>
                {
                    var player = target.Player;
                    var place = VisitPlace(player.World, player);
                    return place.Kind is VisitRules.Kind.Nexus or VisitRules.Kind.Realm
                        && player.CanBeSeenBy(this)
                        && !target.Account.IgnoreList.Contains(accountId)
                        && VisitRules.Refusal(VisitPlace(world, player), player.Name, summon: true) == null;
                })
                .Select(target => (target.Account.AccountId, target.Player.Name))
                .ToArray();

            if (candidates.Length == 0 && !global)
            {
                SendInfo("No available players can join your world right now.");
                return new List<VisitBook.Request>();
            }

            var refusal = GameServer.Visits.AskMany(accountId, Name, candidates, world.Id, now, out var requests, summon: true, helpCall: global);
            if (refusal != null)
            {
                SendError(refusal);
                return requests;
            }

            foreach (var request in requests)
            {
                var target = GameServer.ConnectionManager.FindClient(request.Target);
                OnPlayersThread(target, player =>
                {
                    player.ShowVisitRequest(request, placeName, (byte)(VisitBook.TimeoutMs / 1000));
                    if (!global)
                        player.HelpCallReceived(Name, Stars, placeName);
                });
            }
            if (global)
                GameServer.ChatManager.HelpCall(this);
            // the Lantern Company answers a call to everyone too
            var company = global ? adventurers.Band.Help(this) : null;
            if (company != null)
                SendInfo(company);
            if (company == null || requests.Count > 0)
                SendInfo(requests.Count == 0
                ? "No available players can join your world right now."
                : $"Asked {requests.Count} players to come to your {placeName}.");
            return requests;
        }

        // /visit cancel or /summon cancel: take back every outgoing request.
        public void WithdrawVisit()
        {
            var requests = GameServer.Visits.WithdrawAll(Client.Account.AccountId);
            if (requests.Count == 0)
            {
                SendInfo("You have no request waiting.");
                return;
            }
            GameServer.RemoteVisits.Withdrawn(Client.Account.AccountId, requests);
            foreach (var r in requests)
            {
                var target = GameServer.ConnectionManager.FindClient(r.Target);
                OnPlayersThread(target, p =>
                {
                    p.ShowVisitRequest(r, "", 0);
                    p.SendInfo($"{r.VisitorName} took back their {Asking(r.Summon)} request.");
                });
            }
            SendInfo(requests.Count == 1
                ? $"Took back your {Asking(requests[0].Summon)} request to {requests[0].TargetName}."
                : $"Took back your {Asking(requests[0].Summon)} requests to {requests.Count} players.");
        }

        // /yes or /no: answer the request waiting, and hide its box.
        public void AnswerVisitByChat(bool yes)
        {
            var r = GameServer.Visits.WaitingFor(Client.Account.AccountId, VisitClock);
            if (r == null)
            {
                SendInfo("Nobody is asking to visit or summon you.");
                return;
            }
            ShowVisitRequest(r, "", 0);
            if (!yes)
                SendInfo(r.Summon ? $"You didn't go to {r.VisitorName}." : $"You didn't let {r.VisitorName} in.");
            AnswerVisit(r.Id, yes);
        }

        // Our answer to request `id`.
        public void AnswerVisit(int id, bool yes)
        {
            var r = GameServer.Visits.Answer(Client.Account.AccountId, id, yes, VisitClock);
            if (r == null)
            {
                if (yes)
                    SendError("That request has run out.");
                return;
            }
            if (r.Server != null)
            {
                // from a player on another world server
                GameServer.RemoteVisits.Answered(this, r, yes);
                return;
            }
            var asker = GameServer.ConnectionManager.FindClient(r.Visitor);
            if (!yes)
            {
                OnPlayersThread(asker, p => p.SendError(r.Summon ? $"{Name} didn't come." : $"{Name} didn't let you in."));
                return;
            }
            if (asker?.Player?.World == null)
            {
                SendError($"{r.VisitorName} has gone.");
                return;
            }
            if (r.Summon)
                GoToSummoner(asker);
            else
                LetVisitorIn(asker, r.VisitorName, r.Glass);
        }

        // A Yes to a visit: the visitor comes to where we are now (which may not be where we were asked).
        private void LetVisitorIn(Client visitor, string visitorName, bool glass = false)
        {
            var world = World;
            var place = VisitPlace(world, visitor.Player);
            var refusal = VisitRules.Refusal(place, Name, realm: glass);
            if (refusal != null)
            {
                SendError($"{visitorName} can't join you here.");
                OnPlayersThread(visitor, p => p.SendError(refusal));
                return;
            }
            var visitorId = visitor.Account.AccountId;
            world.Invite(visitorId);        // even into an Arena game that has started
            if (place.Kind != VisitRules.Kind.Realm)
                world.MarkBeenIn(visitorId);    // once only, even if they never arrive
            OnPlayersThread(visitor, p =>
            {
                if (world.Deleted)
                {
                    p.SendError($"{Name}'s {world.GetDisplayName()} has closed.");
                    return;
                }
                p.SendInfo($"{Name} let you in.");
                ShieldArrival(p.AccountId);
                p.Reconnect(world);
            });
            SendInfo($"{visitorName} is on their way.");
        }

        // A Yes to a summon: we go to where the summoner is now.
        private void GoToSummoner(Client summoner)
        {
            var world = summoner.Player.World;
            var name = summoner.Player.Name;
            var refusal = VisitRules.Refusal(VisitPlace(world, this), Name, summon: true);
            if (refusal != null)
            {
                SendError($"You can't go to {name} there.");
                OnPlayersThread(summoner, p => p.SendError(refusal));
                return;
            }
            var myId = Client.Account.AccountId;
            world.Invite(myId);
            world.MarkBeenIn(myId);
            OnPlayersThread(summoner, p => p.SendInfo($"{Name} is on their way."));
            SendInfo($"Going to {name}.");
            ShieldArrival(AccountId);
            Reconnect(world);
        }

        // Requests that ran out, told to both sides (a No).
        private void TickVisits()
        {
            var book = GameServer.Visits;
            if (!book.Any || Client?.Account == null)
                return;
            foreach (var (r, asVisitor) in book.TakeTimedOut(Client.Account.AccountId, VisitClock))
            {
                if (asVisitor)
                {
                    SendError($"{r.TargetName} didn't answer your {Asking(r.Summon)} request.");
                    continue;
                }
                ShowVisitRequest(r, "", 0);
                SendInfo($"{r.VisitorName}'s {Asking(r.Summon)} request ran out.");
            }
        }
    }
}
