using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // The Lair of Draconis's fights as tables: each dragon's phases, volleys, moves and minion spawns are data
    // (BehaviorDb.LairOfDraconis*.cs). A volley's If picks the order's variants: the dragon killed second adds its shots to
    // every later dragon, the third changes the later minions' shots (DraconisWorld.Order.cs). Angles: east 0, south 90;
    // times in ms.

    internal enum LodAim
    {
        Aimed,      // at the nearest player, plus Angle
        Fixed,      // Angle
        Turn,       // Angle, then Turn more each volley (a spiral)
        Heading,    // the host's walking direction, plus Angle
        Random      // a random multiple of Turn, plus Angle
    }

    internal sealed class LodVolley
    {
        public int Id, Count = 1;
        public double Gap;
        public int PeriodMs = 1000;
        public int FromMs, ToMs = int.MaxValue;  // inside the phase's clock, or its cycle when CycleMs > 0
        public int CycleMs;
        public LodAim Aim = LodAim.Aimed;
        public double Angle, Turn;
        public double[] Also;                    // the same volley again at these offsets from its middle (+180, +-90)
        public Func<DraconisWorld, bool> If;    // the order's variant; null always
        public double Range = 15;                // a player this near, or no shot (aimed ones)
    }

    internal enum LodMove
    {
        Stay,          // where it is
        Home,          // to its room's middle at Speed
        Circle,        // round its room's middle at Radius, Speed tiles a second (negative: the other way)
        Follow,        // after the nearest player at Speed
        CirclePlayer,  // round the nearest player at Radius, Speed degrees a second
        Charge,        // straight at where the nearest player stood as the step began, at Speed
        Dash           // straight on toward where the nearest player stood as the step began and past it, at Speed, kept within
                       // Radius of the room's middle on each axis
    }

    internal sealed class LodMoveStep
    {
        public int FromMs, ToMs = int.MaxValue, CycleMs;
        public LodMove Move;
        public double Radius, Speed;
        public bool Vanish;                     // size 0 through the step (Feargus's circling)
    }

    /// <summary>A style and/or size the host takes AtMs into its phase (or each cycle): such as Feargus's smoke. The engine
    /// puts the plain look back when the phase ends.</summary>
    internal sealed class LodStyleStep
    {
        public int AtMs, CycleMs;
        public string Style;                    // null: unchanged
        public int Size = -1;                   // -1: unchanged
    }

    internal sealed class LodCondWindow
    {
        public int FromMs, ToMs, CycleMs;
        public ConditionEffectIndex Effect = ConditionEffectIndex.Invulnerable;
    }

    internal sealed class LodSpawnStep
    {
        public string Name;
        public int FromMs, PeriodMs, ToMs = int.MaxValue, CycleMs;
        public int Count = 1;
        public float[] At;                      // dx,dy pairs from the room's middle (the Altar for the Wyvern); null the host's spot
        public int LandMs;   // thrown: it lands this long after the throw
        public Func<DraconisWorld, bool> If;
    }

    internal sealed class LodPhase
    {
        public string Name;
        public double StartBelow = -1;          // the HP share that ends the phase before and starts this one
        public bool StartOnClear;               // starts when none of ClearOf is left in the world
        public string[] ClearOf;
        public int ClearFromMs;                 // counted only from this far into the phase before (what it waits on may land late)
        public int ClearDelayMs;                // and starts this long after the last is gone
        public int StartAfterMs = -1;           // starts this long into the phase before
        public Func<DraconisWorld, bool> StartWhen; // starts once the world says so
        public double SetHp = -1;               // the HP share it is set to on entry
        public int InvulnerableMs, InvincibleMs;// from entry
        public bool Invincible, Invulnerable;   // the whole phase
        public string Say;                      // a line SayMs into the phase, in the host's name
        public int SayMs;
        public string[] RemoveOnEntry;          // minions removed as it starts
        public int RemoveAfterMs;
        public readonly List<LodVolley> Volleys = new List<LodVolley>();
        public readonly List<LodMoveStep> Moves = new List<LodMoveStep>();
        public readonly List<LodCondWindow> Windows = new List<LodCondWindow>();
        public readonly List<LodSpawnStep> Spawns = new List<LodSpawnStep>();
        public readonly List<LodStyleStep> Styles = new List<LodStyleStep>();
        public Action<Enemy, DraconisWorld> OnEntry;
    }

    internal sealed class LodFightDef
    {
        public LodDragon Kind;
        public double WakeBelow = 0.95;         // dormant and Armored until hit under this share
        public int WakeInvulnerableMs = 8000;
        public int OpeningMs = 1410;            // its opening line after the wake
        public double DeathBelow = 0.05;        // the death line, then Invincible at DeathHp, gone GoneMs later
        public double DeathHp = 1;
        public int GoneMs = 2000;
        public bool Dormant = true;             // false: woken at birth (the Wyvern)
        public bool Wyvern;                     // the Wyvern: after its line DeathInvulnerableMs, DeathInvincibleMs, then the players kill it
        public int DeathInvulnerableMs, DeathInvincibleMs;
        public string DeathLine;                // the Wyvern's; a dragon's is DraconisWorld's
        public double Reach;                    // the fight's own volleys reach at least this far (a dragon: its whole room, LodFight.RoomReach)
        public readonly List<LodPhase> Phases = new List<LodPhase>();
    }

    /// <summary>A dragon's whole fight from its table: dormant and Armored until hit, the wake, the phases with their volleys, moves,
    /// conditions and spawns, and the death that leaves the Death Statue (DraconisWorld.DragonDown). The host never dies of damage
    /// (HpFloor 1): its death is the table's.</summary>
    internal class LodFight : Behavior
    {
        private readonly LodFightDef def;

        /// <summary>The host's StateStorage key holding where its fight stands: dormant, a phase's name (or p0..), dying (/lodinfo).</summary>
        internal const string PhaseKey = "LodPhase";

        /// <summary>How far a fight looks for its player: every room is 33 x 33 (45.3 tiles corner to corner), and a dragon
        /// fights a player anywhere in it.</summary>
        internal const double RoomReach = 46;

        public LodFight(LodFightDef def)
        {
            this.def = def;
        }

        internal sealed class Run
        {
            public int Phase = -2;              // -2 dormant, -1 woken (before the first phase's clock), 0.. phases
            public double Clock, Woke = -1, Dying = -1;
            public bool Spoke;
            public readonly Dictionary<object, long> Slots = new Dictionary<object, long>();
            public readonly Dictionary<object, int> Turns = new Dictionary<object, int>();
            public float AimX, AimY, LastX, LastY;
            public double Heading;
            public object MoveStep;
            public double OrbitAngle = double.NaN;
            public bool Vanished;
            public bool Styled;                 // a style step has changed the look this phase
            public double DashX, DashY;         // a Dash's direction
            public double ClearedAt = -1;
            public bool Said;
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            var r = state as Run;
            if (r == null)
            {
                r = new Run { LastX = host.X, LastY = host.Y };
                state = r;
                e.HpFloor = 1;
                host.StateStorage[PhaseKey] = "dormant";
                if (def.Dormant) host.SetCondition(ConditionEffectIndex.Armored, true);
            }
            int dt = time.ElapsedMsDelta;
            double dx = host.X - r.LastX, dy = host.Y - r.LastY;
            if (dx * dx + dy * dy > 0.0001) r.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
            r.LastX = host.X;
            r.LastY = host.Y;

            if (r.Dying >= 0)
            {
                r.Dying += dt;
                if (def.Wyvern)
                {
                    // Invulnerable, then Invincible, then hittable to its death (the three Wyvern kills)
                    bool inv = r.Dying < def.DeathInvulnerableMs;
                    bool vinc = !inv && r.Dying < def.DeathInvulnerableMs + def.DeathInvincibleMs;
                    host.SetCondition(ConditionEffectIndex.Invulnerable, inv);
                    host.SetCondition(ConditionEffectIndex.Invincible, vinc);
                    // hittable again: the next hit ends it
                    if (!inv && !vinc) e.HpFloor = 0;
                }
                else if (r.Dying >= def.GoneMs) w.DragonDown(e, time);
                return;
            }
            if (r.Phase == -2)
            {
                if (def.Dormant && e.Health > e.MaxHealth * def.WakeBelow) return;
                r.Phase = -1;
                r.Woke = 0;
                host.SetCondition(ConditionEffectIndex.Armored, false);
                e.Health = e.MaxHealth;
                Timed(host, ConditionEffectIndex.Invulnerable, def.WakeInvulnerableMs);
                if (!def.Wyvern) w.DragonWoke(e);
                Enter(e, w, r, 0, time);
                return;
            }
            r.Woke += dt;
            if (!r.Spoke && r.Woke >= def.OpeningMs)
            {
                r.Spoke = true;
                if (!def.Wyvern) w.Opening(e, def.Kind);
            }
            if (e.Health <= Math.Max(1, e.MaxHealth * def.DeathBelow))
            {
                r.Dying = 0;
                host.StateStorage[PhaseKey] = "dying";
                if (r.Phase >= 0) foreach (var win in def.Phases[r.Phase].Windows) e.SetCondition(win.Effect, false);
                if (def.Wyvern)
                {
                    w.Say(host, DraconisWorld.NameOf(host), def.DeathLine);
                    w.WyvernDying(e);
                }
                else
                {
                    w.DeathLine(e, def.Kind);
                    host.SetCondition(ConditionEffectIndex.Invulnerable, false);
                    host.SetCondition(ConditionEffectIndex.Armored, false);
                    host.SetCondition(ConditionEffectIndex.Invincible, true);
                    e.Health = (int)Math.Round(e.MaxHealth * def.DeathHp);
                }
                Unvanish(host, r);
                Unstyle(e, r, time);
                if (def.Wyvern) w.ToAltar(e);
                return;
            }
            var phase = def.Phases[r.Phase];
            r.Clock += dt;
            // the next phase's start
            if (r.Phase + 1 < def.Phases.Count)
            {
                var next = def.Phases[r.Phase + 1];
                bool cleared = next.StartOnClear && r.Clock >= next.ClearFromMs && next.ClearOf.All(n => w.Count(n) == 0);
                if (!cleared) r.ClearedAt = -1;
                else if (r.ClearedAt < 0) r.ClearedAt = r.Clock;
                bool go = next.StartBelow >= 0 && e.Health <= e.MaxHealth * next.StartBelow
                          || next.StartAfterMs >= 0 && r.Clock >= next.StartAfterMs
                          || next.StartWhen != null && next.StartWhen(w)
                          || cleared && r.Clock - r.ClearedAt >= next.ClearDelayMs;
                if (go)
                {
                    Enter(e, w, r, r.Phase + 1, time);
                    return;
                }
            }
            Step(e, w, r, phase, time);
        }

        private static void Timed(Entity host, ConditionEffectIndex effect, int ms)
        {
            if (ms <= 0) return;
            host.ApplyConditionEffect(new ConditionEffect(effect, ms));
        }

        private void Enter(Enemy e, DraconisWorld w, Run r, int index, TickTime time)
        {
            var phase = def.Phases[index];
            if (r.Phase >= 0)
            {
                var old = def.Phases[r.Phase];
                if (old.Invincible) e.SetCondition(ConditionEffectIndex.Invincible, false);
                if (old.Invulnerable) e.SetCondition(ConditionEffectIndex.Invulnerable, false);
                foreach (var win in old.Windows) e.SetCondition(win.Effect, false);
            }
            r.Phase = index;
            e.StateStorage[PhaseKey] = phase.Name ?? "p" + index;
            r.Clock = 0;
            r.ClearedAt = -1;
            r.Said = false;
            r.Slots.Clear();
            r.MoveStep = null;
            Unvanish(e, r);
            Unstyle(e, r, time);
            if (phase.SetHp >= 0)
            {
                e.Health = (int)Math.Round(e.MaxHealth * phase.SetHp);
            }
            if (phase.Invincible) e.SetCondition(ConditionEffectIndex.Invincible, true);
            if (phase.Invulnerable) e.SetCondition(ConditionEffectIndex.Invulnerable, true);
            Timed(e, ConditionEffectIndex.Invulnerable, phase.InvulnerableMs);
            Timed(e, ConditionEffectIndex.Invincible, phase.InvincibleMs);
            if (phase.RemoveOnEntry != null)
            {
                if (phase.RemoveAfterMs <= 0) w.RemoveAll(phase.RemoveOnEntry);
                else w.Later(phase.RemoveAfterMs, () => w.RemoveAll(phase.RemoveOnEntry));
            }
            if (phase.OnEntry != null) phase.OnEntry(e, w);
        }

        private static bool In(int fromMs, int toMs, int cycleMs, double clock, out double local)
        {
            local = cycleMs > 0 ? clock % cycleMs : clock;
            return local >= fromMs && local < toMs;
        }

        private void Step(Enemy e, DraconisWorld w, Run r, LodPhase phase, TickTime time)
        {
            double local;
            if (phase.Say != null && !r.Said && r.Clock >= phase.SayMs)
            {
                r.Said = true;
                w.Say(e, DraconisWorld.NameOf(e), phase.Say);
            }
            // conditions in windows
            foreach (var win in phase.Windows)
                e.SetCondition(win.Effect, In(win.FromMs, win.ToMs, win.CycleMs, r.Clock, out local));
            // moves
            LodMoveStep move = null;
            foreach (var m in phase.Moves)
                if (In(m.FromMs, m.ToMs, m.CycleMs, r.Clock, out local)) { move = m; break; }
            Move(e, w, r, move, time);
            // styles and sizes, after the move so a step's size wins over Unvanish's
            foreach (var st in phase.Styles)
            {
                long cycle = st.CycleMs > 0 ? (long)(r.Clock / st.CycleMs) : 0;
                double at = st.CycleMs > 0 ? r.Clock % st.CycleMs : r.Clock;
                long done;
                if (at < st.AtMs || r.Slots.TryGetValue(st, out done) && done == cycle) continue;
                r.Slots[st] = cycle;
                r.Styled = true;
                if (st.Style != null) e.Look(st.Style);
                if (st.Size >= 0 && e.Size != st.Size)
                {
                    e.Size = st.Size;
                }
            }
            // spawns
            foreach (var s in phase.Spawns)
            {
                if (s.If != null && !s.If(w)) continue;
                if (!In(s.FromMs, s.ToMs, s.CycleMs, r.Clock, out local)) continue;
                long slot = s.PeriodMs > 0 ? (long)((local - s.FromMs) / s.PeriodMs) : 0;
                if (s.CycleMs > 0) slot += (long)(r.Clock / s.CycleMs) * 100000;
                long last;
                if (r.Slots.TryGetValue(s, out last) && last == slot) continue;
                r.Slots[s] = slot;
                for (int i = 0; i < s.Count; i++)
                {
                    float x = e.X, y = e.Y;
                    float cx = def.Wyvern ? DraconisWorld.AltarX : DraconisWorld.DragonOf(def.Kind).RoomX;
                    float cy = def.Wyvern ? DraconisWorld.AltarY : DraconisWorld.DragonOf(def.Kind).RoomY;
                    if (s.At != null && s.At.Length >= 2 * (i + 1))
                    {
                        x = cx + s.At[2 * i];
                        y = cy + s.At[2 * i + 1];
                    }
                    string name = s.Name;
                    if (s.LandMs > 0) w.Later(s.LandMs, () => w.Add(name, x, y));
                    else w.Add(name, x, y);
                }
            }
            if (r.Vanished) return;
            // volleys
            foreach (var v in phase.Volleys)
                Volley(e, w, r, v, r.Clock, time, def.Reach);
        }

        internal static void Volley(Entity host, DraconisWorld w, Run r, LodVolley v, double clock, TickTime time, double reach = 0)
        {
            if (v.If != null && !v.If(w)) return;
            double local;
            if (!In(v.FromMs, v.ToMs, v.CycleMs, clock, out local)) return;
            // the Elder lair's attack a third more often
            int period = Math.Max(1, w.Elder ? v.PeriodMs / 4 * 3 : v.PeriodMs);
            long slot = (long)((local - v.FromMs) / period);
            if (v.CycleMs > 0) slot += (long)(clock / v.CycleMs) * 100000;
            long last;
            if (r.Slots.TryGetValue(v, out last) && last == slot) return;
            r.Slots[v] = slot;
            var p = host.GetNearestEntity(Math.Max(v.Range, reach), null) as Player;
            if (p == null) return;
            double angle;
            int turn;
            switch (v.Aim)
            {
                case LodAim.Fixed: angle = v.Angle; break;
                case LodAim.Turn:
                    r.Turns.TryGetValue(v, out turn);
                    angle = v.Angle + v.Turn * turn;
                    r.Turns[v] = turn + 1;
                    break;
                case LodAim.Heading: angle = r.Heading + v.Angle; break;
                case LodAim.Random: angle = v.Angle + v.Turn * Random.Next(Math.Max(1, (int)Math.Round(360 / Math.Max(1, v.Turn)))); break;
                default: angle = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + v.Angle; break;
            }
            LodShot.Fire(host, v.Id, host.X, host.Y, angle, v.Count, v.Gap);
            if (v.Also != null)
                foreach (var o in v.Also)
                    LodShot.Fire(host, v.Id, host.X, host.Y, angle + o, v.Count, v.Gap);
        }

        private static void Unvanish(Entity host, Run r)
        {
            if (!r.Vanished) return;
            r.Vanished = false;
            host.Size = 180;
        }

        // the plain look back after a phase's style steps (its end, or the death mid-step)
        private static void Unstyle(Enemy e, Run r, TickTime time)
        {
            if (!r.Styled) return;
            r.Styled = false;
            e.Look("");
            if (e.Size != 180)
            {
                e.Size = 180;
            }
        }

        private void Move(Enemy e, DraconisWorld w, Run r, LodMoveStep m, TickTime time)
        {
            if (!ReferenceEquals(r.MoveStep, m))
            {
                r.MoveStep = m;
                r.OrbitAngle = double.NaN;
                var near = e.GetNearestEntity(RoomReach, null) as Player;
                r.AimX = near != null ? near.X : e.X;
                r.AimY = near != null ? near.Y : e.Y;
                double dash = near != null ? Math.Atan2(near.Y - e.Y, near.X - e.X) : r.Heading * Math.PI / 180;
                r.DashX = Math.Cos(dash);
                r.DashY = Math.Sin(dash);
                if (m != null && m.Vanish && !r.Vanished)
                {
                    r.Vanished = true;
                    e.Size = 0;
                }
                else if ((m == null || !m.Vanish) && r.Vanished) Unvanish(e, r);
            }
            if (m == null || m.Move == LodMove.Stay || e.HasConditionEffect(ConditionEffectIndex.Paralyzed)) return;
            float roomX = def.Wyvern ? DraconisWorld.AltarX : DraconisWorld.DragonOf(def.Kind).RoomX;
            float roomY = def.Wyvern ? DraconisWorld.AltarY : DraconisWorld.DragonOf(def.Kind).RoomY;
            double step = Math.Abs(m.Speed) * time.ElapsedMsDelta / 1000.0;
            var p = e.GetNearestEntity(RoomReach, null) as Player;
            switch (m.Move)
            {
                case LodMove.Home: Toward(e, roomX, roomY, step); break;
                case LodMove.Charge: Toward(e, r.AimX, r.AimY, step); break;
                case LodMove.Dash:
                {
                    double x = e.X + r.DashX * step, y = e.Y + r.DashY * step;
                    if (m.Radius > 0)
                    {
                        x = Math.Max(roomX - m.Radius, Math.Min(roomX + m.Radius, x));
                        y = Math.Max(roomY - m.Radius, Math.Min(roomY + m.Radius, y));
                    }
                    e.Move((float)x, (float)y);
                    break;
                }
                case LodMove.Follow: if (p != null) Toward(e, p.X, p.Y, step); break;
                case LodMove.Circle:
                {
                    if (double.IsNaN(r.OrbitAngle)) r.OrbitAngle = Math.Atan2(e.Y - roomY, e.X - roomX);
                    r.OrbitAngle += Math.Sign(m.Speed) * step / Math.Max(0.5, m.Radius);
                    Toward(e, roomX + (float)(Math.Cos(r.OrbitAngle) * m.Radius), roomY + (float)(Math.Sin(r.OrbitAngle) * m.Radius),
                        Math.Max(step * 2, 0.5));
                    break;
                }
                case LodMove.CirclePlayer:
                {
                    if (p == null) break;
                    if (double.IsNaN(r.OrbitAngle)) r.OrbitAngle = Math.Atan2(e.Y - p.Y, e.X - p.X);
                    r.OrbitAngle += m.Speed * Math.PI / 180 * time.ElapsedMsDelta / 1000.0;
                    e.Move(p.X + (float)(Math.Cos(r.OrbitAngle) * m.Radius), p.Y + (float)(Math.Sin(r.OrbitAngle) * m.Radius));
                    break;
                }
            }
        }

        internal static void Toward(Entity e, float x, float y, double step)
        {
            double dx = x - e.X, dy = y - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01) return;
            double k = Math.Min(1, step / len);
            e.Move(e.X + (float)(dx * k), e.Y + (float)(dy * k));
        }
    }

    /// <summary>A minion's or helper's volleys from a table (the order's variants by each volley's If), its clock from its birth.</summary>
    internal class LodShots : Behavior
    {
        private readonly LodVolley[] volleys;

        public LodShots(params LodVolley[] volleys)
        {
            this.volleys = volleys;
        }

        private sealed class Clock { public double Ms; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var w = host.World as DraconisWorld;
            if (w == null) return;
            var c = state as Clock ?? new Clock();
            state = c;
            double dx = host.X - c.Run.LastX, dy = host.Y - c.Run.LastY;
            if (dx * dx + dy * dy > 0.0001) c.Run.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
            c.Run.LastX = host.X;
            c.Run.LastY = host.Y;
            c.Ms += time.ElapsedMsDelta;
            if (host.HasConditionEffect(ConditionEffectIndex.Stunned)) return;
            foreach (var v in volleys) LodFight.Volley(host, w, c.Run, v, c.Ms, time);
        }
    }

    /// <summary>A dragon statue in the Altar's hall: it never dies (HpFloor 1); hit to its last point while the Altar lets
    /// the players choose, it picks its dragon (DraconisWorld.Choose).</summary>
    internal class LodStatue : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.World as DraconisWorld;
            if (e == null || w == null) return;
            e.HpFloor = 1;
            if (e.Health <= 1) w.StatueBroken(e);
        }
    }

    /// <summary>A fight's shots, flashes, conditions and looks.</summary>
    internal static class LodShot
    {
        [ThreadStatic] private static Random _rng;

        /// <summary>count shots of the host's projectile id from (x, y), gap degrees apart round angle.</summary>
        internal static void Fire(Entity host, int id, double x, double y, double angle, int count = 1, double gap = 0)
        {
            if (host.World == null || !host.ObjectDesc.Projectiles.TryGetValue(id, out var desc)) return;
            count = EnemyShot.Shots(host, count);
            double first = angle - gap * (count - 1) / 2;
            EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, _rng ??= new Random()), new Position((float)x, (float)y),
                (float)(first * Math.PI / 180), (float)(gap * Math.PI / 180), count);
        }

        internal static void Flash(Entity e, float period, int times, uint colour = 0xFFFFFF) =>
            FightShots.Flash(e, colour & 0xFFFFFF, period, times);

        /// <summary>A condition held until it is taken off.</summary>
        internal static void SetCondition(this Entity e, ConditionEffectIndex effect, bool on)
        {
            if (on) e.ApplyConditionEffect(effect, -1);
            else if (e.HasConditionEffect(effect)) e.RemoveCondition(effect);
        }

        /// <summary>"SetAltN": the object's AltTexture N; "" its own look.</summary>
        internal static void Look(this Entity e, string style)
        {
            int look = style.Length > 6 ? int.Parse(style.AsSpan(6)) : -1;
            if (e.AltTextureIndex != look) e.AltTextureIndex = look;
        }
    }
}
