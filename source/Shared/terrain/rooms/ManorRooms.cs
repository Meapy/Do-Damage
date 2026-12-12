// The Manor of the Immortals' rooms, from Exalted Sanctum (github.com/raymondbweaver/exalted-sanctum, AGPL-3.0, as this
// repository): each room as its rows of cells (ground|object, '.' outside it), its doors (side and
// the first of the corridor's lanes), the monster sets it may hold (one is picked) and how often
// it was seen. ManorLayout joins them.
namespace Shared.terrain.rooms
{
    public static class ManorRooms
    {
        // corridor lengths, picked from at random (the longer ones more often)
        public static readonly int[] HallGaps = { 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 4, 5, 5, 5, 5, 5, 6, 6, 6, 6, 6, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 8, 8, 8, 8, 8, 8, 9, 9, 9, 9, 9 };

        public static readonly RoomPrefab Room1 = new RoomPrefab
        {
            Name = "Room1", SpotX = 13, SpotY = 9, Seen = 1,
            Doors = new[] { "E10" },
            Enemies = new[]
            {
                "Armor Guard@24,13;Armor Guard@17,11",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Abyss Bones",
                "Gothic Floor Slabs|Rags",
                "Space|Gothic Pillar",
                "Gothic Big Tile|",
                "Space|Gothic Bookshelf",
            },
            Rows = new[]
            {
                "..AAAAAAA.AAAAAAA.AAAAAAA..",
                "..ABCDBBA.ABBBCBA.ABDBBCA..",
                "..ADBBBCA.ACBBBBA.ABCBDBA..",
                "..ACBBBBA.ABBBBDA.ADBBCBA..",
                "AAAEFFFEAAAEFFFEAAAEFFFEAAA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABDBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBG",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBG",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBG",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBG",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAAAAAAAAAAAA",
            },
        };

        public static readonly RoomPrefab Room2 = new RoomPrefab
        {
            Name = "Room2", SpotX = 10, SpotY = 8, Seen = 4,
            Doors = new[] { "E6", "N8", "S8", "W6" },
            Enemies = new[]
            {
                "Hellhound@7,10;Hellhound@10,10;Nosferatu@8,10;Nosferatu@17,9;Vampire Bat Swarmer@18,9;Nosferatu@8,6;Vampire Bat Swarmer@7,5;Armor Guard@18,5;Armor Guard@16,2",
                "Lesser Bald Vampire@11,9;Vampire Bat Swarmer@7,9;Nosferatu@6,12;Nosferatu@7,9;Vampire Bat Swarmer@13,9;Nosferatu@9,1",
                "Vampire Bat Swarmer@15,10",
                "Vampire Bat Swarmer@11,13;Vampire Bat Swarmer@14,14;Vampire Bat Swarmer@8,13;Nosferatu@15,13;Vampire Bat Swarmer@15,14;Nosferatu@17,13;Vampire Bat Swarmer@11,12;Vampire Bat Swarmer@6,9;Vampire Bat Swarmer@15,12;Nosferatu@15,10;Vampire Bat Swarmer@1,9;Vampire Bat Swarmer@10,7;Vampire Bat Swarmer@7,9;Nosferatu@10,6;Vampire Bat Swarmer@13,4;Vampire Bat Swarmer@2,3;Nosferatu@2,4;Vampire Bat Swarmer@8,2",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Window 1",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Floor Slabs 3|Gothic Window Light Ub",
                "Gothic Floor Slabs 3|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                "AABBACAADDDDAACABBAA",
                "AEEEEFEEEEEEEEFEEEEA",
                "AEEEEGEEEEEEEEGEEEEA",
                "AEEEHHHHHHHHHHHHEEEA",
                "AIEEHHHHHHHHHHHHEEIA",
                "AEEEHHHHHHHHHHHHEEEA",
                "DEEEHHHHHHHHHHHHEEED",
                "DEEEHHHHHHHHHHHHEEED",
                "DEEEHHHHHHHHHHHHEEED",
                "DEEEHHHHHHHHHHHHEEED",
                "AEEEHHHHHHHHHHHHEEEA",
                "AIEEHHHHHHHHHHHHEEIA",
                "AEEEHHHHHHHHHHHHEEEA",
                "AEEEEJEEEEEEEEJEEEEA",
                "AEEEEKEEEEEEEEKEEEEA",
                "AABBACAADDDDAACABBAA",
            },
        };

        public static readonly RoomPrefab Room3 = new RoomPrefab
        {
            Name = "Room3", SpotX = 10, SpotY = 16, Seen = 1,
            Doors = new[] { "N8", "S8" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@4,28;Vampire Bat Swarmer@10,30;Vampire Bat Swarmer@5,28;Vampire Bat Swarmer@7,28;Vampire Bat Swarmer@4,27;Vampire Bat Swarmer@7,28;Vampire Bat Swarmer@12,27;Vampire Bat Swarmer@9,24;Vampire Bat Swarmer@13,27;Vampire Bat Swarmer@11,24;Vampire Bat Swarmer@15,22;Vampire Bat Swarmer@17,23;Vampire Bat Swarmer@2,19;Vampire Bat Swarmer@6,15;Vampire Bat Swarmer@10,14;Vampire Bat Swarmer@1,12;Vampire Bat Swarmer@9,12;Vampire Bat Swarmer@18,18;Vampire Bat Swarmer@11,12;Vampire Bat Swarmer@13,11;Vampire Bat Swarmer@16,14;Armor Guard@12,11;Vampire Bat Swarmer@14,13;Vampire Bat Swarmer@14,12;Vampire Bat Swarmer@9,12;Vampire Bat Swarmer@10,8;Vampire Bat Swarmer@4,7;Vampire Bat Swarmer@14,7;Vampire Bat Swarmer@11,5;Armor Guard@10,5;Vampire Bat Swarmer@17,9;Vampire Bat Swarmer@12,6",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Window 1",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Window Light La",
                "Gothic Floor Slabs 3|Gothic Window Light Lb",
                "Gothic Floor Slabs 3|Gothic Window Light Rb",
                "Gothic Floor Slabs 3|Gothic Window Light Ra",
                "Gothic Floor Slabs 3|Gothic Window Light Ub",
                "Gothic Floor Slabs 3|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                "..AABAAACCCCAAABAA..",
                "..ADEDDFDDDDFDDEDA..",
                "AAGDHDDDDDDDDDDHDGAA",
                "ADDDDDDDDDDDDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "BJKDGDDDIIIIDDDGDLMB",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "BJKDDDDDIIIIDDDDDLMB",
                "ADDDGDDDIIIIDDDGDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "BJKDDDDDIIIIDDDDDLMB",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDGDDDIIIIDDDGDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "BJKDDDDDIIIIDDDDDLMB",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDGDDDIIIIDDDGDDDA",
                "BJKDDDDDIIIIDDDDDLMB",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDIIIIDDDDDDDA",
                "BJKDGDDDIIIIDDDGDLMB",
                "ADDDDDDDIIIIDDDDDDDA",
                "ADDDDDDDDDDDDDDDDDDA",
                "ADDDDDDDDDDDDDDDDDDA",
                "AAGDNDDDDDDDDDDNDGAA",
                "..ADODDFDDDDFDDODA..",
                "..AABAAACCCCAAABAA..",
            },
        };

        public static readonly RoomPrefab Spawn1 = new RoomPrefab
        {
            Name = "Spawn1", SpotX = 22, SpotY = 21, Seen = 1,
            Doors = new[] { "N21" },
            Enemies = new string[0],
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|Gothic Candelabra",
                "Gothic Floor Slabs|",
                "Black Water|",
                "Black Water Light|",
                "Gothic Rug|",
                "Space|Gothic Pillar",
                "Gothic Big Tile|",
            },
            Rows = new[]
            {
                "...................AABBBBAA...................",
                "...................ACDDDDCA...................",
                ".AAAAAAAAAAAAAAAAAAADDDDDDAAAAAAAAAAAAAAAAAA..",
                ".EEEEEEEEEEEEEEEFFDCDDDDDDCDFFEEEEEEEEEEEEEE..",
                ".EEEEEEEEEEEEEEEFFDDDGGGGDDDFFEEEEEEEEEEEEEEE.",
                "AEEEEEEEEEEEEEEFFDDDDGGGGDDDDFFEEEEEEEEEEEEE..",
                "AEEEEEEEEEEEEEEFHAHDDGGGGDDHAHFEEEEEEEEEEEEE..",
                "AEEEEEEEEEEEEEEFA.ADDGGGGDDA.AFEEEEEEEEEEEEE..",
                ".EEEEEEEEEEEEEEFHAHDDGGGGDDHAHFEEEEEEEEEEEEE..",
                "AEEEEEEEEEEEEEEFFDDDDGGGGDDDDFFEEEEEEEEEEEEE..",
                ".EEEEEEEEEEEEEEEFFDDDGGGGDDDFFEEEEEEEEEEEEE...",
                ".EEEEEEEEEEEEEEEFFDDDGGGGDDDFFEEEEEEEEEEEEE...",
                ".EEEEEEEEEEEEEEEFFDDDGGGGDDDFFEEEEEEEEEEEE....",
                "AEEEEEEEEEEEEEEFFDDDDGGGGDDDDFFEEEEEEEEEEE....",
                "AEEEEEEEEEEEEEEFHAHDDGGGGDDHAHFEEEEEEEEEEEE...",
                ".EEEEEEEEEEEEEEFA.ADDGGGGDDA.AFEEEEEEEEEEEE...",
                "AEEEEEEEEEEEEEEFHAHDDGGGGDDHAHFEEEEEEEEEEEEE..",
                "AEEEEEEEEEEEEEEFFDDDDDDDDDDDDFFEEEEEEEEEEEEE.A",
                ".EEEEEEEEEEEEEEEFFDDIIIIIIDDFFEEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEFFDDIIIIIIDDFFEEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEFFDDIIIIIIDDFFEEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEFFDDIIIIIIDDFFEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEFFFDDIIIIIIDDFFFEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEFFDDDDDDDDDDDDFFEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEFFDHDDDDDDDDHDFFEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEFFDDDFFFFFFDDDFFEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEFFFFFFFFFFFFFFFFEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEFFFFFEEEEFFFFFEEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                ".EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "..EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "..EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE..",
                "...EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE..",
                "...EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE...",
                "....EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE...",
                "....EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE....",
                ".....EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE.....",
                "......EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE......",
                ".......EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE.......",
                ".........EEEEEEEEEEEEEEEEEEEEEEEEEEEE.........",
                "...........EEEEEEEEEEEEEEEEEEEEEEEE...........",
                "........................AAAAAAAAAAA...........",
            },
        };

        public static readonly RoomPrefab Room4 = new RoomPrefab
        {
            Name = "Room4", SpotX = 7, SpotY = 9, Seen = 3,
            Doors = new[] { "E7", "N5", "S5", "W7" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@4,15;Armor Guard@3,16;Vampire Bat Swarmer@9,16;Vampire Bat Swarmer@7,16;Armor Guard@5,16;Vampire Bat Swarmer@7,15;Vampire Bat Swarmer@2,14;Vampire Bat Swarmer@3,11;Armor Guard@8,12;Armor Guard@10,12;Vampire Bat Swarmer@6,9;Armor Guard@3,8;Vampire Bat Swarmer@12,11;Vampire Bat Swarmer@5,7;Vampire Bat Swarmer@8,7;Vampire Bat Swarmer@9,7;Vampire Bat Swarmer@12,8;Vampire Bat Swarmer@3,6;Vampire Bat Swarmer@7,6;Vampire Bat Swarmer@3,6;Vampire Bat Swarmer@5,4;Vampire Bat Swarmer@10,7;Vampire Bat Swarmer@8,4;Vampire Bat Swarmer@7,4;Vampire Bat Swarmer@8,5;Vampire Bat Swarmer@2,4;Vampire Bat Swarmer@5,1",
                "Lesser Bald Vampire@9,5;Lesser Bald Vampire@8,12;Nosferatu@7,5;Vampire Bat Swarmer@7,6;Lesser Bald Vampire@7,7;Lesser Bald Vampire@5,9;Lesser Bald Vampire@1,8",
                "Vampire Bat Swarmer@3,15;Vampire Bat Swarmer@10,15;Vampire Bat Swarmer@7,14;Vampire Bat Swarmer@7,14;Vampire Bat Swarmer@10,15;Lesser Bald Vampire@12,15;Vampire Bat Swarmer@4,14;Vampire Bat Swarmer@10,13;Vampire Bat Swarmer@11,14;Nosferatu@2,12;Vampire Bat Swarmer@9,12;Vampire Bat Swarmer@9,12;Nosferatu@7,13;Vampire Bat Swarmer@6,10;Vampire Bat Swarmer@11,11;Vampire Bat Swarmer@9,10;Vampire Bat Swarmer@10,9;Lesser Bald Vampire@4,10;Vampire Bat Swarmer@7,11;Vampire Bat Swarmer@12,8;Vampire Bat Swarmer@6,7;Vampire Bat Swarmer@11,8;Vampire Bat Swarmer@1,6;Nosferatu@9,7;Lesser Bald Vampire@11,3;Vampire Bat Swarmer@11,3;Vampire Bat Swarmer@7,2;Vampire Bat Swarmer@8,3;Vampire Bat Swarmer@8,1",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Floor Slabs 3|Gothic Window Light Rb",
                "Gothic Floor Slabs 3|Gothic Window Light Ra",
                "Space|Gothic Window 1",
                "Space|Gothic Pillar",
            },
            Rows = new[]
            {
                "AABBBCCCCBBBAA",
                "ADDDDDDDDDDDDA",
                "AEDDDDDDDDDDDA",
                "ADDDDDDDDDDFGH",
                "CDDDDDDDDDDDDA",
                "CDDDDDDDDDDDEA",
                "IDDDDDDDDDDDDI",
                "CDDDDDDDDDDDDC",
                "CDDDDDDDDDDDDC",
                "CDDDDDDDDDDDDC",
                "CDDDDDDDDDDDDC",
                "IDDDDDDDDDDDDI",
                "CDDDDDDDDDDDEA",
                "CDDDDDDDDDDDDA",
                "ADDDDDDDDDDFGH",
                "AEDDDDDDDDDDDA",
                "ADDDDDDDDDDDDA",
                "AABBBCCCCBBBAA",
            },
        };

        public static readonly RoomPrefab Room5 = new RoomPrefab
        {
            Name = "Room5", SpotX = 6, SpotY = 12, Seen = 3,
            Doors = new[] { "N4", "S4" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@4,22;Vampire Bat Swarmer@3,21;Vampire Bat Swarmer@2,20;Nosferatu@2,18;Vampire Bat Swarmer@8,18;Vampire Bat Swarmer@5,19;Vampire Bat Swarmer@6,20;Hellhound@7,15;Nosferatu@9,16;Armor Guard@5,12;Armor Guard@6,4",
                "Lesser Bald Vampire@8,20;Hellhound@6,18;Lesser Bald Vampire@9,14;Lesser Bald Vampire@6,14;Hellhound@9,13;Lil Feratu@5,7;Lesser Bald Vampire@6,4;Lil Feratu@7,2;Lil Feratu@6,1",
                "Vampire Bat Swarmer@10,21;Vampire Bat Swarmer@4,22;Vampire Bat Swarmer@6,22;Vampire Bat Swarmer@3,21;Vampire Bat Swarmer@3,19;Lesser Bald Vampire@5,19;Vampire Bat Swarmer@7,19;Vampire Bat Swarmer@2,15;Vampire Bat Swarmer@9,15;Vampire Bat Swarmer@2,16;Vampire Bat Swarmer@6,16;Lesser Bald Vampire@3,14;Armor Guard@2,14;Vampire Bat Swarmer@6,13;Vampire Bat Swarmer@4,11;Lesser Bald Vampire@4,11;Vampire Bat Swarmer@7,10;Vampire Bat Swarmer@5,7;Lesser Bald Vampire@5,6;Armor Guard@5,6;Vampire Bat Swarmer@6,4;Vampire Bat Swarmer@7,2;Vampire Bat Swarmer@7,5;Vampire Bat Swarmer@6,5",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs|Gothic Window Light La",
                "Gothic Floor Slabs|Gothic Window Light Lb",
                "Gothic Floor Slabs|Gothic Window Light Rb",
                "Gothic Floor Slabs|Gothic Window Light Ra",
            },
            Rows = new[]
            {
                "..AABBBBAA..",
                "..ACCCCCCA..",
                "..ACCCCCCA..",
                "..DEFCCGHD..",
                "..ACCCCCCA..",
                "..ACCCCCCA..",
                "..DEFCCGHD..",
                "..ACCCCCCA..",
                "..ACCCCCCA..",
                "..DEFCCGHD..",
                "..ACCCCCCA..",
                "..ACCCCCCA..",
                "AAAACCCCAAAA",
                "ACCCCCCCCCCA",
                "ACCCCCCCCCCA",
                "DEFCCCCCCGHD",
                "ACCCCCCCCCCA",
                "ACCCCCCCCCCA",
                "ACCCCCCCCCCA",
                "ACCCCCCCCCCA",
                "DEFCCCCCCGHD",
                "ACCCCCCCCCCA",
                "ACCCCCCCCCCA",
                "AAAABBBBAAAA",
            },
        };

        public static readonly RoomPrefab Room6 = new RoomPrefab
        {
            Name = "Room6", SpotX = 7, SpotY = 4, Seen = 2,
            Doors = new[] { "N7", "W2" },
            Enemies = new[]
            {
                "Hellhound@3,2;Armor Guard@6,3;Vampire Bat Swarmer@7,2;Armor Guard@12,6",
                "Armor Guard@13,3;Vampire Bat Swarmer@12,3;Armor Guard@6,2;Armor Guard@5,2",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 2|",
                "Gothic Rug|",
                "Gothic Floor Slabs 2|Gothic Window Light Ub",
                "Gothic Floor Slabs 2|Gothic Window Light Ua",
                "Space|Gothic Window 1",
            },
            Rows = new[]
            {
                "AABBBAACCCCBBAA",
                "ADDDDDDDDDDDDDA",
                "CDDDDDDDDDDDDDA",
                "CDDEEEEEEEEEDDA",
                "CDDEEEEEEEEEDDA",
                "CDDDFDDDDDFDDDA",
                "ADDDGDDDDDGDDDA",
                "AAAAHAAAAAHAAAA",
            },
        };

        public static readonly RoomPrefab Room7 = new RoomPrefab
        {
            Name = "Room7", SpotX = 6, SpotY = 6, Seen = 2,
            Doors = new[] { "E4", "S4", "W4" },
            Enemies = new[]
            {
                "Hellhound@4,8;Hellhound@6,8;Vampire Bat Swarmer@6,7;Armor Guard@9,6",
                "Vampire Bat Swarmer@10,4;Vampire Bat Swarmer@9,10;Armor Guard@9,4;Armor Guard@9,4;Vampire Bat Swarmer@5,10;Armor Guard@6,5;Armor Guard@3,4;Vampire Bat Swarmer@2,3;Vampire Bat Swarmer@2,4;Vampire Bat Swarmer@3,4",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Pillar",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Gothic Window Light Da",
                "Gothic Floor Slabs|Gothic Window Light Db",
                "Space|Gothic Bookshelf",
            },
            Rows = new[]
            {
                "AABACAACABAA",
                "ADDDEDDEDDDA",
                "BDDDFDDFDDDB",
                "ADDDDDDDDDDA",
                "GDDDDDDDDDDG",
                "GDDDDDDDDDDG",
                "GDDDDDDDDDDG",
                "GDDDDDDDDDDG",
                "ADDDDDDDDDDA",
                "BDDDDDDDDDDB",
                "ADDDDDDDDDDA",
                "AABAGGGGABAA",
            },
        };

        public static readonly RoomPrefab Room8 = new RoomPrefab
        {
            Name = "Room8", SpotX = 9, SpotY = 8, Seen = 4,
            Doors = new[] { "E6", "N7", "S7", "W6" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@5,13;Vampire Bat Swarmer@5,13;Vampire Bat Swarmer@12,14;Vampire Bat Swarmer@11,13;Armor Guard@14,13;Vampire Bat Swarmer@7,13;Vampire Bat Swarmer@6,10;Vampire Bat Swarmer@10,10;Vampire Bat Swarmer@4,13;Vampire Bat Swarmer@12,14;Vampire Bat Swarmer@6,12;Vampire Bat Swarmer@8,12;Vampire Bat Swarmer@3,9;Vampire Bat Swarmer@11,8;Vampire Bat Swarmer@2,7;Vampire Bat Swarmer@2,7;Vampire Bat Swarmer@14,7;Armor Guard@8,5;Vampire Bat Swarmer@4,4;Vampire Bat Swarmer@10,4;Armor Guard@16,5;Vampire Bat Swarmer@12,2",
                "Nosferatu@2,9;Nosferatu@14,9",
                "Armor Guard@12,2;Lesser Bald Vampire@7,4;Vampire Bat Swarmer@12,8;Vampire Bat Swarmer@2,7;Lesser Bald Vampire@4,9;Armor Guard@3,9;Nosferatu@5,10;Lesser Bald Vampire@14,10;Armor Guard@7,12",
                "Hellhound@7,2;Vampire Bat Swarmer@7,2;Lesser Bald Vampire@15,1;Vampire Bat Swarmer@4,2;Vampire Bat Swarmer@6,3;Lesser Bald Vampire@8,3;Vampire Bat Swarmer@14,2;Vampire Bat Swarmer@7,3;Lesser Bald Vampire@14,5;Vampire Bat Swarmer@8,6;Lil Feratu@4,4;Vampire Bat Swarmer@9,7;Lil Feratu@5,6;Vampire Bat Swarmer@12,6;Vampire Bat Swarmer@9,10;Lil Feratu@4,9;Lesser Bald Vampire@14,8;Vampire Bat Swarmer@5,8;Vampire Bat Swarmer@5,11;Vampire Bat Swarmer@15,10;Vampire Bat Swarmer@7,11;Vampire Bat Swarmer@11,12;Vampire Bat Swarmer@11,13;Vampire Bat Swarmer@5,13;Vampire Bat Swarmer@6,13;Vampire Bat Swarmer@13,13",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Bookshelf",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Rug|",
            },
            Rows = new[]
            {
                ".AAAAAABBBBAAAAAA.",
                "ACDDDEDDDDDDEDDDCA",
                "ADDDDDDDDDDDDDDDDA",
                "ADDCDDDDDDDDDDCDDA",
                "ADDDDDDDDDDDDDDDDA",
                "ADDDDFFFFFFFFDDDDC",
                "BDDDDFFFFFFFFDDDDA",
                "BDDDDFFFFFFFFDDDDA",
                "BDDDDFFFFFFFFDDDDA",
                "BDDDDFFFFFFFFDDDDA",
                "ADDDDFFFFFFFFDDDDC",
                "ADDDDDDDDDDDDDDDDA",
                "ADDCDDDDDDDDDDCDDA",
                "ADDDDDDDDDDDDDDDDA",
                "ACDDDEDDDDDDEDDDCA",
                ".AAAAACAAAACAAAAA.",
            },
        };

        public static readonly RoomPrefab Room9 = new RoomPrefab
        {
            Name = "Room9", SpotX = 9, SpotY = 7, Seen = 2,
            Doors = new[] { "E7", "N7", "W7" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@1,11;Hellhound@1,8;Vampire Bat Swarmer@2,7;Armor Guard@6,7;Vampire Bat Swarmer@4,6;Vampire Bat Swarmer@4,12;Hellhound@6,2;Vampire Bat Swarmer@13,8;Hellhound@12,10;Vampire Bat Swarmer@15,7;Vampire Bat Swarmer@15,8;Vampire Bat Swarmer@14,10",
                "Lil Feratu@5,7;Armor Guard@5,10;Lesser Bald Vampire@6,13;Lesser Bald Vampire@6,12;Lesser Bald Vampire@9,5;Armor Guard@9,6;Lil Feratu@11,13;Armor Guard@11,12;Lil Feratu@14,7;Lesser Bald Vampire@14,8;Lesser Bald Vampire@13,8;Hellhound@14,7",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 2|",
                "Gothic Floor Slabs 2|Gothic Candelabra",
                "Gothic Rug|",
                "Gothic Floor Slabs 2|Gothic Window Light Ub",
                "Gothic Floor Slabs 2|Gothic Window Light Ua",
                "Space|Gothic Window 1",
            },
            Rows = new[]
            {
                "....ABBCCCCBBA....",
                "....ADEDDDDEDA....",
                "....ADDDDDDDDA....",
                "....ADDFFFFDDA....",
                "AAAAADDFFFFDDAAAAA",
                "ADEDDDDFFFFDDDDEDA",
                "ADDDDDDFFFFDDDDDDA",
                "CDDDDDDFFFFDDDDDDC",
                "CDDDDDDFFFFDDDDDDC",
                "CDDDDDDFFFFDDDDDDC",
                "CDDDDDDFFFFDDDDDDC",
                "BDDDDDDDDDDDDDDDDB",
                "BDDGDDDGDDGDDDGDDB",
                "ADDHDDDHDDHDDDHDDA",
                "AAAIAAAIAAIAAAIAAA",
            },
        };

        public static readonly RoomPrefab Boss1 = new RoomPrefab
        {
            Name = "Boss1", SpotX = 15, SpotY = 16, Seen = 3,
            Doors = new[] { "S14" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@15,44",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Window 1",
                "Space|Gothic Pillar",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Space|Gothic Portrait",
                "Gothic Floor Slabs 3|Gothic Window Light La",
                "Gothic Floor Slabs 3|Gothic Window Light Lb",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Window Light Rb",
                "Gothic Floor Slabs 3|Gothic Window Light Ra",
                "Gothic Rug|Lord Ruthven",
                "Gothic Big Tile|Gothic Pillar",
                "Gothic Big Tile|",
                "Gothic Big Tile|Gothic Arch",
                "Gothic Floor Slabs 2|Gothic Candelabra",
                "Gothic Floor Slabs 2|",
                "Gothic Floor Slabs 2|Gothic Window Light La",
                "Gothic Floor Slabs 2|Gothic Window Light Lb",
                "Gothic Floor Slabs 2|Gothic Window Light Rb",
                "Gothic Floor Slabs 2|Gothic Window Light Ra",
            },
            Rows = new[]
            {
                ".......AAABAACDDDDCAABAAA.......",
                "......ACEEFEEGEEEEGEEFEECA......",
                "......AEEEHEEEEEEEEEEHEEEA......",
                "......IEEEEEEEEEEEEEEEEEEI......",
                "......IEEECCEEEEEEEECCEEEI......",
                "......AEEECCEEEEEEEECCEEEA......",
                ".AAIIACEEEEEEEEEEEEEEEEEECAIIAA.",
                "ACEEEEEEEEEEEEEEEEEEEEEEEEEEEECA",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "BJKECCEEEELLLLLLLLLLLLEEEECCEMNB",
                "AEEECCEEEELLLLLLLLLLLLEEEECCEEEA",
                "AEEEEEEEEELLLLLLLLLLLLEEEEEEEEEA",
                "CGEEEEEEEELLLLLLLLLLLLEEEEEEEEGC",
                "DEEEEEEEEELLLLLLLLLLLLEEEEEEEEED",
                "DEEEEEEEEELLLLLLLLLLLLEEEEEEEEED",
                "DEEEEEEEEELLLLLOLLLLLLEEEEEEEEED",
                "DEEEEEEEEELLLLLLLLLLLLEEEEEEEEED",
                "CGEEEEEEEELLLLLLLLLLLLEEEEEEEEGC",
                "AEEEEEEEEELLLLLLLLLLLLEEEEEEEEEA",
                "AEEECCEEEELLLLLLLLLLLLEEEECCEEEA",
                "BJKECCEEEELLLLLLLLLLLLEEEECCEMNB",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "ACEEEEEEEEEEEEEEEEEEEEEEEEEEEECA",
                ".AAIIACEEEEEEEEEEEEEEEEEECAIIAA.",
                "......AEEECCEEEEEEEECCEEEA......",
                "......IEEECCEEEEEEEECCEEEI......",
                "......IEEEEEEEEEEEEEEEEEEI......",
                "......AEEEEEEEEEEEEEEEEEEA......",
                "......ACEEEEEEEEEEEEEEEECA......",
                ".......AAAIAAPQQQQPCAIAAA.......",
                ".............RQQQQR.............",
                "...........AAPQQQQPAA...........",
                "..........ACSTTTTTTSCA..........",
                "..........ATTTTTTTTTTA..........",
                "..........CTTTTTTTTTTC..........",
                "..........ATTTLLLLTTTA..........",
                "..........BUVTLLLLTWXB..........",
                "..........ATTTLLLLTTTA..........",
                "..........CTTTLLLLTTTC..........",
                "..........ATTTLLLLTTTA..........",
                "..........BUVTLLLLTWXB..........",
                "..........ATTTLLLLTTTA..........",
                "..........CTTTLLLLTTTC..........",
                "..........ATTTLLLLTTTA..........",
                "..........BUVTLLLLTWXB..........",
                "..........ATTTLLLLTTTA..........",
                "..........CTTTTTTTTTTC..........",
                "..........ATTTTTTTTTTA..........",
                "..........ACTTTTTTTTCA..........",
                "...........AAADDDDAAA...........",
            },
        };

        public static readonly RoomPrefab Room10 = new RoomPrefab
        {
            Name = "Room10", SpotX = 14, SpotY = 14, Seen = 3,
            Doors = new[] { "E12", "N12", "S12", "W12" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@14,25;Vampire Bat Swarmer@13,26;Lil Feratu@19,26;Vampire Bat Swarmer@10,23;Vampire Bat Swarmer@9,22;Vampire Bat Swarmer@15,24;Vampire Bat Swarmer@14,20;Vampire Bat Swarmer@10,16;Vampire Bat Swarmer@17,14;Vampire Bat Swarmer@9,14;Vampire Bat Swarmer@4,17;Lil Feratu@16,15;Vampire Bat Swarmer@8,15;Lil Feratu@10,14;Vampire Bat Swarmer@5,15;Vampire Bat Swarmer@9,15;Vampire Bat Swarmer@3,14;Vampire Bat Swarmer@7,14;Vampire Bat Swarmer@12,10;Vampire Bat Swarmer@6,11;Vampire Bat Swarmer@9,9;Hellhound@19,11;Vampire Bat Swarmer@3,9;Vampire Bat Swarmer@10,6;Vampire Bat Swarmer@14,5;Vampire Bat Swarmer@23,9;Vampire Bat Swarmer@23,10;Vampire Bat Swarmer@25,9;Vampire Bat Swarmer@13,9;Vampire Bat Swarmer@17,4;Vampire Bat Swarmer@10,2;Hellhound@13,4;Vampire Bat Swarmer@14,2;Vampire Bat Swarmer@16,2;Vampire Bat Swarmer@12,3;Lil Feratu@12,3",
                "Vampire Bat Swarmer@1,10;Lil Feratu@9,5;Armor Guard@10,11;Armor Guard@14,9;Hellhound@18,2;Hellhound@19,12;Vampire Bat Swarmer@21,16",
                "Lesser Bald Vampire@25,10;Vampire Bat Swarmer@23,12;Vampire Bat Swarmer@25,17;Vampire Bat Swarmer@22,15;Vampire Bat Swarmer@20,8;Vampire Bat Swarmer@18,13;Nosferatu@17,14;Vampire Bat Swarmer@16,6;Vampire Bat Swarmer@13,9;Lil Feratu@19,2;Lesser Bald Vampire@12,20;Lil Feratu@10,3;Nosferatu@13,23;Vampire Bat Swarmer@7,10;Lesser Bald Vampire@7,17;Vampire Bat Swarmer@9,24;Vampire Bat Swarmer@2,15;Vampire Bat Swarmer@1,14;Armor Guard@3,10",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|Gothic Candelabra",
                "Gothic Floor Slabs|",
                "Gothic Rug|",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs|Gothic Pillar",
                "Gothic Floor Slabs|Gothic Bookshelf Destructible",
            },
            Rows = new[]
            {
                ".......AAAAAAAAAAAAAA.......",
                ".......ABCCCCCCCCCCBA.......",
                ".......ACCCCCCCCCCCCA.......",
                ".......ACCCCCCCCCCCCA.......",
                ".......ACCCDDDDDDCCCA.......",
                ".......ACCCDDDDDDCCCA.......",
                ".......ACCCDDDDDDCCCA.......",
                "AAAAAAAECCCDDDDDDCCCEAAAAAAA",
                "ABCCCCCCCCCDDDDDDCCCCCCCCCBA",
                "ACCCCCCCCDDDDDDDDDDCCCCCCCCA",
                "ACCCCCCCCDDDDDDDDDDCCCCCCCCA",
                "ACCCDDDDDDDDDDDDDDDDDDDDCCCA",
                "ACCCDDDDDDDDFGGFDDDDDDDDCCCA",
                "ACCCDDDDDDDDGCCGDDDDDDDDCCCA",
                "ACCCDDDDDDDDGCCGDDDDDDDDCCCA",
                "ACCCDDDDDDDDFGGFDDDDDDDDCCCA",
                "ACCCDDDDDDDDDDDDDDDDDDDDCCCA",
                "ACCCCCCCCDDDDDDDDDDCCCCCCCCA",
                "ACCCCCCCCDDDDDDDDDDCCCCCCCCA",
                "ABCCCCCCCCCDDDDDDCCCCCCCCCBA",
                "AAAAAAAECCCDDDDDDCCCEAAAAAAA",
                ".......ACCCDDDDDDCCCA.......",
                ".......ACCCDDDDDDCCCA.......",
                ".......ACCCDDDDDDCCCA.......",
                ".......ACCCCCCCCCCCCA.......",
                ".......ACCCCCCCCCCCCA.......",
                ".......ABCCCCCCCCCCBA.......",
                ".......AAAAAAAAAAAAAA.......",
            },
        };

        public static readonly RoomPrefab Room11 = new RoomPrefab
        {
            Name = "Room11", SpotX = 13, SpotY = 7, Seen = 1,
            Doors = new[] { "E7", "W7" },
            Enemies = new[]
            {
                "Lesser Bald Vampire@2,8;Vampire Bat Swarmer@1,9;Lesser Bald Vampire@3,11;Vampire Bat Swarmer@2,10;Vampire Bat Swarmer@3,5;Lesser Bald Vampire@4,4;Lesser Bald Vampire@6,3;Lil Feratu@5,9;Lesser Bald Vampire@9,9;Vampire Bat Swarmer@10,8;Vampire Bat Swarmer@12,5;Vampire Bat Swarmer@13,9;Vampire Bat Swarmer@15,7;Lesser Bald Vampire@16,6;Lesser Bald Vampire@16,9;Vampire Bat Swarmer@18,8;Vampire Bat Swarmer@17,11;Vampire Bat Swarmer@17,6;Vampire Bat Swarmer@18,10;Lil Feratu@19,8;Lesser Bald Vampire@20,1;Vampire Bat Swarmer@20,10;Vampire Bat Swarmer@21,8;Lesser Bald Vampire@23,12;Vampire Bat Swarmer@24,10;Vampire Bat Swarmer@3,12",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Abyss Bones",
                "Gothic Floor Slabs|Rags",
                "Space|Gothic Pillar",
                "Gothic Big Tile|",
                "Space|Gothic Bookshelf",
            },
            Rows = new[]
            {
                "..AAAAAAA.AAAAAAA.AAAAAAA..",
                "..ABBCBBA.ABBCBBA.ACBBBDA..",
                "..ADBBBDA.ABBBBCA.ABBBCBA..",
                "..ABDBBCA.ADBBBBA.ABBDBBA..",
                "AAAEFFFEAAAEFFFEAAAEFFFEAAA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "ABDBBBBBBBBBBBBBBDBBBBBBBBA",
                "GBBBBBBBBBBBBBBBBBBBBBBBBBG",
                "GBBBBBBBBBBBBBBBBBBBBBBBBBG",
                "GBBBBBBBBBBBBBBBBBBBBBBBBBG",
                "GBBBBBBBBBBBBBBBBBBBBBBBBBG",
                "ABBBBBBBBBBBBBBBBBBBBDBBBBA",
                "ABBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAAAAAAAAAAAA",
            },
        };

        public static readonly RoomPrefab Room12 = new RoomPrefab
        {
            Name = "Room12", SpotX = 10, SpotY = 10, Seen = 2,
            Doors = new[] { "E8", "N8", "W8" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@2,8;Vampire Bat Swarmer@2,12;Vampire Bat Swarmer@2,9;Lil Feratu@1,11;Armor Guard@5,7;Lesser Bald Vampire@7,6;Armor Guard@7,16;Armor Guard@9,5;Vampire Bat Swarmer@10,12;Vampire Bat Swarmer@8,14;Armor Guard@8,16;Lil Feratu@11,6;Lil Feratu@10,5;Vampire Bat Swarmer@12,10;Vampire Bat Swarmer@13,12;Lil Feratu@14,7",
                "Armor Guard@17,8;Vampire Bat Swarmer@17,12;Armor Guard@16,11;Hellhound@13,16;Vampire Bat Swarmer@11,2;Vampire Bat Swarmer@11,17;Hellhound@10,12;Vampire Bat Swarmer@10,6;Vampire Bat Swarmer@10,15;Vampire Bat Swarmer@12,12;Vampire Bat Swarmer@8,16;Armor Guard@7,17;Armor Guard@6,12;Vampire Bat Swarmer@4,6;Vampire Bat Swarmer@5,9",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|",
                "Gothic Rug|",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs|Gothic Pillar",
                "Gothic Floor Slabs|Gothic Bookshelf Destructible",
            },
            Rows = new[]
            {
                ".....AAAAAAAAAA.....",
                ".....ABBBBBBBBA.....",
                ".....ABBCCCCBBA.....",
                ".....ABBCCCCBBA.....",
                ".....ABBCCCCBBA.....",
                "AAAAADBBCCCCBBDAAAAA",
                "ABBBBBBBCCCCBBBBBBBA",
                "ABBBBBBCCCCCCBBBBBBA",
                "ABCCCCCCEFFECCCCCCBA",
                "ABCCCCCCFBBFCCCCCCBA",
                "ABCCCCCCFBBFCCCCCCBA",
                "ABCCCCCCEFFECCCCCCBA",
                "ABBBBBBCCCCCCBBBBBBA",
                "ABBBBBBBCCCCBBBBBBBA",
                "AAAAADBBCCCCBBDAAAAA",
                ".....ABBCCCCBBA.....",
                ".....ABBCCCCBBA.....",
                ".....ABBCCCCBBA.....",
                ".....ABBBBBBBBA.....",
                ".....AAAAAAAAAA.....",
            },
        };

        public static readonly RoomPrefab Room13 = new RoomPrefab
        {
            Name = "Room13", SpotX = 9, SpotY = 7, Seen = 1,
            Doors = new[] { "N7", "S7", "W4" },
            Enemies = new[]
            {
                "Hellhound@9,2;Hellhound@11,12",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bookshelf",
                "Space|Gothic Pillar",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Gothic Rug|",
                "Space|Gothic Arch",
                "Gothic Floor Slabs 3|Gothic Candelabra",
            },
            Rows = new[]
            {
                "AAAABCBAAAABCBAAAA",
                "ADDDDEDDDDDDEDDDDA",
                "ADDDDFDDDDDDFDDDDA",
                "ADDGGGGGGGGGGGGDDA",
                "ADDGGGGGGGGGGGGDDA",
                "ADDGGGGGGGGGGGGDDA",
                "ADDGGGGGGGGGGGGDDA",
                "ADDGGGGGGGGGGGGDDA",
                "ADDGGGGGGGGGGGGDDA",
                "ADDDDDDDDDDDDDDDDA",
                "ADDDDDDDDDDDDDDDDA",
                "AAAABDDDDDDDDBAAAA",
                "....HDDDDDDDDH....",
                "....HIDDDDDDIH....",
                "....HHBAAAABHH....",
            },
        };

        public static readonly RoomPrefab Room14 = new RoomPrefab
        {
            Name = "Room14", SpotX = 10, SpotY = 10, Seen = 2,
            Doors = new[] { "E8", "N8", "S8", "W8" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@7,17;Vampire Bat Swarmer@12,16;Vampire Bat Swarmer@2,16;Vampire Bat Swarmer@6,16;Lil Feratu@16,17;Vampire Bat Swarmer@12,13;Armor Guard@17,12;Lesser Bald Vampire@16,11;Lesser Bald Vampire@17,12;Lesser Bald Vampire@12,9;Vampire Bat Swarmer@2,11;Vampire Bat Swarmer@13,6;Vampire Bat Swarmer@18,8;Vampire Bat Swarmer@14,7;Vampire Bat Swarmer@1,8;Lesser Bald Vampire@15,5;Lesser Bald Vampire@7,2;Armor Guard@6,2;Vampire Bat Swarmer@14,3;Armor Guard@17,3;Lil Feratu@14,2",
                "Armor Guard@14,14;Armor Guard@5,2;Armor Guard@4,4",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Window 1",
                "Space|Gothic Bookshelf",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Space|Gothic Portrait",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Window Light Ub",
                "Gothic Floor Slabs 3|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                ".AAABAAACCCCAAABAAA.",
                "ADEEFEEGEEEEGEEFEEDA",
                "AEEEHEEEEEEEEEEHEEEA",
                "AEEEEEEEEEEEEEEEEEEA",
                "IEEEEEEEEEEEEEEEEEEI",
                "IEEEEJJJJJJJJJJEEEEI",
                "AEEEEJJJJJJJJJJEEEEA",
                "DEEEEJJJJJJJJJJEEEED",
                "CEEEEJJJJJJJJJJEEEEC",
                "CEEEEJJJJJJJJJJEEEEC",
                "CEEEEJJJJJJJJJJEEEEC",
                "CEEEEJJJJJJJJJJEEEEC",
                "DEEEEJJJJJJJJJJEEEED",
                "AEEEEJJJJJJJJJJEEEEA",
                "IEEEEJJJJJJJJJJEEEEI",
                "IEEEEEEEEEEEEEEEEEEI",
                "AEEEEEEEEEEEEEEEEEEA",
                "AEEEKEEEEEEEEEEKEEEA",
                "ADEELEEGEEEEGEELEEDA",
                ".AAABAAACCCCAAABAAA.",
            },
        };

        public static readonly RoomPrefab Room15 = new RoomPrefab
        {
            Name = "Room15", SpotX = 9, SpotY = 9, Seen = 5,
            Doors = new[] { "N7", "S7" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@11,11;Armor Guard@13,12;Armor Guard@5,10;Armor Guard@2,5",
                "Vampire Bat Swarmer@6,2;Lesser Bald Vampire@7,3;Lesser Bald Vampire@5,4;Armor Guard@7,5;Lesser Bald Vampire@6,4;Lesser Bald Vampire@15,4;Lesser Bald Vampire@2,4;Lesser Bald Vampire@7,6;Lesser Bald Vampire@11,7;Nosferatu@7,6;Lesser Bald Vampire@12,10;Armor Guard@4,13;Lesser Bald Vampire@2,14;Nosferatu@7,16",
                "Vampire Bat Swarmer@9,16;Vampire Bat Swarmer@6,15;Vampire Bat Swarmer@11,16;Vampire Bat Swarmer@8,14;Vampire Bat Swarmer@2,14;Nosferatu@3,14;Lil Feratu@11,13;Vampire Bat Swarmer@7,12;Vampire Bat Swarmer@8,10;Vampire Bat Swarmer@1,13;Vampire Bat Swarmer@3,12;Lil Feratu@6,11;Vampire Bat Swarmer@5,11;Vampire Bat Swarmer@7,11;Vampire Bat Swarmer@7,10;Vampire Bat Swarmer@11,11;Vampire Bat Swarmer@2,9;Vampire Bat Swarmer@2,10;Vampire Bat Swarmer@2,10;Vampire Bat Swarmer@9,10;Vampire Bat Swarmer@2,8;Vampire Bat Swarmer@10,7;Vampire Bat Swarmer@15,8;Vampire Bat Swarmer@5,5;Nosferatu@9,4;Vampire Bat Swarmer@10,5;Vampire Bat Swarmer@11,3;Lil Feratu@9,3",
                "Lesser Bald Vampire@5,16;Lesser Bald Vampire@11,16;Lesser Bald Vampire@10,13;Lesser Bald Vampire@15,14;Lesser Bald Vampire@6,12;Armor Guard@16,9;Hellhound@8,6;Nosferatu@12,6;Nosferatu@4,3;Armor Guard@5,1;Vampire Bat Swarmer@13,6",
                "Hellhound@4,9;Hellhound@13,9;Hellhound@9,14",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs 3|",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs 3|Gothic Window Light La",
                "Gothic Floor Slabs 3|Gothic Window Light Lb",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Window Light Rb",
                "Gothic Floor Slabs 3|Gothic Window Light Ra",
                "Gothic Floor Slabs 3|Gothic Candelabra",
            },
            Rows = new[]
            {
                "...AABBCCCCBBAA...",
                "AAADEEEEEEEEEEDAAA",
                "AEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEA",
                "FGHEEEIIIIIIEEEJKF",
                "AEEEEEIIIIIIEEEEEA",
                "ALEDEEIIIIIIEEDELA",
                "AEEEEEIIIIIIEEEEEA",
                "BEEEEEIIIIIIEEEEEB",
                "BEEEEEIIIIIIEEEEEB",
                "AEEEEEIIIIIIEEEEEA",
                "ALEDEEIIIIIIEEDELA",
                "AEEEEEIIIIIIEEEEEA",
                "FGHEEEIIIIIIEEEJKF",
                "AEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEA",
                "AAADEEEEEEEEEEDAAA",
                "...AABBCCCCBBAA...",
            },
        };

        public static readonly RoomPrefab Room16 = new RoomPrefab
        {
            Name = "Room16", SpotX = 9, SpotY = 12, Seen = 2,
            Doors = new[] { "N7", "S7" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@10,22;Lil Feratu@12,22;Vampire Bat Swarmer@11,18;Vampire Bat Swarmer@2,19;Vampire Bat Swarmer@10,19;Vampire Bat Swarmer@4,19;Hellhound@3,16;Vampire Bat Swarmer@3,17;Vampire Bat Swarmer@6,15;Vampire Bat Swarmer@14,16;Vampire Bat Swarmer@8,15;Vampire Bat Swarmer@2,15;Lil Feratu@13,13;Vampire Bat Swarmer@12,14;Nosferatu@8,9;Vampire Bat Swarmer@3,8;Nosferatu@7,9;Hellhound@6,9;Vampire Bat Swarmer@11,6;Vampire Bat Swarmer@3,7;Lil Feratu@2,6;Lil Feratu@13,3",
                "Hellhound@10,19;Lesser Bald Vampire@11,20;Vampire Bat Swarmer@6,19;Vampire Bat Swarmer@6,19;Vampire Bat Swarmer@10,17;Vampire Bat Swarmer@10,17;Vampire Bat Swarmer@11,16;Lil Feratu@3,16;Lesser Bald Vampire@4,12;Vampire Bat Swarmer@9,12;Vampire Bat Swarmer@9,12;Lesser Bald Vampire@4,8;Lesser Bald Vampire@8,6;Vampire Bat Swarmer@9,7;Lesser Bald Vampire@6,4;Vampire Bat Swarmer@13,6;Lil Feratu@12,3",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Rug|",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs 3|Gothic Window Light La",
                "Gothic Floor Slabs 3|Gothic Window Light Lb",
                "Gothic Floor Slabs 3|Gothic Window Light Rb",
                "Gothic Floor Slabs 3|Gothic Window Light Ra",
            },
            Rows = new[]
            {
                ".AABBAACCCCAABBAA.",
                ".ADDDDEDDDDEDDDDA.",
                ".ADDDDDDDDDDDDDDA.",
                ".ADDDDDDDDDDDDDDA.",
                "AADDDDDDDDDDDDDDAA",
                "ADDDDDDFFFFDDDDDDA",
                "GHIDDDDFFFFDDDDJKG",
                "ADDDDDDFFFFDDDDDDA",
                "GHIDDDDFFFFDDDDJKG",
                "ADDDDDDFFFFDDDDDDA",
                "AADDDDDFFFFDDDDDAA",
                ".BDDDDDFFFFDDDDDB.",
                ".BDDDDDFFFFDDDDDB.",
                "AADDDDDFFFFDDDDDAA",
                "ADDDDDDFFFFDDDDDDA",
                "GHIDDDDFFFFDDDDJKG",
                "ADDDDDDFFFFDDDDDDA",
                "GHIDDDDFFFFDDDDJKG",
                "ADDDDDDFFFFDDDDDDA",
                "AADDDDDDDDDDDDDDAA",
                ".ADDDDDDDDDDDDDDA.",
                ".ADDDDDDDDDDDDDDA.",
                ".ADDDDEDDDDEDDDDA.",
                ".AABBAACCCCAABBAA.",
            },
        };

        public static readonly RoomPrefab Room17 = new RoomPrefab
        {
            Name = "Room17", SpotX = 10, SpotY = 9, Seen = 3,
            Doors = new[] { "E7", "N8", "S8", "W7" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@3,13;Vampire Bat Swarmer@11,5",
                "Lesser Bald Vampire@17,13;Lesser Bald Vampire@12,13;Armor Guard@5,11;Lesser Bald Vampire@2,8;Lesser Bald Vampire@2,2;Armor Guard@3,16",
                "Armor Guard@8,14;Hellhound@5,10;Hellhound@18,12;Vampire Bat Swarmer@8,6;Hellhound@16,5",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Window 1",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Space|Gothic Pillar",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Window Light Ub",
                "Gothic Floor Slabs 3|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                "AAAAABAACCCCAABAAAAA",
                "ADDDDEDFDDDDFDEDDDDA",
                "ADDDDGDDDDDDDDGDDDDA",
                "ADDHDDDDDDDDDDDDHDDA",
                "ADDDDDDDDDDDDDDDDDDA",
                "ADDDDDDDDDDDDDDDDDDA",
                "ADDDDDIIIIIIIIDDDDDA",
                "CDDDDDIIIIIIIIDDDDDC",
                "CDDDDDIIIIIIIIDDDDDC",
                "CDDDDDIIIIIIIIDDDDDC",
                "CDDDDDIIIIIIIIDDDDDC",
                "ADDDDDIIIIIIIIDDDDDA",
                "ADDDDDDDDDDDDDDDDDDA",
                "ADDDDDDDDDDDDDDDDDDA",
                "ADDHDDDDDDDDDDDDHDDA",
                "ADDDDJDDDDDDDDJDDDDA",
                "ADDDDKDFDDDDFDKDDDDA",
                "AAAAABAACCCCAABAAAAA",
            },
        };

        public static readonly RoomPrefab Room18 = new RoomPrefab
        {
            Name = "Room18", SpotX = 11, SpotY = 11, Seen = 1,
            Doors = new[] { "E9", "N9", "S9" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@18,6;Vampire Bat Swarmer@19,15;Vampire Bat Swarmer@19,16;Vampire Bat Swarmer@16,12;Vampire Bat Swarmer@15,10;Nosferatu@10,7;Armor Guard@10,7;Armor Guard@11,17;Nosferatu@8,11;Vampire Bat Swarmer@10,16;Vampire Bat Swarmer@11,18;Armor Guard@7,7;Vampire Bat Swarmer@6,4",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Floor Slabs 3|",
                "Space|Gothic Pillar",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Pillar",
                "Gothic Floor Slabs 3|Gothic Bookshelf Destructible",
            },
            Rows = new[]
            {
                "AAAABBBBBBBBBBBBBBAAAA",
                "ACDDDDDDDDDDDDDDDDDDCA",
                "ADDDDDDDDDDDDDDDDDDDDA",
                "ADDEFFFFFFFFFFFFFFEDDA",
                "BDDFFFFFFFFFFFFFFFFDDB",
                "BDDFFFFFFFFFFFFFFFFDDB",
                "BDDFFFFFFFFFFFFFFFFDDB",
                "BDDFFFFDDDDDDDDFFFFDDB",
                "BDDFFFFDDDDDDDDFFFFDDB",
                "BDDFFFFDDGHHGDDFFFFDDB",
                "BDDFFFFDDHDDHDDFFFFDDB",
                "BDDFFFFDDHDDHDDFFFFDDB",
                "BDDFFFFDDGHHGDDFFFFDDB",
                "BDDFFFFDDDDDDDDFFFFDDB",
                "BDDFFFFDDDDDDDDFFFFDDB",
                "BDDFFFFFFFFFFFFFFFFDDB",
                "BDDFFFFFFFFFFFFFFFFDDB",
                "BDDFFFFFFFFFFFFFFFFDDB",
                "ADDEFFFFFFFFFFFFFFEDDA",
                "ADDDDDDDDDDDDDDDDDDDDA",
                "ACDDDDDDDDDDDDDDDDDDCA",
                "AAAABBBBBBBBBBBBBBAAAA",
            },
        };

        public static readonly RoomPrefab Room19 = new RoomPrefab
        {
            Name = "Room19", SpotX = 9, SpotY = 9, Seen = 2,
            Doors = new[] { "N7", "S7", "W7" },
            Enemies = new[]
            {
                "Armor Guard@1,5",
                "Armor Guard@12,16;Armor Guard@8,12",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Gothic Rug|",
                "Space|Gothic Bookshelf",
            },
            Rows = new[]
            {
                ".AAAAAAAAAAAAAAAA.",
                "ABCDCCCCCCCCCCDCBA",
                "ACCCCCCCCCCCCCCCCA",
                "ADCCCCBCCCCBCCCCDA",
                "ACCCCCCCCCCCCCCCCA",
                "ACCCCCCCCCCCCCCCCA",
                "ACCBCCEEEEEECCBCCA",
                "ACCCCCEEEEEECCCCCA",
                "ACCCCCEEEEEECCCCCA",
                "ACCCCCEEEEEECCCCCA",
                "ACCCCCEEEEEECCCCCA",
                "ACCBCCEEEEEECCBCCA",
                "ACCCCCCCCCCCCCCCCA",
                "ACCCCCCCCCCCCCCCCA",
                "ADCCCCBCCCCBCCCCDA",
                "ACCCCCCCCCCCCCCCCA",
                "ABCDCCCCCCCCCCDCBA",
                ".AAAAAAFFFFAAAAAA.",
            },
        };

        public static readonly RoomPrefab Spawn2 = new RoomPrefab
        {
            Name = "Spawn2", SpotX = 7, SpotY = 10, Seen = 2,
            Doors = new[] { "N6" },
            Enemies = new string[0],
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Gothic Candelabra",
                "Space|Gothic Pillar",
                "Gothic Rug|",
                "Space|Gothic Landscape Lf",
                "Space|Gothic Landscape Rt",
            },
            Rows = new[]
            {
                "...AAABBBBAAA...",
                "...ACDCCCCDCA...",
                ".AAECCCCCCCCEAA.",
                "AECDCCFFFFCCDCEA",
                "ACCCCCFFFFCCCCCA",
                "AECCCFFFFFFCCCEA",
                "ACCCFFFFFFFFCCCA",
                "AECCFFFFFFFFCCEA",
                "ACCCFFFFFFFFCCCA",
                "AECCFFFFFFFFCCEA",
                "ACCCFFFFFFFFCCCA",
                "AECCFFFFFFFFCCEA",
                "ACCCCFFFFFFCCCCA",
                "AECCCCCCCCCCCCEA",
                ".ACCCCCCCCCCCCA.",
                ".AAECECCCCECEAA.",
                "...AAAAGHAAAA...",
            },
        };

        public static readonly RoomPrefab Room20 = new RoomPrefab
        {
            Name = "Room20", SpotX = 7, SpotY = 15, Seen = 3,
            Doors = new[] { "E13", "N5", "S5", "W13" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@7,26;Lil Feratu@7,27;Vampire Bat Swarmer@3,23;Armor Guard@11,23;Vampire Bat Swarmer@8,23;Vampire Bat Swarmer@12,23;Vampire Bat Swarmer@5,21;Vampire Bat Swarmer@10,20;Vampire Bat Swarmer@10,20;Vampire Bat Swarmer@8,19;Vampire Bat Swarmer@4,14;Nosferatu@2,13;Lil Feratu@6,11;Vampire Bat Swarmer@4,11;Vampire Bat Swarmer@7,10;Vampire Bat Swarmer@11,12;Vampire Bat Swarmer@5,10;Vampire Bat Swarmer@5,10;Vampire Bat Swarmer@8,10;Nosferatu@2,10;Vampire Bat Swarmer@10,9;Vampire Bat Swarmer@8,8;Armor Guard@12,8;Vampire Bat Swarmer@2,7;Vampire Bat Swarmer@7,8",
                "Vampire Bat Swarmer@2,9;Vampire Bat Swarmer@2,14;Vampire Bat Swarmer@4,19;Vampire Bat Swarmer@4,9;Lesser Bald Vampire@1,25;Lesser Bald Vampire@6,14;Lil Feratu@7,13;Lil Feratu@6,11;Lesser Bald Vampire@4,24;Lil Feratu@7,5;Vampire Bat Swarmer@8,15;Vampire Bat Swarmer@6,23;Vampire Bat Swarmer@3,25;Lil Feratu@5,24;Lesser Bald Vampire@7,23;Vampire Bat Swarmer@6,22;Lesser Bald Vampire@10,15;Lesser Bald Vampire@10,20;Lesser Bald Vampire@11,10;Vampire Bat Swarmer@11,12;Vampire Bat Swarmer@9,24;Lesser Bald Vampire@7,27;Vampire Bat Swarmer@12,21;Lesser Bald Vampire@11,8;Vampire Bat Swarmer@6,3",
                "Armor Guard@10,26;Vampire Bat Swarmer@4,27;Vampire Bat Swarmer@5,24;Vampire Bat Swarmer@7,20;Vampire Bat Swarmer@5,19;Vampire Bat Swarmer@11,17;Vampire Bat Swarmer@7,15;Vampire Bat Swarmer@9,16;Vampire Bat Swarmer@7,25;Vampire Bat Swarmer@8,24;Vampire Bat Swarmer@6,20;Vampire Bat Swarmer@2,22;Vampire Bat Swarmer@5,19;Vampire Bat Swarmer@7,18;Vampire Bat Swarmer@4,16;Vampire Bat Swarmer@12,16;Vampire Bat Swarmer@4,13;Vampire Bat Swarmer@4,12;Vampire Bat Swarmer@9,13;Vampire Bat Swarmer@6,9;Vampire Bat Swarmer@9,11;Vampire Bat Swarmer@8,12;Vampire Bat Swarmer@6,7;Vampire Bat Swarmer@11,6;Vampire Bat Swarmer@7,4;Vampire Bat Swarmer@5,2;Vampire Bat Swarmer@2,3",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Gothic Floor Slabs 2|Gothic Candelabra",
                "Gothic Floor Slabs 2|",
                "Space|Gothic Pillar",
                "Gothic Rug|",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs 2|Gothic Window Light La",
                "Gothic Floor Slabs 2|Gothic Window Light Lb",
                "Gothic Floor Slabs 2|Gothic Window Light Rb",
                "Gothic Floor Slabs 2|Gothic Window Light Ra",
                "Space|Gothic Bookshelf",
            },
            Rows = new[]
            {
                "..AAAABBAAAA..",
                "..ACDDDDDDCA..",
                "AAEDDDDDDDDEAA",
                "ADDDDDDDDDDDDA",
                "ADDDDFFFFDDDDA",
                "GHIDDFFFFDDJKG",
                "ADDDDFFFFDDDDA",
                "EDDDDFFFFDDDDE",
                "ADDDDFFFFDDDDA",
                "GHIDDFFFFDDJKG",
                "ADDDDFFFFDDDDA",
                "ADDDDFFFFDDDDA",
                "ADDDDFFFFDDDDE",
                "LDDDDFFFFDDDDA",
                "LDDDDFFFFDDDDB",
                "LDDDDFFFFDDDDB",
                "LDDDDFFFFDDDDA",
                "ADDDDFFFFDDDDE",
                "ADDDDFFFFDDDDA",
                "ADDDDFFFFDDDDA",
                "GHIDDFFFFDDJKG",
                "ADDDDFFFFDDDDA",
                "EDDDDFFFFDDDDE",
                "ADDDDFFFFDDDDA",
                "GHIDDFFFFDDJKG",
                "ADDDDFFFFDDDDA",
                "ADDDDDDDDDDDDA",
                "AAEDDDDDDDDEAA",
                "..ACDDDDDDCA..",
                "..AAALLLLAAA..",
            },
        };

        public static readonly RoomPrefab Room21 = new RoomPrefab
        {
            Name = "Room21", SpotX = 9, SpotY = 11, Seen = 1,
            Doors = new[] { "E10", "S7", "W10" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@6,20;Vampire Bat Swarmer@10,19;Nosferatu@11,18;Vampire Bat Swarmer@6,18;Vampire Bat Swarmer@10,17;Vampire Bat Swarmer@10,17;Vampire Bat Swarmer@6,15;Armor Guard@4,10;Armor Guard@2,10;Vampire Bat Swarmer@4,7;Armor Guard@14,5;Vampire Bat Swarmer@12,6;Vampire Bat Swarmer@15,5;Vampire Bat Swarmer@11,13",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Portrait",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs|Gothic Candelabra",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Gothic Window Light Da",
                "Gothic Floor Slabs|Gothic Window Light Db",
                "Space|Gothic Pillar",
                "Gothic Big Tile|",
                "Gothic Floor Slabs 2|",
                "Gothic Floor Slabs 2|Gothic Candelabra",
                "Gothic Rug|",
                "Gothic Floor Slabs 2|Gothic Window Light La",
                "Gothic Floor Slabs 2|Gothic Window Light Lb",
                "Gothic Floor Slabs 2|Gothic Window Light Rb",
                "Gothic Floor Slabs 2|Gothic Window Light Ra",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 2|Gothic Window Light Ub",
                "Gothic Floor Slabs 2|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                "...AABACAACABAA...",
                "...ADEEFEEFEEDA...",
                "...AEEEGEEGEEEA...",
                "AAAHIIIIIIIIIIHAAA",
                "AJJKJJJJJJJJJJKJJA",
                "AJJJJJJJJJJJJJJJJA",
                "AJJJJJLLLLLLJJJJJA",
                "CMNJJJLLLLLLJJJOPC",
                "AJJJJJLLLLLLJJJJJA",
                "AJJJJJLLLLLLJJJJJA",
                "QJJJJJLLLLLLJJJJJQ",
                "QJJJJJLLLLLLJJJJJQ",
                "QJJJJJLLLLLLJJJJJQ",
                "QJJJJJLLLLLLJJJJJQ",
                "AJJJJJLLLLLLJJJJJA",
                "AJJJJJLLLLLLJJJJJA",
                "CMNJJJLLLLLLJJJOPC",
                "AJJJJJJJJJJJJJJJJA",
                "BJJHJJJJJJJJJJHJJB",
                "AJJJRJJJJJJJJRJJJA",
                "AJJJSJJJJJJJJSJJJA",
                "AAAACAAQQQQAACAAAA",
            },
        };

        public static readonly RoomPrefab Room22 = new RoomPrefab
        {
            Name = "Room22", SpotX = 9, SpotY = 7, Seen = 1,
            Doors = new[] { "E5", "N7", "S7", "W5" },
            Enemies = new[]
            {
                "Lesser Bald Vampire@2,8;Lesser Bald Vampire@3,11;Vampire Bat Swarmer@1,6;Lil Feratu@3,8;Hellhound@1,3;Lil Feratu@2,2;Lesser Bald Vampire@5,3;Vampire Bat Swarmer@3,7;Lil Feratu@7,8;Lesser Bald Vampire@6,9;Lesser Bald Vampire@10,5;Lil Feratu@10,7;Armor Guard@11,6;Lesser Bald Vampire@11,4;Vampire Bat Swarmer@10,11;Hellhound@10,10;Lesser Bald Vampire@14,7;Vampire Bat Swarmer@15,3",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Window 1",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Gothic Rug|",
                "Gothic Floor Slabs 3|Gothic Pillar",
                "Gothic Floor Slabs 3|Gothic Window Light Ub",
                "Gothic Floor Slabs 3|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                "AAABACCDDDDCCABAAA",
                "AEEFEEEEEEEEEEFEEA",
                "AEEGEEEEEEEEEEGEEA",
                "CEEHHHHHHHHHHHHEEC",
                "CEEHIHHHHHHHHIHEEA",
                "DEEHHHHHHHHHHHHEED",
                "DEEHHHHHHHHHHHHEED",
                "DEEHHHHHHHHHHHHEED",
                "DEEHHHHHHHHHHHHEED",
                "CEEHIHHHHHHHHIHEEA",
                "CEEHHHHHHHHHHHHEEC",
                "AEEJEEEEEEEEEEJEEA",
                "AEEKEEEEEEEEEEKEEA",
                "AAABACCDDDDCCABAAA",
            },
        };

        public static readonly RoomPrefab Room23 = new RoomPrefab
        {
            Name = "Room23", SpotX = 8, SpotY = 12, Seen = 1,
            Doors = new[] { "N4", "S4", "W13" },
            Enemies = new[]
            {
                "Armor Guard@5,3;Nosferatu@5,6;Lesser Bald Vampire@5,10;Armor Guard@3,18;Armor Guard@8,21;Lesser Bald Vampire@14,20",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|",
                "Gothic Big Tile|",
                "Gothic Floor Slabs|Rags",
                "Gothic Floor Slabs|Abyss Bones",
                "Space|Gothic Pillar",
                "Space|Gothic Window 1",
                "Gothic Floor Slabs|Gothic Window Light La",
                "Gothic Floor Slabs|Gothic Window Light Lb",
            },
            Rows = new[]
            {
                "..AABBBBAA......",
                "..ACCCCCCA......",
                "..BCCCCCCB......",
                "..BCCCCCCB......",
                "..BCCCCCCB......",
                "..ACCCCCCA......",
                "AAAADDDDAAAA....",
                "ACCCCCCCCCCAAAAA",
                "ACCECCCCCFCGEFCA",
                "ACCCCCCCCCCDCCCA",
                "HIJCCCCCCCCDCCEA",
                "ACCCCCCCCCCDCCFA",
                "ACCCCCCCCCCGECCA",
                "BCCCCCCCCCCAAAAA",
                "BCCCCCCCCCCA....",
                "BCCCCCCCCCCA....",
                "BCCCCCCCCCCAAAAA",
                "ACCCCCCCCCCGFCCA",
                "ACCCCCCCCCCDCCEA",
                "HIJCCCCCCECDCCCA",
                "ACCCCCCCCCCDCEFA",
                "ACECCCCCCCCGCCCA",
                "ACCCCCCCCCCAAAAA",
                "AAAABBBBAAAA....",
            },
        };

        public static readonly RoomPrefab Room24 = new RoomPrefab
        {
            Name = "Room24", SpotX = 9, SpotY = 9, Seen = 1,
            Doors = new[] { "E7", "N7", "W7" },
            Enemies = new[]
            {
                "Armor Guard@15,9;Vampire Bat Swarmer@16,8;Vampire Bat Swarmer@14,10;Armor Guard@16,7;Armor Guard@14,6;Vampire Bat Swarmer@15,8;Armor Guard@12,11;Vampire Bat Swarmer@10,12;Vampire Bat Swarmer@4,6;Armor Guard@5,6;Vampire Bat Swarmer@3,11",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Candelabra",
                "Space|Gothic Pillar",
                "Gothic Rug|",
            },
            Rows = new[]
            {
                "...AAAABBBBAAAA...",
                "...ACCDCCCCDCCA...",
                "...ACCCCCCCCCCA...",
                "AAAECCCCCCCCCCEAAA",
                "ACCCCCCFFFFCCCCCCA",
                "ACCCCCCFFFFCCCCCCA",
                "ADCCCCCFFFFCCCCCDA",
                "BCCCFFFFFFFFFFCCCB",
                "BCCCFFFFFFFFFFCCCB",
                "BCCCFFFFFFFFFFCCCB",
                "BCCCFFFFFFFFFFCCCB",
                "ADCCCCCFFFFCCCCCDA",
                "ACCCCCCFFFFCCCCCCA",
                "ACCCCCCFFFFCCCCCCA",
                "AAAECCCCCCCCCCEAAA",
                "...ACCCCCCCCCCA...",
                "...ACCDCCCCDCCA...",
                "...AAAEAAAAEAAA...",
            },
        };

        public static readonly RoomPrefab Room25 = new RoomPrefab
        {
            Name = "Room25", SpotX = 11, SpotY = 11, Seen = 1,
            Doors = new[] { "N9", "S9" },
            Enemies = new[]
            {
                "Vampire Bat Swarmer@4,20;Hellhound@13,16;Lil Feratu@13,14;Hellhound@6,13;Nosferatu@17,15;Vampire Bat Swarmer@18,10;Lil Feratu@16,9;Vampire Bat Swarmer@9,5;Vampire Bat Swarmer@20,6;Vampire Bat Swarmer@7,1;Vampire Bat Swarmer@3,2;Vampire Bat Swarmer@5,9",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Abyss Bones",
                "Gothic Floor Slabs|Rags",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs|Gothic Pillar",
                "Gothic Floor Slabs|Gothic Bricks",
            },
            Rows = new[]
            {
                "AAAAAAAAABBBBAAAAAAAAA",
                "ACCCCCCCCCCCCCCCCDCCCA",
                "ADCCCCCECCCCCCCCCCCCCA",
                "ACCAAACCCCCCCCCCAAACCA",
                "ACCA.ACCCCCCCCCCA.ACCA",
                "ACCAAACCCCCCCCCCAAACEA",
                "ACCCCCCCCCCCCCCCCCCCCA",
                "ACECCCCCCCCCCCCCCCCCCA",
                "FCCCCCCCCCCCCCCCCCCCCF",
                "ACCCCCCCCGHHGCCECCCCCA",
                "ACCCCCCCCH..HCCCCCCCCA",
                "ACCCCCCCCH..HCCCCCCCCA",
                "ACCCCCCCCGHHGCCCCCCCCA",
                "FCCCCCCCCCCCCCCCCCCCCF",
                "ACCCDCCCCCCCCCCCCCCCCA",
                "ACCCCCCCCCCCCCCCCCCECA",
                "ACCAAACCCCCCCCCCAAACCA",
                "ACCA.ACCCCCCCCCCA.ACCA",
                "ACDAAACCCCCCCCCCAAACCA",
                "ACCCCCCECCCCCCCCCDCCCA",
                "ACCCCCCCCCCCCCCCCCCCDA",
                "AAAAAAAAABBBBAAAAAAAAA",
            },
        };

        public static readonly RoomPrefab Room26 = new RoomPrefab
        {
            Name = "Room26", SpotX = 9, SpotY = 7, Seen = 1,
            Doors = new[] { "E5", "N7", "S7", "W5" },
            Enemies = new[]
            {
                "Lil Feratu@3,12;Lil Feratu@12,6;Armor Guard@6,7;Lesser Bald Vampire@7,4;Lesser Bald Vampire@10,6;Lesser Bald Vampire@12,5;Lil Feratu@8,3;Lil Feratu@7,3;Lesser Bald Vampire@16,2;Armor Guard@5,1",
            },
            Cells = new[]
            {
                "|",
                "Space|Gothic Arch",
                "Space|Gothic Window 1",
                "Space|Gothic Portrait",
                "Space|Gothic Bookshelf",
                "Gothic Floor Slabs 3|",
                "Gothic Floor Slabs 3|Gothic Window Light Da",
                "Gothic Floor Slabs 3|Gothic Window Light Db",
                "Gothic Rug|",
                "Space|Gothic Pillar",
                "Gothic Floor Slabs 3|Gothic Window Light Ub",
                "Gothic Floor Slabs 3|Gothic Window Light Ua",
            },
            Rows = new[]
            {
                "AAABACCDDDDCCABAAA",
                "AEEFEEEEEEEEEEFEEA",
                "AEEGEEEEEEEEEEGEEA",
                "CEEHHHHHHHHHHHHEEC",
                "IEEHHHHHHHHHHHHEEC",
                "DEEHHHHHHHHHHHHEED",
                "DEEHHHHHHHHHHHHEED",
                "DEEHHHHHHHHHHHHEED",
                "DEEHHHHHHHHHHHHEED",
                "IEEHHHHHHHHHHHHEEC",
                "CEEHHHHHHHHHHHHEEC",
                "AEEJEEEEEEEEEEJEEA",
                "AEEKEEEEEEEEEEKEEA",
                "AAABACCDDDDCCABAAA",
            },
        };

        public static readonly RoomPrefab Treasure1 = new RoomPrefab
        {
            Name = "Treasure1", SpotX = 7, SpotY = 6, Seen = 1,
            Doors = new[] { "S5" },
            Enemies = new string[0],
            Cells = new[]
            {
                "|",
                "Space|Gothic Bricks",
                "Space|Gothic Pillar",
                "Space|Gothic Landscape Rt",
                "Space|Gothic Landscape Lf",
                "Gothic Floor Slabs|",
                "Gothic Floor Slabs|Coffin",
                "Space|Gothic Portrait",
                "Gothic Floor Slabs|Lesser Bald Vampire",
                "Gothic Big Tile|",
            },
            Rows = new[]
            {
                "AAABAACDAABAAA",
                "AEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEA",
                "AEEEFEEEEFEEEA",
                "GEEEEEEEEEEEEG",
                "AEEEEEEEEEEEEA",
                "AHEEEEEEEEEEEA",
                "GEEEHEEEEEEEEG",
                "AEHEEEEEEEEEEA",
                "AEEEEEHEEEEEEA",
                "AEEEEEEEEEEEEA",
                "AAAAABIIBAAAAA",
            },
        };

        public static readonly RoomPrefab[] Rooms = { Room1, Room2, Room3, Room4, Room5, Room6, Room7, Room8, Room9, Room10, Room11, Room12, Room13, Room14, Room15, Room16, Room17, Room18, Room19, Room20, Room21, Room22, Room23, Room24, Room25, Room26 };
    }
}
