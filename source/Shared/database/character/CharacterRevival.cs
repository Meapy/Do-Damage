using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.account;
using Shared.database.character.inventory;
using Shared.database.leaderboard;
using Shared.database.market;
using Shared.resources;
using StackExchange.Redis;

namespace Shared.database.character
{
    /// <summary>What a revival took back: fame off the account, and the types of the items the death gave back and of its spin's prize.</summary>
    public sealed record RevivalTaken(int Fame, ushort[] Items)
    {
        public static readonly RevivalTaken Nothing = new(0, Array.Empty<ushort>());
    }

    /// <summary>
    /// Brings a dead character back to its account's living ones. Its death goes from the graveyard
    /// (<c>dead.&lt;account&gt;</c>) and the Legends: every board and Recent Deaths, which the
    /// Scrying Glass's Replays tab lists too. The death's own record (<see cref="DbDeath"/>) and
    /// its replay stay in Redis, listed nowhere. The first revival leaves the account the fame the
    /// death paid and the items it gave back; every later one takes both back, and
    /// the death spin's prize while it's still in the Gift Chest.
    /// </summary>
    public static class CharacterRevival
    {
        /// <summary>The source of the fame a revival takes back (<see cref="AdminAnalytics"/>).</summary>
        public const string FameSource = "revival";

        /// <summary>The fame reviving this dead character takes back: its last death's, but for its first revival.</summary>
        public static int FameOwed(DbChar character) => character.Revivals > 0 ? Math.Max(0, character.FinalFame) : 0;

        /// <summary>The items reviving this dead character takes back, by type: those its last death gave back, but for its first revival.</summary>
        public static ushort[] ItemsOwed(DbChar character) =>
            character.Revivals > 0 ? new DbDeath(character.Account, character.CharId).KeptTypes : Array.Empty<ushort>();

        /// <summary>The death spin's prize reviving this dead character takes back if the Gift Chest still has it (0 none).</summary>
        public static ushort PrizeOwed(DbChar character) =>
            character.Revivals > 0 ? (ushort)new DbDeath(character.Account, character.CharId).SpinPrize : (ushort)0;

        public static bool TryRevive(IDatabase db, DbAccount account, DbChar character, string lockToken) =>
            TryRevive(db, account, character, lockToken, out _);

        /// <param name="taken">What was taken back. Less fame than owed when the account has spent it, as fame doesn't go below 0.</param>
        public static bool TryRevive(IDatabase db, DbAccount account, DbChar character, string lockToken, out RevivalTaken taken)
        {
            taken = RevivalTaken.Nothing;
            if (db == null || account == null || account.IsNull || character == null || character.IsNull ||
                character.Account.AccountId != account.AccountId || !character.Dead || string.IsNullOrEmpty(lockToken))
                return false;

            var charId = BitConverter.GetBytes(character.CharId);
            var aliveKey = "alive." + account.AccountId;
            if (db.SetContains(aliveKey, charId))
                return false;

            var owed = FameOwed(character);
            var again = character.Revivals > 0;
            var stats = character.Stats;
            character.Dead = false;
            character.Revivals++;
            character.Health = Math.Max(1, stats != null && stats.Length > 0 ? stats[0] : 1);
            character.MP = Math.Max(0, stats != null && stats.Length > 1 ? stats[1] : 0);

            var transaction = db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual($"lock:{account.AccountId}", lockToken));
            var items = again ? TakeItems(db, transaction, account, character) : Array.Empty<ushort>();
            character.FlushAsync(transaction);
            transaction.SetAddAsync(aliveKey, charId);
            transaction.ListRemoveAsync("dead." + account.AccountId, charId);
            ForgetDeath(db, transaction, account.AccountId, character.CharId);
            var fame = owed > 0 ? TakeFame(db, transaction, account, owed) : 0;
            if (!transaction.Execute())
                return false;
            taken = new RevivalTaken(fame, items);
            return true;
        }

        // The items the death gave back, each from where it was put: its own entry in the Marketplace box, or
        // the Gift Chest. The character still has the ones it died with, so when a copy has left there (kept,
        // used, sold), the character's goes instead. The spin's prize was never the character's: it goes only
        // while it's in the Gift Chest.
        private static ushort[] TakeItems(IDatabase db, ITransaction transaction, DbAccount account, DbChar character)
        {
            var death = new DbDeath(account, character.CharId);
            var plain = death.KeptTypes.ToList();
            if (plain.Count == 0 && death.SpinPrize == 0)
                return Array.Empty<ushort>();

            var taken = new List<ushort>();
            var items = character.Items ?? Array.Empty<ushort>();
            var datas = character.Datas ?? Array.Empty<ItemData>();
            void OffCharacter(ushort type, bool own)
            {
                // the last such slot: what's worn goes after what's carried
                var slot = items.Length - 1;
                while (slot >= 0 && (items[slot] != type || (slot < datas.Length && datas[slot]?.HasOwn == true) != own))
                    slot--;
                if (slot < 0)
                    return;
                items[slot] = 0xffff;
                if (slot < datas.Length)
                    datas[slot] = null;
                taken.Add(type);
            }

            var box = new MarketStore(db).Box(account.AccountId);
            foreach (var (type, boxId) in death.KeptBoxIds)
            {
                plain.Remove(type);
                if (box.FirstOrDefault(e => e.Item.BoxId == boxId).Raw is { } entry)
                {
                    transaction.ListRemoveAsync(MarketStore.BoxKey(account.AccountId), entry);
                    taken.Add(type);
                }
                else
                    OffCharacter(type, true);
            }

            var had = db.HashGet(account.Key, "gifts");
            var gifts = ((byte[])had ?? Array.Empty<byte>()).Chunk(2).Select(b => BitConverter.ToUInt16(b)).ToList();
            var fromGifts = 0;
            foreach (var type in plain)
                if (gifts.Remove(type))
                {
                    fromGifts++;
                    taken.Add(type);
                }
                else
                    OffCharacter(type, false);
            var prize = (ushort)death.SpinPrize;
            if (prize != 0 && gifts.Remove(prize))
            {
                fromGifts++;
                taken.Add(prize);
            }
            if (fromGifts > 0)
            {
                transaction.AddCondition(Condition.HashEqual(account.Key, "gifts", had));
                if (gifts.Count == 0)
                    transaction.HashDeleteAsync(account.Key, "gifts");
                else
                    transaction.HashSetAsync(account.Key, "gifts", gifts.SelectMany(BitConverter.GetBytes).ToArray());
            }

            if (character.Items != null)
                character.Items = items;
            if (character.Datas != null)
                character.Datas = datas;
            return taken.ToArray();
        }

        // Off the fame to spend and the lifetime total, neither below 0: refused if either changes meanwhile.
        private static int TakeFame(IDatabase db, ITransaction transaction, DbAccount account, int owed)
        {
            int Take(string field)
            {
                var had = db.HashGet(account.Key, field);
                transaction.AddCondition(had.IsNull ? Condition.HashNotExists(account.Key, field) : Condition.HashEqual(account.Key, field, had));
                var take = Math.Min(owed, Math.Max(0, (int)had));
                if (take > 0)
                    transaction.HashDecrementAsync(account.Key, field, take);
                return take;
            }

            Take("totalFame");
            var taken = Take("fame");
            AdminAnalytics.RecordCurrency(transaction, account.AccountId, CurrencyType.Fame, -taken, FameSource);
            return taken;
        }

        /// <summary>
        /// Takes characters revived before revivals did it themselves (2.7.10) off the Legends: those
        /// listed there that are among their account's living. Returns how many there were.
        /// </summary>
        public static int ForgetRevived(IDatabase db)
        {
            var revived = DbLegend.All(db).Select(e => (e.AccId, e.ChrId))
                .Concat(DbRecentDeaths.Get(db, DbRecentDeaths.Max).Select(d => (AccId: d.AccountId, ChrId: d.CharId)))
                .Distinct()
                .Where(e => db.SetContains("alive." + e.AccId, BitConverter.GetBytes(e.ChrId)))
                .ToArray();
            foreach (var (accId, chrId) in revived)
            {
                var transaction = db.CreateTransaction();
                // it may be dying again on a world server this very moment
                transaction.AddCondition(Condition.SetContains("alive." + accId, BitConverter.GetBytes(chrId)));
                ForgetDeath(db, transaction, accId, chrId);
                transaction.Execute();
            }
            return revived.Length;
        }

        private static void ForgetDeath(IDatabase db, ITransaction transaction, int accountId, int charId)
        {
            DbLegend.Remove(transaction, accountId, charId);
            DbRecentDeaths.Remove(db, transaction, accountId, charId);
        }
    }
}
