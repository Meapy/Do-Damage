using System;
using System.Collections.Generic;
using System.Linq;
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
    // <Activate duration invuln guardPercent reflectPercent blades impactDamage radius lanceDamage maxDistance>Judgement</Activate>
    // (the Vaelith's wings, on the item's <Cooldown>, which the server holds them to): the Vaelith
    // folds their wings round them for `duration`. For the first `invuln` seconds nothing hurts
    // them (Invulnerable); after that every hit takes `guardPercent` less (after defense,
    // forcefields and Frontline). All the while the wings catch every blow (a shot or a monster's
    // touch, not hurting ground), unhurt or not: up to ReturnMax of them, the hardest kept. When
    // the time is up the wings fly open: a burst of `impactDamage` within `radius`, `blades` lances
    // fanned LanceFanDegrees apart towards where they aimed as they cast, each for `lanceDamage`,
    // and every blow caught thrown back as a lance at whoever dealt it (where it stands now, or
    // where it was if it's gone) for `reflectPercent` of the blow's own damage (before the
    // Vaelith's defense), at most ReturnCap lances' worth. Each lance flies `maxDistance` tiles
    // (further for a thrown-back one, to reach its mark, up to ReturnReachMax), stopped by a wall,
    // at LanceSpeed, and strikes every enemy within LanceWidth of its way once.
    //
    // So nothing moves and nothing circles: the Vaelith takes the pack's fire on their wings and
    // gives the same shots back, and the harder they hit, the harder it comes back.
    //
    // The folded wings are a stat (StatDataType.Wings: the lances ready + 16 x tier + 256 x
    // guardPercent; 0 open), sent to everyone, so the Rust client draws them folded with the lances
    // fanned behind and predicts the cut (particles/judgement.rs, game.rs; while Invulnerable it
    // shows nothing taken by itself). The folding, the opening and the lances are Relic looks:
    // LOOK_FOLD (Duration how long, ObjectType the tier), LOOK_UNFOLD (pos1 where, pos2.x the radius,
    // ObjectType the tier), LOOK_LANCES (pos1 where they fly from, pos2.x their reach, Duration the
    // first lance's heading in degrees, ObjectType the tier + 16 x the lances + 256 fanned); each
    // thrown-back lance is a LOOK_LANCES of its own.
    public partial class Player
    {
        public const int WingsSlotType = 136;
        public const int LOOK_FOLD = 74, LOOK_UNFOLD = 75, LOOK_LANCES = 76;
        public const int FoldDefaultMs = 2000;
        public const int LanceMax = 12;
        // the blows the wings keep to throw back, and the most one can deal (in the wings' own lances)
        public const int ReturnMax = 12;
        public const int ReturnCap = 4;
        public const float LanceReach = 7.5f, LanceSpeed = 18f, LanceWidth = 0.65f;
        public const float LanceFanDegrees = 9;
        // lances thrown back at one foe, this far apart; and the furthest one flies to reach it
        public const float ReturnFanDegrees = 2;
        public const float ReturnReachMax = 12;
        // a world in open air (the Crucible's sky): lances fly over its gaps (as TurretShots)
        private const byte OpenAirBackground = 9;

        // the wings' colours by tier (Fledgling to the Apex); judgement.rs knows them too
        public static readonly uint[] WingColors =
        {
            0xFFD8CCB8, 0xFFF4F6FF, 0xFFE0A870, 0xFFDCE8FF, 0xFFFFD050,
            0xFFFF9A70, 0xFFFFE890, 0xFFA890FF, 0xFFFF8A3C,
        };

        // A blow the wings caught: who dealt it, where they were, and its damage.
        public sealed class Caught
        {
            public int SourceId;
            public float X, Y;
            public int Damage;
        }

        // The wings while folded.
        private sealed class Fold
        {
            public World World;
            public int Lances, Percent, Reflect, LanceDamage, BurstDamage, Tier;
            public float Radius, Reach, Aim;
            public uint Color;
            public long Until;
            public readonly List<Caught> Caught = new List<Caught>();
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

        // What a blow of `dmg` comes back as: `percent` of it, at most ReturnCap lances' worth.
        public static int ReturnDamage(int dmg, int percent, int lanceDamage) =>
            dmg <= 0 || percent <= 0 ? 0 : Math.Min((dmg * percent + 50) / 100, ReturnCap * Math.Max(lanceDamage, 1));

        // A blow caught: kept with the rest, up to ReturnMax; with the wings full, it takes the
        // weakest one's place if it's harder.
        public static void CatchBlow(List<Caught> caught, Caught blow)
        {
            if (blow.Damage <= 0)
                return;
            if (caught.Count < ReturnMax)
            {
                caught.Add(blow);
                return;
            }
            var weakest = 0;
            for (var i = 1; i < caught.Count; i++)
                if (caught[i].Damage < caught[weakest].Damage)
                    weakest = i;
            if (blow.Damage > caught[weakest].Damage)
                caught[weakest] = blow;
        }

        // The lances' headings, radians: fanned towards `aim` (centred on it) `degrees` apart, or
        // all round.
        public static float[] LanceHeadings(int n, float aim, bool fanned, float degrees = LanceFanDegrees)
        {
            n = Math.Clamp(n, 0, LanceMax);
            var out_ = new float[n];
            for (var i = 0; i < n; i++)
                out_[i] = fanned
                    ? aim + (i - (n - 1) / 2f) * degrees * MathF.PI / 180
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
            // folded already (the cooldown should never let it): nothing, the cast given back
            if (_fold != null && _fold.World == world)
            {
                Mana = Math.Min(Mana + item.MpCost, Stats[1]);
                return;
            }

            var aim = MathF.Atan2(target.Y - Y, target.X - X);
            // an untiered pair of wings looks as grand as the last tier
            var tier = item.Tier < 0 ? WingColors.Length - 1 : Math.Clamp(item.Tier, 0, WingColors.Length - 1);
            var color = eff.Color != 0 && eff.Color != uint.MaxValue ? eff.Color | 0xFF000000 : WingColors[tier];
            var ms = eff.DurationMS > 0 ? eff.DurationMS : FoldDefaultMs;
            _fold = new Fold
            {
                World = world,
                Lances = Math.Clamp(eff.Blades, 0, LanceMax),
                Percent = Math.Clamp(eff.GuardPercent, 0, 90),
                Reflect = Math.Max(0, eff.ReflectPercent),
                LanceDamage = AbilityDamage(eff.LanceDamage),
                BurstDamage = AbilityDamage(eff.ImpactDamage),
                Tier = tier,
                Radius = eff.Radius > 0 ? eff.Radius : 2.5f,
                Reach = eff.MaximumDistance > 0 ? eff.MaximumDistance : LanceReach,
                Aim = aim,
                Color = color,
                Until = Now + ms,
            };
            if (eff.InvulnMS > 0)
                ApplyConditionEffect(ConditionEffectIndex.Invulnerable, Math.Min(eff.InvulnMS, ms));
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

        // A hit of `dmg` (after defense) on folded wings: what gets through.
        public int WingsGuard(int dmg)
        {
            var fold = _fold;
            if (fold == null || dmg <= 0 || World != fold.World)
                return dmg;
            return GuardedDamage(dmg, fold.Percent);
        }

        // A blow of `raw` damage (before defense) on folded wings, from `src` (or from (x, y) when
        // it's gone): caught, to be thrown back. Hurt or not: the Invulnerable start catches too.
        public void WingsCatch(int raw, Entity src, float x, float y)
        {
            var fold = _fold;
            if (fold == null || raw <= 0 || World != fold.World)
                return;
            if (src != null)
                (x, y) = (src.X, src.Y);
            CatchBlow(fold.Caught, new Caught { SourceId = src?.Id ?? 0, X = x, Y = y, Damage = raw });
            // a Realmforged pair's Long Night: each blow counts twice (Player.Realmforged.cs)
            if (RealmCatchTwice)
            {
                CatchBlow(fold.Caught, new Caught { SourceId = src?.Id ?? 0, X = x, Y = y, Damage = raw });
                RealmNightCatch();
            }
            Wings = WingsStat(fold.Lances + fold.Caught.Count, fold.Tier, fold.Percent);
        }

        // The wings fly open: the burst round the Vaelith, the lances towards `aim`, then every
        // blow caught thrown back.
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
                Duration = fold.Caught.Count,
                ObjectType = (ushort)fold.Tier,
                SourceId = Id,
            }, ref from);
            if (fold.BurstDamage > 0)
                foreach (var e in EnemiesNear(from.X, from.Y, fold.Radius))
                {
                    var enemy = e;
                    After(1, (w, t) => RelicDamage(enemy, fold.BurstDamage, ref t, false));
                }

            if (fold.Lances > 0)
                Volley(fold, from, LanceHeadings(fold.Lances, aim, true), fold.Reach, fold.LanceDamage, true);

            // the blows caught, thrown back at who dealt them, those from one foe side by side
            foreach (var group in fold.Caught.GroupBy(c => c.SourceId == 0 ? -1 - fold.Caught.IndexOf(c) : c.SourceId))
            {
                var blows = group.ToList();
                var (tx, ty) = (blows[^1].X, blows[^1].Y);
                if (group.Key > 0 && world.GetEntity(group.Key) is Enemy foe && !foe.Dead)
                    (tx, ty) = (foe.X, foe.Y);
                var dist = MathF.Sqrt((tx - from.X) * (tx - from.X) + (ty - from.Y) * (ty - from.Y));
                var heading = dist > 0.01f ? MathF.Atan2(ty - from.Y, tx - from.X) : aim;
                var reach = Math.Clamp(dist + 1, fold.Reach, Math.Max(fold.Reach, ReturnReachMax));
                var headings = LanceHeadings(blows.Count, heading, true, ReturnFanDegrees);
                for (var i = 0; i < blows.Count; i++)
                    Volley(fold, from, new[] { headings[i] }, reach, ReturnDamage(blows[i].Damage, fold.Reflect, fold.LanceDamage));
            }
        }

        // Lances flying out from `from` along `headings`, `reach` tiles, each striking every enemy in
        // its way once for `damage`; one look for them all, fanned LanceFanDegrees apart (or one).
        private void Volley(Fold fold, Position from, float[] headings, float reach, int damage, bool own = false)
        {
            var world = World;
            if (headings.Length == 0)
                return;
            var degrees = (int)MathF.Round(headings[0] * 180 / MathF.PI);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = from,
                Pos2 = new Position(reach, LOOK_LANCES),
                Color = new ARGB(fold.Color),
                Duration = ((degrees % 360) + 360) % 360,
                ObjectType = LanceLookCode(fold.Tier, headings.Length, true),
                SourceId = Id,
            }, ref from);
            if (damage <= 0)
                return;
            foreach (var a in headings)
            {
                var len = LanceLength(from.X, from.Y, a, reach, LanceBlocked);
                if (len < 0.3f)
                    continue;
                var (ex, ey) = (from.X + MathF.Cos(a) * len, from.Y + MathF.Sin(a) * len);
                foreach (var e in EnemiesNear(from.X + (ex - from.X) / 2, from.Y + (ey - from.Y) / 2, len / 2 + LanceWidth))
                {
                    if (!TidePearl.OnWay(from.X, from.Y, ex, ey, e.X, e.Y, LanceWidth, out var u))
                        continue;
                    var enemy = e;
                    After(Math.Max(1, (int)(u * len / LanceSpeed * 1000)), (w, t) =>
                    {
                        RelicDamage(enemy, damage, ref t, false);
                        // the wings' own lances: a Realmforged pair's Starfall (Player.Realmforged.cs)
                        if (own)
                            RealmLanceHit(enemy);
                    });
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
