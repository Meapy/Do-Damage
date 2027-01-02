using Shared.resources;
using System;
using System.Collections.Generic;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.logic;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    public partial class Player
    {
        private readonly Queue<List<ValidatedProjectile>> PendingShootAcknowlegements = new Queue<List<ValidatedProjectile>>();
        private readonly Dictionary<int, Dictionary<int, ValidatedProjectile>> ActiveProjectiles = new Dictionary<int, Dictionary<int, ValidatedProjectile>>();

        public void ProcessEnemyShoot(EnemyShootMessage enemyShoot)
        {
            var list = new List<ValidatedProjectile>();
            for (var i = 0; i < enemyShoot.NumShots; i++)
            {
                var angle = enemyShoot.Angle + enemyShoot.AngleInc * i;
                var bulletId = enemyShoot.BulletId + i;
                list.Add(new ValidatedProjectile(
                    enemyShoot.OwnerId,
                    bulletId,
                    enemyShoot.StartingPos,
                    angle,
                    enemyShoot.ObjectType,
                    enemyShoot.Damage,
                    DamageType.Player,
                    enemyShoot.ProjectileDesc,
                    enemyShoot.Spawned
                ));
            }
            PendingShootAcknowlegements.Enqueue(list);
        }

        // todo make serverplayer shoot multiple at once per single packet for performance in future?
        public void ServerPlayerShoot(ServerPlayerShoot serverPlayerShoot)
        {
            if(serverPlayerShoot.ObjectId != Id) // dont remove this this prevents appending the other players serevr shots as your own
                return;

            var list = new List<ValidatedProjectile>();
            list.Add(new ValidatedProjectile(
                serverPlayerShoot.ObjectId,
                serverPlayerShoot.BulletId, 
                serverPlayerShoot.StartingPos, 
                serverPlayerShoot.Angle, 
                serverPlayerShoot.ContainerType,
                serverPlayerShoot.Damage, 
                DamageType.Player,
                serverPlayerShoot.ProjectileDesc,
                false
            ) { FalloffReach = serverPlayerShoot.FalloffReach });
            PendingShootAcknowlegements.Enqueue(list);
        }

        public void PlayerShoot(int time, int newBulletId, Position startingPosition, float angle, int slot, ProjectileDesc projectileDesc)
        {
            var item = Inventory[slot];
            // the weapon's imprints (never an ability's): on the roll, then the attack multiplier,
            // as the client works it out
            // (a Realmforged ability's own shots: its temper, Player.Realmforged.cs)
            var imprints = slot == 0 ? WeaponImprints : slot == 1 ? RealmAbilityShot : ImprintShot.None;

            var roll = (int)Client.Random.NextIntRange((uint)projectileDesc.MinDamage, (uint)projectileDesc.MaxDamage);
            // an ability's own shots (Activate Shoot) also take half of Wisdom's share
            // (Player.WisDamage.cs), as the client works it out
            var mult = slot == 1 ? Stats.GetAttackMult() * AbilityWisMult(true) : Stats.GetAttackMult();
            var damage = (int)(imprints.Damage(roll) * mult);

            if (!ActiveProjectiles.ContainsKey(Id))
                ActiveProjectiles[Id] = new Dictionary<int, ValidatedProjectile>();

            var proj = new ValidatedProjectile(Id, newBulletId, startingPosition, angle, item.ObjectType, damage, DamageType.Enemy, projectileDesc, false);
            proj.Time = time;
            proj.FromWeapon = slot == 0;
            if (slot == 0)
            {
                proj.LifetimeMS = imprints.Lifetime(projectileDesc);
                proj.MultiHit = projectileDesc.MultiHit && !imprints.NoPierce;
            }
            ActiveProjectiles[Id][newBulletId] = proj;

            var allyShoot = new AllyShootMessage(newBulletId, Id, item.ObjectType, angle);
            World.BroadcastIfVisibleExclude(allyShoot, this, this);
            // our own shots, which our client fires itself, for those watching us
            if (Spectated)
                GameServer.Spectators.Forward(this, allyShoot);
            // and for the replay of our death
            Replay.Forward(allyShoot);
            PlayerShootEffects(angle);
            if (slot == 0)
            {
                WispCaller();
                // the Scroll of the Ka's clones fire it too (Player.DuatPowers.cs)
                KaShoot(item, startingPosition, angle, projectileDesc, damage);
                // the Arena's Mirror Shard's ghost too (Player.ArenaPowers.cs)
                ArenaMirrorShoot(item, startingPosition, angle, projectileDesc, damage);
            }
            else if (slot == 1)
            {
                BetweenShot(item, startingPosition, angle, projectileDesc);
                RealmAbilityShoot(item, newBulletId, startingPosition, angle);
            }
            FameCounter.Shoot();
        }

        public void ShootAck(int time)
        {
            var topLevelShootAck = PendingShootAcknowlegements.Dequeue();
            OnShotsTold(topLevelShootAck, ref time);
            OnShotsSeen(topLevelShootAck, time);

            // -1 means that it was dead or null on client so we need to validate if this is the case
            if (time == -1)
            {
                // todo validation here

                // theres no need to add the projectile to live list if client doesnt
                return;
            }

            var first = topLevelShootAck[0];
            if (!ActiveProjectiles.ContainsKey(first.ObjectId))
                ActiveProjectiles.Add(first.ObjectId, new Dictionary<int, ValidatedProjectile>());

            foreach (var proj in topLevelShootAck)
            {
                proj.Time = time;
                ActiveProjectiles[proj.ObjectId][proj.BulletId] = proj;
            }
        }

        public void PlayerHit(int bulletId, int objectId)
        {
            // The client applies a hit's condition effects as soon as it is hit and only clears them
            // when the server's condition flags change. When the server ignores the hit, the flags
            // never change, so they are sent again; otherwise a stun or paralyze stays on forever.
            if (!ActiveProjectiles.TryGetValue(objectId, out var dict))
            {
                //Console.WriteLine($"[PlayerHit] {Name} -> {Id} not present in VisibleProjectiles List");
                ResendConditions();
                return;
            }

            if (!dict.TryGetValue(bulletId, out var projectile))
            {
                //Console.WriteLine($"[PlayerHit] {Name} -> {bulletId} not present in VisibleProjectiles List");
                ResendConditions();
                return;
            }

            if (projectile.Disabled)
            {
                //Console.WriteLine($"[OtherHit] {Name} -> {bulletId} Projectile Already Disabled: Multihit: {projectileDesc.MultiHit}");
                ResendConditions();
                return;
            }

            OnShotAnswered(projectile, true);

            var elapsedSinceStart = LastClientTime - projectile.Time;
            if (elapsedSinceStart > projectile.ProjectileDesc.LifetimeMS)
            {
                projectile.Disabled = true;
                //Console.WriteLine("[PlayerHit] -> A expired shot tried to hit entity");
                ResendConditions();
                return;
            }

            TakeShot(projectile, bulletId, objectId);
        }

        // A monster's shot has hit us: its damage and effects.
        private void TakeShot(ValidatedProjectile projectile, int bulletId, int objectId)
        {
            var projectileDesc = projectile.ProjectileDesc;
            projectile.Disabled = !projectileDesc.MultiHit;

            var dmg = StatsManager.DamageWithDefense(this, projectile.Damage, projectileDesc.ArmorPiercing, Stats[3]);
            // a bullet stacked on one that just hit us is the same shot to the eye: it adds only
            // what it deals beyond it (StackedShots)
            dmg = UnstackedDamage(projectile, dmg, LastClientTime, out var stacked);
            if (stacked && dmg <= 0)
            {
                ApplyConditionEffect(projectileDesc.Effects);
                return;
            }
            // the Pirate's luck: the shot missed him (its effects too, which the client put on)
            if (dmg > 0 && PirateDodged())
            {
                Replay.Hurt(replay.ReplayRecorder.FromShot, (ushort)projectile.ContainerType, objectId, projectile.Damage, 0,
                    (byte)(replay.ReplayRecorder.FlagDodged | (projectileDesc.ArmorPiercing ? replay.ReplayRecorder.FlagPierce : 0)));
                ResendConditions();
                return;
            }
            // the Vaelith's wings catch the shot whole, to throw it back (Invulnerable or not)
            WingsCatch(projectile.Damage, World.GetEntity(objectId), projectile.StartX, projectile.StartY);
            dmg = ArenaTaken(dmg);
            dmg = RelicAbsorb(dmg);
            dmg = RealmAbsorb(dmg);
            dmg = ShieldedDamage(dmg);
            dmg = FrontlineDamage(dmg);
            dmg = WingsGuard(dmg);
            dmg = WardAbsorb(dmg);
            dmg = Taken(VowedDamage(dmg));
            Health -= dmg;
            OnShotHurt(dmg);
            EnterCombat();
            if (dmg > 0)
                ClimbSlip();

            // items' damageThreshold ("Shots above 50 damage": the Chancellor's Cranium, the Diplomatic
            // Robe) is the shot's damage, before defense: after it, players in good armour hardly ever
            // took 50 and the items never fired
            PlayerHitEffects(projectile.Damage);
            RelicHurt(projectile.Damage);

            ApplyConditionEffect(projectileDesc.Effects);
            World.BroadcastIfVisibleExclude(new DamageMessage()
            {
                TargetId = Id,
                Effects = 0,
                DamageAmount = dmg,
                Kill = Health <= 0,
                BulletId = bulletId,
                ObjectId = Id
            }, this, this);

            var objectDesc = GameServer.Resources.GameData.ObjectDescs[(ushort)projectile.ContainerType];
            Replay.Hurt(replay.ReplayRecorder.FromShot, (ushort)projectile.ContainerType, objectId, projectile.Damage, dmg,
                (byte)((projectileDesc.ArmorPiercing ? replay.ReplayRecorder.FlagPierce : 0) | (stacked ? replay.ReplayRecorder.FlagStacked : 0)));

            if (Health <= 0)
                Death(objectDesc.DisplayId ?? objectDesc.IdName, projectile.Spawned);
        }

        public void EnemyHit(ref TickTime tickTime, int time, int bulletId, int targetId, bool killed)
        {
            if (!ActiveProjectiles.TryGetValue(Id, out var dict))
            {
                //Console.WriteLine($"[EnemyHit] {Name} -> {Id} not present in VisibleProjectiles List");
                return;
            }

            if (!dict.TryGetValue(bulletId, out var projectile))
            {
                //Console.WriteLine($"[EnemyHit] {Name} -> {bulletId} not present in VisibleProjectiles List");
                return;
            }

            if (projectile.Disabled)
            {
                //Console.WriteLine($"[OtherHit] {Name} -> {bulletId} Projectile Already Disabled: Multihit: {projectileDesc.MultiHit}");
                return;
            }

            var projectileDesc = projectile.ProjectileDesc;

            var elapsedSinceStart = time - projectile.Time;
            if (elapsedSinceStart > projectile.LifetimeMS)
            {
                projectile.Disabled = true;
                //Console.WriteLine("[EnemyHit] -> A expired shot tried to hit entity");
                return;
            }

            projectile.Disabled = !projectile.MultiHit;

            var e = World.GetEntity(targetId);
            if(e == null)
                return;

            if (e.Dead)
                return;

            var take = true;
            OnHit(projectile, e, time, ref take);
            if (!take || !Deals)
                return;

            // a soul a Palemaster has out (PaleSoul.cs): the shot wounds its body, against half its
            // defense; the Rust client works out the same, combat.rs
            var soul = e as PaleSoul;
            if (soul != null)
            {
                if (!soul.Holds || PaleSoul.Shut(soul.Body))
                    return;
                e = soul.Body;
            }
            if (e is Enemy && projectile.MultiHit && !projectile.Wounds(e.Id, soul != null))
                return;

            if (e is Enemy)
            {
                var entity = e as Enemy;
                var player = this;

                // a turret's shot weakens over its reach (Turret.Falloff, as the Rust client works it out)
                var damage = projectile.FalloffReach > 0
                    ? Turret.Falloff(projectile.Damage, entity.DistTo(projectile.StartX, projectile.StartY), projectile.FalloffReach)
                    : projectile.Damage;
                // (a Realmforged weapon's form may take its armour piercing away: Player.Realmforged.cs)
                var pierces = projectile.FromWeapon ? RealmPierces(projectileDesc.ArmorPiercing) : projectileDesc.ArmorPiercing;
                var dmg = StatsManager.DamageWithDefense(entity, damage, pierces, soul == null ? entity.Defense : PaleSoul.DefenseOf(entity.Defense));
                // a Sharklord's Blood in the Water: more on a Bloodied enemy (Player.Maw.cs; the
                // Rust client works out the same, combat.rs)
                var bloodied = IsSharklord && Bloodied(entity.Health, entity.MaxHealth);
                if (IsSharklord)
                    dmg = BloodiedDamage(dmg, entity.Health, entity.MaxHealth);
                // a King's Tribute: more on every shot, armour or no (Player.Decree.cs; the Rust
                // client adds the same, combat.rs)
                if (Tribute > 0 && dmg > 0)
                    dmg += TributeBonus(Tribute);
                if (entity.HpFloor > 0)
                    dmg = Math.Clamp(dmg, 0, Math.Max(0, entity.Health - entity.HpFloor));
                entity.Health -= dmg;
                EnterCombat();

                EnemyHitEffects();

                entity.ApplyConditionEffect(projectileDesc.Effects);
                if (projectileDesc.BleedDamage > 0 && entity.Health > 0)
                    entity.Bleed(this, projectileDesc.BleedDamage, projectileDesc.BleedDurationMS);

                World.BroadcastIfVisibleExclude(new DamageMessage()
                {
                    // shown on the soul it struck, but for the one that kills
                    TargetId = soul == null || entity.Health <= 0 ? entity.Id : soul.Id,
                    Effects = 0,
                    DamageAmount = dmg,
                    Kill = entity.Health <= 0,
                    BulletId = bulletId,
                    ObjectId = Id
                }, entity, this);

                entity.DamageCounter.HitBy(this, dmg);

                if (projectile.FromWeapon && Inventory[0]?.ObjectType == projectile.ContainerType)
                {
                    if (Inventory[0].ArmorShred is { } shred && entity.Health > 0)
                        entity.StackShred(shred.Percent, shred.Max, shred.DurationMs);
                    ImprintHit(entity, dmg, entity.Health <= 0, ref tickTime);
                    RelicHit(entity, dmg, entity.Health <= 0, ref tickTime);
                    RealmHit(entity, dmg, entity.Health <= 0, ref tickTime);
                    ArenaHit(entity, dmg, entity.Health <= 0, ref tickTime);
                    ChiHit(bulletId);
                    OverchargedHit(entity, dmg, bulletId, ref tickTime);
                    if (bloodied)
                        FrenzyBloodHit(bulletId);
                    FrontlineHit(dmg);
                }
                else if (!projectile.FromWeapon && Inventory[1]?.ObjectType == projectile.ContainerType)
                {
                    BetweenHit(entity, dmg, projectileDesc, ref tickTime);
                    RealmAbilityHit(entity, dmg, bulletId, ref tickTime);
                }
                // a summon's (AllyShoot fires them as its summoner's)
                else if (!projectile.FromWeapon)
                    RealmAllyHit(entity, dmg, projectile.ContainerType, ref tickTime);

                // At 0 health, as in Enemy.Damage: the client counts a shot that leaves it at 0 as
                // a kill and stops hitting it.
                if (entity.Health <= 0 && !entity.Dead)
                {
                    entity.Death(ref tickTime);
                    // a wall that blocks sight goes with its ground back (Enemy.Death clears the
                    // square of a wall it holds, whatever killed it)
                    int tx = (int)entity.X, ty = (int)entity.Y;
                    if (entity.ObjectDesc.BlocksSight)
                    {
                        World.Map.ClearObject(tx, ty);
                        foreach (var p in World.Players.Values)
                            p.UpdateTiles();
                    }
                }
                // enough of them tear the soul
                else if (soul != null && soul.Wound(dmg))
                    soul.Owner.TearSoul(soul, ref tickTime);
            }

            // a Mechanic's turret is an ally: no player's shot hurts it
            if(e is StaticObject && e is not Turret)
            {
                var s = e as StaticObject;
                if (s.Vulnerable)
                {
                    var dmg = StatsManager.DamageWithDefense(s, projectile.Damage, projectileDesc.ArmorPiercing, s.ObjectDesc.Defense);
                    s.Health -= dmg;

                    World.BroadcastIfVisibleExclude(new DamageMessage()
                    {
                        TargetId = Id,
                        Effects = 0,
                        DamageAmount = dmg,
                        Kill = !s.CheckHP(),
                        BulletId = bulletId,
                        ObjectId = Id
                    }, s, this);
                }
            }
        }

        public void SquareHit(ref TickTime tickTime, int time, int bulletId, int objectId)
        {
            if (!ActiveProjectiles.TryGetValue(objectId, out var dict))
            {
                //Console.WriteLine($"[SquareHit] {Name} -> {objectId} not present in VisibleProjectiles List");
                return;
            }

            if (!dict.TryGetValue(bulletId, out var projectile))
            {
                //Console.WriteLine($"[SquareHit] {Name} -> {bulletId} not present in VisibleProjectiles List");
                return;
            }

            if (projectile.Disabled)
            {
                //Console.WriteLine($"[OtherHit] {Name} -> {bulletId} Projectile Already Disabled: Multihit: {projectileDesc.MultiHit}");
                return;
            }

            OnShotAnswered(projectile, false);
            var projectileDesc = projectile.ProjectileDesc;

            var elapsed = time - projectile.Time;
            //var hitPos = projectile.GetPosition(elapsed, bulletId, projectileDesc);

            var elapsedSinceStart = time - projectile.Time;
            if (elapsedSinceStart > projectileDesc.LifetimeMS)
            {
                projectile.Disabled = true;
                //Console.WriteLine($"[SquareHit] {Name} -> Projectile Expired");
                return;
            }

            // if not seentiles.contains x, y then not valid 

            projectile.Disabled = true;
        }

        public void OtherHit(ref TickTime tickTime, int time, int bulletId, int objectId, int targetId)
        {
            if (!ActiveProjectiles.TryGetValue(objectId, out var dict))
            {
                //Console.WriteLine($"[OtherHit] {Name} -> {objectId} not present in VisibleProjectiles List");
                return;
            }

            if (!dict.TryGetValue(bulletId, out var projectile))
            {
                //Console.WriteLine($"[OtherHit] {Name} -> {bulletId} not present in VisibleProjectiles List");
                return;
            }

            var projectileDesc = projectile.ProjectileDesc;

            if (projectile.Disabled)
            {
                //Console.WriteLine($"[OtherHit] {Name} -> {bulletId} Projectile Already Disabled: Multihit: {projectileDesc.MultiHit}");
                return;
            }

            OnShotAnswered(projectile, false);
            var elapsed = time - projectile.Time;
            var hitPos = projectile.GetPosition(elapsed, bulletId, projectileDesc, SpeedMult / 100f); // Inspired: 1.25 (in whole numbers it was 1)

            var elapsedSinceStart = time - projectile.Time;
            if (elapsedSinceStart > projectileDesc.LifetimeMS)
            {
                projectile.Disabled = true;
                //Console.WriteLine($"[OtherHit] {Name} -> Projectile Expired");
                return;
            }

            var target = World.GetEntity(targetId);
            if (target != null)
            {
                // a monster's shot stopped by a Shield of the Broken Wall's wall
                if (target is WallStone stone && projectile.DamageType == DamageType.Player && !projectile.Disabled)
                    stone.Owner.WallHit(stone, projectile);
                projectile.Disabled = !projectileDesc.MultiHit;
                //Console.WriteLine($"[OtherHit] {Name} -> (Entity) Success, Disabled Projectile");
                return;
            }

            // must be static; a shot worked out past the map's edge has no tile (reading one
            // disconnected everyone who saw the shot)
            var tile = World.Map[(int)hitPos.X, (int)hitPos.Y];
            if (tile.Exists && tile.ObjId == targetId) // still unable to find?
            {
                projectile.Disabled = true;
                //Console.WriteLine($"[OtherHit] {Name} -> (Static) Success, Disabled Projectile");
                return;
            }

            //Console.WriteLine($"[OtherHit] {Name} -> Failure Unknown OtherHit target END OF LOGIC");
        }

        public void HandleProjectileDetection(int time, float x, float y, ref TimedPosition[] moveRecords)
        {
            // todo more validation on records

            var visibleProjectileToRemove = new List<ValueTuple<int, int>>();
            foreach (var dict in ActiveProjectiles)
                foreach (var kvp in dict.Value)
                {
                    var projectileDesc = kvp.Value.ProjectileDesc;

                    var elapsed = time - kvp.Value.Time;
                    if (elapsed >= kvp.Value.LifetimeMS)
                        visibleProjectileToRemove.Add(ValueTuple.Create(dict.Key, kvp.Key));
                }

            foreach (var kvp in visibleProjectileToRemove)
            {
                _ = ActiveProjectiles[kvp.Item1].Remove(kvp.Item2);
                if (ActiveProjectiles[kvp.Item1].Count == 0)
                    ActiveProjectiles.Remove(kvp.Item1);
            }
        }

    }
}
