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

// The Mad Lab's fights, from Exalted Sanctum's logic/behaviors/MadLab.cs (AGPL-3.0, as this
// repository): Dr Terrible's rounds of gas, potions and turrets, then his bubble and cages; the
// Horrific Creation's leaps, charged rings and its turn as a pet in a green vat; the vats that hex
// and cure. The states they run in are BehaviorDb.Lab.cs; the coils, the door and the portals are
// MadLabWorld's. The Elder lab's bosses fight the same fights with the Elder lab's things, attacking
// a third more often.
namespace WorldServer.logic.behaviors
{
    // on death, tells the Mad Lab
    internal class LabDeath : Behavior
    {
        private readonly Action<MadLabWorld, Entity> _onDeath;

        public LabDeath(Action<MadLabWorld, Entity> onDeath) => _onDeath = onDeath;

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (host.World is MadLabWorld lab)
                _onDeath(lab, host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state) { }
    }

    // A vat's spirit: a player standing in the green vat within 6 tiles is hexed, quickened and
    // stunned (here for 30 s at most: our clients show it only as a status); the blue vat cures it.
    internal class VatHex : Behavior
    {
        private static readonly ConditionEffectIndex[] Hex = { ConditionEffectIndex.Hexed, ConditionEffectIndex.Speedy, ConditionEffectIndex.Stunned };
        private const double Range = 6;
        public const int HexMs = 30000;
        private readonly bool _hex;

        public VatHex(bool hex) => _hex = hex;

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (host.World == null)
                return;
            foreach (var p in host.World.Players.Values)
            {
                if (p.DistTo(host) > Range || p.HasConditionEffect(ConditionEffectIndex.Hexed) == _hex || !InVat(p, _hex ? "Lab Bad Vat Rug" : "Lab Good Vat Rug"))
                    continue;
                foreach (var e in Hex)
                    if (_hex)
                        p.ApplyConditionEffect(e, HexMs);
                    else
                        p.RemoveCondition(e);
            }
        }

        internal static bool InVat(Entity p, string water)
        {
            var map = p.World.Map;
            int x = (int)p.X, y = (int)p.Y;
            if (!map.Contains(x, y))
                return false;
            var tile = map[x, y];
            if (tile.ObjType != 0 && tile.ObjDesc != null && tile.ObjDesc.ProtectFromSink)
                return false;
            return p.GameServer.Resources.GameData.Tiles.TryGetValue(tile.TileId, out var desc) && LabFight.Plain(desc.ObjectId) == water;
        }
    }

    internal static class LabFight
    {
        private const string ElderName = "Elder ";

        // (an Elder boss, or that boss raised)
        public static bool Elder(Entity host) => host.ObjectDesc.IdName.Contains(ElderName);

        // the regular lab's name of an Elder thing or ground
        public static string Plain(string id) => id.StartsWith(ElderName, StringComparison.Ordinal) ? id.Substring(ElderName.Length) : id;

        // the host's own version of one of the lab's things
        public static string Of(Entity host, string name) =>
            Elder(host) && host.GameServer.Resources.GameData.IdToObjectType.ContainsKey(ElderName + name) ? ElderName + name : name;

        // an Elder boss attacks a third more often
        public static int Cd(Entity host, int ms) => Elder(host) ? ms * 3 / 4 : ms;

        public static void Effect(Entity host, EffectType type, float ax, float ay, uint colour = 0xFFFFFFFF, int durationMs = 0, float bx = 0, float by = 0) =>
            host.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = type,
                TargetObjectId = host.Id,
                Pos1 = new Position(ax, ay),
                Pos2 = new Position(bx, by),
                Color = new ARGB(colour),
                Duration = durationMs
            }, host);

        // a circle filling in on the ground round (x, y) over `ms`
        public static void Mark(Entity host, float x, float y, float radius, int ms, uint colour)
        {
            var at = new Position(x, y);
            host.World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark,
                Color = new ARGB(colour),
                TargetObjectId = host.Id,
                Pos1 = at,
                Pos2 = new Position(radius, 0),
                Duration = ms,
            }, ref at);
        }

        public static bool Passable(Entity host, float x, float y) => host.World != null && host.World.IsPassable(x, y, true);

        public static void Ring(Entity host, int id, double start, int count, double gap) =>
            LibraryShots.Fire(host, id, host.X, host.Y, start + gap * (count - 1) / 2, count, gap);

        public static void Aim(Entity host, int id, Entity at, int count = 1, double gap = 0) =>
            LibraryShots.Fire(host, id, host.X, host.Y, Math.Atan2(at.Y - host.Y, at.X - host.X) * 180 / Math.PI, count, gap);

        public static Entity Nearest(Entity host, double range) => host.GetNearestEntity(range, null);

        public static bool OnGround(Entity host, float x, float y, string prefix)
        {
            var w = host.World;
            if (w == null || !w.Map.Contains((int)x, (int)y))
                return false;
            var tile = w.Map[(int)x, (int)y];
            return host.GameServer.Resources.GameData.Tiles.TryGetValue(tile.TileId, out var desc) && desc.ObjectId != null && LabFight.Plain(desc.ObjectId).StartsWith(prefix);
        }
    }

    // Dr Terrible. Unhurt until a player is within 12 tiles; then rounds of 40 s: 20 s in the open
    // (three of his four gas spawners firing rings after a 5 s warning, a Green Potion thrown every
    // 2 s, two turrets), wandering by his spot or stepping at a player; then 20 s in his bubble, out
    // of reach, his cages letting monsters out. The Elder Dr Terrible's Meltdown (`meltdown`) is the open
    // half without end: no bubble, every cage let out once, and in place of the spawners' rings the gas
    // that floods the room (GasFlood).
    internal class DrTerribleFight : Behavior
    {
        private readonly bool _meltdown;

        public DrTerribleFight(bool meltdown = false) => _meltdown = meltdown;

        private const int RoundMs = 40000, FightMs = 20000, GasWarnMs = 5000, GasEveryMs = 2000, PotionFirstMs = 1800, PotionEveryMs = 2000;
        private static readonly int[] TurretAt = { 9600, 18600 };
        private const int MeltdownTurretMs = 12000;
        private const int ThrowMs = 1500, BubbleBlinkMs = 600, CageFirstMs = 2000, CageEveryMs = 4000, BubbleWalkMs = 1000;
        private const double Wake = 12, ThrowRange = 4.7, Throwable = 10;
        private const int PickMs = 200;
        private const double GridStep = 0.6, ChaseStep = 0.9, HomeStep = 1.0, Box = 3, ChaseFrom = 3;

        private static readonly string[] Gas = { "Red Gas Spawner UL", "Red Gas Spawner UR", "Red Gas Spawner LL", "Red Gas Spawner LR" };
        private static readonly string[] FightTaunts =
        {
            "Have a deadly potion!", "My automatic turret will destroy you!", "Side effects may include your death!",
            "Don't worry, your death will be documented closely.", "If my calculations are correct, this will hurt you.",
            "You must have eaten your apple today.", "This isn't going to plan at all!", "What a terrible situation."
        };
        private static readonly string[] BubbleTaunts =
        {
            "Time to feed my pets!", "You'll make a nice snack for my creations.", "Time to delegate your death to my minions.",
            "Great Scott! I must retreat.", "You've beaten me back.", "At least my final creation is safe..."
        };

        private sealed class Fight
        {
            public bool Awake;
            public long Start;
            public float SX, SY;
            public readonly List<Entity> Spawners = new List<Entity>(), Cages = new List<Entity>(), Firing = new List<Entity>();
            public Entity Bubble;
            public bool InBubble;
            public int LastGas = -1, LastPotion = -1, LastBlink = -1, LastCage = -1;
            public int Turrets;
            public readonly List<(long At, string What, float X, float Y)> Throws = new List<(long, string, float, float)>();
            public int PickLeft;
            public float VX, VY;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            // (his spawn point is where he first stands, asked for now: the Meltdown comes back to it)
            var home = host.SpawnPoint.Value;
            var f = new Fight { SX = home.X, SY = home.Y };
            state = f;
            if (!_meltdown)
            {
                LibraryShots.Effect(host, ConditionEffectIndex.Invincible, true);
                return;
            }
            f.Awake = true;
            f.Start = time.TotalElapsedMs;
            Find(host, f);
            FightShots.Say(host, "MELTDOWN! Open every valve! If I can't have my lab, NOBODY breathes in it!");
            LabFight.Effect(host, EffectType.Flashing, 0.2f, 15, 0xFFFF3B30);
            foreach (var cage in f.Cages)
            {
                cage.AltTextureIndex = 2;
                Release(host, cage);
            }
        }

        // his bubble and his cages as they stood, should the fight move on in the middle of a round
        protected override void OnStateExit(Entity host, TickTime time, ref object state)
        {
            if (state is Fight { InBubble: true } f)
            {
                LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
                host.AltTextureIndex = 0;
                if (f.Bubble != null)
                    f.Bubble.AltTextureIndex = 0;
            }
            state = null;
        }

        private static IEnumerable<Entity> Around(Entity host) =>
            host.World.Enemies.Values.Cast<Entity>().Concat(host.World.StaticObjects.Values)
                .Where(e => !FightShots.Gone(e) && e.DistTo(host) <= 14);

        private static void Find(Entity host, Fight f)
        {
            foreach (var e in Around(host))
            {
                var id = LabFight.Plain(e.ObjectDesc.IdName);
                if (Array.IndexOf(Gas, id) >= 0)
                    f.Spawners.Add(e);
                else if (id == "Monster Cage" && !f.Cages.Contains(e))
                    f.Cages.Add(e);
                else if (id == "Dr Terrible Bubble" && f.Bubble == null)
                    f.Bubble = e;
            }
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host.World == null)
                return;
            if (!f.Awake)
            {
                if (host.GetNearestEntity(Wake, null) == null)
                    return;
                f.Awake = true;
                Find(host, f);
                LibraryShots.Effect(host, ConditionEffectIndex.Invincible, false);
                StartFight(host, f, time);
                return;
            }
            Land(host, f, time);
            if (_meltdown)
            {
                MeltdownTick(host, f, (int)(time.TotalElapsedMs - f.Start), time);
                return;
            }
            var t = (int)((time.TotalElapsedMs - f.Start) % RoundMs);
            if (!f.InBubble && t >= FightMs)
                StartBubble(host, f);
            else if (f.InBubble && t < FightMs)
                EndBubble(host, f, time);
            if (f.InBubble)
                BubbleTick(host, f, t - FightMs, time);
            else
                FightTick(host, f, t, time);
        }

        private void StartFight(Entity host, Fight f, TickTime time)
        {
            f.Start = time.TotalElapsedMs - (f.Start == 0 ? 0 : (time.TotalElapsedMs - f.Start) % RoundMs);
            f.LastGas = f.LastPotion = -1;
            f.Turrets = 0;
            f.Firing.Clear();
            var pool = f.Spawners.Where(s => !FightShots.Gone(s)).ToList();
            while (pool.Count > 0 && f.Firing.Count < 3)
            {
                var s = pool[Random.Next(pool.Count)];
                pool.Remove(s);
                f.Firing.Add(s);
            }
            foreach (var s in f.Firing)
            {
                LabFight.Effect(s, EffectType.Flashing, 0.5f, 10);
                LabFight.Mark(s, s.X, s.Y, 1.5f, GasWarnMs, 0xFFFF3B30);
            }
        }

        private void FightTick(Entity host, Fight f, int t, TickTime time)
        {
            if (t >= GasWarnMs)
            {
                var n = (t - GasWarnMs) / LabFight.Cd(host, GasEveryMs);
                if (n != f.LastGas)
                {
                    if (f.LastGas < 0)
                        foreach (var s in f.Firing)
                            LabFight.Effect(s, EffectType.Flashing, 0.5f, 40);
                    f.LastGas = n;
                    foreach (var s in f.Firing)
                        if (!FightShots.Gone(s))
                            LabFight.Ring(s, 0, 270, 18, 20);
                }
            }
            Potions(host, f, t, time);
            if (f.Turrets < TurretAt.Length && t >= TurretAt[f.Turrets])
            {
                f.Turrets++;
                Throw(host, f, "Turret Attack", time);
            }
            Wander(host, f, time);
        }

        private void Potions(Entity host, Fight f, int t, TickTime time)
        {
            if (t < PotionFirstMs)
                return;
            var n = (t - PotionFirstMs) / LabFight.Cd(host, PotionEveryMs);
            if (n == f.LastPotion)
                return;
            f.LastPotion = n;
            Throw(host, f, "Green Potion", time);
            if (Random.Next(8) == 0)
                FightShots.Say(host, FightTaunts[Random.Next(FightTaunts.Length)]);
        }

        private void MeltdownTick(Entity host, Fight f, int t, TickTime time)
        {
            Potions(host, f, t, time);
            if (t / MeltdownTurretMs > f.Turrets)
            {
                f.Turrets++;
                Throw(host, f, "Turret Attack", time);
            }
            Wander(host, f, time);
        }

        private void Wander(Entity host, Fight f, TickTime time)
        {
            var dt = time.ElapsedMsDelta;
            f.PickLeft -= dt;
            if (f.PickLeft <= 0)
            {
                f.PickLeft += PickMs;
                if (f.PickLeft <= 0)
                    f.PickLeft = PickMs;
                Pick(host, f);
            }
            var part = (float)Math.Min(dt, PickMs) / PickMs;
            if (!LabFight.Passable(host, host.X + f.VX * part, host.Y + f.VY * part))
            {
                int first = Random.Next(8), k = 0;
                for (; k < 8; k++)
                {
                    Grid(f, (first + k) % 8);
                    if (LabFight.Passable(host, host.X + f.VX * part, host.Y + f.VY * part))
                        break;
                }
                if (k == 8)
                {
                    f.VX = f.VY = 0;
                    return;
                }
            }
            host.Move(host.X + f.VX * part, host.Y + f.VY * part);
        }

        private void Pick(Entity host, Fight f)
        {
            double hx = f.SX - host.X, hy = f.SY - host.Y, hd = Math.Sqrt(hx * hx + hy * hy);
            if (Math.Abs(hx) > Box || Math.Abs(hy) > Box)
            {
                var k = Math.Min(1, HomeStep / hd);
                f.VX = (float)(hx * k);
                f.VY = (float)(hy * k);
                return;
            }
            var p = LabFight.Nearest(host, Throwable);
            if (p != null && p.DistTo(host) >= ChaseFrom && Random.Next(3) == 0)
            {
                double px = p.X - host.X, py = p.Y - host.Y, pd = Math.Sqrt(px * px + py * py);
                f.VX = (float)(px / pd * ChaseStep);
                f.VY = (float)(py / pd * ChaseStep);
                return;
            }
            Grid(f, Random.Next(8));
        }

        private static void Grid(Fight f, int dir)
        {
            f.VX = (float)((dir == 0 || dir == 1 || dir == 7 ? 1 : dir >= 3 && dir <= 5 ? -1 : 0) * GridStep);
            f.VY = (float)((dir >= 1 && dir <= 3 ? 1 : dir >= 5 ? -1 : 0) * GridStep);
        }

        // a potion or a turret thrown near the nearest player, landing 1.5 s later
        private void Throw(Entity host, Fight f, string what, TickTime time)
        {
            var p = LabFight.Nearest(host, Throwable);
            if (p == null)
                return;
            double a = Random.NextDouble() * Math.PI * 2, off = Random.NextDouble() * 1.2;
            double tx = p.X + Math.Cos(a) * off, ty = p.Y + Math.Sin(a) * off;
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > ThrowRange)
            {
                tx = host.X + dx / d * ThrowRange;
                ty = host.Y + dy / d * ThrowRange;
            }
            if (!LabFight.Passable(host, (float)tx, (float)ty))
            {
                tx = p.X;
                ty = p.Y;
            }
            LibraryShots.ThrowArc(host, tx, ty, 0x00FFC600);
            f.Throws.Add((time.TotalElapsedMs + ThrowMs, what, (float)tx, (float)ty));
        }

        private static void Land(Entity host, Fight f, TickTime time)
        {
            for (var i = f.Throws.Count - 1; i >= 0; i--)
            {
                var th = f.Throws[i];
                if (time.TotalElapsedMs < th.At)
                    continue;
                f.Throws.RemoveAt(i);
                FightShots.Add(host, LabFight.Of(host, th.What), th.X, th.Y);
            }
        }

        private void StartBubble(Entity host, Fight f)
        {
            f.InBubble = true;
            f.LastBlink = f.LastCage = -1;
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, true);
            foreach (var c in f.Cages)
                c.AltTextureIndex = 2;
            FightShots.Say(host, BubbleTaunts[Random.Next(BubbleTaunts.Length)]);
        }

        private void BubbleTick(Entity host, Fight f, int t, TickTime time)
        {
            double dx = f.SX - host.X, dy = f.SY - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = 5.0 * time.ElapsedMsDelta / 1000;
            if (d > 0.01 && t < BubbleWalkMs)
            {
                if (d <= step)
                    host.Move(f.SX, f.SY);
                else
                    host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            }
            if (t >= 2000)
                foreach (var c in f.Cages)
                    c.AltTextureIndex = 0;
            if (t >= 1000)
            {
                host.AltTextureIndex = 1;
                var n = (t - 1000) / BubbleBlinkMs;
                if (n != f.LastBlink && f.Bubble != null)
                {
                    f.LastBlink = n;
                    f.Bubble.AltTextureIndex = n % 2 == 0 ? 1 : 2;
                }
            }
            if (t >= CageFirstMs)
            {
                var n = (t - CageFirstMs) / LabFight.Cd(host, CageEveryMs);
                if (n != f.LastCage)
                {
                    f.LastCage = n;
                    foreach (var c in f.Cages)
                        if (n == 0 || Random.Next(3) == 0)
                            Release(host, c);
                }
            }
        }

        // a monster out of a cage, while fewer than ten of his are near
        private void Release(Entity host, Entity cage)
        {
            var alive = host.World.Enemies.Values.Count(e => !FightShots.Gone(e) && LabFight.Plain(e.ObjectDesc.IdName).StartsWith("Dr Terrible ") && e.DistTo(host) < 20);
            if (alive >= 10)
                return;
            var r = Random.Next(20);
            var kind = r < 9 ? "Dr Terrible Rampage Cyborg" : r < 18 ? "Dr Terrible Escaped Experiment" : "Dr Terrible Mini Bot";
            FightShots.Add(host, LabFight.Of(host, kind), cage.X, cage.Y);
        }

        private void EndBubble(Entity host, Fight f, TickTime time)
        {
            f.InBubble = false;
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
            host.AltTextureIndex = 0;
            if (f.Bubble != null)
                f.Bubble.AltTextureIndex = 0;
            foreach (var c in f.Cages)
                c.AltTextureIndex = 1;
            FightShots.Say(host, "For Science!");
            StartFight(host, f, time);
        }
    }

    // The Elder Dr Terrible's Meltdown: three of the four gas spawners flood their quarter of his room.
    // The floor glows for `warnMs`, runs with gas for `floodMs`, and clears for `restMs` before the next
    // three. The one left out is never the same twice running, so the safe quarter always moves.
    internal class GasFlood : CrucibleFloor
    {
        public const string Warning = "Lab Gas Warning", Gas = "Lab Gas Flood";
        private const int Reach = 16;
        private readonly int _warnMs, _floodMs, _restMs;

        public GasFlood(int warnMs = 2600, int floodMs = 2200, int restMs = 1200) : base(100)
        {
            _warnMs = warnMs;
            _floodMs = floodMs;
            _restMs = restMs;
        }

        private sealed class Flood
        {
            // the room's squares, by quarter
            public List<(int Dx, int Dy)>[] Quarters;
            public int Round = -1, Safe = -1;
        }

        protected internal override void Begin(Entity host, Run r)
        {
            var home = host.SpawnPoint.Value;
            var (hx, hy) = ((int)home.X, (int)home.Y);
            var spawners = host.World.Enemies.Values.Where(e => !FightShots.Gone(e) && LabFight.Plain(e.ObjectDesc.IdName).StartsWith("Red Gas Spawner ")
                && e.DistTo(home.X, home.Y) <= Reach).Select(e => ((int)e.X - hx, (int)e.Y - hy)).ToList();
            var map = host.World.Map;
            r.Data = new Flood
            {
                Quarters = Quarters(spawners, (dx, dy) => !map.Contains(hx + dx, hy + dy) || map[hx + dx, hy + dy].ObjDesc?.Class is "Wall")
            };
        }

        // dying is no change of state: without this the room would stay flooded once he falls
        public override void OnDeath(Entity host, ref TickTime time) => OnStateExit(host, time);

        // the squares of the room, in quarters round the middle of its spawners: from each side's
        // spawner out to the wall
        internal static List<(int Dx, int Dy)>[] Quarters(List<(int X, int Y)> spawners, Func<int, int, bool> wall)
        {
            var quarters = new[] { new List<(int, int)>(), new List<(int, int)>(), new List<(int, int)>(), new List<(int, int)>() };
            if (spawners.Count == 0)
                return quarters;
            int left = spawners.Min(s => s.X), right = spawners.Max(s => s.X), top = spawners.Min(s => s.Y), bottom = spawners.Max(s => s.Y);
            int Out(int x, int y, int dx, int dy)
            {
                var n = 0;
                while (n < Reach && !wall(x + dx * (n + 1), y + dy * (n + 1)))
                    n++;
                return n;
            }
            int x0 = left - Out(left, top, -1, 0), x1 = right + Out(right, top, 1, 0), y0 = top - Out(left, top, 0, -1), y1 = bottom + Out(left, bottom, 0, 1);
            double mx = (left + right) / 2.0, my = (top + bottom) / 2.0;
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                    quarters[(x > mx ? 1 : 0) + (y > my ? 2 : 0)].Add((x, y));
            return quarters;
        }

        protected override (int, int) Beat => (_warnMs + _floodMs + _restMs, _warnMs);

        protected internal override void Shape(Entity host, Run r)
        {
            var f = (Flood)r.Data;
            var cycle = _warnMs + _floodMs + _restMs;
            var at = r.Elapsed % cycle;
            if (r.Elapsed / cycle != f.Round)
            {
                f.Round = r.Elapsed / cycle;
                f.Safe = f.Safe < 0 ? r.Rng.Next(4) : (f.Safe + 1 + r.Rng.Next(3)) % 4;
            }
            if (at >= _warnMs + _floodMs)
                return;
            var tile = Tile(host, at < _warnMs ? Warning : Gas);
            for (var q = 0; q < 4; q++)
                if (q != f.Safe)
                    foreach (var square in f.Quarters[q])
                        r.Want[square] = tile;
        }
    }

    // The Horrific Creation. Wakes within 10 tiles and lumbers about, waves and shock rings by
    // turns (from 60% a stream of blasts too); a player within 9 makes it leap at them, landing in a
    // shock ring. Landing in a green vat it turns into a pet for a while, then runs to a blue vat and
    // comes back. Otherwise it charges up, open to hurt only as it begins: two or three rings of
    // energy, growing with each, the third a blast ring. Its shots are unhurt between. Out of the Mad
    // Lab (the Arena) there are no vats to lure it into, so there it can be hurt all along, but for
    // the start of each charge until its first ring; raised with a Necromantic Relic it's the same.
    // Below 30% the Elder Creation is Overcharged: it tears a coil's current into itself, leaps twice as
    // often, and the green vat no longer changes it. Only water does: a leap that lands it in a blue vat
    // shorts it out, and it lies open to hurt until the current comes back.
    internal class CreationFight : Behavior
    {
        private const int WaveId = 1, BlastRingId = 6, ShockId = 5, EnergyId = 4, BlastId = 6;
        private const double Wake = 10, ChargeRange = 9, Step8 = 0.45, LeapSpeed = 15;
        private const int PickMs = 200;
        private static readonly string[] Taunts =
        {
            "You no hurt me.", "Attacks no hurt me!!!", "Little people's attacks tickle.", "Me can do this all day!", "You hurt master!",
            "What, you scared???"
        };

        private enum Mode { Asleep, Walk, Leap, Charged, Stream, Pet, ToBlue, Blue, Shorted }

        private const double OverchargeAt = 0.3;
        private const int ChargedLook = 8, ShortedMs = 7000;
        private const uint Current = 0xFF7FD4FF;

        private sealed class Fight
        {
            public Mode Mode;
            public int Ms;
            public int Size = 200;
            public int Rings, RingsDone;
            public int NextAttack = 1500;
            public int Attack;
            public int Shots;
            public int ChargeCool;
            public float TX, TY;
            public int RunDir = 1;
            public int PickMs, WX, WY;
            public bool Overcharged;
        }

        // how it looks between attacks
        private static void Calm(Entity host, Fight f) => host.AltTextureIndex = f.Overcharged ? ChargedLook : 0;

        private static void Overcharge(Entity host, Fight f)
        {
            f.Overcharged = true;
            f.ChargeCool = 2000;
            f.Attack = 0;
            Calm(host, f);
            Guard(host);
            FightShots.Say(host, "Me eat lightning! Now nothing stop me! NO WATER!");
            LabFight.Effect(host, EffectType.Flashing, 0.2f, 12, Current);
            LabFight.Ring(host, BlastRingId, 180, 8, 45);
        }

        private static void ShortOut(Entity host, Fight f)
        {
            host.AltTextureIndex = 0;
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
            FightShots.Say(host, "BZZZT! Water... hurt... me...");
            LabFight.Effect(host, EffectType.Flashing, 0.5f, ShortedMs / 500, Current);
            LabFight.Mark(host, host.X, host.Y, 2, ShortedMs, Current);
            To(f, Mode.Shorted);
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = new Fight();
            Guard(host);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not Fight f || host is not Enemy enemy || host.World == null)
                return;
            var dt = time.ElapsedMsDelta;
            f.Ms += dt;
            f.ChargeCool -= dt;
            var p = LabFight.Nearest(host, 20);
            switch (f.Mode)
            {
                case Mode.Asleep:
                    if (InLab(host) && LabFight.Nearest(host, Wake) == null)
                        return;
                    Guard(host);
                    To(f, Mode.Walk);
                    f.ChargeCool = 0;
                    return;
                case Mode.Walk:
                    if (p == null)
                        return;
                    if (!f.Overcharged && InLab(host) && LabFight.Elder(host) && enemy.Health < enemy.MaxHealth * OverchargeAt)
                    {
                        Overcharge(host, f);
                        return;
                    }
                    if (f.ChargeCool <= 0 && host.DistTo(p) <= ChargeRange)
                    {
                        f.TX = p.X;
                        f.TY = p.Y;
                        if (f.Overcharged)
                            LabFight.Mark(host, f.TX, f.TY, 1.5f, 600, Current);
                        To(f, Mode.Leap);
                        return;
                    }
                    Walk(host, f, dt);
                    f.NextAttack -= dt;
                    if (f.NextAttack <= 0)
                        StartAttack(host, enemy, f, p, time);
                    else if (f.Attack > 0)
                        AttackTick(host, f, p, time);
                    return;
                case Mode.Leap:
                    if (Step(host, f.TX, f.TY, LeapSpeed, dt, 0.3) || f.Ms > 1500)
                    {
                        LabFight.Ring(host, ShockId, 270, 8, 45);
                        if (f.Overcharged && LabFight.OnGround(host, host.X, host.Y, "Lab Good Vat"))
                        {
                            ShortOut(host, f);
                            return;
                        }
                        if (!f.Overcharged && LabFight.OnGround(host, host.X, host.Y, "Lab Bad Vat"))
                        {
                            BecomePet(host, f);
                            return;
                        }
                        f.Rings = f.Overcharged ? 1 : enemy.Health > enemy.MaxHealth * 2 / 3 ? 2 : 3;
                        f.RingsDone = 0;
                        To(f, Mode.Charged);
                    }
                    return;
                case Mode.Charged:
                    ChargedTick(host, f);
                    return;
                case Mode.Stream:
                    if (f.Ms >= 2000 && (f.Ms - 2000) / 400 >= f.Shots)
                    {
                        if (f.Shots == 0)
                            host.AltTextureIndex = 1;
                        f.Shots++;
                        if (p != null)
                            LabFight.Aim(host, BlastId, p);
                        if (f.Shots >= 11)
                        {
                            Calm(host, f);
                            f.ChargeCool = 0;
                            To(f, Mode.Walk);
                        }
                    }
                    return;
                case Mode.Pet:
                    if (f.Ms >= 3000)
                    {
                        LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
                        if ((f.Ms - 3000) / 400 != (f.Ms - 3000 - dt) / 400)
                        {
                            var nx = host.X + 2 * f.RunDir;
                            if (LabFight.Passable(host, nx, host.Y))
                                host.Move(nx, host.Y);
                            f.RunDir = -f.RunDir;
                        }
                    }
                    if (f.Ms >= 7000)
                    {
                        if (FindBlue(host, out var bx, out var by))
                        {
                            f.TX = bx;
                            f.TY = by;
                        }
                        else
                        {
                            f.TX = host.X;
                            f.TY = host.Y;
                        }
                        To(f, Mode.ToBlue);
                    }
                    return;
                case Mode.ToBlue:
                    if (Step(host, f.TX, f.TY, 10, dt, 0.3) || f.Ms > 1500)
                        To(f, Mode.Blue);
                    return;
                case Mode.Blue:
                    if (f.Ms >= 1200)
                    {
                        Guard(host);
                        Calm(host, f);
                        if (p != null)
                            LabFight.Aim(host, WaveId, p, 3, 25);
                        f.ChargeCool = 3000;
                        f.NextAttack = 600;
                        f.Attack = 0;
                        To(f, Mode.Walk);
                    }
                    return;
                case Mode.Shorted:
                    if (f.Ms >= ShortedMs)
                    {
                        Guard(host);
                        Calm(host, f);
                        LabFight.Ring(host, BlastRingId, 180, 8, 45);
                        f.ChargeCool = 3000;
                        f.NextAttack = 1000;
                        f.Attack = 0;
                        To(f, Mode.Walk);
                    }
                    return;
            }
        }

        private static bool InLab(Entity host) => host.World is MadLabWorld;

        private static void Guard(Entity host) =>
            LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, InLab(host) && (host as Enemy)?.Empowered == null);

        private static void To(Fight f, Mode m)
        {
            f.Mode = m;
            f.Ms = 0;
            f.Shots = 0;
        }

        private static bool Step(Entity host, float tx, float ty, double speed, int dt, double stop)
        {
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= stop)
                return true;
            var step = Math.Min(d, speed * dt / 1000);
            float nx = (float)(host.X + dx / d * step), ny = (float)(host.Y + dy / d * step);
            if (!LabFight.Passable(host, nx, ny))
                return true;
            host.Move(nx, ny);
            return d - step <= stop;
        }

        private static void Walk(Entity host, Fight f, int dt)
        {
            f.PickMs -= dt;
            if (f.PickMs <= 0)
            {
                f.PickMs += PickMs;
                if (f.PickMs <= 0)
                    f.PickMs = PickMs;
                var dir = Random.Next(8);
                f.WX = dir == 0 || dir == 1 || dir == 7 ? 1 : dir >= 3 && dir <= 5 ? -1 : 0;
                f.WY = dir >= 1 && dir <= 3 ? 1 : dir >= 5 ? -1 : 0;
            }
            if (f.WX == 0 && f.WY == 0)
                return;
            var part = (float)(Step8 * Math.Min(dt, PickMs) / PickMs);
            float nx = host.X + f.WX * part, ny = host.Y + f.WY * part;
            if (!LabFight.Passable(host, nx, ny) || LabFight.OnGround(host, nx, ny, "Lab Bad Vat")
                || f.Overcharged && LabFight.OnGround(host, nx, ny, "Lab Good Vat"))
            {
                f.WX = f.WY = 0;
                return;
            }
            host.Move(nx, ny);
        }

        private void StartAttack(Entity host, Enemy enemy, Fight f, Entity p, TickTime time)
        {
            var n = enemy.Health < enemy.MaxHealth * 0.6 ? 3 : 2;
            f.Attack = 1 + Random.Next(n);
            f.Shots = 0;
            f.NextAttack = LabFight.Cd(host, 4500 + Random.Next(3000));
            if (f.Attack == 3)
            {
                f.Attack = 0;
                FightShots.Flash(host, 0xF7C0C1, 0.1f, 20);
                if (Random.Next(2) == 0)
                    FightShots.Say(host, Random.Next(2) == 0 ? "You stay still!" : "RAHHHHHHH!");
                To(f, Mode.Stream);
                return;
            }
            AttackTick(host, f, p, time);
        }

        private void AttackTick(Entity host, Fight f, Entity p, TickTime time)
        {
            int every = LabFight.Cd(host, f.Attack == 1 ? 700 : 1000), count = f.Attack == 1 ? 3 : 5;
            if (f.Shots >= count)
            {
                f.Attack = 0;
                return;
            }
            if (time.TotalElapsedMs / every == (time.TotalElapsedMs - time.ElapsedMsDelta) / every && f.Shots > 0)
                return;
            f.Shots++;
            if (f.Attack == 1)
                LabFight.Aim(host, WaveId, p, 3, 25);
            else
                LabFight.Ring(host, ShockId, 270, 8, 45);
        }

        private void ChargedTick(Entity host, Fight f)
        {
            var t = f.Ms;
            if (f.Shots == 0 && t >= 400)
            {
                f.Shots = 1;
                FightShots.Say(host, Taunts[Random.Next(Taunts.Length)]);
                FightShots.Flash(host, 0xF7C0C1, 0.1f, 20);
                LibraryShots.Effect(host, ConditionEffectIndex.Invulnerable, false);
                LibraryShots.Effect(host, ConditionEffectIndex.Invincible, true);
            }
            var ringStart = f.RingsDone == 0 ? 600 : 600 + 2000 + (f.RingsDone - 1) * 1800 + 800;
            if (f.Shots >= 1 && f.RingsDone < f.Rings && t >= ringStart)
            {
                var grownBy = Math.Min(10, (t - ringStart) / 200 + 1);
                var want = f.Size + grownBy * 2;
                if (host.Size < want)
                    host.Size = want;
                if (t >= ringStart + 1800)
                {
                    LabFight.Ring(host, EnergyId, f.RingsDone % 2 == 0 ? 202.5 : 180, 8, 45);
                    f.Size = Math.Min(f.Size + 20, 300);
                    f.RingsDone++;
                    if (f.RingsDone == 1)
                    {
                        LibraryShots.Effect(host, ConditionEffectIndex.Invincible, false);
                        Guard(host);
                    }
                    host.AltTextureIndex = 1;
                    if (f.RingsDone == 3)
                        LabFight.Ring(host, BlastRingId, 180, 8, 45);
                    if (f.RingsDone < f.Rings)
                        FightShots.Flash(host, 0xF7C0C1, 0.1f, 10);
                }
            }
            else if (f.RingsDone > 0 && t >= ringStart && f.RingsDone < f.Rings)
                Calm(host, f);
            if (f.RingsDone >= f.Rings && t >= ringStart + 800)
            {
                Calm(host, f);
                LibraryShots.Effect(host, ConditionEffectIndex.Invincible, false);
                Guard(host);
                f.ChargeCool = f.Overcharged ? 4000 : 8000;
                f.NextAttack = 2000;
                To(f, Mode.Walk);
            }
        }

        private void BecomePet(Entity host, Fight f)
        {
            LibraryShots.Effect(host, ConditionEffectIndex.Invincible, false);
            Guard(host);
            host.AltTextureIndex = 2 + Random.Next(6);
            f.Attack = 0;
            To(f, Mode.Pet);
        }

        private static bool FindBlue(Entity host, out float bx, out float by)
        {
            bx = by = 0;
            var best = double.MaxValue;
            int cx = (int)host.X, cy = (int)host.Y;
            for (var y = cy - 14; y <= cy + 14; y++)
                for (var x = cx - 18; x <= cx + 18; x++)
                {
                    if (!LabFight.OnGround(host, x, y, "Lab Good Vat"))
                        continue;
                    var d = (x + 0.5 - host.X) * (x + 0.5 - host.X) + (y + 0.5 - host.Y) * (y + 0.5 - host.Y);
                    if (d < best)
                    {
                        best = d;
                        bx = x + 0.5f;
                        by = y + 0.5f;
                    }
                }
            return best < double.MaxValue;
        }
    }
}
