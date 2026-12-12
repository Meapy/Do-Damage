// The Forbidden Jungle's clearings, from Exalted Sanctum's ForbiddenJunglePrefabs.cs
// (github.com/raymondbweaver/exalted-sanctum, AGPL-3.0, as this repository): each as its rows of cells
// (ground|object, '.' outside it) and the spot its spawn or boss stands on. JungleLayout joins them.
namespace Shared.terrain.rooms
{
    public static class JungleRooms
    {
        public static readonly RoomPrefab Room1 = new RoomPrefab
        {
            Name = "Room1",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Mask Warrior",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Dirt|Mask Shaman",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Mask Hunter",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Flower Bright",
            },
            Rows = new[]
            {
                ".....AAA.....",
                "...BACCCCA...",
                "..AAAABAACA..",
                ".AADAAAAAACA.",
                ".AEFFAAAAACC.",
                "AAAACACAAGHIC",
                "JAAAAAAAKAAAA",
                "AAAAAAAAGAAAA",
                ".AAAJAJAAAAAA",
                ".LAAACAAAACA.",
                "...AACEACAAA.",
                "...AIAAAAAA..",
                ".....A.AA....",
            }
        };

        public static readonly RoomPrefab Room2 = new RoomPrefab
        {
            Name = "Room2",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Rock",
                "Undergrowth|",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                "....AA......",
                "..ABAAAAA...",
                ".CAADAEAFAA.",
                ".ACAEAAACAA.",
                "GAHAHAAADAAA",
                "HAAAAAAAIEAA",
                "AAAAAJAHAAAA",
                "AEAAHKALAAAA",
                ".MAHAHAHLHA.",
                ".GAAAHAAALA.",
                "....AAAADA..",
                ".....A.A....",
            }
        };

        public static readonly RoomPrefab Room3 = new RoomPrefab
        {
            Name = "Room3",
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Dirt|Totem Spirit",
                "Dark Cobblestone|",
                "Dirt|Jungle Plant",
                "Dark Cobblestone|Jungle Totem",
                "Dark Cobblestone|Totem Spirit",
                "Undergrowth|Totem Spirit",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Plant Solid",
            },
            Rows = new[]
            {
                ".....AAAA......",
                "...AAAAAAAA....",
                "...BAAAAAACA...",
                "..BAABAAAAAAB..",
                ".AAABADBAAEAF..",
                ".AAEAADGAAAAAA.",
                "AAAAAHAHAAAAAAA",
                "BAIAHHHHHAAAAAA",
                "AABABHJHAAAAAAA",
                ".ABAHHHHHAAAAAA",
                ".ABABKKAHAAAFA.",
                "..BABAFALAMAF..",
                "..DAABAAANAAB..",
                "...GABABAA.....",
                ".....A.AA......",
            }
        };

        public static readonly RoomPrefab Room4 = new RoomPrefab
        {
            Name = "Room4",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Rock",
                "Dirt|Basilisk Baby",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Grass",
            },
            Rows = new[]
            {
                "......AAB........",
                "....ACABAADBA....",
                "...AAABBAAABAA...",
                "..AAAAAAAAABABB..",
                ".AAAAAAABBBBABAE.",
                ".ABAAAAABBBABABB.",
                ".ACAAAAABBBBBFBA.",
                "BAAAAAABBBABBBGBB",
                "AAAAEABABBABAAAAB",
                "BAABHBBABBIDAABAB",
                ".AAAAAHBAAABAAAA.",
                ".AAAAAAABBAAAAAA.",
                ".FBJAABBBAAAAAAA.",
                "...BAAAAAAIAAAA..",
                "...AAAAAAAACAAA..",
                "....AAAAAAAAF....",
                "......A.AA.......",
            }
        };

        public static readonly RoomPrefab Room5 = new RoomPrefab
        {
            Name = "Room5",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Plant",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Rock",
                "Undergrowth|Basilisk Baby",
                "Dirt|Basilisk",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
            },
            Rows = new[]
            {
                "....AAAB....",
                "..ACADAAA...",
                ".AAAAAAEAAF.",
                ".GAAAHAAAIB.",
                "AABBAABAAADJ",
                "AAAAAKAAIAEA",
                "AALBBBACAJAA",
                ".AAAAAAAFFAI",
                ".AAAAAAAACA.",
                ".ABAAAABBAA.",
                "..AAACAABB..",
                "....AMAD....",
            }
        };

        public static readonly RoomPrefab Room6 = new RoomPrefab
        {
            Name = "Room6",
            SpotX = 5,
            SpotY = 5,
            Cells = new[]
            {
                "|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Flower Bright",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Grass",
                "Undergrowth|Basilisk Baby",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Plant",
            },
            Rows = new[]
            {
                "....ABCC...",
                "..C.CCCDC..",
                ".CDDCEEDEF.",
                ".CDDCDCCCC.",
                "ACGDADHECC.",
                "ACC.BCCDHID",
                "JCBCEFDCCCF",
                ".CCCCGDGCC.",
                "..CDDCCDCG.",
                "..CKCALCC..",
                "...CCCC....",
            }
        };

        public static readonly RoomPrefab Room7 = new RoomPrefab
        {
            Name = "Room7",
            SpotX = 5,
            SpotY = 5,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Plant Solid",
                "Dark Cobblestone|",
                "Dirt|Totem Spirit",
                "Undergrowth|",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Plant Solid",
                "Dark Cobblestone|Jungle Totem",
                "Dark Cobblestone|Totem Spirit",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Rock",
            },
            Rows = new[]
            {
                "...AAAA....",
                "..ABAAAAC..",
                ".ADEDAFGAA.",
                ".DDDDDAHBA.",
                "AADIJAAAAFK",
                "ADJDDJLAAAM",
                "ALDDADAAAAH",
                ".NEAAAALAA.",
                ".ANAFFAOFN.",
                "..AFBNAAH..",
                "...AAF.....",
            }
        };

        public static readonly RoomPrefab Spawn1 = new RoomPrefab
        {
            Name = "Spawn1",
            SpotX = 9,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Jungle Plant",
            },
            Rows = new[]
            {
                "......A......",
                "...BACABBB...",
                "..BBDBABBBB..",
                ".AABBBABEAEB.",
                ".FABBBABBEBB.",
                ".ABBBBBBBAAB.",
                "AABBBEBBBCBBB",
                ".BBBBEBBBBBBB",
                ".BBBABABBBBBB",
                ".GBABAAAHBBB.",
                "..AABABFBBA..",
                "...IGAAAAA...",
                "......A......",
            }
        };

        public static readonly RoomPrefab Room8 = new RoomPrefab
        {
            Name = "Room8",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|",
                "Dirt|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Grass",
                "Undergrowth|Jungle Fire",
                "Dirt|Mask Shaman",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Plant",
                "Dirt|Mask Hunter",
                "Undergrowth|Mask Hunter",
                "Undergrowth|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "....ABCC....",
                "..C.CCDCEF..",
                ".CCCCCACCCC.",
                ".CCCCBGGHCC.",
                "CCECCCCCCCCC",
                "CBCCCCCCCCIC",
                "BCCCCCJCKLCC",
                "CBCKACCCMCCC",
                ".CNCCCKCCOC.",
                ".CACCCBCCCH.",
                "..E.CCCCBC..",
                "....CECP....",
            }
        };

        public static readonly RoomPrefab Room9 = new RoomPrefab
        {
            Name = "Room9",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Mask Hunter",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Mask Shaman",
                "Undergrowth|Mask Shaman",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Fire",
                "Dirt|Jungle Plant Solid",
                "Dirt|Mask Warrior",
                "Undergrowth|Mask Warrior",
            },
            Rows = new[]
            {
                "....AA.AAAAA....",
                "...AAABAAAAAB...",
                "..AAAAAAABAAAB..",
                ".BBAAAAAABBBAAB.",
                "AACBBBAADABBAABA",
                "AAAEAAABFAGBBBAA",
                "BBAAAABHAHAABBBA",
                "AAAFAAAIJAABAAAK",
                "AAAAAAAALBAABAAM",
                "AAAAABABABCBABAA",
                "AABAAAAAABBAABBB",
                ".ABAAAAKNOCABAAB",
                ".AAABAAFABDBBBA.",
                "..AAAABABAAAAA..",
                "...AAAABABMAB...",
                "....BAAABAAA....",
            }
        };

        public static readonly RoomPrefab Room10 = new RoomPrefab
        {
            Name = "Room10",
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Plant Solid",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Grass",
                "Dirt|Mask Hunter",
                "Dirt|Mask Shaman",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Fire",
                "Undergrowth|Mask Shaman",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                ".........A........",
                ".....BCCDCCCC.....",
                "...CCCCCCCCCCCC...",
                "..CCCCCCCCCCCDD...",
                "..CCCCCCCCCCECCD..",
                ".CCCCCCFFCCCCCCDC.",
                "CCCCCCCCCCCCCCCCA.",
                "CCCDCCCCDCGDCDCCC.",
                "CCCCHCCCDCDCDCDCCC",
                "CDECCCCECIDJCDCCDC",
                ".CCCCCCDCC.KCCCCCC",
                ".CCLCCDDCGCDCDCCLC",
                ".CCCCDCCKDCCDCLCC.",
                "..DCCDCCCCDCCDCCC.",
                "..CCCCCCCCCCCDMB..",
                "...LCCCDDCCCCC....",
                ".....CBECCCNCC....",
                ".........C........",
            }
        };

        public static readonly RoomPrefab Room11 = new RoomPrefab
        {
            Name = "Room11",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Undergrowth|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Mask Hunter",
                "Dirt|Jungle Grass",
                "Undergrowth|Mask Hunter",
                "Dirt|Jungle Rock",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Rock",
            },
            Rows = new[]
            {
                "......ABCA......",
                "....DADDADAA....",
                "...DADAAADDA.A..",
                "..DAAAAAEFAAAA..",
                ".AAAAADAAAAAGA..",
                ".AAAAAAAAAAAAAA.",
                "DAAAAAAAAAAAAADA",
                "AAAAADFAAADAAAAA",
                "ADDDAAAAAAAAGDAA",
                "DDAADAADABAGAAGH",
                "ADADDAAAAAAAADAF",
                ".IJAAAAADAAAAAA.",
                "..AAAAAAKABAAD..",
                "..AADJBAAADAAD..",
                "....AAGAAAAA....",
                "......LAAAA.....",
            }
        };

        public static readonly RoomPrefab Room12 = new RoomPrefab
        {
            Name = "Room12",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Flower Bright",
                "Dirt|Mask Hunter",
                "Dirt|Mask Shaman",
                "Dirt|Jungle Grass",
                "Dirt|Mask Warrior",
                "Undergrowth|Mask Warrior",
                "Dirt|Jungle Fire",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "....ABBBB....",
                "..BBBBBBAC...",
                ".BBDBEBBBBB..",
                ".BBBBBAEBBAB.",
                "BBBBBDBFBBBBB",
                "BGBBBFBBBBBBB",
                "BAHIABJCFGBBB",
                "BBBAKBBBBBBAB",
                "LBBMBBBABBKBA",
                ".BABABABMBAA.",
                ".ANBAAABBBBA.",
                "..BNAALAAAA..",
                "....OAAAA....",
            }
        };

        public static readonly RoomPrefab Room13 = new RoomPrefab
        {
            Name = "Room13",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Fire",
                "Dirt|Mask Shaman",
                "Dirt|Mask Hunter",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                ".....AAAABA.....",
                "...AAAAAAAAAA...",
                "..CAAAAAAAADAC..",
                ".AAEAAAAAAAAAAF.",
                ".ADAEAAAAAAAAAA.",
                ".CAAADAGAAAAAAA.",
                "AAAAAAAAAADAAAAA",
                "AAAAAAGAAAAAAEAA",
                "AAHAAAAAIAJAAAAA",
                "AAABAAA.AJJAAAEA",
                ".AAAAADAAAAAAAAA",
                ".AAAAAADAAKAAAA.",
                ".FAAAAAKAADAAAA.",
                "..ADAAAAADEAAA..",
                "...AAAABADADA...",
                ".....AAA.LD.....",
            }
        };

        public static readonly RoomPrefab Room14 = new RoomPrefab
        {
            Name = "Room14",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
                "Dirt|Basilisk Baby",
                "Undergrowth|Basilisk Baby",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Plant",
            },
            Rows = new[]
            {
                ".......AAAA......",
                "....AAABAAABB....",
                "...AABBAAAAAA....",
                "...AAABBABAACAA..",
                "..ABDAAADAAAAAAA.",
                ".AABAAAAAAAAAEAB.",
                ".FAAABBAABBAAAAG.",
                ".AAAABABBABBBAAAA",
                "AAAAAAABBAABAAAAA",
                "AAADAAABAAAAAAAA.",
                ".AAAAAAAAAAAABAA.",
                "..BAAAAAAAAAAEAA.",
                ".AAAAAAAGBAAAAAA.",
                "..ABBAAHAAAAIAA..",
                "...AAABBABAAAH...",
                "....B.ABAAAAE....",
                ".......AAA.......",
            }
        };

        public static readonly RoomPrefab Boss1 = new RoomPrefab
        {
            Name = "Boss1",
            SpotX = 12,
            SpotY = 12,
            Cells = new[]
            {
                "|",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Grass",
                "Undergrowth|",
                "Dirt|",
                "Dirt|Jungle Plant Solid",
                "Dark Cobblestone|Jungle Brazier",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Jungle Spear",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Spear",
                "Undergrowth|Boss Totem",
                "Dark Cobblestone|",
                "Dark Cobblestone|Mixcoatl the Masked God",
                "Dirt|Boss Totem",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Rock",
            },
            Rows = new[]
            {
                "....ABCDEAFCBBFDA.BGA....",
                "..HFGD.CCCDIDDCAACDCDFJ..",
                ".DJCCCCFAADCACCCEFD.ACIB.",
                ".FACCCCCDCCCCDDICACCCACF.",
                "AACCICCCCCDCDDDDDDDCKDCGA",
                "E.DCCCCCCCCCICDDCDDDCCCAA",
                "DCDCDCLCICCCCDCDIDLCDDECJ",
                "JCFCCDDDCDICDDKDDDCDDCFID",
                "DDCCDDKDDDCMMCDDDDKCCCCCE",
                "EKCCDDDDDMMMMMMMCDDCDCDAC",
                "FCCCCCDIDMDDMMCMCKDDDDCCF",
                "BDDCCDDDMMDMMMMMMDDDDC.AC",
                "BCCDDKDDMMMMNMMMMDDIDDAAJ",
                "CA.CDDDDMMMMMMDMMDDDDDDDC",
                "FDADDDDKDMDMMMMMDKDDDKDCF",
                "ACACDDDDDMMMMMMMCDCDDCDC.",
                "ECDDDDKDDDDMMMDDDDKDDCEDD",
                "HCFDDDDDDDKDDDKDDDDDDAFDC",
                "ECCCDCLDIDDCDDDDKDODCCACI",
                "DIDDCDCCCDDDDCDDDCDDDDDCD",
                "DCCCICDDDDDCDDDDDDDDIDDCB",
                ".FCCCACDDCCCKCCDCCC.ECCF.",
                ".BCBCCCFD.CDDDDKDFDACCAD.",
                "..PFC.CCIDCADDCCDDCCJFB..",
                "....DDICJCFICAFAQCJBE....",
            }
        };

        public static readonly RoomPrefab Spawn2 = new RoomPrefab
        {
            Name = "Spawn2",
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|",
                "Undergrowth|Jungle Plant",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Plant",
            },
            Rows = new[]
            {
                "....AABBB....",
                "...CBBBBBA...",
                "..ABABBBBBB..",
                ".BBABABAABAB.",
                "ADABBBBEDBBBB",
                "BBBBBBBBBBBBB",
                "BFBAAGBBBBBBB",
                "BAADABBBBBHBB",
                "BBBABBBBBBBBB",
                ".IBBBABBBBBB.",
                "..BEBBBBBBB..",
                "...DBBBBBB...",
                "....BBIBA....",
            }
        };

        public static readonly RoomPrefab Room15 = new RoomPrefab
        {
            Name = "Room15",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Dirt|Basilisk",
                "Dirt|Jungle Rock",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Plant",
                "Undergrowth|Basilisk Baby",
            },
            Rows = new[]
            {
                "....ABAAA....",
                "..AAAAAAAAA..",
                ".AABBAAABAAC.",
                ".AAADAAEABAA.",
                "FAAAAAAAAA.BA",
                "AAAAAADAGBBAA",
                "DAAAHAAAAIBAA",
                "AAJAAAAKJAAAB",
                ".AJDAAAAABBF.",
                ".ABAADAAAAAA.",
                ".LAAAAAAAAM..",
                "..AAAAAAAA...",
                "......EEA....",
            }
        };

        public static readonly RoomPrefab Room16 = new RoomPrefab
        {
            Name = "Room16",
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Dirt|Basilisk Baby",
                "Dirt|Basilisk",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Dirt|Mask Shaman",
                "Dirt|Mask Hunter",
                "Undergrowth|Mask Hunter",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "........ABCA........",
                ".....DDEDFFFFDD.....",
                "....DDFDFFFFFDFF....",
                "...FFDFFFFFFFFFFF...",
                "..FFFFDFFFFFDFFFFG..",
                ".FFDDFFFFDFFFFFFFFF.",
                ".FFF.FFFFHFFFFFFGFI.",
                ".FFFDFFDFDFFDFFFDFF.",
                "FFFFFFFJJFDFDDFFFDI.",
                "FFDFFFDFKFFDFFIFFDFF",
                "FFFFDDFFFLMFDFFDFDFF",
                "FDDDFFFDKFFDFJFFFFFF",
                ".DFDDDFFDFFHNJFFFFF.",
                ".FFDFFDFFDFIFFFFFFF.",
                ".ODFDDDDDDFFFDFFFFF.",
                "..DFDDFFFFDFDFFFFF..",
                "...FDDDDFDFDFDJFF...",
                "....PDFDDDDFDFFD....",
                ".....DFDFDDFFF......",
                "........FFFFF.......",
            }
        };

        public static readonly RoomPrefab Room17 = new RoomPrefab
        {
            Name = "Room17",
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Plant",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Rock",
                "Undergrowth|Basilisk Baby",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Jungle Grass",
                "Dirt|Basilisk",
                "Undergrowth|Basilisk",
                "Dirt|Basilisk Baby",
                "Undergrowth|Jungle Flower Bright",
            },
            Rows = new[]
            {
                ".......ABAABB......",
                ".....ACBBBBABAB....",
                "....BBBBABAABBBB...",
                "..DBABBBAAABABBBB..",
                ".BEABBABBBFGBABAHB.",
                ".BBBBBABBBBBBBIBB..",
                "BBBBAABBAABBBBBBBB.",
                "BBHBBAAAABBIBBHBBBB",
                "BBBAAAAAAAJABBBFBBB",
                "BBBBBABBJBBBBBABBBB",
                "BBBBBBBABBAKBBBBBBB",
                "AABABALABAAJBBBBBBB",
                "BBAABBBABBMBNBBBAB.",
                ".BBBBAAALJAOBBBBBA.",
                ".BAABAAABOABBBABA..",
                "...BABAAAABBBBABB..",
                "...BDABBPABBBBBB...",
                ".....BABBABAB......",
                ".......ABAAB.......",
            }
        };

        public static readonly RoomPrefab Room18 = new RoomPrefab
        {
            Name = "Room18",
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Mask Hunter",
                "Undergrowth|Jungle Plant Solid",
                "Undergrowth|Mask Shaman",
                "Dirt|Mask Shaman",
                "Dirt|Jungle Rock",
                "Dirt|Mask Warrior",
                "Undergrowth|Jungle Fire",
                "Dirt|Jungle Grass",
                "Dirt|Mask Hunter",
            },
            Rows = new[]
            {
                ".......AA.ABC.......",
                ".....BABBAADAAA.....",
                "...EAAEAABAAAABAA...",
                "..AAABBAAABAABFBBB..",
                "..AAAAGBAAAAAAABBB..",
                ".AAAAAAADABAABABBBB.",
                ".AAAAAAAAAAABAAAAAB.",
                "AAAAAAAAHBAAAAAAAAAA",
                "AAAAAAIAAAJAKAAAAAAA",
                "AAAAAALBBAABAAAAAAAA",
                "AAAAABMABANAAAAAAOAB",
                "AAAAAAAABAAAAAPOAAAA",
                "AAAAAAAAAAAKAABAAAA.",
                ".AAAADABAAAAMADAAAA.",
                ".EAAAAAAAAOABAAAAAB.",
                "..AAAABAAAABAAALAA..",
                "..AAAAAAACAAAAAAB...",
                "...A.AAAAAAAAAAA....",
                ".....A.AAAAAAAA.....",
                ".......AAEAAB.......",
            }
        };

        public static readonly RoomPrefab Room19 = new RoomPrefab
        {
            Name = "Room19",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Grass",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Flower Bright",
                "Dirt|Mask Hunter",
                "Undergrowth|Mask Shaman",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Fire",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Mask Shaman",
                "Undergrowth|Jungle Plant",
            },
            Rows = new[]
            {
                "......AB.CA......",
                "....AAABBDAAA....",
                "...EABAAABAAFAA..",
                "..BAAAABBBABAAA..",
                ".BBAAAAABAABAAAG.",
                "..AAAABAABHAABBB.",
                "AABBFIABJBKABABBB",
                "AAAABABABABABAAAL",
                "AABADAABMBFBABBAB",
                "ABBAAAAABAABNAAAB",
                "AABLIBAOJBBBAAAAB",
                ".AAABABKBAAABBAB.",
                ".ALAABABBBBBABBA.",
                "..AABBABAAAAAAB..",
                "...LAABBAAAABC...",
                "....BABPBAAAA....",
                "......BBCAB......",
            }
        };

        public static readonly RoomPrefab Room20 = new RoomPrefab
        {
            Name = "Room20",
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Totem Spirit",
                "Dark Cobblestone|Totem Spirit",
                "Dark Cobblestone|",
                "Dark Cobblestone|Jungle Totem",
                "Dirt|Totem Spirit",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Grass",
            },
            Rows = new[]
            {
                ".......ABCBBB.......",
                ".....BDBCBBBBBB.....",
                "...BCBDBBBCBBEBFB...",
                "..CCCCBBBCBCB.CCBB..",
                "..CGBBBCBBBEBBBHBB..",
                ".FBBCBCBCBBBBCBBBBB.",
                ".BCBHBCBCBCCBCBBIBB.",
                "CBBBFBBCBJBBBBBCBCBC",
                "BBBBBKBLBCBCBBBBBBCC",
                "BBCBLLKLLCCBBCBBCCBB",
                "BBBBCLMLNOBBCCBCPBCC",
                "BCCCLLKLLBBBCQBIBBBC",
                "BBBBCLLBLBBBBBCCBCCC",
                ".BBBBBOBBBBBCBBCCCC.",
                ".BBBBCBBQBBCBBBBBCC.",
                "..BBBBBBBBBBBBBBCC..",
                "..BBBBBCCCBBBBBBBC..",
                "...BFBBBBBBEBBCBB...",
                ".....BCBBCBBBCC.....",
                ".......B.BCC........",
            }
        };

        public static readonly RoomPrefab Room21 = new RoomPrefab
        {
            Name = "Room21",
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Plant",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Rock",
            },
            Rows = new[]
            {
                "......A.......",
                "...B.BBB.A....",
                "..BBBBBBBB....",
                ".BBBBBBBABBA..",
                "BBBCADBBBBBB..",
                "BABBABABBBABB.",
                "BBBBBABBBBAAB.",
                "BBBEBBBAABFABB",
                "BBBABGABBBBAA.",
                "GBBBBBBBAABAH.",
                "IBBBDBABBBABA.",
                ".BBBBBBAABAA..",
                "..JBBBBBAKA...",
                "...J.BBAAA....",
            }
        };

        public static readonly RoomPrefab Room22 = new RoomPrefab
        {
            Name = "Room22",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Mask Shaman",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Basilisk Baby",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                ".....AABACD.....",
                "...AAAAAEDAA....",
                "..AAAAABAABAAA..",
                ".AFAAABAAAAAAAA.",
                ".AAAAAAABABAAAA.",
                "ABAABGAAAAAAAAAA",
                "AAAAAAAAAAAAAAAA",
                "BAAAAAAAAHAAAABA",
                "ABABAAAAAAAAAABB",
                "IAAAAAAAAAAABBAB",
                "AABAIAABJABAAABA",
                ".AAAAAAABBBBBAA.",
                ".BAAAAAAAEDBBBB.",
                "..AAAAABBBBBBA..",
                "...AAAAAKAABL...",
                ".....A.GGB......",
            }
        };

        public static readonly RoomPrefab Room23 = new RoomPrefab
        {
            Name = "Room23",
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Dirt|Totem Spirit",
                "Dirt|",
                "Undergrowth|",
                "Dark Cobblestone|",
                "Dark Cobblestone|Totem Spirit",
                "Dirt|Jungle Rock",
                "Dark Cobblestone|Jungle Totem",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Jungle Grass",
                "Undergrowth|Totem Spirit",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                ".......ABB.....",
                "....BCCBB.B....",
                "...BBCBBCDCDB..",
                "...CCCBCDEDDDB.",
                ".BBBCBFBCDGDA..",
                ".CCCHCCIDDDDDC.",
                ".BCCJBBBCDDKDL.",
                "CCBCCMBBBBCAFCC",
                ".CCCBCCBBMCBCB.",
                ".BBCBBBBBBBBBC.",
                ".BBBBBBBBBBBBB.",
                "..BBBCBCBBBB...",
                "...BCCBBBBBB...",
                ".....BBBBNB....",
                ".......B.......",
            }
        };

        public static readonly RoomPrefab Room24 = new RoomPrefab
        {
            Name = "Room24",
            SpotX = 5,
            SpotY = 5,
            Cells = new[]
            {
                "|",
                "Dirt|Mask Warrior",
                "Dirt|",
                "Dirt|Mask Shaman",
                "Undergrowth|",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Plant",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Plant",
            },
            Rows = new[]
            {
                "...A.BB....",
                "...BBBBBC..",
                ".BBDBBBEBB.",
                "CBBBBBFBBDE",
                "EFBBBCBBBGA",
                "BBBBBBB.BDB",
                "BBBBBBBBBBH",
                "DIJBBBBBBBB",
                ".BBBBBKDBL.",
                "...BBBBDD..",
                "...BBFE....",
            }
        };

        public static readonly RoomPrefab Room25 = new RoomPrefab
        {
            Name = "Room25",
            SpotX = 5,
            SpotY = 5,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|Jungle Flower Bright",
                "Dirt|",
                "Undergrowth|Mask Hunter",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Mask Shaman",
                "Undergrowth|Jungle Fire",
                "Undergrowth|Mask Shaman",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Plant",
                "Dirt|Mask Warrior",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Plant",
            },
            Rows = new[]
            {
                "...AB.CC...",
                "..CADCCAA..",
                "..DCCECCCD.",
                "CCCCFCGCCCA",
                "ACGECCECCCC",
                "CCCCCHAICJB",
                "CCCCKCCBLCC",
                "CJCCCEL.MAC",
                ".CJCCCCCA..",
                "...CBCCCN..",
                "...OCC.....",
            }
        };

        public static readonly RoomPrefab Room26 = new RoomPrefab
        {
            Name = "Room26",
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Jungle Rock",
                "Dark Cobblestone|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Grass",
                "Dark Cobblestone|Totem Spirit",
                "Undergrowth|Totem Spirit",
                "Dirt|Jungle Flower Bright",
                "Dark Cobblestone|Jungle Totem",
                "Dirt|Totem Spirit",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Plant",
            },
            Rows = new[]
            {
                "......ABA......",
                "...AAAAAAAAA...",
                "..AAAAAAACBBA..",
                ".AAAAABAADBBBA.",
                ".AAAABAABBAADA.",
                ".AAAAAEBEBBAAA.",
                "FAGAAEEEHEIAAAJ",
                "ABABJAEKEAABAAA",
                "AAABLEEEEEBAAAA",
                ".AAMBAEEAEBBBB.",
                ".AABAAABABLAAB.",
                "..AAAABBABBAAA.",
                "..BAABBAABBAA..",
                "...NFBAAA.IA...",
                "......AJB......",
            }
        };

        public static readonly RoomPrefab Room27 = new RoomPrefab
        {
            Name = "Room27",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Rock",
                "Undergrowth|",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                ".....AAA....",
                "...AABCAAD..",
                "..AABAAAABA.",
                ".AACAEADAFA.",
                ".GBAAHAAGAG.",
                "AACIAAAAAAAA",
                "EAAHAACAAAAA",
                "..AAAGAHHAH.",
                ".AACAAAIAAH.",
                "...AAAAAAAA.",
                "...AAAHJHA..",
                ".....JAA....",
            }
        };

        public static readonly RoomPrefab Room28 = new RoomPrefab
        {
            Name = "Room28",
            SpotX = 5,
            SpotY = 5,
            Cells = new[]
            {
                "|",
                "Dirt|Basilisk Baby",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Basilisk Baby",
                "Dirt|Mask Hunter",
                "Undergrowth|Jungle Plant",
                "Undergrowth|Mask Warrior",
                "Dirt|Jungle Rock",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                "...ABBCD...",
                "..BBBBCEC..",
                ".BCBDEFCBC.",
                ".BBCBBBGBCC",
                "BBBBHFBBCIJ",
                "EBBEBBBBBCK",
                "BBBBBDBBCBB",
                "LBBBBBCBBBM",
                ".BKBBBCBD..",
                "..CBBBBBB..",
                "...BBBBN...",
            }
        };

        public static readonly RoomPrefab Room29 = new RoomPrefab
        {
            Name = "Room29",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|",
                "Undergrowth|Jungle Rock",
                "Dirt|Mask Hunter",
                "Undergrowth|Mask Hunter",
                "Undergrowth|Jungle Grass",
                "Dirt|Mask Shaman",
                "Undergrowth|Mask Shaman",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Fire",
                "Dirt|Jungle Flower Bright",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Plant Solid",
            },
            Rows = new[]
            {
                "....AAAA....",
                "..AAABBBCB..",
                ".ABBADAEABB.",
                ".AAAABBFABB.",
                ".AAABBGBBBB.",
                "BBAAGBAHIBBB",
                "ABABBAJABK.B",
                "ABBABABBLABB",
                ".BBBB.FLBBM.",
                ".NBBABBBBBB.",
                "...BBABBBB..",
                "....BOA.....",
            }
        };

        public static readonly RoomPrefab Room30 = new RoomPrefab
        {
            Name = "Room30",
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|",
                "Undergrowth|Jungle Plant",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Grass",
                "Dirt|Mask Warrior",
                "Dirt|Mask Shaman",
                "Dirt|Jungle Fire",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Mask Hunter",
                "Dirt|Basilisk Baby",
            },
            Rows = new[]
            {
                ".....AABAA....",
                "...ACDEAACA...",
                "..CAACAAAAAC..",
                ".CCBAACAACAAA.",
                ".CCCCFAAGCCCH.",
                "CHAACAIAACCCAB",
                "AAACAJAAAAAA.C",
                "ACAAIJAKCAAACA",
                "BLAAAJDAAACLCA",
                ".LAALAMMAAAAA.",
                ".AAACACCAAAAC.",
                "...NCOAAAOAA..",
                "...ACACCCCA...",
                ".....CCCCP....",
            }
        };

        public static readonly RoomPrefab Room31 = new RoomPrefab
        {
            Name = "Room31",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|Jungle Plant Solid",
                "Undergrowth|",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Rock",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Flower Bright",
                "Dirt|Basilisk Baby",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
            },
            Rows = new[]
            {
                ".....AA.AAA.....",
                "...ABAAA.CA.D...",
                "...AAAAAAAAAAA..",
                ".AAAAACAAAAACAE.",
                ".ACAAAFAAGACAAA.",
                "AAGACACCCCCCAAAA",
                "AAAAAAACCAAAAAAA",
                "HAAAACACCCAAAAAA",
                "AAAAAAAACCCCAAAD",
                "CCCACCACACCCCACA",
                "ACFCACIGCAACACAA",
                ".AAACECJBCAAAAH.",
                ".CDCCCCCAACCAAA.",
                "...ACAAAKAAABH..",
                "...AAFAAAAAA....",
                ".....ALAAAA.....",
            }
        };

        public static readonly RoomPrefab Room32 = new RoomPrefab
        {
            Name = "Room32",
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Dirt|Jungle Plant Solid",
                "Dirt|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Undergrowth|",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Rock",
            },
            Rows = new[]
            {
                ".......ABBB.......",
                ".....BCBBBBBB.....",
                "...B.BBDBBBBBBB...",
                "..BEBBBBBEBBBBF...",
                "..BEEBBBGBBBBBBE..",
                ".ABBEBBBBBBHBBEEB.",
                ".BBBBBBBEEBBBBBBBB",
                "BBEBBBEEGIBBBBBEBB",
                "BBBCBEEEEBBBBEBBEB",
                "BEBBBEBBBEBDHBBBBE",
                "BBBEBBBBEEGBBBBBBB",
                "BBBBGBEEBBBBBEBEB.",
                ".BIBBBBBBBBBBEABA.",
                "..BHBBBBB.BCBEEB..",
                "..BBBBBBBBBJBEBE..",
                "....EBBBEBEBBFE...",
                "......EBBEBEB.....",
                ".......BBB........",
            }
        };

        public static readonly RoomPrefab Room33 = new RoomPrefab
        {
            Name = "Room33",
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Basilisk Baby",
                "Undergrowth|Basilisk",
                "Dirt|Basilisk Baby",
            },
            Rows = new[]
            {
                ".......AABABB.......",
                ".....ABABBABAAA.....",
                "....BBAABAABCBAB....",
                "...BAAABBABAAAABB...",
                "..BAAAAADAAAAABABA..",
                ".AAABAAAAAAAEABBBBB.",
                ".AAAABAAAAABABBBABB.",
                "ABBABAABAAAABBBBBBBB",
                "AAAAAABAFAEABAAABBFA",
                "ABBAAAAAAAABBAAAAAAB",
                "ABAABAAAAAAABBBAAAGB",
                "AGBBBABAAAABHBAABAAA",
                "ABABAAAABAAIBAAAAAAA",
                ".BBJJKABAAAABAAABAA.",
                "..ABAAAAAABAEAAAAA..",
                "..AAAAAAAAAAABABAA..",
                "...BAALAAAAAABAAA...",
                "....ABAAABBBBAA.....",
                ".....BBAABBAABB.....",
                ".......ABBBBB.......",
            }
        };

        public static readonly RoomPrefab Room34 = new RoomPrefab
        {
            Name = "Room34",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Plant",
                "Undergrowth|Basilisk Baby",
                "Undergrowth|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "....AB.CA....",
                "..DDAAAAAEF..",
                ".BAAAAGAAHAA.",
                ".FAAAGAABAAA.",
                "AAAAACAAACAAB",
                "AABAAAAAADABA",
                "BGAAAAAAAAAHA",
                "AABABAFAECAAA",
                "BABAAAIFBAAIA",
                ".AABBAJAAAAA.",
                ".BBBBBAAAAA..",
                "..J.BAKAGDA..",
                "....BAAAA....",
            }
        };

        public static readonly RoomPrefab Room35 = new RoomPrefab
        {
            Name = "Room35",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Undergrowth|",
                "Dirt|Basilisk Baby",
                "Dirt|",
                "Undergrowth|Basilisk Baby",
                "Dirt|Jungle Grass",
                "Undergrowth|Basilisk",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Flower Bright",
                "Dirt|Basilisk",
                "Undergrowth|Jungle Grass",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Jungle Plant",
                "Undergrowth|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "........A........",
                ".....BCCCCCC.....",
                "...D.CCECCCC.C...",
                "..DCACCCCCCCAAE..",
                "..FACCCCCCCCGCA..",
                ".CAACCCCCCCCHCCB.",
                ".ACCCCCCCACCCABI.",
                ".JCKACCCCCCALCCC.",
                "AAACCCCCCCCCCCCCC",
                ".ACCCCKCCACAACCB.",
                ".CCCACCCCCMACCCA.",
                "..CCCCCCLAEACCAC.",
                "..CCCCEAACAACAC..",
                "..CCCCCCACACCCA..",
                "...CCCCAAANACC...",
                ".....C.CCO.......",
                "........BCC......",
            }
        };

        public static readonly RoomPrefab Room36 = new RoomPrefab
        {
            Name = "Room36",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Basilisk",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Ground Flowers",
                "Undergrowth|Jungle Flower Bright",
                "Undergrowth|Jungle Grass",
            },
            Rows = new[]
            {
                "...AA.BAB...",
                ".ACDAEFAGAA.",
                ".BFAEAAAA.A.",
                "BAGAAACAAAHA",
                "AAAHAAAAIAAA",
                "BAAAAAAAAAAA",
                "BAAAAAAAAIAA",
                "AAAAAAAJAJAA",
                "AHAJAAIHABKA",
                ".AABAABAAAA.",
                ".ALABAAAAAA.",
                "...IBBCBB...",
            }
        };

        public static readonly RoomPrefab Spawn3 = new RoomPrefab
        {
            Name = "Spawn3",
            SpotX = 9,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Rock",
                "Undergrowth|Jungle Plant",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Grass",
            },
            Rows = new[]
            {
                ".....AB.....",
                "...BBCCCC...",
                "..BCCDBCBE..",
                ".EFBCBBCCCG.",
                ".HICCCCBACB.",
                "BDBCCABBCCBB",
                "BDCBHCBCBCBB",
                ".BCDBBBBBBBB",
                ".DBBBBDCCBG.",
                "..CCCCCCCBB.",
                "...BCBBBCB..",
                ".....BB.....",
            }
        };

        public static readonly RoomPrefab Room37 = new RoomPrefab
        {
            Name = "Room37",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Mask Hunter",
                "Undergrowth|Jungle Plant Solid",
                "Undergrowth|Mask Warrior",
                "Dirt|Jungle Grass",
                "Dirt|Mask Shaman",
                "Dirt|Mask Warrior",
                "Dirt|Jungle Fire",
                "Undergrowth|Jungle Plant",
                "Undergrowth|Mask Shaman",
                "Undergrowth|Mask Hunter",
                "Undergrowth|Jungle Ground Flowers",
                "Dirt|Jungle Plant Solid",
            },
            Rows = new[]
            {
                "......AAAA......",
                "....AAAABAAA....",
                "...BBBAAAAAAA...",
                "..ABAAAAABAAAA..",
                ".BAAAABAABBAAA..",
                ".AAAABAAACADAAB.",
                "EBABBAFAAAAAGAAA",
                "BAAAAAAHAAIAAAAA",
                "ABAAAAAAJAAAAAAA",
                "KBAAAAALGAAAAAAA",
                "ABAAAAAHAABAAAA.",
                ".AAAAAABMCBBNA..",
                ".ABGAAAAAABAAA..",
                "...AAGAAABAAOA..",
                "....OAAAAAAAA...",
                "......AAOAA.....",
            }
        };

        public static readonly RoomPrefab Room38 = new RoomPrefab
        {
            Name = "Room38",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Grass",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Rock",
                "Dirt|Mask Hunter",
                "Dirt|Mask Shaman",
            },
            Rows = new[]
            {
                ".....A......",
                "...AABC.A...",
                ".A.DAEFAAG..",
                ".AHABIAAAAA.",
                "AAAAAAAAEAA.",
                "AHADAAJAAHAA",
                "AAAGDAAAAABA",
                ".AAGAHIIAAAA",
                "..EAABJAIAA.",
                "...AAAAAAAA.",
                "...AEAAEAA..",
                ".....ABA....",
            }
        };

        public static readonly RoomPrefab Room39 = new RoomPrefab
        {
            Name = "Room39",
            SpotX = 5,
            SpotY = 5,
            Cells = new[]
            {
                "|",
                "Undergrowth|Jungle Plant",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Grass",
                "Dirt|Mask Warrior",
                "Dirt|Mask Shaman",
                "Dirt|Jungle Fire",
                "Dirt|Mask Hunter",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Plant Solid",
                "Undergrowth|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "....A.BB...",
                "...BBBCCB..",
                ".BBDEBBBB..",
                ".BBBFBBBBCB",
                "BBBBGH.BBD.",
                "BBFIHHJBBBC",
                "KEBBGJBBBBL",
                "BBBBBKBCBB.",
                ".DCBBMBBBB.",
                "..BCBBBBC..",
                "...BBCL....",
            }
        };

        public static readonly RoomPrefab Room40 = new RoomPrefab
        {
            Name = "Room40",
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Dirt|Jungle Plant Solid",
                "Dirt|",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Rock",
                "Undergrowth|Jungle Plant Solid",
                "Undergrowth|",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Ground Flowers",
                "Dark Cobblestone|",
                "Dirt|Totem Spirit",
                "Dark Cobblestone|Totem Spirit",
                "Dark Cobblestone|Jungle Totem",
                "Dirt|Jungle Grass",
            },
            Rows = new[]
            {
                ".....ABBBBBBB....",
                "...BBCBBDEBBAF...",
                "..FBBBGFBBBBBBB..",
                "..FFBBBFGBBHBBB..",
                ".BBFFBBBB.BBBBFB.",
                ".FBBBBFBFBBBBBBB.",
                ".BBBBBBFBBBBCBBB.",
                "ABBBBBBBBBBFBBBBA",
                ".BBBBIJIBBFBBBBF.",
                "BBBBKIIKIBBBHBFB.",
                "BBBBJILIBFBDFFBB.",
                ".BBBIIIIKFBFBFB..",
                "..BBFIIMIFBFBBB..",
                "...BBBBBBBBFBF...",
                "....BBBFFHFF.....",
                "....BBBBB........",
                "........B........",
            }
        };

        public static readonly RoomPrefab Room41 = new RoomPrefab
        {
            Name = "Room41",
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Dirt|Jungle Plant Solid",
                "Undergrowth|Jungle Plant Solid",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Flower Bright",
                "Undergrowth|Jungle Grass",
                "Undergrowth|",
                "Dirt|Jungle Rock",
                "Dirt|Basilisk Baby",
                "Dirt|Basilisk",
                "Undergrowth|Basilisk Baby",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Plant",
                "Undergrowth|Jungle Ground Flowers",
            },
            Rows = new[]
            {
                "......AA......",
                "...ABAAACDA...",
                "..EFAGGHAAG...",
                ".BAAGAGGAAAAA.",
                ".AAEAAFGABAAA.",
                "AAGAGAGIAAAJA.",
                "AAAGAAAKAAIGLA",
                "GGAAAAAGGAAAGA",
                "AAGAGAAAEAAAA.",
                ".AAGAAAAAAAAG.",
                ".GMGAMHAAADGN.",
                "..AGAGHHGAAE..",
                "...NAAAGAAA...",
                "......ADAA....",
            }
        };

        public static readonly RoomPrefab Room42 = new RoomPrefab
        {
            Name = "Room42",
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Dirt|Jungle Plant Solid",
                "Dirt|Mask Hunter",
                "Dirt|Jungle Ground Flowers",
                "Dirt|Jungle Rock",
                "Dirt|Mask Warrior",
                "Undergrowth|Jungle Grass",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Jungle Plant",
                "Dirt|Jungle Flower Bright",
            },
            Rows = new[]
            {
                ".....AAAAA...",
                "...A.AAABAA..",
                "...AACAADAAA.",
                ".AEBAAFAAAAA.",
                ".AAFGAAAGAAA.",
                "ABBADAGAAAAAA",
                "BBBAABAABAABA",
                ".HBIIIABJABBA",
                ".BAAAAFGAKAA.",
                ".BAABAAAFBAB.",
                "..ABBAAAAAA..",
                "....BAAAAA...",
            }
        };

        public static readonly RoomPrefab Room43 = new RoomPrefab
        {
            Name = "Room43",
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Dirt|",
                "Undergrowth|",
                "Undergrowth|Basilisk Baby",
                "Dirt|Basilisk Baby",
                "Dirt|Jungle Flower Bright",
                "Dirt|Jungle Grass",
                "Dirt|Jungle Ground Flowers",
                "Undergrowth|Jungle Flower Bright",
                "Dirt|Jungle Rock",
                "Dirt|Jungle Plant Solid",
                "Dirt|Jungle Plant",
            },
            Rows = new[]
            {
                "......AAA.A.......",
                "....AAAABACB......",
                "...AABBBBAAABB....",
                "..AAAAAAAABBAAAA..",
                "..AADAAAAAEAAABA..",
                ".AAAAAAAABAAFAAAA.",
                ".AAAAGBAAABAAAAAG.",
                "GBAHADAAAAEAAAAAAA",
                "ABAABBBAAABAAAAAAA",
                "BBAIBAAAAAABAABAAA",
                ".BAABAAAAABAAAAAAA",
                ".BBJBAAAAAAAAABIC.",
                ".AAAAABAAAKABAAAA.",
                "..AAAAAAAAAABGAB..",
                "..AAFAADBAABIBBA..",
                "...AAAAAABBIBAB...",
                ".....KAGAAAAA.....",
                ".......AJ.........",
            }
        };

        public static readonly RoomPrefab[] Spawns = { Spawn1, Spawn2, Spawn3 };
        public static readonly RoomPrefab[] Bosses = { Boss1 };
        public static readonly RoomPrefab[] Rooms = { Room1, Room2, Room3, Room4, Room5, Room6, Room7, Room8, Room9, Room10, Room11, Room12, Room13, Room14, Room15, Room16, Room17, Room18, Room19, Room20, Room21, Room22, Room23, Room24, Room25, Room26, Room27, Room28, Room29, Room30, Room31, Room32, Room33, Room34, Room35, Room36, Room37, Room38, Room39, Room40, Room41, Room42, Room43 };
    }
}
