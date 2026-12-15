using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Nest, laid out anew each visit as Exalted Sanctum lays it out (Shared.terrain.NestLayout;
    /// its realm/worlds/TheNest.cs, AGPL-3.0, as this repository).
    /// - The two halls out of the spawn are sealed by breakable walls; as each falls its square
    ///   becomes hall floor, and once a row is down the walls at its ends go too.
    /// - The Beekeeper's laboratory opens when a player comes up to its mouth, and he comes out.
    /// - The Killer Bee Queen floods her room when she first drops to 90%: anyone outside it is
    ///   brought in, the way in hardens into venom column by column, and the ring of floor round
    ///   her pool closes into venom. Her death drains it.
    /// - With the Beekeeper dead, his computer asks for a password ("drterrible").
    /// Their fights are in BehaviorDb.Nest.cs and NestFights.cs.
    /// </summary>
    public sealed class NestWorld : World
    {
        public const string Name = "The Nest";
        public const string Venom = "EH Venom", HardVenom = "EH Unwalkable Venom", RingVenom = "EH UnderPartialFloor Venom";
        public const string Closing = "EH Closing Fake Partial Floor", Appearing = "EH Appearing Fake Partial Floor";
        public const string ComputerId = "EH Computer", Password = "drterrible";
        public const double LabReach = 2.2;
        public const int HardenStepMs = 200;
        public const int RingClosesMs = 4600;
        public const int RingClosedMs = 4400;
        public const int OpenStepMs = 500;
        public const int RingOpensMs = 400;
        public const int RingAppearMs = 3400;

        internal NestLayout.Summary Layout { get; private set; }
        public bool LabOpen { get; private set; }
        public bool Flooded { get; private set; }

        private int _checkMs;
        private readonly HashSet<int> _openedRows = new HashSet<int>();
        private List<(int x, int y)> _sealsLeft;
        private List<(int x, int y)> _ring;
        private readonly List<Entity> _closing = new List<Entity>();
        private bool _listening;
        private int _wrong;

        public NestWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Nest {Id}] {text}");

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = NestLayout.Generate(seed, out var summary);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                Layout = summary;
                Log($"seed {seed}, attempt {summary.Attempt}, {summary.Rooms} rooms ({summary.Ways} on the way out {summary.WayOut}), " +
                    $"branches {string.Join("/", summary.BranchDepths)}, {summary.Enemies} monsters, the Queen at {summary.BossX},{summary.BossY}, " +
                    $"the laboratory at {summary.KeeperX},{summary.KeeperY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Nest layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (Layout == null)
                return;
            _checkMs -= time.ElapsedMsDelta;
            if (_checkMs > 0)
                return;
            _checkMs = 200;
            if (!LabOpen)
                WatchLab();
            WatchSeals();
        }

        // ---- the laboratory ------------------------------------------------------------------------

        private void WatchLab()
        {
            foreach (var p in Players.Values)
                foreach (var (mx, my) in Layout.LabMouth)
                {
                    double dx = p.X - (mx + 0.5), dy = p.Y - (my + 0.5);
                    if (dx * dx + dy * dy <= LabReach * LabReach)
                    {
                        OpenLab();
                        return;
                    }
                }
        }

        public bool AnyoneInLab() => Players.Values.Any(InLab);

        private bool InLab(Player p)
        {
            var box = Layout?.LabBox;
            return box != null && box[2] >= 0 && p.X >= box[0] && p.X < box[2] + 1 && p.Y >= box[1] && p.Y < box[3] + 1;
        }

        public void OpenLab()
        {
            if (LabOpen || Layout == null || Layout.KeeperX < 0)
                return;
            LabOpen = true;
            foreach (var (x, y) in Layout.LabMouth)
                RemoveAt(x, y, NestLayout.SealEnd);
            CreateNewEntity(NestLayout.Keeper, Layout.KeeperX + 0.5f, Layout.KeeperY + 0.5f);
            Log($"the laboratory opens; the Beekeeper at {Layout.KeeperX},{Layout.KeeperY}");
        }

        // ---- the seals out of the spawn --------------------------------------------------------------

        private bool SealStands((int x, int y) t) => Has(t.x, t.y, NestLayout.Seal);

        private void WatchSeals()
        {
            _sealsLeft ??= new List<(int, int)>(Layout.SpawnSeals);
            for (var i = _sealsLeft.Count - 1; i >= 0; i--)
                if (!SealStands(_sealsLeft[i]))
                {
                    SetGround(_sealsLeft[i].x, _sealsLeft[i].y, NestLayout.HallFloor);
                    _sealsLeft.RemoveAt(i);
                }
            for (var row = 0; row < Layout.SealRows.Count; row++)
            {
                if (_openedRows.Contains(row) || Layout.SealRows[row].Any(SealStands))
                    continue;
                _openedRows.Add(row);
                foreach (var (x, y) in Layout.SealEnds[row])
                    RemoveAt(x, y, NestLayout.SealEnd);
                Log($"a seal out of the spawn is broken ({_openedRows.Count} of {Layout.SealRows.Count})");
            }
        }

        // the seals broken at once (`/nest seals`); WatchSeals opens their rows
        public void BreakSeals()
        {
            if (Layout == null)
                return;
            foreach (var (x, y) in Layout.SpawnSeals)
            {
                if (ObjectAt(x, y, NestLayout.Seal) is StaticObject wall)
                {
                    wall.Health = 0;
                    wall.CheckHP();
                }
                else if (TileHas(x, y, NestLayout.Seal))
                    TombCourt.Court.Unplace(Map[x, y]);
            }
        }

        // ---- squares --------------------------------------------------------------------------------

        private ushort ObjectType(string name) => GameServer.Resources.GameData.IdToObjectType.TryGetValue(name, out var t) ? t : (ushort)0;

        private bool TileHas(int x, int y, string name)
        {
            var type = ObjectType(name);
            return type != 0 && Map.Contains(x, y) && Map[x, y].ObjType == type;
        }

        private Entity ObjectAt(int x, int y, string name)
        {
            foreach (var e in StaticObjects.Values)
                if ((int)e.X == x && (int)e.Y == y && !FightShots.Gone(e) && e.ObjectDesc.IdName == name)
                    return e;
            foreach (var e in Enemies.Values)
                if ((int)e.X == x && (int)e.Y == y && !FightShots.Gone(e) && e.ObjectDesc.IdName == name)
                    return e;
            return null;
        }

        private bool Has(int x, int y, string name) => TileHas(x, y, name) || ObjectAt(x, y, name) != null;

        private void RemoveAt(int x, int y, string name)
        {
            if (TileHas(x, y, name))
            {
                TombCourt.Court.Unplace(Map[x, y]);
                return;
            }
            var e = ObjectAt(x, y, name);
            if (e != null)
                LeaveWorld(e);
        }

        private void PlaceTile(int x, int y, string name)
        {
            var type = ObjectType(name);
            if (type != 0 && Map.Contains(x, y))
                TombCourt.Court.Place(this, Map[x, y], type, null);
        }

        private void SetGround(int x, int y, string ground)
        {
            if (GameServer.Resources.GameData.IdToTileType.TryGetValue(ground, out var type))
                Docks.SetGround(this, x, y, type);
        }

        // ---- the Queen's flood ----------------------------------------------------------------------

        public void Flood(Entity boss, TickTime time)
        {
            if (Flooded || Layout?.BossBox == null)
                return;
            Flooded = true;
            var box = Layout.BossBox;
            foreach (var p in Players.Values.ToList())
                if (p.X < box[0] || p.X > box[2] + 1 || p.Y < box[1] || p.Y > box[3] + 1)
                    p.TeleportPosition(time, Layout.BossX + 0.5f, Layout.BossY + 7.5f, true);
            var columns = Columns(Layout.Bridge);
            Log($"the Queen floods her room: {columns.Count} columns of the way in, lane {Layout.BridgeLane}, {RingTiles().Count} ring squares");
            for (var i = 0; i < columns.Count && i < NestLayout.HardColumns; i++)
            {
                var column = columns[i];
                StartNewTimer(i * HardenStepMs, (w, t) =>
                {
                    foreach (var (x, y) in column)
                        SetGround(x, y, HardVenom);
                });
            }
            StartNewTimer(RingClosesMs, (w, t) => CloseRing());
        }

        private void CloseRing()
        {
            foreach (var (x, y) in RingTiles())
            {
                RemoveAt(x, y, NestLayout.RingFloor);
                var e = CreateNewEntity(Closing, x + 0.5f, y + 0.5f);
                if (e != null)
                    _closing.Add(e);
            }
            StartNewTimer(RingClosedMs, (w, t) =>
            {
                foreach (var e in _closing)
                    if (!FightShots.Gone(e))
                        LeaveWorld(e);
                _closing.Clear();
                foreach (var (x, y) in RingTiles())
                    SetGround(x, y, Venom);
            });
        }

        // the Queen dead: the ring comes back and the way out opens, column by column
        public void Drain()
        {
            if (!Flooded)
                return;
            Log("the Queen's room drains");
            StartNewTimer(RingOpensMs, (w, t) =>
            {
                var appearing = new List<Entity>();
                foreach (var (x, y) in RingTiles())
                {
                    SetGround(x, y, RingVenom);
                    var e = CreateNewEntity(Appearing, x + 0.5f, y + 0.5f);
                    if (e != null)
                        appearing.Add(e);
                }
                StartNewTimer(RingAppearMs, (w2, t2) =>
                {
                    foreach (var e in appearing)
                    {
                        if (FightShots.Gone(e))
                            continue;
                        int x = (int)e.X, y = (int)e.Y;
                        LeaveWorld(e);
                        PlaceTile(x, y, NestLayout.RingFloor);
                    }
                });
            });
            var columns = Columns(Layout.Bridge);
            for (var i = 0; i < columns.Count; i++)
            {
                var column = columns[i];
                StartNewTimer(i * OpenStepMs, (w, t) =>
                {
                    foreach (var (x, y) in column)
                        SetGround(x, y, NestLayout.Floor);
                });
            }
        }

        // the ring's squares: those of its floor with honey under them
        private List<(int x, int y)> RingTiles()
        {
            if (_ring != null)
                return _ring;
            _ring = new List<(int, int)>();
            var tiles = GameServer.Resources.GameData.IdToTileType;
            var honey = tiles.TryGetValue(RingVenom, out var h) ? h : (ushort)0;
            var venom = tiles.TryGetValue(Venom, out var v) ? v : (ushort)0;
            foreach (var (x, y) in Layout.BossRing)
                if (Map.Contains(x, y) && (Map[x, y].TileId == honey || Map[x, y].TileId == venom))
                    _ring.Add((x, y));
            return _ring;
        }

        private static List<List<(int x, int y)>> Columns(List<(int x, int y)> tiles)
        {
            var columns = new List<List<(int, int)>>();
            var last = int.MinValue;
            foreach (var t in tiles)
            {
                if (t.x != last)
                {
                    columns.Add(new List<(int, int)>());
                    last = t.x;
                }
                columns[^1].Add(t);
            }
            return columns;
        }

        // ---- the Beekeeper's computer ---------------------------------------------------------------

        public void Computer()
        {
            if (Layout?.LabBox == null)
                return;
            SayComputer("Error! Signal to 'The Beekeeper' lost!");
            StartNewTimer(2000, (w, t) => SayComputer("Log in to 'The Beekeeper'?"));
            StartNewTimer(3600, (w, t) =>
            {
                SayComputer("Password:");
                _listening = true;
            });
        }

        public override void ChatReceived(Player player, string text)
        {
            base.ChatReceived(player, text);
            Hear(player, text);
        }

        private void Hear(Player player, string text)
        {
            if (!_listening || text == null || !InLab(player))
                return;
            var b = new StringBuilder();
            foreach (var c in text.ToLowerInvariant())
                if (char.IsLetter(c))
                    b.Append(c);
            if (b.ToString() == Password)
            {
                _listening = false;
                SayComputer("Password Correct... loading Research Logs...");
                StartNewTimer(1000, (w, t) => SayComputer(
                    "Research log 9: 5/3/2017 -- It seems that the segregation between types is determined from birth. Today, I nearly hurt myself from being too close by an egg. Even the larvae are extremely aggressive!"));
                return;
            }
            if (++_wrong == 1)
                SayComputer("Incorrect... Reminder hint: It's me.");
            else
            {
                _listening = false;
                SayComputer("Error ! Intruders detected. Shutting down...");
            }
        }

        private void SayComputer(string text)
        {
            var screen = StaticObjects.Values.FirstOrDefault(e => !FightShots.Gone(e) && e.ObjectDesc.IdName == ComputerId);
            Broadcast(new Text
            {
                Name = "#Computer",
                ObjectId = screen?.Id ?? -1,
                NumStars = -1,
                BubbleTime = 10,
                Recipient = "",
                Txt = text,
            });
        }
    }
}
