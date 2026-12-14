using System;
using System.IO;
using Shared.resources;
using Shared.terrain;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Magic Woods, laid out anew each visit as Exalted Sanctum lays them out
    /// (Shared.terrain.MagicWoodsLayout; its realm/worlds/MagicWoods.cs, AGPL-3.0, as this
    /// repository): glades joined by paths through a forest, the Fountain Spirit asleep under her
    /// fountain's top (MwCover) until a player comes near and strikes her waters (BehaviorDb.MagicWoods.cs,
    /// MagicWoodsFights.cs).
    /// </summary>
    public sealed class MagicWoodsWorld : World
    {
        public const string Name = "Magic Woods";

        public MagicWoodsWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Woods {Id}] {text}");

        // a new layout; the fixed map (a sample of one) only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = MagicWoodsLayout.Generate(seed, out var s);
                // uncropped, so the layout's spots are the world's
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                Log($"seed {seed}, attempt {s.Attempt}, {s.Rooms} glades, {s.Enemies} fairies, {s.RouteLength} glades to the Fountain Spirit at {s.BossX},{s.BossY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Magic Woods layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }
    }
}
