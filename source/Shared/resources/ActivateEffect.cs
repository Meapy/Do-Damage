using System;
using System.Xml.Linq;
using NLog;
using Shared;

namespace Shared.resources
{
    public class ActivateEffect
    {
        protected static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public readonly int Amount;
        /// IncrementStat: what goes into potion storage when the stat is at its maximum, in stat
        /// points (the amount unless the XML sets storeAmount).
        public readonly int StoreAmount;
        public readonly ConditionEffectIndex? CheckExistingEffect;
        public readonly uint Color;
        public readonly ConditionEffectIndex? ConditionEffect;
        public readonly float Cooldown;
        public readonly int DurationMS;
        public readonly int DurationMS2;
        public readonly float DurationSec;
        public readonly ActivateEffects Effect;
        public readonly float EffectDuration;
        public readonly int ImpactDamage;
        public readonly float MaximumDistance;
        public readonly int MaxTargets;
        /// PermaPet: the pet's size (petSize): Tiny, Small,
        /// Medium, Large or Oryx. Only Tiny pets' generators are sold.
        public readonly string PetSize;
        /// PermaPet: the pet's healing at level 1 (each pet its own; Shared.pets.PetLevels grows
        /// it): HP and MP restored, every so many ms (0: none).
        public readonly int PetHp, PetHpMs, PetMp, PetMpMs;
        /// PermaPet: the damage a second its kit does on one enemy (at PetLevels' 100%).
        public readonly int PetDps;
        /// PermaPet: grant the pet at its last level when the generator is used.
        public readonly bool MaxPetLevel;
        public readonly bool NoStack;
        public readonly float Radius;
        public readonly float Range;
        public readonly bool RemoveSelf;
        public readonly ushort SkinType;
        public readonly int Stats;
        public readonly int ThrowTime;
        // PoisonGrenade: how far it can be thrown (throwRange, tiles); 0 is the usual cap
        public readonly float ThrowRange;
        // ObjectToss: a wait in ms before the object appears, with no throw shown (delay="seconds"),
        // and where it appears relative to the target (offsetX, offsetY in tiles)
        public readonly int DelayMS;
        public readonly float OffsetX;
        public readonly float OffsetY;
        public readonly int TotalDamage;
        public readonly bool UseWisMod;
        public readonly int VisualEffect;
        public readonly ushort Type;
        public readonly float SuccessChange;
        public readonly float SuccessDamage;
        public readonly float FailureDamage;
        public readonly float Speed;
        public readonly float Distance;
        public readonly float AngleOffset;
        public readonly float Duration;
        public readonly string Slot;

        public string Center;
        public string DungeonName;
        public string Id;
        public string LockedName;
        public string ObjectId;
        public string Target;
        // ChangeObject (incantations): turns the nearest targetId within radius into newId, only in
        // the worlds onlyInArea lists (comma separated); customString starts the announcement
        public string TargetId;
        public string NewId;
        public string OnlyInArea;
        public string CustomString;

        public float Proc;
        public int HealthThreshold;
        public int HealthRequired;
        public float HealthRequiredRelative;
        public int ManaCost;
        public int ManaRequired;
        public int DamageThreshold;
        public string RequiredConditions;
        public float TargetMouseRange;

        public readonly int NumShots;
        public readonly float GapAngle;
        public readonly float GapTiles;
        public readonly float OffsetAngle;
        public readonly float MinDistance;
        public readonly float MaxDistance;
        // a turret's or summon's shots (the tooltip's numbers; the Mechanic's turrets fire by them,
        // Turret.cs): how many a volley and the ms between volleys
        public readonly int AllyShots;
        public readonly int AllyMs;
        // a Mechanic's turret's health (`hp`; Turret.cs): it wears all of it down over `duration`
        // unless it's healed
        public readonly int TurretHp;
        // a Druid's pearl (TidePearl.cs): its pool's damage and heal every pulse, and how many
        // pearls may be out at once
        public readonly int PulseDamage;
        public readonly int PulseHeal;
        public readonly int MaxPearls;
        // a King's scepter (Player.Decree.cs): the mana each of a decree's first Condemned enemies
        // pays him as it falls
        public readonly int TributeMp;
        // the Ice Tomb's scepter (Player.Decree.cs): a Condemned enemy that falls condemns those
        // within this many tiles of it with the same decree (Winter's Edict)
        public readonly float Spread;
        // the Elder Shatters' scepter (Player.RoyalGuard.cs): each decree calls the Royal Guard, Tom
        // and Jerry, to the King's side for this long (ms) after the last
        public readonly int GuardMs;
        // the Ice Tomb's Maw (Player.Maw.cs): the Bloodied it bites are frozen solid this long (ms)
        public readonly int Frostbite;
        // a Palemaster's graft (Player.PaleHand.cs): the damage through a soul that tears it, how far
        // it's dragged out, how many more souls the hand goes on to when a body dies; the untiered
        // ones': whether it goes on when a soul tears too, and the mana each soul torn pays
        public readonly int Brim;
        public readonly float Pull;
        public readonly int Hops;
        public readonly bool Onward;
        public readonly int TearMp;
        // the Vaelith's wings (Player.Judgement.cs): the lances the wings open with, the share off
        // each hit while folded, what each lance does, how long nothing hurts them at first (ms)
        // and the share of each blow caught they throw back
        public readonly int Blades;
        public readonly int GuardPercent;
        public readonly int LanceDamage;
        public readonly int InvulnMS;
        public readonly int ReflectPercent;
        // the Bard's lutes (Player.Ballad.cs): what a note played on the beat does where it's aimed,
        // and the Attack and Dexterity each step of the Crescendo gives the party
        public readonly int NoteDamage;
        public readonly int Harmony;

        // an Adept's quill (Player.Glyph.cs), the untiered ones': how many glyphs a line closes (3), how
        // much harder each hits (30%), the time each adds to the line, what the line burns for as it
        // lies there, how long a closed glyph stays on the ground, and whose look it has (its tier's)
        public readonly int Glyphs;
        public readonly int StepPercent;
        public readonly int MoreMS;
        public readonly int LineDamage;
        public readonly int LingerMS;
        public readonly int Look;
        // a Blademaster's jacket (Player.BladeArts.cs): Thousand Cuts takes its wearer along (the Jacket of
        // Balance's)
        public readonly bool Carry;

        public ActivateEffect(XElement e)
        {
            try
            {
                Effect = (ActivateEffects)Enum.Parse(typeof(ActivateEffects), e.Value);
            }
            catch
            {
                Log.Info($"Unknown effect: '{e.Value}'.");
                Effect = ActivateEffects.None;
            }

            Speed = e.GetAttribute("speed", 0.0f);
            Distance = e.GetAttribute("distance", 8.0f);
            AngleOffset = e.GetAttribute("angleOffset", 0.0f);

            if (e.HasAttribute("effect"))
                ConditionEffect = Utils.GetEffect(e.GetAttribute<string>("effect"));

            if (e.HasAttribute("condEffect"))
                ConditionEffect = Utils.GetEffect(e.GetAttribute<string>("condEffect"));

            if (e.HasAttribute("checkExistingEffect"))
                CheckExistingEffect = Utils.GetEffect(e.GetAttribute<string>("checkExistingEffect"));

            if (e.HasAttribute("color"))
                Color = e.GetAttribute<uint>("color");

            if (e.Attribute("skinType") != null)
                SkinType = ushort.Parse(e.Attribute("skinType").Value.Substring(2), System.Globalization.NumberStyles.AllowHexSpecifier);

            if (e.Attribute("useWisMod") != null)
                UseWisMod = e.Attribute("useWisMod").Value.Equals("true");

            if (e.Attribute("target") != null)
                Target = e.Attribute("target").Value;

            TargetId = e.Attribute("targetId")?.Value;
            NewId = e.Attribute("newId")?.Value;
            OnlyInArea = e.Attribute("onlyInArea")?.Value;
            CustomString = e.Attribute("customString")?.Value;

            if (e.Attribute("center") != null)
                Center = e.Attribute("center").Value;

            if (e.Attribute("visualEffect") != null)
                VisualEffect = Utils.FromString(e.Attribute("visualEffect").Value);

            if (e.Attribute("color") != null)
            {
                if (e.Attribute("color").Value == "-1")
                    Color = uint.MaxValue;
                else
                    Color = uint.Parse(e.Attribute("color").Value.Substring(2), System.Globalization.NumberStyles.AllowHexSpecifier);
            }

            // an attribute (noStack="true"): read as a child element, it was never set
            NoStack = e.Attribute("noStack")?.Value == "true";
            TotalDamage = e.GetAttribute<int>("totalDamage");
            Radius = e.GetAttribute<float>("radius");
            EffectDuration = e.GetAttribute<float>("condDuration");
            DurationSec = e.GetAttribute<float>("duration");
            DurationMS = (int)(DurationSec * 1000.0f);
            DurationMS2 = (int)(e.GetAttribute<float>("duration2") * 1000.0f);
            Amount = e.GetAttribute<int>("amount");
            StoreAmount = e.HasAttribute("storeAmount") ? e.GetAttribute<int>("storeAmount") : Amount;
            Range = e.GetAttribute<float>("range");
            ObjectId = e.GetAttribute<string>("objectId");
            Id = e.GetAttribute<string>("id");
            MaximumDistance = e.GetAttribute<float>("maxDistance");
            MaxTargets = e.GetAttribute<int>("maxTargets");
            PetSize = e.GetAttribute<string>("petSize");
            PetDps = e.GetAttribute<int>("petDps");
            MaxPetLevel = e.GetAttribute<bool>("maxPetLevel");
            PetHp = e.GetAttribute<int>("petHp");
            PetHpMs = e.GetAttribute<int>("petHpMs");
            PetMp = e.GetAttribute<int>("petMp");
            PetMpMs = e.GetAttribute<int>("petMpMs");
            Stats = e.GetAttribute<int>("stat");
            Cooldown = e.GetAttribute<float>("cooldown");
            RemoveSelf = e.GetAttribute<bool>("removeSelf");
            DungeonName = e.GetAttribute<string>("dungeonName");
            LockedName = e.GetAttribute<string>("lockedName");
            Slot = e.GetAttribute<string>("slot");

            NumShots = e.GetAttribute<int>("numShots");
            GapAngle = e.GetAttribute<float>("gapAngle");
            GapTiles = e.GetAttribute<float>("gapTiles");
            OffsetAngle = e.GetAttribute<float>("offsetAngle", 90);
            MinDistance = e.GetAttribute<float>("minDistance");
            MaxDistance = e.GetAttribute<float>("maxDistance", 4.4f);
            AllyShots = e.GetAttribute<int>("allyShots");
            AllyMs = e.GetAttribute<int>("allyMs");
            TurretHp = e.GetAttribute<int>("hp");
            PulseDamage = e.GetAttribute<int>("pulseDamage");
            PulseHeal = e.GetAttribute<int>("pulseHeal");
            MaxPearls = e.GetAttribute<int>("pearls", 1);
            TributeMp = e.GetAttribute<int>("tributeMp");
            Spread = e.GetAttribute<float>("spread");
            GuardMs = (int)(e.GetAttribute<float>("guard") * 1000);
            Frostbite = e.GetAttribute<int>("frostbite");
            Brim = e.GetAttribute<int>("brim");
            Pull = e.GetAttribute<float>("pull");
            Hops = e.GetAttribute<int>("hops");
            Onward = e.Attribute("onward")?.Value == "true";
            TearMp = e.GetAttribute<int>("tearMp");
            Blades = e.GetAttribute<int>("blades");
            GuardPercent = e.GetAttribute<int>("guardPercent");
            LanceDamage = e.GetAttribute<int>("lanceDamage");
            InvulnMS = (int)(e.GetAttribute<float>("invuln") * 1000);
            ReflectPercent = e.GetAttribute<int>("reflectPercent");
            NoteDamage = e.GetAttribute<int>("noteDamage");
            Harmony = e.GetAttribute<int>("harmony");
            Glyphs = e.GetAttribute<int>("glyphs", 3);
            StepPercent = e.GetAttribute<int>("step", 30);
            MoreMS = (int)(e.GetAttribute<float>("more") * 1000);
            LineDamage = e.GetAttribute<int>("lineDamage");
            LingerMS = (int)(e.GetAttribute<float>("linger") * 1000);
            Look = e.GetAttribute<int>("look", -1);
            Carry = e.Attribute("carry")?.Value == "true";

            if (e.Attribute("totalDamage") != null)
                TotalDamage = Utils.FromString(e.Attribute("totalDamage").Value);

            if (e.Attribute("impactDamage") != null)
                ImpactDamage = Utils.FromString(e.Attribute("impactDamage").Value);

            if (e.Attribute("throwTime") != null) 
                ThrowTime = (int)(float.Parse(e.Attribute("throwTime").Value) * 1000);
            else ThrowTime = 1500;
            ThrowRange = e.GetAttribute<float>("throwRange");
            DelayMS = (int)(e.GetAttribute<float>("delay") * 1000);
            OffsetX = e.GetAttribute<float>("offsetX");
            OffsetY = e.GetAttribute<float>("offsetY");

            if (e.Attribute("proc") != null)
                Proc = float.Parse(e.Attribute("proc").Value);

            if (e.Attribute("hpMinThreshold") != null)
                HealthThreshold = (int)float.Parse(e.Attribute("hpMinThreshold").Value);

            if (e.Attribute("hpRequired") != null)
                HealthRequired = (int)float.Parse(e.Attribute("hpRequired").Value);

            if (e.HasAttribute("hpRequiredRelative"))
                HealthRequiredRelative = float.Parse(e.Attribute("hpRequiredRelative").Value);

            if (e.HasAttribute("manaCost"))
                ManaCost = (int)float.Parse(e.Attribute("manaCost").Value);

            if (e.HasAttribute("manaRequired"))
                ManaRequired = (int)float.Parse(e.Attribute("manaRequired").Value);

            if (e.Attribute("damageThreshold") != null)
                DamageThreshold = (int)float.Parse(e.Attribute("damageThreshold").Value);

            if (e.HasAttribute("requiredConditions"))
                RequiredConditions = e.GetAttribute<string>("requiredConditions");

            if (e.HasAttribute("type"))
                Type = e.GetAttribute<ushort>("type");

            if (e.HasAttribute("targetMouseRange"))
                TargetMouseRange = float.Parse(e.Attribute("targetMouseRange").Value);
        }

        // A Realmforged ability tempered (RealmLines.AbilityPercent): a copy with what it does, its
        // damage and its heals or shields, at `percent` of the item's own. Counts (pearls, blades,
        // turrets), ranges and times stay as they are.
        public ActivateEffect Scaled(int percent) => ScaledTenths(percent * 10);

        // the same in tenths of a percent (a Shiny ability's power, ShinyRolls.cs)
        public ActivateEffect ScaledTenths(int permille)
        {
            if (permille == 1000)
                return this;
            var copy = (ActivateEffect)MemberwiseClone();
            foreach (var name in ScaledFields)
            {
                var f = typeof(ActivateEffect).GetField(name);
                f.SetValue(copy, (int)f.GetValue(this) * permille / 1000);
            }
            // a ward's, a forcefield's or a fountain's, a pearl's, a song's and a glyph's heal or shield
            if (AmountHeals)
                typeof(ActivateEffect).GetField(nameof(Amount)).SetValue(copy, Amount * permille / 1000);
            return copy;
        }

        private bool AmountHeals => Effect is ActivateEffects.Ward or ActivateEffects.Forcefield or ActivateEffects.FlowStrike
            or ActivateEffects.TidePearl or ActivateEffects.Ballad or ActivateEffects.DrawGlyph
            or ActivateEffects.Heal or ActivateEffects.HealNova;

        // whether scaling it changes anything: it does damage, heals or shields
        public bool Powered => AmountHeals && Amount > 0
            || System.Array.Exists(ScaledFields, name => (int)typeof(ActivateEffect).GetField(name).GetValue(this) > 0);

        // a copy with one field set (a Realmforged form's own numbers, Player.Realmforged.cs)
        public ActivateEffect With(string field, object value)
        {
            var copy = (ActivateEffect)MemberwiseClone();
            typeof(ActivateEffect).GetField(field).SetValue(copy, value);
            return copy;
        }

        private static readonly string[] ScaledFields =
        {
            nameof(ImpactDamage), nameof(TotalDamage), nameof(PulseDamage), nameof(PulseHeal), nameof(LanceDamage),
            nameof(NoteDamage), nameof(LineDamage),
        };
    }
}
