using Shared;
using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.objects
{
    // What the classes' abilities do.
    partial class Player
    {
        private void AEBulletCreate(Item item, Position target, ActivateEffect eff)
        {
            var shootAngle = Math.Atan2(target.Y - Y, target.X - X);
            var distance = Math.Sqrt(Math.Pow(target.X - X, 2) + Math.Pow(target.Y - Y, 2));
            var adjustedDistance = Math.Max(1, Math.Min(distance, 6.3)); //Minimum of 1 tile to 6.3tiles max range

            var adjustedTargetX = X + adjustedDistance * Math.Cos(shootAngle);
            var adjustedTargetY = Y + adjustedDistance * Math.Sin(shootAngle);

            var angle = shootAngle + eff.OffsetAngle * (Math.PI / 180);

            var prjDesc = item.Projectiles[0];
            if (eff.Type != 0)
            {
                var data = World.GameServer.Resources.GameData;
                prjDesc = data.Items[eff.Type].Projectiles[0];
            }

            var midway = ValidatedProjectile.GetPosition((long)(prjDesc.LifetimeMS / 2), NextAbilityBulletId, prjDesc, (float)angle, 1);
            var startingPos = new Position
            {
                X = (float)(adjustedTargetX - midway.X),
                Y = (float)(adjustedTargetY - midway.Y),
            };

            var shoots = new List<OutgoingMessage>(eff.NumShots);
            for (var i = 0; i < eff.NumShots; i++)
            {
                var fPos = startingPos;
                fPos.X += eff.GapTiles * (float)Math.Sin(-eff.GapAngle * (Math.PI / 180)) * i;
                fPos.Y += eff.GapTiles * (float)Math.Cos(-eff.GapAngle * (Math.PI / 180)) * i;

                var nextBulletId = GetNextBulletId(1, true);
                var damage = ShinyPowered(item, AbilityDamage(Random.Shared.Next(prjDesc.MinDamage, prjDesc.MaxDamage)));
                shoots.Add(new ServerPlayerShoot(Id, nextBulletId, item.ObjectType, fPos, (float)angle, damage, prjDesc));
            }
            World.BroadcastIfVisible(shoots, ref target);
        }

        private void AEObjectToss(Item item, Position target, ActivateEffect eff)
        {
            GameServer.Resources.GameData.IdToObjectType.TryGetValue(eff.Id == null ? eff.ObjectId : eff.Id, out ushort objType);
            target = new Position { X = target.X + eff.OffsetX, Y = target.Y + eff.OffsetY };
            var throwTime = eff.ThrowTime;
            if (eff.ThrowTime != 0)
            {
                World.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.BeachBall,
                    ObjectType = item.ObjectType,
                    TargetObjectId = Id,
                    Pos1 = target,
                    Pos2 = new Position { X = X, Y = Y },
                    Duration = throwTime
                }, this);
            }

            // ThrowTime is already in ms: * 1000 left an invisible object in the world for 25 minutes
            // after every throw, which every nearby player was sent and every tick went through.
            var x = new Placeholder(GameServer, eff.ThrowTime + eff.DelayMS + 1000);
            x.Move(target.X, target.Y);
            x.Z = Z;
            World.EnterWorld(x);

            World.StartNewTimer(throwTime + eff.DelayMS, (world, t) =>
            {
                world.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.AreaBlast,
                    Color = new ARGB(eff.Color != 0 ? eff.Color : 0xffffffff),
                    TargetObjectId = x.Id,
                    Pos1 = new Position() { X = eff.Radius },
                    Pos2 = new Position() { X = Id, Y = 255 }
                }, x);

                // `amount` of them (the Trap of the Vile Spirit's three ships), each given its share of
                // the circle round where they land (SavedAngle: AllyCircle starts them there)
                var count = Math.Max(1, eff.Amount);
                for (var i = 0; i < count; i++)
                {
                    Entity entity = Resolve(World.GameServer, objType);
                    if (entity == null)
                        return;
                    entity.AllyOwnerId = Id;
                    entity.GivesNoXp = true;
                    entity.ApplyConditionEffect(ConditionEffectIndex.Invincible, -1);
                    entity.SavedAngle = count > 1 ? i * MathF.PI * 2 / count : null;
                    entity.Move(target.X, target.Y);
                    // on the thrower's floor, on stacked floors (else the ground's, under them)
                    entity.Z = Z;
                    World.EnterWorld(entity);
                    LeavesInTime(entity, eff);
                }
            });
        }
        private void AEBackpack(TickTime time, Item item, Position target, int slot, int objId, ActivateEffect eff)
        {
            var entity = World.GetEntity(objId);
            var containerItem = entity as Container;
            if (HasBackpack)
            {
                if (containerItem != null)
                    containerItem.Inventory[slot] = item;
                else
                    Inventory[slot] = item;
                return;
            }
            HasBackpack = true;
        }

        private void AEBulletNova(Item item, Position target, ActivateEffect eff)
        {
            var numShots = eff.NumShots == 0 ? 20 : eff.NumShots;
            var projectileDesc = item.Projectiles[0];

            var shoots = new List<OutgoingMessage>(numShots);
            var allyShoots = new List<OutgoingMessage>(numShots);
            for (var i = 0; i < numShots; i++)
            {
                var nextBulletId = GetNextBulletId(1, true);

                var angle = (float)(i * (Math.PI * 2) / numShots);

                var damage = ShinyPowered(item, AbilityDamage(Random.Shared.Next(projectileDesc.MinDamage, projectileDesc.MaxDamage)));
                shoots.Add(new ServerPlayerShoot(Id, nextBulletId, item.ObjectType, target, angle, damage, projectileDesc));
            }

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.Trail,
                Pos1 = target,
                TargetObjectId = Id,
                Color = new ARGB(eff.Color != 0 ? eff.Color : 0xFFFF00AA)
            }, this);
            World.BroadcastIfVisible(shoots, ref target);
        }

        // Removes the effect from allies near, or only those with checkExistingEffect. (It made a bit
        // mask of that effect and cast it to an index, which came out Nothing, so with a check it
        // never fired: no item uses it with one now, the Speedy-clearing lines of the Book of Geb,
        // the Botany Book and Holy Water gone, so Speed is never taken.)
        private void AEClearConditionEffectAura(Item item, Position target, ActivateEffect eff)
        {
            var condition = eff.CheckExistingEffect;
            this.AOE(eff.Range, true, player =>
            {
                if (!condition.HasValue || player.HasConditionEffect(condition.Value))
                    player.RemoveCondition(eff.ConditionEffect.Value);
            });
        }

        private void AEClearConditionEffectSelf(Item item, Position target, ActivateEffect eff)
        {
            var condition = eff.CheckExistingEffect;
            if (!condition.HasValue || HasConditionEffect(condition.Value))
                RemoveCondition(eff.ConditionEffect.Value);
        }

        private void AEConditionEffectAura(Item item, Position target, ActivateEffect eff)
        {
            var duration = eff.DurationMS;
            var range = eff.Range;
            if (eff.UseWisMod)
            {
                duration = (int)(UseWisMod(eff.DurationSec) * 1000);
                range = UseWisMod(eff.Range);
            }

            this.AOE(range, true, player =>
            {
                player.ApplyConditionEffect(new ConditionEffect(eff.ConditionEffect.Value, duration));
                (player as Player)?.BuffedBy(this, duration, eff.ConditionEffect.Value);
            });
            BuffTurrets(X, Y, range, eff.ConditionEffect.Value, duration);

            var color = 0xffffffff;
            if (eff.ConditionEffect.Value == ConditionEffectIndex.Damaging)
                color = 0xffff0000;
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(color),
                Pos1 = new Position() { X = range }
            }, this);
        }

        private void AEConditionEffectSelf(Item item, Position target, ActivateEffect eff)
        {
            var duration = eff.DurationMS;
            if (eff.UseWisMod)
                duration = (int)(UseWisMod(eff.DurationSec) * 1000);

            ApplyConditionEffect(new ConditionEffect(SelfCondition(item, eff), duration));
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = 1 }
            }, this);
        }

        // A tome's Speedy is Swift: half Speedy's speed bonus, for the priest and the players it
        // reaches.
        private static ConditionEffectIndex SelfCondition(Item item, ActivateEffect eff) =>
            item.SlotType == InventoryConstants.TOME_SLOT_TYPE && eff.ConditionEffect == ConditionEffectIndex.Speedy
                ? ConditionEffectIndex.Swift
                : eff.ConditionEffect.Value;

        // A tome's buffs reach the players around the priest, not only the priest: a self buff
        // (Armored, Speedy, a stat boost...) is shared as far as the tome's heal reaches.
        // Drawbacks (Curse, a lowered stat) stay on the priest.
        private float TomeShareRange(Item item)
        {
            if (item.SlotType != InventoryConstants.TOME_SLOT_TYPE)
                return 0;
            var range = 0f;
            foreach (var e in item.ActivateEffects)
            {
                switch (e.Effect)
                {
                    case ActivateEffects.HealNova:
                    case ActivateEffects.ConditionEffectAura:
                    case ActivateEffects.ClearConditionEffectAura:
                    case ActivateEffects.RemoveNegativeConditions:
                        range = Math.Max(range, e.UseWisMod ? UseWisMod(e.Range) : e.Range);
                        break;
                }
            }
            return range;
        }

        private void ShareTomeCondition(Item item, ActivateEffect eff)
        {
            if (eff.ConditionEffect == null || NegativeEffs.Contains(eff.ConditionEffect.Value))
                return;
            var range = TomeShareRange(item);
            if (range <= 0)
                return;

            var duration = eff.DurationMS;
            if (eff.UseWisMod)
                duration = (int)(UseWisMod(eff.DurationSec) * 1000);

            this.AOE(range, true, entity =>
            {
                if (entity == this)
                    return;
                var effect = SelfCondition(item, eff);
                entity.ApplyConditionEffect(new ConditionEffect(effect, duration));
                (entity as Player)?.BuffedBy(this, duration, effect);
            });
            BuffTurrets(X, Y, range, SelfCondition(item, eff), duration);
        }

        private void ShareTomeStatBoost(Item item, ActivateEffect eff)
        {
            if (eff.Amount <= 0)
                return;
            var range = TomeShareRange(item);
            if (range <= 0)
                return;

            var idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            var amount = eff.Amount;
            var stack = eff.NoStack;
            var duration = eff.DurationMS;

            this.AOE(range, true, entity =>
            {
                if (entity == this || entity is not Player player)
                    return;
                player.Stats.Boost.ActivateBoost[idx].Push(amount, stack);
                player.Stats.Boost.ExtendBoostCondition(idx, duration);
                player.Stats.ReCalculateValues();
                player.BuffedBy(this, duration);
                World.StartNewTimer(duration, (world, t) =>
                {
                    player.Stats.Boost.ActivateBoost[idx].Pop(amount, stack);
                    player.Stats.ReCalculateValues();
                });
            });
            BoostTurrets(X, Y, range, (StatDataType)eff.Stats, amount, duration, stack);
        }

        private void AECreate(TickTime time, Item item, Position target, int slot, ActivateEffect eff)
        {
            var gameData = GameServer.Resources.GameData;

            if (!gameData.IdToObjectType.TryGetValue(eff.Id, out ushort objType) ||
                !gameData.Portals.ContainsKey(objType))
                return; // object not found, ignore

            var entity = Resolve(GameServer, objType);
            var timeoutTime = gameData.Portals[objType].Timeout;

            entity.Move(X, Y);
            entity.Z = Z;
            if (timeoutTime > 0)
                entity.SetLifetime(timeoutTime * 1000);
            World.EnterWorld(entity);

            World.StartNewTimer(timeoutTime * 1000, (world, t) => world.LeaveWorld(entity));

            var openedByMsg = gameData.Portals[objType].DungeonName + " opened by " + Name + "!";
            World.Broadcast(new Notification
            {
                Color = new ARGB(0xFF00FF00),
                ObjectId = Id,
                Message = openedByMsg
            });
            World.ForeachPlayer(_ => _.SendInfo(openedByMsg));
        }

        private void AEDecoy(Item item, Position target, ActivateEffect eff)
        {
            var facing = MathF.Atan2(Y - PrevY, X - PrevX);
            float speed = eff.Speed;
            float angleOffset = eff.AngleOffset * (MathF.PI / 180);
            float? distance = eff.Distance != 0 ? eff.Distance : null;
            ushort objType = eff.ObjectId != null ? Resolve(GameServer, eff.ObjectId).ObjectType : (ushort)1813;

            var decoy = new Decoy(this, eff.DurationMS, facing + angleOffset,
                speed == 0 ? target : Position,
                speed, distance, objType);
            decoy.Move(X, Y);
            decoy.Z = Z;
            World.EnterWorld(decoy);

            var numShots = eff.NumShots;
            var wisMult = AbilityWisMult();
            if (eff.NumShots != 0)
            {
                World.StartNewTimer(eff.DurationMS, (world, t) =>
                {
                    var shots = new List<OutgoingMessage>();
                    for (var i = 0; i < numShots; i++)
                    {
                        var nextBulletId = GetNextBulletId(1, true);
                        var projectileDesc = item.Projectiles[0];
                        var angle = (float)(i * (Math.PI * 2) / numShots);

                        var damage = (int)(Random.Shared.Next(projectileDesc.MinDamage, projectileDesc.MaxDamage) * wisMult);

                        shots.Add(new ServerPlayerShoot(Id, nextBulletId, item.ObjectType, decoy.Position, angle, damage, projectileDesc));
                    }

                    World.BroadcastIfVisible(shots, ref target);
                });
            }
        }

        private void AEGenericActivate(Item item, Position target, ActivateEffect eff)
        {
            var targetPlayer = eff.Target.Equals("player");
            var centerPlayer = eff.Center.Equals("player");
            var duration = eff.UseWisMod ? (int)(UseWisMod(eff.DurationSec) * 1000) : eff.DurationMS;
            var range = eff.UseWisMod
                ? UseWisMod(eff.Range)
                : eff.Range;

            if (eff.ConditionEffect != null)
                World.AOE(eff.Center.Equals("mouse") ? target : new Position { X = X, Y = Y }, range, targetPlayer, entity =>
                {
                    if (!entity.HasConditionEffect(ConditionEffectIndex.Stasis) && !entity.HasConditionEffect(ConditionEffectIndex.Invincible))
                    {
                        entity.ApplyConditionEffect(eff.ConditionEffect.Value, duration);
                        // a buff on another player, a debuff on an enemy: assist credit
                        if (entity is Player p)
                            p.BuffedBy(this, duration, eff.ConditionEffect.Value);
                        else if (entity is Enemy e)
                            e.DamageCounter?.DebuffedBy(this, duration);
                    }
                });

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = (EffectType)eff.VisualEffect,
                TargetObjectId = Id,
                Color = new ARGB(eff.Color),
                Pos1 = centerPlayer ? new Position() { X = range } : target,
                Pos2 = new Position() { X = target.X - range, Y = target.Y }
            }, this);
        }

        private void AEHeal(Item item, Position target, ActivateEffect eff)
        {
            if (HasConditionEffect(ConditionEffectIndex.Sick))
                return;
            ActivateHealHp(this, eff.Amount);
        }

        private void AEHealNova(Item item, Position target, ActivateEffect eff)
        {
            var amount = eff.Amount;
            var range = eff.Range;
            if (eff.UseWisMod)
            {
                amount = (int)UseWisMod(eff.Amount, 0);
                range = UseWisMod(eff.Range);
            }

            this.AOE(range, true, player =>
            {
                if (!player.HasConditionEffect(ConditionEffectIndex.Sick))
                    ActivateHealHp(player as Player, amount, from: this);
            });
            HealTurrets(X, Y, range, amount);

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = range }
            }, this);
        }

        // A heal from something this player planted (AllyHeal): the `most` most hurt players within range
        // of it, credited to us as our own would be, and raised by our Wisdom (`wisdom`) as a tome's is.
        // `ring` draws how far it reaches, for a planted thing that doesn't draw that itself.
        public void HealAround(Entity planted, float range, int amount, int most, bool wisdom, bool ring)
        {
            if (wisdom)
                amount = (int)UseWisMod(amount, 0);
            var hurt = new List<Player>();
            planted.AOE(range, true, e =>
            {
                if (e is Player p && !p.Dead && p.Health < p.Stats[0] && !p.HasConditionEffect(ConditionEffectIndex.Sick))
                    hurt.Add(p);
            });
            foreach (var p in hurt.OrderBy(p => (float)p.Health / p.Stats[0]).Take(most))
                ActivateHealHp(p, amount, from: this);
            HealTurrets(planted.X, planted.Y, range, amount);
            if (!ring)
                return;

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = planted.Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = range }
            }, planted);
        }

        private void AELightning(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            const double coneRange = Math.PI / 4;
            var mouseAngle = Math.Atan2(target.Y - Y, target.X - X);

            var startTarget = this.GetNearestEntity(MAX_ABILITY_DIST, false, e => e is Enemy &&
                Math.Abs(mouseAngle - Math.Atan2(e.Y - Y, e.X - X)) <= coneRange);

            if (startTarget == null)
            {
                var angles = new double[] { mouseAngle, mouseAngle - coneRange, mouseAngle + coneRange };
                for (var i = 0; i < 3; i++)
                {
                    var x = (int)(MAX_ABILITY_DIST * Math.Cos(angles[i])) + X;
                    var y = (int)(MAX_ABILITY_DIST * Math.Sin(angles[i])) + Y;
                    World.BroadcastIfVisible(new ShowEffect()
                    {
                        EffectType = EffectType.Trail,
                        TargetObjectId = Id,
                        Color = new ARGB(0xffff0088),
                        Pos1 = new Position()
                        {
                            X = x,
                            Y = y
                        },
                        Pos2 = new Position() { X = 350 }
                    }, ref target);
                }
                return;
            }

            var current = startTarget;
            var targets = new Entity[eff.MaxTargets];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = current;
                var next = current.GetNearestEntity(10, false, e =>
                {
                    if (!(e is Enemy) ||
                        e.HasConditionEffect(ConditionEffectIndex.Invincible) ||
                        e.HasConditionEffect(ConditionEffectIndex.Stasis) ||
                        Array.IndexOf(targets, e) != -1)
                        return false;

                    return true;
                });

                if (next == null)
                    break;

                current = next;
            }

            for (var i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null)
                    break;

                var prev = i == 0 ? this : targets[i - 1];

                var damage = AbilityDamage(eff.TotalDamage);

                (targets[i] as Enemy).Damage(this, ref time, (int)damage, false);

                if (eff.ConditionEffect != null)
                {
                    targets[i].ApplyConditionEffect(new ConditionEffect(eff.ConditionEffect.Value, (int)(eff.EffectDuration * 1000)));
                    (targets[i] as Enemy)?.DamageCounter?.DebuffedBy(this, (int)(eff.EffectDuration * 1000));
                }

                World.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.Lightning,
                    TargetObjectId = prev.Id,
                    Color = new ARGB(0xffff0088),
                    Pos1 = new Position()
                    {
                        X = targets[i].X,
                        Y = targets[i].Y
                    },
                    Pos2 = new Position() { X = 350 }
                }, this);
            }
        }

        private void AEMagic(Item item, Position target, ActivateEffect eff)
        {
            ActivateHealMp(this, eff.Amount);
        }

        private void AEMagicNova(Item item, Position target, ActivateEffect eff)
        {
            this.AOE(eff.Range, true, player =>
                ActivateHealMp(player as Player, eff.Amount, from: this));

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = eff.Range }
            }, this);
        }

        private void AEPoisonGrenade(Item item, Position target, ActivateEffect eff)
        {
            // an assassin's poison may carry further (throwRange)
            target = ClampAbilityTarget(target, eff.ThrowRange > 0 ? eff.ThrowRange : MAX_ABILITY_DIST);
            var impDamage = AbilityDamage(eff.ImpactDamage);
            var poison = AbilityDamage(eff.TotalDamage);

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.BeachBall,
                ObjectType = item.ObjectType,
                TargetObjectId = Id,
                Pos1 = target,
                Pos2 = new Position { X = X, Y = Y },
                Duration = eff.ThrowTime
            }, this);

            // ThrowTime is already in ms: * 1000 left an invisible object in the world for 25 minutes
            // after every throw, which every nearby player was sent and every tick went through.
            var x = new Placeholder(GameServer, eff.ThrowTime + 1000);
            x.Move(target.X, target.Y);
            x.Z = Z;
            World.EnterWorld(x);

            World.StartNewTimer(eff.ThrowTime, (world, t) =>
            {
                world.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.AreaBlast,
                    Color = new ARGB(eff.Color != 0 ? eff.Color : 0xffffffff),
                    TargetObjectId = x.Id,
                    Pos1 = new Position() { X = eff.Radius },
                    Pos2 = new Position() { X = Id, Y = 255 }
                }, x);

                // Pestilence of Skuld: what dies poisoned by this throw spreads it (Contagion)
                var plague = item.RelicPower == "Contagion" ? new Plague() : null;
                world.AOE(target, eff.Radius, false, entity =>
                {
                    // the impact first, then the poison; a poison without one sends no 0-damage hit
                    if (impDamage > 0)
                        ((Enemy)entity).Damage(this, ref t, impDamage, true);
                    if (poison > 0)
                        PoisonEnemy(world, (Enemy)entity, poison, eff.DurationMS, eff.Radius, plague);
                    // and its condEffect, for condDuration (the Infernal Brimstone Poison's Curse)
                    if (eff.ConditionEffect is { } cond && eff.EffectDuration > 0)
                    {
                        entity.ApplyConditionEffect(cond, (int)(eff.EffectDuration * 1000));
                        ((Enemy)entity).DamageCounter?.DebuffedBy(this, (int)(eff.EffectDuration * 1000));
                    }
                });
                if (world == World)
                    RealmFlaskLands(item, target, eff.Radius);
            });
        }

        private void AERemoveNegativeConditions(Item item, Position target, ActivateEffect eff)
        {
            this.AOE(eff.Range, true, player =>
            {
                foreach (var effect in NegativeEffs)
                    player.RemoveCondition(effect);
            });
            foreach (var turret in Turret.TurretsNear(World, X, Y, eff.Range))
                foreach (var effect in NegativeEffs)
                    turret.RemoveCondition(effect);
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = eff.Range }
            }, this);
        }

        private void AERemoveNegativeConditionSelf(Item item, Position target, ActivateEffect eff)
        {
            foreach (var effect in NegativeEffs)
                RemoveCondition(effect);
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = 1 }
            }, this);
        }

        // the condition a held ability (MultiPhase, with an effect of its own) gives while its key is
        // held and mana lasts (Player.Effects takes it off when the mana runs out)
        private ConditionEffectIndex? _heldAbilityEffect;

        internal void AEShurikenAbility(int time, TickTime tickTime, Item item, Position target, ActivateEffect eff, int useType)
        {
            ConditionEffectIndex effect = ConditionEffectIndex.NinjaSpeedy;
            if (eff.ConditionEffect != null)
                effect = (ConditionEffectIndex)eff.ConditionEffect;
            switch (useType)
            {
                case START_USE:
                    if (effect != ConditionEffectIndex.NinjaSpeedy)
                    {
                        ApplyPermanentConditionEffect(ConditionEffectIndex.ManaDeplete);
                        _heldAbilityEffect = effect;
                    }
                    ApplyPermanentConditionEffect(effect);
                    break;
                case END_USE:
                    if (Mana >= item.MpEndCost)
                        Mana -= item.MpEndCost;
                    RemoveCondition(effect);
                    // its drain ends with it: it went on until the mana was nearly out
                    RemoveCondition(ConditionEffectIndex.ManaDeplete);
                    _heldAbilityEffect = null;
                    break;
            }
        }

        private void AEStatBoostAura(Item item, Position target, ActivateEffect eff)
        {
            var idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            var amount = eff.Amount;
            var duration = eff.DurationMS;
            var range = eff.Range;
            // noStack (the seals): using it again while it lasts refreshes the boost instead of
            // adding half of it again on top
            var stack = eff.NoStack;
            if (eff.UseWisMod)
            {
                amount = (int)UseWisMod(eff.Amount, 0);
                duration = (int)(UseWisMod(eff.DurationSec) * 1000);
                range = UseWisMod(eff.Range);
            }

            this.AOE(range, true, player =>
            {
                if (player.HasConditionEffect(ConditionEffectIndex.HpBoost))
                    return;

                ((Player)player).Stats.Boost.ActivateBoost[idx].Push(amount, stack);
                ((Player)player).Stats.Boost.ExtendBoostCondition(idx, duration);
                ((Player)player).Stats.ReCalculateValues();
                ((Player)player).BuffedBy(this, duration);

                World.StartNewTimer(duration, (world, t) =>
                {
                    ((Player)player).Stats.Boost.ActivateBoost[idx].Pop(amount, stack);
                    ((Player)player).Stats.ReCalculateValues();
                });
            });
            BoostTurrets(X, Y, range, (StatDataType)eff.Stats, amount, duration, stack);

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.AreaBlast,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff),
                Pos1 = new Position() { X = range }
            }, this);
        }

        private void AEStatBoostSelf(Item item, Position target, ActivateEffect eff)
        {
            var idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            var s = eff.Amount;
            var stack = eff.NoStack;
            Stats.Boost.ActivateBoost[idx].Push(s, stack);
            Stats.Boost.ExtendBoostCondition(idx, eff.DurationMS);
            Stats.ReCalculateValues();
            World.StartNewTimer(eff.DurationMS, (world, t) =>
            {
                Stats.Boost.ActivateBoost[idx].Pop(s, stack);
                Stats.ReCalculateValues();
            });

            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.Potion,
                TargetObjectId = Id,
                Color = new ARGB(0xffffffff)
            }, this);
        }

        private void AETeleport(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            TeleportPosition(time, target, true);
        }

        private void AETrap(Item item, Position target, ActivateEffect eff)
        {
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.BeachBall,
                ObjectType = item.ObjectType,
                TargetObjectId = Id,
                Pos1 = target,
                Pos2 = new Position { X = X, Y = Y },
                Duration = eff.ThrowTime
            }, this);

            // lands when the throw does (1.5 s unless the item says)
            World.StartNewTimer(eff.ThrowTime, (world, t) =>
            {
                var trap = new Trap(this, eff.Radius, AbilityDamage(eff.TotalDamage), eff.ConditionEffect ?? ConditionEffectIndex.Slowed, eff.EffectDuration);
                trap.Move(target.X, target.Y);
                trap.Z = Z;
                RealmTrap(item, trap);
                world.EnterWorld(trap);
            });
        }

        private void AEVampireBlast(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            var pkts = new List<OutgoingMessage>()
            {
                new ShowEffect()
                {
                    EffectType = EffectType.Trail,
                    TargetObjectId = Id,
                    Pos1 = target,
                    Color = new ARGB(0xFFFF0000)
                },
                new ShowEffect
                {
                    EffectType = EffectType.Diffuse,
                    Color = new ARGB(0xFFFF0000),
                    TargetObjectId = Id,
                    Pos1 = target,
                    Pos2 = new Position { X = target.X + eff.Radius, Y = target.Y }
                }
            };

            World.BroadcastIfVisible(pkts[0], ref target);
            World.BroadcastIfVisible(pkts[1], ref target);

            var totalDmg = 0;
            var effDamage = AbilityDamage(eff.TotalDamage);
            var enemies = new List<Enemy>();

            World.AOE(target, eff.Radius, false, enemy =>
            {
                enemies.Add(enemy as Enemy);
                totalDmg += (enemy as Enemy).Damage(this, ref time, (int)effDamage, false);
            });

            var players = new List<Player>();
            this.AOE(eff.Radius, true, player =>
            {
                if (!player.HasConditionEffect(ConditionEffectIndex.Sick))
                {
                    players.Add(player as Player);
                    ActivateHealHp(player as Player, totalDmg, from: this);
                }
            });
            HealTurrets(X, Y, eff.Radius, totalDmg);

            if (enemies.Count > 0 && players.Count > 0)
            {
                for (var i = 0; i < 5; i++)
                {
                    var a = Random.Shared.NextLength(enemies);
                    var b = Random.Shared.NextLength(players);

                    World.BroadcastIfVisible(new ShowEffect()
                    {
                        EffectType = EffectType.Flow,
                        TargetObjectId = b.Id,
                        Pos1 = new Position() { X = a.X, Y = a.Y },
                        Color = new ARGB(0xffffffff)
                    }, ref target);
                }
            }
        }

        // plague: an enemy that dies while poisoned spreads it (Contagion, Player.RelicPowers.cs),
        // from a cloud of `radius`
        // what something this player summoned poisons (AllyPoison)
        internal void PoisonFrom(Enemy enemy, int totalDmg, int durationMs) =>
            PoisonEnemy(World, enemy, totalDmg, durationMs, 0, null);

        private void PoisonEnemy(World world, Enemy enemy, int totalDmg, int durationMs, float radius, Plague plague)
        {
            // Poison ignores defense, as in the original game, and is spread evenly over its
            // duration: one hit a second, with whatever is left on the last one.
            durationMs = Math.Max(1, durationMs);
            var elapsed = 0;
            var sinceHit = 0;
            var dealt = 0;

            WorldTimer tmr = null;

            // (it died poisoned, by this or anything else: the plague climbs out of it)
            bool fell(World w)
            {
                if (plague != null && enemy.Dead && enemy.ObjectDesc.Enemy)
                    Contagion(w, new Position(enemy.X, enemy.Y), radius, totalDmg, durationMs, plague);
                return true;
            }

            bool poisonTick(World w, TickTime t)
            {
                if (enemy.Dead)
                    return fell(w);
                if (enemy.World != w)
                    return true;

                elapsed += t.ElapsedMsDelta;
                sinceHit += t.ElapsedMsDelta;

                var done = elapsed >= durationMs;
                if (sinceHit >= 1000 || done)
                {
                    sinceHit = 0;
                    var owed = (int)((long)totalDmg * Math.Min(elapsed, durationMs) / durationMs) - dealt;
                    if (owed > 0)
                    {
                        dealt += owed;
                        enemy.Damage(this, ref t, owed, true);
                    }
                }

                if (enemy.Dead)
                    return fell(w);
                if (done)
                    return true;

                tmr.Reset();
                return false;
            }

            tmr = world.StartNewTimer(0, poisonTick);
        }

        // The mystic orbs': enemies near the target lose amount% of their defense for the duration
        // (Enemy.ShredArmor).
        private void ArmorShred(Position target, ActivateEffect eff)
        {
            var radius = eff.Radius > 0 ? eff.Radius : 3;
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.Concentrate,
                TargetObjectId = Id,
                Pos1 = target,
                Pos2 = new Position() { X = target.X + radius, Y = target.Y },
                Color = new ARGB(0xffb04020)
            }, ref target);

            World.AOE(target, radius, false, enemy =>
            {
                if (enemy is not Enemy e || e.HasConditionEffect(ConditionEffectIndex.Invincible))
                    return;
                e.ShredArmor(eff.Amount / 100.0, eff.DurationMS);
                World.BroadcastIfVisible(new Notification()
                {
                    ObjectId = e.Id,
                    Color = new ARGB(0xffb04020),
                    Message = $"-{eff.Amount}% Armor",
                    PlayerId = Id
                }, e);
            });
        }

        private void StasisBlast(Item item, Position target, ActivateEffect eff)
        {
            World.BroadcastIfVisible(new ShowEffect()
            {
                EffectType = EffectType.Concentrate,
                TargetObjectId = Id,
                Pos1 = target,
                Pos2 = new Position() { X = target.X + 3, Y = target.Y },
                Color = new ARGB(0xffffffff)
            }, ref target);

            World.AOE(target, 3, false, (Action<Entity>)(enemy =>
            {
                if (enemy.HasConditionEffect(ConditionEffectIndex.StasisImmune))
                {
                    World.BroadcastIfVisible(new Notification()
                    {
                        ObjectId = enemy.Id,
                        Color = new ARGB(0xff00ff00),
                        Message = "Immune",
                        PlayerId = Id
                    }, enemy);
                }
                else if (!enemy.HasConditionEffect(ConditionEffectIndex.Stasis) && !enemy.HasConditionEffect(ConditionEffectIndex.StasisImmune))
                {
                    enemy.ApplyConditionEffect(ConditionEffectIndex.Stasis, eff.DurationMS);

                    World.StartNewTimer(eff.DurationMS - 200, (Action<World, TickTime>)((world, t) => enemy.ApplyConditionEffect(ConditionEffectIndex.StasisImmune, 3200)));

                    World.BroadcastIfVisible(new Notification()
                    {
                        ObjectId = enemy.Id,
                        Color = new ARGB(0xffff0000),
                        Message = "Stasis",
                        PlayerId = Id
                    }, enemy);
                }
            }));
        }
    }
}
