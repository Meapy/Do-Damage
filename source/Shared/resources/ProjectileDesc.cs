using System.Collections.Generic;
using System.Xml.Linq;

namespace Shared.resources
{
    public class ProjectileDesc
    {
        public float Amplitude;
        public bool ArmorPiercing;
        public bool Boomerang;
        public int BulletType;
        public ConditionEffect[] Effects;
        public float Frequency;
        public float LifetimeMS;
        public float OrigSpeed;
        public float NewSpeed;
        public float Magnitude;
        public int MaxDamage;
        public int MinDamage;
        public bool MultiHit;
        public string ObjectId;
        public bool Parametric;
        public bool PassesCover;
        public float Speed;
        public bool Wavy;
        // <ZigZag/>: its Amplitude sways it in straight strokes with sharp turns (a triangle wave
        // of the same height and Frequency) rather than smoothly
        public bool ZigZag;
        // <TurnRate>: degrees a second it turns as it flies (positive clockwise), going round a
        // circle; the Rust client's `combat.rs` moves it the same way
        public float TurnRate;
        // a bleed on the enemy it hits (pets' shots): <Bleed duration="seconds">total damage</Bleed>
        public int BleedDamage;
        public int BleedDurationMS;

        public ProjectileDesc(XElement e)
        {
            BulletType = e.GetAttribute<int>("id");
            ObjectId = e.GetValue<string>("ObjectId");
            LifetimeMS = e.GetValue<float>("LifetimeMS");
            Speed = e.GetValue<float>("Speed", 100);
            OrigSpeed = e.GetValue<float>("Speed", 100);
            NewSpeed = e.GetValue<float>("Speed", 100) * 1.25f;

            var dmg = e.Element("Damage");

            if (dmg != null)
                MinDamage = MaxDamage = e.GetValue<int>("Damage");
            else
            {
                MinDamage = e.GetValue<int>("MinDamage");
                MaxDamage = e.GetValue<int>("MaxDamage");
            }

            var effects = new List<ConditionEffect>();

            foreach (var i in e.Elements("ConditionEffect"))
                effects.Add(new ConditionEffect(i));

            Effects = effects.ToArray();
            var bleed = e.Element("Bleed");
            if (bleed != null)
            {
                BleedDamage = e.GetValue<int>("Bleed");
                BleedDurationMS = (int)(bleed.GetAttribute<float>("duration") * 1000.0f);
            }
            MultiHit = e.HasElement("MultiHit");
            PassesCover = e.HasElement("PassesCover");
            ArmorPiercing = e.HasElement("ArmorPiercing");
            Wavy = e.HasElement("Wavy");
            ZigZag = e.HasElement("ZigZag");
            Parametric = e.HasElement("Parametric");
            Boomerang = e.HasElement("Boomerang");
            Amplitude = e.GetValue<float>("Amplitude", 0);
            Frequency = e.GetValue<float>("Frequency", 1);
            Magnitude = e.GetValue<float>("Magnitude", 3);
            TurnRate = e.GetValue<float>("TurnRate", 0);
        }

        // how far its Amplitude sways it at `turn` (radians): a sine, or with ZigZag a triangle wave
        // through the same points, from -1 to 1
        // where a turning shot is `elapsed` ms after it was fired at `angle`, from where it was
        // fired: round a circle of radius speed / turn
        public (double X, double Y) Turned(double elapsed, double angle, double speedMult)
        {
            var w = TurnRate * System.Math.PI / 180 / 1000;
            var r = Speed / 10000.0 * speedMult / w;
            var a1 = angle + w * elapsed;
            return (r * (System.Math.Sin(a1) - System.Math.Sin(angle)), r * (System.Math.Cos(angle) - System.Math.Cos(a1)));
        }

        public double Sway(double turn) => ZigZag ? 2 / System.Math.PI * System.Math.Asin(System.Math.Sin(turn)) : System.Math.Sin(turn);
    }
}
