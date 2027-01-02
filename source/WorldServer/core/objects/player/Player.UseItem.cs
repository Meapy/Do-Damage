using Shared.database.character.inventory;
using Shared.pets;
using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.commands.doomed;
using WorldServer.core.net.datas;
using WorldServer.core.net.handlers;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.objects
{
    partial class Player
    {
        public const int MAX_ABILITY_DIST = 14;
        public const int MAX_ABILITY_DIST_SQR = MAX_ABILITY_DIST * MAX_ABILITY_DIST;

        // A throw aimed past MAX_ABILITY_DIST lands at MAX_ABILITY_DIST towards it: the mana is
        // already spent by then, so it mustn't fizzle (the client lets you aim as far as you can see).
        private Position ClampAbilityTarget(Position target, float maxDist = MAX_ABILITY_DIST)
        {
            var dx = target.X - X;
            var dy = target.Y - Y;
            var distSqr = dx * dx + dy * dy;
            if (distSqr <= maxDist * maxDist)
                return target;
            var scale = maxDist / Math.Sqrt(distSqr);
            return new Position(X + dx * scale, Y + dy * scale);
        }

        // In the Oryx chain's stages an ability moves a player (a teleport, a Samurai dash) only where
        // they could walk: their gates hold the players back until a court or the trees are dead, and
        // shut behind them when Oryx wakes, so jumping one would wake him early or join a fight that's
        // sealed. Elsewhere a teleport may cross walls, as ever.
        private bool CanAbilityMoveTo(Position target) =>
            Client.Account.Admin || !OryxChain.IsStage(World) || World.Levels != null
            || World.WalkReachable(X, Y, target.X, target.Y);

        public const int DEFAULT_USE = 0;
        public const int START_USE = 1;
        public const int END_USE = 2;

        public static readonly ConditionEffectIndex[] NegativeEffs = new ConditionEffectIndex[]
        {
            ConditionEffectIndex.Slowed,
            ConditionEffectIndex.Paralyzed,
            ConditionEffectIndex.Weak,
            ConditionEffectIndex.Stunned,
            ConditionEffectIndex.Confused,
            ConditionEffectIndex.Blind,
            ConditionEffectIndex.Quiet,
            ConditionEffectIndex.ArmorBroken,
            ConditionEffectIndex.Bleeding,
            ConditionEffectIndex.Dazed,
            ConditionEffectIndex.Sick,
            ConditionEffectIndex.Drunk,
            ConditionEffectIndex.Hallucinating,
            ConditionEffectIndex.Hexed,
            ConditionEffectIndex.Curse,
            ConditionEffectIndex.Unstable
        };

        public void UseItem(int clientTime, TickTime time, int objId, int slot, Position pos, int useType)
        {
            var entity = World.GetEntity(objId);
            if (entity == null)
            {
                Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            if (entity is Player && objId != Id)
            {
                Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            if (World.DisableAbilities && slot == 1 && entity is Player) // ability slot
            {
                Client.Disconnect("Attempting to activate ability in a disabled world");
                return;
            }

            if (World is DailyQuestWorld)
            {
                entity.ForceUpdate(slot);
                SendInfo("You cannot use items while in the Marketplace!");
                Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // using an item straight from a bag or chest takes it out too, so the same rules as taking it;
            // and a guild vault chest another world server changed takes its new items first
            var vault = GuildHallWorld.IsVaultChest(entity) ? (GuildHallWorld)entity.World : null;
            var notTheirs = entity is Container chest ? IMessageHandler.TakeRefusal(this, chest) : null;
            if (notTheirs == null && vault != null && this.DistTo(entity) <= 3 && !vault.Fresh((Container)entity))
                notTheirs = GuildHallWorld.VaultChanged;
            if (notTheirs != null)
            {
                entity.ForceUpdate(slot);
                if (notTheirs != "")
                    SendError(notTheirs);
                Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            // Hard Mode: only what's its own, and a sealed item stays put while its character lives
            if (!HardModeRules.MayUseFrom(this, entity, slot, out var hardWhy))
            {
                entity.ForceUpdate(slot);
                SendError(hardWhy);
                Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            var container = entity as IContainer;
            if (this.DistTo(entity) > 3)
            {
                entity.ForceUpdate(slot);
                Client.SendPacket(new InvResult() { Result = 1 });
                return;
            }

            var containerInventory = container?.Inventory.CreateTransaction();

            // get item
            Item item = null;
            PotionStack fromStack = null;
            foreach (var stack in PotionStacks.Where(stack => stack.Slot == slot))
            {
                item = stack.Pop();
                if (item == null)
                    return;
                fromStack = stack;
                break;
            }

            if (item == null)
            {
                if (container == null)
                    return;
                item = containerInventory[slot];
            }

            if (item == null)
                return;

            if (container is GiftChest)
            {
                entity.ForceUpdate(slot);
                Client.SendPacket(new InvResult() { Result = 1 });
                SendError("Can't use items if they are in a Gift Chest.");
                return;
            }

            // An item that can't be used here stays where it was: a potion goes back on its stack,
            // and the slot is sent again, because the client empties it as soon as it asks to use it.
            void Refuse(string error)
            {
                fromStack?.Push(item);
                entity.ForceUpdate(slot);
                if (error != null)
                    SendError(error);
                Client.SendPacket(new InvResult() { Result = 1 });
            }

            // a Shard of the Mad God used from the inventory goes to the Pen Keeper, who keeps it for the
            // account towards raising a pet to Large (Player.PetPen.cs), wherever you are
            if (container == this && item.ObjectId.StartsWith(PetFood.ShardPrefix))
            {
                var answer = TradeTarget != null ? null : GiveShards(new[] { slot });
                if (answer == null)
                    Refuse("You can't use that while trading.");
                else
                {
                    entity.ForceUpdate(slot);
                    (answer.Ok ? (Action<string>)SendInfo : SendError)(answer.Message);
                    if (answer.Ok)
                        Client.SendPacket(answer);
                }
                return;
            }

            // make sure not trading and trying to cunsume item
            if (TradeTarget != null && item.Consumable)
            {
                Refuse("You can't use that while trading.");
                return;
            }

            // a Bard's lute while its song plays: a note in time, not a new song (Player.Ballad.cs)
            if (slot == 1 && entity == this && container == this && PlayNote(clientTime, time, item, pos))
                return;

            if (Mana < MpCostOf(item, slot))
            {
                Refuse(null);
                return;
            }

            // a stat potion goes to the storage for a stat already at its highest, so with that storage
            // full it isn't spent: all of it, so a Potion of Oryx doesn't raise its other stats and stay
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.IncrementStat && PotionStorageFull(eff, out var stat))
                {
                    Refuse($"Your {PotionNames[stat]} potion storage is full..");
                    return;
                }
            // an Infernal potion only for a maxed stat, and up to its five potions' worth past it
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.OvercapStat && OvercapRefusal(eff) is string why)
                {
                    Refuse(why);
                    return;
                }

            // no ability while Silenced (the Infernal Brimstone Poison does it to its user)
            if (slot == 1 && entity == this && HasConditionEffect(ConditionEffectIndex.Silenced))
            {
                Refuse("You are silenced.");
                return;
            }

            // a potion that only heals isn't spent while Sick, when it would heal nothing (AEHeal);
            // one that does more (Holy Water's cure, a brew's buff) still works for the rest
            if (HasConditionEffect(ConditionEffectIndex.Sick) && OnlyHeals(item))
            {
                Refuse("You can't heal while Sick.");
                return;
            }

            // the Duat's gear: not while its wall still stands or its ka rest, nor a Stabilizer for an
            // anvil already stable (Player.DuatPowers.cs)
            if (DuatRefusal(item, entity == this ? slot : -1, pos) is string duatWhy)
            {
                Refuse(duatWhy.Length > 0 ? duatWhy : null);
                return;
            }

            // a halo's forcefield, a censer's ward, a Vaelith's wings (their Invulnerable start) or an Adept's line not again before
            // its cooldown is over, as the client waits it out; a little slack for the trip
            // (other abilities' cooldowns are still the client's alone)
            if (slot == 1 && entity == this && item.Cooldown >= 1 && item.ActivateEffects.Any(e => e.Effect == ActivateEffects.Forcefield || e.Effect == ActivateEffects.Ward
                || e.Effect == ActivateEffects.Judgement || e.Effect == ActivateEffects.DrawGlyph
                || e.Effect == ActivateEffects.BuildTower && IsMechanicTurret(e)))
            {
                var now = Environment.TickCount64;
                if (now < _abilityReadyAt - AbilityCooldownSlackMs && !Overcharged)
                {
                    Refuse(null);
                    return;
                }
                _abilityReadyAt = now + (long)(item.Cooldown * 1000);
            }

            // a plane walk (a teleport that makes you invisible) only once you've been seen for half a
            // second: the Planewalker's cooldown was shorter than its invisibility, so it could be used
            // again and again without ever showing (its <Cooldown> now covers both, 6 s, but invisibility
            // from elsewhere still counts); a little slack for the trip
            if (slot == 1 && entity == this && PlaneWalks(item)
                && Environment.TickCount64 - _lastInvisibleAt < VisibleBeforeInvisibleMs - VisibleSlackMs)
            {
                Refuse(null);
                return;
            }

            // a Hard Mode character has one loot boost at a time: another isn't spent while it runs
            if (IsHardMode && LDBoostTime > 0 && (item.LDBoosted && item.Timer > 0 || item.ActivateEffects.Any(e => e.Effect == ActivateEffects.LDBoost)))
            {
                Refuse(HardModeRules.OneLootBoost);
                return;
            }

            // a forge shard goes to the forge storage, so with that full it isn't spent
            if (ForgeStorage.Full(this, item.ObjectId))
            {
                Refuse($"Your forge storage holds no more {item.ObjectId}s.");
                return;
            }

            // a closed dungeon's key isn't spent (SealedDungeons)
            var closedWhy = SealedDungeons.WhyItem(item.ObjectId);
            if (closedWhy != null && !Client.Account.Admin)
            {
                Refuse(closedWhy);
                return;
            }

            // an incantation is only spent where it works: in its dungeon, beside its locked portal
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.ChangeObject && ChangeObjectTarget(eff, out var why) == null)
                {
                    Refuse(why);
                    return;
                }

            // a Necromantic Relic only beside the remains of a boss it can raise (BossResurrection), a
            // new player's one only in the dungeon that's theirs
            if (item.ObjectId == adventurers.Guides.Relic && World?.OwnedBy != AccountId)
            {
                Refuse("Morrow's Relic only raises Elder Limon, in the Elder Sprite World Morrow opens for you.");
                return;
            }
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.Resurrect && resurrection.BossResurrection.RemainsNear(this, eff.Radius, out var noRemains) == null)
                {
                    Refuse(noRemains);
                    return;
                }

            // a pet generator that's used up (Lil' Oryx's) isn't spent on the pet its user already has
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.PermaPet && item.Consumable)
                {
                    var gameData = GameServer.Resources.GameData;
                    if (eff.ObjectId == null || !gameData.IdToObjectType.TryGetValue(eff.ObjectId, out var petType))
                    {
                        Refuse("This item doesn't work yet.");
                        return;
                    }
                    if (PetId == petType)
                    {
                        Refuse($"You already have {gameData.ObjectDescs[petType].DisplayName}.");
                        return;
                    }
                }

            // nor one whose pet out would go back into its stone in the gift chest, which keeps no
            // food: a fed pet came back at level 1 when the inventory was full (2.6.12)
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.PermaPet && PetId != 0 && !RoomForPetStone(PetId) && !FreesStoneSlot(container, slot, item))
                {
                    Refuse("Make room in your inventory for your pet's stone first.");
                    return;
                }

            // a Samurai cut whose dash would end in a wall isn't spent for nothing
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.SamuraiAbility && SamuraiDest(pos) is var dest
                    && (!World.IsPassable(dest.X, dest.Y) || !CanAbilityMoveTo(dest)))
                {
                    Refuse("You can't dash there.");
                    return;
                }
            // nor a Mechanic's turret thrown onto a wall or anything standing in the way
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.BuildTower && IsMechanicTurret(eff) && TurretSpot(pos, eff) is var spot
                    && !World.IsPassable(spot.X, spot.Y))
                {
                    Refuse("You can't build there.");
                    return;
                }
            // nor a Druid's pearl thrown onto a wall
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.TidePearl && PearlSpot(pos, eff) is var landing
                    && !World.IsPassable(landing.X, landing.Y))
                {
                    Refuse("You can't throw your pearl there.");
                    return;
                }
            // nor a teleport (the Rogue's and Trickster's) past a gate that's still shut
            foreach (var eff in item.ActivateEffects)
                if (eff.Effect == ActivateEffects.Teleport && !CanAbilityMoveTo(pos))
                {
                    Refuse("You can't teleport there.");
                    return;
                }

            // an item whose effect the server can't carry out isn't spent for nothing
            if (!CanCarryOut(item))
            {
                Refuse("This item doesn't work yet.");
                return;
            }

            // use item
            var slotType = 10;
            if (slot < containerInventory.Length)
            {
                slotType = container.SlotTypes[slot];

                if (item.TypeOfConsumable)
                {
                    var gameData = GameServer.Resources.GameData;
                    var db = GameServer.Database;
                    var dosesLeft = 0;

                    if (item.Consumable)
                    {
                        // a pet generator's food and raise (Player.PetPen.cs), read before its slot is
                        // emptied, from whatever it was used from: a stone used from a vault chest or a
                        // bag came out at level 1 and left its food behind on the empty slot (2.6.12)
                        if (item.ActivateEffects.Any(e => e.Effect == ActivateEffects.PermaPet) && slot < container.Inventory.Data.Length)
                        {
                            _usedPetData = container.Inventory.Data[slot];
                            container.Inventory.Data[slot] = null;
                        }
                        Item successor = null;
                        if (item.SuccessorId != null)
                            successor = gameData.Items[gameData.IdToObjectType[item.SuccessorId]];
                        // an item of many doses with no next one (the super elixirs) counts them
                        // down on itself and stays until its last: it used to go after one
                        dosesLeft = slot < container.Inventory.Data.Length ? ItemData.DosesLeft(item, container.Inventory.Data[slot]) : 0;
                        containerInventory[slot] = dosesLeft > 1 ? item : successor;

                        if (container is GiftChest)
                        {
                            var trans = db.Conn.CreateTransaction();

                            if (successor != null)
                                db.SwapGift(Client.Account, item.ObjectType, successor.ObjectType, trans);
                            else
                                db.RemoveGift(Client.Account, item.ObjectType, trans);
                            trans.Execute();
                        }
                    }

                    if (!Inventory.Execute(containerInventory)) // can result in the loss of an item if inv trans fails..
                    {
                        // the stone stays, so its food goes back on it
                        if (_usedPetData != null && slot < container.Inventory.Data.Length)
                            container.Inventory.Data[slot] = _usedPetData;
                        _usedPetData = null;
                        entity.ForceUpdate(slot);
                        return;
                    }
                    if (item.Consumable && containerInventory[slot] == null)
                        vault?.Log(this, false, item);
                    if (dosesLeft > 0)
                    {
                        container.Inventory.Data[slot] = ItemData.WithDoses(item, container.Inventory.Data[slot], dosesLeft - 1);
                        // the client emptied the slot when it asked; the item is still there
                        if (dosesLeft > 1)
                            entity.ForceUpdate(slot);
                    }

                    if (slotType > 0)
                    {
                        FameCounter.UseAbility();
                    }
                    else
                    {
                        // every potion counts for the records, stat potions as well as health and magic
                        if (item.Potion || item.ActivateEffects.Any(eff => eff.Effect == ActivateEffects.Heal ||
                                                            eff.Effect == ActivateEffects.HealNova ||
                                                            eff.Effect == ActivateEffects.Magic ||
                                                            eff.Effect == ActivateEffects.MagicNova))
                        {
                            FameCounter.DrinkPot();
                        }
                    }

                    Activate(clientTime, time, item, slot, pos, objId, useType);
                    DuatConsumed(item);
                    return;
                }

                if (slotType > 0)
                    FameCounter.UseAbility();
            }
            else
                FameCounter.DrinkPot();

            bool canUse = item.InvUse || item.Consumable || item.SlotType == slotType || Client.Account.Admin;

            if (canUse)
            {
                // the health it was used at (the Seal of the Weighing's heart), before its heals
                var hpBefore = Health;
                Activate(clientTime, time, item, slot, pos, objId, useType);

                if (item.SlotType == slotType || (Client.Account.Admin && slot == 1))
                {
                    AbilityUseEffects(pos);
                    if (slot == 1 && objId == Id)
                    {
                        AbilityBoosts();
                        RelicAbility(pos, ref time);
                        // (a Blademaster's coat gives these with Thousand Cuts alone)
                        var full = !BladesHold(item);
                        if (full)
                            RealmAbility(item, pos, ref time);
                        BetweenAbility(pos, ref time);
                        if (full)
                            CrucibleAbility(pos, ref time);
                        DuatAbility(pos, hpBefore, ref time);
                    }
                }
            }
            else
            {
                Client.SendPacket(new InvResult() { Result = 1 });
            }
        }

        // a consumable whose every effect heals its user's health: a health potion, an elixir, a cake
        public static bool OnlyHeals(Item item) =>
            item.Consumable && item.ActivateEffects.Length > 0 && item.ActivateEffects.All(e => e.Effect == ActivateEffects.Heal);

        public static void HealDiscrete(Player player, int amount, bool magic)
        {
            if (amount <= 0)
                return;

            if (magic)
            {
                var maxMp = player.Stats[1];
                var newMp = Math.Min(maxMp, player.Mana + amount);
                if (newMp == player.Mana || player.ManaHeld)
                    return;
                player.Mana = newMp;
                return;
            }

            var maxHp = player.Stats[0];
            var newHp = Math.Min(maxHp, player.Health + amount);
            if (newHp == player.Health)
                return;

            player.Health = newHp;
        }

        // from: the player whose ability heals, for assist credit (Player.HealedBy)
        public static void ActivateHealHp(Player player, int amount, bool broadcastSelf = false, Player from = null)
        {
            if (amount <= 0)
                return;

            var maxHp = player.Stats[0];
            var newHp = Math.Min(maxHp, player.Health + amount);
            if (newHp == player.Health)
                return;
            player.HealedBy(from, newHp - player.Health, maxHp);

            var effect = new ShowEffect()
            {
                EffectType = EffectType.Potion,
                TargetObjectId = player.Id,
                Color = new ARGB(0xffffffff)
            };

            var notif = new Notification()
            {
                Color = new ARGB(0xff00ff00),
                ObjectId = player.Id,
                Message = "+" + (newHp - player.Health)
            };

            if (broadcastSelf)
            {
                player.Client.SendPacket(effect);
                player.Client.SendPacket(notif);

            }
            else
            {
                player.World.BroadcastIfVisible(effect, player);
                player.World.BroadcastIfVisible(notif, player);
            }

            player.Health = newHp;
        }

        public static void ActivateHealMp(Player player, int amount, bool broadcastSelf = false, Player from = null)
        {
            var maxMp = player.Stats[1];
            var newMp = Math.Min(maxMp, player.Mana + amount);
            if (newMp == player.Mana || player.ManaHeld)
                return;
            player.HealedBy(from, newMp - player.Mana, maxMp);

            var effect = new ShowEffect()
            {
                EffectType = EffectType.Potion,
                TargetObjectId = player.Id,
                Color = new ARGB(0xffffffff)
            };

            var notif = new Notification()
            {
                Color = new ARGB(0xff6084E0),
                ObjectId = player.Id,
                Message = "+" + (newMp - player.Mana)
            };

            if (broadcastSelf)
            {
                player.Client.SendPacket(effect);
                player.Client.SendPacket(notif);

            }
            else
            {
                player.World.BroadcastIfVisible(effect, player);
                player.World.BroadcastIfVisible(notif, player);
            }

            player.Mana = newMp;
        }

        private void OnOtherActivate(ActivateEffect eff, Item item, Position target)
        {
            switch (eff.Effect)
            {
                case ActivateEffects.GenericActivate:
                    AEGenericActivate(item, target, eff);
                    break;
                case ActivateEffects.Shoot: break; // handled in PlayerShoot.cs
                case ActivateEffects.Heal:
                    AEHeal(item, target, eff);
                    break;
                case ActivateEffects.Magic:
                    AEMagic(item, target, eff);
                    break;
                case ActivateEffects.HealNova:
                    AEHealNova(item, target, eff);
                    break;
                case ActivateEffects.StatBoostSelf:
                    AEStatBoostSelf(item, target, eff);
                    break;
                case ActivateEffects.StatBoostAura:
                    AEStatBoostAura(item, target, eff);
                    break;
                case ActivateEffects.BulletNova:
                    AEBulletNova(item, target, eff);
                    break;
                case ActivateEffects.ConditionEffectSelf:
                    AEConditionEffectSelf(item, target, eff);
                    break;
                case ActivateEffects.ConditionEffectAura:
                    AEConditionEffectAura(item, target, eff);
                    break;
                case ActivateEffects.Trap:
                    AETrap(item, target, eff);
                    break;
                case ActivateEffects.StasisBlast:
                    StasisBlast(item, target, eff);
                    break;
                case ActivateEffects.ArmorShred:
                    ArmorShred(target, eff);
                    break;
                case ActivateEffects.MagicNova:
                    AEMagicNova(item, target, eff);
                    break;
                case ActivateEffects.ClearConditionEffectAura:
                    AEClearConditionEffectAura(item, target, eff);
                    break;
                case ActivateEffects.RemoveNegativeConditions:
                    AERemoveNegativeConditions(item, target, eff);
                    break;
                case ActivateEffects.ClearConditionEffectSelf:
                    AEClearConditionEffectSelf(item, target, eff);
                    break;
                case ActivateEffects.RemoveNegativeConditionsSelf:
                    AERemoveNegativeConditionSelf(item, target, eff);
                    break;
                case ActivateEffects.Pet:
                    AEPet(item, target, eff);
                    break;
                case ActivateEffects.ObjectToss:
                    AEObjectToss(item, target, eff);
                    break;
                case ActivateEffects.BulletCreate:
                    AEBulletCreate(item, target, eff);
                    break;
                case ActivateEffects.Decoy:
                    AEDecoy(item, target, eff);
                    break;
                // at the nearest enemy: a proc has nowhere it's aimed
                case ActivateEffects.PoisonGrenade:
                    var near = this.GetNearestEntity(MAX_ABILITY_DIST, false, logic.behaviors.AllyTargets.Hostile);
                    AEPoisonGrenade(item, near == null ? target : new Position(near.X, near.Y), eff);
                    break;
                default:
                    StaticLogger.Instance.Warn("Activate effect {0} not implemented.", eff.Effect);
                    break;
            }
        }

        private void Activate(int clientTime, TickTime time, Item item, int slot, Position target, int objId, int useType)
        {
            // the ring's Unbound Will: now and then the ability costs nothing; its Benediction: a
            // blessing with each use (Player.Imprints.cs)
            // (not again on a held ability's release, which pays its own MpEndCost)
            if (useType != END_USE)
            {
                if (!FreeCast(slot))
                    Mana -= MpCostOf(item, slot);
                Benediction(item, slot);
            }

            // OBSŁUGA NOWEGO POLA EXP
            if (item.Exp > 0 && Earns)
            {
                Experience += item.Exp;
                // Pętla sprawdzająca, czy obecne XP pozwala na awans (maksymalnie do 20 poziomu)
                while (Level < 20 && Experience >= ExperienceGoal)
                {
                    Level++;
                }
            }

            var entity1 = World.GetEntity(objId);

            if (entity1 is GiftChest)
            {
                SendError("You can't use items in Gift Chests");
                return;
            }

            if (item.SlotType == 28)
            {
                World.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.Inspired,
                    TargetObjectId = Id,
                    Color = new ARGB(0x6a0dad), //flash color
                    Pos2 = new Position { X = 1, Y = 1 }, // flash X = period, Y = repeat times
                    // as far as the lute's party buffs reach (it was always 4 tiles)
                    Pos1 = new Position { X = item.ActivateEffects.Select(e => e.Range).DefaultIfEmpty(0).Max() is var r && r > 0 ? r : 4, Y = 0 }
                }, this);
            }

            // the XP Boosters and the Loot Drop Potion are marked with <XpBoost/> or <LDBoosted/> and a
            // <Timer> in seconds (-1: until level 20) instead of an Activate effect
            if (item.XpBoost && !item.ActivateEffects.Any(e => e.Effect == ActivateEffects.XPBoost))
                StartXPBoost(item, slot, objId, item.Timer < 0 ? -1 : (int)(item.Timer * 1000));
            if (item.LDBoosted && item.Timer > 0 && !item.ActivateEffects.Any(e => e.Effect == ActivateEffects.LDBoost))
                StartLDBoost((int)(item.Timer * 1000));
            // the forge shards have no Activate effect: used, they go to the forge storage
            if (ForgeStorage.Index(item.ObjectId) >= 0)
                ForgeStorage.Store(this, item.ObjectId);

            // (a Realmforged ability's as its temper and form make them: Player.Realmforged.cs)
            foreach (var eff in RealmEffects(item, slot))
            {
                // a held ability's release (the client sends it as the key comes up) only ends what
                // was held: the Crystal Shield's slowing, say, isn't applied a second time
                if (useType == END_USE && eff.Effect != ActivateEffects.ShurikenAbility)
                    continue;
                // the rest of a Blademaster's jacket comes with Thousand Cuts (Player.BladeArts.cs)
                if (eff.Effect != ActivateEffects.BladeArts && BladesHold(item))
                    continue;
                switch (eff.Effect)
                {
                    case ActivateEffects.XPBoost:
                        AEXPBoost(time, item, target, slot, objId, eff);
                        break;
                    case ActivateEffects.LDBoost:
                        AELDBoost(time, item, target, eff);
                        break;
                    case ActivateEffects.GenericActivate:
                        AEGenericActivate(item, target, eff);
                        break;
                    case ActivateEffects.Create:
                        AECreate(time, item, target, slot, eff);
                        break;
                    case ActivateEffects.Dye:
                        AEDye(time, item, target, eff);
                        break;
                    case ActivateEffects.Shoot: break; // handled in PlayerShoot.cs
                    case ActivateEffects.IncrementStat:
                        AEIncrementStat(time, item, target, eff, objId, slot);
                        break;
                    case ActivateEffects.OvercapStat:
                        AEOvercapStat(item, eff);
                        break;
                    case ActivateEffects.Heal:
                        AEHeal(item, target, eff);
                        break;
                    case ActivateEffects.Magic:
                        AEMagic(item, target, eff);
                        break;
                    case ActivateEffects.HealNova:
                        AEHealNova(item, target, eff);
                        break;
                    case ActivateEffects.StatBoostSelf:
                        AEStatBoostSelf(item, target, eff);
                        ShareTomeStatBoost(item, eff);
                        break;
                    case ActivateEffects.StatBoostAura:
                        AEStatBoostAura(item, target, eff);
                        break;
                    case ActivateEffects.BulletNova:
                        AEBulletNova(item, target, eff);
                        break;
                    case ActivateEffects.ConditionEffectSelf:
                        AEConditionEffectSelf(item, target, eff);
                        ShareTomeCondition(item, eff);
                        break;
                    case ActivateEffects.ConditionEffectAura:
                        AEConditionEffectAura(item, target, eff);
                        break;
                    case ActivateEffects.Teleport:
                        AETeleport(time, item, target, eff);
                        break;
                    case ActivateEffects.PoisonGrenade:
                        AEPoisonGrenade(item, target, eff);
                        break;
                    case ActivateEffects.VampireBlast:
                        AEVampireBlast(time, item, target, eff);
                        break;
                    case ActivateEffects.Trap:
                        AETrap(item, target, eff);
                        break;
                    case ActivateEffects.StasisBlast:
                        StasisBlast(item, target, eff);
                        break;
                    case ActivateEffects.ArmorShred:
                        ArmorShred(target, eff);
                        break;
                    case ActivateEffects.Decoy:
                        AEDecoy(item, target, eff);
                        break;
                    case ActivateEffects.Lightning:
                        AELightning(time, item, target, eff);
                        break;
                    case ActivateEffects.UnlockPortal:
                        AEUnlockPortal(time, item, target, eff);
                        break;
                    case ActivateEffects.MagicNova:
                        AEMagicNova(item, target, eff);
                        break;
                    case ActivateEffects.ClearConditionEffectAura:
                        AEClearConditionEffectAura(item, target, eff);
                        break;
                    case ActivateEffects.RemoveNegativeConditions:
                        AERemoveNegativeConditions(item, target, eff);
                        break;
                    case ActivateEffects.ClearConditionEffectSelf:
                        AEClearConditionEffectSelf(item, target, eff);
                        break;
                    case ActivateEffects.RemoveNegativeConditionsSelf:
                        AERemoveNegativeConditionSelf(item, target, eff);
                        break;
                    case ActivateEffects.ShurikenAbility:
                        AEShurikenAbility(clientTime, time, item, target, eff, useType);
                        break;
                    case ActivateEffects.PermaPet:
                        AEPermaPet(time, item, target, eff);
                        break;
                    case ActivateEffects.Pet:
                        AEPet(item, target, eff);
                        break;
                    case ActivateEffects.Backpack:
                        AEBackpack(time, item, target, slot, objId, eff);
                        break;
                    case ActivateEffects.CreatePortal:
                        AECreatePortal(time, item, target, slot, eff);
                        break;
                    case ActivateEffects.ObjectToss:
                        AEObjectToss(item, target, eff);
                        break;
                    case ActivateEffects.BulletCreate:
                        AEBulletCreate(item, target, eff);
                        break;
                    case ActivateEffects.Unlock:
                        AEUnlock(time, item, target, eff);
                        break;
                    case ActivateEffects.Fame:
                        AEFame(time, item, target, eff);
                        break;
                    case ActivateEffects.Gold:
                        AEGold(time, item, target, eff);
                        break;
                    case ActivateEffects.TidePearl:
                        AETidePearl(time, item, target, eff);
                        break;
                    case ActivateEffects.BuildTower:
                        AEBuildTower(time, item, target, eff);
                        break;
                    case ActivateEffects.RoyalDecree:
                        AERoyalDecree(time, item, target, eff);
                        break;
                    case ActivateEffects.Judgement:
                        AEJudgement(time, item, target, eff);
                        break;
                    case ActivateEffects.DrawGlyph:
                        AEDrawGlyph(item, eff);
                        break;
                    case ActivateEffects.BladeArts:
                        AEBladeArts(time, item, target, eff, useType);
                        break;
                    case ActivateEffects.Ballad:
                        AEBallad(time, item, target, eff);
                        break;
                    case ActivateEffects.DeepMaw:
                        AEDeepMaw(time, item, target, eff);
                        break;
                    case ActivateEffects.RipSoul:
                        AERipSoul(time, item, target, eff);
                        break;
                    case ActivateEffects.FlowStrike:
                        AEFlowStrike(time, item, target, eff);
                        break;
                    case ActivateEffects.MonsterToss:
                        AEMonsterToss(time, item, target, eff);
                        break;
                    case ActivateEffects.PartyAOE:
                        AEPartyAOE(time, item, target, eff);
                        break;
                    case ActivateEffects.MiniPot:
                        AEMiniPot(time, item, target, eff);
                        break;
                    case ActivateEffects.Forcefield:
                        AEForcefield(time, item, target, eff);
                        break;
                    case ActivateEffects.Ward:
                        AEWard(item, eff);
                        break;
                    case ActivateEffects.SamuraiAbility:
                        AESamuraiAbility(time, item, target, eff);
                        break;
                    case ActivateEffects.Summon:
                        AESummon(time, item, target, eff);
                        break;
                    case ActivateEffects.TomeDamage:
                        AETomeDamage(time, item, target, eff);
                        break;
                    case ActivateEffects.MultiDecoy:
                        AEMultiDecoy(time, item, target, eff);
                        break;
                    case ActivateEffects.LevelTwenty:
                        AELevelTwenty(item);
                        break;
                    case ActivateEffects.MarkAndTeleport:
                    case ActivateEffects.SelfTransform:
                    case ActivateEffects.GroupTransform:
                    case ActivateEffects.ChangeObject:
                        AEChangeObject(item, eff);
                        break;
                    case ActivateEffects.Resurrect:
                        resurrection.BossResurrection.Raise(this, eff.Radius);
                        break;
                    case ActivateEffects.Exchange:
                        AEExchange(eff);
                        break;
                    case ActivateEffects.MysteryDyes:
                        AEMysteryBox(item);
                        break;
                    case ActivateEffects.UnlockPetSkin:
                    case ActivateEffects.CreatePet:
                    case ActivateEffects.TeleportToObject:
                    case ActivateEffects.MysteryPortal:
                    case ActivateEffects.KillRealmHeroes:
                        SendError($"{eff.Effect} is not yet implemented");
                        break;
                    default:
                        StaticLogger.Instance.Warn("Activate effect {0} not implemented.", eff.Effect);
                        break;
                }
            }
        }

        // when an ability with a cooldown of a second or more can be used again (Environment.TickCount64)
        private long _abilityReadyAt;
        private const int AbilityCooldownSlackMs = 300;

        // when we were last invisible (Environment.TickCount64, kept by HandleEffects), and how long
        // we must have been seen before a plane walk makes us invisible again
        private long _lastInvisibleAt = long.MinValue / 2;
        private const int VisibleBeforeInvisibleMs = 500, VisibleSlackMs = 100;

        // an ability that teleports and makes us invisible: the Cloak of the Planewalker, the Prism of
        // the Bloody Surprise. Not an Empowered boss's item (<RelicPower>): the Elder Cloak of the
        // Planar Rift is left as it was.
        private static bool PlaneWalks(Item item) =>
            item.RelicPower == null
            && item.ActivateEffects.Any(e => e.Effect == ActivateEffects.Teleport)
            && item.ActivateEffects.Any(e => e.Effect == ActivateEffects.ConditionEffectSelf && e.ConditionEffect == ConditionEffectIndex.Invisible);

        private float UseWisMod(float value, int offset = 1)
        {
            double totalWisdom = Stats.Base[7] + Stats.Boost[7];

            if (totalWisdom < 50)
                return value;

            double m = (value < 0) ? -1 : 1;
            double n = (value * totalWisdom / 150) + (value * m);
            n = Math.Floor(n * Math.Pow(100, offset)) / Math.Pow(100, offset);
            if (n - (int)n * m >= 1 / Math.Pow(100, offset) * m)
            {
                return ((int)(n * 10)) / 10.0f;
            }

            return (int)n;
        }
    }
}
