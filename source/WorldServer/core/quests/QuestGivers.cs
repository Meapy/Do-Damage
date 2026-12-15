using System;
using System.Collections.Generic;
using System.Linq;
using Shared.quests;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.pass;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.quests
{
    // The quest NPCs by the Nexus spawn: the Tinkerer (daily, weekly and monthly quests) and the
    // Chronicler (the daily reward and achievements). The Rust client opens the quest window at
    // their tab when you walk up to them; they greet each player who comes near with what waits
    // for them, at most every GREET_AGAIN seconds. Placed here like the Support Bot (NexusGuide),
    // on their map's marker tiles (Nexus_Tinkerer, Nexus_Chronicler: the market square, in the
    // garden and on the islands), where they walk about the square (NexusVillagers), so they greet
    // from wherever they are. The Herald opens the server's week (DbWeeklyStats) and greets no one;
    // he stands by the Arena Leaderboard's court (Nexus_Herald). The Wayfarer (the Realm Pass)
    // stands a few steps east of the Warcaller, at the north point of the spawn's island, where
    // everyone passes, and greets with the pass. A map without the markers has them where the
    // garden did.
    public sealed class QuestGivers
    {
        private const float GREET_RANGE = 4.5f;
        private const float GREET_AGAIN = 180f;

        // each NPC's marker (or the spot without one) and how far from it he stands
        private static readonly (string Id, string Name, TileRegion Marker, float X, float Y, int Dx, int Dy)[] Npcs =
        {
            ("NG Tinkerer", "#The Tinkerer", TileRegion.Nexus_Tinkerer, 106.5f, 61.5f, 0, 0),
            ("NG Chronicler", "#The Chronicler", TileRegion.Nexus_Chronicler, 114.5f, 61.5f, 0, 0),
            ("The Herald", "#The Herald", TileRegion.Nexus_Herald, 38.5f, 47.5f, 0, 0),
            ("The Wayfarer", "#The Wayfarer", TileRegion.Nexus_Warcaller, 68.5f, 53.5f, 4, 1),
        };
        private const int WAYFARER = 3;

        private readonly World _world;
        private readonly List<(Entity Npc, string Name)> _npcs = new List<(Entity, string)>();
        private readonly Dictionary<(int, int), float> _greeted = new Dictionary<(int, int), float>();
        private float _clock, _check;

        public QuestGivers(World world) => _world = world;

        public void Init()
        {
            foreach (var (id, name, marker, x, y, dx, dy) in Npcs)
            {
                var (mx, my, mz) = _world.Marker(marker) ?? (x, y, 0f);
                var (sx, sy) = FindSpot(mx + dx, my + dy);
                var npc = _world.CreateNewEntity(id, sx, sy, _world.Levels == null ? (float?)null : mz);
                if (npc != null)
                    _npcs.Add((npc, name));
            }
        }

        public void Update(ref TickTime time)
        {
            _clock += time.DeltaTime;
            _check -= time.DeltaTime;
            if (_check > 0)
                return;
            _check = 0.5f;
            foreach (var k in _greeted.Where(g => g.Value <= _clock).Select(g => g.Key).ToList())
                _greeted.Remove(k);
            for (var i = 0; i < _npcs.Count; i++)
            {
                var (npc, name) = _npcs[i];
                if (i == 2)
                    continue;
                foreach (var player in _world.Players.Values)
                {
                    if (_greeted.ContainsKey((i, player.Id)) || player.SqDistTo(npc) > GREET_RANGE * GREET_RANGE || player.Quests == null)
                        continue;
                    _greeted[(i, player.Id)] = _clock + GREET_AGAIN;
                    if (i == WAYFARER && player.Pass == null)
                        continue;
                    var line = i == 0 ? TinkererLine(player) : i == 1 ? ChroniclerLine(player) : WayfarerLine(player);
                    player.Client.SendPacket(new Text() { Name = name, ObjectId = npc.Id, NumStars = -1, BubbleTime = 5, Recipient = "", Txt = line });
                }
            }
        }

        private static string TinkererLine(Player player)
        {
            if (player.Client.Account.Guest)
                return "Register your account, and I'll have work for you.";
            var book = player.Quests.Book;
            var now = QuestTracker.Now;
            book.Refresh(now);
            var done = book.Current().Count(q => !q.Slot.Claimed && q.Slot.Progress >= q.Def.Goal);
            if (done > 0)
                return done == 1
                    ? $"{player.Name}! One of your quests is done. Come, claim your reward!"
                    : $"{player.Name}! {done} of your quests are done. Come, claim your rewards!";
            var bonus = Enum.GetValues(typeof(QuestPeriod)).Cast<QuestPeriod>().FirstOrDefault(book.BonusReady);
            if (book.BonusReady(bonus))
                return $"Every {QuestData.Name(bonus)} quest done? Splendid! Your bonus is waiting.";
            var open = book.Current().Count(q => q.Period == QuestPeriod.Daily && !q.Slot.Claimed);
            var reset = Span(QuestPeriods.NextReset(QuestPeriod.Daily, now) - now);
            return open == 0
                ? $"All done for today, {player.Name}! New quests in {reset}."
                : $"I have work for you, {player.Name}: {open} daily quest{(open == 1 ? "" : "s")}, new ones in {reset}. Press J or talk to me.";
        }

        private static string ChroniclerLine(Player player)
        {
            if (player.Client.Account.Guest)
                return "Your deeds go unrecorded, guest. Register, and I'll write them down.";
            var book = player.Quests.Book;
            var now = QuestTracker.Now;
            if (book.LoginReady(now))
                return $"Welcome back, {player.Name}! Day {book.State.Login.Step % Math.Max(1, book.Data.Login.Count) + 1} of your rewards is waiting.";
            var tiers = book.Data.Achievements.Count(a => book.State.Achievements.TryGetValue(a.Id, out var st) && QuestBook.Earned(a, st.Progress) > st.Claimed);
            if (tiers > 0)
                return $"I've written down {tiers} new deed{(tiers == 1 ? "" : "s")} of yours, {player.Name}. Claim {(tiers == 1 ? "its" : "their")} rewards!";
            var points = book.Points;
            var rank = book.Data.Ranks.Count == 0 ? "" : book.Data.Ranks[book.RankOf(points)].Name;
            return $"{rank} {player.Name}, {points} points of deeds. Your next daily reward comes in {Span(QuestPeriods.NextReset(QuestPeriod.Daily, now) - now)}.";
        }

        private static string WayfarerLine(Player player)
        {
            if (player.Client.Account.Guest)
                return "Every road needs a name to walk it, traveller. Register, and I'll show you the season's.";
            var pass = player.Pass;
            var book = pass.Book;
            if (!book.Active)
                return "The roads are quiet between seasons. Come back soon.";
            var ready = pass.ReadyCount;
            if (ready > 0)
                return ready == 1
                    ? $"{player.Name}! A reward from the {book.Season.Name} road waits for you. Press Y, or walk with me."
                    : $"{player.Name}! {ready} rewards from the {book.Season.Name} road wait for you. Press Y, or walk with me.";
            var left = book.Season.EndsAt - QuestTracker.Now;
            if (left.TotalDays <= PassTracker.LastDays && book.Data.After(QuestTracker.Now) is { } next)
                return $"The {book.Season.Name} road ends in {PassTracker.Left(left)}, {player.Name}: you stand at tier {book.Tier}. Beyond it I can see {next.Name}...";
            if (book.Tier == 0 && (QuestTracker.Now - book.Season.StartsAt).TotalDays <= PassTracker.LastDays)
                return $"The {book.Season.Name} road lies open, {player.Name}, and no one's walked far yet. Open your pass and see what waits along it.";
            if (book.Tier >= book.Data.Tiers)
                return $"The whole {book.Season.Name} road walked, {player.Name}! Every {book.Data.BonusXp:N0} pass XP more fills a Wayfarer's Cache.";
            if (!book.State.Gilded && book.Tier >= 5)
                return $"Tier {book.Tier} already, {player.Name}. Gild your pass, and every Gilded reward you've passed is yours at once.";
            return $"{book.Season.Name}, tier {book.Tier} of {book.Data.Tiers}, {player.Name}. {PassTracker.Left(left)} left on this road.";
        }

        private static string Span(TimeSpan t) =>
            t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : t.TotalMinutes >= 1 ? $"{t.Minutes} minutes" : "a moment";

        // the spot, or the nearest open tile to it if the map has changed
        private (float X, float Y) FindSpot(float x, float y)
        {
            for (var r = 0; r <= 3; r++)
                for (var dy = -r; dy <= r; dy++)
                    for (var dx = -r; dx <= r; dx++)
                        if (_world.IsPassable(x + dx, y + dy, true))
                            return (x + dx, y + dy);
            return (x, y);
        }
    }
}
