using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;

namespace WorldServer.core.worlds
{
    /// <summary>
    /// An Empowered monster in a realm (an Empowered event's) opens the Elder form of the dungeon it
    /// would open, where the dungeon has one: DropPortalOnDeath for most, PlaceMapAtDeath for a death
    /// set piece's portal (the Ghost Ship's Davy Jones' Locker). It stays open as long as the
    /// dungeon's own portal would have.
    /// </summary>
    public static class ElderPortals
    {
        /// <summary>Each dungeon portal and its Elder dungeon's.</summary>
        public static readonly Dictionary<string, string> ElderOf = new Dictionary<string, string>
        {
            ["Pirate Cave Portal"] = "Elder Pirate Cave Portal",
            ["Spider Den Portal"] = "Elder Spider Den Portal",
            ["Snake Pit Portal"] = "Elder Snake Pit Portal",
            ["Glowing Portal"] = "Elder Sprite World Portal",
            ["Undead Lair Portal"] = "Elder Undead Lair Portal",
            ["Abyss of Demons Portal"] = "Elder Abyss Portal",
            ["Tomb of the Ancients Portal"] = "Elder Tomb Portal",
            ["Ocean Trench Portal"] = "Elder Ocean Trench Portal",
            ["Davy Jones' Locker Portal"] = "Elder Davy Portal",
            ["Lair of Draconis Portal"] = "Elder Draconis Portal",
            ["Manor of the Immortals Portal"] = "Elder Manor Portal",
            ["Forbidden Jungle Portal"] = "Elder Jungle Portal",
            ["Beachzone Portal"] = "Elder Beach Portal",
            ["Haunted Cemetery Portal"] = "Elder Haunted Cemetery Portal",
            ["Ice Cave Portal"] = "Elder Ice Cave Portal",
            ["Ice Tomb Portal"] = "Elder Ice Tomb Portal",
            ["Ivory Wyvern Portal"] = "Elder Ivory Wyvern Portal",
            ["Mad Lab Portal"] = "Elder Mad Lab Portal",
            ["The Shatters"] = "Elder Shatters Portal",
            ["Lost Halls Portal"] = "Elder Lost Halls Portal",
        };

        /// <summary>Whether this monster's portals open Elder dungeons: an Empowered one, in a realm.</summary>
        public static bool Opens(Entity host) => host is Enemy { Empowered: not null } && host.World is { IsRealm: true };

        /// <summary>The Elder form of this portal, or the portal itself when its dungeon has none.</summary>
        public static ushort For(XmlData data, ushort portal)
        {
            if (data.ObjectTypeToId.TryGetValue(portal, out var id) && ElderOf.TryGetValue(id, out var elder)
                && data.IdToObjectType.TryGetValue(elder, out var type) && data.Portals.ContainsKey(type))
                return type;
            return portal;
        }

        /// <summary>
        /// Swaps the portals a death set piece just placed (the entities waiting to join from
        /// <paramref name="from"/> on) for their Elder forms, in the same place and with the same id.
        /// </summary>
        public static void SwapPending(World world, int from)
        {
            var data = world.GameServer.Resources.GameData;
            world.ReplacePending(from, e =>
            {
                if (e is not Portal)
                    return e;
                var elder = For(data, e.ObjectType);
                if (elder == e.ObjectType)
                    return e;
                var entity = Entity.Resolve(world.GameServer, elder);
                if (entity == null)
                    return e;
                entity.Id = e.Id;
                entity.Init(world);
                entity.Move(e.X, e.Y);
                entity.Z = e.Z;
                return entity;
            });
        }

        /// <summary>Puts a portal in the world; in a realm it closes after <paramref name="timeoutSec"/> (0: never).</summary>
        public static void Open(World world, Entity entity, int timeoutSec)
        {
            var expires = timeoutSec != 0 && world.IsRealm;
            if (expires)
                entity.SetLifetime(timeoutSec * 1000);
            world.EnterWorld(entity);

            // in a dungeon the portals a monster drops (the realm portal, an Elder dungeon) stay
            // open; only those in a realm close, or the realm would fill up with them
            if (expires)
                world.StartNewTimer(timeoutSec * 1000, (w, t) =>
                {
                    try { w.LeaveWorld(entity); }
                    //couldn't remove portal, Owner became null. Should be fixed with RealmManager implementation
                    catch { System.Console.WriteLine("Couldn't despawn portal."); }
                });
        }
    }
}
