using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldServer.logic.behaviors
{
    // The great canvas in the Lightless Gallery's floor (Gallery.cs), square by square, as offsets
    // from its middle: ink or light, and in Blot the ink that devours. Only the rules, no game in
    // them, so the tests cover them (CrucibleTests).
    public sealed class InkCanvas
    {
        public enum Paint : byte { Ink, Light, Omen, Devouring }

        private readonly Dictionary<(int X, int Y), Paint> _squares = new();
        private readonly Dictionary<(int X, int Y), int> _litAt = new();   // when it last turned to light
        private readonly Dictionary<(int X, int Y), int> _turnsAt = new(); // an omen: when it devours
        private readonly Dictionary<(int X, int Y), int> _cut = new();     // devouring: how long light has been on it

        public InkCanvas(IEnumerable<(int X, int Y)> area)
        {
            foreach (var q in area)
                _squares[q] = Paint.Ink;
        }

        public IReadOnlyDictionary<(int X, int Y), Paint> Squares => _squares;
        public int Count => _squares.Count;
        public double Share(Paint p) => _squares.Count == 0 ? 0 : _squares.Values.Count(v => v == p) / (double)_squares.Count;
        public double Lit => Share(Paint.Light);
        public bool Is((int, int) q, Paint p) => _squares.TryGetValue(q, out var v) && v == p;

        // the squares of it within `radius` of a point
        public IEnumerable<(int X, int Y)> Near(double x, double y, double radius)
        {
            for (var dy = (int)Math.Floor(y - radius); dy <= Math.Ceiling(y + radius); dy++)
                for (var dx = (int)Math.Floor(x - radius); dx <= Math.Ceiling(x + radius); dx++)
                    if ((dx - x) * (dx - x) + (dy - y) * (dy - y) <= radius * radius && _squares.ContainsKey((dx, dy)))
                        yield return (dx, dy);
        }

        public void Set((int X, int Y) q, Paint p, int now)
        {
            if (!_squares.ContainsKey(q))
                return;
            _squares[q] = p;
            _cut.Remove(q);
            _turnsAt.Remove(q);
            if (p == Paint.Light)
                _litAt[q] = now;
            else
                _litAt.Remove(q);
        }

        public void SetAll(IEnumerable<(int X, int Y)> which, Paint p, int now)
        {
            foreach (var q in which.ToList())
                Set(q, p, now);
        }

        public void Fill(Paint p, int now) => SetAll(_squares.Keys, p, now);

        // How far round a climber's feet the ink turns to light: less each the more they are, so the
        // floor takes a group some of the time it takes one alone, not a quarter
        public static double Reach(int climbers) => climbers switch { <= 1 => 2.0, 2 => 1.6, 3 => 1.35, _ => 1.2 };

        // A climber's step: ink within `radius` of them turns to light at once; what devours has to
        // be stood beside for CutMs first
        public const int CutMs = 450;

        public void Walk(double x, double y, double radius, int now, int dt)
        {
            foreach (var q in Near(x, y, radius).ToList())
                if (_squares[q] != Paint.Devouring)
                    Set(q, Paint.Light, now);
                else if ((_cut[q] = _cut.GetValueOrDefault(q) + dt) >= CutMs)
                    Set(q, Paint.Light, now);
        }

        // Negative: what is to burn (every lit square, but for a refuge of ink by each climber,
        // painted now), so nobody is ever left without ink within a few steps
        public List<(int X, int Y)> Omen(IEnumerable<(double X, double Y)> climbers, Func<double> roll, int now, double refuge = 1.8)
        {
            foreach (var (x, y) in climbers.ToList())
            {
                // a spot whose every square is on the canvas, else the one with the most of it
                var best = new List<(int X, int Y)>();
                for (var k = 0; k < 12; k++)
                {
                    var (a, d) = (roll() * 2 * Math.PI, 3 + roll() * 1.5);
                    var spot = Near(x + Math.Cos(a) * d, y + Math.Sin(a) * d, refuge).ToList();
                    if (spot.Count > best.Count)
                        best = spot;
                }
                SetAll(best, Paint.Ink, now);
            }
            return _squares.Where(e => e.Value == Paint.Light).Select(e => e.Key).ToList();
        }

        // Negative's turn: ink to light and light to ink
        public void Swap(int now)
        {
            foreach (var (q, p) in _squares.ToList())
                Set(q, p == Paint.Light ? Paint.Ink : Paint.Light, now);
        }

        // ink wells up from a point, the nearest squares first, until at most `most` of it is light
        public void WellUp(double x, double y, double most, int now)
        {
            var over = _squares.Values.Count(p => p == Paint.Light) - (int)(most * Count);
            foreach (var q in _squares.Where(e => e.Value == Paint.Light).Select(e => e.Key)
                         .OrderBy(q => (q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y)).Take(Math.Max(0, over)).ToList())
                Set(q, Paint.Ink, now);
        }

        // Blot: the pools spread by up to `most` squares, never past `cap` of the canvas or under
        // anyone's feet, each square showing for `warnMs` first; `seeds` start one where there's none
        public void Spread(int most, double cap, IReadOnlyList<(double X, double Y)> climbers, IEnumerable<(int X, int Y)> seeds,
            Random rng, int now, int warnMs)
        {
            foreach (var (q, at) in _turnsAt.ToList())
                if (now >= at)
                    Set(q, Paint.Devouring, now);
            bool Clear((int X, int Y) q) => climbers.All(c => (c.X - q.X) * (c.X - q.X) + (c.Y - q.Y) * (c.Y - q.Y) > 2.6 * 2.6);
            void Warn((int X, int Y) q)
            {
                Set(q, Paint.Omen, now);
                _turnsAt[q] = now + warnMs;
            }
            foreach (var (sx, sy) in seeds)
                if (!Near(sx, sy, 2.5).Any(q => _squares[q] >= Paint.Omen))
                    foreach (var q in Near(sx, sy, 1.5).Where(Clear).ToList())
                        Warn(q);
            var room = (int)(cap * Count) - _squares.Values.Count(v => v >= Paint.Omen);
            var edge = _squares.Where(e => e.Value == Paint.Devouring)
                .SelectMany(e => new[] { (e.Key.X + 1, e.Key.Y), (e.Key.X - 1, e.Key.Y), (e.Key.X, e.Key.Y + 1), (e.Key.X, e.Key.Y - 1) })
                .Where(q => _squares.TryGetValue(q, out var p) && p < Paint.Omen && Clear(q))
                .Distinct().OrderBy(_ => rng.Next()).Take(Math.Max(0, Math.Min(most, room))).ToList();
            foreach (var q in edge)
                Warn(q);
        }

        // Lights Out: light older than `ms` goes out
        public void Fade(int now, int ms) => SetAll(_litAt.Where(e => now - e.Value > ms).Select(e => e.Key), Paint.Ink, now);

        // Whether light closes a ring round (x, y): what's inside it, or null if the ink gets out to
        // the canvas's edge
        public List<(int X, int Y)> Ringed(double x, double y)
        {
            var start = Near(x, y, 2.5).Where(q => _squares[q] != Paint.Light)
                .OrderBy(q => (q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y)).Take(1).ToList();
            if (start.Count == 0)
                return null;
            var seen = new HashSet<(int X, int Y)>(start);
            var todo = new Queue<(int X, int Y)>(start);
            while (todo.Count > 0)
            {
                var (qx, qy) = todo.Dequeue();
                foreach (var n in new[] { (qx + 1, qy), (qx - 1, qy), (qx, qy + 1), (qx, qy - 1) })
                {
                    if (!_squares.TryGetValue(n, out var p))
                        return null; // out over the edge
                    if (p != Paint.Light && seen.Add(n))
                        todo.Enqueue(n);
                }
            }
            return seen.ToList();
        }

        // the squares within `half` of the line from one point on through another, to the edge
        public List<(int X, int Y)> Band(double x0, double y0, double x1, double y1, double half)
        {
            var (dx, dy) = (x1 - x0, y1 - y0);
            var len = Math.Max(0.001, Math.Sqrt(dx * dx + dy * dy));
            (dx, dy) = (dx / len, dy / len);
            return _squares.Keys.Where(q =>
            {
                var (ox, oy) = (q.X - x0, q.Y - y0);
                return ox * dx + oy * dy >= -0.5 && Math.Abs(ox * dy - oy * dx) <= half;
            }).ToList();
        }
    }
}
