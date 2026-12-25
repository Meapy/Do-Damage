using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Secluded Thicket, as Exalted Sanctum runs it (its realm/worlds/SecludedThicket.cs,
    /// AGPL-3.0, as this repository): three bosses one after another, south to north, on the one map
    /// there is of it (Dungeons/Secluded Thicket.jm, which places them). The fights themselves are
    /// BehaviorDb.SecludedThicket.cs and logic/behaviors/ThicketFights.cs; this keeps the doors, the
    /// masks round El Dorado's temple, his floor and the water round Xolotl.
    /// - Tezcacoatl's death opens the temple's south door.
    /// - The south door shuts behind you 12 s after El Dorado wakes; his death opens both doors and
    ///   brings the four Lightning Totems round Xolotl.
    /// - Xolotl's chant shuts the corridor to him.
    /// - A door shut on a fight opens again while nobody is inside with the boss, so those who come
    ///   back (or a group whose others fell) can go on, and shuts again once someone has been in there
    ///   12 s. Nobody is walled in: a player in the doorway is put inside.
    /// </summary>
    public sealed class SecludedThicketWorld : World
    {
        public const string Name = "Secluded Thicket";
        public const string Tezcacoatl = "Tezcacoatl the Great Basilisk", Dorado = "El Dorado", Xolotl = "Xolotl the Lightning God";
        public const float XolotlX = 64.5f, XolotlY = 36.5f;
        public const int DoorLeft = 62, DoorRight = 66, TezDoorRow = 86, SouthDoorRow = 79, NorthDoorRow = 59, CorridorTop = 52;
        // the temple's floor, and the middle square El Dorado stands on
        public const int FloorLeft = 50, FloorRight = 78, FloorTop = 60, FloorBottom = 78, MiddleX = 64, MiddleY = 69;
        public const int ShutAfterMs = 12250;

        private const string TempleBricks = "El Dorado Temple Bricks", JungleBricks = "Jungle Temple Bricks";

        // the masks in the temple's walls, unseen until a tribesman's death wakes his (BehaviorDb)
        public static readonly (string Name, float X, float Y)[] Masks =
        {
            ("ST D1", 54.5f, 60.5f), ("ST D2", 59.5f, 60.5f), ("ST D3", 69.5f, 60.5f), ("ST D4", 74.5f, 60.5f),
            ("ST D5", 78.5f, 64.5f), ("ST D6", 78.5f, 74.5f), ("ST D7", 50.5f, 64.5f), ("ST D8", 50.5f, 74.5f),
            ("ST D9", 54.5f, 78.5f), ("ST D10", 59.5f, 78.5f), ("ST D11", 69.5f, 78.5f), ("ST D12", 74.5f, 78.5f),
            ("ST I1", 64.5f, 60.5f), ("ST I2", 50.5f, 69.5f), ("ST I3", 78.5f, 69.5f), ("ST I4", 64.5f, 78.5f),
            ("ST B1", 50.5f, 60.5f), ("ST B2", 78.5f, 60.5f), ("ST B3", 50.5f, 78.5f), ("ST B4", 78.5f, 78.5f)
        };

        private static readonly HashSet<string> DoradoHelpers = new HashSet<string>(Masks.Select(m => m.Name))
        {
            "Bird Tribesman", "Insect Tribesman", "Demon Tribesman", "El Dorado Spirit", "Jungle Flame", "Bird Mask", "Insect Mask", "Demon Mask"
        };

        private static readonly Dictionary<string, string> RedOf = new Dictionary<string, string>
        {
            { "Jungle Temple Floor Gold 1", "Jungle Temple Floor Red 1" }, { "Jungle Temple Floor Gold 2", "Jungle Temple Floor Red 2" },
            { "Jungle Temple Floor Gold 3", "Jungle Temple Floor Red 3" }, { "Jungle Temple Floor Gold Blue", "Jungle Temple Floor Red Blue" },
            { "Jungle Temple Floor Gold Green", "Jungle Temple Floor Red Green" }, { "Jungle Temple Floor BL", "Jungle Temple Floor Red Red" },
            { "Jungle Temple Floor TL", "Jungle Temple Floor Red Red" }
        };

        // the two rings of Xolotl's clearing the storm floods, the outer first: rows up and down from
        // the middle, each a span of x to either side
        private static readonly (int Row, int From, int To)[][] RingRows =
        {
            new[] { (15, 0, 6), (14, 0, 10), (13, 6, 12), (12, 10, 13), (11, 12, 13), (10, 12, 14), (9, 13, 14), (8, 13, 14), (7, 13, 14),
                (6, 13, 15), (5, 14, 15), (4, 14, 15), (3, 14, 15), (2, 14, 15), (1, 14, 15), (0, 14, 15) },
            new[] { (13, 0, 5), (12, 5, 9), (11, 9, 11), (10, 11, 11), (9, 11, 12), (8, 12, 12), (7, 12, 12), (6, 12, 12),
                (5, 12, 13), (4, 13, 13), (3, 13, 13), (2, 13, 13), (1, 13, 13), (0, 13, 13) }
        };

        private static readonly (int X, int Y)[][] FloodRings = RingRows.Select(ring => ring
            .SelectMany(r => Enumerable.Range(r.From, r.To - r.From + 1).SelectMany(x => new[] { (x, r.Row), (-x, r.Row), (x, -r.Row), (-x, -r.Row) }))
            .Distinct().ToArray()).ToArray();

        // a door behind the players: its bricks, the room it shuts them in and where a player in the
        // doorway is put
        private sealed class Door
        {
            public string Label;
            public int Top, Bottom;
            public Func<int, string> Bricks;
            public Func<Player, bool> Inside;
            public float InX, InY;
            public bool Armed, Shut;
            public int WaitMs = -1;
        }

        private readonly Random _random = new Random();
        private readonly List<string> _tribes = new List<string> { "Bird", "Insect", "Demon" };
        private readonly Dictionary<(int, int), ushort> _gold = new Dictionary<(int, int), ushort>();
        private readonly Door _south, _corridor;
        private bool _tezDead, _doradoDead, _xolotlDead;
        private string _activeMasks;

        public SecludedThicketWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            _south = new Door
            {
                Label = "the south door", Top = SouthDoorRow, Bottom = TezDoorRow, InX = 64.5f, InY = 77.5f,
                Bricks = y => y == SouthDoorRow ? TempleBricks : JungleBricks,
                Inside = p => p.Y >= NorthDoorRow && p.Y < SouthDoorRow
            };
            _corridor = new Door
            {
                Label = "the corridor", Top = CorridorTop, Bottom = NorthDoorRow, InX = 64.5f, InY = 50.5f,
                Bricks = _ => JungleBricks,
                Inside = p => p.Y < CorridorTop
            };
        }

        public bool DoradoDead => _doradoDead;

        public override void Init()
        {
            base.Init();
            CreateNewEntity("Storm Generator", XolotlX, XolotlY);
            foreach (var (name, x, y) in Masks)
                CreateNewEntity(name, x, y);
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            StepDoor(_south, time, _doradoDead);
            StepDoor(_corridor, time, _xolotlDead);
        }

        // ---- the doors -----------------------------------------------------------------------------

        private void StepDoor(Door door, TickTime time, bool over)
        {
            if (!door.Armed)
                return;
            if (over || !Players.Values.Any(p => !p.Dead && door.Inside(p)))
            {
                door.WaitMs = -1;
                door.Armed = !over;
                if (door.Shut)
                {
                    door.Shut = false;
                    Open(door.Top, door.Bottom);
                    Log($"{door.Label} opens");
                }
                return;
            }
            if (door.Shut)
                return;
            if (door.WaitMs < 0)
                door.WaitMs = ShutAfterMs;
            if ((door.WaitMs -= time.ElapsedMsDelta) <= 0)
                Shut(door, time);
        }

        private void Shut(Door door, TickTime time)
        {
            door.Shut = true;
            foreach (var p in Players.Values)
                if ((int)p.X >= DoorLeft && (int)p.X <= DoorRight && (int)p.Y >= door.Top && (int)p.Y <= door.Bottom)
                    p.TeleportPosition(time, door.InX, door.InY, true);
            var data = GameServer.Resources.GameData;
            for (var x = DoorLeft; x <= DoorRight; x++)
                for (var y = door.Top; y <= door.Bottom; y++)
                {
                    var tile = Map[x, y];
                    if (tile.ObjType != 0)
                        continue;
                    tile.ObjType = data.IdToObjectType[door.Bricks(y)];
                    tile.ObjDesc = data.ObjectDescs[tile.ObjType];
                    // an id of its own, or clients are never sent it (PlaceObject)
                    tile.ObjId = GetNextEntityId();
                    tile.UpdateCount++;
                }
            TellTiles();
            Log($"{door.Label} shuts");
        }

        private void Open(int top, int bottom)
        {
            var data = GameServer.Resources.GameData;
            ushort temple = data.IdToObjectType[TempleBricks], jungle = data.IdToObjectType[JungleBricks];
            for (var x = DoorLeft; x <= DoorRight; x++)
                for (var y = top; y <= bottom; y++)
                    if (Map[x, y].ObjType == temple || Map[x, y].ObjType == jungle)
                        Map.ClearObject(x, y);
            TellTiles();
        }

        // players work out their squares again only when they step onto another one
        private void TellTiles()
        {
            foreach (var p in Players.Values)
                p.UpdateTiles();
        }

        // ---- the fights' moments (ThicketFights.cs) ------------------------------------------------

        public void DoradoWoke() => _south.Armed = true;

        // the corridor shuts at the chant, not 12 s later
        public void XolotlChant()
        {
            _corridor.Armed = true;
            _corridor.WaitMs = 1;
        }

        public void Died(Entity host)
        {
            switch (host.ObjectDesc.IdName)
            {
                case Tezcacoatl:
                    if (_tezDead)
                        return;
                    _tezDead = true;
                    StartNewTimer(200, (w, t) => Open(TezDoorRow, TezDoorRow));
                    break;
                case "Bird Tribesman":
                case "Insect Tribesman":
                case "Demon Tribesman":
                    TribesmanDied(host.ObjectDesc.IdName.Split(' ')[0]);
                    break;
                case Dorado:
                    if (_doradoDead)
                        return;
                    _doradoDead = true;
                    Clear(e => DoradoHelpers.Contains(e.ObjectDesc.IdName));
                    foreach (var dy in new[] { -7, 7 })
                        foreach (var dx in new[] { -7, 7 })
                            CreateNewEntity("Lightning Totem", XolotlX + dx, XolotlY + dy);
                    StartNewTimer(200, (w, t) =>
                    {
                        Open(NorthDoorRow, NorthDoorRow);
                        Open(SouthDoorRow, TezDoorRow);
                    });
                    break;
                case Xolotl:
                    _xolotlDead = true;
                    Clear(e => e.ObjectDesc.IdName == "Storm Generator" || e.ObjectDesc.IdName.StartsWith("Lightning T"));
                    break;
            }
        }

        private void Clear(Func<Enemy, bool> which)
        {
            foreach (var e in Enemies.Values.Where(which).ToList())
                LeaveWorld(e);
        }

        // ---- El Dorado's tribesmen and their masks ---------------------------------------------------

        public string NextTribe()
        {
            if (_tribes.Count == 0)
                return null;
            var tribe = _tribes[_random.Next(_tribes.Count)];
            _tribes.Remove(tribe);
            return tribe;
        }

        // "ST B1" and so on: the tribe's masks in the walls
        private static bool ShootsFor(Entity e, string tribe) =>
            e.ObjectDesc.IdName.StartsWith("ST " + tribe[0]) && Masks.Any(m => m.Name == e.ObjectDesc.IdName);

        private List<Enemy> Shooters(string tribe) =>
            Enemies.Values.Where(e => !FightShots.Gone(e) && ShootsFor(e, tribe)).ToList();

        // the next one comes: the last one's masks fall quiet (the demon's stay to the end)
        public void TribesmanCame()
        {
            if (_activeMasks is null or "Demon")
                return;
            var last = _activeMasks;
            _activeMasks = null;
            Clear(e => ShootsFor(e, last) || e.ObjectDesc.IdName == last + " Mask");
        }

        private void TribesmanDied(string tribe)
        {
            if (_doradoDead)
                return;
            _activeMasks = tribe;
            foreach (var s in Shooters(tribe))
                CreateNewEntity(tribe + " Mask", s.X, s.Y);
            // the demon's fire only with the floor (DemonMasks)
            if (tribe != "Demon")
                StartNewTimer(800, (w, t) =>
                {
                    if (_activeMasks == tribe)
                        foreach (var s in Shooters(tribe))
                            ThicketFights.Force(s, "fire");
                });
        }

        // the demon's masks round the part of the floor that's left safe fire across it; null: none do
        public void DemonMasks((int X0, int Y0, int X1, int Y1)? safe)
        {
            if (_activeMasks != "Demon")
                return;
            foreach (var s in Shooters("Demon"))
                ThicketFights.Force(s, safe is var (x0, y0, x1, y1) && s.X >= x0 && s.X <= x1 + 1 && s.Y >= y0 && s.Y <= y1 + 1 ? "fire" : "idle");
        }

        // ---- the floors ------------------------------------------------------------------------------

        // a part of the temple's gold floor to red, or back
        public void MarkFloor(int x0, int y0, int x1, int y1, bool red)
        {
            var data = GameServer.Resources.GameData;
            var changed = false;
            for (var x = x0; x <= x1; x++)
                for (var y = y0; y <= y1; y++)
                {
                    if (!Map.Contains(x, y))
                        continue;
                    var was = Map[x, y].TileId;
                    ushort to;
                    if (red)
                    {
                        if (_gold.ContainsKey((x, y)) || !data.TileTypeToId.TryGetValue(was, out var from)
                            || !RedOf.TryGetValue(from, out var name) || !data.IdToTileType.TryGetValue(name, out to))
                            continue;
                        _gold[(x, y)] = was;
                    }
                    else if (!_gold.Remove((x, y), out to))
                        continue;
                    SetGround(x, y, to);
                    changed = true;
                }
            if (changed)
                TellTiles();
        }

        // a ring of Xolotl's clearing (1 the outer, 2 the one inside it) to evil water
        public void Flood(int ring, double fromRadius = 0)
        {
            var water = GameServer.Resources.GameData.IdToTileType["ST Evil Water"];
            foreach (var (dx, dy) in FloodRings[ring - 1])
                if (dx * dx + dy * dy >= fromRadius * fromRadius)
                    SetGround((int)XolotlX + dx, (int)XolotlY + dy, water);
            TellTiles();
        }

        private void SetGround(int x, int y, ushort to)
        {
            if (!Map.Contains(x, y))
                return;
            var tile = Map[x, y];
            if (tile.TileId == to)
                return;
            tile.TileId = to;
            tile.TileDesc = GameServer.Resources.GameData.Tiles[to];
            tile.UpdateCount++;
        }

        private void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Secluded Thicket {Id}] {text}");
    }
}
