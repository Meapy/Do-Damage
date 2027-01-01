using System.Collections.Generic;

namespace Shared.terrain.rooms
{
    // The Lost Halls' rooms, cut from Exalted Sanctum's (realm/worlds/LostHallsPrefabs.cs, AGPL-3.0, as
    // this repository); LostHallsLayout lays them out. Every room is 19 by 19 with its ring of walls, 26
    // apart; a door is the ring's 7th to 13th squares of a side, and a hallway 7 by 7 between two rings.
    // A piece is a letter a square, each a "ground|object" of its Cells ('.' nothing, left as it is).
    public static class LostHallsRooms
    {
        public const int Pitch = 26, Size = 19, Door = 6, Lanes = 7;

        public sealed class Piece
        {
            public readonly string Name;
            public readonly string[] Rows;
            private readonly string[] _cells;

            public Piece(string name, string[] cells, string[] rows)
            {
                Name = name;
                _cells = cells;
                Rows = rows;
            }

            public int Width => Rows[0].Length;
            public int Height => Rows.Length;

            // the square's ground and object, null for none
            public (string Ground, string Object) At(int x, int y)
            {
                var cell = _cells[Letters.IndexOf(Rows[y][x])];
                var bar = cell.IndexOf('|');
                return (bar > 0 ? cell.Substring(0, bar) : null, bar < cell.Length - 1 ? cell.Substring(bar + 1) : null);
            }

            private const string Letters = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        }

        // the walls a room's ring is made of, and how often each turns up
        public static readonly string[] RingWalls = { "LH Main Wall", "LH Vine Wall", "LH Cracked Wall", "LH Unlit Candle Wall", "LH Face Wall 2", "LH Void Wall", "LH Water Wall", "LH Face Wall 1", "LH Lit Candle Wall 1", "LH Lit Candle Wall 2" };
        public static readonly int[] RingWeights = { 1092, 130, 117, 42, 39, 35, 32, 29, 28, 25 };

        // the groups that hold the rooms, how often each comes, and where its monsters stand (name@x,y from the room's corner)
        public static readonly Dictionary<string, int> GroupWeights = new() { { "Crusade", 7 }, { "Oryx", 8 }, { "Golem", 8 }, { "Grotto", 18 } };
        public static readonly Dictionary<string, string[]> Groups = new()
        {
            ["Crusade"] = new[]
            {
                "LH Commander of the Crusade@2,5;LH Crusade Soldier@7,7;LH Crusade Soldier@6,11;LH Crusade Soldier@7,10;LH Crusade Soldier@9,7;LH Crusade Soldier@7,7;LH Crusade Soldier@5,12;LH Crusade Shipwright@2,3;LH Crusade Shipwright@2,5;LH Crusade Shipwright@2,2;LH Crusade Shipwright@2,3;LH Crusade Shipwright@2,3;LH Crusade Shipwright@2,4;LH Crusade Explorer@2,5;LH Crusade Explorer@3,9;LH Crusade Explorer@4,6",
                "LH Commander of the Crusade@13,2;LH Crusade Soldier@16,6;LH Crusade Soldier@12,5;LH Crusade Soldier@16,2;LH Crusade Soldier@16,5;LH Crusade Soldier@16,6;LH Crusade Soldier@15,3;LH Crusade Shipwright@16,6;LH Crusade Shipwright@16,5;LH Crusade Shipwright@16,5;LH Crusade Shipwright@16,6;LH Crusade Shipwright@16,5;LH Crusade Shipwright@15,6;LH Crusade Explorer@14,2;LH Crusade Explorer@14,4;LH Crusade Explorer@15,4",
            },
            ["Oryx"] = new[]
            {
                "LH Champion of Oryx@9,9;LH Oryx Swordsman@11,12;LH Oryx Swordsman@5,10;LH Oryx Swordsman@6,7;LH Oryx Armorbearer@4,13;LH Oryx Armorbearer@11,16;LH Oryx Armorbearer@3,13;LH Oryx Armorbearer@2,9;LH Oryx Armorbearer@2,8;LH Oryx Armorbearer@6,15;LH Oryx Admiral@10,15",
                "LH Champion of Oryx@10,9;LH Oryx Swordsman@10,13;LH Oryx Swordsman@13,10;LH Oryx Swordsman@13,10;LH Oryx Armorbearer@15,13;LH Oryx Armorbearer@11,15;LH Oryx Armorbearer@14,14;LH Oryx Armorbearer@12,15;LH Oryx Armorbearer@10,15;LH Oryx Armorbearer@16,8;LH Oryx Admiral@16,9",
                "LH Champion of Oryx@10,8;LH Oryx Swordsman@6,11;LH Oryx Swordsman@9,12;LH Oryx Swordsman@6,11;LH Oryx Armorbearer@3,10;LH Oryx Armorbearer@3,8;LH Oryx Armorbearer@2,8;LH Oryx Armorbearer@15,13;LH Oryx Armorbearer@6,15;LH Oryx Armorbearer@3,12;LH Oryx Admiral@9,15",
                "LH Champion of Oryx@10,9;LH Oryx Swordsman@11,12;LH Oryx Swordsman@13,10;LH Oryx Swordsman@11,12;LH Oryx Armorbearer@15,14;LH Oryx Armorbearer@11,15;LH Oryx Armorbearer@12,15;LH Oryx Armorbearer@16,8;LH Oryx Armorbearer@16,11;LH Oryx Armorbearer@15,13;LH Oryx Admiral@16,6",
            },
            ["Golem"] = new[]
            {
                "LH Tormented Golem@2,9;LH Golem of Fear@13,8;LH Golem of Fear@7,12;LH Golem of Fear@6,6;LH Golem of Anger@16,8;LH Golem of Anger@4,14;LH Golem of Anger@5,2;LH Golem of Sorrow@14,13;LH Golem of Sorrow@4,15;LH Golem of Sorrow@6,6",
            },
            ["Grotto"] = new[]
            {
                "LH Grotto Blob@9,9;LH Grotto Bat@2,13;LH Grotto Bat@2,5;LH Grotto Rat@10,8;LH Grotto Rat@7,14;LH Grotto Rat@2,8;LH Grotto Slime@13,12;LH Grotto Slime@14,10;LH Grotto Bat@3,9;LH Grotto Rat@7,4;LH Grotto Bat@3,8;LH Grotto Rat@15,13",
                "LH Grotto Rat@10,2;LH Grotto Blob@9,9;LH Grotto Bat@16,9;LH Grotto Rat@16,11;LH Grotto Rat@7,11;LH Grotto Slime@16,9;LH Grotto Slime@6,10;LH Grotto Bat@16,9;LH Grotto Rat@7,10;LH Grotto Rat@5,3;LH Grotto Bat@16,8",
                "LH Grotto Bat@16,8;LH Grotto Rat@16,11;LH Grotto Rat@8,11;LH Grotto Blob@9,9;LH Grotto Rat@16,9;LH Grotto Slime@8,7;LH Grotto Slime@6,3;LH Grotto Rat@8,9;LH Grotto Bat@16,8;LH Grotto Rat@10,7;LH Grotto Bat@16,8",
            },
        };

        // the boss piece faces east, the Defender's room entered from the west: that room's corner, and who stands where
        public const int BossCellX = 0, BossCellY = 7;
        public static readonly string[] BossSpots =
        {
            "LH Marble Defender S@1,24", "LH Marble Defender S@1,8", "LH Marble Defender S@17,23", "LH Marble Defender S@17,14",
            "LH Marble Defender S@17,20", "LH Marble Defender S@17,19", "LH Marble Defender S@17,22", "LH Marble Defender S@17,12",
            "LH Marble Defender S@17,18", "LH Marble Defender S@17,15", "LH Marble Defender S@17,9", "LH Marble Defender S@17,10",
            "LH Marble Defender S@17,21", "LH Marble Defender S@17,11", "LH Marble Defender S@17,17", "LH Marble Defender S@17,13",
            "LH Marble Defender S@17,8", "LH Marble Defender S@17,24", "LH Marble Defender@17,16", "LH Marble Colossus@42,16",
        };

        public static readonly Piece[] Spawns =
        {
            new Piece("Spawn1", new[]
            {
                "|", "Space|LH Face Wall 1", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|", "Space|LH Water Wall", "Space|LH Face Wall 2",
                "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile Bloody|", "LH Main Tile R|", "Space|LH Void Wall", "Space|LH Unlit Candle Wall", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|", "Space|LH Lit Candle Wall 2", "LH Hall Tile|", "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABBCBBDDDDDDDBEFGBB",
                "BHIIIIIIIIIIIIIIIJB",
                "BKLLLLLLLLLMLLLLLNB",
                "BKLLLLLLLLLLMLLLLNO",
                "BKLLLLLLLLLLLLLLLNB",
                "BKLLLLLLLLMLLLLLLNB",
                "DKLMLLLLLLLLLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "DKLLLLLLLLLLMLLLLND",
                "DKLLLLLLLLLLMLLLLND",
                "DKLLMLLLLLLLLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "BKLLLLLLLLLLLLLLLNB",
                "CKLLLLLLLLLLLLLLLNP",
                "GKLLLLLLLLLLLLLLLNC",
                "CKLLLLLLLLLLLLLLLNB",
                "BQRRRRRRRRRRRRRRRSB",
                "TGBBBBUUUUVUUBBCBGP",
            }),
            new Piece("Spawn2", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Face Wall 2",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|",
                "LH Main Tile R|", "Space|", "Space|LH Water Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
            }, new[]
            {
                "ABAAAACCCCCCCADAAEB",
                "AFGGGGGGGGGGGGGGGHA",
                "DIJJJJJJJJJKJJJJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJKJLA",
                "AIKJJJJJJJJJJJJJJLA",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJKJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "AIJJJJJJJJJJJKJJJLA",
                "AIJJJJJJJJKJJJJJJLA",
                "AIJJJJJJJJJKJJJJJLA",
                "NIJJJKJJJJJJJJJJJLA",
                "BOPPPPPPPPPPPPPPPQD",
                "ADNNAACCCCCCCAAAAAA",
            }),
            new Piece("Spawn3", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Void Wall", "LH Hall Tile|", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Lit Candle Wall 1", "Space|",
                "Space|LH Vine Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2",
            }, new[]
            {
                "AAABCADDDDDDDAAAAAA",
                "AEFFFFFFFFFFFFFFFGA",
                "AHIIIIIIIIIIIIIIIJB",
                "KHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "AHIIIIIIIIIIIIIIIJA",
                "CHIIIIIIIIIIIIIIIJM",
                "AHIIIIIIIIIIIIIIIJA",
                "BHIIIIIIIIIIIIIIIJA",
                "ANOOOOOOOOOOOOOOOPA",
                "QBARAALLLLLLLABAAAB",
            }),
            new Piece("Spawn4", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Lit Candle Wall 1", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Cracked Wall", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|",
                "LH Main Tile R|", "Space|", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 1",
                "Space|LH Face Wall 2",
            }, new[]
            {
                "ABBABBCCCCCCCBBBBDB",
                "BEFFFFFFFFFFFFFFFGA",
                "HIJJJJJJJJJJJJJKJLB",
                "BIJJJJJJJKJJJJJJJLB",
                "BIJJJJJJJJJJJJJJJLB",
                "BIJJJJJJJJKJJKJJJLB",
                "CIJJJJJJKJKJJJJJJLM",
                "CIJJJJJKJJJJJJKJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJKJKJJJLM",
                "BIJJJJJJJJJJJJJJJLB",
                "BIJJKJKJJJJJJJJJJLB",
                "BIJJJJJJKJJJJJJJJLA",
                "HIJJJJJJJJJJKJJJJLD",
                "BNOOOOOOOOOOOOOOOPB",
                "BABBBBCCCCCCCBBBQBR",
            }),
        };

        public static readonly Piece[] Treasures =
        {
            new Piece("Treasure1", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|", "Space|LH Water Wall", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "Space|LH Cracked Wall", "LH Main Tile L|", "LH Titan Tile|", "LH Main Tile R|", "Space|LH Unlit Candle Wall",
                "Space|LH Void Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 1", "LH Hall Tile|",
                "Space|LH Face Wall 2",
            }, new[]
            {
                "AABBBBCCCCCCCBBBABB",
                "DEFFFFFFFFFFFFFFFGH",
                "BIJJJJJJJJJJJJJJJKH",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "BIJJJJJJJJJJJJJJJKB",
                "AIJJJJJJJJJJJJJJJKA",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKL",
                "MNOOOOOOOOOOOOOOOPB",
                "BABBQBRRRRRRRBBSBBD",
            }),
            new Piece("Treasure2", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|", "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "LH Main Tile L|", "LH Titan Tile|", "LH Main Tile R|", "Space|LH Unlit Candle Wall", "Space|LH Water Wall",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "LH Hall Tile|", "Space|LH Void Wall",
            }, new[]
            {
                "ABAAAACCCCCCCAAAAAA",
                "DEFFFFFFFFFFFFFFFGA",
                "AHIIIIIIIIIIIIIIIJK",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJK",
                "AHIIIIIIIIIIIIIIIJA",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "KHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJL",
                "AMNNNNNNNNNNNNNNNOL",
                "AABAAAPPPPPPPAAQLBQ",
            }),
            new Piece("Treasure3", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "Space|", "Space|LH Lit Candle Wall 1", "Space|LH Vine Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Face Wall 2", "LH Main Tile L|", "LH Titan Tile|", "LH Main Tile R|",
                "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 2", "Space|LH Unlit Candle Wall", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|", "LH Hall Tile|",
            }, new[]
            {
                "AAABAACCCCCCCAAAADE",
                "AFGGGGGGGGGGGGGGGHA",
                "IJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLM",
                "AJKKKKKKKKKKKKKKKLN",
                "AJKKKKKKKKKKKKKKKLA",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "AJKKKKKKKKKKKKKKKLA",
                "EJKKKKKKKKKKKKKKKLA",
                "OJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "APQQQQQQQQQQQQQQQRA",
                "EMAAAASSSSSSSAEEAAA",
            }),
            new Piece("Treasure4", new[]
            {
                "|", "Space|LH Main Wall", "Space|", "Space|LH Cracked Wall", "Space|LH Face Wall 1", "Space|LH Vine Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Titan Tile|", "LH Main Tile R|", "Space|LH Void Wall",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "LH Hall Tile|",
            }, new[]
            {
                "AAAAAABBBBBBBAACAAD",
                "EFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "EIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKE",
                "AIJJJJJJJJJJJJJJJKA",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJJJJKE",
                "AIJJJJJJJJJJJJJJJKD",
                "AMNNNNNNNNNNNNNNNOE",
                "AAAAAAPPPPPPPAACEAL",
            }),
        };

        public static readonly Piece[] PotRooms =
        {
            new Piece("Pot1", new[]
            {
                "|", "Space|LH Void Wall", "Space|LH Cracked Wall", "Space|LH Main Wall", "Space|LH Water Wall", "Space|", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Main Tile Bloody|",
                "Space|LH Unlit Candle Wall", "LH Main Tile|LH Pot 7", "LH Hall Tile|", "LH Main Tile|LH Pot 2", "LH Main Tile|LH Pot 1",
                "Space|LH Lit Candle Wall 2", "LH Main Tile L|LH Pot 2", "Space|LH Face Wall 1", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|",
            }, new[]
            {
                "ABCCDCEEEEEEECCCCCC",
                "CFGGGGGGGGGGGGGGGHC",
                "CIJJJJJJJJJJJJJJJKB",
                "CIJJJJJLJJJJJJJJJKM",
                "CIJJJNJJJJJJJJJJJKD",
                "CIJJJJJLJJJJJJJLJKC",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJPJJJKE",
                "OIJJJJJJJJJJJJJJPKE",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJJJJJKE",
                "CIJJJJJJJQJJJJJJLKC",
                "CIJJJJJJJJJJJJJJJKC",
                "RIJJPJJJJJJJJJJJJKC",
                "CSJJJJJJJJJJJJJJJKT",
                "CUVVVVVVVVVVVVVVVWB",
                "CDCCCCEEEEEEECDRCCC",
            }),
            new Piece("Pot2", new[]
            {
                "|", "Space|LH Face Wall 1", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|", "Space|LH Vine Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile Bloody|", "LH Main Tile|", "LH Main Tile|LH Pot 1",
                "LH Main Tile R|", "LH Main Tile|LH Remains", "Space|LH Water Wall", "LH Main Tile|LH Pot 2", "LH Main Tile L|LH Pot 2",
                "LH Main Tile|LH Pot 5", "LH Main Tile R|LH Pot 2", "Space|LH Face Wall 2", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|", "Space|LH Void Wall", "LH Hall Tile|",
            }, new[]
            {
                "ABBBCBDDDDDDDBCBBBE",
                "BFGGGGGGGGGGGGGGGHB",
                "BIJKKKKKKKKKKLKKKMB",
                "BIKKKKKKKKKKKKKKKMC",
                "EIKKKKKKKKKNKKKKKMO",
                "BIKKKKKKKKKKNKKKKMB",
                "DIKKKKKKKPKKKKKKPMD",
                "DIKKKKKKPKKKKKKKKMD",
                "DQKKKJKKKKKKKKKKKMD",
                "DIKKKKKKKKKKKKKKKMD",
                "DIKKKKKRKKKKKKKKKSD",
                "DIKKKKKKKKKKKKKKKMD",
                "DIKKKKKKJKKKKKKKKMD",
                "BIKKKKKKKKKKKKKKKMB",
                "BIKKKKKKKKKKKKKKPMB",
                "BIKKPKKKKKKKKKKKKMB",
                "BIKKKKKKPKKKKKKKKMC",
                "TUVVVVVVVVVVVVVVVWB",
                "XBBCBBYYYYYYYBBBBBB",
            }),
            new Piece("Pot3", new[]
            {
                "|", "Space|LH Cracked Wall", "Space|LH Main Wall", "Space|LH Vine Wall", "LH Hall Tile|", "LH Main Tile UL|LH Slime Goop",
                "LH Main Tile U|", "LH Main Tile UR|LH Pot 1", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Main Tile|LH Remains",
                "LH Main Tile|LH Pot 4", "LH Main Tile|LH Pot 1", "LH Main Tile|LH Pot 2", "LH Main Tile Bloody|", "Space|",
                "LH Main Tile R|LH Pot 2", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile B|LH Pot 2", "LH Main Tile B|LH Pot 1",
                "LH Main Tile BR|", "Space|LH Void Wall",
            }, new[]
            {
                "ABCBBBDDDDDDDBBCBBB",
                "CEFFFFFFFFFFFFFFFGB",
                "BHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIKLIIIJB",
                "BHIIIIMIIIIIIINIIJB",
                "BHIOIIIIIIIIIIKIIJB",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIOIIIIIIIIIIJP",
                "PHIIIIIIIKIIIIINIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "BHIIIIIIIIIIIIIIIQB",
                "CHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJB",
                "BHIIOIIIIIIIIIOIIJB",
                "BRSSTUSSSSSSSSSSSVB",
                "BCBWBBPPPPPPPBBABWB",
            }),
            new Piece("Pot4", new[]
            {
                "|", "Space|LH Main Wall", "Space|", "Space|LH Face Wall 2", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile|LH Pot 2", "LH Main Tile Bloody|", "LH Main Tile R|", "Space|LH Lit Candle Wall 1", "Space|LH Cracked Wall",
                "LH Hall Tile|", "LH Main Tile|LH Pot 1", "LH Main Tile|LH Remains", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile B|LH Pot 5", "LH Main Tile BR|", "Space|LH Unlit Candle Wall", "Space|LH Water Wall",
            }, new[]
            {
                "AAAAAABBBBBBBACDAED",
                "FGHHHHHHHHHHHHHHHID",
                "AJKKKLKLKKKKKKKMKNA",
                "OJKKKKKKKKKKKKKKKNP",
                "AJKKKKKKKKKKLKKKKNA",
                "AJKKKKKKKKKKKKKKKNA",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKRKKKKKKKKKKNB",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKKKSKKKKKKKKNB",
                "QJKKKKKKKKKKMKKKKNB",
                "AJKKKKKKKKKKKKKKKNA",
                "AJKKKKKKKKKKKKKKKNA",
                "PJKKKKKKKKKKKKLKKNC",
                "AJKKKKRKKKKKKKKKKNA",
                "ATUUUUUUUUUUUVUUUWA",
                "AAXAYABBBBBBBAAAAAA",
            }),
        };

        public static readonly Piece[] Rooms =
        {
            new Piece("Room1", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Water Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Unlit Candle Wall",
                "Space|LH Void Wall", "LH Main Tile Bloody|", "Space|", "LH Gem Tile|", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
                "LH Hall Tile Bloody|",
            }, new[]
            {
                "AABAAACCCCCCCADEEDA",
                "AFGGGGGGGGGGGGGGGHA",
                "BIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJJJJKA",
                "MIJJJJJJJJJJJJJJJKA",
                "AINJJJJJJJJJJJJJJKA",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJPJNJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "DQRRRRRRRRRRRRRRRSA",
                "AAAADACTCCCCCADBAAA",
            }),
            new Piece("Room2", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Water Wall", "LH Hall Tile|", "Space|LH Face Wall 2", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Cracked Wall",
                "LH Gem Tile|", "LH Main Tile Bloody|", "LH Main Tile|LH Remains", "Space|LH Face Wall 1", "Space|LH Lit Candle Wall 1",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|",
            }, new[]
            {
                "AAABCADDDDDDDAEBAAA",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJJJJKB",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJMJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJNJJJJKD",
                "DIJJJJJJOJJJNJJJJKD",
                "AIJJJJJJJJJJJJJJJKA",
                "BIJJJJJJJJJJJJJJJKL",
                "PIJJJJJJJJJJJJJJJKQ",
                "LIJJJJJJJJJJJJJJJKA",
                "ARSSSSSSSSSSSSSSSTA",
                "ALALAAUUUUUUUABABBA",
            }),
            new Piece("Room3", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "Space|LH Vine Wall", "Space|", "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile Bloody|",
                "LH Main Tile|", "LH Main Tile R|", "Space|LH Face Wall 2", "LH Hall Tile|", "LH Gem Tile|", "LH Main Tile L|LH Remains",
                "LH Main Tile|LH Remains", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
            }, new[]
            {
                "ABCAAADDDDDDDAEFAEC",
                "AGHHHHHHHHHHHHHHHIA",
                "AJKLLLLLLLLLKLLLLMA",
                "AJLLKLLLLLLLLLLLLMN",
                "AJLLLLLLLLLLLLLLLMA",
                "AJLLKLLLLLKLLLLLLMA",
                "OJLLLLLKLLLLLLLLLMO",
                "OJLLLLLLLLLLLLLLLMO",
                "OJKLLLLLKLLLLLLLLMO",
                "OJLLLLLLLPLLLLLLLMO",
                "OQLLLLLLLLKLLLLLLMO",
                "OJLLLLLLLLLLRLLLLMO",
                "OJLLLLLLLLKLLLLLLMO",
                "AJLLLLLLKLLLLLLLLMA",
                "AJLLLLLLLLLLLLLLLMA",
                "NJLLLLLLLLLLLLLLLME",
                "AJLLLLLLLLLLLKLLLMA",
                "ASTTTTTTTTTTTTTTTUA",
                "EAAEAAOOOOOOOAEAAVW",
            }),
            new Piece("Room4", new[]
            {
                "|", "Space|LH Void Wall", "Space|LH Unlit Candle Wall", "Space|LH Vine Wall", "Space|LH Main Wall", "LH Hall Tile|",
                "Space|LH Lit Candle Wall 1", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Cracked Wall", "LH Main Tile L|",
                "LH Main Tile|", "LH Main Tile R|", "LH Main Tile Bloody|", "LH Main Tile|LH Remains", "LH Gem Tile|", "Space|LH Face Wall 2",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Water Wall", "Space|",
            }, new[]
            {
                "ABCDCDEEEEEEEDDDDDF",
                "DGHHHHHHHHHHHHHHHIJ",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLNLLLLLLLLLLLLMJ",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "EKLLLLLLLLLLLLLLLME",
                "EKLLLLLLLOLLLLLLLME",
                "EKLLLLLLLLLLLLLLLME",
                "EKLLLLLLLPLLLLLLLME",
                "EKLLLLLLLLLLLLLLLME",
                "EKLLLLLLLLNLLLLLLME",
                "EKLLLLLLLLLLLLLLLME",
                "DKLLLLLLLLLLLLLLLMD",
                "AKLLLLLLLLLLLLLNLMD",
                "DKLLLLLLLLLLLLLLLMQ",
                "DKLLLLLLLLLLLLLLLMD",
                "DRSSSSSSSSSSSSSSSTD",
                "UDDQDDVVVVVVVDCADDD",
            }),
            new Piece("Room5", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Main Tile L|LH Remains", "Space|", "LH Main Tile Bloody|", "LH Gem Tile|", "Space|LH Vine Wall",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Lit Candle Wall 1", "Space|LH Face Wall 1",
                "LH Hall Tile Bloody|", "Space|LH Face Wall 2",
            }, new[]
            {
                "ABAACADDDDDDDAAEAFB",
                "AGHHHHHHHHHHHHHHHIA",
                "AJKKKKKKKKKKKKKKKLA",
                "AMKKKKKKKKKKKKKKKLF",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "NJKKKKKKKKKKKKKKKLN",
                "NJKKKKKKKKKKKKKKKLN",
                "NJKKKOKKKKKKKKKKKLN",
                "NJKKKKKKKPKKKKKKKLN",
                "NJKKKKKKKKKKKKKKKLN",
                "NJKKKKKKKKKKKKKOKLN",
                "NJKKKKKKKKKKKKKKKLN",
                "AJKKKKKKKKKKKKKKKLA",
                "QJKKKKKKKKKKKOKKKLA",
                "QMKKKKKKKKKKKKKKOLQ",
                "AJKKKKKKKKKKOKKKKLQ",
                "CRSSSSSSSSSSSSSSSTU",
                "AAEVCADWDDDDDAAAXQA",
            }),
            new Piece("Room6", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Unlit Candle Wall", "LH Hall Tile|", "Space|LH Water Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Lit Candle Wall 1", "Space|",
                "LH Gem Tile|", "LH Main Tile|LH Remains", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile B|LH Remains", "LH Main Tile BR|",
                "Space|LH Lit Candle Wall 2", "Space|LH Vine Wall", "Space|LH Cracked Wall",
            }, new[]
            {
                "ABAAAACCCCCCCAADAAA",
                "AEFFFFFFFFFFFFFFFGA",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "KHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIMIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIINIIIIIJA",
                "DHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "AOPPPPPPPPQPPPPPPRS",
                "TATAUALLLLLLLATABTU",
            }),
            new Piece("Room7", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Lit Candle Wall 1", "Space|LH Water Wall", "Space|LH Vine Wall", "LH Hall Tile|",
                "Space|LH Lit Candle Wall 2", "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|",
                "Space|LH Void Wall", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|", "LH Main Tile R|", "Space|LH Face Wall 1",
                "LH Main Tile|LH Remains", "LH Main Tile R|LH Remains", "Space|", "LH Gem Tile|", "LH Main Tile|LH Slime Goop",
                "Space|LH Unlit Candle Wall", "LH Main Tile|LH Broken Pillar", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile B|LH Broken Pillar", "LH Main Tile BR|", "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABCDAAEEEEEEEAFAAGA",
                "AHIIIIIIIIIIIIIIIJA",
                "KLMMMNMMMMMMMMMMMOP",
                "CLNMNMMMMQMMMMMMMOA",
                "ALMMMMMMMMMMMMMMMOA",
                "ALMMMMMMMMMMMMMNMRA",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMNMMTMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMNMMMMMOS",
                "ALMMMMMNMMMMMMMMMOA",
                "ALMMMMMUMMMMMMMMMOV",
                "ALMMMMMMMMNMMMMMMOG",
                "ALMMMMMMMMMMWMMMMOA",
                "PXYYYYYYYYYZYYYYYaA",
                "PAAACAEEEEbEEAAAAAA",
            }),
            new Piece("Room8", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 2", "LH Hall Tile|", "Space|LH Lit Candle Wall 2", "Space|LH Face Wall 1",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|",
                "LH Main Tile R|", "Space|LH Vine Wall", "Space|", "LH Main Tile R|LH Remains", "LH Main Tile|LH Remains", "LH Gem Tile|",
                "LH Hall Tile Bloody|", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Water Wall",
                "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABAAAACCCCCCCAADEAA",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJKJJKJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "MIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "NIJJJJJJJJJJJJJJJLC",
                "NIJJJJJJJJJJJJJJJOC",
                "NIJJJJJJPJJJJJJJJLC",
                "NIJJJJJJJQJJJJJJJLR",
                "NIJJJJJJJJJJJJJJJLC",
                "NIJJJKJJJJJJJJJJJLC",
                "NIJJJJJJJJJJJJJJJLC",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLM",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLM",
                "ASTTTTTTTTTTTTTTTUA",
                "AVAWAANNNNNNNAAAAAA",
            }),
            new Piece("Room9", new[]
            {
                "|", "Space|LH Water Wall", "Space|LH Main Wall", "Space|LH Vine Wall", "LH Hall Tile|", "LH Hall Tile Bloody|",
                "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Unlit Candle Wall", "LH Main Tile L|",
                "LH Main Tile|", "LH Main Tile R|", "LH Gem Tile|", "LH Main Tile Bloody|", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|", "Space|LH Face Wall 2",
            }, new[]
            {
                "ABBCBBDDDEDDDBBFBBB",
                "AGHHHHHHHHHHHHHHHIJ",
                "BKLLLLLLLLLLLLLLLMB",
                "BKLLLLLLLLLLLLLLLMB",
                "BKLLLLLLLLLLLLLLLMA",
                "BKLLLLLLLLLLLLLLLMB",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLNLLLLLLLMD",
                "DKLLLLOOLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "BKLLOLLLLLLLLLLLLMB",
                "BKLLLLLLLLLLLLLLLMB",
                "AKLLLLLLLLLLLLLLLMF",
                "BKLLLLLOLLLLLLLLLMF",
                "FPQQQQQQQQQQQQQQQRB",
                "FSBBBBDDDDDDDBBBBBS",
            }),
            new Piece("Room10", new[]
            {
                "|", "Space|LH Water Wall", "Space|LH Main Wall", "Space|LH Void Wall", "LH Hall Tile|", "Space|LH Face Wall 2", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Vine Wall",
                "LH Main Tile|LH Remains", "LH Gem Tile|", "Space|LH Face Wall 1", "Space|LH Cracked Wall", "LH Main Tile Bloody|",
                "Space|LH Lit Candle Wall 2", "LH Main Tile BL|", "LH Main Tile B|LH Remains", "LH Main Tile B|", "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall", "Space|", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "ABBBCBDDDDDDDBBBBBB",
                "EFGGGGGGGGGGGGGGGHB",
                "AIJJJJJJJJJJJJJJJKB",
                "LIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJMJJJJJJKD",
                "DIJJJJJJJNJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "BIJJJJJMJJJJJJJJJKB",
                "OIJJJJJJJJJJJJJJJKP",
                "BIJJQJJJJJJJJJJJJKL",
                "LIJJJJJJJJJJJJJJJKR",
                "CSTUUUUUUUUUUUUUUVB",
                "BBBWBBXXXXXXXBBBBYB",
            }),
            new Piece("Room11", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "Space|LH Water Wall", "LH Hall Tile|", "LH Hall Tile Bloody|",
                "Space|LH Vine Wall", "Space|LH Unlit Candle Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|",
                "Space|LH Lit Candle Wall 2", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Lit Candle Wall 1",
                "Space|LH Face Wall 2", "LH Main Tile Bloody|", "Space|", "LH Gem Tile|", "LH Main Tile L|LH Remains", "LH Main Tile|LH Remains",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Cracked Wall",
            }, new[]
            {
                "ABAACADDEDDDDAAAFAA",
                "GHIIIIIIIIIIIIIIIJA",
                "KLMMMMMMMMMMMMMMMNO",
                "ALMMMMMMMMMMMMMMMNA",
                "PLMMMQMMMMMMMMMMMNG",
                "ALMMMMMMMMMQMMMMQNA",
                "DLMMMMMMMMMMMMMMMNR",
                "DLMMMMMMMMMMQMMMMNR",
                "DLMMMMMMMMMMMMMMMNR",
                "DLMMMMMMMSMMMMMMMNR",
                "DLMMMMMMMMMMMMMMMNR",
                "DLMQMMMMMMMMMQMMMNR",
                "DTMMMMMMMMMMMMMMMNR",
                "ALMMMUMMMQMMMMMMMNA",
                "ALMMMMMMMMMMMMMMQNA",
                "KLMMMMMMMMMMMMMMMNA",
                "ALMMMMMMMMMMMMMMMNA",
                "AVWWWWWWWWWWWWWWWXA",
                "ABAAOARRRRRRRAOAAAY",
            }),
            new Piece("Room12", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Lit Candle Wall 2", "Space|", "Space|LH Water Wall", "Space|LH Vine Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Main Tile|LH Remains",
                "LH Hall Tile|", "LH Gem Tile|", "LH Hall Tile Bloody|", "LH Main Tile Bloody|", "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
            }, new[]
            {
                "AABAAACCCCCCCADEAAA",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJLJJJJJJLKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "MIJJJJJJJJJJJJJJJKM",
                "MIJJJJJJJJJJJJJJJKM",
                "MIJJJJJJJJJJJJJJJKM",
                "MIJJJJJJJNJJJJJJJKM",
                "OIJJJJJJJJJJJJJJJKM",
                "MIJJJJJPJJJJJJJJJKM",
                "MIJJJJJJJJJJJJJJJKM",
                "AIJJJJPJJJJJJJJJJKA",
                "EIJJJJJJJJJJJJJJJKA",
                "QIJJJJJJJJJJJJJJJKR",
                "AIJJJJJJJJJJJJJJJKA",
                "ASTTTTTTTTTTTTTTTUA",
                "AAAARAMMMMMMMAAADER",
            }),
            new Piece("Room13", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Vine Wall", "Space|", "Space|LH Lit Candle Wall 2",
                "Space|LH Void Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile Bloody|", "LH Main Tile R|", "Space|LH Face Wall 1", "LH Main Tile L|LH Remains", "LH Main Tile|LH Broken Pillar",
                "LH Hall Tile|", "LH Gem Tile|", "LH Main Tile|LH Remains", "Space|LH Unlit Candle Wall", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|",
            }, new[]
            {
                "AABCAADDDDDDDAAEAFC",
                "AGHHHHHHHHHHHHHHHIB",
                "AJKKLKKKKKKKKKKKKMA",
                "AJKKKKKKKKKKKKKKKMN",
                "EJKKKKKKKKKKKKKKKMA",
                "AOKKKKKKKKKKKKKKKMA",
                "DJKKKKKKKKPKKKKKKMQ",
                "DJKKKKKKKKKKKKKKKMQ",
                "DJKKKKKPKKKKKKKKKMQ",
                "DJKKKKKKKRKKKKKKKMQ",
                "DJKKKKKKKKKKKKKKKMQ",
                "DJKKSKKKKLKKKKKKKMQ",
                "DJKKKKKKKKKKKKKKKMQ",
                "AJKKKKKKKKKKKKKKKMA",
                "CJKKKKKKKKKKLKKKKMA",
                "TOKKKKKKKKKKKKKKKMA",
                "AJLKKKKKKLKKKKKKKMA",
                "AUVVVVVVVVVVVVVVVWA",
                "AAAAAAQQQQQQQAAFAAA",
            }),
            new Piece("Room14", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 1", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Main Tile|LH Slime Goop", "LH Main Tile|LH Remains", "LH Main Tile Bloody|", "Space|", "LH Gem Tile|",
                "LH Main Tile|LH Halls Eye", "Space|LH Face Wall 2", "LH Main Tile R|LH Slime Goop", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|",
            }, new[]
            {
                "ABCCBBDDDDDDDBBBBBE",
                "FGHHHHHHHHHHHHHHHIB",
                "BJKKKKKKKKKKKKKKKLB",
                "AJMKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKKNLB",
                "DJKKKKKKOKKKOKKKKLP",
                "DJKKKKKKKKKOKKKKKLP",
                "DJKKKKKKKKKKKKKKKLP",
                "DJKKKKKKKQKKKKKKKLP",
                "DJKKKKKKKKKKKKKKKLP",
                "DJKKKKKKKKKKKMKKKLP",
                "DJKKKKKKKKKKKKKKKLP",
                "BJKKKKKKKRKKKKKKKLB",
                "SJKKKKKKKKKKKKKKKLB",
                "EJKKKKKKKKKKOKKKKLC",
                "BJKKKOKKKKKKKKKKKTA",
                "BUVVVVVVVVVVVVVVVWA",
                "BABFBBPPPPPPPBBCCBB",
            }),
            new Piece("Room15", new[]
            {
                "|", "Space|LH Cracked Wall", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile U|LH Marble Wall", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile|LH Marble Wall",
                "LH Main Tile R|", "Space|LH Void Wall", "LH Main Tile L|LH Marble Wall", "LH Main Tile|LH Remains", "Space|LH Lit Candle Wall 1",
                "LH Hall Tile|", "LH Gem Tile|", "LH Main Tile R|LH Marble Wall", "LH Main Tile Bloody|", "Space|LH Unlit Candle Wall",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 1",
            }, new[]
            {
                "ABCBBCDDDDDDDCABCBC",
                "CEFFFFFFGFFFFFFFGHC",
                "CIJJJJJJJJJJJJKJJLM",
                "BNJKJJKJJJJOJJJJJLC",
                "PIJJJJJJJJJJJJKJJLM",
                "CIJJJJJKJKJKJJJJKLC",
                "QIJJKJJJJJJJJJJJJLQ",
                "QIJKJJJJJJKJKJJJJLQ",
                "QIJJJJJKJJJJJKJJJLQ",
                "QIJOJKJJJRJJJJJJJSQ",
                "QNJJJJJJJJJJJJJKJLQ",
                "QIJJKJJJJJJJKJJJJLQ",
                "QIJJJJJKJJJJJJJTJLQ",
                "CIJJJJJJJJKJJJJJJLC",
                "BIJJJJKJJJJJJKJKJLU",
                "BIJJJKJJJJKJJJJJJLU",
                "CIKJJJJJJJJJJJJJKLC",
                "PVWWWWWWWWWWWWWWWXC",
                "YCCCCCQQQQQQQCCCCCC",
            }),
            new Piece("Room16", new[]
            {
                "|", "Space|LH Main Wall", "Space|", "Space|LH Face Wall 2", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|",
                "Space|LH Lit Candle Wall 1", "Space|LH Cracked Wall", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|", "LH Main Tile R|",
                "Space|LH Void Wall", "LH Hole Tile|", "LH Hall Tile|", "LH Gem Tile|", "LH Main Tile|LH Remains", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "AAAAAABBBBBBBAAAAAA",
                "CDEEEEEEEEEEEEEEEFG",
                "HIJKJJJJJJJJJJJJJLA",
                "MIJJNJJJJJJNJJNJJLA",
                "AIJJJJJNJJJJJKJJJLA",
                "AIJJJJJJJJJJJJKJJLA",
                "OIJNJJJJJJJNJJJJJLO",
                "OIJJJNJJJJJJJJNJJLO",
                "OIJJJJJJJJJJJJJJJLO",
                "OIJJJJJJJPJJNJJJJLO",
                "OIJJJNJJJJJJJJJJJLO",
                "OIJNJJJJJJJJJJJNJLO",
                "OIJKJJJJNJJJJJJJKLO",
                "AIJJJJJJJJJNJJJJJLA",
                "HIJNJNKJNJJJJJJJJLA",
                "AIJJJJJJJJJJJJJKQLA",
                "AIJJJJJJJJJJNJJJJLA",
                "ARSSSSSSSSSSSSSSSTU",
                "AHAAAABBBBBBBAUAAMH",
            }),
            new Piece("Room17", new[]
            {
                "|", "Space|LH Unlit Candle Wall", "Space|LH Main Wall", "Space|LH Face Wall 1", "Space|", "Space|LH Vine Wall",
                "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Main Tile|LH Marble Colossus Eye", "Space|LH Void Wall", "LH Main Tile R|LH Remains",
                "Space|LH Lit Candle Wall 1", "LH Main Tile Bloody|", "LH Hall Tile|", "LH Main Tile|LH Remains", "LH Gem Tile|",
                "Space|LH Water Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile B|LH Remains", "LH Main Tile BR|",
            }, new[]
            {
                "ABBBCBDDDDDDDBBBBEB",
                "FGHHHHHHHHHHHHHHHIE",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKMKLN",
                "BJKKKKKKKKKKKKKKKOP",
                "BJKKKKKKKKKQKKKKKLB",
                "RJKKKKKKKKKKKKKKKLR",
                "RJKKKKKKKKKKKKKKKLR",
                "RJKKKKKKKSKKKKKKKLR",
                "RJKKKKKKKTKKKKKKKLR",
                "RJKKKQQQKKKKKKKKKLR",
                "RJKKKKKKKKKKKKKKKLR",
                "RJKKKKKKKKKKKKKKKLR",
                "BJKKKKKKKKKKKKKKKLB",
                "FJKKKKKKKKKKKKKKKLB",
                "UJKMKKKKQKKKKKKKKLE",
                "EJKKKKKKKKKKQKQKKLE",
                "CVWWWWWWWWWWXWWWWYB",
                "BEBNBBDDDDDDDBEBBBF",
            }),
            new Piece("Room18", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Water Wall", "LH Hall Tile|", "Space|LH Cracked Wall",
                "Space|LH Unlit Candle Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Main Tile Bloody|", "Space|", "LH Hole Tile UL|", "LH Hole Tile U|", "LH Hole Tile UR|",
                "LH Main Tile|LH Remains", "LH Hole Tile L|", "LH Hole Tile C|", "LH Hole Tile R|", "LH Gem Tile|", "LH Hole Tile BL|",
                "LH Hole Tile B|", "LH Hole Tile BR|", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Void Wall",
            }, new[]
            {
                "ABAACADDDDDDDAEFAFA",
                "AGHHHHHHHHHHHHHHHIA",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKMLA",
                "AJKKKKKKKKKKKKMKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "NJKOPQKKKKKRKOPQKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKSTUKKKVKKKSTUKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKWXYKKKKKKKWXYKLN",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "BZaaaaaaaaaaaaaaabA",
                "AAAAEADDDDDDDABAAAc",
            }),
            new Piece("Room19", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 2", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Cracked Wall",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|",
                "Space|LH Lit Candle Wall 2", "LH Main Tile Bloody|", "Space|LH Water Wall", "Space|", "LH Gem Tile|", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "ABACAADDDDDDDAAAAEE",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJMJJKN",
                "AIJJJJJJJJJJJJJJJKA",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJMMJJJMJJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJJJJJJJPJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "AIJJJMJJJJJJJJJJJKA",
                "CIJJJJJJJJJJJJJJJKC",
                "AIJJJJJJJJJJJJJJJKA",
                "EIMJMJJMJJJJJJJJJKE",
                "AQRRRRRRRRRRRRRRRSA",
                "EEAANADDDDDDDAAETAA",
            }),
            new Piece("Room20", new[]
            {
                "|", "Space|LH Cracked Wall", "Space|LH Vine Wall", "Space|LH Face Wall 2", "Space|LH Main Wall", "LH Hall Tile|",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Void Wall", "Space|LH Face Wall 1", "LH Main Tile L|",
                "LH Main Tile|", "LH Main Tile Bloody|", "LH Main Tile R|", "Space|", "LH Gem Tile|", "Space|LH Water Wall", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|",
            }, new[]
            {
                "ABCDDDEEEEEEEDADDDB",
                "DFGGGGGGGGGGGGGGGHI",
                "JKLLMLLLLLLLLLLLLNJ",
                "DKLMLLLLLLLLLLLLLNA",
                "DKLLLLLLLLLLLLLLLNJ",
                "DKLLLLLLLLLLLLLLLND",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLPLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "DKLLLLLLLLLMLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "BKLLLLLLLLLLLMLLLND",
                "QKLLLLLLLLLLLLMLLND",
                "DRSSSSSSSSSSSSSSSTD",
                "DDDDDDEEEEEEEDDDDDB",
            }),
            new Piece("Room21", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 2", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Cracked Wall",
                "Space|LH Vine Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile U|LH Remains", "LH Main Tile UR|", "LH Main Tile L|",
                "LH Main Tile|", "LH Main Tile R|", "Space|LH Face Wall 1", "Pure Evil|", "LH Main Tile Bloody|", "Space|", "LH Gem Tile|",
                "Space|LH Lit Candle Wall 2", "LH Main Tile|LH Remains", "Space|LH Lit Candle Wall 1", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|",
            }, new[]
            {
                "AAABAACCCCDCCAAAEFA",
                "EGHHHHHHHIHHHHHHHJE",
                "EKLLLLLLLLLLLLLLLMB",
                "EKLLLLLLLLLLLLLLLMN",
                "AKLOLLLLLLLLLLLLLMA",
                "AKLLPLLPOOOLLLLLLMA",
                "QKLLLLLLLLLLLLLLLMC",
                "QKLLLLLLLLLLLLLLLMC",
                "QKLLLLLLLLLLLOLLLMC",
                "QKLLLLLLLRLLOLLLLMC",
                "QKLLLLLPLLLLLLLLLMC",
                "QKLLLLLLLLLLLLLLLMC",
                "QKLLLOLLLLLLLLLLLMC",
                "AKLLLOOLLLLLLOLLLMA",
                "SKLLLLLLLLLLOOLTLMA",
                "AKLLLLLLLLLLLLLPLMA",
                "FKLLLLLLLLLLLLLLLMU",
                "AVWWWWWWWWWWWWWWWXS",
                "AAFAAAQQQQQQQAAAAAU",
            }),
            new Piece("Room22", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Face Wall 1",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|",
                "LH Main Tile R|", "Space|LH Face Wall 2", "LH Gem Tile|", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABABAACCCCCCCAADAAE",
                "DFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJKJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLM",
                "AIJJJKKJJJJJJJJJJLA",
                "CIJJJJJJJJJJJJJJJLC",
                "CIJJJJJJJJJJJJJJJLC",
                "CIJJJJJJJKJJJKJJJLC",
                "CIJJJJJJJNJJJJJJJLC",
                "CIKJJJJJJJJJJJJJJLC",
                "CIJJJJJJJJJJJJKJJLC",
                "CIJJJJJJJJJJJJJJJLC",
                "AIJJJKJJJJJJJJJJJLA",
                "AIJJJJJJJJJKJJJJJLA",
                "AIJJJJJKJJJJJJJJJLA",
                "EIJJJJJJKJJKJJJJJLA",
                "AOPPPPPPPPPPPPPPPQA",
                "AAAAAACCCCCCCAAARRA",
            }),
            new Piece("Room23", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 1", "Space|LH Main Wall", "Space|", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Cracked Wall", "LH Main Tile|LH Broken Pillar",
                "LH Hall Tile|", "LH Main Tile Bloody|", "LH Gem Tile|", "LH Main Tile|LH Halls Eye", "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 2",
            }, new[]
            {
                "ABCCCCDDDDDDDCCCCCC",
                "CEFFFFFFFFFFFFFFFGC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJB",
                "KHIIIIIIIIIIIIIIIJC",
                "CHIILIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIINIIIIIIIIIJM",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIIIIOIIIIIIIJM",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIIIIIIIIILIIJM",
                "CHIIINIIIPIIIIIIIJC",
                "QHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIINJC",
                "CHIIIIIIIIIIIIIIIJC",
                "RSTTTTTTTTTTTTTTTUC",
                "CQCCCCMMMMMMMCCKVCC",
            }),
            new Piece("Room24", new[]
            {
                "|", "Space|LH Cracked Wall", "Space|LH Main Wall", "Space|", "Space|LH Face Wall 2", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Lit Candle Wall 2", "Space|LH Vine Wall",
                "LH Hall Tile|", "LH Hall Tile Bloody|", "LH Gem Tile|", "Space|LH Lit Candle Wall 1", "LH Main Tile Bloody|", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|",
            }, new[]
            {
                "ABBBBBCCCCCCCBBBBDB",
                "BEFFFFFFFFFFFFFFFGB",
                "BHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJK",
                "LHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJB",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "NHIIIIIIIOIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "BHIIIIIIIIIIIIIIIJB",
                "PHQIIIIIIIIIIIIIIJK",
                "LHIIIIQIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJB",
                "BRSSSSSSSSSSSSSSSTL",
                "BLBBBBMMMMMMMBLLLBL",
            }),
            new Piece("Room25", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Vine Wall", "Space|LH Face Wall 2", "Space|LH Void Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Ice Tile|", "Space|",
                "LH Main Tile Bloody|", "LH Gem Tile|", "Space|LH Water Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
                "Space|LH Cracked Wall",
            }, new[]
            {
                "AAAAAABBBBBBBAACADA",
                "EFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJLLLLJJJJJKA",
                "AIJJJJJLLLLLLJJJJKA",
                "AIJJJJLLJLLLLLJJJKA",
                "MIJJJJLJJJJLLLLJJKB",
                "MINJJJJJJJJLLLLJJKB",
                "MIJJJJJJJJJJLLLLJKB",
                "MIJJJJJJJOJJLLLLJKB",
                "MIJJJJJJJJJJLLLJJKB",
                "MIJJJJJJJJJLLLJJJKB",
                "MIJJNJJJJJLLLLJJJKB",
                "AIJJJJJLJLLLLJJJJKA",
                "AINJJJJLLLLLLJJJJKD",
                "EIJJJJJJJLLJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "PQRRRRRRRRRRRRRRRSC",
                "AAADCAMMMMMMMATAAAA",
            }),
            new Piece("Room26", new[]
            {
                "|", "Space|LH Cracked Wall", "Space|LH Face Wall 2", "Space|LH Main Wall", "Space|", "Space|LH Face Wall 1",
                "Space|LH Lit Candle Wall 2", "Space|LH Lit Candle Wall 1", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile U|LH Remains",
                "LH Main Tile UR|", "LH Main Tile L|LH Slime Goop", "LH Main Tile|", "LH Main Tile R|", "LH Main Tile L|", "Space|LH Water Wall",
                "LH Main Tile|LH Remains", "Space|LH Void Wall", "LH Hall Tile|", "LH Main Tile Bloody|", "LH Gem Tile|",
                "LH Main Tile|LH Slime Goop", "Space|LH Vine Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
            }, new[]
            {
                "ABCACCDDDDDDDCCCEFG",
                "CHIIIIJIIIIIIIIIIKC",
                "CLMMMMMMMMMMMMMMMNC",
                "COMMMMMMMMMMMMMMMNC",
                "POMMMMMMQMMMMMMMMNR",
                "COMMMMMMMMMMMMMMMNC",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMMMMMMMMMTMMMNS",
                "SOMMMMMMMUMMMMMMMNS",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMTMMMMMMMMMVMNS",
                "COMMQMMMMMMMMMMMMNC",
                "COMMMMMMMMTMMMMMMNC",
                "COMMMMMMMMMMMMMMMNC",
                "COTTMMMMMVMMMMMMMNW",
                "RXYYYYYYYYYYYYYYYZA",
                "CCWCCCDDDDDDDCCCCCC",
            }),
            new Piece("Room27", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Void Wall", "Space|LH Trap Wall", "Space|LH Main Wall", "LH Hall Tile|",
                "Space|LH Cracked Wall", "Space|LH Face Wall 1", "LH Main Tile UL|", "LH Main Tile U|LH Wall Trap S", "LH Main Tile U|",
                "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Main Tile Bloody|", "Space|", "LH Gem Tile|",
                "LH Main Tile|LH Remains", "Space|LH Lit Candle Wall 1", "LH Main Tile BL|", "LH Main Tile B|LH Wall Trap N", "LH Main Tile B|",
                "LH Main Tile BR|", "Space|LH Unlit Candle Wall", "Space|LH Lit Candle Wall 2",
            }, new[]
            {
                "ABCDADEEEEEEEDFAGBD",
                "AHIJJJJJJJJJJJJJJKD",
                "DLMMMMMMMMMMMMMMMND",
                "DLOMMMMMMMMMMMMMMNF",
                "DLMMMMMMMMMMMMMMMND",
                "DLMMMMMMMMMMMMMMMND",
                "PLMMMMMMMMMMMMMMMNP",
                "PLMOMMMMMMMMMMMMMNP",
                "PLMMMMMMMMMMMMMMMNP",
                "PLMMMMMMMQMMMMMMMNP",
                "PLMMRMMMMMMMMMMMMNP",
                "PLMMMMMMMMMMMMMMMNP",
                "PLMMMMMMMMMMMMMMMNP",
                "DLMOMMMMMOMMMMMMMND",
                "FLMOMMMMMMMMMMMMMND",
                "SLMMMMMMMMMMMMMMMND",
                "DLOMMMMMOMMOMMOMMND",
                "DTUVVVVVVVVVVVVVVWS",
                "DXCDDDEEEEEEEDXFDYD",
            }),
            new Piece("Room28", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Vine Wall",
                "Space|LH Water Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile Bloody|", "LH Main Tile R|", "LH Ice Tile|", "Space|LH Unlit Candle Wall", "LH Ice Tile|LH Slime Goop", "LH Gem Tile|",
                "LH Hall Tile Bloody|", "LH Main Tile|LH Slime Goop", "Space|LH Lit Candle Wall 2", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|", "Space|", "Space|LH Face Wall 2",
            }, new[]
            {
                "AAABAACCCCCCCAADEAE",
                "FGHHHHHHHHHHHHHHHIE",
                "AJKKKKKKKKKKKKLKKMA",
                "AJKKKKKLNNKKKKKKKMA",
                "OJKKKKNNNNNNKKKKKMD",
                "AJKKKNNNNNNNNLKKKMA",
                "CJKKNNNNNKKNNNKKKMC",
                "CJLKNNNKKKKKNNLKKMC",
                "CJLNNNKKKKKKKPKKKMC",
                "CJKNNNNKKQKKKKKKKMC",
                "CJKKNNNNKKKKKKKKKMC",
                "CJKKNNNNNKKKKKKKKMR",
                "CJKKLNNNNNNKKNSKKMC",
                "AJKKKKNNNNNNNNKKKMA",
                "TJKKKKKNNNNNNKKKKMA",
                "FJKKKKKKKKNNKKKKKMA",
                "AJKKKKKKKKLKKKKKKMD",
                "AUVVVVVVVVVVVVVVVWE",
                "AAAADAXXXXXXXAYAAAE",
            }),
            new Piece("Room29", new[]
            {
                "|", "Space|LH Main Wall", "Space|", "Space|LH Cracked Wall", "Space|LH Void Wall", "Space|LH Lit Candle Wall 2",
                "Space|LH Vine Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Main Tile|LH Marble Wall", "LH Main Tile Bloody|", "Space|LH Unlit Candle Wall", "LH Hall Tile|",
                "LH Main Tile|LH Remains", "LH Gem Tile|", "LH Hall Tile Bloody|", "Space|LH Face Wall 2", "LH Main Tile BL|", "LH Main Tile B|",
                "LH Main Tile BR|",
            }, new[]
            {
                "AAAAAABBBBBBBACDCEF",
                "CGHHHHHHHHHHHHHHHIA",
                "AJKKKKKKKKKKKKKKKLF",
                "AJKKKMKKKKKKKMNKKLO",
                "AJKKMKKKKKKKKKMKKLC",
                "AJKMKKKKKKKKKKKMKLA",
                "PJKKKKKKKKKKKKKKKLP",
                "PJKKKKKKKKKKKKKKKLP",
                "PJKKKKKNKKKNNKKKKLP",
                "PJKKKKKQKRKNKKKKKLP",
                "PJKKKKKKKKKKKNKKKLP",
                "PJKKKKKKKKKKKKKKKLP",
                "PJKKKKKKKKKKKKKNKLS",
                "AJKMKKKKKKKKKKKMKLA",
                "AJKKMKKKKKKKKKMKKLO",
                "AJKKKMKKKKKKKMKKKLT",
                "AJKKKKKKKKKKKKKKKLA",
                "CUVVVVVVVVVVVVVVVWA",
                "ACTAAABBBBBBBAAAAAC",
            }),
            new Piece("Room30", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 1", "LH Hall Tile|", "Space|LH Unlit Candle Wall", "Space|LH Face Wall 2",
                "Space|LH Cracked Wall", "Space|LH Vine Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|",
                "Space|LH Lit Candle Wall 2", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Hole Tile|", "LH Main Tile Bloody|",
                "LH Main Tile|LH Remains", "Space|", "LH Gem Tile|", "LH Main Tile Bloody|LH Remains", "Space|LH Void Wall", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Water Wall",
            }, new[]
            {
                "AAAABACCCCCCCAADEFG",
                "GHIIIIIIIIIIIIIIIJG",
                "KLMMMMMMMMMMMMMMMNG",
                "ALMMMMMMOMMMMMMMMNF",
                "ALMMPMMMMMMMMMOMMNF",
                "ALMMMPMMMMMMMMQMMNA",
                "RLMOMMMMOMMMOMMMMNR",
                "RLMMMMMMMMMMMMMMMNR",
                "RLMMMMMMMMMMMMMMMNR",
                "RLMMMMMMMSMMMMMMMNR",
                "RLMOMMMMMMMMMMOMMNR",
                "RLMMMMMMMMMMMPMMMNR",
                "RLMMMMOMMQMMOMMMMNR",
                "ALMMMMMMMMMMMMMMMNA",
                "GLMMTMMMMMOMMOMMMND",
                "DLMOMMMMMMMMMMMMMNB",
                "GLMMMMMMMMMMMMMMMNG",
                "UVWWWWWWWWWWWWWWWXA",
                "DFEAFACCCCCCCAAAYAA",
            }),
            new Piece("Room31", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Lit Candle Wall 1", "Space|", "Space|LH Void Wall", "Space|LH Vine Wall",
                "Space|LH Face Wall 2", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile Bloody|", "LH Main Tile|LH Grenade Trap Homing", "LH Main Tile R|", "LH Main Tile L|LH Remains", "LH Hall Tile|",
                "LH Gem Tile|", "LH Main Tile|LH Remains", "LH Main Tile|LH Broken Pillar", "Space|LH Lit Candle Wall 2", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Cracked Wall", "Space|LH Face Wall 1", "Space|LH Water Wall",
            }, new[]
            {
                "AAABAACCCCCCCADAAAE",
                "FGHHHHHHHHHHHHHHHIA",
                "AJKKKKKLKKKKKKKKMNA",
                "AJKKKKKKKKKKKKKKKNA",
                "AJKKKKKKKKKKKKKKKNA",
                "AOKKKKKKKKKKKKKKKNA",
                "PJKKKKKKKKKKKKKKKNP",
                "PJKKKKKKKKLKKKKKKNP",
                "PJKLKKKKKKKKKKKLKNP",
                "PJKKKKKKKQKKKKKKKNP",
                "PJKKKKKKKKKKKKKKKNP",
                "PJKKKKKKKKKLKKKKKNP",
                "PJKKKKKKKKKKKKKKKNP",
                "AJKKKKKKKKKKKKKKKNA",
                "AJKKKKKKKKKKRKKKSNT",
                "AJKKKKKKKKKKKKKKKNA",
                "AJMKKKKKKKKKKKKKLNE",
                "AUVVVVVVVVVVVVVVVWA",
                "AXAYAAPPPPPPPAAZAAA",
            }),
            new Piece("Room32", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Cracked Wall", "Space|", "Space|LH Void Wall", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Trap Wall", "LH Main Tile L|LH Wall Trap E", "LH Main Tile|", "LH Main Tile R|",
                "LH Main Tile L|", "Space|LH Face Wall 1", "LH Main Tile Bloody|", "LH Hall Tile|", "LH Gem Tile|", "LH Main Tile|LH Broken Pillar",
                "LH Main Tile R|LH Wall Trap W", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABCAAADDDDDDDAEBBAA",
                "BFGGGGGGGGGGGGGGGHB",
                "IJKKKKKKKKKKKKKKKLA",
                "AMKKKKKKKKKKKKKKKLN",
                "CMKKKKKKKKKKKKKKKLA",
                "AMOKKKKKKKKKKKKKKLA",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKOKKKKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKKKKQKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "AMKKKKKKKKKKOKKKKLA",
                "AMKKKKKKKKKKKKKKKLB",
                "AMKKKKKKRKKKKKKKKLA",
                "AMKKKKKKKKKKKKKKKSI",
                "ATUUUUUUUUUUUUUUUVA",
                "AAWABAPPPPPPPAACCAA",
            }),
            new Piece("Room33", new[]
            {
                "|", "Space|LH Main Wall", "Space|", "Space|LH Face Wall 2", "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "Space|LH Vine Wall", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Lit Candle Wall 1",
                "LH Main Tile Bloody|", "Space|LH Unlit Candle Wall", "LH Hall Tile|", "LH Main Tile|LH Slime Goop", "LH Main Tile|LH Remains",
                "LH Gem Tile|", "Space|LH Face Wall 1", "Space|LH Void Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
                "Space|LH Water Wall",
            }, new[]
            {
                "AAAAAABBBBBBBACAAAA",
                "DEFFFFFFFFFFFFFFFGD",
                "HIJJJJJJJJJJJJJJJKL",
                "AIJJJJJMJJJJJJJJMKA",
                "NIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "OIPJJJJJJJJJQJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "OIJJJJJJPJJJJJJJJKO",
                "OIJJJJJJJRJJPJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "AIJJJJJJJJJJJJJJJKA",
                "DIJJJJJJJJJJJJJJJKS",
                "AIJJJJJJJJJJJJJJJKL",
                "SIJJJJJJJJJJJJJJJKT",
                "AUVVVVVVVVVVVVVVVWX",
                "DAAAAABBBBBBBAAADAH",
            }),
            new Piece("Room34", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 1", "Space|LH Cracked Wall", "Space|LH Vine Wall", "Space|", "Space|LH Trap Wall",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile U|LH Wall Trap S", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Main Tile Bloody|", "LH Hall Tile|", "LH Main Tile|LH Broken Pillar", "LH Gem Tile|",
                "LH Main Tile L|LH Wall Trap E", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 2",
            }, new[]
            {
                "AABCDAEEEEEEEAADFAA",
                "AGHHHHHHHHHHHHHHIJA",
                "DKLLLLLLLLLLLLLLLMA",
                "DKLLNLLLLLLLLLLLLMA",
                "AKLLLLLLLLLLLNLLLMA",
                "AKLLLLLLNLLLLLLLLMA",
                "EKLLLLLNLLLNLLLLLMO",
                "EKLLNLLLLNLPLLLLLMO",
                "EKLLLLLLLLLLLLLLLMO",
                "EKLNLLLLLQLLLLLLLMO",
                "EKLLLLLLLNLLLLLLLMO",
                "EKLLLLLLLNLLLLLLLMO",
                "EKLLLLLLLLLLLLLLLMO",
                "AKLLLLLLLLLLLLLLLMA",
                "BKLLLLLLLLLNLLLLLMC",
                "AKLPLLLLLLLLLLLLLMA",
                "FRLLLLLLLLLLLLLLLMA",
                "DSTTTTTTTTTTTTTTTUA",
                "VABAAAOOOOOOOAAAAAA",
            }),
            new Piece("Room35", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Vine Wall", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "Pure Evil|", "LH Main Tile|LH Remains", "LH Main Tile R|",
                "LH Main Tile Bloody|", "LH Hall Tile Bloody|", "LH Gem Tile|", "Pure Evil|LH Remains", "Space|LH Face Wall 2", "LH Main Tile BL|",
                "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 1", "Space|", "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "AAABAACCCCCCCADABAA",
                "AEFFFFFFFFFFFFFFFGA",
                "AHIIIIIJIIIIIIKIILA",
                "BHIIJIIIIIIIIIJIILA",
                "BHMIIIIIJIIJIIIIMLA",
                "AHIJIIIIIIIIMIIIILA",
                "CHIIIJIIIIIIIJIIMLC",
                "CHIJMIIIIIJIIIIIJLN",
                "CHIIIIIJIIIIIIIIILC",
                "CHIIJIIIIOIIIIIIILC",
                "CHKIIIIIIIIIIJIIILC",
                "CHJIIJIIIIIIIIIJILC",
                "CHIIIIIIIPIIIIIIILC",
                "AHIIIIJIIIIIIIJIILA",
                "AHIIJIIIIMJIIIIIILQ",
                "AHJIIIIIIIIMIIIJILA",
                "AHIIIIIJIIIIJIIIILD",
                "ARSSSSSSSSSSSSSSSTD",
                "AAUQQAVVVVVVVAQAAQW",
            }),
            new Piece("Room36", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 1",
                "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Unlit Candle Wall", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "LH Ice Tile|", "Space|", "LH Hall Tile Bloody|", "LH Main Tile Bloody|", "LH Gem Tile|", "Space|LH Face Wall 2",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Void Wall", "Space|LH Lit Candle Wall 2",
            }, new[]
            {
                "AABAAACCCCCCCAADAAD",
                "EFGGGGGGGGGGGGGGGHI",
                "AJKKKKKKKKKKKKKKKLB",
                "DJKKKKKKKKKKKKMMKLA",
                "AJKKKKKKKKKKKMMMKLA",
                "AJKKKKKKKKKKKMMMKLA",
                "CJKKKKKKKKKKMMMMKLN",
                "OJKKKPKKPKKKMMMMKLN",
                "CJKKPKKKKKKKMMMKKLN",
                "CJKKKKKKKQKKKMMKKLN",
                "CJKKKKKKKKKKMMMKKLN",
                "CJKKKKPKKKKKMMMKKLN",
                "CJKKKKKKKKKKMMMKKLN",
                "AJKKKKKKKKKMMMKKKLA",
                "AJKKKKKKKKMMMKKKKLR",
                "DJKKKKKKKMMMKKKKKLA",
                "RJKKKKKKKKKKKKKKKLA",
                "ASTTTTTTTTTTTTTTTUA",
                "VIWBAANNNNNNNAAABBA",
            }),
            new Piece("Room37", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Cracked Wall", "Space|", "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1", "Space|LH Water Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|",
                "LH Main Tile|", "LH Main Tile R|", "LH Ice Tile|", "Space|LH Void Wall", "LH Main Tile Bloody|", "LH Hall Tile|", "LH Gem Tile|",
                "LH Ice Tile|LH Remains", "LH Main Tile|LH Remains", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|",
                "Space|LH Face Wall 2",
            }, new[]
            {
                "ABACAADDDDDDDAAAEFG",
                "AHIIIIIIIIIIIIIIIJA",
                "BKLLLLLLLLLLLLLLLMA",
                "EKLLNLLLLLLLLLNLLMO",
                "GKLNNNLLLLLLLNNNLMC",
                "AKLLNLLLLLPLLLNPLMA",
                "QKLLLLLLLNLLLLLLLMQ",
                "QKLLLLLLNNNLLLLLLMQ",
                "QKLLLLLNLNLNLLLLLMQ",
                "QKLLLLNNNRNNSLPLLMQ",
                "QKLLPLLNLNLNLLLLLMQ",
                "QKLLLLLPNNNLLLLLLMQ",
                "QKLLLLLLLNLLLLLLLMQ",
                "AKLLNLLLLLLLLLNLLMA",
                "AKLNNNLLLLLLLNNNLMB",
                "AKLLNLLLLLPLLTNLLMO",
                "AKLLLLLLLPLLLPLLLMC",
                "EUVVVVVVVVVVVVVVVWC",
                "GABXAADDDDDDDAGBCOA",
            }),
            new Piece("Room38", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Vine Wall", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile UR|", "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 2", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1", "LH Main Tile Bloody|", "LH Main Tile|LH Remains", "LH Main Tile|LH Halls Colossus Pillar",
                "LH Gem Tile|", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Water Wall",
            }, new[]
            {
                "AAAAAABBBBCBBADAAAA",
                "AEFFFFFFFFFFFFFFFGH",
                "IJKKKKKKKKKKKKKKKLM",
                "AJKKKKKKKKKKKKKKKLH",
                "AJKKKKKKKKKKKKKKKLD",
                "AJKKKKKKKKKKKKKKKLA",
                "CJKKKKKKKKKKNKKKKLB",
                "BJKKKKKKKKKOONKKKLB",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKPKKKKKQKKKKKPKLB",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKNKKKKLB",
                "AJKKKKKKKKKKKKKNKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "IJKKKKKKKKKKKKNKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "HRSSSSSSSSSSSSSSSTA",
                "MAADAABBBBBBBAUADDA",
            }),
            new Piece("Room39", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Lit Candle Wall 1", "Space|", "Space|LH Vine Wall", "LH Main Tile UL|", "LH Main Tile U|",
                "LH Main Tile U|LH Remains", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "Space|LH Face Wall 2",
                "LH Main Tile Bloody|", "LH Hall Tile|", "LH Gem Tile|", "LH Main Tile|LH Remains", "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Cracked Wall",
            }, new[]
            {
                "ABAAAACCCCCCCAADAAA",
                "AEFFFFFFFFFFFFFFGHA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJMMJJJJJMMMJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "NIJMJJJJJJJJJJMJJKN",
                "NIJJJJJJJJJJMJJJJKN",
                "NIJJJMJJJMJJJJJJJKN",
                "NIMJJJJJJOJJJJJJMKN",
                "NIJJJJJJJJJJJJJJJKN",
                "NIJMJJJJJJMJJJJJPKN",
                "NIJJJJJJJJJJJJJJJKN",
                "AIJJJJJJJJJPJJJJJKA",
                "AIJJJJJJJJJJJJJJJKQ",
                "LIJMJJJJJJJJJJJJJKA",
                "RIJMJMJJJJJJJJJJJKA",
                "ASTTTTTTTTTTTTTTTUV",
                "AAVAAACCCCCCCAADVRB",
            }),
            new Piece("Room40", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Unlit Candle Wall", "Space|LH Main Wall", "Space|", "Space|LH Water Wall",
                "Space|LH Cracked Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile R|", "Space|LH Face Wall 2", "LH Hall Tile|", "LH Main Tile Bloody|", "LH Gem Tile|",
                "LH Main Tile|LH Marble Colossus Eye", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Lit Candle Wall 1",
                "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABCCCCDDDDDDDCCEFCC",
                "CGHHHHHHHHHHHHHHHIC",
                "CJKKKKKKKKKKKKKKKLC",
                "MJKKKKKKKKKKKKKKKLF",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "DJKKKKKKKKKKKKKKKLN",
                "DJKKKKKKKKKKKKKKKLN",
                "DJKKKKKKKKKKKOKKKLN",
                "DJKKKKKKKPKKKKKKKLN",
                "DJKKKKKKKKKKKKKKKLN",
                "DJKKKKKKKKKKKOKKKLN",
                "DJKKKKKOKKKKKKKKKLN",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "FJKKKKKKKKKKKKKKKLA",
                "CJKKKKKKKKKKKKKKQLC",
                "CRSSSSSSSSSSSSSSSTC",
                "AUCCCCNNNNNVNCCCCCC",
            }),
            new Piece("Room41", new[]
            {
                "|", "Space|LH Lit Candle Wall 1", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|LH Face Wall 1", "LH Hall Tile|",
                "Space|LH Water Wall", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|",
                "LH Main Tile Bloody|", "LH Main Tile R|", "LH Main Tile|LH Marble Wall", "Space|LH Cracked Wall", "Space|", "LH Gem Tile|",
                "LH Main Tile Bloody|LH Marble Wall", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "LH Hall Tile Bloody|",
                "Space|LH Void Wall",
            }, new[]
            {
                "ABCCDCEEEEEEECCCCCF",
                "CGHHHHHHHHHHHHHHHIB",
                "CJKKKKKKKKKLKKKKLMC",
                "CJKKKKNNNNNNNKKKKMC",
                "CJKKKKKKKKKLKKKLKMO",
                "CJKKKLKKKKKKKKKKKMC",
                "EJKNKKKKKKKKKKKNKMP",
                "EJKNKKKKKKKKKLLNKMP",
                "EJKNKLKKKKKKKKKNKMP",
                "EJKNKKKKKQKKKKKRKMP",
                "EJKNKKKKKKKKKKKNKMP",
                "EJKNKKKKKKKKKKKNKMP",
                "EJKNKKKKLKKKKKKNKMP",
                "CJKKKKKLKKKKKKKKKMC",
                "CJKKKKKKKKKKKLKKKMB",
                "CJKKKKNNNNNNNKKKKMO",
                "OJKKKKKKKKKKKKKKKMC",
                "DSTTTTTTTTTTTTTTTUC",
                "CCCCCCEEEEVEVCBCWCC",
            }),
            new Piece("Room42", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Lit Candle Wall 1", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile UR|", "Space|LH Face Wall 1", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile Bloody|",
                "LH Main Tile|LH Broken Pillar", "LH Main Tile R|", "Space|LH Vine Wall", "Space|LH Water Wall", "Space|LH Face Wall 2",
                "LH Main Tile|LH Remains", "Space|", "LH Main Tile|LH Halls Colossus Pillar", "LH Gem Tile|", "Space|LH Void Wall",
                "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Lit Candle Wall 2",
            }, new[]
            {
                "AAABAACCCCCCCADABAA",
                "AEFFFFFFFFFFFFFFFGA",
                "HIJKJJLJJKJJJJJJJMA",
                "AIJJJJJJJKJJJJJJJMN",
                "OIJJKJJJKJJJJJJKJMP",
                "AIJJJJJJQJJJJJJJJMA",
                "CIJJJJJJJJJJJJJJJMR",
                "CIJJJJJJJJJJJJJJJMR",
                "CIJJJJJJJJJJJJJJJMR",
                "CIJSJJJJJTJJJJJSJMR",
                "CIJJJJJJJJJJJJJJJMR",
                "CIJJJJJJJJJJJJJJJMR",
                "CILJJJJJJJJJJJJJJMR",
                "AIJJJJJJJJJJJJJJJMA",
                "AIJJJJJJJJJJJJJJJMA",
                "AIJJJJJJJJJJJJJJJMA",
                "UIKJJJJJJJJJJJJJJMA",
                "AVWWWWWWWWWWWWWWWXA",
                "AAAYDACCCCCCCAAUAAN",
            }),
            new Piece("Room43", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Trap Wall", "Space|LH Lit Candle Wall 2", "LH Hall Tile|", "Space|LH Vine Wall",
                "Space|LH Unlit Candle Wall", "LH Main Tile UL|", "LH Main Tile U|LH Wall Trap S", "LH Main Tile U|", "LH Main Tile UR|",
                "Space|LH Cracked Wall", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|", "LH Main Tile Bloody|",
                "LH Main Tile|LH Broken Pillar", "LH Main Tile|LH Remains", "Space|", "LH Gem Tile|", "LH Main Tile BL|",
                "LH Main Tile B|LH Wall Trap N", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Face Wall 1",
            }, new[]
            {
                "AABACADDDDDDDAAAEFA",
                "EGHIIIIIIIIIIIIIIJK",
                "ALMMMMMMMMMMMMMMMNA",
                "ALMMMMMMMMMMMMMMONE",
                "ALMMMMMMMMMMMMMMMNK",
                "ALMMOMMMMPMQMMMMMNA",
                "RLMMMMMMMMMMMMMMMNR",
                "RLMMMMMMMMMMMMMMMNR",
                "RLOQMMMMMMMMMMMMMNR",
                "RLMMMMMMMSMMMMMMMNR",
                "RLMMMMMMMMMMMMMMMNR",
                "RLMMMMMMMMMMMMOMMNR",
                "RLMMMMMMMMMOMMMMMNR",
                "ALMMMMMMPMMMMMMMMNA",
                "ELMMMMMMMMMMMMMMMNA",
                "ALMMMMMMMMMMMMMMMNA",
                "ALMMMMMMMMMMQMMMMNA",
                "ETUVVVVVVVVVVVVVVWA",
                "CXBAAADDDDDDDAAAAAE",
            }),
            new Piece("Room44", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Lit Candle Wall 2", "LH Main Tile UL|",
                "LH Main Tile U|", "LH Main Tile U|LH Remains", "LH Main Tile UR|", "LH Main Tile L|", "LH Main Tile|", "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1", "LH Main Tile|LH Marble Wall", "LH Main Tile Bloody|", "Space|", "LH Main Tile|LH Remains",
                "LH Gem Tile|", "Space|LH Face Wall 1", "LH Main Tile BL|", "LH Main Tile B|", "LH Main Tile BR|", "Space|LH Vine Wall",
                "Space|LH Void Wall",
            }, new[]
            {
                "AABAAACCCCCCCABADBA",
                "AEFFGFFFFFFFFFFFFHA",
                "BIJJJJJJJJJJJJJJJKA",
                "LIJJJJMMMMMMMJJJJKB",
                "BIJNJJJJJJJJJJJJJKD",
                "AIJJJJJJJJJJJJJJJKA",
                "OIJMJJJJJJJJJJJMJKO",
                "OIJMJJJJJNJJJPJMJKO",
                "OIJMJJJJJJJJJJJMNKO",
                "OIJMJJJJJQJJJJJMJKO",
                "OIJMJJJJJJJJJJJMJKO",
                "OIJMJJJJJJJNJJJMJKO",
                "OIJMJJJJJJNJJJJMJKO",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJMMJJJJMJJJJKR",
                "AIJJJJJJJJJJJJJJJKL",
                "RSTTTTTTTTTTTTTTTUB",
                "AAAVDACCCCCCCAAWAAA",
            }),
        };

        public static readonly Piece[] HallsNS =
        {
            new Piece("HallNS1", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Unlit Candle Wall", "Space|LH Water Wall", "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
            }, new[]
            {
                "ABBBBBBBA", "ABBBBBBBA", "CBBBBBBBD", "ABBBBBBBA", "EBBBBBBBF", "FBBBBBBBA", "CBBBBBBBA",
            }),
            new Piece("HallNS2", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Face Wall 1", "Space|LH Cracked Wall", "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
            }, new[]
            {
                "ABBBBBBBA", "CBBBBBBBD", "ABBBBBBBA", "DBBBBBBBE", "ABBBBBBBF", "DBBBBBBBD", "ABBBBBBBA",
            }),
            new Piece("HallNS3", new[]
            {
                "|", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Void Wall", "Space|LH Main Wall", "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBD", "EBBBBBBBD", "DBBBBBBBD", "DBBBBBBBD", "DBBBBBBBD", "DBBBBBBBD",
            }),
            new Piece("HallNS4", new[]
            {
                "|", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Main Wall", "LH Hall Tile Bloody|", "Space|LH Water Wall",
                "Space|LH Void Wall", "Space|LH Face Wall 2", "Space|LH Vine Wall", "Space|LH Face Wall 1",
            }, new[]
            {
                "ABBBBBBBC", "CDBBDBBBE", "FBBDBBBBG", "HBBBBBBBH", "CBBBBBBBC", "IDBBBBBBC", "CBBBBBBBC",
            }),
            new Piece("HallNS5", new[]
            {
                "|", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Lit Candle Wall 1", "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBBBBC", "CBBBBBBBA", "DBBBBBBBC", "CBBBBBBBC", "ABBBBBBBE", "EBBBBBBBC", "CBBBBBBBE",
            }),
            new Piece("HallNS6", new[]
            {
                "|", "Space|LH Void Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Face Wall 1", "Space|LH Main Wall",
                "Space|LH Cracked Wall", "Space|LH Unlit Candle Wall", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "ABCBBCBBD", "EBBBBBBBE", "FBBBBBBBG", "EBBBBBBBE", "EBBBBBBBE", "HBCBBBCBE", "EBBBBBBBE",
            }),
            new Piece("HallNS7", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 2",
                "Space|LH Cracked Wall", "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABBBBBCBD", "ABBBBBBCE", "FBBBBBBBA", "ECBBBBBBE", "ABBBCBBBA", "ABBBBBBBG", "ABBBBBBBA",
            }),
            new Piece("HallNS8", new[]
            {
                "|", "Space|LH Vine Wall", "LH Hall Tile Bloody|", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2", "Space|LH Water Wall", "Space|LH Void Wall", "Space|LH Face Wall 1",
            }, new[]
            {
                "ABCCCCCCD", "ECCCCCCCF", "DCCCCCCCD", "DCCCCCCBD", "DCCCCCCCD", "DCCCCCCCG", "HCCCCCCCI",
            }),
            new Piece("HallNS9", new[]
            {
                "|", "Space|LH Face Wall 2", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBEBC", "CBBBBBBBC", "CBBBBBBBC", "CBBBBBBBD", "CBBEBBBBC", "CBBBBBBBC",
            }),
            new Piece("HallNS10", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Face Wall 2", "LH Hall Tile Bloody|",
                "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBBBBC", "ABBBBBBBA", "DBEBBBBBA", "ABBBBBEBA", "FBBBBBBBA", "DBBBBBBBA", "CBBBBBBBA",
            }),
            new Piece("HallNS11", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Face Wall 2", "Space|LH Water Wall",
                "Space|LH Lit Candle Wall 1", "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBCBBA", "DBBCBBBBA", "ABBBBBBBA", "ABBBCBBBA", "EBBBBBCBA", "DBBBBBBBF", "GBBBBBBBA",
            }),
            new Piece("HallNS12", new[]
            {
                "|", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Unlit Candle Wall", "Space|LH Cracked Wall",
            }, new[]
            {
                "ABBBBBBBC", "ABBBBBBBA", "CBBBBBBBC", "DBBBBBBBC", "CBBBBBBBE", "CBBBBBBBA", "CBBBBBBBC",
            }),
            new Piece("HallNS13", new[]
            {
                "|", "Space|LH Face Wall 2", "LH Hall Tile|", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|LH Cracked Wall",
                "Space|LH Void Wall", "LH Hall Tile Bloody|", "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBD", "DBBBBBBBC", "DBBBBBBBE", "DBBBBBBBE", "DBBBBBBBF", "DBGBBBBBH",
            }),
            new Piece("HallNS14", new[]
            {
                "|", "Space|LH Face Wall 2", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Water Wall", "Space|LH Main Wall",
                "Space|LH Cracked Wall", "Space|LH Face Wall 1",
            }, new[]
            {
                "ABBBBBBCD", "EBBBBBBBE", "DBBBBBBBE", "FBBBBBBBD", "EBBBBBBBE", "EBBBBBBBG", "EBBBBBBBE",
            }),
            new Piece("HallNS15", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Unlit Candle Wall", "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 2",
                "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABBBBBBBA", "ABBBBBBBC", "DBBBBBBBE", "DBBBBBBBC", "ABBBFBBFD", "ABBBBBFBA", "CBBBBBBBA",
            }),
            new Piece("HallNS16", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Lit Candle Wall 1", "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2", "Space|LH Vine Wall",
            }, new[]
            {
                "ABBCBBBBD", "ABBBBBBCA", "ABBBBBBBE", "ABBBBBBBF", "ABBBBBBBF", "ABBBBBBBG", "ABBBBBBBA",
            }),
            new Piece("HallNS17", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Unlit Candle Wall", "Space|LH Vine Wall", "Space|LH Cracked Wall",
                "LH Hall Tile Bloody|", "Space|LH Water Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBD", "EBBBBBBBA", "ABBBBBFBA", "ABBBBBBBG", "EBBBBBBBA", "ABBBBBBBA",
            }),
            new Piece("HallNS18", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "LH Hall Tile Bloody|", "Space|LH Face Wall 2",
                "Space|LH Vine Wall", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "ABBBBBBBA", "CBBDBBBBA", "ABBBBBBBA", "CBBBBBBBE", "ABBBBBBBF", "ABBBBBBBG", "ABBBBBBBA",
            }),
            new Piece("HallNS19", new[]
            {
                "|", "Space|LH Void Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Main Wall", "Space|LH Water Wall",
            }, new[]
            {
                "ABBBBCBBD", "EBBBBBBBD", "DBBBBBBBD", "DBBBBBBBD", "DBBBBBBBD", "ABBBBBBBD", "DBBBBBBBD",
            }),
            new Piece("HallNS20", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Void Wall", "Space|LH Lit Candle Wall 1", "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
            }, new[]
            {
                "ABBBBBBBA", "CBBBBBBBA", "ABBBBBBBA", "DBBBBBBBC", "EBBBBBBBA", "ABBBBBBBA", "FBBBBBBBA",
            }),
            new Piece("HallNS21", new[]
            {
                "|", "Space|LH Vine Wall", "LH Hall Tile|", "Space|LH Void Wall", "Space|LH Main Wall", "Space|LH Cracked Wall",
                "Space|LH Water Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBD", "DBBBBBBBD", "DBBBBBBBD", "DBBBBBBBE", "DBBBBBBBD", "FBBBBBBBD",
            }),
            new Piece("HallNS22", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Vine Wall", "Space|LH Cracked Wall", "Space|LH Water Wall",
                "Space|LH Face Wall 1",
            }, new[]
            {
                "ABBBBBBBA", "ABBBBBBBC", "ABBBBBBBA", "ABBBBBBBA", "DBBBBBBBA", "EBBBBBBBA", "CBBBBBBBF",
            }),
            new Piece("HallNS23", new[]
            {
                "|", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Unlit Candle Wall", "Space|LH Main Wall", "Space|LH Face Wall 1",
                "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBD", "EBBBBBBBD", "FBBBBBBBA", "ABBBBBBBD", "DBBBBBBBF", "DBBBBBBBD",
            }),
            new Piece("HallNS24", new[]
            {
                "|", "Space|LH Unlit Candle Wall", "LH Hall Tile|", "Space|LH Main Wall", "LH Hall Tile Bloody|", "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBBBBC", "CBBDBBBBC", "CBBBBBBBC", "EBBBBBBBC", "CBBBBBBBF", "CBBBBBBBE", "FBDBDBBBC",
            }),
            new Piece("HallNS25", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile Bloody|", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Vine Wall",
                "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABCCCCCCA", "DCCCCCCCA", "ECCCCCCCA", "ECCCCCCCA", "DCCCCCCBE", "ACCCCCCCA", "ACCCCCCCF",
            }),
            new Piece("HallNS26", new[]
            {
                "|", "Space|LH Void Wall", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBC", "EBBBBBBBE", "FBBBBBBBC", "FBBBBBBBC", "CBBBBBBBG", "CBBBBBBBD",
            }),
            new Piece("HallNS27", new[]
            {
                "|", "Space|LH Void Wall", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Face Wall 1",
                "Space|LH Vine Wall", "LH Hall Tile Bloody|", "Space|LH Water Wall", "Space|LH Face Wall 2",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBC", "EBBBBBBBD", "FGBBBBBBC", "DBBBBBBBH", "CBBBBBBBC", "IBBBBBBBC",
            }),
            new Piece("HallNS28", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Face Wall 2", "Space|LH Unlit Candle Wall", "Space|LH Lit Candle Wall 2",
                "LH Hall Tile Bloody|", "Space|LH Cracked Wall", "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBBBBBBBE", "ABBBBBBBA", "ABBBBBBBA", "AFBBBBBBA", "GBBBBBBBH", "ABBBBBBBH",
            }),
            new Piece("HallNS29", new[]
            {
                "|", "Space|LH Unlit Candle Wall", "LH Hall Tile|", "Space|LH Water Wall", "Space|LH Vine Wall", "LH Hall Tile Bloody|",
                "Space|LH Main Wall", "Space|LH Cracked Wall",
            }, new[]
            {
                "ABBBBBBBC", "DBEBBBBEF", "FBBBBBBBF", "FBBBBBBBF", "FBBBBBBBF", "FBBBBBBBF", "GBBBBBBBF",
            }),
            new Piece("HallNS30", new[]
            {
                "|", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Main Wall", "Space|LH Water Wall", "Space|LH Lit Candle Wall 1",
                "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABBBBBBBC", "CBBBBBBBC", "CBBBBBBBA", "DBBBBBBBE", "CBBBBBBFE", "CBBBBBBBC", "CBBFBBBBC",
            }),
            new Piece("HallNS31", new[]
            {
                "|", "Space|LH Void Wall", "LH Hall Tile|", "Space|LH Main Wall", "LH Hall Tile Bloody|", "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall", "Space|LH Vine Wall",
            }, new[]
            {
                "ABBBBBBBC", "CBBBDDBBC", "CBBDBBBBC", "CBBBBDBBE", "CBBBBBBBC", "CDBBBBBBF", "CBBDBBBBG",
            }),
        };

        public static readonly Piece[] HallsWE =
        {
            new Piece("HallWE1", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Water Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Lit Candle Wall 1",
                "Space|LH Face Wall 1",
            }, new[]
            {
                "ABACAAA", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "BAEAAFA",
            }),
            new Piece("HallWE2", new[]
            {
                "|", "Space|LH Unlit Candle Wall", "Space|LH Main Wall", "Space|LH Lit Candle Wall 2", "LH Hall Tile|", "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
            }, new[]
            {
                "ABBBCCB", "DEDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "BCBBBCF",
            }),
            new Piece("HallWE3", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile Bloody|", "LH Hall Tile|",
            }, new[]
            {
                "ABBABAA", "CDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "AAAABAA",
            }),
            new Piece("HallWE4", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "Space|LH Unlit Candle Wall", "LH Hall Tile|", "Space|LH Cracked Wall",
            }, new[]
            {
                "AAAABCA", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "ABAEAAA",
            }),
            new Piece("HallWE5", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|LH Lit Candle Wall 1", "Space|LH Face Wall 1", "LH Hall Tile|",
                "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABBCBDB", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEFEEE", "EEFEEEE", "BDABBBB",
            }),
            new Piece("HallWE6", new[]
            {
                "|", "Space|LH Lit Candle Wall 2", "Space|LH Face Wall 2", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Vine Wall",
                "LH Hall Tile|", "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABCCCDE", "FFFFFFF", "FFFFFFF", "FFFFFFF", "FFFFGFF", "FFGFFFF", "FFFFFFF", "FFFFFFF", "CECDCEC",
            }),
            new Piece("HallWE7", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 1", "Space|LH Lit Candle Wall 2", "LH Hall Tile|",
                "LH Hall Tile Bloody|", "Space|LH Face Wall 2", "Space|LH Water Wall", "Space|LH Void Wall",
            }, new[]
            {
                "AABCDAA", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEFEE", "AGHIHGA",
            }),
            new Piece("HallWE8", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Water Wall",
                "Space|LH Unlit Candle Wall",
            }, new[]
            {
                "ABBBBBB", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCDC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "EBFBBBB",
            }),
            new Piece("HallWE9", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 2", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Water Wall",
                "Space|LH Vine Wall",
            }, new[]
            {
                "AABAAAA", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCDC", "CCCCCCC", "AAEAEFA",
            }),
            new Piece("HallWE10", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Lit Candle Wall 1", "Space|LH Cracked Wall", "Space|LH Unlit Candle Wall", "LH Hall Tile|",
                "LH Hall Tile Bloody|", "Space|LH Vine Wall",
            }, new[]
            {
                "AABCADA", "EEEEEEE", "EEEEFEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "AAGAAAA",
            }),
            new Piece("HallWE11", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Lit Candle Wall 2", "Space|LH Void Wall",
            }, new[]
            {
                "AAAABAA", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "ADAAEAA",
            }),
            new Piece("HallWE12", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 1", "LH Hall Tile|",
                "LH Hall Tile Bloody|", "Space|LH Face Wall 2", "Space|LH Void Wall",
            }, new[]
            {
                "ABACAAD", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEFEEFE", "GHAGAAA",
            }),
            new Piece("HallWE13", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 2", "Space|LH Face Wall 1", "LH Hall Tile|",
                "Space|LH Void Wall", "Space|LH Cracked Wall",
            }, new[]
            {
                "ABACAAD", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "AAFAAAG",
            }),
            new Piece("HallWE14", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Water Wall", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|",
                "Space|LH Lit Candle Wall 2", "Space|LH Face Wall 1",
            }, new[]
            {
                "AABCCDC", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "CFCCCCG",
            }),
            new Piece("HallWE15", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 2", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 1", "Space|LH Water Wall",
            }, new[]
            {
                "AAAAAAB", "CCCCCCC", "CCCCDCC", "CCCCCCC", "CCCDDCC", "CCCCCCC", "CCCCCCC", "CDCCDCC", "AAAAEFG",
            }),
            new Piece("HallWE16", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Face Wall 1", "Space|LH Cracked Wall", "Space|LH Vine Wall", "LH Hall Tile|",
                "LH Hall Tile Bloody|",
            }, new[]
            {
                "ABCAAAD", "EEEEEEE", "FEEEEEE", "EEEEEEE", "EEEEEEE", "EFEEEEF", "EEEEEEE", "EFEEEEE", "ADCAAAA",
            }),
            new Piece("HallWE17", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Face Wall 2", "LH Hall Tile|", "Space|LH Face Wall 1",
            }, new[]
            {
                "ABACABB", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "BAAAAAE",
            }),
            new Piece("HallWE18", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "LH Hall Tile Bloody|", "Space|LH Face Wall 2",
                "Space|LH Vine Wall", "Space|LH Face Wall 1",
            }, new[]
            {
                "ABAAAAA", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "DCCCDCC", "CCCCCCC", "AAEFBAG",
            }),
            new Piece("HallWE19", new[]
            {
                "|", "Space|LH Main Wall", "LH Hall Tile Bloody|", "LH Hall Tile|", "Space|LH Vine Wall", "Space|LH Lit Candle Wall 2",
                "Space|LH Cracked Wall",
            }, new[]
            {
                "AAAAAAA", "BCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CBCCCCC", "CCCCCCC", "AADEAFA",
            }),
            new Piece("HallWE20", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Cracked Wall", "Space|LH Main Wall", "LH Hall Tile|", "LH Hall Tile Bloody|",
                "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "ABACBCA", "DDDDDDD", "DDDDDDD", "DDEDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "CCFACBC",
            }),
            new Piece("HallWE21", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Void Wall", "LH Hall Tile|", "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "AAAAAAB", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "AADEDAA",
            }),
            new Piece("HallWE22", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Vine Wall", "LH Hall Tile|", "LH Hall Tile Bloody|",
                "Space|LH Lit Candle Wall 2", "Space|LH Lit Candle Wall 1",
            }, new[]
            {
                "AAABCAA", "DDDDDDD", "DDDDDDD", "DDDDEDD", "DDDDDDD", "DDEDDDD", "DEDDDDE", "DDDDDDD", "FAAAGAA",
            }),
            new Piece("HallWE23", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Lit Candle Wall 2", "Space|LH Face Wall 2", "LH Hall Tile|",
                "Space|LH Vine Wall", "Space|LH Water Wall",
            }, new[]
            {
                "ABACDAA", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "AFGAFFB",
            }),
            new Piece("HallWE24", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Face Wall 2",
            }, new[]
            {
                "ABBBCBB", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "DDDDDDD", "BEBBABB",
            }),
            new Piece("HallWE25", new[]
            {
                "|", "Space|LH Vine Wall", "Space|LH Main Wall", "LH Hall Tile|", "Space|LH Face Wall 1", "Space|LH Void Wall",
            }, new[]
            {
                "ABABBBB", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "DBAEBBB",
            }),
            new Piece("HallWE26", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "LH Hall Tile|", "Space|LH Lit Candle Wall 1", "Space|LH Vine Wall",
                "Space|LH Face Wall 2",
            }, new[]
            {
                "ABAAAAA", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "CCCCCCC", "AADBEAF",
            }),
            new Piece("HallWE27", new[]
            {
                "|", "Space|LH Main Wall", "Space|LH Cracked Wall", "Space|LH Vine Wall", "Space|LH Unlit Candle Wall", "LH Hall Tile|",
                "LH Hall Tile Bloody|", "Space|LH Void Wall",
            }, new[]
            {
                "ABAACCD", "EEEFEFE", "EEEEEEE", "EEEEEEE", "EEEEEEE", "EEEFEFE", "EEEFFEE", "EEEEEEE", "DAAAGAA",
            }),
        };

        // the Marble Defender's room, the hallway and the Marble Colossus' room
        public static readonly Piece Boss = new Piece("BossPiece", new[]
        {
            "|", "Space|LH Main Wall", "LH Main Tile|", "LH Main Tile Bloody|", "LH Main Tile UL|", "LH Main Tile U|", "LH Main Tile UR|",
            "LH Gem Tile|", "LH Main Tile L|", "LH Main Tile R|", "LH Hall Tile|", "LH Hall Tile|LH Boss Wall", "LH Main Tile BL|",
            "LH Main Tile B|", "LH Main Tile BR|",
        }, new[]
        {
            "..............................AAAAAAAAAAAAAAAAAAAAAAAAA....",
            ".............................AABBBBBBBBBBBBBBBBBBBBBBBAA...",
            "............................AABBBBBBBBBBBBBBBBBBBBBBBBBAA..",
            "...........................AABBBBBBBBBBBBBBBBBBBBBBBBBBCAA.",
            "..........................AABBBBBBBBBBBBBBBBBBCBBBBBBBBCBAA",
            "..........................ABBBBBBBBBBBBBBCBBBBBBBBBBBBBBBBA",
            "..........................ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "AAAAAAAAAAAAAAAAAAA.......ABBBBBBCBBBBBBBBBBBBBCBBBBBBBBBBA",
            "ADEEEEEEEEEEEEEEEFA.......ABBBBBBBGBBBBBBBBBBBBBBBGBBBBBBBA",
            "AHBBBBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "AHBBBBBCBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "AHBBCBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "AHBBBCBBBBBBBBBBBIAAAAAAAAABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "JHBBBBBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "JHBBBBBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "JHBBBCBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "JHBBBBBBCBBBBBBBBIKJJJJJJJJBBBCBBBBBBBBBCBBBBBBBBBBBBBBBBBA",
            "JHBBCBBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBCBBBBBBBBBBBBBBBBBCA",
            "JHBBBBBBBBBBBBBBBIKJJJJJJJJBCBBBBBBBBBBBBBBCBBBBBBBBCBBBBBA",
            "JHBBBBBBBBBBBBBBBIKJJJJJJJJBBBBBBBCBBBBBBCBBBBBBBBBBBBBCBBA",
            "AHBBBBBBBBBBBBBBBIAAAAAAAAABBBCBBCBBBBBBBBBBBBBBBBBBBBBBBBA",
            "AHBBBBBBBBBBBCBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "AHBBBBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBCA",
            "AHBBBBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBCBBBBBBBBBBBBBCBA",
            "ALMMMMMMMMMMMMMMMNA.......ABBBBBBBGBBBBBBBCBBBBBBBGBBBBBBCA",
            "AAAAAAAAAAAAAAAAAAA.......ABBBBCBBBBBBBBBBBBBBBBBBBBBBBBCBA",
            "..........................ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
            "..........................ABBBBBBBBBBBBBBCBBBBBBBBBBBBBBBBA",
            "..........................AABCBBBBBBBBBBBBBBBBBBCBBBBBCBBAA",
            "...........................AABBBBBBBBBBBBBBBBBBBBBBBBBBBAA.",
            "............................AABBBBBBBBBBBBBBBBBBBBBBBBBAA..",
            ".............................AABBBBBBBBBBCBBBBBBBBBBBBAA...",
            "..............................AAAAAAAAAAAAAAAAAAAAAAAAA....",
        });
    }
}
