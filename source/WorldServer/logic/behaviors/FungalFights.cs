using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Fungal Cavern's mushrooms and cave crawlers (BehaviorDb.FungalCavern.cs) as Exalted
    // Sanctum fights them (AGPL-3.0, as this repository; its logic/behaviors/FungalCavern.cs):
    // slams round itself, bombs lobbed beside you, dashes, bursts that turn, swinging fans, lines
    // of shots and warning flashes. Speeds here are in tiles a second. Their bombs land after our
    // throw's 1.5 s (theirs 1 s).
    internal static class FungalFire
    {
        // `count` shots of projectile `index` from (x, y), centred on `angle` degrees, `gap` apart
        public static void From(Entity host, int index, double x, double y, double angle, int count = 1, double gap = 0)
        {
            if (host?.World == null || host.HasConditionEffect(ConditionEffectIndex.Stunned))
                return;
            if (!host.ObjectDesc.Projectiles.TryGetValue(index, out var desc))
                return;
            count = EnemyShot.Shots(host, count);
            var first = angle - gap * (count - 1) / 2;
            EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, new Random()), new Position((float)x, (float)y),
                (float)(first * Math.PI / 180), (float)(gap * Math.PI / 180), count);
        }

        public static double Bearing(Entity from, double x, double y) => Math.Atan2(y - from.Y, x - from.X) * 180 / Math.PI;

        public static bool Quiet(Entity host) =>
            host.HasConditionEffect(ConditionEffectIndex.Stunned) || host.World == null;
    }

    // every `period` ms (the first after `offset`), with a player within `range`: a blast of
    // `damage` round itself
    internal class FungalSlam : Behavior
    {
        private readonly double _radius, _range;
        private readonly int _damage, _period, _offset;
        private readonly uint _color;

        public FungalSlam(double radius, int damage, uint color, int period, int offset = 0, double range = 20)
        {
            _radius = radius;
            _damage = damage;
            _color = color;
            _period = period;
            _offset = offset;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _offset;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                if (!FungalFire.Quiet(host) && host.GetNearestEntity(_range, null) != null)
                    ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), _radius, _damage, 0xff000000 | _color, 0, 0);
                cool += _period;
            }
            state = cool;
        }
    }

    // every `period` ms: a bomb thrown at the nearest player within `range`, landing `side` tiles
    // to their side and `shortBy` tiles short
    internal class FungalLob : Behavior
    {
        private readonly float _radius;
        private readonly int _damage, _period, _offset;
        private readonly uint _color;
        private readonly double _side, _shortBy, _range;

        public FungalLob(double radius, int damage, uint color, double side, double shortBy, int period, int offset, double range = 10)
        {
            _radius = (float)radius;
            _damage = damage;
            _color = color;
            _side = side;
            _shortBy = shortBy;
            _period = period;
            _offset = offset;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _offset;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                cool += _period;
                var p = host.GetNearestEntity(_range, null);
                if (p != null && !FungalFire.Quiet(host))
                {
                    double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Max(0.01, Math.Sqrt(dx * dx + dy * dy));
                    double ux = dx / d, uy = dy / d;
                    NestFire.Bomb(host, p.X - uy * _side - ux * _shortBy, p.Y + ux * _side - uy * _shortBy,
                        0xff000000 | _color, _radius, _damage, 0, 0);
                }
            }
            state = cool;
        }
    }

    // every `period` ms: a dash of up to `tiles` at `speed` tiles a second straight at where the
    // nearest player within `range` stood
    internal class FungalDash : Behavior
    {
        private readonly double _speed, _tiles, _range;
        private readonly int _period, _offset;

        private sealed class S
        {
            public int Cool;
            public double Left, Heading;
        }

        public FungalDash(double speed, double tiles, int period, int offset = 0, double range = 10)
        {
            _speed = speed;
            _tiles = tiles;
            _period = period;
            _offset = offset;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S { Cool = _offset };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = (S)state;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed) || FungalFire.Quiet(host))
            {
                s.Left = 0;
                return;
            }
            if (s.Left > 0)
            {
                var p = host.GetNearestEntity(_range + 4, null);
                if (p != null && host.DistTo(p) < 0.8)
                    s.Left = 0;
                else
                {
                    var step = Math.Min(s.Left, host.GetSpeed((float)_speed) * time.ElapsedMsDelta / 1000.0);
                    var a = s.Heading * Math.PI / 180;
                    host.ValidateAndMove(host.X + (float)(Math.Cos(a) * step), host.Y + (float)(Math.Sin(a) * step));
                    s.Left -= step;
                }
            }
            s.Cool -= time.ElapsedMsDelta;
            if (s.Cool > 0)
                return;
            s.Cool += _period;
            var target = host.GetNearestEntity(_range, null);
            if (target == null)
                return;
            s.Heading = FungalFire.Bearing(host, target.X, target.Y);
            s.Left = Math.Min(_tiles, host.DistTo(target) - 0.5);
        }
    }

    // every `period` ms: `volleys` volleys `stepMs` apart of `count` shots `gap` degrees apart,
    // the first at the nearest player, each turned `turn` degrees from the last (either way at
    // random when `bothWays`)
    internal class FungalBurst : Behavior
    {
        private readonly int _index, _count, _volleys, _stepMs, _period, _offset;
        private readonly double _gap, _turn, _range;
        private readonly bool _bothWays;

        private sealed class S
        {
            public int Cool, Left, StepCool;
            public double Angle, Turn;
        }

        public FungalBurst(int index, int count, double gap, int volleys, int stepMs, double turn, int period, int offset = 0, double range = 10, bool bothWays = false)
        {
            _index = index;
            _count = count;
            _gap = gap;
            _volleys = volleys;
            _stepMs = stepMs;
            _turn = turn;
            _period = period;
            _offset = offset;
            _range = range;
            _bothWays = bothWays;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S { Cool = _offset };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = (S)state;
            if (s.Left > 0)
            {
                s.StepCool -= time.ElapsedMsDelta;
                if (s.StepCool <= 0)
                {
                    FungalFire.From(host, _index, host.X, host.Y, s.Angle, _count, _gap);
                    s.Angle += s.Turn;
                    s.Left--;
                    s.StepCool += _stepMs;
                }
            }
            s.Cool -= time.ElapsedMsDelta;
            if (s.Cool > 0)
                return;
            s.Cool += _period;
            var p = host.GetNearestEntity(_range, null);
            if (p == null || FungalFire.Quiet(host))
                return;
            s.Angle = FungalFire.Bearing(host, p.X, p.Y);
            s.Turn = _bothWays && Random.Next(2) == 0 ? -_turn : _turn;
            s.Left = _volleys;
            s.StepCool = 0;
        }
    }

    // every `period` ms: `count` shots at the nearest player, their gap the next of `gaps` in turn
    // (one shot where it is 0), so the fan opens and closes
    internal class FungalSwing : Behavior
    {
        private readonly int _index, _count, _period;
        private readonly double[] _gaps;
        private readonly double _range;

        public FungalSwing(int index, int count, double[] gaps, int period, double range = 16)
        {
            _index = index;
            _count = count;
            _gaps = gaps;
            _period = period;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new[] { 0, 0 };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = (int[])state;
            s[0] -= time.ElapsedMsDelta;
            if (s[0] > 0)
                return;
            s[0] += _period;
            var p = host.GetNearestEntity(_range, null);
            if (p == null || FungalFire.Quiet(host))
                return;
            var gap = _gaps[s[1]++ % _gaps.Length];
            FungalFire.From(host, _index, host.X, host.Y, FungalFire.Bearing(host, p.X, p.Y), gap <= 0 ? 1 : _count, gap);
        }
    }

    // every `period` ms: `count` shots at the nearest player from points `step` tiles apart on
    // the line towards them, a wall coming at once
    internal class FungalLine : Behavior
    {
        private readonly int _index, _count, _period, _offset;
        private readonly double _step, _range;

        public FungalLine(int index, int count, double step, int period, int offset, double range = 12)
        {
            _index = index;
            _count = count;
            _step = step;
            _period = period;
            _offset = offset;
            _range = range;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _offset;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                cool += _period;
                var p = host.GetNearestEntity(_range, null);
                if (p != null && !FungalFire.Quiet(host))
                {
                    double a = FungalFire.Bearing(host, p.X, p.Y), r = a * Math.PI / 180;
                    for (var i = 1; i <= _count; i++)
                        FungalFire.From(host, _index, host.X + Math.Cos(r) * _step * i, host.Y + Math.Sin(r) * _step * i, a);
                }
            }
            state = cool;
        }
    }

    // a warning: every `period` ms, with a player within 14 tiles, it flashes
    internal class FungalFlash : Behavior
    {
        private readonly uint _color;
        private readonly double _flashPeriod;
        private readonly int _repeats, _period, _offset;

        public FungalFlash(uint color, double flashPeriod, int repeats, int period, int offset = 0)
        {
            _color = color;
            _flashPeriod = flashPeriod;
            _repeats = repeats;
            _period = period;
            _offset = offset;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _offset;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                cool += _period;
                if (host.GetNearestEntity(14, null) != null)
                    NestFire.Flash(host, _color, _flashPeriod, _repeats);
            }
            state = cool;
        }
    }
}
