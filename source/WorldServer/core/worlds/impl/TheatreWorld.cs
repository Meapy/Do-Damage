using System;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Puppet Master's Theatre, laid out anew each visit as Exalted Sanctum lays it out
    /// (Shared.terrain.TheatreLayout; its realm/worlds/PuppetTheatre.cs, AGPL-3.0, as this
    /// repository).
    /// - From the spawn a run of seven rooms to the Puppet Master's stage, and 11 to 13 more rooms off
    ///   them, about one a visit the Oryx Puppet's treasure room; the halls are filled with
    ///   breakable walls.
    /// - The Puppet Master dead, his helpers go with him; an Oryx Puppet dead, its guardian
    ///   elements go.
    /// Their fights are in BehaviorDb.Puppet.cs and TheatreFights.cs.
    /// </summary>
    public sealed class TheatreWorld : World
    {
        public const string Name = "Puppet Master's Theatre";
        public const string Master = "The Puppet Master", OryxPuppet = "Oryx Puppet", Guardian = "Mini Guardian Element";
        private static readonly string[] Helpers = { "Puppet Wizard 2", "Puppet Knight 2", "Puppet Priest", "Puppet Priest 2", "False Puppet Master" };

        private TheatreLayout.Summary _layout;

        public TheatreWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Theatre {Id}] {text}");

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = TheatreLayout.Generate(seed, out var summary);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = summary;
                Log($"seed {seed}, attempt {summary.Attempt}, {summary.Rooms} rooms ({summary.RouteRooms} on the way), " +
                    $"{summary.Treasures} treasure rooms, {summary.Enemies} puppets, the Puppet Master at {summary.BossX},{summary.BossY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Theatre layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void LeaveWorld(Entity entity)
        {
            var name = (entity as Enemy)?.ObjectDesc.IdName;
            base.LeaveWorld(entity);
            if (name == Master)
            {
                Log($"the Puppet Master dies at {entity.X:0},{entity.Y:0}");
                foreach (var e in Enemies.Values.ToArray())
                    if (!FightShots.Gone(e) && Helpers.Contains(e.ObjectDesc.IdName))
                        LeaveWorld(e);
            }
            else if (name == OryxPuppet)
            {
                Log($"an Oryx Puppet dies at {entity.X:0},{entity.Y:0}");
                foreach (var e in Enemies.Values.ToArray())
                    if (!FightShots.Gone(e) && e.ObjectDesc.IdName == Guardian && e.DistTo(entity) < 12)
                        LeaveWorld(e);
            }
        }
    }
}
