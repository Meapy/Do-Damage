using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.core.structures;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Lost Halls, laid out anew each visit as Exalted Sanctum lays them out
    /// (Shared.terrain.LostHallsLayout; its realm/worlds/LostHalls.cs, AGPL-3.0, as this repository).
    /// - A pillar stands before each door out of the spawn; its fall opens that side.
    /// - The flame in each of the five flame pots flies to the Agonized Titan. The third wakes him: 50
    ///   seconds later he takes them and fights, and his death opens the Cultist Hideout.
    /// - The Marble Defender's death opens the way to the Marble Colossus, who comes only then. As the
    ///   Colossus wakes he walls up the Defender's room and the hallway behind everyone; the walls go
    ///   when he falls, or once nobody is left in his room.
    /// Teleporting stays allowed. The Elder Lost Halls are the same, of the Elder halls' grounds, walls
    /// and monsters. Their fights are in BehaviorDb.LostHalls.cs, BehaviorDb.LostHallsRooms.cs,
    /// ColossusFights.cs and HallsFights.cs.
    /// </summary>
    public sealed class LostHallsWorld : World
    {
        public const string Name = "Lost Halls", ElderName = "Elder Lost Halls";
        public const int FlamesNeeded = 3, AbsorbMs = 50000, FlameFlightMs = 3000, WarnMs = 45100;
        private const int ShrinkFromMs = 200, ShrinkPerSecond = 80, EmptyMs = 10000;
        /// <summary>How far round its middle the Colossus's room reaches.</summary>
        private const double BossRoom = 17.5;
        private const string Loose = "LH Evil Spirit 2", Circling = "LH Evil Spirit 3";
        /// <summary>Each flame's circle round the Titan.</summary>
        public static readonly double[] FlameRadius = { 3.1, 5.4, 5.5 };

        public bool Elder { get; }
        internal LostHallsLayout.Summary Layout { get; private set; }
        public int Flames { get; private set; }
        /// <summary>Milliseconds since the third flame reached the Titan, or -1.</summary>
        public int SinceThirdFlame { get; private set; } = -1;
        public bool CultOpen { get; private set; }
        public bool ColossusHere { get; private set; }
        public bool Sealed => _sealed.Count > 0;

        private sealed class Flight
        {
            public int Ms, Size;
        }

        private readonly Dictionary<Entity, Flight> _flights = new Dictionary<Entity, Flight>();
        private readonly Dictionary<Entity, double> _circling = new Dictionary<Entity, double>();
        private readonly Dictionary<(int, int), int> _looks = new Dictionary<(int, int), int>();
        // the squares the seal walled up, with the ground they had
        private readonly List<(int x, int y, ushort ground)> _sealed = new List<(int, int, ushort)>();
        private bool _warned, _taken, _defenderAwake;
        private int _emptyMs;

        public LostHallsWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            Elder = resource.IdName == ElderName;
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Halls {Id}] {text}");

        /// <summary>These halls' version of one of their objects.</summary>
        private string Own(string name) =>
            Elder && GameServer.Resources.GameData.IdToObjectType.ContainsKey("Elder " + name) ? "Elder " + name : name;

        private ushort Ground(string name)
        {
            var tiles = GameServer.Resources.GameData.IdToTileType;
            return Elder && tiles.TryGetValue("Elder " + name, out var own) ? own : tiles[name];
        }

        private static string Plain(Entity e)
        {
            var id = e.ObjectDesc?.IdName ?? "";
            return id.StartsWith("Empowered ") ? "" : id.StartsWith("Elder ") ? id.Substring(6) : id;
        }

        // a new layout; the fixed map (a sample of one) only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = LostHallsLayout.Generate(seed, out var s);
                if (Elder)
                    LostHallsLayout.ToElder(GameServer.Resources.GameData, grid, s);
                // (its objects join as the map loads: their looks come first)
                foreach (var (x, y, look) in s.Eyes)
                    _looks[(x, y)] = look;
                Layout = s;
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                Log($"seed {seed}, {s.Rooms.Count} rooms{(s.Loop ? " and a loop" : "")}, {s.Enemies} monsters; the Defender at {s.DefenderX},{s.DefenderY}, " +
                    $"the Titan at {s.TitanX},{s.TitanY}, flame pots at {string.Join(" ", s.FlamePots.Select(p => $"{p.x},{p.y}"))}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"{IdName} layout failed, using the fixed map: {e}");
                Layout = null;
                _looks.Clear();
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void AddToWorld(Entity entity)
        {
            base.AddToWorld(entity);
            if (Layout == null || entity is Player)
                return;
            var id = Plain(entity);
            if (id == LostHallsLayout.CultLocked && entity is Portal locked)
                locked.LockedHint = "The Agonized Titan holds this portal shut.";
            if (id is "LH Halls Eye" or "LH Marble Colossus Eye" or "LH Halls Colossus Pillar" && _looks.TryGetValue(((int)entity.X, (int)entity.Y), out var look))
                entity.AltTextureIndex = look;
        }

        private Entity Add(string name, double x, double y)
        {
            var e = Entity.Resolve(GameServer, Own(name));
            if (e == null)
                return null;
            e.Move((float)x, (float)y);
            EnterWorld(e);
            return e;
        }

        // ---- the doors -----------------------------------------------------------------------------

        private void Clear(IEnumerable<(int x, int y)> walls)
        {
            foreach (var (x, y) in walls)
                if (Map.Contains(x, y) && Map[x, y].ObjType != 0)
                    TombCourt.Court.Unplace(Map[x, y]);
            foreach (var p in Players.Values)
                p.UpdateTiles();
        }

        /// <summary>A spawn pillar fell: the walls of the side it stood before go.</summary>
        public void PillarDied(Entity pillar)
        {
            if (Layout == null || Layout.SpawnPillars.Count == 0)
                return;
            var side = Layout.SpawnPillars.OrderBy(p => Math.Pow(p.x + 0.5 - pillar.X, 2) + Math.Pow(p.y + 0.5 - pillar.Y, 2)).First().side;
            if (Layout.SpawnWalls.Remove(side, out var walls))
                Clear(walls);
        }

        /// <summary>The arrow leads to the Marble Defender only once he has woken: until then he is for the players to find.</summary>
        public bool Waits(Entity quest) => !_defenderAwake && Layout != null && Plain(quest) == LostHallsLayout.Defender;

        public void DefenderWakes() => _defenderAwake = true;

        /// <summary>The Marble Defender fell: the walls behind him go, and the Marble Colossus stands in his room.</summary>
        public void DefenderDied(Entity defender)
        {
            if (Layout == null || ColossusHere || defender.Spawned)
                return;
            ColossusHere = true;
            Clear(Layout.BossDoor);
            Add(LostHallsLayout.Colossus, Layout.ColossusX + 0.5, Layout.ColossusY + 0.5);
            Log("the Marble Defender dies; the Colossus's door opens");
        }

        // ---- the seal ------------------------------------------------------------------------------

        private bool InBossRoom(Entity e) =>
            Math.Pow(e.X - Layout.ColossusX - 0.5, 2) + Math.Pow(e.Y - Layout.ColossusY - 0.5, 2) <= BossRoom * BossRoom;

        /// <summary>The waking Colossus walls up the way in, in three goes (1 to 3). Nobody is walled in: whoever stands where a
        /// wall comes is brought into the room.</summary>
        public void Seal(Entity colossus, int go)
        {
            if (Layout == null || !InBossRoom(colossus))
                return;
            var data = GameServer.Resources.GameData;
            var wall = data.IdToObjectType[Own(LostHallsLayout.MainWall)];
            var squares = Layout.BossSeal.Where(q => q.batch == go).ToList();
            // the last go leaves no open square outside the room: everyone there comes in
            var shut = new HashSet<(int, int)>((go == 3 ? Layout.BossSeal : squares).Select(q => (q.x, q.y)));
            var (dx, dy) = (Math.Sign(Layout.DefenderX - Layout.ColossusX), Math.Sign(Layout.DefenderY - Layout.ColossusY));
            if (Math.Abs(Layout.DefenderX - Layout.ColossusX) > Math.Abs(Layout.DefenderY - Layout.ColossusY))
                dy = 0;
            else
                dx = 0;
            var time = new TickTime();
            foreach (var p in Players.Values)
                if (shut.Contains(((int)p.X, (int)p.Y)))
                    p.TeleportPosition(time, Layout.ColossusX + 0.5f + 11 * dx, Layout.ColossusY + 0.5f + 11 * dy, true);
            foreach (var (x, y, _, _) in squares)
            {
                var t = Map[x, y];
                if (t.ObjType != 0)
                    continue;
                _sealed.Add((x, y, t.TileId));
                TombCourt.Court.Place(this, t, wall, null);
            }
            _emptyMs = 0;
            foreach (var p in Players.Values)
                p.UpdateTiles();
        }

        private void Unseal()
        {
            if (!Sealed)
                return;
            Clear(_sealed.Select(q => (q.x, q.y)));
            _sealed.Clear();
        }

        public void ColossusDied(Entity colossus)
        {
            if (Layout == null)
                return;
            Unseal();
            Log($"{colossus.ObjectDesc.IdName} dies");
        }

        // ---- the flames and the Titan --------------------------------------------------------------

        /// <summary>A flame pot broke: its flame stands where it was for three seconds, shrinking, and is gone to the Titan.</summary>
        public void FlameFreed(Entity pot)
        {
            if (Layout == null || Add(Loose, pot.X, pot.Y) is not { } flame)
                return;
            _flights[flame] = new Flight { Size = flame.Size };
            SeenEverywhere.Add(flame);
        }

        /// <summary>The circle round the Titan one of his flames flies.</summary>
        public double FlameOrbit(Entity flame) => _circling.TryGetValue(flame, out var r) ? r : FlameRadius[0];

        public (float X, float Y) TitanAt => (Layout.TitanX + 0.5f, Layout.TitanY + 0.5f);

        private Entity Titan() => Enemies.Values.FirstOrDefault(e => !FightShots.Gone(e) && Plain(e) == LostHallsLayout.Titan);

        // monsters stand still with nobody near them, so the flames' flight and the Titan's wait are the world's
        private void Fly(int ms)
        {
            foreach (var (flame, f) in _flights.ToList())
            {
                f.Ms += ms;
                if (f.Ms < FlameFlightMs)
                {
                    flame.Size = f.Ms <= ShrinkFromMs ? f.Size : Math.Max(0, f.Size - f.Size * ShrinkPerSecond * (f.Ms - ShrinkFromMs) / 100000);
                    continue;
                }
                _flights.Remove(flame);
                SeenEverywhere.Remove(flame);
                LeaveWorld(flame);
                FlameArrives();
            }
        }

        // the flames at the Titan are dots on everyone's map, which give his room away
        private void FlameArrives()
        {
            if (Flames >= FlamesNeeded)
                return;
            var (x, y) = TitanAt;
            if (Add(Circling, x, y) is { } flame)
            {
                _circling[flame] = FlameRadius[Flames];
                SeenEverywhere.Add(flame);
            }
            if (++Flames < FlamesNeeded)
                return;
            SinceThirdFlame = 0;
            if (Titan() is { } titan)
                FightShots.Say(titan, "I..");
            Log("the third flame wakes the Titan");
        }

        private void TitanClock(int ms)
        {
            SinceThirdFlame += ms;
            if (!_warned && SinceThirdFlame >= WarnMs)
            {
                _warned = true;
                if (Titan() is { } titan)
                    FightShots.Say(titan, "I will not allow you to bring this calamity onto the world!");
            }
            if (_taken || SinceThirdFlame < AbsorbMs)
                return;
            _taken = true;
            foreach (var flame in _circling.Keys)
            {
                SeenEverywhere.Remove(flame);
                if (!FightShots.Gone(flame))
                    LeaveWorld(flame);
            }
            _circling.Clear();
        }

        /// <summary>The Titan fell: the locked portal beside him gives way to the Cultist Hideout's.</summary>
        public void TitanDied(Entity titan)
        {
            if (CultOpen || Layout == null || titan.Spawned)
                return;
            CultOpen = true;
            foreach (var portal in Portals.Values.Where(p => Plain(p) == LostHallsLayout.CultLocked).ToList())
                LeaveWorld(portal);
            Add(LostHallsLayout.CultOpen, Layout.CultX + 0.5, Layout.CultY + 0.5);
            Log("the Titan dies; the Cultist Hideout opens");
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (Layout == null)
                return;
            var ms = time.ElapsedMsDelta;
            if (_flights.Count > 0)
                Fly(ms);
            if (SinceThirdFlame >= 0 && !_taken)
                TitanClock(ms);
            // nobody left in the sealed room: the way in opens again for who comes back
            if (!Sealed)
                return;
            _emptyMs = Players.Values.Any(InBossRoom) ? 0 : _emptyMs + ms;
            if (_emptyMs >= EmptyMs)
            {
                Unseal();
                Log("nobody is left with the Colossus; the seal goes");
            }
        }
    }
}
