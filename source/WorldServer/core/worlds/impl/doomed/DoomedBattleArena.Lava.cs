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

        public override bool MonsterShuns(Enemy e, float x, float y) => _closed && !LavaProof(e) && !Crossing(e) && IsLava(x, y);

        public override void MonsterHeldBack(Enemy e)
        {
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
            foreach (var e in Hostiles.Where(e => !LavaProof(e) && IsLava(e.X, e.Y)).ToList())
            {
                // one crossing on purpose goes its own way
                if (!Crossing(e) && !e.HasConditionEffect(ConditionEffectIndex.Paralyzed) && !e.HasConditionEffect(ConditionEffectIndex.Stasis))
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
                if (!burn)
                    continue;
                var from = Players.Values.MinBy(p => (p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y));
                if (from != null)
                    e.Damage(from, ref time, Math.Max(1, (int)(e.MaxHealth * LavaBurn)), true);
            }
        }
    }
}
