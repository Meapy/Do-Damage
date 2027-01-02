using System;
using System.Collections.Generic;
using System.Linq;

namespace Shared.quests
{
    // A popup for the player: a quest done, an achievement tier earned, a new rank.
    public sealed class QuestNotice
    {
        public const byte QuestDone = 0, AchievementEarned = 1, LoginReady = 2, RankUp = 3, BonusReady = 4;

        public byte Kind;
        public string Title;
        public string Text;

        public QuestNotice(byte kind, string title, string text)
        {
            Kind = kind;
            Title = title;
            Text = text;
        }
    }

    // A quest's or achievement's progress that changed, by its place in the lists QuestBook
    // shows (Current, Data.Achievements): for QUEST_PROGRESS.
    public readonly struct QuestChange
    {
        // Newcomer: the current First Step, always at NewcomerIndex: clients from before it take
        // any kind but 0 for an achievement's, and have none at that place
        // HardQuest: what the Hard Mode character playing did of a quest itself, at the quest's place
        // from HardIndex on, out of the achievements' way for the same reason
        public const byte Quest = 0, Achievement = 1, Newcomer = 2, HardQuest = 3;
        public const int NewcomerIndex = ushort.MaxValue, HardIndex = 0x8000;

        public readonly byte Kind;
        public readonly int Index;
        public readonly int Progress;

        public QuestChange(byte kind, int index, int progress)
        {
            Kind = kind;
            Index = index;
            Progress = progress;
        }
    }

    public sealed class ClaimResult
    {
        public bool Ok;
        public string Message;
        public List<RewardDef> Rewards = new List<RewardDef>();
        // the items are the Hard Mode character's that claimed (QuestBook.HardChar), which earned them itself
        public bool ForHard;
        public List<QuestNotice> Notices = new List<QuestNotice>();

        public static ClaimResult Fail(string message) => new ClaimResult { Ok = false, Message = message };
    }

    // The rules, without the game: drawing each period's quests, counting events, and checking
    // and recording claims. The world server (QuestTracker) feeds it events and pays the rewards.
    public sealed class QuestBook
    {
        public readonly QuestData Data;
        public readonly QuestState State;
        // the account's id: each account draws its own quests
        private readonly int _seed;
        // the account plays Hard Mode (a mark, or playing a Hard Mode character): its Hard Mode
        // quests can be drawn; for any other account they never are
        public bool HardMode { get; set; }
        // The Hard Mode character playing, by id; null when it's an ordinary one. What it does counts
        // for the account as anyone's, and for itself: a quest whose whole goal it did itself pays
        // it, when it claims. The account's other characters can't earn anything for it.
        public int? HardChar { get; set; }

        public QuestBook(QuestData data, QuestState state, int seed)
        {
            Data = data;
            State = state;
            _seed = seed;
        }

        // Draws new quests for each period that has reset since (and replaces quests the data
        // no longer has). True if anything changed.
        public bool Refresh(DateTime now)
        {
            var changed = false;
            foreach (QuestPeriod p in Enum.GetValues(typeof(QuestPeriod)))
            {
                var ps = State.Of(p);
                var key = QuestPeriods.Key(p, now);
                if (ps.Key != key)
                {
                    ps.Key = key;
                    ps.Quests = Draw(p, key, Data.SlotsOf(p), new HashSet<string>(), new HashSet<string>(), 0);
                    ps.BonusClaimed = false;
                    ps.Rerolls = 0;
                    changed = true;
                    continue;
                }
                var gone = ps.Quests.RemoveAll(s => Data.Quest(s.Id)?.PeriodKind != p);
                if (gone > 0 || ps.Quests.Count < Data.SlotsOf(p))
                {
                    var ids = new HashSet<string>(ps.Quests.Select(s => s.Id));
                    var groups = new HashSet<string>(ps.Quests.Select(s => GroupOf(Data.Quest(s.Id))));
                    ps.Quests.AddRange(Draw(p, key, Data.SlotsOf(p) - ps.Quests.Count, ids, groups, 100 + gone));
                    changed = true;
                }
            }
            return changed;
        }

        private static string GroupOf(QuestDef q) => q.Group ?? q.Id;

        // `count` quests of the period, by weight, no two of a group, none of `ids` or `groups`.
        private List<QuestSlot> Draw(QuestPeriod p, int key, int count, HashSet<string> ids, HashSet<string> groups, int salt)
        {
            var rng = new Random(Mix(_seed, (int)p, key, salt));
            var pool = Data.Pool(p).Where(q => !ids.Contains(q.Id) && !groups.Contains(GroupOf(q)) && q.Weight > 0 && (HardMode || !q.ForHardMode)).ToList();
            var drawn = new List<QuestSlot>();
            while (drawn.Count < count && pool.Count > 0)
            {
                var roll = rng.NextDouble() * pool.Sum(q => q.Weight);
                var pick = pool[pool.Count - 1];
                foreach (var q in pool)
                {
                    roll -= q.Weight;
                    if (roll < 0)
                    {
                        pick = q;
                        break;
                    }
                }
                drawn.Add(new QuestSlot { Id = pick.Id });
                pool.RemoveAll(q => GroupOf(q) == GroupOf(pick));
            }
            return drawn;
        }

        // A seed that is the same on every run (string.GetHashCode isn't).
        private static int Mix(params int[] parts)
        {
            unchecked
            {
                var h = (int)2166136261;
                foreach (var v in parts)
                {
                    h = (h ^ v) * 16777619;
                    h ^= h >> 13;
                }
                return h & 0x7FFFFFFF;
            }
        }

        // Every quest of the current periods, daily first: the order the window lists them in.
        public IEnumerable<(QuestPeriod Period, QuestSlot Slot, QuestDef Def)> Current()
        {
            foreach (QuestPeriod p in Enum.GetValues(typeof(QuestPeriod)))
                foreach (var slot in State.Of(p).Quests)
                {
                    var def = Data.Quest(slot.Id);
                    if (def != null)
                        yield return (p, slot, def);
                }
        }

        public AchievementState AchievementOf(string id)
        {
            if (!State.Achievements.TryGetValue(id, out var a))
                State.Achievements[id] = a = new AchievementState();
            return a;
        }

        // Tiers whose goal the progress has reached.
        public static int Earned(AchievementDef def, int progress) => def.Tiers.TakeWhile(t => progress >= t).Count();

        // Counts an event towards the current quests and the achievements; what changed, and a
        // notice for each quest finished and achievement tier earned.
        public List<QuestChange> Apply(in QuestEvent e, List<QuestNotice> notices)
        {
            var changes = new List<QuestChange>();
            var i = 0;
            foreach (var (_, slot, def) in Current())
            {
                var index = i++;
                if (slot.Claimed || !def.Counts(e))
                    continue;
                // its own count first: it goes on after the account's is full, until the quest is claimed
                var ownDone = false;
                if (HardChar is int hard)
                {
                    var own = slot.DoneBy(hard);
                    var ownAfter = Counted(def, own, e);
                    if (ownAfter != own)
                    {
                        slot.Hard = HardCounts.With(slot.Hard, hard, ownAfter);
                        changes.Add(new QuestChange(QuestChange.HardQuest, QuestChange.HardIndex + index, ownAfter));
                        ownDone = own < def.Goal && ownAfter >= def.Goal;
                    }
                }
                var before = slot.Progress;
                var after = Counted(def, before, e);
                if (after != before)
                {
                    slot.Progress = after;
                    changes.Add(new QuestChange(QuestChange.Quest, index, after));
                }
                if (ownDone)
                    notices?.Add(new QuestNotice(QuestNotice.QuestDone, "Quest complete!", $"{def.Title}: claim it in the quest log, and the reward is this character's own."));
                else if (before < def.Goal && after >= def.Goal)
                    notices?.Add(new QuestNotice(QuestNotice.QuestDone, "Quest complete!", $"{def.Title}: claim your reward in the quest log."));
            }
            for (var k = 0; k < Data.Achievements.Count; k++)
            {
                var def = Data.Achievements[k];
                if (!def.Counts(e))
                    continue;
                var st = AchievementOf(def.Id);
                var before = st.Progress;
                if (def.IsDistinct)
                {
                    if (string.IsNullOrEmpty(e.Name))
                        continue;
                    st.Seen ??= new List<string>();
                    if (!st.Seen.Contains(e.Name))
                        st.Seen.Add(e.Name);
                    st.Progress = st.Seen.Count;
                }
                else if (def.IsMax)
                    st.Progress = Math.Max(st.Progress, e.Value);
                else
                    st.Progress = (int)Math.Min((long)st.Progress + e.Amount, int.MaxValue);
                if (st.Progress == before)
                    continue;
                changes.Add(new QuestChange(QuestChange.Achievement, k, st.Progress));
                for (var t = Earned(def, before); t < Earned(def, st.Progress); t++)
                    notices?.Add(new QuestNotice(QuestNotice.AchievementEarned, "Achievement earned!", $"{def.Title} ({Data.TierName(t)}): {def.Describe(def.Tiers[t])}"));
            }
            return changes;
        }

        // Progress after an event that counts, never past the goal.
        private static int Counted(QuestDef def, int before, in QuestEvent e) =>
            Math.Min(def.Goal, def.IsMax ? Math.Max(before, e.Value) : (int)Math.Min((long)before + e.Amount, def.Goal));

        // Whether claiming this quest now would pay the Hard Mode character playing, or paid it.
        public bool IsHards(QuestSlot slot, QuestDef def) =>
            HardChar is int hard && (slot.Claimed ? slot.ClaimedFor == hard : slot.DoneBy(hard) >= def.Goal);

        // Whether the period's bonus is that character's: every quest of it claimed for it.
        public bool IsHardsBonus(QuestPeriod p) =>
            HardChar is int hard && State.Of(p).Quests.All(s => s.Claimed && s.ClaimedFor == hard);

        // A Hard Mode character other than the one playing, of those `lives` says live, that did the
        // whole of a quest nobody has claimed: claimed on it, the rewards would be its own.
        public int? WaitsFor(QuestSlot slot, QuestDef def, Func<int, bool> lives)
        {
            if (slot.Claimed || slot.Hard == null || IsHards(slot, def))
                return null;
            foreach (var (charId, n) in slot.Hard)
                if (n >= def.Goal && lives(charId))
                    return charId;
            return null;
        }

        // An achievement's progress from before achievements existed (QuestTracker reads it from
        // the account's characters): kept if higher, with no notices.
        public void Seed(string id, int progress)
        {
            if (Data.Achievement(id) == null)
                return;
            var st = AchievementOf(id);
            st.Progress = Math.Max(st.Progress, progress);
        }

        public int Points
        {
            get
            {
                var points = 0;
                foreach (var def in Data.Achievements)
                    if (State.Achievements.TryGetValue(def.Id, out var st))
                        for (var t = 0; t < Math.Min(st.Claimed, def.Tiers.Length); t++)
                            points += Data.TierPointsOf(t);
                return points;
            }
        }

        public int RankOf(int points)
        {
            var rank = 0;
            for (var i = 0; i < Data.Ranks.Count; i++)
                if (points >= Data.Ranks[i].Points)
                    rank = i;
            return rank;
        }

        // The chat name colour the chosen rank gives (0: the default).
        public int NameColor => State.ColorRank >= 0 && State.ColorRank < Data.Ranks.Count && State.ColorRank <= RankOf(Points)
            ? Data.Ranks[State.ColorRank].ColorValue : 0;

        // a later day than the last claim (never an earlier one, should the clock go back)
        public bool LoginReady(DateTime now) => Data.Login.Count > 0 && State.Login.LastDay < QuestPeriods.DayKey(now);

        public bool BonusReady(QuestPeriod p)
        {
            var ps = State.Of(p);
            return !ps.BonusClaimed && ps.Quests.Count > 0 && ps.Quests.All(s => s.Claimed) && Data.BonusOf(p).Count > 0;
        }

        // The gifts open now, claimed or not: the window lists them.
        public IEnumerable<GiftDef> OpenGifts(DateTime now) => Data.Gifts.Where(g => g.Open(now));

        public bool GiftClaimed(GiftDef g) => State.Gifts.Contains(g.Id);

        // How many rewards wait to be claimed (the HUD's badge, and the NPCs' greetings).
        public int ReadyCount(DateTime now)
        {
            var n = Current().Count(q => !q.Slot.Claimed && q.Slot.Progress >= q.Def.Goal);
            n += Enum.GetValues(typeof(QuestPeriod)).Cast<QuestPeriod>().Count(BonusReady);
            n += LoginReady(now) ? 1 : 0;
            n += Data.Achievements.Count(a => State.Achievements.TryGetValue(a.Id, out var st) && Earned(a, st.Progress) > st.Claimed);
            n += OpenGifts(now).Count(g => !GiftClaimed(g));
            return n;
        }

        public ClaimResult ClaimQuest(string id, DateTime now)
        {
            Refresh(now);
            var found = Current().FirstOrDefault(q => q.Slot.Id == id);
            if (found.Slot == null)
                return ClaimResult.Fail("That quest has ended.");
            if (found.Slot.Claimed)
                return ClaimResult.Fail("You already claimed that quest.");
            if (found.Slot.Progress < found.Def.Goal)
                return ClaimResult.Fail("That quest isn't finished yet.");
            var forHard = IsHards(found.Slot, found.Def);
            found.Slot.Claimed = true;
            found.Slot.ClaimedFor = forHard ? HardChar : null;
            found.Slot.Hard = null;
            var result = new ClaimResult { Ok = true, Message = $"{found.Def.Title} complete!", Rewards = found.Def.Rewards.ToList(), ForHard = forHard };
            WithRank(result, () => Apply(new QuestEvent(QuestEvents.Quest), result.Notices));
            if (BonusReady(found.Period))
                result.Notices.Add(new QuestNotice(QuestNotice.BonusReady, "Bonus unlocked!", $"Every {QuestData.Name(found.Period)} quest is done: claim the bonus in the quest log."));
            return result;
        }

        public ClaimResult ClaimBonus(QuestPeriod p, DateTime now)
        {
            Refresh(now);
            var ps = State.Of(p);
            if (ps.BonusClaimed)
                return ClaimResult.Fail("You already claimed this bonus.");
            if (!BonusReady(p))
                return ClaimResult.Fail($"Claim every {QuestData.Name(p)} quest first.");
            ps.BonusClaimed = true;
            return new ClaimResult { Ok = true, Message = $"{Capital(QuestData.Name(p))} bonus claimed!", Rewards = Data.BonusOf(p).ToList(), ForHard = IsHardsBonus(p) };
        }

        public ClaimResult ClaimLogin(DateTime now)
        {
            var today = QuestPeriods.DayKey(now);
            var login = State.Login;
            if (Data.Login.Count == 0)
                return ClaimResult.Fail("There are no daily rewards.");
            if (login.LastDay >= today)
                return ClaimResult.Fail("You already collected today's reward. Come back tomorrow!");
            var day = login.Step % Data.Login.Count;
            login.Streak = login.LastDay == today - 1 ? login.Streak + 1 : 1;
            login.LastDay = today;
            login.Step = (day + 1) % Data.Login.Count;
            login.Total++;
            var result = new ClaimResult { Ok = true, Message = $"Day {day + 1} reward collected!", Rewards = Data.Login[day].ToList() };
            WithRank(result, () => Apply(new QuestEvent(QuestEvents.Login), result.Notices));
            return result;
        }

        public ClaimResult ClaimAchievement(string id)
        {
            var def = Data.Achievement(id);
            if (def == null)
                return ClaimResult.Fail("There's no such achievement.");
            var st = AchievementOf(id);
            var earned = Earned(def, st.Progress);
            if (st.Claimed >= earned)
                return ClaimResult.Fail(st.Claimed >= def.Tiers.Length ? "You already claimed every tier." : "You haven't earned the next tier yet.");
            var result = new ClaimResult { Ok = true };
            WithRank(result, () =>
            {
                for (var t = st.Claimed; t < earned; t++)
                    result.Rewards.AddRange(Data.TierRewardsOf(t));
                st.Claimed = earned;
            });
            result.Message = $"{def.Title} ({Data.TierName(earned - 1)}) claimed!";
            return result;
        }

        // A gift, once per account while it's open.
        public ClaimResult ClaimGift(string id, DateTime now)
        {
            var g = Data.Gift(id);
            if (g == null || now < g.StartsAt)
                return ClaimResult.Fail("There's no such gift.");
            if (GiftClaimed(g))
                return ClaimResult.Fail("You already claimed this gift.");
            if (!g.Open(now))
                return ClaimResult.Fail("That gift has ended.");
            State.Gifts.Add(g.Id);
            return new ClaimResult { Ok = true, Message = $"{g.Title} claimed!", Rewards = g.Rewards.ToList() };
        }

        // First Steps, once: they start for a new account, and are over for any other.
        public bool StartNewcomer(bool isNew)
        {
            if (State.Newcomer != null)
                return false;
            State.Newcomer = new NewcomerState { Over = !isNew || Data.Newcomer.Count == 0 };
            return true;
        }

        // The step to do now; null when there's none.
        public QuestDef NewcomerStep => State.Newcomer == null || State.Newcomer.Over ? null
            : Data.Newcomer.FirstOrDefault(q => !State.Newcomer.Done.Contains(q.Id));

        // Counts an event towards the current step: whether its progress changed.
        public bool CountNewcomer(in QuestEvent e)
        {
            var step = NewcomerStep;
            if (step == null || !step.Counts(e))
                return false;
            var st = State.Newcomer;
            if (HardChar is int hard)
            {
                var own = HardCounts.Of(st.Hard, hard);
                var ownAfter = Counted(step, own, e);
                if (ownAfter != own)
                    st.Hard = HardCounts.With(st.Hard, hard, ownAfter);
            }
            var before = st.Progress;
            st.Progress = Counted(step, before, e);
            return st.Progress != before;
        }

        // Moves on once the current step's goal is reached: the step done (its rewards are owed
        // from now on), or null.
        public QuestDef FinishNewcomerStep()
        {
            var step = NewcomerStep;
            var st = State.Newcomer;
            if (step == null || st.Progress < step.Goal)
                return null;
            st.Done.Add(step.Id);
            st.Owed.Add(step.Id);
            if (HardChar is int hard && HardCounts.Of(st.Hard, hard) >= step.Goal)
                (st.OwedTo ??= new Dictionary<string, int>())[step.Id] = hard;
            st.Hard = null;
            st.Progress = 0;
            if (NewcomerStep == null)
                st.Over = true;
            return step;
        }

        // The rewards owed for the steps done, each given out once. A guest's wait, but for those
        // it can have at once (RewardDef.Now). forHard: those of the steps the Hard Mode character
        // playing did itself, which are its own; all the others go to the account.
        public List<RewardDef> TakeNewcomerRewards(bool guest = false) => TakeNewcomerRewards(guest, out _);

        public List<RewardDef> TakeNewcomerRewards(bool guest, out List<RewardDef> forHard)
        {
            forHard = new List<RewardDef>();
            var st = State.Newcomer;
            if (st == null || st.Owed.Count == 0)
                return new List<RewardDef>();
            var owed = Data.Newcomer.Where(q => st.Owed.Contains(q.Id)).ToList();
            var rewards = new List<RewardDef>();
            foreach (var q in owed)
            {
                var own = HardChar is int hard && st.OwedTo != null && st.OwedTo.TryGetValue(q.Id, out var to) && to == hard;
                (own ? forHard : rewards).AddRange(q.Rewards.Where(r => guest ? r.Now && !st.Given.Contains(q.Id) : !(r.Now && st.Given.Contains(q.Id))));
            }
            if (guest)
                st.Given.AddRange(owed.Where(q => !st.Given.Contains(q.Id) && q.Rewards.Any(r => r.Now)).Select(q => q.Id));
            else
            {
                st.Owed.Clear();
                st.Given.Clear();
                st.OwedTo = null;
            }
            return rewards;
        }

        // Swaps an unfinished quest for another of its period, a few times a period.
        public ClaimResult Reroll(string id, DateTime now)
        {
            Refresh(now);
            var found = Current().FirstOrDefault(q => q.Slot.Id == id);
            if (found.Slot == null)
                return ClaimResult.Fail("That quest has ended.");
            var ps = State.Of(found.Period);
            if (found.Slot.Claimed || found.Slot.Progress >= found.Def.Goal)
                return ClaimResult.Fail("Claim that quest instead: it's done.");
            if (ps.Rerolls >= Data.RerollsOf(found.Period))
                return ClaimResult.Fail($"You've used this {PeriodNoun(found.Period)}'s swap.");
            var ids = new HashSet<string>(ps.Quests.Select(s => s.Id));
            var groups = new HashSet<string>(ps.Quests.Where(s => s != found.Slot).Select(s => GroupOf(Data.Quest(s.Id) ?? new QuestDef { Id = s.Id })));
            var next = Draw(found.Period, ps.Key, 1, ids, groups, 1 + ps.Rerolls);
            if (next.Count == 0)
                return ClaimResult.Fail("There's no other quest to swap it for.");
            ps.Quests[ps.Quests.IndexOf(found.Slot)] = next[0];
            ps.Rerolls++;
            return new ClaimResult { Ok = true, Message = $"Swapped for {Data.Quest(next[0].Id).Title}." };
        }

        public ClaimResult ChooseColor(int rank)
        {
            if (rank < 0)
            {
                State.ColorRank = -1;
                return new ClaimResult { Ok = true, Message = "Your name has its usual colour again." };
            }
            if (rank >= Data.Ranks.Count || Data.Ranks[rank].ColorValue == 0)
                return ClaimResult.Fail("That rank has no colour.");
            if (rank > RankOf(Points))
                return ClaimResult.Fail($"Reach {Data.Ranks[rank].Name} first.");
            State.ColorRank = rank;
            return new ClaimResult { Ok = true, Message = $"Your name now shows in {Data.Ranks[rank].Name} colours." };
        }

        // Runs a change and adds a notice if it raised the rank.
        private void WithRank(ClaimResult result, Action change)
        {
            var before = RankOf(Points);
            change();
            var after = RankOf(Points);
            if (after > before)
                result.Notices.Add(new QuestNotice(QuestNotice.RankUp, $"Rank up: {Data.Ranks[after].Name}!",
                    Data.Ranks[after].ColorValue != 0 ? "A new name colour is yours: pick it in Customize (Esc menu)." : "Keep going!"));
        }

        public static string PeriodNoun(QuestPeriod p) => p switch { QuestPeriod.Daily => "day", QuestPeriod.Weekly => "week", _ => "month" };

        private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
