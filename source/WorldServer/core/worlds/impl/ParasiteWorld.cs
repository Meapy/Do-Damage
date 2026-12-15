using System;
using System.IO;
using Shared.resources;
using Shared.terrain;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Parasite Chambers, laid out anew each visit as Exalted Sanctum lays them out
    /// (Shared.terrain.ParasiteLayout; its realm/worlds/ParasiteChambers.cs, AGPL-3.0, as this
    /// repository). The colonies and the Nightmare Colony are shielded until a barrel rolled into
    /// them bursts; a colony's death lights its room, the Nightmare Colony's maws open and shut with
    /// its phases (BehaviorDb.ParasiteChambers.cs, ParasiteFights.cs).
    /// </summary>
    public sealed class ParasiteWorld : World
    {
        public const string Name = "Parasite Chambers";

        private ParasiteLayout.Summary _layout;

        public ParasiteWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public ParasiteLayout.Summary Layout => _layout;

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Parasite {Id}] {text}");

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = ParasiteLayout.Generate(seed, out var s);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = s;
                Log($"seed {seed}, attempt {s.Attempt}, {s.Rooms} rooms, {s.Enemies} monsters, {s.Barrels} barrels, " +
                    $"{s.Treasures} treasure rooms, the Nightmare Colony entered from the {s.BossEntry}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Parasite Chambers layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }
    }
}
