using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;

namespace WorldServer.core.worlds.impl.doomed
{
    // The Arena's lava (the moat's Crystal Lava, which fills whatever a stage leaves, and the
    // stages' seams, rivers and grates: ground that hurts, the deep water aside) burns its monsters as it burns players, and they keep off it: one on firm ground won't
    // walk into it (MonsterShuns, Entity.ValidateAndMove), and one caught in it (the floor shifted
    // under it, it was knocked or teleported there) makes for the nearest floor while it burns.
    // Lava is never a wall to hide behind, though: one held at its edge LavaPatienceMs on end
    // crosses anyway, burning as it goes.
    // Bosses, Empowered bosses and monsters made for hurting ground (ProtectFromGroundDamage) are
    // left alone: their fights are built round the floor as it is.
    // The four corner towers (their floor and the lava round it) and any other floor lava cuts off
    // from the middle (on most stages, the gateways' ends) are no refuge: no monster goes in, bosses
    // too, and one that lands there (a toss, a teleport) makes for the ring's floor. Only a player
    // standing there lets them follow.
    public sealed partial class DoomedBattleArena
    {
        // how often the lava burns, and how much of a monster's health each time (ignoring defense)
        public const int LavaTickMs = 500;
        public const double LavaBurn = 0.04;
        // how fast a monster caught in the lava makes for the floor, tiles a second
        public const float LavaEscapeSpeed = 4f;

        // how long a monster is held at the lava's edge before it crosses, and how long it has to
        public const int LavaPatienceMs = 2000;
        public const int LavaCrossMs = 2500;

        private int _lavaMs;
        // the monsters being held back (since, last held), and those crossing (until)
        private readonly Dictionary<Enemy, (long First, long Last)> _lavaHeld = new Dictionary<Enemy, (long, long)>();
        private readonly Dictionary<Enemy, long> _lavaCrossing = new Dictionary<Enemy, long>();

        private long LavaNow => _time.TotalElapsedMs;

        // how near a player in a nook must be for monsters to be let into it
        private const float NookReach = 15;
        // how far round the floor the map itself cuts off (the towers') its lava is the nook's too
        private const int NookLava = 3;
        private readonly HashSet<IntPoint> _towers = new HashSet<IntPoint>();

        // the squares of `inside` walked to from the middle without crossing lava
        public static HashSet<IntPoint> Joined(IntPoint middle, HashSet<IntPoint> inside, Func<IntPoint, bool> burns)
        {
            var joined = new HashSet<IntPoint> { middle };
            var todo = new Queue<IntPoint>(joined);
            while (todo.Count > 0)
            {
                var p = todo.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = new IntPoint(p.X + dx, p.Y + dy);
                    if (inside.Contains(n) && !burns(n) && joined.Add(n))
                        todo.Enqueue(n);
                }
            }
            return joined;
        }

        // firm ground inside the ring that lava cuts off from the middle
        private bool CutOff(float x, float y)
        {
            var p = new IntPoint((int)x, (int)y);
            return _inside.Contains(p) && !_ground.Contains(p) && !IsLava(x, y);
        }

        // the corner towers, from the floor as the map has it (FindGates): what's cut off, and the
        // lava round it
        private void FindTowers()
        {
            foreach (var p in _inside.Where(p => CutOff(p.X, p.Y)))
                for (var dy = -NookLava; dy <= NookLava; dy++)
                    for (var dx = -NookLava; dx <= NookLava; dx++)
                    {
                        var q = new IntPoint(p.X + dx, p.Y + dy);
                        if (dx * dx + dy * dy <= NookLava * NookLava && _inside.Contains(q) && !_ground.Contains(q))
                            _towers.Add(q);
                    }
        }

        private bool Nook(float x, float y) => _towers.Contains(new IntPoint((int)x, (int)y)) || CutOff(x, y);

        // a nook with no player in it near: a monster there is out of the fight
        private bool Stranded(float x, float y) =>
            Nook(x, y) && !Players.Values.Any(p => p.DistTo(x, y) <= NookReach && Nook(p.X, p.Y));

        private bool Crossing(Enemy e) => _lavaCrossing.TryGetValue(e, out var until) && until > LavaNow;

        public static bool LavaProof(Enemy e) =>
            e.ObjectDesc.HealthBarBoss || e.ObjectDesc.Quest || e.ObjectDesc.ProtectFromGroundDamage || e.Empowered != null;

        // ground that hurts and isn't the stages' deep water (which stings, but is waded, as before),
        // as the floor is now (a stage shifting in changes it square by square). Not "Sink": the
        // moat's Crystal Lava sinks you too, and it's most of the lava there is.
        public static bool Burns(Shared.resources.TileDesc desc) => desc.Damaging && desc.ObjectId != ArenaStages.Tide;

        private bool IsLava(float x, float y)
        {
            var (ix, iy) = ((int)x, (int)y);
            return Map.Contains(ix, iy)
                && GameServer.Resources.GameData.Tiles.TryGetValue(Map[ix, iy].TileId, out var desc)
                && Burns(desc);
        }

        public override bool MonsterShuns(Enemy e, float x, float y) =>
            _closed && (!LavaProof(e) && !Crossing(e) && IsLava(x, y) || Stranded(x, y));

        public override void MonsterHeldBack(Enemy e)
        {
            // crossing already: it's a nook that held it, which no waiting opens
            if (Crossing(e))
                return;
            var now = LavaNow;
            var first = _lavaHeld.TryGetValue(e, out var held) && now - held.Last <= 400 ? held.First : now;
            if (now - first >= LavaPatienceMs)
            {
                _lavaHeld.Remove(e);
                _lavaCrossing[e] = now + LavaCrossMs;
            }
            else
                _lavaHeld[e] = (first, now);
        }

        // the burn, every LavaTickMs, credited to the nearest player (a monster the lava finishes
        // drops its loot as one they killed), and the way out, every tick
        private void TickLava(ref TickTime time)
        {
            _lavaMs += time.ElapsedMsDelta;
            var burn = _lavaMs >= LavaTickMs;
            if (burn)
                _lavaMs = Math.Min(_lavaMs - LavaTickMs, LavaTickMs);
            var step = LavaEscapeSpeed * time.ElapsedMsDelta / 1000f;
            var now = LavaNow;
            foreach (var e in _lavaHeld.Where(h => h.Key.Dead || now - h.Value.Last > 1000).Select(h => h.Key).ToList())
                _lavaHeld.Remove(e);
            foreach (var e in _lavaCrossing.Where(c => c.Key.Dead || c.Value <= now).Select(c => c.Key).ToList())
                _lavaCrossing.Remove(e);
            foreach (var e in Hostiles.ToList())
            {
                var burning = !LavaProof(e) && IsLava(e.X, e.Y);
                var stranded = Stranded(e.X, e.Y);
                if (!burning && !stranded)
                    continue;
                // one crossing on purpose goes its own way
                if ((stranded || !Crossing(e)) && !e.HasConditionEffect(ConditionEffectIndex.Paralyzed) && !e.HasConditionEffect(ConditionEffectIndex.Stasis))
                {
                    var to = _floor.Where(f => !IsLava(f.X, f.Y))
                        .DefaultIfEmpty(_middle)
                        .MinBy(f => (f.X + 0.5f - e.X) * (f.X + 0.5f - e.X) + (f.Y + 0.5f - e.Y) * (f.Y + 0.5f - e.Y));
                    var (dx, dy) = (to.X + 0.5f - e.X, to.Y + 0.5f - e.Y);
                    var dist = MathF.Sqrt(dx * dx + dy * dy);
                    if (dist > 0.01f)
                    {
                        var k = Math.Min(1f, step / dist);
                        e.ValidateAndMove(e.X + dx * k, e.Y + dy * k);
                    }
                }
                if (!burn || !burning)
                    continue;
                var from = Players.Values.MinBy(p => (p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y));
                if (from != null)
                    e.Damage(from, ref time, Math.Max(1, (int)(e.MaxHealth * LavaBurn)), true);
            }
        }
    }
}
