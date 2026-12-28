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
        // <Harmless/>: it hits no one, only shows where something is
        public bool Harmless;
        public float Speed;
        public bool Wavy;
        // <ZigZag/>: its Amplitude sways it in straight strokes with sharp turns (a triangle wave
        // of the same height and Frequency) rather than smoothly
        public bool ZigZag;
        // <TurnRate>: degrees a second it turns as it flies (positive clockwise), going round a
        // circle; the Rust client's `combat.rs` moves it the same way
        public float TurnRate;
        // <CircleTurnAngle>, <CircleTurnDelay>: straight out for the delay (ms), then round where it was
        // fired at that distance, the angle (degrees, positive clockwise) every delay's length
        public float CircleTurnAngle, CircleTurnDelay;
        // <Acceleration>, <AccelerationDelay>, <SpeedClamp>: from the delay (ms) on its Speed changes by
        // this much a second, up to the clamp (down to it, if it slows; 0 stops it)
        public float Acceleration, AccelerationDelay, SpeedClamp;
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
            Harmless = e.HasElement("Harmless");
            ArmorPiercing = e.HasElement("ArmorPiercing");
            Wavy = e.HasElement("Wavy");
            ZigZag = e.HasElement("ZigZag");
            Parametric = e.HasElement("Parametric");
            Boomerang = e.HasElement("Boomerang");
            Amplitude = e.GetValue<float>("Amplitude", 0);
            Frequency = e.GetValue<float>("Frequency", 1);
            Magnitude = e.GetValue<float>("Magnitude", 3);
            TurnRate = e.GetValue<float>("TurnRate", 0);
            CircleTurnAngle = e.GetValue<float>("CircleTurnAngle", 0);
            CircleTurnDelay = e.GetValue<float>("CircleTurnDelay", 0);
            Acceleration = e.GetValue<float>("Acceleration", 0);
            AccelerationDelay = e.GetValue<float>("AccelerationDelay", 0);
            SpeedClamp = e.GetValue<float>("SpeedClamp", 0);
        }

        // how far along its path it is `elapsed` ms after it was fired (the Rust client's
        // ProjectileDesc::distance)
        public double Distance(double elapsed, double speedMult)
        {
            var v0 = Speed / 10000.0;
            var d = elapsed * v0;
            var t = elapsed - AccelerationDelay;
            if (Acceleration != 0 && t > 0)
            {
                var a = Acceleration / 1e7;
                var clamp = System.Math.Max(SpeedClamp, 0) / 10000.0;
                var gain = (a > 0 ? System.Math.Max(clamp, v0) : System.Math.Min(clamp, v0)) - v0;
                var until = gain / a;
                d += t > until ? 0.5 * until * gain + (t - until) * gain : 0.5 * a * t * t;
            }
            return d * speedMult;
        }

        // where a circling shot (CircleTurnDelay) is, from where it was fired
        public (double X, double Y) Circled(double elapsed, double angle, double speedMult)
        {
            var r = Distance(System.Math.Min(elapsed, CircleTurnDelay), speedMult);
            var a = angle + CircleTurnAngle * System.Math.PI / 180 / CircleTurnDelay * System.Math.Max(0, elapsed - CircleTurnDelay);
            return (r * System.Math.Cos(a), r * System.Math.Sin(a));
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
