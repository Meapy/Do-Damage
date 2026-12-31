using System;
using System.Collections.Generic;
using System.Linq;
using Shared.champions;
using Shared.database.character;
using Shared.quests;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.impl.doomed;
using WorldServer.networking.packets.outgoing.quests;
using WorldServer.utils;

namespace WorldServer.core.quests
{
    // A player's quests, daily login rewards and achievements (Shared.quests.QuestBook) in the
    // game: it counts what the player does (the hooks call Event), sends the quest window what it
    // shows and what changes, pays the rewards it claims, and keeps the state on the account
    // (DbAccount.Progress): saved after every claim, every 30 s while it changes, and when the
    // player leaves (Client.Save). One world server holds an account at a time (its lock), so
    // nothing else writes the field meanwhile.
    public sealed class QuestTracker
    {
        public const byte CLAIM_QUEST = 0, CLAIM_BONUS = 1, CLAIM_LOGIN = 2, CLAIM_ACHIEVEMENT = 3, SWAP = 4, COLOR = 5, CLAIM_GIFT = 6, GLOW = 7;

        // The stars an account needs for the daily login rewards and the free gifts, so fresh
        // accounts made only to collect them (a Lil' Oryx each) get nothing.
        public const int RewardStars = 5;

        private bool TooNewForRewards => _player.Stars < RewardStars;

        private static QuestData _data;
        private static readonly object DataLock = new object();

        // Staff testing only (/questadmin time): hours added to the quests' clock on this server,
        // to try resets and the daily rewards without waiting.
        public static double ClockOffsetHours;
        public static DateTime Now => DateTime.UtcNow.AddHours(ClockOffsetHours);

        public static QuestData Data(GameServer gameServer)
        {
            lock (DataLock)
            {
                if (_data != null)
                    return _data;
                var path = $"{gameServer.Resources.ResourcePath}/data/quests.json";
                try
                {
                    _data = QuestData.Load(path);
                }
                catch (Exception e)
                {
                    StaticLogger.Instance.Error($"Quests: can't read {path}: {e.Message}");
                    _data = new QuestData();
                }
                var items = gameServer.Resources.GameData.IdToObjectType;
                foreach (var problem in _data.Validate(items.ContainsKey))
                    StaticLogger.Instance.Warn($"Quests: {problem}");
                StaticLogger.Instance.Info($"Quests: {_data.Quests.Count} quests, {_data.Login.Count} daily rewards, {_data.Achievements.Count} achievements");
                return _data;
            }
        }

        private readonly Player _player;
        // the player's account, kept here: when the player leaves, the connection lets go of it
        // (Client.Reset) while the player can still be in its world for a moment, and the pooled
        // Client is later handed to someone else's connection
        private readonly Shared.database.account.DbAccount _account;
        public QuestBook Book { get; private set; }
        // the client asked for the quest window's data (QUESTS_REQUEST): it gets the updates
        public bool Subscribed { get; private set; }
        private bool _dirty;
        private readonly Dictionary<(byte, int), int> _pending = new Dictionary<(byte, int), int>();
        private float _flushIn = 1f, _checkIn = 10f, _saveIn = 30f;

        public QuestTracker(Player player)
        {
            _player = player;
            var acc = _account = player.Client.Account;
            Book = new QuestBook(Data(player.GameServer), QuestState.FromJson(acc.Progress), acc.AccountId);
            var hardMarks = player.GetHardModeStat(out _) >> 4;
            Book.HardMode = player.IsHardMode || hardMarks > 0;
            Book.HardChar = HardCharOf(player);
            if (!Book.State.Seeded)
                Seed();
            if (Book.Refresh(Now))
                _dirty = true;
            // the rank colour chosen in the quest log, in every world (the account holds it too, but
            // a rank's colour can change in the data)
            if (Book.NameColor != 0 && Book.NameColor != acc.ColorNameChat)
            {
                acc.ColorNameChat = Book.NameColor;
                player.UpdateNameColor();
            }
            // what the character already has counts (a maxed character, classes at 20)
            Event(new QuestEvent(QuestEvents.MaxedStats) { Value = player.GetMaxedStats() });
            if (hardMarks > 0)
                Event(new QuestEvent(QuestEvents.HardMarks) { Value = hardMarks });
            var classes = CheckClasses();
            // First Steps are for new accounts: none with a character that ever reached level 20
            if (Book.StartNewcomer(classes == 0))
                _dirty = true;
        }

        // The Hard Mode character playing, which keeps what it earns itself (QuestBook.HardChar).
        public static int? HardCharOf(Player player) => player.IsHardMode ? player.Client.Character.CharId : null;

        // The player's connection still holds the account: false once they've left (a kill or a
        // level-up can still reach them before the world lets them go).
        private bool Connected => _player.Client?.Account == _account;

        // Can't play the quests: a guest, the test world, or a player who has left.
        private bool Off => !Connected || _account.Guest || _player.World is TestWorld;

        // Fills in achievements from the account's earlier play, once: its characters' kills, god
        // and Oryx kills, fame and levels, and its classes at level 20.
        private void Seed()
        {
            var acc = _account;
            var db = _player.GameServer.Database;
            long kills = 0, gods = 0, oryx = 0, fame = 0, levels = 0;
            try
            {
                foreach (var id in db.GetAliveCharacters(acc).Concat(db.GetDeadCharacters(acc)).Distinct())
                {
                    var chr = new Shared.database.character.DbChar(acc, id);
                    if (chr.IsNull)
                        continue;
                    if (chr.FameStats != null)
                    {
                        var stats = Shared.FameStats.Read(chr.FameStats);
                        kills += stats.MonsterAssists + stats.GodAssists;
                        gods += stats.GodAssists;
                        oryx += stats.OryxKills;
                    }
                    fame += chr.Fame;
                    levels += Math.Max(0, chr.Level - 1);
                }
            }
            catch (Exception e)
            {
                StaticLogger.Instance.Warn($"Quests: couldn't read {acc.Name}'s characters for achievements: {e.Message}");
            }
            int Cap(long v) => (int)Math.Min(v, int.MaxValue);
            Book.Seed("kills", Cap(kills));
            Book.Seed("gods", Cap(gods));
            Book.Seed("oryx", Cap(oryx));
            Book.Seed("fame", Cap(fame));
            Book.Seed("levels", Cap(levels));
            Book.State.Seeded = true;
            _dirty = true;
            StaticLogger.Instance.Info($"Quests: {acc.Name}'s achievements start from {kills} kills, {gods} gods, {oryx} Oryx, {fame} fame, {levels} levels");
        }

        // Classes with a character at level 20, ever (the account's class stats, and this one).
        public int CheckClasses()
        {
            var stats = _player.FameCounter?.ClassStats;
            if (stats == null)
                return 0;
            var classes = new HashSet<ushort>();
            foreach (var key in stats.AllKeys)
                if (ushort.TryParse(key.ToString(), out var type) && stats[type].BestLevel >= 20)
                    classes.Add(type);
            if (_player.Level >= 20)
                classes.Add(_player.ObjectType);
            Event(new QuestEvent(QuestEvents.Classes) { Value = classes.Count });
            return classes.Count;
        }

        // Whether this character has had its /gear: read once, then GearCommand says so.
        private bool? _geared;
        public void Geared() => _geared = true;

        private void CountNewcomer(QuestEvent e)
        {
            if (!Book.CountNewcomer(e))
                return;
            _dirty = true;
            _pending[(QuestChange.Newcomer, QuestChange.NewcomerIndex)] = Book.State.Newcomer.Progress;
        }

        // First Steps, every second: how things stand for a step that asks, then on to the next
        // step and its rewards. Guests take the steps too; what they earn waits until they've
        // registered, and is paid as they next come in.
        private void TickNewcomer()
        {
            if (Book.State.Newcomer == null || !Connected || _player.World is null or TestWorld)
                return;
            switch (Book.NewcomerStep?.Event)
            {
                case QuestEvents.Here:
                    var here = _player.World switch { NexusWorld => "nexus", VaultWorld => "vault", RealmWorld => "realm", _ => null };
                    CountNewcomer(new QuestEvent(QuestEvents.Here) { Name = here });
                    break;
                case QuestEvents.Geared:
                    // (/gear is for characters below its level)
                    _geared ??= commands.doomed.GearCommand.Had(_player);
                    if (_geared == true || _player.Level >= commands.doomed.GearCommand.MAX_LEVEL)
                        CountNewcomer(new QuestEvent(QuestEvents.Geared));
                    break;
                case QuestEvents.CharLevel:
                    CountNewcomer(new QuestEvent(QuestEvents.CharLevel) { Value = _player.Level });
                    break;
            }
            var done = Book.FinishNewcomerStep();
            var rewards = Book.TakeNewcomerRewards(_account.Guest, out var own);
            if (done == null && rewards.Count == 0 && own.Count == 0)
                return;
            _pending.Remove((QuestChange.Newcomer, QuestChange.NewcomerIndex));
            // recorded before anything is paid, so a step is never paid twice (marked changed, or a
            // guest's isn't stored: Off)
            _dirty = true;
            Save();
            if (done != null)
            {
                var next = Book.NewcomerStep;
                _player.SendInfo($"First Steps: {done.Title}, done!" + (_account.Guest ? " Your rewards wait for you to register." : ""));
                // a client with the box has it there, naming the player's own keys
                if (next != null && _player.Guides?.Knows != true)
                    _player.SendInfo($"Next: {next.Describe()}");
                _player.Guides?.Done(done);
                StaticLogger.Instance.Info($"Quests: {_player.Name} did first step {done.Id}{(next == null ? ", the last" : "")}: {string.Join(", ", rewards.Concat(own))}");
            }
            // what can't be passed on goes straight into the bag, as the Company hands it over; the
            // rest, or without room for it, to the gift chest
            var data = _player.GameServer.Resources.GameData;
            bool Handed(RewardDef r) => r.Item != null && data.IdToObjectType.TryGetValue(r.Item, out var type) && data.Items.TryGetValue(type, out var item)
                && item.Untradeable && _player.Guides?.Hand(type) == true;
            rewards.RemoveAll(Handed);
            own.RemoveAll(Handed);
            Pay(rewards);
            Pay(own, true);
            if (done != null && Book.State.Newcomer.Over && !_account.Guest)
                _player.SendInfo("Your lantern is a pet: use it, and it follows you.");
            if (Subscribed)
                SendData();
        }

        /// <summary>Its state changed outside the steps' counting (Guides): saved with the rest.</summary>
        public void Changed() => _dirty = true;

        /// <summary>They've talked to one of the Lantern Company, for a step that asks it.</summary>
        public void Talked(string who) => CountNewcomer(new QuestEvent(QuestEvents.Talk) { Name = who });

        public void Event(QuestEvent e)
        {
            if (Connected && _player.World is not TestWorld)
                CountNewcomer(e);
            if (Off)
                return;
            e.HardMode = _player.IsHardMode;
            _player.ChampionCounter.Count(e);
            community.CommunityGoals.Count(_player, e);
            _player.Pass?.Event(e);
            var notices = new List<QuestNotice>();
            var changes = Book.Apply(e, notices);
            if (changes.Count == 0)
                return;
            _dirty = true;
            foreach (var c in changes)
                _pending[(c.Kind, c.Index)] = c.Progress;
            foreach (var n in notices)
                Notify(n);
        }

        private void Notify(QuestNotice n)
        {
            if (!Connected)
                return;
            if (Subscribed)
                _player.Client.SendPacket(new QuestNoticeMessage() { Kind = n.Kind, Title = n.Title, Text = n.Text });
            else
                _player.SendInfo($"{n.Title} {n.Text}");
        }

        public void Tick(ref TickTime time)
        {
            // gone: the connection saved the progress as they left (Client.Save)
            if (!Connected)
                return;
            var dt = time.DeltaTime;
            _flushIn -= dt;
            if (_flushIn <= 0)
            {
                _flushIn = 1f;
                TickNewcomer();
                if (Subscribed && _pending.Count > 0)
                    _player.Client.SendPacket(new QuestProgress() { Changes = _pending.Select(p => new QuestChange(p.Key.Item1, p.Key.Item2, p.Value)).ToList() });
                _pending.Clear();
            }
            _checkIn -= dt;
            if (_checkIn <= 0)
            {
                // a reset at midnight: new quests, and the new day's reward
                _checkIn = 10f;
                if (Book.Refresh(Now))
                {
                    _dirty = true;
                    if (Subscribed)
                        SendData();
                }
            }
            _saveIn -= dt;
            if (_saveIn <= 0)
            {
                _saveIn = 30f;
                if (_dirty)
                    Save();
            }
        }

        // Onto the account, and to the database.
        public void Save()
        {
            Store();
            _account.FlushAsync();
        }

        // Onto the account only (Client.Save flushes it).
        public void Store()
        {
            if (Off && !_dirty)
                return;
            _account.Progress = Book.State.ToJson();
            _dirty = false;
        }

        // Staff testing (/questadmin reset): everything afresh, achievements not seeded again.
        public void ResetState()
        {
            Book = new QuestBook(Book.Data, new QuestState { Seeded = true }, _account.AccountId) { HardMode = Book.HardMode, HardChar = Book.HardChar };
            Book.Refresh(Now);
            Book.StartNewcomer(true);
            _pending.Clear();
            Save();
            if (Subscribed)
                SendData();
        }

        public void Subscribe()
        {
            Subscribed = true;
            if (Book.Refresh(Now))
                _dirty = true;
            _pending.Clear();
            SendData();
        }

        public int ReadyCount => Off ? 0 : Book.ReadyCount(Now);

        private DateTime _lastClaim;

        public void Claim(byte kind, string id)
        {
            // each claim sends the whole window back: a client can't flood the server with them
            if ((DateTime.UtcNow - _lastClaim).TotalMilliseconds < 150)
                return;
            _lastClaim = DateTime.UtcNow;
            var now = Now;
            ClaimResult result;
            if (!Connected)
                return;
            if (_account.Guest)
                result = ClaimResult.Fail("Register your account to collect rewards.");
            else if (_player.World is TestWorld)
                result = ClaimResult.Fail("Not here.");
            else if ((kind == CLAIM_LOGIN || kind == CLAIM_GIFT) && TooNewForRewards)
                result = ClaimResult.Fail($"Reach {RewardStars} stars to collect daily rewards and gifts.");
            else
                result = kind switch
                {
                    CLAIM_QUEST => Book.ClaimQuest(id, now),
                    CLAIM_BONUS => Enum.TryParse<QuestPeriod>(id, true, out var p) ? Book.ClaimBonus(p, now) : ClaimResult.Fail("No such bonus."),
                    CLAIM_LOGIN => Book.ClaimLogin(now),
                    CLAIM_ACHIEVEMENT => Book.ClaimAchievement(id),
                    SWAP => Book.Reroll(id, now),
                    COLOR => ChooseColor(id),
                    CLAIM_GIFT => Book.ClaimGift(id, now),
                    GLOW => ChooseGlow(id),
                    _ => ClaimResult.Fail("Unknown request."),
                };
            if (result.Ok)
            {
                if (kind == COLOR)
                {
                    if (id != "champion")
                        _account.ColorNameChat = Book.NameColor;
                    _player.UpdateNameColor();
                }
                if (kind == GLOW)
                    _player.UpdateGlow();
                // recorded before anything is paid, so a claim is never paid twice
                Save();
                Pay(result.Rewards, result.ForHard);
                // the Realm Pass's XP for the claim: the quest's period, the bonus's, or the daily reward
                var period = kind == CLAIM_QUEST ? Book.Current().Where(q => q.Slot.Id == id).Select(q => q.Period).FirstOrDefault()
                    : Enum.TryParse<QuestPeriod>(id, true, out var bp) ? bp : QuestPeriod.Daily;
                _player.Pass?.QuestClaimed(kind, period);
                if (kind == COLOR)
                    _player.Pass?.ColorChosenElsewhere();
                // the quest book counts these for the achievements itself; the community goals
                // hear of them here
                if (kind == CLAIM_QUEST)
                    community.CommunityGoals.Count(_player, new QuestEvent(QuestEvents.Quest));
                else if (kind == CLAIM_LOGIN)
                    community.CommunityGoals.Count(_player, new QuestEvent(QuestEvents.Login));
                StaticLogger.Instance.Info($"Quests: {_player.Name} {Describe(kind)} {id}{(result.ForHard ? " for its Hard Mode character" : "")}: {string.Join(", ", result.Rewards)}");
            }
            _player.Client.SendPacket(new QuestResult() { Success = result.Ok, Message = result.Message });
            foreach (var n in result.Notices)
                Notify(n);
            if (Subscribed)
                SendData();
        }

        private static string Describe(byte kind) => kind switch
        {
            CLAIM_QUEST => "claimed quest",
            CLAIM_BONUS => "claimed the bonus",
            CLAIM_LOGIN => "collected the daily reward",
            CLAIM_ACHIEVEMENT => "claimed achievement",
            SWAP => "swapped quest",
            CLAIM_GIFT => "claimed gift",
            GLOW => "chose glow",
            _ => "chose name colour",
        };

        // The Customize window's name colour: "champion" (the Hall of Champions' while the place
        // is held), or an achievement rank's colour (-1: the usual) over a champion's.
        private ClaimResult ChooseColor(string id)
        {
            if (id == "champion")
            {
                if (_player.Champion.NameColor == 0)
                    return ClaimResult.Fail("Reach the top 10 of the Achievements board in the Hall of Champions first.");
                _account.NameFrom = LookChoice.NameAuto;
                return new ClaimResult { Ok = true, Message = "Your name shows in your Hall of Champions colour." };
            }
            if (!int.TryParse(id, out var rank))
                return ClaimResult.Fail("No such rank.");
            var result = Book.ChooseColor(rank);
            if (result.Ok)
                _account.NameFrom = LookChoice.NameChosen;
            return result;
        }

        // The Customize window's glow (LookChoice.GlowNamed).
        private ClaimResult ChooseGlow(string id)
        {
            var from = LookChoice.GlowNamed(id);
            if (from < 0)
                return ClaimResult.Fail("No such glow.");
            if (from == LookChoice.GlowChampion && _player.Champion.Glow == 0)
                return ClaimResult.Fail("Reach the top 10 of the Stars board in the Hall of Champions first.");
            if (from == LookChoice.GlowLegend && !_player.IsLegend)
                return ClaimResult.Fail("Get a character onto the Legends board first.");
            var season = LookChoice.ArenaSeasonOf(from);
            if (season != 0 && System.Array.IndexOf(_player.ArenaFirstSeasons, season) < 0)
                return ClaimResult.Fail(Shared.database.leaderboard.ArenaFirsts.Glow(season) == 0
                    ? "No such glow."
                    : $"Only the players who came first in Arena Season {season}, solo or in a group, glow {Shared.database.leaderboard.ArenaFirsts.GlowName(season)}.");
            if (from == LookChoice.GlowOwn && _account.GlowColor == 0)
                return ClaimResult.Fail("You have no glow of your own.");
            _account.GlowFrom = from;
            var message = from switch
            {
                LookChoice.GlowChampion => "You glow in your Hall of Champions colour.",
                LookChoice.GlowLegend => "You glow in the Legends' red.",
                _ when season != 0 => $"You glow in Arena Season {season}'s {Shared.database.leaderboard.ArenaFirsts.GlowName(season)}.",
                LookChoice.GlowOwn => "You glow in your own colour.",
                LookChoice.GlowNone => "You don't glow any more.",
                _ => "Your glow is picked for you again.",
            };
            return new ClaimResult { Ok = true, Message = message };
        }

        private void Pay(List<RewardDef> rewards, bool forHard = false) => PayRewards(_player, _account, rewards, forHard);

        // Fame to the account; items to the gift chest in the vault, so a reward never fills the
        // inventory or drops on the ground (community goals pay this way too). forHard: the Hard Mode
        // character playing earned them itself, so they go to its own reward chest there.
        public static void PayRewards(Player player, Shared.database.account.DbAccount account, List<RewardDef> rewards, bool forHard = false)
        {
            var fame = rewards.Sum(r => r.Fame);
            if (fame > 0)
            {
                DoomedWorlds.GiveFame(player, fame, source: "questReward");
                DoomedWorlds.Notify(player, 0xFFFFC65C, $"+{fame} Fame");
            }
            var data = player.GameServer.Resources.GameData;
            var gifts = new List<ushort>();
            foreach (var r in rewards.Where(r => r.Item != null))
            {
                if (!data.IdToObjectType.TryGetValue(r.Item, out var type) || !data.Items.ContainsKey(type))
                    continue;
                for (var i = 0; i < Math.Max(1, r.Count); i++)
                    gifts.Add(type);
            }
            if (gifts.Count > 0)
            {
                var db = player.GameServer.Database;
                forHard &= player.IsHardMode;
                if (forHard && db.AddHardGifts(account, player.Client.Character, gifts))
                {
                    (player.World as VaultWorld)?.ShowRewards(player);
                    player.SendInfo($"{(gifts.Count == 1 ? "Your reward went" : $"Your {gifts.Count} rewards went")} to this character's reward chest, in the Hard Mode court of your vault: {ItemList(player, rewards)}.");
                    return;
                }
                if (!forHard)
                    db.AddGifts(account, gifts);
                // name what was paid, so nobody has to look through the gift chest to find out
                player.SendInfo($"{(gifts.Count == 1 ? "Your reward went" : $"Your {gifts.Count} rewards went")} to the gift chest in your vault: {ItemList(player, rewards)}.");
            }
        }

        // The items among some rewards, by name: "Potion of Life x2, Lil' Oryx Generator".
        public static string ItemList(Player player, IEnumerable<RewardDef> rewards)
        {
            var data = player.GameServer.Resources.GameData;
            return string.Join(", ", rewards
                .Where(r => r.Item != null)
                .GroupBy(r => r.Item)
                .Select(g =>
                {
                    var name = data.IdToObjectType.TryGetValue(g.Key, out var type) && data.Items.TryGetValue(type, out var item) ? item.DisplayName : g.Key;
                    var count = g.Sum(r => Math.Max(1, r.Count));
                    return count == 1 ? name : $"{name} x{count}";
                }));
        }

        // The quest window's data.
        public void SendData()
        {
            if (!Connected)
                return;
            var now = Now;
            var data = Book.Data;
            var types = _player.GameServer.Resources.GameData.IdToObjectType;
            List<QuestReward> Rewards(IEnumerable<RewardDef> defs) => defs
                .Select(r => r.Item == null
                    ? new QuestReward { Kind = 0, Amount = r.Fame }
                    : new QuestReward { Kind = 1, Item = types.TryGetValue(r.Item, out var t) ? t : (ushort)0, Amount = Math.Max(1, r.Count) })
                .Where(r => r.Kind == 0 || r.Item != 0)
                .ToList();
            var points = Book.Points;
            var msg = new QuestsData()
            {
                Now = QuestPeriods.Unix(now),
                Rank = (byte)Book.RankOf(points),
                Points = points,
                ColorRank = (byte)(Book.State.ColorRank < 0 ? 255 : Book.State.ColorRank),
                Ranks = data.Ranks.Select(r => new QuestRank { Name = r.Name, Points = r.Points, Color = r.ColorValue }).ToList(),
            };
            foreach (QuestPeriod p in Enum.GetValues(typeof(QuestPeriod)))
            {
                var ps = Book.State.Of(p);
                msg.Periods.Add(new QuestPeriodInfo
                {
                    Period = (byte)p,
                    ResetsAt = QuestPeriods.Unix(QuestPeriods.NextReset(p, now)),
                    RerollsLeft = (byte)Math.Max(0, data.RerollsOf(p) - ps.Rerolls),
                    BonusClaimed = ps.BonusClaimed,
                    Bonus = Rewards(data.BonusOf(p)),
                });
            }
            msg.Hard = Book.HardChar != null;
            foreach (var (p, slot, def) in Book.Current())
            {
                msg.HardQuests.Add((Book.HardChar is int hard ? slot.DoneBy(hard) : 0, Book.IsHards(slot, def), ClassOf(Book.WaitsFor(slot, def, Lives))));
                msg.Quests.Add(new QuestInfo
                {
                    Period = (byte)p,
                    Id = def.Id,
                    Title = def.Title,
                    Text = def.Describe(),
                    Progress = slot.Progress,
                    Goal = def.Goal,
                    Claimed = slot.Claimed,
                    Rewards = Rewards(def.Rewards),
                });
            }
            var login = Book.State.Login;
            msg.LoginDay = (byte)(data.Login.Count == 0 ? 0 : login.Step % data.Login.Count);
            msg.LoginReady = Book.LoginReady(now);
            // a streak only lasts while it's kept up: yesterday's or today's claim
            msg.LoginStreak = login.LastDay >= QuestPeriods.DayKey(now) - 1 ? login.Streak : 0;
            msg.LoginTotal = login.Total;
            msg.LoginNextAt = QuestPeriods.Unix(QuestPeriods.NextReset(QuestPeriod.Daily, now));
            for (var d = 0; d < data.Login.Count; d++)
                msg.LoginDays.Add((data.IsMilestone(d + 1), Rewards(data.Login[d])));
            foreach (var a in data.Achievements)
            {
                var st = Book.AchievementOf(a.Id);
                // not shown while none can drop, unless they have found one (the last in the list, as
                // QUEST_PROGRESS counts them by place)
                if (a.Event == QuestEvents.Shiny && st.Progress == 0 && !(_player.GameServer.Configuration.serverSettings.shinyChance > 0))
                    continue;
                var next = Math.Min(st.Claimed, a.Tiers.Length - 1);
                msg.Achievements.Add(new AchievementInfo
                {
                    Id = a.Id,
                    Category = a.Category,
                    Title = a.Title,
                    Text = a.Describe(a.Tiers.Length == 0 ? 0 : a.Tiers[Math.Max(0, next)]),
                    Claimed = (byte)st.Claimed,
                    Progress = st.Progress,
                    Goals = a.Tiers.ToList(),
                    NextPoints = st.Claimed < a.Tiers.Length ? data.TierPointsOf(st.Claimed) : 0,
                    NextRewards = st.Claimed < a.Tiers.Length ? Rewards(data.TierRewardsOf(st.Claimed)) : new List<QuestReward>(),
                });
            }
            foreach (var g in Book.OpenGifts(now))
                msg.Gifts.Add(new QuestGiftInfo
                {
                    Id = g.Id,
                    Title = g.Title,
                    Text = g.Text ?? "",
                    EndsAt = QuestPeriods.Unix(g.EndsAt),
                    Claimed = Book.GiftClaimed(g),
                    Rewards = Rewards(g.Rewards),
                });
            msg.ChampionColor = _player.Champion.NameColor;
            msg.ChampionGlow = _player.Champion.Glow;
            msg.Legend = _player.IsLegend;
            msg.OwnGlow = _account.GlowColor;
            msg.NameFrom = (byte)_account.NameFrom;
            msg.GlowFrom = (byte)_account.GlowFrom;
            msg.ArenaFirst = System.Array.IndexOf(_player.ArenaFirstSeasons, 1) >= 0;
            msg.ArenaGlows = Shared.database.leaderboard.ArenaFirsts.Ended
                .Where(s => Shared.database.leaderboard.ArenaFirsts.Glow(s.Number) != 0)
                .Select(s => ((byte)s.Number, Shared.database.leaderboard.ArenaFirsts.Glow(s.Number), System.Array.IndexOf(_player.ArenaFirstSeasons, s.Number) >= 0))
                .ToList();
            if (Book.NewcomerStep is { } step)
            {
                msg.Newcomer = data.Newcomer.Select(q => new NewcomerStepInfo
                {
                    Id = q.Id,
                    Title = q.Title,
                    Text = q.Describe(),
                    Goal = q.Goal,
                    Rewards = Rewards(q.Rewards),
                }).ToList();
                msg.NewcomerAt = (byte)data.Newcomer.IndexOf(step);
                msg.NewcomerProgress = Book.State.Newcomer.Progress;
                msg.NewcomerHeld = _account.Guest;
            }
            _player.Client.SendPacket(msg);
        }

        // Whether this character of the account is alive, and its class (0 for no character).
        private bool Lives(int charId) => _player.GameServer.Database.Conn.SetContains("alive." + _account.AccountId, BitConverter.GetBytes(charId));

        private ushort ClassOf(int? charId) => charId is int id ? new DbChar(_account, id).ObjectType : (ushort)0;

        // Whether a monster's death counts: not in the Nexus, vaults or minigames (the Arena has
        // its own wave quests; its kills give half loot), not one staff spawned, and only monsters
        // that give experience (the Nexus's XP gifts are out anyway).
        public static bool KillCounts(Enemy enemy) =>
            enemy.World is not (NexusWorld or VaultWorld or TestWorld or DoomedMinigame)
            && !enemy.Spawned && !enemy.GivesNoXp && enemy.ObjectDesc.ExpMultiplier > 0;

        public static QuestEvent KillEvent(Enemy enemy)
        {
            var d = enemy.ObjectDesc;
            return new QuestEvent(QuestEvents.Kill)
            {
                Name = d.IdName,
                God = d.God,
                Boss = d.Quest,
                Oryx = d.Oryx,
                Cube = d.Cube,
                RealmEvent = d.Quest && !d.God && enemy.World is RealmWorld,
                Occurrence = QuestEvent.NewOccurrence(),
            };
        }

        // A dungeon cleared (World.BossDied, once its last boss is down): it counts for each player
        // still in it who was near one of its bosses when it died.
        public static void DungeonCleared(World world)
        {
            var data = Data(world.GameServer);
            if (data.NotDungeons.Contains(world.IdName))
                return;
            var credited = world.Players.Values.Where(p => world.BossCredit.Contains(p.AccountId)).ToList();
            if (credited.Count == 0)
                return;
            if (credited.Any(p => !p.IsAdmin))
                WeeklyStats.Count(Shared.database.leaderboard.DbWeeklyStats.Dungeons);
            var e = new QuestEvent(QuestEvents.Dungeon)
            {
                Name = world.IdName,
                Difficulty = data.DifficultyOf(world.StrongestBossHp),
                Elder = world.IdName.Contains("Elder"),
                Group = credited.Count > 1,
                Occurrence = QuestEvent.NewOccurrence(),
            };
            foreach (var p in credited)
            {
                if (!p.IsAdmin)
                    Shared.database.AdminAnalytics.CountDungeon(p.GameServer.Database.Conn, p.AccountId, world.IdName);
                p.Quests?.Event(e);
                p.FameCounter?.CompleteDungeon(world.IdName);
            }
        }
    }
}
