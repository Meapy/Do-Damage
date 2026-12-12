using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

// The realm's Rock Dragon (the Dragon Head event), from Exalted Sanctum's
// logic/db/BehaviorDb.RealmEncountersCity.cs (AGPL-3.0, as this repository): a head that flies
// in long curving lines with its body trailing behind, the body to break before the head can be
// hurt, and bats from the arena's corners.
namespace WorldServer.logic.behaviors
{
    // Flies in straight-ish lines `lineMs` long, curving `turnDeg` a second either way: home when
    // more than `leash` tiles from where it was placed, else at the nearest player within
    // `acquire`, else anywhere. `slow` tiles a second with its whole body, up to `fast` as the
    // `segments` (out of `body`) die. Fires `count` shots of `index`, `gap` degrees apart, ahead
    // along its heading every `coolDown` ms while a player is in reach.
    internal class DragonFlight : Behavior
    {
        private readonly double slow, fast, turn, gap;
        private readonly int body, lineMs, index, count, coolDown;
        private readonly float leash, acquire;
        private readonly string[] segments;
        private ushort[] kinds;

        private sealed class Flight
        {
            public double Heading, Turn;
            public int Line, Cool;
        }

        public DragonFlight(double slow, double fast, int body, int lineMs, double turnDeg, double leash, double acquire,
            string[] segments, int index, int count, double gap, int coolDown)
        {
            this.slow = slow;
            this.fast = fast;
            this.body = body;
            this.lineMs = lineMs;
            turn = turnDeg * Math.PI / 180;
            this.leash = (float)leash;
            this.acquire = (float)acquire;
            this.segments = segments;
            this.index = index;
            this.count = count;
            this.gap = gap;
            this.coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Flight();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Flight s || host.World == null)
                return;
            kinds ??= segments.Select(k => host.GameServer.Resources.GameData.IdToObjectType[k]).ToArray();
            var target = host.GetNearestEntity(acquire, null);
            var home = host.SpawnPoint.Value;
            float hx = home.X - host.X, hy = home.Y - host.Y;
            if (s.Line <= 0)
            {
                if (hx * hx + hy * hy > leash * leash)
                    s.Heading = Math.Atan2(hy, hx);
                else if (target != null)
                    s.Heading = Math.Atan2(target.Y - host.Y, target.X - host.X);
                else
                    s.Heading = Random.NextDouble() * 2 * Math.PI;
                s.Turn = Random.Next(2) == 0 ? turn : -turn;
                s.Line = lineMs;
            }
            var stopped = host.HasConditionEffect(ConditionEffectIndex.Stunned) || host.HasConditionEffect(ConditionEffectIndex.Paralyzed);
            if (!stopped)
            {
                var left = kinds.Sum(k => host.CountEntity(30, k));
                var tps = slow + (fast - slow) * Math.Max(0, body - left) / body;
                var dist = (float)(tps * time.DeltaTime);
                float ox = host.X, oy = host.Y;
                host.ValidateAndMove(host.X + (float)(Math.Cos(s.Heading) * dist), host.Y + (float)(Math.Sin(s.Heading) * dist));
                // walled in: pick a new line
                if (Math.Abs(host.X - ox) + Math.Abs(host.Y - oy) < dist * 0.2)
                    s.Line = 0;
                s.Heading += s.Turn * time.DeltaTime;
            }
            s.Cool -= time.ElapsedMsDelta;
            if (s.Cool <= 0)
            {
                s.Cool += coolDown;
                if (s.Cool <= 0)
                    s.Cool = coolDown;
                if (!stopped && target != null)
                    FightShots.Fire(host, index, s.Heading * 180 / Math.PI, count, gap);
            }
            s.Line -= time.ElapsedMsDelta;
        }
    }

    // Lays the dragon's body where it is, each time the state is entered: the segments in order
    // from the neck to the tail, each trailing the one ahead of it (DragonTrail)
    internal class DragonBody : Behavior
    {
        private readonly string[] pieces;

        public DragonBody(params string[] pieces) => this.pieces = pieces;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var ahead = host as Enemy;
            foreach (var id in pieces)
            {
                var piece = Entity.Resolve(host.GameServer, id);
                if (piece == null)
                    continue;
                piece.Move(host.X, host.Y);
                if (piece is Enemy e)
                {
                    e.ParentEntity = ahead;
                    if (host is Enemy h)
                        e.Terrain = h.Terrain;
                    ahead = e;
                }
                host.World.EnterWorld(piece);
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // Keeps `gap` tiles behind the piece ahead of it (`headGap` behind the head), at up to 15
    // tiles a second; when that one dies it closes up behind the next. Dies with the head.
    internal class DragonTrail : Behavior
    {
        private readonly float gap, headGap;

        public DragonTrail(double gap, double headGap)
        {
            this.gap = (float)gap;
            this.headGap = (float)headGap;
        }

        public static Enemy Ahead(Entity host)
        {
            if (host is not Enemy self)
                return null;
            var ahead = self.ParentEntity;
            while (ahead != null && (ahead.Dead || ahead.World != host.World))
                ahead = ahead.ParentEntity;
            self.ParentEntity = ahead;
            return ahead;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var ahead = Ahead(host);
            if (ahead == null)
            {
                if (host is Enemy self && !self.Dead)
                    self.Death(ref time);
                return;
            }
            float dx = ahead.X - host.X, dy = ahead.Y - host.Y;
            var d = (float)Math.Sqrt(dx * dx + dy * dy);
            var keep = ahead.ParentEntity == null ? headGap : gap;
            if (d <= keep)
                return;
            var step = Math.Min(d - keep, 15f * time.DeltaTime);
            host.ValidateAndMove(host.X + dx / d * step, host.Y + dy / d * step);
        }
    }

    // An eye segment's shots out of both its sides, square to the body, every `coolDown` ms
    // (the first after `offset`), while a player is within 20 tiles
    internal class DragonEyeSides : Behavior
    {
        private readonly int index, coolDown, offset;

        public DragonEyeSides(int index, int coolDown, int offset)
        {
            this.index = index;
            this.coolDown = coolDown;
            this.offset = offset;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = offset;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                cool += coolDown;
                if (cool <= 0)
                    cool = coolDown;
                if (host.GetNearestEntity(20, null) != null)
                {
                    var ahead = DragonTrail.Ahead(host);
                    var along = ahead == null ? 0 : Math.Atan2(ahead.Y - host.Y, ahead.X - host.X) * 180 / Math.PI;
                    FightShots.Fire(host, index, along + 90, 2, 180);
                }
            }
            state = cool;
        }
    }

    // A bat from each corner of the arena, `corner` tiles out from where the host was placed,
    // every `period` ms (the corners after 0, 0, 3.8 and 7.6 s), while there are under `max`
    internal class DragonBats : Behavior
    {
        private static readonly int[] Offsets = { 0, 0, 3800, 7600 };
        private readonly string bat;
        private readonly float corner;
        private readonly int max, period;

        public DragonBats(string bat, double corner, int max, int period)
        {
            this.bat = bat;
            this.corner = (float)corner;
            this.max = max;
            this.period = period;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = (int[])Offsets.Clone();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not int[] cools || host.World == null)
                return;
            var type = host.GameServer.Resources.GameData.IdToObjectType[bat];
            for (var c = 0; c < 4; c++)
            {
                cools[c] -= time.ElapsedMsDelta;
                if (cools[c] > 0)
                    continue;
                cools[c] += period;
                if (host.CountEntity(30, type) >= max)
                    continue;
                var home = host.SpawnPoint.Value;
                float x = home.X + (c < 2 ? corner : -corner), y = home.Y + (c == 0 || c == 2 ? -corner : corner);
                if (!host.World.IsPassable(x, y))
                    continue;
                var made = Entity.Resolve(host.GameServer, bat);
                made.Move(x, y);
                if (made is Enemy child && host is Enemy h)
                    child.Terrain = h.Terrain;
                host.World.EnterWorld(made);
            }
        }
    }

    // Back towards where it was placed when more than `range` tiles away
    internal class DragonStayHome : CycleBehavior
    {
        private readonly float speed, range;

        public DragonStayHome(double speed, double range)
        {
            this.speed = (float)speed;
            this.range = (float)range;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var home = host.SpawnPoint.Value;
            float dx = home.X - host.X, dy = home.Y - host.Y;
            var d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= range)
            {
                Status = CycleStatus.Completed;
                return;
            }
            var step = Math.Min(d, host.GetSpeed(speed) * time.BehaviourTickTime);
            host.ValidateAndMove(host.X + dx / d * step, host.Y + dy / d * step);
            Status = CycleStatus.InProgress;
        }
    }
}
