using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic.transitions;
using WorldServer.utils;

// The Crawling Depths' fights (BehaviorDb.CrawlingDepths.cs), after Exalted Sanctum's
// (logic/behaviors/CrawlingDepths.cs, AGPL-3.0, as this repository): the Son of Arachna's sacs,
// buffs, web spokes, star run and scattered shots; the eggs hatching by colour; the Stalker's
// slowing trail. Angles are in degrees; the shots are each monster's own projectiles
// (EpicSpiderDen.xml, custom/CrawlingDepths.xml).
namespace WorldServer.logic.behaviors
{
    internal static class Arachna
    {
        [ThreadStatic] private static Random _rand;
        internal static Random Rand => _rand ??= new Random();

        // her giant egg sacs still standing, in CrawlingDepthsWorld.Sacs' order
        internal static IEnumerable<Enemy> Sacs(World w)
        {
            if (w == null)
                yield break;
            foreach (var name in CrawlingDepthsWorld.Sacs)
                foreach (var e in w.Enemies.Values)
                    if (e.ObjectDesc.IdName == name && !e.Dead && e.Health > 0)
                        yield return e;
        }

        internal static void Set(Entity e, ConditionEffectIndex c, bool on)
        {
            if (e.HasConditionEffect(c) != on)
                NestFire.On(e, c, on);
        }
    }

    // Speedy while her first sac lives, Damaging while the second does, Armored the third
    internal class ArachnaBuffs : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var alive = new HashSet<string>(Arachna.Sacs(host.World).Select(s => s.ObjectDesc.IdName));
            Arachna.Set(host, ConditionEffectIndex.Speedy, alive.Contains(CrawlingDepthsWorld.Sacs[0]));
            Arachna.Set(host, ConditionEffectIndex.Damaging, alive.Contains(CrawlingDepthsWorld.Sacs[1]));
            Arachna.Set(host, ConditionEffectIndex.Armored, alive.Contains(CrawlingDepthsWorld.Sacs[2]));
        }

        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            Arachna.Set(host, ConditionEffectIndex.Speedy, false);
            Arachna.Set(host, ConditionEffectIndex.Damaging, false);
            Arachna.Set(host, ConditionEffectIndex.Armored, false);
        }
    }

    // Her sacs shielded (open: false), or open: every sac but the blue may be hurt (the blue a second
    // in, when it's the only one); once the first of them is down to half, the others heal and
    // shield, so only that one falls
    internal class ArachnaSacs : Behavior
    {
        private readonly bool _open;

        public ArachnaSacs(bool open) => _open = open;

        private sealed class Progress { public int Ms; public bool Closed; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new Progress();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Progress p)
                state = p = new Progress();
            p.Ms += time.ElapsedMsDelta;
            var sacs = Arachna.Sacs(host.World).ToList();
            if (!_open)
            {
                foreach (var s in sacs)
                    Arachna.Set(s, ConditionEffectIndex.Invulnerable, true);
                return;
            }
            var blue = CrawlingDepthsWorld.Sacs[3];
            var target = sacs.FirstOrDefault(s => s.ObjectDesc.IdName != blue) ?? sacs.FirstOrDefault();
            if (target != null && !p.Closed && target.Health < target.MaxHealth / 2)
            {
                p.Closed = true;
                foreach (var s in sacs.Where(s => s != target))
                {
                    NestFire.Flash(s, 0xFFFFFF, 0.2, 5);
                    s.Health = s.MaxHealth;
                }
            }
            foreach (var s in sacs)
            {
                var isBlue = s.ObjectDesc.IdName == blue;
                var open = s == target ? !isBlue || p.Ms >= 1000 : !isBlue && !p.Closed;
                Arachna.Set(s, ConditionEffectIndex.Invulnerable, !open);
            }
        }
    }

    // on when one of her sacs has fallen since the state began, or when none is left to break (one
    // blow can break several, and a round with none would leave her shielded for good)
    internal class ArachnaSacGone : Transition
    {
        public ArachnaSacGone(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            var now = Arachna.Sacs(host.World).Count();
            if (state is not int was)
                state = was = now;
            if (now == 0)
            {
                (host.World as CrawlingDepthsWorld)?.Log("no giant egg sac left to break");
                return true;
            }
            if (now >= was)
                return false;
            (host.World as CrawlingDepthsWorld)?.Log($"a giant egg sac falls, {now} left");
            return true;
        }
    }

    // what her spokes do in this phase
    internal class ArachnaMode : Behavior
    {
        private readonly int _mode;

        public ArachnaMode(int mode) => _mode = mode;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World is not CrawlingDepthsWorld w)
                return;
            w.SpokeMode = _mode;
            w.Log($"the Son of Arachna's round {_mode}, at {NestFire.Share(host):P1}, {Arachna.Sacs(w).Count()} sacs left");
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // her web's spokes, `ms` after the state begins
    internal class ArachnaSpokes : Behavior
    {
        private readonly int _ms;

        public ArachnaSpokes(int ms) => _ms = ms;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _ms;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not int left)
                return;
            left -= time.ElapsedMsDelta;
            state = left;
            if (left > 0)
                return;
            state = null;
            if (host.World is not CrawlingDepthsWorld w)
                return;
            w.SpawnSpokes();
            w.SpokeMode = 1;
            w.Log("the web's spokes come");
        }
    }

    // A spoke of her web: each (by its number) fires along its own lines, as her phase says: a
    // stream (1, 3), stars at the nearest player and bursts of four (2, 4), or mixed streams (5)
    internal class ArachnaSpoke : Behavior
    {
        private static readonly int[][] Lines =
        {
            new[] { 0, 60, 120 }, new[] { 120, 180, 240 }, new[] { 0, 240, 300 }, new[] { 120 }, new[] { 240 }, new[] { 0 },
            new[] { 0, 120 }, new[] { 120, 240 }, new[] { 0, 240 }
        };

        private sealed class Progress { public int Mode = -1, Cool, Star, Burst, Shots; }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World is not CrawlingDepthsWorld w)
                return;
            if (state is not Progress p)
                state = p = new Progress();
            if (p.Mode != w.SpokeMode)
            {
                p.Mode = w.SpokeMode;
                p.Cool = 0;
                p.Star = 1000;
                p.Burst = 400;
                p.Shots = 0;
            }
            var id = host.ObjectDesc.IdName;
            if (!int.TryParse(id.Substring(id.LastIndexOf(' ') + 1), out var n) || n < 1 || n > 9)
                return;
            var lines = Lines[n - 1];
            var dt = time.ElapsedMsDelta;
            switch (p.Mode)
            {
                case 1:
                case 3:
                    if ((p.Cool -= dt) <= 0)
                    {
                        foreach (var a in lines)
                            LibraryShots.Fire(host, p.Mode == 1 ? 0 : 2, host.X, host.Y, a);
                        p.Cool += 400;
                    }
                    break;
                case 2:
                case 4:
                    if ((p.Star -= dt) <= 0)
                    {
                        NestFire.Aimed(host, 1, 1, 0);
                        p.Star += 2200;
                    }
                    if ((p.Burst -= dt) <= 0)
                    {
                        foreach (var a in lines)
                            LibraryShots.Fire(host, p.Mode == 2 ? 0 : 2, host.X, host.Y, a);
                        p.Shots++;
                        if (p.Shots < 4)
                            p.Burst += 200;
                        else
                        {
                            p.Shots = 0;
                            p.Burst += 1600;
                        }
                    }
                    break;
                case 5:
                    if ((p.Cool -= dt) <= 0)
                    {
                        for (var i = 0; i < lines.Length; i++)
                            LibraryShots.Fire(host, n >= 7 ? 0 : n >= 4 ? 2 : i == 1 ? 2 : 0, host.X, host.Y, lines[i]);
                        p.Cool += 400;
                    }
                    break;
            }
        }
    }

    // a run in a straight line at 4.5 tiles a second, a way chosen at random, leaving a star
    // (projectile 11, standing still) every 0.4 s, until something stops her
    internal class ArachnaStarRun : Behavior
    {
        private sealed class Progress { public double Angle; public int Cool; public bool Stopped; }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Progress { Angle = Arachna.Rand.NextDouble() * 2 * Math.PI };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Progress p || p.Stopped || host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            var step = 4.5f * time.ElapsedMsDelta / 1000f;
            float x = host.X + (float)Math.Cos(p.Angle) * step, y = host.Y + (float)Math.Sin(p.Angle) * step;
            host.ValidateAndMove(x, y);
            if (Math.Abs(host.X - x) > 0.01f || Math.Abs(host.Y - y) > 0.01f)
            {
                p.Stopped = true;
                return;
            }
            if ((p.Cool -= time.ElapsedMsDelta) <= 0)
            {
                LibraryShots.Fire(host, 11, host.X, host.Y, p.Angle * 180 / Math.PI);
                p.Cool += 400;
            }
        }
    }

    // `count` shots of projectile `id`, `gap` apart, a way chosen at random (and the opposite way
    // too), every `coolDown`, the first `firstMs` in
    internal class ArachnaScatter : Behavior
    {
        private readonly int _id, _count, _coolDown, _firstMs;
        private readonly double _gap;
        private readonly bool _opposite;

        public ArachnaScatter(int id, int count, double gap, bool opposite, int coolDown, int firstMs)
        {
            _id = id;
            _count = count;
            _gap = gap;
            _opposite = opposite;
            _coolDown = coolDown;
            _firstMs = firstMs;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _firstMs;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? _firstMs) - time.ElapsedMsDelta;
            if (cool <= 0)
            {
                var a = Arachna.Rand.NextDouble() * 360;
                LibraryShots.Fire(host, _id, host.X, host.Y, a, _count, _gap);
                if (_opposite)
                    LibraryShots.Fire(host, _id, host.X, host.Y, a + 180, _count, _gap);
                cool += _coolDown;
            }
            state = cool;
        }
    }

    // one `name` comes to (x, y), `ms` after the state begins
    internal class ArachnaJoin : Behavior
    {
        private readonly string _name;
        private readonly int _ms;
        private readonly float _x, _y;

        public ArachnaJoin(string name, int ms, double x, double y)
        {
            _name = name;
            _ms = ms;
            _x = (float)x;
            _y = (float)y;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _ms;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not int left || host.World == null)
                return;
            left -= time.ElapsedMsDelta;
            state = left;
            if (left > 0)
                return;
            state = null;
            NestFire.Make(host.World, _name, _x, _y);
            (host.World as CrawlingDepthsWorld)?.Log($"a {_name} joins her");
        }
    }

    // her death opens the way out (CrawlingDepthsWorld)
    internal class ArachnaDeath : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time) => (host.World as CrawlingDepthsWorld)?.ArachnaDied(host.CurrentState?.Name);

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // an egg broken: a broken sac of its colour, and its spiders (CrawlingDepthsWorld sets the colour)
    internal class CrawlingEggBreak : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World == null)
                return;
            var (sac, spider, count) = host.AltTextureIndex switch
            {
                1 => ("Grey", "Crawling Grey Spider", 2),
                2 => ("Spotted", "Crawling Grey Spotted Spider", 1),
                3 => ("Green", "Crawling Green Spider", 2),
                4 => ("Red", "Crawling Red Spotted Spider", 2),
                _ => ("Blue", "Crawling Spider Hatchling", 3 + Arachna.Rand.Next(3)),
            };
            NestFire.Make(host.World, "Crawling Spider Broken Sac " + sac, host.X, host.Y);
            for (var i = 0; i < count; i++)
                NestFire.Make(host.World, spider, host.X, host.Y);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // with a player within 12 tiles, a burst of web round itself every 0.4 s: 45 damage and slowed
    // for 2.5 s within 2.5 tiles
    internal class StalkerTrail : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (state as int? ?? 0) - time.ElapsedMsDelta;
            if (cool <= 0 && host.World != null && host.GetNearestEntity(12, null) != null)
            {
                ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), 2.5, 45, 0xFFFFFF, ConditionEffectIndex.Slowed, 2500);
                cool += 400;
            }
            state = Math.Max(cool, -400);
        }
    }
}
