using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.logic.behaviors
{
    // The Duat's map, built as the run gets there. The maps hold the whole web, but as the Duat
    // opens, everything but the Antechamber is taken away (Hide) and comes back piece by piece
    // (World.SetFloorTiles; the Rust client raises it out of the sky, particles.rs duat_ground):
    // a way builds itself ahead of whoever is furthest along it, and the platform it leads to
    // comes together outward from where it meets it (Lead). The way in (from the Antechamber to
    // the Threshold, and on from there) ends at the dais; each
    // keeper's way and arena come when Kheperu calls the keeper, the arena inlaid with its trial's
    // shape (Motif), and once the trial is over the arena goes grey, passed, or red, failed
    // (Settle). While he shows his force, the dais's slabs turn through his dark tones (Swirl).
    internal class DuatMap
    {
        public const string Antechamber = "Antechamber";
        public const string Threshold = "The Threshold";
        public const string WayIn = "Way " + Antechamber + "|" + Threshold;
        public const string WayOn = "Way " + Threshold + "|" + DuatLayout.Dais;
        public static readonly string[] PathIn = { WayIn, Threshold, WayOn, DuatLayout.Dais };

        private const int Ahead = 5;            // a way builds this many squares ahead of the furthest along it
        private const int FirstSteps = 3;       // and shows this many as it starts
        private const float Band = 8;           // how far beside a way someone counts as walking it
        private const float BloomPerSecond = 16; // how fast a platform comes together, squares out
        private const float SettlePerSecond = 10;
        private const int SwirlMs = 300;

        private readonly World _world;
        private readonly Entity _host;          // the Duat Heart: what its effects come from
        private readonly Func<string, ushort> _tile;
        private readonly ushort _rim;
        // each piece's squares (floor, x, y) and the ground they come back with: the map's, or for
        // a keeper's arena its trial's shape inlaid (Motif)
        private readonly Dictionary<string, List<(int L, int X, int Y, ushort G)>> _pieces = new();
        private readonly Dictionary<string, HashSet<(int X, int Y)>> _inlay = new();
        private readonly HashSet<string> _shown = new();
        private readonly List<Leg> _path = new();
        private readonly List<Leg> _paints = new();
        private int _swirled, _swirlCool, _swirlBlast;
        private readonly Random _rnd = new();

        private class Leg
        {
            public string Piece, From, After;   // a way: the platform it's walked from; a platform: the way that leads to it
            public bool Way;
            public List<(int L, int X, int Y, ushort G, float At)> Order;
            public int Next;
            public float Reach;
            public float OX, OY;            // a platform: where it grows from
        }

        public DuatMap(World world, Entity host)
        {
            _world = world;
            _host = host;
            var tiles = world.GameServer.Resources.GameData.IdToTileType;
            _tile = name => tiles.TryGetValue(name, out var t) ? t : (ushort)0xFF;
            _rim = _tile("Duat Rim");
        }

        public bool Shown(string piece) => _shown.Contains(piece) || !_pieces.ContainsKey(piece);
        public bool Building => _path.Count > 0;
        public IEnumerable<string> ShownPieces => _shown;

        // ---- taking it away ----

        // which piece a square of floor `l` belongs to: its way, else the platform round it
        private static string PieceAt(int l, int x, int y)
        {
            var route = DuatLayout.RouteAt(x, y, l);
            if (route != null)
                return route;
            foreach (var p in DuatLayout.Platforms)
            {
                if (p.Floor != l)
                    continue;
                var (dx, dy) = (x + 0.5f - p.X, y + 0.5f - p.Y);
                if (dx * dx + dy * dy <= (p.R + 2) * (p.R + 2))
                    return p.Name;
            }
            return null;
        }

        /// <summary>Everything but the Antechamber taken away, as the Duat opens.</summary>
        public void Hide()
        {
            if (_pieces.Count > 0 || _world.Levels == null)
                return;
            var gone = new List<(int, int, int, ushort)>();
            for (var l = 0; l < _world.Levels.Count; l++)
            {
                var map = _world.Levels[l];
                for (var y = 0; y < map.Height; y++)
                    for (var x = 0; x < map.Width; x++)
                    {
                        var g = map[x, y].TileId;
                        if (g == 0xFF)
                            continue;
                        var piece = PieceAt(l, x, y);
                        if (piece == null || piece == Antechamber)
                            continue;
                        if (!_pieces.TryGetValue(piece, out var list))
                            _pieces[piece] = list = new List<(int, int, int, ushort)>();
                        list.Add((l, x, y, g));
                        gone.Add((l, x, y, (ushort)0xFF));
                    }
            }
            foreach (var (platform, keeper, _) in DuatLayout.Keepers)
                Motif(platform, keeper);
            _world.SetFloorTiles(gone);
        }

        // A keeper's arena, its trial's shape inlaid in its floor (never on its rim):
        // - the Warden of the Seal: a ring of chain round its wardstones, and one round it;
        // - the Weigher of Stars: the scales, a beam across and a pan hanging from each end;
        // - the Mirror of the Ka: its line, north to south, and a ring of silvered glass;
        // - the Hour Keeper: a clock's face, its hours and two hands, measured in from the rim (its
        //   arena is smaller than the others);
        // - the Starwright: nothing, his floor all one iron so his pools stand out on it.
        private void Motif(string platform, string keeper)
        {
            if (!_pieces.TryGetValue(platform, out var squares) || keeper == "The Starwright")
                return;
            var p = DuatLayout.Platform(platform);
            // the clock: its face's ring, its hours' marks (from, to, and their middle) and its hands
            var (face, hoursIn, hoursOut, hoursAt) = (p.R - 4.8f, p.R - 7.4f, p.R - 5.8f, p.R - 6.6f);
            var hourHand = hoursIn * 5.2f / 7.6f;
            var (name, inlaid) = keeper switch
            {
                "The Warden of the Seal" => ("Duat Chain Inlay", (Func<float, float, float, bool>)((dx, dy, d) =>
                    d is >= 11f and < 12.1f || d is >= 2f and < 3.1f)),
                "The Weigher of Stars" => ("Duat Scale Inlay", (dx, dy, d) =>
                    MathF.Abs(dy + 3) < 0.6f && MathF.Abs(dx) <= 7.5f                 // the beam
                    || MathF.Abs(dx) < 0.6f && dy > -3 && dy < 5                     // its post
                    || Ring(dx - 6.5f, dy - 1, 2.4f) || Ring(dx + 6.5f, dy - 1, 2.4f)), // its pans
                "The Mirror of the Ka" => ("Duat Mirror Inlay", (dx, dy, d) =>
                    MathF.Abs(dx) < 0.6f || d is >= 10.2f and < 11.2f),
                _ => ("Duat Hour Inlay", (dx, dy, d) =>
                    d >= face && d < face + 1
                    || d >= hoursIn && d < hoursOut && Near(Hour(dx, dy), 0.16f, hoursAt)
                    || d < hourHand && Hand(dx, dy, -Math.PI / 2 + Math.PI / 3, 0.6f)   // the hour hand
                    || d < hoursIn && Hand(dx, dy, -Math.PI / 2 - Math.PI / 6, 0.6f)),  // the minute hand
            };
            var tile = _tile(name);
            var inlay = new HashSet<(int, int)>();
            for (var i = 0; i < squares.Count; i++)
            {
                var (l, x, y, g) = squares[i];
                if (g == _rim)
                    continue;
                var (dx, dy) = (x + 0.5f - p.X, y + 0.5f - p.Y);
                if (inlaid(dx, dy, MathF.Sqrt(dx * dx + dy * dy)))
                {
                    squares[i] = (l, x, y, tile);
                    inlay.Add((x, y));
                }
            }
            _inlay[platform] = inlay;

            static bool Ring(float dx, float dy, float r)
            {
                var d = MathF.Sqrt(dx * dx + dy * dy);
                return d >= r - 0.55f && d < r + 0.55f;
            }
            // how far round the clock (0..12) a square is, from twelve
            static double Hour(float dx, float dy) => ((Math.Atan2(dy, dx) + Math.PI / 2) / (Math.PI * 2) * 12 + 12) % 12;
            static bool Near(double hour, float by, float at) => Math.Abs(hour - Math.Round(hour)) * Math.PI * 2 / 12 * at < 0.6 + by;
            static bool Hand(float dx, float dy, double angle, float half)
            {
                var (ux, uy) = ((float)Math.Cos(angle), (float)Math.Sin(angle));
                var along = dx * ux + dy * uy;
                return along > -0.3f && MathF.Abs(-dx * uy + dy * ux) < half;
            }
        }

        // ---- building it ----

        /// <summary>The pieces given, in order, built as players get to them, each after the one
        /// before it: a way ahead of whoever walks it from the platform before it (`from` for the
        /// first), a platform outward from where its way meets it.</summary>
        public void Lead(string from, params string[] pieces)
        {
            var (before, wayBefore) = (from, (string)null);
            foreach (var piece in pieces)
            {
                var way = DuatLayout.RouteSquares.ContainsKey(piece);
                if (!Shown(piece) && _path.All(l => l.Piece != piece))
                    _path.Add(new Leg { Piece = piece, Way = way, From = before, After = wayBefore });
                if (way)
                    wayBefore = piece;
                else
                    (before, wayBefore) = (piece, null);
            }
        }

        /// <summary>Every piece on its way, at once (an admin moving about, `/duat`).</summary>
        public void ShowNow()
        {
            while (_path.Count > 0)
            {
                var leg = Begin(_path[0]);
                Reveal(leg, float.MaxValue);
            }
        }

        /// <summary>Everything there is, at once (the run cancelled: they wander it all).</summary>
        public void ShowAll()
        {
            ShowNow();
            var back = new List<(int, int, int, ushort)>();
            foreach (var (piece, squares) in _pieces)
                if (_shown.Add(piece))
                    back.AddRange(squares);
            _world.SetFloorTiles(back);
        }

        public void Tick(int ms)
        {
            var players = DuatUtil.Living(_world).ToList();
            while (_path.Count > 0)
            {
                var leg = Begin(_path[0]);
                float reach;
                if (leg.Way)
                {
                    // how far along it the furthest of them is: the step of its square nearest
                    // each, for those near it (on its platform at the start, or on it)
                    var lead = float.MinValue;
                    foreach (var p in players)
                    {
                        var (best, at) = (Band * Band, float.MinValue);
                        foreach (var s in leg.Order)
                        {
                            var (dx, dy) = (s.X + 0.5f - p.X, s.Y + 0.5f - p.Y);
                            var d = dx * dx + dy * dy;
                            if (d < best)
                                (best, at) = (d, s.At);
                        }
                        lead = MathF.Max(lead, at);
                    }
                    reach = MathF.Max(FirstSteps - 1, lead + Ahead);
                }
                else
                {
                    if (leg.Next == 0 && leg.Reach == 0)
                        Arrive(leg);
                    leg.Reach += BloomPerSecond * ms / 1000f;
                    reach = leg.Reach;
                }
                if (!Reveal(leg, reach))
                    break;
            }
            for (var i = _paints.Count - 1; i >= 0; i--)
            {
                var leg = _paints[i];
                leg.Reach += SettlePerSecond * ms / 1000f;
                var due = new List<(int, int, int, ushort)>();
                while (leg.Next < leg.Order.Count && leg.Order[leg.Next].At <= leg.Reach)
                {
                    var (l, x, y, g, _) = leg.Order[leg.Next++];
                    due.Add((l, x, y, g));
                }
                _world.SetFloorTiles(due);
                if (leg.Next >= leg.Order.Count)
                    _paints.RemoveAt(i);
            }
        }

        // the leg's squares in the order they come: a way's by how far along it from the platform
        // it's walked from, a platform's by how far from where it grows (the end of the way before
        // it, else its middle)
        private Leg Begin(Leg leg)
        {
            if (leg.Order != null)
                return leg;
            var squares = _pieces[leg.Piece];
            if (leg.Way)
            {
                // "Way <a>|<b>" counts its steps from <a>
                var back = !leg.Piece.StartsWith("Way " + leg.From + "|");
                var last = squares.Max(s => DuatLayout.RouteStep(s.X, s.Y, s.L));
                leg.Order = squares.Select(s =>
                    {
                        var step = DuatLayout.RouteStep(s.X, s.Y, s.L);
                        return (s.L, s.X, s.Y, s.G, At: (float)(back ? last - step : step));
                    })
                    .OrderBy(s => s.At).ToList();
            }
            else
            {
                var p = DuatLayout.Platform(leg.Piece);
                (leg.OX, leg.OY) = (p.X, p.Y);
                // where the way to it meets it: that way's squares nearest its middle
                if (leg.After != null && _pieces.TryGetValue(leg.After, out var ws))
                {
                    var near = ws.Select(s => (s.X, s.Y, D: (s.X + 0.5f - p.X) * (s.X + 0.5f - p.X) + (s.Y + 0.5f - p.Y) * (s.Y + 0.5f - p.Y)))
                        .OrderBy(s => s.D).Take(9).ToList();
                    (leg.OX, leg.OY) = ((float)near.Average(s => s.X) + 0.5f, (float)near.Average(s => s.Y) + 0.5f);
                }
                leg.Order = squares.Select(s => (s.L, s.X, s.Y, s.G, At: MathF.Sqrt((s.X + 0.5f - leg.OX) * (s.X + 0.5f - leg.OX) + (s.Y + 0.5f - leg.OY) * (s.Y + 0.5f - leg.OY))))
                    .OrderBy(s => s.At).ToList();
            }
            return leg;
        }

        // the leg's squares come up to `reach`; true once it's all there (and it's off the path)
        private bool Reveal(Leg leg, float reach)
        {
            var due = new List<(int, int, int, ushort)>();
            while (leg.Next < leg.Order.Count && leg.Order[leg.Next].At <= reach)
            {
                var (l, x, y, g, _) = leg.Order[leg.Next++];
                due.Add((l, x, y, g));
            }
            _world.SetFloorTiles(due);
            if (leg.Next < leg.Order.Count)
                return false;
            _shown.Add(leg.Piece);
            _path.Remove(leg);
            return true;
        }

        // a platform beginning to come together: a ring of light where it grows from, and, for a
        // keeper's arena, its colour
        private void Arrive(Leg leg)
        {
            var floor = DuatLayout.Platform(leg.Piece).Floor;
            var color = Colour(leg.Piece);
            Strike.Mark(_host, new Position(leg.OX, leg.OY), 3, 900, color, -1);
            var at = new Position(leg.OX, leg.OY);
            _world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.BlastWave,
                TargetObjectId = _host.Id,
                Pos1 = at,
                Pos2 = new Position(6 + floor, 0),
                Color = new ARGB(color),
            }, ref at);
        }

        private static uint Colour(string piece) => piece switch
        {
            "The Broken Wall" => 0xFFE8E8F0,
            "The Hall of Weighing" => DuatUtil.Gold,
            "The Nebula Shoals" => 0xFFC4D2E2,
            "The Orrery" => 0xFF8AA8E8,
            "The Forge of Stars" => DuatUtil.Cyan,
            DuatLayout.Dais => DuatUtil.Lime,
            _ => DuatUtil.Cyan,
        };

        // ---- an arena spent or failed ----

        /// <summary>A keeper's arena once its trial is over: grey, passed, or red, failed, from its
        /// middle out (its rim and its bridge's head as they were).</summary>
        public void Settle(string platform, bool passed)
        {
            if (platform == null || !_pieces.TryGetValue(platform, out var squares))
                return;
            var p = DuatLayout.Platform(platform);
            _inlay.TryGetValue(platform, out var inlay);
            var (stone, inlaid) = passed ? (_tile("Duat Spent Stone"), _tile("Duat Spent Inlay")) : (_tile("Duat Failed Stone"), _tile("Duat Failed Inlay"));
            var order = squares.Where(s => s.G != _rim)
                .Select(s => (s.L, s.X, s.Y, G: inlay != null && inlay.Contains((s.X, s.Y)) ? inlaid : stone,
                    At: MathF.Sqrt((s.X + 0.5f - p.X) * (s.X + 0.5f - p.X) + (s.Y + 0.5f - p.Y) * (s.Y + 0.5f - p.Y))))
                .OrderBy(s => s.At).ToList();
            _paints.Add(new Leg { Piece = platform, Order = order });
            {
                var at = new Position(p.X, p.Y);
                _world.BroadcastIfVisible(new ShowEffect
                {
                    EffectType = EffectType.BlastWave,
                    TargetObjectId = _host.Id,
                    Pos1 = at,
                    Pos2 = new Position(p.R, 0),
                    Color = new ARGB(passed ? 0xFFB4B8C0 : 0xFFE0303A),
                }, ref at);
            }
        }

        // ---- his show of force ----

        // the dais's slabs (not its rim)
        private List<(int L, int X, int Y, ushort G)> Dais() =>
            _pieces.TryGetValue(DuatLayout.Dais, out var s) ? s.Where(q => q.G != _rim).ToList() : new();

        /// <summary>While he shows his force: the dais's slabs turning through his dark tones, two
        /// arms of them wheeling out from him, the odd slab flickering; a pulse of his lights out
        /// of him now and then.</summary>
        public void Swirl(Entity k, int ms)
        {
            _swirled += ms;
            _swirlCool -= ms;
            if (_swirlCool > 0)
                return;
            _swirlCool = SwirlMs;
            var tones = new[] { _tile("Duat Shade Violet"), _tile("Duat Shade Teal"), _tile("Duat Shade Void"), _tile("Duat Shade Moss") };
            var t = _swirled / 1000.0;
            var (cx, cy) = (k?.X ?? DuatLayout.CentreX, k?.Y ?? DuatLayout.CentreY);
            var due = new List<(int, int, int, ushort)>();
            foreach (var (l, x, y, _) in Dais())
            {
                var (dx, dy) = (x + 0.5 - cx, y + 0.5 - cy);
                var d = Math.Sqrt(dx * dx + dy * dy);
                var s = Math.Atan2(dy, dx) / Math.PI + d / 6.5 - t * 0.55;
                var tone = ((int)Math.Floor(s * 2) % tones.Length + tones.Length) % tones.Length;
                if (_rnd.NextDouble() < 0.05)
                    tone = _rnd.Next(tones.Length);
                due.Add((l, x, y, tones[tone]));
            }
            _world.SetFloorTiles(due);
            _swirlBlast -= SwirlMs;
            if (k != null && _swirlBlast <= 0)
            {
                _swirlBlast = 1800;
                DuatUtil.Blast(_world, k, 14, (_swirled / 1800) % 2 == 0 ? DuatUtil.Cyan : DuatUtil.Lime);
            }
        }

        /// <summary>His end: every square of the dais (rim and all) as it was built, whatever a
        /// phase left painted on it, and sent to everyone whether it changed or not.</summary>
        public void ResetDais()
        {
            if (!_pieces.TryGetValue(DuatLayout.Dais, out var dais) || _world.Levels == null)
                return;
            var data = _world.GameServer.Resources.GameData;
            foreach (var (l, x, y, g) in dais)
                if (l >= 0 && l < _world.Levels.Count && _world.Map.Contains(x, y) && _world.Levels[l][x, y] is { } tile
                    && tile.TileId != g && data.Tiles.TryGetValue(tile.TileId, out var now) && now.MaxDamage > 0)
                    _world.GroundPaintedOver(x, y, tile.TileId);
            _world.SetFloorTiles(dais, all: true);
            foreach (var player in _world.Players.Values)
                player.UpdateTiles();
        }

        /// <summary>The show of force over: the dais as it was, all at once, with a flash.</summary>
        public void EndSwirl(Entity k)
        {
            if (_swirled == 0)
                return;
            _swirled = 0;
            _swirlCool = 0;
            _world.SetFloorTiles(Dais());
            if (k != null)
                DuatUtil.Blast(_world, k, 15, 0xFFFFFFFF);
        }
    }
}
