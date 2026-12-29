using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking;

namespace WorldServer.core.worlds.impl.doomed
{
    // Zombies: endless waves of zombies over the whole map.
    public sealed class DoomedZombies : DoomedMinigame
    {
        private static readonly string[] Zombies = { "Zombie", "Hell Hound", "Crawler" };
        private const string SpecialZombie = "Zombie of Draconis";
        private bool _waiting;
        public int Wave { get; private set; }

        public DoomedZombies(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent) { }

        private void SpawnWave()
        {
            // Doomed Realms threw 1000 zombies at random spots of a 254x254 area; about a ninth landed
            // on this map. Here they all land on it, on open ground.
            var spawned = 0;
            for (var tries = 0; spawned < 110 && tries < 5000; tries++)
            {
                var x = Random.Shared.Next(1, Map.Width - 1) + 0.5f;
                var y = Random.Shared.Next(1, Map.Height - 1) + 0.5f;
                if (!IsPassable(x, y, true))
                    continue;
                Spawn(Zombies[Random.Shared.Next(Zombies.Length)], x, y);
                spawned++;
            }
            if (Wave % 5 == 0) // its unused SpecialZombies: a Zombie of Draconis every fifth wave
            {
                var spawn = GetSpawnPoints();
                if (spawn.Length > 0)
                {
                    var p = spawn[Random.Shared.Next(spawn.Length)].Key;
                    Spawn(SpecialZombie, p.X + 0.5f, p.Y + 0.5f);
                }
            }
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (Players.Count == 0)
            {
                foreach (var e in Hostiles.ToList())
                    LeaveWorld(e);
                Wave = 0;
                _waiting = false;
                return;
            }
            if (Hostiles.Any() || _waiting)
                return;
            Wave++;
            _waiting = true;
            Countdown(5, s => NotifyAll(0xffff00ff, $"Wave {Wave} Starting in {s}..."), () =>
            {
                NotifyAll(0xffff00ff, $"Wave {Wave} Starting...");
                SpawnWave();
                _waiting = false;
            });
        }
    }

    // Zombies Minigame: defend the tower; each zombie that reaches it damages it.
    public sealed class DoomedZombieGame : DoomedMinigame
    {
        private static readonly string[] SpawningZombies = { "Regular Zombie", "Regular Zombie", "Speedy Zombie", "Tank Zombie" };
        private List<IntPoint> _zombieSpawns;
        private IntPoint? _towerPoint;
        private Entity _tower;
        private bool _started, _counting, _finished;
        private int _famePot, _towerHp = 50, _wave, _zombieAmount = 1;

        public DoomedZombieGame(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent) { }

        public override bool AllowedAccess(Client client) => base.AllowedAccess(client) && (Joinable || client.Account.Admin);
        public override bool Joinable => !_started;

        public override void Init()
        {
            base.Init();
            _zombieSpawns = RegionPoints(TileRegion.Defender);
            var enemy = RegionPoints(TileRegion.Enemy);
            if (enemy.Count > 0)
                _towerPoint = enemy.OrderBy(p => p.Y).ThenBy(p => p.X).First();
        }

        private void SpawnZombies()
        {
            if (_zombieSpawns.Count == 0)
                return;
            for (var i = 0; i < _zombieAmount; i++)
            {
                var p = _zombieSpawns[Random.Shared.Next(_zombieSpawns.Count)];
                Spawn(SpawningZombies[Random.Shared.Next(SpawningZombies.Length)], p.X, p.Y);
            }
        }

        public override void BehaviorEvent(string type)
        {
            var parts = type.Split(':');
            if (parts.Length < 2 || parts[0] != "dmg" || _finished || !int.TryParse(parts[1], out var dmg))
                return;
            _towerHp -= dmg;
            if (_towerHp > 0)
            {
                DoomedWorlds.Say(this, "#Zombies", $"Your tower's been damaged! {_towerHp} HP left.");
                return;
            }
            _finished = true;
            DoomedWorlds.Say(this, "#Zombies", $"Your tower's been destroyed! You each earn {_famePot} fame!");
            foreach (var p in Players.Values)
            {
                DoomedWorlds.GiveFame(p, _famePot, "Zombies", "zombies");
                DoomedWorlds.Notify(p, 0xFFFF6600, "+" + _famePot + " Fame");
            }
            if (_tower != null)
                LeaveWorld(_tower);
            foreach (var e in Hostiles.ToList())
                LeaveWorld(e);
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (Players.Count == 0 || _finished)
                return;

            if (!_started && !_counting)
            {
                GameServer.ChatManager.ServerAnnounce("A zombie minigame has been started. Closing in 1 minute!");
                if (_towerPoint is IntPoint t)
                    _tower = Spawn("Zombie Tower", t.X + 0.5f, t.Y + 0.5f);
                _counting = true;
                Countdown(60, s => NotifyAll(0xffff0000, s + " Second" + (s == 1 ? "" : "s")), () =>
                {
                    _started = true;
                    _counting = false;
                });
                return;
            }

            if (_started && !_counting && !Hostiles.Any())
            {
                _wave++;
                _zombieAmount += Players.Count;
                _famePot += _wave / 4;
                _counting = true;
                Countdown(5, s => NotifyAll(0xffff0000, (s == 5 ? "Wave " + _wave + " - " : "") + s + " Second" + (s == 1 ? "" : "s")), () =>
                {
                    _counting = false;
                    SpawnZombies();
                });
            }
        }
    }
}
