using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.core.structures;
using WorldServer.core.terrain;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Machine: one round room adrift in falling code, Null in the middle and The Servers asleep round
    /// the edge (the map, the floor's changes and the fight are Exalted Sanctum's, AGPL-3.0, as this repository).
    /// The world keeps how far the fight has gone and works the floor: Exposed Code round the edge, quarters
    /// that flash and then aren't there (whoever stands on one is thrown clear, hurt), and the reboot's flashes.
    /// The fight is BehaviorDb.TheMachine.cs and MachineFights.cs.
    /// </summary>
    public sealed class MachineWorld : World
    {
        public const string Name = "The Machine", Boss = "Null";
        public const float CentreX = 32.5f, CentreY = 32.5f;

        /// <summary>What falling with a quarter costs, through armour.</summary>
        public const int DisconnectDamage = 150;

        public enum Stage { Waiting, Breach, Servers1, Firewalls, Servers2, Disconnect, Servers3, Crash, Servers4, Crashing, Reboot, Done }

        public MachineWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public Stage Fight { get; private set; }

        /// <summary>The servers called last ("" until this call's are awake), and the groups `/machine` forces, one a call.</summary>
        public string Group { get; set; } = "";
        public Queue<string> ForcedGroups { get; } = new Queue<string>();

        /// <summary>The quarter flashing or gone now ("" none), and one `/machine` forces.</summary>
        public string Quarter { get; private set; } = "";
        public string ForcedQuarter { get; set; }

        /// <summary>Where each server sleeps until Null calls it.</summary>
        internal static readonly Dictionary<string, Position> ServerSpots = new Dictionary<string, Position>
        {
            { "USWest3", P(18.5f, 21.5f) }, { "USNorthWest", P(21.5f, 18.5f) }, { "USMidWest2", P(26.5f, 16.5f) }, { "EUNorth2", P(30.5f, 15.5f) },
            { "EUNorth", P(34.5f, 15.5f) }, { "EUWest2", P(38.5f, 16.5f) }, { "AsiaSouthEast", P(43.5f, 18.5f) }, { "USEast3", P(46.5f, 21.5f) },
            { "AsiaEast", P(48.5f, 26.5f) }, { "USEast2", P(49.5f, 30.5f) }, { "EUEast", P(49.5f, 34.5f) }, { "USEast", P(48.5f, 38.5f) },
            { "EUSouth", P(46.5f, 43.5f) }, { "USSouth", P(43.5f, 46.5f) }, { "USSouth2", P(38.5f, 48.5f) }, { "Australia", P(32.5f, 49.5f) },
            { "USSouth3", P(26.5f, 48.5f) }, { "USSouthWest", P(21.5f, 46.5f) }, { "EUSouthWest", P(18.5f, 43.5f) }, { "USWest", P(16.5f, 38.5f) },
            { "USWest2", P(15.5f, 34.5f) }, { "EUWest", P(15.5f, 30.5f) }, { "USMidWest", P(16.5f, 26.5f) }
        };

        internal static readonly Position[] Rifts = { P(32.5f, 19.5f), P(19.5f, 32.5f), P(32.5f, 45.5f), P(45.5f, 32.5f) };

        private static Position P(float x, float y) => new Position(x, y);

        public override void Init()
        {
            base.Init();
            ReadFloor();
            CreateNewEntity(Boss, CentreX, CentreY);
            foreach (var (id, at) in ServerSpots)
                CreateNewEntity(id, at.X, at.Y);
            CreateNewEntity("Firewall North Spawner", 43.5f, 23.5f);
            CreateNewEntity("Firewall South Spawner", 21.5f, 41.5f);
            foreach (var r in Rifts)
                CreateNewEntity("Dimensional Rift", r.X, r.Y);
        }

        public void Reach(Stage stage)
        {
            if (Fight >= stage)
                return;
            Fight = stage;
            StaticLogger.Instance.Info($"[{IdName} {Id}] {stage}{(Group.Length > 0 ? " after " + Group : "")}");
        }

        // ---- the floor

        /// <summary>The floor's squares, and the inner rectangle that never turns to Exposed Code.</summary>
        internal const int Lo = 15, Hi = 49, InX0 = 21, InX1 = 43, InY0 = 23, InY1 = 41;
        private const ushort Gone = 0xff;

        // the plate each square flashes as: a to j Machine Surge Bright 1 to 10, k to t Mid, u to D Dim, S the
        // Surge Server Tile; "." its own number
        internal static readonly string[] Surge =
        {
            "...................................",
            "............AA........A............",
            ".......AAAAAwAAuzBADAwAAAAAA.......",
            ".....ASAAyACAyAADAABvBDABBAASA.....",
            "....AAAAzAABACwAAAAAACAuyxAAAAx....",
            "...zAAxAAAuAxAAAqloAAAAADADABAAB...",
            "...SAwDuzAvAAAqpmqpsqAAAABAwyDAS...",
            "..AAvAADCxAAsqqltqqmqtqAAxAvAAAAA..",
            "..AAyBwxAAwqtqqqltqrqslqAAACABCAA..",
            "..AAAzAAAAqqqtqkostqokqmqAAADAAxA..",
            ".AAAAxyAAsqpsqqnrpmqlnqoqqAABDyvAA.",
            ".SAzCAAAqqlnkmkqqeqkqptmptqAuzCAAS.",
            ".AwyAAAnqqqqkqpqgggqqqoqnkqqAuzDAA.",
            ".AAAABAqqproqqqgegdjrqkqtmqnAAABAA.",
            "AxuAAvqqqpnqqmghiagbgqqqqkqqqAxAxAA",
            "SwACAAqqqlmqqjfafcggggqqqqnqnAuCAAS",
            "zADAAnslqqkqgadacgacbdglqqtqqkBADBu",
            "AAvBAqpqnqngjhaggSchgjggsprnqqlAAwC",
            "......rqqtkqgfbdgcgejbgllrmqkmADCAA",
            "......qqlmsqqghfagefgjpqqqqkqAAAAAS",
            "......qqtqqpqlgehbgdiqqolsqqqAAAwvz",
            "......AqqsqqoqmgbabgqqqnrkqqAADBzy.",
            "......AqqnkrkqqqgegqqpmqqqnqAAAyAA.",
            "......AAqqqtqsnrqgqqrltkqqqAADAAuS.",
            "......xAAqqqklqqqpqonqpqsqAAAAwAAA.",
            "......AAzAqrloqqoqlsrkqoqAwvBAzyA..",
            "......wAAyAqqkqnmknpqqnqAAyzwAAxB..",
            ".........BAAqqqlktmqsqqAAAABCuAAA..",
            "..........AwAArosqlqqAADADAAAAAS...",
            "...........AADAAlqtAAzuAxAAvDAA....",
            ".............AxAAAAAAxBvACAxAA.....",
            "...............BADAAADwAAAABSA.....",
            ".................AADCAzAAAuA.......",
            ".................AAuAAASA..........",
            ".................SABA.............."
        };

        private const string SurgeLetters = "abcdefghijklmnopqrstuvwxyzABCD";

        private ushort[,] _floor, _surge;
        private ushort _exposed;
        private int _generation;
        private bool _changed;
        private readonly HashSet<(int X, int Y)> _gone = new HashSet<(int X, int Y)>();
        private readonly Dictionary<int, long> _fell = new Dictionary<int, long>();

        private void ReadFloor()
        {
            var tiles = GameServer.Resources.GameData.IdToTileType;
            _exposed = tiles["Exposed Code"];
            var server = tiles["Machine Surge Server Tile"];
            var shades = new[] { "Bright", "Mid", "Dim" };
            var by = new ushort[SurgeLetters.Length];
            var same = new Dictionary<ushort, ushort> { [tiles["Machine Server Tile"]] = server };
            for (var s = 0; s < 3; s++)
                for (var n = 1; n <= 10; n++)
                    same[tiles[$"Machine {shades[s]} {n}"]] = by[s * 10 + n - 1] = tiles[$"Machine Surge {shades[s]} {n}"];
            _floor = new ushort[Map.Width, Map.Height];
            _surge = new ushort[Map.Width, Map.Height];
            for (var x = Lo; x <= Hi; x++)
                for (var y = Lo; y <= Hi; y++)
                {
                    var t = Map[x, y];
                    if (t.ObjType != 0 || !same.TryGetValue(t.TileId, out var flash))
                        continue;
                    _floor[x, y] = t.TileId;
                    var c = Surge[y - Lo][x - Lo];
                    _surge[x, y] = c == 'S' ? server : c == '.' ? flash : by[SurgeLetters.IndexOf(c)];
                }
        }

        internal bool IsFloor(int x, int y) => x >= Lo && x <= Hi && y >= Lo && y <= Hi && _floor[x, y] != 0;

        private void SetGround(int x, int y, ushort ground)
        {
            var t = Map[x, y];
            if (t.TileId == ground)
                return;
            // a client may yet say it was hurt by the code it stood on a moment ago
            if (t.TileId == _exposed)
                GroundPaintedOver(x, y, t.TileId);
            TombCourt.Court.SetGround(this, t, ground);
            if (ground == Gone) _gone.Add((x, y));
            else _gone.Remove((x, y));
            _changed = true;
        }

        private List<IntPoint> Floor(Func<int, int, bool> where)
        {
            var list = new List<IntPoint>();
            for (var x = Lo; x <= Hi; x++)
                for (var y = Lo; y <= Hi; y++)
                    if (IsFloor(x, y) && where(x, y))
                        list.Add(new IntPoint(x, y));
            return list;
        }

        private static bool Inner(int x, int y) => x >= InX0 && x <= InX1 && y >= InY0 && y <= InY1;

        private void Paint(IEnumerable<IntPoint> tiles, ushort[,] with)
        {
            foreach (var t in tiles)
                SetGround(t.X, t.Y, with[t.X, t.Y]);
        }

        // later, unless the floor was put back meanwhile (FloorBack)
        private void Later(int ms, Action act)
        {
            var now = _generation;
            StartNewTimer(ms, (w, t) =>
            {
                if (now == _generation)
                    act();
            });
        }

        /// <summary>"Enable the firewalls!": everything outside the inner rectangle turns to Exposed Code.</summary>
        internal void Expose()
        {
            foreach (var t in Floor((x, y) => !Inner(x, y)))
                SetGround(t.X, t.Y, _exposed);
        }

        internal static readonly string[] Quarters = { "NE", "NW", "SE", "SW" };

        /// <summary>A quarter of the room (or of the inner rectangle) flashes twice, is gone from 2.4 s to 4 s, and comes back.</summary>
        internal void Disconnect(bool inner)
        {
            var q = ForcedQuarter ?? Quarters[Interregnum.Rand.Next(4)];
            bool north = q[0] == 'N', west = q[1] == 'W';
            var tiles = Floor((x, y) => (north ? y <= 32 : y >= 32) && (west ? x <= 32 : x >= 32) && (!inner || Inner(x, y)));
            Quarter = q;
            Paint(tiles, _surge);
            Later(600, () => Paint(tiles, _floor));
            Later(1200, () => Paint(tiles, _surge));
            Later(1800, () => Paint(tiles, _floor));
            Later(2400, () =>
            {
                foreach (var t in tiles)
                    SetGround(t.X, t.Y, Gone);
            });
            Later(4000, () =>
            {
                Paint(tiles, _floor);
                Quarter = "";
            });
        }

        /// <summary>A phase's end: the floor whole and still again.</summary>
        internal void FloorBack()
        {
            _generation++;
            Quarter = "";
            Paint(Floor((x, y) => true), _floor);
        }

        /// <summary>"REBOOT!": the whole floor flashes three times, the last for two seconds.</summary>
        internal void RebootFlash()
        {
            var tiles = Floor((x, y) => true);
            Paint(tiles, _surge);
            Later(200, () => Paint(tiles, _floor));
            Later(400, () => Paint(tiles, _surge));
            Later(600, () => Paint(tiles, _floor));
            Later(800, () => Paint(tiles, _surge));
            Later(2800, () => Paint(tiles, _floor));
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (_gone.Count > 0)
                foreach (var p in Players.Values.ToArray())
                    if (!p.Dead && _gone.Contains(((int)p.X, (int)p.Y)))
                        Fall(p, time);
            if (!_changed)
                return;
            _changed = false;
            foreach (var p in Players.Values)
                p.UpdateTiles();
        }

        // the floor went from under them: thrown to the nearest square still there, and hurt, once a quarter
        private void Fall(Player p, TickTime time)
        {
            var to = Floor((x, y) => !_gone.Contains((x, y)))
                .OrderBy(t => (t.X + 0.5f - p.X) * (t.X + 0.5f - p.X) + (t.Y + 0.5f - p.Y) * (t.Y + 0.5f - p.Y)).FirstOrDefault();
            p.TeleportPosition(time, to.X + 0.5f, to.Y + 0.5f, true);
            if (_fell.TryGetValue(p.Id, out var last) && time.TotalElapsedMs - last < 3000)
                return;
            _fell[p.Id] = time.TotalElapsedMs;
            Broadcast(new Notification { ObjectId = p.Id, PlayerId = p.Id, Message = "DISCONNECTED", Color = new ARGB(0xFFFF4040) });
            var boss = Enemies.Values.FirstOrDefault(e => !e.Dead && e.ObjectDesc.IdName == Boss);
            if (boss != null)
                p.Damage(DisconnectDamage, boss, true);
        }

        /// <summary>How the floor stands, for `/machine`.</summary>
        internal string FloorState()
        {
            var all = Floor((x, y) => true);
            return $"{all.Count(t => Map[t.X, t.Y].TileId == _exposed)} exposed, {_gone.Count} gone, "
                + $"{all.Count(t => Map[t.X, t.Y].TileId == _surge[t.X, t.Y])} flashing";
        }
    }
}
