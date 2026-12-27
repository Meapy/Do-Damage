using System;
using System.IO;
using Shared.resources;
using Shared.terrain;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Forest Maze, laid out anew each visit as Exalted Sanctum lays it out
    /// (Shared.terrain.ForestMazeLayout; its realm/worlds/ForestMaze.cs, AGPL-3.0, as this repository):
    /// 17 to 21 clearings joined by covered passages, Mama Megamoth's behind five others
    /// (BehaviorDb.ForestMaze.cs).
    /// </summary>
    public sealed class ForestMazeWorld : World
    {
        public const string Name = "Forest Maze";

        public ForestMazeWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Forest {Id}] {text}");

        // a new layout; the fixed map (a sample of one) only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = ForestMazeLayout.Generate(seed, out var s);
                // uncropped, so the layout's spots are the world's
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                Log($"seed {seed}, {s.Rooms} rooms, {s.Enemies} monsters, Mama Megamoth at {s.BossX},{s.BossY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Forest Maze layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }
    }
}
