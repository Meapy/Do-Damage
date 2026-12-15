namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        // Speeds in the fights ported from Exalted Sanctum (AGPL-3.0, as this repository): their x
        // moves 5.55x + 0.74 tiles a second. EsTps is that, for our Charge and Orbit; EsWalk a
        // fifth of it, for our Follow, Wander, StayBack, Protect, ReturnToSpawn, StayCloseToSpawn
        // and CircleSpawn.
        private static double EsTps(double x) => 5.55 * x + 0.74;
        private static double EsWalk(double x) => EsTps(x) / 5;
    }
}
