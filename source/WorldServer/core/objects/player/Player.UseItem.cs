using Pipelines.Sockets.Unofficial.Arenas;
using Shared;
using Shared.database.character.inventory;
using Shared.isc;
using Shared.pets;
using Shared.resources;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using WorldServer.core.commands.doomed;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;
using static System.Net.Mime.MediaTypeNames;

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

            // using an item straight from a Nexus vault chest takes it out too: not for guests
            if (NexusWorld.IsVaultChest(entity) && !NexusWorld.MayTakeFromVault(this))
            {
                entity.ForceUpdate(slot);
                SendError(NexusWorld.GUEST_VAULT_REFUSAL);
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
            if (item.Exp > 0)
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
                        AEPoisonGrenade(time, item, target, eff);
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

        private void AEFame(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            if (World is TestWorld || Client.Account == null)
                return;

            StaticLogger.Instance.Info($"Fame: <{Name} {AccountId}> got {eff.Amount} fame from using {item.ObjectId}");

            var acc = Client.Account;
            var trans = GameServer.Database.Conn.CreateTransaction();
            GameServer.Database.UpdateCurrency(acc, eff.Amount, CurrencyType.Fame, trans, "itemEffect")
                .ContinueWith(t =>
                {
                    CurrentFame = acc.Fame;
                });
            trans.Execute(CommandFlags.FireAndForget);
        }

        private void AEGold(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            if (World is TestWorld || Client.Account == null)
                return;

            var acc = Client.Account;
            var trans = GameServer.Database.Conn.CreateTransaction();
            GameServer.Database.UpdateCurrency(acc, eff.Amount, CurrencyType.Gold, trans, "itemEffect")
                .ContinueWith(t =>
                {
                    Credits = acc.Credits;
                });
            trans.Execute(CommandFlags.FireAndForget);
        }

        private void AEUnlock(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            var acc = Client.Account;
            var availableSlot = Inventory.GetAvailableInventorySlot(item);
            switch (eff.Slot)
            {
                case "char":
                    if (World is VaultWorld)
                    {
                        SendInfo("You unlocked a new Character Slot!");
                        acc.MaxCharSlot++;
                        acc.FlushAsync();
                    }
                    else
                    {
                        if (availableSlot != -1)
                            Inventory[availableSlot] = item;
                        SendInfo("You can only use this item in the vault.");
                    }
                    break;
                case "vault":
                    if (World is VaultWorld)
                    {
                        SendInfo("You unlocked a new Vault chest! Reload to see changes.");
                        acc.VaultCount++;
                        acc.FlushAsync();
                    }
                    else
                    {
                        if (availableSlot != -1)
                            Inventory[availableSlot] = item;
                        SendInfo("You can only use this item in the vault.");
                    }
                    break;
            }
        }

        private void AEAddFame(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            if (World is TestWorld || Client.Account == null)
                return;

            StaticLogger.Instance.Info($"Fame: <{Name} {AccountId}> got {eff.Amount} fame from using {item.ObjectId}");

            var acc = Client.Account;
            var trans = GameServer.Database.Conn.CreateTransaction();
            GameServer.Database.UpdateCurrency(acc, eff.Amount, CurrencyType.Fame, trans, "itemEffect")
                .ContinueWith(t =>
                {
                    CurrentFame = acc.Fame;
                });
            trans.Execute(CommandFlags.FireAndForget);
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

        private void AECreatePortal(TickTime time, Item item, Position target, int slot, ActivateEffect eff) => OpenDungeonPortal(eff.Id);

        /// <summary>Opens a dungeon's portal at our feet for its timeout, announced to the world, as its
        /// key does (and a Mystery Key, Player.MysteryBoxes.cs).</summary>
        private void OpenDungeonPortal(string portalId)
        {
            var gameData = GameServer.Resources.GameData;

            if (portalId == null || !gameData.IdToObjectType.TryGetValue(portalId, out ushort objType) ||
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

        // The object an incantation (ChangeObject) would change: the nearest targetId within its
        // radius, in one of its onlyInArea worlds. Null, with the reason, when there is none.
        private Entity ChangeObjectTarget(ActivateEffect eff, out string why) => ChangeObjectTarget(eff, out why, out _);

        // newId: what it becomes. In the Elder version of one of its worlds ("Elder Lost Halls",
        // "The Elder Shatters") an incantation works on the Elder versions of its target and of
        // what that becomes, where both exist: the Vial of Pure Darkness opens the Elder Void where
        // the Elder Colossus fell.
        private Entity ChangeObjectTarget(ActivateEffect eff, out string why, out string newId)
        {
            why = null;
            newId = eff.NewId;
            var targetId = eff.TargetId;
            var gameData = GameServer.Resources.GameData;
            var areas = (eff.OnlyInArea ?? "").Split(',').Select(a => a.Trim()).Where(a => a.Length > 0).ToArray();
            var elderArea = areas.Any(a => string.Equals("Elder " + a, World.IdName, StringComparison.OrdinalIgnoreCase)
                || (a.StartsWith("The ") && string.Equals("The Elder " + a.Substring(4), World.IdName, StringComparison.OrdinalIgnoreCase)));
            if (elderArea && targetId != null && newId != null
                && gameData.IdToObjectType.ContainsKey("Elder " + targetId) && gameData.IdToObjectType.ContainsKey("Elder " + newId))
            {
                targetId = "Elder " + targetId;
                newId = "Elder " + newId;
            }
            else
                elderArea = false;

            if (targetId == null || newId == null ||
                !gameData.IdToObjectType.TryGetValue(targetId, out var targetType) ||
                !gameData.IdToObjectType.ContainsKey(newId))
            {
                why = "This item can't be used.";
                return null;
            }

            var sealedWhy = SealedDungeons.WhyPortal(newId);
            if (sealedWhy != null && !Client.Account.Admin)
            {
                why = sealedWhy;
                return null;
            }

            if (areas.Length > 0 && !elderArea)
            {
                if (!areas.Any(a => string.Equals(a, World.IdName, StringComparison.OrdinalIgnoreCase)))
                {
                    why = $"This can only be used in {string.Join(" or ", areas)}.";
                    return null;
                }
            }

            var radius = eff.Radius > 0 ? eff.Radius : 25;
            Entity best = null;
            var bestDist = double.MaxValue;
            // portals are kept apart from the other static objects
            foreach (var o in World.Portals.Values.Cast<Entity>().Concat(World.StaticObjects.Values))
            {
                if (o.ObjectType != targetType)
                    continue;
                var d = this.DistTo(o);
                if (d <= radius && d < bestDist)
                {
                    best = o;
                    bestDist = d;
                }
            }

            if (best == null)
                why = $"There is no {targetId} nearby.";
            return best;
        }

        private void AEChangeObject(Item item, ActivateEffect eff)
        {
            var target = ChangeObjectTarget(eff, out var why, out var newId);
            if (target == null)
            {
                SendError(why);
                return;
            }

            var gameData = GameServer.Resources.GameData;
            var newType = gameData.IdToObjectType[newId];
            var entity = Resolve(GameServer, newType);
            entity.Move(target.X, target.Y);
            entity.Z = target.Z;
            if (entity is Portal)
                entity.SetLifetime(300 * 1000);
            World.LeaveWorld(target);
            World.EnterWorld(entity);
            if (entity is Portal)
                World.StartNewTimer(300 * 1000, (world, t) => world.LeaveWorld(entity));

            var msg = $"{eff.CustomString ?? (newId + " opened by")} {Name}!";
            World.Broadcast(new Notification
            {
                Color = new ARGB(0xFF00FF00),
                ObjectId = Id,
                Message = msg
            });
            World.ForeachPlayer(_ => _.SendInfo(msg));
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

        private void AEDye(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            if (item.Texture1 != 0)
                Texture1 = item.Texture1;
            if (item.Texture2 != 0)
                Texture2 = item.Texture2;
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

        private void AEIncrementStat(TickTime time, Item item, Position target, ActivateEffect eff, int objId, int slot)
        {
            var idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            var statInfo = GameServer.Resources.GameData.Classes[ObjectType].Stats;
            var amount = eff.Amount;

            // maxed (or past it, with Infernal potions, which stays): into the potion storage
            if (Stats.Base[idx] >= statInfo[idx].MaxValue)
            {
                var inc = idx <= 1 ? eff.StoreAmount / 5 : eff.StoreAmount;
                var before = Client.Account.StoredPotions[idx];
                var storedAmount = AttemptToAdd(idx, inc);

                if (storedAmount != -1)
                {
                    var added = storedAmount - before;
                    string statname = PotionNames[idx];
                    string what = added == 1
                        ? $"a{(statname.StartsWith("A") ? "n" : "")} {statname} potion"
                        : $"{added} {statname} potions";
                    var full = added < inc ? " Your storage is now full." : "";
                    SendInfo($"Added {what} to your storage! [{storedAmount}/{Client.Account.PotionStorageCapacity}]{full}");
                }
                else
                {
                    var ent = World.GetEntity(objId);
                    if (ent is Container container)
                        container.Inventory[slot] = item;
                    else
                        Inventory[slot] = item;
                    SendError("Your potion storage is full..");
                    return;
                }
            }
            else
            {
                Stats.Base[idx] += amount;
                if (Stats.Base[idx] >= statInfo[idx].MaxValue)
                    Stats.Base[idx] = statInfo[idx].MaxValue;
                SendInfo($"{item.DisplayName} was consumed");
                // quests count potions that raise a stat, not ones stored (storage gives them back)
                Quests?.Event(new Shared.quests.QuestEvent(Shared.quests.QuestEvents.Potion) { Name = item.ObjectId });
                Quests?.Event(new Shared.quests.QuestEvent(Shared.quests.QuestEvents.MaxedStats) { Value = GetMaxedStats() });
            }
        }

        // The Potion of Max Level: the character goes up to level 20 a level at a time, each with
        // its stat gains, as if it had earned the experience (it went to AEChangeObject before,
        // which did nothing with it). At 20 already, it's used up for nothing, as it says.
        private void AELevelTwenty(Item item)
        {
            if (Level >= 20)
            {
                SendInfo($"{item.DisplayName} was consumed, but you were level 20 already.");
                return;
            }
            while (Level < 20)
            {
                Experience = Math.Max(Experience, GetLevelExp(Level) + ExperienceGoal);
                if (!CheckLevelUp())
                    break;
            }
            SendInfo($"{item.DisplayName} was consumed: you are level {Level}.");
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

        // How many Infernal potions a stat takes past its class's maximum.
        public const int OvercapPotions = 5;

        // The highest a stat goes: its class's maximum, and what Infernal potions added past it.
        public int StatCap(int idx)
        {
            var overcap = Client.Character.Overcap;
            return GameServer.Resources.GameData.Classes[ObjectType].Stats[idx].MaxValue + (idx < overcap.Length ? overcap[idx] : 0);
        }

        // What one Infernal potion adds to each stat (StatsManager's order), from their items
        // (tools/build_infernal_potions.py): 5 health or magic, 1 of the others.
        private static int[] _overcapSteps;

        private int[] OvercapSteps()
        {
            if (_overcapSteps != null)
                return _overcapSteps;
            var steps = new int[8];
            var data = GameServer.Resources.GameData;
            foreach (var (result, _, stat) in ForgeRecipes.InfernalPotions)
                if (data.IdToObjectType.TryGetValue(result, out var type) && data.Items.TryGetValue(type, out var potion))
                    foreach (var eff in potion.ActivateEffects)
                        if (eff.Effect == ActivateEffects.OvercapStat && stat < steps.Length)
                            steps[stat] = eff.Amount;
            return _overcapSteps = steps;
        }

        // StatDataType.StatTones: each stat's two bits, 0 below its class's maximum, 1 at it, 2 past
        // it, 3 all the Infernal potions' way past it.
        public int StatTones()
        {
            var classStats = GameServer.Resources.GameData.Classes[ObjectType].Stats;
            var steps = OvercapSteps();
            var tones = 0;
            for (var i = 0; i < 8 && i < classStats.Length; i++)
            {
                var max = classStats[i].MaxValue;
                var b = Stats.Base[i];
                var tone = b < max ? 0 : b == max ? 1 : steps[i] > 0 && b >= max + OvercapPotions * steps[i] ? 3 : 2;
                tones |= tone << (2 * i);
            }
            return tones;
        }

        // the StatTones last sent, so a change (a potion, a level) goes out to everyone who sees us
        private int _sentStatTones = -1;

        private void UpdateStatTones()
        {
            var tones = StatTones();
            if (tones == _sentStatTones)
                return;
            // the first time too: the stats may have changed between our arrival being sent and
            // our first tick (a command, a potion)
            InvokeStatChange(StatDataType.StatTones, tones);
            _sentStatTones = tones;
        }

        // Why an Infernal potion can't be drunk now, or null.
        private string OvercapRefusal(ActivateEffect eff)
        {
            var idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            if (idx < 0)
                return "This potion does nothing.";
            var max = GameServer.Resources.GameData.Classes[ObjectType].Stats[idx].MaxValue;
            if (Stats.Base[idx] < max)
                return $"Max your {PotionNames[idx]} first: an Infernal potion takes it past its maximum.";
            var overcap = Client.Character.Overcap;
            if ((idx < overcap.Length ? overcap[idx] : 0) >= OvercapPotions * eff.Amount)
                return $"Your {PotionNames[idx]} is already {OvercapPotions} potions past its maximum.";
            return null;
        }

        // An Infernal potion (OvercapRefusal checked it): the stat goes up by its amount past the
        // class's maximum, and stays there (DbChar.Overcap keeps it over the cap on load).
        private void AEOvercapStat(Item item, ActivateEffect eff)
        {
            var idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            var overcap = Client.Character.Overcap;
            if (overcap.Length < 8)
                Array.Resize(ref overcap, 8);
            overcap[idx] += eff.Amount;
            Client.Character.Overcap = overcap;
            Stats.Base[idx] = GameServer.Resources.GameData.Classes[ObjectType].Stats[idx].MaxValue + overcap[idx];
            var potions = overcap[idx] / Math.Max(1, eff.Amount);
            SendInfo($"{item.DisplayName} was consumed: your {PotionNames[idx]} is {potions} of {OvercapPotions} past its maximum.");
            Quests?.Event(new Shared.quests.QuestEvent(Shared.quests.QuestEvents.Potion) { Name = item.ObjectId });
        }

        // the stat potions by stat index, as their names end (Potion of Life...)
        private static readonly string[] PotionNames = { "Life", "Mana", "Attack", "Defense", "Speed", "Dexterity", "Vitality", "Wisdom" };

        // whether this IncrementStat effect would go to potion storage (the stat is at its highest)
        // and that stat's storage has no room
        private bool PotionStorageFull(ActivateEffect eff, out int idx)
        {
            idx = StatsManager.GetStatIndex((StatDataType)eff.Stats);
            var statInfo = GameServer.Resources.GameData.Classes[ObjectType].Stats;
            return idx >= 0 && Stats.Base[idx] >= statInfo[idx].MaxValue
                && Client.Account.StoredPotions[idx] >= Client.Account.PotionStorageCapacity;
        }

        private int AttemptToAdd(int idx, int amount)
        {
            var potions = Client.Account.StoredPotions;
            var acc = Client.Account;
            // up to the limit: a Potion of Max stores several at once, and what doesn't fit is left out
            if (potions[idx] < acc.PotionStorageCapacity)
                potions[idx] += Math.Min(amount, acc.PotionStorageCapacity - potions[idx]);
            else
                return -1;

            acc.StoredPotions = potions;
            acc.FlushAsync();
            return acc.StoredPotions[idx];
        }

        private void AELDBoost(TickTime time, Item item, Position target, ActivateEffect eff) =>
            StartLDBoost(eff.DurationMS);

        private void StartLDBoost(int durationMS)
        {
            if (LDBoostTime < 0)
                return;

            if (LDBoostTime <= 0)
                SendInfo("Your Loot Drop Potion has been activated!");
            if (LDBoostTime > 0)
                SendInfo(IsHardMode ? "Your loot boost has been started again!" : "Your Loot Drop Potion has been stacked up!");
            LDBoostTime = LootBoosts.Started(LDBoostTime, durationMS, IsHardMode);
            InvokeStatChange(StatDataType.LDBoostTime, LDBoostTime / 1000, true);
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

        private void AEPet(Item item, Position target, ActivateEffect eff)
        {
            Entity entity = Resolve(World.GameServer, eff.ObjectId);
            if (entity == null)
                return;
            entity.AllyOwnerId = Id;
            entity.GivesNoXp = true;
            entity.ApplyConditionEffect(ConditionEffectIndex.Invincible, -1);
            entity.Move(X, Y);
            entity.Z = Z;
            World.EnterWorld(entity);
        }

        // On a test stack (serverSettings.testStack), each world entered: the character maxed as
        // /max does, at full health and mana, with a Lil' Oryx (which heals both) if it has
        // another pet or none, so a test never runs dry.
        private void TestStackStart()
        {
            for (var i = 0; i < 8; i++)
                Stats.Base[i] = StatCap(i);
            if (Level < 20)
            {
                Level = 20;
                Experience = GetLevelExp(20);
            }
            Health = Stats[0];
            Mana = Stats[1];
            if (GameServer.Resources.GameData.IdToObjectType.TryGetValue("Lil' Oryx (Doomed)", out var oryx) && PetId != oryx)
            {
                PetId = oryx;
                PetXp = PetLevels.XpAt(PetMaxLevel(oryx));
                PetGrown = 0;
                PetTune = null;
            }
        }

        private void AEPermaPet(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            var type = GameServer.Resources.GameData.IdToObjectType[eff.ObjectId];
            var desc = GameServer.Resources.GameData.ObjectDescs[type];

            // generators are used up, so the pet this one replaces goes back into the inventory as
            // its generator: swapping pets never loses one
            var old = PetId;
            var oldXp = PetXp;
            var oldGrown = PetGrown;
            var oldTune = PetTune;
            PetId = desc.ObjectType;
            // a stone given back brings its pet's food (or a raise from before levels) and the
            // sizes it was grown back
            PetXp = PetXpOf(PetId, _usedPetData);
            PetGrown = Math.Max(0, _usedPetData?.PetGrown ?? 0);
            PetTune = PetLevels.Untuned(_usedPetData?.PetTune) ? null : PetLevels.Tune(_usedPetData.PetTune);
            if (eff.MaxPetLevel)
                PetXp = PetLevels.XpAt(PetMaxLevel(PetId, PetGrown));
            _usedPetData = null;
            SpawnPetIfAttached(World);
            if (old != 0 && old != PetId)
                GivePetGeneratorBack(old, oldXp, oldGrown, oldTune);
        }

        // The item that gives this pet (a PermaPet activate for it): a "... Generator" before the
        // others (Doomie Heart, the snowballs), then the lowest type. Null when none does.
        public Item PetGenerator(int petType)
        {
            // worked out once a pet (a pet's levels ask often)
            lock (PetGenerators)
                if (PetGenerators.TryGetValue(petType, out var known))
                    return known;
            var gameData = GameServer.Resources.GameData;
            Item best = null;
            foreach (var it in gameData.Items.Values)
            {
                var gives = false;
                foreach (var eff in it.ActivateEffects)
                    if (eff.Effect == ActivateEffects.PermaPet && eff.ObjectId != null &&
                        gameData.IdToObjectType.TryGetValue(eff.ObjectId, out var t) && t == petType)
                        gives = true;
                if (!gives)
                    continue;
                var named = it.ObjectId.Contains("Generator");
                if (best == null || named && !best.ObjectId.Contains("Generator") ||
                    named == best.ObjectId.Contains("Generator") && it.ObjectType < best.ObjectType)
                    best = it;
            }
            lock (PetGenerators)
                PetGenerators[petType] = best;
            return best;
        }

        private static readonly Dictionary<int, Item> PetGenerators = new Dictionary<int, Item>();

        /// <summary>Whether a pet that has eaten can go back into its stone here: its food rides in
        /// the stone's slot data, which the gift chest doesn't keep, so it needs a free slot.</summary>
        /// <summary>Whether using `item` from `slot` of `container` empties a slot the stone of the
        /// pet it replaces can go into (GetAvailableInventorySlot's): one used up from the player's
        /// own inventory or backpack, not the swap-out row, leaving nothing behind.</summary>
        private bool FreesStoneSlot(IContainer container, int slot, Item item) =>
            container == this && item.Consumable && item.SuccessorId == null &&
            slot >= InventoryConstants.NUM_EQUIPMENT_SLOTS && slot < (HasBackpack ? InventoryConstants.SWAP_FIRST : InventoryConstants.NUM_EQUIPMENT_SLOTS + InventoryConstants.NUM_INVENTORY_SLOTS) &&
            (slot >= Inventory.Data.Length || Shared.database.character.inventory.ItemData.DosesLeft(item, Inventory.Data[slot]) <= 1);

        public bool RoomForPetStone(int petType) =>
            PetXp <= 0 && PetGrown <= 0 || PetGenerator(petType) is not { } g || Inventory.GetAvailableInventorySlot(g) != -1;

        // Puts the pet's generator in the inventory (the gift chest when it's full); false when the
        // pet has no generator to give back.
        public bool GivePetGeneratorBack(int petType, int xp = 0, int grown = 0, int[] tune = null)
        {
            var generator = PetGenerator(petType);
            if (generator == null)
                return false;
            if (xp <= 0 && grown <= 0)
            {
                GiveItem(generator);
                return true;
            }
            // a pet that has eaten: its food goes with it, in its slot's data (or the gift chest,
            // which keeps no data, when the inventory is full)
            var slot = Inventory.GetAvailableInventorySlot(generator);
            if (slot == -1)
            {
                GiveItem(generator);
                return true;
            }
            Inventory.Data[slot] = new Shared.database.character.inventory.ItemData { PetXp = xp, PetGrown = grown > 0 ? grown : null, PetTune = PetLevels.Untuned(tune) ? null : tune };
            Inventory[slot] = generator;
            SendInfo($"You received {generator.DisplayName}!");
            return true;
        }

        private void AEPoisonGrenade(TickTime time, Item item, Position target, ActivateEffect eff)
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
                        ((Enemy)entity).Damage(this, ref time, impDamage, true);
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

        private void AEUnlockPortal(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            // Implementation skipped as per original file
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

        private void AEXPBoost(TickTime time, Item item, Position target, int slot, int objId, ActivateEffect eff) =>
            StartXPBoost(item, slot, objId, eff.DurationMS);

        // /gear's boosters, used at once rather than handed over: each that takes effect (the XP
        // Booster below level 20 and with none running; the Loot Drop Potion always), as if drunk.
        public List<Item> StartStarterBoosts(IEnumerable<Item> boosters)
        {
            // as using them does (UseItem): by their <XpBoost/> or <LDBoosted/> and <Timer>, or their
            // XPBoost or LDBoost activate
            var used = new List<Item>();
            foreach (var item in boosters)
            {
                var xp = item.ActivateEffects.FirstOrDefault(e => e.Effect == ActivateEffects.XPBoost)?.DurationMS
                    ?? (item.XpBoost ? (item.Timer < 0 ? -1 : (int)(item.Timer * 1000)) : (int?)null);
                var loot = item.ActivateEffects.FirstOrDefault(e => e.Effect == ActivateEffects.LDBoost)?.DurationMS
                    ?? (item.LDBoosted && item.Timer > 0 ? (int)(item.Timer * 1000) : (int?)null);
                if (xp is int x && Level < 20 && !(XPBoosted && XPBoostTime != 0))
                {
                    StartXPBoost(null, -1, -1, x);
                    used.Add(item);
                }
                else if (loot is int l && LDBoostTime >= 0)
                {
                    StartLDBoost(l);
                    used.Add(item);
                }
            }
            return used;
        }

        // durationMS -1 lasts until level 20 or death. A booster used while one runs is given back
        // (none with no item: /gear's, StartStarterBoosts).
        private void StartXPBoost(Item item, int slot, int objId, int durationMS)
        {
            var containerItem = item == null ? null : World.GetEntity(objId) as Container;

            if (XPBoosted && XPBoostTime != 0)
            {
                SendInfo("You already have an XP Booster activated!");
                if (containerItem != null)
                    containerItem.Inventory[slot] = item;
                else if (item != null)
                    Inventory[slot] = item;
                return;
            }
            if (Level >= 20)
            {
                SendInfo("You're level 20!");
                if (containerItem != null)
                    containerItem.Inventory[slot] = item;
                else if (item != null)
                    Inventory[slot] = item;
                return;
            }
            XPBoostTime = durationMS;
            XPBoosted = true;
            InvokeStatChange(StatDataType.XPBoostTime, XPBoostTime / 1000, true);
            SendInfo(durationMS < 0
                ? "Your XP Booster has been activated until level 20!"
                : $"Your XP Booster has been activated for {durationMS / 60000} minutes!");
        }

        private void AEHealingPoison(World world, Player player, ActivateEffect eff)
        {
            var remainingHeal = eff.TotalDamage;
            var perHeal = eff.TotalDamage * 1000 / eff.DurationMS;

            WorldTimer tmr = null;
            var x = 0;

            bool healTick(World w, TickTime t)
            {
                if (player.World == null || w == null)
                    return true;

                if (x % 4 == 0)
                {
                    var thisHeal = perHeal;
                    if (remainingHeal < thisHeal)
                        thisHeal = remainingHeal;

                    ActivateHealHp(player, thisHeal);

                    remainingHeal -= thisHeal;
                    if (remainingHeal <= 0)
                        return true;
                }
                x++;

                tmr.Reset();
                return false;
            }

            tmr = world.StartNewTimer(200, healTick);
        }

        // plague: an enemy that dies while poisoned spreads it (Contagion, Player.RelicPowers.cs),
        // from a cloud of `radius`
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