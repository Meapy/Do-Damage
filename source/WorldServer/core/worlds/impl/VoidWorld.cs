using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using Shared.terrain.rooms;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Void and the Elder Void: a round platform in a sea of Pure Evil, its floor the Void Entity's to cut, drown and paint
    /// (from Exalted Sanctum's realm/worlds/TheVoid.cs, AGPL-3.0, as this repository). The Entity waits unseen on the north rim and
    /// comes with the world rather than with its map. Teleporting is allowed. The fight is in VoidFights.cs, its monsters in
    /// BehaviorDb.Void.cs, the floor's shapes in VoidLayout.cs and rooms/VoidFloors.cs.
    /// </summary>
    public sealed class VoidWorld : World
    {
        public const string Name = "The Void", ElderName = "The Elder Void";

        public bool Elder { get; }

        /// <summary>The platform's middle.</summary>
        public float MidX { get; private set; }
        public float MidY { get; private set; }
        private int _mx, _my;
        private double _rim;

        /// <summary>The ring the Entity and its copies travel: a tile outside the platform, a tile less for each ring gone.</summary>
        public double Orbit => _rim + 1 - Shrinks;
        public int Shrinks { get; private set; }
        /// <summary>The up-and-down river runs, and the level one.</summary>
        public bool Split { get; private set; }
        public bool SplitAgain { get; private set; }

        /// <summary>What the Entity and its four copies share.</summary>
        internal sealed class CopiesOrders
        {
            /// <summary>Copies brought to half their health.</summary>
            public int Down;
            public bool Still, Quiet, Sink;
        }

        internal CopiesOrders Copies { get; } = new CopiesOrders();

        // the platform's squares the rings have left, and the floor as the fight began
        private bool[,] _disc;
        private ushort[,] _before;
        private bool _wide;
        private readonly List<Entity> _laid = new List<Entity>();

        public VoidWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            Elder = resource.IdName == ElderName;
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Void {Id}] {text}");

        private string Own(string id) => Elder ? "Elder " + id : id;

        private ushort Ground(string id)
        {
            var tiles = GameServer.Resources.GameData.IdToTileType;
            return tiles.TryGetValue(Own(id), out var t) || tiles.TryGetValue(id, out t) ? t : (ushort)0xFF;
        }

        private bool IsPlatform(int x, int y) => Map.Contains(x, y) && Map[x, y].TileId == Ground(VoidLayout.Platform);

        public override void Init()
        {
            base.Init();
            Measure();
            CreateNewEntity(Own(VoidLayout.Boss), MidX, MidY - (float)Orbit);
        }

        private void Measure()
        {
            int x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;
            _disc = new bool[Map.Width, Map.Height];
            _before = new ushort[Map.Width, Map.Height];
            for (var y = 0; y < Map.Height; y++)
                for (var x = 0; x < Map.Width; x++)
                {
                    _before[x, y] = Map[x, y].TileId;
                    if (!(_disc[x, y] = IsPlatform(x, y)))
                        continue;
                    (x0, x1, y0, y1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(y0, y), Math.Max(y1, y));
                }
            (_mx, _my) = ((x0 + x1) / 2, (y0 + y1) / 2);
            (MidX, MidY) = (_mx + 0.5f, _my + 0.5f);
            _rim = (x1 - x0 + 1) / 2.0;
            _wide = _rim > 20;
        }

        /// <summary>The Entity is up: the platform as it lies now is what it fights over (an Empowered one's is wider, VoidArena).</summary>
        public void Begin()
        {
            Measure();
            Shrinks = 0;
            Split = SplitAgain = false;
            Copies.Down = 0;
            Copies.Still = Copies.Quiet = Copies.Sink = false;
        }

        /// <summary>The floor as it was before the last fight, for the Entity raised where it fell.</summary>
        public void Restore()
        {
            Unlay();
            if (_before != null)
                Change(Squares().Select(q => (q.x, q.y, _before[q.x, q.y])));
        }

        private IEnumerable<(int x, int y)> Squares()
        {
            for (var y = 0; y < Map.Height; y++)
                for (var x = 0; x < Map.Width; x++)
                    yield return (x, y);
        }

        private void Change(IEnumerable<(int x, int y, ushort ground)> squares)
        {
            var any = false;
            foreach (var (x, y, ground) in squares.ToList())
            {
                var t = Map[x, y];
                if (t.TileId == ground)
                    continue;
                t.TileId = ground;
                if (t.ObjId == 0)
                    t.ObjId = GetNextEntityId();
                t.UpdateCount++;
                any = true;
            }
            if (any)
                foreach (var p in Players.Values)
                    p.UpdateTiles();
        }

        // ---- the rivers ----------------------------------------------------------------------------

        private IEnumerable<(int x, int y, int d)> River(bool down, int beside)
        {
            for (var d = -(int)_rim; d <= (int)_rim; d++)
            {
                var (x, y) = down ? (_mx + beside, _my + d) : (_mx + d, _my + beside);
                if (IsPlatform(x, y))
                    yield return (x, y, d);
            }
        }

        /// <summary>A river's first sign, its middle line; the banks follow a second and a half later.</summary>
        public void Landmarks(bool down)
        {
            ushort before = Ground(VoidLayout.Ends[down ? 0 : 2]), after = Ground(VoidLayout.Ends[down ? 1 : 3]), middle = Ground(VoidLayout.Middle);
            Change(River(down, 0).Select(q => (q.x, q.y, Math.Abs(q.d) <= 2 ? middle : q.d < 0 ? before : after)));
        }

        /// <summary>The river's banks: three tiles wide in all.</summary>
        public void Banks(bool down)
        {
            var evil = Ground(VoidLayout.Evil);
            Change(River(down, -1).Concat(River(down, 1)).Select(q => (q.x, q.y, evil)));
            if (down)
                Split = true;
            else
                SplitAgain = true;
            Log($"the {(down ? "first" : "second")} river runs");
        }

        // ---- the rim going under -------------------------------------------------------------------

        public void Shrink()
        {
            var evil = Ground(VoidLayout.Evil);
            var rim = VoidLayout.Rim(_disc);
            foreach (var (x, y) in rim)
                _disc[x, y] = false;
            Change(rim.Where(q => IsPlatform(q.x, q.y)).Select(q => (q.x, q.y, evil)));
            Shrinks++;
            Log($"ring {Shrinks} goes under, {rim.Count} squares");
        }

        /// <summary>After the last ring, all that's left.</summary>
        public void Consume()
        {
            var evil = Ground(VoidLayout.Evil);
            Change(Squares().Where(q => _disc[q.x, q.y] && IsPlatform(q.x, q.y)).Select(q => (q.x, q.y, evil)));
            Shrinks++;
            Log("the whole platform goes under");
        }

        // ---- the floors it dies over ---------------------------------------------------------------

        /// <summary>One of its last forms' floors (VoidFloors.Steps), and after the last of them the platform whole again.</summary>
        public void Paint(int step)
        {
            if (step >= VoidFloors.Steps.Length)
            {
                Restore();
                return;
            }
            var ids = VoidFloors.Grounds.ToDictionary(g => g.Key, g => Ground(g.Value));
            var picture = VoidFloors.Steps[step];
            var squares = new List<(int x, int y, ushort ground)>();
            for (var dy = -VoidFloors.Half; dy <= VoidFloors.Half; dy++)
                for (var dx = -VoidFloors.Half; dx <= VoidFloors.Half; dx++)
                {
                    var (x, y) = (_mx + dx, _my + dy);
                    var c = picture[dy + VoidFloors.Half][dx + VoidFloors.Half];
                    if (c == '.' || !Map.Contains(x, y))
                        continue;
                    // (the pictures' sea would drown an Empowered one's wider platform: it stays round them)
                    var sea = VoidFloors.Grounds[c] == VoidLayout.Evil || VoidFloors.Grounds[c].StartsWith("LH Void");
                    squares.Add((x, y, _wide && sea ? _before[x, y] : ids[c]));
                }
            // the pentagram goes with the next floor; the crown, set just before its own, with the one after
            Unlay(step == 4 ? Crown : null);
            Change(squares);
            if (step == 2)
                foreach (var (n, x, y) in VoidLayout.Pentagram())
                    Lay("LH Pent " + n, x, y);
        }

        private const string Crown = "shtrs The Cursed Crown";

        /// <summary>The Forgotten King's crown, only a picture here (in the Shatters it turns into him).</summary>
        public void SetCrown()
        {
            if (Lay(Crown, 0, -2) is { } crown)
                Interregnum.Switch(crown, "Shown");
        }

        private Entity Lay(string id, int x, int y)
        {
            var e = CreateNewEntity(Own(id), MidX + x, MidY + y) ?? CreateNewEntity(id, MidX + x, MidY + y);
            if (e != null)
                _laid.Add(e);
            return e;
        }

        private void Unlay(string but = null)
        {
            foreach (var e in _laid.ToList())
            {
                if (but != null && e.ObjectDesc.IdName.EndsWith(but))
                    continue;
                _laid.Remove(e);
                if (!FightShots.Gone(e))
                    LeaveWorld(e);
            }
        }
    }
}
