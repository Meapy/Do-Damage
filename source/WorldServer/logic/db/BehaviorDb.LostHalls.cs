using Shared.resources;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;

namespace WorldServer.logic
{
    partial class BehaviorDb
    {
        private _ LostHalls = () => LostHallsBehaviours(Behav(), false);
        private _ ElderLostHalls = () => LostHallsBehaviours(Behav(), true);

        // The Marble Colossus and what it brings into its fight, and the same of the Elder Lost Halls.
        // The fight itself is in ColossusFights.cs (the Elder one's own part too, its Reckoning), the
        // rest of the halls in BehaviorDb.LostHallsRooms.cs.
        private static Ctor LostHallsBehaviours(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            MobDrops ElderLoot(double threshold, params MobDrops[] drops) => new Threshold(threshold, elder ? drops : new MobDrops[0]);

            return db
            // LostHallsWorld brings it once the Marble Defender has fallen; where it falls it leaves the
            // tear into the Void
            .Init(E("LH Marble Colossus"),
                new State(
                    // 3 tiles west: the tear into the Void (and with a vial its portal) is where the
                    // Colossus was raised, which is where it falls
                    new DropPortalOnDeath("Realm Portal", 100, 0, XAdjustment: -3),
                    // the regular Colossus leads on to the Elder Lost Halls half the time
                    new DropPortalOnDeath("Elder Lost Halls Portal", elder ? 0 : 0.5, xAdjustment: 3, timeout: 120),
                    // the Elder version gains less health per extra player: its base is far higher
                    new ScaleHP2(elder ? 15 : 20),
                    // the room is round, 31 tiles across and centred on where it rises: it can't
                    // follow anyone out through the doors, however it moves
                    new StayInRoom(12),
                    new MarbleColossusFight()
                ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Life", 1),
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Defense", 1)
                ),
                // 3% of the damage: more stat potions and its own items, at Oryx 3's rates
                new Threshold(0.03,
                    new ItemLoot("Potion of Speed", 0.5),
                    new ItemLoot("Potion of Dexterity", 0.5),
                    new ItemLoot("Potion of Vitality", 0.5),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("Ring of Decades", 0.02),
                    new ItemLoot("Magical Lodestone", 0.0075),
                    new ItemLoot("Mark of the Marble Colossus", 0.02),
                    new ItemLoot("Sword of the Colossus", elder ? 0.008 : 0.004),
                    new ItemLoot("Breastplate of New Life", elder ? 0.008 : 0.004),
                    new ItemLoot("Marble Seal", elder ? 0.008 : 0.004)
                ),
                ElderLoot(0.03,
                    new ItemLoot("Lodestone of the Halls", 0.005),
                    new ItemLoot("Potion of Max Defense", 0.025),
                    new ItemLoot("Elder Lost Halls Key", 0.01),
                    new TierLoot(14, ItemType.Weapon, 0.1),
                    new TierLoot(15, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Ability, 0.03),
                    new TierLoot(7, ItemType.Ring, 0.03)
                ),
                // 5% of the damage: the gear
                new Threshold(0.05,
                    new ItemLoot("Angel Generator", 0.01),
                    new TierLoot(13, ItemType.Weapon, 0.12),
                    new TierLoot(14, ItemType.Weapon, 0.04),
                    new TierLoot(13, ItemType.Armor, 0.08),
                    new TierLoot(14, ItemType.Armor, 0.08),
                    new TierLoot(15, ItemType.Armor, 0.015),
                    new TierLoot(6, ItemType.Ability, 0.12),
                    new TierLoot(6, ItemType.Ring, 0.12),
                    new TierLoot(7, ItemType.Ability, 0.006),
                    new TierLoot(7, ItemType.Ring, 0.006)
                )
            )
            // at the corners of its room, every 35 seconds
            .Init(E("LH Colossus Pillar"), new State(new ColossusPillar()))
            .Init(E("LH Marble Colossus Laser A"), new State())
            .Init(E("LH Marble Colossus Laser B"), new State())
            // rocks 1 to 9 crack beside a player; 10 to 14 circle in a colour that changes
            .Init(E("LH Colossus Rock 1"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 2"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 3"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 4"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 5"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 6"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 7"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 8"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 9"), new State(new PopRock()))
            .Init(E("LH Colossus Rock 10"), new State(new ColouredRock()))
            .Init(E("LH Colossus Rock 11"), new State(new ColouredRock()))
            .Init(E("LH Colossus Rock 12"), new State(new ColouredRock()))
            .Init(E("LH Colossus Rock 13"), new State(new ColouredRock()))
            .Init(E("LH Colossus Rock 14"), new State(new ColouredRock()))
            // nothing hurts the Colossus while a core of its phase is left
            .Init(E("LH Marble Core 1"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 2"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 3"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 4"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 5"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 6"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 7"), new State(new MarbleCore()))
            .Init(E("LH Marble Core 8"), new State(new MarbleCore()))
            ;
        }
    }
}
