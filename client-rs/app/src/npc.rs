//! The NPCs of the Nexus and the guild hall, and the windows they open (the AIR client's
//! `CharacterChangerPanel`, `ReskinPanel`, `NameChangerPanel`, `Guild*Panel` and
//! `PotionsPanel`, and their frames): the Armoire's skins, choosing a name, creating or leaving
//! a guild, the guild board and member list, potion storage, the Nexus's arena leaderboard, and
//! its Hall of Champions (drawn by `champions.rs`).
//!
//! One window is open at a time, over the world. It takes the mouse and the keyboard until it
//! closes (Escape, its close button, or a click outside it).

use crate::hud::{Layout, Ui};
use crate::i18n::{mark, tf, tn, tr};
use crate::theme::{self, color, Kind};
use bsk_net::account::{ArenaBoard, ArenaRun, ArenaSeason, Guild};
use bsk_world::GameObj;
use winit::keyboard::KeyCode;

/// Account and guild stats (`StatData`).
pub mod stat {
    pub const NUM_STARS: u8 = 30;
    pub const NAME_CHOSEN: u8 = 56;
    pub const GUILD_NAME: u8 = 62;
    pub const GUILD_RANK: u8 = 63;
}

/// Changing a chosen name (`ChooseNameHandler.NAME_CHANGE_FAME`, fame; the AIR client's was
/// 100 gold), `GuildRegisterPanel`'s price (fame; the Guild Register sends its own, 0 during a
/// free guilds event, and older servers none), and potion storage's upgrade
/// (`DbAccount.PotionStorageUpgradeCost`, fame).
pub const NAME_CHANGE_PRICE: i32 = 50_000;
pub const GUILD_PRICE: i32 = 1000;
pub const STORAGE_UPGRADE_PRICE: i32 = 1000;

/// An NPC with a panel, by its object class.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum NpcKind {
    CharacterChanger,
    /// The Armoire (`ReskinVendor`).
    Reskin,
    NameChanger,
    GuildRegister,
    GuildBoard,
    GuildChronicle,
    PotionStorage,
    /// The Key & Pet Storage beside it (`keypets.rs`).
    KeyPetStorage,
    /// `MarketNPC`: the marketplace.
    Market,
    /// The Arena Leaderboard trophy in the Nexus's south yard: the best arena runs.
    ArenaLeaderboard,
    /// The Crucible Leaderboard beside it: the best Crucible climbs.
    CrucibleLeaderboard,
    /// The Divine Forge in the Nexus's forge hall: forging, and selling items for fame.
    Forge,
    /// The Enchanter beside it: imprinting gear.
    Enchanter,
    /// The Tinkerer by the Nexus spawn: the quest log's quests.
    QuestMaster,
    /// The Chronicler by the Nexus spawn: the quest log's daily rewards and achievements.
    Chronicler,
    /// The Champions Monument south of the Nexus spawn: the Hall of Champions' boards.
    ChampionsBoard,
    /// A champion's statue round it: the Hall, at its board.
    ChampionStatue,
    /// The Herald in the Nexus's leaderboard court, west of the spawn: the server's week.
    Herald,
    /// The Warcaller at the north point of the Nexus spawn: the community goals.
    CommunityGoals,
    /// The Wayfarer beside him: the Realm Pass (`pass.rs`).
    RealmPass,
    /// The Collection stand in the vault: every piece of gear the account has had.
    Collection,
    /// The Cosmic Anvil the Mysterious One leaves in the Black Between: corrupting Enthroned gear.
    CosmicAnvil,
    /// The Pen Keeper at the pet pen east of the Arena court: pets in and out, and raised.
    PetPen,
    /// The Scrying Glass north of the Nexus spawn: its big view (`glass.rs`).
    ScryingGlass,
    /// A new player's guide, of the Lantern Company (`newcomer.rs`).
    Guide,
}

impl NpcKind {
    pub fn of_class(class: &str) -> Option<Self> {
        Some(match class {
            "CharacterChanger" => Self::CharacterChanger,
            "ReskinVendor" => Self::Reskin,
            "NameChanger" => Self::NameChanger,
            "GuildRegister" => Self::GuildRegister,
            "GuildBoard" => Self::GuildBoard,
            "GuildChronicle" => Self::GuildChronicle,
            "PotionStorage" => Self::PotionStorage,
            "KeyPetStorage" => Self::KeyPetStorage,
            "MarketNPC" => Self::Market,
            "ArenaLeaderboard" => Self::ArenaLeaderboard,
            "CrucibleLeaderboard" => Self::CrucibleLeaderboard,
            "Forge" => Self::Forge,
            "Enchanter" => Self::Enchanter,
            "QuestMaster" => Self::QuestMaster,
            "Chronicler" => Self::Chronicler,
            "ChampionsBoard" => Self::ChampionsBoard,
            "ChampionStatue" => Self::ChampionStatue,
            "Herald" => Self::Herald,
            "CommunityGoals" => Self::CommunityGoals,
            "RealmPass" => Self::RealmPass,
            "Collection" => Self::Collection,
            "PetPen" => Self::PetPen,
            "CosmicAnvil" => Self::CosmicAnvil,
            "ScryingGlass" => Self::ScryingGlass,
            "CompanyGuide" => Self::Guide,
            _ => return None,
        })
    }
}

/// `GuildUtil.rankToString`.
pub fn rank_name(rank: i32) -> &'static str {
    match rank {
        r if r >= 40 => tr("Founder"),
        r if r >= 30 => tr("Leader"),
        r if r >= 20 => tr("Officer"),
        r if r >= 10 => tr("Member"),
        _ => tr("Initiate"),
    }
}

/// `GuildUtil.rankToIcon`: the guild-rank badges in `lofiInterfaceBig`.
pub fn rank_icon(rank: i32) -> u32 {
    match rank {
        r if r >= 40 => 16,
        r if r >= 30 => 17,
        r if r >= 20 => 18,
        r if r >= 10 => 19,
        _ => 20,
    }
}

fn int(me: &GameObj, id: u8) -> i32 {
    me.stat_int(id).unwrap_or(0)
}

fn guild(me: &GameObj) -> &str {
    me.stat_str(stat::GUILD_NAME).unwrap_or("")
}

/// What making a guild costs, from the price the Guild Register sent: `0` is free.
pub fn guild_price_text(price: Option<i32>) -> String {
    match price.unwrap_or(GUILD_PRICE) {
        0 => tr("free").to_owned(),
        p => tn!(p, "{n} fame|{n} fame", n = crate::hud::group_digits(p)),
    }
}

/// What the interact area shows for an NPC: a line under its name, and the button (its label
/// and look), if there is one to press. `price`: what the NPC sends (the Guild Register's).
pub fn interact_text(kind: NpcKind, me: &GameObj, rank_req: i32, price: Option<i32>) -> (String, Option<(String, Kind)>) {
    let open = |line: &str, button: &str| (line.to_owned(), Some((button.to_owned(), Kind::Primary)));
    match kind {
        NpcKind::CharacterChanger => open(tr("Change characters"), tr("Change")),
        NpcKind::Reskin => open(tr("Change your skin"), tr("Choose")),
        NpcKind::NameChanger => {
            if int(me, stat::NUM_STARS) < rank_req {
                (tf!("Rank {rank_req} needed", rank_req), None)
            } else if int(me, stat::NAME_CHOSEN) != 0 {
                let name = me.name().unwrap_or("");
                (tf!("Your name is {name}", name), Some((tn!(NAME_CHANGE_PRICE, "{n} fame|{n} fame", n = crate::hud::group_digits(NAME_CHANGE_PRICE)), Kind::Primary)))
            } else {
                open(tr("Choose your account name"), tr("Choose"))
            }
        }
        NpcKind::GuildRegister => {
            let g = guild(me);
            if g.is_empty() {
                (String::from(tr("Create a guild")), Some((tf!("Create  ·  {price}", price = guild_price_text(price)), Kind::Primary)))
            } else {
                (tf!("{rank} of {guild}", rank = rank_name(int(me, stat::GUILD_RANK)), guild = g), Some((tr("Renounce").to_owned(), Kind::Danger)))
            }
        }
        NpcKind::GuildBoard => open(tr("The guild's notices"), tr("View")),
        NpcKind::GuildChronicle => open(tr("The guild's members"), tr("View")),
        NpcKind::PotionStorage => open(tr("Store stat potions"), tr("Open")),
        NpcKind::KeyPetStorage => open(tr("Store dungeon keys and pets"), tr("Open")),
        NpcKind::Market => open(tr("Buy and sell items"), tr("Manage")),
        NpcKind::ArenaLeaderboard => open(tr("The arena's best runs"), tr("View")),
        NpcKind::CrucibleLeaderboard => open(tr("The Crucible's best climbs"), tr("View")),
        NpcKind::Forge | NpcKind::Enchanter => open(tr("The Divine Workbench"), tr("Open")),
        NpcKind::CosmicAnvil => open(tr("Corrupt Enthroned gear"), tr("Open")),
        NpcKind::QuestMaster => open(tr("Daily, weekly and monthly quests"), tr("Quests")),
        NpcKind::Chronicler => open(tr("Daily rewards and achievements"), tr("Open")),
        NpcKind::ChampionsBoard => open(tr("The living's best, and their rewards"), tr("View")),
        NpcKind::ChampionStatue => open(tr("A champion of the Hall"), tr("View")),
        NpcKind::Herald => open(tr("This week in the realm"), tr("View")),
        NpcKind::CommunityGoals => open(tr("The realm's goals, together"), tr("Rally")),
        NpcKind::RealmPass => open(tr("The season's road and its rewards"), tr("Open")),
        NpcKind::Collection => open(tr("Every piece of gear you've had"), tr("View")),
        NpcKind::PetPen => open(tr("Feed and swap your pets"), tr("Open")),
        NpcKind::ScryingGlass => open(tr("Watch adventurers out in the realm"), tr("Watch")),
        NpcKind::Guide => open(tr("Your guide, of the Lantern Company"), tr("Talk")),
    }
}

/// The eight stat potions storage keeps, in its order (`UseStorage`'s kind): name, the potion
/// and its greater form, the bar's colour.
pub const POTIONS: [(&str, i32, i32, u32); 8] = [
    (mark("Life"), 2793, 9070, 0x5EDDDD),
    (mark("Mana"), 2794, 9071, 0xFFEA55),
    (mark("Attack"), 2591, 9064, 0xE87EE8),
    (mark("Defense"), 2592, 9065, 0x9A9A9A),
    (mark("Speed"), 2593, 9066, 0x70E08C),
    (mark("Dexterity"), 2636, 9069, 0xFD9D3E),
    (mark("Vitality"), 2612, 9067, 0xF53434),
    (mark("Wisdom"), 2613, 9068, 0x77B5F2),
];

/// Which text a prompt asks for.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Prompt {
    /// `ChooseNameFrame`: letters only, at most 10.
    Name,
    /// `CreateGuildFrame`: letters and spaces, at most 20.
    Guild,
}

impl Prompt {
    fn max(self) -> usize {
        match self {
            Prompt::Name => 10,
            Prompt::Guild => 20,
        }
    }

    fn allows(self, c: char) -> bool {
        c.is_ascii_alphabetic() || (self == Prompt::Guild && c == ' ')
    }
}

/// A skin on the Armoire's shelves.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct ArmoireSkin {
    /// The skin's type (0: the class's own look).
    pub skin: u16,
    pub lock: SkinLock,
    /// Its price in gold.
    pub cost: i32,
}

/// Whether the account may wear a skin, or what it takes.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SkinLock {
    Owned,
    /// For sale, for its price in gold.
    ForSale,
    /// The class must reach this level first.
    Level(i32),
    /// Only the Realm Pass gives it.
    Pass,
}

/// The gold the account has (`CREDITS_STAT`).
const CREDITS: u8 = 35;

/// Skins in a row of the Armoire.
const SKIN_COLUMNS: usize = 5;

/// A window an NPC opened.
#[derive(Clone, Debug)]
pub enum Window {
    /// The Armoire: the class's skins (the class's own look first), and the one being bought.
    Skins { class: u16, skins: Vec<ArmoireSkin>, confirm: Option<ArmoireSkin> },
    Prompt { prompt: Prompt, input: String, error: Option<String>, busy: bool },
    /// Leave the guild?
    Renounce,
    /// `/discord`: the server's invite, to open in the browser.
    Discord,
    /// The board's text once it has come, and the text being edited.
    Board { text: Option<String>, edit: Option<String>, error: Option<String> },
    Members { list: Option<Guild>, page: usize, error: Option<String> },
    Potions { counts: Option<(Vec<i32>, i32)>, error: Option<String> },
    /// `/arena/leaderboard`, best first, once it has come: solo runs or group runs, of a season
    /// (None: the current one), with every season (kept while another tab loads). With
    /// `crucible`, `/crucible/leaderboard`'s climbs instead (no seasons; a run's wave its floors).
    Leaderboard { solo: bool, season: Option<i32>, board: Option<ArenaBoard>, seasons: Vec<ArenaSeason>, error: Option<String>, crucible: bool },
    /// `/champions/board`: the Hall of Champions.
    Champions(Box<crate::champions::View>),
    /// `/stats/weekly`: the server's week, once it has come.
    Weekly { stats: Option<bsk_net::account::WeeklyStats>, error: Option<String> },
}

/// What the player did in a window.
#[derive(Clone, Debug, PartialEq, Eq)]
pub enum Act {
    Reskin(i32),
    /// Buy this skin and wear it (a `Reskin` for a skin the account lacks).
    BuySkin(i32),
    ChooseName(String),
    CreateGuild(String),
    /// Leave the guild (`GuildRemove` with our own name).
    Renounce,
    /// Open the Discord invite in the browser.
    OpenDiscord,
    SaveBoard(String),
    ChangeRank(String, i32),
    Remove(String),
    /// `UseStorage`: potion kind 0-7, action (0 store, 1 take, 2 drink, 3 drink to the
    /// maximum, 4 upgrade).
    Storage(u8, u8),
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Hit {
    Close,
    /// The Armoire's skin at this place.
    Skin(usize),
    /// Back from a question to the window behind it.
    Back,
    Submit,
    Edit,
    Page(i32),
    Promote(usize),
    Demote(usize),
    Remove(usize),
    Storage(u8, u8),
    Tab(usize),
    Solo(bool),
    Season(i32),
}

/// The open window and its buttons as last drawn.
#[derive(Default)]
pub struct Npcs {
    pub window: Option<Window>,
    rect: Option<[f32; 4]>,
    buttons: Vec<(Hit, [f32; 4])>,
    /// When to fetch the stored potions again, after using the storage.
    pub reload_at: Option<i32>,
    /// The price the Guild Register sent when its window was opened.
    pub guild_price: Option<i32>,
    /// A skin bought at the Armoire, until the character wears it (then the account owns it).
    /// Kept when the window closes.
    pub buying: Option<u16>,
}

/// Rows of the member list per page.
const MEMBER_ROWS: usize = 10;

/// The guild window's summary above its members, unscaled.
const GUILD_HEAD: f32 = 88.0;

pub(crate) fn thousands(n: i64) -> String {
    crate::hud::group_digits(n.clamp(0, i32::MAX as i64) as i32)
}

/// The guild's summary at the top of its window: its hall and place on the Hall of Champions, then
/// its guild fame, vault and loot boost, and the next hall. Returns its height.
fn guild_head(ui: &mut Ui, g: &Guild, body: [f32; 4], s: f32, font: impl Fn(f32) -> f32) -> f32 {
    if g.level == 0 {
        return 0.0; // an older server: the members only
    }
    let (x, y) = (body[0], body[1]);
    let hall = tf!("Guild Hall {level} of 4", level = g.level);
    ui.label(&hall, x, y, font(14.0), true, color::GOLD);
    let hw = ui.measure(&hall, font(14.0), true);
    let on = |board: Option<(i32, i64)>, name: &str| match board {
        Some((rank, fame)) if rank <= 10 => format!("#{rank} {name} ({})", thousands(fame)),
        Some((_, fame)) => format!("{name} {}", thousands(fame)),
        None => format!("{name} -"),
    };
    let place = tf!("Hall of Champions: {living}  ·  {dead}", living = on(g.living, tr("Living")), dead = on(g.dead, tr("Dead")));
    let pw = (body[2] - hw - 16.0 * s).max(0.0);
    let place = fit(ui, &place, font(11.5), pw);
    ui.label(&place, x + hw + 16.0 * s, y + 2.0 * s, font(11.5), false, color::TEXT_DIM);
    // the hall's buffs for every member (an older server sends none: it gave 1% loot)
    let buffs = if g.buffs.is_empty() { tr("+1% loot").to_owned() } else { short_buffs(&g.buffs) };
    let buffs = fit(ui, &tf!("Every member: {buffs}", buffs), font(11.5), body[2]);
    ui.label(&buffs, x, y + 22.0 * s, font(11.5), true, color::GOOD);
    let line = tf!(
        "Guild fame {fame} ({earned} earned)  ·  Vault {used}/{slots}",
        fame = thousands(g.fame),
        earned = thousands(g.total_fame),
        used = g.vault_used,
        slots = g.vault_slots
    );
    let line = fit(ui, &line, font(11.5), body[2]);
    ui.label(&line, x, y + 40.0 * s, font(11.5), false, color::TEXT);
    let next = match (g.next_price > 0, g.next_buffs.is_empty()) {
        (true, false) => tf!("Next hall, {price} guild fame: {buffs}", price = thousands(g.next_price), buffs = short_buffs(&g.next_buffs)),
        (true, true) => tf!("Next hall: {price} guild fame, bought by a leader in the hall.  /ginfo  /gvault", price = thousands(g.next_price)),
        _ => tr("The guild has the grandest hall.  /ginfo  /gvault").to_owned(),
    };
    let next = fit(ui, &next, font(11.0), body[2]);
    ui.label(&next, x, y + 58.0 * s, font(11.0), false, color::TEXT_MUTED);
    GUILD_HEAD * s
}

/// A hall's buffs as the server words them, in the stats panel's short names to fit the window:
/// "+40 health and mana" is "+40 HP and MP".
fn short_buffs(text: &str) -> String {
    [("experience", "XP"), ("health", "HP"), ("mana", "MP"), ("vitality", "VIT"), ("wisdom", "WIS")]
        .iter()
        .fold(text.to_owned(), |s, (long, short)| s.replace(long, short))
}

/// Runs the leaderboard shows: the best in its own card, then the rest in rows.
pub const LEADERBOARD_RUNS: usize = 10;

/// A run's time: "12:05", "1:02:05", or a dash for runs from before times were kept.
pub fn run_time(seconds: i32) -> String {
    if seconds < 0 {
        return "—".to_owned();
    }
    let (h, m, s) = (seconds / 3600, seconds / 60 % 60, seconds % 60);
    if h > 0 { format!("{h}:{m:02}:{s:02}") } else { format!("{m}:{s:02}") }
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

impl Npcs {
    pub fn open(&mut self, window: Window) {
        self.window = Some(window);
        self.rect = None;
        self.buttons.clear();
    }

    pub fn close(&mut self) {
        let buying = self.buying;
        *self = Npcs { buying, ..Npcs::default() };
    }

    /// A click: inside the window it may do something; outside, it closes the window.
    pub fn click(&mut self, pos: (f64, f64), me: Option<&GameObj>) -> Option<Act> {
        self.window.as_ref()?;
        if self.rect.is_some_and(|r| !inside(r, pos)) {
            self.close();
            return None;
        }
        let hit = self.buttons.iter().find(|(_, r)| inside(*r, pos)).map(|(h, _)| *h)?;
        if hit == Hit::Close || (hit == Hit::Submit && matches!(self.window, Some(Window::Renounce | Window::Discord))) {
            let act = if matches!(self.window, Some(Window::Discord)) { Act::OpenDiscord } else { Act::Renounce };
            self.close();
            return (hit == Hit::Submit).then_some(act);
        }
        let my_rank = me.map_or(0, |m| int(m, stat::GUILD_RANK));
        match (hit, self.window.as_mut()?) {
            (Hit::Skin(i), Window::Skins { skins, confirm, .. }) => {
                let k = *skins.get(i)?;
                match k.lock {
                    SkinLock::Owned => Some(Act::Reskin(k.skin as i32)),
                    // a free one is taken at a click: nothing to ask
                    SkinLock::ForSale if k.cost <= 0 => Some(Act::BuySkin(k.skin as i32)),
                    SkinLock::ForSale => {
                        *confirm = Some(k);
                        None
                    }
                    _ => None,
                }
            }
            (Hit::Back, Window::Skins { confirm, .. }) => {
                *confirm = None;
                None
            }
            (Hit::Submit, Window::Skins { confirm, .. }) => {
                let k = confirm.take()?;
                Some(Act::BuySkin(k.skin as i32))
            }
            (Hit::Submit, Window::Prompt { prompt, input, busy, error }) => submit(*prompt, input, busy, error),
            (Hit::Edit, Window::Board { text, edit, .. }) => {
                if edit.is_none() {
                    *edit = Some(text.clone().unwrap_or_default());
                }
                None
            }
            (Hit::Submit, Window::Board { text, edit, .. }) => {
                let board = edit.take()?;
                *text = Some(board.clone());
                Some(Act::SaveBoard(board))
            }
            (Hit::Page(d), Window::Members { page, list, .. }) => {
                let n = list.as_ref().map_or(0, |l| l.members.len());
                let pages = n.div_ceil(MEMBER_ROWS).max(1) as i32;
                *page = (*page as i32 + d).clamp(0, pages - 1) as usize;
                None
            }
            (Hit::Promote(i) | Hit::Demote(i) | Hit::Remove(i), Window::Members { list: Some(guild), .. }) => {
                let m = guild.members.get(i)?;
                match hit {
                    Hit::Promote(_) => Some(Act::ChangeRank(m.name.clone(), (m.rank + 10).min(my_rank))),
                    Hit::Demote(_) => Some(Act::ChangeRank(m.name.clone(), (m.rank - 10).max(0))),
                    _ => Some(Act::Remove(m.name.clone())),
                }
            }
            (Hit::Storage(kind, action), _) => Some(Act::Storage(kind, action)),
            (Hit::Tab(i), Window::Champions(view)) => {
                view.tab = i;
                None
            }
            (Hit::Solo(on), Window::Leaderboard { solo, board, error, .. }) => {
                if *solo != on {
                    (*solo, *board, *error) = (on, None, None);
                    self.reload_at = Some(0);
                }
                None
            }
            (Hit::Season(n), Window::Leaderboard { season, board, error, .. }) => {
                // the season asked for, or the one shown (the current one, before any was asked)
                let at = season.or(board.as_ref().map(|b| b.season).filter(|&s| s > 0));
                if at != Some(n) {
                    (*season, *board, *error) = (Some(n), None, None);
                    self.reload_at = Some(0);
                }
                None
            }
            _ => None,
        }
    }

    /// A key, while the window is open. Escape closes it; prompts and the board take text.
    pub fn key(&mut self, code: KeyCode, text: Option<&str>) -> Option<Act> {
        let enter = matches!(code, KeyCode::Enter | KeyCode::NumpadEnter);
        match self.window.as_mut()? {
            Window::Board { edit: edit @ Some(_), .. } if code == KeyCode::Escape => *edit = None,
            Window::Skins { confirm: confirm @ Some(_), .. } if code == KeyCode::Escape => *confirm = None,
            _ if code == KeyCode::Escape => self.close(),
            Window::Champions(view) if matches!(code, KeyCode::ArrowLeft | KeyCode::ArrowRight) => {
                view.step(if code == KeyCode::ArrowLeft { -1 } else { 1 });
            }
            Window::Renounce if enter => {
                self.close();
                return Some(Act::Renounce);
            }
            Window::Discord if enter => {
                self.close();
                return Some(Act::OpenDiscord);
            }
            Window::Prompt { prompt, input, busy, error } => {
                if enter {
                    return submit(*prompt, input, busy, error);
                } else if code == KeyCode::Backspace {
                    input.pop();
                } else {
                    for c in text.unwrap_or("").chars().filter(|&c| prompt.allows(c)) {
                        if input.chars().count() < prompt.max() {
                            input.push(c);
                        }
                    }
                }
            }
            Window::Board { edit: Some(edit), .. } => {
                if enter {
                    edit.push('\n');
                } else if code == KeyCode::Backspace {
                    edit.pop();
                } else {
                    edit.extend(text.unwrap_or("").chars().filter(|c| !c.is_control()));
                }
                // GuildBoardWindow's limit.
                while edit.chars().count() > 1024 {
                    edit.pop();
                }
            }
            _ => {}
        }
        None
    }

    /// The server's answer to a name or a guild: close on success, else show why.
    pub fn answer(&mut self, prompt: Prompt, success: bool, why: &str) {
        if let Some(Window::Prompt { prompt: p, busy, error, .. }) = &mut self.window {
            if *p == prompt {
                if success {
                    self.close();
                } else {
                    *busy = false;
                    *error = Some(if why.is_empty() { tr("That didn't work.").to_owned() } else { why.to_owned() });
                }
            }
        }
    }

    /// Draw the window, centred over the world.
    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, me: Option<&GameObj>, mouse: (f64, f64), now: i32) {
        self.buttons.clear();
        let Some(window) = &self.window else {
            self.rect = None;
            return;
        };
        let (w, h) = match window {
            Window::Skins { confirm: Some(_), .. } => (380.0, 290.0),
            Window::Skins { skins, .. } => (520.0, 120.0 + 112.0 * skins.len().div_ceil(SKIN_COLUMNS).max(1) as f32),
            Window::Prompt { .. } => (360.0, 230.0),
            Window::Renounce => (360.0, 180.0),
            Window::Discord => (400.0, 200.0),
            Window::Board { .. } => (440.0, 400.0),
            // The guild's summary, then as tall as the list (paged past MEMBER_ROWS).
            Window::Members { list, .. } => {
                let n = list.as_ref().map_or(0, |l| l.members.len());
                let rows = n.clamp(3, MEMBER_ROWS);
                (500.0, 104.0 + GUILD_HEAD + 30.0 * rows as f32 + if n > MEMBER_ROWS { 64.0 } else { 0.0 })
            }
            Window::Potions { .. } => (480.0, 112.0 + 38.0 * 8.0 + 56.0),
            // the tabs, the season's line, the best run's card, then a row for each of the rest
            // (room for three while loading; the Crucible's always its whole top 10)
            Window::Leaderboard { board, seasons, crucible, .. } => {
                let rest = if *crucible && board.as_ref().is_some_and(|b| !b.runs.is_empty()) {
                    LEADERBOARD_RUNS - 1
                } else {
                    board.as_ref().map_or(3, |b| b.runs.len().saturating_sub(1)).min(LEADERBOARD_RUNS - 1)
                };
                let season_line = if seasons.is_empty() { 0.0 } else { 26.0 };
                (560.0, 74.0 + 44.0 + season_line + 118.0 + 30.0 * rest as f32 + 10.0)
            }
            Window::Champions(_) => crate::champions::SIZE,
            // count cards, then the weekly leaders
            Window::Weekly { .. } => (600.0, 74.0 + 28.0 + ((WEEK_CARDS.len() + 2) / 3) as f32 * 72.0 + 10.0 + 116.0),
        };
        // Fitted to the view (on a phone, big enough to read and scrolled: `hud::page`).
        let (s, r) = lay.window(w, h, 0.94);
        self.rect = Some(r);
        theme::panel(ui.renderer, r, s);
        let font = |size: f32| (size * s).round().max(9.0);
        let title = match window {
            Window::Skins { .. } => tr("The Armoire").to_owned(),
            Window::Prompt { prompt: Prompt::Name, .. } => tr("Choose a name").to_owned(),
            Window::Prompt { prompt: Prompt::Guild, .. } => tr("Create a guild").to_owned(),
            Window::Renounce => tr("Leave the guild").to_owned(),
            Window::Discord => tr("Join our Discord").to_owned(),
            Window::Board { .. } => tr("Guild board").to_owned(),
            Window::Members { list, .. } => list.as_ref().map_or(tr("Guild members").to_owned(), |l| l.name.clone()),
            Window::Potions { .. } => tr("Potion storage").to_owned(),
            Window::Leaderboard { crucible: false, .. } => tr("Arena Leaderboard").to_owned(),
            Window::Leaderboard { crucible: true, .. } => tr("Crucible Leaderboard").to_owned(),
            Window::Champions(_) => tr("Hall of Champions").to_owned(),
            Window::Weekly { .. } => tr("This week in the realm").to_owned(),
        };
        let title_color = if matches!(window, Window::Champions(_) | Window::Weekly { .. }) { color::GOLD } else { color::TEXT };
        ui.label(&title, r[0] + 20.0 * s, r[1] + 16.0 * s, font(19.0), true, title_color);
        // The close button, top right.
        let cb = [r[0] + r[2] - 40.0 * s, r[1] + 12.0 * s, 28.0 * s, 28.0 * s];
        if inside(cb, mouse) {
            theme::fill(ui.renderer, cb, 6.0 * s, 0xFFFFFF, 0.1);
        }
        let xs = font(16.0);
        let xw = ui.measure("×", xs, true);
        ui.label("×", cb[0] + (cb[2] - xw) / 2.0, cb[1] + (cb[3] - xs * 1.22) / 2.0, xs, true, color::TEXT_DIM);
        self.buttons.push((Hit::Close, cb));
        let body = [r[0] + 20.0 * s, r[1] + 54.0 * s, r[2] - 40.0 * s, r[3] - 74.0 * s];

        let mut buttons = Vec::new();
        match window {
            Window::Skins { confirm: Some(k), .. } => {
                let gold = me.map_or(0, |m| int(m, CREDITS));
                if let Some(desc) = ui.data.objects.get(&k.skin) {
                    let (t1, t2) = me.map_or((0, 0), |m| (int(m, crate::hud::stat::TEX1), int(m, crate::hud::stat::TEX2)));
                    crate::screens::portrait(ui, desc, t1, t2, r[0] + r[2] / 2.0, body[1] + 40.0 * s, s);
                    let title = tf!("Buy {name} for {cost} gold?", name = desc.display_id.as_str(), cost = k.cost);
                    ui.label_fit(&title, body[0], body[1] + 92.0 * s, body[2], font(15.0), true, color::TEXT);
                }
                ui.label_fit(tr("Yours for good, on every character of this class."), body[0], body[1] + 118.0 * s, body[2], font(12.0), false, color::TEXT_DIM);
                let (line, c) = if gold < k.cost { (tr("Not enough gold").to_owned(), color::DANGER) } else { (tf!("You have {gold} gold.", gold), color::GOLD) };
                ui.label(&line, body[0], body[1] + 140.0 * s, font(12.0), true, c);
                if gold >= k.cost {
                    buttons.push((Hit::Submit, tr("Buy").to_owned(), Kind::Primary));
                }
                buttons.push((Hit::Back, tr("Back").to_owned(), Kind::Secondary));
            }
            Window::Skins { class, skins, confirm: None } => {
                let current = me.map_or(0, |m| int(m, crate::hud::stat::TEXTURE)) as u16;
                let gold = me.map_or(0, |m| int(m, CREDITS));
                ui.label(tr("Pick a look for this character."), body[0], body[1], font(12.0), false, color::TEXT_DIM);
                let cell = (body[2] / SKIN_COLUMNS as f32).floor();
                for (i, k) in skins.iter().enumerate() {
                    let (col, row) = ((i % SKIN_COLUMNS) as f32, (i / SKIN_COLUMNS) as f32);
                    let cr = [body[0] + col * cell + 3.0 * s, body[1] + 26.0 * s + row * 112.0 * s, cell - 6.0 * s, 104.0 * s];
                    let on = k.skin == current;
                    let usable = matches!(k.lock, SkinLock::Owned | SkinLock::ForSale);
                    let over = usable && !on && inside(cr, mouse);
                    let edge = if on { color::ACCENT } else if over { color::BORDER_HI } else { color::BORDER };
                    theme::frame(ui.renderer, cr, 7.0 * s, s.max(1.0), (edge, 1.0), ((color::SLOT_TOP, 1.0), (color::SLOT_BOTTOM, 1.0)));
                    let desc = ui.data.objects.get(if k.skin == 0 { class } else { &k.skin });
                    if let Some(desc) = desc {
                        let (t1, t2) = me.map_or((0, 0), |m| (int(m, crate::hud::stat::TEX1), int(m, crate::hud::stat::TEX2)));
                        crate::screens::portrait(ui, desc, t1, t2, cr[0] + cr[2] / 2.0, cr[1] + 38.0 * s, s);
                        if k.lock != SkinLock::Owned {
                            // not the account's yet: the portrait dimmed
                            theme::fill(ui.renderer, cr, 7.0 * s, 0x000000, if usable { 0.25 } else { 0.5 });
                        }
                        let name = if k.skin == 0 { tr("Classic").to_owned() } else { desc.display_id.clone() };
                        let ns = font(11.0);
                        let name = fit(ui, &name, ns, cr[2] - 8.0 * s);
                        let nw = ui.measure(&name, ns, true);
                        ui.label(&name, cr[0] + (cr[2] - nw) / 2.0, cr[1] + cr[3] - 34.0 * s, ns, true, if on { color::ACCENT_HI } else { color::TEXT });
                    }
                    // what it takes, under the name
                    let tag = match k.lock {
                        SkinLock::Owned => None,
                        SkinLock::ForSale if k.cost <= 0 => Some((tr("Free").to_owned(), color::GOLD)),
                        SkinLock::ForSale => Some((tf!("{price} gold", price = k.cost), if gold < k.cost { color::DANGER } else { color::GOLD })),
                        SkinLock::Level(level) => Some((tf!("Level {level}", level), color::TEXT_MUTED)),
                        SkinLock::Pass => Some((tr("Realm Pass").to_owned(), color::TEXT_MUTED)),
                    };
                    if let Some((tag, c)) = tag {
                        let ts = font(10.5);
                        let tag = fit(ui, &tag, ts, cr[2] - 8.0 * s);
                        let tw = ui.measure(&tag, ts, true);
                        ui.label(&tag, cr[0] + (cr[2] - tw) / 2.0, cr[1] + cr[3] - 19.0 * s, ts, true, c);
                    }
                    if usable && !on {
                        self.buttons.push((Hit::Skin(i), cr));
                    }
                }
            }
            Window::Prompt { prompt, input, error, busy } => {
                let hint = match prompt {
                    Prompt::Name => match me {
                        Some(m) if int(m, stat::NAME_CHOSEN) != 0 => tf!("Letters only, at most 10. Costs {price} fame.", price = crate::hud::group_digits(NAME_CHANGE_PRICE)),
                        _ => tr("Letters only, at most 10. Choose carefully!").to_owned(),
                    },
                    Prompt::Guild => match self.guild_price.unwrap_or(GUILD_PRICE) {
                        0 => tr("Letters and spaces, at most 20. Free during the guild event!").to_owned(),
                        _ => tf!("Letters and spaces, at most 20. Costs {price}.", price = guild_price_text(self.guild_price)),
                    },
                };
                ui.label(&hint, body[0], body[1], font(12.0), false, color::TEXT_DIM);
                let fr = [body[0], body[1] + 30.0 * s, body[2], 40.0 * s];
                ui.field_box(fr, true, s);
                crate::textedit::boxes::shown(fr, input, false, true);
                let fs = font(16.0);
                ui.label(input, fr[0] + 12.0 * s, fr[1] + (fr[3] - fs * 1.22) / 2.0, fs, false, color::TEXT);
                if (now / 500) % 2 == 0 && !busy {
                    let cx = fr[0] + 12.0 * s + ui.measure(input, fs, false) + s;
                    ui.rect(cx, fr[1] + 9.0 * s, (1.5 * s).max(1.0), fr[3] - 18.0 * s, color::ACCENT, 1.0);
                }
                if let Some(e) = error {
                    ui.label(e, body[0], fr[1] + fr[3] + 10.0 * s, font(12.0), true, color::DANGER);
                }
                let label = match (prompt, busy) {
                    (_, true) => tr("Wait…"),
                    (Prompt::Name, _) => tr("Choose"),
                    (Prompt::Guild, _) => tr("Create"),
                };
                buttons.push((Hit::Submit, label.to_owned(), Kind::Primary));
            }
            Window::Renounce => {
                let g = me.map_or("", guild).to_owned();
                ui.label(&tf!("Leave {guild}?", guild = g), body[0], body[1], font(15.0), true, color::TEXT);
                ui.label(tr("You'll need an invitation to come back."), body[0], body[1] + 26.0 * s, font(12.0), false, color::TEXT_DIM);
                buttons.push((Hit::Submit, tr("Renounce").to_owned(), Kind::Danger));
            }
            Window::Discord => {
                ui.label(crate::screens::DISCORD_INVITE, body[0], body[1], font(17.0), true, color::GOLD);
                let line = fit(ui, tr("Updates, server status, help and trading. Open it to join."), font(12.0), body[2]);
                ui.label(&line, body[0], body[1] + 30.0 * s, font(12.0), false, color::TEXT_DIM);
                buttons.push((Hit::Submit, tr("Open").to_owned(), Kind::Primary));
            }
            Window::Board { text, edit, error } => {
                let box_r = [body[0], body[1], body[2], body[3] - 50.0 * s];
                ui.field_box(box_r, edit.is_some(), s);
                let ts = font(13.0);
                let shown = edit.as_deref().or(text.as_deref());
                match shown {
                    None => ui.label(tr("Loading…"), box_r[0] + 12.0 * s, box_r[1] + 10.0 * s, ts, false, color::TEXT_MUTED),
                    Some(t) if t.trim().is_empty() && edit.is_none() => {
                        ui.label(tr("The board is empty."), box_r[0] + 12.0 * s, box_r[1] + 10.0 * s, ts, false, color::TEXT_MUTED)
                    }
                    Some(t) => {
                        let lines = wrap(ui, t, ts, box_r[2] - 24.0 * s);
                        let line_h = ts * 1.3;
                        let room = ((box_r[3] - 20.0 * s) / line_h).floor().max(1.0) as usize;
                        // While editing, keep the end (where typing goes) in sight.
                        let skip = if edit.is_some() { lines.len().saturating_sub(room) } else { 0 };
                        let mut y = box_r[1] + 10.0 * s;
                        for line in lines.iter().skip(skip).take(room) {
                            ui.label(line, box_r[0] + 12.0 * s, y, ts, false, color::TEXT);
                            y += line_h;
                        }
                        if let Some(e) = edit {
                            crate::textedit::boxes::shown(box_r, e, false, true);
                        }
                        if edit.is_some() && (now / 500) % 2 == 0 {
                            let last = lines.last().map_or("", String::as_str);
                            let cx = box_r[0] + 12.0 * s + ui.measure(last, ts, false) + s;
                            ui.rect(cx, y - line_h, (1.5 * s).max(1.0), ts * 1.15, color::ACCENT, 1.0);
                        }
                    }
                }
                if let Some(e) = error {
                    ui.label(e, body[0], body[1] + body[3] - 30.0 * s, font(12.0), true, color::DANGER);
                }
                // Officers and up may write on it.
                if me.is_some_and(|m| int(m, stat::GUILD_RANK) >= 20) && text.is_some() {
                    if edit.is_some() {
                        buttons.push((Hit::Submit, tr("Save").to_owned(), Kind::Primary));
                    } else {
                        buttons.push((Hit::Edit, tr("Edit").to_owned(), Kind::Secondary));
                    }
                }
            }
            Window::Members { list, page, error } => {
                let my_rank = me.map_or(0, |m| int(m, stat::GUILD_RANK));
                let my_name = me.and_then(|m| m.name()).unwrap_or("").to_owned();
                let ts = font(12.5);
                match list {
                    None => {
                        let t = error.as_deref().unwrap_or(tr("Loading…"));
                        ui.label(t, body[0], body[1], ts, false, if error.is_some() { color::DANGER } else { color::TEXT_MUTED });
                    }
                    Some(guild) => {
                        let members = &guild.members;
                        let small = font(10.5);
                        let top = body[1] + guild_head(ui, guild, body, s, font);
                        for (x, label) in [(0.0, tr("NAME")), (150.0, tr("RANK")), (230.0, tr("GAVE")), (300.0, tr("LIVING"))] {
                            ui.label(label, body[0] + x * s, top, small, true, color::TEXT_MUTED);
                        }
                        for (row, (i, m)) in members.iter().enumerate().skip(page * MEMBER_ROWS).take(MEMBER_ROWS).enumerate() {
                            let y = top + 20.0 * s + row as f32 * 30.0 * s;
                            let rr = [body[0] - 6.0 * s, y, body[2] + 12.0 * s, 28.0 * s];
                            if row % 2 == 0 {
                                theme::fill(ui.renderer, rr, 4.0 * s, 0xFFFFFF, 0.03);
                            }
                            let ty = y + (28.0 * s - ts * 1.22) / 2.0;
                            let me_row = m.name == my_name;
                            ui.label(&m.name, body[0], ty, ts, true, if me_row { color::ACCENT_HI } else { color::TEXT });
                            ui.label(rank_name(m.rank), body[0] + 150.0 * s, ty, ts, false, color::TEXT_DIM);
                            ui.label(&thousands(m.fame as i64), body[0] + 230.0 * s, ty, ts, false, color::TEXT_DIM);
                            let alive = if m.away { tr("away").to_owned() } else { m.alive.map_or("-".to_owned(), thousands) };
                            ui.label(&alive, body[0] + 300.0 * s, ty, ts, false, color::TEXT_DIM);
                            // Officers manage those below them (MemberListLine).
                            if my_rank >= 20 && m.rank < my_rank && !me_row {
                                let mut x = body[0] + body[2];
                                for (hit, label, kind, ok) in [
                                    (Hit::Remove(i), "×", Kind::Danger, true),
                                    (Hit::Demote(i), "-", Kind::Secondary, m.rank > 0),
                                    (Hit::Promote(i), "+", Kind::Secondary, m.rank + 10 < my_rank),
                                ] {
                                    x -= 30.0 * s;
                                    if ok {
                                        let br = [x, y + 2.0 * s, 26.0 * s, 24.0 * s];
                                        ui.button(br, label, kind, inside(br, mouse), s * 0.85);
                                        self.buttons.push((hit, br));
                                    }
                                }
                            }
                        }
                        let pages = members.len().div_ceil(MEMBER_ROWS).max(1);
                        if pages > 1 {
                            let t = tf!("Page {page} of {pages}", page = page + 1, pages);
                            ui.label(&t, body[0], body[1] + body[3] - 30.0 * s, font(12.0), false, color::TEXT_DIM);
                            buttons.push((Hit::Page(1), tr("Next").to_owned(), Kind::Secondary));
                            buttons.push((Hit::Page(-1), tr("Back").to_owned(), Kind::Secondary));
                        }
                        if let Some(e) = error {
                            ui.label(e, body[0], body[1] + body[3] - 30.0 * s, font(12.0), true, color::DANGER);
                        }
                    }
                }
            }
            Window::Potions { counts, error } => {
                let ts = font(12.5);
                match counts {
                    None => {
                        let t = error.as_deref().unwrap_or(tr("Loading…"));
                        ui.label(t, body[0], body[1], ts, false, if error.is_some() { color::DANGER } else { color::TEXT_MUTED });
                    }
                    Some((counts, capacity)) => {
                        ui.label(&tf!("Holds {capacity} of each", capacity), body[0], body[1], font(12.0), false, color::TEXT_DIM);
                        for (k, (name, potion, _, c)) in POTIONS.iter().enumerate() {
                            let y = body[1] + 24.0 * s + k as f32 * 38.0 * s;
                            let count = counts.get(k).copied().unwrap_or(0);
                            let icon = [body[0], y, 34.0 * s, 34.0 * s];
                            ui.slot_box(icon, None, false, s);
                            ui.item_icon(*potion, 80, icon[0] + icon[2] / 2.0, icon[1] + icon[3] / 2.0, s * 0.8);
                            ui.label(tr(name), body[0] + 42.0 * s, y + 1.0 * s, ts, true, color::TEXT);
                            // How full, as a bar.
                            let bar = [body[0] + 42.0 * s, y + 21.0 * s, 110.0 * s, 8.0 * s];
                            theme::fill(ui.renderer, bar, 4.0 * s, color::TRACK, 1.0);
                            let f = (count as f32 / (*capacity).max(1) as f32).clamp(0.0, 1.0);
                            if f > 0.0 {
                                theme::fill(ui.renderer, [bar[0], bar[1], (bar[2] * f).max(bar[3]), bar[3]], 4.0 * s, *c, 1.0);
                            }
                            let n = format!("{count}/{capacity}");
                            let small = font(11.0);
                            ui.label(&n, bar[0] + bar[2] + 8.0 * s, y + 16.0 * s, small, true, color::TEXT_DIM);
                            let mut x = body[0] + body[2];
                            for (action, label) in [(3u8, tr("Max")), (2, tr("Drink")), (1, tr("Take")), (0, tr("Store"))] {
                                let bw = 50.0 * s;
                                x -= bw + 4.0 * s;
                                let br = [x, y + 3.0 * s, bw, 28.0 * s];
                                let kind = if action == 0 { Kind::Primary } else { Kind::Secondary };
                                ui.button(br, label, kind, inside(br, mouse), s * 0.8);
                                self.buttons.push((Hit::Storage(k as u8, action), br));
                            }
                        }
                        buttons.push((Hit::Storage(0, 4), tf!("Upgrade  ·  {price} fame", price = crate::hud::group_digits(STORAGE_UPGRADE_PRICE)), Kind::Secondary));
                        if let Some(e) = error {
                            ui.label(e, body[0], body[1] + body[3] - 30.0 * s, font(12.0), true, color::DANGER);
                        }
                    }
                }
            }
            Window::Leaderboard { solo, season, board, seasons, error, crucible } => {
                let ts = font(12.5);
                // the seasons' tabs on the left (when the server has seasons), the Solo and Group
                // tabs on the right, then the season's line and the runs under them
                let cs = font(13.0);
                let current = board.as_ref().map_or(0, |b| b.current).max(seasons.last().map_or(0, |l| l.number));
                let at = season.or(board.as_ref().map(|b| b.season).filter(|&n| n > 0)).unwrap_or(current);
                let mut tx = body[0];
                for se in seasons.iter() {
                    let label = tf!("Season {n}", n = se.number);
                    let cr = [tx, body[1], ui.measure(&label, cs, true) + 36.0 * s, 30.0 * s];
                    crate::champions::chip(ui, cr, &label, at == se.number, inside(cr, mouse), cs, None, s);
                    self.buttons.push((Hit::Season(se.number), cr));
                    tx += cr[2] + 6.0 * s;
                }
                let mut tx = body[0] + body[2];
                for (on, label) in [(false, tr("Group")), (true, tr("Solo"))] {
                    let w = ui.measure(label, cs, true) + 36.0 * s;
                    tx -= w;
                    let cr = [tx, body[1], w, 30.0 * s];
                    crate::champions::chip(ui, cr, label, *solo == on, inside(cr, mouse), cs, None, s);
                    self.buttons.push((Hit::Solo(on), cr));
                    tx -= 6.0 * s;
                }
                let mut body = [body[0], body[1] + 44.0 * s, body[2], body[3] - 44.0 * s];
                if let Some(se) = seasons.iter().find(|se| se.number == at) {
                    draw_season_line(ui, se, se.number == current, body, s);
                    body = [body[0], body[1] + 26.0 * s, body[2], body[3] - 26.0 * s];
                }
                let past = at > 0 && at < current;
                match board {
                    None => {
                        let t = error.as_deref().unwrap_or(tr("Loading…"));
                        ui.label(t, body[0], body[1], ts, false, if error.is_some() { color::DANGER } else { color::TEXT_MUTED });
                    }
                    Some(b) if b.runs.is_empty() => {
                        let t = match (past, *solo) {
                            _ if *crucible && *solo => tr("No solo climbs yet. Climb the Crucible (/crucible) alone and live to get on the board."),
                            _ if *crucible => tr("No group climbs yet. Climb the Crucible (/crucible) with others and live to get on the board."),
                            (true, true) => tr("No solo runs were made that season."),
                            (true, false) => tr("No group runs were made that season."),
                            (false, true) => tr("No solo runs yet. Survive waves in the Arena (/arena) alone to get on the board."),
                            (false, false) => tr("No group runs yet. Survive waves in the Arena (/arena) with others to get on the board."),
                        };
                        let lines = wrap(ui, t, ts, body[2]);
                        for (i, line) in lines.iter().enumerate() {
                            ui.label(line, body[0], body[1] + i as f32 * ts * 1.3, ts, false, color::TEXT_MUTED);
                        }
                    }
                    Some(b) => draw_runs(ui, &b.runs, body, s, me.and_then(|m| m.name()).unwrap_or(""), crucible.then_some(b.floors)),
                }
            }
            Window::Champions(view) => {
                let name = me.and_then(|m| m.name()).unwrap_or("");
                let guild = me.and_then(|m| m.stat_str(stat::GUILD_NAME)).unwrap_or("");
                for (i, tr) in crate::champions::draw(ui, view, r, s, name, guild, mouse, now) {
                    self.buttons.push((Hit::Tab(i), tr));
                }
            }
            Window::Weekly { stats, error } => match stats {
                None => {
                    let t = error.as_deref().unwrap_or(tr("Loading…"));
                    ui.label(t, body[0], body[1], font(12.5), false, if error.is_some() { color::DANGER } else { color::TEXT_MUTED });
                }
                Some(w) => draw_week(ui, w, body, s),
            },
        }
        // The window's own buttons, right-aligned along the bottom.
        let mut x = r[0] + r[2] - 20.0 * s;
        for (hit, label, kind) in buttons {
            let bw = (ui.measure(&label, (15.0 * s).round().max(10.0), true) + 40.0 * s).max(110.0 * s);
            x -= bw;
            let br = [x, r[1] + r[3] - 56.0 * s, bw, 38.0 * s];
            ui.button(br, &label, kind, inside(br, mouse), s);
            self.buttons.push((hit, br));
            x -= 10.0 * s;
        }
    }
}

/// The Herald's counts (`DbWeeklyStats`, in its order): the id, the card's icon, its label.
const WEEK_CARDS: [(&str, u32, &str); 18] = [
    ("dungeons", crate::hud::ui_icon::DUNGEON, mark("Dungeons cleared")),
    ("chainsCompleted", crate::hud::ui_icon::CROWN, mark("Oryx chains completed")),
    ("chainsFailed", crate::hud::ui_icon::CROWN_BROKEN, mark("Oryx chains failed")),
    ("deaths", crate::hud::ui_icon::GRAVE, mark("Heroes fallen")),
    ("kills", crate::hud::ui_icon::SWORDS, mark("Monsters slain")),
    ("events", crate::hud::ui_icon::BANNER, mark("Realm events defeated")),
    ("realmsClosed", crate::hud::ui_icon::TOWER, mark("Realms conquered")),
    ("potions", crate::hud::ui_icon::POTION, mark("Potions drunk")),
    ("forged", crate::hud::ui_icon::ANVIL, mark("Items forged")),
    ("activePlayers", crate::hud::ui_icon::NEXUS, mark("Unique players")),
    ("fameEarned", crate::hud::ui_icon::CROWN, mark("Fame earned")),
    ("fameSpent", crate::hud::ui_icon::CROWN_BROKEN, mark("Fame spent")),
    ("charactersCreated", crate::hud::ui_icon::NEXUS, mark("Characters created")),
    ("charactersLevel20", crate::hud::ui_icon::CROWN, mark("Characters reached level 20")),
    ("petsGrown", crate::hud::ui_icon::NEXUS, mark("Pets grown")),
    ("petLevels", crate::hud::ui_icon::CROWN, mark("Pet levels gained")),
    ("petFoodXp", crate::hud::ui_icon::POTION, mark("Pet food XP fed")),
    ("petFoodFameSpent", crate::hud::ui_icon::POTION, mark("Fame spent on pet food")),
];

/// The server's week in `body`: when it starts afresh, a card for each count (its icon, the
/// number large, what it counts), then the most-slain monsters and most-cleared dungeons.
fn draw_week(ui: &mut Ui, w: &bsk_net::account::WeeklyStats, body: [f32; 4], s: f32) {
    const GOLD: u32 = 0xFFD24A;
    let font = |size: f32| (size * s).round().max(9.0);
    // the reset, by the hourglass
    let left = (w.reset - w.now).max(0);
    let when = if left >= 86_400 { tf!("{d}d {h}h", d = left / 86_400, h = left % 86_400 / 3600) } else { tf!("{h}h {m}m", h = left / 3600, m = left % 3600 / 60) };
    let line = tf!("Everyone's deeds together, since Monday. A new week begins in {when}.", when);
    crate::hud::ui_icon(ui, crate::hud::ui_icon::HOURGLASS, body[0] + 9.0 * s, body[1] + 9.0 * s, 18.0 * s);
    ui.label(&line, body[0] + 24.0 * s, body[1] + 1.0 * s, font(12.0), false, color::TEXT_DIM);
    let top = body[1] + 28.0 * s;
    let gap = 8.0 * s;
    let cw = (body[2] - 2.0 * gap) / 3.0;
    let ch = 64.0 * s;
    let rows = (WEEK_CARDS.len() + 2) / 3;
    for (i, (id, icon, label)) in WEEK_CARDS.iter().enumerate() {
        let cr = [body[0] + (i % 3) as f32 * (cw + gap), top + (i / 3) as f32 * (ch + gap), cw, ch];
        theme::frame(ui.renderer, cr, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::SLOT_TOP, 1.0), (color::SLOT_BOTTOM, 1.0)));
        crate::hud::ui_icon(ui, *icon, cr[0] + 24.0 * s, cr[1] + 24.0 * s, 27.0 * s);
        let value = crate::hud::group_digits(w.get(id).clamp(0, i32::MAX as i64) as i32);
        let vs = font(20.0);
        ui.label(&value, cr[0] + 46.0 * s, cr[1] + 8.0 * s, vs, true, color::TEXT);
        let ls = font(10.0);
        ui.label_fit(tr(label), cr[0] + 10.0 * s, cr[1] + ch - ls * 1.22 - 7.0 * s, cw - 20.0 * s, ls, true, color::TEXT_MUTED);
    }
    let ranks_y = top + rows as f32 * (ch + gap) + 14.0 * s;
    let rank_gap = 8.0 * s;
    let rank_width = (body[2] - rank_gap) / 2.0;
    let monsters = [body[0], ranks_y, rank_width, 116.0 * s];
    let dungeons = [body[0] + rank_width + rank_gap, ranks_y, rank_width, 116.0 * s];
    theme::frame(ui.renderer, monsters, 8.0 * s, s.max(1.0), (GOLD, 0.9), ((color::SLOT_TOP, 1.0), (color::SLOT_BOTTOM, 1.0)));
    theme::frame(ui.renderer, dungeons, 8.0 * s, s.max(1.0), (color::BORDER, 1.0), ((color::SLOT_TOP, 1.0), (color::SLOT_BOTTOM, 1.0)));
    crate::hud::ui_icon(ui, crate::hud::ui_icon::SKULL, monsters[0] + 18.0 * s, monsters[1] + 17.0 * s, 18.0 * s);
    ui.label(tr("Most slain"), monsters[0] + 32.0 * s, monsters[1] + 9.0 * s, font(12.0), true, GOLD);
    crate::hud::ui_icon(ui, crate::hud::ui_icon::DUNGEON, dungeons[0] + 18.0 * s, dungeons[1] + 17.0 * s, 18.0 * s);
    ui.label(tr("Top dungeons"), dungeons[0] + 32.0 * s, dungeons[1] + 9.0 * s, font(12.0), true, color::TEXT);
    let name = |t: u16| ui.data.objects.get(&t).map_or_else(|| tr("Unknown").to_owned(), |d| d.display_id.clone());
    if w.killed.is_empty() {
        ui.label(tr("Nothing slain yet this week."), monsters[0] + 12.0 * s, monsters[1] + 47.0 * s, font(11.0), false, color::TEXT_MUTED);
    } else {
        for (i, &(t, n)) in w.killed.iter().take(5).enumerate() {
            let y = monsters[1] + (29.0 + i as f32 * 16.0) * s;
            crate::hud::object_icon(ui, t, monsters[0] + 16.0 * s, y + 6.0 * s, 14.0 * s);
            let text = name(t);
            ui.label_fit(&text, monsters[0] + 29.0 * s, y, rank_width - 113.0 * s, font(10.0), false, color::TEXT_DIM);
            let count = tn!(n, "{n} slain|{n} slain", n = crate::hud::group_digits(n.clamp(0, i32::MAX as i64) as i32));
            ui.label_fit(&count, monsters[0] + rank_width - 82.0 * s, y, 76.0 * s, font(9.5), true, GOLD);
        }
    }
    if w.dungeons.is_empty() {
        ui.label(tr("No dungeons cleared this week."), dungeons[0] + 12.0 * s, dungeons[1] + 47.0 * s, font(11.0), false, color::TEXT_MUTED);
    } else {
        for (i, (dungeon, clears)) in w.dungeons.iter().take(5).enumerate() {
            let y = dungeons[1] + (29.0 + i as f32 * 16.0) * s;
            ui.label_fit(dungeon, dungeons[0] + 12.0 * s, y, rank_width - 72.0 * s, font(10.0), false, color::TEXT_DIM);
            let count = crate::hud::group_digits((*clears).clamp(0, i32::MAX as i64) as i32);
            ui.label(&count, dungeons[0] + rank_width - 47.0 * s, y, font(10.0), true, GOLD);
        }
    }
}

/// Send what the prompt holds, once: it waits for the server's answer.
fn submit(prompt: Prompt, input: &str, busy: &mut bool, error: &mut Option<String>) -> Option<Act> {
    let name = input.trim().to_owned();
    if name.is_empty() || *busy {
        return None;
    }
    (*busy, *error) = (true, None);
    Some(if prompt == Prompt::Name { Act::ChooseName(name) } else { Act::CreateGuild(name) })
}

/// A unix time in ms as a date, "2026-11-21" (the same in every language).
pub fn date_of(ms: i64) -> String {
    // days since 1970-01-01 to a civil date (Howard Hinnant's algorithm)
    let z = ms.div_euclid(86_400_000) + 719_468;
    let era = z.div_euclid(146_097);
    let doe = z - era * 146_097;
    let yoe = (doe - doe / 1460 + doe / 36_524 - doe / 146_096) / 365;
    let doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
    let mp = (5 * doy + 2) / 153;
    let d = doy - (153 * mp + 2) / 5 + 1;
    let m = if mp < 10 { mp + 3 } else { mp - 9 };
    let y = yoe + era * 400 + if m <= 2 { 1 } else { 0 };
    format!("{y}-{m:02}-{d:02}")
}

/// The season's line under the tabs: its name, and when it began or that it's over and kept as
/// it ended.
fn draw_season_line(ui: &mut Ui, se: &ArenaSeason, live: bool, body: [f32; 4], s: f32) {
    let font = |size: f32| (size * s).round().max(9.0);
    let ns = font(13.0);
    let name = if se.name.is_empty() { tf!("Season {n}", n = se.number) } else { se.name.clone() };
    ui.label(&name, body[0], body[1], ns, true, if live { color::GOLD } else { color::TEXT });
    let x = body[0] + ui.measure(&name, ns, true) + 10.0 * s;
    let detail = match (live, se.start > 0, se.end > 0) {
        (true, true, _) => tf!("Being played  ·  since {date}", date = date_of(se.start)),
        (true, false, _) => tr("Being played").to_owned(),
        (false, _, true) => tf!("Over  ·  ended {date}, kept as it finished", date = date_of(se.end)),
        (false, _, false) => tr("Over, kept as it finished").to_owned(),
    };
    let ds = font(11.5);
    let detail = fit(ui, &detail, ds, body[0] + body[2] - x);
    ui.label(&detail, x, body[1] + (ns - ds) * 0.7, ds, false, if live { color::GOOD } else { color::TEXT_MUTED });
}

/// What a run reached: "Wave 31", or for the Crucible's climbs (`crucible`, its floors) "Floor 3"
/// or "Conquered".
pub fn run_reached(wave: i32, crucible: Option<i32>) -> String {
    match crucible {
        Some(floors) if wave >= floors => tr("Conquered").to_owned(),
        Some(_) => tf!("Floor {floor}", floor = wave),
        None => tf!("Wave {wave}", wave),
    }
}

/// `run_reached` for a best run, shown on its own: the Crucible's with how many floors there are,
/// "Floor 5 of 10".
pub fn best_reached(wave: i32, crucible: Option<i32>) -> String {
    match crucible {
        Some(floors) if wave < floors => tf!("Floor {floor} of {floors}", floor = wave, floors),
        _ => run_reached(wave, crucible),
    }
}

/// The leaderboard's runs in `body`: the best one in a gold-edged card (its wave, time, arena
/// and everyone who took part; from Season 2 the Empowered bosses it slew and the round it ended
/// in), then the rest a row each. The viewer's own name stands out. With `crucible` (its
/// floors), the Crucible's climbs: the floors each cleared, its time and who saw it through.
fn draw_runs(ui: &mut Ui, runs: &[ArenaRun], body: [f32; 4], s: f32, me: &str, crucible: Option<i32>) {
    const GOLD: u32 = 0xFFD24A;
    const EMPOWERED: u32 = 0xFF4FD8;
    let font = |size: f32| (size * s).round().max(9.0);
    let names = |r: &ArenaRun| if r.players.is_empty() { tr("Unknown").to_owned() } else { r.players.join(", ") };
    let mine = |r: &ArenaRun| r.players.iter().any(|p| p == me);

    // the best run
    let best = &runs[0];
    let card = [body[0], body[1], body[2], 108.0 * s];
    theme::frame(ui.renderer, card, 8.0 * s, s.max(1.0), (GOLD, 0.9), ((color::SLOT_TOP, 1.0), (color::SLOT_BOTTOM, 1.0)));
    let (x, mut y) = (card[0] + 16.0 * s, card[1] + 12.0 * s);
    let big = font(22.0);
    ui.label("#1", x, y, big, true, GOLD);
    let wave = best_reached(best.wave, crucible);
    let wx = x + ui.measure("#1", big, true) + 14.0 * s;
    ui.label(&wave, wx, y, big, true, color::TEXT);
    let tx = wx + ui.measure(&wave, big, true) + 14.0 * s;
    let small = font(13.0);
    let detail = if best.arena.is_empty() { run_time(best.seconds) } else { format!("{}  ·  {}", run_time(best.seconds), best.arena) };
    ui.label(&detail, tx, y + (big - small) * 0.8, small, false, color::TEXT_DIM);
    if best.empowered > 0 {
        // the Empowered bosses it slew, at the card's top right
        let es = font(13.0);
        let t = tn!(best.empowered, "{n} Empowered slain|{n} Empowered slain", n = best.empowered);
        let tw = ui.measure(&t, es, true);
        let ex = card[0] + card[2] - 16.0 * s - tw;
        crate::hud::ui_icon(ui, crate::hud::ui_icon::SKULL, ex - 12.0 * s, y + big * 0.6, 16.0 * s);
        ui.label(&t, ex, y + (big - es) * 0.8, es, true, EMPOWERED);
    }
    y += big * 1.35;
    let caption = if crucible.is_some() {
        tr("Time to the last floor cleared, and the players who lived to see it").to_owned()
    } else if best.fell.is_empty() {
        tr("Time taken and the players who took part").to_owned()
    } else {
        tf!("Fell at {round}", round = best.fell)
    };
    let caption = fit(ui, &caption, font(10.5), card[2] - 32.0 * s);
    ui.label(&caption, x, y, font(10.5), true, if best.fell.is_empty() { color::TEXT_MUTED } else { color::TEXT_DIM });
    y += font(10.5) * 1.5;
    let ps = font(12.5);
    let lines = wrap(ui, &names(best), ps, card[2] - 32.0 * s);
    let shown = lines.len().min(2);
    for (i, line) in lines.iter().take(shown).enumerate() {
        let line = if i + 1 == shown && lines.len() > shown { fit(ui, &format!("{line} …"), ps, card[2] - 32.0 * s) } else { line.clone() };
        ui.label(&line, x, y, ps, false, if mine(best) { color::ACCENT_HI } else { color::TEXT });
        y += ps * 1.3;
    }

    // the rest
    let ts = font(12.5);
    let top = card[1] + card[3] + 10.0 * s;
    for (i, r) in runs.iter().enumerate().skip(1).take(LEADERBOARD_RUNS - 1) {
        let ry = top + (i - 1) as f32 * 30.0 * s;
        let rr = [body[0] - 6.0 * s, ry, body[2] + 12.0 * s, 28.0 * s];
        if i % 2 == 1 {
            theme::fill(ui.renderer, rr, 4.0 * s, 0xFFFFFF, 0.03);
        }
        let ty = ry + (28.0 * s - ts * 1.22) / 2.0;
        let c = if mine(r) { color::ACCENT_HI } else { color::TEXT };
        ui.label(&format!("#{}", i + 1), body[0], ty, ts, true, color::TEXT_DIM);
        ui.label(&run_reached(r.wave, crucible), body[0] + 40.0 * s, ty, ts, true, c);
        ui.label(&run_time(r.seconds), body[0] + 122.0 * s, ty, ts, false, color::TEXT_DIM);
        let mut px = body[0] + 190.0 * s;
        if r.empowered > 0 {
            // a skull and how many Empowered bosses it slew
            crate::hud::ui_icon(ui, crate::hud::ui_icon::SKULL, px + 7.0 * s, ry + 14.0 * s, 14.0 * s);
            ui.label(&r.empowered.to_string(), px + 16.0 * s, ty, ts, true, EMPOWERED);
            px += 40.0 * s;
        }
        let who = fit(ui, &names(r), ts, body[0] + body[2] - px);
        ui.label(&who, px, ty, ts, false, c);
    }
    // the Crucible's places no climb holds yet, down to #10
    if crucible.is_some() {
        for i in runs.len().max(1)..LEADERBOARD_RUNS {
            let ry = top + (i - 1) as f32 * 30.0 * s;
            if i % 2 == 1 {
                theme::fill(ui.renderer, [body[0] - 6.0 * s, ry, body[2] + 12.0 * s, 28.0 * s], 4.0 * s, 0xFFFFFF, 0.03);
            }
            let ty = ry + (28.0 * s - ts * 1.22) / 2.0;
            ui.label(&format!("#{}", i + 1), body[0], ty, ts, true, color::TEXT_MUTED);
            ui.label("—", body[0] + 40.0 * s, ty, ts, false, color::TEXT_MUTED);
        }
    }
}

/// Cut a line to fit `width`, with an ellipsis.
pub(crate) fn fit(ui: &mut Ui, text: &str, size: f32, width: f32) -> String {
    if ui.measure(text, size, true) <= width {
        return text.to_owned();
    }
    let mut t: String = text.to_owned();
    while !t.is_empty() && ui.measure(&format!("{t}…"), size, true) > width {
        t.pop();
    }
    format!("{t}…")
}

/// Lines of `text` that fit `width`: its own line breaks, then breaks between words.
pub fn wrap(ui: &mut Ui, text: &str, size: f32, width: f32) -> Vec<String> {
    let mut out = Vec::new();
    for para in text.split('\n') {
        let mut line = String::new();
        for (gap, word) in crate::text::words(para) {
            let candidate = if line.is_empty() { word.to_owned() } else { format!("{line}{gap}{word}") };
            if !line.is_empty() && ui.measure(&candidate, size, false) > width {
                out.push(std::mem::take(&mut line));
                line = word.to_owned();
            } else {
                line = candidate;
            }
        }
        out.push(line);
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn guilds_show_the_registers_price() {
        assert_eq!(guild_price_text(None), "1,000 fame");
        assert_eq!(guild_price_text(Some(1000)), "1,000 fame");
        assert_eq!(guild_price_text(Some(0)), "free");
    }

    #[test]
    fn prompts_filter_text() {
        let mut npcs = Npcs::default();
        npcs.open(Window::Prompt { prompt: Prompt::Name, input: String::new(), error: None, busy: false });
        npcs.key(KeyCode::KeyA, Some("Ab c1defghijklm"));
        let Some(Window::Prompt { input, .. }) = &npcs.window else { panic!() };
        assert_eq!(input, "Abcdefghij");
        assert_eq!(npcs.key(KeyCode::Enter, None), Some(Act::ChooseName("Abcdefghij".into())));
        // Waiting for the answer: Enter again does nothing; a failure shows why.
        assert_eq!(npcs.key(KeyCode::Enter, None), None);
        npcs.answer(Prompt::Name, false, "Duplicated name");
        let Some(Window::Prompt { error, busy, .. }) = &npcs.window else { panic!() };
        assert_eq!((error.as_deref(), *busy), (Some("Duplicated name"), false));
        npcs.answer(Prompt::Name, true, "");
        assert!(npcs.window.is_none());

        npcs.open(Window::Prompt { prompt: Prompt::Guild, input: String::new(), error: None, busy: false });
        npcs.key(KeyCode::KeyA, Some("The Order!"));
        assert_eq!(npcs.key(KeyCode::Enter, None), Some(Act::CreateGuild("The Order".into())));
    }

    #[test]
    fn the_armoire_asks_before_buying() {
        let skin = |skin, lock| ArmoireSkin { skin, lock, cost: 200 };
        let free = ArmoireSkin { skin: 5, lock: SkinLock::ForSale, cost: 0 };
        let skins = vec![skin(0, SkinLock::Owned), skin(1, SkinLock::Owned), skin(2, SkinLock::ForSale), skin(3, SkinLock::Level(20)), skin(4, SkinLock::Pass), free];
        let mut npcs = Npcs::default();
        npcs.open(Window::Skins { class: 0x30e, skins, confirm: None });
        // buttons as drawn: one per tile
        let tile = |i: usize| [i as f32 * 100.0, 0.0, 90.0, 90.0];
        npcs.buttons = (0..6).map(|i| (Hit::Skin(i), tile(i))).collect();
        let at = |i: usize| (i as f64 * 100.0 + 10.0, 10.0);
        // an owned skin goes on; a free one is taken at once; one for sale asks first; locked
        // ones do nothing
        assert_eq!(npcs.click(at(1), None), Some(Act::Reskin(1)));
        assert_eq!(npcs.click(at(5), None), Some(Act::BuySkin(5)));
        assert_eq!(npcs.click(at(3), None), None);
        assert_eq!(npcs.click(at(4), None), None);
        assert_eq!(npcs.click(at(2), None), None);
        let Some(Window::Skins { confirm, .. }) = &npcs.window else { panic!() };
        assert_eq!(confirm.map(|k| k.skin), Some(2));
        // Escape goes back to the shelves, not out of the window
        npcs.key(KeyCode::Escape, None);
        let Some(Window::Skins { confirm, .. }) = &npcs.window else { panic!() };
        assert!(confirm.is_none());
        // asked again, Buy buys it
        npcs.click(at(2), None);
        npcs.buttons = vec![(Hit::Submit, [0.0, 200.0, 90.0, 30.0])];
        assert_eq!(npcs.click((10.0, 210.0), None), Some(Act::BuySkin(2)));
        // the purchase outlives the window
        npcs.buying = Some(2);
        npcs.close();
        assert_eq!(npcs.buying, Some(2));
    }

    #[test]
    fn ranks_and_classes() {
        assert_eq!(rank_name(0), "Initiate");
        assert_eq!(rank_name(20), "Officer");
        assert_eq!(rank_name(40), "Founder");
        assert_eq!(
            (0..=40).step_by(10).map(rank_icon).collect::<Vec<_>>(),
            [20, 19, 18, 17, 16]
        );
        assert_eq!(NpcKind::of_class("ReskinVendor"), Some(NpcKind::Reskin));
        assert_eq!(NpcKind::of_class("Forge"), Some(NpcKind::Forge));
        assert_eq!(NpcKind::of_class("Enchanter"), Some(NpcKind::Enchanter));
        assert_eq!(NpcKind::of_class("QuestMaster"), Some(NpcKind::QuestMaster));
        assert_eq!(NpcKind::of_class("Chronicler"), Some(NpcKind::Chronicler));
        assert_eq!(NpcKind::of_class("ChampionsBoard"), Some(NpcKind::ChampionsBoard));
        assert_eq!(NpcKind::of_class("ChampionStatue"), Some(NpcKind::ChampionStatue));
        assert_eq!(NpcKind::of_class("SkillTree"), None);
    }
}
