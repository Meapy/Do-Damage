using System;
using System.Linq;
using Shared.database.account;

namespace Shared.database.character
{
    public class DbDeath : RedisObject
    {
        public DbDeath(DbAccount acc, int charId, bool isAsync = false)
        {
            Account = acc;
            CharId = charId;

            Init(acc.Database, "death." + acc.AccountId + "." + charId, null, isAsync);
        }

        public DbAccount Account { get; private set; }
        public int CharId { get; private set; }

        public DateTime DeathTime { get => GetValue<DateTime>("deathTime"); set => SetValue("deathTime", value); }
        public bool FirstBorn { get => GetValue<bool>("firstBorn"); set => SetValue("firstBorn", value); }
        public string Killer { get => GetValue<string>("killer"); set => SetValue("killer", value); }
        public int Level { get => GetValue<int>("level"); set => SetValue("level", value); }
        public ushort ObjectType { get => GetValue<ushort>("objType"); set => SetValue("objType", value); }
        public bool HardMode { get => GetValue<bool>("hard"); set => SetValue("hard", value); }
        // where it died (null for deaths before 2.7.10)
        public string World { get => GetValue<string>("world"); set => SetValue("world", value); }
        public int TotalFame { get => GetValue<int>("totalFame"); set => SetValue("totalFame", value); }

        // The death spin (Player.DeathSpin.cs): the fame tier spun at, the prize's rarity and item
        // type (0: no spin), and the reel the client plays ("type:rarity", comma-separated)
        public int SpinTier { get => GetValue<int>("spinTier"); set => SetValue("spinTier", value); }
        public int SpinRarity { get => GetValue<int>("spinRarity"); set => SetValue("spinRarity", value); }
        public int SpinPrize { get => GetValue<int>("spinPrize"); set => SetValue("spinPrize", value); }
        public string SpinReel { get => GetValue<string>("spinReel"); set => SetValue("spinReel", value); }
        // the item types it got back from what it died with, comma-separated
        public string Kept { get => GetValue<string>("kept"); set => SetValue("kept", value); }
        // those of them that went to the Marketplace box, not the Gift Chest: "type:box entry's id", comma-separated
        public string KeptBoxed { get => GetValue<string>("keptBoxed"); set => SetValue("keptBoxed", value); }

        public ushort[] KeptTypes => (Kept ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ushort.Parse).ToArray();

        public (ushort Type, int BoxId)[] KeptBoxIds => (KeptBoxed ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Split(':')).Select(e => (ushort.Parse(e[0]), int.Parse(e[1]))).ToArray();

        // no spin and nothing back: a character revived and dead again has its last death's here
        public void ClearRewards()
        {
            SpinTier = SpinRarity = SpinPrize = 0;
            SpinReel = Kept = KeptBoxed = "";
        }
    }
}
