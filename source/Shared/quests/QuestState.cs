using System.Collections.Generic;
using Newtonsoft.Json;

namespace Shared.quests
{
    // An account's quests, daily reward track and achievements, kept as JSON in the account's
    // "progress" field (DbAccount.Progress). Short names keep it small.
    public sealed class QuestState
    {
        [JsonProperty("v")] public int Version { get; set; } = 1;
        // the achievements were filled in from the account's earlier play (QuestSeed)
        [JsonProperty("seeded")] public bool Seeded { get; set; }
        [JsonProperty("periods")] public PeriodState[] Periods { get; set; } = { new PeriodState(), new PeriodState(), new PeriodState() };
        [JsonProperty("login")] public LoginState Login { get; set; } = new LoginState();
        [JsonProperty("ach")] public Dictionary<string, AchievementState> Achievements { get; set; } = new Dictionary<string, AchievementState>();
        // the rank whose name colour the player chose (-1: none, the default colour)
        [JsonProperty("color")] public int ColorRank { get; set; } = -1;
        // the gifts claimed (QuestData.Gifts), by id
        [JsonProperty("gifts")] public List<string> Gifts { get; set; } = new List<string>();

        // First Steps (QuestData.Newcomer); null until QuestTracker has seen whether the account is new
        [JsonProperty("new", NullValueHandling = NullValueHandling.Ignore)] public NewcomerState Newcomer { get; set; }

        public PeriodState Of(QuestPeriod p) => Periods[(int)p];

        public string ToJson() => JsonConvert.SerializeObject(this);

        public static QuestState FromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return new QuestState();
            try
            {
                var s = JsonConvert.DeserializeObject<QuestState>(json) ?? new QuestState();
                if (s.Periods == null || s.Periods.Length != 3)
                    s.Periods = new[] { new PeriodState(), new PeriodState(), new PeriodState() };
                for (var i = 0; i < 3; i++)
                    s.Periods[i] ??= new PeriodState();
                s.Login ??= new LoginState();
                s.Achievements ??= new Dictionary<string, AchievementState>();
                s.Gifts ??= new List<string>();
                if (s.Newcomer != null)
                {
                    s.Newcomer.Done ??= new List<string>();
                    s.Newcomer.Owed ??= new List<string>();
                    s.Newcomer.Given ??= new List<string>();
                    s.Newcomer.Rescues ??= new List<string>();
                }
                return s;
            }
            catch (JsonException)
            {
                return new QuestState();
            }
        }
    }

    // The steps are kept by id, so the list can be changed while accounts are on it.
    public sealed class NewcomerState
    {
        // nothing (more) to do: every step done, or an account from before them
        [JsonProperty("over")] public bool Over { get; set; }
        [JsonProperty("done")] public List<string> Done { get; set; } = new List<string>();
        // done, but not paid yet: a guest's wait until they register
        [JsonProperty("owed")] public List<string> Owed { get; set; } = new List<string>();
        // of those owed, what a guest was given at once (RewardDef.Now)
        [JsonProperty("given")] public List<string> Given { get; set; } = new List<string>();
        // the current step's progress
        [JsonProperty("p")] public int Progress { get; set; }
        // what each Hard Mode character did of it itself, as a quest's (QuestSlot.Hard)
        [JsonProperty("h", NullValueHandling = NullValueHandling.Ignore)] public Dictionary<int, int> Hard { get; set; }
        // of the steps owed, those a Hard Mode character did itself: its rewards
        [JsonProperty("owedTo", NullValueHandling = NullValueHandling.Ignore)] public Dictionary<string, int> OwedTo { get; set; }

        // ---- their guide (WorldServer/core/adventurers/Guides.cs)
        // sent away with "I know my way": the steps go on without
        [JsonProperty("off")] public bool Off { get; set; }
        // deaths one of the Company has saved them from, once each (GuideRules.Rescue)
        [JsonProperty("saved")] public List<string> Rescues { get; set; } = new List<string>();
        // a line waiting for them in the Nexus: "rescue" or "death"
        [JsonProperty("say", NullValueHandling = NullValueHandling.Ignore)] public string Say { get; set; }
        // the first character, whose experience counts double, and the one last seen
        [JsonProperty("first")] public int FirstChar { get; set; } = -1;
        [JsonProperty("char")] public int LastChar { get; set; } = -1;
        // potions of max defense given again after a death
        [JsonProperty("kits")] public int Kits { get; set; }
        // the character that has had one
        [JsonProperty("kit")] public int KitChar { get; set; } = -1;
    }

    public sealed class PeriodState
    {
        // the period it's for (QuestPeriods.Key); -1 until the first is drawn
        [JsonProperty("key")] public int Key { get; set; } = -1;
        [JsonProperty("quests")] public List<QuestSlot> Quests { get; set; } = new List<QuestSlot>();
        [JsonProperty("bonus")] public bool BonusClaimed { get; set; }
        [JsonProperty("rerolls")] public int Rerolls { get; set; }
    }

    public sealed class QuestSlot
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("p")] public int Progress { get; set; }
        [JsonProperty("c")] public bool Claimed { get; set; }
        // what each Hard Mode character of the account did of it itself, by character id: with the
        // whole goal its own, the rewards are its own too (QuestBook.HardChar)
        [JsonProperty("h", NullValueHandling = NullValueHandling.Ignore)] public Dictionary<int, int> Hard { get; set; }
        // the Hard Mode character it was claimed for; null: for the account
        [JsonProperty("cf", NullValueHandling = NullValueHandling.Ignore)] public int? ClaimedFor { get; set; }

        public int DoneBy(int charId) => HardCounts.Of(Hard, charId);
    }

    // Progress by Hard Mode character id; no dictionary when there's none.
    public static class HardCounts
    {
        public static int Of(Dictionary<int, int> counts, int charId) => counts != null && counts.TryGetValue(charId, out var n) ? n : 0;

        public static Dictionary<int, int> With(Dictionary<int, int> counts, int charId, int n)
        {
            counts ??= new Dictionary<int, int>();
            counts[charId] = n;
            return counts;
        }
    }

    public sealed class LoginState
    {
        // the day of the track the next reward is (0-based); it moves on only when one is claimed
        [JsonProperty("step")] public int Step { get; set; }
        // the day (QuestPeriods.DayKey) the last reward was claimed
        [JsonProperty("last")] public int LastDay { get; set; } = int.MinValue;
        // days in a row with a reward claimed, and all rewards claimed
        [JsonProperty("streak")] public int Streak { get; set; }
        [JsonProperty("total")] public int Total { get; set; }
    }

    public sealed class AchievementState
    {
        [JsonProperty("p")] public int Progress { get; set; }
        // tiers claimed
        [JsonProperty("t")] public int Claimed { get; set; }
        // what was counted already, for "distinct" achievements (dungeon names)
        [JsonProperty("set", NullValueHandling = NullValueHandling.Ignore)] public List<string> Seen { get; set; }
    }
}
