using Shared.resources;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.objects.containers;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.objects
{
    // Items that give or open something: fame, gold, portals, dyes, boosters.
    partial class Player
    {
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

        private void AEDye(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            if (item.Texture1 != 0)
                Texture1 = item.Texture1;
            if (item.Texture2 != 0)
                Texture2 = item.Texture2;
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

        private void AEUnlockPortal(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            // Implementation skipped as per original file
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
    }
}
