//! The screens outside the game (the AIR client's `TitleView`/`AccountScreen`,
//! `CharacterSelectionAndNewsScreen`, `NewCharacterScreen`): sign in or register, then pick,
//! make or delete a character and choose a server. They're drawn over the night sky (`sky.rs`) in the
//! shared theme, scaled to the window and laid out from its shape each frame. Also the small
//! menu Escape opens in the game.

use crate::hud::Ui;
use crate::i18n::{mark, tf, tn, tr};
use crate::redraw::Dye;
use crate::sky;
use crate::stars;
use crate::textedit::LineEdit;
use crate::theme::{self, color, Kind};
use bsk_data::{ObjectClass, ObjectDesc, TextureRef};
use bsk_net::account::{CharList, CharSummary, FameSummary, Legend, RecentDeath, SavedDeath};
use bsk_render::{Quad, Tint};
use winit::keyboard::KeyCode;

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Screen {
    /// The main menu: Play, sign in or register, options, the changelog, quit.
    Home,
    Login,
    Register,
    /// Waiting on the account server.
    Busy,
    Chars,
    NewChar,
    /// A class's page: its skins, then Create.
    Class(u16),
    Legends,
    /// The account's dead characters (`Graveyard`).
    Graveyard,
    /// Account settings: change the password.
    Account,
    /// Linking the account to a Discord account: the code for the Discord bot, or the link made.
    Discord,
    /// How a dead character's fame was counted.
    Death,
    /// The death spin, before the fame summary: the loot reel and what it landed on.
    Spin,
    /// The world servers to play on (`ServersScreen`).
    Servers,
    /// The Sprite Editor (`sprite_editor.rs`, which the app draws and feeds over the sky).
    Sprites,
    /// A death's replay (`replay.rs`, which the app draws and feeds), from its summary.
    Replay,
}

/// The replay of the death the summary shows (`replay.rs`): asked for with the summary.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ReplayState {
    #[default]
    None,
    Loading,
    Ready,
    /// None was kept (an older death, or one past its time), or it couldn't be read.
    Missing,
}

/// The text fields, by index.
pub const EMAIL: usize = 0;
pub const PASSWORD: usize = 1;
pub const NAME: usize = 2;
pub const CONFIRM: usize = 3;
pub const NEW_PASSWORD: usize = 4;
pub const NEW_CONFIRM: usize = 5;
/// The character list's search.
pub const SEARCH: usize = 6;

/// Which characters the list shows: all, only those at their class's maximum in all 8 stats, or
/// only those that aren't.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum CharFilter {
    #[default]
    All,
    Maxed,
    NotMaxed,
    /// Hard Mode characters only.
    Hard,
}

/// The order of the character list.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum CharSort {
    /// The last played first (the server's `<LastSeen>`), the newest first among the unplayed.
    #[default]
    Recent,
    /// The most fame first.
    Fame,
    /// The most stats at their maximum first, then the most fame.
    Maxed,
    /// The classes in their order, then the most fame.
    Class,
    /// The newest character first.
    Newest,
}

impl CharSort {
    pub const ALL: [CharSort; 5] = [CharSort::Recent, CharSort::Fame, CharSort::Maxed, CharSort::Class, CharSort::Newest];

    fn label(self) -> &'static str {
        match self {
            CharSort::Recent => tr("Recently played"),
            CharSort::Fame => tr("Most fame"),
            CharSort::Maxed => tr("Most stats maxed"),
            CharSort::Class => tr("Class"),
            CharSort::Newest => tr("chars::Newest"),
        }
    }
}

/// How many of a character's 8 stats are at its class's maximum (or past it), from the list's
/// `stats`; None when the server didn't send them (all 0).
pub fn maxed_stats(data: &bsk_data::GameData, c: &CharSummary) -> Option<usize> {
    if c.stats.iter().all(|&v| v == 0) {
        return None;
    }
    let class = data.objects.get(&c.object_type)?;
    let max_of = |tag: &str| class.xml.child(tag).and_then(|e| e.attr("max")).and_then(|m| m.parse::<i32>().ok());
    Some(bsk_net::account::STAT_TAGS.iter().zip(c.stats).filter(|(tag, v)| max_of(tag).is_some_and(|m| *v >= m)).count())
}

/// Whether a search matches a character: its class's name or its skin's, any part of it, in any
/// case. An empty search matches every one.
pub fn search_matches(data: &bsk_data::GameData, c: &CharSummary, search: &str) -> bool {
    let search = search.trim().to_lowercase();
    if search.is_empty() {
        return true;
    }
    let name_of = |t: u16| data.objects.get(&t).map(|d| d.display_id.to_lowercase());
    name_of(c.object_type).is_some_and(|n| n.contains(&search)) || (c.skin != 0 && name_of(c.skin as u16).is_some_and(|n| n.contains(&search)))
}

/// The characters the list shows, in its order: those the search and the filter let through.
pub fn shown_chars<'a>(data: &bsk_data::GameData, chars: &'a [CharSummary], search: &str, filter: CharFilter, sort: CharSort) -> Vec<&'a CharSummary> {
    let maxed = |c: &CharSummary| maxed_stats(data, c).unwrap_or(0);
    let mut out: Vec<&CharSummary> = chars
        .iter()
        .filter(|c| search_matches(data, c, search))
        .filter(|c| match filter {
            CharFilter::All => true,
            CharFilter::Maxed => maxed(c) == 8,
            CharFilter::NotMaxed => maxed(c) < 8,
            CharFilter::Hard => c.hard_mode,
        })
        .collect();
    match sort {
        CharSort::Recent => out.sort_by(|a, b| b.last_seen.cmp(&a.last_seen).then(b.id.cmp(&a.id))),
        CharSort::Fame => out.sort_by(|a, b| b.fame.cmp(&a.fame).then(b.id.cmp(&a.id))),
        CharSort::Maxed => out.sort_by(|a, b| maxed(b).cmp(&maxed(a)).then(b.fame.cmp(&a.fame)).then(b.id.cmp(&a.id))),
        CharSort::Class => out.sort_by(|a, b| a.object_type.cmp(&b.object_type).then(b.fame.cmp(&a.fame)).then(b.id.cmp(&a.id))),
        CharSort::Newest => out.sort_by_key(|c| std::cmp::Reverse(c.id)),
    }
    out
}

/// The legends' time spans: (id for the server, label). "hard" is Hard Mode's legends of all time
/// (`/fame/list`'s Hard Mode board). The last two aren't time spans of `/fame/list`: "recent" is
/// the server's latest deaths (`/fame/recent`), "saved" its latest deaths saved by an amulet or a
/// ring's Guardian Angel (`/fame/saved`).
pub const TIMESPANS: [(&str, &str); 6] = [
    ("week", mark("This week")),
    ("month", mark("This month")),
    ("all", mark("All time")),
    ("hard", mark("Hard Mode")),
    ("recent", mark("Recent Deaths")),
    ("saved", mark("Deaths Saved")),
];
/// The Hard Mode, Recent Deaths and Deaths Saved tabs' places in `TIMESPANS`.
pub const HARD: usize = 3;
pub const RECENT: usize = 4;
pub const SAVED: usize = 5;
/// What a death saved is drawn in: the gold of a holy light.
pub const SAVED_GOLD: u32 = 0xFFD86A;

/// The game's Discord server: where the bot that links accounts is.
pub const DISCORD_INVITE: &str = "discord.gg/YTYWTFDRCD";

/// The website's Gold Store, where gold is bought (website/gold.html).
pub const GOLD_STORE: &str = "https://dodmg.com/gold.html";
/// The staff dashboard, which still requires its own sign-in.
pub const ADMIN_DASHBOARD: &str = "https://dodmg.com/admin.html";

/// What the player types to the Discord bot with their code.
fn link_command(code: &str) -> String {
    format!("/link code:{code}")
}

/// What a confirmation dialog is asking about.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Confirm {
    Delete(i32),
    BuySlot,
    BuySkin(u16),
    /// Unlink the account from its Discord account.
    Unlink,
    /// Make a Hard Mode character of this class.
    Hard(u16),
}

/// What can be clicked.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Target {
    Field(usize),
    SignIn,
    ToRegister,
    Register,
    ToLogin,
    Remember,
    Char(i32),
    Delete(i32),
    ConfirmYes,
    ConfirmNo,
    /// The confirmation's other yes: pay with gold (a character slot).
    ConfirmGold,
    NewChar,
    Class(u16),
    Skin(u16),
    /// A free skin the account hasn't taken yet: taken at a click.
    FreeSkin(u16),
    /// The class page's switch: Hard Mode (true) or not.
    Mode(bool),
    Create,
    BuySlot,
    ToLegends,
    ToGraveyard,
    /// A grave: that dead character's fame summary.
    Grave(i32),
    /// The death summary's replay.
    WatchReplay,
    ToAccount,
    Timespan(usize),
    /// The legends' scrollbar: a click jumps there, a drag scrolls.
    LegendsBar,
    /// A row of Recent Deaths (account, character): that death's fame summary.
    Fallen(i32, i32),
    /// A row of Deaths Saved, by the save's number: its replay.
    Saved(i64),
    SavePassword,
    Back,
    ServerPrev,
    ServerNext,
    ToServers,
    /// A row of the Servers screen: play on that server.
    Server(usize),
    /// The character list's filter, and its order (the next one).
    CharFilter(CharFilter),
    CharSort,
    Logout,
    /// The Changelog window.
    Changelog,
    /// Home's buttons.
    Play,
    ToHome,
    ToOptions,
    ToSprites,
    Quit,
    /// Open the Gold Store on the website (Home's button, the "+" beside the gold).
    GoldStore,
    AdminDashboard,
    /// The Discord screen, and its buttons: ask for a code, copy the command, open the Discord
    /// server, unlink.
    ToDiscord,
    DiscordCode,
    DiscordCopy,
    DiscordOpen,
    DiscordUnlink,
}

/// What the player asked for.
#[derive(Clone, Debug, PartialEq, Eq)]
pub enum Action {
    SignIn,
    Register,
    Play(i32),
    /// Make a character of this class, with this skin (0 for none); Hard Mode or not.
    Create(u16, u16, bool),
    Delete(i32),
    Logout,
    /// Buy a character slot, with gold (true) or fame.
    BuySlot(bool),
    BuySkin(u16),
    ChangePassword,
    /// Ask for the legends of this time span.
    Legends(&'static str),
    /// Show how a dead character's fame was counted.
    ViewDeath(i32),
    /// The same for anyone's character (account, character), from Recent Deaths.
    ViewDeathOf(i32, i32),
    /// Play the death's replay.
    WatchReplay,
    /// Play a death saved's replay (Deaths Saved), by the save's number.
    WatchSaved(i64),
    /// Open the Changelog window.
    Changelog,
    /// Open the Options window.
    Options,
    /// Play without an account.
    PlayAsGuest,
    /// Ask for a code that links the account to a Discord account.
    DiscordCode,
    /// Unlink the account from its Discord account.
    DiscordUnlink,
    /// Open the game's Discord server in the browser.
    OpenDiscord,
    /// Open the Gold Store in the browser.
    OpenGoldStore,
    /// Open the staff dashboard in the browser; it asks admins to sign in again.
    OpenAdminDashboard,
    /// Open the Sprite Editor.
    SpriteEditor,
    /// Close the game.
    Quit,
}

pub struct Front {
    pub screen: Screen,
    /// Email, password, name, confirm password, new password, confirm new password, and the
    /// character list's search.
    pub fields: [LineEdit; 7],
    focus: usize,
    pub remember: bool,
    /// A line under the form or list: (text, is it an error).
    pub message: Option<(String, bool)>,
    /// What the Busy screen says.
    pub busy: String,
    pub list: Option<CharList>,
    /// Which of the list's servers to play on.
    pub server: usize,
    /// What a confirmation dialog is open for.
    confirm: Option<Confirm>,
    /// The skin picked on a class's page (0: the class's own look).
    pub skin: u16,
    /// Hard Mode picked on a class's page.
    pub hard: bool,
    /// The legends shown, and which time span.
    pub legends: Option<Vec<Legend>>,
    pub timespan: usize,
    /// The server's latest deaths, newest first (the Recent Deaths tab).
    pub recent: Option<Vec<RecentDeath>>,
    /// How many deaths have been saved ever, and the latest (the Deaths Saved tab).
    pub saved: Option<(i64, Vec<SavedDeath>)>,
    /// The legends' first row shown, when they don't all fit.
    legends_row: usize,
    /// The legends' scrollbar last frame: its track, the rows and how many fit.
    legends_bar: Option<([f32; 4], usize, usize)>,
    /// The scrollbar's thumb is being dragged, held this far below its top.
    legends_grab: Option<f32>,
    /// The last death's fame summary.
    pub death: Option<FameSummary>,
    /// The summary was opened from the graveyard (Continue goes back there).
    pub death_from_graveyard: bool,
    /// The summary was opened from Recent Deaths (Continue goes back to the legends).
    pub death_from_legends: bool,
    /// Its replay.
    pub replay: ReplayState,
    /// The death spin's start (`ui_time`), once drawn, and whether it was skipped to the end.
    spin_start: Option<i32>,
    spin_skipped: bool,
    /// The reel's slot under the marker last frame (for its ticks), and the prize was shown.
    spin_slot: i32,
    spin_landed: bool,
    /// The fame summary's start (`ui_time`), once drawn: its rows come in turn and the total
    /// counts up. How many rows were shown last frame (for their ticks), and whether it was
    /// skipped to the end or has finished counting.
    death_start: Option<i32>,
    death_rows: usize,
    death_skipped: bool,
    death_counted: bool,
    /// Sounds the screens want played (by `sfx/` name), taken by the app each frame.
    pub sounds: Vec<&'static str>,
    /// Clickable areas from the last frame.
    targets: Vec<(Target, [f32; 4])>,
    /// Where each field's characters were drawn last frame: (field, first character shown,
    /// the x of each edge between the characters shown), to put the cursor where it's clicked.
    field_edges: Vec<(usize, usize, Vec<f32>)>,
    /// Where the account server is, shown small on the login screen.
    pub endpoint_label: String,
    /// A button was clicked since this was last cleared (for its sound).
    pub clicked: bool,
    /// The version (and any update in progress), bottom right; a click opens the changelog.
    pub version_line: String,
    /// The character list's first row shown, when it's longer than the window.
    chars_row: usize,
    /// Which characters the list shows and in what order, and the search it last drew with (a
    /// new one goes back to the top).
    pub char_filter: CharFilter,
    pub char_sort: CharSort,
    chars_search: String,
    /// The characters shown last frame, in order (Enter plays the first after a search).
    chars_shown: Vec<i32>,
    /// A remembered login is being checked in the background (Home says so).
    pub signing_in: bool,
    /// Signed in as this device's guest: Register saves their progress.
    pub guest: bool,
    /// The code to give the Discord bot, while it lasts (the Discord screen).
    pub discord_code: Option<String>,
    /// Where the Discord screen's Back goes: the screen it was opened from.
    discord_back: Screen,
    /// The night sky behind it all.
    sky: crate::sky::Sky,
}

impl Default for Front {
    fn default() -> Self {
        Front {
            screen: Screen::Home,
            fields: std::array::from_fn(|_| LineEdit::new("", 128)),
            focus: EMAIL,
            remember: true,
            message: None,
            busy: String::new(),
            list: None,
            server: 0,
            confirm: None,
            skin: 0,
            hard: false,
            legends: None,
            timespan: 0,
            recent: None,
            saved: None,
            legends_row: 0,
            legends_bar: None,
            legends_grab: None,
            death: None,
            death_from_graveyard: false,
            death_from_legends: false,
            replay: ReplayState::None,
            spin_start: None,
            spin_skipped: false,
            spin_slot: 0,
            spin_landed: false,
            death_start: None,
            death_rows: 0,
            death_skipped: false,
            death_counted: false,
            sounds: Vec::new(),
            clicked: false,
            targets: Vec::new(),
            field_edges: Vec::new(),
            endpoint_label: String::new(),
            version_line: String::new(),
            chars_row: 0,
            char_filter: CharFilter::default(),
            char_sort: CharSort::default(),
            chars_search: String::new(),
            chars_shown: Vec::new(),
            signing_in: false,
            guest: false,
            discord_code: None,
            discord_back: Screen::Chars,
            sky: Default::default(),
        }
    }
}

/// The screens' scale: their design is about 1000×720.
pub fn scale(w: f32, h: f32) -> f32 {
    (h / 720.0).min(w / 1000.0).clamp(0.5, 3.0)
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

/// The classes a new character can be (`ObjectLibrary.playerChars_`), in type order.
pub fn player_classes(data: &bsk_data::GameData) -> Vec<&ObjectDesc> {
    let mut classes: Vec<_> = data.objects.values().filter(|d| d.player && d.class == ObjectClass::Player).collect();
    classes.sort_by_key(|d| d.object_type);
    classes
}

/// A skin a class can wear, as the new-character page shows it.
pub struct SkinInfo<'a> {
    pub desc: &'a ObjectDesc,
    pub owned: bool,
    /// The class level it needs, when the account hasn't reached it.
    pub needs_level: Option<i32>,
    /// A Realm Pass season's skin (`<PassSkin>`): only the pass gives it.
    pub pass: bool,
    pub cost: i32,
}

/// What a skin costs in gold (the server's `SkinDesc`: 200 unless the skin says).
pub fn skin_cost(d: &ObjectDesc) -> i32 {
    d.xml.int("Cost", 200)
}

/// The skins of `class` that can be chosen (not `<NoSkinSelect>`), in type order; an
/// `<Exclusive>` skin, given to players for something they did and never sold, only to its owners.
pub fn class_skins<'a>(data: &'a bsk_data::GameData, class: u16, list: &CharList) -> Vec<SkinInfo<'a>> {
    let best = list.class_stats.get(&class).map_or(0, |s| s.0);
    let mut skins: Vec<SkinInfo> = data
        .objects
        .values()
        .filter(|d| d.xml.has("Skin") && !d.xml.has("NoSkinSelect"))
        .filter(|d| !d.xml.has("Exclusive") || list.owned_skins.contains(&d.object_type))
        .filter(|d| bsk_data::xml::as3_int(d.xml.text_of("PlayerClassType").unwrap_or("0")) as u16 == class)
        .map(|d| {
            let level = d.xml.int("UnlockLevel", 0);
            SkinInfo {
                desc: d,
                owned: list.owned_skins.contains(&d.object_type),
                needs_level: (level > best).then_some(level),
                pass: d.xml.has("PassSkin"),
                cost: skin_cost(d),
            }
        })
        .collect();
    skins.sort_by_key(|k| k.desc.object_type);
    skins
}

/// A tier colour for an item's slot edge: white tiers, gold for the top ones, purple for
/// untiered, orange for sets, red for Oryx 5's Ascended gear.
pub fn tier_edge(data: &bsk_data::GameData, item: i32) -> Option<u32> {
    let d = data.objects.get(&(item as u16))?;
    let xml = &d.xml;
    if xml.has("Ascended") {
        return Some(0xE5383B);
    }
    if ["Admin", "Ethereal", "Legendary"].iter().any(|t| xml.has(t)) {
        return Some(0xFFC800);
    }
    if xml.has("Consumable") || xml.has("Treasure") {
        return None;
    }
    if let Some(t) = xml.text_of("Tier") {
        let tier: i32 = t.trim().parse().unwrap_or(0);
        return Some(match tier {
            0..=5 => 0x8A93A6,
            6..=9 => 0xC9D2E3,
            10..=11 => 0x7FB2FF,
            _ => 0xFFC800,
        });
    }
    if xml.attr("setType").is_some() {
        return Some(0xFF9900);
    }
    xml.has("SlotType").then_some(0xB070FF)
}

impl Front {
    fn field_is_secret(i: usize) -> bool {
        matches!(i, PASSWORD | CONFIRM | NEW_PASSWORD | NEW_CONFIRM)
    }

    fn fields_on_screen(&self) -> &'static [usize] {
        match self.screen {
            Screen::Login => &[EMAIL, PASSWORD],
            Screen::Register => &[NAME, EMAIL, PASSWORD, CONFIRM],
            Screen::Account => &[PASSWORD, NEW_PASSWORD, NEW_CONFIRM],
            Screen::Chars => &[SEARCH],
            _ => &[],
        }
    }

    /// Nothing under way that switching to a new version would lose: the character list with no
    /// dialog open, or the sign-in form with nothing typed.
    #[cfg_attr(target_arch = "wasm32", allow(dead_code))] // updates are desktop-only
    pub fn at_rest(&self) -> bool {
        self.confirm.is_none()
            && match self.screen {
                Screen::Chars | Screen::Home => true,
                Screen::Login => self.fields[EMAIL].text.is_empty() && self.fields[PASSWORD].text.is_empty(),
                _ => false,
            }
    }

    /// Show a screen, focusing its first field.
    /// The mouse wheel, `notches` up (positive) or down: scrolls the character list or the
    /// legends a row a notch.
    pub fn wheel(&mut self, notches: i32) {
        if self.screen == Screen::Chars && self.confirm.is_none() {
            self.chars_row = (self.chars_row as i32 - notches).max(0) as usize;
        }
        if self.screen == Screen::Legends {
            self.legends_row = (self.legends_row as i32 - notches).max(0) as usize;
        }
    }

    /// The left button let go at `pos`: ends a scrollbar drag there.
    pub fn release(&mut self, pos: (f64, f64)) {
        self.drag(pos);
        self.legends_grab = None;
    }

    /// The mouse is at `pos`: scrolls the legends while their scrollbar is held.
    pub fn drag(&mut self, pos: (f64, f64)) {
        let (Some(grab), Some((track, rows, visible))) = (self.legends_grab, self.legends_bar) else { return };
        if self.screen != Screen::Legends || visible >= rows {
            self.legends_grab = None;
            return;
        }
        let thumb_h = track[3] * visible as f32 / rows as f32;
        let k = ((pos.1 as f32 - grab - track[1]) / (track[3] - thumb_h).max(1.0)).clamp(0.0, 1.0);
        self.legends_row = (k * (rows - visible) as f32).round() as usize;
    }

    pub fn show(&mut self, screen: Screen) {
        if screen == Screen::Spin && self.screen != Screen::Spin {
            self.spin_start = None;
            self.spin_skipped = false;
            self.spin_slot = 0;
            self.spin_landed = false;
        }
        if screen == Screen::Death && self.screen != Screen::Death {
            self.death_start = None;
            self.death_rows = 0;
            self.death_skipped = false;
            self.death_counted = false;
        }
        self.screen = screen;
        self.confirm = None;
        if screen == Screen::Account {
            for f in [PASSWORD, NEW_PASSWORD, NEW_CONFIRM] {
                self.set_field(f, String::new());
            }
        }
        if let Some(&first) = self.fields_on_screen().first() {
            // Signing in with an email already typed: start at the password.
            self.focus = if screen == Screen::Login && !self.fields[EMAIL].text.is_empty() { PASSWORD } else { first };
        }
    }

    /// The Discord screen, from the screen showing (its Back returns there).
    pub fn show_discord(&mut self) {
        self.message = None;
        self.discord_back = self.screen;
        self.show(Screen::Discord);
    }

    /// Put `text` in a field, with the cursor at its end.
    pub fn set_field(&mut self, i: usize, text: String) {
        self.fields[i] = LineEdit::new(text, 128);
    }

    /// Text the browser pasted: into the field being typed in.
    #[cfg_attr(not(target_arch = "wasm32"), allow(dead_code))]
    pub fn paste(&mut self, text: &str) {
        if self.fields_on_screen().contains(&self.focus) {
            self.fields[self.focus].insert(text);
        }
    }

    /// What a copy or cut key would take from the field being typed in (never a password).
    #[cfg_attr(not(target_arch = "wasm32"), allow(dead_code))]
    pub fn copyable(&self) -> Option<&str> {
        if self.confirm.is_some() || !self.fields_on_screen().contains(&self.focus) || Self::field_is_secret(self.focus) {
            return None;
        }
        self.fields[self.focus].selected_text()
    }

    /// A key pressed (with the text it types, if any, and whether Ctrl and Shift are held).
    pub fn key(&mut self, code: KeyCode, text: Option<&str>, ctrl: bool, shift: bool) -> Option<Action> {
        if self.confirm.is_some() {
            match code {
                KeyCode::Escape => self.confirm = None,
                KeyCode::Enter | KeyCode::NumpadEnter => return self.confirmed(),
                _ => {}
            }
            return None;
        }
        let fields = self.fields_on_screen();
        match code {
            // Shift+Tab goes back a field.
            KeyCode::Tab if !fields.is_empty() => {
                let i = fields.iter().position(|&f| f == self.focus).unwrap_or(0);
                let n = fields.len();
                self.focus = fields[if shift { (i + n - 1) % n } else { (i + 1) % n }];
            }
            KeyCode::Enter | KeyCode::NumpadEnter => match self.screen {
                Screen::Chars if !self.fields[SEARCH].text.trim().is_empty() => {
                    if let Some(&id) = self.chars_shown.first() {
                        return Some(Action::Play(id));
                    }
                }
                Screen::Login => return Some(Action::SignIn),
                Screen::Register => return Some(Action::Register),
                Screen::Account => return Some(Action::ChangePassword),
                Screen::Death if !self.death_counted => self.death_skipped = true,
                Screen::Death if self.death_from_graveyard => self.show(Screen::Graveyard),
                Screen::Death if self.death_from_legends => self.show(Screen::Legends),
                Screen::Death => self.show(Screen::Chars),
                Screen::Spin => self.spin_next(),
                _ => {}
            },
            KeyCode::Escape => match self.screen {
                Screen::Chars if !self.fields[SEARCH].text.is_empty() => self.set_field(SEARCH, String::new()),
                Screen::Login | Screen::Register | Screen::Chars => {
                    self.message = None;
                    self.show(Screen::Home);
                }
                Screen::Death if self.death_from_graveyard => self.show(Screen::Graveyard),
                Screen::Death if self.death_from_legends => self.show(Screen::Legends),
                Screen::NewChar | Screen::Legends | Screen::Graveyard | Screen::Account | Screen::Death | Screen::Servers => self.show(Screen::Chars),
                Screen::Discord => {
                    self.message = None;
                    self.show(self.discord_back);
                }
                Screen::Spin => self.spin_next(),
                Screen::Class(_) => self.show(Screen::NewChar),
                _ => {}
            },
            // A password can't be copied or cut out of its field, as in any desktop text box.
            KeyCode::KeyC | KeyCode::KeyX | KeyCode::Insert if ctrl && Self::field_is_secret(self.focus) => {}
            KeyCode::Delete if shift && !ctrl && Self::field_is_secret(self.focus) => {}
            _ if fields.contains(&self.focus) => {
                self.fields[self.focus].key(code, text, ctrl, shift);
            }
            _ => {}
        }
        None
    }

    /// A left click.
    pub fn click(&mut self, pos: (f64, f64)) -> Option<Action> {
        let target = self.targets.iter().rev().find(|(_, r)| inside(*r, pos)).map(|(t, _)| *t)?;
        self.clicked |= !matches!(target, Target::Field(_));
        let servers = self.list.as_ref().map_or(0, |l| l.servers.len());
        match target {
            Target::Field(i) => {
                self.focus = i;
                // The cursor goes to the edge between characters nearest the click.
                if let Some((_, first, edges)) = self.field_edges.iter().find(|(f, _, _)| *f == i) {
                    let x = pos.0 as f32;
                    let k = edges.iter().enumerate().min_by(|a, b| (a.1 - x).abs().total_cmp(&(b.1 - x).abs())).map_or(0, |(k, _)| k);
                    let field = &mut self.fields[i];
                    field.cursor = first + k;
                    field.anchor = None;
                }
            }
            Target::SignIn => return Some(Action::SignIn),
            Target::Register => return Some(Action::Register),
            Target::ToRegister => {
                self.message = None;
                self.show(Screen::Register);
            }
            Target::ToLogin => {
                self.message = None;
                self.show(Screen::Login);
            }
            Target::Back => match self.screen {
                Screen::Class(_) => self.show(Screen::NewChar),
                Screen::Spin => self.spin_next(),
                Screen::Death if !self.death_counted => self.death_skipped = true,
                Screen::Death if self.death_from_graveyard => self.show(Screen::Graveyard),
                Screen::Death if self.death_from_legends => self.show(Screen::Legends),
                Screen::Discord => {
                    self.message = None;
                    self.show(self.discord_back);
                }
                _ => self.show(Screen::Chars),
            },
            Target::ToDiscord => self.show_discord(),
            Target::DiscordCode => return Some(Action::DiscordCode),
            Target::DiscordCopy => {
                if let Some(code) = &self.discord_code {
                    crate::textedit::clipboard::set(&link_command(code));
                    self.message = Some((tr("Copied. Paste it in the Discord server.").into(), false));
                }
            }
            Target::DiscordOpen => return Some(Action::OpenDiscord),
            Target::DiscordUnlink => self.confirm = Some(Confirm::Unlink),
            Target::ToGraveyard => self.show(Screen::Graveyard),
            Target::Grave(id) => return Some(Action::ViewDeath(id)),
            Target::WatchReplay => return Some(Action::WatchReplay),
            Target::Fallen(account, id) => return Some(Action::ViewDeathOf(account, id)),
            Target::Saved(id) => return Some(Action::WatchSaved(id)),
            Target::Remember => self.remember = !self.remember,
            Target::Char(id) => return Some(Action::Play(id)),
            Target::CharFilter(f) => {
                self.char_filter = f;
                self.chars_row = 0;
            }
            Target::CharSort => {
                let i = CharSort::ALL.iter().position(|&k| k == self.char_sort).unwrap_or(0);
                self.char_sort = CharSort::ALL[(i + 1) % CharSort::ALL.len()];
                self.chars_row = 0;
            }
            Target::Delete(id) => self.confirm = Some(Confirm::Delete(id)),
            Target::ConfirmYes => return self.confirmed(),
            Target::ConfirmNo => self.confirm = None,
            Target::ConfirmGold => {
                if self.confirm.take() == Some(Confirm::BuySlot) {
                    return Some(Action::BuySlot(true));
                }
            }
            Target::NewChar => self.show(Screen::NewChar),
            Target::Class(t) => {
                self.skin = 0;
                self.hard = false;
                self.show(Screen::Class(t));
            }
            Target::Skin(t) => {
                let owned = self.list.as_ref().is_some_and(|l| l.owned_skins.contains(&t));
                if t == 0 || owned {
                    self.skin = t;
                } else {
                    self.confirm = Some(Confirm::BuySkin(t));
                }
            }
            Target::FreeSkin(t) => return Some(Action::BuySkin(t)),
            Target::Mode(hard) => self.hard = hard,
            Target::Create => {
                if let Screen::Class(class) = self.screen {
                    if self.hard {
                        self.confirm = Some(Confirm::Hard(class));
                    } else {
                        return Some(Action::Create(class, self.skin, false));
                    }
                }
            }
            Target::BuySlot => self.confirm = Some(Confirm::BuySlot),
            Target::ToLegends => {
                self.legends_row = 0;
                self.show(Screen::Legends);
                return Some(Action::Legends(TIMESPANS[self.timespan].0));
            }
            Target::ToAccount => {
                self.message = None;
                self.show(Screen::Account);
            }
            Target::Timespan(i) => {
                self.timespan = i;
                self.legends = None;
                self.recent = None;
                self.saved = None;
                self.legends_row = 0;
                return Some(Action::Legends(TIMESPANS[i].0));
            }
            Target::LegendsBar => {
                self.clicked = false;
                if let Some((track, rows, visible)) = self.legends_bar.filter(|b| b.2 < b.1) {
                    let thumb_h = track[3] * visible as f32 / rows as f32;
                    let thumb_y = track[1] + (track[3] - thumb_h) * self.legends_row as f32 / (rows - visible) as f32;
                    // Taken by the thumb, it's held where it was taken; a click on the track
                    // brings the thumb's middle there.
                    let y = pos.1 as f32;
                    self.legends_grab = Some(if (thumb_y..thumb_y + thumb_h).contains(&y) { y - thumb_y } else { thumb_h / 2.0 });
                    self.drag(pos);
                }
            }
            Target::SavePassword => return Some(Action::ChangePassword),
            Target::ServerPrev if servers > 0 => self.server = (self.server + servers - 1) % servers,
            Target::ServerNext if servers > 0 => self.server = (self.server + 1) % servers,
            Target::ServerPrev | Target::ServerNext => {}
            Target::ToServers => self.show(Screen::Servers),
            Target::Server(i) => {
                self.server = i.min(servers.saturating_sub(1));
                self.show(Screen::Chars);
            }
            Target::Logout => return Some(Action::Logout),
            Target::Changelog => return Some(Action::Changelog),
            Target::GoldStore => return Some(Action::OpenGoldStore),
            Target::AdminDashboard => return Some(Action::OpenAdminDashboard),
            // Signed in (or a guest): the characters; else play as a guest.
            Target::Play => {
                self.message = None;
                if self.list.is_some() {
                    self.show(Screen::Chars);
                } else {
                    return Some(Action::PlayAsGuest);
                }
            }
            Target::ToHome => {
                self.message = None;
                self.show(Screen::Home);
            }
            Target::ToOptions => return Some(Action::Options),
            Target::ToSprites => {
                self.message = None;
                return Some(Action::SpriteEditor);
            }
            Target::Quit => return Some(Action::Quit),
        }
        None
    }

    /// The confirmation's answer: yes.
    fn confirmed(&mut self) -> Option<Action> {
        match self.confirm.take()? {
            Confirm::Delete(id) => Some(Action::Delete(id)),
            Confirm::BuySlot => Some(Action::BuySlot(false)),
            Confirm::BuySkin(t) => Some(Action::BuySkin(t)),
            Confirm::Unlink => Some(Action::DiscordUnlink),
            Confirm::Hard(class) => Some(Action::Create(class, self.skin, true)),
        }
    }

    /// Draw the current screen.
    pub fn draw(&mut self, ui: &mut Ui, w: f32, h: f32, mouse: (f64, f64), now: i32) {
        self.targets.clear();
        self.field_edges.clear();
        let s = scale(w, h);
        self.sky.draw(ui, w, h, s, now);
        draw_shade(ui, w, h, self.screen);
        match self.screen {
            Screen::Login | Screen::Register => draw_logo(ui, w, h, s, Self::card_rect(w, h, 380.0 * s, 420.0 * s)[0]),
            Screen::Home => {}
            Screen::Busy => draw_logo(ui, w, h, s, w),
            _ => {}
        }
        match self.screen {
            Screen::Home => self.draw_home(ui, w, h, s, mouse, now),
            Screen::Login => self.draw_login(ui, w, h, s, mouse, now),
            Screen::Register => self.draw_register(ui, w, h, s, mouse, now),
            Screen::Busy => {
                let (cx, cy) = (w / 2.0, h * 0.74);
                spinner(ui, cx, cy, 18.0 * s, now, s);
                let size = (18.0 * s).round();
                let tw = ui.measure(&self.busy, size, true);
                ui.label(&self.busy, cx - tw / 2.0, cy + 30.0 * s, size, true, color::TEXT);
            }
            Screen::Chars => self.draw_chars(ui, w, h, s, mouse, now),
            Screen::NewChar => self.draw_new_char(ui, w, h, s, mouse),
            Screen::Class(class) => self.draw_class(ui, w, h, s, class, mouse),
            Screen::Legends => self.draw_legends(ui, w, h, s, mouse),
            Screen::Graveyard => self.draw_graveyard(ui, w, h, s, mouse),
            Screen::Account => self.draw_account(ui, w, h, s, mouse, now),
            Screen::Discord => self.draw_discord(ui, w, h, s, mouse),
            Screen::Death => self.draw_death(ui, w, h, s, mouse),
            Screen::Spin => self.draw_spin(ui, w, h, s, mouse),
            Screen::Servers => self.draw_servers(ui, w, h, s, mouse),
            // drawn by the app, over the sky (sprite_editor.rs, replay.rs)
            Screen::Sprites | Screen::Replay => {}
        }
        // The version, bottom right: opens the changelog.
        if !self.version_line.is_empty() && self.screen != Screen::Busy {
            let size = (12.0 * s).round().max(9.0);
            let line = self.version_line.clone();
            let lw = ui.measure(&line, size, true);
            let r = [w - lw - 14.0 * s, h - size * 1.7, lw, size * 1.3];
            ui.label(&line, r[0], r[1], size, true, if inside(r, mouse) { color::ACCENT_HI } else { color::TEXT_MUTED });
            self.targets.push((Target::Changelog, r));
        }
        if self.confirm.is_some() {
            self.draw_confirm(ui, w, h, s, mouse);
        }
    }

    fn button(&mut self, ui: &mut Ui, target: Target, r: [f32; 4], label: &str, kind: Kind, s: f32, mouse: (f64, f64)) {
        if kind == Kind::Gold {
            ui.button_gold(r, label, inside(r, mouse), s);
        } else {
            ui.button(r, label, kind, inside(r, mouse), s);
        }
        self.targets.push((target, r));
    }

    /// A rounded chip with its label: lit when picked, brighter under the mouse.
    #[allow(clippy::too_many_arguments)]
    fn chip(&mut self, ui: &mut Ui, target: Target, r: [f32; 4], label: &str, on: bool, size: f32, s: f32, mouse: (f64, f64)) {
        let over = inside(r, mouse) && self.confirm.is_none();
        let (bg, fg) = if on { (color::ACCENT, color::ACCENT_TEXT) } else if over { (color::CHIP_HI, color::TEXT) } else { (color::CHIP, color::TEXT_DIM) };
        theme::fill(ui.renderer, r, r[3] / 2.0, bg, 0.95);
        if !on {
            theme::frame(ui.renderer, r, r[3] / 2.0, s.max(1.0), (color::BORDER, 0.9), ((bg, 0.0), (bg, 0.0)));
        }
        let tw = ui.measure(label, size, true);
        ui.label(label, r[0] + (r[2] - tw) / 2.0, r[1] + (r[3] - size * 1.22) / 2.0, size, true, fg);
        self.targets.push((target, r));
    }

    /// A text link: `lead` in grey, then `label` in gold.
    fn link(&mut self, ui: &mut Ui, target: Target, cx: f32, y: f32, lead: &str, label: &str, size: f32, mouse: (f64, f64)) {
        let lw = ui.measure(lead, size, false);
        let tw = ui.measure(label, size, true);
        let x = cx - (lw + tw) / 2.0;
        let r = [x + lw, y, tw, size * 1.3];
        ui.label(lead, x, y, size, false, color::TEXT_DIM);
        ui.label(label, x + lw, y, size, true, if inside(r, mouse) { color::ACCENT_HI } else { color::ACCENT });
        self.targets.push((target, r));
    }

    #[allow(clippy::too_many_arguments)]
    fn field(&mut self, ui: &mut Ui, i: usize, label: &str, placeholder: &str, x: f32, y: f32, width: f32, s: f32, now: i32) -> f32 {
        let size = (13.0 * s).round().max(9.0);
        ui.label(label, x, y, size, true, color::TEXT_DIM);
        self.field_text(ui, i, placeholder, [x, y + 20.0 * s, width, 38.0 * s], (16.0 * s).round().max(10.0), s, now);
        y + 72.0 * s
    }

    /// A field's box `r` and its text at `fsize` (the placeholder while it's empty and not being
    /// typed in), scrolled to the cursor.
    #[allow(clippy::too_many_arguments)]
    fn field_text(&mut self, ui: &mut Ui, i: usize, placeholder: &str, r: [f32; 4], fsize: f32, s: f32, now: i32) {
        let width = r[2];
        let focused = self.focus == i;
        ui.field_box(r, focused, s);
        let field = &self.fields[i];
        crate::textedit::boxes::shown(r, &field.text, Self::field_is_secret(i), false);
        let ty = r[1] + (r[3] - fsize * 1.22) / 2.0;
        let (left, room) = (r[0] + 12.0 * s, width - 24.0 * s);
        // the search is always being typed in: its placeholder shows while it's empty, the cursor
        // before it
        if field.text.is_empty() && (!focused || i == SEARCH) {
            ui.label(placeholder, left, ty, fsize, false, color::TEXT_MUTED);
            if focused && (now / 530) % 2 == 0 {
                theme::fill(ui.renderer, [left, ty, (1.5 * s).max(1.0), fsize * 1.2], 0.0, color::TEXT, 1.0);
            }
        } else {
            let chars: Vec<char> = if Self::field_is_secret(i) { vec!['•'; field.text.chars().count()] } else { field.text.chars().collect() };
            let width_of = |ui: &mut Ui, a: usize, b: usize| ui.measure(&chars[a..b].iter().collect::<String>(), fsize, false);
            // Scroll so the cursor shows: the first character drawn is the furthest left that
            // keeps it in the box, then as many as fit after it.
            let cursor = field.cursor.min(chars.len());
            let mut first = 0;
            while first < cursor && width_of(ui, first, cursor) > room {
                first += 1;
            }
            let mut last = cursor;
            while last < chars.len() && width_of(ui, first, last + 1) <= room {
                last += 1;
            }
            let edges: Vec<f32> = (first..=last).map(|k| left + width_of(ui, first, k)).collect();
            if let (true, Some((a, b))) = (focused, field.selection()) {
                let (a, b) = (a.clamp(first, last), b.clamp(first, last));
                if b > a {
                    theme::fill(ui.renderer, [edges[a - first], ty - 1.0 * s, edges[b - first] - edges[a - first], fsize * 1.25], 2.0 * s, color::ACCENT, 0.35);
                }
            }
            let shown: String = chars[first..last].iter().collect();
            ui.label(&shown, left, ty, fsize, false, color::TEXT);
            if focused && (now / 530) % 2 == 0 {
                let x = edges[cursor - first];
                theme::fill(ui.renderer, [x, ty, (1.5 * s).max(1.0), fsize * 1.2], 0.0, color::TEXT, 1.0);
            }
            self.field_edges.push((i, first, edges));
        }
        self.targets.push((Target::Field(i), r));
    }

    fn message_line(&self, ui: &mut Ui, cx: f32, y: f32, max_w: f32, s: f32) {
        if let Some((text, error)) = &self.message {
            let size = (14.0 * s).round().max(9.0);
            // Wrapped to the width, so a long message stays on the screen.
            let lines = wrap(ui, text, size, max_w - 24.0 * s);
            let tw = lines.iter().map(|l| ui.measure(l, size, true)).fold(0.0, f32::max);
            let line_h = size * 1.3;
            let c = if *error { color::DANGER } else { color::GOOD };
            let r = [cx - tw / 2.0 - 12.0 * s, y - 4.0 * s, tw + 24.0 * s, line_h * lines.len() as f32 + 8.0 * s];
            // Dark under the tint, so it reads over the bright parts of the sky.
            theme::fill(ui.renderer, r, 6.0 * s, color::PANEL_BOTTOM, 0.92);
            theme::fill(ui.renderer, r, 6.0 * s, c, 0.16);
            for (i, line) in lines.iter().enumerate() {
                let lw = ui.measure(line, size, true);
                ui.label(line, cx - lw / 2.0, y + i as f32 * line_h, size, true, theme::shade(c, 0.35));
            }
        }
    }

    /// Where the sign-in and register cards go: right of the art's middle on wide windows,
    /// below the logo on tall ones.
    fn card_rect(w: f32, h: f32, bw: f32, bh: f32) -> [f32; 4] {
        if w >= 1.3 * h {
            let x = (w * 0.79 - bw / 2.0).min(w - bw - 24.0);
            [x, ((h - bh) / 2.0).max(16.0), bw, bh]
        } else {
            [(w - bw) / 2.0, (h - bh - 28.0).max(h * 0.45).min(h - bh - 8.0), bw, bh]
        }
    }

    /// The main menu: the game's name, who's signed in, then a column of buttons.
    fn draw_home(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64), now: i32) {
        let name = crate::TITLE;
        let cell = (w * 0.7 / sky::logo_width(name, 1.0)).min(11.0 * s).floor().max(2.0);
        let top = (h * 0.12).max(16.0 * s);
        let lh = sky::logo(ui, name, w / 2.0, top, cell);
        let size = (16.0 * s).round().max(10.0);
        let tagline = tr("A Realm of the Mad God private server");
        let tw = ui.measure(tagline, size, false);
        ui.label(tagline, (w - tw) / 2.0, top + lh + 8.0 * s, size, false, color::TEXT);
        let bw = 320.0 * s;
        let (bh, gap) = (46.0 * s, 12.0 * s);
        let x = (w - bw) / 2.0;
        let mut y = top + lh + 56.0 * s;
        // Who's signed in, if anyone.
        let who = match (&self.list, self.signing_in) {
            (Some(list), _) if self.guest => Some(tf!("Playing as a guest ({name})", name = list.name)),
            (Some(list), _) => Some(tf!("Signed in as {name}", name = list.name)),
            (None, true) => Some(tr("Signing in\u{2026}").to_owned()),
            _ => None,
        };
        let ws = (14.0 * s).round().max(9.0);
        if let Some(who) = who {
            let ww = ui.measure(&who, ws, false);
            ui.label(&who, (w - ww) / 2.0, y, ws, false, color::TEXT_DIM);
        }
        y += ws * 1.6 + 6.0 * s;
        let half = (bw - gap) / 2.0;
        self.button(ui, Target::Play, [x, y, bw, bh + 6.0 * s], tr("Play"), Kind::Primary, s, mouse);
        y += bh + 6.0 * s + gap;
        if self.list.is_some() && self.guest {
            self.button(ui, Target::ToRegister, [x, y, half, bh], tr("Save progress"), Kind::Secondary, s, mouse);
            self.button(ui, Target::ToLogin, [x + half + gap, y, half, bh], tr("Sign in"), Kind::Secondary, s, mouse);
        } else if self.list.is_some() {
            self.button(ui, Target::Logout, [x, y, bw, bh], tr("Log out"), Kind::Secondary, s, mouse);
        } else {
            self.button(ui, Target::ToLogin, [x, y, half, bh], tr("Sign in"), Kind::Secondary, s, mouse);
            self.button(ui, Target::ToRegister, [x + half + gap, y, half, bh], tr("Register"), Kind::Secondary, s, mouse);
        }
        y += bh + gap;
        self.button(ui, Target::ToOptions, [x, y, half, bh], tr("Options"), Kind::Secondary, s, mouse);
        self.button(ui, Target::Changelog, [x + half + gap, y, half, bh], tr("Changelog"), Kind::Secondary, s, mouse);
        y += bh + gap;
        self.button(ui, Target::ToSprites, [x, y, half, bh], tr("Sprite Editor"), Kind::Secondary, s, mouse);
        self.button(ui, Target::GoldStore, [x + half + gap, y, half, bh], tr("Gold Store"), Kind::Gold, s, mouse);
        y += bh + gap;
        if self.list.as_ref().is_some_and(|list| list.admin) && !self.guest {
            self.button(ui, Target::AdminDashboard, [x, y, bw, bh], tr("Admin dashboard"), Kind::Secondary, s, mouse);
            y += bh + gap;
        }
        // A browser tab is closed by the browser.
        if cfg!(not(target_arch = "wasm32")) {
            self.button(ui, Target::Quit, [x, y, bw, bh], tr("Quit"), Kind::Secondary, s, mouse);
            y += bh + gap;
        }
        // An account that could link its Discord and hasn't: the reminder (never asked for, only
        // offered). One that has: who to, and the way to the Discord screen.
        match self.list.as_ref().filter(|l| l.discord_offered && !self.guest).map(|l| l.discord.clone()) {
            Some(None) => {
                self.button(ui, Target::ToDiscord, [x, y, bw, bh], tr("Link Discord"), Kind::Secondary, s, mouse);
                y += bh + gap;
                if self.message.is_none() {
                    let hs = (13.0 * s).round().max(9.0);
                    let hint = tr("Link your Discord for a free Potion of Maxy, and a way back in if you lose your password.");
                    for line in wrap(ui, hint, hs, (w - 32.0).min(520.0 * s)) {
                        let lw = ui.measure(&line, hs, false);
                        ui.label(&line, (w - lw) / 2.0, y - 4.0 * s, hs, false, color::TEXT);
                        y += hs * 1.35;
                    }
                }
            }
            Some(Some(name)) => {
                self.link(ui, Target::ToDiscord, w / 2.0, y, &tf!("Discord: {name}  ", name), tr("Manage"), ws, mouse);
                y += ws * 1.6 + 6.0 * s;
            }
            None => {}
        }
        if self.list.is_none() && self.message.is_none() {
            let hint = tr("No account needed: Play starts you as a guest. Register any time to keep your progress.");
            let hs = (13.0 * s).round().max(9.0);
            let hw = ui.measure(hint, hs, false).min(w - 32.0);
            ui.label(hint, (w - hw) / 2.0, y + 4.0 * s, hs, false, color::TEXT_DIM);
        }
        self.message_line(ui, w / 2.0, y + 8.0 * s, (w - 32.0).min(560.0 * s), s);
        let _ = now;
        let small = (12.0 * s).round().max(9.0);
        ui.label(&self.endpoint_label, 12.0 * s, h - small * 1.7, small, false, color::TEXT_MUTED);
    }

    /// "Back" to the main menu, top left of the sign-in and register screens.
    fn back_home(&mut self, ui: &mut Ui, s: f32, mouse: (f64, f64)) {
        self.button(ui, Target::ToHome, [16.0 * s, 16.0 * s, 110.0 * s, 38.0 * s], &format!("\u{2039} {}", tr("Back")), Kind::Secondary, s, mouse);
    }

    fn draw_login(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64), now: i32) {
        self.back_home(ui, s, mouse);
        let r = Self::card_rect(w, h, 380.0 * s, 420.0 * s);
        let [x, y, bw, bh] = r;
        theme::panel(ui.renderer, r, s);
        let pad = 28.0 * s;
        ui.label(tr("Welcome back"), x + pad, y + 24.0 * s, (26.0 * s).round(), true, color::TEXT);
        ui.label(tr("Sign in to continue your adventure"), x + pad, y + 60.0 * s, (14.0 * s).round(), false, color::TEXT_DIM);
        let mut fy = y + 96.0 * s;
        fy = self.field(ui, EMAIL, tr("Email"), tr("you@example.com"), x + pad, fy, bw - 2.0 * pad, s, now);
        fy = self.field(ui, PASSWORD, tr("Password"), tr("Your password"), x + pad, fy, bw - 2.0 * pad, s, now);
        // Remember me, as a switch.
        let size = (14.0 * s).round().max(9.0);
        let sw = [x + pad, fy + 2.0 * s, 36.0 * s, 20.0 * s];
        theme::fill(ui.renderer, sw, sw[3] / 2.0, if self.remember { color::ACCENT } else { color::SECONDARY }, 1.0);
        let knob_x = if self.remember { sw[0] + sw[2] - sw[3] } else { sw[0] };
        theme::fill(ui.renderer, [knob_x + 2.0 * s, sw[1] + 2.0 * s, sw[3] - 4.0 * s, sw[3] - 4.0 * s], sw[3], 0xFFFFFF, 1.0);
        ui.label(tr("Remember me"), sw[0] + sw[2] + 10.0 * s, sw[1] + 1.0 * s, size, false, color::TEXT_DIM);
        self.targets.push((Target::Remember, [sw[0], sw[1], 160.0 * s, sw[3]]));
        self.button(ui, Target::SignIn, [x + pad, fy + 40.0 * s, bw - 2.0 * pad, 44.0 * s], tr("Sign in"), Kind::Primary, s, mouse);
        theme::fill(ui.renderer, [x + pad, y + bh - 54.0 * s, bw - 2.0 * pad, s.max(1.0)], 0.0, color::BORDER, 1.0);
        self.link(ui, Target::ToRegister, x + bw / 2.0, y + bh - 40.0 * s, tr("New here?  "), tr("Create an account"), size, mouse);
        self.message_line(ui, x + bw / 2.0, y + bh + 16.0 * s, bw, s);
        let small = (12.0 * s).round().max(9.0);
        ui.label(&self.endpoint_label, 12.0 * s, h - small * 1.7, small, false, color::TEXT_MUTED);
    }

    fn draw_register(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64), now: i32) {
        self.back_home(ui, s, mouse);
        let r = Self::card_rect(w, h, 380.0 * s, 520.0 * s);
        let [x, y, bw, bh] = r;
        theme::panel(ui.renderer, r, s);
        let pad = 28.0 * s;
        let title = if self.guest && self.list.is_some() { tr("Save your progress") } else { tr("Create your account") };
        ui.label(title, x + pad, y + 24.0 * s, (24.0 * s).round(), true, color::TEXT);
        let mut fy = y + 66.0 * s;
        for (i, label, hint) in [
            (NAME, tr("Name"), tr("Up to 10 letters")),
            (EMAIL, tr("Email"), tr("you@example.com")),
            (PASSWORD, tr("Password"), tr("Choose a password")),
            (CONFIRM, tr("Confirm password"), tr("Type it again")),
        ] {
            fy = self.field(ui, i, label, hint, x + pad, fy, bw - 2.0 * pad, s, now);
        }
        self.button(ui, Target::Register, [x + pad, fy + 4.0 * s, bw - 2.0 * pad, 44.0 * s], tr("Create account"), Kind::Primary, s, mouse);
        let size = (14.0 * s).round().max(9.0);
        self.link(ui, Target::ToLogin, x + bw / 2.0, y + bh - 36.0 * s, tr("Have an account?  "), tr("Sign in"), size, mouse);
        self.message_line(ui, x + bw / 2.0, y + bh + 16.0 * s, bw, s);
    }

    fn draw_chars(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64), now: i32) {
        let Some(list) = self.list.clone() else { return };
        // the characters the search and the filter let through, in the order picked
        let search = self.fields[SEARCH].text.clone();
        if search != self.chars_search {
            self.chars_search = search.clone();
            self.chars_row = 0;
        }
        let chars = shown_chars(ui.data, &list.chars, &search, self.char_filter, self.char_sort);
        self.chars_shown = chars.iter().map(|c| c.id).collect();
        let narrowed = !search.trim().is_empty() || self.char_filter != CharFilter::All;
        // The top bar: who and their rank, the buttons, then their fame and gold at the right.
        let bar = [0.0, 0.0, w, 68.0 * s];
        theme::rounded(ui.renderer, bar, 0.0, (color::PANEL_TOP, 0.92), (color::PANEL_BOTTOM, 0.92));
        theme::fill(ui.renderer, [0.0, bar[3] - s.max(1.0), w, s.max(1.0)], 0.0, color::BORDER, 1.0);
        let pad = 24.0 * s;
        ui.label(&list.name, pad, 12.0 * s, (24.0 * s).round(), true, color::TEXT);
        let size = (14.0 * s).round();
        let x = pad;
        // The rank (`AccountScreen.rankText`): the class quests done, and its star.
        let classes = stars::class_count(ui.data);
        let rank = stars::account_stars(&list);
        ui.label(tr("Rank"), x, 42.0 * s, size, false, color::TEXT_DIM);
        let rx = x + ui.measure(tr("Rank"), size, false) + 6.0 * s;
        let v = rank.to_string();
        ui.label(&v, rx, 42.0 * s, size, true, color::TEXT);
        let vw = ui.measure(&v, size, true);
        let (hard_marks, hard_stage) = stars::account_hard(&list, classes);
        let look = stars::HardLook::new(hard_marks, hard_stage, classes);
        stars::icon_hard(ui.renderer, rx + vw + 15.0 * s, 42.0 * s + size * 0.55, s, stars::color(rank, classes), look);
        let rank_r = [x, 38.0 * s, rx + vw + 26.0 * s - x, size * 1.6];
        // Fame and gold (`CreditDisplay`), one above the other, right-aligned in the corner.
        let money = (16.0 * s).round();
        let mut money_w: f32 = 0.0;
        for (i, (label, value, c)) in [(tr("Fame"), list.fame, color::ACCENT), (tr("Gold"), list.credits, 0xFFE27A)].into_iter().enumerate() {
            let v = value.to_string();
            let vw = ui.measure(&v, money, true);
            let lw = ui.measure(label, size, false);
            let y = 10.0 * s + i as f32 * 25.0 * s;
            ui.label(&v, w - pad - vw, y, money, true, c);
            ui.label(label, w - pad - vw - 6.0 * s - lw, y + (money - size) * 0.6, size, false, color::TEXT_DIM);
            money_w = money_w.max(vw + 6.0 * s + lw);
            // the gold's "+": buy more on the website
            if i == 1 {
                let side = (17.0 * s).round();
                let r = [(w - pad - vw - 6.0 * s - lw - 8.0 * s - side).round(), (y + money * 0.62 - side / 2.0).round(), side, side];
                crate::hud::draw_buy_gold(ui, r, s, inside(r, mouse) && self.confirm.is_none());
                self.targets.push((Target::GoldStore, r));
                money_w = money_w.max(vw + 6.0 * s + lw + 8.0 * s + side);
            }
        }
        let bw = 104.0 * s;
        let right = w - pad - money_w - 22.0 * s;
        let buttons = [
            (Target::ToHome, tr("Main menu")),
            if self.guest { (Target::ToRegister, tr("Register")) } else { (Target::ToAccount, tr("Account")) },
            (Target::ToServers, tr("Servers")),
            (Target::ToLegends, tr("Legends")),
            (Target::ToGraveyard, tr("Graveyard")),
            (Target::Changelog, tr("Changelog")),
        ];
        for (i, (target, label)) in buttons.into_iter().enumerate() {
            let bx = right - (i + 1) as f32 * bw - i as f32 * 8.0 * s;
            self.button(ui, target, [bx, 16.0 * s, bw, 36.0 * s], label, Kind::Secondary, s, mouse);
        }

        // Characters, then a card for a new one while there's room, else one to buy a slot. Rows
        // that don't fit scroll, a row a wheel notch. Over them the search, the filter and the
        // order, on one row (two in a narrow window).
        let (cw, ch, gap) = (380.0 * s, 88.0 * s, 10.0 * s);
        let room = (list.chars.len() as i32) < list.max_num_chars;
        let count = chars.len() + 1;
        let fit = (((w - 2.0 * pad - 20.0 * s + gap) / (cw + gap)).floor() as usize).clamp(1, 4);
        let cols = fit.min(count.max(1));
        let rows = count.div_ceil(cols);
        let total_w = cols as f32 * (cw + gap) - gap;
        let x0 = (w - total_w) / 2.0;
        // the tools span the widest the cards can be, so they keep their place as the list narrows
        let tools_w = fit.min(list.chars.len() + 1).max(1) as f32 * (cw + gap) - gap;
        let tools_x = (w - tools_w) / 2.0;
        let chip_s = (13.0 * s).round().max(9.0);
        let filters = [(CharFilter::All, tr("chars::All")), (CharFilter::Maxed, "8/8"), (CharFilter::NotMaxed, tr("Not 8/8")), (CharFilter::Hard, tr("Hard Mode"))];
        let chip_w = |ui: &mut Ui, t: &str| ui.measure(t, chip_s, true) + 22.0 * s;
        let sort_label = tf!("Sort: {order}", order = self.char_sort.label());
        let chips_w = filters.iter().map(|(_, t)| chip_w(ui, t) + 6.0 * s).sum::<f32>() + 12.0 * s + chip_w(ui, &sort_label);
        let tool_h = 32.0 * s;
        let two_rows = tools_w < chips_w + 200.0 * s;
        let tools_h = if two_rows { 2.0 * tool_h + 8.0 * s } else { tool_h };
        let area_top = bar[3] + 72.0 * s + tools_h;
        let area_h = (h - 120.0 * s - area_top).max(ch);
        let visible = (((area_h + gap) / (ch + gap)).floor() as usize).clamp(1, rows);
        self.chars_row = self.chars_row.min(rows - visible);
        let first = self.chars_row;
        let y0 = area_top.max(area_top + (area_h - visible as f32 * (ch + gap) + gap) / 2.0);
        let tools_y = y0 - tools_h - 12.0 * s;
        let title = tr("Choose your character");
        let ts = (22.0 * s).round();
        let tw = ui.measure(title, ts, true);
        ui.label(title, (w - tw) / 2.0, tools_y - 40.0 * s, ts, true, color::TEXT);
        // the search at the left (typing goes to it), the filter and the order at the right
        let search_w = if two_rows { tools_w } else { (tools_w - chips_w - 16.0 * s).clamp(160.0 * s, 300.0 * s) };
        let sr = [tools_x, tools_y, search_w, tool_h];
        self.field_text(ui, SEARCH, tr("Search characters"), sr, (14.0 * s).round().max(9.0), s, now);
        let chips_y = if two_rows { tools_y + tool_h + 8.0 * s } else { tools_y };
        let mut cx = if two_rows { tools_x } else { tools_x + tools_w - chips_w };
        for (f, label) in filters {
            let r = [cx, chips_y, chip_w(ui, label), tool_h];
            self.chip(ui, Target::CharFilter(f), r, label, self.char_filter == f, chip_s, s, mouse);
            cx += r[2] + 6.0 * s;
        }
        cx += 12.0 * s;
        let r = [cx, chips_y, chip_w(ui, &sort_label), tool_h];
        self.chip(ui, Target::CharSort, r, &sort_label, false, chip_s, s, mouse);
        // how many a search or filter left, beside the search
        if narrowed {
            let t = if chars.is_empty() { tr("No characters match").to_owned() } else { tf!("{shown} of {all}", shown = chars.len(), all = list.chars.len()) };
            let size = (12.0 * s).round().max(8.0);
            let tw = ui.measure(&t, size, false);
            let (lx, ly) = if two_rows { (tools_x + tools_w - tw, chips_y) } else { (sr[0] + sr[2] - tw - 10.0 * s, sr[1]) };
            ui.label(&t, lx, ly + (tool_h - size * 1.22) / 2.0, size, false, if chars.is_empty() { color::DANGER } else { color::TEXT_MUTED });
        }
        let shown = |i: usize| (first..first + visible).contains(&(i / cols));
        let cell = |i: usize| [x0 + (i % cols) as f32 * (cw + gap), y0 + (i / cols - first) as f32 * (ch + gap), cw, ch];
        for (i, c) in chars.iter().enumerate().filter(|(i, _)| shown(*i)) {
            let best = list.class_stats.get(&c.object_type).map_or(0, |cs| cs.1);
            self.char_card(ui, c, best, cell(i), s, mouse);
        }
        // A scrollbar beside the cards when some are out of sight.
        if visible < rows {
            let track = [x0 + total_w + 10.0 * s, y0, 5.0 * s, visible as f32 * (ch + gap) - gap];
            theme::fill(ui.renderer, track, 2.5 * s, color::TRACK, 0.9);
            let thumb_h = track[3] * visible as f32 / rows as f32;
            let thumb_y = track[1] + (track[3] - thumb_h) * first as f32 / (rows - visible) as f32;
            theme::fill(ui.renderer, [track[0], thumb_y, track[2], thumb_h], 2.5 * s, color::ACCENT, 0.9);
        }
        let last = chars.len();
        if !room && shown(last) {
            let r = cell(last);
            let over = inside(r, mouse) && self.confirm.is_none();
            let edge = if over { color::ACCENT } else { color::BORDER };
            theme::frame(ui.renderer, r, 10.0 * s, s.max(1.0), (edge, 0.9), ((color::INSET_TOP, 0.6), (color::INSET_BOTTOM, 0.6)));
            let (price, fame) = (list.next_slot_price, list.next_slot_currency == 1);
            let label = tr("Buy another character slot");
            let size = (17.0 * s).round();
            let label = tr(label);
            let lw = ui.measure(label, size, true);
            ui.label(label, r[0] + (r[2] - lw) / 2.0, r[1] + r[3] / 2.0 - size * 1.25, size, true, if over { color::ACCENT_HI } else { color::TEXT });
            let gold = list.next_slot_gold;
            let cost = if fame && gold > 0 {
                tf!("{fame} fame or {gold} gold", fame = price, gold)
            } else if fame {
                tf!("{price} fame", price)
            } else {
                tf!("{price} gold", price)
            };
            let cs = (15.0 * s).round();
            let cw = ui.measure(&cost, cs, true);
            let afford = if fame { list.fame >= price || gold > 0 && list.credits >= gold } else { list.credits >= price };
            ui.label(&cost, r[0] + (r[2] - cw) / 2.0, r[1] + r[3] / 2.0 + 4.0 * s, cs, true, if afford { color::ACCENT } else { color::DANGER });
            self.targets.push((Target::BuySlot, r));
        }
        if room && shown(last) {
            let r = cell(last);
            let over = inside(r, mouse) && self.confirm.is_none();
            let edge = if over { color::ACCENT } else { color::BORDER };
            theme::frame(ui.renderer, r, 10.0 * s, s.max(1.0), (edge, 0.9), ((color::INSET_TOP, 0.6), (color::INSET_BOTTOM, 0.6)));
            let plus = (30.0 * s).round();
            let label = tr("New character");
            let size = (17.0 * s).round();
            let label = tr(label);
            let lw = ui.measure(label, size, true);
            let pw = ui.measure("+", plus, true);
            let total = pw + 12.0 * s + lw;
            let cx = r[0] + (r[2] - total) / 2.0;
            let c = if over { color::ACCENT_HI } else { color::TEXT_DIM };
            ui.label("+", cx, r[1] + (r[3] - plus * 1.22) / 2.0, plus, true, c);
            ui.label(label, cx + pw + 12.0 * s, r[1] + (r[3] - size * 1.22) / 2.0, size, true, c);
            self.targets.push((Target::NewChar, r));
        }
        let bottom = y0 + visible as f32 * (ch + gap);
        // The server: arrows to switch when there's a choice; the pill opens the Servers screen.
        if let Some(server) = list.servers.get(self.server.min(list.servers.len().saturating_sub(1))) {
            let size = (15.0 * s).round();
            let label = tf!("Server: {name}", name = server.name);
            let lw = ui.measure(&label, size, true);
            let pill_w = lw + if list.servers.len() > 1 { 90.0 * s } else { 36.0 * s };
            let pill = [(w - pill_w) / 2.0, bottom + 10.0 * s, pill_w, 34.0 * s];
            let over = inside(pill, mouse) && self.confirm.is_none();
            theme::frame(ui.renderer, pill, pill[3] / 2.0, s.max(1.0), (if over { color::ACCENT } else { color::BORDER }, 1.0), ((color::PANEL_TOP, 0.9), (color::PANEL_BOTTOM, 0.9)));
            ui.label(&label, pill[0] + (pill[2] - lw) / 2.0, pill[1] + (pill[3] - size * 1.22) / 2.0, size, true, color::TEXT);
            self.targets.push((Target::ToServers, pill));
            if list.servers.len() > 1 {
                for (t, arrow, ax) in [(Target::ServerPrev, "‹", pill[0] + 10.0 * s), (Target::ServerNext, "›", pill[0] + pill[2] - 26.0 * s)] {
                    let r = [ax - 6.0 * s, pill[1], 28.0 * s, pill[3]];
                    let big = (22.0 * s).round();
                    ui.label(arrow, ax, pill[1] + (pill[3] - big * 1.22) / 2.0, big, true, if inside(r, mouse) { color::ACCENT_HI } else { color::ACCENT });
                    self.targets.push((t, r));
                }
            }
        }
        self.message_line(ui, w / 2.0, bottom + 60.0 * s, w * 0.8, s);
        let hint = if visible < rows { tr("Click a character to play; scroll for more") } else { tr("Click a character to play") };
        let hs = (13.0 * s).round();
        let hw = ui.measure(hint, hs, false);
        ui.label(hint, (w - hw) / 2.0, h - hs * 2.2, hs, false, color::TEXT_MUTED);
        if inside(rank_r, mouse) && self.confirm.is_none() {
            let hard = stars::account_hard(&list, classes);
            rank_tooltip(ui, rank, classes, hard, (rank_r[0], rank_r[1] + rank_r[3] + 6.0 * s), s);
        }
    }

    /// `CurrentCharacterRect`. `best` is the best fame reached with the character's class.
    fn char_card(&mut self, ui: &mut Ui, c: &CharSummary, best: i32, r: [f32; 4], s: f32, mouse: (f64, f64)) {
        let over = inside(r, mouse) && self.confirm.is_none();
        let r = if over { [r[0], r[1] - 2.0 * s, r[2], r[3]] } else { r };
        theme::shadow(ui.renderer, r, 10.0 * s, if over { 16.0 * s } else { 9.0 * s }, if over { 0.55 } else { 0.4 });
        // a Hard Mode character: a red edge, darker red within
        let edge = if c.hard_mode { HARD_RED } else if over { color::ACCENT } else { color::BORDER_HI };
        let fill = if c.hard_mode { ((0x2A1618, 0.96), (0x1A0E10, 0.97)) } else { ((color::PANEL_TOP, 0.95), (color::PANEL_BOTTOM, 0.97)) };
        theme::frame(ui.renderer, r, 10.0 * s, if c.hard_mode && over { (2.0 * s).max(1.5) } else { s.max(1.0) }, (edge, 1.0), fill);
        self.targets.push((Target::Char(c.id), r));
        // The portrait in a dark well.
        let well = [r[0] + 10.0 * s, r[1] + 10.0 * s, r[3] - 20.0 * s, r[3] - 20.0 * s];
        theme::rounded(ui.renderer, well, 8.0 * s, (color::FIELD, 0.9), (color::FIELD_BOTTOM, 0.9));
        let class = ui.data.objects.get(&c.object_type);
        let skin = (c.skin != 0).then(|| ui.data.objects.get(&(c.skin as u16))).flatten();
        if let Some(d) = skin.or(class) {
            portrait(ui, d, c.tex1, c.tex2, well[0] + well[2] / 2.0, well[1] + well[3] / 2.0, s * 0.85);
        }
        let tx = well[0] + well[2] + 12.0 * s;
        let name = class.map_or(tr("Unknown"), |d| d.display_id.as_str());
        let ns = (18.0 * s).round();
        ui.label(name, tx, r[1] + 9.0 * s, ns, true, color::TEXT);
        let mut pill_x = tx + ui.measure(name, ns, true) + 8.0 * s;
        // Hard Mode: a red pill with a spiked star
        if c.hard_mode {
            let t = tr("Hard Mode");
            let ps = (11.0 * s).round().max(8.0);
            let pw = ui.measure(t, ps, true) + 26.0 * s;
            let pill = [pill_x, r[1] + 11.0 * s, pw, ps * 1.45];
            theme::fill(ui.renderer, pill, pill[3] / 2.0, HARD_RED, 0.95);
            stars::icon_hard(ui.renderer, pill[0] + 9.0 * s, pill[1] + pill[3] / 2.0, s * 0.55, 0xFFFFFF, stars::HardLook::iron(2));
            ui.label(t, pill[0] + 18.0 * s, pill[1] + (pill[3] - ps * 1.22) / 2.0, ps, true, 0xFFFFFF);
            pill_x += pw + 6.0 * s;
        }
        // how many of its 8 stats are at the maximum: a gold pill at 8/8
        if let Some(n) = maxed_stats(ui.data, c) {
            let t = format!("{n}/8");
            let ps = (11.0 * s).round().max(8.0);
            let pw = ui.measure(&t, ps, true) + 12.0 * s;
            let pill = [pill_x, r[1] + 11.0 * s, pw, ps * 1.45];
            let full = n == 8;
            theme::fill(ui.renderer, pill, pill[3] / 2.0, if full { color::GOLD } else { color::CHIP }, if full { 0.95 } else { 1.0 });
            ui.label(&t, pill[0] + 6.0 * s, pill[1] + (pill[3] - ps * 1.22) / 2.0, ps, true, if full { 0x2A1A08 } else { color::TEXT_DIM });
        }
        let size = (13.0 * s).round();
        let mut x = tx;
        for (label, value, col) in [(tr("Level"), c.level, color::TEXT), (tr("Fame"), c.fame, color::ACCENT)] {
            ui.label(label, x, r[1] + 35.0 * s, size, false, color::TEXT_DIM);
            x += ui.measure(label, size, false) + 5.0 * s;
            let v = value.to_string();
            ui.label(&v, x, r[1] + 35.0 * s, size, true, col);
            x += ui.measure(&v, size, true) + 12.0 * s;
        }
        // What it wears, edged by tier.
        let side = 30.0 * s;
        for (k, &item) in c.equipment.iter().take(4).enumerate() {
            let sx = r[0] + r[2] - 12.0 * s - (4 - k) as f32 * (side + 4.0 * s) + 4.0 * s;
            let sr = [sx, r[1] + 26.0 * s, side, side];
            let edge = if item > 0 { tier_edge(ui.data, item) } else { None };
            ui.slot_box(sr, edge, false, s);
            if item > 0 {
                ui.item_icon(item, 80, sr[0] + side / 2.0, sr[1] + side / 2.0, s * 0.64);
                crate::hud::draw_data_marks(ui, c.item_datas.get(k).map_or("", String::as_str), sr, s);
            }
        }
        // The class quest it's working on (`makeTagline`): its fame of the next one's.
        let size = (12.0 * s).round();
        let qy = r[1] + r[3] - 24.0 * s;
        if c.hard_mode {
            // a Hard Mode character works on its class's Hard Mode marks
            let hard_best = self.list.as_ref().and_then(|l| l.hard_best.get(&c.object_type).copied()).unwrap_or(0).max(c.fame);
            let quest = match stars::next_hard_mark(hard_best) {
                Some(next) => tf!("Hard Mode mark: {fame} of {next} Fame", fame = c.fame, next),
                None => tr("Every Hard Mode mark: Ironclad").to_owned(),
            };
            stars::icon_hard(ui.renderer, tx + 7.0 * s, qy + size * 0.6, s * 0.75, stars::GREY, stars::HardLook::iron(1));
            ui.label(&quest, tx + 18.0 * s, qy, size, false, HARD_RED);
        } else {
            let quest = match stars::next_star_fame(best, c.fame) {
                Some(next) => tf!("Class Quest: {fame} of {next} Fame", fame = c.fame, next),
                None => tr("Class Quests completed").to_owned(),
            };
            theme::star(ui.renderer, tx + 7.0 * s, qy + size * 0.6, 7.0 * s, stars::GREY);
            ui.label(&quest, tx + 18.0 * s, qy, size, false, stars::GREY);
        }
        // Delete, top right, only under the mouse.
        let d = [r[0] + r[2] - 30.0 * s, r[1] + 6.0 * s, 24.0 * s, 24.0 * s];
        if over || inside(d, mouse) {
            let over_d = inside(d, mouse);
            theme::fill(ui.renderer, d, 12.0 * s, if over_d { color::DANGER } else { color::SECONDARY }, 0.95);
            theme::cross(ui.renderer, d[0] + d[2] / 2.0, d[1] + d[3] / 2.0, 4.5 * s, (2.0 * s).max(1.5), 0xFFFFFF);
            self.targets.push((Target::Delete(c.id), d));
        }
    }

    fn draw_new_char(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let Some(list) = self.list.clone() else { return };
        let classes = player_classes(ui.data);
        let pad = 24.0 * s;
        let title = tr("Choose a class");
        let ts = (26.0 * s).round();
        let tw = ui.measure(title, ts, true);
        ui.label(title, (w - tw) / 2.0, pad, ts, true, color::TEXT);
        // `CreateNewCharacterRect`'s tagline: the class quests still to do.
        let left = stars::max_stars(classes.len() as i32) - stars::account_stars(&list);
        let sub = if left > 0 { tn!(left, "{n} class quest not yet completed|{n} class quests not yet completed") } else { tr("Every class quest completed").to_owned() };
        let subs = (13.0 * s).round();
        let sw = ui.measure(&sub, subs, false);
        ui.label(&sub, (w - sw) / 2.0, pad + 34.0 * s, subs, false, color::TEXT_DIM);
        // Tiles shrink until every class fits between the title and the Back button.
        let top = pad + 56.0 * s;
        let room = h - top - 70.0 * s;
        let mut k = s;
        let (mut cols, mut rows);
        loop {
            let (tw, th, gap) = (128.0 * k, 156.0 * k, 12.0 * k);
            cols = (((w - 2.0 * pad + gap) / (tw + gap)).floor() as usize).clamp(1, 12);
            rows = classes.len().div_ceil(cols);
            if rows as f32 * (th + gap) <= room || k <= s * 0.45 {
                break;
            }
            k *= 0.93;
        }
        let (tw_, th_, gap) = (128.0 * k, 156.0 * k, 12.0 * k);
        let x0 = (w - (cols as f32 * (tw_ + gap) - gap)) / 2.0;
        let y0 = top.max(top + (room - rows as f32 * (th_ + gap)) / 2.0);
        for (i, d) in classes.iter().enumerate() {
            let r = [x0 + (i % cols) as f32 * (tw_ + gap), y0 + (i / cols) as f32 * (th_ + gap), tw_, th_];
            // Every class is open: the classes' `<UnlockLevel>` requirements don't apply here.
            let over = inside(r, mouse);
            let r = if over { [r[0], r[1] - 3.0 * k, r[2], r[3]] } else { r };
            theme::shadow(ui.renderer, r, 10.0 * k, if over { 14.0 * k } else { 8.0 * k }, 0.45);
            let edge = if over { color::ACCENT } else { color::BORDER_HI };
            theme::frame(ui.renderer, r, 10.0 * k, k.max(1.0), (edge, 1.0), ((color::PANEL_TOP, 0.95), (color::PANEL_BOTTOM, 0.97)));
            let well = [r[0] + 14.0 * k, r[1] + 12.0 * k, r[2] - 28.0 * k, r[2] - 28.0 * k];
            theme::rounded(ui.renderer, well, 8.0 * k, (color::FIELD, 0.85), (color::FIELD_BOTTOM, 0.85));
            portrait(ui, d, 0, 0, well[0] + well[2] / 2.0, well[1] + well[3] / 2.0, k * 1.15);
            // Its class quests, along the bottom of the well.
            let done = stars::num_stars(list.class_stats.get(&d.object_type).map_or(0, |cs| cs.1));
            let sk = k * 0.8;
            stars::row(ui.renderer, well[0] + (well[2] - stars::row_width(sk)) / 2.0, well[1] + well[3] - 9.0 * k, sk, done);
            // The name, then one line under it: the skins.
            let size = (15.0 * k).round().max(9.0);
            let ny = well[1] + well[3] + 6.0 * k;
            let nw = ui.measure(&d.display_id, size, true);
            ui.label(&d.display_id, r[0] + (tw_ - nw) / 2.0, ny, size, true, color::TEXT);
            let small = (11.0 * k).round().max(8.0);
            let ly = ny + size * 1.3;
            self.targets.push((Target::Class(d.object_type), r));
            let n = class_skins(ui.data, d.object_type, &list).len();
            if n > 0 {
                let t = tn!(n, "{n} skin|{n} skins");
                let tw = ui.measure(&t, small, false);
                ui.label(&t, r[0] + (tw_ - tw) / 2.0, ly, small, false, color::TEXT_MUTED);
            }
        }
        self.button(ui, Target::Back, [(w - 140.0 * s) / 2.0, h - 58.0 * s, 140.0 * s, 40.0 * s], tr("Back"), Kind::Secondary, s, mouse);
        self.message_line(ui, w / 2.0, h - 92.0 * s, w * 0.8, s);
    }

    fn draw_confirm(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let Some(confirm) = self.confirm else { return };
        let list = self.list.clone().unwrap_or_default();
        let (title, detail, yes, kind) = match confirm {
            Confirm::Delete(id) => {
                let what = list
                    .chars
                    .iter()
                    .find(|c| c.id == id)
                    .map(|c| tf!("{class} (level {level})", class = ui.data.objects.get(&c.object_type).map_or(tr("character"), |d| d.display_id.as_str()), level = c.level))
                    .unwrap_or_else(|| tr("this character").into());
                (tf!("Delete {what}?", what), tr("Its items and fame are gone for good.").to_owned(), tr("Delete"), Kind::Danger)
            }
            Confirm::BuySlot if list.next_slot_currency == 1 && list.next_slot_gold > 0 => (
                tr("Buy a character slot?").to_owned(),
                tf!("You have {fame} fame and {gold} gold. The fame price doubles every 5 slots bought with fame.", fame = list.fame, gold = list.credits),
                tr("Buy"),
                Kind::Primary,
            ),
            Confirm::BuySlot => {
                let price = list.next_slot_price;
                let title = if list.next_slot_currency == 1 { tf!("Buy a character slot for {price} fame?", price) } else { tf!("Buy a character slot for {price} gold?", price) };
                (title, tr("You'll have room for one more character.").to_owned(), tr("Buy"), Kind::Primary)
            }
            Confirm::BuySkin(t) => {
                let skin = ui.data.objects.get(&t);
                let name = skin.map_or(tr("this skin"), |d| d.display_id.as_str());
                let cost = skin.map_or(200, skin_cost);
                (tf!("Buy {name} for {cost} gold?", name, cost), tf!("You have {gold} gold.", gold = list.credits), tr("Buy"), Kind::Primary)
            }
            Confirm::Unlink => (
                tr("Unlink your Discord?").to_owned(),
                tr("The Discord bot can no longer reset this account's password.").to_owned(),
                tr("Unlink"),
                Kind::Danger,
            ),
            Confirm::Hard(class) => (
                tf!("Create a Hard Mode {class}?", class = ui.data.objects.get(&class).map_or(tr("character"), |d| d.display_id.as_str())),
                tr("Its death is final, and it can never stop being Hard Mode.").to_owned(),
                tr("Create"),
                Kind::Danger,
            ),
        };
        // Only the dialog's buttons answer while it's up.
        self.targets.clear();
        ui.rect(0.0, 0.0, w, h, 0x000000, 0.55);
        let tsize = (20.0 * s).round();
        let width = (ui.measure(&title, tsize, true) + 52.0 * s).max(440.0 * s).min(w - 32.0);
        let dsize = (14.0 * s).round();
        let lines = crate::npc::wrap(ui, &detail, dsize, width - 52.0 * s);
        let line = 19.0 * s;
        let height = 170.0 * s + (lines.len().max(2) - 2) as f32 * line;
        let r = [(w - width) / 2.0, (h - height) / 2.0, width, height];
        theme::panel(ui.renderer, r, s);
        ui.label(&title, r[0] + 26.0 * s, r[1] + 24.0 * s, tsize, true, color::TEXT);
        for (i, l) in lines.iter().enumerate() {
            ui.label(l, r[0] + 26.0 * s, r[1] + 56.0 * s + i as f32 * line, dsize, false, color::TEXT_DIM);
        }
        let by = r[1] + r[3] - 62.0 * s;
        if confirm == Confirm::BuySlot && list.next_slot_currency == 1 && list.next_slot_gold > 0 {
            // a character slot: for fame (doubling) or for gold, each button its price
            let fame = tf!("{price} fame", price = list.next_slot_price);
            let gold = tf!("{price} gold", price = list.next_slot_gold);
            let bw = ((r[2] - 52.0 * s - 24.0 * s) / 3.0).min(150.0 * s);
            let x = |i: f32| r[0] + r[2] - 26.0 * s - (3.0 - i) * bw - (2.0 - i) * 12.0 * s;
            self.button(ui, Target::ConfirmNo, [x(0.0), by, bw, 40.0 * s], tr("Cancel"), Kind::Secondary, s, mouse);
            let fame_kind = if list.fame >= list.next_slot_price { Kind::Primary } else { Kind::Secondary };
            let gold_kind = if list.credits >= list.next_slot_gold { Kind::Primary } else { Kind::Secondary };
            self.button(ui, Target::ConfirmYes, [x(1.0), by, bw, 40.0 * s], &fame, fame_kind, s, mouse);
            self.button(ui, Target::ConfirmGold, [x(2.0), by, bw, 40.0 * s], &gold, gold_kind, s, mouse);
            return;
        }
        self.button(ui, Target::ConfirmNo, [r[0] + r[2] - 290.0 * s, by, 128.0 * s, 40.0 * s], tr("Cancel"), Kind::Secondary, s, mouse);
        self.button(ui, Target::ConfirmYes, [r[0] + r[2] - 152.0 * s, by, 128.0 * s, 40.0 * s], yes, kind, s, mouse);
    }

    /// A class's page: its look in each skin, pick one (or buy it), then Create.
    fn draw_class(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, class: u16, mouse: (f64, f64)) {
        let Some(list) = self.list.clone() else { return };
        let Some(desc) = ui.data.objects.get(&class) else { return };
        let skins = class_skins(ui.data, class, &list);
        let pad = 24.0 * s;
        // The class, large, in the chosen skin.
        let left = [pad.max(w * 0.06), 90.0 * s, 300.0 * s, h - 180.0 * s];
        theme::panel(ui.renderer, left, s);
        let ts = (28.0 * s).round();
        ui.label(&desc.display_id, left[0] + 22.0 * s, left[1] + 18.0 * s, ts, true, color::TEXT);
        let shown = if self.skin != 0 { ui.data.objects.get(&self.skin).unwrap_or(desc) } else { desc };
        let size = (13.0 * s).round();
        let (best_level, best_fame) = list.class_stats.get(&class).copied().unwrap_or((0, 0));
        let next_goal = stars::next_star_fame(best_fame, 0);
        // The description, then a sword class's passive (the server's `Player.Frontline`), each
        // line wrapped on its own (an empty one is a gap between paragraphs); `None` a half gap.
        let width = left[2] - 44.0 * s;
        let mut text: Vec<Option<(String, u32)>> = Vec::new();
        let wrap = |ui: &mut Ui, para: &str, colour: u32, text: &mut Vec<Option<(String, u32)>>| {
            let mut line = String::new();
            for word in para.split_ascii_whitespace() {
                let next = if line.is_empty() { word.to_owned() } else { format!("{line} {word}") };
                if ui.measure(&next, size, false) > width && !line.is_empty() {
                    text.push(Some((std::mem::replace(&mut line, word.to_owned()), colour)));
                } else {
                    line = next;
                }
            }
            text.push(Some((line, colour)));
        };
        if let Some(d) = desc.xml.lines_of("Description") {
            for para in d.lines() {
                wrap(ui, para, color::TEXT_DIM, &mut text);
            }
        }
        if bsk_world::combat::frontline_class(ui.data, class) {
            text.push(None);
            wrap(ui, tr("Frontline: takes 5% less damage from every hit and heals 1.5% of the damage the sword deals, up to 40 health a second."), color::TEXT, &mut text);
            if desc.id == "Paladin" {
                wrap(ui, tr("The Paladin's healing also reaches allies within 4 tiles."), color::TEXT, &mut text);
            } else if desc.id == "Pirate (Doomed)" {
                wrap(ui, tr("Pirate's luck: one shot in ten misses him entirely."), color::TEXT, &mut text);
            }
        }
        let text_h: f32 = text.iter().map(|l| if l.is_some() { size * 1.3 } else { size * 0.5 }).sum();
        // The portrait's well, square, smaller when the text needs the room above Create.
        let goal_h = if next_goal.is_some() { 18.0 * s } else { 0.0 };
        let room = left[1] + left[3] - 70.0 * s - 46.0 * s - (left[1] + 64.0 * s + 42.0 * s + 40.0 * s + goal_h + 12.0 * s) - text_h;
        let side = room.clamp(110.0 * s, left[2] - 44.0 * s);
        let well = [left[0] + 22.0 * s + (left[2] - 44.0 * s - side) / 2.0, left[1] + 64.0 * s, side, side];
        theme::rounded(ui.renderer, well, 10.0 * s, (color::FIELD, 0.9), (color::INSET_TOP, 0.9));
        portrait(ui, shown, 0, 0, well[0] + well[2] / 2.0, well[1] + well[3] / 2.0, s * 3.0 * (side / (left[2] - 44.0 * s)));
        let skin_name = if self.skin != 0 { shown.display_id.clone() } else { tr("Classic").to_owned() };
        let ss = (16.0 * s).round();
        let sw = ui.measure(&skin_name, ss, true);
        ui.label(&skin_name, well[0] + (well[2] - sw) / 2.0, well[1] + well[3] + 10.0 * s, ss, true, color::ACCENT);
        // The class quests (`ClassToolTip`): those done, the bests, and the next goal.
        let done = stars::num_stars(best_fame);
        let qy = well[1] + well[3] + 42.0 * s;
        stars::row(ui.renderer, left[0] + 22.0 * s, qy + 8.0 * s, s, done);
        let qx = left[0] + 22.0 * s + stars::row_width(s) + 10.0 * s;
        ui.label(&tf!("{done} of {all} Class Quests", done, all = stars::STARS.len()), qx, qy, size, true, color::TEXT);
        ui.label(&tf!("Best level {best_level}, best fame {best_fame}", best_level, best_fame), left[0] + 22.0 * s, qy + 22.0 * s, size, false, 0x5EB531);
        let mut dy = qy + 40.0 * s;
        if let Some(next) = next_goal {
            ui.label(&tf!("Next goal: earn {next} fame with a {class}", next, class = desc.display_id), left[0] + 22.0 * s, dy, size, false, 0xFC8642);
            dy += 18.0 * s;
        }
        let mut y = dy + 12.0 * s;
        for line in &text {
            match line {
                Some((line, colour)) => {
                    ui.label(line, left[0] + 22.0 * s, y, size, false, *colour);
                    y += size * 1.3;
                }
                None => y += size * 0.5,
            }
        }
        // Normal or Hard Mode, then Create
        let sw_r = [left[0] + 22.0 * s, left[1] + left[3] - 108.0 * s, left[2] - 44.0 * s, 36.0 * s];
        self.mode_switch(ui, sw_r, s, mouse);
        let create_r = [left[0] + 22.0 * s, left[1] + left[3] - 62.0 * s, left[2] - 44.0 * s, 44.0 * s];
        if self.hard {
            let label = tf!("Create Hard Mode {class}", class = desc.display_id);
            self.button(ui, Target::Create, create_r, &label, Kind::Danger, s, mouse);
        } else {
            self.button(ui, Target::Create, create_r, tr("Create character"), Kind::Primary, s, mouse);
        }

        // The skins: the class's own look, then each skin.
        let x0 = left[0] + left[2] + 24.0 * s;
        let ts2 = (20.0 * s).round();
        ui.label(tr("Skins"), x0, left[1] + 4.0 * s, ts2, true, color::TEXT);
        let gold = tf!("{price} gold", price = list.credits);
        let gs = (14.0 * s).round();
        let skins_w = ui.measure(tr("Skins"), ts2, true);
        ui.label(&gold, x0 + skins_w + 16.0 * s, left[1] + 9.0 * s, gs, true, 0xFFE27A);
        let (tw_, th_, gap) = (104.0 * s, 128.0 * s, 10.0 * s);
        let cols = (((w - x0 - pad + gap) / (tw_ + gap)).floor() as usize).max(1);
        let mut entries: Vec<(u16, &ObjectDesc, bool, Option<String>, i32, bool)> = vec![(0, desc, true, None, 0, false)];
        for k in &skins {
            let note = if k.owned {
                None
            } else if let Some(level) = k.needs_level {
                Some(tf!("Level {level}", level))
            } else if k.pass {
                Some(tr("Realm Pass").to_owned())
            } else if k.cost <= 0 {
                Some(tr("Free").to_owned())
            } else {
                Some(tf!("{price} gold", price = k.cost))
            };
            let buyable = !k.owned && k.needs_level.is_none() && !k.pass;
            entries.push((k.desc.object_type, k.desc, k.owned, note, k.cost, buyable));
        }
        // Hard Mode's rules take the bottom of the skins' side
        let rules_h = if self.hard { 200.0 * s } else { 0.0 };
        let max_rows = (((left[3] - 40.0 * s - rules_h) / (th_ + gap)).floor() as usize).max(1);
        for (i, (t, d, owned, note, cost, buyable)) in entries.iter().take(cols * max_rows).enumerate() {
            let buyable = *buyable;
            let r = [x0 + (i % cols) as f32 * (tw_ + gap), left[1] + 40.0 * s + (i / cols) as f32 * (th_ + gap), tw_, th_];
            let selected = self.skin == *t;
            let usable = *owned || *t == 0;
            let over = inside(r, mouse) && (usable || buyable) && self.confirm.is_none();
            let edge = if selected { color::ACCENT } else if over { color::ACCENT_HI } else { color::BORDER };
            theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (edge, 1.0), ((color::PANEL_TOP, 0.95), (color::PANEL_BOTTOM, 0.97)));
            portrait(ui, d, 0, 0, r[0] + r[2] / 2.0, r[1] + 46.0 * s, s * 1.3);
            let name = if *t == 0 { tr("Classic") } else { d.display_id.as_str() };
            let size = (12.0 * s).round().max(8.0);
            let mut label = name.to_owned();
            while ui.measure(&label, size, true) > r[2] - 8.0 * s && label.len() > 3 {
                label.pop();
            }
            let nw = ui.measure(&label, size, true);
            ui.label(&label, r[0] + (r[2] - nw) / 2.0, r[1] + 88.0 * s, size, true, if usable { color::TEXT } else { color::TEXT_DIM });
            if let Some(n) = note {
                let small = (11.0 * s).round().max(8.0);
                let w2 = ui.measure(n, small, true);
                let c = if buyable { if list.credits >= *cost { color::ACCENT } else { color::DANGER } } else { 0xFFB070 };
                ui.label(n, r[0] + (r[2] - w2) / 2.0, r[1] + 106.0 * s, small, true, c);
            }
            if usable || buyable {
                self.targets.push((if buyable && *cost <= 0 { Target::FreeSkin(*t) } else { Target::Skin(*t) }, r));
            }
        }
        if self.hard {
            let rr = [x0, left[1] + left[3] - rules_h + 10.0 * s, (w - x0 - pad).min(620.0 * s), rules_h - 10.0 * s];
            hard_rules(ui, rr, s, list.hard_best.get(&class).copied().unwrap_or(0), &desc.display_id);
        }
        self.button(ui, Target::Back, [x0, h - 70.0 * s, 120.0 * s, 40.0 * s], tr("Back"), Kind::Secondary, s, mouse);
        self.message_line(ui, w / 2.0, h - 26.0 * s, w * 0.8, s);
    }

    /// The class page's switch: Normal or Hard Mode, two halves of one pill.
    fn mode_switch(&mut self, ui: &mut Ui, r: [f32; 4], s: f32, mouse: (f64, f64)) {
        theme::fill(ui.renderer, r, r[3] / 2.0, color::CHIP, 0.95);
        let half = r[2] / 2.0;
        for (i, (hard, label)) in [(false, tr("Normal")), (true, tr("Hard Mode"))].into_iter().enumerate() {
            let hr = [r[0] + i as f32 * half + 3.0 * s, r[1] + 3.0 * s, half - 6.0 * s, r[3] - 6.0 * s];
            let on = self.hard == hard;
            let over = inside(hr, mouse) && self.confirm.is_none();
            let fill = if on { if hard { HARD_RED } else { color::ACCENT } } else { color::SECONDARY };
            if on || over {
                theme::fill(ui.renderer, hr, hr[3] / 2.0, fill, 1.0);
            }
            let size = (14.0 * s).round();
            let lw = ui.measure(label, size, true);
            let mut lx = hr[0] + (hr[2] - lw) / 2.0;
            if hard {
                // a small spiked star before Hard Mode
                lx += 9.0 * s;
                stars::icon_hard(ui.renderer, lx - 11.0 * s, hr[1] + hr[3] / 2.0, s * 0.8, stars::GREY, stars::HardLook::iron(2));
            }
            let text = if on { if hard { 0xFFFFFF } else { color::ACCENT_TEXT } } else { color::TEXT_DIM };
            ui.label(label, lx, hr[1] + (hr[3] - size * 1.22) / 2.0, size, true, text);
            self.targets.push((Target::Mode(hard), hr));
        }
    }

    /// The legends: the most famous characters this week, month or ever; or the server's latest
    /// deaths, each opening its fame summary.
    fn draw_legends(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        self.legends_bar = None;
        let pad = 24.0 * s;
        let ts = (26.0 * s).round();
        let tw = ui.measure(tr("Legends"), ts, true);
        ui.label(tr("Legends"), (w - tw) / 2.0, pad, ts, true, color::TEXT);
        // The time spans, as pills.
        let n = TIMESPANS.len() as f32;
        let pw = (130.0 * s).min((w - 32.0 - (n - 1.0) * 10.0 * s) / n);
        let x0 = (w - n * pw - (n - 1.0) * 10.0 * s) / 2.0;
        for (i, (_, label)) in TIMESPANS.iter().enumerate() {
            let r = [x0 + i as f32 * (pw + 10.0 * s), pad + 46.0 * s, pw, 30.0 * s];
            let on = i == self.timespan;
            let over = inside(r, mouse);
            // Hard Mode's tab in its red, with a spiked star before its name
            let hard = i == HARD;
            let fill = if on { if hard { HARD_RED } else { color::ACCENT } } else if over { color::SECONDARY } else { color::CHIP };
            theme::fill(ui.renderer, r, r[3] / 2.0, fill, 0.95);
            let size = (14.0 * s).round();
            let label = tr(label);
            let lw = ui.measure(label, size, true);
            let star_w = if hard { 16.0 * s } else { 0.0 };
            let lx = r[0] + (r[2] - lw - star_w) / 2.0 + star_w;
            if hard {
                stars::icon_hard(ui.renderer, lx - 9.0 * s, r[1] + r[3] / 2.0, s * 0.7, if on { 0xFFFFFF } else { stars::GREY }, stars::HardLook::iron(2));
            }
            let text = if on { if hard { 0xFFFFFF } else { color::ACCENT_TEXT } } else if hard { HARD_RED } else { color::TEXT_DIM };
            ui.label_fit(label, lx, r[1] + (r[3] - size * 1.22) / 2.0, r[2] - (lx - r[0]) - 4.0 * s, size, true, text);
            self.targets.push((Target::Timespan(i), r));
        }
        let list_r = [(w - 760.0 * s).max(16.0) / 2.0, pad + 92.0 * s, (760.0 * s).min(w - 32.0), h - pad * 2.0 - 160.0 * s];
        theme::panel(ui.renderer, list_r, s);
        let saves = self.timespan == SAVED;
        let deaths = self.timespan == RECENT || saves;
        let rows: Option<Vec<LegendRow>> = if saves {
            self.saved.as_ref().map(|(_, d)| d.iter().map(LegendRow::saved).collect())
        } else if deaths {
            self.recent.as_ref().map(|d| d.iter().take(20).map(LegendRow::death).collect())
        } else {
            self.legends.as_ref().map(|l| l.iter().take(20).map(LegendRow::legend).collect())
        };
        // Deaths Saved: just over the list, how many deaths have been cheated, softly glowing
        if let Some((total, _)) = self.saved.as_ref().filter(|(t, _)| saves && *t > 0) {
            let line = tn!(*total, "{n} death cheated on this server|{n} deaths cheated on this server");
            let ls = (12.0 * s).round();
            let lw = ui.measure(&line, ls, true);
            let glow = 0.5 + 0.5 * ((ui_time() as f32) / 600.0).sin();
            ui.label(&line, (w - lw) / 2.0, list_r[1] - ls * 1.3, ls, true, crate::auras::mix(SAVED_GOLD, 0xFFFFFF, glow * 0.35));
        }
        match &rows {
            None => spinner(ui, list_r[0] + list_r[2] / 2.0, list_r[1] + list_r[3] / 2.0, 16.0 * s, ui_time(), s),
            Some(rows) if rows.is_empty() => {
                let t = if saves {
                    tr("No one has been saved yet. An amulet that resurrects keeps you alive!")
                } else if deaths {
                    tr("No one has died yet.")
                } else if self.timespan == HARD {
                    tr("No Hard Mode legends yet. Be the first!")
                } else {
                    tr("No legends yet. Be the first!")
                };
                let size = (16.0 * s).round();
                let tw = ui.measure(t, size, true);
                ui.label(t, list_r[0] + (list_r[2] - tw) / 2.0, list_r[1] + list_r[3] / 2.0, size, true, color::TEXT_DIM);
            }
            Some(rows) => {
                // Up to 20, as many as fit; the rest scroll, a row a wheel notch or by the
                // scrollbar, with a line under them saying how many more.
                let row_h = 50.0 * s;
                let fit = (((list_r[3] - 16.0 * s) / row_h).floor().max(1.0) as usize).min(rows.len());
                let more = fit < rows.len();
                self.legends_row = self.legends_row.min(rows.len() - fit);
                let first = self.legends_row;
                let bar_w = if more { 14.0 * s } else { 0.0 };
                // A narrow list leaves out the equipment, so the names keep their room.
                let gear = list_r[2] - bar_w >= 560.0 * s;
                for (i, l) in rows.iter().enumerate().skip(first).take(fit) {
                    let y = list_r[1] + 8.0 * s + (i - first) as f32 * row_h;
                    let r = [list_r[0] + 8.0 * s, y, list_r[2] - 16.0 * s - bar_w, row_h - 4.0 * s];
                    let over = l.target.is_some() && self.legends_grab.is_none() && inside(r, mouse);
                    if l.saved.is_some() {
                        // a save's row is lit gold, brighter under the mouse, with a gold edge
                        theme::fill(ui.renderer, r, 6.0 * s, SAVED_GOLD, if over { 0.13 } else if i % 2 == 0 { 0.06 } else { 0.035 });
                        theme::fill(ui.renderer, [r[0], r[1] + 6.0 * s, 3.0 * s, r[3] - 12.0 * s], 1.5 * s, SAVED_GOLD, if over { 0.95 } else { 0.6 });
                    } else if over || i % 2 == 0 {
                        theme::fill(ui.renderer, r, 6.0 * s, 0xFFFFFF, if over { 0.08 } else { 0.03 });
                    }
                    // The legends are ranked; the deaths aren't, so their characters stand
                    // further left.
                    let left = if deaths { 0.0 } else { 40.0 * s };
                    if !deaths {
                        let rank = format!("{}", i + 1);
                        let rs = (18.0 * s).round();
                        let rc = match i {
                            0 => 0xFFD24A,
                            1 => 0xD8DDE6,
                            2 => 0xE0975A,
                            _ => color::TEXT_MUTED,
                        };
                        ui.label(&rank, r[0] + 12.0 * s, r[1] + (r[3] - rs * 1.22) / 2.0, rs, true, rc);
                    }
                    let class = ui.data.objects.get(&l.object_type);
                    let skin = (l.skin != 0).then(|| ui.data.objects.get(&(l.skin as u16))).flatten();
                    if let Some(d) = skin.or(class) {
                        portrait(ui, d, l.tex1, l.tex2, r[0] + 30.0 * s + left, r[1] + r[3] / 2.0, s * 0.8);
                    }
                    let ns = (16.0 * s).round();
                    ui.label(&l.name, r[0] + 60.0 * s + left, r[1] + 4.0 * s, ns, true, color::TEXT);
                    let class_name = class.map_or("", |d| d.display_id.as_str());
                    let fame = format!("{}", l.total_fame);
                    let fs = (18.0 * s).round();
                    let fw = ui.measure(&fame, fs, true);
                    match (&l.death, &l.saved) {
                        (_, Some(sv)) => self.draw_saved_row(ui, l, sv, r, left, ns, s, over),
                        (None, None) => {
                            ui.label(class_name, r[0] + 60.0 * s + left, r[1] + 24.0 * s, (12.0 * s).round(), false, color::TEXT_DIM);
                            for (k, &item) in l.equipment.iter().take(if gear { 4 } else { 0 }).enumerate() {
                                let side = 32.0 * s;
                                let sr = [r[0] + r[2] - 270.0 * s + k as f32 * (side + 4.0 * s), r[1] + (r[3] - side) / 2.0, side, side];
                                ui.slot_box(sr, if item > 0 { tier_edge(ui.data, item) } else { None }, false, s);
                                if item > 0 {
                                    ui.item_icon(item, 80, sr[0] + side / 2.0, sr[1] + side / 2.0, s * 0.7);
                                    crate::hud::draw_data_marks(ui, l.item_datas.get(k).map_or("", String::as_str), sr, s);
                                }
                            }
                            ui.label(&fame, r[0] + r[2] - fw - 14.0 * s, r[1] + (r[3] - fs * 1.22) / 2.0, fs, true, color::ACCENT);
                        }
                        (Some((level, killer, world, ago)), None) => {
                            // Beside the name its level; under it the class, what killed it and
                            // where; on the right the fame, and how long ago.
                            let lx = r[0] + 60.0 * s + left + ui.measure(&l.name, ns, true) + 8.0 * s;
                            let ls = (13.0 * s).round();
                            ui.label(&tf!("Lv {level}", level), lx, r[1] + 4.0 * s + (ns - ls) * 0.9, ls, false, color::TEXT_MUTED);
                            let by = if killer.is_empty() { tr("something") } else { killer.as_str() };
                            let mut how = if world.is_empty() {
                                tf!("{class} · killed by {by}", class = class_name, by)
                            } else {
                                tf!("{class} · killed by {by} in {world}", class = class_name, by, world)
                            };
                            let hs = (12.0 * s).round();
                            let room = r[2] - 60.0 * s - left - 120.0 * s;
                            if ui.measure(&how, hs, false) > room {
                                while how.chars().count() > 4 && ui.measure(&format!("{how}…"), hs, false) > room {
                                    how.pop();
                                }
                                how = format!("{}…", how.trim_end());
                            }
                            ui.label(&how, r[0] + 60.0 * s + left, r[1] + 25.0 * s, hs, false, color::TEXT_DIM);
                            ui.label(&fame, r[0] + r[2] - fw - 14.0 * s, r[1] + 4.0 * s, fs, true, color::ACCENT);
                            let when = time_ago(*ago);
                            let ws = (12.0 * s).round();
                            let ww = ui.measure(&when, ws, false);
                            ui.label(&when, r[0] + r[2] - ww - 14.0 * s, r[1] + 26.0 * s, ws, false, color::TEXT_MUTED);
                        }
                    }
                    if let Some(t) = l.target {
                        self.targets.push((t, r));
                    }
                }
                if more {
                    // Under the list, which rows these are and that there's more below.
                    let below = rows.len() - first - fit;
                    let hint = if below > 0 {
                        tf!("{from} to {to} of {all} · scroll for {below} more", from = first + 1, to = first + fit, all = rows.len(), below)
                    } else {
                        tf!("{from} to {to} of {all}", from = first + 1, to = first + fit, all = rows.len())
                    };
                    let hs = (12.0 * s).round().max(9.0);
                    let hw = ui.measure(&hint, hs, false);
                    // In the panel under the rows when there's room, else just under the panel.
                    let (rows_end, panel_end) = (list_r[1] + 8.0 * s + fit as f32 * row_h, list_r[1] + list_r[3]);
                    let room = panel_end - rows_end - 4.0 * s;
                    let hy = if room >= hs * 1.3 { rows_end + (room - hs * 1.22) / 2.0 } else { panel_end + 3.0 * s };
                    ui.label(&hint, (w - hw) / 2.0, hy, hs, false, if below > 0 { color::TEXT_DIM } else { color::TEXT_MUTED });
                    let track = [list_r[0] + list_r[2] - 8.0 * s - bar_w + 4.0 * s, list_r[1] + 8.0 * s, 6.0 * s, fit as f32 * row_h - 4.0 * s];
                    let hit = [track[0] - 6.0 * s, track[1], track[2] + 12.0 * s, track[3]];
                    let hot = self.legends_grab.is_some() || inside(hit, mouse);
                    theme::fill(ui.renderer, track, 3.0 * s, color::TRACK, 0.9);
                    let thumb_h = track[3] * fit as f32 / rows.len() as f32;
                    let thumb_y = track[1] + (track[3] - thumb_h) * first as f32 / (rows.len() - fit) as f32;
                    theme::fill(ui.renderer, [track[0], thumb_y, track[2], thumb_h], 3.0 * s, if hot { color::ACCENT_HI } else { color::ACCENT }, 0.9);
                    self.targets.push((Target::LegendsBar, hit));
                    self.legends_bar = Some((track, rows.len(), fit));
                }
            }
        }
        self.button(ui, Target::Back, [(w - 140.0 * s) / 2.0, h - 66.0 * s, 140.0 * s, 40.0 * s], tr("Back"), Kind::Secondary, s, mouse);
    }

    /// A row of Deaths Saved, past its portrait and name: beside the name its level and stats
    /// maxed; under it what would have killed them, where, and what saved them; on the right
    /// what saved them as an icon, lit, the blow they lived through and how long ago.
    #[allow(clippy::too_many_arguments)]
    fn draw_saved_row(&self, ui: &mut Ui, l: &LegendRow, sv: &SavedRow, r: [f32; 4], left: f32, ns: f32, s: f32, over: bool) {
        let class = ui.data.objects.get(&l.object_type);
        let class_name = class.map_or("", |d| d.display_id.as_str()).to_owned();
        let lx = r[0] + 60.0 * s + left + ui.measure(&l.name, ns, true) + 8.0 * s;
        let ls = (13.0 * s).round();
        let level = tf!("Lv {level}", level = sv.level);
        ui.label(&level, lx, r[1] + 4.0 * s + (ns - ls) * 0.9, ls, false, color::TEXT_MUTED);
        let mx = lx + ui.measure(&level, ls, false) + 8.0 * s;
        ui.label(&format!("{}/8", sv.maxed), mx, r[1] + 4.0 * s + (ns - ls) * 0.9, ls, true, if sv.maxed >= 8 { SAVED_GOLD } else { color::TEXT_DIM });
        // the item that saved them, lit, on the right
        let side = 36.0 * s;
        let ir = [r[0] + r[2] - side - 10.0 * s, r[1] + (r[3] - side) / 2.0, side, side];
        let pulse = 0.5 + 0.5 * ((ui_time() as f32) / 450.0 + sv.id as f32).sin();
        theme::fill(ui.renderer, [ir[0] - 4.0 * s, ir[1] - 4.0 * s, ir[2] + 8.0 * s, ir[3] + 8.0 * s], 10.0 * s, SAVED_GOLD, 0.10 + 0.14 * pulse + if over { 0.1 } else { 0.0 });
        ui.slot_box(ir, Some(SAVED_GOLD), false, s);
        if sv.saver_type > 0 {
            ui.item_icon(sv.saver_type as i32, 80, ir[0] + side / 2.0, ir[1] + side / 2.0, s * 0.78);
        }
        // the blow and when, left of it
        let right = ir[0] - 12.0 * s;
        let bs = (15.0 * s).round();
        let blow = if sv.blow > 0 { tf!("{dmg} dmg at {hp} HP", dmg = sv.blow, hp = sv.hp_before.max(0)) } else { tr("Saved").to_owned() };
        let bw = ui.measure(&blow, bs, true);
        ui.label(&blow, right - bw, r[1] + 5.0 * s, bs, true, SAVED_GOLD);
        let when = time_ago(sv.ago);
        let when = if sv.replay { tf!("{when} · watch", when) } else { when };
        let ws = (12.0 * s).round();
        let ww = ui.measure(&when, ws, false);
        ui.label(&when, right - ww, r[1] + 26.0 * s, ws, false, if over { color::TEXT } else { color::TEXT_MUTED });
        // under the name: from what, where, and by what
        let mut how = saved_line(&class_name, &sv.killer, &sv.world, &sv.saver, sv.angel);
        let hs = (12.0 * s).round();
        let room = (right - bw.max(ww) - 12.0 * s) - (r[0] + 60.0 * s + left);
        if ui.measure(&how, hs, false) > room {
            while how.chars().count() > 4 && ui.measure(&format!("{how}…"), hs, false) > room {
                how.pop();
            }
            how = format!("{}…", how.trim_end());
        }
        ui.label(&how, r[0] + 60.0 * s + left, r[1] + 25.0 * s, hs, false, color::TEXT_DIM);
    }

    /// `Graveyard`: the account's dead characters, newest first; each opens its fame summary.
    fn draw_graveyard(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let pad = 24.0 * s;
        let ts = (26.0 * s).round();
        let tw = ui.measure(tr("Graveyard"), ts, true);
        ui.label(tr("Graveyard"), (w - tw) / 2.0, pad, ts, true, color::TEXT);
        let graves: Vec<_> = self.list.as_ref().map_or_else(Vec::new, |l| l.news.iter().filter(|n| n.death_char_id().is_some()).cloned().collect());
        let list_r = [(w - 640.0 * s).max(16.0) / 2.0, pad + 56.0 * s, (640.0 * s).min(w - 32.0), h - pad * 2.0 - 124.0 * s];
        theme::panel(ui.renderer, list_r, s);
        if graves.is_empty() {
            let t = tr("No one has fallen yet.");
            let size = (16.0 * s).round();
            let tw = ui.measure(t, size, true);
            ui.label(t, list_r[0] + (list_r[2] - tw) / 2.0, list_r[1] + list_r[3] / 2.0, size, true, color::TEXT_DIM);
        }
        let now = web_time::SystemTime::now().duration_since(web_time::UNIX_EPOCH).map_or(0, |d| d.as_secs() as i64);
        let row_h = 58.0 * s;
        let fit = ((list_r[3] - 16.0 * s) / row_h).floor().max(1.0) as usize;
        for (i, g) in graves.iter().take(fit).enumerate() {
            let r = [list_r[0] + 8.0 * s, list_r[1] + 8.0 * s + i as f32 * row_h, list_r[2] - 16.0 * s, row_h - 6.0 * s];
            let over = inside(r, mouse);
            theme::fill(ui.renderer, r, 6.0 * s, 0xFFFFFF, if over { 0.08 } else if i % 2 == 0 { 0.03 } else { 0.0 });
            // A tombstone.
            let (gx, gy) = (r[0] + 14.0 * s, r[1] + 9.0 * s);
            theme::fill(ui.renderer, [gx, gy, 26.0 * s, 32.0 * s], 11.0 * s, color::TEXT_MUTED, 1.0);
            theme::fill(ui.renderer, [gx + 11.0 * s, gy + 7.0 * s, 4.0 * s, 16.0 * s], 1.0, color::BORDER, 1.0);
            theme::fill(ui.renderer, [gx + 6.0 * s, gy + 12.0 * s, 14.0 * s, 4.0 * s], 1.0, color::BORDER, 1.0);
            ui.label(&g.title, r[0] + 56.0 * s, r[1] + 7.0 * s, (16.0 * s).round(), true, color::TEXT);
            ui.label(&g.tagline, r[0] + 56.0 * s, r[1] + 29.0 * s, (13.0 * s).round(), false, color::ACCENT);
            let days = (now - g.date).max(0) / 86_400;
            let when = match days {
                0 => tr("today").to_owned(),
                1 => tr("yesterday").to_owned(),
                d => tn!(d, "{n} day ago|{n} days ago"),
            };
            let ws = (12.0 * s).round();
            let ww = ui.measure(&when, ws, false);
            ui.label(&when, r[0] + r[2] - ww - 14.0 * s, r[1] + (r[3] - ws * 1.22) / 2.0, ws, false, color::TEXT_MUTED);
            if let Some(id) = g.death_char_id() {
                self.targets.push((Target::Grave(id), r));
            }
        }
        self.button(ui, Target::Back, [(w - 140.0 * s) / 2.0, h - 66.0 * s, 140.0 * s, 40.0 * s], tr("Back"), Kind::Secondary, s, mouse);
    }

    /// `ServersScreen`: the world servers with how full each is; a click picks one and goes back
    /// to the characters.
    fn draw_servers(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let pad = 24.0 * s;
        let ts = (26.0 * s).round();
        let tw = ui.measure(tr("Servers"), ts, true);
        ui.label(tr("Servers"), (w - tw) / 2.0, pad, ts, true, color::TEXT);
        let servers = self.list.as_ref().map_or_else(Vec::new, |l| l.servers.clone());
        let list_r = [(w - 640.0 * s).max(16.0) / 2.0, pad + 56.0 * s, (640.0 * s).min(w - 32.0), h - pad * 2.0 - 124.0 * s];
        theme::panel(ui.renderer, list_r, s);
        if servers.is_empty() {
            let t = tr("The account server lists no world servers.");
            let size = (16.0 * s).round();
            let tw = ui.measure(t, size, true);
            ui.label(t, list_r[0] + (list_r[2] - tw) / 2.0, list_r[1] + list_r[3] / 2.0, size, true, color::TEXT_DIM);
        }
        let chosen = self.server.min(servers.len().saturating_sub(1));
        let row_h = 58.0 * s;
        let fit = ((list_r[3] - 16.0 * s) / row_h).floor().max(1.0) as usize;
        for (i, server) in servers.iter().take(fit).enumerate() {
            let r = [list_r[0] + 8.0 * s, list_r[1] + 8.0 * s + i as f32 * row_h, list_r[2] - 16.0 * s, row_h - 6.0 * s];
            let over = inside(r, mouse);
            let edge = if i == chosen { color::ACCENT } else if over { color::BORDER_HI } else { color::BORDER };
            theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (edge, 1.0), ((color::SLOT_TOP, if over { 0.95 } else { 0.8 }), (color::SLOT_BOTTOM, 0.9)));
            let ns = (18.0 * s).round();
            let name = if server.admin_only { tf!("{name} (admin)", name = server.name) } else { server.name.clone() };
            ui.label(&name, r[0] + 18.0 * s, r[1] + (r[3] - ns * 1.22) / 2.0, ns, true, color::TEXT);
            // As `ServerBox`: Full at 100%, Crowded from 66%, with the player count.
            let (status, c) = if server.usage >= 1.0 {
                (tr("server::Full"), color::DANGER)
            } else if server.usage >= 0.66 {
                (tr("server::Crowded"), 0xFC8642)
            } else {
                (tr("server::Normal"), color::GOOD)
            };
            let status = if server.usage_text.is_empty() { status.to_owned() } else { format!("{status} {}", server.usage_text) };
            let ss = (16.0 * s).round();
            let sw = ui.measure(&status, ss, true);
            ui.label(&status, r[0] + r[2] - sw - 18.0 * s, r[1] + (r[3] - ss * 1.22) / 2.0, ss, true, c);
            self.targets.push((Target::Server(i), r));
        }
        self.button(ui, Target::Back, [(w - 140.0 * s) / 2.0, h - 66.0 * s, 140.0 * s, 40.0 * s], tr("Back"), Kind::Secondary, s, mouse);
    }

    /// Account settings: change the password.
    fn draw_account(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64), now: i32) {
        let r = [(w - 380.0 * s) / 2.0, ((h - 420.0 * s) / 2.0).max(16.0), 380.0 * s, 420.0 * s];
        let [x, y, bw, bh] = r;
        theme::panel(ui.renderer, r, s);
        let pad = 28.0 * s;
        ui.label(tr("Account"), x + pad, y + 24.0 * s, (24.0 * s).round(), true, color::TEXT);
        let email = self.fields[EMAIL].text.clone();
        ui.label(&email, x + pad, y + 58.0 * s, (14.0 * s).round(), false, color::TEXT_DIM);
        let mut fy = y + 90.0 * s;
        fy = self.field(ui, PASSWORD, tr("Current password"), tr("Your password"), x + pad, fy, bw - 2.0 * pad, s, now);
        fy = self.field(ui, NEW_PASSWORD, tr("New password"), tr("At least 6 characters"), x + pad, fy, bw - 2.0 * pad, s, now);
        fy = self.field(ui, NEW_CONFIRM, tr("Confirm new password"), tr("Type it again"), x + pad, fy, bw - 2.0 * pad, s, now);
        let half = (bw - 2.0 * pad - 10.0 * s) / 2.0;
        self.button(ui, Target::Back, [x + pad, fy + 4.0 * s, half, 42.0 * s], tr("Back"), Kind::Secondary, s, mouse);
        self.button(ui, Target::SavePassword, [x + pad + half + 10.0 * s, fy + 4.0 * s, half, 42.0 * s], tr("Change password"), Kind::Primary, s, mouse);
        let size = (14.0 * s).round().max(9.0);
        match self.list.as_ref().filter(|l| l.discord_offered).map(|l| l.discord.clone()) {
            Some(None) => self.link(ui, Target::ToDiscord, x + bw / 2.0, y + bh - 40.0 * s, tr("Free Potion of Maxy:  "), tr("Link Discord"), size, mouse),
            Some(Some(name)) => self.link(ui, Target::ToDiscord, x + bw / 2.0, y + bh - 40.0 * s, &tf!("Discord: {name}  ", name), tr("Manage"), size, mouse),
            None => {}
        }
        self.message_line(ui, x + bw / 2.0, y + bh + 16.0 * s, bw, s);
    }

    /// Linking the account to a Discord account. Not linked: what it's for, then the code to give
    /// the Discord bot (the app asks for the character list every few seconds while it shows, so
    /// the screen changes once the bot has taken it). Linked: who to, and Unlink.
    fn draw_discord(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let Some(linked) = self.list.as_ref().map(|l| l.discord.clone()) else { return };
        let bw = (470.0 * s).min(w - 24.0);
        let pad = 28.0 * s;
        let inner = bw - 2.0 * pad;
        let size = (15.0 * s).round().max(9.0);
        let line_h = size * 1.4;
        let command = self.discord_code.as_deref().filter(|_| linked.is_none()).map(link_command);
        let (title, paragraphs, after): (&str, Vec<String>, Vec<String>) = match (&linked, &command) {
            (Some(name), _) => (
                tr("Discord"),
                vec![tf!("Linked to {name}.", name), tr("Lost your password? Type /resetpassword in the Do Damage Discord to get a new one.").to_owned()],
                Vec::new(),
            ),
            (None, None) => (
                tr("Link your Discord"),
                vec![
                    tr("Link this account to your Discord account and a Potion of Maxy goes into your vault's gift chest.").to_owned(),
                    tr("If you ever lose your password, the Discord bot gives you a new one.").to_owned(),
                ],
                Vec::new(),
            ),
            (None, Some(_)) => (
                tr("Link your Discord"),
                vec![tf!("1. Join the Do Damage Discord: {invite}", invite = DISCORD_INVITE), tr("2. There, type this command:").to_owned()],
                vec![tr("The code works for 10 minutes. This screen changes once you're linked.").to_owned()],
            ),
        };
        let before: Vec<Vec<String>> = paragraphs.iter().map(|p| wrap(ui, p, size, inner)).collect();
        let after: Vec<Vec<String>> = after.iter().map(|p| wrap(ui, p, size, inner)).collect();
        let para_h = |ps: &[Vec<String>]| ps.iter().map(|l| l.len() as f32 * line_h + 8.0 * s).sum::<f32>();
        let box_h = if command.is_some() { 58.0 * s + 12.0 * s } else { 0.0 };
        let bh = 70.0 * s + para_h(&before) + box_h + para_h(&after) + 12.0 * s + 42.0 * s + 26.0 * s;
        let r = [(w - bw) / 2.0, ((h - bh) / 2.0).max(16.0), bw, bh];
        let [x, y, ..] = r;
        theme::panel(ui.renderer, r, s);
        ui.label(title, x + pad, y + 24.0 * s, (24.0 * s).round(), true, color::TEXT);
        let mut ty = y + 70.0 * s;
        let text = |ui: &mut Ui, ps: &[Vec<String>], ty: &mut f32| {
            for lines in ps {
                for line in lines {
                    ui.label(line, x + pad, *ty, size, false, color::TEXT_DIM);
                    *ty += line_h;
                }
                *ty += 8.0 * s;
            }
        };
        text(ui, &before, &mut ty);
        if let Some(command) = &command {
            // The command, large, in a box of its own: it's read off here and typed there.
            let cr = [x + pad, ty + 2.0 * s, inner, 54.0 * s];
            ui.field_box(cr, true, s);
            let cs = ui.fit_size(command, inner - 24.0 * s, (26.0 * s).round(), true);
            let cw = ui.measure(command, cs, true);
            ui.label(command, cr[0] + (inner - cw) / 2.0, cr[1] + (cr[3] - cs * 1.22) / 2.0, cs, true, color::ACCENT_HI);
            ty += box_h;
        }
        text(ui, &after, &mut ty);
        let by = y + bh - 26.0 * s - 42.0 * s;
        let gap = 10.0 * s;
        let buttons: Vec<(Target, &str, Kind)> = match (&linked, &command) {
            (Some(_), _) => vec![(Target::Back, tr("Back"), Kind::Secondary), (Target::DiscordUnlink, tr("Unlink"), Kind::Danger)],
            (None, None) => vec![(Target::Back, tr("Back"), Kind::Secondary), (Target::DiscordCode, tr("Get a code"), Kind::Primary)],
            (None, Some(_)) => vec![
                (Target::Back, tr("Back"), Kind::Secondary),
                (Target::DiscordCopy, tr("Copy command"), Kind::Secondary),
                (Target::DiscordOpen, tr("Open Discord"), Kind::Primary),
            ],
        };
        let each = (inner - gap * (buttons.len() - 1) as f32) / buttons.len() as f32;
        for (i, (target, label, kind)) in buttons.into_iter().enumerate() {
            self.button(ui, target, [x + pad + i as f32 * (each + gap), by, each, 42.0 * s], label, kind, s, mouse);
        }
        self.message_line(ui, x + bw / 2.0, y + bh + 16.0 * s, bw, s);
    }

    /// `FameView`: the dead character, how their fame was counted, and some of what they did.
    /// The death spin's next step: to the end while the reel turns, else on to the fame summary.
    fn spin_next(&mut self) {
        if self.spin_start.is_some() && !self.spin_landed {
            self.spin_skipped = true;
        } else {
            self.show(Screen::Death);
        }
    }

    /// The death spin: the reel scrolls past the tier's prizes and slows onto what was won (the
    /// server chose it and put it in the Gift Chest already; this only shows it).
    fn draw_spin(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let Some(sum) = self.death.clone() else {
            self.show(Screen::Chars);
            return;
        };
        let Some(spin) = sum.spin.clone() else {
            self.show(Screen::Death);
            return;
        };
        let now = ui_time();
        let start = *self.spin_start.get_or_insert(now);
        let u = if self.spin_skipped { 1.0 } else { ((now - start) as f32 / SPIN_MS).clamp(0.0, 1.0) };
        let landed = u >= 1.0;
        let stop = spin.stop as f32;
        let from = stop.min(2.0);
        // fast, then a long slow-down onto the prize
        let pos = from + (stop - from) * (1.0 - (1.0 - u).powi(4));
        let under = (pos + 0.5).floor() as i32;
        if under != self.spin_slot && !landed {
            self.spin_slot = under;
            self.sounds.push("inventory_move_item");
        }
        if landed && !self.spin_landed {
            self.spin_landed = true;
            self.sounds.push(if spin.rarity >= 3 { "level_up" } else { "loot_appears" });
        }

        let pw = (680.0 * s).min(w - 32.0 * s);
        let ph = (if sum.kept.is_empty() { 470.0 } else { 550.0 } * s).min(h - 32.0 * s);
        let r = [(w - pw) / 2.0, (h - ph) / 2.0, pw, ph];
        theme::panel(ui.renderer, r, s);
        let pad = 28.0 * s;
        let tier = SPIN_TIERS.get(spin.tier as usize).copied().unwrap_or(SPIN_TIERS[0]);
        ui.label(tr("Death Spin"), r[0] + pad, r[1] + 20.0 * s, (30.0 * s).round(), true, color::GOLD);
        // the tier, as a pill on the right
        let size = (14.0 * s).round();
        let text = tf!("{tier} tier", tier = tr(tier.0));
        let tw = ui.measure(&text, size, true);
        let pill = [r[0] + r[2] - pad - tw - 24.0 * s, r[1] + 24.0 * s, tw + 24.0 * s, size * 2.0];
        theme::fill(ui.renderer, pill, pill[3] / 2.0, tier.3, 0.16);
        ui.label(&text, pill[0] + 12.0 * s, pill[1] + (pill[3] - size * 1.25) / 2.0, size, true, tier.3);
        let line = tf!("{fame} base fame earned a {tier} spin. The more fame, the better the odds.", fame = sum.base_fame, tier = tr(tier.0));
        ui.label(&line, r[0] + pad, r[1] + 64.0 * s, (14.0 * s).round(), false, color::TEXT_DIM);
        // the tier's odds of each rarity, as chips smaller when they wouldn't fit
        let small = (12.0 * s).round();
        let chips: Vec<(usize, String)> = tier.2.iter().enumerate().filter(|(_, &odds)| odds > 0).map(|(i, &odds)| {
            // out of 1000: "15%", or "0.2%" for the rare ones
            let pct = if odds % 10 == 0 { format!("{}", odds / 10) } else { format!("{:.1}", odds as f32 / 10.0) };
            (i, tf!("{rarity} {pct}%", rarity = tr(RARITIES[i].0), pct))
        }).collect();
        let wide: f32 = chips.iter().map(|(_, t)| ui.measure(t, small, true) + 36.0 * s).sum();
        let room = r[2] - 2.0 * pad;
        let chip_size = if wide > room { (small * room / wide).floor() } else { small };
        let mut x = r[0] + pad;
        for (i, text) in chips {
            let small = chip_size;
            let tw = ui.measure(&text, small, true);
            let chip = [x, r[1] + 92.0 * s, tw + 30.0 * s, small * 1.9];
            theme::fill(ui.renderer, chip, chip[3] / 2.0, color::CHIP, 1.0);
            let d = 7.0 * s;
            theme::fill(ui.renderer, [chip[0] + 9.0 * s, chip[1] + (chip[3] - d) / 2.0, d, d], d / 2.0, RARITIES[i].1, 1.0);
            ui.label(&text, chip[0] + 21.0 * s, chip[1] + (chip[3] - small * 1.25) / 2.0, small, true, color::TEXT);
            x += chip[2] + 6.0 * s;
        }

        // The reel: slots fade towards the ends, the marker in the middle.
        let track = [r[0] + pad, r[1] + 134.0 * s, r[2] - 2.0 * pad, 118.0 * s];
        theme::rounded(ui.renderer, track, 12.0 * s, (color::INSET_TOP, 1.0), (color::INSET_BOTTOM, 1.0));
        let side = 84.0 * s;
        let step = side + 12.0 * s;
        let (cx, cy) = (track[0] + track[2] / 2.0, track[1] + track[3] / 2.0);
        let half = track[2] / 2.0 - side / 2.0 - 8.0 * s;
        let pulse = 0.5 + 0.5 * (now as f32 / 260.0).sin();
        let mut hovered = None;
        for (i, &(item, rarity)) in spin.reel.iter().enumerate() {
            let dx = (i as f32 - pos) * step;
            if dx.abs() > half {
                continue;
            }
            let k = dx.abs() / half;
            let won = landed && i == spin.stop;
            let alpha = if landed && !won { 0.45 * (1.0 - k * k) } else { 1.0 - k * k * 0.85 };
            let rc = rarity_color(rarity);
            let sr = [cx + dx - side / 2.0, cy - side / 2.0, side, side];
            if won {
                let g = 6.0 * s + 4.0 * s * pulse;
                theme::fill(ui.renderer, [sr[0] - g, sr[1] - g, side + 2.0 * g, side + 2.0 * g], 12.0 * s + g, rc, 0.22 + 0.18 * pulse);
            }
            theme::rounded(ui.renderer, sr, 9.0 * s, (theme::shade(rc, -0.62), alpha), (color::SLOT_BOTTOM, alpha));
            theme::fill(ui.renderer, [sr[0] + 8.0 * s, sr[1] + side - 7.0 * s, side - 16.0 * s, 3.0 * s], 1.5 * s, rc, alpha);
            ui.item_icon_faded(item, 80, sr[0] + side / 2.0, sr[1] + side / 2.0 - 3.0 * s, s * 1.4, alpha);
            if alpha > 0.4 && inside(sr, mouse) {
                hovered = Some(item);
            }
        }
        for y in [track[1] - 9.0 * s, track[1] + track[3] - 9.0 * s] {
            theme::fill(ui.renderer, [cx - 2.0 * s, y, 4.0 * s, 18.0 * s], 2.0 * s, color::GOLD, 0.95);
        }

        // What it landed on.
        let mut y = track[1] + track[3] + 26.0 * s;
        if landed {
            let rc = rarity_color(spin.rarity);
            let name = tr(RARITIES.get(spin.rarity as usize).map_or(mark("Prize"), |r| r.0));
            if spin.rarity >= 3 {
                // stars turning round the prize
                for j in 0..6 {
                    let a = j as f32 / 6.0 * std::f32::consts::TAU + now as f32 / 900.0;
                    let rad = side * 0.82;
                    let twinkle = 3.5 * s + 2.5 * s * (now as f32 / 180.0 + j as f32).sin().abs();
                    theme::star(ui.renderer, cx + rad * a.cos(), cy + rad * a.sin(), twinkle, rc);
                }
            }
            let big = (24.0 * s).round();
            let head = tf!("{rarity}!", rarity = name.to_uppercase());
            let hw = ui.measure(&head, big, true);
            ui.label(&head, cx - hw / 2.0, y, big, true, rc);
            y += big * 1.5;
            let item = ui.data.objects.get(&(spin.prize as u16)).map_or_else(|| tr("a prize").to_owned(), |d| d.display_id.clone());
            let mid = (18.0 * s).round();
            let iw = ui.measure(&item, mid, true);
            ui.label(&item, cx - iw / 2.0, y, mid, true, color::TEXT);
            y += mid * 1.6;
            let note = tr("It's in your Gift Chest: collect it from your vault.");
            let nw = ui.measure(note, small, false);
            ui.label(note, cx - nw / 2.0, y, small, false, color::TEXT_DIM);
            // and what it got back of what it died with
            if !sum.kept.is_empty() {
                y += small * 2.4;
                let n = sum.kept.len();
                let text = tn!(n, "Your fame also saved one of your items:|Your fame also saved {n} of your items:");
                let tw = ui.measure(&text, (14.0 * s).round(), true);
                ui.label(&text, cx - tw / 2.0, y, (14.0 * s).round(), true, color::GOOD);
                y += 24.0 * s;
                let gap = 4.0 * s;
                let side = (34.0 * s).min((r[2] - 2.0 * pad + gap) / n as f32 - gap);
                let rw = n as f32 * (side + gap) - gap;
                for (k, &item) in sum.kept.iter().enumerate() {
                    let sr = [cx - rw / 2.0 + k as f32 * (side + gap), y, side, side];
                    ui.slot_box(sr, tier_edge(ui.data, item), false, s);
                    ui.item_icon(item, 80, sr[0] + side / 2.0, sr[1] + side / 2.0, s * 0.72);
                    if inside(sr, mouse) {
                        hovered = Some(item);
                    }
                }
            }
        } else {
            let text = tr("Spinning…");
            let size = (16.0 * s).round();
            let tw = ui.measure(text, size, true);
            ui.label(text, cx - tw / 2.0, y + 10.0 * s, size, true, color::TEXT_MUTED);
        }
        // the next tier, to aim for
        if let Some(next) = SPIN_TIERS.get(spin.tier as usize + 1) {
            let text = tf!("Next tier: {tier} at {fame} base fame", tier = tr(next.0), fame = next.1);
            let tw = ui.measure(&text, small, false);
            ui.label(&text, cx - tw / 2.0, r[1] + r[3] - 92.0 * s, small, false, color::TEXT_MUTED);
        }
        let (label, kind) = if landed { (tr("Continue"), Kind::Primary) } else { (tr("Skip"), Kind::Secondary) };
        self.button(ui, Target::Back, [r[0] + (r[2] - 180.0 * s) / 2.0, r[1] + r[3] - 62.0 * s, 180.0 * s, 42.0 * s], label, kind, s, mouse);
        if let Some(item) = hovered {
            let lay = crate::hud::Layout::new(w as u32, h as u32);
            let lines = crate::hud::item_tooltip(ui.data, item, None, crate::hud::SlotKind::Shop);
            crate::hud::draw_tooltip(ui, &lay, &lines, Some(item), tier_edge(ui.data, item), mouse);
        }
    }

    fn draw_death(&mut self, ui: &mut Ui, w: f32, h: f32, s: f32, mouse: (f64, f64)) {
        let Some(sum) = self.death.clone() else {
            self.show(Screen::Chars);
            return;
        };
        let now = ui_time();
        let start = *self.death_start.get_or_insert(now);
        let t = if self.death_skipped { i32::MAX / 2 } else { now - start };
        // in from a little below
        let rise = 1.0 - (1.0 - (t as f32 / 380.0).clamp(0.0, 1.0)).powi(3);
        // As tall as what it shows (the window's height at most), in the middle.
        let items_h = if sum.equipment.is_empty() {
            0.0
        } else {
            let rows = if sum.equipment.iter().skip(12).any(|&t| t > 0) { 2.0 } else { 1.0 };
            rows * 38.0 * s + 8.0 * s
        };
        let extras_h = if sum.spin.is_some() { 40.0 * s } else { 0.0 } + if sum.kept.is_empty() { 0.0 } else { 40.0 * s };
        let fame_h = (1 + sum.bonuses.len().min(12)) as f32 * (15.0 * s).round() * 1.45;
        let ph = (96.0 * s + items_h + extras_h + fame_h + 236.0 * s).min(h - 60.0 * s);
        let r = [(w - 520.0 * s) / 2.0, (h - ph) / 2.0 + 22.0 * s * (1.0 - rise), 520.0 * s, ph];
        theme::panel(ui.renderer, r, s);
        let class = ui.data.objects.get(&sum.object_type);
        let pad = 28.0 * s;
        let head = if self.death_from_graveyard || self.death_from_legends { tr("In memory") } else { tr("You died") };
        ui.label(head, r[0] + pad, r[1] + 20.0 * s, (30.0 * s).round(), true, color::DANGER);
        let who = tf!(
            "{class}, level {level}, killed by {by}",
            class = class.map_or(tr("Your character"), |d| d.display_id.as_str()),
            level = sum.level,
            by = if sum.killed_by.is_empty() { tr("something") } else { &sum.killed_by }
        );
        ui.label(&who, r[0] + pad, r[1] + 62.0 * s, (15.0 * s).round(), false, color::TEXT_DIM);
        if let Some(d) = class {
            portrait(ui, d, 0, 0, r[0] + r[2] - 70.0 * s, r[1] + 50.0 * s, s * 1.6);
        }
        // What it carried: its equipment, a gap, its inventory, and under them the backpack when
        // it had anything there; the mouse over an item shows its tooltip.
        let mut y = r[1] + 96.0 * s;
        let mut hovered = None;
        if !sum.equipment.is_empty() {
            let side = 34.0 * s;
            let gap = 4.0 * s;
            let rows: Vec<Vec<usize>> = {
                let mut rows = vec![(0..12).collect::<Vec<_>>()];
                if sum.equipment.iter().skip(12).any(|&t| t > 0) {
                    rows.push((12..sum.equipment.len().min(20)).collect());
                }
                rows
            };
            for (n, row) in rows.iter().enumerate() {
                for (k, &slot) in row.iter().enumerate() {
                    // the equipment apart from the inventory; the backpack lines up under it
                    let extra = if n == 0 && k >= 4 { 10.0 * s } else if n > 0 { 4.0 * (side + gap) + 10.0 * s } else { 0.0 };
                    let sr = [r[0] + pad + extra + k as f32 * (side + gap), y, side, side];
                    let item = sum.equipment.get(slot).copied().unwrap_or(-1);
                    ui.slot_box(sr, if item > 0 { tier_edge(ui.data, item) } else { None }, false, s);
                    if item > 0 {
                        ui.item_icon(item, 80, sr[0] + side / 2.0, sr[1] + side / 2.0, s * 0.72);
                        crate::hud::draw_data_marks(ui, sum.item_datas.get(slot).map_or("", String::as_str), sr, s);
                        if inside(sr, mouse) {
                            hovered = Some(item);
                        }
                    }
                }
                y += side + gap;
            }
            y += 8.0 * s;
        }
        // What its death spin won.
        if let Some(spin) = &sum.spin {
            let side = 30.0 * s;
            let rc = rarity_color(spin.rarity);
            let sr = [r[0] + pad, y, side, side];
            ui.slot_box(sr, Some(rc), false, s);
            ui.item_icon(spin.prize, 80, sr[0] + side / 2.0, sr[1] + side / 2.0, s * 0.64);
            if inside(sr, mouse) {
                hovered = Some(spin.prize);
            }
            let item = ui.data.objects.get(&(spin.prize as u16)).map_or_else(|| tr("a prize").to_owned(), |d| d.display_id.clone());
            let rarity = RARITIES.get(spin.rarity as usize).map_or("", |r| tr(r.0));
            let size = (14.0 * s).round();
            let lead = tr("Death spin: ");
            let lw = ui.measure(lead, size, false);
            let ty = y + (side - size * 1.25) / 2.0;
            ui.label(lead, sr[0] + side + 10.0 * s, ty, size, false, color::TEXT_DIM);
            ui.label(&tf!("{rarity} {item}", rarity, item), sr[0] + side + 10.0 * s + lw, ty, size, true, rc);
            y += side + 10.0 * s;
        }
        // What it got back of what it carried.
        if !sum.kept.is_empty() {
            let side = 30.0 * s;
            let size = (14.0 * s).round();
            let lead = tr("Got back: ");
            let lw = ui.measure(lead, size, false);
            ui.label(lead, r[0] + pad, y + (30.0 * s - size * 1.25) / 2.0, size, false, color::TEXT_DIM);
            let n = sum.kept.len() as f32;
            let side = side.min((r[2] - 2.0 * pad - lw + 4.0 * s) / n - 4.0 * s);
            for (k, &item) in sum.kept.iter().enumerate() {
                let sr = [r[0] + pad + lw + k as f32 * (side + 4.0 * s), y, side, side];
                ui.slot_box(sr, tier_edge(ui.data, item), false, s);
                ui.item_icon(item, 80, sr[0] + side / 2.0, sr[1] + side / 2.0, s * 0.64);
                if inside(sr, mouse) {
                    hovered = Some(item);
                }
            }
            y += side + 10.0 * s;
        }
        // The fame: base, the bonuses, the total.
        let size = (15.0 * s).round();
        let row = |ui: &mut Ui, label: &str, value: String, c: u32, bold: bool, y: &mut f32| {
            ui.label(label, r[0] + pad, *y, size, bold, color::TEXT_DIM);
            let vw = ui.measure(&value, size, true);
            ui.label(&value, r[0] + r[2] - pad - vw, *y, size, true, c);
            *y += size * 1.45;
        };
        let room = ((r[1] + r[3] - 230.0 * s - y) / (size * 1.45)).floor().max(0.0) as usize;
        let bonuses = room.min(12).min(sum.bonuses.len());
        let rows = 1 + bonuses;
        let shown = ((t - DEATH_ROWS_FROM) / DEATH_ROW_MS + 1).clamp(0, rows as i32) as usize;
        if shown > self.death_rows {
            if !self.death_skipped {
                self.sounds.push("inventory_move_item");
            }
            self.death_rows = shown;
        }
        let top = y;
        if shown > 0 {
            row(ui, tr("Base fame"), sum.base_fame.to_string(), color::TEXT, false, &mut y);
        }
        for (desc, fame) in sum.bonuses.iter().take(shown.saturating_sub(1)) {
            row(ui, desc, format!("+{fame}"), color::GOOD, false, &mut y);
        }
        // the room the rows still to come will take
        y = top + rows as f32 * size * 1.45;
        theme::fill(ui.renderer, [r[0] + pad, y + 2.0 * s, r[2] - 2.0 * pad, s.max(1.0)], 0.0, color::BORDER, 1.0);
        y += 10.0 * s;
        let big = (20.0 * s).round();
        ui.label(tr("Total fame"), r[0] + pad, y, big, true, color::TEXT);
        let count_from = DEATH_ROWS_FROM + rows as i32 * DEATH_ROW_MS;
        let u = ((t - count_from) as f32 / DEATH_COUNT_MS).clamp(0.0, 1.0);
        let counted = u >= 1.0;
        if counted && !self.death_counted {
            self.death_counted = true;
            if !self.death_skipped && sum.total_fame > 0 {
                self.sounds.push("loot_appears");
            }
        }
        let value = (sum.total_fame as f64 * (1.0 - (1.0 - u as f64).powi(3))).round() as i64;
        let total = value.to_string();
        let tw = ui.measure(&total, big, true);
        let (tx, ty) = (r[0] + r[2] - pad - tw, y);
        if counted {
            // a glow round the total once it's in, fading
            let since = (t - count_from - DEATH_COUNT_MS as i32) as f32;
            let glow = (1.0 - since / 900.0).clamp(0.0, 1.0);
            if glow > 0.0 {
                let g = 6.0 * s * (1.0 + (1.0 - glow));
                theme::fill(ui.renderer, [tx - g, ty - g * 0.6, tw + 2.0 * g, big * 1.3 + g * 1.2], big * 0.6, color::ACCENT, 0.22 * glow);
            }
        }
        ui.label(&total, tx, ty, big, true, if counted { color::ACCENT } else { color::ACCENT_HI });
        y += big * 1.8;
        // A few of the stats.
        let stat = |k: &str| sum.stats.iter().find(|(n, _)| n == k).map_or(0, |(_, v)| *v);
        let shots = stat("Shots");
        let accuracy = if shots > 0 { format!("{}%", stat("ShotsThatDamage") * 100 / shots) } else { "-".into() };
        let stats = [
            (tr("Monsters killed"), stat("MonsterKills").to_string()),
            (tr("Gods killed"), stat("GodKills").to_string()),
            (tr("Accuracy"), accuracy),
            (tr("Quests completed"), stat("QuestsCompleted").to_string()),
            (tr("Tiles uncovered"), stat("TilesUncovered").to_string()),
            (tr("Minutes played"), stat("MinutesActive").to_string()),
        ];
        let small = (13.0 * s).round();
        let colw = (r[2] - 2.0 * pad) / 2.0;
        for (i, (label, value)) in stats.iter().enumerate() {
            let x = r[0] + pad + (i % 2) as f32 * colw;
            let yy = y + (i / 2) as f32 * small * 1.6;
            if yy + small > r[1] + r[3] - 70.0 * s {
                break;
            }
            ui.label(label, x, yy, small, false, color::TEXT_MUTED);
            let vw = ui.measure(value, small, true);
            ui.label(value, x + colw - vw - 16.0 * s, yy, small, true, color::TEXT);
        }
        let (label, kind) = if self.death_counted { (tr("Continue"), Kind::Primary) } else { (tr("Skip"), Kind::Secondary) };
        // with Watch replay beside it, once asked for
        let (bw, gap) = (180.0 * s, 12.0 * s);
        let by = r[1] + r[3] - 60.0 * s;
        if self.replay == ReplayState::None {
            self.button(ui, Target::Back, [r[0] + (r[2] - bw) / 2.0, by, bw, 42.0 * s], label, kind, s, mouse);
        } else {
            let x = r[0] + (r[2] - 2.0 * bw - gap) / 2.0;
            let rb = [x, by, bw, 42.0 * s];
            match self.replay {
                ReplayState::Ready => self.button(ui, Target::WatchReplay, rb, tr("Watch replay"), Kind::Secondary, s, mouse),
                ReplayState::Loading => ui.button(rb, tr("Loading the replay…"), Kind::Secondary, false, s),
                _ => ui.button(rb, tr("No replay kept"), Kind::Secondary, false, s),
            }
            self.button(ui, Target::Back, [x + bw + gap, by, bw, 42.0 * s], label, kind, s, mouse);
        }
        if let Some(item) = hovered {
            let lay = crate::hud::Layout::new(w as u32, h as u32);
            let lines = crate::hud::item_tooltip(ui.data, item, None, crate::hud::SlotKind::Shop);
            crate::hud::draw_tooltip(ui, &lay, &lines, Some(item), tier_edge(ui.data, item), mouse);
        }
    }
}

/// A row of the Legends screen: a legend, or one of Recent Deaths.
struct LegendRow {
    name: String,
    object_type: u16,
    tex1: i32,
    tex2: i32,
    skin: i32,
    equipment: Vec<i32>,
    item_datas: Vec<String>,
    total_fame: i32,
    /// A death's level, killer, world and seconds ago.
    death: Option<(i32, String, String, i64)>,
    /// A death saved's.
    saved: Option<SavedRow>,
    target: Option<Target>,
}

/// What a row of Deaths Saved shows beyond a death's.
struct SavedRow {
    id: i64,
    level: i32,
    maxed: i32,
    killer: String,
    world: String,
    saver_type: u16,
    saver: String,
    angel: bool,
    blow: i32,
    hp_before: i32,
    replay: bool,
    ago: i64,
}

/// How a death was saved, in words: "Wizard · saved from Oryx in Realm by Amulet of Life" (the
/// class left out when empty).
pub fn saved_line(class: &str, killer: &str, world: &str, saver: &str, angel: bool) -> String {
    let by = if killer.is_empty() { tr("something") } else { killer };
    let saver = if saver.is_empty() { tr("an amulet") } else { saver };
    let how = match (world.is_empty(), angel) {
        (true, false) => tf!("saved from {by} by {saver}", by, saver),
        (false, false) => tf!("saved from {by} in {world} by {saver}", by, world, saver),
        (true, true) => tf!("saved from {by} by the Guardian Angel of {saver}", by, saver),
        (false, true) => tf!("saved from {by} in {world} by the Guardian Angel of {saver}", by, world, saver),
    };
    if class.is_empty() { how } else { format!("{class} · {how}") }
}

impl LegendRow {
    fn legend(l: &Legend) -> Self {
        LegendRow {
            name: l.name.clone(),
            object_type: l.object_type,
            tex1: l.tex1,
            tex2: l.tex2,
            skin: l.skin,
            equipment: l.equipment.clone(),
            item_datas: l.item_datas.clone(),
            total_fame: l.total_fame,
            death: None,
            saved: None,
            target: None,
        }
    }

    fn saved(d: &SavedDeath) -> Self {
        LegendRow {
            name: d.name.clone(),
            object_type: d.object_type,
            tex1: d.tex1,
            tex2: d.tex2,
            skin: d.skin,
            equipment: Vec::new(),
            item_datas: Vec::new(),
            total_fame: d.fame,
            death: None,
            saved: Some(SavedRow {
                id: d.id,
                level: d.level,
                maxed: d.maxed,
                killer: d.killer.clone(),
                world: d.world.clone(),
                saver_type: d.saver_type,
                saver: d.saver.clone(),
                angel: d.angel,
                blow: d.blow,
                hp_before: d.hp_before,
                replay: d.replay,
                ago: d.ago,
            }),
            // without a replay there's nothing to open
            target: d.replay.then_some(Target::Saved(d.id)),
        }
    }

    fn death(d: &RecentDeath) -> Self {
        LegendRow {
            name: d.name.clone(),
            object_type: d.object_type,
            tex1: d.tex1,
            tex2: d.tex2,
            skin: d.skin,
            equipment: Vec::new(),
            item_datas: Vec::new(),
            total_fame: d.total_fame,
            death: Some((d.level, d.killer.clone(), d.world.clone(), d.ago)),
            saved: None,
            target: Some(Target::Fallen(d.account_id, d.char_id)),
        }
    }
}

/// How long ago, from seconds: "just now", "5 min ago", "3 h ago", "2 days ago".
pub(crate) fn time_ago(secs: i64) -> String {
    match secs.max(0) {
        0..=59 => tr("just now").into(),
        s @ 60..=3599 => tf!("{n} min ago", n = s / 60),
        s @ 3600..=86_399 => tf!("{n} h ago", n = s / 3600),
        s if s < 2 * 86_400 => tr("yesterday").into(),
        s => tn!(s / 86_400, "{n} day ago|{n} days ago"),
    }
}

/// Over the sky: darker behind lists, so they read easily, and a little darker at the top.
fn draw_shade(ui: &mut Ui, w: f32, h: f32, screen: Screen) {
    let dark = match screen {
        Screen::Home | Screen::Login | Screen::Register | Screen::Busy => 0.0,
        Screen::Death | Screen::Spin => 0.6,
        _ => 0.4,
    };
    if dark > 0.0 {
        ui.rect(0.0, 0.0, w, h, color::BACKGROUND, dark);
    }
    theme::rounded(ui.renderer, [0.0, 0.0, w, h * 0.2], 0.0, (0x000000, 0.35), (0x000000, 0.0));
}

/// The game's name in pixel letters with a line under it, as the website's heading: in the
/// space left of `card_x` (the sign-in card) on a wide window, else across the top.
fn draw_logo(ui: &mut Ui, w: f32, h: f32, s: f32, card_x: f32) {
    let name = crate::TITLE;
    let tagline = tr("A Realm of the Mad God private server");
    let wide = w >= 1.3 * h && card_x < w;
    let (cx, room, top) = if wide {
        (card_x / 2.0, card_x - 64.0 * s, h * 0.3)
    } else if card_x < w {
        (w / 2.0, w * 0.86, h * 0.1)
    } else {
        (w / 2.0, w * 0.7, h * 0.3)
    };
    let cell = (room / sky::logo_width(name, 1.0)).min(10.0 * s).floor().max(2.0);
    let small = (11.0 * s).round().max(9.0);
    let over = tr("ENTER");
    let ow = ui.measure(over, small, true);
    ui.label(over, cx - ow / 2.0, top - small * 2.0, small, true, color::TEXT_DIM);
    let lh = sky::logo(ui, name, cx, top, cell);
    let size = (16.0 * s).round().max(10.0);
    let tw = ui.measure(tagline, size, false);
    ui.label(tagline, cx - tw / 2.0, top + lh + 8.0 * s, size, false, color::TEXT);
}

/// `text` broken into lines no wider than `max_w` (bold), at spaces where it can, else
/// anywhere (a long address).
pub(crate) fn wrap(ui: &mut Ui, text: &str, size: f32, max_w: f32) -> Vec<String> {
    let mut lines = Vec::new();
    let mut line = String::new();
    let text = text.split_ascii_whitespace().collect::<Vec<_>>().join(" ");
    for (gap, word) in crate::text::words(&text) {
        let next = if line.is_empty() { word.to_owned() } else { format!("{line}{gap}{word}") };
        if ui.measure(&next, size, true) <= max_w || line.is_empty() && ui.measure(word, size, true) <= max_w {
            line = next;
            continue;
        }
        if !line.is_empty() {
            lines.push(std::mem::take(&mut line));
        }
        // A word wider than the line on its own: cut it.
        for c in word.chars() {
            line.push(c);
            if ui.measure(&line, size, true) > max_w && line.chars().count() > 1 {
                line.pop();
                lines.push(std::mem::replace(&mut line, c.to_string()));
            }
        }
    }
    if !line.is_empty() || lines.is_empty() {
        lines.push(line);
    }
    lines
}

/// The fame summary: when its first row comes (ms after it shows), the time between rows, and
/// how long the total takes to count up.
const DEATH_ROWS_FROM: i32 = 350;
const DEATH_ROW_MS: i32 = 110;
const DEATH_COUNT_MS: f32 = 1000.0;

/// How long the death spin's reel turns, in ms.
const SPIN_MS: f32 = 6500.0;

/// The death spin's tiers, as the world server has them (`Player.DeathSpinTiers`): name, base
/// fame from, the chances of each rarity (out of 1000), colour.
const SPIN_TIERS: [(&str, i32, [i32; 6], u32); 6] = [
    (mark("Bronze"), 20, [550, 330, 98, 20, 0, 2], 0xD08A4E),
    (mark("Silver"), 150, [300, 400, 226, 60, 10, 4], 0xC9CED8),
    (mark("metal::Gold"), 500, [100, 320, 395, 150, 27, 8], color::GOLD),
    (mark("Platinum"), 1500, [0, 150, 445, 330, 60, 15], 0x7FE3D8),
    (mark("Diamond"), 4000, [0, 0, 345, 500, 130, 25], 0x8FD3FF),
    (mark("Mythic"), 10000, [0, 0, 145, 550, 265, 40], 0xFF5AA0),
];

/// The prizes' rarities and their colours.
pub(crate) const RARITIES: [(&str, u32); 6] = [
    (mark("Common"), color::TEXT_DIM),
    (mark("Uncommon"), color::GOOD),
    (mark("Rare"), 0x4FA3FF),
    (mark("Epic"), 0xB86BFF),
    (mark("Legendary"), color::GOLD),
    // white, as a white bag
    (mark("Divine"), 0xFFFFFF),
];

pub(crate) fn rarity_color(rarity: i32) -> u32 {
    RARITIES.get(rarity as usize).map_or(color::TEXT_DIM, |r| r.1)
}

pub(crate) fn ui_time() -> i32 {
    thread_local!(static START: web_time::Instant = web_time::Instant::now());
    START.with(|t| t.elapsed().as_millis() as i32)
}

/// Dots chasing round a circle.
fn spinner(ui: &mut Ui, cx: f32, cy: f32, radius: f32, now: i32, s: f32) {
    const DOTS: i32 = 10;
    let head = (now / 90) % DOTS;
    for i in 0..DOTS {
        let a = i as f32 / DOTS as f32 * std::f32::consts::TAU - std::f32::consts::FRAC_PI_2;
        let age = (head - i).rem_euclid(DOTS) as f32 / DOTS as f32;
        let d = 5.0 * s;
        let (x, y) = (cx + radius * a.cos(), cy + radius * a.sin());
        theme::fill(ui.renderer, [x - d / 2.0, y - d / 2.0, d, d], d / 2.0, color::ACCENT, 1.0 - age * 0.85);
    }
}

/// `RankToolTip`: the stars earned, how to earn more, and which colour each range of stars
/// shows, in a box with its top left at `at` (kept inside the window); then the account's Hard
/// Mode marks, the star's shape for them and the metal ladder of its outline (`hard`: marks,
/// stage). Everything on a row is centred on the row's middle, and the numbers sit in columns.
pub fn rank_tooltip(ui: &mut Ui, rank: i32, classes: i32, hard: (i32, u8), at: (f32, f32), s: f32) {
    let size = (13.0 * s).round();
    let small = (11.5 * s).round();
    let line_h = 20.0 * s;
    let ladder_h = 46.0 * s;
    let wardrobe_h = 20.0 * s;
    let (w, h) = (260.0 * s, 62.0 * s + line_h * stars::COLORS.len() as f32 + 58.0 * s + ladder_h + wardrobe_h);
    let (sw, sh) = ui.renderer.size();
    let r = [at.0.min(sw as f32 - w - 4.0).max(0.0), at.1.min(sh as f32 - h - 4.0).max(0.0), w, h];
    theme::shadow(ui.renderer, r, 8.0 * s, 12.0 * s, 0.5);
    theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER_HI, 0.9), ((color::PANEL_TOP, 0.97), (color::PANEL_BOTTOM, 0.98)));
    let (x, y) = (r[0] + 12.0 * s, r[1] + 10.0 * s);
    let inner = w - 24.0 * s;
    // a label whose letters are centred on `mid` (the font's capitals sit at 0.6 of its size)
    let text_y = |mid: f32, size: f32| mid - size * 0.56;
    let earned = tf!("You have earned {rank}", rank);
    let mid = y + 9.0 * s;
    ui.label(&earned, x, text_y(mid, size), size, true, stars::GREY);
    let ew = ui.measure(&earned, size, true);
    theme::star(ui.renderer, x + ew + 11.0 * s, mid, 6.5 * s, stars::GREY);
    ui.label_fit(tr("You can earn more by completing Class Quests."), x, text_y(y + 29.0 * s, small), inner, small, false, color::TEXT_DIM);
    let ly = y + 44.0 * s;
    theme::fill(ui.renderer, [x, ly, inner, s.max(1.0)], 0.0, color::BORDER, 1.0);
    // LegendLine: a coloured star, then the range in columns: from (right-aligned), a dash, to
    // (right-aligned), then a grey star in one column for every row
    // the same steps as `stars::color`: the most stars split into eighths, white only at the most
    let last = stars::COLORS.len() as i32 - 1;
    let ranges: Vec<(u32, String, Option<String>)> = (0..=last)
        .map(|i| {
            let (lo, hi) = (stars::step_start(i, classes), stars::step_start(i + 1, classes) - 1);
            (stars::COLORS[i as usize], lo.to_string(), (i != last).then(|| hi.to_string()))
        })
        .collect();
    let num_w = ranges.iter().flat_map(|(_, lo, hi)| [Some(lo), hi.as_ref()]).flatten().map(|t| ui.measure(t, size, true)).fold(0.0, f32::max);
    let dash_w = ui.measure("-", size, true);
    let lo_right = x + 22.0 * s + num_w;
    let dash_x = lo_right + 6.0 * s;
    let hi_right = dash_x + dash_w + 6.0 * s + num_w;
    let grey_x = hi_right + 14.0 * s;
    for (i, (c, lo, hi)) in ranges.iter().enumerate() {
        let mid = ly + 6.0 * s + line_h * (i as f32 + 0.5);
        theme::star(ui.renderer, x + 7.0 * s, mid, 6.5 * s, *c);
        let ty = text_y(mid, size);
        let lw = ui.measure(lo, size, true);
        ui.label(lo, lo_right - lw, ty, size, true, stars::GREY);
        if let Some(hi) = hi {
            ui.label("-", dash_x, ty, size, true, stars::GREY);
            let hw = ui.measure(hi, size, true);
            ui.label(hi, hi_right - hw, ty, size, true, stars::GREY);
        }
        theme::star(ui.renderer, grey_x, mid, 6.5 * s, stars::GREY);
    }
    // Hard Mode marks: how many, the shape they give the star and its outline's metal
    let hy = ly + 12.0 * s + line_h * stars::COLORS.len() as f32;
    theme::fill(ui.renderer, [x, hy, inner, s.max(1.0)], 0.0, color::BORDER, 1.0);
    let (marks, stage) = hard;
    let most = classes * stars::HARD_MARKS.len() as i32;
    let look = stars::HardLook::new(marks, stage, classes);
    let metal = look.metal;
    let mid = hy + 18.0 * s;
    stars::icon_hard(ui.renderer, x + 9.0 * s, mid, s, stars::GREY, if stage > 0 { look } else { stars::HardLook::iron(1) });
    let line = tf!("Hard Mode marks: {marks} / {most}", marks, most);
    ui.label_fit(&line, x + 26.0 * s, text_y(mid, size), inner - 26.0 * s, size, true, HARD_RED);
    let sub = match stars::hard_stage_name(stage) {
        Some(shape) => tf!("Your star: {metal}, {shape}", metal = stars::metal_name(metal), shape),
        None => tr("Earned by Hard Mode characters' base fame").to_owned(),
    };
    ui.label_fit(&sub, x + 26.0 * s, text_y(mid + 19.0 * s, small), inner - 26.0 * s, small, false, color::TEXT_DIM);
    // the metal ladder: iron to platinum, each in its metal, with the marks it needs; the ones
    // reached lit, the next marked, the rest dim
    let ky = hy + 44.0 * s;
    let col = inner / stars::METALS.len() as f32;
    let label = (10.5 * s).round();
    for m in 1..=stars::METALS.len() as u8 {
        let cx = x + col * (m as f32 - 0.5);
        let reached = metal >= m;
        let next = metal + 1 == m;
        if reached && metal == m {
            theme::fill(ui.renderer, [cx - col / 2.0 + 2.0 * s, ky - 2.0 * s, col - 4.0 * s, ladder_h - 4.0 * s], 5.0 * s, 0xFFFFFF, 0.07);
        }
        let star_c = if reached { stars::GREY } else { 0x4A4A55 };
        stars::icon_hard(ui.renderer, cx, ky + 11.0 * s, s * 0.9, star_c, stars::HardLook { stage: 1, metal: m });
        if !reached {
            // dim the metal it hasn't reached
            theme::fill(ui.renderer, [cx - 11.0 * s, ky, 22.0 * s, 22.0 * s], 11.0 * s, color::PANEL_BOTTOM, if next { 0.35 } else { 0.6 });
        }
        let need = stars::metal_marks(m, classes);
        let t = stars::metal_name(m);
        let tc = if reached { color::TEXT } else if next { color::TEXT_DIM } else { color::TEXT_MUTED };
        let tw = ui.measure(t, label, reached);
        ui.label(t, cx - tw / 2.0, ky + 24.0 * s, label, reached, tc);
        let n = need.to_string();
        let nw = ui.measure(&n, label, false);
        ui.label(&n, cx - nw / 2.0, ky + 24.0 * s + label * 1.15, label, false, if reached { HARD_RED } else { color::TEXT_MUTED });
    }
    // the wardrobe: every metal reached dyes any of your characters
    let wy = ky + ladder_h + 2.0 * s;
    ui.label_fit(tr("/hardmode dye: wear the metals you've reached"), x, text_y(wy + 6.0 * s, small), inner, small, false, color::TEXT_DIM);
}

/// Hard Mode's colour, for its badge, frames and lines (never the star's).
pub const HARD_RED: u32 = 0xE0434B;

/// What Hard Mode means, on the class page when it's picked: what the character gives up, what it
/// gains, and the class's Hard Mode marks so far (`best`: its best Hard Mode base fame).
fn hard_rules(ui: &mut Ui, r: [f32; 4], s: f32, best: i32, class: &str) {
    theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (HARD_RED, 0.9), ((0x2A1416, 0.96), (0x1A0D0E, 0.97)));
    let size = (13.0 * s).round();
    let line_h = size * 1.45;
    let (x, y) = (r[0] + 14.0 * s, r[1] + 10.0 * s);
    ui.label(tr("Hard Mode"), x, y, (17.0 * s).round(), true, HARD_RED);
    let col = (r[2] - 28.0 * s) / 2.0;
    let gives = [
        tr("No trading or buying; 50% tax on Marketplace sales"),
        tr("Only the bags it finds or drops"),
        tr("Takes out of the vault only what it put in"),
        tr("What it puts in the vault is sealed until it dies"),
        tr("One chest of vault space: 8 items"),
        tr("Pets do half as much"),
        tr("Death is final, in the Arena and Crucible too"),
    ];
    let gains = [
        tr("Fame at death x1.5"),
        tr("White bags x2, Necromantic Relics x1.5"),
        tr("A better death spin"),
        tr("Weekly top 10: up to 100 gold"),
        tr("Hard Mode marks: an iron to platinum star"),
    ];
    let dot = |ui: &mut Ui, cx: f32, cy: f32, good: bool| {
        let d = 5.0 * s;
        theme::fill(ui.renderer, [cx - d / 2.0, cy - d / 2.0, d, d], d / 2.0, if good { 0x5EB531 } else { HARD_RED }, 1.0);
    };
    let ty = y + 28.0 * s;
    for (i, line) in gives.iter().enumerate() {
        let ly = ty + i as f32 * line_h;
        dot(ui, x + 3.0 * s, ly + size * 0.62, false);
        ui.label_fit(line, x + 12.0 * s, ly, col - 16.0 * s, size, false, color::TEXT);
    }
    for (i, line) in gains.iter().enumerate() {
        let ly = ty + i as f32 * line_h;
        dot(ui, x + col + 3.0 * s, ly + size * 0.62, true);
        ui.label_fit(line, x + col + 12.0 * s, ly, col - 16.0 * s, size, false, 0xB8E07A);
    }
    // the class's marks, and the next
    let my = ty + gains.len() as f32 * line_h + 6.0 * s;
    let marks = stars::hard_marks_for(best);
    for i in 0..stars::HARD_MARKS.len() as i32 {
        let c = if i < marks { 0xCCCCCC } else { 0x333333 };
        stars::icon_hard(ui.renderer, x + col + 9.0 * s + i as f32 * 20.0 * s, my + 9.0 * s, s * 0.85, c, if i < marks { stars::HardLook::iron(1) } else { stars::HardLook::NONE });
    }
    let next = match stars::next_hard_mark(best) {
        Some(next) => tf!("Next mark: {next} base fame on a Hard Mode {class}", next, class),
        None => tr("Every Hard Mode mark: Ironclad").to_owned(),
    };
    ui.label_fit(&next, x + col, my + 22.0 * s, col - 4.0 * s, (11.5 * s).round(), false, color::TEXT_DIM);
}

/// A class's standing frame, dyed, centred at (cx, cy).
pub fn portrait(ui: &mut Ui, desc: &ObjectDesc, tex1: i32, tex2: i32, cx: f32, cy: f32, s: f32) {
    let TextureRef::Animated { set, index } = &desc.texture.pick(0).main else { return };
    let Some(src) = ui.sprites.char_src(set, *index, 0, 0) else { return };
    let dye = ui.sprites.char_mask_src(set, *index, 0, 0).map(|mask| Dye { mask, tex1, tex2 });
    // Redrawn at the size it shows, so the pixels stay sharp.
    let size = crate::redraw::fit_char(((100.0 * s).round() as i32).max(1), src);
    let Some(img) = ui.redrawer.get(ui.sprites, ui.renderer, src, false, size, dye) else { return };
    let (iw, ih) = (img.w as f32, img.h as f32);
    // The redrawn image has room for the outline above and beside it: centre the sprite.
    let lift = (crate::redraw::PAD as f32 - 1.0) / 2.0;
    ui.renderer.sprite(img.rect, Quad::rect((cx - iw / 2.0).round(), (cy - ih / 2.0 - lift).round(), iw, ih), Tint::NONE);
}

/// The menu Escape opens in the game.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum MenuChoice {
    Resume,
    /// Back to the Nexus.
    Nexus,
    Options,
    /// The Customize window: chat name colour and glow.
    Customize,
    Changelog,
    /// The Gold Store, on the website.
    GoldStore,
    /// Out of the game, to the main menu (the character list).
    Home,
    Logout,
}

/// Draw the in-game menu; returns the buttons for clicks.
pub fn draw_game_menu(ui: &mut Ui, w: f32, h: f32, mouse: (f64, f64)) -> Vec<(MenuChoice, [f32; 4])> {
    ui.rect(0.0, 0.0, w, h, 0x000000, 0.5);
    let (s, r) = crate::hud::page::fit(w, h, 320.0, 528.0, scale(w, h));
    theme::panel(ui.renderer, r, s);
    let size = (22.0 * s).round();
    let tw = ui.measure(tr("Paused"), size, true);
    ui.label(tr("Paused"), r[0] + (r[2] - tw) / 2.0, r[1] + 20.0 * s, size, true, color::TEXT);
    // (by touch there's no Esc to press)
    if crate::hud::page::read_s() == 0.0 {
        let hint = tr("Esc to close");
        let hs = (12.0 * s).round();
        let hw = ui.measure(hint, hs, false);
        ui.label(hint, r[0] + (r[2] - hw) / 2.0, r[1] + 50.0 * s, hs, false, color::TEXT_MUTED);
    }
    let mut out = Vec::new();
    for (i, (choice, label, kind)) in [
        (MenuChoice::Resume, tr("Back to the game"), Kind::Primary),
        (MenuChoice::Nexus, tr("Nexus"), Kind::Secondary),
        (MenuChoice::Options, tr("Options"), Kind::Secondary),
        (MenuChoice::Customize, tr("Customize"), Kind::Secondary),
        (MenuChoice::Changelog, tr("Changelog"), Kind::Secondary),
        (MenuChoice::GoldStore, tr("Gold Store"), Kind::Gold),
        (MenuChoice::Home, tr("Return home"), Kind::Secondary),
        (MenuChoice::Logout, tr("Log out"), Kind::Danger),
    ]
    .into_iter()
    .enumerate()
    {
        let b = [r[0] + 30.0 * s, r[1] + 80.0 * s + i as f32 * 54.0 * s, r[2] - 60.0 * s, 42.0 * s];
        if kind == Kind::Gold {
            ui.button_gold(b, label, inside(b, mouse), s);
        } else {
            ui.button(b, label, kind, inside(b, mouse), s);
        }
        out.push((choice, b));
    }
    out
}

pub fn menu_click(buttons: &[(MenuChoice, [f32; 4])], pos: (f64, f64)) -> Option<MenuChoice> {
    buttons.iter().find(|(_, r)| inside(*r, pos)).map(|(c, _)| *c)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn character_search_filter_and_order() {
        let mut data = bsk_data::GameData::default();
        let class = |t: u32, id: &str| {
            format!(r#"<Object type="0x{t:x}" id="{id}"><Class>Player</Class><Player/><MaxHitPoints max="700">100</MaxHitPoints>
                <MaxMagicPoints max="300">100</MaxMagicPoints><Attack max="75">10</Attack><Defense max="25">0</Defense>
                <Speed max="50">10</Speed><Dexterity max="75">10</Dexterity><HpRegen max="40">10</HpRegen>
                <MpRegen max="60">10</MpRegen></Object>"#)
        };
        data.add_objects(&format!("<Objects>{}{}</Objects>", class(0x30e, "Wizard"), class(0x323, "Mystic"))).unwrap();
        let maxed = [700, 300, 75, 25, 50, 75, 40, 60];
        let char = |id: i32, t: u16, fame: i32, seen: i64, stats: [i32; 8]| CharSummary {
            id, object_type: t, level: 20, dead: false, exp: 0, fame, equipment: vec![], item_datas: vec![], tex1: 0, tex2: 0,
            skin: 0, stats, last_seen: seen, hard_mode: false,
        };
        let chars = vec![
            char(1, 0x30e, 19, 100, [700, 300, 75, 25, 50, 75, 40, 59]),
            char(2, 0x323, 3712, 300, maxed),
            char(3, 0x323, 20, 200, [0; 8]),
        ];
        let ids = |v: Vec<&CharSummary>| v.iter().map(|c| c.id).collect::<Vec<_>>();
        assert_eq!(maxed_stats(&data, &chars[0]), Some(7));
        assert_eq!(maxed_stats(&data, &chars[1]), Some(8));
        assert_eq!(maxed_stats(&data, &chars[2]), None, "an older server sends no stats");
        assert_eq!(ids(shown_chars(&data, &chars, "", CharFilter::All, CharSort::Recent)), [2, 3, 1]);
        assert_eq!(ids(shown_chars(&data, &chars, "  mYst ", CharFilter::All, CharSort::Fame)), [2, 3]);
        assert_eq!(ids(shown_chars(&data, &chars, "", CharFilter::Maxed, CharSort::Recent)), [2]);
        assert_eq!(ids(shown_chars(&data, &chars, "", CharFilter::NotMaxed, CharSort::Newest)), [3, 1]);
        assert_eq!(ids(shown_chars(&data, &chars, "", CharFilter::All, CharSort::Maxed)), [2, 1, 3]);
        assert_eq!(ids(shown_chars(&data, &chars, "", CharFilter::All, CharSort::Class)), [1, 2, 3]);
        assert!(shown_chars(&data, &chars, "knight", CharFilter::All, CharSort::Recent).is_empty());

        // on the list, typing goes to the search; Enter plays the first match, Escape clears it
        let mut f = Front::default();
        f.show(Screen::Chars);
        f.key(KeyCode::KeyM, Some("m"), false, false);
        assert_eq!(f.fields[SEARCH].text, "m");
        f.chars_shown = vec![2, 3];
        assert_eq!(f.key(KeyCode::Enter, None, false, false), Some(Action::Play(2)));
        f.key(KeyCode::Escape, None, false, false);
        assert_eq!((f.fields[SEARCH].text.as_str(), f.screen), ("", Screen::Chars));
        assert_eq!(f.key(KeyCode::Enter, None, false, false), None, "Enter does nothing without a search");
        f.key(KeyCode::Escape, None, false, false);
        assert_eq!(f.screen, Screen::Home);
    }

    #[test]
    fn typing_and_tab() {
        let mut f = Front::default();
        f.show(Screen::Login);
        f.key(KeyCode::KeyA, Some("a@b"), false, false);
        f.key(KeyCode::Tab, None, false, false);
        f.key(KeyCode::KeyX, Some("pw"), false, false);
        f.key(KeyCode::Backspace, None, false, false);
        assert_eq!(f.fields[EMAIL].text, "a@b");
        assert_eq!(f.fields[PASSWORD].text, "p");
        // Shift+Tab back to the email; Home, Shift+End selects it all, and typing replaces it.
        f.key(KeyCode::Tab, None, false, true);
        f.key(KeyCode::Home, None, false, false);
        f.key(KeyCode::End, None, false, true);
        assert_eq!(f.fields[EMAIL].selected_text(), Some("a@b"));
        f.key(KeyCode::KeyC, Some("c"), false, false);
        assert_eq!(f.fields[EMAIL].text, "c");
        // Ctrl+A then Backspace empties it.
        f.key(KeyCode::KeyA, None, true, false);
        f.key(KeyCode::Backspace, None, false, false);
        assert_eq!(f.fields[EMAIL].text, "");
        assert_eq!(f.key(KeyCode::Enter, None, false, false), Some(Action::SignIn));
        // Escape from Register goes back to the main menu, whose Play asks to sign in first.
        f.show(Screen::Register);
        f.key(KeyCode::Escape, None, false, false);
        assert_eq!(f.screen, Screen::Home);
    }

    #[test]
    fn cards_fit_wide_and_tall_windows() {
        for (w, h) in [(1920.0, 1080.0), (800.0, 1000.0), (640.0, 480.0)] {
            let s = scale(w, h);
            let r = Front::card_rect(w, h, 380.0 * s, 420.0 * s);
            assert!(r[0] >= 0.0 && r[0] + r[2] <= w + 0.5, "{w}×{h}: {r:?}");
            assert!(r[1] >= 0.0, "{w}×{h}: {r:?}");
        }
    }
}
