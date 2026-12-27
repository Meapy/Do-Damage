using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.database.character;
using Shared.resources;

namespace Shared
{
    // Maxed: how many of the character's eight stats are at their class's maximum (or past it)
    public struct CharacterModel { public int Id; public int Level; public int Maxed; }

    /// <summary>A line of what a death would pay now (the Records' Death fame, FameStats.Expected):
    /// a bonus, what it asks, what it would add, and whether it's met.</summary>
    public struct FameBonusLine
    {
        public string Name;
        public string Description;
        public int Amount;
        public bool Met;
    }

    public struct FameStatInfo
    {
        public string Description;
        public Func<FameStats, CharacterModel, int, bool> Condition;
        public Func<double, int> Bonus;
    }

    /// <summary>A death bonus: what it asks (Met) and what it adds, a share of the fame and the
    /// bonuses before it. One that counts towards a goal says how far along it is (Progress: what's
    /// done and what it needs), and one that asks for a set of dungeons names them (Dungeons), so
    /// the Records can say which are still to clear.</summary>
    public sealed class FameBonus
    {
        public readonly string Name, Description;
        public readonly double Share;
        public readonly Func<FameStats, CharacterModel, bool> Met;
        public readonly Func<FameStats, CharacterModel, (int Have, int Need)> Progress;
        public readonly string[] Dungeons;

        public FameBonus(string name, string description, double share, Func<FameStats, CharacterModel, bool> met,
            Func<FameStats, CharacterModel, (int, int)> progress = null)
        {
            Name = name;
            Description = description;
            Share = share;
            Met = met;
            Progress = progress;
        }

        // every one of these dungeons cleared (FameStats.HasCleared)
        public FameBonus(string name, string description, double share, string[] dungeons)
            : this(name, description, share, (s, c) => dungeons.All(s.HasCleared), (s, c) => (dungeons.Count(s.HasCleared), dungeons.Length))
        {
            Dungeons = dungeons;
        }

        public int Amount(double fame) => (int)(fame * Share);
    }

    public class FameStats
    {
        // The dungeons the Tunnel Rat-like bonuses ask for, by world id (Dungeons.xml,
        // DoomedRealmsWorlds.xml), each to be cleared once by the character; tools/build_wiki.py
        // lists them on the wiki from here. A dungeon here must also be in Tracked.
        public static readonly string[] ClassicDungeons =
        {
            "Pirate Cave", "Spider Den", "Forbidden Jungle", "Snake Pit", "Undead Lair", "Sprite World",
            "Abyss of Demons", "Manor of the Immortals", "Ocean Trench", "Tomb of the Ancients",
        };
        // the realm's lesser dungeons past the classic ten
        public static readonly string[] SpelunkerDungeons =
        {
            "Forest Maze", "Deadwater Docks", "The Hive", "Candyland Hunting Grounds", "Ancient Ruins",
            "Magic Woods", "Toxic Sewers", "Mad Lab", "Beachzone", "Cursed Library", "Puppet Master's Theatre",
            "Woodland Labyrinth", "Davy Jones' Locker", "Lair of Draconis",
        };
        // its greater ones
        public static readonly string[] PathfinderDungeons =
        {
            "Cave of A Thousand Treasures", "Haunted Cemetery", "The Crawling Depths", "Ice Cave",
            "Battle for the Nexus", "Lair of Shaitan", "Belladonna's Garden", "Mountain Temple",
        };
        // its hardest
        public static readonly string[] ConquerorDungeons =
        {
            "Fungal Cavern", "Crystal Cavern", "Ice Tomb", "Puppet Master's Encore", "Parasite Chambers",
            "Secluded Thicket", "The Ivory Wyvern", "The Shatters", "The Nest", "Lost Halls", "Cultist Hideout",
            "The Void", "Cnidarian Reef",
        };
        // the classic ten's Elder versions
        public static readonly string[] ElderClassicDungeons =
        {
            "Elder Pirate Cave", "Elder Spider Den", "Elder Jungle", "Elder Snake Pit", "Elder Undead Lair",
            "Elder Sprite World", "Elder Abyss", "Elder Manor", "Elder Ocean Trench", "Elder Tomb of the Ancients",
        };
        // the other Elder dungeons
        public static readonly string[] ElderConquerorDungeons =
        {
            "Elder Beach Zone", "Elder Davy Jones' Locker", "Lair of Elder Draconis", "Elder Cemetery",
            "Elder Ice Cave", "The Elder Ivory Wyvern", "The Elder Shatters", "Elder Lost Halls",
            "Elder Cultist Hideout", "The Elder Void", "Elder Ice Tomb", "Elder Mad Lab",
        };

        // Every dungeon whose first clear a character keeps (Cleared: its place here is its bit, 32 to
        // a word, from id 29 on). Only ever add to the end: moving or removing one moves every
        // character's clears with it.
        private static readonly string[] Tracked =
        {
            // 0
            "Forest Maze", "Deadwater Docks", "The Hive", "Candyland Hunting Grounds", "Ancient Ruins",
            "Magic Woods", "Toxic Sewers", "Mad Lab", "Beachzone", "Cursed Library", "Puppet Master's Theatre",
            "Woodland Labyrinth", "Davy Jones' Locker", "Lair of Draconis",
            // 14
            "Cave of A Thousand Treasures", "Haunted Cemetery", "The Crawling Depths", "Ice Cave",
            "Battle for the Nexus", "Lair of Shaitan", "Belladonna's Garden", "Mountain Temple",
            // 22
            "Fungal Cavern", "Crystal Cavern", "Ice Tomb", "Puppet Master's Encore", "Parasite Chambers",
            "Secluded Thicket", "The Ivory Wyvern", "The Shatters", "The Nest", "Lost Halls", "Cultist Hideout",
            "The Void", "Cnidarian Reef",
            // 35
            "Elder Pirate Cave", "Elder Spider Den", "Elder Jungle", "Elder Snake Pit", "Elder Undead Lair",
            "Elder Sprite World", "Elder Abyss", "Elder Manor", "Elder Ocean Trench", "Elder Tomb of the Ancients",
            // 45
            "Elder Beach Zone", "Elder Davy Jones' Locker", "Lair of Elder Draconis", "Elder Cemetery",
            "Elder Ice Cave", "The Elder Ivory Wyvern", "The Elder Shatters", "Elder Lost Halls",
            "Elder Cultist Hideout", "The Elder Void",
            // 55
            "Elder Ice Tomb", "Elder Mad Lab",
        };
        private const byte ClearedId = 29;
        private const int ClearedWords = 3;
        private static readonly Dictionary<string, int> TrackedBit = Tracked.Select((n, i) => (n, i)).ToDictionary(p => p.n, p => p.i);

        public static IReadOnlyList<string> TrackedDungeons => Tracked;

        // what Elder Delver and Event Hunter ask
        public const int ElderDelverClears = 10, EventHunterBosses = 50;

        private static readonly FameBonus[] Bonuses =
        {
            new FameBonus("Boots on the Ground", "Never teleported", 0.25, (s, c) => s.Teleports == 0),
            new FameBonus("Tunnel Rat", "Cleared the ten classic dungeons, the Pirate Cave to the Tomb", 0.1, ClassicDungeons),
            new FameBonus("Spelunker", "Cleared every one of the realm's lesser dungeons past the classic ten", 0.1, SpelunkerDungeons),
            new FameBonus("Pathfinder", "Cleared every one of the realm's greater dungeons", 0.1, PathfinderDungeons),
            new FameBonus("Conqueror", "Cleared every one of the realm's hardest dungeons", 0.15, ConquerorDungeons),
            new FameBonus("Elder Delver", $"Cleared {ElderDelverClears} Elder dungeons", 0.1,
                (s, c) => s.ElderDungeonsCompleted >= ElderDelverClears, (s, c) => (s.ElderDungeonsCompleted, ElderDelverClears)),
            new FameBonus("Elder Tunnel Rat", "Cleared the Elder versions of the ten classic dungeons", 0.1, ElderClassicDungeons),
            new FameBonus("Elder Conqueror", "Cleared every other Elder dungeon", 0.15, ElderConquerorDungeons),
            new FameBonus("Event Hunter", $"Helped defeat {EventHunterBosses} realm event bosses", 0.1,
                (s, c) => s.EventBossesHelped >= EventHunterBosses, (s, c) => (s.EventBossesHelped, EventHunterBosses)),
            new FameBonus("Maxed", "All 8 stats maxed", 0.1, (s, c) => c.Maxed >= 8, (s, c) => (c.Maxed, 8)),
            new FameBonus("Enemy of the Gods", "More than 10% of kills are gods (requires level 20)", 0.1,
                (s, c) => c.Level == 20 && (double)s.GodKills / (s.GodKills + s.MonsterKills) > 0.1),
            new FameBonus("Slayer of the Gods", "More than 50% of kills are gods (requires level 20)", 0.1,
                (s, c) => c.Level == 20 && (double)s.GodKills / (s.GodKills + s.MonsterKills) > 0.5),
            new FameBonus("Oryx Slayer", "Dealt Killing blow to Oryx", 0.1, (s, c) => s.OryxKills > 0),
            new FameBonus("Chain Breaker", "Completed an Oryx chain (there when Oryx the Ascended God fell)", 0.1, (s, c) => s.ChainsCompleted > 0),
            new FameBonus("Bane of the Mad God", "Completed 5 Oryx chains", 0.1, (s, c) => s.ChainsCompleted >= 5, (s, c) => (s.ChainsCompleted, 5)),
            new FameBonus("Accurate", "Accuracy of better than 25% (requires level 20)", 0.1,
                (s, c) => c.Level == 20 && (double)s.ShotsThatDamage / s.Shots > 0.25),
            new FameBonus("Sharpshooter", "Accuracy of better than 50% (requires level 20)", 0.1,
                (s, c) => c.Level == 20 && (double)s.ShotsThatDamage / s.Shots > 0.5),
            new FameBonus("Sniper", "Accuracy of better than 75% (requires level 20)", 0.1,
                (s, c) => c.Level == 20 && (double)s.ShotsThatDamage / s.Shots > 0.75),
            new FameBonus("Explorer", "More than 1 million tiles uncovered", 0.05, (s, c) => s.TilesUncovered > 1000000),
            new FameBonus("Cartographer", "More than 4 million tiles uncovered", 0.05, (s, c) => s.TilesUncovered > 4000000),
            new FameBonus("Team Player", "More than 100 party member level ups", 0.1, (s, c) => s.LevelUpAssists > 100),
            new FameBonus("Leader of Men", "More than 1000 party member level ups", 0.1, (s, c) => s.LevelUpAssists > 1000),
            new FameBonus("Doer of Deeds", "More than 1000 quests completed", 0.05, (s, c) => s.QuestsCompleted > 1000),
            new FameBonus("Friend of the Cubes", "Never killed a cube (requires level 20)", 0.05, (s, c) => c.Level == 20 && s.CubeKills == 0),
        };

        /// <summary>Every death bonus in the death screen's order (the wiki's list, tools/build_wiki.py).</summary>
        public static IReadOnlyList<FameBonus> AllBonuses => Bonuses;

        public int AbyssOfDemonsCompleted { get; set; }
        public int CubeKills { get; set; }
        public int GodAssists { get; set; }
        public int GodKills { get; set; }
        public int JunglesCompleted { get; set; }
        public int LevelUpAssists { get; set; }
        public int ManorsCompleted { get; set; }
        public int MinutesActive { get; set; }
        public int MonsterAssists { get; set; }
        public int MonsterKills { get; set; }
        public int OryxKills { get; set; }
        public int PirateCavesCompleted { get; set; }
        public int PotionsDrunk { get; set; }
        public int QuestsCompleted { get; set; }
        public int Shots { get; set; }
        public int ShotsThatDamage { get; set; }
        public int SnakePitsCompleted { get; set; }
        public int SpecialAbilityUses { get; set; }
        public int SpiderDensCompleted { get; set; }
        public int SpriteWorldsCompleted { get; set; }
        public int Teleports { get; set; }
        public int TilesUncovered { get; set; }
        public int TombsCompleted { get; set; }
        public int TrenchesCompleted { get; set; }
        public int UndeadLairsCompleted { get; set; }
        // every dungeon cleared (FameCounter.CompleteDungeon), which the ones above only count some of
        public int DungeonsCompleted { get; set; }
        // Oryx chains completed: there when Oryx the Ascended God fell (FameCounter.CompleteChain)
        public int ChainsCompleted { get; set; }
        // realm event bosses helped defeat, as the quests count them (FameCounter.EventBossHelped)
        public int EventBossesHelped { get; set; }
        // Elder dungeons cleared
        public int ElderDungeonsCompleted { get; set; }
        // which of the Tracked dungeons the character has cleared, a bit each
        private readonly int[] _cleared = new int[ClearedWords];

        /// <summary>Whether the character has cleared this dungeon: the classic ten by their counts,
        /// the rest by what was kept from when they were first counted.</summary>
        public bool HasCleared(string dungeon)
        {
            switch (dungeon)
            {
                case "Pirate Cave": return PirateCavesCompleted > 0;
                case "Spider Den": return SpiderDensCompleted > 0;
                case "Forbidden Jungle": return JunglesCompleted > 0;
                case "Snake Pit": return SnakePitsCompleted > 0;
                case "Undead Lair": return UndeadLairsCompleted > 0;
                case "Sprite World": return SpriteWorldsCompleted > 0;
                case "Abyss of Demons": return AbyssOfDemonsCompleted > 0;
                case "Manor of the Immortals": return ManorsCompleted > 0;
                case "Ocean Trench": return TrenchesCompleted > 0;
                case "Tomb of the Ancients": return TombsCompleted > 0;
            }
            return TrackedBit.TryGetValue(dungeon, out var bit) && (_cleared[bit / 32] & (1 << (bit % 32))) != 0;
        }

        /// <summary>Keeps that the character has cleared this dungeon, if it's one the bonuses ask for.</summary>
        public void MarkCleared(string dungeon)
        {
            if (TrackedBit.TryGetValue(dungeon, out var bit))
                _cleared[bit / 32] |= 1 << (bit % 32);
        }

        public static FameStats Read(byte[] bytes)
        {
            var ret = new FameStats();
            var stream = new MemoryStream(bytes);
            var reader = new NetworkReader(stream);

            byte id;
            var hasDungeons = false;

            // by the stream's position (PeekChar reads the next byte as text: an id from 0x80 on threw)
            while (stream.Position < stream.Length)
            {
                id = reader.ReadByte();

                switch (id)
                {
                    case 0: ret.Shots = reader.ReadInt32(); break;
                    case 1: ret.ShotsThatDamage = reader.ReadInt32(); break;
                    case 2: ret.SpecialAbilityUses = reader.ReadInt32(); break;
                    case 3: ret.TilesUncovered = reader.ReadInt32(); break;
                    case 4: ret.Teleports = reader.ReadInt32(); break;
                    case 5: ret.PotionsDrunk = reader.ReadInt32(); break;
                    case 6: ret.MonsterKills = reader.ReadInt32(); break;
                    case 7: ret.MonsterAssists = reader.ReadInt32(); break;
                    case 8: ret.GodKills = reader.ReadInt32(); break;
                    case 9: ret.GodAssists = reader.ReadInt32(); break;
                    case 10: ret.CubeKills = reader.ReadInt32(); break;
                    case 11: ret.OryxKills = reader.ReadInt32(); break;
                    case 12: ret.QuestsCompleted = reader.ReadInt32(); break;
                    case 13: ret.PirateCavesCompleted = reader.ReadInt32(); break;
                    case 14: ret.UndeadLairsCompleted = reader.ReadInt32(); break;
                    case 15: ret.AbyssOfDemonsCompleted = reader.ReadInt32(); break;
                    case 16: ret.SnakePitsCompleted = reader.ReadInt32(); break;
                    case 17: ret.SpiderDensCompleted = reader.ReadInt32(); break;
                    case 18: ret.SpriteWorldsCompleted = reader.ReadInt32(); break;
                    case 19: ret.LevelUpAssists = reader.ReadInt32(); break;
                    case 20: ret.MinutesActive = reader.ReadInt32(); break;
                    case 21: ret.TombsCompleted = reader.ReadInt32(); break;
                    case 22: ret.TrenchesCompleted = reader.ReadInt32(); break;
                    case 23: ret.JunglesCompleted = reader.ReadInt32(); break;
                    case 24: ret.ManorsCompleted = reader.ReadInt32(); break;
                    case 25: ret.DungeonsCompleted = reader.ReadInt32(); hasDungeons = true; break;
                    case 26: ret.ChainsCompleted = reader.ReadInt32(); break;
                    case 27: ret.EventBossesHelped = reader.ReadInt32(); break;
                    case 28: ret.ElderDungeonsCompleted = reader.ReadInt32(); break;
                    default:
                        // every id holds an int; one from a newer server is passed over whole
                        var value = reader.ReadInt32();
                        if (id >= ClearedId && id < ClearedId + ClearedWords)
                            ret._cleared[id - ClearedId] = value;
                        break;
                }
            }
            // a character from before the count of every dungeon starts from the ones it had
            if (!hasDungeons)
                ret.DungeonsCompleted = ret.PirateCavesCompleted + ret.UndeadLairsCompleted + ret.AbyssOfDemonsCompleted
                    + ret.SnakePitsCompleted + ret.SpiderDensCompleted + ret.SpriteWorldsCompleted + ret.TombsCompleted
                    + ret.TrenchesCompleted + ret.JunglesCompleted + ret.ManorsCompleted;
            return ret;
        }

        private static CharacterModel Model(XmlData data, DbChar character) => new CharacterModel
        {
            Id = character.CharId,
            Level = character.Level,
            Maxed = MaxedStats(data, character.ObjectType, character.Stats),
        };

        /// <summary>How many of the eight base stats are at their class's maximum or past it.</summary>
        public static int MaxedStats(XmlData data, ushort classType, int[] stats)
        {
            if (stats == null || data?.Classes == null || !data.Classes.TryGetValue(classType, out var desc))
                return 0;
            return desc.Stats.Where((t, i) => i < stats.Length && stats[i] >= t.MaxValue).Count();
        }

        // a bonus's description, with how far along it is ("(3/14)") and, for a set of dungeons not
        // all cleared, a second line naming the rest (the Records show the first line in the list
        // and both when hovered)
        private string Described(FameBonus b, CharacterModel character, bool met)
        {
            if (b.Progress == null)
                return b.Description;
            var (have, need) = b.Progress(this, character);
            var text = $"{b.Description} ({Math.Min(have, need)}/{need})";
            if (!met && b.Dungeons != null)
                text += "\nStill to clear: " + string.Join(", ", b.Dungeons.Where(d => !HasCleared(d)));
            return text;
        }

        /// <summary>
        /// What a death now would pay, as Database.Death sums it (CalculateTotal), for the Records'
        /// Death fame: every bonus in the death screen's order, those met with what each adds (on
        /// the fame and the bonuses before it) and the rest with 0, then Well Equipped and First
        /// Born. `equipped`: the first four items worn (0xffff for none); `bestFame`: the best fame
        /// of any of the account's characters before (null with none).
        /// </summary>
        public (int Total, List<FameBonusLine> Lines) Expected(XmlData data, CharacterModel character, int baseFame, IEnumerable<ushort> equipped, int? bestFame, bool hardMode = false)
        {
            var lines = new List<FameBonusLine>();
            var f = 0;
            foreach (var b in Bonuses)
            {
                var met = b.Met(this, character);
                var val = met ? b.Amount(baseFame + f) : 0;
                f += val;
                lines.Add(new FameBonusLine { Name = b.Name, Description = Described(b, character, met), Amount = val, Met = met });
            }

            var bonus = equipped.Take(4).Where(x => x != 0xffff && data.Items.ContainsKey(x)).Sum(x => data.Items[x].FameBonus) / 100.0;
            var equippedVal = (int)((baseFame + f) * bonus);
            f += equippedVal;
            lines.Add(new FameBonusLine { Name = "Well Equipped", Description = "Bonus for equipment", Amount = equippedVal, Met = bonus > 0 });

            var firstBorn = bestFame == null || baseFame + f > bestFame.Value;
            var bornVal = firstBorn ? (int)((baseFame + f) * 0.1) : 0;
            f += bornVal;
            lines.Add(new FameBonusLine { Name = "First Born", Description = "Best fame of any of your previous incarnations", Amount = bornVal, Met = firstBorn });

            if (hardMode)
            {
                var hardVal = HardModeBonus(baseFame + f);
                f += hardVal;
                lines.Add(new FameBonusLine { Name = HardModeName, Description = HardModeDescription, Amount = hardVal, Met = true });
            }
            return (baseFame + f, lines);
        }

        // Hard Mode: half again of the fame and every bonus before it, last of all
        public const string HardModeName = "Hard Mode";
        public const string HardModeDescription = "Self-found, and death is final";
        public static int HardModeBonus(int fame) => (int)(fame * (resources.HardMode.FameMultiplier - 1));

        public int CalculateTotal(XmlData data, DbChar character, DbClassStats stats, out bool firstBorn)
        {
            var f = 0;
            var model = Model(data, character);

            foreach (var b in Bonuses)
                if (b.Met(this, model))
                    f += b.Amount(character.Fame + f);

            //Well Equiped
            var bonus = character.Items.Take(4).Where(x => x != 0xffff).Sum(x => data.Items[x].FameBonus) / 100.0;

            f += (int)((character.Fame + f) * bonus);

            //First born
            var bestFames = stats.AllKeys.Select(x => stats[ushort.Parse(x)].BestFame).ToArray();

            if (bestFames.Length <= 0 || character.Fame + f > bestFames.Max())
            {
                f += (int)((character.Fame + f) * 0.1);
                firstBorn = true;
            }
            else firstBorn = false;

            if (character.HardMode)
                f += HardModeBonus(character.Fame + f);

            return character.Fame + f;
        }

        public int CalculateTotal(XmlData data, DbChar character, bool firstBorn)
        {
            var f = 0;
            var model = Model(data, character);

            foreach (var b in Bonuses)
                if (b.Met(this, model))
                    f += b.Amount(character.Fame + f);

            //Well Equiped
            var bonus = character.Items.Take(4).Where(x => x != 0xffff).Sum(x => data.Items[x].FameBonus) / 100.0;
            f += (int)((character.Fame + f) * bonus);

            //First born
            if (firstBorn) f += (int)((character.Fame + f) * 0.1);

            if (character.HardMode)
                f += HardModeBonus(character.Fame + f);

            return character.Fame + f;
        }

        public IEnumerable<Tuple<string, string, int>> GetBonuses(XmlData data, DbChar character, bool firstBorn)
        {
            var f = 0;
            var model = Model(data, character);

            foreach (var b in Bonuses)
                if (b.Met(this, model))
                {
                    var val = b.Amount(character.Fame + f);

                    f += val;

                    yield return Tuple.Create(b.Name, b.Description, val);
                }

            //Well Equiped
            var bonus = character.Items.Take(4).Where(x => x != 0xffff && data.Items.ContainsKey(x)).Sum(x => data.Items[x].FameBonus) / 100.0;

            if (bonus > 0)
            {
                var val = (int)((character.Fame + f) * bonus);

                f += val;

                yield return Tuple.Create("Well Equipped", "Bonus for equipment", val);
            }

            //First born
            if (firstBorn)
            {
                var val = (int)((character.Fame + f) * 0.1);

                f += val;

                yield return Tuple.Create("First Born", "Best fame of any of your previous incarnations", val);
            }

            if (character.HardMode)
                yield return Tuple.Create(HardModeName, HardModeDescription, HardModeBonus(character.Fame + f));
        }

        public byte[] Write()
        {
            var dat = new List<Tuple<byte, int>>
            {
                new Tuple<byte, int>(0, Shots),
                new Tuple<byte, int>(1, ShotsThatDamage),
                new Tuple<byte, int>(2, SpecialAbilityUses),
                new Tuple<byte, int>(3, TilesUncovered),
                new Tuple<byte, int>(4, Teleports),
                new Tuple<byte, int>(5, PotionsDrunk),
                new Tuple<byte, int>(6, MonsterKills),
                new Tuple<byte, int>(7, MonsterAssists),
                new Tuple<byte, int>(8, GodKills),
                new Tuple<byte, int>(9, GodAssists),
                new Tuple<byte, int>(10, CubeKills),
                new Tuple<byte, int>(11, OryxKills),
                new Tuple<byte, int>(12, QuestsCompleted),
                new Tuple<byte, int>(13, PirateCavesCompleted),
                new Tuple<byte, int>(14, UndeadLairsCompleted),
                new Tuple<byte, int>(15, AbyssOfDemonsCompleted),
                new Tuple<byte, int>(16, SnakePitsCompleted),
                new Tuple<byte, int>(17, SpiderDensCompleted),
                new Tuple<byte, int>(18, SpriteWorldsCompleted),
                new Tuple<byte, int>(19, LevelUpAssists),
                new Tuple<byte, int>(20, MinutesActive),
                new Tuple<byte, int>(21, TombsCompleted),
                new Tuple<byte, int>(22, TrenchesCompleted),
                new Tuple<byte, int>(23, JunglesCompleted),
                new Tuple<byte, int>(24, ManorsCompleted),
                new Tuple<byte, int>(25, DungeonsCompleted),
                new Tuple<byte, int>(26, ChainsCompleted),
                new Tuple<byte, int>(27, EventBossesHelped),
                new Tuple<byte, int>(28, ElderDungeonsCompleted),
            };
            for (var i = 0; i < ClearedWords; i++)
                dat.Add(new Tuple<byte, int>((byte)(ClearedId + i), _cleared[i]));

            var ret = new MemoryStream();

            using (var wtr = new NetworkWriter(ret))
            {
                foreach (var i in dat)
                {
                    wtr.Write(i.Item1);
                    wtr.Write(i.Item2);
                }
            }

            return ret.ToArray();
        }
    }
}
