using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using WorldServer.networking.packets.outgoing.quests;

namespace WorldServer.networking.packets.outgoing.community
{
    public sealed class CommunityTierInfo
    {
        public int At;
        public bool Claimed;
        public List<QuestReward> Rewards = new List<QuestReward>();
    }

    // One line of a goal's loot: the item, how many, its rarity (CommunityData.Rarities), and its
    // chance a roll, in ten-thousandths, at a tier and at the highest Overdrive level.
    public sealed class CommunityLootInfo
    {
        public ushort Item;
        public byte Count;
        public byte Rarity;
        public ushort Chance;
        public ushort Best;
    }

    // A goal's rally (Gilded Realm Pass): when it ends (Unix seconds, past or 0: none), who began
    // the last one, whether we have rallied this run, and how many accounts have.
    public sealed class CommunityRallyInfo
    {
        public string Key;
        public int EndsAt;
        public string By = "";
        public bool Mine;
        public byte Count;
    }

    public sealed class CommunityGoalInfo
    {
        public string Key;
        public string Title;
        public string Text;
        public ushort Icon;
        public bool Special;
        public int StartsAt;
        public int EndsAt;
        public bool Running;
        public int Goal;
        public int BaseGoal;
        public int Total;
        public int Participants;
        public int Minimum;
        public int Mine;
        public int Rank;
        public List<CommunityTierInfo> Tiers = new List<CommunityTierInfo>();
        public List<CommunityTierInfo> Bonus = new List<CommunityTierInfo>();
        public List<CommunityLootInfo> Loot = new List<CommunityLootInfo>();
        public byte TopCount;
        public bool TopClaimed;
        public List<QuestReward> TopRewards = new List<QuestReward>();
        public List<(string Name, int Amount)> Top = new List<(string, int)>();
    }

    // The community goals window (after COMMUNITY_REQUEST and each claim): the server's time and
    // when the week ends (Unix seconds), the tiers' names, the Overdrive levels' name and the
    // loot's rarities, then each goal running or ended recently: its run's key, what it is and the
    // object it shows, its dates, this run's goal and the goal as written, the total and how many
    // helped, the share an account needs, ours and our place (0: none), each tier's total,
    // whether we've claimed it and its rewards, the same for each Overdrive level, the loot, then
    // the top's size, prize and whether we've claimed it, and the top contributors. After the
    // goals (older clients stop reading before it): whether we hold a Gilded pass and can rally,
    // how long a rally lasts (minutes) and what it multiplies by, then each goal's rally.
    public class CommunityDataMessage : OutgoingMessage
    {
        public int Now;
        public int WeekEndsAt;
        public List<string> TierNames = new List<string>();
        public string BonusName = "";
        public List<string> Rarities = new List<string>();
        public List<CommunityGoalInfo> Goals = new List<CommunityGoalInfo>();
        public bool CanRally;
        public byte RallyMinutes = 30;
        public byte RallyMultiplier = 2;
        public List<CommunityRallyInfo> Rallies = new List<CommunityRallyInfo>();
        // we have spent the week's one rally (the next comes at WeekEndsAt)
        public bool RallySpent;
        // after it (older clients stop before it): whether we play a Hard Mode character, then for
        // each goal, in order: that character's own part of our share, and whether it alone would
        // place among the top (CommunityData.HardEarned)
        public bool Hard;
        public List<(int Own, bool Top)> HardShares = new List<(int, bool)>();

        public override MessageId MessageId => MessageId.COMMUNITY_DATA;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Now);
            wtr.Write(WeekEndsAt);
            wtr.Write((byte)TierNames.Count);
            foreach (var n in TierNames)
                wtr.WriteUTF16(n);
            wtr.WriteUTF16(BonusName ?? "");
            wtr.Write((byte)Rarities.Count);
            foreach (var n in Rarities)
                wtr.WriteUTF16(n);
            wtr.Write((byte)Goals.Count);
            foreach (var g in Goals)
            {
                wtr.WriteUTF16(g.Key);
                wtr.WriteUTF16(g.Title ?? "");
                wtr.WriteUTF16(g.Text ?? "");
                wtr.Write(g.Icon);
                wtr.Write(g.Special);
                wtr.Write(g.StartsAt);
                wtr.Write(g.EndsAt);
                wtr.Write(g.Running);
                wtr.Write(g.Goal);
                wtr.Write(g.BaseGoal);
                wtr.Write(g.Total);
                wtr.Write(g.Participants);
                wtr.Write(g.Minimum);
                wtr.Write(g.Mine);
                wtr.Write(g.Rank);
                WriteTiers(wtr, g.Tiers);
                WriteTiers(wtr, g.Bonus);
                wtr.Write((byte)g.Loot.Count);
                foreach (var l in g.Loot)
                {
                    wtr.Write(l.Item);
                    wtr.Write(l.Count);
                    wtr.Write(l.Rarity);
                    wtr.Write(l.Chance);
                    wtr.Write(l.Best);
                }
                wtr.Write(g.TopCount);
                wtr.Write(g.TopClaimed);
                QuestReward.WriteList(wtr, g.TopRewards);
                wtr.Write((byte)g.Top.Count);
                foreach (var (name, amount) in g.Top)
                {
                    wtr.WriteUTF16(name ?? "");
                    wtr.Write(amount);
                }
            }
            wtr.Write(CanRally);
            wtr.Write(RallyMinutes);
            wtr.Write(RallyMultiplier);
            wtr.Write((byte)Rallies.Count);
            foreach (var r in Rallies)
            {
                wtr.WriteUTF16(r.Key);
                wtr.Write(r.EndsAt);
                wtr.WriteUTF16(r.By ?? "");
                wtr.Write(r.Mine);
                wtr.Write(r.Count);
            }
            wtr.Write(RallySpent);
            wtr.Write(Hard);
            wtr.Write((byte)HardShares.Count);
            foreach (var (own, top) in HardShares)
            {
                wtr.Write(own);
                wtr.Write(top);
            }
        }

        private static void WriteTiers(NetworkWriter wtr, List<CommunityTierInfo> tiers)
        {
            wtr.Write((byte)tiers.Count);
            foreach (var t in tiers)
            {
                wtr.Write(t.At);
                wtr.Write(t.Claimed);
                QuestReward.WriteList(wtr, t.Rewards);
            }
        }
    }

    // One loot roll of a claim, for the client's reel: what it won (item, how many, its rarity),
    // and the reel of (item, rarity) it scrolls past, which stops at `Stop` on the prize.
    public sealed class CommunityRollInfo
    {
        public ushort Item;
        public byte Count;
        public byte Rarity;
        public byte Stop;
        public List<(ushort Item, byte Rarity)> Reel = new List<(ushort, byte)>();
    }

    // A popup or the window's answer: a claim paid (0) or refused (1), a tier or Overdrive level
    // reached by the server (2), a goal completed (3), the week's new goals (4), someone's rare
    // loot (5). A claim paid adds its loot rolls at the end, for the reel (older clients stop
    // reading before them).
    public class CommunityNotice : OutgoingMessage
    {
        // RALLY (everyone): a Gilded holder rallied a goal; RALLIED (the answer): ours began
        public const byte CLAIMED = 0, REFUSED = 1, TIER = 2, COMPLETE = 3, NEW_WEEK = 4, LOOT = 5, RALLY = 6, RALLIED = 7;

        public byte Kind;
        public string Title;
        public string Text;
        public List<CommunityRollInfo> Rolls;

        public override MessageId MessageId => MessageId.COMMUNITY_NOTICE;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Kind);
            wtr.WriteUTF16(Title ?? "");
            wtr.WriteUTF16(Text ?? "");
            if (Rolls == null || Rolls.Count == 0)
                return;
            var n = Math.Min(Rolls.Count, 255);
            wtr.Write((byte)n);
            foreach (var r in Rolls.Take(n))
            {
                wtr.Write(r.Item);
                wtr.Write(r.Count);
                wtr.Write(r.Rarity);
                wtr.Write(r.Stop);
                var reel = r.Reel.Take(255).ToList();
                wtr.Write((byte)reel.Count);
                foreach (var (item, rarity) in reel)
                {
                    wtr.Write(item);
                    wtr.Write(rarity);
                }
            }
        }
    }
}
