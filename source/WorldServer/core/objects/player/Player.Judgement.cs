using System;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Vaelith: the Wings of Judgement.
    //
    // <Activate duration guardPercent blades impactDamage radius lanceDamage maxDistance>Judgement</Activate>
    // (the Vaelith's wings): the Vaelith folds their wings round them for `duration` and stands
    // their ground. While folded, every hit takes `guardPercent` less (after defense, forcefields
    // and Frontline), and each blow the wings take (a shot or a monster's touch, not hurting
    // ground) becomes one more lance, up to PlumeMax more. When the time is up the wings fly open:
    // a burst of `impactDamage` within `radius`, and `blades` lances, plus one for each blow taken,
    // fanned LanceFanDegrees apart towards where they aimed as they cast. Casting again while
    // folded opens them at once towards the new aim, and costs nothing (the MP comes back). Each
    // lance flies `maxDistance` tiles (stopped by a wall) at LanceSpeed and strikes every enemy
    // within LanceWidth of its way once for `lanceDamage`.
    //
    // So nothing moves and nothing circles: the Vaelith takes the pack's fire on their wings and
    // gives it back as a volley, and the more they dare to take, the more comes back.
    //
    // The folded wings are a stat (StatDataType.Wings: the lances ready + 16 x tier + 256 x
    // guardPercent; 0 open), sent to everyone, so the Rust client draws them folded with the lances
    // fanned behind and predicts the cut (particles/judgement.rs, game.rs). The folding, the
    // opening and the lances are Relic looks: LOOK_FOLD (Duration how long, ObjectType the tier),
    // LOOK_UNFOLD (pos1 where, pos2.x the radius, ObjectType the tier), LOOK_LANCES (pos1 where they
    // fly from, pos2.x their reach, Duration the first lance's heading in degrees, ObjectType the
    // tier + 16 x the lances + 256 fanned).
    public partial class Player
    {
        public const int WingsSlotType = 136;
        public const int LOOK_FOLD = 74, LOOK_UNFOLD = 75, LOOK_LANCES = 76;
        public const int FoldDefaultMs = 1200;
        public const int PlumeMax = 3;
        public const int LanceMax = 12;
        public const float LanceReach = 7.5f, LanceSpeed = 18f, LanceWidth = 0.65f;
        public const float LanceFanDegrees = 9;
        // a world in open air (the Crucible's sky): lances fly over its gaps (as TurretShots)
        private const byte OpenAirBackground = 9;

        // the wings' colours by tier (Fledgling to the Apex); judgement.rs knows them too
        public static readonly uint[] WingColors =
        {
            0xFFD8CCB8, 0xFFF4F6FF, 0xFFE0A870, 0xFFDCE8FF, 0xFFFFD050,
            0xFFFF9A70, 0xFFFFE890, 0xFFA890FF, 0xFFFF8A3C,
        };

        // The wings while folded.
        private sealed class Fold
        {
            public World World;
            public int Lances, Plumes, Percent, LanceDamage, BurstDamage, Tier;
            public float Radius, Reach, Aim;
            public uint Color;
            public long Until;
        }

        private Fold _fold;
        private StatTypeValue<int> _wings;
        // the folded wings (lances ready + 16 x tier + 256 x percent off; 0 when open)
        public int Wings
        {
            get => _wings.GetValue();
            private set => _wings.SetValue(value);
        }

        // The stat for folded wings.
        public static int WingsStat(int lances, int tier, int percent) =>
            Math.Clamp(lances, 0, 15) + 16 * Math.Clamp(tier, 0, 15) + 256 * Math.Clamp(percent, 0, 90);

        // What a hit of `dmg` leaves with `percent` taken off, rounded as ShieldedDamage is.
        public static int GuardedDamage(int dmg, int percent) =>
            dmg <= 0 || percent <= 0 ? dmg : dmg - (dmg * percent + 50) / 100;

        // How many lances fly: the wings' own and one for each blow taken, up to PlumeMax of those.
        public static int LanceCount(int lances, int blows) =>
            Math.Clamp(lances + Math.Clamp(blows, 0, PlumeMax), 0, LanceMax);

        // The lances' headings, radians: fanned towards `aim` (centred on it), or all round.
        public static float[] LanceHeadings(int n, float aim, bool fanned)
        {
            n = Math.Clamp(n, 0, LanceMax);
            var out_ = new float[n];
            for (var i = 0; i < n; i++)
                out_[i] = fanned
                    ? aim + (i - (n - 1) / 2f) * LanceFanDegrees * MathF.PI / 180
                    : aim + i * MathF.PI * 2 / n;
            return out_;
        }

        // The look's ObjectType for a volley of lances.
        public static ushort LanceLookCode(int tier, int lances, bool fanned) =>
            (ushort)(Math.Clamp(tier, 0, 15) + 16 * Math.Clamp(lances, 0, 15) + (fanned ? 256 : 0));

        private void AEJudgement(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            var world = World;
            if (world == null)
                return;
            var aim = MathF.Atan2(target.Y - Y, target.X - X);
            // folded already: open them now, towards the new aim, the cast given back
            if (_fold != null && _fold.World == world)
            {
                Mana = Math.Min(Mana + item.MpCost, Stats[1]);
                Unfold(aim);
                return;
            }

            // an untiered pair of wings looks as grand as the last tier
            var tier = item.Tier < 0 ? WingColors.Length - 1 : Math.Clamp(item.Tier, 0, WingColors.Length - 1);
            var color = eff.Color != 0 && eff.Color != uint.MaxValue ? eff.Color | 0xFF000000 : WingColors[tier];
            var ms = eff.DurationMS > 0 ? eff.DurationMS : FoldDefaultMs;
            _fold = new Fold
            {
                World = world,
                Lances = Math.Clamp(eff.Blades, 0, LanceMax),
                Percent = Math.Clamp(eff.GuardPercent, 0, 90),
                LanceDamage = eff.LanceDamage,
                BurstDamage = eff.ImpactDamage,
                Tier = tier,
                Radius = eff.Radius > 0 ? eff.Radius : 2.5f,
                Reach = eff.MaximumDistance > 0 ? eff.MaximumDistance : LanceReach,
                Aim = aim,
                Color = color,
                Until = Now + ms,
            };
            Wings = WingsStat(_fold.Lances, tier, _fold.Percent);
            var at = new Position(X, Y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = at,
                Pos2 = new Position(_fold.Percent, LOOK_FOLD),
                Color = new ARGB(color),
                Duration = ms,
                ObjectType = (ushort)tier,
                SourceId = Id,
            }, ref at);
        }

        // Every tick: the wings fly open when their time is up. Gone (without a volley) if the
        // Vaelith dies or leaves the world.
        private void FoldTick(ref TickTime time)
        {
            var fold = _fold;
            if (fold == null)
                return;
            if (World != fold.World || Dead)
            {
                _fold = null;
                Wings = 0;
                return;
            }
            if (Now >= fold.Until)
                Unfold(fold.Aim);
        }

        // A hit of `dmg` on folded wings: what gets through, and (a blow, not the ground) one more
        // lance for the volley.
        public int WingsGuard(int dmg, bool blow)
        {
            var fold = _fold;
            if (fold == null || dmg <= 0 || World != fold.World)
                return dmg;
            if (blow && fold.Plumes < PlumeMax)
            {
                fold.Plumes++;
                Wings = WingsStat(LanceCount(fold.Lances, fold.Plumes), fold.Tier, fold.Percent);
            }
            return GuardedDamage(dmg, fold.Percent);
        }

        // The wings fly open: the burst round the Vaelith, then the lances towards `aim`.
        private void Unfold(float aim)
        {
            var fold = _fold;
            _fold = null;
            Wings = 0;
            var world = World;
            if (fold == null || world == null || world != fold.World)
                return;
            var from = new Position(X, Y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = from,
                Pos2 = new Position(fold.Radius, LOOK_UNFOLD),
                Color = new ARGB(fold.Color),
                Duration = fold.Plumes,
                ObjectType = (ushort)fold.Tier,
                SourceId = Id,
            }, ref from);
            if (fold.BurstDamage > 0)
                foreach (var e in EnemiesNear(from.X, from.Y, fold.Radius))
                {
                    var enemy = e;
                    After(1, (w, t) => RelicDamage(enemy, fold.BurstDamage, ref t, false));
                }

            var n = LanceCount(fold.Lances, fold.Plumes);
            if (n <= 0)
                return;
            var headings = LanceHeadings(n, aim, true);
            var degrees = (int)MathF.Round(headings[0] * 180 / MathF.PI);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = from,
                Pos2 = new Position(fold.Reach, LOOK_LANCES),
                Color = new ARGB(fold.Color),
                Duration = ((degrees % 360) + 360) % 360,
                ObjectType = LanceLookCode(fold.Tier, n, true),
                SourceId = Id,
            }, ref from);
            var damage = fold.LanceDamage;
            if (damage <= 0)
                return;
            foreach (var a in headings)
            {
                var len = LanceLength(from.X, from.Y, a, fold.Reach, LanceBlocked);
                if (len < 0.3f)
                    continue;
                var (ex, ey) = (from.X + MathF.Cos(a) * len, from.Y + MathF.Sin(a) * len);
                foreach (var e in EnemiesNear(from.X + (ex - from.X) / 2, from.Y + (ey - from.Y) / 2, len / 2 + LanceWidth))
                {
                    if (!TidePearl.OnWay(from.X, from.Y, ex, ey, e.X, e.Y, LanceWidth, out var u))
                        continue;
                    var enemy = e;
                    After(Math.Max(1, (int)(u * len / LanceSpeed * 1000)), (w, t) => RelicDamage(enemy, damage, ref t, false));
                }
            }
        }

        // What stops a lance: off the map, no ground, or something standing on the square.
        private bool LanceBlocked(float x, float y)
        {
            var world = World;
            if (!world.Map.Contains((int)x, (int)y))
                return true;
            var tile = world.GroundTile((int)x, (int)y);
            if (!tile.Exists || tile.TileId == 0xff)
                return world.Background != OpenAirBackground;
            return tile.ObjType != 0 && tile.ObjDesc != null && (tile.ObjDesc.EnemyOccupySquare || tile.ObjDesc.FullOccupy || tile.ObjDesc.OccupySquare);
        }

        // How far a lance from (x, y) heading `a` flies before something stops it.
        public static float LanceLength(float x, float y, float a, float reach, Func<float, float, bool> blocked)
        {
            var (ux, uy) = (MathF.Cos(a), MathF.Sin(a));
            for (var d = 0.25f; d <= reach + 0.001f; d += 0.25f)
                if (blocked(x + ux * d, y + uy * d))
                    return Math.Max(0, d - 0.25f);
            return reach;
        }
    }
}
