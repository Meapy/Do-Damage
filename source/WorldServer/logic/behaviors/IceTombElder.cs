using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.resurrection;

namespace WorldServer.logic.behaviors
{
    // The floors only the Elder Ice Tomb's Court turns (BehaviorDb.IceTomb.cs), on the Crucible's
    // moving floors as the rest of its phases are.

    // The whole hall within `reach` burning with `dark` but for `wedges` slices of it, `wedgeDeg`
    // wide, turning together at `degPerSec` one way or the other (at random). Everything but the
    // slices glows as a warning for `warnMs` first, and from then on each slice's trailing edge warns
    // `aheadMs` before the dark takes it. The middle has no safe spot: the slices meet there. Ysolde's
    // Stolen Dawn.
    internal class StolenDawn : CrucibleFloor
    {
        private const double Middle = 2;
        private readonly string _dark, _warnTile;
        private readonly int _wedges, _warnMs, _aheadMs;
        private readonly double _wedgeDeg, _reach, _degPerSec;

        public StolenDawn(string dark, int wedges, double wedgeDeg, double reach, double degPerSec, int warnMs, string warnTile, int aheadMs = 900)
            : base(100)
        {
            _dark = dark;
            _wedges = wedges;
            _wedgeDeg = wedgeDeg;
            _reach = reach;
            _degPerSec = degPerSec;
            _warnMs = warnMs;
            _warnTile = warnTile;
            _aheadMs = aheadMs;
        }

        protected override (int, int) Beat => (4000, _warnMs);

        protected internal override void Begin(Entity host, Run r) =>
            r.Data = (Disc(0, _reach), r.Rng.NextDouble() * 360, r.Rng.Next(2) == 0 ? 1 : -1);

        protected internal override void Shape(Entity host, Run r)
        {
            var (disc, start, way) = ((List<(int Dx, int Dy, double R, double A)>, double, int))r.Data;
            var warning = r.Elapsed < _warnMs;
            var dark = Tile(host, _dark);
            var warn = Tile(host, _warnTile);
            var turned = start + (warning ? 0 : way * _degPerSec * (r.Elapsed - _warnMs) / 1000.0);
            foreach (var (dx, dy, rr, a) in disc)
            {
                switch (At(rr, a * 180 / Math.PI, turned, way))
                {
                    case Light.Dark:
                        r.Want[(dx, dy)] = warning ? warn : dark;
                        break;
                    case Light.Fading when !warning:
                        r.Want[(dx, dy)] = warn;
                        break;
                }
            }
        }

        internal enum Light { Dark, Fading, Lit }

        // what a square `r` from the middle at `deg` is, the slices turned to `turned`
        internal Light At(double r, double deg, double turned, int way)
        {
            if (r < Middle)
                return Light.Dark;
            var step = 360.0 / _wedges;
            var off = deg - turned;
            off -= step * Math.Round(off / step);
            off *= way; // from here on the slice moves towards +
            if (Math.Abs(off) > _wedgeDeg / 2)
                return Light.Dark;
            return off < -_wedgeDeg / 2 + _degPerSec * _aheadMs / 1000.0 ? Light.Fading : Light.Lit;
        }
    }

    // The ice cracking open behind whoever one of `hunters` has marked (HuntRandomPlayer: its
    // AttackTarget): each square the marked one treads, and those beside it, glows for `warnMs`, burns
    // for `burnMs`, then cools. Whoever keeps running is always ahead of it; whoever stands still, or
    // crosses the trail, isn't. A new mark is named over the player's head. Hrimgar's Great Hunt.
    internal class HuntTrail : CrucibleFloor
    {
        private readonly string _tile, _coolTile, _warnTile;
        private readonly double _reach;
        private readonly string[] _hunters;
        private readonly int _warnMs = 1000, _burnMs = 4500, _coolMs = 1200;

        public HuntTrail(string tile, string coolTile, double reach, string warnTile, params string[] hunters) : base(100)
        {
            _tile = tile;
            _coolTile = coolTile;
            _reach = reach;
            _warnTile = warnTile;
            _hunters = hunters;
        }

        private sealed class Trail
        {
            // square -> when it was trodden
            public readonly Dictionary<(int X, int Y), int> Trodden = new();
            public readonly Dictionary<int, int> Marked = new();
        }

        protected internal override void Begin(Entity host, Run r) => r.Data = new Trail();

        protected internal override void Shape(Entity host, Run r)
        {
            var t = (Trail)r.Data;
            var c = host.SpawnPoint.Value;
            var types = _hunters.Select(h => IceTomb.Object(host, h)).Where(h => h != 0).ToHashSet();
            foreach (var hunter in host.World.Enemies.Values.Where(e => !e.Dead && types.Contains(e.ObjectType)))
            {
                if (hunter.AttackTarget is not { Dead: false } prey || prey.World != host.World)
                    continue;
                if (!t.Marked.TryGetValue(hunter.Id, out var was) || was != prey.Id)
                {
                    t.Marked[hunter.Id] = prey.Id;
                    BossResurrection.Notify(prey, "HUNTED", 0xFFFF5070);
                }
                int px = (int)prey.X - (int)c.X, py = (int)prey.Y - (int)c.Y;
                foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var q = (X: px + dx, Y: py + dy);
                    if (q.X * q.X + q.Y * q.Y <= _reach * _reach && !t.Trodden.ContainsKey(q))
                        t.Trodden[q] = r.Elapsed;
                }
            }
            var tile = Tile(host, _tile);
            var cool = Tile(host, _coolTile);
            var warn = Tile(host, _warnTile);
            foreach (var (q, born) in t.Trodden.ToList())
            {
                var age = r.Elapsed - born;
                if (age > _warnMs + _burnMs + _coolMs)
                    t.Trodden.Remove(q);
                else
                    r.Want[q] = age < _warnMs ? warn : age < _warnMs + _burnMs ? tile : cool;
            }
        }
    }
}
