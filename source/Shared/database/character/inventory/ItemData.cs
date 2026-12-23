using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Shared.resources;

namespace Shared.database.character.inventory
{
    public class ItemData
    {

        public string ObjectId { get; set; }

        public int Stack { get; set; }
        public int MaxStack { get; set; }

        // the imprints on the item (Shared/resources/Imprints.cs), by ImprintKind: 0 for none; left
        // out of the JSON when it has none
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] Imprints { get; set; }

        // a pet stone given back by the Pen Keeper or /removepet: the food its pet had eaten
        // (Shared.pets.PetLevels, Player.PetPen.cs); left out when there is none
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? PetXp { get; set; }

        // a pet stone given back: the sizes its pet was grown past the stone's
        // (PetLevels.GrownSize); left out when none
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? PetGrown { get; set; }

        // a pet stone given back: how its Huge pet was tuned, steps of damage, HP and MP healing
        // (PetLevels.Tune); left out when none
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] PetTune { get; set; }

        // a pet stone given back before levels (2.6.4): the sizes the Pen Keeper raised its pet by,
        // turned into food when it's used (PetLevels.MigratedXp)
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? PetUpgrade { get; set; }

        // its corruption (Shared/resources/Corruption.cs: damage, range, rate of fire, stats), left out
        // when it has none
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] Corruption { get; set; }

        // a unique corruption: 1, a staff whose shots fly from where it aims back to its wielder
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Unique { get; set; }

        // put in the vault by a Hard Mode character: its character id. No other character takes
        // it out while that one lives (WorldServer HardModeRules); the seal goes when it's taken after.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Sealed { get; set; }

        // who sealed it, for its tooltip: the character's class, level and base fame, and whether it
        // lives (1 or 0); brought up to date each time the vault opens (WorldServer HardVault)
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] SealedBy { get; set; }

        // an item of many doses with no next one (the super elixirs): the doses it has left, counted
        // down as it's used (Player.UseItem.cs); left out while it's full
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Doses { get; set; }

        // a Realmforged item (Shared/resources/RealmLines.cs): the form chosen at the Realmforge (0 or
        // 1, left out for the first), its temper rank (1-5, left out for none), who forged it, and its
        // Chronicle: the event bosses, gods and realm closes it has helped with
        // (RealmLines.ChronicleEvents...)
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Form { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Temper { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Forger { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] Chronicle { get; set; }

        // a Shiny item (Shared/resources/ShinyRolls.cs): its rolls in tenths of a percent, the stats it
        // adds (stat, amount, ...), which Shiny of its kind it was and who found it; left out for others
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] Shiny { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[] ShinyStats { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? ShinyNo { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ShinyBy { get; set; }

        // whatever a newer server wrote that this one doesn't know: kept, and written back with the rest
        // (an old server running beside a new one, or the Testing server, would erase it otherwise)
        [JsonExtensionData]
        public IDictionary<string, JToken> Newer { get; set; }

        [JsonIgnore]
        public bool IsShiny => Shiny != null && Shiny.Length > 0;
        // one of its rolls (ShinyRolls.Damage...), 0 for none
        public int ShinyOf(int place) => Shiny != null && place < Shiny.Length ? Shiny[place] : 0;

        // Something of its own that the item's type alone doesn't say, beyond a stack's count or the
        // doses left: it must never be handed back as a plain one (Player.DeathSpin.cs).
        [JsonIgnore]
        public bool HasOwn => IsShiny || Imprints != null && Imprints.Any(i => i != 0) || resources.Corruption.Any(Corruption)
            || Unique != null || Form != null || Temper != null || Forger != null || Chronicle != null
            || PetXp != null || PetGrown != null || PetTune != null || PetUpgrade != null;

        [JsonIgnore]
        public int FormIndex => Form is int f && f == 1 ? 1 : 0;
        [JsonIgnore]
        public int TemperRank => Temper is int t ? Math.Clamp(t, 0, RealmLines.MaxTemper) : 0;
        public int ChronicleOf(int index) => Chronicle != null && index < Chronicle.Length ? Chronicle[index] : 0;

        // The doses an item of many doses with no next one has left before it's used (0 for any other
        // item, which goes or becomes its next as before): its count, or all of them while it's full.
        public static int DosesLeft(Item item, ItemData data)
        {
            if (item == null || item.Doses <= 1 || item.SuccessorId != null)
                return 0;
            return data?.Doses is int left && left > 0 ? Math.Min(left, item.Doses) : item.Doses;
        }

        // Its data once it has `left` doses: none when it's used up, else a copy keeping the rest.
        public static ItemData WithDoses(Item item, ItemData data, int left)
        {
            if (left <= 0)
                return null;
            var after = data == null ? new ItemData { ObjectId = item.ObjectId } : data.Copy();
            after.Doses = left;
            return after;
        }

        public int Imprint(ImprintKind kind) => Imprints != null && (int)kind < Imprints.Length ? Imprints[(int)kind] : 0;

        public string GetData() => JsonConvert.SerializeObject(this);

        // one of its own, with all it carries
        public ItemData Copy() => CreateData(GetData());

        public static ItemData CreateData(string json) => JsonConvert.DeserializeObject<ItemData>(json);
    }
}
