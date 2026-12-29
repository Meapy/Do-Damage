using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.logic.doomed;
using WorldServer.networking.packets.outgoing;

// The Doomed Realms worlds that run a game of their own (its wserver/realm/worlds/BattleArena.cs,
// BattleArena2.cs, ZombieMap.cs, ZombieMG.cs, Herding.cs and Shop.cs). Their worlds are in
// custom/DoomedRealmsWorlds.xml; WorldManager.CreateNewWorld asks Create for them.
namespace WorldServer.core.worlds.impl.doomed
{
    public static class DoomedWorlds
    {
        public static World Create(GameServer gameServer, int id, WorldResource resource, World parent)
        {
            switch (resource.IdName)
            {
                case ArenaName: return new DoomedBattleArena(gameServer, id, resource, parent);
                case "Zombies": return new DoomedZombies(gameServer, id, resource, parent);
                case "Zombies Minigame": return new DoomedZombieGame(gameServer, id, resource, parent);
                case "Sheep Herding Minigame": return new DoomedHerding(gameServer, id, resource, parent);
                case "Shop": return new DoomedShop(gameServer, id, resource, parent);
                case Shared.crucible.CrucibleRules.WorldName: return new crucible.CrucibleWorld(gameServer, id, resource, parent);
                default: return null;
            }
        }

        // the Arena (Doomed Realms' Battle Arena) and its portal: the
        // Nexus garden's, a sand pit sunk into the shrine's floor (tools/build_nexus_garden.py; the
        // old standing one was Doomed Realms' "Battle Arena Portal")
        public const string ArenaName = "Arena";
        public const string ArenaPortal = "NG Arena Portal";

        // the Arena portal in the shrine of the realm portals, on the map's Arena_Portal tile
        // (tools/build_nexus.py ARENA_PORTALS, build_nexus_islands.py), else where the garden had
        // it, west of Realm 2's vortex (Doomed Realms only opened it for 30 seconds with its /arena
        // command)
        private static readonly (string Portal, TileRegion Marker, float X, float Y)[] NexusPortals =
        {
            (ArenaPortal, TileRegion.Arena_Portal, 34.5f, 31.5f),
        };

        public static void AddNexusPortals(World nexus)
        {
            foreach (var (portal, marker, x, y) in NexusPortals)
            {
                var (px, py, pz) = nexus.Marker(marker) ?? (x, y, 0f);
                if (nexus.IsPassable(px, py, true))
                    nexus.CreateNewEntity(portal, px, py, nexus.Levels == null ? (float?)null : pz);
                if (portal == ArenaPortal)
                    AddCruciblePortal(nexus, px, py, pz);
            }
        }

        // the Crucible's portal (Shared.crucible.CrucibleRules), sunk into the floor four tiles
        // across as the Arena's pit is: on the map's Crucible_Portal tile (the islands' shrine,
        // across Realm 2's vortex from the Arena's pit), else across the vortex from the Arena's, else
        // the nearest open floor a pit's width clear of it
        private static void AddCruciblePortal(World nexus, float ax, float ay, float az)
        {
            var z = nexus.Levels == null ? (float?)null : az;
            if (nexus.Marker(TileRegion.Crucible_Portal) is { } at)
            {
                nexus.CreateNewEntity(Shared.crucible.CrucibleRules.PortalName, at.X, at.Y, nexus.Levels == null ? (float?)null : at.Z);
                return;
            }
            var spots = new List<(int, int)>();
            if (nexus.Marker(TileRegion.Realm2_Portal) is { } v)
                spots.Add(((int)(2 * v.X - ax), (int)(2 * v.Y - ay)));
            foreach (var (dx, dy) in new[] { (5, 0), (-5, 0), (0, 5), (0, -5), (5, 2), (-5, 2), (5, -2), (-5, -2), (6, 0), (-6, 0), (0, 6), (0, -6) })
                spots.Add(((int)ax + dx, (int)ay + dy));
            foreach (var (x, y) in spots)
            {
                if (!PitClear(nexus, x, y))
                    continue;
                nexus.CreateNewEntity(Shared.crucible.CrucibleRules.PortalName, x + 0.5f, y + 0.5f, z);
                return;
            }
        }

        // five by five squares of open floor round (x, y), with nothing standing on them
        private static bool PitClear(World nexus, int x, int y)
        {
            for (var oy = -2; oy <= 2; oy++)
                for (var ox = -2; ox <= 2; ox++)
                    if (!nexus.Map.Contains(x + ox, y + oy) || !nexus.IsPassable(x + ox + 0.5, y + oy + 0.5, true)
                        || nexus.Map[x + ox, y + oy].ObjType != 0)
                        return false;
            return true;
        }

        // A portal keeps the world it opened; once that minigame has started or closed, it opens a new one.
        public static void RefreshPortal(Portal portal)
        {
            var world = portal.WorldInstance;
            if (world == null)
                return;
            if (world.Deleted || portal.GameServer.WorldManager.GetWorld(world.Id) == null || (world is DoomedMinigame m && !m.Joinable))
                portal.WorldInstance = null;
        }

        // /arena: into the game the Nexus's Arena portal leads to, opening one (for the portal too)
        // when there is none, so the command and the portal always lead to the same game
        public static void JoinArena(Player player)
        {
            var nexus = player.GameServer.WorldManager.Nexus;
            nexus.Post(() =>
            {
                var portal = nexus.Portals.Values.FirstOrDefault(p => p.ObjectDesc.IdName == ArenaPortal);
                if (portal == null)
                {
                    player.SendError("The Arena is closed.");
                    return;
                }
                RefreshPortal(portal);
                if (portal.WorldInstance != null)
                {
                    player.Reconnect(portal.WorldInstance);
                    return;
                }
                if (portal.Opening != null)
                {
                    player.SendInfo("The Arena is opening: try again in a moment.");
                    return;
                }
                portal.Opening = new List<Player>();
                player.GameServer.WorldManager.CreateNewWorldAsync(ArenaName, nexus, built =>
                {
                    var waiting = portal.Opening;
                    portal.Opening = null;
                    if (built == null)
                    {
                        player.SendError("[Bug] Unable to open the Arena.");
                        return;
                    }
                    portal.WorldInstance = built;
                    player.Reconnect(built);
                    // anyone who took the portal meanwhile goes in too
                    foreach (var p in waiting ?? new List<Player>())
                        if (p.Client != null && !p.Dead && p.World == nexus)
                            p.Reconnect(built);
                });
            });
        }

        // `why` names a payout the logs don't show elsewhere (the minigames), for tracing fame
        public static void GiveFame(Player player, int amount, string why = null, string source = "doomedWorld")
        {
            if (amount == 0 || player.Client?.Account == null)
                return;
            var acc = player.Client.Account;
            if (why != null)
                WorldServer.utils.StaticLogger.Instance.Info($"Fame: <{player.Name} {player.AccountId}> got {amount} fame from {why}");
            player.GameServer.Database.UpdateCurrency(acc, amount, CurrencyType.Fame, source: source)
                .ContinueWith(_ => player.CurrentFame = acc.Fame);
        }

        public static void Notify(Player player, uint color, string message) =>
            player.Client.SendPacket(new Notification() { ObjectId = player.Id, Color = new ARGB(color), Message = message });

        public static void Say(World world, string name, string text)
        {
            foreach (var p in world.Players.Values)
                p.Client.SendPacket(new Text() { Name = name, ObjectId = -1, NumStars = -1, BubbleTime = 0, Recipient = "", Txt = text });
        }
    }

    // A world that counts down in whole seconds, as the Doomed Realms minigames did with timers.
    public abstract class DoomedMinigame : World, IDoomedEventWorld
    {
        private int _countdown = -1;
        private int _countdownMs;
        private Action<int> _onSecond;
        private Action _onDone;
        private bool _goUsed;

        protected DoomedMinigame(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent) { }

        public virtual void BehaviorEvent(string type) { }

        // whether new players can still join (the countdown before the game hasn't ended)
        public virtual bool Joinable => true;
        protected override string NoEntry => "That game has already started. Wait for the next one.";

        protected bool CountingDown => _countdown >= 0;

        // whether this countdown was cut already (CutCountdown works once per countdown)
        protected bool CountdownCut => _goUsed;

        // onSecond(n) runs for n = seconds .. 1, then onDone
        protected void Countdown(int seconds, Action<int> onSecond, Action onDone)
        {
            _countdown = seconds;
            _countdownMs = 0;
            _goUsed = false;
            _onSecond = onSecond;
            _onDone = onDone;
            onSecond?.Invoke(seconds);
        }

        // cuts the running countdown to `seconds`, once per countdown; false if it couldn't
        protected bool CutCountdown(int seconds)
        {
            if (_countdown <= seconds || _goUsed)
                return false;
            _goUsed = true;
            _countdown = seconds;
            _countdownMs = 0;
            _onSecond?.Invoke(seconds);
            return true;
        }

        // the monsters of the game: enemies that aren't players' allies or walls (destructible walls
        // are enemies in betterSkillys but were walls in Doomed Realms)
        protected IEnumerable<Enemy> Hostiles => Enemies.Values.Where(e => !e.Dead && e.AllyOwnerId == -1 && !e.ObjectDesc.Static && e.ObjectDesc.Class != "Wall");

        protected Entity Spawn(string id, float x, float y)
        {
            if (!GameServer.Resources.GameData.IdToObjectType.TryGetValue(id, out var type))
                return null;
            var e = Entity.Resolve(GameServer, type);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        protected void NotifyAll(uint color, string message)
        {
            foreach (var p in Players.Values)
                DoomedWorlds.Notify(p, color, message);
        }

        protected List<IntPoint> RegionPoints(TileRegion region) =>
            Map.Regions.Where(r => r.Value == region).Select(r => r.Key).ToList();

        protected override void UpdateLogic(ref TickTime time)
        {
            if (_countdown >= 0)
            {
                _countdownMs += time.ElapsedMsDelta;
                while (_countdown >= 0 && _countdownMs >= 1000)
                {
                    _countdownMs -= 1000;
                    _countdown--;
                    if (_countdown > 0)
                        _onSecond?.Invoke(_countdown);
                    else
                    {
                        _countdown = -1;
                        var done = _onDone;
                        _onDone = null;
                        done?.Invoke();
                    }
                }
            }
            base.UpdateLogic(ref time);
        }
    }
}
