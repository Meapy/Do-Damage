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

// The Cursed Library's behaviours, from Exalted Sanctum's logic/behaviors/CursedLibrary.cs and
// CursedLibraryMinions.cs (AGPL-3.0, as this repository). The states they run in are
// BehaviorDb.CursedLibrary.cs; the switches, the secret wall and the Realm Eye are
// CursedLibraryWorld's.
namespace WorldServer.logic.behaviors
{
    internal static class LibraryShots
    {
        // `count` shots of projectile `index` from (x, y), centred on `angle` degrees, `gap` apart
        public static void Fire(Entity host, int index, double x, double y, double angle, int count = 1, double gap = 0)
        {
            if (FightShots.Gone(host) || !host.ObjectDesc.Projectiles.TryGetValue(index, out var desc))
                return;
            count = EnemyShot.Shots(host, count);
            var first = angle - gap * (count - 1) / 2;
            EnemyShot.Fire(host, desc, EnemyShot.Damage(host, desc, new Random()), new Position((float)x, (float)y),
                (float)(first * Math.PI / 180), (float)(gap * Math.PI / 180), count);
        }

        // four walls of five shots going out from round (cx, cy), each with a gap `holeWidth` wide
        // somewhere in it to slip through
        public static void Waves(Entity host, int index, double cx, double cy, int holeWidth, Random random)
        {
            int[][] ways = { new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 0, -1 } };
            double[] angles = { 0, 90, 180, 270 };
            for (var w = 0; w < 4; w++)
            {
                var hole = random.Next(5 - holeWidth + 1) - 2;
                for (var k = -2; k <= 2; k++)
                {
                    if (k >= hole && k < hole + holeWidth)
                        continue;
                    double x = cx + ways[w][0] * 2 + ways[w][1] * k, y = cy + ways[w][1] * 2 + ways[w][0] * k;
                    Fire(host, index, x, y, angles[w]);
                }
            }
        }

        // a book thrown from the host to (x, y), landing in 1.5 s
        public static void ThrowArc(Entity host, double x, double y, uint color = 0xFFAB79)
        {
            var at = new Position((float)x, (float)y);
            host.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(color),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(host.X, host.Y),
                Duration = 0,
            }, host);
        }

        public static void Effect(Entity host, ConditionEffectIndex effect, bool on)
        {
            if (on) host.ApplyConditionEffect(effect, -1);
            else host.RemoveCondition(effect);
        }
    }

    // tells the library one of its bosses (or switches' keepers) has died
    internal class LibraryDeath : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time) => (host.World as CursedLibraryWorld)?.Died(host);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // A Book Bomb, thrown by Avalon: it can't be hurt after a moment, glows, and after 1.6 s goes
    // off: 125 damage and Silenced 4 s within 4.5 tiles, then four walls of pages with a gap of two.
    internal class BookBombFuse : Behavior
    {
        private const int WaveId = 1;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = 0;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            int before = (int)state, now = before + time.ElapsedMsDelta;
            state = now;
            if (before < 200 && now >= 200)
                LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, true);
            if (before < 600 && now >= 600)
                FightShots.Flash(host, 0xFFCE332C, 2.0f, 1);
            if (before < 1600 && now >= 1600)
            {
                ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), 4.5, 125, 0xFFCE332C, ConditionEffectIndex.Silenced, 4000);
                LibraryShots.Waves(host, WaveId, host.X, host.Y, 2, Random);
            }
            if (now >= 1800 && host.World != null)
                host.World.LeaveWorld(host);
        }
    }

    // Avalon the Archivist. Asleep (unhurt) until someone comes within 10 tiles. Her room is a grid
    // of three by three squares 14 tiles apart round where she sits; she flies between them.
    // - First: from square to square round the middle with a candle turning round her, leaving a
    //   Book Bomb on each she leaves.
    // - Below 70%: back to the middle, where she throws a book to a square on each side in turn,
    //   with fireballs and walls of pages.
    // - Below 35%: from the middle to a square beside it and back, armour broken while she flies,
    //   armoured where she stops; there she throws books, fires, and calls one of the Soulless.
    // Her health stops at 70% and 35% until she's ready for the next part.
    internal class AvalonFight : Behavior
    {
        private const int WaveId = 1, FireballA = 2, FireballB = 3, FireballC = 4;
        private const double Pitch = 14, Speed = 9, Wake = 10;
        private const double Phase2 = 0.70, Phase3 = 0.35;
        private const string Bomb = "Library Book Bomb", Candle = "Library Avalon Candle Helper";
        private static readonly string[] Soulless = { "Library Soulless Scribe", "Library Soulless Scholar", "Library Soulless Student" };
        private static readonly int[][] Round =
        {
            new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, -1 }, new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, 1 }, new[] { 0, 0 }
        };

        private sealed class Fight
        {
            public int Phase, SX, SY, Wait, Step, Side;
            public double CX, CY;
            public bool Moving;
            public Entity Candle;
            public readonly List<(int Ms, double X, double Y)> Bombs = new List<(int, double, double)>();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Fight { CX = host.X, CY = host.Y };
            LibraryShots.Effect(host, ConditionEffectIndex.Invincible, true);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var f = (Fight)state;
            if (host is not Enemy enemy || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            for (var i = f.Bombs.Count - 1; i >= 0; i--)
            {
                var b = f.Bombs[i];
                if (b.Ms - dt > 0)
                {
                    f.Bombs[i] = (b.Ms - dt, b.X, b.Y);
                    continue;
                }
                f.Bombs.RemoveAt(i);
                FightShots.Add(host, Bomb, b.X, b.Y);
            }

            if (f.Phase == 0)
            {
                if (host.GetNearestEntity(Wake, null) == null)
                    return;
                f.Phase = 1;
                FightShots.Say(host, "Stay back! You have no business here!");
                LibraryShots.Effect(host, ConditionEffectIndex.Invincible, false);
                f.Candle = FightShots.Add(host, Candle, host.X, host.Y);
                f.Side = Random.Next(2) == 0 ? -1 : 1;
                f.Step = 0;
                LeaveSquare(host, f);
                return;
            }

            if (f.Phase == 1 && enemy.Health <= enemy.MaxHealth * Phase2)
                StartPhase2(host, enemy, f);
            else if (f.Phase == 2 && enemy.Health <= enemy.MaxHealth * Phase3)
                StartPhase3(host, enemy, f);

            if (!FightShots.Gone(f.Candle))
            {
                var a = time.TotalElapsedMs / 300.0;
                f.Candle.Move(host.X + (float)(Math.Cos(a) * 0.4), host.Y + (float)(Math.Sin(a) * 0.4));
            }

            if (f.Moving)
            {
                double tx = f.CX + f.SX * Pitch, ty = f.CY + f.SY * Pitch;
                double dx = tx - host.X, dy = ty - host.Y, dist = Math.Sqrt(dx * dx + dy * dy);
                var step = Speed * dt / 1000.0;
                if (dist <= step)
                {
                    host.Move((float)tx, (float)ty);
                    f.Moving = false;
                    f.Wait = f.Phase switch { 1 => 400, 2 => 1600, _ => 200 };
                    if (f.Phase == 3)
                        f.Step = -1;
                }
                else
                    host.Move((float)(host.X + dx / dist * step), (float)(host.Y + dy / dist * step));
                return;
            }

            f.Wait -= dt;
            if (f.Wait > 0)
                return;
            switch (f.Phase)
            {
                case 1:
                    LeaveSquare(host, f);
                    break;
                case 2:
                    Phase2Volley(host, f);
                    break;
                case 3:
                    if (f.Step == -1)
                    {
                        Phase3Stop(host, f);
                        break;
                    }
                    LibraryShots.Effect(host, ConditionEffectIndex.Armored, false);
                    LibraryShots.Effect(host, ConditionEffectIndex.ArmorBroken, true);
                    var next = Neighbours(f.SX, f.SY);
                    var pick = next[Random.Next(next.Count)];
                    GoTo(f, pick[0], pick[1]);
                    break;
            }
        }

        private void LeaveSquare(Entity host, Fight f)
        {
            FightShots.Add(host, Bomb, f.CX + f.SX * Pitch, f.CY + f.SY * Pitch);
            var to = Round[f.Step % Round.Length];
            f.Step++;
            GoTo(f, to[0] * f.Side, to[1]);
        }

        private static void GoTo(Fight f, int sx, int sy)
        {
            f.SX = sx;
            f.SY = sy;
            f.Moving = true;
        }

        private void StartPhase2(Entity host, Enemy enemy, Fight f)
        {
            f.Phase = 2;
            if (enemy.Health < enemy.MaxHealth * Phase2)
                enemy.Health = (int)(enemy.MaxHealth * Phase2);
            FightShots.Say(host, "Leave me be!");
            FightShots.Flash(host, 0xFF0000FF, 0.5f, 6);
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, true);
            if (!FightShots.Gone(f.Candle))
                host.World.LeaveWorld(f.Candle);
            f.Candle = null;
            f.Step = 0;
            GoTo(f, 0, 0);
            f.Wait = 0;
        }

        private void Phase2Volley(Entity host, Fight f)
        {
            if (host.HasConditionEffect(ConditionEffectIndex.Invulnerable))
                LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
            int[][] order = { new[] { 0, -1 }, new[] { 0, 1 }, new[] { 1, 0 }, new[] { -1, 0 } };
            var sq = order[f.Step % 4];
            f.Step++;
            ThrowBook(host, f, sq[0], sq[1]);
            host.World.StartNewTimer(200, (w, t) => { if (!FightShots.Gone(host)) Fireballs(host); });
            host.World.StartNewTimer(400, (w, t) => { if (!FightShots.Gone(host)) LibraryShots.Waves(host, WaveId, host.X, host.Y, 1, Random); });
            f.Wait = 1410;
        }

        private static void ThrowBook(Entity host, Fight f, int sx, int sy)
        {
            double x = f.CX + sx * Pitch, y = f.CY + sy * Pitch;
            LibraryShots.ThrowArc(host, x, y);
            f.Bombs.Add((1600, x, y));
        }

        private static void Fireballs(Entity host)
        {
            LibraryShots.Fire(host, FireballA, host.X, host.Y, 0, 4, 90);
            foreach (var a in new[] { 247.5, 67.5, 337.5, 157.5 })
                LibraryShots.Fire(host, FireballB, host.X, host.Y, a, 2, 45);
            LibraryShots.Fire(host, FireballC, host.X, host.Y, 45, 4, 90);
        }

        private void StartPhase3(Entity host, Enemy enemy, Fight f)
        {
            f.Phase = 3;
            if (enemy.Health < enemy.MaxHealth * Phase3)
                enemy.Health = (int)(enemy.MaxHealth * Phase3);
            LibraryShots.Waves(host, WaveId, host.X, host.Y, 1, Random);
            FightShots.Flash(host, 0xFF0000FF, 0.5f, 2);
            FightShots.Say(host, "I cast off you mongrels! Do not tamper with my collection!");
            Summon(host);
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, true);
            LibraryShots.Effect(host, ConditionEffectIndex.ArmorBroken, true);
            f.Moving = false;
            f.Step = -1;
            f.Wait = 2030;
        }

        private void Summon(Entity host) => FightShots.Add(host, Soulless[Random.Next(Soulless.Length)], host.X, host.Y);

        private static List<int[]> Neighbours(int sx, int sy)
        {
            var list = new List<int[]>();
            foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                if (Math.Abs(sx + d[0]) <= 1 && Math.Abs(sy + d[1]) <= 1)
                    list.Add(new[] { sx + d[0], sy + d[1] });
            return list;
        }

        private void Phase3Stop(Entity host, Fight f)
        {
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
            LibraryShots.Effect(host, ConditionEffectIndex.ArmorBroken, false);
            LibraryShots.Effect(host, ConditionEffectIndex.Armored, true);
            FightShots.Flash(host, 0xFF8B0000, 1.0f, 3);
            Fireballs(host);
            var next = Neighbours(f.SX, f.SY);
            var books = 1 + Random.Next(2);
            for (var i = 0; i < books && next.Count > 0; i++)
            {
                var k = Random.Next(next.Count);
                ThrowBook(host, f, next[k][0], next[k][1]);
                next.RemoveAt(k);
            }
            host.World.StartNewTimer(200, (w, t) => { if (!FightShots.Gone(host)) LibraryShots.Waves(host, WaveId, host.X, host.Y, 1, Random); });
            Summon(host);
            f.Step = 0;
            f.Wait = 2620;
        }
    }

    // The Corruption Phantom, which comes out of the Realm Eye once Avalon is dead and every switch
    // pressed. It circles where it rose, cursing whoever is in its room (9 tiles) and healing them
    // 50 every 1.6 s, and throws sickening blasts at whoever keeps further out (to 13 tiles).
    // - First it calls its wisps, one, then two, up to all four, unhurt while any is left; each wave
    //   it shrinks a little.
    // - Then it circles wider, turning now and then, shooting a turning cross, spinners at the
    //   nearest player and rings of stars.
    internal class PhantomFight : Behavior
    {
        private const int Bolt = 0, Star = 1, Spinner = 2;
        private const double Room = 9;
        private static readonly string[] Wisps =
        {
            "Library Corruption Phantom Wisp Charger", "Library Corruption Phantom Wisp Stalker", "Library Corruption Phantom Wisp Watcher",
            "Library Corruption Phantom Wisp Ravager"
        };

        private sealed class Fight
        {
            public int Phase, Wave, Wait, ShootCool, SpinnerCool = 1000, StarCool, AuraCool, HealCool, BombCool, Stars;
            public double EX, EY, Angle, Radius = 1.5, Turn = 19, Spiral, SizeStep;
            public int Size = 150, SizeGoal = 150;
            public bool Pleaded;
            public readonly List<Entity> Alive = new List<Entity>();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = new Fight { EX = host.X, EY = host.Y };

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var f = (Fight)state;
            if (host is not Enemy enemy || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            var ticks = dt / 200.0;

            if (f.Phase == 2 && Random.NextDouble() < dt / 10000.0)
                f.Turn = -f.Turn;
            f.Angle += f.Turn * ticks;
            var goal = f.Phase == 2 ? 4 : 1.5;
            f.Radius += Math.Max(-0.6 * ticks, Math.Min(0.6 * ticks, goal - f.Radius));
            var rad = f.Angle * Math.PI / 180;
            host.Move((float)(f.EX + Math.Cos(rad) * f.Radius), (float)(f.EY + Math.Sin(rad) * f.Radius));
            if (f.Size != f.SizeGoal)
            {
                f.SizeStep += 3 * ticks;
                var by = (int)f.SizeStep;
                f.SizeStep -= by;
                f.Size += Math.Sign(f.SizeGoal - f.Size) * Math.Min(by, Math.Abs(f.SizeGoal - f.Size));
                host.Size = f.Size;
            }

            var near = host.GetNearestEntity(Room, null);
            if (f.Phase == 0)
            {
                if (near == null && enemy.Health >= enemy.MaxHealth)
                    return;
                if (!f.Pleaded)
                {
                    f.Pleaded = true;
                    (host.World as CursedLibraryWorld)?.Plead();
                    f.Wait = 400;
                }
                f.Wait -= dt;
                if (f.Wait > 0)
                    return;
                f.Phase = 1;
                NextWave(host, f);
                return;
            }

            Aura(host, f, dt);
            f.ShootCool -= dt;
            if (f.ShootCool <= 0)
            {
                f.ShootCool += 200;
                if (f.Phase == 1)
                    LibraryShots.Fire(host, Bolt, host.X, host.Y, f.Angle + (f.Turn > 0 ? 90 : -90));
                else
                {
                    f.Spiral += 10 * Math.Sign(f.Turn);
                    LibraryShots.Fire(host, Bolt, host.X, host.Y, f.Spiral, 4, 90);
                }
            }

            if (f.Phase == 1)
            {
                f.Alive.RemoveAll(FightShots.Gone);
                if (f.Alive.Count > 0)
                    return;
                if (f.Wave < Wisps.Length)
                {
                    NextWave(host, f);
                    return;
                }
                if (f.Wave == Wisps.Length)
                {
                    f.Wave++;
                    FightShots.Flash(host, 0xFF8B0000, 0.5f, 4);
                    f.Wait = 2240;
                    return;
                }
                f.Wait -= dt;
                if (f.Wait > 0)
                    return;
                f.Phase = 2;
                f.Turn = 10;
                f.Spiral = f.Angle;
                f.StarCool = 0;
                LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
                return;
            }

            f.SpinnerCool -= dt;
            if (f.SpinnerCool <= 0 && near != null)
            {
                f.SpinnerCool += 1016;
                LibraryShots.Fire(host, Spinner, host.X, host.Y, Math.Atan2(near.Y - host.Y, near.X - host.X) * 180 / Math.PI);
            }
            f.StarCool -= dt;
            if (f.StarCool <= 0)
            {
                f.StarCool += 8100;
                var eight = f.Stars++ % 2 == 0;
                LibraryShots.Fire(host, Star, host.X, host.Y, 180, eight ? 8 : 5, eight ? 45 : 72);
            }
        }

        private void NextWave(Entity host, Fight f)
        {
            f.Wave++;
            FightShots.Flash(host, 0xFF8B0000, 2.0f, 1);
            for (var i = 0; i < f.Wave; i++)
                f.Alive.Add(FightShots.Add(host, Wisps[i], host.X, host.Y));
            host.World.StartNewTimer(200, (w, t) => { if (!FightShots.Gone(host)) LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, true); });
            f.SizeGoal = 150 - 20 * f.Wave;
        }

        private void Aura(Entity host, Fight f, int dt)
        {
            f.AuraCool -= dt;
            f.HealCool -= dt;
            f.BombCool -= dt;
            bool curse = f.AuraCool <= 0, heal = f.HealCool <= 0, bomb = f.BombCool <= 0;
            if (curse) f.AuraCool += 1000;
            if (heal) f.HealCool += 1600;
            if (bomb) f.BombCool += 1000;
            if (!curse && !heal && !bomb)
                return;
            foreach (var p in host.World.Players.Values.ToList())
            {
                if (p.Dead)
                    continue;
                var d = Math.Sqrt((p.X - f.EX) * (p.X - f.EX) + (p.Y - f.EY) * (p.Y - f.EY));
                if (d <= Room)
                {
                    if (curse)
                        p.ApplyConditionEffect(ConditionEffectIndex.Curse, 2000);
                    if (heal)
                        Player.HealDiscrete(p, 50, false);
                }
                else if (bomb && d <= 13)
                {
                    var at = new Position(p.X, p.Y);
                    LibraryShots.ThrowArc(host, at.X, at.Y, 0xFF8B0000);
                    host.World.StartNewTimer(1000, (w, t) =>
                    {
                        if (!FightShots.Gone(host))
                            ThicketFights.Blast(w, host, at, 1.5, 0, 0xFF8B0000, ConditionEffectIndex.Sick, 3000);
                    });
                }
            }
        }
    }

    // a wisp can't be hurt while nobody is within 12 tiles of it
    internal class WispGuard : Behavior
    {
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var someone = host.GetNearestEntity(12, null) != null;
            var shielded = host.HasConditionEffect(ConditionEffectIndex.Invulnerable);
            if (someone == shielded)
                LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, !someone);
        }
    }

    // A dash at the nearest player within `range`: `tilesPerSec` for `dashMs` (only as far as where
    // they stood with `toSpot`), then a rest of `restMs`.
    internal class LibraryDash : CycleBehavior
    {
        private readonly double _tilesPerSec, _range;
        private readonly int _dashMs, _restMs;
        private readonly bool _toSpot;

        private sealed class S
        {
            public double Angle, Dist;
            public int Left, Rest;
            public bool Dashing;
        }

        public LibraryDash(double tilesPerSec, double range, int dashMs, int restMs, bool toSpot = false)
        {
            _tilesPerSec = tilesPerSec;
            _range = range;
            _dashMs = dashMs;
            _restMs = restMs;
            _toSpot = toSpot;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = new S();

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var s = state as S ?? (S)(state = new S());
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            if (!s.Dashing)
            {
                s.Rest -= time.ElapsedMsDelta;
                if (s.Rest > 0)
                    return;
                var player = host.GetNearestEntity(_range, null);
                if (player == null)
                    return;
                s.Angle = Math.Atan2(player.Y - host.Y, player.X - host.X);
                s.Dist = _toSpot ? host.DistTo(player) : double.MaxValue;
                s.Left = _dashMs;
                s.Dashing = true;
            }
            var d = (float)Math.Min(_tilesPerSec * time.ElapsedMsDelta / 1000.0, s.Dist);
            s.Dist -= d;
            host.ValidateAndMove(host.X + d * (float)Math.Cos(s.Angle), host.Y + d * (float)Math.Sin(s.Angle));
            s.Left -= time.ElapsedMsDelta;
            Status = CycleStatus.InProgress;
            if (s.Left > 0 && s.Dist > 0)
                return;
            s.Dashing = false;
            s.Rest = _restMs;
            Status = CycleStatus.Completed;
        }
    }

    // one shot of `index` at the nearest player within `radius` every `coolDown`, aimed off by each
    // of `offsets` degrees in turn: a sweep back and forth across them
    internal class LibraryAimSweep : Behavior
    {
        private readonly int _index, _coolDown;
        private readonly double _radius;
        private readonly double[] _offsets;

        public LibraryAimSweep(int index, double radius, int coolDown, params double[] offsets)
        {
            _index = index;
            _radius = radius;
            _coolDown = coolDown;
            _offsets = offsets;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = (0, 0);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var (cool, fired) = ((int, int))state;
            cool -= time.ElapsedMsDelta;
            if (cool <= 0)
            {
                var p = host.GetNearestEntity(_radius, null);
                if (p == null || host.HasConditionEffect(ConditionEffectIndex.Stunned))
                    cool = 0;
                else
                {
                    var angle = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + _offsets[fired % _offsets.Length];
                    LibraryShots.Fire(host, _index, host.X, host.Y, angle);
                    fired++;
                    cool += _coolDown;
                }
            }
            state = (cool, fired);
        }
    }

    // a cloud of dust round the monster: no harm, only a sign it's gone unseen
    internal class LibraryPuff : Behavior
    {
        private readonly float _radius;

        public LibraryPuff(double radius) => _radius = (float)radius;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            var at = new Position(host.X, host.Y);
            host.World?.BroadcastIfVisible(new AoeMessage(at, _radius, 0, 0, 0, host.ObjectType, new ARGB(0xFFFFFFFF)), ref at);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // `count` shots of `index` `gap` degrees apart, the first at `first` degrees and `turn` further
    // each time, every `period` ms (or `pause` after each `burst`), while a player is within 20
    internal class LibrarySpin : Behavior
    {
        private readonly int _index, _count, _period, _burst, _pause;
        private readonly double _gap, _first, _turn;

        public LibrarySpin(int index, int count, double gap, double first, double turn, int period, int burst = 0, int pause = 0)
        {
            _index = index;
            _count = count;
            _gap = gap;
            _first = first;
            _turn = turn;
            _period = period;
            _burst = burst;
            _pause = pause;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = (0, 0);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var (cool, fired) = ((int, int))state;
            cool -= time.ElapsedMsDelta;
            if (cool <= 0 && !host.HasConditionEffect(ConditionEffectIndex.Stunned))
            {
                if (host.GetNearestEntity(20, null) == null)
                    cool = 200;
                else
                {
                    var deg = _first + _turn * fired;
                    LibraryShots.Fire(host, _index, host.X, host.Y, deg + _gap * (_count - 1) / 2, _count, _gap);
                    fired++;
                    cool += _burst > 0 && fired % _burst == 0 ? _pause : _period;
                    if (cool < -time.ElapsedMsDelta)
                        cool = 0;
                }
            }
            state = (cool, fired);
        }
    }

    // round a circle `radius` across, its middle `radius` east of where the state began, at
    // `degPerSec` (negative: the other way)
    internal class CircleSpot : Behavior
    {
        private readonly double _radius, _degPerSec;

        public CircleSpot(double radius, double degPerSec)
        {
            _radius = radius;
            _degPerSec = degPerSec;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) =>
            state = (host.X + _radius, (double)host.Y, Math.PI);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var (cx, cy, angle) = ((double, double, double))state;
            if (host.HasConditionEffect(ConditionEffectIndex.Paralyzed))
                return;
            angle -= _degPerSec * Math.PI / 180 * time.ElapsedMsDelta / 1000.0;
            host.ValidateAndMove((float)(cx + _radius * Math.Cos(angle)), (float)(cy + _radius * Math.Sin(angle)));
            state = (cx, cy, angle);
        }
    }

    // heals the other monsters within `range` (not its own kind) by `amount` every `coolDown`
    internal class LibraryHeal : Behavior
    {
        private readonly double _range;
        private readonly int _amount;
        private readonly Cooldown _coolDown;

        public LibraryHeal(double range, int amount, Cooldown coolDown)
        {
            _range = range;
            _amount = amount;
            _coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => state = _coolDown.Next(Random);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int)state - time.ElapsedMsDelta;
            if (cool <= 0 && host.World != null)
            {
                foreach (var e in host.World.Enemies.Values)
                {
                    if (e == host || FightShots.Gone(e) || e.ObjectType == host.ObjectType || e.MaxHealth == 0 || e.Health >= e.MaxHealth ||
                        e.DistTo(host) >= _range || e.HasConditionEffect(ConditionEffectIndex.Invincible))
                        continue;
                    var healed = Math.Min(_amount, e.MaxHealth - e.Health);
                    e.Health += healed;
                    host.World.BroadcastIfVisible(new ShowEffect
                    {
                        EffectType = EffectType.Trail,
                        TargetObjectId = host.Id,
                        Pos1 = new Position(e.X, e.Y),
                        Color = new ARGB(0xFFFFFFFF)
                    }, host);
                    host.World.BroadcastIfVisible(new ShowEffect
                    {
                        EffectType = EffectType.Potion,
                        TargetObjectId = e.Id,
                        Color = new ARGB(0xFFFFFFFF)
                    }, e);
                }
                cool += _coolDown.Next(Random);
            }
            state = cool;
        }
    }
}
