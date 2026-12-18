using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Beachzone and its Elder version: a beach party on Exalted Sanctum's island (its map,
    /// AGPL-3.0, as this repository; the party is ours). The map is tools/build_beachzone.py's.
    /// - Three hosts run a game each, in any order: Captain Pinch's volleyball in the north, the Tiki
    ///   Barkeep's last call in the south, the Big Kahuna's surf in the east. Beating one lights a
    ///   torch by the dance floor.
    /// - The Masked Party God dances on it, untouchable, until the three are lit; then he lights the
    ///   fourth and fights (BehaviorDb.Beachzone.cs, BeachzoneFights.cs).
    /// - The floor is four colours in blocks of 4x4. Until he fights it twinkles; in the fight he calls
    ///   a colour and everyone must be on it (DanceFloor).
    /// The Elder version places the Elder copies and keeps its own darker floor.
    /// </summary>
    public sealed class BeachzoneWorld : World
    {
        public const string Name = "Beachzone", ElderName = "Elder Beach Zone";
        public const string God = "Masked Party God", Pinch = "Captain Pinch", Barkeep = "Tiki Barkeep", Kahuna = "The Big Kahuna";
        public static readonly string[] Hosts = { Pinch, Barkeep, Kahuna };
        // what a game leaves behind goes with its host
        public static readonly Dictionary<string, string[]> Helpers = new Dictionary<string, string[]>
        {
            { Pinch, new[] { "Party Crab", "Giant Beach Ball" } },
            { Barkeep, new[] { "Sunburnt Tourist", "Coconut Monkey", "Flaming Tiki" } },
            { Kahuna, new[] { "Surfing Shark" } },
            { God, new[] { "Conga Dancer", "Party Beach Ball" } }
        };

        // the floor: 16x16 from here, in blocks of four (the same as tools/build_beachzone.py)
        public const int FloorX = 48, FloorY = 45, FloorSize = 16, Block = 4;
        public static readonly string[] Colours = { "Pink", "Blue", "Green", "Yellow" };
        public static readonly int[][] Blocks = { new[] { 0, 1, 2, 3 }, new[] { 2, 3, 0, 1 }, new[] { 3, 2, 1, 0 }, new[] { 1, 0, 3, 2 } };
        // the court, whose edges the ball bounces off
        public const float CourtLeft = 46, CourtTop = 27, CourtRight = 67, CourtBottom = 36;

        public static readonly (float X, float Y) GodSpot = (56, 53), PinchSpot = (56.5f, 31.5f), BarkeepSpot = (56.5f, 75.5f), KahunaSpot = (84.5f, 58.5f);
        public static readonly (float X, float Y)[] Torches = { (46.5f, 43.5f), (65.5f, 43.5f), (46.5f, 62.5f), (65.5f, 62.5f) };

        private const int TwinkleMs = 900, SeenFrom = 24;

        private readonly Random _random = new Random();
        private readonly Entity[] _torches = new Entity[Torches.Length];
        private readonly HashSet<string> _won = new HashSet<string>();
        private int _twinkle;
        private bool _godDead;

        public BeachzoneWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            Elder = resource.IdName == ElderName;
        }

        public bool Elder { get; }
        public bool Ready => _won.Count >= Hosts.Length;
        public int Won => _won.Count;
        public Entity PartyGod { get; private set; }

        // the god still dances: no quest yet, the three hosts are
        public bool Waits(Entity e) => e == PartyGod && !Ready;

        // the Elder copy here, where there is one
        public string Named(string name) =>
            Elder && GameServer.Resources.GameData.IdToObjectType.ContainsKey("Elder " + name) ? "Elder " + name : name;

        public static string Plain(string id) => id.StartsWith("Elder ", StringComparison.Ordinal) ? id.Substring(6) : id;

        public override void Init()
        {
            base.Init();
            for (var i = 0; i < Torches.Length; i++)
                _torches[i] = CreateNewEntity("Party Torch", Torches[i].X, Torches[i].Y);
            CreateNewEntity(Named(Pinch), PinchSpot.X, PinchSpot.Y);
            CreateNewEntity(Named(Barkeep), BarkeepSpot.X, BarkeepSpot.Y);
            CreateNewEntity(Named(Kahuna), KahunaSpot.X, KahunaSpot.Y);
            PartyGod = CreateNewEntity(Named(God), GodSpot.X, GodSpot.Y);
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            if (Ready && !_godDead || (_twinkle += time.ElapsedMsDelta) < TwinkleMs)
                return;
            _twinkle = 0;
            if (!Players.Values.Any(p => Math.Abs(p.X - GodSpot.X) < SeenFrom && Math.Abs(p.Y - GodSpot.Y) < SeenFrom))
                return;
            var lit = _random.Next(16);
            var other = (lit + 1 + _random.Next(15)) % 16;
            Paint((block, colour) => block == lit || block == other ? Lit(colour) : Dim(colour));
        }

        // ---- the games -------------------------------------------------------------------------------

        /// <summary>A host or the god has fallen (PartyOver).</summary>
        public void Fell(Entity host)
        {
            var name = Plain(host.ObjectDesc.IdName);
            if (Helpers.TryGetValue(name, out var helpers))
                foreach (var e in Enemies.Values.Where(e => !e.Dead && helpers.Contains(Plain(e.ObjectDesc.IdName))).ToList())
                    LeaveWorld(e);
            if (name == God)
            {
                _godDead |= host == PartyGod;
                ResetFloor();
                Log("the party's over");
            }
            else if (Hosts.Contains(name) && _won.Add(name))
            {
                LightTorch(_won.Count - 1);
                Log($"{name} beaten, {_won.Count} of {Hosts.Length}");
            }
        }

        public void LightTorch(int i)
        {
            if (_torches[i] == null)
                return;
            LeaveWorld(_torches[i]);
            _torches[i] = null;
            CreateNewEntity("Party Torch Lit", Torches[i].X, Torches[i].Y);
        }

        // ---- the floor -------------------------------------------------------------------------------

        /// <summary>The colour under (x, y), -1 off the floor.</summary>
        public static int ColourAt(double x, double y)
        {
            int bx = (int)Math.Floor((x - FloorX) / Block), by = (int)Math.Floor((y - FloorY) / Block);
            return bx >= 0 && by >= 0 && bx < 4 && by < 4 ? Blocks[by][bx] : -1;
        }

        private ushort Ground(string name)
        {
            var ids = GameServer.Resources.GameData.IdToTileType;
            return Elder && ids.TryGetValue("Elder " + name, out var t) ? t : ids[name];
        }

        private ushort Dim(int colour) => Ground("Party Floor " + Colours[colour]);
        private ushort Lit(int colour) => Ground("Party Floor " + Colours[colour] + " Lit");

        public void ResetFloor() => Paint((_, colour) => Dim(colour));

        /// <summary>One colour lit, the rest out.</summary>
        public void CallColour(int called) => Paint((_, colour) => colour == called ? Lit(colour) : Ground("Party Floor Off"));

        /// <summary>The same, the rest white-hot.</summary>
        public void Burn(int safe) => Paint((_, colour) => colour == safe ? Lit(colour) : Ground("Party Floor Hot"));

        private void Paint(Func<int, int, ushort> look)
        {
            var tiles = GameServer.Resources.GameData.Tiles;
            var changed = false;
            for (var y = 0; y < FloorSize; y++)
                for (var x = 0; x < FloorSize; x++)
                {
                    var to = look(y / Block * 4 + x / Block, Blocks[y / Block][x / Block]);
                    var tile = Map[FloorX + x, FloorY + y];
                    if (tile.TileId == to)
                        continue;
                    tile.TileId = to;
                    tile.TileDesc = tiles[to];
                    tile.UpdateCount++;
                    changed = true;
                }
            if (changed)
                // players work out their squares again only when they step onto another one
                foreach (var p in Players.Values)
                    p.UpdateTiles();
        }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[{IdName} {Id}] {text}");
    }
}
