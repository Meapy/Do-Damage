//! Every message of the game protocol. Ids and layouts match `GameServerConnection.as` and the
//! world server's `MessageIds.cs`, `networking/packets/outgoing` and `core/net/handlers`.

use crate::data::*;
use crate::wire::{List16, List8, LongString, Reader, Rest, Result, Wire, Writer};
use crate::wire_struct;

/// Declares the message structs, plus an enum of them with id-based decoding and encoding.
macro_rules! messages {
    ($(#[$em:meta])* pub enum $enum:ident {
        $($id:literal => $name:ident { $($field:ident : $ty:ty),* $(,)? }),* $(,)?
    }) => {
        $(
            wire_struct! { pub struct $name { $(pub $field: $ty),* } }
            impl From<$name> for $enum {
                fn from(m: $name) -> Self { $enum::$name(m) }
            }
        )*

        $(#[$em])*
        #[derive(Debug, Clone, PartialEq)]
        pub enum $enum {
            $($name($name),)*
            /// A message id this client doesn't know, kept as raw bytes.
            Unknown { id: u8, body: Vec<u8> },
        }

        impl $enum {
            pub fn id(&self) -> u8 {
                match self {
                    $($enum::$name(_) => $id,)*
                    $enum::Unknown { id, .. } => *id,
                }
            }

            pub fn name(&self) -> &'static str {
                match self {
                    $($enum::$name(_) => stringify!($name),)*
                    $enum::Unknown { .. } => "Unknown",
                }
            }

            /// Decode a message body. Bytes left over after the known fields are ignored, as
            /// the AIR client does, so a server can append fields.
            pub fn decode(id: u8, body: &[u8]) -> Result<Self> {
                let mut r = Reader::new(body);
                Ok(match id {
                    $($id => $enum::$name(<$name as Wire>::read(&mut r)?),)*
                    _ => $enum::Unknown { id, body: body.to_vec() },
                })
            }

            /// The message body (without the frame header).
            pub fn encode_body(&self, w: &mut Writer) {
                match self {
                    $($enum::$name(m) => m.write(w),)*
                    $enum::Unknown { body, .. } => w.bytes(body),
                }
            }
        }
    };
}

wire_struct! {
    /// EnemyShoot's tail: how many bullets and the angle between them.
    #[derive(Copy)]
    pub struct ShotSpread {
        pub num_shots: u8,
        pub angle_inc: f32,
    }
}

/// Pic: a raw ARGB image.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct PicData {
    pub width: i32,
    pub height: i32,
    pub argb: Vec<u8>,
}

impl Wire for PicData {
    fn read(r: &mut Reader) -> Result<Self> {
        let width = i32::read(r)?;
        let height = i32::read(r)?;
        let len = (width.max(0) as usize).saturating_mul(height.max(0) as usize).saturating_mul(4);
        Ok(Self { width, height, argb: r.bytes(len)?.to_vec() })
    }
    fn write(&self, w: &mut Writer) {
        self.width.write(w);
        self.height.write(w);
        w.bytes(&self.argb);
    }
}

messages! {
    /// Messages from the world server to the client.
    pub enum ServerMessage {
        0 => Failure { error_id: i32, description: String },
        1 => CreateSuccess { object_id: i32, char_id: i32 },
        6 => Text {
            name: String, object_id: i32, num_stars: i32, bubble_time: u8, recipient: String,
            text: String, clean_text: String, name_color: i32, text_color: i32,
            // The speaker's title (1: the Gilded Realm Pass); older servers leave it out.
            title: Option<u8>,
            // The speaker's Hard Mode stat (`stat::HARD_MODE`: the star's shape); older servers
            // leave it out.
            hard: Option<i32>,
        },
        7 => ServerPlayerShoot {
            bullet_id: i32, owner_id: i32, container_type: i32, starting_pos: WorldPos, angle: f32, damage: i32,
            // Which of the container's projectiles; older servers leave it out (projectile 0).
            bullet_type: Option<u8>,
        },
        8 => Damage {
            target_id: i32, effects: List8<u8>, damage_amount: i32, kill: bool, bullet_id: i32, object_id: i32,
            pierce: bool,
        },
        9 => Update { tiles: List16<GroundTile>, new_objs: List16<ObjectData>, drops: List16<i32> },
        11 => Notification { object_id: i32, text: String, color: u32, player_id: i32 },
        12 => NewTick { tick_id: i32, tick_time: i32, statuses: List16<ObjectStatus> },
        15 => ShowEffect {
            effect_type: u8, target_object_id: i32, pos1: WorldPos, pos2: WorldPos, color: u32, duration: i32,
            object_type: u16,
            // the player whose power it is (a Necromantic item's); older servers leave it out
            source_id: Option<i32>,
        },
        17 => Goto { object_id: i32, pos: WorldPos },
        19 => InvResult { result: i32 },
        20 => Reconnect { name: String, host: String, port: i32, game_id: i32, key_time: i32, key: List16<u8> },
        21 => Ping { serial: i32, round_trip_time: i32 },
        23 => MapInfo {
            width: i16, height: i16, name: String, display_name: String, seed: u32, background: u8,
            difficulty: u8, allow_player_teleport: bool, show_displays: bool, music: String,
            disable_shooting: bool, disable_abilities: bool,
        },
        25 => Pic { pic: PicData },
        29 => Death { account_id: i32, char_id: i32, killed_by: String },
        31 => BuyResult { result: i32, result_string: String },
        32 => Aoe {
            pos: WorldPos, radius: f32, damage: u16, effect: u8, duration: f32, orig_type: u16, color: u32,
        },
        42 => AccountList { account_list_id: i32, account_ids: List16<String> },
        43 => QuestObjId { object_id: i32 },
        45 => NameResult { success: bool, error_text: String },
        47 => GuildResult { success: bool, error_text: String },
        50 => AllyShoot { bullet_id: i32, owner_id: i32, container_type: i32, angle: f32 },
        51 => EnemyShoot {
            bullet_id: i32, owner_id: i32, bullet_type: u8, starting_pos: WorldPos, angle: f32, damage: i32,
            spread: Option<ShotSpread>,
        },
        53 => TradeRequested { name: String },
        54 => TradeStart { my_items: List16<TradeItem>, your_name: String, your_items: List16<TradeItem> },
        56 => TradeChanged { offer: List16<bool> },
        59 => TradeDone { code: i32, description: String },
        60 => TradeAccepted { my_offer: List16<bool>, your_offer: List16<bool> },
        61 => ClientStat { name: String, value: i32 },
        64 => File { filename: String, contents: LongString },
        65 => InvitedToGuild { name: String, guild_name: String },
        68 => PlaySound { owner_id: i32, sound_id: u8 },
        69 => GlobalNotification { kind: i32, text: String },
        72 => InvitedToParty { name: String, party_id: i32 },
        75 => SwitchMusic { music: String },
        77 => MarketSearchResult { results: List16<MarketData>, description: String },
        79 => MarketBuyResult { code: i32, description: String, offer_id: i32 },
        81 => MarketAddResult { code: i32, description: String },
        83 => MarketRemoveResult { code: i32, description: String },
        85 => MarketMyOffersResult { results: List16<MarketData> },
        87 => ImminentArenaWave { current_runtime: i32, wave: i32, current_state: i32 },
        // Sent only to clients that asked (QuestDamageSubscribe): the quest's top damage
        // dealers, most first, and our own damage.
        90 => QuestDamage { object_id: i32, top: List8<DamageShare>, mine: i32 },
        // For clients that asked (QuestDamageFullSubscribe), instead: everyone who hit the
        // quest, most first, its type and maximum health, whether it has just died, and our
        // damage; then everyone's assist credit (healing and buffing, what it counts for in the
        // loot, most first: the damage field is the assist) and ours, which older servers leave
        // out.
        // For clients that asked (FameStatsSubscribe): the character's fame records, every few
        // seconds while they change.
        94 => FameStats { stats: List8<FameStat> },
        92 => QuestDamageFull { object_id: i32, object_type: u16, max_hp: i32, dead: bool, hitters: List8<DamageHit>, mine: i32,
            assists: Option<List8<DamageHit>>, mine_assist: Option<i32>,
        },
        // The Divine Forge's recipes and what it pays for items (ForgeDataRequest), then the
        // recipes that also take stat potions from the potion storage (the Infernal potions; an
        // older server sends none).
        96 => ForgeData { recipes: List16<ForgeRecipe>, prices: List16<ForgePrice>, storage_costs: Option<List16<ForgeStorageCost>> },
        // The answer to Forge or ForgeSell: the item forged (0 for a sale), the fame paid or
        // gained, and what went wrong.
        99 => ForgeResult { sold: bool, success: bool, item: u16, fame: i32, message: String },
        // The forge storage's shards (after ForgeDataRequest, and whenever they change), then the
        // potion storage's stat potions (an older server sends none).
        100 => ForgeShards { shards: List16<ForgeShard>, potions: Option<List16<ForgeShard>> },
        // What the account's vault holds that the forge can take, by item type (after
        // ForgeDataRequest and each forging).
        102 => ForgeVault { items: List16<ForgeShard> },
        // Quests, daily login rewards and achievements, after QuestsRequest, a claim or a reset:
        // the time (Unix seconds), the rank, points and chosen name colour (255: none), the
        // ranks, each period's reset and bonus, the quests, the daily reward track, the
        // achievements, the gifts open now, the Customize window's choices and whether the
        // account came first in an ended Arena season, the hot pink glow (which older servers
        // leave out). Then (a server from before them leaves it out) a new account's First Steps
        // (none once they're done), which one it's at, that one's progress, and whether the
        // rewards wait until we register. Then (a 2.7.10 server leaves it out) whether we play a
        // Hard Mode character, and what's its own of each quest, in the quests' order.
        104 => QuestsData {
            now: i32, rank: u8, points: i32, color_rank: u8, ranks: List8<QuestRankInfo>,
            periods: List8<QuestPeriodInfo>, quests: List8<QuestInfo>, login_day: u8, login_ready: bool,
            login_streak: i32, login_total: i32, login_next_at: i32, login_days: List8<LoginDayInfo>,
            achievements: List8<AchievementInfo>, gifts: Option<List8<QuestGiftInfo>>,
            looks: Option<QuestLooks>, arena_first: Option<bool>, arena_glows: Option<List8<ArenaGlowInfo>>,
            first_steps: Option<List8<FirstStepInfo>>, first_step_at: Option<u8>, first_step_progress: Option<i32>,
            first_steps_held: Option<bool>, hard: Option<bool>, hard_quests: Option<List8<HardQuest>>,
        },
        // The answer to QuestClaim.
        106 => QuestResult { success: bool, message: String },
        // A popup: a quest done (0), an achievement earned (1), a new rank (3), a bonus (4).
        107 => QuestNotice { kind: u8, title: String, text: String },
        // Progress that changed since QuestsData, by place in its lists: a quest's (0), an
        // achievement's (1), the current First Step's (2, at 65535) or what our Hard Mode
        // character did of a quest itself (3, the quests' places from 0x8000).
        108 => QuestProgress { changes: List16<QuestChange> },
        // The answer to Imprint: whether it worked, the inventory slot, what went wrong.
        111 => ImprintResult { success: bool, slot: u8, message: String },
        // The Enthroned gear in the account's vault (after ImprintRequest and each vault imprint;
        // empty while we're in the vault).
        112 => ImprintVault { items: List16<VaultGear> },
        // Everything in the account's vault chests and then its gift chests (after
        // VaultContentsRequest): each chest's object id and where it stands (-1 unless we're in
        // our vault) and whether it's a gift chest, then each item by chest and slot; a newer server
        // adds whether each chest is in the Hard Mode section, and the items a Hard Mode character
        // sealed; a newer one still, whether each of those was sealed by the character we play, which
        // may take it back.
        115 => VaultContents { chests: List16<VaultChest>, items: List16<VaultGear>, hard: Option<List16<bool>>, seals: Option<List16<VaultSeal>>, own: Option<List16<bool>>, shiny: Option<List16<VaultShiny>> },
        // A realm's events, for clients that asked (RealmEventsSubscribe), whenever they change:
        // how many are defeated and how many close it, the one our quest arrow follows (0: the
        // nearest), the running events, side quests and waystones, and how far on to the next one
        // it is, in hundredths (Realm 2, whose quests, camps and gods count a little).
        117 => RealmEvents { defeated: i32, needed: i32, picked: i32, entries: List8<RealmEventEntry>, part: Option<u8> },
        // The Arena's votes, for clients that asked (ArenaVote 255), whenever they change: whether
        // voting is open (before the first wave and between waves), the wave the next fight starts
        // at, the most waves it may combine and how many it combines as the votes stand, how many
        // Next votes start it and how many players a combine needs, whether it's starting, and
        // each player's votes.
        120 => ArenaVotes {
            open: bool, next_wave: i32, max_combine: u8, combine: u8, next_needed: u8, combine_needed: u8,
            starting: bool, voters: List8<ArenaVoter>,
        },
        // The Marketplace window's contents (after MarketBrowse): the listings' version and the
        // server's clock, whether the listings are as we have them (then none come), the tax in
        // percent and the listing limit, then the listings, our Marketplace box and our history.
        122 => MarketListings {
            version: i32, now: i32, unchanged: bool, tax: u8, limit: u8,
            listings: List16<MarketListing>, boxed: List16<MarketBoxItem>, history: List16<MarketHistory>,
            // what our next listing slot costs in fame (0: we have them all); an older server
            // leaves it out, and sells none
            slot_price: Option<i32>,
            // when we said we know listings in gold (MarketBrowse): the tax on a sale for gold,
            // then each listing's and each history line's currency (0 gold, 1 fame), in order;
            // cumulative fame and gold taxes follow; an older server sends none
            gold_tax: Option<u8>,
            listing_currencies: Option<List16<u8>>,
            history_currencies: Option<List16<u8>>,
            fame_tax_removed: Option<i64>,
            gold_tax_removed: Option<i64>,
            // when we said we know the deals (2.6.12): how many offers and buy orders we may have
            // out, the most one order may want and how much a bid must beat the top one by (%);
            // with the listings (none when unchanged) each one's auction, the buy orders and the
            // items' average prices; then our offers and the offers on our listings, every time
            max_offers: Option<u8>,
            max_orders: Option<u8>,
            max_order_qty: Option<u8>,
            bid_step: Option<u8>,
            auctions: Option<List16<MarketAuction>>,
            orders: Option<List16<MarketOrder>>,
            prices: Option<List16<MarketPrice>>,
            my_offers: Option<List16<MarketMyOffer>>,
            offers_to_me: Option<List16<MarketOfferIn>>,
            // the Shiny items' data: the listings' (when they came) and our box's
            shiny: Option<List16<MarketShiny>>,
            shiny_box: Option<List16<MarketShiny>>,
            // the tax on each of our own listings (a 2.7.9 server sends none): a Hard Mode
            // character's have one of their own
            my_taxes: Option<List16<MarketTax>>,
        },
        // An item's last sales, newest first (after MarketDeal 8).
        179 => MarketPrices { item_type: u16, sales: List16<MarketSale> },
        // An auction's bids, newest first (after MarketDeal 9; 2.7.1 servers).
        180 => MarketBids { listing: i32, bids: List16<MarketBid> },
        // Squares of the floors changed while we're here (the Duat's map built as the run gets
        // there): each floor's square and its new ground (`NO_TILE`: none now), as `Layers`.
        183 => FloorTiles { tiles: List16<LayerTile> },
        // How a Marketplace action went: what to tell the player, our fame now and (a newer
        // server) our gold.
        125 => MarketResult { ok: bool, message: String, fame: i32, gold: Option<i32> },
        // Someone's /visit (after VisitAnswer 255): the request's id, who asks, where they'd
        // join us, and the seconds left to answer (0: the request has gone); after VisitAnswer
        // 254, whether it's a /summon (us to their world) instead (a 2.3.7 server leaves it out).
        127 => VisitRequest { id: i32, name: String, world: String, seconds: u8, summon: Option<bool> },
        // The community goals (after CommunityRequest and each claim): the server's time and when
        // the week's goals end (Unix seconds), the tiers' names, the Overdrive levels' name, the
        // loot's rarities, and the goals running or ended lately.
        // After the goals (a server before the Gilded rally leaves them out): whether we hold a
        // Gilded pass and can rally a goal, how long a rally lasts (minutes) and what it
        // multiplies by, and each goal's rally. Then (a 2.7.2 server leaves it out) whether we
        // have spent the week's one rally: the next comes at `week_ends_at`. Then (a 2.7.10 server
        // leaves it out) whether we play a Hard Mode character, and its own part of each goal.
        129 => CommunityData {
            now: i32, week_ends_at: i32, tier_names: List8<String>, bonus_name: String, rarities: List8<String>, goals: List8<CommunityGoal>,
            can_rally: Option<bool>, rally_minutes: Option<u8>, rally_multiplier: Option<u8>, rallies: Option<List8<CommunityRally>>,
            rally_spent: Option<bool>, hard: Option<bool>, hard_shares: Option<List8<HardShare>>,
        },
        // A claim's answer (kind 0 paid, 1 refused) or a popup: a tier or Overdrive level the
        // server reached (2), a goal completed (3), the week's new goals (4), someone's rare loot
        // (5).
        // A claim paid adds its loot rolls, for the reel; older servers leave them out.
        131 => CommunityNotice { kind: u8, title: String, text: String, rolls: Option<List8<CommunityRoll>> },
        // A world of stacked floors (the Stair Tower), on entering: how many tiles each floor is
        // above the one below, and the ground of the floors above the map (the map's own comes
        // in Update). From then on we walk at a height and say so before each Move (Height).
        132 => Layers { height: f32, tiles: List16<LayerTile> },
        // Someone's ping (for a client that sent PingMark 255 in this world): who (their object
        // id and name), what (PingMark's kinds), where (a world position and the height of its
        // floor) and the object it marks (0: none, else the ping follows it while we see it), and
        // who they are to us: 0 someone nearby, 1 our guild, 2 our party, 3 ourselves.
        135 => PingShow { player_id: i32, name: String, kind: u8, x: f32, y: f32, z: f32, target_id: i32, relation: u8 },
        // The Collection (after CollectionRequest): every piece of gear there is to collect, the ones
        // the account has had, and where the untiered gear comes from.
        137 => Collection { all: List16<u16>, have: List16<u16>, groups: List16<CollectionGroup>, shiny: Option<List16<u16>> },
        // The Pen Keeper's answer (after PetPenAct): the pet (0 for none), its size (0 Tiny to 3
        // Large, 255 any other; base_size the same), the shards he keeps for the account and how
        // many an Ambrosia takes, whether the act worked and what to say about it (empty for a plain
        // ask); then its level and what it does (from 2.6.4; older servers leave it out), then its
        // size as grown and what growing it costs (from 2.6.5), then how it's tuned (from 2.6.7).
        139 => PetPen { pet: u16, base_size: u8, size: u8, shards: i32, shards_needed: u8, ok: bool, message: String, level: Option<PetLevel>, grow: Option<PetGrow>, tune: Option<PetTune> },
        // The Nexus's places for the minimap (after NexusPlacesRequest): its NPCs and portals.
        141 => NexusPlaces { places: List16<NexusPlace> },
        // The answer to Corrupt (the Cosmic Anvil): whether it worked, the inventory slot, what went
        // wrong, how far each value moved (signed bytes: damage, range, rate of fire, stats) and
        // whether a staff's shots are now reversed.
        // The answer to Realmforge: whether it worked, the action, the item it made or changed, and
        // what went wrong. The forge storage's new counts come as ForgeShards.
        182 => RealmforgeResult { success: bool, action: u8, item: u16, message: String },
        161 => CorruptResult { success: bool, slot: u8, message: String, damage: u8, range: u8, rate: u8, stats: u8, reversed: bool },
        // The Scrying Glass in the Nexus (after Spectate 1 or 2): who it shows now. A new serial
        // starts the picture afresh: their object id in it (0: no one), name, the world's name,
        // its map's name and size (the larger side, as MapInfo's), its background and their class.
        163 => SpectateInfo { serial: u16, target_id: i32, name: String, world: String, map: String, size: i16, background: u8, object_type: u16 },
        // A message of what they see, for the picture of that serial: its own id, then its body.
        164 => SpectateFeed { serial: u16, kind: u8, body: Rest },
        // Their place in the list of those who can be watched (from 1, 0: none), how many there
        // are, how many have the big view open, and whether we picked them with the arrows.
        165 => SpectateStatus { index: u8, count: u8, watchers: u16, picked: bool },
        // A line of the big view's chat: kind 0 someone said it, 1 they came to watch, 2 they
        // left; who, their stars and name colour, and the text.
        166 => SpectateChat { kind: u8, name: String, stars: i32, name_color: i32, text: String },
        // With our Death, after Grave 255: we stay at our grave as a ghost, for this many ms at
        // most, and the connection stays open until we close it.
        169 => GraveInfo { ms: i32 },
        // The Arena's rounds (Season 2), after ArenaVote 255: kind 0 what the next fight will be
        // (while the votes are open), 1 a fight beginning, 2 an Empowered boss rising in it, 3 a
        // boss rush's next boss (2 and 3 with one round: the boss's name and type); the season, the
        // fight's first and last wave, and each round (`ArenaRoundInfo`).
        170 => ArenaRound { kind: u8, season: u8, wave: i32, last_wave: i32, rounds: List8<ArenaRoundInfo> },
        // The Realm Pass window (after PassAct 0, and after each act): the season (empty while
        // none runs) and our place in it, every tier's rewards and claims, the Wayfarer's Cache's
        // possible rewards, what earns pass XP, the auras and name colours, the next season, and
        // what a Gilded pass adds to the community goals' loot, whether the Gilded chat title
        // shows, and the pet effects and the one worn (older servers leave the last ones out).
        172 => PassData {
            now: i32, active: bool, season_key: String, season_name: String, theme: String,
            accent: i32, dark: i32, light: i32, starts_at: i32, ends_at: i32,
            xp: i32, xp_per_tier: i32, bonus_xp: i32, price: i32, gold: i32, gilded: bool,
            momentum: u8, pace_tier: u8, first_dungeon_ready: bool, caches_opened: i32,
            tiers: List8<PassTier>, cache: List8<PassReward>, sources: List8<PassSourceInfo>, dungeon_step: i32,
            auras: List8<PassCosmetic>, aura: u8, colors: List8<PassCosmetic>, color: u8,
            next_name: String, next_theme: String, next_starts_at: i32,
            community_luck: u8, community_rolls: u8,
            show_title: Option<bool>,
            pet_effects: Option<List8<PassCosmetic>>, pet_effect: Option<u8>,
            // from 2.7.6: the season's prizes; whether it has just begun and we haven't seen it
            // open (PassAct 8 says we have), with the season before's name, the tier we reached,
            // whether it was Gilded and what it paid at its end; the next season's colours and prizes
            prizes: Option<List8<PassReward>>, opening: Option<bool>,
            last_name: Option<String>, last_tier: Option<u8>, last_gilded: Option<bool>, last_paid: Option<List8<PassReward>>,
            next_accent: Option<i32>, next_dark: Option<i32>, next_light: Option<i32>, next_prizes: Option<List8<PassReward>>,
        },
        // Pass XP gained (after PassAct 0): how much, from what (`pass::source`), the total and
        // tier now, and whether Momentum added to it.
        173 => PassXp { gained: i32, source: u8, xp: i32, tier: u8, momentum: bool },
        // The answer to PassAct: a code (`pass::code`) with a tier or count, the server's English,
        // and what it paid (a claim's rewards, or what the caches rolled).
        174 => PassResult { code: u8, success: bool, count: i32, message: String, rewards: List8<PassReward> },
        // The Crucible's climb (`CrucibleMessage`): kind (`crucible::kind`: 0 the Threshold's
        // countdown, 1 an ascent begins, 2 a floor's champion arrives, 3 a phase, 4 a floor cleared,
        // 5 the rest before the next ascent, 6 the victory, 7 where the climb is, on arriving), the
        // floor (0 the Threshold), the phase (`crucible::cue_name`), the champion's type, seconds
        // (a countdown, a floor's or the climb's time) and the server's English.
        175 => Crucible { kind: u8, floor: u8, cue: u8, champion: u16, seconds: i32, text: String },
        // The Gilded dungeon guide (after GuideSubscribe 1): the shortest walk to the dungeon's
        // boss, as the tiles along it (every second one) with the boss's type and place and how
        // many tiles the walk is. No points: the guide goes away.
        177 => DungeonGuide { object_type: u16, x: f32, y: f32, length: i32, points: List16<GuidePoint> },
        // The answer to ReplayKeys 255: this world keeps death replays, so say which keys we hold.
        184 => ReplayKeysWanted {},
        // A new player's guide says a line over its head (after GuideHello): the line's id, for our
        // own words in our language, the number in it, and the server's English for one we don't know.
        187 => GuideLine { object_id: i32, line: String, n: i32, text: String },
        // Who of the Lantern Company is guiding us (its place in `newcomer::COMPANY`, 255: nobody), its
        // object and where it is, whether there's something to talk to it for, whether we sent the
        // guides away, and whether the Company is about at all.
        188 => GuideState { who: u8, object_id: i32, x: f32, y: f32, news: bool, off: bool, on: bool },
        // The Key & Pet Storage (after KeyPetsAct): whether the act worked and what to say about it
        // (empty for a plain ask), what each half holds and what one more costs, and every copy kept,
        // an item's together, in the order KeyPetsAct 2 counts them by.
        190 => KeyPets { ok: bool, message: String, keys: StorageHalf, pets: StorageHalf, items: List16<KeptItem> },
        // Everything there is to track in the realm (after Track 0): its lands, the dungeons its
        // monsters open, and the monsters, with how each stands here now.
        192 => TrackList { in_realm: bool, lands: List8<TrackLand>, dungeons: List8<TrackDungeon>, sources: List16<TrackSource> },
        // Where what we track is, when that changes (kind and id as Track's): 0 nothing's tracked, 1 a
        // monster stands at x, y, 2 it's somewhere in `land` and nobody has found it, 3 its event comes
        // to `land` after `wait` others, 4 none is here now, 5 we aren't in a realm, 6 the way to a
        // land, 7 the dungeon's portal is open at x, y. `source`: the monster to go to (0 none), with
        // the chance it opens the dungeon (tenths of a percent). x, y -1: nowhere in particular; land
        // 255: none; `waystone`: one worth teleporting to first (0 none).
        193 => TrackState { status: u8, kind: u8, id: u16, source: u16, object_id: i32, x: f32, y: f32, land: u8, chance: u16, wait: u8, waystone: i32 },
        // The land we've walked into, by its place in TrackList.
        194 => LandHere { land: u8 },
        // The answer to DeathFameAsk: what our death would pay now (the fame, the total, and every
        // bonus with what it would add, met or not).
        185 => DeathFame { base_fame: i32, total: i32, lines: List8<FameBonusLine> },
    }
}

messages! {
    /// Messages from the client to the world server.
    pub enum ClientMessage {
        // flags: bit 0, a Hard Mode character (the server's HardModeRules); an older server
        // reads none of it
        2 => Create { class_type: u16, skin_type: u16, flags: u8 },
        3 => PlayerShoot { time: i32, bullet_id: i32, container_type: i32, starting_pos: WorldPos, angle: f32 },
        4 => Move { tick_id: i32, time: i32, new_position: WorldPos, records: List16<MoveRecord> },
        5 => PlayerText { text: String },
        10 => UpdateAck {},
        13 => InvSwap { time: i32, position: WorldPos, slot_object1: SlotObject, slot_object2: SlotObject },
        14 => UseItem { time: i32, slot_object: SlotObject, item_use_pos: WorldPos, use_type: u8 },
        16 => Hello {
            build_version: String, game_id: i32, guid: String, password: String, key_time: i32,
            key: List16<u8>, map_json: LongString,
        },
        18 => InvDrop { slot_object: SlotObject },
        22 => Pong { serial: i32, time: i32 },
        24 => Load { char_id: i32 },
        27 => Teleport { object_id: i32 },
        28 => UsePortal { object_id: i32 },
        // currency (0 gold, 1 fame) for what sells for either (a closed vault chest); none
        // pays in the one it's priced in.
        30 => Buy { object_id: i32, currency: Option<u8> },
        33 => GroundDamage { time: i32, position: WorldPos },
        34 => PlayerHit { bullet_id: i32, object_id: i32 },
        35 => EnemyHit { time: i32, bullet_id: i32, target_id: i32, kill: bool },
        36 => AoeAck { time: i32, position: WorldPos },
        37 => ShootAck { time: i32 },
        38 => OtherHit { time: i32, bullet_id: i32, object_id: i32, target_id: i32 },
        39 => SquareHit { time: i32, bullet_id: i32, object_id: i32 },
        40 => GotoAck { time: i32 },
        41 => EditAccountList { account_list_id: i32, add: bool, object_id: i32 },
        44 => ChooseName { name: String },
        46 => CreateGuild { name: String },
        48 => GuildRemove { name: String },
        49 => GuildInvite { name: String },
        52 => RequestTrade { name: String },
        55 => ChangeTrade { offer: List16<bool> },
        57 => AcceptTrade { my_offer: List16<bool>, your_offer: List16<bool> },
        58 => CancelTrade {},
        63 => Escape {},
        66 => JoinGuild { guild_name: String },
        67 => ChangeGuildRank { name: String, guild_rank: i32 },
        70 => Reskin { skin_id: i32 },
        71 => PartyInvite { name: String },
        73 => JoinParty { leader: String, party_id: i32 },
        74 => UseStorage { kind: u8, action: u8 },
        76 => MarketSearch { item_type: i32 },
        78 => MarketBuy { id: i32 },
        80 => MarketAdd { slots: List8<u8>, price: i32, currency: i32, hours: i32 },
        82 => MarketRemove { id: i32 },
        84 => MarketMyOffers {},
        86 => BreakdownSlot { time: i32, slot: u8, object_id: i32 },
        88 => ViewRadius { radius: i32 },
        // Ask for QuestDamage (once a connection; a server without it ignores it).
        89 => QuestDamageSubscribe {},
        // Ask for QuestDamageFull instead (a server without it ignores it, and still sends
        // QuestDamage for the first).
        91 => QuestDamageFullSubscribe {},
        // Ask for FameStats (a server without it ignores it).
        93 => FameStatsSubscribe {},
        // The Divine Forge's window: ask for its recipes and prices, forge the recipe making
        // `result` from these inventory slots, or sell these slots for fame (an older server
        // ignores all three).
        95 => ForgeDataRequest {},
        97 => Forge { result: u16, slots: List8<u8> },
        98 => ForgeSell { slots: List8<u8> },
        // Take a shard out of the forge storage into the inventory (an older server doesn't
        // know it: send it only once ForgeShards came).
        101 => ForgeWithdraw { item: u16 },
        // Ask for QuestsData, and from then on QuestProgress and QuestNotice (an older server
        // ignores it, and the window stays empty).
        103 => QuestsRequest {},
        // Claim a quest (kind 0, its id), a period's bonus (1, "daily"...), the daily reward (2),
        // an achievement's tiers (3, its id), swap a quest (4, its id) or pick a name colour (5,
        // the rank, -1 for none).
        105 => QuestClaim { kind: u8, id: String },
        // The Enchanter's window: ask for the forge storage's shards (answered with ForgeShards),
        // and imprint the item in an inventory slot (an older server doesn't know either).
        109 => ImprintRequest {},
        // The stats picked for the Apotheosis of Balance follow (raised, lowered, lowered, by stat
        // index; 255 for none): an older server reads only the slot and the imprint.
        110 => Imprint { slot: u8, imprint: u8, raised: u8, lowered: u8, lowered2: u8 },
        // Imprint an Enthroned item in the vault, by chest and slot.
        113 => ImprintVaultApply { chest: u16, slot: u8, imprint: u8 },
        // The vault window: ask for VaultContents (an older server doesn't know it).
        114 => VaultContentsRequest {},
        // The vault window: move an empty chest to the Hard Mode section or back. Only sent once
        // VaultContents named the section, so never to a server without it.
        186 => VaultChestMove { chest: u16, hard: bool },
        // Ask for RealmEvents in this world (an older server ignores it, and none come).
        116 => RealmEventsSubscribe {},
        // The event our quest arrow should follow (an object id from RealmEvents), 0 for the
        // nearest. Only sent once RealmEvents came, so never to a server without it.
        118 => QuestPick { object_id: i32 },
        // A vote in the Arena: 0 for the next wave (again to take it back), 1 to 5 to combine that
        // many waves (1: no combining), 255 for ArenaVotes from now on. An older
        // server doesn't know it: 255 goes once per Arena, the rest only once ArenaVotes came.
        119 => ArenaVote { action: u8 },
        // The Marketplace window: the listings if they changed since this version (-1: we have
        // none), and our box and history. An older server doesn't know it, and never answers.
        // `gold` 1: we know listings in gold; `tax_totals` 1: we know cumulative tax totals.
        // `deals` 1 (2.6.12): we know offers, auctions, buy orders and prices.
        121 => MarketBrowse { version: i32, gold: Option<u8>, tax_totals: Option<u8>, deals: Option<u8> },
        // List an item for this many fame for this many hours: an inventory slot, or (from_vault)
        // a vault chest's slot.
        // `currency`: 0 gold, 1 fame (fame without it).
        // `auction` 1 (2.6.12, only once MarketListings said the server has deals): an auction
        // from `price`, with `buyout` to buy it now (0: none); `offers` 1: a fixed price takes
        // offers, 0 not.
        123 => MarketSell { from_vault: bool, chest: i32, slot: u8, price: i32, hours: i32, currency: Option<u8>, auction: Option<u8>, buyout: Option<i32>, offers: Option<u8> },
        // 1 buys listing `id` at the price we saw, 2 takes our listing `id` back, 3 collects box
        // item `id` (0: all that fit), 4 buys another listing slot at the price we saw (id 0; an
        // older server answers that it doesn't know it).
        124 => MarketAct { action: u8, id: i32, price: i32 },
        // The deals (2.6.12; only once MarketListings brought `max_offers`, an older server not
        // knowing it): 1 offer or bid `amount` on listing `id`, 2 take our offer `id` back, 3
        // accept offer `id` (at the `amount` we saw), 4 turn it down, 5 post a buy order for item
        // type `id`, `qty` at `amount` each for `hours` in `currency` (0 gold, 1 fame), 6 sell
        // inventory `slot`'s item to order `id` (at the `amount` we saw), 7 cancel our order
        // `id`, 8 ask for item type `id`'s last sales (MarketPrices), 9 ask for auction `id`'s
        // bids (MarketBids; a 2.7.0 server answers that it doesn't know it).
        178 => MarketDeal { action: u8, id: i32, amount: i32, slot: u8, qty: i16, hours: i32, currency: u8 },
        // A visit request: 1 lets them in, 0 doesn't; 255 (id unused), once in each world, says
        // we can show VisitRequests. An older server doesn't know it (one unknown message per
        // world).
        126 => VisitAnswer { id: i32, answer: u8 },
        // Ask for CommunityData, and from then on CommunityNotices (an older server doesn't know
        // it: one unknown message per world).
        128 => CommunityRequest {},
        // Claim a community goal's tier (100 on: its Overdrive levels, 253: all those waiting,
        // 255: its top's prize, 254: all it has waiting); no key claims everything waiting on
        // every goal.
        130 => CommunityClaim { key: String, tier: u8 },
        // Rally a goal by its run's key (a Gilded Realm Pass, once a run): everyone's help with it
        // counts double for a while. Only sent to a server whose CommunityData said we can.
        175 => CommunityBoost { key: String },
        // Whether we can show the Gilded dungeon guide (1), or no longer want it (0): said once in
        // each world. An older server doesn't know it.
        176 => GuideSubscribe { on: bool },
        // We know a new player's guide (GuideLine, GuideState): once in each world, when the quest
        // data has First Steps to do.
        187 => GuideHello {},
        // How high we walk, in tiles, just before each Move in a world of stacked floors (only
        // once Layers came, so never to a server without it).
        133 => Height { z: f32 },
        // A ping (the middle mouse button): 0 look here, 1 danger, 2 go here, 3 loot, 4 help; at a
        // world position and the height of its floor, marking an object (0: none). 255, once in
        // each world, says we can show PingShows. An older server doesn't know it (one unknown
        // message per world, and pings that go nowhere).
        134 => PingMark { kind: u8, x: f32, y: f32, z: f32, target_id: i32 },
        // The Collection in the vault: ask for Collection (an older server doesn't know it).
        136 => CollectionRequest {},
        // The Pen Keeper: 0 asks, 1 takes the pet back, 2 puts in the pet of the generator in
        // inventory slot `slot`, 3 raises it Small to Medium (a Superburger), 4 gives him the
        // inventory's Shards of the Mad God (he keeps them for the account), 5 raises it Medium to
        // Large with 25 of them; `petpen.rs` lists the rest. 15 (from 2.7.3) feeds several slots
        // at once: `slot` is how many, and `slots` them, a byte each (empty for every other act).
        // Answered by PetPen.
        138 => PetPenAct { action: u8, slot: u8, slots: Rest },
        // Ask for NexusPlaces, in the Nexus (an older server doesn't know it).
        140 => NexusPlacesRequest {},
        // Corrupt the Enthroned item in this inventory slot with an Unstable Essence, by the Cosmic
        // Anvil. Answered by CorruptResult.
        160 => Corrupt { slot: u8 },
        // The Realmforge, the Divine Forge's tab for the realm's lines: action (0 forge a UT, 1 forge
        // a Realmforged item from the UT in `slot`, 2 temper and 3 re-form the one in `slot`), the
        // item to make, and the form chosen. Answered by RealmforgeResult (an older server doesn't
        // know it).
        181 => Realmforge { action: u8, item_type: u16, slot: u8, form: u8 },
        // The Scrying Glass: 0 stop watching, 1 watch it (it's in view), 2 open its big view, 3 the
        // next player, 4 the one before, 5 close the big view, 6 stay on the one shown, 7 let the
        // glass pick again, 8 ask to join the one shown (a /visit request; from 2.6.3). An older
        // server doesn't know it.
        162 => Spectate { action: u8 },
        // A line in the big view's chat (or a /command).
        167 => SpectateSay { text: String },
        // 255, once in each world: we can stay at our grave as a ghost when we die (GraveInfo).
        // An older server doesn't know it.
        168 => Grave { action: u8 },
        // The Realm Pass: 0 ask for PassData (and from then on PassXp), 1 claim a tier (its
        // index; -1 every one waiting), 2 make the pass Gilded (the price shown, which must still
        // be the price), 3 wear an aura (its id; 0 none), 4 wear a name colour (its id; 0 none),
        // 5 open the Wayfarer's Caches, 6 show (1) or hide (0) the Gilded chat title (from 2.6.3),
        // 7 put a pet effect on (its id; 0 none), 8 the new season was seen opening (from 2.7.6).
        // An older server doesn't know it.
        171 => PassAct { kind: u8, value: i32 },
        // The keys we hold, for our death replay (`bsk_net::replay::keys` bits): 255, once in each
        // world, offers them; only once the server answers (ReplayKeysWanted) is each change sent.
        // An older server doesn't know it (one unknown message per world, and no answer).
        184 => ReplayKeys { keys: u8 },
        // The Key & Pet Storage: 0 asks, 1 stores the item in inventory slot `at`, 2 takes copy `at` of
        // an item out, 3 stores all of the inventory's keys (`at` 0) or pets (1), 4 and 5 hold one
        // more of each key or pet (`at`), for fame and for gold, at the price seen. Answered by
        // KeyPets. An older server doesn't know it (`keypets.rs` stops waiting).
        189 => KeyPetsAct { action: u8, item: u16, at: u16, price: i32 },
        // Tracking in the realm (`track.rs`): 0 asks for TrackList and says we know what comes of it, 1
        // tracks something from now on (kind 1 a dungeon by its portal, 2 a monster by its type, 3 a
        // land by its place in the list), 2 no more. Sent anew in each world. An older server doesn't
        // know it (one unknown message per world, and no answer).
        191 => Track { action: u8, kind: u8, id: u16 },
        // Ask what our death would pay now (the Records' Death fame), answered by DeathFame. An
        // older server ignores it.
        185 => DeathFameAsk {},
    }
}
