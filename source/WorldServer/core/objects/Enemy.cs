using Shared.resources;
using System;
using System.Collections.Generic;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.logic;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    public partial class Enemy : Character
    {
        // moved (Entity.Move): for the server's private part, as Player.Watch.cs
        partial void OnMoved();
        internal void Moved() => OnMoved();

        private float _bleeding = 0;

        protected StatTypeValue<int> _defense;
        public int Defense
        {
            get => _defense.GetValue();
            set => _defense.SetValue(value);
        }

        private StatTypeValue<int> _glowcolor;
        public int GlowEnemy
        {
            get => _glowcolor.GetValue();
            set => _glowcolor.SetValue(value);
        }

        public DamageCounter DamageCounter { get; private set; }
        public Enemy ParentEntity { get; set; }

        public TerrainType Terrain { get; set; }

        public bool IsEpic { get; set; }
        public bool IsLegendary { get; set; }
        public bool IsRare { get; set; }
        // multiplies the XML damage of this enemy's Shoot behaviours (set by BossStats), and an
        // Empowered boss's own on top
        private float _damageScale = 1f;
        public float DamageScale
        {
            get => _damageScale * (Empowered?.DamageMultiplier ?? 1f);
            set => _damageScale = value;
        }
        // a boss raised by a Necromantic Relic (resurrection.BossResurrection): its behaviour runs
        // faster, it hits harder, takes more to kill, attacks with the souls too and drops more
        public resurrection.Empowered Empowered { get; set; }
        // added to every player's loot boost for this enemy's drops
        public double LootBoost => Empowered?.LootBoost ?? 0;
        // a realm event boss whose health the realm sets by the players near it (RealmManager),
        // in place of its own ScaleHP2
        public bool RealmScaled { get; set; }
        // multiplies the experience it gives (below 1 while a realm event has less health than
        // its XML, so a smaller boss isn't worth as much)
        public float XpScale { get; set; } = 1f;
        // the health no hit takes it below (the Lair of Draconis's statues and dragons, whose ends are
        // their behaviours'): 0, and it can be killed
        public int HpFloor { get; set; }
        // the Training Dummy's: tells each player their damage over 5 seconds
        public DpsMeter DpsMeter { get; private set; }

        // A mystic orb's shred (ShredArmor): the defense it had, the share taken off, and until when.
        // The Defense stat itself is lowered, so the client's damage numbers follow it.
        private int _shredFrom;
        private int _shredTo;
        private double _shredShare;
        private long _shredUntil;

        public Enemy(GameServer manager, ushort objType)
            : base(manager, objType)
        {
            DamageCounter = new DamageCounter(this);
            _glowcolor = new StatTypeValue<int>(this, StatDataType.GlowEnemy, 0);
            _defense = new StatTypeValue<int>(this, StatDataType.Defense, ObjectDesc.Defense);
            _condemned = new StatTypeValue<int>(this, StatDataType.Condemned, 0);
            if (ObjectDesc.IdName == DpsMeter.ObjectId)
                DpsMeter = new DpsMeter(this);
        }

        public override void Init(World owner)
        {
            base.Init(owner);
            if (ObjectDesc.Quest || ObjectDesc.Hero || ObjectDesc.Encounter)
                ClasifyEnemy();
        }

        /// <summary>Takes this share (0.08 for 8%) off its defense for so long: the strongest shred
        /// holds, a weaker one only keeps it going for longer.</summary>
        public void ShredArmor(double share, int durationMs)
        {
            var now = Environment.TickCount64;
            if (_shredUntil == 0)
                _shredFrom = Defense;
            _shredShare = Math.Max(_shredShare, share);
            _shredUntil = Math.Max(_shredUntil, now + durationMs);
            _shredTo = Math.Max(0, _shredFrom - (int)Math.Ceiling(_shredFrom * _shredShare));
            Defense = _shredTo;
        }

        // A weapon's stacking shred (Superior): each hit adds a stack of percent, up to max, and
        // renews them all; with no hit for durationMs they all go (ShredTick) and it starts again.
        private int _shredStacks;
        private long _shredStacksUntil;

        public void StackShred(float percent, int max, int durationMs)
        {
            var now = Environment.TickCount64;
            if (now >= _shredStacksUntil)
                _shredStacks = 0;
            _shredStacks = Math.Min(max, _shredStacks + 1);
            _shredStacksUntil = now + durationMs;
            ShredArmor(_shredStacks * percent / 100.0, durationMs);
        }

        private void ShredTick()
        {
            if (_shredUntil == 0 || Environment.TickCount64 < _shredUntil)
                return;
            // given back, unless something else set its defense meanwhile (BossStats)
            if (Defense == _shredTo)
                Defense = _shredFrom;
            _shredUntil = 0;
            _shredShare = 0;
        }

        public override void Tick(ref TickTime time)
        {
            DpsMeter?.Tick();
            ShredTick();
            CondemnTick();
            Empowered?.Tick(this, ref time);

            // objects without MaxHitPoints (anchors, spawners, traps) start at 0 HP; they end
            // through their behaviour instead of dying on their first tick
            if (Health == 0 && MaxHealth > 0 && !Dead)
                Death(ref time);

            // the Bleeding condition's own drain; not while it only shows a weapon's bleed (Bleed)
            if (HasConditionEffect(ConditionEffectIndex.Bleeding) && (_bleeds == null || _bleeds.Count == 0))
            {
                if (_bleeding > 1)
                {
                    Health = Math.Max(HpFloor, Health - (int)_bleeding);
                    _bleeding -= (int)_bleeding;
                }

                _bleeding += time.DeltaTime * 5;
            }

            base.Tick(ref time);
        }

        // an Empowered boss's behaviour runs faster: its cooldowns, phases and moves
        protected override TickTime BehaviourTime(TickTime time) => Empowered == null ? time : Empowered.Hasten(time);
        protected override bool BehaviourPaused => Empowered?.Paused ?? false;

        protected override void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            base.ExportStats(stats, isOtherPlayer);
            stats[StatDataType.GlowEnemy] = GlowEnemy;
            if (IsCondemned)
                stats[StatDataType.Condemned] = 1;
        }

        // What a Rare (rank 1), Epic (2) or Legendary (3) monster adds to its Size: its RollSize for
        // each rank, at most a quarter of its own size. Size is a percentage of its sprite, and the
        // sprites run from 8 to 80 pixels, so a fixed number would do nothing to one monster and make
        // another several times as big. One hidden at Size 0 stays hidden.
        public static int GradeGrowth(int size, int rollSize, int rank) =>
            size <= 0 ? 0 : rank * Math.Min(rollSize, size / 4);

        // what its grade has added so far: one graded twice (its own roll, then the Arena's) keeps
        // the larger, not both
        private int _gradeGrowth;

        private void GrowForGrade(int rank)
        {
            var size = Size - _gradeGrowth;
            _gradeGrowth = Math.Max(_gradeGrowth, GradeGrowth(size, ObjectDesc.RollSize, rank));
            Size = size + _gradeGrowth;
        }

        public void ClasifyEnemy()
        {
            var chance = Random.Shared.NextDouble();
            if (chance < 0.2)
            {
                var type = Random.Shared.Next(0, 3);
                switch (type)
                {
                    case 2:
                        {
                            IsLegendary = true;
                            GlowEnemy = 0xD865A5;
                        }
                        break;
                    case 1:
                        {
                            IsEpic = true;
                            GlowEnemy = 0xC183AF;
                        }
                        break;
                    case 0:
                        {
                            IsRare = true;
                            GlowEnemy = 0x82D9BC;
                        }
                        break;
                }

                GrowForGrade(type + 1);
                MaxHealth *= type + 1;
                Health = MaxHealth;
            }
        }

        public void ClasifyEnemyJson(string clasify)
        {
            var clasified = clasify.ToLowerInvariant();

            if (clasified == "legendary")
            {
                IsLegendary = true;

                GrowForGrade(3);

                MaxHealth *= 2;
                Health = MaxHealth;
                Defense += 10;
                GlowEnemy = 0xD865A5;
            }
            else if (clasified == "epic")
            {
                IsEpic = true;

                GrowForGrade(2);

                MaxHealth = (int)Math.Round(MaxHealth * 1.5, 0);
                Health = MaxHealth;
                Defense += 5;
                GlowEnemy = 0xC183AF;
            }
            else if (clasified == "rare")
            {
                IsRare = true;

                GrowForGrade(1);

                MaxHealth = (int)Math.Round(MaxHealth * 1.25, 0);
                Defense += 3;
                GlowEnemy = 0x82D9BC;
            }
        }

        // a King's decree on it (Player.Decree.cs): Condemned, it takes Player.CondemnedPercent
        // more damage (StatsManager.DamageWithDefense) and pays tribute as it falls. The Condemned
        // stat tells clients while it lasts.
        public Player.Decree Condemned { get; private set; }
        private StatTypeValue<int> _condemned;

        public bool IsCondemned => Condemned != null && Environment.TickCount64 <= Condemned.Until;

        public void Condemn(Player.Decree decree)
        {
            Condemned = decree;
            _condemned.SetValue(1);
            // a debuff: its King earns assist credit on what others hit it for (AssistCredit)
            DamageCounter?.DebuffedBy(decree.King, (int)(decree.Until - Environment.TickCount64));
        }

        private void CondemnTick()
        {
            if (Condemned != null && !IsCondemned)
            {
                Condemned = null;
                _condemned.SetValue(0);
            }
        }

        // A part of another (Kheperu's forms in the Duat, behaviors/DuatForms.cs): what hurts it
        // through Damage hurts that one instead, by this one's defence, and is shown where this one
        // was hit; a player's shot takes this one's own health, which its behaviour hands on to the
        // whole each tick (ManyForms.Share). Either way the hit counts on the whole's damage counter
        // (one share of the loot, one record), and a part's death drops none of the whole's loot.
        public Enemy PartOf { get; private set; }

        public void MakePartOf(Enemy whole)
        {
            PartOf = whole;
            if (whole != null)
                DamageCounter = whole.DamageCounter;
        }

        /// <summary>Another's damage counter for its own: its loot goes to whoever fought that one (a
        /// dragon's soul, DraconisWorld).</summary>
        public void TakeCounter(DamageCounter counter)
        {
            DamageCounter = counter;
            PaysFor = counter.Host;
        }

        /// <summary>Whose loot this drops, when it isn't its own.</summary>
        public Enemy PaysFor { get; private set; }

        // its soul, while a Palemaster has it out of its body (PaleSoul.cs)
        public PaleSoul Soul { get; set; }

        // how many times it's been hurt by a player (Mirabel's Blackjack counts them: Wager.cs)
        public int HitsTaken { get; private set; }

        public int Damage(Player from, ref TickTime time, int dmg, bool noDef, bool itsPoison = false, params ConditionEffect[] effs)
        {
            if (from is { Deals: false })
                return 0;

            // the Empowered Forgotten King can always be hurt: his Elder fight's hiding and crystal
            // phases (Invincible, Stasis) and the phases' shields don't hold against players
            var open = Empowered?.AlwaysVulnerable ?? false;
            if (!open && !itsPoison && HasConditionEffect(ConditionEffectIndex.Invincible))
                return 0;

            if (open || !HasConditionEffect(ConditionEffectIndex.Paused) && !HasConditionEffect(ConditionEffectIndex.Stasis))
            {
                var def = Defense;
                var dmgd = StatsManager.DamageWithDefense(this, dmg, noDef, def);

                var effDmg = dmgd;
                var whole = PartOf != null && PartOf.World == World && !PartOf.Dead ? PartOf : null;
                var hurt = whole ?? this;

                if (effDmg > hurt.Health - hurt.HpFloor)
                    effDmg = Math.Max(0, hurt.Health - hurt.HpFloor);

                if (whole != null && (HasConditionEffect(ConditionEffectIndex.Invulnerable) || whole.HasConditionEffect(ConditionEffectIndex.Invulnerable)))
                    effDmg = 0;
                if (whole != null)
                    whole.Health -= effDmg;
                else if (open || !HasConditionEffect(ConditionEffectIndex.Invulnerable))
                    Health -= effDmg;

                ApplyConditionEffect(effs);
                World.BroadcastIfVisible(new DamageMessage()
                {
                    TargetId = Id,
                    Effects = 0,
                    DamageAmount = effDmg,
                    Kill = whole == null && Health <= 0,
                    BulletId = 0,
                    ObjectId = from.Id,
                    Pierce = noDef          // the client shows damage that ignored defense in purple
                }, this);

                hurt.DamageCounter?.HitBy(from, effDmg);
                if (effDmg > 0)
                    hurt.HitsTaken++;
                from?.EnterCombat();
                if (hurt.Health <= 0)
                    from?.RelicKill(hurt);
                logic.doomed.DoomedRuntime.OnHit(hurt, from, time);

                if (hurt.Health <= 0 && hurt.World != null)
                    hurt.Death(ref time);

                return effDmg;
            }

            return 0;
        }

        /// <summary>
        /// Takes health off it with no player to credit (the Lantern Company's fights): nothing on its
        /// damage counter, no defence, and never below `floor` or its own HpFloor. At nothing it's
        /// gone, without a death: no experience, loot, portal, quest or record for anyone. True then.
        /// </summary>
        public bool Wear(int amount, int floor = 0)
        {
            floor = Math.Max(floor, HpFloor);
            if (Dead || World == null || amount <= 0 || Health <= floor
                || HasConditionEffect(ConditionEffectIndex.Invulnerable) || HasConditionEffect(ConditionEffectIndex.Invincible))
                return false;
            Health = Math.Max(floor, Health - amount);
            if (Health > 0)
                return false;
            GivesNoXp = true;
            World.LeaveWorld(this);
            return true;
        }

        /// <summary>
        /// Wear, for a monster whose death matters (the Lantern Company beside players): finished by it,
        /// it dies as it would by a player's hand, and pays those who hit it their loot, experience and
        /// quests. One no player hit gives no experience. True when it died.
        /// </summary>
        public bool Strike(ref TickTime time, int amount, int floor = 0)
        {
            // a boss's part shares its whole's health: the players' to hit
            if (PartOf != null)
                return false;
            floor = Math.Max(floor, HpFloor);
            if (Dead || World == null || amount <= 0 || Health <= floor || HasConditionEffect(ConditionEffectIndex.Stasis)
                || HasConditionEffect(ConditionEffectIndex.Invulnerable) || HasConditionEffect(ConditionEffectIndex.Invincible))
                return false;
            Health = Math.Max(floor, Health - amount);
            if (Health > 0)
                return false;
            if (DamageCounter.TotalDamage <= 0)
                GivesNoXp = true;
            Death(ref time);
            return true;
        }

        private Dictionary<int, BleedState> _bleeds;

        private sealed class BleedState
        {
            public int Total, DurationMs, Elapsed, SinceHit, Dealt;
        }

        // Pets' bleeds (PetStrike's, and pet projectiles with <Bleed>): total damage over durationMs,
        // ignoring defense, a share each second, credited to from like any hit (so it counts for
        // loot). A bleed from the same player starts again rather than stacking (poisons stack:
        // Player.PoisonEnemy). The Bleeding condition only shows it (its icon over the enemy): Tick
        // doesn't drain health for it while a bleed runs, as that drain credits no one.
        public void Bleed(Player from, int total, int durationMs)
        {
            if (Dead || World == null || total <= 0)
                return;
            _bleeds ??= new Dictionary<int, BleedState>();
            var fresh = !_bleeds.TryGetValue(from.Id, out var b);
            if (fresh)
                _bleeds[from.Id] = b = new BleedState();
            b.Total = total;
            b.DurationMs = Math.Max(1, durationMs);
            b.Elapsed = b.SinceHit = b.Dealt = 0;
            ApplyConditionEffect(ConditionEffectIndex.Bleeding, b.DurationMs);
            if (!fresh)
                return;

            WorldTimer tmr = null;
            bool tick(World w, TickTime t)
            {
                if (Dead || World != w || from.World != w)
                {
                    _bleeds.Remove(from.Id);
                    return true;
                }
                b.Elapsed += t.ElapsedMsDelta;
                b.SinceHit += t.ElapsedMsDelta;
                var done = b.Elapsed >= b.DurationMs;
                if (b.SinceHit >= 1000 || done)
                {
                    b.SinceHit = 0;
                    var owed = (int)((long)b.Total * Math.Min(b.Elapsed, b.DurationMs) / b.DurationMs) - b.Dealt;
                    if (owed > 0)
                    {
                        b.Dealt += owed;
                        Damage(from, ref t, owed, true);
                    }
                }
                if (done || Dead)
                {
                    _bleeds.Remove(from.Id);
                    return true;
                }
                tmr.Reset();
                return false;
            }
            tmr = World.StartNewTimer(0, tick);
        }

        public event EventHandler<BehaviorEventArgs> OnDeath;

        /// <summary>A wall of the map's (its square holds it: the Shatters' dirt walls, the Lab's) killed by
        /// anything, a shot, a trap, an area attack, an ally: its square is cleared with its ground
        /// back under it (Wmap.ClearObject), and the players near see it go.</summary>
        private void ClearOwnSquare()
        {
            var map = World?.Map;
            int x = (int)X, y = (int)Y;
            if (map == null || !map.Contains(x, y))
                return;
            // its own square, or one left on the loader's black ground under a connected wall
            var tile = map[x, y];
            if (tile.ObjType != ObjectType && !(tile.ObjType == 0 && tile.TileId == 0xFD))
                return;
            map.ClearObject(x, y);
            foreach (var player in World.Players.Values)
                player.UpdateTiles();
        }

        public void Death(ref TickTime time)
        {
            if (!Dead)
            {
                // a part's counter is its whole's (MakePartOf): only the whole's death settles it
                if (DamageCounter.Host == this)
                    DamageCounter.Death();
                CurrentState?.OnDeath(this, ref time);
                OnDeath?.Invoke(this, new BehaviorEventArgs(this, time));
                if (GameServer.BehaviorDb.Definitions.TryGetValue(ObjectType, out var loot))
                    loot.Item2?.Handle(this, time);
                if (ObjectDesc.Quest)
                    World?.BossDied(this);
                if (ObjectDesc.Quest || ObjectDesc.HealthBarBoss)
                    foreach (var p in DamageCounter.GetHitters().Keys)
                        if (p != null && p.World == World)
                            p.BossFell(this);
                ClearOwnSquare();
                // an Elder dungeon's boss leaves its remains, for a Necromantic Relic
                resurrection.BossResurrection.BossDied(this);
                // Condemned by a King: the Crown's Due
                if (Condemned is { } decree && decree.Holds(this))
                    decree.King.PayTribute(this, decree);
                Condemned = null;
                // a Sharklord who hurt it: blood in the water, the Frenzy grows
                foreach (var p in DamageCounter.GetHitters().Keys)
                    if (p != null && p.IsSharklord && p.World == World && !p.Dead)
                        p.FrenzyKill();
                // the Scroll of the Unwilling raises it as a thrall (Player.Unwilling.cs)
                if (World != null)
                    foreach (var p in World.Players.Values)
                    {
                        p.UnwillingDeath(this);
                        // and Ouroveth's Fang's wyrmling grows by it (Player.CruciblePowers.cs)
                        p.WyrmlingFeeds(this);
                    }
            }
            Dead = true;
            World.LeaveWorld(this);
        }
    }
}
