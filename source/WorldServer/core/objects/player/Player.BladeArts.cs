using System;
using System.Linq;
using System.Numerics;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Blademaster: four cuts, chosen by how their feet move, and Thousand Cuts.
    //
    // <Activate impactDamage totalDamage radius maxDistance>BladeArts</Activate> (the Blademaster's
    // jackets, always their first Activate): a quick cut, past defense, for `impactDamage`. Which of
    // the four arts it is depends on which way the Blademaster is walking against where they aim:
    //  - towards it, the Gale Cut: crossed crescents fly `maxDistance` tiles at GaleSpeed, as far as
    //    a wall, through everything within GaleWidth of their way.
    //  - sideways, the Whirl Cut: everything within WhirlRadius of them, and they're Armored a moment.
    //  - away from it, the Parting Cut: a cross opens where they aimed (`maxDistance` tiles at most)
    //    PartingMs later, PartingRadius wide, and they're Speedy a moment.
    //  - standing still, the Still Cut: the enemy nearest their aim, for StillPercent of the damage.
    //
    // Each art unlike those already in the chain adds to it; ChainLinks of them set off Thousand
    // Cuts where they aim, `totalDamage` within `radius` over StormCuts quick cuts and a last one, and
    // empty the chain. One already in it starts it again from that one, and it's forgotten ChainMs
    // after the last cut. The rest of a jacket's Activates (its party's Armored, the Attack, a decoy),
    // a Realmforged coat's crystals and the Chronarch's stolen hours come only with Thousand Cuts
    // (BladesHold). carry="true" (the Jacket of Balance) takes the Blademaster there as it opens.
    //
    // The client says which art it is, knowing best how its player moves: the use's type, ART_USE +
    // the art. For one that doesn't (an older client), the last Move says it (BladeMove).
    //
    // The chain is a stat (StatDataType.Blades, BladesStat), sent to everyone; an art is the Relic
    // look LOOK_ART (pos1 where it goes, pos2.x how wide or how far, Duration its time there,
    // ObjectType ArtLookCode), Thousand Cuts LOOK_STORM. The Rust client draws them
    // (particles/blades.rs).
    public partial class Player
    {
        public const int JacketSlotType = 37;
        public const int LOOK_ART = 130, LOOK_STORM = 131;
        public const int ART_USE = 4;
        public const int GALE = 0, WHIRL = 1, PARTING = 2, STILL = 3, ARTS = 4;
        public const int ChainMs = 4000, ChainLinks = 3;

        public const float GaleSpeed = 22, GaleWidth = 1.3f;
        public const int WhirlMs = 80, WhirlArmoredMs = 1500;
        public const float WhirlRadius = 3.2f;
        public const int PartingMs = 350, PartingSpeedyMs = 1500;
        public const float PartingRadius = 2.2f;
        public const int StillMs = 200, StillPercent = 160;
        public const float StillReach = 2.5f, StillRadius = 0.9f;

        // Thousand Cuts: opens StormOpenMs after the cut that sets it off; StormCuts cuts StormStepMs
        // apart, each a tenth of its damage, then the last for what's left StormLastMs after them
        public const int StormOpenMs = 250, StormCuts = 8, StormStepMs = 80, StormLastMs = 120;

        // a Move this long ago means standing still
        private const int BladeStillMs = 250;

        // the arts' colours; blades.rs knows them too
        public static readonly uint[] ArtColors = { 0xFF58C8FF, 0xFF6AF0A0, 0xFFFF5068, 0xFFFFE27A };

        // Which art: moving by (mx, my) with the aim at (ax, ay) from the Blademaster.
        public static int ArtOf(float mx, float my, float ax, float ay)
        {
            var m = MathF.Sqrt(mx * mx + my * my);
            if (m < 1e-4f)
                return STILL;
            var a = MathF.Sqrt(ax * ax + ay * ay);
            if (a < 1e-4f)
                return WHIRL;
            var cos = (mx * ax + my * ay) / (m * a);
            return cos >= 0.5f ? GALE : cos <= -0.5f ? PARTING : WHIRL;
        }

        // The chain (a bit for each art in it) after `art`, and whether that sets off Thousand Cuts.
        public static (int Chain, bool Storm) ChainStep(int chain, int art)
        {
            if ((chain & 1 << art) != 0)
                return (1 << art, false);
            chain |= 1 << art;
            return BitOperations.PopCount((uint)chain) >= ChainLinks ? (0, true) : (chain, false);
        }

        // Thousand Cuts' `cut`-th cut (from 0): when it falls, after the cast that set it off, and
        // what it does of `damage`. The last does what the others leave.
        public static (int Ms, int Damage) StormCut(int cut, int damage) => cut < StormCuts
            ? (StormOpenMs + cut * StormStepMs, damage / 10)
            : (StormOpenMs + (StormCuts - 1) * StormStepMs + StormLastMs, damage - StormCuts * (damage / 10));

        // The stat, in bits: 0 set, 1-4 the arts in the chain, 5-8 the jacket's look, 9-16 the time
        // left as it was sent, in tenths of a second. 0 with no chain.
        public static int BladesStat(int chain, int look, long left) => chain == 0 ? 0 :
            1 | (chain & 15) << 1 | Math.Clamp(look, 0, 15) << 5 | (int)Math.Clamp(left / 100, 0, 255) << 9;

        // An art's look's ObjectType: the jacket's look + 16 x the art + 64 x how many were in the
        // chain with it (1 to 3; 3 sets off Thousand Cuts).
        public static ushort ArtLookCode(int look, int art, int links) =>
            (ushort)(Math.Clamp(look, 0, 15) | (art & 3) << 4 | Math.Clamp(links, 0, 3) << 6);

        // the jacket's look: its own, or its tier (the last tier's with neither)
        public static int JacketLook(Item item, ActivateEffect eff) =>
            Math.Clamp(eff.Look >= 0 ? eff.Look : item.Tier >= 0 ? item.Tier : 8, 0, 15);

        private StatTypeValue<int> _blades;
        // the chain as it's shown (BladesStat; 0 none)
        public int Blades
        {
            get => _blades.GetValue();
            private set => _blades.SetValue(value);
        }

        private int _bladeChain;
        private long _bladeChainUntil;
        private World _bladeWorld;
        // whether the last cast set off Thousand Cuts
        private bool _bladeStorm;
        private float _bladeMoveX, _bladeMoveY;
        private long _bladeMovedAt;

        // a Move of the client's, about to take them by (dx, dy) (MoveHandler)
        public void BladeMove(float dx, float dy)
        {
            (_bladeMoveX, _bladeMoveY) = (dx, dy);
            _bladeMovedAt = Now;
        }

        private static bool IsBladeArts(Item item) => item.ActivateEffects.Any(e => e.Effect == ActivateEffects.BladeArts);

        // The ability just cast is a jacket's cut that set off no Thousand Cuts, so what comes only
        // with those waits.
        private bool BladesHold(Item item) => !_bladeStorm && IsBladeArts(item);

        private void AEBladeArts(TickTime time, Item item, Position target, ActivateEffect eff, int useType)
        {
            _bladeStorm = false;
            var world = World;
            if (world == null)
                return;
            var art = useType >= ART_USE && useType < ART_USE + ARTS ? useType - ART_USE
                : Now - _bladeMovedAt > BladeStillMs ? STILL
                : ArtOf(_bladeMoveX, _bladeMoveY, target.X - X, target.Y - Y);
            var look = JacketLook(item, eff);
            var reach = eff.MaximumDistance > 0 ? eff.MaximumDistance : 6;

            if (_bladeWorld != world || Now >= _bladeChainUntil)
                _bladeChain = 0;
            (_bladeChain, _bladeStorm) = ChainStep(_bladeChain, art);
            _bladeWorld = world;
            _bladeChainUntil = Now + ChainMs;
            Blades = BladesStat(_bladeChain, look, ChainMs);

            var links = _bladeStorm ? ChainLinks : BitOperations.PopCount((uint)_bladeChain);
            Cut(world, art, target, reach, AbilityDamage(eff.ImpactDamage), ArtLookCode(look, art, links));
            if (_bladeStorm)
                ThousandCuts(world, ClampAbilityTarget(target, reach), eff, look);
        }

        private void Cut(World world, int art, Position target, float reach, int damage, ushort code)
        {
            var from = new Position(X, Y);
            void Show(Position at, float size, int ms) => world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = at,
                Pos2 = new Position(size, LOOK_ART),
                Color = new ARGB(ArtColors[art]),
                Duration = ms,
                ObjectType = code,
                SourceId = Id,
            }, ref from);
            // everything within `radius` of `at`, `ms` from now
            void Strike(Func<Position> at, float radius, int ms, int dmg) => After(ms, (w, t) =>
            {
                if (Dead)
                    return;
                var p = at();
                foreach (var e in EnemiesNear(p.X, p.Y, radius))
                    RelicDamage(e, dmg, ref t, true);
            });

            switch (art)
            {
                case GALE:
                {
                    var a = MathF.Atan2(target.Y - Y, target.X - X);
                    var len = LanceLength(X, Y, a, reach, LanceBlocked);
                    var end = new Position(X + MathF.Cos(a) * len, Y + MathF.Sin(a) * len);
                    Show(end, GaleWidth, Math.Max(1, (int)(len / GaleSpeed * 1000)));
                    foreach (var e in EnemiesNear(X + (end.X - X) / 2, Y + (end.Y - Y) / 2, len / 2 + GaleWidth))
                    {
                        if (!TidePearl.OnWay(X, Y, end.X, end.Y, e.X, e.Y, GaleWidth, out var u))
                            continue;
                        var enemy = e;
                        After(Math.Max(1, (int)(u * len / GaleSpeed * 1000)), (w, t) => RelicDamage(enemy, damage, ref t, true));
                    }
                    break;
                }
                case WHIRL:
                    Show(from, WhirlRadius, WhirlMs);
                    ApplyConditionEffect(ConditionEffectIndex.Armored, WhirlArmoredMs);
                    Strike(() => new Position(X, Y), WhirlRadius, WhirlMs, damage);
                    break;
                case PARTING:
                {
                    var at = ClampAbilityTarget(target, reach);
                    Show(at, PartingRadius, PartingMs);
                    ApplyConditionEffect(ConditionEffectIndex.Speedy, PartingSpeedyMs);
                    Strike(() => at, PartingRadius, PartingMs, damage);
                    break;
                }
                default:
                {
                    var at = ClampAbilityTarget(target, reach);
                    var mark = EnemiesNear(at.X, at.Y, StillReach).MinBy(e => e.DistTo(at.X, at.Y));
                    if (mark != null)
                        at = new Position(mark.X, mark.Y);
                    Show(at, StillRadius, StillMs);
                    var heavy = damage * StillPercent / 100;
                    // (the enemy it's meant for can't step out of it)
                    if (mark != null)
                        After(StillMs, (w, t) => RelicDamage(mark, heavy, ref t, true));
                    After(StillMs, (w, t) =>
                    {
                        foreach (var e in EnemiesNear(at.X, at.Y, StillRadius))
                            if (e != mark)
                                RelicDamage(e, heavy, ref t, true);
                    });
                    break;
                }
            }
        }

        private void ThousandCuts(World world, Position at, ActivateEffect eff, int look)
        {
            var from = new Position(X, Y);
            var radius = eff.Radius > 0 ? eff.Radius : 3;
            var damage = AbilityDamage(eff.TotalDamage);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = at,
                Pos2 = new Position(radius, LOOK_STORM),
                Color = new ARGB(ArtColors[STILL]),
                Duration = StormCut(StormCuts, damage).Ms,
                ObjectType = (ushort)look,
                SourceId = Id,
            }, ref from);
            if (eff.Carry)
                After(StormOpenMs, (w, t) => StormCarry(w, t, at));
            for (var cut = 0; cut <= StormCuts; cut++)
            {
                var (ms, dmg) = StormCut(cut, damage);
                After(ms, (w, t) =>
                {
                    foreach (var e in EnemiesNear(at.X, at.Y, radius))
                        RelicDamage(e, dmg, ref t, true);
                });
            }
        }

        // The Jacket of Balance's: into the storm, as far as they could flow there (Player.Flow.cs),
        // so never through a wall or an Oryx gate.
        private void StormCarry(World world, TickTime time, Position at)
        {
            if (Dead || HasConditionEffect(ConditionEffectIndex.Paralyzed) || HasConditionEffect(ConditionEffectIndex.Petrify))
                return;
            var end = FlowEnd(X, Y, at, MAX_ABILITY_DIST, (px, py) => world.IsPassable(px, py));
            if (!CanAbilityMoveTo(end) || this.DistTo(end.X, end.Y) < 0.05f)
                return;
            ApplyConditionEffect(ConditionEffectIndex.Invulnerable, FlowGuardMs);
            if (world.Levels != null)
                TeleportPosition(time, end, true);
            else
                Shift(time, end);
        }

        // the chain forgotten: its time is up, the jacket is off, or they're in another world
        private void BladesTick()
        {
            if (_bladeChain == 0)
                return;
            if (_bladeWorld == World && Now < _bladeChainUntil && Inventory[1] is { } item && IsBladeArts(item))
                return;
            _bladeChain = 0;
            Blades = 0;
        }
    }
}
