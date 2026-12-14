using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

// The Magic Woods' behaviours, from Exalted Sanctum's logic/behaviors/MagicWoodsAttacks.cs and
// SnakePitAttacks.cs (AGPL-3.0, as this repository). The states they run in are
// BehaviorDb.MagicWoods.cs; the layout is MagicWoodsWorld's.
namespace WorldServer.logic.behaviors
{
    internal static class MwFight
    {
        public const uint Yellow = 0xfff962, Blue = 0x0000ff, Pink = 0xff8ad8;

        // something thrown from the host, landing `flightMs` later in a blast of `radius`
        public static void Lob(Entity host, Position at, int flightMs, double radius, int damage, uint color)
        {
            var w = host.World;
            if (w == null)
                return;
            // the client's arc lasts 1.5 s (BombPattern): near enough to the fairies' 1.6
            w.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | color),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(host.X, host.Y),
                Duration = 0,
            }, host);
            var spot = at;
            w.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark,
                Color = new ARGB(0xff000000 | color),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position((float)radius, 0),
                Duration = flightMs,
            }, ref spot);
            w.StartNewTimer(flightMs, (world, t) => ThicketFights.Blast(world, host, at, radius, damage, color, ConditionEffectIndex.Nothing, 0));
        }

        // the squares within `radius` of the host holding one of `types`: emptied, and the players
        // told now rather than as they next step
        public static void Clear(Entity host, int radius, HashSet<ushort> types)
        {
            var w = host.World;
            if (w == null)
                return;
            int cx = (int)host.X, cy = (int)host.Y;
            for (var y = cy - radius; y <= cy + radius; y++)
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (!w.Map.Contains(x, y))
                        continue;
                    var tile = w.Map[x, y];
                    if (tile.ObjType == 0 || !types.Contains(tile.ObjType))
                        continue;
                    tile.ObjType = 0;
                    tile.ObjDesc = null;
                    tile.UpdateCount++;
                }
            foreach (var p in w.Players.Values)
                p.UpdateTiles();
        }

        // the object types whose names start with one of `prefixes`
        public static HashSet<ushort> Named(Entity host, params string[] prefixes) =>
            host.GameServer.Resources.GameData.IdToObjectType.Where(kv => prefixes.Any(kv.Key.StartsWith)).Select(kv => kv.Value).ToHashSet();
    }

    // A blast all round the host every `coolDown`, while a player is within `sight`.
    internal class MwPulse : Behavior
    {
        private readonly double _radius, _sight;
        private readonly int _damage;
        private readonly Cooldown _coolDown;

        public MwPulse(double radius, int damage, Cooldown coolDown, double sight = 20)
        {
            _radius = radius;
            _damage = damage;
            _coolDown = coolDown.Normalize();
            _sight = sight;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown.Next(Random);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                if (!host.HasConditionEffect(ConditionEffectIndex.Stunned) && host.GetNearestEntity(_sight, null) != null)
                    ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), _radius, _damage, MwFight.Pink, ConditionEffectIndex.Nothing, 0);
                cool += _coolDown.Next(Random);
            }
            state = cool;
        }
    }

    // `count` shots `gap` degrees apart at the nearest player within `radius`, a wave drawn towards
    // them as they go.
    internal class MwConeShoot : Behavior
    {
        private readonly double _radius, _gap;
        private readonly int _count, _index;
        private readonly Cooldown _coolDown;

        public MwConeShoot(double radius, int count, double gap, int index, Cooldown coolDown)
        {
            _radius = radius;
            _count = count;
            _gap = gap;
            _index = index;
            _coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                var p = host.GetNearestEntity(_radius, null);
                if (p != null && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
                {
                    FightShots.Fire(host, _index, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, _count, _gap, Random);
                    host.World.BroadcastIfVisible(new ShowEffect
                    {
                        EffectType = EffectType.BlastWave,
                        TargetObjectId = host.Id,
                        Pos1 = new Position(p.X, p.Y),
                        Pos2 = new Position(1.5f, 0),
                    }, host);
                    cool += _coolDown.Next(Random);
                }
                else
                    cool = 0;
            }
            state = cool;
        }
    }

    // A lob at the nearest player within `range` every `coolDown`, landing `flightMs` later.
    internal class MwLob : Behavior
    {
        private readonly double _radius, _range;
        private readonly int _damage, _flightMs;
        private readonly uint _color;
        private readonly Cooldown _coolDown;

        public MwLob(double radius, int damage, int flightMs, double range, uint color, Cooldown coolDown)
        {
            _radius = radius;
            _damage = damage;
            _flightMs = flightMs;
            _range = range;
            _color = color;
            _coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            var p = host.GetNearestEntity(_range, null);
            if (p == null || host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                state = 0;
                return;
            }
            MwFight.Lob(host, new Position(p.X, p.Y), _flightMs, _radius, _damage, _color);
            state = cool + _coolDown.Next(Random);
        }
    }

    // Four lobs `distance` out from the host every `period`, straight and diagonal by turns, while a
    // player is within `sight`.
    internal class MwStarLob : Behavior
    {
        private readonly double _distance, _radius, _sight;
        private readonly int _damage, _flightMs, _period;

        public MwStarLob(double distance, double radius, int damage, int flightMs, int period, double sight)
        {
            _distance = distance;
            _radius = radius;
            _damage = damage;
            _flightMs = flightMs;
            _period = period;
            _sight = sight;
        }

        private sealed class Clock { public int Left; public bool Diagonal; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Clock();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Clock c)
                state = c = new Clock();
            c.Left -= time.ElapsedMsDelta;
            if (c.Left > 0 || host.GetNearestEntity(_sight, null) == null)
                return;
            for (var i = 0; i < 4; i++)
            {
                var a = (i * 90 + (c.Diagonal ? 45 : 0)) * Math.PI / 180;
                MwFight.Lob(host, new Position(host.X + (float)(_distance * Math.Cos(a)), host.Y + (float)(_distance * Math.Sin(a))),
                    _flightMs, _radius, _damage, MwFight.Blue);
            }
            c.Diagonal = !c.Diagonal;
            c.Left += _period;
        }
    }

    // Heals `amount` every `coolDown`: the host, or the monsters called `targets` within `range`.
    internal class MwHeal : Behavior
    {
        private readonly int _amount;
        private readonly double _range;
        private readonly string[] _targets;
        private readonly Cooldown _coolDown;

        public MwHeal(int amount, Cooldown coolDown, double range = 0, params string[] targets)
        {
            _amount = amount;
            _coolDown = coolDown.Normalize();
            _range = range;
            _targets = targets;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown.Next(Random);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = cool + _coolDown.Next(Random);
            var whom = _targets.Length == 0 ? new List<Enemy> { host as Enemy } : _targets.SelectMany(t => FightShots.Near(host, t, _range)).ToList();
            foreach (var e in whom)
            {
                if (e == null || FightShots.Gone(e))
                    continue;
                var n = Math.Min(_amount, e.MaxHealth - e.Health);
                if (n <= 0)
                    continue;
                e.Health += n;
                e.World.BroadcastIfVisible(new ShowEffect
                {
                    EffectType = EffectType.Trail,
                    TargetObjectId = host.Id,
                    Pos1 = new Position(e.X, e.Y),
                    Color = new ARGB(0xffffffff)
                }, host);
                e.World.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Potion, TargetObjectId = e.Id, Color = new ARGB(0xffffffff) }, e);
                e.World.BroadcastIfVisible(new Notification { ObjectId = e.Id, Message = "+" + n, Color = new ARGB(0xff00ff00) }, e);
            }
        }
    }

    // The host's size: `from` on entry, `step` more every `everyMs` up to `to`.
    internal class MwGrow : Behavior
    {
        private readonly int _from, _step, _everyMs, _to;

        public MwGrow(int from, int step, int everyMs, int to)
        {
            _from = from;
            _step = step;
            _everyMs = everyMs;
            _to = to;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            host.Size = _from;
            state = _everyMs;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var left = (state as int? ?? _everyMs) - time.ElapsedMsDelta;
            if (left <= 0 && host.Size < _to)
            {
                host.Size = Math.Min(_to, host.Size + _step);
                left += _everyMs;
            }
            state = left;
        }
    }

    // On entry: the fountain's pieces within `radius` of the host, gone (named by their beginnings).
    internal class MwClearTiles : Behavior
    {
        private readonly int _radius;
        private readonly string[] _prefixes;
        private HashSet<ushort> _types;

        public MwClearTiles(int radius, params string[] prefixes)
        {
            _radius = radius;
            _prefixes = prefixes;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            MwFight.Clear(host, _radius, _types ??= MwFight.Named(host, _prefixes));

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // On entry: the fountain's top over the host's square, the Fountain Spirit asleep under it
    // (Exalted Sanctum's MagicWoods world puts it there as the map loads, before our map's monsters
    // have come in).
    internal class MwCover : Behavior
    {
        private readonly string _top;

        public MwCover(string top) => _top = top;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var w = host.World;
            var data = host.GameServer.Resources.GameData;
            if (w == null || !data.IdToObjectType.TryGetValue(_top, out var type))
                return;
            int x = (int)host.X, y = (int)host.Y;
            if (!w.Map.Contains(x, y))
                return;
            var tile = w.Map[x, y];
            tile.ObjType = type;
            tile.ObjDesc = data.ObjectDescs[type];
            tile.ObjId = w.GetNextEntityId();
            tile.UpdateCount++;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // Fairies from the fountain's four corners, 12 tiles out, every `coolDown`: three from each of
    // two the first time, then from one in turn, 1 to `most` of them, while fewer than `cap` of
    // them are within 20 tiles.
    internal class MwFountainSpawns : Behavior
    {
        private static readonly string[] Pool =
        {
            "MW Gharr", "MW Iatho", "MW Ril", "MW Zhiar", "MW Orothi", "MW Uoro", "MW Drac", "MW Seus", "MW Serl", "MW Sek", "MW Lorz",
            "MW Tiar", "MW SayIt", "MW Laen", "MW Rilr", "MW Risrr", "MW Ehoni", "MW Odaru", "MW Yimi", "MW Scheev", "MW Iawa", "MW Eati",
            "MW Itani", "MW Eendi", "MW Oeti", "MW Queq", "MW Rayr", "MW Darq", "MW Idrae", "MW Oshyu"
        };
        private static readonly int[][] Corners = { new[] { -12, 12 }, new[] { -12, -12 }, new[] { 12, -12 }, new[] { 12, 12 } };
        private readonly Cooldown _coolDown;
        private readonly int _most, _cap;

        public MwFountainSpawns(Cooldown coolDown, int most, int cap)
        {
            _coolDown = coolDown.Normalize();
            _most = most;
            _cap = cap;
        }

        private sealed class Turn { public int Left, Next; public bool First = true; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Turn();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Turn s)
                state = s = new Turn();
            s.Left -= time.ElapsedMsDelta;
            if (s.Left > 0 || host.World == null)
                return;
            s.Left += _coolDown.Next(Random);
            var about = host.World.Enemies.Values.Count(e => !FightShots.Gone(e) && e.DistTo(host) < 20 && Pool.Contains(e.ObjectDesc.IdName));
            var fountains = s.First ? 2 : 1;
            s.First = false;
            for (var f = 0; f < fountains; f++)
            {
                var c = Corners[s.Next];
                s.Next = (s.Next + 1) % Corners.Length;
                var count = fountains == 2 ? 3 : 1 + Random.Next(_most);
                for (var i = 0; i < count && about < _cap; i++, about++)
                    FightShots.Add(host, Pool[Random.Next(Pool.Length)], host.X + c[0], host.Y + c[1]);
            }
        }
    }
}
