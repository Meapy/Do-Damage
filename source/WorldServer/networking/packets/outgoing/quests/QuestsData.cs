using System.Collections.Generic;
using Shared;

namespace WorldServer.networking.packets.outgoing.quests
{
    // A reward as the window shows it: fame (kind 0, amount) or an item (kind 1, its type and how
    // many).
    public struct QuestReward
    {
        public byte Kind;
        public ushort Item;
        public int Amount;

        public void Write(NetworkWriter wtr)
        {
            wtr.Write(Kind);
            wtr.Write(Item);
            wtr.Write(Amount);
        }

        public static void WriteList(NetworkWriter wtr, List<QuestReward> rewards)
        {
            wtr.Write((byte)rewards.Count);
            foreach (var r in rewards)
                r.Write(wtr);
        }
    }

    public sealed class QuestRank
    {
        public string Name;
        public int Points;
        public int Color;
    }

    public sealed class QuestPeriodInfo
    {
        public byte Period;
        public int ResetsAt;
        public byte RerollsLeft;
        public bool BonusClaimed;
        public List<QuestReward> Bonus = new List<QuestReward>();
    }

    public sealed class QuestInfo
    {
        public byte Period;
        public string Id;
        public string Title;
        public string Text;
        public int Progress;
        public int Goal;
        public bool Claimed;
        public List<QuestReward> Rewards = new List<QuestReward>();
    }

    public sealed class AchievementInfo
    {
        public string Id;
        public string Category;
        public string Title;
        public string Text;
        public byte Claimed;
        public int Progress;
        public List<int> Goals = new List<int>();
        public int NextPoints;
        public List<QuestReward> NextRewards = new List<QuestReward>();
    }

    // A gift for a while (QuestData.Gifts): until when it can be claimed (Unix seconds), and
    // whether it has been.
    public sealed class QuestGiftInfo
    {
        public string Id;
        public string Title;
        public string Text;
        public int EndsAt;
        public bool Claimed;
        public List<QuestReward> Rewards = new List<QuestReward>();
    }

    // One of a new account's First Steps (QuestData.Newcomer); the client has its own words, in
    // its language, for the ids it knows.
    public sealed class NewcomerStepInfo
    {
        public string Id;
        public string Title;
        public string Text;
        public int Goal;
        public List<QuestReward> Rewards = new List<QuestReward>();
    }

    // Everything the quest window shows (QuestTracker.BuildData), after QUESTS_REQUEST, a claim,
    // or a reset: the time, the rank and its colours, each period's reset and bonus, the quests,
    // the daily reward track, the achievements and the gifts open now, and the Customize window's
    // choices (last, so older clients, which stop reading before them, still work). QUEST_PROGRESS then updates the progress of
    // quests and achievements by their place in these lists.
    public class QuestsData : OutgoingMessage
    {
        public int Now;
        public byte Rank;
        public int Points;
        public byte ColorRank;  // 255: none chosen
        public List<QuestRank> Ranks = new List<QuestRank>();
        public List<QuestPeriodInfo> Periods = new List<QuestPeriodInfo>();
        public List<QuestInfo> Quests = new List<QuestInfo>();
        public byte LoginDay;   // the track's next day, from 0
        public bool LoginReady;
        public int LoginStreak;
        public int LoginTotal;
        public int LoginNextAt;
        public List<(bool Milestone, List<QuestReward> Rewards)> LoginDays = new List<(bool, List<QuestReward>)>();
        public List<AchievementInfo> Achievements = new List<AchievementInfo>();
        public List<QuestGiftInfo> Gifts = new List<QuestGiftInfo>();
        // The Customize window's choices, after the gifts (older clients stop before them): the
        // name colour and glow the Hall of Champions gives now (0: no place), whether the account
        // is a legend, the player's own glow (/glow, 0: none), and the sources chosen
        // (Shared.champions.LookChoice).
        public int ChampionColor;
        public int ChampionGlow;
        public bool Legend;
        public int OwnGlow;
        public byte NameFrom;
        public byte GlowFrom;
        // after them (older clients stop before it): whether the account came first in Arena
        // Season 1, solo or in a group (the hot pink glow, Shared.database.leaderboard.ArenaFirsts)
        public bool ArenaFirst;
        // after it (older clients stop before it): every ended season's glow, its colour, and
        // whether the account came first in it (glow source LookChoice.GlowArenaOf(season))
        public List<(byte Season, int Color, bool Held)> ArenaGlows = new List<(byte, int, bool)>();

        // after them (older clients stop before it): the First Steps while the account is on them
        // (else none), which one it's at, that one's progress, and whether the rewards wait until
        // the player registers (a guest)
        public List<NewcomerStepInfo> Newcomer = new List<NewcomerStepInfo>();
        public byte NewcomerAt;
        public int NewcomerProgress;
        public bool NewcomerHeld;

        // after them (older clients stop before it): whether we play a Hard Mode character, then
        // for each quest, in order: what that character did of it itself (QUEST_PROGRESS kind 3
        // updates it), whether claiming it pays, or paid, that character (QuestBook.IsHards), and
        // the class of another living Hard Mode character of the account that did all of it and
        // could claim it as its own (0: none)
        public bool Hard;
        public List<(int Own, bool Ours, ushort Other)> HardQuests = new List<(int, bool, ushort)>();

        public override MessageId MessageId => MessageId.QUESTS_DATA;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Now);
            wtr.Write(Rank);
            wtr.Write(Points);
            wtr.Write(ColorRank);
            wtr.Write((byte)Ranks.Count);
            foreach (var r in Ranks)
            {
                wtr.WriteUTF16(r.Name);
                wtr.Write(r.Points);
                wtr.Write(r.Color);
            }
            wtr.Write((byte)Periods.Count);
            foreach (var p in Periods)
            {
                wtr.Write(p.Period);
                wtr.Write(p.ResetsAt);
                wtr.Write(p.RerollsLeft);
                wtr.Write(p.BonusClaimed);
                QuestReward.WriteList(wtr, p.Bonus);
            }
            wtr.Write((byte)Quests.Count);
            foreach (var q in Quests)
            {
                wtr.Write(q.Period);
                wtr.WriteUTF16(q.Id);
                wtr.WriteUTF16(q.Title);
                wtr.WriteUTF16(q.Text);
                wtr.Write(q.Progress);
                wtr.Write(q.Goal);
                wtr.Write(q.Claimed);
                QuestReward.WriteList(wtr, q.Rewards);
            }
            wtr.Write(LoginDay);
            wtr.Write(LoginReady);
            wtr.Write(LoginStreak);
            wtr.Write(LoginTotal);
            wtr.Write(LoginNextAt);
            wtr.Write((byte)LoginDays.Count);
            foreach (var (milestone, rewards) in LoginDays)
            {
                wtr.Write(milestone);
                QuestReward.WriteList(wtr, rewards);
            }
            wtr.Write((byte)Achievements.Count);
            foreach (var a in Achievements)
            {
                wtr.WriteUTF16(a.Id);
                wtr.WriteUTF16(a.Category);
                wtr.WriteUTF16(a.Title);
                wtr.WriteUTF16(a.Text);
                wtr.Write(a.Claimed);
                wtr.Write(a.Progress);
                wtr.Write((byte)a.Goals.Count);
                foreach (var g in a.Goals)
                    wtr.Write(g);
                wtr.Write(a.NextPoints);
                QuestReward.WriteList(wtr, a.NextRewards);
            }
            wtr.Write((byte)Gifts.Count);
            foreach (var g in Gifts)
            {
                wtr.WriteUTF16(g.Id);
                wtr.WriteUTF16(g.Title);
                wtr.WriteUTF16(g.Text);
                wtr.Write(g.EndsAt);
                wtr.Write(g.Claimed);
                QuestReward.WriteList(wtr, g.Rewards);
            }
            wtr.Write(ChampionColor);
            wtr.Write(ChampionGlow);
            wtr.Write(Legend);
            wtr.Write(OwnGlow);
            wtr.Write(NameFrom);
            wtr.Write(GlowFrom);
            wtr.Write(ArenaFirst);
            wtr.Write((byte)ArenaGlows.Count);
            foreach (var (season, color, held) in ArenaGlows)
            {
                wtr.Write(season);
                wtr.Write(color);
                wtr.Write(held);
            }
            wtr.Write((byte)Newcomer.Count);
            foreach (var q in Newcomer)
            {
                wtr.WriteUTF16(q.Id);
                wtr.WriteUTF16(q.Title);
                wtr.WriteUTF16(q.Text);
                wtr.Write(q.Goal);
                QuestReward.WriteList(wtr, q.Rewards);
            }
            wtr.Write(NewcomerAt);
            wtr.Write(NewcomerProgress);
            wtr.Write(NewcomerHeld);
            wtr.Write(Hard);
            wtr.Write((byte)HardQuests.Count);
            foreach (var (own, ours, other) in HardQuests)
            {
                wtr.Write(own);
                wtr.Write(ours);
                wtr.Write(other);
            }
        }
    }
}
