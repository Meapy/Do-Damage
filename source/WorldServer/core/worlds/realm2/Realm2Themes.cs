using Shared.resources;

namespace WorldServer.core.worlds.realm2
{
    /// <summary>
    /// One of Realm 2's event lands: its grounds, scenery, walls, monsters and quests, and the realm
    /// event at its heart, which brings the land with it. The small monsters (Cubelets, Eye
    /// Swarmers, Scarabs, Worker Bees...) aren't in its tables: the bigger ones bring them. The art and the monsters' XML
    /// are tools/build_realm2.py's; their behaviours BehaviorDb.Realm2.cs.
    /// </summary>
    public sealed class Realm2Theme
    {
        public string Key;
        public string Name;
        public string Event;                // the realm event at its heart (CriticalEnemies' id)
        public string Ground, Patches, Arena;
        public string Pools;                // its own pools (tide pools, lava): null for none
        public (string Id, double Weight)[] Decor;
        public double DecorDensity;
        public string Wall;
        public (string Id, double Weight)[] Mobs;
        public string[] Quests;             // one of each is kept in the land
        public Realm2Lair Lair;             // how each quest's lair is dressed
        public (string Id, int Count)? Afloat;  // monsters kept on its pools' water (the Wreck Coast's ghost sloops)
    }

    /// <summary>
    /// The place a land's quest lives in (Realm2EventPainter.Lairs): the emblem painted on its floor, the
    /// landmark at its head (3 tiles wide when `Beside` is 1, 2 deep when `Back` is 1), and what stands
    /// round it, at its four corners when that's an arch 3 tiles wide.
    /// </summary>
    public sealed record Realm2Lair(string Floor, string Landmark, int Beside, int Back, string Round, int RoundBeside = 0);

    public static class Realm2Themes
    {
        // the two lands every Realm 2 starts with, where its ordinary realm monsters live: the
        // shore and lowlands, then the midlands and highlands round the two Lucky gods
        public const string Starter = "starter";
        public const string Midlands = "midlands";
        public const string Godlands = "godlands";

        public static readonly Realm2Theme[] Events =
        {
            new Realm2Theme
            {
                Key = "cube", Name = "the Cubic Expanse", Event = "Cube God",
                Ground = "R2 Cube Grid", Patches = "R2 Cube Grid Bright", Arena = "R2 Prism Floor",
                Decor = new[] { ("R2 Cube Crystal", 3.0), ("R2 Floating Cube", 2.0), ("R2 Cube Monolith", 1.0), ("R2 Cube Shards", 3.0) },
                DecorDensity = 0.05, Wall = "R2 Cube Wall",
                Mobs = new[] { ("R2 Prism Sentinel", 2.0), ("R2 Shard Walker", 2.0), ("R2 Cube Overseer", 1.5) },
                Quests = new[] { "R2 Tesseract", "R2 Hypercube Warden" },
                Lair = new Realm2Lair("R2 Cube Lair", "R2 Prism Gate", 1, 0, "R2 Cube Stack"),
            },
            new Realm2Theme
            {
                Key = "penta", Name = "the Watching Dark", Event = "Pentaract",
                Ground = "R2 Dark Soil", Patches = "R2 Ashen Soil", Arena = "R2 Ritual Floor",
                Decor = new[] { ("R2 Dead Tree", 3.0), ("R2 Dead Sapling", 2.0), ("R2 Eye Stalk", 1.5), ("R2 Bone Pile", 1.5) },
                DecorDensity = 0.06, Wall = "R2 Dark Wall",
                Mobs = new[] { ("R2 Floating Eye", 2.0), ("R2 Gazer", 1.5), ("R2 Watcher Stalk", 1.5), ("Beholder", 1.5) },
                Quests = new[] { "R2 Eye of the Pentagram", "R2 Elder Watcher" },
                Lair = new Realm2Lair("R2 Eye Lair", "R2 Weeping Idol", 0, 0, "R2 Black Candles"),
            },
            new Realm2Theme
            {
                Key = "lost", Name = "the Lost Lands", Event = "Lord of the Lost Lands",
                Ground = "R2 Lost Dust", Patches = "R2 Lost Cracked Earth", Arena = "R2 Lost Flagstones",
                Decor = new[] { ("R2 Broken Pillar", 2.0), ("R2 Lost Crystal", 1.5), ("R2 Gravestone", 2.0), ("R2 Withered Shrub", 3.0) },
                DecorDensity = 0.05, Wall = "R2 Lost Wall",
                Mobs = new[] { ("R2 Lost Sentry", 2.0), ("R2 Forsaken Archer", 1.5), ("R2 Wailing Wraith", 1.5), ("R2 Ruin Golem", 1.5) },
                Quests = new[] { "R2 Sentry Captain", "R2 Forgotten Warlord" },
                Lair = new Realm2Lair("R2 Sentry Lair", "R2 Fallen Colossus", 1, 1, "R2 Soul Beacon"),
            },
            new Realm2Theme
            {
                Key = "hermit", Name = "the Tidepools", Event = "Hermit God",
                Ground = "R2 Tide Sand", Patches = "R2 Kelp Bed", Arena = "R2 Tide Sand", Pools = "R2 Tide Pool",
                Decor = new[] { ("R2 Coral", 2.0), ("R2 Giant Shell", 1.5), ("R2 Seaweed", 3.0), ("R2 Barnacle Rock", 2.0) },
                DecorDensity = 0.05, Wall = "R2 Coral Wall",
                Mobs = new[] { ("R2 Hermit Brute", 2.0), ("R2 Tide Snapper", 1.5), ("R2 Barnacle Turret", 1.5), ("R2 Kelp Lurker", 1.5) },
                Quests = new[] { "R2 Shellback Champion", "R2 Ancient Snapper" },
                Lair = new Realm2Lair("R2 Shell Lair", "R2 Giant Clam", 1, 0, "R2 Coral Arch", 1),
            },
            new Realm2Theme
            {
                Key = "ship", Name = "the Wreck Coast", Event = "Ghost Ship",
                Ground = "R2 Wet Shingle", Patches = "R2 Fog Shallows", Arena = "R2 Wreck Planks", Pools = "R2 Fog Shallows",
                Decor = new[] { ("R2 Broken Mast", 1.5), ("R2 Wreck Hull", 1.5), ("R2 Anchor", 1.0), ("R2 Barrel", 2.5) },
                DecorDensity = 0.04, Wall = "R2 Hull Wall",
                Mobs = new[] { ("R2 Drowned Buccaneer", 2.0), ("R2 Bone Gunner", 1.5), ("R2 Wreck Wraith", 1.5) },
                Quests = new[] { "R2 Phantom Quartermaster", "R2 Abyssal Kraken" },
                Lair = new Realm2Lair("R2 Wreck Lair", "R2 Ship Prow", 1, 0, "R2 Deck Cannon"),
                Afloat = ("R2 Phantom Sloop", 4),
            },
            new Realm2Theme
            {
                Key = "sphinx", Name = "the Sunken Tombs", Event = "Grand Sphinx",
                Ground = "R2 Tomb Sand", Patches = "R2 Dune Sand", Arena = "R2 Sandstone Tiles",
                Decor = new[] { ("R2 Obelisk", 1.0), ("R2 Broken Statue", 1.5), ("R2 Sandstone Block", 2.0), ("R2 Tomb Urn", 2.0) },
                DecorDensity = 0.035, Wall = "R2 Tomb Wall",
                Mobs = new[] { ("R2 Tomb Mummy", 2.0), ("R2 Jackal Guard", 2.0), ("R2 Sun Obelisk", 1.0) },
                Quests = new[] { "R2 Tomb Sentinel", "R2 Sand Scourge" },
                Lair = new Realm2Lair("R2 Sun Lair", "R2 Sun Disc", 0, 0, "R2 Open Sarcophagus"),
            },
            new Realm2Theme
            {
                Key = "skull", Name = "the Bonefields", Event = "Skull Shrine",
                Ground = "R2 Blood Soil", Patches = "R2 Bone Dust", Arena = "R2 Charred Stone",
                Decor = new[] { ("R2 Skull Totem", 1.5), ("R2 Rib Cage", 2.0), ("R2 Bone Brazier", 1.0), ("R2 Blood Spike", 2.0) },
                DecorDensity = 0.045, Wall = "R2 Bone Wall",
                Mobs = new[] { ("R2 Bone Flayer", 2.0), ("R2 Blood Imp", 1.5), ("R2 Shrine Cultist", 1.5) },
                Quests = new[] { "R2 Shrine Keeper", "R2 Marrow Fiend" },
                Lair = new Realm2Lair("R2 Skull Lair", "R2 Giant Skull", 1, 1, "R2 Tusk Arch", 1),
            },
            new Realm2Theme
            {
                Key = "garden", Name = "the Jade Garden", Event = "Garnet Statue",
                Ground = "R2 Moss Grass", Patches = "R2 Petal Grass", Arena = "R2 Garden Stones",
                Decor = new[] { ("R2 Blossom Tree", 3.0), ("R2 Stone Lantern", 1.0), ("R2 Bamboo", 2.0), ("R2 Garden Shrub", 3.0) },
                DecorDensity = 0.07, Wall = "R2 Garden Wall",
                Mobs = new[] { ("R2 Komainu", 2.0), ("R2 Oni Mask", 2.0), ("R2 Kitsune Spirit", 2.0) },
                Quests = new[] { "R2 Oni Warlord", "R2 Jade Golem" },
                Lair = new Realm2Lair("R2 Blossom Lair", "R2 Spirit Gate", 1, 0, "R2 Temple Bell"),
            },
            new Realm2Theme
            {
                // a dragons' roost, as the Eye of the Dragon leads to the Lair of Draconis: crags, nests,
                // eggs and hoards, whelps and wyverns, kobolds and a mimic among the gold
                Key = "dragon", Name = "the Dragon's Roost", Event = "Dragon Head",
                Ground = "R2 Obsidian Ground", Patches = "R2 Ash Ground", Arena = "R2 Hoard Floor", Pools = "R2 Lava",
                Decor = new[] { ("R2 Dragon Bones", 1.5), ("R2 Obsidian Spire", 2.0), ("R2 Dragon Egg", 1.2), ("R2 Dragon Nest", 1.0),
                                ("R2 Gold Hoard", 1.0), ("R2 Ember Vent", 0.8), ("R2 Charred Tree", 0.8) },
                DecorDensity = 0.045, Wall = "R2 Obsidian Wall",
                Mobs = new[] { ("R2 Drakeling", 1.5), ("R2 Magma Salamander", 2.0), ("R2 Ember Wyrm", 1.5), ("R2 Obsidian Golem", 1.5) },
                Quests = new[] { "R2 Wyrm Matriarch", "R2 Elder Drake" },
                Lair = new Realm2Lair("R2 Wyrm Lair", "R2 Dragon Ribs", 1, 1, "R2 Fire Geyser"),
            },
            new Realm2Theme
            {
                // its grounds are the Avatar's own arena's (the Shatters' dark flagstones and slate, the
                // crystal lava in its corners and its blue flames), so the land and arena are one
                Key = "kingdom", Name = "the Forgotten Kingdom", Event = "shtrs Defense System",
                Ground = "HN FG O dk", Patches = "HN Rkpt", Arena = "O3 Dark Tile", Pools = "Crystal Lava",
                Decor = new[] { ("R2 Fallen Column", 2.0), ("R2 Forgotten Statue", 1.5), ("Magic Blue Flame", 1.5), ("R2 Kingdom Rubble", 3.0) },
                DecorDensity = 0.045, Wall = "R2 Kingdom Wall",
                Mobs = new[] { ("R2 Shattered Knight", 2.0), ("R2 Forgotten Mage", 1.5), ("R2 Stone Gargoyle", 1.5) },
                Quests = new[] { "R2 Forgotten Archmage", "R2 King's Champion" },
                Lair = new Realm2Lair("R2 Crown Lair", "R2 Broken Throne", 1, 1, "R2 King's Banner"),
            },
            new Realm2Theme
            {
                Key = "bees", Name = "the Honey Meadow", Event = "EH Event Hive",
                Ground = "R2 Meadow Grass", Patches = "R2 Honeycomb Floor", Arena = "R2 Honeycomb Floor", Pools = "R2 Honey Pool",
                Decor = new[] { ("R2 Giant Flower", 3.0), ("R2 Sunflower", 2.0), ("R2 Small Hive", 1.0), ("R2 Clover Bush", 3.0) },
                DecorDensity = 0.07, Wall = "R2 Honeycomb Wall",
                Mobs = new[] { ("R2 Hornet Drone", 2.0), ("R2 Honey Slime", 2.0) },
                Quests = new[] { "R2 Royal Guard Bee", "R2 Hornet Queen" },
                Lair = new Realm2Lair("R2 Comb Lair", "R2 Royal Hive", 1, 1, "R2 Honey Comb"),
            },
            new Realm2Theme
            {
                // a thieves' market of tents and stolen gold, where the Gilded Thief counts its hoard
                Key = "thief", Name = "the Thieves' Bazaar", Event = "Gilded Thief",
                Ground = "R2 Bazaar Sand", Patches = "R2 Coin Strewn", Arena = "R2 Gilded Tiles",
                Decor = new[] { ("R2 Bazaar Tent", 2.0), ("R2 Coin Pile", 2.5), ("R2 Loot Chest", 1.5), ("R2 Gilded Urn", 1.5) },
                DecorDensity = 0.045, Wall = "R2 Bazaar Wall",
                Mobs = new[] { ("R2 Cutpurse", 2.0), ("R2 Bazaar Bruiser", 1.5), ("R2 Gold Gremlin", 2.0) },
                Quests = new[] { "R2 Bandit King", "R2 Gilded Effigy" },
                Lair = new Realm2Lair("R2 Carpet Lair", "R2 Treasure Cart", 1, 0, "R2 Golden Idol"),
            },
            new Realm2Theme
            {
                // where a star came down: night-dark rock, stardust and pools of fallen starlight round
                // the crater the Starborn Colossus sleeps in
                Key = "star", Name = "the Starfall Crater", Event = "Starborn Colossus",
                Ground = "R2 Starlit Rock", Patches = "R2 Stardust Ground", Arena = "R2 Crater Glass", Pools = "R2 Starlight Pool",
                Decor = new[] { ("R2 Star Shard", 1.5), ("R2 Meteor Rock", 2.5), ("R2 Stardust", 2.0), ("R2 Astral Spire", 1.0) },
                DecorDensity = 0.045, Wall = "R2 Meteor Wall",
                Mobs = new[] { ("R2 Astral Sentinel", 2.0), ("R2 Meteorling", 2.0), ("R2 Void Watcher", 1.5) },
                Quests = new[] { "R2 Star Prism", "R2 Comet Wraith" },
                Lair = new Realm2Lair("R2 Star Lair", "R2 Fallen Star", 1, 0, "R2 Star Orrery"),
            },
            new Realm2Theme
            {
                // a wood gone to rot round the Blight Mother: toadstools, mycelium and stinging bogs
                Key = "blight", Name = "the Blightwood", Event = "Blight Mother",
                Ground = "R2 Blight Moss", Patches = "R2 Mycelium", Arena = "R2 Rot Soil", Pools = "R2 Blight Bog",
                Decor = new[] { ("R2 Giant Toadstool", 2.5), ("R2 Blight Puffball", 2.0), ("R2 Rot Stump", 1.5), ("R2 Spore Patch", 2.0), ("R2 Glowcap", 1.5) },
                DecorDensity = 0.06, Wall = "R2 Blight Wall",
                Mobs = new[] { ("R2 Rot Shambler", 2.0), ("R2 Shroom Brute", 2.0), ("R2 Blight Webspinner", 1.5) },
                Quests = new[] { "R2 Mycelial Horror", "R2 Rotcap Elder" },
                Lair = new Realm2Lair("R2 Spore Lair", "R2 Weeping Toadstool", 0, 0, "R2 Root Maw"),
            },
            new Realm2Theme
            {
                // the Ice Tomb's barrow, broken out into the realm: snowfields and rimed ice, graves
                // and spires of ice, pools of numbing meltwater, and the old flagstones where the
                // Rime Herald waits to open the way to the tomb
                Key = "frost", Name = "the Frozen Barrow", Event = "Rime Herald",
                Ground = "R2 Snowfield", Patches = "R2 Rime Ice", Arena = "R2 Barrow Flagstones", Pools = "R2 Frigid Pool",
                Decor = new[] { ("R2 Ice Spire", 2.0), ("R2 Frozen Grave", 2.0), ("R2 Snow Drift", 2.5), ("R2 Icicle Cluster", 2.0), ("R2 Frost Brazier", 1.0) },
                DecorDensity = 0.05, Wall = "R2 Rime Wall",
                Mobs = new[] { ("R2 Barrow Mummy", 2.0), ("R2 Rime Wraith", 1.5), ("R2 Frostfang Wolf", 2.0) },
                Quests = new[] { "R2 Barrow Colossus", "R2 Frostfang Packmother" },
                Lair = new Realm2Lair("R2 Rime Lair", "R2 Rune Menhir", 0, 0, "R2 Frozen Warrior"),
            },
            new Realm2Theme
            {
                // graves and mourning angels under lamps of sick light, gutters of what the Plague Doctor
                // pours away, and the tiles of the nave where he sees his patients
                Key = "plague", Name = "the Plaguebound Church", Event = "Plague Doctor",
                Ground = "R2 Church Earth", Patches = "R2 Grave Moss", Arena = "R2 Nave Tiles", Pools = "R2 Plague Water",
                Decor = new[] { ("R2 Leaning Graves", 2.5), ("R2 Mourning Angel", 1.0), ("R2 Plague Lamp", 1.0), ("R2 Torn Prayers", 2.0), ("R2 Plague Weed", 2.5) },
                DecorDensity = 0.045, Wall = "R2 Church Wall",
                Mobs = new[] { ("R2 Plague Rat", 2.0), ("R2 Bell Penitent", 2.0), ("R2 Leech Bearer", 1.5) },
                Quests = new[] { "R2 Hollow Bellringer", "R2 Plague Abbess" },
                Lair = new Realm2Lair("R2 Church Lair", "R2 Church Front", 1, 0, "R2 Plague Cauldron"),
            },
            new Realm2Theme
            {
                // a farm gone wrong in autumn: grinning pumpkins, corn, trees with faces, pools of brew
                Key = "hollow", Name = "the Haunted Hollow", Event = "Possessed Pumpkin",
                Ground = "R2 Dusk Grass", Patches = "R2 Leaf Litter", Arena = "R2 Patch Soil", Pools = "R2 Witch's Brew",
                Decor = new[] { ("R2 Jack Lantern", 1.5), ("R2 Haunted Tree", 1.2), ("R2 Corn Shock", 2.0), ("R2 Blown Leaves", 3.0), ("R2 Spilt Candy", 0.8) },
                DecorDensity = 0.045, Wall = "R2 Hollow Wall",
                Mobs = new[] { ("R2 Sickle Scarecrow", 2.0), ("R2 Hollow Bat", 1.5), ("R2 Harvest Ghost", 2.0) },
                Quests = new[] { "R2 Headless Rider", "R2 Hollow Witch" },
                Lair = new Realm2Lair("R2 Pumpkin Lair", "R2 Crooked House", 1, 1, "R2 Pumpkin Pile"),
            },
            new Realm2Theme
            {
                // tree ferns over fern and loam, old bones, amber, and tar that won't let go of you
                Key = "primal", Name = "the Primeval Jungle", Event = "Ancient Kaiju",
                Ground = "R2 Jungle Floor", Patches = "R2 Fern Loam", Arena = "R2 Fossil Rock", Pools = "R2 Tar Pit",
                Decor = new[] { ("R2 Tree Fern", 2.5), ("R2 Fern Patch", 3.0), ("R2 Horned Skull", 0.8), ("R2 Amber Stone", 0.8), ("R2 Old Footprint", 0.8) },
                DecorDensity = 0.055, Wall = "R2 Jungle Wall",
                Mobs = new[] { ("R2 Raptor", 2.0), ("R2 Club Tail", 1.5), ("R2 Pterosaur", 1.5) },
                Quests = new[] { "R2 Tyrant King", "R2 Horned Elder" },
                Lair = new Realm2Lair("R2 Footprint Lair", "R2 Small Volcano", 1, 1, "R2 Egg Nest"),
            },
        };

        /// <summary>
        /// The lands a Realm 2 needs defeated to close (with the two Lucky gods): eleven of the
        /// eighteen, so each Realm 2 shows a different handful of them, in a random order.
        /// </summary>
        public const int LandsToClose = 11;

        // the ordinary realm's lands, as the realm's map paints them: ground, then scenery
        public static (string Ground, string[] Decor) Land(TerrainType t) => t switch
        {
            TerrainType.ShoreSand => ("Dark Sand", new string[0]),
            TerrainType.ShorePlains => ("Grass", new[] { "Tree A", "Tree B", "Bush", "Shrub", "White Flowers", "Rock Brown" }),
            TerrainType.LowSand => ("Light Sand", new[] { "Saguaro Cactus 1", "Saguaro Cactus 2", "Succulent Plant 1", "Prickly Pear Cactus 1", "Small Saguaro Cactus 1" }),
            TerrainType.LowPlains => ("Grass", new[] { "Rock Brown", "Pink Flowers", "White Flowers", "Large Mushroom", "Small Mushroom", "Green Bush 2" }),
            TerrainType.LowForest => ("Dark Grass", new[] { "Tree A", "Tree B", "Bush", "Shrub", "Green Bush 3" }),
            TerrainType.MidSand => ("Light Sand", new[] { "Prickly Pear Cactus 2", "Succulent Plant 2", "Saguaro Cactus 3", "Small Saguaro Cactus 2" }),
            TerrainType.MidPlains => ("Light Grass", new[] { "Green Bush 2", "Large Mushroom", "Green Bush 8", "Rock Brown", "White Flowers" }),
            TerrainType.MidForest => ("Dark Grass", new[] { "Bush", "Tree B", "Tree A", "Shrub", "Tree Leafless" }),
            TerrainType.HighSand => ("Light Sand", new[] { "Saguaro Cactus 1", "Prickly Pear Cactus 2", "Rock Brown" }),
            TerrainType.HighPlains => ("Yellow Grass", new[] { "Shrub", "Bush", "Tree B", "Tree Leafless", "Yellow Bush 7" }),
            TerrainType.HighForest => ("Bright Grass", new[] { "Rock Brown", "White Flowers", "Small Fir Tree 1", "Large Mushroom", "Fir Tree 2", "Fir Tree 1" }),
            _ => ("Grass", new string[0]),
        };
    }
}
