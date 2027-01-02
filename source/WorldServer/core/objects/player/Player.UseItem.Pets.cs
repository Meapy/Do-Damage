using Shared.pets;
using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    // Pet items: the stones pets come from and go back into.
    partial class Player
    {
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
            // (a second Drake Egg brings a fresh drake, not a second one)
            if (eff.NoStack)
                foreach (var old in World.StaticObjects.Values.Where(e => e.AllyOwnerId == Id && e.ObjectType == entity.ObjectType).ToList())
                    World.LeaveWorld(old);
            World.EnterWorld(entity);
            LeavesInTime(entity, eff);
        }

        // What an item puts down does its work, and goes, by its behaviour (BehaviorDb.Allies). One without
        // any (some old toys) stood there for as long as the world did: it goes after its duration, or 30 s.
        private void LeavesInTime(Entity helper, ActivateEffect eff)
        {
            if (GameServer.BehaviorDb.Definitions.ContainsKey(helper.ObjectType))
                return;
            World.StartNewTimer(eff.DurationMS > 0 ? eff.DurationMS : 30000, (world, t) =>
            {
                if (helper.World == world)
                    world.LeaveWorld(helper);
            });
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
    }
}
