namespace WorldServer.core.net.stats
{
    public enum StatDataType : byte
    {
        MaximumHealth = 0,
        Health = 1,
        Size = 2,
        MaximumMana = 3,
        Mana = 4,
        ExperienceGoal = 5,
        Experience = 6,
        Level = 7,
        Inventory0 = 8,
        Inventory1 = 9,
        Inventory2 = 10,
        Inventory3 = 11,
        Inventory4 = 12,
        Inventory5 = 13,
        Inventory6 = 14,
        Inventory7 = 15,
        Inventory8 = 16,
        Inventory9 = 17,
        Inventory10 = 18,
        Inventory11 = 19,
        Attack = 20,
        Defense = 21,
        Speed = 22,
        Vitality = 26,
        Wisdom = 27,
        Dexterity = 28,
        ConditionBatch1 = 29,
        Stars = 30,
        Name = 31,
        Texture1 = 32,
        Texture2 = 33,
        MerchandiseType = 34,
        Credits = 35,
        MerchandisePrice = 36,
        PortalUsable = 37,
        AccountId = 38,
        CurrentFame = 39,
        MerchandiseCurrency = 40,
        ObjectConnection = 41,
        MerchandiseCount = 42,
        MerchandiseMinsLeft = 43,
        MerchandiseDiscount = 44,
        MerchandiseRankReq = 45,
        HealthBoost = 46,
        ManaBoost = 47,
        AttackBonus = 48,
        DefenseBonus = 49,
        SpeedBonus = 50,
        VitalityBonus = 51,
        WisdomBonus = 52,
        DexterityBonus = 53,
        OwnerAccountId = 54,
        NameChangerStar = 55,
        NameChosen = 56,
        Fame = 57,
        FameGoal = 58,
        Glow = 59,
        Sink = 60,
        AltTextureIndex = 61,
        GuildName = 62,
        GuildRank = 63,
        OxygenBar = 64,
        HealthStackCount = 65,
        MagicStackCount = 66,
        BackPack0 = 67,
        BackPack1 = 68,
        BackPack2 = 69,
        BackPack3 = 70,
        BackPack4 = 71,
        BackPack5 = 72,
        BackPack6 = 73,
        BackPack7 = 74,
        HasBackpack = 75,
        Skin = 76,
        Rank = 77,
        LDBoostTime = 78,
        BaseStat = 79,
        // the Father's ward (Player.Ward.cs): the points of damage it still takes before health, and
        // how many it had when raised (the grey bar over the HP bar is the one against the other);
        // sent to everyone. An older client ignores them.
        Ward = 80,
        WardMax = 81,
        ColorChat = 113,
        ColorNameChat = 114,
        GlowEnemy = 115,
        XPBoost = 116,
        XPBoostTime = 117,
        Admin = 118,
        ConditionBatch2 = 120,
        PartyId = 121,
        InventoryData0 = 122,
        InventoryData1 = 123,
        InventoryData2 = 124,
        InventoryData3 = 125,
        InventoryData4 = 126,
        InventoryData5 = 127,
        InventoryData6 = 128,
        InventoryData7 = 129,
        InventoryData8 = 130,
        InventoryData9 = 131,
        InventoryData10 = 132,
        InventoryData11 = 133,
        BackPackData0 = 134,
        BackPackData1 = 135,
        BackPackData2 = 136,
        BackPackData3 = 137,
        BackPackData4 = 138,
        BackPackData5 = 139,
        BackPackData6 = 140,
        BackPackData7 = 141,
        SpeedMult = 142,
        // A pet's owner (object id), so clients can tell their own pet from others'.
        PetOwner = 143,
        // the swap-out row (inventory slots 20-23)
        SwapSlot0 = 144,
        SwapSlot1 = 145,
        SwapSlot2 = 146,
        SwapSlot3 = 147,
        // how high the object stands, in thousandths of a tile; sent only in worlds of stacked
        // floors (World.Levels)
        Height = 148,
        // how far each of a player's eight base stats is maxed, two bits a stat by StatsManager's
        // index (HP first): 0 below its class's maximum, 1 at it, 2 past it (Infernal potions),
        // 3 as far past it as the Infernal potions go (Player.StatTones); sent to everyone, so the
        // client colours anyone's stats. An older client ignores it.
        StatTones = 149,
        // Remaining time before a timed object disappears, in milliseconds.
        LifetimeMs = 150,
        // Per-condition remaining durations use LifetimeMs + the condition effect number.
        ConditionDurationBase = LifetimeMs,
        // A player who died and lingers at their grave as a ghost (1; Player.Grave.cs). Clear of
        // the condition durations (LifetimeMs + 1..61). An older client ignores it.
        Ghost = 220,
        // what a closed vault chest costs in gold, beside its fame price (MerchandisePrice); an
        // older client ignores it and buys with fame.
        MerchandiseGoldPrice = 221,
        // the Realm Pass aura a player wears (Shared.pass, its id; sent only when there is one),
        // drawn round them by the Rust client (auras.rs); an older client ignores it.
        Aura = 222,
        // the Realm Pass pet effect a pet wears (Shared.pass, its id; sent only when there is one),
        // drawn round it by the Rust client (petfx.rs); an older client ignores it.
        PetEffect = 223,
        // a Monk's Chi (0 to Player.ChiMax; Player.Flow.cs), sent to everyone: the Rust client
        // draws the orbs circling them (chi.rs); an older client ignores it.
        Chi = 224,
        // a player's stacks of a King's Tribute (0 to Player.TributeMax; Player.Decree.cs), sent to
        // everyone: the Rust client adds their bonus to its own shots' hits (combat.rs) and draws
        // the coins round them (decree.rs); an older client ignores it.
        Tribute = 225,
        // an enemy Condemned by a King's decree (1 while it is; Player.Decree.cs): it takes
        // Player.CondemnedPercent more damage, which the Rust client adds to the hits it works
        // out for its own shots (combat.rs); an older client ignores it.
        Condemned = 226,
        // a Sharklord's Frenzy (0 to Player.FrenzyMax; Player.Maw.cs), sent to everyone: the Rust
        // client draws the fins circling them (particles/maw.rs); an older client ignores it.
        Frenzy = 227,
        // Remaining equipment-effect cooldowns in milliseconds, for the player's own four slots.
        // The Rust client counts them down over the item whose effect is waiting.
        EquipmentCooldown0 = 228,
        EquipmentCooldown1 = 229,
        EquipmentCooldown2 = 230,
        EquipmentCooldown3 = 231,
        // a Vaelith's folded wings: the lances ready + 16 x tier + 256 x the percent off each hit,
        // 0 when open (Player.Judgement.cs), sent to everyone: the Rust client draws them
        // (particles/judgement.rs) and takes the share off the hits it shows (game.rs)
        Wings = 232,
        // a Bard's song while it plays: 1 + the Crescendo (0 to 4) + 8 x the lute's tier, 0 when
        // silent (Player.Ballad.cs), sent to everyone: the Rust client draws the song round them and
        // the beat for its own (particles/ballad.rs), and plays notes for the Bard's ability then
        Song = 233,
        // Hard Mode (Shared.resources.HardMode.StatValue), sent to everyone: bit 0 the character is
        // Hard Mode, bits 1-3 its account's star stage, the rest its Hard Mode marks; the Rust client
        // draws the star's shape from it (stars.rs) and the badge; an older client ignores it.
        HardMode = 234,
        // the line an Adept is drawing (Player.GlyphStat: the glyphs closed, the quill's look, how long
        // the line may be, the time left), 0 when not, sent to everyone: the Rust client draws the
        // line behind them (particles/glyph.rs); an older client ignores it
        Glyph = 235,
        // a Blademaster's chain of arts (Player.BladesStat: the arts in it, the jacket's look, the time
        // left), 0 with none; sent to everyone, the Rust client draws it over them
        Blades = 236,
        // an enemy's soul out of its body (PaleSoul.cs): the body's id, sent to everyone. The Rust
        // client draws the body's own sprite for it, pale (particles/soul.rs), and has our shots at
        // it wound the body (combat.rs); an older client shows nothing there
        SoulOf = 237,
        // and the colour of the graft that took it (Player.GraftColors)
        SoulLook = 238,
        None = 255
    }
}
