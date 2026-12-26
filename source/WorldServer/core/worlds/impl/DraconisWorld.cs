using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.core.structures;
using WorldServer.logic;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.worlds.impl
{
    /// <summary>The four elemental dragons, Red Pyyr, Blue Nikao, Green Limoz).</summary>
    public enum LodDragon { Pyyr, Nikao, Limoz, Feargus }

    // Five 33 x 33 rooms that no way joins: the Altar's hall in the middle (the Altar of Draconis on 128.5,127.5, a dragon
    // statue on each side), Pyyr's to the west, Nikao's north, Limoz's east, Feargus's south. Hitting a statue picks its
    // dragon; a teleporter takes the players to its room and its Death Statue brings them back. The order the four die in
    // shapes every later fight (DraconisWorld.Order.cs: the first changes the later rooms, the second adds its shots, the
    // third its minions' shots, the fourth helps the Ivory Wyvern), whose fight is in the hall once all four are dead. The
    // fights are BehaviorDb.LairOfDraconis*.cs.
    public partial class DraconisWorld : World
    {
        public const string MAP = "wServer.realm.worlds.lairofdraconis.jm";

        internal const float AltarX = 128.5f, AltarY = 127.5f;
        // the players' arrival in the hall.
        internal const float SpawnX = 123.5f, SpawnY = 122.5f;
        // the hall's inner walls (x 116-140, y 115-139) stand until the Wyvern; its outer ring (x 111-145, y 110-144) is walled with it
        internal const int HallLeft = 116, HallTop = 115, HallRight = 140, HallBottom = 139;
        internal const int RingLeft = 111, RingTop = 110, RingRight = 145, RingBottom = 144;

        internal sealed class DragonInfo
        {
            public LodDragon Kind;
            public string Short, Dragon, Fourth, Statue, Teleporter, DeathStatue, IvoryStatue, IvorySupport, IvorySoul, Element;
            public float StatueX, StatueY, RoomX, RoomY, SoulX, SoulY;
            public string Chosen;                       // the Altar's line as its statue is chosen
            public string Opening;                      // the dragon's line fought first
            public Dictionary<LodDragon, string> After; // its line fought right after that dragon

            public string Soul(int position) { return "LOD " + Short + " Soul " + position; }
            public string Boost { get { return "LOD " + Short + " Soul Boost"; } }
        }

        // places: each statue.
        internal static readonly DragonInfo[] Dragons =
        {
            new DragonInfo
            {
                Kind = LodDragon.Pyyr, Short = "Pyyr", Dragon = "LOD Pyyr the Crimson Dragon", Fourth = "Pyyr the Wicked", Element = "Red",
                StatueX = 119.5f, StatueY = 127.5f, RoomX = 81.5f, RoomY = 127.5f, SoulX = 124.5f, SoulY = 127.5f,
                Chosen = "Pyyr will rend your flesh and char your bones!",
                Opening = "You will soon join the ash among this chamber!",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Feargus, "The winds, they howl with rage. Has Feargus truly perished?" },
                    { LodDragon.Limoz, "There is disturbance within the earth. It shall once more claim your bodies!" },
                    { LodDragon.Nikao, "As water tempers flames, Nikao's spirit enhances my might!" }
                }
            },
            new DragonInfo
            {
                Kind = LodDragon.Nikao, Short = "Nikao", Dragon = "LOD Nikao the Azure Dragon", Fourth = "Nikao the Defiler", Element = "Blue",
                StatueX = 128.5f, StatueY = 118.5f, RoomX = 128.5f, RoomY = 81.5f, SoulX = 128.5f, SoulY = 123.5f,
                Chosen = "Do not let Nikao's tranquil surroundings fool you!",
                Opening = "Who disturbs my tranquil waters? You shall soon be acquainted with their depths!",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Feargus, "The gales of the sea have ceased, but my tides rage stronger than ever!" },
                    { LodDragon.Limoz, "Limoz was weak to fall to you!" },
                    { LodDragon.Pyyr, "The power of Pyyr courses through me!" }
                }
            },
            new DragonInfo
            {
                Kind = LodDragon.Limoz, Short = "Limoz", Dragon = "LOD Limoz the Veridian Dragon", Fourth = "Limoz the Plague Bearer", Element = "Green",
                StatueX = 137.5f, StatueY = 127.5f, RoomX = 174.5f, RoomY = 127.5f, SoulX = 132.5f, SoulY = 127.5f,
                Chosen = "Limoz has steeled himself for your arrival!",
                Opening = "Abandon your weapons, mortals. My own hide is but one of my defenses!",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Pyyr, "The earth grows warmer. It means to engulf you, mortals." },
                    { LodDragon.Nikao, "Nikao's waters have only strengthened my control!" },
                    { LodDragon.Feargus, "You fools! Feargus will not go unavenged!" }
                }
            },
            new DragonInfo
            {
                Kind = LodDragon.Feargus, Short = "Feargus", Dragon = "LOD Feargus the Obsidian Dragon", Fourth = "Feargus the Demented", Element = "Black",
                StatueX = 128.5f, StatueY = 136.5f, RoomX = 128.5f, RoomY = 174.5f, SoulX = 128.5f, SoulY = 131.5f,
                Chosen = "Listen as the winds stir... Feargus will consume you!",
                Opening = "Only a fool would challenge the air itself.",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Pyyr, "Pyyr is vanquished, then. This quest will only lead you to ruin." },
                    { LodDragon.Nikao, "Slaying Nikao will bring no peace to the waters!" },
                    { LodDragon.Limoz, "The earth quakes as a result of your folly!" }
                }
            }
        };

        internal static DragonInfo Of(LodDragon d) { return Dragons[(int)d]; }

        internal static DragonInfo OfStatue(string objectId)
        {
            return Dragons.FirstOrDefault(d => d.Statue == objectId);
        }

        static DraconisWorld()
        {
            foreach (var d in Dragons)
            {
                d.Statue = "LOD " + d.Short + " Statue";
                d.Teleporter = "LOD " + d.Short + " Teleporter";
                d.DeathStatue = "LOD " + d.Short + " Death Statue";
                d.IvoryStatue = "LOD " + d.Short + " Ivory Statue";
                d.IvorySupport = "LOD " + d.Short + " Ivory Support Statue";
                d.IvorySoul = "LOD Ivory " + d.Short + " Soul";
            }
        }

        public const string Name = "Lair of Draconis", WyvernName = "The Ivory Wyvern", Wyvern = "LOD Ivory Wyvern";
        public const string ElderName = "Lair of Elder Draconis", ElderWyvernName = "The Elder Ivory Wyvern", ElderWyvern = "Elder Ivory Wyvern";

        /// <summary>The Elder lair: the same hall and fights, every tile and monster its Elder copy (Id).</summary>
        internal readonly bool Elder;

        /// <summary>Dragons already dead as it opens, in order ("pyyr,feargus", for tests): their rooms and the Altar as those
        /// deaths leave them; "all" opens on the Wyvern, the four fallen in an order picked at random.</summary>
        private string startAt;
        private bool changed;                       // a square has changed: the players are sent it with their next update

        public DraconisWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            Elder = IdName is ElderName or ElderWyvernName;
            startAt = IdName is WyvernName or ElderWyvernName ? "all" : "";
        }

        internal void Log(string text) => StaticLogger.Instance.Info($"[Draconis {Id}] {text}");

        /// <summary>Still in this world (an entity told to leave is Dead until the tick ends).</summary>
        internal bool Here(Entity e) => e != null && !e.Dead && e.World == this;

        internal Entity Add(string name, float x, float y)
        {
            var e = CreateNewEntity(IdHere(name), x, y);
            if (e == null) throw new InvalidOperationException("no object called " + name);
            return e;
        }

        internal void Remove(Entity e)
        {
            if (Here(e)) LeaveWorld(e);
        }

        internal void PutObject(int x, int y, ushort type)
        {
            if (Map[x, y].ObjType == type) return;
            if (type == 0) TombCourt.Court.Unplace(Map[x, y]);
            else TombCourt.Court.Place(this, Map[x, y], type, null);
            changed = true;
        }

        internal void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            TombCourt.Court.SetGround(this, Map[x, y], ground);
            changed = true;
        }

        internal void Show(ShowEffect effect) => Broadcast(effect);

        /// <summary>Something thrown: the object's own picture (or a ball of the colour), from one spot to the other in ms.</summary>
        internal void Thrown(Entity by, string picture, uint colour, float fromX, float fromY, float toX, float toY, int ms)
        {
            Show(new ShowEffect
            {
                EffectType = picture != null ? EffectType.BeachBall : EffectType.Throw, TargetObjectId = picture != null ? by.Id : -1,
                Pos1 = new Position(toX, toY), Pos2 = new Position(fromX, fromY), Color = new ARGB(colour),
                Duration = picture != null ? ms : Math.Max(1, (int)Math.Round(ms / 1000.0)), ObjectType = picture != null ? Type(picture) : (ushort)0
            });
            Show(new ShowEffect
            {
                EffectType = EffectType.GroundMark, TargetObjectId = by.Id, Pos1 = new Position(toX, toY), Pos2 = new Position(0.9f, 0),
                Color = new ARGB(colour), Duration = ms
            });
        }

        internal ushort Type(string id) => GameServer.Resources.GameData.IdToObjectType[IdHere(id)];

        // a monster, wall or tile's id here: its Elder copy's in the Elder lair, where it has one
        private string IdHere(string id)
        {
            if (!Elder) return id;
            if (id == Wyvern) return ElderWyvern;
            var data = GameServer.Resources.GameData;
            var elder = "Elder " + id;
            return data.IdToObjectType.ContainsKey(elder) || data.IdToTileType.ContainsKey(elder) ? elder : id;
        }

        /// <summary>The object's id, an Elder copy's regular one.</summary>
        internal static string IdOf(Entity e)
        {
            var id = e.ObjectDesc?.IdName ?? "";
            return id == ElderWyvern ? Wyvern : id.StartsWith("Elder LOD ", StringComparison.Ordinal) ? id.Substring(6) : id;
        }

        internal ushort Ground(string id) => GameServer.Resources.GameData.IdToTileType[IdHere(id)];

        /// <summary>A line to everyone in the world under the speaker's name.</summary>
        internal void Say(Entity who, string name, string text, int bubble = 10)
        {
            if (who == null) return;
            Broadcast(new Text
            {
                Name = "#" + name, ObjectId = who.Id, NumStars = -1, BubbleTime = (byte)bubble, Recipient = "", Txt = text
            });
        }

        internal static bool Inside(Entity e, float left, float top, float right, float bottom)
        {
            return e.X >= left && e.X <= right && e.Y >= top && e.Y <= bottom;
        }

        internal bool InHall(Entity e) { return Inside(e, RingLeft, RingTop, RingRight + 1, RingBottom + 1); }

        internal static bool InRoom(Entity e, DragonInfo d) { return Inside(e, d.RoomX - 17, d.RoomY - 17, d.RoomX + 17, d.RoomY + 17); }
    }
}
