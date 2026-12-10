using System;
using System.Collections.Generic;
using System.Linq;
using StackExchange.Redis;

namespace Shared.database.leaderboard
{
    // The Hard Mode week: the base fame each Hard Mode character earned this week (a sorted set,
    // "<account>.<character>" by fame; the world server adds to it as fame comes, Player.Leveling),
    // and once the week is over its ten most active characters' accounts are paid fame (Rewards),
    // once (the account server's ChampionsService, Pay). The winners are kept for /hardmode.
    public static class DbHardModeWeek
    {
        // the fame paid by place: 1st, 2nd, 3rd...
        public static readonly int[] Rewards = { 100, 75, 75, 50, 50, 40, 30, 20, 10, 10 };

        public static string Key(int week) => $"hardmode:week:{week}";
        public static string PaidKey(int week) => $"hardmode:paid:{week}";
        public static string WinnersKey(int week) => $"hardmode:winners:{week}";

        private static readonly TimeSpan Keep = TimeSpan.FromDays(60);

        public static string Member(int accountId, int charId) => $"{accountId}.{charId}";

        public static (int AccountId, int CharId) Parse(string member)
        {
            var dot = member.IndexOf('.');
            return (int.Parse(member[..dot]), int.Parse(member[(dot + 1)..]));
        }

        public static void Add(IDatabase db, int week, int accountId, int charId, int fame)
        {
            if (fame <= 0)
                return;
            db.SortedSetIncrement(Key(week), Member(accountId, charId), fame, CommandFlags.FireAndForget);
            db.KeyExpire(Key(week), Keep, CommandFlags.FireAndForget);
        }

        // the week's most active, best first: (account, character, fame)
        public static List<(int AccountId, int CharId, long Fame)> Top(IDatabase db, int week, int count = 10) =>
            db.SortedSetRangeByRankWithScores(Key(week), 0, count - 1, Order.Descending)
                .Select(e => { var (a, c) = Parse(e.Element); return (a, c, (long)e.Score); })
                .ToList();

        // a character's place this week (1 for the first) and its fame, or null with none
        public static (long Place, long Fame)? PlaceOf(IDatabase db, int week, int accountId, int charId)
        {
            var member = Member(accountId, charId);
            var rank = db.SortedSetRank(Key(week), member, Order.Descending);
            var score = db.SortedSetScore(Key(week), member);
            return rank is long r && score is double s ? (r + 1, (long)s) : null;
        }

        // The fame for each place of a week's top: (account, character, fame earned, reward).
        public static List<(int AccountId, int CharId, long Fame, int Reward)> Winners(List<(int AccountId, int CharId, long Fame)> top) =>
            top.Take(Rewards.Length).Select((t, i) => (t.AccountId, t.CharId, t.Fame, Rewards[i])).ToList();

        // Pays a finished week's top once (the first caller of many wins): payFame(account, fame)
        // for each, true when paid. Returns who was paid.
        public static List<(int AccountId, int CharId, long Fame, int Reward)> Pay(IDatabase db, int week, Func<int, int, bool> payFame)
        {
            var paid = new List<(int, int, long, int)>();
            if (!db.StringSet(PaidKey(week), DateTime.UtcNow.ToString("o"), Keep, When.NotExists))
                return paid;
            foreach (var w in Winners(Top(db, week, Rewards.Length)))
            {
                if (!payFame(w.AccountId, w.Reward))
                    continue;
                db.ListRightPush(WinnersKey(week), $"{Member(w.AccountId, w.CharId)}:{w.Fame}:{w.Reward}");
                paid.Add(w);
            }
            db.KeyExpire(WinnersKey(week), Keep);
            return paid;
        }

        // Pays with the account's fame (Database.UpdateFame).
        public static List<(int AccountId, int CharId, long Fame, int Reward)> Pay(Database database, int week) =>
            Pay(database.Conn, week, (accountId, fame) =>
            {
                var acc = database.GetAccount(accountId);
                if (acc == null || acc.IsNull)
                    return false;
                database.UpdateFame(acc, fame, source: "hardModeWeek").Wait();
                return true;
            });

        // A paid week's winners, best first: (account, character, fame earned, reward).
        public static List<(int AccountId, int CharId, long Fame, int Reward)> PaidWinners(IDatabase db, int week) =>
            db.ListRange(WinnersKey(week)).Select(v =>
            {
                var parts = v.ToString().Split(':');
                var (a, c) = Parse(parts[0]);
                return (a, c, long.Parse(parts[1]), int.Parse(parts[2]));
            }).ToList();
    }
}
