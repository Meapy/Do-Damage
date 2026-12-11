using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.impl.doomed;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Arena's pickups' powers (ArenaPickups, ARENA-SEASON-3-PLAN.md "Pickups"), given by
    // GainArenaPower when a player walks onto one, each for its time, all ended on leaving the
    // Arena. Its hooks: ArenaHit (a weapon shot hit, Player.Projectiles.cs), ArenaTaken (a hit on
    // us), Overcharged (the ability's cost and cooldown), ArenaKillFame and ArenaFullLoot (the
    // Golden Idol, DamageCounter and Loots), ArenaMirrorShoot (the Mirror Shard's ghost).
    //
    // What the Rust client sees (ShowEffect Relic, arenapowers.rs): look ArenaPowerLook as a power
    // starts or ends on its player (object_type the power, duration its time left, 0 ended), and
    // ArenaChainLook for a bolt of the Stormcaller's lightning (pos1 where it leaps from, to the
    // target object). The rest borrow looks the client already draws: the Meteor Mortar's falling
    // meteors for Starfall, the Coat of Stolen Hours' clock for the Chrono Hourglass, an Ascendant's
    // dome (Forcefield.LOOK_SEEN, at 50%) for the Aegis Altar.
    partial class Player
    {
        public const int ArenaPowerLook = 118, ArenaTakenLook = 119, ArenaChainLook = 120, ArenaPickupLook = 121;

        // each power running, until when (Now)
        private readonly Dictionary<ArenaPower, long> _arenaPowers = new Dictionary<ArenaPower, long>();

        // Ember Heart: a trail of fire, a point every EmberStep tiles walked, each burning for
        // EmberTrailMs; every EmberPulseMs whatever is within EmberReach of one takes EmberDamage
        private const float EmberStep = 0.6f, EmberReach = 1.1f;
        private const int EmberTrailMs = 2500, EmberPulseMs = 500, EmberDamage = 75;
        private readonly List<(float X, float Y, long Until)> _emberTrail = new List<(float, float, long)>();
        private long _emberPulseAt;

        // Stormcaller: every StormEvery-th hit, a bolt leaps to the StormTargets nearest monsters
        // within StormReach of what was hit, StormDamage each
        private const int StormEvery = 4, StormTargets = 3, StormDamage = 300;
        private const float StormReach = 7;
        private int _stormHits;

        // Vampiric Fang: FangPercent of what our shots deal, healed every FangEveryMs
        private const int FangPercent = 4, FangEveryMs = 1000;
        private double _fangPool;
        private long _fangAt;

        // Frost Crown: what our shots hit is slowed FrostMs
        private const int FrostMs = 2000;

        // Titan's Blood: TitanSize percent of our size, Armored; monsters within TitanReach are
        // knocked TitanPush tiles away (bosses stand firm) and take TitanDamage, each at most every
        // TitanEveryMs
        private const int TitanSize = 150, TitanDamage = 120, TitanEveryMs = 600;
        private const float TitanReach = 1.4f, TitanPush = 2.2f;
        private int _titanBaseSize;
        private readonly Dictionary<int, long> _titanHit = new Dictionary<int, long>();

        // Phantom Veil: Invisible for its time; the first hit after it ends deals VeilMultiplier times
        private const int VeilMultiplier = 3, VeilArmedMs = 8000;
        private long _veilArmedUntil;

        // Mirror Shard: a ka of the mirror at our side (KaClone), firing what we fire at half damage
        private KaClone _mirror;

        // Chrono Hourglass: every monster in the world slowed, renewed every ChronoEveryMs
        private const int ChronoEveryMs = 1000, ChronoSlowMs = 1500;
        private long _chronoAt;

        // Starfall: a meteor every StarEveryMs onto a monster within StarReach, falling StarFallMs,
        // StarDamage to what's within StarRadius of where it lands
        private const int StarEveryMs = 500, StarFallMs = 450, StarDamage = 800;
        private const float StarReach = 10, StarRadius = 1.6f;
        private long _starAt;

        // Gambler's Skull: GamblerMultiplier times the damage, both ways
        private const int GamblerMultiplier = 2;

        public bool HasArenaPower(ArenaPower p) => _arenaPowers.TryGetValue(p, out var until) && Now < until;

        public IEnumerable<ArenaPower> ArenaPowers => _arenaPowers.Keys;

        public int ArenaPowerCount => _arenaPowers.Count;

        public bool Overcharged => HasArenaPower(ArenaPower.Overcharge);

        // the Golden Idol: kills' fame twice over, and loot as in a Golden wave
        public double ArenaKillFame => HasArenaPower(ArenaPower.GoldenIdol) ? 2 : 1;

        public bool ArenaFullLoot => HasArenaPower(ArenaPower.GoldenIdol);

        private DoomedBattleArena ArenaHere => World as DoomedBattleArena;

        private void ArenaFx(int look, Position at, float radius, uint color, int ms = 0, int objectType = 0, int target = 0) =>
            World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = target == 0 ? Id : target, Pos1 = at, Pos2 = new Position(radius, look),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)objectType, SourceId = Id,
            }, ref at);

        // a pickup taken at `at`: the power is ours for its time (a major one ends the other major)
        public void GainArenaPower(ArenaPower p, Position at)
        {
            if (World == null || p == ArenaPower.None)
                return;
            var color = ArenaPickups.Color(p);
            ArenaFx(ArenaTakenLook, at, 1.5f, color, 0, (int)p);
            if (ArenaPickups.Major(p))
                foreach (var other in _arenaPowers.Keys.Where(o => o != p && ArenaPickups.Major(o)).ToList())
                    EndArenaPower(other);
            var ms = ArenaPickups.Ms(p);
            var renewed = _arenaPowers.ContainsKey(p);
            _arenaPowers[p] = Now + ms;
            ArenaFx(ArenaPowerLook, new Position(X, Y), 1, color, ms, (int)p);
            SendInfo($"{ArenaPickups.Title(p)}: {ArenaPickups.Hint(p)}");
            switch (p)
            {
                case ArenaPower.EmberHeart:
                    ApplyConditionEffect(ConditionEffectIndex.Berserk, ms);
                    break;
                case ArenaPower.Quicksilver:
                    RemoveCondition(ConditionEffectIndex.Slowed);
                    RemoveCondition(ConditionEffectIndex.Paralyzed);
                    ApplyConditionEffect(ConditionEffectIndex.Speedy, ms);
                    ApplyConditionEffect(ConditionEffectIndex.SlowedImmune, ms);
                    ApplyConditionEffect(ConditionEffectIndex.ParalyzedImmune, ms);
                    break;
                case ArenaPower.TitansBlood:
                    if (!renewed)
                    {
                        _titanBaseSize = Size;
                        Size = _titanBaseSize * TitanSize / 100;
                    }
                    ApplyConditionEffect(ConditionEffectIndex.Armored, ms);
                    break;
                case ArenaPower.PhantomVeil:
                    ApplyConditionEffect(ConditionEffectIndex.Invisible, ms);
                    break;
                case ArenaPower.MirrorShard:
                    if (_mirror == null || _mirror.World != World)
                        MirrorOut();
                    break;
                case ArenaPower.Overcharge:
                    _abilityReadyAt = 0;
                    break;
                case ArenaPower.AegisAltar:
                    ArenaHere?.RaiseAegis(at, ms);
                    break;
                case ArenaPower.ChronoHourglass:
                    _chronoAt = 0;
                    MortarFx(HoursLook, new Position(X, Y), 8, ms, color: HoursColor);
                    break;
                case ArenaPower.Starfall:
                    _starAt = Now + 200;
                    break;
            }
        }

        private void RemoveCondition(ConditionEffectIndex c)
        {
            if (HasConditionEffect(c))
                ApplyConditionEffect(c, 0);
        }

        private void EndArenaPower(ArenaPower p)
        {
            if (!_arenaPowers.Remove(p))
                return;
            if (World != null)
                ArenaFx(ArenaPowerLook, new Position(X, Y), 1, ArenaPickups.Color(p), 0, (int)p);
            switch (p)
            {
                case ArenaPower.EmberHeart:
                    _emberTrail.Clear();
                    break;
                case ArenaPower.TitansBlood:
                    if (_titanBaseSize > 0)
                        Size = _titanBaseSize;
                    _titanBaseSize = 0;
                    _titanHit.Clear();
                    break;
                case ArenaPower.PhantomVeil:
                    RemoveCondition(ConditionEffectIndex.Invisible);
                    _veilArmedUntil = Now + VeilArmedMs;
                    break;
                case ArenaPower.MirrorShard:
                    MirrorBack();
                    break;
                case ArenaPower.VampiricFang:
                    FangHeal(true);
                    break;
            }
        }

        // every tick: powers run out, the running ones do their work; all end outside the Arena
        private void ArenaPowersTick(ref TickTime time)
        {
            if (_arenaPowers.Count == 0)
                return;
            if (ArenaHere == null || Dead)
            {
                foreach (var p in _arenaPowers.Keys.ToList())
                    EndArenaPower(p);
                return;
            }
            var now = Now;
            foreach (var p in _arenaPowers.Where(kv => now >= kv.Value).Select(kv => kv.Key).ToList())
                EndArenaPower(p);
            foreach (var p in _arenaPowers.Keys.ToList())
                switch (p)
                {
                    case ArenaPower.EmberHeart:
                        EmberTick(now, ref time);
                        break;
                    case ArenaPower.VampiricFang:
                        FangHeal(false);
                        break;
                    case ArenaPower.TitansBlood:
                        TitanTick(now, ref time);
                        break;
                    case ArenaPower.MirrorShard:
                        if (_mirror == null || _mirror.World != World)
                            MirrorOut();
                        break;
                    case ArenaPower.ChronoHourglass:
                        if (now >= _chronoAt)
                        {
                            _chronoAt = now + ChronoEveryMs;
                            foreach (var e in World.Enemies.Values.Where(e => !e.Dead && e.ObjectDesc.Enemy && !e.ObjectDesc.Static))
                                e.ApplyConditionEffect(ConditionEffectIndex.Slowed, ChronoSlowMs);
                        }
                        break;
                    case ArenaPower.Starfall:
                        if (now >= _starAt)
                        {
                            _starAt = now + StarEveryMs;
                            StarFalls();
                        }
                        break;
                }
        }

        private void EmberTick(long now, ref TickTime time)
        {
            _emberTrail.RemoveAll(t => now >= t.Until);
            if (_emberTrail.Count == 0 || MathF.Sqrt((X - _emberTrail[^1].X) * (X - _emberTrail[^1].X) + (Y - _emberTrail[^1].Y) * (Y - _emberTrail[^1].Y)) >= EmberStep)
                _emberTrail.Add((X, Y, now + EmberTrailMs));
            if (now < _emberPulseAt)
                return;
            _emberPulseAt = now + EmberPulseMs;
            var burnt = new HashSet<int>();
            foreach (var (x, y, _) in _emberTrail)
                foreach (var e in EnemiesNear(x, y, EmberReach))
                    if (burnt.Add(e.Id))
                        RelicDamage(e, EmberDamage, ref time, true);
        }

        private void FangHeal(bool now)
        {
            if (!now && Now < _fangAt)
                return;
            _fangAt = Now + FangEveryMs;
            var heal = (int)_fangPool;
            if (heal <= 0)
                return;
            _fangPool -= heal;
            ActivateHealHp(this, heal);
        }

        private void TitanTick(long now, ref TickTime time)
        {
            var reach = TitanReach * Size / 100f;
            foreach (var e in EnemiesNear(X, Y, reach))
            {
                if (_titanHit.TryGetValue(e.Id, out var at) && now < at)
                    continue;
                _titanHit[e.Id] = now + TitanEveryMs;
                var boss = e.ObjectDesc.Quest || e.ObjectDesc.HealthBarBoss;
                if (!boss)
                {
                    var (dx, dy) = (e.X - X, e.Y - Y);
                    var d = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
                    e.ValidateAndMove(e.X + dx / d * TitanPush, e.Y + dy / d * TitanPush);
                }
                RelicDamage(e, TitanDamage, ref time, false);
            }
        }

        private void StarFalls()
        {
            var near = EnemiesNear(X, Y, StarReach);
            if (near.Count == 0)
                return;
            var target = near[Random.Shared.Next(near.Count)];
            var spot = new Position(target.X, target.Y);
            Mark(spot, StarRadius, StarFallMs, MortarFire);
            MortarFx(MortarBlast, spot, StarRadius, StarFallMs, 1);
            After(StarFallMs, (w, t) =>
            {
                foreach (var e in EnemiesNear(spot.X, spot.Y, StarRadius))
                    RelicDamage(e, StarDamage, ref t, false);
            });
        }

        private void MirrorOut()
        {
            if (World == null || !GameServer.Resources.GameData.IdToObjectType.TryGetValue(KaClone.ObjectId, out var type))
                return;
            _mirror = new KaClone(this, type, 1);
            var (x, y) = _mirror.Place();
            _mirror.Move(x, y);
            _mirror.Z = Z;
            World.EnterWorld(_mirror);
            BetweenFx(LookKa, new Position(x, y), 1, KaViolet, 0, 1);
        }

        private void MirrorBack()
        {
            if (_mirror?.World != null)
            {
                if (_mirror.World == World)
                    BetweenFx(LookKa, new Position(_mirror.X, _mirror.Y), 1, KaViolet, 0, 0);
                _mirror.World.LeaveWorld(_mirror);
            }
            _mirror = null;
        }

        // a weapon shot of ours: the Mirror Shard's ghost fires it too, at half its damage, at what
        // it's going for (as the Scroll of the Ka's clones, KaShoot)
        private void ArenaMirrorShoot(Item item, Position start, float angle, ProjectileDesc desc, int damage)
        {
            if (_mirror == null || _mirror.World != World || World == null || item == null)
                return;
            var target = KaTarget(start, angle, desc);
            var from = new Position(start.X - X + _mirror.X, start.Y - Y + _mirror.Y);
            var a = target != null ? MathF.Atan2(target.Y - from.Y, target.X - from.X) : angle;
            World.BroadcastServerPlayerShoot(new List<ServerPlayerShoot>
            {
                new ServerPlayerShoot(Id, GetNextBulletId(1, true), item.ObjectType, from, a, damage / 2, desc),
            }, this);
        }

        // a weapon shot of ours hit `enemy` for `dmg` (after its defense)
        private void ArenaHit(Enemy enemy, int dmg, bool killed, ref TickTime time)
        {
            if (_arenaPowers.Count == 0 && Now >= _veilArmedUntil || dmg <= 0 || World == null)
                return;
            // the Phantom Veil's parting blow
            if (Now < _veilArmedUntil)
            {
                _veilArmedUntil = 0;
                if (!killed)
                {
                    RelicDamage(enemy, dmg * (VeilMultiplier - 1), ref time, true);
                    ArenaFx(ArenaChainLook, new Position(X, Y), 0, ArenaPickups.Color(ArenaPower.PhantomVeil), 0, 1, enemy.Id);
                }
            }
            if (HasArenaPower(ArenaPower.VampiricFang))
                _fangPool += dmg * FangPercent / 100.0;
            if (!killed && HasArenaPower(ArenaPower.GamblersSkull))
                RelicDamage(enemy, dmg * (GamblerMultiplier - 1), ref time, true);
            if (!killed && !enemy.Dead && HasArenaPower(ArenaPower.FrostCrown))
                enemy.ApplyConditionEffect(ConditionEffectIndex.Slowed, FrostMs);
            if (HasArenaPower(ArenaPower.Stormcaller) && ++_stormHits % StormEvery == 0)
            {
                var from = new Position(enemy.X, enemy.Y);
                var struck = EnemiesNear(enemy.X, enemy.Y, StormReach)
                    .OrderBy(e => (e.X - enemy.X) * (e.X - enemy.X) + (e.Y - enemy.Y) * (e.Y - enemy.Y))
                    .Take(StormTargets).ToList();
                var color = ArenaPickups.Color(ArenaPower.Stormcaller);
                foreach (var e in struck)
                {
                    ArenaFx(ArenaChainLook, from, 0, color, 0, 0, e.Id);
                    from = new Position(e.X, e.Y);
                    RelicDamage(e, StormDamage, ref time, true);
                }
            }
        }

        // a hit on us of `dmg` (after defense): twice it under the Gambler's Skull, half it in an
        // Aegis Altar's dome (as the Rust client works it out, game.rs)
        private int ArenaTaken(int dmg)
        {
            if (dmg <= 0 || World is not DoomedBattleArena arena)
                return dmg;
            if (HasArenaPower(ArenaPower.GamblersSkull))
                dmg *= GamblerMultiplier;
            if (arena.InAegis(X, Y))
                dmg -= (dmg * DoomedBattleArena.AegisPercent + 50) / 100;
            return dmg;
        }

        // an admin's test (/arenatest power): every power's name, for the command's answer
        public static string ArenaPowerNames => string.Join(", ", ArenaPickups.All.Select(ArenaPickups.Title));
    }
}
