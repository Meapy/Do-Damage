//! Structures shared by several messages (`kabam/rotmg/messaging/impl/data` in the AIR client).

use crate::wire::{List16, List8, Reader, Result, Wire, Writer};
use crate::wire_struct;

wire_struct! {
    /// A position in tiles.
    #[derive(Copy)]
    pub struct WorldPos {
        pub x: f32,
        pub y: f32,
    }
}

wire_struct! {
    pub struct GroundTile {
        pub x: i16,
        pub y: i16,
        pub tile_type: i32,
    }
}

wire_struct! {
    /// A square of a floor above the map, in a world of stacked floors (`Layers`): the floor
    /// (1 the first above the map), the square and its ground type.
    pub struct LayerTile {
        pub level: u8,
        pub x: i16,
        pub y: i16,
        pub tile_type: u16,
    }
}

wire_struct! {
    /// An item slot: the container object, the slot index and the item type in it.
    #[derive(Copy)]
    pub struct SlotObject {
        pub object_id: i32,
        pub slot_id: u8,
        pub object_type: i32,
    }
}

wire_struct! {
    #[derive(Copy)]
    pub struct MoveRecord {
        pub time: i32,
        pub x: f32,
        pub y: f32,
    }
}

wire_struct! {
    /// One of a quest's top damage dealers (`QuestDamage`).
    pub struct DamageShare {
        pub name: String,
        pub damage: i32,
    }
}

wire_struct! {
    /// Someone who hit the quest, with their class (`QuestDamageFull`).
    pub struct DamageHit {
        pub name: String,
        pub class: u16,
        pub damage: i32,
    }
}

wire_struct! {
    /// A line of what a death would pay now (`DeathFame`): a bonus, what it asks, what it would
    /// add, and whether it's met.
    pub struct FameBonusLine {
        pub name: String,
        pub description: String,
        pub amount: i32,
        pub met: bool,
    }
}

wire_struct! {
    /// One of the character's fame records (`FameStats`): its id and count.
    pub struct FameStat {
        pub id: u8,
        pub value: i32,
    }
}

wire_struct! {
    /// A forge recipe (`ForgeData`): the item it makes, its fame, whether it needs a Forge
    /// Amulet, and the ingredients.
    pub struct ForgeRecipe {
        pub result: u16,
        pub fame: i32,
        pub advanced: bool,
        pub items: List8<u16>,
    }
}

wire_struct! {
    /// A recipe's stat potions out of the potion storage (`ForgeData`): its result, the potion and
    /// how many.
    pub struct ForgeStorageCost {
        pub result: u16,
        pub potion: u16,
        pub count: i16,
    }
}

wire_struct! {
    /// What the forge pays for an item (`ForgeData`).
    pub struct ForgePrice {
        pub item: u16,
        pub fame: i32,
    }
}

wire_struct! {
    /// One of a realm's events (`RealmEvents`): an event that counts toward closing it (kind 0), a
    /// side quest (1, the Lost Sentry), a Realm 2 waystone to teleport to (2) or an event that came
    /// Empowered (3, counting as 0 does), with where it is.
    pub struct RealmEventEntry {
        pub kind: u8,
        pub object_id: i32,
        pub object_type: u16,
        pub name: String,
        pub x: f32,
        pub y: f32,
    }
}

wire_struct! {
    /// A land of the realm (`TrackList`): its name ("the Tidepools"), the monster of its event (0:
    /// none), its heart (-1 outside a realm), how its event stands (0 it has none, 1 to come, 2 here,
    /// 3 over) and how many others come before it.
    pub struct TrackLand {
        pub name: String,
        pub event_type: u16,
        pub x: f32,
        pub y: f32,
        pub event: u8,
        pub wait: u8,
    }
}

wire_struct! {
    /// A dungeon the realm's monsters open (`TrackList`): its portal, by which it's tracked.
    pub struct TrackDungeon {
        pub portal: u16,
        pub name: String,
    }
}

wire_struct! {
    /// A dungeon a monster opens, and the chance in tenths of a percent.
    pub struct TrackDrop {
        pub portal: u16,
        pub chance: u16,
    }
}

wire_struct! {
    /// A monster to track (`TrackList`): what it is (0 a common one, 1 a land's quest, 2 an event, 3
    /// a camp's boss, 4 a rare one), how it stands in this realm (`TrackState`'s 1 to 4; 0 outside
    /// one) with how many there are (to come: how many events come before its own) and how far the
    /// nearest is, the lands it lives in (their places in the list) and the dungeons it opens, the
    /// best chance first.
    pub struct TrackSource {
        pub object_type: u16,
        pub kind: u8,
        pub state: u8,
        pub count: u16,
        pub distance: u16,
        pub lands: List8<u8>,
        pub portals: List8<TrackDrop>,
    }
}

wire_struct! {
    /// One round of an Arena fight (`ArenaRound`): its wave, its title (the encounter's name,
    /// as the server has it), its shape (0 standard, 1 horde, 2 clash, 3 boss rush, 4 showdown,
    /// 5 throwback) and twist (0 none, 1 elite, 2 swarm, 3 ironclad, 4 frenzy, 5 bounty, 6
    /// blessing, 7 golden, 8 overflow, 9 drought), and its bosses' object types.
    pub struct ArenaRoundInfo {
        pub wave: i32,
        pub title: String,
        pub format: u8,
        pub twist: u8,
        pub bosses: List8<u16>,
    }
}

wire_struct! {
    /// A player's votes in the Arena between waves (`ArenaVotes`): whether they want the next
    /// wave now, and how many waves they want the next fight to combine (0 for no pick).
    pub struct ArenaVoter {
        pub object_id: i32,
        pub name: String,
        pub next: bool,
        pub pick: u8,
    }
}

wire_struct! {
    /// An item in the account's vault (`ImprintVault`, the Enthroned ones; `VaultContents`, all):
    /// its chest and slot, its type and its imprints (Offensive, Defensive, Misc; 0 for none).
    pub struct VaultGear {
        pub chest: u16,
        pub slot: u8,
        pub item: u16,
        pub offensive: u8,
        pub defensive: u8,
        pub misc: u8,
    }
}

wire_struct! {
    /// An item in the vault a Hard Mode character sealed (`VaultContents`): its chest and slot,
    /// and that character's class (0 when the server doesn't know), level, base fame and whether
    /// it lives, when the item is locked.
    pub struct VaultSeal {
        pub chest: u16,
        pub slot: u8,
        pub class: u16,
        pub level: i32,
        pub fame: i32,
        pub alive: bool,
    }
}

wire_struct! {
    /// A Shiny item in the vault (`VaultContents`): its chest and slot, and its data (the server's
    /// `ItemData` JSON, whole).
    pub struct VaultShiny {
        pub chest: u16,
        pub slot: u8,
        pub data: String,
    }
}

wire_struct! {
    /// A Shiny item on the Marketplace (`MarketListings`): its listing's id (or its id in our box),
    /// and its data as `VaultShiny` has it.
    pub struct MarketShiny {
        pub id: i32,
        pub data: String,
    }
}

wire_struct! {
    /// The tax on one of our listings (`MarketListings`), in percent.
    pub struct MarketTax {
        pub id: i32,
        pub tax: u8,
    }
}

wire_struct! {
    /// A vault or gift chest (`VaultContents`): its object id and where it stands, in our own
    /// vault (-1 for all three elsewhere), and whether it's a gift chest.
    pub struct VaultChest {
        pub id: i32,
        pub x: f32,
        pub y: f32,
        pub gift: bool,
    }
}

wire_struct! {
    /// One of the Nexus's places on the minimap (`NexusPlaces`): its name, its kind (0 someone to
    /// talk to, 1 a portal), where it stands and the object drawn for it (0: a dot).
    pub struct NexusPlace {
        pub name: String,
        pub kind: u8,
        pub x: f32,
        pub y: f32,
        pub icon: u16,
    }
}

wire_struct! {
    /// A place the Collection groups untiered gear by (`Collection`): its name, the object drawn
    /// for it (its portal, 0 for none), its difficulty (0 for none) and its items.
    pub struct CollectionGroup {
        pub name: String,
        pub icon: u16,
        pub level: u8,
        pub items: List16<u16>,
    }
}

wire_struct! {
    /// A forge shard in the forge storage (`ForgeShards`), or an item in the vault (`ForgeVault`),
    /// and how many are there.
    pub struct ForgeShard {
        pub item: u16,
        pub count: i32,
    }
}

wire_struct! {
    /// A quest's, bonus's, daily reward's or achievement tier's reward (`QuestsData`): fame (kind
    /// 0, `amount`) or an item (kind 1, its type and how many); a community goal's may also be
    /// `amount` rolls of its loot (kind 2).
    #[derive(Copy)]
    pub struct QuestReward {
        pub kind: u8,
        pub item: u16,
        pub amount: i32,
    }
}

wire_struct! {
    /// A Realm Pass reward (`PassData`, `PassResult`): fame (kind 0, `amount`), an item (1: its
    /// type, how many), gold (3), a skin (4: its type, `amount` its class's type), an aura (5:
    /// its id, `amount` its colour), a name colour (6: the same) or character slots (7); `name`
    /// is the skin's, aura's or colour's.
    pub struct PassReward {
        pub kind: u8,
        pub item: u16,
        pub amount: i32,
        pub name: String,
    }
}

wire_struct! {
    /// A tier of the Realm Pass: its free and Gilded rewards, and which we've claimed.
    pub struct PassTier {
        pub free: List8<PassReward>,
        pub gilded: List8<PassReward>,
        pub free_claimed: bool,
        pub gilded_claimed: bool,
    }
}

wire_struct! {
    /// What earns pass XP (`pass::source`) and how much.
    #[derive(Copy)]
    pub struct PassSourceInfo {
        pub id: u8,
        pub amount: i32,
    }
}

wire_struct! {
    /// An aura, name colour or pet effect of the Realm Pass: its id, name, colour, and whether we
    /// have it.
    pub struct PassCosmetic {
        pub id: u8,
        pub name: String,
        pub color: i32,
        pub owned: bool,
    }
}

wire_struct! {
    /// An achievement rank (`QuestsData`): its name, the points it needs, and the chat name
    /// colour it unlocks (0: none).
    pub struct QuestRankInfo {
        pub name: String,
        pub points: i32,
        pub color: i32,
    }
}

wire_struct! {
    /// A quest period (0 daily, 1 weekly, 2 monthly): when it resets (Unix seconds), the swaps
    /// left, and its bonus for claiming all its quests.
    pub struct QuestPeriodInfo {
        pub period: u8,
        pub resets_at: i32,
        pub rerolls_left: u8,
        pub bonus_claimed: bool,
        pub bonus: List8<QuestReward>,
    }
}

wire_struct! {
    /// One of the player's quests.
    pub struct QuestInfo {
        pub period: u8,
        pub id: String,
        pub title: String,
        pub text: String,
        pub progress: i32,
        pub goal: i32,
        pub claimed: bool,
        pub rewards: List8<QuestReward>,
    }
}

wire_struct! {
    /// A day of the daily reward track.
    pub struct LoginDayInfo {
        pub milestone: bool,
        pub rewards: List8<QuestReward>,
    }
}

wire_struct! {
    /// An achievement: its tiers' goals, the tiers claimed, the progress, and the next tier's
    /// points and rewards.
    pub struct AchievementInfo {
        pub id: String,
        pub category: String,
        pub title: String,
        pub text: String,
        pub claimed: u8,
        pub progress: i32,
        pub goals: List8<i32>,
        pub next_points: i32,
        pub next_rewards: List8<QuestReward>,
    }
}

wire_struct! {
    /// One of a new account's First Steps (`QuestsData`): its id, English words, goal and rewards.
    pub struct FirstStepInfo {
        pub id: String,
        pub title: String,
        pub text: String,
        pub goal: i32,
        pub rewards: List8<QuestReward>,
    }
}

wire_struct! {
    /// A gift for a while (`QuestsData`): every account claims it once, until `ends_at` (Unix
    /// seconds).
    pub struct QuestGiftInfo {
        pub id: String,
        pub title: String,
        pub text: String,
        pub ends_at: i32,
        pub claimed: bool,
        pub rewards: List8<QuestReward>,
    }
}

wire_struct! {
    /// A community goal's tier (`CommunityData`): the total it's reached at, whether we've
    /// claimed it, and what everyone who helped gets.
    pub struct CommunityTier {
        pub at: i32,
        pub claimed: bool,
        pub rewards: List8<QuestReward>,
    }
}

wire_struct! {
    /// A line of a community goal's loot: the item, how many, its rarity (an index into
    /// `CommunityData::rarities`), and its chance a roll in ten-thousandths, at a tier and at the
    /// highest Overdrive level.
    #[derive(Copy)]
    pub struct CommunityLoot {
        pub item: u16,
        pub count: u8,
        pub rarity: u8,
        pub chance: u16,
        pub best: u16,
    }
}

wire_struct! {
    /// A line of a loot roll's reel: an item and its rarity.
    #[derive(Copy)]
    pub struct CommunityReelSlot {
        pub item: u16,
        pub rarity: u8,
    }
}

wire_struct! {
    /// One loot roll of a community claim (`CommunityNotice`, last): what it won, how many, its
    /// rarity, and the reel the window scrolls past, which stops at `stop` on the prize.
    pub struct CommunityRoll {
        pub item: u16,
        pub count: u8,
        pub rarity: u8,
        pub stop: u8,
        pub reel: List8<CommunityReelSlot>,
    }
}

wire_struct! {
    /// One of a community goal's top contributors, and how much they added.
    pub struct CommunityContributor {
        pub name: String,
        pub amount: i32,
    }
}

wire_struct! {
    /// A community goal running or ended lately (`CommunityData`): its run's key, what it is and
    /// the object it shows (0: none), whether it's a special, its dates (Unix seconds), this run's
    /// goal and the goal as written (the server sizes each run by how the last went), the total,
    /// how many helped, the share that counts for its rewards, ours and our place (0: none), its
    /// tiers, its Overdrive levels past the goal, its loot, then how many make its top, the top's
    /// prize and whether we've claimed it, and the top contributors.
    pub struct CommunityGoal {
        pub key: String,
        pub title: String,
        pub text: String,
        pub icon: u16,
        pub special: bool,
        pub starts_at: i32,
        pub ends_at: i32,
        pub running: bool,
        pub goal: i32,
        pub base_goal: i32,
        pub total: i32,
        pub participants: i32,
        pub minimum: i32,
        pub mine: i32,
        pub rank: i32,
        pub tiers: List8<CommunityTier>,
        pub bonus: List8<CommunityTier>,
        pub loot: List8<CommunityLoot>,
        pub top_count: u8,
        pub top_claimed: bool,
        pub top_rewards: List8<QuestReward>,
        pub top: List8<CommunityContributor>,
    }
}

wire_struct! {
    /// A community goal's rally (`CommunityData`, last): when it ends (Unix seconds; past or 0:
    /// none running), who began the last one, whether we have rallied this run, and how many
    /// accounts have.
    pub struct CommunityRally {
        pub key: String,
        pub ends_at: i32,
        pub by: String,
        pub mine: bool,
        pub count: u8,
    }
}

wire_struct! {
    /// Half of the Key & Pet Storage (`KeyPets`): how many of each key, or of each pet, it holds,
    /// and what one more costs in fame and in gold.
    #[derive(Copy)]
    pub struct StorageHalf {
        pub holds: i32,
        pub fame: i32,
        pub gold: i32,
    }
}

wire_struct! {
    /// A copy of an item in the Key & Pet Storage (`KeyPets`), and its data (`ItemData` as JSON:
    /// a pet's food; empty for a plain one).
    pub struct KeptItem {
        pub item: u16,
        pub data: String,
    }
}

wire_struct! {
    /// One tile of the dungeon guide's path (`DungeonGuide`).
    #[derive(Copy)]
    pub struct GuidePoint {
        pub x: u16,
        pub y: u16,
    }
}

wire_struct! {
    /// A pet's level (`PetPen`, last; the server's `Shared.pets.PetLevels`): its level and last,
    /// the food it has eaten, the food at its level and at the next (the same at its last), and
    /// what it does now and at its last level: damage a second, HP and MP a heal, how often (ms);
    /// then the biggest pets the account's pen takes (0 Tiny to 4 Huge) and what growing it to
    /// the next size costs in fame and in gold (0 at the last).
    #[derive(Copy, Eq)]
    pub struct PetLevel {
        pub level: u8,
        pub max_level: u8,
        pub xp: i32,
        pub xp_level: i32,
        pub xp_next: i32,
        pub dps: i32,
        pub dps_max: i32,
        pub hp: i16,
        pub hp_max: i16,
        pub hp_ms: i16,
        pub mp: i16,
        pub mp_max: i16,
        pub mp_ms: i16,
        pub pen_size: u8,
        pub pen_fame: i32,
        pub pen_gold: i32,
    }
}

wire_struct! {
    /// Growing the pet out (`PetPen`, after `PetLevel`; from 2.6.5): its size as grown (0 Tiny to
    /// 4 Huge, 255 none) and what growing it to the next size costs in fame and in gold (0 unless
    /// it's at its last level and can grow; the server's `PetLevels.GrowPrice`).
    #[derive(Copy, Eq)]
    pub struct PetGrow {
        pub pet_size: u8,
        pub fame: i32,
        pub gold: i32,
    }
}

wire_struct! {
    /// How the pet out is tuned (`PetPen`, after `PetGrow`; from 2.6.7): its steps of damage, HP
    /// and MP healing (5% each, the server's `PetLevels.Tune`) and what a step costs in fame (0
    /// unless it's Huge and at its last level, the only pets that can be tuned).
    #[derive(Copy, Eq)]
    pub struct PetTune {
        pub damage: i8,
        pub hp: i8,
        pub mp: i8,
        pub fame: i32,
    }
}

wire_struct! {
    /// An ended Arena season's glow (`QuestsData`, after `arena_first`): its number, its colour,
    /// and whether the account came first in it (its glow source is 4 + the season).
    #[derive(Copy, Eq)]
    pub struct ArenaGlowInfo {
        pub season: u8,
        pub color: i32,
        pub held: bool,
    }
}

wire_struct! {
    /// The Customize window's choices (`QuestsData`, last): the chat name colour and glow the
    /// Hall of Champions gives now (0: no place), whether the account is a legend (the red
    /// glow), the player's own glow (`/glow`, 0: none), and the sources chosen
    /// (`Shared.champions.LookChoice`): the name 0 the champion's while held, 1 the rank colour
    /// picked; the glow 0 automatic, 1 the champion's, 2 the legend's, 3 their own, 4 none.
    #[derive(Copy, Eq)]
    pub struct QuestLooks {
        pub champion_color: i32,
        pub champion_glow: i32,
        pub legend: bool,
        pub own_glow: i32,
        pub name_from: u8,
        pub glow_from: u8,
    }
}

wire_struct! {
    /// A quest beside our Hard Mode characters (`QuestsData::hard_quests`): how much of it the one
    /// we play did itself, whether claiming it pays that character (or paid it), and the class of
    /// another that did all of it and lives (0: none).
    #[derive(Copy, Eq)]
    pub struct HardQuest {
        pub own: i32,
        pub ours: bool,
        pub other: u16,
    }
}

wire_struct! {
    /// The Hard Mode character we play's own part of our share of a community goal
    /// (`CommunityData::hard_shares`), and whether that alone would place among the top.
    #[derive(Copy, Eq)]
    pub struct HardShare {
        pub own: i32,
        pub top: bool,
    }
}

wire_struct! {
    /// Progress that changed (`QuestProgress`): a quest (kind 0) or an achievement (1) by its
    /// place in `QuestsData`'s lists, or (3) our Hard Mode character's own at a quest's place.
    #[derive(Copy)]
    pub struct QuestChange {
        pub kind: u8,
        pub index: u16,
        pub progress: i32,
    }
}

wire_struct! {
    pub struct TradeItem {
        pub item: i32,
        pub slot_type: i32,
        pub tradeable: bool,
        pub included: bool,
        pub item_data: String,
    }
}

wire_struct! {
    pub struct MarketData {
        pub id: i32,
        pub item_type: u16,
        pub seller_name: String,
        pub seller_id: i32,
        pub currency: i32,
        pub price: i32,
        pub start_time: i32,
        pub time_left: i32,
        pub item_data: String,
    }
}

wire_struct! {
    /// A Marketplace listing (`MarketListings`): its id, the item, the price in fame, the
    /// seller, when it started and ends (Unix time), the stack's count (0 for one item) and the
    /// imprints (Offensive, Defensive, Misc).
    pub struct MarketListing {
        pub id: i32,
        pub item_type: u16,
        pub price: i32,
        pub seller: String,
        pub start: i32,
        pub end: i32,
        pub stack: i16,
        pub offensive: u8,
        pub defensive: u8,
        pub misc: u8,
    }
}

wire_struct! {
    /// An item waiting in our Marketplace box: its id there, the item as a listing has it, why
    /// (1 bought, 2 taken back, 3 ended unsold, 4 given back by a death) and when.
    pub struct MarketBoxItem {
        pub box_id: i32,
        pub item_type: u16,
        pub stack: i16,
        pub offensive: u8,
        pub defensive: u8,
        pub misc: u8,
        pub why: u8,
        pub time: i32,
    }
}

wire_struct! {
    /// A line of our Marketplace history: what happened (1 listed, 2 sold, 3 bought, 4 taken
    /// back, 5 ended), the item, the price, what we got for a sale after the tax, the buyer or
    /// seller, and when.
    pub struct MarketHistory {
        pub kind: u8,
        pub item_type: u16,
        pub price: i32,
        pub net: i32,
        pub other: String,
        pub time: i32,
    }
}

wire_struct! {
    /// A listing's auction (`MarketListings`, in the listings' order): whether it is one, its
    /// buy-now price (0: none), the top bid and bidder so far, how many bids it has had, and
    /// whether (a fixed price) it takes offers.
    pub struct MarketAuction {
        pub auction: bool,
        pub buyout: i32,
        pub top_bid: i32,
        pub top_bidder: String,
        pub bids: i16,
        /// A fixed price that takes offers (its seller said so; every auction: false).
        pub offers: bool,
    }
}

wire_struct! {
    /// A buy order: `qty` of an item at `price` each (0 gold, 1 fame), `filled` of them bought,
    /// who wants them and when it ends.
    pub struct MarketOrder {
        pub id: i32,
        pub item_type: u16,
        pub price: i32,
        pub currency: u8,
        pub qty: i16,
        pub filled: i16,
        pub buyer: String,
        pub end: i32,
    }
}

wire_struct! {
    /// An item's average sale price in a currency (0 gold, 1 fame) over its last sales, how many,
    /// and the last one's price and time.
    pub struct MarketPrice {
        pub item_type: u16,
        pub currency: u8,
        pub average: i32,
        pub count: u8,
        pub last: i32,
        pub last_time: i32,
    }
}

wire_struct! {
    /// An offer or bid of ours: its id, the listing, the amount held and when.
    pub struct MarketMyOffer {
        pub id: i32,
        pub listing: i32,
        pub amount: i32,
        pub time: i32,
    }
}

wire_struct! {
    /// An offer or bid on one of our listings: its id, the listing, who and how much, and when.
    pub struct MarketOfferIn {
        pub id: i32,
        pub listing: i32,
        pub bidder: String,
        pub amount: i32,
        pub time: i32,
    }
}

wire_struct! {
    /// One bid on an auction (`MarketBids`): who, how much and when.
    pub struct MarketBid {
        pub bidder: String,
        pub amount: i32,
        pub time: i32,
    }
}

wire_struct! {
    /// One sale of an item (`MarketPrices`): its price, currency (0 gold, 1 fame) and time, or
    /// (`expired` 1) a listing of it that ended unsold, at its asking price.
    pub struct MarketSale {
        pub price: i32,
        pub currency: u8,
        pub time: i32,
        pub expired: u8,
    }
}

/// Stat ids (`StatData.as`, `StatDataType.cs`). Only the ones the protocol itself needs; the
/// game model names the rest.
pub mod stat {
    pub const HEALTH: u8 = 1;
    pub const NAME: u8 = 31;
    pub const GUILD_NAME: u8 = 62;
    /// Remaining lifetime in milliseconds for an object with a scheduled expiry.
    pub const LIFETIME_MS: u8 = 150;
    /// Add the condition effect number to this base to get its remaining duration stat id.
    pub const CONDITION_DURATION_BASE: u8 = 150;
    /// How high the object stands, in thousandths of a tile: only in a world of stacked floors.
    pub const HEIGHT: u8 = 148;
    /// A player who died and lingers at their grave as a ghost (1).
    pub const GHOST: u8 = 220;
    /// The Realm Pass aura a player wears (its id; `auras.rs` draws it).
    pub const AURA: u8 = 222;
    /// The Realm Pass effect a pet wears (its id; `petfx.rs` draws it).
    pub const PET_FX: u8 = 223;
    /// A Monk's Chi, 0 to 5 (the server's `Player.Flow.cs`; `chi.rs` draws its orbs).
    pub const CHI: u8 = 224;
    /// A player's stacks of a King's Tribute, 0 to 10 (the server's `Player.Decree.cs`): each
    /// adds `TRIBUTE_DAMAGE` to their shots' hits on enemies, after defence.
    pub const TRIBUTE: u8 = 225;
    pub const TRIBUTE_DAMAGE: i32 = 10;
    /// An enemy Condemned by a King's decree (1 while it is; the server's `Player.Decree.cs`):
    /// it takes `CONDEMNED_PERCENT` more damage, after defense.
    pub const CONDEMNED: u8 = 226;
    pub const CONDEMNED_PERCENT: i32 = 5;
    /// A Sharklord's Frenzy, 0 to 5 (the server's `Player.Maw.cs`; `particles/maw.rs` draws its fins).
    pub const FRENZY: u8 = 227;
    /// The remaining cooldown on an equipped item's passive effect, in milliseconds.
    pub const EQUIPMENT_COOLDOWN_BASE: u8 = 228;
    /// A Vaelith's folded wings: lances ready + 16 x tier + 256 x the percent off each hit (the
    /// server's `Player.Judgement.cs`; `particles/judgement.rs` draws them).
    pub const WINGS: u8 = 232;
    /// A Bard's song while it plays: 1 + the Crescendo + 8 x the lute's tier (the server's
    /// `Player.Ballad.cs`; `particles/ballad.rs` draws it).
    pub const SONG: u8 = 233;
    /// Hard Mode: bit 0 the character is Hard Mode, bits 1-3 its account's star stage, the rest
    /// its Hard Mode marks (the server's `HardMode.StatValue`; `stars::hard_parts`).
    pub const HARD_MODE: u8 = 234;
    /// The line an Adept is drawing: the glyphs closed, the quill's look, how long it may be and the
    /// time left (the server's `Player.GlyphStat`; `particles/glyph.rs` reads and draws it).
    pub const GLYPH: u8 = 235;
    /// A Blademaster's chain of arts: a bit for each in it, the jacket's look and the time left, 0 with
    /// none (the server's `Player.BladesStat`; the app's `particles/blades.rs`).
    pub const BLADES: u8 = 236;
    /// An enemy's soul out of its body (the server's `PaleSoul.cs`): the body's object id. Our shots
    /// at it wound the body, against `soul_defense`; its own health is what it takes to tear it.
    pub const SOUL_OF: u8 = 237;
    /// The colour of the graft that took it (the app's `particles/soul.rs`).
    pub const SOUL_LOOK: u8 = 238;

    /// The defense a body has through its soul: half its own (the server's `PaleSoul.DefenseOf`).
    pub fn soul_defense(body: i32) -> i32 {
        body / 2
    }
    pub const fn equipment_cooldown(slot: u8) -> u8 {
        EQUIPMENT_COOLDOWN_BASE + slot
    }
    /// The Sharklord's class: their shots do `BLOODIED_PERCENT` more to a Bloodied enemy (under
    /// half its health), after defence.
    pub const SHARKLORD: u16 = 0xD24E;
    pub const BLOODIED_PERCENT: i32 = 20;

    /// Bloodied to a Sharklord: under half its health (the server's `Player.Bloodied`).
    pub fn bloodied(hp: i32, max_hp: i32) -> bool {
        max_hp > 0 && hp > 0 && hp * 2 < max_hp
    }
    /// `INVDATA0`..`INVDATA11` and `BACKPACKDATA0`..`BACKPACKDATA7`: per-slot item data (JSON).
    pub const ITEM_DATA: std::ops::RangeInclusive<u8> = 122..=141;

    /// Whether the value of this stat is a string rather than an int, as the AIR client decides.
    pub fn is_string(id: u8) -> bool {
        id == NAME || id == GUILD_NAME || ITEM_DATA.contains(&id)
    }

    pub fn is_expiry(id: u8) -> bool {
        id == HEALTH
            || id == LIFETIME_MS
            || (EQUIPMENT_COOLDOWN_BASE..=EQUIPMENT_COOLDOWN_BASE + 3).contains(&id)
            || (CONDITION_DURATION_BASE + 1..=CONDITION_DURATION_BASE + 61).contains(&id)
    }

    pub const fn condition_duration(effect: u8) -> u8 {
        CONDITION_DURATION_BASE + effect
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum StatValue {
    Int(i32),
    Str(String),
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct StatData {
    pub id: u8,
    pub value: StatValue,
}

impl Default for StatData {
    fn default() -> Self {
        Self { id: 0, value: StatValue::Int(0) }
    }
}

impl Wire for StatData {
    fn read(r: &mut Reader) -> Result<Self> {
        let id = u8::read(r)?;
        let value = if stat::is_string(id) { StatValue::Str(String::read(r)?) } else { StatValue::Int(i32::read(r)?) };
        Ok(Self { id, value })
    }
    fn write(&self, w: &mut Writer) {
        self.id.write(w);
        match &self.value {
            StatValue::Int(v) => v.write(w),
            StatValue::Str(s) => s.write(w),
        }
    }
}

wire_struct! {
    /// An object's id, position and changed stats.
    pub struct ObjectStatus {
        pub object_id: i32,
        pub pos: WorldPos,
        pub stats: List16<StatData>,
    }
}

wire_struct! {
    pub struct ObjectData {
        pub object_type: i32,
        pub status: ObjectStatus,
    }
}
