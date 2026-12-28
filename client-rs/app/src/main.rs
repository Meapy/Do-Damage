//! betterSkillys client: the desktop executable and, built for wasm32, the browser version.

// Release builds on Windows open without a console window behind the game.
#![cfg_attr(all(windows, not(debug_assertions)), windows_subsystem = "windows")]

mod audio;
mod auras;
mod champions;
mod chi;
mod bosssound;
mod changelog;
mod collection;
mod community;
mod goldsale;
mod connected;
mod content;
mod crosshair;
mod crucible;
mod arena;
mod arenapowers;
mod aurorasky;
mod cruciblesky;
mod crawl;
mod death;
mod emotes;
mod events;
mod game;
mod glass;
mod grave;
mod guide;
mod ground;
mod hud;
mod i18n;
mod islands;
mod itemtip;
mod login;
mod lute;
mod forge;
mod foundus;
mod newcomer;
mod quests;
mod market;
mod monument;
mod particles;
mod pass;
mod petlevels;
mod petfx;
mod machinesky;
mod petpen;
mod keypets;
mod petals;
mod pings;
mod prof;
mod npc;
mod hdr;
mod options;
mod redraw;
mod replay;
mod screens;
mod shiny;
mod signs;
#[allow(dead_code)] // lookups the game screens will use
mod sky;
mod sprite_editor;
mod sprites;
mod stars;
mod sunset;
mod swaps;
mod voidsky;
mod text;
mod textedit;
mod theme;
mod touch;
#[cfg(not(target_arch = "wasm32"))]
mod update;
mod vault;
mod version;
mod view;
mod wager;
mod ward;
#[cfg(target_arch = "wasm32")]
mod web;
mod whitebag;

use bsk_assets::AssetSource;
use bsk_data::GameData;
use bsk_net::Pending;
use bsk_render::Renderer;
use bsk_session::{HelloParams, Join, NEXUS_GAME_ID};
use game::Game;
use i18n::{tf, tr};
use sprites::Sprites;
use std::collections::HashSet;
use std::sync::Arc;
use web_time::Instant;
use winit::application::ApplicationHandler;
use winit::event::{ElementState, WindowEvent};
use winit::event_loop::{ActiveEventLoop, EventLoop, EventLoopProxy};
use winit::keyboard::{KeyCode, PhysicalKey};
use winit::window::{Window, WindowId};

/// The game's name. Not "betterSkillys": that's the AIR client's window, which tools must never touch.
const TITLE: &str = "Do Damage";

struct Loaded {
    renderer: Renderer,
    sprites: Sprites,
    data: GameData,
    redrawer: redraw::Redrawer,
    fonts: text::Fonts,
    text: text::Text,
    ground: ground::Ground,
    /// Where the fonts for other scripts come from, when one is first needed.
    source: AssetSource,
    other_fonts: Vec<bsk_assets::OtherFont>,
    /// The game's text in each language, and which `data` is named in (`content`).
    texts: std::collections::HashMap<String, String>,
    named: (usize, bool, bool),
}

enum UserEvent {
    Ready(Box<Loaded>),
    /// Another script's font (`Fonts::wanted`), by name.
    Font(String, FontFiles),
    /// The game's text in a language (`content::wanted`), by code.
    Texts(&'static str, Result<Vec<u8>, String>),
    Failed(String),
}

/// Where we are: the screens before the game, or in it.
enum Phase {
    Menu,
    Playing(Game),
}

/// How long a Discord linking code lasts (the account server's `DiscordLinks.CodeLife`), and how
/// often the character list is asked for while one shows.
const DISCORD_CODE_SECS: u64 = 600;
const DISCORD_ASK_SECS: u64 = 4;

/// What we asked the account server.
enum Request {
    /// The character list; play the first living character when it comes (tests).
    CharList { auto_play: bool },
    Register,
    Delete,
    BuySlot,
    BuySkin(u16),
    /// The new password, kept for when it succeeds.
    ChangePassword(String),
    Legends,
    /// The server's latest deaths (the Legends screen's Recent Deaths).
    RecentDeaths,
    /// Its latest deaths saved (Deaths Saved).
    SavedDeaths,
    /// A dead character's fame summary.
    Fame,
    /// A new guest account.
    Guest,
    /// A code that links the account to a Discord account.
    DiscordCode,
    DiscordUnlink,
}

/// What an NPC's window asked the account server.
enum NpcRequest {
    Board,
    SetBoard,
    Members,
    Potions,
    /// the Arena Leaderboard's solo (true) or group runs, of a season (None: the current one);
    /// with the last true, the Crucible Leaderboard's climbs
    Leaderboard(bool, Option<i32>, bool),
    Champions,
    Weekly,
}

struct App {
    /// What the system's input method is putting together, not yet typed.
    composing: String,
    /// The input method is on, for the text box being typed in (`App::input_method`).
    composes: bool,
    proxy: EventLoopProxy<UserEvent>,
    window: Option<Arc<Window>>,
    loaded: Option<Box<Loaded>>,
    phase: Phase,
    started: Instant,
    last_frame: i32,
    keys: HashSet<KeyCode>,
    fps_frames: u32,
    fps_since: Instant,
    /// The frame rate last measured, for the on-screen display.
    fps_shown: f32,
    /// When the last frame started (the max frame rate; desktop only).
    #[cfg_attr(target_arch = "wasm32", allow(dead_code))]
    frame_start: Instant,
    /// --bench: no frame cap or vsync, and timings in the log.
    bench: Option<Bench>,
    frame_start_bench: Instant,
    /// Wheel movement not yet a whole notch (the minimap's zoom).
    wheel: f32,
    last_title: String,
    /// `--shot <file> --shot-after <seconds>`: save one frame as PNG, then quit (desktop).
    shot: Option<(String, f32)>,
    /// Windows' SDR white level on an HDR display, read once at start (`hdr::windows_hdr`).
    hdr_paper: Option<f32>,
    quit: bool,
    /// Scripted key holds (`--hold`), and when the first one started.
    holds: Vec<(KeyCode, i32)>,
    holds_from: Option<i32>,
    last_scripted: Option<KeyCode>,
    /// `--cast <ms>`: how often the --hold script also uses the ability, and the last beat it did.
    cast_every: Option<i32>,
    cast_beat: i32,
    walk_to: Option<(f64, f64)>,
    /// The points after it (`--walk-to x,y;x,y`).
    walk_more: Vec<(f64, f64)>,
    /// The mouse on the window, and whether the left button is down.
    mouse: (f64, f64),
    mouse_down: bool,
    /// The I key: keep firing toward the mouse.
    autofire: bool,
    /// `--aim <degrees>`: where scripted fire (`--hold f:<ms>`) aims, on the screen; `None`
    /// (`--aim auto`) aims at the nearest enemy.
    script_aim: Option<f64>,
    /// Keys pressed since the last frame (for one-shot actions).
    pressed: Vec<KeyCode>,
    /// The chat line being typed (Enter opens it), and lines to send.
    chat_input: Option<textedit::LineEdit>,
    chat_history: ChatHistory,
    chat_send: Vec<String>,
    /// Page Up: the chat's history, so many rows back (`TextBox.showMax_`).
    chat_scroll: Option<usize>,
    /// Where the lines typed from now on go (the buttons above the chat box, `hud::ChatChannel`).
    chat_channel: hud::ChatChannel,
    /// The list of kinds the chat shows is open (its menu button's; it closes with the box).
    chat_menu: bool,
    /// The chat log kept from the last game, for the next (`Game::chat`).
    chat_log: Vec<hud::ChatLine>,
    /// Tab's place in the list of people we've whispered with (`TextBox.currentTeller_`).
    teller: usize,
    /// Clickable names and help links in the chat, as last drawn.
    chat_clicks: Vec<hud::ChatClick>,
    /// Where the HUD's Buy gold "+" was drawn last frame, for clicks.
    buy_gold: Option<[f32; 4]>,
    /// `--say <text>` (desktop tests): lines still to send, one per world we join (see `say_arg`).
    say: Vec<String>,
    /// The join (`reconnects`) the last --say line went out in, and when.
    say_sent_in: Option<(u32, i32)>,
    /// Whether --say was given (walking waits for the world it may move us to).
    say_given: Option<()>,
    alt_held: bool,
    shift_held: bool,
    ctrl_held: bool,
    /// Right button presses since the last frame, and where (Ctrl+right-click breaks items down).
    right_clicks: Vec<(f64, f64)>,
    /// `--mouse` was given: ignore the real cursor and its buttons.
    mouse_fixed: bool,
    /// `--mouse-script` (tests): (ms after joining, down/up/move, where), oldest first.
    mouse_script: Vec<(i32, MouseStep, (f64, f64))>,
    /// `--fingers` (tests): (ms after joining, the change, which finger, where), oldest first.
    finger_script: Vec<(i32, touch::Phase, u64, (f64, f64))>,
    map_colors: hud::MapColors,
    hud: hud::HudState,
    /// The pointer is hidden for the crosshair.
    cursor_hidden: bool,
    /// Left button presses (true) and releases since the last frame, and where.
    clicks: Vec<(bool, (f64, f64))>,
    /// The screens before the game.
    front: screens::Front,
    endpoint: Option<login::Endpoint>,
    /// The signed-in account's email and password, or the sign-in token kept for it.
    account: Option<(String, String)>,
    /// `account` holds a sign-in token (the remembered login's), not a password.
    signed_in_with_token: bool,
    /// "Remember me": the sign-in token asked for this sign-in (once), and the email it's for.
    token_asked: bool,
    token_request: Option<(String, Pending<bsk_net::http::Response>)>,
    /// Signed in from --credentials (a test): the remembered login is left as it is.
    test_login: bool,
    /// Signed in with this device's guest login (`login::guest_login`).
    guest: bool,
    request: Option<(Request, Pending<bsk_net::http::Response>)>,
    /// The fame summary, asked for as the character died (`death_fame_asked`) and kept here if it
    /// comes while the death plays out in the world.
    death_fame: Option<Result<bsk_net::account::FameSummary, String>>,
    death_fame_asked: bool,
    /// The character whose fame summary was last asked for (account, character), its death's
    /// replay as asked for and read, and the replay playing (`replay.rs`, Screen::Replay).
    fame_of: Option<(i32, i32)>,
    replay_request: Option<Pending<bsk_net::http::Response>>,
    replay_file: Option<bsk_net::replay::Replay>,
    replay: Option<replay::Viewer>,
    /// `--screen replay:<account>:<character>`: the replay opens once it's read.
    replay_auto: bool,
    /// A saved replay file to open (dropped on the window, or `--replay <file>`), and the screen
    /// the replay's Back returns to.
    replay_open: Option<std::path::PathBuf>,
    replay_back: screens::Screen,
    /// A replay asked for by name (Deaths Saved, the Scrying Glass's Replays), opened once read.
    replay_fetch: Option<(bsk_net::replay::ReplayId, Pending<bsk_net::http::Response>)>,
    /// The replay plays over the game (from the Scrying Glass) rather than as a menu screen.
    replay_over_game: bool,
    /// The replay's comments asked for, or a comment posted (true), answered with them.
    comments_request: Option<(bool, Pending<bsk_net::http::Response>)>,
    /// The Scrying Glass's Replays list, asked for.
    glass_feed_request: Option<Pending<bsk_net::http::Response>>,
    /// The Discord screen's code: when it came (it lasts `DISCORD_CODE_SECS`), and when the
    /// character list was last asked for to see whether the Discord bot has taken it.
    discord_code_at: Option<Instant>,
    /// The Sprite Editor (the main menu's): kept while the client runs, so a drawing survives
    /// going back to the menu.
    sprite_editor: sprite_editor::SpriteEditor,
    discord_asked: Option<Instant>,
    /// `--screen <name>` (tests, with `--credentials --stay`): the screen to show once signed in.
    screen_test: Option<String>,
    /// Keys typed on the screens: (key, text).
    /// Keys for the screens: the key, the text it types, and whether Ctrl and Shift were held.
    front_keys: Vec<(KeyCode, Option<String>, bool, bool)>,
    /// The Escape menu in the game, and its buttons last frame.
    game_menu: bool,
    menu_buttons: Vec<(screens::MenuChoice, [f32; 4])>,
    /// The NPC window open in the game, what it asked the account server, and keys typed
    /// into it.
    npcs: npc::Npcs,
    npc_request: Option<(NpcRequest, Pending<bsk_net::http::Response>)>,
    /// What the signs over objects in the world say (the arena leaderboard's best run).
    signs: signs::Signs,
    /// The Hall of Champions' statues in the Nexus, and what they show.
    hall: champions::Hall,
    npc_keys: Vec<(KeyCode, Option<String>)>,
    /// Sound effects and music, once we know the account server.
    audio: Option<audio::Audio>,
    /// The marketplace window.
    market: market::Market,
    /// The Divine Forge's window, and what it asked of the server on opening.
    forge: forge::Forge,
    /// The realm's events list at the top left (`events.rs`).
    events: events::EventsPanel,
    first_steps: newcomer::Panel,
    forge_acts: Vec<forge::Act>,
    /// The vault window: every vault chest's items at once.
    vault: vault::Vault,
    /// The Scrying Glass in the Nexus: its picture and its big view.
    glass: glass::Glass,
    /// Lingering at the grave: the banner's buttons as last drawn.
    grave_ui: grave::GraveUi,
    /// The middle mouse button's pings, and the ping wheel.
    pings: pings::Input,
    /// The quest log (quests, daily rewards, achievements) and its popups, and what it asked of
    /// the server on opening.
    quests: quests::Quests,
    quest_acts: Vec<quests::Act>,
    /// The Realm Pass window, its XP pills and tier banner, and what it asked of the server.
    pass: pass::Pass,
    pass_acts: Vec<pass::Act>,
    /// Options, Gameplay: what drinking or using from loot bags has done (`auto_drink`).
    auto_drunk: AutoDrink,
    /// The world (`Game::maps_entered`) the vault's search was typed in: a new one clears it.
    search_map: u32,
    /// The community goals window and its banners, and what it asked of the server.
    community: community::Community,
    community_acts: Vec<community::Act>,
    /// A gold discount's banner (Black Friday), shown on entering the Nexus.
    gold_sale: goldsale::GoldSale,
    found_us: foundus::FoundUs,
    /// The Collection (the vault's stand) and the Pen Keeper's window, and what they ask of the
    /// server: a Collection request, the Pen Keeper's acts (act, inventory slot).
    collection: collection::Collection,
    pet_pen: petpen::PetPen,
    key_pets: keypets::KeyPets,
    keeper_acts: Vec<KeeperAct>,
    /// Key bindings, graphics and sound settings, and their window.
    settings: options::Settings,
    options_ui: options::OptionsUi,
    /// `--type <text>` (tests): typed into the first NPC prompt that opens, then Enter.
    type_text: Option<String>,
    /// `--npc <class>` (tests): open that NPC's window once in the game, wherever we stand.
    npc_test: Option<String>,
    /// `--chat <channel>[:text]` (tests): open the chat box on that channel (`all`, `local`,
    /// `guild`, `party`) once in the game, with the text typed in.
    chat_test: Option<String>,
    /// `--quests <tab>` (tests): open the quest log at that tab (daily, weekly, monthly, login,
    /// achievements) or the Customize window (customize) once its data has come.
    quests_test: Option<String>,
    /// `--pass <tab>` (tests): open the Realm Pass at that tab (rewards, earn, looks) once its
    /// data has come.
    pass_test: Option<String>,
    /// `--champions <board>` (tests): open the Hall of Champions at that board (its id or name)
    /// once in the game, wherever we stand.
    champions_test: Option<String>,
    /// `--effect <type>` (tests): show that effect on us every half second, and when it last did.
    effect_test: Option<(u16, i32)>,
    /// The Changelog window and the "updated" note.
    changelog: changelog::ChangelogUi,
    /// The "updated" note was looked at for this run.
    noted_version: bool,
    /// Updates (desktop): looking for them, the new version taking over, and what was said.
    #[cfg(not(target_arch = "wasm32"))]
    updater: Option<update::Updater>,
    #[cfg(not(target_arch = "wasm32"))]
    handover: Option<update::Handover>,
    #[cfg(not(target_arch = "wasm32"))]
    handover_failed: bool,
    #[cfg(not(target_arch = "wasm32"))]
    update_told: String,
    /// `--resume`: what the version before handed over, and the window to show once it's set up.
    #[cfg(not(target_arch = "wasm32"))]
    resume: Option<update::Resume>,
    #[cfg(not(target_arch = "wasm32"))]
    show_window: Option<update::WindowState>,
    /// The fullscreen setting the window was last put in (desktop): a change in the options or
    /// from F11 puts it in the other.
    #[cfg(not(target_arch = "wasm32"))]
    fullscreen_applied: Option<bool>,
    /// Playing by touch: the fingers, the controls and the phone layout (`touch.rs`).
    touch: touch::Touch,
    /// The touch controls are up this frame (in a world, nothing open over it).
    touch_controls: bool,
    /// Binds the touch buttons pressed since the last frame.
    touch_binds: Vec<options::Bind>,
    /// `--touch` (desktop tests): play by touch, the window's touches taken as fingers.
    touch_test: bool,
    /// Where the last ability cast by touch went (world x, y, angle), for a held one's release.
    touch_ability_at: Option<(f64, f64, f64)>,
    /// The camera's turn by the minimap since the last frame (radians), and a double tap there.
    touch_turn: f64,
    touch_turn_reset: bool,
    /// The screen the menus' page was last scrolled on (another starts at the top).
    page_screen: Option<screens::Screen>,
    /// The screen's width, and the tallest it's been at that width: its height with no phone
    /// keyboard open, as Android's shrinks the page.
    full_size: (u32, u32),
    /// The text box the phone's keyboard is open over (its place, the screen's height, its text)
    /// and when (ms) that last changed: the page scrolls to it for a moment then.
    #[cfg(target_arch = "wasm32")]
    keyboard_over: Option<(usize, u32, String, i32)>,
    /// The longest the ability's cooldown has been since it was last ready (its pie's whole).
    ability_cd_max: i32,
    /// The renderer draws at this share of the window's pixels (phones: `render_scale`); the
    /// mouse and fingers are scaled to it.
    input_k: f64,
}

/// Open the window of the NPC we stand by. True for the character changer: back to the
/// character list.
#[allow(clippy::too_many_arguments)]
/// The price the Guild Register in sight sends (0 during a free guilds event; none from older
/// servers).
fn guild_register_price(world: &bsk_world::World, data: &bsk_data::GameData) -> Option<i32> {
    world.objects.values().find_map(|o| match &data.objects.get(&o.object_type)?.class {
        bsk_data::ObjectClass::Other(c) if c == "GuildRegister" => o.stat_int(hud::merch::PRICE),
        _ => None,
    })
}

/// What the Collection's, the Pen Keeper's and the Key & Pet Storage's windows ask of the server.
#[derive(Debug, Clone)]
enum KeeperAct {
    Collection,
    PetPen(u8, u8),
    PetFeed(Vec<u8>),
    KeyPets(keypets::Act),
    /// The Scrying Glass's big view.
    Glass,
}

fn npc_open(kind: npc::NpcKind, game: &Game, npcs: &mut npc::Npcs, market: &mut market::Market, forge: &mut forge::Forge, forge_acts: &mut Vec<forge::Act>, quests: (&mut quests::Quests, &mut Vec<quests::Act>), pass: (&mut pass::Pass, &mut Vec<pass::Act>), community: (&mut community::Community, &mut Vec<community::Act>), keepers: (&mut collection::Collection, &mut petpen::PetPen, &mut keypets::KeyPets, &mut Vec<KeeperAct>), list: Option<&bsk_net::account::CharList>, data: &bsk_data::GameData) -> bool {
    use npc::{NpcKind, Prompt, Window};
    let Some(me) = game.world.as_ref().and_then(|w| w.player()) else { return false };
    let window = match kind {
        NpcKind::CharacterChanger => return true,
        NpcKind::Collection => {
            let (window, _, _, acts) = keepers;
            if window.show() {
                acts.push(KeeperAct::Collection);
            }
            return false;
        }
        NpcKind::PetPen => {
            let (_, window, _, acts) = keepers;
            acts.push(KeeperAct::PetPen(window.show(), 0));
            return false;
        }
        NpcKind::KeyPetStorage => {
            let (_, _, window, acts) = keepers;
            acts.push(KeeperAct::KeyPets(window.show()));
            return false;
        }
        NpcKind::Guide => {
            quests.1.push(quests::Act::Say("/guide talk"));
            return false;
        }
        NpcKind::ScryingGlass => {
            keepers.3.push(KeeperAct::Glass);
            return false;
        }
        NpcKind::Market => {
            market.show(data);
            return false;
        }
        NpcKind::Forge => {
            forge_acts.extend(forge.show(data));
            return false;
        }
        NpcKind::Enchanter => {
            forge_acts.extend(forge.show_enchanter(data));
            return false;
        }
        NpcKind::CosmicAnvil => {
            forge_acts.extend(forge.show_anvil(data));
            return false;
        }
        // the Tinkerer: the quests (the tab with something to claim); the Chronicler: the daily
        // reward while it waits, else the achievements
        NpcKind::QuestMaster | NpcKind::Chronicler => {
            let (log, acts) = quests;
            let tab = match kind {
                NpcKind::QuestMaster => [quests::Tab::Daily, quests::Tab::Weekly, quests::Tab::Monthly].into_iter().find(|&t| log.ready_in(t) > 0).unwrap_or(quests::Tab::Daily),
                _ if log.ready_in(quests::Tab::Login) > 0 => quests::Tab::Login,
                _ => quests::Tab::Achievements,
            };
            acts.extend(log.show(Some(tab)));
            return false;
        }
        // the Wayfarer: the Realm Pass
        NpcKind::RealmPass => {
            let (window, acts) = pass;
            quests.0.close();
            acts.extend(window.show(None));
            return false;
        }
        // the Warcaller: the community goals
        NpcKind::CommunityGoals => {
            let (window, acts) = community;
            quests.0.close();
            acts.extend(window.show());
            return false;
        }
        NpcKind::Reskin => {
            let class = me.object_type;
            let level = me.stat_int(hud::stat::LEVEL).unwrap_or(0);
            let worn = me.stat_int(hud::stat::TEXTURE).unwrap_or(0) as u16;
            let mut skins = vec![npc::ArmoireSkin { skin: 0, lock: npc::SkinLock::Owned, cost: 0 }];
            if let Some(list) = list {
                skins.extend(screens::class_skins(data, class, list).iter().map(|k| {
                    let lock = match k.needs_level {
                        // the character's own level counts before the list hears of it
                        _ if k.owned || k.desc.object_type == worn => npc::SkinLock::Owned,
                        _ if k.pass => npc::SkinLock::Pass,
                        Some(needs) if needs > level => npc::SkinLock::Level(needs),
                        _ => npc::SkinLock::ForSale,
                    };
                    npc::ArmoireSkin { skin: k.desc.object_type, lock, cost: k.cost }
                }));
            }
            Window::Skins { class, skins, confirm: None }
        }
        NpcKind::NameChanger => Window::Prompt { prompt: Prompt::Name, input: String::new(), error: None, busy: false },
        NpcKind::GuildRegister => {
            npcs.guild_price = game.world.as_ref().and_then(|w| guild_register_price(w, data));
            if me.stat_str(npc::stat::GUILD_NAME).unwrap_or("").is_empty() {
                Window::Prompt { prompt: Prompt::Guild, input: String::new(), error: None, busy: false }
            } else {
                Window::Renounce
            }
        }
        NpcKind::GuildBoard => Window::Board { text: None, edit: None, error: None },
        NpcKind::GuildChronicle => Window::Members { list: None, page: 0, error: None },
        NpcKind::PotionStorage => Window::Potions { counts: None, error: None },
        NpcKind::ArenaLeaderboard => Window::Leaderboard { solo: true, season: None, board: None, seasons: Vec::new(), error: None, crucible: false },
        NpcKind::CrucibleLeaderboard => Window::Leaderboard { solo: true, season: None, board: None, seasons: Vec::new(), error: None, crucible: true },
        NpcKind::ChampionsBoard => Window::Champions(Box::default()),
        NpcKind::Herald => Window::Weekly { stats: None, error: None },
        // a statue: the Hall at its board (the nearest statue's)
        NpcKind::ChampionStatue => {
            let world = game.world.as_ref();
            let board = world.and_then(|w| {
                w.objects
                    .values()
                    .filter_map(|o| champions::statue_board(o, data).map(|b| ((o.x - me.x).hypot(o.y - me.y), b)))
                    .min_by(|a, b| a.0.total_cmp(&b.0))
                    .map(|(_, b)| b.to_owned())
            });
            Window::Champions(Box::new(champions::View::at(board.as_deref())))
        }
    };
    let fetch = matches!(window, Window::Board { .. } | Window::Members { .. } | Window::Potions { .. } | Window::Leaderboard { .. } | Window::Champions(_) | Window::Weekly { .. });
    npcs.open(window);
    if fetch {
        npcs.reload_at = Some(0);
    }
    false
}

/// `/discord`, which the client answers itself (`npc::Window::Discord`).
fn is_discord(line: &str) -> bool {
    line.trim().eq_ignore_ascii_case("/discord")
}

/// Carry out what the player did in an NPC's window. Returns a board to save, if any.
fn npc_act(act: npc::Act, game: &mut Game, npcs: &mut npc::Npcs, now: i32) -> Option<String> {
    use npc::Act;
    let me = game.world.as_ref().and_then(|w| w.player()).and_then(|p| p.name()).unwrap_or("").to_owned();
    log::info!("npc: {act:?}");
    match act {
        Act::Reskin(skin) => {
            game.reskin(skin);
            npcs.close();
        }
        // the server takes the gold and puts it on (or says why not, in chat)
        Act::BuySkin(skin) => {
            game.reskin(skin);
            npcs.buying = Some(skin as u16);
            npcs.close();
        }
        Act::ChooseName(name) => game.choose_name(&name),
        Act::CreateGuild(name) => game.create_guild(&name),
        Act::Renounce => game.guild_remove(&me),
        Act::OpenDiscord => login::open_link(&format!("https://{}", screens::DISCORD_INVITE)),
        Act::SaveBoard(board) => return Some(board),
        Act::ChangeRank(name, rank) => {
            game.change_guild_rank(&name, rank);
            npcs.reload_at = Some(now + 600);
        }
        Act::Remove(name) => {
            game.guild_remove(&name);
            npcs.reload_at = Some(now + 600);
        }
        Act::Storage(kind, action) => {
            game.use_storage(kind, action);
            // PotionsPanel fetches the counts again a moment later.
            npcs.reload_at = Some(now + 800);
        }
    }
    None
}

#[cfg(not(target_arch = "wasm32"))]
fn shot_args() -> Option<(String, f32)> {
    let args: Vec<String> = std::env::args().collect();
    let value = |name: &str| args.iter().position(|a| a == name).and_then(|i| args.get(i + 1)).cloned();
    Some((value("--shot")?, value("--shot-after").and_then(|s| s.parse().ok()).unwrap_or(5.0)))
}

#[cfg(target_arch = "wasm32")]
fn shot_args() -> Option<(String, f32)> {
    None
}

/// The menus (sign-in, character select and the other screens before the game) draw at most
/// this many frames a second, so they don't spend the CPU and GPU a game frame needs.
const MENU_FPS: u32 = 30;

/// The frame rate to hold to (desktop): the player's Max frame rate (0 for none), and on the
/// menus no more than `MENU_FPS`, whatever that and the vsync setting say.
#[cfg_attr(target_arch = "wasm32", allow(dead_code))]
fn frame_cap(max_fps: u32, menu: bool) -> Option<u32> {
    match (max_fps, menu) {
        (0, false) => None,
        (0, true) => Some(MENU_FPS),
        (f, true) => Some(f.min(MENU_FPS)),
        (f, false) => Some(f),
    }
}

/// `--look off|glow|vivid|all`: the glow and colours for this run, whatever the options say
/// (screenshots to compare; the settings are left alone).
fn look_arg() -> Option<(bool, bool)> {
    let args: Vec<String> = std::env::args().collect();
    let value = args.iter().position(|a| a == "--look").and_then(|i| args.get(i + 1))?;
    let all = value == "all" || value == "compare";
    Some((value == "glow" || all, value == "vivid" || all))
}

/// `--brightness <percent>`: the world's brightness for this run, as `--look`.
fn brightness_arg() -> Option<f32> {
    let args: Vec<String> = std::env::args().collect();
    let value = args.iter().position(|a| a == "--brightness").and_then(|i| args.get(i + 1))?;
    value.parse::<f32>().ok().map(|p| (p / 100.0).clamp(options::BRIGHT_MIN, options::BRIGHT_MAX))
}

fn look(glow: bool, vivid: bool, bright: f32) -> bsk_render::Look {
    bsk_render::Look { glow: if glow { 1.0 } else { 0.0 }, vivid: if vivid { 1.0 } else { 0.0 }, bright }
}

/// A chat line being typed, starting from `text` (TextBox's limit: 128 characters).
fn chat_line(text: impl Into<String>) -> textedit::LineEdit {
    textedit::LineEdit::new(text, 128)
}

#[derive(Default)]
struct ChatHistory {
    lines: Vec<String>,
    at: Option<usize>,
    draft: String,
    /// What was typed when the box was closed by a click, for the chat key to bring back.
    unsent: Option<textedit::LineEdit>,
}

impl ChatHistory {
    /// The box closes, or opens on something else, by a click: keep what was typed in it. An
    /// empty line, or one with only what a key put there ("/g ", "/tell Name "), isn't kept and
    /// leaves the last kept one.
    fn set_aside(&mut self, input: Option<textedit::LineEdit>) {
        self.reset_navigation();
        let Some(input) = input else { return };
        let words: Vec<&str> = input.text.split_whitespace().collect();
        if !matches!(words[..], [] | ["/" | "/g" | "/p" | "/tell"] | ["/tell", _]) {
            self.unsent = Some(input);
        }
    }

    /// The line the chat key opens the box on: the one set aside, or an empty one.
    fn open(&mut self) -> textedit::LineEdit {
        self.reset_navigation();
        self.unsent.take().unwrap_or_else(|| chat_line(String::new()))
    }

    fn submit(&mut self, line: &str) {
        self.lines.push(line.to_owned());
        self.reset_navigation();
    }

    fn reset_navigation(&mut self) {
        self.at = None;
        self.draft.clear();
    }

    fn navigate(&mut self, input: &mut textedit::LineEdit, up: bool) {
        if up {
            if self.lines.is_empty() {
                return;
            }
            let at = match self.at {
                Some(at) => at.saturating_sub(1),
                None => {
                    self.draft.clone_from(&input.text);
                    self.lines.len() - 1
                }
            };
            self.at = Some(at);
            *input = chat_line(self.lines[at].clone());
        } else if let Some(at) = self.at {
            if at + 1 < self.lines.len() {
                self.at = Some(at + 1);
                *input = chat_line(self.lines[at + 1].clone());
            } else {
                let draft = std::mem::take(&mut self.draft);
                self.at = None;
                *input = chat_line(draft);
            }
        }
    }
}

/// Frame timings for --bench.
struct Bench {
    since: Instant,
    frames: u32,
    build: f64,
    total: f64,
    /// the slowest frame, in seconds: a hitch the averages hide
    worst: f64,
}

impl Default for Bench {
    fn default() -> Self {
        Bench { since: Instant::now(), frames: 0, build: 0.0, total: 0.0, worst: 0.0 }
    }
}

/// What `auto_drink` has done in the bag we stand on: when it last drank, and the potions it has
/// asked for there (a slot and the item), so one the server refuses (a full potion storage, a
/// trade) isn't asked for again until we step onto another bag.
#[derive(Default)]
struct AutoDrink {
    bag: Option<i32>,
    last: i32,
    tried: HashSet<(u8, i32)>,
}

/// The least time between two potions drunk from a bag (ms), so each one's message shows.
const AUTO_DRINK_GAP_MS: i32 = 250;

/// Options, Gameplay, "Drink stat potions from loot bags" (`potions`): the stat potions in the bag
/// we stand on are drunk one after another, as a double-click on each would (a maxed stat's goes to
/// the potion storage). Only plain stat potions and the Potion of Oryx (one of each): not a Potion
/// of Max, which a player may keep for another character. "Use Realmstone and cores from loot bags"
/// (`realm`): the realm events' materials (`<RealmMaterial/>`) in it are used the same way, into the
/// forge storage. Only loot bags (`<Loot/>`): never the vault's gift chest or chests, a gravestone
/// or an arena chest.
fn auto_drink(game: &mut Game, panel: &hud::Panel, now: i32, data: &GameData, state: &mut AutoDrink, potions: bool, realm: bool) {
    let bag = panel
        .interact
        .as_ref()
        .filter(|t| t.kind == hud::InteractKind::Container && is_loot_bag(game, data, t.id))
        .map(|t| t.id);
    if bag != state.bag {
        *state = AutoDrink { bag, ..Default::default() };
    }
    if bag.is_none() || now.wrapping_sub(state.last) < AUTO_DRINK_GAP_MS {
        return;
    }
    let next = panel.slots.iter().find(|s| {
        s.kind == hud::SlotKind::Container && s.item > 0 && !state.tried.contains(&(s.index, s.item))
            && (potions && plain_stat_potion(data, s.item) || realm && realm_material(data, s.item))
    });
    if let Some(s) = next {
        state.tried.insert((s.index, s.item));
        state.last = now;
        game.use_item(now, s.owner, s.index, s.item, data);
    }
}

/// Whether the container with this id is a loot bag (its type has `<Loot/>`).
fn is_loot_bag(game: &Game, data: &GameData, id: i32) -> bool {
    game.world
        .as_ref()
        .and_then(|w| w.objects.get(&id))
        .and_then(|o| data.objects.get(&o.object_type))
        .is_some_and(|d| d.xml.has("Loot"))
}

/// A stat potion `auto_drink` drinks: a consumable potion whose activates each raise a stat by a
/// little (10 at most) and store no different amount when the stat is maxed: a plain stat potion's
/// one, or the Potion of Oryx's eight.
fn plain_stat_potion(data: &GameData, item: i32) -> bool {
    let Some(d) = data.objects.get(&(item as u16)) else { return false };
    let xml = &d.xml;
    let mut acts = xml.children_named("Activate").peekable();
    acts.peek().is_some()
        && xml.has("Potion")
        && xml.has("Consumable")
        && acts.all(|a| a.text.trim() == "IncrementStat" && a.attr("storeAmount").is_none() && (1..=10).contains(&a.attr_int("amount", 0)))
}

/// A realm event's material `auto_drink` uses: Realmstone or an event's core, which go into the
/// forge storage when used.
fn realm_material(data: &GameData, item: i32) -> bool {
    data.objects.get(&(item as u16)).is_some_and(|d| d.xml.has("RealmMaterial") && d.xml.has("Consumable"))
}

/// Carry out what the player did on the HUD (`ItemGridMediator`).
/// Returns a chat line to start typing (Whisper), if any.
fn apply_action(game: &mut Game, panel: &hud::Panel, action: hud::Action, now: i32, data: &bsk_data::GameData) -> Option<String> {
    use hud::{Action, Button, SlotKind};
    let slot_of = |s: &hud::Slot| (s.owner, s.index, s.item);
    // The first empty inventory slot (nextAvailableInventorySlot), as a swap target.
    let free = |game: &Game| -> Option<(i32, u8, i32)> {
        let me = game.world.as_ref()?.player()?;
        let backpack = me.stat_int(hud::stat::HAS_BACKPACK).unwrap_or(0) != 0;
        let last = if backpack { 20 } else { 12 };
        (4..last).find(|&i| me.stat_int(hud::slot_stat(i)).unwrap_or(-1) <= 0).map(|i| (me.id, i, -1))
    };
    match action {
        Action::Swap(a, b) => game.inv_swap(now, slot_of(&a), slot_of(&b)),
        Action::Use(s) => {
            if let SlotKind::Potion(_) = s.kind {
                game.use_potion(now, if s.index == hud::POTIONS[0].1 { 0 } else { 1 });
            } else if matches!(s.kind, SlotKind::Inventory(_) | SlotKind::Container) {
                game.use_item(now, s.owner, s.index, s.item, data);
            }
        }
        Action::EquipOrUse(s) => match s.kind {
            SlotKind::Potion(_) => game.use_potion(now, if s.index == hud::POTIONS[0].1 { 0 } else { 1 }),
            // From a bag: into the inventory, else use it (equipOrUseContainer).
            SlotKind::Container => match free(game) {
                Some(to) => game.inv_swap(now, slot_of(&s), to),
                None => {
                    game.use_item(now, s.owner, s.index, s.item, data);
                }
            },
            _ => {
                // getMatchingSlotIndex: the equipment slot of this item's type.
                let item_type = hud::item_slot_type(data, s.item);
                let target = panel
                    .slots
                    .iter()
                    .find(|e| matches!(e.kind, SlotKind::Equip(t) if t == item_type && t != 0) && !e.is(&s));
                match (target, s.kind) {
                    (Some(e), SlotKind::Inventory(_)) => game.inv_swap(now, slot_of(&s), slot_of(e)),
                    _ => {
                        game.use_item(now, s.owner, s.index, s.item, data);
                    }
                }
            }
        },
        // Onto the ground: into the bag we stand on if it has room, else a new bag.
        Action::Drop(s) => {
            if let SlotKind::Potion(_) = s.kind {
                return None;
            }
            let bag_slot = panel.slots.iter().find(|b| b.kind == SlotKind::Container && b.item <= 0);
            match bag_slot {
                Some(b) => game.inv_swap(now, slot_of(&s), slot_of(b)),
                None => game.inv_drop(s.owner, s.index, s.item),
            }
        }
        Action::Take(s) => {
            if let Some(to) = free(game) {
                game.inv_swap(now, slot_of(&s), to);
            }
        }
        Action::Stack(s) => game.add_to_stack(now, slot_of(&s)),
        Action::Button(Button::Nexus) => game.escape(),
        Action::Button(Button::Enter(id)) => game.enter_portal(id, data),
        Action::Button(Button::CrucibleClimb(id)) => {
            game.crucible_ask = None;
            game.use_portal(id);
        }
        Action::Button(Button::CrucibleNotNow) => game.crucible_ask = None,
        Action::Button(Button::Buy(id)) => game.buy(id, None),
        Action::Button(Button::BuyGold(id)) => game.buy(id, Some(0)),
        Action::Button(Button::Menu(opt, id)) => {
            let name = game.world.as_ref().and_then(|w| w.objects.get(&id)).and_then(|o| o.name()).unwrap_or("").to_owned();
            log::info!("player menu: {opt:?} {name}");
            match opt {
                hud::MenuOpt::Teleport => game.teleport(id, now),
                hud::MenuOpt::GuildInvite => game.guild_invite(&name),
                hud::MenuOpt::Lock => game.edit_list(0, true, id),
                hud::MenuOpt::Unlock => game.edit_list(0, false, id),
                hud::MenuOpt::Whisper => return Some(format!("/tell {name} ")),
                hud::MenuOpt::Trade => game.request_trade(&name),
                hud::MenuOpt::Party => game.party_invite(&name),
                hud::MenuOpt::Ignore | hud::MenuOpt::ConfirmIgnore => game.edit_list(1, true, id),
                hud::MenuOpt::Unignore => game.edit_list(1, false, id),
            }
        }
        Action::Button(Button::InviteYes) => game.answer_invite(true),
        Action::Button(Button::InviteNo) => game.answer_invite(false),
        Action::Button(Button::TradeSlot(i)) => game.trade_toggle(i, now),
        Action::Button(Button::TradeAccept) => game.trade_accept(now),
        Action::Button(Button::TradeCancel) => game.trade_cancel(),
        Action::Button(Button::ArenaNext) => game.arena_vote(0),
        Action::Button(Button::ArenaPick(k)) => game.arena_vote(k),
        Action::Button(Button::VisitYes) => game.answer_visit(true),
        Action::Button(Button::VisitNo) => game.answer_visit(false),
        Action::Button(Button::Member(_)) => {}
        Action::Button(Button::Page(_) | Button::Npc(_) | Button::GuideOff | Button::Quests | Button::Pass | Button::Vault | Button::Zoom(_) | Button::CardTab(_) | Button::Card | Button::DeathFame | Button::History | Button::HistoryBoss(_)) => {}
    }
    None
}

#[derive(Clone, Copy, Debug)]
#[cfg_attr(target_arch = "wasm32", allow(dead_code))] // scripted input is desktop-only
enum MouseStep {
    Down,
    Up,
    Move,
    /// A right-click.
    Right,
    /// The middle button: down, up, or a click (both at once).
    MiddleDown,
    MiddleUp,
    Middle,
}

/// `--mouse-script "down@1500:x,y;move@1600:x,y;up@1700:x,y"` (desktop tests): left-button
/// steps at times (ms) after joining, for drags and clicks on the HUD; `right` right-clicks;
/// `middle` clicks the middle button (a ping), `mdown` and `mup` hold it (the ping wheel).
fn mouse_script_arg() -> Vec<(i32, MouseStep, (f64, f64))> {
    #[cfg(not(target_arch = "wasm32"))]
    {
        let args: Vec<String> = std::env::args().collect();
        let Some(script) = args.iter().position(|a| a == "--mouse-script").and_then(|i| args.get(i + 1)) else { return Vec::new() };
        let mut steps: Vec<_> = script
            .split(';')
            .filter_map(|step| {
                let (kind, rest) = step.trim().split_once('@')?;
                let (ms, pos) = rest.split_once(':')?;
                let (x, y) = pos.split_once(',')?;
                let kind = match kind {
                    "down" => MouseStep::Down,
                    "up" => MouseStep::Up,
                    "move" => MouseStep::Move,
                    "right" => MouseStep::Right,
                    "middle" => MouseStep::Middle,
                    "mdown" => MouseStep::MiddleDown,
                    "mup" => MouseStep::MiddleUp,
                    _ => return None,
                };
                Some((ms.parse().ok()?, kind, (x.parse().ok()?, y.parse().ok()?)))
            })
            .collect();
        steps.sort_by_key(|s| s.0);
        steps
    }
    #[cfg(target_arch = "wasm32")]
    Vec::new()
}

/// `--fingers "down@ms:id:x,y;move@ms:id:x,y;up@ms:id:x,y"` (desktop tests, with `--touch`):
/// fingers on the screen, timed as `--mouse-script` is, in window pixels.
fn finger_script_arg() -> Vec<(i32, touch::Phase, u64, (f64, f64))> {
    #[cfg(not(target_arch = "wasm32"))]
    {
        let args: Vec<String> = std::env::args().collect();
        let Some(script) = args.iter().position(|a| a == "--fingers").and_then(|i| args.get(i + 1)) else { return Vec::new() };
        let mut steps: Vec<_> = script
            .split(';')
            .filter_map(|step| {
                let (kind, rest) = step.trim().split_once('@')?;
                let mut parts = rest.splitn(3, ':');
                let (ms, id, pos) = (parts.next()?, parts.next()?, parts.next()?);
                let (x, y) = pos.split_once(',')?;
                let phase = match kind {
                    "down" => touch::Phase::Down,
                    "move" => touch::Phase::Move,
                    "up" => touch::Phase::Up,
                    _ => return None,
                };
                Some((ms.parse().ok()?, phase, id.parse().ok()?, (x.parse().ok()?, y.parse().ok()?)))
            })
            .collect();
        steps.sort_by_key(|s| s.0);
        steps
    }
    #[cfg(target_arch = "wasm32")]
    Vec::new()
}

/// `--mouse <x>,<y>` (desktop tests): where the mouse starts, in window pixels (for tooltips
/// and aiming in screenshots).
fn mouse_arg() -> Option<(f64, f64)> {
    #[cfg(not(target_arch = "wasm32"))]
    {
        let args: Vec<String> = std::env::args().collect();
        let v = args.iter().position(|a| a == "--mouse").and_then(|i| args.get(i + 1));
        if let Some((x, y)) = v.and_then(|v| v.split_once(',')) {
            return Some((x.parse().ok()?, y.parse().ok()?));
        }
    }
    None
}

/// The window's icon: the website's Do Damage crown (tools/draw_client_icon.py), built in. The small
/// one is the title bar's, the big one the taskbar's (on Windows they're set apart).
#[cfg(not(target_arch = "wasm32"))]
fn window_icon(big: bool) -> Option<winit::window::Icon> {
    let png: &[u8] = if big { include_bytes!("../icons/icon-256.png") } else { include_bytes!("../icons/icon-32.png") };
    let img = image::load_from_memory(png).ok()?.to_rgba8();
    let (w, h) = img.dimensions();
    winit::window::Icon::from_rgba(img.into_raw(), w, h).ok()
}

/// `--say <text>` (desktop tests): chat lines or commands to send once in the game. Lines are
/// split on `;;`; each goes out once we join another world or 3 s after the one before, so
/// `--say "/dungeon X;;/god"` opens a dungeon and then turns on god mode inside it.
fn say_arg() -> Vec<String> {
    text_arg("--say").map_or_else(Vec::new, |s| s.split(";;").map(|l| l.trim().to_string()).filter(|l| !l.is_empty()).collect())
}

/// A flag's text argument (desktop tests).
fn text_arg(name: &str) -> Option<String> {
    #[cfg(not(target_arch = "wasm32"))]
    {
        let args: Vec<String> = std::env::args().collect();
        args.iter().position(|a| a == name).and_then(|i| args.get(i + 1)).cloned()
    }
    #[cfg(target_arch = "wasm32")]
    {
        let _ = name;
        None
    }
}

/// `--walk-to <x>,<y>[;<x>,<y>...]`: walk straight to each world point in turn once in the
/// game (desktop tests).
fn walk_to_arg() -> Vec<(f64, f64)> {
    let point = |p: &str| -> Option<(f64, f64)> {
        let (x, y) = p.split_once(',')?;
        Some((x.trim().parse().ok()?, y.trim().parse().ok()?))
    };
    text_arg("--walk-to").map_or_else(Vec::new, |v| v.split(';').filter_map(point).collect())
}

/// `--say`'s lines, with `/autoaim` first for `--aim auto`: aiming at the nearest enemy is staff's
/// `/autoaim`, so it only works on a staff account once the server has said yes.
fn say_lines() -> Vec<String> {
    let mut lines = say_arg();
    if aim_arg().is_none() {
        lines.insert(0, "/autoaim".to_string());
    }
    lines
}

/// `--aim <degrees>` (desktop tests): the screen direction scripted fire aims at, or `auto` for
/// the nearest enemy (staff only: see `say_lines`).
fn aim_arg() -> Option<f64> {
    #[cfg(not(target_arch = "wasm32"))]
    {
        let args: Vec<String> = std::env::args().collect();
        match args.iter().position(|a| a == "--aim").and_then(|i| args.get(i + 1)) {
            Some(v) if v == "auto" => None,
            v => Some(v.and_then(|v| v.parse::<f64>().ok()).unwrap_or(0.0).to_radians()),
        }
    }
    #[cfg(target_arch = "wasm32")]
    Some(0.0)
}

/// What we hold, as `bsk_net::replay::keys` bits: the way we walk (as the keys, or a scripted
/// walk, push us), whether we shoot, and the ability.
fn held_keys(walk: (f64, f64), shooting: bool, ability: bool) -> u8 {
    use bsk_net::replay::keys;
    const LEAN: f64 = 0.38;
    let mut held = 0;
    for (on, bit) in [(walk.1 < -LEAN, keys::UP), (walk.0 < -LEAN, keys::LEFT), (walk.1 > LEAN, keys::DOWN), (walk.0 > LEAN, keys::RIGHT), (shooting, keys::SHOOT), (ability, keys::ABILITY)] {
        if on {
            held |= bit;
        }
    }
    held
}

/// For `--aim auto`: the world angle from the player to the nearest live enemy, if any.
fn nearest_enemy_angle(world: &bsk_world::World, data: &bsk_data::GameData) -> Option<f64> {
    let me = world.player()?;
    world
        .objects
        .values()
        .filter(|o| touch::hittable(o, data))
        .map(|o| (o.x - me.x, o.y - me.y))
        .min_by(|a, b| a.0.hypot(a.1).total_cmp(&b.0.hypot(b.1)))
        .map(|(dx, dy)| dy.atan2(dx))
}

/// The HUD's layout for the renderer's size: the compact bar on a phone played by touch, kept
/// clear of a phone's notch and home bar (`touch::page::safe_insets`).
fn layout_for((w, h): (u32, u32), touch: bool, px: f32, card_open: bool) -> hud::Layout {
    let safe = touch::page::safe_insets().map(|v| (v * px).round());
    let mut lay = hud::Layout::fitted(w, h, safe, touch.then_some(px));
    lay.card_open = card_open;
    lay
}

/// Renderer pixels a CSS pixel (a window's pixels a logical pixel, times the drawing's share).
fn touch_px(window: &Option<Arc<Window>>, input_k: f64) -> f32 {
    (window.as_ref().map_or(1.0, |w| w.scale_factor()) * input_k) as f32
}

/// Where an ability used by touch goes, in the world (x, y, angle): where it was dragged to
/// (`dragged`, on the screen); else ahead along the aim held; with aim assist, at the nearest
/// enemy in reach; else ahead the way we last aimed, or up the screen. `aims`: the aim held now,
/// and the last (screen radians).
fn touch_ability_at(world: &bsk_world::World, data: &bsk_data::GameData, camera: &view::Camera, camera_angle: f64, dragged: Option<(f64, f64)>, aims: (Option<f64>, Option<f64>), assist: bool) -> (f64, f64, f64) {
    if let Some((sx, sy)) = dragged {
        let (x, y) = camera.to_world(sx, sy);
        return (x, y, camera_angle + (sy - camera.cy).atan2(sx - camera.cx));
    }
    let Some(me) = world.player() else { return (0.0, 0.0, 0.0) };
    let ahead = |screen: f64| {
        let a = camera_angle + screen;
        let d = touch::REACH_TILES * 0.6;
        (me.x + a.cos() * d, me.y + a.sin() * d, a)
    };
    if let Some(a) = aims.0 {
        return ahead(a);
    }
    if assist {
        if let Some((x, y)) = touch::nearest_enemy(world, data, touch::REACH_TILES) {
            return (x, y, (y - me.y).atan2(x - me.x));
        }
    }
    ahead(aims.1.unwrap_or(-std::f64::consts::FRAC_PI_2))
}

/// `--hold <key>:<ms>` (repeatable): keys to hold one after another once in the game, for
/// testing movement without touching the window (desktop).
fn hold_args() -> Vec<(KeyCode, i32)> {
    #[cfg(not(target_arch = "wasm32"))]
    {
        let args: Vec<String> = std::env::args().collect();
        args.windows(2)
            .filter(|w| w[0] == "--hold")
            .filter_map(|w| {
                let (key, ms) = w[1].split_once(':')?;
                let code = match key {
                    "w" => KeyCode::KeyW,
                    "a" => KeyCode::KeyA,
                    "s" => KeyCode::KeyS,
                    "d" => KeyCode::KeyD,
                    "q" => KeyCode::KeyQ,
                    "e" => KeyCode::KeyE,
                    "r" => KeyCode::KeyR,
                    "f" => KeyCode::F23, // fire toward --aim
                    "0" => KeyCode::Digit0,
                    "1" => KeyCode::Digit1,
                    "2" => KeyCode::Digit2,
                    "3" => KeyCode::Digit3,
                    "4" => KeyCode::Digit4,
                    "5" => KeyCode::Digit5,
                    "6" => KeyCode::Digit6,
                    "7" => KeyCode::Digit7,
                    "8" => KeyCode::Digit8,
                    "space" => KeyCode::Space,
                    "hp" => KeyCode::KeyF,
                    "mp" => KeyCode::KeyV,
                    "i" => KeyCode::F22, // autofire on or off, whatever key it's bound to
                    "o" => KeyCode::KeyO,
                    "z" => KeyCode::KeyZ,
                    "-" => KeyCode::F24, // a pause: holds nothing
                    _ => return None,
                };
                Some((code, ms.parse().ok()?))
            })
            .collect()
    }
    #[cfg(target_arch = "wasm32")]
    Vec::new()
}

/// A font's regular and bold files (some have no bold), or why they didn't load.
type FontFiles = Result<(Vec<u8>, Option<Vec<u8>>), String>;

async fn load_font(source: &AssetSource, font: &bsk_assets::OtherFont) -> FontFiles {
    let bold = async {
        match &font.bold {
            Some(path) => source.load(path).await.map(Some),
            None => Ok(None),
        }
    };
    let (regular, bold) = futures::join!(source.load(&font.regular), bold);
    Ok((regular.map_err(|e| e.to_string())?, bold.map_err(|e| e.to_string())?))
}

async fn load_texts(source: &AssetSource, texts: &std::collections::HashMap<String, String>, code: &str) -> Result<Vec<u8>, String> {
    source.load(texts.get(code).ok_or("not in the manifest")?).await.map_err(|e| e.to_string())
}

/// The game's text in a language; without it, names and what the servers say stay in English.
fn add_texts(code: &str, file: Result<Vec<u8>, String>) {
    if let Err(e) = file.and_then(|f| content::add(code, &f)) {
        log::warn!("the game's text in {code}: {e}");
    }
}

async fn load(window: Arc<Window>) -> Result<Box<Loaded>, String> {
    let size = window.inner_size();
    let mut renderer = Renderer::new(window, size.width, size.height).await?;
    let source = AssetSource::locate().map_err(|e| e.to_string())?;
    log::info!("assets: {}", source.describe());
    let manifest = source.manifest().await.map_err(|e| e.to_string())?;
    let t = Instant::now();
    // The sprites, the game data and the fonts download together (in a browser they're 500 files).
    // With them, the letters of the languages' names and the font of the language in use.
    let at_once: Vec<_> = manifest.fonts.others.iter().filter(|f| f.name == "names" || Some(f.name.as_str()) == i18n::current().font).collect();
    let lang = content::wanted();
    let (sprites, data, (regular, bold), others, texts) = futures::join!(
        Sprites::load(&source, &manifest, &mut renderer),
        GameData::load(&source, &manifest),
        async { futures::join!(source.load(&manifest.fonts.regular), source.load(&manifest.fonts.bold)) },
        futures::future::join_all(at_once.iter().map(|f| load_font(&source, f))),
        async {
            match lang {
                Some(code) => Some((code, load_texts(&source, &manifest.texts, code).await)),
                None => None,
            }
        }
    );
    let (sprites, mut data) = (sprites?, data?);
    if let Some((code, file)) = texts {
        add_texts(code, file);
    }
    data.rename(content::name);
    log::info!(
        "loaded {} sheets ({} atlas pages), {} grounds, {} objects in {} ms",
        manifest.sheet_files().len(),
        renderer.atlas_pages(),
        data.grounds.len(),
        data.objects.len(),
        t.elapsed().as_millis()
    );
    let names = manifest.fonts.others.iter().map(|f| f.name.clone());
    let mut fonts = text::Fonts::new(regular.map_err(|e| e.to_string())?, bold.map_err(|e| e.to_string())?, names)?;
    for (font, files) in at_once.into_iter().zip(others) {
        fonts.add(&font.name, files);
    }
    Ok(Box::new(Loaded {
        renderer,
        sprites,
        data,
        redrawer: Default::default(),
        fonts,
        text: Default::default(),
        ground: Default::default(),
        source,
        other_fonts: manifest.fonts.others,
        texts: manifest.texts,
        named: content::stamp(),
    }))
}

impl App {
    fn now(&self) -> i32 {
        self.started.elapsed().as_millis() as i32
    }

    /// After loading: sign in with what we were given or remember, else show the login screen.
    fn start(&mut self) {
        self.phase = Phase::Menu;
        match login::startup() {
            Ok(start) => {
                self.front.endpoint_label = tf!("Account server: {address}", address = start.endpoint.account);
                self.audio = Some(audio::Audio::new(&start.endpoint.account));
                #[cfg(not(target_arch = "wasm32"))]
                {
                    self.updater = update::Updater::start(&start.endpoint.account);
                }
                self.endpoint = Some(start.endpoint);
                #[cfg(not(target_arch = "wasm32"))]
                if let Some(resume) = self.resume.take() {
                    self.resume_from(resume);
                    return;
                }
                if let Some((email, password)) = start.login {
                    self.front.set_field(screens::EMAIL, email);
                    self.front.set_field(screens::PASSWORD, password);
                    // Desktop tests sign in and go straight into the game, leaving the player's
                    // remembered login alone.
                    self.front.remember = false;
                    self.test_login = true;
                    let stay = cfg!(not(target_arch = "wasm32")) && std::env::args().any(|a| a == "--stay");
                    self.sign_in(cfg!(not(target_arch = "wasm32")) && !stay);
                } else if let Some((email, secret)) = login::remembered() {
                    // the password field stays empty: what's kept is a sign-in token
                    self.front.set_field(screens::EMAIL, email.clone());
                    self.front.show(screens::Screen::Home);
                    self.sign_in_quietly(email, secret);
                } else if let Some((guid, password)) = login::guest_login() {
                    self.front.show(screens::Screen::Home);
                    self.sign_in_as_guest(guid, password, false);
                } else {
                    self.front.show(screens::Screen::Home);
                }
            }
            Err(e) => {
                self.front.message = Some((e, true));
                self.front.show(screens::Screen::Home);
            }
        }
    }

    fn sign_in(&mut self, auto_play: bool) {
        let (email, password) = (self.front.fields[screens::EMAIL].text.trim().to_owned(), self.front.fields[screens::PASSWORD].text.clone());
        if let Some(problem) = login::check_sign_in(&email, &password) {
            self.front.message = Some((problem.into(), true));
            self.front.show(screens::Screen::Login);
            return;
        }
        let Some(endpoint) = &self.endpoint else { return };
        self.request = Some((Request::CharList { auto_play }, endpoint.char_list(&email, &password)));
        self.account = Some((email, password));
        self.signed_in_with_token = false;
        self.token_asked = false;
        self.guest = false;
        self.front.busy = tr("Signing in…").into();
        self.front.message = None;
        self.front.show(screens::Screen::Busy);
    }

    /// Play without an account: this device's guest login, or a new one from the server.
    fn play_as_guest(&mut self) {
        if let Some((guid, password)) = login::guest_login() {
            self.sign_in_as_guest(guid, password, true);
            return;
        }
        let Some(endpoint) = &self.endpoint else { return };
        self.request = Some((Request::Guest, endpoint.guest()));
        self.front.busy = tr("Making you a guest account…").into();
        self.front.message = None;
        self.front.show(screens::Screen::Busy);
    }

    /// Sign in with a guest login: on to the characters (`busy`), or quietly behind the menu.
    fn sign_in_as_guest(&mut self, guid: String, password: String, busy: bool) {
        let Some(endpoint) = &self.endpoint else { return };
        self.request = Some((Request::CharList { auto_play: false }, endpoint.char_list(&guid, &password)));
        self.account = Some((guid, password));
        self.signed_in_with_token = false;
        self.guest = true;
        self.front.message = None;
        if busy {
            self.front.busy = tr("Entering as a guest…").into();
            self.front.show(screens::Screen::Busy);
        } else {
            self.front.signing_in = true;
        }
    }

    /// Check the remembered login (its sign-in token, or a password an older version kept) while
    /// the main menu shows (Play then goes straight to the characters).
    fn sign_in_quietly(&mut self, email: String, secret: String) {
        let Some(endpoint) = &self.endpoint else { return };
        if login::check_sign_in(&email, &secret).is_some() {
            return;
        }
        self.request = Some((Request::CharList { auto_play: false }, endpoint.char_list(&email, &secret)));
        self.signed_in_with_token = login::is_token(&secret);
        self.token_asked = false;
        self.account = Some((email, secret));
        self.guest = false;
        self.front.signing_in = true;
    }

    /// "Remember me": keep this sign-in's token, or forget the kept login (`None`). A token kept
    /// before is ended on the server too, so none is left behind valid.
    fn keep_login(&mut self, login: Option<(&str, &str)>) {
        if let (Some((email, old)), Some(endpoint)) = (login::remembered(), &self.endpoint) {
            if login::is_token(&old) && login.is_none_or(|(_, token)| token != old) {
                // its answer isn't waited for
                let _ = endpoint.forget_token(&email, &old);
            }
        }
        login::remember(login);
    }

    /// A sign-in token asked for "Remember me": kept once it comes, if it's still wanted.
    fn advance_token(&mut self) {
        let Some(response) = self.token_request.as_ref().and_then(|(_, p)| p.take()) else { return };
        let Some((email, _)) = self.token_request.take() else { return };
        match login::parse_token(response) {
            Ok(token) => {
                let wanted = self.front.remember && !self.guest && self.account.as_ref().is_some_and(|(e, _)| *e == email);
                if wanted {
                    self.keep_login(Some((&email, &token)));
                } else if let Some(endpoint) = &self.endpoint {
                    let _ = endpoint.forget_token(&email, &token);
                }
            }
            Err(e) => log::warn!("no sign-in token to remember: {e}"),
        }
    }

    /// Carry on where the version before left off (`--resume`): signed in, and through the
    /// portal it was taking.
    #[cfg(not(target_arch = "wasm32"))]
    fn resume_from(&mut self, r: update::Resume) {
        log::info!("carrying on from version {}", r.from_version);
        let now = self.now();
        if !r.email.is_empty() {
            self.front.set_field(screens::EMAIL, r.email.clone());
            // a remembered login's token isn't one to show as the password
            self.signed_in_with_token = login::is_token(&r.password);
            if !self.signed_in_with_token {
                self.front.set_field(screens::PASSWORD, r.password.clone());
            }
            self.account = Some((r.email.clone(), r.password.clone()));
            // The remembered login is the old version's business: left as it is.
            self.test_login = true;
        }
        self.show_window = Some(r.window.clone());
        let chat: Vec<hud::ChatLine> = r
            .chat
            .iter()
            .map(|c| hud::ChatLine {
                name: c.name.clone(),
                recipient: c.recipient.clone(),
                text: c.text.clone(),
                name_color: c.name_color,
                text_color: c.text_color,
                stars: c.stars,
                title: c.title,
                hard: 0,
                at: now - c.age,
                reply: false,
            })
            .collect();
        match (r.game, &self.endpoint, &self.account) {
            (Some(g), Some(endpoint), Some((email, password))) => {
                let hello = HelloParams {
                    build_version: bsk_net::login::BUILD_VERSION.into(),
                    game_id: g.game_id,
                    // the version before's key from the servers (none from before 2.7.3: the legacy key)
                    guid: bsk_net::login::seal(&r.hello_key, email),
                    password: bsk_net::login::seal(&r.hello_key, password),
                    key_time: g.key_time,
                    key: g.key,
                };
                let mut game = Game::start(endpoint.target(&g.host, g.port), hello, Join::Load { char_id: g.char_id });
                game.fallback_to_nexus = true;
                game.status = format!("Entering {}…", g.name);
                game.chat = chat;
                if let Some(a) = self.settings.camera_angle {
                    game.camera_angle = a;
                }
                self.phase = Phase::Playing(game);
                self.front.show(screens::Screen::Chars);
                // The character list behind the game, for the screens and the NPCs.
                self.refresh();
            }
            (_, _, Some(_)) => self.sign_in(false),
            _ => self.front.show(screens::Screen::Home),
        }
    }

    /// `--resume`: put the window where the old one was, draw into it, then show it and tell the
    /// old version to go.
    #[cfg(not(target_arch = "wasm32"))]
    fn show_resumed_window(&mut self) {
        let (Some(ws), Some(window)) = (self.show_window.take(), self.window.clone()) else { return };
        window.set_outer_position(winit::dpi::PhysicalPosition::new(ws.x, ws.y));
        if ws.width > 0 && ws.height > 0 {
            let _ = window.request_inner_size(winit::dpi::PhysicalSize::new(ws.width, ws.height));
        }
        if ws.maximized {
            window.set_maximized(true);
        }
        if ws.fullscreen {
            window.set_fullscreen(Some(winit::window::Fullscreen::Borderless(None)));
        }
        // The window as the version before had it, and kept so.
        self.fullscreen_applied = Some(ws.fullscreen);
        if self.settings.fullscreen != ws.fullscreen {
            self.settings.fullscreen = ws.fullscreen;
            self.settings.save();
        }
        let size = window.inner_size();
        self.fit_renderer(size);
        self.frame();
        window.set_visible(true);
        window.focus_window();
        update::announce_shown();
    }

    /// Updates (desktop): say when one is ready, switch to it at a good moment (the next
    /// portal, or now on the character list), and see the switch through.
    #[cfg(not(target_arch = "wasm32"))]
    fn advance_update(&mut self) {
        let now = self.now();
        let Some(updater) = &self.updater else { return };
        if let update::Status::Ready { version } = updater.status() {
            if self.update_told != version {
                self.update_told = version.clone();
                if let Phase::Playing(game) = &mut self.phase {
                    game.add_chat("", "", &tf!("Version {version} is ready: it starts when you next take a portal.", version), 0, 0, -1, now);
                }
            }
            if self.handover.is_none() && !self.handover_failed {
                match &mut self.phase {
                    Phase::Playing(game) => game.hold_reconnect = true,
                    Phase::Menu => {
                        if self.front.at_rest() && self.request.is_none() && !self.changelog.open {
                            self.start_handover(None);
                        }
                    }
                }
            }
        }
        // A portal kept for the new version.
        if self.handover.is_none() {
            let held = match &self.phase {
                Phase::Playing(game) => game.held.as_ref().map(|r| {
                    let (host, port) = game.reconnect_target(r);
                    update::ResumeGame { host, port, game_id: r.game_id, key_time: r.key_time, key: r.key.0.clone(), char_id: game.char_id, name: r.name.clone() }
                }),
                Phase::Menu => None,
            };
            if held.is_some() {
                self.start_handover(held);
            }
        }
        let Some(handover) = &mut self.handover else { return };
        match handover.poll() {
            update::HandoverState::Waiting => {}
            update::HandoverState::Shown => {
                log::info!("updates: the new version took over");
                self.quit = true;
            }
            update::HandoverState::Failed(why) => {
                log::warn!("updates: {why}");
                self.handover = None;
                self.handover_failed = true;
                if let Phase::Playing(game) = &mut self.phase {
                    game.hold_reconnect = false;
                    if let Some(r) = game.held.take() {
                        game.fallback_to_nexus = true;
                        game.reconnect(&r);
                    }
                    game.add_chat("*Error*", "", tr("The new version couldn't start; it will the next time you open the game."), 0, 0, -1, now);
                }
            }
        }
    }

    /// Start the new version, handing it the login, the window, the chat and (in the game) the
    /// portal to go through.
    #[cfg(not(target_arch = "wasm32"))]
    fn start_handover(&mut self, game: Option<update::ResumeGame>) {
        let (Some(updater), Some(window)) = (&self.updater, &self.window) else { return };
        let now = self.now();
        let position = window.outer_position().unwrap_or_default();
        let size = window.inner_size();
        let chat = match &self.phase {
            Phase::Playing(g) => g
                .chat
                .iter()
                .map(|c| update::ResumeChat {
                    name: c.name.clone(),
                    recipient: c.recipient.clone(),
                    text: c.text.clone(),
                    name_color: c.name_color,
                    text_color: c.text_color,
                    stars: c.stars,
                    title: c.title,
                    age: now - c.at,
                })
                .collect(),
            Phase::Menu => Vec::new(),
        };
        let (email, password) = self.account.clone().unwrap_or_default();
        let resume = update::Resume {
            from_version: version::VERSION.into(),
            email,
            password,
            hello_key: self.front.list.as_ref().map(|l| l.hello_key.clone()).unwrap_or_default(),
            game,
            window: update::WindowState {
                x: position.x,
                y: position.y,
                width: size.width,
                height: size.height,
                maximized: window.is_maximized(),
                fullscreen: window.fullscreen().is_some(),
            },
            chat,
        };
        match updater.hand_over(&resume) {
            Ok(h) => self.handover = Some(h),
            Err(e) => {
                log::warn!("updates: {e}");
                self.handover_failed = true;
                if let Phase::Playing(game) = &mut self.phase {
                    game.hold_reconnect = false;
                    if let Some(r) = game.held.take() {
                        game.reconnect(&r);
                    }
                }
            }
        }
    }

    /// The changelog to show (the newest release's when one has been seen, else this build's),
    /// and a newer version that's ready to take over.
    fn changelog_entries(&self) -> (Vec<bsk_update::Entry>, Option<String>) {
        #[cfg(not(target_arch = "wasm32"))]
        if let Some(updater) = &self.updater {
            let coming = match updater.status() {
                update::Status::Ready { version } => Some(version),
                _ => None,
            };
            if let Some(latest) = updater.latest().filter(|l| !l.changelog.is_empty()) {
                return (latest.changelog, coming);
            }
            return (version::changelog(), coming);
        }
        (version::changelog(), None)
    }

    /// The version line on the screens, with any update under way.
    fn version_line(&self) -> String {
        let label = version::label();
        #[cfg(not(target_arch = "wasm32"))]
        if let Some(updater) = &self.updater {
            return match updater.status() {
                update::Status::Downloading { version, done, total } => {
                    let pct = done * 100 / total.max(1);
                    format!("{label}  ·  {}", tf!("downloading {version} ({pct}%)", version, pct))
                }
                update::Status::Ready { version } => format!("{label}  ·  {}", tf!("{version} is ready", version)),
                _ => format!("{label}  ·  {}", tr("Changelog")),
            };
        }
        format!("{label}  ·  {}", tr("Changelog"))
    }

    /// Once a version, when the screens or the game first show: a note that it's new.
    fn note_version(&mut self, now: i32) {
        if self.noted_version {
            return;
        }
        let ready = match &self.phase {
            Phase::Menu => matches!(self.front.screen, screens::Screen::Chars | screens::Screen::Home),
            Phase::Playing(game) => game.world.as_ref().is_some_and(|w| w.player().is_some()),
        };
        if !ready {
            return;
        }
        self.noted_version = true;
        if self.settings.seen_version != version::VERSION {
            let first = self.settings.seen_version.is_empty();
            self.settings.seen_version = version::VERSION.into();
            self.settings.save();
            let version = version::VERSION;
            let text = if first { tf!("You're playing version {version}", version) } else { tf!("Updated to version {version}", version) };
            self.changelog.note(text, now);
        }
    }

    /// Ask for the character list again (after a game, or a deletion).
    fn refresh(&mut self) {
        if let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) {
            self.request = Some((Request::CharList { auto_play: false }, endpoint.char_list(email, password)));
        }
    }

    fn front_action(&mut self, action: screens::Action) {
        use screens::{Action, Screen};
        match action {
            Action::SignIn => self.sign_in(false),
            Action::Register => {
                let f = &self.front.fields;
                let (name, email, password) = (f[screens::NAME].text.trim().to_owned(), f[screens::EMAIL].text.trim().to_owned(), f[screens::PASSWORD].text.clone());
                if let Some(p) = login::check_register(&name, &email, &password, &f[screens::CONFIRM].text) {
                    self.front.message = Some((p.into(), true));
                    return;
                }
                let Some(endpoint) = &self.endpoint else { return };
                let guest = self.account.as_ref().filter(|_| self.guest).map(|(g, p)| (g.as_str(), p.as_str()));
                self.request = Some((Request::Register, endpoint.register(&email, &password, &name, guest)));
                self.front.busy = if guest.is_some() { tr("Saving your progress…") } else { tr("Creating your account…") }.into();
                self.front.message = None;
                self.front.show(Screen::Busy);
            }
            Action::Play(id) => self.play(Join::Load { char_id: id }),
            Action::Create(class, skin, hard) => self.play(Join::Create { class_type: class, skin_type: skin, hard }),
            Action::BuySlot(gold) => {
                let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) else { return };
                self.request = Some((Request::BuySlot, endpoint.buy_slot(email, password, gold)));
            }
            Action::BuySkin(skin) => {
                let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) else { return };
                self.request = Some((Request::BuySkin(skin), endpoint.buy_skin(email, password, skin)));
            }
            Action::ChangePassword => {
                let f = &self.front.fields;
                let (current, new) = (f[screens::PASSWORD].text.clone(), f[screens::NEW_PASSWORD].text.clone());
                let problem = if current.is_empty() || new.is_empty() {
                    Some(tr("Fill in every field."))
                } else if new != f[screens::NEW_CONFIRM].text {
                    Some(tr("The new passwords don't match."))
                } else if new.chars().count() < login::MIN_PASSWORD {
                    Some(tr("Passwords need at least 6 characters."))
                } else {
                    None
                };
                if let Some(p) = problem {
                    self.front.message = Some((p.into(), true));
                    return;
                }
                let (Some(endpoint), Some((email, _))) = (&self.endpoint, &self.account) else { return };
                self.request = Some((Request::ChangePassword(new.clone()), endpoint.change_password(email, &current, &new)));
                self.front.message = None;
            }
            Action::ViewDeath(char_id) => {
                let account_id = self.front.list.as_ref().map(|l| l.account_id);
                if let (Some(endpoint), Some(account_id)) = (&self.endpoint, account_id) {
                    self.request = Some((Request::Fame, endpoint.char_fame(account_id, char_id)));
                    self.fame_of = Some((account_id, char_id));
                    self.front.death_from_graveyard = true;
                    self.front.death_from_legends = false;
                    self.front.busy = tr("Reading the gravestone…").into();
                    self.front.show(screens::Screen::Busy);
                }
            }
            Action::ViewDeathOf(account_id, char_id) => {
                if let Some(endpoint) = &self.endpoint {
                    self.request = Some((Request::Fame, endpoint.char_fame(account_id, char_id)));
                    self.fame_of = Some((account_id, char_id));
                    self.front.death_from_graveyard = false;
                    self.front.death_from_legends = true;
                    self.front.busy = tr("Reading the gravestone…").into();
                    self.front.show(screens::Screen::Busy);
                }
            }
            Action::WatchReplay => {
                if let Some(file) = &self.replay_file {
                    let mut v = replay::Viewer::new(file.clone());
                    if let Some((a, c)) = self.fame_of {
                        v = v.with_id(bsk_net::replay::ReplayId::Death(a, c));
                    }
                    self.open_replay(v, screens::Screen::Death);
                }
            }
            Action::WatchSaved(id) => {
                if let Some(endpoint) = &self.endpoint {
                    let id = bsk_net::replay::ReplayId::Saved(id);
                    self.replay_fetch = Some((id, endpoint.replay_of(id)));
                    self.front.busy = tr("Loading the replay…").into();
                    self.front.show(screens::Screen::Busy);
                }
            }
            Action::Legends(span) => {
                if let Some(endpoint) = &self.endpoint {
                    self.front.legends = None;
                    self.front.recent = None;
                    self.front.saved = None;
                    self.request = Some(if span == screens::TIMESPANS[screens::RECENT].0 {
                        (Request::RecentDeaths, endpoint.recent_deaths())
                    } else if span == screens::TIMESPANS[screens::SAVED].0 {
                        (Request::SavedDeaths, endpoint.saved_deaths())
                    } else {
                        (Request::Legends, endpoint.legends(span))
                    });
                }
            }
            Action::Delete(id) => {
                let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) else { return };
                self.request = Some((Request::Delete, endpoint.delete_char(email, password, id)));
            }
            Action::Logout => self.logout(),
            Action::Changelog => self.changelog.show(),
            Action::Options => self.options_ui.show(),
            Action::PlayAsGuest => self.play_as_guest(),
            Action::Quit => self.quit = true,
            Action::DiscordCode => {
                let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) else { return };
                self.request = Some((Request::DiscordCode, endpoint.discord_code(email, password)));
                self.front.message = None;
            }
            Action::DiscordUnlink => {
                let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) else { return };
                self.request = Some((Request::DiscordUnlink, endpoint.discord_unlink(email, password)));
                self.front.message = None;
            }
            Action::OpenDiscord => login::open_link(&format!("https://{}", screens::DISCORD_INVITE)),
            Action::OpenGoldStore => login::open_link(screens::GOLD_STORE),
            Action::OpenAdminDashboard => login::open_link(screens::ADMIN_DASHBOARD),
            Action::SpriteEditor => {
                self.sprite_editor.open();
                self.front.show(screens::Screen::Sprites);
            }
        }
    }

    fn logout(&mut self) {
        self.account = None;
        // A guest's login stays on this device: Play brings them back.
        self.guest = false;
        self.front.guest = false;
        self.front.list = None;
        self.front.discord_code = None;
        self.discord_code_at = None;
        self.front.set_field(screens::PASSWORD, String::new());
        self.front.message = None;
        // the kept sign-in token is ended on the server too
        self.keep_login(None);
        self.signed_in_with_token = false;
        self.token_asked = false;
        self.token_request = None;
        self.front.show(screens::Screen::Home);
    }

    /// Into the game with this character (or a new one), on the chosen server.
    fn play(&mut self, join: Join) {
        let (Some(endpoint), Some((email, password)), Some(list)) = (&self.endpoint, &self.account, &self.front.list) else { return };
        let Some(server) = list.servers.get(self.front.server).or(list.servers.first()) else {
            self.front.message = Some((tr("The account server lists no world servers.").into(), true));
            return;
        };
        log::info!("{join:?} on {} ({}:{})", server.name, server.host, server.port);
        let hello = HelloParams {
            build_version: bsk_net::login::BUILD_VERSION.into(),
            game_id: NEXUS_GAME_ID,
            guid: bsk_net::login::seal(&list.hello_key, email),
            password: bsk_net::login::seal(&list.hello_key, password),
            key_time: -1,
            key: vec![],
        };
        let mut game = Game::start(endpoint.target(&server.host, server.port), hello, join);
        game.chat = std::mem::take(&mut self.chat_log);
        // The camera as it was left (Parameters' cameraAngle).
        if let Some(a) = self.settings.camera_angle {
            game.camera_angle = a;
        }
        self.phase = Phase::Playing(game);
        self.hud = Default::default();
        // the character list's search was for picking this one: it's empty when we come back
        self.front.set_field(screens::SEARCH, String::new());
        self.search_map = 0;
        self.chat_input = None;
        self.chat_history.reset_navigation();
        self.chat_history.unsent = None;
        self.game_menu = false;
        self.npcs.close();
        self.quests.reset();
        self.pass.reset();
        self.community.reset();
        self.vault.reset();
        self.glass.reset();
        self.glass_feed_request = None;
        if std::mem::take(&mut self.replay_over_game) {
            self.replay = None;
            self.comments_request = None;
        }
        self.collection.reset();
        self.pet_pen.reset();
        self.key_pets.reset();
        self.npc_request = None;
        self.keys.clear();
    }

    /// A character's fame summary (or why there's none): its death spin first, then the summary.
    /// Someone else's (the Legends, Recent Deaths) or an old one (the graveyard) goes straight to
    /// the summary, whose line says what the spin won: the reel is for your own death.
    fn show_fame(&mut self, fame: Result<bsk_net::account::FameSummary, String>) {
        use screens::Screen;
        match fame {
            Ok(summary) => {
                let spun = summary.spin.is_some() && !self.front.death_from_legends && !self.front.death_from_graveyard;
                self.front.death = Some(summary);
                // and its replay, read while the summary counts up
                self.replay_file = None;
                self.replay = None;
                self.front.replay = screens::ReplayState::None;
                if let (Some((a, c)), Some(endpoint)) = (self.fame_of, &self.endpoint) {
                    self.replay_request = Some(endpoint.replay(a, c));
                    self.front.replay = screens::ReplayState::Loading;
                }
                self.front.show(if spun { Screen::Spin } else { Screen::Death });
                let now = self.now();
                if let Some(a) = &mut self.audio {
                    a.play("death_screen", 1.0, false, now);
                }
            }
            Err(e) => {
                self.front.message = Some((tf!("You died. ({e})", e), true));
                self.front.show(Screen::Chars);
            }
        }
        // The list behind it, for afterwards.
        self.refresh();
    }

    /// Leave the game for the character list, saying why.
    fn leave_game(&mut self, why: Option<String>) {
        let mut death = None;
        if let Phase::Playing(game) = &mut self.phase {
            if game.died {
                death = Some(game.char_id);
            }
            game.close();
            // the chat log stays for the next character played
            self.chat_log = std::mem::take(&mut game.chat);
        }
        self.phase = Phase::Menu;
        self.game_menu = false;
        self.npcs.close();
        self.quests.reset();
        self.pass.reset();
        self.community.reset();
        self.vault.reset();
        self.glass.reset();
        self.glass_feed_request = None;
        if std::mem::take(&mut self.replay_over_game) {
            self.replay = None;
            self.comments_request = None;
        }
        self.collection.reset();
        self.pet_pen.reset();
        self.key_pets.reset();
        self.npc_request = None;
        self.mouse_down = false;
        self.front.message = why.map(|w| (w, true));
        self.front.show(screens::Screen::Chars);
        // After a death: the fame summary first (FameView), then the list.
        let account_id = self.front.list.as_ref().map(|l| l.account_id);
        self.front.death_from_graveyard = false;
        self.front.death_from_legends = false;
        let asked = std::mem::take(&mut self.death_fame_asked);
        if let (Some(char_id), Some(account_id), Some(endpoint)) = (death, account_id, &self.endpoint) {
            self.fame_of = Some((account_id, char_id));
            self.front.message = None;
            // asked for as it died: shown now if it came while the death played out
            if let Some(fame) = self.death_fame.take() {
                self.show_fame(fame);
                return;
            }
            if !(asked && matches!(self.request, Some((Request::Fame, _)))) {
                self.request = Some((Request::Fame, endpoint.char_fame(account_id, char_id)));
            }
            self.front.busy = tr("Counting your fame…").into();
            self.front.show(screens::Screen::Busy);
        } else {
            self.death_fame = None;
            self.refresh();
        }
    }

    /// The NPC window's side of things: the server's answers to names and guilds, fetching
    /// what the window shows, and what the account server sent back.
    fn advance_npcs(&mut self) {
        let now = self.now();
        let Phase::Playing(game) = &mut self.phase else { return };
        if let Some((ok, why)) = game.name_result.take() {
            self.npcs.answer(npc::Prompt::Name, ok, &why);
        }
        if let Some((ok, why)) = game.guild_result.take() {
            self.npcs.answer(npc::Prompt::Guild, ok, &why);
        }
        let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) else { return };
        // The signs over objects: fetched while one is near, and taken when they come.
        if self.signs.want_arena(now) {
            self.signs.request = Some(endpoint.arena_leaderboard(1, None, None));
        }
        if let Some(response) = self.signs.request.as_ref().and_then(|p| p.take()) {
            self.signs.request = None;
            if let Ok(board) = login::reached(response).and_then(|x| bsk_net::account::parse_arena_board(&x)) {
                self.signs.set_arena(&board.runs, board.season);
            }
        }
        // the Crucible Leaderboard's: its best solo and group climbs
        if self.signs.want_crucible(now) {
            self.signs.crucible_request = Some(endpoint.crucible_leaderboard(50, None));
        }
        if let Some(response) = self.signs.crucible_request.as_ref().and_then(|p| p.take()) {
            self.signs.crucible_request = None;
            if let Ok(board) = login::reached(response).and_then(|x| bsk_net::account::parse_crucible_board(&x)) {
                self.signs.set_crucible(&board);
            }
        }
        // ... and the Hall of Champions' statues
        if self.hall.want(now, game.map_name() == "Nexus") {
            self.hall.request = Some(endpoint.champions(""));
        }
        if let Some(response) = self.hall.request.as_ref().and_then(|p| p.take()) {
            self.hall.request = None;
            if let Ok(data) = login::reached(response).and_then(|x| bsk_net::account::parse_champions(&x)) {
                self.hall.set(&data, now);
            }
        }
        let my_name = game.world.as_ref().and_then(|w| w.player()).and_then(|p| p.name()).unwrap_or("").to_owned();
        if self.npcs.reload_at.is_some_and(|t| now >= t) && self.npc_request.is_none() {
            self.npcs.reload_at = None;
            self.npc_request = match self.npcs.window {
                Some(npc::Window::Board { .. }) => Some((NpcRequest::Board, endpoint.guild_board(email, password))),
                Some(npc::Window::Members { .. }) => Some((NpcRequest::Members, endpoint.guild_members(email, password))),
                Some(npc::Window::Potions { .. }) => Some((NpcRequest::Potions, endpoint.potions(email, password))),
                Some(npc::Window::Leaderboard { solo, crucible: true, .. }) => {
                    Some((NpcRequest::Leaderboard(solo, None, true), endpoint.crucible_leaderboard(npc::LEADERBOARD_RUNS, Some(solo))))
                }
                Some(npc::Window::Leaderboard { solo, season, .. }) => {
                    Some((NpcRequest::Leaderboard(solo, season, false), endpoint.arena_leaderboard(npc::LEADERBOARD_RUNS, Some(solo), season)))
                }
                Some(npc::Window::Champions(_)) => Some((NpcRequest::Champions, endpoint.champions(&my_name))),
                Some(npc::Window::Weekly { .. }) => Some((NpcRequest::Weekly, endpoint.weekly_stats())),
                _ => None,
            };
        }
        let Some((_, pending)) = &self.npc_request else { return };
        let Some(response) = pending.take().map(login::reached) else { return };
        let Some((kind, _)) = self.npc_request.take() else { return };
        use bsk_net::account as acc;
        match (kind, &mut self.npcs.window) {
            (NpcRequest::Board, Some(npc::Window::Board { text, error, .. })) => match response.and_then(|b| acc::text_answer(&b)) {
                Ok(b) => *text = Some(b),
                Err(e) => *error = Some(e),
            },
            (NpcRequest::SetBoard, Some(npc::Window::Board { error, .. })) => {
                if let Err(e) = response.and_then(|b| acc::text_answer(&b)) {
                    *error = Some(e);
                }
            }
            (NpcRequest::Members, Some(npc::Window::Members { list, error, page })) => match response.and_then(|x| acc::parse_guild(&x)) {
                Ok(l) => {
                    *page = (*page).min(l.members.len().saturating_sub(1) / 10);
                    (*list, *error) = (Some(l), None);
                }
                Err(e) => *error = Some(e),
            },
            (NpcRequest::Potions, Some(npc::Window::Potions { counts, error })) => match response.and_then(|x| acc::parse_potions(&x)) {
                Ok(c) => (*counts, *error) = (Some(c), None),
                Err(e) => *error = Some(e),
            },
            // an answer for another tab, from before a switch, is dropped (the switch asked again)
            (NpcRequest::Leaderboard(asked, asked_season, asked_crucible), Some(npc::Window::Leaderboard { solo, season, board, seasons, error, crucible }))
                if asked == *solo && asked_season == *season && asked_crucible == *crucible =>
            {
                let parsed = response.and_then(|x| if asked_crucible { acc::parse_crucible_board(&x) } else { acc::parse_arena_board(&x) });
                match parsed {
                    Ok(b) => {
                        if !b.seasons.is_empty() {
                            *seasons = b.seasons.clone();
                        }
                        (*board, *error) = (Some(b), None);
                    }
                    Err(e) => *error = Some(e),
                }
            }
            (NpcRequest::Champions, Some(npc::Window::Champions(view))) => {
                match response.and_then(|x| acc::parse_champions(&x)) {
                    Ok(data) => {
                        self.hall.set(&data, now);
                        // not ranked yet: ask again soon; else keep it current while open
                        self.npcs.reload_at = Some(now + if data.pending { 5_000 } else { 60_000 });
                        view.set(data, now);
                    }
                    Err(e) => view.error = Some(e),
                }
            }
            (NpcRequest::Weekly, Some(npc::Window::Weekly { stats, error })) => match response.and_then(|x| acc::parse_weekly_stats(&x)) {
                Ok(w) => {
                    (*stats, *error) = (Some(w), None);
                    // kept current while open
                    self.npcs.reload_at = Some(now + 30_000);
                }
                Err(e) => *error = Some(e),
            },
            _ => {}
        }
    }

    /// Opens a replay in the viewer: as a menu screen (Back goes to `back`), or over the game
    /// while playing (from the Scrying Glass; Back goes back to the glass).
    fn open_replay(&mut self, mut v: replay::Viewer, back: screens::Screen) {
        v.can_comment = self.account.is_some() && !self.guest;
        self.replay = Some(v);
        if matches!(self.phase, Phase::Playing(_)) {
            self.replay_over_game = true;
        } else {
            self.replay_over_game = false;
            self.replay_back = back;
            self.front.show(screens::Screen::Replay);
        }
    }

    /// What the replay viewer asked for (Back, its comments, a comment).
    fn replay_outs(&mut self) {
        let Some(v) = self.replay.as_mut() else { return };
        for out in v.take_out() {
            match out {
                replay::Out::Back => {
                    if self.replay_over_game {
                        self.replay_over_game = false;
                        self.replay = None;
                        self.comments_request = None;
                        return;
                    }
                    self.front.show(self.replay_back);
                }
                replay::Out::LoadComments(id) => {
                    if let Some(endpoint) = &self.endpoint {
                        self.comments_request = Some((false, endpoint.comments(id)));
                    }
                }
                replay::Out::Comment(id, text) => {
                    if let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) {
                        self.comments_request = Some((true, endpoint.comment(email, password, id, &text)));
                    }
                }
            }
        }
    }

    /// The answers about replays: one asked for by name (opened), its comments, and the
    /// Scrying Glass's list.
    fn advance_replays(&mut self) {
        self.replay_outs();
        if let Some((id, response)) = self.replay_fetch.as_ref().and_then(|(id, p)| p.take().map(|r| (*id, r))) {
            self.replay_fetch = None;
            let playing = matches!(self.phase, Phase::Playing(_));
            match login::reached(response).and_then(|xml| bsk_net::replay::parse_answer(&xml)) {
                Ok(file) => {
                    // from the menu's Busy screen, Back goes to the legends
                    self.open_replay(replay::Viewer::new(file).with_id(id), screens::Screen::Legends);
                }
                Err(e) => {
                    log::info!("no replay {}: {e}", id.name());
                    if !playing {
                        self.front.message = Some((tr("That replay is no longer kept.").into(), true));
                        self.front.show(screens::Screen::Legends);
                    }
                }
            }
        }
        if let Some((posted, response)) = self.comments_request.as_ref().and_then(|(posted, p)| p.take().map(|r| (*posted, r))) {
            self.comments_request = None;
            if let Some(v) = self.replay.as_mut() {
                v.set_comments(login::reached(response).and_then(|xml| bsk_net::replay::parse_comments(&xml)), posted);
            }
        }
        if let Some(response) = self.glass_feed_request.as_ref().and_then(|p| p.take()) {
            self.glass_feed_request = None;
            let now = self.now();
            self.glass.set_feed(login::reached(response).and_then(|xml| bsk_net::replay::parse_feed(&xml)), now);
        }
    }

    /// Move through the sign-in steps as their answers arrive.
    fn advance(&mut self) {
        self.advance_npcs();
        self.advance_replays();
        self.advance_token();
        // a death's replay, read
        if let Some(response) = self.replay_request.as_ref().and_then(|p| p.take()) {
            self.replay_request = None;
            match login::reached(response).and_then(|xml| bsk_net::replay::parse_answer(&xml)) {
                Ok(file) => {
                    self.replay_file = Some(file);
                    self.front.replay = screens::ReplayState::Ready;
                    if std::mem::take(&mut self.replay_auto) {
                        self.front_action(screens::Action::WatchReplay);
                    }
                }
                Err(e) => {
                    log::info!("no replay: {e}");
                    self.front.replay = screens::ReplayState::Missing;
                }
            }
        }
        // A game that ended (death, disconnect) goes back to the character list; a scripted shot
        // stays on the game, unless it died (to show the death spin and summary).
        // The fame summary is asked for as soon as we die, to be ready once the death is shown.
        if let (Phase::Playing(game), None) = (&self.phase, &self.request) {
            let account_id = self.front.list.as_ref().map(|l| l.account_id);
            if let (true, false, Some(account_id), Some(endpoint)) = (game.dying.is_some(), self.death_fame_asked, account_id, &self.endpoint) {
                self.request = Some((Request::Fame, endpoint.char_fame(account_id, game.char_id)));
                self.fame_of = Some((account_id, game.char_id));
                self.death_fame_asked = true;
            }
        }
        if let Phase::Playing(game) = &self.phase {
            if game.ended && (self.shot.is_none() || game.died) {
                let why = game.status.clone();
                self.leave_game(Some(why));
            }
        }
        // A Discord code showing: has the bot taken it? The character list says, asked for every
        // few seconds; the code is dropped when it has run out.
        if let (Some(at), true) = (self.discord_code_at, self.front.discord_code.is_some()) {
            if at.elapsed().as_secs() >= DISCORD_CODE_SECS {
                self.front.discord_code = None;
                self.discord_code_at = None;
            } else if matches!(self.phase, Phase::Menu)
                && self.front.screen == screens::Screen::Discord
                && self.request.is_none()
                && self.discord_asked.is_none_or(|t| t.elapsed().as_secs() >= DISCORD_ASK_SECS)
            {
                self.discord_asked = Some(Instant::now());
                self.refresh();
            }
        }
        let Some((_, pending)) = &self.request else { return };
        let Some(response) = pending.take() else { return };
        let Some((kind, _)) = self.request.take() else { return };
        use screens::Screen;
        self.front.signing_in = false;
        // the account server answered (rather than couldn't be reached)
        let answered = response.is_ok();
        match kind {
            Request::CharList { auto_play } => match login::parse_char_list(response) {
                // Older account servers answered an unknown email with a made-up guest list
                // (account 0) that couldn't play: that's no sign-in.
                Ok(list) if list.account_id <= 0 && self.front.list.is_none() => {
                    self.account = None;
                    self.front.message = Some((tr("No account uses that email.").into(), true));
                    if self.front.screen != Screen::Home {
                        self.front.show(Screen::Login);
                    }
                }
                Ok(list) => {
                    // "Remember me" keeps a sign-in token, never the password: one is asked for once
                    // after signing in with the password (a remembered token is kept already).
                    if let (Some((email, password)), false, false) = (self.account.clone(), self.test_login, self.guest) {
                        if !self.front.remember {
                            self.keep_login(None);
                        } else if !self.signed_in_with_token && !self.token_asked {
                            if let Some(endpoint) = &self.endpoint {
                                self.token_request = Some((email.clone(), endpoint.token(&email, &password)));
                                self.token_asked = true;
                            }
                        }
                    }
                    // The server chosen last time (preferredServer), else the one showing.
                    self.front.server = list
                        .servers
                        .iter()
                        .position(|s| s.name == self.settings.preferred_server)
                        .unwrap_or(self.front.server)
                        .min(list.servers.len().saturating_sub(1));
                    let first = list.chars.iter().find(|c| !c.dead).map(|c| c.id);
                    // The Discord bot took the code that was showing.
                    if self.front.discord_code.is_some() && list.discord.is_some() {
                        self.front.discord_code = None;
                        self.discord_code_at = None;
                        self.front.message = Some((tr("Discord linked. A first link puts a Potion of Maxy in your vault's gift chest.").into(), false));
                    }
                    self.front.list = Some(list);
                    self.front.guest = self.guest;
                    if matches!(self.phase, Phase::Menu) {
                        if self.front.screen == Screen::Busy || self.front.screen == Screen::Login {
                            self.front.show(Screen::Chars);
                        }
                        // `--screen`: straight to a screen that's otherwise a click away.
                        match self.screen_test.take().as_deref() {
                            Some("home") => self.front.show(Screen::Home),
                            Some("account") => self.front.show(Screen::Account),
                            Some("discord") => self.front.show_discord(),
                            // a class's page, by its type: `class:0x031f`
                            Some(s) if s.starts_with("class:0x") => {
                                if let Ok(t) = u16::from_str_radix(&s[8..], 16) {
                                    self.front.show(Screen::Class(t));
                                }
                            }
                            Some(s) if s.starts_with("sprites") => {
                                self.front_action(screens::Action::SpriteEditor);
                                self.sprite_editor.test_screen(s);
                            }
                            // a death saved's replay: `replay:s:<save>`
                            Some(s) if s.starts_with("replay:s:") => {
                                if let Ok(id) = s[9..].parse() {
                                    self.front_action(screens::Action::WatchSaved(id));
                                }
                            }
                            // the Legends at a tab: `legends:week` ... `legends:recent`, `legends:saved`
                            Some(s) if s.starts_with("legends") => {
                                let span = s.strip_prefix("legends:").unwrap_or("week");
                                if let Some(i) = screens::TIMESPANS.iter().position(|t| t.0 == span) {
                                    self.front.timespan = i;
                                    self.front.show(Screen::Legends);
                                    self.front_action(screens::Action::Legends(screens::TIMESPANS[i].0));
                                }
                            }
                            // a death's summary and its replay: `replay:<account>:<character>`
                            Some(s) if s.starts_with("replay:") => {
                                let ids: Vec<i32> = s[7..].split(':').filter_map(|n| n.parse().ok()).collect();
                                if let [account, char_id] = ids[..] {
                                    self.replay_auto = true;
                                    self.front_action(screens::Action::ViewDeathOf(account, char_id));
                                }
                            }
                            Some("discord-code") => {
                                self.front.show_discord();
                                self.front_action(screens::Action::DiscordCode);
                            }
                            _ => {}
                        }
                        match (auto_play, first) {
                            (true, Some(id)) => self.play(Join::Load { char_id: id }),
                            // A test account with no one living: a new Wizard.
                            (true, None) => self.play(Join::Create { class_type: 0x030e, skin_type: 0, hard: false }),
                            _ => {}
                        }
                    }
                }
                Err(mut e) => {
                    // A guest login the server no longer knows (its data was reset): forget it,
                    // and Play makes a new one.
                    if self.guest && self.front.list.is_none() {
                        login::keep_guest(None);
                        self.guest = false;
                    }
                    if self.front.list.is_none() {
                        // A remembered login the server turned down (its token ended with a new
                        // password, or ran out): forgotten, so the next start asks for the password.
                        if answered && !self.test_login && !self.guest && self.account.is_some() && self.account == login::remembered() {
                            login::remember(None);
                            // nothing was typed, so no "wrong password"
                            if login::is_wrong_login(&e) {
                                e = tr("You've been signed out. Sign in again.").into();
                            }
                        }
                        self.account = None;
                        // A remembered login that failed behind the main menu says so there.
                        if self.front.screen != Screen::Home {
                            self.front.show(Screen::Login);
                        }
                    }
                    self.front.message = Some((e, true));
                }
            },
            Request::Register => match login::parse_success(response) {
                Ok(()) => {
                    // A guest's progress is the new account's now.
                    if self.guest {
                        login::keep_guest(None);
                    }
                    self.sign_in(false);
                }
                Err(e) => {
                    self.front.message = Some((e, true));
                    self.front.show(Screen::Register);
                }
            },
            Request::Delete => match login::parse_success(response) {
                Ok(()) => self.refresh(),
                Err(e) => self.front.message = Some((e, true)),
            },
            Request::BuySlot => match login::parse_success(response) {
                Ok(()) => {
                    self.front.message = Some((tr("You have a new character slot.").into(), false));
                    self.refresh();
                }
                Err(e) => self.front.message = Some((e, true)),
            },
            Request::BuySkin(skin) => match login::parse_success(response) {
                Ok(()) => {
                    self.front.skin = skin;
                    self.front.message = Some((tr("Skin bought.").into(), false));
                    self.refresh();
                }
                Err(e) => self.front.message = Some((e, true)),
            },
            Request::ChangePassword(new) => match login::parse_success(response) {
                Ok(()) => {
                    if let Some((email, password)) = &mut self.account {
                        *password = new.clone();
                        self.signed_in_with_token = false;
                        // The new password ended every sign-in token, the one kept here too: a
                        // new one for it.
                        let email = email.clone();
                        if login::remembered().is_some() {
                            login::remember(None);
                            if let Some(endpoint) = &self.endpoint {
                                self.token_request = Some((email.clone(), endpoint.token(&email, &new)));
                                self.token_asked = true;
                            }
                        }
                    }
                    self.front.set_field(screens::PASSWORD, new);
                    self.front.message = Some((tr("Password changed.").into(), false));
                    self.front.show(Screen::Chars);
                }
                Err(e) => self.front.message = Some((e, true)),
            },
            Request::Legends => match login::reached(response).and_then(|xml| bsk_net::account::parse_fame_list(&xml)) {
                Ok(list) => self.front.legends = Some(list),
                Err(e) => {
                    self.front.legends = Some(Vec::new());
                    self.front.message = Some((e, true));
                }
            },
            Request::RecentDeaths => match login::reached(response).and_then(|xml| bsk_net::account::parse_recent_deaths(&xml)) {
                Ok(list) => self.front.recent = Some(list),
                Err(e) => {
                    self.front.recent = Some(Vec::new());
                    self.front.message = Some((e, true));
                }
            },
            Request::SavedDeaths => match login::reached(response).and_then(|xml| bsk_net::account::parse_saved_deaths(&xml)) {
                Ok(list) => self.front.saved = Some(list),
                Err(e) => {
                    self.front.saved = Some((0, Vec::new()));
                    self.front.message = Some((e, true));
                }
            },
            Request::DiscordCode => match login::parse_discord_code(response) {
                Ok(code) => {
                    self.front.discord_code = Some(code);
                    self.discord_code_at = Some(Instant::now());
                    self.discord_asked = Some(Instant::now());
                }
                Err(e) => {
                    self.front.message = Some((e, true));
                    // Linked meanwhile (from another device), or no longer offered: the list says.
                    self.refresh();
                }
            },
            Request::DiscordUnlink => match login::parse_success(response) {
                Ok(()) => {
                    if let Some(list) = &mut self.front.list {
                        list.discord = None;
                    }
                    self.front.message = Some((tr("Discord unlinked.").into(), false));
                }
                Err(e) => {
                    self.front.message = Some((e, true));
                    self.refresh();
                }
            },
            Request::Guest => match login::parse_guest(response) {
                Ok((guid, password)) => {
                    login::keep_guest(Some((&guid, &password)));
                    self.sign_in_as_guest(guid, password, true);
                }
                Err(e) => {
                    self.front.message = Some((e, true));
                    self.front.show(Screen::Home);
                }
            },
            Request::Fame => {
                let fame = login::reached(response).and_then(|xml| bsk_net::account::parse_char_fame(&xml));
                if matches!(self.phase, Phase::Playing(_)) {
                    // still dying: kept until the death has been shown
                    self.death_fame = Some(fame);
                } else {
                    self.show_fame(fame);
                }
            }
        }
    }

    /// Play what the game and the screens asked for; follow the map's music.
    fn update_audio(&mut self, now: i32) {
        let Some(audio) = &mut self.audio else { return };
        audio.settings = self.settings.sound;
        // Scripted input (tests) counts as the player doing something.
        if self.holds_from.is_some() {
            audio.wake();
        }
        if std::mem::take(&mut self.front.clicked) {
            audio.play("button_click", 1.0, false, now);
        }
        for name in self.front.sounds.drain(..) {
            audio.play(name, 0.7, false, now);
        }
        match &mut self.phase {
            Phase::Playing(game) => {
                for (name, volume, shot) in game.sounds.drain(..) {
                    audio.play(&name, volume, shot, now);
                }
                // the Bards' songs, made as they're played (`lute.rs`)
                if game.bard_near() {
                    audio.want_lute();
                }
                for cue in game.particles.cues.drain(..) {
                    audio.play_lute(&cue, now);
                }
                for (kind, relation) in game.pings.arrived() {
                    if self.settings.ping_sounds && (relation == 3 || self.settings.pings_from.shows(relation)) {
                        audio.play(pings::sound(kind), if relation == 3 { 0.6 } else { 0.8 }, false, now);
                    }
                }
                if let Some(m) = game.music.take() {
                    audio.music(&m);
                }
            }
            Phase::Menu => audio.music(""),
        }
        audio.update(now);
    }

    /// `TextBox.insertTellPrefix`: "/tell " and the next person back (Shift: forward).
    fn tell_prefix(&mut self) -> String {
        let Phase::Playing(game) = &self.phase else { return "/tell ".into() };
        let n = game.tellers.len();
        if n == 0 {
            return "/tell ".into();
        }
        let t = self.teller as i64 + if self.shift_held { 1 } else { -1 };
        self.teller = t.clamp(0, n as i64 - 1) as usize;
        format!("/tell {} ", game.tellers[self.teller])
    }

    /// Whether the mouse is over the realm's events list (its wheel scrolls it).
    fn events_under_mouse(&mut self) -> bool {
        match &self.phase {
            Phase::Playing(game) => self.events.wheel(game.realm_events.as_ref(), self.mouse, 0),
            _ => false,
        }
    }

    /// Draw for a window of `size` pixels. A phone draws at most twice its CSS pixels
    /// (`touch::page::render_scale`): its three or more a pixel cost much and show little. The
    /// mouse and fingers are scaled by the same share (`input_k`), so the two are only ever set
    /// together, here: otherwise presses land beside what's drawn.
    fn fit_renderer(&mut self, size: winit::dpi::PhysicalSize<u32>) {
        self.input_k = touch::page::render_scale(self.window.as_ref().map_or(1.0, |w| w.scale_factor()));
        let k = self.input_k;
        if let Some(loaded) = &mut self.loaded {
            loaded.renderer.resize(((size.width as f64 * k).round() as u32).max(1), ((size.height as f64 * k).round() as u32).max(1));
        }
    }

    /// Page Up: show the whole recent chat, then older pages; Page Down comes back.
    /// A key pressed or let go (or a mouse button bound like one: `options::MOUSE_KEYS`), with
    /// the text it types: to the window open, the chat line, or the game.
    /// Whether touch play is on: the controls, the phone layout (Options, Touch).
    fn touch_on(&self) -> bool {
        self.settings.touch_mode.touch_on(self.touch.seen, options::phone())
    }

    /// Something is open over the world (a window, a menu, the chat box being typed in).
    fn over_world(&self) -> bool {
        self.game_menu
            || self.options_ui.open
            || self.changelog.open
            || self.market.open
            || self.forge.open
            || self.vault.open
            || self.glass.open
            || self.quests.open
            || self.pass.open
            || self.community.open
            || self.collection.open
            || self.pet_pen.open
            || self.key_pets.open
            || self.npcs.window.is_some()
            || self.chat_input.is_some()
            || self.replay_over_game
            || self.hud.drag.is_some()
    }

    /// Touch play this frame: on or off, the controls up or not, and what the fingers did since
    /// the last frame (clicks, scrolling, the buttons).
    fn touch_frame(&mut self, now: i32) {
        self.touch.on = self.touch_on();
        // what the phone's keyboard typed, as keys (F24 carrying the text: no control has it)
        #[cfg(target_arch = "wasm32")]
        for typed in web::take_typed() {
            let (code, text, times) = match typed {
                web::Typed::Text(t) => (KeyCode::F24, Some(t), 1),
                web::Typed::Back(n) => (KeyCode::Backspace, None, n),
                web::Typed::Enter => (KeyCode::Enter, None, 1),
            };
            for _ in 0..times {
                self.key_input(code, true, false, text.clone());
                self.key_input(code, false, false, None);
            }
        }
        let Some((w, h)) = self.loaded.as_ref().map(|l| l.renderer.size()) else { return };
        let px = touch_px(&self.window, self.input_k);
        // by touch, windows keep their text at 10 CSS pixels or more, scrolling when taller
        // than the screen
        hud::page::begin(if self.touch.on { 0.8 * px } else { 0.0 });
        let lay = layout_for((w, h), self.touch.on, px, self.hud.card_open);
        // a phone held upright plays nothing (`draw_turn_sideways`)
        if self.touch_portrait() {
            self.touch.clear();
            self.touch_controls = false;
            return;
        }
        let in_world = matches!(&self.phase, Phase::Playing(g) if g.world.as_ref().is_some_and(|w| w.player().is_some()) && g.dying.is_none() && g.crawl.is_none() && g.grave.is_none());
        let controls = self.touch.on && in_world && !self.over_world();
        self.touch_controls = controls;
        // lists scroll under a finger everywhere but the free world and the Sprite Editor's canvas
        let painting = matches!(self.phase, Phase::Menu) && self.front.screen == screens::Screen::Sprites;
        let ctx = touch::Ctx {
            controls,
            scrollable: !controls && !painting,
            h: h as f32,
            view_w: lay.column()[0],
            px,
            left_handed: self.settings.touch_left,
            aim_stick: self.settings.aim_stick,
            fullscreen: touch::page::can_fullscreen(),
            size: self.settings.touch_size,
            minimap: (controls && lay.card_over().is_none()).then(|| lay.minimap_box()),
            minimap_end: lay.zoom_under()[0][1] + lay.zoom_under()[0][3],
            card: lay.card_over(),
            safe: lay.safe,
            nexus: matches!(&self.phase, Phase::Playing(g) if g.map_name() != "Nexus"),
        };
        let out = self.touch.update(now, ctx);
        if let (Some(m), false) = (out.mouse, self.mouse_fixed) {
            self.mouse = m;
        }
        self.clicks.extend(out.clicks);
        // a window taller than the screen scrolls first, then the list under the finger
        let mut wheel = out.wheel;
        if out.drag_y != 0.0 && hud::page::room() > 0.0 {
            let taken = hud::page::scroll(out.drag_y as f32);
            if (taken - out.drag_y as f32).abs() < 1.0 {
                wheel = 0.0;
            }
        }
        if wheel != 0.0 {
            self.wheel_lines(wheel);
        }
        self.touch_turn += out.turn;
        self.touch_turn_reset |= out.turn_reset;
        self.pings.events.extend(out.ping);
        for (control, down) in out.controls {
            if down {
                self.touch_control(control);
            }
        }
    }

    /// A phone (touch play, a screen under 700 CSS pixels across) held upright.
    fn touch_portrait(&self) -> bool {
        let Some((w, h)) = self.loaded.as_ref().map(|l| l.renderer.size()) else { return false };
        let px = touch_px(&self.window, self.input_k);
        self.touch.on && h > w && (w as f32 / px) < 700.0
    }

    /// A touch button pressed.
    fn touch_control(&mut self, control: touch::Control) {
        if self.settings.touch_vibrate {
            touch::page::vibrate(12);
        }
        use options::Bind;
        match control {
            touch::Control::Ability => self.touch_binds.push(Bind::Ability),
            touch::Control::Health => self.touch_binds.push(Bind::HealthPotion),
            touch::Control::Magic => self.touch_binds.push(Bind::MagicPotion),
            touch::Control::Autofire => self.autofire = !self.autofire,
            touch::Control::Nexus => self.touch_binds.push(Bind::Nexus),
            touch::Control::Menu => {
                self.game_menu = !self.game_menu;
                self.keys.clear();
            }
            touch::Control::Chat => {
                // (tapped with the box open, it stays as it is)
                if self.chat_input.is_none() {
                    self.chat_input = Some(self.chat_history.open());
                }
                self.keys.clear();
            }
            touch::Control::Fullscreen => touch::page::toggle_fullscreen(),
            // armed in `Touch` itself: the next finger pings
            touch::Control::Ping => {}
        }
    }

    /// The mouse wheel, or a finger scrolling a list: `lines` notches up (positive) or down.
    fn wheel_lines(&mut self, lines: f32) {
        match () {
            // The wheel zooms the minimap, a level a notch, when no window is open.
            _ if self.changelog.open => {
                self.changelog.wheel(lines.round() as i32);
            }
            // On the character list it scrolls the characters.
            _ if matches!(self.phase, Phase::Menu) => {
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                if self.front.screen == screens::Screen::Sprites {
                    self.sprite_editor.wheel(notches as i32);
                } else if let (screens::Screen::Replay, Some(v)) = (self.front.screen, self.replay.as_mut()) {
                    // up shows earlier hits
                    v.wheel(notches as i32);
                } else {
                    self.front.wheel(notches as i32);
                }
            }
            _ if self.pass.open && matches!(self.phase, Phase::Playing(_)) => {
                // The track moves a tier a notch.
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.pass.scroll(-notches as i32);
            }
            _ if self.quests.open && matches!(self.phase, Phase::Playing(_)) => {
                // The achievements scroll a row a notch.
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.quests.scroll(-notches as i32);
            }
            _ if self.market.open && matches!(self.phase, Phase::Playing(_)) => {
                // The market's lists scroll a row a notch.
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.market.scroll(-notches as i32);
            }
            _ if self.collection.open && matches!(self.phase, Phase::Playing(_)) => {
                // the Collection scrolls a row a notch
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.collection.scroll(-notches as i32);
            }
            _ if self.key_pets.open && matches!(self.phase, Phase::Playing(_)) => {
                // the Key & Pet Storage too
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.key_pets.scroll(-notches as i32);
            }
            _ if self.replay_over_game && matches!(self.phase, Phase::Playing(_)) => {
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                if let Some(v) = self.replay.as_mut() {
                    v.wheel(notches as i32);
                }
            }
            _ if self.glass.open && matches!(self.phase, Phase::Playing(_)) => {
                // the watchers' chat scrolls a row a notch
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.glass.scroll(notches as i32, self.mouse);
            }
            _ if self.vault.open && matches!(self.phase, Phase::Playing(_)) => {
                // The vault's chests scroll a row a notch.
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.vault.scroll(-notches as i32);
            }
            _
                if matches!(&self.phase, Phase::Playing(g) if g.realm_events.is_some()) && self.events_under_mouse() =>
            {
                // the realm's events list scrolls a row a notch
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                if let Phase::Playing(game) = &self.phase {
                    self.events.wheel(game.realm_events.as_ref(), self.mouse, notches as i32);
                }
            }
            _
                if (self.chat_input.is_some() || self.chat_scroll.is_some()) && matches!(self.phase, Phase::Playing(_)) =>
            {
                // three rows a notch through the chat's history
                self.wheel += lines;
                let notches = self.wheel.trunc() as i64;
                self.wheel -= notches as f32;
                let at = self.chat_scroll.unwrap_or(0) as i64 + notches * 3;
                self.chat_scroll = if at <= 0 && self.chat_input.is_some() { Some(0) } else if at <= 0 { None } else { Some(at as usize) };
            }
            _ if self.forge.open && matches!(self.phase, Phase::Playing(_)) => {
                // The forge's recipes scroll a row a notch.
                self.wheel += lines;
                let notches = self.wheel.trunc();
                self.wheel -= notches;
                self.forge.scroll(-notches as i32);
            }
            _ => {
                let free = matches!(self.phase, Phase::Playing(_))
                    && !(self.game_menu || self.options_ui.open || self.market.open || self.npcs.window.is_some());
                if free {
                    self.wheel += lines;
                    while self.wheel >= 1.0 {
                        self.wheel -= 1.0;
                        self.hud.minimap_zoom = self.hud.minimap_zoom.saturating_sub(1);
                    }
                    while self.wheel <= -1.0 {
                        self.wheel += 1.0;
                        self.hud.minimap_zoom += 1;
                    }
                }
            }
        }
    }

    fn key_input(&mut self, code: KeyCode, pressed: bool, repeat: bool, text: Option<String>) {
        if let Some(a) = &mut self.audio {
            a.wake();
        }
        // F11 or Alt+Enter: fullscreen (borderless) and back, kept for the next run.
        if pressed && !repeat && (code == KeyCode::F11 || (self.alt_held && code == KeyCode::Enter)) {
            if let Some(window) = &self.window {
                let full = window.fullscreen().is_some();
                #[cfg(not(target_arch = "wasm32"))]
                {
                    self.settings.fullscreen = !full;
                    self.settings.save();
                }
                // The browser's fullscreen needs this key press: not kept.
                #[cfg(target_arch = "wasm32")]
                window.set_fullscreen((!full).then_some(winit::window::Fullscreen::Borderless(None)));
            }
            return;
        }
        if self.changelog.open {
            if pressed {
                self.changelog.key(code);
            }
            self.keys.remove(&code);
            return;
        }
        if self.options_ui.open && matches!(self.phase, Phase::Menu) {
            if pressed && self.options_ui.key(code, &mut self.settings) {
                self.settings.save();
            }
            return;
        }
        // Dying: a key (after a moment) skips to the end; it does nothing else.
        let now = self.now();
        if let Phase::Playing(game) = &mut self.phase {
            // The Duat's opening crawl: Escape, Space or Enter skips it (when it may be
            // skipped); nothing else meanwhile.
            if let Some(at) = game.crawl {
                if pressed && !repeat && crawl::can_skip(now - at, game.crawl_skip) && matches!(code, KeyCode::Escape | KeyCode::Space | KeyCode::Enter) {
                    game.crawl = None;
                    game.say(crawl::DONE);
                }
                self.keys.clear();
                return;
            }
            if let Some(d) = &mut game.dying {
                if pressed && !repeat && d.skipped_at.is_none() && now - d.at >= game::DYING_SKIP_MS {
                    d.skipped_at = Some(now);
                }
                self.keys.clear();
                return;
            }
            // Leaving the grave: the world fades, nothing more to do in it.
            if game.grave.as_ref().is_some_and(|g| g.leaving_at.is_some()) {
                self.keys.clear();
                return;
            }
        }
        if matches!(self.phase, Phase::Menu) {
            // The page's copy or cut event comes straight after the key, before the frame
            // that handles it, so the text goes to the clipboard now.
            #[cfg(target_arch = "wasm32")]
            if pressed && textedit::LineEdit::copies(code, self.ctrl_held, self.shift_held) {
                if let Some(text) = self.front.copyable() {
                    textedit::clipboard::set(text);
                }
            }
            if pressed {
                self.front_keys.push((code, text.clone(), self.ctrl_held, self.shift_held));
            }
            return;
        }
        // A replay over the game (from the Scrying Glass): keys go to it.
        if self.replay_over_game && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                self.front_keys.push((code, text.clone(), self.ctrl_held, self.shift_held));
            }
            self.keys.remove(&code);
            return;
        }
        // The Scrying Glass's big view: keys go to its chat and its arrows.
        if self.glass.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                self.glass.key(code, text.as_deref(), self.ctrl_held, self.shift_held);
            }
            self.keys.remove(&code);
            return;
        }
        // Typing a chat line: keys go to the text, not the game.
        if self.chat_input.is_some() {
            if pressed {
                match code {
                    KeyCode::Enter | KeyCode::NumpadEnter => {
                        if let Some(input) = &mut self.chat_input {
                            let line = std::mem::take(&mut input.text);
                            if !line.trim().is_empty() {
                                self.chat_history.submit(&line);
                                self.chat_send.push(self.chat_channel.send_line(&line));
                            }
                        }
                        self.chat_input = None;
                        self.chat_history.reset_navigation();
                    }
                    KeyCode::Escape => {
                        self.chat_input = None;
                        self.chat_history.reset_navigation();
                    }
                    KeyCode::Tab => {
                        let line = self.tell_prefix();
                        self.chat_history.reset_navigation();
                        self.chat_input = Some(chat_line(line));
                    }
                    KeyCode::ArrowUp => {
                        if let Some(input) = &mut self.chat_input {
                            self.chat_history.navigate(input, true);
                        }
                    }
                    KeyCode::ArrowDown => {
                        if let Some(input) = &mut self.chat_input {
                            self.chat_history.navigate(input, false);
                        }
                    }
                    KeyCode::PageUp | KeyCode::PageDown => {
                        self.scroll_chat(code == KeyCode::PageUp)
                    }
                    _ => {
                        if let Some(input) = &mut self.chat_input {
                            input.key(code, text.as_deref(), self.ctrl_held, self.shift_held);
                        }
                    }
                }
            }
            return;
        }
        if self.market.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                if let Some(l) = &self.loaded {
                    self.market.key(code, text.as_deref(), &l.data);
                }
            }
            self.keys.remove(&code);
            return;
        }
        if self.forge.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                if let Some(l) = &self.loaded {
                    self.forge.key(code, text.as_deref(), &l.data);
                }
            }
            self.keys.remove(&code);
            return;
        }
        if self.vault.open && matches!(self.phase, Phase::Playing(_)) {
            // Ctrl and the Inventory / backpack key turns the HUD's page (the key alone
            // types into the search)
            if pressed && self.ctrl_held && self.settings.bind_of(code) == Some(options::Bind::SwitchTabs) {
                self.hud.page = if self.hud.page == hud::Page::Inventory { hud::Page::Backpack } else { hud::Page::Inventory };
            } else if pressed {
                if let Some(l) = &self.loaded {
                    self.vault.key(code, text.as_deref(), &l.data);
                }
            }
            self.keys.remove(&code);
            return;
        }
        if self.community.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                self.community.key(code);
            }
            self.keys.remove(&code);
            return;
        }
        if self.key_pets.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                self.key_pets.key(code, text.as_deref());
            }
            self.keys.remove(&code);
            return;
        }
        if (self.collection.open || self.pet_pen.open) && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                self.collection.key(code);
                self.pet_pen.key(code);
            }
            self.keys.remove(&code);
            return;
        }
        if self.pass.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                if Some(code) == self.settings.key(options::Bind::Pass) {
                    self.pass.close();
                } else {
                    self.pass.key(code);
                }
            }
            self.keys.remove(&code);
            return;
        }
        if self.quests.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                if Some(code) == self.settings.key(options::Bind::Quests) {
                    self.quests.close();
                } else {
                    self.quests.key(code);
                }
            }
            self.keys.remove(&code);
            return;
        }
        if self.options_ui.open && matches!(self.phase, Phase::Playing(_)) {
            if pressed && self.options_ui.key(code, &mut self.settings) {
                self.settings.save();
            }
            self.keys.remove(&code);
            return;
        }
        if self.npcs.window.is_some() && matches!(self.phase, Phase::Playing(_)) {
            if pressed {
                self.npc_keys.push((code, text.clone()));
            }
            self.keys.remove(&code);
            return;
        }
        if pressed && !repeat && code == KeyCode::Escape {
            if let Phase::Playing(game) = &mut self.phase {
                if game.trade.is_some() {
                    game.trade_cancel();
                    return;
                }
            }
            self.game_menu = !self.game_menu;
            self.keys.clear();
            return;
        }
        if pressed && !repeat && matches!(self.phase, Phase::Playing(_)) {
            use options::Bind;
            let bind = self.settings.bind_of(code).or((code == KeyCode::NumpadEnter).then_some(Bind::Chat));
            if matches!(bind, Some(Bind::ChatUp | Bind::ChatDown)) {
                self.scroll_chat(bind == Some(Bind::ChatUp));
                return;
            }
            if bind != Some(Bind::Tell) {
                if let Phase::Playing(game) = &self.phase {
                    self.teller = game.tellers.len();
                }
            }
            // TextBox's keys: chat, a command, a tell (Tab cycles who to), guild and party.
            let open = match bind {
                Some(Bind::Chat) => Some(self.chat_history.open()),
                Some(Bind::Command) => Some(chat_line("/")),
                Some(Bind::Tell) => Some(chat_line(self.tell_prefix())),
                Some(Bind::GuildChat) => Some(chat_line("/g ")),
                Some(Bind::PartyChat) => Some(chat_line("/p ")),
                _ => None,
            };
            if open.is_some() {
                self.chat_history.reset_navigation();
                self.chat_input = open;
                self.keys.clear();
                self.mouse_down = false;
                return;
            }
        }
        if pressed {
            if !repeat {
                self.pressed.push(code);
            }
            self.keys.insert(code);
        } else {
            self.keys.remove(&code);
        }
    }

    fn scroll_chat(&mut self, up: bool) {
        const PAGE: usize = 7;
        self.chat_scroll = match (self.chat_scroll, up) {
            (None, true) => Some(0),
            (Some(n), true) => Some(n + PAGE),
            (Some(0), false) | (None, false) => None,
            (Some(n), false) => Some(n.saturating_sub(PAGE)),
        };
    }

    /// The right mouse button. It always clicks (the HUD's menus, Ctrl+right-click); bound in
    /// Options (`options::RIGHT_CLICK`), a press over the world also acts as that key, and in
    /// Options it binds while a key is asked for.
    fn right_button(&mut self, pressed: bool, pos: (f64, f64)) {
        let key = options::RIGHT_CLICK;
        if self.options_ui.listening() {
            if pressed {
                self.key_input(key, true, false, None);
            }
            return;
        }
        if pressed {
            self.right_clicks.push(pos);
        }
        if !pressed {
            // let go wherever it was pressed, so a held ability is thrown
            if self.keys.contains(&key) {
                self.key_input(key, false, false, None);
            }
            return;
        }
        let over_world = matches!(self.phase, Phase::Playing(_))
            && self.settings.bind_of(key).is_some()
            && self.chat_input.is_none()
            && !(self.game_menu || self.options_ui.open || self.market.open || self.vault.open || self.npcs.window.is_some())
            && self.loaded.as_ref().is_some_and(|l| {
                let (w, h) = l.renderer.size();
                let col = hud::Layout::new(w, h).column();
                (pos.0 as f32) < col[0]
            });
        if over_world {
            self.key_input(key, true, false, None);
        }
    }

    fn held(&self, codes: &[KeyCode]) -> bool {
        codes.iter().any(|c| self.keys.contains(c) || self.scripted_key(self.now()) == Some(*c))
    }

    /// The key a `--hold` script holds at `now`, counted from when we joined the world.
    fn scripted_key(&self, now: i32) -> Option<KeyCode> {
        let mut t = now - self.holds_from?;
        for &(code, ms) in &self.holds {
            if t < ms {
                return Some(code);
            }
            t -= ms;
        }
        None
    }

    fn frame(&mut self) {
        let now = self.now();
        shiny::set_time(now);
        let dt = (now - self.last_frame).clamp(0, 200);
        self.last_frame = now;
        self.touch_frame(now);
        // the Duat's opening crawl, played out: tell the server, which sends us on
        if let Phase::Playing(game) = &mut self.phase {
            if game.crawl.is_some_and(|at| now - at >= crawl::CRAWL_MS) {
                game.crawl = None;
                game.say(crawl::DONE);
            }
        }
        prof::start();
        // Fullscreen changed in the options or by F11. The window keeps its windowed size and
        // place to go back to; `Resized` follows, which resizes the surface.
        #[cfg(not(target_arch = "wasm32"))]
        if self.fullscreen_applied != Some(self.settings.fullscreen) {
            if let Some(window) = &self.window {
                window.set_fullscreen(self.settings.fullscreen.then_some(winit::window::Fullscreen::Borderless(None)));
                self.fullscreen_applied = Some(self.settings.fullscreen);
            }
        }
        if let Some(text) = textedit::clipboard::take_pasted() {
            // The Options window's Crosshair tab takes a shared crosshair's code.
            if self.options_ui.open {
                if self.options_ui.paste(&text, &mut self.settings) {
                    self.settings.save();
                }
            } else if let (true, Some(v)) = (self.replay_over_game || self.front.screen == screens::Screen::Replay, self.replay.as_mut()) {
                v.paste(&text);
            } else if self.glass.open {
                self.glass.paste(&text);
            } else {
                match (&mut self.chat_input, &self.phase) {
                    (Some(input), _) => input.insert(&text),
                    (None, Phase::Menu) if self.front.screen == screens::Screen::Sprites => self.sprite_editor.paste(&text),
                    (None, Phase::Menu) => self.front.paste(&text),
                    _ => {}
                }
            }
        }
        self.advance();
        #[cfg(not(target_arch = "wasm32"))]
        self.advance_update();
        self.note_version(now);
        self.front.version_line = self.version_line();
        // What the Changelog window shows, when it's open.
        let (cl_entries, cl_coming) = if self.changelog.open { self.changelog_entries() } else { (Vec::new(), None) };
        // The Changelog window takes the clicks while it's open; the note takes its own.
        if self.changelog.open {
            for (down, pos) in std::mem::take(&mut self.clicks) {
                if down {
                    self.changelog.click(pos);
                }
            }
            self.mouse_down = false;
        } else {
            let changelog = &mut self.changelog;
            self.clicks.retain(|&(down, pos)| !(down && changelog.click(pos)));
        }
        prof::mark("advance");
        self.update_audio(now);

        let mut keys = (0.0, 0.0);
        let bound = |b: options::Bind, alt: Option<KeyCode>| -> Vec<KeyCode> { self.settings.key(b).into_iter().chain(alt).collect() };
        let (left, right, up, down) = (
            bound(options::Bind::MoveLeft, Some(KeyCode::ArrowLeft)),
            bound(options::Bind::MoveRight, Some(KeyCode::ArrowRight)),
            bound(options::Bind::MoveUp, Some(KeyCode::ArrowUp)),
            bound(options::Bind::MoveDown, Some(KeyCode::ArrowDown)),
        );
        let (rot_l, rot_r, reset) = (bound(options::Bind::RotateLeft, None), bound(options::Bind::RotateRight, None), bound(options::Bind::ResetCamera, None));
        if self.held(&left) {
            keys.0 -= 1.0;
        }
        if self.held(&right) {
            keys.0 += 1.0;
        }
        if self.held(&up) {
            keys.1 -= 1.0;
        }
        if self.held(&down) {
            keys.1 += 1.0;
        }
        if let (true, Some(stick)) = (self.touch.on, self.touch.walk()) {
            keys = stick;
        }
        let rotate = if self.settings.rotation { self.held(&rot_r) as i32 as f64 - self.held(&rot_l) as i32 as f64 } else { 0.0 };
        let reset_angle = self.held(&reset) || std::mem::take(&mut self.touch_turn_reset);
        // the minimap dragged sideways (touch), when the view may turn
        let touch_turn = if self.settings.rotation { std::mem::take(&mut self.touch_turn) } else { 0.0 };
        self.touch_turn = 0.0;
        let bag_preview = self.chat_input.is_none() && self.held(&bound(options::Bind::BagPreview, None));

        // Scripted walking (--walk-to), then the --hold script.
        // With --say (a command that may move us, like /shop), walk once we've arrived and every
        // line has gone out.
        let walk_ready = self.say_given.is_none_or(|_| {
            self.say.is_empty() && matches!(&self.phase, Phase::Playing(g) if g.reconnects > 0 && g.world.is_some())
        });
        if let (Some((tx, ty)), Phase::Playing(game), true) = (self.walk_to, &self.phase, walk_ready) {
            if let Some(me) = game.world.as_ref().and_then(|w| w.player()) {
                let (dx, dy) = (tx - me.x, ty - me.y);
                if dx.hypot(dy) < 0.15 {
                    self.walk_to = (!self.walk_more.is_empty()).then(|| self.walk_more.remove(0));
                } else {
                    let rel = dy.atan2(dx) - game.camera_angle;
                    keys = (rel.cos(), rel.sin());
                }
            }
        }
        // A mouse script can also start on the character list, the main menu or a class's page (tests of the screens).
        if self.holds_from.is_none()
            && !(self.mouse_script.is_empty() && self.finger_script.is_empty())
            && matches!(self.phase, Phase::Menu)
            && matches!(self.front.screen, screens::Screen::Chars | screens::Screen::Home | screens::Screen::Class(_))
        {
            self.holds_from = Some(now);
        }
        if self.holds_from.is_none() && !(self.holds.is_empty() && self.mouse_script.is_empty() && self.finger_script.is_empty()) && self.walk_to.is_none() {
            if let Phase::Playing(game) = &self.phase {
                if game.world.as_ref().is_some_and(|w| w.player().is_some()) {
                    self.holds_from = Some(now);
                }
            }
        }
        // Scripted fingers and mouse steps that are due.
        if let Some(from) = self.holds_from {
            while self.finger_script.first().is_some_and(|s| now - from >= s.0) {
                let (_, phase, id, pos) = self.finger_script.remove(0);
                self.touch.seen = true;
                self.touch.event(id, phase, pos);
            }
        }
        if let Some(from) = self.holds_from {
            while self.mouse_script.first().is_some_and(|s| now - from >= s.0) {
                let (_, step, pos) = self.mouse_script.remove(0);
                self.mouse = pos;
                match step {
                    MouseStep::Down => self.clicks.push((true, pos)),
                    MouseStep::Up => self.clicks.push((false, pos)),
                    MouseStep::Move => {}
                    MouseStep::Right => {
                        self.right_button(true, pos);
                        self.right_button(false, pos);
                    }
                    MouseStep::MiddleDown => self.pings.events.push((true, pos)),
                    MouseStep::MiddleUp => self.pings.events.push((false, pos)),
                    MouseStep::Middle => self.pings.events.extend([(true, pos), (false, pos)]),
                }
            }
        }
        // A scripted key starting counts as a press.
        let scripted = self.scripted_key(now);
        if scripted != self.last_scripted {
            match scripted {
                Some(KeyCode::F22) => {
                    self.autofire = !self.autofire;
                    log::info!("autofire {}", if self.autofire { "on" } else { "off" });
                }
                Some(k) => self.pressed.push(k),
                None => {}
            }
            self.last_scripted = scripted;
        }
        // `--cast <ms>`: the ability on a beat while the --hold script runs, so it can be cast walking
        if let (Some(every), Some(from), Some(_)) = (self.cast_every, self.holds_from, scripted) {
            let beat = (now - from) / every;
            if beat != self.cast_beat {
                self.cast_beat = beat;
                self.pressed.extend(self.settings.key(options::Bind::Ability));
            }
        }
        let pressed = std::mem::take(&mut self.pressed);
        let scripted_fire = self.scripted_key(now) == Some(KeyCode::F23);
        let wants_fire_scripted = self.autofire || scripted_fire;
        // the ability key held now: a held ability (the ninja stars) is thrown when it comes up
        let ability_keys: Vec<KeyCode> = self.settings.key(options::Bind::Ability).into_iter().collect();
        let ability_down = self.held(&ability_keys);
        let (mouse, script_aim) = (self.mouse, self.script_aim);
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
        renderer.set_vsync(!(self.settings.unlock_fps || self.bench.is_some()));
        let (glow, vivid) = look_arg().unwrap_or((self.settings.glow, self.settings.vivid));
        renderer.set_look(look(glow, vivid, brightness_arg().unwrap_or(self.settings.brightness)));
        // HDR: SDR white where Windows puts it, and the glow up to twice as bright again.
        let hdr = self.settings.hdr.then(|| bsk_render::Hdr { paper: self.hdr_paper.unwrap_or(1.0), headroom: 2.0 });
        renderer.set_hdr(hdr);
        #[cfg(not(target_arch = "wasm32"))]
        if let Some(cap) = frame_cap(self.settings.max_fps, matches!(self.phase, Phase::Menu)).filter(|_| self.bench.is_none()) {
            let frame = std::time::Duration::from_secs_f64(1.0 / cap as f64);
            let spent = self.frame_start.elapsed();
            if spent < frame {
                std::thread::sleep(frame - spent);
            }
            self.frame_start = Instant::now();
        }
        let lay = layout_for(renderer.size(), self.touch.on, touch_px(&self.window, self.input_k), self.hud.card_open);
        let mut ability = false;
        let mut panel = None;
        let mut to_chars = false;
        let mut jitter = (0.0, 0.0);
        let show = view::Show {
            shadows: self.settings.shadows,
            hp_bars: self.settings.hp_bars,
            bubbles: self.settings.bubbles,
            others_shots: self.settings.others_shots,
            pet_shot_look: self.settings.pet_shot_look,
            player_alpha: self.settings.player_alpha,
            pet_alpha: self.settings.pet_alpha,
            damage_numbers: self.settings.damage_numbers,
            others_damage: self.settings.others_damage,
            adventurers: self.settings.adventurers,
        };
        if matches!(self.phase, Phase::Menu) {
            // The crosshair is only for the game: however it was left (a death, a disconnect,
            // the Escape menu), the pointer shows again here.
            hide_pointer(&self.window, &mut self.cursor_hidden, false, "menu");
            let mut actions = Vec::new();
            // The Sprite Editor takes the keys and the mouse while it shows.
            let editing = self.front.screen == screens::Screen::Sprites;
            // A phone: the screens are laid out on a page taller than the screen, so their text
            // reads at about 10 CSS pixels, and a finger scrolls it (`hud::page`); not the Sprite
            // Editor's canvas or a replay, which have their own drags.
            let (rw, rh) = renderer.size();
            let px = touch_px(&self.window, self.input_k);
            if self.page_screen != Some(self.front.screen) {
                self.page_screen = Some(self.front.screen);
                hud::page::reset();
            }
            let paged = self.touch.on
                && !editing
                && self.front.screen != screens::Screen::Replay
                && rh as f32 / px < hud::COMPACT_BELOW
                && rh < rw;
            self.full_size = (rw, if self.full_size.0 == rw { self.full_size.1.max(rh) } else { rh });
            let sheet_h = if paged { hud::page::sheet_height(rh as f32, self.full_size.1 as f32, px) } else { rh as f32 };
            let pan = if paged && !self.options_ui.open && !self.changelog.open { hud::page::sheet(sheet_h, rh as f32) } else if paged { hud::page::pan().min(sheet_h - rh as f32) } else { 0.0 };
            let page_pos = |p: (f64, f64)| (p.0, p.1 + pan as f64);
            // a saved replay file: played over whatever screen this is
            if let Some(path) = self.replay_open.take() {
                match std::fs::read(&path).map_err(|e| e.to_string()).and_then(bsk_net::replay::read_file) {
                    Ok(file) => {
                        log::info!("replay file {}", path.display());
                        if self.front.screen != screens::Screen::Replay {
                            self.replay_back = self.front.screen;
                        }
                        self.replay = Some(replay::Viewer::new(file));
                        self.replay_over_game = false;
                        self.front.show(screens::Screen::Replay);
                    }
                    Err(e) => {
                        log::warn!("{}: {e}", path.display());
                        self.front.message = Some((tr("That isn't a replay file.").into(), true));
                    }
                }
            }
            let watching = self.front.screen == screens::Screen::Replay && self.replay.is_some();
            let mut editor_out = Vec::new();
            if editing {
                self.sprite_editor.login = self.endpoint.clone().zip(self.account.clone()).map(|(e, (a, p))| (e, a, p));
                self.sprite_editor.guest = self.guest;
                self.sprite_editor.update();
            }
            for (code, text, ctrl, shift) in std::mem::take(&mut self.front_keys) {
                if editing && !self.options_ui.open {
                    editor_out.extend(self.sprite_editor.key(code, text.as_deref(), ctrl, shift));
                } else if let (true, false, Some(v)) = (watching, self.options_ui.open, self.replay.as_mut()) {
                    v.key(code, text.as_deref(), ctrl, shift, data);
                } else {
                    actions.extend(self.front.key(code, text.as_deref(), ctrl, shift));
                }
            }
            for (down, pos) in std::mem::take(&mut self.clicks) {
                if !down {
                    self.front.release(page_pos(pos));
                    self.sprite_editor.release();
                    if let Some(v) = &mut self.replay {
                        v.release();
                    }
                    if self.options_ui.release() {
                        self.settings.save();
                    }
                    continue;
                }
                if self.options_ui.open {
                    if self.options_ui.click(pos, &mut self.settings) {
                        self.settings.save();
                    }
                } else if editing {
                    editor_out.extend(self.sprite_editor.click(pos));
                } else if let (true, Some(v)) = (watching, self.replay.as_mut()) {
                    v.click(pos, data);
                } else {
                    actions.extend(self.front.click(page_pos(pos)));
                }
            }
            self.options_ui.drag(mouse, &mut self.settings);
            self.front.drag(page_pos(mouse));
            if editing {
                self.sprite_editor.drag(mouse);
                self.front.clicked |= std::mem::take(&mut self.sprite_editor.clicked);
            }
            if let (true, Some(v)) = (watching, self.replay.as_mut()) {
                v.drag(mouse, data);
                v.tick(data, dt);
                self.front.clicked |= std::mem::take(&mut v.clicked);
                // what it asks (Back, its comments) is taken in `advance_replays`
            }
            for out in editor_out {
                self.front.message = None;
                match out {
                    sprite_editor::Out::Back => self.front.show(screens::Screen::Home),
                    sprite_editor::Out::SignIn => self.front.show(screens::Screen::Login),
                }
            }
            // Its "Return home" means nothing out here.
            self.options_ui.go_home = false;
            renderer.begin();
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            ui.renderer.set_offset([0.0, -pan]);
            textedit::boxes::set_offset(-pan);
            self.front.draw(&mut ui, w as f32, sheet_h, page_pos(mouse), now);
            ui.renderer.set_offset([0.0, 0.0]);
            textedit::boxes::set_offset(0.0);
            if self.front.screen == screens::Screen::Sprites {
                self.sprite_editor.draw(&mut ui, w as f32, h as f32, mouse, now);
            }
            if let (screens::Screen::Replay, Some(v)) = (self.front.screen, self.replay.as_mut()) {
                v.set_key_names(&self.settings);
                v.draw(&mut ui, show, w as f32, h as f32, mouse);
            }
            self.options_ui.in_game = false;
            self.options_ui.draw(&mut ui, &lay, &self.settings, mouse);
            let s = screens::scale(w as f32, h as f32);
            self.changelog.draw_note(&mut ui, 16.0 * s, 16.0 * s, s, mouse, now);
            self.changelog.draw(&mut ui, w as f32, h as f32, &cl_entries, version::VERSION, cl_coming.as_deref(), mouse);
            self.finish_frame(now);
            for action in actions {
                self.front_action(action);
            }
            // Keep the server chosen (preferredServer).
            let chosen = self.front.list.as_ref().and_then(|l| l.servers.get(self.front.server)).map(|s| s.name.clone());
            if let Some(name) = chosen.filter(|n| *n != self.settings.preferred_server) {
                self.settings.preferred_server = name;
                self.settings.save();
            }
            return;
        }
        // The Duat's opening crawl: a click skips it (when it may be skipped); the mouse does
        // nothing else meanwhile.
        if let Phase::Playing(game) = &mut self.phase {
            if let Some(at) = game.crawl {
                let clicked = self.clicks.drain(..).any(|(down, _)| down);
                if clicked && crawl::can_skip(now - at, game.crawl_skip) {
                    game.crawl = None;
                    game.say(crawl::DONE);
                }
                self.mouse_down = false;
                self.autofire = false;
            }
        }
        // Dying: the mouse does nothing but skip to the end (after a moment); the windows close.
        if let Phase::Playing(game) = &mut self.phase {
            if let Some(d) = &mut game.dying {
                let clicked = self.clicks.drain(..).any(|(down, _)| down);
                if clicked && d.skipped_at.is_none() && now - d.at >= game::DYING_SKIP_MS {
                    d.skipped_at = Some(now);
                }
                self.mouse_down = false;
                self.autofire = false;
                self.game_menu = false;
                self.chat_input = None;
                self.chat_history.reset_navigation();
                self.hud.drag = None;
                if self.npcs.window.is_some() {
                    self.npcs.close();
                }
                self.market.open = false;
                self.forge.open = false;
                self.vault.open = false;
                self.quests.open = false;
                self.pass.close();
                self.community.open = false;
                self.collection.open = false;
                self.pet_pen.open = false;
                self.key_pets.open = false;
                self.options_ui.open = false;
            }
        }
        // A ghost: the banner's buttons take their clicks; it holds nothing, shoots nothing and
        // opens no merchant's or chest's window (the server would refuse it all).
        if let Phase::Playing(game) = &mut self.phase {
            if game.grave.is_some() && game.dying.is_none() {
                if !self.game_menu && !self.options_ui.open {
                    let ui = &self.grave_ui;
                    let mut acts = Vec::new();
                    self.clicks.retain(|&(down, pos)| match ui.click(pos) {
                        Some(act) => {
                            if down {
                                acts.push(act);
                            }
                            false
                        }
                        None => true,
                    });
                    for act in acts {
                        log::debug!("grave: {act:?}");
                        match act {
                            grave::Act::Continue => game.leave_grave(now),
                            grave::Act::Follow(step) => {
                                let step = if step == 2 { 1 } else { step };
                                game.ghost_follow(step, now, data);
                            }
                        }
                        game.sounds.push(("button_click".into(), 1.0, false));
                    }
                }
                self.autofire = false;
                self.hud.drag = None;
                if self.npcs.window.is_some() {
                    self.npcs.close();
                }
                self.market.open = false;
                self.forge.open = false;
                self.vault.open = false;
                self.collection.open = false;
                self.pet_pen.open = false;
                self.key_pets.open = false;
                if game.grave.as_ref().is_some_and(|g| g.leaving_at.is_some()) {
                    self.game_menu = false;
                    self.chat_input = None;
                    self.options_ui.open = false;
                }
            }
        }
        // The Escape menu takes the clicks while it's open.
        if self.game_menu {
            let mut choice = None;
            for (down, pos) in std::mem::take(&mut self.clicks) {
                if down {
                    choice = choice.or(screens::menu_click(&self.menu_buttons, pos));
                }
            }
            self.mouse_down = false;
            match choice {
                Some(screens::MenuChoice::Resume) => self.game_menu = false,
                Some(screens::MenuChoice::Nexus) => {
                    self.game_menu = false;
                    if let Phase::Playing(game) = &mut self.phase {
                        game.escape();
                    }
                }
                Some(screens::MenuChoice::Options) => {
                    self.game_menu = false;
                    self.options_ui.show();
                }
                Some(screens::MenuChoice::Customize) => {
                    self.game_menu = false;
                    self.quest_acts.extend(self.quests.show_customize());
                }
                Some(screens::MenuChoice::Changelog) => {
                    self.game_menu = false;
                    self.changelog.show();
                }
                Some(screens::MenuChoice::GoldStore) => login::open_link(screens::GOLD_STORE),
                Some(screens::MenuChoice::Home) => {
                    self.leave_game(None);
                    return;
                }
                Some(screens::MenuChoice::Logout) => {
                    self.leave_game(None);
                    self.logout();
                    return;
                }
                None => {}
            }
        }
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, ground, .. } = &mut **loaded;
        if let Phase::Playing(game) = &mut self.phase {
            game.expire_visit(now);
            // The panel as it stands, for clicks and number keys.
            let social = hud::Social {
                trade: game.trade.as_ref(),
                invite: game.invite.as_ref().map(|(i, _)| i),
                locked: &game.locked,
                ignored: &game.ignored,
                now,
                history: &game.boss_history,
                arena_votes: game.arena_votes.as_ref(),
                arena_next: game.arena_next.as_ref(),
                visit: game.visit.as_ref(),
                crucible_ask: game.crucible_ask,
                death_fame: game.death_fame.as_ref(),
                fame: &game.fame_stats,
                pet: game.pet_out.as_ref(),
            };
            let built = game.world.as_ref().map(|w| hud::Panel::new(&lay, w, data, &self.hud, &social));
            self.hud.see_interact(built.as_ref().and_then(|p| p.interact.as_ref()).map(|t| t.id), now);
            let mut actions = Vec::new();
            use options::Bind;
            // The bound keys, or a few fixed extras (numpad 0, + and -), then the touch buttons'.
            let binds: Vec<Option<Bind>> = pressed
                .iter()
                .map(|&key| {
                    self.settings.bind_of(key).or(match key {
                        KeyCode::Numpad0 => Some(Bind::Interact),
                        KeyCode::NumpadAdd => Some(Bind::ZoomIn),
                        KeyCode::NumpadSubtract => Some(Bind::ZoomOut),
                        _ => None,
                    })
                })
                .chain(std::mem::take(&mut self.touch_binds).into_iter().map(Some))
                .collect();
            for bind in binds {
                match bind {
                    // Interact with what the interact area shows (enter the portal, buy from the
                    // shop): not a portal under the bag it shows instead.
                    Some(Bind::Interact) => match built.as_ref().and_then(|p| p.interact.clone()) {
                        Some(hud::Interact { id, kind: hud::InteractKind::Portal, .. }) => game.enter_portal(id, data),
                        Some(hud::Interact { id, kind: hud::InteractKind::Shop { .. }, .. }) => game.buy(id, None),
                        Some(hud::Interact { kind: hud::InteractKind::Npc { kind, .. }, .. }) => {
                            to_chars |= npc_open(kind, game, &mut self.npcs, &mut self.market, &mut self.forge, &mut self.forge_acts, (&mut self.quests, &mut self.quest_acts), (&mut self.pass, &mut self.pass_acts), (&mut self.community, &mut self.community_acts), (&mut self.collection, &mut self.pet_pen, &mut self.key_pets, &mut self.keeper_acts), self.front.list.as_ref(), data);
                            self.keys.clear();
                        }
                        _ => {}
                    },
                    Some(Bind::Nexus) => {
                        if game.map_name() == "Nexus" {
                            game.add_chat("*Error*", "", tr("You're already in the Nexus."), 0, 0, -1, now);
                        } else {
                            game.escape();
                        }
                    }
                    Some(Bind::SwitchTabs) => {
                        self.hud.page = if self.hud.page == hud::Page::Inventory { hud::Page::Backpack } else { hud::Page::Inventory };
                    }
                    Some(Bind::Center) => {
                        self.settings.toggle_centered(self.touch.on);
                        self.settings.save();
                    }
                    Some(Bind::Stats) => {
                        self.settings.show_fps = !self.settings.show_fps;
                        self.settings.save();
                    }
                    // MapUserInput's shortcuts for chat commands.
                    Some(b @ (Bind::Vault | Bind::Realm | Bind::GuildHall | Bind::PartyInviteWorld | Bind::PartyJoinWorld)) => {
                        let (command, here) = match b {
                            Bind::Vault => ("/vault", "Vault"),
                            Bind::Realm => ("/realm", "Realm"),
                            Bind::GuildHall => ("/ghall", "GuildHall"),
                            Bind::PartyInviteWorld => ("/pinviteworld", ""),
                            _ => ("/pjoin", ""),
                        };
                        if !here.is_empty() && game.map_name() == here {
                            let text = match here {
                                "Vault" => tr("You're already in the Vault."),
                                "Realm" => tr("You're already in the Realm."),
                                _ => tr("You're already in the Guild Hall."),
                            };
                            game.add_chat("*Error*", "", text, 0, 0, -1, now);
                        } else {
                            game.say(command);
                        }
                    }
                    Some(Bind::Autofire) => self.autofire = !self.autofire,
                    Some(Bind::ZoomOut) => self.hud.minimap_zoom += 1,
                    Some(Bind::ZoomIn) => self.hud.minimap_zoom = self.hud.minimap_zoom.saturating_sub(1),
                    Some(Bind::Ability) => ability = true,
                    Some(Bind::HealthPotion) => game.use_potion(now, 0),
                    Some(Bind::MagicPotion) => game.use_potion(now, 1),
                    Some(Bind::Options) => {
                        self.options_ui.show();
                        self.keys.clear();
                    }
                    Some(Bind::Pass) => {
                        self.quests.close();
                        self.pass_acts.extend(self.pass.show(None));
                        self.keys.clear();
                    }
                    Some(Bind::Quests) => {
                        self.pass.close();
                        let tab = self.quests.best_tab();
                        self.quest_acts.extend(self.quests.show(Some(tab)));
                        self.keys.clear();
                    }
                    Some(Bind::VaultView) if vault::is_vault(game.map_name()) => {
                        if let Some(act) = self.vault.show(now) {
                            game.vault(act, now);
                        }
                        self.keys.clear();
                    }
                    // Equip or use what's in that inventory slot (MapUserInput.useItem).
                    Some(Bind::Slot(n)) => {
                        if let Some(p) = &built {
                            if let Some(slot) = p.slots.iter().find(|s| s.kind == hud::SlotKind::Inventory(n)) {
                                if slot.item > 0 {
                                    actions.push(hud::Action::EquipOrUse(*slot));
                                }
                            }
                        }
                    }
                    _ => {}
                }
            }
            if game.world.as_ref().is_some_and(|w| w.player().is_some()) {
                // --npc Vault: once in the vault (after a --say "/vault")
                if self.npc_test.as_deref() == Some("Vault") && vault::is_vault(game.map_name()) {
                    self.npc_test = None;
                    if let Some(act) = self.vault.show(now) {
                        game.vault(act, now);
                    }
                }
                // --npc MarketNPC:<tab> opens the Marketplace at that tab
                if let Some(arg) = self.npc_test.take_if(|c| c != "Vault") {
                    let (class, tab) = arg.split_once(':').unwrap_or((arg.as_str(), ""));
                    if let Some(kind) = npc::NpcKind::of_class(class) {
                        to_chars |= npc_open(kind, game, &mut self.npcs, &mut self.market, &mut self.forge, &mut self.forge_acts, (&mut self.quests, &mut self.quest_acts), (&mut self.pass, &mut self.pass_acts), (&mut self.community, &mut self.community_acts), (&mut self.collection, &mut self.pet_pen, &mut self.key_pets, &mut self.keeper_acts), self.front.list.as_ref(), data);
                        if kind == npc::NpcKind::Market && !tab.is_empty() {
                            self.market.open_tab(tab);
                        }
                        if kind == npc::NpcKind::Forge && !tab.is_empty() {
                            self.forge.open_tab(tab);
                        }
                    }
                }
                // --chat: once the --say lines have gone, so they don't type into it
                if self.say.is_empty() {
                    if let Some(arg) = self.chat_test.take() {
                        let (name, text) = arg.split_once(':').unwrap_or((arg.as_str(), ""));
                        self.chat_channel = hud::ChatChannel::of(name).unwrap_or_default();
                        let mut line = chat_line(text);
                        line.cursor = text.chars().count();
                        self.chat_input = Some(line);
                    }
                }
                if let Some(board) = self.champions_test.take() {
                    self.npcs.open(npc::Window::Champions(Box::new(champions::View::at(Some(&board)))));
                    self.npcs.reload_at = Some(0);
                }
            }
            // A click anywhere while the chat box is open closes it, and does nothing else (a
            // player's name in the chat still opens a whisper). What was typed is kept for the
            // next time it opens.
            if self.chat_input.is_some() {
                let chat_clicks = &self.chat_clicks;
                let on_click = |(x, y): (f64, f64)| {
                    chat_clicks.iter().any(|click| {
                        let (x, y) = (x as f32, y as f32);
                        x >= click.rect[0]
                            && y >= click.rect[1]
                            && x < click.rect[0] + click.rect[2]
                            && y < click.rect[1] + click.rect[3]
                    })
                };
                // (by touch, not a tap on the box itself, which brings the keyboard back)
                let on_box = |pos| self.touch.on && textedit::boxes::on_box(pos);
                if self.clicks.iter().any(|&(down, pos)| down && !on_click(pos) && !on_box(pos)) {
                    self.chat_history.set_aside(self.chat_input.take());
                    self.clicks.clear();
                    self.mouse_down = false;
                }
            }
            // The options window takes the mouse while it's open.
            if self.options_ui.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if if down { self.options_ui.click(pos, &mut self.settings) } else { self.options_ui.release() } {
                        self.settings.save();
                    }
                }
                self.options_ui.drag(self.mouse, &mut self.settings);
                self.mouse_down = false;
            }
            game.particles.disabled = !self.settings.particles;
            game.particles.hide_pets = !self.settings.pet_effects;
            game.particles.others = self.settings.others_shots;
            // a search typed in the vault doesn't follow us to another world
            if game.maps_entered != self.search_map {
                self.search_map = game.maps_entered;
                self.vault.clear_search();
                self.forge.clear_search(data);
                self.market.clear_search();
            }
            game.particles.pet_shots = self.settings.pet_shot_look;
            // Options' "Return home": out to the main menu.
            if std::mem::take(&mut self.options_ui.go_home) {
                self.leave_game(None);
                return;
            }
            // The market window: its clicks, and the server's answers.
            let mut market_acts = Vec::new();
            if self.market.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        market_acts.extend(self.market.click(pos, data));
                    }
                }
                self.mouse_down = false;
            }
            for e in std::mem::take(&mut game.market_events) {
                market_acts.extend(self.market.event(e));
            }
            market_acts.extend(self.market.tick(now));
            if self.market.wants_vault() {
                if let Some(v) = game.vault_contents.take() {
                    self.market.vault_contents(v);
                }
            }
            // --type: into the market's price, once on its Sell tab.
            if self.market.open && self.market.takes_typing() {
                if let Some(t) = self.type_text.take() {
                    self.market.key(KeyCode::KeyA, Some(&t), data);
                }
            }
            for act in market_acts {
                game.market(act);
            }
            // The forge window: the same.
            let mut forge_acts = std::mem::take(&mut self.forge_acts);
            if self.forge.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        forge_acts.extend(self.forge.click(pos, data));
                    }
                }
                self.mouse_down = false;
            }
            for e in std::mem::take(&mut game.forge_events) {
                self.forge.event(e, data);
            }
            for act in forge_acts {
                game.forge(act);
            }
            // The vault window: the same.
            self.vault.tick(now, game.map_name());
            if self.vault.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    // the HUD's Inventory and Backpack tabs still turn the page, so the backpack's
                    // items go in and out of the vault too
                    let tab = (0..2).find(|&i| {
                        let r = lay.tab(i);
                        let (x, y) = (pos.0 as f32, pos.1 as f32);
                        x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
                    });
                    if let Some(i) = tab {
                        if down {
                            self.hud.page = if i == 0 { hud::Page::Inventory } else { hud::Page::Backpack };
                        }
                        continue;
                    }
                    for act in self.vault.click(down, pos, lay.on_panel(pos.0, pos.1)) {
                        game.vault(act, now);
                    }
                }
                for pos in std::mem::take(&mut self.right_clicks) {
                    self.vault.right_click(pos);
                }
                self.mouse_down = false;
            }
            if let Some(v) = game.vault_contents.take() {
                self.vault.contents(v, data);
            }
            // --type: into the vault's search once it came.
            if self.vault.open && self.vault.loaded() {
                if let Some(t) = self.type_text.take() {
                    self.vault.key(KeyCode::KeyA, Some(&t), data);
                }
            }
            // The quest log: a click on a popup opens it; while open it takes the mouse.
            if !self.quests.open && !self.pass.open && !self.options_ui.open && !self.game_menu {
                let (log, acts) = (&mut self.quests, &mut self.quest_acts);
                self.clicks.retain(|&(down, pos)| match down.then(|| log.toast_click(pos)).flatten() {
                    Some(act) => {
                        acts.extend(act);
                        false
                    }
                    None => true,
                });
            }
            let mut quest_acts = std::mem::take(&mut self.quest_acts);
            if self.quests.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        quest_acts.extend(self.quests.click(pos));
                    }
                }
                self.mouse_down = false;
            }
            for e in std::mem::take(&mut game.quest_events) {
                self.quests.event(e, now);
            }
            if self.quests.loaded() {
                if let Some(tab) = self.quests_test.take() {
                    self.quests.show_named(&tab);
                }
            }
            for act in quest_acts {
                log::info!("quests: {act:?}");
                game.quest(act);
            }
            // The Realm Pass: while open it takes the mouse.
            let mut pass_acts = std::mem::take(&mut self.pass_acts);
            pass_acts.extend(self.pass.queued());
            if self.pass.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        pass_acts.extend(self.pass.click(pos));
                    }
                }
                self.mouse_down = false;
            }
            for e in std::mem::take(&mut game.pass_events) {
                self.pass.event(e, now);
            }
            if self.pass.loaded() {
                if let Some(tab) = self.pass_test.take() {
                    self.pass.show_named(&tab);
                }
            }
            for act in pass_acts {
                log::info!("pass: {act:?}");
                game.pass(act);
            }
            // A gold discount's banner: a click on it opens the Gold Store in the browser.
            if let Some(notice) = game.gold_sale.take() {
                self.gold_sale.show(notice, now);
            }
            if !self.community.open && !self.quests.open && !self.pass.open && !self.options_ui.open && !self.game_menu {
                let sale = &mut self.gold_sale;
                let before = self.clicks.len();
                self.clicks.retain(|&(down, pos)| !(down && sale.click(pos)));
                if self.clicks.len() < before {
                    login::open_link(screens::GOLD_STORE);
                }
            }
            // How we found the game: the Nexus's card takes the clicks on it.
            match game.found_us.take() {
                Some(true) => self.found_us.ask(now),
                Some(false) => self.found_us.clear(),
                None => {}
            }
            let card = &mut self.found_us;
            self.clicks.retain(|&(down, pos)| match down.then(|| card.click(pos)).flatten() {
                Some(answer) => {
                    if let Some(answer) = answer {
                        game.say(&answer);
                    }
                    false
                }
                None => true,
            });
            // The community goals: a click on a banner opens them; while open they take the mouse.
            if !self.community.open && !self.quests.open && !self.pass.open && !self.options_ui.open && !self.game_menu {
                let (window, acts) = (&mut self.community, &mut self.community_acts);
                self.clicks.retain(|&(down, pos)| match down.then(|| window.banner_click(pos)).flatten() {
                    Some(act) => {
                        acts.extend(act);
                        false
                    }
                    None => true,
                });
            }
            // the Collection and the Pen Keeper: while open they take the mouse
            if self.collection.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        self.collection.click(pos);
                    }
                }
                self.mouse_down = false;
            }
            if self.pet_pen.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    // a press only: a release outside the window (after the press that opened it)
                    // closed it
                    if !down {
                        continue;
                    }
                    match self.pet_pen.click(pos) {
                        Some(petpen::Send::Act(act, slot)) => self.keeper_acts.push(KeeperAct::PetPen(act, slot)),
                        Some(petpen::Send::Feed(slots)) => self.keeper_acts.push(KeeperAct::PetFeed(slots)),
                        None => {}
                    }
                }
                self.mouse_down = false;
            }
            if self.key_pets.open {
                // --type: into its search
                if let Some(t) = self.type_text.take() {
                    self.key_pets.key(KeyCode::KeyA, Some(&t));
                }
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        self.keeper_acts.extend(self.key_pets.click(pos).map(KeeperAct::KeyPets));
                    }
                }
                self.mouse_down = false;
            }
            if let Some(k) = game.key_pets.take() {
                self.key_pets.answer(k);
            }
            if let Some(c) = game.collection.take() {
                self.collection.contents(c, data);
            }
            if let Some(p) = game.pet_pen.take() {
                self.pet_pen.answer(p);
            }
            // the card's pet page: ask for the pet out as it opens, and every 10 s while it shows
            // (a stone used, a pet fed elsewhere); asked afresh each time it's opened
            if self.hud.card_tab == hud::CARD_PET {
                if game.pet_asked.is_none_or(|at| now - at >= 10_000) {
                    game.pet_asked = Some(now);
                    game.pet_pen(petpen::ASK, 0);
                }
            } else {
                game.pet_asked = None;
            }
            // the card's Records page: what a death would pay now, asked as it opens and every
            // 5 s while it shows (every 2 s while its breakdown is open)
            if self.hud.card_tab == hud::CARD_RECORDS {
                let every = if self.hud.death_fame_open { 2_000 } else { 5_000 };
                if game.death_fame_asked.is_none_or(|at| now - at >= every) {
                    game.death_fame_asked = Some(now);
                    game.death_fame_ask();
                }
            } else {
                game.death_fame_asked = None;
            }
            for act in std::mem::take(&mut self.keeper_acts) {
                log::info!("keeper: {act:?}");
                match act {
                    KeeperAct::Collection => game.collection_request(),
                    KeeperAct::PetPen(action, slot) => game.pet_pen(action, slot),
                    KeeperAct::PetFeed(slots) => game.pet_feed(slots),
                    KeeperAct::KeyPets(act) => game.key_pets_act(act),
                    KeeperAct::Glass => self.glass.show(),
                }
            }
            // the Scrying Glass: its messages, its picture moving on, and while its big view is
            // open, the mouse
            for m in std::mem::take(&mut game.glass_events) {
                self.glass.message(&m, now, data);
            }
            self.glass.tick(game.world.as_ref(), game.map_name(), data, now, dt);
            // --type: into the big view's chat once it's open
            if self.glass.open {
                if let Some(t) = self.type_text.take() {
                    self.glass.say(&t);
                }
            }
            // a replay from the glass, over the game: it takes the keys and the mouse
            if self.replay_over_game {
                if let Some(v) = self.replay.as_mut() {
                    for (code, text, ctrl, shift) in std::mem::take(&mut self.front_keys) {
                        v.key(code, text.as_deref(), ctrl, shift, data);
                    }
                    for (down, pos) in std::mem::take(&mut self.clicks) {
                        if down {
                            v.click(pos, data);
                        } else {
                            v.release();
                        }
                    }
                    v.drag(mouse, data);
                    v.tick(data, dt);
                    v.clicked = false;
                } else {
                    self.replay_over_game = false;
                }
                self.right_clicks.clear();
                self.mouse_down = false;
            }
            if self.glass.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        self.glass.click(pos);
                    }
                }
                self.right_clicks.clear();
                self.mouse_down = false;
            }
            let (want_feed, watch) = self.glass.take_replay_asks();
            if let Some(endpoint) = &self.endpoint {
                if want_feed && self.glass_feed_request.is_none() {
                    self.glass_feed_request = Some(endpoint.replay_feed());
                }
                if let Some(id) = watch {
                    self.replay_fetch = Some((id, endpoint.replay_of(id)));
                }
            }
            let (glass_acts, said, chat_lines) = self.glass.take_out();
            if !glass_acts.is_empty() || !said.is_empty() {
                game.glass(glass_acts, said);
            }
            // lines typed on the game's channels in the glass's chat
            self.chat_send.extend(chat_lines);
            let mut community_acts = std::mem::take(&mut self.community_acts);
            if self.community.open {
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        community_acts.extend(self.community.click(pos));
                    }
                }
                self.mouse_down = false;
            }
            for e in std::mem::take(&mut game.community_events) {
                self.community.event(e, now);
            }
            // a claim's chat lines (what it paid, a lucky roll) once its reel has played
            game.claim_chat(self.community.reeling(), now);
            community_acts.extend(self.community.tick(now));
            for s in self.community.sounds.drain(..) {
                game.sounds.push((s.into(), 1.0, false));
            }
            for act in community_acts {
                log::info!("community: {act:?}");
                game.community(act);
            }
            // --type: into the forge's search once its recipes came.
            if self.forge.open && self.forge.loaded() {
                if let Some(t) = self.type_text.take() {
                    self.forge.key(KeyCode::KeyA, Some(&t), data);
                }
            }
            // An NPC's window takes the keyboard and the mouse while it's open.
            // --type: into a prompt (and Enter), or onto the board being edited.
            match &self.npcs.window {
                Some(npc::Window::Prompt { .. }) => {
                    if let Some(t) = self.type_text.take() {
                        self.npc_keys.push((KeyCode::KeyA, Some(t)));
                        self.npc_keys.push((KeyCode::Enter, None));
                    }
                }
                Some(npc::Window::Board { edit: Some(_), .. }) => {
                    if let Some(t) = self.type_text.take() {
                        self.npc_keys.push((KeyCode::KeyA, Some(t)));
                    }
                }
                _ => {}
            }
            let mut npc_acts = Vec::new();
            for (code, text) in std::mem::take(&mut self.npc_keys) {
                npc_acts.extend(self.npcs.key(code, text.as_deref()));
            }
            if self.npcs.window.is_some() {
                let me = game.world.as_ref().and_then(|w| w.player());
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    if down {
                        npc_acts.extend(self.npcs.click(pos, me));
                    }
                }
                self.mouse_down = false;
            }
            for act in npc_acts {
                if let Some(board) = npc_act(act, game, &mut self.npcs, now) {
                    if let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) {
                        self.npc_request = Some((NpcRequest::SetBoard, endpoint.set_guild_board(email, password, &board)));
                    }
                }
            }
            if let Some(p) = &built {
                p.moved(&mut self.hud, self.mouse);
                // Ctrl+right-click: break the item down (ItemGridMediator.onRightCtrlClick).
                // A right-click on a nearby player keeps their card open.
                for pos in std::mem::take(&mut self.right_clicks) {
                    if !self.ctrl_held && p.right_click(&mut self.hud, &lay, pos) {
                        continue;
                    }
                    if let (true, Some(slot)) = (self.ctrl_held, p.slot_at(pos)) {
                        if slot.item > 0 && matches!(slot.kind, hud::SlotKind::Inventory(_) | hud::SlotKind::Container) {
                            game.breakdown(now, slot.owner, slot.index);
                        }
                    }
                }
                for (down, pos) in std::mem::take(&mut self.clicks) {
                    // The realm's events list: point the quest arrow, teleport to a waystone, fold it.
                    if down && self.chat_input.is_none() {
                        let (taken, act) = self.events.click(&lay, game.realm_events.as_ref(), pos);
                        match act {
                            Some(events::Act::Pick(id)) => game.pick_quest(id),
                            Some(events::Act::Teleport(id)) => game.teleport(id, now),
                            None => {}
                        }
                        if taken {
                            self.mouse_down = false;
                            continue;
                        }
                        // a new account's First Steps: fold, or do the step
                        if let Some(act) = self.first_steps.click(pos) {
                            match act {
                                newcomer::Act::Fold => {
                                    self.settings.first_steps_folded = !self.settings.first_steps_folded;
                                    self.settings.save();
                                }
                                newcomer::Act::Nexus => game.escape(),
                                newcomer::Act::Say(command) => game.say(command),
                            }
                            self.mouse_down = false;
                            continue;
                        }
                        // a waystone on the minimap: teleport there
                        let waystone = p.minimap().and_then(|mini| events::minimap_click(lay.s, &mini, game.realm_events.as_ref(), pos));
                        if let Some(id) = waystone {
                            game.teleport(id, now);
                            self.mouse_down = false;
                            continue;
                        }
                    }
                    // Ctrl+click: to the first free slot of the other page (onCtrlClick).
                    if let (true, true, Some(slot)) = (down, self.ctrl_held, p.slot_at(pos)) {
                        if slot.item > 0 && matches!(slot.kind, hud::SlotKind::Inventory(_)) {
                            let me = game.world.as_ref().and_then(|w| w.player());
                            let backpack = me.is_some_and(|m| m.stat_int(hud::stat::HAS_BACKPACK).unwrap_or(0) != 0);
                            let other = if slot.index < 12 { 12..20 } else { 4..12 };
                            let free = me.and_then(|m| other.clone().find(|&i| m.stat_int(hud::slot_stat(i)).unwrap_or(-1) <= 0));
                            if let (true, Some(to), Some(id)) = (backpack, free, me.map(|m| m.id)) {
                                game.inv_swap(now, (slot.owner, slot.index, slot.item), (id, to, -1));
                            }
                            self.mouse_down = false;
                            continue;
                        }
                    }
                    // The "+" beside the gold: the Gold Store, on the website.
                    if self.buy_gold.is_some_and(|r| hud::inside(r, pos)) {
                        if down {
                            login::open_link(screens::GOLD_STORE);
                        }
                        self.mouse_down = false;
                        continue;
                    }
                    // Chat names open their menu or a whisper; a help link sends /visit at once.
                    let (px, py) = (pos.0 as f32, pos.1 as f32);
                    let click = self.chat_clicks.iter().find(|click| {
                        px >= click.rect[0]
                            && py >= click.rect[1]
                            && px < click.rect[0] + click.rect[2]
                            && py < click.rect[1] + click.rect[3]
                    });
                    if let (true, Some(click)) = (down, click) {
                        match &click.target {
                            hud::ChatClickTarget::Visit(name) => {
                                self.chat_send.push(format!("/visit {name}"))
                            }
                            hud::ChatClickTarget::Channel(channel) => self.chat_channel = *channel,
                            hud::ChatClickTarget::ShowMenu => self.chat_menu = !self.chat_menu,
                            hud::ChatClickTarget::Show(kind) => {
                                self.settings.chat_hidden ^= kind.bit();
                                self.chat_scroll = None;
                                self.settings.save();
                            }
                            hud::ChatClickTarget::ShowList => {}
                            hud::ChatClickTarget::Player(name) => {
                                let here = game.world.as_ref().and_then(|w| {
                                    w.objects.values().find(|o| {
                                        Some(o.id) != w.me
                                            && o.name() == Some(name.as_str())
                                            && data
                                                .objects
                                                .get(&o.object_type)
                                                .is_some_and(|d| d.player)
                                    })
                                });
                                match here {
                                    Some(o) => self.hud.open_menu(o.id, pos),
                                    None => {
                                        self.chat_history.set_aside(self.chat_input.take());
                                        self.chat_input = Some(chat_line(format!("/tell {name} ")));
                                    }
                                }
                            }
                        }

                        self.mouse_down = false;
                        continue;
                    }
                    if down {
                        let taken = self.chat_input.is_none() && p.press(&mut self.hud, &lay, pos, self.shift_held, now, &mut actions);
                        self.mouse_down = !taken;
                    } else {
                        self.mouse_down = false;
                        p.release(&mut self.hud, &lay, data, pos, &mut actions);
                    }
                }
                for action in actions {
                    if let hud::Action::Button(hud::Button::Pass) = action {
                        self.quests.close();
                        self.pass_acts.extend(self.pass.show(None));
                        continue;
                    }
                    if let hud::Action::Button(hud::Button::Quests) = action {
                        self.pass.close();
                        let tab = self.quests.best_tab();
                        self.quest_acts.extend(self.quests.show(Some(tab)));
                        continue;
                    }
                    if let hud::Action::Button(hud::Button::Vault) = action {
                        if let Some(act) = self.vault.show(now) {
                            game.vault(act, now);
                        }
                        continue;
                    }
                    if let hud::Action::Button(hud::Button::Npc(kind)) = action {
                        to_chars |= npc_open(kind, game, &mut self.npcs, &mut self.market, &mut self.forge, &mut self.forge_acts, (&mut self.quests, &mut self.quest_acts), (&mut self.pass, &mut self.pass_acts), (&mut self.community, &mut self.community_acts), (&mut self.collection, &mut self.pet_pen, &mut self.key_pets, &mut self.keeper_acts), self.front.list.as_ref(), data);
                        self.keys.clear();
                        continue;
                    }
                    if let hud::Action::Button(hud::Button::GuideOff) = action {
                        game.say("/guide off");
                        continue;
                    }
                    if let Some(line) = apply_action(game, p, action, now, data) {
                        self.chat_history.set_aside(self.chat_input.take());
                        self.chat_input = Some(chat_line(line));
                    }
                }
            } else {
                for (down, _) in std::mem::take(&mut self.clicks) {
                    self.mouse_down = down && !lay.on_panel(self.mouse.0, self.mouse.1);
                }
            }
            if self.settings.auto_drink || self.settings.auto_realm {
                if let Some(p) = &built {
                    auto_drink(game, p, now, data, &mut self.auto_drunk, self.settings.auto_drink, self.settings.auto_realm);
                }
            }
            self.touch.hud = built.as_ref().map(|p| p.hud_rects(&lay)).unwrap_or_else(|| lay.hud_boxes().collect());
            self.touch.hud.extend(self.found_us.rect());
            panel = built;
            if let Some(world) = &game.world {
                self.hud.minimap_zoom = self.hud.minimap_zoom.min(hud::minimap_levels(world).len() - 1);
            }
            for line in self.chat_send.drain(..) {
                // /discord stays here: the invite in a window, to open in the browser
                if is_discord(&line) {
                    self.npcs.open(npc::Window::Discord);
                } else {
                    game.say(&line);
                }
            }
            if !self.say.is_empty()
                && self.say_sent_in.is_none_or(|(join, at)| join != game.reconnects || now - at >= 3000)
                && game.world.as_ref().is_some_and(|w| w.player().is_some())
            {
                let line = self.say.remove(0);
                if is_discord(&line) {
                    self.npcs.open(npc::Window::Discord);
                } else {
                    game.say(&line);
                }
                self.say_sent_in = Some((game.reconnects, now));
            }
            prof::mark("pre");
            game.linger = self.settings.linger;
            game.set_guide(self.settings.dungeon_guide);
            game.adventurers = self.settings.adventurers;
            let nexus_key = self.settings.key(options::Bind::Nexus).filter(|_| !self.touch.on).map_or(String::new(), |k| options::key_label(Some(k)));
            game.nexus_key.clone_from(&nexus_key);
            self.quests.nexus_key = nexus_key;
            self.quests.guided = game.first_guide.as_ref().filter(|g| g.on).map(|g| !g.off);
            game.poll(now, data);
            prof::mark("poll");
            if reset_angle {
                game.camera_angle = game::RESET_CAMERA_ANGLE;
            }
            game.camera_angle += touch_turn;
            game.update(now, dt, keys, rotate, data);
            game.pings.tick(game.world.as_ref(), now);
            prof::mark("update");
            // Keep the camera's turn once it stops turning (cameraAngle).
            if rotate == 0.0 && !self.touch.turning() && self.settings.camera_angle != Some(game.camera_angle) {
                self.settings.camera_angle = Some(game.camera_angle);
                self.settings.save();
            }
            if let (Some((kind, last)), Some(world)) = (&mut self.effect_test, &game.world) {
                // (the Necromantic items' looks, 101 and up, last longer: every 0.9 s; the Vial of
                // Cascading Dusk's whole cascade, 243, and the Trinity Trap's whole throw, 305,
                // every 4 s; the Black Between's gear's other looks and a boss's arrival mark, 40,
                // every 1.5 s; Kheperu's whole end, 309, every 6 s, and its pop, 310, every 3 s; the
                // Duat's gear's, 311 to 317, each once through: the seal's heart every 6.5 s, the
                // wall rising, struck and falling every 3.5 s, the others every 2.5 or 3 s; the
                // Azure Tempest Seal's whole storm, 322, every 5 s, its arc and clap every 1.5 s; the
                // newer realm lines' items, 327 to 329, each once through)
                let every = match *kind {
                    243 | 305 => 4000,
                    304 | 306..=308 => 1500,
                    309 => 6000,
                    310 => 3000,
                    312 | 327 => 6500,
                    328 | 329 => 4000,
                    313..=315 => 3500,
                    316 => 3000,
                    311 | 317 => 2500,
                    322 => 5000,
                    323 | 324 => 1500,
                    40 => 1500,
                    101.. => 900,
                    _ => 500,
                };
                if now - *last >= every {
                    *last = now;
                    game.particles.test_effect(*kind, world, now);
                }
            }
            game.particles.realize(sprites, data);
            if let Some(world) = &game.world {
                game.particles.object_effects(world, data, sprites, dt);
                game.particles.champion_auras(world, data, dt);
                game.particles.cache_auras(world, data, dt);
                game.particles.crucible_ground(world, data);
                game.particles.duat_ground(world, data);
                game.particles.trails(world, data, dt);
            }
            jitter = game.particles.jitter(now);
            let rumble = game.arena_ring.jitter(now);
            jitter = (jitter.0 + rumble.0, jitter.1 + rumble.1);
            if let Some(d) = &game.dying {
                let (x, y) = death::shake(d, now);
                jitter = (jitter.0 + x, jitter.1 + y);
            }
            game.merchant_balloons(now, data);
            prof::mark("effects");
        }

        if self.touch.on {
            // fingers fire by the aim, never as the mouse
            self.mouse_down = false;
        }
        let wants_fire = (self.mouse_down && self.hud.drag.is_none()) || wants_fire_scripted;
        let touch_on = self.touch.on;
        let touch_cast = if touch_on { self.touch.ability_target.take() } else { None };
        let assist = self.settings.aim_assist;
        // Over the HUD's boxes (and the interact area while it shows), not the world.
        let on_hud = |pos: (f64, f64)| panel.as_ref().map_or(lay.on_panel(pos.0, pos.1), |p| p.on_hud(&lay, pos));
        renderer.begin();
        let (_, h) = renderer.size();
        let status = match &self.phase {
            Phase::Menu => String::new(),
            Phase::Playing(game) if game.haunting() => String::new(),
            Phase::Playing(game) => game.status.clone(),
        };
        let mut view_radius = None;
        let mut fire = None;
        let mut ability_at = None;
        let mut ability_release = None;
        let mut aim_at = None;
        let mut ping = None;
        // Pings wait while a window has the mouse.
        let window_over = self.game_menu
            || self.options_ui.open
            || self.changelog.open
            || self.market.open
            || self.forge.open
            || self.vault.open
            || self.glass.open
            || self.quests.open
            || self.pass.open
            || self.community.open
            || self.npcs.window.is_some();
        let windows_open = window_over || self.hud.drag.is_some();
        if windows_open || !matches!(&self.phase, Phase::Playing(g) if g.world.as_ref().is_some_and(|w| w.player().is_some())) {
            self.pings.cancel();
        }
        match &self.phase {
            Phase::Menu => {}
            Phase::Playing(game) => {
                if let Some(world) = &game.world {
                    if let Some(me) = world.player() {
                        // Freer layout than the AIR client's 600×600 view beside its HUD: the
                        // world fills the window left of the panel, the player centred in it a
                        // little below the middle, the map scaled to the space (hud::Layout).
                        let scale = lay.map_scale(self.settings.zoom);
                        let (cx, cy) = lay.camera_point(self.settings.centered(touch_on));
                        // on stacked floors, looking at the height we stand at
                        let z = if world.levels.is_some() { view::height_of(world, data, me) } else { 0.0 };
                        let camera = view::Camera::new(me.x + jitter.0, me.y + jitter.1, game.camera_angle, scale, cx, cy).at_height(z).snapped();
                        // The farthest corner of the view from us, in tiles.
                        let vw = lay.view_w() as f64;
                        let far = [(0.0, 0.0), (vw, 0.0), (0.0, h as f64), (vw, h as f64)]
                            .iter()
                            .map(|(x, y)| (x - camera.cx).hypot(y - camera.cy) / scale)
                            .fold(0.0, f64::max);
                        view_radius = Some(far);
                        // Firing: toward the mouse from where we stand on the screen (MapUserInput),
                        // or toward --aim for scripted fire. With staff's /autoaim on (and only
                        // then, for --aim auto too), at the nearest enemy, or the mouse if there's none.
                        if wants_fire {
                            let auto = game.auto_aim.then(|| nearest_enemy_angle(world, data)).flatten();
                            fire = match (scripted_fire, script_aim) {
                                (true, Some(screen_angle)) => Some(game.camera_angle + screen_angle),
                                (true, None) => auto,
                                _ if on_hud(mouse) => None,
                                _ => auto.or(Some(game.camera_angle + (mouse.1 - camera.cy).atan2(mouse.0 - camera.cx))),
                            };
                        }
                        // By touch: the aim stick's way while it's held, nudged onto an enemy
                        // close to it with aim assist; autofire without it aims itself, at the
                        // nearest enemy in range, else the way we last aimed.
                        if touch_on {
                            self.touch.player = (camera.cx, camera.cy);
                            self.touch.tile_px = scale;
                            self.touch.auto_aim = None;
                            if !scripted_fire {
                                fire = match self.touch.fire_angle() {
                                    Some(a) => {
                                        let a = game.camera_angle + a;
                                        Some(if assist { touch::assist(world, data, a, touch::ASSIST_CONE, touch::ASSIST_RANGE).unwrap_or(a) } else { a })
                                    }
                                    None if self.autofire => {
                                        let target = world.player().and_then(|me| {
                                            touch::nearest_enemy(world, data, touch::ASSIST_RANGE).map(|(x, y)| (y - me.y).atan2(x - me.x))
                                        });
                                        self.touch.auto_aim = target.map(|a| a - game.camera_angle);
                                        target.or(self.touch.last_aim.map(|a| game.camera_angle + a))
                                    }
                                    None => None,
                                };
                            }
                        }
                        let conditions = world.player().map_or([0, 0], |p| p.conditions());
                        let has = |e| bsk_world::condition::has(conditions, e);
                        // Unstable (MapUserInput): shots and abilities go anywhere.
                        let wild = |n: u32| {
                            let h = (now as u32).wrapping_mul(2_654_435_761) ^ n.wrapping_mul(40_503);
                            (h.wrapping_mul(2_246_822_519) >> 8) as f64 / (1u32 << 24) as f64
                        };
                        let unstable = has(bsk_world::condition::UNSTABLE);
                        if unstable && fire.is_some() {
                            fire = Some(wild(1) * std::f64::consts::TAU);
                        }
                        // the way we aim, for what a Blademaster's next cut would be
                        aim_at = if touch_on {
                            self.touch.fire_angle().or(self.touch.last_aim).map(|a| game.camera_angle + a)
                        } else {
                            Some(game.camera_angle + (mouse.1 - camera.cy).atan2(mouse.0 - camera.cx))
                        };
                        if ability {
                            let (mx, my) = if unstable {
                                (camera.cx + wild(2) * 600.0 - 300.0, camera.cy + wild(3) * 600.0 - 325.0)
                            } else {
                                mouse
                            };
                            let (x, y) = camera.to_world(mx, my);
                            let angle = game.camera_angle + (my - camera.cy).atan2(mx - camera.cx);
                            ability_at = Some((x, y, angle));
                            // by touch: where it was dragged to, else ahead of the aim (at the
                            // nearest enemy with aim assist)
                            if touch_on && !unstable {
                                let aims = (self.touch.fire_angle(), self.touch.last_aim);
                                let at = touch_ability_at(world, data, &camera, game.camera_angle, touch_cast.flatten(), aims, assist);
                                ability_at = Some(at);
                                self.touch_ability_at = Some(at);
                            }
                        }
                        if game.ability_held() && !ability_down {
                            let (x, y) = camera.to_world(mouse.0, mouse.1);
                            ability_release = Some((x, y, game.camera_angle + (mouse.1 - camera.cy).atan2(mouse.0 - camera.cx)));
                            if let (true, Some(at)) = (touch_on, self.touch_ability_at) {
                                ability_release = Some(at);
                            }
                        }
                        // The middle button: a ping, or the ping wheel.
                        if !self.pings.events.is_empty() {
                            let frame = pings::Frame {
                                world,
                                data,
                                cam: &camera,
                                mini: panel.as_ref().and_then(|p| p.minimap()),
                                on_hud: &on_hud,
                                s: lay.s,
                                now,
                            };
                            ping = self.pings.update(&frame);
                        }
                        let hallucinating = has(bsk_world::condition::HALLUCINATING);
                        let roof = view::roof(world, data, &camera);
                        // dying, we fade from the world
                        let me_alpha = match (&game.dying, &game.grave) {
                            (Some(d), _) => 1.0 - (d.elapsed(now) as f32 / 650.0).clamp(0.0, 1.0),
                            // a ghost, rising from where we fell
                            (None, Some(g)) => grave::me_alpha(g, now),
                            (None, None) => 1.0,
                        };
                        // the Scrying Glass, drawn in its place among what stands round it
                        let glass_show = glass::picture_show(show);
                        let glass_ref = &mut self.glass;
                        let glass_draw = std::cell::RefCell::new(|r: &mut Renderer, rd: &mut redraw::Redrawer, f: &text::Fonts, t: &mut text::Text, obj: &bsk_world::GameObj, cam: &view::Camera, z: f64| {
                            glass_ref.draw_in_world(r, rd, f, t, sprites, data, glass_show, obj, cam, z, now);
                        });
                        let scene = view::Scene { sprites, data, world, camera, time: now, floaters: &game.floaters, bubbles: &game.bubbles, particles: &game.particles, show, hallucinating, roof, me_alpha, inset: None, glass: Some(&glass_draw), ignored: Some(&game.ignored) };
                        prof::mark("pre-world");
                        ground.crucible_sky.dawn = game.crucible.as_ref().map_or(0.0, |c| c.dawn(now));
                        ground.crucible_sky.state = if world.background == arena::SKY_ARENA {
                            game.arena_ring.sky(now)
                        } else {
                            game.crucible.as_ref().map(|c| c.sky(now)).unwrap_or((0, None, 0.0))
                        };
                        view::draw(&scene, renderer, redrawer, ground, fonts, text);
                        game.petals.draw(&camera, renderer, now);
                        // the Arena's ring shifting (arena.rs): its runes, its light, its wave
                        game.arena_ring.draw_world(&camera, renderer, now);
                        // and its pickups and powers (arenapowers.rs)
                        game.arena_powers.draw_world(world, &camera, renderer, now);
                        // The world through a filter (Map.getFilterIndex): paused, else blind, else
                        // drunk (a swaying blur).
                        let dying = game.dying.as_ref().map(|d| d.elapsed(now));
                        let filter = if game.dying.is_none() && game.grave.is_some() {
                            // a ghost's cold sight
                            Some(bsk_render::ScreenFilter::Spirit(1.0))
                        } else if dying.is_some_and(|t| t >= 250) || has(bsk_world::condition::PAUSED) {
                            Some(bsk_render::ScreenFilter::Grey)
                        } else if has(bsk_world::condition::BLIND) {
                            Some(bsk_render::ScreenFilter::Blind)
                        } else if has(bsk_world::condition::DRUNK) {
                            let d = 20.0 + 10.0 * (now as f32 / 1000.0).sin();
                            Some(bsk_render::ScreenFilter::Blur(d / 4.0 * (scale / view::TILE_PX) as f32))
                        } else {
                            None
                        };
                        renderer.world_done(filter);
                        let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
                        if let (None, Some(g)) = (&game.dying, &game.grave) {
                            grave::draw_world(&mut ui, g, lay.camera_point(self.settings.centered(self.touch.on)), &lay, now);
                        }
                        self.signs.draw(&mut ui, world, &camera);
                        self.hall.draw(&mut ui, world, &camera);
                        monument::draw(&mut ui, world, &camera, now);
                        self.vault.draw_marker(&mut ui, world, &camera, (lay.column()[0], lay.h));
                        if bag_preview {
                            hud::draw_bag_previews(&mut ui, world, &camera, lay.s);
                        }
                        game.pings.draw(&mut ui, &camera, (lay.view_w(), lay.h), self.settings.pings_from, now);
                        if let Some(me) = world.player() {
                            game.guide.draw(&mut ui, &camera, (me.x, me.y), &lay, now);
                        }
                        // The top left, down: the quest's health (and who hit it, near it), the
                        // realm's events (only their count near the quest), then the boss history
                        // and the keys.
                        let mut y = hud::draw_quest(&mut ui, &lay, world, &camera, game.quest, &game.dealt, game.quest_damage.as_ref());
                        let near = hud::boss_showing(world, game.quest) && hud::quest_near(world, game.quest);
                        match game.realm_events.as_ref() {
                            Some(info) => {
                                y = self.events.draw(&mut ui, &lay, y, near, world.player().map(|p| (p.x, p.y)), game.quest, info, mouse) + 4.0 * lay.s;
                            }
                            None => self.events.hide(),
                        }
                        // a new account's First Steps, only their header beside the quest's boss
                        match self.quests.first_steps().filter(|_| !game.haunting()) {
                            Some(steps) => {
                                let folded = self.settings.first_steps_folded || near;
                                let guide = game.first_guide.as_ref();
                                let me = world.player();
                                let int = |id: u8| me.and_then(|m| m.stat_int(id)).unwrap_or(0);
                                let here = newcomer::Here {
                                    map: game.map_name(),
                                    level: int(hud::stat::LEVEL),
                                    low: int(hud::stat::HP) * 5 < int(hud::stat::MAX_HP) * 2,
                                    guide: guide.filter(|g| g.who != 255).map(|g| g.who),
                                    nexus_key: &game.nexus_key,
                                };
                                y = self.first_steps.draw(&mut ui, &lay, y, folded, steps, here, mouse) + 4.0 * lay.s;
                                if let Some(g) = guide {
                                    newcomer::draw_guide(&mut ui, &lay, world, &camera, g, now);
                                }
                            }
                            None => self.first_steps.hide(),
                        }
                        self.hud.history_y = hud::draw_history_and_keys(&mut ui, &lay, y, &game.keys, &game.boss_history, &self.hud, mouse);
                        prof::mark("quest");
                    }
                    if let Some(p) = &panel {
                        let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
                        let social = hud::Social {
                            trade: game.trade.as_ref(),
                            invite: game.invite.as_ref().map(|(i, _)| i),
                            locked: &game.locked,
                            ignored: &game.ignored,
                            now,
                            history: &game.boss_history,
                            arena_votes: game.arena_votes.as_ref(),
                            arena_next: game.arena_next.as_ref(),
                            visit: game.visit.as_ref(),
                            crucible_ask: game.crucible_ask,
                death_fame: game.death_fame.as_ref(),
                            fame: &game.fame_stats,
                            pet: game.pet_out.as_ref(),
                        };
                        self.hud.nexus_key = if self.touch.on { String::new() } else { options::key_label(self.settings.key(options::Bind::Nexus)) };
                        self.hud.quests_key = options::key_label(self.settings.key(options::Bind::Quests));
                        self.hud.quests_ready = self.quests.ready();
                        self.hud.pass = self.pass.hud();
                        self.hud.pass_key = options::key_label(self.settings.key(options::Bind::Pass));
                        self.pass.key = self.hud.pass_key.clone();
                        self.hud.in_vault = vault::is_vault(game.map_name());
                        self.hud.hide_adventurers = !self.settings.adventurers;
                        self.hud.interact_key = self.settings.key(options::Bind::Interact).map_or(String::new(), |k| options::key_label(Some(k)));
                        self.hud.tabs_key = self.settings.key(options::Bind::SwitchTabs).map_or(String::new(), |k| options::key_label(Some(k)));
                        self.hud.potion_keys = [
                            options::key_label(self.settings.key(options::Bind::HealthPotion)),
                            options::key_label(self.settings.key(options::Bind::MagicPotion)),
                        ];
                        prof::mark("pre-panel");
                        hud::draw_panel(&mut ui, &lay, world, &mut self.map_colors, p, &self.hud, &social, mouse, game.ability_cooldown_remaining(now));
                        if let Some(mini) = p.minimap() {
                            events::draw_minimap_marks(&mut ui, lay.mini_s(), &mini, game.realm_events.as_ref(), mouse);
                            events::draw_nexus_places(&mut ui, lay.mini_s(), &mini, &game.nexus_places, mouse);
                            hud::draw_minimap_top(&mut ui, &lay, world, p, game.camera_angle, &mini, game.quest);
                            game.pings.draw_minimap(&mut ui, &mini, lay.mini_s(), self.settings.pings_from, now);
                        }
                        prof::mark("panel");
                    }
                }
                let me = game.world.as_ref().and_then(|w| w.player()).and_then(|p| p.name()).unwrap_or("").to_owned();
                let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
                prof::mark("pre-chat");
                self.chat_menu &= self.chat_input.is_some();
                self.chat_clicks = hud::draw_chat(&mut ui, &lay, &game.chat, &me, self.chat_input.as_ref(), self.chat_channel, (self.settings.chat_hidden, self.chat_menu), (self.mouse.0 as f32, self.mouse.1 as f32), self.chat_scroll, self.settings.chat_size, self.settings.chat_alpha, now);
                self.buy_gold = None;
                // (a phone's open card covers where they stand)
                if let Some(p) = game.world.as_ref().and_then(|w| w.player()).filter(|_| lay.card_over().is_none()) {
                    // The frame rate and the ping (L), under the gold and fame.
                    let fps = self.settings.show_fps.then(|| match game.ping {
                        Some(ms) => format!("{:.0} fps  ·  {ms} ms", self.fps_shown),
                        None => format!("{:.0} fps", self.fps_shown),
                    });
                    self.buy_gold = Some(hud::draw_credits(&mut ui, &lay, p, game.show_displays && game.arena.is_none(), fps.as_deref(), mouse));
                }
                if let Some(arena) = game.arena {
                    hud::draw_arena(&mut ui, &lay, arena, now);
                }
                let voting = game.arena_votes.as_ref().is_some_and(|v| v.open);
                if let Some(votes) = &game.arena_votes {
                    let me = game.world.as_ref().and_then(|w| w.me);
                    hud::draw_arena_votes(&mut ui, &lay, votes, game.arena_next.as_ref(), me, mouse);
                }
                // the round being fought, under the wave box while the votes are shut
                if let (Some(fight), false, Some(_)) = (&game.arena_fight, voting, game.arena) {
                    hud::draw_arena_round(&mut ui, &lay, fight);
                }
                if let Some(banner) = &game.arena_banner {
                    hud::draw_arena_banner(&mut ui, &lay, banner, now);
                }
                // the ring's new stage: its title card
                game.arena_ring.draw(&mut ui, &lay, now);
                if let Some(world) = game.world.as_ref() {
                    game.arena_powers.draw(&mut ui, &lay, world, now);
                }
                // the Crucible's tracker and its moments (crucible.rs)
                if let Some(climb) = &game.crucible {
                    climb.draw(&mut ui, &lay, now);
                }
                if let Some(visit) = &game.visit {
                    hud::draw_visit(&mut ui, &lay, visit, now, mouse);
                }
                if self.touch_controls {
                    if let Some(me) = game.world.as_ref().and_then(|w| w.player()) {
                        let left = game.ability_cooldown_remaining(now);
                        if left <= 0 || left > self.ability_cd_max {
                            self.ability_cd_max = left;
                        }
                        let stat = |id: u8| me.stat_int(id).unwrap_or(0);
                        let shown = touch::Shown {
                            alpha: self.settings.touch_alpha,
                            autofire: self.autofire,
                            ability_item: stat(hud::stat::INVENTORY_0 + 1),
                            cooldown: if self.ability_cd_max > 0 { left as f32 / self.ability_cd_max as f32 } else { 0.0 },
                            potions: [
                                (hud::POTIONS[0].0, stat(hud::stat::HEALTH_POTION_STACK)),
                                (hud::POTIONS[1].0, stat(hud::stat::MAGIC_POTION_STACK)),
                            ],
                        };
                        self.touch.draw(&mut ui, &shown);
                    }
                }
                if game.crucible_ask.is_some() {
                    crate::crucible::draw_ask(&mut ui, &lay, mouse);
                }
            }
        }
        if let (Some(far), Phase::Playing(game)) = (view_radius, &mut self.phase) {
            // the dying fire nothing; a ghost may still ping, for those it watches over
            if game.dying.is_some() {
                (fire, ability_at, ping) = (None, None, None);
            }
            if game.grave.is_some() {
                (fire, ability_at, ability_release) = (None, None, None);
            }
            game.want_view_radius(far, now);
            // what we hold, for our death replay
            game.hold_keys(held_keys(keys, fire.is_some(), ability_down || ability_at.is_some()), now);
            if let Some(angle) = fire {
                game.shoot(now, angle, data);
            }
            game.aim_blades(aim_at, data);
            if let Some((x, y, angle)) = ability_at {
                game.use_ability(now, x, y, angle, data);
            }
            if let Some((x, y, angle)) = ability_release {
                game.release_ability(now, x, y, angle, data);
            }
            // a ping too soon after the last few (or to a server without pings) doesn't go
            if let Some(mark) = ping {
                if !game.ping(mark, now) {
                    game.sounds.push(("error".into(), 0.5, false));
                }
            }
        }
        if !status.is_empty() {
            let style = text::Style { size: 18.0, bold: true, color: 0xFFFFFF };
            text.draw_centered(fonts, renderer, &status, lay.camera_point(true).0 as f32, h as f32 / 2.0 + 40.0, style);
        }
        // The dragged item and tooltips go over everything.
        if let (Phase::Playing(game), Some(p)) = (&self.phase, &panel) {
            if let Some(world) = &game.world {
                let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
                let social = hud::Social {
                    trade: game.trade.as_ref(),
                    invite: game.invite.as_ref().map(|(i, _)| i),
                    locked: &game.locked,
                    ignored: &game.ignored,
                    now,
                    history: &game.boss_history,
                    arena_votes: game.arena_votes.as_ref(),
                    arena_next: game.arena_next.as_ref(),
                    visit: game.visit.as_ref(),
                    crucible_ask: game.crucible_ask,
                death_fame: game.death_fame.as_ref(),
                    fame: &game.fame_stats,
                    pet: game.pet_out.as_ref(),
                };
                hud::draw_windows(&mut ui, &lay, world, p, &social, mouse);
                // the guild prompt follows the register's price (an event ending while it's open)
                if matches!(self.npcs.window, Some(npc::Window::Prompt { prompt: npc::Prompt::Guild, .. })) {
                    if let Some(price) = guild_register_price(world, data) {
                        self.npcs.guild_price = Some(price);
                    }
                }
                // a skin bought at the Armoire is the account's once the character wears it
                if let (Some(skin), Some(me)) = (self.npcs.buying, world.player()) {
                    if me.stat_int(hud::stat::TEXTURE) == Some(skin as i32) {
                        self.npcs.buying = None;
                        if let Some(list) = &mut self.front.list {
                            if !list.owned_skins.contains(&skin) {
                                list.owned_skins.push(skin);
                            }
                        }
                    }
                }
                self.npcs.draw(&mut ui, &lay, world.player(), mouse, now);
                self.market.draw(&mut ui, &lay, world.player(), mouse, now);
                self.forge.draw(&mut ui, &lay, world.player(), mouse, now);
                let inv: Vec<(u8, [f32; 4])> = p.slots.iter().filter(|s| matches!(s.kind, hud::SlotKind::Inventory(_))).map(|s| (s.index, s.rect())).collect();
                self.vault.draw(&mut ui, &lay, world.player(), &inv, mouse, now);
                self.quests.draw(&mut ui, &lay, world.player(), mouse, now);
                // our pet out, for the pass's Pets tab
                let my_pet = world.me.and_then(|me| world.objects.values().find(|o| o.pet_owner() == Some(me))).map(|o| o.object_type);
                self.pass.draw(&mut ui, &lay, world.player(), my_pet, mouse, now);
                // the toasts and banners wait while we die
                if game.dying.is_none() {
                    self.quests.draw_toasts(&mut ui, &lay, now);
                }
                self.community.draw(&mut ui, &lay, world.player(), mouse, now);
                self.collection.draw(&mut ui, &lay, world.player(), mouse, now);
                self.pet_pen.draw(&mut ui, &lay, world.player(), mouse);
                self.key_pets.draw(&mut ui, &lay, world.player(), mouse, now);
                self.glass.draw_big(&mut ui, &lay, show, &game.chat, world.player().and_then(|p| p.name()).unwrap_or(""), world.player(), mouse, now);
                if game.dying.is_none() {
                    let below = self.quests.toasts_end(&lay);
                    self.gold_sale.draw(&mut ui, &lay, below, now);
                    let below = self.gold_sale.end(&lay, below);
                    self.community.draw_banners(&mut ui, &lay, below, now);
                    let button = self.hud.pass.map(|_| lay.pass_button(self.hud.in_vault));
                    self.pass.draw_toasts(&mut ui, &lay, button, below, now);
                }
                if window_over || self.collection.open || self.pet_pen.open || self.key_pets.open {
                    self.found_us.hide();
                } else {
                    self.found_us.draw(&mut ui, &lay, mouse, now);
                }
                prof::mark("chat..windows");
                hud::draw_overlay(&mut ui, &lay, world, p, &self.hud, mouse);
                self.pings.draw(&mut ui, mouse, lay.s, now);
                prof::mark("overlay");
            }
        }
        // The crosshair, over the world while nothing else has the mouse; the pointer hides
        // while it shows.
        let crosshair = self.settings.crosshair
            && matches!(&self.phase, Phase::Playing(g) if g.world.is_some() && !g.haunting())
            && !on_hud(mouse)
            && !self.game_menu
            && !self.options_ui.open
            && !self.changelog.open
            && !self.market.open
            && !self.forge.open
            && !self.vault.open
            && !self.glass.open
            && !self.quests.open
            && !self.pass.open
            && !self.quests.on_toast(mouse)
            && !self.community.open
            && !self.community.on_banner(mouse)
            && !self.gold_sale.on(mouse)
            && !self.found_us.on(mouse)
            && !self.collection.open
            && !self.pet_pen.open
            && !self.key_pets.open
            && self.npcs.window.is_none()
            && self.hud.drag.is_none()
            && !self.pings.wheel_open(mouse, lay.s, now)
            && !self.grave_ui.on(mouse);
        if crosshair {
            let look = &self.settings.crosshair_look;
            crosshair::draw(renderer, (mouse.0 as f32, mouse.1 as f32), lay.s.max(0.75) * look.size, look);
        }
        hide_pointer(&self.window, &mut self.cursor_hidden, crosshair, "game");
        if let Phase::Playing(Game { white_bag_at: Some((at, shiny)), .. }) = &self.phase {
            let (_, h) = renderer.size();
            whitebag::draw(renderer, [0.0, 0.0, lay.column()[0], h as f32], lay.s, now - at, *shiny);
        }
        if let Phase::Playing(Game { dying: Some(d), .. }) = &self.phase {
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            death::draw(&mut ui, d, lay.camera_point(self.settings.centered(self.touch.on)), (w as f32, h as f32), now);
        }
        if let Phase::Playing(Game { crawl: Some(at), crawl_skip, .. }) = &self.phase {
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            crawl::draw(&mut ui, now - at, (w as f32, h as f32), now, *crawl_skip);
        }
        // Lingering at the grave: the banner (how we died, who we follow, Continue).
        self.grave_ui.buttons.clear();
        if let Phase::Playing(game @ Game { dying: None, grave: Some(_), .. }) = &self.phase {
            let following = game.grave.as_ref().and_then(|g| g.follow).and_then(|(id, _)| game.world.as_ref()?.objects.get(&id)?.name().map(str::to_owned));
            let others = game.followable(data).len();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            if let Some(g) = &game.grave {
                let shown = if self.game_menu || self.options_ui.open { (-1.0, -1.0) } else { mouse };
                grave::draw(&mut ui, &mut self.grave_ui, g, following.as_deref(), others, &lay, shown, now);
                let (w, h) = ui.renderer.size();
                grave::draw_leaving(&mut ui, g, (w as f32, h as f32), now);
            }
        }
        // a replay from the Scrying Glass, over all the game
        if let (true, Some(v)) = (self.replay_over_game, self.replay.as_mut()) {
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            v.set_key_names(&self.settings);
            v.draw(&mut ui, show, w as f32, h as f32, mouse);
        }
        if self.game_menu {
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            self.menu_buttons = screens::draw_game_menu(&mut ui, w as f32, h as f32, mouse);
        }
        if self.options_ui.open {
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            self.options_ui.in_game = true;
            self.options_ui.draw(&mut ui, &lay, &self.settings, mouse);
        }
        {
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            self.changelog.draw_note(&mut ui, 12.0 * lay.s, 12.0 * lay.s, lay.s, mouse, now);
            self.changelog.draw(&mut ui, w as f32, h as f32, &cl_entries, version::VERSION, cl_coming.as_deref(), mouse);
        }
        self.finish_frame(now);
        if to_chars {
            self.leave_game(None);
        }
    }

    /// The game's text in the language in use: load it when it's first picked, and give the data
    /// its names.
    fn load_texts(&mut self) {
        let Some(l) = &mut self.loaded else { return };
        if let Some(code) = content::wanted() {
            let (source, proxy, texts) = (l.source.clone(), self.proxy.clone(), l.texts.clone());
            let task = async move {
                let file = load_texts(&source, &texts, code).await;
                let _ = proxy.send_event(UserEvent::Texts(code, file));
            };
            #[cfg(not(target_arch = "wasm32"))]
            pollster::block_on(task);
            #[cfg(target_arch = "wasm32")]
            wasm_bindgen_futures::spawn_local(task);
        }
        if l.named != content::stamp() {
            l.named = content::stamp();
            l.data.rename(content::name);
            self.market.renamed();
        }
    }

    /// Load the fonts this frame's letters lacked.
    fn load_fonts(&mut self) {
        let Some(l) = &self.loaded else { return };
        for name in l.fonts.wanted() {
            let Some(font) = l.other_fonts.iter().find(|f| f.name == name).cloned() else { continue };
            log::info!("font: {name}");
            let (source, proxy) = (l.source.clone(), self.proxy.clone());
            let task = async move {
                let files = load_font(&source, &font).await;
                let _ = proxy.send_event(UserEvent::Font(font.name, files));
            };
            #[cfg(not(target_arch = "wasm32"))]
            pollster::block_on(task);
            #[cfg(target_arch = "wasm32")]
            wasm_bindgen_futures::spawn_local(task);
        }
    }

    /// The system's input method, on only while a text box takes the keys (else a Korean
    /// keyboard's letters wouldn't walk), its list of words under the box; and what it's putting
    /// together, in a strip over the box.
    fn input_method(&mut self, typing: Option<&textedit::boxes::TextBox>) {
        let Some(window) = &self.window else { return };
        if self.composes != typing.is_some() {
            self.composes = typing.is_some();
            window.set_ime_allowed(self.composes);
            self.composing.clear();
        }
        let Some(b) = typing else { return };
        let k = self.input_k;
        let [x, y, w, h] = b.rect.map(|v| v as f64 / k);
        window.set_ime_cursor_area(winit::dpi::PhysicalPosition::new(x, y), winit::dpi::PhysicalSize::new(w, h));
        if self.composing.is_empty() {
            return;
        }
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
        let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
        let size = (b.rect[3] * 0.5).clamp(14.0, 28.0).round();
        let pad = (size * 0.45).round();
        let width = ui.measure(&self.composing, size, false) + 2.0 * pad;
        let strip = [b.rect[0], (b.rect[1] - size * 1.7 - 2.0).max(0.0), width, size * 1.7];
        theme::fill(ui.renderer, strip, 5.0, theme::color::FIELD, 1.0);
        theme::fill(ui.renderer, [strip[0] + pad, strip[1] + strip[3] - 3.0, width - 2.0 * pad, 1.0], 0.5, theme::color::ACCENT, 1.0);
        ui.label(&self.composing, strip[0] + pad, strip[1] + size * 0.24, size, false, theme::color::TEXT);
    }

    /// Present the frame: the --shot capture, and the title's frame rate.
    fn finish_frame(&mut self, now: i32) {
        let status = match &self.phase {
            Phase::Menu => String::new(),
            Phase::Playing(game) => game.status.clone(),
        };
        // the phone's keyboard follows the text boxes drawn, and a window taller than the
        // screen scrolls to the one being typed in
        let boxes = textedit::boxes::end_frame();
        self.load_fonts();
        self.load_texts();
        self.input_method(boxes.iter().find(|b| b.keys));
        if let (true, Some(b), Some(h)) = (self.touch.on, boxes.iter().find(|b| b.typing), self.loaded.as_ref().map(|l| l.renderer.size().1)) {
            hud::page::reveal(b.rect[1], b.rect[1] + b.rect[3], h as f32);
        }
        #[cfg(target_arch = "wasm32")]
        {
            // a tapped box scrolls into what the keyboard leaves of the screen, as the keyboard
            // opens and as it's typed in; between, a finger may scroll the page
            let over = web::keyboard(self.touch.on, boxes);
            let h = self.loaded.as_ref().map_or(0, |l| l.renderer.size().1);
            self.keyboard_over = over.map(|(i, b)| {
                let since = match self.keyboard_over.take() {
                    Some((j, was_h, text, since)) if (j, was_h) == (i, h) && text == b.text => since,
                    _ => now,
                };
                if now - since < 400 {
                    hud::page::reveal(b.rect[1], b.rect[1] + b.rect[3], h as f32);
                }
                (i, h, b.text, since)
            });
        }
        #[cfg(not(target_arch = "wasm32"))]
        drop(boxes);
        let portrait = self.touch_portrait();
        let px = touch_px(&self.window, self.input_k);
        let Some(loaded) = self.loaded.as_mut() else { return };
        if self.touch.on {
            let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
            let (w, h) = renderer.size();
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            if portrait {
                touch::draw_turn_sideways(&mut ui, px, now);
            } else {
                hud::page::draw_bar(&mut ui, w as f32, h as f32, px);
            }
        }
        let renderer = &mut loaded.renderer;
        if let Some((_, after)) = &self.shot {
            if now as f32 >= after * 1000.0 && !renderer.capture_next_frame() {
                log::error!("--shot: this surface can't be read back");
                self.quit = true;
            }
        }
        prof::mark("rest");
        let built = self.frame_start_bench.elapsed();
        let queued = renderer.queued();
        if let Err(e) = renderer.present(0x000000) {
            log::warn!("present: {e}");
        }
        prof::mark("present");
        // --bench: where the time goes, every two seconds.
        if let Some(b) = &mut self.bench {
            b.frames += 1;
            b.build += built.as_secs_f64();
            let whole = self.frame_start_bench.elapsed().as_secs_f64();
            b.total += whole;
            b.worst = b.worst.max(whole);
            if b.since.elapsed().as_secs_f64() >= 2.0 {
                let n = b.frames as f64;
                log::info!(
                    "bench: {:.0} fps, build {:.3} ms, present {:.3} ms, slowest frame {:.1} ms, {} quads, {} tri verts, {} draws",
                    n / b.since.elapsed().as_secs_f64(),
                    b.build / n * 1000.0,
                    (b.total - b.build) / n * 1000.0,
                    b.worst * 1000.0,
                    queued.0,
                    queued.1,
                    renderer.last_draws
                );
                log::info!("bench: {}", prof::report(b.frames));
                *b = Bench::default();
            }
        }
        self.frame_start_bench = Instant::now();
        if let Some(image) = renderer.take_capture() {
            let path = self.shot.take().map(|s| s.0).unwrap_or_default();
            match image.save(&path) {
                Ok(()) => log::info!("saved {path}"),
                Err(e) => log::error!("{path}: {e}"),
            }
            // `--look compare`: the same frame again with the look off, beside it.
            if std::env::args().any(|a| a == "compare") {
                renderer.set_look(look(false, false, 1.0));
                renderer.capture_next_frame();
                let _ = renderer.present(0x000000);
                if let Some(plain) = renderer.take_capture() {
                    let off = path.replace(".png", "-off.png");
                    match plain.save(&off) {
                        Ok(()) => log::info!("saved {off}"),
                        Err(e) => log::error!("{off}: {e}"),
                    }
                }
            }
            self.quit = true;
        }

        self.fps_frames += 1;
        let elapsed = self.fps_since.elapsed().as_secs_f32();
        if elapsed >= 0.5 {
            self.fps_shown = self.fps_frames as f32 / elapsed;
            let mut title = format!("{TITLE} - {:.0} fps, {} draws", self.fps_shown, renderer.last_draws);
            if !status.is_empty() {
                title += &format!(" - {status}");
            }
            if title != self.last_title {
                if let Some(window) = &self.window {
                    window.set_title(&title);
                }
                if !status.is_empty() && !self.last_title.ends_with(&status) {
                    log::info!("{status}");
                }
                self.last_title = title;
            }
            self.fps_frames = 0;
            self.fps_since = Instant::now();
        }
    }
}

/// Hide the pointer (for the crosshair) or show it again, logging the change and where.
fn hide_pointer(window: &Option<Arc<Window>>, hidden: &mut bool, hide: bool, place: &str) {
    if hide != *hidden {
        *hidden = hide;
        log::info!("pointer {} ({place})", if hide { "hidden" } else { "shown" });
        if let Some(window) = window {
            window.set_cursor_visible(!hide);
        }
    }
}

/// Where a test run's window opens: a scripted run (`--shot`, `--hold`, `--mouse-script`), or any
/// run given `--display-of <text>`, opens on the display holding the window whose title has that
/// text (by default Visual Studio Code's, where the tests are run from), else the window in use;
/// other runs where the system puts them.
#[cfg(not(target_arch = "wasm32"))]
fn test_display(event_loop: &ActiveEventLoop) -> Option<winit::monitor::MonitorHandle> {
    let args: Vec<String> = std::env::args().collect();
    let wanted = args.iter().position(|a| a == "--display-of").and_then(|i| args.get(i + 1)).cloned();
    let scripted = args.iter().any(|a| matches!(a.as_str(), "--shot" | "--hold" | "--mouse-script" | "--fingers"));
    if wanted.is_none() && !scripted {
        return None;
    }
    let (x, y) = window_centre(wanted.as_deref().unwrap_or("Visual Studio Code"))?;
    event_loop.available_monitors().find(|m| {
        let (p, s) = (m.position(), m.size());
        x >= p.x && y >= p.y && x < p.x + s.width as i32 && y < p.y + s.height as i32
    })
}

/// The middle of the first shown window whose title has `title` in it, else of the window in use
/// (on the screen, physical pixels).
#[cfg(windows)]
fn window_centre(title: &str) -> Option<(i32, i32)> {
    use windows_sys::Win32::Foundation::{BOOL, HWND, LPARAM, RECT};
    use windows_sys::Win32::UI::WindowsAndMessaging::{EnumWindows, GetForegroundWindow, GetWindowRect, GetWindowTextW, IsIconic, IsWindowVisible};
    struct Search {
        title: String,
        found: HWND,
    }
    unsafe extern "system" fn each(hwnd: HWND, data: LPARAM) -> BOOL {
        let search = &mut *(data as *mut Search);
        if IsWindowVisible(hwnd) == 0 || IsIconic(hwnd) != 0 {
            return 1;
        }
        let mut buf = [0u16; 512];
        let n = GetWindowTextW(hwnd, buf.as_mut_ptr(), buf.len() as i32);
        if n > 0 && String::from_utf16_lossy(&buf[..n as usize]).contains(&search.title) {
            search.found = hwnd;
            return 0;
        }
        1
    }
    let mut search = Search { title: title.to_owned(), found: 0 };
    unsafe {
        EnumWindows(Some(each), &mut search as *mut Search as LPARAM);
        let hwnd = if search.found != 0 { search.found } else { GetForegroundWindow() };
        let mut r = RECT { left: 0, top: 0, right: 0, bottom: 0 };
        (hwnd != 0 && GetWindowRect(hwnd, &mut r) != 0).then(|| ((r.left + r.right) / 2, (r.top + r.bottom) / 2))
    }
}

#[cfg(all(not(windows), not(target_arch = "wasm32")))]
fn window_centre(_title: &str) -> Option<(i32, i32)> {
    None
}

impl ApplicationHandler<UserEvent> for App {
    fn resumed(&mut self, event_loop: &ActiveEventLoop) {
        if self.window.is_some() {
            return;
        }
        let attributes = Window::default_attributes().with_title(TITLE);
        #[cfg(not(target_arch = "wasm32"))]
        let attributes = {
            // `--size WxH` (tests): the window's size in physical pixels.
            let args: Vec<String> = std::env::args().collect();
            let size = args.iter().position(|a| a == "--size").and_then(|i| args.get(i + 1)).and_then(|v| {
                let (w, h) = v.split_once('x')?;
                Some((w.parse::<u32>().ok()?, h.parse::<u32>().ok()?))
            });
            match size {
                Some((w, h)) => attributes.with_inner_size(winit::dpi::PhysicalSize::new(w, h)),
                None => attributes.with_inner_size(winit::dpi::LogicalSize::new(1280.0, 800.0)),
            }
            .with_fullscreen(
                (self.settings.fullscreen && size.is_none() && self.resume.is_none())
                    .then_some(winit::window::Fullscreen::Borderless(None)),
            )
            .with_window_icon(window_icon(false))
            // A scripted test run opens behind the window in use, so it doesn't take the keyboard.
            .with_active(!args.iter().any(|a| matches!(a.as_str(), "--shot" | "--hold" | "--mouse-script" | "--fingers")))
        };
        // ...and on the display the person works on (`test_display`), in its middle.
        #[cfg(not(target_arch = "wasm32"))]
        let attributes = match test_display(event_loop) {
            Some(monitor) => {
                let (mp, ms) = (monitor.position(), monitor.size());
                let size = attributes.inner_size.map_or(winit::dpi::PhysicalSize::new(1280, 800), |s| s.to_physical::<u32>(monitor.scale_factor()));
                let x = mp.x + (ms.width as i32 - size.width as i32).max(0) / 2;
                let y = mp.y + (ms.height as i32 - size.height as i32).max(0) / 2;
                attributes.with_position(winit::dpi::PhysicalPosition::new(x, y))
            }
            None => attributes,
        };
        #[cfg(target_os = "windows")]
        let attributes = {
            use winit::platform::windows::WindowAttributesExtWindows;
            attributes.with_taskbar_icon(window_icon(true))
        };
        // In a browser the page's CSS sizes the canvas.
        #[cfg(target_arch = "wasm32")]
        let attributes = {
            use winit::platform::web::WindowAttributesExtWebSys;
            attributes.with_append(true)
        };
        // Resuming from the version before: hidden until it's ready to take over.
        #[cfg(not(target_arch = "wasm32"))]
        let attributes = attributes.with_visible(self.resume.is_none());
        let window = Arc::new(event_loop.create_window(attributes).expect("create window"));
        // A `--size` test run stays windowed whatever the setting; a change from there on applies.
        #[cfg(not(target_arch = "wasm32"))]
        {
            self.fullscreen_applied = Some(self.settings.fullscreen);
        }
        self.window = Some(window.clone());

        let proxy = self.proxy.clone();
        let task = async move {
            let event = match load(window).await {
                Ok(loaded) => UserEvent::Ready(loaded),
                Err(e) => UserEvent::Failed(e),
            };
            let _ = proxy.send_event(event);
        };
        #[cfg(not(target_arch = "wasm32"))]
        pollster::block_on(task);
        #[cfg(target_arch = "wasm32")]
        wasm_bindgen_futures::spawn_local(task);
    }

    fn user_event(&mut self, event_loop: &ActiveEventLoop, event: UserEvent) {
        match event {
            UserEvent::Ready(loaded) => {
                self.loaded = Some(loaded);
                // The page's loading screen can go (`window.bskReady()`, web/index.html).
                #[cfg(target_arch = "wasm32")]
                if let Some(window) = web_sys::window() {
                    use wasm_bindgen::JsCast;
                    if let Ok(f) = js_sys::Reflect::get(&window, &wasm_bindgen::JsValue::from_str("bskReady")) {
                        if let Some(f) = f.dyn_ref::<js_sys::Function>() {
                            let _ = f.call0(&wasm_bindgen::JsValue::NULL);
                        }
                    }
                }
                if let Some(window) = &self.window {
                    let size = window.inner_size();
                    window.request_redraw();
                    self.fit_renderer(size);
                }
                self.start();
                #[cfg(not(target_arch = "wasm32"))]
                self.show_resumed_window();
            }
            UserEvent::Font(name, files) => {
                if let Some(l) = &mut self.loaded {
                    l.fonts.add(&name, files);
                }
            }
            UserEvent::Texts(code, file) => add_texts(code, file),
            UserEvent::Failed(e) => {
                log::error!("startup failed: {e}");
                event_loop.exit();
            }
        }
    }

    fn window_event(&mut self, event_loop: &ActiveEventLoop, _id: WindowId, event: WindowEvent) {
        match event {
            WindowEvent::CloseRequested => {
                if let Phase::Playing(game) = &mut self.phase {
                    game.close();
                }
                event_loop.exit();
            }
            WindowEvent::Resized(size) => {
                self.fit_renderer(size);
            }
            WindowEvent::ModifiersChanged(m) => {
                self.alt_held = m.state().alt_key();
                self.shift_held = m.state().shift_key();
                // a tooltip's Details show all of themselves while Shift is held
                itemtip::set_details_held(self.shift_held);
                // Cmd on a Mac edits text as Ctrl does elsewhere.
                self.ctrl_held = m.state().control_key()
                    || (cfg!(any(target_arch = "wasm32", target_os = "macos")) && m.state().super_key());
            }
            WindowEvent::KeyboardInput { event, .. } => {
                // a key the input method took (Enter picking a word) isn't the game's
                if event.state == ElementState::Pressed && event.logical_key == winit::keyboard::Key::Named(winit::keyboard::NamedKey::Process) {
                    return;
                }
                let PhysicalKey::Code(code) = event.physical_key else { return };
                let text = event.text.as_ref().map(|t| t.to_string());
                self.key_input(code, event.state == ElementState::Pressed, event.repeat, text);
            }
            // Korean, Japanese and Chinese as the input method puts them together, then done (F24
            // carrying the text, as the phone's keyboard does)
            WindowEvent::Ime(ime) => match ime {
                winit::event::Ime::Preedit(text, _) => self.composing = text,
                winit::event::Ime::Commit(text) => {
                    self.composing.clear();
                    self.key_input(KeyCode::F24, true, false, Some(text));
                    self.key_input(KeyCode::F24, false, false, None);
                }
                winit::event::Ime::Enabled | winit::event::Ime::Disabled => self.composing.clear(),
            },
            WindowEvent::Focused(false) => {
                self.keys.clear();
                self.mouse_down = false;
                // a finger lifted on a text box opens the phone's keyboard, which takes the focus
                // before the game has seen the finger lift
                if !touch::page::keyboard_took_focus() {
                    self.touch.clear();
                }
            }
            // Fingers: in the browser, or the desktop's with --touch (a touchscreen's touches
            // otherwise come as the mouse, as Windows makes them).
            WindowEvent::Touch(t) if cfg!(target_arch = "wasm32") || self.touch_test => {
                if let Some(a) = &mut self.audio {
                    a.wake();
                }
                self.touch.seen = true;
                let phase = match t.phase {
                    winit::event::TouchPhase::Started => touch::Phase::Down,
                    winit::event::TouchPhase::Moved => touch::Phase::Move,
                    winit::event::TouchPhase::Ended => touch::Phase::Up,
                    winit::event::TouchPhase::Cancelled => touch::Phase::Cancel,
                };
                let k = self.input_k;
                self.touch.event(t.id, phase, (t.location.x * k, t.location.y * k));
            }
            // A --mouse test position stays put whatever the real cursor does.
            WindowEvent::CursorMoved { position, .. } if !self.mouse_fixed => {
                let k = self.input_k;
                let at = (position.x * k, position.y * k);
                // a real mouse moving puts touch play away (Options, Touch: Automatic)
                if !self.touch_test && !self.touch.busy() && (at.0 - self.mouse.0).hypot(at.1 - self.mouse.1) > 2.0 {
                    self.touch.seen = false;
                }
                self.mouse = at;
            }
            WindowEvent::MouseWheel { delta, .. } => {
                let lines = match delta {
                    winit::event::MouseScrollDelta::LineDelta(_, y) => y,
                    winit::event::MouseScrollDelta::PixelDelta(p) => (p.y / 40.0) as f32,
                };
                self.wheel_lines(lines);
            }
            // a saved death replay dropped on the window, out of the game: it plays
            WindowEvent::DroppedFile(path) if matches!(self.phase, Phase::Menu) => self.replay_open = Some(path),
            WindowEvent::MouseInput { .. } if self.mouse_fixed => {}
            WindowEvent::MouseInput { state, button: winit::event::MouseButton::Right, .. } => {
                self.right_button(state == ElementState::Pressed, self.mouse);
            }
            // the side buttons (4 and 5) can be bound in Options as keys are
            WindowEvent::MouseInput { state, button, .. } if options::mouse_key(button).is_some() => {
                if let Some(code) = options::mouse_key(button) {
                    self.key_input(code, state == ElementState::Pressed, false, None);
                }
            }
            WindowEvent::MouseInput { state, button: winit::event::MouseButton::Middle, .. } => {
                if let Some(a) = &mut self.audio {
                    a.wake();
                }
                // A ping, or the ping wheel: handled in the frame, where the camera is known.
                self.pings.events.push((state == ElementState::Pressed, self.mouse));
            }
            WindowEvent::MouseInput { state, button: winit::event::MouseButton::Left, .. } => {
                if let Some(a) = &mut self.audio {
                    a.wake();
                }
                // Handled in the frame, where the HUD's layout is known.
                self.clicks.push((state == ElementState::Pressed, self.mouse));
            }
            WindowEvent::RedrawRequested => {
                self.frame();
                if self.quit {
                    if let Phase::Playing(game) = &mut self.phase {
                        if let Some(me) = game.world.as_ref().and_then(|w| w.player()) {
                            log::info!("player at ({:.2}, {:.2}); {}", me.x, me.y, if game.ended { &game.status } else { "connected" });
                        }
                        game.close();
                    }
                    event_loop.exit();
                    return;
                }
                if let Some(window) = &self.window {
                    window.request_redraw();
                }
            }
            _ => {}
        }
    }
}

fn main() {
    #[cfg(not(target_arch = "wasm32"))]
    env_logger::Builder::from_env(env_logger::Env::default().default_filter_or("info,wgpu_core=warn,wgpu_hal=warn"))
        .init();
    #[cfg(target_arch = "wasm32")]
    {
        std::panic::set_hook(Box::new(console_error_panic_hook::hook));
        textedit::clipboard::listen();
        web::listen();
        let _ = console_log::init_with_level(log::Level::Info);
    }

    let event_loop = EventLoop::<UserEvent>::with_user_event().build().expect("event loop");
    let app = App {
        composing: String::new(),
        composes: false,
        proxy: event_loop.create_proxy(),
        window: None,
        loaded: None,
        phase: Phase::Menu,
        started: Instant::now(),
        last_frame: 0,
        keys: HashSet::new(),
        fps_frames: 0,
        fps_since: Instant::now(),
        fps_shown: 0.0,
        frame_start: Instant::now(),
        bench: std::env::args().any(|a| a == "--bench").then(|| {
            prof::enable();
            Bench::default()
        }),
        frame_start_bench: Instant::now(),
        wheel: 0.0,
        last_title: String::new(),
        shot: shot_args(),
        hdr_paper: hdr::windows_hdr(),
        quit: false,
        holds: hold_args(),
        holds_from: None,
        last_scripted: None,
        pressed: Vec::new(),
        chat_input: None,
        chat_channel: hud::ChatChannel::default(),
        chat_menu: false,
        chat_history: ChatHistory::default(),
        chat_scroll: None,
        chat_log: Vec::new(),
        teller: 0,
        chat_clicks: Vec::new(),
        buy_gold: None,
        chat_send: Vec::new(),
        say: say_lines(),
        say_sent_in: None,
        say_given: (!say_arg().is_empty()).then_some(()),
        alt_held: false,
        shift_held: false,
        ctrl_held: false,
        right_clicks: Vec::new(),
        hud: Default::default(),
        cursor_hidden: false,
        clicks: Vec::new(),
        map_colors: Default::default(),
        cast_every: text_arg("--cast").and_then(|v| v.parse().ok()).filter(|&ms: &i32| ms > 0),
        cast_beat: 0,
        walk_to: walk_to_arg().first().copied(),
        walk_more: walk_to_arg().into_iter().skip(1).collect(),
        mouse: mouse_arg().unwrap_or((0.0, 0.0)),
        mouse_fixed: mouse_arg().is_some() || !mouse_script_arg().is_empty(),
        mouse_script: mouse_script_arg(),
        finger_script: finger_script_arg(),
        mouse_down: false,
        autofire: false,
        script_aim: aim_arg(),
        front: Default::default(),
        endpoint: None,
        account: None,
        signed_in_with_token: false,
        token_asked: false,
        token_request: None,
        test_login: false,
        guest: false,
        request: None,
        death_fame: None,
        death_fame_asked: false,
        fame_of: None,
        replay_request: None,
        replay_file: None,
        replay: None,
        replay_auto: false,
        replay_open: text_arg("--replay").map(std::path::PathBuf::from),
        replay_back: screens::Screen::Death,
        replay_fetch: None,
        replay_over_game: false,
        comments_request: None,
        glass_feed_request: None,
        discord_code_at: None,
        sprite_editor: Default::default(),
        discord_asked: None,
        screen_test: text_arg("--screen"),
        front_keys: Vec::new(),
        game_menu: false,
        menu_buttons: Vec::new(),
        npcs: Default::default(),
        npc_request: None,
        signs: signs::Signs::default(),
        hall: champions::Hall::default(),
        npc_keys: Vec::new(),
        audio: None,
        settings: options::Settings::load(),
        options_ui: options::OptionsUi::opened_at(text_arg("--options")),
        market: Default::default(),
        forge: Default::default(),
        events: Default::default(),
        first_steps: Default::default(),
        quests: Default::default(),
        quest_acts: Vec::new(),
        pass: Default::default(),
        pass_acts: Vec::new(),
        auto_drunk: AutoDrink::default(),
        search_map: 0,
        community: Default::default(),
        community_acts: Vec::new(),
        gold_sale: Default::default(),
        found_us: Default::default(),
        collection: Default::default(),
        pet_pen: Default::default(),
        key_pets: Default::default(),
        keeper_acts: Vec::new(),
        forge_acts: Vec::new(),
        vault: Default::default(),
        glass: Default::default(),
        grave_ui: Default::default(),
        pings: Default::default(),
        type_text: text_arg("--type"),
        npc_test: text_arg("--npc"),
        chat_test: text_arg("--chat"),
        quests_test: text_arg("--quests"),
        pass_test: text_arg("--pass"),
        champions_test: text_arg("--champions"),
        effect_test: text_arg("--effect").and_then(|t| t.parse().ok()).map(|t| (t, i32::MIN / 2)),
        changelog: Default::default(),
        noted_version: false,
        #[cfg(not(target_arch = "wasm32"))]
        updater: None,
        #[cfg(not(target_arch = "wasm32"))]
        handover: None,
        #[cfg(not(target_arch = "wasm32"))]
        handover_failed: false,
        #[cfg(not(target_arch = "wasm32"))]
        update_told: String::new(),
        #[cfg(not(target_arch = "wasm32"))]
        resume: update::read_resume(),
        #[cfg(not(target_arch = "wasm32"))]
        show_window: None,
        #[cfg(not(target_arch = "wasm32"))]
        fullscreen_applied: None,
        touch: touch::Touch::new(options::phone()),
        touch_controls: false,
        touch_binds: Vec::new(),
        touch_test: std::env::args().any(|a| a == "--touch"),
        touch_ability_at: None,
        touch_turn: 0.0,
        touch_turn_reset: false,
        page_screen: None,
        full_size: (0, 0),
        #[cfg(target_arch = "wasm32")]
        keyboard_over: None,
        ability_cd_max: 0,
        input_k: 1.0,
    };
    #[cfg(not(target_arch = "wasm32"))]
    {
        let mut app = app;
        event_loop.run_app(&mut app).expect("event loop");
    }
    #[cfg(target_arch = "wasm32")]
    {
        use winit::platform::web::EventLoopExtWebSys;
        event_loop.spawn_app(app);
    }
}

#[cfg(test)]
mod frame_cap_tests {
    use super::{frame_cap, MENU_FPS};

    #[test]
    fn menus_hold_to_thirty() {
        assert_eq!(frame_cap(0, true), Some(MENU_FPS));
        assert_eq!(frame_cap(144, true), Some(MENU_FPS));
        assert_eq!(frame_cap(20, true), Some(20));
        assert_eq!(frame_cap(0, false), None);
        assert_eq!(frame_cap(144, false), Some(144));
    }
}

#[cfg(test)]
mod held_keys_tests {
    use super::held_keys;
    use bsk_net::replay::keys;

    #[test]
    fn says_the_ways_walked() {
        assert_eq!(held_keys((0.0, 0.0), false, false), 0);
        assert_eq!(held_keys((0.0, -1.0), true, false), keys::UP | keys::SHOOT);
        assert_eq!(held_keys((1.0, 1.0), false, true), keys::RIGHT | keys::DOWN | keys::ABILITY);
        // a scripted walk, a little left of straight up: up only
        let a = -std::f64::consts::FRAC_PI_2 - 0.2;
        assert_eq!(held_keys((a.cos(), a.sin()), false, false), keys::UP);
        // and on the diagonal: both
        let a = -3.0 * std::f64::consts::FRAC_PI_4;
        assert_eq!(held_keys((a.cos(), a.sin()), false, false), keys::UP | keys::LEFT);
    }
}

#[cfg(test)]
mod chat_history_tests {
    use super::{chat_line, ChatHistory};

    #[test]
    fn a_line_clicked_away_from_comes_back_once() {
        let mut history = ChatHistory::default();
        let mut line = chat_line("hello there");
        line.cursor = 5;
        history.set_aside(Some(line.clone()));
        // the cursor comes back where it was, too
        assert_eq!(history.open(), line);
        assert_eq!(history.open(), chat_line(""));
    }

    #[test]
    fn a_line_with_nothing_typed_leaves_the_kept_one() {
        let mut history = ChatHistory::default();
        history.set_aside(Some(chat_line("hello")));
        for bare in ["", "  ", "/", "/g ", "/p ", "/tell Bob "] {
            history.set_aside(Some(chat_line(bare)));
        }
        history.set_aside(None);
        assert_eq!(history.open().text, "hello");
        for typed in ["/g hi", "/tell Bob hi", "/nexus"] {
            history.set_aside(Some(chat_line(typed)));
            assert_eq!(history.open().text, typed);
        }
    }

    #[test]
    fn up_and_down_recall_lines_and_restore_the_draft() {
        let mut history = ChatHistory::default();
        history.submit("/first");
        history.submit("second message");
        let mut input = chat_line("unfinished");

        history.navigate(&mut input, true);
        assert_eq!(input.text, "second message");
        history.navigate(&mut input, true);
        assert_eq!(input.text, "/first");
        history.navigate(&mut input, true);
        assert_eq!(input.text, "/first");
        history.navigate(&mut input, false);
        assert_eq!(input.text, "second message");
        history.navigate(&mut input, false);
        assert_eq!(input.text, "unfinished");
        history.navigate(&mut input, false);
        assert_eq!(input.text, "unfinished");
    }

    #[test]
    fn navigating_from_a_recalled_line_restores_the_original_draft() {
        let mut history = ChatHistory::default();
        history.submit("/command");
        let mut input = chat_line("draft");

        history.navigate(&mut input, true);
        input.insert(" edited");
        history.navigate(&mut input, false);

        assert_eq!(input.text, "draft");
    }
}
