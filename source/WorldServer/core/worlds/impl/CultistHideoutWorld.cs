using System;
using System.IO;
using Shared.resources;
using Shared.terrain;
using Shared.terrain.rooms;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Cultist Hideout, laid out anew each visit as Exalted Sanctum lays it out (Shared.terrain.CultLayout; its
    /// realm/worlds/CultistHideout.cs, AGPL-3.0, as this repository), and the Elder one the same of the Elder cult. The Agonized
    /// Titan's death opens it (LostHallsWorld). Malus and his four stand on the pentagram's own pieces, so they come as the world
    /// does rather than with its map; the four circles round them stay unseen until his last form. Teleporting is allowed. The fight
    /// is in CultFights.cs, its monsters in BehaviorDb.Cult.cs.
    /// </summary>
    public sealed class CultistHideoutWorld : World
    {
        public const string Name = "Cultist Hideout", ElderName = "Elder Cultist Hideout";

        public bool Elder { get; }
        internal CultLayout.Summary Layout { get; private set; }

        public CultistHideoutWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            Elder = resource.IdName == ElderName;
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Hideout {Id}] {text}");

        // a new layout; the fixed map (a sample of one) only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = CultLayout.Generate(seed, out var s);
                if (Elder)
                    RoomLayouts.ToElder(GameServer.Resources.GameData, grid);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                Layout = s;
                Log($"seed {seed}, {s.Way}, {s.Enemies} cultists in {s.Groups} groups{(s.Lore ? $", graves at {s.LoreX},{s.LoreY}" : "")}; Malus at {s.BossX},{s.BossY}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"{IdName} layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void Init()
        {
            base.Init();
            if (Layout == null)
                return;
            foreach (var (id, x, y) in CultLayout.People)
                CreateNewEntity(Elder && GameServer.Resources.GameData.IdToObjectType.ContainsKey("Elder " + id) ? "Elder " + id : id,
                    Layout.BossX + x + 0.5f, Layout.BossY + y + 0.5f);
        }

        public override void AddToWorld(Entity entity)
        {
            base.AddToWorld(entity);
            // (their other look is nothing at all)
            if (entity.ObjectDesc?.IdName.EndsWith(CultLayout.Circle) == true)
                entity.AltTextureIndex = 1;
        }
    }
}
