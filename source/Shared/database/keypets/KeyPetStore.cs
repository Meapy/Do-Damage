using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Shared.database.account;
using Shared.database.character.inventory;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;

namespace Shared.database.keypets
{
    // The two halves of the Key & Pet Storage, each with a limit and upgrades of its own.
    public enum KeyPetKind
    {
        Key = 0,
        Pet = 1
    }

    // The Key & Pet Storage's Redis side: the dungeon keys and pet stones an account keeps apart from
    // its vault, so many of each kind (1, and 1 more with each upgrade: UnlockPrices).
    //
    //   keyPets.<acc>   hash: item type -> JSON list of its copies' ItemData, null for a plain one.
    //                   A pet stone keeps its pet's food, sizes and tuning this way.
    //   account.<acc>   keyStorageLevel, petStorageLevel (upgrades bought) and keyStorageFame,
    //                   petStorageFame (those bought with fame, which its price goes by)
    //
    // Every move is one script that writes the character's inventory with the storage, as the
    // Marketplace's do, on the condition that this world server still holds the account's lock and
    // that the storage is as it was read: an item is never in both, nor in neither.
    public sealed class KeyPetStore
    {
        public static string Key(int accountId) => "keyPets." + accountId;

        public enum Result
        {
            Ok = 1,
            NotOwner = -1,      // this server no longer holds the account (signed in elsewhere)
            Changed = -2,       // the storage or its upgrades aren't as they were read
            NotEnough = -3      // fame or gold
        }

        private readonly IDatabase _db;

        public KeyPetStore(IDatabase db) => _db = db;

        // Which half this item goes in, or null for one that isn't kept here: a key opens a dungeon
        // or unlocks the way to one (the Vial of Pure Darkness, Oryx's incantations and runes: every
        // ChangeObject item), a pet stone gives a pet. Only ones used up when used (not the staff's permanent keys), nor
        // ones that become another (the piles of snowballs).
        public static KeyPetKind? KindOf(Item item)
        {
            if (item == null || !item.Consumable || item.SuccessorId != null || item.Quantity > 0)
                return null;
            foreach (var e in item.ActivateEffects)
                switch (e.Effect)
                {
                    case ActivateEffects.PermaPet:
                        return KeyPetKind.Pet;
                    case ActivateEffects.CreatePortal:
                    case ActivateEffects.MysteryPortal:
                    case ActivateEffects.ChangeObject:
                        return KeyPetKind.Key;
                }
            return null;
        }

        private static readonly LuaScript MoveScript = LuaScript.Prepare(@"
if redis.call('GET', @lockKey) ~= @token then return -1 end
local cur = redis.call('HGET', @storeKey, @type)
if cur == false then cur = '' end
if cur ~= @expect then return -2 end
if @copies == '' then redis.call('HDEL', @storeKey, @type) else redis.call('HSET', @storeKey, @type, @copies) end
redis.call('HSET', @charKey, 'items', @items)
redis.call('HSET', @charKey, 'datas', @datas)
return 1
");

        // An upgrade: the fame or gold goes and the level rises together, if the account still has
        // the level and the upgrades bought with fame that it was priced for.
        private static readonly LuaScript UpgradeScript = LuaScript.Prepare(@"
local function num(f) return tonumber(redis.call('HGET', @accKey, f) or '0') or 0 end
if num(@levelField) ~= tonumber(@level) or num(@fameField) ~= tonumber(@bought) then return {-2, num(@currency)} end
local price = tonumber(@price)
if num(@currency) < price then return {-3, num(@currency)} end
local left = redis.call('HINCRBY', @accKey, @currency, -price)
redis.call('HINCRBY', @accKey, @levelField, 1)
if @currency == 'fame' then redis.call('HINCRBY', @accKey, @fameField, 1) end
-- an admin's (the admin flag or rank 6) isn't in the analytics
if not (((redis.call('HGET', @accKey, 'admin') or ''):byte(1) or 0) ~= 0 or num('rank') >= 6) then
  redis.call('HINCRBY', @analyticsGlobalKey, @analyticsField, price)
  redis.call('HINCRBY', @analyticsAccountKey, @analyticsField, price)
  redis.call('EXPIRE', @analyticsGlobalKey, @analyticsTtl)
  redis.call('EXPIRE', @analyticsAccountKey, @analyticsTtl)
end
return {1, left}
");

        // The copies of one item kept, and the field as Redis holds it (to write it back only if it
        // hasn't changed).
        public sealed class Copies
        {
            public ushort Type;
            public List<ItemData> Datas = new List<ItemData>();
            internal string Raw = "";
        }

        private static Copies Parse(ushort type, RedisValue raw) => new Copies
        {
            Type = type,
            Raw = raw.IsNull ? "" : (string)raw,
            Datas = raw.IsNullOrEmpty ? new List<ItemData>() : JsonConvert.DeserializeObject<List<ItemData>>(raw) ?? new List<ItemData>()
        };

        public Copies Read(int accountId, ushort type) => Parse(type, _db.HashGet(Key(accountId), (int)type));

        // Everything kept, by item type.
        public List<Copies> All(int accountId) =>
            _db.HashGetAll(Key(accountId)).Select(e => Parse((ushort)(int)e.Name, e.Value)).OrderBy(c => c.Type).ToList();

        // Writes these copies in place of `was`, with the character's items (with or without the one
        // that moved).
        public Result Move(MarketStore.Owner owner, Copies was, List<ItemData> copies, ushort[] items, ItemData[] datas)
        {
            var (bytes, json) = MarketStore.CharacterFields(items, datas);
            return (Result)(int)_db.ScriptEvaluate(MoveScript, new
            {
                lockKey = (RedisKey)$"lock:{owner.AccountId}",
                charKey = (RedisKey)owner.CharKey,
                storeKey = (RedisKey)Key(owner.AccountId),
                token = owner.LockToken,
                type = (int)was.Type,
                expect = was.Raw,
                copies = copies.Count == 0 ? "" : JsonConvert.SerializeObject(copies),
                items = bytes,
                datas = json
            });
        }

        // Buys an upgrade of this half at `price`, for an account with `level` of them, `bought` of
        // those with fame. Returns the fame or gold left (or had, when it fails).
        public (Result Result, int Left) Upgrade(int accountId, KeyPetKind kind, int level, int bought, int price, bool gold)
        {
            var now = DateTime.UtcNow;
            var r = (RedisResult[])_db.ScriptEvaluate(UpgradeScript, new
            {
                accKey = (RedisKey)$"account.{accountId}",
                analyticsGlobalKey = (RedisKey)AdminAnalytics.EconomyKey(now),
                analyticsAccountKey = (RedisKey)AdminAnalytics.AccountEconomyKey(accountId, now),
                analyticsTtl = (int)AdminAnalytics.Retention.TotalSeconds,
                analyticsField = (gold ? "gold" : "fame") + ".spent.keypetstorage",
                levelField = DbAccount.StorageLevelField(kind),
                fameField = DbAccount.StorageFameField(kind),
                currency = gold ? "credits" : "fame",
                level,
                bought,
                price
            });
            return ((Result)(int)r[0], (int)r[1]);
        }
    }
}
