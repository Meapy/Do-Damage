using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.worlds
{
    public sealed class RealmPortalMonitor
    {
        public const int MAX_PER_REALM = 85;

        private static readonly List<string> Names = new List<string>()
        {
            "Lich", "Goblin", "Ghost",
            "Giant", "Gorgon","Blob",
            "Leviathan", "Unicorn", "Minotaur",
            "Cube", "Pirate", "Spider",
            "Snake", "Deathmage", "Gargoyle",
            "Scorpion", "Djinn", "Phoenix",
            "Satyr", "Drake", "Orc",
            "Flayer", "Cyclops", "Sprite",
            "Chimera", "Kraken", "Hydra",
            "Slime", "Ogre", "Hobbit",
            "Titan", "Medusa", "Golem",
            "Demon", "Skeleton", "Mummy",
            "Imp", "Bat", "Wyrm",
            "Spectre", "Reaper", "Beholder",
            "Dragon", "Harpy"
        };


        // the Nexus's Realm 2 is named apart from the realms
        private static readonly List<string> Realm2Names = new List<string>()
        {
            "Zenith", "Eclipse", "Tempest", "Aurora", "Solstice", "Equinox",
            "Nebula", "Halcyon", "Umbra", "Verdance", "Maelstrom", "Empyrean"
        };

        // Only Realm 2 has a portal in the Nexus: its vortex, sunk into the shrine's floor on the
        // `Realm2 Portal` tile (tools/build_nexus_garden.py), drawn flat several tiles across by the
        // Rust client (`GroundSize`). Dungeons' Realm Portals lead to it too (UsePortalHandler). The
        // other realms are kept open here with no way in but an admin's /realm classic.
        private const string REALM2_PORTAL = "NG Realm2 Vortex";

        private readonly object _access = new object();
        private readonly GameServer _gameServer;
        private readonly World _world;

        private readonly Dictionary<int, Portal> _portals = new Dictionary<int, Portal>();
        private readonly List<string> _actives = new List<string>();
        // realms that couldn't be built: after three it stops trying, rather than every tick
        private int _realmFailures;
        private bool _realm2Building;       // the Nexus's Realm 2 is being built
        private int _realm2Failures;

        public RealmPortalMonitor(GameServer manager, World world)
        {
            _gameServer = manager;
            _world = world;
        }

        // a name no open realm has; with all of them out, any
        private static string Pick(List<string> names) => names[Random.Shared.Next(names.Count)];

        private string FreeName()
        {
            var free = Names.Where(n => !_actives.Contains(n)).ToList();
            return Pick(free.Count > 0 ? free : Names);
        }

        public void CreateNewRealm()
        {
            lock (_access)
            {
                // the realms the last world server had come back first, by their names
                var restore = _gameServer.WorldManager.TakeRestore(false);
                var name = restore?.Name ?? FreeName();
                _actives.Add(name);
                _gameServer.WorldManager.CreateNewRealmAsync(name, () =>
                {
                    lock (_access)
                    {
                        _actives.Remove(name);
                        _realmFailures++;
                    }
                }, restore);
            }
        }

        public void AddPortal(Realm2World world)
        {
            lock (_access)
            {
                if (_portals.ContainsKey(world.Id))
                    return;

                // on the islands, on the portals' floor (the ground there)
                var pos = Realm2Spot();
                if (_world.CreateNewEntity(REALM2_PORTAL, pos.X + 0.5f, pos.Y + 0.5f) is not Portal portal)
                {
                    WorldServer.utils.StaticLogger.Instance.Error($"{_world.IdName}: no portal {REALM2_PORTAL} to {PortalName(world)}");
                    return;
                }
                portal.WorldInstance = world;
                portal.Name = $"{PortalName(world)} (0/{MAX_PER_REALM})";
                world.HasNexusPortal = true;
                _realm2Building = false;

                _portals.Add(world.Id, portal);
            }
        }

        public bool PortalIsOpen(int worldId)
        {
            lock (_access)
            {
                if (!_portals.ContainsKey(worldId))
                    return false;
                return _portals[worldId].Usable && !_portals[worldId].Locked;
            }
        }

        public void OpenPortal(int worldId)
        {
            lock (_access)
            {
                if (!_portals.ContainsKey(worldId))
                    return;

                var portal = _portals[worldId];
                if (!portal.Usable)
                    _portals[worldId].Usable = true;
            }
        }

        public void ClosePortal(int worldId)
        {
            lock (_access)
            {
                if (!_portals.ContainsKey(worldId))
                    return;

                var portal = _portals[worldId];
                if (portal.Usable)
                    portal.Usable = false;
            }
        }

        // a second Nexus (an admin's copy, NexusWorld.IsMain) opens no realms: it shows the real
        // Nexus's, a portal for each, open and shut as theirs are
        private RealmPortalMonitor Main => _world is NexusWorld { IsMain: false } ? _gameServer.WorldManager.Nexus?.PortalMonitor : null;

        public void Update(ref TickTime time)
        {
            var main = Main;
            if (main != null && main != this)
            {
                Mirror(main);
                return;
            }
            lock (_access)
            {
                CreateRealmIfExists();
                CreateRealm2IfNone();

                foreach (var p in _portals.Values)
                {
                    var count = 0;
                    p.WorldInstance.GetPlayerCount(ref count);

                    var updatedCount = $"{PortalName(p.WorldInstance)} ({Math.Min(count, p.WorldInstance.MaxPlayers)}/{p.WorldInstance.MaxPlayers})";

                    if (p.Name.Equals(updatedCount))
                        continue;
                    p.Name = updatedCount;
                }
            }
        }

        private void Mirror(RealmPortalMonitor main)
        {
            List<(World World, bool Usable)> theirs;
            lock (main._access)
                theirs = main._portals.Values.Where(p => p.WorldInstance != null).Select(p => (p.WorldInstance, p.Usable)).ToList();
            lock (_access)
            {
                foreach (var id in _portals.Keys.Where(id => theirs.All(t => t.World.Id != id)).ToList())
                {
                    _world.LeaveWorld(_portals[id]);
                    _portals.Remove(id);
                }
                foreach (var (world, usable) in theirs)
                {
                    if (!_portals.ContainsKey(world.Id) && world is Realm2World realm2)
                        AddPortal(realm2);
                    if (!_portals.TryGetValue(world.Id, out var portal))
                        continue;
                    portal.Usable = usable;
                    var count = 0;
                    world.GetPlayerCount(ref count);
                    var name = $"{PortalName(world)} ({Math.Min(count, world.MaxPlayers)}/{world.MaxPlayers})";
                    if (!portal.Name.Equals(name))
                        portal.Name = name;
                }
            }
        }

        private void CreateRealmIfExists()
        {
            if (_realmFailures >= 3 || _actives.Count >= _gameServer.Configuration.serverSettings.maxRealms)
                return;

            var totalPlayers = _world.GameServer.ConnectionManager.GetPlayerCount();
            var realmsNeeded = 1 + totalPlayers / (MAX_PER_REALM + 15);
            if (_actives.Count < realmsNeeded || _gameServer.WorldManager.HasRestore(false))
                CreateNewRealm();
        }

        /// <summary>The Nexus's Realm 2, the one its portal leads to (null while it's being built).</summary>
        public Realm2World Realm2()
        {
            lock (_access)
                return _portals.Values.Select(p => p.WorldInstance).OfType<Realm2World>().FirstOrDefault(w => !w.Closed);
        }

        private static string PortalName(World world) => world is Realm2World ? $"Realm 2: {world.GetDisplayName()}" : world.GetDisplayName();

        // One Realm 2 always open from the Nexus (beside those its key opens): a new one once it closes
        private void CreateRealm2IfNone()
        {
            if (_realm2Building || _realm2Failures >= 3 || _portals.Values.Any(p => p.WorldInstance is Realm2World))
                return;
            var taken = _gameServer.WorldManager.GetWorlds().Select(w => w.DisplayName).ToHashSet();
            var free = Realm2Names.Where(n => !taken.Contains(n)).ToList();
            var restore = _gameServer.WorldManager.TakeRestore(true);
            var name = restore?.Name ?? Pick(free.Count > 0 ? free : Realm2Names);
            _realm2Building = true;
            _gameServer.WorldManager.CreateNewRealm2Async(name, _ =>
            {
                lock (_access)
                {
                    _realm2Building = false;
                    _realm2Failures++;
                }
            }, restore);
        }

        public void RemovePortal(int worldId)
        {
            lock (_access)
            {
                if (!_portals.TryGetValue(worldId, out var portal))
                    return;

                _world.LeaveWorld(portal);
                _portals.Remove(worldId);
            }
        }

        /// <summary>A realm (not a Realm 2) has closed: its name is free, and another opens in its place.</summary>
        public void RealmGone(World realm)
        {
            lock (_access)
            {
                _actives.Remove(realm.DisplayName);
            }
        }

        // Realm 2's own tile, else a free `Realm Portals` one
        private Position Realm2Spot()
        {
            foreach (var (t, _) in _world.RegionTiles(TileRegion.Realm2_Portal))
                if (!_portals.Values.Any(p => p.X == t.X + 0.5f && p.Y == t.Y + 0.5f))
                    return new Position(t.X, t.Y);
            return GetRandPosition();
        }

        // a free `Realm Portals` tile at random, or any of them when all are taken
        private Position GetRandPosition()
        {
            var tiles = _world.RegionTiles(TileRegion.Realm_Portals).Select(t => t.Point).ToList();
            if (tiles.Count == 0)
                return new Position(0, 0);
            var free = tiles.Where(k => !_portals.Values.Any(p => p.X == k.X + 0.5f && p.Y == k.Y + 0.5f)).ToList();
            var pick = (free.Count > 0 ? free : tiles)[Random.Shared.Next((free.Count > 0 ? free : tiles).Count)];
            return new Position(pick.X, pick.Y);
        }
    }
}
