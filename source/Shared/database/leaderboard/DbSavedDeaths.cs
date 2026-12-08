using Newtonsoft.Json;
using StackExchange.Redis;
using System;
using System.Linq;

namespace Shared.database.leaderboard
{
    /// A death that didn't happen: a character that took a killing blow while wearing what saves
    /// it (an amulet that resurrects, a ring with Guardian Angel) and was carried to the Nexus,
    /// alive, as the Legends screen's Deaths Saved lists it. Its replay is kept as a death's is
    /// (DeathReplays.SaveSaved), by <see cref="Id"/>, as the character may be saved again.
    public class DbSavedDeath
    {
        /// The save's own number (`deaths:saved:next`), naming its replay.
        public long Id { get; set; }
        public int AccountId { get; set; }
        public int CharId { get; set; }
        public string Name { get; set; }
        public ushort ObjectType { get; set; }
        public int Skin { get; set; }
        public int Tex1 { get; set; }
        public int Tex2 { get; set; }
        public int Level { get; set; }
        /// The character's fame then, and its stats maxed (of 8).
        public int Fame { get; set; }
        public int Maxed { get; set; }
        /// What would have killed it, and where.
        public string Killer { get; set; }
        public string World { get; set; }
        /// What saved it: the item's type and name, and whether it was the ring's Guardian Angel.
        public ushort SaverType { get; set; }
        public string Saver { get; set; }
        public bool Angel { get; set; }
        /// The blow that would have killed it: its damage after defense, the health it met, and
        /// the character's most health (0 when no hit was seen, as a curse's).
        public int Blow { get; set; }
        public int HpBefore { get; set; }
        public int MaxHp { get; set; }
        /// Whether a replay was kept.
        public bool HasReplay { get; set; }
        /// Unix time.
        public int Time { get; set; }
    }

    /// The server's latest saves, newest first, in the capped list `deaths:saved` (JSON entries),
    /// with how many there have been ever (`deaths:saved:next`, less the admins' taken off since,
    /// `deaths:saved:hidden`). Admins' saves aren't recorded (Player.RecordSave), as their deaths
    /// stay off the Legends; any from before are taken off the list when it's read.
    public static class DbSavedDeaths
    {
        private const string Key = "deaths:saved";
        private const string NextKey = "deaths:saved:next";
        private const string HiddenKey = "deaths:saved:hidden";

        /// How many the list keeps; the client shows them all.
        public const int Max = 30;

        /// A new save's number.
        public static long NextId(IDatabase db) => db.StringIncrement(NextKey);

        /// How many saves there have been (not counting admins').
        public static long Count(IDatabase db)
        {
            var v = db.StringGet(NextKey);
            var hidden = db.StringGet(HiddenKey);
            return Math.Max(0, (v.IsNullOrEmpty ? 0 : (long)v) - (hidden.IsNullOrEmpty ? 0 : (long)hidden));
        }

        public static void Insert(IDatabase db, DbSavedDeath save)
        {
            var trans = db.CreateTransaction();
            trans.ListLeftPushAsync(Key, JsonConvert.SerializeObject(save), When.Always, CommandFlags.FireAndForget);
            trans.ListTrimAsync(Key, 0, Max - 1, CommandFlags.FireAndForget);
            trans.ExecuteAsync(CommandFlags.FireAndForget);
        }

        public static DbSavedDeath[] Get(IDatabase db, int count)
        {
            var entries = db.ListRange(Key, 0, Max - 1)
                .Select(e =>
                {
                    try { return (Raw: e, Save: JsonConvert.DeserializeObject<DbSavedDeath>(e)); }
                    catch (JsonException) { return (Raw: e, Save: null); }
                })
                .Where(e => e.Save != null)
                .ToArray();
            // an admin's save from before they were left out: off the list, and out of the count
            var admins = AdminAnalytics.AdminsAmong(db, entries.Select(e => e.Save.AccountId));
            foreach (var e in entries.Where(e => admins.Contains(e.Save.AccountId)))
                if (db.ListRemove(Key, e.Raw, 1) > 0)
                    db.StringIncrement(HiddenKey);
            return entries.Where(e => !admins.Contains(e.Save.AccountId))
                .Take(Math.Clamp(count, 1, Max))
                .Select(e => e.Save)
                .ToArray();
        }
    }
}
