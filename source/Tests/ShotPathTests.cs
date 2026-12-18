using System.Xml.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // Where a shot is, as the Rust client draws it (client-rs/crates/world/src/combat.rs has the same
    // numbers in its tests): circling shots and ones that speed up or stop.
    public class ShotPathTests
    {
        private static ProjectileDesc Shot(string xml) => new ProjectileDesc(XElement.Parse($"<Projectile id=\"0\"><ObjectId>x</ObjectId><Damage>1</Damage>{xml}</Projectile>"));

        private static void At(ProjectileDesc d, int ms, double x, double y)
        {
            var p = Player.ValidatedProjectile.GetPosition(ms, 1, d, 0, 1);
            Assert.Equal(x, p.X, 3);
            Assert.Equal(y, p.Y, 3);
            var v = new Player.ValidatedProjectile(1, 1, default, 0, 0, 1, Player.DamageType.Enemy, d, false);
            p = v.GetPosition(ms, 1, d, 1);
            Assert.Equal(x, p.X, 3);
            Assert.Equal(y, p.Y, 3);
        }

        [Fact]
        public void ACirclingShotFliesOutThenRound()
        {
            var d = Shot("<Speed>100</Speed><LifetimeMS>8000</LifetimeMS><CircleTurnAngle>45</CircleTurnAngle><CircleTurnDelay>500</CircleTurnDelay>");
            At(d, 250, 2.5, 0);
            At(d, 500, 5, 0);
            At(d, 1500, 0, 5);
            At(d, 4500, 5, 0);
        }

        [Fact]
        public void AShotSpeedsUpOrStopsAfterItsDelay()
        {
            var d = Shot("<Speed>0</Speed><LifetimeMS>1000</LifetimeMS><Acceleration>1000</Acceleration><AccelerationDelay>200</AccelerationDelay><SpeedClamp>100</SpeedClamp>");
            At(d, 200, 0, 0);
            At(d, 300, 0.5, 0);
            At(d, 500, 2.5, 0);
            var s = Shot("<Speed>100</Speed><LifetimeMS>1000</LifetimeMS><Acceleration>-10000</Acceleration><AccelerationDelay>500</AccelerationDelay>");
            At(s, 500, 5, 0);
            At(s, 900, 5.05, 0);
        }
    }
}
