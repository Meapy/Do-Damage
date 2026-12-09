using System;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.logic.behaviors
{
    public class PlaceMapAtDeath : Behavior
    {
        private readonly string jmMap;
        private readonly bool UseSpawnPoint;

        public PlaceMapAtDeath(string filePath, bool useSpawnPoint)
        {
            jmMap = filePath;
            UseSpawnPoint = useSpawnPoint;
        }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
            // Not in the arenas: the walls would shut the wave's monsters in where nobody can reach them.
            if (host.World.IdName.Contains("Arena"))
                return;

            var pos = UseSpawnPoint ? new IntPoint((int)host.SpawnPoint.Value.X, (int)host.SpawnPoint.Value.Y) : new IntPoint((int)host.X, (int)host.Y);

            var data = SetPieces.MapFor(host.World, jmMap);
            if (data == null)
            {
                Console.WriteLine($"[{GetType().Name}] Invalid RenderSetPiece {jmMap}");
                return;
            }
            // an Empowered event's death set piece opens the Elder form of its dungeon (the Ghost
            // Ship's Davy Jones' Locker)
            var placedFrom = host.World.PendingCount;
            SetPieces.RenderFromData(host.World, pos, data);
            if (ElderPortals.Opens(host))
                ElderPortals.SwapPending(host.World, placedFrom);

            foreach (var player in host.World.Players.Values)
                player.UpdateTiles();
        }
    }
}
