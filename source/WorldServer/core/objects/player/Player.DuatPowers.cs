using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Duat's white-bag gear (tools/build_duat.py `whites`; the bow and dagger are only
    // numbers): what each does beyond them, by its <RelicPower>. DuatRefusal says why one can't
    // be used just now, DuatAbility runs when the ability is used, KaShoot when a weapon shot is
    // fired (the Scroll of the Ka's clones fire it too), WallHit when a monster's shot stops on the
    // Shield of the Broken Wall's wall, DuatTick each tick (the clones' mana), DuatConsumed when
    // the Essence Stabilizer is used.
    //
    // Their looks are ShowEffect Relic, drawn by the Rust client (particles/between.rs): 111 the
    // cannon's cone glowing (objectType its heading in degrees, radius its reach, duration until
    // the waves), 112 the seal's heart, 113 a square of the wall rising, 114 a square struck
    // (objectType the percent the wall has left), 115 a square gone (objectType 1 broken, 0 its
    // time up), 116 a ka stepping out (objectType 1) or going back (0), 117 the anvil stabilized.
    partial class Player
    {
        private const int LookForgeCone = 111, LookHeart = 112, LookWallRise = 113, LookWallStruck = 114, LookWallGone = 115,
            LookKa = 116, LookStable = 117;
        private const uint Ember = 0xFFFF8A2A, HeartRed = 0xFFE0343A, WardGlow = 0xFF2AB8A8, KaViolet = 0xFFB48CFF;

        // why this item can't be used just now ("" to say nothing), or null
        private string DuatRefusal(Item item, int slot, Position pos)
        {
            if (item.ObjectId == DuatStabilizer)
                return Client.Account.AnvilStable ? "Your Cosmic Anvil is already stable." : null;
            if (slot != 1)
                return null;
            switch (item.RelicPower)
            {
                case "BrokenWall":
                    if (Now < _wallReadyAt)
                        return _wall != null && !_wall.Down && Now < _wallUntil ? "Your wall still stands."
                            : $"Your wall rises again in {Math.Ceiling((_wallReadyAt - Now) / 1000.0)} s.";
                    if (WallSquares(pos).Count == 0)
                        return "There's no room for a wall there.";
                    break;
                case "Ka":
                    _ka.RemoveAll(k => k.World != World);
                    if (_ka.Count == 0 && Now < _kaReadyAt)
                        return $"Your ka rest for {Math.Ceiling((_kaReadyAt - Now) / 1000.0)} s more.";
                    break;
            }
            return null;
        }

        private void DuatAbility(Position pos, int hpBefore, ref TickTime time)
        {
            if (World == null)
                return;
            var item = Inventory[1];
            switch (item?.RelicPower)
            {
                case "TurningHours":
                    TurningHours(item, pos);
                    break;
                case "StarForge":
                    StarForge(item, pos);
                    break;
                case "Weighing":
                    Weighing(hpBefore);
                    break;
                case "BrokenWall":
                    RaiseWall(pos);
                    break;
                case "Ka":
                    ToggleKa();
                    break;
            }
        }

        // the ability's projectile with this index, fired by the server from `from`, at an
        // ability shot's damage (Attack, and half Wisdom's share, as PlayerShoot's for slot 1)
        private void DuatShoot(Item item, int index, Position from, IEnumerable<float> angles)
        {
            if (World == null || item == null || item.Projectiles.Length <= index)
                return;
            var desc = item.Projectiles[index];
            var mult = Stats.GetAttackMult() * AbilityWisMult(true);
            var shots = new List<ServerPlayerShoot>();
            foreach (var angle in angles)
            {
                var roll = Random.Shared.Next(desc.MinDamage, desc.MaxDamage + 1);
                shots.Add(new ServerPlayerShoot(Id, GetNextBulletId(1, true), item.ObjectType, from, angle, (int)(roll * mult), desc));
            }
            World.BroadcastServerPlayerShoot(shots, this);
        }

        // --- the Star of the Turning Hours ---

        // the Hour Keeper's flower poured out where the star was cast, staying there as you move:
        // HourStreams streams of its golden loops, a wave every HourPourMs (thirty sparks), each shot
        // turning a whole circle in its life (<TurnRate>) and coming back, the streams turning
        // clockwise as they pour; the first petal's tip towards where it was aimed (a shot turning
        // clockwise circles to its right)
        private const int HourStreams = 6, HourWaves = 5, HourPourMs = 100;
        private const float HourTurn = 7 * MathF.PI / 180;

        private void TurningHours(Item item, Position aim)
        {
            var at = new Position(X, Y);
            var start = MathF.Atan2(aim.Y - Y, aim.X - X) - MathF.PI / 2;
            DuatShoot(item, 0, at, Ring(HourStreams, start));
            for (var w = 1; w < HourWaves; w++)
            {
                var a = start + w * HourTurn;
                After(w * HourPourMs, (world, t) => DuatShoot(item, 0, at, Ring(HourStreams, a)));
            }
        }

        // --- the Cannon of the Star-Forge ---

        // the Starwright's hammer: you brace (paralysed) for ForgeBraceMs while its cone glows on
        // the ground where it's aimed; then four waves of sparks roll out along it, eighty degrees
        // wide, each wave's between the last one's (42 sparks of 90, about 7,200 on a boss you stand
        // on for a maxed Pirate)
        private const int ForgeBraceMs = 500, ForgeWaveMs = 160, ForgeWaves = 4, ForgeSparks = 11;
        private const float ForgeWidth = 80 * MathF.PI / 180, ForgeReach = 9.9f;

        private void StarForge(Item item, Position aim)
        {
            var a = MathF.Atan2(aim.Y - Y, aim.X - X);
            ApplyConditionEffect(ConditionEffectIndex.Paralyzed, ForgeBraceMs);
            BetweenFx(LookForgeCone, new Position(X, Y), ForgeReach, Ember, ForgeBraceMs, Degrees(MathF.Cos(a), MathF.Sin(a)));
            var inc = ForgeWidth / (ForgeSparks - 1);
            for (var k = 0; k < ForgeWaves; k++)
            {
                // each wave's sparks between the last one's: eleven, then ten
                var first = a - ForgeWidth / 2 + (k % 2 == 0 ? 0 : inc / 2);
                var count = ForgeSparks - k % 2;
                After(ForgeBraceMs + k * ForgeWaveMs, (w, t) =>
                    DuatShoot(item, 0, new Position(X, Y), Enumerable.Range(0, count).Select(i => first + i * inc)));
            }
        }

        // --- the Seal of the Weighing ---

        // its Feather each time (its <Activate>s: Damaging, Speedy, Wisdom and a heal for everyone
        // near); used under HeartBelow of your health, with the heart ready, its Heart as well: you're
        // healed to full, with more Vitality and health, Damaging and Armored, for HeartMs; then the
        // heart rests HeartRestMs
        private const double HeartBelow = 0.3;
        private const int HeartMs = 6000, HeartRestMs = 30000, HeartVit = 20, HeartHp = 200;
        private long _heartReadyAt;

        private void Weighing(int hpBefore)
        {
            if (hpBefore >= Stats[0] * HeartBelow)
                return;
            if (Now < _heartReadyAt)
            {
                SendInfo($"The heart rests: {Math.Ceiling((_heartReadyAt - Now) / 1000.0)} s more.");
                return;
            }
            _heartReadyAt = Now + HeartRestMs;
            BoostFor(StatDataType.Vitality, HeartVit, HeartMs);
            BoostFor(StatDataType.MaximumHealth, HeartHp, HeartMs);
            Health = Stats[0];
            ApplyConditionEffect(ConditionEffectIndex.Damaging, HeartMs);
            ApplyConditionEffect(ConditionEffectIndex.Armored, HeartMs);
            BetweenFx(LookHeart, new Position(X, Y), 3, HeartRed, HeartMs);
        }

        // `amount` more of a stat for `ms`, as a StatBoostSelf does
        private void BoostFor(StatDataType stat, int amount, int ms)
        {
            var idx = StatsManager.GetStatIndex(stat);
            Stats.Boost.ActivateBoost[idx].Push(amount, false);
            Stats.Boost.ExtendBoostCondition(idx, ms);
            Stats.ReCalculateValues();
            World.StartNewTimer(ms, (world, t) =>
            {
                Stats.Boost.ActivateBoost[idx].Pop(amount, false);
                Stats.ReCalculateValues();
            });
        }

        // --- the Shield of the Broken Wall ---

        // a wall of Oryx's marble WallWidth squares across where it's aimed, a square in front of
        // you; nothing shoots through it, yours or theirs, and it holds back WallHolds of monsters'
        // damage, each shot's less its WallDefense (as a player's defense takes it: never below a
        // tenth, all of it from a shot that pierces armour), falling after WallMs; the shield can
        // raise another WallRestMs after it's gone. Broken, each of its squares fires the shield's
        // shot at the enemy with the most health near it, WallShards of them one after another
        // down the same straight line
        private const int WallHolds = 800, WallDefense = 40, WallMs = 8000, WallRestMs = 3000;
        private const int WallShards = 3, WallShardMs = 120;
        private const float WallTargetReach = 15;
        private const float WallAhead = 1.5f;
        private WardenWall _wall;
        private long _wallUntil, _wallReadyAt;

        // the squares of a wall aimed at `aim`: across the aim, the middle one WallAhead in front,
        // those that can be stood on and aren't ours already
        private List<(int X, int Y)> WallSquares(Position aim)
        {
            var squares = new List<(int, int)>();
            if (World == null)
                return squares;
            var (dx, dy) = (aim.X - X, aim.Y - Y);
            var len = MathF.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f)
                (dx, dy, len) = (1, 0, 1);
            (dx, dy) = (dx / len, dy / len);
            // across, a whole square a step: straight across, or diagonally (a square's corner to
            // the next) for an aim nearer a diagonal, so the squares always join
            var (px, py) = (-dy, dx);
            var most = MathF.Max(MathF.Abs(px), MathF.Abs(py));
            (px, py) = (MathF.Round(px / most), MathF.Round(py / most));
            var (cx, cy) = (X + dx * WallAhead, Y + dy * WallAhead);
            var own = ((int)X, (int)Y);
            foreach (var s in new[] { 0, -1, 1 })
            {
                var sq = ((int)MathF.Floor(cx + px * s), (int)MathF.Floor(cy + py * s));
                if (sq == own || squares.Contains(sq) || !World.IsPassableAt(sq.Item1 + 0.5, sq.Item2 + 0.5, Z))
                    continue;
                squares.Add(sq);
            }
            return squares;
        }

        private void RaiseWall(Position aim)
        {
            if (!GameServer.Resources.GameData.IdToObjectType.TryGetValue(WallStone.ObjectId, out var type))
                return;
            var wall = new WardenWall(WallHolds);
            foreach (var (x, y) in WallSquares(aim))
            {
                var stone = new WallStone(this, type, wall, WallMs);
                stone.Move(x + 0.5f, y + 0.5f);
                stone.Z = Z;
                World.EnterWorld(stone);
                wall.Stones.Add(stone);
                BetweenFx(LookWallRise, new Position(x + 0.5f, y + 0.5f), 0.5f, WardGlow);
            }
            if (wall.Stones.Count == 0)
                return;
            _wall = wall;
            _wallUntil = Now + WallMs;
            _wallReadyAt = _wallUntil + WallRestMs;
            After(WallMs, (w, t) => WallGone(wall, false));
        }

        // a monster's shot stopped on a square of our wall: what it would have done comes off it
        internal void WallHit(WallStone stone, ValidatedProjectile shot)
        {
            var wall = stone.Wall;
            if (wall.Down || !wall.Stopped.Add((shot.ObjectId, shot.BulletId)))
                return;
            var desc = shot.ProjectileDesc;
            wall.Left -= desc != null && desc.ArmorPiercing ? shot.Damage : Math.Max(shot.Damage / 10, shot.Damage - WallDefense);
            if (wall.Left <= 0)
            {
                WallGone(wall, true);
                return;
            }
            BetweenFx(LookWallStruck, new Position(stone.X, stone.Y), 0.5f, WardGlow, 0, wall.Left * 100 / WallHolds);
        }

        private void WallGone(WardenWall wall, bool broken)
        {
            if (wall.Down)
                return;
            wall.Down = true;
            // where it stood: shots on it are told by whoever sees them, so we may be gone by then
            var stood = wall.Stones.Select(s => s.World).FirstOrDefault(w => w != null);
            foreach (var stone in wall.Stones)
                if (stone.World != null)
                {
                    BetweenFx(LookWallGone, new Position(stone.X, stone.Y), 0.5f, WardGlow, 0, broken ? 1 : 0);
                    stone.World.LeaveWorld(stone);
                }
            if (broken && wall == _wall)
                _wallReadyAt = Now + WallRestMs;
            if (broken && stood != null && stood == World)
                WallShatters(wall);
        }

        // the broken wall's squares fire on the enemy with the most health near it, each down its own
        // straight line, from half a square out (clients that still have the square stop a shot
        // inside it), the first a moment after the squares are gone
        private void WallShatters(WardenWall wall)
        {
            var item = Inventory[1];
            if (World == null || item?.RelicPower != "BrokenWall" || item.Projectiles.Length == 0 || wall.Stones.Count == 0)
                return;
            var (mx, my) = (wall.Stones.Average(s => s.X), wall.Stones.Average(s => s.Y));
            var target = EnemiesNear(mx, my, WallTargetReach)
                .Where(e => !e.HasConditionEffect(ConditionEffectIndex.Invincible))
                .OrderByDescending(e => e.Health).FirstOrDefault();
            if (target == null)
                return;
            var lines = wall.Stones.Select(s =>
            {
                var a = MathF.Atan2(target.Y - s.Y, target.X - s.X);
                return (From: new Position(s.X + MathF.Cos(a) * 0.5f, s.Y + MathF.Sin(a) * 0.5f), Angle: a);
            }).ToList();
            for (var n = 0; n < WallShards; n++)
                After(WallShardMs * (n + 1), (w, t) =>
                {
                    foreach (var (from, angle) in lines)
                        DuatShoot(item, 0, from, new[] { angle });
                });
        }

        // --- the Scroll of the Ka ---

        // two of your ka step out beside you (KaClone), keeping close as you move and firing what
        // your weapon fires, at half its damage; they drink KaMpPerSecond of your mana a second, none
        // coming back while they're out (CanRegenerateMana) and nothing else raising it either
        // (KaHoldsMana, in the Mana setter: pets, potions, heals), and used again, the scroll sends
        // them back. Out of mana, they fade and it rests KaRestMs
        private const int KaMpPerSecond = 10, KaRestMs = 8000;
        private readonly List<KaClone> _ka = new List<KaClone>();
        private long _kaReadyAt;
        private double _kaDrain;

        // where the clones face: where we last shot
        public float KaFacing { get; private set; }

        // the ka are out: nothing raises our mana (heals skip us rather than show what they don't give)
        public bool ManaHeld => _ka.Count > 0;

        // the mana to set: never more than we have while the ka are out
        private int KaHoldsMana(int value)
        {
            if (!ManaHeld)
                return value;
            var now = _mp.GetValue();
            return value > now ? now : value;
        }

        private void ToggleKa()
        {
            _ka.RemoveAll(k => k.World != World);
            if (_ka.Count > 0)
            {
                KaBack(false);
                return;
            }
            if (!GameServer.Resources.GameData.IdToObjectType.TryGetValue(KaClone.ObjectId, out var type))
                return;
            _kaDrain = 0;
            foreach (var side in new[] { -1, 1 })
            {
                var ka = new KaClone(this, type, side);
                var (x, y) = ka.Place();
                ka.Move(x, y);
                ka.Z = Z;
                World.EnterWorld(ka);
                _ka.Add(ka);
                BetweenFx(LookKa, new Position(x, y), 1, KaViolet, 0, 1);
            }
        }

        private void KaBack(bool spent)
        {
            foreach (var ka in _ka)
                if (ka.World != null)
                {
                    if (ka.World == World)
                        BetweenFx(LookKa, new Position(ka.X, ka.Y), 1, KaViolet, 0, 0);
                    ka.World.LeaveWorld(ka);
                }
            _ka.Clear();
            if (spent)
            {
                _kaReadyAt = Now + KaRestMs;
                SendInfo($"Your mana is spent and your ka fade: the scroll rests for {KaRestMs / 1000} s.");
            }
        }

        // a weapon shot of ours: the ka fire it too, from where they stand, at the enemy it's going for
        // (KaTarget), or alongside it when there's none
        private void KaShoot(Item item, Position start, float angle, ProjectileDesc desc, int damage)
        {
            KaFacing = angle;
            if (_ka.Count == 0 || World == null || item == null)
                return;
            var target = KaTarget(start, angle, desc);
            var shots = new List<ServerPlayerShoot>();
            foreach (var ka in _ka)
                if (ka.World == World)
                {
                    var from = new Position(start.X - X + ka.X, start.Y - Y + ka.Y);
                    var a = target != null ? MathF.Atan2(target.Y - from.Y, target.X - from.X) : angle;
                    shots.Add(new ServerPlayerShoot(Id, GetNextBulletId(1, true), item.ObjectType, from, a, damage / 2, desc));
                }
            if (shots.Count > 0)
                World.BroadcastServerPlayerShoot(shots, this);
        }

        // the enemy a shot from `start` along `angle` is going for: the nearest within KaAimWidth of
        // its line, within its reach (or up to a square behind where it starts, as when we stand on it)
        private const float KaAimWidth = 1.5f;

        private Enemy KaTarget(Position start, float angle, ProjectileDesc desc)
        {
            var reach = desc.Speed / 10000f * desc.LifetimeMS;
            var (dx, dy) = (MathF.Cos(angle), MathF.Sin(angle));
            Enemy best = null;
            var nearest = float.MaxValue;
            foreach (var e in EnemiesNear(start.X, start.Y, reach + KaAimWidth))
            {
                var (ex, ey) = (e.X - start.X, e.Y - start.Y);
                var along = ex * dx + ey * dy;
                if (along > -1 && along <= reach && along < nearest && MathF.Abs(ey * dx - ex * dy) <= KaAimWidth)
                    (best, nearest) = (e, along);
            }
            return best;
        }

        private void DuatTick(ref TickTime time)
        {
            if (_ka.Count == 0)
                return;
            // gone with us out of the world, the scroll taken off, or dead
            if (_ka.Any(k => k.World != World) || Inventory[1]?.RelicPower != "Ka" || Health <= 0)
            {
                KaBack(false);
                return;
            }
            _kaDrain += time.ElapsedMsDelta * KaMpPerSecond / 1000.0;
            var take = (int)_kaDrain;
            if (take <= 0)
                return;
            _kaDrain -= take;
            if (Mana <= take)
            {
                Mana = 0;
                KaBack(true);
                return;
            }
            Mana -= take;
        }

        // --- the Essence Stabilizer ---

        public const string DuatStabilizer = "Essence Stabilizer";

        // used (it's spent by then): the account's Cosmic Anvil stable for good, its corruptions going
        // up more often (Corruption.Roll's `stable`)
        private void DuatConsumed(Item item)
        {
            if (item.ObjectId != DuatStabilizer || Client.Account.AnvilStable)
                return;
            Client.Account.AnvilStable = true;
            Client.Account.FlushAsync();
            BetweenFx(LookStable, new Position(X, Y), 2, KaViolet);
            SendInfo("The essence is still at last. Your Cosmic Anvil is stable: corruptions now go up two times in three.");
        }
    }
}
