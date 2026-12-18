using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    // In a boss's outermost state: when it dies, what its Spawn, SpawnRing and KeepMinions brought in
    // (Entity.Summoner) leaves with it, rather than staying on as the realm's monsters.
    internal class MinionsLeaveWithMe : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time)
        {
            var world = host.World;
            if (world == null)
                return;
            foreach (var minion in world.Enemies.Values.Where(e => e.Summoner == host && !e.Dead).ToArray())
                world.LeaveWorld(minion);
        }
    }
}
