// The monsters that run on DoomedRuntime (their definitions are in logic/doomed/DoomedMonsters.cs).
// A hand-written Init of the same monster wins over its InitDoomed here.
using WorldServer.logic.doomed;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ DoomedMonsters = () => Behav()
            .InitDoomed("AbyssTreasureLavaBomb", DoomedSetup.State(DoomedMonsterDefs.M_AbyssTreasureLavaBomb), DoomedSetup.Drops("AbyssTreasureLavaBomb", DoomedMonsterDefs.M_AbyssTreasureLavaBomb))
            .InitDoomed("Actual Ent Ancient", DoomedSetup.State(DoomedMonsterDefs.M_Actual_Ent_Ancient), DoomedSetup.Drops("Actual Ent Ancient", DoomedMonsterDefs.M_Actual_Ent_Ancient))
            .InitDoomed("Actual Ghost King", DoomedSetup.State(DoomedMonsterDefs.M_Actual_Ghost_King), DoomedSetup.Drops("Actual Ghost King", DoomedMonsterDefs.M_Actual_Ghost_King))
            .InitDoomed("Actual Greater Nature Sprite", DoomedSetup.State(DoomedMonsterDefs.M_Actual_Greater_Nature_Sprite), DoomedSetup.Drops("Actual Greater Nature Sprite", DoomedMonsterDefs.M_Actual_Greater_Nature_Sprite))
            .InitDoomed("Actual Lich", DoomedSetup.State(DoomedMonsterDefs.M_Actual_Lich), DoomedSetup.Drops("Actual Lich", DoomedMonsterDefs.M_Actual_Lich))
            .InitDoomed("April Fools Chicken", DoomedSetup.State(DoomedMonsterDefs.M_April_Fools_Chicken), DoomedSetup.Drops("April Fools Chicken", DoomedMonsterDefs.M_April_Fools_Chicken))
            .InitDoomed("April Fools Egg", DoomedSetup.State(DoomedMonsterDefs.M_April_Fools_Egg), DoomedSetup.Drops("April Fools Egg", DoomedMonsterDefs.M_April_Fools_Egg))
            .InitDoomed("Birdman", DoomedSetup.State(DoomedMonsterDefs.M_Birdman), DoomedSetup.Drops("Birdman", DoomedMonsterDefs.M_Birdman))
            .InitDoomed("Birdman Chief", DoomedSetup.State(DoomedMonsterDefs.M_Birdman_Chief), DoomedSetup.Drops("Birdman Chief", DoomedMonsterDefs.M_Birdman_Chief))
            .InitDoomed("Black Dragon God", DoomedSetup.State(DoomedMonsterDefs.M_Black_Dragon_God), DoomedSetup.Drops("Black Dragon God", DoomedMonsterDefs.M_Black_Dragon_God))
            .InitDoomed("Black Herding Sheep", DoomedSetup.State(DoomedMonsterDefs.M_Black_Herding_Sheep), DoomedSetup.Drops("Black Herding Sheep", DoomedMonsterDefs.M_Black_Herding_Sheep))
            .InitDoomed("Blue Dragon God", DoomedSetup.State(DoomedMonsterDefs.M_Blue_Dragon_God), DoomedSetup.Drops("Blue Dragon God", DoomedMonsterDefs.M_Blue_Dragon_God))
            .InitDoomed("Blue Forest Wisp", DoomedSetup.State(DoomedMonsterDefs.M_Blue_Forest_Wisp), DoomedSetup.Drops("Blue Forest Wisp", DoomedMonsterDefs.M_Blue_Forest_Wisp))
            .InitDoomed("Blue Guardian Wisp", DoomedSetup.State(DoomedMonsterDefs.M_Blue_Guardian_Wisp), DoomedSetup.Drops("Blue Guardian Wisp", DoomedMonsterDefs.M_Blue_Guardian_Wisp))
            .InitDoomed("Blue Satellite", DoomedSetup.State(DoomedMonsterDefs.M_Blue_Satellite), DoomedSetup.Drops("Blue Satellite", DoomedMonsterDefs.M_Blue_Satellite))
            .InitDoomed("Blue Swarm Masters", DoomedSetup.State(DoomedMonsterDefs.M_Blue_Swarm_Masters), DoomedSetup.Drops("Blue Swarm Masters", DoomedMonsterDefs.M_Blue_Swarm_Masters))
            .InitDoomed("Blue Swarm Minions", DoomedSetup.State(DoomedMonsterDefs.M_Blue_Swarm_Minions), DoomedSetup.Drops("Blue Swarm Minions", DoomedMonsterDefs.M_Blue_Swarm_Minions))
            .InitDoomed("Bonegrind the Butcher", DoomedSetup.State(DoomedMonsterDefs.M_Bonegrind_the_Butcher), DoomedSetup.Drops("Bonegrind the Butcher", DoomedMonsterDefs.M_Bonegrind_the_Butcher))
            .InitDoomed("Butcher", DoomedSetup.State(DoomedMonsterDefs.M_Butcher), DoomedSetup.Drops("Butcher", DoomedMonsterDefs.M_Butcher))
            .InitDoomed("Christmas Present", DoomedSetup.State(DoomedMonsterDefs.M_Christmas_Present), DoomedSetup.Drops("Christmas Present", DoomedMonsterDefs.M_Christmas_Present))
            .InitDoomed("Clockwork Golem", DoomedSetup.State(DoomedMonsterDefs.M_Clockwork_Golem), DoomedSetup.Drops("Clockwork Golem", DoomedMonsterDefs.M_Clockwork_Golem))
            .InitDoomed("Crawler", DoomedSetup.State(DoomedMonsterDefs.M_Crawler), DoomedSetup.Drops("Crawler", DoomedMonsterDefs.M_Crawler))
            .InitDoomed("Darkness Golem", DoomedSetup.State(DoomedMonsterDefs.M_Darkness_Golem), DoomedSetup.Drops("Darkness Golem", DoomedMonsterDefs.M_Darkness_Golem))
            .InitDoomed("Deathmage", DoomedSetup.State(DoomedMonsterDefs.M_Deathmage), DoomedSetup.Drops("Deathmage", DoomedMonsterDefs.M_Deathmage))
            .InitDoomed("Demon", DoomedSetup.State(DoomedMonsterDefs.M_Demon), DoomedSetup.Drops("Demon", DoomedMonsterDefs.M_Demon))
            .InitDoomed("Demon Warrior", DoomedSetup.State(DoomedMonsterDefs.M_Demon_Warrior), DoomedSetup.Drops("Demon Warrior", DoomedMonsterDefs.M_Demon_Warrior))
            .InitDoomed("Earth Golem", DoomedSetup.State(DoomedMonsterDefs.M_Earth_Golem), DoomedSetup.Drops("Earth Golem", DoomedMonsterDefs.M_Earth_Golem))
            .InitDoomed("East Tutorial Gun", DoomedSetup.State(DoomedMonsterDefs.M_East_Tutorial_Gun), DoomedSetup.Drops("East Tutorial Gun", DoomedMonsterDefs.M_East_Tutorial_Gun))
            .InitDoomed("Elder Green Dragon God", DoomedSetup.State(DoomedMonsterDefs.M_Elder_Green_Dragon_God), DoomedSetup.Drops("Elder Green Dragon God", DoomedMonsterDefs.M_Elder_Green_Dragon_God))
            .InitDoomed("Elder Red Spider", DoomedSetup.State(DoomedMonsterDefs.M_Elder_Red_Spider), DoomedSetup.Drops("Elder Red Spider", DoomedMonsterDefs.M_Elder_Red_Spider))
            .InitDoomed("Elder Tree", DoomedSetup.State(DoomedMonsterDefs.M_Elder_Tree), DoomedSetup.Drops("Elder Tree", DoomedMonsterDefs.M_Elder_Tree))
            .InitDoomed("Elder Tree Roots", DoomedSetup.State(DoomedMonsterDefs.M_Elder_Tree_Roots), DoomedSetup.Drops("Elder Tree Roots", DoomedMonsterDefs.M_Elder_Tree_Roots))
            .InitDoomed("Ent", DoomedSetup.State(DoomedMonsterDefs.M_Ent), DoomedSetup.Drops("Ent", DoomedMonsterDefs.M_Ent))
            .InitDoomed("Ent Ancient", DoomedSetup.State(DoomedMonsterDefs.M_Ent_Ancient), DoomedSetup.Drops("Ent Ancient", DoomedMonsterDefs.M_Ent_Ancient))
            .InitDoomed("Ent Minion", DoomedSetup.State(DoomedMonsterDefs.M_Ent_Minion), DoomedSetup.Drops("Ent Minion", DoomedMonsterDefs.M_Ent_Minion))
            .InitDoomed("Ent Sapling", DoomedSetup.State(DoomedMonsterDefs.M_Ent_Sapling), DoomedSetup.Drops("Ent Sapling", DoomedMonsterDefs.M_Ent_Sapling))
            .InitDoomed("Evil Chicken", DoomedSetup.State(DoomedMonsterDefs.M_Evil_Chicken), DoomedSetup.Drops("Evil Chicken", DoomedMonsterDefs.M_Evil_Chicken))
            .InitDoomed("Evil Chicken God", DoomedSetup.State(DoomedMonsterDefs.M_Evil_Chicken_God), DoomedSetup.Drops("Evil Chicken God", DoomedMonsterDefs.M_Evil_Chicken_God))
            .InitDoomed("Evil Chicken Minion", DoomedSetup.State(DoomedMonsterDefs.M_Evil_Chicken_Minion), DoomedSetup.Drops("Evil Chicken Minion", DoomedMonsterDefs.M_Evil_Chicken_Minion))
            .InitDoomed("Fire Golem", DoomedSetup.State(DoomedMonsterDefs.M_Fire_Golem), DoomedSetup.Drops("Fire Golem", DoomedMonsterDefs.M_Fire_Golem))
            .InitDoomed("Ghost King", DoomedSetup.State(DoomedMonsterDefs.M_Ghost_King), DoomedSetup.Drops("Ghost King", DoomedMonsterDefs.M_Ghost_King))
            .InitDoomed("Ghost Master", DoomedSetup.State(DoomedMonsterDefs.M_Ghost_Master), DoomedSetup.Drops("Ghost Master", DoomedMonsterDefs.M_Ghost_Master))
            .InitDoomed("Giant Herding Sheep", DoomedSetup.State(DoomedMonsterDefs.M_Giant_Herding_Sheep), DoomedSetup.Drops("Giant Herding Sheep", DoomedMonsterDefs.M_Giant_Herding_Sheep))
            .InitDoomed("Gray Satellite 1", DoomedSetup.State(DoomedMonsterDefs.M_Gray_Satellite_1), DoomedSetup.Drops("Gray Satellite 1", DoomedMonsterDefs.M_Gray_Satellite_1))
            .InitDoomed("Gray Satellite 2", DoomedSetup.State(DoomedMonsterDefs.M_Gray_Satellite_2), DoomedSetup.Drops("Gray Satellite 2", DoomedMonsterDefs.M_Gray_Satellite_2))
            .InitDoomed("Gray Satellite 3", DoomedSetup.State(DoomedMonsterDefs.M_Gray_Satellite_3), DoomedSetup.Drops("Gray Satellite 3", DoomedMonsterDefs.M_Gray_Satellite_3))
            .InitDoomed("Greater Nature Sprite", DoomedSetup.State(DoomedMonsterDefs.M_Greater_Nature_Sprite), DoomedSetup.Drops("Greater Nature Sprite", DoomedMonsterDefs.M_Greater_Nature_Sprite))
            .InitDoomed("Green Dragon God", DoomedSetup.State(DoomedMonsterDefs.M_Green_Dragon_God), DoomedSetup.Drops("Green Dragon God", DoomedMonsterDefs.M_Green_Dragon_God))
            .InitDoomed("Green Forest Wisp", DoomedSetup.State(DoomedMonsterDefs.M_Green_Forest_Wisp), DoomedSetup.Drops("Green Forest Wisp", DoomedMonsterDefs.M_Green_Forest_Wisp))
            .InitDoomed("Green Guardian Wisp", DoomedSetup.State(DoomedMonsterDefs.M_Green_Guardian_Wisp), DoomedSetup.Drops("Green Guardian Wisp", DoomedMonsterDefs.M_Green_Guardian_Wisp))
            .InitDoomed("Green Satellite", DoomedSetup.State(DoomedMonsterDefs.M_Green_Satellite), DoomedSetup.Drops("Green Satellite", DoomedMonsterDefs.M_Green_Satellite))
            .InitDoomed("Haunted Spirit", DoomedSetup.State(DoomedMonsterDefs.M_Haunted_Spirit), DoomedSetup.Drops("Haunted Spirit", DoomedMonsterDefs.M_Haunted_Spirit))
            .InitDoomed("Hell Hound", DoomedSetup.State(DoomedMonsterDefs.M_Hell_Hound), DoomedSetup.Drops("Hell Hound", DoomedMonsterDefs.M_Hell_Hound))
            .InitDoomed("Herding Sheep", DoomedSetup.State(DoomedMonsterDefs.M_Herding_Sheep), DoomedSetup.Drops("Herding Sheep", DoomedMonsterDefs.M_Herding_Sheep))
            .InitDoomed("Imp", DoomedSetup.State(DoomedMonsterDefs.M_Imp), DoomedSetup.Drops("Imp", DoomedMonsterDefs.M_Imp))
            .InitDoomed("Jackal Priest", DoomedSetup.State(DoomedMonsterDefs.M_Jackal_Priest), DoomedSetup.Drops("Jackal Priest", DoomedMonsterDefs.M_Jackal_Priest))
            .InitDoomed("Kitchen Guard", DoomedSetup.State(DoomedMonsterDefs.M_Kitchen_Guard), DoomedSetup.Drops("Kitchen Guard", DoomedMonsterDefs.M_Kitchen_Guard))
            .InitDoomed("Large Ghost", DoomedSetup.State(DoomedMonsterDefs.M_Large_Ghost), DoomedSetup.Drops("Large Ghost", DoomedMonsterDefs.M_Large_Ghost))
            .InitDoomed("Lich", DoomedSetup.State(DoomedMonsterDefs.M_Lich), DoomedSetup.Drops("Lich", DoomedMonsterDefs.M_Lich))
            .InitDoomed("Mad Gas Controller", DoomedSetup.State(DoomedMonsterDefs.M_Mad_Gas_Controller), DoomedSetup.Drops("Mad Gas Controller", DoomedMonsterDefs.M_Mad_Gas_Controller))
            .InitDoomed("Medium Ghost", DoomedSetup.State(DoomedMonsterDefs.M_Medium_Ghost), DoomedSetup.Drops("Medium Ghost", DoomedMonsterDefs.M_Medium_Ghost))
            .InitDoomed("Mega Sheep", DoomedSetup.State(DoomedMonsterDefs.M_Mega_Sheep), DoomedSetup.Drops("Mega Sheep", DoomedMonsterDefs.M_Mega_Sheep))
            .InitDoomed("Mega Sheep Minion", DoomedSetup.State(DoomedMonsterDefs.M_Mega_Sheep_Minion), DoomedSetup.Drops("Mega Sheep Minion", DoomedMonsterDefs.M_Mega_Sheep_Minion))
            .InitDoomed("Metal Golem", DoomedSetup.State(DoomedMonsterDefs.M_Metal_Golem), DoomedSetup.Drops("Metal Golem", DoomedMonsterDefs.M_Metal_Golem))
            .InitDoomed("Mummy", DoomedSetup.State(DoomedMonsterDefs.M_Mummy), DoomedSetup.Drops("Mummy", DoomedMonsterDefs.M_Mummy))
            .InitDoomed("Mummy King", DoomedSetup.State(DoomedMonsterDefs.M_Mummy_King), DoomedSetup.Drops("Mummy King", DoomedMonsterDefs.M_Mummy_King))
            .InitDoomed("Mummy Pharaoh", DoomedSetup.State(DoomedMonsterDefs.M_Mummy_Pharaoh), DoomedSetup.Drops("Mummy Pharaoh", DoomedMonsterDefs.M_Mummy_Pharaoh))
            .InitDoomed("Native Ent God", DoomedSetup.State(DoomedMonsterDefs.M_Native_Ent_God), DoomedSetup.Drops("Native Ent God", DoomedMonsterDefs.M_Native_Ent_God))
            .InitDoomed("Native White Demon", DoomedSetup.State(DoomedMonsterDefs.M_Native_White_Demon), DoomedSetup.Drops("Native White Demon", DoomedMonsterDefs.M_Native_White_Demon))
            .InitDoomed("North Tutorial Gun", DoomedSetup.State(DoomedMonsterDefs.M_North_Tutorial_Gun), DoomedSetup.Drops("North Tutorial Gun", DoomedMonsterDefs.M_North_Tutorial_Gun))
            .InitDoomed("Oasis Creature", DoomedSetup.State(DoomedMonsterDefs.M_Oasis_Creature), DoomedSetup.Drops("Oasis Creature", DoomedMonsterDefs.M_Oasis_Creature))
            .InitDoomed("Oasis Giant", DoomedSetup.State(DoomedMonsterDefs.M_Oasis_Giant), DoomedSetup.Drops("Oasis Giant", DoomedMonsterDefs.M_Oasis_Giant))
            .InitDoomed("Oasis Monster", DoomedSetup.State(DoomedMonsterDefs.M_Oasis_Monster), DoomedSetup.Drops("Oasis Monster", DoomedMonsterDefs.M_Oasis_Monster))
            .InitDoomed("Oasis Ruler", DoomedSetup.State(DoomedMonsterDefs.M_Oasis_Ruler), DoomedSetup.Drops("Oasis Ruler", DoomedMonsterDefs.M_Oasis_Ruler))
            .InitDoomed("Oasis Soldier", DoomedSetup.State(DoomedMonsterDefs.M_Oasis_Soldier), DoomedSetup.Drops("Oasis Soldier", DoomedMonsterDefs.M_Oasis_Soldier))
            .InitDoomed("Oryx the Birthday God", DoomedSetup.State(DoomedMonsterDefs.M_Oryx_the_Birthday_God), DoomedSetup.Drops("Oryx the Birthday God", DoomedMonsterDefs.M_Oryx_the_Birthday_God))
            .InitDoomed("Paper Golem", DoomedSetup.State(DoomedMonsterDefs.M_Paper_Golem), DoomedSetup.Drops("Paper Golem", DoomedMonsterDefs.M_Paper_Golem))
            .InitDoomed("Phoenix Egg", DoomedSetup.State(DoomedMonsterDefs.M_Phoenix_Egg), DoomedSetup.Drops("Phoenix Egg", DoomedMonsterDefs.M_Phoenix_Egg))
            .InitDoomed("Phoenix Lord", DoomedSetup.State(DoomedMonsterDefs.M_Phoenix_Lord), DoomedSetup.Drops("Phoenix Lord", DoomedMonsterDefs.M_Phoenix_Lord))
            .InitDoomed("Phoenix Reborn", DoomedSetup.State(DoomedMonsterDefs.M_Phoenix_Reborn), DoomedSetup.Drops("Phoenix Reborn", DoomedMonsterDefs.M_Phoenix_Reborn))
            .InitDoomed("Phylactery Bearer", DoomedSetup.State(DoomedMonsterDefs.M_Phylactery_Bearer), DoomedSetup.Drops("Phylactery Bearer", DoomedMonsterDefs.M_Phylactery_Bearer))
            .InitDoomed("Red Balloon", DoomedSetup.State(DoomedMonsterDefs.M_Red_Balloon), DoomedSetup.Drops("Red Balloon", DoomedMonsterDefs.M_Red_Balloon))
            .InitDoomed("Red Demon", DoomedSetup.State(DoomedMonsterDefs.M_Red_Demon), DoomedSetup.Drops("Red Demon", DoomedMonsterDefs.M_Red_Demon))
            .InitDoomed("Red Forest Wisp", DoomedSetup.State(DoomedMonsterDefs.M_Red_Forest_Wisp), DoomedSetup.Drops("Red Forest Wisp", DoomedMonsterDefs.M_Red_Forest_Wisp))
            .InitDoomed("Red Guardian Wisp", DoomedSetup.State(DoomedMonsterDefs.M_Red_Guardian_Wisp), DoomedSetup.Drops("Red Guardian Wisp", DoomedMonsterDefs.M_Red_Guardian_Wisp))
            .InitDoomed("Red Satellite", DoomedSetup.State(DoomedMonsterDefs.M_Red_Satellite), DoomedSetup.Drops("Red Satellite", DoomedMonsterDefs.M_Red_Satellite))
            .InitDoomed("Red Swarm Masters", DoomedSetup.State(DoomedMonsterDefs.M_Red_Swarm_Masters), DoomedSetup.Drops("Red Swarm Masters", DoomedMonsterDefs.M_Red_Swarm_Masters))
            .InitDoomed("Red Swarm Minions", DoomedSetup.State(DoomedMonsterDefs.M_Red_Swarm_Minions), DoomedSetup.Drops("Red Swarm Minions", DoomedMonsterDefs.M_Red_Swarm_Minions))
            .InitDoomed("Regular Zombie", DoomedSetup.State(DoomedMonsterDefs.M_Regular_Zombie), DoomedSetup.Drops("Regular Zombie", DoomedMonsterDefs.M_Regular_Zombie))
            .InitDoomed("Skeleton", DoomedSetup.State(DoomedMonsterDefs.M_Skeleton), DoomedSetup.Drops("Skeleton", DoomedMonsterDefs.M_Skeleton))
            .InitDoomed("Skeleton King", DoomedSetup.State(DoomedMonsterDefs.M_Skeleton_King), DoomedSetup.Drops("Skeleton King", DoomedMonsterDefs.M_Skeleton_King))
            .InitDoomed("Skeleton Mage", DoomedSetup.State(DoomedMonsterDefs.M_Skeleton_Mage), DoomedSetup.Drops("Skeleton Mage", DoomedMonsterDefs.M_Skeleton_Mage))
            .InitDoomed("Skeleton Swordsman", DoomedSetup.State(DoomedMonsterDefs.M_Skeleton_Swordsman), DoomedSetup.Drops("Skeleton Swordsman", DoomedMonsterDefs.M_Skeleton_Swordsman))
            .InitDoomed("Skeleton Veteran", DoomedSetup.State(DoomedMonsterDefs.M_Skeleton_Veteran), DoomedSetup.Drops("Skeleton Veteran", DoomedMonsterDefs.M_Skeleton_Veteran))
            .InitDoomed("Small Ghost", DoomedSetup.State(DoomedMonsterDefs.M_Small_Ghost), DoomedSetup.Drops("Small Ghost", DoomedMonsterDefs.M_Small_Ghost))
            .InitDoomed("South Tutorial Gun", DoomedSetup.State(DoomedMonsterDefs.M_South_Tutorial_Gun), DoomedSetup.Drops("South Tutorial Gun", DoomedMonsterDefs.M_South_Tutorial_Gun))
            .InitDoomed("Speedy Zombie", DoomedSetup.State(DoomedMonsterDefs.M_Speedy_Zombie), DoomedSetup.Drops("Speedy Zombie", DoomedMonsterDefs.M_Speedy_Zombie))
            .InitDoomed("Suit of Armor", DoomedSetup.State(DoomedMonsterDefs.M_Suit_of_Armor), DoomedSetup.Drops("Suit of Armor", DoomedMonsterDefs.M_Suit_of_Armor))
            .InitDoomed("Suit of Armor Sm", DoomedSetup.State(DoomedMonsterDefs.M_Suit_of_Armor_Sm), DoomedSetup.Drops("Suit of Armor Sm", DoomedMonsterDefs.M_Suit_of_Armor_Sm))
            .InitDoomed("Tank Zombie", DoomedSetup.State(DoomedMonsterDefs.M_Tank_Zombie), DoomedSetup.Drops("Tank Zombie", DoomedMonsterDefs.M_Tank_Zombie))
            .InitDoomed("Thessal Summoner", DoomedSetup.State(DoomedMonsterDefs.M_Thessal_Summoner), DoomedSetup.Drops("Thessal Summoner", DoomedMonsterDefs.M_Thessal_Summoner))
            .InitDoomed("Turkey God", DoomedSetup.State(DoomedMonsterDefs.M_Turkey_God), DoomedSetup.Drops("Turkey God", DoomedMonsterDefs.M_Turkey_God))
            .InitDoomed("West Tutorial Gun", DoomedSetup.State(DoomedMonsterDefs.M_West_Tutorial_Gun), DoomedSetup.Drops("West Tutorial Gun", DoomedMonsterDefs.M_West_Tutorial_Gun))
            .InitDoomed("Wisp Queen", DoomedSetup.State(DoomedMonsterDefs.M_Wisp_Queen), DoomedSetup.Drops("Wisp Queen", DoomedMonsterDefs.M_Wisp_Queen))
            .InitDoomed("Yellow Swarm Masters", DoomedSetup.State(DoomedMonsterDefs.M_Yellow_Swarm_Masters), DoomedSetup.Drops("Yellow Swarm Masters", DoomedMonsterDefs.M_Yellow_Swarm_Masters))
            .InitDoomed("Yellow Swarm Minions", DoomedSetup.State(DoomedMonsterDefs.M_Yellow_Swarm_Minions), DoomedSetup.Drops("Yellow Swarm Minions", DoomedMonsterDefs.M_Yellow_Swarm_Minions))
            .InitDoomed("Zombie", DoomedSetup.State(DoomedMonsterDefs.M_Zombie), DoomedSetup.Drops("Zombie", DoomedMonsterDefs.M_Zombie))
            .InitDoomed("Zombie of Draconis", DoomedSetup.State(DoomedMonsterDefs.M_Zombie_of_Draconis), DoomedSetup.Drops("Zombie of Draconis", DoomedMonsterDefs.M_Zombie_of_Draconis));

        // Elder monsters that share the behaviour of their regular version
        // (applied by Initialize once every behaviour is registered)
        private static readonly (string Elder, string Regular)[] DoomedAliases =
        {
            ("Elder Armor Guard", "Armor Guard"),
            ("Elder Captain Summoner", "Captain Summoner"),
            ("Elder Coffin Creature", "Coffin Creature"),
            ("Elder Deep Sea Beast Spawner", "Deep Sea Beast Spawner"),
            ("Elder Fishman", "Fishman"),
            ("Elder Ghost of Roger", "Ghost of Roger"),
            ("Elder GhostShip Rat", "GhostShip Rat"),
            ("Elder Hellhound", "Hellhound"),
            ("Elder Ice Sprite", "Ice Sprite"),
            ("Elder Lair Ghost Archer", "Lair Ghost Archer"),
            ("Elder Lair Ghost Knight", "Lair Ghost Knight"),
            ("Elder Lair Ghost Mage", "Lair Ghost Mage"),
            ("Elder Lair Ghost Paladin", "Lair Ghost Paladin"),
            ("Elder Lair Ghost Rogue", "Lair Ghost Rogue"),
            ("Elder Lesser Bald Vampire", "Lesser Bald Vampire"),
            ("Elder Lil' Ghost Pirate", "Lil' Ghost Pirate"),
            ("Elder Lost Soul", "Lost Soul"),
            ("Elder Magic Sprite", "Magic Sprite"),
            ("Elder Native White Demon", "Native White Demon"),
            ("Elder Nosferatu", "Nosferatu"),
            ("Elder RockBomb", "RockBomb"),
            ("Elder School of Ghostfish", "School of Ghostfish"),
            ("Elder Snakepit Button", "Snakepit Button"),
            ("Elder Snakepit Dart Thrower", "Snakepit Dart Thrower"),
            ("Elder Snakepit Guard Spawner", "Snakepit Guard Spawner"),
            ("Elder Vampire Bat Swarmer", "Vampire Bat Swarmer"),
            ("Elder Violent Spirit", "Violent Spirit"),
            ("Elder Zombie Pirate Jr", "Zombie Pirate Jr"),
            ("Elder Zombie Pirate Sr", "Zombie Pirate Sr"),
        };
    }
}
