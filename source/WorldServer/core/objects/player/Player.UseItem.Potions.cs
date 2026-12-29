using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.commands.doomed;
using WorldServer.core.net.stats;
using WorldServer.core.objects.containers;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    // Stat potions, past the cap too, and the potion storage.
    partial class Player
    {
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
    }
}
