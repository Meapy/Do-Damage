using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.worlds;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The Lantern Company at home: those in the Nexus (three at most) stroll between its waypoints as
    /// the villagers do (NexusVillagers, the same paths), stop, look about and talk; one who has been
    /// here a while walks to the realm's portal and goes in when the realm has room, and whoever
    /// comes home steps out of it. Only the game's Nexus has them, not an admin's copy.
    /// </summary>
    public sealed class NexusCompany
    {
        private const long STAY_MS = 4 * 60000;     // before one goes back out

        private sealed class Walker
        {
            public Adventurer Entity;
            public List<(float X, float Y)> Path = new List<(float X, float Y)>();
            public float Wait;
            public bool Leaving;        // to the portal, and through it
            public bool Talked;
        }

        private readonly World _world;
        private readonly Company _company;
        private readonly WalkPaths _paths;
        private readonly CompanyTalk _talk = new CompanyTalk();
        private readonly Dictionary<int, Walker> _walkers = new Dictionary<int, Walker>();
        private List<(int X, int Y, float Z)> _waypoints;
        private float _clock, _second;
        private bool _begun;

        public NexusCompany(World nexus)
        {
            _world = nexus;
            _company = nexus.GameServer.Company;
            _paths = new WalkPaths(nexus);
        }

        public void Update(ref TickTime time)
        {
            var dt = time.DeltaTime;
            _clock += dt;
            // the map's objects come in over the first ticks
            if (_clock < 3)
                return;
            _waypoints ??= _world.RegionTiles(TileRegion.Nexus_Waypoint).Select(r => (r.Point.X, r.Point.Y, r.Z)).ToList();
            if (_waypoints.Count < 2)
                return;
            _talk.Tick(dt);

            _second -= dt;
            if (_second <= 0)
            {
                _second = 1;
                Balance();
            }

            // one search for a path a tick
            var searched = false;
            foreach (var w in _walkers.Values)
            {
                if (w.Path.Count > 0)
                {
                    _paths.Step(w.Entity, w.Path, Company.Speed(w.Entity.Who) * dt);
                    if (w.Path.Count == 0)
                    {
                        w.Wait = 8 + (float)Random.Shared.NextDouble() * 16;
                        w.Talked = false;
                    }
                    continue;
                }
                w.Wait -= dt;
                if (w.Leaving)
                    continue;
                // somebody has stopped on it: it moves along
                if (w.Wait > 1 && _world.Players.Values.Any(p => p.SqDistTo(w.Entity) < 0.6f))
                    w.Wait = Math.Min(w.Wait, 1);
                if (!w.Talked && w.Wait > 3 && _talk.Ready)
                    Talk(w);
                if (w.Wait > 0 || searched)
                    continue;
                searched = true;
                Stroll(w);
            }
        }

        // who should be here is, and who has gone isn't
        private void Balance()
        {
            var on = _company.On;
            var next = on ? _company.NextForRealm(STAY_MS) : null;
            var here = on ? _company.In(Company.Place.Nexus) : Array.Empty<int>();
            foreach (var who in _walkers.Keys.Except(here).ToArray())
                Remove(who);
            foreach (var who in here)
                if (!_walkers.ContainsKey(who))
                    Add(who);
            _begun = true;

            if (next is int going && _walkers.TryGetValue(going, out var w) && !w.Leaving && _walkers.Values.All(o => !o.Leaving))
            {
                // to the portal on foot; with no way there, only away
                w.Leaving = true;
                w.Path = (Portal() is { } at ? _paths.To(w.Entity, at.X, at.Y, at.Z) : null) ?? new List<(float X, float Y)>();
                w.Wait = 0;
            }
            foreach (var gone in _walkers.Values.Where(o => o.Leaving && o.Path.Count == 0).ToArray())
            {
                _company.Move(gone.Entity.Who, _company.Wanted > 0 ? Company.Place.Realm : Company.Place.Nexus);
                Remove(gone.Entity.Who);
            }
        }

        // the realm's portal: its floor is walked onto
        private (float X, float Y, float Z)? Portal() => _world.Marker(TileRegion.Realm2_Portal);

        private void Add(int who)
        {
            // out of the portal, home from the realm; as the server starts, about the place
            var at = _begun ? Portal() : null;
            if (at == null || !_paths.Walkable((int)at.Value.X, (int)at.Value.Y, _paths.LevelOf((int)at.Value.X, (int)at.Value.Y, at.Value.Z) ?? 0))
            {
                var (x, y, z) = _waypoints[Random.Shared.Next(_waypoints.Count)];
                at = (x + 0.5f, y + 0.5f, z);
            }
            var e = new Adventurer(_world.GameServer, who);
            e.Move(at.Value.X, at.Value.Y);
            e.Z = at.Value.Z;
            _world.EnterWorld(e);
            _walkers[who] = new Walker { Entity = e, Wait = 1 + (float)Random.Shared.NextDouble() * 5 };
        }

        private void Remove(int who)
        {
            if (!_walkers.Remove(who, out var w))
                return;
            if (w.Entity.World != null)
                _world.LeaveWorld(w.Entity);
        }

        private void Stroll(Walker w)
        {
            var e = w.Entity;
            // off to a friend, if one is standing about, else somewhere not too far
            var friend = _walkers.TryGetValue(Company.Friend(e.Who), out var f) && f.Path.Count == 0 && !f.Leaving ? f.Entity : null;
            if (friend != null && e.DistTo(friend) > 4 && Random.Shared.NextDouble() < 0.35)
                w.Path = _paths.To(e, friend.X + 1, friend.Y, friend.Z) ?? new List<(float X, float Y)>();
            if (w.Path.Count == 0)
            {
                // mostly to where somebody is, so they're met
                var near = Random.Shared.NextDouble() < 0.7
                    ? _waypoints.Where(p => Dist(e, p.X, p.Y) > 3 && _world.Players.Values.Any(o => o.DistTo(p.X, p.Y) < 12)).ToList()
                    : new List<(int X, int Y, float Z)>();
                if (near.Count == 0)
                    near = _waypoints.Where(p => Dist(e, p.X, p.Y) is > 3 and < 45).ToList();
                if (near.Count == 0)
                    near = _waypoints;
                var to = near[Random.Shared.Next(near.Count)];
                w.Path = _paths.To(e, to.X + 0.5f, to.Y + 0.5f, to.Z) ?? new List<(float X, float Y)>();
            }
            if (w.Path.Count == 0)
                w.Wait = 5;
        }

        private void Talk(Walker w)
        {
            var other = _walkers.Values.FirstOrDefault(o => o != w && o.Path.Count == 0 && !o.Leaving && o.Entity.DistTo(w.Entity) < 4 && o.Wait > 3);
            w.Talked = true;
            if (other != null && _talk.Chat(w.Entity, other.Entity))
            {
                other.Talked = true;
                w.Wait = Math.Max(w.Wait, 6);
                other.Wait = Math.Max(other.Wait, 6);
                return;
            }
            if (Random.Shared.NextDouble() < 0.5)
                _talk.Say(w.Entity, _world.Players.Values.Any(p => p.SqDistTo(w.Entity) < 4 * 4) && Random.Shared.NextDouble() < 0.5
                    ? CompanyLines.When.Greet : CompanyLines.When.Idle);
        }

        private static float Dist(Adventurer e, float x, float y) => MathF.Sqrt((e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y));

        /// <summary>For /company status.</summary>
        public string Status() => string.Join(", ", _walkers.Values.Select(w => $"{Company.Names[w.Entity.Who]} ({w.Entity.X:0}, {w.Entity.Y:0}{(w.Leaving ? ", leaving" : "")})"));
    }
}
