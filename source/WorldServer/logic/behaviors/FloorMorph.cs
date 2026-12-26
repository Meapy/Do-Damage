using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.terrain;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // A floor changing shape round a middle, form by form: the Crucible's floors through their
    // champions' fights (ArenaForm, a Heart's states) and the Arena's ring every tenth wave
    // (DoomedBattleArena, ArenaStages). Each form says what every square within `reach` of the
    // middle is (`layout`: its ground, null for the sky, what stands on it, and whether it's only to
    // be seen); a null form is the floor as the map had it when the morph began.
    //
    // As the form changes, the floor turns into the new one in a wave out from the middle over
    // `spreadMs`: all the ground that will go cracks at once, then falls into the sky in that wave
    // (`warnMs` after the cracks for the middle, `warnMs` + `spreadMs` for the rim), ground that
    // stays takes the form's stone, ground that comes rises out of it, and pillars rise and fall with
    // their squares. Once formed, a moving form (`moves`) keeps turning until the next, in steps
    // rather than all the while, so the floor holds still between them: every `beatMs` it moves on
    // as far as it has turned since, what goes cracking `warnMs` before and what comes rising as it
    // does.
    // Whoever stands where the ground falls, or is left cut off from the rest of the floor once it
    // has formed (on a shard drifting off it, say), is thrown onto the nearest ground that is part of
    // it (`damage`, from the host if there is one), never under a pillar; with `moveFoes` monsters
    // are set back on it too. Squares a hazard painter has (SweepingArms, TideSweep...) are simply
    // changed: it leaves a square another has changed, and an object something else raised
    // (Rampart's grates) is left standing. Restore puts the floor back as the map had it.
    public sealed class FloorMorph
    {
        public delegate Dictionary<(int, int), ArenaForms.Look> LayoutOf(string form, int ms);

        private readonly World _world;
        private readonly Position _c;
        private readonly int _reach, _damage, _beatMs, _spread0, _warn0;
        // how long the form it's changing to takes to come in: nothing, for one that's there at once
        private int _spreadMs, _warnMs;
        private readonly bool _moveFoes;
        private readonly LayoutOf _layout;
        private readonly Func<string, bool> _moves;

        private string _form;
        private int _now, _began;
        private readonly Dictionary<(int, int), (ushort G, ushort O)> _map0 = new();
        private readonly Dictionary<(int, int), (ushort G, ushort O, bool Decor)> _shown = new();
        private readonly Dictionary<(int, int), (int At, int CrackAt, ushort G, ushort O, bool Crack, ushort WasO)> _pending = new();
        // the form's layout worked out
        private (string Form, int Ms, Dictionary<(int, int), ArenaForms.Look> Layout) _last;
        // the step a moving form was last set to
        private int _moved;

        // `owns`: the squares (offsets from the middle) the morph may change; all within reach for null
        public FloorMorph(World world, Position centre, int reach, LayoutOf layout, Func<string, bool> moves,
            int spreadMs = 2400, int warnMs = 1600, int damage = 50, bool moveFoes = true, int beatMs = 4000,
            Func<int, int, bool> owns = null)
        {
            _world = world;
            _c = centre;
            _reach = reach;
            _layout = layout;
            _moves = moves;
            _spreadMs = _spread0 = spreadMs;
            _warnMs = _warn0 = warnMs;
            _damage = damage;
            _moveFoes = moveFoes;
            _beatMs = Math.Max(beatMs, warnMs + 500);
            var map = world.Map;
            for (var dy = -reach; dy <= reach; dy++)
                for (var dx = -reach; dx <= reach; dx++)
                {
                    var (x, y) = ((int)centre.X + dx, (int)centre.Y + dy);
                    if (!map.Contains(x, y) || owns != null && !owns(dx, dy))
                        continue;
                    var t = map[x, y];
                    _map0[(dx, dy)] = (t.TileId, t.ObjType);
                    _shown[(dx, dy)] = (t.TileId, t.ObjType, false);
                }
        }

        public string Form => _form;
        public Position Centre => _c;
        // how long the change to a new form takes, from its cracks to the rim
        public int ChangeMs => _warnMs + _spreadMs;
        // whether the last form has finished coming in (its squares all changed)
        public bool Formed => _now - _began >= _warnMs + _spreadMs && _pending.Count == 0;
        // counts each tick that changed a square, so what depends on the floor knows to look again
        public int Version { get; private set; }

        private ushort Ground(string id) =>
            id != null && _world.GameServer.Resources.GameData.IdToTileType.TryGetValue(id, out var t) ? t : (ushort)0;

        private ushort Obj(string id) =>
            id != null && _world.GameServer.Resources.GameData.IdToObjectType.TryGetValue(id, out var t) ? t : (ushort)0;

        // one tick: the floor on its way to `form` (from the host, if there is one: the blows of
        // landing, and it isn't moved itself)
        public void Tick(TickTime time, string form, Entity host = null)
        {
            if (_world.Map == null)
                return;
            _now += time.ElapsedMsDelta;
            var sky = Ground("Empty");
            if (form != _form)
            {
                // a new form: the change spreads out from the middle, or is there at once (behind
                // Ouroveth's shut jaws)
                var once = AtOnce(_form) || AtOnce(form);
                (_spreadMs, _warnMs) = once ? (0, 0) : (_spread0, _warn0);
                _form = form;
                _began = _now;
                foreach (var key in _map0.Keys)
                {
                    var (g, o, decor) = Target(key);
                    var r = Math.Sqrt(key.Item1 * key.Item1 + key.Item2 * key.Item2);
                    Schedule(key, g, o, decor, _now + _warnMs + (int)(Math.Min(1, r / _reach) * _spreadMs), _now, sky);
                }
                _moved = 0;
            }
            else if (_moves(form))
            {
                // formed, it keeps turning in steps: `_warnMs` before each, it is set to where it
                // will be then, so what goes cracks that long before it falls and what comes rises
                // with the step
                var formed = _began + _spreadMs + _warnMs;
                var beat = (_now - formed + _warnMs) / _beatMs;
                if (_now - formed + _warnMs >= _beatMs && beat != _moved)
                {
                    _moved = beat;
                    var at = formed + beat * _beatMs;
                    foreach (var key in _map0.Keys)
                    {
                        var (g, o, decor) = Target(key, beat * _beatMs);
                        Schedule(key, g, o, decor, at, at - _warnMs, sky);
                    }
                }
            }
            Apply(time, sky, host);
        }

        // the forms nobody sees come or go: the climbers are swallowed into this one, and spat out
        internal static bool AtOnce(string form) => form == "gullet";

        // some of the floor as it is now gone to the sky for a while (Ouroveth's bites, Wyrmcoil.cs),
        // cracking for `warnMs` first, and back `inMs` from now as the form has it. A new form brings
        // it all back.
        public void Cut(IEnumerable<(int, int)> squares, int warnMs)
        {
            var sky = Ground("Empty");
            foreach (var q in squares)
                if (_shown.ContainsKey(q))
                    Schedule(q, sky, 0, false, _now + warnMs, _now, sky);
        }

        public void Mend(IEnumerable<(int, int)> squares, int inMs)
        {
            var sky = Ground("Empty");
            foreach (var q in squares)
                if (_shown.ContainsKey(q))
                {
                    var (g, o, decor) = Target(q);
                    Schedule(q, g, o, decor, _now + inMs, _now, sky);
                }
        }

        // the squares of the form there is ground on, and that aren't only to be seen: cut ones too
        public IReadOnlyCollection<(int X, int Y)> Squares
        {
            get
            {
                if (_squares.Of != _form || _squares.All == null)
                {
                    var sky = Ground("Empty");
                    _squares = (_form, _map0.Keys.Where(q => Target(q) is var (g, _, decor) && g != sky && g != 0 && !decor).ToHashSet());
                }
                return _squares.All;
            }
        }

        private (string Of, HashSet<(int X, int Y)> All) _squares;

        private Dictionary<(int, int), ArenaForms.Look> Layout(int ms)
        {
            if (_last.Layout == null || _last.Form != _form || _last.Ms != ms)
                _last = (_form, ms, _layout(_form, ms));
            return _last.Layout;
        }

        private (ushort G, ushort O, bool Decor) Target((int, int) key, int ms = 0)
        {
            if (_form == null)
            {
                var m = _map0[key];
                return (m.G, m.O, false);
            }
            var look = Layout(ms).TryGetValue(key, out var l) ? l : default;
            return (look.Ground == null ? Ground("Empty") : Ground(look.Ground), Obj(look.Obj), look.Decor);
        }

        // `at` the square becomes (g, o); going to the sky, it cracks from `crackAt`
        private void Schedule((int, int) key, ushort g, ushort o, bool decor, int at, int crackAt, ushort sky)
        {
            var shown = _shown[key];
            if (shown.G == g && shown.O == o)
            {
                // already so, or on its way to it (a moving form asks again every step)
                _shown[key] = (g, o, decor);
                return;
            }
            var falls = g == sky && shown.G != sky;
            var wasO = _pending.TryGetValue(key, out var p) ? p.WasO : shown.O;
            _pending[key] = (at, crackAt, g, o, falls, wasO);
            _shown[key] = (g, o, decor);
        }

        private void Apply(TickTime time, ushort sky, Entity host)
        {
            var world = _world;
            var map = world.Map;
            var data = world.GameServer.Resources.GameData;
            var c = _c;
            var crack = Ground("Crumbling Floor");
            var changed = false;
            foreach (var (key, p) in _pending.ToList())
            {
                var (x, y) = ((int)c.X + key.Item1, (int)c.Y + key.Item2);
                var t = map[x, y];
                if (p.Crack && _now >= p.CrackAt && _now < p.At)
                {
                    if (t.TileId != crack && t.TileId != sky)
                    {
                        t.TileId = crack;
                        t.UpdateCount++;
                        changed = true;
                    }
                    continue;
                }
                if (_now < p.At)
                    continue;
                _pending.Remove(key);
                if (t.TileId != p.G)
                {
                    t.TileId = p.G;
                    t.UpdateCount++;
                    changed = true;
                }
                // an object this form (or the map) put here comes and goes with it; another's stays
                // unless its square falls away
                if (t.ObjType != p.O && (t.ObjType == p.WasO || t.ObjType == 0 || p.G == sky))
                {
                    if (p.O == 0)
                        t.ObjType = 0; // its id stays, so the clients are told it's gone
                    else
                    {
                        t.ObjType = p.O;
                        t.ObjDesc = data.ObjectDescs[p.O];
                        t.ObjId = world.GetNextEntityId();
                    }
                    t.UpdateCount++;
                    changed = true;
                }
            }
            if (changed)
            {
                Version++;
                Floor.Refresh(world);
            }

            // whoever stands where it fell, or (once the form has formed) anywhere cut off from the rest
            // of it, a shard floating off or a corner left behind: thrown onto the nearest ground that
            // is part of it
            var main = MainFloor(sky, crack);
            var settled = _now - _began > _warnMs + _spreadMs + 400;
            foreach (var p in world.Players.Values.ToList())
            {
                var to = Landing(main, settled, (int)p.X, (int)p.Y, sky, crack);
                if (to != null)
                {
                    p.TeleportPosition(time, to.Value, true);
                    if (host != null)
                        Strike.Land(world, host, to.Value, 0.6, _damage, 0xFFFFD04A);
                    continue;
                }
                // their own square stays, but the sky came in on two sides of the corner of it they
                // stand in: the clients let nobody step from there (Player.isValidPosition), so they
                // are set in its middle, from where they can walk on
                if (_shown.ContainsKey(((int)p.X - (int)c.X, (int)p.Y - (int)c.Y)) && Cornered(map, p.X, p.Y, sky))
                    p.TeleportPosition(time, new Position((int)p.X + 0.5f, (int)p.Y + 0.5f), true);
            }
            if (!_moveFoes)
                return;
            foreach (var e in world.Enemies.Values.ToList())
            {
                if (e == host || e.Dead)
                    continue;
                var to = Landing(main, settled, (int)e.X, (int)e.Y, sky, crack);
                if (to != null)
                    e.Move(to.Value.X, to.Value.Y);
            }
        }

        // the clients' Player.isValidPosition for where (x, y) already is: whether the squares beside
        // the quarter of its square it's in (the sky, a FullOccupy object) would stop it there
        internal static bool Cornered(Wmap map, float x, float y, ushort sky)
        {
            bool Full(float fx, float fy)
            {
                var (sx, sy) = ((int)fx, (int)fy);
                if (fx < 0 || fy < 0 || !map.Contains(sx, sy))
                    return true;
                var t = map[sx, sy];
                return t.TileId == sky || t.TileId == 0xFF || t.ObjType != 0 && t.ObjDesc != null && t.ObjDesc.FullOccupy;
            }
            var (xf, yf) = (x - (int)x, y - (int)y);
            if (xf < 0.5f)
                return Full(x - 1, y) || yf < 0.5f && (Full(x, y - 1) || Full(x - 1, y - 1)) || yf > 0.5f && (Full(x, y + 1) || Full(x - 1, y + 1));
            if (xf > 0.5f)
                return Full(x + 1, y) || yf < 0.5f && (Full(x, y - 1) || Full(x + 1, y - 1)) || yf > 0.5f && (Full(x, y + 1) || Full(x + 1, y + 1));
            return yf < 0.5f && Full(x, y - 1) || yf > 0.5f && Full(x, y + 1);
        }

        private static bool Blocked(WmapTile t) =>
            t.ObjType != 0 && t.ObjDesc != null && (t.ObjDesc.FullOccupy || t.ObjDesc.OccupySquare);

        // the ground that can be walked to from the middle as the floor is now (offsets from the
        // middle): not the sky, not a piece only to be looked at, not under a pillar
        public HashSet<(int, int)> MainFloor() => MainFloor(Ground("Empty"), Ground("Crumbling Floor"));

        private HashSet<(int, int)> MainFloor(ushort sky, ushort crack)
        {
            var map = _world.Map;
            var c = _c;
            bool Stands((int, int) k)
            {
                if (!_shown.TryGetValue(k, out var v) || v.Decor && !_pending.ContainsKey(k))
                    return false;
                var t = map[(int)c.X + k.Item1, (int)c.Y + k.Item2];
                return t.TileId != sky && !Blocked(t);
            }
            var main = new HashSet<(int, int)>();
            (int, int)? start = null;
            var bestD = int.MaxValue;
            foreach (var k in _shown.Keys)
            {
                var d = k.Item1 * k.Item1 + k.Item2 * k.Item2;
                if (d < bestD && Stands(k) && map[(int)c.X + k.Item1, (int)c.Y + k.Item2].TileId != crack)
                    (bestD, start) = (d, k);
            }
            if (start == null)
                return main;
            main.Add(start.Value);
            var todo = new Queue<(int, int)>(main);
            while (todo.Count > 0)
            {
                var (x, y) = todo.Dequeue();
                foreach (var q in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (!main.Contains(q) && Stands(q))
                    {
                        main.Add(q);
                        todo.Enqueue(q);
                    }
            }
            return main;
        }

        // for someone at (x, y): if it's sky, or cut off from the main floor once the form has
        // formed, the middle of the nearest square of the main floor that stays
        private Position? Landing(HashSet<(int, int)> main, bool settled, int x, int y, ushort sky, ushort crack)
        {
            var map = _world.Map;
            var c = _c;
            var key = (x - (int)c.X, y - (int)c.Y);
            if (!_shown.ContainsKey(key) || !map.Contains(x, y))
                return null;
            if (map[x, y].TileId != sky && (!settled || main.Contains(key) || main.Count == 0))
                return null;
            (int, int)? best = null;
            var bestD = double.MaxValue;
            foreach (var k in main)
            {
                if (_pending.ContainsKey(k) || map[(int)c.X + k.Item1, (int)c.Y + k.Item2].TileId == crack)
                    continue;
                var d = (k.Item1 - key.Item1) * (k.Item1 - key.Item1) + (k.Item2 - key.Item2) * (k.Item2 - key.Item2);
                if (d < bestD)
                    (bestD, best) = (d, k);
            }
            return best == null ? null : new Position((int)c.X + best.Value.Item1 + 0.5f, (int)c.Y + best.Value.Item2 + 0.5f);
        }

        // the floor as the map had it, at once
        public void Restore()
        {
            var map = _world.Map;
            if (map == null)
                return;
            var data = _world.GameServer.Resources.GameData;
            var c = _c;
            foreach (var ((dx, dy), (g, o)) in _map0)
            {
                var t = map[(int)c.X + dx, (int)c.Y + dy];
                if (t.TileId == g && t.ObjType == o)
                    continue;
                t.TileId = g;
                if (t.ObjType != o)
                {
                    t.ObjType = o;
                    if (o != 0)
                    {
                        t.ObjDesc = data.ObjectDescs[o];
                        t.ObjId = _world.GetNextEntityId();
                    }
                }
                t.UpdateCount++;
            }
            _pending.Clear();
            _form = null;
            Version++;
            Floor.Refresh(_world);
        }
    }
}
