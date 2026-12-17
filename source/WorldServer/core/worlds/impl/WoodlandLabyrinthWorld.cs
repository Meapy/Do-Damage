using System;
using System.IO;
using Shared.resources;
using Shared.terrain;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Woodland Labyrinth, laid out anew each visit as Exalted Sanctum lays it out
    /// (Shared.terrain.WoodlandLayout; its realm/worlds/WoodlandLabyrinth.cs, AGPL-3.0, as this
    /// repository): 20 to 26 autumn rooms, the Epic Larva five or six of them away and a Swarm Tree
    /// in a treasure room behind a dark passage (BehaviorDb.Woodland.cs, WoodlandFights.cs).
    /// </summary>
    public sealed class WoodlandLabyrinthWorld : World
    {
        public const string Name = "Woodland Labyrinth";

        public WoodlandLabyrinthWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Labyrinth {Id}] {text}");

        // a new layout; the fixed map (a sample of one) only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = WoodlandLayout.Generate(seed, out var s);
                // uncropped, so the layout's spots are the world's
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                Log($"seed {seed}, attempt {s.Attempt}, {s.Rooms} rooms, {s.Enemies} monsters, {s.Route} rooms to the Epic Larva at " +
                    $"{s.BossX},{s.BossY}; the Swarm Tree at {s.TreasureX},{s.TreasureY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Woodland Labyrinth layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }
    }
}
