using System.Collections.Generic;
using Newtonsoft.Json;

namespace Shared.pass
{
    // How the season before came out, kept from the moment the next one starts until its player has
    // seen it open: its key, the season it gave way to, the tier reached, whether it was Gilded, and
    // what it paid at its end (added up).
    public sealed class PassEnded
    {
        [JsonProperty("s")] public string Key { get; set; }
        [JsonProperty("to")] public string Into { get; set; }
        [JsonProperty("t")] public int Tier { get; set; }
        [JsonProperty("g")] public bool Gilded { get; set; }
        [JsonProperty("paid")] public List<PassReward> Paid { get; set; } = new List<PassReward>();
    }

    // An account's Realm Pass, kept as JSON in the account's "pass" field (DbAccount.Pass): this
    // season's XP and claims, and the cosmetics the account owns for good (auras, name colours,
    // pet effects). Short names keep it small.
    public sealed class PassState
    {
        [JsonProperty("v")] public int Version { get; set; } = 1;
        // the season (Season.Key) the XP and claims are for; null before the first
        [JsonProperty("s")] public string Season { get; set; }
        [JsonProperty("xp")] public int Xp { get; set; }
        [JsonProperty("g")] public bool Gilded { get; set; }
        // tiers claimed, a bit each (bit 0: tier 1)
        [JsonProperty("fc")] public long FreeClaimed { get; set; }
        [JsonProperty("gc")] public long GildedClaimed { get; set; }
        // Wayfarer's Caches opened this season
        [JsonProperty("cache")] public int CachesOpened { get; set; }
        // the day (QuestPeriods.DayKey) the first dungeon of the day last paid its bonus
        [JsonProperty("first")] public int FirstDungeonDay { get; set; } = int.MinValue;
        // fame towards the next pass XP (PassXpTable.FamePer)
        [JsonProperty("fame")] public int FameCarry { get; set; }
        // the auras and name colours owned, by id, and the ones worn (0: none)
        [JsonProperty("auras")] public List<int> Auras { get; set; } = new List<int>();
        [JsonProperty("aura")] public int Aura { get; set; }
        [JsonProperty("colors")] public List<int> Colors { get; set; } = new List<int>();
        [JsonProperty("color")] public int Color { get; set; }
        // the pet effects owned, by id, and the one worn (0: none; since 2.6.6)
        [JsonProperty("pets")] public List<int> PetEffects { get; set; } = new List<int>();
        [JsonProperty("pet")] public int PetEffect { get; set; }
        // the season (its key) whose filled tiers' old marks were cleared (SeasonDef.Filled)
        [JsonProperty("filled")] public string FilledFor { get; set; }
        // the season (its key) whose XP was scaled to a changed XP per tier (SeasonDef.XpPerTierWas)
        [JsonProperty("rescaled")] public string RescaledFor { get; set; }
        // seasons whose Gilded track the account had (for the record and the Wayfarer's greetings)
        [JsonProperty("past")] public List<string> GildedSeasons { get; set; } = new List<string>();
        // the Gilded pass's [Gilded] chat title turned off (kept from season to season)
        [JsonProperty("notitle")] public bool HideTitle { get; set; }

        // the season before, until the new one has been seen opening (PassBook.Opening)
        [JsonProperty("ended", NullValueHandling = NullValueHandling.Ignore)] public PassEnded Ended { get; set; }
        // the day (QuestPeriods.DayKey) the season's end was last mentioned in chat (PassTracker.Remind)
        [JsonProperty("told")] public int ToldDay { get; set; } = int.MinValue;

        public bool FreeTaken(int tier) => (FreeClaimed & (1L << tier)) != 0;
        public bool GildedTaken(int tier) => (GildedClaimed & (1L << tier)) != 0;

        // Gilded in the season running now (season: PassData.At). The state moves to a new season
        // only when its player next plays (PassBook.Refresh), so a pass Gilded last season still
        // says Gilded until then: it ran out with its season.
        public bool GildedIn(Season season) => Gilded && season != null && Season == season.Key;

        public string ToJson() => JsonConvert.SerializeObject(this);

        public static PassState FromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return new PassState();
            try
            {
                var s = JsonConvert.DeserializeObject<PassState>(json) ?? new PassState();
                s.Auras ??= new List<int>();
                s.Colors ??= new List<int>();
                s.PetEffects ??= new List<int>();
                s.GildedSeasons ??= new List<string>();
                return s;
            }
            catch (JsonException)
            {
                return new PassState();
            }
        }
    }
}
