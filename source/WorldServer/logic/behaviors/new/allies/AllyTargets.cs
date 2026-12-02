using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // What an ally goes for: the nearest hostile monster within `range`, or with `condemnedFirst`
    // (the Royal Guard's, Player.RoyalGuard.cs) the nearest one under a King's decree there, if any.
    internal static class AllyTargets
    {
        public static bool Hostile(Entity e) =>
            e is Enemy en && en.AllyOwnerId == -1 && !en.HasConditionEffect(ConditionEffectIndex.Invincible);

        public static Entity Pick(Entity host, double range, bool condemnedFirst)
        {
            if (condemnedFirst)
            {
                var condemned = host.GetNearestEntity(range, false, e => Hostile(e) && e is Enemy { IsCondemned: true });
                if (condemned != null)
                    return condemned;
            }
            return host.GetNearestEntity(range, false, Hostile);
        }
    }
}
