namespace Shared.resources
{
    public enum TileRegion
    {
        None,
        Spawn,
        Realm_Portals,
        Store_1,
        Store_2,
        Store_3,
        Store_4,
        Store_5,
        Store_6,
        Vault,
        Loot,
        Defender,
        Hallway,
        Enemy,
        Hallway_1,
        Hallway_2,
        Hallway_3,
        Store_7,
        Store_8,
        Store_9,
        Gifting_Chest,
        Store_10,
        Store_11,
        Store_12,
        Store_13,
        Store_14,
        Store_15,
        Store_16,
        Store_17,
        Store_18,
        Store_19,
        Store_20,
        Store_21,
        Store_22,
        Store_23,
        Store_24,
        PetRegion,
        Outside_Arena,
        Item_Spawn_Point,
        Arena_Central_Spawn,
        Arena_Edge_Spawn,
        Store_25,
        Store_26,
        Store_27,
        Store_28,
        Store_29,
        Store_30,
        Store_31,
        Store_32,
        Store_33,
        Store_34,
        Store_35,
        Store_36,
        Store_37,
        Store_38,
        Store_39,
        Store_40,
        Guild_Shop,
        Special_Chest,
        // the Nexus's market square: stalls showing Marketplace listings (MarketStalls)
        Market_Stall,
        // where the Nexus's Realm 2 portal opens (RealmPortalMonitor)
        Realm2_Portal,
        // where the Nexus's villagers walk to and stop (NexusVillagers)
        Nexus_Waypoint,
        // the Stair Tower's (StairTowerWorld): a floor's boss, and the door its death opens
        Tower_Boss,
        Tower_Door,
        // where the Nexus's own people and things stand, one tile each, so every Nexus map
        // (tools/build_nexus.py, build_nexus_islands.py) places them itself: the Support Bot and
        // its dungeon portal (NexusGuide), the quest givers (QuestGivers), the Market Broker (and
        // the middle of the square the market's NPCs walk, NexusVillagers), the changers' and the
        // twins' grounds (NexusVillagers), the Arena's portal (DoomedWorlds.AddNexusPortals)
        Nexus_Bot,
        Nexus_Dungeon,
        Nexus_Tinkerer,
        Nexus_Chronicler,
        Nexus_Herald,
        Nexus_Broker,
        Nexus_Name_Changer,
        Nexus_Character_Changer,
        Nexus_Twins,
        Arena_Portal,
        // the islands' bar (NexusBar): the barman's spot, and the floor of his bar
        Nexus_Barman,
        Nexus_Bar,
        // the Warcaller (community.Warcaller), where a Nexus map puts him (the islands' Arena
        // court); without it he stands where the garden has him
        Nexus_Warcaller,
        // the pet pen east of the Arena court (PetPen): the Pen Keeper's spot, and the pen's floor,
        // where pets wander
        Nexus_Pen_Keeper,
        Nexus_Pet_Pen,
        // the Crucible's portal (DoomedWorlds.AddCruciblePortal), across Realm 2's vortex from the
        // Arena's pit
        Crucible_Portal,
        // the Crucible's ways up between its floors (tools/build_crucible.py), taken away until the
        // climb gets to them (CrucibleWorld)
        Crucible_Way,
        // the vault's Hard Mode court: where its chests stand (VaultWorld, HardVault)
        Hard_Vault,
        // and at the end of its path: the reward chest of the Hard Mode character visiting
        Hard_Reward
    }
}
