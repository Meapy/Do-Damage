using System;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Deadwater Docks, laid out anew each visit as Exalted Sanctum lays them out
    /// (Shared.terrain.DocksLayout; its realm/worlds/DeadwaterDocks.cs, AGPL-3.0, as this repository).
    /// - Islands and ships joined by walkways over the sea, from the spawn to Jon Bilgewater's ship,
    ///   with the booty room and a wreck off to the side.
    /// - The Calamity Crab starts on sand well away from the spawn and walks from island to island;
    ///   it won't set foot on a ship (DocksCrab).
    /// - Cannons fire the way their room points them (CannonAngle).
    /// - An explosive barrel broken blows up: 120 damage within 4.5 tiles.
    /// Jon fights on his ship and sinks it as he goes (BehaviorDb.DeadwaterDocks.cs, DocksFights.cs).
    /// </summary>
    public sealed class DocksWorld : World
    {
        public const string Name = "Deadwater Docks";
        public const string Crab = "Deadwater Docks Calamity Crab";
        public const string ExplosiveBarrel = "Docks Barrel Explosive";
        public const double BarrelRadius = 4.5;
        public const int BarrelDamage = 120;

        private DocksLayout.Summary _layout;

        public DocksWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public DocksLayout.Summary Layout => _layout;

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Docks {Id}] {text}");

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = DocksLayout.Generate(seed, out var summary);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = summary;
                Log($"seed {seed}, attempt {summary.Attempt}, {summary.Rooms} rooms ({summary.RouteRooms} on the way), " +
                    $"Jon at {summary.JonX},{summary.JonY}, the booty at {summary.BootyX},{summary.BootyY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Docks layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void Init()
        {
            base.Init();
            if (_layout == null || _layout.CrabSand.Count == 0)
                return;
            var (x, y) = _layout.CrabSand[Random.Shared.Next(_layout.CrabSand.Count)];
            if (CreateNewEntity(Crab, x + 0.5f, y + 0.5f) != null)
                Log($"the Calamity Crab starts at {x},{y}");
        }

        // the way the cannon on (x, y) fires, as its room points it
        public bool CannonAngle(int x, int y, out double angle)
        {
            angle = 0;
            return _layout != null && _layout.CannonAngles.TryGetValue((x, y), out angle);
        }

        // the crabs keep off the ships
        public override bool MonsterShuns(Enemy e, float x, float y) =>
            e.ObjectDesc.IdName.EndsWith(" Crab") && DocksCrab.OnShip(this, x, y);

        public override void LeaveWorld(Entity entity)
        {
            var blows = entity is StaticObject barrel && barrel.Vulnerable && barrel.Health <= 0 &&
                        barrel.ObjectDesc?.IdName == ExplosiveBarrel;
            var at = new Position(entity.X, entity.Y);
            if (entity is Enemy e && e.ObjectDesc.IdName is "Jon Bilgewater the Pirate King" or "Deadwater Docks Bartholomew" or Crab)
                Log($"{e.ObjectDesc.IdName} dies at {e.X:0},{e.Y:0}");
            base.LeaveWorld(entity);
            if (blows)
            {
                Log($"a barrel blows up at {at.X:0},{at.Y:0}");
                ThicketFights.Blast(this, entity, at, BarrelRadius, BarrelDamage, 0xFFFF6A1A, ConditionEffectIndex.Nothing, 0);
            }
        }
    }
}
