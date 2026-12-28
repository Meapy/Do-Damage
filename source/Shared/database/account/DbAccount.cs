using StackExchange.Redis;
using System;
using System.Linq;
using Shared;
using Shared.database.keypets;

namespace Shared.database.account
{
    public class DbAccount : RedisObject
    {
        public int AccountId { get; private set; }
        public int Rank { get => GetValue<int>("rank"); set => SetValue("rank", value); }
        public bool Admin { get => GetValue<bool>("admin"); set => SetValue("admin", value); }
        // an admin by the flag or by rank (the owner is rank 6 without the flag)
        public bool IsAdmin => Admin || Rank >= (int)RankingType.Admin;
        // a skin it may wear: one it owns (bought, or the Realm Pass's), or any at all for an admin
        public bool OwnsSkin(ushort type) => IsAdmin || (Skins?.Contains(type) ?? false);
        public int BanLiftTime { get => GetValue<int>("banLiftTime"); set => SetValue("banLiftTime", value); }
        public bool Banned { get => GetValue<bool>("banned"); set => SetValue("banned", value); }
        public int ColorChat { get => GetValue<int>("colorchat"); set => SetValue("colorchat", value); }
        public int ColorNameChat { get => GetValue<int>("colornamechat"); set => SetValue("colornamechat", value); }
        public int Credits { get => GetValue<int>("credits"); set => SetValue("credits", value); }
        public int Fame { get => GetValue<int>("fame"); set => SetValue("fame", value); }

        // Fame, gold and their totals as Redis holds them after an increment: kept, not written
        // back by the next flush (RedisObject.SetStored).
        public void StoredFame(int fame) => SetStored("fame", fame);
        public void StoredTotalFame(int totalFame) => SetStored("totalFame", totalFame);
        public void StoredCredits(int credits) => SetStored("credits", credits);
        public void StoredTotalCredits(int totalCredits) => SetStored("totalCredits", totalCredits);
        public bool FirstDeath { get => GetValue<bool>("firstDeath"); set => SetValue("firstDeath", value); }
        public ushort[] Gifts { get => GetValue<ushort[]>("gifts") ?? new ushort[0]; set => SetValue("gifts", value); }
        // the Collection (WorldServer core/collection): every piece of gear the account has had, by
        // type; null until it's first worked out from what the account holds
        public ushort[] Collection { get => GetValue<ushort[]>("collection"); set => SetValue("collection", value); }
        // the pieces of it the account has had Shiny (Shared/resources/ShinyRolls.cs)
        public ushort[] CollectionShiny { get => GetValue<ushort[]>("collectionShiny") ?? new ushort[0]; set => SetValue("collectionShiny", value); }
        // the Shards of the Mad God the Pen Keeper keeps for the account (WorldServer Player.PetPen.cs)
        public int PenShards { get => GetValue<int>("penShards"); set => SetValue("penShards", value); }
        // the biggest pets the Pen Keeper feeds for the account (Shared.pets.PetLevels.Sizes: 0 Tiny,
        // where every account starts, to 4 Oryx), bought with fame or gold (PetLevels.PenPrice)
        public int PenSize { get => GetValue<int>("penSize"); set => SetValue("penSize", value); }
        // the furthest Arena round the account has reached in any season (DoomedBattleArena, or the
        // leaderboards' runs: CrucibleAccess), for the Crucible's door (Shared.crucible.CrucibleRules)
        public int ArenaBest { get => GetValue<int>("arenaBest"); set => SetValue("arenaBest", value); }
        // the Crucible's daily climbs: the UTC day (CrucibleRules.Day) the account last began one, and how many it began that day
        public int CrucibleDay { get => GetValue<int>("crucibleDay"); set => SetValue("crucibleDay", value); }
        public int CrucibleClimbs { get => GetValue<int>("crucibleClimbs"); set => SetValue("crucibleClimbs", value); }
        public int GlowColor { get => GetValue<int>("glow"); set => SetValue("glow", value); }
        // where the glow and the chat name colour come from (Shared.champions.LookChoice)
        public int GlowFrom { get => GetValue<int>("glowFrom"); set => SetValue("glowFrom", value); }
        public int NameFrom { get => GetValue<int>("nameFrom"); set => SetValue("nameFrom", value); }
        public int Size { get => GetValue<int>("size"); set => SetValue("size", value); }
        public bool Guest { get => GetValue<bool>("guest"); set => SetValue("guest", value); }
        // the Cosmic Anvil made stable by an Essence Stabilizer (Corruption.Roll's `stable`), and
        // whether Kheperu has dropped the account its one Stabilizer (DuatLoot)
        public bool AnvilStable { get => GetValue<bool>("anvilStable"); set => SetValue("anvilStable", value); }
        public bool StabilizerDropped { get => GetValue<bool>("stabilizerDropped"); set => SetValue("stabilizerDropped", value); }
        public int GuildFame { get => GetValue<int>("guildFame"); set => SetValue("guildFame", value); }
        public int GuildId { get => GetValue<int>("guildId"); set => SetValue("guildId", value); }
        public int GuildRank { get => GetValue<int>("guildRank"); set => SetValue("guildRank", value); }
        public bool Hidden { get => GetValue<bool>("hidden"); set => SetValue("hidden", value); }
        // not shown in the Nexus's Scrying Glass (/glass off)
        public bool HideFromGlass { get => GetValue<bool>("hideFromGlass"); set => SetValue("hideFromGlass", value); }
        public int[] IgnoreList { get => GetValue<int[]>("ignoreList") ?? new int[0]; set => SetValue("ignoreList", value); }
        public string IP { get => GetValue<string>("ip"); set => SetValue("ip", value); }
        public string RegistrationCountry { get => GetValue<string>("registrationCountry"); set => SetValue("registrationCountry", value); }
        public string LastSignInCountry { get => GetValue<string>("lastSignInCountry"); set => SetValue("lastSignInCountry", value); }
        public DateTime LastRecoveryTime { get => GetValue<DateTime>("lastRecoveryTime"); set => SetValue("lastRecoveryTime", value); }
        public int LastSeen { get => GetValue<int>("lastSeen"); set => SetValue("lastSeen", value); }
        public int FuelContributed { get => GetValue<int>("fuelContributed"); set => SetValue("fuelContributed", value); }
        public int[] LockList { get => GetValue<int[]>("lockList") ?? new int[0]; set => SetValue("lockList", value); }
        public int[] MarketOffers { get => GetValue<int[]>("marketOffers") ?? new int[0]; set => SetValue("marketOffers", value); }
        // Marketplace listing slots bought on top of the usual (MarketStore.BuySlot): only the
        // script writes it, so it's kept as Redis holds it rather than set and flushed.
        public int MarketSlots => GetValue<int>("marketSlots");
        public void StoredMarketSlots(int slots) => SetStored("marketSlots", slots);
        public int MaxCharSlot { get => GetValue<int>("maxCharSlot"); set => SetValue("maxCharSlot", value); }
        // character slots and vault chests bought with fame (UnlockPrices): only the purchases'
        // transactions write them, so they're kept as Redis holds them rather than set and flushed.
        public int CharSlotsFame => GetValue<int>(UnlockPrices.SlotsFameField);
        public int VaultChestsFame => GetValue<int>(UnlockPrices.VaultFameField);
        public string Name { get => GetValue<string>("name"); set => SetValue("name", value); }
        public bool NameChosen { get => GetValue<bool>("nameChosen"); set => SetValue("nameChosen", value); }
        public string Title { get => GetValue<string>("title"); set => SetValue("title", value); }
        public int NextCharId { get => GetValue<int>("nextCharId"); set => SetValue("nextCharId", value); }
        public string Notes { get => GetValue<string>("notes"); set => SetValue("notes", value); }
        public int PartyId { get => GetValue<int>("partyId"); set => SetValue("partyId", value); }
        public string PassResetToken { get => GetValue<string>("passResetToken"); set => SetValue("passResetToken", value); }
        public DateTime RegTime { get => GetValue<DateTime>("regTime"); set => SetValue("regTime", value); }
        public int SetBaseStat { get => GetValue<int>("setBaseStat"); set => SetValue("setBaseStat", value); }
        public ushort[] Skins { get => GetValue<ushort[]>("skins") ?? new ushort[0]; set => SetValue("skins", value); }
        public int TotalCredits { get => GetValue<int>("totalCredits"); set => SetValue("totalCredits", value); }
        public int TotalFame { get => GetValue<int>("totalFame"); set => SetValue("totalFame", value); }
        public string UUID { get => GetValue<string>("uuid"); set => SetValue("uuid", value); }
        public int VaultCount { get => GetValue<int>("vaultCount"); set => SetValue("vaultCount", value); }
        // the vault chests (by number) in its Hard Mode section (WorldServer HardVault)
        public int[] HardVaults { get => GetValue<int[]>("hardVaults") ?? new int[0]; set => SetValue("hardVaults", value); }
        public int[] StoredPotions { get => GetValue<int[]>("storedPotions"); set => SetValue("storedPotions", value); }
        // each upgrade (500 fame) holds 50 more of every potion
        public int PotionStorageLevel { get => GetValue<int>("potionStorageLevel"); set => SetValue("potionStorageLevel", value); }
        public int PotionStorageCapacity => PotionStorageBase + PotionStorageLevel * PotionStoragePerLevel;
        public const int PotionStorageBase = 50;
        public const int PotionStoragePerLevel = 50;
        public const int PotionStorageUpgradeCost = 1000;
        // The Key & Pet Storage's upgrades (KeyPetStore), its keys' and its pets' apart: how many were
        // bought, and how many of those with fame. Only the purchase's script writes them.
        public static string StorageLevelField(KeyPetKind kind) => kind == KeyPetKind.Pet ? "petStorageLevel" : "keyStorageLevel";
        public static string StorageFameField(KeyPetKind kind) => kind == KeyPetKind.Pet ? "petStorageFame" : "keyStorageFame";
        public int StorageLevel(KeyPetKind kind) => Math.Max(0, GetValue<int>(StorageLevelField(kind)));
        public int StorageBoughtWithFame(KeyPetKind kind) => Math.Max(0, GetValue<int>(StorageFameField(kind)));
        // how many of each key, or of each pet, it holds
        public int StorageCapacity(KeyPetKind kind) => 1 + StorageLevel(kind);
        public int StorageFamePrice(KeyPetKind kind) => UnlockPrices.FamePrice(UnlockPrices.StorageFame, StorageBoughtWithFame(kind));
        public void ReloadStorage(KeyPetKind kind)
        {
            Reload(StorageLevelField(kind));
            Reload(StorageFameField(kind));
        }
        // the forge shards stored, in the order of ForgeStorage.Shards (the world server's)
        public int[] ForgeShards { get => GetValue<int[]>("forgeShards") ?? new int[0]; set => SetValue("forgeShards", value); }
        // quests, daily login rewards and achievements (Shared.quests.QuestState, as JSON)
        public string Progress { get => GetValue<string>("progress"); set => SetValue("progress", value); }
        // the Realm Pass: this season's XP and claims, and the auras and name colours owned
        // (Shared.pass.PassState, as JSON)
        public string Pass { get => GetValue<string>("pass"); set => SetValue("pass", value); }
        // the Discord account linked to this one (DiscordLinks, which writes them): its id and its
        // name when it was linked; null when there's none
        public string DiscordId => GetValue<string>("discordId");
        public string DiscordName => GetValue<string>("discordName");
        internal string LockToken { get; set; }

        public DbAccount(IDatabase db, int accountId, string field = null, bool isAsync = false)
        {
            AccountId = accountId;

            Init(db, $"account.{accountId}", field, isAsync);

            if (isAsync || field != null)
                return;

            var time = Utils.FromUnixTimestamp(BanLiftTime);
            if (!Banned || BanLiftTime <= -1 || time > DateTime.UtcNow)
                return;

            Banned = false;
            BanLiftTime = 0;

            FlushAsync();
        }

        public void RefreshLastSeen() => LastSeen = (int)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
    }
}
