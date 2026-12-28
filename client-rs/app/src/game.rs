//! A game in progress: the world server connection, the session that keeps it alive, and the
//! world it describes. Changing worlds (portals, escaping to the nexus) is a Reconnect: a new
//! connection with the key the server handed out.

use crate::i18n::{tf, tn, tr};
use bsk_data::{GameData, ObjectClass};
use bsk_net::{GameSocket, SocketEvent, Target};
use bsk_proto::{
    AcceptTrade, Buy, CancelTrade, ChangeTrade, ClientMessage, EditAccountList, EnemyHit, Escape, GroundDamage, GuildInvite, Height,
    InvDrop, JoinGuild, JoinParty, List16, PartyInvite, RequestTrade, Teleport, TradeItem, InvSwap, OtherHit, PlayerHit, PlayerShoot, PlayerText,
    Reconnect, ServerMessage, SlotObject, SquareHit, UseItem, UsePortal, ViewRadius, WorldPos, ChangeGuildRank, ChooseName,
    CreateGuild, GuildRemove, Reskin, UseStorage,
};
use bsk_session::{Event, HelloParams, Join, Session};
use bsk_world::{Hit, MoveInput, Projectile, World};

/// The AIR client's default camera angle (`Parameters`: 7π/4).
pub const DEFAULT_CAMERA_ANGLE: f64 = 7.0 * std::f64::consts::PI / 4.0;
/// What Z resets the camera to: no turn, north at the top.
pub const RESET_CAMERA_ANGLE: f64 = 0.0;
/// `Parameters.PLAYER_ROTATE_SPEED`, radians per millisecond.
const ROTATE_SPEED: f64 = 0.003;
/// How long we must have been seen before a cloak makes us invisible again (ms).
const VISIBLE_BEFORE_INVISIBLE: i32 = 500;
/// `Map.MIN_VIEW_RADIUS` (the server's default sight) and `MAX_VIEW_RADIUS`, in tiles.
const MIN_VIEW_RADIUS: i32 = 15;
const MAX_VIEW_RADIUS: i32 = 40;

/// How often at most we tell the keys we hold (`Game::hold_keys`), and how long a tap of the
/// ability or the Nexus key stays lit.
const HELD_KEYS_GAP_MS: i32 = 40;
const HELD_KEY_TAP_MS: i32 = 250;

/// The keys we hold, as told for our death replay (`ReplayKeys`).
#[derive(Default)]
struct HeldKeys {
    /// Our world keeps death replays: it answered our offer (`ReplayKeysWanted`).
    wanted: bool,
    /// What we last told, and when.
    sent: u8,
    sent_at: i32,
    /// Until when a tap of the ability or the Nexus key stays lit.
    ability_until: i32,
    nexus_until: i32,
}

pub struct Game {
    socket: GameSocket,
    session: Session,
    target: Target,
    /// What Hello needs again on a reconnect.
    hello: HelloParams,
    pub char_id: i32,
    /// How we joined first: a Reconnect before a new character is made makes it there instead.
    join: Join,
    pub world: Option<World>,
    /// What to show while there's no world yet, or why the game ended.
    pub status: String,
    /// The round trip to the world server, ms, as its last Ping said (none from older servers).
    pub ping: Option<i32>,
    pub ended: bool,
    /// The connection closed after our death (the server is done with us).
    socket_done: bool,
    /// The character died (the game ended with its death).
    pub died: bool,
    /// The death's last moments in the world (`DYING_MS` of them) before the game ends: the world
    /// holds still and fades while the death is told.
    pub dying: Option<Dying>,
    /// Lingering at our grave as a ghost after the death (a server that keeps us, `GraveInfo`):
    /// watching, drifting and chatting until Continue.
    pub grave: Option<Grave>,
    /// Whether we stay at our grave when we die (Options, Gameplay); else the death goes
    /// straight on to its summary, as before. Set by the app each frame.
    pub linger: bool,
    /// The Gilded dungeon guide (`GuideSubscribe`): whether we ask for it (Options), the way
    /// the server last showed, and whether our world has said it knows it.
    pub guide_on: bool,
    pub guide: crate::guide::Guide,
    /// Who of the Lantern Company is guiding us through the First Steps, in this world, and
    /// whether we told it we know their lines (`newcomer.rs`).
    pub first_guide: Option<bsk_proto::GuideState>,
    first_guide_hello: bool,
    /// The option to see the Lantern Company's adventurers (their shots too).
    pub adventurers: bool,
    /// The key set to go to the Nexus, for a guide's words (empty: none to name).
    pub nexus_key: String,
    /// The keys we hold, as told for our death replay (`hold_keys`).
    held_keys: HeldKeys,
    /// When a white bag last landed near us, and whether a Shiny item was in it (its flash round
    /// the view, `whitebag`).
    pub white_bag_at: Option<(i32, bool)>,
    /// When the Duat's opening crawl began, while it plays (`crawl`).
    pub crawl: Option<i32>,
    /// Whether the server lets us skip it (we've seen it in this Duat, or the fight has begun).
    pub crawl_skip: bool,
    /// How many worlds we've entered (each `MapInfo`): a new one clears the windows' searches.
    pub maps_entered: u32,
    /// How many times we've changed worlds.
    pub reconnects: u32,
    pub camera_angle: f64,
    /// The time of the last `update`, for what happens between them (`say`).
    now: i32,
    out: Vec<ClientMessage>,
    /// The sight radius the server uses for us, and when we last changed it.
    sent_view_radius: i32,
    view_radius_sent_at: i32,
    /// Text rising over objects: damage numbers and the server's notifications.
    pub floaters: Vec<crate::view::Floater>,
    /// Speech balloons, one per speaker.
    pub bubbles: Vec<crate::view::Bubble>,
    /// The market's answers, for its window.
    pub market_events: Vec<crate::market::Event>,
    /// The Divine Forge's answers, for its window.
    pub forge_events: Vec<crate::forge::Event>,
    /// The vault window's answer (`VaultContents`), for main to hand over.
    pub vault_contents: Option<bsk_proto::VaultContents>,
    /// The Collection's (`Collection`) and the Pen Keeper's (`PetPen`) answers, likewise.
    pub collection: Option<bsk_proto::Collection>,
    pub pet_pen: Option<bsk_proto::PetPen>,
    /// The Key & Pet Storage's answer (`KeyPets`), likewise.
    pub key_pets: Option<bsk_proto::KeyPets>,
    /// The pet out as the Pen Keeper last told it (every `PetPen`, kept), for the character
    /// card's pet page, and when that page last asked for it.
    pub pet_out: Option<bsk_proto::PetPen>,
    pub pet_asked: Option<i32>,
    /// What our death would pay now (`DeathFame`), for the card's Records page and its Death
    /// fame panel, and when it was last asked for.
    pub death_fame: Option<bsk_proto::DeathFame>,
    pub death_fame_asked: Option<i32>,
    /// Quests, daily rewards and achievements, for the quest log (`quests.rs`).
    pub quest_events: Vec<crate::quests::Event>,
    /// The Realm Pass, for its window and the HUD's button (`pass.rs`).
    pub pass_events: Vec<crate::pass::Event>,
    /// The community goals and their banners, for their window (`community.rs`).
    pub community_events: Vec<crate::community::Event>,
    /// The server's chat lines held back while a community claim is answered and its loot rolls
    /// play on the reel, so the chat doesn't tell what they land on first (`claim_chat`).
    claim_hold: Option<ClaimHold>,
    /// Sound effects to play: (name, volume, is it a weapon's shot).
    pub sounds: Vec<(String, f32, bool)>,
    /// The map's music (`MapInfo.music`, `SwitchMusic`).
    pub music: Option<String>,
    /// Our level last tick, to hear a level up.
    last_level: i32,
    /// Damage we've done to quest monsters and chests, by object (`Parameters.DamageCounter`).
    pub dealt: std::collections::HashMap<i32, i32>,
    /// Who hit the quest and our own damage, as the server counts them, for the quest it's
    /// about.
    pub quest_damage: Option<QuestDamage>,
    /// The last bosses (quests) we hit that died, newest first (`BOSS_HISTORY` of them).
    pub boss_history: Vec<BossFight>,
    /// The Ascendants' forcefields up in this world (`ShowEffect` 41, looks 30 and 32): their
    /// anchor, middle, radius, when they fade and the percentage they take off our hits, which
    /// comes off the numbers we show for them as the server takes it off our health.
    forcefields: Vec<(i32, f64, f64, f64, i32, i32)>,
    /// The character's fame records by id (`FameStats`: kills, dungeons, shots...), as the
    /// server last sent them.
    pub fame_stats: std::collections::HashMap<u8, i32>,
    /// Who we've whispered with, newest last (Tab cycles through them).
    pub tellers: Vec<String>,
    /// The arena's wave and clock (`ArenaMenu`): wave, seconds, since when, running.
    pub arena: Option<(i32, i32, i32, bool)>,
    /// The Arena's votes (`ArenaVotes`), once asked for in this world (the first `ImminentArenaWave`
    /// asks).
    pub arena_votes: Option<bsk_proto::ArenaVotes>,
    arena_asked: bool,
    /// The Arena's rounds (`ArenaRound`, Season 2): the fight running, what the next one will be
    /// (while the votes are open), and the banner shown over the world (the message, and when).
    pub arena_fight: Option<bsk_proto::ArenaRound>,
    /// The Crucible's climb, once its first message comes in this world (`crucible.rs`).
    pub crucible: Option<crate::crucible::Climb>,
    /// The Arena's stage and a shift on its way (Season 3, `arena.rs`).
    pub arena_ring: crate::arena::Ring,
    /// The Arena's pickups and powers (Season 3, `arenapowers.rs`).
    pub arena_powers: crate::arenapowers::Powers,
    pub arena_next: Option<bsk_proto::ArenaRound>,
    pub arena_banner: Option<(bsk_proto::ArenaRound, i32)>,
    /// Staff's `/autoaim`: shots go at the nearest enemy. Only the server turns it on, with a line
    /// from `*AutoAim*` (a name no player can have); `--aim auto` asks for it.
    pub auto_aim: bool,
    /// `MapInfo.showDisplays`: the map shows your rank at the top right (the Nexus, the Vault...).
    pub show_displays: bool,
    /// Sparks, effects and area attacks.
    pub particles: crate::particles::Particles,
    /// Cherry blossom falling over the Nexus garden's forest (`<Petals/>` grounds).
    pub petals: crate::petals::Petals,
    /// The quest's object (`QuestObjId`), for the arrow and the boss bar.
    pub quest: Option<i32>,
    /// The maps seen of the last few worlds left (by game id, name and size; the squares known),
    /// so going back to one (a realm after the Nexus) shows the map as it was.
    seen_maps: Vec<(MapKey, Vec<(u32, u16)>)>,
    /// The current world's key in `seen_maps`.
    map_key: MapKey,
    /// The realm's events, side quests and waystones with its count to close (`RealmEvents`), for
    /// the events list at the top left and the minimap; none outside a realm.
    pub realm_events: Option<bsk_proto::RealmEvents>,
    /// The Nexus's places, for the minimap (`NexusPlaces`; none elsewhere).
    pub nexus_places: Vec<bsk_proto::NexusPlace>,
    /// The latest `NameResult` and `GuildResult`, for the window that asked.
    pub name_result: Option<(bool, String)>,
    pub guild_result: Option<(bool, String)>,
    pub trade: Option<Trade>,
    /// The latest invitation, and when it came.
    pub invite: Option<(Invite, i32)>,
    /// Someone's /visit waiting for our Yes or No (`VisitRequest`), in the corner.
    pub visit: Option<VisitAsk>,
    /// The Crucible Portal we're about to enter: its warning waits for Climb or Not now
    /// (`crucible::draw_ask`).
    pub crucible_ask: Option<i32>,
    /// The pings showing in this world (`PingShow`), and whether the server knows pings.
    pub pings: crate::pings::Marks,
    /// The Scrying Glass's messages, for its picture and big view (`glass.rs`).
    pub glass_events: Vec<ServerMessage>,
    /// `AccountList` 0 and 1: locked (starred) and ignored players' account ids.
    pub locked: std::collections::HashSet<String>,
    pub ignored: std::collections::HashSet<String>,
    next_teleport: i32,
    /// A held ability (`MultiPhase`: the ninja stars) whose key is down: its item. Its release
    /// (`release_ability`) throws it.
    held_ability: Option<i32>,
    /// Our item moves the server hasn't answered yet.
    swaps: crate::swaps::Swaps,
    /// A teleport just asked for: when, and `next_teleport` before it, put back if the server
    /// refuses it (`teleport_refused`), so a teleport that never happened costs no cooldown.
    teleport_asked: Option<(i32, i32)>,
    /// Dungeon keys the server says we have (`GlobalNotification`), as colours.
    pub keys: Vec<u32>,
    /// A gold discount the server just told us of (`GlobalNotification` kind 1), for its banner.
    pub gold_sale: Option<crate::goldsale::Notice>,
    /// The server asks how we found the game (true), or a new world came, where an earlier
    /// question doesn't belong (false): for the Nexus's card (`foundus.rs`).
    pub found_us: Option<bool>,
    /// When merchants last spoke (`Merchant.update`'s balloons every 5 s), and which message.
    merchant_talk: std::collections::HashMap<i32, (i32, usize)>,
    /// When the ability (Space) can be used again (`Player.nextAltAttack_`).
    next_ability: i32,
    /// Whether we're a Bard, or hear one's song: the lute's recordings are wanted (`lute.rs`).
    bard: bool,
    /// When our Bard may play the next note of a song (`use_ability`).
    next_note: i32,
    /// When we were last invisible: a plane walk (a teleport that makes us invisible) waits until we've been seen
    /// for `VISIBLE_BEFORE_INVISIBLE` ms, as the server does (`Player.UseItem.cs`).
    last_invisible: i32,
    /// What we sent, by message name (logged when the game closes).
    pub counts: std::collections::BTreeMap<&'static str, u32>,
    /// Chat, oldest first (kept across worlds, as the AIR client's TextBox is).
    pub chat: Vec<crate::hud::ChatLine>,
    /// When we last sent a command (a line starting `/`), ms: the server's lines that come in
    /// the next `REPLY_MS` answer it, and show even while the chat hides the game's own lines.
    asked_at: i32,
    /// A new version is ready: the next portal's Reconnect is kept in `held` for it, not
    /// followed (see `update.rs`).
    pub hold_reconnect: bool,
    pub held: Option<Reconnect>,
    /// This connection follows a portal handed over by the version before: if its key no
    /// longer works, go to the Nexus instead.
    pub fallback_to_nexus: bool,
    /// The connection dropped while we played, and we're trying to get back in (to the Nexus).
    lost: Option<Lost>,
    /// The server refused or ended this connection itself (a Failure): its closing is final.
    refused: bool,
}

/// A connection that dropped in the game: how many times we've tried to get back, and when the
/// next try is due (none while one is under way).
struct Lost {
    tries: u32,
    next_at: Option<i32>,
}

/// How long to wait before each try at getting back in after a dropped connection, ms: about two
/// minutes in all, long enough for a restarting server or the account lock of the dropped
/// connection ("Account in Use") to clear.
const RECONNECT_DELAYS: [i32; 12] = [500, 1000, 2000, 3000, 5000, 8000, 10_000, 15_000, 15_000, 20_000, 20_000, 20_000];

/// Someone who hit a boss: their name, class (0: not known) and damage.
#[derive(Clone, Debug)]
pub struct Hitter {
    pub name: String,
    pub class: u16,
    pub damage: i32,
    /// Assist credit: what their healing and buffing counts for in the loot.
    pub assist: i32,
}

/// Who hit the quest, as the server last said, with the quest's name and type as we last saw
/// them (it may be gone by the time it dies).
#[derive(Clone, Debug)]
pub struct QuestDamage {
    pub object_id: i32,
    pub name: String,
    pub object_type: u16,
    pub hitters: Vec<Hitter>,
    pub mine: i32,
    pub mine_assist: i32,
}

/// Everyone in a `QuestDamageFull`: their damage, with assist credit on the damage dealer's row
/// or a row of its own for a helper who never hit it; most of both first.
pub fn full_hitters(d: &bsk_proto::QuestDamageFull) -> Vec<Hitter> {
    let mut hitters: Vec<Hitter> = d.hitters.iter().map(|h| Hitter { name: h.name.clone(), class: h.class, damage: h.damage, assist: 0 }).collect();
    for a in d.assists.iter().flat_map(|a| a.iter()) {
        match hitters.iter_mut().find(|h| h.name == a.name) {
            Some(h) => h.assist = a.damage,
            None => hitters.push(Hitter { name: a.name.clone(), class: a.class, damage: 0, assist: a.damage }),
        }
    }
    hitters.sort_by_key(|h| std::cmp::Reverse(h.damage + h.assist));
    hitters
}

/// A boss we hit that died, and who hit it.
#[derive(Clone, Debug)]
pub struct BossFight {
    pub object_id: i32,
    pub name: String,
    pub object_type: u16,
    pub max_hp: i32,
    pub hitters: Vec<Hitter>,
    pub mine: i32,
    pub mine_assist: i32,
    /// Our name then.
    pub me: String,
}

/// How many of the last bosses are kept.
pub const BOSS_HISTORY: usize = 3;

/// A trade in progress (`TradePanel`): both sides' items and what each offers.
#[derive(Clone, Debug)]
pub struct Trade {
    pub partner: String,
    pub mine: Vec<TradeItem>,
    pub theirs: Vec<TradeItem>,
    pub my_offer: Vec<bool>,
    pub their_offer: Vec<bool>,
    /// They accepted these offers; we did.
    pub they_accepted: bool,
    pub i_accepted: bool,
    /// When either side last changed its offer: accepting waits a moment after.
    pub changed_at: i32,
}

/// How long accepting waits after an offer changes, ms.
pub const TRADE_ACCEPT_DELAY: i32 = 3000;

impl Trade {
    /// `TradePanel.checkTrade`: whether each side has room for what it gets.
    pub fn space_ok(&self) -> (bool, bool) {
        let count = |offer: &[bool]| offer.iter().filter(|&&o| o).count() as i32;
        let empty = |items: &[TradeItem]| items.iter().skip(4).filter(|i| i.item <= 0).count() as i32;
        let (mine, theirs) = (count(&self.my_offer), count(&self.their_offer));
        (theirs - mine - empty(&self.mine) <= 0, mine - theirs - empty(&self.theirs) <= 0)
    }
}

/// Something someone asked of us, answered in the interact area.
#[derive(Clone, Debug, PartialEq, Eq)]
pub enum Invite {
    Trade { name: String },
    Party { name: String, party_id: i32 },
    Guild { name: String, guild: String },
}

/// Someone asking to join us where we are, or asking us to come to them (`VisitRequest`): the
/// request's id, who, where, and when it runs out (the game's clock, ms). Answered with
/// `VisitAnswer`; it never blocks play.
#[derive(Clone, Debug, PartialEq, Eq)]
pub struct VisitAsk {
    pub id: i32,
    pub name: String,
    pub world: String,
    /// A /summon: we'd go to their `world`, rather than them coming to ours.
    pub summon: bool,
    pub until: i32,
    /// How long it was given (ms), for the bar running down.
    pub total: i32,
}

/// `Character.damage`: a character's hurt sound, or its death sound when it dies of it.
fn hurt_sound(data: &GameData, object_type: u16, dead: bool) -> Option<String> {
    let d = data.objects.get(&object_type)?;
    if !(d.class == ObjectClass::Character || d.player) {
        return None;
    }
    let (tag, fallback) = if dead { ("DeathSound", "monster/default_death") } else { ("HitSound", "monster/default_hit") };
    Some(d.xml.text_of(tag).map_or(fallback, str::trim).to_owned())
}

/// How long the death is shown in the world before the fame summary, ms.
pub const DYING_MS: i32 = 4200;
/// From when a click or key may skip the rest of it, ms (so the shot that was being fired
/// doesn't skip it).
pub const DYING_SKIP_MS: i32 = 900;

/// The character's death, as it plays out in the world.
pub struct Dying {
    /// When it died (the game's clock).
    pub at: i32,
    /// Who killed it, as the server says.
    pub killed_by: String,
    /// The end was asked for early (a click or a key).
    pub skipped_at: Option<i32>,
}

impl Dying {
    /// How far into the death we are, ms (a skip jumps to the closing fade).
    pub fn elapsed(&self, now: i32) -> i32 {
        let t = now - self.at;
        match self.skipped_at {
            Some(at) => t.max(DYING_MS - DYING_FADE_MS + (now - at)),
            None => t,
        }
    }
}

/// The closing fade to black, ms.
pub const DYING_FADE_MS: i32 = 700;

/// When, into the death, a ghost rises from it (lingering at the grave), ms: the death has been
/// told, before its fade to black.
pub const GRAVE_RISE_MS: i32 = 3000;
/// How long Continue takes to fade the world out, ms.
pub const GRAVE_LEAVE_MS: i32 = 650;

/// Lingering at our grave as a ghost (`GraveInfo`).
pub struct Grave {
    /// Who killed us, as the server says.
    pub killed_by: String,
    /// When our time as a ghost runs out (the game's clock), as the server says.
    pub until: i32,
    /// When we rose from the death (the game's clock), once its telling is done.
    pub risen_at: Option<i32>,
    /// The player our ghost drifts after (their object id), and when we picked them.
    pub follow: Option<(i32, i32)>,
    /// Continue was asked for, when: the world fades out, then the death's summary.
    pub leaving_at: Option<i32>,
}

impl Grave {
    /// Ms since we rose (0 before).
    pub fn risen(&self, now: i32) -> i32 {
        self.risen_at.map_or(0, |at| (now - at).max(0))
    }
}

/// `Player.MS_BETWEEN_TELEPORT`.
const TELEPORT_COOLDOWN: i32 = 10_000;
/// `UseItem`'s use types for a held ability (the server's `START_USE` and `END_USE`).
const USE_START: u8 = 1;
const USE_END: u8 = 2;
/// How long after a teleport the server's refusal of it is looked for (ms).
const TELEPORT_REFUSAL_MS: i32 = 3_000;

/// How many chat lines to keep.
const CHAT_KEEP: usize = 500;
/// How long after a command the server's lines count as its answer, ms (`Game::asked_at`).
const REPLY_MS: i32 = 3000;

/// How long a community claim's chat lines wait for its answer before they go anyway (ms).
const CLAIM_HOLD_MS: i32 = 5000;

/// The server's chat lines held from a community claim until its reel has played: the lines,
/// when the holding started (the first check after the claim), and whether it's been answered.
struct ClaimHold {
    lines: Vec<bsk_proto::Text>,
    since: Option<i32>,
    answered: bool,
}

/// A world's map, to know it again: its game id, name and size.
type MapKey = (i32, String, i32, i32);
/// How many worlds' maps are kept after leaving them.
const SEEN_MAPS: usize = 3;

impl Game {
    /// Connect and load a character, or create one (`Join::Create`).
    pub fn start(target: Target, hello: HelloParams, join: Join) -> Self {
        let socket = GameSocket::connect(&target);
        let char_id = match join {
            Join::Load { char_id } => char_id,
            Join::Create { .. } => -1,
        };
        let (session, first) = Session::start(clone_hello(&hello), join);
        let mut game = Self {
            socket,
            session,
            status: tf!("Connecting to {host}:{port}…", host = target.host, port = target.port),
            ping: None,
            target,
            hello,
            char_id,
            join,
            world: None,
            ended: false,
            socket_done: false,
            died: false,
            dying: None,
            grave: None,
            linger: true,
            guide_on: true,
            guide: crate::guide::Guide::default(),
            first_guide: None,
            first_guide_hello: false,
            adventurers: true,
            nexus_key: String::new(),
            held_keys: HeldKeys::default(),
            white_bag_at: None,
            crawl: None,
            crawl_skip: false,
            maps_entered: 0,
            reconnects: 0,
            camera_angle: DEFAULT_CAMERA_ANGLE,
            now: 0,
            out: Vec::new(),
            sent_view_radius: MIN_VIEW_RADIUS,
            view_radius_sent_at: i32::MIN / 2,
            floaters: Vec::new(),
            bubbles: Vec::new(),
            tellers: Vec::new(),
            sounds: Vec::new(),
            market_events: Vec::new(),
            forge_events: Vec::new(),
            vault_contents: None,
            collection: None,
            pet_pen: None,
            key_pets: None,
            pet_out: None,
            pet_asked: None,
            death_fame: None,
            death_fame_asked: None,
            quest_events: Vec::new(),
            pass_events: Vec::new(),
            community_events: Vec::new(),
            claim_hold: None,
            music: None,
            last_level: 0,
            dealt: Default::default(),
            quest_damage: None,
            boss_history: Vec::new(),
            forcefields: Vec::new(),
            fame_stats: Default::default(),
            arena: None,
            arena_votes: None,
            arena_asked: false,
            arena_fight: None,
            arena_next: None,
            arena_banner: None,
            crucible: None,
            arena_ring: Default::default(),
            arena_powers: Default::default(),
            auto_aim: false,
            show_displays: false,
            particles: Default::default(),
            petals: Default::default(),
            quest: None,
            seen_maps: Vec::new(),
            map_key: (0, String::new(), 0, 0),
            realm_events: None,
            nexus_places: Vec::new(),
            name_result: None,
            guild_result: None,
            trade: None,
            invite: None,
            visit: None,
            crucible_ask: None,
            pings: Default::default(),
            glass_events: Vec::new(),
            locked: Default::default(),
            ignored: Default::default(),
            next_teleport: 0,
            held_ability: None,
            swaps: Default::default(),
            teleport_asked: None,
            keys: Vec::new(),
            gold_sale: None,
            found_us: None,
            merchant_talk: Default::default(),
            next_ability: 0,
            next_note: 0,
            bard: false,
            last_invisible: i32::MIN / 2,
            counts: Default::default(),
            chat: Vec::new(),
            asked_at: i32::MIN / 2,
            hold_reconnect: false,
            held: None,
            fallback_to_nexus: false,
            lost: None,
            refused: false,
        };
        game.socket.send(&first);
        game
    }

    /// `GameServerConnection.onReconnect`: connect again, to another server if the message
    /// names one, with its game id and key.
    pub fn reconnect(&mut self, r: &Reconnect) {
        self.reconnects += 1;
        self.socket.close();
        if !r.host.is_empty() {
            self.target.host = r.host.clone();
            self.target.port = r.port as u16;
        }
        self.hello.game_id = r.game_id;
        self.hello.key_time = r.key_time;
        self.hello.key = r.key.0.clone();
        self.refused = false;
        self.socket = GameSocket::connect(&self.target);
        let (session, first) = Session::start(clone_hello(&self.hello), self.join.again(self.char_id));
        self.session = session;
        self.socket.send(&first);
        self.remember_map();
        self.world = None;
        // a trade never follows us into another world: the server ends it when we leave, but its
        // TradeDone can be lost in the switch (both players taking the same portal)
        self.trade = None;
        self.sent_view_radius = MIN_VIEW_RADIUS;
        self.status = tf!("Entering {world}…", world = r.name);
    }

    /// Keeps the map seen of the world being left (`seen_maps`), the oldest let go past SEEN_MAPS.
    fn remember_map(&mut self) {
        let Some(old) = &self.world else { return };
        self.seen_maps.retain(|(k, _)| *k != self.map_key);
        self.seen_maps.push((self.map_key.clone(), old.known_squares()));
        if self.seen_maps.len() > SEEN_MAPS {
            self.seen_maps.remove(0);
        }
    }

    /// Connect again, to the Nexus.
    fn go_to_nexus(&mut self) {
        let nexus = Reconnect {
            name: "Nexus".into(),
            host: String::new(),
            port: self.target.port as i32,
            game_id: bsk_session::NEXUS_GAME_ID,
            key_time: -1,
            key: Default::default(),
        };
        self.reconnect(&nexus);
    }

    /// The connection closed without the server refusing it (a server or the network went
    /// away): if we were in the game, schedule a try at getting back in, to the Nexus. Returns
    /// whether one is scheduled; if not, the game ends as before.
    fn retry_after_drop(&mut self, now: i32) -> bool {
        let playing = self.world.as_ref().is_some_and(|w| w.me.is_some());
        let tries = match &self.lost {
            Some(lost) => lost.tries,
            None if playing && !self.died && !self.refused => 0,
            None => return false,
        };
        let Some(delay) = RECONNECT_DELAYS.get(tries as usize) else {
            self.lost = None;
            return false;
        };
        self.socket.close();
        self.remember_map();
        self.world = None;
        self.trade = None;
        self.invite = None;
        self.status = tr("Connection lost: getting you back in…").into();
        self.lost = Some(Lost { tries: tries + 1, next_at: Some(now + delay) });
        true
    }

    /// Where a Reconnect goes: its own server, or this one when it names none.
    #[cfg_attr(target_arch = "wasm32", allow(dead_code))] // updates are desktop-only
    pub fn reconnect_target(&self, r: &Reconnect) -> (String, u16) {
        if r.host.is_empty() {
            (self.target.host.clone(), self.target.port)
        } else {
            (r.host.clone(), r.port as u16)
        }
    }

    /// Handle everything the server sent since the last frame.
    pub fn poll(&mut self, now: i32, data: &GameData) {
        // A portal kept for the new version: this connection is closed, and its closing isn't
        // the game ending.
        if self.held.is_some() {
            return;
        }
        // Dead: the death plays out over the world. A server that keeps us at our grave goes on
        // sending it (we rise as a ghost once the death is told); one that's done with us closes
        // the connection, which ends nothing before the death has been shown.
        if let Some(d) = &self.dying {
            let t = d.elapsed(now);
            let haunting = self.linger && self.grave.is_some();
            if haunting && t >= GRAVE_RISE_MS {
                log::info!("rose as a ghost");
                self.dying = None;
                if let Some(g) = &mut self.grave {
                    g.risen_at = Some(now);
                }
                if let Some(w) = &mut self.world {
                    w.ghost = true;
                }
                self.sounds.push(("spell/light_heal".into(), 0.55, false));
            } else if !haunting && t >= DYING_MS {
                self.ended = true;
                return;
            }
        }
        // Continue: once the world has faded, on to the death's summary.
        if let Some(g) = &self.grave {
            if g.leaving_at.is_some_and(|at| now - at >= GRAVE_LEAVE_MS) || (g.risen_at.is_some() && now >= g.until) {
                self.ended = true;
                return;
            }
        }
        if let Some(Lost { tries, next_at: Some(at) }) = &self.lost {
            if now < *at {
                return;
            }
            let tries = *tries;
            log::info!("reconnecting to the Nexus (try {tries})");
            self.go_to_nexus();
            self.status = tr("Connection lost: getting you back in…").into();
            self.lost = Some(Lost { tries, next_at: None });
        }
        while let Some(event) = self.socket.poll() {
            match event {
                SocketEvent::Connected => {
                    if self.lost.is_none() {
                        self.status = tr("Connected, entering the game…").into();
                    }
                }
                SocketEvent::Closed(why) => {
                    log::info!("disconnected: {why}");
                    // dead: the server is done with us (or our ghost's time is up); the death
                    // plays out, then its summary
                    if self.died {
                        self.socket_done = true;
                        if self.dying.is_none() {
                            self.ended = true;
                        }
                        break;
                    }
                    if self.retry_after_drop(now) {
                        break;
                    }
                    // The server said why it ended this connection (a Failure): keep its words,
                    // not the socket's closing. A connection that never opened: say so plainly,
                    // not with the socket's error and address.
                    self.status = if self.refused && !self.status.is_empty() {
                        std::mem::take(&mut self.status)
                    } else if why.starts_with("can't connect") || why.contains("/ws/") {
                        tr("Can't reach the game server. Check your internet connection and try again.").into()
                    } else {
                        tf!("Disconnected: {why}", why)
                    };
                    self.ended = true;
                }
                SocketEvent::Message(mut msg) => {
                    crate::content::localise(&mut msg);
                    self.handle(&msg, now, data)
                }
            }
            if self.ended || self.socket_done {
                break;
            }
        }
    }

    /// The quest's damage as the server sent it, with its name and type while we can see it.
    fn set_quest_damage(&mut self, object_id: i32, object_type: Option<u16>, hitters: Vec<Hitter>, mine: (i32, i32), data: &GameData) {
        let seen = self.world.as_ref().and_then(|w| w.objects.get(&object_id)).map(|o| {
            let desc = data.objects.get(&o.object_type);
            let name = o.name().map(crate::content::object_name).or_else(|| desc.map(|d| d.display_id.clone())).unwrap_or_default();
            (name, o.object_type)
        });
        let kept = self.quest_damage.as_ref().filter(|q| q.object_id == object_id).map(|q| (q.name.clone(), q.object_type));
        // Gone already (it died the moment we heard of it): named by its type, as the server
        // says it.
        let named = object_type.map(|t| (data.objects.get(&t).map(|d| d.display_id.clone()).unwrap_or_default(), t));
        let (name, object_type) = seen.or(kept).or(named).unwrap_or_default();
        self.quest_damage = Some(QuestDamage { object_id, name, object_type, hitters, mine: mine.0, mine_assist: mine.1 });
    }

    fn handle(&mut self, msg: &ServerMessage, now: i32, data: &GameData) {
        // The session answers first (a NewTick's Move goes out before its statuses apply, as
        // GameServerConnection.onNewTick does).
        let event = self.session.handle(msg, now, &mut self.out);
        // Newer servers put the recent round trip in each Ping, -1 until they've measured one
        // (older ones sent a lifetime average of half of it).
        if let ServerMessage::Ping(p) = msg {
            self.ping = (p.round_trip_time >= 0).then_some(p.round_trip_time);
        }
        // Shots from an owner we don't know (or that died) are acknowledged with -1, as
        // GameServerConnection.onEnemyShoot / onServerPlayerShoot do.
        let unknown_owner = |id: i32| self.world.as_ref().and_then(|w| w.objects.get(&id)).is_none_or(|o| o.dead);
        let owner = match msg {
            ServerMessage::EnemyShoot(e) => Some(e.owner_id),
            ServerMessage::ServerPlayerShoot(s) => Some(s.owner_id),
            _ => None,
        };
        if owner.is_some_and(unknown_owner) {
            for m in self.out.iter_mut() {
                if let ClientMessage::ShootAck(ack) = m {
                    ack.time = -1;
                }
            }
        }
        let sent_move = self.out.iter().any(|m| matches!(m, ClientMessage::Move(_)));
        // on stacked floors, the height we walk at goes just before the Move
        if let Some(world) = self.world.as_ref().filter(|w| sent_move && w.levels.is_some()) {
            let at = self.out.iter().position(|m| matches!(m, ClientMessage::Move(_))).unwrap_or(0);
            self.out.insert(at, Height { z: world.my_z() as f32 }.into());
        }
        for m in self.out.drain(..) {
            self.socket.send(&m);
        }
        if let Some(world) = &mut self.world {
            if sent_move {
                world.on_move(data);
            }
        }
        match event {
            Some(Event::MapInfo(info)) => {
                self.remember_map();
                self.maps_entered += 1;
                self.held_ability = None;
                self.swaps.clear();
                // the last world's quest: its id is some other object here (a building, a wall),
                // whose picture the quest arrow drew at the view's edge until a new quest came
                self.quest = None;
                self.guide.clear();
                self.found_us = Some(false);
                self.first_guide = None;
                self.first_guide_hello = false;
                self.white_bag_at = None;
                self.crawl = None;
                self.map_key = (self.hello.game_id, info.name.clone(), info.width as i32, info.height as i32);
                let mut world = World::new(info.width as i32, info.height as i32, &info.display_name, info.seed);
                world.background = info.background;
                world.realm_bond = matches!(info.name.as_str(), "Realm of the Mad God" | "Realm 2");
                log::info!("map {} ({}x{}), background {}", info.name, info.width, info.height, info.background);
                if let Some((_, squares)) = self.seen_maps.iter().find(|(k, _)| *k == self.map_key) {
                    world.restore_squares(squares);
                }
                self.world = Some(world);
                self.particles.clear();
                self.forcefields.clear();
                self.arena = None;
                self.arena_votes = None;
                self.arena_asked = false;
                self.arena_fight = None;
                self.arena_next = None;
                self.crucible = None;
                self.arena_ring = Default::default();
                self.arena_powers = Default::default();
                self.arena_banner = None;
                self.pings.clear();
                self.show_displays = info.show_displays;
                self.music = Some(info.music.clone());
                self.last_level = 0;
                self.dealt.clear();
                self.status = tf!("Entering {world}…", world = info.display_name);
            }
            Some(Event::Joined { object_id, char_id }) => {
                if let Some(lost) = self.lost.take() {
                    log::info!("back in after a dropped connection ({} tries)", lost.tries);
                    self.add_chat("", "", tr("The connection dropped: you're back in the Nexus."), 0, 0, -1, now);
                }
                // A new character has its id now; reconnects load it.
                self.char_id = char_id;
                if let Some(w) = &mut self.world {
                    w.me = Some(object_id);
                }
                // The quest's top damage dealers, from now on.
                self.quest_damage = None;
                self.fallback_to_nexus = false;
                self.socket.send(&bsk_proto::QuestDamageSubscribe {}.into());
                self.socket.send(&bsk_proto::QuestDamageFullSubscribe {}.into());
                self.socket.send(&bsk_proto::FameStatsSubscribe {}.into());
                // a realm's events, for the events list (a world that isn't a realm sends none)
                self.realm_events = None;
                self.socket.send(&bsk_proto::RealmEventsSubscribe {}.into());
                // the Nexus's places, for the minimap
                self.nexus_places.clear();
                if self.map_name() == "Nexus" {
                    self.socket.send(&bsk_proto::NexusPlacesRequest {}.into());
                }
                // quests: the HUD's badge counts what waits, so ask in every world
                self.socket.send(&bsk_proto::QuestsRequest {}.into());
                // the Realm Pass likewise: its tier on the HUD, and every gain from now on
                self.socket.send(&bsk_proto::PassAct { kind: crate::pass::act::REQUEST, value: 0 }.into());
                // community goals: to say when one of their rewards waits, and for their banners
                self.socket.send(&bsk_proto::CommunityRequest {}.into());
                // we can show visit and summon requests, in the corner
                self.socket.send(&bsk_proto::VisitAnswer { id: 0, answer: 255 }.into());
                self.socket.send(&bsk_proto::VisitAnswer { id: 0, answer: 254 }.into());
                // we can show pings (a server that knows them answers, and only then do we ping)
                self.socket.send(&bsk_proto::PingMark { kind: crate::pings::HELLO, x: 0.0, y: 0.0, z: 0.0, target_id: 0 }.into());
                // we can stay at our grave as a ghost when we die
                self.socket.send(&bsk_proto::Grave { action: 255 }.into());
                // we can say which keys we hold, for a death replay (a world that keeps them answers)
                self.held_keys = HeldKeys::default();
                self.socket.send(&bsk_proto::ReplayKeys { keys: bsk_net::replay::keys::OFFER }.into());
                // and show a Gilded pass's way to a dungeon's boss
                if self.guide_on {
                    self.socket.send(&bsk_proto::GuideSubscribe { on: true }.into());
                }
                self.status.clear();
            }
            Some(Event::Failure { description, .. }) => {
                // A handed-over portal whose key ran out: the Nexus instead.
                if std::mem::take(&mut self.fallback_to_nexus) && self.world.as_ref().is_none_or(|w| w.me.is_none()) {
                    log::info!("{description}: going to the Nexus instead");
                    self.go_to_nexus();
                    return;
                }
                // Getting back in after a dropped connection: the server may not have let go of
                // the old one yet. Try again in a moment (when this connection's Closed comes).
                if self.lost.is_some() && description.starts_with("Account in Use") {
                    log::info!("{description}: trying again");
                    self.socket.close();
                    return;
                }
                self.lost = None;
                self.refused = true;
                self.status = description;
            }
            Some(Event::Reconnect(r)) => {
                // (a character not made yet has no id for the new version to load)
                if self.hold_reconnect && self.char_id >= 0 {
                    // Kept for the new version, which goes through the portal instead.
                    self.socket.close();
                    self.world = None;
                    self.status = tf!("Entering {world}…", world = r.name);
                    self.held = Some(r);
                    return;
                }
                self.reconnect(&r);
                return;
            }
            None => {}
        }
        match msg {
            ServerMessage::QuestObjId(q) => self.quest = Some(q.object_id),
            ServerMessage::DungeonGuide(g) => self.guide.set(g, now),
            ServerMessage::QuestDamage(d) => {
                let hitters = d.top.iter().map(|s| Hitter { name: s.name.clone(), class: 0, damage: s.damage, assist: 0 }).collect();
                self.set_quest_damage(d.object_id, None, hitters, (d.mine, 0), data);
            }
            ServerMessage::FameStats(f) => self.fame_stats = f.stats.iter().map(|s| (s.id, s.value)).collect(),
            ServerMessage::DeathFame(d) => self.death_fame = Some(d.clone()),
            ServerMessage::QuestDamageFull(d) => {
                let hitters = full_hitters(d);
                let mine_assist = d.mine_assist.unwrap_or(0);
                self.set_quest_damage(d.object_id, Some(d.object_type), hitters, (d.mine, mine_assist), data);
                // It died: kept if we hit it or helped.
                if d.dead && (d.mine > 0 || mine_assist > 0) {
                    if let Some(q) = self.quest_damage.clone().filter(|q| q.object_id == d.object_id) {
                        self.boss_history.retain(|b| b.object_id != q.object_id);
                        let me = self.world.as_ref().and_then(|w| w.player()).and_then(|p| p.name()).unwrap_or("").to_owned();
                        self.boss_history.insert(0, BossFight { object_id: q.object_id, name: q.name, object_type: q.object_type, max_hp: d.max_hp, hitters: q.hitters, mine: d.mine, mine_assist, me });
                        self.boss_history.truncate(BOSS_HISTORY);
                    }
                }
            }
            ServerMessage::TradeRequested(t) => {
                self.invite = Some((Invite::Trade { name: t.name.clone() }, now));
                self.add_chat("", "", &tf!("{name} wants to trade with you.", name = t.name), 0, 0, -1, now);
            }
            ServerMessage::TradeStart(t) => {
                self.invite = None;
                self.trade = Some(Trade {
                    partner: t.your_name.clone(),
                    my_offer: t.my_items.0.iter().map(|i| i.included).collect(),
                    their_offer: t.your_items.0.iter().map(|i| i.included).collect(),
                    mine: t.my_items.0.clone(),
                    theirs: t.your_items.0.clone(),
                    they_accepted: false,
                    i_accepted: false,
                    changed_at: now,
                });
            }
            ServerMessage::TradeChanged(c) => {
                if let Some(trade) = &mut self.trade {
                    trade.their_offer = c.offer.0.clone();
                    (trade.they_accepted, trade.i_accepted, trade.changed_at) = (false, false, now);
                }
            }
            ServerMessage::TradeAccepted(a) => {
                if let Some(trade) = &mut self.trade {
                    trade.they_accepted = a.my_offer.0 == trade.my_offer && a.your_offer.0 == trade.their_offer;
                }
            }
            ServerMessage::TradeDone(d) => {
                self.trade = None;
                // GameServerConnection.onTradeDone: a server line, whatever the code.
                self.add_chat("", "", &d.description, 0, 0, -1, now);
            }
            ServerMessage::InvitedToParty(p) => self.invite = Some((Invite::Party { name: p.name.clone(), party_id: p.party_id }, now)),
            ServerMessage::InvitedToGuild(g) => {
                self.invite = Some((Invite::Guild { name: g.name.clone(), guild: g.guild_name.clone() }, now));
            }
            ServerMessage::NameResult(n) => {
                if n.success {
                    self.add_chat("", "", tr("Your name has been changed."), 0, 0, -1, now);
                }
                self.name_result = Some((n.success, n.error_text.clone()));
            }
            ServerMessage::GuildResult(g) => {
                self.guild_result = Some((g.success, g.error_text.clone()));
                if !g.error_text.is_empty() {
                    self.add_chat(if g.success { "" } else { "*Error*" }, "", &g.error_text, 0, 0, -1, now);
                }
            }
            ServerMessage::AccountList(l) => {
                let ids: std::collections::HashSet<String> = l.account_ids.0.iter().cloned().collect();
                match l.account_list_id {
                    0 => self.locked = ids,
                    1 => self.ignored = ids,
                    _ => {}
                }
            }
            ServerMessage::BuyResult(b) => {
                let name = if b.result == 0 { "" } else { "*Error*" };
                self.add_chat(name, "", &b.result_string, 0, 0, -1, now);
            }
            ServerMessage::GlobalNotification(n) if n.kind == crate::goldsale::KIND => {
                self.gold_sale = crate::goldsale::parse(&n.text);
            }
            ServerMessage::GlobalNotification(n) if n.kind == crate::foundus::KIND => self.found_us = Some(true),
            ServerMessage::GlobalNotification(n) => {
                let key = match n.text.as_str() {
                    "yellow" => Some(0xF5D33C),
                    "red" => Some(0xE04040),
                    "green" => Some(0x4CC94C),
                    "purple" => Some(0xA060E0),
                    _ => None,
                };
                if let Some(k) = key {
                    if !self.keys.contains(&k) {
                        self.keys.push(k);
                    }
                }
            }
            _ => {}
        }
        if let ServerMessage::Death(d) = msg {
            if d.char_id == self.char_id {
                log::info!("died, killed by {}", d.killed_by);
                self.status = tf!("You died, killed by {by}.", by = d.killed_by);
                self.died = true;
                self.dying = Some(Dying { at: now, killed_by: d.killed_by.clone(), skipped_at: None });
                // whatever we were doing ends with us
                self.held_ability = None;
                self.trade = None;
                // Our death in the world: a burst of our colours and a ring of red where we fell,
                // and our class's death cry.
                if let Some(world) = &self.world {
                    if let Some(me) = world.player() {
                        let (x, y, t) = (me.x, me.y, me.object_type);
                        self.particles.damaged(world, me.id, true);
                        self.particles.aoe(x, y, 2.5, 0xE04040);
                        if let Some(sound) = hurt_sound(data, t, true) {
                            self.sounds.push((sound, 1.0, false));
                        }
                    }
                }
                return;
            }
        }
        // Our death came with this: we stay at our grave as a ghost.
        if let ServerMessage::GraveInfo(g) = msg {
            if let Some(d) = &self.dying {
                log::info!("lingering at the grave for up to {} s", g.ms / 1000);
                self.grave = Some(Grave { killed_by: d.killed_by.clone(), until: now + g.ms.max(0), risen_at: None, follow: None, leaving_at: None });
            }
            return;
        }
        if let ServerMessage::Text(t) = msg {
            if t.name == "*AutoAim*" {
                self.auto_aim = t.text == "on";
                return;
            }
            if t.name == "*Error*" {
                self.teleport_refused(&t.text, now);
            }
            if self.is_ignored(t.object_id) {
                return;
            }
            // a little monster's quip: a balloon over it only, not a chat line
            let bubble_only = t.recipient == "*Bubble*";
            // the server's own lines wait while a claim's rolls are shown (players' chat doesn't)
            let held = !bubble_only && t.num_stars < 0 && t.recipient.is_empty() && self.claim_hold.is_some();
            if held {
                if let Some(h) = &mut self.claim_hold {
                    h.lines.push(t.clone());
                }
            } else if !bubble_only {
                self.add_chat(&t.name, &t.recipient, &t.text, t.name_color, t.text_color, t.num_stars, now);
                if let Some(line) = self.chat.last_mut() {
                    line.title = t.title.unwrap_or(0);
                    line.hard = t.hard.unwrap_or(0);
                }
            }
            // GameServerConnection.onText: a balloon over the speaker, coloured by who it is.
            let speaker = self.world.as_ref().and_then(|w| w.objects.get(&t.object_id));
            if let (Some(o), true) = (speaker, t.object_id >= 0 && t.bubble_time > 0) {
                let (enemy, speaker_is_player) = data.objects.get(&o.object_type).map_or((false, true), |d| (d.enemy, d.player));
                // a monster's quip is an enemy's balloon; anyone else's aside (a Nexus villager's,
                // NexusVillagers) a plain one
                use crate::options::bubble;
                let (colors, kind) = if enemy {
                    ([0x561F1C, 0xFC8642, 0xCDC0BF], bubble::MONSTERS)
                } else if bubble_only {
                    ([0xE1DEDC, 0xFFFFFF, 0x545454], bubble::NPCS)
                } else if t.recipient == "*Guild*" {
                    ([0x3E8A00, 0xA6FF5D, 0xD3F8CC], bubble::GUILD)
                } else if t.recipient == "*Party*" {
                    ([0x78A0FF, 0x5A7DD1, 0xD9E4FF], bubble::PARTY)
                } else if !t.recipient.is_empty() {
                    ([0x260AB6, 0x00F0FF, 0xD3CCF7], bubble::WHISPERS)
                } else {
                    ([0xE1DEDC, 0xFFFFFF, 0x545454], bubble::PLAYERS)
                };
                self.bubbles.retain(|b| b.object_id != t.object_id);
                self.bubbles.push(crate::view::Bubble {
                    object_id: t.object_id,
                    text: if speaker_is_player { t.text.clone() } else { crate::content::said(&t.text) },
                    colors,
                    kind,
                    at: now,
                    life: t.bubble_time as i32 * 1000,
                });
            }
        }
        // our guide's words, in our language
        if let ServerMessage::GuideLine(g) = msg {
            self.bubbles.retain(|b| b.object_id != g.object_id);
            self.bubbles.push(crate::view::Bubble {
                object_id: g.object_id,
                text: crate::newcomer::line(&g.line, g.n, &g.text, &self.nexus_key),
                colors: [0xE1DEDC, crate::view::COMPANY_COLOR, 0x3A4644],
                kind: crate::options::bubble::NPCS,
                at: now,
                life: 6500,
            });
            return;
        }
        let Some(world) = &mut self.world else { return };
        match msg {
            ServerMessage::Update(u) => {
                // Container.addTo: a loot bag landing within 10 tiles.
                // A white bag rings its own bell and lights up the edges of the view (whitebag.rs).
                if let Some(me) = world.player() {
                    let mut near_loot = false;
                    let mut white = false;
                    let mut shiny = false;
                    for o in &u.new_objs.0 {
                        let Some(d) = data.objects.get(&(o.object_type as u16)) else { continue };
                        if d.class == ObjectClass::Container && d.xml.has("Loot")
                            && (o.status.pos.x as f64 - me.x).hypot(o.status.pos.y as f64 - me.y) < 10.0
                        {
                            near_loot = true;
                            white |= crate::whitebag::BAGS.contains(&d.id.as_str());
                            shiny |= o.status.stats.iter().any(|s| {
                                matches!(&s.value, bsk_proto::StatValue::Str(data) if (0..8).any(|i| crate::hud::slot_data_stat(i) == s.id) && bsk_data::shiny::is(data))
                            });
                        }
                    }
                    if white || shiny {
                        let sound = if shiny { crate::whitebag::SHINY_SOUND } else { crate::whitebag::SOUND };
                        self.sounds.push((sound.into(), 1.0, false));
                        self.white_bag_at = Some((now, shiny));
                    } else if near_loot {
                        self.sounds.push(("loot_appears".into(), 1.0, false));
                    }
                }
                world.apply_update(u, data, now);
            }
            ServerMessage::NewTick(t) => {
                self.swaps.apply_new_tick(world, t, now);
                // Player.levelUp: our level went up.
                let level = world.player().and_then(|p| p.stat_int(crate::hud::stat::LEVEL)).unwrap_or(0);
                if self.last_level > 0 && level > self.last_level {
                    self.sounds.push(("level_up".into(), 1.0, false));
                }
                self.last_level = level;
            }
            ServerMessage::InvResult(r) => {
                self.swaps.answered();
                if r.result != 0 {
                    self.sounds.push(("error".into(), 1.0, false));
                }
            }
            ServerMessage::PlaySound(p) => {
                // GameObject.playSound: the object's <Sound id="n">.
                let name = world.objects.get(&p.owner_id).and_then(|o| data.objects.get(&o.object_type)).and_then(|d| {
                    d.xml.children_named("Sound").find(|s| s.attr_int("id", -1) == p.sound_id as i32).map(|s| s.text.trim().to_owned())
                });
                if let Some(name) = name {
                    self.sounds.push((name, 1.0, false));
                }
            }
            ServerMessage::SwitchMusic(m) => self.music = Some(m.music.clone()),
            ServerMessage::MarketListings(m) => self.market_events.push(crate::market::Event::Listings(m.clone())),
            ServerMessage::MarketResult(r) => self.market_events.push(crate::market::Event::Result(r.clone())),
            ServerMessage::MarketPrices(p) => self.market_events.push(crate::market::Event::Prices(p.clone())),
            ServerMessage::MarketBids(b) => self.market_events.push(crate::market::Event::Bids(b.clone())),
            ServerMessage::ForgeData(d) => self.forge_events.push(crate::forge::Event::Data(
                d.recipes.0.clone(),
                d.prices.0.clone(),
                d.storage_costs.as_ref().map_or_else(Vec::new, |c| c.0.clone()),
            )),
            ServerMessage::ForgeResult(r) => self.forge_events.push(crate::forge::Event::Result {
                sold: r.sold,
                success: r.success,
                item: r.item,
                fame: r.fame,
                message: r.message.clone(),
            }),
            ServerMessage::ForgeShards(s) => {
                self.forge_events.push(crate::forge::Event::Shards(s.shards.0.clone(), s.potions.as_ref().map_or_else(Vec::new, |p| p.0.clone())))
            }
            ServerMessage::ForgeVault(v) => self.forge_events.push(crate::forge::Event::Vault(v.items.0.clone())),
            ServerMessage::VaultContents(v) => self.vault_contents = Some(v.clone()),
            ServerMessage::Collection(c) => self.collection = Some(c.clone()),
            ServerMessage::KeyPets(k) => self.key_pets = Some(k.clone()),
            ServerMessage::PetPen(p) => {
                self.pet_out = Some(p.clone());
                self.pet_pen = Some(p.clone());
            }
            ServerMessage::ImprintVault(v) => self.forge_events.push(crate::forge::Event::ImprintVault(v.items.0.clone())),
            ServerMessage::RealmEvents(r) => self.realm_events = Some(r.clone()),
            ServerMessage::NexusPlaces(n) => {
                log::debug!("nexus places: {:?}", n.places.iter().map(|p| (p.name.as_str(), p.x as i32, p.y as i32, p.icon)).collect::<Vec<_>>());
                self.nexus_places = n.places.0.clone();
            }
            ServerMessage::CorruptResult(r) => self.forge_events.push(crate::forge::Event::Corrupt {
                success: r.success,
                message: r.message.clone(),
                changes: [r.damage as i8 as i32, r.range as i8 as i32, r.rate as i8 as i32, r.stats as i8 as i32],
                reversed: r.reversed,
            }),
            ServerMessage::RealmforgeResult(r) => self.forge_events.push(crate::forge::Event::Realmforge {
                success: r.success,
                action: r.action,
                item: r.item,
                message: r.message.clone(),
            }),
            ServerMessage::ImprintResult(r) => {
                self.forge_events.push(crate::forge::Event::Imprint { success: r.success, message: r.message.clone() })
            }
            ServerMessage::QuestsData(d) => {
                if crate::newcomer::steps(d).is_some() && !std::mem::replace(&mut self.first_guide_hello, true) {
                    self.socket.send(&bsk_proto::GuideHello {}.into());
                }
                self.quest_events.push(crate::quests::Event::Data(Box::new(d.clone())));
            }
            ServerMessage::GuideState(g) => self.first_guide = Some(g.clone()),
            ServerMessage::QuestProgress(p) => self.quest_events.push(crate::quests::Event::Progress(p.changes.0.clone())),
            ServerMessage::QuestResult(r) => self.quest_events.push(crate::quests::Event::Result(r.success, r.message.clone())),
            ServerMessage::QuestNotice(n) => self.quest_events.push(crate::quests::Event::Notice(n.kind, n.title.clone(), n.text.clone())),
            ServerMessage::PassData(d) => self.pass_events.push(crate::pass::Event::Data(Box::new(d.clone()))),
            ServerMessage::PassXp(x) => self.pass_events.push(crate::pass::Event::Xp(x.clone())),
            ServerMessage::PassResult(r) => self.pass_events.push(crate::pass::Event::Result(Box::new(r.clone()))),
            ServerMessage::CommunityData(d) => self.community_events.push(crate::community::Event::Data(Box::new(d.clone()))),
            ServerMessage::CommunityNotice(n) => {
                self.community_events.push(crate::community::Event::Notice(n.kind, n.title.clone(), n.text.clone()));
                let rolls = n.rolls.as_ref().filter(|r| !r.is_empty());
                if let Some(rolls) = rolls {
                    self.community_events.push(crate::community::Event::Rolls(rolls.to_vec()));
                }
                // the claim's answer: with rolls, its lines wait for the reel; else they go now
                if let Some(h) = self.claim_hold.as_mut().filter(|_| n.kind <= 1) {
                    h.answered = true;
                    if rolls.is_none() {
                        self.claim_chat(false, now);
                    }
                }
            }
            ServerMessage::Goto(g) => world.apply_goto(g.object_id, g.pos.x as f64, g.pos.y as f64, now, data),
            ServerMessage::Layers(l) => {
                log::info!("floors: {} squares above the map, {} tiles apart", l.tiles.len(), l.height);
                world.set_layers(l.height as f64, &l.tiles)
            }
            ServerMessage::FloorTiles(f) => world.patch_floors(&f.tiles),
            ServerMessage::EnemyShoot(e) => {
                let Some(owner) = world.objects.get(&e.owner_id).filter(|o| !o.dead) else { return };
                let container = owner.object_type;
                let (num, inc) = e.spread.map_or((1, 0.0), |s| (s.num_shots as i32, s.angle_inc as f64));
                for i in 0..num {
                    let angle = e.angle as f64 + inc * i as f64;
                    let (x, y) = (e.starting_pos.x as f64, e.starting_pos.y as f64);
                    let p = Projectile::new(e.owner_id, e.bullet_id + i, container, e.bullet_type as i32, angle, now, x, y, 1.0, e.damage, true);
                    world.add_projectile(p);
                }
                world.enemy_attacked(e.owner_id, now, e.angle as f64 + inc * (num - 1) as f64 / 2.0, data);
            }
            ServerMessage::ServerPlayerShoot(s) => {
                if world.objects.get(&s.owner_id).is_some_and(|o| !o.dead) {
                    let (x, y) = (s.starting_pos.x as f64, s.starting_pos.y as f64);
                    let mut p = Projectile::new(s.owner_id, s.bullet_id, s.container_type as u16, s.bullet_type.unwrap_or(0) as i32, s.angle as f64, now, x, y, 1.0, s.damage, false);
                    // a turret's shot leaves its barrel, at its head's height
                    if data.objects.get(&(s.container_type as u16)).is_some_and(|d| d.xml.has("TurretHead")) {
                        p.z = crate::particles::turret::HEAD_Z;
                    }
                    world.add_projectile(p);
                    // a Mechanic's turret's shot: a flash at its muzzle (particles/turret.rs), as
                    // faint as other players' shots
                    if Some(s.owner_id) == world.me || self.particles.others > 0.0 {
                        self.particles.turret_shot(x, y, s.angle as f64, now);
                    }
                }
            }
            ServerMessage::AllyShoot(a) => {
                let Some(owner) = world.objects.get_mut(&a.owner_id).filter(|o| !o.dead) else { return };
                if !self.adventurers && data.objects.get(&owner.object_type).is_some_and(crate::view::is_adventurer) {
                    return;
                }
                owner.note_attack(now, a.angle as f64);
                let (x, y) = (owner.x, owner.y);
                let p = Projectile::new(a.owner_id, a.bullet_id, a.container_type as u16, 0, a.angle as f64, now, x, y, 1.0, 0, false);
                world.add_projectile(p);
            }
            ServerMessage::Notification(n) => {
                // CharacterStatusText: two seconds over the object. The Pirate's luck (a shot that
                // missed him, `Player.PirateDodged`) is the one the client words itself.
                // So are the words over a Crucible champion as a cache's charge lands on it
                // (`particles::cache::callout`).
                let text = if n.text == "Lucky!" {
                    crate::i18n::tr("Lucky!").to_owned()
                } else {
                    crate::particles::cache::callout(&n.text).map_or_else(|| crate::content::said(&n.text), str::to_owned)
                };
                self.floaters.push(crate::view::Floater {
                    object_id: n.object_id,
                    text,
                    color: n.color & 0xFF_FFFF,
                    at: now,
                    life: 2000,
                    others: false,
                });
            }
            ServerMessage::ArenaVotes(v) => {
                if !v.open {
                    self.arena_next = None;
                }
                self.arena_votes = Some(v.clone());
            }
            ServerMessage::Crucible(c) => {
                // a phase begun: its burst round the champion (particles/relic.rs)
                if c.kind == crate::crucible::kind::CUE {
                    if let Some(sound) = crate::bosssound::cue(c.cue) {
                        self.sounds.push((format!("crucible/{sound}"), 1.0, false));
                    }
                    if let Some(world) = &self.world {
                        self.particles.champion_cue(c.cue, c.champion, world, now);
                    }
                }
                self.crucible.get_or_insert_with(Default::default).on_message(c, now);
            }
            ServerMessage::ArenaRound(r) => match r.kind {
                // what the next fight will be
                0 => self.arena_next = Some(r.clone()),
                // a fight begins: its rounds, and its banner
                1 => {
                    self.arena_next = None;
                    self.arena_fight = Some(r.clone());
                    self.arena_banner = Some((r.clone(), now));
                }
                // the ring shifts to a new stage, or the stage it stands in now (Season 3)
                crate::arena::kind::SHIFT | crate::arena::kind::STAGE => self.arena_ring.on_message(r, now),
                // an Empowered boss rises, a boss rush's next boss: a banner of its own
                _ => self.arena_banner = Some((r.clone(), now)),
            },
            ServerMessage::PingShow(p) => self.pings.show(p, now),
            ServerMessage::ReplayKeysWanted(_) => self.held_keys.wanted = true,
            ServerMessage::SpectateInfo(_) | ServerMessage::SpectateFeed(_) | ServerMessage::SpectateStatus(_) | ServerMessage::SpectateChat(_) => {
                self.glass_events.push(msg.clone())
            }
            ServerMessage::VisitRequest(v) => {
                if v.seconds == 0 {
                    // taken back or run out
                    if self.visit.as_ref().is_some_and(|a| a.id == v.id) {
                        self.visit = None;
                    }
                } else {
                    let total = v.seconds as i32 * 1000;
                    let summon = v.summon == Some(true);
                    self.visit = Some(VisitAsk { id: v.id, name: v.name.clone(), world: v.world.clone(), summon, until: now + total, total });
                    let line = if summon {
                        tf!("{name} wants to summon you to their {world}: answer Yes or No in the corner, or type /yes or /no.", name = v.name, world = v.world)
                    } else {
                        tf!("{name} wants to visit you: answer Yes or No in the corner, or type /yes or /no.", name = v.name)
                    };
                    self.add_chat("", "", &line, 0, 0, -1, now);
                }
            }
            ServerMessage::ImminentArenaWave(w) => {
                // the Arena's votes, from now on (an older server counts it as one unknown message)
                if !std::mem::replace(&mut self.arena_asked, true) {
                    self.send(bsk_proto::ArenaVote { action: 255 }.into());
                }
                // ArenaMenu.onWaveInfo: state 1 starts the clock; otherwise it's set.
                let running = self.arena.is_some_and(|a| a.3);
                self.arena = Some(match (w.current_state, self.arena) {
                    (1, Some((_, secs, since, true))) => (w.wave, secs, since, true),
                    (1, Some((_, secs, _, false))) => (w.wave, secs, now, true),
                    (1, None) => (w.wave, 0, now, true),
                    _ => (w.wave, w.current_runtime / 1000, now, running),
                });
            }
            ServerMessage::Aoe(a) => self.particles.aoe(a.pos.x as f64, a.pos.y as f64, a.radius as f64, a.color),
            ServerMessage::ShowEffect(e) => {
                // the Duat's opening crawl, on us
                if e.effect_type == crate::crawl::EFFECT && Some(e.target_object_id) == world.me && self.crawl.is_none() {
                    self.crawl = Some(now);
                    self.crawl_skip = e.pos2.x >= 0.5;
                }
                // an Ascendant's forcefield (Forcefield.cs), or a Realmforged power's (look 85, its
                // percent in `object_type` / 32): kept for our hits' numbers, however faint other
                // players' effects are drawn
                let look = e.pos2.y.round() as i32;
                // the Arena's pickups and powers (`arenapowers.rs`): not the particles'
                if self.arena_powers.on_effect(e, world, now) {
                    return;
                }
                if e.effect_type == 41 && (look == 30 || look == 32 || look == 85) {
                    let id = e.target_object_id;
                    self.forcefields.retain(|f| f.0 != id);
                    let until = now + e.duration.clamp(0, 60_000);
                    let percent = if look == 85 { e.object_type as i32 / 32 } else { e.object_type as i32 };
                    self.forcefields.push((id, e.pos1.x as f64, e.pos1.y as f64, e.pos2.x as f64, until, percent));
                }
                // another player's spell or Necromantic power, as faint as their shots (Options,
                // Visuals): a power names its player (`source_id`), even when it shows on a monster
                let player = |id: i32| world.objects.get(&id).and_then(|o| data.objects.get(&o.object_type)).is_some_and(|d| d.player);
                let others = match e.source_id.filter(|&id| id != 0) {
                    Some(id) => Some(id) != world.me,
                    None => Some(e.target_object_id) != world.me && player(e.target_object_id),
                };
                // our own Bard's notes judged, and the Finale (`particles/ballad.rs`): the words
                // over us
                if e.effect_type == 41 && Some(e.target_object_id) == world.me {
                    let (text, color) = match look {
                        79 => match (e.object_type >> 4) & 3 {
                            2 => (crate::i18n::tr("Perfect!"), 0xFFE070),
                            1 => (crate::i18n::tr("Good"), 0x9AE8FF),
                            _ => (crate::i18n::tr("Miss"), 0xA0A0A8),
                        },
                        80 => (crate::i18n::tr("Finale!"), 0xFFC850),
                        // our own Adept's third glyph (`particles/glyph.rs`)
                        125 if e.object_type & 128 != 0 => (crate::i18n::tr("Grand Glyph!"), 0xFFC850),
                        // our own Blademaster's third art (`particles/blades.rs`)
                        131 => {
                            self.sounds.push(("weapon/mithril_sword".into(), 1.0, false));
                            (crate::i18n::tr("Thousand Cuts!"), 0xFFC850)
                        }
                        _ => ("", 0),
                    };
                    if !text.is_empty() {
                        self.floaters.retain(|f| !(f.object_id == e.target_object_id && f.life == 700));
                        self.floaters.push(crate::view::Floater { object_id: e.target_object_id, text: text.to_owned(), color, at: now, life: 700, others: false });
                    }
                }
                // the Crucible's champions, and what the upper five leave behind (quieter from others)
                if e.effect_type == 41 {
                    if let Some((sound, volume)) = crate::bosssound::effect(look as u8, e.object_type, e.source_id.unwrap_or(0), e.pos2.x as f64, e.duration) {
                        self.sounds.push((format!("crucible/{sound}"), if others && player(e.source_id.unwrap_or(0)) { volume * 0.4 } else { volume }, false));
                    }
                }
                if !others {
                    self.particles.show_effect(e, world, now);
                } else if self.particles.others > 0.0 {
                    self.particles.muting = 1.0 - self.particles.others;
                    self.particles.show_effect(e, world, now);
                    self.particles.muting = 0.0;
                }
            }
            ServerMessage::Damage(d) => {
                // The server never sends us our own shots' hits (we show those as they strike), so
                // one credited to us is our ability's (poison, lightning, a trap...): show it too.
                self.particles.damaged(world, d.target_id, d.kill);
                if let Some(s) = world.objects.get(&d.target_id).and_then(|o| hurt_sound(data, o.object_type, d.kill)) {
                    self.sounds.push((s, 1.0, false));
                }
                if d.damage_amount > 0 {
                    // purple when it ignored defense (an imprint's burst, poison); another player's
                    // hit on someone else, marked to hide with Options, Gameplay
                    let others = Some(d.object_id) != world.me && Some(d.target_id) != world.me;
                    self.floaters.push(crate::view::Floater { others, ..crate::view::Floater::hit(d.target_id, d.damage_amount, d.pierce, now) });
                }
            }
            _ => {}
        }
    }

    /// `stars` is the speaker's rank, or -1 for none (the server's own lines).
    #[allow(clippy::too_many_arguments)]
    pub fn add_chat(&mut self, name: &str, recipient: &str, text: &str, name_color: i32, text_color: i32, stars: i32, now: i32) {
        log::debug!("chat {name}: {text}"); // scripted tests read results from here (RUST_LOG=debug)
        // the Crucible's champions are heard saying it
        if let Some(sound) = crate::bosssound::voice(name, text) {
            self.sounds.push((format!("crucible/{sound}"), 0.9, false));
        }
        // The server's own lines and what monsters and villagers say, in our language; what
        // players say is theirs. (A help call is put together where it's drawn: it has a link.)
        let own = stars < 0 && recipient.is_empty() && !crate::hud::is_help_text(text);
        let (speaker, said);
        let (name, text) = match name.strip_prefix('#') {
            _ if !own => (name, text),
            Some(who) => {
                (speaker, said) = (format!("#{}", crate::content::object_name(who)), crate::content::said(text));
                (speaker.as_str(), said.as_str())
            }
            None if matches!(name, "" | "&" | "*Help*" | "*Error*") => {
                said = crate::content::said(text);
                (name, said.as_str())
            }
            None => (name, text),
        };
        // TextBox.tellers_: who we last whispered with, newest last.
        let me = self.world.as_ref().and_then(|w| w.player()).and_then(|p| p.name()).unwrap_or("").to_owned();
        let other = if !recipient.is_empty() && recipient == me {
            Some(name)
        } else if !recipient.is_empty() && name == me && !recipient.starts_with('*') {
            Some(recipient)
        } else {
            None
        };
        if let Some(who) = other.filter(|w| !w.is_empty()) {
            if self.tellers.last().is_none_or(|l| l != who) {
                self.tellers.push(who.to_owned());
            }
        }
        self.chat.push(crate::hud::ChatLine {
            name: name.to_owned(),
            recipient: recipient.to_owned(),
            text: text.to_owned(),
            name_color,
            text_color,
            stars,
            title: 0,
            hard: 0,
            at: now,
            reply: matches!(name, "" | "&" | "*Help*" | "*Error*") && now.saturating_sub(self.asked_at) <= REPLY_MS,
        });
        if self.chat.len() > CHAT_KEEP {
            self.chat.drain(..self.chat.len() - CHAT_KEEP);
        }
    }

    /// Send a chat line or command (`PlayerText`); the server echoes what others should see.
    /// `/floors`, on stacked floors, stays here: it turns every floor above the lowest
    /// see-through or back, to see what is under them.
    pub fn say(&mut self, text: &str) {
        let text = text.trim();
        if text.starts_with('/') {
            self.asked_at = self.now;
        }
        if let Some(world) = self.world.as_mut().filter(|w| w.levels.is_some() && text.eq_ignore_ascii_case("/floors")) {
            world.see_through = !world.see_through;
            let line = if world.see_through { tr("The floors are see-through: you can see what is under them.") } else { tr("The floors are solid again.") };
            let now = self.now;
            self.add_chat("", "", line, 0, 0, -1, now);
            return;
        }
        if !text.is_empty() {
            self.socket.send(&PlayerText { text: text.to_owned() }.into());
        }
    }

    /// Fire toward the world angle `angle` (mouse held). Sends a PlayerShoot per projectile.
    /// We're a ghost (or about to rise as one, or dying): no shots, items, abilities, portals,
    /// trades or teleports; we watch, drift and talk.
    pub fn haunting(&self) -> bool {
        self.dying.is_some() || self.grave.is_some()
    }

    /// The players a ghost can follow: those in sight, nearest first (party and guild before
    /// the rest), as (object id, name).
    pub fn followable(&self, data: &GameData) -> Vec<(i32, String)> {
        let Some(world) = &self.world else { return Vec::new() };
        let Some(me) = world.player() else { return Vec::new() };
        let (mx, my) = (me.x, me.y);
        let guild = me.stat_str(bsk_proto::stat::GUILD_NAME).filter(|g| !g.is_empty()).map(str::to_owned);
        let mut all: Vec<(bool, f64, i32, String)> = world
            .objects
            .values()
            .filter(|o| Some(o.id) != world.me && !o.is_ghost() && data.objects.get(&o.object_type).is_some_and(|d| d.player))
            .filter_map(|o| {
                let name = o.name()?.to_owned();
                let close = guild.is_some() && o.stat_str(bsk_proto::stat::GUILD_NAME) == guild.as_deref();
                Some((!close, (o.x - mx).hypot(o.y - my), o.id, name))
            })
            .collect();
        all.sort_by(|a, b| a.0.cmp(&b.0).then(a.1.total_cmp(&b.1)));
        all.into_iter().map(|(_, _, id, name)| (id, name)).collect()
    }

    /// Follow the next (`step` 1) or the previous (-1) player in `followable`, or stop (0).
    pub fn ghost_follow(&mut self, step: i32, now: i32, data: &GameData) {
        let list = self.followable(data);
        let Some(g) = &mut self.grave else { return };
        if step == 0 || list.is_empty() {
            g.follow = None;
            return;
        }
        let at = g.follow.and_then(|(id, _)| list.iter().position(|(i, _)| *i == id));
        let next = match at {
            Some(i) => (i as i32 + step).rem_euclid(list.len() as i32) as usize,
            None if step > 0 => 0,
            None => list.len() - 1,
        };
        log::info!("ghost follows {}", list[next].1);
        g.follow = Some((list[next].0, now));
    }

    /// Go on from the grave to the death's summary: the world fades, then the game ends.
    pub fn leave_grave(&mut self, now: i32) {
        if let Some(g) = &mut self.grave {
            // not in the first moment after rising (a key still held from the death)
            if g.risen_at.is_some_and(|at| now - at >= 600) && g.leaving_at.is_none() {
                log::info!("leaving the grave");
                g.leaving_at = Some(now);
            }
        }
    }

    pub fn shoot(&mut self, now: i32, angle: f64, data: &GameData) {
        if self.haunting() {
            return;
        }
        if self.session.map.as_ref().is_some_and(|m| m.disable_shooting) {
            return;
        }
        let last_move = self.session.last_move_time().unwrap_or(now);
        let Some(world) = &mut self.world else { return };
        let shots = world.shoot(now, angle, last_move, data);
        if let Some(p) = shots.first() {
            // Player.doShoot: the weapon's sound.
            if let Some(s) = data.objects.get(&p.container_type).and_then(|d| d.xml.text_of("OldSound")) {
                self.sounds.push((s.trim().to_owned(), 0.75, true));
            }
        }
        for p in shots {
            let msg = PlayerShoot {
                time: now,
                bullet_id: p.bullet_id,
                container_type: p.container_type as i32,
                starting_pos: WorldPos { x: p.start_x as f32, y: p.start_y as f32 },
                angle: p.angle as f32,
            };
            *self.counts.entry("PlayerShoot").or_default() += 1;
            self.socket.send(&msg.into());
        }
    }

    /// Move the projectiles and tell the server what they hit.
    fn update_projectiles(&mut self, now: i32, data: &GameData) {
        let Some(world) = &mut self.world else { return };
        // standing in Ascendants' forcefields: their percentages off each hit, stacked at half each
        self.forcefields.retain(|f| now < f.4);
        // the Arena's powers' time, and our Gambler's Skull: twice every hit (`Player.ArenaTaken`)
        self.arena_powers.tidy(world, now);
        let gambling = self.arena_powers.gambling(world, now);
        let shield = world.player().map_or(0, |p| {
            bsk_world::combat::stacked_shield(self.forcefields.iter().filter(|f| (p.x - f.1).hypot(p.y - f.2) <= f.3).map(|f| f.5))
        });
        // our ward (`ward.rs`): what it still takes, counted down as we're hit, so a blow it takes
        // whole shows grey
        let mut ward = world.player().and_then(|p| p.stat_int(crate::ward::WARD)).unwrap_or(0);
        let mut warded = |damage: i32| {
            let all = damage > 0 && ward >= damage;
            ward = (ward - damage.max(0)).max(0);
            all
        };
        // a sword class (Frontline) takes a share off every hit after that
        let front = world.player().is_some_and(|p| bsk_world::combat::frontline_class(data, p.object_type));
        // a Vaelith's folded wings take their share off after that (`particles/judgement.rs`)
        let guard = world.player().and_then(|p| p.stat_int(bsk_proto::stat::WINGS)).map_or(0, |w| crate::particles::judgement::wings_parts(w).2);
        let taken = |damage: i32| {
            let damage = if gambling && damage > 0 { damage * 2 } else { damage };
            let d = bsk_world::combat::shielded(damage, shield);
            let d = if front { bsk_world::combat::frontline(d) } else { d };
            bsk_world::combat::shielded(d, guard)
        };
        for hit in world.update_projectiles(now, data) {
            let hit = match hit {
                Hit::Player { bullet_id, owner_id, damage, pierced, stacked } => Hit::Player { bullet_id, owner_id, damage: taken(damage), pierced, stacked },
                Hit::Ground { time, x, y, damage } => Hit::Ground { time, x, y, damage: taken(damage) },
                other => other,
            };
            let msg: ClientMessage = match hit {
                // a shot stacked on one that just hit us adds no sound, and no number unless it
                // deals more than that one did
                Hit::Player { stacked: true, bullet_id, owner_id, damage, pierced } => {
                    if damage > 0 {
                        if let Some(me) = world.me {
                            let f = if warded(damage) { crate::view::Floater::warded(me, damage, now) } else { crate::view::Floater::hit(me, damage, pierced, now) };
                            self.floaters.push(f);
                        }
                    }
                    PlayerHit { bullet_id, object_id: owner_id }.into()
                }
                Hit::Player { bullet_id, owner_id, damage, pierced, .. } => {
                    if let Some(s) = world.player().and_then(|p| hurt_sound(data, p.object_type, false)) {
                        self.sounds.push((s, 1.0, false));
                    }
                    if let Some(me) = world.me {
                        let f = if warded(damage) { crate::view::Floater::warded(me, damage, now) } else { crate::view::Floater::hit(me, damage, pierced, now) };
                        self.floaters.push(f);
                    }
                    PlayerHit { bullet_id, object_id: owner_id }.into()
                }
                Hit::Enemy { time, bullet_id, target_id, kill, damage, pierced } => {
                    let counted = world.objects.get(&target_id).and_then(|o| data.objects.get(&o.object_type)).is_some_and(|d| d.xml.has("Quest") || d.xml.has("Chest"));
                    if counted {
                        *self.dealt.entry(target_id).or_default() += damage;
                    }
                    if let Some(s) = world.objects.get(&target_id).and_then(|o| hurt_sound(data, o.object_type, kill)) {
                        self.sounds.push((s, 1.0, false));
                    }
                    self.floaters.push(crate::view::Floater::hit(target_id, damage, pierced, now));
                    EnemyHit { time, bullet_id, target_id, kill }.into()
                }
                Hit::Other { time, bullet_id, owner_id, target_id } => {
                    OtherHit { time, bullet_id, object_id: owner_id, target_id }.into()
                }
                Hit::Square { time, bullet_id, owner_id } => SquareHit { time, bullet_id, object_id: owner_id }.into(),
                Hit::Ground { time, x, y, damage } => {
                    if let Some(me) = world.me {
                        let f = if warded(damage) { crate::view::Floater::warded(me, damage, now) } else { crate::view::Floater::damage(me, damage, now) };
                        self.floaters.push(f);
                    }
                    GroundDamage { time, position: WorldPos { x: x as f32, y: y as f32 } }.into()
                }
            };
            *self.counts.entry(msg.name()).or_default() += 1;
            self.socket.send(&msg);
        }
        self.floaters.retain(|f| now - f.at < f.life);
        self.bubbles.retain(|b| now - b.at < b.life);
    }

    /// Advance the world by `dt` ms with the keys held; `rotate` is -1, 0 or 1.
    pub fn update(&mut self, now: i32, dt: i32, keys: (f64, f64), rotate: f64, data: &GameData) {
        self.now = now;
        // the dying don't walk or turn (a ghost does, once risen, until it leaves)
        let still = self.dying.is_some() || self.grave.as_ref().is_some_and(|g| g.leaving_at.is_some());
        let (keys, rotate) = if still { ((0.0, 0.0), 0.0) } else { (keys, rotate) };
        self.camera_angle += dt as f64 * ROTATE_SPEED * rotate;
        // a ghost drifts after the player it follows; a key held takes it back
        if let Some(g) = &mut self.grave {
            if keys != (0.0, 0.0) && g.follow.is_some() {
                g.follow = None;
            }
            let at = g.follow.and_then(|(id, _)| self.world.as_ref()?.objects.get(&id)).map(|o| (o.x, o.y));
            if g.follow.is_some() && at.is_none() {
                // gone from sight (another world, or too far)
                g.follow = None;
            }
            if let Some(w) = &mut self.world {
                w.ghost_to = at;
            }
        }
        let Some(world) = &mut self.world else { return };
        if world.player().is_some_and(|me| bsk_world::condition::has(me.conditions(), bsk_world::condition::INVISIBLE)) {
            self.last_invisible = now;
        }
        let input = MoveInput { x: keys.0, y: keys.1, camera_angle: self.camera_angle };
        if let Some((x, y)) = world.update(now, dt, &input, data) {
            self.session.set_position(WorldPos { x: x as f32, y: y as f32 }, now);
        }
        self.update_projectiles(now, data);
        if let Some(world) = &mut self.world {
            self.particles.impacts(world);
            if let Some(climb) = &mut self.crucible {
                climb.wager.look(world, data);
            }
            self.particles.gloom = self.crucible.as_ref().map_or(0.0, |c| c.darkness(now));
            self.particles.update(world, now, dt);
            self.bard = self.particles.singing() || world.player().is_some_and(|me| data.objects.get(&me.object_type).is_some_and(|d| d.id == "Bard" || d.id == "Adept"));
            let everywhere = crate::petals::map_strength(self.session.map.as_ref().map_or("", |m| m.name.as_str()));
            let snow = world.background == crate::aurorasky::SKY_WINTER;
            self.petals.update(world, data, now, dt, everywhere, snow);
        }
    }

    /// `GameSprite`'s VIEW_RADIUS: ask the server to send as far as the screen reaches
    /// (`far` tiles from us), 15 to 40, at most once a second when it changes.
    pub fn want_view_radius(&mut self, far: f64, now: i32) {
        let radius = (far.ceil() as i32).clamp(MIN_VIEW_RADIUS, MAX_VIEW_RADIUS);
        let in_game = self.world.as_ref().is_some_and(|w| w.player().is_some());
        if in_game && radius != self.sent_view_radius && now - self.view_radius_sent_at >= 1000 {
            self.socket.send(&ViewRadius { radius }.into());
            self.sent_view_radius = radius;
            self.view_radius_sent_at = now;
        }
    }

    fn send(&mut self, msg: ClientMessage) {
        *self.counts.entry(msg.name()).or_default() += 1;
        self.socket.send(&msg);
    }

    /// Ping (the middle mouse button), if the server knows pings and its limits allow one now.
    /// False when it didn't go.
    pub fn ping(&mut self, mark: bsk_proto::PingMark, now: i32) -> bool {
        if !self.pings.ready || self.world.as_ref().is_none_or(|w| w.me.is_none()) || !self.pings.take(now) {
            return false;
        }
        log::info!("ping {} at ({:.1}, {:.1}) on {}", mark.kind, mark.x, mark.y, mark.target_id);
        self.send(mark.into());
        true
    }

    /// Set an inventory slot locally until the server's update arrives (the AIR client changes
    /// `equipment_` as it sends).
    fn predict(&mut self, owner: i32, slot: u8, item: i32) {
        // The potion stacks (254, 255) count themselves.
        if crate::hud::slot_stat(slot) == crate::hud::stat::NONE {
            return;
        }
        if let Some(o) = self.world.as_mut().and_then(|w| w.objects.get_mut(&owner)) {
            o.stats.insert(crate::hud::slot_stat(slot), bsk_proto::StatValue::Int(item));
        }
    }

    /// `GameServerConnection.invSwap`.
    pub fn inv_swap(&mut self, now: i32, a: (i32, u8, i32), b: (i32, u8, i32)) {
        if self.haunting() {
            return;
        }
        let Some(me) = self.world.as_ref().and_then(|w| w.player()) else { return };
        let position = WorldPos { x: me.x as f32, y: me.y as f32 };
        let msg = InvSwap {
            time: now,
            position,
            slot_object1: SlotObject { object_id: a.0, slot_id: a.1, object_type: a.2 },
            slot_object2: SlotObject { object_id: b.0, slot_id: b.1, object_type: b.2 },
        };
        self.send(msg.into());
        self.swaps.sent(now, &[(a.0, a.1), (b.0, b.1)]);
        self.predict(a.0, a.1, b.2);
        self.predict(b.0, b.1, a.2);
        self.sounds.push(("inventory_move_item".into(), 1.0, false));
    }

    /// `ItemGridMediator.addToPotionStack`: a health or magic potion from a slot into its stack
    /// (slot 254 or 255 of the player).
    pub fn add_to_stack(&mut self, now: i32, from: (i32, u8, i32)) {
        if self.haunting() {
            return;
        }
        let Some((k, (_, stack_slot))) = crate::hud::POTIONS.iter().enumerate().find(|(_, p)| p.0 == from.2) else { return };
        let Some(me) = self.world.as_ref().and_then(|w| w.player()) else { return };
        let (id, position) = (me.id, WorldPos { x: me.x as f32, y: me.y as f32 });
        let count_stat = if k == 0 { crate::hud::stat::HEALTH_POTION_STACK } else { crate::hud::stat::MAGIC_POTION_STACK };
        let count = me.stat_int(count_stat).unwrap_or(0);
        // A full stack takes no more (PotionModel.maxPotionCount).
        if count >= crate::hud::MAX_STACKED {
            self.sounds.push(("error".into(), 1.0, false));
            return;
        }
        let msg = InvSwap {
            time: now,
            position,
            slot_object1: SlotObject { object_id: from.0, slot_id: from.1, object_type: from.2 },
            slot_object2: SlotObject { object_id: id, slot_id: *stack_slot, object_type: -1 },
        };
        self.send(msg.into());
        self.swaps.sent(now, &[(from.0, from.1)]);
        self.predict(from.0, from.1, -1);
        if let Some(p) = self.world.as_mut().and_then(|w| w.objects.get_mut(&id)) {
            p.stats.insert(count_stat, bsk_proto::StatValue::Int(count + 1));
        }
        self.sounds.push(("inventory_move_item".into(), 1.0, false));
    }

    /// `useItem_new`: use a consumable (or InvUse item) in a slot. False if it can't be used.
    pub fn use_item(&mut self, now: i32, owner: i32, slot: u8, item: i32, data: &GameData) -> bool {
        if self.haunting() {
            return false;
        }
        let Some(xml) = data.objects.get(&(item as u16)).map(|d| &d.xml) else { return false };
        if !(xml.has("Consumable") || xml.has("InvUse")) {
            self.sounds.push(("error".into(), 1.0, false));
            return false;
        }
        self.sounds.push(("use_potion".into(), 1.0, false));
        let consumable = xml.has("Consumable");
        let msg = UseItem {
            time: now,
            slot_object: SlotObject { object_id: owner, slot_id: slot, object_type: item },
            item_use_pos: WorldPos { x: 0.0, y: 0.0 },
            use_type: 0,
        };
        self.send(msg.into());
        // An item that counts its doses down (the super elixirs) stays until its last.
        let left = self.world.as_ref().and_then(|w| w.objects.get(&owner)).and_then(|o| crate::hud::slot_doses(o, slot));
        let stays = !xml.has("SuccessorId") && left.unwrap_or_else(|| xml.int("Doses", 0)) > 1;
        if consumable && !stays {
            self.predict(owner, slot, -1);
        }
        true
    }

    /// `breakdownSlot` (Ctrl+right-click): break the item in a slot down. Only slots the
    /// server allows (it disconnects for others): our inventory and backpack, or a bag's.
    pub fn breakdown(&mut self, now: i32, owner: i32, slot: u8) {
        if self.haunting() {
            return;
        }
        let mine = self.world.as_ref().and_then(|w| w.me) == Some(owner);
        if (mine && !(4..20).contains(&slot)) || (!mine && slot >= 8) {
            return;
        }
        self.send(bsk_proto::BreakdownSlot { time: now, slot, object_id: owner }.into());
    }

    /// `invDrop`: put it on the ground.
    pub fn inv_drop(&mut self, owner: i32, slot: u8, item: i32) {
        if self.haunting() {
            return;
        }
        self.send(InvDrop { slot_object: SlotObject { object_id: owner, slot_id: slot, object_type: item } }.into());
        self.swaps.sent(self.now, &[(owner, slot)]);
        self.predict(owner, slot, -1);
    }

    /// `Player.useAltWeapon` (Space): the ability in slot 1, aimed at a world point; `angle`
    /// is the world direction of the mouse, for abilities that shoot.
    pub fn use_ability(&mut self, now: i32, x: f64, y: f64, angle: f64, data: &GameData) {
        if self.haunting() {
            return;
        }
        if self.session.map.as_ref().is_some_and(|m| m.disable_abilities) {
            return;
        }
        let Some(me) = self.world.as_ref().and_then(|w| w.player()) else { return };
        let item = me.stat_int(crate::hud::slot_stat(1)).unwrap_or(-1);
        let mp = me.stat_int(crate::hud::stat::MP).unwrap_or(0);
        // Silenced (the Infernal Brimstone Poison's user): no ability, as the server refuses it
        let paused = [bsk_world::condition::PAUSED, bsk_world::condition::SILENCED].iter().any(|&c| bsk_world::condition::has(me.conditions(), c));
        let id = me.id;
        let Some(xml) = data.objects.get(&(item as u16)).map(|d| &d.xml) else { return };
        // a tempered Realmforged ability costs a mana point less a rank (`RealmLines.MpCost`)
        // (nothing under the Arena's Overcharge, `arenapowers.rs`)
        let overcharged = self.world.as_ref().is_some_and(|w| self.arena_powers.overcharged(w, now));
        let cost = if overcharged {
            0
        } else if xml.has("Realmforged") {
            bsk_data::realm::mp_cost(xml.int("MpCost", 0), bsk_data::realm::temper(me.stat_str(123).unwrap_or("")))
        } else {
            xml.int("MpCost", 0)
        };
        // a Shiny one takes less (the server's `MpCostOf`)
        let cost = bsk_data::shiny::parse(me.stat_str(123).unwrap_or("")).map_or(cost, |s| bsk_data::shiny::mp_cost(cost, s.mana));
        // a Bard's lute while its song plays: a note (the server's `Player.Ballad.cs`), for
        // `NOTE_MP` and with no cooldown but a moment's, so every beat can be played
        let singing = me.stat_int(bsk_proto::stat::SONG).unwrap_or(0) > 0 && xml.children_named("Activate").any(|a| a.text.trim() == "Ballad");
        if singing {
            if paused || now < self.next_note {
                return;
            }
            if mp < crate::particles::ballad::NOTE_MP {
                self.sounds.push(("no_mana".into(), 1.0, false));
                return;
            }
            self.next_note = now + 120;
            let msg = UseItem {
                time: now,
                slot_object: SlotObject { object_id: id, slot_id: 1, object_type: item },
                item_use_pos: WorldPos { x: x as f32, y: y as f32 },
                use_type: 1,
            };
            self.send(msg.into());
            // heard at once, in time or not (`particles/ballad.rs`, `lute.rs`)
            if let Some(world) = &self.world {
                self.particles.ballad_press(world, now);
            }
            return;
        }
        if now < self.next_ability && !overcharged {
            return;
        }
        // Player.useAltWeapon: an error, or not enough mana.
        // a plane walk (a teleport that makes us invisible): not while invisible, nor until we've
        // been seen a moment, as the server refuses it
        // (not an Empowered boss's item, `RelicPower`: the Cloak of the Planar Rift is left as it was)
        let walks = !xml.has("RelicPower")
            && xml.children_named("Activate").any(|a| a.text.trim() == "Teleport")
            && xml.children_named("Activate").any(|a| a.text.trim() == "ConditionEffectSelf" && a.attr("effect") == Some("Invisible"));
        if paused || !xml.has("Usable") || (walks && now - self.last_invisible < VISIBLE_BEFORE_INVISIBLE) {
            self.sounds.push(("error".into(), 1.0, false));
            return;
        }
        if cost > mp {
            self.sounds.push(("no_mana".into(), 1.0, false));
            return;
        }
        // A held ability (the ninja stars): the key going down starts it (its effect while held,
        // mana draining); letting go throws it (`release_ability`), as `Player.useAltWeapon` did.
        if xml.has("MultiPhase") {
            if self.held_ability.is_some() {
                return;
            }
            self.held_ability = Some(item);
            self.next_ability = now + (xml.number("Cooldown", 0.5) * 1000.0) as i32;
            let msg = UseItem {
                time: now,
                slot_object: SlotObject { object_id: id, slot_id: 1, object_type: item },
                item_use_pos: WorldPos { x: x as f32, y: y as f32 },
                use_type: USE_START,
            };
            self.send(msg.into());
            return;
        }
        self.next_ability = now + (xml.number("Cooldown", 0.5) * 1000.0) as i32;
        let shoots = xml.children_named("Activate").any(|a| a.text.trim() == "Shoot");
        // a Blademaster's cut: which of the arts, by how we walk against the aim
        let art = is_jacket(xml).then(|| crate::particles::blades::art_of(self.world.as_ref().and_then(|w| w.heading), angle));
        let msg = UseItem {
            time: now,
            slot_object: SlotObject { object_id: id, slot_id: 1, object_type: item },
            item_use_pos: WorldPos { x: x as f32, y: y as f32 },
            use_type: art.map_or(1, |a| crate::particles::blades::ART_USE + a as u8),
        };
        self.send(msg.into());
        // our blades cut with it
        if let (Some(_), Some(world)) = (art, &mut self.world) {
            if let Some(me) = world.me.and_then(|id| world.objects.get_mut(&id)) {
                me.note_attack(now, angle);
            }
        }
        if shoots {
            let last_move = self.session.last_move_time().unwrap_or(now);
            let to_cursor = xml.has("ToCursor");
            let Some(world) = &mut self.world else { return };
            let mut shots = world.shoot_ability(now, item, angle, last_move, data);
            if to_cursor {
                world.land_at(&mut shots, x, y, data);
            }
            for p in shots {
                let msg = PlayerShoot {
                    time: now,
                    bullet_id: p.bullet_id,
                    container_type: p.container_type as i32,
                    starting_pos: WorldPos { x: p.start_x as f32, y: p.start_y as f32 },
                    angle: p.angle as f32,
                };
                self.send(msg.into());
            }
        }
    }

    /// The remaining client-side ability cooldown, in milliseconds.
    pub fn ability_cooldown_remaining(&self, now: i32) -> i32 {
        self.next_ability.saturating_sub(now).max(0)
    }

    /// Whether the Bard's lute may be heard soon: we're a Bard (or an Adept, whose glyphs chime on its
    /// harp), or a song plays near.
    pub fn bard_near(&self) -> bool {
        self.bard
    }

    /// What our Blademaster's next cut would be, aiming along `aim` (a world angle), for the mark at
    /// our feet (`particles/blades.rs`); nothing for anyone else.
    pub fn aim_blades(&mut self, aim: Option<f64>, data: &GameData) {
        let world = self.world.as_ref();
        let item = world.and_then(|w| w.player()).and_then(|me| me.stat_int(crate::hud::slot_stat(1))).unwrap_or(-1);
        let jacket = data.objects.get(&(item as u16)).is_some_and(|d| is_jacket(&d.xml)) && !self.haunting();
        self.particles.blade_aim = aim.filter(|_| jacket).map(|a| (a, crate::particles::blades::art_of(world.and_then(|w| w.heading), a)));
    }

    /// Whether a held ability's key is down (`use_ability` started a `MultiPhase` one).
    pub fn ability_held(&self) -> bool {
        self.held_ability.is_some()
    }

    /// The held ability's key came up: it ends, and with the mana for it (`MpEndCost`) its
    /// projectiles fly toward `angle` (`Player.useAltWeapon`'s release).
    pub fn release_ability(&mut self, now: i32, x: f64, y: f64, angle: f64, data: &GameData) {
        if self.haunting() {
            return;
        }
        let Some(item) = self.held_ability.take() else { return };
        let Some(me) = self.world.as_ref().and_then(|w| w.player()) else { return };
        let (id, mp) = (me.id, me.stat_int(crate::hud::stat::MP).unwrap_or(0));
        let Some(xml) = data.objects.get(&(item as u16)).map(|d| &d.xml) else { return };
        let throws = mp >= xml.int("MpEndCost", 0) && xml.has("Projectile");
        let msg = UseItem {
            time: now,
            slot_object: SlotObject { object_id: id, slot_id: 1, object_type: item },
            item_use_pos: WorldPos { x: x as f32, y: y as f32 },
            use_type: USE_END,
        };
        self.send(msg.into());
        if !throws || self.session.map.as_ref().is_some_and(|m| m.disable_abilities) {
            return;
        }
        let last_move = self.session.last_move_time().unwrap_or(now);
        let Some(world) = &mut self.world else { return };
        for p in world.shoot_ability(now, item, angle, last_move, data) {
            let msg = PlayerShoot {
                time: now,
                bullet_id: p.bullet_id,
                container_type: p.container_type as i32,
                starting_pos: WorldPos { x: p.start_x as f32, y: p.start_y as f32 },
                angle: p.angle as f32,
            };
            self.send(msg.into());
        }
    }

    /// F and V: a health or magic potion from the stacks (`UseBuyPotionCommand`).
    pub fn use_potion(&mut self, now: i32, which: usize) {
        if self.haunting() {
            return;
        }
        let Some(me) = self.world.as_ref().and_then(|w| w.player()) else { return };
        let stack = if which == 0 { crate::hud::stat::HEALTH_POTION_STACK } else { crate::hud::stat::MAGIC_POTION_STACK };
        if me.stat_int(stack).unwrap_or(0) <= 0 {
            return;
        }
        let (item, slot) = crate::hud::POTIONS[which];
        self.sounds.push(("use_potion".into(), 1.0, false));
        let msg = UseItem {
            time: now,
            slot_object: SlotObject { object_id: me.id, slot_id: slot, object_type: item },
            item_use_pos: WorldPos { x: me.x as f32, y: me.y as f32 },
            use_type: 1,
        };
        self.send(msg.into());
    }

    /// A player's account id (`ACCOUNT_ID_STAT`), as the account lists hold it.
    pub fn account_id(&self, object_id: i32) -> Option<String> {
        let o = self.world.as_ref()?.objects.get(&object_id)?;
        o.stat_str(38).map(str::to_owned).or_else(|| o.stat_int(38).map(|v| v.to_string()))
    }

    fn is_ignored(&self, object_id: i32) -> bool {
        self.account_id(object_id).is_some_and(|a| self.ignored.contains(&a))
    }

    pub fn request_trade(&mut self, name: &str) {
        if self.haunting() {
            return;
        }
        self.send(RequestTrade { name: name.to_owned() }.into());
    }

    /// Include or leave out one of our items (`TradeInventory.onSlotClick`).
    pub fn trade_toggle(&mut self, slot: usize, now: i32) {
        let Some(trade) = &mut self.trade else { return };
        let Some(item) = trade.mine.get(slot) else { return };
        if !item.tradeable || item.item <= 0 {
            return;
        }
        trade.my_offer[slot] = !trade.my_offer[slot];
        (trade.they_accepted, trade.i_accepted, trade.changed_at) = (false, false, now);
        let offer = List16(trade.my_offer.clone());
        self.send(ChangeTrade { offer }.into());
    }

    pub fn trade_accept(&mut self, now: i32) {
        let Some(trade) = &mut self.trade else { return };
        let (a, b) = trade.space_ok();
        if !(a && b) || now - trade.changed_at < TRADE_ACCEPT_DELAY {
            return;
        }
        trade.i_accepted = true;
        let msg = AcceptTrade { my_offer: List16(trade.my_offer.clone()), your_offer: List16(trade.their_offer.clone()) };
        self.send(msg.into());
    }

    pub fn trade_cancel(&mut self) {
        if self.trade.take().is_some() {
            self.send(CancelTrade {}.into());
        }
    }

    /// `Player.teleportTo`: once every 10 s.
    pub fn teleport(&mut self, object_id: i32, now: i32) {
        if self.haunting() {
            return;
        }
        if now < self.next_teleport {
            let secs = (self.next_teleport - now + 999) / 1000;
            self.add_chat("*Error*", "", &tn!(secs, "You can't teleport for {n} more second.|You can't teleport for {n} more seconds."), 0, 0, -1, now);
            return;
        }
        self.teleport_asked = Some((now, self.next_teleport));
        self.next_teleport = now + TELEPORT_COOLDOWN;
        self.send(Teleport { object_id }.into());
    }

    /// The server's error `text`: if it refuses the teleport just asked for (an invisible or
    /// paused player, a world without teleports), the cooldown it started is put back. "Too soon"
    /// keeps it: the server's own cooldown is running.
    fn teleport_refused(&mut self, text: &str, now: i32) {
        const REFUSALS: [&str; 2] = ["Cannot teleport", "Target does not exist"];
        if let Some((at, before)) = self.teleport_asked {
            if now - at < TELEPORT_REFUSAL_MS && REFUSALS.iter().any(|r| text.starts_with(r)) {
                self.next_teleport = before;
                self.teleport_asked = None;
            }
        }
    }

    /// A vote in the Arena (`ArenaVote`): 0 for the next wave, 1 to 5 to combine that many waves;
    /// only once the server has sent its votes.
    pub fn arena_vote(&mut self, action: u8) {
        if self.arena_votes.as_ref().is_some_and(|v| v.open) {
            self.send(bsk_proto::ArenaVote { action }.into());
        }
    }

    /// Answer the visit request in the corner (`VisitAnswer`).
    pub fn answer_visit(&mut self, yes: bool) {
        if let Some(v) = self.visit.take() {
            self.send(bsk_proto::VisitAnswer { id: v.id, answer: yes as u8 }.into());
        }
    }

    /// Hide the visit request once it has run out (the server tells the visitor then).
    pub fn expire_visit(&mut self, now: i32) {
        // the Crucible's warning goes once its portal is out of reach
        if let Some(id) = self.crucible_ask {
            let near = self.world.as_ref().and_then(|w| Some((w.objects.get(&id)?, w.player()?))).is_some_and(|(o, me)| (o.x - me.x).hypot(o.y - me.y) < 3.0);
            if !near {
                self.crucible_ask = None;
            }
        }
        if self.visit.as_ref().is_some_and(|v| now >= v.until) {
            self.visit = None;
        }
    }

    /// The event our quest arrow follows (`QuestPick`): that one, or back to the nearest (0).
    pub fn pick_quest(&mut self, object_id: i32) {
        if self.realm_events.is_some() {
            self.send(bsk_proto::QuestPick { object_id }.into());
        }
    }

    pub fn party_invite(&mut self, name: &str) {
        self.send(PartyInvite { name: name.to_owned() }.into());
    }

    pub fn guild_invite(&mut self, name: &str) {
        self.send(GuildInvite { name: name.to_owned() }.into());
    }

    /// Answer the invitation: yes or no.
    pub fn answer_invite(&mut self, yes: bool) {
        let Some((invite, _)) = self.invite.take() else { return };
        if !yes {
            return;
        }
        let msg: ClientMessage = match invite {
            Invite::Trade { name } => RequestTrade { name }.into(),
            Invite::Party { name, party_id } => JoinParty { leader: name, party_id }.into(),
            Invite::Guild { guild, .. } => JoinGuild { guild_name: guild }.into(),
        };
        self.send(msg);
    }

    /// Lock (list 0) or ignore (list 1) a player, or undo it (`EditAccountList`).
    pub fn edit_list(&mut self, list: i32, add: bool, object_id: i32) {
        self.send(EditAccountList { account_list_id: list, add, object_id }.into());
        if let Some(id) = self.account_id(object_id) {
            let set = if list == 0 { &mut self.locked } else { &mut self.ignored };
            if add {
                set.insert(id);
            } else {
                set.remove(&id);
            }
        }
    }

    /// The map's name (`Map.name_`): "Nexus", "Vault"...
    pub fn map_name(&self) -> &str {
        self.session.map.as_ref().map_or("", |m| m.name.as_str())
    }

    /// Ask the Marketplace (`MarketHandlers.cs`).
    pub fn market(&mut self, act: crate::market::Act) {
        use crate::market::Act;
        // MarketDealHandler: the deals (only sent once the server said it has them)
        let deal = |action: u8, id: i32, amount: i32| bsk_proto::MarketDeal { action, id, amount, slot: 0, qty: 0, hours: 0, currency: 1 };
        let msg: ClientMessage = match act {
            Act::Browse(version) => bsk_proto::MarketBrowse { version, gold: Some(1), tax_totals: Some(1), deals: Some(1) }.into(),
            Act::Sell { from_vault, chest, slot, price, hours, gold, auction, buyout, offers, deals } => bsk_proto::MarketSell {
                from_vault,
                chest,
                slot,
                price,
                hours,
                currency: Some(if gold { 0 } else { 1 }),
                // only to a server with deals (which the window knows: `deals`)
                auction: deals.then_some(u8::from(auction)),
                buyout: deals.then_some(buyout),
                offers: deals.then_some(u8::from(offers)),
            }
            .into(),
            // MarketActHandler: 1 buy, 2 take back, 3 collect from the box, 4 buy a listing slot
            Act::Buy(id, price) => bsk_proto::MarketAct { action: 1, id, price }.into(),
            Act::Cancel(id) => bsk_proto::MarketAct { action: 2, id, price: 0 }.into(),
            Act::Collect(id) => bsk_proto::MarketAct { action: 3, id, price: 0 }.into(),
            Act::Vault => bsk_proto::VaultContentsRequest {}.into(),
            Act::BuySlot(price) => bsk_proto::MarketAct { action: 4, id: 0, price }.into(),
            Act::Offer(id, amount) => deal(1, id, amount).into(),
            Act::Withdraw(id) => deal(2, id, 0).into(),
            Act::Accept(id, amount) => deal(3, id, amount).into(),
            Act::Decline(id) => deal(4, id, 0).into(),
            Act::Order { item, price, qty, hours, gold } => {
                bsk_proto::MarketDeal { action: 5, id: item as i32, amount: price, slot: 0, qty, hours, currency: if gold { 0 } else { 1 } }.into()
            }
            Act::Fill(id, crate::market::Pick::Inv(slot), price) => bsk_proto::MarketDeal { slot, ..deal(6, id, price) }.into(),
            // 10 (2.7.3 servers): from vault chest `qty`'s slot
            Act::Fill(id, crate::market::Pick::Vault(chest, slot), price) => bsk_proto::MarketDeal { slot, qty: chest as i16, ..deal(10, id, price) }.into(),
            Act::CancelOrder(id) => deal(7, id, 0).into(),
            Act::Prices(item) => deal(8, item as i32, 0).into(),
            Act::Bids(id) => deal(9, id, 0).into(),
        };
        self.send(msg);
    }

    /// Ask the Divine Forge (`ForgeHandlers.cs`).
    pub fn forge(&mut self, act: crate::forge::Act) {
        use crate::forge::Act;
        let msg: ClientMessage = match act {
            Act::Data => bsk_proto::ForgeDataRequest {}.into(),
            Act::Forge(result, slots) => bsk_proto::Forge { result, slots: bsk_proto::List8(slots) }.into(),
            Act::Sell(slots) => bsk_proto::ForgeSell { slots: bsk_proto::List8(slots) }.into(),
            Act::Withdraw(item) => bsk_proto::ForgeWithdraw { item }.into(),
            Act::ImprintShards => bsk_proto::ImprintRequest {}.into(),
            Act::Imprint(slot, imprint, choice) => {
                let [raised, lowered, lowered2] = choice.unwrap_or([255; 3]);
                bsk_proto::Imprint { slot, imprint, raised, lowered, lowered2 }.into()
            }
            Act::ImprintVault(chest, slot, imprint) => bsk_proto::ImprintVaultApply { chest, slot, imprint }.into(),
            Act::Corrupt(slot) => bsk_proto::Corrupt { slot }.into(),
            Act::Realmforge(action, item_type, slot, form) => bsk_proto::Realmforge { action, item_type, slot, form }.into(),
        };
        self.send(msg);
    }

    /// Ask for the Collection (`CollectionHandler.cs`).
    /// The Scrying Glass's asks (`Spectate`) and the lines typed in its chat (`SpectateSay`).
    pub fn glass(&mut self, actions: Vec<u8>, said: Vec<String>) {
        // not while changing worlds: the server cut off a client whose message came before its
        // player was in
        if self.world.as_ref().is_none_or(|w| w.me.is_none()) {
            return;
        }
        for action in actions {
            self.send(bsk_proto::Spectate { action }.into());
        }
        for text in said {
            self.send(bsk_proto::SpectateSay { text }.into());
        }
    }

    pub fn collection_request(&mut self) {
        self.send(bsk_proto::CollectionRequest {}.into());
    }

    /// Ask the Key & Pet Storage, or act on it (`KeyPetsHandler.cs`).
    pub fn key_pets_act(&mut self, a: crate::keypets::Act) {
        self.send(bsk_proto::KeyPetsAct { action: a.action, item: a.item, at: a.at, price: a.price }.into());
    }

    /// Ask the Pen Keeper, or have him act (`PetPenActHandler.cs`).
    pub fn pet_pen(&mut self, action: u8, slot: u8) {
        self.send(bsk_proto::PetPenAct { action, slot, slots: bsk_proto::Rest::default() }.into());
    }

    /// Feed the pet everything in these inventory slots at once (`petpen::FEED_MANY`).
    pub fn pet_feed(&mut self, slots: Vec<u8>) {
        self.send(bsk_proto::PetPenAct { action: crate::petpen::FEED_MANY, slot: slots.len() as u8, slots: bsk_proto::Rest(slots) }.into());
    }

    /// Ask what our death would pay now (the Records' Death fame), answered by `DeathFame`.
    pub fn death_fame_ask(&mut self) {
        self.send(bsk_proto::DeathFameAsk {}.into());
    }

    /// Ask for the vault window's contents (`VaultContentsHandler.cs`), or move an item for it.
    pub fn vault(&mut self, act: crate::vault::Act, now: i32) {
        match act {
            crate::vault::Act::Request => self.send(bsk_proto::VaultContentsRequest {}.into()),
            crate::vault::Act::Swap(a, b) => self.inv_swap(now, a, b),
            crate::vault::Act::Move(chest, hard) => self.send(bsk_proto::VaultChestMove { chest, hard }.into()),
        }
    }

    /// Ask the quest log's server side (`QuestTracker.cs`).
    pub fn quest(&mut self, act: crate::quests::Act) {
        use crate::quests::Act;
        let msg: ClientMessage = match act {
            Act::Request => bsk_proto::QuestsRequest {}.into(),
            Act::Claim(kind, id) => bsk_proto::QuestClaim { kind, id }.into(),
            Act::Say(command) => return self.say(command),
        };
        self.send(msg);
    }

    /// Ask the Realm Pass's server side (`PassTracker.cs`).
    pub fn pass(&mut self, act: crate::pass::Act) {
        let (kind, value) = act.wire();
        self.send(bsk_proto::PassAct { kind, value }.into());
    }

    /// The Options switch for the dungeon guide changed: tell the server, once we're in.
    pub fn set_guide(&mut self, on: bool) {
        if on == self.guide_on {
            return;
        }
        self.guide_on = on;
        if !on {
            self.guide.clear();
        }
        if self.world.as_ref().is_some_and(|w| w.me.is_some()) {
            self.send(bsk_proto::GuideSubscribe { on }.into());
        }
    }

    /// Ask the community goals' server side (`CommunityGoals.cs`).
    pub fn community(&mut self, act: crate::community::Act) {
        use crate::community::Act;
        let msg: ClientMessage = match act {
            Act::Request => bsk_proto::CommunityRequest {}.into(),
            Act::Claim(key, tier) => {
                // its chat lines (what was paid, a lucky roll) wait for the reel
                if self.claim_hold.is_none() {
                    self.claim_hold = Some(ClaimHold { lines: Vec::new(), since: None, answered: false });
                }
                bsk_proto::CommunityClaim { key, tier }.into()
            }
            Act::Boost(key) => bsk_proto::CommunityBoost { key }.into(),
        };
        self.send(msg);
    }

    /// The chat lines held for a claim: let them go once it's answered and its reel has played
    /// (`rolling` false: every roll landed, or the window shut), or if no answer comes in
    /// `CLAIM_HOLD_MS`.
    pub fn claim_chat(&mut self, rolling: bool, now: i32) {
        let Some(h) = &mut self.claim_hold else { return };
        let since = *h.since.get_or_insert(now);
        let go = if h.answered { !rolling } else { now - since >= CLAIM_HOLD_MS };
        if !go {
            return;
        }
        for t in self.claim_hold.take().map(|h| h.lines).unwrap_or_default() {
            self.add_chat(&t.name, &t.recipient, &t.text, t.name_color, t.text_color, t.num_stars, now);
        }
    }

    /// The Armoire: wear this skin (0: the class's own look).
    pub fn reskin(&mut self, skin_id: i32) {
        self.send(Reskin { skin_id }.into());
    }

    pub fn choose_name(&mut self, name: &str) {
        self.send(ChooseName { name: name.to_owned() }.into());
    }

    pub fn create_guild(&mut self, name: &str) {
        self.send(CreateGuild { name: name.to_owned() }.into());
    }

    /// Remove someone from the guild (ourselves: leave it).
    pub fn guild_remove(&mut self, name: &str) {
        self.send(GuildRemove { name: name.to_owned() }.into());
    }

    pub fn change_guild_rank(&mut self, name: &str, guild_rank: i32) {
        self.send(ChangeGuildRank { name: name.to_owned(), guild_rank }.into());
    }

    /// Potion storage: kind 0-7, action 0 store, 1 take, 2 drink, 3 drink to the maximum, 4
    /// upgrade.
    pub fn use_storage(&mut self, kind: u8, action: u8) {
        self.send(UseStorage { kind, action }.into());
    }

    /// `Buy`: buy what the shop sells.
    /// Buy what `object_id` sells, in `currency` (0 gold, 1 fame) when it sells for either.
    pub fn buy(&mut self, object_id: i32, currency: Option<u8>) {
        if self.haunting() {
            return;
        }
        self.send(Buy { object_id, currency }.into());
    }

    /// `Merchant.update`: every 5 s a merchant in view says what's special about it ("New!",
    /// "2 left!", "20% off!").
    pub fn merchant_balloons(&mut self, now: i32, data: &GameData) {
        let Some(world) = &self.world else { return };
        for o in world.objects.values() {
            let Some(d) = data.objects.get(&o.object_type) else { continue };
            if d.class != ObjectClass::Merchant {
                continue;
            }
            let stat = |id: u8| o.stat_int(id);
            let mut lines: Vec<(String, [u32; 3])> = Vec::new();
            match stat(crate::hud::merch::MINS_LEFT) {
                Some(i32::MAX) => lines.push((tr("New!").into(), [0xE6E6E6, 0xFFFFFF, 0x5A8025])),
                Some(m @ 0..=5) => {
                    let t = match m {
                        0 => tr("Going soon!").to_owned(),
                        m => tn!(m, "Going in {n} min!|Going in {n} mins!"),
                    };
                    lines.push((t, [0x5B2626, 0xFC8642, 0xFC8642]));
                }
                _ => {}
            }
            if let Some(c @ 1..=2) = stat(crate::hud::merch::COUNT) {
                lines.push((tn!(c, "{n} left!|{n} left!"), [0x5B2626, 0xFC8642, 0xFC8642]));
            }
            if let Some(dsc) = stat(crate::hud::merch::DISCOUNT).filter(|&d| d > 0) {
                lines.push((tf!("{dsc}% off!", dsc), [0x608033, 0xFFFF8F, 0xFFFF8F]));
            }
            if lines.is_empty() {
                continue;
            }
            let entry = self.merchant_talk.entry(o.id).or_insert((now - 5000, 0));
            if now - entry.0 < 5000 {
                continue;
            }
            entry.1 = (entry.1 + 1) % lines.len();
            entry.0 = now;
            let (text, colors) = lines[entry.1].clone();
            self.bubbles.retain(|b| b.object_id != o.id);
            self.bubbles.push(crate::view::Bubble { object_id: o.id, text, colors, kind: crate::options::bubble::NPCS, at: now, life: 3000 });
        }
    }

    pub fn use_portal(&mut self, object_id: i32) {
        if self.haunting() {
            return;
        }
        self.socket.send(&UsePortal { object_id }.into());
    }

    /// Enter a portal the player chose: the Crucible's first asks (how often it can be climbed,
    /// that it's meant for a group), the rest at once.
    pub fn enter_portal(&mut self, object_id: i32, data: &bsk_data::GameData) {
        let crucible = self
            .world
            .as_ref()
            .and_then(|w| w.objects.get(&object_id))
            .and_then(|o| data.objects.get(&o.object_type))
            .is_some_and(|d| d.id == crate::crucible::PORTAL);
        if crucible && self.crucible_ask != Some(object_id) {
            self.crucible_ask = Some(object_id);
            return;
        }
        self.crucible_ask = None;
        self.use_portal(object_id);
    }

    /// Back to the nexus (the R key). Not from the nexus itself: the server disconnects for that.
    pub fn escape(&mut self) {
        // a ghost's way out is on to its death screen
        if self.grave.is_some() {
            let now = self.now;
            self.leave_grave(now);
            return;
        }
        if self.haunting() {
            return;
        }
        if self.session.map.as_ref().is_some_and(|m| m.name != "Nexus") {
            // the Nexus key, told before we go (a death on the way shows it)
            let now = self.now;
            self.held_keys.nexus_until = now + HELD_KEY_TAP_MS * 2;
            let held = self.held_keys.sent | bsk_net::replay::keys::NEXUS;
            self.tell_keys(held, now, true);
            self.socket.send(&Escape {}.into());
        }
    }

    /// What we hold now (`bsk_net::replay::keys` bits), each frame: told to a world that keeps
    /// death replays at each change, at most every `HELD_KEYS_GAP_MS`. A press of the ability
    /// or the Nexus key stays lit `HELD_KEY_TAP_MS` or so, so a tap is seen.
    pub fn hold_keys(&mut self, held: u8, now: i32) {
        use bsk_net::replay::keys;
        let k = &mut self.held_keys;
        let mut held = held & !keys::NEXUS;
        if held & keys::ABILITY != 0 {
            k.ability_until = now + HELD_KEY_TAP_MS;
        } else if now < k.ability_until {
            held |= keys::ABILITY;
        }
        if now < k.nexus_until {
            held |= keys::NEXUS;
        }
        self.tell_keys(held, now, false);
    }

    fn tell_keys(&mut self, held: u8, now: i32, at_once: bool) {
        let k = &self.held_keys;
        if !k.wanted || self.dying.is_some() || self.grave.is_some() || held == k.sent || (!at_once && now - k.sent_at < HELD_KEYS_GAP_MS) {
            return;
        }
        self.held_keys.sent = held;
        self.held_keys.sent_at = now;
        self.send(bsk_proto::ReplayKeys { keys: held }.into());
    }

    pub fn close(&mut self) {
        if !self.counts.is_empty() {
            log::info!("sent: {:?}", self.counts);
        }
        self.socket.close();
    }
}

fn clone_hello(h: &HelloParams) -> HelloParams {
    HelloParams {
        build_version: h.build_version.clone(),
        game_id: h.game_id,
        guid: h.guid.clone(),
        password: h.password.clone(),
        key_time: h.key_time,
        key: h.key.clone(),
    }
}
/// Whether an item is a Blademaster's jacket: its first use is one of the Blade Arts.
fn is_jacket(xml: &bsk_data::xml::Element) -> bool {
    xml.children_named("Activate").any(|a| a.text.trim() == "BladeArts")
}

