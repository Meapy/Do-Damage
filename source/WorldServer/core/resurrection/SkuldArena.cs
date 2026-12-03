using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.utils;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.terrain;
using WorldServer.core.worlds;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.resurrection
{
    /// <summary>
    /// A bigger graveyard for the Empowered Ghost of Skuld. His arena in the Elder Cemetery's last
    /// world is a fenced square of graves 26 tiles across in the dead forest; raised, he tears it
    /// open and lays the cemetery out again seven tiles further each way (40 across, two and a half
    /// times the room): the iron fence bursts apart from its four gates to the corners, each piece
    /// hurled out to where the new fence will stand; the forest withers before a wave of grave grass
    /// rolling out from the old fence, the stone paths run on through it; new graves claw up out of
    /// the ground in rows, a monument at each corner, souls streaming from him into each; and the
    /// fence rises again along the new edge, its gates where they were, as the wave reaches it.
    /// All of it is tiles and the effects every client draws, so only the world server redeploys.
    /// The graveyard stays as big for the rest of the visit.
    /// </summary>
    internal static class SkuldArena
    {
        private const string Skuld = "Elder Ghost of Skuld";
        private const string Grass = "Elder Cemetery Grass", Yellow = "Elder Cemetery Grass Yellow",
            Flowers = "Elder Cemetery Grass Flowers", Path = "Elder Cemetery Stone Path", Dirt = "Elder Cemetery Dirt Pile",
            Verge = "Elder Cemetery Grass No Walk";
        private const string Grave = "Arena Grave Stones";
        private static readonly string[] Monuments = { "Monument 2", "Monument 3" };

        /// <summary>How many tiles the fence moves out each way (less where the map's edge is nearer).</summary>
        public const int Spread = 7;
        // the forest left outside the new fence, at the least: it is cleared that far behind it
        private const int Margin = 3;
        // how far from him to look for the fence: he may be raised anywhere inside it
        private const int Look = 32;

        // the show, in ms from the rising (he rises in 2.5 s, Empowered.RiseMs)
        private const int TearFrom = 150, TearMs = 900, WaveFrom = 500, WaveMs = 1900, GraveDelay = 350,
            FenceDelay = 150, Flight = 1, FinaleMs = 3000;

        private const uint Teal = 0xFF2FD29A, Plague = 0xFF8FD047, GhostWhite = 0xFFE6FFF6, Bone = 0xFFD8D2C0,
            Withered = 0xFF5A6B4A, Iron = 0xFF8A93A0;

        public static bool Grows(BossInfo info) => info?.Boss == Skuld;

        /// <summary>The graveyard widens round Skuld rising in it; nothing happens away from its fence.</summary>
        public static void Grow(Enemy boss)
        {
            var world = boss.World;
            if (world == null)
                return;
            var data = world.GameServer.Resources.GameData;
            var map = world.Map;
            ushort G(string id) => data.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;
            ushort O(string id) => data.IdToObjectType.TryGetValue(id, out var t) ? t : (ushort)0;
            ushort grass = G(Grass), yellow = G(Yellow), flowers = G(Flowers), path = G(Path), dirt = G(Dirt), verge = G(Verge);
            ushort grave = O(Grave);
            var monuments = Monuments.Select(O).Where(t => t != 0).ToArray();
            if (grass == 0 || path == 0 || dirt == 0 || verge == 0 || grave == 0)
                return;

            // the fence: the gates, posts and gateways ringing him (their ids all start "Gate")
            bool IsFence(WmapTile t) => t.ObjType != 0 && (t.ObjDesc?.IdName ?? "").StartsWith("Gate");
            int bx = (int)boss.X, by = (int)boss.Y;
            var fence = new List<(int X, int Y)>();
            for (var y = by - Look; y <= by + Look; y++)
                for (var x = bx - Look; x <= bx + Look; x++)
                    if (map.Contains(x, y) && IsFence(map[x, y]))
                        fence.Add((x, y));
            if (fence.Count < 20)
                return;
            int x0 = fence.Min(q => q.X), x1 = fence.Max(q => q.X), y0 = fence.Min(q => q.Y), y1 = fence.Max(q => q.Y);
            // a closed fence round him (nothing else of the kind raised somewhere by /empower):
            // every piece on the rectangle's edge, and the edge nearly all fence
            var edge = 2 * (x1 - x0 + y1 - y0);
            if (x1 - x0 < 10 || y1 - y0 < 10 || boss.X < x0 || boss.X > x1 + 1 || boss.Y < y0 || boss.Y > y1 + 1
                || fence.Any(q => q.X != x0 && q.X != x1 && q.Y != y0 && q.Y != y1) || fence.Count < edge * 0.9)
                return;
            // as far as the map lets it, the same each way so the paths stay in the middle
            var grow = Math.Min(Spread, Math.Min(Math.Min(x0, y0), Math.Min(map.Width - 1 - x1, map.Height - 1 - y1)) - Margin);
            if (grow < 3)
                return; // already wide (raised a second time), or no room to grow
            int nx0 = x0 - grow, nx1 = x1 + grow, ny0 = y0 - grow, ny1 = y1 + grow;
            double cx = (x0 + x1 + 1) / 2.0, cy = (y0 + y1 + 1) / 2.0;
            // the stone paths through the middle, two wide each way
            int px = (int)Math.Floor(cx) - 1, py = (int)Math.Floor(cy) - 1;
            bool OnPath(int x, int y) => x == px || x == px + 1 || y == py || y == py + 1;
            bool OnOld(int x, int y) => (x == x0 || x == x1) && y >= y0 && y <= y1 || (y == y0 || y == y1) && x >= x0 && x <= x1;
            bool InOld(int x, int y) => x > x0 && x < x1 && y > y0 && y < y1;
            bool OnNew(int x, int y) => (x == nx0 || x == nx1) && y >= ny0 && y <= ny1 || (y == ny0 || y == ny1) && x >= nx0 && x <= nx1;
            // how far out from the old fence a square is: 0 on it, `grow` on the new
            int Out(int x, int y) => Math.Max(Math.Max(x0 - x, x - x1), Math.Max(y0 - y, y - y1));
            int Wave(int x, int y) => WaveFrom + Math.Clamp(Out(x, y), 0, grow) * WaveMs / grow;

            // the old fence as it stands, to build the new one from: each side's stretch between
            // the corners (its gateway, its posts) moves out as it is
            var old = new Dictionary<(int, int), (ushort Obj, ushort Ground, string Cfg)>();
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                    if (OnOld(x, y))
                    {
                        var t = map[x, y];
                        old[(x, y)] = (IsFence(t) ? t.ObjType : (ushort)0, t.TileId, t.ObjCfg);
                    }
            ushort Plain(int x, int y) => old.TryGetValue((x, y), out var o) ? o.Obj : (ushort)0;
            ushort across = Plain(x0 + 2, y0), down = Plain(x0, y0 + 2), post = Plain(x0, y0);
            if (across == 0 || down == 0 || post == 0)
                return;
            (ushort Obj, ushort Ground, string Cfg) NewFence(int x, int y)
            {
                var corner = (x == nx0 || x == nx1) && (y == ny0 || y == ny1);
                if (corner)
                    return (post, grass, null);
                var row = y == ny0 || y == ny1;
                var along = row ? x : y;
                int from = row ? x0 : y0, to = row ? x1 : y1;
                if (along == from || along == to)
                    return (post, grass, null); // a post where the old corners stood
                if (along > from && along < to)
                {
                    // the old side's own stretch, gateway and all
                    var at = row ? (x, y == ny0 ? y0 : y1) : (x == nx0 ? x0 : x1, y);
                    if (old.TryGetValue(at, out var o) && o.Obj != 0)
                        return o;
                }
                return (row ? across : down, grass, null);
            }

            // a little uneven, as the map's grass is
            uint Hash(int x, int y)
            {
                var h = (uint)(x * 73856093 ^ y * 19349663);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                return h ^ (h >> 15);
            }
            ushort GroundAt(int x, int y)
            {
                if (OnPath(x, y))
                    return path;
                var h = Hash(x, y) % 100;
                return h < 8 && yellow != 0 ? yellow : h < 15 && flowers != 0 ? flowers : grass;
            }

            // the new graves: a row down the middle of each side's new ground, set where the old
            // rows of graves run, clear of the paths; a monument in each corner
            var graves = new Dictionary<(int X, int Y), ushort>();
            int mx0 = nx0 + (grow + 1) / 2, mx1 = nx1 - (grow + 1) / 2, my0 = ny0 + (grow + 1) / 2, my1 = ny1 - (grow + 1) / 2;
            var monument = 0;
            foreach (var corner in new[] { (mx0, my0), (mx1, my0), (mx0, my1), (mx1, my1) })
                graves[corner] = monuments.Length > 0 ? monuments[monument++ % monuments.Length] : grave;
            // the old rows stand 5.5 and 9.5 tiles either side of the middle; the new go on to 13.5
            foreach (var d in new[] { 5.5, 9.5, 13.5 })
                foreach (var s in new[] { -1, 1 })
                {
                    int gx = (int)Math.Floor(cx + s * d), gy = (int)Math.Floor(cy + s * d);
                    if (gx > nx0 + 1 && gx < nx1 - 1)
                    {
                        graves.TryAdd((gx, my0), grave);
                        graves.TryAdd((gx, my1), grave);
                    }
                    if (gy > ny0 + 1 && gy < ny1 - 1)
                    {
                        graves.TryAdd((mx0, gy), grave);
                        graves.TryAdd((mx1, gy), grave);
                    }
                }

            var steps = new TombCourt.Steps();
            var rng = new Random(x0 * 7919 + y0);

            // the forest and the old fence give way to the graveyard as the wave reaches them
            var cleared = 0;
            var front = new Dictionary<int, List<(int X, int Y)>>();
            for (var y = ny0 + 1; y < ny1; y++)
                for (var x = nx0 + 1; x < nx1; x++)
                {
                    if (InOld(x, y))
                        continue;
                    var (fx, fy) = (x, y);
                    var fenced = OnOld(x, y);
                    var ground = graves.ContainsKey((x, y)) ? dirt : GroundAt(x, y);
                    var when = fenced ? 0 : Wave(x, y);
                    var t = map[x, y];
                    var hadTree = !fenced && t.ObjType != 0;
                    cleared++;
                    if (!fenced)
                    {
                        steps.Add(when, w =>
                        {
                            var s = w.Map[fx, fy];
                            if (s.ObjType != 0 && !IsFence(s))
                                TombCourt.Court.Unplace(s);
                            TombCourt.Court.SetGround(w, s, ground);
                        });
                        if (hadTree && rng.Next(3) == 0)
                            steps.Add(when, w => Burst(boss, fx, fy, 1.0f, rng.Next(2) == 0 ? Withered : Plague));
                    }
                    else
                        steps.Add(Math.Max(when, TearFrom + TearMs), w => TombCourt.Court.SetGround(w, w.Map[fx, fy], ground));
                    if (!fenced)
                    {
                        var b = when / 100 * 100;
                        if (!front.TryGetValue(b, out var list))
                            front[b] = list = new List<(int, int)>();
                        list.Add((x, y));
                    }
                }

            // the forest's trees and bushes aren't on the squares but objects of their own (they
            // aren't Static): they wither as the wave reaches them, out to the new fence
            var trees = 0;
            foreach (var e in world.StaticObjects.Values.ToList())
            {
                int ex = (int)e.X, ey = (int)e.Y;
                if (e is Enemy || ex < nx0 || ex > nx1 || ey < ny0 || ey > ny1 || InOld(ex, ey) || OnOld(ex, ey))
                    continue;
                var tree = e;
                var i = trees++;
                steps.Add(Wave(ex, ey), w =>
                {
                    if (tree.World != w)
                        return;
                    w.LeaveWorld(tree);
                    if (i % 3 == 0)
                        Burst(boss, ex, ey, 1.1f, i % 2 == 0 ? Withered : Plague);
                });
            }

            StaticLogger.Instance.Info($"The Empowered Ghost of Skuld's graveyard grows in {world.IdName}: {grow} tiles each way, " +
                $"{cleared} squares laid, {graves.Count} graves, {trees} trees gone, fence {x0},{y0}-{x1},{y1} to {nx0},{ny0}-{nx1},{ny1}");

            // first the ground shakes, and the new fence is traced in teal where it will stand
            Crucible.Shake(world);
            Show(boss, EffectType.Concentrate, Teal, new Position(boss.X, boss.Y), new Position(boss.X + 7, boss.Y));
            var n = 0;
            for (var y = ny0; y <= ny1; y++)
                for (var x = nx0; x <= nx1; x++)
                    if (OnNew(x, y) && n++ % 3 == 0)
                        Show(boss, EffectType.GroundMark, Teal, new Position(x + 0.5f, y + 0.5f), new Position(0.8f, 0),
                            duration: Wave(x, y) + FenceDelay);

            // the old fence bursts apart from its four gates to the corners, each piece hurled out
            // to the new fence's line, lightning from Skuld chasing the breaks
            var side = Math.Max(1, Math.Max(x1 - x0, y1 - y0) / 2);
            var k = 0;
            foreach (var ((x, y), o) in old.OrderBy(kv => FromGate(kv.Key.Item1, kv.Key.Item2)))
            {
                if (o.Obj == 0)
                    continue;
                var when = TearFrom + FromGate(x, y) * TearMs / side;
                var (fx, fy) = (x, y);
                var i = k++;
                // straight out from its side: to the new line, the same distance along
                var (tx, ty) = (x == x0 ? nx0 : x == x1 ? nx1 : x, y == y0 ? ny0 : y == y1 ? ny1 : y);
                steps.Add(when, w =>
                {
                    var t = w.Map[fx, fy];
                    if (!IsFence(t))
                        return;
                    TombCourt.Court.Unplace(t);
                    if (i % 2 == 0)
                        Burst(boss, fx, fy, 1.4f, i % 6 == 0 ? GhostWhite : Teal);
                    if (i % 3 == 0)
                        Show(boss, EffectType.Throw, Iron, new Position(tx + 0.5f, ty + 0.5f), new Position(fx + 0.5f, fy + 0.5f), duration: Flight);
                    if (i % 7 == 0)
                        Show(boss, EffectType.Lightning, Teal, new Position(fx + 0.5f, fy + 0.5f), new Position(1.4f, 0));
                });
            }

            // the wave's front: grave dust thrown up along it, and souls streaming out from Skuld
            foreach (var (when, squares) in front)
            {
                var picks = squares.OrderBy(_ => rng.Next()).Take(7).ToList();
                steps.Add(when, w =>
                {
                    foreach (var (x, y) in picks)
                        Burst(boss, x, y, 1.0f, rng.Next(3) == 0 ? Teal : Bone);
                });
                foreach (var (x, y) in picks.Take(2))
                    steps.Add(Math.Max(1, when - 500), w =>
                        Show(boss, EffectType.Stream, Teal, new Position(boss.X, boss.Y), new Position(x + 0.5f, y + 0.5f)));
            }

            // the graves claw up out of the new ground, each with a soul driven into it
            foreach (var ((x, y), type) in graves)
            {
                if (!map.Contains(x, y) || InOld(x, y) || OnNew(x, y))
                    continue;
                var (gx, gy) = (x, y);
                var big = type != grave;
                var when = Wave(x, y) + GraveDelay;
                steps.Add(when - 400, w => Show(boss, EffectType.Stream, big ? Plague : Teal, new Position(boss.X, boss.Y), new Position(gx + 0.5f, gy + 0.5f)));
                steps.Add(when, w =>
                {
                    var t = w.Map[gx, gy];
                    if (t.ObjType != 0)
                        return;
                    TombCourt.Court.Place(w, t, type, null);
                    Burst(boss, gx, gy, big ? 2.2f : 1.3f, big ? Plague : Teal);
                    Burst(boss, gx, gy, big ? 1.1f : 0.7f, GhostWhite);
                    if (big)
                        Show(boss, EffectType.Lightning, Plague, new Position(gx + 0.5f, gy + 0.5f), new Position(2f, 0));
                });
            }

            // and the forest draws back three tiles behind it, as it stood off the old fence (its
            // tall trees would hide the rails)
            for (var y = ny0 - Margin; y <= ny1 + Margin; y++)
                for (var x = nx0 - Margin; x <= nx1 + Margin; x++)
                {
                    if (Out(x, y) <= grow || !map.Contains(x, y))
                        continue;
                    var (vx, vy) = (x, y);
                    steps.Add(Wave(x, y) + FenceDelay, w =>
                    {
                        var t = w.Map[vx, vy];
                        if (t.ObjType != 0)
                            TombCourt.Court.Unplace(t);
                        TombCourt.Court.SetGround(w, t, verge);
                    });
                }

            // the fence rises along the new edge as the wave reaches it, a line of sparks racing round
            var m = 0;
            for (var y = ny0; y <= ny1; y++)
                for (var x = nx0; x <= nx1; x++)
                {
                    if (!OnNew(x, y))
                        continue;
                    var (fx, fy) = (x, y);
                    var piece = NewFence(x, y);
                    var when = Wave(x, y) + FenceDelay;
                    var spark = m % 2 == 0;
                    var color = m++ % 4 == 0 ? GhostWhite : Teal;
                    steps.Add(when, w =>
                    {
                        var t = w.Map[fx, fy];
                        if (!t.Exists)
                            return;
                        TombCourt.Court.SetGround(w, t, piece.Ground);
                        TombCourt.Court.Place(w, t, piece.Obj, piece.Cfg);
                        if (spark)
                            Burst(boss, fx, fy, 0.9f, color);
                    });
                }

            // the graveyard is whole: Skuld howls, and a shockwave of souls rolls out to the fence
            steps.Add(FinaleMs, w =>
            {
                Crucible.Shake(w);
                Show(boss, EffectType.AreaBlast, Teal, new Position(4, 0));
                BossResurrection.Notify(boss, "The graveyard opens its gates!", Teal);
            });
            for (var r = 0; r < 4; r++)
            {
                var radius = 6f + r * 5f;
                var color = r % 2 == 0 ? Teal : Plague;
                steps.Add(FinaleMs + r * 110, w =>
                    Show(boss, EffectType.Diffuse, color, new Position(boss.X, boss.Y), new Position(boss.X + radius, boss.Y)));
            }
            steps.Add(FinaleMs + 450, w => Crucible.Shake(w));

            steps.Run(world);

            // how far along the old fence from the nearest of its four gateways (each side's middle)
            int FromGate(int x, int y) =>
                x == x0 || x == x1 ? (int)Math.Abs(y + 0.5 - cy) : (int)Math.Abs(x + 0.5 - cx);
        }

        private static void Burst(Enemy boss, int x, int y, float radius, uint color) =>
            Show(boss, EffectType.Diffuse, color, new Position(x + 0.5f, y + 0.5f), new Position(x + 0.5f + radius, y + 0.5f));

        private static void Show(Enemy boss, EffectType type, uint color, Position pos1, Position pos2 = default, int duration = 0) =>
            boss.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = type,
                TargetObjectId = boss.Id,
                Pos1 = pos1,
                Pos2 = pos2,
                Color = new ARGB(color),
                Duration = duration,
            }, boss);
    }
}
