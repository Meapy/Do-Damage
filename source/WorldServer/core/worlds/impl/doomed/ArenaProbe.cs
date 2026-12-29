using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;

namespace WorldServer.core.worlds.impl.doomed
{
    // /arenatest probe: each boss in turn, in an Arena that hasn't started, struck for a share of its
    // health every half second (as players would, so invulnerable phases hold) with everything it
    // spawned, until they're all dead or the time runs out. What happened goes to the admin and the
    // log: how long it took, its longest untouchable stretch, the most monsters at once, and what was
    // left, out of the ring, or still standing.
    public sealed class ArenaProbe
    {
        private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();
        private readonly DoomedBattleArena _arena;
        private readonly Player _admin;
        private readonly List<string> _bosses;
        private readonly int _limitMs;
        private int _index = -1;
        private int _elapsed, _strikeIn, _invulnMs, _invulnMax, _peak, _wait;
        private Entity _boss;
        private int _bossMax;
        private readonly List<string> _results = new List<string>();
        // what was seen outside the ring at any moment of this boss's fight
        private readonly HashSet<string> _wentOut = new HashSet<string>();
        public bool Done { get; private set; }

        // a hit for this share of a monster's max health every half second: 20 s for one without tricks
        private const double Share = 0.025;

        public ArenaProbe(DoomedBattleArena arena, Player admin, List<string> bosses, int seconds)
        {
            _arena = arena;
            _admin = admin;
            _bosses = bosses;
            _limitMs = Math.Max(10, seconds) * 1000;
        }

        private void Report(string line)
        {
            Log.Info("ArenaProbe: " + line);
            _results.Add(line);
            _admin.SendInfo(line);
        }

        public void Tick(ref TickTime time)
        {
            if (Done)
                return;
            if (_admin.World != _arena)
            {
                Done = true;
                Log.Info("ArenaProbe: stopped, the admin left.");
                return;
            }
            var dt = time.ElapsedMsDelta;
            if (_index < 0 || _boss == null)
            {
                // between bosses: the ring cleared, then the next
                _wait -= dt;
                if (_wait > 0)
                    return;
                foreach (var e in _arena.ProbeHostiles.ToList())
                    _arena.LeaveWorld(e);
                _index++;
                if (_index >= _bosses.Count)
                {
                    Done = true;
                    Report($"Probe done: {_bosses.Count} bosses.");
                    return;
                }
                var (mx, my) = _arena.Middle;
                _admin.TeleportPosition(time, mx, my + 2, true);
                _boss = _arena.SpawnForProbe(_bosses[_index]);
                if (_boss == null)
                {
                    Report($"{_bosses[_index]} | NO OBJECT");
                    _wait = 500;
                    return;
                }
                _bossMax = (_boss as Enemy)?.MaxHealth ?? 0;
                (_elapsed, _strikeIn, _invulnMs, _invulnMax, _peak) = (0, 500, 0, 0, 1);
                _wentOut.Clear();
                return;
            }

            _elapsed += dt;
            var hostiles = _arena.ProbeHostiles.ToList();
            _peak = Math.Max(_peak, hostiles.Count);
            var boss = _boss as Enemy;
            if (boss != null && !boss.Dead && boss.World == _arena)
            {
                _bossMax = Math.Max(_bossMax, boss.MaxHealth);
                var untouchable = boss.HasConditionEffect(ConditionEffectIndex.Invulnerable) || boss.HasConditionEffect(ConditionEffectIndex.Invincible)
                    || boss.HasConditionEffect(ConditionEffectIndex.Stasis) || boss.HasConditionEffect(ConditionEffectIndex.Paused);
                _invulnMs = untouchable ? _invulnMs + dt : 0;
                _invulnMax = Math.Max(_invulnMax, _invulnMs);
            }
            _strikeIn -= dt;
            if (_strikeIn <= 0)
            {
                _strikeIn += 500;
                foreach (var e in hostiles)
                    if (!e.Dead && e.MaxHealth > 0)
                        e.Damage(_admin, ref time, Math.Max(10, (int)(e.MaxHealth * Share)), true);
            }
            var outside = hostiles.Where(_arena.ProbeOutOfBounds).Select(e => e.ObjectDesc.IdName).Distinct().ToList();
            _wentOut.UnionWith(outside);
            var wentOut = _wentOut.Count > 0 ? " | went out: " + string.Join(", ", _wentOut) : "";
            if (hostiles.Count == 0)
            {
                Report($"{_bosses[_index]} | cleared in {_elapsed / 1000.0:0.0} s | hp {_bossMax} | untouchable up to {_invulnMax / 1000.0:0.0} s | peak {_peak}{wentOut}");
                _boss = null;
                _wait = 1500;
            }
            else if (_elapsed >= _limitMs)
            {
                var left = string.Join(", ", hostiles.GroupBy(e => e.ObjectDesc.IdName).Select(g =>
                {
                    var e = g.First();
                    var flags = (e.HasConditionEffect(ConditionEffectIndex.Invulnerable) ? " inv" : "") + (e.HasConditionEffect(ConditionEffectIndex.Invincible) ? " invc" : "")
                        + (e.HasConditionEffect(ConditionEffectIndex.Stasis) ? " stasis" : "") + (_arena.ProbeOutOfBounds(e) ? " OUT" : "");
                    return $"{g.Key} x{g.Count()} ({e.Health}/{e.MaxHealth}{flags})";
                }));
                Report($"{_bosses[_index]} | TIMEOUT {_limitMs / 1000} s | hp {_bossMax} | untouchable up to {_invulnMax / 1000.0:0.0} s | peak {_peak} | left: {left}" + (outside.Count > 0 ? " | out: " + string.Join(", ", outside) : "") + wentOut);
                _boss = null;
                _wait = 1500;
            }
        }
    }
}
