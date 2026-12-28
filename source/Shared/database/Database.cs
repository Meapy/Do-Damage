using Newtonsoft.Json;
using NLog;
using Shared.database.account;
using Shared.database.character;
using Shared.database.guild;
using Shared.database.leaderboard;
using Shared.database.market;
using Shared.database.party;
using Shared.database.vault;
using Shared.pass;
using Shared.resources;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Shared.database
{
    public struct AccountLock : IDisposable
    {
        public bool HasLock { get; private set; }
        private readonly DbAccount _acc;
        private Database _db;

        public AccountLock(Database db, DbAccount acc)
        {
            _db = db;
            _acc = acc;
            HasLock = db.AcquireLock(acc);
        }

        public readonly void Dispose()
        {
            if (HasLock)
                _db.ReleaseLock(_acc);
        }
    }

    public class Database : IDisposable
    {
        public const string NAME_LOCK = "nameLock";
        public const string REG_LOCK = "regLock";

        public static readonly string[] GuestNames =
        {
            "Darq", "Deyst", "Drac", "Drol",
            "Eango", "Eashy", "Eati", "Eendi", "Ehoni",
            "Gharr",
            "Iatho", "Iawa", "Idrae", "Iri", "Issz", "Itani",
            "Laen", "Lauk", "Lorz",
            "Oalei", "Odaru", "Oeti", "Orothi", "Oshyu",
            "Queq",
            "Radph", "Rayr", "Ril", "Rilr", "Risrr",
            "Saylt", "Scheev", "Sek", "Serl", "Seus",
            "Tal", "Tiar",
            "Uoro", "Urake", "Utanu",
            "Vorck", "Vorv",
            "Yangu", "Yimi",
            "Zhiar"
        };

        public static readonly List<string> BlackListedNames = new List<string>
        {
            "NPC"
        };

        public readonly int DatabaseIndex;
        public readonly ISubscriber Subscriber;

        protected const int _lockTTL = 45;

        protected static readonly Logger Log = LogManager.GetCurrentClassLogger();

        protected ServerConfig _config;
        protected IDatabase _db;
        protected ConnectionMultiplexer _multiplexer;
        protected Resources _resources;
        protected IServer _server;

        private static readonly Dictionary<CurrencyType, string[]> CurrencyKey = new Dictionary<CurrencyType, string[]>
        {
            [CurrencyType.Gold] = new[] { "totalCredits", "credits" },
            [CurrencyType.Fame] = new[] { "totalFame", "fame" },
            [CurrencyType.GuildFame] = new[] { "totalFame", "fame" }
        };

        public Database(Resources resources, ServerConfig config)
        {
            _resources = resources;
            _config = config;

            DatabaseIndex = config.dbInfo.index;

            var conString = config.dbInfo.host + ":" + config.dbInfo.port + ",syncTimeout=120000";
            Log.Info($"Connecting database to: {conString}"); // before the password goes on it
            if (!string.IsNullOrWhiteSpace(config.dbInfo.auth))
                conString += ",password=" + config.dbInfo.auth;

            _multiplexer = ConnectionMultiplexer.Connect(conString);
            _server = _multiplexer.GetServer(_multiplexer.GetEndPoints(true)[0]);
            _db = _multiplexer.GetDatabase(DatabaseIndex);
            Subscriber = _multiplexer.GetSubscriber();

            Log.Info("Database connected!");
        }

        public IDatabase Conn => _db;

        private HelloKey _helloKey;

        /// <summary>The key Hellos are sealed with (made in Redis by the first server to ask).</summary>
        public HelloKey HelloKey
        {
            get
            {
                if (_helloKey == null)
                    lock (this)
                        _helloKey ??= HelloKey.Load(_db);
                return _helloKey;
            }
        }

        public int TotalAccounts => (int)_db.StringGet("nextAccId") - 1;

        public bool AccountLockExists(int accId) => _db.KeyExists($"lock:{accId}");

        // basic account locking functions
        public bool AcquireLock(DbAccount acc)
        {
            var tran = _db.CreateTransaction();
            var lockToken = Guid.NewGuid().ToString();
            var aKey = $"lock:{acc.AccountId}";
            tran.AddCondition(Condition.KeyNotExists(aKey));
            tran.StringSetAsync(aKey, lockToken, TimeSpan.FromSeconds(_lockTTL));
            var committed = tran.Execute();

            acc.LockToken = committed ? lockToken : null;
            return committed;
        }

        public string AcquireLock(string key)
        {
            var lockToken = Guid.NewGuid().ToString();
            var tran = _db.CreateTransaction();
            tran.AddCondition(Condition.KeyNotExists(key));
            tran.StringSetAsync(key, lockToken, TimeSpan.FromSeconds(_lockTTL));

            return tran.Execute() ? lockToken : null;
        }

        public bool AddGift(DbAccount acc, ushort item, ITransaction tran = null) => AddGifts(acc, new ushort[] { item }, tran);

        public bool AddGifts(DbAccount acc, IEnumerable<ushort> items, ITransaction transaction = null)
        {
            acc.Reload("gifts"); // not ideal but will work for now

            var gList = acc.Gifts.ToList();
            gList.AddRange(items);

            var giftBytes = GetGiftBytes(gList.ToArray());
            return SetGifts(acc, giftBytes, transaction);
        }

        public DbAddGuildMemberStatus AddGuildMember(DbGuild guild, DbAccount acc, bool founder = false)
        {
            if (acc == null)
                return DbAddGuildMemberStatus.Error;

            if (acc.NameChosen == false)
                return DbAddGuildMemberStatus.NameNotChosen;

            if (acc.GuildId == guild.Id)
                return DbAddGuildMemberStatus.AlreadyInGuild;

            if (acc.GuildId > 0)
                return DbAddGuildMemberStatus.InAnotherGuild;

            using (TimedLock.Lock(guild.MemberLock))
            {
                var guildSize = 128;

                // probably not best to lock this up but should be ok
                if (guild.Members.Length >= guildSize)
                    return DbAddGuildMemberStatus.GuildFull;

                var members = guild.Members.ToList();

                if (members.Contains(acc.AccountId))
                    return DbAddGuildMemberStatus.IsAMember; // this should not happen...

                members.Add(acc.AccountId);
                guild.Members = members.ToArray();
                guild.FlushAsync();
            }

            // set account guild info
            acc.GuildId = guild.Id;
            acc.GuildRank = founder ? 40 : 0;
            acc.FlushAsync();
            return DbAddGuildMemberStatus.OK;
        }

        public bool AddMemberToParty(IDatabase db, string accname, int AccId, int partyId)
        {
            var party = DbPartySystem.Get(db, partyId);
            var data = new DbPartyMemberData
            {
                accid = AccId,
                name = accname
            };

            if (party != null)
            {
                party.PartyMembers.Add(data);
                FlushParty(party.PartyId, party);
                return true;
            }
            else
                return false;
        }

        public void AddToTreasury(int amount, ITransaction transaction = null)
        {
            if (transaction != null)
            {
                transaction.StringIncrementAsync("collectedTaxes", amount);
                return;
            }

            _db.StringIncrement("collectedTaxes", amount, CommandFlags.FireAndForget);
        }

        public void Ban(int accId, string reason = "", int liftTime = -1)
        {
            var acc = new DbAccount(_db, accId)
            {
                Banned = true,
                Notes = reason,
                BanLiftTime = liftTime
            };
            acc.FlushAsync();
        }

        public void BanIp(string ip, string notes = "")
        {
            var abi = new DbIpInfo(_db, ip)
            {
                Banned = true,
                Notes = notes
            };
            abi.Flush();
        }

        public bool ChangeGuildLevel(DbGuild guild, int level)
        {
            // supported guild levels
            if (level != 1 && level != 2 && level != 3)
                return false;

            guild.Level = level;
            guild.FlushAsync();

            return true;
        }

        public bool ChangeGuildRank(DbAccount acc, int rank)
        {
            if (acc.GuildId <= 0 || !(new short[] { 0, 10, 20, 30, 40 }).Any(r => r == rank))
                return false;

            acc.GuildRank = rank;
            acc.FlushAsync();

            return true;
        }

        /// <summary>A new password, which also ends every sign-in token the account had (LoginTokens).</summary>
        public void ChangePassword(string uuid, string password)
        {
            var login = new DbLoginInfo(_db, uuid);
            login.HashedPassword = GetHashedPassword(password);
            login.Flush();
            LoginTokens.ForgetAll(_db, login.AccountId);
        }

        public void CleanLegends() => DbLegend.Clean(_db);

        public void CreateAndSetHashToAllGuilds()
        {
            var lastGuildId = (int)_db.StringGet("nextGuildId");

            for (var i = 1; i <= lastGuildId; i++)
                _db.HashSet($"guild.{i}", "guildLootBoost", 0);
        }

        public DbCreateStatus CreateCharacter(DbAccount acc, ushort type, ushort skinType, out DbChar character, bool hardMode = false)
        {
            if (_db.SetLength("alive." + acc.AccountId) >= acc.MaxCharSlot)
            {
                character = null;
                return DbCreateStatus.ReachCharLimit;
            }

            // check skin requirements: one the account owns (bought, or the Realm Pass's; any, for
            // an admin), for this class
            if (skinType != 0)
            {
                acc.Reload("skins");
                if (!_resources.GameData.Skins.TryGetValue(skinType, out var skinDesc) ||
                    !acc.OwnsSkin(skinType) ||
                    skinDesc.PlayerClassType != type)
                {
                    character = null;
                    return DbCreateStatus.SkinUnavailable;
                }
            }

            var objDesc = _resources.GameData.ObjectDescs[type];
            var playerDesc = _resources.GameData.Classes[type];
            if (playerDesc.AdminOnly && !acc.Admin)
            {
                character = null;
                return DbCreateStatus.Locked;
            }
            // Every class is open from the start: the classes' <UnlockLevel> requirements
            // (level another class first) aren't checked.

            var newId = (int)_db.HashIncrement(acc.Key, "nextCharId");
            var newCharacters = _resources.Settings.NewCharacters;

            character = new DbChar(acc, newId)
            {
                ObjectType = type,
                Level = newCharacters.Level,
                Experience = 0,
                Fame = 0,
                Items = InitInventory(playerDesc.Equipment),
                Stats = new int[]
                {
                    playerDesc.Stats[0].StartingValue,
                    playerDesc.Stats[1].StartingValue,
                    playerDesc.Stats[2].StartingValue,
                    playerDesc.Stats[3].StartingValue,
                    playerDesc.Stats[4].StartingValue,
                    playerDesc.Stats[5].StartingValue,
                    playerDesc.Stats[6].StartingValue,
                    playerDesc.Stats[7].StartingValue,
                },
                Health = playerDesc.Stats[0].StartingValue,
                MP = playerDesc.Stats[1].StartingValue,
                Tex1 = 0,
                Tex2 = 0,
                Skin = skinType,
                HardMode = hardMode,
                PetId = 0,
                FameStats = new byte[0],
                CreateTime = DateTime.Now,
                LastSeen = DateTime.Now
            };

            character.FlushAsync();

            _db.SetAdd("alive." + acc.AccountId, BitConverter.GetBytes(newId));

            return DbCreateStatus.OK;
        }

        public int? CreateChest(DbAccount acc, ITransaction tran = null)
        {
            if (tran == null)
                return (int)_db.HashIncrement(acc.Key, "vaultCount");

            tran.HashIncrementAsync(acc.Key, "vaultCount");

            return null;
        }

        public int CreateGiftChest(DbAccount acc) => (int)_db.HashIncrement(acc.Key, "giftCount");

        public DbAccount CreateGuestAccount(string uuid)
        {
            var newAccounts = _resources.Settings.NewAccounts;
            var acnt = new DbAccount(_db, 0)
            {
                UUID = uuid,
                Name = GuestNames[(uint)uuid.GetHashCode() % GuestNames.Length],
                Rank = 0,
                Admin = false,
                NameChosen = false,
                FirstDeath = true,
                GuildId = 0,
                GuildRank = 0,
                VaultCount = newAccounts.VaultCount,
                MaxCharSlot = newAccounts.MaxCharSlot,
                RegTime = DateTime.Now,
                Guest = true,
                StoredPotions = new int[8],
                Fame = newAccounts.Fame,
                TotalFame = newAccounts.Fame,
                Credits = newAccounts.Credits,
                TotalCredits = newAccounts.Credits,
                PassResetToken = ""
            };

            // make sure guest have all classes if they are supposed to
            var stats = new DbClassStats(acnt);

            if (newAccounts.ClassesUnlocked)
            {
                foreach (var @class in _resources.GameData.Classes.Keys)
                    stats.Unlock(@class);
                stats.FlushAsync();
            }
            else
                _db.KeyDelete("classStats.0");

            return acnt;
        }

        public DbGuildCreateStatus CreateGuild(string guildName, out DbGuild guild)
        {
            guild = null;

            if (string.IsNullOrWhiteSpace(guildName))
                return DbGuildCreateStatus.InvalidName;

            // remove excessive whitespace
            var rgx = new Regex(@"\s+");

            guildName = rgx.Replace(guildName, " ");
            guildName = guildName.Trim();

            // check if valid
            rgx = new Regex(@"^[A-Za-z\s]{1,20}$");

            if (!rgx.IsMatch(guildName))
                return DbGuildCreateStatus.InvalidName;

            // add guild to guild list
            var newGuildId = (int)_db.StringIncrement("nextGuildId");

            if (!_db.HashSet("guilds", guildName.ToUpperInvariant(), newGuildId, When.NotExists))
                return DbGuildCreateStatus.UsedName;

            // create guild data structure
            guild = new DbGuild(_db, newGuildId)
            {
                Name = guildName,
                Level = 0,
                Fame = 0,
                TotalFame = 0,
                GuildLootBoost = 0,
                GuildPoints = 0,
                GuildCurrency = 0
            };

            // save
            guild.FlushAsync();

            return DbGuildCreateStatus.OK;
        }

        public void Death(XmlData dat, DbAccount acc, DbChar character, FameStats stats, string killer, string world = null, Action<DbDeath> fill = null)
        {
            character.Dead = true;

            var classStats = new DbClassStats(acc);
            var finalFame = stats.CalculateTotal(dat, character, classStats, out bool firstBorn); // calculate total fame given bonuses

            // save character
            character.FinalFame = finalFame;
            SaveCharacter(acc, character, classStats, acc.LockToken != null);

            var death = new DbDeath(acc, character.CharId)
            {
                ObjectType = character.ObjectType,
                Level = character.Level,
                TotalFame = finalFame,
                Killer = killer,
                FirstBorn = firstBorn,
                HardMode = character.HardMode,
                World = world,
                DeathTime = DateTime.UtcNow
            };
            fill?.Invoke(death);
            death.FlushAsync();

            var idBuff = BitConverter.GetBytes(character.CharId);

            _db.SetRemoveAsync("alive." + acc.AccountId, idBuff, CommandFlags.FireAndForget);
            _db.ListLeftPushAsync("dead." + acc.AccountId, idBuff, When.Always, CommandFlags.FireAndForget);

            UpdateFame(acc, finalFame, source: AdminAnalytics.DeathSource);

            var guild = new DbGuild(acc);

            if (!guild.IsNull && !acc.Admin)
            {
                UpdateGuildFame(guild, finalFame);
                UpdatePlayerGuildFame(acc, finalFame);
                champions.DbChampions.AddGuildDead(_db, guild.Id, finalFame);
            }

            if (!acc.Admin)
                DbLegend.Insert(_db, acc.AccountId, character.CharId, finalFame, character.HardMode);

            DbRecentDeaths.Insert(_db, new DbRecentDeath
            {
                AccountId = acc.AccountId,
                CharId = character.CharId,
                Name = acc.Name,
                ObjectType = character.ObjectType,
                Skin = character.Skin,
                Tex1 = character.Tex1,
                Tex2 = character.Tex2,
                Level = character.Level,
                TotalFame = finalFame,
                Killer = killer,
                Time = DateTime.UtcNow.ToUnixTimestamp(),
                World = world,
                HardMode = character.HardMode
            });
        }

        public DbRecentDeath[] GetRecentDeaths(int count) => DbRecentDeaths.Get(_db, count);

        public void DeleteCharacter(DbAccount acc, int charId)
        {
            _db.KeyDeleteAsync("char." + acc.AccountId + "." + charId);

            var buff = BitConverter.GetBytes(charId);

            _db.SetRemoveAsync("alive." + acc.AccountId, buff);
            _db.ListRemoveAsync("dead." + acc.AccountId, buff);
        }

        public void Dispose()
        {
            _multiplexer.Dispose();

            _config = null;
            _db = null;
            _multiplexer = null;
            _resources = null;
            _server = null;

            GC.SuppressFinalize(this);
        }

        public Task FlushParty(int partyId, object party)
        {
            var trans = _db.CreateTransaction();
            var task = trans.HashSetAsync("party", partyId, JsonConvert.SerializeObject(party));

            trans.Execute();

            return task;
        }

        public DbAccount GetAccount(int id, string field = null)
        {
            var ret = new DbAccount(_db, id, field);

            if (ret.IsNull)
                return null;

            return ret;
        }

        public DbAccount GetAccount(string uuid)
        {
            var info = new DbLoginInfo(_db, uuid);
            if (info.IsNull)
                return null;

            var ret = new DbAccount(_db, info.AccountId);
            if (ret.IsNull)
                return null;

            return ret;
        }

        public IEnumerable<int> GetAliveCharacters(DbAccount acc)
        {
            foreach (var i in _db.SetMembers("alive." + acc.AccountId))
                yield return BitConverter.ToInt32(i, 0);
        }

        /*public IDictionary<int, (int amount, IList<int> charIds)> getAllCharactersByItem(ushort item)
        {
            var entries = new Dictionary<int, (int amount, IList<int> charIds)>();
            var numAccounts = int.Parse(_db.StringGet("nextAccId"));

            for (var i = 1; i < numAccounts; i++)
            {
                var account = new DbAccount(_db, i);
                var aliveChars = GetAliveCharacters(account).ToArray();

                if (aliveChars.Length == 0)
                    continue;

                for (var j = 0; j < aliveChars.Length; j++)
                {
                    var charInv = new DbCharInv(account, aliveChars[j]);
                    var total = charInv.Items.Count(charItem => charItem == item);

                    if (total == 0)
                        continue;

                    if (entries.ContainsKey(account.AccountId))
                    {
                        var amount = entries[account.AccountId].amount + total;
                        var charIds = entries[account.AccountId].charIds;
                        charIds.Add(aliveChars[j]);

                        entries[account.AccountId] = (amount, charIds);
                    }
                    else
                        entries.Add(account.AccountId, (total, new List<int>() { aliveChars[j] }));
                }
            }

            return entries;
        }*/

        public IEnumerable<int> GetDeadCharacters(DbAccount acc)
        {
            foreach (var i in _db.ListRange("dead." + acc.AccountId, 0, int.MaxValue))
                yield return BitConverter.ToInt32(i, 0);
        }

        public DbGuild GetGuild(int id)
        {
            var ret = new DbGuild(_db, id);

            if (ret.IsNull)
                return null;

            return ret;
        }

        public DbChar[] GetLegendsBoard(string timeSpan) => DbLegend.Get(_db, timeSpan).Select(e => LoadCharacter(e.AccId, e.ChrId)).Where(e => e != null).ToArray();

        public TimeSpan? GetLockTime(DbAccount acc) => _db.KeyTimeToLive($"lock:{acc.AccountId}");

        public void Guest(DbAccount acc, bool isGuest)
        {
            acc.Guest = isGuest;
            acc.FlushAsync();
        }

        public bool HasUUID(string uuid) => _db.HashExists("logins", uuid.ToUpperInvariant());

        public void IgnoreAccount(DbAccount target, DbAccount acc, bool add)
        {
            var ignoreList = target.IgnoreList.ToList();

            if (ignoreList.Contains(acc.AccountId) && add)
                return;

            if (add)
                ignoreList.Add(acc.AccountId);
            else
                ignoreList.Remove(acc.AccountId);

            target.IgnoreList = ignoreList.ToArray();
            target.FlushAsync();
        }

        public bool IsAlive(DbChar character) => _db.SetContains("alive." + character.Account.AccountId, BitConverter.GetBytes(character.CharId));

        public bool IsIpBanned(string ip)
        {
            var abi = new DbIpInfo(_db, ip);
            return abi.Banned;
        }

        public Task<bool> IsLegend(int accId) => _db.HashExistsAsync("legend", accId);

        public Task<bool> IsMuted(string ip) => _db.KeyExistsAsync($"mutes:{ip}");

        public int LastLegendsUpdateTime()
        {
            var time = _db.StringGet("legends:updateTime");

            if (time.IsNullOrEmpty)
                return -1;

            return int.Parse(time);
        }

        public bool LeaveFromParty(IDatabase db, string name, int partyId, Database DB)
        {
            var party = DbPartySystem.Get(db, partyId);

            if (party != null)
            {
                if (party.PartyLeader.Item1 == name)
                    return false;

                foreach (var member in party.PartyMembers)
                {
                    if (member.name == name)
                    {
                        party.PartyMembers.Remove(member);
                        DB.FlushParty(party.PartyId, party);
                        var acc = DB.GetAccount(member.accid);
                        acc.PartyId = 0;
                        acc.FlushAsync();
                        acc.Reload("partyId");
                        return true;
                    }
                }
                return false;
            }
            else
                return false;
        }

        public DbChar LoadCharacter(DbAccount acc, int charId)
        {
            var ret = new DbChar(acc, charId);

            if (ret.IsNull)
                return null;
            else return ret;
        }

        public DbChar LoadCharacter(int accId, int charId)
        {
            var acc = new DbAccount(_db, accId);

            if (acc.IsNull)
                return null;

            var ret = new DbChar(acc, charId);

            if (ret.IsNull)
                return null;
            else return ret;
        }

        public AccountLock LockAccount(DbAccount acc) => new AccountLock(this, acc);

        public void LockAccount(DbAccount target, DbAccount acc, bool add)
        {
            var lockList = target.LockList.ToList();

            if (lockList.Contains(acc.AccountId) && add)
                return;

            if (add)
                lockList.Add(acc.AccountId);
            else
                lockList.Remove(acc.AccountId);

            target.LockList = lockList.ToArray();
            target.FlushAsync();
        }

        public void LogAccountByIp(string ip, int accountId)
        {
            var abi = new DbIpInfo(_db, ip);
            var accounts = abi.IsNull ? null : abi.Accounts;
            if (accounts?.Contains(accountId) == true)
                return;
            abi.Accounts = (accounts ?? new List<int>()).Append(accountId).Distinct().ToList();
            abi.Flush();
        }

        public void Mute(string ip, TimeSpan? timeSpan = null) => _db.StringSetAsync($"mutes:{ip}", "", timeSpan);

        // Takes the gold (spent, so totalCredits stays) and adds the skin; false when the account
        // has too little gold. The caller checks the skin may be sold and isn't owned already.
        public bool PurchaseSkin(DbAccount acc, ushort skinType, int cost)
        {
            acc.Reload("credits");
            var have = acc.Credits;
            if (have < cost)
                return false;

            // a free skin (Cost 0) takes no gold and leaves no spend in the analytics
            if (cost > 0)
            {
                var trans = _db.CreateTransaction();
                trans.AddCondition(Condition.HashEqual(acc.Key, "credits", have));
                var task = trans.HashIncrementAsync(acc.Key, "credits", -cost);
                AdminAnalytics.RecordCurrency(trans, acc.AccountId, CurrencyType.Gold, -cost, "skinPurchase");
                AdminAnalytics.RecordGoldSkinSpend(trans, acc.AccountId, skinType, cost);
                if (!trans.Execute())
                    return false;

                var credits = (int)task.Result;
                acc.StoredCredits(credits);
            }

            acc.Reload("skins");
            acc.Skins = acc.Skins.Append(skinType).Distinct().ToArray();
            acc.FlushAsync();
            return true;
        }

        // The exclusive skins (`<Exclusive/>`, never sold) to the accounts their XML names
        // (`<GivenTo>`), as the account server starts: an account that already has one is left
        // as it is, so taking a skin away means taking its `<GivenTo>` out first.
        public void GiveExclusiveSkins()
        {
            foreach (var skin in _resources.GameData.Skins.Values.Where(s => s.Exclusive))
                foreach (var id in skin.GivenTo)
                {
                    try
                    {
                        if (!_db.KeyExists($"account.{id}"))
                            continue;
                        var acc = new DbAccount(_db, id);
                        if (acc.Skins.Contains(skin.Type))
                            continue;
                        acc.Skins = acc.Skins.Append(skin.Type).Distinct().ToArray();
                        acc.FlushAsync().Wait();
                        Log.Info($"Skins: {skin.ObjectId} given to account {id}");
                    }
                    catch (Exception e)
                    {
                        Log.Error($"Skins: {skin.ObjectId} not given to account {id}: {e.Message}");
                    }
                }
        }

        // Every skin was given away (init.xml's old <SkinsUnlocked/>), the Realm Pass's too, until
        // 2.6.2 put a price on them. Once, at the account server's first start since: each account
        // keeps the skins its living characters wear (not the pass's) and the pass skins it
        // claimed this season; the rest are to buy. A living character in a pass skin its account
        // didn't claim goes back to its class's own look (Player checks it too, as it loads).
        public void TakeBackGivenSkins()
        {
            const string done = "migrations:skinsPriced";
            if (_db.KeyExists(done))
                return;

            // without the pass's seasons, the pass skins players claimed can't be told apart: wait
            PassData passData;
            try
            {
                passData = PassData.Load($"{_resources.ResourcePath}/data/pass.json");
            }
            catch (Exception e)
            {
                Log.Error($"Skins: can't read the Realm Pass ({e.Message}); the given skins are left for the next start");
                return;
            }
            if (!_db.StringSet(done, DateTime.UtcNow.ToString("o"), when: When.NotExists))
                return;

            var last = (int)_db.StringGet("nextAccId");
            int accounts = 0, before = 0, after = 0, undressed = 0;
            for (var id = 1; id <= last; id++)
            {
                if (!_db.KeyExists($"account.{id}"))
                    continue;
                try
                {
                    TakeBackGivenSkins(id, passData, ref before, ref after, ref undressed);
                    accounts++;
                }
                catch (Exception e)
                {
                    Log.Error($"Skins: account {id} left as it was: {e.Message}");
                }
            }
            Log.Info($"Skins: {accounts} accounts kept {after} of the {before} skins they had; {undressed} characters out of unclaimed Realm Pass skins");
        }

        private void TakeBackGivenSkins(int id, PassData passData, ref int before, ref int after, ref int undressed)
        {
            var skins = _resources.GameData.Skins;
            {
                var acc = new DbAccount(_db, id);
                var owned = acc.Skins;
                var claimed = ClaimedPassSkins(passData, acc.Pass);

                var keep = new HashSet<ushort>(claimed);
                var chars = GetAliveCharacters(acc).Select(c => new DbChar(acc, c)).Where(c => !c.IsNull).ToList();
                foreach (var chr in chars)
                {
                    var worn = (ushort)chr.Skin;
                    if (worn == 0 || !skins.TryGetValue(worn, out var desc))
                        continue;
                    if (!desc.PassSkin)
                        keep.Add(worn);
                    else if (!claimed.Contains(worn))
                    {
                        chr.Skin = 0;
                        chr.FlushAsync();
                        undressed++;
                    }
                }

                before += owned.Length;
                after += keep.Count;
                if (keep.Count != owned.Length || !keep.SetEquals(owned))
                {
                    acc.Skins = keep.OrderBy(s => s).ToArray();
                    acc.FlushAsync().Wait();
                }
            }
        }

        // The Realm Pass skins an account claimed (its state's Gilded tiers taken this season).
        private HashSet<ushort> ClaimedPassSkins(PassData data, string json)
        {
            var set = new HashSet<ushort>();
            var state = PassState.FromJson(json);
            if (state.Season == null)
                return set;
            var def = new PassBook(data, state).DefOf(state.Season);
            if (def == null)
                return set;
            for (var t = 0; t < 63; t++)
            {
                var rewards = (state.GildedTaken(t) ? def.GildedAt(t) : new List<PassReward>())
                    .Concat(state.FreeTaken(t) ? def.FreeAt(t) : new List<PassReward>());
                foreach (var r in rewards.Where(r => r.Skin != null))
                {
                    var skin = _resources.GameData.Skins.Values.FirstOrDefault(s => s.ObjectId == r.Skin);
                    if (skin != null)
                        set.Add(skin.Type);
                }
            }
            return set;
        }

        public DbClassStats ReadClassStats(DbAccount acc) => new DbClassStats(acc);

        public DbVault ReadVault(DbAccount acc) => new DbVault(acc);

        public DbRegisterStatus Register(string uuid, string password, bool isGuest, out DbAccount acc)
        {
            var newAccounts = _resources.Settings.NewAccounts;

            acc = null;

            if (!_db.HashSet("logins", uuid.ToUpperInvariant(), "{}", When.NotExists))
                return DbRegisterStatus.UsedName;

            var newAccId = (int)_db.StringIncrement("nextAccId");

            acc = new DbAccount(_db, newAccId)
            {
                UUID = uuid,
                Name = GuestNames[(uint)uuid.GetHashCode() % GuestNames.Length],
                Rank = 0,
                Admin = false,
                NameChosen = false,
                FirstDeath = true,
                GuildId = 0,
                GuildRank = 0,
                VaultCount = newAccounts.VaultCount,
                MaxCharSlot = newAccounts.MaxCharSlot,
                RegTime = DateTime.Now,
                Guest = isGuest,
                Fame = newAccounts.Fame,
                StoredPotions = new int[8],
                TotalFame = newAccounts.Fame,
                Credits = newAccounts.Credits,
                TotalCredits = newAccounts.Credits,
                PassResetToken = "",
                LastSeen = (int)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalSeconds,
                FuelContributed = 0
            };

            acc.FlushAsync();

            var login = new DbLoginInfo(_db, uuid);
            login.AccountId = acc.AccountId;
            login.HashedPassword = GetHashedPassword(password);
            login.Flush();

            var stats = new DbClassStats(acc);

            if (newAccounts.ClassesUnlocked)
                foreach (var @class in _resources.GameData.Classes.Keys)
                    stats.Unlock(@class);

            stats.FlushAsync();

            return DbRegisterStatus.OK;
        }

        public void ReleaseLock(DbAccount acc) => ReleaseLock(acc.AccountId, acc.LockToken);

        public void ReleaseLock(int accountId, string lockToken)
        {
            var tran = _db.CreateTransaction();
            var aKey = $"lock:{accountId}";

            tran.AddCondition(Condition.StringEqual(aKey, lockToken));
            tran.KeyDeleteAsync(aKey);
            tran.ExecuteAsync(CommandFlags.FireAndForget);
        }

        public void ReleaseLock(string key, string token)
        {
            var tran = _db.CreateTransaction();
            tran.AddCondition(Condition.StringEqual(key, token));
            tran.KeyDeleteAsync(key);
            tran.Execute();
        }

        public void ReloadAccount(DbAccount acc)
        {
            acc.FlushAsync();
            acc.Reload();
        }

        public bool RemoveFromGuild(DbAccount acc)
        {
            var guild = GetGuild(acc.GuildId);

            if (guild == null)
                return false;

            List<int> members;
            using (TimedLock.Lock(guild.MemberLock))
            {
                members = guild.Members.ToList();
                if (members.Contains(acc.AccountId))
                {
                    members.Remove(acc.AccountId);
                    guild.Members = members.ToArray();
                    guild.FlushAsync();
                }
            }

            // remove guild name from guilds if there are no members
            if (members.Count <= 0)
                _db.HashDeleteAsync("guilds", guild.Name.ToUpperInvariant(), CommandFlags.FireAndForget);

            acc.GuildId = 0;
            acc.GuildRank = 0;
            acc.GuildFame = 0;
            acc.FlushAsync();

            return true;
        }

        public bool RemoveGift(DbAccount acc, ushort item, ITransaction transaction = null)
        {
            acc.Reload("gifts");

            var gList = acc.Gifts.ToList();
            gList.Remove(item);

            var giftBytes = GetGiftBytes(gList.ToArray());

            return SetGifts(acc, giftBytes, transaction);
        }

        public bool RemoveParty(DbAccount leader, HashSet<DbAccount> members, int partyId)
        {
            var trans = _db.CreateTransaction();

            leader.PartyId = 0;
            leader.FlushAsync();
            leader.Reload("partyId");

            foreach (var member in members)
            {
                member.PartyId = 0;
                member.FlushAsync();
                member.Reload("partyId");
            };

            trans.HashDeleteAsync("party", partyId);
            trans.Execute();

            return true;
        }

        public bool RenameIGN(DbAccount acc, string newName, string lockToken)
        {
            var trans = _db.CreateTransaction();
            trans.AddCondition(Condition.StringEqual(NAME_LOCK, lockToken));
            trans.HashDeleteAsync("names", acc.Name.ToUpperInvariant());
            trans.HashSetAsync("names", newName.ToUpperInvariant(), acc.AccountId.ToString());

            if (!trans.Execute())
                return false;

            acc.Name = newName;
            acc.NameChosen = true;
            acc.FlushAsync();

            return true;
        }

        public bool RenameUUID(DbAccount acc, string newUuid, string lockToken)
        {
            var p = _db.HashGet("logins", acc.UUID.ToUpperInvariant());
            var trans = _db.CreateTransaction();
            trans.AddCondition(Condition.StringEqual(REG_LOCK, lockToken));
            trans.AddCondition(Condition.HashNotExists("logins", newUuid.ToUpperInvariant()));
            trans.HashDeleteAsync("logins", acc.UUID.ToUpperInvariant());
            trans.HashSetAsync("logins", newUuid.ToUpperInvariant(), p);

            if (!trans.Execute())
                return false;

            acc.UUID = newUuid;
            acc.FlushAsync();

            return true;
        }

        public bool RenewLock(DbAccount acc) => RenewLockTransaction(acc).Execute();

        /// <summary>As RenewLock, without waiting for Redis (the world servers renew every second).</summary>
        public Task<bool> RenewLockAsync(DbAccount acc) => RenewLockTransaction(acc).ExecuteAsync();

        private ITransaction RenewLockTransaction(DbAccount acc)
        {
            var tran = _db.CreateTransaction();
            var aKey = $"lock:{acc.AccountId}";
            tran.AddCondition(Condition.StringEqual(aKey, acc.LockToken));
            tran.KeyExpireAsync(aKey, TimeSpan.FromSeconds(_lockTTL));
            return tran;
        }

        public int ResolveId(string ign)
        {
            var val = (string)_db.HashGet("names", ign.ToUpperInvariant());
            if (val == null)
                return 0;
            return int.Parse(val);
        }

        public string ResolveIgn(int? accId) => _db.HashGet("account." + accId, "name");

        public bool SaveCharacter(DbAccount acc, DbChar character, DbClassStats stats, bool lockAcc)
        {
            var trans = _db.CreateTransaction();
            if (lockAcc)
                trans.AddCondition(Condition.StringEqual($"lock:{acc.AccountId}", acc.LockToken));
            character.FlushAsync(trans);
            stats.Update(character);
            stats.FlushAsync(trans);
            return trans.Execute();
        }

        public bool ReviveCharacter(DbAccount acc, DbChar character) =>
            CharacterRevival.TryRevive(_db, acc, character, acc?.LockToken);

        public int ForgetRevivedDeaths() => CharacterRevival.ForgetRevived(_db);

        public bool SetGuildBoard(DbGuild guild, string text)
        {
            if (guild.IsNull)
                return false;

            guild.Board = text;
            guild.FlushAsync();

            return true;
        }

        public bool SwapGift(DbAccount acc, ushort oldItem, ushort newItem, ITransaction transaction = null)
        {
            acc.Reload("gifts");

            var gList = acc.Gifts.ToList();
            gList.Remove(oldItem);
            gList.Add(newItem);

            var giftBytes = GetGiftBytes(gList.ToArray());

            return SetGifts(acc, giftBytes, transaction);
        }

        public bool UnBan(int accId)
        {
            var acc = new DbAccount(_db, accId);

            if (acc.Banned)
            {
                acc.Banned = false;
                acc.FlushAsync();
                return true;
            }

            return false;
        }

        public bool UnBanIp(string ip)
        {
            var abi = new DbIpInfo(_db, ip);

            if (!abi.IsNull && abi.Banned)
            {
                abi.Banned = false;
                abi.Flush();
                return true;
            }

            return false;
        }

        public void UnlockClass(DbAccount acc, ushort type)
        {
            var cs = ReadClassStats(acc);
            cs.Unlock(type);
            cs.FlushAsync();
        }

        public bool UnnameIGN(DbAccount acc, string lockToken)
        {
            var trans = _db.CreateTransaction();
            trans.AddCondition(Condition.StringEqual(NAME_LOCK, lockToken));
            trans.HashDeleteAsync("names", acc.Name.ToUpperInvariant());

            if (!trans.Execute())
                return false;

            acc.Name = GuestNames[acc.AccountId % GuestNames.Length];
            acc.NameChosen = false;
            acc.FlushAsync();

            return true;
        }

        public void UpdateAllCurrency()
        {
            var lastGuildId = (int)_db.StringGet("nextGuildId");

            for (var i = 1; i <= lastGuildId; i++)
                _db.HashSet($"guild.{i}", "guildCurrency", 0);
        }

        public void UpdateAllGuildPoints()
        {
            var lastGuildId = (int)_db.StringGet("nextGuildId");

            for (var i = 1; i <= lastGuildId; i++)
                _db.HashSet($"guild.{i}", "guildPoints", 0);
        }

        public void UpdateAllPlayer()
        {
            var lastaccid = (int)_db.StringGet("nextAccId");

            for (var i = 1; i <= lastaccid; i++)
                _db.HashSet($"account.{i}", "enemyKilled", 0);
        }

        public Task UpdateCredit(DbAccount acc, int amount, ITransaction transaction = null, string source = "other")
        {
            var trans = transaction ?? _db.CreateTransaction();
            AdminAnalytics.RecordCurrency(trans, acc.AccountId, CurrencyType.Gold, amount, source);

            if (amount > 0)
                trans.HashIncrementAsync(acc.Key, "totalCredits", amount).ContinueWith(t =>
                {
                    if (!t.IsCanceled)
                        acc.StoredTotalCredits((int)t.Result);
                });

            var task = trans.HashIncrementAsync(acc.Key, "credits", amount).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                    acc.StoredCredits((int)t.Result);
            });

            if (transaction == null)
                trans.Execute();

            return task;
        }

        public void UpdateCurrency(int accountId, int amount, CurrencyType currency, ITransaction transaction = null)
        {
            var trans = transaction ?? _db.CreateTransaction();
            var key = $"account.{accountId}";
            var fields = CurrencyKey[currency];

            if (currency == CurrencyType.GuildFame)
            {
                var guildId = (int)_db.HashGet(key, "guildId");

                if (guildId <= 0)
                    return;

                key = $"guild.{guildId}";
            }
            else
                AdminAnalytics.RecordCurrency(trans, accountId, currency, amount, "other");

            if (amount > 0)
                trans.HashIncrementAsync(key, fields[0], amount);

            trans.HashIncrementAsync(key, fields[1], amount);

            if (transaction == null)
                trans.Execute();
        }

        public Task UpdateCurrency(DbAccount acc, int amount, CurrencyType currency, ITransaction transaction = null, string source = "other")
        {
            var trans = transaction ?? _db.CreateTransaction();
            var key = acc.Key;
            var fields = CurrencyKey[currency];

            acc.Reload("fame");
            acc.Reload("totalFame");

            if (currency == CurrencyType.GuildFame)
            {
                var guildId = (int)_db.HashGet(key, "guildId");

                if (guildId <= 0)
                    return Task.FromResult(false);

                key = $"guild.{guildId}";
            }
            else
                AdminAnalytics.RecordCurrency(trans, acc.AccountId, currency, amount, source);

            // validate acc value before setting - TODO check guild fame
            var currentAmount = GetCurrencyAmount(acc, currency);

            if (currentAmount != null)
                trans.AddCondition(Condition.HashEqual(acc.Key, fields[1], currentAmount.Value));

            if (amount > 0)
                trans.HashIncrementAsync(key, fields[0], amount).ContinueWith(t =>
                {
                    if (!t.IsCanceled)
                        UpdateAccountCurrency(acc, currency, (int)t.Result, true);
                });

            var task = trans.HashIncrementAsync(key, fields[1], amount).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                    UpdateAccountCurrency(acc, currency, (int)t.Result);
            });

            if (transaction == null)
                trans.Execute();

            return task;
        }

        public Task UpdateFame(DbAccount acc, int amount, ITransaction transaction = null, string source = "other")
        {
            var trans = transaction ?? _db.CreateTransaction();

            acc.Reload("fame");
            acc.Reload("totalFame");
            AdminAnalytics.RecordCurrency(trans, acc.AccountId, CurrencyType.Fame, amount, source);

            if (amount > 0)
                trans.HashIncrementAsync(acc.Key, "totalFame", amount).ContinueWith(t =>
                {
                    if (!t.IsCanceled)
                        acc.StoredTotalFame((int)t.Result);
                });

            var task = trans.HashIncrementAsync(acc.Key, "fame", amount).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                    acc.StoredFame((int)t.Result);
            });

            if (transaction == null)
                trans.Execute();

            return task;
        }

        public Task UpdateGuildFame(DbGuild guild, int amount, ITransaction transaction = null)
        {
            var guildKey = $"guild.{guild.Id}";

            var trans = transaction ?? _db.CreateTransaction();

            if (amount > 0)
                trans.HashIncrementAsync(guildKey, "totalFame", amount).ContinueWith(t =>
                {
                    if (!t.IsCanceled)
                        guild.TotalFame = (int)t.Result;
                });

            var task = trans.HashIncrementAsync(guildKey, "fame", amount).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                    guild.Fame = (int)t.Result;
            });

            if (transaction == null)
                trans.Execute();

            return task;
        }

        /// <summary>Checks a login: the password, or a sign-in token kept in its place (LoginTokens).</summary>
        public DbLoginStatus Verify(string uuid, string password, out DbAccount acc) => Verify(uuid, password, true, out acc);

        /// <param name="allowToken">Whether a sign-in token does for the password: not to change the password or make a token.</param>
        public DbLoginStatus Verify(string uuid, string password, bool allowToken, out DbAccount acc)
        {
            acc = null;
            if (string.IsNullOrWhiteSpace(uuid))
            {
                Log.Warn("Sign-in without an email or guest id");
                return DbLoginStatus.InvalidCredentials;
            }

            //check login
            var info = new DbLoginInfo(_db, uuid);

            if (info.IsNull)
                return DbLoginStatus.AccountNotExists;

            // Too many wrong passwords lately: refuse without checking, so guessing is slow.
            var failKey = LOGIN_FAILS_PREFIX + uuid.ToUpperInvariant();
            if ((int?)_db.StringGet(failKey) >= MAX_LOGIN_FAILS)
                return DbLoginStatus.TooManyAttempts;

            // A token is quick to check (one hash, one lookup) and passwords slow by design, so the
            // world server's Hellos from a remembered login cost next to nothing. A password that
            // happens to look like a token is still checked as a password.
            var outdated = false;
            var byToken = allowToken && LoginTokens.Check(_db, info.AccountId, password, DateTime.UtcNow);
            if (!byToken && !CheckPassword(password ?? "", info.HashedPassword, out outdated))
            {
                var fails = _db.StringIncrement(failKey);
                if (fails == 1)
                    _db.KeyExpire(failKey, LoginFailWindow);
                if (fails == MAX_LOGIN_FAILS)
                    Log.Warn($"Sign-in for account {info.AccountId} blocked for {LoginFailWindow.TotalMinutes} minutes after {fails} wrong passwords");
                return DbLoginStatus.InvalidCredentials;
            }

            _db.KeyDelete(failKey, CommandFlags.FireAndForget);

            // Stored in the old unsalted MD5 form: store it the new way now we know the password.
            if (outdated)
            {
                info.HashedPassword = GetHashedPassword(password);
                info.Flush();
            }

            acc = new DbAccount(_db, info.AccountId);

            // make sure account has all classes if they are supposed to
            var stats = new DbClassStats(acc);

            if (_resources.Settings.NewAccounts.ClassesUnlocked)
                foreach (var @class in _resources.GameData.Classes.Keys)
                    stats.Unlock(@class);

            stats.FlushAsync();

            return DbLoginStatus.OK;
        }

        protected int? GetCurrencyAmount(DbAccount acc, CurrencyType currency)
        {
            switch (currency)
            {
                case CurrencyType.Gold:
                    return acc.Credits;

                case CurrencyType.Fame:
                    return acc.Fame;

                default:
                    return null;
            }
        }

        public byte[] GetGiftBytes(Array gifts)
        {
            if (gifts.Length <= 0)
                return null;

            var buff = new byte[gifts.Length * 2];

            Buffer.BlockCopy(gifts, 0, buff, 0, buff.Length);

            return buff;
        }

        protected ushort[] InitInventory(ushort[] givenItems)
        {
            var inv = Utils.ResizeArray(givenItems, 28);
            for (var i = givenItems.Length; i < inv.Length; i++)
                inv[i] = 0xffff;
            return inv;
        }

        protected bool SetGifts(DbAccount acc, byte[] giftBytes, ITransaction transaction = null)
        {
            var currentGiftBytes = GetGiftBytes(acc.Gifts.ToArray());
            var t = transaction ?? _db.CreateTransaction();
            t.AddCondition(Condition.HashEqual(acc.Key, "gifts", currentGiftBytes));
            t.HashSetAsync(acc.Key, "gifts", giftBytes);

            return transaction == null && t.Execute();
        }

        protected void UpdateAccountCurrency(DbAccount acc, CurrencyType type, int value, bool total = false)
        {
            switch (type)
            {
                case CurrencyType.Gold:
                    if (total)
                        acc.StoredTotalCredits(value);
                    else
                        acc.StoredCredits(value);
                    break;

                case CurrencyType.Fame:
                    if (total)
                        acc.StoredTotalFame(value);
                    else
                        acc.StoredFame(value);
                    break;
            }
        }

        protected void UpdatePlayerGuildFame(DbAccount acc, int amount) => acc.GuildFame = (int)_db.HashIncrement(acc.Key, "guildFame", amount);

        // Wrong passwords allowed for one account within LoginFailWindow, from anywhere (account
        // and world servers count together, in Redis), before sign-in is refused for the rest of it.
        private const string LOGIN_FAILS_PREFIX = "loginFails.";

        /// <summary>Forgets the wrong passwords counted against a login (after its password was reset).</summary>
        public void ClearLoginFails(string uuid) => _db.KeyDelete(LOGIN_FAILS_PREFIX + uuid.ToUpperInvariant());

        private const int MAX_LOGIN_FAILS = 10;
        private static readonly TimeSpan LoginFailWindow = TimeSpan.FromMinutes(15);

        // Passwords are stored as "pbkdf2$<iterations>$<salt>$<hash>" (PBKDF2-SHA256, base64). The
        // account and world servers check the password on every request, so the iteration count
        // keeps one check to a few tens of milliseconds.
        private const string HASH_PREFIX = "pbkdf2$";
        private const int HASH_ITERATIONS = 100_000;
        private const int SALT_BYTES = 16;
        private const int HASH_BYTES = 32;

        public static string GetHashedPassword(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SALT_BYTES);
            var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, HASH_ITERATIONS, HashAlgorithmName.SHA256, HASH_BYTES);
            return $"{HASH_PREFIX}{HASH_ITERATIONS}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Whether the password matches the stored hash. <paramref name="outdated"/> says it matched
        /// a hash in the old form (or with fewer iterations), which should be replaced.
        /// </summary>
        public static bool CheckPassword(string password, string stored, out bool outdated)
        {
            outdated = false;
            if (string.IsNullOrEmpty(stored))
                return false;

            if (!stored.StartsWith(HASH_PREFIX))
            {
                var legacy = Encoding.ASCII.GetBytes(GetLegacyHashedPassword(password));
                var match = CryptographicOperations.FixedTimeEquals(legacy, Encoding.ASCII.GetBytes(stored));
                outdated = match;
                return match;
            }

            var parts = stored.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations) || iterations <= 0)
                return false;
            byte[] salt, expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            var ok = CryptographicOperations.FixedTimeEquals(actual, expected);
            outdated = ok && iterations < HASH_ITERATIONS;
            return ok;
        }

        // The upstream form: MD5 of the password, then MD5 of its first half, unsalted. Only read
        // now, for accounts that haven't signed in since the change.
        private static string GetLegacyHashedPassword(string password)
        {
            var sb = new StringBuilder();
            using (var md5 = MD5.Create())
            {
                var computedBuffer = md5.ComputeHash(Encoding.UTF8.GetBytes(password));
                for (var i = 0; i < computedBuffer.Length; i++)
                    _ = sb.Append(computedBuffer[i].ToString("X2"));

                var salt = password.Substring(0, password.Length / 2);
                var buffer = md5.ComputeHash(Encoding.UTF8.GetBytes(salt));
                for (var i = 0; i < computedBuffer.Length; i++)
                    _ = sb.Append(buffer[i].ToString("X2"));
            }
            return sb.ToString();
        }
    }
}
